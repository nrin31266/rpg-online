using System;
using System.Collections.Generic;
using System.IO;
using HuyenLo.Gameplay.Domain;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace HuyenLo.Probes.Editor
{
    /// <summary>
    /// Generates and maintains Unity 2D Tile Palette prefabs for all 4 usable NSO terrain atlases
    /// (Atlas 1 Bamboo, Atlas 2 Majo, Atlas 3 Volcano non-snow subset only, and Atlas 4 Ruins)
    /// while preserving legacy BambooPalette.prefab untouched.
    /// </summary>
    public static class NsoTilePaletteAuthoring
    {
        private const string ProbeArt = "Assets/GameArt/Probes/CombatArena/";
        private const string PixelUnlitMatPath = "Assets/Gameplay/Data/PixelUnlit.mat";
        private const int ColumnsPerRow = 8;

        [MenuItem("Huyen Lo/Probes/Build NSO Tile Palettes")]
        public static void BuildAllNsoTilePalettesMenu()
        {
            BuildAllNsoTilePalettes(saveAssets: true);
        }

        public static void BuildAllNsoTilePalettes(bool saveAssets = true)
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Stop Play mode before building Tile Palettes.");

            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "../../.."));
            BambooProbeArenaAuthoring.EnsureAtlasTextureImported("Assets/GameArt/Environment/Bamboo/tiles.png");
            BambooProbeArenaAuthoring.EnsureAtlasTextureImported("Assets/GameArt/Environment/Majo/tiles.png");
            BambooProbeArenaAuthoring.EnsureAtlasTextureImported(
                "Assets/GameArt/Environment/Volcano/tiles.png",
                Path.Combine(repoRoot, "art-source/references/nso/maps/assets/tiles/3.png"));
            BambooProbeArenaAuthoring.EnsureAtlasTextureImported(
                "Assets/GameArt/Environment/Ruins/tiles.png",
                Path.Combine(repoRoot, "art-source/references/nso/maps/assets/tiles/4.png"));
            BambooProbeArenaAuthoring.EnsurePaddedAtlas(1);
            BambooProbeArenaAuthoring.EnsurePaddedAtlas(2);
            BambooProbeArenaAuthoring.EnsurePaddedAtlas(3);
            BambooProbeArenaAuthoring.EnsurePaddedAtlas(4);

            var spriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(PixelUnlitMatPath);
            var waterSurface = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/GameArt/Environment/Bamboo/Tiles/Bamboo_Water_Surface.asset");
            var waterFall = AssetDatabase.LoadAssetAtPath<TileBase>(ProbeArt + "Map058Waterfall.asset");
            var waterFallTop = AssetDatabase.LoadAssetAtPath<TileBase>(ProbeArt + "MapWaterfallTop.asset");

            // Atlas 1: Bamboo / Village (1..120 + shared animated water)
            var atlas1Tiles = BuildAtlasTileList(1, 1, 120);
            AppendAnimatedWaterTiles(atlas1Tiles, waterSurface, waterFall, waterFallTop);
            CreateOrUpdatePalettePrefab("Assets/GameArt/Environment/Bamboo/NsoAtlas1_BambooPalette.prefab", atlas1Tiles, spriteMaterial);

            // Atlas 2: Majo / Haruna (1..141 + shared animated water)
            var atlas2Tiles = BuildAtlasTileList(2, 1, 141);
            AppendAnimatedWaterTiles(atlas2Tiles, waterSurface, waterFall, waterFallTop);
            CreateOrUpdatePalettePrefab("Assets/GameArt/Environment/Majo/NsoAtlas2_MajoPalette.prefab", atlas2Tiles, spriteMaterial);

            // Atlas 3: Volcano / Lava ONLY (#82 dark volcanic rock + #103..143 cave/lava; zero snow tiles!)
            var atlas3Tiles = new List<TileBase>();
            for (int n = 1; n <= 143; n++)
            {
                if (NsoTileFlags.IsSnowTileInAtlas3(n)) continue;
                atlas3Tiles.Add(BambooProbeArenaAuthoring.GetOrCreateNsoTile(n, 3));
            }
            CreateOrUpdatePalettePrefab("Assets/GameArt/Environment/Volcano/NsoAtlas3_VolcanoPalette.prefab", atlas3Tiles, spriteMaterial);

            // Atlas 4: Ruins (1..103 + shared animated water)
            var atlas4Tiles = BuildAtlasTileList(4, 1, 103);
            AppendAnimatedWaterTiles(atlas4Tiles, waterSurface, waterFall, waterFallTop);
            CreateOrUpdatePalettePrefab("Assets/GameArt/Environment/Ruins/NsoAtlas4_RuinsPalette.prefab", atlas4Tiles, spriteMaterial);

            if (saveAssets)
                AssetDatabase.SaveAssets();

            Debug.Log(
                $"Built 4 NSO Unity Tile Palettes (Atlas1={atlas1Tiles.Count}, Atlas2={atlas2Tiles.Count}, " +
                $"Atlas3VolcanoNonSnow={atlas3Tiles.Count}, Atlas4={atlas4Tiles.Count}).");
        }

        private static List<TileBase> BuildAtlasTileList(int sheet, int minTile, int maxTile)
        {
            var list = new List<TileBase>(maxTile - minTile + 1);
            for (int n = minTile; n <= maxTile; n++)
                list.Add(BambooProbeArenaAuthoring.GetOrCreateNsoTile(n, sheet));
            return list;
        }

        private static void AppendAnimatedWaterTiles(List<TileBase> list, params TileBase[] extras)
        {
            foreach (var tile in extras)
                if (tile != null)
                    list.Add(tile);
        }

        private static void CreateOrUpdatePalettePrefab(string prefabPath, List<TileBase> tiles, Material spriteMaterial)
        {
            string dir = Path.GetDirectoryName(prefabPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            string paletteName = Path.GetFileNameWithoutExtension(prefabPath);
            var root = new GameObject(paletteName);
            try
            {
                var grid = root.AddComponent<Grid>();
                grid.cellSize = new Vector3(0.75f, 0.75f, 1f);
                grid.cellGap = Vector3.zero;
                grid.cellLayout = GridLayout.CellLayout.Rectangle;
                grid.cellSwizzle = GridLayout.CellSwizzle.XYZ;

                var layer = new GameObject("Layer1");
                layer.transform.SetParent(root.transform, false);
                var tilemap = layer.AddComponent<Tilemap>();
                tilemap.tileAnchor = new Vector3(0.5f, 0f, 0f);
                tilemap.animationFrameRate = 1f;

                var renderer = layer.AddComponent<TilemapRenderer>();
                if (spriteMaterial != null)
                    renderer.sharedMaterial = spriteMaterial;

                for (int i = 0; i < tiles.Count; i++)
                {
                    if (tiles[i] == null) continue;
                    int x = i % ColumnsPerRow;
                    int y = -(i / ColumnsPerRow);
                    tilemap.SetTile(new Vector3Int(x, y, 0), tiles[i]);
                }

                // Preserve existing GridPalette sub-asset across rebuilds if updating an existing prefab
                GridPalette existingPalette = null;
                if (File.Exists(prefabPath))
                    existingPalette = AssetDatabase.LoadAssetAtPath<GridPalette>(prefabPath);

                var savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                if (savedPrefab == null)
                    throw new InvalidOperationException($"Failed to save Tile Palette prefab at {prefabPath}");

                if (existingPalette == null && AssetDatabase.LoadAssetAtPath<GridPalette>(prefabPath) == null)
                {
                    var paletteSettings = ScriptableObject.CreateInstance<GridPalette>();
                    paletteSettings.name = "Palette Settings";
                    paletteSettings.cellSizing = GridPalette.CellSizing.Manual;
                    paletteSettings.transparencySortMode = TransparencySortMode.Default;
                    paletteSettings.transparencySortAxis = new Vector3(0f, 0f, 1f);
                    AssetDatabase.AddObjectToAsset(paletteSettings, savedPrefab);
                }

                EditorUtility.SetDirty(savedPrefab);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
