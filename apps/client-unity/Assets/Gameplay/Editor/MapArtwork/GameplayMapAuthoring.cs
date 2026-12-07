using System;
using System.IO;
using System.Linq;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace HuyenLo.MapArtwork.Editor
{
    [Serializable] public sealed class ZoneArtworkSource
    {
        public string zoneId,source,artworkVersion,assembly,physics,spatial;
    }
    [Serializable] public sealed class ZoneArtworkSources
    {
        public string schema,defaultSource;
        public ZoneArtworkSource[] zones;
    }
    public sealed class ApprovedZoneBuild
    {
        public GameObject root,overlay;
        public Collider2D bounds;
    }

    /// <summary>Editor adapter only. Existing zone/session authority and UI stay unchanged.</summary>
    public static class GameplayMapAuthoring
    {
        public const string SourcePath="art-source/map-integration/zone-sources.json";
        public const string ArenaPath="Assets/Gameplay/Scenes/CombatArena.unity";
        public const string VanKheRoot="MapRoot_MockVanKhe";
        public static ZoneArtworkSources LoadSources()
        {
            var data=JsonUtility.FromJson<ZoneArtworkSources>(File.ReadAllText(Path.Combine(HuyenLoMapBuilder.RepositoryRoot,SourcePath)));
            if(data.schema!="huyen-lo-zone-artwork-sources-v1"||data.defaultSource!="NsoMatrix"||data.zones==null||
               data.zones.Select(x=>x.zoneId).Distinct().Count()!=data.zones.Length||
               data.zones.Any(x=>string.IsNullOrEmpty(x.zoneId)||x.source!="ApprovedModules"))
                throw new InvalidOperationException("Invalid per-zone artwork source selection");
            return data;
        }
        public static ZoneArtworkSource FindSource(string zoneId)=>LoadSources().zones.SingleOrDefault(x=>x.zoneId==zoneId);
        public static Map01SpatialData LoadSpatial(ZoneArtworkSource source)
        {
            var path=Path.Combine(HuyenLoMapBuilder.RepositoryRoot,source.spatial);
            var json=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(path));
            foreach(var p in (Newtonsoft.Json.Linq.JObject)json["sourceLocks"])
                if(HuyenLoMapBuilder.Digest(File.ReadAllBytes(Path.Combine(HuyenLoMapBuilder.RepositoryRoot,p.Key)))!=(string)p.Value)
                    throw new InvalidOperationException("Spatial dependency changed: "+p.Key);
            var data=JsonUtility.FromJson<Map01SpatialData>(json.ToString());
            if(data.mapId!=source.zoneId||data.artworkVersion!=source.artworkVersion||data.npcs.Length!=5||data.exits.Length!=2)
                throw new InvalidOperationException("Unexpected approved Map01 spatial binding");
            return data;
        }
        public static ApprovedZoneBuild BuildApproved(Scene scene,string rootName,ZoneArtworkSource source,Vector2 origin)
        {
            var document=HuyenLoMapBuilder.LoadDocument(source.assembly);
            var physics=MapPhysicsData.Load(source.physics);
            LoadSpatial(source); // validate dependencies before the first scene write
            var sprites=HuyenLoMapBuilder.ImportAssets(document);
            var root=HuyenLoMapBuilder.BuildIntoScene(scene,document,sprites,origin,rootName,0);
            var geometry=HuyenLoMapPhysicsBuilder.BuildPhysics(scene,physics,origin,"Geometry_"+source.zoneId,0);
            geometry.transform.SetParent(root.transform,true);
            var overlay=geometry.transform.Find("ColliderOverlay").gameObject;
            var bounds=geometry.transform.Find("CameraBounds").GetComponent<Collider2D>();
            overlay.transform.SetParent(root.transform,true);bounds.transform.SetParent(root.transform,true);
            return new ApprovedZoneBuild{root=root,overlay=overlay,bounds=bounds};
        }
        static T Single<T>(Scene scene) where T:Component=>scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).Single();
        static WorldInteractableAnchor Anchor(WorldInteractableSession session,string id)=>session.Anchors.Single(x=>x.id==id);
        static Vector2 V(float[] p)=>new Vector2(p[0],p[1]);
        public static void ApplyConfiguredBindings(Scene scene)
        {
            var manager=Single<ArenaMockZoneManager>(scene);
            var interactables=Single<WorldInteractableSession>(scene);
            var arena=Single<BambooProbeArena>(scene);
            foreach(var source in LoadSources().zones)
            {
                var data=LoadSpatial(source);var zone=manager.FindZone(source.zoneId);
                if(zone==null||zone.mobs.Length!=0||zone.mapRoot==null)throw new InvalidOperationException("Map01 requires the existing empty safe-zone entry");
                var origin=(Vector2)zone.mapRoot.transform.position;
                zone.colliderOverlay=zone.mapRoot.transform.Find("ColliderOverlay").gameObject;
                zone.cameraBounds=zone.mapRoot.transform.Find("CameraBounds").GetComponent<Collider2D>();
                zone.defaultEntryPos=origin+V(data.spawn.local);
                zone.npcPlacements=data.npcs.Select(n=>new ArenaMockZoneManager.ZoneNpcPlacement{
                    npcId=(NpcId)Enum.Parse(typeof(NpcId),n.id),position=origin+V(n.local)}).ToArray();
                foreach(var n in zone.npcPlacements)
                {
                    // Reuse the real NPC object. No actor is cloned from review.
                    var view=arena.Npcs[(int)n.npcId].view;
                    view.transform.position=new Vector3(n.position.x,n.position.y,view.transform.position.z);
                    EditorUtility.SetDirty(view.transform);
                }
                var safe=Anchor(interactables,data.safeAnchor.id);
                if(safe.kind!=WorldInteractableKind.SafeAnchor||safe.zoneId!=data.mapId)throw new InvalidOperationException("SafeAnchor identity changed");
                safe.anchor.position=origin+V(data.safeAnchor.local);
                foreach(var exit in data.exits)
                {
                    var forward=Anchor(interactables,exit.id);var back=Anchor(interactables,exit.returnId);
                    if(forward.kind!=WorldInteractableKind.EdgeExit||forward.zoneId!=data.mapId||forward.destinationZoneId!=exit.destinationZoneId||
                       forward.requiredLevel!=exit.requiredLevel||!string.Equals(forward.requiredQuestId??"",exit.requiredQuestId??"",StringComparison.Ordinal)||
                       back.destinationZoneId!=data.mapId)
                        throw new InvalidOperationException("Portal policy changed: "+exit.id);
                    forward.anchor.position=origin+V(exit.local);
                    // Neighbor maps remain in their original world coordinates.
                    // Update only the return destination, never their geometry/trigger.
                    forward.destinationPos=V(exit.destinationLocal);
                    back.destinationPos=origin+V(exit.returnArrivalLocal);
                    EditorUtility.SetDirty(forward.anchor);
                }
                EditorUtility.SetDirty(safe.anchor);
            }
            EditorUtility.SetDirty(manager);EditorUtility.SetDirty(interactables);
            EditorSceneManager.MarkSceneDirty(scene);
        }
        [MenuItem("Huyen Lo/Map Artwork/Integrate approved Map01 into CombatArena (Phase02D)")]
        public static void IntegrateMap01()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlaying||EditorApplication.isCompiling||scene.path!=ArenaPath||scene.isDirty)
                throw new InvalidOperationException("Open the clean CombatArena in Edit mode; no dirty scene is overwritten");
            ReplaceMap01(scene);
            if(!EditorSceneManager.SaveScene(scene,ArenaPath))throw new InvalidOperationException("Could not save integrated CombatArena");
        }
        // Also used against an isolated preview scene by regression tests. Never saves.
        public static void ReplaceMap01(Scene scene)
        {
            if(EditorApplication.isPlaying||!scene.IsValid())throw new InvalidOperationException("Replacement requires an Edit-mode scene");
            var source=FindSource(ArenaMockZoneManager.VanKheZoneId)??throw new InvalidOperationException("Map01 source not configured");
            var manager=Single<ArenaMockZoneManager>(scene);var zone=manager.FindZone(source.zoneId);
            var root=zone.mapRoot;
            if(root.name!=VanKheRoot||root.transform.parent!=null)throw new InvalidOperationException("Unexpected original Map01 root");
            var built=BuildApproved(scene,VanKheRoot+"_Staged",source,root.transform.position);
            var world=root.transform.Find("WorldInteractables");
            foreach(var child in root.GetComponentsInChildren<Transform>(true).Where(t=>t.parent==root.transform&&t!=world).ToArray())Object.DestroyImmediate(child.gameObject);
            foreach(var child in built.root.GetComponentsInChildren<Transform>(true).Where(t=>t.parent==built.root.transform).ToArray())child.SetParent(root.transform,true);
            var grid=root.GetComponent<Grid>()??root.AddComponent<Grid>();grid.cellSize=built.root.GetComponent<Grid>().cellSize;
            Object.DestroyImmediate(built.root); // root identity and ZoneEntry are preserved
            ApplyConfiguredBindings(scene);
            Selection.activeGameObject=root;
        }
    }
}
