using System;
using System.Linq;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Presentation;
using HuyenLo.Probes.Simulation;
using HuyenLo.Probes.UI;
using TMPro;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using static HuyenLo.Probes.UI.ArenaUiStyle;

namespace HuyenLo.Probes.Network
{
    public sealed partial class FishNetRuntimeBridge
    {
        sealed partial class EconomyHud
        {
            static readonly string[] People = { "Lâm Bá", "Yên Thảo", "Bách Luyện", "Mộc An", "Phong Du", "Diệp Lam", "Hạo Vũ" };
            static readonly string[] Stats = { "STR", "VIT", "INT", "AGI" };
            QuestView quest;
            QuestDefinition journalEntry;
            TMP_Text tracker;
            RectTransform rack, seal;
            int sealSlot;
            Vector2 sealPoint;
            bool CanPlaceSeal => seal && quest.questId == "Q11" && quest.state == 2 && quest.group >= 3 &&
                (quest.seals & (1 << sealSlot)) == 0;

            ArenaWorldHudOverlay.ArrowIndicator guide;

            string guideName;
            Vector2 guidePoint;
            int guideMeters = -1;

            // Resolve landmarks only when the authoritative journal or drops change.
            // The arrow never changes progression and does not issue movement.
            void ResolveGuide()
            {
                guideName = null;
                guideMeters = -1;
                var def = QuestCatalog.Get(quest.questId);
                if (def == null || InArena || quest.state is < 1 or > 3) return;
                if (CanPlaceSeal)
                {
                    guideName = "Trấn Ấn";
                    guidePoint = sealPoint;
                    return;
                }
                string destination = QuestSession.QuestDestination(def, (QuestState)quest.state,
                    owner.playerClass, quest.group, quest.seals);
                string next = QuestSession.NextQuestZone(Zone.id, destination);
                if (next != null)
                {
                    foreach (var exit in Zone.exits)
                        if (exit.destination == next)
                        {
                            guideName = ArenaStartMenuWindow.ResolveZoneDisplayName(next);
                            guidePoint = exit.feet;
                            break;
                        }
                    return;
                }
                int npc = quest.npc;
                if (quest.state == 2 && (uint)quest.group < def.steps.Length)
                {
                    var step = def.steps[quest.group];
                    foreach (var drop in drops.Values)
                        if (drop.item.templateId == step.targetId)
                        {
                            guideName = Zone.catalog.Get(step.targetId)?.displayName ?? "Vật phẩm";
                            guidePoint = drop.item.position;
                            return;
                        }
                    if (quest.questId == "Q2" && Zone.TryRack(out guidePoint))
                    {
                        guideName = "Hòm Binh Khí";
                        return;
                    }
                    if (step.targetId is "BuyFood" or "BuyHp" or "BuyMp") npc = (int)NpcId.YenThao;
                    else if (step.targetId == "EnhanceRingPlus1") npc = (int)NpcId.BachLuyen;
                }
                foreach (var target in shops)
                    if (target.npc == npc)
                    {
                        guideName = People[npc];
                        guidePoint = target.point;
                        return;
                    }
            }

            readonly List<(ArenaWorldHudOverlay.ArrowIndicator arrow, Vector2 point, bool left, string label)> exits = new();

            void CreateExits()
            {
                if (InArena) return;
                foreach (var exit in Zone.exits)
                {
                    if (string.IsNullOrEmpty(exit.destination)) continue;
                    bool left = exit.feet.x < (Zone.bounds ? Zone.bounds.bounds.center.x : Zone.entry.x);
                    var point = exit.feet + new Vector2(left ? .55f : -.55f, 1.15f);
                    var arrow = ArenaWorldHudOverlay.CreateArrowIndicator(left ? "LeftExitArrow" : "RightExitArrow",
                        canvas, Zone.theme, left ? Zone.theme.arrowLeft : Zone.theme.arrowRight, new Vector2(22, 20), "");
                    arrow.label.raycastTarget = false;
                    arrow.label.rectTransform.sizeDelta = new Vector2(150, 18);
                    exits.Add((arrow, point, left, ArenaStartMenuWindow.ResolveZoneDisplayName(exit.destination)));
                }
            }

