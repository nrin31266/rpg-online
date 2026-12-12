using System;
using HuyenLo.Probes.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    public struct PlayerProfileSnapshot
    {
        public string characterName;
        public int level;
        public int playerClass;
        public int outfitIndex;
        public int headIndex;
        public bool useBow;
        public bool hasWeapon;
        public int hp;
        public int maxHp;
        public int mp;
        public int maxMp;
        public EvaluatedCharacterStats stats;
        public Func<EquipmentSlot, ItemInstance> getEquipped;

        public string PassiveSummaryText
        {
            get
            {
                if (!stats.hasPassiveLv5) return "Nội tại: Mở ở Cấp 5";
                string passiveLv13 = level >= 13 && (playerClass == 1 || playerClass == 2)
                    ? (playerClass == 1 ? ", Kiếm Ý" : ", Xuyên Dương")
                    : "";
                return $"Nội tại: {stats.passiveName}{passiveLv13}";
            }
        }
    }

    /// <summary>
    /// Shared 6-slot equipment + animated character preview + summary card
    /// used identically by Inventory Left Column and Player Inspect Modal.
    /// </summary>
    public sealed class PlayerProfileCardView
    {
        public const float DefaultColumnWidth = 280f;

        private readonly ItemSlotView[] equipSlots = new ItemSlotView[6];
        private readonly PlayerPortraitPreview portrait;
        private readonly TMP_Text summaryNameText;
        private readonly TMP_Text summaryHeaderText;
        private readonly TMP_Text summaryLeftText;
        private readonly TMP_Text summaryRightText;
        private readonly TMP_Text summaryPassiveText;

        private PlayerProfileCardView(
            ItemSlotView[] slots,
            PlayerPortraitPreview preview,
            TMP_Text nameTxt,
            TMP_Text hdrTxt,
            TMP_Text leftTxt,
            TMP_Text rightTxt,
            TMP_Text passiveTxt)
        {
            equipSlots = slots;
            portrait = preview;
            summaryNameText = nameTxt;
            summaryHeaderText = hdrTxt;
            summaryLeftText = leftTxt;
            summaryRightText = rightTxt;
            summaryPassiveText = passiveTxt;
        }

        public static PlayerProfileCardView Build(
            Transform parent,
            ArenaUiTheme theme,
            Action<EquipmentSlot> onSlotClicked = null,
            bool slotsInteractable = true)
        {
            var pane = ArenaUiStyle.CreateRect("GearPane", parent);
            ArenaUiStyle.Stretch(pane, 0f, 0f, 0f, 0f);

            var equipRow = ArenaUiStyle.CreateRect("Equip33", pane);
            equipRow.anchorMin = new Vector2(0f, 1f);
            equipRow.anchorMax = new Vector2(1f, 1f);
            equipRow.pivot = new Vector2(0.5f, 1f);
            equipRow.anchoredPosition = Vector2.zero;
            equipRow.sizeDelta = new Vector2(0f, 206f);

            var leftCol = ArenaUiStyle.CreateRect("Left3", equipRow);
            leftCol.anchorMin = new Vector2(0f, 0f);
            leftCol.anchorMax = new Vector2(0f, 1f);
            leftCol.pivot = new Vector2(0f, 0.5f);
            leftCol.anchoredPosition = Vector2.zero;
            leftCol.sizeDelta = new Vector2(66f, 0f);
            var lVlg = leftCol.gameObject.AddComponent<VerticalLayoutGroup>();
            lVlg.spacing = 2f;
            lVlg.childAlignment = TextAnchor.MiddleCenter;
            lVlg.childControlWidth = false;
            lVlg.childControlHeight = false;
            lVlg.childForceExpandWidth = false;
            lVlg.childForceExpandHeight = false;

            var rightCol = ArenaUiStyle.CreateRect("Right3", equipRow);
            rightCol.anchorMin = new Vector2(1f, 0f);
            rightCol.anchorMax = new Vector2(1f, 1f);
            rightCol.pivot = new Vector2(1f, 0.5f);
            rightCol.anchoredPosition = Vector2.zero;
            rightCol.sizeDelta = new Vector2(66f, 0f);
            var rVlg = rightCol.gameObject.AddComponent<VerticalLayoutGroup>();
            rVlg.spacing = 2f;
            rVlg.childAlignment = TextAnchor.MiddleCenter;
            rVlg.childControlWidth = false;
            rVlg.childControlHeight = false;
            rVlg.childForceExpandWidth = false;
            rVlg.childForceExpandHeight = false;

            Sprite[] glyphs =
            {
                theme != null ? theme.equipWeapon : null,
                theme != null ? theme.equipArmor : null,
                theme != null ? theme.equipRing : null,
                theme != null ? theme.equipNecklace : null,
                theme != null ? theme.equipJadeCharm : null,
                theme != null ? theme.equipSpiritSeal : null
            };
            var slots = new ItemSlotView[6];
            for (int i = 0; i < 6; i++)
            {
                int slotIdx = i;
                var slotParent = i < 3 ? leftCol : rightCol;
                var slot = ItemSlotView.Create($"EquipSlot_{i}", slotParent, theme, 66f, 54f);
                slot.Setup(theme, glyphs[i], i);
                if (onSlotClicked != null)
                    slot.button.onClick.AddListener(() => onSlotClicked((EquipmentSlot)slotIdx));
                else if (slot.button != null)
                    slot.button.interactable = slotsInteractable;
                slots[i] = slot;
            }

            var previewBox = ArenaUiStyle.CreateSlicedImage("PreviewBox", equipRow, theme != null ? theme.hudSubpanel : null, 1.0f);
            previewBox.rectTransform.anchorMin = previewBox.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            previewBox.rectTransform.sizeDelta = new Vector2(140f, 198f);
            previewBox.raycastTarget = false;
            previewBox.gameObject.AddComponent<RectMask2D>();
            var portrait = PlayerPortraitPreview.Create(previewBox.transform, 1.12f, new Vector2(0f, -72f));

            var sumBox = ArenaUiStyle.CreateSlicedImage("SummaryBox", pane, theme != null ? theme.hudSubpanel : null, 1.0f);
            ArenaUiStyle.Stretch(sumBox.rectTransform, 0f, 0f, 0f, 212f);

            var summaryName = ArenaUiStyle.CreateText("SummaryCharName", sumBox.transform, theme, "Huyền Khách", 15f,
                ArenaUiStyle.TextGold, TextAlignmentOptions.MidlineLeft, bold: true, title: true, outlined: true);
            summaryName.rectTransform.anchorMin = new Vector2(0f, 1f);
            summaryName.rectTransform.anchorMax = new Vector2(1f, 1f);
            summaryName.rectTransform.pivot = new Vector2(0.5f, 1f);
            summaryName.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            summaryName.rectTransform.sizeDelta = new Vector2(-20f, 20f);

            var summaryHeader = ArenaUiStyle.CreateText("SummaryHeader", sumBox.transform, theme, "", 12f,
                new Color(0.84f, 0.92f, 1.0f, 1f), TextAlignmentOptions.MidlineLeft, bold: true);
            summaryHeader.rectTransform.anchorMin = new Vector2(0f, 1f);
            summaryHeader.rectTransform.anchorMax = new Vector2(1f, 1f);
            summaryHeader.rectTransform.pivot = new Vector2(0.5f, 1f);
            summaryHeader.rectTransform.anchoredPosition = new Vector2(0f, -25f);
            summaryHeader.rectTransform.sizeDelta = new Vector2(-20f, 17f);

            var sumDivider = ArenaUiStyle.CreateRect("SummaryDivider", sumBox.transform).gameObject.AddComponent<Image>();
            sumDivider.color = new Color(0.75f, 0.62f, 0.36f, 0.4f);
            sumDivider.raycastTarget = false;
            sumDivider.rectTransform.anchorMin = new Vector2(0f, 1f);
            sumDivider.rectTransform.anchorMax = new Vector2(1f, 1f);
            sumDivider.rectTransform.pivot = new Vector2(0.5f, 1f);
            sumDivider.rectTransform.anchoredPosition = new Vector2(0f, -44f);
            sumDivider.rectTransform.sizeDelta = new Vector2(-20f, 1f);

            var sumCols = ArenaUiStyle.CreateRect("SummaryCols", sumBox.transform);
            ArenaUiStyle.Stretch(sumCols, 10f, 28f, 10f, 48f);
            var scHlg = sumCols.gameObject.AddComponent<HorizontalLayoutGroup>();
            scHlg.spacing = 6f;
            scHlg.childControlWidth = true;
            scHlg.childControlHeight = true;
            scHlg.childForceExpandWidth = true;
            scHlg.childForceExpandHeight = true;

            var summaryLeft = ArenaUiStyle.CreateText("StatsLeft", sumCols, theme, "", 12f, ArenaUiStyle.TextLight, TextAlignmentOptions.TopLeft);
            summaryLeft.enableAutoSizing = true; summaryLeft.fontSizeMin = 10f; summaryLeft.fontSizeMax = 12.5f;
            var summaryRight = ArenaUiStyle.CreateText("StatsRight", sumCols, theme, "", 12f, ArenaUiStyle.TextLight, TextAlignmentOptions.TopLeft);
            summaryRight.enableAutoSizing = true; summaryRight.fontSizeMin = 10f; summaryRight.fontSizeMax = 12.5f;

            var summaryPassive = ArenaUiStyle.CreateText("SummaryPassive", sumBox.transform, theme, "", 11.5f, ArenaUiStyle.TextGold, TextAlignmentOptions.BottomLeft);
            summaryPassive.enableAutoSizing = true; summaryPassive.fontSizeMin = 9.5f; summaryPassive.fontSizeMax = 12f;
            summaryPassive.rectTransform.anchorMin = new Vector2(0f, 0f);
            summaryPassive.rectTransform.anchorMax = new Vector2(1f, 0f);
            summaryPassive.rectTransform.pivot = new Vector2(0.5f, 0f);
            summaryPassive.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            summaryPassive.rectTransform.sizeDelta = new Vector2(-20f, 20f);

            return new PlayerProfileCardView(slots, portrait, summaryName, summaryHeader, summaryLeft, summaryRight, summaryPassive);
        }

        public void Bind(
            in PlayerProfileSnapshot snapshot,
            ArenaUiTheme theme,
            ArenaItemCatalog catalog,
            BambooProbeVisual previewVisual,
            EquipmentSlot? selectedSlot,
            float elapsedTime)
        {
            for (int i = 0; i < 6; i++)
            {
                var eqSlot = (EquipmentSlot)i;
                var inst = snapshot.getEquipped != null ? snapshot.getEquipped(eqSlot) : null;
                var def = inst != null && catalog != null ? catalog.Get(inst.templateId) : null;
                bool selected = selectedSlot.HasValue && selectedSlot.Value == eqSlot;
                equipSlots[i].BindInstance(theme, inst, def, selected);
            }

            portrait.Bind(previewVisual, snapshot.outfitIndex, snapshot.headIndex, snapshot.useBow, snapshot.hasWeapon, elapsedTime);

            string clsName = snapshot.playerClass == 0 ? "Tân Lữ" : snapshot.playerClass == 1 ? "Kiếm" : "Cung";
            if (summaryNameText != null)
                summaryNameText.text = string.IsNullOrEmpty(snapshot.characterName) ? "Huyền Khách" : snapshot.characterName;
            if (summaryHeaderText != null)
                summaryHeaderText.text = $"Cấp {Mathf.Max(1, snapshot.level)} · Phái {clsName}";

            var s = snapshot.stats;
            if (summaryLeftText != null)
            {
                summaryLeftText.text =
                    $"<color=#ff8580>Máu:</color> {snapshot.hp}/{snapshot.maxHp}\n" +
                    $"<color=#ffb36b>Tấn công:</color> {s.Attack}\n" +
                    $"<color=#7de2e2>Chính xác:</color> {s.Accuracy}\n" +
                    $"<color=#ffe07a>Chí mạng:</color> {s.critPct:0.#}%\n" +
                    $"Tốc chạy: {s.moveSpeedMultiplier * 100f:0.#}%";
            }
            if (summaryRightText != null)
            {
                summaryRightText.text =
                    $"<color=#70b8ff>Linh lực:</color> {snapshot.mp}/{snapshot.maxMp}\n" +
                    $"<color=#7ee39b>Phòng thủ:</color> {s.Defense}\n" +
                    $"<color=#7de2e2>Né tránh:</color> {s.Evasion}\n" +
                    $"<color=#ffb36b>ST chiêu:</color> {(s.skillDamageBonus - 1f) * 100f:+0.#;0}%";
            }
            if (summaryPassiveText != null)
                summaryPassiveText.text = snapshot.PassiveSummaryText;
        }

        public void TickPreview(float elapsedTime)
        {
            portrait?.Tick(elapsedTime);
        }
    }
}
