#if UNITY_SERVER || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FishNet.Connection;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Online;
using HuyenLo.Gameplay.Domain;
using UnityEngine;
using static HuyenLo.Probes.Network.ServerBackendClient;
using static HuyenLo.Probes.Economy.ArenaEconomySession;

namespace HuyenLo.Probes.Network
{
    public sealed partial class GameTicketAuthenticator
    {
        sealed partial class Player
        {
            public UseConsumableIntent? use;
            public long potionSeq;
            public uint lastHpTick;
            public readonly Effect hpEffect = new(), mpEffect = new();
            public ItemDefinition food;
            public float nextFood;
            public long foodExpiresAtMs;
            public float FoodRemaining => food == null ? 0 : FoodEffect.RemainingSeconds(foodExpiresAtMs, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        }

        void RestoreFood(Player p, FoodEffect effect)
        {
            p.foodExpiresAtMs = effect?.expiresAtMs ?? 0;
            p.food = effect == null || string.IsNullOrEmpty(effect.templateId) ? null : p.zone.catalog.Get(effect.templateId);
            if (p.food?.category != ItemCategory.Food || p.FoodRemaining <= 0) p.food = null;
            // Offline time consumes duration, never grants missed ticks.
            p.nextFood = combatClock + FoodTickIntervalSeconds;
        }

        sealed class Effect
        {
            public float ready, next;
            int remaining, ticks;
            public void Stop() => ticks = 0;

            public int Begin(int amount, bool hp, float now)
            {
                ready = now + PotionCooldownSeconds;
                next = now + PotionTickIntervalSeconds;
                ticks = Mathf.RoundToInt(PotionEffectDurationSeconds / PotionTickIntervalSeconds);
                int first = hp ? Mathf.Max(1, EvaluatedCharacterStats.RoundHalfUp(amount * .35f)) :
                    Mathf.Max(1, amount / ticks);
                remaining = amount - first;
                ticks--;
                return first;
            }

            public int Step(float now)
            {
                if (ticks <= 0 || now < next) return 0;
                next += PotionTickIntervalSeconds;
                int delta = remaining / ticks--;
                remaining -= delta;
                return delta;
            }
        }

        [Serializable] sealed class Debit
        {
            public string commandId = Guid.NewGuid().ToString(), serverInstanceId = OnlineConfig.ServerInstanceId, templateId, matchId;
            public long characterId, sessionGeneration, sequence, itemId, expectedRevision;
            public bool recovery;
            [NonSerialized] public Task sync;
            [NonSerialized] public float acceptedAt;
        }

        string journal;
        FileStream journalLock;
        bool economyReady;
        readonly HashSet<long> quarantined = new();
        string FileName(Debit d) => Path.Combine(journal, d.commandId + ".debit");

        void OnDestroy() => journalLock?.Dispose();

        // Only a dedicated process writes these small outbox entries. A published
        // entry is the acceptance point. Recovery can debit it but never heals again.
        IEnumerator RecoverEconomy()
        {
            journal = Environment.GetEnvironmentVariable("HUYENLO_POTION_DIR") ??
                Path.Combine(Application.persistentDataPath, "Dedicated", "potions");
            Directory.CreateDirectory(journal);
            journalLock = new FileStream(Path.Combine(journal, "writer.lock"), FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None);
            var unresolved = Directory.GetFiles(journal, "*.debit")
                .Select(path => JsonUtility.FromJson<Debit>(File.ReadAllText(path)))
                .OrderBy(d => d.characterId).ThenBy(d => d.sessionGeneration).ThenBy(d => d.sequence);
            foreach (var d in unresolved)
            {
                if (d.serverInstanceId != OnlineConfig.ServerInstanceId)
                    throw new InvalidOperationException("Potion directory belongs to another server");
                d.recovery = true;
                var call = new Post<Result>();
                yield return Submit("economy/potion", d, call);
                if (call.response?.ok != true || call.response.sequence != d.sequence)
                {
                    Debug.LogError($"Unresolved potion id={d.characterId} seq={d.sequence}. Admission stopped.");
                    yield break;
                }
                File.Delete(FileName(d));
                Debug.Log($"POTION_RECOVERED id={d.characterId} seq={d.sequence}");
            }
            while (!host.Ready) yield return null;
            yield return LoadDrops();
            economyReady = true;
            Debug.Log($"ECONOMY_READY drops={ground.Count}");
            if (Environment.GetEnvironmentVariable("HUYENLO_REPORT_READY") == "1")
                StartCoroutine(ReportReadiness());
            demoEnabled = Environment.GetEnvironmentVariable("HUYENLO_DEMO") == "1";
            if (demoEnabled)
                StartCoroutine(PollDemo());
        }

