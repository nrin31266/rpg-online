using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    // Presentation only. Both clients use the same queue, burst merging and masked scrolling.
    public sealed class ArenaToastFeed
    {
        readonly GameObject toastRoot;
        readonly TMP_Text toastText;
        readonly Image toastIcon;
        readonly ArenaUiTheme theme;

        public ArenaToastFeed(GameObject root, TMP_Text label, ArenaUiTheme style, Image icon = null)
        {
            toastRoot = root;
            toastText = label;
            theme = style;
            toastIcon = icon;
        }

        public static Image CreateBanner(Transform toastHost, ArenaUiTheme theme, out TMP_Text tText)
        {
            var toastImg = ArenaUiStyle.CreateSlicedImage("ToastBanner", toastHost, theme.banner, 1.0f);
            toastImg.rectTransform.anchorMin = toastImg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            toastImg.rectTransform.pivot = new Vector2(0.5f, 0f);
            toastImg.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            toastImg.rectTransform.sizeDelta = new Vector2(500f, 36f);
            toastImg.raycastTarget = false;

            var toastViewport = ArenaUiStyle.CreateRect("TextViewport", toastImg.transform);
            ArenaUiStyle.Stretch(toastViewport, 18f, 4f, 18f, 4f);
            toastViewport.gameObject.AddComponent<RectMask2D>();

            tText = ArenaUiStyle.CreateText("Message", toastViewport, theme, "", 13.5f, ArenaUiStyle.TextGold, TextAlignmentOptions.MidlineLeft, bold: true, outlined: true);
            tText.raycastTarget = false;
            tText.richText = true;
            tText.textWrappingMode = TextWrappingModes.NoWrap;
            tText.overflowMode = TextOverflowModes.Overflow;
            tText.rectTransform.anchorMin = tText.rectTransform.anchorMax = tText.rectTransform.pivot = new Vector2(0f, 0.5f);
            tText.rectTransform.anchoredPosition = Vector2.zero;
            tText.rectTransform.sizeDelta = new Vector2(464f, 28f);
            toastImg.gameObject.SetActive(false);
            return toastImg;
        }

        private CanvasGroup toastCanvasGroup;

        private struct ToastEntry
        {
            public bool success;
            public ToastCategory category;
            public string message;
            public string plain;
            public int mergedCount;
            public float enqueuedAt;
        }

        private readonly List<ToastEntry> toastQueue = new List<ToastEntry>();
        private const int MaxToastQueueCount = 8;
        private const int MaxMergedToastFragments = 5;
        private const int MaxMergedToastChars = 220;
        private const float ToastBurstMergeWindowSeconds = 1.0f;
        private string activeToastText = string.Empty;
        private string activeToastPlain = string.Empty;
        private string lastEnqueuedToastText = string.Empty;
        private string lastEnqueuedToastPlain = string.Empty;
        private float toastStartedAt;
        private float toastPreHold;
        private float toastOverflow;
        private float toastScrollDuration;
        private float toastTotalDuration;
        private float toastCooldownUntil;
        private Image toastBgImage;
        private Image toastBackingImage;
        public int QueuedToastCount => toastQueue.Count;
        public string ActiveToastText => activeToastText;
        public string PeekQueuedToastText(int index) => index >= 0 && index < toastQueue.Count ? toastQueue[index].message : string.Empty;

        public void ClearToastQueue()
        {
            toastQueue.Clear();
            activeToastText = string.Empty;
            activeToastPlain = string.Empty;
            lastEnqueuedToastText = string.Empty;
            lastEnqueuedToastPlain = string.Empty;
            toastCooldownUntil = 0f;
            if (toastRoot != null) toastRoot.SetActive(false);
        }

        public void ShowToast(bool success, string message, ToastCategory category = ToastCategory.Auto)
        {
            if (string.IsNullOrEmpty(message)) return;
            string clean = message.Replace('\n', ' ').Trim();
            if (clean.Length == 0) return;
            string plain = StripRichText(clean);

            if (toastRoot == null || toastText == null) return;

            ToastCategory resolvedCategory = category == ToastCategory.Auto
                ? ClassifyToast(success, plain)
                : category;

            float now = Time.unscaledTime;
            if (!toastRoot.activeSelf && now >= toastCooldownUntil)
            {
                lastEnqueuedToastText = clean;
                lastEnqueuedToastPlain = plain;
                ShowToastImmediate(new ToastEntry
                {
                    success = success,
                    category = resolvedCategory,
                    message = clean,
                    plain = plain,
                    mergedCount = 1,
                    enqueuedAt = now
                });
                return;
            }

            if (toastRoot.activeSelf && toastQueue.Count == 0 && string.Equals(activeToastPlain, plain, StringComparison.Ordinal))
                return;
            if (toastQueue.Count > 0 && string.Equals(lastEnqueuedToastPlain, plain, StringComparison.Ordinal))
                return;

            // Replace stale queued notifications of the same category; coalesce only within a short burst.
            if (resolvedCategory is ToastCategory.Zone or ToastCategory.Error or ToastCategory.Economy or ToastCategory.System)
            {
                for (int i = toastQueue.Count - 1; i >= 0; i--)
                {
                    if (toastQueue[i].category == resolvedCategory)
                    {
                        toastQueue[i] = new ToastEntry
                        {
                            success = success,
                            category = resolvedCategory,
                            message = clean,
                            plain = plain,
                            mergedCount = 1,
                            enqueuedAt = now
                        };
                        lastEnqueuedToastText = clean;
                        lastEnqueuedToastPlain = plain;
                        TrimActiveToastHoldForQueue();
                        return;
                    }
                }
            }
            else if (resolvedCategory is ToastCategory.Loot or ToastCategory.Quest or ToastCategory.Progression)
            {
                for (int i = toastQueue.Count - 1; i >= 0; i--)
                {
                    var existing = toastQueue[i];
                    if (existing.category != resolvedCategory)
                        continue;

                    // If previous same-category queue item is stale (from an older wave), replace instead of re-spamming old items.
                    if (now - existing.enqueuedAt > ToastBurstMergeWindowSeconds || existing.success != success)
                    {
                        toastQueue[i] = new ToastEntry
                        {
                            success = success,
                            category = resolvedCategory,
                            message = clean,
                            plain = plain,
                            mergedCount = 1,
                            enqueuedAt = now
                        };
                        lastEnqueuedToastText = clean;
                        lastEnqueuedToastPlain = plain;
                        TrimActiveToastHoldForQueue();
                        return;
                    }

                    if (existing.mergedCount >= MaxMergedToastFragments)
                        continue;

                    // Merge two queued pure Gold auto-credit entries into one summed amount
                    if (resolvedCategory == ToastCategory.Loot &&
                        TryExtractPureGoldAmount(existing.message, out long existingGold) &&
                        TryExtractPureGoldAmount(clean, out long incomingGold))
                    {
                        long totalGold = existingGold + incomingGold;
                        existing.message = $"Nhận <b>+{totalGold:N0} Vàng</b>";
                        existing.plain = StripRichText(existing.message);
                        existing.enqueuedAt = now;
                        toastQueue[i] = existing;
                        lastEnqueuedToastText = clean;
                        lastEnqueuedToastPlain = plain;
                        TrimActiveToastHoldForQueue();
                        return;
                    }

                    string fragment = StripLootLeadPrefix(existing.message, clean, resolvedCategory);
                    string fragmentPlain = StripRichText(fragment);
                    if (fragmentPlain.Length == 0) continue;

                    if (ContainsMergedFragment(existing.plain ?? StripRichText(existing.message), fragmentPlain))
                    {
                        lastEnqueuedToastText = clean;
                        lastEnqueuedToastPlain = plain;
                        return;
                    }

                    if (existing.message.Length + 2 + fragment.Length <= MaxMergedToastChars)
                    {
                        existing.message = existing.message + ", " + fragment;
                        existing.plain = StripRichText(existing.message);
                        existing.mergedCount++;
                        existing.enqueuedAt = now;
                        toastQueue[i] = existing;
                        lastEnqueuedToastText = clean;
                        lastEnqueuedToastPlain = plain;
                        TrimActiveToastHoldForQueue();
                        return;
                    }

                    // Exceeded merged chars -> replace with the newest entry of the same category
                    toastQueue[i] = new ToastEntry
                    {
                        success = success,
                        category = resolvedCategory,
                        message = clean,
                        plain = plain,
                        mergedCount = 1,
                        enqueuedAt = now
                    };
                    lastEnqueuedToastText = clean;
                    lastEnqueuedToastPlain = plain;
                    TrimActiveToastHoldForQueue();
                    return;
                }
            }

            if (toastQueue.Count >= MaxToastQueueCount)
                toastQueue.RemoveAt(0);
            // A full bag or a failed action must be the next readable message during auto-hunt.
            toastQueue.Insert(resolvedCategory == ToastCategory.Error ? 0 : toastQueue.Count, new ToastEntry
            {
                success = success,
                category = resolvedCategory,
                message = clean,
                plain = plain,
                mergedCount = 1,
                enqueuedAt = now
            });
            lastEnqueuedToastText = clean;
            lastEnqueuedToastPlain = plain;
            TrimActiveToastHoldForQueue();
        }

        private static string StripRichText(string raw)
        {
            if (string.IsNullOrEmpty(raw) || raw.IndexOf('<') < 0) return raw ?? string.Empty;
            var sb = new System.Text.StringBuilder(raw.Length);
            bool insideTag = false;
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c == '<') { insideTag = true; continue; }
                if (c == '>' && insideTag) { insideTag = false; continue; }
                if (!insideTag) sb.Append(c);
            }
            return sb.ToString();
        }

        private static string StripLootLeadPrefix(string existing, string incoming, ToastCategory category)
        {
            if (category != ToastCategory.Loot) return incoming;
            if (existing.StartsWith("Nhặt ", StringComparison.Ordinal) && incoming.StartsWith("Nhặt ", StringComparison.Ordinal))
                return incoming.Substring(5).TrimStart();
            if (existing.StartsWith("Nhận ", StringComparison.Ordinal) && incoming.StartsWith("Nhận ", StringComparison.Ordinal))
                return incoming.Substring(5).TrimStart();
            return incoming;
        }

        private static bool TryExtractPureGoldAmount(string msg, out long amount)
        {
            amount = 0;
            if (string.IsNullOrEmpty(msg)) return false;
            string stripped = msg.Replace("<b>", "").Replace("</b>", "").Trim();
            if (!stripped.EndsWith(" Vàng", StringComparison.Ordinal)) return false;
            int plusIdx = stripped.IndexOf('+');
            if (plusIdx < 0) return false;
            string prefix = stripped.Substring(0, plusIdx).Trim();
            if (prefix.Length > 0 && prefix != "Nhận") return false;
            string numPart = stripped.Substring(plusIdx + 1, stripped.Length - plusIdx - 1 - " Vàng".Length)
                .Replace(",", "").Replace(".", "").Trim();
            return long.TryParse(numPart, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out amount) && amount > 0;
        }

        private void TrimActiveToastHoldForQueue()
        {
            if (toastRoot == null || !toastRoot.activeSelf) return;
            const float slideIn = 0.24f;
            const float slideOut = 0.24f;
            float elapsed = Time.unscaledTime - toastStartedAt;
            float minReadableEnd = slideIn + toastPreHold + toastScrollDuration + 0.50f + slideOut;
            float safeFloor = elapsed + 0.30f + slideOut;
            float targetMax = Mathf.Max(minReadableEnd, safeFloor);
            if (toastTotalDuration > targetMax)
                toastTotalDuration = targetMax;
        }

        private static ToastCategory ClassifyToast(bool success, string cleanMessage)
        {
            if (!success || cleanMessage.IndexOf("Cuồng Mạch", StringComparison.Ordinal) >= 0)
                return ToastCategory.Error;
            if (cleanMessage.StartsWith("Nhặt ", StringComparison.Ordinal)
                || cleanMessage.StartsWith("Nhận ", StringComparison.Ordinal)
                || cleanMessage.IndexOf("trao ", StringComparison.Ordinal) >= 0
                || cleanMessage.StartsWith("+", StringComparison.Ordinal))
                return ToastCategory.Loot;
            if (cleanMessage.IndexOf("nhiệm vụ", StringComparison.OrdinalIgnoreCase) >= 0
                || cleanMessage.IndexOf("[Q", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("Hoàn thành", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("Đã nhận", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("Trả nhiệm vụ", StringComparison.Ordinal) >= 0)
                return ToastCategory.Quest;
            if (cleanMessage.IndexOf("lên cấp", StringComparison.OrdinalIgnoreCase) >= 0
                || cleanMessage.IndexOf("Cấp nhân vật", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("Đặt cấp", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("Đã học", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("thuộc tính", StringComparison.OrdinalIgnoreCase) >= 0
                || cleanMessage.IndexOf("Chuyển sang", StringComparison.Ordinal) >= 0)
                return ToastCategory.Progression;
            if (cleanMessage.StartsWith("Đã tới:", StringComparison.Ordinal)
                || cleanMessage.StartsWith("Đã hồi phục", StringComparison.Ordinal)
                || cleanMessage.StartsWith("Đã quay về", StringComparison.Ordinal))
                return ToastCategory.Zone;
            if (cleanMessage.IndexOf("Đã mua", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("Đã bán", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("Cường hóa", StringComparison.OrdinalIgnoreCase) >= 0
                || cleanMessage.IndexOf("Đã dùng", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("Đã ăn", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("trang bị", StringComparison.OrdinalIgnoreCase) >= 0
                || cleanMessage.IndexOf("gửi", StringComparison.OrdinalIgnoreCase) >= 0
                || cleanMessage.IndexOf("rút", StringComparison.OrdinalIgnoreCase) >= 0
                || cleanMessage.IndexOf("Nghỉ hồi", StringComparison.Ordinal) >= 0
                || cleanMessage.IndexOf("Rương", StringComparison.Ordinal) >= 0)
                return ToastCategory.Economy;
            return ToastCategory.System;
        }

        private static string FormatToastRichText(string raw, ToastCategory category)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            if (raw.IndexOf('<') >= 0) return raw; // already stylized with TMP rich text tags

            if (category == ToastCategory.Error)
                return $"<b><color=#FFB4AA>{raw}</color></b>";

            if (category == ToastCategory.Zone && raw.StartsWith("Đã tới: ", StringComparison.Ordinal))
                return $"Đã tới: <b><color=#8CE2FF>{raw.Substring("Đã tới: ".Length)}</color></b>";

            if (raw.StartsWith("[DEV]", StringComparison.Ordinal))
                return $"<b><color=#8CE2FF>[DEV]</color></b>" + ArenaUiStyle.HighlightForDarkPanel(raw.Substring(5));

            string highlighted = ArenaUiStyle.HighlightForDarkPanel(raw);
            if ((category == ToastCategory.Loot || category == ToastCategory.Progression) &&
                string.Equals(highlighted, raw, StringComparison.Ordinal))
                return $"<b>{raw}</b>";

            return highlighted;
        }

        private static bool ContainsMergedFragment(string joined, string fragment)
        {
            if (string.Equals(joined, fragment, StringComparison.Ordinal)) return true;
            int idx = joined.IndexOf(fragment, StringComparison.Ordinal);
            while (idx >= 0)
            {
                bool leftOk = idx == 0 || (idx >= 2 && joined[idx - 2] == ',' && joined[idx - 1] == ' ');
                int end = idx + fragment.Length;
                bool rightOk = end == joined.Length || (end + 1 < joined.Length && joined[end] == ',' && joined[end + 1] == ' ');
                if (leftOk && rightOk) return true;
                idx = joined.IndexOf(fragment, idx + 1, StringComparison.Ordinal);
            }
            return false;
        }

        private static Color GetToastCategoryColor(ToastCategory category)
        {
            return category switch
            {
                ToastCategory.Error => new Color32(255, 206, 198, 255),
                ToastCategory.Loot => new Color32(255, 236, 148, 255),
                ToastCategory.Quest => new Color32(146, 255, 194, 255),
                ToastCategory.Progression => new Color32(255, 222, 108, 255),
                ToastCategory.Zone => new Color32(162, 234, 255, 255),
                _ => new Color32(252, 248, 236, 255)
            };
        }

        private ToastEntry DequeueNextToast()
        {
            var next = toastQueue[0];
            toastQueue.RemoveAt(0);
            return next;
        }

        private void EnsureToastBacking()
        {
            if (toastRoot == null || toastBackingImage != null) return;
            var existing = toastRoot.transform.Find("ToastBacking");
            if (existing != null)
            {
                toastBackingImage = existing.GetComponent<Image>();
                return;
            }
            var go = new GameObject("ToastBacking", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(toastRoot.transform, false);
            go.transform.SetAsFirstSibling();
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(10f, 5f);
            rt.offsetMax = new Vector2(-10f, -5f);
            toastBackingImage = go.GetComponent<Image>();
            toastBackingImage.raycastTarget = false;
        }

        private void ShowToastImmediate(ToastEntry entry)
        {
            activeToastText = entry.message;
            activeToastPlain = string.IsNullOrEmpty(entry.plain) ? StripRichText(entry.message) : entry.plain;
            toastRoot.transform.SetAsLastSibling();
            toastRoot.SetActive(true);
            if (toastCanvasGroup == null && !toastRoot.TryGetComponent(out toastCanvasGroup))
                toastCanvasGroup = toastRoot.AddComponent<CanvasGroup>();
            toastCanvasGroup.blocksRaycasts = false;
            toastCanvasGroup.interactable = false;

            if (toastBgImage == null)
                toastBgImage = toastRoot.GetComponent<Image>();
            if (toastBgImage != null)
                toastBgImage.color = Color.white;

            EnsureToastBacking();
            if (toastBackingImage != null)
                toastBackingImage.color = entry.category == ToastCategory.Error
                    ? new Color(0.26f, 0.05f, 0.07f, 0.95f)
                    : new Color(0.04f, 0.05f, 0.09f, 0.95f);

            if (toastIcon != null)
                toastIcon.gameObject.SetActive(false);

            toastText.richText = true;
            toastText.textWrappingMode = TextWrappingModes.NoWrap;
            toastText.overflowMode = TextOverflowModes.Overflow;
            if (theme != null && theme.hudBoldOutlinedMaterial != null)
                toastText.fontSharedMaterial = theme.hudBoldOutlinedMaterial;
            toastText.color = GetToastCategoryColor(entry.category);
            toastText.text = FormatToastRichText(entry.message, entry.category);

            Canvas.ForceUpdateCanvases();
            toastText.ForceMeshUpdate();
            var viewport = toastText.transform.parent as RectTransform;
            float viewportWidth = viewport != null && viewport.rect.width > 10f ? viewport.rect.width : 464f;
            float textWidth = toastText.preferredWidth;
            toastText.rectTransform.sizeDelta = new Vector2(Mathf.Max(viewportWidth, textWidth + 8f), 28f);

            toastOverflow = Mathf.Max(0f, textWidth - viewportWidth + 12f);
            toastScrollDuration = toastOverflow > 0f ? toastOverflow / 52f : 0f;
            const float slideIn = 0.24f;
            toastPreHold = toastOverflow > 0f ? 1.15f : 0.70f;
            float postHold = toastOverflow > 0f ? 0.95f : (toastQueue.Count > 0 ? 0.75f : 1.95f);
            const float slideOut = 0.24f;
            toastTotalDuration = slideIn + toastPreHold + toastScrollDuration + postHold + slideOut;
            toastStartedAt = Time.unscaledTime;
            UpdateToast();
        }

        public void UpdateToast()
        {
            if (toastRoot == null || !toastRoot.activeSelf)
            {
                if (toastQueue.Count > 0 && toastRoot != null && Time.unscaledTime >= toastCooldownUntil)
                {
                    ShowToastImmediate(DequeueNextToast());
                }
                return;
            }
            float elapsed = Time.unscaledTime - toastStartedAt;
            if (elapsed >= toastTotalDuration)
            {
                activeToastText = string.Empty;
                activeToastPlain = string.Empty;
                if (toastQueue.Count == 0)
                {
                    lastEnqueuedToastText = string.Empty;
                    lastEnqueuedToastPlain = string.Empty;
                }
                toastRoot.SetActive(false);
                toastCooldownUntil = toastQueue.Count > 0 ? Time.unscaledTime + 0.08f : 0f;
                return;
            }

            const float slideIn = 0.24f;
            const float slideOut = 0.24f;
            float outStart = toastTotalDuration - slideOut;

            float y;
            float alpha;
            if (elapsed < slideIn)
            {
                float u = Mathf.Clamp01(elapsed / slideIn);
                float easeOut = 1f - (1f - u) * (1f - u) * (1f - u);
                y = Mathf.Lerp(-44f, 14f, easeOut);
                alpha = easeOut;
            }
            else if (elapsed >= outStart)
            {
                float u = Mathf.Clamp01((elapsed - outStart) / slideOut);
                float easeIn = u * u * u;
                y = Mathf.Lerp(14f, -44f, easeIn);
                alpha = 1f - easeIn;
            }
            else
            {
                y = 14f;
                alpha = 1f;
            }

            if (toastCanvasGroup != null)
                toastCanvasGroup.alpha = alpha;
            if (toastRoot.transform is RectTransform bannerRt)
                bannerRt.anchoredPosition = new Vector2(0f, y);

            if (toastText != null)
            {
                var viewport = toastText.transform.parent as RectTransform;
                float viewportWidth = viewport != null && viewport.rect.width > 10f ? viewport.rect.width : 464f;
                float x;
                if (toastOverflow <= 0f)
                {
                    x = Mathf.Max(0f, (viewportWidth - toastText.preferredWidth) * 0.5f);
                }
                else
                {
                    float scrollStart = slideIn + toastPreHold;
                    float scrollEnd = scrollStart + toastScrollDuration;
                    float t = toastScrollDuration > 0.001f ? Mathf.Clamp01((elapsed - scrollStart) / toastScrollDuration) : 1f;
                    x = elapsed <= scrollStart ? 0f : elapsed >= scrollEnd ? -toastOverflow : Mathf.Lerp(0f, -toastOverflow, t);
                }
                toastText.rectTransform.anchoredPosition = new Vector2(x, 0f);
            }
        }
    }
}
