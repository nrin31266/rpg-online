#if UNITY_SERVER || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FishNet.Connection;
using FishNet.Managing;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using UnityEngine;
using static HuyenLo.Probes.Network.ServerBackendClient;

namespace HuyenLo.Probes.Network
{
    public sealed partial class GameTicketAuthenticator
    {
        sealed partial class Player
        {
            // Enqueued synchronously, even for multi-recipient deaths. All writers
            // see the same order and only the head may choose expectedRevision.
            public readonly Queue<object> mutations = new();
            public uint lastRequest;
            public bool isolated;
            public float leaseUntil;
            public bool Busy => mutations.Count != 0;
        }

        [Serializable] class Change
        {
            public string commandId = Guid.NewGuid().ToString();
            public long characterId, sessionGeneration, expectedRevision, gold;
            public int outfitId;
            public InventoryEntry[] items;
        }

        [Serializable] sealed class ProgressChange : Change
        {
            public int level, exp, journey, classId, classChosenLevel;
            public bool resetUsed, mpTutorialArmed;
            public int[] skillIds;
            public string[] unlockFlags;
            public Attributes attributes;
            public Quest[] quests;
            public Checkpoint checkpoint;
            public Right[] rights = Array.Empty<Right>();
            public string claimRight = "";
        }

#pragma warning disable CS0649
        [Serializable] sealed class Result
        {
            public bool ok;
            public long newRevision, sequence;
            public InventoryEntry[] items;
            public InventoryEntry claimedItem;
        }
#pragma warning restore CS0649

        void RegisterEconomy(NetworkManager manager)
        {
            manager.ServerManager.RegisterBroadcast<EconomyActionIntent>((c, msg, _) => Trade(c, msg));
            manager.ServerManager.RegisterBroadcast<PickupLootIntent>((c, msg, _) => Pickup(c, msg));
            manager.ServerManager.RegisterBroadcast<UseConsumableIntent>((c, msg, _) => Consume(c, msg));
            StartCoroutine(RecoverEconomy());
        }

        bool AdmitRequest(NetworkConnection connection, int epoch, uint request, out Player p, bool potion = false)
        {
            if (!players.TryGetValue(connection.ClientId, out p) || !Active(p) ||
                p.epoch != epoch || request <= p.lastRequest || p.isolated) return false;
            p.lastRequest = request;
            if (!p.Alive || p.duel != null && !potion || Time.realtimeSinceStartup >= p.leaseUntil)
            {
                SendInventory(p, "Không thể thao tác lúc này");
                return false;
            }
            return true;
        }

        void SendInventory(Player p, string notice = "", PotionCue potion = PotionCue.None)
        {
            if (!Active(p)) return;
            // A reliable snapshot precedes the inventory refresh which redraws J.
            if (p.journey.epoch != p.epoch || p.sentJourneyPoints != p.journey.points)
            {
                p.journey.epoch = p.epoch;
                p.sentJourneyPoints = p.journey.points;
                NetworkManager.ServerManager.Broadcast(p.connection, p.journey);
            }
            SendQuestView(p);
            var core = p.state.character;
            NetworkManager.ServerManager.Broadcast(p.connection, new InventoryState {
                epoch = p.epoch, revision = core.revision, gold = core.gold, level = core.level, request = p.lastRequest,
                pending = p.Busy, items = p.state.items, message = notice, potion = potion,
                hpCooldown = Mathf.Max(0, p.hpEffect.ready - combatClock),
                mpCooldown = Mathf.Max(0, p.mpEffect.ready - combatClock),
                food = p.food?.id, foodRemaining = Mathf.Max(0, p.foodEnd - combatClock)
            });
        }

        void Trade(NetworkConnection connection, EconomyActionIntent op)
        {
            if (!AdmitRequest(connection, op.epoch, op.request, out var p)) return;
            if (p.Busy || p.use.HasValue) { SendInventory(p, "Chờ giao dịch trước"); return; }
            int npc = op.action switch {
                EconomyOp.Buy or EconomyOp.Sell => op.npc,
                EconomyOp.Transfer or EconomyOp.Enhance => (int)NpcId.BachLuyen,
                EconomyOp.Deposit or EconomyOp.Withdraw or EconomyOp.Rest => (int)NpcId.MocAn,
                _ => -1
            };
            if ((op.action == EconomyOp.Buy || op.action == EconomyOp.Sell) && (npc < 1 || npc > 3) ||
                npc >= 0 && !p.zone.npcs.Any(n => (int)n.npcId == npc && (p.Feet - n.position).sqrMagnitude <= 4f))
            { SendInventory(p, "Hãy đến gần NPC (2 m)"); return; }
            if (op.action == EconomyOp.Rest)
            {
                // Like regeneration, vitals follow the regular checkpoint cadence.
                // Rest never creates an inventory mutation or advances a quest.
                p.profile.player.hp = p.state.checkpoint.hp = p.stats.MaxHp;
                p.state.checkpoint.mp = p.stats.MaxMp;
                SendOwner(p);
                SendInventory(p, "Nghỉ ngơi tại Mộc An, đã hồi đầy HP và MP");
                return;
            }
            var objective = ActiveQuest(p);
            if (objective != null && (p.writing || BlocksTrade(objective, p.state.items, op)))
            { SendInventory(p, "Chưa thể chuyển vật phẩm nhiệm vụ"); return; }
            var draft = new EconomyDraft(p.state, p.zone);
            string problem = draft.Apply(op, objective?.id == "Q4" && objective.group == 4);
            if (problem != null) { SendInventory(p, problem); return; }
            if (objective?.state == QuestState.InProgress)
            {
                var change = Draft(p);
                change.gold = draft.Gold;
                change.outfitId = draft.Outfit;
                change.items = draft.Snapshot();
                AdvanceTrade(objective, change, op);
                CommitProgress(p, change, objective, draft.Notice);
                return;
            }
            CommitDraft(p, draft.Gold, draft.Outfit, draft.Snapshot(), draft.Notice, draft.GearChanged);
        }

