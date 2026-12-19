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
        public static readonly Color TextMuted = new Color(0.84f, 0.80f, 0.72f, 1f);
        public static readonly Color TextGold = new Color(1.00f, 0.88f, 0.56f, 1f);
        public static readonly Color TextPaper = new Color(0.16f, 0.12f, 0.09f, 1f);
        public static readonly Color TextGreen = new Color(0.45f, 0.92f, 0.56f, 1f);
        public static readonly Color TextRed = new Color(0.98f, 0.42f, 0.38f, 1f);
        public static readonly Color TextPaperRed = new Color(0.62f, 0.09f, 0.07f, 1f);
        public static readonly Color TextPaperGreen = new Color(0.06f, 0.36f, 0.15f, 1f);

        public static void FitOnlineWindow(RectTransform frame, Vector2 viewport)
        {
            // The right stack is 364 design units at 75% HUD scale. Include its margin
            // and room for the raised banner above each window.
            if (!frame || viewport.x <= 0 || viewport.y <= 0) return;
            float rail = Mathf.Min(286f, viewport.x * .35f);
            float width = Mathf.Min(viewport.x * .73f, viewport.x - rail - 16f);
            // Command buttons extend below the frame. Keep both them and the header
            // clear of the bottom toast and the top edge, including at 115% UI scale.
            float footer = frame.Find("WindowCommands") ? 44f : 0f;
            const float header = 16f;
            float height = Mathf.Min(viewport.y * .8f, viewport.y - 112f);
            float scale = Mathf.Min(1f, Mathf.Min(width / frame.sizeDelta.x,
                height / (frame.sizeDelta.y + header + footer)));
            float offset = Mathf.Min(0f, (viewport.x - frame.sizeDelta.x * scale) * .5f - rail);
            frame.localScale = new Vector3(scale, scale, 1);
            frame.anchoredPosition = new Vector2(offset, (footer - header) * .5f * scale);
        }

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
                    selectedSprite = theme.buttonHover,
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
            // Keep the active/idle sprite while showing hover, press and disabled feedback.
            btn.transition = Selectable.Transition.ColorTint;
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

        private enum HighlightTone : byte { Location, PersonGold, ItemAction, DangerQuest, KeyHint }

        private static readonly (string phrase, HighlightTone tone)[] HighlightDictionary =
        {
            // Locations
            ("Vân Khê Thôn", HighlightTone.Location),
            ("Thanh Trúc Viện", HighlightTone.Location),
            ("Sương Hoa Nguyên", HighlightTone.Location),
            ("Trúc Ảnh Lâm", HighlightTone.Location),
            ("Bạch Vân Nhai", HighlightTone.Location),
            ("Xích Nham Cốc", HighlightTone.Location),
            ("Cổ Ấn Cấm Địa", HighlightTone.Location),
            ("Luận Võ Đài", HighlightTone.Location),
            ("Học Viện", HighlightTone.Location),
            ("Vân Khê", HighlightTone.Location),
            ("lò rèn", HighlightTone.Location),
            ("dược điếm", HighlightTone.Location),
            // NPCs / Classes / Gear / Skills / Gold
            ("Lâm Bá", HighlightTone.PersonGold),
            ("Mộc An", HighlightTone.PersonGold),
            ("Yên Thảo", HighlightTone.PersonGold),
            ("Bách Luyện", HighlightTone.PersonGold),
            ("Hạo Vũ", HighlightTone.PersonGold),
            ("Phong Du", HighlightTone.PersonGold),
            ("Phong Dư", HighlightTone.PersonGold),
            ("Diệp Lam", HighlightTone.PersonGold),
            ("Kiếm Phái", HighlightTone.PersonGold),
            ("Kiếm phái", HighlightTone.PersonGold),
            ("Cung Phái", HighlightTone.PersonGold),
            ("Cung phái", HighlightTone.PersonGold),
            ("Khuyết Nhận Kiếm", HighlightTone.PersonGold),
            ("Bạch Hạc Kiếm", HighlightTone.PersonGold),
            ("Trấn Ma Kiếm", HighlightTone.PersonGold),
            ("Huyền Diệm Kiếm", HighlightTone.PersonGold),
            ("Linh Vũ Cung", HighlightTone.PersonGold),
            ("Phá Vân Cung", HighlightTone.PersonGold),
            ("Tru Tà Cung", HighlightTone.PersonGold),
            ("Thanh Phong Giới", HighlightTone.PersonGold),
            ("Hắc Giáp", HighlightTone.PersonGold),
            ("Xích Diễm Giáp", HighlightTone.PersonGold),
            ("Kim Long Giáp", HighlightTone.PersonGold),
            ("Thanh Phong Trảm", HighlightTone.PersonGold),
            ("Phần Viêm", HighlightTone.PersonGold),
            ("Linh Vũ Tiễn", HighlightTone.PersonGold),
            ("Tam Tinh Liên Tiễn", HighlightTone.PersonGold),
            ("Vàng", HighlightTone.PersonGold),
            ("+1", HighlightTone.PersonGold),
            ("+2", HighlightTone.PersonGold),
            ("+3", HighlightTone.PersonGold),
            ("+4", HighlightTone.PersonGold),
            ("+5", HighlightTone.PersonGold),
            ("+6", HighlightTone.PersonGold),
            ("+7", HighlightTone.PersonGold),
            ("+8", HighlightTone.PersonGold),
            // Items / Consumables / Actions / Rewards
            ("Huyền Tinh Thạch", HighlightTone.ItemAction),
            ("Mảnh Trấn Ấn", HighlightTone.ItemAction),
            ("Nguyên Liệu Cổ Ấn", HighlightTone.ItemAction),
            ("Vải Bọc Chuôi", HighlightTone.ItemAction),
            ("vải bọc chuôi", HighlightTone.ItemAction),
            ("Hòm Binh Khí", HighlightTone.ItemAction),
            ("hòm binh khí", HighlightTone.ItemAction),
            ("bản đồ mạch đá", HighlightTone.ItemAction),
            ("Mạch Hương Bính", HighlightTone.ItemAction),
            ("Ngũ Hương Nhục", HighlightTone.ItemAction),
            ("Linh Thảo Phạn", HighlightTone.ItemAction),
            ("Hồi Nguyên Dịch III", HighlightTone.ItemAction),
            ("Hồi Nguyên Dịch II", HighlightTone.ItemAction),
            ("Hồi Nguyên Dịch I", HighlightTone.ItemAction),
            ("Tụ Linh Dịch III", HighlightTone.ItemAction),
            ("Tụ Linh Dịch II", HighlightTone.ItemAction),
            ("Tụ Linh Dịch I", HighlightTone.ItemAction),
            ("bình hồi máu", HighlightTone.ItemAction),
            ("bình hồi linh lực", HighlightTone.ItemAction),
            ("Dấu Trọc Khí", HighlightTone.ItemAction),
            ("Vật Chứng Đoạt Mạch", HighlightTone.ItemAction),
            ("Vật Chứng", HighlightTone.ItemAction),
            ("vật chứng", HighlightTone.ItemAction),
            ("Nấm Sương", HighlightTone.ItemAction),
            ("cường hóa", HighlightTone.ItemAction),
            ("phong ấn", HighlightTone.ItemAction),
            ("tỷ thí", HighlightTone.ItemAction),
            ("Trả nhiệm vụ", HighlightTone.ItemAction),
            ("Bí kíp", HighlightTone.ItemAction),
            ("bí kíp", HighlightTone.ItemAction),
            ("Kinh nghiệm", HighlightTone.ItemAction),
            ("EXP", HighlightTone.ItemAction),
            // Mobs / Boss / Dangers / Quest Tags
            ("Huyền Nham Cự Thú", HighlightTone.DangerQuest),
            ("Cự Thú", HighlightTone.DangerQuest),
            ("Thủ lĩnh", HighlightTone.DangerQuest),
            ("Linh Biến", HighlightTone.DangerQuest),
            ("Xích Nham Lực Sĩ", HighlightTone.DangerQuest),
            ("Đoạt Mạch Tặc", HighlightTone.DangerQuest),
            ("Cổ Ấn Đao Vệ", HighlightTone.DangerQuest),
            ("Trúc Giáp Thú", HighlightTone.DangerQuest),
            ("Sương Lang", HighlightTone.DangerQuest),
            ("Nấm Yêu", HighlightTone.DangerQuest),
            ("Lực Sĩ", HighlightTone.DangerQuest),
            ("Đao Vệ", HighlightTone.DangerQuest),
            ("Bù Nhìn", HighlightTone.DangerQuest),
            ("bù nhìn", HighlightTone.DangerQuest),
            ("Địa Chấn", HighlightTone.DangerQuest),
            ("Nham Thạch Rơi", HighlightTone.DangerQuest),
            ("Cuồng Mạch", HighlightTone.DangerQuest),
            ("kiệt sức", HighlightTone.DangerQuest),
            // Key hints
            ("[Q]", HighlightTone.KeyHint),
            ("[B]", HighlightTone.KeyHint),
            ("[F]", HighlightTone.KeyHint),
            ("[C]", HighlightTone.KeyHint),
            ("[K]", HighlightTone.KeyHint),
            ("[E]", HighlightTone.KeyHint),
            ("[G]", HighlightTone.KeyHint),
            ("[M]", HighlightTone.KeyHint),
            ("[R]", HighlightTone.KeyHint),
            ("[6]", HighlightTone.KeyHint),
            ("[7]", HighlightTone.KeyHint)
        };

        private static string ToneHex(HighlightTone tone, bool lightSurface) => lightSurface
            ? tone switch
            {
                HighlightTone.Location => "#0E4D7A",
                HighlightTone.PersonGold => "#9E3800",
                HighlightTone.ItemAction => "#145C27",
                HighlightTone.DangerQuest => "#8F1D18",
                HighlightTone.KeyHint => "#0E4D7A",
                _ => "#291F17"
            }
            : tone switch
            {
                HighlightTone.Location => "#8CE2FF",
                HighlightTone.PersonGold => "#FFE27A",
                HighlightTone.ItemAction => "#7EEB9E",
                HighlightTone.DangerQuest => "#FF948A",
                HighlightTone.KeyHint => "#8CE2FF",
                _ => "#F2EADF"
            };

        public static string HighlightForLightParchment(string raw) => ApplyKeywordHighlights(raw, lightSurface: true);

        public static string HighlightForDarkPanel(string raw) => ApplyKeywordHighlights(raw, lightSurface: false);

        private static string ApplyKeywordHighlights(string raw, bool lightSurface)
        {
            if (string.IsNullOrEmpty(raw) || raw.IndexOf('<') >= 0) return raw ?? string.Empty;
            string current = raw;
            string qColor = ToneHex(HighlightTone.DangerQuest, lightSurface);
            for (int q = 12; q >= 1; q--)
            {
                current = WrapOutsideRichTags(current, $"[Q{q}]", qColor);
                current = WrapOutsideRichTags(current, $"Q{q}", qColor);
            }
            for (int i = 0; i < HighlightDictionary.Length; i++)
                current = WrapOutsideRichTags(current, HighlightDictionary[i].phrase, ToneHex(HighlightDictionary[i].tone, lightSurface));
            return current;
        }

        private static string WrapOutsideRichTags(string input, string term, string hexColor)
        {
            if (string.IsNullOrEmpty(input) || string.IsNullOrEmpty(term) || input.IndexOf(term, StringComparison.Ordinal) < 0)
                return input;
            var sb = new System.Text.StringBuilder(input.Length + 32);
            bool inTag = false;
            int colorDepth = 0;
            int i = 0;
            while (i < input.Length)
            {
                if (input[i] == '<')
                {
                    if (i + 7 <= input.Length && string.CompareOrdinal(input, i, "<color=", 0, 7) == 0)
                        colorDepth++;
                    else if (i + 8 <= input.Length && string.CompareOrdinal(input, i, "</color>", 0, 8) == 0)
                        colorDepth = Mathf.Max(0, colorDepth - 1);
                    inTag = true;
                    sb.Append(input[i++]);
                    continue;
                }
                if (input[i] == '>' && inTag)
                {
                    inTag = false;
                    sb.Append(input[i++]);
                    continue;
                }
                if (!inTag && colorDepth == 0 && i + term.Length <= input.Length && string.CompareOrdinal(input, i, term, 0, term.Length) == 0)
                {
                    bool prevOk = i == 0 || !char.IsLetterOrDigit(input[i - 1]);
                    bool nextOk = i + term.Length == input.Length || !char.IsLetterOrDigit(input[i + term.Length]);
                    if (prevOk && nextOk)
                    {
                        sb.Append("<b><color=").Append(hexColor).Append('>').Append(term).Append("</color></b>");
                        i += term.Length;
                        continue;
                    }
                }
                sb.Append(input[i++]);
            }
            return sb.ToString();
        }
    }
}
