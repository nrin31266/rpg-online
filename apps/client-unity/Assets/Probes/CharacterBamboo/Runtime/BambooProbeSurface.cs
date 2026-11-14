using UnityEngine;

namespace HuyenLo.Probes
{
    public sealed class BambooProbeSurface : MonoBehaviour
    {
        [SerializeField] private bool allowDrop;
        [SerializeField] private bool water;
        public bool Water => water;
        [SerializeField, Range(.1f, 1)] private float runSpeedMultiplier = 1;
        public bool AllowDrop => allowDrop;
        public float RunSpeedMultiplier => runSpeedMultiplier;
    }
}
