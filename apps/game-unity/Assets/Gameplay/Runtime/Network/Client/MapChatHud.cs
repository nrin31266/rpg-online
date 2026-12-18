using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static HuyenLo.Probes.UI.ArenaUiStyle;

namespace HuyenLo.Probes.Network
{
    public sealed partial class FishNetRuntimeBridge
    {
        sealed partial class EconomyHud
        {
            readonly Queue<string> lines = new();
            readonly Dictionary<uint, (TMP_Text text, float born)> bubbles = new();
            readonly List<uint> speakers = new();
            readonly List<Rect> bubblePositions = new();
            RectTransform chat;
            TMP_InputField draft;
            TMP_Text history;
            float nextChat;
            bool composing;
            int closedFrame = -1;

            RectTransform Panel(Transform parent, string name, int width, int height)
            {
                var panel = CreateSlicedImage(name, parent, Zone.theme.hudSubpanel);
                panel.rectTransform.sizeDelta = new Vector2(width, height);
                if (!panel.sprite) panel.color = new Color(.08f, .12f, .16f, .97f);
                return panel.rectTransform;
            }

            void OpenChat()
            {
                if (Open || modal || bridge.hud.Inspecting) return;
                bridge.combat.EndManualAssist();
                if (!chat)
                {
                    chat = CreateRect("ChatInput", canvas);
                    Stretch(chat);
                    var shield = chat.gameObject.AddComponent<Image>();
                    shield.color = Color.clear;
                    var box = Panel(chat, "MapChat", 564, 278);
                    box.anchoredPosition = new Vector2(-155, -54);
                    Label(box, "Trò chuyện bản đồ", -142, 111, 245, 28, 18, TextGold);
                    Btn(box, "Đóng [Esc]", 202, 110, 118, CloseChat);
                    history = Label(box, "", 0, 9, 520, 154, 15, Color.white);
                    history.alignment = TextAlignmentOptions.BottomLeft;
                    history.richText = false;
                    history.overflowMode = TextOverflowModes.Masking;
                    history.gameObject.AddComponent<RectMask2D>();
                    draft = CreateInputField("Message", box, Zone.theme, "Tối đa 80 ký tự · Enter để gửi", 404, 40, 16);
                    draft.textComponent.richText = false;
                    draft.richText = false;
                    draft.characterLimit = 320;
                    ((RectTransform)draft.transform).anchoredPosition = new Vector2(-61, -102);
                    Btn(box, "Gửi", 208, -102, 104, SendChat);
                }
                chat.SetAsLastSibling();
                chat.gameObject.SetActive(true);
                history.text = string.Join("\n", lines);
                draft.ActivateInputField();
                var keys = Keyboard.current;
                if (keys != null) { keys.onIMECompositionChange -= Composition; keys.onIMECompositionChange += Composition; }
            }

            void Composition(UnityEngine.InputSystem.LowLevel.IMECompositionString s) => composing = s.Count > 0;

            internal void CloseChat()
            {
                if (!chat || !chat.gameObject.activeSelf) return;
                if (Keyboard.current != null) Keyboard.current.onIMECompositionChange -= Composition;
                composing = false;
                closedFrame = Time.frameCount;
                draft.DeactivateInputField();
                chat.gameObject.SetActive(false);
            }

            void SendChat()
            {
                if (composing) return;
                string text = draft.text.Trim().Normalize();
                if (text.Length == 0) { CloseChat(); return; }
                if (new StringInfo(text).LengthInTextElements > 80) Toast("Tối đa 80 ký tự");
                else if (Time.unscaledTime < nextChat) Toast("Chờ 2 giây giữa hai tin");
                else
                {
                    bridge.network.ClientManager.Broadcast(new ChatIntent { epoch = bridge.epoch, text = text });
                    nextChat = Time.unscaledTime + 2;
                    draft.text = "";
                    CloseChat();
                    return;
                }
                draft.ActivateInputField();
            }

            internal void ChatLine(MapLine line)
            {
#if HUYENLO_SMOKE
                Debug.Log($"MAP_LINE spawn={line.spawn} text={line.text}");
#endif
                if (lines.Count == 7) lines.Dequeue();
                lines.Enqueue(line.sender + "  ·  " + line.text);
                if (history) history.text = string.Join("\n", lines);
                if (bubbles.Remove(line.spawn, out var old)) Destroy(old.text.transform.parent.gameObject);
                var root = Panel(canvas, "Speech", Mathf.Clamp(line.text.Length * 10 + 30, 102, 340), 56);
                root.GetComponent<Image>().raycastTarget = false;
                var label = Label(root, "", 0, 0, (int)root.sizeDelta.x - 18, 46, 15, Color.white);
                label.richText = false;
                label.maxVisibleLines = 2;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.text = line.text;
                root.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
                bubbles.Add(line.spawn, (label, Time.unscaledTime));
                if (chat && chat.gameObject.activeSelf) chat.SetAsLastSibling();
                if (modal) modal.SetAsLastSibling();
            }

            void DrawBubbles()
            {
                if (bubbles.Count == 0) return;
                speakers.Clear();
                bubblePositions.Clear();
                foreach (var key in bubbles.Keys) speakers.Add(key);
                foreach (uint spawn in speakers)
                {
                    var bubble = bubbles[spawn];
                    var root = (RectTransform)bubble.text.transform.parent;
                    float age = Time.unscaledTime - bubble.born;
                    bridge.peers.TryGetValue(spawn, out var peer);
                    if (age >= 4.5f || peer == null && spawn != owner.spawn)
                    {
                        bubbles.Remove(spawn);
                        Destroy(root.gameObject);
                        continue;
                    }
                    Vector3 feet = peer?.Position ?? Zone.avatar.transform.position;
                    Vector2 uv = bridge.view.WorldToViewportPoint(feet + Vector3.up * 1.65f);
                    var size = canvas.rect.size;
                    var pos = Vector2.Scale(uv - Vector2.one * .5f, size);
                    float x = (size.x - root.sizeDelta.x) / 2 - 4;
                    root.gameObject.SetActive(uv.x >= 0 && uv.x <= 1 && uv.y >= 0 && uv.y <= 1);
                    if (!root.gameObject.activeSelf) continue;
                    var rect = new Rect(Vector2.zero, root.sizeDelta);
                    rect.center = new Vector2(Mathf.Clamp(pos.x, -x, x), pos.y + 76);
                    foreach (var previous in bubblePositions)
                        if (rect.Overlaps(previous)) rect.y = previous.yMax + 2;
                    if (rect.yMax > size.y / 2) rect.y = size.y / 2 - rect.height;
                    root.anchoredPosition = rect.center;
                    bubblePositions.Add(rect);
                    root.GetComponent<CanvasGroup>().alpha = Mathf.Clamp01((4.5f - age) * 2);
                }
            }
        }
    }
}
