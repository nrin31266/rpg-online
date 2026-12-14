#if UNITY_SERVER || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FishNet.Managing;
using FishNet.Managing.Scened;
using UnityEngine;
using UnityEngine.SceneManagement;
using SceneManager = UnityEngine.SceneManagement.SceneManager;
using HuyenLo.Probes.Simulation;
using static HuyenLo.Probes.Simulation.ArenaMockZoneManager;

namespace HuyenLo.Probes.Network
{
    internal sealed class ServerZonePhysicsHost
    {
        internal readonly Dictionary<string, OnlineZone> Maps = new();
        internal bool Ready { get; private set; }
        static readonly string[] Ids = { VanKheZoneId, ThanhTrucVienZoneId, LuanVoDaiZoneId,
            SuongHoaZoneId, TrucAnhLamZoneId, BachVanNhaiZoneId, XichNhamCocZoneId, CoAnCamDiaZoneId };

        internal IEnumerator Boot(NetworkManager manager)
        {
            while (!manager.IsServerStarted) yield return null;
            var data = new SceneLoadData(Ids);
            data.Options.AllowStacking = true;
            data.Options.LocalPhysics = LocalPhysicsMode.Physics2D;
            data.Options.AutomaticallyUnload = false;
            manager.SceneManager.LoadConnectionScenes(data);
            float deadline = Time.realtimeSinceStartup + 90;
            foreach (string id in Ids)
            {
                while (!SceneManager.GetSceneByName(id).isLoaded)
                {
                    if (Time.realtimeSinceStartup > deadline) throw new TimeoutException(id);
                    yield return null;
                }
                var scene = SceneManager.GetSceneByName(id);
                var zone = scene.GetRootGameObjects().Select(root => root.GetComponent<OnlineZone>()).Single(z => z);
                if (zone.id != id || !zone.World.IsValid() || zone.World == Physics2D.defaultPhysicsScene ||
                    Maps.Values.Any(other => other.World == zone.World))
                    throw new InvalidOperationException("Invalid physics world " + id);
                Maps.Add(id, zone);
            }
            Physics2D.SyncTransforms();
            foreach (var zone in Maps.Values)
            {
                zone.World.Simulate((float)manager.TimeManager.TickDelta);
                if (!zone.Ground(zone.safe, out var safe) && !zone.Ground(zone.entry, out safe))
                    throw new InvalidOperationException("No walkable anchor " + zone.id);
                zone.safe = safe;
                Debug.Log($"ZONE {zone.id} world={zone.World.GetHashCode()} safe={safe}");
            }
            Ready = true;
            Debug.Log("WORLD_READY zones=8");
        }

        internal void Step(float dt)
        {
            foreach (var zone in Maps.Values)
                if (!zone.World.Simulate(dt)) throw new InvalidOperationException("Physics failed: " + zone.id);
        }

        internal OnlineZone Recover(ServerBackendClient.Checkpoint cp, out Vector2 position)
        {
            if (string.IsNullOrEmpty(cp.mapId) || cp.mapId == LuanVoDaiZoneId || !Maps.TryGetValue(cp.mapId, out var zone))
                zone = Maps[VanKheZoneId];
            if (cp.checkpointSeq == 0 || cp.hp <= 0 || cp.mapId != zone.id || (zone.id != VanKheZoneId && zone.id != ThanhTrucVienZoneId) ||
                !zone.Ground(new Vector2(cp.safeX, cp.safeY), out position, true))
                position = zone.safe;
            return zone;
        }

        internal static BambooProbeMotor Spawn(OnlineZone zone, Vector2 feet)
        {
            var actor = new GameObject("ServerActor");
            SceneManager.MoveGameObjectToScene(actor, zone.gameObject.scene);
            actor.transform.position = feet;
            var box = actor.AddComponent<BoxCollider2D>();
            box.sharedMaterial = zone.feetMaterial;
            box.size = new Vector2(.65f,1.35f);
            box.offset = new Vector2(0,.675f);
            var body = actor.AddComponent<Rigidbody2D>();
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var motor = actor.AddComponent<BambooProbeMotor>();
            motor.enabled = false; // Only the network tick may step the motor.
            if (motor.PlaceOnGround(feet)) return motor;
            UnityEngine.Object.Destroy(actor);
            return null;
        }
    }
}
#endif
