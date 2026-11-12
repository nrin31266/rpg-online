using UnityEngine;

namespace HuyenLo.Probes
{
    public sealed class BambooProbeMobDefinition : ScriptableObject
    {
        public string id, displayName;
        public Sprite[] poses;
        public int[] idle, move, attack;
        public int reaction;
        public float sampleSeconds = .1f;
    }
}
