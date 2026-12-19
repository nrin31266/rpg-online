#if UNITY_SERVER || UNITY_EDITOR
using System.Collections.Generic;
using FishNet.Connection;
using FishNet.Transporting;
using HuyenLo.Probes.Economy;
using UnityEngine;
using Combat = HuyenLo.Probes.BambooProbeCombatSession;
using State = HuyenLo.Probes.BambooProbeCombatSession.MobState;

namespace HuyenLo.Probes.Network
{
    public sealed partial class GameTicketAuthenticator
    {
        sealed class Cast
        {
            public Vector2 origin, aim;
            public int skill;
            public float hitAt;
            public bool mastery;
            public EvaluatedCharacterStats stats;
            public readonly List<(Mob mob, int life)> targets = new(5);
            public void Add(Mob m) => targets.Add((m, m.life));
        }

        bool Actor(NetworkConnection c, int epoch, out Player p) =>
            players.TryGetValue(c.ClientId, out p) && Active(p) && p.duel == null && p.epoch == epoch && p.Alive;

        Mob FindMob(Player p, int slot, int life)
        {
            var mobs = populations[p.zone].mobs;
            return (uint)slot < mobs.Length && mobs[slot].Valid(life) ? mobs[slot] : null;
        }

        void SelectFocus(NetworkConnection c, SelectFocusIntent request, Channel channel)
        {
            if (!Actor(c, request.epoch, out var p) || combatClock < p.nextFocus) return;
            p.nextFocus = combatClock + .08f;
            var m = FindMob(p, request.slot, request.life);
            if (m != null && Vector2.Distance(p.Feet, m.pos) > 15) m = null;
            p.focus = m;
            p.focusLife = m?.life ?? 0;
            SendOwner(p);
        }

        bool CanCast(Player p, int skill) =>
            (uint)skill < Combat.Skills.Length && (p.skills & (1 << skill)) != 0 &&
            p.profile.player.armed && p.action == null && combatClock >= p.lockUntil &&
            combatClock >= p.cooldown[skill] && p.state.checkpoint.mp >= Combat.Skills[skill].mp;

        static bool Reach(Vector2 origin, Mob m, int skill) =>
            Mathf.Abs(m.Center.y - origin.y) <= Combat.SkillVerticalLimit(skill) &&
            Vector2.Distance(origin, m.Center) <= Combat.Skills[skill].range &&
            m.world.zone.ClearPath(origin, m.Center);

        void CastSkill(NetworkConnection c, CastSkillIntent request, Channel channel)
        {
            if (!Actor(c, request.epoch, out var p) || combatClock < p.nextCast) return;
            p.nextCast = combatClock + .06f;
            var target = FindMob(p, request.slot, request.life);
            if (target != null && CanCast(p, request.skill) && Reach(p.Center, target, request.skill))
                Begin(p, target, request.skill);
        }

        void Hunt(NetworkConnection c, AutoHuntStepIntent request, Channel channel)
        {
            if (!Actor(c, request.epoch, out var p) || combatClock < p.nextAuto ||
                request.species < -1 || request.species >= p.zone.species.Length || !CanCast(p, request.skill)) return;
            // A delayed auto step must not place a jumping or falling actor on another lane.
            if (!p.motor.Grounded) return;
            p.nextAuto = combatClock + .22f;
            Mob best = null;
            int rank = int.MaxValue;
            float distance = float.MaxValue;
            foreach (var m in populations[p.zone].mobs)
            {
                if (m.hp <= 0 || m.def.boss || m.def.dummy || m.state == State.Return) continue;
                bool match = request.species < 0 || m.def == p.zone.species[request.species];
                if (!BambooProbeInput.HuntEligible(match, m.linh, request.priority)) continue;
                int priority = m.linh ? 0 : 1;
                float d = (p.Feet - m.pos).sqrMagnitude;
                if (priority > rank || priority == rank && d >= distance) continue;
                best = m;
                distance = d;
                rank = priority;
            }
            if (best == null) return;
            if (Reach(p.Center, best, request.skill)) Begin(p, best, request.skill);
            else
            {
                // Never accept client coordinates. Only snap onto the authored, grounded walk lane.
                float x = best.def.flying ? best.spawn.home.x : best.pos.x;
                float gap = request.skill >= 4 ? 1.8f : .75f;
                var lane = best.spawn.walkX;
                int facing = BambooProbeInput.HuntFacing(p.Feet.x, x, lane, gap);
                var feet = new Vector2(Mathf.Clamp(x - gap * facing, lane.x, lane.y), best.spawn.home.y);
                if (!p.zone.Ground(feet, out feet, true) || !Reach(feet + Vector2.up * .805f, best, request.skill)) return;
                if (!p.motor.PlaceOnGround(feet, facing, false)) return;
                p.huntSequence = unchecked((byte)(p.huntSequence + 1));
                p.focus = best;
                p.focusLife = best.life;
                SendOwner(p);
            }
        }