            void DrawGuide()
            {
                bool show = !Open && !Editing && !showDeath && !modal && !bridge.hud.Inspecting;
                foreach (var exit in exits)
                    ArenaWorldHudOverlay.PlaceWorldExit(bridge.view, canvas.rect.size, Mathf.Sin(Time.unscaledTime * 5.2f) * 5f,
                        show && !bridge.preferences.hideExits, exit.arrow, exit.point, exit.left, exit.label);
                if (guide == null) return;
                bool visible = !bridge.preferences.hideGuide && guideName != null && show;
                if (guide.root.gameObject.activeSelf != visible) guide.root.gameObject.SetActive(visible);
                if (!visible) return;
                var viewport = bridge.view.WorldToViewportPoint(guidePoint);
                bool onScreen = viewport.x >= .03f && viewport.x <= .97f && viewport.y >= .03f && viewport.y <= .97f;
                if (guide.label.gameObject.activeSelf == onScreen) guide.label.gameObject.SetActive(!onScreen);
                float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * 3f;
                if (onScreen)
                {
                    float offset = speech && speech.transform.parent.gameObject.activeSelf &&
                        (speaker - guidePoint).sqrMagnitude < 1 ? 201 : 137;
                    var half = canvas.rect.size * .5f;
                    guide.root.anchoredPosition = new Vector2((2 * viewport.x - 1) * half.x,
                        Mathf.Min(half.y - 20, (2 * viewport.y - 1) * half.y + offset + bob));
                    guide.iconRt.localRotation = Quaternion.Euler(0, 0, -90);
                    return;
                }
                float dx = guidePoint.x - bridge.prediction.Position.x;
                guide.root.anchoredPosition = new Vector2(Mathf.Sign(dx) * (canvas.rect.width * .5f - 76 + bob), 18);
                guide.iconRt.localRotation = dx < 0 ? Quaternion.Euler(0, 0, 180) : Quaternion.identity;
                int meters = Mathf.RoundToInt(Mathf.Abs(dx));
                if (guideMeters == meters) return;
                guideMeters = meters;
                guide.label.text = $"{guideName} · {meters}m";
            }

            (SpriteRenderer body, SpriteRenderer beacon) rackArt, sealArt;

            RectTransform QuestTarget(string id, string label, Vector2 feet, Action click,
                out (SpriteRenderer body, SpriteRenderer beacon) art)
            {
                art = bridge.questArt?.Create(Zone.transform, id, feet) ?? default;
                if (!art.body) return (RectTransform)Btn(canvas, label, 0, 0, 155, click).transform;
                var hit = CreateRect(id, canvas);
                hit.gameObject.AddComponent<Image>().color = Color.clear;
                hit.gameObject.AddComponent<Button>().onClick.AddListener(() => click());
                return hit;
            }

            void DrawQuestTarget(RectTransform hit, (SpriteRenderer body, SpriteRenderer beacon) art,
                Vector2 feet, bool pillar)
            {
                if (!art.body) { Position(hit, feet, 48); return; }
                art.beacon.color = InteractablePresenter.QuestGlow(pillar, pillar &&
                    (quest.seals & (1 << sealSlot)) != 0, Time.unscaledTime);
                if (!hit.gameObject.activeSelf) return;
                var bounds = art.body.bounds;
                var size = bridge.view.WorldToViewportPoint(bounds.max) - bridge.view.WorldToViewportPoint(bounds.min);
                hit.sizeDelta = Vector2.Max(new Vector2(40, 40), Vector2.Scale(size, canvas.rect.size));
                Position(hit, bounds.center, 0);
            }

            void CreateQuestControls()
            {
                CreateExits();
                if (!InArena && Zone.theme.questGuideArrow)
                {
                    guide = ArenaWorldHudOverlay.CreateArrowIndicator("QuestGuide", canvas, Zone.theme,
                        Zone.theme.questGuideArrow, new Vector2(16, 16), "");
                    guide.label.raycastTarget = false;
                    guide.label.rectTransform.sizeDelta = new Vector2(148, 22);
                    guide.root.SetAsFirstSibling();
                }
                if (!bridge.sharedHud)
                {
                    var button = Btn(canvas, "Nhiệm vụ [Q]", 92, -132, 158, ToggleJournal);
                    var rect = (RectTransform)button.transform;
                    rect.anchorMin = rect.anchorMax = Vector2.up;
                    tracker = Label(canvas, "", 190, -177, 350, 52, 14, TextGold);
                    tracker.alignment = TextAlignmentOptions.Left;
                    tracker.rectTransform.anchorMin = tracker.rectTransform.anchorMax = Vector2.up;
                }
                if (Zone.TrySeal(out sealSlot, out sealPoint))
                {
                    seal = QuestTarget("SealPlacement_" + (sealSlot + 1), "Đặt Trấn Ấn", sealPoint,
                        () => Approach(sealPoint, seal, () => ActQuest(QuestOp.PlaceSeal)), out sealArt);
                    seal.gameObject.SetActive(false);
                }
                if (Zone.TryRack(out var point))
                {
                    rack = QuestTarget("HV_Q2_SupplyRack", "Hòm Binh Khí", point,
                        () => Approach(point, rack, () => ActQuest(QuestOp.Rack)), out rackArt);
                    rack.gameObject.SetActive(false);
                }
            }

