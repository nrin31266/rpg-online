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
    public sealed class GameTicketAuthenticator : Authenticator
    {
        public override event Action<NetworkConnection, bool> OnAuthenticationResult;
        readonly ServerZonePhysicsHost host = new();
        readonly Dictionary<int, Player> players = new();
        readonly Dictionary<long, Player> writers = new();
        uint tick;

        sealed class Player
        {
            public NetworkConnection connection;
            public Aggregate state;
            public OnlineZone zone;
            public BambooProbeMotor motor;
            public int epoch;
            public bool claiming, ready, closed, writing, moving, jumping;
            public float deadline, lastInput;
            public MovementIntent input;
            public long seq;
            public long Id => state.character.id;
            public bool Live => !closed && connection.IsActive;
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
            manager.ServerManager.RegisterBroadcast<MovementIntent>(Input);
            manager.ServerManager.RegisterBroadcast<ZoneTransferIntent>(Transfer);
            manager.ServerManager.OnRemoteConnectionState += Remote;
            manager.SceneManager.OnClientPresenceChangeEnd += Presence;
            manager.TimeManager.OnTick += Tick;
            StartCoroutine(host.Boot(manager));
        }

        public override void OnRemoteConnection(NetworkConnection connection)
        {
            if (!host.Ready) { connection.Disconnect(true); return; }
            players.Add(connection.ClientId, new Player { connection = connection, deadline = Time.realtimeSinceStartup + 15 });
        }

        void Proof(NetworkConnection c, TicketProof proof, Channel channel)
        {
            if (!players.TryGetValue(c.ClientId, out var p) || p.claiming || p.closed) return;
            if (!Guid.TryParse(proof.ticketId, out _) || proof.characterId <= 0)
            { c.Disconnect(true); return; }
            p.claiming = true;
            StartCoroutine(ClaimTicket(p, proof));
        }

        IEnumerator ClaimTicket(Player p, TicketProof proof)
        {
            var request = new Post<Aggregate>();
            yield return request.Send("leases/claim", new Claim { ticketId = proof.ticketId, characterId = proof.characterId });
            var state = request.response;
            if (state?.character?.id != proof.characterId || state.sessionGeneration < 1 || state.checkpoint == null)
            {
                if (p.Live) OnAuthenticationResult?.Invoke(p.connection, false);
                yield break;
            }
            p.state = state;
            state.checkpoint.hp = Math.Max(0, state.checkpoint.hp);
            state.checkpoint.mp = Math.Max(0, state.checkpoint.mp);
            p.seq = state.checkpoint.checkpointSeq;
            if (!p.Live || !writers.TryAdd(p.Id, p))
            {
                if (p.Live) p.connection.Disconnect(true);
                else yield return ReleasePlayer(p, null);
                yield break;
            }
            p.zone = host.Recover(state.checkpoint, out var feet);
            p.motor = ServerZonePhysicsHost.Spawn(p.zone, feet);
            if (!p.motor) { p.connection.Disconnect(true); yield break; }
            OnAuthenticationResult?.Invoke(p.connection, true);
            if (!p.Live) yield break;
            Load(p);
            StartCoroutine(Renew(p));
        }

        void Load(Player p)
        {
            p.epoch++;
            p.ready = false;
            p.deadline = Time.realtimeSinceStartup + 60;
            p.input = default;
            p.jumping = false;
            p.motor.GetComponent<Rigidbody2D>().simulated = false;
            var data = new SceneLoadData(p.zone.gameObject.scene);
            data.Options.AutomaticallyUnload = false;
            NetworkManager.SceneManager.LoadConnectionScenes(p.connection, data);
        }

        void Presence(ClientPresenceChangeEventArgs change)
        {
            if (!change.Added || !players.TryGetValue(change.Connection.ClientId, out var p) ||
                !p.Live || !p.zone || change.Scene != p.zone.gameObject.scene || p.ready) return;
            p.ready = true;
            p.motor.GetComponent<Rigidbody2D>().simulated = p.state.checkpoint.hp > 0;
            // An actor at the same anchor must not eject another player from the floor.
            foreach (var other in players.Values)
                if (other != p && other.ready && other.zone == p.zone && other.motor)
                    Physics2D.IgnoreCollision(p.motor.GetComponent<Collider2D>(), other.motor.GetComponent<Collider2D>());
            NetworkManager.ServerManager.Broadcast(p.connection, new WorldAdmission {
                epoch = p.epoch, map = p.zone.id, position = p.motor.Position, headIndex = p.state.character.headIndex
            });
            Debug.Log($"ADMIT id={p.Id} zone={p.zone.id} epoch={p.epoch} pos={p.motor.Position}");
        }

        void Input(NetworkConnection c, MovementIntent input, Channel channel)
        {
            if (!players.TryGetValue(c.ClientId, out var p) || !p.ready || p.moving ||
                p.epoch != input.epoch || p.state.checkpoint.hp <= 0) return;
            p.input = input;
            p.lastInput = Time.realtimeSinceStartup;
        }

        void Tick()
        {
            if (!host.Ready) return;
            float dt = (float)NetworkManager.TimeManager.TickDelta;
            float now = Time.realtimeSinceStartup;
            foreach (var p in players.Values)
            {
                if (!p.Live) continue;
                if (!p.ready)
                {
                    if (now > p.deadline) p.connection.Disconnect(true);
                    continue;
                }
                if (p.moving || p.state.checkpoint.hp <= 0) continue;
                var input = now - p.lastInput <= .4f ? p.input : default;
                p.motor.SubmitIntent(input.horizontal, input.jump && !p.jumping, input.jump, !input.jump && p.jumping, input.down);
                p.jumping = input.jump;
                p.motor.Step(dt);
            }
            host.Step(dt);
            if (++tick % 2 != 0) return;
            foreach (var p in players.Values)
            {
                if (!p.Live || !p.ready || p.moving || !p.connection.Scenes.Contains(p.zone.gameObject.scene)) continue;
                NetworkManager.ServerManager.Broadcast(p.connection, new ActorSnapshot {
                    epoch = p.epoch, tick = tick, position = p.motor.Position, velocity = p.motor.Velocity,
                    grounded = p.motor.Grounded, facing = p.motor.Facing
                }, true, Channel.Unreliable);
            }
        }

        void Transfer(NetworkConnection c, ZoneTransferIntent intent, Channel channel)
        {
            if (!players.TryGetValue(c.ClientId, out var p) || !p.ready || p.writing || p.epoch != intent.epoch ||
                p.state.checkpoint.hp <= 0 || string.IsNullOrEmpty(intent.exitId)) return;
            foreach (var exit in p.zone.exits)
            {
                if (exit.id != intent.exitId || !WorldInteractableSession.InsideExit(p.motor.Position, exit.feet) ||
                    p.state.character.level < exit.level || (!string.IsNullOrEmpty(exit.quest) &&
                    p.state.quests?.Any(q => q.questId == exit.quest && q.state == (int)QuestState.Completed) != true)) continue;
                var target = host.Maps[exit.destination];
                if (!target.Ground(exit.arrival, out var feet)) feet = target.safe;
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
            yield return post.Send("checkpoints", cp);
            if (post.response?.ok != true || post.response.checkpointSeq != cp.checkpointSeq)
            {
                // An unknown result must never be overwritten by a logout from the old map.
                p.writing = false;
                if (p.Live) p.connection.Disconnect(true);
                yield break;
            }
            p.state.checkpoint = cp;
            p.writing = false;
            if (!p.Live || !p.moving) yield break;
            var old = new SceneUnloadData(p.zone.gameObject.scene);
            old.Options.Mode = UnloadOptions.ServerUnloadMode.KeepUnused;
            NetworkManager.SceneManager.UnloadConnectionScenes(p.connection, old);
            Destroy(p.motor.gameObject);
            p.zone = target;
            p.motor = ServerZonePhysicsHost.Spawn(target, feet);
            if (!p.motor) { p.connection.Disconnect(true); yield break; }
            p.moving = false;
            Load(p);
        }

        IEnumerator Renew(Player p)
        {
            var interval = new WaitForSecondsRealtime(30);
            while (p.Live)
            {
                yield return interval;
                if (!p.Live) yield break;
                var post = new Post<Ack>();
                yield return post.Send("leases/heartbeat", new Heartbeat {
                    leases = new[] { new Lease { characterId = p.Id, sessionGeneration = p.state.sessionGeneration } }
                });
                if (!p.Live) yield break;
                if (post.response?.renewed != 1) { p.connection.Disconnect(true); yield break; }
                if (p.ready && !p.writing && p.zone.id != ArenaMockZoneManager.LuanVoDaiZoneId)
                    StartCoroutine(Write(p, p.zone, p.motor.Position));
            }
        }

        void Remote(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState != RemoteConnectionState.Stopped ||
                !players.Remove(connection.ClientId, out var p)) return;
            p.closed = true;
            if (p.state == null) return;
            var final = p.ready && !p.moving && p.motor && p.zone.id != ArenaMockZoneManager.LuanVoDaiZoneId
                ? p.Save(p.zone, p.motor.Position) : null;
            if (p.motor) Destroy(p.motor.gameObject);
            if (writers.TryGetValue(p.Id, out var writer) && writer == p) writers.Remove(p.Id);
            StartCoroutine(ReleasePlayer(p, final));
        }

        IEnumerator ReleasePlayer(Player p, Checkpoint final)
        {
            while (p.writing) yield return null;
            var post = new Post<Ack>();
            yield return post.Send("leases/release", new Release {
                characterId = p.Id, sessionGeneration = p.state.sessionGeneration, finalCheckpoint = final
            });
            Debug.Log($"RELEASE id={p.Id} status={post.status}");
        }
    }
}
#endif
