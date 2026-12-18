using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static HuyenLo.Probes.UI.ArenaUiStyle;

namespace HuyenLo.Probes.UI
{
    // Display preferences belong to this desktop window, independent of the account and map.
    public sealed class DesktopDisplayOptions : MonoBehaviour
    {
        static readonly int[] Widths = { 800, 960, 1280, 1600, 1920, 2560, 3200, 3840 };
        static Vector2Int lastWindow, lastFullscreen;
        static int changedFrame = -1;
        Button windowed, fullscreen, smaller, larger;
        TMP_Text dimensions;
        ArenaUiTheme theme;
        Vector2Int shown, limits;
        bool showingFullscreen;
        float nextDisplayPoll;

        static bool IsFullscreen => Screen.fullScreenMode is FullScreenMode.FullScreenWindow or FullScreenMode.ExclusiveFullScreen;
        static Vector2Int Current => new(Screen.width, Screen.height);

        // The monitor can change while the player is dragging the window.
        static Vector2Int Bounds(bool full)
        {
            if (Application.isEditor || Application.isBatchMode) return Current;
            var display = Screen.mainWindowDisplayInfo;
            var bounds = new Vector2Int(display.width, display.height);
            if (bounds.x <= 0 || bounds.y <= 0) bounds = Current;
            if (full) return bounds;
            var area = display.workArea;
            if (area.width > 0 && area.height > 0) bounds = area.size;
            // Leave space for the title bar and window border.
            return Vector2Int.Max(bounds - new Vector2Int(32, 48), bounds / 2);
        }

        static bool Fits(Vector2Int size, Vector2Int bounds) =>
            size.x > 0 && size.y > 0 && size.x <= bounds.x && size.y <= bounds.y;

        public static Vector2Int Step(Vector2Int current, Vector2Int bounds, bool full, bool increase)
        {
            // Use area so dragging to an arbitrary aspect ratio still has a predictable next step.
            int pixels = current.x * current.y;
            var next = current;
            foreach (int width in Widths)
            {
                var size = new Vector2Int(width, width * 9 / 16);
                if (!Fits(size, bounds)) break;
                if (increase && size.x * size.y > pixels) return size;
                if (!increase && size.x * size.y < pixels) next = size;
            }
            if (increase && full && bounds.x * bounds.y > pixels) return bounds;
            return next;
        }

        public static Vector2Int Restore(Vector2Int previous, Vector2Int bounds, bool full)
        {
            if (Fits(previous, bounds)) return previous;
            if (full) return bounds;
            var preferred = Vector2Int.Min(bounds, new Vector2Int(1600, 900));
            for (int i = Widths.Length - 1; i >= 0; i--)
            {
                var size = new Vector2Int(Widths[i], Widths[i] * 9 / 16);
                if (Fits(size, preferred)) return size;
            }
            return preferred;
        }

        public static void HandleShortcut()
        {
            if (Keyboard.current?.f11Key.wasPressedThisFrame == true) ChangeMode(!IsFullscreen);
        }

        static void ChangeMode(bool full)
        {
            if (full == IsFullscreen) return;
            if (full) lastWindow = Current;
            else lastFullscreen = Current;
            Apply(Restore(full ? lastFullscreen : lastWindow, Bounds(full), full), full);
        }

        static void Apply(Vector2Int size, bool full)
        {
            if (Application.isEditor || Application.isBatchMode || changedFrame == Time.frameCount) return;
            changedFrame = Time.frameCount;
            Screen.SetResolution(size.x, size.y, full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        public static RectTransform Create(Transform parent, ArenaUiTheme theme, bool compact)
        {
            var row = CreateRect("Display", parent);
            row.sizeDelta = new Vector2(compact ? 486 : 670, 34);
            if (compact) row.gameObject.AddComponent<LayoutElement>().preferredHeight = 34;
            var view = row.gameObject.AddComponent<DesktopDisplayOptions>();
            view.theme = theme;
            float fontSize = compact ? 13 : 16;
            void Fit(RectTransform rect, float start, float end)
            {
                rect.anchorMin = new Vector2(start, 0);
                rect.anchorMax = new Vector2(end, 1);
                rect.offsetMin = new Vector2(2, 0);
                rect.offsetMax = new Vector2(-2, 0);
            }
            Button Tab(string name, string title, float start, float end, System.Action click)
            {
                var button = CreateTabButton(name, row, theme, title, 0, 0, fontSize, click);
                Fit((RectTransform)button.transform, start, end);
                return button;
            }
            float first = compact ? .12f : .22f;
            var label = CreateText("Label", row, theme, compact ? "[F11]" : "Màn hình [F11]",
                fontSize, TextGold, TextAlignmentOptions.MidlineLeft);
            Fit(label.rectTransform, 0, first);
            view.windowed = Tab("Windowed", "Cửa sổ", first, compact ? .31f : .38f, () => ChangeMode(false));
            view.fullscreen = Tab("Fullscreen", "Toàn màn hình", compact ? .31f : .38f, .60f, () => ChangeMode(true));
            view.smaller = Tab("Smaller", "-", .61f, .70f, () => view.Resize(false));
            view.dimensions = CreateText("Resolution", row, theme, "", fontSize, TextLight, TextAlignmentOptions.Center);
            Fit(view.dimensions.rectTransform, .70f, .91f);
            view.larger = Tab("Larger", "+", .91f, 1, () => view.Resize(true));
            view.Refresh();
            return row;
        }

        void Resize(bool increase) => Apply(Step(Current, Bounds(IsFullscreen), IsFullscreen, increase), IsFullscreen);

        void Update()
        {
            // Unity applies a resize at frame end. Reflect the actual result, including a manual resize.
            if (shown != Current || showingFullscreen != IsFullscreen) { Refresh(); return; }
            // Querying monitor DPI every frame floods some Linux players with display warnings.
            if (Time.unscaledTime < nextDisplayPoll) return;
            nextDisplayPoll = Time.unscaledTime + 1;
            if (limits != Bounds(showingFullscreen)) Refresh();
        }

        void Refresh()
        {
            showingFullscreen = IsFullscreen;
            shown = Current;
            limits = Bounds(showingFullscreen);
            dimensions.text = $"{shown.x} × {shown.y}";
            SetTabActive(windowed, theme, !showingFullscreen);
            SetTabActive(fullscreen, theme, showingFullscreen);
            Enable(smaller, Step(shown, limits, showingFullscreen, false) != shown);
            Enable(larger, Step(shown, limits, showingFullscreen, true) != shown);

            static void Enable(Button button, bool enabled)
            {
                button.interactable = enabled;
                button.image.color = enabled ? Color.white : Color.gray;
            }
        }
    }
}
