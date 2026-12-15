using System;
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
    /// <summary>Map06 entry point, sharing approved builders and original actor bindings.</summary>
    public static class Map06IntegrationBuilder
    {
        static T Single<T>(Scene s) where T:Component=>s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).Single();
        static string Signature(GameObject g)=>string.Join("\n",g.GetComponentsInChildren<Component>(true).Select(c=>EditorJsonUtility.ToJson(c)));
        [MenuItem("Huyen Lo/Map Artwork/Integrate approved Map06 into CombatArena")]
        public static void Integrate()
        {
            var s=SceneManager.GetActiveScene();
            if(EditorApplication.isPlaying||EditorApplication.isCompiling||s.path!=GameplayMapAuthoring.ArenaPath||s.isDirty)
                throw new InvalidOperationException("Open clean CombatArena in Edit mode; never discard a working scene");
            SessionState.SetBool(Map05IntegrationFontGuard.Key,true);
            GameplayMapAuthoring.ReplaceConfiguredZone(s,ArenaMockZoneManager.XichNhamCocZoneId);
            if(!EditorSceneManager.SaveScene(s,GameplayMapAuthoring.ArenaPath))throw new InvalidOperationException("Could not save Map06 integration");
        }
        public static string VerifyIsolatedReplacement()
        {
            var s=EditorSceneManager.OpenPreviewScene(GameplayMapAuthoring.ArenaPath);
            try
            {
                var zones=Single<ArenaMockZoneManager>(s);var z=zones.FindZone(ArenaMockZoneManager.XichNhamCocZoneId);var root=z.mapRoot;
                var others=zones.Zones.Where(x=>x!=z).ToArray();var signatures=others.Select(x=>Signature(x.mapRoot)+Signature(x.spawnRoot)).ToArray();
                var cameras=s.GetRootGameObjects().Where(g=>g.name=="Main Camera"||g.name=="OwnerCamera").ToArray();var cameraSignatures=cameras.Select(Signature).ToArray();
                var actors=z.mobs.Select(m=>m.view).ToArray();var definitions=z.mobs.Select(m=>m.view.Definition).ToArray();var policies=z.mobs.Select(m=>m.level+"/"+m.spawnGroup+"/"+m.fixedAppearance+"/"+m.linhBien).ToArray();
                var world=Single<WorldInteractableSession>(s);var eligibility=world.Anchors.Select(a=>a.id+"/"+a.kind+"/"+a.requiredLevel+"/"+a.requiredQuestId+"/"+a.destinationZoneId).ToArray();
                for(int pass=0;pass<2;pass++)
                {
                    GameplayMapAuthoring.ReplaceConfiguredZone(s,ArenaMockZoneManager.XichNhamCocZoneId);
                    if(z.mapRoot!=root||z.mobs.Length!=112||!actors.SequenceEqual(z.mobs.Select(m=>m.view))||!definitions.SequenceEqual(z.mobs.Select(m=>m.view.Definition))||!policies.SequenceEqual(z.mobs.Select(m=>m.level+"/"+m.spawnGroup+"/"+m.fixedAppearance+"/"+m.linhBien)))throw new InvalidOperationException("Map06 actor/root identity or policy changed");
                    for(int i=0;i<others.Length;i++)if(signatures[i]!=Signature(others[i].mapRoot)+Signature(others[i].spawnRoot))throw new InvalidOperationException("Other map changed: "+others[i].zoneId);
                    for(int i=0;i<cameras.Length;i++)if(cameraSignatures[i]!=Signature(cameras[i]))throw new InvalidOperationException("Shared camera changed");
                    if(!eligibility.SequenceEqual(world.Anchors.Select(a=>a.id+"/"+a.kind+"/"+a.requiredLevel+"/"+a.requiredQuestId+"/"+a.destinationZoneId)))throw new InvalidOperationException("World eligibility changed");
                    if(root.GetComponentsInChildren<Collider2D>(true).Length!=40||root.GetComponentsInChildren<MapPhysicsReviewRig>(true).Length!=0||root.GetComponentsInChildren<BambooProbeMotor>(true).Length!=0||root.GetComponentsInChildren<Camera>(true).Length!=0)throw new InvalidOperationException("Unexpected review actor/physics in production root");
                }
                return "PASS two replacements;112 real actors/root and all other zone artwork,spawns,cameras and eligibility unchanged";
            }
            finally{EditorSceneManager.ClosePreviewScene(s);}
        }
    }
}
