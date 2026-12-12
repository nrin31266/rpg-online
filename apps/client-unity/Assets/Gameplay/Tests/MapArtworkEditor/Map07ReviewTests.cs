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
    public sealed class Map07ReviewTests
    {
        [Test] public void ProductionSelectsExactApprovedMap06AndKeepsReviewHistory()
        {
            Assert.AreEqual("co-an-cam-dia-approved-v2",GameplayMapAuthoring.FindSource("mock_coancamdia").artworkVersion);
            Assert.AreEqual("xich-nham-coc-approved-v2",GameplayMapAuthoring.FindSource("mock_xichnhamcoc").artworkVersion);
            Assert.AreEqual("bach-van-nhai-approved-v2",GameplayMapAuthoring.FindSource("mock_bachvannhai").artworkVersion);
            foreach(var folder in new[]{Map07ReviewBuilder.Folder,Map07HeightReviewBuilder.Folder})
            {
                var d=MapPhysicsData.Load(folder+"physics.json");Assert.AreEqual(18144,d.width);Assert.AreEqual(4032,d.height);Assert.AreEqual(96,d.ppu);Assert.AreEqual(13,d.solids.Length);Assert.AreEqual(folder==Map07ReviewBuilder.Folder?41:15,d.oneWays.Length);Assert.IsTrue(d.water==null||d.water.rect==null);Assert.IsTrue(d.oneWays.All(p=>!p.allowDropThrough));
            }
        }
        [TestCase(false)] [TestCase(true)]
        public void ReloadedOwnedSceneKeepsOriginalInputCameraAndNoGameplayFixture(bool height)
        {
            var scene=EditorSceneManager.OpenPreviewScene(height?Map07HeightReviewBuilder.ScenePath:Map07ReviewBuilder.ScenePath);
            try
            {
                var components=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).ToArray();Assert.IsFalse(components.Any(c=>c==null),"Missing script");
                var rig=components.OfType<MapPhysicsReviewRig>().Single();ReviewInputActionRepair.ValidateBuiltPlayer(rig.player.gameObject);
                Assert.AreEqual(1,components.OfType<BambooProbeInput>().Count());Assert.AreEqual(1,components.OfType<BambooProbeCamera>().Count());Assert.AreEqual(0,components.OfType<BambooProbeCombatSession>().Count());Assert.IsFalse(rig.overlay.activeSelf);Assert.AreEqual(5.625f,rig.output.orthographicSize,.001f);
                foreach(var c in components)
                {
                    var so=new SerializedObject(c);var p=so.GetIterator();while(p.Next(true))if(p.propertyType==SerializedPropertyType.ObjectReference&&p.objectReferenceValue==null)Assert.AreEqual(EntityId.None,p.objectReferenceEntityIdValue,c.name+":"+p.propertyPath);so.Dispose();
                }
                Assert.AreEqual(6,rig.routes.Length);Assert.AreEqual(189f,rig.cameraBounds.bounds.size.x,.001f);Assert.AreEqual(42f,rig.cameraBounds.bounds.size.y,.001f);
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