        [Serializable]
        sealed class WorldHeartbeat
        {
            public int protocol = OnlineConfig.Protocol;
            public string serverId = OnlineConfig.ServerInstanceId;
        }

        IEnumerator ReportReadiness()
        {
            var message = new WorldHeartbeat();
            var interval = new WaitForSecondsRealtime(3);
            while (host.Ready && economyReady && NetworkManager.IsServerStarted)
            {
                var post = new Post<Ack>();
                yield return post.Send("world/heartbeat", message);
                yield return interval;
            }
        }

        void Consume(NetworkConnection connection, UseConsumableIntent msg)
        {
            if (!AdmitRequest(connection, msg.epoch, msg.request, out var p, true)) return;
            if (p.use.HasValue || p.mutations.Count >= 8 || p.mutations.Any(m =>
                    m is Change || m is ClaimDrop || m is Debit d && Time.realtimeSinceStartup - d.acceptedAt > 7))
            { SendInventory(p, "Túi đang cập nhật"); return; }
            if (msg.kind is ItemCategory.HpPotion or ItemCategory.MpPotion or ItemCategory.Food) p.use = msg;
        }

        static int SelectSupply(Player p, UseConsumableIntent use, int max, int missing)
        {
            int pick = -1;
            ItemDefinition best = null;
            bool enough = false;
            for (int i = 0; i < p.state.items.Length; i++)
            {
                var entry = p.state.items[i];
                if (entry.location != 0 || entry.quantity <= 0 || use.item != 0 && use.item != entry.id) continue;
                var def = p.zone.catalog.Get(entry.templateId);
                if (def == null || def.category != use.kind || def.requiredLevel > p.state.character.level) continue;
                if (def.category == ItemCategory.MpPotion && p.state.character.mpTutorialArmed &&
                    !p.state.character.mpTutorialCompleted && entry.binding == (int)ItemBinding.TutorialStarter) return i;
                bool covers = use.kind != ItemCategory.Food &&
                    EvaluatedCharacterStats.RoundHalfUp(max * def.potionRestorePct) >= missing;
                if (best != null && (enough ? !covers || def.tier >= best.tier : !covers && def.tier <= best.tier)) continue;
                best = def;
                pick = i;
                enough = covers;
            }
            return pick;
        }

        void Use(Player p, UseConsumableIntent use)
        {
            var cp = p.state.checkpoint;
            bool hp = use.kind == ItemCategory.HpPotion;
            bool food = use.kind == ItemCategory.Food;
            if (p.duel != null)
            {
                if (p.duel.phase != DuelPhase.Active || food)
                { SendInventory(p, "Không thể dùng lúc này"); return; }
                if ((hp ? p.hpUsed : p.mpUsed) >= OnlineDuelRules.PotionLimit)
                { SendInventory(p, "Đã dùng đủ 3 bình " + (hp ? "HP" : "MP")); return; }
            }
            int max = hp ? p.stats.MaxHp : p.stats.MaxMp;
            int before = hp ? cp.hp : cp.mp;
            var effect = hp ? p.hpEffect : p.mpEffect;
            if (!food && (before >= max || combatClock < effect.ready))
            { SendInventory(p, before >= max ? "Đã hồi đầy" : "Bình đang hồi chiêu"); return; }
            int index = SelectSupply(p, use, max, max - before);
            if (index < 0) { SendInventory(p, "Không có vật phẩm phù hợp"); return; }
            var items = (InventoryEntry[])p.state.items.Clone();
            var original = items[index];
            var def = p.zone.catalog.Get(original.templateId);
            if (--items[index].quantity == 0) items = items.Where(i => i.id != original.id).ToArray();
            if (food)
            {
                if (p.Busy || p.food != null && p.FoodRemaining > 0 && p.food.tier >= def.tier)
                { SendInventory(p, "Chưa thể dùng thức ăn này"); return; }
                var q = ActiveQuest(p);
                if (q?.id == "Q4" && q.group == 1)
                {
                    if (p.writing) { SendInventory(p, "Đang lưu, thử lại sau"); return; }
                    var change = Draft(p);
                    change.items = items;
                    q.Next(2);
                    CommitProgress(p, change, q, "Đã dùng " + def.displayName, def);
                    return;
                }
                CommitDraft(p, p.state.character.gold, p.state.character.outfitId, items, "Đã dùng " + def.displayName, food: def);
                return;
            }

            var d = new Debit { characterId = p.Id, sessionGeneration = p.state.sessionGeneration,
                matchId = p.duel?.match, sequence = p.potionSeq + 1, itemId = original.id, templateId = original.templateId };
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                string path = FileName(d);
                var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(d));
                using (var f = new FileStream(path + ".tmp", FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    f.Write(bytes, 0, bytes.Length);
                    // Drain the managed buffer into the OS before publishing the entry.
                    // Process termination leaves this file readable by the next writer.
                    f.Flush();
                }
                File.Move(path + ".tmp", path);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                SendInventory(p, "Không thể ghi nhận bình, vui lòng thử lại");
                return;
            }
            double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - start) * 1000d / System.Diagnostics.Stopwatch.Frequency;
            d.acceptedAt = Time.realtimeSinceStartup;
            string published = FileName(d);
            // An OS crash is outside the single-process recovery contract. Do the
            // device flush off the simulation thread, before sending the API debit.
            d.sync = Task.Run(() =>
            {
                using var file = new FileStream(published, FileMode.Open, FileAccess.Write, FileShare.Read);
                file.Flush(true);
            });
            p.state.items = items;
            if (p.duel != null) { if (hp) p.hpUsed++; else p.mpUsed++; }
            p.potionSeq = d.sequence;
            p.mutations.Enqueue(d);
            int total = Math.Max(1, EvaluatedCharacterStats.RoundHalfUp(max * def.potionRestorePct));
            int after = Math.Min(max, before + effect.Begin(total, hp, combatClock));
            if (hp) { cp.hp = after; p.lastHpTick = tick; }
            else
            {
                cp.mp = after;
                if (p.state.character.mpTutorialArmed) p.state.character.mpTutorialCompleted = true;
            }
            Debug.Log($"POTION_ACCEPT id={p.Id} seq={d.sequence} tick={tick} before={before} after={after} publishMs={ms:F3}");
            SendOwner(p);
            SendInventory(p, "Đã dùng " + def.displayName, hp ? PotionCue.Hp : PotionCue.Mp);
            StartCoroutine(DebitPotion(p, d));
        }

