#if UNITY_SERVER || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FishNet.Authenticating;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Scened;
using FishNet.Transporting;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Simulation;
using UnityEngine;
using static HuyenLo.Probes.Network.ServerBackendClient;

namespace HuyenLo.Probes.Network
{
    public sealed partial class GameTicketAuthenticator : Authenticator
    {
        public override event Action<NetworkConnection, bool> OnAuthenticationResult;
        readonly ServerZonePhysicsHost host = new();
        readonly Dictionary<int, Player> players = new();
        readonly Dictionary<long, Player> writers = new();
        uint tick;
        // 2/3 tick spacing on the fixed 50 Hz simulation clock.
        bool SnapshotTick => tick % 5 is 0 or 2;

        sealed partial class Player
        {
            public NetworkConnection connection;
            public Aggregate state;
            public OnlineZone zone;
            public BambooProbeMotor motor;
            public int epoch;
            public bool claiming, ready, closed, writing, moving;
            public float deadline, nextInspect, nextTravel, lastInput, nextReport;
            public InputQueue inputs;
            public byte huntSequence;
            public InspectResult profile;
            public NetworkPlayerSnapshot previousPose;
            public long seq;
            public long Id => state.character.id;
            public bool Live => !closed && !detached && connection.IsActive;
            public Checkpoint Save(OnlineZone target, Vector2 position) => new Checkpoint {
                characterId = Id, sessionGeneration = state.sessionGeneration, checkpointSeq = ++seq,
                hp = state.checkpoint.hp, mp = state.checkpoint.mp, mapId = target.id,
                safeX = position.x, safeY = position.y
            };
        }

        public override void InitializeOnce(NetworkManager manager)
        {
            base.InitializeOnce(manager);
            manager.ServerManager.RegisterBroadcast<TicketProof>(Proof, false);
            manager.ServerManager.RegisterBroadcast<InspectQueryRpc>(Inspect);
            RegisterRecovery(manager);
            RegisterCombat(manager);
            manager.ServerManager.RegisterBroadcast<ChatIntent>((c, msg, _) => Chat(c, msg));
            manager.ServerManager.RegisterBroadcast<DuelIntent>((c, msg, _) => DuelCommand(c, msg));
            RegisterEconomy(manager);
            manager.ServerManager.RegisterBroadcast<QuestIntent>((c, msg, _) => QuestAction(c, msg));
            manager.ServerManager.RegisterBroadcast<MovementIntent>(Input);
            manager.ServerManager.RegisterBroadcast<DiagnosticMarker>(MarkReport);
            manager.ServerManager.RegisterBroadcast<DevTravelIntent>(Travel);
            manager.ServerManager.RegisterBroadcast<ZoneTransferIntent>(Transfer);
            manager.ServerManager.OnRemoteConnectionState += Remote;
            manager.SceneManager.OnClientPresenceChangeEnd += Presence;
            if (Environment.GetEnvironmentVariable("HUYENLO_TICK_STATS") == "1")
                manager.TimeManager.OnTick += MeasuredTick;
            else manager.TimeManager.OnTick += Tick;
            StartCoroutine(host.Boot(manager));
        }

        public override void OnRemoteConnection(NetworkConnection connection)
        {
            if (!host.Ready || !economyReady) { connection.Disconnect(true); return; }
            players.Add(connection.ClientId, new Player { connection = connection, deadline = Time.realtimeSinceStartup + 15 });
        }

        void Proof(NetworkConnection c, TicketProof proof, Channel channel)
        {
            if (!players.TryGetValue(c.ClientId, out var p) || p.claiming || p.closed) return;
            if (!Guid.TryParse(proof.ticketId, out _) || proof.characterId <= 0 || quarantined.Contains(proof.characterId))
            { c.Disconnect(true); return; }
            p.claiming = true;
            StartCoroutine(ClaimTicket(p, proof));
        }

