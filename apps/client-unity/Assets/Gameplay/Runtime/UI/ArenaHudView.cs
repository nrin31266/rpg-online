using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    public sealed class ArenaHudView : MonoBehaviour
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
        private bool lastUnlimitedMp;
        private long lastGold = -1;
        private int lastFoodSeconds = -1;
        private string lastFoodId;
        private int lastTargetIdx = -99, lastTargetHp = -1, lastTargetMaxHp = -1, lastTargetElem = -1;
        private int lastNpcIdx = -99;
        private bool lastNpcInRange;
        private bool lastNpcPinned;
        private long lastDropId = -1;
        private bool lastDropInRange;
        private bool lastDropPinned;
        private string lastInteractableId;
        private bool lastInteractableInRange;
        private bool lastInteractablePinned;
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
        private bool lastBossAlive;
        private bool mapInfoVisible;
        private bool trackerExpanded = true;

        public bool IsTrackerExpanded => trackerExpanded;
        public bool IsMapInfoVisible => mapInfoVisible;

        public void SetBottomHudVisible(bool visible)
        {
            if (executeButton != null) executeButton.transform.parent.gameObject.SetActive(visible);
            if (quickHp?.button != null) quickHp.button.transform.parent.gameObject.SetActive(visible);
            if (selectedSkillPillText != null) selectedSkillPillText.transform.parent.gameObject.SetActive(visible);
            if (feedbackText != null) feedbackText.gameObject.SetActive(visible);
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
                questTrackerTitleText.text = "Nhiệm vụ [Q]";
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

        private void Start()
        {
            if (router == null) router = GetComponentInParent<ArenaUiRouter>();
            CacheQuestTrackerTitle();
            SubscribeQuestSession();
            playerInput = FindAnyObjectByType<BambooProbeInput>();
            if (mapInfoRoot != null) mapInfoRoot.SetActive(mapInfoVisible);

            if (utilMenuBtn != null) utilMenuBtn.onClick.AddListener(() => router.OpenUtility(UtilityPopoverKind.Menu));
            if (utilBagBtn != null) utilBagBtn.onClick.AddListener(() => router.ToggleInventory(CharacterTab.Gear));
            if (utilChatBtn != null) utilChatBtn.onClick.AddListener(() => router.OpenUtility(UtilityPopoverKind.Chat));
            if (utilSettingsBtn != null) utilSettingsBtn.onClick.AddListener(() => router.OpenUtility(UtilityPopoverKind.Settings));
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
            lastGold = -1;
            lastTargetIdx = -99;
            lastNpcIdx = -99;
            lastDropId = -1;
            lastInteractableId = null;
            lastTargetElem = -1;
            lastPlayerClass = lastSelectedSkill = -1;
            lastHpCdTenths = lastMpCdTenths = lastFoodSecQuick = -1;
            lastOrdinaryCount = -1;
            trackerDirty = true;
            RefreshDynamic();
        }

        private void RefreshDynamic()
        {
            if (router == null || router.Combat == null) return;
            var combat = router.Combat;
            var econ = router.Economy;
            var theme = router.Theme;

            RefreshPlayerCluster(combat, econ);
            RefreshTargetFrame(combat, theme);
            RefreshQuestTrackerLive(combat);
            RefreshSkillBar(combat, theme);
            RefreshQuickBar(econ);
            if (mapInfoVisible) RefreshMapInfo(force: false);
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
            string body = qs.GetHudTrackerBody();
            if (lastTrackerBody != body)
            {
                lastTrackerBody = body;
                questTrackerBodyText.text = body;
            }
        }

        private void RefreshPlayerCluster(BambooProbeCombatSession combat, ArenaEconomySession econ)
        {
            if (lastLevel != combat.PlayerLevel)
            {
                lastLevel = combat.PlayerLevel;
                if (levelText != null) levelText.text = lastLevel.ToString();
                if (expFill != null) expFill.fillAmount = lastLevel >= 20 ? 1f : Mathf.Clamp01(lastLevel / 20f);
                if (expText != null) expText.text = "";
            }

            int maxHp = Mathf.Max(1, combat.MaxHP);
            if (lastHp != combat.PlayerHP || lastMaxHp != maxHp)
            {
                lastHp = combat.PlayerHP;
                lastMaxHp = maxHp;
                if (hpFill != null) hpFill.fillAmount = Mathf.Clamp01((float)lastHp / maxHp);
                if (hpText != null) hpText.text = $"{lastHp} / {maxHp}";
            }

            int maxMp = Mathf.Max(1, combat.MaxMP);
            if (lastMp != combat.PlayerMP || lastMaxMp != maxMp || lastUnlimitedMp != combat.UnlimitedMP)
            {
                lastMp = combat.PlayerMP;
                lastMaxMp = maxMp;
                lastUnlimitedMp = combat.UnlimitedMP;
                if (mpFill != null) mpFill.fillAmount = lastUnlimitedMp ? 1f : Mathf.Clamp01((float)lastMp / maxMp);
                if (mpText != null) mpText.text = lastUnlimitedMp ? "Linh lực ∞" : $"{lastMp} / {maxMp}";
            }

            if (econ != null && lastGold != econ.Gold)
            {
                lastGold = econ.Gold;
                if (goldText != null) goldText.text = lastGold.ToString("N0");
            }

            if (foodBuffRoot != null && econ != null)
            {
                int foodSec = !string.IsNullOrEmpty(econ.ActiveFoodTemplateId) ? Mathf.CeilToInt(econ.FoodRemainingSeconds) : 0;
                if (foodSec != lastFoodSeconds || lastFoodId != econ.ActiveFoodTemplateId)
                {
                    lastFoodSeconds = foodSec;
                    lastFoodId = econ.ActiveFoodTemplateId;
                    bool active = foodSec > 0;
                    foodBuffRoot.SetActive(active);
                    if (active)
                    {
                        var def = econ.Catalog?.Get(lastFoodId);
                        if (foodBuffIcon != null && def != null) foodBuffIcon.sprite = def.icon;
                        if (foodBuffText != null) foodBuffText.text = $"{foodSec / 60:00}:{foodSec % 60:00}";
                    }
                }
            }
        }

        private void RefreshTargetFrame(BambooProbeCombatSession combat, ArenaUiTheme theme)
        {
            if (targetRoot == null) return;
            var mobs = combat.Mobs;
            bool hasMob = combat.CombatEnabled && mobs != null && combat.Focus >= 0 && combat.Focus < mobs.Length && mobs[combat.Focus].hp > 0;
            int npcIdx = !hasMob && router != null ? router.FocusedNpcIndex : -1;
            bool hasNpc = npcIdx >= 0 && router.Arena != null && router.Arena.Npcs != null && npcIdx < router.Arena.Npcs.Length;

            long dropId = !hasMob && !hasNpc && router != null ? router.FocusedDropId : -1;
            GroundDropEntry drop = dropId >= 0 && router.LootSession != null ? router.LootSession.Container.GetByDropId(dropId) : null;
            bool hasDrop = drop != null;

            string interId = !hasMob && !hasNpc && !hasDrop && router != null ? router.FocusedInteractableId : null;
            WorldInteractableDef interDef = null;
            bool hasInteractable = !string.IsNullOrEmpty(interId) && router.InteractableSession != null && router.InteractableSession.TryGetDef(interId, out interDef);

            bool hasTarget = hasMob || hasNpc || hasDrop || hasInteractable;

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
                }
            }
            if (!hasTarget) return;

            if (hasNpc)
            {
                lastTargetIdx = -99;
                lastDropId = -1;
                lastInteractableId = null;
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
                }
                return;
            }

            if (hasDrop)
            {
                lastTargetIdx = -99;
                lastNpcIdx = -99;
                lastNpcPinned = false;
                lastInteractableId = null;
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
                }
                return;
            }

            if (hasInteractable)
            {
                lastTargetIdx = -99;
                lastNpcIdx = -99;
                lastNpcPinned = false;
                lastDropId = -1;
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
                }
                return;
            }

            lastNpcIdx = -99;
            lastNpcPinned = false;
            lastDropId = -1;
            lastInteractableId = null;
            if (targetHpBarRoot != null && !targetHpBarRoot.activeSelf) targetHpBarRoot.SetActive(true);

            var target = mobs[combat.Focus];
            int statusKind = combat.Clock < target.frozenUntil ? 1
                : combat.Clock < target.slowUntil ? 2
                : combat.Clock < target.burnUntil ? 3 : 0;
            bool explicitMode = combat.Selection == BambooProbeCombatSession.FocusMode.Explicit;
            int elem = (int)target.element;

            if (lastTargetIdx != combat.Focus || lastSelectionMode != combat.Selection || lastTargetElem != elem)
            {
                lastTargetIdx = combat.Focus;
                lastSelectionMode = combat.Selection;
                lastTargetElem = elem;
                string name = target.view != null && target.view.Definition != null ? target.view.Definition.displayName : "Mục tiêu";
                int separator = name.IndexOf(" / ", System.StringComparison.Ordinal);
                if (separator >= 0) name = name.Substring(0, separator);
                int dashSeparator = name.IndexOf(" — ", System.StringComparison.Ordinal);
                if (dashSeparator >= 0) name = name.Substring(0, dashSeparator);
                string elemTag = target.element == BambooProbeCombatSession.MobElement.Ice ? "Băng" : "Hỏa";
                if (targetNameText != null)
                {
                    targetNameText.text = $"{name} · Lv.{target.level} · {elemTag}";
                    targetNameText.color = ArenaUiStyle.TextLight;
                }
                if (targetFocusIcon != null && theme != null)
                    targetFocusIcon.sprite = explicitMode && theme.focusPinned != null ? theme.focusPinned : theme.focusAuto;
                if (targetModeText != null) targetModeText.text = explicitMode ? "Khóa" : "Tự chọn";
                if (targetHpFill != null && theme != null)
                    targetHpFill.sprite = target.element == BambooProbeCombatSession.MobElement.Ice
                        ? (theme.meterMobIce != null ? theme.meterMobIce : theme.meterMp)
                        : (theme.meterMobFire != null ? theme.meterMobFire : theme.meterHp);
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
            }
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
            if (lastAutoMode != mode)
            {
                lastAutoMode = mode;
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
            int hpTenths = econ.HpPotionCooldownRemaining > 0.01f ? Mathf.CeilToInt(econ.HpPotionCooldownRemaining) : 0;
            if (hpTenths != lastHpCdTenths)
            {
                lastHpCdTenths = hpTenths;
                UpdateQuickVisual(quickHp, cachedHpCount, cachedHpIcon, econ.HpPotionCooldownRemaining, ArenaEconomySession.PotionCooldownSeconds);
            }

            int mpTenths = econ.MpPotionCooldownRemaining > 0.01f ? Mathf.CeilToInt(econ.MpPotionCooldownRemaining) : 0;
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
                quickFood.countOrTimerText.text = activeSec > 0 ? $"{activeSec / 60}m" : cachedFoodCount.ToString();
        }

        private void RefreshMapInfo(bool force)
        {
            if (mapInfoBodyText == null || router.Combat == null) return;
            var mobs = router.Combat.Mobs;
            int ordinary = 0, linh = 0;
            bool bossAlive = false;
            if (mobs != null)
            {
                for (int i = 0; i < mobs.Length; i++)
                {
                    if (mobs[i].hp <= 0 || mobs[i].view == null || mobs[i].view.Definition == null) continue;
                    if (mobs[i].view.Definition.boss) bossAlive = true;
                    else
                    {
                        ordinary++;
                        if (mobs[i].IsLinhBien) linh++;
                    }
                }
            }
            if (!force && ordinary == lastOrdinaryCount && linh == lastLinhCount && bossAlive == lastBossAlive)
                return;
            lastOrdinaryCount = ordinary;
            lastLinhCount = linh;
            lastBossAlive = bossAlive;
            int npcCount = router.Arena != null && router.Arena.Npcs != null ? router.Arena.Npcs.Length : 7;
            mapInfoBodyText.text =
                $"Quái thường: {ordinary} (Linh: {linh})\n" +
                $"Boss: {(bossAlive ? "Đang xuất hiện" : "Đã hạ")} · NPC: {npcCount}";
        }

        private void RefreshTrackerVisual()
        {
            if (questTrackerBodyText != null)
                questTrackerBodyText.gameObject.SetActive(trackerExpanded);
            if (questTrackerPinIcon != null && router?.Theme != null)
                questTrackerPinIcon.sprite = trackerExpanded ? router.Theme.trackerPinOn : router.Theme.trackerPinOff;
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
            if (router != null && router.Economy != null && router.FocusedNpcIndex >= 0 &&
                router.Economy.IsWithinNpcRange((NpcId)router.FocusedNpcIndex))
            {
                router.OpenNpcDialogue((NpcId)router.FocusedNpcIndex);
                return;
            }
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
