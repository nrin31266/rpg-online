#if UNITY_SERVER || UNITY_EDITOR
using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using UnityEngine;
using Combat = HuyenLo.Probes.BambooProbeCombatSession;
using State = HuyenLo.Probes.BambooProbeCombatSession.MobState;

namespace HuyenLo.Probes.Network
{
    public sealed partial class GameTicketAuthenticator
    {
        static bool InLane(Mob m, Player p) =>
            Mathf.Abs(p.Feet.y - m.spawn.home.y) <= (m.def.flying ? 2.6f : .12f) &&
            p.Feet.x >= m.spawn.walkX.x && p.Feet.x <= m.spawn.walkX.y;

        static bool CanStrike(Mob m, Player p, bool ranged)
        {
            var d = p.Feet - m.pos;
            return (ranged ? d.magnitude <= m.stats.ranged && Mathf.Abs(d.y) <= 2.6f :
                Mathf.Abs(d.x) <= m.stats.melee && Mathf.Abs(d.y) <= 1) &&
                m.world.zone.ClearPath(m.Center, p.Center);
        }

        static Player Target(Mob m)
        {
            Player best = null;
            int high = -1, current = -1;
            float nearest = float.MaxValue;
            foreach (var p in m.world.viewers)
            {
                if (!p.Alive) continue;
                var delta = p.Feet - m.Home;
                if (delta.magnitude > m.world.zone.combat.leash) continue;
                m.threat.TryGetValue(p.Id, out int score);
                if (score == 0 && p != m.target && (!InLane(m, p) || Mathf.Abs(delta.x) > OnlineZone.DetectionX)) continue;
                if (!InLane(m, p) && !CanStrike(m, p, true)) continue;
                if (p == m.target) current = score;
                float d = (m.pos - p.Feet).sqrMagnitude;
                if (score < high || score == high && (high > 0 ? best.Id < p.Id : d >= nearest)) continue;
                best = p;
                nearest = d;
                high = score;
            }
            if (current >= 0 && (high == 0 || high * 4 < current * 5)) return m.target;
            return best;
        }

        static void Travel(Mob m, Vector2 end, float distance)
        {
            var next = Vector2.MoveTowards(m.pos, end, distance);
            if (m.pos.x != next.x) m.facing = next.x > m.pos.x ? 1 : -1;
            if (m.world.zone.ClearPath(m.Center, next + Vector2.up * .8f)) m.pos = next;
        }

        void StepNormal(Mob m, float dt)
        {
            float step = dt * m.stats.speed;
            if (m.state == State.Return)
            {
                Travel(m, m.Home, step);
                if (m.pos == m.Home || combatClock > m.unreachable)
                {
                    m.pos = m.Home;
                    m.engaged = false;
                    m.state = State.Idle;
                    m.unreachable = 0;
                }
                return;
            }
            if (m.state == State.Attack || m.state == State.Recovery)
            {
                if (!m.resolved && combatClock >= m.hitAt)
                {
                    m.resolved = true;
                    m.state = State.Recovery;
                    var p = m.target;
                    if (p != null && InWorld(p) && p.Alive && p.zone == m.world.zone && CanStrike(m, p, m.ranged))
                        DamagePlayer(m, p, 1);
                }
                if (combatClock < m.recover) return;
                m.state = State.Idle;
            }
            var target = Target(m);
            if (target == null)
            {
                if (!m.engaged)
                {
                    if (combatClock < m.rest) return;
                    m.state = State.Patrol;
                    Travel(m, new Vector2(m.patrol, m.Home.y), step * .45f);
                    if (Mathf.Abs(m.pos.x - m.patrol) < .01f)
                    {
                        m.state = State.Idle;
                        m.rest = combatClock + Random.Range(1f, 3f);
                        m.patrol = m.patrol == m.spawn.patrolX.y ? m.spawn.patrolX.x : m.spawn.patrolX.y;
                    }
                    return;
                }
                if (m.unreachable == 0) m.unreachable = combatClock + 1;
                if (combatClock < m.unreachable) return;
                m.state = State.Return;
                m.target = null;
                m.threat.Clear();
                m.burnEnd = m.frozen = m.protectedUntil = 0;
                m.unreachable = combatClock + 6;
                return;
            }
            m.engaged = true;
            m.unreachable = 0;
            m.target = target;
            m.facing = target.Feet.x < m.pos.x ? -1 : 1;
            bool melee = CanStrike(m, target, false);
            bool ranged = !melee && (m.def.flying || !InLane(m, target) ||
                Mathf.Abs(target.Feet.x - m.pos.x) > 2.5f) && CanStrike(m, target, true);
            if (melee || ranged)
            {
                m.state = State.Idle;
                if (combatClock < m.nextAttack) return;
                m.state = State.Attack;
                m.resolved = false;
                m.ranged = ranged;
                m.hitAt = combatClock + (ranged ? m.stats.rangedHit : m.world.zone.combat.mobHit);
                m.recover = combatClock + m.world.zone.combat.mobLock;
                m.nextAttack = combatClock + m.stats.interval;
                return;
            }
            m.state = State.Chase;
            Travel(m, new Vector2(Mathf.Clamp(target.Feet.x, m.spawn.walkX.x, m.spawn.walkX.y), m.Home.y), step);
        }

