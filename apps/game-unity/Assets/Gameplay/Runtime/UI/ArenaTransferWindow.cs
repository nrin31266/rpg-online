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
        public OnlineServices Online { get; set; }
        private ArenaUiTheme Theme => Online?.theme ?? router.Theme;
        private string BackLabel => Online != null ? "Đóng [2]" : router.BackCommandLabel;
        private void Back() { if (Online != null) Online.back(); else router.Back(); }
        private bool built;
        private TMP_Text backLabel;

        private TMP_Text goldText;
        private Image topStoneIcon;
        private TMP_Text stoneCountText;
        private ItemSlotView sourcePreviewSlot;
        private ItemSlotView targetPreviewSlot;
        private readonly List<ItemSlotView> gearSlots = new List<ItemSlotView>();
        private readonly List<ItemInstance> gearItems = new List<ItemInstance>();
        private TMP_Text summaryText;
        private ScrollRect summaryScroll;
        private Image costGoldIcon;
        private Image costStoneIcon;
        private TMP_Text costGoldText;
        private TMP_Text costStoneText;
        private Button confirmBtn;

        private long sourceInstanceId;
        private long targetInstanceId;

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
            topHlg.spacing = 18;
            topHlg.childAlignment = TextAnchor.MiddleLeft;
            topHlg.childControlWidth = true;
            topHlg.childControlHeight = true;
            topHlg.childForceExpandWidth = false;
            topHlg.childForceExpandHeight = false;

            var backEnhanceBtn = ArenaUiStyle.CreateButton("BackEnhance", topBar, theme, "Cường hóa", 124, 28, 13f, () => { if (Online != null) Online.openEnhance(); else router.OpenEnhance(); });
            var beLe = backEnhanceBtn.gameObject.AddComponent<LayoutElement>();
            beLe.minWidth = beLe.preferredWidth = 124f;
            beLe.minHeight = beLe.preferredHeight = 28f;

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

            // Left: Full-height equipment grid (matching EnhanceWindow)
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
                var slot = ItemSlotView.Create($"TrSlot_{i}", content, theme, 61f, 50f);
                slot.button.onClick.AddListener(() => OnSlotClicked(idx));
                gearSlots.Add(slot);
            }

            // Right: NSO-style Source -> Target preview pair + single concise InfoBox (no duplicate ItemDetailsPanel)
            var rightCol = ArenaUiStyle.CreateRect("RightCol", body);
            rightCol.sizeDelta = new Vector2(312, 0);
            var rVlg = rightCol.gameObject.AddComponent<VerticalLayoutGroup>();
            rVlg.spacing = 8; rVlg.childControlWidth = true; rVlg.childControlHeight = true; rVlg.childForceExpandHeight = false;

            var pairBox = ArenaUiStyle.CreateSlicedImage("PairBox", rightCol, theme.hudSubpanel, 1.0f);
            pairBox.rectTransform.sizeDelta = new Vector2(312, 84);
            var pbLe = pairBox.gameObject.AddComponent<LayoutElement>(); pbLe.minHeight = 84; pbLe.preferredHeight = 84; pbLe.flexibleHeight = 0f;
            var pairHlg = pairBox.gameObject.AddComponent<HorizontalLayoutGroup>();
            pairHlg.spacing = 8;
            pairHlg.padding = new RectOffset(8, 8, 6, 6);
            pairHlg.childAlignment = TextAnchor.MiddleCenter;
            pairHlg.childControlWidth = false;
            pairHlg.childControlHeight = false;
            pairHlg.childForceExpandWidth = false;
            pairHlg.childForceExpandHeight = false;

            var srcLabel = ArenaUiStyle.CreateText("SrcLbl", pairBox.transform, theme, "Nguồn\n(hủy)", 11.5f, ArenaUiStyle.TextLight, TextAlignmentOptions.Right, bold: true);
            srcLabel.rectTransform.sizeDelta = new Vector2(54, 48);
            sourcePreviewSlot = ItemSlotView.Create("SrcPreview", pairBox.transform, theme, 60f, 50f);
            sourcePreviewSlot.button.onClick.AddListener(() => { sourceInstanceId = 0; Refresh(); });

            var arrowImg = ArenaUiStyle.CreateRect("Arrow", pairBox.transform).gameObject.AddComponent<Image>();
            arrowImg.sprite = theme.arrowRight;
            arrowImg.preserveAspect = true;
            arrowImg.raycastTarget = false;
            arrowImg.rectTransform.sizeDelta = new Vector2(22, 18);

            targetPreviewSlot = ItemSlotView.Create("DstPreview", pairBox.transform, theme, 60f, 50f);
            targetPreviewSlot.button.onClick.AddListener(() => { targetInstanceId = 0; Refresh(); });
            var dstLabel = ArenaUiStyle.CreateText("DstLbl", pairBox.transform, theme, "Đích\n(nhận)", 11.5f, ArenaUiStyle.TextGreen, TextAlignmentOptions.Left, bold: true);
            dstLabel.rectTransform.sizeDelta = new Vector2(54, 48);

            var infoBox = ArenaUiStyle.CreateSlicedImage("InfoBox", rightCol, theme.hudSubpanel, 1.0f);
            infoBox.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var ibVlg = infoBox.gameObject.AddComponent<VerticalLayoutGroup>();
            ibVlg.padding = new RectOffset(12, 12, 10, 10);
            ibVlg.spacing = 8;
            ibVlg.childControlWidth = true;
            ibVlg.childControlHeight = true;
            ibVlg.childForceExpandHeight = false;

            summaryText = ArenaUiStyle.CreateTextScroller("TransferSummary", infoBox.transform, theme, ArenaUiStyle.TextLight, out summaryScroll);
            summaryText.lineSpacing = 2.5f;
            var sumLe = summaryScroll.gameObject.AddComponent<LayoutElement>();
            sumLe.flexibleHeight = 1f;
            sumLe.minHeight = 120f;

            var costRow = ArenaUiStyle.CreateRect("CostIcons", infoBox.transform).gameObject;
            var crLe = costRow.AddComponent<LayoutElement>(); crLe.minHeight = 22f; crLe.preferredHeight = 22f; crLe.flexibleHeight = 0f;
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
            costGoldText = ArenaUiStyle.CreateText("CostGoldText", costGoldGroup, theme, "", 13f, ArenaUiStyle.TextGold, TextAlignmentOptions.MidlineLeft, bold: true);
            costGoldText.gameObject.AddComponent<LayoutElement>().minHeight = 20;

            var costStoneGroup = ArenaUiStyle.CreateRect("CostStoneGroup", costRow.transform);
            var csgHlg = costStoneGroup.gameObject.AddComponent<HorizontalLayoutGroup>();
            csgHlg.spacing = 4; csgHlg.childAlignment = TextAnchor.MiddleLeft;
            csgHlg.childControlWidth = true; csgHlg.childControlHeight = true;
            csgHlg.childForceExpandWidth = false; csgHlg.childForceExpandHeight = false;
            costStoneIcon = ArenaUiStyle.CreateRect("CostStoneIcon", costStoneGroup).gameObject.AddComponent<Image>();
            costStoneIcon.preserveAspect = true; costStoneIcon.raycastTarget = false;
            var csLe = costStoneIcon.gameObject.AddComponent<LayoutElement>(); csLe.minWidth = csLe.preferredWidth = 16; csLe.minHeight = csLe.preferredHeight = 16;
            costStoneText = ArenaUiStyle.CreateText("CostStoneText", costStoneGroup, theme, "", 13f, ArenaUiStyle.TextLight, TextAlignmentOptions.MidlineLeft, bold: true);
            costStoneText.gameObject.AddComponent<LayoutElement>().minHeight = 20;

            var commands = ArenaUiStyle.CreateWindowCommands(bg.rectTransform);
            confirmBtn = ArenaUiStyle.CreateWindowCommand("ConfirmTransfer", commands, theme, "Chuyển cấp [1]", 168f, false, OnConfirm);
            var backButton = ArenaUiStyle.CreateWindowCommand("CloseWindow", commands, theme, BackLabel, 122f, true, Back);
            backLabel = backButton.GetComponentInChildren<TMP_Text>();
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
                if (def != null && def.IsEquipment) gearItems.Add(inst);
            }

            var srcInst = sourceInstanceId > 0 ? bag.FindByInstanceId(sourceInstanceId) : null;
            var dstInst = targetInstanceId > 0 ? bag.FindByInstanceId(targetInstanceId) : null;
            if (srcInst == null) { sourceInstanceId = targetInstanceId = 0; dstInst = null; }
            if (dstInst == null) targetInstanceId = 0;

            var srcDef = srcInst != null ? catalog.Get(srcInst.templateId) : null;
            var dstDef = dstInst != null ? catalog.Get(dstInst.templateId) : null;

            bool awaitSource = srcInst == null;
            bool awaitTarget = srcInst != null && dstInst == null;
            if (srcInst != null) sourcePreviewSlot.BindInstance(Theme, srcInst, srcDef, false);
            else sourcePreviewSlot.BindEmpty(awaitSource);

            if (dstInst != null) targetPreviewSlot.BindInstance(Theme, dstInst, dstDef, false);
            else targetPreviewSlot.BindEmpty(awaitTarget);

            for (int i = 0; i < gearSlots.Count; i++)
            {
                var slot = gearSlots[i];
                if (i < gearItems.Count)
                {
                    slot.gameObject.SetActive(true);
                    var inst = gearItems[i];
                    var def = catalog.Get(inst.templateId);
                    bool sel = inst.instanceId == sourceInstanceId || inst.instanceId == targetInstanceId;
                    slot.BindInstance(Theme, inst, def, sel, unavailable: !(def != null && def.canTransfer));
                }
                else
                {
                    slot.gameObject.SetActive(i < 24);
                    slot.BindEmpty(false);
                }
            }

            int lv = Online?.level ?? (combat != null ? combat.PlayerLevel : 1);
            int cls = Online?.playerClass ?? (combat != null ? combat.PlayerClass : 0);

            if (srcInst != null && dstInst != null)
            {
                bool valid = EnhancementRules.ValidateTransfer(
                    srcInst, srcDef, dstInst, dstDef, lv, cls,
                    out int goldCost, out int stoneCost, out int nextEnh, out string reason);
                confirmBtn.interactable = valid;
                if (valid)
                {
                    var cur = EquipmentStatEvaluator.EvaluateItem(dstDef, dstInst.rarity, dstInst.enhanceLevel);
                    var next = EquipmentStatEvaluator.EvaluateItem(dstDef, dstInst.rarity, nextEnh);
                    var lines = new List<string>
                    {
                        $"<b><color=#ffe3a2>{dstDef.displayName}: +{dstInst.enhanceLevel} -> +{nextEnh}</color></b>",
                        ""
                    };
                    AppendDelta(lines, "Máu", cur.hp, next.hp, "#ff9994");
                    AppendDelta(lines, "Linh lực", cur.mp, next.mp, "#78beff");
                    AppendDelta(lines, "Tấn công", cur.atk, next.atk, "#ffbd73");
                    if (cur.atkPct > 0 || next.atkPct > 0)
                        lines.Add(next.atkPct > cur.atkPct
                            ? $"<color=#ffbd73>Tấn công: +{cur.atkPct:0.#}% -> +{next.atkPct:0.#}%</color>"
                            : $"<color=#ffbd73>Tấn công: +{cur.atkPct:0.#}%</color>");
                    AppendDelta(lines, "Phòng thủ", cur.def, next.def, "#7ee39b");
                    AppendDelta(lines, "Chính xác", cur.acc, next.acc, "#7de2e2");
                    AppendDelta(lines, "Né tránh", cur.eva, next.eva, "#7de2e2");
                    if (cur.critPct > 0 || next.critPct > 0)
                        lines.Add($"<color=#ffe07a>Chí mạng: +{cur.critPct:0.#}% -> +{next.critPct:0.#}%</color>");
                    if (dstDef.canEnhance && !cur.tinhHoa1Unlocked && next.tinhHoa1Unlocked)
                        lines.Add($"<color=#7ee39b>Mở (+4) {next.tinhHoa1Text}</color>");
                    if (dstDef.canEnhance && dstDef.tier >= 3 && !cur.tinhHoa2Unlocked && next.tinhHoa2Unlocked)
                        lines.Add($"<color=#ffe07a>Mở (+8) {next.tinhHoa2Text}</color>");
                    lines.Add("");
                    lines.Add($"<color=#b8b0a6>Nguồn tiêu hủy: {srcDef.displayName} (+{srcInst.enhanceLevel})</color>");
                    summaryText.text = string.Join("\n", lines);

                    costGoldIcon.enabled = Theme.goldIcon != null;
                    costStoneIcon.enabled = stoneCost > 0 && stoneSprite != null;
                    string gCol = gold >= goldCost ? "#FFE07A" : "#FF7366";
                    string sCol = stones >= stoneCost ? "#E6F0C2" : "#FF7366";
                    costGoldText.text = $"<color={gCol}>{goldCost:N0}</color>";
                    costStoneText.text = stoneCost > 0 ? $"<color={sCol}>{stones}/{stoneCost}</color>" : "";
                }
                else
                {
                    costGoldIcon.enabled = false;
                    costStoneIcon.enabled = false;
                    costGoldText.text = "";
                    costStoneText.text = "";
                    summaryText.text =
                        $"<color=#FF7366><b>Không thể chuyển cấp</b>\n{reason}</color>\n\n" +
                        "Cùng ô trang bị (Vũ khí cùng phái) · Cấm I -> III\n" +
                        "Cùng bậc: 800 Vàng · Tăng 1 bậc: 500 Vàng + 2 Đá";
                }
            }
            else
            {
                confirmBtn.interactable = false;
                costGoldIcon.enabled = false;
                costStoneIcon.enabled = false;
                costGoldText.text = "";
                costStoneText.text = "";
                var show = srcInst ?? dstInst;
                var showDef = show != null ? catalog.Get(show.templateId) : null;
                string head = show != null
                    ? $"<b><color=#ffe3a2>Đã chọn: {showDef.displayName} (+{show.enhanceLevel})</color></b>\n" +
                      (srcInst == null ? "Hãy chọn món Nguồn (tiêu hủy) từ lưới bên trái." : "Hãy chọn món Đích (nhận cấp) từ lưới bên trái.")
                    : "Chọn Nguồn (tiêu hủy) rồi chọn Đích (giữ món) từ lưới bên trái.";
                summaryText.text =
                    $"{head}\n\n" +
                    "Cùng ô trang bị (Vũ khí cùng phái) · Cấm I -> III\n" +
                    "Cùng bậc: 800 Vàng · Tăng 1 bậc: 500 Vàng + 2 Đá";
            }
            if (summaryScroll != null) summaryScroll.verticalNormalizedPosition = 1f;
        }

        private static void AppendDelta(List<string> lines, string label, float cur, float next, string hexColor)
        {
            if (cur <= 0 && next <= 0) return;
            int a = EvaluatedCharacterStats.RoundHalfUp(cur);
            int b = EvaluatedCharacterStats.RoundHalfUp(next);
            int d = b - a;
            lines.Add(d > 0
                ? $"<color={hexColor}>{label}: +{a} -> +{b} (+{d})</color>"
                : $"<color={hexColor}>{label}: +{a}</color>");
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
            if (Online != null)
            {
                if (confirmBtn.interactable) Online.transfer(sourceInstanceId, targetInstanceId);
                return;
            }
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
