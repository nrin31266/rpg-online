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
        [SerializeField] private float lookAheadHoldDelay = 0.14f;
        [SerializeField] private float lookAheadSmoothTime = 0.16f;
        [SerializeField] private float viewportDivisor = 3.6f;

        private CinemachinePositionComposer composer;
        private int confirmedFacing = 1;
        private float facingHoldTime;
        private float currentOffsetX;
        private float offsetVelocity;
        private Vector2 lastOwnerPosition;
        private bool initialized;

        private void Awake()
        {
            composer = GetComponent<CinemachinePositionComposer>();
        }

        private void LateUpdate()
        {
            if (owner == null || outputCamera == null || composer == null) return;
            float span = outputCamera.orthographicSize * outputCamera.aspect / Mathf.Max(1f, viewportDivisor);

            if (!initialized || Vector2.Distance(owner.Position, lastOwnerPosition) > 4f)
            {
                initialized = true;
                lastOwnerPosition = owner.Position;
                confirmedFacing = owner.Facing >= 0 ? 1 : -1;
                currentOffsetX = confirmedFacing * span;
                offsetVelocity = 0f;
                facingHoldTime = 0f;
                composer.TargetOffset.x = currentOffsetX;
                return;
            }
            lastOwnerPosition = owner.Position;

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
