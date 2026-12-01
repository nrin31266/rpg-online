using System.Collections.Generic;
using HuyenLo.Probes.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    public enum UtilityPopoverKind
    {
        None = 0,
        Quest = 1,
        Journey = 2,
        Settings = 3,
        Chat = 4
    }

    public sealed class ArenaUtilityPopovers : MonoBehaviour
    {
        [SerializeField] private ArenaUiRouter router;
        private bool built;
        private UtilityPopoverKind activeKind;
        private RectTransform frameRect;
        private TMP_Text titleText;
        private TMP_Text badgeText;
        private RectTransform contentHost;

        private readonly List<string> chatHistory = new List<string>
        {
            "[Hệ thống] Đấu Trường Thanh Trúc · Sân thử kinh tế & kỹ năng.",
            "[Gợi ý] Nhấn F3 mở DEV · I Túi · C Thuộc tính · K Kỹ năng."
        };
        private Button composeChat;
        private ScrollRect historyScroll;
        private TMP_Text historyText;
        private float currentScale = 1.0f;
        private float mockVolume = 0.8f;

        public UtilityPopoverKind ActiveKind => activeKind;

        public void Open(UtilityPopoverKind kind)
        {
            EnsureBuilt();
            activeKind = kind;
            RebuildContent();
            if (kind == UtilityPopoverKind.Chat)
            {
                composeChat.Select();
                OpenComposer();
            }
        }

        public void AppendSystemLog(string msg)
        {
            if (string.IsNullOrWhiteSpace(msg)) return;
            if (chatHistory.Count >= 24) chatHistory.RemoveAt(0);
            chatHistory.Add($"[Thông báo] {msg}");
            if (gameObject.activeSelf && activeKind == UtilityPopoverKind.Chat)
                RefreshChatHistory();
        }

        private void EnsureBuilt()
        {
            if (built) return;
            built = true;
            if (router == null) router = GetComponentInParent<ArenaUiRouter>();
            var theme = router.Theme;

            var bg = ArenaUiStyle.CreateSlicedImage("UtilityFrame", transform, theme.panel, 1.0f);
            frameRect = bg.rectTransform;
            frameRect.sizeDelta = new Vector2(560f, 440f);

            var banner = ArenaUiStyle.CreateSlicedImage("Banner", bg.transform, theme.banner, 1.0f);
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            banner.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            banner.rectTransform.anchoredPosition = new Vector2(0, -4);
            banner.rectTransform.sizeDelta = new Vector2(280, 36);
            titleText = ArenaUiStyle.CreateText("Title", banner.transform, theme, "Tiện Ích", 17f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, title: true, outlined: true);
            ArenaUiStyle.Stretch(titleText.rectTransform, 18, 4, 18, 4);

            var closeBtn = ArenaUiStyle.CreateButton("Close", bg.transform, theme, "", 32, 32, 13f, () => router.CloseTopModal());
            var crt = (RectTransform)closeBtn.transform;
            crt.anchorMin = crt.anchorMax = new Vector2(1, 1);
            crt.pivot = new Vector2(1, 1);
            crt.anchoredPosition = new Vector2(-14, -12);
            var xImg = ArenaUiStyle.CreateRect("X", closeBtn.transform).gameObject.AddComponent<Image>();
            xImg.sprite = theme.cross; xImg.rectTransform.sizeDelta = new Vector2(16, 16); xImg.raycastTarget = false;

            badgeText = ArenaUiStyle.CreateText("ModeBadge", bg.transform, theme, "", 12f, ArenaUiStyle.TextMuted, TextAlignmentOptions.Center);
            badgeText.rectTransform.anchorMin = new Vector2(0, 1); badgeText.rectTransform.anchorMax = new Vector2(1, 1);
            badgeText.rectTransform.pivot = new Vector2(0.5f, 1);
            badgeText.rectTransform.anchoredPosition = new Vector2(0, -34);
            badgeText.rectTransform.sizeDelta = new Vector2(-48, 22);

            var bodyBg = ArenaUiStyle.CreateSlicedImage("BodyBg", bg.transform, theme.hudSubpanel, 1.0f);
            ArenaUiStyle.Stretch(bodyBg.rectTransform, 22, 22, 22, 60);

            historyScroll = bodyBg.gameObject.AddComponent<ScrollRect>();
            historyScroll.horizontal = false;
            historyScroll.scrollSensitivity = 20f;
            bodyBg.gameObject.AddComponent<Selectable>().targetGraphic = bodyBg;
            var vp = ArenaUiStyle.CreateRect("Viewport", bodyBg.transform);
            ArenaUiStyle.Stretch(vp, 12, 10, 18, 10);
            vp.gameObject.AddComponent<RectMask2D>();
            historyScroll.viewport = vp;

            contentHost = ArenaUiStyle.CreateRect("Content", vp);
            contentHost.anchorMin = new Vector2(0, 1); contentHost.anchorMax = new Vector2(1, 1);
            contentHost.pivot = new Vector2(0.5f, 1);
            contentHost.offsetMin = Vector2.zero; contentHost.offsetMax = Vector2.zero;
            var vlg = contentHost.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(0, 0, 2, 4);
            vlg.spacing = 8; vlg.childControlWidth = true; vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
            contentHost.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            historyScroll.content = contentHost;

            composeChat = ArenaUiStyle.CreateButton("ComposeChat", bg.transform, theme, "Viết tin [E]", 126, 30, 13f, OpenComposer);
            var compose = (RectTransform)composeChat.transform;
            compose.anchorMin = compose.anchorMax = new Vector2(0.5f, 0f);
            compose.pivot = new Vector2(0.5f, 0f);
            compose.anchoredPosition = new Vector2(0f, 15f);
            composeChat.gameObject.SetActive(false);
        }

        private void RebuildContent()
        {
            if (!built) return;
            for (int i = contentHost.childCount - 1; i >= 0; i--)
            {
                var old = contentHost.GetChild(i).gameObject;
                old.SetActive(false);
                Destroy(old);
            }

            bool chat = activeKind == UtilityPopoverKind.Chat;
            frameRect.anchorMin = frameRect.anchorMax = new Vector2(0.5f, chat ? 0f : 0.5f);
            frameRect.pivot = new Vector2(0.5f, chat ? 0f : 0.5f);
            frameRect.anchoredPosition = new Vector2(0f, chat ? 64f : 0f);
            frameRect.sizeDelta = chat ? new Vector2(560f, 248f) : new Vector2(560f, 440f);
            ArenaUiStyle.Stretch((RectTransform)historyScroll.transform, 22, chat ? 54 : 22, 22, 60);
            historyScroll.GetComponent<Selectable>().enabled = chat;
            composeChat.gameObject.SetActive(chat);
            historyScroll.verticalNormalizedPosition = 1f;

            var theme = router.Theme;
            switch (activeKind)
            {
                case UtilityPopoverKind.Quest:
                    titleText.text = "Nhiệm Vụ & Chỉ Đường";
                    badgeText.text = "[Mô phỏng thử nghiệm · Chọn mục tiêu chỉ đường]";
                    AddSectionText(theme,
                        "• [Chính tuyến · Q6] Bái Sư Nhập Môn — Đạt Lv.5, chọn phái Kiếm hoặc Cung tại Phong Du / Diệp Lam.\n" +
                        "• [Chính tuyến · Q11] Huyền Diễm Cổ Ấn — Mở rương Cổ Ấn Cấm Địa nhận vũ khí Quý hiếm bậc III.\n" +
                        "• [Chính tuyến · Q12] Hạ Huyền Nham Cự Thú — Gây >= 10% sát thương Boss Lv.20 tại bờ sông.");
                    AddActionRow(theme,
                        ("Chỉ đường: Q6 Phong Du", () => { router.TrackedQuestIndex = 1; router.ShowQuestArrow = true; RebuildContent(); }),
                        ("Chỉ đường: Q12 Boss", () => { router.TrackedQuestIndex = 2; router.ShowQuestArrow = true; RebuildContent(); }));
                    AddActionRow(theme,
                        (router.HudView != null && router.HudView.IsTrackerExpanded ? "Thu gọn Tracker HUD" : "Mở Tracker HUD",
                            () => { router.HudView?.ToggleQuestTrackerExpanded(); RebuildContent(); }),
                        ("Đóng [Esc]", () => router.CloseTopModal()));
                    break;

                case UtilityPopoverKind.Journey:
                    titleText.text = "Hành Trình";
                    badgeText.text = "[Mô phỏng điểm Hành Trình P0 · Nguồn items-and-economy.md]";
                    AddSectionText(theme,
                        "Điểm Hành Trình dự kiến (Mock):\n" +
                        "• Quái thường (≥ 20% HP): 5 điểm / lượt\n" +
                        "• Quái Linh Biến: 100 điểm / lượt\n" +
                        "• Boss Thế Giới (≥ 10% HP): 500 điểm / Boss\n" +
                        "• Hoàn thành nhiệm vụ: 150 điểm · Chương: 300 điểm\n" +
                        "• Tỷ thí 1v1 (Hạo Vũ): 200 điểm / trận thắng");
                    AddActionRow(theme, ("Mở Nhân vật [C]", () => router.ToggleInventory(CharacterTab.Attributes)), ("Đóng [Esc]", () => router.CloseTopModal()));
                    break;

                case UtilityPopoverKind.Settings:
                    titleText.text = "Cài Đặt & Phím Tắt";
                    badgeText.text = $"Tỷ lệ giao diện hiện tại: {Mathf.RoundToInt(currentScale * 100f)}%";
                    bool attackToLock = router.Combat == null || router.Combat.AcquireMode == BambooProbeCombatSession.FocusAcquireMode.AttackToLock;
                    AddActionRow(theme,
                        ("UI 90%", () => SetScale(0.90f)),
                        ("UI 100%", () => SetScale(1.00f)),
                        ("UI 115%", () => SetScale(1.15f)));
                    AddActionRow(theme,
                        (attackToLock ? "Mục tiêu: Đánh mới giữ" : "Mục tiêu: Tự bắt gần nhất", () =>
                        {
                            if (router.Combat != null)
                            {
                                router.Combat.AcquireMode = attackToLock
                                    ? BambooProbeCombatSession.FocusAcquireMode.AutoProximity
                                    : BambooProbeCombatSession.FocusAcquireMode.AttackToLock;
                            }
                            RebuildContent();
                        }));
                    AddActionRow(theme,
                        ($"Mũi tên cuối map: {(router.ShowExitArrows ? "BẬT" : "TẮT")}", () => { router.ShowExitArrows = !router.ShowExitArrows; RebuildContent(); }),
                        ($"Mũi tên NV: {(router.ShowQuestArrow ? "BẬT" : "TẮT")}", () => { router.ShowQuestArrow = !router.ShowQuestArrow; RebuildContent(); }));
                    AddActionRow(theme,
                        ("Bật/Tắt Khu vực [M]", () => { router.HudView?.ToggleMapInfoVisible(); RebuildContent(); }),
                        ($"Âm lượng (Mock): {Mathf.RoundToInt(mockVolume * 100f)}%", () => { mockVolume = mockVolume <= 0.1f ? 1.0f : mockVolume - 0.3f; RebuildContent(); }));
                    AddSectionText(theme,
                        "Phím tắt chuẩn PC:\n" +
                        "• Di chuyển: A / D / Mũi tên · Nhảy: W / Space\n" +
                        "• Trong cửa sổ: Mũi tên chọn · E / Enter xác nhận · Esc quay lại\n" +
                        "• Chọn chiêu: 1 / 2 / 3 · Thi triển: E · Tự đánh: T / Shift+T\n" +
                        "• Đổi mục tiêu: Tab / Shift+Tab · Nhanh Máu/Linh/Ăn: 4 / 5 / R\n" +
                        "• Túi: I / B · Thuộc tính: C · Kỹ năng: K · Nhiệm vụ: Q · Khu vực: M · DEV: F3");
                    break;

                case UtilityPopoverKind.Chat:
                    titleText.text = "Kênh Trò Chuyện";
                    badgeText.text = "[Kênh Cục Bộ · Không gửi qua mạng ở bản thử]";
                    historyText = AddSectionText(theme, "");
                    RefreshChatHistory();
                    break;
            }
        }

        private void OpenComposer()
        {
            frameRect.anchoredPosition = new Vector2(0f, 151f);
            router.OpenEntryPrompt("Kênh trò chuyện", "", false, "Gửi [Enter]", message =>
            {
                if (string.IsNullOrEmpty(message)) return false;
                if (chatHistory.Count >= 24) chatHistory.RemoveAt(0);
                chatHistory.Add($"[Lữ khách] {message}");
                RefreshChatHistory();
                return true;
            }, () => frameRect.anchoredPosition = new Vector2(0f, 64f));
        }

        private void RefreshChatHistory()
        {
            if (historyText == null) return;
            historyText.text = string.Join("\n", chatHistory);
            Canvas.ForceUpdateCanvases();
            historyScroll.verticalNormalizedPosition = 0f;
        }

        private TMP_Text AddSectionText(ArenaUiTheme theme, string body)
        {
            var lbl = ArenaUiStyle.CreateText("Body", contentHost, theme, body, 13.5f, ArenaUiStyle.TextLight);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            return lbl;
        }

        private void AddActionRow(ArenaUiTheme theme, params (string label, System.Action action)[] items)
        {
            var row = ArenaUiStyle.CreateRect("Actions", contentHost);
            row.sizeDelta = new Vector2(0, 34);
            var rowLe = row.gameObject.AddComponent<LayoutElement>(); rowLe.minHeight = 34; rowLe.preferredHeight = 34;
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 8; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true;
            foreach (var it in items)
                ArenaUiStyle.CreateButton("Btn", row, theme, it.label, 140, 32, 13f, it.action);
        }

        private void SetScale(float scale)
        {
            currentScale = scale;
            var scaler = router.GetComponentInParent<CanvasScaler>();
            if (scaler != null)
                scaler.referenceResolution = new Vector2(1280f / scale, 720f / scale);
            router.ShowToast(true, $"Đã chỉnh tỷ lệ UI: {Mathf.RoundToInt(scale * 100f)}%");
            RebuildContent();
        }
    }
}
