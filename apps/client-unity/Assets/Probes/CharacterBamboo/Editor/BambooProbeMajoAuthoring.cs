using System;
using System.IO;
using System.Linq;
using HuyenLo.Probes;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

public static class BambooProbeMajoAuthoring
{
    const string Folder = "Assets/Probes/CharacterBamboo/";
    const string Art = "Assets/GameArt/Environment/Majo/";
    public const string Majo = Folder + "CharacterMajoCombat.unity";
    public const string Bamboo = Folder + "CharacterBambooMovement.unity";
    [Serializable] public class Layout { public int width, height; public int[] @base, front, water, pillarCells; public Segment[] segments; }
    [Serializable] public class Segment { public string kind; public float x, y, width, height; }

    static void Set(Object obj, string field, Action<SerializedProperty> change)
    {
        var so = new SerializedObject(obj); change(so.FindProperty(field)); so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(obj);
    }
    static void Refs(Object obj, string field, Object[] refs) => Set(obj, field, p => {
        p.arraySize = refs.Length; for (int i = 0; i < refs.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = refs[i];
    });
    static void Checkpoints(BambooProbeDebugTools dev, string[] labels, Vector2[] positions)
    {
        Set(dev, "checkpoints", p => {
            p.arraySize = labels.Length;
            for (int i = 0; i < labels.Length; i++) {
                var e = p.GetArrayElementAtIndex(i); e.FindPropertyRelative("label").stringValue = labels[i];
                e.FindPropertyRelative("position").vector2Value = positions[i];
            }
        });
    }
    static void Travel(GameObject player, string destination, string label, Rect gate, Vector2 arrival, int facing = 1)
    {
        var t = player.GetComponent<BambooProbeMapTravel>() ?? player.AddComponent<BambooProbeMapTravel>();
        Set(t, "destinationScene", p => p.stringValue = destination);
        Set(t, "destinationLabel", p => p.stringValue = label);
        Set(t, "gate", p => p.rectValue = gate); Set(t, "arrival", p => p.vector2Value = arrival);
        Set(t, "arrivalFacing", p => p.intValue = facing);
    }

    [MenuItem("Huyen Lo/Probes/Build Majo Combat Probe")]
    public static void Build()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty || SceneManager.GetActiveScene().path != Bamboo)
            throw new InvalidOperationException("Open the clean bamboo movement scene in Edit mode first.");
        if (File.Exists(Majo)) throw new InvalidOperationException("Majo already exists; edit its authored scene instead of overwriting it.");
        var data = JsonUtility.FromJson<Layout>(File.ReadAllText(Path.GetFullPath("../../art-source/maps/majo-probe/layout.json")));
        ImportHeads();
        ImportTiles(data);
        AssetDatabase.CopyAsset(Bamboo, Majo);
        var scene = EditorSceneManager.OpenScene(Majo);
        var player = Object.FindAnyObjectByType<BambooProbeMotor>().gameObject;
        var dev = player.GetComponent<BambooProbeDebugTools>();
        var session = player.GetComponent<BambooProbeCombatSession>();
        var wolf = Object.FindObjectsByType<BambooProbeMobPreview>(FindObjectsSortMode.None).First(v => v.Definition.id == "nso-reference-178");
        var bandit = Object.FindObjectsByType<BambooProbeMobPreview>(FindObjectsSortMode.None).First(v => v.Definition.id == "nso-reference-222");
        Object.DestroyImmediate(GameObject.Find("MapRoot_NSO05_Utra"));
        var map = new GameObject("MapRoot_NSO135_Majo"); var grid = map.AddComponent<Grid>(); grid.cellSize = new Vector3(.75f,.75f,1);
        var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "PixelUnlit.mat");
        var sprites = AssetDatabase.LoadAllAssetsAtPath(Art + "tiles.png").OfType<Sprite>().ToDictionary(s => int.Parse(s.name.Substring(5)));
        var tiles = sprites.ToDictionary(e => e.Key, e => {
            string path = Art + "Tiles/Tile_" + e.Key + ".asset";
            var tile = ScriptableObject.CreateInstance<Tile>(); tile.sprite = e.Value; tile.colliderType = Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile,path); return tile;
        });
        Tilemap Layer(string name, int order) {
            var go = new GameObject(name); go.transform.SetParent(map.transform,false);
            var tm = go.AddComponent<Tilemap>(); tm.tileAnchor = new Vector3(.5f,0,0);
            var r = go.AddComponent<TilemapRenderer>(); r.sortingOrder = order; r.sharedMaterial = material; return tm;
        }
        var terrain = Layer("TerrainVisual",0); var foreground = Layer("TerrainForeground",150); var water = Layer("WaterAnimated",160);
        water.animationFrameRate = 7.5f;
        var waterTile = AnimatedWater();
        for (int i = 0; i < data.@base.Length; i++) {
            var p = new Vector3Int(i % data.width, data.height - 1 - i / data.width,0);
            if (data.@base[i] != 0) terrain.SetTile(p,tiles[data.@base[i]]);
            if (data.front[i] != 0) foreground.SetTile(p,tiles[data.front[i]]);
            if (data.water[i] != 0) water.SetTile(p,waterTile);
        }
        var collision = new GameObject("NSOReferenceCollision"); collision.transform.SetParent(map.transform,false);
        var overlay = new GameObject("ColliderOverlay"); overlay.transform.SetParent(map.transform,false);
        int n = 0;
        foreach (var s in data.segments) {
            var go = new GameObject(s.kind + "_" + n++); go.transform.SetParent(collision.transform,false);
            bool horizontal = s.kind == "Top" || s.kind == "Water" || s.kind == "Bridge";
            go.transform.position = new Vector3(s.x + (horizontal ? 0 : s.kind == "Left" ? .015625f : -.015625f),s.y - (horizontal ? .015625f : 0),0);
            var box = go.AddComponent<BoxCollider2D>(); box.size = new Vector2(s.width,s.height); box.usedByEffector = true;
            var eff = go.AddComponent<PlatformEffector2D>(); eff.useOneWay = true; eff.surfaceArc = 179; eff.useSideBounce = eff.useSideFriction = false;
            eff.rotationalOffset = horizontal ? 0 : s.kind == "Left" ? 90 : -90;
            var surface = go.AddComponent<BambooProbeSurface>();
            Set(surface,"water",p=>p.boolValue=s.kind=="Water");
            Set(surface,"allowDrop",p=>p.boolValue=s.kind=="Bridge"); Set(surface,"runSpeedMultiplier",p=>p.floatValue=s.kind=="Water"?.5f:1);
            var lineGo = new GameObject(go.name); lineGo.transform.SetParent(overlay.transform,false);
            var line = lineGo.AddComponent<LineRenderer>(); line.sharedMaterial=material; line.sortingOrder=5000; line.positionCount=2;
            line.startWidth=line.endWidth=.0625f; line.useWorldSpace=true;
            line.startColor=line.endColor=horizontal ? s.kind=="Bridge" ? Color.cyan : Color.yellow : Color.magenta;
            var half = horizontal ? new Vector3(s.width/2,0,0) : new Vector3(0,s.height/2,0);
            line.SetPosition(0,new Vector3(s.x,s.y,0)-half);line.SetPosition(1,new Vector3(s.x,s.y,0)+half);
        }
        overlay.SetActive(false);
        var boundsGo = new GameObject("CameraBounds_82x14");boundsGo.transform.SetParent(map.transform,false);
        var bounds = boundsGo.AddComponent<PolygonCollider2D>(); bounds.isTrigger=true;
        bounds.points=new[]{Vector2.zero,new Vector2(82.5f,0),new Vector2(82.5f,14),new Vector2(0,14)};
        Object.FindAnyObjectByType<CinemachineConfiner2D>().BoundingShape2D=bounds;
        player.transform.position = new Vector3(78.5f,3.755f,0);
        var mobs = new System.Collections.Generic.List<BambooProbeCombatSession.Mob>();
        void Spawn(BambooProbeMobPreview template,string group,float x,float y,float min,float max) {
            var v=Object.Instantiate(template);v.name=group+"_"+mobs.Count+"_"+template.Definition.id;v.transform.position=new Vector3(x,y,0);
            Set(v,"visualScale",p=>p.floatValue=template==bandit?.8f:1);
            mobs.Add(new BambooProbeCombatSession.Mob{view=v,home=new Vector2(x,y),walkX=new Vector2(min,max),spawnGroup=group});
        }
        Spawn(wolf,"SoloWolf",28,2.25f,26,31);
        Spawn(wolf,"Pair",35,2.25f,33,40.5f);Spawn(wolf,"Pair",38,2.25f,33,40.5f);
        for(int i=0;i<3;i++) Spawn(wolf,"Trio",51.5f+i*2,3.75f,50.5f,58);
        for(int i=0;i<4;i++) Spawn(wolf,"Four",63+i*2,3.75f,60.75f,70.5f);
        Set(session,"mobs",p=>{
            p.arraySize=mobs.Count;
            for(int i=0;i<mobs.Count;i++){var e=p.GetArrayElementAtIndex(i);var m=mobs[i];
                e.FindPropertyRelative("view").objectReferenceValue=m.view;e.FindPropertyRelative("home").vector2Value=m.home;
                e.FindPropertyRelative("walkX").vector2Value=m.walkX;e.FindPropertyRelative("spawnGroup").stringValue=m.spawnGroup;
            }
        });
        Object.DestroyImmediate(wolf.gameObject);Object.DestroyImmediate(bandit.gameObject);
        Refs(dev,"mobPreviews",mobs.Select(m=>(Object)m.view).ToArray());Set(dev,"colliderOverlay",p=>p.objectReferenceValue=overlay);
        Set(dev,"mapLabel",p=>p.stringValue="Rừng Majo · NSO 135 · Sân quái");
        Set(dev,"overviewBounds",p=>p.boundsValue=new Bounds(new Vector3(41.25f,7,0),new Vector3(82.5f,14,0)));
        Set(dev,"mobTestPosition",p=>p.vector2Value=new Vector2(27,2.3f));
        Checkpoints(dev,new[]{"Cổng phải","Sói đơn","Cụm 2 Sói","Cụm 3 Sói","Cụm 4 Sói · cầu"},
            new[]{new Vector2(78.5f,3.8f),new Vector2(25,2.3f),new Vector2(31.5f,2.3f),new Vector2(48.5f,3.8f),new Vector2(60,3.8f)});
        Travel(player,Bamboo,"Rừng trúc · di chuyển",new Rect(80,3.4f,1.5f,4),new Vector2(78.5f,3.8f),-1);
        EditorSceneManager.SaveScene(scene);
        AddMajoHangingBandit();
        scene=EditorSceneManager.OpenScene(Bamboo);player=Object.FindAnyObjectByType<BambooProbeMotor>().gameObject;
        session=player.GetComponent<BambooProbeCombatSession>();dev=player.GetComponent<BambooProbeDebugTools>();
        foreach(var v in Object.FindObjectsByType<BambooProbeMobPreview>(FindObjectsSortMode.None))Object.DestroyImmediate(v.gameObject);
        AddBambooBandit(player);
        Travel(player,Majo,"Rừng Majo · test quái",new Rect(.6f,7,1.2f,4),new Vector2(2.5f,7.55f));
        EditorSceneManager.SaveScene(scene);
        var build=EditorBuildSettings.scenes.ToList();
        foreach(string path in new[]{Bamboo,Majo})if(!build.Any(s=>s.path==path))build.Add(new EditorBuildSettingsScene(path,true));
        EditorBuildSettings.scenes=build.ToArray();AssetDatabase.SaveAssets();
    }

    static BambooProbeWaterTile AnimatedWater()
    {
        const string image = "Assets/GameArt/Environment/Bamboo/wts.png";
        var imp = (TextureImporter)AssetImporter.GetAtPath(image);
        var factory = new SpriteDataProviderFactories(); factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(imp); provider.InitSpriteEditorDataProvider();
        var rects = provider.GetSpriteRects().ToList();
        if (rects.All(r => r.name != "Bamboo_Water_Phase1"))
        {
            rects.Add(new SpriteRect { name="Bamboo_Water_Phase1", rect=new Rect(0,3,72,72),
                alignment=SpriteAlignment.Custom, pivot=new Vector2(.5f,0), spriteID=GUID.Generate() });
            provider.SetSpriteRects(rects.ToArray()); provider.Apply(); imp.SaveAndReimport();
        }
        const string path = "Assets/GameArt/Environment/Bamboo/Tiles/Bamboo_Water_Surface.asset";
        var tile = AssetDatabase.LoadAssetAtPath<BambooProbeWaterTile>(path);
        if (tile == null) { tile = ScriptableObject.CreateInstance<BambooProbeWaterTile>(); AssetDatabase.CreateAsset(tile,path); }
        tile.frames = AssetDatabase.LoadAllAssetsAtPath(image).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
        tile.sprite=tile.frames[0]; tile.colliderType=Tile.ColliderType.None;
        EditorUtility.SetDirty(tile); return tile;
    }

    [MenuItem("Huyen Lo/Probes/Update Water and Pier Continuity")]
    public static void UpdateWaterAndPiers()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || scene.isDirty || (scene.path!=Majo && scene.path!=Bamboo))
            throw new InvalidOperationException("Open a clean probe room in Edit mode first.");
        var water=Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None).Single(t=>t.name.StartsWith("Water"));
        var tile=AnimatedWater();
        foreach(var p in water.cellBounds.allPositionsWithin) if(water.HasTile(p)) water.SetTile(p,tile);
        water.name="WaterAnimated"; water.animationFrameRate=7.5f; water.GetComponent<TilemapRenderer>().sortingOrder=160;
        foreach(var surface in Object.FindObjectsByType<BambooProbeSurface>(FindObjectsSortMode.None).Where(s=>s.name.StartsWith("Water_")))
        {
            Set(surface,"water",p=>p.boolValue=true);
            var box=surface.GetComponent<BoxCollider2D>(); var position=surface.transform.position;
            float top=Mathf.Round((position.y+box.size.y/2+.25f)/.75f)*.75f-.375f;
            position.y=top-box.size.y/2; surface.transform.position=position;
            var line=surface.transform.parent.parent.Find("ColliderOverlay/"+surface.name).GetComponent<LineRenderer>();
            for(int i=0;i<line.positionCount;i++){var p=line.GetPosition(i);p.y=top;line.SetPosition(i,p);}
        }
        if(scene.path==Majo)
        {
            var data=JsonUtility.FromJson<Layout>(File.ReadAllText(Path.GetFullPath("../../art-source/maps/majo-probe/layout.json")));
            var terrain=Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None).Single(t=>t.name=="TerrainVisual");
            var shaft=AssetDatabase.LoadAssetAtPath<Tile>(Art+"Tiles/Tile_55.asset");
            if(shaft==null)
            {
                var imp=(TextureImporter)AssetImporter.GetAtPath(Art+"tiles.png");
                var factory=new SpriteDataProviderFactories();factory.Init();
                var provider=factory.GetSpriteEditorDataProviderFromObject(imp);provider.InitSpriteEditorDataProvider();
                var rects=provider.GetSpriteRects().ToList();
                rects.Add(new SpriteRect{name="Tile_55",rect=new Rect(0,AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"tiles.png").height-55*72,72,72),
                    alignment=SpriteAlignment.Custom,pivot=new Vector2(.5f,0),spriteID=GUID.Generate()});
                provider.SetSpriteRects(rects.ToArray());provider.Apply();imp.SaveAndReimport();
                shaft=ScriptableObject.CreateInstance<Tile>();shaft.colliderType=Tile.ColliderType.None;
                shaft.sprite=AssetDatabase.LoadAllAssetsAtPath(Art+"tiles.png").OfType<Sprite>().Single(s=>s.name=="Tile_55");
                AssetDatabase.CreateAsset(shaft,Art+"Tiles/Tile_55.asset");
            }
            foreach(int i in data.pillarCells) terrain.SetTile(new Vector3Int(i%data.width,data.height-1-i/data.width,0),shaft);
        }
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
    }

    [MenuItem("Huyen Lo/Probes/Add Majo Hanging Bandit")]
    public static void AddMajoHangingBandit()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || scene.path!=Majo || scene.isDirty)
            throw new InvalidOperationException("Open the clean authored Majo room in Edit mode first.");
        var player=Object.FindAnyObjectByType<BambooProbeMotor>().gameObject;
        var session=player.GetComponent<BambooProbeCombatSession>();
        var so=new SerializedObject(session);var mobs=so.FindProperty("mobs");
        for(int i=0;i<mobs.arraySize;i++)
            if(mobs.GetArrayElementAtIndex(i).FindPropertyRelative("spawnGroup").stringValue=="HangingBandit") return;
        var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"Prefabs/NSO222_MobPreview.prefab"));
        go.name="Bandit_Hanging_Majo";go.transform.position=new Vector2(14.25f,7.5f);
        var view=go.GetComponent<BambooProbeMobPreview>();
        int n=mobs.arraySize;mobs.InsertArrayElementAtIndex(n);var m=mobs.GetArrayElementAtIndex(n);
        m.FindPropertyRelative("view").objectReferenceValue=view;
        m.FindPropertyRelative("home").vector2Value=new Vector2(14.25f,7.5f);
        m.FindPropertyRelative("walkX").vector2Value=new Vector2(13,15.5f);
        m.FindPropertyRelative("spawnGroup").stringValue="HangingBandit";
        so.ApplyModifiedPropertiesWithoutUndo();
        var dev=player.GetComponent<BambooProbeDebugTools>();
        Refs(dev,"mobPreviews",Object.FindObjectsByType<BambooProbeMobPreview>(FindObjectsSortMode.None).Cast<Object>().ToArray());
        Set(dev,"checkpoints",p=>{
            int i=p.arraySize;p.InsertArrayElementAtIndex(i);var e=p.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("label").stringValue="Đạo tặc · sàn treo";
            e.FindPropertyRelative("position").vector2Value=new Vector2(11,6.05f);
        });
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }

    static void CombatBindings(BambooProbeMobPreview view)
    {
        Set(view,"combatDefinition",p=>p.objectReferenceValue=AssetDatabase.LoadAssetAtPath<BambooProbeCombatDefinition>(Folder+"BambooProbeCombat.asset"));
        if(view.Definition.id!="nso-reference-222") return;
        Set(view,"visualScale",p=>p.floatValue=.8f);
        foreach(string field in new[]{"rangedBodies","targetEffects"})
        {
            string sheet=field=="rangedBodies"?"nso-222-ranged-body.png":"nso-222-target-fx.png";
            var sprites=AssetDatabase.LoadAllAssetsAtPath("Assets/GameArt/Characters/NSOMobReference/"+sheet).OfType<Sprite>()
                .OrderBy(sprite=>int.Parse(sprite.name.Substring(sprite.name.LastIndexOf("_P",StringComparison.Ordinal)+2))).ToArray();
            if(sprites.Length!=15) throw new InvalidOperationException("Missing 222 split combat sprites: "+sheet);
            Refs(view,field,sprites);
        }
    }

    public static void AddBambooBandit(GameObject player)
    {
        if(Object.FindAnyObjectByType<BambooProbeMobPreview>()!=null) throw new InvalidOperationException("Remove the existing probe mobs before authoring Bamboo pockets.");
        var mobs=new System.Collections.Generic.List<BambooProbeCombatSession.Mob>();
        void Spawn(string group,float x,float y,float min,float max)
        {
            var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"Prefabs/NSO222_MobPreview.prefab"));
            go.name=group+"_"+mobs.Count; go.transform.position=new Vector2(x,y);
            var view=go.GetComponent<BambooProbeMobPreview>(); CombatBindings(view);
            mobs.Add(new BambooProbeCombatSession.Mob{view=view,home=new Vector2(x,y),walkX=new Vector2(min,max),spawnGroup=group});
        }
        Spawn("BambooBanditSolo",15.5f,3,13.5f,18.5f);
        Spawn("BambooBanditPair",26.5f,3,24,32.5f); Spawn("BambooBanditPair",30,3,24,32.5f);
        Spawn("BambooBanditHigh",54,5.25f,53.6f,55.2f);
        Spawn("BambooBanditBridge",41.5f,8.25f,40,46.5f); Spawn("BambooBanditBridge",45,8.25f,40,46.5f);
        Set(player.GetComponent<BambooProbeCombatSession>(),"mobs",p=>{
            p.arraySize=mobs.Count;
            for(int i=0;i<mobs.Count;i++) {var e=p.GetArrayElementAtIndex(i);var m=mobs[i];
                e.FindPropertyRelative("view").objectReferenceValue=m.view;
                e.FindPropertyRelative("home").vector2Value=m.home;
                e.FindPropertyRelative("walkX").vector2Value=m.walkX;
                e.FindPropertyRelative("spawnGroup").stringValue=m.spawnGroup;
            }
        });
        var dev=player.GetComponent<BambooProbeDebugTools>(); Refs(dev,"mobPreviews",mobs.Select(m=>(Object)m.view).ToArray());
        Set(dev,"mobTestPosition",p=>p.vector2Value=new Vector2(12.5f,3.05f));
        Set(dev,"checkpoints",p=>{
            for(int i=p.arraySize-1;i>=0;i--) if(p.GetArrayElementAtIndex(i).FindPropertyRelative("label").stringValue.StartsWith("Đạo tặc",StringComparison.Ordinal))p.DeleteArrayElementAtIndex(i);
            string[] labels={"Đạo tặc đơn · đất thoáng","Đạo tặc đôi · đất thoáng","Đạo tặc đơn · sàn cao","Đạo tặc đôi · cầu"};
            Vector2[] points={new Vector2(12.5f,3.05f),new Vector2(24,3.05f),new Vector2(53.7f,5.3f),new Vector2(37.5f,8.3f)};
            for(int i=0;i<labels.Length;i++){int n=p.arraySize;p.InsertArrayElementAtIndex(n);var e=p.GetArrayElementAtIndex(n);
                e.FindPropertyRelative("label").stringValue=labels[i];e.FindPropertyRelative("position").vector2Value=points[i];}
        });
    }

    [MenuItem("Huyen Lo/Probes/Refine Bandit Pockets and Water")]
    public static void RefineBanditPocketsAndWater()
    {
        var current=SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || SceneManager.sceneCount!=1 || current.isDirty || (current.path!=Bamboo && current.path!=Majo))
            throw new InvalidOperationException("Open a clean probe room in Edit mode first.");
        string original=current.path;
        foreach(string id in new[]{"178","222"})
        {
            string path=Folder+"Prefabs/NSO"+id+"_MobPreview.prefab";
            var root=PrefabUtility.LoadPrefabContents(path);
            try {CombatBindings(root.GetComponent<BambooProbeMobPreview>());PrefabUtility.SaveAsPrefabAsset(root,path);}
            finally {PrefabUtility.UnloadPrefabContents(root);}
        }
        foreach(string path in new[]{Bamboo,Majo})
        {
            var scene=EditorSceneManager.OpenScene(path);
            var player=Object.FindAnyObjectByType<BambooProbeMotor>().gameObject;
            Set(player.GetComponent<BambooProbeMotor>(),"debugRunSpeed",p=>p.floatValue=1.5f);
            if(path==Bamboo)
            {
                foreach(var view in Object.FindObjectsByType<BambooProbeMobPreview>(FindObjectsSortMode.None))Object.DestroyImmediate(view.gameObject);
                AddBambooBandit(player);
            }
            foreach(var view in Object.FindObjectsByType<BambooProbeMobPreview>(FindObjectsSortMode.None))CombatBindings(view);
            Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None).Single(t=>t.name=="WaterAnimated").GetComponent<TilemapRenderer>().sortingOrder=160;
            foreach(var surface in Object.FindObjectsByType<BambooProbeSurface>(FindObjectsSortMode.None).Where(w=>w.name.StartsWith("Water_",StringComparison.Ordinal)))
                Set(surface,"water",p=>p.boolValue=true);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets(); EditorSceneManager.OpenScene(original);
    }

    public static void ImportHeads()
    {
        var appearances=AssetDatabase.LoadAssetAtPath<BambooProbeAppearances>(Folder+"BambooProbeAppearances.asset");
        foreach(var h in appearances.heads){string path="Assets/GameArt/Characters/Player/Heads/"+h.id+"-hit.png";
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;
            imp.spritePixelsPerUnit=96;imp.filterMode=FilterMode.Point;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.mipmapEnabled=false;imp.SaveAndReimport();
            h.hit=AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        EditorUtility.SetDirty(appearances);AssetDatabase.SaveAssets();
    }
    static void ImportTiles(Layout data)
    {
        Directory.CreateDirectory(Art+"Tiles");AssetDatabase.Refresh();
        var imp=(TextureImporter)AssetImporter.GetAtPath(Art+"tiles.png");imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Multiple;
        imp.spritePixelsPerUnit=96;imp.filterMode=FilterMode.Point;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.mipmapEnabled=false;imp.maxTextureSize=16384;
        imp.SaveAndReimport();
        var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(imp);provider.InitSpriteEditorDataProvider();
        int height=AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"tiles.png").height;
        provider.SetSpriteRects(data.@base.Concat(data.front).Where(i=>i>0).Distinct().Select(i=>new SpriteRect{
            name="Tile_"+i,rect=new Rect(0,height-i*72,72,72),alignment=SpriteAlignment.Custom,pivot=new Vector2(.5f,0),spriteID=GUID.Generate()
        }).ToArray());provider.Apply();imp.SaveAndReimport();
    }
}
