#if UNITY_SERVER || UNITY_EDITOR
using System.Linq;
using HuyenLo.Gameplay.Domain;
using UnityEngine;
using Combat = HuyenLo.Probes.BambooProbeCombatSession;

namespace HuyenLo.Probes.Network
{
    public sealed partial class GameTicketAuthenticator
    {
        void StepDuels()
        {
            float now = Time.realtimeSinceStartup;
            if (tick % 500 == 0)
                foreach (long id in chatUntil.Where(kv => kv.Value <= now).Select(kv => kv.Key).ToArray())
                    chatUntil.Remove(id);
            foreach (var p in players.Values)
            {
                var offer = p.invite;
                if (offer == null || offer.a != p) continue;
                if (now >= offer.end) CancelInvite(p, "Lời mời đã hết hạn");
                else if (now >= offer.nextView) Publish(offer);
            }
            foreach (var d in duels)
            {
                if (now >= d.nextView) Publish(d);
                if (d.phase != DuelPhase.Active) continue;
                var a = d.a;
                var b = d.b;
                if (a.isolated || b.isolated || (!d.Connected || now >= d.end) && d.BothSilent(now))
                { Finish(d, "SYSTEM_ABORT"); continue; }
                if (d.Connected)
                {
                    // Neither queued impact is discarded because the other participant hit first.
                    Impact(a, b);
                    Impact(b, a);
                }
                var result = OnlineDuelRules.ResolveTick((a.Id, a.Live, a.state.checkpoint.hp),
                    (b.Id, b.Live, b.state.checkpoint.hp), now >= d.end);
                if (result.outcome != null)
                    Finish(d, result.outcome, result.winner == a.Id ? a : result.winner == b.Id ? b : null);
                else if (now >= d.nextPulse && !d.pulsing) StartCoroutine(Pulse(d));
            }
        }

        static bool InReach(Vector2 from, Player target, int skill) =>
            Mathf.Abs(target.Center.y - from.y) <= Combat.SkillVerticalLimit(skill) &&
            Vector2.Distance(from, target.Center) <= Combat.Skills[skill].range &&
            target.zone.ClearPath(from, target.Center);

        void Attack(Player p, Player target, int skill)
        {
            if (!Visible(p, target) || p.zone != p.duel.arena || !p.Alive || !target.Alive ||
                combatClock < p.nextCast || !CanCast(p, skill)) return;
            p.nextCast = combatClock + .06f;
            if (InReach(p.Center, target, skill)) Begin(p, null, skill, target);
        }

        void Impact(Player p, Player target)
        {
            if (p.slowUntil > 0 && combatClock >= p.slowUntil)
            {
                p.motor.EquipmentMoveSpeedMultiplier = p.profile.player.speed;
                p.slowUntil = 0;
            }
            var cast = p.action;
            if (cast == null || combatClock < cast.hitAt) return;
            p.action = null;
            if (!InReach(cast.origin, target, cast.skill)) return;
            bool landed = false;
            for (int i = 0; i < (cast.skill == 5 ? Combat.Skills[5].cap : 1); i++)
            {
                float power = Combat.SkillPower(cast.skill, i, Vector2.Distance(cast.origin, target.Center),
                    cast.mastery, cast.stats.skillDamageBonus);
                int damage = Combat.RollDamage(OnlineDuelRules.DamageScale * cast.stats.Attack * power, target.stats.Defense,
                    cast.stats.Accuracy, target.stats.Evasion, true, out bool critical, cast.stats.CritChance);
                landed |= damage > 0;
                var cp = target.state.checkpoint;
                cp.hp = Mathf.Max(0, cp.hp - damage);
                foreach (var viewer in p.duel.Pair)
                    NetworkManager.ServerManager.Broadcast(viewer.connection, new DamagePopupRpc {
                        epoch = viewer.epoch, slot = -1, player = target.profile.player.spawn,
                        life = damage > 0 ? cast.skill + 1 : 0,
                        position = target.Center, amount = damage, critical = critical, fromOwner = viewer == p
                    });
                if (cp.hp == 0) break;
            }
            if (landed && (cast.skill == 6 || cast.skill == 5 && Random.value < .02f))
            {
                target.slowUntil = combatClock + 1.5f;
                target.motor.EquipmentMoveSpeedMultiplier = target.profile.player.speed * .75f;
            }
            SendOwner(target);
        }
    }
}
#endif