        void Begin(Player p, Mob m, int skill, Player rival = null)
        {
            var aim = rival?.Center ?? m.Center;
            var spec = Combat.Skills[skill];
            float delay = skill < 4 ? spec.hit : Combat.BowReleaseDelay(skill) +
                Combat.BowFlightTicks(aim - p.Center, skill) / 30f;
            p.action = new Cast { origin = p.Center, aim = aim, skill = skill, hitAt = combatClock + delay,
                mastery = p.state.character.level >= 13, stats = p.stats };
            if (m != null) p.action.Add(m);
            if (m != null && skill == 5)
            {
                Splash(p.action, m);
                while (p.action.targets.Count < spec.cap) p.action.Add(m);
            }
            p.focus = m;
            p.focusLife = m?.life ?? 0;
            p.state.checkpoint.mp -= spec.mp;
            p.cooldown[skill] = combatClock + spec.cooldown;
            p.lockUntil = combatClock + spec.actionLock;
            p.motor.FaceAction(aim.x >= p.Feet.x ? 1 : -1);
            SendOwner(p);
            foreach (var viewer in players.Values)
                if (viewer == p || Visible(viewer, p))
                    NetworkManager.ServerManager.Broadcast(viewer.connection, new CastEvent {
                        epoch = viewer.epoch, spawn = p.profile.player.spawn, skill = skill, slot = m?.slot ?? -1,
                        life = m?.life ?? 0, hitDelay = delay, from = p.Feet, aim = aim
                    });
        }

        static bool Propagates(Cast a, Vector2 primary, Mob m) =>
            ((m.Center - primary) / Combat.SplashRadii).sqrMagnitude <= 1 &&
            Vector2.Distance(a.origin, m.Center) <= Combat.SplashReach(a.skill) &&
            m.world.zone.ClearPath(primary, m.Center);

        static void Splash(Cast a, Mob primary)
        {
            while (a.targets.Count < Combat.Skills[a.skill].cap)
            {
                Mob nearest = null;
                float best = float.MaxValue;
                foreach (var m in primary.world.mobs)
                {
                    if (m.hp <= 0 || a.targets.Contains((m, m.life))) continue;
                    float d = (m.pos - primary.pos).sqrMagnitude;
                    if (d >= best || !Propagates(a, primary.Center, m)) continue;
                    nearest = m;
                    best = d;
                }
                if (nearest == null) break;
                a.Add(nearest);
            }
        }

        void Resolve(Player p)
        {
            var a = p.action;
            p.action = null;
            if (!p.Alive) return;
            var (primary, life) = a.targets[0];
            bool valid = primary.Valid(life) && Reach(a.origin, primary, a.skill);
            if (!valid && a.skill != 5) return;
            if (a.skill != 5) Splash(a, primary);
            var origin = primary.Valid(life) ? primary.Center : a.aim;
            bool checkedPrimary = false;
            for (int i = 0; i < a.targets.Count; i++)
            {
                var (m, generation) = a.targets[i];
                if (!m.Valid(generation) || (m == primary ? !valid : !Propagates(a, origin, m))) continue;
                float power = Combat.SkillPower(a.skill, i, Vector2.Distance(a.origin, m.Center), a.mastery, a.stats.skillDamageBonus);
                int amount = Combat.RollDamage(a.stats.Attack * power, m.stats.defense, a.stats.Accuracy,
                    m.stats.evasion, true, out bool crit, a.stats.CritChance);
                Hurt(m, p.Id, amount, crit, a.skill);
                if (amount <= 0 || m.hp <= 0 || m == primary && checkedPrimary) continue;
                if (m == primary) checkedPrimary = true;
                float chance = Combat.StatusChance(a.skill, m.def.boss, m.linh);
                if (chance <= 0 || Random.value >= chance) continue;
                if (a.skill < 4)
                {
                    if (m.burnEnd <= combatClock) m.burnNext = combatClock + 1;
                    m.burnEnd = combatClock + 6;
                    m.burner = p.Id;
                    m.burnAttack = a.stats.Attack;
                }
                else if (m.boss != null) m.boss.ApplySlow(3);
                else if (combatClock >= m.protectedUntil)
                {
                    m.frozen = combatClock + 1.5f;
                    m.protectedUntil = m.frozen + 3;
                    m.state = State.Idle;
                }
                m.dirty = true;
            }
        }
    }
}
#endif
