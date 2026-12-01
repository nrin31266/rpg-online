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
        private bool built;
        private CharacterTab activeTab = CharacterTab.Gear;
        private RectTransform frameRect;

        // Left: 3 tabs (Gear / Attributes / Skills)
        private GameObject gearPane;
        private GameObject attrPane;
        private GameObject skillsPane;
        private Button tabGearBtn;
        private Button tabAttrBtn;
        private Button tabSkillsBtn;

        private readonly ItemSlotView[] equipSlots = new ItemSlotView[6];
        private Image previewBody;
        private Image previewHead;
        private Image previewWeapon;
        private Image previewFront;
        private TMP_Text summaryStatsText;

        private TMP_Text attrPointsHeader;
        private readonly TMP_Text[] attrRowTexts = new TMP_Text[4];
        private readonly Button[] attrAdd1Btns = new Button[4];
        private readonly Button[] attrAmountButtons = new Button[4];
        private float previewOpenedAt;
        private int lastPreviewPose = -1;
        private TMP_Text fullStatsText;

        private RectTransform skillsListContent;
        private readonly List<GameObject> skillEntryObjects = new List<GameObject>();
        private int selectedSkillEntry = -1;   // 0..6 active skill
        private int selectedPassiveEntry = -1; // 0..3 passive index

        // Center: 60-slot bag
        private TMP_Text bagHeaderText;
        private TMP_Text goldText;
        private readonly ItemSlotView[] bagSlots = new ItemSlotView[ArenaEconomySession.BagCapacity];

        // Right: Details + action buttons
        private ItemDetailsPanel detailsPanel;
        private Button primaryActionBtn;
        private TMP_Text primaryActionLabel;

        private long selectedInstanceId;
        private EquipmentSlot? selectedEquipSlot;

        public CharacterTab ActiveTab => activeTab;
        public bool ShowingAttributesTab => activeTab == CharacterTab.Attributes;

        public void Open(CharacterTab tab = CharacterTab.Gear)
        {
            EnsureBuilt();
            previewOpenedAt = Time.unscaledTime;
            activeTab = tab;
            Refresh();
        }

        public void Open(bool openAttributes) => Open(openAttributes ? CharacterTab.Attributes : CharacterTab.Gear);

        public void ShowTab(CharacterTab tab)
        {
            activeTab = tab;
            Refresh();
            var button = tab == CharacterTab.Attributes ? tabAttrBtn :
                tab == CharacterTab.Skills ? tabSkillsBtn : tabGearBtn;
            if (button != null && EventSystem.current != null) button.Select();
        }

        public void ShowAttributesTab(bool show) => ShowTab(show ? CharacterTab.Attributes : CharacterTab.Gear);

        private void Update()
        {
            if (!built || !gameObject.activeInHierarchy) return;
            FitFrame();
            if (activeTab == CharacterTab.Gear)
            {
                int pose = BambooProbeVisual.IdlePoseAt(Time.unscaledTime - previewOpenedAt);
                if (pose != lastPreviewPose) RefreshCharacterPreview(pose);
            }
            var kb = Keyboard.current;
            if (kb != null && kb.tabKey.wasPressedThisFrame && (router == null || !router.IsTextInputFocused))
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
            if (router == null) router = GetComponentInParent<ArenaUiRouter>();
            var theme = router.Theme;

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
            ArenaUiStyle.Stretch(body, 20, 54, 20, 44);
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
            primaryActionBtn = ArenaUiStyle.CreateWindowCommand("PrimaryAction", commands, theme, "Mặc [E]", 160f, false, OnPrimaryAction);
            primaryActionLabel = primaryActionBtn.GetComponentInChildren<TMP_Text>();
            ArenaUiStyle.CreateWindowCommand("CloseInventory", commands, theme, "Đóng [Esc]", 122f, true, router.Back);

            var shortcuts = ArenaUiStyle.CreateRect("InventorySections", bg.transform);
            shortcuts.anchorMin = shortcuts.anchorMax = new Vector2(0.5f, 0f);
            shortcuts.pivot = new Vector2(0.5f, 0f);
            shortcuts.anchoredPosition = new Vector2(0f, 14f);
            shortcuts.sizeDelta = new Vector2(420f, 30f);
            var navigation = shortcuts.gameObject.AddComponent<HorizontalLayoutGroup>();
            navigation.spacing = 8f;
            navigation.childControlWidth = false;
            navigation.childControlHeight = false;
            navigation.childForceExpandWidth = false;
            navigation.childForceExpandHeight = false;
            ArenaUiStyle.CreateButton("InventoryQuest", shortcuts, theme, "Nhiệm vụ [Q]", 132, 30, 13f,
                () => router.OpenUtility(UtilityPopoverKind.Quest, returnToInventory: true));
            ArenaUiStyle.CreateButton("InventoryJourney", shortcuts, theme, "Hành trình [J]", 132, 30, 13f,
                () => router.OpenUtility(UtilityPopoverKind.Journey, returnToInventory: true));
            ArenaUiStyle.CreateButton("InventoryMap", shortcuts, theme, "Khu vực [M]", 132, 30, 13f,
                () => router.HudView?.ToggleMapInfoVisible());
        }

        private void BuildLeftCharacterColumn(Transform parent, ArenaUiTheme theme)
        {
            var col = ArenaUiStyle.CreateRect("LeftCharacter", parent);
            col.sizeDelta = new Vector2(280, 0);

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

            tabGearBtn = ArenaUiStyle.CreateTabButton("TabGear", tabBar, theme, "Trang bị", 92, 30, 13f, () => ShowTab(CharacterTab.Gear));
            tabAttrBtn = ArenaUiStyle.CreateTabButton("TabAttr", tabBar, theme, "Thuộc tính", 92, 30, 13f, () => ShowTab(CharacterTab.Attributes));
            tabSkillsBtn = ArenaUiStyle.CreateTabButton("TabSkills", tabBar, theme, "Kỹ năng", 92, 30, 13f, () => ShowTab(CharacterTab.Skills));

            // 1. Gear Pane (3/3 around character preview)
            gearPane = ArenaUiStyle.CreateRect("GearPane", col).gameObject;
            ArenaUiStyle.Stretch((RectTransform)gearPane.transform, 0, 0, 0, 36);

            var equipRow = ArenaUiStyle.CreateRect("Equip33", gearPane.transform);
            equipRow.anchorMin = new Vector2(0, 1); equipRow.anchorMax = new Vector2(1, 1);
            equipRow.pivot = new Vector2(0.5f, 1);
            equipRow.anchoredPosition = Vector2.zero;
            equipRow.sizeDelta = new Vector2(0, 206);

            var leftCol = ArenaUiStyle.CreateRect("Left3", equipRow);
            leftCol.anchorMin = new Vector2(0, 0); leftCol.anchorMax = new Vector2(0, 1);
            leftCol.pivot = new Vector2(0, 0.5f);
            leftCol.anchoredPosition = new Vector2(0, 0);
            leftCol.sizeDelta = new Vector2(66, 0);
            var lVlg = leftCol.gameObject.AddComponent<VerticalLayoutGroup>();
            lVlg.spacing = 2; lVlg.childAlignment = TextAnchor.MiddleCenter;
            lVlg.childControlWidth = false; lVlg.childControlHeight = false;
            lVlg.childForceExpandWidth = false; lVlg.childForceExpandHeight = false;

            var rightCol = ArenaUiStyle.CreateRect("Right3", equipRow);
            rightCol.anchorMin = new Vector2(1, 0); rightCol.anchorMax = new Vector2(1, 1);
            rightCol.pivot = new Vector2(1, 0.5f);
            rightCol.anchoredPosition = new Vector2(0, 0);
            rightCol.sizeDelta = new Vector2(66, 0);
            var rVlg = rightCol.gameObject.AddComponent<VerticalLayoutGroup>();
            rVlg.spacing = 2; rVlg.childAlignment = TextAnchor.MiddleCenter;
            rVlg.childControlWidth = false; rVlg.childControlHeight = false;
            rVlg.childForceExpandWidth = false; rVlg.childForceExpandHeight = false;

            Sprite[] glyphs =
            {
                theme.equipWeapon, theme.equipArmor, theme.equipRing,
                theme.equipNecklace, theme.equipJadeCharm, theme.equipSpiritSeal
            };
            for (int i = 0; i < 6; i++)
            {
                int slotIdx = i;
                var slotParent = i < 3 ? leftCol : rightCol;
                var slot = ItemSlotView.Create($"EquipSlot_{i}", slotParent, theme, 66f, 54f);
                slot.Setup(theme, glyphs[i], i);
                slot.button.onClick.AddListener(() => OnSelectEquipmentSlot((EquipmentSlot)slotIdx));
                equipSlots[i] = slot;
            }

            // Center Character Preview Box (aligned 1:1 with BambooProbeVisual world coordinates)
            var previewBox = ArenaUiStyle.CreateSlicedImage("PreviewBox", equipRow, theme.hudSubpanel, 1.0f);
            previewBox.rectTransform.anchorMin = previewBox.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            previewBox.rectTransform.sizeDelta = new Vector2(140, 198);
            previewBox.raycastTarget = false;
            previewBox.gameObject.AddComponent<RectMask2D>();

            Image MakePreviewLayer(string layerName)
            {
                var im = ArenaUiStyle.CreateRect(layerName, previewBox.transform).gameObject.AddComponent<Image>();
                im.preserveAspect = false;
                im.raycastTarget = false;
                return im;
            }
            previewWeapon = MakePreviewLayer("Weapon");
            previewBody = MakePreviewLayer("Body");
            previewHead = MakePreviewLayer("Head");
            previewFront = MakePreviewLayer("Front");

            // Summary Stats under preview
            var sumBox = ArenaUiStyle.CreateSlicedImage("SummaryBox", gearPane.transform, theme.hudSubpanel, 1.0f);
            ArenaUiStyle.Stretch(sumBox.rectTransform, 0, 0, 0, 212);
            summaryStatsText = ArenaUiStyle.CreateText("Stats", sumBox.transform, theme, "", 13f, ArenaUiStyle.TextLight, TextAlignmentOptions.TopLeft);
            summaryStatsText.enableAutoSizing = true;
            summaryStatsText.fontSizeMin = 10.5f;
            summaryStatsText.fontSizeMax = 13.5f;
            ArenaUiStyle.Stretch(summaryStatsText.rectTransform, 12, 10, 12, 10);

            // 2. Attributes Pane
            attrPane = ArenaUiStyle.CreateRect("AttrPane", col).gameObject;
            ArenaUiStyle.Stretch((RectTransform)attrPane.transform, 0, 0, 0, 36);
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
                rHlg.spacing = 4;
                rHlg.childControlWidth = true;
                rHlg.childControlHeight = false;
                rHlg.childForceExpandHeight = false;
                rHlg.childForceExpandWidth = false;
                rHlg.childAlignment = TextAnchor.MiddleLeft;

                attrRowTexts[i] = ArenaUiStyle.CreateText("Label", row, theme, attrLabels[i], 13f, ArenaUiStyle.TextLight, TextAlignmentOptions.MidlineLeft);
                attrRowTexts[i].rectTransform.sizeDelta = new Vector2(0f, 28f);
                attrRowTexts[i].gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                attrAdd1Btns[i] = ArenaUiStyle.CreateButton("Add1", row, theme, "+1", 44, 30, 12.5f, () =>
                {
                    var res = router.Economy.TryAllocateAttribute((AttributeType)idx, 1);
                    if (!res.ok) router.ShowToast(res);
                });
                attrAdd1Btns[i].gameObject.AddComponent<LayoutElement>().minWidth = 44;
                var amount = ArenaUiStyle.CreateButton("AddAmount", row, theme, "Cộng nhiều", 86, 30, 11.5f, () =>
                {
                    router.OpenEntryPrompt($"Cộng {attrLabels[idx]} · Còn {router.Economy.UnspentAttributePoints} điểm", "", true, "Đồng ý [Enter]", value =>
                    {
                        int points = int.TryParse(value, out int parsed) ? parsed : 0;
                        var result = router.Economy.TryAllocateAttribute((AttributeType)idx, points);
                        if (!result.ok) router.ShowToast(result);
                        return result.ok;
                    });
                });
                amount.gameObject.AddComponent<LayoutElement>().minWidth = 86;
                attrAmountButtons[i] = amount;
            }

            fullStatsText = ArenaUiStyle.CreateTextScroller("FullStats", attrPane.transform, theme, ArenaUiStyle.TextMuted, out var statsScroll);
            var fsLe = statsScroll.gameObject.AddComponent<LayoutElement>();
            fsLe.flexibleHeight = 1f;
            fsLe.minHeight = 56f;

            // 3. Skills & Passives Pane ([K])
            skillsPane = ArenaUiStyle.CreateRect("SkillsPane", col).gameObject;
            ArenaUiStyle.Stretch((RectTransform)skillsPane.transform, 0, 0, 0, 36);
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
        }

        private void BuildCenterBagColumn(Transform parent, ArenaUiTheme theme)
        {
            var col = ArenaUiStyle.CreateRect("CenterBag", parent);
            col.sizeDelta = new Vector2(344, 0);

            var topBar = ArenaUiStyle.CreateRect("TopBar", col);
            topBar.anchorMin = new Vector2(0, 1); topBar.anchorMax = new Vector2(1, 1);
            topBar.pivot = new Vector2(0.5f, 1);
            topBar.anchoredPosition = Vector2.zero;
            topBar.sizeDelta = new Vector2(0, 30);

            bagHeaderText = ArenaUiStyle.CreateText("BagHeader", topBar, theme, "Hành trang (0/60)", 14f, ArenaUiStyle.TextLight, bold: true);
            bagHeaderText.rectTransform.anchorMin = new Vector2(0, 0); bagHeaderText.rectTransform.anchorMax = new Vector2(0.58f, 1);
            ArenaUiStyle.Stretch(bagHeaderText.rectTransform, 4, 0, 0, 0);

            var goldPill = ArenaUiStyle.CreateRect("GoldPill", topBar);
            goldPill.anchorMin = goldPill.anchorMax = new Vector2(1f, 0.5f);
            goldPill.pivot = new Vector2(1f, 0.5f);
            goldPill.anchoredPosition = new Vector2(-4f, 0f);
            goldPill.sizeDelta = new Vector2(140f, 28f);
            var gHlg = goldPill.gameObject.AddComponent<HorizontalLayoutGroup>();
            gHlg.spacing = 4f; gHlg.childAlignment = TextAnchor.MiddleRight;
            gHlg.childControlWidth = true; gHlg.childControlHeight = false;
            gHlg.childForceExpandWidth = false; gHlg.childForceExpandHeight = false;
            var goldIcon = ArenaUiStyle.CreateRect("GoldIcon", goldPill).gameObject.AddComponent<Image>();
            goldIcon.sprite = theme.goldIcon;
            goldIcon.preserveAspect = true;
            goldIcon.raycastTarget = false;
            var gIconLe = goldIcon.gameObject.AddComponent<LayoutElement>(); gIconLe.minWidth = gIconLe.preferredWidth = 18f; gIconLe.minHeight = gIconLe.preferredHeight = 18f;
            goldText = ArenaUiStyle.CreateText("GoldValue", goldPill, theme, "0", 14f, ArenaUiStyle.TextGold, TextAlignmentOptions.MidlineRight, bold: true);
            goldText.gameObject.AddComponent<LayoutElement>().minHeight = 24f;

            var scrollBg = ArenaUiStyle.CreateSlicedImage("BagScrollBg", col, theme.hudSubpanel, 1.0f);
            ArenaUiStyle.Stretch(scrollBg.rectTransform, 0, 0, 0, 36);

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
            var inst = router.Economy?.Bag.GetSlot(slotIdx);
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

            ActionResult actionRes = def.IsEquipment ? econ.TryEquip(selectedInstanceId) : econ.TryUseItem(selectedInstanceId);
            router.ShowToast(actionRes);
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

            var econ = router.Economy;
            var combat = router.Combat;
            if (econ == null || combat == null) return;

            gearPane.SetActive(activeTab == CharacterTab.Gear);
            attrPane.SetActive(activeTab == CharacterTab.Attributes);
            skillsPane.SetActive(activeTab == CharacterTab.Skills);
            ArenaUiStyle.SetTabActive(tabGearBtn, router.Theme, activeTab == CharacterTab.Gear);
            ArenaUiStyle.SetTabActive(tabAttrBtn, router.Theme, activeTab == CharacterTab.Attributes);
            ArenaUiStyle.SetTabActive(tabSkillsBtn, router.Theme, activeTab == CharacterTab.Skills);

            // 6 Equipment Slots + Preview
            for (int i = 0; i < 6; i++)
            {
                var eqSlot = (EquipmentSlot)i;
                var inst = econ.GetEquipped(eqSlot);
                var def = inst != null ? econ.Catalog.Get(inst.templateId) : null;
                bool selected = selectedEquipSlot == eqSlot;
                equipSlots[i].BindInstance(router.Theme, inst, def, selected);
            }

            if (activeTab == CharacterTab.Gear)
                RefreshCharacterPreview(BambooProbeVisual.IdlePoseAt(Time.unscaledTime - previewOpenedAt));

            var s = econ.CurrentStats;
            string clsName = combat.PlayerClass == 0 ? "Tân Lữ" : combat.PlayerClass == 1 ? "Kiếm" : "Cung";
            string passiveLv13 = combat.PlayerLevel >= 13 && combat.PlayerClass is 1 or 2
                ? (combat.PlayerClass == 1 ? ", Kiếm Ý" : ", Xuyên Dương") : "";
            string passiveLine = s.hasPassiveLv5 ? $"\n<color=#ffe3a2>Nội tại:</color> {s.passiveName}{passiveLv13}" : "";
            if (summaryStatsText != null)
            {
                summaryStatsText.text =
                    $"<b>Cấp {combat.PlayerLevel} · Phái {clsName}</b>\n" +
                    $"<color=#ff8580>Máu:</color> {combat.PlayerHP}/{s.MaxHp} · <color=#70b8ff>Linh lực:</color> {combat.PlayerMP}/{s.MaxMp}\n" +
                    $"<color=#ffb36b>Tấn công:</color> {s.Attack} · <color=#7ee39b>Phòng thủ:</color> {s.Defense}\n" +
                    $"<color=#7de2e2>Chính xác:</color> {s.Accuracy} · <color=#7de2e2>Né tránh:</color> {s.Evasion}\n" +
                    $"<color=#ffe07a>Chí mạng:</color> {s.critPct:0.#}% · <color=#ffb36b>ST kỹ năng:</color> {(s.skillDamageBonus - 1f) * 100f:+0.#;0}%\n" +
                    $"Tốc chạy: {s.moveSpeedMultiplier * 100f:0.#}%{passiveLine}";
            }

            if (activeTab == CharacterTab.Attributes)
            {
                attrPointsHeader.text = $"Điểm chưa phân bổ: {econ.UnspentAttributePoints} / {econ.TotalAttributePoints}";
                int[] vals = { econ.Attributes.str, econ.Attributes.vit, econ.Attributes.intel, econ.Attributes.agi };
                string[] names = { "Công Lực", "Sinh Lực", "Linh Lực", "Thân Pháp" };
                for (int i = 0; i < 4; i++)
                {
                    attrRowTexts[i].text = $"{names[i]}: {vals[i]}";
                    attrAdd1Btns[i].interactable = econ.UnspentAttributePoints >= 1;
                    attrAmountButtons[i].interactable = econ.UnspentAttributePoints >= 1;
                }
                fullStatsText.text =
                    $"<b>Chỉ số nhân vật</b>\n" +
                    $"<color=#ff8580>Máu:</color> {s.MaxHp} · <color=#70b8ff>Linh lực:</color> {s.MaxMp}\n" +
                    $"<color=#ffb36b>Tấn công:</color> {s.Attack} · <color=#7ee39b>Phòng thủ:</color> {s.Defense}\n" +
                    $"<color=#7de2e2>Chính xác:</color> {s.Accuracy} · <color=#7de2e2>Né tránh:</color> {s.Evasion}\n" +
                    $"<color=#ffe07a>Chí mạng:</color> {s.critPct:0.#}% · <color=#ffb36b>ST kỹ năng:</color> {(s.skillDamageBonus - 1f) * 100f:+0.#;0}%\n" +
                    $"Tốc chạy: {s.moveSpeedMultiplier * 100f:0.#}%";
            }
            else if (activeTab == CharacterTab.Skills)
            {
                RebuildSkillsPane(combat);
            }

            // 60 Bag Slots
            bagHeaderText.text = $"Hành trang ({econ.Bag.UsedSlots}/{econ.Bag.Capacity})";
            goldText.text = $"{econ.Gold:N0}";
            for (int i = 0; i < ArenaEconomySession.BagCapacity; i++)
            {
                var inst = econ.Bag.GetSlot(i);
                var def = inst != null ? econ.Catalog.Get(inst.templateId) : null;
                bool selected = !selectedEquipSlot.HasValue && selectedSkillEntry < 0 && selectedPassiveEntry < 0 && inst != null && inst.instanceId == selectedInstanceId;
                bool unavail = false;
                if (inst != null && def != null && def.IsEquipment)
                    unavail = !econ.CanEquip(inst, def, out _);
                bagSlots[i].BindInstance(router.Theme, inst, def, selected, unavail);
            }

            RefreshRightDetailsPanel(econ, combat);
        }

        private void RefreshCharacterPreview(int idlePose)
        {
            var econ = router.Economy;
            var visual = router.Combat != null ? router.Combat.GetComponent<BambooProbeVisual>() : null;
            if (econ == null || visual == null) return;
            lastPreviewPose = idlePose;
            var wpnInst = econ.GetEquipped(EquipmentSlot.Weapon);
            var wpnDef = wpnInst != null ? econ.Catalog.Get(wpnInst.templateId) : null;
            bool bowWeapon = wpnDef != null && wpnDef.classGate == WeaponClassGate.Bow;
            visual.GetIdlePreviewLayout(bowWeapon, out var bodyL, out var headL, out var weaponL, out var frontL, idlePose);
            const float pxScale = 1.12f;
            Vector2 feetAnchor = new Vector2(0f, -72f);

            void ApplyLayer(Image img, BambooProbeVisual.PreviewLayer layer, bool visible = true)
            {
                if (img == null) return;
                img.sprite = visible ? layer.sprite : null;
                img.enabled = visible && layer.sprite != null;
                if (!img.enabled) return;
                var sp = layer.sprite;
                var rt = img.rectTransform;
                rt.pivot = new Vector2(sp.pivot.x / sp.rect.width, sp.pivot.y / sp.rect.height);
                rt.sizeDelta = sp.rect.size * pxScale;
                rt.anchoredPosition = feetAnchor + layer.localUnits * (96f * pxScale);
                rt.localScale = layer.localScale;
                rt.localRotation = Quaternion.Euler(0f, 0f, layer.rotationZ);
            }

            ApplyLayer(previewWeapon, weaponL, wpnDef != null);
            ApplyLayer(previewBody, bodyL);
            ApplyLayer(previewHead, headL);
            ApplyLayer(previewFront, frontL);
        }

        private void FitFrame()
        {
            var viewport = (RectTransform)router.transform;
            float reservedWidth = router.IsDevOpen ? 284f : 0f;
            float availableWidth = viewport.rect.width - reservedWidth - 24f;
            float scale = Mathf.Clamp(availableWidth / frameRect.rect.width, 0.5f, 1f);
            frameRect.localScale = Vector3.one * scale;
            frameRect.anchoredPosition = new Vector2(reservedWidth * 0.5f, -10f);
        }

        private void RebuildSkillsPane(BambooProbeCombatSession combat)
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

            var theme = router.Theme;
            string clsLabel = combat.PlayerClass == 0 ? "Tân Lữ" : combat.PlayerClass == 1 ? "Phái Kiếm" : "Phái Cung";
            var header = ArenaUiStyle.CreateText("Hdr", skillsListContent, theme, $"{clsLabel} · Cấp {combat.PlayerLevel}", 13.5f, ArenaUiStyle.TextGold, bold: true);
            header.rectTransform.sizeDelta = new Vector2(0, 22);
            var hLe = header.gameObject.AddComponent<LayoutElement>(); hLe.minHeight = 22; hLe.preferredHeight = 22;
            skillEntryObjects.Add(header.gameObject);

            int[] activeSkills = combat.PlayerClass == 0 ? new[] { 0 }
                : combat.PlayerClass == 1 ? new[] { 1, 2, 3 }
                : new[] { 4, 5, 6 };

            for (int s = 0; s < activeSkills.Length; s++)
            {
                int idx = activeSkills[s];
                var sk = BambooProbeCombatSession.Skills[idx];
                bool unlocked = combat.SkillUnlocked(idx);
                bool activeNow = combat.SelectedSkill == idx;
                Sprite icon = theme.skillIcons != null && idx < theme.skillIcons.Length ? theme.skillIcons[idx] : null;
                string tag = activeNow ? " [Đang dùng]" : unlocked ? "" : $" [Lv.{sk.level}]";
                string sub = $"Linh lực {sk.mp} · Hồi {sk.cooldown:0.#}s · Tầm {sk.range:0.#}u";

                var row = BuildSkillCardRow(theme, icon, $"{SkillDisplayName(idx)}{tag}", sub, unlocked, idx == selectedSkillEntry, () => OnSelectSkill(idx));
                row.name = $"ActiveSkill_{idx}";
                skillEntryObjects.Add(row);
            }

            if (combat.PlayerClass != 0)
            {
                var pHdr = ArenaUiStyle.CreateText("PassHdr", skillsListContent, theme, "Nội tại môn phái (theo cấp)", 12.5f, ArenaUiStyle.TextGold, bold: true);
                pHdr.rectTransform.sizeDelta = new Vector2(0, 22);
                var phLe = pHdr.gameObject.AddComponent<LayoutElement>(); phLe.minHeight = 22; phLe.preferredHeight = 22;
                skillEntryObjects.Add(pHdr.gameObject);

                int p1 = combat.PlayerClass == 1 ? 0 : 2;
                int p2 = combat.PlayerClass == 1 ? 1 : 3;
                foreach (int pi in new[] { p1, p2 })
                {
                    int reqLv = (pi == 0 || pi == 2) ? 5 : 13;
                    bool unlocked = combat.PlayerLevel >= reqLv;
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
            var btn = ArenaUiStyle.CreateButton("SkillCard", skillsListContent, theme, "", 240, 52, 12f, onClick);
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

        private void RefreshRightDetailsPanel(ArenaEconomySession econ, BambooProbeCombatSession combat)
        {
            if (selectedSkillEntry >= 0 && selectedSkillEntry < BambooProbeCombatSession.Skills.Length)
            {
                var sk = BambooProbeCombatSession.Skills[selectedSkillEntry];
                bool unlocked = combat.SkillUnlocked(selectedSkillEntry);
                Sprite icon = router.Theme.skillIcons != null && selectedSkillEntry < router.Theme.skillIcons.Length
                    ? router.Theme.skillIcons[selectedSkillEntry] : null;
                string body =
                    $"Mở khóa: Cấp {sk.level}\n" +
                    $"Tiêu hao: {sk.mp} Linh lực\n" +
                    $"Hồi chiêu: {sk.cooldown:0.#}s\n" +
                    $"Tầm đánh: {sk.range:0.#}u · Tối đa: {sk.cap} mục tiêu\n" +
                    $"Hệ số sát thương: {sk.power:0.##}×\n\n" +
                    $"{SkillFullDescription(selectedSkillEntry)}";
                detailsPanel.ShowCustomDetails(icon, SkillDisplayName(selectedSkillEntry), "Kỹ năng chủ động", body,
                    unlocked ? "" : $"Chưa mở (cần cấp {sk.level} & đúng phái)");
                primaryActionBtn.gameObject.SetActive(true);
                primaryActionLabel.text = "Chọn dùng [E]";
                primaryActionBtn.interactable = unlocked;
                return;
            }

            if (selectedPassiveEntry >= 0 && selectedPassiveEntry < 4)
            {
                int reqLv = (selectedPassiveEntry == 0 || selectedPassiveEntry == 2) ? 5 : 13;
                bool unlocked = combat.PlayerLevel >= reqLv;
                Sprite icon = router.Theme.passiveIcons != null && selectedPassiveEntry < router.Theme.passiveIcons.Length
                    ? router.Theme.passiveIcons[selectedPassiveEntry] : null;
                detailsPanel.ShowCustomDetails(icon, PassiveDisplayName(selectedPassiveEntry), $"Nội tại tự mở · Cấp {reqLv}",
                    PassiveFullDescription(selectedPassiveEntry),
                    unlocked ? "" : $"Tự kích hoạt khi đạt Cấp {reqLv}");
                primaryActionBtn.gameObject.SetActive(false);
                return;
            }

            if (selectedEquipSlot is EquipmentSlot selEq)
            {
                var inst = econ.GetEquipped(selEq);
                var def = inst != null ? econ.Catalog.Get(inst.templateId) : null;
                if (inst == null || def == null)
                {
                    detailsPanel.Clear($"Ô {EquipmentStatEvaluator.SlotDisplayName(selEq)} đang trống.");
                    primaryActionBtn.gameObject.SetActive(false);
                }
                else
                {
                    bool canUnequip = econ.Bag.EmptySlots >= 1;
                    detailsPanel.ShowInstance(inst, def, combat.PlayerLevel, combat.PlayerClass, true, canUnequip ? "" : "Hành trang đầy (60/60)");
                    primaryActionBtn.gameObject.SetActive(true);
                    primaryActionLabel.text = "Tháo [E]";
                    primaryActionBtn.interactable = canUnequip;
                }
                return;
            }

            var bagInst = selectedInstanceId > 0 ? econ.Bag.FindByInstanceId(selectedInstanceId) : null;
            if (bagInst == null)
            {
                selectedInstanceId = 0;
                detailsPanel.Clear();
                primaryActionBtn.gameObject.SetActive(false);
                return;
            }

            var bagDef = econ.Catalog.Get(bagInst.templateId);
            if (bagDef.IsEquipment)
            {
                bool canEq = econ.CanEquip(bagInst, bagDef, out string eqReason);
                detailsPanel.ShowInstance(bagInst, bagDef, combat.PlayerLevel, combat.PlayerClass, false, eqReason);
                primaryActionBtn.gameObject.SetActive(true);
                primaryActionLabel.text = "Mặc [E]";
                primaryActionBtn.interactable = canEq;
            }
            else if (bagDef.category is ItemCategory.Food or ItemCategory.HpPotion or ItemCategory.MpPotion or ItemCategory.Utility or ItemCategory.SkillManual)
            {
                detailsPanel.ShowInstance(bagInst, bagDef, combat.PlayerLevel, combat.PlayerClass, false);
                primaryActionBtn.gameObject.SetActive(true);
                primaryActionLabel.text = "Dùng [E]";
                primaryActionBtn.interactable = true;
            }
            else
            {
                detailsPanel.ShowInstance(bagInst, bagDef, combat.PlayerLevel, combat.PlayerClass, false);
                primaryActionBtn.gameObject.SetActive(false);
            }
        }

        private static string SkillDisplayName(int idx) => idx switch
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

        private static string SkillFullDescription(int idx) => idx switch
        {
            0 => "Đòn chém cơ bản của Tân Lữ. Không tốn Linh lực.",
            1 => "Kiếm S1 — Thanh Phong Kiếm Phổ: Chém lướt đơn mục tiêu tầm trung, chi phí MP thấp.",
            2 => "Kiếm S2 — Phần Viêm Kiếm Phổ: Quét hỏa kiếm 3 mục tiêu, kèm hiệu ứng Bỏng.",
            3 => "Kiếm S3 — Thiên Cương Kiếm Quyết: Kiếm khí diện rộng tối đa 5 mục tiêu, bùng nổ sát thương cận chiến.",
            4 => "Cung S1 — Linh Vũ Cung Phổ: Bắn tên đơn tầm xa 5,7u, tiêu hao MP thấp.",
            5 => "Cung S2 — Tam Tinh Cung Phổ: Bắn chùm 3 mục tiêu, gây Làm Chậm.",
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