        IEnumerator ClaimTicket(Player p, TicketProof proof)
        {
            var request = new Post<Aggregate>();
            yield return request.Send("leases/claim", new Claim { ticketId = proof.ticketId, characterId = proof.characterId });
            var state = request.response;
            if (state?.character?.id != proof.characterId || state.sessionGeneration < 1 || state.checkpoint == null ||
                state.attributes == null || state.items == null)
            {
                if (p.Live) OnAuthenticationResult?.Invoke(p.connection, false);
                yield break;
            }
            p.state = state;
            p.leaseUntil = Time.realtimeSinceStartup + 75;
            state.checkpoint.hp = Math.Max(0, state.checkpoint.hp);
            state.checkpoint.mp = Math.Max(0, state.checkpoint.mp);
            p.seq = state.checkpoint.checkpointSeq;
            if (!p.Alive) p.deathSeq = p.seq;
            if (!p.Live || !writers.TryAdd(p.Id, p))
            {
                if (p.Live) p.connection.Disconnect(true);
                else yield return ReleasePlayer(p, null);
                yield break;
            }
            p.zone = host.Recover(state.checkpoint, out var feet);
            RestoreFood(p, state.food);
            p.motor = OnlineZone.Spawn(p.zone, feet);
            if (!p.motor) { p.connection.Disconnect(true); yield break; }
            OnAuthenticationResult?.Invoke(p.connection, true);
            if (!p.Live) yield break;
            Load(p);
            StartCoroutine(Renew(p));
            StartCoroutine(PeriodicSave(p));
        }

        void Load(Player p)
        {
            p.epoch++;
            p.huntSequence = 0;
            p.ready = false;
            p.deadline = Time.realtimeSinceStartup + 60;
            p.inputs = new InputQueue();
            PrepareCombat(p);
            p.profile.player.spawn = ++nextSpawn;
            p.motor.EquipmentMoveSpeedMultiplier = p.profile.player.speed;
            p.motor.GetComponent<Rigidbody2D>().simulated = false;
            var data = new SceneLoadData(p.zone.gameObject.scene);
            data.Options.AutomaticallyUnload = false;
            NetworkManager.SceneManager.LoadConnectionScenes(p.connection, data);
        }

        void Presence(ClientPresenceChangeEventArgs change)
        {
            if (!change.Added || !players.TryGetValue(change.Connection.ClientId, out var p) ||
                !p.Live || !p.zone || change.Scene != p.zone.gameObject.scene || p.ready && !p.rejoining) return;
            bool resumed = p.rejoining;
            p.rejoining = false;
            p.trace = demoEnabled ? new Queue<MotionSample>(TraceCapacity) : null;
            p.ready = true;
            p.motor.GetComponent<Rigidbody2D>().simulated = p.state.checkpoint.hp > 0;
            // An actor at the same anchor must not eject another player from the floor.
            foreach (var other in writers.Values)
                if (other != p && other.ready && other.zone == p.zone && other.motor)
                    Physics2D.IgnoreCollision(p.motor.GetComponent<Collider2D>(), other.motor.GetComponent<Collider2D>());
            IssueToken(p);
            NetworkManager.ServerManager.Broadcast(p.connection, new WorldAdmission {
                epoch = p.epoch, map = p.zone.id, position = p.motor.Position,
                owner = p.profile.player, huntSequence = p.huntSequence
            });
            foreach (var other in writers.Values)
            {
                if (!Visible(p, other)) continue;
                Join(p, other);
                if (!resumed && Active(other)) Join(other, p);
            }
            SendCombatBaseline(p);
            SendInventory(p);
            SendGround(p);
            if (resumed) RestoreView(p);
            PresentRights(p, !resumed);
            ShowDeath(p);
            Debug.Log($"ADMIT id={p.Id} zone={p.zone.id} epoch={p.epoch} pos={p.motor.Position}");
        }

        uint nextSpawn;
        static bool Active(Player p) => p.Live && !p.rejoining && !p.leaving && !p.isolated && p.ready && !p.moving && p.zone &&
            p.connection.Scenes.Contains(p.zone.gameObject.scene);

        static bool Visible(Player viewer, Player target) =>
            viewer != target && Active(viewer) && InWorld(target) && viewer.zone == target.zone;

        NetworkPlayerSnapshot Sample(Player p, int recipientEpoch) => new NetworkPlayerSnapshot {
            epoch = recipientEpoch, tick = tick, spawn = p.profile.player.spawn, huntSequence = p.huntSequence,
            position = p.motor.Position, velocity = p.motor.Velocity, grounded = p.motor.Grounded,
            facing = p.motor.Facing, hp = p.state.checkpoint.hp, onWater = p.motor.OnWaterSurface,
            submerged = p.motor.Submerged
        };

        void Join(Player viewer, Player target)
        {
            NetworkManager.ServerManager.Broadcast(viewer.connection, new PlayerPresence {
                epoch = viewer.epoch, joined = true, spawn = target.profile.player.spawn,
                player = target.profile.player, initial = Sample(target, viewer.epoch)
            });
        }

