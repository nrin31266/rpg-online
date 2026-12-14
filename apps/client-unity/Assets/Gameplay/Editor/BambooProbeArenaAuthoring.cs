using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Presentation;
using HuyenLo.Probes.Simulation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace HuyenLo.Probes.Editor
{
    public static class BambooProbeArenaAuthoring
    {
        public const string ScenePath="Assets/Gameplay/Scenes/CombatArena.unity";
        const string Folder="Assets/Gameplay/Data/", Art="Assets/GameArt/Probes/CombatArena/";
        static readonly Vector2[] TestPositions={
            new Vector2(9.5f,2.3f),new Vector2(26.05f,3.05f),new Vector2(35.675f,2.3f),new Vector2(53.3f,6.05f),
            new Vector2(60.675f,3.8f),new Vector2(18.5f,2.3f),new Vector2(70.3f,3.05f),new Vector2(115.5f,3.05f),
            new Vector2(35.3f,7.55f),new Vector2(99.5f,5.3f),new Vector2(56.4f,.8f),new Vector2(82.5f,3.8f),
            new Vector2(56.25f,2.3f),new Vector2(59.3f,6.05f),new Vector2(91.5f,2.3f)
        };
        static T EnsureComponent<T>(GameObject go) where T : Component => go.GetComponent<T>() ?? go.AddComponent<T>();
        static void Set(Object obj,string name,Action<SerializedProperty> write)
        {var s=new SerializedObject(obj);var prop=s.FindProperty(name);if(prop==null)return;write(prop);s.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(obj);}
        static void Refs(Object obj,string name,Object[] refs) => Set(obj,name,p=>{p.arraySize=refs.Length;for(int i=0;i<refs.Length;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=refs[i];});
        [MenuItem("Huyen Lo/Probes/Place Arena test checkpoints near groups")]
        public static void PlaceTestCheckpoints()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlaying || scene.isDirty || scene.path!=ScenePath)throw new InvalidOperationException("Open the clean Arena in Edit mode.");
            var dev=Object.FindAnyObjectByType<BambooProbeDebugTools>();
            Set(dev,"checkpoints",p=>{int count=Mathf.Min(p.arraySize,TestPositions.Length);for(int i=0;i<count;i++)p.GetArrayElementAtIndex(i).FindPropertyRelative("position").vector2Value=TestPositions[i];});
            EditorSceneManager.SaveScene(scene);
        }
        [Serializable] private sealed class SourceRun { public int x,y,width; }
        [Serializable] private sealed class SourceMap { public int width,height;public int[] cells;public SourceRun[] tops; }
        [Serializable] private sealed class StatusBounds { public string id; public float width,height,visualScale; }
        [Serializable] private sealed class StatusCatalog { public StatusBounds[] mobs; }
        [MenuItem("Huyen Lo/Probes/Import NSO status visuals")]
        public static void ImportStatuses()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before importing status assets.");
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,"../../.."));Directory.CreateDirectory(Art+"Status");AssetDatabase.Refresh();
            var sprites=new List<Sprite>();
            foreach(string name in new[]{"Small290","Small1013","Small1014","Small1015","Small1016",
                "Effect214-0","Effect214-1","Effect214-2","Effect214-3","EffG9-0","EffG9-1","EffG9-2","EffG9-3"})
            {
                string path=Art+"Status/"+name+".png";File.Copy(Path.Combine(root,"art-source/probes/combat-arena/status/"+name+".png"),path,true);AssetDatabase.ImportAsset(path);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.spritePixelsPerUnit=96;importer.spritePivot=name=="Small290"?new Vector2(.5f,0):new Vector2(.5f,.5f);
                var so=new SerializedObject(importer);so.FindProperty("m_Alignment").intValue=(int)SpriteAlignment.Custom;so.ApplyModifiedPropertiesWithoutUndo();
                importer.filterMode=FilterMode.Point;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
                sprites.Add(AssetDatabase.LoadAssetAtPath<Sprite>(path));
            }
            var definition=AssetDatabase.LoadAssetAtPath<BambooProbeCombatDefinition>(Folder+"BambooProbeCombat.asset");definition.freeze=sprites[0];definition.burn=sprites.Skip(1).Take(4).ToArray();definition.linhOrnament=sprites.Skip(5).Take(4).ToArray();definition.rangedSpark=sprites.Skip(9).ToArray();EditorUtility.SetDirty(definition);
            var catalog=JsonUtility.FromJson<StatusCatalog>(File.ReadAllText(Path.Combine(root,"art-source/probes/combat-arena/status/bounds.json")));
            foreach(var entry in catalog.mobs)
            {
                var mob=AssetDatabase.LoadAssetAtPath<BambooProbeMobDefinition>(Art+"Mob_"+entry.id+".asset");mob.statusSize=new Vector2(entry.width,entry.height);
                if(entry.visualScale>0)mob.visualScale=entry.visualScale;
                if(entry.id=="222")
                {
                    // Source poses are packed in row order on all three shared atlases.
                    Object[] BySourcePose(Sprite[] frames)=>frames.OrderByDescending(sprite=>sprite.rect.y).ThenBy(sprite=>sprite.rect.x)
                        .Cast<Object>().ToArray();
                    Refs(mob,"poses",BySourcePose(mob.poses));
                    Refs(mob,"rangedBodies",BySourcePose(mob.rangedBodies));
                    Refs(mob,"targetEffects",BySourcePose(mob.targetEffects));
                }
                EditorUtility.SetDirty(mob);
            }
            AssetDatabase.SaveAssets();
        }

        public enum WoodHouseStyle { Standard, HerbShop, Forge, StorageInn }

        [MenuItem("Huyen Lo/Probes/Import NSO World Props & FX")]
        public static void ImportNsoWorldPropsAndFx()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before importing world props.");
            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "../../.."));
            string srcRoot = Path.Combine(repoRoot, "art-source/probes/combat-arena/nso-props");
            if (!Directory.Exists(srcRoot))
                throw new DirectoryNotFoundException("Missing NSO props source directory: " + srcRoot);

            string dstRoot = Art + "NsoProps/";
            string dstFx = dstRoot + "Fx/";
            Directory.CreateDirectory(dstRoot);
            Directory.CreateDirectory(dstFx);

            void ImportSingleSprite(string srcPath, string dstPath, Vector2 pivot, FilterMode filter = FilterMode.Point)
            {
                if (!File.Exists(srcPath)) return;
                File.Copy(srcPath, dstPath, true);
                AssetDatabase.ImportAsset(dstPath);
                var importer = (TextureImporter)AssetImporter.GetAtPath(dstPath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 96;
                importer.spritePivot = pivot;
                var so = new SerializedObject(importer);
                so.FindProperty("m_Alignment").intValue = (int)SpriteAlignment.Custom;
                so.ApplyModifiedPropertiesWithoutUndo();
                importer.filterMode = filter;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            string[] bottomPivotProps =
            {
                "prop_chest.png", "prop_gate.png",
                "prop_seal_pillar.png", "prop_skull_grave.png", "prop_ancient_shrine.png",
                "prop_skull_mound.png", "prop_dead_branch_tall.png", "prop_grass_tuft.png", "prop_dead_stump.png",
                "landmark_banyan_tree.png", "landmark_tree_village.png",
                "landmark_tree_forest.png", "landmark_tree_crimson.png",
                "landmark_dead_tree_wide.png", "landmark_dead_tree_gnarled.png", "landmark_dead_pine.png",
                "landmark_rock_monolith.png", "landmark_herb_plant.png",
                "bg_bamboo_hills.png", "bg_canyon_red.png",
                "bg_village_hills.png", "bg_meadow_hills.png", "bg_deep_forest.png",
                "bg_cloud_peaks.png", "bg_cloud_sky.png", "bg_canyon_red_wide.png",
                "bg_ancient_ruins.png", "bg_moon_full.png", "bg_arena_dusk.png",
                "bg_sky_fill.png"
            };
            foreach (string fname in bottomPivotProps)
                ImportSingleSprite(Path.Combine(srcRoot, fname), dstRoot + fname, new Vector2(0.5f, 0f));

            string[] topPivotProps = { "prop_vine_a.png", "prop_vine_b.png" };
            foreach (string fname in topPivotProps)
                ImportSingleSprite(Path.Combine(srcRoot, fname), dstRoot + fname, new Vector2(0.5f, 1f));

            string srcVillageDir = Path.Combine(repoRoot, "art-source/probes/combat-arena/village-props/exported");
            string dstVillage = Art + "VillageProps/";
            Directory.CreateDirectory(dstVillage);
            if (Directory.Exists(srcVillageDir))
            {
                var expectedVillage = new HashSet<string>(
                    Directory.GetFiles(srcVillageDir, "*.png").Select(Path.GetFileName),
                    StringComparer.OrdinalIgnoreCase);
                foreach (string existingDst in Directory.GetFiles(dstVillage, "*.png"))
                {
                    string fname = Path.GetFileName(existingDst);
                    if (!expectedVillage.Contains(fname))
                        AssetDatabase.DeleteAsset(dstVillage + fname);
                }
                foreach (string srcFile in Directory.GetFiles(srcVillageDir, "*.png"))
                {
                    string fname = Path.GetFileName(srcFile);
                    ImportSingleSprite(srcFile, dstVillage + fname, new Vector2(0.5f, 0f), FilterMode.Point);
                }
            }

            string srcFxDir = Path.Combine(srcRoot, "fx");
            if (Directory.Exists(srcFxDir))
            {
                var expectedFx = new HashSet<string>(
                    Directory.GetFiles(srcFxDir, "*.png").Select(Path.GetFileName),
                    StringComparer.OrdinalIgnoreCase);
                foreach (string existingDst in Directory.GetFiles(dstFx, "*.png"))
                {
                    string fname = Path.GetFileName(existingDst);
                    if (!expectedFx.Contains(fname))
                        AssetDatabase.DeleteAsset(dstFx + fname);
                }
                foreach (string srcFile in Directory.GetFiles(srcFxDir, "*.png"))
                {
                    string fname = Path.GetFileName(srcFile);
                    ImportSingleSprite(srcFile, dstFx + fname, new Vector2(0.5f, 0f));
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Imported verified NSO world props, loot icons, non-Boss FX frames, and backdrops into " + dstRoot);
        }

        private enum TerrainPalette
        {
            BambooGrass,
            MajoForest,
            MajoRock,
            CitadelRuins
        }

        private static void AddDistantBackdropToRoot(GameObject mapRoot, Sprite bgSprite, float widthUnits, float baseY, Material mat, Color tint, float targetHeight = 13.5f)
        {
            if (bgSprite == null || mapRoot == null) return;
            var existing = mapRoot.transform.Find("DistantBackdrop");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var bgRoot = new GameObject("DistantBackdrop");
            bgRoot.transform.SetParent(mapRoot.transform, false);
            float spW = bgSprite.bounds.size.x;
            float spH = bgSprite.bounds.size.y;
            if (spW <= 0.01f || spH <= 0.01f) return;

            float scale = targetHeight / spH;
            float stepX = spW * scale;
            int count = Mathf.CeilToInt(widthUnits / stepX) + 1;
            for (int i = 0; i < count; i++)
            {
                var tileGo = new GameObject($"Bg_{i}");
                tileGo.transform.SetParent(bgRoot.transform, false);
                tileGo.transform.position = new Vector3((i + 0.5f) * stepX - 1.5f, baseY, 0f);
                tileGo.transform.localScale = new Vector3(scale, scale, 1f);
                var sr = tileGo.AddComponent<SpriteRenderer>();
                sr.sprite = bgSprite;
                sr.sortingOrder = -200;
                sr.sharedMaterial = mat;
                sr.color = tint;
                sr.flipX = (i % 2) == 1;
            }
        }

        private static void AddSkyDecorationToRoot(GameObject mapRoot, string propName, Sprite sp, float worldX, float worldY, int sortingOrder, float scale, Material mat, Color tint)
        {
            if (sp == null || mapRoot == null) return;
            var skyRoot = mapRoot.transform.Find("SkyDecorations");
            if (skyRoot == null)
            {
                var go = new GameObject("SkyDecorations");
                go.transform.SetParent(mapRoot.transform, false);
                skyRoot = go.transform;
            }
            var decGo = new GameObject(propName);
            decGo.transform.SetParent(skyRoot, false);
            decGo.transform.position = new Vector3(worldX, worldY, 0f);
            decGo.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = decGo.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = sortingOrder;
            sr.sharedMaterial = mat;
            sr.color = tint;
        }

        private static void AddLandmarkPropToRoot(GameObject mapRoot, string propName, Sprite sp, float worldX, float worldY, int sortingOrder, float scale, Material mat, bool flipX = false)
            => NsoMapMatrixBuilder.CreateLandmarkProp(mapRoot, propName, sp, worldX, worldY, sortingOrder, scale, mat, flipX);

        private static void PaintNsoWoodHouse(
            Tilemap architecture,
            Tilemap landmarks,
            Func<int, int, TileBase> kitFn,
            int xStart,
            int xEnd,
            int baseRow,
            WoodHouseStyle style,
            Action<string, float, float, float, float, bool> addSurface = null)
        {
            if (xEnd - xStart < 3 || xStart < 1) return;
            int mid = (xStart + xEnd) / 2;

            // Flanking lanterns hang directly beneath the overhanging eaves (xStart - 1 and xEnd + 1)
            architecture.SetTile(new Vector3Int(xStart - 1, baseRow + 1, 0), kitFn(109, 1));
            architecture.SetTile(new Vector3Int(xEnd + 1, baseRow + 1, 0), kitFn(109, 1));

            for (int x = xStart; x <= xEnd; x++)
            {
                bool isEdge = x == xStart || x == xEnd;
                bool isDoor = x == mid;
                bool isWindow = (x - xStart) % 2 == 1 && !isEdge && !isDoor;

                // Ground-level walls/interior/doors
                int row0Tile;
                if (isEdge) row0Tile = 55;
                else if (isDoor) row0Tile = 69;
                else if (style == WoodHouseStyle.Forge) row0Tile = 26;
                else if (style == WoodHouseStyle.StorageInn) row0Tile = 61;
                else if (style == WoodHouseStyle.HerbShop) row0Tile = 68;
                else row0Tile = isWindow ? 68 : 58;
                architecture.SetTile(new Vector3Int(x, baseRow, 0), kitFn(row0Tile, 1));

                // Upper wall / capitals (T1:119 on edge pillars) / windows / shoji
                int row1Tile;
                if (isEdge) row1Tile = 119;
                else if (isDoor) row1Tile = 66;
                else if (style == WoodHouseStyle.HerbShop && isWindow) row1Tile = 60;
                else if (isWindow) row1Tile = 56;
                else row1Tile = 59;
                architecture.SetTile(new Vector3Int(x, baseRow + 1, 0), kitFn(row1Tile, 1));
            }

            // Overhanging eaves and lower roof (xStart - 1 .. xEnd + 1)
            for (int x = xStart - 1; x <= xEnd + 1; x++)
            {
                int eaveTile = x == xStart - 1 ? 97 : (x == xEnd + 1 ? 98 : 91);
                architecture.SetTile(new Vector3Int(x, baseRow + 2, 0), kitFn(eaveTile, 1));

                int roofTile = x == xStart - 1 ? 95 : (x == xEnd + 1 ? 96 : 92);
                architecture.SetTile(new Vector3Int(x, baseRow + 3, 0), kitFn(roofTile, 1));
            }

            // Upper roof crest (xStart .. xEnd)
            for (int x = xStart; x <= xEnd; x++)
            {
                int ridgeTile = x == xStart ? 95 : (x == xEnd ? 96 : 93);
                architecture.SetTile(new Vector3Int(x, baseRow + 4, 0), kitFn(ridgeTile, 1));
            }

            // 2-tier walkable NSO roof platforms (Tier 1 lower eave lip + Tier 2 upper crest, skipping middle slope)
            if (addSurface != null)
            {
                int eaveMin = xStart - 1, eaveMax = xEnd + 1;
                float lowTop = (baseRow + 3.00f) * 0.75f;
                addSurface($"HouseRoof1_{xStart}_{baseRow}", (eaveMin + eaveMax + 1) * 0.375f, lowTop - 0.03125f, (eaveMax - eaveMin + 1) * 0.75f, 0.0625f, true);

                float crestTop = (baseRow + 5.00f) * 0.75f;
                float crestW = Mathf.Max(0.75f, ((xEnd - xStart + 1) - 1.66f) * 0.75f);
                addSurface($"HouseRoof2_{xStart}_{baseRow}", (xStart + xEnd + 1) * 0.375f, crestTop - 0.03125f, crestW, 0.0625f, true);
            }

            if (style == WoodHouseStyle.Forge && landmarks != null)
                landmarks.SetTile(new Vector3Int(xEnd + 1, baseRow, 0), kitFn(61, 1));
        }

        [MenuItem("Huyen Lo/Probes/Rebuild Combat Arena Layout")]
        public static void Build()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlaying || scene.isDirty || scene.path!=ScenePath)
                throw new InvalidOperationException("Open the clean Combat Arena in Edit mode; this replaces only its authored layout.");
            var player=Object.FindAnyObjectByType<BambooProbeMotor>().gameObject;
            var session=player.GetComponent<BambooProbeCombatSession>();var dev=player.GetComponent<BambooProbeDebugTools>();var arena=player.GetComponent<BambooProbeArena>();
            var roster=new[]{0,53,131,134,178,222,203,218,141}.Select(id=>AssetDatabase.LoadAssetAtPath<BambooProbeMobDefinition>(Art+"Mob_"+id+".asset")).ToArray();
            if(roster.Any(d=>d==null))throw new InvalidOperationException("Import the selected arena artwork before rebuilding layout.");

            string[] oldRoots =
            {
                "MapRoot_CombatArena","SpawnGroups",
                "MapRoot_MockBamboo","SpawnGroups_MockBamboo","MapRoot_MockCavern","SpawnGroups_MockCavern",
                "MapRoot_MockVanKhe","SpawnGroups_MockVanKhe",
                "MapRoot_MockThanhTrucVien","SpawnGroups_MockThanhTrucVien",
                "MapRoot_MockLuanVoDai","SpawnGroups_MockLuanVoDai",
                "MapRoot_MockSuongHoa","SpawnGroups_MockSuongHoa",
                "MapRoot_MockTrucAnhLam","SpawnGroups_MockTrucAnhLam",
                "MapRoot_MockBachVanNhai","SpawnGroups_MockBachVanNhai",
                "MapRoot_MockXichNhamCoc","SpawnGroups_MockXichNhamCoc",
                "MapRoot_MockCoAnCamDia","SpawnGroups_MockCoAnCamDia"
            };
            var oldRootSet = new HashSet<string>(oldRoots, StringComparer.Ordinal);
            foreach (var rootGo in scene.GetRootGameObjects())
                if (oldRootSet.Contains(rootGo.name))
                    Object.DestroyImmediate(rootGo);

            var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"PixelUnlit.mat");
            var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/GameArt/Environment/Bamboo/tiles.png");
            string nsoPropsDir = Art + "NsoProps/";
            string villagePropsDir = Art + "VillageProps/";
            ImportNsoWorldPropsAndFx();

            Sprite LoadNsoProp(string fname) => AssetDatabase.LoadAssetAtPath<Sprite>(nsoPropsDir + fname);
            Sprite LoadVillageProp(string fname) => AssetDatabase.LoadAssetAtPath<Sprite>(villagePropsDir + fname);
            Sprite[] LoadNsoFxSeq(string prefix, int maxCount)
            {
                var list = new List<Sprite>();
                for (int i = 0; i < maxCount; i++)
                {
                    var sp = AssetDatabase.LoadAssetAtPath<Sprite>(nsoPropsDir + $"Fx/{prefix}_{i}.png");
                    if (sp != null) list.Add(sp);
                }
                return list.ToArray();
            }

            var spPropChest = LoadNsoProp("prop_chest.png");
            var spPropGate = LoadNsoProp("prop_gate.png");
            var spSealPillar = LoadNsoProp("prop_seal_pillar.png");
            var spSkullGrave = LoadNsoProp("prop_skull_grave.png");
            var spAncientShrine = LoadNsoProp("prop_ancient_shrine.png");
            var spSkullMound = LoadNsoProp("prop_skull_mound.png");
            var spDeadBranchTall = LoadNsoProp("prop_dead_branch_tall.png");
            var spGrassTuft = LoadNsoProp("prop_grass_tuft.png");
            var spDeadStump = LoadNsoProp("prop_dead_stump.png");
            var spVineA = LoadNsoProp("prop_vine_a.png");
            var spVineB = LoadNsoProp("prop_vine_b.png");
            var spBanyan = LoadNsoProp("landmark_banyan_tree.png");
            var spTreeVillage = LoadNsoProp("landmark_tree_village.png");
            var spTreeForest = LoadNsoProp("landmark_tree_forest.png");
            var spTreeCrimson = LoadNsoProp("landmark_tree_crimson.png");
            var spDeadTreeWide = LoadNsoProp("landmark_dead_tree_wide.png");
            var spDeadTreeGnarled = LoadNsoProp("landmark_dead_tree_gnarled.png");
            var spDeadPine = LoadNsoProp("landmark_dead_pine.png");
            var spMonolith = LoadNsoProp("landmark_rock_monolith.png");
            var spHerbPlant = LoadNsoProp("landmark_herb_plant.png");
            var spBgHills = LoadNsoProp("bg_bamboo_hills.png");
            var spBgCanyon = LoadNsoProp("bg_canyon_red.png");
            var spBgVillage = LoadNsoProp("bg_village_hills.png");
            var spBgMeadow = LoadNsoProp("bg_meadow_hills.png");
            var spBgForest = LoadNsoProp("bg_deep_forest.png");
            var spBgCloudPeaks = LoadNsoProp("bg_cloud_peaks.png");
            var spBgCloudSky = LoadNsoProp("bg_cloud_sky.png");
            var spBgCanyonWide = LoadNsoProp("bg_canyon_red_wide.png");
            var spBgRuins = LoadNsoProp("bg_ancient_ruins.png");
            var spBgMoon = LoadNsoProp("bg_moon_full.png");
            var spBgArenaDusk = LoadNsoProp("bg_arena_dusk.png");
            var spBgSkyFill = LoadNsoProp("bg_sky_fill.png");

            var spVSignpost = LoadVillageProp("prop_signpost_weathered.png");
            var spVApothecary = LoadVillageProp("prop_apothecary_table.png");
            var spVHerbBasket = LoadVillageProp("prop_herb_basket.png");
            var spVAnvil = LoadVillageProp("prop_anvil.png");
            var spVBrazier = LoadVillageProp("prop_brazier.png");
            var spVSwordRack = LoadVillageProp("prop_sword_rack.png");
            var spVBowRack = LoadVillageProp("prop_bow_rack.png");
            var spVChestClosed = LoadVillageProp("prop_chest_closed.png");
            var spVChestOpen = LoadVillageProp("prop_chest_open.png");
            var spVBench = LoadVillageProp("prop_wooden_bench.png");
            var spVBanner = LoadVillageProp("prop_banner_crimson.png");

            var fxLevelUpSeq = LoadNsoFxSeq("fx_levelup", 16);
            var fxHealSeq = LoadNsoFxSeq("fx_heal", 16);
            var fxMpSeq = LoadNsoFxSeq("fx_mp", 16);
            var fxQuestSeq = LoadNsoFxSeq("fx_quest", 16);
            string volcanoAtlasPath = "Assets/GameArt/Environment/Volcano/tiles.png";
            string ruinsAtlasPath = "Assets/GameArt/Environment/Ruins/tiles.png";
            string sourceRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "../../.."));
            EnsureAtlasTextureImported(volcanoAtlasPath, Path.Combine(sourceRoot, "art-source/references/nso/maps/assets/tiles/3.png"));
            EnsureAtlasTextureImported(ruinsAtlasPath, Path.Combine(sourceRoot, "art-source/references/nso/maps/assets/tiles/4.png"));
            Sprite LoadRuinsObjectSprite(int objId)
            {
                string objPath = $"Assets/GameArt/Environment/Ruins/Objects/obj_{objId}.png";
                AssetDatabase.ImportAsset(objPath);
                var imp = AssetImporter.GetAtPath(objPath) as TextureImporter;
                if (imp != null && (imp.filterMode != FilterMode.Point || imp.textureCompression != TextureImporterCompression.Uncompressed ||
                    Mathf.Abs(imp.spritePixelsPerUnit - 96f) > 0.01f || imp.spritePivot != new Vector2(0.5f, 0f)))
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.filterMode = FilterMode.Point;
                    imp.mipmapEnabled = false;
                    imp.alphaIsTransparency = true;
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.spritePixelsPerUnit = 96f;
                    var ts = new TextureImporterSettings();
                    imp.ReadTextureSettings(ts);
                    ts.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                    ts.spritePivot = new Vector2(0.5f, 0f);
                    imp.SetTextureSettings(ts);
                    imp.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Sprite>(objPath);
            }
            var spRuinsObj0 = LoadRuinsObjectSprite(0);
            var spRuinsObj7 = LoadRuinsObjectSprite(7);
            var spRuinsObj8 = LoadRuinsObjectSprite(8);
            var spRuinsObj13 = LoadRuinsObjectSprite(13);
            var spRuinsObj17 = LoadRuinsObjectSprite(17);

            TileBase Kit(int number, int sheet = 1) => GetOrCreateNsoTile(number, sheet);

            // =========================================================================
            // ZONE 0: SANDBOX ARENA (PR #4 100% preserved 0..126u, 32 mob slots, 15 CPs)
            // =========================================================================
            var map=new GameObject("MapRoot_CombatArena");map.AddComponent<Grid>().cellSize=new Vector3(.75f,.75f,1);
            TileBase Tile(string name)=>AssetDatabase.LoadAssetAtPath<TileBase>("Assets/GameArt/Environment/Bamboo/Tiles/Bamboo_"+name+".asset");
            Tilemap Layer(string name,int order) => NsoMapMatrixBuilder.CreateTilemapLayer(map, name, order, material);
            var back=Layer("BackgroundBamboo",-100);var terrain=Layer("GroundWithCliffEdges",0);var landmarks=Layer("Landmarks",-15);
            var bridge=Layer("BridgeDeck",0);var front=Layer("BridgeRopeForeground",300);
            var architecture=Layer("VillageWoodHouse",-20);
            var waterBacking=Layer("SubmergedGround",-5);
            var water=Layer("ShallowWater",190);
            var foundation=Layer("StoneFoundation",0);foundation.tileAnchor=new Vector3(.5f,.5f,0);
            foundation.gameObject.SetActive(false);
            var overlay=new GameObject("ColliderOverlay");overlay.transform.SetParent(map.transform,false);overlay.SetActive(false);
            void Surface(string name,float x,float y,float width,float height,bool oneWay=false)
                => NsoMapMatrixBuilder.CreateSurfaceCollider(map, overlay, name, x, y, width, height, oneWay, oneWay ? Color.cyan : Color.yellow, material, null);
            void ShallowWater(string name,int first,int end,int row)
                => NsoMapMatrixBuilder.CreateWaterVolume(map, name, first * .75f, end * .75f, row * .75f, row * .75f + 7f / 16f, Set);
            const int minTileX=0,riverStart=104,riverEnd=126,riverBed=3,skyRow=24,maxTileX=168;
            int Height(int x)
            {
                if(x<minTileX || x>=maxTileX || x>=40 && x<riverStart)return 0;
                if(x<32)return 3;
                if(x<40)return 4;
                if(x<riverEnd)return riverBed;
                if(x<128)return 5;
                return 4;
            }
            int start=minTileX;
            for(int x=minTileX;x<maxTileX;x++)
            {
                int h=Height(x),left=Height(x-1),right=Height(x+1);
                foundation.SetTile(new Vector3Int(x,-1,0),Kit(127,2));
                for(int y=0;y<h;y++)
                {
                    string tile=y==h-1 ? left<h ? "Grass_Left" : right<h ? "Grass_Right" : "Grass_Top" :
                        y>=left ? "Earth_Left" : y>=right ? "Earth_Right" : "Earth_Fill";
                    terrain.SetTile(new Vector3Int(x,y,0),Tile(x>=riverStart && x<riverEnd?"Earth_Fill":tile));
                }
                if(x==maxTileX-1 || Height(x+1)!=h){if(h>0)Surface("Solid_"+start+"_"+x,(start+x+1)*.375f,h*.375f,(x-start+1)*.75f,h*.75f);start=x+1;}
                if(x%11==0 && ((x>=21 && x<40) || x>=154))
                {
                    for(int y=h;y<h+7;y++)back.SetTile(new Vector3Int(x,y,0),Tile("Bamboo_Stem_A"));
                    back.SetTile(new Vector3Int(x,h+6,0),Tile("Bamboo_Leaves"));
                }
                if(h>0 && x>=21 && x<168 && x%27==0)landmarks.SetTile(new Vector3Int(x,h,0),Tile("Rock_Small"));
            }

            // Village NPC Hub in Zone 0 (x = 0..20 tiles, flush on ground row 3, 2-tier walkable roofs)
            PaintNsoWoodHouse(architecture, landmarks, Kit, 2, 5, 3, WoodHouseStyle.Forge, Surface);
            PaintNsoWoodHouse(architecture, landmarks, Kit, 13, 18, 3, WoodHouseStyle.HerbShop, Surface);
            landmarks.SetTile(new Vector3Int(8, 3, 0), Kit(111, 1));
            landmarks.SetTile(new Vector3Int(10, 3, 0), Kit(28, 1));
            landmarks.SetTile(new Vector3Int(20, 3, 0), Kit(27, 1));
            AddLandmarkPropToRoot(map, "SandboxBanyanTree", spBanyan, 7.2f, Height(9) * 0.75f, -35, 0.92f, material);
            AddLandmarkPropToRoot(map, "SandboxHerbPlant", spHerbPlant, 14.8f, Height(19) * 0.75f, -12, 1.0f, material);
            AddDistantBackdropToRoot(map, spBgHills, 126f, 0.50f, material, new Color(0.84f, 0.90f, 0.88f, 0.92f));
            var source=JsonUtility.FromJson<SourceMap>(File.ReadAllText(Path.Combine(sourceRoot,"art-source/probes/combat-arena/map058.json")));
            const int sourceX=40;
            string waterfallPath=Art+"Map058Waterfall.png";
            if(!File.Exists(waterfallPath))File.Copy(Path.Combine(sourceRoot,"art-source/references/nso/maps/assets/tiles/wtf.png"),waterfallPath);
            AssetDatabase.ImportAsset(waterfallPath);
            var importer=(TextureImporter)AssetImporter.GetAtPath(waterfallPath);importer.textureType=TextureImporterType.Default;importer.filterMode=FilterMode.Point;
            importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            var fall=AssetDatabase.LoadAssetAtPath<BambooProbeWaterTile>(Art+"Map058Waterfall.asset");
            if(fall==null)
            {
                fall=ScriptableObject.CreateInstance<BambooProbeWaterTile>();AssetDatabase.CreateAsset(fall,Art+"Map058Waterfall.asset");
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(waterfallPath);fall.frames=new Sprite[4];
                for(int i=0;i<4;i++){fall.frames[i]=Sprite.Create(texture,new Rect(0,texture.height-(i+1)*72,72,72),new Vector2(.5f,0),96);AssetDatabase.AddObjectToAsset(fall.frames[i],fall);}
                fall.sprite=fall.frames[0];fall.colliderType=UnityEngine.Tilemaps.Tile.ColliderType.None;EditorUtility.SetDirty(fall);
            }

            string waterfallTopPath = Art + "MapWaterfallTop.png";
            if (!File.Exists(waterfallTopPath))
                File.Copy(Path.Combine(sourceRoot, "art-source/references/nso/maps/assets/tiles/twtf.png"), waterfallTopPath);
            AssetDatabase.ImportAsset(waterfallTopPath);
            var topImporter = (TextureImporter)AssetImporter.GetAtPath(waterfallTopPath);
            topImporter.textureType = TextureImporterType.Default;
            topImporter.filterMode = FilterMode.Point;
            topImporter.mipmapEnabled = false;
            topImporter.alphaIsTransparency = true;
            topImporter.textureCompression = TextureImporterCompression.Uncompressed;
            topImporter.SaveAndReimport();
            var fallTop = AssetDatabase.LoadAssetAtPath<BambooProbeWaterTile>(Art + "MapWaterfallTop.asset");
            if (fallTop == null)
            {
                fallTop = ScriptableObject.CreateInstance<BambooProbeWaterTile>();
                AssetDatabase.CreateAsset(fallTop, Art + "MapWaterfallTop.asset");
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(waterfallTopPath);
                fallTop.frames = new Sprite[4];
                for (int i = 0; i < 4; i++)
                {
                    fallTop.frames[i] = Sprite.Create(texture, new Rect(0, texture.height - (i + 1) * 72, 72, 72), new Vector2(.5f, 0), 96);
                    AssetDatabase.AddObjectToAsset(fallTop.frames[i], fallTop);
                }
                fallTop.sprite = fallTop.frames[0];
                fallTop.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None;
                EditorUtility.SetDirty(fallTop);
            }
            for(int row=0;row<source.height;row++)for(int col=1;col<source.width-1;col++)
            {
                int id=source.cells[row*source.width+col];
                if(id==0 || col<3)continue;
                var cell=new Vector3Int(sourceX+col,source.height-row-1,0);
                if(id==18 && col>=27 && col<=29 && row==6)continue;
                if(id==17 || id==18){back.SetTile(cell,fall);continue;}
                if(id==19)
                {
                    int above=row==0?0:source.cells[(row-1)*source.width+col];
                    if(above==17 || above==18)waterBacking.SetTile(cell,fall);
                    else if(above is 2 or 3 or 4 or 5 or 6 or 20 or 21 or 22 or 23 or 36 or 37 or 38 or 39 or 61)
                        waterBacking.SetTile(cell,Kit(22));
                    water.SetTile(cell,Tile("Water_Surface"));
                    continue;
                }
                if(id==61){terrain.SetTile(cell,Kit(22));continue;}
                if(id==109){architecture.SetTile(cell,Kit(93,2));continue;}
                if(id==100 || col>=24 && id>=8 && id<=14 || col==61 && id>=40 && id<=52)continue;
                if(id==78 || id==79)id=55;
                else if(id==88 || id==89 || id==90)id=69;
                else if(id==57 || id>=80 && id<=86)id=99;
                bool scenery=id>=8 && id<=16 || id>=24 && id<=34 || id>=40 && id<=52;
                (scenery?back:terrain).SetTile(cell,Kit(id));
                if(source.cells[row*source.width+col]==37 || source.cells[row*source.width+col]==38)
                    Surface("Nso058_LeftWall",(sourceX+col)*.75f+.025f,(source.height-row-.5f)*.75f,.05f,.75f);
                if(source.cells[row*source.width+col]==36 || source.cells[row*source.width+col]==39)
                    Surface("Nso058_RightWall",(sourceX+col+1)*.75f-.025f,(source.height-row-.5f)*.75f,.05f,.75f);
            }
            foreach(int col in new[]{25,38})
                back.SetTile(new Vector3Int(sourceX+col,source.height-1,0),Kit(49));
            foreach(var (left,right) in new[]{(29,33),(42,44),(45,48),(53,55),(56,58)})
                for(int col=left;col<=right;col++)
                    back.SetTile(new Vector3Int(sourceX+col,source.height,0),Kit(col==left?51:col==right?52:49));
            for(int y=source.height;y<=skyRow;y++)
                for(int col=50;col<=51;col++)back.SetTile(new Vector3Int(sourceX+col,y,0),fall);
            foreach(var run in source.tops)
            {
                int startCol=Mathf.Max(run.x,3),width=run.x+run.width-startCol;if(width<=0)continue;
                float top=(source.height-run.y)*.75f;
                Surface("Nso058_Top_"+run.y+"_"+run.x,(sourceX+startCol+width*.5f)*.75f,top-.03125f,width*.75f,.0625f,true);
            }
            for(int col=40;col<43;col++)for(int y=0;y<3;y++)terrain.SetTile(new Vector3Int(col,y,0),Tile(y==2?"Grass_Top":"Earth_Fill"));
            Surface("Nso058_Entrance",31.125f,1.125f,2.25f,2.25f);
            for(int col=102;col<104;col++)for(int y=0;y<5;y++)terrain.SetTile(new Vector3Int(col,y,0),Tile(y==4?"Grass_Top":"Earth_Fill"));
            Surface("Nso058_RiverBankJoin",77.25f,1.875f,1.5f,3.75f);
            ShallowWater("Map058_Shallow",sourceX+27,sourceX+56,1);
            void SuspendedDeck(string name,int first,int end,int row)
            {
                for(int x=first;x<end;x++)
                {
                    bridge.SetTile(new Vector3Int(x,row,0),Kit(7,2));
                    front.SetTile(new Vector3Int(x,row+1,0),Kit(24,2));
                }
                foreach(var x in new[]{first+1,end-2})
                    for(int y=row+1;y<=skyRow;y++)
                        architecture.SetTile(new Vector3Int(x,y,0),Kit(53,2));
                Surface(name,(first+end)*.375f,(row+1)*.75f-.0625f,(end-first)*.75f,.125f,true);
            }
            SuspendedDeck("SuspendedDeck",128,142,6);
            SuspendedDeck("SuspendedDeck_Mid",133,140,8);
            SuspendedDeck("SuspendedDeck_Top",137,145,10);

            for(int x=riverStart;x<riverEnd;x++)
            {
                bridge.SetTile(new Vector3Int(x,4,0),Tile("Bridge_Deck"));
                front.SetTile(new Vector3Int(x,5,0),Tile("Bridge_Railing"));
                water.SetTile(new Vector3Int(x,riverBed,0),Tile("Water_Surface"));
            }
            ShallowWater("RiverShallow",riverStart,riverEnd,riverBed);
            foreach(int x in new[]{104,110,117,125})for(int y=riverBed;y<5;y++)
                architecture.SetTile(new Vector3Int(x,y,0),Kit(55,2));
            Surface("BridgeOverWater",(riverStart+riverEnd)*.375f,3.71875f,(riverEnd-riverStart)*.75f,.0625f,true);
            string wallMatPath = Art + "NoFrictionWall.physicsMaterial2D";
            var wallMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(wallMatPath);
            if (wallMaterial == null)
            {
                wallMaterial = new PhysicsMaterial2D("NoFrictionWall") { friction = 0f, bounciness = 0f };
                AssetDatabase.CreateAsset(wallMaterial, wallMatPath);
            }
            else
            {
                wallMaterial.friction = 0f;
                wallMaterial.bounciness = 0f;
                EditorUtility.SetDirty(wallMaterial);
            }
            void AddMapEdgeWalls(GameObject targetMap, float westInnerX, float eastInnerX, float heightUnits, PhysicsMaterial2D wallMat)
            {
                void MakeWall(string wName, float centerX)
                {
                    var wGo = new GameObject(wName);
                    wGo.transform.SetParent(targetMap.transform, false);
                    wGo.transform.position = new Vector3(centerX, (heightUnits + 4f) * 0.5f, 0f);
                    var bc = wGo.AddComponent<BoxCollider2D>();
                    bc.size = new Vector2(0.5f, heightUnits + 8f);
                    bc.isTrigger = false;
                    bc.sharedMaterial = wallMat;
                }
                MakeWall("MapWall_Left", westInnerX - 0.25f);
                MakeWall("MapWall_Right", eastInnerX + 0.25f);
            }

            var bounds = NsoMapMatrixBuilder.CreateCameraBounds(map, 0f, 0f, 126f, ArenaMockZoneManager.StandardCameraBoundsHeight);
            AddMapEdgeWalls(map, 0.25f, 126f, 18f, wallMaterial);
            // Curated grounded village props along the Sandbox plaza (tucked -0.02u into grass turf)
            AddLandmarkPropToRoot(map, "Sandbox_Anvil", spVAnvil, 1.00f, 2.23f, -8, 1f, material);
            AddLandmarkPropToRoot(map, "Sandbox_Brazier", spVBrazier, 4.95f, 2.23f, -8, 1f, material);
            AddLandmarkPropToRoot(map, "Sandbox_Bench", spVBench, 6.20f, 2.23f, -8, 1f, material);
            AddLandmarkPropToRoot(map, "Sandbox_Apothecary", spVApothecary, 15.65f, 2.23f, -8, 1f, material);
            AddLandmarkPropToRoot(map, "Sandbox_HerbBasket", spVHerbBasket, 16.95f, 2.23f, -8, 1f, material);
            var confiner=Object.FindAnyObjectByType<CinemachineConfiner2D>();
            var vcam=Object.FindAnyObjectByType<CinemachineCamera>();
            var probeCam=Object.FindAnyObjectByType<BambooProbeCamera>();
            confiner.BoundingShape2D=bounds;
            Set(confiner, "OversizeWindow.Enabled", p => p.boolValue = true);
            Set(confiner, "OversizeWindow.MaxWindowSize", p => p.floatValue = 0f);
            confiner.InvalidateBoundingShapeCache();

            // =========================================================================
            // 8 AUTHENTIC NSO MATRIX MAPS (art-source/maps/*.json via Shared Domain)
            // =========================================================================
            var matrixCtx = new NsoMapMatrixBuilder.BuildContext
            {
                spriteMaterial = material,
                wallMaterial = wallMaterial,
                kit = Kit,
                bambooTile = Tile,
                waterFall = fall,
                waterFallTop = fallTop,
                setProp = Set,
                sprites = new Dictionary<string, Sprite>(StringComparer.Ordinal)
                {
                    { "bg_bamboo_hills", spBgHills },
                    { "bg_village_hills", spBgVillage },
                    { "bg_meadow_hills", spBgMeadow },
                    { "bg_deep_forest", spBgForest },
                    { "bg_cloud_peaks", spBgCloudPeaks },
                    { "bg_canyon_red_wide", spBgCanyonWide },
                    { "bg_canyon_red", spBgCanyon },
                    { "bg_ancient_ruins", spBgRuins },
                    { "bg_arena_dusk", spBgArenaDusk },
                    { "bg_moon_full", spBgMoon },
                    { "bg_sky_fill", spBgSkyFill },
                    { "obj_0", spRuinsObj0 },
                    { "obj_7", spRuinsObj7 },
                    { "obj_8", spRuinsObj8 },
                    { "obj_13", spRuinsObj13 },
                    { "obj_17", spRuinsObj17 },
                    // VillageProps (ground-tucked PixelLab wood/craft props)
                    { "prop_anvil", spVAnvil },
                    { "prop_apothecary_table", spVApothecary },
                    { "prop_banner_crimson", spVBanner },
                    { "prop_bow_rack", spVBowRack },
                    { "prop_brazier", spVBrazier },
                    { "prop_chest_closed", spVChestClosed },
                    { "prop_chest_open", spVChestOpen },
                    { "prop_herb_basket", spVHerbBasket },
                    { "prop_signpost_weathered", spVSignpost },
                    { "prop_sword_rack", spVSwordRack },
                    { "prop_wooden_bench", spVBench },
                    // NsoProps (curated Object/3 & landmark props)
                    { "prop_seal_pillar", spSealPillar },
                    { "prop_skull_mound", spSkullMound },
                    { "prop_skull_grave", spSkullGrave },
                    { "prop_dead_branch_tall", spDeadBranchTall },
                    { "prop_grass_tuft", spGrassTuft },
                    { "prop_dead_stump", spDeadStump },
                    { "prop_ancient_shrine", spAncientShrine },
                    { "prop_vine_a", spVineA },
                    { "prop_vine_b", spVineB },
                    { "landmark_banyan_tree", spBanyan },
                    { "landmark_tree_village", spTreeVillage },
                    { "landmark_tree_forest", spTreeForest },
                    { "landmark_tree_crimson", spTreeCrimson },
                    { "landmark_dead_tree_wide", spDeadTreeWide },
                    { "landmark_dead_tree_gnarled", spDeadTreeGnarled },
                    { "landmark_dead_pine", spDeadPine },
                    { "landmark_rock_monolith", spMonolith },
                    { "landmark_herb_plant", spHerbPlant },
                }
            };

            NsoMapMatrixBuilder.BuildResult BuildCanonicalZone(string mapRootName, string jsonRelPath)
            {
                // Canonical JSON retains existing NPC/exit eligibility metadata.
                // Approved modules never render or derive collision from its NSO cells.
                var canonical = NsoMapMatrixBuilder.LoadMatrixJson(jsonRelPath);
                var source = HuyenLo.MapArtwork.Editor.GameplayMapAuthoring.FindSource(canonical.zoneId);
                if (source != null)
                {
                    var approved = HuyenLo.MapArtwork.Editor.GameplayMapAuthoring.BuildApproved(
                        scene, mapRootName, source, Vector2.zero);
                    return new NsoMapMatrixBuilder.BuildResult {
                        data=canonical, root=approved.root, overlay=approved.overlay, bounds=approved.bounds
                    };
                }
                var built = NsoMapMatrixBuilder.BuildFromJson(mapRootName, jsonRelPath, matrixCtx);
                float ts = ZoneMatrixTopology.TileSize;
                float westInnerX = built.data.closedLeftWall ? ts : ts - 0.50f;
                float eastInnerX = built.data.closedRightWall ? Mathf.Max(ts * 2f, (built.data.width - 1) * ts) : Mathf.Max(ts * 2f, (built.data.width - 1) * ts) + 0.50f;
                float heightUnits = Mathf.Max(built.data.height - 1, 14) * ts;
                AddMapEdgeWalls(built.root, westInnerX, eastInnerX, heightUnits, wallMaterial);
                return built;
            }

            var vkBuilt   = BuildCanonicalZone("MapRoot_MockVanKhe",        "art-source/maps/van_khe_thon.json");
            var ttvBuilt  = BuildCanonicalZone("MapRoot_MockThanhTrucVien", "art-source/maps/thanh_truc_vien.json");
            var lvdBuilt  = BuildCanonicalZone("MapRoot_MockLuanVoDai",     "art-source/maps/luan_vo_dai.json");
            var shnBuilt  = BuildCanonicalZone("MapRoot_MockSuongHoa",      "art-source/maps/suong_hoa_nguyen.json");
            var talBuilt  = BuildCanonicalZone("MapRoot_MockTrucAnhLam",    "art-source/maps/truc_anh_lam.json");
            var bvnBuilt  = BuildCanonicalZone("MapRoot_MockBachVanNhai",   "art-source/maps/bach_van_nhai.json");
            var xncBuilt  = BuildCanonicalZone("MapRoot_MockXichNhamCoc",   "art-source/maps/xich_nham_coc.json");
            var coanBuilt = BuildCanonicalZone("MapRoot_MockCoAnCamDia",    "art-source/maps/co_an_cam_dia.json");

            Transform MakeZoneAnchor(GameObject parentMap, string goName, float x, float y)
            {
                var iRoot = parentMap.transform.Find("WorldInteractables");
                if (iRoot == null)
                {
                    var rGo = new GameObject("WorldInteractables");
                    rGo.transform.SetParent(parentMap.transform, false);
                    iRoot = rGo.transform;
                }
                var go = new GameObject(goName);
                go.transform.SetParent(iRoot, false);
                go.transform.position = new Vector3(x, y, 0f);
                return go.transform;
            }

            ZoneExitSpec RequireExit(ZoneMapMatrixData d, string id)
                => Array.Find(d.exits ?? Array.Empty<ZoneExitSpec>(), e => e != null && e.id == id)
                   ?? throw new InvalidOperationException($"Exit '{id}' missing in {d.zoneId}");
            ZoneInteractableSpec RequireInter(ZoneMapMatrixData d, string id)
                => Array.Find(d.interactables ?? Array.Empty<ZoneInteractableSpec>(), i => i != null && i.id == id)
                   ?? throw new InvalidOperationException($"Interactable '{id}' missing in {d.zoneId}");

            // Note: Vân Khê Thôn intentionally has ZERO walkable gravestone portal to Luận Võ Đài (online PvP wager via Hạo Vũ).
            var vkExTtvData  = RequireExit(vkBuilt.data, "exit_vk_to_ttv");
            var vkSaData     = RequireInter(vkBuilt.data, "anchor_vankhe");
            var vkExShnData  = RequireExit(vkBuilt.data, "exit_vk_to_shn");
            var vkExitTtv    = MakeZoneAnchor(vkBuilt.root, "EdgeExit_VkToTtv",  vkExTtvData.x, vkExTtvData.y);
            var vkAnchor     = MakeZoneAnchor(vkBuilt.root, "SafeAnchor_VanKhe", vkSaData.x,    vkSaData.y);
            var vkExitShn    = MakeZoneAnchor(vkBuilt.root, "EdgeExit_VkToShn",  vkExShnData.x, vkExShnData.y);

            var ttvRackData  = RequireInter(ttvBuilt.data, "prop_hv_supply");
            var ttvExVkData  = RequireExit(ttvBuilt.data, "exit_ttv_to_vk");
            var ttvAnchor    = MakeZoneAnchor(ttvBuilt.root, "SafeAnchor_ThanhTruc",       ttvBuilt.data.defaultSpawnX, ttvBuilt.data.defaultSpawnY - 0.05f);
            var ttvRack      = MakeZoneAnchor(ttvBuilt.root, "QuestProp_HV_Q2_SupplyRack", ttvRackData.x,               ttvRackData.y);
            var ttvExitVk    = MakeZoneAnchor(ttvBuilt.root, "EdgeExit_TtvToVk",           ttvExVkData.x,               ttvExVkData.y);

            var lvdSaData    = RequireInter(lvdBuilt.data, "anchor_luanvodai");
            var lvdAnchor    = MakeZoneAnchor(lvdBuilt.root, "SafeAnchor_LuanVoDai",       lvdSaData.x, lvdSaData.y);

            var shnExVkData  = RequireExit(shnBuilt.data, "exit_shn_to_vk");
            var shnExTalData = RequireExit(shnBuilt.data, "exit_shn_to_tal");
            var shnExitVk    = MakeZoneAnchor(shnBuilt.root, "EdgeExit_ShnToVk",           shnExVkData.x,                 shnExVkData.y);
            var shnAnchor    = MakeZoneAnchor(shnBuilt.root, "SafeAnchor_SuongHoa",        shnBuilt.data.defaultSpawnX, shnBuilt.data.defaultSpawnY - 0.05f);
            var shnExitTal   = MakeZoneAnchor(shnBuilt.root, "EdgeExit_ShnToTal",          shnExTalData.x,                shnExTalData.y);

            var talExShnData = RequireExit(talBuilt.data, "exit_tal_to_shn");
            var talSeal1Data = RequireInter(talBuilt.data, "SealPlacement_1");
            var talExBvnData = RequireExit(talBuilt.data, "exit_tal_to_bvn");
            var talExitShn   = MakeZoneAnchor(talBuilt.root, "EdgeExit_TalToShn",          talExShnData.x,                talExShnData.y);
            var talAnchor    = MakeZoneAnchor(talBuilt.root, "SafeAnchor_TrucAnhLam",      talBuilt.data.defaultSpawnX, talBuilt.data.defaultSpawnY - 0.05f);
            var talSeal1     = MakeZoneAnchor(talBuilt.root, "QuestProp_SealPlacement_1",  talSeal1Data.x,                talSeal1Data.y);
            var talExitBvn   = MakeZoneAnchor(talBuilt.root, "EdgeExit_TalToBvn",          talExBvnData.x,                talExBvnData.y);

            var bvnExTalData = RequireExit(bvnBuilt.data, "exit_bvn_to_tal");
            var bvnSeal2Data = RequireInter(bvnBuilt.data, "SealPlacement_2");
            var bvnExXncData = RequireExit(bvnBuilt.data, "exit_bvn_to_xnc");
            var bvnExitTal   = MakeZoneAnchor(bvnBuilt.root, "EdgeExit_BvnToTal",          bvnExTalData.x,                bvnExTalData.y);
            var bvnAnchor    = MakeZoneAnchor(bvnBuilt.root, "SafeAnchor_BachVanNhai",     bvnBuilt.data.defaultSpawnX, bvnBuilt.data.defaultSpawnY - 0.05f);
            var bvnSeal2     = MakeZoneAnchor(bvnBuilt.root, "QuestProp_SealPlacement_2",  bvnSeal2Data.x,                bvnSeal2Data.y);
            var bvnExitXnc   = MakeZoneAnchor(bvnBuilt.root, "EdgeExit_BvnToXnc",          bvnExXncData.x,                bvnExXncData.y);

            var xncExBvnData = RequireExit(xncBuilt.data, "exit_xnc_to_bvn");
            var xncSeal3Data = RequireInter(xncBuilt.data, "SealPlacement_3");
            var xncExCoData  = RequireExit(xncBuilt.data, "exit_xnc_to_coan");
            var xncExitBvn   = MakeZoneAnchor(xncBuilt.root, "EdgeExit_XncToBvn",          xncExBvnData.x,                xncExBvnData.y);
            var xncAnchor    = MakeZoneAnchor(xncBuilt.root, "SafeAnchor_XichNhamCoc",     xncBuilt.data.defaultSpawnX, xncBuilt.data.defaultSpawnY - 0.05f);
            var xncSeal3     = MakeZoneAnchor(xncBuilt.root, "QuestProp_SealPlacement_3",  xncSeal3Data.x,                xncSeal3Data.y);
            var xncExitCoan  = MakeZoneAnchor(xncBuilt.root, "EdgeExit_XncToCoan",         xncExCoData.x,                 xncExCoData.y);

            var coExXncData  = RequireExit(coanBuilt.data, "exit_coan_to_xnc");
            var coanExitXnc  = MakeZoneAnchor(coanBuilt.root, "EdgeExit_CoanToXnc",        coExXncData.x,                 coExXncData.y);
            var coanAnchor   = MakeZoneAnchor(coanBuilt.root, "SafeAnchor_CoAn",            coanBuilt.data.defaultSpawnX, coanBuilt.data.defaultSpawnY - 0.05f);

            var motor=player.GetComponent<BambooProbeMotor>();
            var economy=EnsureComponent<ArenaEconomySession>(player);
            var audioPresenter=EnsureComponent<ArenaAudioPresenter>(player);
            var lootSession=EnsureComponent<GroundLootSession>(player);
            var lootPresenter=EnsureComponent<GroundLootPresenter>(player);
            var questSession=EnsureComponent<QuestSession>(player);
            var worldInteractableSession=EnsureComponent<WorldInteractableSession>(player);
            var interactablePresenter=EnsureComponent<InteractablePresenter>(player);
            var feedbackFx=EnsureComponent<ArenaFeedbackFxPresenter>(player);
            var zoneManager=EnsureComponent<ArenaMockZoneManager>(player);

            Set(feedbackFx,"spriteMaterial",p=>p.objectReferenceValue=material);
            Refs(feedbackFx,"levelUpFrames",fxLevelUpSeq.Cast<Object>().ToArray());
            Refs(feedbackFx,"healFrames",fxHealSeq.Cast<Object>().ToArray());
            Refs(feedbackFx,"mpFrames",fxMpSeq.Cast<Object>().ToArray());
            Refs(feedbackFx,"questSparkleFrames",fxQuestSeq.Cast<Object>().ToArray());

            Set(audioPresenter,"motor",p=>p.objectReferenceValue=motor);
            Set(audioPresenter,"combat",p=>p.objectReferenceValue=session);
            Set(audioPresenter,"economy",p=>p.objectReferenceValue=economy);

            Set(lootSession,"combat",p=>p.objectReferenceValue=session);
            Set(lootSession,"economy",p=>p.objectReferenceValue=economy);
            Set(lootSession,"motor",p=>p.objectReferenceValue=motor);
            Set(lootSession,"audioPresenter",p=>p.objectReferenceValue=audioPresenter);

            Set(lootPresenter,"lootSession",p=>p.objectReferenceValue=lootSession);
            Set(lootPresenter,"economy",p=>p.objectReferenceValue=economy);
            Set(lootPresenter,"motor",p=>p.objectReferenceValue=motor);

            var authoredAnchors=new[]
            {
                // Vân Khê Thôn
                new WorldInteractableAnchor
                {
                    id="exit_vk_to_ttv",
                    zoneId=ArenaMockZoneManager.VanKheZoneId,
                    kind=WorldInteractableKind.EdgeExit,
                    displayName="Sang Thanh Trúc Viện",
                    anchor=vkExitTtv,
                    destinationZoneId=ArenaMockZoneManager.ThanhTrucVienZoneId,
                    destinationPos=new Vector2(vkExTtvData.destinationX, vkExTtvData.destinationY),
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="anchor_vankhe",
                    zoneId=ArenaMockZoneManager.VanKheZoneId,
                    kind=WorldInteractableKind.SafeAnchor,
                    displayName="Điểm An Toàn · Vân Khê Thôn",
                    anchor=vkAnchor,
                    grantsSafeHeal=true,
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="exit_vk_to_shn",
                    zoneId=ArenaMockZoneManager.VanKheZoneId,
                    kind=WorldInteractableKind.EdgeExit,
                    displayName="Sang Sương Hoa Nguyên",
                    anchor=vkExitShn,
                    destinationZoneId=ArenaMockZoneManager.SuongHoaZoneId,
                    destinationPos=new Vector2(vkExShnData.destinationX, vkExShnData.destinationY),
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                // Thanh Trúc Viện
                new WorldInteractableAnchor
                {
                    id="anchor_ttv",
                    zoneId=ArenaMockZoneManager.ThanhTrucVienZoneId,
                    kind=WorldInteractableKind.SafeAnchor,
                    displayName="Điểm An Toàn · Thanh Trúc Viện",
                    anchor=ttvAnchor,
                    grantsSafeHeal=true,
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="HV_Q2_SupplyRack",
                    zoneId=ArenaMockZoneManager.ThanhTrucVienZoneId,
                    kind=WorldInteractableKind.QuestProp,
                    displayName="Hòm Binh Khí Tân Thủ",
                    anchor=ttvRack,
                    requiredQuestId="Q2",
                    requiredLevel=1,
                    rewardItemId="",
                    rewardQty=0,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="exit_ttv_to_vk",
                    zoneId=ArenaMockZoneManager.ThanhTrucVienZoneId,
                    kind=WorldInteractableKind.EdgeExit,
                    displayName="Về Vân Khê Thôn",
                    anchor=ttvExitVk,
                    destinationZoneId=ArenaMockZoneManager.VanKheZoneId,
                    destinationPos=new Vector2(ttvExVkData.destinationX, ttvExVkData.destinationY),
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                // Luận Võ Đài (sealed 2-wall duel arena; return via Hạo Vũ)
                new WorldInteractableAnchor
                {
                    id="anchor_lvd",
                    zoneId=ArenaMockZoneManager.LuanVoDaiZoneId,
                    kind=WorldInteractableKind.SafeAnchor,
                    displayName="Điểm An Toàn · Luận Võ Đài",
                    anchor=lvdAnchor,
                    grantsSafeHeal=true,
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                // Sương Hoa Nguyên
                new WorldInteractableAnchor
                {
                    id="exit_shn_to_vk",
                    zoneId=ArenaMockZoneManager.SuongHoaZoneId,
                    kind=WorldInteractableKind.EdgeExit,
                    displayName="Về Vân Khê Thôn",
                    anchor=shnExitVk,
                    destinationZoneId=ArenaMockZoneManager.VanKheZoneId,
                    destinationPos=new Vector2(shnExVkData.destinationX, shnExVkData.destinationY),
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="anchor_shn",
                    zoneId=ArenaMockZoneManager.SuongHoaZoneId,
                    kind=WorldInteractableKind.SafeAnchor,
                    displayName="Điểm An Toàn · Sương Hoa Nguyên",
                    anchor=shnAnchor,
                    grantsSafeHeal=true,
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="exit_shn_to_tal",
                    zoneId=ArenaMockZoneManager.SuongHoaZoneId,
                    kind=WorldInteractableKind.EdgeExit,
                    displayName="Sang Trúc Ảnh Lâm",
                    anchor=shnExitTal,
                    destinationZoneId=ArenaMockZoneManager.TrucAnhLamZoneId,
                    destinationPos=new Vector2(shnExTalData.destinationX, shnExTalData.destinationY),
                    requiredQuestId="Q6",
                    requiredLevel=5,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                // Trúc Ảnh Lâm
                new WorldInteractableAnchor
                {
                    id="exit_tal_to_shn",
                    zoneId=ArenaMockZoneManager.TrucAnhLamZoneId,
                    kind=WorldInteractableKind.EdgeExit,
                    displayName="Về Sương Hoa Nguyên",
                    anchor=talExitShn,
                    destinationZoneId=ArenaMockZoneManager.SuongHoaZoneId,
                    destinationPos=new Vector2(talExShnData.destinationX, talExShnData.destinationY),
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="anchor_tal",
                    zoneId=ArenaMockZoneManager.TrucAnhLamZoneId,
                    kind=WorldInteractableKind.SafeAnchor,
                    displayName="Điểm An Toàn · Trúc Ảnh Lâm",
                    anchor=talAnchor,
                    grantsSafeHeal=true,
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="SealPlacement_1",
                    zoneId=ArenaMockZoneManager.TrucAnhLamZoneId,
                    kind=WorldInteractableKind.QuestProp,
                    displayName="Trấn Ấn I · Trúc Ảnh",
                    anchor=talSeal1,
                    requiredQuestId="Q11",
                    requiredLevel=15,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="exit_tal_to_bvn",
                    zoneId=ArenaMockZoneManager.TrucAnhLamZoneId,
                    kind=WorldInteractableKind.EdgeExit,
                    displayName="Sang Bạch Vân Nhai",
                    anchor=talExitBvn,
                    destinationZoneId=ArenaMockZoneManager.BachVanNhaiZoneId,
                    destinationPos=new Vector2(talExBvnData.destinationX, talExBvnData.destinationY),
                    requiredQuestId="Q8",
                    requiredLevel=8,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                // Bạch Vân Nhai
                new WorldInteractableAnchor
                {
                    id="exit_bvn_to_tal",
                    zoneId=ArenaMockZoneManager.BachVanNhaiZoneId,
                    kind=WorldInteractableKind.EdgeExit,
                    displayName="Về Trúc Ảnh Lâm",
                    anchor=bvnExitTal,
                    destinationZoneId=ArenaMockZoneManager.TrucAnhLamZoneId,
                    destinationPos=new Vector2(bvnExTalData.destinationX, bvnExTalData.destinationY),
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="anchor_bvn",
                    zoneId=ArenaMockZoneManager.BachVanNhaiZoneId,
                    kind=WorldInteractableKind.SafeAnchor,
                    displayName="Điểm An Toàn · Bạch Vân Nhai",
                    anchor=bvnAnchor,
                    grantsSafeHeal=true,
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="SealPlacement_2",
                    zoneId=ArenaMockZoneManager.BachVanNhaiZoneId,
                    kind=WorldInteractableKind.QuestProp,
                    displayName="Trấn Ấn II · Bạch Vân",
                    anchor=bvnSeal2,
                    requiredQuestId="Q11",
                    requiredLevel=15,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="exit_bvn_to_xnc",
                    zoneId=ArenaMockZoneManager.BachVanNhaiZoneId,
                    kind=WorldInteractableKind.EdgeExit,
                    displayName="Sang Xích Nham Cốc",
                    anchor=bvnExitXnc,
                    destinationZoneId=ArenaMockZoneManager.XichNhamCocZoneId,
                    destinationPos=new Vector2(bvnExXncData.destinationX, bvnExXncData.destinationY),
                    requiredQuestId="Q8",
                    requiredLevel=8,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                // Xích Nham Cốc
                new WorldInteractableAnchor
                {
                    id="exit_xnc_to_bvn",
                    zoneId=ArenaMockZoneManager.XichNhamCocZoneId,
                    kind=WorldInteractableKind.EdgeExit,
                    displayName="Về Bạch Vân Nhai",
                    anchor=xncExitBvn,
                    destinationZoneId=ArenaMockZoneManager.BachVanNhaiZoneId,
                    destinationPos=new Vector2(xncExBvnData.destinationX, xncExBvnData.destinationY),
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="anchor_xnc",
                    zoneId=ArenaMockZoneManager.XichNhamCocZoneId,
                    kind=WorldInteractableKind.SafeAnchor,
                    displayName="Điểm An Toàn · Xích Nham Cốc",
                    anchor=xncAnchor,
                    grantsSafeHeal=true,
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="SealPlacement_3",
                    zoneId=ArenaMockZoneManager.XichNhamCocZoneId,
                    kind=WorldInteractableKind.QuestProp,
                    displayName="Trấn Ấn III · Xích Nham",
                    anchor=xncSeal3,
                    requiredQuestId="Q11",
                    requiredLevel=15,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="exit_xnc_to_coan",
                    zoneId=ArenaMockZoneManager.XichNhamCocZoneId,
                    kind=WorldInteractableKind.EdgeExit,
                    displayName="Sang Cổ Ấn Cấm Địa",
                    anchor=xncExitCoan,
                    destinationZoneId=ArenaMockZoneManager.CoAnCamDiaZoneId,
                    destinationPos=new Vector2(xncExCoData.destinationX, xncExCoData.destinationY),
                    requiredQuestId="Q11",
                    requiredLevel=15,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                // Cổ Ấn Cấm Địa
                new WorldInteractableAnchor
                {
                    id="exit_coan_to_xnc",
                    zoneId=ArenaMockZoneManager.CoAnCamDiaZoneId,
                    kind=WorldInteractableKind.EdgeExit,
                    displayName="Về Xích Nham Cốc",
                    anchor=coanExitXnc,
                    destinationZoneId=ArenaMockZoneManager.XichNhamCocZoneId,
                    destinationPos=new Vector2(coExXncData.destinationX, coExXncData.destinationY),
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="anchor_coan",
                    zoneId=ArenaMockZoneManager.CoAnCamDiaZoneId,
                    kind=WorldInteractableKind.SafeAnchor,
                    displayName="Điểm An Toàn · Cổ Ấn Cấm Địa",
                    anchor=coanAnchor,
                    grantsSafeHeal=true,
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                }
            };

            Set(worldInteractableSession,"motor",p=>p.objectReferenceValue=motor);
            Set(worldInteractableSession,"combat",p=>p.objectReferenceValue=session);
            Set(worldInteractableSession,"economy",p=>p.objectReferenceValue=economy);
            Set(worldInteractableSession,"questSession",p=>p.objectReferenceValue=questSession);
            Set(worldInteractableSession,"lootSession",p=>p.objectReferenceValue=lootSession);
            Set(worldInteractableSession,"zoneManager",p=>p.objectReferenceValue=zoneManager);
            Set(worldInteractableSession,"audioPresenter",p=>p.objectReferenceValue=audioPresenter);
            Set(worldInteractableSession,"feedbackFx",p=>p.objectReferenceValue=feedbackFx);
            Set(worldInteractableSession,"anchors",p=>
            {
                p.arraySize=authoredAnchors.Length;
                for(int i=0;i<authoredAnchors.Length;i++)
                {
                    var e=p.GetArrayElementAtIndex(i);
                    var a=authoredAnchors[i];
                    e.FindPropertyRelative("id").stringValue=a.id;
                    e.FindPropertyRelative("zoneId").stringValue=a.zoneId ?? "";
                    e.FindPropertyRelative("kind").enumValueIndex=(int)a.kind;
                    e.FindPropertyRelative("displayName").stringValue=a.displayName;
                    e.FindPropertyRelative("anchor").objectReferenceValue=a.anchor;
                    e.FindPropertyRelative("gateBlocker").objectReferenceValue=a.gateBlocker;
                    e.FindPropertyRelative("destinationZoneId").stringValue=a.destinationZoneId ?? "";
                    e.FindPropertyRelative("destinationPos").vector2Value=a.destinationPos;
                    e.FindPropertyRelative("requiredQuestId").stringValue=a.requiredQuestId ?? "";
                    e.FindPropertyRelative("requiredLevel").intValue=a.requiredLevel;
                    e.FindPropertyRelative("rewardItemId").stringValue=a.rewardItemId ?? "";
                    e.FindPropertyRelative("rewardQty").intValue=a.rewardQty;
                    e.FindPropertyRelative("rewardGold").intValue=a.rewardGold;
                    e.FindPropertyRelative("grantsSafeHeal").boolValue=a.grantsSafeHeal;
                    e.FindPropertyRelative("interactRange").floatValue=a.interactRange;
                    e.FindPropertyRelative("devForceUnlocked").boolValue=a.devForceUnlocked;
                }
            });

            var spSafeAnchorTile = ((Tile)Kit(29, 1))?.sprite;
            var spSupplyRackTile = ((Tile)Kit(61, 1))?.sprite;
            var spSignpostTile = ((Tile)Kit(111, 1))?.sprite;

            Set(interactablePresenter,"interactableSession",p=>p.objectReferenceValue=worldInteractableSession);
            Set(interactablePresenter,"combatSession",p=>p.objectReferenceValue=session);
            Set(interactablePresenter,"questSession",p=>p.objectReferenceValue=questSession);
            Set(interactablePresenter,"sharedMaterial",p=>p.objectReferenceValue=material);
            Set(interactablePresenter,"spriteMaterial",p=>p.objectReferenceValue=material);
            Set(interactablePresenter,"safeAnchorSprite",p=>p.objectReferenceValue=spSafeAnchorTile);
            Set(interactablePresenter,"questPropSprite",p=>p.objectReferenceValue=spSupplyRackTile);
            Set(interactablePresenter,"sealPillarSprite",p=>p.objectReferenceValue=spSealPillar);
            Set(interactablePresenter,"chestClosedSprite",p=>p.objectReferenceValue=spVChestClosed != null ? spVChestClosed : spPropChest);
            Set(interactablePresenter,"chestOpenSprite",p=>p.objectReferenceValue=spVChestOpen);
            Set(interactablePresenter,"specialGateSprite",p=>p.objectReferenceValue=spPropGate);
            Set(interactablePresenter,"edgeSignSprite",p=>p.objectReferenceValue=spSignpostTile);
            Set(questSession,"zoneManager",p=>p.objectReferenceValue=zoneManager);

            void SerializeMobArray(Object targetObj,string propName,List<BambooProbeCombatSession.Mob> mobList)
            {
                Set(targetObj,propName,p=>{p.arraySize=mobList.Count;for(int i=0;i<mobList.Count;i++){var e=p.GetArrayElementAtIndex(i);var m=mobList[i];
                    e.FindPropertyRelative("view").objectReferenceValue=m.view;e.FindPropertyRelative("home").vector2Value=m.home;e.FindPropertyRelative("walkX").vector2Value=m.walkX;
                    e.FindPropertyRelative("patrolX").vector2Value=m.patrolX;
                    e.FindPropertyRelative("spawnGroup").stringValue=m.spawnGroup;e.FindPropertyRelative("level").intValue=m.level;
                    e.FindPropertyRelative("fixedAppearance").boolValue=m.fixedAppearance;e.FindPropertyRelative("linhBien").boolValue=m.linhBien;}});
            }
            void PocketTo(Transform rootParent,List<BambooProbeCombatSession.Mob> targetList,string name,int count,float min,float max,float y,BambooProbeMobDefinition definition,bool fixedAppearance=false,bool linhBien=false)
            {
                var group=new GameObject(name);group.transform.SetParent(rootParent,false);
                for(int i=0;i<count;i++)
                {
                    float center=(min+max)/2,x=Mathf.Clamp(center+(i-(count-1)*.5f)*(definition.dummy?1.25f:1.6f),min,max);
                    var go=new GameObject(definition.id+"_"+i);go.SetActive(false);go.transform.SetParent(group.transform,false);go.transform.position=new Vector3(x,y,0);
                    var renderer=new GameObject("Body").AddComponent<SpriteRenderer>();renderer.transform.SetParent(go.transform,false);renderer.sharedMaterial=material;renderer.sortingOrder=80;
                    var view=go.AddComponent<BambooProbeMobPreview>();Set(view,"definition",p=>p.objectReferenceValue=definition);Set(view,"visual",p=>p.objectReferenceValue=renderer);
                    Set(view,"combatDefinition",p=>p.objectReferenceValue=session.Definition);Set(view,"visualScale",p=>p.floatValue=definition.visualScale);
                    Refs(view,"rangedBodies",(definition.rangedBodies??Array.Empty<Sprite>()).Cast<Object>().ToArray());
                    Refs(view,"targetEffects",(definition.targetEffects??Array.Empty<Sprite>()).Cast<Object>().ToArray());
                    var patrol=new Vector2(Mathf.Max(min,i==0?min:x-.25f),Mathf.Min(max,i==count-1?max:x+.25f));
                    targetList.Add(new BambooProbeCombatSession.Mob{view=view,home=new Vector2(x,y),walkX=new Vector2(min,max),patrolX=patrol,spawnGroup=name,level=definition.level,fixedAppearance=fixedAppearance,linhBien=linhBien});go.SetActive(true);
                }
            }

            // Zone 0 mobs (PR #4 exact 32 slots preserved)
            var spawnRoot=new GameObject("SpawnGroups");var mobs=new List<BambooProbeCombatSession.Mob>();
            void Pocket(string name,int count,float min,float max,float y,BambooProbeMobDefinition definition,bool fixedAppearance=false,bool linhBien=false)
                => PocketTo(spawnRoot.transform,mobs,name,count,min,max,y,definition,fixedAppearance,linhBien);

            Pocket("Regular_1",1,25,29.5f,3,roster[1]);Pocket("Regular_2",2,34,41,2.25f,roster[1]);
            Pocket("Regular_3",3,53,57.5f,6,roster[1]);Pocket("Regular_4",4,60,66.25f,3.75f,roster[1]);
            Pocket("TrainingMain",3,16.5f,20.5f,2.25f,roster[0],true);Pocket("TrainingSide",2,21.5f,23.5f,2.25f,roster[0],true);
            Pocket("LinhBien",1,70,74,3,roster[2],true,true);Pocket("Boss141",1,111.5f,125.5f,3,roster[8],true);
            Pocket("Roof",3,34,42.5f,7.5f,roster[1]);Pocket("Suspended",2,97.5f,104.5f,5.25f,roster[1]);
            Pocket("ShallowWest",2,55.75f,59.25f,.75f,roster[1]);
            Pocket("ShallowEast",2,62,65.75f,.75f,roster[1]);
            Pocket("GroveFloor",2,99,104,3,roster[1]);Pocket("WaterBridge",1,82.5f,90.5f,3.75f,roster[1]);
            Pocket("TerraceLow",1,55.75f,58.75f,2.25f,roster[1]);Pocket("TerraceMid",1,54.25f,57.5f,3.75f,roster[1]);Pocket("TerraceTop",1,59,60.5f,6,roster[1]);
            SerializeMobArray(session,"mobs",mobs);

            (GameObject spawnRoot, List<BambooProbeCombatSession.Mob> mobList, ArenaMockZoneManager.ZoneNpcPlacement[] npcs) SpawnFromMatrix(string spawnRootName, ZoneMapMatrixData data)
            {
                var sr = new GameObject(spawnRootName);
                var list = new List<BambooProbeCombatSession.Mob>();
                if (data.mobPockets != null)
                {
                    foreach (var mp in data.mobPockets)
                    {
                        if (mp == null || mp.mobTemplateId < 0 || mp.mobTemplateId >= roster.Length) continue;
                        PocketTo(sr.transform, list, mp.name, mp.count, mp.minX, mp.maxX, mp.y, roster[mp.mobTemplateId], mp.fixedAppearance, mp.linhBien);
                    }
                }
                var npcList = new List<ArenaMockZoneManager.ZoneNpcPlacement>();
                if (data.npcs != null)
                {
                    foreach (var n in data.npcs)
                    {
                        if (n != null && Enum.TryParse<NpcId>(n.npcId, out var parsedNpc))
                            npcList.Add(new ArenaMockZoneManager.ZoneNpcPlacement { npcId = parsedNpc, position = new Vector2(n.x, n.y) });
                    }
                }
                return (sr, list, npcList.ToArray());
            }

            var vkContent   = SpawnFromMatrix("SpawnGroups_MockVanKhe",        vkBuilt.data);
            var ttvContent  = SpawnFromMatrix("SpawnGroups_MockThanhTrucVien", ttvBuilt.data);
            var lvdContent  = SpawnFromMatrix("SpawnGroups_MockLuanVoDai",     lvdBuilt.data);
            var shnContent  = SpawnFromMatrix("SpawnGroups_MockSuongHoa",      shnBuilt.data);
            var talContent  = SpawnFromMatrix("SpawnGroups_MockTrucAnhLam",    talBuilt.data);
            var bvnContent  = SpawnFromMatrix("SpawnGroups_MockBachVanNhai",   bvnBuilt.data);
            var xncContent  = SpawnFromMatrix("SpawnGroups_MockXichNhamCoc",   xncBuilt.data);
            var coanContent = SpawnFromMatrix("SpawnGroups_MockCoAnCamDia",    coanBuilt.data);

            var sandboxNpcs = Enumerable.Range(0, arena.Npcs.Length)
                .Select(i => new ArenaMockZoneManager.ZoneNpcPlacement { npcId = (NpcId)i, position = new Vector2(2.2f + i * 2f, 2.25f) })
                .ToArray();

            Set(zoneManager,"motor",p=>p.objectReferenceValue=motor);
            Set(zoneManager,"combat",p=>p.objectReferenceValue=session);
            Set(zoneManager,"arena",p=>p.objectReferenceValue=arena);
            Set(zoneManager,"devTools",p=>p.objectReferenceValue=dev);
            Set(zoneManager,"economy",p=>p.objectReferenceValue=economy);
            Set(zoneManager,"lootSession",p=>p.objectReferenceValue=lootSession);
            Set(zoneManager,"interactables",p=>p.objectReferenceValue=worldInteractableSession);
            Set(zoneManager,"questSession",p=>p.objectReferenceValue=questSession);
            Set(zoneManager,"feedbackFx",p=>p.objectReferenceValue=feedbackFx);
            Set(zoneManager,"confiner",p=>p.objectReferenceValue=confiner);
            Set(zoneManager,"vcam",p=>p.objectReferenceValue=vcam);
            Set(zoneManager,"probeCamera",p=>p.objectReferenceValue=probeCam);
            Set(zoneManager,"zones",p=>
            {
                p.arraySize=9;
                void WriteZone(int idx,string zid,string dname,GameObject mroot,GameObject sroot,GameObject colOverlay,Collider2D bcol,List<BambooProbeCombatSession.Mob> zmobs,ArenaMockZoneManager.ZoneNpcPlacement[] npcsList,Vector2 entry,string lLabel,string rLabel)
                {
                    var ze=p.GetArrayElementAtIndex(idx);
                    ze.FindPropertyRelative("zoneId").stringValue=zid;
                    ze.FindPropertyRelative("displayName").stringValue=dname;
                    ze.FindPropertyRelative("mapRoot").objectReferenceValue=mroot;
                    ze.FindPropertyRelative("spawnRoot").objectReferenceValue=sroot;
                    ze.FindPropertyRelative("colliderOverlay").objectReferenceValue=colOverlay;
                    ze.FindPropertyRelative("cameraBounds").objectReferenceValue=bcol;
                    ze.FindPropertyRelative("defaultEntryPos").vector2Value=entry;
                    ze.FindPropertyRelative("leftExitLabel").stringValue=lLabel;
                    ze.FindPropertyRelative("rightExitLabel").stringValue=rLabel;
                    var mp=ze.FindPropertyRelative("mobs");
                    mp.arraySize=zmobs.Count;
                    for(int i=0;i<zmobs.Count;i++)
                    {
                        var me=mp.GetArrayElementAtIndex(i);
                        var m=zmobs[i];
                        me.FindPropertyRelative("view").objectReferenceValue=m.view;
                        me.FindPropertyRelative("home").vector2Value=m.home;
                        me.FindPropertyRelative("walkX").vector2Value=m.walkX;
                        me.FindPropertyRelative("patrolX").vector2Value=m.patrolX;
                        me.FindPropertyRelative("spawnGroup").stringValue=m.spawnGroup;
                        me.FindPropertyRelative("level").intValue=m.level;
                        me.FindPropertyRelative("fixedAppearance").boolValue=m.fixedAppearance;
                        me.FindPropertyRelative("linhBien").boolValue=m.linhBien;
                    }
                    var np=ze.FindPropertyRelative("npcPlacements");
                    np.arraySize=npcsList.Length;
                    for(int i=0;i<npcsList.Length;i++)
                    {
                        var ne=np.GetArrayElementAtIndex(i);
                        ne.FindPropertyRelative("npcId").enumValueIndex=(int)npcsList[i].npcId;
                        ne.FindPropertyRelative("position").vector2Value=npcsList[i].position;
                    }
                }
                WriteZone(0,ArenaMockZoneManager.SandboxZoneId,"Sân Test Chính",map,spawnRoot,overlay,bounds,mobs,sandboxNpcs,new Vector2(9.5f,2.30f),"","");
                WriteZone(1,ArenaMockZoneManager.VanKheZoneId,"Vân Khê Thôn",vkBuilt.root,vkContent.spawnRoot,vkBuilt.overlay,vkBuilt.bounds,vkContent.mobList,vkContent.npcs,new Vector2(vkBuilt.data.defaultSpawnX,vkBuilt.data.defaultSpawnY),"Thanh Trúc Viện","Sương Hoa Nguyên");
                WriteZone(2,ArenaMockZoneManager.ThanhTrucVienZoneId,"Thanh Trúc Viện",ttvBuilt.root,ttvContent.spawnRoot,ttvBuilt.overlay,ttvBuilt.bounds,ttvContent.mobList,ttvContent.npcs,new Vector2(ttvBuilt.data.defaultSpawnX,ttvBuilt.data.defaultSpawnY),"","Về Vân Khê Thôn");
                WriteZone(3,ArenaMockZoneManager.LuanVoDaiZoneId,"Luận Võ Đài",lvdBuilt.root,lvdContent.spawnRoot,lvdBuilt.overlay,lvdBuilt.bounds,lvdContent.mobList,lvdContent.npcs,new Vector2(lvdBuilt.data.defaultSpawnX,lvdBuilt.data.defaultSpawnY),"","");
                WriteZone(4,ArenaMockZoneManager.SuongHoaZoneId,"Sương Hoa Nguyên",shnBuilt.root,shnContent.spawnRoot,shnBuilt.overlay,shnBuilt.bounds,shnContent.mobList,shnContent.npcs,new Vector2(shnBuilt.data.defaultSpawnX,shnBuilt.data.defaultSpawnY),"Về Vân Khê Thôn","Trúc Ảnh Lâm");
                WriteZone(5,ArenaMockZoneManager.TrucAnhLamZoneId,"Trúc Ảnh Lâm",talBuilt.root,talContent.spawnRoot,talBuilt.overlay,talBuilt.bounds,talContent.mobList,talContent.npcs,new Vector2(talBuilt.data.defaultSpawnX,talBuilt.data.defaultSpawnY),"Về Sương Hoa Nguyên","Bạch Vân Nhai");
                WriteZone(6,ArenaMockZoneManager.BachVanNhaiZoneId,"Bạch Vân Nhai",bvnBuilt.root,bvnContent.spawnRoot,bvnBuilt.overlay,bvnBuilt.bounds,bvnContent.mobList,bvnContent.npcs,new Vector2(bvnBuilt.data.defaultSpawnX,bvnBuilt.data.defaultSpawnY),"Về Trúc Ảnh Lâm","Xích Nham Cốc");
                WriteZone(7,ArenaMockZoneManager.XichNhamCocZoneId,"Xích Nham Cốc",xncBuilt.root,xncContent.spawnRoot,xncBuilt.overlay,xncBuilt.bounds,xncContent.mobList,xncContent.npcs,new Vector2(xncBuilt.data.defaultSpawnX,xncBuilt.data.defaultSpawnY),"Về Bạch Vân Nhai","Cổ Ấn Cấm Địa");
                WriteZone(8,ArenaMockZoneManager.CoAnCamDiaZoneId,"Cổ Ấn Cấm Địa",coanBuilt.root,coanContent.spawnRoot,coanBuilt.overlay,coanBuilt.bounds,coanContent.mobList,coanContent.npcs,new Vector2(coanBuilt.data.defaultSpawnX,coanBuilt.data.defaultSpawnY),"Về Xích Nham Cốc","");
            });

            vkBuilt.root.SetActive(false);   vkContent.spawnRoot.SetActive(false);
            ttvBuilt.root.SetActive(false);  ttvContent.spawnRoot.SetActive(false);
            lvdBuilt.root.SetActive(false);  lvdContent.spawnRoot.SetActive(false);
            shnBuilt.root.SetActive(false);  shnContent.spawnRoot.SetActive(false);
            talBuilt.root.SetActive(false);  talContent.spawnRoot.SetActive(false);
            bvnBuilt.root.SetActive(false);  bvnContent.spawnRoot.SetActive(false);
            xncBuilt.root.SetActive(false);  xncContent.spawnRoot.SetActive(false);
            coanBuilt.root.SetActive(false); coanContent.spawnRoot.SetActive(false);

            foreach(var definition in roster){definition.flying=definition.id=="arena-134";EditorUtility.SetDirty(definition);}
            Refs(arena,"roster",roster.Cast<Object>().ToArray());
            for(int i=0;i<arena.Npcs.Length;i++){var t=arena.Npcs[i].view.transform;t.position=new Vector3(2.2f+i*2,2.25f,0);t.localScale=Vector3.one*1.15f;arena.Npcs[i].view.sortingOrder=70;}
            var allPreviews=mobs.Concat(ttvContent.mobList).Concat(lvdContent.mobList).Concat(shnContent.mobList).Concat(talContent.mobList).Concat(bvnContent.mobList).Concat(xncContent.mobList).Concat(coanContent.mobList).Select(m=>(Object)m.view).ToArray();
            Refs(dev,"mobPreviews",allPreviews);Set(dev,"colliderOverlay",p=>p.objectReferenceValue=overlay);Set(dev,"overviewOnly",p=>p.objectReferenceValue=foundation.gameObject);
            Set(dev,"mapLabel",p=>p.stringValue="Sân test · Mái nhà / Sàn treo / Hồ cầu / Bậc đất / Boss141");Set(dev,"overviewBounds",p=>p.boundsValue=new Bounds(new Vector3(63,8.625f,0),new Vector3(126,18.75f,0)));
            Set(dev,"mobTestPosition",p=>p.vector2Value=new Vector2(25.5f,3.05f));
            string[] labels={"7 NPC","1 · đồi thấp","2 · bậc đất","3 · 058 thềm trên","4 · đất rộng","Bù Nhìn · 3+2","Linh Biến · 1 con","Boss141 · 1 con","Mái nhà gỗ","Sàn mỏng · dây treo","Nước nông · quái","Cầu nối hai bờ","058 · thềm dưới","058 · thềm trên","Rãnh nông · dưới cầu"};
            Vector2[] positions=TestPositions;
            Set(dev,"checkpoints",p=>{p.arraySize=labels.Length;for(int i=0;i<labels.Length;i++){var e=p.GetArrayElementAtIndex(i);e.FindPropertyRelative("label").stringValue=labels[i];e.FindPropertyRelative("position").vector2Value=positions[i];}});
            player.transform.position=new Vector3(9.5f,2.255f,0);
            NsoTilePaletteAuthoring.BuildAllNsoTilePalettes(false);
            var uiRootObj = GameObject.Find("ArenaUiRoot");
            if (uiRootObj != null)
            {
                Transform utilDevTf = null;
                foreach (var tf in uiRootObj.GetComponentsInChildren<Transform>(true))
                    if (tf.name == "UtilDev") { utilDevTf = tf; break; }
                if (utilDevTf != null)
                {
                    var keyBg = utilDevTf.Find("KeyBg") as RectTransform;
                    if (keyBg != null) { keyBg.sizeDelta = new Vector2(22f, 12f); EditorUtility.SetDirty(keyBg); }
                    foreach (var tmp in utilDevTf.GetComponentsInChildren<TMPro.TMP_Text>(true))
                        if (tmp.name == "Key") { tmp.text = "F12"; EditorUtility.SetDirty(tmp); }
                }
            }
            HuyenLo.MapArtwork.Editor.GameplayMapAuthoring.ApplyConfiguredBindings(scene);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            // Keep additive Online zone scenes when rebuilding the Offline source.
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }
                .Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath)).ToArray();
            Debug.Log("Rebuilt CombatArena: Sandbox + per-zone configured map sources (approved Map01 modules; seven NSO maps).");
        }

        internal static void EnsureAtlasTextureImported(string assetPath, string fallbackSourcePath = null)
        {
            if (!File.Exists(assetPath) && !string.IsNullOrEmpty(fallbackSourcePath) && File.Exists(fallbackSourcePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
                File.Copy(fallbackSourcePath, assetPath, true);
            }
            AssetDatabase.ImportAsset(assetPath);
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null && (imp.filterMode != FilterMode.Point || imp.maxTextureSize < 16384 || imp.textureCompression != TextureImporterCompression.Uncompressed || imp.wrapMode != TextureWrapMode.Clamp))
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.filterMode = FilterMode.Point;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.maxTextureSize = 16384;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
        }

        private static readonly Dictionary<int, Texture2D> PaddedAtlasCache = new Dictionary<int, Texture2D>();

        internal static Texture2D EnsurePaddedAtlas(int sheet)
        {
            const int padCols = 16;
            const int tilePx = 72;
            const int padPx = 2;
            const int cellPx = tilePx + padPx * 2; // 76px

            string envFolder = sheet switch
            {
                1 => "Assets/GameArt/Environment/Bamboo",
                2 => "Assets/GameArt/Environment/Majo",
                3 => "Assets/GameArt/Environment/Volcano",
                4 => "Assets/GameArt/Environment/Ruins",
                _ => throw new ArgumentOutOfRangeException(nameof(sheet), $"Unsupported NSO atlas sheet {sheet}")
            };

            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "../../.."));
            string rawSrcPath = Path.Combine(repoRoot, $"art-source/references/nso/maps/assets/tiles/{sheet}.png");
            string fallbackAssetPng = $"{envFolder}/tiles.png";
            string srcPath = File.Exists(rawSrcPath) ? rawSrcPath : fallbackAssetPng;
            if (!File.Exists(srcPath))
                throw new FileNotFoundException($"Missing source NSO atlas PNG for sheet {sheet}: {srcPath}");

            string paddedPath = $"{envFolder}/tiles_padded.png";
            if (PaddedAtlasCache.TryGetValue(sheet, out var cached) && cached != null && File.Exists(paddedPath))
                return cached;

            bool needsWrite = !File.Exists(paddedPath) || File.GetLastWriteTimeUtc(srcPath) > File.GetLastWriteTimeUtc(paddedPath);
            if (!needsWrite)
            {
                var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(paddedPath);
                if (existing == null) needsWrite = true;
            }

            if (needsWrite)
            {
                Directory.CreateDirectory(envFolder);
                var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                Texture2D dstTex = null;
                try
                {
                    if (!srcTex.LoadImage(File.ReadAllBytes(srcPath), markNonReadable: false))
                        throw new InvalidOperationException($"Failed to decode PNG for atlas {sheet}: {srcPath}");

                    int tileCount = srcTex.height / tilePx;
                    int padRows = (tileCount + padCols - 1) / padCols;
                    int outW = padCols * cellPx;
                    int outH = padRows * cellPx;

                    var srcPixels = srcTex.GetPixels32();
                    var dstPixels = new Color32[outW * outH];
                    for (int n = 1; n <= tileCount; n++)
                    {
                        int srcY = srcTex.height - n * tilePx;
                        int idx0 = n - 1;
                        int col = idx0 % padCols;
                        int row = idx0 / padCols;
                        int dstLeft = col * cellPx;
                        int dstBottom = outH - (row + 1) * cellPx;

                        for (int dy = 0; dy < cellPx; dy++)
                        {
                            int sy = Mathf.Clamp(dy - padPx, 0, tilePx - 1);
                            int srcRowOffset = (srcY + sy) * srcTex.width;
                            int dstRowOffset = (dstBottom + dy) * outW;
                            for (int dx = 0; dx < cellPx; dx++)
                            {
                                int sx = Mathf.Clamp(dx - padPx, 0, tilePx - 1);
                                dstPixels[dstRowOffset + dstLeft + dx] = srcPixels[srcRowOffset + sx];
                            }
                        }
                    }

                    dstTex = new Texture2D(outW, outH, TextureFormat.RGBA32, false);
                    dstTex.SetPixels32(dstPixels);
                    dstTex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
                    File.WriteAllBytes(paddedPath, dstTex.EncodeToPNG());
                }
                finally
                {
                    Object.DestroyImmediate(srcTex);
                    if (dstTex != null) Object.DestroyImmediate(dstTex);
                }
            }

            AssetDatabase.ImportAsset(paddedPath);
            var imp = AssetImporter.GetAtPath(paddedPath) as TextureImporter;
            if (imp != null && (imp.textureType != TextureImporterType.Sprite || imp.filterMode != FilterMode.Point ||
                imp.mipmapEnabled || imp.wrapMode != TextureWrapMode.Clamp || imp.maxTextureSize < 2048 ||
                imp.textureCompression != TextureImporterCompression.Uncompressed))
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.filterMode = FilterMode.Point;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.maxTextureSize = 2048;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }

            var paddedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(paddedPath);
            PaddedAtlasCache[sheet] = paddedTex;
            return paddedTex;
        }

        internal static TileBase GetOrCreateNsoTile(int number, int sheet = 1)
        {
            if (sheet == 3 && NsoTileFlags.IsSnowTileInAtlas3(number))
                throw new InvalidOperationException($"Refusing Atlas 3 snow tile #{number}; only Volcano/Lava non-snow subset is allowed.");
            if (number <= 0)
                throw new ArgumentOutOfRangeException(nameof(number), "NSO tile numbers are 1-based.");

            const int padCols = 16;
            const int tilePx = 72;
            const int padPx = 2;
            const int cellPx = 76;

            Texture2D texture = EnsurePaddedAtlas(sheet);
            if (texture == null)
                throw new FileNotFoundException($"Padded NSO tile atlas missing for sheet {sheet}");

            int idx0 = number - 1;
            int col = idx0 % padCols;
            int row = idx0 / padCols;
            float left = col * cellPx + padPx;
            float bottom = texture.height - (row + 1) * cellPx + padPx;

            bool vine = sheet == 2 && number == 53;
            bool rim = sheet == 2 && number == 127;
            var rect = new Rect(left, bottom, tilePx, tilePx);
            if (vine) rect = new Rect(left + 24, bottom + 1, 20, 70);
            if (rim) rect = new Rect(left, bottom + 36, tilePx, 36);

            Matrix4x4 expectedTransform = vine
                ? Matrix4x4.Scale(new Vector3(1f, 72f / 70f, 1f))
                : rim
                    ? Matrix4x4.identity
                    : Matrix4x4.TRS(new Vector3(0f, -0.0012f, 0f), Quaternion.identity, new Vector3(1.0035f, 1.0035f, 1f));

            string prefix = sheet == 1 ? "Terrain_" : sheet == 3 ? "Terrain3_" : sheet == 4 ? "Terrain4_" : "Terrain2_";
            string path = Art + prefix + number + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile != null && tile.sprite != null && tile.sprite.texture == texture &&
                tile.sprite.rect == rect && tile.transform == expectedTransform)
                return tile;

            var old = tile != null ? tile.sprite : null;
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.name = "NSO_Atlas" + sheet + "_" + number;
                tile.colliderType = UnityEngine.Tilemaps.Tile.ColliderType.None;
                AssetDatabase.CreateAsset(tile, path);
            }
            var sprite = Sprite.Create(texture, rect, new Vector2(.5f, 0), 96, 0, SpriteMeshType.FullRect);
            sprite.name = tile.name;
            AssetDatabase.AddObjectToAsset(sprite, tile);
            tile.sprite = sprite;
            tile.transform = expectedTransform;
            if (old != null) Object.DestroyImmediate(old, true);
            EditorUtility.SetDirty(tile);
            return tile;
        }
    }
}
