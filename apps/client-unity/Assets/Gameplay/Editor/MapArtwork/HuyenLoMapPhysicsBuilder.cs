using System;
using System.IO;
using System.Linq;
using HuyenLo.Probes;
using HuyenLo.Probes.Presentation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace HuyenLo.MapArtwork.Editor
{
    public static class HuyenLoMapPhysicsBuilder
    {
        public const string SceneName="Map01PhysicsReview";
        public const string ScenePath="Assets/Gameplay/Scenes/Review/Map01PhysicsReview.unity";
        public const string PhysicsRoot="Physics_Map01";
        public const string RigRoot="ReviewRig_Map01";
        public static GameObject BuildPhysics(Scene scene,MapPhysicsData d,Vector2 origin,string rootName=PhysicsRoot,int overlayLayer=30)
        {
            var old=scene.GetRootGameObjects().FirstOrDefault(g=>g.name==rootName);
            if(old!=null)Object.DestroyImmediate(old);
            var root=new GameObject(rootName);SceneManager.MoveGameObjectToScene(root,scene);
            var overlay=new GameObject("ColliderOverlay");overlay.transform.SetParent(root.transform,false);overlay.layer=30;
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/Gameplay/Data/PixelUnlit.mat");
            foreach(var p in d.solids)Box(root,overlay,p.id,d.Center(p.rect,origin),d.Size(p.rect),false,false,material);
            const float defaultThickness=.0625f; // same thin surface primitive used by the existing NSO builder
            foreach(var p in d.ResolvedOneWays())
            {
                float thickness=p.thicknessPx>0?p.thicknessPx/(float)d.ppu:defaultThickness;
                var center=d.Point((p.x0+p.x1)*.5f,p.y,origin)-Vector2.up*thickness*.5f;
                Box(root,overlay,p.id,center,new Vector2((p.x1-p.x0)/(float)d.ppu,thickness),true,false,material);
            }
            if(d.water!=null && d.water.rect!=null)
            {
            var water=Box(root,overlay,d.water.id,d.Center(d.water.rect,origin),d.Size(d.water.rect),false,true,material);
            var surface=water.GetComponent<BambooProbeSurface>();var serialized=new SerializedObject(surface);
            serialized.FindProperty("water").boolValue=true;serialized.FindProperty("runSpeedMultiplier").floatValue=.5f;serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            float bw=d.boundaries.thicknessUnits;
            Box(root,overlay,"Boundary_West",origin+new Vector2(-bw*.5f,d.height/(2f*d.ppu)),new Vector2(bw,d.height/(float)d.ppu),false,false,material);
            Box(root,overlay,"Boundary_East",origin+new Vector2(d.width/(float)d.ppu+bw*.5f,d.height/(2f*d.ppu)),new Vector2(bw,d.height/(float)d.ppu),false,false,material);
            var cameraObject=new GameObject("CameraBounds");cameraObject.transform.SetParent(root.transform,false);
            var bounds=cameraObject.AddComponent<PolygonCollider2D>();bounds.isTrigger=true;
            bounds.points=new[]{origin,origin+new Vector2(d.width/(float)d.ppu,0),origin+new Vector2(d.width/(float)d.ppu,d.height/(float)d.ppu),origin+new Vector2(0,d.height/(float)d.ppu)};
            overlay.SetActive(false);
            foreach(var t in overlay.GetComponentsInChildren<Transform>(true))t.gameObject.layer=overlayLayer;
            Physics2D.SyncTransforms();
            return root;
        }
        private static BoxCollider2D Box(GameObject root,GameObject overlay,string name,Vector2 center,Vector2 size,bool oneWay,bool trigger,Material material)
        {
            var go=new GameObject(name);go.transform.SetParent(root.transform,false);go.transform.position=center;
            var box=go.AddComponent<BoxCollider2D>();box.size=size;box.isTrigger=trigger;go.AddComponent<BambooProbeSurface>();
            box.sharedMaterial=AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/GameArt/Environment/Bamboo/NoFrictionWall.physicsMaterial2D")
                ?? AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Gameplay/Data/BambooPlayer_NoFriction.physicsMaterial2D");
            if(oneWay){box.usedByEffector=true;var effector=go.AddComponent<PlatformEffector2D>();effector.useOneWay=true;effector.surfaceArc=179;}
            var lineObject=new GameObject(name);lineObject.transform.SetParent(overlay.transform,false);lineObject.layer=30;
            var line=lineObject.AddComponent<LineRenderer>();line.sharedMaterial=material;line.sortingOrder=5000;line.useWorldSpace=true;
            var color=trigger?Color.cyan:oneWay?Color.yellow:new Color(1,.45f,.2f);line.startColor=line.endColor=color;line.startWidth=line.endWidth=.035f;
            line.positionCount=5;var a=center-size*.5f;var b=center+size*.5f;
            line.SetPositions(new[]{new Vector3(a.x,a.y),new Vector3(a.x,b.y),new Vector3(b.x,b.y),new Vector3(b.x,a.y),new Vector3(a.x,a.y)});
            return box;
        }
        [MenuItem("Huyen Lo/Map Artwork/Build Map01 Physics Review (Phase02B)")]
        public static void BuildMenu()=>BuildReview();
        public static string BuildReview(string sceneName = SceneName, string scenePath = ScenePath,
            string artExport = HuyenLoMapBuilder.ExportRelative,
            string physicsExport = "art-source/map-integration/exports/van-khe-thon/physics.json", string mapKey = "Map01")
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before rebuilding review");
            var data=MapPhysicsData.Load(physicsExport);
            string rigName="ReviewRig_"+mapKey, physicsName="Physics_"+mapKey, artRoot=mapKey=="Map01"?HuyenLoMapBuilder.RootName:"MapRoot_"+mapKey+"_ArtworkReview", refCamera=mapKey+"ReviewCamera";
            // Reuse the owned scene. Unity refuses to close its last loaded scene;
            // ignoring that return value leaves the old asset open and prevents
            // saving a second scene to the same path.
            HuyenLoMapBuilder.BuildReview(sceneName,artExport,artRoot,refCamera);
            var scene=SceneManager.GetSceneByName(sceneName);
            var oldRig=scene.GetRootGameObjects().FirstOrDefault(g=>g.name==rigName);
            if(oldRig!=null)Object.DestroyImmediate(oldRig);
            var root=scene.GetRootGameObjects().Single(g=>g.name==artRoot);
            Vector2 origin=root.transform.position;
            var physics=BuildPhysics(scene,data,origin,physicsName);
            var rigObject=new GameObject(rigName);SceneManager.MoveGameObjectToScene(rigObject,scene);
            var rig=rigObject.AddComponent<MapPhysicsReviewRig>();rig.origin=origin;rig.sourceLayoutHash=data.layoutHash;
            rig.overlay=physics.transform.Find("ColliderOverlay").gameObject;rig.cameraBounds=physics.transform.Find("CameraBounds").GetComponent<Collider2D>();
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gameplay/Prefabs/VoPhucH01_LocalMovement.prefab");
            var player=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);player.name="Player_"+mapKey+"PhysicsReview";player.transform.SetParent(rigObject.transform,true);
            // The prefab's arena DEV HUD needs a combat session and arena camera
            // bindings. This isolated movement review intentionally has neither.
            // Remove it only from this instance: the original input already falls
            // back to motor.ResetProbe() for F5 when no debug tools are present.
            Object.DestroyImmediate(player.GetComponent<BambooProbeDebugTools>());
            ReviewInputActionRepair.ValidateBuiltPlayer(player);
            rig.samples=data.samples.Select(p=>new MapPhysicsReviewRig.Sample{id=p.id,feet=data.Point(p.feet[0],p.feet[1],origin)}).ToArray();
            rig.routes=data.routes?.Select(r=>new MapPhysicsReviewRig.Route{id=r.id,points=r.points.Select(p=>data.Point(p.x,p.y,origin)).ToArray()}).ToArray();
            player.transform.position=rig.SampleFeet("review_start");rig.player=player.GetComponent<BambooProbeMotor>();
            // Copy the existing camera components/settings without editing their source scene.
            var main=SceneManager.GetSceneByPath("Assets/Gameplay/Scenes/CombatArena.unity");bool preview=!main.IsValid();
            if(preview)main=EditorSceneManager.OpenPreviewScene("Assets/Gameplay/Scenes/CombatArena.unity");
            try
            {
                var templateCamera=main.GetRootGameObjects().Single(g=>g.name=="Main Camera");
                var templateOwner=main.GetRootGameObjects().Single(g=>g.name=="OwnerCamera");
                var output=Object.Instantiate(templateCamera);output.name=mapKey+"GameplayCamera";SceneManager.MoveGameObjectToScene(output,scene);output.transform.SetParent(rigObject.transform,true);
                rig.output=output.GetComponent<Camera>();rig.output.cullingMask=(1<<31)|(1<<30)|1;rig.output.depth=10;rig.output.orthographic=true;rig.output.orthographicSize=5.625f;
                var owner=Object.Instantiate(templateOwner);owner.name=mapKey+"OwnerCamera";SceneManager.MoveGameObjectToScene(owner,scene);owner.transform.SetParent(rigObject.transform,true);
                var cm=owner.GetComponent<CinemachineCamera>();cm.Follow=player.transform;var lens=cm.Lens;lens.OrthographicSize=5.625f;cm.Lens=lens;
                var confiner=owner.GetComponent<CinemachineConfiner2D>();confiner.BoundingShape2D=rig.cameraBounds;confiner.InvalidateBoundingShapeCache();
                var cameraControl=new SerializedObject(owner.GetComponent<BambooProbeCamera>());cameraControl.FindProperty("owner").objectReferenceValue=rig.player;cameraControl.FindProperty("outputCamera").objectReferenceValue=rig.output;cameraControl.ApplyModifiedPropertiesWithoutUndo();
                rig.ownerCamera=owner;
                owner.SetActive(false);output.SetActive(false); // activate only inside the isolated review's Play Mode
            }
            finally{if(preview)EditorSceneManager.ClosePreviewScene(main);}
            // Keep the Phase02A reference camera for exact artwork captures, disabled in gameplay.
            scene.GetRootGameObjects().Single(g=>g.name==refCamera).GetComponent<Camera>().enabled=false;
            Directory.CreateDirectory(Path.GetDirectoryName(scenePath));
            if(!EditorSceneManager.SaveScene(scene,scenePath))throw new InvalidOperationException("Could not save owned temporary physics review");
            Selection.activeGameObject=physics;
            return JsonUtility.ToJson(data);
        }
        public static string OpenIsolatedReview(string sceneName = SceneName, string scenePath = ScenePath)
        {
            // Never discard another dirty working scene. Save only our own temporary review.
            for(int i=0;i<SceneManager.sceneCount;i++)
            {
                var s=SceneManager.GetSceneAt(i);
                if(s.name!=sceneName && s.name!=HuyenLoMapBuilder.ReviewName && s.isDirty)
                    throw new InvalidOperationException("Another scene is dirty; not closing it: "+s.path);
            }
            var opened=EditorSceneManager.OpenScene(scenePath,OpenSceneMode.Single);return opened.path;
        }
    }
}
