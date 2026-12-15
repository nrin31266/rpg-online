using System;
using System.Linq;
using HuyenLo.MapArtwork.Editor;
using HuyenLo.Probes;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Presentation;
using HuyenLo.Probes.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HuyenLo.MapArtwork.Tests
{
    public sealed class GameplayMapAuthoringTests
    {
        static T Single<T>(Scene scene) where T:Component=>scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).Single();
        static string Signature(GameObject root)=>string.Join("\n",root.GetComponentsInChildren<Component>(true).Select(c=>EditorJsonUtility.ToJson(c)));
        [Test] public void OnlyAllEightMapsUseApprovedModules()
        {
            var source=GameplayMapAuthoring.FindSource("mock_vankhe");Assert.NotNull(source);
            Assert.AreEqual("van-khe-thon-approved-v2",source.artworkVersion);
            foreach(var id in new[]{"zone_sandbox"})Assert.IsNull(GameplayMapAuthoring.FindSource(id),id);
            Assert.AreEqual("thanh-truc-vien-approved-v2",GameplayMapAuthoring.FindSource("mock_thanhtrucvien").artworkVersion);
            Assert.AreEqual("suong-hoa-nguyen-approved-v2",GameplayMapAuthoring.FindSource("mock_suonghoa").artworkVersion);
            Assert.AreEqual("truc-anh-lam-approved-v2",GameplayMapAuthoring.FindSource("mock_trucanhlam").artworkVersion);
            Assert.AreEqual("bach-van-nhai-approved-v2",GameplayMapAuthoring.FindSource("mock_bachvannhai").artworkVersion);
            Assert.AreEqual("xich-nham-coc-approved-v2",GameplayMapAuthoring.FindSource("mock_xichnhamcoc").artworkVersion);
            Assert.AreEqual("co-an-cam-dia-approved-v2",GameplayMapAuthoring.FindSource("mock_coancamdia").artworkVersion);
            Assert.AreEqual("luan-vo-dai-approved-v1",GameplayMapAuthoring.FindSource("mock_luanvodai").artworkVersion);
            Assert.AreEqual(8,GameplayMapAuthoring.LoadSources().zones.Length);
        }
        [Test] public void AcademyReplacementPreservesRealActorsPoliciesAndOtherMaps()
        {
            var scene=EditorSceneManager.OpenPreviewScene(GameplayMapAuthoring.ArenaPath);
            try
            {
                var manager=Single<ArenaMockZoneManager>(scene);var zone=manager.FindZone("mock_thanhtrucvien");var root=zone.mapRoot;
                var others=manager.Zones.Where(z=>z!=zone).ToArray();var before=others.Select(z=>Signature(z.mapRoot)+Signature(z.spawnRoot)).ToArray();
                var actors=zone.mobs.Select(m=>m.view).ToArray();var definitions=actors.Select(v=>v.Definition).ToArray();
                var npcs=Single<BambooProbeArena>(scene).Npcs.Select(n=>n.view).ToArray();
                var world=Single<WorldInteractableSession>(scene);
                var policies=world.Anchors.Select(a=>new{a.id,a.kind,a.requiredLevel,a.requiredQuestId,a.destinationZoneId}).ToArray();
                for(int run=0;run<2;run++)
                {
                    GameplayMapAuthoring.ReplaceConfiguredZone(scene,"mock_thanhtrucvien");
                    Assert.AreSame(root,zone.mapRoot);Assert.AreEqual(5,zone.mobs.Length);Assert.AreEqual(2,zone.npcPlacements.Length);
                    CollectionAssert.AreEqual(actors,zone.mobs.Select(m=>m.view));CollectionAssert.AreEqual(definitions,zone.mobs.Select(m=>m.view.Definition));
                    CollectionAssert.AreEqual(npcs,Single<BambooProbeArena>(scene).Npcs.Select(n=>n.view));
                    CollectionAssert.AreEqual(policies,world.Anchors.Select(a=>new{a.id,a.kind,a.requiredLevel,a.requiredQuestId,a.destinationZoneId}));
                    for(int i=0;i<others.Length;i++)Assert.AreEqual(before[i],Signature(others[i].mapRoot)+Signature(others[i].spawnRoot),others[i].zoneId);
                    var data=GameplayMapAuthoring.LoadSpatial(GameplayMapAuthoring.FindSource(zone.zoneId));
                    foreach(var binding in data.mobs)
                    {
                        var mob=zone.mobs[binding.slot];Assert.AreEqual(new Vector2(binding.local[0],binding.local[1]),mob.home);
                        Assert.AreEqual(binding.legacySpawnGroup,mob.spawnGroup);Assert.AreEqual(binding.expectedDefinitionId,mob.view.Definition.id);
                        Assert.AreEqual("Placement_"+binding.placementGroup,mob.view.transform.parent.name);
                    }
                    Assert.AreEqual(30,root.GetComponentsInChildren<Collider2D>(true).Length);
                    Assert.IsEmpty(root.GetComponentsInChildren<MapPhysicsReviewRig>(true));Assert.IsEmpty(root.GetComponentsInChildren<MapNpcSpatialReview>(true));
                    Assert.IsEmpty(root.GetComponentsInChildren<Camera>(true));Assert.IsEmpty(root.GetComponentsInChildren<BambooProbeMotor>(true));
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test] public void ReplacementKeepsZoneRootOtherMapsAndRealNpcObjectsAndIsRepeatable()
        {
            var scene=EditorSceneManager.OpenPreviewScene(GameplayMapAuthoring.ArenaPath);
            try
            {
                var manager=Single<ArenaMockZoneManager>(scene);var zone=manager.FindZone("mock_vankhe");var root=zone.mapRoot;
                var others=manager.Zones.Where(z=>z.zoneId!="mock_vankhe").ToArray();var before=others.Select(z=>Signature(z.mapRoot)+Signature(z.spawnRoot)).ToArray();
                var arena=Single<BambooProbeArena>(scene);var actors=arena.Npcs.Select(n=>n.view).ToArray();
                var session=Single<WorldInteractableSession>(scene);
                var policies=session.Anchors.Select(a=>new{a.id,a.kind,a.requiredLevel,a.requiredQuestId,a.destinationZoneId}).ToArray();
                for(int run=0;run<2;run++)
                {
                    GameplayMapAuthoring.ReplaceMap01(scene);
                    Assert.AreSame(root,zone.mapRoot);Assert.AreEqual("MapRoot_MockVanKhe",root.name);
                    Assert.AreEqual(new Vector2(32.25f,6.75f),zone.defaultEntryPos);Assert.AreEqual(0,zone.mobs.Length);Assert.AreEqual(5,zone.npcPlacements.Length);
                    CollectionAssert.AreEqual(actors,arena.Npcs.Select(n=>n.view));
                    CollectionAssert.AreEqual(policies,session.Anchors.Select(a=>new{a.id,a.kind,a.requiredLevel,a.requiredQuestId,a.destinationZoneId}));
                    for(int i=0;i<others.Length;i++)Assert.AreEqual(before[i],Signature(others[i].mapRoot)+Signature(others[i].spawnRoot),others[i].zoneId);
                    Assert.AreEqual(31,root.GetComponentsInChildren<Collider2D>(true).Length);
                    Assert.IsEmpty(root.GetComponentsInChildren<MapPhysicsReviewRig>(true));Assert.IsEmpty(root.GetComponentsInChildren<MapNpcSpatialReview>(true));
                    Assert.IsEmpty(root.GetComponentsInChildren<Camera>(true));Assert.IsEmpty(root.GetComponentsInChildren<BambooProbeMotor>(true));
                    Assert.IsTrue(root.GetComponentsInChildren<Renderer>(true).All(r=>r.gameObject.layer==0));
                    Assert.AreEqual(1,root.GetComponentsInChildren<MapArtworkWaterSequence>(true).Length);
                    var data=GameplayMapAuthoring.LoadSpatial(GameplayMapAuthoring.FindSource("mock_vankhe"));
                    foreach(var n in data.npcs)
                    {
                        var id=(NpcId)Enum.Parse(typeof(NpcId),n.id);
                        Assert.AreEqual(new Vector2(n.local[0],n.local[1]),zone.npcPlacements.Single(p=>p.npcId==id).position);
                    }
                    foreach(var e in data.exits)
                    {
                        var forward=session.Anchors.Single(a=>a.id==e.id);var back=session.Anchors.Single(a=>a.id==e.returnId);
                        Assert.AreEqual(new Vector2(e.local[0],e.local[1]),(Vector2)forward.anchor.position);
                        Assert.AreEqual(new Vector2(e.returnArrivalLocal[0],e.returnArrivalLocal[1]),back.destinationPos);
                    }
                    Assert.AreEqual(1,scene.GetRootGameObjects().Count(g=>g.name=="MapRoot_MockVanKhe"));
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }

        [Test] public void CombatMapsKeepPureNonOverlappingSpeciesSectorsAndMinimumPackSpacing()
        {
            var scene = EditorSceneManager.OpenPreviewScene(GameplayMapAuthoring.ArenaPath);
            try
            {
                var manager = Single<ArenaMockZoneManager>(scene);
                string[] combatZones =
                {
                    ArenaMockZoneManager.SuongHoaZoneId,
                    ArenaMockZoneManager.TrucAnhLamZoneId,
                    ArenaMockZoneManager.BachVanNhaiZoneId,
                    ArenaMockZoneManager.XichNhamCocZoneId,
                    ArenaMockZoneManager.CoAnCamDiaZoneId
                };
                foreach (string zoneId in combatZones)
                {
                    var zone = manager.FindZone(zoneId);
                    Assert.IsNotNull(zone, zoneId);
                    var speciesBands = zone.mobs
                        .Where(m => m.view != null && m.view.Definition != null)
                        .GroupBy(m => m.view.Definition.id)
                        .Select(g => (
                            species: g.Key,
                            minX: g.Min(m => Mathf.Min(m.walkX.x, m.home.x)),
                            maxX: g.Max(m => Mathf.Max(m.walkX.y, m.home.x))
                        ))
                        .OrderBy(b => b.minX)
                        .ToArray();

                    for (int i = 0; i < speciesBands.Length - 1; i++)
                    {
                        var cur = speciesBands[i];
                        var next = speciesBands[i + 1];
                        Assert.Less(cur.maxX, next.minX,
                            $"{zoneId}: species {cur.species} [{cur.minX:F2}..{cur.maxX:F2}] overlaps {next.species} [{next.minX:F2}..{next.maxX:F2}]");
                    }

                    foreach (var pack in zone.mobs.GroupBy(m => m.spawnGroup))
                    {
                        var sortedX = pack.Select(m => m.home.x).OrderBy(x => x).ToArray();
                        for (int i = 0; i < sortedX.Length - 1; i++)
                            Assert.GreaterOrEqual(sortedX[i + 1] - sortedX[i], 0.9f,
                                $"{zoneId} pack {pack.Key} mobs too crowded ({sortedX[i]:F2} vs {sortedX[i + 1]:F2})");
                    }
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
