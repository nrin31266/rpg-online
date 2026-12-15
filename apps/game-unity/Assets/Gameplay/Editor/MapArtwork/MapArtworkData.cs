using System;
using UnityEngine;

namespace HuyenLo.MapArtwork.Editor
{
    [Serializable] public sealed class ArtworkInput { public string path, sha256; }
    [Serializable] public sealed class ArtworkAsset
    {
        public string id, path, sha256;
        public int width, height;
        public string[] sourcePaths;
    }

    [Serializable] public sealed class ArtworkCommand
    {
        public int order, x, y, width, height, operation;
        public string asset, passName;
        public int[] anchorPx, crop;
        public float[] pivot, scale;
        public bool mirrorX;
        public string[] frameAssets;
    }

    [Serializable] public sealed class ArtworkDocument
    {
        public string schema, adapter, mapId, targetRoot, artworkVersion, role;
        public int width, height, ppu, gridPx, frameCount;
        public float frameSeconds;
        public ArtworkAsset[] assets;
        public ArtworkCommand[] commands;
        public ArtworkInput[] locks;
        public bool referenceEqualsEnvironment;
        public string[] referenceActors;

        public void Validate()
        {
            if (schema != "huyen-lo-resolved-artwork-v1" || string.IsNullOrEmpty(mapId) ||
                gridPx != 72 || width <= 0 || height <= 0 || width % gridPx != 0 || height % gridPx != 0 || ppu != 96 ||
                referenceActors == null || (referenceActors.Length != 0 && role != "approved_reference") || locks == null || locks.Length == 0)
                throw new InvalidOperationException("Unexpected approved artwork contract");
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var a in assets)
                if (!ids.Add(a.id) || a.width <= 0 || a.height <= 0)
                    throw new InvalidOperationException("Invalid/duplicate asset " + a.id);
            for (int i = 0; i < commands.Length; i++)
            {
                var c = commands[i];
                if (c.order != i || !ids.Contains(c.asset) || c.width <= 0 || c.height <= 0 ||
                    c.x < 0 || c.y < 0 || c.x + c.width > width || c.y + c.height > height ||
                    c.pivot.Length != 2 || c.pivot[0] != 0 || c.pivot[1] != 1)
                    throw new InvalidOperationException("Invalid artwork command " + i);
                foreach (string id in c.frameAssets)
                    if (!ids.Contains(id)) throw new InvalidOperationException("Missing animation asset " + id);
                if (c.frameAssets.Length != 0 && c.frameAssets.Length != frameCount)
                    throw new InvalidOperationException("Wrong water frame count");
            }
        }

        public Vector3 PixelPoint(float x, float y, Vector3 rootOffset)
            => rootOffset + new Vector3(x / ppu, (height - y) / ppu, 0);

        public static Vector2 PivotFromTopAnchor(float ax, float ay, float w, float h)
            => new Vector2(ax / w, 1 - ay / h);
    }
}
