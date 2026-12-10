using System.Linq;
using HuyenLo.MapArtwork.Editor;
using HuyenLo.Probes;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace HuyenLo.MapArtwork.Tests
{
    public sealed class Map05V2ReviewTests
    {
        [Test] public void ReviewSourceKeepsProductionSelectionAndExplicitGeometry()
        {
            Assert.AreEqual("bach-van-nhai-approved-v2",GameplayMapAuthoring.FindSource("mock_bachvannhai").artworkVersion);
            var p=MapPhysicsData.Load(Map05V2ReviewBuilder.Folder+"physics.json");
            Assert.AreEqual(17280,p.width);Assert.AreEqual(4032,p.height);Assert.AreEqual(96,p.ppu);
            Assert.IsTrue(p.water==null||p.water.rect==null);Assert.AreEqual(16,p.solids.Length);
            Assert.AreEqual(33,p.oneWays.Length);Assert.IsTrue(p.oneWays.All(e=>!e.allowDropThrough));
        }
        [Test] public void OwnedReviewReusesOriginalInputMotorAndCameraWithoutCombatFixtures()
        {
            var s=EditorSceneManager.OpenPreviewScene(Map05V2ReviewBuilder.ScenePath);
            try
            {
                var components=s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).ToArray();
                var motor=components.OfType<BambooProbeMotor>().Single();ReviewInputActionRepair.ValidateBuiltPlayer(motor.gameObject);
                Assert.AreEqual(1,components.OfType<BambooProbeCamera>().Count());Assert.AreEqual(0,components.OfType<BambooProbeCombatSession>().Count());
                Assert.AreEqual(16,MapPhysicsData.Load(Map05V2ReviewBuilder.Folder+"physics.json").solids.Length);
            }
            finally{EditorSceneManager.ClosePreviewScene(s);}
        }
    }
}
