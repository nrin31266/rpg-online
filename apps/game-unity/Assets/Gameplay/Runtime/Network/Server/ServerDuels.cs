#if UNITY_SERVER || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HuyenLo.Probes.Online;
using UnityEngine;
using static HuyenLo.Probes.Network.ServerBackendClient;
using static HuyenLo.Probes.Simulation.ArenaMockZoneManager;

namespace HuyenLo.Probes.Network
{
    public sealed partial class GameTicketAuthenticator
    {
        readonly List<Duel> duels = new();

        sealed class Duel
        {
            public readonly string id = Guid.NewGuid().ToString();
            public Player a, b, winner;
            public IEnumerable<Player> Pair { get { yield return a; yield return b; } }
            public Player Other(Player p) => p == a ? b : a;
            public bool Connected => a.Live && b.Live && !a.isolated && !b.isolated;
            // Live clients send continuous motor frames, including when idle. Transport timeouts
            // alone can report one simultaneous link loss on two different ticks.
            public bool BothSilent(float now) => now - a.lastInput > 2 && now - b.lastInput > 2;
            public bool CanRegenerate => phase is DuelPhase.Prepare or DuelPhase.Active;
            public DuelPhase phase;
            public float end, nextView, nextPulse;
            public bool npc, pulsing;
            public string match, outcome, note;
            public long fee;
            public int stake;
            public OnlineZone arena;
            public Vector2 left, right;
            public Link Link => new() { inviteId = id, matchId = match };
        }

        [Serializable] class Request { public string serverInstanceId = OnlineConfig.ServerInstanceId; }
        [Serializable] sealed class Link : Request { public string inviteId, matchId; }
        [Serializable] sealed class Hold : Request
        {
            public string inviteId;
            public long charAId, charBId, charAGeneration, charBGeneration, revisionA, revisionB, stakeEach;
            public Checkpoint preArenaA, preArenaB;
        }
        [Serializable] class Verdict : Request { public string outcome, matchId; }
        [Serializable] sealed class Victory : Verdict { public long winnerCharacterId; }
#pragma warning disable CS0649
        [Serializable] sealed class Balance
        {
            public long id, gold, revision, checkpointSeq;
            public int journey;
            public bool q9Ready;
        }
        [Serializable] sealed class Receipt
        {
            public bool ok;
            public string inviteId, matchId, phase, outcome;
            public long winnerCharacterId, fee;
            public Balance[] players;
        }
#pragma warning restore CS0649

        void Publish(Duel d)
        {
            float now = Time.realtimeSinceStartup;
            d.nextView = now + .25f;
            foreach (var p in d.Pair)
            {
                if (!Active(p) || d.phase == DuelPhase.Result && p.duel != d) continue;
                var other = d.Other(p);
                bool won = p == d.winner;
                NetworkManager.ServerManager.Broadcast(p.connection, new DuelView {
                    epoch = p.epoch, invite = d.id, stake = d.stake, opponent = other.state.character.name,
                    opponentHp = other.state.checkpoint.hp, maxHp = other.stats.MaxHp, level = other.state.character.level,
                    phase = d.phase == DuelPhase.Sent && p == d.b ? DuelPhase.Received : d.phase,
                    seconds = Mathf.Max(0, Mathf.CeilToInt(d.end - now)), message = d.note,
                    hpUsed = p.hpUsed, mpUsed = p.mpUsed, slowed = combatClock < p.slowUntil,
                    outcome = d.outcome, won = won, fee = d.fee,
                    payout = won ? 2 * d.stake - d.fee : d.winner == null ? d.stake - d.fee / 2 : 0,
                    q9Ready = p.state.quests.Any(q => q.questId == "Q9" && q.state == 3)
                });
            }
        }

        void Phase(Duel d, DuelPhase phase, int seconds = 0)
        {
            d.phase = phase;
            d.end = Time.realtimeSinceStartup + seconds;
            Publish(d);
            Debug.Log($"DUEL a={d.a.Id} b={d.b.Id} phase={phase} world={d.arena.World.GetHashCode()} outcome={d.outcome}");
        }

        static IEnumerator Call(Post<Receipt> post, string route, object request)
        {
            for (int attempt = 0; attempt < 3; attempt++)
            {
                yield return post.Send("pvp/" + route, request);
                if (post.response?.ok == true || post.Permanent) yield break;
                yield return new WaitForSecondsRealtime(.4f * (attempt + 1));
            }
        }

        void ApplyReceipt(Duel d, Receipt r)
        {
            foreach (var p in d.Pair)
            {
                var row = r.players.Single(x => x.id == p.Id);
                var c = p.state.character;
                c.gold = row.gold;
                c.revision = row.revision;
                if (r.winnerCharacterId == p.Id && row.journey > c.journey)
                {
                    p.journey.wins++;
                    p.journey.points += row.journey - c.journey;
                }
                c.journey = row.journey;
                p.seq = p.state.checkpoint.checkpointSeq = row.checkpointSeq;
                if (row.q9Ready) p.state.quests.Single(q => q.questId == "Q9").state = 3;
                SendOwner(p);
                SendInventory(p);
            }
        }

