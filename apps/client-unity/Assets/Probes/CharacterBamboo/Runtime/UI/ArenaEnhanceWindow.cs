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
        private bool built;
        private TMP_Text backLabel;

        private TMP_Text goldText;
        private TMP_Text stoneCountText;
        private readonly List<ItemSlotView> gearSlots = new List<ItemSlotView>();
        private readonly List<ItemInstance> gearItems = new List<ItemInstance>();
        private ItemDetailsPanel detailsPanel;
        private TMP_Text stepInfoText;
        private Button enhanceBtn;
        private TMP_Text enhanceBtnLabel;

        private long selectedInstanceId;
        private Image resultSpark;
        private Color sparkColor;
        private float sparkStartedAt;

        private void Update()
        {
            if (resultSpark == null || !resultSpark.enabled) return;
            float progress = (Time.unscaledTime - sparkStartedAt) / 0.7f;
            if (progress >= 1f)
            {
                resultSpark.enabled = false;
                return;
            }
            float rise = Mathf.SmoothStep(0f, 1f, progress);
            resultSpark.rectTransform.anchoredPosition = new Vector2(0f, 6f + 18f * rise);
            resultSpark.rectTransform.localScale = Vector3.one * (0.64f + 0.60f * Mathf.Sin(progress * Mathf.PI));
            var color = sparkColor;
            color.a = 1f - rise;
            resultSpark.color = color;
        }

        private void OnDisable()
        {
            if (resultSpark != null) resultSpark.enabled = false;
        }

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
            topHlg.spacing = 10;
            topHlg.childAlignment = TextAnchor.MiddleLeft;
            topHlg.childControlWidth = false;
            topHlg.childControlHeight = false;

            ArenaUiStyle.CreateButton("OpenTransfer", topBar, theme, "Chuyển giao", 124, 28, 13f, () => router.OpenTransfer());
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

            var scrollBg = ArenaUiStyle.CreateSlicedImage("GridBg", body, theme.hudSubpanel, 1.0f);
            scrollBg.rectTransform.sizeDelta = new Vector2(396, 0);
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
                var slot = ItemSlotView.Create($"EnhSlot_{i}", content, theme, 54f, 40f);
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
            costBox.rectTransform.sizeDelta = new Vector2(312, 66);
            var cbLe = costBox.gameObject.AddComponent<LayoutElement>(); cbLe.minHeight = 66; cbLe.preferredHeight = 66;
            stepInfoText = ArenaUiStyle.CreateText("StepInfo", costBox.transform, theme, "", 12f, ArenaUiStyle.TextLight, TextAlignmentOptions.TopLeft);
            stepInfoText.enableAutoSizing = true; stepInfoText.fontSizeMin = 10f; stepInfoText.fontSizeMax = 12.5f;
            ArenaUiStyle.Stretch(stepInfoText.rectTransform, 10, 8, 10, 8);

            var commands = ArenaUiStyle.CreateWindowCommands(bg.rectTransform);
            enhanceBtn = ArenaUiStyle.CreateWindowCommand("ConfirmEnhance", commands, theme, "Cường hóa", 176f, false, OnConfirmEnhance);
            var backButton = ArenaUiStyle.CreateWindowCommand("CloseWindow", commands, theme, router.BackCommandLabel, 122f, true, router.Back);
            backLabel = backButton.GetComponentInChildren<TMP_Text>();
            var enhLe = enhanceBtn.gameObject.AddComponent<LayoutElement>(); enhLe.minHeight = 36; enhLe.preferredHeight = 36;
            enhanceBtnLabel = enhanceBtn.GetComponentInChildren<TMP_Text>();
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
                    var def = econ.Catalog.Get(inst.templateId);
                    bool canEnh = def != null && def.canEnhance;
                    bool isSel = inst.instanceId == selectedInstanceId;
                    slot.BindInstance(router.Theme, inst, def, isSel, unavailable: !canEnh);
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
                var firstDef = econ.Catalog.Get(selectedInst.templateId);
                gearSlots[0].BindInstance(router.Theme, selectedInst, firstDef, true, unavailable: !(firstDef != null && firstDef.canEnhance));
            }

            if (selectedInst == null)
            {
                detailsPanel.Clear("Chưa có trang bị trong hành trang.\nHãy mua từ Bách Luyện, tháo món đang mặc hoặc cấp qua F3.");
                stepInfoText.text = "Trần bậc: I (+4) · II (+6) · III (+8)\nMốc Tinh Hoa I (+4) · Tinh Hoa II (Bậc III +8)";
                enhanceBtnLabel.text = "Cường hóa";
                return;
            }

            var selDef = econ.Catalog.Get(selectedInst.templateId);
            int pLv = combat != null ? combat.PlayerLevel : 1;
            int pCls = combat != null ? combat.PlayerClass : 0;

            if (EnhancementRules.TryGetNextStepCost(selDef, selectedInst.enhanceLevel, out var cost, out string reason))
            {
                detailsPanel.ShowInstance(selectedInst, selDef, pLv, pCls, false, "", cost.targetLevel);
                string goldColor = econ.Gold >= cost.goldCost ? "#E6F0C2" : "#FF7366";
                string stoneColor = stones >= cost.stoneCost ? "#E6F0C2" : "#FF7366";
                int cap = EnhancementRules.MaxEnhanceLevelForTier(selDef.tier);
                stepInfoText.text =
                    $"Mục tiêu: +{cost.targetLevel} (Trần Bậc {EnhancementRules.TierRoman(selDef.tier)}: +{cap}) · Tỷ lệ: {cost.successRatePct}%\n" +
                    $"Chi phí: <color={goldColor}>{cost.goldCost:N0} Vàng</color> · <color={stoneColor}>{stones}/{cost.stoneCost} Huyền Tinh Thạch</color>\n" +
                    "Lưu ý: Thất bại vẫn tiêu phí và giữ nguyên cấp.";
                enhanceBtnLabel.text = $"Cường hóa +{cost.targetLevel}";
            }
            else
            {
                detailsPanel.ShowInstance(selectedInst, selDef, pLv, pCls, false, reason, null);
                stepInfoText.text = $"{reason}\nTrần bậc: I (+4) · II (+6) · III (+8)";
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
            if (selectedInstanceId <= 0)
            {
                router.ShowToast(ActionResult.Fail("Chưa chọn trang bị trong hành trang"));
                return;
            }
            var economy = router.Economy;
            long balance = economy.Gold;
            var res = economy.TryEnhance(selectedInstanceId);
            router.ShowToast(res);
            if (economy.Gold == balance) return;

            int index = gearItems.FindIndex(item => item.instanceId == selectedInstanceId);
            if (index < 0) return;
            if (resultSpark == null)
            {
                resultSpark = ArenaUiStyle.CreateRect("EnhanceResult", gearSlots[index].transform).gameObject.AddComponent<Image>();
                resultSpark.rectTransform.sizeDelta = new Vector2(42f, 42f);
                resultSpark.raycastTarget = false;
                resultSpark.preserveAspect = true;
            }
            resultSpark.rectTransform.SetParent(gearSlots[index].transform, false);
            resultSpark.rectTransform.SetAsLastSibling();
            resultSpark.sprite = res.ok ? router.Theme.enhanceSpark ?? router.Theme.enhanceStarOn : router.Theme.cross;
            sparkColor = res.ok ? Color.white : new Color(1f, 0.53f, 0.44f);
            sparkStartedAt = Time.unscaledTime;
            resultSpark.enabled = true;
            Update();
        }

        public void ConfirmFromSlot(ItemSlotView slot)
        {
            if (slot.BoundInstanceId == 0) return;
            slot.button.onClick.Invoke();
            OnConfirmEnhance();
        }
    }
}
