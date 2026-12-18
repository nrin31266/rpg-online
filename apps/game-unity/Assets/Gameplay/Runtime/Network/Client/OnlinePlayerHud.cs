using System;
using System.Collections.Generic;
using HuyenLo.Probes.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static HuyenLo.Probes.UI.ArenaUiStyle;

namespace HuyenLo.Probes.Network
{
    internal sealed class OnlinePlayerHud
    {
        sealed class Label
        {
            internal RectTransform root;
            internal Image fill;
            internal Transform bar;
            internal RectTransform hit;
            internal NetworkPlayerAvatar peer;
        }

        readonly Dictionary<uint, Label> labels = new();
        internal readonly RectTransform canvas;
        readonly RectTransform panel;
        RectTransform frame;
        readonly CanvasScaler scaler;

        internal void SetScale(int percent)
        {
            scaler.referenceResolution = new Vector2(960, 540) * (100f / percent);
        }

        internal void FitPanel(RectTransform content)
        {
            var area = scaler.referenceResolution - new Vector2(24, 24);
            float fit = Mathf.Min(area.x / content.sizeDelta.x, area.y / content.sizeDelta.y);
            content.localScale = Vector3.one * Mathf.Min(1f, fit);
        }

        readonly List<Vector2> occupied = new();
        readonly OnlineZone zone;
        readonly Button menu;
        readonly Action<uint, uint> query;
        readonly Camera view;
        PlayerProfileCardView card;
        uint focused, request;
        float opened, refreshAt;
        internal uint Focused => focused;
        internal bool Inspecting => panel.gameObject.activeSelf;

        internal OnlinePlayerHud(OnlineZone zone, Camera view, PublicPlayer owner, Action<uint, uint> query)
        {
            this.view = view;
            this.zone = zone;
            this.query = query;
            canvas = CreateRect("OnlineHUD", null);
            canvas.gameObject.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            if (!EventSystem.current)
            {
                var events = new GameObject("OnlineInput", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(canvas, false);
            }

            Add(owner, null);
            menu = CreateButton("Inspect", canvas, zone.theme, "Xem thông tin [E]", 168, 34, 15, Inspect);
            menu.gameObject.SetActive(false);
            panel = CreateRect("InspectModal", canvas);
            Stretch(panel);
            panel.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .45f);
            panel.gameObject.SetActive(false);
        }

        internal void Add(PublicPlayer player, NetworkPlayerAvatar peer)
        {
            var root = CreateRect("Name_" + player.id, canvas);
            root.anchorMin = root.anchorMax = Vector2.zero;
            root.sizeDelta = new Vector2(140, 30);
            var name = CreateText("Name", root, zone.theme, player.name, 16f, Color.white,
                TextAlignmentOptions.Center, bold: true, outlined: true);
            name.richText = false;
            Stretch(name.rectTransform, 0, 6, 0, 0);
            var bar = CreateRect("HP", root);
            bar.anchoredPosition = new Vector2(0, -11);
            bar.sizeDelta = new Vector2(68, 6);
            bar.gameObject.AddComponent<Image>().color = Color.black;
            var fill = CreateSlicedImage("Fill", bar, null);
            Stretch(fill.rectTransform, 1, 1, 1, 1);
            fill.rectTransform.pivot = new Vector2(0, .5f);
            ArenaWorldHudOverlay.ApplyPlayerClassOverheadStyle(player.playerClass, fill, name, zone.theme);
            bar.gameObject.SetActive(false);
            labels.Add(player.spawn, new Label { root = root, peer = peer, fill = fill, bar = bar });
            if (peer == null) return;
            var hit = CreateRect("Focus", root);
            labels[player.spawn].hit = hit;
            menu.transform.SetAsLastSibling();
            panel.SetAsLastSibling();
            hit.sizeDelta = new Vector2(60, 100);
            hit.anchoredPosition = new Vector2(0, -38);
            hit.gameObject.AddComponent<Image>().color = Color.clear;
            hit.gameObject.AddComponent<Button>().onClick.AddListener(() => Focus(player.spawn));
        }

        internal void Remove(uint spawn)
        {
            if (focused == spawn) Focus(0);
            if (labels.Remove(spawn, out var label)) UnityEngine.Object.Destroy(label.root.gameObject);
        }

        internal void Focus(uint spawn)
        {
            if (spawn != 0 && (!labels.TryGetValue(spawn, out var target) || target.peer == null)) return;
            refreshAt = 0;
            focused = spawn;
            request++;
            panel.gameObject.SetActive(false);
            menu.gameObject.SetActive(spawn != 0);
            menu.transform.SetAsLastSibling();
            panel.SetAsLastSibling();
        }

        internal void RefreshGear(uint spawn)
        {
            if (spawn == focused && Inspecting) refreshAt = Time.unscaledTime + .18f;
        }

