using UnityEngine;

namespace HuyenLo.Probes
{
    public sealed class BambooProbeMobDefinition : ScriptableObject
    {
        public string id, displayName;
        public Sprite[] poses;
        public int[] idle, move, attack;
        public int reaction;
        public int level;
        public bool boss, dummy, projectile, flying;
        public Sprite[] rangedBodies = System.Array.Empty<Sprite>(), targetEffects = System.Array.Empty<Sprite>();
        public float visualScale = 1, effectOffsetX = -1.5f;
        public float sampleSeconds = .1f;
        public float idleSeconds = .5f;
        public Vector2 statusSize = new Vector2(1,1);
    }
}
