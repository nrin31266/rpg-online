using System.Linq;
using HuyenLo.MapArtwork.Editor;
using HuyenLo.Probes;
using HuyenLo.Probes.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace HuyenLo.MapArtwork.Tests
{
    public sealed class Map07HeightV2ReviewTests
    {
        [Test] public void ProductionSelectsExactApprovedMap06AndKeepsReviewHistory()
        {
            Assert.AreEqual("co-an-cam-dia-approved-v2",GameplayMapAuthoring.FindSource("mock_coancamdia").artworkVersion);
            Assert.AreEqual("xich-nham-coc-approved-v2",GameplayMapAuthoring.FindSource("mock_xichnhamcoc").artworkVersion);
            Assert.AreEqual("bach-van-nhai-approved-v2",GameplayMapAuthoring.FindSource("mock_bachvannhai").artworkVersion);
            var d=MapPhysicsData.Load(Map07HeightV2ReviewBuilder.Folder+"physics.json");Assert.AreEqual(18144,d.width);Assert.AreEqual(4032,d.height);Assert.AreEqual(96,d.ppu);Assert.AreEqual(16,d.solids.Length);Assert.AreEqual(20,d.oneWays.Length);Assert.IsTrue(d.oneWays.All(p=>!p.allowDropThrough));

        }
        [Test]
        public void ReloadedOwnedSceneKeepsOriginalInputCameraAndNoGameplayFixture()
        {
            var scene=EditorSceneManager.OpenPreviewScene(Map07HeightV2ReviewBuilder.ScenePath);
            try
            {
                Assert.AreEqual(1,scene.GetRootGameObjects().Count(g=>g.name=="REVIEW_ONLY_Boss141_StaticVisual_NoAI_NoCombat"),"Rebuild must not accumulate Boss proxies");
                var components=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).ToArray();Assert.IsFalse(components.Any(c=>c==null),"Missing script");
                var rig=components.OfType<MapPhysicsReviewRig>().Single();ReviewInputActionRepair.ValidateBuiltPlayer(rig.player.gameObject);
                var visualSettings=new SerializedObject(components.OfType<BambooProbeVisual>().Single());Assert.IsNotNull(visualSettings.FindProperty("weaponHand").objectReferenceValue);Assert.IsNotNull(visualSettings.FindProperty("actionWeapon").objectReferenceValue);
                Assert.AreEqual(1,components.OfType<BambooProbeInput>().Count());Assert.AreEqual(1,components.OfType<BambooProbeCamera>().Count());Assert.AreEqual(0,components.OfType<BambooProbeCombatSession>().Count());Assert.IsFalse(rig.overlay.activeSelf);Assert.AreEqual(5.625f,rig.output.orthographicSize,.001f);
                foreach(var c in components)
                {
                    var so=new SerializedObject(c);var p=so.GetIterator();while(p.Next(true))if(p.propertyType==SerializedPropertyType.ObjectReference&&p.objectReferenceValue==null)Assert.AreEqual(EntityId.None,p.objectReferenceEntityIdValue,c.name+":"+p.propertyPath);so.Dispose();
                }
                Assert.IsTrue(components.OfType<BambooProbeSkillPreview>().Single().HideLegacyBar);Assert.AreEqual(6,rig.routes.Length);Assert.AreEqual(189f,rig.cameraBounds.bounds.size.x,.001f);Assert.AreEqual(42f,rig.cameraBounds.bounds.size.y,.001f);
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
