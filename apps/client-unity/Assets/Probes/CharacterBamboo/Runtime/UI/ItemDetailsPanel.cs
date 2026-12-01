using System.Collections.Generic;
using HuyenLo.Probes.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    public sealed class ItemDetailsPanel : MonoBehaviour
    {
        public Image icon;
        public Image rarityFrame;
        public TMP_Text titleText;
        public TMP_Text metaText;
        public TMP_Text bodyText;
        public Image star1;
        public Image star2;
        public TMP_Text tinhHoaText;
        public TMP_Text statusReasonText;
        public RectTransform actionsContainer;

        private ArenaUiTheme theme;
        private ScrollRect bodyScroll;
        private Image enhanceBgFill;
        private Image enhanceMedallion;
        private ItemEnhanceOrbitGraphic enhanceOrbit;

        public void Initialize(ArenaUiTheme uiTheme) => theme = uiTheme;

        public void Clear(string hint = "Chọn một ô để xem chi tiết.")
        {
            if (icon != null) icon.enabled = false;
            if (rarityFrame != null) rarityFrame.enabled = false;
            ItemEnhanceSlotVisual.Apply(enhanceBgFill, enhanceMedallion, enhanceOrbit, false, 0, 0);
            if (titleText != null) titleText.text = "Chưa chọn vật phẩm";
            if (metaText != null) metaText.text = "";
            SetBody(hint);
            if (star1 != null) star1.enabled = false;
            if (star2 != null) star2.enabled = false;
            if (tinhHoaText != null) tinhHoaText.text = "";
            if (statusReasonText != null) statusReasonText.text = "";
        }

        public void ShowInstance(
            ItemInstance inst,
            ItemDefinition def,
            int playerLevel,
            int playerClass,
            bool isEquipped = false,
            string disabledReason = "",
            int? previewNextEnhance = null)
        {
            if (inst == null || def == null) { Clear(); return; }
            if (icon != null) { icon.sprite = def.icon; icon.enabled = def.icon != null; }
            if (rarityFrame != null)
            {
                rarityFrame.sprite = theme != null ? theme.RarityFrame((int)inst.rarity) : null;
                rarityFrame.enabled = def.IsEquipment && rarityFrame.sprite != null;
            }
            ItemEnhanceSlotVisual.Apply(enhanceBgFill, enhanceMedallion, enhanceOrbit, def.IsEquipment, inst.enhanceLevel, 0);

            string enhStr = inst.enhanceLevel > 0 ? $" +{inst.enhanceLevel}" : "";
            string eqStr = isEquipped ? " [Đang mặc]" : "";
            if (titleText != null)
                titleText.text = $"{def.displayName}{enhStr}{eqStr}";

            string tierStr = def.tier > 0 ? $"Bậc {EnhancementRules.TierRoman(def.tier)}" : "Nhập môn";
            string slotStr = def.IsEquipment ? EquipmentStatEvaluator.SlotDisplayName(def.equipSlot) : CategoryLabel(def.category);
            string rarityStr = def.IsEquipment ? $" · {EquipmentStatEvaluator.RarityName(inst.rarity)}" : "";
            string reqLv = def.requiredLevel > 1 ? $" · Yêu cầu Lv.{def.requiredLevel}" : "";
            if (metaText != null)
                metaText.text = $"{slotStr} · {tierStr}{rarityStr}{reqLv}";

            var lines = new List<string>();
            if (def.IsEquipment)
            {
                var cur = EquipmentStatEvaluator.EvaluateItem(def, inst.rarity, inst.enhanceLevel);
                if (previewNextEnhance is int nextEnh && nextEnh != inst.enhanceLevel)
                {
                    var next = EquipmentStatEvaluator.EvaluateItem(def, inst.rarity, nextEnh);
                    lines.Add($"<b>Cường hóa: +{inst.enhanceLevel} -> +{nextEnh}</b>");
                    AppendCompareLine(lines, "Máu tối đa", cur.hp, next.hp, "#9c1b18");
                    AppendCompareLine(lines, "Linh lực tối đa", cur.mp, next.mp, "#144d8f");
                    AppendCompareLine(lines, "Công kích", cur.atk, next.atk, "#8c3d04");
                    AppendCompareLine(lines, "Phòng thủ", cur.def, next.def, "#165928");
                    AppendCompareLine(lines, "Chính xác", cur.acc, next.acc, "#115252");
                    AppendCompareLine(lines, "Né tránh", cur.eva, next.eva, "#115252");
                    if (cur.critPct > 0 || next.critPct > 0)
                        lines.Add($"• <color=#734700>Chí mạng: +{cur.critPct:0.#}% -> +{next.critPct:0.#}%</color>");
                    if (cur.moveSpeedPct > 0)
                        lines.Add($"• <color=#115252>Tốc chạy: +{cur.moveSpeedPct:0.#}%</color>");
                    SetTinhHoa(next);
                    AddTinhHoaDetails(lines, next);
                }
                else
                {
                    if (cur.hp > 0) lines.Add($"• <color=#9c1b18>Máu tối đa: {ArenaUiStyle.FormatSigned(cur.hp)}</color>");
                    if (cur.mp > 0) lines.Add($"• <color=#144d8f>Linh lực tối đa: {ArenaUiStyle.FormatSigned(cur.mp)}</color>");
                    if (cur.atk > 0) lines.Add($"• <color=#8c3d04>Công kích: {ArenaUiStyle.FormatSigned(cur.atk)}</color>");
                    if (cur.def > 0) lines.Add($"• <color=#165928>Phòng thủ: {ArenaUiStyle.FormatSigned(cur.def)}</color>");
                    if (cur.acc > 0) lines.Add($"• <color=#115252>Chính xác: {ArenaUiStyle.FormatSigned(cur.acc)}</color>");
                    if (cur.eva > 0) lines.Add($"• <color=#115252>Né tránh: {ArenaUiStyle.FormatSigned(cur.eva)}</color>");
                    if (cur.critPct > 0) lines.Add($"• <color=#734700>Chí mạng: +{cur.critPct:0.#}%</color>");
                    if (cur.moveSpeedPct > 0) lines.Add($"• <color=#115252>Tốc chạy: +{cur.moveSpeedPct:0.#}%</color>");
                    SetTinhHoa(cur);
                    AddTinhHoaDetails(lines, cur);
                }
            }
            else
            {
                if (star1 != null) star1.enabled = false;
                if (star2 != null) star2.enabled = false;
                if (tinhHoaText != null) tinhHoaText.text = "";
            }

            if (!string.IsNullOrEmpty(def.description))
            {
                if (lines.Count > 0) lines.Add("");
                lines.Add($"<i><color=#4a3b2e>{def.description}</color></i>");
            }
            if (inst.binding != ItemBinding.None) lines.Add("<color=#7a1c1c>• Ràng buộc nhiệm vụ (không bán/chuyển giao)</color>");
            if (def.canSell && def.sellPriceCommon > 0)
            {
                int sellVal = EquipmentStatEvaluator.ComputeSellPrice(def, inst.rarity);
                string openNote = def.priceStatus == PriceStatus.ProbeOpenEstimate ? " (Giá thử)" : "";
                lines.Add($"• <color=#6e4800>Giá bán: {sellVal:N0} Vàng{openNote}</color>");
            }
            else
            {
                lines.Add("<color=#594c40>• Không thể bán</color>");
            }
            SetBody(string.Join("\n", lines));

            string reqWarn = "";
            if (playerLevel < def.requiredLevel) reqWarn = $"Thiếu cấp (cần Lv.{def.requiredLevel})";
            else if (def.IsEquipment && def.equipSlot == EquipmentSlot.Weapon && !EnhancementRules.MatchesClass(def.classGate, playerClass))
                reqWarn = "Không hợp phái hiện tại";

            if (statusReasonText != null)
            {
                string msg = !string.IsNullOrEmpty(disabledReason) ? disabledReason : reqWarn;
                statusReasonText.text = msg;
                statusReasonText.color = ArenaUiStyle.TextPaperRed;
            }
        }

        public void ShowCatalogEntry(ItemDefinition def, int playerLevel, int playerClass, string disabledReason = "")
        {
            if (def == null) { Clear(); return; }
            var fake = new ItemInstance { templateId = def.id, quantity = 1, rarity = ItemRarity.Common, enhanceLevel = 0 };
            ShowInstance(fake, def, playerLevel, playerClass, false, disabledReason, null);
        }

        public void ShowCustomDetails(Sprite customIcon, string title, string meta, string body, string statusReason = "")
        {
            if (icon != null) { icon.sprite = customIcon; icon.enabled = customIcon != null; }
            if (rarityFrame != null) rarityFrame.enabled = false;
            ItemEnhanceSlotVisual.Apply(enhanceBgFill, enhanceMedallion, enhanceOrbit, false, 0, 0);
            if (titleText != null) titleText.text = title ?? "";
            if (metaText != null) metaText.text = meta ?? "";
            SetBody(body ?? "");
            if (star1 != null) star1.enabled = false;
            if (star2 != null) star2.enabled = false;
            if (tinhHoaText != null) tinhHoaText.text = "";
            if (statusReasonText != null)
            {
                statusReasonText.text = statusReason ?? "";
                statusReasonText.color = ArenaUiStyle.TextPaperRed;
            }
        }

        private void SetBody(string text)
        {
            if (bodyText == null || bodyText.text == text) return;
            bodyText.text = text;
            if (bodyScroll != null) bodyScroll.verticalNormalizedPosition = 1f;
        }

        private void SetTinhHoa(EvaluatedItemStats stats)
        {
            if (star1 != null && theme != null)
            {
                star1.enabled = true;
                star1.sprite = stats.tinhHoa1Unlocked ? theme.enhanceStarOn : theme.enhanceStarOff;
            }
            if (star2 != null && theme != null)
            {
                star2.enabled = true;
                star2.sprite = stats.tinhHoa2Unlocked ? theme.enhanceStarOn : theme.enhanceStarOff;
            }
            if (tinhHoaText != null)
            {
                string s1 = stats.tinhHoa1Unlocked ? "Đã mở" : "Khóa (+4)";
                string s2 = stats.tinhHoa2Unlocked ? "Đã mở" : "Khóa (Bậc III +8)";
                tinhHoaText.text = $"Tinh Hoa I · {s1}\nTinh Hoa II · {s2}";
            }
        }

        private static void AddTinhHoaDetails(List<string> lines, EvaluatedItemStats stats)
        {
            lines.Add("");
            lines.Add($"<b>Tinh Hoa I</b> · {stats.tinhHoa1Text}");
            lines.Add($"<b>Tinh Hoa II</b> · {stats.tinhHoa2Text}");
        }

        private static void AppendCompareLine(List<string> lines, string label, float cur, float next, string hexColor)
        {
            if (cur <= 0 && next <= 0) return;
            int a = EvaluatedCharacterStats.RoundHalfUp(cur);
            int b = EvaluatedCharacterStats.RoundHalfUp(next);
            int delta = b - a;
            lines.Add(delta > 0
                ? $"• <color={hexColor}>{label}: {a} -> {b} (+{delta})</color>"
                : $"• <color={hexColor}>{label}: {a}</color>");
        }

        private static string CategoryLabel(ItemCategory c) => c switch
        {
            ItemCategory.Food => "Thức ăn",
            ItemCategory.HpPotion => "Bình Máu",
            ItemCategory.MpPotion => "Bình Linh lực",
            ItemCategory.Utility => "Phù tiện ích",
            ItemCategory.EnhanceStone => "Đá cường hóa",
            ItemCategory.Material => "Vật liệu",
            ItemCategory.GoldIngot => "Kim Nguyên Bảo",
            ItemCategory.SkillManual => "Bí kíp",
            ItemCategory.QuestItem => "Nhiệm vụ",
            _ => c.ToString()
        };

        public static ItemDetailsPanel Create(string name, Transform parent, ArenaUiTheme theme)
        {
            var panelImg = ArenaUiStyle.CreateSlicedImage(name, parent, theme != null ? theme.tooltip : null, 1.0f);
            var vlg = panelImg.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(12, 12, 10, 10);
            vlg.spacing = 4;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var header = ArenaUiStyle.CreateRect("Header", panelImg.transform);
            header.sizeDelta = new Vector2(0, 68);
            var hdrLe = header.gameObject.AddComponent<LayoutElement>();
            hdrLe.minHeight = 68; hdrLe.preferredHeight = 68;
            var hlg = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;

            var iconBox = ArenaUiStyle.CreateSlicedImage("IconBox", header, theme != null ? theme.slotItem : null, 1f);
            iconBox.rectTransform.sizeDelta = new Vector2(68, 68);
            var ibLe = iconBox.gameObject.AddComponent<LayoutElement>();
            ibLe.minWidth = 68; ibLe.preferredWidth = 68;
            ibLe.minHeight = 68; ibLe.preferredHeight = 68;
            ItemEnhanceSlotVisual.CreateBackdropLayers(iconBox.transform, 5f, out var enhBgFill, out var enhMedallion);
            var iconImg = ArenaUiStyle.CreateRect("Icon", iconBox.transform).gameObject.AddComponent<Image>();
            iconImg.rectTransform.sizeDelta = new Vector2(48, 48); // Exact 1:1 48px pixel icon inside rim
            iconImg.preserveAspect = true;
            var rarityImg = ArenaUiStyle.CreateRect("Rarity", iconBox.transform).gameObject.AddComponent<Image>();
            ArenaUiStyle.Stretch(rarityImg.rectTransform);
            var enhOrbit = ItemEnhanceSlotVisual.CreateOrbitLayer(iconBox.transform, 4f);

            var titleCol = ArenaUiStyle.CreateRect("TitleCol", header);
            titleCol.sizeDelta = new Vector2(140, 68);
            var tcLe = titleCol.gameObject.AddComponent<LayoutElement>();
            tcLe.flexibleWidth = 1f;
            tcLe.minWidth = 110f;
            var tVlg = titleCol.gameObject.AddComponent<VerticalLayoutGroup>();
            tVlg.spacing = 2;
            tVlg.childControlWidth = true;
            tVlg.childControlHeight = false;
            tVlg.childForceExpandWidth = true;
            var titleTxt = ArenaUiStyle.CreateText("Title", titleCol, theme, "Chưa chọn", 16f, ArenaUiStyle.TextPaper, bold: true);
            titleTxt.enableAutoSizing = true;
            titleTxt.fontSizeMin = 12f; titleTxt.fontSizeMax = 16.5f;
            titleTxt.rectTransform.sizeDelta = new Vector2(0, 34);
            var metaTxt = ArenaUiStyle.CreateText("Meta", titleCol, theme, "", 12f, new Color(0.32f, 0.25f, 0.19f));
            metaTxt.enableAutoSizing = true;
            metaTxt.fontSizeMin = 10f; metaTxt.fontSizeMax = 12.5f;
            metaTxt.rectTransform.sizeDelta = new Vector2(0, 30);

            var divider = ArenaUiStyle.CreateRect("Divider", panelImg.transform).gameObject.AddComponent<Image>();
            divider.sprite = theme != null ? theme.divider : null;
            divider.preserveAspect = true;
            divider.rectTransform.sizeDelta = new Vector2(0, 14);
            var divLe = divider.gameObject.AddComponent<LayoutElement>();
            divLe.minHeight = 14; divLe.preferredHeight = 14;

            // Scrollable body so long descriptions / stats never collide with Tinh Hoa or bottom frame
            var bodyTxt = ArenaUiStyle.CreateTextScroller("BodyScroll", panelImg.transform, theme, ArenaUiStyle.TextPaper, out var bodySr);
            bodyTxt.lineSpacing = 1.5f;
            var bodyLe = bodySr.gameObject.AddComponent<LayoutElement>();
            bodyLe.flexibleHeight = 1f;
            bodyLe.minHeight = 56f;
            var thRow = ArenaUiStyle.CreateRect("TinhHoaRow", panelImg.transform);
            thRow.sizeDelta = new Vector2(0, 36);
            var thLe = thRow.gameObject.AddComponent<LayoutElement>();
            thLe.minHeight = 36; thLe.preferredHeight = 36;
            var thHlg = thRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            thHlg.spacing = 4;
            thHlg.childAlignment = TextAnchor.MiddleLeft;
            thHlg.childControlWidth = true;
            thHlg.childControlHeight = false;
            thHlg.childForceExpandWidth = false;
            var s1 = ArenaUiStyle.CreateRect("Star1", thRow).gameObject.AddComponent<Image>();
            s1.rectTransform.sizeDelta = new Vector2(16, 16);
            var s1Le = s1.gameObject.AddComponent<LayoutElement>(); s1Le.minWidth = 16; s1Le.minHeight = 16;
            var s2 = ArenaUiStyle.CreateRect("Star2", thRow).gameObject.AddComponent<Image>();
            s2.rectTransform.sizeDelta = new Vector2(16, 16);
            var s2Le = s2.gameObject.AddComponent<LayoutElement>(); s2Le.minWidth = 16; s2Le.minHeight = 16;
            var thTxt = ArenaUiStyle.CreateText("TinhHoaText", thRow, theme, "", 11.5f, ArenaUiStyle.TextPaper);
            thTxt.rectTransform.sizeDelta = new Vector2(0, 34);
            thTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var reasonTxt = ArenaUiStyle.CreateText("Reason", panelImg.transform, theme, "", 12f, ArenaUiStyle.TextPaperRed, bold: true);
            reasonTxt.rectTransform.sizeDelta = new Vector2(0, 20);
            var rsnLe = reasonTxt.gameObject.AddComponent<LayoutElement>(); rsnLe.minHeight = 20; rsnLe.preferredHeight = 20;
            reasonTxt.enableAutoSizing = true;
            reasonTxt.fontSizeMin = 10f; reasonTxt.fontSizeMax = 12.5f;

            var actions = ArenaUiStyle.CreateRect("Actions", panelImg.transform);
            actions.sizeDelta = new Vector2(0, 36);
            var actLe = actions.gameObject.AddComponent<LayoutElement>(); actLe.minHeight = 36; actLe.preferredHeight = 36;

            var panel = panelImg.gameObject.AddComponent<ItemDetailsPanel>();
            panel.bodyScroll = bodySr;
            panel.icon = iconImg;
            panel.rarityFrame = rarityImg;
            panel.titleText = titleTxt;
            panel.metaText = metaTxt;
            panel.bodyText = bodyTxt;
            panel.star1 = s1;
            panel.star2 = s2;
            panel.tinhHoaText = thTxt;
            panel.statusReasonText = reasonTxt;
            panel.actionsContainer = actions;
            panel.enhanceBgFill = enhBgFill;
            panel.enhanceMedallion = enhMedallion;
            panel.enhanceOrbit = enhOrbit;
            panel.Initialize(theme);
            panel.Clear();
            return panel;
        }
    }
}
