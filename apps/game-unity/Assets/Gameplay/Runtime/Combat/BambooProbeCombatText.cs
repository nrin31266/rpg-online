using UnityEngine;

namespace HuyenLo.Probes
{
    // Read-only result labels shared by player and mobs; no predicted damage or inferred crit.
    public static class BambooProbeCombatText
    {
        private const int WorldFeedbackSentinel = -1;
        private static GUIStyle style;
        private static readonly GUIContent content = new GUIContent();
        private static Camera cachedCam;
        private static bool hasPendingWorldFeedback;
        private static string pendingWorldLabel;
        private static Color pendingWorldColor;
        private static float pendingWorldScale = 1f;
        private static float pendingWorldDuration = 0.85f;

        public static event System.Action<Vector3, int, bool, bool, Sprite> OnFloatingSpawn;
        public static event System.Action<Vector3, string, Color, float> OnWorldFeedbackSpawn;
        public static Sprite CritIcon { get; set; }
        public static Font LabelFont { get; set; }
        public static float CurrentFeedbackScale => hasPendingWorldFeedback ? pendingWorldScale : 1f;
        public static float CurrentFeedbackDuration => hasPendingWorldFeedback ? pendingWorldDuration : 0.85f;

        public static string Label(int value, bool critical)
            => hasPendingWorldFeedback && value == WorldFeedbackSentinel
                ? (pendingWorldLabel ?? string.Empty)
                : (value == 0 ? "NÉ" : "−" + value);

        public static Color Tint(int value, bool critical, bool player)
            => hasPendingWorldFeedback && value == WorldFeedbackSentinel
                ? pendingWorldColor
                : (value == 0 ? Color.cyan : critical ? new Color(1f, .72f, .08f) : player ? new Color(1f, .3f, .35f) : Color.white);

        public static void SpawnFloating(Vector3 worldPos, int value, bool critical, bool isPlayer, Sprite critIcon = null)
            => OnFloatingSpawn?.Invoke(worldPos, value, critical, isPlayer, critIcon);

        public static void SpawnWorldFeedback(Vector2 worldPos, string label, Color color)
            => SpawnWorldFeedback(worldPos, label, color, 1f, 0.85f);

        public static void SpawnWorldFeedback(Vector2 worldPos, string label, Color color, float scale, float duration = 0.85f)
        {
            if (string.IsNullOrEmpty(label)) return;
            float clampedScale = Mathf.Clamp(scale, 0.5f, 2.5f);
            float clampedDur = Mathf.Clamp(duration, 0.5f, 3.0f);
            var pos = new Vector3(worldPos.x, worldPos.y, 0f);
            hasPendingWorldFeedback = true;
            pendingWorldLabel = label;
            pendingWorldColor = color;
            pendingWorldScale = clampedScale;
            pendingWorldDuration = clampedDur;
            try
            {
                OnWorldFeedbackSpawn?.Invoke(pos, label, color, clampedScale);
                OnFloatingSpawn?.Invoke(pos, WorldFeedbackSentinel, clampedScale > 1.05f, false, null);
            }
            finally
            {
                hasPendingWorldFeedback = false;
                pendingWorldLabel = null;
                pendingWorldScale = 1f;
                pendingWorldDuration = 0.85f;
            }
        }

        public static void Draw(Vector3 position, float age, int value, bool critical, bool player, Sprite critIcon = null)
        {
            if (age < 0 || age > .85f) return;
            if (cachedCam == null || !cachedCam.isActiveAndEnabled) cachedCam = Camera.main;
            if (cachedCam == null) return;
            float t = Mathf.Clamp01(age / .85f);
            float rise = .85f * (1f - (1f - t) * (1f - t));
            var p = cachedCam.WorldToScreenPoint(position + Vector3.up * (2.15f + rise));
            if (p.z <= 0) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            if (LabelFont != null && style.font != LabelFont) style.font = LabelFont;
            style.fontSize = Mathf.RoundToInt((critical ? 30 : 25) * Mathf.Clamp(Screen.height / 900f, .8f, 1.5f));
            string text = Label(value, critical);
            Sprite icon = critical && value > 0 ? (critIcon != null ? critIcon : CritIcon) : null;
            float alpha = age <= .60f ? 1f : Mathf.InverseLerp(.85f, .60f, age);
            float snapX = Mathf.Round(p.x);
            float baseY = Mathf.Round(Screen.height - p.y - 20f);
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
                float startX = Mathf.Round(snapX - totalW * 0.5f);
                var iconRect = new Rect(startX, Mathf.Round(baseY + (drawHeight - iconH) * 0.5f), iconW, iconH);
                var uv = new Rect(tr.x / icon.texture.width, tr.y / icon.texture.height,
                    tr.width / icon.texture.width, tr.height / icon.texture.height);
                var prevColor = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTextureWithTexCoords(iconRect, icon.texture, uv);
                GUI.color = prevColor;
                textRect = new Rect(Mathf.Round(startX + iconW + gap), baseY, Mathf.Ceil(sz.x + 8f), drawHeight);
            }
            else
            {
                textRect = new Rect(Mathf.Round(snapX - 175f), baseY, 350f, drawHeight);
            }
            var shadowCol = new Color(0f, 0f, 0f, alpha * 0.92f);
            style.normal.textColor = shadowCol;
            GUI.Label(new Rect(textRect.x - 1f, textRect.y, textRect.width, textRect.height), text, style);
            GUI.Label(new Rect(textRect.x + 1f, textRect.y, textRect.width, textRect.height), text, style);
            GUI.Label(new Rect(textRect.x, textRect.y - 1f, textRect.width, textRect.height), text, style);
            GUI.Label(new Rect(textRect.x, textRect.y + 1f, textRect.width, textRect.height), text, style);
            GUI.Label(new Rect(textRect.x + 1f, textRect.y + 1f, textRect.width, textRect.height), text, style);
            var tint = Tint(value, critical, player);
            tint.a *= alpha;
            style.normal.textColor = tint;
            GUI.Label(textRect, text, style);
        }
    }
}
