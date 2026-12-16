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
            // A second prewarmed arena has its own scene handle and PhysicsScene2D.
            // Never alias either arena by map name when admitting a pair.
            var extra = new SceneLoadData(new[] { LuanVoDaiZoneId });
            extra.Options.AllowStacking = true;
            extra.Options.LocalPhysics = LocalPhysicsMode.Physics2D;
            extra.Options.AutomaticallyUnload = false;
            manager.SceneManager.LoadConnectionScenes(extra);
            while (Maps.Count == Ids.Length)
            {
                if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("Second arena");
                yield return null;
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    var scene = SceneManager.GetSceneAt(i);
                    if (scene.name != LuanVoDaiZoneId || !scene.isLoaded ||
                        scene == Maps[LuanVoDaiZoneId].gameObject.scene) continue;
                    var arena = scene.GetRootGameObjects().Select(root => root.GetComponent<OnlineZone>()).Single(z => z);
                    if (arena.id != LuanVoDaiZoneId || !arena.World.IsValid() || arena.World == Physics2D.defaultPhysicsScene ||
                        Maps.Values.Any(z => z.World == arena.World)) throw new InvalidOperationException("Shared arena");
                    Maps.Add(LuanVoDaiZoneId + "#2", arena);
                    break;
                }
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
#if UNITY_SERVER
            if (Environment.GetEnvironmentVariable("HUYENLO_TICK_STATS") == "1")
            {
                var roots = Maps.Values.SelectMany(z => z.gameObject.scene.GetRootGameObjects()).ToArray();
                int Count<T>() where T : Component => roots.Sum(r => r.GetComponentsInChildren<T>().Length);
                Debug.Log($"HEADLESS cameras={Count<Camera>()} canvases={Count<Canvas>()} audio={Count<AudioSource>()} " +
                    $"particles={Count<ParticleSystem>()} renderers={Count<Renderer>()} colliders={Count<Collider2D>()}");
            }
#endif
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
            if (string.IsNullOrEmpty(cp.mapId) || !Maps.TryGetValue(cp.mapId, out var zone) || zone.id == LuanVoDaiZoneId)
                zone = Maps[VanKheZoneId];
            if (cp.checkpointSeq == 0 || cp.hp <= 0 || cp.mapId != zone.id || (zone.id != VanKheZoneId && zone.id != ThanhTrucVienZoneId) ||
                !zone.Ground(new Vector2(cp.safeX, cp.safeY), out position, true))
                position = zone.safe;
            return zone;
        }

    }
}
#endif
