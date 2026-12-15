using System.Linq;
using HuyenLo.MapArtwork.Editor;
using HuyenLo.Probes;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HuyenLo.MapArtwork.Tests
{
    public sealed class MapPhysicsTests
    {
        [Test] public void SourceConversionAndBridgeHeightsAlignExactly()
        {
            var d=MapPhysicsData.Load();var origin=new Vector2(300,0);
            var deck=d.solids.Single(p=>p.id=="bridge_deck");
            Assert.AreEqual(new Vector2(339.75f,5.78125f),d.Center(deck.rect,origin));
            Assert.AreEqual(new Vector2(4.5f,.4375f),d.Size(deck.rect));
            Assert.AreEqual(new Vector2(339.75f,4.125f),d.Center(d.water.rect,origin));
            Assert.AreEqual(3.75f,d.Point(3816,1368,origin).y);
        }
        [Test] public void GeometryIsIdempotentAndNeverIncludesUpperSoilBodies()
        {
            var scene=EditorSceneManager.NewPreviewScene();var d=MapPhysicsData.Load();
            try
            {
                var root=HuyenLoMapPhysicsBuilder.BuildPhysics(scene,d,new Vector2(300,0));
                Assert.AreEqual(25,root.GetComponentsInChildren<Collider2D>(true).Length);
                root=HuyenLoMapPhysicsBuilder.BuildPhysics(scene,d,new Vector2(300,0));
                Assert.AreEqual(1,scene.GetRootGameObjects().Length);
                Assert.AreEqual(25,root.GetComponentsInChildren<Collider2D>(true).Length);
                Assert.AreEqual(5,root.GetComponentsInChildren<PlatformEffector2D>(true).Length);
                foreach(var edge in d.oneWays)
                {
                    var collider=root.transform.Find(edge.id).GetComponent<BoxCollider2D>();
                    Assert.IsTrue(collider.usedByEffector);Assert.IsFalse(edge.allowDropThrough);
                    Assert.AreEqual(d.Point(0,edge.y,Vector2.zero).y,collider.bounds.max.y,.0001f);
                }
                foreach(var x in new[]{322.5f,356.25f})
                {
                    var floors=root.GetComponentsInChildren<BoxCollider2D>().Where(c=>!c.isTrigger&&c.bounds.min.x<x&&c.bounds.max.x>x).ToArray();
                    Assert.GreaterOrEqual(floors.Length,2,"Both upper and lower source surfaces must exist");
                }
                Assert.IsFalse(root.GetComponentsInChildren<BoxCollider2D>().Any(c=>c.gameObject.name.Contains("upper_body")));
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test] public void WaterAndCameraAreTriggersButDeckAndBedAreSolid()
        {
            var scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var root=HuyenLoMapPhysicsBuilder.BuildPhysics(scene,MapPhysicsData.Load(),new Vector2(300,0));
                var water=root.transform.Find("stream_water").GetComponent<BoxCollider2D>();
                Assert.IsTrue(water.isTrigger);Assert.IsTrue(water.GetComponent<BambooProbeSurface>().Water);
                Assert.AreEqual(.5f,water.GetComponent<BambooProbeSurface>().RunSpeedMultiplier);
                Assert.IsFalse(root.transform.Find("bridge_deck").GetComponent<Collider2D>().isTrigger);
                Assert.IsFalse(root.transform.Find("stream_bed").GetComponent<Collider2D>().usedByEffector);
                var bounds=root.transform.Find("CameraBounds").GetComponent<PolygonCollider2D>();
                Assert.IsTrue(bounds.isTrigger);Assert.AreEqual(new Vector2(63,18),(Vector2)bounds.bounds.size);
                Assert.IsNull(bounds.GetComponent<BambooProbeSurface>());
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        [Test] public void EnclosedStreamIsExplicitlyReported_NotMistakenForReachableWater()
        {
            var d=MapPhysicsData.Load();var deck=d.solids.Single(p=>p.id=="bridge_deck").rect;
            var left=d.solids.Single(p=>p.id=="center").rect;var right=d.solids.Single(p=>p.id=="bridge_east_landing").rect;
            Assert.AreEqual(left[0]+left[2],deck[0]);Assert.AreEqual(deck[0]+deck[2],right[0]);
            Assert.LessOrEqual(left[1],deck[1]);Assert.LessOrEqual(right[1],deck[1]);
            Assert.Greater(left[1]+left[3],d.water.rect[1]+d.water.rect[3]);
            Assert.Greater(right[1]+right[3],d.water.rect[1]+d.water.rect[3]);
            TestContext.WriteLine("SOURCE LIMITATION: solid deck + full-height banks enclose the stream; dry entry/exit is NOT certified.");
        }
    }
}
