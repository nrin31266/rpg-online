using System.Collections.Generic;
using HuyenLo.Probes.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    public sealed class ArenaTransferWindow : MonoBehaviour
    {
        [SerializeField] private ArenaUiRouter router;
        private bool built;
        private TMP_Text backLabel;

        private TMP_Text goldText;
        private TMP_Text stoneCountText;
        private ItemSlotView sourcePreviewSlot;
        private ItemSlotView targetPreviewSlot;
        private readonly List<ItemSlotView> gearSlots = new List<ItemSlotView>();
        private readonly List<ItemInstance> gearItems = new List<ItemInstance>();
        private ItemDetailsPanel detailsPanel;
        private TMP_Text ruleBoxText;
        private Button confirmBtn;

        private long sourceInstanceId;
        private long targetInstanceId;

        public void Open()
        {
            EnsureBuilt();
            backLabel.text = router.BackCommandLabel;
            Refresh();
        }

        private void EnsureBuilt()
        {
            if (built) return;
            built = true;
            if (router == null) router = GetComponentInParent<ArenaUiRouter>();
            var theme = router.Theme;

            var bg = ArenaUiStyle.CreateSlicedImage("TransferFrame", transform, theme.panel, 1.0f);
            bg.rectTransform.sizeDelta = new Vector2(760, 500);

            var banner = ArenaUiStyle.CreateSlicedImage("Banner", bg.transform, theme.banner, 1.0f);
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            banner.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            banner.rectTransform.anchoredPosition = new Vector2(0, -4);
            banner.rectTransform.sizeDelta = new Vector2(290, 36);
            var title = ArenaUiStyle.CreateText("Title", banner.transform, theme, "Chuyển Hóa Cường Hóa", 16.5f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, title: true, outlined: true);
            ArenaUiStyle.Stretch(title.rectTransform, 18, 4, 18, 4);

            var topBar = ArenaUiStyle.CreateRect("TopBar", bg.transform);
            topBar.anchorMin = new Vector2(0, 1); topBar.anchorMax = new Vector2(1, 1);
            topBar.pivot = new Vector2(0.5f, 1);
            topBar.anchoredPosition = new Vector2(0, -36);
            topBar.sizeDelta = new Vector2(-40, 32);
            var topHlg = topBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            topHlg.spacing = 10;
            topHlg.childAlignment = TextAnchor.MiddleLeft;
            topHlg.childControlWidth = false;
            topHlg.childControlHeight = false;

            ArenaUiStyle.CreateButton("BackEnhance", topBar, theme, "Cường hóa", 124, 28, 13f, () => router.OpenEnhance());
            stoneCountText = ArenaUiStyle.CreateText("StoneCount", topBar, theme, "Huyền Tinh Thạch: 0", 13.5f, ArenaUiStyle.TextLight, TextAlignmentOptions.MidlineLeft, bold: true);
            stoneCountText.rectTransform.sizeDelta = new Vector2(280, 28);

            var goldIcon = ArenaUiStyle.CreateRect("GoldIcon", topBar).gameObject.AddComponent<Image>();
            goldIcon.sprite = theme.goldIcon;
            goldIcon.rectTransform.sizeDelta = new Vector2(20, 20);
            goldText = ArenaUiStyle.CreateText("GoldText", topBar, theme, "0", 14f, ArenaUiStyle.TextGold, TextAlignmentOptions.MidlineLeft, bold: true);
            goldText.rectTransform.sizeDelta = new Vector2(200, 28);

            var body = ArenaUiStyle.CreateRect("Body", bg.transform);
            ArenaUiStyle.Stretch(body, 20, 18, 20, 74);
            var hlg = body.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            // Left: Full-height equipment grid (matching EnhanceWindow)
            var scrollBg = ArenaUiStyle.CreateSlicedImage("GridBg", body, theme.hudSubpanel, 1.0f);
            scrollBg.rectTransform.sizeDelta = new Vector2(396, 0);
            var sr = scrollBg.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.scrollSensitivity = 20f;

            var viewport = ArenaUiStyle.CreateRect("Viewport", scrollBg.transform);
            ArenaUiStyle.Stretch(viewport, 6, 6, 18, 6);
            viewport.gameObject.AddComponent<RectMask2D>();
            sr.viewport = viewport;

            var content = ArenaUiStyle.CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(58, 58);
            grid.spacing = new Vector2(4, 4);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 6;
            grid.padding = new RectOffset(2, 2, 2, 2);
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
                var slot = ItemSlotView.Create($"TrSlot_{i}", content, theme, 58f, 48f);
                slot.button.onClick.AddListener(() => OnSlotClicked(idx));
                gearSlots.Add(slot);
            }

            // Right: NSO-style Source -> Target preview pair + ItemDetails + concise rule box
            var rightCol = ArenaUiStyle.CreateRect("RightCol", body);
            rightCol.sizeDelta = new Vector2(312, 0);
            var rVlg = rightCol.gameObject.AddComponent<VerticalLayoutGroup>();
            rVlg.spacing = 5; rVlg.childControlWidth = true; rVlg.childControlHeight = true; rVlg.childForceExpandHeight = false;

            var pairBox = ArenaUiStyle.CreateSlicedImage("PairBox", rightCol, theme.hudSubpanel, 1.0f);
            pairBox.rectTransform.sizeDelta = new Vector2(312, 72);
            var pbLe = pairBox.gameObject.AddComponent<LayoutElement>(); pbLe.minHeight = 72; pbLe.preferredHeight = 72;
            var pairHlg = pairBox.gameObject.AddComponent<HorizontalLayoutGroup>();
            pairHlg.spacing = 8;
            pairHlg.padding = new RectOffset(8, 8, 4, 4);
            pairHlg.childAlignment = TextAnchor.MiddleCenter;
            pairHlg.childControlWidth = false;
            pairHlg.childControlHeight = false;

            var srcLabel = ArenaUiStyle.CreateText("SrcLbl", pairBox.transform, theme, "Nguồn\n(hủy)", 11.5f, ArenaUiStyle.TextLight, TextAlignmentOptions.Right, bold: true);
            srcLabel.rectTransform.sizeDelta = new Vector2(54, 48);
            sourcePreviewSlot = ItemSlotView.Create("SrcPreview", pairBox.transform, theme, 58f, 48f);
            sourcePreviewSlot.button.onClick.AddListener(() => { sourceInstanceId = 0; Refresh(); });

            var arrowImg = ArenaUiStyle.CreateRect("Arrow", pairBox.transform).gameObject.AddComponent<Image>();
            arrowImg.sprite = theme.arrowRight;
            arrowImg.preserveAspect = true;
            arrowImg.raycastTarget = false;
            arrowImg.rectTransform.sizeDelta = new Vector2(22, 18);

            targetPreviewSlot = ItemSlotView.Create("DstPreview", pairBox.transform, theme, 58f, 48f);
            targetPreviewSlot.button.onClick.AddListener(() => { targetInstanceId = 0; Refresh(); });
            var dstLabel = ArenaUiStyle.CreateText("DstLbl", pairBox.transform, theme, "Đích\n(nhận)", 11.5f, ArenaUiStyle.TextGreen, TextAlignmentOptions.Left, bold: true);
            dstLabel.rectTransform.sizeDelta = new Vector2(54, 48);

            detailsPanel = ItemDetailsPanel.Create("Details", rightCol, theme);
            detailsPanel.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            detailsPanel.actionsContainer.gameObject.SetActive(false);

            var ruleBox = ArenaUiStyle.CreateSlicedImage("RuleBox", rightCol, theme.hudSubpanel, 1.0f);
            ruleBox.rectTransform.sizeDelta = new Vector2(312, 46);
            var rbLe = ruleBox.gameObject.AddComponent<LayoutElement>(); rbLe.minHeight = 46; rbLe.preferredHeight = 46;
            ruleBoxText = ArenaUiStyle.CreateText("RuleText", ruleBox.transform, theme, "", 11.5f, ArenaUiStyle.TextLight);
            ruleBoxText.enableAutoSizing = true; ruleBoxText.fontSizeMin = 9.5f; ruleBoxText.fontSizeMax = 12f;
            ArenaUiStyle.Stretch(ruleBoxText.rectTransform, 10, 4, 10, 4);

            var commands = ArenaUiStyle.CreateWindowCommands(bg.rectTransform);
            confirmBtn = ArenaUiStyle.CreateWindowCommand("ConfirmTransfer", commands, theme, "Chuyển cấp [E]", 168f, false, OnConfirm);
            var backButton = ArenaUiStyle.CreateWindowCommand("CloseWindow", commands, theme, router.BackCommandLabel, 122f, true, router.Back);
            backLabel = backButton.GetComponentInChildren<TMP_Text>();
        }

        public void Refresh()
        {
            if (!built) return;
            var econ = router.Economy;
            var combat = router.Combat;
            if (econ == null || econ.Catalog == null) return;

            int stones = econ.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId);
            goldText.text = $"{econ.Gold:N0} Vàng";
            stoneCountText.text = $"Huyền Tinh Thạch: {stones}";

            gearItems.Clear();
            for (int i = 0; i < econ.Bag.Capacity; i++)
            {
                var inst = econ.Bag.GetSlot(i);
                if (inst == null) continue;
                var def = econ.Catalog.Get(inst.templateId);
                if (def != null && def.IsEquipment) gearItems.Add(inst);
            }

            var srcInst = sourceInstanceId > 0 ? econ.Bag.FindByInstanceId(sourceInstanceId) : null;
            var dstInst = targetInstanceId > 0 ? econ.Bag.FindByInstanceId(targetInstanceId) : null;
            if (srcInst == null) sourceInstanceId = 0;
            if (dstInst == null) targetInstanceId = 0;

            var srcDef = srcInst != null ? econ.Catalog.Get(srcInst.templateId) : null;
            var dstDef = dstInst != null ? econ.Catalog.Get(dstInst.templateId) : null;

            bool awaitSource = srcInst == null;
            bool awaitTarget = srcInst != null && dstInst == null;
            if (srcInst != null) sourcePreviewSlot.BindInstance(router.Theme, srcInst, srcDef, false);
            else sourcePreviewSlot.BindEmpty(awaitSource);

            if (dstInst != null) targetPreviewSlot.BindInstance(router.Theme, dstInst, dstDef, false);
            else targetPreviewSlot.BindEmpty(awaitTarget);

            for (int i = 0; i < gearSlots.Count; i++)
            {
                var slot = gearSlots[i];
                if (i < gearItems.Count)
                {
                    slot.gameObject.SetActive(true);
                    var inst = gearItems[i];
                    var def = econ.Catalog.Get(inst.templateId);
                    bool sel = inst.instanceId == sourceInstanceId || inst.instanceId == targetInstanceId;
                    slot.BindInstance(router.Theme, inst, def, sel, unavailable: !(def != null && def.canTransfer));
                }
                else
                {
                    slot.gameObject.SetActive(i < 24);
                    slot.BindEmpty(false);
                }
            }

            int lv = combat != null ? combat.PlayerLevel : 1;
            int cls = combat != null ? combat.PlayerClass : 0;

            if (srcInst != null && dstInst != null)
            {
                bool valid = EnhancementRules.ValidateTransfer(
                    srcInst, srcDef, dstInst, dstDef, lv, cls,
                    out int goldCost, out int stoneCost, out int nextEnh, out string reason);
                detailsPanel.ShowInstance(dstInst, dstDef, lv, cls, false, valid ? "" : reason, valid ? nextEnh : (int?)null);
                confirmBtn.interactable = valid;
                if (valid)
                {
                    ruleBoxText.text =
                        $"Kết quả: {dstDef.displayName} +{dstInst.enhanceLevel} -> +{nextEnh}\n" +
                        $"Chi phí: {goldCost:N0} Vàng" + (stoneCost > 0 ? $" + {stoneCost} Đá" : "") + $" · Tiêu hủy nguồn (+{srcInst.enhanceLevel})";
                }
                else
                {
                    ruleBoxText.text = $"Không thể chuyển cấp: {reason}\nCùng bậc: 800 Vàng · +1 bậc: 500 Vàng + 2 Đá (cấm I -> III)";
                }
            }
            else
            {
                confirmBtn.interactable = false;
                var show = srcInst ?? dstInst;
                var showDef = show != null ? econ.Catalog.Get(show.templateId) : null;
                if (show != null)
                    detailsPanel.ShowInstance(show, showDef, lv, cls);
                else
                    detailsPanel.Clear("Chọn Nguồn (tiêu hủy) rồi chọn Đích (giữ món) từ lưới bên trái.");
                ruleBoxText.text =
                    "Cùng ô trang bị (Vũ khí cùng phái) · Cấm I -> III\n" +
                    "Cùng bậc: 800 Vàng · Tăng 1 bậc: 500 Vàng + 2 Đá";
            }
        }

        private void OnSlotClicked(int idx)
        {
            if (idx >= gearItems.Count || gearItems[idx] == null) return;
            long id = gearItems[idx].instanceId;
            if (id == sourceInstanceId)
                sourceInstanceId = 0;
            else if (id == targetInstanceId)
                targetInstanceId = 0;
            else if (sourceInstanceId == 0)
                sourceInstanceId = id;
            else
                targetInstanceId = id;
            Refresh();
        }

        private void OnConfirm()
        {
            var res = router.Economy.TryTransferEnhancement(sourceInstanceId, targetInstanceId);
            router.ShowToast(res);
            if (res.ok)
            {
                sourceInstanceId = 0;
            }
            Refresh();
        }

        public void ConfirmFromSlot(ItemSlotView slot)
        {
            if (slot.BoundInstanceId != 0 && sourceInstanceId != 0 && slot.BoundInstanceId == targetInstanceId)
                OnConfirm();
            else
                slot.button.onClick.Invoke();
        }
    }
}
