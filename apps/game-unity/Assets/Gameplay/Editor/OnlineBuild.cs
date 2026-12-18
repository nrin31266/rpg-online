using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Network;
using HuyenLo.Probes.Simulation;
using Object = UnityEngine.Object;

namespace HuyenLo.Probes.Editor
{
    public sealed class OnlineBuild : IProcessSceneWithReport, IPreprocessComputeShaders
    {
        const string Scenes = "Assets/Gameplay/Scenes/";
        const string Player = "Assets/Gameplay/Prefabs/VoPhucH01_LocalMovement.prefab";
        internal const string Arena = Scenes + "CombatArena.unity";
        const string Boot = Scenes + "DedicatedServer.unity";
        const string Zones = Scenes + "Zones/";
        public int callbackOrder => 0;

        public void OnProcessComputeShader(ComputeShader shader, string kernel, IList<ShaderCompilerData> variants)
        {
            if (EditorUserBuildSettings.standaloneBuildSubtarget == StandaloneBuildSubtarget.Server)
                variants.Clear();
        }

        // Strip client-only components on the build copy, keeping Tilemaps and colliders.
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || EditorUserBuildSettings.standaloneBuildSubtarget != StandaloneBuildSubtarget.Server ||
                !scene.path.StartsWith(Zones, StringComparison.Ordinal)) return;
            foreach (var root in scene.GetRootGameObjects())
            {
                var zone = root.GetComponent<OnlineZone>();
                if (zone && zone.avatar) Object.DestroyImmediate(zone.avatar.gameObject);
                foreach (var c in root.GetComponentsInChildren<Component>(true))
                    if (c is Presentation.MapArtworkWaterSequence || c is Renderer || c is AudioSource || c is Canvas || c is Camera || c is AudioListener)
                        Object.DestroyImmediate(c);
            }
        }

        public static void Export()
        {
            if (!Application.isBatchMode || EditorApplication.isPlaying ||
                Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Use a clean batch editor for zone export.");
            Directory.CreateDirectory(Zones);
            var source = EditorSceneManager.OpenScene(Arena);
            var manager = Object.FindAnyObjectByType<ArenaMockZoneManager>(FindObjectsInactive.Include);
            var world = Object.FindAnyObjectByType<WorldInteractableSession>(FindObjectsInactive.Include);
            var zones = manager.Zones.Where(z => z.zoneId != ArenaMockZoneManager.SandboxZoneId).ToArray();
            if (zones.Select(z => z.zoneId).Distinct().Count() != 8 || zones.Length != 8)
                throw new BuildFailedException("Expected eight unique maps");
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(Player);
            foreach (var z in zones)
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                var root = Object.Instantiate(z.mapRoot);
                root.name = z.mapRoot.name;
                root.SetActive(true);
                var zone = root.AddComponent<OnlineZone>();
                zone.id = z.zoneId;
                zone.feetMaterial = player.GetComponent<BoxCollider2D>().sharedMaterial;
                zone.npcs = z.npcPlacements;
                zone.mobs = z.mobs.Select(m => new OnlineZone.MobSpawn {
                    definitionId = m.view.Definition.id, spawnGroup = m.spawnGroup, home = m.home,
                    walkX = m.walkX, patrolX = m.patrolX, level = m.level,
                    fixedAppearance = m.fixedAppearance, linhBien = m.linhBien
                }).ToArray();
                zone.entry = zone.safe = z.defaultEntryPos;
                zone.bounds = root.transform.Find("CameraBounds")?.GetComponent<Collider2D>();
                var exits = new List<OnlineZone.Exit>();
                foreach (var a in world.Anchors.Where(a => a.zoneId == zone.id))
                {
                    if (a.kind == WorldInteractableKind.SafeAnchor) zone.safe = a.anchor.position;
                    if (a.kind != WorldInteractableKind.EdgeExit) continue;
                    if (!zones.Any(x => x.zoneId == a.destinationZoneId)) throw new BuildFailedException(a.id);
                    exits.Add(new OnlineZone.Exit { id = a.id, feet = WorldInteractableSession.ExitFeet(a.id, a.anchor.position),
                        destination = a.destinationZoneId, arrival = a.destinationPos, level = a.requiredLevel, quest = a.requiredQuestId });
                }
                zone.exits = exits.ToArray();
                var avatar = Object.Instantiate(player, root.transform);
                avatar.SetActive(false);
                foreach (var script in avatar.GetComponents<MonoBehaviour>().Reverse())
                    if (!(script is BambooProbeMotor || script is BambooProbeVisual)) Object.DestroyImmediate(script);
                avatar.GetComponent<Rigidbody2D>().simulated = false;
                avatar.GetComponent<BambooProbeMotor>().enabled = false;
                zone.avatar = avatar.GetComponent<BambooProbeVisual>();
                Debug.Log($"Export {zone.id} safe={zone.safe} entry={zone.entry} exits={string.Join(",", exits.Select(e => e.id + e.feet))} surfaces={root.GetComponentsInChildren<BambooProbeSurface>(true).Length}");
                if (!EditorSceneManager.SaveScene(scene, Zones + zone.id + ".unity")) throw new BuildFailedException(zone.id);
                SceneManager.SetActiveScene(source);
                EditorSceneManager.CloseScene(scene,true);
            }
            var boot = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            if (!EditorSceneManager.SaveScene(boot, Boot)) throw new BuildFailedException(Boot);
            EditorSceneManager.CloseScene(boot,true);
            File.WriteAllText(Zones + "source.txt", SourceHash() + "\n");
            AssetDatabase.Refresh();
        }

        static string SourceHash()
        {
            using var hash = System.Security.Cryptography.SHA256.Create();
            string[] files = { Arena, Player, "Assets/Gameplay/Editor/OnlineBuild.cs",
                "Assets/Gameplay/Runtime/Simulation/WorldInteractableSession.cs" };
            return string.Join("-", files.Select(path => {
                using var stream = File.OpenRead(path);
                return Convert.ToBase64String(hash.ComputeHash(stream));
            }));
        }

        public static void Client() => Build(false);
        public static void Server() => Build(true);

        // A Linux IL2CPP image includes the module, but does not select the scripting backend.
        public static void ServerIL2CPP()
        {
            if (!Application.isBatchMode || EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneLinux64 ||
                EditorUserBuildSettings.standaloneBuildSubtarget != StandaloneBuildSubtarget.Server)
                throw new BuildFailedException("Expected a batch Linux Dedicated build.");
            var previous = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Server);
            try
            {
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Server, ScriptingImplementation.IL2CPP);
                Build(true);
            }
            finally
            {
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Server, previous);
            }
        }

        static void Build(bool server)
        {
            if (!Application.isBatchMode) throw new BuildFailedException("Use a clean batch editor.");
            var target = EditorUserBuildSettings.activeBuildTarget;
            bool windows = target == BuildTarget.StandaloneWindows64;
            bool mac = target == BuildTarget.StandaloneOSX;
            if (target != BuildTarget.StandaloneLinux64 && (server || !(windows || mac)))
                throw new BuildFailedException("Expected a desktop client or Linux x64 Dedicated.");
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new BuildFailedException($"Missing Unity platform support for {target}.");
            if (!File.Exists(Boot) || !File.Exists(Zones + "source.txt") ||
                File.ReadAllText(Zones + "source.txt").Trim() != SourceHash())
            {
                var timer = System.Diagnostics.Stopwatch.StartNew();
                Export();
                Debug.Log($"HL_ZONE_EXPORT_MS={timer.ElapsedMilliseconds}");
            }
            var maps = Directory.GetFiles(Zones, "mock_*.unity").OrderBy(p => p).ToArray();
            if (maps.Length != 8) throw new BuildFailedException("Unexpected map count.");
            // Editor Play needs the same scene names as the standalone player.
            var listed = EditorBuildSettings.scenes.Where(s => !s.path.StartsWith(Zones, StringComparison.Ordinal));
            EditorBuildSettings.scenes = listed.Concat(maps.Select(m => new EditorBuildSettingsScene(m, true))).ToArray();
            string output = Environment.GetEnvironmentVariable("HUYENLO_BUILD_DIR") ?? "Builds";
            using var artwork = ClientMapArtwork.Prepare(server);
            var options = new BuildPlayerOptions {
                scenes = new[] { server ? Boot : Arena }.Concat(maps).ToArray(),
                target = target,
                options = server ? BuildOptions.None : BuildOptions.CompressWithLz4,
                extraScriptingDefines = !server && Environment.GetEnvironmentVariable("HUYENLO_SMOKE") == "1" ? new[] { "HUYENLO_SMOKE" } : Array.Empty<string>(),
                subtarget = (int)(server ? StandaloneBuildSubtarget.Server : StandaloneBuildSubtarget.Player),
                locationPathName = Path.Combine(output, server ? "Server/HuyenLoServer.x86_64" :
                    windows ? "ClientWindows/HuyenLo.exe" : mac ? "ClientMac/HuyenLo.app" : "Client/HuyenLo.x86_64")
            };
            bool resize = PlayerSettings.resizableWindow;
#if UNITY_STANDALONE_OSX
            var architecture = UnityEditor.OSXStandalone.UserBuildSettings.architecture;
#endif
            try
            {
                if (!server) PlayerSettings.resizableWindow = true;
#if UNITY_STANDALONE_OSX
                // OSXUniversal selects the Editor platform. The demo runs natively on M1 Pro.
                UnityEditor.OSXStandalone.UserBuildSettings.architecture = OSArchitecture.ARM64;
#endif
                var result = BuildPipeline.BuildPlayer(options);
                if (result.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Build failed.");
            }
            finally
            {
#if UNITY_STANDALONE_OSX
                UnityEditor.OSXStandalone.UserBuildSettings.architecture = architecture;
#endif
                if (!server) PlayerSettings.resizableWindow = resize;
            }
        }
    }
}
