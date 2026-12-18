using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace HuyenLo.Probes
{
    [RequireComponent(typeof(BambooProbeMotor), typeof(BambooProbeVisual))]
    public sealed partial class BambooProbeInput : MonoBehaviour
    {
        public enum Shortcut { None, Gear, Attributes, Skills, Quest, Journey, Atlas, Chat, Settings, Hunt }

        public static bool HorizontalPressed(InputAction axis)
        {
            // Opposite directions cancel on the axis but the new press still
            // cancels an approach, even when the other direction was held.
            foreach (var control in axis.controls)
                if (control is UnityEngine.InputSystem.Controls.ButtonControl button && button.wasPressedThisFrame)
                    return true;
            return false;
        }

        public static Shortcut ReadShortcut(Keyboard kb)
        {
            if (kb == null) return Shortcut.None;
            if (kb.fKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame) return Shortcut.Gear;
            if (kb.cKey.wasPressedThisFrame) return Shortcut.Attributes;
            if (kb.kKey.wasPressedThisFrame) return Shortcut.Skills;
            if (kb.qKey.wasPressedThisFrame) return Shortcut.Quest;
            if (kb.jKey.wasPressedThisFrame) return Shortcut.Journey;
            if (kb.mKey.wasPressedThisFrame) return Shortcut.Atlas;
            if (kb.hKey.wasPressedThisFrame) return Shortcut.Chat;
            if (kb.oKey.wasPressedThisFrame) return Shortcut.Settings;
            if (kb.gKey.wasPressedThisFrame) return Shortcut.Hunt;
            return Shortcut.None;
        }

        public enum AttackMode { Manual, Stationary, Approach }
        private AttackMode autoMode;
        private bool autoPending;
        private int autoCasts;
        public AttackMode AutoMode
        {
            get=>autoMode;
            set {if(value<AttackMode.Manual || value>AttackMode.Approach)throw new System.ArgumentOutOfRangeException(nameof(value));if(value==autoMode)return;autoMode=value;autoPending=false;if(combat!=null)combat.CancelPending();uiRouter?.CancelWorldApproach();if(motor!=null)motor.SetMove(0);}
        }
        public void StopAutoAttack() { AutoMode = AttackMode.Manual; }
        public void TickAutoAttack()
        {
            if(autoMode==AttackMode.Manual || (uiRouter != null && uiRouter.FocusedDropId >= 0))return;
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
        private InputAction move, jump, descend, reset, weapon, back, attack, cycle, select, autoAttack;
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
        private Simulation.ArenaMockZoneManager zoneManager;
        private UI.ArenaUiRouter uiRouter;
        private Camera cachedCamera;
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
            zoneManager = GetComponent<Simulation.ArenaMockZoneManager>() ?? FindAnyObjectByType<Simulation.ArenaMockZoneManager>();
            uiRouter = FindAnyObjectByType<UI.ArenaUiRouter>();
            cachedCamera = Camera.main;
            map = actions.FindActionMap("BambooProbe", true).Clone();
            move = map.FindAction("Move", true);
            jump = map.FindAction("Jump", true);
            descend = map.FindAction("Descend", true);
            reset = map.FindAction("ResetProbe", true);
            weapon = map.FindAction("ToggleWeapon", true);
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
            StopHunt();
            StopAutoAttack();
            uiRouter?.CancelWorldApproach();
            map.Disable();
            motor.ClearInput();
            if (skillPreview != null) skillPreview.Stop();
        }

        private void OnApplicationFocus(bool value)
        {
            if (!isActiveAndEnabled) return;
            focused = value;
            if (!value) StopAutoAttack();
            motor.ClearInput();
            if (!value && combat != null && !Hunting) combat.CancelPending();
            if (!value) uiRouter?.CancelWorldApproach();
            if (!value && skillPreview != null) skillPreview.Stop();
            if (value) map.Enable();
            else map.Disable();
        }

        private void Update()
        {
            if (uiRouter == null) uiRouter = FindAnyObjectByType<UI.ArenaUiRouter>();
            if (uiRouter != null && uiRouter.IsStartMenuOpen)
            {
                motor.ClearInput();
                StopAutoAttack();
                StopHunt();
                if (combat != null) combat.CancelPending();
                uiRouter.CancelWorldApproach();
                return;
            }
            var kb = Keyboard.current;
            if (focused) TickSupplies();
            bool textFocused = (arena != null && arena.EditingDamage) || (uiRouter != null && uiRouter.IsTextInputFocused);
            bool hadBlockingModal = uiRouter != null && uiRouter.HasBlockingModal;
            bool horizontalPress = HorizontalPressed(move);
            bool manualMoveHeld = focused && !textFocused && !hadBlockingModal &&
                (horizontalPress || Mathf.Abs(move.ReadValue<float>()) > 0.01f ||
                 (jump != null && (jump.IsPressed() || jump.WasPressedThisFrame())) ||
                 descend.WasPressedThisFrame());
            if (Hunting) TickHunt(yieldToManualInput: manualMoveHeld);

            if (!textFocused && kb != null)
            {
                if (tools != null && !tools.UseExternalHud && kb.f12Key.wasPressedThisFrame)
                    tools.IsOpen = !tools.IsOpen;
                if (uiRouter != null && (kb.f12Key.wasPressedThisFrame || kb.backquoteKey.wasPressedThisFrame))
                {
                    uiRouter.ToggleDevPanel();
                    return;
                }
                if (TryHandleQuickZoneSwitch(kb))
                    return;
            }

            if (back.WasPressedThisFrame())
            {
                if (uiRouter != null && uiRouter.HandleEscapeAll()) { motor.ClearInput(); StopAutoAttack(); if (!Hunting) combat?.CancelPending(); return; }
                if (tools != null && tools.IsOpen) tools.IsOpen = false;
                else if (autoMode != AttackMode.Manual) StopAutoAttack();
                else if (uiRouter != null && uiRouter.HasPendingWorldApproach) uiRouter.CancelWorldApproach();
                else if (!Hunting && combat != null && (combat.Pending || combat.Focus >= 0)) { if (combat.Pending) combat.CancelPending(); else combat.ClearFocus(); }
                else uiRouter?.ClearNpcFocus();
                return;
            }

            if (!textFocused && kb != null && kb.digit2Key.wasPressedThisFrame)
            {
                if (uiRouter != null && uiRouter.HandleEscape()) { motor.ClearInput(); StopAutoAttack(); if (!Hunting) combat?.CancelPending(); return; }
                if (tools != null && tools.IsOpen) tools.IsOpen = false;
                else if (autoMode != AttackMode.Manual) StopAutoAttack();
                else if (uiRouter != null && uiRouter.HasPendingWorldApproach) uiRouter.CancelWorldApproach();
                else if (!Hunting && combat != null && (combat.Pending || combat.Focus >= 0)) { if (combat.Pending) combat.CancelPending(); else combat.ClearFocus(); }
                else uiRouter?.ClearNpcFocus();
                return;
            }

            if (focused && hadBlockingModal)
                uiRouter.HandleMenuKeyboard(kb);

            if (combat != null && combat.CombatEnabled && combat.PlayerHP <= 0)
            {
                motor.ClearInput();
                StopHunt();
                StopAutoAttack();
                combat.CancelPending();
                uiRouter?.CancelWorldApproach();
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
                if (!Hunting) combat?.CancelPending();
                uiRouter?.CancelWorldApproach();
                return;
            }

            if (uiRouter != null && kb != null)
            {
                var shortcut = ReadShortcut(kb);
                if (shortcut == Shortcut.Gear)
                {
                    uiRouter.ToggleInventory(UI.CharacterTab.Gear);
                    motor.ClearInput(); StopAutoAttack(); if (!Hunting) combat?.CancelPending();
                    return;
                }
                if (shortcut == Shortcut.Attributes)
                {
                    uiRouter.ToggleInventory(UI.CharacterTab.Attributes);
                    motor.ClearInput(); StopAutoAttack(); if (!Hunting) combat?.CancelPending();
                    return;
                }
                if (shortcut == Shortcut.Skills)
                {
                    uiRouter.ToggleInventory(UI.CharacterTab.Skills);
                    motor.ClearInput(); StopAutoAttack(); if (!Hunting) combat?.CancelPending();
                    return;
                }
                if (shortcut == Shortcut.Quest)
                {
                    uiRouter.OpenUtility(UI.UtilityPopoverKind.Quest, returnToInventory: true);
                    motor.ClearInput(); StopAutoAttack(); if (!Hunting) combat?.CancelPending();
                    return;
                }
                if (shortcut == Shortcut.Journey)
                {
                    uiRouter.OpenUtility(UI.UtilityPopoverKind.Journey, returnToInventory: true);
                    motor.ClearInput(); StopAutoAttack(); if (!Hunting) combat?.CancelPending();
                    return;
                }
                if (shortcut == Shortcut.Atlas)
                {
                    uiRouter.OpenUtility(UI.UtilityPopoverKind.Atlas);
                    motor.ClearInput();
                    if (!Hunting) combat?.CancelPending();
                    return;
                }
                if (shortcut == Shortcut.Chat)
                {
                    uiRouter.OpenUtility(UI.UtilityPopoverKind.Chat);
                    motor.ClearInput(); StopAutoAttack(); if (!Hunting) combat?.CancelPending();
                    return;
                }
                if (shortcut == Shortcut.Settings)
                {
                    uiRouter.OpenUtility(UI.UtilityPopoverKind.Settings);
                    motor.ClearInput(); StopAutoAttack(); if (!Hunting) combat?.CancelPending();
                    return;
                }
                if (shortcut == Shortcut.Hunt)
                {
                    if (Hunting) StopHunt();
                    else uiRouter.OpenUtility(UI.UtilityPopoverKind.Hunt);
                    uiRouter.MarkGameplayInputConsumed();
                    motor.ClearInput(); StopAutoAttack(); if (!Hunting) combat?.CancelPending();
                    return;
                }
            }

            if (!focused || hadBlockingModal || (uiRouter != null && (uiRouter.HasBlockingModal || uiRouter.ConsumedGameplayInputThisFrame)))
            {
                motor.ClearInput();
                AutoMode = AttackMode.Manual;
                if (!Hunting) combat?.CancelPending();
                uiRouter?.CancelWorldApproach();
                return;
            }

            if (uiRouter != null && kb != null && kb.digit1Key.wasPressedThisFrame)
            {
                uiRouter.OpenUtility(UI.UtilityPopoverKind.Menu);
                motor.ClearInput();
                StopAutoAttack();
                if (!Hunting) combat?.CancelPending();
                return;
            }

            bool isSandbox = zoneManager == null ||
                string.Equals(zoneManager.CurrentZoneId, Simulation.ArenaMockZoneManager.SandboxZoneId, System.StringComparison.Ordinal);
            if (isSandbox && reset.WasPressedThisFrame())
            {
                if (skillPreview != null) skillPreview.ResetRehearsal();
                if (tools != null) tools.ResetPlayer(); else motor.ResetProbe();
            }
            if (isSandbox && weapon.WasPressedThisFrame())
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
                bool manualPress = horizontalPress || jump.WasPressedThisFrame() || descend.WasPressedThisFrame();
                bool devBlockingAuto = (tools != null && tools.IsOpen) || (uiRouter != null && uiRouter.IsDevOpen);
                if (autoAttack.WasPressedThisFrame() && combat.SkillsEnabled && !devBlockingAuto && !Hunting)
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
                if (manualPress || axis != 0 || devBlockingAuto) StopAutoAttack();
                if (manualPress || (axis != 0 && axis != previousAxis)) { if (!Hunting) combat.CancelPending(); uiRouter?.CancelWorldApproach(); }
                if (cycle.WasPressedThisFrame() && !Hunting)
                {
                    int dir = kb != null && kb.shiftKey.isPressed ? -1 : 1;
                    if (uiRouter != null) uiRouter.CycleUnifiedTarget(dir);
                    else combat.Cycle(dir);
                }
                if (select.WasPressedThisFrame() && Mouse.current != null)
                {
                    if (cachedCamera == null || !cachedCamera.isActiveAndEnabled) cachedCamera = Camera.main;
                    if (cachedCamera != null &&
                        (tools == null || !tools.ContainsPointer(Mouse.current.position.ReadValue())) &&
                        (skillPreview == null || !skillPreview.ContainsPointer(Mouse.current.position.ReadValue())) &&
                        (arena == null || !arena.ContainsPointer(Mouse.current.position.ReadValue())) &&
                        (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
                    {
                        Vector2 worldClick = cachedCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                        if (!TryInteractNpcAtClick(worldClick) && !Hunting)
                        {
                            uiRouter?.ClearNpcFocus();
                            combat.SelectAt(worldClick);
                        }
                    }
                }
                bool executePressed = attack.WasPressedThisFrame() ||
                    (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame));
                if (executePressed && (combat.SkillsEnabled || skillPreview == null || !skillPreview.IsPlaying))
                {
                    if (uiRouter != null && uiRouter.FocusedDropId >= 0)
                    {
                        StopAutoAttack();
                        uiRouter.TryHandleWorldInteractKey();
                    }
                    else if (autoMode != AttackMode.Manual) StopAutoAttack();
                    else if (!(uiRouter != null && uiRouter.TryHandleWorldInteractKey()) && !Hunting)
                    {
                        uiRouter?.CancelWorldApproach();
                        combat.Execute();
                    }
                }
                if (!Hunting) TickAutoAttack();
                previousAxis = axis;
                if (combat.PlayerHP <= 0 || combat.PracticeMovementLocked) { motor.ClearInput(); return; }
                if (uiRouter != null && uiRouter.HasPendingWorldApproach) return;
                if (combat.Pending)
                {
                    motor.SubmitIntent(0, false, jump.IsPressed(), jump.WasReleasedThisFrame());
                    return;
                }
            }
            if (descend.WasPressedThisFrame()) motor.RequestDrop();
            motor.SubmitIntent(axis, jump.WasPressedThisFrame(), jump.IsPressed(),
                jump.WasReleasedThisFrame(), descend.IsPressed());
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
                else if (alreadyFocused)
                {
                    uiRouter.TryHandleWorldInteractKey();
                }
                else
                {
                    uiRouter.ShowToast(false, $"Đã chọn {npc.label} · Ấn [E]/[Enter] để lại gần trò chuyện");
                }
                return true;
            }
            return false;
        }

        private bool TryHandleQuickZoneSwitch(Keyboard kb)
        {
            if (kb == null || (zoneManager == null && (zoneManager = GetComponent<Simulation.ArenaMockZoneManager>() ?? FindAnyObjectByType<Simulation.ArenaMockZoneManager>()) == null))
                return false;

            bool alt = kb.leftAltKey.isPressed || kb.rightAltKey.isPressed;
            string targetZoneId = null;
            string label = null;
            string hotkey = null;

            if (kb.f1Key.wasPressedThisFrame || (alt && kb.digit1Key.wasPressedThisFrame))
            { targetZoneId = Simulation.ArenaMockZoneManager.VanKheZoneId; label = "Vân Khê Thôn"; hotkey = "F1"; }
            else if (kb.f2Key.wasPressedThisFrame || (alt && kb.digit2Key.wasPressedThisFrame))
            { targetZoneId = Simulation.ArenaMockZoneManager.ThanhTrucVienZoneId; label = "Thanh Trúc Viện"; hotkey = "F2"; }
            else if (kb.f3Key.wasPressedThisFrame || (alt && kb.digit3Key.wasPressedThisFrame))
            { targetZoneId = Simulation.ArenaMockZoneManager.LuanVoDaiZoneId; label = "Luận Võ Đài"; hotkey = "F3"; }
            else if (kb.f4Key.wasPressedThisFrame || (alt && kb.digit4Key.wasPressedThisFrame))
            { targetZoneId = Simulation.ArenaMockZoneManager.SuongHoaZoneId; label = "Sương Hoa Nguyên"; hotkey = "F4"; }
            else if (kb.f5Key.wasPressedThisFrame || (alt && kb.digit5Key.wasPressedThisFrame))
            { targetZoneId = Simulation.ArenaMockZoneManager.TrucAnhLamZoneId; label = "Trúc Ảnh Lâm"; hotkey = "F5"; }
            else if (kb.f6Key.wasPressedThisFrame || (alt && kb.digit6Key.wasPressedThisFrame))
            { targetZoneId = Simulation.ArenaMockZoneManager.BachVanNhaiZoneId; label = "Bạch Vân Nhai"; hotkey = "F6"; }
            else if (kb.f7Key.wasPressedThisFrame || (alt && kb.digit7Key.wasPressedThisFrame))
            { targetZoneId = Simulation.ArenaMockZoneManager.XichNhamCocZoneId; label = "Xích Nham Cốc"; hotkey = "F7"; }
            else if (kb.f8Key.wasPressedThisFrame || (alt && kb.digit8Key.wasPressedThisFrame))
            { targetZoneId = Simulation.ArenaMockZoneManager.CoAnCamDiaZoneId; label = "Cổ Ấn Cấm Địa"; hotkey = "F8"; }
            else if (kb.f9Key.wasPressedThisFrame || kb.f10Key.wasPressedThisFrame || (alt && (kb.digit0Key.wasPressedThisFrame || kb.digit9Key.wasPressedThisFrame)))
            { targetZoneId = Simulation.ArenaMockZoneManager.SandboxZoneId; label = "Sân Test Chính"; hotkey = "F9"; }

            if (string.IsNullOrEmpty(targetZoneId))
                return false;

            uiRouter?.CloseAllModals();
            StopHunt();
            StopAutoAttack();
            combat?.CancelPending();
            uiRouter?.CancelWorldApproach();
            motor?.ClearInput();

            if (zoneManager.SwitchZone(targetZoneId))
                uiRouter?.ShowToast(true, $"Chuyển nhanh [{hotkey}] · {label}");
            return true;
        }

        private void OnDestroy() => map?.Dispose();
    }
}
