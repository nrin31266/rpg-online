using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static HuyenLo.Probes.UI.ArenaUiStyle;
using Shortcut = HuyenLo.Probes.BambooProbeInput.Shortcut;

namespace HuyenLo.Probes.Network
{
    public sealed partial class FishNetRuntimeBridge
    {
        sealed partial class EconomyHud
        {
            Shortcut window;
            bool journal => window == Shortcut.Quest;
            RectTransform mini, pickupRange;
            int inspectingSkill;
            bool logout, showShortcuts;

            void DrawPickupRange()
            {
                bool visible = bridge.preferences.showRange && bridge.combat.Hunting && !Open &&
                    !bridge.hud.Inspecting && !InArena;
                if (visible && !pickupRange)
                {
                    pickupRange = CreateRect("OnlinePickupRange", canvas);
                    Stretch(pickupRange);
                    pickupRange.SetAsFirstSibling();
                    pickupRange.gameObject.AddComponent<Canvas>();
                    pickupRange.gameObject.AddComponent<ArenaTravelChart>().BindPickupRange(
                        Zone.id, Zone.avatar.transform, bridge.view);
                }
                if (pickupRange && pickupRange.gameObject.activeSelf != visible)
                    pickupRange.gameObject.SetActive(visible);
            }

            void CreateNavigation()
            {
                if (bridge.sharedHud)
                {
                    var hud = bridge.sharedHud;
                    hud.BindOnline(Zone.theme, ArenaStartMenuWindow.ResolveZoneDisplayName(Zone.id), InArena,
                        bridge.combat.CanHunt, OpenShortcut,
                        ToggleDiagnostics, bridge.combat.CastSlot,
                        slot => Use(slot == 0 ? Economy.ItemCategory.HpPotion :
                            slot == 1 ? Economy.ItemCategory.MpPotion : Economy.ItemCategory.Food));
                    hud.gameObject.SetActive(true);
                    if (hud.MiniChart)
                    {
                        bridge.combat.BindMinimap(hud.MiniChart);
                        mini = hud.MiniFrame;
                        return;
                    }
                }
                var menu = Btn(canvas, "Menu", -51, -26, 86, () => ToggleWindow(Shortcut.Settings));
                var rect = (RectTransform)menu.transform;
                rect.anchorMin = rect.anchorMax = Vector2.one;
                mini = CreateRect("Minimap", canvas);
                mini.anchorMin = mini.anchorMax = Vector2.one;
                mini.anchoredPosition = new Vector2(-113, -102);
                mini.sizeDelta = new Vector2(206, 98);
                mini.gameObject.AddComponent<Image>().color = new Color(.05f, .07f, .11f, .76f);
                mini.gameObject.AddComponent<Button>().onClick.AddListener(() => ToggleWindow(Shortcut.Atlas));
                Label(mini, ArenaStartMenuWindow.ResolveZoneDisplayName(Zone.id) + " [M]", 0, 34, 204, 24, 14, TextGold);
                LocalMap(mini, 0, -11, 192, 65);
            }

            void OpenShortcut(Shortcut key)
            {
                if (modal || Editing || showDeath || Open || bridge.hud.Inspecting) return;
                if (key == Shortcut.Chat) OpenChat();
                else if (key == Shortcut.Hunt) bridge.combat.ToggleHunt();
                else ToggleWindow(key);
            }

            void LocalMap(Transform parent, float x, float y, float width, float height)
            {
                var map = CreateRect("LocalMap", parent);
                map.anchoredPosition = new Vector2(x, y);
                map.sizeDelta = new Vector2(width, height);
                bridge.combat.BindMinimap(map.gameObject.AddComponent<ArenaTravelChart>());
            }

            void CloseWindow()
            {
                if (dialogue)
                {
                    dialogue.gameObject.SetActive(false);
                    Destroy(dialogue.gameObject);
                    dialogue = null;
                }
                window = Shortcut.None;
                logout = showShortcuts = false;
                overlay.gameObject.SetActive(false);
            }

