#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HuyenLo.Probes;
using HuyenLo.Probes.Simulation;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HuyenLo.MapArtwork.Tests
{
    public sealed class ZoneIsolationTests
    {
        readonly List<Scene> loaded = new();

        [UnityTest]
        public IEnumerator EightWorldsIsolateOverlappingCollidersAndQueries()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/CombatArena.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            var manager = Object.FindAnyObjectByType<ArenaMockZoneManager>();
            var ids = manager.Zones.Select(z => z.zoneId).Where(id => id != ArenaMockZoneManager.SandboxZoneId).ToArray();
            Assert.AreEqual(8, ids.Distinct().Count());
            foreach (string id in ids)
            {
                yield return EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/Gameplay/Scenes/Zones/{id}.unity",
                    new LoadSceneParameters(LoadSceneMode.Additive, LocalPhysicsMode.Physics2D));
                var scene = SceneManager.GetSceneByName(id);
                loaded.Add(scene);
                var physics = scene.GetPhysicsScene2D();
                Assert.IsTrue(physics.IsValid());
                Assert.AreNotEqual(Physics2D.defaultPhysicsScene, physics);
                var original = manager.FindZone(id).mapRoot;
                var map = scene.GetRootGameObjects().Single();
                Assert.AreEqual(original.transform.position, map.transform.position);
                Assert.AreEqual(original.GetComponentsInChildren<BambooProbeSurface>(true).Length,
                    map.GetComponentsInChildren<BambooProbeSurface>().Length, id);
                // All floors occupy the same X, with a different Y in each world.
                var floor = new GameObject("SentinelFloor");
                SceneManager.MoveGameObjectToScene(floor, scene);
                floor.transform.position = new Vector2(-100, loaded.Count);
                floor.AddComponent<BoxCollider2D>().size = new Vector2(10, .5f);
                floor.AddComponent<BambooProbeSurface>();
            }
            Assert.AreEqual(8, loaded.Select(s => s.GetPhysicsScene2D()).Distinct().Count());
            Physics2D.SyncTransforms();
            foreach (var scene in loaded)
            {
                var world = scene.GetPhysicsScene2D();
                var probe = new GameObject("FallingProbe");
                SceneManager.MoveGameObjectToScene(probe, scene);
                probe.transform.position = new Vector2(-100, 10);
                probe.AddComponent<BoxCollider2D>().size = Vector2.one * .5f;
                var body = probe.AddComponent<Rigidbody2D>();
                body.freezeRotation = true;
                for (int step = 0; step < 120; step++) Assert.IsTrue(world.Simulate(.02f));
                Assert.AreEqual(loaded.IndexOf(scene) + 1.5f, body.position.y, .05f, scene.name);
                var hit = world.Raycast(new Vector2(-99, 12), Vector2.down, 15);
                Assert.AreEqual(scene, hit.collider.gameObject.scene);
                Assert.AreEqual(loaded.IndexOf(scene) + 1.25f, hit.point.y, .01f);
            }
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            foreach (var scene in loaded)
                if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            loaded.Clear();
        }
    }
}
#endif
