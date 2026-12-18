using System;
using System.IO;
using System.Linq;
using HuyenLo.Probes.Presentation;
using HuyenLo.Probes.Simulation;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HuyenLo.Probes.Editor
{
    // CombatArena contains every offline map, including the inactive ones. Store references
    // to their large static layers in separate Resources only while building a client.
    public sealed class ClientMapArtwork : IProcessSceneWithReport
    {
        const string Root = "Assets/HuyenLoBuildLayers";
        const string Folder = Root + "/Resources/";
        const string Textures = "Assets/GameArt/Environment/HuyenLo/Textures/";
        public int callbackOrder => 2;

        static string PathFor(string id) => Folder + ZoneLayerSprites.ResourcePath(id) + ".asset";

        static ArenaMockZoneManager Manager(Scene scene) =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ArenaMockZoneManager>(true)).Single();

        static SpriteRenderer[] Layers(GameObject root) =>
            root.GetComponentsInChildren<SpriteRenderer>(true).Where(view =>
                view.sprite && view.sprite.texture.width * view.sprite.texture.height >= 512 * 512 &&
                AssetDatabase.GetAssetPath(view.sprite).StartsWith(Textures, StringComparison.Ordinal) &&
                !view.TryGetComponent<MapArtworkWaterSequence>(out _)).ToArray();

        internal static IDisposable Prepare(bool server)
        {
            // Resources enter every player. Reject stale files from an interrupted client
            // build before packaging Dedicated as well. Never delete an existing folder.
            if (Directory.Exists(Root) || File.Exists(Root) || File.Exists(Root + ".meta"))
                throw new BuildFailedException("Reserved build path already exists: " + Root);
            if (server) return null;
            var scope = new TemporaryAssets(AssetDatabase.CreateFolder("Assets", "HuyenLoBuildLayers"));
            try
            {
                AssetDatabase.CreateFolder(Root, "Resources");
                AssetDatabase.CreateFolder(Root + "/Resources", "HuyenLoLayers");
                var scene = SceneManager.GetSceneByPath(OnlineBuild.Arena);
                bool opened = !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(OnlineBuild.Arena, OpenSceneMode.Additive);
                try
                {
                    if (scene.isDirty) throw new BuildFailedException("Build from a clean CombatArena.");
                    foreach (var z in Manager(scene).Zones)
                    {
                        if (!z.mapRoot || z.zoneId == ArenaMockZoneManager.VanKheZoneId) continue;
                        var layers = Layers(z.mapRoot);
                        if (layers.Length == 0) continue;
                        var set = ScriptableObject.CreateInstance<ZoneLayerSprites>();
                        set.sprites = layers.Select(r => r.sprite).ToArray();
                        AssetDatabase.CreateAsset(set, PathFor(z.zoneId));
                    }
                }
                finally
                {
                    if (opened) EditorSceneManager.CloseScene(scene, true);
                }
                return scope;
            }
            catch
            {
                scope.Dispose();
                throw;
            }
        }

        sealed class TemporaryAssets : IDisposable
        {
            readonly string guid;
            internal TemporaryAssets(string guid) => this.guid = guid;
            public void Dispose()
            {
                if (AssetDatabase.GUIDToAssetPath(guid) != Root || !AssetDatabase.DeleteAsset(Root))
                    throw new BuildFailedException("Could not remove generated layer references at " + Root);
            }
        }

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || scene.path != OnlineBuild.Arena ||
                !AssetDatabase.IsValidFolder(Root)) return;
            foreach (var z in Manager(scene).Zones)
            {
                if (!z.mapRoot || z.zoneId == ArenaMockZoneManager.VanKheZoneId) continue;
                var layers = Layers(z.mapRoot);
                if (layers.Length == 0) continue;
                var set = AssetDatabase.LoadAssetAtPath<ZoneLayerSprites>(PathFor(z.zoneId));
                if (!set || !set.sprites.SequenceEqual(layers.Select(r => r.sprite)))
                    throw new BuildFailedException("Unexpected layer order for " + z.zoneId);
                var binding = z.mapRoot.AddComponent<ZoneLayerBinding>();
                binding.zoneId = z.zoneId;
                binding.layers = layers;
                foreach (var view in layers) view.sprite = null;
                Debug.Log($"Deferred {layers.Length} layers in {z.zoneId}");
            }
        }
    }
}
