using System;
using System.Linq;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using TMPro;
using UnityEngine;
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
            bool journal;
            TMP_Text tracker;
            RectTransform rack;

            void CreateQuestControls()
            {
                var button = Btn(canvas, "Nhiệm vụ [Q]", 92, -132, 158, ToggleJournal);
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = Vector2.up;
                tracker = Label(canvas, "", 190, -177, 350, 52, 14, TextGold);
                tracker.alignment = TextAlignmentOptions.Left;
                tracker.rectTransform.anchorMin = tracker.rectTransform.anchorMax = Vector2.up;
                if (Zone.TryRack(out _))
                    rack = (RectTransform)Btn(canvas, "Hòm Binh Khí", 0, 0, 155, () => ActQuest(QuestOp.Rack)).transform;
            }

            void ToggleJournal()
            {
                if (Open && journal) { ToggleBag(); return; }
                journal = true;
                bridge.hud.Focus(0);
                overlay.gameObject.SetActive(true);
                overlay.SetAsLastSibling();
                Render();
            }

            void ActQuest(QuestOp op, int choice = 0, long item = 0, string id = null)
            {
                bridge.network.ClientManager.Broadcast(new QuestIntent {
                    epoch = bridge.epoch, request = ++bridge.economyRequest, action = op,
                    questId = id ?? (string.IsNullOrEmpty(quest.questId) ? "Q12" : quest.questId),
                    choice = choice, item = item
                });
            }

            string Contact => quest.npc >= 0 && quest.npc < People.Length ? " · " + People[quest.npc] : "";

            internal void Apply(QuestView view)
            {
                quest = view;
                tracker.text = quest.questId + Contact + "\n" + quest.objective;
                if (rack) rack.gameObject.SetActive(view.questId == "Q2" && view.state == 2 && view.group == 0);
                if (journal && Open) Render();
#if HUYENLO_SMOKE
                Debug.Log($"QUEST id={view.questId} state={view.state} group={view.group} count={view.count} talks={view.mentor} points={view.points} recovery={view.recovery} goal={view.objective}");
#endif
            }

            void RenderJournal()
            {
                var q = quest;
                var def = QuestCatalog.Get(q.questId);
                Label(frame, def != null ? $"{q.questId} · {def.title}" : "Hành trình", 0, 186, 530, 36, 22, TextGold);
                Btn(frame, "Đóng", 309, 187, 86, ToggleJournal);
                string goal = q.objective + Contact;
                if (q.state == 1 && q.questId == "Q12") goal += "\nNhận vũ khí III và bí kíp đại chiêu đúng phái";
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
                    else if (q.questId == "Q1") ActionButton("Gặp " + People[q.npc], 0, QuestOp.Talk, q.npc);
                    else if (q.questId == "Q2" && q.group == 0) ActionButton("Mở hòm", 0, QuestOp.Rack);
                    else if (!string.IsNullOrEmpty(q.recovery)) ActionButton("Hiện lại đồ ở nguồn", 0, QuestOp.Recover);
                    else Btn(frame, "Mở hành trang", 0, 77, 194, () => { journal = false; shop = Nearby(); SelectTab(0); });
                }
                string hint = !string.IsNullOrEmpty(q.recovery) ? "Đồ chưa nhặt · " + q.recovery :
                    q.armed ? "Dùng bình MP [7] khi thiếu Linh lực. Không bắt buộc để trả nhiệm vụ." :
                    "Đến gần NPC trước khi nhận, nói chuyện hoặc trả nhiệm vụ.";
                Label(frame, hint, 0, 22, 686, 54, 15, TextGold);
                Label(frame, $"Thuộc tính [C]   ·   Còn {q.points} điểm", 0, -42, 600, 35, 18, TextGold);
                int[] values = { q.str, q.vit, q.intl, q.agi };
                for (int i = 0; i < values.Length; i++)
                {
                    int index = i;
                    Btn(frame, $"{Stats[i]}  {values[i]}   +", -240 + i * 160, -91, 143,
                        () => ActQuest(QuestOp.Allocate, index)).interactable = !q.pending && q.points > 0;
                }
                if (Zone.id == Simulation.ArenaMockZoneManager.VanKheZoneId)
                    Btn(frame, "Hạo Vũ · Tỷ thí", 191, -165, 200, () => Challenge(true));
                if (q.optionalReady)
                    Btn(frame, "Trả Q9 · Hạo Vũ", -124, -165, 270, () => ActQuest(QuestOp.TurnIn, id: "Q9"));
                else if (q.optionalAvailable)
                    Btn(frame, "Q9 tùy chọn · Gặp Hạo Vũ", -124, -165, 316, () => ActQuest(QuestOp.Accept, id: "Q9"));
                else if (q.optional) Label(frame, "Q9 · Chờ tỷ thí. Vẫn có thể đi Q10.", -124, -162, 360, 44, 15, Color.white);
            }
        }
    }
}
