using UnityEngine;

namespace HuyenLo.Probes
{
    // Source nameBS splash: three frames over six 30 Hz ticks, independent of damage resolution.
    public sealed class BambooProbeHitSplash : MonoBehaviour
    {
        private SpriteRenderer visual;
        private Sprite[] frames;
        private Vector2 anchor;
        private float hitAt = -100;
        private int facing;

        public static BambooProbeHitSplash Create(Transform owner, Sprite[] sprites, Material material)
        {
            var go = new GameObject("HitSplash");
            go.transform.SetParent(owner, false);
            var group = go.AddComponent<UnityEngine.Rendering.SortingGroup>();
            group.sortingOrder = 95; group.sortAtRoot = true; // NSO paints splashes after mobs, before local player.
            var splash = go.AddComponent<BambooProbeHitSplash>();
            splash.visual = go.AddComponent<SpriteRenderer>();
            splash.visual.sharedMaterial = material;
            splash.frames = sprites;
            return splash;
        }

        public void Sample(float now, float eventAt, Vector2 position, int direction)
        {
            if (eventAt != hitAt) { hitAt = eventAt; anchor = position; facing = direction; }
            int tick = Mathf.FloorToInt((now - hitAt) * 30);
            if (tick < 0 || tick >= 6 || frames == null || frames.Length != 3) { visual.sprite = null; return; }
            visual.sprite = frames[tick / 2];
            transform.position = anchor + new Vector2(facing * tick * 4f / 32, tick / 32f);
            transform.localScale = new Vector3(facing, 1, 1);
        }

        public void Clear() { hitAt = -100; visual.sprite = null; }
    }
}