            void ToggleJournal() => ToggleWindow(BambooProbeInput.Shortcut.Quest);

            void ActQuest(QuestOp op, int choice = 0, long item = 0, string id = null)
            {
                bridge.network.ClientManager.Broadcast(new QuestIntent {
                    epoch = bridge.epoch, request = NewRequest(), action = op,
                    questId = id ?? (string.IsNullOrEmpty(quest.questId) ? "Q12" : quest.questId),
                    choice = choice, item = item
                });
            }

            string ContactName => (uint)quest.npc < People.Length ? People[quest.npc] : "";
            string Contact => ContactName.Length > 0 ? " · " + ContactName : "";

            internal void Apply(QuestView view)
            {
                if (quest.epoch == view.epoch && quest.journal != view.journal)
                {
                    foreach (var entry in QuestCatalog.All)
                    {
                        var before = quest.StateOf(entry);
                        var after = view.StateOf(entry);
                        if (before == after) continue;
                        if (after == QuestState.Completed)
                        {
                            bridge.cues.PlayQuestComplete();
                            notices.ShowToast(true, "Hoàn thành " + entry.title, ToastCategory.Quest);
                        }
                        else if (after == QuestState.InProgress)
                        {
                            bridge.cues.PlayUiClick();
                            notices.ShowToast(true, "Đã nhận " + entry.title, ToastCategory.Quest);
                        }
                        if (bridge.effects && after is QuestState.ReadyToTurnIn or QuestState.Completed)
                            bridge.effects.PlayQuestSparkle(Zone.avatar.transform.position, Zone.avatar.transform);
                    }
                }
                if (quest.epoch == view.epoch && quest.questId == view.questId &&
                    (view.state == 3 && quest.state != 3 ||
                     view.state == 2 && (view.group != quest.group || view.count > quest.count)))
                {
                    string progress = view.state == 3 ? "Đã đủ điều kiện trả " + QuestCatalog.Get(view.questId)?.title
                        : view.objective;
                    notices.ShowToast(true, progress, ToastCategory.Quest);
                }
                // A quest view normally arrives directly before its inventory packet.
                // Avoid rebuilding the journal and bag twice on every kill or potion.
                bool redrawJournal = Open && journal && (quest.journal != view.journal ||
                    quest.questId != view.questId || quest.objective != view.objective ||
                    quest.recovery != view.recovery || quest.mentor != view.mentor ||
                    quest.pending != view.pending || quest.seals != view.seals || quest.armed != view.armed);
                quest = view;
                UpdateMarkers();
                var def = QuestCatalog.Get(quest.questId);
                string title = def == null ? "Hành trình" : def.title;
                string body = quest.state switch {
                    1 => $"<color=#8CE2FF>Nhận NV</color> · {title}\nGặp {ContactName}",
                    3 => $"{title} · <color=#7EEB9E>Xong</color>\nTrả nhiệm vụ{Contact}",
                    _ => $"<color=#FFE27A>{title}</color>\n{HighlightForDarkPanel(quest.objective)}"
                };
                if (bridge.sharedHud) bridge.sharedHud.SetOnlineTracker(body);
                else tracker.text = body;
                if (seal) seal.gameObject.SetActive(CanPlaceSeal);
                if (rack) rack.gameObject.SetActive(view.questId == "Q2" && view.state == 2 && view.group == 0);
                ResolveGuide();
                if (redrawJournal) Render();
#if HUYENLO_SMOKE
                Debug.Log($"QUEST id={view.questId} state={view.state} group={view.group} count={view.count} talks={view.mentor} points={view.points} recovery={view.recovery} goal={view.objective}");
                Debug.Log($"JOURNAL states={view.journal:X} Q9={view.StateOf(QuestCatalog.Get("Q9"))} Q11={view.StateOf(QuestCatalog.Get("Q11"))}");
#endif
            }

