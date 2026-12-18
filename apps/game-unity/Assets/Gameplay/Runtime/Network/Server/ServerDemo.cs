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
        // Ten seconds at 10 Hz. Allocate once per admission on demo worlds only.
        const int TraceCapacity = 100;
        bool demoEnabled;

        [Serializable] struct MotionSample
        {
            public uint tick, ack;
            public float x, y, vy;
            public bool grounded;
            public int airJumps, hunt;
        }

        sealed partial class Player
        {
            public Queue<MotionSample> trace;

            public void RecordMotion(uint tick)
            {
                if (trace.Count == TraceCapacity) trace.Dequeue();
                var pos = motor.Position;
                trace.Enqueue(new MotionSample {
                    tick = tick, ack = inputs.Acknowledged, x = pos.x, y = pos.y,
                    vy = motor.Velocity.y, grounded = motor.Grounded, airJumps = motor.AirJumpCount,
                    hunt = huntSequence
                });
            }
        }

        [Serializable] sealed class DemoState
        {
            public long characterId, generation, revision, gold;
            public string name, map;
            public int epoch, level, classId, hp, mp, pending;
            public bool busy, reconnecting, dueling;
            public uint acknowledged, request;
            public float x, y, leaseSeconds;
            public string quest;
            public int step;
        }

        [Serializable] sealed class DemoSnapshot
        {
            public string serverId = OnlineConfig.ServerInstanceId;
            public uint tick;
            public DemoState[] players;
        }

#pragma warning disable CS0649
        [Serializable] sealed class SupportRequest
        {
            public string id, action, map;
            public int epoch;
            public long characterId, generation, revision;
        }
        [Serializable] sealed class Inbox { public SupportRequest[] commands; }
#pragma warning restore CS0649
        [Serializable] sealed class Rejection { public string id, reason; }

        static bool CanSupport(Player p) => Active(p) && p.Alive && p.duel == null && p.invite == null &&
            p.zone.id != LuanVoDaiZoneId && !p.Busy && !p.writing && !p.use.HasValue && !p.reviving &&
            !p.savingDeath && !p.rotating && p.action == null && Time.realtimeSinceStartup < p.leaseUntil;

        static DemoState DescribePlayer(Player p)
        {
            var c = p.state.character;
            var q = ActiveQuest(p);
            Vector2 pos = p.motor ? p.Feet : Vector2.zero;
            return new DemoState {
                x = pos.x, y = pos.y, acknowledged = p.inputs?.Acknowledged ?? 0, request = p.lastRequest,
                quest = q?.id ?? "", step = q == null ? 0 : q.group + 1,
                leaseSeconds = Mathf.Max(0, p.leaseUntil - Time.realtimeSinceStartup),
                reconnecting = p.detached, dueling = p.duel != null || p.invite != null,
                characterId = c.id, generation = p.state.sessionGeneration, revision = c.revision,
                gold = c.gold, epoch = p.epoch, name = c.name, map = p.zone.id, level = c.level,
                classId = c.classId, hp = p.state.checkpoint.hp, mp = p.state.checkpoint.mp,
                busy = !CanSupport(p), pending = p.mutations.Count
            };
        }

        IEnumerator PollDemo()
        {
            var wait = new WaitForSecondsRealtime(2);
            while (host.Ready && economyReady && NetworkManager.IsServerStarted)
            {
                var poll = new Post<Inbox>();
                yield return poll.Send("demo/poll", new DemoSnapshot {
                    tick = tick, players = writers.Values.Where(p => p.zone && p.state != null).Select(DescribePlayer).ToArray()
                });
                foreach (var cmd in poll.response?.commands ?? Array.Empty<SupportRequest>())
                {
                    string reason = Support(cmd);
                    if (reason != null)
                        yield return new Post<Ack>().Send("demo/refuse", new Rejection { id = cmd.id, reason = reason });
                }
                yield return wait;
            }
        }

        string Support(SupportRequest cmd)
        {
            if (!Guid.TryParseExact(cmd.id, "D", out _) || !writers.TryGetValue(cmd.characterId, out var p) ||
                !Active(p) || p.epoch != cmd.epoch || p.zone.id != cmd.map ||
                p.state.sessionGeneration != cmd.generation || p.state.character.revision != cmd.revision) return "changed";
            if (!CanSupport(p)) return "busy";
            // The operator can rescue a stuck player, never grant progression or resources.
            // Check again here in case an older backend still has queued commands.
            if (cmd.action != "safe" || p.zone.id == VanKheZoneId) return "ineligible";

            var destination = host.Maps[VanKheZoneId];
            var change = Draft(p);
            change.commandId = cmd.id;
            change.quests = Array.Empty<Quest>();
            change.items = p.state.items;
            change.checkpoint = p.Save(destination, destination.safe);
            p.moving = true;
            p.motor.GetComponent<Rigidbody2D>().simulated = false;
            p.mutations.Enqueue(change);
            StartCoroutine(CommitInventory(p, change, "", false, null, returnToVillage: true));
            return null;
        }
    }
}
#endif
