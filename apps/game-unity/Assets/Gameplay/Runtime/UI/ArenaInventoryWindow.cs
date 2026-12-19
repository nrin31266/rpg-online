using System.Collections.Generic;
using HuyenLo.Probes.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    public sealed class ArenaInventoryWindow : MonoBehaviour
    {
        [SerializeField] private ArenaUiRouter router;
        // Online supplies a read-only projection. Buttons send intents and wait for the next snapshot.
        public sealed class OnlineInventory
        {
            public ArenaUiTheme theme;
            public ArenaItemCatalog catalog;
            public BambooProbeVisual visual;
            public PlayerProfileSnapshot profile;
            public InventoryContainer bag;
            public CharacterAttributes attributes;
            public int points, skill, learned;
            public long gold;
            public System.Action back, sort;
            public System.Action<int> allocate, allocateMany, choose;
            public System.Action<long> use, split, discard;
        }

        private OnlineInventory online;
        public void BindOnline(OnlineInventory snapshot) => online = snapshot;
        private ArenaUiTheme Theme => online?.theme ?? router.Theme;
        private InventoryContainer Bag => online?.bag ?? router.Economy.Bag;
        private int SelectedSkill => online?.skill ?? router.Combat.SelectedSkill;
        private bool Unlocked(int index) => online != null ? index >= 0 && (online.learned & (1 << index)) != 0 :
            router.Combat.SkillUnlocked(index);
        private bool built;
        private CharacterTab activeTab = CharacterTab.Gear;
        private RectTransform frameRect;

        // Left: always-visible 6-slot equipment + character preview + summary
        // Center: 3 tabs (Hành trang / Thuộc tính / Kỹ năng) + BagFooter
        private GameObject gearPane;
        private GameObject bagPane;
        private GameObject attrPane;
        private GameObject skillsPane;
        private Button tabGearBtn;
        private Button tabAttrBtn;
        private Button tabSkillsBtn;

        private PlayerProfileCardView profileCard;
        private TMP_Text attrPointsHeader;
        private readonly TMP_Text[] attrRowTexts = new TMP_Text[4];
        private readonly Button[] attrAdd1Btns = new Button[4];
        private readonly Button[] attrAmountButtons = new Button[4];
        private float previewOpenedAt;
        private TMP_Text fullStatsText;

        private RectTransform skillsListContent;
        private readonly List<GameObject> skillEntryObjects = new List<GameObject>();
        private int selectedSkillEntry = -1;   // 0..6 active skill
        private int selectedPassiveEntry = -1; // 0..3 passive index

        // Center: 60-slot bag
        private TMP_Text bagHeaderText;
        private Button sortBagBtn;
        private TMP_Text goldText;
        private readonly ItemSlotView[] bagSlots = new ItemSlotView[ArenaEconomySession.BagCapacity];

        // Right: Details + action buttons
        private ItemDetailsPanel detailsPanel;
        private Button primaryActionBtn;
        private TMP_Text primaryActionLabel;
        private Button splitBtn;
        private Button discardBtn;

        private long selectedInstanceId;
        private EquipmentSlot? selectedEquipSlot;

        public CharacterTab ActiveTab => activeTab;
        public bool ShowingAttributesTab => activeTab == CharacterTab.Attributes;

        public void Open(CharacterTab tab = CharacterTab.Gear)
        {
            EnsureBuilt();
            previewOpenedAt = Time.unscaledTime;
            activeTab = tab;
            SelectDefaultEntryForTab(tab);
            Refresh();
        }

        public void Open(bool openAttributes) => Open(openAttributes ? CharacterTab.Attributes : CharacterTab.Gear);

        public void ShowTab(CharacterTab tab)
        {
            activeTab = tab;
            SelectDefaultEntryForTab(tab);
            Refresh();
            var button = tab == CharacterTab.Attributes ? tabAttrBtn :
                tab == CharacterTab.Skills ? tabSkillsBtn : tabGearBtn;
            if (button != null && EventSystem.current != null) button.Select();
        }

        private void SelectDefaultEntryForTab(CharacterTab tab)
        {
            if (tab == CharacterTab.Gear && !selectedEquipSlot.HasValue && selectedInstanceId == 0)
            {
                ItemInstance first = null;
                for (int i = 0; i < bagSlots.Length && first == null; i++) first = Bag.GetSlot(i);
                if (first != null)
                {
                    selectedInstanceId = first.instanceId;
                    selectedSkillEntry = -1;
                    selectedPassiveEntry = -1;
                }
            }
            else if (tab == CharacterTab.Skills && selectedSkillEntry < 0 && selectedPassiveEntry < 0 && (online != null || router?.Combat != null))
            {
                selectedEquipSlot = null;
                selectedInstanceId = 0;
                selectedSkillEntry = SelectedSkill;
            }
        }

        public void ShowAttributesTab(bool show) => ShowTab(show ? CharacterTab.Attributes : CharacterTab.Gear);

        private void Update()
        {
            if (!built || !gameObject.activeInHierarchy) return;
            FitFrame();
            profileCard?.TickPreview(Time.unscaledTime - previewOpenedAt);
            var kb = Keyboard.current;
            if (online == null && kb != null && kb.tabKey.wasPressedThisFrame && (router == null || !router.IsTextInputFocused))
            {
                bool reverse = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                int next = ((int)activeTab + (reverse ? 2 : 1)) % 3;
                ShowTab((CharacterTab)next);
            }
        }

        private void EnsureBuilt()
        {
            if (built) return;
            built = true;
            if (online == null && router == null) router = GetComponentInParent<ArenaUiRouter>();
            var subCanvas = GetComponent<Canvas>();
            if (subCanvas == null)
            {
                subCanvas = gameObject.AddComponent<Canvas>();
                subCanvas.overrideSorting = false;
                subCanvas.pixelPerfect = false;
            }
            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();
            var theme = Theme;

            var bg = ArenaUiStyle.CreateSlicedImage("WindowFrame", transform, theme.panel, 1.0f);
            frameRect = bg.rectTransform;
            frameRect.sizeDelta = new Vector2(948f, 520f);

            // Title banner
            var banner = ArenaUiStyle.CreateSlicedImage("Banner", bg.transform, theme.banner, 1.0f);
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            banner.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            banner.rectTransform.anchoredPosition = new Vector2(0, -4);
            banner.rectTransform.sizeDelta = new Vector2(310, 36);
            var title = ArenaUiStyle.CreateText("Title", banner.transform, theme, "Nhân Vật & Hành Trang", 18f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, title: true, outlined: true);
            ArenaUiStyle.Stretch(title.rectTransform, 18, 4, 18, 4);

            var body = ArenaUiStyle.CreateRect("Columns", bg.transform);
            ArenaUiStyle.Stretch(body, 20, 20, 20, 44);
            var hlg = body.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            BuildLeftCharacterColumn(body, theme);
            BuildCenterBagColumn(body, theme);
            BuildRightDetailsColumn(body, theme);
            var commands = ArenaUiStyle.CreateWindowCommands(frameRect);
            var leftCommands = ArenaUiStyle.CreateRect("LeftCommands", commands);
            leftCommands.sizeDelta = new Vector2(316f, 34f);
            ArenaUiStyle.PlaceWindowCommand(leftCommands, right: false);
            var lcHlg = leftCommands.gameObject.AddComponent<HorizontalLayoutGroup>();
            lcHlg.spacing = 6f;
            lcHlg.childAlignment = TextAnchor.MiddleLeft;
            lcHlg.childControlWidth = false;
            lcHlg.childControlHeight = false;
            lcHlg.childForceExpandWidth = false;
            lcHlg.childForceExpandHeight = false;

            primaryActionBtn = ArenaUiStyle.CreateButton("PrimaryAction", leftCommands, theme, "Mặc [1]", 148f, 34f, 13.5f, OnPrimaryAction);
            primaryActionLabel = primaryActionBtn.GetComponentInChildren<TMP_Text>();
            splitBtn = ArenaUiStyle.CreateButton("SplitBtn", leftCommands, theme, "Tách", 74f, 34f, 13f, OnSplitClicked);
            discardBtn = ArenaUiStyle.CreateButton("DiscardBtn", leftCommands, theme, "Hủy", 70f, 34f, 13f, OnDiscardClicked);
            splitBtn.gameObject.SetActive(false);
            discardBtn.gameObject.SetActive(false);

            ArenaUiStyle.CreateWindowCommand("CloseInventory", commands, theme, "Đóng [2]", 122f, true, () => { if (online != null) online.back(); else router.Back(); });
        }

        private void BuildLeftCharacterColumn(Transform parent, ArenaUiTheme theme)
        {
            var col = ArenaUiStyle.CreateRect("LeftCharacter", parent);
            col.sizeDelta = new Vector2(PlayerProfileCardView.DefaultColumnWidth, 0);
            gearPane = col.gameObject;
            profileCard = PlayerProfileCardView.Build(col, theme, OnSelectEquipmentSlot);
        }

        private void BuildCenterBagColumn(Transform parent, ArenaUiTheme theme)
        {
            var col = ArenaUiStyle.CreateRect("CenterBag", parent);
            col.sizeDelta = new Vector2(344, 0);

            var tabBar = ArenaUiStyle.CreateRect("Tabs", col);
            tabBar.anchorMin = new Vector2(0, 1); tabBar.anchorMax = new Vector2(1, 1);
            tabBar.pivot = new Vector2(0.5f, 1);
            tabBar.anchoredPosition = Vector2.zero;
            tabBar.sizeDelta = new Vector2(0, 30);
            var tHlg = tabBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            tHlg.spacing = 4;
            tHlg.childControlWidth = true;
            tHlg.childControlHeight = true;
            tHlg.childForceExpandWidth = true;

            tabGearBtn = ArenaUiStyle.CreateTabButton("TabGear", tabBar, theme, "Hành trang", 110, 30, 13f, () => ShowTab(CharacterTab.Gear));
            tabAttrBtn = ArenaUiStyle.CreateTabButton("TabAttr", tabBar, theme, "Thuộc tính", 110, 30, 13f, () => ShowTab(CharacterTab.Attributes));
            tabSkillsBtn = ArenaUiStyle.CreateTabButton("TabSkills", tabBar, theme, "Kỹ năng", 110, 30, 13f, () => ShowTab(CharacterTab.Skills));

            // 1. Bag Pane (60 slots)
            var scrollBg = ArenaUiStyle.CreateSlicedImage("BagScrollBg", col, theme.hudSubpanel, 1.0f);
            ArenaUiStyle.Stretch(scrollBg.rectTransform, 0, 32, 0, 36);
            bagPane = scrollBg.gameObject;

            var scrollRect = scrollBg.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.scrollSensitivity = 20f;

            var viewport = ArenaUiStyle.CreateRect("Viewport", scrollBg.transform);
            ArenaUiStyle.Stretch(viewport, 3, 3, 16, 3);
            viewport.gameObject.AddComponent<RectMask2D>();
            scrollRect.viewport = viewport;

            var content = ArenaUiStyle.CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(53, 53);
            grid.spacing = new Vector2(1, 1);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 6;
            grid.padding = new RectOffset(1, 1, 1, 1);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.content = content;

            var sbTrack = ArenaUiStyle.CreateSlicedImage("Scrollbar", scrollBg.transform, theme.scrollTrack, 1.0f);
            sbTrack.rectTransform.anchorMin = new Vector2(1, 0); sbTrack.rectTransform.anchorMax = new Vector2(1, 1);
            sbTrack.rectTransform.pivot = new Vector2(1, 0.5f);
            sbTrack.rectTransform.anchoredPosition = new Vector2(-4, 0);
            sbTrack.rectTransform.sizeDelta = new Vector2(10, -14);
            var sb = sbTrack.gameObject.AddComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;
            var sbThumb = ArenaUiStyle.CreateSlicedImage("Handle", sbTrack.transform, theme.scrollThumb, 1.0f);
            ArenaUiStyle.Stretch(sbThumb.rectTransform);
            sb.handleRect = sbThumb.rectTransform;
            sb.targetGraphic = sbThumb;
            scrollRect.verticalScrollbar = sb;

            for (int i = 0; i < ArenaEconomySession.BagCapacity; i++)
            {
                var slot = ItemSlotView.Create($"BagSlot_{i}", content, theme, 53f, 44f);
                int slotIdx = i;
                slot.Setup(theme, null, slotIdx);
                slot.button.onClick.AddListener(() => OnSelectBagSlot(slotIdx));
                bagSlots[i] = slot;
            }

            // 2. Attributes Pane
            attrPane = ArenaUiStyle.CreateRect("AttrPane", col).gameObject;
            ArenaUiStyle.Stretch((RectTransform)attrPane.transform, 0, 32, 0, 36);
            var attrBg = attrPane.AddComponent<Image>();
            attrBg.sprite = theme.hudSubpanel;
            attrBg.type = Image.Type.Sliced;
            attrBg.pixelsPerUnitMultiplier = 1.0f;

            var aVlg = attrPane.AddComponent<VerticalLayoutGroup>();
            aVlg.padding = new RectOffset(12, 12, 10, 10);
            aVlg.spacing = 6;
            aVlg.childControlWidth = true;
            aVlg.childControlHeight = true;
            aVlg.childForceExpandHeight = false;

            attrPointsHeader = ArenaUiStyle.CreateText("PointsHeader", attrPane.transform, theme, "Điểm chưa phân bổ: 0", 14f, ArenaUiStyle.TextGold, bold: true);
            attrPointsHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;

            string[] attrLabels = { "Công Lực", "Sinh Lực", "Linh Lực", "Thân Pháp" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var row = ArenaUiStyle.CreateRect($"AttrRow_{i}", attrPane.transform);
                var rowHeight = row.gameObject.AddComponent<LayoutElement>();
                rowHeight.minHeight = rowHeight.preferredHeight = 34f;
                var rHlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                rHlg.spacing = 6;
                rHlg.childControlWidth = true;
                rHlg.childControlHeight = false;
                rHlg.childForceExpandHeight = false;
                rHlg.childForceExpandWidth = false;
                rHlg.childAlignment = TextAnchor.MiddleLeft;

                attrRowTexts[i] = ArenaUiStyle.CreateText("Label", row, theme, attrLabels[i], 13f, ArenaUiStyle.TextLight, TextAlignmentOptions.MidlineLeft);
                attrRowTexts[i].rectTransform.sizeDelta = new Vector2(0f, 28f);
                var lblLe = attrRowTexts[i].gameObject.AddComponent<LayoutElement>();
                lblLe.minWidth = 100f;
                lblLe.flexibleWidth = 1f;
                attrAdd1Btns[i] = ArenaUiStyle.CreateButton("Add1", row, theme, "+1", 44, 30, 12.5f, () =>
                {
                    if (online != null) { online.allocate(idx); return; }
                    var res = router.Economy.TryAllocateAttribute((AttributeType)idx, 1);
                    if (!res.ok) router.ShowToast(res);
                });
                var add1Le = attrAdd1Btns[i].gameObject.AddComponent<LayoutElement>();
                add1Le.minWidth = 44f;
                add1Le.preferredWidth = 44f;
                add1Le.flexibleWidth = 0f;
                var amount = ArenaUiStyle.CreateButton("AddAmount", row, theme, "Cộng nhiều", 84, 30, 11.5f, () =>
                {
                    if (online != null) { online.allocateMany?.Invoke(idx); return; }
                    router.OpenEntryPrompt($"Cộng {attrLabels[idx]} · Còn {router.Economy.UnspentAttributePoints} điểm", "", true, "Đồng ý [Enter]", value =>
                    {
                        int points = int.TryParse(value, out int parsed) ? parsed : 0;
                        var result = router.Economy.TryAllocateAttribute((AttributeType)idx, points);
                        if (!result.ok) router.ShowToast(result);
                        return result.ok;
                    });
                });
                var amtLe = amount.gameObject.AddComponent<LayoutElement>();
                amtLe.minWidth = 84f;
                amtLe.preferredWidth = 84f;
                amtLe.flexibleWidth = 0f;
                attrAmountButtons[i] = amount;
            }

            fullStatsText = ArenaUiStyle.CreateTextScroller("FullStats", attrPane.transform, theme, ArenaUiStyle.TextMuted, out var statsScroll);
            var fsLe = statsScroll.gameObject.AddComponent<LayoutElement>();
            fsLe.flexibleHeight = 1f;
            fsLe.minHeight = 56f;

            // 3. Skills & Passives Pane ([K])
            skillsPane = ArenaUiStyle.CreateRect("SkillsPane", col).gameObject;
            ArenaUiStyle.Stretch((RectTransform)skillsPane.transform, 0, 32, 0, 36);
            var skBg = skillsPane.AddComponent<Image>();
            skBg.sprite = theme.hudSubpanel;
            skBg.type = Image.Type.Sliced;
            skBg.pixelsPerUnitMultiplier = 1.0f;

            var skSr = skillsPane.AddComponent<ScrollRect>();
            skSr.horizontal = false; skSr.scrollSensitivity = 20f;
            var skVp = ArenaUiStyle.CreateRect("Viewport", skillsPane.transform);
            ArenaUiStyle.Stretch(skVp, 8, 8, 12, 8);
            skVp.gameObject.AddComponent<RectMask2D>();
            skSr.viewport = skVp;

            skillsListContent = ArenaUiStyle.CreateRect("Content", skVp);
            skillsListContent.anchorMin = new Vector2(0, 1); skillsListContent.anchorMax = new Vector2(1, 1);
            skillsListContent.pivot = new Vector2(0.5f, 1);
            skillsListContent.offsetMin = Vector2.zero; skillsListContent.offsetMax = Vector2.zero;
            var skVlg = skillsListContent.gameObject.AddComponent<VerticalLayoutGroup>();
            skVlg.spacing = 6; skVlg.childControlWidth = true; skVlg.childControlHeight = true;
            skVlg.childForceExpandWidth = true; skVlg.childForceExpandHeight = false;
            skillsListContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            skSr.content = skillsListContent;

            // Bottom Footer: Bag count + Sort + Gold cleanly packed in HorizontalLayoutGroup (zero overlap)
            var footer = ArenaUiStyle.CreateRect("BagFooter", col);
            footer.anchorMin = new Vector2(0f, 0f); footer.anchorMax = new Vector2(1f, 0f);
            footer.pivot = new Vector2(0.5f, 0f);
            footer.anchoredPosition = Vector2.zero;
            footer.sizeDelta = new Vector2(0f, 28f);
            var fHlg = footer.gameObject.AddComponent<HorizontalLayoutGroup>();
            fHlg.padding = new RectOffset(4, 4, 1, 1);
            fHlg.spacing = 6f;
            fHlg.childAlignment = TextAnchor.MiddleLeft;
            fHlg.childControlWidth = true;
            fHlg.childControlHeight = false;
            fHlg.childForceExpandWidth = false;
            fHlg.childForceExpandHeight = false;

            bagHeaderText = ArenaUiStyle.CreateText("BagHeader", footer, theme, "Hành trang (0/60)", 12.5f, ArenaUiStyle.TextLight, TextAlignmentOptions.MidlineLeft, bold: true);
            bagHeaderText.enableAutoSizing = true;
            bagHeaderText.fontSizeMin = 10f;
            bagHeaderText.fontSizeMax = 12.5f;
            bagHeaderText.rectTransform.sizeDelta = new Vector2(0f, 24f);
            bagHeaderText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            sortBagBtn = ArenaUiStyle.CreateButton("SortBagBtn", footer, theme, "Sắp xếp", 68, 24, 11f, OnSortBagClicked);
            var sortLe = sortBagBtn.gameObject.AddComponent<LayoutElement>();
            sortLe.minWidth = sortLe.preferredWidth = 68f;
            sortLe.minHeight = sortLe.preferredHeight = 24f;

            var goldPill = ArenaUiStyle.CreateRect("GoldPill", footer);
            goldPill.sizeDelta = new Vector2(106f, 24f);
            var goldLe = goldPill.gameObject.AddComponent<LayoutElement>();
            goldLe.minWidth = 82f;
            goldLe.preferredWidth = 106f;
            goldLe.minHeight = goldLe.preferredHeight = 24f;
            var gHlg = goldPill.gameObject.AddComponent<HorizontalLayoutGroup>();
            gHlg.spacing = 4f; gHlg.childAlignment = TextAnchor.MiddleRight;
            gHlg.childControlWidth = true; gHlg.childControlHeight = false;
            gHlg.childForceExpandWidth = false; gHlg.childForceExpandHeight = false;
            var goldIcon = ArenaUiStyle.CreateRect("GoldIcon", goldPill).gameObject.AddComponent<Image>();
            goldIcon.sprite = theme.goldIcon;
            goldIcon.preserveAspect = true;
            goldIcon.raycastTarget = false;
            var gIconLe = goldIcon.gameObject.AddComponent<LayoutElement>(); gIconLe.minWidth = gIconLe.preferredWidth = 17f; gIconLe.minHeight = gIconLe.preferredHeight = 17f;
            goldText = ArenaUiStyle.CreateText("GoldValue", goldPill, theme, "0", 13.5f, ArenaUiStyle.TextGold, TextAlignmentOptions.MidlineRight, bold: true);
            goldText.enableAutoSizing = true; goldText.fontSizeMin = 10f; goldText.fontSizeMax = 13.5f;
            goldText.gameObject.AddComponent<LayoutElement>().minHeight = 22f;
        }

        private void BuildRightDetailsColumn(Transform parent, ArenaUiTheme theme)
        {
            detailsPanel = ItemDetailsPanel.Create("DetailsPanel", parent, theme);
            detailsPanel.GetComponent<RectTransform>().sizeDelta = new Vector2(254, 0);
            detailsPanel.actionsContainer.gameObject.SetActive(false);
        }

        private void OnSelectEquipmentSlot(EquipmentSlot slot)
        {
            selectedEquipSlot = slot;
            selectedInstanceId = 0;
            selectedSkillEntry = -1;
            selectedPassiveEntry = -1;
            Refresh();
        }

        private void OnSelectBagSlot(int slotIdx)
        {
            var inst = Bag.GetSlot(slotIdx);
            selectedEquipSlot = null;
            selectedInstanceId = inst != null ? inst.instanceId : 0;
            selectedSkillEntry = -1;
            selectedPassiveEntry = -1;
            Refresh();
        }

        private void OnSelectSkill(int skillIdx)
        {
            selectedEquipSlot = null;
            selectedInstanceId = 0;
            selectedSkillEntry = skillIdx;
            selectedPassiveEntry = -1;
            Refresh();
        }

        private void OnSelectPassive(int passiveIdx)
        {
            selectedEquipSlot = null;
            selectedInstanceId = 0;
            selectedSkillEntry = -1;
            selectedPassiveEntry = passiveIdx;
            Refresh();
        }

        private void OnPrimaryAction()
        {
            if (online != null)
            {
                if (selectedSkillEntry >= 0) online.choose(selectedSkillEntry);
                else if (selectedEquipSlot is EquipmentSlot slot)
                {
                    var piece = online.profile.getEquipped(slot);
                    if (piece != null) online.use(piece.instanceId);
                }
                else if (selectedInstanceId > 0) online.use(selectedInstanceId);
                return;
            }
            var econ = router.Economy;
            var combat = router.Combat;
            if (selectedSkillEntry >= 0 && combat != null)
            {
                combat.SelectSkill(selectedSkillEntry);
                router.ShowToast(true, $"Đã chọn kỹ năng [{SkillDisplayName(selectedSkillEntry)}]");
                Refresh();
                return;
            }
            if (econ == null) return;
            if (selectedEquipSlot is EquipmentSlot eqSlot)
            {
                var res = econ.TryUnequip(eqSlot);
                router.ShowToast(res);
                if (res.ok) selectedEquipSlot = null;
                Refresh();
                return;
            }
            if (selectedInstanceId == 0) return;
            var inst = econ.Bag.FindByInstanceId(selectedInstanceId);
            var def = inst != null ? econ.Catalog.Get(inst.templateId) : null;
            if (def == null) return;

            ActionResult actionRes;
            if (def.IsEquipment)
            {
                actionRes = econ.TryEquip(selectedInstanceId);
            }
            else if (def.category == ItemCategory.SkillManual)
            {
                int slotIdx = FindSelectedBagSlotIndex(econ);
                actionRes = slotIdx >= 0 ? econ.TryUseSkillManual(slotIdx) : econ.TryUseItem(selectedInstanceId);
            }
            else
            {
                actionRes = econ.TryUseItem(selectedInstanceId);
            }
            router.ShowToast(actionRes);
            Refresh();
        }

        private int FindSelectedBagSlotIndex(ArenaEconomySession econ)
        {
            if (econ == null || econ.Bag == null || selectedInstanceId == 0) return -1;
            for (int i = 0; i < econ.Bag.Capacity; i++)
            {
                var inst = econ.Bag.GetSlot(i);
                if (inst != null && inst.instanceId == selectedInstanceId)
                    return i;
            }
            return -1;
        }

        private void OnSortBagClicked()
        {
            if (online != null) { online.sort(); return; }
            var econ = router != null ? router.Economy : null;
            if (econ == null) return;
            var res = econ.TrySortAndMergeBag();
            router.ShowToast(res);
            Refresh();
        }

        private void OnSplitClicked()
        {
            if (online != null) { online.split(selectedInstanceId); return; }
            var econ = router != null ? router.Economy : null;
            int slotIdx = FindSelectedBagSlotIndex(econ);
            if (econ == null || slotIdx < 0) return;
            var inst = econ.Bag.GetSlot(slotIdx);
            if (inst == null || inst.quantity <= 1) return;

            router.OpenEntryPrompt("Tách vật phẩm", "", true, "Tách [Enter]", qtyText =>
            {
                int qty = int.TryParse(qtyText, out int parsed) ? parsed : 0;
                var res = econ.TrySplitBagSlot(slotIdx, qty);
                router.ShowToast(res);
                if (res.ok) Refresh();
                return res.ok;
            });
        }

        private void OnDiscardClicked()
        {
            if (online != null) { online.discard(selectedInstanceId); return; }
            var econ = router != null ? router.Economy : null;
            int slotIdx = FindSelectedBagSlotIndex(econ);
            if (econ == null || slotIdx < 0) return;
            var inst = econ.Bag.GetSlot(slotIdx);
            var def = inst != null ? econ.Catalog.Get(inst.templateId) : null;
            var res = econ.TryDiscardBagSlot(slotIdx, false, out bool needsConfirm);
            if (needsConfirm)
            {
                string itemName = def != null ? def.displayName : "vật phẩm";
                router.OpenEntryPrompt($"Xác nhận hủy {itemName}?", "", false, "Xác nhận [Enter]", confirmInput =>
                {
                    var confirmedRes = econ.TryDiscardBagSlot(slotIdx, true, out bool _);
                    router.ShowToast(confirmedRes);
                    if (confirmedRes.ok) selectedInstanceId = 0;
                    Refresh();
                    return confirmedRes.ok;
                });
                return;
            }
            router.ShowToast(res);
            if (res.ok) selectedInstanceId = 0;
            Refresh();
        }

        public void ConfirmFromSlot(ItemSlotView slot)
        {
            slot.button.onClick.Invoke();
            if (slot.BoundInstanceId != 0 && primaryActionBtn.gameObject.activeInHierarchy && primaryActionBtn.IsInteractable())
                OnPrimaryAction();
        }

        public void ConfirmActiveSkill()
        {
            if (selectedSkillEntry >= 0 && primaryActionBtn != null &&
                primaryActionBtn.gameObject.activeInHierarchy && primaryActionBtn.IsInteractable())
                OnPrimaryAction();
        }


        public void Refresh()
        {
            if (!built) return;
            FitFrame();

            if (online == null && (!router.Economy || !router.Combat)) return;
            var visual = online != null ? online.visual : router.Combat.GetComponent<BambooProbeVisual>();
            var snapshot = online?.profile ?? LocalProfile(visual);
            var catalog = online?.catalog ?? router.Economy.Catalog;
            var points = online?.points ?? router.Economy.UnspentAttributePoints;
            var attributes = online?.attributes ?? router.Economy.Attributes;

            gearPane.SetActive(true);
            bagPane.SetActive(activeTab == CharacterTab.Gear);
            attrPane.SetActive(activeTab == CharacterTab.Attributes);
            skillsPane.SetActive(activeTab == CharacterTab.Skills);
            ArenaUiStyle.SetTabActive(tabGearBtn, Theme, activeTab == CharacterTab.Gear);
            ArenaUiStyle.SetTabActive(tabAttrBtn, Theme, activeTab == CharacterTab.Attributes);
            ArenaUiStyle.SetTabActive(tabSkillsBtn, Theme, activeTab == CharacterTab.Skills);

            profileCard?.Bind(snapshot, Theme, catalog, visual, selectedEquipSlot, Time.unscaledTime - previewOpenedAt);

            if (activeTab == CharacterTab.Attributes)
            {
                attrPointsHeader.text = $"Điểm chưa phân bổ: {points} / {points + attributes.Spent}";
                int[] vals = { attributes.str, attributes.vit, attributes.intel, attributes.agi };
                string[] names = { "Công Lực", "Sinh Lực", "Linh Lực", "Thân Pháp" };
                for (int i = 0; i < 4; i++)
                {
                    attrRowTexts[i].text = $"{names[i]}: {vals[i]}";
                    attrAdd1Btns[i].interactable = points >= 1;
                    // Dedicated accepts exactly one point per request.
                    attrAmountButtons[i].gameObject.SetActive(online == null || online.allocateMany != null);
                    attrAmountButtons[i].interactable = points >= 1;
                }
                int strPts = attributes.str;
                int vitPts = attributes.vit;
                int intPts = attributes.intel;
                int agiPts = attributes.agi;
                fullStatsText.text =
                    $"<b><color=#ffe3a2>Hiệu quả từ điểm thuộc tính</color></b>\n" +
                    $"<color=#ffb36b>• Công Lực ({strPts}):</color> +{strPts * 0.70f:0.#} Tấn công\n" +
                    $"<color=#ff8580>• Sinh Lực ({vitPts}):</color> +{vitPts * 8} Máu · +{vitPts * 0.10f:0.#} Phòng thủ\n" +
                    $"<color=#70b8ff>• Linh Lực ({intPts}):</color> +{intPts * 5} Linh lực · +{intPts * 0.35f:0.##}% ST kỹ năng\n" +
                    $"<color=#7de2e2>• Thân Pháp ({agiPts}):</color> +{agiPts * 6} Chính xác · +{agiPts * 6} Né tránh\n\n" +
                    $"<size=11><color=#9e95a8>Mỗi điểm: +0.7 TC · +8 Máu/+0.1 Thủ · +5 LL/+0.35% ST · +6 CX/+6 Né</color></size>";
            }
            else if (activeTab == CharacterTab.Skills)
            {
                RebuildSkillsPane(snapshot);
            }

            // 60 Bag Slots
            bagHeaderText.text = $"Hành trang ({Bag.UsedSlots}/{Bag.Capacity})";
            goldText.text = $"{online?.gold ?? router.Economy.Gold:N0}";
            for (int i = 0; i < ArenaEconomySession.BagCapacity; i++)
            {
                var inst = Bag.GetSlot(i);
                var def = inst != null ? catalog.Get(inst.templateId) : null;
                bool selected = !selectedEquipSlot.HasValue && selectedSkillEntry < 0 && selectedPassiveEntry < 0 && inst != null && inst.instanceId == selectedInstanceId;
                bool unavail = false;
                if (inst != null && def != null && def.IsEquipment)
                    unavail = !CanEquip(inst, def, out _);
                bagSlots[i].BindInstance(Theme, inst, def, selected, unavail);
            }

            RefreshRightDetailsPanel(snapshot, catalog);
        }

        private bool CanEquip(ItemInstance item, ItemDefinition def, out string reason)
        {
            if (online == null) return router.Economy.CanEquip(item, def, out reason);
            // Preview the Dedicated equip gate. Only an inventory snapshot can change worn gear.
            bool available = online.profile.level >= def.requiredLevel &&
                EnhancementRules.MatchesClass(def.classGate, online.profile.playerClass);
            reason = available ? "" : "Chưa đủ cấp hoặc sai phái";
            return available;
        }

        private void FitFrame()
        {
            var viewport = (RectTransform)(router ? router.transform : transform);
            if (online != null)
            {
                ArenaUiStyle.FitOnlineWindow(frameRect, viewport.rect.size);
                return;
            }
            float reservedWidth = router && router.IsDevOpen ? 284f : 0f;
            float availableWidth = viewport.rect.width - reservedWidth - 24f;
            float scale = Mathf.Clamp(Mathf.Min(availableWidth / frameRect.rect.width, (viewport.rect.height - 24f) / frameRect.rect.height), 0.5f, 1f);
            frameRect.localScale = Vector3.one * scale;
            frameRect.anchoredPosition = new Vector2(reservedWidth * 0.5f, -10f);
        }

        private void RebuildSkillsPane(PlayerProfileSnapshot snapshot)
        {
            var eventSystem = EventSystem.current;
            var selected = eventSystem != null ? eventSystem.currentSelectedGameObject : null;
            string selectedRow = selected != null && selected.transform.IsChildOf(skillsListContent) ? selected.name : null;
            foreach (var obj in skillEntryObjects)
            {
                if (obj == null) continue;
                obj.SetActive(false);
                Destroy(obj);
            }
            skillEntryObjects.Clear();

            var theme = Theme;
            string clsLabel = snapshot.playerClass == 0 ? "Tân Lữ" : snapshot.playerClass == 1 ? "Phái Kiếm" : "Phái Cung";
            var header = ArenaUiStyle.CreateText("Hdr", skillsListContent, theme, $"{clsLabel} · Cấp {snapshot.level}", 13.5f, ArenaUiStyle.TextGold, bold: true);
            header.rectTransform.sizeDelta = new Vector2(0, 22);
            var hLe = header.gameObject.AddComponent<LayoutElement>(); hLe.minHeight = 22; hLe.preferredHeight = 22;
            skillEntryObjects.Add(header.gameObject);

            int[] activeSkills = snapshot.playerClass == 0 ? new[] { 0 }
                : snapshot.playerClass == 1 ? new[] { 1, 2, 3 }
                : new[] { 4, 5, 6 };

            for (int s = 0; s < activeSkills.Length; s++)
            {
                int idx = activeSkills[s];
                var sk = BambooProbeCombatSession.Skills[idx];
                bool unlocked = Unlocked(idx);
                bool activeNow = SelectedSkill == idx;
                Sprite icon = theme.skillIcons != null && idx < theme.skillIcons.Length ? theme.skillIcons[idx] : null;
                string tag = activeNow ? " [Đang dùng]" : unlocked ? "" : $" [Lv.{sk.level}]";
                string sub = $"Linh lực {sk.mp} · Hồi {sk.cooldown:0.#}s · Tầm {sk.range:0.#}u";

                var row = BuildSkillCardRow(theme, icon, $"{SkillDisplayName(idx)}{tag}", sub, unlocked, idx == selectedSkillEntry, () => OnSelectSkill(idx));
                row.name = $"ActiveSkill_{idx}";
                skillEntryObjects.Add(row);
            }

            if (snapshot.playerClass != 0)
            {
                var pHdr = ArenaUiStyle.CreateText("PassHdr", skillsListContent, theme, "Nội tại môn phái (theo cấp)", 12.5f, ArenaUiStyle.TextGold, bold: true);
                pHdr.rectTransform.sizeDelta = new Vector2(0, 22);
                var phLe = pHdr.gameObject.AddComponent<LayoutElement>(); phLe.minHeight = 22; phLe.preferredHeight = 22;
                skillEntryObjects.Add(pHdr.gameObject);

                int p1 = snapshot.playerClass == 1 ? 0 : 2;
                int p2 = snapshot.playerClass == 1 ? 1 : 3;
                foreach (int pi in new[] { p1, p2 })
                {
                    int reqLv = (pi == 0 || pi == 2) ? 5 : 13;
                    bool unlocked = snapshot.level >= reqLv;
                    Sprite icon = theme.passiveIcons != null && pi < theme.passiveIcons.Length ? theme.passiveIcons[pi] : null;
                    string tag = unlocked ? " [Đã mở]" : $" [Lv.{reqLv}]";
                    var row = BuildSkillCardRow(theme, icon, $"{PassiveDisplayName(pi)}{tag}", PassiveShortSummary(pi), unlocked, pi == selectedPassiveEntry, () => OnSelectPassive(pi));
                    row.name = $"PassiveSkill_{pi}";
                    skillEntryObjects.Add(row);
                }
            }

            if (selectedRow != null)
            {
                var replacement = skillEntryObjects.Find(row => row.name == selectedRow);
                if (replacement != null) eventSystem.SetSelectedGameObject(replacement);
            }
        }

        private GameObject BuildSkillCardRow(ArenaUiTheme theme, Sprite icon, string title, string sub, bool unlocked, bool selected, System.Action onClick)
        {
            var btn = ArenaUiStyle.CreateButton("SkillCard", skillsListContent, theme, "", 300, 52, 12f, onClick);
            var cardLe = btn.gameObject.AddComponent<LayoutElement>();
            cardLe.minHeight = 52; cardLe.preferredHeight = 52;
            if (btn.GetComponentInChildren<TMP_Text>() is TMP_Text unusedLbl) unusedLbl.text = "";
            if (selected) btn.image.color = new Color(1.1f, 1.05f, 0.85f, 1f);

            var hlg = btn.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 8, 6, 6);
            hlg.spacing = 8;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var iconFrame = ArenaUiStyle.CreateSlicedImage("IconBox", btn.transform, theme.slotSkill, 1.0f);
            iconFrame.rectTransform.sizeDelta = new Vector2(38, 38);
            var iLe = iconFrame.gameObject.AddComponent<LayoutElement>();
            iLe.minWidth = 38; iLe.preferredWidth = 38; iLe.minHeight = 38; iLe.preferredHeight = 38;
            var iconImg = ArenaUiStyle.CreateRect("Icon", iconFrame.transform).gameObject.AddComponent<Image>();
            iconImg.sprite = icon;
            iconImg.enabled = icon != null;
            iconImg.color = unlocked ? Color.white : new Color(0.55f, 0.55f, 0.55f, 0.85f);
            ArenaUiStyle.Stretch(iconImg.rectTransform, 3, 3, 3, 3);

            var col = ArenaUiStyle.CreateRect("Info", btn.transform);
            col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var vlg = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 1; vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandHeight = false;

            var t = ArenaUiStyle.CreateText("Title", col, theme, title, 12.5f, unlocked ? ArenaUiStyle.TextGold : ArenaUiStyle.TextMuted, bold: true, outlined: true);
            t.enableAutoSizing = true; t.fontSizeMin = 10f; t.fontSizeMax = 13f;
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = 20;
            var s = ArenaUiStyle.CreateText("Sub", col, theme, sub, 11f, ArenaUiStyle.TextLight);
            s.gameObject.AddComponent<LayoutElement>().preferredHeight = 18;

            return btn.gameObject;
        }

        private void SetDetailBagActions(bool showSplit, bool showDiscard)
        {
            if (splitBtn != null) splitBtn.gameObject.SetActive(showSplit);
            if (discardBtn != null) discardBtn.gameObject.SetActive(showDiscard);
            if (detailsPanel != null && detailsPanel.actionsContainer != null)
                detailsPanel.actionsContainer.gameObject.SetActive(false);
        }

        private void RefreshRightDetailsPanel(PlayerProfileSnapshot snapshot, ArenaItemCatalog catalog)
        {
            SetDetailBagActions(false, false);
            if (selectedSkillEntry >= 0 && selectedSkillEntry < BambooProbeCombatSession.Skills.Length)
            {
                var sk = BambooProbeCombatSession.Skills[selectedSkillEntry];
                bool unlocked = Unlocked(selectedSkillEntry);
                Sprite icon = Theme.skillIcons != null && selectedSkillEntry < Theme.skillIcons.Length
                    ? Theme.skillIcons[selectedSkillEntry] : null;
                string body =
                    $"Mở khóa: Cấp {sk.level}\n" +
                    $"Tiêu hao: {sk.mp} Linh lực\n" +
                    $"Hồi chiêu: {sk.cooldown:0.#}s\n" +
                    $"Tầm đánh: {sk.range:0.#}u · Tối đa: {sk.cap} mục tiêu\n" +
                    $"Hệ số sát thương: {sk.power:0.##}×\n\n" +
                    $"{SkillFullDescription(selectedSkillEntry)}";
                detailsPanel.ShowCustomDetails(icon, SkillDisplayName(selectedSkillEntry), "Kỹ năng chủ động", body,
                    unlocked ? "" : online != null ? "Cần đủ cấp và học bí kíp trong túi" : $"Chưa mở (cần cấp {sk.level} & đúng phái)");
                primaryActionBtn.gameObject.SetActive(true);
                primaryActionLabel.text = "Chọn dùng [1]";
                primaryActionBtn.interactable = unlocked;
                return;
            }

            if (selectedPassiveEntry >= 0 && selectedPassiveEntry < 4)
            {
                int reqLv = (selectedPassiveEntry == 0 || selectedPassiveEntry == 2) ? 5 : 13;
                bool unlocked = snapshot.level >= reqLv;
                Sprite icon = Theme.passiveIcons != null && selectedPassiveEntry < Theme.passiveIcons.Length
                    ? Theme.passiveIcons[selectedPassiveEntry] : null;
                detailsPanel.ShowCustomDetails(icon, PassiveDisplayName(selectedPassiveEntry), $"Nội tại tự mở · Cấp {reqLv}",
                    PassiveFullDescription(selectedPassiveEntry),
                    unlocked ? "" : $"Tự kích hoạt khi đạt Cấp {reqLv}");
                primaryActionBtn.gameObject.SetActive(false);
                return;
            }

            if (selectedEquipSlot is EquipmentSlot selEq)
            {
                var inst = snapshot.getEquipped(selEq);
                var def = inst != null ? catalog.Get(inst.templateId) : null;
                if (inst == null || def == null)
                {
                    detailsPanel.Clear($"Ô {EquipmentStatEvaluator.SlotDisplayName(selEq)} đang trống.");
                    primaryActionBtn.gameObject.SetActive(false);
                }
                else
                {
                    bool canUnequip = Bag.EmptySlots >= 1;
                    detailsPanel.ShowInstance(inst, def, snapshot.level, snapshot.playerClass, true, canUnequip ? "" : "Hành trang đầy (60/60)");
                    primaryActionBtn.gameObject.SetActive(true);
                    primaryActionLabel.text = "Tháo [1]";
                    primaryActionBtn.interactable = canUnequip;
                }
                return;
            }

            var bagInst = selectedInstanceId > 0 ? Bag.FindByInstanceId(selectedInstanceId) : null;
            if (bagInst == null)
            {
                selectedInstanceId = 0;
                detailsPanel.Clear();
                primaryActionBtn.gameObject.SetActive(false);
                return;
            }

            var bagDef = catalog.Get(bagInst.templateId);
            if (bagDef.IsEquipment)
            {
                bool canEq = CanEquip(bagInst, bagDef, out string eqReason);
                detailsPanel.ShowInstance(bagInst, bagDef, snapshot.level, snapshot.playerClass, false, eqReason);
                primaryActionBtn.gameObject.SetActive(true);
                primaryActionLabel.text = "Mặc [1]";
                primaryActionBtn.interactable = canEq;
            }
            else if (bagDef.category is ItemCategory.Food or ItemCategory.HpPotion or ItemCategory.MpPotion or ItemCategory.Utility or ItemCategory.SkillManual)
            {
                detailsPanel.ShowInstance(bagInst, bagDef, snapshot.level, snapshot.playerClass, false);
                primaryActionBtn.gameObject.SetActive(true);
                bool utility = online != null && bagDef.category == ItemCategory.Utility;
                primaryActionLabel.text = utility ? (bagDef.id == "util_hoi_sinh_phu" ? "Dùng khi gục" : "Chưa hỗ trợ") :
                    bagDef.category == ItemCategory.SkillManual ? "Học [1]" : "Dùng [1]";
                primaryActionBtn.interactable = !utility;
            }
            else
            {
                detailsPanel.ShowInstance(bagInst, bagDef, snapshot.level, snapshot.playerClass, false);
                primaryActionBtn.gameObject.SetActive(false);
            }

            bool showSplit = bagDef.stackable && bagInst.quantity > 1;
            bool showDiscard = (online == null || bagDef.category != ItemCategory.SkillManual) && bagDef.category != ItemCategory.QuestItem && bagInst.binding == ItemBinding.None;
            SetDetailBagActions(showSplit, showDiscard);
        }

        private PlayerProfileSnapshot LocalProfile(BambooProbeVisual visual)
        {
            // 6 Equipment Slots + Preview + Summary via shared PlayerProfileCardView
            var combat = router.Combat;
            var econ = router.Economy;
            var wpnInst = econ.GetEquipped(EquipmentSlot.Weapon);
            var wpnDef = wpnInst != null ? econ.Catalog.Get(wpnInst.templateId) : null;
            var s = econ.CurrentStats;
            return new PlayerProfileSnapshot
            {
                characterName = router != null ? router.ActiveCharacterName : "Huyền Khách",
                level = combat.PlayerLevel,
                playerClass = combat.PlayerClass,
                outfitIndex = visual != null ? visual.OutfitIndex : 0,
                headIndex = visual != null ? visual.HeadIndex : 0,
                useBow = wpnDef != null ? wpnDef.classGate == WeaponClassGate.Bow : combat.PlayerClass == 2,
                hasWeapon = wpnDef != null,
                hp = combat.PlayerHP,
                maxHp = s.MaxHp,
                mp = combat.PlayerMP,
                maxMp = s.MaxMp,
                stats = s,
                getEquipped = slot => econ.GetEquipped(slot)
            };
        }

        public static string SkillDisplayName(int idx) => idx switch
        {
            0 => "Kiếm Pháp Tân Lữ",
            1 => "Thanh Phong Trảm",
            2 => "Phần Viêm Trảm",
            3 => "Thiên Cương Kiếm Khí",
            4 => "Linh Vũ Tiễn",
            5 => "Tam Tinh Tiễn",
            6 => "Huyền Băng Tiễn",
            _ => "Kỹ năng"
        };

        public static string SkillFullDescription(int idx) => idx switch
        {
            0 => "Đòn chém cơ bản của Tân Lữ. Không tốn Linh lực.",
            1 => "Kiếm S1 — Thanh Phong Kiếm Phổ: Chém lướt đơn mục tiêu tầm trung, chi phí MP thấp.",
            2 => "Kiếm S2 — Phần Viêm Kiếm Phổ: Quét hỏa kiếm 3 mục tiêu, kèm hiệu ứng Bỏng.",
            3 => "Kiếm S3 — Thiên Cương Kiếm Quyết: Kiếm khí diện rộng tối đa 5 mục tiêu, bùng nổ sát thương cận chiến.",
            4 => "Cung S1 — Linh Vũ Cung Phổ: Bắn tên đơn tầm xa 5,7u, tiêu hao MP thấp.",
            5 => "Cung S2 — Tam Tinh Cung Phổ: Bắn chùm 3 mục tiêu, có tỉ lệ Đóng Băng (Boss nhận Làm Chậm).",
            6 => "Cung S3 — Huyền Băng Tiễn Quyết: Mưa tiễn băng tối đa 5 mục tiêu, gây Đóng Băng (Boss nhận Làm Chậm).",
            _ => ""
        };

        private static string PassiveDisplayName(int idx) => idx switch
        {
            0 => "Kiếm Cốt",
            1 => "Kiếm Ý",
            2 => "Linh Mục",
            3 => "Xuyên Dương",
            _ => "Nội tại"
        };

        private static string PassiveShortSummary(int idx) => idx switch
        {
            0 => "+10% Máu, +8% Thủ",
            1 => "+12% ST kỹ năng <= 1.2u",
            2 => "+10% Linh lực, +8% Chính xác",
            3 => "+12% ST kỹ năng >= 4.0u",
            _ => ""
        };

        private static string PassiveFullDescription(int idx) => idx switch
        {
            0 => "Nội tại nền tảng Phái Kiếm (Lv.5): Nhân +10% Máu tối đa và +8% Phòng thủ sau khi cộng nền, thuộc tính và 6 ô trang bị.",
            1 => "Nội tại cự ly Phái Kiếm (Lv.13): Tăng +12% sát thương trực tiếp của kỹ năng lên mục tiêu đứng cách ≤ 1,2u.",
            2 => "Nội tại nền tảng Phái Cung (Lv.5): Nhân +10% Linh lực tối đa và +8% Chính xác sau khi cộng nền, thuộc tính và 6 ô trang bị.",
            3 => "Nội tại cự ly Phái Cung (Lv.13): Tăng +12% sát thương trực tiếp của kỹ năng lên mục tiêu đứng cách ≥ 4,0u.",
            _ => ""
        };
    }
}
