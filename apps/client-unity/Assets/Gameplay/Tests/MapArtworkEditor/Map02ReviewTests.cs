using System.Linq;
using HuyenLo.MapArtwork.Editor;
using HuyenLo.Probes.Presentation;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace HuyenLo.MapArtwork.Tests
{
    public sealed class Map02ReviewTests
    {
        [Test] public void AcademyUsesApprovedSourceAndReferenceActorsAreExplicit()
        {
            var source=Map02ReviewBuilder.Source;Assert.AreEqual("thanh-truc-vien-approved-v2",GameplayMapAuthoring.FindSource(source.zoneId).artworkVersion);
            var env=HuyenLoMapBuilder.LoadDocument(source.assembly);var reference=HuyenLoMapBuilder.LoadDocument(source.reference);
            Assert.AreEqual(6912,env.width);Assert.AreEqual(2016,env.height);Assert.IsEmpty(env.referenceActors);Assert.AreEqual(5,reference.referenceActors.Length);
            env.referenceActors=new[]{"invalid"};Assert.Throws<System.InvalidOperationException>(()=>env.Validate());
        }
        [Test] public void AcademyGeometryKeepsTwoIndependentLevelsWithoutWater()
        {
            var d=MapPhysicsData.Load(Map02ReviewBuilder.Source.physics);var scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var root=HuyenLoMapPhysicsBuilder.BuildPhysics(scene,d,Vector2.zero,"Map02TestPhysics");
                Assert.AreEqual(20,root.GetComponentsInChildren<Collider2D>(true).Length);Assert.AreEqual(10,root.GetComponentsInChildren<PlatformEffector2D>(true).Length);
                Assert.IsTrue(d.oneWays.All(p=>!p.allowDropThrough));Assert.IsTrue(d.water==null || d.water.rect==null);
                foreach(var id in new[]{"HV_COURSE_OVERLAP","HV_HALL_OVERLAP"})
                {
                    var up=d.samples.Single(p=>p.id==id+"_upper");var low=d.samples.Single(p=>p.id==id+"_lower");Assert.AreEqual(up.feet[0],low.feet[0]);Assert.Less(up.feet[1],low.feet[1]);
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
