#if UNITY_SERVER || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Online;
using HuyenLo.Probes.Simulation;
using UnityEngine;
using static HuyenLo.Probes.Network.ServerBackendClient;
using static HuyenLo.Gameplay.Domain.ProgressionCurve;

namespace HuyenLo.Probes.Network
{
    public sealed partial class GameTicketAuthenticator
    {
        sealed class Contribution
        {
            public int damage, level, group, questDamage;
            public float last;
            public string quest;
            public bool introFinish;
        }

        [Serializable] sealed class Grant
        {
            public long characterId, sessionGeneration, expectedRevision;
            public int level, exp, goldGain, journeyGain, strGain, vitGain, intelGain, unspentGain;
            public string questId = "";
            public int activeGroup, questDamage;
            public Quest progress;
            public Right[] rights = Array.Empty<Right>();
            public string outcome;
            [NonSerialized] public Vector2 position;
            [NonSerialized] public Player recipient;
        }

        [Serializable] sealed class Loot
        {
            public string templateId;
            public int rarity, quantity, mobLevel, binding;
            public bool boss;
            public Vector2 position;
            public long contributorUntil;
            public long[] contributors, actors;
            public int[] levels;
        }

        [Serializable] sealed class Drop
        {
            public string itemInstanceId = Guid.NewGuid().ToString(), payload;
            public long owner, protectUntil, expiresAt;
        }

        [Serializable] sealed class Death
        {
            public string deathId = Guid.NewGuid().ToString(), serverInstanceId = OnlineConfig.ServerInstanceId;
            public string mapId, mobId;
            public bool linhBien;
            [NonSerialized] public bool boss;
            public int slot, life;
            public Grant[] grants;
            public Drop[] drops;
        }

        void Hurt(Mob m, long actor, int damage, bool crit, int skill)
        {
            int actual = Math.Min(m.hp, damage);
            Popup(m, actual, crit, actor: actor);
            if (actual <= 0) return;
            m.dirty = true;
            m.engaged = true;
            m.lastImpact = (byte)(skill + 1); // 0 for damage over time, 1..7 for a landed skill.
            m.hp -= actual;
            if (m.boss != null) m.boss.RecordDamage(actor.ToString(System.Globalization.CultureInfo.InvariantCulture), actual);
            else
            {
                m.threat.TryGetValue(actor, out int previous);
                m.threat[actor] = previous + actual;
            }
            if (!m.damage.TryGetValue(actor, out var credit)) m.damage[actor] = credit = new Contribution();
            credit.damage += actual;
            credit.last = combatClock;
            if (writers.TryGetValue(actor, out var p))
            {
                credit.level = p.state.character.level;
                if (Active(p) && p.zone == m.world.zone) RecordQuest(p, m, skill, actual, credit);
            }
            if (m.hp != 0) return;
            m.state = BambooProbeCombatSession.MobState.Dead;
            m.respawn = combatClock + m.world.zone.combat.respawn;
            if (m.def.boss) m.bossDue = DateTimeOffset.UtcNow.AddMinutes(15);
            m.target = null;
            m.burnEnd = m.frozen = 0;
            Settle(m);
        }

        static void RecordQuest(Player p, Mob m, int skill, int actual, Contribution c)
        {
            foreach (var q in p.state.quests ?? Array.Empty<Quest>())
            {
                if (q.state != (int)QuestState.InProgress) continue;
                var def = QuestCatalog.Get(q.questId);
                if (def == null || (uint)q.activeGroup >= def.steps.Length) continue;
                var step = def.steps[q.activeGroup];
                if (q.questId == "Q9" ||
                    (step.objectiveKind == QuestObjectiveKind.Kill ? step.targetId : step.dropMobId) != m.def.id ||
                    step.requiresLinhBien && !m.linh ||
                    step.requiresIntroSkill && (step.targetMapId != QuestSession.MapForZone(p.zone.id) ||
                        skill != (p.state.character.classId == 1 ? 1 : 4))) continue;
                if (q.questId != c.quest || q.activeGroup != c.group) c.questDamage = 0;
                c.quest = q.questId;
                c.group = q.activeGroup;
                c.questDamage += actual;
                c.introFinish = step.requiresIntroSkill && m.hp == 0;
                break;
            }
        }

        static bool MatchesMap(Quest row, string zone)
        {
            if (row.questId is not ("Q4" or "Q8" or "Q10" or "Q11")) return true;
            var step = QuestCatalog.Get(row.questId).steps[row.activeGroup];
            return step.targetMapId == QuestSession.MapForZone(zone) ||
                row.questId == "Q10" && Objective.Read(row).version < 2;
        }

