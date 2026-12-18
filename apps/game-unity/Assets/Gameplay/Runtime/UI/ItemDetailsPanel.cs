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
        public TMP_Text statusReasonText;
        public RectTransform actionsContainer;

        private ArenaUiTheme theme;
        private ScrollRect bodyScroll;
        private Image enhanceBgFill;
        private ItemEnhanceOrbitGraphic enhanceOrbit;

        public void Initialize(ArenaUiTheme uiTheme) => theme = uiTheme;

        public void Clear(string hint = "Chọn một ô để xem chi tiết.")
        {
            if (icon != null) icon.enabled = false;
            if (rarityFrame != null) rarityFrame.enabled = false;
            ItemEnhanceSlotVisual.Apply(enhanceBgFill, enhanceOrbit, false, 0, 0);
            if (titleText != null) { titleText.text = "Chưa chọn vật phẩm"; titleText.color = ArenaUiStyle.TextPaper; }
            if (metaText != null) metaText.text = "";
            SetBody(hint);
            if (statusReasonText != null) statusReasonText.text = "";
        }

        public void ShowInstance(
            ItemInstance inst,
            ItemDefinition def,
            int playerLevel,
            int playerClass,
            bool isEquipped = false,
            string disabledReason = "",
            int? previewNextEnhance = null,
            bool showBuyPrice = false)
        {
            if (inst == null || def == null) { Clear(); return; }
            if (icon != null) { icon.sprite = def.icon; icon.enabled = def.icon != null; }
            if (rarityFrame != null)
            {
                rarityFrame.sprite = theme != null ? theme.RarityFrame((int)inst.rarity) : null;
                rarityFrame.enabled = rarityFrame.sprite != null;
            }
            ItemEnhanceSlotVisual.Apply(enhanceBgFill, enhanceOrbit, def.IsEquipment, inst.enhanceLevel, 0);

            string enhStr = inst.enhanceLevel > 0 ? $" +{inst.enhanceLevel}" : "";
            string eqStr = isEquipped ? " [Đang mặc]" : "";
            if (titleText != null)
            {
                titleText.text = $"{def.displayName}{enhStr}{eqStr}";
                titleText.color = RarityTitleColor(inst.rarity);
            }

            string tierStr = def.tier > 0 ? $"Bậc {EnhancementRules.TierRoman(def.tier)}" : "Nhập môn";
            string slotStr = def.IsEquipment ? EquipmentStatEvaluator.SlotDisplayName(def.equipSlot) : CategoryLabel(def.category);
            string rarityStr = $" · <color={RarityPaperHex(inst.rarity)}><b>{EquipmentStatEvaluator.RarityName(inst.rarity)}</b></color>";
            string reqLv = def.requiredLevel > 1 ? $" · Cấp: {def.requiredLevel}" : "";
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
                    AppendCompareLine(lines, "Máu", cur.hp, next.hp, "#9c1b18");
                    AppendCompareLine(lines, "Linh lực", cur.mp, next.mp, "#144d8f");
                    AppendCompareLine(lines, "Tấn công", cur.atk, next.atk, "#8c3d04");
                    if (cur.atkPct > 0 || next.atkPct > 0)
                        lines.Add(next.atkPct > cur.atkPct
                            ? $"<color=#8c3d04>Tấn công: +{cur.atkPct:0.#}% -> +{next.atkPct:0.#}%</color>"
                            : $"<color=#8c3d04>Tấn công: +{cur.atkPct:0.#}%</color>");
                    AppendCompareLine(lines, "Phòng thủ", cur.def, next.def, "#165928");
                    AppendCompareLine(lines, "Chính xác", cur.acc, next.acc, "#115252");
                    AppendCompareLine(lines, "Né tránh", cur.eva, next.eva, "#115252");
                    if (cur.critPct > 0 || next.critPct > 0)
                        lines.Add($"<color=#734700>Chí mạng: +{cur.critPct:0.#}% -> +{next.critPct:0.#}%</color>");
                    if (cur.moveSpeedPct > 0)
                        lines.Add($"<color=#115252>Tốc chạy: +{cur.moveSpeedPct:0.#}%</color>");
                    AddTinhHoaDetails(lines, next, def);
                }
                else
                {
                    if (cur.hp > 0) lines.Add($"<color=#9c1b18>Máu: {ArenaUiStyle.FormatSigned(cur.hp)}</color>");
                    if (cur.mp > 0) lines.Add($"<color=#144d8f>Linh lực: {ArenaUiStyle.FormatSigned(cur.mp)}</color>");
                    if (cur.atk > 0) lines.Add($"<color=#8c3d04>Tấn công: {ArenaUiStyle.FormatSigned(cur.atk)}</color>");
                    if (cur.atkPct > 0) lines.Add($"<color=#8c3d04>Tấn công: +{cur.atkPct:0.#}%</color>");
                    if (cur.def > 0) lines.Add($"<color=#165928>Phòng thủ: {ArenaUiStyle.FormatSigned(cur.def)}</color>");
                    if (cur.acc > 0) lines.Add($"<color=#115252>Chính xác: {ArenaUiStyle.FormatSigned(cur.acc)}</color>");
                    if (cur.eva > 0) lines.Add($"<color=#115252>Né tránh: {ArenaUiStyle.FormatSigned(cur.eva)}</color>");
                    if (cur.critPct > 0) lines.Add($"<color=#734700>Chí mạng: +{cur.critPct:0.#}%</color>");
                    if (cur.moveSpeedPct > 0) lines.Add($"<color=#115252>Tốc chạy: +{cur.moveSpeedPct:0.#}%</color>");
                    AddTinhHoaDetails(lines, cur, def);
                }
            }

            if (!string.IsNullOrEmpty(def.description))
            {
                if (lines.Count > 0) lines.Add("");
                lines.Add($"<i><color=#4a3b2e>{def.description}</color></i>");
            }
            if (inst.binding != ItemBinding.None) lines.Add("<color=#7a1c1c>Ràng buộc nhiệm vụ (không bán/chuyển giao)</color>");
            if (showBuyPrice && def.buyPrice > 0)
            {
                string openNote = def.priceStatus == PriceStatus.ProbeOpenEstimate ? " (Giá thử)" : "";
                lines.Add($"<color=#6e4800>Giá mua: {def.buyPrice:N0} Vàng{openNote}</color>");
            }
            else if (def.canSell && def.sellPriceCommon > 0)
            {
                int sellVal = EquipmentStatEvaluator.ComputeSellPrice(def, inst.rarity);
                string openNote = def.priceStatus == PriceStatus.ProbeOpenEstimate ? " (Giá thử)" : "";
                lines.Add($"<color=#6e4800>Giá bán: {sellVal:N0} Vàng{openNote}</color>");
            }
            else
            {
                lines.Add("<color=#594c40>Không thể bán</color>");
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
            var fake = new ItemInstance { templateId = def.id, quantity = 1, rarity = def.IsEquipment ? ItemRarity.Common : def.defaultRarity, enhanceLevel = 0 };
            ShowInstance(fake, def, playerLevel, playerClass, false, disabledReason, null, showBuyPrice: true);
        }

        public void ShowCustomDetails(Sprite customIcon, string title, string meta, string body, string statusReason = "")
        {
            if (icon != null) { icon.sprite = customIcon; icon.enabled = customIcon != null; }
            if (rarityFrame != null) rarityFrame.enabled = false;
            ItemEnhanceSlotVisual.Apply(enhanceBgFill, enhanceOrbit, false, 0, 0);
            if (titleText != null) { titleText.text = title ?? ""; titleText.color = ArenaUiStyle.TextPaper; }
            if (metaText != null) metaText.text = meta ?? "";
            SetBody(body ?? "");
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

        // Compact, dark-background variant for the narrow column beside the bag.
        // Compare item contributions, never the character's derived combat totals.
        public static string CompactEquipment(ItemDefinition def, ItemRarity rarity, int enhancement,
            EvaluatedItemStats? worn, bool equipped, int level, int playerClass)
        {
            var cur = EquipmentStatEvaluator.EvaluateItem(def, rarity, enhancement);
            var old = worn.GetValueOrDefault();
            var tier = def.tier > 0 ? $"Bậc {EnhancementRules.TierRoman(def.tier)}" : "Nhập môn";
            string status = equipped ? "Đang mặc" : worn.HasValue ? "So với đang mặc" : "";
            if (level < def.requiredLevel) status = "<color=#FF9985>Thiếu cấp</color>";
            else if (!EnhancementRules.MatchesClass(def.classGate, playerClass))
                status = "<color=#FF9985>Khác phái</color>";
            var heading = $"{EquipmentStatEvaluator.RarityName(rarity)} · {tier} · Cấp {def.requiredLevel}";
            var lines = new List<string> { status == "" ? heading : $"{heading} · {status}" };
            var stats = new List<string>();
            void Stat(string label, float value, float previous, string unit = "")
            {
                if (value == 0 && previous == 0) return;
                string entry = $"{label} {value:0.#}{unit}";
                float delta = value - previous;
                if (worn.HasValue && Mathf.Abs(delta) >= .05f)
                {
                    string tint = delta > 0 ? "#80F99C" : "#FF9985";
                    entry += $" <color={tint}>({delta:+0.#;-0.#}{unit})</color>";
                }
                stats.Add(entry);
            }
            Stat("HP", cur.hp, old.hp);
            Stat("MP", cur.mp, old.mp);
            Stat("Công", cur.atk, old.atk);
            Stat("Công", cur.atkPct, old.atkPct, "%");
            Stat("Thủ", cur.def, old.def);
            Stat("Chính xác", cur.acc, old.acc);
            Stat("Né tránh", cur.eva, old.eva);
            Stat("Chí mạng", cur.critPct, old.critPct, "%");
            Stat("Tốc chạy", cur.moveSpeedPct, old.moveSpeedPct, "%");
            for (int i = 0; i < stats.Count; i += 2)
                lines.Add(i + 1 < stats.Count ? $"{stats[i]}      {stats[i + 1]}" : stats[i]);
            void Bonus(int at, bool active, string bonus)
            {
                string state = active ? "<color=#FFDA80>Đã mở" : "<color=#C9BED5>Khóa";
                lines.Add($"{state} +{at} · {bonus}</color>");
            }
            if (def.canEnhance)
            {
                Bonus(4, cur.tinhHoa1Unlocked, cur.tinhHoa1Text);
                if (def.tier >= 3) Bonus(8, cur.tinhHoa2Unlocked, cur.tinhHoa2Text);
            }
            if (!string.IsNullOrEmpty(def.description)) lines.Add(def.description);
            return string.Join("\n", lines);
        }

        private static void AddTinhHoaDetails(List<string> lines, EvaluatedItemStats stats, ItemDefinition def)
        {
            if (def == null || !def.canEnhance) return;
            lines.Add(stats.tinhHoa1Unlocked
                ? $"<color=#146326><b>Thuộc tính ẩn (+4): {stats.tinhHoa1Text}</b></color>"
                : $"<color=#7a7066>Thuộc tính ẩn (+4): {stats.tinhHoa1Text}</color>");
            if (def.tier >= 3)
            {
                lines.Add(stats.tinhHoa2Unlocked
                    ? $"<color=#8a4b00><b>Thuộc tính ẩn (+8): {stats.tinhHoa2Text}</b></color>"
                    : $"<color=#7a7066>Thuộc tính ẩn (+8): {stats.tinhHoa2Text}</color>");
            }
        }

        private static void AppendCompareLine(List<string> lines, string label, float cur, float next, string hexColor)
        {
            if (cur <= 0 && next <= 0) return;
            int a = EvaluatedCharacterStats.RoundHalfUp(cur);
            int b = EvaluatedCharacterStats.RoundHalfUp(next);
            int delta = b - a;
            lines.Add(delta > 0
                ? $"<color={hexColor}>{label}: +{a} -> +{b} (+{delta})</color>"
                : $"<color={hexColor}>{label}: +{a}</color>");
        }

        private static string RarityPaperHex(ItemRarity rarity) => rarity switch
        {
            ItemRarity.Uncommon => "#146326",
            ItemRarity.Rare => "#124c9c",
            ItemRarity.Epic => "#741f96",
            _ => "#554c44"
        };

        private static Color RarityTitleColor(ItemRarity rarity) => rarity switch
        {
            ItemRarity.Uncommon => new Color(0.08f, 0.36f, 0.14f, 1f),
            ItemRarity.Rare => new Color(0.07f, 0.27f, 0.58f, 1f),
            ItemRarity.Epic => new Color(0.42f, 0.11f, 0.56f, 1f),
            _ => ArenaUiStyle.TextPaper
        };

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
            hlg.childForceExpandHeight = false;

            var iconBox = ArenaUiStyle.CreateSlicedImage("IconBox", header, theme != null ? theme.slotItem : null, 1f);
            iconBox.rectTransform.sizeDelta = new Vector2(68, 68);
            var ibLe = iconBox.gameObject.AddComponent<LayoutElement>();
            ibLe.minWidth = 68; ibLe.preferredWidth = 68;
            ibLe.minHeight = 68; ibLe.preferredHeight = 68;
            ItemEnhanceSlotVisual.CreateBackdropLayers(iconBox.transform, 4f, out var enhBgFill);
            var iconImg = ArenaUiStyle.CreateRect("Icon", iconBox.transform).gameObject.AddComponent<Image>();
            iconImg.rectTransform.sizeDelta = new Vector2(48, 48); // Exact 1:1 48px pixel icon inside rim
            iconImg.preserveAspect = true;
            var rarityImg = ArenaUiStyle.CreateRect("Rarity", iconBox.transform).gameObject.AddComponent<Image>();
            ArenaUiStyle.Stretch(rarityImg.rectTransform);
            var enhOrbit = ItemEnhanceSlotVisual.CreateOrbitLayer(iconBox.transform, 2f);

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
            tVlg.childForceExpandHeight = false;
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
            divider.preserveAspect = false;
            divider.rectTransform.sizeDelta = new Vector2(0, 14);
            var divLe = divider.gameObject.AddComponent<LayoutElement>();
            divLe.minHeight = 14; divLe.preferredHeight = 14; divLe.flexibleHeight = 0f;

            // Scrollable body so long descriptions / stats never collide with bottom frame
            var bodyTxt = ArenaUiStyle.CreateTextScroller("BodyScroll", panelImg.transform, theme, ArenaUiStyle.TextPaper, out var bodySr);
            bodyTxt.lineSpacing = 1.5f;
            var bodyLe = bodySr.gameObject.AddComponent<LayoutElement>();
            bodyLe.flexibleHeight = 1f;
            bodyLe.minHeight = 56f;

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
            panel.statusReasonText = reasonTxt;
            panel.actionsContainer = actions;
            panel.enhanceBgFill = enhBgFill;
            panel.enhanceOrbit = enhOrbit;
            panel.Initialize(theme);
            panel.Clear();
            return panel;
        }
    }
}