            void ToggleWindow(Shortcut next)
            {
                if (modal || Editing || showDeath || bridge.hud.Inspecting) return;
                if (Open && next == window) { CloseWindow(); return; }
                if (dialogue) CloseWindow();
                bridge.combat.StopHunt();
                CloseChat();
                window = next;
                journalEntry = null;
                logout = showShortcuts = false;
                bridge.hud.Focus(0);
                overlay.gameObject.SetActive(true);
                overlay.SetAsLastSibling();
                if (next == Shortcut.Gear)
                {
                    shop = Nearby();
                    SelectTab(0);
                    return;
                }
                if (next == Shortcut.Skills) inspectingSkill = Mathf.Max(0, bridge.combat.SelectedSkill);
                Render();
            }

            bool Navigate(Keyboard keys)
            {
                if (keys.escapeKey.wasPressedThisFrame)
                {
                    if (Open) CloseWindow();
                    else if (bridge.hud.Focused == 0) ToggleWindow(Shortcut.Settings);
                    else return false;
                    return true;
                }
                var key = BambooProbeInput.ReadShortcut(keys);
                if (keys.iKey.wasPressedThisFrame) key = Shortcut.Gear;
                if (key is Shortcut.None or Shortcut.Chat or Shortcut.Hunt) return false;
                ToggleWindow(key);
                return true;
            }

            static readonly int[] Thresholds = { 0, 20, 30, 40, 50, 60, 80 };
            static readonly int[] Scales = { 90, 100, 115 };
            static readonly int[] Volumes = { 0, 40, 70, 100 };

            void OptionRow(string title, float y, int[] choices, int value, System.Action<int> apply)
            {
                Label(frame, title, -242, y, 182, 36, 16, TextGold).alignment = TMPro.TextAlignmentOptions.Left;
                var buttons = new Button[choices.Length];
                float width = 486f / buttons.Length;
                void Select(int selected)
                {
                    for (int n = 0; n < choices.Length; n++)
                        SetTabActive(buttons[n], Zone.theme, choices[n] == selected);
                }
                for (int i = 0; i < choices.Length; i++)
                {
                    int choice = choices[i];
                    var b = CreateTabButton(title + choice, frame, Zone.theme, choice == 0 ? "Tắt" : choice + "%",
                        width - 4, 33, 15, () => { apply(choice); Select(choice); });
                    ((RectTransform)b.transform).anchoredPosition = new Vector2(-146 + width * (i + .5f), y);
                    buttons[i] = b;
                }
                Select(value);
            }

            void ToggleOption(string title, float x, float y, bool enabled, System.Action<bool> apply)
            {
                var b = CreateTabButton(title, frame, Zone.theme, title, 327, 34, 15);
                ((RectTransform)b.transform).anchoredPosition = new Vector2(x, y);
                var caption = b.GetComponentInChildren<TMPro.TMP_Text>();
                void Refresh()
                {
                    caption.text = title + (enabled ? "  ·  Bật" : "  ·  Tắt");
                    SetTabActive(b, Zone.theme, enabled);
                }
                b.onClick.AddListener(() => { enabled = !enabled; apply(enabled); Refresh(); });
                Refresh();
            }

