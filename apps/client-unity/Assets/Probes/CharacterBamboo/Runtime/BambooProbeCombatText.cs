using UnityEngine;

namespace HuyenLo.Probes
{
    // Read-only result labels shared by player and mobs; no predicted damage or inferred crit.
    public static class BambooProbeCombatText
    {
        private static GUIStyle style;
        private static readonly GUIContent content = new GUIContent();
        public static Sprite CritIcon { get; set; }
        public static string Label(int value, bool critical) => value == 0 ? "NÉ" : "−" + value;
        public static Color Tint(int value, bool critical, bool player) => value == 0 ? Color.cyan : critical ? new Color(1f, .72f, .08f) : player ? new Color(1f, .3f, .35f) : Color.white;

        public static void Draw(Vector3 position, float age, int value, bool critical, bool player, Sprite critIcon = null)
        {
            if (age < 0 || age > .85f || Camera.main == null) return;
            var p = Camera.main.WorldToScreenPoint(position + Vector3.up * (2.15f + age * .7f));
            if (p.z <= 0) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            style.fontSize = Mathf.RoundToInt((critical ? 30 : 25) * Mathf.Clamp(Screen.height / 900f, .8f, 1.5f));
            string text = Label(value, critical);
            Sprite icon = critical && value > 0 ? (critIcon != null ? critIcon : CritIcon) : null;
            float baseY = Screen.height - p.y - 20f;
            float drawHeight = 48f;
            Rect textRect;
            if (icon != null && icon.texture != null)
            {
                content.text = text;
                Vector2 sz = style.CalcSize(content);
                Rect tr = icon.textureRect;
                float aspect = tr.height > 0f ? tr.width / tr.height : 1f;
                float iconH = Mathf.Round(style.fontSize * 1.05f);
                float iconW = Mathf.Round(iconH * aspect);
                float gap = 4f;
                float totalW = iconW + gap + sz.x;
                float startX = p.x - totalW * 0.5f;
                var iconRect = new Rect(startX, baseY + (drawHeight - iconH) * 0.5f, iconW, iconH);
                var uv = new Rect(tr.x / icon.texture.width, tr.y / icon.texture.height,
                    tr.width / icon.texture.width, tr.height / icon.texture.height);
                GUI.DrawTextureWithTexCoords(iconRect, icon.texture, uv);
                textRect = new Rect(startX + iconW + gap, baseY, sz.x + 8f, drawHeight);
            }
            else
            {
                textRect = new Rect(p.x - 175f, baseY, 350f, drawHeight);
            }
            style.normal.textColor = Color.black;
            for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++)
                if (x != 0 || y != 0) GUI.Label(new Rect(textRect.x + x * 2, textRect.y + y * 2, textRect.width, textRect.height), text, style);
            style.normal.textColor = Tint(value, critical, player);
            GUI.Label(textRect, text, style);
        }
    }
}
