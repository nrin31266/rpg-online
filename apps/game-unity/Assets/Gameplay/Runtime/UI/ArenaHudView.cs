using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    public sealed partial class ArenaHudView : MonoBehaviour
    {
        [SerializeField] private ArenaUiRouter router;

        [Header("Player Cluster")]
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private Image hpFill;
        [SerializeField] private TMP_Text hpText;
        [SerializeField] private Image mpFill;
        [SerializeField] private TMP_Text mpText;
        [SerializeField] private Image expFill;
        [SerializeField] private TMP_Text expText;
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private GameObject foodBuffRoot;
        [SerializeField] private Image foodBuffIcon;
        [SerializeField] private TMP_Text foodBuffText;

        [Header("Target Frame")]
        [SerializeField] private GameObject targetRoot;
        [SerializeField] private GameObject targetHpBarRoot;
        [SerializeField] private TMP_Text targetNameText;
        [SerializeField] private Image targetHpFill;
        [SerializeField] private TMP_Text targetHpText;
        [SerializeField] private Image targetFocusIcon;
        [SerializeField] private TMP_Text targetModeText;
        [SerializeField] private Image targetStatusIcon;
        [SerializeField] private TMP_Text targetStatusText;

        [Header("Top-Right Utilities, Map Info & Tracker")]
        [SerializeField] private Button utilMenuBtn;
        [SerializeField] private Button utilBagBtn;
        [SerializeField] private Button utilChatBtn;
        [SerializeField] private Button utilSettingsBtn;
        [SerializeField] private GameObject mapInfoRoot;
        [SerializeField] private TMP_Text mapInfoBodyText;
        [SerializeField] private GameObject questTrackerRoot;
        [SerializeField] private Button questTrackerToggleBtn;
        [SerializeField] private Image questTrackerPinIcon;
        [SerializeField] private TMP_Text questTrackerBodyText;

        [Header("Skill & Quick Bar")]
        [SerializeField] private Image classBadge;
        [SerializeField] private TMP_Text classLabel;
        [SerializeField] private TMP_Text selectedSkillPillText;
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private SkillSlotUi[] skillSlots;
        [SerializeField] private Button executeButton;
        [SerializeField] private TMP_Text executeButtonText;
        [SerializeField] private Button autoButton;
        [SerializeField] private TMP_Text autoModeText;
        [SerializeField] private QuickConsumableUi quickHp;
        [SerializeField] private QuickConsumableUi quickMp;
        [SerializeField] private QuickConsumableUi quickFood;

        [System.Serializable]
        public sealed class SkillSlotUi
        {
            public Button button;
            public Image icon;
            public Image selection;
            public Image cooldownRing;
            public Image unavailable;
            public Image lockIcon;
            public TMP_Text cooldownText;
            public TMP_Text keyText;
        }

        [System.Serializable]
        public sealed class QuickConsumableUi
        {
            public Button button;
            public Image icon;
            public Image cooldownRing;
            public TMP_Text keyText;
            public TMP_Text countOrTimerText;
        }

        private BambooProbeInput playerInput;
        private static readonly string[] SkillNames =
        {
            "Kiếm Pháp Tân Lữ",
            "Thanh Phong Trảm", "Phần Viêm Trảm", "Thiên Cương Kiếm Khí",
            "Linh Vũ Tiễn", "Tam Tinh Tiễn", "Huyền Băng Tiễn"
        };

        // Cached primitives so LateUpdate performs zero string/bag allocations unless state actually changed.
        private int lastLevel = -1, lastHp = -1, lastMaxHp = -1, lastMp = -1, lastMaxMp = -1;
        private long lastExpValue = -1;
        private bool lastUnlimitedMp;
        private long lastGold = -1;
        private int lastFoodSeconds = -1;
        private string lastFoodId;
        private GameObject hpPotionBuffRoot;
        private Image hpPotionBuffIcon;
        private TMP_Text hpPotionBuffText;
        private int lastHpBuffSec = -1;
        private string lastHpBuffId;
        private GameObject mpPotionBuffRoot;
        private Image mpPotionBuffIcon;
        private TMP_Text mpPotionBuffText;
        private int lastMpBuffSec = -1;
        private string lastMpBuffId;
        private ArenaMockZoneManager cachedZoneManager;
        private int lastTargetIdx = -99, lastTargetHp = -1, lastTargetMaxHp = -1, lastTargetElem = -1;
        private bool lastTargetLinhBien, lastTargetBossEcho;
        private int lastNpcIdx = -99;
        private bool lastNpcInRange;
        private bool lastNpcPinned;
        private long lastDropId = -1;
        private bool lastDropInRange;
        private bool lastDropPinned;
        private string lastInteractableId;
        private bool lastInteractableInRange;
        private bool lastInteractablePinned;
        private string lastRemotePlayerId;
        private int lastRemotePlayerHp = -1;
        private bool lastRemotePlayerInRange;
        private bool lastRemotePlayerPinned;
        private int lastTrackerLevel = -1, lastTrackerClass = -1;
        private bool trackerDirty = true;
        private string lastTrackerBody;
        private TMP_Text questTrackerTitleText;
        private QuestSession subscribedQuestSession;
        private BambooProbeCombatSession.FocusMode lastSelectionMode = (BambooProbeCombatSession.FocusMode)(-1);
        private int lastTargetStatusKind = -1;
        private int lastPlayerClass = -1, lastSelectedSkill = -1;
        private bool lastHasWeapon = true;
        private BambooProbeInput.AttackMode lastAutoMode = (BambooProbeInput.AttackMode)(-1);
        private string lastFeedback;
        private readonly int[] lastSkillCdTenths = { -1, -1, -1 };
        private readonly bool[] lastSkillUnlocked = new bool[3];
        private readonly bool[] lastSkillEnoughMp = new bool[3];

        private int cachedHpCount = -1, cachedMpCount = -1, cachedFoodCount = -1;
        private Sprite cachedHpIcon, cachedMpIcon, cachedFoodIcon;
        private int lastHpCdTenths = -1, lastMpCdTenths = -1, lastFoodSecQuick = -1;

        private int lastOrdinaryCount = -1, lastLinhCount = -1;
        private bool lastHasBoss, lastBossAlive;
        private string lastZoneTitle;
        private bool mapInfoVisible;
        private bool trackerExpanded = true;
        private Button utilDevBtn;
        private TMP_Text mapInfoTitleText;
        private Image questTrackerCardBg;
        private Image questTrackerIcon;
        private Image questTrackerAccent;
        private float questTrackerAttentionUntil;
        private QuestState lastTrackerState = QuestState.Locked;

        public bool IsTrackerExpanded => trackerExpanded;
        public bool IsMapInfoVisible => mapInfoVisible;

        public void SetBottomHudVisible(bool visible)
        {
            if (executeButton != null) executeButton.transform.parent.gameObject.SetActive(visible);
            if (quickHp?.button != null) quickHp.button.transform.parent.gameObject.SetActive(visible);
            if (selectedSkillPillText != null) selectedSkillPillText.transform.parent.gameObject.SetActive(visible);
            if (feedbackText != null) feedbackText.gameObject.SetActive(visible);
            if (huntButton != null) huntButton.gameObject.SetActive(visible);
            if (autoStatusPill != null && !visible) autoStatusPill.SetActive(false);
        }


        private void Awake()
        {
            CacheQuestTrackerTitle();
        }

        private void OnEnable()
        {
            SubscribeQuestSession();
            trackerDirty = true;
        }

        private void OnDisable()
        {
            UnsubscribeQuestSession();
        }

        private void CacheQuestTrackerTitle()
        {
            if (questTrackerTitleText != null || questTrackerRoot == null) return;
            var texts = questTrackerRoot.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i].name == "Title")
                {
                    questTrackerTitleText = texts[i];
                    break;
                }
            }
            if (questTrackerTitleText != null)
                questTrackerTitleText.text = "<color=#FFE27A>Nhiệm vụ [Q]</color>";
            if (questTrackerRoot != null)
            {
                if (questTrackerCardBg == null) questTrackerCardBg = questTrackerRoot.GetComponent<Image>();
                if (questTrackerIcon == null)
                {
                    var qIconTf = questTrackerRoot.transform.Find("Hdr/QIcon");
                    if (qIconTf != null) questTrackerIcon = qIconTf.GetComponent<Image>();
                }
                if (questTrackerAccent == null)
                {
                    var existing = questTrackerRoot.transform.Find("QuestAccentBar");
                    if (existing != null)
                    {
                        questTrackerAccent = existing.GetComponent<Image>();
                    }
                    else
                    {
                        var barRt = ArenaUiStyle.CreateRect("QuestAccentBar", questTrackerRoot.transform);
                        var barLe = barRt.gameObject.AddComponent<LayoutElement>();
                        barLe.ignoreLayout = true;
                        barRt.anchorMin = new Vector2(0f, 0f);
                        barRt.anchorMax = new Vector2(0f, 1f);
                        barRt.pivot = new Vector2(0f, 0.5f);
                        barRt.anchoredPosition = new Vector2(2f, 0f);
                        barRt.sizeDelta = new Vector2(3f, -8f);
                        questTrackerAccent = barRt.gameObject.AddComponent<Image>();
                        questTrackerAccent.raycastTarget = false;
                        questTrackerAccent.color = new Color(1.0f, 0.88f, 0.48f, 0.72f);
                    }
                }
                if (!questTrackerRoot.TryGetComponent<Canvas>(out _))
                {
                    var trackerCanvas = questTrackerRoot.AddComponent<Canvas>();
                    trackerCanvas.overrideSorting = false;
                    trackerCanvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2;
                    questTrackerRoot.AddComponent<GraphicRaycaster>();
                }
            }
            if (questTrackerBodyText != null)
            {
                questTrackerBodyText.richText = true;
                questTrackerBodyText.lineSpacing = 4f;
                questTrackerBodyText.textWrappingMode = TextWrappingModes.Normal;
                if (questTrackerBodyText.TryGetComponent<LayoutElement>(out var bodyLe))
                {
                    bodyLe.minHeight = 0f;
                    bodyLe.preferredHeight = -1f;
                }
            }
            if (targetNameText != null) targetNameText.richText = true;
        }

        private void EnsureDevDockButton()
        {
            if (utilDevBtn != null) return;
            var dock = utilSettingsBtn != null ? utilSettingsBtn.transform.parent as RectTransform
                : utilMenuBtn != null ? utilMenuBtn.transform.parent as RectTransform : null;
            if (dock == null) return;

            for (int i = 0; i < dock.childCount; i++)
            {
                if (dock.GetChild(i).name == "UtilDev")
                {
                    utilDevBtn = dock.GetChild(i).GetComponent<Button>();
                    break;
                }
            }

            if (utilDevBtn == null && utilSettingsBtn != null)
            {
                var devGo = Instantiate(utilSettingsBtn.gameObject, dock);
                devGo.name = "UtilDev";
                devGo.transform.SetSiblingIndex(0);
                utilDevBtn = devGo.GetComponent<Button>();
                utilDevBtn.onClick.RemoveAllListeners();
            }

            if (utilDevBtn != null)
            {
                var texts = utilDevBtn.GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    if (texts[i].name == "Key") texts[i].text = "F12";
                }
                var keyBg = utilDevBtn.transform.Find("KeyBg") as RectTransform;
                if (keyBg != null) keyBg.sizeDelta = new Vector2(22f, 12f);
            }

            dock.sizeDelta = new Vector2(192f, 34f);
            if (dock.TryGetComponent<LayoutElement>(out var le))
            {
                le.minWidth = 192f;
                le.preferredWidth = 192f;
            }
        }

        private ArenaTravelChart miniMap, lootCircle;
        private GameObject localMapFrame;
        private TMP_Text miniMapTitle;
        private Button huntButton;
        private Image huntButtonBg;
        private TMP_Text huntLabel;
        private GameObject autoStatusPill;
        private TMP_Text autoStatusText;
        private string lastHuntSpecies, lastMiniMapZone;
        private bool lastHunting, lastHuntBtnHunting, huntBtnInitialized, lastHuntPillActive, lastHuntLinhActive;
        private float nextQuestPulseAt;
        public bool MiniMapVisible => localMapFrame != null && localMapFrame.activeSelf;
        public void ToggleMiniMap()
        {
            if (localMapFrame != null) localMapFrame.SetActive(!MiniMapVisible);
        }

        private void BuildTravelControls()
        {
            if (miniMap != null || playerInput == null) return;
            BuildTravelControls(router.Theme, () => router.OpenUtility(UtilityPopoverKind.Atlas), () =>
            {
                if (playerInput.Hunting) playerInput.StopHunt();
                else router.OpenUtility(UtilityPopoverKind.Hunt);
            });
        }

        private void BuildTravelControls(ArenaUiTheme theme, UnityEngine.Events.UnityAction openMap,
            UnityEngine.Events.UnityAction hunt)
        {
            var dock = utilSettingsBtn.transform.parent as RectTransform;
            var map = Instantiate(utilChatBtn, dock);
            map.name = "UtilMap";
            map.transform.SetSiblingIndex(utilChatBtn.transform.GetSiblingIndex());
            map.transform.Find("Icon").GetComponent<Image>().sprite = theme.mapInfoIcon;
            map.GetComponentInChildren<TMP_Text>(true).text = "M";
            map.onClick = new Button.ButtonClickedEvent();
            map.onClick.AddListener(openMap);
            float width = dock.childCount * 34 + (dock.childCount - 1) * dock.GetComponent<HorizontalLayoutGroup>().spacing;
            dock.sizeDelta = new Vector2(width, 34);
            if (dock.TryGetComponent<LayoutElement>(out var layout))
                layout.minWidth = layout.preferredWidth = width;

            // Keep SelectedSkillPill aligned above the 3 skill slots, leaving room on the right for AutoHunt above ExecuteBtn.
            if (selectedSkillPillText != null && selectedSkillPillText.transform.parent is RectTransform skillPillRt)
            {
                skillPillRt.anchorMin = skillPillRt.anchorMax = new Vector2(1f, 0f);
                skillPillRt.pivot = new Vector2(1f, 0f);
                skillPillRt.anchoredPosition = new Vector2(-78f, 78f);
                skillPillRt.sizeDelta = new Vector2(240f, 22f);
            }

            var huntBg = ArenaUiStyle.CreateSlicedImage("AutoHunt", transform,
                theme.hudActionSquare != null ? theme.hudActionSquare : theme.hudUtilBtn, 1.0f);
            var huntRect = huntBg.rectTransform;
            huntRect.anchorMin = huntRect.anchorMax = new Vector2(1f, 0f);
            huntRect.pivot = new Vector2(1f, 0f);
            huntRect.anchoredPosition = new Vector2(-14f, 78f);
            huntRect.sizeDelta = new Vector2(58f, 44f);
            huntButton = huntBg.gameObject.AddComponent<Button>();
            huntButton.targetGraphic = huntBg;
            huntButtonBg = huntBg;
            huntButton.onClick.AddListener(hunt);

            var icon = ArenaUiStyle.CreateRect("Swords", huntRect).gameObject.AddComponent<Image>();
            icon.sprite = theme.utilAuto;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            icon.rectTransform.pivot = new Vector2(0.5f, 1f);
            icon.rectTransform.anchoredPosition = new Vector2(0f, -5f);
            icon.rectTransform.sizeDelta = new Vector2(19f, 19f);

            huntLabel = ArenaUiStyle.CreateText("Label", huntRect, theme, "Auto [G]", 9.8f,
                ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, outlined: true);
            huntLabel.rectTransform.anchorMin = new Vector2(0f, 0f);
            huntLabel.rectTransform.anchorMax = new Vector2(1f, 0f);
            huntLabel.rectTransform.pivot = new Vector2(0.5f, 0f);
            huntLabel.rectTransform.anchoredPosition = new Vector2(0f, 3f);
            huntLabel.rectTransform.sizeDelta = new Vector2(-4f, 15f);

            var statusPill = ArenaUiStyle.CreateSlicedImage("AutoStatusPill", transform, theme.hudPillBg, 1.0f);
            statusPill.raycastTarget = false;
            statusPill.rectTransform.anchorMin = statusPill.rectTransform.anchorMax = new Vector2(1f, 0f);
            statusPill.rectTransform.pivot = new Vector2(1f, 0f);
            statusPill.rectTransform.anchoredPosition = new Vector2(-14f, 126f);
            statusPill.rectTransform.sizeDelta = new Vector2(176f, 20f);
            autoStatusText = ArenaUiStyle.CreateText("Label", statusPill.transform, theme, "Đang Auto", 10.5f,
                ArenaUiStyle.TextGreen, TextAlignmentOptions.Center, bold: true, outlined: true);
            ArenaUiStyle.Stretch(autoStatusText.rectTransform, 6f, 2f, 6f, 2f);
            autoStatusPill = statusPill.gameObject;
            autoStatusPill.SetActive(false);

            var mapFrameBg = ArenaUiStyle.CreateSlicedImage("LocalMapFrame", transform,
                theme.hudPillBg != null ? theme.hudPillBg : theme.hudUtilBtn, 1.0f);
            mapFrameBg.color = new Color(0.08f, 0.11f, 0.14f, 0.92f);
            mapFrameBg.raycastTarget = false;
            var frameRt = mapFrameBg.rectTransform;
            frameRt.anchorMin = frameRt.anchorMax = Vector2.up;
            frameRt.anchoredPosition = new Vector2(142f, -155f);
            frameRt.sizeDelta = new Vector2(256f, 96f);
            localMapFrame = mapFrameBg.gameObject;

            miniMapTitle = ArenaUiStyle.CreateText("MiniMapTitle", frameRt, theme, "Bản đồ", 9.8f,
                ArenaUiStyle.TextGold, TextAlignmentOptions.Left, bold: true, outlined: true);
            miniMapTitle.raycastTarget = false;
            miniMapTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            miniMapTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            miniMapTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            miniMapTitle.rectTransform.anchoredPosition = new Vector2(0f, -2f);
            miniMapTitle.rectTransform.sizeDelta = new Vector2(-12f, 16f);

            var miniHint = ArenaUiStyle.CreateText("MiniMapHint", frameRt, theme, "[M]", 9f,
                ArenaUiStyle.TextMuted, TextAlignmentOptions.Right, bold: true, outlined: true);
            miniHint.raycastTarget = false;
            miniHint.rectTransform.anchorMin = new Vector2(1f, 1f);
            miniHint.rectTransform.anchorMax = new Vector2(1f, 1f);
            miniHint.rectTransform.pivot = new Vector2(1f, 1f);
            miniHint.rectTransform.anchoredPosition = new Vector2(-6f, -2f);
            miniHint.rectTransform.sizeDelta = new Vector2(36f, 16f);

            var small = ArenaUiStyle.CreateRect("LocalMap", frameRt);
            ArenaUiStyle.Stretch(small, 4f, 4f, 4f, 19f);
            var smallCanvas = small.gameObject.AddComponent<Canvas>();
            smallCanvas.overrideSorting = false;
            smallCanvas.additionalShaderChannels = AdditionalCanvasShaderChannels.None;
            miniMap = small.gameObject.AddComponent<ArenaTravelChart>();
            if (!router) return;
            miniMap.Bind(router, ArenaTravelChart.Mode.Local);
            localMapFrame.SetActive(true);
            var overlay = ArenaUiStyle.CreateRect("AutoLootRange", transform);
            overlay.SetAsFirstSibling();
            ArenaUiStyle.Stretch(overlay);
            var overlayCanvas = overlay.gameObject.AddComponent<Canvas>();
            overlayCanvas.overrideSorting = false;
            overlayCanvas.additionalShaderChannels = AdditionalCanvasShaderChannels.None;
            lootCircle = overlay.gameObject.AddComponent<ArenaTravelChart>();
            lootCircle.Bind(router, ArenaTravelChart.Mode.Radius);
            overlay.gameObject.SetActive(false);
        }

        private void SubscribeQuestSession()
        {
            var qs = router != null ? router.QuestSession : FindAnyObjectByType<QuestSession>();
            if (qs == null || subscribedQuestSession == qs) return;
            UnsubscribeQuestSession();
            subscribedQuestSession = qs;
            subscribedQuestSession.OnQuestStateChanged += MarkTrackerDirty;
        }

        private void UnsubscribeQuestSession()
        {
            if (subscribedQuestSession != null)
            {
                subscribedQuestSession.OnQuestStateChanged -= MarkTrackerDirty;
                subscribedQuestSession = null;
            }
        }

        private void MarkTrackerDirty() => trackerDirty = true;

        private void PlaceMapInfoAfterQuest()
        {
            if (mapInfoRoot && questTrackerRoot && mapInfoRoot.transform.parent == questTrackerRoot.transform.parent)
                mapInfoRoot.transform.SetAsLastSibling();
        }

        private void Start()
        {
            PlaceMapInfoAfterQuest();
            if (router == null) router = GetComponentInParent<ArenaUiRouter>();
            CacheQuestTrackerTitle();
            EnsureDevDockButton();
            SubscribeQuestSession();
            playerInput = FindAnyObjectByType<BambooProbeInput>();
            BuildTravelControls();
            if (mapInfoRoot != null)
            {
                var titles = mapInfoRoot.GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < titles.Length; i++)
                {
                    if (titles[i].name == "Title") { mapInfoTitleText = titles[i]; break; }
                }
                mapInfoRoot.SetActive(mapInfoVisible);
            }

            if (utilMenuBtn != null) utilMenuBtn.onClick.AddListener(() => router.OpenUtility(UtilityPopoverKind.Menu));
            if (utilBagBtn != null) utilBagBtn.onClick.AddListener(() => router.ToggleInventory(CharacterTab.Gear));
            if (utilChatBtn != null) utilChatBtn.onClick.AddListener(() => router.OpenUtility(UtilityPopoverKind.Chat));
            if (utilSettingsBtn != null) utilSettingsBtn.onClick.AddListener(() => router.OpenUtility(UtilityPopoverKind.Settings));
            if (utilDevBtn != null) utilDevBtn.onClick.AddListener(() => router.SetDevPanelOpen(!router.IsDevOpen));
            if (questTrackerToggleBtn != null) questTrackerToggleBtn.onClick.AddListener(ToggleQuestTrackerExpanded);

            if (executeButton != null) executeButton.onClick.AddListener(OnExecuteClicked);
            if (autoButton != null) autoButton.onClick.AddListener(OnToggleAutoClicked);

            if (skillSlots != null)
            {
                for (int i = 0; i < skillSlots.Length; i++)
                {
                    int slotIdx = i;
                    if (skillSlots[i].button != null)
                        skillSlots[i].button.onClick.AddListener(() => OnSkillSlotClicked(slotIdx));
                }
            }
            if (quickHp?.button != null) quickHp.button.onClick.AddListener(() => router.ShowToast(router.Economy.TryQuickHpPotion()));
            if (quickMp?.button != null) quickMp.button.onClick.AddListener(() => router.ShowToast(router.Economy.TryQuickMpPotion()));
            if (quickFood?.button != null) quickFood.button.onClick.AddListener(() => router.ShowToast(router.Economy.TryQuickFood()));

            RebuildBagConsumableCache();
            RefreshTrackerVisual();
            Refresh();
        }

        private void LateUpdate()
        {
            RefreshDynamic();
        }

        public void ToggleMapInfoVisible()
        {
            mapInfoVisible = !mapInfoVisible;
            if (mapInfoRoot != null) mapInfoRoot.SetActive(mapInfoVisible);
            if (mapInfoVisible) RefreshMapInfo(force: true);
        }

        public void ToggleQuestTrackerExpanded()
        {
            trackerExpanded = !trackerExpanded;
            RefreshTrackerVisual();
        }

        public void Refresh()
        {
            RebuildBagConsumableCache();
            lastLevel = lastHp = lastMaxHp = lastMp = lastMaxMp = -1;
            lastExpValue = -1;
            lastGold = -1;
            lastTargetIdx = -99;
            lastNpcIdx = -99;
            lastDropId = -1;
            lastInteractableId = null;
            lastTargetElem = -1;
            lastTargetLinhBien = false;
            lastTargetBossEcho = false;
            lastPlayerClass = lastSelectedSkill = -1;
            lastHpCdTenths = lastMpCdTenths = lastFoodSecQuick = -1;
            lastOrdinaryCount = -1;
            lastHuntSpecies = null;
            lastHuntPillActive = false;
            lastHuntLinhActive = false;
            huntBtnInitialized = false;
            lastMiniMapZone = null;
            trackerDirty = true;
            RefreshDynamic();
        }

        private void RefreshDynamic()
        {
            if (router == null || router.Combat == null) return;
            var combat = router.Combat;
            var econ = router.Economy;
            var theme = router.Theme;

            if (huntLabel != null && playerInput != null)
            {
                bool huntingNow = playerInput.Hunting;
                if (!huntBtnInitialized || lastHuntBtnHunting != huntingNow)
                {
                    huntBtnInitialized = true;
                    lastHuntBtnHunting = huntingNow;
                    huntLabel.text = huntingNow ? "Dừng [G]" : "Auto [G]";
                    huntLabel.color = huntingNow ? ArenaUiStyle.TextGreen : ArenaUiStyle.TextGold;
                    if (huntButtonBg != null)
                        huntButtonBg.color = huntingNow ? new Color(0.56f, 0.96f, 0.68f, 1f) : Color.white;
                }
                if (autoStatusPill != null)
                {
                    bool bottomShown = executeButton == null || executeButton.transform.parent.gameObject.activeSelf;
                    bool showPill = huntingNow && bottomShown;
                    if (autoStatusPill.activeSelf != showPill) autoStatusPill.SetActive(showPill);
                    string curSpecies = playerInput.HuntSpecies ?? string.Empty;
                    bool targetingLinh = showPill && playerInput.HuntLinhBienPriority &&
                        combat.Focus >= 0 && combat.Mobs != null && combat.Focus < combat.Mobs.Length && combat.Mobs[combat.Focus].IsLinhBien;
                    if (showPill && (!lastHuntPillActive || lastHuntSpecies != curSpecies || lastHuntLinhActive != targetingLinh))
                    {
                        lastHuntSpecies = curSpecies;
                        lastHuntLinhActive = targetingLinh;
                        string label = "Tất cả quái";
                        if (!string.IsNullOrEmpty(lastHuntSpecies) && combat.Mobs != null)
                        {
                            for (int i = 0; i < combat.Mobs.Length; i++)
                            {
                                var def = combat.Mobs[i].view?.Definition;
                                if (def != null && def.id == lastHuntSpecies) { label = def.displayName; break; }
                            }
                        }
                        if (autoStatusText != null)
                            autoStatusText.text = targetingLinh ? "Auto · Linh Biến" : $"Auto · {label}";
                    }
                    lastHuntPillActive = showPill;
                }
                bool visible = huntingNow && playerInput.ShowPickupRadius;
                if (lootCircle != null && lootCircle.gameObject.activeSelf != visible) lootCircle.gameObject.SetActive(visible);
            }
            if (miniMapTitle != null && MiniMapVisible)
            {
                if (cachedZoneManager == null) cachedZoneManager = router.Combat.GetComponent<ArenaMockZoneManager>();
                string curZoneId = cachedZoneManager != null ? cachedZoneManager.CurrentZoneId : null;
                if (!string.IsNullOrEmpty(curZoneId) && lastMiniMapZone != curZoneId)
                {
                    lastMiniMapZone = curZoneId;
                    var z = cachedZoneManager.FindZone(curZoneId);
                    miniMapTitle.text = z != null ? z.displayName : "Bản đồ nhỏ";
                }
            }
            RefreshPractice(combat);
            RefreshPlayerCluster(combat, econ);
            AnimateQuestTrackerAttention();
            RefreshTargetFrame(combat, theme);
            RefreshQuestTrackerLive(combat);
            RefreshSkillBar(combat, theme);
            RefreshQuickBar(econ);
            SurvivalHints(combat, econ);
            if (mapInfoVisible) RefreshMapInfo(force: false);
        }

        private bool hpHintShown, mpHintShown, foodHintShown;
        private float nextHint;

        private void SurvivalHints(BambooProbeCombatSession combat, ArenaEconomySession economy)
        {
            if (economy == null || combat.InPractice || combat.PlayerHP <= 0 || router.QuestSession == null) return;
            if (economy.FoodRemainingSeconds > 60) foodHintShown = false;
            if (Time.unscaledTime < nextHint) return;
            var quests = router.QuestSession.Machine;
            bool potions = quests.IsQuestActive("Q5") || quests.IsQuestCompleted("Q5");
            if (potions && !hpHintShown && cachedHpCount > 0 && combat.PlayerHP < .6f * combat.MaxHP)
            {
                hpHintShown = true;
                router.ShowToast(true, "Khí huyết xuống thấp. Nhấn [6] để dùng bình HP.");
            }
            else if (potions && !mpHintShown && cachedMpCount > 0 && combat.PlayerMP < .5f * combat.MaxMP)
            {
                mpHintShown = true;
                router.ShowToast(true, "Linh lực còn dưới một nửa. Nhấn [7] để dùng bình MP.");
            }
            else if (!foodHintShown && economy.FoodRemainingSeconds > 0 && economy.FoodRemainingSeconds <= 60)
            {
                foodHintShown = true;
                router.ShowToast(true, "Thức ăn sắp hết hiệu lực. Khi hết, nhấn [R] để ăn tiếp.");
            }
            else return;
            nextHint = Time.unscaledTime + 5;
        }

        private RectTransform practicePanel;
        private TMP_Text practiceLabel;
        private Button leave;
        private BambooProbeCombatSession.PracticePhase lastPhase;
        private int lastPracticeTime = -1;
        private int lastPracticeAutoExit = -1;

        private void RefreshPractice(BambooProbeCombatSession combat)
        {
            if (!combat.InPractice)
            {
                if (practicePanel != null) practicePanel.gameObject.SetActive(false);
                lastPhase = BambooProbeCombatSession.PracticePhase.None;
                lastPracticeAutoExit = -1;
                return;
            }
            if (practicePanel == null)
            {
                var theme = router.Theme;
                practicePanel = ArenaUiStyle.CreateSlicedImage("Practice", transform, theme.panel, 1f).rectTransform;
                practicePanel.anchorMin = practicePanel.anchorMax = new Vector2(.5f, .81f);
                practiceLabel = ArenaUiStyle.CreateText("Result", practicePanel, theme, "", 14.5f,
                    ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true);
                leave = ArenaUiStyle.CreateButton("Leave", practicePanel, theme, "Về thôn", 136, 38, 14,
                    () => router.QuestSession.ExitPractice());
                ((RectTransform)leave.transform).anchoredPosition = new Vector2(0, -25);
            }
            if (combat.Practice == BambooProbeCombatSession.PracticePhase.Lost && router.TopModal == ArenaModalKind.Death)
            {
                if (practicePanel.gameObject.activeSelf) practicePanel.gameObject.SetActive(false);
                lastPhase = combat.Practice;
                return;
            }
            int autoSec = combat.PracticeAutoExitSeconds;
            if (lastPhase == combat.Practice && lastPracticeTime == combat.PracticeSeconds && lastPracticeAutoExit == autoSec && practicePanel.gameObject.activeSelf)
                return;
            lastPhase = combat.Practice;
            lastPracticeTime = combat.PracticeSeconds;
            lastPracticeAutoExit = autoSec;
            practicePanel.gameObject.SetActive(true);
            bool result = lastPhase >= BambooProbeCombatSession.PracticePhase.Won;
            practicePanel.sizeDelta = result ? new Vector2(410, 114) : new Vector2(330, 44);
            ArenaUiStyle.Stretch(practiceLabel.rectTransform, 8, result ? 52 : 6, 8, 6);
            leave.gameObject.SetActive(result && lastPhase != BambooProbeCombatSession.PracticePhase.Lost);
            practiceLabel.text = lastPhase switch
            {
                BambooProbeCombatSession.PracticePhase.Countdown => $"Chuẩn bị tỷ thí · {lastPracticeTime}s (di chuyển tự do)",
                BambooProbeCombatSession.PracticePhase.Fighting => $"Luận Võ Đài · {lastPracticeTime}s · Esc rời trận",
                BambooProbeCombatSession.PracticePhase.Won => $"Thắng trận! · Tự động về thôn sau {autoSec}s",
                BambooProbeCombatSession.PracticePhase.Lost => $"Bạn đã kiệt sức · Tự động về thôn sau {autoSec}s",
                _ => $"Hòa trận! · Tự động về thôn sau {autoSec}s"
            };
        }

        private void RefreshQuestTrackerLive(BambooProbeCombatSession combat)
        {
            SubscribeQuestSession();
            if (combat.PlayerLevel != lastTrackerLevel || combat.PlayerClass != lastTrackerClass)
            {
                lastTrackerLevel = combat.PlayerLevel;
                lastTrackerClass = combat.PlayerClass;
                trackerDirty = true;
            }
            if (!trackerDirty || questTrackerBodyText == null) return;
            trackerDirty = false;

            var qs = router.QuestSession;
            if (qs == null) return;
            var qState = qs.GetPriorityQuestState();
            if (questTrackerIcon != null && router.Theme != null)
            {
                Sprite desired = qState == QuestState.ReadyToTurnIn && router.Theme.questReady != null
                    ? router.Theme.questReady
                    : router.Theme.questAvailable;
                if (desired != null && questTrackerIcon.sprite != desired)
                    questTrackerIcon.sprite = desired;
            }
            string body = qs.GetHudTrackerBody();
            if (lastTrackerBody != body || lastTrackerState != qState)
            {
                lastTrackerBody = body;
                lastTrackerState = qState;
                questTrackerBodyText.text = body;
                questTrackerAttentionUntil = Time.unscaledTime + 1.4f;
                ResizeQuestTrackerCard();
            }
        }

        private void AnimateQuestTrackerAttention()
        {
            if (questTrackerRoot == null || !questTrackerRoot.activeInHierarchy) return;
            float t = Time.unscaledTime;
            bool flash = t < questTrackerAttentionUntil;
            if (!flash && t < nextQuestPulseAt) return;
            nextQuestPulseAt = t + 0.066f;
            float wave = 0.5f + 0.5f * Mathf.Sin(t * (flash ? 8.0f : 3.2f));
            bool readyOrAvail = lastTrackerState == QuestState.ReadyToTurnIn || lastTrackerState == QuestState.Available;

            if (questTrackerIcon != null)
            {
                float amp = flash ? 0.14f : (readyOrAvail ? 0.09f : 0.04f);
                float s = 1f + amp * wave;
                questTrackerIcon.rectTransform.localScale = new Vector3(s, s, 1f);
                questTrackerIcon.color = readyOrAvail
                    ? Color.Lerp(new Color(0.88f, 0.90f, 0.84f, 1f), Color.white, wave)
                    : Color.white;
            }

            if (questTrackerAccent != null)
            {
                Color c = lastTrackerState switch
                {
                    QuestState.ReadyToTurnIn => Color.Lerp(new Color(0.32f, 0.78f, 0.48f, 0.52f), new Color(0.55f, 0.96f, 0.68f, 0.96f), wave),
                    QuestState.Available => Color.Lerp(new Color(0.35f, 0.70f, 0.88f, 0.48f), new Color(0.58f, 0.90f, 1.00f, 0.94f), wave),
                    QuestState.InProgress => Color.Lerp(new Color(0.76f, 0.62f, 0.30f, 0.36f), new Color(1.00f, 0.89f, 0.48f, 0.82f), wave),
                    _ => new Color(0.55f, 0.55f, 0.55f, 0.25f)
                };
                if (flash) c.a = Mathf.Max(c.a, 0.92f);
                questTrackerAccent.color = c;
            }

            if (questTrackerCardBg != null)
            {
                if (flash)
                {
                    float remain = Mathf.Clamp01((questTrackerAttentionUntil - t) / 1.4f);
                    questTrackerCardBg.color = Color.Lerp(Color.white, new Color(1.00f, 0.94f, 0.78f, 1f), remain * 0.45f);
                }
                else if (questTrackerCardBg.color != Color.white)
                {
                    questTrackerCardBg.color = Color.white;
                }
            }
        }

        private void ResizeQuestTrackerCard()
        {
            if (questTrackerRoot == null) return;
            var cardRt = questTrackerRoot.transform as RectTransform;
            var le = questTrackerRoot.GetComponent<LayoutElement>();

            if (!trackerExpanded || questTrackerBodyText == null)
            {
                const float collapsedW = 190f;
                const float collapsedH = 28f;
                if (le != null) { le.minWidth = 170f; le.preferredWidth = collapsedW; le.preferredHeight = collapsedH; }
                if (cardRt != null) cardRt.sizeDelta = new Vector2(collapsedW, collapsedH);
                if (cardRt != null && cardRt.parent is RectTransform pCollapsed) LayoutRebuilder.MarkLayoutForRebuild(pCollapsed);
                return;
            }

            string text = lastTrackerBody ?? "";
            Vector2 natural = questTrackerBodyText.GetPreferredValues(text, 316f, 0f);
            float desiredW = Mathf.Clamp(Mathf.Max(204f, natural.x + 26f), 204f, 340f);
            float innerW = desiredW - 20f;
            Vector2 wrapped = questTrackerBodyText.GetPreferredValues(text, innerW, 0f);
            float bodyH = Mathf.Max(22f, Mathf.Ceil(wrapped.y + 4f));
            float cardH = 18f + 3f + 5f + 6f + bodyH;

            if (questTrackerBodyText.TryGetComponent<LayoutElement>(out var bodyLe))
            {
                bodyLe.minHeight = 0f;
                bodyLe.preferredHeight = bodyH;
            }
            if (le != null)
            {
                le.minWidth = 204f;
                le.preferredWidth = desiredW;
                le.preferredHeight = cardH;
            }
            if (cardRt != null) cardRt.sizeDelta = new Vector2(desiredW, cardH);
            if (cardRt != null && cardRt.parent is RectTransform parentRt)
                LayoutRebuilder.MarkLayoutForRebuild(parentRt);
        }

        public void PresentVitals(int level, long curExp, int hp, int hpCap, int mp, int mpCap, bool unlimited, long gold)
        {
            if (lastLevel != level || lastExpValue != curExp)
            {
                lastLevel = level;
                lastExpValue = curExp;
                if (levelText != null) levelText.text = lastLevel.ToString();
                if (expFill != null)
                {
                    int needed = ProgressionCurve.ExpRequiredForNextLevel(lastLevel);
                    expFill.fillAmount = lastLevel >= 20 ? 1f : (needed > 0 ? Mathf.Clamp01((float)curExp / needed) : 0f);
                }
                if (expText != null) expText.text = "";
            }

            int maxHp = Mathf.Max(1, hpCap);
            if (lastHp != hp || lastMaxHp != maxHp)
            {
                lastHp = hp;
                lastMaxHp = maxHp;
                if (hpFill != null) hpFill.fillAmount = Mathf.Clamp01((float)lastHp / maxHp);
                if (hpText != null) hpText.text = $"{lastHp} / {maxHp}";
            }

            int maxMp = Mathf.Max(1, mpCap);
            if (lastMp != mp || lastMaxMp != maxMp || lastUnlimitedMp != unlimited)
            {
                lastMp = mp;
                lastMaxMp = maxMp;
                lastUnlimitedMp = unlimited;
                if (mpFill != null) mpFill.fillAmount = lastUnlimitedMp ? 1f : Mathf.Clamp01((float)lastMp / maxMp);
                if (mpText != null) mpText.text = lastUnlimitedMp ? "Linh lực MAX" : $"{lastMp} / {maxMp}";
            }

            if (gold >= 0 && lastGold != gold)
            {
                lastGold = gold;
                if (goldText != null) goldText.text = lastGold.ToString("N0");
            }
        }

        public bool PresentFood(ArenaItemCatalog catalog, string id, float remaining)
        {
            int seconds = string.IsNullOrEmpty(id) ? 0 : Mathf.Max(0, Mathf.CeilToInt(remaining));
            if (!foodBuffRoot || (lastFoodSeconds == seconds && lastFoodId == id)) return false;
            lastFoodSeconds = seconds;
            lastFoodId = id;
            foodBuffRoot.SetActive(seconds > 0);
            if (seconds > 0)
            {
                ((RectTransform)foodBuffRoot.transform).anchoredPosition = new Vector2(198f, -60f);
                if (foodBuffIcon) foodBuffIcon.sprite = catalog?.Get(id)?.icon;
                if (foodBuffText) foodBuffText.text = $"{seconds / 60:00}:{seconds % 60:00}";
            }
            return true;
        }

        private void RefreshPlayerCluster(BambooProbeCombatSession combat, ArenaEconomySession econ)
        {
            PresentVitals(combat.PlayerLevel, econ?.CurrentExp ?? 0, combat.PlayerHP, combat.MaxHP,
                combat.PlayerMP, combat.MaxMP, combat.UnlimitedMP, econ != null ? econ.Gold : -1);
            if (foodBuffRoot != null && econ != null)
            {
                EnsurePotionBuffPills();

                bool foodChanged = PresentFood(econ.Catalog, econ.ActiveFoodTemplateId, econ.FoodRemainingSeconds);

                int hpSec = !string.IsNullOrEmpty(econ.ActiveHpPotionTemplateId) && econ.HpPotionEffectRemaining > 0.01f
                    ? Mathf.CeilToInt(econ.HpPotionEffectRemaining) : 0;
                bool hpChanged = hpSec != lastHpBuffSec || lastHpBuffId != econ.ActiveHpPotionTemplateId;
                if (hpPotionBuffRoot != null && hpChanged)
                {
                    lastHpBuffSec = hpSec;
                    lastHpBuffId = econ.ActiveHpPotionTemplateId;
                    bool active = hpSec > 0;
                    hpPotionBuffRoot.SetActive(active);
                    if (active)
                    {
                        var def = econ.Catalog?.Get(lastHpBuffId);
                        if (hpPotionBuffIcon != null && def != null) hpPotionBuffIcon.sprite = def.icon;
                        if (hpPotionBuffText != null) hpPotionBuffText.text = $"{hpSec}s";
                    }
                }

                int mpSec = !string.IsNullOrEmpty(econ.ActiveMpPotionTemplateId) && econ.MpPotionEffectRemaining > 0.01f
                    ? Mathf.CeilToInt(econ.MpPotionEffectRemaining) : 0;
                bool mpChanged = mpSec != lastMpBuffSec || lastMpBuffId != econ.ActiveMpPotionTemplateId;
                if (mpPotionBuffRoot != null && mpChanged)
                {
                    lastMpBuffSec = mpSec;
                    lastMpBuffId = econ.ActiveMpPotionTemplateId;
                    bool active = mpSec > 0;
                    mpPotionBuffRoot.SetActive(active);
                    if (active)
                    {
                        var def = econ.Catalog?.Get(lastMpBuffId);
                        if (mpPotionBuffIcon != null && def != null) mpPotionBuffIcon.sprite = def.icon;
                        if (mpPotionBuffText != null) mpPotionBuffText.text = $"{mpSec}s";
                    }
                }

                if (foodChanged || hpChanged || mpChanged)
                {
                    float nextX = 198f;
                    if (foodBuffRoot.activeSelf)
                    {
                        nextX += 82f + 4f;
                    }
                    if (hpPotionBuffRoot != null && hpPotionBuffRoot.activeSelf)
                    {
                        ((RectTransform)hpPotionBuffRoot.transform).anchoredPosition = new Vector2(nextX, -60f);
                        nextX += 56f + 4f;
                    }
                    if (mpPotionBuffRoot != null && mpPotionBuffRoot.activeSelf)
                    {
                        ((RectTransform)mpPotionBuffRoot.transform).anchoredPosition = new Vector2(nextX, -60f);
                    }
                }
            }
        }

        private void EnsurePotionBuffPills()
        {
            if (hpPotionBuffRoot != null || foodBuffRoot == null || router == null || router.Theme == null) return;
            var parent = foodBuffRoot.transform.parent;
            var theme = router.Theme;

            (GameObject root, Image icon, TMP_Text txt) MakePill(string name, Color textColor)
            {
                var bg = ArenaUiStyle.CreateSlicedImage(name, parent, theme.hudPillBg, 1.0f);
                bg.rectTransform.anchorMin = bg.rectTransform.anchorMax = new Vector2(0f, 1f);
                bg.rectTransform.pivot = new Vector2(0f, 1f);
                bg.rectTransform.anchoredPosition = new Vector2(198f, -60f);
                bg.rectTransform.sizeDelta = new Vector2(56f, 24f);
                bg.raycastTarget = false;

                var ic = ArenaUiStyle.CreateRect("Icon", bg.transform).gameObject.AddComponent<Image>();
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                ic.rectTransform.pivot = new Vector2(0f, 0.5f);
                ic.rectTransform.anchoredPosition = new Vector2(5f, 0f);
                ic.rectTransform.sizeDelta = new Vector2(16f, 16f);
                ic.raycastTarget = false;

                var tm = ArenaUiStyle.CreateText("Timer", bg.transform, theme, "4s", 11.5f, textColor, TextAlignmentOptions.MidlineLeft, bold: true, outlined: true);
                ArenaUiStyle.Stretch(tm.rectTransform, 23, 2, 4, 2);
                bg.gameObject.SetActive(false);
                return (bg.gameObject, ic, tm);
            }

            (hpPotionBuffRoot, hpPotionBuffIcon, hpPotionBuffText) = MakePill("HpPotionBuffPill", new Color(1.00f, 0.56f, 0.52f));
            (mpPotionBuffRoot, mpPotionBuffIcon, mpPotionBuffText) = MakePill("MpPotionBuffPill", new Color(0.46f, 0.78f, 1.00f));
        }

        private void RefreshTargetFrame(BambooProbeCombatSession combat, ArenaUiTheme theme)
        {
            if (targetRoot == null) return;
            var mobs = combat.Mobs;
            bool hasMob = combat.CombatEnabled && mobs != null && combat.Focus >= 0 && combat.Focus < mobs.Length && mobs[combat.Focus].hp > 0;
            int npcIdx = !hasMob && router != null ? router.FocusedNpcIndex : -1;
            bool hasNpc = npcIdx >= 0 && router.Arena != null && router.Arena.Npcs != null && npcIdx < router.Arena.Npcs.Length;

            string remoteId = !hasMob && !hasNpc && router != null ? router.FocusedRemotePlayerId : null;
            RemotePlayerActor remoteActor = !string.IsNullOrEmpty(remoteId) && router.AmbientPlayers != null
                ? router.AmbientPlayers.GetById(remoteId)
                : null;
            bool hasRemote = remoteActor != null;

            long dropId = !hasMob && !hasNpc && !hasRemote && router != null ? router.FocusedDropId : -1;
            GroundDropEntry drop = dropId >= 0 && router.LootSession != null ? router.LootSession.Container.GetByDropId(dropId) : null;
            bool hasDrop = drop != null;

            string interId = !hasMob && !hasNpc && !hasRemote && !hasDrop && router != null ? router.FocusedInteractableId : null;
            WorldInteractableDef interDef = null;
            bool hasInteractable = !string.IsNullOrEmpty(interId) && router.InteractableSession != null && router.InteractableSession.TryGetDef(interId, out interDef);

            bool hasTarget = hasMob || hasNpc || hasRemote || hasDrop || hasInteractable;

            if (targetRoot.activeSelf != hasTarget)
            {
                targetRoot.SetActive(hasTarget);
                if (!hasTarget)
                {
                    lastTargetIdx = -99;
                    lastNpcIdx = -99;
                    lastNpcPinned = false;
                    lastTargetElem = -1;
                    lastDropId = -1;
                    lastInteractableId = null;
                    lastRemotePlayerId = null;
                    lastRemotePlayerHp = -1;
                }
            }
            if (!hasMob && !hasRemote)
            {
                lastTargetStatusKind = -1;
                lastTargetHp = -1;
            }
            if (!hasTarget) return;

            if (hasNpc)
            {
                lastTargetIdx = -99;
                lastDropId = -1;
                lastInteractableId = null;
                lastRemotePlayerId = null;
                lastRemotePlayerHp = -1;
                if (targetHpBarRoot != null && targetHpBarRoot.activeSelf) targetHpBarRoot.SetActive(false);
                bool inRange = router.Economy != null && router.Economy.IsWithinNpcRange((NpcId)npcIdx);
                bool pinned = router.IsNpcFocusPinned;
                if (lastNpcIdx != npcIdx || lastNpcInRange != inRange || lastNpcPinned != pinned)
                {
                    lastNpcIdx = npcIdx;
                    lastNpcInRange = inRange;
                    lastNpcPinned = pinned;
                    var npc = router.Arena.Npcs[npcIdx];
                    if (targetNameText != null)
                    {
                        targetNameText.text = npc.label;
                        targetNameText.color = ArenaUiStyle.TextLight;
                    }
                    if (targetFocusIcon != null && theme != null)
                        targetFocusIcon.sprite = pinned && theme.focusPinned != null ? theme.focusPinned : theme.focusAuto;
                    if (targetModeText != null) targetModeText.text = pinned ? "Khóa" : "NPC";
                    if (targetStatusIcon != null) targetStatusIcon.enabled = false;
                    if (targetStatusText != null)
                        targetStatusText.text = inRange ? "[E] Tương tác" : "Lại gần để tương tác [E]";
                    ResizeTargetFrame(false);
                }
                return;
            }

            if (hasRemote)
            {
                lastTargetIdx = -99;
                lastNpcIdx = -99;
                lastNpcPinned = false;
                lastDropId = -1;
                lastInteractableId = null;
                if (targetHpBarRoot != null && !targetHpBarRoot.activeSelf) targetHpBarRoot.SetActive(true);

                bool inRange = Vector2.Distance(combat.transform.position, remoteActor.position) <= 2.65f;
                bool pinned = router.IsRemotePlayerFocusPinned;
                int maxHp = Mathf.Max(1, remoteActor.stats.MaxHp);
                if (!string.Equals(lastRemotePlayerId, remoteId, System.StringComparison.Ordinal) ||
                    lastRemotePlayerHp != remoteActor.hp ||
                    lastRemotePlayerInRange != inRange ||
                    lastRemotePlayerPinned != pinned)
                {
                    lastRemotePlayerId = remoteId;
                    lastRemotePlayerHp = remoteActor.hp;
                    lastRemotePlayerInRange = inRange;
                    lastRemotePlayerPinned = pinned;

                    string clsLabel = remoteActor.playerClass == 1 ? "Kiếm" : remoteActor.playerClass == 2 ? "Cung" : "Tân Lữ";
                    if (targetNameText != null)
                    {
                        targetNameText.text = $"{remoteActor.displayName} · Lv.{remoteActor.level} · {clsLabel}";
                        targetNameText.color = Color.white;
                    }
                    if (targetFocusIcon != null && theme != null)
                        targetFocusIcon.sprite = pinned && theme.focusPinned != null ? theme.focusPinned : theme.focusAuto;
                    if (targetModeText != null) targetModeText.text = pinned ? "Khóa" : "Người chơi";
                    if (targetHpFill != null && theme != null)
                    {
                        if (remoteActor.playerClass == 2)
                        {
                            targetHpFill.sprite = theme.meterMobIce != null ? theme.meterMobIce : theme.meterMp;
                            targetHpFill.color = new Color(0.28f, 0.85f, 1.0f, 1f);
                        }
                        else if (remoteActor.playerClass == 1)
                        {
                            targetHpFill.sprite = theme.meterMobFire != null ? theme.meterMobFire : theme.meterHp;
                            targetHpFill.color = new Color(0.96f, 0.28f, 0.24f, 1f);
                        }
                        else
                        {
                            targetHpFill.sprite = theme.meterExpBright != null ? theme.meterExpBright : theme.meterHp;
                            targetHpFill.color = new Color(0.38f, 0.88f, 0.52f, 1f);
                        }
                        targetHpFill.fillAmount = Mathf.Clamp01((float)remoteActor.hp / maxHp);
                    }
                    if (targetHpText != null) targetHpText.text = $"{remoteActor.hp} / {maxHp}";
                    if (targetStatusIcon != null) targetStatusIcon.enabled = false;
                    if (targetStatusText != null)
                        targetStatusText.text = inRange ? "[E] Tương tác · Xem thông tin" : "Lại gần để tương tác [E]";
                    ResizeTargetFrame(true);
                }
                return;
            }

            if (hasDrop)
            {
                lastTargetIdx = -99;
                lastNpcIdx = -99;
                lastNpcPinned = false;
                lastInteractableId = null;
                lastRemotePlayerId = null;
                lastRemotePlayerHp = -1;
                if (targetHpBarRoot != null && targetHpBarRoot.activeSelf) targetHpBarRoot.SetActive(false);

                float pickupRange = router.LootSession.Container.PickupRange;
                bool inRange = (drop.Position - (Vector2)combat.transform.position).sqrMagnitude <= pickupRange * pickupRange + 0.05f;
                bool pinned = router.IsDropFocusPinned;
                if (lastDropId != dropId || lastDropInRange != inRange || lastDropPinned != pinned)
                {
                    lastDropId = dropId;
                    lastDropInRange = inRange;
                    lastDropPinned = pinned;
                    if (targetNameText != null)
                    {
                        if (drop.IsCurrency)
                        {
                            targetNameText.text = $"{drop.GoldAmount:N0} Vàng";
                            targetNameText.color = ArenaUiStyle.TextGold;
                        }
                        else
                        {
                            var def = router.Economy?.Catalog?.Get(drop.TemplateId);
                            string itemName = def != null && !string.IsNullOrEmpty(def.displayName) ? def.displayName : drop.TemplateId;
                            if (drop.EnhanceLevel > 0) itemName = $"{itemName} +{drop.EnhanceLevel}";
                            if (drop.Quantity > 1) itemName = $"{itemName} x{drop.Quantity}";
                            targetNameText.text = itemName;
                            targetNameText.color = RarityTargetColor((ItemRarity)Mathf.Clamp(drop.RarityIndex, 0, (int)ItemRarity.Epic));
                        }
                    }
                    if (targetFocusIcon != null && theme != null)
                        targetFocusIcon.sprite = pinned && theme.focusPinned != null ? theme.focusPinned : theme.focusAuto;
                    if (targetModeText != null) targetModeText.text = pinned ? "Khóa" : "Vật phẩm";
                    if (targetStatusIcon != null) targetStatusIcon.enabled = false;
                    if (targetStatusText != null)
                        targetStatusText.text = inRange ? "[E] Nhặt" : "Lại gần để nhặt [E]";
                    ResizeTargetFrame(false);
                }
                return;
            }

            if (hasInteractable)
            {
                lastTargetIdx = -99;
                lastNpcIdx = -99;
                lastNpcPinned = false;
                lastDropId = -1;
                lastRemotePlayerId = null;
                lastRemotePlayerHp = -1;
                if (targetHpBarRoot != null && targetHpBarRoot.activeSelf) targetHpBarRoot.SetActive(false);

                float interRange = interDef.interactRange > 0f ? interDef.interactRange : WorldInteractableRegistry.DefaultInteractRange;
                bool inRange = (interDef.position - (Vector2)combat.transform.position).sqrMagnitude <= interRange * interRange;
                bool pinned = router.IsInteractableFocusPinned;
                if (lastInteractableId != interId || lastInteractableInRange != inRange || lastInteractablePinned != pinned)
                {
                    lastInteractableId = interId;
                    lastInteractableInRange = inRange;
                    lastInteractablePinned = pinned;
                    if (targetNameText != null)
                    {
                        targetNameText.text = !string.IsNullOrEmpty(interDef.displayName) ? interDef.displayName : interDef.id;
                        targetNameText.color = ArenaUiStyle.TextLight;
                    }
                    if (targetFocusIcon != null && theme != null)
                        targetFocusIcon.sprite = pinned && theme.focusPinned != null ? theme.focusPinned : theme.focusAuto;
                    if (targetModeText != null) targetModeText.text = pinned ? "Khóa" : "Tương tác";
                    if (targetStatusIcon != null) targetStatusIcon.enabled = false;
                    if (targetStatusText != null)
                        targetStatusText.text = inRange ? "[E] Tương tác" : "Lại gần để tương tác [E]";
                    ResizeTargetFrame(false);
                }
                return;
            }

            lastNpcIdx = -99;
            lastNpcPinned = false;
            lastDropId = -1;
            lastInteractableId = null;
            lastRemotePlayerId = null;
            lastRemotePlayerHp = -1;
            if (targetHpBarRoot != null && !targetHpBarRoot.activeSelf) targetHpBarRoot.SetActive(true);

            var target = mobs[combat.Focus];
            int statusKind = combat.Clock < target.frozenUntil ? 1
                : combat.Clock < target.slowUntil ? 2
                : combat.Clock < target.burnUntil ? 3 : 0;
            bool explicitMode = combat.Selection == BambooProbeCombatSession.FocusMode.Explicit;
            int elem = (int)target.element;
            bool isLinh = target.IsLinhBien;
            bool isBoss = target.view != null && target.view.Definition != null && target.view.Definition.boss;
            bool isBossEcho = isBoss && router?.QuestSession?.Machine != null && router.QuestSession.Machine.IsQuestCompleted("Q12");

            if (lastTargetIdx != combat.Focus || lastSelectionMode != combat.Selection || lastTargetElem != elem
                || lastTargetLinhBien != isLinh || lastTargetBossEcho != isBossEcho)
            {
                lastTargetIdx = combat.Focus;
                lastSelectionMode = combat.Selection;
                lastTargetElem = elem;
                lastTargetLinhBien = isLinh;
                lastTargetBossEcho = isBossEcho;
                string name = target.view != null && target.view.Definition != null ? target.view.Definition.displayName : "Mục tiêu";
                int separator = name.IndexOf(" / ", System.StringComparison.Ordinal);
                if (separator >= 0) name = name.Substring(0, separator);
                int dashSeparator = name.IndexOf(" — ", System.StringComparison.Ordinal);
                if (dashSeparator >= 0) name = name.Substring(0, dashSeparator);
                if (isBossEcho) name = "Dư Ảnh Huyền Nham";
                string elemTag = target.element == BambooProbeCombatSession.MobElement.Ice ? "Băng" : "Hỏa";
                string linhTag = isLinh ? " · <color=#D59BFF>Linh Biến</color>" : "";
                if (targetNameText != null)
                {
                    targetNameText.text = $"{name} · Lv.{target.level} · {elemTag}{linhTag}";
                    targetNameText.color = isLinh ? new Color(0.95f, 0.88f, 1.0f, 1f) : ArenaUiStyle.TextLight;
                }
                if (targetFocusIcon != null && theme != null)
                    targetFocusIcon.sprite = explicitMode && theme.focusPinned != null ? theme.focusPinned : theme.focusAuto;
                if (targetModeText != null) targetModeText.text = explicitMode ? "Khóa" : "Tự chọn";
                if (targetHpFill != null && theme != null)
                {
                    targetHpFill.sprite = target.element == BambooProbeCombatSession.MobElement.Ice
                        ? (theme.meterMobIce != null ? theme.meterMobIce : theme.meterMp)
                        : (theme.meterMobFire != null ? theme.meterMobFire : theme.meterHp);
                    targetHpFill.color = Color.white;
                }
                lastTargetStatusKind = -1;
            }

            if (lastTargetHp != target.hp || lastTargetMaxHp != target.stats.hp)
            {
                lastTargetHp = target.hp;
                lastTargetMaxHp = Mathf.Max(1, target.stats.hp);
                if (targetHpFill != null) targetHpFill.fillAmount = Mathf.Clamp01((float)lastTargetHp / lastTargetMaxHp);
                if (targetHpText != null) targetHpText.text = $"{lastTargetHp} / {lastTargetMaxHp}";
            }

            if (lastTargetStatusKind != statusKind && targetStatusIcon != null && targetStatusText != null && theme != null)
            {
                lastTargetStatusKind = statusKind;
                switch (statusKind)
                {
                    case 1: targetStatusIcon.enabled = true; targetStatusIcon.sprite = theme.statusFreeze; targetStatusText.text = "Đóng Băng"; break;
                    case 2: targetStatusIcon.enabled = true; targetStatusIcon.sprite = theme.statusSlow; targetStatusText.text = "Làm Chậm"; break;
                    case 3: targetStatusIcon.enabled = true; targetStatusIcon.sprite = theme.statusBurn; targetStatusText.text = "Bỏng"; break;
                    default: targetStatusIcon.enabled = false; targetStatusText.text = ""; break;
                }
                ResizeTargetFrame(true);
            }
        }

        private void ResizeTargetFrame(bool showHpBar)
        {
            if (targetRoot == null) return;
            float nameW = targetNameText != null ? targetNameText.GetPreferredValues(targetNameText.text).x : 110f;
            float modeW = targetModeText != null ? Mathf.Max(46f, targetModeText.GetPreferredValues(targetModeText.text).x + 6f) : 56f;
            float statusW = targetStatusText != null && !string.IsNullOrEmpty(targetStatusText.text)
                ? targetStatusText.GetPreferredValues(targetStatusText.text).x + 38f
                : 0f;
            float hdrNeeded = 18f + 16f + 6f + nameW + 10f + modeW + 12f;
            float desiredW = Mathf.Clamp(Mathf.Max(196f, Mathf.Max(hdrNeeded, statusW)), 196f, 390f);
            float desiredH = showHpBar ? 64f : 46f;
            if (targetRoot.transform is RectTransform rt)
                rt.sizeDelta = new Vector2(desiredW, desiredH);
            if (targetHpBarRoot != null && targetHpBarRoot.transform is RectTransform hpRt)
                hpRt.sizeDelta = new Vector2(desiredW - 20f, hpRt.sizeDelta.y);
        }

        private void PresentSkillSlot(SkillSlotUi ui, int slot, int skillIdx, bool validForClass, bool unlocked,
            bool selected, float cd, float cdDur, bool enoughMp, bool hasWeapon, int cdTenths, ArenaUiTheme theme)
        {
            if (ui.icon != null && theme != null)
            {
                if (validForClass && theme.skillIcons != null && skillIdx < theme.skillIcons.Length)
                {
                    ui.icon.enabled = true;
                    if (ui.icon.sprite != theme.skillIcons[skillIdx]) ui.icon.sprite = theme.skillIcons[skillIdx];
                    Color desiredColor = unlocked && enoughMp && hasWeapon ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f);
                    if (ui.icon.color != desiredColor) ui.icon.color = desiredColor;
                }
                else if (ui.icon.enabled) ui.icon.enabled = false;
            }
            if (ui.selection != null && ui.selection.enabled != selected) ui.selection.enabled = selected;
            bool unavail = !unlocked || !enoughMp || !hasWeapon;
            if (ui.unavailable != null && ui.unavailable.enabled != unavail) ui.unavailable.enabled = unavail;
            if (ui.lockIcon != null && ui.lockIcon.enabled != !unlocked) ui.lockIcon.enabled = !unlocked;

            if (ui.cooldownRing != null)
            {
                bool showCd = cd > 0.001f;
                if (ui.cooldownRing.enabled != showCd) ui.cooldownRing.enabled = showCd;
                if (showCd) ui.cooldownRing.fillAmount = Mathf.Clamp01(cd / cdDur);
            }
            if (ui.cooldownText != null && lastSkillCdTenths[slot] != cdTenths)
            {
                lastSkillCdTenths[slot] = cdTenths;
                ui.cooldownText.text = cdTenths > 0 ? (cdTenths / 10f).ToString("0.0") : "";
            }
            lastSkillUnlocked[slot] = unlocked;
            lastSkillEnoughMp[slot] = enoughMp;
        }

        private void RefreshSkillBar(BambooProbeCombatSession combat, ArenaUiTheme theme)
        {
            if (lastPlayerClass != combat.PlayerClass)
            {
                lastPlayerClass = combat.PlayerClass;
                if (classBadge != null && theme != null)
                {
                    classBadge.sprite = lastPlayerClass == 2 ? theme.classBow : theme.classSword;
                    classBadge.color = lastPlayerClass == 0 ? new Color(0.75f, 0.75f, 0.75f, 1f) : Color.white;
                }
                if (classLabel != null)
                    classLabel.text = lastPlayerClass == 0 ? "Tân Lữ" : lastPlayerClass == 1 ? "Kiếm" : "Cung";
            }

            bool hasWeapon = combat.CanAttackWithWeapon;
            if (skillSlots != null)
            {
                for (int slot = 0; slot < skillSlots.Length; slot++)
                {
                    var ui = skillSlots[slot];
                    int skillIdx = combat.PlayerClass == 0 ? (slot == 0 ? 0 : -1)
                        : combat.PlayerClass == 1 ? 1 + slot : 4 + slot;
                    bool validForClass = skillIdx >= 0 && skillIdx < BambooProbeCombatSession.Skills.Length;
                    bool unlocked = validForClass && combat.SkillUnlocked(skillIdx);
                    bool selected = validForClass && combat.SelectedSkill == skillIdx;
                    float cd = validForClass ? combat.SkillCooldown(skillIdx) : 0f;
                    float cdDur = validForClass ? Mathf.Max(0.01f, combat.SkillCooldownDuration(skillIdx)) : 1f;
                    bool enoughMp = !validForClass || combat.UnlimitedMP || combat.PlayerMP >= BambooProbeCombatSession.Skills[skillIdx].mp;
                    int cdTenths = cd > 0.01f ? Mathf.CeilToInt(cd * 10f) : 0;

                    PresentSkillSlot(ui, slot, skillIdx, validForClass, unlocked, selected, cd, cdDur,
                        enoughMp, hasWeapon, cdTenths, theme);
                }
            }
            lastHasWeapon = hasWeapon;

            if (lastSelectedSkill != combat.SelectedSkill || lastFeedback != combat.Feedback)
            {
                lastSelectedSkill = combat.SelectedSkill;
                lastFeedback = combat.Feedback;
                if (selectedSkillPillText != null && lastSelectedSkill >= 0 && lastSelectedSkill < BambooProbeCombatSession.Skills.Length)
                {
                    var sk = BambooProbeCombatSession.Skills[lastSelectedSkill];
                    string sName = SkillNames[lastSelectedSkill];
                    selectedSkillPillText.text = $"{sName} · {sk.mp} Linh lực · {sk.cooldown:0.#}s";
                }
                if (feedbackText != null)
                {
                    feedbackText.text = lastFeedback ?? "";
                    feedbackText.enabled = !string.IsNullOrEmpty(lastFeedback);
                }
            }

            if (playerInput == null) playerInput = FindAnyObjectByType<BambooProbeInput>();
            var mode = playerInput != null ? playerInput.AutoMode : BambooProbeInput.AttackMode.Manual;
            bool hunting = playerInput != null && playerInput.Hunting;
            if (lastAutoMode != mode || lastHunting != hunting)
            {
                lastAutoMode = mode;
                lastHunting = hunting;
                if (executeButtonText != null)
                    executeButtonText.text = mode == BambooProbeInput.AttackMode.Manual ? "Đánh [E]" : "Dừng [E]";
                if (autoModeText != null)
                {
                    autoModeText.text = mode switch
                    {
                        BambooProbeInput.AttackMode.Stationary => "Tự: Chỗ",
                        BambooProbeInput.AttackMode.Approach => "Tự: Sát",
                        _ => "Tự [T]"
                    };
                    autoModeText.color = mode == BambooProbeInput.AttackMode.Manual ? ArenaUiStyle.TextMuted : ArenaUiStyle.TextGold;
                }
            }
        }

        private void RefreshQuickBar(ArenaEconomySession econ)
        {
            if (econ == null) return;
            int hpTenths = econ.HpPotionCooldownRemaining > 0.01f ? Mathf.CeilToInt(econ.HpPotionCooldownRemaining * 10f) : 0;
            if (hpTenths != lastHpCdTenths)
            {
                lastHpCdTenths = hpTenths;
                UpdateQuickVisual(quickHp, cachedHpCount, cachedHpIcon, econ.HpPotionCooldownRemaining, ArenaEconomySession.PotionCooldownSeconds);
            }

            int mpTenths = econ.MpPotionCooldownRemaining > 0.01f ? Mathf.CeilToInt(econ.MpPotionCooldownRemaining * 10f) : 0;
            if (mpTenths != lastMpCdTenths)
            {
                lastMpCdTenths = mpTenths;
                UpdateQuickVisual(quickMp, cachedMpCount, cachedMpIcon, econ.MpPotionCooldownRemaining, ArenaEconomySession.PotionCooldownSeconds);
            }

            int foodSec = !string.IsNullOrEmpty(econ.ActiveFoodTemplateId) ? Mathf.CeilToInt(econ.FoodRemainingSeconds) : 0;
            if (foodSec != lastFoodSecQuick)
            {
                lastFoodSecQuick = foodSec;
                UpdateQuickFoodVisual(econ, foodSec);
            }
        }

        private void RebuildBagConsumableCache()
        {
            var econ = router?.Economy;
            if (econ == null || econ.Catalog == null) return;

            cachedHpCount = CountCategory(econ, ItemCategory.HpPotion);
            cachedMpCount = CountCategory(econ, ItemCategory.MpPotion);
            cachedFoodCount = CountCategory(econ, ItemCategory.Food);
            cachedHpIcon = (FindHighestInBag(econ, ItemCategory.HpPotion) ?? econ.Catalog.Get("pot_hp_1"))?.icon;
            cachedMpIcon = (FindHighestInBag(econ, ItemCategory.MpPotion) ?? econ.Catalog.Get("pot_mp_1"))?.icon;
            cachedFoodIcon = (FindHighestInBag(econ, ItemCategory.Food) ?? econ.Catalog.Get("food_1_mach_huong_binh"))?.icon;

            UpdateQuickVisual(quickHp, cachedHpCount, cachedHpIcon, econ.HpPotionCooldownRemaining, ArenaEconomySession.PotionCooldownSeconds);
            UpdateQuickVisual(quickMp, cachedMpCount, cachedMpIcon, econ.MpPotionCooldownRemaining, ArenaEconomySession.PotionCooldownSeconds);
            UpdateQuickFoodVisual(econ, !string.IsNullOrEmpty(econ.ActiveFoodTemplateId) ? Mathf.CeilToInt(econ.FoodRemainingSeconds) : 0);
        }

        private void UpdateQuickVisual(QuickConsumableUi ui, int count, Sprite icon, float cd, float cdMax)
        {
            if (ui == null) return;
            if (ui.icon != null)
            {
                ui.icon.sprite = icon;
                ui.icon.enabled = icon != null;
                ui.icon.color = count > 0 ? Color.white : new Color(0.45f, 0.45f, 0.45f, 0.75f);
            }
            if (ui.cooldownRing != null)
            {
                bool showCd = cd > 0.01f;
                ui.cooldownRing.enabled = showCd;
                if (showCd) ui.cooldownRing.fillAmount = Mathf.Clamp01(cd / cdMax);
            }
            if (ui.countOrTimerText != null)
                ui.countOrTimerText.text = cd > 0.05f ? $"{Mathf.CeilToInt(cd)}s" : count.ToString();
        }

        private void UpdateQuickFoodVisual(ArenaEconomySession econ, int activeSec)
        {
            if (quickFood == null) return;
            var activeDef = activeSec > 0 ? econ.Catalog.Get(econ.ActiveFoodTemplateId) : null;
            Sprite icon = activeDef != null ? activeDef.icon : cachedFoodIcon;
            if (quickFood.icon != null)
            {
                quickFood.icon.sprite = icon;
                quickFood.icon.enabled = icon != null;
                quickFood.icon.color = cachedFoodCount > 0 || activeSec > 0 ? Color.white : new Color(0.45f, 0.45f, 0.45f, 0.75f);
            }
            if (quickFood.cooldownRing != null) quickFood.cooldownRing.enabled = false;
            if (quickFood.countOrTimerText != null)
                quickFood.countOrTimerText.text = activeSec > 0
                    ? (activeSec >= 60 ? $"{activeSec / 60}m" : $"{activeSec}s")
                    : cachedFoodCount.ToString();
        }

        private void RefreshMapInfo(bool force)
        {
            if (mapInfoBodyText == null || router.Combat == null) return;
            var mobs = router.Combat.Mobs;
            int ordinary = 0, linh = 0;
            bool hasBoss = false, bossAlive = false;
            if (mobs != null)
            {
                for (int i = 0; i < mobs.Length; i++)
                {
                    if (mobs[i].view == null || mobs[i].view.Definition == null) continue;
                    if (mobs[i].view.Definition.boss)
                    {
                        hasBoss = true;
                        if (mobs[i].hp > 0) bossAlive = true;
                    }
                    else if (mobs[i].hp > 0 && !mobs[i].view.Definition.dummy)
                    {
                        ordinary++;
                        if (mobs[i].IsLinhBien) linh++;
                    }
                }
            }
            if (cachedZoneManager == null) cachedZoneManager = FindAnyObjectByType<ArenaMockZoneManager>();
            string zoneTitle = cachedZoneManager != null && !string.IsNullOrEmpty(cachedZoneManager.CurrentZoneName) ? cachedZoneManager.CurrentZoneName : "Đấu Trường Thanh Trúc";
            int npcCount = 0;
            if (router.Arena != null && router.Arena.Npcs != null)
            {
                for (int i = 0; i < router.Arena.Npcs.Length; i++)
                {
                    if (router.Arena.Npcs[i]?.view != null && router.Arena.Npcs[i].view.gameObject.activeInHierarchy)
                        npcCount++;
                }
            }
            if (!force && ordinary == lastOrdinaryCount && linh == lastLinhCount && hasBoss == lastHasBoss && bossAlive == lastBossAlive && lastZoneTitle == zoneTitle)
                return;
            lastOrdinaryCount = ordinary;
            lastLinhCount = linh;
            lastHasBoss = hasBoss;
            lastBossAlive = bossAlive;
            lastZoneTitle = zoneTitle;
            if (mapInfoTitleText != null) mapInfoTitleText.text = zoneTitle;
            if (hasBoss)
            {
                mapInfoBodyText.text =
                    $"Quái thường: {ordinary} (Linh: {linh})\n" +
                    $"Boss: {(bossAlive ? "Đang xuất hiện" : "Đã hạ")} · NPC: {npcCount}";
            }
            else if (ordinary > 0)
            {
                mapInfoBodyText.text =
                    $"Quái thường: {ordinary} (Linh: {linh})\n" +
                    $"Khu luyện cấp · NPC: {npcCount}";
            }
            else
            {
                mapInfoBodyText.text = $"Khu vực an toàn · NPC: {npcCount}";
            }
        }

        private void RefreshTrackerVisual()
        {
            if (questTrackerBodyText != null)
                questTrackerBodyText.gameObject.SetActive(trackerExpanded);
            if (questTrackerPinIcon != null && router?.Theme != null)
                questTrackerPinIcon.sprite = trackerExpanded ? router.Theme.trackerPinOn : router.Theme.trackerPinOff;
            ResizeQuestTrackerCard();
        }

        private void OnSkillSlotClicked(int slotIdx)
        {
            var combat = router?.Combat;
            if (combat == null) return;
            int skillIdx = combat.PlayerClass == 0 ? (slotIdx == 0 ? 0 : -1)
                : combat.PlayerClass == 1 ? 1 + slotIdx : 4 + slotIdx;
            if (skillIdx >= 0) combat.SelectSkill(skillIdx);
        }

        private void OnExecuteClicked()
        {
            var combat = router?.Combat;
            if (combat == null) return;
            if (playerInput == null) playerInput = FindAnyObjectByType<BambooProbeInput>();
            if (playerInput != null && playerInput.AutoMode != BambooProbeInput.AttackMode.Manual)
            {
                playerInput.StopAutoAttack();
                return;
            }
            if (router != null && router.TryHandleWorldInteractKey())
                return;
            combat.Execute();
            if (!combat.CanAttackWithWeapon)
                router?.ShowToast(ActionResult.Fail("Cần trang bị vũ khí để tấn công"));
        }

        private void OnToggleAutoClicked()
        {
            if (playerInput == null) playerInput = FindAnyObjectByType<BambooProbeInput>();
            if (playerInput == null) return;
            playerInput.AutoMode = playerInput.AutoMode switch
            {
                BambooProbeInput.AttackMode.Manual => BambooProbeInput.AttackMode.Stationary,
                BambooProbeInput.AttackMode.Stationary => BambooProbeInput.AttackMode.Approach,
                _ => BambooProbeInput.AttackMode.Manual
            };
        }

        private static Color RarityTargetColor(ItemRarity rarity) => rarity switch
        {
            ItemRarity.Uncommon => new Color(0.46f, 0.90f, 0.52f, 1f),
            ItemRarity.Rare => new Color(0.42f, 0.72f, 1.00f, 1f),
            ItemRarity.Epic => new Color(0.86f, 0.52f, 0.96f, 1f),
            _ => ArenaUiStyle.TextLight
        };

        private static int CountCategory(ArenaEconomySession econ, ItemCategory cat)
        {
            int sum = 0;
            for (int i = 0; i < econ.Bag.Capacity; i++)
            {
                var it = econ.Bag.GetSlot(i);
                if (it == null) continue;
                var def = econ.Catalog.Get(it.templateId);
                if (def != null && def.category == cat) sum += it.quantity;
            }
            return sum;
        }

        private static ItemDefinition FindHighestInBag(ArenaEconomySession econ, ItemCategory cat)
        {
            ItemDefinition best = null;
            for (int i = 0; i < econ.Bag.Capacity; i++)
            {
                var it = econ.Bag.GetSlot(i);
                if (it == null) continue;
                var def = econ.Catalog.Get(it.templateId);
                if (def != null && def.category == cat && (best == null || def.tier > best.tier))
                    best = def;
            }
            return best;
        }
    }
}