            void RenderSettings()
            {
                var options = bridge.preferences;
                Btn(frame, showShortcuts ? "Cài đặt" : "Phím tắt", -270, 189, 148, () =>
                {
                    showShortcuts = !showShortcuts;
                    logout = false;
                    Render();
                });
                if (showShortcuts)
                {
                    Label(frame, "A/D hoặc trái/phải  Đi     W/Space hoặc lên  Nhảy     S hoặc xuống  Lặn\n" +
                        "F/B  Túi     C  Thuộc tính     K  Kỹ năng     Q  Nhiệm vụ     J  Hành trình\n" +
                        "M  Bản đồ     G  Tự săn     T  Tự đánh     H  Chat     V  Tỷ thí\n" +
                        "E / Enter  Tương tác     6 / 7  Dùng bình     R  Ăn\n" +
                        "O  Tùy chọn     F11  Toàn màn hình     F12  Chẩn đoán và báo lỗi", 0, 82, 708, 138, 16, Color.white);
                    return;
                }
                Label(frame, "Tự hồi phục  ·  Tạm ngưng khi tỷ thí", 0, 148, 680, 30, 16, TextGold);
                OptionRow("HP dưới", 114, Thresholds, options.hpPercent, n => options.hpPercent = n);
                OptionRow("MP dưới", 76, Thresholds, options.mpPercent, n => options.mpPercent = n);
                ToggleOption("Ăn khi hết hiệu lực", -170, 38, options.autoFood, on => options.autoFood = on);
                ToggleOption("Vòng nhặt đồ khi tự săn", 170, 38, options.showRange, on => options.showRange = on);
                OptionRow("Tỷ lệ giao diện", 0, Scales, options.scale, n =>
                {
                    options.scale = n;
                    bridge.hud.SetScale(n);
                });
                OptionRow("Âm lượng", -38, Volumes, Mathf.RoundToInt(AudioListener.volume * 100),
                    n => AudioListener.volume = n / 100f);
                ToggleOption("Bản đồ nhỏ", -170, -76, !options.hideMap, on =>
                {
                    options.hideMap = !on;
                    mini.gameObject.SetActive(on);
                });
                ToggleOption("Mũi tên nhiệm vụ", 170, -76, !options.hideGuide, on => options.hideGuide = !on);
                DesktopDisplayOptions.Create(frame, Zone.theme, false).anchoredPosition = Vector2.down * 116;
                Label(frame, logout ? "Rời trận đang đấu có thể bị xử thua." : "Màn hình giữ nguyên khi đăng xuất.",
                    -110, -164, 460, 38, 15, Color.white);
                Btn(frame, logout ? "Xác nhận đăng xuất" : "Đăng xuất", 226, -164, 224, () => {
                    if (logout)
                    {
                        Online.OnlineRuntimeRegistry.ActiveSession.Clear();
                        bridge.Disconnect();
                    }
                    else { logout = true; Render(); }
                });
            }

            internal JourneySession journey;

            void RenderJourney()
            {
                var status = bridge.combat.Status;
                int done = 0;
                foreach (var def in QuestCatalog.All)
                    if (quest.StateOf(def) == QuestState.Completed) done++;
                Label(frame, $"{status.journey} điểm Hành Trình   ·   Đã xong {done}/{QuestCatalog.All.Length} nhiệm vụ",
                    0, 144, 675, 32, 20, TextGold);

                Chapter("I   ·   Dấu Nứt Vân Khê", "Q7", 7, 108);
                Chapter("II   ·   Theo Dấu Huyền Lộ", "Q11", 17, 79);
                Chapter("III   ·   Cổ Ấn Thức Tỉnh", "Q12", 20, 50);

                bool finished = quest.StateOf(QuestCatalog.Get("Q12")) == QuestState.Completed;
                string objective = finished ? "CHÍNH TUYẾN ĐÃ HOÀN THÀNH" : $"{quest.questId}   {quest.objective}";
                Label(frame, objective, 0, 6, 668, 52, 17, finished ? TextGold : Color.white);
                Label(frame, $"Phiên này   ·   +{journey.points:N0} điểm", 0, -43, 660, 30, 18, TextGold);
                Entry("Quái thường", journey.normal, 5, -222, -77);
                Entry("Linh Biến", journey.linh, 100, 0, -77);
                Entry("Boss", journey.bosses, 500, 222, -77);
                Entry("Nhiệm vụ", journey.quests, QuestCatalog.QuestJourneyPoints, -222, -108);
                Entry("Cuối chương", journey.chapters, QuestCatalog.ChapterJourneyPoints, 0, -108);
                Entry("Thắng tỷ thí", journey.wins, 200, 222, -108);

                void Entry(string name, int count, int points, int x, int y)
                {
                    Label(frame, $"{name}  {count}  (+{points})", x, y, 220, 29, 16, count > 0 ? TextGreen : TextLight);
                }

                void Chapter(string name, string id, int level, int y)
                {
                    bool cleared = quest.StateOf(QuestCatalog.Get(id)) == QuestState.Completed;
                    bool skipped = id == "Q11" && quest.SkippedSealQuest;
                    string progress = skipped ? "Bỏ qua trên hồ sơ cũ" : !cleared ? $"Trả {id} và đạt cấp {level}" :
                        status.level < level ? $"Cần đạt cấp {level}" : "Hoàn thành";
                    Label(frame, name, -151, y, 354, 32, 17, Color.white);
                    Label(frame, progress, 170, y, 300, 32, 16, cleared && status.level >= level ? TextGreen : TextMuted);
                }
            }

