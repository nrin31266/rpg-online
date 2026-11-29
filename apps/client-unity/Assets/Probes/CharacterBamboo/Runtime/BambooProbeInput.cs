using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace HuyenLo.Probes
{
    [RequireComponent(typeof(BambooProbeMotor), typeof(BambooProbeVisual))]
    public sealed class BambooProbeInput : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;
        private InputActionMap map;
        private InputAction move, jump, drop, reset, weapon, dev, back, attack, cycle, select;
        private BambooProbeCombatSession combat;
        private float previousAxis;
        private BambooProbeMotor motor;
        private BambooProbeVisual visual;
        private BambooProbeDebugTools tools;
        private BambooProbeSkillPreview skillPreview;
        private InputAction previewSkill;
        private bool focused = true;

        private void Awake()
        {
            motor = GetComponent<BambooProbeMotor>();
            visual = GetComponent<BambooProbeVisual>();
            tools = GetComponent<BambooProbeDebugTools>();
            combat = GetComponent<BambooProbeCombatSession>();
            skillPreview = GetComponent<BambooProbeSkillPreview>();
            map = actions.FindActionMap("BambooProbe", true).Clone();
            move = map.FindAction("Move", true);
            jump = map.FindAction("Jump", true);
            drop = map.FindAction("DropThrough", true);
            reset = map.FindAction("ResetProbe", true);
            weapon = map.FindAction("ToggleWeapon", true);
            dev = map.FindAction("ToggleDevTools", true);
            back = map.FindAction("Back", true);
            attack = map.AddAction("CombatExecute", InputActionType.Button, "<Keyboard>/e");
            cycle = map.AddAction("CombatCycle", InputActionType.Button, "<Keyboard>/tab");
            select = map.AddAction("CombatSelect", InputActionType.Button, "<Mouse>/leftButton");
            previewSkill = map.AddAction("PreviewSkill", InputActionType.Button, "<Keyboard>/r");
        }

        private void OnEnable() => map.Enable();
        private void OnDisable()
        {
            map.Disable();
            motor.ClearInput();
            if (skillPreview != null) skillPreview.Stop();
        }

        private void OnApplicationFocus(bool value)
        {
            if (!isActiveAndEnabled) return;
            focused = value;
            motor.ClearInput();
            if (!value && combat != null) combat.CancelPending();
            if (!value && skillPreview != null) skillPreview.Stop();
            if (value) map.Enable();
            else map.Disable();
        }

        private void Update()
        {
            if (tools != null && dev.WasPressedThisFrame()) tools.IsOpen = !tools.IsOpen;
            if (back.WasPressedThisFrame())
            {
                if (tools != null && tools.IsOpen) tools.IsOpen = false;
                else if (combat != null) { if (combat.Pending) combat.CancelPending(); else combat.ClearFocus(); }
            }
            if (!focused || (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null))
            {
                motor.ClearInput();
                if (combat != null) combat.CancelPending();
                return;
            }
            if (reset.WasPressedThisFrame()) { if (skillPreview != null) skillPreview.ResetRehearsal(); if (tools != null) tools.ResetPlayer(); else motor.ResetProbe(); }
            if (weapon.WasPressedThisFrame()) visual.UseBow = !visual.UseBow;
            if (skillPreview != null && previewSkill.WasPressedThisFrame()) skillPreview.PlaySelected();
            float axis = move.ReadValue<float>();
            if (combat != null && combat.CombatEnabled)
            {
                if ((axis != 0 && axis != previousAxis) || jump.WasPressedThisFrame() || drop.WasPressedThisFrame()) combat.CancelPending();
                if (cycle.WasPressedThisFrame()) combat.Cycle(Keyboard.current != null && Keyboard.current.shiftKey.isPressed ? -1 : 1);
                if (select.WasPressedThisFrame() && Mouse.current != null && Camera.main != null &&
                    (tools == null || !tools.ContainsPointer(Mouse.current.position.ReadValue())) &&
                    (skillPreview == null || !skillPreview.ContainsPointer(Mouse.current.position.ReadValue())) &&
                    (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
                    combat.SelectAt(Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue()));
                if (attack.WasPressedThisFrame() && (skillPreview == null || !skillPreview.IsPlaying)) combat.Execute();
                previousAxis = axis;
                if (combat.PlayerHP <= 0) { motor.ClearInput(); return; }
                if (combat.Pending)
                {
                    motor.SubmitIntent(0, false, jump.IsPressed(), jump.WasReleasedThisFrame(), false);
                    return;
                }
            }
            motor.SubmitIntent(axis, jump.WasPressedThisFrame(), jump.IsPressed(),
                jump.WasReleasedThisFrame(), drop.WasPressedThisFrame());
        }

        private void OnDestroy() => map?.Dispose();
    }
}
