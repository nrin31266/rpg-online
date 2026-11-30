using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace HuyenLo.Probes
{
    [RequireComponent(typeof(BambooProbeMotor), typeof(BambooProbeVisual))]
    public sealed class BambooProbeInput : MonoBehaviour
    {
        public enum AttackMode { Manual, Stationary, Approach }
        private AttackMode autoMode;
        private bool autoPending;
        private int autoCasts;
        public AttackMode AutoMode
        {
            get=>autoMode;
            set {if(value<AttackMode.Manual || value>AttackMode.Approach)throw new System.ArgumentOutOfRangeException(nameof(value));if(value==autoMode)return;autoMode=value;autoPending=false;if(combat!=null)combat.CancelPending();if(motor!=null)motor.SetMove(0);}
        }
        public void StopAutoAttack()=>AutoMode=AttackMode.Manual;
        public void TickAutoAttack()
        {
            if(autoMode==AttackMode.Manual)return;
            if(combat.PlayerHP<=0 || !combat.SkillUnlocked(combat.SelectedSkill) || !combat.UnlimitedMP && combat.PlayerMP<BambooProbeCombatSession.Skills[combat.SelectedSkill].mp)
            {StopAutoAttack();return;}
            if(autoPending)
            {
                if(combat.Pending)return;
                autoPending=false;if(combat.PlayerCasts==autoCasts){StopAutoAttack();return;}
            }
            autoCasts=combat.PlayerCasts;
            if(combat.TryAutoExecute(autoMode==AttackMode.Approach))autoPending=combat.Pending;
        }
        [SerializeField] private InputActionAsset actions;
        private InputActionMap map;
        private InputAction move, jump, reset, weapon, dev, back, attack, cycle, select, autoAttack;
        private BambooProbeCombatSession combat;
        private float previousAxis;
        private BambooProbeMotor motor;
        private BambooProbeVisual visual;
        private BambooProbeDebugTools tools;
        private BambooProbeSkillPreview skillPreview;
        private InputAction previewSkill;
        private InputAction[] skillSlots;
        private BambooProbeArena arena;
        private bool focused = true;

        private void Awake()
        {
            motor = GetComponent<BambooProbeMotor>();
            visual = GetComponent<BambooProbeVisual>();
            tools = GetComponent<BambooProbeDebugTools>();
            combat = GetComponent<BambooProbeCombatSession>();
            skillPreview = GetComponent<BambooProbeSkillPreview>();
            arena = GetComponent<BambooProbeArena>();
            map = actions.FindActionMap("BambooProbe", true).Clone();
            move = map.FindAction("Move", true);
            jump = map.FindAction("Jump", true);
            reset = map.FindAction("ResetProbe", true);
            weapon = map.FindAction("ToggleWeapon", true);
            dev = map.FindAction("ToggleDevTools", true);
            back = map.FindAction("Back", true);
            attack = map.AddAction("CombatExecute", InputActionType.Button, "<Keyboard>/e");
            autoAttack=map.AddAction("AutoAttack",InputActionType.Button,"<Keyboard>/t");
            cycle = map.AddAction("CombatCycle", InputActionType.Button, "<Keyboard>/tab");
            select = map.AddAction("CombatSelect", InputActionType.Button, "<Mouse>/leftButton");
            previewSkill = map.AddAction("PreviewSkill", InputActionType.Button, "<Keyboard>/r");
            skillSlots=new InputAction[3];
            for(int i=0;i<3;i++) skillSlots[i]=map.AddAction("SelectSkill"+i,InputActionType.Button,"<Keyboard>/"+(i+1));
        }

        private void OnEnable() => map.Enable();
        private void OnDisable()
        {
            StopAutoAttack();
            map.Disable();
            motor.ClearInput();
            if (skillPreview != null) skillPreview.Stop();
        }

        private void OnApplicationFocus(bool value)
        {
            if (!isActiveAndEnabled) return;
            focused = value;
            if(!value)StopAutoAttack();
            motor.ClearInput();
            if (!value && combat != null) combat.CancelPending();
            if (!value && skillPreview != null) skillPreview.Stop();
            if (value) map.Enable();
            else map.Disable();
        }

        private void Update()
        {
            if (tools != null && dev.WasPressedThisFrame()) tools.IsOpen = !tools.IsOpen;
            if (arena != null && arena.EditingDamage)
            {
                motor.ClearInput();
                StopAutoAttack();
                combat.CancelPending();
                return;
            }
            if (back.WasPressedThisFrame())
            {
                if (tools != null && tools.IsOpen) tools.IsOpen = false;
                else if(autoMode!=AttackMode.Manual)StopAutoAttack();
                else if (combat != null) { if (combat.Pending) combat.CancelPending(); else combat.ClearFocus(); }
            }
            if (!focused || (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null))
            {
                motor.ClearInput();
                StopAutoAttack();
                if (combat != null) combat.CancelPending();
                return;
            }
            if (reset.WasPressedThisFrame()) { if (skillPreview != null) skillPreview.ResetRehearsal(); if (tools != null) tools.ResetPlayer(); else motor.ResetProbe(); }
            if (weapon.WasPressedThisFrame()) { if(combat!=null && combat.SkillsEnabled) combat.SetPlayerClass(combat.PlayerClass==2 ? 1 : 2); else visual.UseBow = !visual.UseBow; }
            if(combat!=null && combat.SkillsEnabled) for(int i=0;i<3;i++) if(skillSlots[i].WasPressedThisFrame()) combat.SelectSlot(i);
            if (skillPreview != null && previewSkill.WasPressedThisFrame() && (combat==null || !combat.SkillsEnabled)) skillPreview.PlaySelected();
            float axis = move.ReadValue<float>();
            if (combat != null && combat.CombatEnabled)
            {
                bool horizontalPress=Keyboard.current!=null && (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.rightArrowKey.wasPressedThisFrame);
                if(autoAttack.WasPressedThisFrame() && combat.SkillsEnabled && (tools==null || !tools.IsOpen))
                {
                    var requested=Keyboard.current!=null && Keyboard.current.shiftKey.isPressed?AttackMode.Approach:AttackMode.Stationary;
                    AutoMode=autoMode==requested?AttackMode.Manual:requested;
                }
                if(horizontalPress || axis!=0 || jump.WasPressedThisFrame() || tools!=null && tools.IsOpen)StopAutoAttack();
                if (horizontalPress || (axis != 0 && axis != previousAxis) || jump.WasPressedThisFrame()) combat.CancelPending();
                if (cycle.WasPressedThisFrame()) combat.Cycle(Keyboard.current != null && Keyboard.current.shiftKey.isPressed ? -1 : 1);
                if (select.WasPressedThisFrame() && Mouse.current != null && Camera.main != null &&
                    (tools == null || !tools.ContainsPointer(Mouse.current.position.ReadValue())) &&
                    (skillPreview == null || !skillPreview.ContainsPointer(Mouse.current.position.ReadValue())) &&
                    (arena == null || !arena.ContainsPointer(Mouse.current.position.ReadValue())) &&
                    (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
                    combat.SelectAt(Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue()));
                if (attack.WasPressedThisFrame() && (combat.SkillsEnabled || skillPreview == null || !skillPreview.IsPlaying))
                {if(autoMode!=AttackMode.Manual)StopAutoAttack();else combat.Execute();}
                TickAutoAttack();
                previousAxis = axis;
                if (combat.PlayerHP <= 0) { motor.ClearInput(); return; }
                if (combat.Pending)
                {
                    motor.SubmitIntent(0, false, jump.IsPressed(), jump.WasReleasedThisFrame());
                    return;
                }
            }
            motor.SubmitIntent(axis, jump.WasPressedThisFrame(), jump.IsPressed(),
                jump.WasReleasedThisFrame());
        }

        private void OnDestroy() => map?.Dispose();
    }
}
