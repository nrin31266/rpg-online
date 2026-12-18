using System;
using System.Collections.Generic;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Online;
using HuyenLo.Probes.Presentation;
using HuyenLo.Probes.Profile;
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
        Death = 8,
        PlayerInspect = 9
    }

    public enum ToastCategory
    {
        Auto = 0,
        Loot = 1,
        Quest = 2,
        Progression = 3,
        Economy = 4,
        Zone = 5,
        Error = 6,
        System = 7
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
        [SerializeField] private bool openStartMenuOnBoot = true;

        [Header("Toast Banner")]
        [SerializeField] private GameObject toastRoot;
        [SerializeField] private Image toastIcon;
        [SerializeField] private TMP_Text toastText;
        private CanvasGroup toastCanvasGroup;

        private struct ToastEntry
        {
            public bool success;
            public ToastCategory category;
            public string message;
            public string plain;
            public int mergedCount;
            public float enqueuedAt;
        }

        private readonly List<ArenaModalKind> modalStack = new List<ArenaModalKind>();
        private readonly Dictionary<ArenaModalKind, GameObject> modalSelections = new Dictionary<ArenaModalKind, GameObject>();
        private readonly List<ToastEntry> toastQueue = new List<ToastEntry>();
        private const int MaxToastQueueCount = 8;
        private const int MaxMergedToastFragments = 5;
        private const int MaxMergedToastChars = 220;
        private const float ToastBurstMergeWindowSeconds = 1.0f;
        private int consumedFrame = -1;
        private string activeToastText = string.Empty;
        private string activeToastPlain = string.Empty;
        private string lastEnqueuedToastText = string.Empty;
        private string lastEnqueuedToastPlain = string.Empty;
        private float toastStartedAt;
        private float toastPreHold;
        private float toastOverflow;
        private float toastScrollDuration;
        private float toastTotalDuration;
        private float toastCooldownUntil;
        private Image toastBgImage;
        private Image toastBackingImage;
        public int QueuedToastCount => toastQueue.Count;
        public string ActiveToastText => activeToastText;
        public string PeekQueuedToastText(int index) => index >= 0 && index < toastQueue.Count ? toastQueue[index].message : string.Empty;
        private ArenaEconomySession economy;
        private BambooProbeCombatSession combat;
        private BambooProbeMotor motor;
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
        private bool dropFocusExplicit;
        private bool interactableFocusExplicit;
        private enum WorldApproachKind { None, Npc, Drop, Interactable, RemotePlayer }
        private WorldApproachKind pendingApproachKind;
        private int pendingApproachNpcIndex = -1;
        private long pendingApproachDropId = -1;
        private string pendingApproachInteractableId;
        private float pendingApproachUntil;
        private float pendingApproachProgressAt;
        private float pendingApproachProgressX;
        private BambooProbeDebugTools probeDebugTools;
        private BambooProbeSkillPreview probeSkillPreview;
        private bool deathObserving;
        private bool deathModalTriggered;
        private ArenaStartMenuWindow startMenuWindow;
        private ArenaPlayerInspectWindow playerInspectWindow;
        private ArenaAmbientPlayersSession ambientPlayers;
        private ArenaMockZoneManager zoneManager;
        private Camera cachedMainCamera;
        private BambooProbeInput cachedInput;
        private string lastSyncedUsername;
        private int lastSyncedClass = -1;
        private int lastSyncedLevel = -1;
        private string lastSyncedZone;
        private bool remotePlayerFocusExplicit;
        private string pendingApproachRemotePlayerId;

        private bool IsPlayerDead => combat != null && combat.CombatEnabled && combat.PlayerHP <= 0;
        public bool HasEntryPrompt => entryRoot != null && entryRoot.gameObject.activeSelf;
        public bool IsDeathObserving => deathObserving;
        public ArenaDeathModalWindow DeathWindow => deathWindow;
        public ArenaStartMenuWindow StartMenuWindow => startMenuWindow;
        public ArenaPlayerInspectWindow PlayerInspectWindow => playerInspectWindow;
        public ArenaAmbientPlayersSession AmbientPlayers => ambientPlayers != null ? ambientPlayers : (ambientPlayers = FindAnyObjectByType<ArenaAmbientPlayersSession>());
        public ArenaMockZoneManager ZoneManager => zoneManager != null ? zoneManager : (zoneManager = FindAnyObjectByType<ArenaMockZoneManager>());
        public bool OpenStartMenuOnBoot => openStartMenuOnBoot;
        public bool IsStartMenuOpen => startMenuWindow != null && startMenuWindow.IsOpen;
        public string ActiveAccountUsername { get; private set; } = string.Empty;
        public string ActiveCharacterName { get; private set; } = "Huyền Khách";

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
        public string FocusedRemotePlayerId { get; private set; }
        public bool IsRemotePlayerFocusPinned => !string.IsNullOrEmpty(FocusedRemotePlayerId) && remotePlayerFocusExplicit;
        public long FocusedDropId { get; private set; } = -1;
        public string FocusedInteractableId { get; private set; }
        public bool IsDropFocusPinned => FocusedDropId >= 0 && dropFocusExplicit;
        public bool IsInteractableFocusPinned => !string.IsNullOrEmpty(FocusedInteractableId) && interactableFocusExplicit;
        public bool HasPendingWorldApproach => pendingApproachKind != WorldApproachKind.None;
        public string PendingApproachInteractableId => pendingApproachKind == WorldApproachKind.Interactable ? pendingApproachInteractableId : null;
        public bool ShowExitArrows { get; set; } = true;
        public bool ShowQuestArrow { get; set; } = true;
        public int TrackedQuestIndex { get; set; } = 0; // 0 = Auto (Q6 -> Q12), 1 = Q6, 2 = Q12

        public bool HasBlockingModal => IsStartMenuOpen || modalStack.Count > 0;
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
            // Keep the entire reference canvas visible while a desktop window changes aspect.
            var scaler = GetComponentInParent<CanvasScaler>();
            if (scaler) scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            combat = FindAnyObjectByType<BambooProbeCombatSession>();
            motor = combat != null ? combat.GetComponent<BambooProbeMotor>() : FindAnyObjectByType<BambooProbeMotor>();
            economy = FindAnyObjectByType<ArenaEconomySession>();
            arena = FindAnyObjectByType<BambooProbeArena>();
            lootSession = FindAnyObjectByType<GroundLootSession>();
            questSession = FindAnyObjectByType<QuestSession>();
            interactableSession = FindAnyObjectByType<WorldInteractableSession>();
            audioPresenter = FindAnyObjectByType<ArenaAudioPresenter>();
            zoneManager = FindAnyObjectByType<ArenaMockZoneManager>();
            cachedMainCamera = Camera.main;
            if (combat != null)
            {
                probeDebugTools = combat.GetComponent<BambooProbeDebugTools>();
                probeSkillPreview = combat.GetComponent<BambooProbeSkillPreview>();
                cachedInput = combat.GetComponent<BambooProbeInput>();
            }
            if (theme != null && theme.bodyBold != null && theme.bodyBold.sourceFontFile != null)
                BambooProbeCombatText.LabelFont = theme.bodyBold.sourceFontFile;
            if (ambientPlayers == null)
            {
                ambientPlayers = FindAnyObjectByType<ArenaAmbientPlayersSession>();
                if (ambientPlayers == null)
                {
                    var remoteHost = new GameObject("RemotePlayersSession");
                    ambientPlayers = remoteHost.AddComponent<ArenaAmbientPlayersSession>();
                }
            }
            if (toastRoot != null) toastRoot.SetActive(false);
            RefreshModalVisibility();
            if (openStartMenuOnBoot && !IsAutomatedTestRun())
            {
                if (hudView != null) hudView.gameObject.SetActive(false);
                if (worldOverlay != null) worldOverlay.gameObject.SetActive(false);
            }
        }

        private void Start()
        {
            if (openStartMenuOnBoot && !IsAutomatedTestRun())
                OpenStartMenu(forceLanding: false);
        }

        internal static bool IsAutomatedTestRun()
        {
            if (Application.isBatchMode) return true;
            var runner = GameObject.Find("Code-based tests runner");
            if (runner == null) return false;
            var ctrl = runner.GetComponent("PlaymodeTestsController");
            if (ctrl == null) return false;
            var type = ctrl.GetType();
            var activeProp = type.GetProperty("ActiveController",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            // With domain reload disabled the previous controller can outlive its completed run.
            // Several hidden runners can also share a name, so inspect the active one.
            var active = activeProp?.GetValue(null) as Component;
            if (active == null) return false;
            var runnerField = type.GetField("m_Runner",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var testRunner = runnerField?.GetValue(active);
            return testRunner?.GetType().GetProperty("IsTestRunning")?.GetValue(testRunner) is true;
        }

        public void OpenStartMenu(bool forceLanding = false)
        {
            if (startMenuWindow == null)
            {
                var go = new GameObject("StartMenuWindow", typeof(RectTransform), typeof(ArenaStartMenuWindow));
                go.transform.SetParent(transform, false);
                startMenuWindow = go.GetComponent<ArenaStartMenuWindow>();
                startMenuWindow.Initialize(this);
            }
            deathObserving = false;
            deathModalTriggered = false;
            CloseAllModals();
            CancelWorldApproach(clearMotorMove: true);
            combat?.GetComponent<BambooProbeInput>()?.StopAutoAttack();
            combat?.GetComponent<BambooProbeInput>()?.StopHunt();
            toastQueue.Clear();
            activeToastPlain = string.Empty;
            lastEnqueuedToastPlain = string.Empty;
            lastEnqueuedToastText = string.Empty;
            if (toastRoot != null) toastRoot.SetActive(false);
            startMenuWindow.Open(forceLanding);
            SyncBottomHudVisibility();
        }

        public void CompleteStartMenu(string username, string characterName, int headIndex)
        {
            ActiveAccountUsername = username ?? string.Empty;
            ActiveCharacterName = string.IsNullOrEmpty(characterName) ? "Huyền Khách" : characterName.Trim();
            var visual = combat != null ? combat.GetComponent<BambooProbeVisual>() : null;
            if (visual != null)
                visual.HeadIndex = headIndex;
            startMenuWindow?.Close();
            SyncBottomHudVisibility();
            if (inventoryWindow != null && inventoryWindow.gameObject.activeSelf) inventoryWindow.Refresh();
            hudView?.Refresh();
            ShowToast(true, $"Chào mừng <b>{ActiveCharacterName}</b> gia nhập Huyền Lộ!", ToastCategory.System);
        }

        private void SyncActiveAccountProgress()
        {
            if (IsStartMenuOpen || OnlineRuntimeRegistry.ActiveSession.isOnlineMode ||
                string.IsNullOrEmpty(ActiveAccountUsername) || combat == null) return;
            var zm = ZoneManager;
            string zoneName = zm != null ? zm.CurrentZoneName : "Vân Khê Thôn";
            if (string.Equals(lastSyncedUsername, ActiveAccountUsername, StringComparison.Ordinal) &&
                lastSyncedClass == combat.PlayerClass &&
                lastSyncedLevel == combat.PlayerLevel &&
                string.Equals(lastSyncedZone, zoneName, StringComparison.Ordinal))
                return;
            lastSyncedUsername = ActiveAccountUsername;
            lastSyncedClass = combat.PlayerClass;
            lastSyncedLevel = combat.PlayerLevel;
            lastSyncedZone = zoneName;
            OfflineProfileStore.SyncActiveProgress(
                ActiveAccountUsername,
                combat.PlayerClass,
                combat.PlayerLevel,
                zoneName);
        }

        private void FixedUpdate()
        {
            StepWorldApproach();
        }

        private void OnEnable()
        {
            if (economy != null) economy.OnStateChanged += HandleEconomyChanged;
        }

        private void OnDisable()
        {
            CancelWorldApproach(clearMotorMove: true);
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
            SyncActiveAccountProgress();
        }

        private void Update()
        {
            DesktopDisplayOptions.HandleShortcut();
            if (IsStartMenuOpen)
            {
                if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = false;
                return;
            }
            UpdateToast();
            UpdateUnifiedAutoFocus();
            UpdateDeathFlow();
            HandleWorldInteractFallback();

            if (!HasBlockingModal && !HasEntryPrompt && !IsTextInputFocused && Keyboard.current != null &&
                (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.digit2Key.wasPressedThisFrame) &&
                (combat == null || (!combat.Pending && combat.Focus < 0)) && FocusedNpcIndex < 0 && string.IsNullOrEmpty(FocusedRemotePlayerId))
            {
                ClearDropFocus();
                ClearInteractableFocus();
            }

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

        private void LateUpdate()
        {
            HandleWorldClickFocus();
        }

        private Transform ModalRoot => IsStartMenuOpen ? startMenuWindow.transform : HasEntryPrompt ? entryRoot : TopModal switch
        {
            ArenaModalKind.Inventory => inventoryWindow?.transform,
            ArenaModalKind.NpcDialogue => dialogueWindow?.transform,
            ArenaModalKind.Shop => shopWindow?.NavigationRoot,
            ArenaModalKind.Enhance => enhanceWindow?.transform,
            ArenaModalKind.Transfer => transferWindow?.transform,
            ArenaModalKind.Storage => storageWindow?.transform,
            ArenaModalKind.UtilityPopover => utilityPopovers?.transform,
            ArenaModalKind.Death => deathWindow?.transform,
            ArenaModalKind.PlayerInspect => playerInspectWindow?.transform,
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

            var next = MoveSelection(keyboard, root, current, ref heldNavigationDirection, ref repeatNavigationAt);
            if (next != null)
            {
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

        private static Selectable MoveSelection(Keyboard keyboard, Transform root, Selectable current,
            ref Vector2 heldNavigationDirection, ref float repeatNavigationAt)
        {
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
                        return null;
                    }
                }
                var next = FindMenuNeighbour(root, current, direction);
                if (next == null) return null;
                SelectMenuControl(next);
                if (direction.x != 0 && (current.name.StartsWith("Tab") || current.name.EndsWith("Tab") || current.name.StartsWith("Mode")) &&
                    next.transform.parent == current.transform.parent && next is Button tab)
                    tab.onClick.Invoke();
                return next;
            }
            return null;
        }

        // The online canvas has no Offline router/session. Use the same navigation rules
        // with the current top window as a hard boundary, including nested trade prompts.
        public sealed class MenuCursor
        {
            Transform lastRoot;
            Vector2 held;
            float repeatAt;
            Image frame;
            GameObject previous;

            public void Clear()
            {
                if (frame) frame.enabled = false;
                held = Vector2.zero;
                lastRoot = null;
            }

            public void Handle(Keyboard keyboard, Transform root, ArenaUiTheme theme, ArenaShopWindow shop = null,
                ArenaInventoryWindow inventory = null)
            {
                var events = EventSystem.current;
                if (!events || !root || !root.gameObject.activeInHierarchy) { Clear(); return; }
                events.sendNavigationEvents = false;
                if (lastRoot != root) { held = Vector2.zero; lastRoot = root; }
                var selected = events.currentSelectedGameObject;
                var current = selected && selected.transform.IsChildOf(root) ? selected.GetComponent<Selectable>() : null;
                if (!current || !current.IsActive() || !current.IsInteractable() || current is Scrollbar)
                {
                    current = null;
                    foreach (var item in root.GetComponentsInChildren<Selectable>())
                    {
                        if (!item.IsActive() || !item.IsInteractable() || item is Scrollbar) continue;
                        if (!current) current = item;
                        if (item is Button && !item.name.StartsWith("Close") && !item.name.StartsWith("Đóng")) { current = item; break; }
                    }
                    if (!current) { Clear(); return; }
                    SelectMenuControl(current);
                    RevealSelection(current);
                }
                if (keyboard != null && !(current is TMP_InputField text && text.isFocused))
                {
                    var next = MoveSelection(keyboard, root, current, ref held, ref repeatAt);
                    if (next)
                    {
                        if (next.TryGetComponent<ItemSlotView>(out var slot)) slot.button.onClick.Invoke();
                        else if (inventory && next is Button row &&
                            (row.name.StartsWith("ActiveSkill_") || row.name.StartsWith("PassiveSkill_")))
                            row.onClick.Invoke();
                        RevealSelection(events.currentSelectedGameObject ?
                            events.currentSelectedGameObject.GetComponent<Selectable>() : next);
                    }
                    else if (keyboard.digit1Key.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
                             keyboard.numpadEnterKey.wasPressedThisFrame)
                    {
                        if (current is TMP_InputField field) field.ActivateInputField();
                        else if (inventory && current.name.StartsWith("ActiveSkill_")) inventory.ConfirmActiveSkill();
                        else if (inventory && current.TryGetComponent<ItemSlotView>(out var cell)) inventory.ConfirmFromSlot(cell);
                        else if (shop && current.TryGetComponent<ItemSlotView>(out var item)) shop.OpenItemActions(item);
                        else ExecuteEvents.Execute(current.gameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
                    }
                }
                selected = events.currentSelectedGameObject;
                DrawNavigationFrame(selected && selected.activeInHierarchy && selected.transform.IsChildOf(root) ? selected : null,
                    theme, ref frame, ref previous);
            }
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

        private void UpdateNavigationFrame() =>
            DrawNavigationFrame(HasBlockingModal ? EventSystem.current?.currentSelectedGameObject : null,
                theme, ref navigationFrame, ref navigationSelection);

        private static void DrawNavigationFrame(GameObject selected, ArenaUiTheme theme,
            ref Image navigationFrame, ref GameObject navigationSelection)
        {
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
            if (combat.TryGetComponent<BambooProbeInput>(out var probeInput))
            {
                if (!probeInput.isActiveAndEnabled && probeInput.AutoMode == BambooProbeInput.AttackMode.Manual)
                {
                    var fallbackKb = Keyboard.current;
                    if (fallbackKb != null && (fallbackKb.eKey.wasPressedThisFrame || fallbackKb.enterKey.wasPressedThisFrame || fallbackKb.numpadEnterKey.wasPressedThisFrame))
                    {
                        if (TryHandleWorldInteractKey())
                            MarkGameplayInputConsumed();
                    }
                }
                return;
            }

            var kb = Keyboard.current;
            if (kb == null || !(kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                return;

            if (TryHandleWorldInteractKey())
                MarkGameplayInputConsumed();
        }

        public void CancelWorldApproach(bool clearMotorMove = true)
        {
            if (pendingApproachKind == WorldApproachKind.None) return;
            pendingApproachKind = WorldApproachKind.None;
            pendingApproachNpcIndex = -1;
            pendingApproachDropId = -1;
            pendingApproachInteractableId = null;
            pendingApproachRemotePlayerId = null;
            if (clearMotorMove && motor != null)
                motor.SetMove(0f);
        }

        private BambooProbeMotor EnsureMotor()
        {
            if (motor == null)
                motor = combat != null ? combat.GetComponent<BambooProbeMotor>() : FindAnyObjectByType<BambooProbeMotor>();
            return motor;
        }

        private bool PathCrossesOtherEdgeExit(Vector2 fromPos, float destinationX, string allowedInteractableId)
        {
            var worldInter = InteractableSession;
            if (worldInter == null || worldInter.Anchors == null) return false;
            float delta = destinationX - fromPos.x;
            float absDelta = Mathf.Abs(delta);
            if (absDelta <= 0.05f) return false;
            for (int i = 0; i < worldInter.Anchors.Count; i++)
            {
                var entry = worldInter.Anchors[i];
                if (entry == null || entry.kind != HuyenLo.Gameplay.Domain.WorldInteractableKind.EdgeExit || string.IsNullOrEmpty(entry.id))
                    continue;
                if (string.Equals(entry.id, allowedInteractableId, StringComparison.Ordinal))
                    continue;
                if (!worldInter.IsAnchorActiveInCurrentZone(entry.id) || !worldInter.TryGetDef(entry.id, out var def))
                    continue;
                if (Mathf.Abs(def.position.y - fromPos.y) > 2.2f)
                    continue;
                float edgeDelta = def.position.x - fromPos.x;
                if (edgeDelta * delta > 0f && Mathf.Abs(edgeDelta) < absDelta)
                    return true;
            }
            return false;
        }

        private bool BeginWorldApproach(WorldApproachKind kind, Vector2 targetPos, float interactRange, int npcIndex = -1, long dropId = -1, string interactableId = null, string remotePlayerId = null)
        {
            var m = EnsureMotor();
            if (m == null || combat == null) return false;
            if (!combat.CanApproachWorldPoint(targetPos, interactRange))
                return false;

            float dy = Mathf.Abs(m.Position.y - targetPos.y);
            float effectiveRange = Mathf.Max(0.35f, interactRange - 0.15f);
            float horizReach = Mathf.Sqrt(Mathf.Max(0.0625f, effectiveRange * effectiveRange - dy * dy));
            float destinationX = Mathf.MoveTowards(targetPos.x, m.Position.x, horizReach);
            if (PathCrossesOtherEdgeExit(m.Position, destinationX, interactableId))
                return false;

            combat.CancelPending();
            pendingApproachKind = kind;
            pendingApproachNpcIndex = npcIndex;
            pendingApproachDropId = dropId;
            pendingApproachInteractableId = interactableId;
            pendingApproachRemotePlayerId = remotePlayerId;
            pendingApproachUntil = Time.time + 3.5f;
            pendingApproachProgressAt = Time.time;
            pendingApproachProgressX = m.Position.x;
            m.SetMove(Mathf.Sign(targetPos.x - m.Position.x));
            return true;
        }

        private bool TryStartWorldApproachRemotePlayer(string actorId)
        {
            var actor = AmbientPlayers?.GetById(actorId);
            if (actor == null || actor.rig == null || !actor.rig.gameObject.activeInHierarchy) return false;
            return BeginWorldApproach(WorldApproachKind.RemotePlayer, actor.position, 2.5f, remotePlayerId: actorId);
        }

        private bool TryStartWorldApproachNpc(int npcIndex)
        {
            if (arena == null || arena.Npcs == null || npcIndex < 0 || npcIndex >= arena.Npcs.Length) return false;
            var view = arena.Npcs[npcIndex].view;
            if (view == null || !view.gameObject.activeInHierarchy) return false;
            return BeginWorldApproach(WorldApproachKind.Npc, view.transform.position, ArenaEconomySession.NpcInteractRange, npcIndex: npcIndex);
        }

        private bool TryStartWorldApproachDrop(long dropId)
        {
            var loot = LootSession;
            var drop = loot != null ? loot.Container.GetByDropId(dropId) : null;
            if (drop == null) return false;
            return BeginWorldApproach(WorldApproachKind.Drop, drop.Position, loot.Container.PickupRange, dropId: dropId);
        }

        private bool TryStartWorldApproachInteractable(string interactableId)
        {
            var worldInter = InteractableSession;
            if (string.IsNullOrEmpty(interactableId) || worldInter == null || !worldInter.IsAnchorActiveInCurrentZone(interactableId))
                return false;
            if (!worldInter.TryGetDef(interactableId, out var def))
                return false;
            float range = def.interactRange > 0f ? def.interactRange : HuyenLo.Gameplay.Domain.WorldInteractableRegistry.DefaultInteractRange;
            return BeginWorldApproach(WorldApproachKind.Interactable, def.position, range, interactableId: interactableId);
        }

        private void StepWorldApproach()
        {
            if (pendingApproachKind == WorldApproachKind.None) return;
            var m = EnsureMotor();
            if (HasBlockingModal || HasEntryPrompt || IsTextInputFocused || combat == null || !combat.enabled ||
                !combat.CombatEnabled || combat.PlayerHP <= 0 || m == null || Time.time > pendingApproachUntil)
            {
                bool timedOut = m != null && combat != null && combat.PlayerHP > 0 && !HasBlockingModal && !HasEntryPrompt && !IsTextInputFocused && Time.time > pendingApproachUntil;
                CancelWorldApproach(clearMotorMove: true);
                if (timedOut) ShowToast(false, "Tiếp cận bị chặn / hết thời gian");
                return;
            }

            Vector2 playerPos = m.Position;
            Vector2 targetPos;
            float interactRange;
            switch (pendingApproachKind)
            {
                case WorldApproachKind.Npc:
                {
                    if (FocusedNpcIndex != pendingApproachNpcIndex || economy == null || arena == null || arena.Npcs == null ||
                        pendingApproachNpcIndex < 0 || pendingApproachNpcIndex >= arena.Npcs.Length)
                    {
                        CancelWorldApproach(clearMotorMove: true);
                        return;
                    }
                    var view = arena.Npcs[pendingApproachNpcIndex].view;
                    if (view == null || !view.gameObject.activeInHierarchy)
                    {
                        CancelWorldApproach(clearMotorMove: true);
                        return;
                    }
                    var npcId = (NpcId)pendingApproachNpcIndex;
                    if (economy.IsWithinNpcRange(npcId))
                    {
                        CancelWorldApproach(clearMotorMove: true);
                        OpenNpcDialogue(npcId);
                        return;
                    }
                    targetPos = view.transform.position;
                    interactRange = ArenaEconomySession.NpcInteractRange;
                    break;
                }
                case WorldApproachKind.Drop:
                {
                    var loot = LootSession;
                    var drop = loot != null && FocusedDropId == pendingApproachDropId ? loot.Container.GetByDropId(pendingApproachDropId) : null;
                    if (drop == null)
                    {
                        CancelWorldApproach(clearMotorMove: true);
                        return;
                    }
                    interactRange = loot.Container.PickupRange;
                    if (Vector2.Distance(playerPos, drop.Position) <= interactRange + 1e-3f)
                    {
                        if (!loot.IsDropLanded(drop))
                            return;
                        long targetDropId = pendingApproachDropId;
                        CancelWorldApproach(clearMotorMove: true);
                        bool ok = loot.TryPickup(targetDropId, out string msg);
                        if (ok) ClearDropFocus();
                        if (!ok && !string.IsNullOrEmpty(msg)) ShowToast(false, msg);
                        return;
                    }
                    targetPos = drop.Position;
                    break;
                }
                case WorldApproachKind.Interactable:
                {
                    var worldInter = InteractableSession;
                    if (worldInter == null || string.IsNullOrEmpty(pendingApproachInteractableId) ||
                        !string.Equals(FocusedInteractableId, pendingApproachInteractableId, StringComparison.Ordinal) ||
                        !worldInter.IsAnchorActiveInCurrentZone(pendingApproachInteractableId) ||
                        !worldInter.TryGetDef(pendingApproachInteractableId, out var def))
                    {
                        CancelWorldApproach(clearMotorMove: true);
                        return;
                    }
                    interactRange = def.interactRange > 0f ? def.interactRange : HuyenLo.Gameplay.Domain.WorldInteractableRegistry.DefaultInteractRange;
                    if (Vector2.Distance(playerPos, def.position) <= interactRange + 1e-3f)
                    {
                        string targetId = pendingApproachInteractableId;
                        CancelWorldApproach(clearMotorMove: true);
                        bool ok = worldInter.TryInteract(targetId, out string msg);
                        if (!string.IsNullOrEmpty(msg)) ShowToast(ok, msg);
                        return;
                    }
                    targetPos = def.position;
                    break;
                }
                case WorldApproachKind.RemotePlayer:
                {
                    var actor = AmbientPlayers?.GetById(pendingApproachRemotePlayerId);
                    if (actor == null || !string.Equals(FocusedRemotePlayerId, pendingApproachRemotePlayerId, StringComparison.Ordinal))
                    {
                        CancelWorldApproach(clearMotorMove: true);
                        return;
                    }
                    interactRange = 2.5f;
                    if (Vector2.Distance(playerPos, actor.position) <= interactRange + 1e-3f)
                    {
                        CancelWorldApproach(clearMotorMove: true);
                        OpenRemotePlayerMenu(actor);
                        return;
                    }
                    targetPos = actor.position;
                    break;
                }
                default:
                    CancelWorldApproach(clearMotorMove: true);
                    return;
            }

            if (!combat.CanApproachWorldPoint(targetPos, interactRange))
            {
                CancelWorldApproach(clearMotorMove: true);
                ShowToast(false, "Tiếp cận bị chặn · Hãy di chuyển thủ công");
                return;
            }

            if (Mathf.Abs(playerPos.x - pendingApproachProgressX) > 0.05f)
            {
                pendingApproachProgressAt = Time.time;
                pendingApproachProgressX = playerPos.x;
            }
            else if (Time.time - pendingApproachProgressAt > 0.35f)
            {
                CancelWorldApproach(clearMotorMove: true);
                ShowToast(false, "Tiếp cận bị chặn / không tiến triển");
                return;
            }

            m.SetMove(Mathf.Sign(targetPos.x - playerPos.x));
        }

        public bool TryHandleWorldInteractKey()
        {
            if (combat == null || combat.PlayerHP <= 0) return false;
            Vector2 playerPos = combat.transform.position;
            var loot = LootSession;
            var worldInter = InteractableSession;

            if (FocusedNpcIndex >= 0 && economy != null)
            {
                var focusedNpc = (NpcId)FocusedNpcIndex;
                if (economy.IsWithinNpcRange(focusedNpc))
                {
                    CancelWorldApproach(clearMotorMove: true);
                    OpenNpcDialogue(focusedNpc);
                }
                else if (!TryStartWorldApproachNpc(FocusedNpcIndex))
                {
                    CancelWorldApproach(clearMotorMove: true);
                    ShowToast(false, "Hãy lại gần NPC để tương tác");
                }
                return true;
            }

            if (!string.IsNullOrEmpty(FocusedRemotePlayerId))
            {
                var actor = AmbientPlayers?.GetById(FocusedRemotePlayerId);
                if (actor != null)
                {
                    if (Vector2.Distance(playerPos, actor.position) <= 2.6f)
                    {
                        CancelWorldApproach(clearMotorMove: true);
                        OpenRemotePlayerMenu(actor);
                    }
                    else if (!TryStartWorldApproachRemotePlayer(actor.actorId))
                    {
                        CancelWorldApproach(clearMotorMove: true);
                        ShowToast(false, "Hãy lại gần người chơi để tương tác");
                    }
                    return true;
                }
                ClearRemotePlayerFocus();
            }

            if (FocusedDropId >= 0 && loot != null)
            {
                var focusedDrop = loot.Container.GetByDropId(FocusedDropId);
                if (focusedDrop != null)
                {
                    if (!loot.IsDropLanded(focusedDrop))
                        return true;
                    if (Vector2.Distance(playerPos, focusedDrop.Position) <= loot.Container.PickupRange + 1e-3f)
                    {
                        CancelWorldApproach(clearMotorMove: true);
                        bool ok = loot.TryPickup(FocusedDropId, out string msg);
                        if (ok) ClearDropFocus();
                        if (!ok && !string.IsNullOrEmpty(msg)) ShowToast(false, msg);
                        return true;
                    }
                    if (TryStartWorldApproachDrop(FocusedDropId))
                        return true;
                    if (dropFocusExplicit)
                    {
                        CancelWorldApproach(clearMotorMove: true);
                        ShowToast(false, "Hãy lại gần vật phẩm để nhặt");
                        return true;
                    }
                }
                else
                {
                    ClearDropFocus();
                    return true;
                }
            }

            if (!string.IsNullOrEmpty(FocusedInteractableId) && worldInter != null)
            {
                if (worldInter.TryGetDef(FocusedInteractableId, out var focusedDef))
                {
                    float range = focusedDef.interactRange > 0f ? focusedDef.interactRange : HuyenLo.Gameplay.Domain.WorldInteractableRegistry.DefaultInteractRange;
                    if (Vector2.Distance(playerPos, focusedDef.position) <= range + 1e-3f)
                    {
                        CancelWorldApproach(clearMotorMove: true);
                        bool ok = worldInter.TryInteract(FocusedInteractableId, out string msg);
                        if (!string.IsNullOrEmpty(msg)) ShowToast(ok, msg);
                        return true;
                    }
                    if (TryStartWorldApproachInteractable(FocusedInteractableId))
                        return true;
                    if (interactableFocusExplicit)
                    {
                        CancelWorldApproach(clearMotorMove: true);
                        ShowToast(false, "Hãy lại gần để tương tác");
                        return true;
                    }
                }
                else
                {
                    ClearInteractableFocus();
                }
            }

            if (economy != null && economy.TryFindNearestNpcInRange(out var npcId, out _) && combat.Focus < 0)
            {
                CancelWorldApproach(clearMotorMove: true);
                OpenNpcDialogue(npcId);
                return true;
            }

            if (combat.Focus < 0 && worldInter != null && worldInter.FindNearestInteractable(playerPos) != null)
            {
                CancelWorldApproach(clearMotorMove: true);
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

        public void ClearToastQueue()
        {
            toastQueue.Clear();
            activeToastText = string.Empty;
            activeToastPlain = string.Empty;
            lastEnqueuedToastText = string.Empty;
            lastEnqueuedToastPlain = string.Empty;
            toastCooldownUntil = 0f;
            if (toastRoot != null) toastRoot.SetActive(false);
        }

        public void ShowToast(ActionResult result) => ShowToast(result.ok, result.message, ToastCategory.Auto);

        public void ShowToast(bool success, string message) => ShowToast(success, message, ToastCategory.Auto);

        public void ShowToast(bool success, string message, ToastCategory category)
        {
            if (string.IsNullOrEmpty(message)) return;
            string clean = message.Replace('\n', ' ').Trim();
            if (clean.Length == 0) return;
            string plain = StripRichText(clean);

            utilityPopovers?.AppendSystemLog(message);
            if (IsStartMenuOpen || toastRoot == null || toastText == null) return;

            ToastCategory resolvedCategory = category == ToastCategory.Auto
                ? ClassifyToast(success, plain)
                : category;

            float now = Time.unscaledTime;
            if (!toastRoot.activeSelf && now >= toastCooldownUntil)
            {
                lastEnqueuedToastText = clean;
                lastEnqueuedToastPlain = plain;
                ShowToastImmediate(new ToastEntry
                {
                    success = success,
                    category = resolvedCategory,
                    message = clean,
                    plain = plain,
                    mergedCount = 1,
                    enqueuedAt = now
                });
                return;
            }

            if (toastRoot.activeSelf && toastQueue.Count == 0 && string.Equals(activeToastPlain, plain, StringComparison.Ordinal))
                return;
            if (toastQueue.Count > 0 && string.Equals(lastEnqueuedToastPlain, plain, StringComparison.Ordinal))
                return;

            // Replace stale queued notifications of the same category; coalesce only within a short burst.
            if (resolvedCategory is ToastCategory.Zone or ToastCategory.Error or ToastCategory.Economy or ToastCategory.System)
            {
                for (int i = toastQueue.Count - 1; i >= 0; i--)
                {
                    if (toastQueue[i].category == resolvedCategory)
                    {
                        toastQueue[i] = new ToastEntry
                        {
                            success = success,
                            category = resolvedCategory,
                            message = clean,
                            plain = plain,
                            mergedCount = 1,
                            enqueuedAt = now
                        };
                        lastEnqueuedToastText = clean;
                        lastEnqueuedToastPlain = plain;
                        TrimActiveToastHoldForQueue();
                        return;
                    }
                }
            }
            else if (resolvedCategory is ToastCategory.Loot or ToastCategory.Quest or ToastCategory.Progression)
            {
                for (int i = toastQueue.Count - 1; i >= 0; i--)
                {
                    var existing = toastQueue[i];
                    if (existing.category != resolvedCategory)
                        continue;

                    // If previous same-category queue item is stale (from an older wave), replace instead of re-spamming old items.
                    if (now - existing.enqueuedAt > ToastBurstMergeWindowSeconds || existing.success != success)
                    {
                        toastQueue[i] = new ToastEntry
                        {
                            success = success,
                            category = resolvedCategory,
                            message = clean,
                            plain = plain,
                            mergedCount = 1,
                            enqueuedAt = now
                        };
                        lastEnqueuedToastText = clean;
                        lastEnqueuedToastPlain = plain;
                        TrimActiveToastHoldForQueue();
                        return;
                    }

                    if (existing.mergedCount >= MaxMergedToastFragments)
                        continue;

                    // Merge two queued pure Gold auto-credit entries into one summed amount
                    if (resolvedCategory == ToastCategory.Loot &&
                        TryExtractPureGoldAmount(existing.message, out long existingGold) &&
                        TryExtractPureGoldAmount(clean, out long incomingGold))
                    {
                        long totalGold = existingGold + incomingGold;
                        existing.message = $"Nhận <b>+{totalGold:N0} Vàng</b>";
                        existing.plain = StripRichText(existing.message);
                        existing.enqueuedAt = now;
                        toastQueue[i] = existing;
                        lastEnqueuedToastText = clean;
                        lastEnqueuedToastPlain = plain;
                        TrimActiveToastHoldForQueue();
                        return;
                    }

                    string fragment = StripLootLeadPrefix(existing.message, clean, resolvedCategory);
                    string fragmentPlain = StripRichText(fragment);
                    if (fragmentPlain.Length == 0) continue;

                    if (ContainsMergedFragment(existing.plain ?? StripRichText(existing.message), fragmentPlain))
                    {
                        lastEnqueuedToastText = clean;
                        lastEnqueuedToastPlain = plain;
                        return;
                    }

                    if (existing.message.Length + 2 + fragment.Length <= MaxMergedToastChars)
                    {
                        existing.message = existing.message + ", " + fragment;
                        existing.plain = StripRichText(existing.message);
                        existing.mergedCount++;
                        existing.enqueuedAt = now;
                        toastQueue[i] = existing;
                        lastEnqueuedToastText = clean;
                        lastEnqueuedToastPlain = plain;
                        TrimActiveToastHoldForQueue();
                        return;
                    }

                    // Exceeded merged chars -> replace with the newest entry of the same category
                    toastQueue[i] = new ToastEntry
                    {
                        success = success,
                        category = resolvedCategory,
                        message = clean,
                        plain = plain,
                        mergedCount = 1,
                        enqueuedAt = now
                    };
                    lastEnqueuedToastText = clean;
                    lastEnqueuedToastPlain = plain;
                    TrimActiveToastHoldForQueue();
                    return;
                }
            }

            if (toastQueue.Count >= MaxToastQueueCount)
                toastQueue.RemoveAt(0);
            toastQueue.Add(new ToastEntry
            {
                success = success,
                category = resolvedCategory,
                message = clean,
                plain = plain,
                mergedCount = 1,
                enqueuedAt = now
            });
            lastEnqueuedToastText = clean;
            lastEnqueuedToastPlain = plain;
            TrimActiveToastHoldForQueue();
        }

        private static string StripRichText(string raw)
        {
            if (string.IsNullOrEmpty(raw) || raw.IndexOf('<') < 0) return raw ?? string.Empty;
            var sb = new System.Text.StringBuilder(raw.Length);
            bool insideTag = false;
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c == '<') { insideTag = true; continue; }
                if (c == '>' && insideTag) { insideTag = false; continue; }
                if (!insideTag) sb.Append(c);
            }
            return sb.ToString();
        }

        private static string StripLootLeadPrefix(string existing, string incoming, ToastCategory category)
        {
            if (category != ToastCategory.Loot) return incoming;
            if (existing.StartsWith("Nhặt ", StringComparison.Ordinal) && incoming.StartsWith("Nhặt ", StringComparison.Ordinal))
                return incoming.Substring(5).TrimStart();
            if (existing.StartsWith("Nhận ", StringComparison.Ordinal) && incoming.StartsWith("Nhận ", StringComparison.Ordinal))
                return incoming.Substring(5).TrimStart();
            return incoming;
        }

        private static bool TryExtractPureGoldAmount(string msg, out long amount)
        {
            amount = 0;
            if (string.IsNullOrEmpty(msg)) return false;
            string stripped = msg.Replace("<b>", "").Replace("</b>", "").Trim();
            if (!stripped.EndsWith(" Vàng", StringComparison.Ordinal)) return false;
            int plusIdx = stripped.IndexOf('+');
            if (plusIdx < 0) return false;
            string prefix = stripped.Substring(0, plusIdx).Trim();
            if (prefix.Length > 0 && prefix != "Nhận") return false;
            string numPart = stripped.Substring(plusIdx + 1, stripped.Length - plusIdx - 1 - " Vàng".Length)
                .Replace(",", "").Replace(".", "").Trim();
            return long.TryParse(numPart, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out amount) && amount > 0;
        }

        private void TrimActiveToastHoldForQueue()
        {
            if (toastRoot == null || !toastRoot.activeSelf) return;
            const float slideIn = 0.24f;
            const float slideOut = 0.24f;
            float elapsed = Time.unscaledTime - toastStartedAt;
            float minReadableEnd = slideIn + toastPreHold + toastScrollDuration + 0.50f + slideOut;
            float safeFloor = elapsed + 0.30f + slideOut;
            float targetMax = Mathf.Max(minReadableEnd, safeFloor);
            if (toastTotalDuration > targetMax)
                toastTotalDuration = targetMax;
        }

        private static ToastCategory ClassifyToast(bool success, string cleanMessage)
        {
            if (!success || cleanMessage.IndexOf("Cuồng Mạch", StringComparison.Ordinal) >= 0)
                return ToastCategory.Error;
            if (cleanMessage.StartsWith("Nhặt ", StringComparison.Ordinal)
                || cleanMessage.StartsWith("Nhận ", StringComparison.Ordinal)
                || cleanMessage.IndexOf("trao ", StringComparison.Ordinal) >= 0
                || cleanMessage.StartsWith("+", StringComparison.Ordinal))
                return ToastCategory.Loot;
            if (cleanMessage.IndexOf("nhiệm vụ", StringComparison.OrdinalIgnoreCase) >= 0
                || cleanMessage.IndexOf("[Q", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("Hoàn thành", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("Đã nhận", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("Trả nhiệm vụ", StringComparison.Ordinal) >= 0)
                return ToastCategory.Quest;
            if (cleanMessage.IndexOf("lên cấp", StringComparison.OrdinalIgnoreCase) >= 0
                || cleanMessage.IndexOf("Cấp nhân vật", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("Đặt cấp", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("Đã học", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("thuộc tính", StringComparison.OrdinalIgnoreCase) >= 0
                || cleanMessage.IndexOf("Chuyển sang", StringComparison.Ordinal) >= 0)
                return ToastCategory.Progression;
            if (cleanMessage.StartsWith("Đã tới:", StringComparison.Ordinal)
                || cleanMessage.StartsWith("Đã hồi phục", StringComparison.Ordinal)
                || cleanMessage.StartsWith("Đã quay về", StringComparison.Ordinal))
                return ToastCategory.Zone;
            if (cleanMessage.IndexOf("Đã mua", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("Đã bán", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("Cường hóa", StringComparison.OrdinalIgnoreCase) >= 0
                || cleanMessage.IndexOf("Đã dùng", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("Đã ăn", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("trang bị", StringComparison.OrdinalIgnoreCase) >= 0
                || cleanMessage.IndexOf("gửi", StringComparison.OrdinalIgnoreCase) >= 0
                || cleanMessage.IndexOf("rút", StringComparison.OrdinalIgnoreCase) >= 0
                || cleanMessage.IndexOf("Nghỉ hồi", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("Rương", StringComparison.Ordinal) >= 0)
                return ToastCategory.Economy;
            return ToastCategory.System;
        }

        private static string FormatToastRichText(string raw, ToastCategory category)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            if (raw.IndexOf('<') >= 0) return raw; // already stylized with TMP rich text tags

            if (category == ToastCategory.Error)
                return $"<b><color=#FFB4AA>{raw}</color></b>";

            if (category == ToastCategory.Zone && raw.StartsWith("Đã tới: ", StringComparison.Ordinal))
                return $"Đã tới: <b><color=#8CE2FF>{raw.Substring("Đã tới: ".Length)}</color></b>";

            if (raw.StartsWith("[DEV]", StringComparison.Ordinal))
                return $"<b><color=#8CE2FF>[DEV]</color></b>" + ArenaUiStyle.HighlightForDarkPanel(raw.Substring(5));

            string highlighted = ArenaUiStyle.HighlightForDarkPanel(raw);
            if ((category == ToastCategory.Loot || category == ToastCategory.Progression) &&
                string.Equals(highlighted, raw, StringComparison.Ordinal))
                return $"<b>{raw}</b>";

            return highlighted;
        }

        private static bool ContainsMergedFragment(string joined, string fragment)
        {
            if (string.Equals(joined, fragment, StringComparison.Ordinal)) return true;
            int idx = joined.IndexOf(fragment, StringComparison.Ordinal);
            while (idx >= 0)
            {
                bool leftOk = idx == 0 || (idx >= 2 && joined[idx - 2] == ',' && joined[idx - 1] == ' ');
                int end = idx + fragment.Length;
                bool rightOk = end == joined.Length || (end + 1 < joined.Length && joined[end] == ',' && joined[end + 1] == ' ');
                if (leftOk && rightOk) return true;
                idx = joined.IndexOf(fragment, idx + 1, StringComparison.Ordinal);
            }
            return false;
        }

        private static Color GetToastCategoryColor(ToastCategory category)
        {
            return category switch
            {
                ToastCategory.Error => new Color32(255, 206, 198, 255),
                ToastCategory.Loot => new Color32(255, 236, 148, 255),
                ToastCategory.Quest => new Color32(146, 255, 194, 255),
                ToastCategory.Progression => new Color32(255, 222, 108, 255),
                ToastCategory.Zone => new Color32(162, 234, 255, 255),
                _ => new Color32(252, 248, 236, 255)
            };
        }

        private ToastEntry DequeueNextToast()
        {
            var next = toastQueue[0];
            toastQueue.RemoveAt(0);
            return next;
        }

        private void EnsureToastBacking()
        {
            if (toastRoot == null || toastBackingImage != null) return;
            var existing = toastRoot.transform.Find("ToastBacking");
            if (existing != null)
            {
                toastBackingImage = existing.GetComponent<Image>();
                return;
            }
            var go = new GameObject("ToastBacking", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(toastRoot.transform, false);
            go.transform.SetAsFirstSibling();
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(10f, 5f);
            rt.offsetMax = new Vector2(-10f, -5f);
            toastBackingImage = go.GetComponent<Image>();
            toastBackingImage.raycastTarget = false;
        }

        private void ShowToastImmediate(ToastEntry entry)
        {
            activeToastText = entry.message;
            activeToastPlain = string.IsNullOrEmpty(entry.plain) ? StripRichText(entry.message) : entry.plain;
            toastRoot.SetActive(true);
            if (toastCanvasGroup == null && !toastRoot.TryGetComponent(out toastCanvasGroup))
                toastCanvasGroup = toastRoot.AddComponent<CanvasGroup>();
            toastCanvasGroup.blocksRaycasts = false;
            toastCanvasGroup.interactable = false;

            if (toastBgImage == null)
                toastBgImage = toastRoot.GetComponent<Image>();
            if (toastBgImage != null)
                toastBgImage.color = Color.white;

            EnsureToastBacking();
            if (toastBackingImage != null)
                toastBackingImage.color = entry.category == ToastCategory.Error
                    ? new Color(0.26f, 0.05f, 0.07f, 0.95f)
                    : new Color(0.04f, 0.05f, 0.09f, 0.95f);

            if (toastIcon != null)
                toastIcon.gameObject.SetActive(false);

            toastText.richText = true;
            toastText.textWrappingMode = TextWrappingModes.NoWrap;
            toastText.overflowMode = TextOverflowModes.Overflow;
            if (theme != null && theme.hudBoldOutlinedMaterial != null)
                toastText.fontSharedMaterial = theme.hudBoldOutlinedMaterial;
            toastText.color = GetToastCategoryColor(entry.category);
            toastText.text = FormatToastRichText(entry.message, entry.category);

            Canvas.ForceUpdateCanvases();
            toastText.ForceMeshUpdate();
            var viewport = toastText.transform.parent as RectTransform;
            float viewportWidth = viewport != null && viewport.rect.width > 10f ? viewport.rect.width : 464f;
            float textWidth = toastText.preferredWidth;
            toastText.rectTransform.sizeDelta = new Vector2(Mathf.Max(viewportWidth, textWidth + 8f), 28f);

            toastOverflow = Mathf.Max(0f, textWidth - viewportWidth + 12f);
            toastScrollDuration = toastOverflow > 0f ? toastOverflow / 52f : 0f;
            const float slideIn = 0.24f;
            toastPreHold = toastOverflow > 0f ? 1.15f : 0.70f;
            float postHold = toastOverflow > 0f ? 0.95f : (toastQueue.Count > 0 ? 0.75f : 1.95f);
            const float slideOut = 0.24f;
            toastTotalDuration = slideIn + toastPreHold + toastScrollDuration + postHold + slideOut;
            toastStartedAt = Time.unscaledTime;
            UpdateToast();
        }

        private void UpdateToast()
        {
            if (toastRoot == null || !toastRoot.activeSelf)
            {
                if (toastQueue.Count > 0 && toastRoot != null && Time.unscaledTime >= toastCooldownUntil)
                {
                    ShowToastImmediate(DequeueNextToast());
                }
                return;
            }
            float elapsed = Time.unscaledTime - toastStartedAt;
            if (elapsed >= toastTotalDuration)
            {
                activeToastText = string.Empty;
                activeToastPlain = string.Empty;
                if (toastQueue.Count == 0)
                {
                    lastEnqueuedToastText = string.Empty;
                    lastEnqueuedToastPlain = string.Empty;
                }
                toastRoot.SetActive(false);
                toastCooldownUntil = toastQueue.Count > 0 ? Time.unscaledTime + 0.08f : 0f;
                return;
            }

            const float slideIn = 0.24f;
            const float slideOut = 0.24f;
            float outStart = toastTotalDuration - slideOut;

            float y;
            float alpha;
            if (elapsed < slideIn)
            {
                float u = Mathf.Clamp01(elapsed / slideIn);
                float easeOut = 1f - (1f - u) * (1f - u) * (1f - u);
                y = Mathf.Lerp(-44f, 14f, easeOut);
                alpha = easeOut;
            }
            else if (elapsed >= outStart)
            {
                float u = Mathf.Clamp01((elapsed - outStart) / slideOut);
                float easeIn = u * u * u;
                y = Mathf.Lerp(14f, -44f, easeIn);
                alpha = 1f - easeIn;
            }
            else
            {
                y = 14f;
                alpha = 1f;
            }

            if (toastCanvasGroup != null)
                toastCanvasGroup.alpha = alpha;
            if (toastRoot.transform is RectTransform bannerRt)
                bannerRt.anchoredPosition = new Vector2(0f, y);

            if (toastText != null)
            {
                var viewport = toastText.transform.parent as RectTransform;
                float viewportWidth = viewport != null && viewport.rect.width > 10f ? viewport.rect.width : 464f;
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
            CancelWorldApproach(clearMotorMove: true);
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
            ClearModalsPreservingDeath();
            modalStack.Add(ArenaModalKind.Inventory);
            RefreshModalVisibility();
            if (inventoryWindow != null) inventoryWindow.Open(initialTab);
            SelectInitialModalControl();
            MarkGameplayInputConsumed();
        }

        public void OpenUtility(UtilityPopoverKind kind, bool returnToInventory = false)
        {
            if (kind == UtilityPopoverKind.None) return;
            CancelWorldApproach(clearMotorMove: true);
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
            if ((returnToInventory && TopModal == ArenaModalKind.Inventory) || TopModal == ArenaModalKind.Death)
                RememberSelection();
            else
                ClearModalsPreservingDeath();
            modalStack.Add(ArenaModalKind.UtilityPopover);
            RefreshModalVisibility();
            if (utilityPopovers != null) utilityPopovers.Open(kind);
            SelectInitialModalControl();
            MarkGameplayInputConsumed();
        }

        private void ClearModalsPreservingDeath()
        {
            bool preserveDeath = IsPlayerDead && !IsStartMenuOpen && !deathObserving && deathModalTriggered;
            modalStack.Clear();
            modalSelections.Clear();
            if (preserveDeath) modalStack.Add(ArenaModalKind.Death);
        }

        private void UpdateUnifiedAutoFocus()
        {
            if (cachedInput == null && combat != null) cachedInput = combat.GetComponent<BambooProbeInput>();
            if (cachedInput != null && cachedInput.Hunting) return;
            const float NpcAutoFocusRange = 2.4f;
            if (FocusedNpcIndex >= 0 && npcFocusExplicit)
            {
                var npcView = arena != null && arena.Npcs != null && FocusedNpcIndex < arena.Npcs.Length
                    ? arena.Npcs[FocusedNpcIndex].view : null;
                if ((combat != null && combat.Focus >= 0) || npcView == null || !npcView.gameObject.activeInHierarchy || economy == null ||
                    Vector2.Distance(economy.transform.position, npcView.transform.position) > 9f)
                    ClearNpcFocus();
                else
                {
                    ClearDropFocus();
                    ClearInteractableFocus();
                    ClearRemotePlayerFocus();
                }
                return;
            }

            if (!string.IsNullOrEmpty(FocusedRemotePlayerId) && remotePlayerFocusExplicit)
            {
                var actor = AmbientPlayers?.GetById(FocusedRemotePlayerId);
                if ((combat != null && combat.Focus >= 0) || actor == null || economy == null ||
                    Vector2.Distance(economy.transform.position, actor.position) > 9f)
                    ClearRemotePlayerFocus();
                else
                {
                    ClearDropFocus();
                    ClearInteractableFocus();
                    ClearNpcFocus();
                }
                return;
            }

            if (combat == null || !combat.enabled || !combat.CombatEnabled || combat.PlayerHP <= 0 ||
                HasBlockingModal || economy == null) return;

            // Validate active explicit/auto drop or interactable focus before evaluating auto acquisition.
            if (FocusedDropId >= 0)
            {
                var loot = LootSession;
                var entry = loot != null ? loot.Container.GetByDropId(FocusedDropId) : null;
                float maxDist = dropFocusExplicit ? 9f : HuyenLo.Gameplay.Domain.GroundLootContainer.DefaultPickupRange + 0.1f;
                if (entry == null || combat.Focus >= 0 || FocusedNpcIndex >= 0 ||
                    (loot != null && !loot.IsDropLanded(entry)) ||
                    Vector2.Distance(economy.transform.position, entry.Position) > maxDist)
                {
                    ClearDropFocus();
                }
                else if (dropFocusExplicit)
                {
                    return;
                }
            }

            if (!string.IsNullOrEmpty(FocusedInteractableId))
            {
                var worldInter = InteractableSession;
                if (worldInter == null || !worldInter.IsAnchorActiveInCurrentZone(FocusedInteractableId) ||
                    !worldInter.TryGetDef(FocusedInteractableId, out var def) ||
                    combat.Focus >= 0 || FocusedNpcIndex >= 0 ||
                    Vector2.Distance(economy.transform.position, def.position) >
                    (interactableFocusExplicit ? 9f : (def.interactRange > 0f ? def.interactRange : HuyenLo.Gameplay.Domain.WorldInteractableRegistry.DefaultInteractRange) + 0.1f))
                {
                    ClearInteractableFocus();
                }
                else if (interactableFocusExplicit)
                {
                    return;
                }
            }

            if (combat.Selection == BambooProbeCombatSession.FocusMode.Explicit || npcFocusExplicit)
            {
                ClearDropFocus();
                ClearInteractableFocus();
                return;
            }
            if (combat.PlayerActing || combat.Pending || HasPendingWorldApproach) return;
            if (combat.AcquireMode == BambooProbeCombatSession.FocusAcquireMode.AttackToLock &&
                combat.Focus < 0 && FocusedNpcIndex < 0 &&
                FocusedDropId < 0 && string.IsNullOrEmpty(FocusedInteractableId))
                return;

            int nearestNpc = -1;
            float npcDist = float.MaxValue;
            Vector2 pPos = economy.transform.position;
            if (arena != null && arena.Npcs != null)
            {
                for (int i = 0; i < arena.Npcs.Length; i++)
                {
                    var view = arena.Npcs[i].view;
                    if (view == null || !view.gameObject.activeInHierarchy) continue;
                    float d = Vector2.Distance(pPos, view.transform.position);
                    if (d <= NpcAutoFocusRange && d < npcDist)
                    {
                        npcDist = d;
                        nearestNpc = i;
                    }
                }
            }

            var lootSession = LootSession;
            var ownedDrop = lootSession != null ? lootSession.FindNearestInteractable(pPos, ownerOnly: true) : null;
            float effectiveMobDist = float.MaxValue;
            int nextMob = -1;
            if (ownedDrop != null || nearestNpc >= 0 || FocusedDropId >= 0)
            {
                if (combat.Focus >= 0)
                    effectiveMobDist = Vector2.Distance(pPos, combat.Mobs[combat.Focus].position);
                else if (combat.TryGetNearestAutoMob(out nextMob, out _))
                    effectiveMobDist = Vector2.Distance(pPos, combat.Mobs[nextMob].position);
            }

            if (ownedDrop != null)
            {
                float dropDist = Vector2.Distance(pPos, ownedDrop.Position);
                if (dropDist < effectiveMobDist && dropDist <= npcDist)
                {
                    if (FocusedDropId != ownedDrop.DropId)
                    {
                        combat.ReleaseAutoFocusForWorldTarget();
                        FocusDrop(ownedDrop.DropId, explicitFocus: false);
                    }
                    return;
                }
            }

            if (nearestNpc >= 0)
            {
                if (npcDist + 0.25f < effectiveMobDist)
                {
                    combat.ReleaseAutoFocusForWorldTarget();
                    FocusedNpcIndex = nearestNpc;
                    npcFocusExplicit = false;
                    combat.SetWorldFocusActive(true);
                    ClearDropFocus();
                    ClearInteractableFocus();
                    return;
                }
            }

            if (FocusedNpcIndex >= 0 && !npcFocusExplicit)
                ClearNpcFocus();

            if (FocusedDropId >= 0 && nextMob >= 0 && combat.AcquireMode == BambooProbeCombatSession.FocusAcquireMode.AutoProximity)
            {
                ClearDropFocus();
                combat.Select(nextMob, BambooProbeCombatSession.FocusMode.Auto);
            }

            // Shared loot and landmarks are fallback targets.
            if (combat.Focus >= 0 || FocusedNpcIndex >= 0)
            {
                ClearDropFocus();
                ClearInteractableFocus();
                return;
            }

            var nearestDrop = lootSession != null ? lootSession.FindNearestInteractable(pPos) : null;
            if (nearestDrop != null)
            {
                FocusDrop(nearestDrop.DropId, explicitFocus: false);
                return;
            }

            var nearestInter = InteractableSession != null ? InteractableSession.FindNearestInteractable(pPos) : null;
            if (nearestInter != null)
            {
                FocusedInteractableId = nearestInter.id;
                interactableFocusExplicit = false;
                ClearDropFocus();
                return;
            }

            ClearDropFocus();
            ClearInteractableFocus();
        }

        private enum TargetCandidateKind
        {
            Npc = 0,
            Drop = 1,
            Interactable = 2,
            Mob = 3,
            RemotePlayer = 4
        }

        private struct TargetCandidate
        {
            public TargetCandidateKind Kind;
            public int Index;
            public long DropId;
            public string InteractableId;
            public float X;
        }

        public void CycleUnifiedTarget(int direction)
        {
            if (combat == null) return;
            var candidates = new List<TargetCandidate>();
            Vector2 pPos = combat.transform.position;

            if (arena != null && arena.Npcs != null)
            {
                for (int i = 0; i < arena.Npcs.Length; i++)
                {
                    var view = arena.Npcs[i].view;
                    if (view == null || !view.gameObject.activeInHierarchy) continue;
                    if (Vector2.Distance(pPos, view.transform.position) <= 5f)
                    {
                        candidates.Add(new TargetCandidate
                        {
                            Kind = TargetCandidateKind.Npc,
                            Index = i,
                            X = view.transform.position.x
                        });
                    }
                }
            }

            var loot = LootSession;
            if (loot != null)
            {
                var drops = loot.Container.Entries;
                for (int i = 0; i < drops.Count; i++)
                {
                    var d = drops[i];
                    if (d == null || !loot.IsDropLanded(d)) continue;
                    if (Vector2.Distance(pPos, d.Position) <= 6f)
                    {
                        candidates.Add(new TargetCandidate
                        {
                            Kind = TargetCandidateKind.Drop,
                            DropId = d.DropId,
                            X = d.Position.x
                        });
                    }
                }
            }

            var worldInter = InteractableSession;
            if (worldInter != null && worldInter.Anchors != null)
            {
                for (int i = 0; i < worldInter.Anchors.Count; i++)
                {
                    var a = worldInter.Anchors[i];
                    if (a == null || string.IsNullOrEmpty(a.id)) continue;
                    if (a.kind == HuyenLo.Gameplay.Domain.WorldInteractableKind.SafeAnchor ||
                        a.kind == HuyenLo.Gameplay.Domain.WorldInteractableKind.EdgeExit)
                        continue;
                    if (!worldInter.IsAnchorActiveInCurrentZone(a.id)) continue;
                    if (!worldInter.TryGetAnchorPosition(a.id, out var pos)) continue;
                    if (Vector2.Distance(pPos, pos) <= 6f)
                    {
                        candidates.Add(new TargetCandidate
                        {
                            Kind = TargetCandidateKind.Interactable,
                            InteractableId = a.id,
                            X = pos.x
                        });
                    }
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
                    {
                        candidates.Add(new TargetCandidate
                        {
                            Kind = TargetCandidateKind.Mob,
                            Index = i,
                            X = m.position.x
                        });
                    }
                }
            }

            var ambient = AmbientPlayers;
            if (ambient != null && ambient.ActiveActors != null)
            {
                for (int i = 0; i < ambient.ActiveActors.Count; i++)
                {
                    var rp = ambient.ActiveActors[i];
                    if (rp == null) continue;
                    if (Vector2.Distance(pPos, rp.position) <= 6f)
                    {
                        candidates.Add(new TargetCandidate
                        {
                            Kind = TargetCandidateKind.RemotePlayer,
                            InteractableId = rp.actorId,
                            X = rp.position.x
                        });
                    }
                }
            }

            if (candidates.Count == 0) return;
            candidates.Sort((a, b) =>
            {
                int cmpX = a.X.CompareTo(b.X);
                if (cmpX != 0) return cmpX;
                int cmpKind = ((int)a.Kind).CompareTo((int)b.Kind);
                if (cmpKind != 0) return cmpKind;
                if (a.Kind == TargetCandidateKind.Drop) return a.DropId.CompareTo(b.DropId);
                if (a.Kind == TargetCandidateKind.Interactable || a.Kind == TargetCandidateKind.RemotePlayer)
                    return string.CompareOrdinal(a.InteractableId, b.InteractableId);
                return a.Index.CompareTo(b.Index);
            });

            int curIdx = -1;
            if (FocusedNpcIndex >= 0)
                curIdx = candidates.FindIndex(c => c.Kind == TargetCandidateKind.Npc && c.Index == FocusedNpcIndex);
            else if (!string.IsNullOrEmpty(FocusedRemotePlayerId))
                curIdx = candidates.FindIndex(c => c.Kind == TargetCandidateKind.RemotePlayer && string.Equals(c.InteractableId, FocusedRemotePlayerId, StringComparison.Ordinal));
            else if (FocusedDropId >= 0)
                curIdx = candidates.FindIndex(c => c.Kind == TargetCandidateKind.Drop && c.DropId == FocusedDropId);
            else if (!string.IsNullOrEmpty(FocusedInteractableId))
                curIdx = candidates.FindIndex(c => c.Kind == TargetCandidateKind.Interactable && string.Equals(c.InteractableId, FocusedInteractableId, StringComparison.Ordinal));
            else if (combat.Focus >= 0)
                curIdx = candidates.FindIndex(c => c.Kind == TargetCandidateKind.Mob && c.Index == combat.Focus);

            int step = direction < 0 ? -1 : 1;
            int nextIdx = curIdx < 0
                ? (step > 0 ? 0 : candidates.Count - 1)
                : (curIdx + step + candidates.Count) % candidates.Count;
            var chosen = candidates[nextIdx];
            switch (chosen.Kind)
            {
                case TargetCandidateKind.Npc:
                    FocusNpc(chosen.Index, explicitFocus: true);
                    break;
                case TargetCandidateKind.RemotePlayer:
                    FocusRemotePlayer(chosen.InteractableId, explicitFocus: true);
                    break;
                case TargetCandidateKind.Drop:
                    FocusDrop(chosen.DropId);
                    break;
                case TargetCandidateKind.Interactable:
                    FocusInteractable(chosen.InteractableId);
                    break;
                case TargetCandidateKind.Mob:
                    ClearNpcFocus();
                    ClearRemotePlayerFocus();
                    ClearDropFocus();
                    ClearInteractableFocus();
                    combat.Select(chosen.Index, BambooProbeCombatSession.FocusMode.Explicit);
                    break;
            }
        }

        public void FocusNpc(int npcIndex, bool explicitFocus = true)
        {
            if (arena == null || arena.Npcs == null || npcIndex < 0 || npcIndex >= arena.Npcs.Length)
            {
                ClearNpcFocus();
                return;
            }
            if (pendingApproachKind != WorldApproachKind.Npc || pendingApproachNpcIndex != npcIndex)
                CancelWorldApproach(clearMotorMove: true);
            FocusedNpcIndex = npcIndex;
            npcFocusExplicit = explicitFocus;
            if (explicitFocus)
            {
                ClearDropFocus();
                ClearInteractableFocus();
                ClearRemotePlayerFocus();
                combat?.CancelPending();
                combat?.ClearFocus();
                if (combat != null) combat.SetWorldFocusActive(true);
            }
        }

        public void FocusRemotePlayer(string actorId, bool explicitFocus = true)
        {
            var actor = AmbientPlayers?.GetById(actorId);
            if (actor == null)
            {
                ClearRemotePlayerFocus();
                return;
            }
            if (pendingApproachKind != WorldApproachKind.RemotePlayer || !string.Equals(pendingApproachRemotePlayerId, actorId, StringComparison.Ordinal))
                CancelWorldApproach(clearMotorMove: true);
            FocusedRemotePlayerId = actorId;
            remotePlayerFocusExplicit = explicitFocus;
            if (explicitFocus)
            {
                ClearNpcFocus();
                ClearDropFocus();
                ClearInteractableFocus();
                combat?.CancelPending();
                combat?.ClearFocus();
                combat?.SetWorldFocusActive(true);
            }
        }

        private bool HasAnyWorldFocus => FocusedNpcIndex >= 0 || FocusedDropId >= 0 || !string.IsNullOrEmpty(FocusedRemotePlayerId);

        public void ClearRemotePlayerFocus()
        {
            if (pendingApproachKind == WorldApproachKind.RemotePlayer)
                CancelWorldApproach(clearMotorMove: true);
            FocusedRemotePlayerId = null;
            remotePlayerFocusExplicit = false;
            combat?.SetWorldFocusActive(HasAnyWorldFocus);
        }

        public void FocusDrop(long dropId) => FocusDrop(dropId, explicitFocus: true);

        public void FocusDrop(long dropId, bool explicitFocus)
        {
            var loot = LootSession;
            if (dropId < 0 || loot == null || loot.Container.GetByDropId(dropId) == null)
            {
                ClearDropFocus();
                return;
            }

            if (pendingApproachKind != WorldApproachKind.Drop || pendingApproachDropId != dropId)
                CancelWorldApproach(clearMotorMove: true);
            FocusedDropId = dropId;
            dropFocusExplicit = explicitFocus;
            ClearInteractableFocus();
            ClearNpcFocus();
            if (explicitFocus)
            {
                ClearRemotePlayerFocus();
                combat?.ClearFocus();
            }
            combat?.SetWorldFocusActive(true);
        }

        public void FocusInteractable(string id) => FocusInteractable(id, explicitFocus: true);

        public void FocusInteractable(string id, bool explicitFocus)
        {
            var worldInter = InteractableSession;
            if (string.IsNullOrEmpty(id) || worldInter == null ||
                !worldInter.IsAnchorActiveInCurrentZone(id) ||
                !worldInter.TryGetDef(id, out var focusDef) ||
                focusDef.kind == HuyenLo.Gameplay.Domain.WorldInteractableKind.SafeAnchor ||
                focusDef.kind == HuyenLo.Gameplay.Domain.WorldInteractableKind.EdgeExit)
            {
                ClearInteractableFocus();
                return;
            }

            if (pendingApproachKind != WorldApproachKind.Interactable ||
                !string.Equals(pendingApproachInteractableId, id, StringComparison.Ordinal))
                CancelWorldApproach(clearMotorMove: true);
            FocusedInteractableId = id;
            interactableFocusExplicit = explicitFocus;
            ClearDropFocus();
            ClearNpcFocus();
            if (explicitFocus)
            {
                ClearRemotePlayerFocus();
                combat?.CancelPending();
                combat?.ClearFocus();
            }
        }

        public void ClearNpcFocus()
        {
            if (pendingApproachKind == WorldApproachKind.Npc)
                CancelWorldApproach(clearMotorMove: true);
            FocusedNpcIndex = -1;
            npcFocusExplicit = false;
            combat?.SetWorldFocusActive(HasAnyWorldFocus);
        }

        public void ClearDropFocus()
        {
            if (pendingApproachKind == WorldApproachKind.Drop)
                CancelWorldApproach(clearMotorMove: true);
            if (FocusedDropId < 0) return;
            FocusedDropId = -1;
            dropFocusExplicit = false;
            combat?.SetWorldFocusActive(HasAnyWorldFocus);
        }

        public void ClearInteractableFocus()
        {
            if (pendingApproachKind == WorldApproachKind.Interactable)
                CancelWorldApproach(clearMotorMove: true);
            FocusedInteractableId = null;
            interactableFocusExplicit = false;
        }

        private void HandleWorldClickFocus()
        {
            if (HasBlockingModal || HasEntryPrompt || IsTextInputFocused || ConsumedGameplayInputThisFrame || IsDevOpen)
                return;
            if (combat == null || !combat.enabled || !combat.CombatEnabled || combat.PlayerHP <= 0)
                return;

            var mouse = Mouse.current;
            if (cachedMainCamera == null || !cachedMainCamera.isActiveAndEnabled)
                cachedMainCamera = Camera.main;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame || cachedMainCamera == null)
                return;

            Vector2 screenPos = mouse.position.ReadValue();
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;
            if (probeDebugTools != null && probeDebugTools.ContainsPointer(screenPos))
                return;
            if (probeSkillPreview != null && probeSkillPreview.ContainsPointer(screenPos))
                return;
            if (arena != null && arena.ContainsPointer(screenPos))
                return;

            Vector2 worldClick = cachedMainCamera.ScreenToWorldPoint(screenPos);

            // NSO click priority: NPC -> RemotePlayer -> GroundItem -> Interactable -> Mob.
            if (IsWorldPointOnNpc(worldClick))
            {
                ClearRemotePlayerFocus();
                ClearDropFocus();
                ClearInteractableFocus();
                return;
            }

            if (AmbientPlayers != null && AmbientPlayers.TryFindActorAtWorld(worldClick, out var clickedActor))
            {
                FocusRemotePlayer(clickedActor.actorId, explicitFocus: true);
                return;
            }

            if (TryFindDropAtClick(worldClick, out long dropId))
            {
                ClearRemotePlayerFocus();
                FocusDrop(dropId, explicitFocus: true);
                return;
            }

            if (TryFindInteractableAtClick(worldClick, out string interactableId))
            {
                ClearRemotePlayerFocus();
                FocusInteractable(interactableId, explicitFocus: true);
                return;
            }

            if (combat.Focus >= 0)
            {
                ClearRemotePlayerFocus();
                ClearDropFocus();
                ClearInteractableFocus();
            }
        }

        private bool IsWorldPointOnNpc(Vector2 world)
        {
            if (arena == null || arena.Npcs == null) return false;
            for (int i = 0; i < arena.Npcs.Length; i++)
            {
                var view = arena.Npcs[i].view;
                if (view == null || !view.gameObject.activeInHierarchy || view.sprite == null) continue;
                var bounds = view.sprite.bounds;
                Vector3 pos = view.transform.position;
                Vector3 scale = view.transform.localScale;
                var rect = new Rect(
                    pos.x + bounds.min.x * scale.x - 0.15f,
                    pos.y + bounds.min.y * scale.y - 0.1f,
                    bounds.size.x * Mathf.Abs(scale.x) + 0.3f,
                    bounds.size.y * Mathf.Abs(scale.y) + 0.2f);
                if (rect.Contains(world)) return true;
            }
            return false;
        }

        private bool TryFindDropAtClick(Vector2 world, out long dropId)
        {
            dropId = -1;
            var loot = LootSession;
            if (loot == null) return false;

            const float ClickRadius = 0.55f;
            float bestDistSq = ClickRadius * ClickRadius;
            var entries = loot.Container.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e == null || !loot.IsDropLanded(e)) continue;
                Vector2 center = e.Position + Vector2.up * 0.22f;
                float distSq = (world - center).sqrMagnitude;
                if (distSq <= bestDistSq)
                {
                    bestDistSq = distSq;
                    dropId = e.DropId;
                }
            }
            return dropId >= 0;
        }

        private bool TryFindInteractableAtClick(Vector2 world, out string interactableId)
        {
            interactableId = null;
            var worldInter = InteractableSession;
            if (worldInter == null || worldInter.Anchors == null) return false;

            const float ClickRadius = 0.85f;
            float bestDistSq = ClickRadius * ClickRadius;
            for (int i = 0; i < worldInter.Anchors.Count; i++)
            {
                var a = worldInter.Anchors[i];
                if (a == null || string.IsNullOrEmpty(a.id)) continue;
                if (a.kind == HuyenLo.Gameplay.Domain.WorldInteractableKind.SafeAnchor ||
                    a.kind == HuyenLo.Gameplay.Domain.WorldInteractableKind.EdgeExit)
                    continue;
                if (!worldInter.IsAnchorActiveInCurrentZone(a.id)) continue;
                if (!worldInter.TryGetAnchorPosition(a.id, out var pos)) continue;
                Vector2 center = new Vector2(pos.x, pos.y + 0.5f);
                float distSq = (world - center).sqrMagnitude;
                if (distSq <= bestDistSq)
                {
                    bestDistSq = distSq;
                    interactableId = a.id;
                }
            }
            return !string.IsNullOrEmpty(interactableId);
        }

        private void FacePairForNpcInteraction(int npcIndex)
        {
            if (arena == null || arena.Npcs == null || npcIndex < 0 || npcIndex >= arena.Npcs.Length) return;
            var view = arena.Npcs[npcIndex].view;
            if (view == null) return;
            var m = EnsureMotor();
            float playerX = m != null ? m.Position.x : (economy != null ? economy.transform.position.x : view.transform.position.x);
            float dx = view.transform.position.x - playerX;
            if (Mathf.Abs(dx) <= 0.02f) return;
            view.flipX = dx > 0f;
            m?.FaceAction(dx > 0f ? 1 : -1);
        }

        public void OpenNpcDialogue(NpcId npcId)
        {
            int idx = (int)npcId;
            if (arena == null || arena.Npcs == null || idx < 0 || idx >= arena.Npcs.Length) return;
            CancelWorldApproach(clearMotorMove: true);
            bool keepPinned = FocusedNpcIndex == idx && npcFocusExplicit;
            FocusedNpcIndex = idx;
            npcFocusExplicit = keepPinned;
            combat?.CancelPending();
            combat?.ReleaseAutoFocusForWorldTarget();
            if (combat != null) combat.SetWorldFocusActive(true);

            FacePairForNpcInteraction(FocusedNpcIndex);
            ClearRemotePlayerFocus();
            modalStack.Clear();
            modalSelections.Clear();
            modalStack.Add(ArenaModalKind.NpcDialogue);
            RefreshModalVisibility();
            if (dialogueWindow != null) dialogueWindow.Open(npcId);
            SelectInitialModalControl();
            MarkGameplayInputConsumed();
        }

        public void OpenRemotePlayerMenu(RemotePlayerActor actor)
        {
            if (actor == null) return;
            CancelWorldApproach(clearMotorMove: true);
            FocusedRemotePlayerId = actor.actorId;
            remotePlayerFocusExplicit = true;
            ClearNpcFocus();
            combat?.CancelPending();
            combat?.ReleaseAutoFocusForWorldTarget();
            combat?.SetWorldFocusActive(true);

            modalStack.Clear();
            modalSelections.Clear();
            modalStack.Add(ArenaModalKind.NpcDialogue);
            RefreshModalVisibility();
            if (dialogueWindow != null) dialogueWindow.OpenForRemotePlayer(actor);
            SelectInitialModalControl();
            MarkGameplayInputConsumed();
        }

        public void OpenPlayerInspect(RemotePlayerActor actor)
        {
            if (actor == null) return;
            if (TopModal == ArenaModalKind.NpcDialogue) modalStack.Clear();
            if (playerInspectWindow == null)
            {
                Transform modalHost = inventoryWindow != null && inventoryWindow.transform.parent != null
                    ? inventoryWindow.transform.parent
                    : transform;
                var go = new GameObject("PlayerInspectWindow", typeof(RectTransform), typeof(ArenaPlayerInspectWindow));
                go.transform.SetParent(modalHost, false);
                ArenaUiStyle.Stretch((RectTransform)go.transform);
                playerInspectWindow = go.GetComponent<ArenaPlayerInspectWindow>();
            }
            PushSubModal(ArenaModalKind.PlayerInspect);
            playerInspectWindow.Open(actor);
            SelectInitialModalControl();
        }

        public void Speak(NpcId npcId, string line)
        {
            if (economy == null || !economy.IsWithinNpcRange(npcId))
            {
                ShowToast(false, "Hãy lại gần để trò chuyện.");
                return;
            }
            FacePairForNpcInteraction((int)npcId);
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
            if (TopModal == ArenaModalKind.Death && deathWindow != null)
                deathWindow.Refresh(observing: false);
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
            bool restoreDeath = IsPlayerDead && !IsStartMenuOpen && !deathObserving && deathModalTriggered;
            if (modalStack.Count == 0 && !restoreDeath) return;
            modalStack.Clear();
            modalSelections.Clear();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (restoreDeath)
            {
                var win = EnsureDeathWindow();
                modalStack.Add(ArenaModalKind.Death);
                RefreshModalVisibility();
                win.Refresh(observing: false);
                SelectInitialModalControl();
                MarkGameplayInputConsumed();
                return;
            }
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
            if (IsStartMenuOpen) return true;
            CancelWorldApproach(clearMotorMove: true);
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
            if (IsStartMenuOpen) return true;
            if (combat != null && combat.InPractice && !HasBlockingModal)
            {
                QuestSession.ExitPractice();
                return true;
            }
            CancelWorldApproach(clearMotorMove: true);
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

            if (IsStartMenuOpen) return;

            if (!deathModalTriggered)
            {
                float deathAge = combat.Clock - combat.PlayerDeathAt;
                if (deathAge >= 0.45f)
                {
                    deathModalTriggered = true;
                    OpenDeathModal();
                }
            }
            else if (!deathObserving && TopModal == ArenaModalKind.None)
            {
                OpenDeathModal(consumeInput: false);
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

        public bool TriggerSelfDefeat()
        {
            CloseAllModals();
            combat?.GetComponent<BambooProbeInput>()?.StopHunt();
            CancelWorldApproach(clearMotorMove: true);
            if (combat == null || !combat.CombatEnabled || combat.PlayerHP <= 0)
                return false;
            if (combat.InPractice)
                (QuestSession ?? FindAnyObjectByType<QuestSession>())?.ExitPractice();
            if (!combat.TriggerSelfDefeat())
                return false;
            OpenDeathModal(consumeInput: true);
            ShowToast(true, "Đã tự sát thoát kẹt · Chọn hồi phục về Vân Khê Thôn.", ToastCategory.System);
            return true;
        }

        public void ReturnToSafeSpawnFromDeath()
        {
            if (combat == null) return;
            if (combat.InPractice)
            {
                combat.ReturnPlayerToSafeSpawn(combat.GetComponent<BambooProbeMotor>()?.SpawnPosition ?? Vector2.zero);
                (QuestSession ?? FindAnyObjectByType<QuestSession>())?.ExitPractice();
                UpdateDeathFlow();
                ShowToast(true, "Đã rời Luận Võ Đài về Vân Khê Thôn.");
                return;
            }
            var zoneMgr = ZoneManager;
            if (zoneMgr != null && zoneMgr.CurrentZoneId != Simulation.ArenaMockZoneManager.SandboxZoneId)
            {
                var vkZone = zoneMgr.FindZone(Simulation.ArenaMockZoneManager.VanKheZoneId);
                Vector2 villageSpawn = vkZone != null && vkZone.defaultEntryPos != Vector2.zero
                    ? vkZone.defaultEntryPos
                    : new Vector2(16.5f, 2.30f);
                zoneMgr.SwitchZone(Simulation.ArenaMockZoneManager.VanKheZoneId, villageSpawn);
                combat.ReturnPlayerToSafeSpawn(villageSpawn);
                UpdateDeathFlow();
                ShowToast(true, "Đã hồi phục về Vân Khê Thôn");
                return;
            }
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
            bool showWorldUi = !IsStartMenuOpen;
            if (hudView != null && hudView.gameObject.activeSelf != showWorldUi)
                hudView.gameObject.SetActive(showWorldUi);
            if (worldOverlay != null && worldOverlay.gameObject.activeSelf != showWorldUi)
                worldOverlay.gameObject.SetActive(showWorldUi);
            bool hideBottom = IsStartMenuOpen || HasEntryPrompt || TopModal is ArenaModalKind.Inventory or ArenaModalKind.Shop
                or ArenaModalKind.Enhance or ArenaModalKind.Transfer or ArenaModalKind.Storage or ArenaModalKind.PlayerInspect;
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
            if (playerInspectWindow != null) playerInspectWindow.gameObject.SetActive(top == ArenaModalKind.PlayerInspect);
            SyncBottomHudVisibility();
        }
    }
}