        void Depart(Player target)
        {
            if (!target.ready) return;
            target.ready = false;
            foreach (var viewer in players.Values)
                if (viewer != target && Active(viewer) && viewer.zone == target.zone)
                    NetworkManager.ServerManager.Broadcast(viewer.connection, new PlayerPresence {
                        epoch = viewer.epoch, spawn = target.profile.player.spawn
                    });
        }

        void Inspect(NetworkConnection c, InspectQueryRpc request, Channel channel)
        {
            if (!players.TryGetValue(c.ClientId, out var viewer) || request.epoch != viewer.epoch ||
                !Active(viewer) || Time.unscaledTime < viewer.nextInspect) return;
            viewer.nextInspect = Time.unscaledTime + .15f;
            foreach (var other in players.Values)
            {
                if (other.profile.player.spawn != request.spawn || !Visible(viewer, other)) continue;
                var result = other.profile;
                result.epoch = viewer.epoch;
                result.request = request.request;
                result.player.hp = other.state.checkpoint.hp;
                result.mp = other.state.checkpoint.mp;
                NetworkManager.ServerManager.Broadcast(c, result);
                return;
            }
        }

        [Serializable]
        sealed class Incident
        {
            public string id, map;
            public long characterId, generation;
            public uint serverTick, acknowledged;
            public int epoch;
            public MotionSample[] trace;
        }

        void MarkReport(NetworkConnection c, DiagnosticMarker marker, Channel channel)
        {
            if (!players.TryGetValue(c.ClientId, out var p) || !Active(p) || p.epoch != marker.epoch ||
                Time.realtimeSinceStartup < p.nextReport || !Guid.TryParseExact(marker.id, "N", out var key) ||
                key == Guid.Empty) return;
            p.nextReport = Time.realtimeSinceStartup + 10;
            var incident = new Incident {
                id = key.ToString("N"), map = p.zone.id, characterId = p.Id,
                generation = p.state.sessionGeneration, serverTick = tick, acknowledged = p.inputs.Acknowledged,
                epoch = p.epoch, trace = p.trace?.ToArray()
            };
            Debug.Log($"REPORT id={incident.id} actor={p.Id} zone={p.zone.id} tick={tick} ack={incident.acknowledged}");
            StartCoroutine(new Post<Ack>().Send("world/incident", incident));
        }

        void Input(NetworkConnection c, MovementIntent input, Channel channel)
        {
            if (!players.TryGetValue(c.ClientId, out var p) || !Active(p) ||
                p.epoch != input.epoch || p.state.checkpoint.hp <= 0) return;
            p.inputs.Push(input.older);
            p.inputs.Push(input.previous);
            if (p.inputs.Push(input.current))
                p.lastSeen = p.lastInput = Time.realtimeSinceStartup;
            // Keep acknowledging fresh ticks for liveness, but never carry a
            // pre-fight press, burst or repeated direction across the ACTIVE ACK.
            if (p.duel != null && p.duel.phase != DuelPhase.Active) p.inputs.DiscardPending();
        }

        // Opt-in wall time of the Dedicated gameplay step, excluding transport and logging.
        long[] tickTimes;
        int recorded;
        void MeasuredTick()
        {
            tickTimes ??= new long[250];
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            Tick();
            tickTimes[recorded++] = System.Diagnostics.Stopwatch.GetTimestamp() - start;
            if (recorded < tickTimes.Length) return;
            Array.Sort(tickTimes);
            double ms = 1000d / System.Diagnostics.Stopwatch.Frequency;
            Debug.Log($"SIM tick={tick} players={writers.Count} p95ms={tickTimes[237] * ms:F3} p99ms={tickTimes[247] * ms:F3}");
            recorded = 0;
        }