        readonly List<BossParticipantSnapshot> participants = new();

        void StepBoss(Mob m, float dt)
        {
            var boss = m.boss;
            participants.Clear();
            foreach (var p in m.world.viewers)
            {
                if (!boss.IsInsideCombatArea(p.Feet)) continue;
                var d = p.Feet - m.pos;
                if (p.Alive && Mathf.Abs(d.x) <= 6.5f && Mathf.Abs(d.y) <= 3) m.engaged = true;
                participants.Add(new BossParticipantSnapshot { PlayerId = p.key, IsConnected = true,
                    Position = p.Feet, IsAlive = p.Alive });
            }
            if (!m.engaged) return;
            var prev = boss.ActiveAction;
            // Use the same target for the range gates and the pattern chosen on this tick.
            boss.Step(dt, participants, out var ev, useTargetRange: true);
            if (ev.DidReset) { SpawnMob(m); return; }
            m.target = null;
            foreach (var p in m.world.viewers)
                if (p.key == boss.CurrentTargetId) m.target = p;
            if (ev.StartedAction)
            {
                m.facing = m.target.Feet.x >= m.pos.x ? 1 : -1;
                m.state = State.Attack;
                foreach (var p in m.world.viewers) Telegraph(p, m);
            }
            if (ev.ResolvedAction)
            {
                var action = ev.StartedAction ? boss.ActiveAction : prev;
                foreach (var p in m.world.viewers)
                    if (p.Alive && boss.IsInsideCombatArea(p.Feet) && BossEncounterState.Hits(action, m.facing, p.Feet))
                        DamagePlayer(m, p, ev.ResolvedPowerMultiplier);
                m.state = State.Idle;
            }
        }

        void Telegraph(Player p, Mob m)
        {
            if (!Active(p)) return;
            var a = m.boss.ActiveAction;
            NetworkManager.ServerManager.Broadcast(p.connection, new BossPatternEvent {
                epoch = p.epoch, slot = m.slot, life = m.life, origin = a.OriginPosition,
                pattern = (int)a.Pattern, facing = m.facing, remaining = a.ResolveAt - m.boss.Clock,
                rock0 = a.RockZone0, rock1 = a.RockZone1, rock2 = a.RockZone2
            });
        }

        void DamagePlayer(Mob m, Player p, float power)
        {
            if (p.protectedUntil > combatClock) return;
            int damage = Combat.RollDamage(m.stats.attack * power, p.stats.Defense, m.stats.accuracy,
                p.stats.Evasion, false, out _);
            var cp = p.state.checkpoint;
            cp.hp = Mathf.Max(0, cp.hp - damage);
            if (tick - p.lastHpTick < 150 && p.lastHpTick > 0)
                Debug.Log($"POTION_DAMAGE id={p.Id} tick={tick} accepted={p.lastHpTick} damage={damage} hp={cp.hp}");
            p.profile.player.hp = cp.hp;
            if (!p.Alive)
            {
                p.motor.GetComponent<Rigidbody2D>().simulated = false;
                p.action = null;
                p.focus = null;
                p.use = null;
                p.hpEffect.Stop();
                p.mpEffect.Stop();
                p.inputs.DiscardPending();
                StartCoroutine(SaveDeath(p));
            }
            SendOwner(p);
            Popup(m, damage, false, p);
        }

        void Popup(Mob m, int amount, bool critical, Player victim = null, long actor = 0)
        {
            foreach (var viewer in m.world.viewers)
                if (Active(viewer)) NetworkManager.ServerManager.Broadcast(viewer.connection, new DamagePopupRpc {
                    epoch = viewer.epoch, slot = m.slot, life = m.life, player = victim?.profile.player.spawn ?? 0,
                    position = victim?.Center ?? m.Center, amount = amount, critical = critical, fromOwner = actor != 0 && viewer.Id == actor
                });
        }
    }
}
#endif