        IEnumerator DebitPotion(Player p, Debit d)
        {
            while (!d.sync.IsCompleted || p.mutations.Peek() != d) yield return null;
            if (d.sync.IsFaulted)
            {
                Debug.LogError($"Potion disk sync failed id={p.Id} seq={d.sequence}: {d.sync.Exception.GetBaseException().Message}");
                // Still attempt the authoritative debit. An unsuccessful API call
                // leaves the file for recovery and quarantines this character.
            }
            if (p.isolated) { p.mutations.Dequeue(); yield break; }
            d.expectedRevision = p.state.character.revision;
            var post = new Post<Result>();
            yield return Submit("economy/potion", d, post);
            p.mutations.Dequeue();
            if (post.response?.ok != true || post.response.sequence != d.sequence ||
                post.response.newRevision != d.expectedRevision + 1)
            {
                quarantined.Add(p.Id);
                Isolate(p, "potion " + post.status);
                yield break;
            }
            File.Delete(FileName(d));
            p.state.character.revision = post.response.newRevision;
            SendInventory(p);
            Debug.Log($"POTION_ACK id={p.Id} seq={d.sequence} tick={tick}");
        }

        void StepEconomy()
        {
            if (tick % 10 == 0) ExpireDrops();
            foreach (var p in writers.Values)
            {
                if (!InWorld(p)) continue;
                if (tick % 10 == 0) ExpireRights(p);
                if (p.food != null && p.FoodRemaining <= 0)
                {
                    p.food = null;
                    SendInventory(p, "Thức ăn đã hết hiệu lực");
                }
                if (!p.Alive)
                {
                    if (p.food != null && combatClock >= p.nextFood) p.nextFood += FoodTickIntervalSeconds;
                    continue;
                }
                if (p.use.HasValue)
                {
                    var use = p.use.Value;
                    p.use = null;
                    if (Time.realtimeSinceStartup < p.leaseUntil) Use(p, use);
                    else SendInventory(p, "Phiên đã hết hạn");
                }
                int hp = p.hpEffect.Step(combatClock), mp = p.mpEffect.Step(combatClock);
                if (p.food != null && combatClock >= p.nextFood)
                {
                    p.nextFood += FoodTickIntervalSeconds;
                    hp += p.food.foodHpPerTick;
                    mp += p.food.foodMpPerTick;
                }
                if (p.duel != null && !p.duel.CanRegenerate || hp == 0 && mp == 0) continue;
                var cp = p.state.checkpoint;
                cp.hp = Math.Min(p.stats.MaxHp, cp.hp + hp);
                cp.mp = Math.Min(p.stats.MaxMp, cp.mp + mp);
                SendOwner(p);
            }
        }
    }
}
#endif
