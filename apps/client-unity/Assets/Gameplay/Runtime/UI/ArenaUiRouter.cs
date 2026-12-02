using System;
using System.Collections.Generic;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Presentation;
using HuyenLo.Probes.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    public enum CharacterTab
    {
        Gear = 0,
        Attributes = 1,
        Skills = 2
    }

    public enum ArenaModalKind
    {
        None = 0,
        Inventory = 1,
        NpcDialogue = 2,
        Shop = 3,
        Enhance = 4,
        Transfer = 5,
        Storage = 6,
        UtilityPopover = 7,
        Death = 8
    }

    [DefaultExecutionOrder(-50)]
    public sealed class ArenaUiRouter : MonoBehaviour
    {
        [SerializeField] private ArenaUiTheme theme;
        [SerializeField] private ArenaHudView hudView;
        [SerializeField] private ArenaWorldHudOverlay worldOverlay;
        [SerializeField] private ArenaInventoryWindow inventoryWindow;
        [SerializeField] private ArenaNpcDialogueWindow dialogueWindow;
        [SerializeField] private ArenaShopWindow shopWindow;
        [SerializeField] private ArenaEnhanceWindow enhanceWindow;
        [SerializeField] private ArenaTransferWindow transferWindow;
        [SerializeField] private ArenaStorageWindow storageWindow;
        [SerializeField] private ArenaUtilityPopovers utilityPopovers;
        [SerializeField] private ArenaDeathModalWindow deathWindow;
        [SerializeField] private ArenaDevPanelView devPanel;

        [Header("Toast Banner")]
        [SerializeField] private GameObject toastRoot;
        [SerializeField] private Image toastIcon;
        [SerializeField] private TMP_Text toastText;

        private readonly List<ArenaModalKind> modalStack = new List<ArenaModalKind>();
        private readonly Dictionary<ArenaModalKind, GameObject> modalSelections = new Dictionary<ArenaModalKind, GameObject>();
        private int consumedFrame = -1;
        private float toastStartedAt;
        private float toastPreHold;
        private float toastOverflow;
        private float toastScrollDuration;
        private float toastTotalDuration;
        private ArenaEconomySession economy;
        private BambooProbeCombatSession combat;
        private BambooProbeArena arena;
        private GroundLootSession lootSession;
        private QuestSession questSession;
        private WorldInteractableSession interactableSession;
        private ArenaAudioPresenter audioPresenter;
        private Image navigationFrame;
        private GameObject navigationSelection;
        private Vector2 heldNavigationDirection;
        private float repeatNavigationAt;
        private RectTransform entryRoot;
        private TMP_InputField entryField;
        private TMP_Text entryTitle;
        private TMP_Text entryCommitLabel;
        private Image entryGlyph;
        private Func<string, bool> entryAction;
        private Action entryClosed;
        private GameObject entryReturnSelection;
        private bool npcFocusExplicit;
        private bool deathObserving;
        private bool deathModalTriggered;

        public bool HasEntryPrompt => entryRoot != null && entryRoot.gameObject.activeSelf;
        public bool IsDeathObserving => deathObserving;
        public ArenaDeathModalWindow DeathWindow => deathWindow;

        public ArenaUiTheme Theme => theme;
        public ArenaHudView HudView => hudView;
        public ArenaWorldHudOverlay WorldHud => worldOverlay;
        public ArenaEconomySession Economy => economy;
        public BambooProbeCombatSession Combat => combat;
        public BambooProbeArena Arena => arena;
        public GroundLootSession LootSession => lootSession != null ? lootSession : (lootSession = FindAnyObjectByType<GroundLootSession>());
        public QuestSession QuestSession => questSession != null ? questSession : (questSession = FindAnyObjectByType<QuestSession>());
        public WorldInteractableSession InteractableSession => interactableSession != null ? interactableSession : (interactableSession = FindAnyObjectByType<WorldInteractableSession>());
        public ArenaAudioPresenter AudioPresenter => audioPresenter != null ? audioPresenter : (audioPresenter = FindAnyObjectByType<ArenaAudioPresenter>());
        public int FocusedNpcIndex { get; private set; } = -1;
        public bool IsNpcFocusPinned => FocusedNpcIndex >= 0 && npcFocusExplicit;
        public bool ShowExitArrows { get; set; } = true;
        public bool ShowQuestArrow { get; set; } = true;
        public int TrackedQuestIndex { get; set; } = 0; // 0 = Auto (Q6 -> Q12), 1 = Q6, 2 = Q12

        public bool HasBlockingModal => modalStack.Count > 0;
        public ArenaModalKind TopModal => modalStack.Count > 0 ? modalStack[modalStack.Count - 1] : ArenaModalKind.None;
        public bool IsDevOpen => devPanel != null && devPanel.IsOpen;
        public bool ConsumedGameplayInputThisFrame => consumedFrame >= Time.frameCount;
        public string BackCommandLabel => modalStack.Count > 1 ? "Quay lại [2]" : "Đóng [2]";
        public void Back() => HandleEscape();

        public bool IsTextInputFocused
        {
            get
            {
                if (arena != null && arena.EditingDamage) return true;
                var es = EventSystem.current;
                if (es == null || es.currentSelectedGameObject == null) return false;
                return es.currentSelectedGameObject.TryGetComponent<TMP_InputField>(out var field) && field.isFocused;
            }
        }

        private void Awake()
        {
            combat = FindAnyObjectByType<BambooProbeCombatSession>();
            economy = FindAnyObjectByType<ArenaEconomySession>();
            arena = FindAnyObjectByType<BambooProbeArena>();
            lootSession = FindAnyObjectByType<GroundLootSession>();
            questSession = FindAnyObjectByType<QuestSession>();
            interactableSession = FindAnyObjectByType<WorldInteractableSession>();
            audioPresenter = FindAnyObjectByType<ArenaAudioPresenter>();
            if (theme != null && theme.bodyBold != null && theme.bodyBold.sourceFontFile != null)
                BambooProbeCombatText.LabelFont = theme.bodyBold.sourceFontFile;
            if (toastRoot != null) toastRoot.SetActive(false);
            RefreshModalVisibility();
        }

        private void OnEnable()
        {
            if (economy != null) economy.OnStateChanged += HandleEconomyChanged;
        }

        private void OnDisable()
        {
            if (economy != null) economy.OnStateChanged -= HandleEconomyChanged;
        }

        private void HandleEconomyChanged()
        {
            if (inventoryWindow != null && inventoryWindow.gameObject.activeSelf) inventoryWindow.Refresh();
            if (shopWindow != null && shopWindow.gameObject.activeSelf) shopWindow.Refresh();
            if (enhanceWindow != null && enhanceWindow.gameObject.activeSelf) enhanceWindow.Refresh();
            if (transferWindow != null && transferWindow.gameObject.activeSelf) transferWindow.Refresh();
            if (storageWindow != null && storageWindow.gameObject.activeSelf) storageWindow.Refresh();
            if (deathWindow != null && deathWindow.gameObject.activeSelf) deathWindow.Refresh(deathObserving);
            if (devPanel != null && devPanel.IsOpen) devPanel.Refresh();
            if (hudView != null) hudView.Refresh();
        }

        private void Update()
        {
            UpdateToast();
            UpdateUnifiedAutoFocus();
            UpdateDeathFlow();
            HandleWorldInteractFallback();

            // Prevent UGUI button click on HUD from leaving EventSystem selection stuck on a button.
            if (!HasBlockingModal && !IsTextInputFocused && EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
            {
                var selected = EventSystem.current.currentSelectedGameObject;
                if (!selected.TryGetComponent<TMP_InputField>(out _))
                    EventSystem.current.SetSelectedGameObject(null);
            }
            if (EventSystem.current != null)
                EventSystem.current.sendNavigationEvents = !HasBlockingModal;
            UpdateNavigationFrame();
        }

        private Transform ModalRoot => HasEntryPrompt ? entryRoot : TopModal switch
        {
            ArenaModalKind.Inventory => inventoryWindow?.transform,
            ArenaModalKind.NpcDialogue => dialogueWindow?.transform,
            ArenaModalKind.Shop => shopWindow?.NavigationRoot,
            ArenaModalKind.Enhance => enhanceWindow?.transform,
            ArenaModalKind.Transfer => transferWindow?.transform,
            ArenaModalKind.Storage => storageWindow?.transform,
            ArenaModalKind.UtilityPopover => utilityPopovers?.transform,
            ArenaModalKind.Death => deathWindow?.transform,
            _ => null
        };

        public void HandleMenuKeyboard(Keyboard keyboard)
        {
            var root = ModalRoot;
            var events = EventSystem.current;
            if (root == null || events == null) return;
            events.sendNavigationEvents = false;
            if (keyboard != null && !ConsumedGameplayInputThisFrame && HasEntryPrompt &&
                (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) &&
                events.currentSelectedGameObject == entryField.gameObject)
            {
                SubmitEntry();
                return;
            }
            if (IsTextInputFocused)
            {
                heldNavigationDirection = Vector2.zero;
                return;
            }

            var selected = events.currentSelectedGameObject;
            var current = selected != null && selected.transform.IsChildOf(root) ? selected.GetComponent<Selectable>() : null;
            if (current == null || !current.IsActive() || !current.IsInteractable())
            {
                current = FindInitialModalControl(root);
                if (current != null)
                {
                    SelectMenuControl(current);
                    UpdateNavigationFrame();
                }
            }
            if (keyboard == null || current == null || ConsumedGameplayInputThisFrame) return;

            Vector2 direction = Vector2.zero;
            if (keyboard.leftArrowKey.wasPressedThisFrame) direction = Vector2.left;
            else if (keyboard.rightArrowKey.wasPressedThisFrame) direction = Vector2.right;
            else if (keyboard.upArrowKey.wasPressedThisFrame) direction = Vector2.up;
            else if (keyboard.downArrowKey.wasPressedThisFrame) direction = Vector2.down;
            if (direction != Vector2.zero)
            {
                heldNavigationDirection = direction;
                repeatNavigationAt = Time.unscaledTime + 0.28f;
            }
            else if (heldNavigationDirection != Vector2.zero)
            {
                bool held = heldNavigationDirection.x < 0f ? keyboard.leftArrowKey.isPressed :
                    heldNavigationDirection.x > 0f ? keyboard.rightArrowKey.isPressed :
                    heldNavigationDirection.y > 0f ? keyboard.upArrowKey.isPressed : keyboard.downArrowKey.isPressed;
                if (!held) heldNavigationDirection = Vector2.zero;
                else if (Time.unscaledTime >= repeatNavigationAt)
                {
                    direction = heldNavigationDirection;
                    repeatNavigationAt = Time.unscaledTime + 0.09f;
                }
            }
            if (direction != Vector2.zero)
            {
                if (direction.y != 0f && current.TryGetComponent<ScrollRect>(out var scroll) &&
                    scroll.content != null && scroll.viewport != null &&
                    scroll.content.rect.height > scroll.viewport.rect.height)
                {
                    float position = scroll.verticalNormalizedPosition;
                    float nextPosition = Mathf.Clamp01(position + direction.y * 32f / (scroll.content.rect.height - scroll.viewport.rect.height));
                    if (!Mathf.Approximately(position, nextPosition))
                    {
                        scroll.verticalNormalizedPosition = nextPosition;
                        return;
                    }
                }
                var next = FindMenuNeighbour(root, current, direction);
                if (next == null) return;
                SelectMenuControl(next);
                if (direction.x != 0 && (current.name.StartsWith("Tab") || current.name.EndsWith("Tab") || current.name.StartsWith("Mode")) &&
                    next.transform.parent == current.transform.parent && next is Button tab)
                    tab.onClick.Invoke();
                if ((TopModal is ArenaModalKind.Shop or ArenaModalKind.Inventory or ArenaModalKind.Enhance or ArenaModalKind.Storage) &&
                    next.TryGetComponent<ItemSlotView>(out var slot))
                    slot.button.onClick.Invoke();
                else if (TopModal == ArenaModalKind.Inventory &&
                         (next.name.StartsWith("ActiveSkill_") || next.name.StartsWith("PassiveSkill_")) &&
                         next is Button skillRowBtn)
                    skillRowBtn.onClick.Invoke();

                var revealTarget = events.currentSelectedGameObject != null
                    ? events.currentSelectedGameObject.GetComponent<Selectable>() ?? next
                    : next;
                RevealSelection(revealTarget);
                UpdateNavigationFrame();
            }
            else if (keyboard.digit1Key.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                if (current is TMP_InputField field) field.ActivateInputField();
                else if (TopModal == ArenaModalKind.Inventory && current.name.StartsWith("ActiveSkill_"))
                    inventoryWindow.ConfirmActiveSkill();
                else if (current.TryGetComponent<ItemSlotView>(out var slot))
                {
                    switch (TopModal)
                    {
                        case ArenaModalKind.Shop: shopWindow.OpenItemActions(slot); break;
                        case ArenaModalKind.Inventory: inventoryWindow.ConfirmFromSlot(slot); break;
                        case ArenaModalKind.Enhance: enhanceWindow.ConfirmFromSlot(slot); break;
                        case ArenaModalKind.Transfer: transferWindow.ConfirmFromSlot(slot); break;
                        case ArenaModalKind.Storage: storageWindow.ConfirmFromSlot(slot); break;
                    }
                }
                else ExecuteEvents.Execute(current.gameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
            }
        }

        private void SelectInitialModalControl()
        {
            var events = EventSystem.current;
            if (events == null) return;
            if (HasEntryPrompt && entryField != null && entryField.IsActive() && entryField.IsInteractable())
            {
                SelectMenuControl(entryField);
                entryField.ActivateInputField();
                UpdateNavigationFrame();
                return;
            }
            var root = ModalRoot;
            if (root == null) return;
            var target = FindInitialModalControl(root);
            if (target != null)
            {
                SelectMenuControl(target);
                UpdateNavigationFrame();
            }
        }

        private Selectable FindInitialModalControl(Transform root)
        {
            if (HasEntryPrompt && entryField != null && entryField.IsActive() && entryField.IsInteractable())
                return entryField;

            var candidates = root.GetComponentsInChildren<Selectable>();
            bool IsUsable(Selectable c) => c != null && c.IsActive() && c.IsInteractable() && !(c is Scrollbar);

            switch (TopModal)
            {
                case ArenaModalKind.Inventory:
                {
                    var tab = inventoryWindow != null ? inventoryWindow.ActiveTab : CharacterTab.Gear;
                    string wantedName = tab switch
                    {
                        CharacterTab.Attributes => "Add1",
                        CharacterTab.Skills => "ActiveSkill_",
                        _ => "BagSlot_0"
                    };
                    string fallbackTab = tab switch
                    {
                        CharacterTab.Attributes => "TabAttr",
                        CharacterTab.Skills => "TabSkills",
                        _ => "TabGear"
                    };
                    Selectable fallbackControl = null;
                    foreach (var c in candidates)
                    {
                        if (!IsUsable(c)) continue;
                        if (tab == CharacterTab.Skills ? c.name.StartsWith(wantedName) : c.name == wantedName)
                            return c;
                        if (fallbackControl == null && c.name == fallbackTab)
                            fallbackControl = c;
                    }
                    if (fallbackControl != null) return fallbackControl;
                    break;
                }
                case ArenaModalKind.Shop:
                    if (shopWindow != null && shopWindow.NavigationRoot != shopWindow.transform)
                    {
                        foreach (var c in candidates)
                            if (IsUsable(c) && c.name == "TradeOne") return c;
                    }
                    else
                    {
                        foreach (var c in candidates)
                            if (IsUsable(c) && c.name == "BuyTab") return c;
                    }
                    break;
                case ArenaModalKind.Storage:
                {
                    Selectable withdrawTab = null;
                    foreach (var c in candidates)
                    {
                        if (!IsUsable(c)) continue;
                        if (c.name is "WithdrawTab" or "DepositTab" && c is Button tabBtn &&
                            theme != null && tabBtn.image != null && tabBtn.image.sprite == theme.tabActive)
                            return c;
                        if (c.name == "WithdrawTab") withdrawTab = c;
                    }
                    if (withdrawTab != null) return withdrawTab;
                    break;
                }
                case ArenaModalKind.Enhance:
                    foreach (var c in candidates)
                        if (IsUsable(c) && c.name.StartsWith("EnhSlot_") && c.TryGetComponent<ItemSlotView>(out _))
                            return c;
                    break;
                case ArenaModalKind.Transfer:
                {
                    Selectable backEnhance = null;
                    foreach (var c in candidates)
                    {
                        if (!IsUsable(c)) continue;
                        if (c.name.StartsWith("TrSlot_") && c.TryGetComponent<ItemSlotView>(out _))
                            return c;
                        if (c.name == "BackEnhance") backEnhance = c;
                    }
                    if (backEnhance != null) return backEnhance;
                    break;
                }
                case ArenaModalKind.NpcDialogue:
                case ArenaModalKind.Death:
                    foreach (var c in candidates)
                        if (IsUsable(c) && c is Button && !c.name.StartsWith("Close"))
                            return c;
                    break;
                case ArenaModalKind.UtilityPopover:
                {
                    Selectable firstBtn = null;
                    foreach (var c in candidates)
                    {
                        if (!IsUsable(c)) continue;
                        if (c.name == "ComposeChat") return c;
                        if (firstBtn == null && c is Button && !c.name.StartsWith("Close"))
                            firstBtn = c;
                    }
                    if (firstBtn != null) return firstBtn;
                    break;
                }
            }

            Selectable fallback = null;
            foreach (var c in candidates)
            {
                if (!IsUsable(c)) continue;
                if (!c.name.StartsWith("Close")) return c;
                if (fallback == null) fallback = c;
            }
            return fallback;
        }

        private static void SelectMenuControl(Selectable control)
        {
            if (control is TMP_InputField field) field.shouldActivateOnSelect = false;
            control.Select();
        }

        private static Selectable FindMenuNeighbour(Transform root, Selectable current, Vector2 direction)
        {
            Canvas.ForceUpdateCanvases();
            var currentRect = (RectTransform)current.transform;
            var origin = root.InverseTransformPoint(currentRect.TransformPoint(currentRect.rect.center));
            Selectable best = null;
            float bestScore = float.PositiveInfinity;
            bool shopTab = current.name is "BuyTab" or "SellTab";
            bool storageTab = current.name is "WithdrawTab" or "DepositTab";
            foreach (var candidate in root.GetComponentsInChildren<Selectable>())
            {
                if (candidate == current || candidate is Scrollbar || !candidate.IsActive() || !candidate.IsInteractable()) continue;
                if ((shopTab || storageTab) && direction.y < 0 && candidate.GetComponent<ItemSlotView>() == null) continue;
                if (shopTab && direction.x != 0 && candidate.name is not ("BuyTab" or "SellTab")) continue;
                var rect = (RectTransform)candidate.transform;
                Vector2 offset = root.InverseTransformPoint(rect.TransformPoint(rect.rect.center)) - origin;
                float forward = Vector2.Dot(offset, direction);
                if (forward < 1f) continue;
                float sideways = Mathf.Abs(direction.x * offset.y - direction.y * offset.x);
                float score = forward + sideways * 3f;
                if (score >= bestScore) continue;
                best = candidate;
                bestScore = score;
            }
            if (best == null && direction.x != 0f && (current.name.StartsWith("NpcAction_") || current.name.StartsWith("QuestOpt_") || current.name.StartsWith("DeathAction_")) && current.transform.parent != null)
            {
                var siblingActions = new List<Selectable>();
                for (int i = 0; i < current.transform.parent.childCount; i++)
                {
                    if (current.transform.parent.GetChild(i).TryGetComponent<Selectable>(out var sib) &&
                        sib.IsActive() && sib.IsInteractable())
                        siblingActions.Add(sib);
                }
                if (siblingActions.Count >= 2)
                    return direction.x < 0f ? siblingActions[siblingActions.Count - 1] : siblingActions[0];
            }
            if (best == null && direction.y != 0f && current.name.StartsWith("MenuOption_") && current.transform.parent != null)
            {
                var siblingOptions = new List<Selectable>();
                for (int i = 0; i < current.transform.parent.childCount; i++)
                {
                    if (current.transform.parent.GetChild(i).TryGetComponent<Selectable>(out var sib) &&
                        sib.name.StartsWith("MenuOption_") && sib.IsActive() && sib.IsInteractable())
                        siblingOptions.Add(sib);
                }
                if (siblingOptions.Count >= 2)
                    return direction.y > 0f ? siblingOptions[siblingOptions.Count - 1] : siblingOptions[0];
            }
            return best;
        }

        private static void RevealSelection(Selectable selected)
        {
            if (selected == null) return;
            var scroll = selected.GetComponentInParent<ScrollRect>();
            if (scroll == null || scroll.viewport == null || scroll.content == null || !scroll.vertical) return;
            var viewport = scroll.viewport;
            var row = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, selected.transform);
            float hidden = scroll.content.rect.height - viewport.rect.height;
            if (hidden <= 0) return;
            float delta = row.min.y < viewport.rect.yMin ? viewport.rect.yMin - row.min.y :
                row.max.y > viewport.rect.yMax ? viewport.rect.yMax - row.max.y : 0f;
            if (delta != 0f) scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition - delta / hidden);
        }

        private static bool IsTabControl(GameObject obj) => obj != null && obj.name is
            "TabGear" or "TabAttr" or "TabSkills" or
            "BuyTab" or "SellTab" or
            "WithdrawTab" or "DepositTab" or
            "ModeSrc" or "ModeDst";

        private void UpdateNavigationFrame()
        {
            var selected = HasBlockingModal ? EventSystem.current?.currentSelectedGameObject : null;
            if (selected != null && IsTabControl(selected))
            {
                navigationSelection = selected;
                if (navigationFrame != null) navigationFrame.enabled = false;
                return;
            }
            if (selected == navigationSelection && (selected == null || (navigationFrame != null && navigationFrame.enabled))) return;
            navigationSelection = selected;
            if (selected == null || theme == null || (theme.keyboardFocus == null && theme.arenaFocus == null))
            {
                if (navigationFrame != null) navigationFrame.enabled = false;
                return;
            }

            bool useCornerFocus = selected.TryGetComponent<ItemSlotView>(out _) ||
                                  selected.GetComponent<Button>() != null;
            Sprite focusSprite = useCornerFocus
                ? (theme.keyboardFocus != null ? theme.keyboardFocus : theme.arenaFocus)
                : (theme.arenaFocus != null ? theme.arenaFocus : theme.keyboardFocus);

            if (navigationFrame == null)
            {
                navigationFrame = ArenaUiStyle.CreateSlicedImage("MenuFocus", selected.transform, focusSprite, 1f);
                navigationFrame.raycastTarget = false;
                navigationFrame.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            }
            navigationFrame.sprite = focusSprite;
            navigationFrame.type = focusSprite != null && focusSprite.border != Vector4.zero
                ? Image.Type.Sliced
                : Image.Type.Simple;
            navigationFrame.rectTransform.SetParent(selected.transform, false);
            navigationFrame.rectTransform.SetAsLastSibling();
            if (useCornerFocus && focusSprite == theme.keyboardFocus)
                ArenaUiStyle.Stretch(navigationFrame.rectTransform, 0f, 0f, 0f, 0f);
            else
                ArenaUiStyle.Stretch(navigationFrame.rectTransform, 1f, 1f, 1f, 1f);
            navigationFrame.enabled = true;
        }

        private void HandleWorldInteractFallback()
        {
            if (HasBlockingModal || HasEntryPrompt || IsTextInputFocused || ConsumedGameplayInputThisFrame) return;
            if (combat == null || !combat.enabled || !combat.CombatEnabled || combat.PlayerHP <= 0) return;
            if (combat.TryGetComponent<BambooProbeInput>(out var probeInput) &&
                (!probeInput.enabled || probeInput.AutoMode != BambooProbeInput.AttackMode.Manual))
                return;

            var kb = Keyboard.current;
            if (kb == null || !(kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                return;

            // Let BambooProbeInput handle focused/in-range NPCs cleanly; intercept only when ground loot or world interactables apply.
            if (FocusedNpcIndex >= 0 || (economy != null && economy.TryFindNearestNpcInRange(out _, out _) && combat.Focus < 0))
                return;

            Vector2 playerPos = combat.transform.position;
            var loot = LootSession;
            if (loot != null && loot.FindNearestInteractable(playerPos) != null)
            {
                bool ok = loot.TryPickupNearest(out string msg);
                if (!string.IsNullOrEmpty(msg)) ShowToast(ok, msg);
                MarkGameplayInputConsumed();
                return;
            }

            var worldInter = InteractableSession;
            if (worldInter != null && worldInter.FindNearestInteractable(playerPos) != null)
            {
                bool ok = worldInter.TryInteractNearest(out string msg);
                if (!string.IsNullOrEmpty(msg)) ShowToast(ok, msg);
                MarkGameplayInputConsumed();
            }
        }

        public bool TryHandleWorldInteractKey()
        {
            if (combat == null || combat.PlayerHP <= 0) return false;
            if (FocusedNpcIndex >= 0 && economy != null)
            {
                var focusedNpc = (NpcId)FocusedNpcIndex;
                if (economy.IsWithinNpcRange(focusedNpc))
                    OpenNpcDialogue(focusedNpc);
                else
                    ShowToast(false, "Hãy lại gần NPC để tương tác");
                return true;
            }
            if (economy != null && economy.TryFindNearestNpcInRange(out var npcId, out _) && combat.Focus < 0)
            {
                OpenNpcDialogue(npcId);
                return true;
            }

            Vector2 playerPos = combat.transform.position;
            var loot = LootSession;
            if (loot != null && loot.FindNearestInteractable(playerPos) != null)
            {
                bool ok = loot.TryPickupNearest(out string msg);
                if (!string.IsNullOrEmpty(msg)) ShowToast(ok, msg);
                return true;
            }

            var worldInter = InteractableSession;
            if (worldInter != null && worldInter.FindNearestInteractable(playerPos) != null)
            {
                bool ok = worldInter.TryInteractNearest(out string msg);
                if (!string.IsNullOrEmpty(msg)) ShowToast(ok, msg);
                return true;
            }

            return false;
        }

        public void MarkGameplayInputConsumed()
        {
            consumedFrame = Time.frameCount + 1;
        }

        public void OpenEntryPrompt(string title, string initialValue, bool numeric, string commitLabel,
            Func<string, bool> submit, Action closed = null)
        {
            if (HasEntryPrompt) return;
            if (entryRoot == null) BuildEntryPrompt();
            entryReturnSelection = EventSystem.current?.currentSelectedGameObject;
            entryAction = submit;
            entryClosed = closed;
            entryTitle.text = title;
            entryCommitLabel.text = commitLabel;
            entryField.contentType = numeric ? TMP_InputField.ContentType.IntegerNumber : TMP_InputField.ContentType.Standard;
            entryField.characterLimit = numeric ? 4 : 200;
            if (entryField.placeholder is TMP_Text ph)
                ph.text = numeric ? "Nhập số lượng..." : "Nhập nội dung...";
            entryField.SetTextWithoutNotify(initialValue ?? "");
            entryGlyph.gameObject.SetActive(numeric && entryGlyph.sprite != null);
            entryRoot.gameObject.SetActive(true);
            SyncBottomHudVisibility();
            entryField.Select();
            entryField.ActivateInputField();
            CollapseEntrySelectionToEnd();
            UpdateNavigationFrame();
            MarkGameplayInputConsumed();
        }

        private void CollapseEntrySelectionToEnd()
        {
            if (entryField == null) return;
            int end = entryField.text != null ? entryField.text.Length : 0;
            entryField.caretPosition = end;
            entryField.selectionAnchorPosition = end;
            entryField.selectionFocusPosition = end;
            entryField.stringPosition = end;
            entryField.selectionStringAnchorPosition = end;
            entryField.selectionStringFocusPosition = end;
        }

        private void BuildEntryPrompt()
        {
            entryRoot = ArenaUiStyle.CreateRect("ArenaEntryPrompt", transform);
            ArenaUiStyle.Stretch(entryRoot);
            var canvas = entryRoot.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 550;
            entryRoot.gameObject.AddComponent<GraphicRaycaster>();
            var backdrop = entryRoot.gameObject.AddComponent<Image>();
            backdrop.color = new Color(0.06f, 0.04f, 0.08f, 0.28f);

            var frame = ArenaUiStyle.CreateSlicedImage("EntryFrame", entryRoot, theme.panel, 1f).rectTransform;
            frame.anchorMin = new Vector2(0.15f, 0f);
            frame.anchorMax = new Vector2(0.85f, 0f);
            frame.pivot = new Vector2(0.5f, 0f);
            frame.anchoredPosition = new Vector2(0f, 52f);
            frame.sizeDelta = new Vector2(0f, 94f);
            entryTitle = ArenaUiStyle.CreateText("EntryTitle", frame, theme, "", 17f, ArenaUiStyle.TextGold,
                TextAlignmentOptions.MidlineLeft, bold: true, title: true);
            ArenaUiStyle.Stretch(entryTitle.rectTransform, 22f, 48f, 22f, 8f);
            entryGlyph = ArenaUiStyle.CreateRect("QuantityGlyph", frame).gameObject.AddComponent<Image>();
            entryGlyph.sprite = theme.arenaQuantity;
            entryGlyph.preserveAspect = true;
            entryGlyph.raycastTarget = false;
            entryGlyph.rectTransform.anchorMin = entryGlyph.rectTransform.anchorMax = new Vector2(1f, 1f);
            entryGlyph.rectTransform.anchoredPosition = new Vector2(-34f, -23f);
            entryGlyph.rectTransform.sizeDelta = new Vector2(21f, 16f);

            var row = ArenaUiStyle.CreateRect("EntryRow", frame);
            ArenaUiStyle.Stretch(row, 20f, 14f, 20f, 48f);
            entryField = ArenaUiStyle.CreateInputField("EntryField", row, theme, "", 0f, 32f);
            entryField.shouldActivateOnSelect = false;
            entryField.onFocusSelectAll = false;
            entryField.restoreOriginalTextOnEscape = false;
            ArenaUiStyle.Stretch(entryField.GetComponent<RectTransform>());
            var commands = ArenaUiStyle.CreateWindowCommands(frame);
            ArenaUiStyle.CreateWindowCommand("CancelEntry", commands, theme, "Quay lại [2]", 122f, true, CloseEntry);
            var commit = ArenaUiStyle.CreateWindowCommand("CommitEntry", commands, theme, "", 132f, false, SubmitEntry);
            if (theme.arenaKey != null)
            {
                commit.image.sprite = theme.arenaKey;
                commit.image.type = Image.Type.Sliced;
                commit.transition = Selectable.Transition.ColorTint;
            }
            entryCommitLabel = commit.GetComponentInChildren<TMP_Text>();
        }

        private void SubmitEntry()
        {
            if (!HasEntryPrompt || entryAction == null) return;
            bool accepted = entryAction(entryField.text.Trim());
            if (accepted) CloseEntry();
            else
            {
                entryField.ActivateInputField();
                CollapseEntrySelectionToEnd();
            }
        }

        private void CloseEntry()
        {
            if (!HasEntryPrompt) return;
            entryRoot.gameObject.SetActive(false);
            entryAction = null;
            var closed = entryClosed;
            entryClosed = null;
            if (entryReturnSelection != null && entryReturnSelection.activeInHierarchy && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(entryReturnSelection);
            entryReturnSelection = null;
            closed?.Invoke();
            if (HasBlockingModal && (EventSystem.current == null || EventSystem.current.currentSelectedGameObject == null ||
                                     !EventSystem.current.currentSelectedGameObject.activeInHierarchy))
                SelectInitialModalControl();
            SyncBottomHudVisibility();
            UpdateNavigationFrame();
            MarkGameplayInputConsumed();
        }

        public void ShowToast(ActionResult result) => ShowToast(result.ok, result.message);

        public void ShowToast(bool success, string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            utilityPopovers?.AppendSystemLog(message);
            if (toastRoot == null || toastText == null) return;

            toastRoot.SetActive(true);
            toastText.textWrappingMode = TextWrappingModes.NoWrap;
            toastText.overflowMode = TextOverflowModes.Overflow;
            toastText.text = message.Replace('\n', ' ');

            if (toastIcon != null && theme != null)
            {
                toastIcon.sprite = success ? theme.check : theme.cross;
                toastIcon.gameObject.SetActive(toastIcon.sprite != null);
            }

            Canvas.ForceUpdateCanvases();
            toastText.ForceMeshUpdate();
            var viewport = toastText.transform.parent as RectTransform;
            float viewportWidth = viewport != null && viewport.rect.width > 10f ? viewport.rect.width : 404f;
            float textWidth = toastText.preferredWidth;
            toastText.rectTransform.sizeDelta = new Vector2(Mathf.Max(viewportWidth, textWidth + 8f), 26f);

            toastOverflow = Mathf.Max(0f, textWidth - viewportWidth + 12f);
            toastScrollDuration = toastOverflow > 0f ? toastOverflow / 68f : 0f;
            const float slideIn = 0.18f;
            toastPreHold = toastOverflow > 0f ? 1.45f : 0.55f;
            float postHold = toastOverflow > 0f ? 0.90f : 1.9f;
            const float slideOut = 0.18f;
            toastTotalDuration = slideIn + toastPreHold + toastScrollDuration + postHold + slideOut;
            toastStartedAt = Time.unscaledTime;
            UpdateToast();
        }

        private void UpdateToast()
        {
            if (toastRoot == null || !toastRoot.activeSelf) return;
            float elapsed = Time.unscaledTime - toastStartedAt;
            if (elapsed >= toastTotalDuration)
            {
                toastRoot.SetActive(false);
                return;
            }

            const float slideIn = 0.18f;
            const float slideOut = 0.18f;
            float outStart = toastTotalDuration - slideOut;

            float y;
            if (elapsed < slideIn)
                y = Mathf.Lerp(-42f, 14f, Mathf.SmoothStep(0f, 1f, elapsed / slideIn));
            else if (elapsed >= outStart)
                y = Mathf.Lerp(14f, -42f, Mathf.SmoothStep(0f, 1f, (elapsed - outStart) / slideOut));
            else
                y = 14f;

            if (toastRoot.transform is RectTransform bannerRt)
                bannerRt.anchoredPosition = new Vector2(0f, y);

            if (toastText != null)
            {
                var viewport = toastText.transform.parent as RectTransform;
                float viewportWidth = viewport != null && viewport.rect.width > 10f ? viewport.rect.width : 404f;
                float x;
                if (toastOverflow <= 0f)
                {
                    x = Mathf.Max(0f, (viewportWidth - toastText.preferredWidth) * 0.5f);
                }
                else
                {
                    float scrollStart = slideIn + toastPreHold;
                    float scrollEnd = scrollStart + toastScrollDuration;
                    float t = toastScrollDuration > 0.001f ? Mathf.Clamp01((elapsed - scrollStart) / toastScrollDuration) : 1f;
                    x = elapsed <= scrollStart ? 0f : elapsed >= scrollEnd ? -toastOverflow : Mathf.Lerp(0f, -toastOverflow, t);
                }
                toastText.rectTransform.anchoredPosition = new Vector2(x, 0f);
            }
        }

        public void ToggleInventory(bool openAttributesTab)
            => ToggleInventory(openAttributesTab ? CharacterTab.Attributes : CharacterTab.Gear);

        public void ToggleInventory(CharacterTab initialTab = CharacterTab.Gear)
        {
            if (TopModal == ArenaModalKind.Inventory)
            {
                if (inventoryWindow != null && inventoryWindow.ActiveTab != initialTab)
                {
                    inventoryWindow.ShowTab(initialTab);
                    UpdateNavigationFrame();
                    return;
                }
                CloseTopModal();
                return;
            }
            modalStack.Clear();
            modalSelections.Clear();
            modalStack.Add(ArenaModalKind.Inventory);
            RefreshModalVisibility();
            if (inventoryWindow != null) inventoryWindow.Open(initialTab);
            SelectInitialModalControl();
            MarkGameplayInputConsumed();
        }

        public void OpenUtility(UtilityPopoverKind kind, bool returnToInventory = false)
        {
            if (kind == UtilityPopoverKind.None) return;
            if (TopModal == ArenaModalKind.UtilityPopover)
            {
                if (utilityPopovers.ActiveKind == kind) CloseTopModal();
                else
                {
                    CloseEntry();
                    if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                    utilityPopovers.Open(kind);
                    SelectInitialModalControl();
                    MarkGameplayInputConsumed();
                }
                return;
            }
            if (returnToInventory && TopModal == ArenaModalKind.Inventory)
                RememberSelection();
            else
            {
                modalStack.Clear();
                modalSelections.Clear();
            }
            modalStack.Add(ArenaModalKind.UtilityPopover);
            RefreshModalVisibility();
            if (utilityPopovers != null) utilityPopovers.Open(kind);
            SelectInitialModalControl();
            MarkGameplayInputConsumed();
        }

        private void UpdateUnifiedAutoFocus()
        {
            const float NpcAutoFocusRange = 2.4f;
            if (FocusedNpcIndex >= 0 && npcFocusExplicit)
            {
                var npcView = arena != null && arena.Npcs != null && FocusedNpcIndex < arena.Npcs.Length
                    ? arena.Npcs[FocusedNpcIndex].view : null;
                if ((combat != null && combat.Focus >= 0) || npcView == null || economy == null ||
                    Vector2.Distance(economy.transform.position, npcView.transform.position) > 9f)
                    ClearNpcFocus();
                return;
            }

            if (combat == null || !combat.enabled || !combat.CombatEnabled || HasBlockingModal || economy == null) return;
            if (combat.Selection == BambooProbeCombatSession.FocusMode.Explicit || npcFocusExplicit) return;
            if (combat.PlayerActing || combat.Pending) return;
            if (combat.AcquireMode == BambooProbeCombatSession.FocusAcquireMode.AttackToLock &&
                combat.Focus < 0 && FocusedNpcIndex < 0)
                return;

            int nearestNpc = -1;
            float npcDist = float.MaxValue;
            if (arena != null && arena.Npcs != null)
            {
                Vector2 pPos = economy.transform.position;
                for (int i = 0; i < arena.Npcs.Length; i++)
                {
                    var view = arena.Npcs[i].view;
                    if (view == null) continue;
                    float d = Vector2.Distance(pPos, view.transform.position);
                    if (d <= NpcAutoFocusRange && d < npcDist)
                    {
                        npcDist = d;
                        nearestNpc = i;
                    }
                }
            }

            bool hasAutoMob = combat.TryGetNearestAutoMob(out int nearestMob, out float mobDist);
            if (nearestNpc >= 0)
            {
                float effectiveMobDist = combat.Focus >= 0 && combat.Mobs != null && combat.Focus < combat.Mobs.Length && combat.Mobs[combat.Focus].hp > 0
                    ? Vector2.Distance(economy.transform.position, combat.Mobs[combat.Focus].position)
                    : (hasAutoMob ? mobDist : float.MaxValue);
                if (npcDist + 0.25f < effectiveMobDist)
                {
                    combat.ReleaseAutoFocusForNpc();
                    FocusedNpcIndex = nearestNpc;
                    npcFocusExplicit = false;
                    combat.SetNpcFocusActive(true);
                    return;
                }
            }

            if (FocusedNpcIndex >= 0 && !npcFocusExplicit)
                ClearNpcFocus();
        }

        public void CycleUnifiedTarget(int direction)
        {
            if (combat == null) return;
            var candidates = new List<(bool isNpc, int index, float x)>();
            Vector2 pPos = combat.transform.position;

            if (arena != null && arena.Npcs != null)
            {
                for (int i = 0; i < arena.Npcs.Length; i++)
                {
                    var view = arena.Npcs[i].view;
                    if (view == null) continue;
                    if (Vector2.Distance(pPos, view.transform.position) <= 5f)
                        candidates.Add((true, i, view.transform.position.x));
                }
            }

            var mobs = combat.Mobs;
            if (mobs != null)
            {
                for (int i = 0; i < mobs.Length; i++)
                {
                    var m = mobs[i];
                    if (m.hp <= 0) continue;
                    if (Mathf.Max(Mathf.Abs(pPos.x - m.position.x), Mathf.Abs(pPos.y - m.position.y)) <= 12f)
                        candidates.Add((false, i, m.position.x));
                }
            }

            if (candidates.Count == 0) return;
            candidates.Sort((a, b) =>
            {
                int cmpX = a.x.CompareTo(b.x);
                if (cmpX != 0) return cmpX;
                int cmpKind = a.isNpc.CompareTo(b.isNpc);
                return cmpKind != 0 ? cmpKind : a.index.CompareTo(b.index);
            });

            int curIdx = -1;
            if (FocusedNpcIndex >= 0)
                curIdx = candidates.FindIndex(c => c.isNpc && c.index == FocusedNpcIndex);
            else if (combat.Focus >= 0)
                curIdx = candidates.FindIndex(c => !c.isNpc && c.index == combat.Focus);

            int step = direction < 0 ? -1 : 1;
            int nextIdx = curIdx < 0
                ? (step > 0 ? 0 : candidates.Count - 1)
                : (curIdx + step + candidates.Count) % candidates.Count;
            var chosen = candidates[nextIdx];
            if (chosen.isNpc)
            {
                FocusNpc(chosen.index, explicitFocus: true);
            }
            else
            {
                ClearNpcFocus();
                combat.Select(chosen.index, BambooProbeCombatSession.FocusMode.Explicit);
            }
        }

        public void FocusNpc(int npcIndex, bool explicitFocus = true)
        {
            if (arena == null || arena.Npcs == null || npcIndex < 0 || npcIndex >= arena.Npcs.Length)
            {
                ClearNpcFocus();
                return;
            }
            FocusedNpcIndex = npcIndex;
            npcFocusExplicit = explicitFocus;
            if (explicitFocus)
            {
                combat?.CancelPending();
                combat?.ClearFocus();
                if (combat != null) combat.SetNpcFocusActive(true);
            }
        }

        public void ClearNpcFocus()
        {
            FocusedNpcIndex = -1;
            npcFocusExplicit = false;
            if (combat != null) combat.SetNpcFocusActive(false);
        }

        public void OpenNpcDialogue(NpcId npcId)
        {
            int idx = (int)npcId;
            if (arena == null || arena.Npcs == null || idx < 0 || idx >= arena.Npcs.Length) return;
            bool keepPinned = FocusedNpcIndex == idx && npcFocusExplicit;
            FocusedNpcIndex = idx;
            npcFocusExplicit = keepPinned;
            combat?.CancelPending();
            combat?.ReleaseAutoFocusForNpc();
            if (combat != null) combat.SetNpcFocusActive(true);

            var view = arena.Npcs[FocusedNpcIndex].view;
            if (view != null && economy != null)
                view.flipX = economy.transform.position.x < view.transform.position.x;
            modalStack.Clear();
            modalSelections.Clear();
            modalStack.Add(ArenaModalKind.NpcDialogue);
            RefreshModalVisibility();
            if (dialogueWindow != null) dialogueWindow.Open(npcId);
            SelectInitialModalControl();
            MarkGameplayInputConsumed();
        }

        public void Speak(NpcId npcId, string line)
        {
            if (economy == null || !economy.IsWithinNpcRange(npcId))
            {
                ShowToast(false, "Hãy lại gần để trò chuyện.");
                return;
            }
            CloseTopModal();
            worldOverlay?.ShowNpcSpeech((int)npcId, line);
        }

        public void OpenShop(NpcId npcId)
        {
            if (TopModal == ArenaModalKind.NpcDialogue) modalStack.Clear();
            PushSubModal(ArenaModalKind.Shop);
            if (shopWindow != null) shopWindow.Open(npcId);
            SelectInitialModalControl();
        }

        public void OpenEnhance()
        {
            if (TopModal == ArenaModalKind.NpcDialogue) modalStack.Clear();
            PushSubModal(ArenaModalKind.Enhance);
            if (enhanceWindow != null) enhanceWindow.Open();
            SelectInitialModalControl();
        }

        public void OpenTransfer()
        {
            if (TopModal == ArenaModalKind.NpcDialogue) modalStack.Clear();
            PushSubModal(ArenaModalKind.Transfer);
            if (transferWindow != null) transferWindow.Open();
            SelectInitialModalControl();
        }

        public void OpenStorage()
        {
            if (TopModal == ArenaModalKind.NpcDialogue) modalStack.Clear();
            PushSubModal(ArenaModalKind.Storage);
            if (storageWindow != null) storageWindow.Open();
            SelectInitialModalControl();
        }

        private void PushSubModal(ArenaModalKind kind)
        {
            RememberSelection();
            modalStack.Remove(kind);
            modalStack.Add(kind);
            RefreshModalVisibility();
            MarkGameplayInputConsumed();
        }

        private void RememberSelection()
        {
            if (TopModal == ArenaModalKind.None) return;
            var selected = EventSystem.current?.currentSelectedGameObject;
            if (selected != null) modalSelections[TopModal] = selected;
        }

        public void CloseTopModal()
        {
            CloseEntry();
            if (modalStack.Count == 0) return;
            modalSelections.Remove(TopModal);
            modalStack.RemoveAt(modalStack.Count - 1);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            RefreshModalVisibility();
            if (EventSystem.current != null && modalSelections.TryGetValue(TopModal, out var selected) &&
                selected != null && selected.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(selected);
                UpdateNavigationFrame();
            }
            else if (HasBlockingModal)
            {
                SelectInitialModalControl();
            }
            else
            {
                UpdateNavigationFrame();
            }
            MarkGameplayInputConsumed();
        }

        public void CloseAllModals()
        {
            CloseEntry();
            if (modalStack.Count == 0) return;
            modalStack.Clear();
            modalSelections.Clear();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            RefreshModalVisibility();
            UpdateNavigationFrame();
            MarkGameplayInputConsumed();
        }

        public void ToggleDevPanel()
        {
            if (devPanel == null) return;
            devPanel.SetOpen(!devPanel.IsOpen);
            MarkGameplayInputConsumed();
        }

        public void SetDevPanelOpen(bool open)
        {
            if (devPanel == null) return;
            devPanel.SetOpen(open);
            if (inventoryWindow != null && inventoryWindow.gameObject.activeSelf)
                inventoryWindow.Refresh();
        }

        public bool HandleEscapeAll()
        {
            if (HasEntryPrompt)
                CloseEntry();
            if (TopModal == ArenaModalKind.Death)
            {
                EnterDeathObserveMode();
                return true;
            }
            if (IsTextInputFocused && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            if (HasBlockingModal)
            {
                CloseAllModals();
                if (IsDevOpen) SetDevPanelOpen(false);
                return true;
            }
            if (IsDevOpen)
            {
                SetDevPanelOpen(false);
                MarkGameplayInputConsumed();
                return true;
            }
            if (deathObserving && combat != null && combat.CombatEnabled && combat.PlayerHP <= 0)
            {
                ReopenDeathModalFromObserve();
                return true;
            }
            return false;
        }

        public bool HandleEscape()
        {
            if (HasEntryPrompt)
            {
                CloseEntry();
                return true;
            }
            if (TopModal == ArenaModalKind.Shop && shopWindow.CancelItemActions())
            {
                MarkGameplayInputConsumed();
                return true;
            }
            if (IsTextInputFocused)
            {
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                MarkGameplayInputConsumed();
                return true;
            }
            if (TopModal == ArenaModalKind.Death)
            {
                EnterDeathObserveMode();
                return true;
            }
            if (HasBlockingModal)
            {
                CloseTopModal();
                return true;
            }
            if (IsDevOpen)
            {
                SetDevPanelOpen(false);
                MarkGameplayInputConsumed();
                return true;
            }
            if (deathObserving && combat != null && combat.CombatEnabled && combat.PlayerHP <= 0)
            {
                ReopenDeathModalFromObserve();
                return true;
            }
            return false;
        }

        private ArenaDeathModalWindow EnsureDeathWindow()
        {
            if (deathWindow != null) return deathWindow;
            var go = new GameObject("DeathModal", typeof(RectTransform), typeof(ArenaDeathModalWindow));
            var rect = (RectTransform)go.transform;
            rect.SetParent(transform, false);
            ArenaUiStyle.Stretch(rect);
            deathWindow = go.GetComponent<ArenaDeathModalWindow>();
            return deathWindow;
        }

        private void UpdateDeathFlow()
        {
            bool playerDead = combat != null && combat.CombatEnabled && combat.PlayerHP <= 0;
            if (!playerDead)
            {
                if (deathModalTriggered || deathObserving || TopModal == ArenaModalKind.Death ||
                    (deathWindow != null && deathWindow.gameObject.activeSelf))
                {
                    deathModalTriggered = false;
                    deathObserving = false;
                    if (TopModal == ArenaModalKind.Death)
                    {
                        modalStack.Clear();
                        modalSelections.Clear();
                    }
                    RefreshModalVisibility();
                    UpdateNavigationFrame();
                }
                return;
            }

            if (!deathModalTriggered)
            {
                float deathAge = combat.Clock - combat.PlayerDeathAt;
                if (deathAge >= 0.45f)
                {
                    deathModalTriggered = true;
                    OpenDeathModal();
                }
            }
        }

        public void OpenDeathModal() => OpenDeathModal(consumeInput: false);

        private void OpenDeathModal(bool consumeInput)
        {
            if (combat == null || !combat.CombatEnabled || combat.PlayerHP > 0) return;
            deathObserving = false;
            deathModalTriggered = true;
            CloseEntry();
            modalStack.Clear();
            modalSelections.Clear();
            modalStack.Add(ArenaModalKind.Death);
            var win = EnsureDeathWindow();
            RefreshModalVisibility();
            win.Open(observing: false);
            SelectInitialModalControl();
            if (consumeInput) MarkGameplayInputConsumed();
        }

        public void EnterDeathObserveMode()
        {
            deathObserving = true;
            deathModalTriggered = true;
            CloseEntry();
            modalStack.Clear();
            modalSelections.Clear();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            var win = EnsureDeathWindow();
            RefreshModalVisibility();
            win.SetObserving(true);
            UpdateNavigationFrame();
            MarkGameplayInputConsumed();
        }

        public void ReopenDeathModalFromObserve()
        {
            if (combat == null || !combat.CombatEnabled || combat.PlayerHP > 0) return;
            OpenDeathModal(consumeInput: true);
        }

        public void ReviveAtPlaceFromDeath()
        {
            if (economy == null) return;
            var res = economy.TryReviveWithScroll();
            ShowToast(res);
            if (res.ok) UpdateDeathFlow();
        }

        public void ReturnToSafeSpawnFromDeath()
        {
            if (combat == null) return;
            var motor = combat.GetComponent<BambooProbeMotor>();
            Vector2 safeSpawn = motor != null ? motor.SpawnPosition : new Vector2(12f, 2.3f);
            combat.ReturnPlayerToSafeSpawn(safeSpawn);
            var vcam = FindAnyObjectByType<Unity.Cinemachine.CinemachineCamera>();
            if (vcam != null) vcam.PreviousStateIsValid = false;
            UpdateDeathFlow();
            ShowToast(true, "Đã quay về điểm an toàn");
        }

        private void SyncBottomHudVisibility()
        {
            bool hideBottom = HasEntryPrompt || TopModal is ArenaModalKind.Inventory or ArenaModalKind.Shop
                or ArenaModalKind.Enhance or ArenaModalKind.Transfer or ArenaModalKind.Storage;
            hudView?.SetBottomHudVisible(!hideBottom);
        }

        private void RefreshModalVisibility()
        {
            heldNavigationDirection = Vector2.zero;
            var top = TopModal;
            if (inventoryWindow != null) inventoryWindow.gameObject.SetActive(top == ArenaModalKind.Inventory);
            if (dialogueWindow != null) dialogueWindow.gameObject.SetActive(top == ArenaModalKind.NpcDialogue);
            if (shopWindow != null) shopWindow.gameObject.SetActive(top == ArenaModalKind.Shop);
            if (enhanceWindow != null) enhanceWindow.gameObject.SetActive(top == ArenaModalKind.Enhance);
            if (transferWindow != null) transferWindow.gameObject.SetActive(top == ArenaModalKind.Transfer);
            if (storageWindow != null) storageWindow.gameObject.SetActive(top == ArenaModalKind.Storage);
            if (utilityPopovers != null) utilityPopovers.gameObject.SetActive(top == ArenaModalKind.UtilityPopover);
            if (deathWindow != null) deathWindow.gameObject.SetActive(top == ArenaModalKind.Death || (deathObserving && top == ArenaModalKind.None));
            SyncBottomHudVisibility();
        }
    }
}
