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
        private Button pickSourceModeBtn;
        private Button pickTargetModeBtn;
        private ItemSlotView sourcePreviewSlot;
        private ItemSlotView targetPreviewSlot;
        private readonly List<ItemSlotView> gearSlots = new List<ItemSlotView>();
        private readonly List<ItemInstance> gearItems = new List<ItemInstance>();
        private ItemDetailsPanel detailsPanel;
        private TMP_Text ruleBoxText;
        private Button confirmBtn;

        private bool pickingTarget;
        private long sourceInstanceId;
        private long targetInstanceId;

        public void Open()
        {
            EnsureBuilt();
            backLabel.text = router.BackCommandLabel;
            pickingTarget = false;
            Refresh();
        }

        private void EnsureBuilt()
        {
            if (built) return;
            built = true;
            if (router == null) router = GetComponentInParent<ArenaUiRouter>();
            var theme = router.Theme;

            var bg = ArenaUiStyle.CreateSlicedImage("TransferFrame", transform, theme.panel, 1.0f);
            bg.rectTransform.sizeDelta = new Vector2(780, 510);

            var banner = ArenaUiStyle.CreateSlicedImage("Banner", bg.transform, theme.banner, 1.0f);
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            banner.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            banner.rectTransform.anchoredPosition = new Vector2(0, -4);
            banner.rectTransform.sizeDelta = new Vector2(300, 36);
            var title = ArenaUiStyle.CreateText("Title", banner.transform, theme, "Chuyển Giao Cường Hóa", 16.5f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, title: true, outlined: true);
            ArenaUiStyle.Stretch(title.rectTransform, 18, 4, 18, 4);

            var topBar = ArenaUiStyle.CreateRect("TopBar", bg.transform);
            topBar.anchorMin = new Vector2(0, 1); topBar.anchorMax = new Vector2(1, 1);
            topBar.pivot = new Vector2(0.5f, 1);
            topBar.anchoredPosition = new Vector2(0, -36);
            topBar.sizeDelta = new Vector2(-40, 32);
            var topHlg = topBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            topHlg.spacing = 8;
            topHlg.childAlignment = TextAnchor.MiddleLeft;
            topHlg.childControlWidth = false;
            topHlg.childControlHeight = false;

            pickSourceModeBtn = ArenaUiStyle.CreateTabButton("ModeSrc", topBar, theme, "Chọn Nguồn", 112, 28, 13f, () => { pickingTarget = false; Refresh(); });
            pickTargetModeBtn = ArenaUiStyle.CreateTabButton("ModeDst", topBar, theme, "Chọn Đích", 112, 28, 13f, () => { pickingTarget = true; Refresh(); });
            ArenaUiStyle.CreateButton("BackEnhance", topBar, theme, "Cường hóa", 110, 28, 13f, () => router.OpenEnhance());
            stoneCountText = ArenaUiStyle.CreateText("Stones", topBar, theme, "Đá: 0", 13.5f, ArenaUiStyle.TextLight, TextAlignmentOptions.MidlineLeft, bold: true);
            stoneCountText.rectTransform.sizeDelta = new Vector2(130, 28);
            goldText = ArenaUiStyle.CreateText("Gold", topBar, theme, "0 Vàng", 13.5f, ArenaUiStyle.TextGold, TextAlignmentOptions.MidlineRight, bold: true);
            goldText.rectTransform.sizeDelta = new Vector2(170, 28);

            var body = ArenaUiStyle.CreateRect("Body", bg.transform);
            ArenaUiStyle.Stretch(body, 20, 18, 20, 74);
            var hlg = body.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;

            var leftCol = ArenaUiStyle.CreateRect("LeftCol", body);
            leftCol.sizeDelta = new Vector2(404, 0);
            var lVlg = leftCol.gameObject.AddComponent<VerticalLayoutGroup>();
            lVlg.spacing = 8; lVlg.childControlWidth = true; lVlg.childControlHeight = false;

            // Source -> Target header row
            var pairBox = ArenaUiStyle.CreateSlicedImage("PairBox", leftCol, theme.hudSubpanel, 1.0f);
            pairBox.rectTransform.sizeDelta = new Vector2(404, 70);
            var pairHlg = pairBox.gameObject.AddComponent<HorizontalLayoutGroup>();
            pairHlg.spacing = 10;
            pairHlg.padding = new RectOffset(12, 12, 6, 6);
            pairHlg.childAlignment = TextAnchor.MiddleCenter;
            pairHlg.childControlWidth = false;
            pairHlg.childControlHeight = false;

            var srcLabel = ArenaUiStyle.CreateText("SrcLbl", pairBox.transform, theme, "Nguồn\n(Tiêu hủy)", 12f, ArenaUiStyle.TextLight, TextAlignmentOptions.Right, bold: true);
            srcLabel.rectTransform.sizeDelta = new Vector2(76, 48);
            sourcePreviewSlot = ItemSlotView.Create("SrcPreview", pairBox.transform, theme, 54f, 40f);
            sourcePreviewSlot.button.onClick.AddListener(() => { pickingTarget = false; Refresh(); });

            var arrow = ArenaUiStyle.CreateText("Arrow", pairBox.transform, theme, "→", 22f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true);
            arrow.rectTransform.sizeDelta = new Vector2(32, 36);

            targetPreviewSlot = ItemSlotView.Create("DstPreview", pairBox.transform, theme, 54f, 40f);
            targetPreviewSlot.button.onClick.AddListener(() => { pickingTarget = true; Refresh(); });
            var dstLabel = ArenaUiStyle.CreateText("DstLbl", pairBox.transform, theme, "Đích\n(Giữ món)", 12f, ArenaUiStyle.TextGreen, TextAlignmentOptions.Left, bold: true);
            dstLabel.rectTransform.sizeDelta = new Vector2(76, 48);

            var scrollBg = ArenaUiStyle.CreateSlicedImage("GridBg", leftCol, theme.hudSubpanel, 1.0f);
            scrollBg.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var sr = scrollBg.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.scrollSensitivity = 20f;

            var viewport = ArenaUiStyle.CreateRect("Viewport", scrollBg.transform);
            ArenaUiStyle.Stretch(viewport, 10, 10, 20, 10);
            viewport.gameObject.AddComponent<RectMask2D>();
            sr.viewport = viewport;

            var content = ArenaUiStyle.CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(54, 54);
            grid.spacing = new Vector2(6, 6);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 6;
            grid.padding = new RectOffset(4, 4, 4, 4);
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
                var slot = ItemSlotView.Create($"TrSlot_{i}", content, theme, 54f, 40f);
                slot.button.onClick.AddListener(() => OnSlotClicked(idx));
                gearSlots.Add(slot);
            }

            var rightCol = ArenaUiStyle.CreateRect("RightCol", body);
            rightCol.sizeDelta = new Vector2(324, 0);
            var rVlg = rightCol.gameObject.AddComponent<VerticalLayoutGroup>();
            rVlg.spacing = 6; rVlg.childControlWidth = true; rVlg.childControlHeight = false;

            detailsPanel = ItemDetailsPanel.Create("Details", rightCol, theme);
            detailsPanel.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            detailsPanel.actionsContainer.gameObject.SetActive(false);

            var ruleBox = ArenaUiStyle.CreateSlicedImage("RuleBox", rightCol, theme.hudSubpanel, 1.0f);
            ruleBox.rectTransform.sizeDelta = new Vector2(324, 72);
            ruleBoxText = ArenaUiStyle.CreateText("RuleText", ruleBox.transform, theme, "", 11.5f, ArenaUiStyle.TextLight);
            ruleBoxText.enableAutoSizing = true; ruleBoxText.fontSizeMin = 9.5f; ruleBoxText.fontSizeMax = 12f;
            ArenaUiStyle.Stretch(ruleBoxText.rectTransform, 10, 6, 10, 6);

            var commands = ArenaUiStyle.CreateWindowCommands(bg.rectTransform);
            confirmBtn = ArenaUiStyle.CreateWindowCommand("ConfirmTransfer", commands, theme, "Xác nhận chuyển giao", 210f, false, OnConfirm);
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
            stoneCountText.text = $"Đá: {stones}";
            ArenaUiStyle.SetTabActive(pickSourceModeBtn, router.Theme, !pickingTarget);
            ArenaUiStyle.SetTabActive(pickTargetModeBtn, router.Theme, pickingTarget);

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

            if (srcInst != null) sourcePreviewSlot.BindInstance(router.Theme, srcInst, srcDef, !pickingTarget);
            else sourcePreviewSlot.BindEmpty(!pickingTarget);

            if (dstInst != null) targetPreviewSlot.BindInstance(router.Theme, dstInst, dstDef, pickingTarget);
            else targetPreviewSlot.BindEmpty(pickingTarget);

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
                if (valid)
                {
                    ruleBoxText.text =
                        $"Kết quả: {dstDef.displayName} +{dstInst.enhanceLevel} → +{nextEnh} (giữ ID/độ hiếm đích)\n" +
                        $"Chi phí: {goldCost:N0} Vàng" + (stoneCost > 0 ? $" + {stoneCost} Huyền Tinh Thạch" : "") + "\n" +
                        $"Lưu ý: Tiêu hủy nguồn {srcDef.displayName} (+{srcInst.enhanceLevel}).";
                }
                else
                {
                    ruleBoxText.text = $"Không thể chuyển giao:\n{reason}\n(Cùng bậc: 800 Vàng · +1 bậc: 500 Vàng + 2 Đá · Cấm I → III)";
                }
            }
            else
            {
                var show = pickingTarget ? srcInst : (srcInst ?? dstInst);
                var showDef = show != null ? econ.Catalog.Get(show.templateId) : null;
                if (show != null)
                    detailsPanel.ShowInstance(show, showDef, lv, cls);
                else
                    detailsPanel.Clear("Chọn Nguồn (bên trái) rồi chọn Đích (bên phải).");
                ruleBoxText.text =
                    "Luật chuyển giao:\n• Cùng ô trang bị (Vũ khí cùng loại Kiếm/Cung)\n" +
                    "• Cùng bậc: 800 Vàng | Tăng 1 bậc: 500 Vàng + 2 Đá (cấm I → III)\n• Nguồn bị tiêu hủy; Đích giữ nguyên ID & độ hiếm.";
            }
        }

        private void OnSlotClicked(int idx)
        {
            if (idx >= gearItems.Count || gearItems[idx] == null) return;
            long id = gearItems[idx].instanceId;
            if (!pickingTarget)
            {
                sourceInstanceId = id;
                if (targetInstanceId == id) targetInstanceId = 0;
                pickingTarget = true;
            }
            else
            {
                targetInstanceId = id;
                if (sourceInstanceId == id) sourceInstanceId = 0;
            }
            Refresh();
        }

        private void OnConfirm()
        {
            var res = router.Economy.TryTransferEnhancement(sourceInstanceId, targetInstanceId);
            router.ShowToast(res);
            if (res.ok)
            {
                sourceInstanceId = 0;
                pickingTarget = false;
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
