using System;
using System.IO;
using System.Linq;
using HuyenLo.Probes;
using HuyenLo.Probes.Presentation;
using HuyenLo.Probes.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace HuyenLo.MapArtwork.Editor
{
    /// <summary>Map04 entry point; shared builders own all rendering and binding.</summary>
    public static class Map04IntegrationBuilder
    {
        static T Single<T>(Scene s) where T:Component=>s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).Single();
        static string Signature(GameObject g)=>string.Join("\n",g.GetComponentsInChildren<Component>(true).Select(c=>EditorJsonUtility.ToJson(c)));
        [MenuItem("Huyen Lo/Map Artwork/Integrate approved Map04 into CombatArena")]
        public static void Integrate()
        {
            var s=SceneManager.GetActiveScene();
            if(EditorApplication.isPlaying||EditorApplication.isCompiling||s.path!=GameplayMapAuthoring.ArenaPath||s.isDirty)
                throw new InvalidOperationException("Open clean CombatArena in Edit mode; no working scene is discarded");
            GameplayMapAuthoring.ReplaceConfiguredZone(s,ArenaMockZoneManager.TrucAnhLamZoneId);
            if(!EditorSceneManager.SaveScene(s,GameplayMapAuthoring.ArenaPath))throw new InvalidOperationException("Could not save Map04 integration");
        }
        public static string VerifyIsolatedReplacement()
        {
            var s=EditorSceneManager.OpenPreviewScene(GameplayMapAuthoring.ArenaPath);
            try
            {
                var manager=Single<ArenaMockZoneManager>(s);var z=manager.FindZone(ArenaMockZoneManager.TrucAnhLamZoneId);var root=z.mapRoot;
                var others=manager.Zones.Where(p=>p!=z).ToArray();var signatures=others.Select(p=>Signature(p.mapRoot)+Signature(p.spawnRoot)).ToArray();
                var cameras=s.GetRootGameObjects().Where(g=>g.name=="Main Camera"||g.name=="OwnerCamera").ToArray();var cameraSignatures=cameras.Select(Signature).ToArray();
                var views=z.mobs.Select(m=>m.view).ToArray();var definitions=z.mobs.Select(m=>m.view.Definition).ToArray();var levels=z.mobs.Select(m=>m.level).ToArray();var groups=z.mobs.Select(m=>m.spawnGroup).ToArray();
                var world=Single<WorldInteractableSession>(s);var policy=world.Anchors.Select(a=>a.id+"/"+a.kind+"/"+a.requiredLevel+"/"+a.requiredQuestId+"/"+a.destinationZoneId).ToArray();
                for(int pass=0;pass<2;pass++)
                {
                    GameplayMapAuthoring.ReplaceConfiguredZone(s,ArenaMockZoneManager.TrucAnhLamZoneId);
                    if(z.mapRoot!=root||z.mobs.Length!=24||!views.SequenceEqual(z.mobs.Select(m=>m.view))||!definitions.SequenceEqual(z.mobs.Select(m=>m.view.Definition))||!levels.SequenceEqual(z.mobs.Select(m=>m.level))||!groups.SequenceEqual(z.mobs.Select(m=>m.spawnGroup)))throw new InvalidOperationException("Actor/root identity changed");
                    for(int i=0;i<others.Length;i++)if(signatures[i]!=Signature(others[i].mapRoot)+Signature(others[i].spawnRoot))throw new InvalidOperationException("Other map changed: "+others[i].zoneId);
                    for(int i=0;i<cameras.Length;i++)if(cameraSignatures[i]!=Signature(cameras[i]))throw new InvalidOperationException("Shared camera changed");
                    if(!policy.SequenceEqual(world.Anchors.Select(a=>a.id+"/"+a.kind+"/"+a.requiredLevel+"/"+a.requiredQuestId+"/"+a.destinationZoneId)))throw new InvalidOperationException("Portal policy changed");
                    if(root.GetComponentsInChildren<Collider2D>(true).Length<80||root.GetComponentsInChildren<MapPhysicsReviewRig>(true).Length!=0)throw new InvalidOperationException("Unexpected physics/review fixture");
                }
                return "PASS: two isolated replacements; 24 real actor identities, all other zones and cameras preserved";
            }
            finally{EditorSceneManager.ClosePreviewScene(s);}
        }
    }
}
