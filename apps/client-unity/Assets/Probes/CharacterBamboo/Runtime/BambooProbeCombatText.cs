using UnityEngine;

namespace HuyenLo.Probes
{
    // Read-only result labels shared by player and mobs; no predicted damage or inferred crit.
    public static class BambooProbeCombatText
    {
        private static GUIStyle style;
        public static string Label(int value, bool critical) => value == 0 ? "NÉ" : (critical ? "CHÍ MẠNG " : "") + "−" + value;
        public static Color Tint(int value, bool critical, bool player) => value == 0 ? Color.cyan : critical ? new Color(1, .65f, .05f) : player ? new Color(1, .3f, .35f) : Color.white;

        public static void Draw(Vector3 position, float age, int value, bool critical, bool player)
        {
            if (age < 0 || age > .85f || Camera.main == null) return;
            var p = Camera.main.WorldToScreenPoint(position + Vector3.up * (2.15f + age * .7f));
            if (p.z <= 0) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            style.fontSize = Mathf.RoundToInt((critical ? 30 : 25) * Mathf.Clamp(Screen.height / 900f, .8f, 1.5f));
            var rect = new Rect(p.x - 175, Screen.height - p.y - 20, 350, 48);
            string text = Label(value, critical);
            style.normal.textColor = Color.black;
            for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++)
                if (x != 0 || y != 0) GUI.Label(new Rect(rect.x + x * 2, rect.y + y * 2, rect.width, rect.height), text, style);
            style.normal.textColor = Tint(value, critical, player);
            GUI.Label(rect, text, style);
        }
    }
}
