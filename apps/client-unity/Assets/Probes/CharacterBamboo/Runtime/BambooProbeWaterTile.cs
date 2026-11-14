using UnityEngine;
using UnityEngine.Tilemaps;

namespace HuyenLo.Probes
{
    public sealed class BambooProbeWaterTile : Tile
    {
        public Sprite[] frames;

        public override bool GetTileAnimationData(Vector3Int position, ITilemap tilemap, ref TileAnimationData data)
        {
            if (frames == null || frames.Length < 2) return false;
            // Fixed source cadence must not consume the combat fixture's Unity Random state.
            data.animatedSprites = frames;
            data.animationSpeed = 1;
            data.animationStartTime = 0;
            return true;
        }
    }
}
