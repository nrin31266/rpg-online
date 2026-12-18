#if UNITY_SERVER || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Scened;
using FishNet.Transporting;
using HuyenLo.Probes.Online;
using HuyenLo.Probes.Simulation;
using UnityEngine;
using static HuyenLo.Probes.Network.ServerBackendClient;

namespace HuyenLo.Probes.Network
{
    public sealed partial class GameTicketAuthenticator
    {
        const float GraceSeconds = 15f, SilenceSeconds = 3f;
        sealed partial class Player
        {
            public string token;
            public bool detached, rotating, changingGeneration, rejoining, leaving, renewing, savingDeath, reviving;
            public float lastSeen, graceUntil, protectedUntil;
            public long deathSeq;
        }

        [Serializable] class Rotation
        {
            public string serverInstanceId = OnlineConfig.ServerInstanceId, commandId = Guid.NewGuid().ToString();
            public long characterId, sessionGeneration;
        }

        [Serializable] sealed class Revival : Rotation
        {
            public long expectedRevision, deathSeq, scrollId;
            public Checkpoint checkpoint;
        }

        readonly List<Player> timedOut = new();

        void RegisterRecovery(NetworkManager manager)
        {
            manager.ServerManager.RegisterBroadcast<ReconnectTicket>(Resume, false);
            manager.ServerManager.RegisterBroadcast<DeathReviveIntent>(Revive);
            manager.ServerManager.RegisterBroadcast<SessionPulse>((c, msg, _) =>
            {
                if (!players.TryGetValue(c.ClientId, out var p) || msg.epoch != p.epoch || !Active(p)) return;
                p.lastSeen = Time.realtimeSinceStartup;
                manager.ServerManager.Broadcast(c, msg, true, Channel.Unreliable);
            });
            manager.ServerManager.RegisterBroadcast<LeaveSession>((c, msg, _) =>
            {
                if (!players.TryGetValue(c.ClientId, out var p) || msg.epoch != p.epoch) return;
                p.leaving = true;
                c.Disconnect(false);
            });
        }

        // A connection can disappear while the actor is still a valid AI target.
        static bool InWorld(Player p) => !p.closed && !p.isolated && p.ready && !p.moving && p.zone &&
            (p.detached || p.rejoining || Active(p));

        void IssueToken(Player p)
        {
            p.lastSeen = Time.realtimeSinceStartup;
            p.token = Guid.NewGuid().ToString("N");
            NetworkManager.ServerManager.Broadcast(p.connection, new ReconnectTicket {
                characterId = p.Id, sessionGeneration = p.state.sessionGeneration, token = p.token
            });
        }

        void CheckConnections(float now)
        {
            foreach (var p in writers.Values)
            {
                if (p.detached)
                {
                    if (!p.rotating && (p.isolated || now >= p.graceUntil)) timedOut.Add(p);
                }
                else if (p.Live && (p.rejoining ? now >= p.deadline :
                    p.ready && !p.moving && now - p.lastSeen >= SilenceSeconds))
                    timedOut.Add(p);
            }
            foreach (var p in timedOut)
            {
                if (p.detached) CloseWriter(p);
                else if (p.Live) p.connection.Disconnect(true);
            }
            timedOut.Clear();
        }

        void Resume(NetworkConnection c, ReconnectTicket ticket, Channel channel)
        {
            if (!players.TryGetValue(c.ClientId, out var candidate) || candidate.claiming) return;
            float now = Time.realtimeSinceStartup;
            if (!writers.TryGetValue(ticket.characterId, out var p) || !p.detached || p.rotating ||
                p.isolated || p.duel != null || now >= p.graceUntil || now >= p.leaseUntil ||
                string.IsNullOrEmpty(p.token) || ticket.token != p.token || ticket.sessionGeneration != p.state.sessionGeneration)
            {
                c.Disconnect(true);
                return;
            }
            candidate.claiming = p.rotating = true;
            StartCoroutine(Rebind(p, candidate));
        }

