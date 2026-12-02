using System;
using HuyenLo.Probes.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    public static class ArenaUiStyle
    {
        public static readonly Color TextLight = new Color(0.95f, 0.92f, 0.85f, 1f);
        public static readonly Color TextMuted = new Color(0.75f, 0.70f, 0.63f, 1f);
        public static readonly Color TextGold = new Color(1.00f, 0.88f, 0.56f, 1f);
        public static readonly Color TextPaper = new Color(0.16f, 0.12f, 0.09f, 1f);
        public static readonly Color TextGreen = new Color(0.45f, 0.92f, 0.56f, 1f);
        public static readonly Color TextRed = new Color(0.98f, 0.42f, 0.38f, 1f);
        public static readonly Color TextPaperRed = new Color(0.72f, 0.14f, 0.12f, 1f);
        public static readonly Color TextPaperGreen = new Color(0.11f, 0.46f, 0.21f, 1f);

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static Image CreateSlicedImage(string name, Transform parent, Sprite sprite, float ppuMult = 1.0f)
        {
            var rect = CreateRect(name, parent);
            var img = rect.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = ppuMult;
            return img;
        }

        public static TMP_Text CreateText(
            string name, Transform parent, ArenaUiTheme theme, string text,
            float fontSize, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left,
            bool bold = false, bool title = false, bool outlined = false)
        {
            var rect = CreateRect(name, parent);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (theme != null)
            {
                var font = title && theme.titleBold != null ? theme.titleBold
                    : bold && theme.bodyBold != null ? theme.bodyBold
                    : theme.bodyMedium != null ? theme.bodyMedium : theme.bodyRegular;
                if (font != null) label.font = font;
                if (outlined)
                {
                    var mat = theme.GetOutlinedMaterial(label.font);
                    if (mat != null) label.fontSharedMaterial = mat;
                }
            }
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = align;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
        }

        public static Button CreateButton(
            string name, Transform parent, ArenaUiTheme theme, string caption,
            float width, float height, float fontSize = 14f, Action onClick = null)
        {
            var img = CreateSlicedImage(name, parent, theme != null ? theme.buttonNormal : null, 1.0f);
            img.rectTransform.sizeDelta = new Vector2(width, height);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            if (theme != null && theme.buttonHover != null)
            {
                btn.transition = Selectable.Transition.SpriteSwap;
                btn.spriteState = new SpriteState
                {
                    highlightedSprite = theme.buttonHover,
                    pressedSprite = theme.buttonPressed,
                    disabledSprite = theme.buttonDisabled
                };
            }
            var label = CreateText("Label", img.transform, theme, caption, fontSize, TextLight, TextAlignmentOptions.Center, bold: true, outlined: true);
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Max(10f, fontSize * 0.72f);
            label.fontSizeMax = fontSize;
            Stretch(label.rectTransform, 10, 4, 10, 4);
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        public static Button CreateTabButton(
            string name, Transform parent, ArenaUiTheme theme, string caption,
            float width, float height, float fontSize = 13.5f, Action onClick = null)
        {
            var img = CreateSlicedImage(name, parent, theme != null ? theme.tabIdle : null, 1.0f);
            img.rectTransform.sizeDelta = new Vector2(width, height);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.None;
            var label = CreateText("Label", img.transform, theme, caption, fontSize, TextLight, TextAlignmentOptions.Center, bold: true, outlined: true);
            label.enableAutoSizing = true;
            label.fontSizeMin = 10f;
            label.fontSizeMax = fontSize;
            Stretch(label.rectTransform, 12, 4, 12, 4);
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        public static RectTransform CreateWindowCommands(RectTransform frame)
        {
            var commands = CreateRect("WindowCommands", frame);
            commands.anchorMin = Vector2.zero;
            commands.anchorMax = new Vector2(1f, 0f);
            commands.offsetMin = new Vector2(6f, -44f);
            commands.offsetMax = new Vector2(-6f, -8f);
            return commands;
        }

        public static Button CreateWindowCommand(string name, RectTransform commands, ArenaUiTheme theme,
            string label, float width, bool right, Action click)
        {
            var button = CreateButton(name, commands, theme, label, width, 34f, 13.5f, click);
            PlaceWindowCommand((RectTransform)button.transform, right);
            return button;
        }

        public static void PlaceWindowCommand(RectTransform rect, bool right)
        {
            var corner = new Vector2(right ? 1f : 0f, 0.5f);
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = Vector2.zero;
        }

        public static void SetTabActive(Button btn, ArenaUiTheme theme, bool active)
        {
            if (btn == null || theme == null) return;
            if (btn.image != null)
            {
                btn.image.sprite = active ? theme.tabActive : theme.tabIdle;
                btn.image.type = btn.image.sprite != null && btn.image.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                btn.image.pixelsPerUnitMultiplier = 1.0f;
            }
            var lbl = btn.GetComponentInChildren<TMP_Text>();
            if (lbl != null)
            {
                lbl.color = active ? TextPaper : TextLight;
            }
        }

        public static TMP_InputField CreateInputField(
            string name, Transform parent, ArenaUiTheme theme, string placeholder,
            float width, float height, float fontSize = 14f, TMP_InputField.ContentType contentType = TMP_InputField.ContentType.Standard)
        {
            var bgSprite = theme != null && theme.hudSubpanel != null ? theme.hudSubpanel : (theme != null ? theme.buttonPressed : null);
            var bg = CreateSlicedImage(name, parent, bgSprite, 1.0f);
            bg.rectTransform.sizeDelta = new Vector2(width, height);
            var field = bg.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = bg;
            field.contentType = contentType;
            field.onFocusSelectAll = false;
            field.restoreOriginalTextOnEscape = false;

            var viewport = CreateRect("TextArea", bg.transform);
            Stretch(viewport, 10, 4, 10, 4);
            viewport.gameObject.AddComponent<RectMask2D>();

            var ph = CreateText("Placeholder", viewport, theme, placeholder, fontSize, TextMuted, TextAlignmentOptions.MidlineLeft);
            Stretch(ph.rectTransform);
            var txt = CreateText("Text", viewport, theme, "", fontSize, TextLight, TextAlignmentOptions.MidlineLeft);
            Stretch(txt.rectTransform);

            field.textViewport = viewport;
            field.placeholder = ph;
            field.textComponent = txt;
            field.onSelect.AddListener(_ =>
            {
                int end = field.text != null ? field.text.Length : 0;
                field.caretPosition = end;
                field.selectionAnchorPosition = end;
                field.selectionFocusPosition = end;
                field.stringPosition = end;
                field.selectionStringAnchorPosition = end;
                field.selectionStringFocusPosition = end;
            });
            return field;
        }

        public static TMP_Text CreateTextScroller(string name, Transform parent, ArenaUiTheme theme, Color color, out ScrollRect scroll)
        {
            var root = CreateRect(name, parent);
            var hitArea = root.gameObject.AddComponent<Image>();
            hitArea.color = Color.clear;
            root.gameObject.AddComponent<Selectable>().targetGraphic = hitArea;
            scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 20f;
            scroll.viewport = CreateRect("Viewport", root);
            Stretch(scroll.viewport);
            scroll.viewport.gameObject.AddComponent<RectMask2D>();
            var content = CreateRect("Content", scroll.viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(6, 6, 4, 4);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content;
            var text = CreateText("BodyText", content, theme, "", 13f, color);
            text.lineSpacing = 3f;
            return text;
        }

        public static void Stretch(RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static string FormatSigned(float value, string suffix = "")
        {
            int rounded = EvaluatedCharacterStats.RoundHalfUp(value);
            return (rounded >= 0 ? "+" : "") + rounded + suffix;
        }
    }
}
