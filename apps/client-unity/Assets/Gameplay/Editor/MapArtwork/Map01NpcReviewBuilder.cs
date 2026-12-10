using System;
using System.IO;
using System.Linq;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Presentation;
using HuyenLo.Probes.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace HuyenLo.MapArtwork.Editor
{
    [Serializable] public sealed class SpatialPoint { public string id,kind;public float[] local;public int[] feetPx;public bool grantsSafeHeal;public float interactRange; }
    [Serializable] public sealed class SpatialNpc { public string id,marker,name,surface;public int[] feetPx;public float[] local;public float interactRange; }
    [Serializable] public sealed class SpatialExit
    {
        public string id,kind,zoneId,destinationZoneId,returnId,requiredQuestId;public int requiredLevel;
        public float[] local,destinationLocal,returnTriggerLocal,returnArrivalLocal;public float interactRange;
    }
    [Serializable] public sealed class SpatialMob { public int slot,expectedLevel;public string marker,placementGroup,surface,expectedDefinitionId,legacySpawnGroup;public float[] local,walkLocal,patrolLocal; }
    [Serializable] public sealed class SpatialProp {public string id,kind,requiredQuestId;public int requiredLevel;public float[] local;}
    [Serializable] public sealed class Map01SpatialData
    {
        public string schema,mapId,artworkVersion,status;
        public SpatialNpc[] npcs;public SpatialPoint spawn,safeAnchor;public SpatialExit[] exits;
        public SpatialMob[] mobs;public SpatialProp[] props;
    }
    public static class Map01NpcReviewBuilder
    {
        public const string SceneName="Map01NpcReview";
        public const string ScenePath="Assets/Gameplay/Scenes/Review/Map01NpcReview.unity";
        public const string DataPath="art-source/map-integration/exports/van-khe-thon/spatial.json";
        static Vector2 V(float[] p)=>new Vector2(p[0],p[1]);
        public static Map01SpatialData Load()
        {
            string raw=File.ReadAllText(Path.Combine(HuyenLoMapBuilder.RepositoryRoot,DataPath));
            var json=Newtonsoft.Json.Linq.JObject.Parse(raw);
            foreach(var p in (Newtonsoft.Json.Linq.JObject)json["sourceLocks"])
                if(HuyenLoMapBuilder.Digest(File.ReadAllBytes(Path.Combine(HuyenLoMapBuilder.RepositoryRoot,p.Key)))!=(string)p.Value)
                    throw new InvalidOperationException("Spatial dependency changed: "+p.Key);
            var d=JsonUtility.FromJson<Map01SpatialData>(raw);
            if(d.schema!="huyen-lo-map01-spatial-v1"||d.mapId!="mock_vankhe"||d.npcs.Length!=5||d.exits.Length!=2)
                throw new InvalidOperationException("Unexpected Map01 spatial contract");
            return d;
        }
        [MenuItem("Huyen Lo/Map Artwork/Build Map01 NPC Review (Phase02C)")]
        public static void Build()
        {
            var d=Load();HuyenLoMapPhysicsBuilder.BuildReview(SceneName,ScenePath);
            var scene=SceneManager.GetSceneByName(SceneName);
            var old=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="Spatial_Map01");if(old!=null)Object.DestroyImmediate(old);
            var root=new GameObject("Spatial_Map01");SceneManager.MoveGameObjectToScene(root,scene);
            var review=root.AddComponent<MapNpcSpatialReview>();
            review.rig=scene.GetRootGameObjects().Single(g=>g.name==HuyenLoMapPhysicsBuilder.RigRoot).GetComponent<MapPhysicsReviewRig>();
            var origin=review.rig.origin;
            Transform Anchor(string name,Vector2 local)
            {var go=new GameObject(name);go.transform.SetParent(root.transform,false);go.transform.position=origin+local;return go.transform;}
            review.spawn=Anchor(d.spawn.id,V(d.spawn.local));
            var original=EditorSceneManager.OpenPreviewScene("Assets/Gameplay/Scenes/CombatArena.unity");
            try
            {
                var arena=original.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<BambooProbeArena>(true)).Single();
                review.npcs=d.npcs.Select(p=>
                {
                    var id=(NpcId)Enum.Parse(typeof(NpcId),p.id);var template=arena.Npcs[(int)id];
                    var go=Object.Instantiate(template.view.gameObject);SceneManager.MoveGameObjectToScene(go,scene);
                    go.name=p.id+" — "+p.name;go.transform.SetParent(root.transform,false);go.transform.position=origin+V(p.local);go.SetActive(true);
                    var renderer=go.GetComponent<SpriteRenderer>();renderer.sprite=template.frames[0];
                    return new MapNpcSpatialReview.NpcEntry{id=id,surface=p.surface,sourceFeet=V(p.local),
                        presentation=new BambooProbeArena.Npc{label=template.label,view=renderer,frames=template.frames.ToArray()}};
                }).ToArray();
            }
            finally{EditorSceneManager.ClosePreviewScene(original);}
            var list=d.exits.Select(e=>new WorldInteractableAnchor{id=e.id,zoneId=d.mapId,kind=WorldInteractableKind.EdgeExit,
                displayName=e.id,anchor=Anchor(e.id,V(e.local)),destinationZoneId=e.destinationZoneId,destinationPos=V(e.destinationLocal),
                requiredLevel=e.requiredLevel,requiredQuestId=e.requiredQuestId,interactRange=e.interactRange}).ToList();
            list.Add(new WorldInteractableAnchor{id=d.safeAnchor.id,zoneId=d.mapId,kind=WorldInteractableKind.SafeAnchor,
                displayName="SafeAnchor Vân Khê",anchor=Anchor(d.safeAnchor.id,V(d.safeAnchor.local)),grantsSafeHeal=d.safeAnchor.grantsSafeHeal,interactRange=d.safeAnchor.interactRange});
            review.preparedAnchors=list.ToArray();
            review.preparedReturns=d.exits.Select(e=>new MapNpcSpatialReview.ReturnArrival{existingExitId=e.returnId,neighborZoneId=e.destinationZoneId,neighborTriggerLocal=V(e.returnTriggerLocal),map01ArrivalLocal=V(e.returnArrivalLocal)}).ToArray();
            // Deliberately no WorldInteractableSession/ZoneManager instance here:
            // these are prepared spatial records, not live portal/quest logic.
            if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new InvalidOperationException("Could not save owned NPC review");
            Selection.activeGameObject=root;
        }
        [MenuItem("Huyen Lo/Map Artwork/Open Map01 NPC Review (Phase02C)")]
        public static void Open()=>HuyenLoMapPhysicsBuilder.OpenIsolatedReview(SceneName,ScenePath);
    }
}
