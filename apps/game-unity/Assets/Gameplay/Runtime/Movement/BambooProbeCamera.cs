using Unity.Cinemachine;
using UnityEngine;

namespace HuyenLo.Probes
{
    // Compose before the Brain in LateUpdate. Direction confirmation follows physics ticks,
    // while Cinemachine remains the sole writer of the output-camera transform.
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(CinemachineCamera), typeof(CinemachinePositionComposer))]
    public sealed class BambooProbeCamera : MonoBehaviour
    {
        [SerializeField] private BambooProbeMotor owner;
        [SerializeField] private Camera outputCamera;
        [Header("Horizontal Follow")]
        [SerializeField, Min(0f)] private float horizontalDeadZoneHalfWidth = 0.65f;
        [Tooltip("Cinemachine X damping time; Y/Z damping and composition are preserved.")]
        [SerializeField, Min(0f)] private float horizontalDampingTime = 0.28f;
        [Tooltip("World units, independent of viewport width or aspect ratio.")]
        [SerializeField, Min(0f)] private float lookAheadDistance = 0.75f;
        [SerializeField, Min(0f)] private float lookAheadHoldDelay = 0.16f;
        [SerializeField, Min(0.01f)] private float lookAheadSmoothTime = 0.40f;

        [Header("Vertical Look-Ahead")]
        [SerializeField] private float verticalUpLookAhead = 0.45f;
        [SerializeField] private float verticalDownLookAhead = 0.65f;
        [SerializeField] private float verticalVelocityThreshold = 1.25f;
        [SerializeField] private float verticalVelocityForMax = 8.5f;
        [SerializeField] private float verticalAirSmoothTime = 0.14f;
        [SerializeField] private float verticalLandSmoothTime = 0.18f;

        private CinemachinePositionComposer composer;
        private CinemachineCamera virtualCamera;
        private int confirmedFacing;
        private int candidateFacing;
        private float verticalDeadZoneSize;
        private float facingHoldTime;
        private float currentOffsetX;
        private float offsetVelocity;
        private float authoredOffsetY, authoredScreenY, authoredDeadZone;
        private float baseOffsetY;
        private float dropLookAhead;

        const float GameplayScreenY = .12f;
        static float GameplayOffsetY(bool descent) => descent ? 1.25f : 1.9f;

        public static float GameplayFraming(float halfHeight, bool descent) =>
            GameplayOffsetY(descent) + 2f * halfHeight * GameplayScreenY;

        public void FrameZone(bool gameplay, bool verticalDescent)
        {
            // Cinemachine screen Y is positive DOWN. A negative value cancelled
            // most of the upward world offset and left the feet near mid-screen.
            if (composer == null) InitializeComposer();
            var composition = composer.Composition;
            composition.ScreenPosition.y = gameplay ? GameplayScreenY : authoredScreenY;
            composer.Composition = composition;
            verticalDeadZoneSize = gameplay ? .055f : authoredDeadZone;
            baseOffsetY = gameplay ? GameplayOffsetY(verticalDescent) : authoredOffsetY;
            dropLookAhead = gameplay ? (verticalDescent ? 1.75f : 1.45f) : verticalDownLookAhead;
        }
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
            if (virtualCamera == null) virtualCamera = GetComponent<CinemachineCamera>();
            ResetLookAheadState(newPosition);
            // The next Brain evaluation is a cut, not a damped traversal of the old map.
            if (virtualCamera != null) virtualCamera.PreviousStateIsValid = false;
        }

        private void ResetLookAheadState(Vector2 position)
        {
            initialized = true;
            lastOwnerPosition = position;
            confirmedFacing = candidateFacing = 0;
            currentOffsetX = 0f;
            offsetVelocity = 0f;
            facingHoldTime = 0f;
            currentOffsetY = 0f;
            offsetVelocityY = 0f;
            shakeAmplitude = 0f;
            shakePhase = 0f;
            shakeDuration = 0f;
            shakeRemaining = 0f;
            shakeOffset = Vector2.zero;
            if (composer != null)
                composer.TargetOffset = new Vector3(currentOffsetX, baseOffsetY, composer.TargetOffset.z);
        }

        private void Awake()
        {
            if (composer == null) InitializeComposer();
        }

        private void InitializeComposer()
        {
            composer = GetComponent<CinemachinePositionComposer>();
            virtualCamera = GetComponent<CinemachineCamera>();
            if (composer != null)
            {
                authoredOffsetY = baseOffsetY = composer.TargetOffset.y;
                dropLookAhead = verticalDownLookAhead;
                authoredScreenY = composer.Composition.ScreenPosition.y;
                authoredDeadZone = verticalDeadZoneSize = composer.Composition.EffectiveDeadZoneSize.y;
            }
        }

        private int MovementDirection()
        {
            if (owner == null || Mathf.Abs(owner.Velocity.x) <= 0.35f) return 0;
            int direction = owner.Velocity.x > 0f ? 1 : -1;
            return direction == owner.Facing ? direction : 0;
        }

        private void FixedUpdate()
        {
            if (!initialized || owner == null) return;
            int direction = MovementDirection();
            if (direction == 0)
            {
                candidateFacing = 0;
                facingHoldTime = 0f;
                return;
            }
            if (candidateFacing != direction)
            {
                candidateFacing = direction;
                facingHoldTime = 0f;
            }
            // Do not accumulate confirmation across opposite directions or across a
            // render hitch containing several physics-direction changes.
            facingHoldTime += Time.fixedDeltaTime;
            if (facingHoldTime >= lookAheadHoldDelay) confirmedFacing = direction;
        }

        private void ApplyHorizontalComposition()
        {
            float halfViewport = outputCamera.orthographicSize * outputCamera.aspect;
            var composition = composer.Composition;
            composition.DeadZone.Enabled = true;
            composition.DeadZone.Size = new Vector2(
                Mathf.Clamp01(horizontalDeadZoneHalfWidth / Mathf.Max(0.001f, halfViewport)), verticalDeadZoneSize);
            composer.Composition = composition;
            var damping = composer.Damping;
            damping.x = Mathf.Max(0f, horizontalDampingTime);
            composer.Damping = damping;
        }

        private void LateUpdate()
        {
            if (owner == null || outputCamera == null || composer == null) return;
            ApplyHorizontalComposition();

            if (!initialized || (virtualCamera != null && !virtualCamera.PreviousStateIsValid) ||
                Vector2.Distance(owner.Position, lastOwnerPosition) > 4f)
            {
                ResetLookAheadState(owner.Position);
                return;
            }
            lastOwnerPosition = owner.Position;

            int moving = MovementDirection();
            float targetOffsetX = moving != 0 && moving == confirmedFacing
                ? confirmedFacing * Mathf.Max(0f, lookAheadDistance) : 0f;
            currentOffsetX = Mathf.SmoothDamp(currentOffsetX, targetOffsetX, ref offsetVelocity,
                Mathf.Max(0.01f, lookAheadSmoothTime), Mathf.Infinity, Time.deltaTime);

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
                return -Mathf.Clamp01((-vy - verticalVelocityThreshold) / denom) * dropLookAhead;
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
