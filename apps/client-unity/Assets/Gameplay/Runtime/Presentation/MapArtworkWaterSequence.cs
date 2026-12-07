using UnityEngine;

namespace HuyenLo.Probes.Presentation
{
    /// <summary>Presentation-only frames exported by an approved map compositor.</summary>
    [DisallowMultipleComponent]
    public sealed class MapArtworkWaterSequence : MonoBehaviour
    {
        public Sprite[] frames = System.Array.Empty<Sprite>();
        public float frameSeconds = .24f;
        public bool animate = true;
        private SpriteRenderer view;
        private int shown = -1;

        public void ApplyFrame(int frame)
        {
            if (view == null) view = GetComponent<SpriteRenderer>();
            if (view == null || frames == null || frames.Length == 0) return;
            int index = ((frame % frames.Length) + frames.Length) % frames.Length;
            if (shown == index && view.sprite == frames[index]) return;
            view.sprite = frames[index];
            shown = index;
        }

        public void ShowAtTime(double seconds)
        {
            if (animate && frameSeconds > 0 && frames.Length > 0)
                ApplyFrame((int)(seconds / frameSeconds % frames.Length));
        }

        private void OnEnable() => ApplyFrame(0);
        private void Update() => ShowAtTime(Time.unscaledTimeAsDouble);
    }
}