        IEnumerator OpenDuel(Duel d)
        {
            Phase(d, DuelPhase.Holding);
            var a = d.a;
            var b = d.b;
            var hold = new Hold {
                inviteId = d.id, stakeEach = d.stake,
                charAId = a.Id, charAGeneration = a.state.sessionGeneration, revisionA = a.state.character.revision,
                charBId = b.Id, charBGeneration = b.state.sessionGeneration, revisionB = b.state.character.revision,
                preArenaA = a.Save(a.zone, a.Feet), preArenaB = b.Save(b.zone, b.Feet)
            };
            var post = new Post<Receipt>();
            // Reuse exactly the same request until a lost hold response is resolved.
            do { yield return Call(post, "hold", hold); }
            while (post.response == null && !post.Permanent);
            if (post.response?.inviteId != d.id)
            {
                a.duel = b.duel = null;
                duels.Remove(d);
                d.note = "Không giữ được tiền cược";
                Phase(d, DuelPhase.None);
                yield break;
            }
            ApplyReceipt(d, post.response);
            if (!d.Connected || post.response.phase != "HELD") { Finish(d, "SYSTEM_ABORT"); yield break; }
            d.match = Guid.NewGuid().ToString();
            var bind = new Post<Receipt>();
            yield return Call(bind, "bind", d.Link);
            if (!d.Connected || bind.response?.matchId != d.match || bind.response.phase != "HELD")
            { Finish(d, "SYSTEM_ABORT"); yield break; }

            Phase(d, DuelPhase.Loading, 30);
            foreach (var p in d.Pair)
            {
                p.state.checkpoint.hp = p.stats.MaxHp;
                p.state.checkpoint.mp = p.stats.MaxMp;
                p.hpEffect.Stop();
                p.mpEffect.Stop();
                MoveTo(p, d.arena, p == a ? d.left : d.right);
            }
            while (d.Connected && (!Active(a) || !Active(b)) && Time.realtimeSinceStartup < d.end) yield return null;
            if (!d.Connected || !Visible(a, b)) { Finish(d, "SYSTEM_ABORT"); yield break; }
            Phase(d, DuelPhase.Prepare, 10);
            while (d.Connected && Time.realtimeSinceStartup < d.end) yield return null;
            float now = Time.realtimeSinceStartup;
            if (!d.Connected || now - a.lastInput > 2 || now - b.lastInput > 2)
            { Finish(d, "SYSTEM_ABORT"); yield break; }
            Phase(d, DuelPhase.Opening);
            var active = new Post<Receipt>();
            yield return Call(active, "active", d.Link);
            if (!d.Connected || active.response?.phase != "ACTIVE" || active.response.matchId != d.match)
            { Finish(d, "SYSTEM_ABORT"); yield break; }
            d.nextPulse = Time.realtimeSinceStartup + 5;
            Phase(d, DuelPhase.Active, 120);
        }

        IEnumerator Pulse(Duel d)
        {
            d.pulsing = true;
            var post = new Post<Receipt>();
            yield return post.Send("pvp/pulse", d.Link);
            d.pulsing = false;
            d.nextPulse = Time.realtimeSinceStartup + 5;
            if (d.phase == DuelPhase.Active && post.response?.phase != "ACTIVE") Finish(d, "SYSTEM_ABORT");
        }

        void Finish(Duel d, string outcome, Player winner = null)
        {
            if (d.phase is DuelPhase.Settling or DuelPhase.Result) return;
            d.a.action = d.b.action = null;
            Phase(d, DuelPhase.Settling);
            StartCoroutine(Settle(d, outcome, winner));
        }

        IEnumerator Settle(Duel d, string outcome, Player winner)
        {
            while (d.a.Busy || d.b.Busy) yield return null;
            if (d.a.isolated || d.b.isolated) outcome = "SYSTEM_ABORT";
            Verdict verdict = winner == null ? new Verdict() : new Victory { winnerCharacterId = winner.Id };
            verdict.matchId = d.match;
            verdict.outcome = outcome;
            Receipt r;
            do
            {
                var post = new Post<Receipt>();
                if (outcome == "SYSTEM_ABORT") yield return Call(post, "abort", d.Link);
                else yield return Call(post, "settle", verdict);
                if (post.Permanent && d.match != null)
                {
                    // The orphan worker may already have committed a refund.
                    post = new Post<Receipt>();
                    yield return Call(post, "pulse", d.Link);
                }
                r = post.response;
                if (r?.inviteId == d.id && !string.IsNullOrEmpty(r.outcome)) break;
                yield return new WaitForSecondsRealtime(2);
            } while (true);

            ApplyReceipt(d, r);
            d.outcome = r.outcome;
            d.fee = r.fee;
            d.winner = d.Pair.FirstOrDefault(p => p.Id == r.winnerCharacterId);
            Phase(d, DuelPhase.Result, 60);
            while (d.a.duel == d || d.b.duel == d)
            {
                foreach (var p in d.Pair)
                    if (p.duel == d && (p.leave || !p.Live || p.zone != d.arena || Time.realtimeSinceStartup >= d.end))
                        ReturnHome(p);
                yield return null;
            }
            duels.Remove(d);
        }

        void ReturnHome(Player p)
        {
            p.duel = null;
            p.use = null;
            p.slowUntil = 0;
            p.hpEffect.Stop();
            p.mpEffect.Stop();
            p.state.checkpoint.hp = Math.Min(p.stats.MaxHp, p.beforeHp);
            p.state.checkpoint.mp = Math.Min(p.stats.MaxMp, p.beforeMp);
            if (!p.Live) return;
            if (p.zone.id == LuanVoDaiZoneId)
            {
                var town = host.Maps[VanKheZoneId];
                MoveTo(p, town, town.safe);
            }
            else NetworkManager.ServerManager.Broadcast(p.connection,
                new DuelView { epoch = p.epoch, message = "Đã hoàn tiền cược" });
        }
    }
}
#endif
