using Unity.Cinemachine;
using UnityEngine;

namespace HuyenLo.Probes
{
    // Run before CinemachineBrain: smooths forward look-ahead without snapping on quick direction taps.
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(CinemachineCamera), typeof(CinemachinePositionComposer))]
    public sealed class BambooProbeCamera : MonoBehaviour
    {
        [SerializeField] private BambooProbeMotor owner;
        [SerializeField] private Camera outputCamera;
        [SerializeField] private float lookAheadHoldDelay = 0.18f;
        [SerializeField] private float lookAheadSmoothTime = 0.20f;
        [SerializeField] private float viewportDivisor = 3.6f;

        private CinemachinePositionComposer composer;
        private int confirmedFacing = 1;
        private float facingHoldTime;
        private float currentOffsetX;
        private float offsetVelocity;
        private bool initialized;

        private void Awake()
        {
            composer = GetComponent<CinemachinePositionComposer>();
        }

        private void LateUpdate()
        {
            if (owner == null || outputCamera == null || composer == null) return;
            float span = outputCamera.orthographicSize * outputCamera.aspect / Mathf.Max(1f, viewportDivisor);

            if (!initialized)
            {
                initialized = true;
                confirmedFacing = owner.Facing >= 0 ? 1 : -1;
                currentOffsetX = confirmedFacing * span;
                composer.TargetOffset.x = currentOffsetX;
                return;
            }

            if (Mathf.Abs(owner.Velocity.x) > 0.35f && (owner.Velocity.x > 0f ? 1 : -1) == owner.Facing)
            {
                facingHoldTime += Time.deltaTime;
                if (facingHoldTime >= lookAheadHoldDelay)
                    confirmedFacing = owner.Facing;
            }
            else
            {
                facingHoldTime = 0f;
            }

            float targetOffsetX = confirmedFacing * span;
            currentOffsetX = Mathf.SmoothDamp(currentOffsetX, targetOffsetX, ref offsetVelocity, lookAheadSmoothTime, Mathf.Infinity, Time.deltaTime);
            composer.TargetOffset.x = currentOffsetX;
        }
    }
}