        internal void Inspect()
        {
            if (focused != 0 && !Inspecting) query(focused, ++request);
        }

        internal void Show(InspectResult response)
        {
            if (focused == 0 || response.player.spawn != focused || response.request != request) return;
            var theme = zone.theme;
            panel.SetAsLastSibling();
            panel.gameObject.SetActive(true);
            if (card == null)
            {
                frame = CreateSlicedImage("Frame", panel, theme.panel).rectTransform;
                frame.sizeDelta = new Vector2(316, 506);
                var title = CreateText("Title", frame, theme, "Thông Tin Nhân Vật", 17,
                    TextGold, TextAlignmentOptions.Center, bold: true, outlined: true);
                title.rectTransform.sizeDelta = new Vector2(250, 30);
                title.rectTransform.anchoredPosition = new Vector2(0, 230);
                var host = CreateRect("Card", frame);
                Stretch(host, 18, 48, 18, 36);
                card = PlayerProfileCardView.Build(host, theme, slotsInteractable: false);
                var close = CreateButton("Close", frame, theme, "Đóng [2]", 110, 30, 14, () => Focus(0));
                ((RectTransform)close.transform).anchoredPosition = new Vector2(0, -228);
            }
            FitPanel(frame);
            opened = Time.unscaledTime;
            card.Bind(PlayerProfile.Read(response, zone.catalog), theme, zone.catalog, zone.avatar, null, 0);
#if HUYENLO_SMOKE
            Debug.Log($"INSPECT id={response.player.id} name={response.player.name} gear={response.equipped.Length}");
#endif
        }

        internal bool Handle(Keyboard keys)
        {
            if (keys == null) return false;
            if (keys.escapeKey.wasPressedThisFrame || keys.digit2Key.wasPressedThisFrame)
            {
                if (focused == 0) return keys.escapeKey.wasPressedThisFrame;
                Focus(0);
            }
            if (Inspecting) return false;
            if (keys.tabKey.wasPressedThisFrame)
            {
                uint first = 0, next = 0;
                foreach (var pair in labels)
                {
                    if (pair.Value.peer == null || !pair.Value.root.gameObject.activeSelf) continue;
                    if (first == 0 || pair.Key < first) first = pair.Key;
                    if (pair.Key > focused && (next == 0 || pair.Key < next)) next = pair.Key;
                }
                Focus(next == 0 ? first : next);
            }
            if (keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame) Inspect();
            return false;
        }

        internal void Draw()
        {
            if (refreshAt > 0 && Time.unscaledTime >= refreshAt)
            {
                refreshAt = 0;
                if (Inspecting) query(focused, ++request);
            }
            occupied.Clear();
            if (Inspecting) card.TickPreview(Time.unscaledTime - opened);
            foreach (var pair in labels)
            {
                var label = pair.Value;
                var peer = label.peer;
                var feet = peer == null ? zone.avatar.transform.position : peer.Position;
                Vector2 pos = view.WorldToViewportPoint(feet + Vector3.up * 1.55f);
                bool shown = pos.x >= 0 && pos.x <= 1 && pos.y >= 0 && pos.y <= 1.1f;
                label.root.gameObject.SetActive(shown);
                if (!shown)
                {
                    if (pair.Key == focused && !Inspecting) Focus(0);
                    continue;
                }
                var size = canvas.rect.size;
                var pixel = Vector2.Scale(pos, size);
                pixel.x = Mathf.Clamp(pixel.x, 68, size.x - 68);
                pixel.y = Mathf.Min(pixel.y, size.y - 16);
                // Shared spawn points are intentional. Stack labels, keeping hit areas on the actors.
                var original = pixel;
                foreach (var used in occupied)
                    if (Mathf.Abs(pixel.x - used.x) < 118 && Mathf.Abs(pixel.y - used.y) < 28)
                        pixel.y = used.y + 28;
                if (pixel.y > size.y - 16) pixel.y = Mathf.Max(16, original.y - 28);
                occupied.Add(pixel);
                label.root.anchoredPosition = pixel;
                if (label.hit) label.hit.anchoredPosition = original - pixel + Vector2.down * 38;
                bool selected = focused == pair.Key;
                label.bar.gameObject.SetActive(selected);
                if (!selected) continue;
                label.fill.rectTransform.localScale = new Vector3(Mathf.Clamp01((float)peer.Hp /
                    Mathf.Max(1, peer.player.maxHp)), 1, 1);
                var button = (RectTransform)menu.transform;
                button.anchoredPosition = new Vector2(Mathf.Clamp(pixel.x, 90, size.x - 90),
                    Mathf.Clamp(pixel.y + 36, 20, size.y - 20)) - size * .5f;
            }
        }
    }
}
