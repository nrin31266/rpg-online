using System.Collections.Generic;
using System.Text;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Presentation;
using HuyenLo.Probes.Simulation;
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
        Chat = 4,
        Menu = 5,
        Hunt,
        Atlas,
        MapMenu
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
            "[Gợi ý] Nhấn F1–F8 / Alt+1–8 chuyển map nhanh · F9/Alt+0 Sân Test · F12 mở DEV · F Túi."
        };
        private Button composeChat;
        private ScrollRect historyScroll;
        private TMP_Text historyText;
        private float currentScale = 1.0f;

        ArenaUiTheme onlineTheme;
        System.Action closeOnline, settingsOnline;
        System.Action<BambooProbeInput.Shortcut> openOnline;
        System.Action<string> startOnline;
        BambooProbeMobDefinition[] onlineSpecies;
        System.Action<bool> setPriority, setRadius;
        bool priority, radius;

        public void OpenOnlineMenu(ArenaUiTheme theme, System.Action close, System.Action<BambooProbeInput.Shortcut> open)
        {
            onlineTheme = theme;
            closeOnline = close;
            openOnline = open;
            Open(UtilityPopoverKind.Menu);
        }

        public void OpenOnlineHunt(ArenaUiTheme theme, BambooProbeMobDefinition[] species,
            bool prioritize, bool showRadius, System.Action<bool> changePriority, System.Action<bool> changeRadius,
            System.Action<string> start, System.Action settings, System.Action close)
        {
            onlineTheme = theme;
            onlineSpecies = species;
            priority = prioritize;
            radius = showRadius;
            setPriority = changePriority;
            setRadius = changeRadius;
            startOnline = start;
            settingsOnline = settings;
            closeOnline = close;
            Open(UtilityPopoverKind.Hunt);
        }

        void Close() { if (closeOnline != null) closeOnline(); else router.CloseTopModal(); }

        public UtilityPopoverKind ActiveKind => activeKind;

        public void Open(UtilityPopoverKind kind)
        {
            if (kind == UtilityPopoverKind.MapMenu) kind = UtilityPopoverKind.Atlas;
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
            var theme = onlineTheme ? onlineTheme : router.Theme;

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

            var closeBtn = ArenaUiStyle.CreateButton("Close", bg.transform, theme, "", 32, 32, 13f, Close);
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

            composeChat = ArenaUiStyle.CreateButton("ComposeChat", bg.transform, theme, "Viết tin [1]", 126, 30, 13f, OpenComposer);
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
            bool isMenu = activeKind == UtilityPopoverKind.Menu;
            frameRect.anchorMin = frameRect.anchorMax = new Vector2(0.5f, chat ? 0f : 0.5f);
            frameRect.pivot = new Vector2(0.5f, chat ? 0f : 0.5f);
            frameRect.anchoredPosition = new Vector2(0f, chat ? 64f : 0f);
            frameRect.sizeDelta = activeKind == UtilityPopoverKind.Atlas ? new Vector2(840, 520) : isMenu ? new Vector2(310f, 454f) : chat ? new Vector2(560f, 248f) : new Vector2(560f, 440f);
            ArenaUiStyle.Stretch((RectTransform)historyScroll.transform, isMenu ? 18 : 22, chat ? 54 : 20, isMenu ? 18 : 22, 60);
            if (contentHost.TryGetComponent<VerticalLayoutGroup>(out var contentVlg))
                contentVlg.spacing = isMenu ? 6f : 8f;
            historyScroll.GetComponent<Selectable>().enabled = chat;
            composeChat.gameObject.SetActive(chat);
            historyScroll.verticalNormalizedPosition = 1f;

            var theme = onlineTheme ? onlineTheme : router.Theme;
            var control = router && router.Combat != null ? router.Combat.GetComponent<BambooProbeInput>() : null;
            switch (activeKind)
            {
                case UtilityPopoverKind.MapMenu:
                case UtilityPopoverKind.Atlas:
                    titleText.text = "Sơn hà Huyền Lộ";
                    var zones = router.Combat.GetComponent<ArenaMockZoneManager>();
                    var zone = zones.FindZone(zones.CurrentZoneId);
                    badgeText.text = "Đang ở " + zone.displayName + "   ·   Hình thoi vàng đánh dấu vị trí hiện tại";
                    var atlasHost = ArenaUiStyle.CreateRect("WorldChartHost", contentHost);
                    atlasHost.gameObject.AddComponent<LayoutElement>().preferredHeight = 268;
                    if (theme.worldMapSprite != null)
                    {
                        var backdrop = ArenaUiStyle.CreateRect("WorldBackdrop", atlasHost).gameObject.AddComponent<Image>();
                        ArenaUiStyle.Stretch(backdrop.rectTransform, 2f, 2f, 2f, 2f);
                        backdrop.sprite = theme.worldMapSprite;
                        backdrop.preserveAspect = false;
                        backdrop.raycastTarget = false;
                    }
                    var atlas = ArenaUiStyle.CreateRect("WorldChart", atlasHost);
                    ArenaUiStyle.Stretch(atlas);
                    atlas.gameObject.AddComponent<ArenaTravelChart>().Bind(router, ArenaTravelChart.Mode.World);
                    var local = ArenaUiStyle.CreateRect("ZoneChart", contentHost);
                    local.gameObject.AddComponent<LayoutElement>().preferredHeight = 76;
                    local.gameObject.AddComponent<ArenaTravelChart>().Bind(router, ArenaTravelChart.Mode.Local);
                    AddSectionText(theme, "<color=#ffda61>Vàng · Bạn</color>     <color=#74f19c>Lục · NPC</color>     <color=#ff5636>Đỏ · Hỏa</color>     <color=#47b3ff>Lam · Băng</color>     Viền sáng · Thủ lĩnh");
                    AddNamedActionRow(theme,
                        ("ToggleMiniMapBtn", router.HudView != null && router.HudView.MiniMapVisible ? "Ẩn bản đồ nhỏ" : "Hiện bản đồ nhỏ",
                            () => { router.HudView?.ToggleMiniMap(); RebuildContent(); }),
                        ("CloseAtlasBtn", "Đóng", () => router.CloseTopModal()));
                    break;
                case UtilityPopoverKind.Hunt:
                    titleText.text = "Thiên Biến Lệnh";
                    badgeText.text = "Tự di chuyển và đánh bằng chiêu đang chọn";
                    AddSectionText(theme, "Auto không đánh Thủ lĩnh (Boss), nhặt đồ của bạn trong vòng 3,5 m trước khi đi tiếp. Bật Săn Linh Biến để ưu tiên nhảy tới Linh Biến; tắt sẽ bỏ qua hoàn toàn Linh Biến.");
                    var seen = new HashSet<string>();
                    var speciesList = new List<(string id, string label)>();
                    bool bossPresent = false;
                    int targetRowIndex = 0;
                    void Target(string id, string label)
                    {
                        AddMenuOption(theme, targetRowIndex++, label, () =>
                        {
                            Close();
                            if (startOnline != null) startOnline(id);
                            else control.StartHunt(id);
                        });
                    }
                    void Consider(BambooProbeMobDefinition def)
                    {
                        if (!def) return;
                        if (def.boss) { bossPresent = true; return; }
                        if (!def.dummy && seen.Add(def.id)) speciesList.Add((def.id, def.displayName));
                    }
                    if (onlineSpecies != null)
                    {
                        foreach (var def in onlineSpecies) Consider(def);
                    }
                    else if (!router.Combat.InPractice && router.Combat.Mobs != null)
                    {
                        foreach (var m in router.Combat.Mobs) Consider(m.view?.Definition);
                    }
                    if (speciesList.Count > 1)
                        Target(null, bossPresent ? "Tất cả quái thường (trừ Thủ lĩnh)" : "Tất cả");
                    foreach (var entry in speciesList) Target(entry.id, entry.label);
                    frameRect.sizeDelta = new Vector2(560, Mathf.Min(480, 344 + targetRowIndex * 40));
                    if (speciesList.Count == 0) AddSectionText(theme, "Khu vực này không có quái thường để tự đánh.");
                    AddToggleRow(theme, "HuntLinhBien", "Săn Linh Biến (Bật: ưu tiên tele · Tắt: bỏ qua)",
                        setPriority != null ? priority : control.HuntLinhBienPriority, () =>
                        {
                            if (setPriority != null) setPriority(priority = !priority);
                            else control.HuntLinhBienPriority = !control.HuntLinhBienPriority;
                            RebuildContent();
                        });
                    AddToggleRow(theme, "LootCircle", "Hiện vòng nhặt đồ",
                        setRadius != null ? radius : control.ShowPickupRadius, () =>
                        {
                            if (setRadius != null) setRadius(radius = !radius);
                            else control.ShowPickupRadius = !control.ShowPickupRadius;
                            RebuildContent();
                        });
                    AddActionRow(theme, ("Cài đặt hồi phục", () =>
                    {
                        if (settingsOnline != null) settingsOnline();
                        else router.OpenUtility(UtilityPopoverKind.Settings);
                    }), ("Đóng", Close));
                    break;
                case UtilityPopoverKind.Menu:
                    titleText.text = "Menu";
                    badgeText.text = "Mũi tên chọn · 1 / Enter mở · 2 / Esc đóng";
                    AddMenuOption(theme, 0, "Hành trang [F]", () => { if (openOnline != null) openOnline(BambooProbeInput.Shortcut.Gear); else router.ToggleInventory(CharacterTab.Gear); });
                    AddMenuOption(theme, 1, "Thuộc tính [C]", () => { if (openOnline != null) openOnline(BambooProbeInput.Shortcut.Attributes); else router.ToggleInventory(CharacterTab.Attributes); });
                    AddMenuOption(theme, 2, "Kỹ năng [K]", () => { if (openOnline != null) openOnline(BambooProbeInput.Shortcut.Skills); else router.ToggleInventory(CharacterTab.Skills); });
                    AddMenuOption(theme, 3, "Nhiệm vụ [Q]", () => { if (openOnline != null) openOnline(BambooProbeInput.Shortcut.Quest); else router.OpenUtility(UtilityPopoverKind.Quest); });
                    AddMenuOption(theme, 4, "Hành trình [J]", () => { if (openOnline != null) openOnline(BambooProbeInput.Shortcut.Journey); else router.OpenUtility(UtilityPopoverKind.Journey); });
                    AddMenuOption(theme, 5, "Bản đồ [M]", () => { if (openOnline != null) openOnline(BambooProbeInput.Shortcut.Atlas); else router.OpenUtility(UtilityPopoverKind.Atlas); });
                    AddMenuOption(theme, 6, "Trò chuyện [H]", () => { if (openOnline != null) openOnline(BambooProbeInput.Shortcut.Chat); else router.OpenUtility(UtilityPopoverKind.Chat); });
                    AddMenuOption(theme, 7, "Cài đặt [O]", () => { if (openOnline != null) openOnline(BambooProbeInput.Shortcut.Settings); else router.OpenUtility(UtilityPopoverKind.Settings); });
                    if (openOnline != null) break;
                    AddMenuOption(theme, 8, "Tự sát (Thoát kẹt)", () => router.TriggerSelfDefeat());
                    AddMenuOption(theme, 9, "Về màn hình chính", () => router.OpenStartMenu(forceLanding: true));
                    break;

                case UtilityPopoverKind.Quest:
                    titleText.text = "Nhiệm Vụ [Q]";
                    var questSession = router.QuestSession ?? FindAnyObjectByType<QuestSession>();
                    if (questSession != null && questSession.Machine != null)
                    {
                        int playerLevel = router.Combat != null ? router.Combat.PlayerLevel : 1;
                        int playerClass = router.Combat != null ? router.Combat.PlayerClass : questSession.Machine.SelectedClassId;
                        bool hasTarget = questSession.TryResolveQuestTarget(out _, out string qLabel, out string directionHint);
                        badgeText.text = hasTarget
                            ? $"Hướng dẫn: {qLabel} · {directionHint}"
                            : "Nhật ký hành trình Q1–Q12";

                        BuildFeaturedQuestGuide(theme, questSession.Machine, playerLevel, playerClass, hasTarget, qLabel, directionHint);
                        BuildQuestCatalogListing(theme, questSession.Machine, playerLevel);
                    }
                    else
                    {
                        badgeText.text = "Nhật ký nhiệm vụ Q1–Q12";
                        AddSectionText(theme, "Chưa kết nối QuestSession trong cảnh hiện tại.");
                    }
                    AddActionRow(theme,
                        (router.ShowQuestArrow ? "Ẩn mũi tên NV" : "Hiện mũi tên NV",
                            () => { router.ShowQuestArrow = !router.ShowQuestArrow; RebuildContent(); }),
                        (router.HudView != null && router.HudView.IsTrackerExpanded ? "Thu gọn Tracker" : "Mở Tracker",
                            () => { router.HudView?.ToggleQuestTrackerExpanded(); RebuildContent(); }),
                        ("Đóng [2]", () => router.CloseTopModal()));
                    break;

                case UtilityPopoverKind.Journey:
                {
                    var econ = router.Economy;
                    int pts = econ != null ? econ.JourneyPoints : 0;
                    titleText.text = "Hành Trình";
                    badgeText.text = $"Tổng điểm Hành Trình: {pts:N0} điểm";
                    AddSectionText(theme,
                        $"Thành tích trong phiên:\n" +
                        $"• Quái thường: {econ?.JourneyNormalKills ?? 0} lượt (+5 điểm/lượt)\n" +
                        $"• Quái Linh Biến: {econ?.JourneyLinhBienKills ?? 0} lượt (+100 điểm/lượt)\n" +
                        $"• Boss Thế Giới: {econ?.JourneyBossKills ?? 0} lần (+500 điểm/lần)\n" +
                        $"• Nhiệm vụ / Chương: {econ?.JourneyQuestsCompleted ?? 0} NV · {econ?.JourneyChaptersCompleted ?? 0} chương (+150/+300 điểm)\n" +
                        $"• Tỷ thí 1v1 (Hạo Vũ): {econ?.JourneyPvpWins ?? 0} trận thắng (+200 điểm)");
                    AddActionRow(theme, ("Mở Nhân vật [C]", () => router.ToggleInventory(CharacterTab.Attributes)), ("Đóng [2]", () => router.CloseTopModal()));
                    break;
                }

                case UtilityPopoverKind.Settings:
                    titleText.text = "Cài Đặt & Phím Tắt";
                    badgeText.text = $"Tỷ lệ giao diện: {Mathf.RoundToInt(currentScale * 100f)}% · Nhấn để bật/tắt";
                    bool keepInPack = router.Combat != null && router.Combat.KeepTargetInPack;
                    float masterVolume = AudioPreferences.MasterVolume;

                    if (control != null)
                    {
                        AddSectionHeader(theme, "Tự hồi phục · Tạm ngưng khi tỷ thí");
                        void Threshold(string label, int value, System.Action<int> set)
                        {
                            (string, bool, System.Action) Choice(int n) =>
                                (n == 0 ? "Tắt" : n + "%", value == n, () => { set(n); RebuildContent(); });
                            AddOptionPillsRow(theme, label, Choice(0), Choice(20), Choice(30), Choice(40), Choice(50), Choice(60), Choice(80));
                        }
                        Threshold("HP dưới", control.AutoHpPercent, n => control.AutoHpPercent = n);
                        Threshold("MP dưới", control.AutoMpPercent, n => control.AutoMpPercent = n);
                        AddToggleRow(theme, "Eat", "Ăn khi hết hiệu lực", control.AutoFood,
                            () => { control.AutoFood = !control.AutoFood; RebuildContent(); });
                        AddToggleRow(theme, "ShowRadius", "Hiện vòng nhặt đồ khi Auto", control.ShowPickupRadius,
                            () => { control.ShowPickupRadius = !control.ShowPickupRadius; RebuildContent(); });
                    }
                    AddSectionHeader(theme, "Giao diện & Âm thanh");
                    DesktopDisplayOptions.Create(contentHost, theme, true);
                    AddOptionPillsRow(theme, "Tỷ lệ UI",
                        ("90%", Mathf.Approximately(currentScale, 0.90f), () => SetScale(0.90f)),
                        ("100%", Mathf.Approximately(currentScale, 1.00f), () => SetScale(1.00f)),
                        ("115%", Mathf.Approximately(currentScale, 1.15f), () => SetScale(1.15f)));
                    AddOptionPillsRow(theme, "Âm lượng",
                        ("0%", masterVolume <= 0.05f, () => SetMasterVolume(0f)),
                        ("40%", Mathf.Abs(masterVolume - 0.4f) < 0.08f, () => SetMasterVolume(0.4f)),
                        ("70%", Mathf.Abs(masterVolume - 0.7f) < 0.08f, () => SetMasterVolume(0.7f)),
                        ("100%", masterVolume >= 0.95f, () => SetMasterVolume(1.0f)));
                    AddToggleRow(theme, "ToggleAudioMute", "Tắt tiếng (giữ mức âm lượng)", AudioPreferences.IsMuted, () =>
                    {
                        AudioPreferences.SetMuted(!AudioPreferences.IsMuted);
                        RebuildContent();
                    });
                    AddOptionPillsRow(theme, "Khôi phục âm thanh", ("Mặc định", false, () =>
                    {
                        AudioPreferences.ResetToDefaults();
                        RebuildContent();
                    }));

                    AddSectionHeader(theme, "Chiến đấu & Hiển thị");
                    AddToggleRow(theme, "ToggleKeepPack", "Giữ mục tiêu khi đánh bầy", keepInPack, () =>
                    {
                        if (router.Combat != null)
                            router.Combat.KeepTargetInPack = !keepInPack;
                        RebuildContent();
                    });
                    AddToggleRow(theme, "ToggleExitArrows", "Mũi tên cuối map", router.ShowExitArrows, () =>
                    {
                        router.ShowExitArrows = !router.ShowExitArrows;
                        RebuildContent();
                    });
                    AddToggleRow(theme, "ToggleQuestArrow", "Mũi tên nhiệm vụ", router.ShowQuestArrow, () =>
                    {
                        router.ShowQuestArrow = !router.ShowQuestArrow;
                        RebuildContent();
                    });
                    AddToggleRow(theme, "ToggleMapCard", "Thẻ thông tin khu vực",
                        router.HudView != null && router.HudView.IsMapInfoVisible, () =>
                    {
                        router.HudView?.ToggleMapInfoVisible();
                        RebuildContent();
                    });

                    AddSectionHeader(theme, "Phím tắt chuẩn PC");
                    AddSectionText(theme,
                        "• Di chuyển: A / D / Mũi tên · Nhảy 2 nhịp: W / Space / Lên · Chìm nước: S / Xuống\n" +
                        "• Đánh / Tương tác NPC: E hoặc Enter · Tự đánh áp sát: T · Đứng yên: Shift+T\n" +
                        "• Trong bảng: Mũi tên chọn · 1 / Enter xác nhận · 2 quay lại · Esc đóng hết\n" +
                        "• Mở Menu nhanh: 1 (khi không mở bảng) · Khóa/đổi mục tiêu: Tab / Shift+Tab\n" +
                        "• Chọn chiêu: 3 / 4 / 5 · Dùng nhanh Máu / Linh lực / Ăn: 6 / 7 / R\n" +
                        "• Phím nhanh: F/B Túi · C Thuộc tính · K Kỹ năng · Q NV · J Hành trình · G Auto · M Bản đồ · H Chat · O Cài đặt · F11 Toàn màn hình · F12/` DEV\n" +
                        "• Auto chọn loài và nhặt đồ · Bản đồ xem toàn tuyến · Bản đồ nhỏ theo dõi vị trí");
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
                string speaker = string.IsNullOrEmpty(router.ActiveCharacterName) ? "Lữ khách" : router.ActiveCharacterName;
                chatHistory.Add($"[{speaker}] {message}");
                RefreshChatHistory();
                var worldHud = router?.WorldHud ?? FindAnyObjectByType<ArenaWorldHudOverlay>();
                worldHud?.ShowPlayerSpeech(message, 5f);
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

        private void AddMenuOption(ArenaUiTheme theme, int index, string label, System.Action action)
        {
            var btn = ArenaUiStyle.CreateButton($"MenuOption_{index}", contentHost, theme, label, 260, 34, 13.5f, action);
            var le = btn.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 34f;
            le.preferredHeight = 34f;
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

        private void AddNamedActionRow(ArenaUiTheme theme, params (string name, string label, System.Action action)[] items)
        {
            var row = ArenaUiStyle.CreateRect("Actions", contentHost);
            row.sizeDelta = new Vector2(0, 34);
            var rowLe = row.gameObject.AddComponent<LayoutElement>(); rowLe.minHeight = 34; rowLe.preferredHeight = 34;
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 8; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true;
            foreach (var it in items)
                ArenaUiStyle.CreateButton(it.name, row, theme, it.label, 140, 32, 13f, it.action);
        }

        private void AddSectionHeader(ArenaUiTheme theme, string title)
        {
            var hdr = ArenaUiStyle.CreateRect("SectionHeader", contentHost);
            var hLe = hdr.gameObject.AddComponent<LayoutElement>();
            hLe.minHeight = 20f;
            hLe.preferredHeight = 20f;
            var txt = ArenaUiStyle.CreateText("Label", hdr, theme, title, 12.5f, ArenaUiStyle.TextGold, TextAlignmentOptions.BottomLeft, bold: true);
            ArenaUiStyle.Stretch(txt.rectTransform, 2, 2, 2, 0);
            var line = ArenaUiStyle.CreateRect("Line", hdr).gameObject.AddComponent<Image>();
            line.color = new Color(0.72f, 0.58f, 0.34f, 0.45f);
            line.raycastTarget = false;
            line.rectTransform.anchorMin = new Vector2(0f, 0f);
            line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.pivot = new Vector2(0.5f, 0f);
            line.rectTransform.anchoredPosition = Vector2.zero;
            line.rectTransform.sizeDelta = new Vector2(0f, 1f);
        }

        private void AddOptionPillsRow(ArenaUiTheme theme, string label, params (string text, bool active, System.Action onClick)[] pills)
        {
            var card = ArenaUiStyle.CreateRect("OptionRow", contentHost).gameObject.AddComponent<Image>();
            card.color = new Color(0.14f, 0.12f, 0.18f, 0.90f);
            card.raycastTarget = false;
            var cardLe = card.gameObject.AddComponent<LayoutElement>();
            cardLe.minHeight = 34f;
            cardLe.preferredHeight = 34f;

            var hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 8, 4, 4);
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            var lbl = ArenaUiStyle.CreateText("Label", card.transform, theme, label, 13f, ArenaUiStyle.TextLight, TextAlignmentOptions.MidlineLeft);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            foreach (var p in pills)
            {
                var btn = ArenaUiStyle.CreateButton("Pill", card.transform, theme, p.text, 54f, 26f, 11.5f, p.onClick);
                var pLe = btn.gameObject.AddComponent<LayoutElement>();
                pLe.minWidth = pills.Length >= 7 ? 46f : 50f;
                pLe.preferredWidth = pills.Length >= 7 ? 48f : 54f;
                pLe.flexibleWidth = 0f;
                if (btn.image != null)
                    btn.image.color = p.active ? new Color(0.32f, 0.88f, 0.56f, 1f) : new Color(0.70f, 0.68f, 0.75f, 0.85f);
                var pillTxt = btn.GetComponentInChildren<TMP_Text>();
                if (pillTxt != null)
                    pillTxt.color = p.active ? ArenaUiStyle.TextGold : ArenaUiStyle.TextMuted;
            }
        }

        private void AddToggleRow(ArenaUiTheme theme, string name, string label, bool isOn, System.Action onToggle)
        {
            var card = ArenaUiStyle.CreateRect(name + "_Row", contentHost).gameObject.AddComponent<Image>();
            card.color = new Color(0.14f, 0.12f, 0.18f, 0.90f);
            card.raycastTarget = false;
            var cardLe = card.gameObject.AddComponent<LayoutElement>();
            cardLe.minHeight = 34f;
            cardLe.preferredHeight = 34f;

            var hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 8, 4, 4);
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            var lbl = ArenaUiStyle.CreateText("Label", card.transform, theme, label, 13f, ArenaUiStyle.TextLight, TextAlignmentOptions.MidlineLeft);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var pillBg = ArenaUiStyle.CreateRect(name, card.transform).gameObject.AddComponent<Image>();
            pillBg.color = isOn ? new Color(0.14f, 0.48f, 0.28f, 1f) : new Color(0.24f, 0.20f, 0.27f, 1f);
            var btn = pillBg.gameObject.AddComponent<Button>();
            btn.targetGraphic = pillBg;
            if (onToggle != null) btn.onClick.AddListener(() => onToggle());

            var bLe = pillBg.gameObject.AddComponent<LayoutElement>();
            bLe.minWidth = 82f;
            bLe.preferredWidth = 82f;
            bLe.flexibleWidth = 0f;

            var pillHlg = pillBg.gameObject.AddComponent<HorizontalLayoutGroup>();
            pillHlg.padding = new RectOffset(8, 8, 2, 2);
            pillHlg.spacing = 5f;
            pillHlg.childAlignment = TextAnchor.MiddleCenter;
            pillHlg.childControlWidth = true;
            pillHlg.childControlHeight = true;
            pillHlg.childForceExpandWidth = false;
            pillHlg.childForceExpandHeight = false;

            Sprite badge = isOn ? theme?.check : theme?.cross;
            if (badge != null)
            {
                var ic = ArenaUiStyle.CreateRect("Icon", pillBg.transform).gameObject.AddComponent<Image>();
                ic.sprite = badge;
                ic.preserveAspect = true;
                ic.raycastTarget = false;
                var icLe = ic.gameObject.AddComponent<LayoutElement>();
                icLe.minWidth = icLe.preferredWidth = 12f;
                icLe.minHeight = icLe.preferredHeight = 12f;
            }

            var stateTxt = ArenaUiStyle.CreateText("State", pillBg.transform, theme, isOn ? "BẬT" : "TẮT", 12f,
                isOn ? ArenaUiStyle.TextGreen : ArenaUiStyle.TextMuted, TextAlignmentOptions.Center, bold: true, outlined: true);
            stateTxt.gameObject.AddComponent<LayoutElement>().minHeight = 20f;
        }

        private void BuildFeaturedQuestGuide(
            ArenaUiTheme theme,
            QuestStateMachine machine,
            int playerLevel,
            int playerClass,
            bool hasTarget,
            string targetLabel,
            string directionHint)
        {
            var focus = router.QuestSession.FindPriorityQuest(playerLevel, out var focusState);
            if (focus == null)
            {
                AddSectionHeader(theme, "Mục tiêu hiện tại");
                AddSectionText(theme, router.QuestSession.GetHudTrackerBody());
                return;
            }

            string optTag = focus.isOptional ? " [Tùy chọn]" : "";
            string stateLabel = focusState == QuestState.ReadyToTurnIn
                ? "<color=#7ee39b>[Sẵn sàng trả]</color>"
                : focusState == QuestState.InProgress
                    ? "<color=#ffe07a>[Đang thực hiện]</color>"
                    : "<color=#ffe07a>[Có thể nhận]</color>";

            AddSectionHeader(theme, $"Đang theo dõi · {focus.title}{optTag}");

            var sb = new StringBuilder();
            sb.Append($"• Trạng thái: {stateLabel}");
            if (focusState == QuestState.InProgress && focus.steps != null && focus.steps.Length > 0)
            {
                int stepIdx = Mathf.Clamp(machine.GetActiveStepIndex(focus.id), 0, focus.steps.Length - 1);
                var step = focus.id == "Q11" && stepIdx >= 3 ? router.QuestSession.NextSeal() : focus.steps[stepIdx];
                int prog = machine.GetStepProgress(focus.id);
                string countStr = step.requiredCount > 1 ? $" ({prog}/{step.requiredCount})" : "";
                sb.Append($"\n• Bước kế tiếp: <b>{step.summary}{countStr}</b>");
            }
            else if (focusState == QuestState.ReadyToTurnIn)
            {
                sb.Append("\n• Bước kế tiếp: <b>Quay về gặp NPC để trả nhiệm vụ</b>");
            }
            else if (focusState == QuestState.Available)
            {
                sb.Append($"\n• Bước kế tiếp: <b>Gặp NPC để nhận nhiệm vụ (Lv.{focus.requiredLevel})</b>");
            }

            if (hasTarget)
                sb.Append($"\n• Hướng dẫn: <color=#7de2e2>{targetLabel}</color> — <color=#ffe07a>{directionHint}</color>");

            string rewardText = FormatQuestRewardSummary(focus.reward, playerClass, router?.Economy?.Catalog);
            if (!string.IsNullOrEmpty(rewardText))
                sb.Append($"\n• Phần thưởng: <color=#7ee39b>{rewardText}</color>");

            AddSectionText(theme, sb.ToString());
        }

        public static string FormatQuestRewardSummary(QuestRewardDefinition reward, int playerClass, ArenaItemCatalog catalog,
            bool includeItems = true, bool includeClassKit = true)
        {
            if (reward == null) return string.Empty;
            var parts = new List<string>(4);
            if (reward.catchUpTargetLevel > 0)
                parts.Add(reward.exp > 0
                    ? $"Tối thiểu {reward.exp:N0} EXP, bù đến cấp {reward.catchUpTargetLevel}"
                    : $"Bù EXP đến cấp {reward.catchUpTargetLevel}");
            else if (reward.exp > 0)
                parts.Add($"+{reward.exp:N0} EXP");

            if (reward.gold > 0)
                parts.Add($"+{reward.gold:N0} Vàng");

            if (includeItems && reward.itemIds != null)
            {
                for (int i = 0; i < reward.itemIds.Length; i++)
                {
                    string itemId = reward.itemIds[i];
                    if (string.IsNullOrEmpty(itemId)) continue;
                    int qty = reward.itemQuantities != null && i < reward.itemQuantities.Length ? Mathf.Max(1, reward.itemQuantities[i]) : 1;
                    string itemName = catalog?.Get(itemId)?.displayName ?? itemId;
                    parts.Add(qty > 1 ? $"{itemName} ×{qty}" : itemName);
                }
            }

            if (!includeClassKit) return string.Join(" · ", parts);
            if (playerClass == 0 && !string.IsNullOrEmpty(reward.classRewardSwordItemId))
            {
                parts.Add("Vũ khí và bí kíp theo phái");
                return string.Join(" · ", parts);
            }
            string clsItem = playerClass == 2 ? reward.classRewardBowItemId : reward.classRewardSwordItemId;
            if (!string.IsNullOrEmpty(clsItem))
                parts.Add(catalog?.Get(clsItem)?.displayName ?? clsItem);

            string clsManual = playerClass == 2 ? reward.classRewardManualBowItemId : reward.classRewardManualSwordItemId;
            if (!string.IsNullOrEmpty(clsManual))
                parts.Add(catalog?.Get(clsManual)?.displayName ?? clsManual);

            return string.Join(" · ", parts);
        }

        private void BuildQuestCatalogListing(ArenaUiTheme theme, QuestStateMachine machine, int playerLevel)
        {
            var activeSb = new StringBuilder();
            var availableSb = new StringBuilder();
            var completedSb = new StringBuilder();
            int completedCount = 0;

            for (int i = 0; i < QuestCatalog.All.Length; i++)
            {
                var def = QuestCatalog.All[i];
                var state = machine.GetQuestState(def.id, playerLevel);
                string optTag = def.isOptional ? " [Tùy chọn]" : "";
                if (state == QuestState.InProgress || state == QuestState.ReadyToTurnIn)
                {
                    if (activeSb.Length > 0) activeSb.Append('\n');
                    string statusTag = state == QuestState.ReadyToTurnIn ? "<color=#7ee39b>[Sẵn sàng trả]</color>" : "<color=#ffe07a>[Đang làm]</color>";
                    activeSb.Append($"• {statusTag} {def.title}{optTag}");
                }
                else if (state == QuestState.Available)
                {
                    if (availableSb.Length > 0) availableSb.Append('\n');
                    availableSb.Append($"• <color=#ffe07a>[!]</color> {def.title}{optTag} (Lv.{def.requiredLevel})");
                }
                else if (state == QuestState.Completed)
                {
                    completedCount++;
                    if (completedSb.Length > 0) completedSb.Append(", ");
                    completedSb.Append(def.title);
                }
            }

            if (activeSb.Length > 0)
            {
                AddSectionHeader(theme, "Nhiệm vụ đang thực hiện");
                AddSectionText(theme, activeSb.ToString());
            }
            if (availableSb.Length > 0)
            {
                AddSectionHeader(theme, "Có thể nhận");
                AddSectionText(theme, availableSb.ToString());
            }
            if (completedCount > 0)
            {
                AddSectionHeader(theme, $"Đã hoàn thành ({completedCount}/{QuestCatalog.All.Length})");
                AddSectionText(theme, completedSb.ToString());
            }
        }

        private void SetMasterVolume(float value)
        {
            AudioPreferences.SetMasterVolume(value);
            RebuildContent();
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
