using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using HuyenLo.Probes.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace HuyenLo.MapArtwork.Editor
{
    /// <summary>
    /// Module-only artwork compiler. No colliders, actors or gameplay bindings.
    /// Phase02A review is additive and never replaces a CombatArena ZoneEntry.
    /// </summary>
    [InitializeOnLoad]
    public static class HuyenLoMapBuilder
    {
        public const string ReviewName = "Map01ArtworkReview_Phase02A";
        public const string RootName = "MapRoot_MockVanKhe_ArtworkReview";
        public const string ImportRoot = "Assets/GameArt/Environment/HuyenLo";
        public const string ExportRelative = "art-source/map-integration/exports/van-khe-thon/assembly.json";
        private const int ReviewLayer = 31; // no ProjectSettings layer edit; isolated review camera only
        private const int FirstOrder = -16000;
        private static double lastBuildMilliseconds;

        static HuyenLoMapBuilder()
        {
            EditorApplication.update += TickReviewWater;
            EditorApplication.playModeStateChanged += state =>
            {
                // An artwork review must never become a parallel gameplay map.
                if (state == PlayModeStateChange.ExitingEditMode) CloseReview();
            };
        }

        public static string RepositoryRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "../../.."));
        public static ArtworkDocument LoadDocument(string exportRelative = ExportRelative)
        {
            var document = JsonUtility.FromJson<ArtworkDocument>(File.ReadAllText(Path.Combine(RepositoryRoot, exportRelative)));
            document.Validate();
            foreach (var input in document.locks)
                if (Digest(File.ReadAllBytes(Path.Combine(RepositoryRoot, input.path))) != input.sha256)
                    throw new InvalidOperationException("Approved Map01 input changed; nothing imported: " + input.path);
            return document;
        }

        public static string Digest(byte[] bytes)
        {
            using var hash = SHA256.Create();
            return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        public static string ImportPath(ArtworkAsset asset) => ImportRoot + "/Textures/" + asset.sha256 + ".png";

        public static Dictionary<string, Sprite> ImportAssets(ArtworkDocument document)
        {
            var result = new Dictionary<string, Sprite>();
            Directory.CreateDirectory(ImportRoot + "/Textures");
            // Validate all dependencies before the first write.
            foreach (var asset in document.assets)
            {
                var source = Path.Combine(RepositoryRoot, asset.path);
                if (Digest(File.ReadAllBytes(source)) != asset.sha256)
                    throw new InvalidOperationException("Source hash differs: " + asset.path);
                string destination = ImportPath(asset);
                if (File.Exists(destination) && Digest(File.ReadAllBytes(destination)) != asset.sha256)
                    throw new InvalidOperationException("Existing import conflict: " + destination);
            }
            foreach (var asset in document.assets)
            {
                string path = ImportPath(asset);
                bool created = !File.Exists(path);
                if (created) File.Copy(Path.Combine(RepositoryRoot, asset.path), path);
                if (created || AssetImporter.GetAtPath(path) == null)
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                int maximum = Mathf.Max(32, Mathf.NextPowerOfTwo(Mathf.Max(asset.width, asset.height)));
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                bool change = importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single ||
                              importer.spritePixelsPerUnit != document.ppu || settings.spriteAlignment != (int)SpriteAlignment.Custom ||
                              settings.spritePivot != new Vector2(0, 1) || settings.spriteMeshType != SpriteMeshType.FullRect ||
                              importer.filterMode != FilterMode.Point || importer.mipmapEnabled || !importer.sRGBTexture ||
                              importer.textureCompression != TextureImporterCompression.Uncompressed || importer.maxTextureSize < maximum || importer.isReadable;
                if (change)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = document.ppu;
                    importer.filterMode = FilterMode.Point;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.mipmapEnabled = false;
                    importer.sRGBTexture = true;
                    importer.alphaIsTransparency = false; // retain RGB/alpha; no import-time colour dilation
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.isReadable = false;
                    importer.maxTextureSize = maximum;
                    importer.ReadTextureSettings(settings);
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = new Vector2(0, 1);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);
                    importer.SaveAndReimport();
                }
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null || sprite.rect.width != asset.width || sprite.rect.height != asset.height)
                    throw new InvalidOperationException("Texture was resampled: " + path);
                result.Add(asset.id, sprite);
            }
            return result;
        }

        private static Tile GetTile(Sprite sprite, string assetId, Dictionary<string, Tile> cache)
        {
            if (cache.TryGetValue(assetId, out var cached)) return cached;
            string directory = ImportRoot + "/Tiles";
            Directory.CreateDirectory(directory);
            string path = directory + "/" + assetId + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = sprite;
                tile.colliderType = Tile.ColliderType.None;
                AssetDatabase.CreateAsset(tile, path);
            }
            if (tile.sprite != sprite || tile.colliderType != Tile.ColliderType.None)
                throw new InvalidOperationException("Existing tile import conflict: " + path);
            cache.Add(assetId, tile);
            return tile;
        }

        public static GameObject BuildIntoScene(Scene scene, ArtworkDocument document, Dictionary<string, Sprite> sprites, Vector3 rootOffset,
            string rootName = RootName, int visualLayer = ReviewLayer)
        {
            var old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == rootName);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(rootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = rootOffset;
            root.AddComponent<Grid>().cellSize = Vector3.one * (document.gridPx / (float)document.ppu);
            root.layer = visualLayer;
            var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Gameplay/Data/PixelUnlit.mat");
            if (material == null) throw new InvalidOperationException("Existing PixelUnlit material missing");
            var assetLookup = document.assets.ToDictionary(a => a.id);
            var tiles = new Dictionary<string, Tile>();
            Tilemap tilemap = null;
            string tilePass = null;
            var occupied = new HashSet<Vector3Int>();
            foreach (var c in document.commands)
            {
                var asset = assetLookup[c.asset];
                bool isCell = c.width == document.gridPx && c.height == document.gridPx &&
                              asset.width == c.width && asset.height == c.height && !c.mirrorX &&
                              c.frameAssets.Length == 0 && c.x % document.gridPx == 0 && c.y % document.gridPx == 0;
                if (isCell)
                {
                    var cell = new Vector3Int(c.x / document.gridPx, -c.y / document.gridPx, 0);
                    if (tilemap == null || tilePass != c.passName || occupied.Contains(cell))
                    {
                        var go = Child(root, $"Tiles_{c.order:D4}_{c.passName}");
                        go.transform.localPosition = new Vector3(0, document.height / (float)document.ppu, 0);
                        tilemap = go.AddComponent<Tilemap>();
                        tilemap.tileAnchor = Vector3.zero;
                        var renderer = go.AddComponent<TilemapRenderer>();
                        renderer.sortingOrder = FirstOrder + c.order;
                        renderer.sharedMaterial = material;
                        tilePass = c.passName;
                        occupied.Clear();
                    }
                    tilemap.SetTile(cell, GetTile(sprites[c.asset], c.asset, tiles));
                    occupied.Add(cell);
                    continue;
                }
                tilemap = null;
                var obj = Child(root, $"{c.order:D4}_{c.passName}_{Path.GetFileNameWithoutExtension(asset.path)}");
                obj.transform.position = document.PixelPoint(c.x + (c.mirrorX ? c.width : 0), c.y, rootOffset);
                obj.transform.localScale = new Vector3(c.width / (float)asset.width, c.height / (float)asset.height, 1);
                var view = obj.AddComponent<SpriteRenderer>();
                view.sprite = sprites[c.asset];
                view.flipX = c.mirrorX;
                view.sortingOrder = FirstOrder + c.order;
                view.sharedMaterial = material;
                if (c.frameAssets.Length != 0)
                {
                    var animation = obj.AddComponent<MapArtworkWaterSequence>();
                    animation.frames = c.frameAssets.Select(id => sprites[id]).ToArray();
                    animation.frameSeconds = document.frameSeconds;
                    animation.ApplyFrame(0);
                }
            }
            return root;
        }

        private static GameObject Child(GameObject root, string name)
        {
            var go = new GameObject(name) { layer = root.layer };
            go.transform.SetParent(root.transform, false);
            return go;
        }

        [MenuItem("Huyen Lo/Map Artwork/Build Map01 Artwork Review")]
        public static void BuildReviewMenu() => BuildReview();

        public static string BuildReview(string reviewName = ReviewName, string exportRelative = ExportRelative, string rootName = RootName, string cameraName = "Map01ReviewCamera")
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
                throw new InvalidOperationException("Editor must be idle");
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var s = SceneManager.GetSceneAt(i);
                if (s.name != reviewName && s.isDirty)
                    UnityEngine.Debug.LogWarning("Artwork review leaves the dirty scene untouched (no save/close): " + s.path);
            }
            var clock = Stopwatch.StartNew();
            var document = LoadDocument(exportRelative);
            var sprites = ImportAssets(document);
            var review = SceneManager.GetSceneByName(reviewName);
            if (!review.IsValid())
            {
                review = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                review.name = reviewName;
            }
            SceneManager.SetActiveScene(review);
            var offset = new Vector3(300, 0, 0);
            var root = BuildIntoScene(review, document, sprites, offset, rootName);
            var existing = review.GetRootGameObjects().FirstOrDefault(g => g.name == cameraName);
            if (existing != null) Object.DestroyImmediate(existing);
            var cameraObject = new GameObject(cameraName);
            SceneManager.MoveGameObjectToScene(cameraObject, review);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = document.height / (2f * document.ppu);
            camera.transform.position = offset + new Vector3(document.width / (2f * document.ppu), document.height / (2f * document.ppu), -10);
            camera.cullingMask = 1 << ReviewLayer;
            camera.depth = 10;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.allowHDR = camera.allowMSAA = false;
            var additional = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            additional.renderPostProcessing = false;
            additional.antialiasing = AntialiasingMode.None;
            additional.renderShadows = false;
            additional.volumeLayerMask = 0;
            Selection.activeGameObject = root;
            if (SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.Frame(new Bounds(offset + new Vector3(document.width/(2f*document.ppu), document.height/(2f*document.ppu)), new Vector3(document.width/(float)document.ppu, document.height/(float)document.ppu, 1)), true);
            lastBuildMilliseconds = clock.Elapsed.TotalMilliseconds;
            return JsonUtility.ToJson(Statistics(root, document), true);
        }

        [MenuItem("Huyen Lo/Map Artwork/Close Temporary Map01 Review")]
        public static void CloseReview()
        {
            var scene = SceneManager.GetSceneByName(ReviewName);
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        private static void TickReviewWater()
        {
            if (EditorApplication.isPlaying) return;
            var scene = SceneManager.GetSceneByName(ReviewName);
            if (!scene.IsValid()) return;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var sequence in root.GetComponentsInChildren<MapArtworkWaterSequence>())
                    sequence.ShowAtTime(EditorApplication.timeSinceStartup);
        }

        [Serializable] public sealed class BuildStatistics
        {
            public string mapId;
            public int placements, importedSprites, gameObjects, tilemaps, spriteRenderers, colliders;
            public long importedPngBytes, rawTextureBytes, profilerTextureBytes;
            public double buildMilliseconds;
        }

        public static BuildStatistics Statistics(GameObject root, ArtworkDocument document)
        {
            var textures = document.assets.Select(a => AssetDatabase.LoadAssetAtPath<Texture2D>(ImportPath(a))).Where(t => t != null).Distinct().ToArray();
            return new BuildStatistics {
                mapId = document.mapId, placements = document.commands.Length, importedSprites = document.assets.Length,
                gameObjects = root.GetComponentsInChildren<Transform>(true).Length,
                tilemaps = root.GetComponentsInChildren<Tilemap>(true).Length,
                spriteRenderers = root.GetComponentsInChildren<SpriteRenderer>(true).Length,
                colliders = root.GetComponentsInChildren<Collider2D>(true).Length,
                importedPngBytes = document.assets.Sum(a => new FileInfo(ImportPath(a)).Length),
                rawTextureBytes = textures.Sum(t => (long)t.width * t.height * 4),
                profilerTextureBytes = textures.Sum(t => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t)),
                buildMilliseconds = lastBuildMilliseconds
            };
        }

        public static string CaptureReview(string outputDirectory, int frame = 0, string sceneName = ReviewName, string exportRelative = ExportRelative, string rootName = RootName, string cameraName = "Map01ReviewCamera", string fileStem = "unity-map01-frame-")
        {
            var scene = SceneManager.GetSceneByName(sceneName);
            return CaptureArtworkScene(scene, outputDirectory, frame, exportRelative, rootName, cameraName, fileStem);
        }

        public static string CaptureArtworkScene(Scene scene, string outputDirectory, int frame = 0, string exportRelative = ExportRelative, string rootName = RootName, string cameraName = "Map01ReviewCamera", string fileStem = "unity-map01-frame-")
        {
            if (!scene.IsValid()) throw new InvalidOperationException("Build the owned review first");
            var roots = scene.GetRootGameObjects();
            var root = roots.Single(g => g.name == rootName);
            var camera = roots.Single(g => g.name == cameraName).GetComponent<Camera>();
            var sequences = root.GetComponentsInChildren<MapArtworkWaterSequence>();
            var states = sequences.Select(s => s.animate).ToArray();
            // Owned review scenes share the same layer/origin. An additive old
            // review must not appear in this scene's native parity capture.
            // This render-only flag leaves enabled state/lifecycle untouched.
            var excluded = new List<Renderer>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var other = SceneManager.GetSceneAt(i);
                if (other == scene || !other.isLoaded) continue;
                foreach (var g in other.GetRootGameObjects())
                    foreach (var renderer in g.GetComponentsInChildren<Renderer>(true))
                        if (!renderer.forceRenderingOff) excluded.Add(renderer);
            }
            var document = LoadDocument(exportRelative);
            var target = new RenderTexture(document.width, document.height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 };
            var prior = RenderTexture.active;
            var image = new Texture2D(document.width, document.height, TextureFormat.RGBA32, false, false);
            try
            {
                foreach (var renderer in excluded) renderer.forceRenderingOff = true;
                for (int i = 0; i < sequences.Length; i++) { sequences[i].animate = false; sequences[i].ApplyFrame(frame); }
                target.Create();
                camera.aspect = document.width / (float)document.height;
                if (GraphicsSettings.currentRenderPipeline != null)
                    RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                else { camera.targetTexture = target; camera.Render(); camera.targetTexture = null; }
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, document.width, document.height), 0, 0, false);
                image.Apply(false);
                Directory.CreateDirectory(outputDirectory);
                string path = Path.Combine(outputDirectory, fileStem + frame + ".png");
                File.WriteAllBytes(path, image.EncodeToPNG());
                File.WriteAllText(Path.Combine(outputDirectory, "unity-build-statistics.json"), JsonUtility.ToJson(Statistics(root, document), true));
                return path;
            }
            finally
            {
                foreach (var renderer in excluded) if (renderer != null) renderer.forceRenderingOff = false;
                camera.ResetAspect(); // native capture must not stretch the interactive Game View
                RenderTexture.active = prior;
                target.Release();
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(image);
                for (int i = 0; i < sequences.Length; i++) sequences[i].animate = states[i];
            }
        }
    }
}
