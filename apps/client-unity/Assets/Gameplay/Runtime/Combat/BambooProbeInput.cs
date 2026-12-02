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
            if(combat.PlayerHP<=0 || !combat.SkillUnlocked(combat.SelectedSkill) || !combat.CanAttackWithWeapon || !combat.UnlimitedMP && combat.PlayerMP<BambooProbeCombatSession.Skills[combat.SelectedSkill].mp)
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
        private Economy.ArenaEconomySession economy;
        private UI.ArenaUiRouter uiRouter;
        private bool focused = true;

        private void Awake()
        {
            motor = GetComponent<BambooProbeMotor>();
            visual = GetComponent<BambooProbeVisual>();
            tools = GetComponent<BambooProbeDebugTools>();
            combat = GetComponent<BambooProbeCombatSession>();
            skillPreview = GetComponent<BambooProbeSkillPreview>();
            arena = GetComponent<BambooProbeArena>();
            economy = GetComponent<Economy.ArenaEconomySession>();
            uiRouter = FindAnyObjectByType<UI.ArenaUiRouter>();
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
            for(int i=0;i<3;i++) skillSlots[i]=map.AddAction("SelectSkill"+i,InputActionType.Button,"<Keyboard>/"+(i+3));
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
            if (uiRouter == null) uiRouter = FindAnyObjectByType<UI.ArenaUiRouter>();
            var kb = Keyboard.current;
            bool textFocused = (arena != null && arena.EditingDamage) || (uiRouter != null && uiRouter.IsTextInputFocused);

            if (!textFocused)
            {
                if (tools != null && !tools.UseExternalHud && dev.WasPressedThisFrame())
                    tools.IsOpen = !tools.IsOpen;
                if (uiRouter != null && ((kb != null && kb.f3Key.wasPressedThisFrame) || (arena != null && arena.UseExternalDevUi && dev.WasPressedThisFrame())))
                    uiRouter.ToggleDevPanel();
            }

            if (back.WasPressedThisFrame())
            {
                if (uiRouter != null && uiRouter.HandleEscapeAll()) { motor.ClearInput(); StopAutoAttack(); combat?.CancelPending(); return; }
                if (tools != null && tools.IsOpen) tools.IsOpen = false;
                else if (autoMode != AttackMode.Manual) StopAutoAttack();
                else if (combat != null && (combat.Pending || combat.Focus >= 0)) { if (combat.Pending) combat.CancelPending(); else combat.ClearFocus(); }
                else uiRouter?.ClearNpcFocus();
                return;
            }

            if (!textFocused && kb != null && kb.digit2Key.wasPressedThisFrame)
            {
                if (uiRouter != null && uiRouter.HandleEscape()) { motor.ClearInput(); StopAutoAttack(); combat?.CancelPending(); return; }
                if (tools != null && tools.IsOpen) tools.IsOpen = false;
                else if (autoMode != AttackMode.Manual) StopAutoAttack();
                else if (combat != null && (combat.Pending || combat.Focus >= 0)) { if (combat.Pending) combat.CancelPending(); else combat.ClearFocus(); }
                else uiRouter?.ClearNpcFocus();
                return;
            }

            bool hadBlockingModal = uiRouter != null && uiRouter.HasBlockingModal;
            if (focused && hadBlockingModal)
                uiRouter.HandleMenuKeyboard(kb);

            if (combat != null && combat.CombatEnabled && combat.PlayerHP <= 0)
            {
                motor.ClearInput();
                StopAutoAttack();
                combat.CancelPending();
                if (uiRouter != null && uiRouter.IsDeathObserving && !uiRouter.HasBlockingModal &&
                    !uiRouter.ConsumedGameplayInputThisFrame && !textFocused &&
                    kb != null && (kb.digit1Key.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                    uiRouter.ReopenDeathModalFromObserve();
                return;
            }

            if (textFocused)
            {
                motor.ClearInput();
                StopAutoAttack();
                combat?.CancelPending();
                return;
            }

            if (uiRouter != null && kb != null)
            {
                if (kb.fKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame)
                {
                    uiRouter.ToggleInventory(UI.CharacterTab.Gear);
                    motor.ClearInput(); StopAutoAttack(); combat?.CancelPending();
                    return;
                }
                if (kb.cKey.wasPressedThisFrame)
                {
                    uiRouter.ToggleInventory(UI.CharacterTab.Attributes);
                    motor.ClearInput(); StopAutoAttack(); combat?.CancelPending();
                    return;
                }
                if (kb.kKey.wasPressedThisFrame)
                {
                    uiRouter.ToggleInventory(UI.CharacterTab.Skills);
                    motor.ClearInput(); StopAutoAttack(); combat?.CancelPending();
                    return;
                }
                if (kb.qKey.wasPressedThisFrame)
                {
                    uiRouter.OpenUtility(UI.UtilityPopoverKind.Quest, returnToInventory: true);
                    motor.ClearInput(); StopAutoAttack(); combat?.CancelPending();
                    return;
                }
                if (kb.jKey.wasPressedThisFrame)
                {
                    uiRouter.OpenUtility(UI.UtilityPopoverKind.Journey, returnToInventory: true);
                    motor.ClearInput(); StopAutoAttack(); combat?.CancelPending();
                    return;
                }
                if (kb.mKey.wasPressedThisFrame)
                {
                    uiRouter.HudView?.ToggleMapInfoVisible();
                    return;
                }
                if (kb.hKey.wasPressedThisFrame)
                {
                    uiRouter.OpenUtility(UI.UtilityPopoverKind.Chat);
                    motor.ClearInput(); StopAutoAttack(); combat?.CancelPending();
                    return;
                }
                if (kb.oKey.wasPressedThisFrame)
                {
                    uiRouter.OpenUtility(UI.UtilityPopoverKind.Settings);
                    motor.ClearInput(); StopAutoAttack(); combat?.CancelPending();
                    return;
                }
            }

            if (!focused || hadBlockingModal || (uiRouter != null && (uiRouter.HasBlockingModal || uiRouter.ConsumedGameplayInputThisFrame)))
            {
                motor.ClearInput();
                StopAutoAttack();
                combat?.CancelPending();
                return;
            }

            if (uiRouter != null && kb != null && kb.digit1Key.wasPressedThisFrame)
            {
                uiRouter.OpenUtility(UI.UtilityPopoverKind.Menu);
                motor.ClearInput();
                StopAutoAttack();
                combat?.CancelPending();
                return;
            }

            if (reset.WasPressedThisFrame()) { if (skillPreview != null) skillPreview.ResetRehearsal(); if (tools != null) tools.ResetPlayer(); else motor.ResetProbe(); }
            if (weapon.WasPressedThisFrame())
            {
                if (economy != null && combat != null && combat.SkillsEnabled)
                {
                    var res = economy.TrySwitchClass(combat.PlayerClass == 2 ? 1 : 2);
                    if (uiRouter != null && !res.ok) uiRouter.ShowToast(res);
                }
                else if (combat != null && combat.SkillsEnabled) combat.SetPlayerClass(combat.PlayerClass == 2 ? 1 : 2);
                else visual.UseBow = !visual.UseBow;
            }
            if (combat != null && combat.SkillsEnabled) for (int i = 0; i < 3; i++) if (skillSlots[i].WasPressedThisFrame()) combat.SelectSlot(i);
            if (economy != null && kb != null)
            {
                if (kb.digit6Key.wasPressedThisFrame) { var res = economy.TryQuickHpPotion(); if (uiRouter != null && !res.ok) uiRouter.ShowToast(res); }
                if (kb.digit7Key.wasPressedThisFrame) { var res = economy.TryQuickMpPotion(); if (uiRouter != null && !res.ok) uiRouter.ShowToast(res); }
            }
            if (previewSkill.WasPressedThisFrame())
            {
                if (economy != null && combat != null && combat.SkillsEnabled)
                {
                    var res = economy.TryQuickFood();
                    if (uiRouter != null) uiRouter.ShowToast(res);
                }
                else if (skillPreview != null && (combat == null || !combat.SkillsEnabled)) skillPreview.PlaySelected();
            }

            float axis = move.ReadValue<float>();
            if (combat != null && combat.CombatEnabled)
            {
                bool horizontalPress = kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame);
                bool devBlockingAuto = (tools != null && tools.IsOpen) || (uiRouter != null && uiRouter.IsDevOpen);
                if (autoAttack.WasPressedThisFrame() && combat.SkillsEnabled && !devBlockingAuto)
                {
                    if (!combat.CanAttackWithWeapon)
                    {
                        combat.Execute();
                        uiRouter?.ShowToast(HuyenLo.Probes.Economy.ActionResult.Fail("Cần trang bị vũ khí để tấn công"));
                    }
                    else
                    {
                        var requested = kb != null && kb.shiftKey.isPressed ? AttackMode.Stationary : AttackMode.Approach;
                        AutoMode = autoMode == requested ? AttackMode.Manual : requested;
                    }
                }
                if (horizontalPress || axis != 0 || jump.WasPressedThisFrame() || devBlockingAuto) StopAutoAttack();
                if (horizontalPress || (axis != 0 && axis != previousAxis) || jump.WasPressedThisFrame()) combat.CancelPending();
                if (cycle.WasPressedThisFrame())
                {
                    int dir = kb != null && kb.shiftKey.isPressed ? -1 : 1;
                    if (uiRouter != null) uiRouter.CycleUnifiedTarget(dir);
                    else combat.Cycle(dir);
                }
                if (select.WasPressedThisFrame() && Mouse.current != null && Camera.main != null &&
                    (tools == null || !tools.ContainsPointer(Mouse.current.position.ReadValue())) &&
                    (skillPreview == null || !skillPreview.ContainsPointer(Mouse.current.position.ReadValue())) &&
                    (arena == null || !arena.ContainsPointer(Mouse.current.position.ReadValue())) &&
                    (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
                {
                    Vector2 worldClick = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                    if (!TryInteractNpcAtClick(worldClick))
                    {
                        uiRouter?.ClearNpcFocus();
                        combat.SelectAt(worldClick);
                    }
                }
                bool executePressed = attack.WasPressedThisFrame() ||
                    (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame));
                if (executePressed && (combat.SkillsEnabled || skillPreview == null || !skillPreview.IsPlaying))
                {
                    if (autoMode != AttackMode.Manual) StopAutoAttack();
                    else if (!TryInteractNearestNpcOnExecute()) combat.Execute();
                }
                TickAutoAttack();
                previousAxis = axis;
                if (combat.PlayerHP <= 0) { motor.ClearInput(); return; }
                if (combat.Pending)
                {
                    motor.SubmitIntent(0, false, jump.IsPressed(), jump.WasReleasedThisFrame());
                    return;
                }
            }
            bool sinkPressed = kb != null && (kb.sKey.isPressed || kb.downArrowKey.isPressed);
            motor.SubmitIntent(axis, jump.WasPressedThisFrame(), jump.IsPressed(),
                jump.WasReleasedThisFrame(), sinkPressed);
        }

        private bool TryInteractNpcAtClick(Vector2 world)
        {
            if (uiRouter == null || economy == null || arena == null || arena.Npcs == null) return false;
            for (int i = 0; i < arena.Npcs.Length; i++)
            {
                var npc = arena.Npcs[i];
                if (npc.view == null || npc.view.sprite == null) continue;
                var bounds = npc.view.sprite.bounds;
                Vector3 pos = npc.view.transform.position;
                Vector3 scale = npc.view.transform.localScale;
                var rect = new Rect(
                    pos.x + bounds.min.x * scale.x - 0.15f,
                    pos.y + bounds.min.y * scale.y - 0.1f,
                    bounds.size.x * Mathf.Abs(scale.x) + 0.3f,
                    bounds.size.y * Mathf.Abs(scale.y) + 0.2f);
                if (!rect.Contains(world)) continue;

                bool alreadyFocused = uiRouter.FocusedNpcIndex == i;
                uiRouter.FocusNpc(i);
                var npcId = (Economy.NpcId)i;
                if (economy.IsWithinNpcRange(npcId))
                {
                    if (alreadyFocused) uiRouter.OpenNpcDialogue(npcId);
                }
                else
                {
                    uiRouter.ShowToast(false, $"Đã chọn {npc.label} · Lại gần để tương tác [E]");
                }
                return true;
            }
            return false;
        }

        private bool TryInteractNearestNpcOnExecute()
        {
            if (uiRouter == null || economy == null) return false;
            if (uiRouter.FocusedNpcIndex >= 0)
            {
                var focusedNpc = (Economy.NpcId)uiRouter.FocusedNpcIndex;
                if (economy.IsWithinNpcRange(focusedNpc))
                    uiRouter.OpenNpcDialogue(focusedNpc);
                else
                    uiRouter.ShowToast(false, "Hãy lại gần NPC để tương tác");
                return true;
            }
            if (!economy.TryFindNearestNpcInRange(out var npcId, out _)) return false;
            if (combat != null && combat.Focus >= 0) return false;
            uiRouter.OpenNpcDialogue(npcId);
            return true;
        }

        private void OnDestroy() => map?.Dispose();
    }
}