        void Settle(Mob m)
        {
            // Never narrow BIGINT identities. The domain actor index is local to this death.
            long[] ids = m.damage.Keys.OrderBy(id => id).ToArray();
            var playersAtDeath = new Player[ids.Length];
            var participants = new List<MobRewardParticipant>(ids.Length);
            var rewards = new List<MobRewardGrant>();
            var grants = new List<Grant>();
            var contributors = new List<long>();
            var levels = new int[ids.Length];
            int top = 0;
            for (int i = 0; i < ids.Length; i++)
            {
                var credit = m.damage[ids[i]];
                if (credit.damage > m.damage[ids[top]].damage) top = i;
                writers.TryGetValue(ids[i], out var p);
                bool same = p != null && Active(p) && p.zone == m.world.zone;
                levels[i] = p?.state.character.level ?? credit.level;
                if (same) playersAtDeath[i] = p;
                participants.Add(new MobRewardParticipant(i + 1, levels[i], credit.damage, m.stats.hp,
                    same ? p.Feet : default, same, same && p.Alive, same, combatClock - credit.last));
            }
            DistributeMobRewards(m.stats.level, m.def.dummy, m.linh, m.def.boss, m.pos, participants, rewards);
            for (int i = 0; i < ids.Length; i++)
            {
                var p = playersAtDeath[i];
                if (p == null) continue;
                var c = m.damage[ids[i]];
                bool boss = m.boss != null;
                if (boss ? !m.boss.IsInsideCombatArea(p.Feet) :
                    !p.Alive || combatClock - c.last > AssistRecencySeconds ||
                    Vector2.Distance(p.Feet, m.pos) > AssistRadiusUnits) continue;
                bool farm = !m.def.dummy && (boss || Math.Abs(m.stats.level - levels[i]) <= MaxLevelDeltaForFarmReward);
                if (farm && MeetsPickupThreshold(c.damage, m.stats.hp, boss)) contributors.Add(p.Id);
                int journey = farm && MeetsCreditThreshold(c.damage, m.stats.hp, boss) ? boss ? 500 : m.linh ? 100 : 5 : 0;
                var reward = rewards.Find(r => r.ActorId == i + 1);
                bool quest = (c.quest != "Q6" || c.introFinish) && MeetsCreditThreshold(c.questDamage, m.stats.hp, boss) &&
                    p.state.quests?.Any(q => q.questId == c.quest && q.activeGroup == c.group &&
                        q.state == (int)QuestState.InProgress && MatchesMap(q, p.zone.id)) == true;
                if (!quest && journey == 0 && reward.Exp == 0 && reward.Gold == 0) continue;
                grants.Add(new Grant { recipient = p, characterId = p.Id, sessionGeneration = p.state.sessionGeneration,
                    goldGain = reward.Gold, exp = reward.Exp, journeyGain = journey, questId = quest ? c.quest : "",
                    position = m.pos, activeGroup = quest ? c.group : 0, questDamage = quest ? c.questDamage : 0 });
            }
            var drops = RollDrops(m, ids, levels, top, contributors.ToArray());
            if (grants.Count == 0 && drops.Length == 0) return;
            var batch = new Death { slot = m.slot, life = m.life, mapId = m.world.zone.id, mobId = m.def.id, linhBien = m.linh,
                boss = m.boss != null, grants = grants.ToArray(), drops = drops };
            foreach (var grant in batch.grants) grant.recipient.mutations.Enqueue(batch);
            queue.Enqueue(batch);
            if (queue.Count == 1) StartCoroutine(CommitDeaths());
        }

        // Called once at the head of the shared mutation queue. A second death
        // captured in the old group must neither advance the new group nor reroll.
        static void ResolveObjective(Death batch, Grant g)
        {
            var p = g.recipient;
            var q = ActiveQuest(p);
            if (q?.id != g.questId || q.group != g.activeGroup || q.state != QuestState.InProgress)
            {
                g.questId = "";
                g.questDamage = g.activeGroup = 0;
                return;
            }
            var step = QuestCatalog.Get(q.id).steps[q.group];
            Right DropItem(string id) => NewRight(p, q.id, batch.deathId, id, g.position);
            g.outcome = "credit";
            if (q.id == "Q4" && q.version < 2)
            {
                if (q.count < 5 && ++q.count == 5)
                {
                    g.rights = new[] { DropItem(Armor), DropItem(SampleItem) };
                    g.outcome = "tutorial";
                }
            }
            else if (step.objectiveKind == QuestObjectiveKind.Collect)
            {
                int need = q.id == "Q10" && q.group == 0 ? q.FirstEvidence : q.Materials;
                string id = step.targetId;
                if (Count(p.state.items, id) + p.state.rights.Count(r => r.questId == q.id && r.templateId == id) >= need)
                    g.outcome = "full";
                else if (q.dryKills >= QuestStepDefinition.MaxDryKills || UnityEngine.Random.value < step.dropChance)
                {
                    q.dryKills = 0;
                    g.rights = new[] { DropItem(id) };
                    g.outcome = "drop";
                }
                else { q.dryKills++; g.outcome = "miss"; }
            }
            else if (++q.count >= step.requiredCount)
            {
                if (q.group + 1 == QuestCatalog.Get(q.id).steps.Length) q.Ready();
                else q.Next(q.group + 1);
            }
            g.progress = q.Save();
        }