            void RenderJournal()
            {
                if (journalEntry != null) { RenderQuestList(); return; }
                var q = quest;
                var def = QuestCatalog.Get(q.questId);
                Btn(frame, "Danh sách", -292, 187, 123, () => {
                    journalEntry = def ?? QuestCatalog.Get("Q12");
                    Render();
                });
                Label(frame, def != null ? $"{q.questId} · {def.title}" : "Hành trình", 0, 186, 452, 36, 22, TextGold);
                Btn(frame, "Đóng", 309, 187, 86, ToggleJournal);
                string goal = ContactName.Length == 0 || (q.objective ?? "").Contains(ContactName) ? q.objective : q.objective + Contact;
                if (q.state == 3 && q.questId == "Q11") goal += "\nNhận vũ khí III và bí kíp đại chiêu đúng phái";
                Label(frame, goal, 0, 133, 675, 60, 17, Color.white);
                void ActionButton(string text, float x, QuestOp action, int choice = 0)
                {
                    Btn(frame, text, x, 77, 208, () => ActQuest(action, choice)).interactable = !q.pending;
                }
                if (q.state == 1) ActionButton("Nhận nhiệm vụ", 0, QuestOp.Accept);
                else if (q.state == 3) ActionButton("Trả nhiệm vụ", 0, QuestOp.TurnIn);
                else if (q.state == 2)
                {
                    if (q.questId == "Q6" && q.group == 0)
                    {
                        if ((q.mentor & 1) == 0) ActionButton("Gặp Phong Du", -114, QuestOp.Talk, 4);
                        if ((q.mentor & 2) == 0) ActionButton("Gặp Diệp Lam", 114, QuestOp.Talk, 5);
                    }
                    else if (q.questId == "Q6" && q.group == 2)
                    {
                        ActionButton("Gia nhập Kiếm phái", -114, QuestOp.Choose, 1);
                        ActionButton("Gia nhập Cung phái", 114, QuestOp.Choose, 2);
                    }
                    else if (CanPlaceSeal) ActionButton("Đặt Trấn Ấn", 0, QuestOp.PlaceSeal);
                    else if (q.questId == "Q11" && q.group is 1 or 2)
                        ActionButton(q.group == 1 ? "Trình nguyên liệu" : "Rèn Trấn Ấn", 0, QuestOp.Talk, q.npc);
                    else if (q.questId == "Q1") ActionButton("Gặp " + People[q.npc], 0, QuestOp.Talk, q.npc);
                    else if (q.questId == "Q2" && q.group == 0) ActionButton("Mở hòm", 0, QuestOp.Rack);
                    else if (!string.IsNullOrEmpty(q.recovery)) ActionButton("Hiện lại đồ ở nguồn", 0, QuestOp.Recover);
                    else Btn(frame, "Mở hành trang", 0, 77, 194, () => ToggleWindow(BambooProbeInput.Shortcut.Gear));
                }
                string hint = !string.IsNullOrEmpty(q.recovery) ? "Đến cách điểm rơi tối đa 2 m · " + q.recovery :
                    q.armed ? "Dùng bình MP [7] khi thiếu Linh lực. Không bắt buộc để trả nhiệm vụ." :
                    "Đến gần NPC trước khi nhận, nói chuyện hoặc trả nhiệm vụ.";
                Label(frame, hint, 0, 22, 686, 54, 15, TextGold);
                AttributeButtons(-42);
                if (Zone.id == Simulation.ArenaMockZoneManager.VanKheZoneId)
                    Btn(frame, "Hạo Vũ · Tỷ thí", 191, -165, 200, () => Challenge(true));
                var duelState = q.StateOf(QuestCatalog.Get("Q9"));
                if (duelState == QuestState.ReadyToTurnIn)
                    Btn(frame, "Trả Q9 · Hạo Vũ", -124, -165, 270, () => ActQuest(QuestOp.TurnIn, id: "Q9"));
                else if (duelState == QuestState.Available)
                    Btn(frame, "Q9 tùy chọn · Gặp Hạo Vũ", -124, -165, 316, () => ActQuest(QuestOp.Accept, id: "Q9"));
                else if (duelState == QuestState.InProgress) Label(frame, "Q9 tùy chọn · Đang chờ tỷ thí", -124, -162, 360, 44, 15, Color.white);
            }

            static string StatusText(QuestState state) => state switch {
                QuestState.InProgress => "Đang làm",
                QuestState.ReadyToTurnIn => "Có thể trả",
                QuestState.Completed => "Đã xong",
                QuestState.Available => "Có thể nhận",
                _ => "Chưa mở"
            };

            string NpcName(string id)
            {
                string resolved = QuestDefinition.ResolveNpcId(id, owner.playerClass);
                return Enum.TryParse<NpcId>(resolved, out var npc) && (uint)npc < People.Length
                    ? People[(int)npc] : "Sư phụ theo phái";
            }

