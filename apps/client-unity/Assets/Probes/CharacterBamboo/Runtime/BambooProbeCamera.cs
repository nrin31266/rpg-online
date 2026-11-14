using Unity.Cinemachine;
using UnityEngine;

namespace HuyenLo.Probes
{
    // Run before CinemachineBrain: the composer damps this target offset, not a screen-position jump.
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(CinemachineCamera), typeof(CinemachinePositionComposer))]
    public sealed class BambooProbeCamera : MonoBehaviour
    {
        [SerializeField] private BambooProbeMotor owner;
        [SerializeField] private Camera outputCamera;
        private CinemachinePositionComposer composer;

        private void Awake() => composer = GetComponent<CinemachinePositionComposer>();

        private void LateUpdate()
        {
            // NSO camera target is ahead by one sixth of the viewport width, even after release.
            composer.TargetOffset.x = owner.Facing * outputCamera.orthographicSize * outputCamera.aspect / 3;
        }
    }
}
