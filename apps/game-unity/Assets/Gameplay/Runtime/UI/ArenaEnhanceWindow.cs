using System.Collections.Generic;
using HuyenLo.Probes.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    public sealed class ArenaEnhanceWindow : MonoBehaviour
    {
        [SerializeField] private ArenaUiRouter router;
        public OnlineServices Online { get; set; }
        private ArenaUiTheme Theme => Online?.theme ?? router.Theme;
        private string BackLabel => Online != null ? "Đóng [2]" : router.BackCommandLabel;
        private void Back() { if (Online != null) Online.back(); else router.Back(); }
        private bool built;
        private TMP_Text backLabel;

        private TMP_Text goldText;
        private Image topStoneIcon;
        private TMP_Text stoneCountText;
        private readonly List<ItemSlotView> gearSlots = new List<ItemSlotView>();
        private readonly List<ItemInstance> gearItems = new List<ItemInstance>();
        private ItemDetailsPanel detailsPanel;
        private TMP_Text stepInfoText;
        private Image costGoldIcon;
        private Image costStoneIcon;
        private TMP_Text costGoldText;
        private TMP_Text costStoneText;
        private Button enhanceBtn;
        private TMP_Text enhanceBtnLabel;

        private long selectedInstanceId;

        public void Open()
        {
            EnsureBuilt();
            backLabel.text = BackLabel;
            Refresh();
        }

        private void EnsureBuilt()
        {
            if (built) return;
            built = true;
            if (router == null) router = GetComponentInParent<ArenaUiRouter>();
            var theme = Theme;

            var bg = ArenaUiStyle.CreateSlicedImage("EnhanceFrame", transform, theme.panel, 1.0f);
            bg.rectTransform.sizeDelta = new Vector2(760, 500);

            var banner = ArenaUiStyle.CreateSlicedImage("Banner", bg.transform, theme.banner, 1.0f);
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            banner.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            banner.rectTransform.anchoredPosition = new Vector2(0, -4);
            banner.rectTransform.sizeDelta = new Vector2(280, 36);
            var title = ArenaUiStyle.CreateText("Title", banner.transform, theme, "Cường Hóa", 17f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, title: true, outlined: true);
            ArenaUiStyle.Stretch(title.rectTransform, 18, 4, 18, 4);

            var topBar = ArenaUiStyle.CreateRect("TopBar", bg.transform);
            topBar.anchorMin = new Vector2(0, 1); topBar.anchorMax = new Vector2(1, 1);
            topBar.pivot = new Vector2(0.5f, 1);
            topBar.anchoredPosition = new Vector2(0, -36);
            topBar.sizeDelta = new Vector2(-40, 32);

            var topHlg = topBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            topHlg.spacing = 18;
            topHlg.childAlignment = TextAnchor.MiddleLeft;
            topHlg.childControlWidth = true;
            topHlg.childControlHeight = true;
            topHlg.childForceExpandWidth = false;
            topHlg.childForceExpandHeight = false;

            var openTransferBtn = ArenaUiStyle.CreateButton("OpenTransfer", topBar, theme, "Chuyển giao", 124, 28, 13f, () => { if (Online != null) Online.openTransfer(); else router.OpenTransfer(); });
            var otLe = openTransferBtn.gameObject.AddComponent<LayoutElement>();
            otLe.minWidth = otLe.preferredWidth = 124f;
            otLe.minHeight = otLe.preferredHeight = 28f;

            var stonePill = ArenaUiStyle.CreateRect("StonePill", topBar);
            stonePill.sizeDelta = new Vector2(96, 28);
            var spHlg = stonePill.gameObject.AddComponent<HorizontalLayoutGroup>();
            spHlg.spacing = 4; spHlg.childAlignment = TextAnchor.MiddleLeft;
            spHlg.childControlWidth = true; spHlg.childControlHeight = true;
            spHlg.childForceExpandWidth = false; spHlg.childForceExpandHeight = false;
            topStoneIcon = ArenaUiStyle.CreateRect("StoneIcon", stonePill).gameObject.AddComponent<Image>();
            topStoneIcon.preserveAspect = true; topStoneIcon.raycastTarget = false;
            var tsLe = topStoneIcon.gameObject.AddComponent<LayoutElement>(); tsLe.minWidth = tsLe.preferredWidth = 20; tsLe.minHeight = tsLe.preferredHeight = 20;
            stoneCountText = ArenaUiStyle.CreateText("StoneCount", stonePill, theme, "0", 14f, ArenaUiStyle.TextLight, TextAlignmentOptions.MidlineLeft, bold: true);
            stoneCountText.gameObject.AddComponent<LayoutElement>().minHeight = 24;

            var goldPill = ArenaUiStyle.CreateRect("GoldPill", topBar);
            goldPill.sizeDelta = new Vector2(120, 28);
            var gpHlg = goldPill.gameObject.AddComponent<HorizontalLayoutGroup>();
            gpHlg.spacing = 4; gpHlg.childAlignment = TextAnchor.MiddleLeft;
            gpHlg.childControlWidth = true; gpHlg.childControlHeight = true;
            gpHlg.childForceExpandWidth = false; gpHlg.childForceExpandHeight = false;
            var goldIcon = ArenaUiStyle.CreateRect("GoldIcon", goldPill).gameObject.AddComponent<Image>();
            goldIcon.sprite = theme.goldIcon; goldIcon.preserveAspect = true; goldIcon.raycastTarget = false;
            var tgLe = goldIcon.gameObject.AddComponent<LayoutElement>(); tgLe.minWidth = tgLe.preferredWidth = 20; tgLe.minHeight = tgLe.preferredHeight = 20;
            goldText = ArenaUiStyle.CreateText("GoldText", goldPill, theme, "0", 14f, ArenaUiStyle.TextGold, TextAlignmentOptions.MidlineLeft, bold: true);
            goldText.gameObject.AddComponent<LayoutElement>().minHeight = 24;

            var body = ArenaUiStyle.CreateRect("Body", bg.transform);
            ArenaUiStyle.Stretch(body, 20, 18, 20, 74);
            var hlg = body.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var scrollBg = ArenaUiStyle.CreateSlicedImage("GridBg", body, theme.hudSubpanel, 1.0f);
            scrollBg.rectTransform.sizeDelta = new Vector2(396, 0);
            var sr = scrollBg.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.scrollSensitivity = 20f;

            var viewport = ArenaUiStyle.CreateRect("Viewport", scrollBg.transform);
            ArenaUiStyle.Stretch(viewport, 4, 4, 16, 4);
            viewport.gameObject.AddComponent<RectMask2D>();
            sr.viewport = viewport;

            var content = ArenaUiStyle.CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(61, 61);
            grid.spacing = new Vector2(1, 1);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 6;
            grid.padding = new RectOffset(1, 1, 1, 1);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = content;

            var sbTrack = ArenaUiStyle.CreateSlicedImage("Scrollbar", scrollBg.transform, theme.scrollTrack, 1.0f);
            sbTrack.rectTransform.anchorMin = new Vector2(1, 0); sbTrack.rectTransform.anchorMax = new Vector2(1, 1);
            sbTrack.rectTransform.pivot = new Vector2(1, 0.5f);
            sbTrack.rectTransform.anchoredPosition = new Vector2(-4, 0);
            sbTrack.rectTransform.sizeDelta = new Vector2(10, -14);
            var sb = sbTrack.gameObject.AddComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;
            var sbThumb = ArenaUiStyle.CreateSlicedImage("Handle", sbTrack.transform, theme.scrollThumb, 1.0f);
            ArenaUiStyle.Stretch(sbThumb.rectTransform);
            sb.handleRect = sbThumb.rectTransform; sb.targetGraphic = sbThumb;
            sr.verticalScrollbar = sb;

            for (int i = 0; i < ArenaEconomySession.BagCapacity; i++)
            {
                int idx = i;
                var slot = ItemSlotView.Create($"EnhSlot_{i}", content, theme, 61f, 50f);
                slot.button.onClick.AddListener(() => OnSlotClicked(idx));
                gearSlots.Add(slot);
            }

            var rightCol = ArenaUiStyle.CreateRect("RightCol", body);
            rightCol.sizeDelta = new Vector2(312, 0);
            var rVlg = rightCol.gameObject.AddComponent<VerticalLayoutGroup>();
            rVlg.spacing = 6; rVlg.childControlWidth = true; rVlg.childControlHeight = true; rVlg.childForceExpandHeight = false;

            detailsPanel = ItemDetailsPanel.Create("Details", rightCol, theme);
            detailsPanel.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            detailsPanel.actionsContainer.gameObject.SetActive(false);

            var costBox = ArenaUiStyle.CreateSlicedImage("CostBox", rightCol, theme.hudSubpanel, 1.0f);
            costBox.rectTransform.sizeDelta = new Vector2(312, 64);
            var cbLe = costBox.gameObject.AddComponent<LayoutElement>(); cbLe.minHeight = 64; cbLe.preferredHeight = 64; cbLe.flexibleHeight = 0f;
            var cbVlg = costBox.gameObject.AddComponent<VerticalLayoutGroup>();
            cbVlg.padding = new RectOffset(10, 10, 6, 6);
            cbVlg.spacing = 3;
            cbVlg.childControlWidth = true;
            cbVlg.childControlHeight = true;
            cbVlg.childForceExpandHeight = false;

            var costRow = ArenaUiStyle.CreateRect("CostIcons", costBox.transform).gameObject;
            var crLe = costRow.AddComponent<LayoutElement>(); crLe.minHeight = 18f; crLe.preferredHeight = 18f; crLe.flexibleHeight = 0f;
            var crHlg = costRow.AddComponent<HorizontalLayoutGroup>();
            crHlg.spacing = 16;
            crHlg.childAlignment = TextAnchor.MiddleLeft;
            crHlg.childControlWidth = true;
            crHlg.childControlHeight = true;
            crHlg.childForceExpandWidth = false;
            crHlg.childForceExpandHeight = false;

            var costGoldGroup = ArenaUiStyle.CreateRect("CostGoldGroup", costRow.transform);
            var cggHlg = costGoldGroup.gameObject.AddComponent<HorizontalLayoutGroup>();
            cggHlg.spacing = 4; cggHlg.childAlignment = TextAnchor.MiddleLeft;
            cggHlg.childControlWidth = true; cggHlg.childControlHeight = true;
            cggHlg.childForceExpandWidth = false; cggHlg.childForceExpandHeight = false;
            costGoldIcon = ArenaUiStyle.CreateRect("CostGoldIcon", costGoldGroup).gameObject.AddComponent<Image>();
            costGoldIcon.sprite = theme.goldIcon; costGoldIcon.preserveAspect = true; costGoldIcon.raycastTarget = false;
            var cgLe = costGoldIcon.gameObject.AddComponent<LayoutElement>(); cgLe.minWidth = cgLe.preferredWidth = 16; cgLe.minHeight = cgLe.preferredHeight = 16;
            costGoldText = ArenaUiStyle.CreateText("CostGoldText", costGoldGroup, theme, "", 12.5f, ArenaUiStyle.TextLight, TextAlignmentOptions.MidlineLeft, bold: true);
            costGoldText.gameObject.AddComponent<LayoutElement>().minHeight = 18;

            var costStoneGroup = ArenaUiStyle.CreateRect("CostStoneGroup", costRow.transform);
            var csgHlg = costStoneGroup.gameObject.AddComponent<HorizontalLayoutGroup>();
            csgHlg.spacing = 4; csgHlg.childAlignment = TextAnchor.MiddleLeft;
            csgHlg.childControlWidth = true; csgHlg.childControlHeight = true;
            csgHlg.childForceExpandWidth = false; csgHlg.childForceExpandHeight = false;
            costStoneIcon = ArenaUiStyle.CreateRect("CostStoneIcon", costStoneGroup).gameObject.AddComponent<Image>();
            costStoneIcon.preserveAspect = true; costStoneIcon.raycastTarget = false;
            var csLe = costStoneIcon.gameObject.AddComponent<LayoutElement>(); csLe.minWidth = csLe.preferredWidth = 16; csLe.minHeight = csLe.preferredHeight = 16;
            costStoneText = ArenaUiStyle.CreateText("CostStoneText", costStoneGroup, theme, "", 12.5f, ArenaUiStyle.TextLight, TextAlignmentOptions.MidlineLeft, bold: true);
            costStoneText.gameObject.AddComponent<LayoutElement>().minHeight = 18;

            stepInfoText = ArenaUiStyle.CreateText("StepInfo", costBox.transform, theme, "", 12f, ArenaUiStyle.TextLight, TextAlignmentOptions.TopLeft);
            stepInfoText.enableAutoSizing = true; stepInfoText.fontSizeMin = 10f; stepInfoText.fontSizeMax = 12f;
            var siLe = stepInfoText.gameObject.AddComponent<LayoutElement>(); siLe.minHeight = 30f; siLe.preferredHeight = 32f; siLe.flexibleHeight = 0f;

            var commands = ArenaUiStyle.CreateWindowCommands(bg.rectTransform);
            enhanceBtn = ArenaUiStyle.CreateWindowCommand("ConfirmEnhance", commands, theme, "Cường hóa [1]", 176f, false, OnConfirmEnhance);
            var backButton = ArenaUiStyle.CreateWindowCommand("CloseWindow", commands, theme, BackLabel, 122f, true, Back);
            backLabel = backButton.GetComponentInChildren<TMP_Text>();
            enhanceBtnLabel = enhanceBtn.GetComponentInChildren<TMP_Text>();
        }

        public void Refresh()
        {
            if (!built) return;
            var bag = Online?.bag ?? router?.Economy?.Bag;
            var catalog = Online?.catalog ?? router?.Economy?.Catalog;
            if (bag == null || catalog == null) return;
            var combat = router?.Combat;
            long gold = Online?.gold ?? router.Economy.Gold;

            int stones = bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId);
            var stoneDef = catalog.Get(EnhancementRules.EnhanceStoneTemplateId);
            var stoneSprite = stoneDef != null ? stoneDef.icon : null;
            if (topStoneIcon != null) { topStoneIcon.sprite = stoneSprite; topStoneIcon.enabled = stoneSprite != null; }
            if (costStoneIcon != null) costStoneIcon.sprite = stoneSprite;
            goldText.text = $"{gold:N0}";
            stoneCountText.text = stones.ToString();

            gearItems.Clear();
            for (int i = 0; i < bag.Capacity; i++)
            {
                var inst = bag.GetSlot(i);
                if (inst == null) continue;
                var def = catalog.Get(inst.templateId);
                if (def != null && def.IsEquipment)
                    gearItems.Add(inst);
            }

            ItemInstance selectedInst = null;
            for (int i = 0; i < gearSlots.Count; i++)
            {
                var slot = gearSlots[i];
                if (i < gearItems.Count)
                {
                    slot.gameObject.SetActive(true);
                    var inst = gearItems[i];
                    var def = catalog.Get(inst.templateId);
                    bool canEnh = def != null && def.canEnhance;
                    bool isSel = inst.instanceId == selectedInstanceId;
                    slot.BindInstance(Theme, inst, def, isSel, unavailable: !canEnh);
                    if (isSel) selectedInst = inst;
                }
                else
                {
                    slot.gameObject.SetActive(i < 24);
                    slot.BindEmpty(false);
                }
            }

            if (selectedInst == null && gearItems.Count > 0)
            {
                selectedInst = gearItems[0];
                selectedInstanceId = selectedInst.instanceId;
                var firstDef = catalog.Get(selectedInst.templateId);
                gearSlots[0].BindInstance(Theme, selectedInst, firstDef, true, unavailable: !(firstDef != null && firstDef.canEnhance));
            }

            if (selectedInst == null)
            {
                costGoldIcon.enabled = false;
                costStoneIcon.enabled = false;
                costGoldText.text = "";
                costStoneText.text = "";
                detailsPanel.Clear("Chưa có trang bị trong hành trang.\nHãy mua từ Bách Luyện, tháo món đang mặc hoặc cấp qua F12.");
                stepInfoText.text = "Chọn trang bị bên trái để cường hóa.";
                enhanceBtnLabel.text = "Cường hóa [1]";
                return;
            }

            var selDef = catalog.Get(selectedInst.templateId);
            int pLv = Online?.level ?? (combat != null ? combat.PlayerLevel : 1);
            int pCls = Online?.playerClass ?? (combat != null ? combat.PlayerClass : 0);

            if (EnhancementRules.TryGetNextStepCost(selDef, selectedInst.enhanceLevel, out var cost, out string reason))
            {
                detailsPanel.ShowInstance(selectedInst, selDef, pLv, pCls, false, "", cost.targetLevel);
                string goldColor = gold >= cost.goldCost ? "#E6F0C2" : "#FF7366";
                string stoneColor = stones >= cost.stoneCost ? "#E6F0C2" : "#FF7366";
                costGoldIcon.enabled = Theme.goldIcon != null;
                costStoneIcon.enabled = stoneSprite != null;
                costGoldText.text = $"<color={goldColor}>{cost.goldCost:N0}</color>";
                costStoneText.text = $"<color={stoneColor}>{stones}/{cost.stoneCost}</color>";
                stepInfoText.text =
                    $"Mục tiêu: +{cost.targetLevel} · Tỷ lệ: {cost.successRatePct}%\n" +
                    "Thất bại vẫn tiêu phí và giữ nguyên cấp.";
                enhanceBtnLabel.text = $"Cường hóa +{cost.targetLevel} [1]";
            }
            else
            {
                costGoldIcon.enabled = false;
                costStoneIcon.enabled = false;
                costGoldText.text = "";
                costStoneText.text = "";
                detailsPanel.ShowInstance(selectedInst, selDef, pLv, pCls, false, "", null);
                stepInfoText.text = reason;
                enhanceBtnLabel.text = "Không thể cường hóa";
            }
        }

        private void OnSlotClicked(int idx)
        {
            if (idx < gearItems.Count && gearItems[idx] != null)
                selectedInstanceId = gearItems[idx].instanceId;
            Refresh();
        }

        private void OnConfirmEnhance()
        {
            if (Online != null)
            {
                if (selectedInstanceId > 0) Online.enhance(selectedInstanceId);
                return;
            }
            if (selectedInstanceId <= 0)
            {
                router.ShowToast(ActionResult.Fail("Chưa chọn trang bị trong hành trang"));
                return;
            }
            var res = router.Economy.TryEnhance(selectedInstanceId);
            router.ShowToast(res);
        }

        public void ConfirmFromSlot(ItemSlotView slot)
        {
            if (slot.BoundInstanceId == 0) return;
            slot.button.onClick.Invoke();
            OnConfirmEnhance();
        }
    }
}