            void RenderWindow()
            {
                var status = bridge.combat.Status;
                string title = window switch {
                    Shortcut.Atlas => "Bản đồ", Shortcut.Journey => "Hành trình",
                    Shortcut.Attributes => "Thuộc tính", Shortcut.Skills => "Kỹ năng", _ => "Tùy chọn"
                };
                Label(frame, title, 0, 189, 500, 36, 22, TextGold);
                Btn(frame, "Đóng", 310, 189, 84, CloseWindow);
                if (window == Shortcut.Atlas)
                {
                    var atlas = CreateRect("Atlas", frame);
                    atlas.sizeDelta = new Vector2(692, 227);
                    atlas.anchoredPosition = Vector2.up * 50;
                    if (Zone.theme.worldMapSprite)
                    {
                        var image = atlas.gameObject.AddComponent<Image>();
                        image.sprite = Zone.theme.worldMapSprite;
                        image.raycastTarget = false;
                    }
                    var layer = CreateRect("Regions", atlas);
                    Stretch(layer);
                    layer.gameObject.AddComponent<ArenaTravelChart>().BindWorld(Zone.theme, Zone.id);
                    LocalMap(frame, 0, -121, 678, 102);
                    Label(frame, "Vàng · Bạn     Xanh lá · NPC     Xanh lam · Cổng     Đỏ · Quái", 0, -190, 710, 24, 15, TextGold);
                    return;
                }
                if (window == Shortcut.Attributes)
                {
                    Label(frame, $"{owner.name}  ·  Cấp {status.level}     EXP {status.exp}\n" +
                        $"HP {status.hp}/{status.maxHp}     MP {status.mp}/{status.maxMp}", 0, 98, 654, 84, 19, Color.white);
                    AttributeButtons(15);
                }
                else if (window == Shortcut.Skills)
                {
                    int first = owner.playerClass == 1 ? 1 : owner.playerClass == 2 ? 4 : 0;
                    for (int i = 0; i < (first == 0 ? 1 : 3); i++)
                    {
                        int id = first + i;
                        string mark = bridge.combat.SelectedSkill == id ? " •" : "";
                        Btn(frame, ArenaInventoryWindow.SkillDisplayName(id) + mark, (i - 1) * 226, 114, 218,
                            () => { inspectingSkill = id; Render(); });
                    }
                    Label(frame, ArenaInventoryWindow.SkillFullDescription(inspectingSkill), 0, 32, 664, 90, 16, Color.white);
                    if ((status.skills & (1 << inspectingSkill)) != 0)
                        Btn(frame, "Chọn kỹ năng", 0, -54, 206, () => { bridge.combat.ChooseSkill(inspectingSkill); Render(); });
                    else Label(frame, "Cần học bí kíp trong túi", 0, -54, 460, 40, 17, TextGold);
                }
                else if (window == Shortcut.Journey)
                {
                    RenderJourney();
                }
                else
                {
                    RenderSettings();
                    if (!showShortcuts) return;
                }
                Btn(frame, "Hành trang", -243, -164, 150, () => ToggleWindow(Shortcut.Gear));
                Btn(frame, "Thuộc tính", -81, -164, 150, () => ToggleWindow(Shortcut.Attributes));
                Btn(frame, "Kỹ năng", 81, -164, 150, () => ToggleWindow(Shortcut.Skills));
                Btn(frame, "Hành trình", 243, -164, 150, () => ToggleWindow(Shortcut.Journey));
            }
        }
    }
}