            void RenderQuestList()
            {
                var selected = journalEntry;
                var current = quest.StateOf(selected);
                bool skipped = quest.SkippedSealQuest;
                Btn(frame, "Quay lại", -295, 187, 112, () => { journalEntry = null; Render(); });
                Btn(frame, "Đóng", 309, 187, 86, ToggleJournal);
                int done = 0;
                foreach (var def in QuestCatalog.All)
                {
                    QuestState progress = quest.StateOf(def);
                    bool legacy = skipped && def.id == "Q11";
                    if (progress == QuestState.Completed) done++;
                    float y = 145 - 30 * (def.order - 1);
                    var row = CreateButton("Journal" + def.id, frame, Zone.theme, def.id + "  " + def.title,
                        205, 28, 14, () => { journalEntry = def; Render(); });
                    ((RectTransform)row.transform).anchoredPosition = new Vector2(-246, y);
                    if (def == selected) row.GetComponentInChildren<TMP_Text>().color = TextGold;
                    var color = progress == QuestState.Completed ? TextGreen :
                        progress == QuestState.Locked ? TextMuted : TextGold;
                    Label(frame, legacy ? "Bỏ qua" : StatusText(progress), -87, y, 107, 27, 14, color);
                }
                Label(frame, $"Nhiệm vụ  ·  Đã xong {done}/{QuestCatalog.All.Length}", 0, 187, 448, 36, 21, TextGold);
                Label(frame, selected.title + (selected.isOptional ? "  ·  Tùy chọn" : ""), 161, 137, 374, 38, 19, TextGold);
                if (selected.id == "Q11" && skipped)
                {
                    Label(frame, "Hồ sơ cũ đã đến Q12 trước khi mở Q11.\nKhông cần làm lại nhiệm vụ này.",
                        161, 32, 358, 96, 16, Color.white);
                    return;
                }
                string requires = selected.prerequisiteQuestIds.Length == 0 ? "" :
                    "  ·  Sau " + string.Join(", ", selected.prerequisiteQuestIds);
                Label(frame, $"Cấp {selected.requiredLevel}{requires}  ·  {StatusText(current)}", 161, 102, 372, 30, 15, TextGreen);
                Label(frame, $"Nhận tại {NpcName(selected.giverNpcId)}  ·  Trả tại {NpcName(selected.turnInNpcId)}",
                    161, 72, 371, 40, 14, TextLight);
                string objective = selected.id == quest.questId && current is QuestState.Locked or QuestState.InProgress or QuestState.ReadyToTurnIn
                    ? quest.objective : selected.description;
                if (selected.id == "Q9") objective = "Tỷ thí tại Luận Võ Đài. Thắng, thua hoặc hòa đều được tính. Bỏ cuộc hoặc hủy trận không được tính.";
                Label(frame, objective, 161, 0, 362, 103, 15, Color.white).alignment = TextAlignmentOptions.Left;
                string rewards = ArenaUtilityPopovers.FormatQuestRewardSummary(selected.reward, owner.playerClass, Zone.catalog,
                    includeItems: !(selected.id == "Q4" && quest.legacyArmor),
                    includeClassKit: !(selected.id == "Q11" && quest.tierThreeGranted && current != QuestState.Completed));
                if (selected.id == "Q5") rewards += $"\nỨng trước khi nhận nhiệm vụ · {QuestCatalog.Q5AdvanceGold} Vàng";
                Label(frame, $"Khi trả   ·   +{QuestCatalog.JourneyForTurnIn(selected.id)} điểm Hành Trình", 161, -73, 363, 30, 16, TextGold);
                Label(frame, rewards.Length == 0 ? "Không có thêm EXP, Vàng hoặc vật phẩm" : rewards,
                    161, -143, 362, 108, 15, TextGreen).alignment = TextAlignmentOptions.TopLeft;
            }

            void AttributeButtons(float y)
            {
                var q = quest;
                Label(frame, $"Thuộc tính [C]   ·   Còn {q.points} điểm", 0, y, 600, 35, 18, TextGold);
                int[] values = { q.str, q.vit, q.intl, q.agi };
                for (int i = 0; i < values.Length; i++)
                {
                    int index = i;
                    Btn(frame, $"{Stats[i]}  {values[i]}   +", -240 + i * 160, y - 49, 143,
                        () => ActQuest(QuestOp.Allocate, index)).interactable = !q.pending && q.points > 0;
                }
            }
        }
    }
}