        void Tick()
        {
            if (!host.Ready) return;
            float dt = (float)NetworkManager.TimeManager.TickDelta;
            float now = Time.realtimeSinceStartup;
            CheckConnections(now);
            foreach (var p in players.Values)
            {
                if (!p.Live) continue;
                if (!p.ready)
                {
                    if (now > p.deadline) p.connection.Disconnect(true);
                    continue;
                }
                if (!Active(p) || !p.Alive) continue;
                var input = p.inputs.Next();
                if (p.duel != null) input.runMode = 0;
                if (combatClock < p.lockUntil || p.duel != null && p.duel.phase != DuelPhase.Active) input = default;
                input.Apply(p.motor);
            }
            foreach (var p in writers.Values)
                if ((p.detached || p.rejoining) && InWorld(p) && p.Alive)
                    default(MoveInputPayload).Apply(p.motor);
            host.Step(dt);
            tick++;
            StepEconomy();
            StepCombat(dt);
            StepDuels();
            // Preserve full precision and the existing 25 Hz owner correction cadence.
            if (tick % 2 == 0)
                foreach (var p in players.Values)
                    if (Active(p))
                        NetworkManager.ServerManager.Broadcast(p.connection, new AuthoritativeMotorState {
                            epoch = p.epoch, tick = tick, acknowledged = p.inputs.Acknowledged,
                            huntSequence = p.huntSequence, state = p.motor.CaptureMotor()
                        }, true, Channel.Unreliable);
            if (!SnapshotTick) return;
            foreach (var p in writers.Values)
            {
                if (!InWorld(p)) continue;
                if (p.trace != null && tick % 5 == 0 && Active(p)) p.RecordMotion(tick);
                var sample = Sample(p, 0);
                if (tick % 25 != 0 && sample.SamePose(p.previousPose)) continue;
                p.previousPose = sample;
                foreach (var viewer in players.Values)
                    if (Visible(viewer, p))
                    {
                        sample.epoch = viewer.epoch;
                        NetworkManager.ServerManager.Broadcast(viewer.connection, sample, true, Channel.Unreliable);
                    }
            }
        }

        void Travel(NetworkConnection c, DevTravelIntent intent, Channel channel)
        {
            if (!Actor(c, intent.epoch, out var p) || p.writing || p.Busy || p.use.HasValue ||
                p.zone.id == ArenaMockZoneManager.LuanVoDaiZoneId || combatClock < p.nextTravel ||
                string.IsNullOrEmpty(intent.map) || !host.Maps.TryGetValue(intent.map, out var target) ||
                target == p.zone || target.id == ArenaMockZoneManager.LuanVoDaiZoneId) return;
            p.nextTravel = combatClock + 1;
            CancelInvite(p);
            StartCoroutine(Write(p, target, target.safe));
        }

        void Transfer(NetworkConnection c, ZoneTransferIntent intent, Channel channel)
        {
            if (!players.TryGetValue(c.ClientId, out var p) || !Active(p) || p.writing || p.Busy || p.use.HasValue || p.epoch != intent.epoch ||
                p.duel != null || p.state.checkpoint.hp <= 0 || string.IsNullOrEmpty(intent.exitId)) return;
            foreach (var exit in p.zone.exits)
            {
                bool gate = exit.destination == "mock_coancamdia";
                bool legacy = gate && p.state.quests.Any(q => q.questId == "Q12" && q.state is 2 or 3 or 4);
                string prerequisite = gate ? (legacy ? null : "Q11") : exit.quest;
                if (exit.destination == ArenaMockZoneManager.LuanVoDaiZoneId || exit.id != intent.exitId || !WorldInteractableSession.InsideExit(p.motor.Position, exit.feet) ||
                    p.state.character.level < (gate ? 17 : exit.level) || (!string.IsNullOrEmpty(prerequisite) &&
                    p.state.quests?.Any(q => q.questId == prerequisite && q.state == (int)QuestState.Completed) != true)) continue;
                var target = host.Maps[exit.destination];
                if (!target.Ground(exit.arrival, out var feet)) feet = target.safe;
                CancelInvite(p);
                StartCoroutine(Write(p, target, feet));
                return;
            }
        }

        IEnumerator Write(Player p, OnlineZone target, Vector2 feet)
        {
            p.writing = true;
            p.moving = target != p.zone;
            if (p.moving) p.motor.GetComponent<Rigidbody2D>().simulated = false;
            var cp = p.Save(target, feet);
            var post = new Post<Ack>();
            for (int attempt = 0; attempt < 3; attempt++)
            {
                yield return post.Send("checkpoints", cp);
                if (post.response != null || post.Permanent) break;
                yield return new WaitForSecondsRealtime(.25f * (attempt + 1));
            }
            if (post.response?.ok != true || post.response.checkpointSeq != cp.checkpointSeq)
            {
                // An unknown result must never be overwritten by a logout from the old map.
                p.writing = false;
                p.leaving = true;
                if (p.Live) p.connection.Disconnect(true);
                else p.graceUntil = 0;
                yield break;
            }
            // A periodic save may complete after the next hit. Keep live vitals.
            cp.hp = p.state.checkpoint.hp;
            cp.mp = p.state.checkpoint.mp;
            p.state.checkpoint = cp;
            p.writing = false;
            if (!p.Live || !p.moving) yield break;
            MoveTo(p, target, feet);
        }