        IEnumerator Rebind(Player p, Player candidate)
        {
            // Never move a debit, death save or in-flight reward into a different generation.
            while (p.Busy || p.writing || p.renewing || p.savingDeath || p.reviving)
            {
                if (!candidate.Live || Time.realtimeSinceStartup >= p.graceUntil) break;
                yield return null;
            }
            if (!candidate.Live || p.isolated || Time.realtimeSinceStartup >= p.graceUntil)
            {
                p.rotating = false;
                if (candidate.Live) candidate.connection.Disconnect(true);
                yield break;
            }
            var cmd = new Rotation { characterId = p.Id, sessionGeneration = p.state.sessionGeneration };
            var call = new Post<Ack>();
            p.changingGeneration = true;
            yield return Submit("leases/resume", cmd, call);
            p.changingGeneration = false;
            p.rotating = false;
            if (call.response?.ok != true || call.response.sessionGeneration != cmd.sessionGeneration + 1)
            {
                p.isolated = true;
                if (candidate.Live) candidate.connection.Disconnect(true);
                yield break;
            }
            p.state.sessionGeneration = call.response.sessionGeneration;
            p.leaseUntil = Time.realtimeSinceStartup + 75;
            p.token = null;
            if (!candidate.Live || Time.realtimeSinceStartup >= p.graceUntil)
            {
                if (candidate.Live) candidate.connection.Disconnect(true);
                CloseWriter(p);
                yield break;
            }

            var c = candidate.connection;
            p.connection = c;
            players[c.ClientId] = p;
            p.detached = false;
            p.rejoining = true;
            p.deadline = Time.realtimeSinceStartup + 15;
            p.epoch++;
            // Observers keep this spawn through reconnect. Carry its hunt sequence into admission.
            p.inputs = new InputQueue();
            OnAuthenticationResult?.Invoke(c, true);
            if (!p.Live) yield break;
            var data = new SceneLoadData(p.zone.gameObject.scene);
            data.Options.AutomaticallyUnload = false;
            NetworkManager.SceneManager.LoadConnectionScenes(c, data);
            Debug.Log($"RESUME id={p.Id} generation={p.state.sessionGeneration} epoch={p.epoch}");
        }

        void RestoreView(Player p)
        {
            NetworkManager.ServerManager.Broadcast(p.connection, new CombatTimers {
                epoch = p.epoch, cooldowns = p.cooldown.Select(t => Mathf.Max(0, t - combatClock)).ToArray()
            });
            foreach (var key in p.personal.Keys.ToArray())
            {
                var entry = p.personal[key];
                if (entry.view.expires <= UtcSeconds) { HideRight(p, key, false); continue; }
                entry.view.epoch = p.epoch;
                p.personal[key] = entry;
                NetworkManager.ServerManager.Broadcast(p.connection, entry.view);
            }
        }

        const string Scroll = "util_hoi_sinh_phu";
        static bool IsScroll(InventoryEntry item) => item.location == 0 && item.templateId == Scroll && item.quantity > 0;

        void ShowDeath(Player p, string notice = "")
        {
            if (!Active(p) || p.Alive || p.duel != null || p.savingDeath) return;
            NetworkManager.ServerManager.Broadcast(p.connection, new DeathOptions {
                epoch = p.epoch, deathSeq = p.deathSeq, notice = notice,
                scrolls = p.state.items.Where(IsScroll).Sum(i => i.quantity)
            });
        }

        void Revive(NetworkConnection c, DeathReviveIntent msg, Channel channel)
        {
            if (!players.TryGetValue(c.ClientId, out var p) || !Active(p) || msg.epoch != p.epoch ||
                p.Alive || p.deathSeq != msg.deathSeq || p.duel != null || p.isolated ||
                p.savingDeath || p.reviving || p.leaseUntil <= Time.realtimeSinceStartup) return;
            if (p.Busy || p.writing) { ShowDeath(p, "Chờ giao dịch trước"); return; }
            int slot = msg.scroll ? Array.FindIndex(p.state.items, IsScroll) : -1;
            if (msg.scroll && slot < 0) { ShowDeath(p, "Không có Hồi Sinh Phù"); return; }
            StartCoroutine(CommitRevive(p, slot));
        }

        IEnumerator CommitRevive(Player p, int slot)
        {
            p.reviving = true;
            bool here = slot >= 0;
            var target = here ? p.zone : host.Maps[ArenaMockZoneManager.VanKheZoneId];
            var feet = here ? p.Feet : target.safe;
            var cp = p.Save(target, feet);
            cp.hp = here ? Math.Max(1, (p.stats.MaxHp + 1) / 2) : p.stats.MaxHp;
            cp.mp = here ? (p.stats.MaxMp + 1) / 2 : p.stats.MaxMp;
            var cmd = new Revival {
                characterId = p.Id, sessionGeneration = p.state.sessionGeneration, checkpoint = cp,
                expectedRevision = p.state.character.revision, deathSeq = p.deathSeq,
                scrollId = here ? p.state.items[slot].id : 0
            };
            var call = new Post<Result>();
            yield return Submit("revive", cmd, call);
            p.reviving = false;
            if (call.response?.ok != true || call.response.newRevision != cmd.expectedRevision + 1)
            {
                Isolate(p, "revive " + call.status);
                yield break;
            }
            if (here && --p.state.items[slot].quantity == 0)
                p.state.items = p.state.items.Where(i => i.id != cmd.scrollId).ToArray();
            p.state.character.revision = call.response.newRevision;
            p.state.checkpoint = cp;
            p.profile.player.hp = cp.hp;
            p.protectedUntil = combatClock + 2;
            p.deathSeq = 0;
            if (!p.Live && target != p.zone)
            {
                p.moving = true;
                p.graceUntil = 0;
                yield break;
            }
            if (p.closed) yield break;
            if (target != p.zone) { MoveTo(p, target, feet); yield break; }
            if (!here) p.motor.PlaceOnGround(feet, resetCombat: false);
            p.motor.GetComponent<Rigidbody2D>().simulated = true;
            SendOwner(p);
            SendInventory(p);
        }
    }
}
#endif
