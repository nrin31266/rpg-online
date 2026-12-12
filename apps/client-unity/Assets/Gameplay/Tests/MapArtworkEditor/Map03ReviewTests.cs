using System.Linq;
using HuyenLo.MapArtwork.Editor;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace HuyenLo.MapArtwork.Tests
{
    public sealed class Map03ReviewTests
    {
        [Test] public void PreviewKeepsApprovedSourceIndependentAndBothOverlapFloors()
        {
            var d=MapPhysicsData.Load(Map03ReviewBuilder.Folder+"physics.json");
            Assert.AreEqual(13248,d.width);Assert.AreEqual(2016,d.height);Assert.AreEqual(96,d.ppu);
            Assert.AreEqual("suong-hoa-nguyen-approved-v2",GameplayMapAuthoring.FindSource("mock_suonghoa").artworkVersion);
            foreach(var id in new[]{"OV_A","OV_B"})
            {
                var up=d.samples.Single(p=>p.id==id+"_upper");var low=d.samples.Single(p=>p.id==id+"_lower");Assert.AreEqual(288,low.feet[1]-up.feet[1]);
            }
            var env=HuyenLoMapBuilder.LoadDocument(Map03ReviewBuilder.Folder+"assembly.json");
            Assert.AreEqual(4,env.frameCount);Assert.AreEqual(0,env.referenceActors.Length);
        }
        [Test] public void CoplanarUnionRetainsEverySourceSurfaceWithoutExtendingItsFootprint()
        {
            var d=MapPhysicsData.Load(Map03ReviewBuilder.Folder+"physics.json");var resolved=d.ResolvedOneWays();
            Assert.AreEqual(14,d.oneWays.Length);Assert.AreEqual(12,resolved.Length);Assert.IsTrue(d.mergeCoplanarOneWays);
            for(int x=0;x<d.width;x++)
            {
                var source=d.oneWays.Where(p=>p.x0<=x&&p.x1>x).Select(p=>p.y+":"+p.thicknessPx).OrderBy(p=>p).ToArray();
                var compiled=resolved.Where(p=>p.x0<=x&&p.x1>x).Select(p=>p.y+":"+p.thicknessPx).OrderBy(p=>p).ToArray();
                CollectionAssert.AreEqual(source,compiled,"Changed geometric union at native X="+x);
            }
            Assert.IsFalse(MapPhysicsData.Load("art-source/map-integration/exports/van-khe-thon/physics.json").mergeCoplanarOneWays,"Map01 compilation must remain unchanged");
        }
        [Test] public void EveryHeightColliderAlignsWithExportedSurface()
        {
            var d=MapPhysicsData.Load(Map03ReviewBuilder.Folder+"physics.json");var scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var root=HuyenLoMapPhysicsBuilder.BuildPhysics(scene,d,Vector2.zero,"HeightGeometry");
                foreach(var s in d.solids)
                {var box=root.transform.Find(s.id).GetComponent<BoxCollider2D>();Assert.AreEqual(d.Center(s.rect,Vector2.zero),(Vector2)box.transform.position);Assert.AreEqual(d.Size(s.rect),box.size);}
                foreach(var s in d.ResolvedOneWays())
                {var box=root.transform.Find(s.id).GetComponent<BoxCollider2D>();Assert.AreEqual((2016-s.y)/96f,box.bounds.max.y,.0001f);Assert.IsTrue(box.usedByEffector);}
                Assert.AreEqual(28,root.GetComponentsInChildren<Collider2D>(true).Length);
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
