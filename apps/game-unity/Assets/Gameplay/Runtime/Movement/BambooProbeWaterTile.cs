using UnityEngine;
using UnityEngine.Tilemaps;

namespace HuyenLo.Probes
{
    public sealed class BambooProbeWaterTile : Tile
    {
        public Sprite[] frames;
        public const float ArenaAnimationSpeed = 2f;

        public override bool GetTileAnimationData(Vector3Int position, ITilemap tilemap, ref TileAnimationData data)
        {
            if (frames == null || frames.Length < 2) return false;
            // Fixed source cadence must not consume the combat fixture's Unity Random state.
            data.animatedSprites = frames;
            data.animationSpeed = ArenaAnimationSpeed;
            data.animationStartTime = 0;
            return true;
        }

        public static void SyncAnimatedTilemaps(GameObject root)
        {
            if (root == null) return;
            foreach (var tilemap in root.GetComponentsInChildren<Tilemap>(true))
            {
                if (tilemap.name is "ShallowWater" or "BackgroundBamboo" or "SubmergedGround")
                    tilemap.animationFrameRate = ArenaAnimationSpeed;
            }
        }
    }
}