        void CommitDraft(Player p, long gold, int outfit, InventoryEntry[] items, string notice,
            bool gear = false, ItemDefinition food = null)
        {
            var change = new Change { characterId = p.Id, sessionGeneration = p.state.sessionGeneration,
                expectedRevision = p.state.character.revision, items = items, gold = gold, outfitId = outfit };
            p.mutations.Enqueue(change);
            StartCoroutine(CommitInventory(p, change, notice, gear, food));
        }

        // Never roll again on timeout. Only retry this exact body and command ID.
        static IEnumerator Submit<T>(string route, object body, Post<T> call) where T : class
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                yield return call.Send(route, body);
                if (call.response != null || call.Permanent) yield break;
                yield return new WaitForSecondsRealtime(.25f * (attempt + 1));
            }
        }

        void Isolate(Player p, string reason)
        {
            p.isolated = true;
            if (p.mutations.Any(m => m is Debit)) quarantined.Add(p.Id);
            Debug.LogError($"ECONOMY_STOP id={p.Id} reason={reason}");
            if (p.Live) p.connection.Disconnect(true);
        }

        IEnumerator CommitInventory(Player p, Change change, string notice, bool gear, ItemDefinition food, bool returnToVillage = false)
        {
            var call = new Post<Result>();
            yield return Submit(change is ProgressChange ? "quests/commit" : "economy/commit", change, call);
            p.mutations.Dequeue();
            if (call.response?.ok != true || call.response.items == null ||
                call.response.newRevision != change.expectedRevision + 1)
            {
                Isolate(p, "commit " + call.status);
                yield break;
            }
            var c = p.state.character;
            c.revision = call.response.newRevision;
            c.outfitId = change.outfitId;
            c.gold = change.gold;
            p.state.items = call.response.items;
            if (change is ProgressChange saved)
            {
                c.level = saved.level;
                c.exp = saved.exp;
                if (saved.journey > c.journey)
                {
                    p.journey.points += saved.journey - c.journey;
                    foreach (var row in saved.quests)
                    {
                        if (row.state != (int)QuestState.Completed) continue;
                        p.journey.quests++;
                        if (QuestCatalog.EndsChapter(row.questId)) p.journey.chapters++;
                    }
                }
                c.journey = saved.journey;
                c.classId = saved.classId;
                c.classChosenLevel = saved.classChosenLevel;
                c.resetUsed = saved.resetUsed;
                c.mpTutorialArmed = saved.mpTutorialArmed;
                p.state.attributes = saved.attributes;
                p.state.skillIds = saved.skillIds;
                p.state.unlockFlags = saved.unlockFlags;
                foreach (var row in saved.quests) UpdateQuest(p, row);
                ApplyRights(p, saved.rights, saved.claimRight);
                if (returnToVillage)
                {
                    p.state.checkpoint = saved.checkpoint;
                    if (p.Live) MoveTo(p, host.Maps[saved.checkpoint.mapId],
                        new Vector2(saved.checkpoint.safeX, saved.checkpoint.safeY));
                    yield break;
                }
            }
            if (food != null && p.Alive)
            {
                p.food = food;
                p.foodEnd = combatClock + (food.foodDurationSeconds > 0 ? food.foodDurationSeconds : 1800);
                p.nextFood = combatClock + ArenaEconomySession.FoodTickIntervalSeconds;
            }
            if (gear)
            {
                RefreshStats(p);
                p.state.checkpoint.hp = Math.Min(p.state.checkpoint.hp, p.stats.MaxHp);
                p.state.checkpoint.mp = Math.Min(p.state.checkpoint.mp, p.stats.MaxMp);
                p.profile.player.hp = p.state.checkpoint.hp;
                if (p.motor) p.motor.EquipmentMoveSpeedMultiplier = p.profile.player.speed;
                if (Active(p))
                    foreach (var viewer in players.Values)
                        if (viewer == p || Visible(viewer, p))
                            NetworkManager.ServerManager.Broadcast(viewer.connection, new GearChanged {
                                epoch = viewer.epoch, player = p.profile.player
                            });
            }
            SendOwner(p);
            SendInventory(p, notice);
        }
    }
}
#endif
