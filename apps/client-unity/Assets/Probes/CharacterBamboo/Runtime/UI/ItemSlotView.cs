using HuyenLo.Probes.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    public sealed class ItemSlotView : MonoBehaviour
    {
        public Button button;
        public Image background;
        public Image icon;
        public Image emptyGlyph;
        public Image rarityFrame;
        public Image unavailableOverlay;
        public Image selectionFrame;
        public Image keyboardFocusFrame;
        public Image questBoundBadge;
        public TMP_Text quantityText;
        public TMP_Text enhanceText;
        private Image enhanceGlint;

        private void LateUpdate()
        {
            if (enhanceGlint == null || !enhanceGlint.enabled) return;
            float edge = Mathf.Repeat(Time.unscaledTime * 0.6f + SlotIndex * 0.075f, 1f) * 4f;
            Vector2 position = edge < 1f ? new Vector2(edge, 1f) :
                edge < 2f ? new Vector2(1f, 2f - edge) :
                edge < 3f ? new Vector2(3f - edge, 0f) : new Vector2(0f, edge - 3f);
            enhanceGlint.rectTransform.anchorMin = enhanceGlint.rectTransform.anchorMax =
                new Vector2(0.09f, 0.09f) + position * 0.82f;
        }

        private void ShowEnhanceGlint(ArenaUiTheme theme, bool visible)
        {
            if (visible && enhanceGlint == null && theme != null && theme.enhanceSpark != null)
            {
                enhanceGlint = ArenaUiStyle.CreateRect("EnhanceGlint", transform).gameObject.AddComponent<Image>();
                enhanceGlint.sprite = theme.enhanceSpark;
                enhanceGlint.color = new Color(1f, 0.94f, 0.79f, 0.78f);
                enhanceGlint.rectTransform.sizeDelta = new Vector2(7f, 7f);
                enhanceGlint.raycastTarget = false;
            }
            if (enhanceGlint != null) enhanceGlint.enabled = visible;
        }

        public long BoundInstanceId { get; private set; }
        public string BoundTemplateId { get; private set; }
        public int SlotIndex { get; private set; }

        public void Setup(ArenaUiTheme theme, Sprite fallbackGlyph = null, int slotIndex = -1)
        {
            SlotIndex = slotIndex;
            if (background != null && theme != null && background.sprite == null) background.sprite = theme.slotItem;
            if (emptyGlyph != null) emptyGlyph.sprite = fallbackGlyph;
            if (selectionFrame != null && theme != null) selectionFrame.sprite = theme.slotSelection;
            if (keyboardFocusFrame != null && theme != null) keyboardFocusFrame.sprite = theme.keyboardFocus;
            if (unavailableOverlay != null && theme != null) unavailableOverlay.sprite = theme.slotUnavailableOverlay;
            if (questBoundBadge != null && theme != null) questBoundBadge.sprite = theme.questBound;
        }

        public void BindEmpty(bool selected = false)
        {
            ShowEnhanceGlint(null, false);
            BoundInstanceId = 0;
            BoundTemplateId = null;
            if (icon != null) icon.enabled = false;
            if (emptyGlyph != null) emptyGlyph.enabled = emptyGlyph.sprite != null;
            if (rarityFrame != null) rarityFrame.enabled = false;
            if (unavailableOverlay != null) unavailableOverlay.enabled = false;
            if (selectionFrame != null) selectionFrame.enabled = selected;
            if (keyboardFocusFrame != null) keyboardFocusFrame.enabled = false;
            if (questBoundBadge != null) questBoundBadge.enabled = false;
            if (quantityText != null) quantityText.text = "";
            if (enhanceText != null) enhanceText.text = "";
        }

        public void BindInstance(
            ArenaUiTheme theme,
            ItemInstance inst,
            ItemDefinition def,
            bool selected,
            bool unavailable = false,
            bool keyboardFocused = false)
        {
            if (inst == null || def == null) { BindEmpty(selected); return; }
            BoundInstanceId = inst.instanceId;
            BoundTemplateId = def.id;

            if (icon != null) { icon.sprite = def.icon; icon.enabled = def.icon != null; }
            if (emptyGlyph != null) emptyGlyph.enabled = false;
            if (rarityFrame != null)
            {
                rarityFrame.sprite = theme != null ? theme.RarityFrame((int)inst.rarity) : null;
                rarityFrame.enabled = def.IsEquipment && rarityFrame.sprite != null;
            }
            if (unavailableOverlay != null) unavailableOverlay.enabled = unavailable;
            if (selectionFrame != null) selectionFrame.enabled = selected;
            if (keyboardFocusFrame != null) keyboardFocusFrame.enabled = keyboardFocused;
            if (questBoundBadge != null) questBoundBadge.enabled = inst.binding != ItemBinding.None;
            if (quantityText != null) quantityText.text = inst.quantity > 1 ? inst.quantity.ToString() : "";
            if (enhanceText != null) enhanceText.text = inst.enhanceLevel > 0 ? $"+{inst.enhanceLevel}" : "";
            ShowEnhanceGlint(theme, def.IsEquipment && inst.enhanceLevel > 0);
        }

        public void BindCatalogEntry(ArenaUiTheme theme, ItemDefinition def, bool selected, bool unavailable = false)
        {
            ShowEnhanceGlint(null, false);
            if (def == null) { BindEmpty(selected); return; }
            BoundInstanceId = 0;
            BoundTemplateId = def.id;

            if (icon != null) { icon.sprite = def.icon; icon.enabled = def.icon != null; }
            if (emptyGlyph != null) emptyGlyph.enabled = false;
            if (rarityFrame != null)
            {
                rarityFrame.sprite = theme != null ? theme.rarityCommon : null;
                rarityFrame.enabled = def.IsEquipment && rarityFrame.sprite != null;
            }
            if (unavailableOverlay != null) unavailableOverlay.enabled = unavailable;
            if (selectionFrame != null) selectionFrame.enabled = selected;
            if (keyboardFocusFrame != null) keyboardFocusFrame.enabled = false;
            if (questBoundBadge != null) questBoundBadge.enabled = false;
            if (quantityText != null) quantityText.text = "";
            if (enhanceText != null) enhanceText.text = "";
        }

        public static ItemSlotView Create(string name, Transform parent, ArenaUiTheme theme, float cellSize, float iconSize)
        {
            var root = ArenaUiStyle.CreateRect(name, parent);
            root.sizeDelta = new Vector2(cellSize, cellSize);
            var bg = root.gameObject.AddComponent<Image>();
            bg.sprite = theme != null ? theme.slotItem : null;
            bg.type = Image.Type.Simple;

            var btn = root.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;

            var glyphImg = ArenaUiStyle.CreateRect("EmptyGlyph", root).gameObject.AddComponent<Image>();
            glyphImg.rectTransform.sizeDelta = new Vector2(iconSize * 0.65f, iconSize * 0.65f);
            glyphImg.color = new Color(1f, 1f, 1f, 0.45f);
            glyphImg.raycastTarget = false;

            var iconImg = ArenaUiStyle.CreateRect("Icon", root).gameObject.AddComponent<Image>();
            iconImg.rectTransform.sizeDelta = new Vector2(iconSize, iconSize);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            Image MakeOverlay(string childName, Sprite sp)
            {
                var img = ArenaUiStyle.CreateRect(childName, root).gameObject.AddComponent<Image>();
                ArenaUiStyle.Stretch(img.rectTransform);
                img.sprite = sp;
                img.raycastTarget = false;
                return img;
            }

            var rarityImg = MakeOverlay("Rarity", theme != null ? theme.rarityCommon : null);
            var unavailImg = MakeOverlay("Unavailable", theme != null ? theme.slotUnavailableOverlay : null);
            var selImg = MakeOverlay("Selection", theme != null ? theme.slotSelection : null);
            var kbImg = MakeOverlay("KeyboardFocus", theme != null ? theme.keyboardFocus : null);

            var boundImg = ArenaUiStyle.CreateRect("QuestBound", root).gameObject.AddComponent<Image>();
            boundImg.rectTransform.anchorMin = new Vector2(1, 1);
            boundImg.rectTransform.anchorMax = new Vector2(1, 1);
            boundImg.rectTransform.pivot = new Vector2(1, 1);
            boundImg.rectTransform.anchoredPosition = new Vector2(-5, -5);
            boundImg.rectTransform.sizeDelta = new Vector2(14, 14);
            boundImg.sprite = theme != null ? theme.questBound : null;
            boundImg.raycastTarget = false;

            var enhTxt = ArenaUiStyle.CreateText("Enhance", root, theme, "", 11.5f, ArenaUiStyle.TextGold, TextAlignmentOptions.TopLeft, bold: true, outlined: true);
            ArenaUiStyle.Stretch(enhTxt.rectTransform, 6, 5, 5, 5);

            var qtyTxt = ArenaUiStyle.CreateText("Qty", root, theme, "", 11.5f, Color.white, TextAlignmentOptions.BottomRight, bold: true, outlined: true);
            ArenaUiStyle.Stretch(qtyTxt.rectTransform, 5, 5, 6, 5);

            var view = root.gameObject.AddComponent<ItemSlotView>();
            view.button = btn;
            view.background = bg;
            view.icon = iconImg;
            view.emptyGlyph = glyphImg;
            view.rarityFrame = rarityImg;
            view.unavailableOverlay = unavailImg;
            view.selectionFrame = selImg;
            view.keyboardFocusFrame = kbImg;
            view.questBoundBadge = boundImg;
            view.enhanceText = enhTxt;
            view.quantityText = qtyTxt;
            view.Setup(theme);
            return view;
        }
    }
}
