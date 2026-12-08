using System.Linq;
using HuyenLo.MapArtwork.Editor;
using HuyenLo.Probes;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace HuyenLo.MapArtwork.Tests
{
    public sealed class Map04ReviewTests
    {
        [Test] public void SelectedSourceUsesApprovedModulesAndThreeIndependentOverlaps()
        {
            Assert.AreEqual("truc-anh-lam-approved-v2",GameplayMapAuthoring.FindSource("mock_trucanhlam").artworkVersion);
            var p=MapPhysicsData.Load(Map04ReviewBuilder.Folder+"physics.json");
            Assert.AreEqual(20160,p.width);Assert.AreEqual(2592,p.height);Assert.AreEqual(96,p.ppu);Assert.IsTrue(p.water==null||p.water.rect==null);
            Assert.AreEqual(31,p.solids.Length);
            Assert.AreEqual(6,p.samples.Count(s=>new[]{"OV_A_upper","OV_A_lower","OV_B_upper","OV_B_lower","OV_C_upper","OV_C_lower"}.Contains(s.id)));
            Assert.IsTrue(p.oneWays.Any(e=>e.optional&&e.sourceRequestedDropThrough));Assert.IsTrue(p.oneWays.All(e=>!e.allowDropThrough));
        }
        [Test] public void ProductionReplacementPreservesIdentityAndOtherMaps()
        {StringAssert.StartsWith("PASS",Map04IntegrationBuilder.VerifyIsolatedReplacement());}
        [Test] public void OwnedReviewReusesOriginalInputMotorAndCameraWithoutCombatFixtures()
        {
            var s=EditorSceneManager.OpenPreviewScene(Map04ReviewBuilder.ScenePath);
            try
            {
                var components=s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).ToArray();
                var motor=components.OfType<BambooProbeMotor>().Single();ReviewInputActionRepair.ValidateBuiltPlayer(motor.gameObject);
                Assert.AreEqual(1,components.OfType<BambooProbeCamera>().Count());Assert.AreEqual(0,components.OfType<BambooProbeCombatSession>().Count());
                Assert.Greater(components.OfType<Collider2D>().Count(),70);
            }
            finally{EditorSceneManager.ClosePreviewScene(s);}
        }
    }
}
