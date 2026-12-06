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

        [Header("Vertical Look-Ahead")]
        [SerializeField] private float verticalUpLookAhead = 0.45f;
        [SerializeField] private float verticalDownLookAhead = 0.65f;
        [SerializeField] private float verticalVelocityThreshold = 1.25f;
        [SerializeField] private float verticalVelocityForMax = 8.5f;
        [SerializeField] private float verticalAirSmoothTime = 0.14f;
        [SerializeField] private float verticalLandSmoothTime = 0.18f;

        private CinemachinePositionComposer composer;
        private int confirmedFacing = 1;
        private float facingHoldTime;
        private float currentOffsetX;
        private float offsetVelocity;
        private float baseOffsetY;
        private float currentOffsetY;
        private float offsetVelocityY;
        private float shakeAmplitude;
        private float shakeDuration;
        private float shakeRemaining;
        private float shakePhase;
        private Vector2 shakeOffset;
        private Vector2 lastOwnerPosition;
        private bool initialized;

        public float CurrentHorizontalOffset => currentOffsetX;
        public float CurrentVerticalOffset => currentOffsetY;
        public Vector2 CurrentShakeOffset => shakeOffset;
        public bool IsShaking => shakeRemaining > 0f;

        public void TriggerShake(float amplitude, float duration)
        {
            if (amplitude <= 0f || duration <= 0f) return;
            shakeAmplitude = Mathf.Max(shakeAmplitude, amplitude);
            shakeRemaining = Mathf.Max(shakeRemaining, duration);
            shakeDuration = Mathf.Max(shakeDuration, shakeRemaining);
        }

        public void SnapAfterTeleport(Vector2 newPosition)
        {
            if (composer == null) composer = GetComponent<CinemachinePositionComposer>();
            if (owner == null || outputCamera == null || composer == null)
            {
                initialized = false;
                return;
            }
            float span = outputCamera.orthographicSize * outputCamera.aspect / Mathf.Max(1f, viewportDivisor);
            ResetLookAheadState(newPosition, span);
        }

        private void ResetLookAheadState(Vector2 position, float span)
        {
            initialized = true;
            lastOwnerPosition = position;
            confirmedFacing = owner != null && owner.Facing < 0 ? -1 : 1;
            currentOffsetX = confirmedFacing * span;
            offsetVelocity = 0f;
            facingHoldTime = 0f;
            currentOffsetY = 0f;
            offsetVelocityY = 0f;
            shakeAmplitude = 0f;
            shakeDuration = 0f;
            shakeRemaining = 0f;
            shakeOffset = Vector2.zero;
            if (composer != null)
                composer.TargetOffset = new Vector3(currentOffsetX, baseOffsetY, composer.TargetOffset.z);
        }

        private void Awake()
        {
            composer = GetComponent<CinemachinePositionComposer>();
            if (composer != null)
                baseOffsetY = composer.TargetOffset.y;
        }

        private void LateUpdate()
        {
            if (owner == null || outputCamera == null || composer == null) return;
            float span = outputCamera.orthographicSize * outputCamera.aspect / Mathf.Max(1f, viewportDivisor);

            if (!initialized || Vector2.Distance(owner.Position, lastOwnerPosition) > 4f)
            {
                ResetLookAheadState(owner.Position, span);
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

            float targetOffsetY = ComputeVerticalLookAhead();
            float verticalSmooth = owner.Grounded ? verticalLandSmoothTime : verticalAirSmoothTime;
            currentOffsetY = Mathf.SmoothDamp(currentOffsetY, targetOffsetY, ref offsetVelocityY, verticalSmooth, Mathf.Infinity, Time.deltaTime);

            UpdateShake(Time.deltaTime);
            composer.TargetOffset = new Vector3(
                currentOffsetX + shakeOffset.x,
                baseOffsetY + currentOffsetY + shakeOffset.y,
                composer.TargetOffset.z);
        }

        private float ComputeVerticalLookAhead()
        {
            if (owner.Grounded) return 0f;
            float vy = owner.Velocity.y;
            float denom = Mathf.Max(0.1f, verticalVelocityForMax - verticalVelocityThreshold);
            if (vy > verticalVelocityThreshold)
                return Mathf.Clamp01((vy - verticalVelocityThreshold) / denom) * verticalUpLookAhead;
            if (vy < -verticalVelocityThreshold)
                return -Mathf.Clamp01((-vy - verticalVelocityThreshold) / denom) * verticalDownLookAhead;
            return 0f;
        }

        private void UpdateShake(float dt)
        {
            if (shakeRemaining <= 0f)
            {
                shakeOffset = Vector2.zero;
                shakeAmplitude = 0f;
                return;
            }

            shakePhase += dt * 48f;
            float decay = Mathf.Clamp01(shakeRemaining / Mathf.Max(0.0001f, shakeDuration));
            float mag = shakeAmplitude * decay;
            shakeOffset = new Vector2(Mathf.Sin(shakePhase) * mag * 0.6f, Mathf.Cos(shakePhase * 1.618034f) * mag);
            shakeRemaining = Mathf.Max(0f, shakeRemaining - dt);
            if (shakeRemaining <= 0f)
            {
                shakeAmplitude = 0f;
                shakeDuration = 0f;
            }
        }
    }
}
