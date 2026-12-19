#if UNITY_SERVER || UNITY_EDITOR
using System;
using System.Linq;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Simulation;
using static HuyenLo.Probes.Network.ServerBackendClient;

namespace HuyenLo.Probes.Network
{
    public sealed partial class GameTicketAuthenticator
    {
        void SendQuestView(Player p)
        {
            if (!Active(p)) return;
            var core = p.state.character;
            var a = p.state.attributes;
            var q = ActiveQuest(p);
            var machine = Journal(p);
            var def = q != null ? QuestCatalog.Get(q.id) : QuestCatalog.All.FirstOrDefault(d =>
                !d.isOptional && !machine.IsQuestCompleted(d.id) &&
                (d.id != "Q11" || !machine.IsQuestCompleted("Q12")));
            var view = new QuestView {
                epoch = p.epoch, questId = def?.id ?? "", npc = -1, chosenLevel = core.classChosenLevel, points = a.unspent, str = a.str, vit = a.vit,
                intl = a.intl, agi = a.agi, group = q?.group ?? 0, count = q?.count ?? 0, seals = q?.seals ?? 0, mentor = q?.talks ?? 0,
                state = def == null ? 4 : (int)machine.GetQuestState(def.id, core.level),
                legacyArmor = q?.id == "Q4" && q.version < 2,
                tierThreeGranted = p.state.unlockFlags.Contains(TierThree),
                armed = core.mpTutorialArmed && !core.mpTutorialCompleted, pending = p.Busy,
                recovery = string.Join(" · ", p.state.rights.Select(r => $"{MapName(r.mapId)} ({r.x:0.#}, {r.y:0.#})").Distinct())
            };
            view.SetJournal(machine, core.level);
            if (def == null) view.objective = "Đã hoàn tất chính tuyến · Dư Ảnh";
            else if (q == null)
            {
                view.npc = Npc(def.giverNpcId, core.classId);
                view.objective = view.state == 0 ? $"Cần cấp {def.requiredLevel} · {TrainingGround(core.level)}" : "Đến gặp người giao nhiệm vụ";
            }
            else if (q.state == QuestState.ReadyToTurnIn)
            {
                view.npc = Npc(def.turnInNpcId, core.classId);
                view.objective = "Đã đủ điều kiện · Trở về báo tin";
            }
            else
            {
                view.objective = Describe(q, def);
                if (q.id == "Q1" || q.id == "Q11" && q.group is 1 or 2) view.npc = Npc(def.steps[q.group].targetId, 0);
                if (q.id == "Q6" && q.group == 0) view.npc = q.talks == 1 ? 5 : 4;
            }
            NetworkManager.ServerManager.Broadcast(p.connection, view);
        }

        static string TrainingGround(int level) => level switch {
            < 5 => "Luyện tại Sương Hoa Nguyên",
            < 9 => "Luyện tại Trúc Ảnh Lâm",
            < 13 => "Luyện tại Bạch Vân Nhai",
            _ => "Luyện tại Xích Nham Cốc"
        };

        static string MapName(string id) => id switch {
            ArenaMockZoneManager.ThanhTrucVienZoneId => "Thanh Trúc Viện",
            ArenaMockZoneManager.SuongHoaZoneId => "Sương Hoa Nguyên",
            ArenaMockZoneManager.TrucAnhLamZoneId => "Trúc Ảnh Lâm",
            ArenaMockZoneManager.BachVanNhaiZoneId => "Bạch Vân Nhai",
            ArenaMockZoneManager.XichNhamCocZoneId => "Xích Nham Cốc",
            _ => id
        };

        static string Describe(Objective q, QuestDefinition def)
        {
            return (q.id, q.group) switch {
                ("Q2", 0) => "Mở Hòm Binh Khí tại Thanh Trúc Viện",
                ("Q4", 2) when q.version >= 2 => $"Nhặt Nấm Sương từ Nấm Yêu · {q.count}/{q.Materials}",
                ("Q4", 2) => q.count == 5 ? "Nhặt Hắc Giáp và Nấm Sương" : $"Hạ Nấm Yêu · {q.count}/5",
                ("Q4", 3) => "Mặc Hắc Giáp vừa nhặt",
                ("Q4", 4) => "Bán Nấm Sương cho Bách Luyện",
                ("Q5", 1) => $"Mua bình I tại Yên Thảo · HP {q.hp}/2 · MP {q.mp}/2",
                ("Q6", 0) => "Thỉnh giáo Phong Du và Diệp Lam ở Thanh Trúc Viện",
                ("Q6", 2) => "Tháo kiếm cũ và chọn phái tại sư phụ tương ứng",
                ("Q6", 3) => "Trang bị vũ khí I, học bí kíp và cộng điểm",
                ("Q8", 0) => $"Nhặt Dấu Trọc Khí từ Trúc Giáp Thú · {q.count}/{q.Materials}",
                ("Q10", _) when q.version < 2 => $"Nhặt Vật Chứng từ Đoạt Mạch Tặc · {q.count}/3",
                ("Q10", _) => $"{def.steps[q.group].summary} · {q.count}/{(q.group == 0 ? q.FirstEvidence : q.Materials - q.FirstEvidence)}",
                ("Q11", 0) => $"Nhặt Nguyên Liệu Cổ Ấn từ Xích Nham Lực Sĩ · {q.count}/{q.Materials}",
                ("Q11", >= 3) => "Đặt ấn · " + string.Join(" · ", new[] { "Trúc Ảnh Lâm", "Bạch Vân Nhai", "Xích Nham Cốc" }
                    .Where((_, i) => (q.seals & (1 << i)) == 0)),
                _ => def.steps[q.group].summary + (def.steps[q.group].requiredCount > 1 ? $" · {q.count}/{def.steps[q.group].requiredCount}" : "")
            };
        }
    }
}
#endif
