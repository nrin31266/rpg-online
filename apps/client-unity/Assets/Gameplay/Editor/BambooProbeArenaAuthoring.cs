using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;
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
        const string Folder="Assets/Gameplay/Data/", Art="Assets/GameArt/Probes/CombatArena/", WorldObjectsArt=Art+"WorldObjects/";
        static readonly Vector2[] TestPositions={
            new Vector2(9.5f,2.3f),new Vector2(26.05f,3.05f),new Vector2(35.675f,2.3f),new Vector2(53.3f,6.05f),
            new Vector2(60.675f,3.8f),new Vector2(18.5f,2.3f),new Vector2(70.3f,3.05f),new Vector2(115.5f,3.05f),
            new Vector2(35.3f,7.55f),new Vector2(99.5f,5.3f),new Vector2(56.4f,.8f),new Vector2(82.5f,3.8f),
            new Vector2(56.25f,2.3f),new Vector2(59.3f,6.05f),new Vector2(91.5f,2.3f),
            new Vector2(-10.0f,2.30f),new Vector2(-24.0f,2.30f),new Vector2(-39.0f,2.30f),new Vector2(124.0f,3.05f)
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
        [Serializable] private sealed class ManifestObjectEntry { public int width, height; public float pivotX, pivotY; }
        [Serializable] private sealed class ManifestEffectEntry { public int frameCount, cellWidth, cellHeight; public float pivotX, pivotY; public bool centered; }

        static string ExtractJsonObject(string json, string key)
        {
            var m = Regex.Match(json, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\\{");
            if (!m.Success) throw new InvalidDataException($"Manifest section/key '{key}' not found.");
            int start = m.Index + m.Length - 1;
            int depth = 0;
            bool inString = false;
            bool escaped = false;
            for (int i = start; i < json.Length; i++)
            {
                char c = json[i];
                if (escaped) { escaped = false; continue; }
                if (c == '\\') { escaped = true; continue; }
                if (c == '"') { inString = !inString; continue; }
                if (inString) continue;
                if (c == '{') depth++;
                else if (c == '}' && --depth == 0)
                    return json.Substring(start, i - start + 1);
            }
            throw new InvalidDataException($"Unclosed JSON object for '{key}'.");
        }

        static Sprite ImportSingleSprite(string assetPath, float pivotX, float pivotY)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            if (importer == null) throw new InvalidOperationException($"Missing texture at {assetPath}");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 96;
            importer.spritePivot = new Vector2(pivotX, pivotY);
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var so = new SerializedObject(importer);
            so.FindProperty("m_Alignment").intValue = (int)SpriteAlignment.Custom;
            so.ApplyModifiedPropertiesWithoutUndo();
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        static Sprite[] ImportHorizontalStrip(string assetPath, int frameCount, int cellW, int cellH, float pivotX, float pivotY)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            if (importer == null) throw new InvalidOperationException($"Missing texture at {assetPath}");
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 96;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var impSo = new SerializedObject(importer);
            var spritesProp = impSo.FindProperty("m_SpriteSheet.m_Sprites");
            spritesProp.arraySize = frameCount;
            string baseName = Path.GetFileNameWithoutExtension(assetPath);
            var pivot = new Vector2(pivotX, pivotY);
            for (int i = 0; i < frameCount; i++)
            {
                var elem = spritesProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("m_Name").stringValue = $"{baseName}_{i}";
                elem.FindPropertyRelative("m_Rect").rectValue = new Rect(i * cellW, 0, cellW, cellH);
                elem.FindPropertyRelative("m_Alignment").intValue = (int)SpriteAlignment.Custom;
                elem.FindPropertyRelative("m_Pivot").vector2Value = pivot;
                var sid = elem.FindPropertyRelative("m_SpriteID");
                if (string.IsNullOrEmpty(sid.stringValue))
                    sid.stringValue = GUID.Generate().ToString();
            }
            impSo.ApplyModifiedPropertiesWithoutUndo();
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .OrderBy(s => s.rect.x)
                .ToArray();
        }

        static Sprite[] LoadStripSprites(string assetPath) =>
            AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();

        [MenuItem("Huyen Lo/Probes/Import NSO World Objects & Boss141 FX")]
        public static void ImportWorldObjectsAndBossFx()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before importing world objects and Boss141 FX.");
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "../../.."));
            string manifestPath = Path.Combine(root, "tools/nso_arena_export_manifest.json");
            if (!File.Exists(manifestPath)) throw new FileNotFoundException("Missing NSO arena export manifest.", manifestPath);
            string json = File.ReadAllText(manifestPath);

            string objectsBlock = ExtractJsonObject(json, "objects");
            foreach (string key in new[] { "obj_supply_shrine", "obj_safe_pillar", "obj_gate", "obj_chest", "obj_gold_coin", "obj_loot_pouch" })
            {
                var entry = JsonUtility.FromJson<ManifestObjectEntry>(ExtractJsonObject(objectsBlock, key));
                ImportSingleSprite($"{WorldObjectsArt}{key}.png", entry.pivotX, entry.pivotY);
            }

            string effectsBlock = ExtractJsonObject(json, "effects");
            foreach (string key in new[] { "fx_ring_portal", "fx_ring_fire", "fx_ring_meteor", "fx_ring_safe", "fx_boss_eruption", "fx_boss_claw", "fx_boss_meteor" })
            {
                var entry = JsonUtility.FromJson<ManifestEffectEntry>(ExtractJsonObject(effectsBlock, key));
                ImportHorizontalStrip($"{WorldObjectsArt}{key}.png", entry.frameCount, entry.cellWidth, entry.cellHeight, entry.pivotX, entry.pivotY);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Imported NSO World Objects (6) and Boss141 / Aura FX Strips (7).");
        }
        [MenuItem("Huyen Lo/Probes/Rebuild Combat Arena Layout")]
        public static void Build()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlaying || scene.isDirty || scene.path!=ScenePath)
                throw new InvalidOperationException("Open the clean Combat Arena in Edit mode; this replaces only its authored layout.");
            var player=Object.FindAnyObjectByType<BambooProbeMotor>().gameObject;
            var session=player.GetComponent<BambooProbeCombatSession>();var dev=player.GetComponent<BambooProbeDebugTools>();var arena=player.GetComponent<BambooProbeArena>();
            if(AssetDatabase.LoadAssetAtPath<Sprite>(WorldObjectsArt+"obj_chest.png")==null
                || LoadStripSprites(WorldObjectsArt+"fx_ring_portal.png").Length<8)
                ImportWorldObjectsAndBossFx();
            var roster=new[]{0,53,131,134,178,222,203,218,141}.Select(id=>AssetDatabase.LoadAssetAtPath<BambooProbeMobDefinition>(Art+"Mob_"+id+".asset")).ToArray();
            if(roster.Any(d=>d==null))throw new InvalidOperationException("Import the selected arena artwork before rebuilding layout.");
            foreach(string name in new[]{"MapRoot_CombatArena","SpawnGroups"}){var go=GameObject.Find(name);if(go!=null)Object.DestroyImmediate(go);}
            var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"PixelUnlit.mat");
            // Reuse the already imported density-3 atlas; selected tiles are subassets, no duplicate PNG.
            var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/GameArt/Environment/Bamboo/tiles.png");
            TileBase Kit(int number,int sheet=1)
            {
                string path=Art+(sheet==1?"Terrain_":"Terrain2_")+number+".asset";var tile=AssetDatabase.LoadAssetAtPath<Tile>(path);
                bool vine=sheet==2 && number==53;
                bool rim=sheet==2 && number==127;
                if(tile!=null && (!vine || tile.sprite.rect.width==20) && (!rim || tile.sprite.rect.height==36))return tile;
                var old=tile!=null?tile.sprite:null;
                if(tile==null){tile=ScriptableObject.CreateInstance<Tile>();tile.name="NSO_Atlas"+sheet+"_"+number;tile.colliderType=UnityEngine.Tilemaps.Tile.ColliderType.None;AssetDatabase.CreateAsset(tile,path);}
                var texture=sheet==1?atlas:AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/GameArt/Environment/Majo/tiles.png");
                // Tight vine bounds and an inset stop neighboring atlas rows bleeding into transparent ropes.
                float bottom=texture.height-number*72;
                var rect=new Rect(0,bottom,72,72);
                if(vine)rect=new Rect(24,bottom+1,20,70);
                if(rim)rect=new Rect(0,bottom+36,72,36);
                var sprite=Sprite.Create(texture,rect,new Vector2(.5f,0),96,0,SpriteMeshType.FullRect);sprite.name=tile.name;
                AssetDatabase.AddObjectToAsset(sprite,tile);tile.sprite=sprite;if(vine)tile.transform=Matrix4x4.Scale(new Vector3(1,72f/70,1));if(old!=null)Object.DestroyImmediate(old,true);EditorUtility.SetDirty(tile);return tile;
            }
            var map=new GameObject("MapRoot_CombatArena");map.AddComponent<Grid>().cellSize=new Vector3(.75f,.75f,1);
            TileBase Tile(string name)=>AssetDatabase.LoadAssetAtPath<TileBase>("Assets/GameArt/Environment/Bamboo/Tiles/Bamboo_"+name+".asset");
            Tilemap Layer(string name,int order)
            {
                var go=new GameObject(name);go.transform.SetParent(map.transform,false);var tm=go.AddComponent<Tilemap>();tm.tileAnchor=new Vector3(.5f,0,0);
                var r=go.AddComponent<TilemapRenderer>();r.sortingOrder=order;r.sharedMaterial=material;return tm;
            }
            var back=Layer("BackgroundBamboo",-100);var terrain=Layer("GroundWithCliffEdges",0);var landmarks=Layer("Landmarks",10);
            var bridge=Layer("BridgeDeck",0);var front=Layer("BridgeRopeForeground",300);
            var architecture=Layer("VillageWoodHouse",-20);
            var waterBacking=Layer("SubmergedGround",-5);
            var water=Layer("ShallowWater",190);
            var foundation=Layer("StoneFoundation",0);foundation.tileAnchor=new Vector3(.5f,.5f,0);
            foundation.gameObject.SetActive(false);
            var overlay=new GameObject("ColliderOverlay");overlay.transform.SetParent(map.transform,false);overlay.SetActive(false);
            void Surface(string name,float x,float y,float width,float height,bool oneWay=false)
            {
                var go=new GameObject(name);go.transform.SetParent(map.transform,false);go.transform.position=new Vector3(x,y,0);
                var collider=go.AddComponent<BoxCollider2D>();collider.size=new Vector2(width,height);go.AddComponent<BambooProbeSurface>();
                if(oneWay){collider.usedByEffector=true;var eff=go.AddComponent<PlatformEffector2D>();eff.useOneWay=true;eff.surfaceArc=179;}
                var line=new GameObject(name).AddComponent<LineRenderer>();line.transform.SetParent(overlay.transform,false);line.sharedMaterial=material;
                line.sortingOrder=5000;line.startColor=line.endColor=oneWay?Color.cyan:Color.yellow;line.startWidth=line.endWidth=.04f;line.positionCount=2;
                line.SetPosition(0,new Vector3(x-width/2,y+height/2,0));line.SetPosition(1,new Vector3(x+width/2,y+height/2,0));
            }
            void ShallowWater(string name,int first,int end,int row)
            {
                float bottom=row*.75f,height=7f/16;
                var go=new GameObject(name);go.transform.SetParent(map.transform,false);
                go.transform.position=new Vector3((first+end)*.375f,bottom+height/2,0);
                var trigger=go.AddComponent<BoxCollider2D>();trigger.size=new Vector2((end-first)*.75f,height);trigger.isTrigger=true;
                var surface=go.AddComponent<BambooProbeSurface>();
                Set(surface,"water",p=>p.boolValue=true);
                Set(surface,"runSpeedMultiplier",p=>p.floatValue=.5f);
            }
            const int minTileX=-64,riverStart=104,riverEnd=126,riverBed=3,skyRow=24,maxTileX=184;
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
                if(x%11==0 && (x<40 || x>=154))
                {
                    for(int y=h;y<h+7;y++)back.SetTile(new Vector3Int(x,y,0),Tile("Bamboo_Stem_A"));
                    back.SetTile(new Vector3Int(x,h+6,0),Tile("Bamboo_Leaves"));
                }
                if(h>0 && x>=0 && x<168 && x%27==0)landmarks.SetTile(new Vector3Int(x,h,0),Tile("Rock_Small"));
            }
            // Reuse map58's full cell layout and independent T_TOP rows, including overlapping X lanes.
            string sourceRoot=Path.GetFullPath(Path.Combine(Application.dataPath,"../../.."));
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
            // Close only the crowns clipped by row zero of the source image.
            foreach(int col in new[]{25,38})
                back.SetTile(new Vector3Int(sourceX+col,source.height-1,0),Kit(49));
            foreach(var (left,right) in new[]{(29,33),(42,44),(45,48),(53,55),(56,58)})
                for(int col=left;col<=right;col++)
                    back.SetTile(new Vector3Int(sourceX+col,source.height,0),Kit(col==left?51:col==right?52:49));
            // Keep the source column entering from the top of the playable view.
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
            // Stitch the removed right boundary to the existing river bank without a void cell.
            for(int col=102;col<104;col++)for(int y=0;y<5;y++)terrain.SetTile(new Vector3Int(col,y,0),Tile(y==4?"Grass_Top":"Earth_Fill"));
            Surface("Nso058_RiverBankJoin",77.25f,1.875f,1.5f,3.75f);
            // Source row12 is one shallow channel on top of the continuous earth in row13.
            ShallowWater("Map058_Shallow",sourceX+27,sourceX+56,1);
            // Suối Akagi's vines enter from above the view. Stagger the decks for edge descent.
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

            // Both earth banks meet the Làng Chài deck at the same level.
            for(int x=riverStart;x<riverEnd;x++)
            {
                bridge.SetTile(new Vector3Int(x,4,0),Tile("Bridge_Deck"));
                front.SetTile(new Vector3Int(x,5,0),Tile("Bridge_Railing"));
                water.SetTile(new Vector3Int(x,riverBed,0),Tile("Water_Surface"));
            }
            ShallowWater("RiverShallow",riverStart,riverEnd,riverBed);
            foreach(int x in new[]{104,110,117,125})for(int y=riverBed;y<5;y++)
                architecture.SetTile(new Vector3Int(x,y,0),Kit(55,2));
            // Keep the floor at Y3.75 while clearing the player's head and contact skin below.
            Surface("BridgeOverWater",(riverStart+riverEnd)*.375f,3.71875f,(riverEnd-riverStart)*.75f,.0625f,true);
            var boundsGo=new GameObject("CameraBounds");boundsGo.transform.SetParent(map.transform,false);var bounds=boundsGo.AddComponent<PolygonCollider2D>();bounds.isTrigger=true;
            bounds.points=new[]{new Vector2(-48f,0f),new Vector2(138f,0f),new Vector2(138f,18f),new Vector2(-48f,18f)};
            Object.FindAnyObjectByType<CinemachineConfiner2D>().BoundingShape2D=bounds;

            // West Interactive Objects, Loot Pad & Gate/Portal Lane (X = -48.00..-1.00u, Y = 2.25u)
            var interactablesRoot=new GameObject("WorldInteractables");
            interactablesRoot.transform.SetParent(map.transform,false);
            Transform MakeAnchor(string goName,float x,float y)
            {
                var go=new GameObject(goName);
                go.transform.SetParent(interactablesRoot.transform,false);
                go.transform.position=new Vector3(x,y,0f);
                return go.transform;
            }
            var anchorCamp=MakeAnchor("SafeAnchor_WestCamp",-19.0f,2.25f);
            var propSupplyRack=MakeAnchor("QuestProp_HV_Q2_SupplyRack",-24.0f,2.25f);
            var chestRelic=MakeAnchor("Chest_WestRelic",-29.0f,2.25f);
            var gateTrial=MakeAnchor("SpecialGate_WestTrial",-35.0f,2.25f);
            var gateBlockerGo=new GameObject("GateBlocker");
            gateBlockerGo.transform.SetParent(gateTrial,false);
            gateBlockerGo.transform.localPosition=new Vector3(0f,7.5f,0f);
            var gateBlocker=gateBlockerGo.AddComponent<BoxCollider2D>();
            gateBlocker.size=new Vector2(0.75f,15f);
            gateBlocker.isTrigger=false;
            var exitPortal=MakeAnchor("EdgeExit_WestPortal",-43.0f,2.25f);

            var motor=player.GetComponent<BambooProbeMotor>();
            var economy=EnsureComponent<ArenaEconomySession>(player);
            var audioPresenter=EnsureComponent<ArenaAudioPresenter>(player);
            var lootSession=EnsureComponent<GroundLootSession>(player);
            var lootPresenter=EnsureComponent<GroundLootPresenter>(player);
            var questSession=EnsureComponent<QuestSession>(player);
            var worldInteractableSession=EnsureComponent<WorldInteractableSession>(player);
            var interactablePresenter=EnsureComponent<InteractablePresenter>(player);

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
            Set(lootPresenter,"goldCoinSprite",p=>p.objectReferenceValue=AssetDatabase.LoadAssetAtPath<Sprite>(WorldObjectsArt+"obj_gold_coin.png"));
            Set(lootPresenter,"lootPouchSprite",p=>p.objectReferenceValue=AssetDatabase.LoadAssetAtPath<Sprite>(WorldObjectsArt+"obj_loot_pouch.png"));

            var authoredAnchors=new[]
            {
                new WorldInteractableAnchor
                {
                    id="anchor_west_camp",
                    kind=WorldInteractableKind.SafeAnchor,
                    displayName="Điểm An Toàn · Trại Tây",
                    anchor=anchorCamp,
                    grantsSafeHeal=true,
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="HV_Q2_SupplyRack",
                    kind=WorldInteractableKind.QuestProp,
                    displayName="Giá Vật Dụng Tân Thủ",
                    anchor=propSupplyRack,
                    requiredQuestId="Q2",
                    requiredLevel=1,
                    rewardItemId="q_vai_boc_chuoi",
                    rewardQty=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="chest_west_relic",
                    kind=WorldInteractableKind.Chest,
                    displayName="Rương Cổ Vật Tây",
                    anchor=chestRelic,
                    requiredLevel=1,
                    rewardItemId=EnhancementRules.EnhanceStoneTemplateId,
                    rewardQty=2,
                    rewardGold=500,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="gate_west_trial",
                    kind=WorldInteractableKind.SpecialGate,
                    displayName="Cổng Thử Thách (Q12)",
                    anchor=gateTrial,
                    gateBlocker=gateBlocker,
                    requiredQuestId="Q12",
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                },
                new WorldInteractableAnchor
                {
                    id="exit_west_portal",
                    kind=WorldInteractableKind.EdgeExit,
                    displayName="Cổng Dịch Chuyển Về Làng",
                    anchor=exitPortal,
                    destinationPos=new Vector2(9.5f,2.3f),
                    requiredLevel=1,
                    interactRange=WorldInteractableRegistry.DefaultInteractRange
                }
            };
            Set(worldInteractableSession,"motor",p=>p.objectReferenceValue=motor);
            Set(worldInteractableSession,"combat",p=>p.objectReferenceValue=session);
            Set(worldInteractableSession,"economy",p=>p.objectReferenceValue=economy);
            Set(worldInteractableSession,"questSession",p=>p.objectReferenceValue=questSession);
            Set(worldInteractableSession,"audioPresenter",p=>p.objectReferenceValue=audioPresenter);
            Set(worldInteractableSession,"anchors",p=>
            {
                p.arraySize=authoredAnchors.Length;
                for(int i=0;i<authoredAnchors.Length;i++)
                {
                    var e=p.GetArrayElementAtIndex(i);
                    var a=authoredAnchors[i];
                    e.FindPropertyRelative("id").stringValue=a.id;
                    e.FindPropertyRelative("kind").enumValueIndex=(int)a.kind;
                    e.FindPropertyRelative("displayName").stringValue=a.displayName;
                    e.FindPropertyRelative("anchor").objectReferenceValue=a.anchor;
                    e.FindPropertyRelative("gateBlocker").objectReferenceValue=a.gateBlocker;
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

            Set(interactablePresenter,"interactableSession",p=>p.objectReferenceValue=worldInteractableSession);
            Set(interactablePresenter,"combatSession",p=>p.objectReferenceValue=session);
            Set(interactablePresenter,"sharedMaterial",p=>p.objectReferenceValue=material);
            Set(interactablePresenter,"spriteMaterial",p=>p.objectReferenceValue=material);
            Set(interactablePresenter,"chestSprite",p=>p.objectReferenceValue=AssetDatabase.LoadAssetAtPath<Sprite>(WorldObjectsArt+"obj_chest.png"));
            Set(interactablePresenter,"gateSprite",p=>p.objectReferenceValue=AssetDatabase.LoadAssetAtPath<Sprite>(WorldObjectsArt+"obj_gate.png"));
            Set(interactablePresenter,"safeAnchorSprite",p=>p.objectReferenceValue=AssetDatabase.LoadAssetAtPath<Sprite>(WorldObjectsArt+"obj_safe_pillar.png"));
            Set(interactablePresenter,"supplyRackSprite",p=>p.objectReferenceValue=AssetDatabase.LoadAssetAtPath<Sprite>(WorldObjectsArt+"obj_supply_shrine.png"));
            Refs(interactablePresenter,"portalRingFrames",LoadStripSprites(WorldObjectsArt+"fx_ring_portal.png").Cast<Object>().ToArray());
            Refs(interactablePresenter,"safeRingFrames",LoadStripSprites(WorldObjectsArt+"fx_ring_safe.png").Cast<Object>().ToArray());
            Refs(interactablePresenter,"fireRingFrames",LoadStripSprites(WorldObjectsArt+"fx_ring_fire.png").Cast<Object>().ToArray());
            Refs(interactablePresenter,"meteorRingFrames",LoadStripSprites(WorldObjectsArt+"fx_ring_meteor.png").Cast<Object>().ToArray());
            Refs(interactablePresenter,"eruptionFrames",LoadStripSprites(WorldObjectsArt+"fx_boss_eruption.png").Cast<Object>().ToArray());
            Refs(interactablePresenter,"clawFrames",LoadStripSprites(WorldObjectsArt+"fx_boss_claw.png").Cast<Object>().ToArray());
            Refs(interactablePresenter,"meteorImpactFrames",LoadStripSprites(WorldObjectsArt+"fx_boss_meteor.png").Cast<Object>().ToArray());
            var spawnRoot=new GameObject("SpawnGroups");var mobs=new List<BambooProbeCombatSession.Mob>();
            void Pocket(string name,int count,float min,float max,float y,BambooProbeMobDefinition definition,bool fixedAppearance=false,bool linhBien=false)
            {
                var group=new GameObject(name);group.transform.SetParent(spawnRoot.transform,false);
                for(int i=0;i<count;i++)
                {
                    float center=(min+max)/2,x=center+(i-(count-1)*.5f)*(definition.dummy?1.25f:1.6f);
                    var go=new GameObject(definition.id+"_"+i);go.SetActive(false);go.transform.SetParent(group.transform,false);go.transform.position=new Vector3(x,y,0);
                    var renderer=new GameObject("Body").AddComponent<SpriteRenderer>();renderer.transform.SetParent(go.transform,false);renderer.sharedMaterial=material;renderer.sortingOrder=80;
                    var view=go.AddComponent<BambooProbeMobPreview>();Set(view,"definition",p=>p.objectReferenceValue=definition);Set(view,"visual",p=>p.objectReferenceValue=renderer);
                    Set(view,"combatDefinition",p=>p.objectReferenceValue=session.Definition);Set(view,"visualScale",p=>p.floatValue=definition.visualScale);
                    var patrol=new Vector2(i==0?min:x-.25f,i==count-1?max:x+.25f);
                    mobs.Add(new BambooProbeCombatSession.Mob{view=view,home=new Vector2(x,y),walkX=new Vector2(min,max),patrolX=patrol,spawnGroup=name,level=definition.level,fixedAppearance=fixedAppearance,linhBien=linhBien});go.SetActive(true);
                }
            }
            Pocket("Regular_1",1,25,29.5f,3,roster[1]);Pocket("Regular_2",2,34,41,2.25f,roster[1]);
            Pocket("Regular_3",3,53,57.5f,6,roster[1]);Pocket("Regular_4",4,60,66.25f,3.75f,roster[1]);
            Pocket("TrainingMain",3,16.5f,20.5f,2.25f,roster[0],true);Pocket("TrainingSide",2,21.5f,23.5f,2.25f,roster[0],true);
            Pocket("LinhBien",1,70,74,3,roster[2],true,true);Pocket("Boss141",1,111.5f,125.5f,3,roster[8],true);
            Pocket("Roof",3,34,42.5f,7.5f,roster[1]);Pocket("Suspended",2,97.5f,104.5f,5.25f,roster[1]);
            Pocket("ShallowWest",2,55.75f,59.25f,.75f,roster[1]);
            Pocket("ShallowEast",2,62,65.75f,.75f,roster[1]);
            Pocket("GroveFloor",2,99,104,3,roster[1]);Pocket("WaterBridge",1,82.5f,90.5f,3.75f,roster[1]);
            Pocket("TerraceLow",1,55.75f,58.75f,2.25f,roster[1]);Pocket("TerraceMid",1,54.25f,57.5f,3.75f,roster[1]);Pocket("TerraceTop",1,59,60.5f,6,roster[1]);
            Set(session,"mobs",p=>{p.arraySize=mobs.Count;for(int i=0;i<mobs.Count;i++){var e=p.GetArrayElementAtIndex(i);var m=mobs[i];
                e.FindPropertyRelative("view").objectReferenceValue=m.view;e.FindPropertyRelative("home").vector2Value=m.home;e.FindPropertyRelative("walkX").vector2Value=m.walkX;
                e.FindPropertyRelative("patrolX").vector2Value=m.patrolX;
                e.FindPropertyRelative("spawnGroup").stringValue=m.spawnGroup;e.FindPropertyRelative("level").intValue=m.level;
                e.FindPropertyRelative("fixedAppearance").boolValue=m.fixedAppearance;e.FindPropertyRelative("linhBien").boolValue=m.linhBien;}});
            foreach(var definition in roster){definition.flying=definition.id=="arena-134";EditorUtility.SetDirty(definition);}
            Refs(arena,"roster",roster.Cast<Object>().ToArray());
            for(int i=0;i<arena.Npcs.Length;i++){var t=arena.Npcs[i].view.transform;t.position=new Vector3(3.5f+i*2,2.25f,0);t.localScale=Vector3.one*1.15f;arena.Npcs[i].view.sortingOrder=70;}
            Refs(dev,"mobPreviews",mobs.Select(m=>(Object)m.view).ToArray());Set(dev,"colliderOverlay",p=>p.objectReferenceValue=overlay);Set(dev,"overviewOnly",p=>p.objectReferenceValue=foundation.gameObject);
            Set(dev,"mapLabel",p=>p.stringValue="Sân test · Bãi Tây (Loot/NV/Cổng) / Mái nhà / Sàn treo / Hồ cầu / Boss");Set(dev,"overviewBounds",p=>p.boundsValue=new Bounds(new Vector3(45,8.625f,0),new Vector3(186,18.75f,0)));
            Set(dev,"mobTestPosition",p=>p.vector2Value=new Vector2(25.5f,3.05f));
            string[] labels={"7 NPC","1 · đồi thấp","2 · bậc đất","3 · 058 thềm trên","4 · đất rộng","Bù Nhìn · 3+2","Linh Biến · 1 con","Boss141 · 1 con","Mái nhà gỗ","Sàn mỏng · dây treo","Nước nông · quái","Cầu nối hai bờ","058 · thềm dưới","058 · thềm trên","Rãnh nông · dưới cầu","Loot · bãi Tây","Tương tác · Rương/NV","Cổng · Portal Tây","Boss · sân rộng"};
            Vector2[] positions=TestPositions;
            Set(dev,"checkpoints",p=>{p.arraySize=labels.Length;for(int i=0;i<labels.Length;i++){var e=p.GetArrayElementAtIndex(i);e.FindPropertyRelative("label").stringValue=labels[i];e.FindPropertyRelative("position").vector2Value=positions[i];}});
            player.transform.position=new Vector3(9.5f,2.255f,0);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            Debug.Log("Rebuilt CombatArena: 32 mob slots, 186u (-48..138u: West Loot & Interactables + 0..126u preserved + East Boss margin), 19 checkpoints, 1 Linh Bien and 1 fixed Boss141.");
        }
    }
}
