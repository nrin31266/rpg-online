using System;
using System.Linq;
using HuyenLo.MapArtwork.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace HuyenLo.MapArtwork.Tests
{
    public sealed class MapArtworkTests
    {
        [Test] public void PixelOriginAndRootTranslationAreExact()
        {
            var d = HuyenLoMapBuilder.LoadDocument();
            Assert.AreEqual(new Vector3(0, 18, 0), d.PixelPoint(0, 0, Vector3.zero));
            Assert.AreEqual(new Vector3(63, 0, 0), d.PixelPoint(6048, 1728, Vector3.zero));
            Assert.AreEqual(new Vector3(323.0625f, 15.25f, 0), d.PixelPoint(2214, 936, new Vector3(300, 7, 0)));
        }

        [Test] public void TopDownAnchorBecomesBottomUpUnityPivot()
        {
            Assert.AreEqual(new Vector2(.5f, 0), ArtworkDocument.PivotFromTopAnchor(216, 288, 432, 288));
            Assert.AreEqual(new Vector2(0, 1), ArtworkDocument.PivotFromTopAnchor(0, 0, 72, 72));
        }

        [Test] public void InvalidOrderOrMissingFrameFailsBeforeBuilding()
        {
            var d = HuyenLoMapBuilder.LoadDocument();
            d.commands[1].order = 100;
            Assert.Throws<InvalidOperationException>(() => d.Validate());
            d = HuyenLoMapBuilder.LoadDocument();
            d.commands.First(c => c.frameAssets.Length > 0).frameAssets[0] = "missing";
            Assert.Throws<InvalidOperationException>(() => d.Validate());
        }

        [Test] public void ImportsKeepNativePixelsAndTopLeftPivot()
        {
            var d = HuyenLoMapBuilder.LoadDocument();
            foreach (var a in d.assets)
            {
                var p = HuyenLoMapBuilder.ImportPath(a);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                var importer = (TextureImporter)AssetImporter.GetAtPath(p);
                Assert.NotNull(sprite, p);
                Assert.AreEqual(96, sprite.pixelsPerUnit);
                Assert.AreEqual(new Vector2(0, a.height), sprite.pivot);
                Assert.AreEqual(new Vector2(a.width, a.height), sprite.rect.size);
                Assert.AreEqual(FilterMode.Point, importer.filterMode);
                Assert.IsFalse(importer.mipmapEnabled);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);
                Assert.AreEqual(a.sha256, HuyenLoMapBuilder.Digest(System.IO.File.ReadAllBytes(p)));
            }
        }

        [Test] public void BuilderRebuildIsIdempotentAndContainsNoGameplay()
        {
            var d = HuyenLoMapBuilder.LoadDocument();
            var sprites = d.assets.ToDictionary(a => a.id, a => AssetDatabase.LoadAssetAtPath<Sprite>(HuyenLoMapBuilder.ImportPath(a)));
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var first = HuyenLoMapBuilder.BuildIntoScene(scene, d, sprites, new Vector3(700, 0));
                var count = first.GetComponentsInChildren<Transform>().Length;
                var second = HuyenLoMapBuilder.BuildIntoScene(scene, d, sprites, new Vector3(700, 0));
                Assert.AreEqual(1, scene.GetRootGameObjects().Length);
                Assert.AreEqual(count, second.GetComponentsInChildren<Transform>().Length);
                Assert.Less(count, d.commands.Length / 2, "Do not allocate one GameObject per soil tile");
                Assert.IsEmpty(second.GetComponentsInChildren<Collider2D>());
                Assert.IsEmpty(second.GetComponentsInChildren<Rigidbody2D>());
                Assert.Greater(second.GetComponentsInChildren<Tilemap>().Length, 0);
                var animation = second.GetComponentInChildren<HuyenLo.Probes.Presentation.MapArtworkWaterSequence>();
                Assert.NotNull(animation);
                animation.ApplyFrame(3);
                Assert.AreSame(animation.frames[3], animation.GetComponent<SpriteRenderer>().sprite);
                animation.ApplyFrame(4);
                Assert.AreSame(animation.frames[0], animation.GetComponent<SpriteRenderer>().sprite);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