        void MoveTo(Player p, OnlineZone target, Vector2 feet)
        {
            Depart(p);
            var old = new SceneUnloadData(p.zone.gameObject.scene);
            old.Options.Mode = UnloadOptions.ServerUnloadMode.KeepUnused;
            NetworkManager.SceneManager.UnloadConnectionScenes(p.connection, old);
            Destroy(p.motor.gameObject);
            p.zone = target;
            p.motor = OnlineZone.Spawn(target, feet);
            if (!p.motor) { p.connection.Disconnect(true); return; }
            p.moving = false;
            Load(p);
        }

        IEnumerator SaveDeath(Player p)
        {
            // Serialize with an in-flight periodic checkpoint. Logout already takes a final snapshot.
            p.savingDeath = true;
            while ((p.writing || p.Busy || p.changingGeneration) && !p.closed) yield return null;
            if (InWorld(p) && !p.Alive && p.zone.id != ArenaMockZoneManager.LuanVoDaiZoneId)
            {
                yield return Write(p, p.zone, p.motor.Position);
                p.deathSeq = p.state.checkpoint.checkpointSeq;
            }
            p.savingDeath = false;
            ShowDeath(p);
        }

        IEnumerator Renew(Player p)
        {
            var interval = new WaitForSecondsRealtime(30);
            while (!p.closed)
            {
                yield return interval;
                while (p.rotating && !p.closed) yield return null;
                if (p.closed) yield break;
                p.renewing = true;
                var post = new Post<Ack>();
                yield return post.Send("leases/heartbeat", new Heartbeat {
                    leases = new[] { new Lease { characterId = p.Id, sessionGeneration = p.state.sessionGeneration } }
                });
                p.renewing = false;
                if (p.closed) yield break;
                if (post.response?.renewed != 1)
                {
                    p.leaving = true;
                    if (p.Live) p.connection.Disconnect(true);
                    else p.graceUntil = 0;
                    yield break;
                }
                p.leaseUntil = Time.realtimeSinceStartup + 75;
            }
        }

        IEnumerator PeriodicSave(Player p)
        {
            while (!p.closed)
            {
                yield return new WaitForSecondsRealtime(30);
                while (!p.closed && (!Active(p) || p.duel != null || p.writing || p.Busy || p.rotating || p.reviving)) yield return null;
                if (Active(p) && p.Alive && p.zone.id != ArenaMockZoneManager.LuanVoDaiZoneId)
                    yield return Write(p, p.zone, p.motor.Position);
            }
        }

        void Remote(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState != RemoteConnectionState.Stopped ||
                !players.Remove(connection.ClientId, out var p)) return;
            if (p.state == null) { p.closed = true; return; }
            CancelInvite(p);
            if (!p.leaving && !p.isolated && p.ready && !p.moving && p.duel == null &&
                p.zone.id != ArenaMockZoneManager.LuanVoDaiZoneId && !string.IsNullOrEmpty(p.token))
            {
                p.detached = true;
                p.use = null;
                p.graceUntil = Mathf.Min(p.lastSeen + GraceSeconds, p.leaseUntil);
                Debug.Log($"GRACE id={p.Id} epoch={p.epoch} silent={Time.realtimeSinceStartup - p.lastSeen:F3}s ack={p.inputs.Acknowledged}");
                return;
            }
            CloseWriter(p);
        }

        void CloseWriter(Player p)
        {
            p.closed = true;
            p.token = null;
            var final = p.duel == null && !p.reviving && p.ready && !p.moving && p.motor && p.zone.id != ArenaMockZoneManager.LuanVoDaiZoneId
                ? p.Save(p.zone, p.motor.Position) : null;
            Depart(p);
            if (p.motor) Destroy(p.motor.gameObject);
            if (writers.TryGetValue(p.Id, out var writer) && writer == p) writers.Remove(p.Id);
            StartCoroutine(ReleasePlayer(p, final));
        }

        IEnumerator ReleasePlayer(Player p, Checkpoint final)
        {
            while (p.duel != null || p.writing || p.Busy || p.reviving) yield return null;
            if (p.isolated) yield break;
            if (final != null) { final.hp = p.state.checkpoint.hp; final.mp = p.state.checkpoint.mp; }
            var post = new Post<Ack>();
            yield return post.Send("leases/release", new Release {
                characterId = p.Id, sessionGeneration = p.state.sessionGeneration, finalCheckpoint = final
            });
            Debug.Log($"RELEASE id={p.Id} status={post.status}");
        }
    }
}
#endif