        Drop[] RollDrops(Mob m, long[] ids, int[] levels, int owner, long[] contributors)
        {
            if (m.def.dummy) return Array.Empty<Drop>();
            static float Roll() => UnityEngine.Random.value;
            int level = m.stats.level;
            bool boss = m.def.boss;
            var outcomes = boss ? GroundLootTable.RollBossLootPile(Roll) : new List<RolledLootOutcome> {
                GroundLootTable.RollMobDrop(new MobDropContext(m.def.id, level, levels[owner], m.linh,
                    GroundLootSession.ShouldExcludeWeaponSlot(m.def.id, level), null, level >= 16 ? 3 : level >= 10 ? 2 : 1), Roll)
            };
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var zone = m.world.zone;
            int remaining = GroundLootContainer.DefaultMaxActiveDropsPerZone
                - ground.Values.Count(x => x.map == zone.id)
                - queue.Where(x => x.mapId == zone.id).Sum(x => x.drops.Length);
            var results = new List<Drop>();
            for (int index = 0; index < outcomes.Count && results.Count < remaining; index++)
            {
                var o = outcomes[index];
                if (!o.HasDrop || zone.catalog.Get(o.TemplateId) == null) continue;
                const float spread = GroundLootSession.BossScatterHalfSpread;
                float offset = boss && outcomes.Count > 1 ? Mathf.Lerp(-spread, spread, (float)index / (outcomes.Count - 1)) : 0;
                var point = new Vector2(GroundLootSession.DropX(m.pos.x, boss ? offset : null, Roll), m.pos.y);
                if ((!zone.Ground(point, out var feet) || Mathf.Abs(feet.y - m.pos.y) > 1.75f) &&
                    !zone.Ground(m.pos, out feet)) continue;
                results.Add(new Drop {
                    owner = ids[owner],
                    protectUntil = now + (long)(boss ? GroundLootContainer.BossOwnerLockSeconds : GroundLootContainer.NormalOwnerLockSeconds),
                    expiresAt = now + (long)(boss ? GroundLootContainer.BossDespawnSeconds : GroundLootContainer.NormalDespawnSeconds),
                    payload = JsonUtility.ToJson(new Loot { templateId = o.TemplateId, rarity = o.RarityIndex,
                        quantity = o.Quantity, position = feet, boss = boss, mobLevel = level, actors = ids, levels = levels,
                        contributors = contributors, contributorUntil = now + (long)(boss
                            ? GroundLootContainer.BossContributorWindowSeconds : GroundLootContainer.NormalContributorWindowSeconds) })
                });
            }
            return results.ToArray();
        }

        readonly Queue<Death> queue = new();

        IEnumerator CommitDeaths()
        {
            while (queue.Count > 0)
            {
                var batch = queue.Peek();
                while (batch.grants.Any(g => g.recipient.mutations.Peek() != batch)) yield return null;
                // Resolve revision and level overflow after earlier deaths. Retry this exact payload.
                foreach (var g in batch.grants)
                {
                    if (g.questDamage > 0) ResolveObjective(batch, g);
                    var c = g.recipient.state.character;
                    var next = new ProgressionState { Level = c.level, CurrentExp = c.exp };
                    AddExp(ref next, g.exp, out _, out g.strGain, out g.vitGain, out g.intelGain);
                    g.expectedRevision = c.revision;
                    g.level = next.Level;
                    g.exp = next.CurrentExp;
                    g.unspentGain = next.UnspentPoints;
                }
                bool ok = false;
                for (int attempt = 0; !ok && attempt < 5 && !batch.grants.Any(g => g.recipient.isolated); attempt++)
                {
                    var post = new Post<Ack>();
                    yield return post.Send("combat/death-commit", batch);
                    ok = post.response?.ok == true;
                    if (ok || post.status >= 400 && post.status < 500 && post.status != 429) break;
                    yield return new WaitForSecondsRealtime(Math.Min(5, attempt + 1));
                }
                foreach (var g in batch.grants)
                {
                    var p = g.recipient;
                    p.mutations.Dequeue();
                    if (!ok)
                    {
                        Isolate(p, "death-commit");
                        continue;
                    }
                    var c = p.state.character;
                    if (g.progress != null) UpdateQuest(p, g.progress);
                    ApplyRights(p, g.rights);
                    c.revision++;
                    c.level = g.level;
                    c.exp = g.exp;
                    c.gold += g.goldGain;
                    c.journey += g.journeyGain;
                    if (g.journeyGain > 0)
                    {
                        p.journey.points += g.journeyGain;
                        if (batch.boss) p.journey.bosses++;
                        else if (batch.linhBien) p.journey.linh++;
                        else p.journey.normal++;
                    }
                    var a = p.state.attributes;
                    a.str += g.strGain;
                    a.vit += g.vitGain;
                    a.intl += g.intelGain;
                    a.unspent += g.unspentGain;
                    RefreshStats(p);
                    SendOwner(p);
                    SendInventory(p);
                }
                if (ok) foreach (var drop in batch.drops) Publish(batch.mapId, drop);
                Debug.Log($"DEATH {batch.deathId} mob={batch.mobId} grants={batch.grants.Length} drops={batch.drops.Length} ok={ok}");
                queue.Dequeue();
            }
        }
    }
}
#endif
