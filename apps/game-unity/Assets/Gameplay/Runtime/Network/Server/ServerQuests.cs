#if UNITY_SERVER || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using FishNet.Connection;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Simulation;
using UnityEngine;
using static HuyenLo.Probes.Network.ServerBackendClient;
using static HuyenLo.Gameplay.Domain.ProgressionCurve;

namespace HuyenLo.Probes.Network
{
    public sealed partial class GameTicketAuthenticator
    {
        const string Wrap = "q_vai_boc_chuoi", Armor = "arm_1_hac_giap", SampleItem = "mat_nam_suong";
        const string Mark = "q_dau_troc_khi", Evidence = "q_vat_chung_doat_mach", Ring = "ring_1_thanh_phong";
        const string Sword = "wpn_khuyet_nhan_kiem", Rack = "HV_Q2_SupplyRack", TierThree = "class_gear_III";
        const string BagFull = "Túi đầy · Hãy dọn chỗ rồi thử lại";
        static string ClassWeapon(int cls) => cls == 1 ? "wpn_kiem_1_bach_hac" : "wpn_cung_1_linh_vu";

        // One row per accepted quest. Never infer progress from elapsed time or client UI.
        [Serializable] internal sealed class Objective
        {
            public int version = 1, count, hp, mp, talks, seals, dryKills;
            // Old saves can have both collected items and outstanding drop rights.
            // Keep their exact collection and debit thresholds until turn-in.
            public int FirstEvidence => version < 3 ? 3 : QuestCatalog.Get("Q10").steps[0].requiredCount;
            public int Materials => id switch {
                "Q4" when version < 3 => 5,
                "Q8" when version == 2 => 5,
                "Q10" when version == 2 => 6,
                "Q11" when version < 3 => 6,
                "Q4" => QuestCatalog.Get(id).steps[2].requiredCount,
                "Q8" when version < 2 => 2,
                "Q10" when version < 2 => 3,
                "Q10" => QuestCatalog.Get(id).steps[1].consumesItemQuantity,
                _ => QuestCatalog.Get(id).steps[0].requiredCount
            };
            public long ring;
            public string mentor;
            [NonSerialized] public string id;
            [NonSerialized] public int group;
            [NonSerialized] public QuestState state;

            public static Objective Read(Quest row)
            {
                var result = string.IsNullOrEmpty(row.stateJson) ? new Objective() : JsonUtility.FromJson<Objective>(row.stateJson);
                result.id = row.questId;
                result.state = (QuestState)row.state;
                result.group = row.activeGroup;
                return result;
            }
            public Quest Save() => new Quest { questId = id, state = (int)state, activeGroup = group, stateJson = JsonUtility.ToJson(this) };
            public void Next(int groupIndex) { group = groupIndex; count = 0; }
            public void Ready() => state = QuestState.ReadyToTurnIn;
        }

        static Objective ActiveQuest(Player p)
        {
            var row = p.state.quests.FirstOrDefault(q => q.questId != "Q9" && q.state is 2 or 3);
            return row == null ? null : Objective.Read(row);
        }

        static QuestStateMachine Journal(Player p)
        {
            var machine = new QuestStateMachine(true);
            machine.SetSelectedClass(p.state.character.classId);
            foreach (var q in p.state.quests)
                if (QuestCatalog.Get(q.questId) != null)
                {
                    var objective = Objective.Read(q);
                    machine.RestoreOnline(q.questId, (QuestState)q.state, q.activeGroup, objective.count, objective.seals);
                }
            return machine;
        }

        static void UpdateQuest(Player p, Quest row)
        {
            int i = Array.FindIndex(p.state.quests, q => q.questId == row.questId);
            if (i < 0) p.state.quests = p.state.quests.Append(row).ToArray();
            else p.state.quests[i] = row;
        }

        static int Npc(string id, int cls) =>
            Enum.TryParse<NpcId>(QuestDefinition.ResolveNpcId(id, cls), out var value) ? (int)value : -1;
        static bool Near(Player p, int npc) => npc >= 0 && p.zone.npcs.Any(n =>
            (int)n.npcId == npc && (p.Feet - n.position).sqrMagnitude <= 4);
        static int Count(InventoryEntry[] items, string id) =>
            items.Where(i => i.location == 0 && i.templateId == id).Sum(i => i.quantity);
        static bool Wearing(InventoryEntry[] items, string id) => items.Any(i => i.location == 2 && i.templateId == id);

        static ProgressionState Stats(Player p)
        {
            var c = p.state.character;
            var a = p.state.attributes;
            return new ProgressionState { Level = c.level, CurrentExp = c.exp, Str = a.str, Vit = a.vit,
                Int = a.intl, Agi = a.agi, UnspentPoints = a.unspent, Lv5ResetApplied = c.resetUsed };
        }

        static void SetStats(ProgressChange change, ProgressionState stats)
        {
            change.level = stats.Level;
            change.exp = stats.CurrentExp;
            change.resetUsed = stats.Lv5ResetApplied;
            change.attributes = new Attributes { str = stats.Str, vit = stats.Vit, intl = stats.Int,
                agi = stats.Agi, unspent = stats.UnspentPoints };
        }

        static ProgressChange Draft(Player p)
        {
            var c = p.state.character;
            var change = new ProgressChange { characterId = p.Id, sessionGeneration = p.state.sessionGeneration,
                expectedRevision = c.revision, gold = c.gold, outfitId = c.outfitId, classId = c.classId,
                classChosenLevel = c.classChosenLevel, journey = c.journey, mpTutorialArmed = c.mpTutorialArmed,
                skillIds = p.state.skillIds, unlockFlags = p.state.unlockFlags };
            SetStats(change, Stats(p));
            return change;
        }

        void CommitProgress(Player p, ProgressChange change, Objective q, string notice, ItemDefinition food = null)
        {
            change.quests = q == null ? Array.Empty<Quest>() : new[] { q.Save() };
            change.checkpoint = p.Save(p.zone, p.Feet);
            p.mutations.Enqueue(change);
            StartCoroutine(CommitInventory(p, change, notice, true, food));
        }

        void QuestAction(NetworkConnection connection, QuestIntent msg)
        {
            if (!AdmitRequest(connection, msg.epoch, msg.request, out var p)) return;
            if (p.Busy || p.use.HasValue || p.writing) { SendInventory(p, "Đang lưu, thử lại sau"); return; }
            if (msg.action == QuestOp.Recover)
            {
                int before = p.personal.Count;
                PresentRights(p, false, true);
                SendInventory(p, p.personal.Count > before ? "Đã hiện lại đồ ở điểm rơi" :
                    p.personal.Count > 0 ? "Đồ đang ở điểm rơi, hãy đến gần để nhặt" :
                    p.state.rights.Length > 0 ? "Đến cách điểm rơi tối đa 2 m để hiện lại đồ" : "Không còn đồ cần nhặt");
                return;
            }
            var q = ActiveQuest(p);
            if (msg.action == QuestOp.TurnIn && msg.questId == "Q9")
            {
                var optional = p.state.quests.FirstOrDefault(row => row.questId == "Q9" && row.state == 3);
                q = optional == null ? null : Objective.Read(optional);
            }
            var d = new EconomyDraft(p.state, p.zone);
            var change = Draft(p);
            var stats = Stats(p);
            var machine = Journal(p);
            var def = QuestCatalog.Get(msg.questId ?? "");
            if (def == null || msg.action != QuestOp.Accept && q?.id != msg.questId &&
                msg.action is not (QuestOp.Allocate or QuestOp.AllocateMany or QuestOp.DevLevel or QuestOp.DevGold or QuestOp.Learn))
            { SendInventory(p, "Nhiệm vụ đã thay đổi"); return; }

            string Apply()
            {
                switch (msg.action)
                {
                    case QuestOp.Accept:
                        if (!Near(p, Npc(def.giverNpcId, change.classId))) return "Hãy đến gần người giao nhiệm vụ";
                        if (!machine.TryAcceptQuest(def.id, stats.Level, change.classId, out var reason)) return reason;
                        q = new Objective { version = 3, id = def.id, state = QuestState.InProgress };
                        return Accept(p, q, change, d);
                    case QuestOp.Talk:
                        if (q.state != QuestState.InProgress || !Near(p, msg.choice)) return "Hãy đến đúng NPC";
                        if (q.id == "Q1" && msg.choice == Npc(def.steps[q.group].targetId, 0))
                        {
                            if (q.group == 2) q.Ready(); else q.Next(q.group + 1);
                            return null;
                        }
                        if (q.id == "Q11" && q.group is 1 or 2 && msg.choice == Npc(def.steps[q.group].targetId, 0))
                        {
                            var materials = def.steps[0];
                            if (Count(p.state.items, materials.targetId) < q.Materials)
                                return "Chưa đủ Nguyên Liệu Cổ Ấn";
                            if (q.group == 2)
                            {
                                if (!d.Consume(materials.targetId, q.Materials)) return "Thiếu nguyên liệu";
                                for (int i = 3; i < def.steps.Length; i++)
                                    if (!d.Give(def.steps[i].consumesItemId, 1, ItemBinding.QuestBound)) return BagFull;
                            }
                            q.Next(q.group + 1);
                            return null;
                        }
                        if (q.id == "Q6" && q.group == 0 && msg.choice is 4 or 5)
                        {
                            int bit = 1 << (msg.choice - 4);
                            if ((q.talks & bit) != 0) return "Đã thỉnh giáo vị sư phụ này";
                            q.talks |= bit;
                            if (q.talks == 3) q.Next(2);
                            return null;
                        }
                        return "Chưa đến bước hội thoại này";
                    case QuestOp.PlaceSeal:
                        if (q.id != "Q11" || q.state != QuestState.InProgress || q.group is < 3 or > 5 ||
                            !p.zone.TrySeal(out int slot, out var position) || Vector2.Distance(p.Feet, position) > 2)
                            return "Hãy đến gần điểm đặt Trấn Ấn";
                        var step = def.steps[3 + slot];
                        machine.OnPropInteracted(step.targetId);
                        if (q.seals == machine.Q11PlacedSealsMask) return "Đã đặt ấn ở đây";
                        if (!d.Consume(step.consumesItemId, step.consumesItemQuantity)) return "Thiếu Mảnh Trấn Ấn";
                        q.seals = machine.Q11PlacedSealsMask;
                        if (q.seals == 7) q.Ready();
                        else q.Next(machine.GetActiveStepIndex(q.id));
                        return null;
                    case QuestOp.Rack:
                        if (q.id != "Q2" || q.group != 0 || q.state != QuestState.InProgress ||
                            !p.zone.TryRack(out var rack) || Vector2.Distance(p.Feet, rack) > 2) return "Hãy đến gần Hòm Binh Khí";
                        change.rights = new[] { NewRight(p, q.id, Rack, Wrap, rack) };
                        q.Next(1);
                        return null;
                    case QuestOp.Choose:
                        if (q.id != "Q6" || q.group != 2 || q.talks != 3 || change.classId != 0 ||
                            msg.choice is not (1 or 2) || !Near(p, 3 + msg.choice)) return "Cần gặp cả hai sư phụ rồi chọn đúng người";
                        if (Wearing(p.state.items, Sword)) return "Hãy tháo Khuyết Nhận Kiếm";
                        if (!TryApplyLv5ClassReset(ref stats)) return "Không thể nhập phái lần nữa";
                        if (!d.Give(ClassWeapon(msg.choice)) ||
                            !d.Give(msg.choice == 1 ? "man_thanh_phong_kiem_pho" : "man_linh_vu_cung_pho") ||
                            !d.Give("pot_mp_1", 1, ItemBinding.TutorialStarter)) return BagFull;
                        SetStats(change, stats);
                        change.classId = msg.choice;
                        change.classChosenLevel = stats.Level;
                        change.mpTutorialArmed = true;
                        q.mentor = ((NpcId)(3 + msg.choice)).ToString();
                        q.Next(3);
                        return null;
                    case QuestOp.Learn:
                        var book = p.state.items.FirstOrDefault(i => i.id == msg.item && i.location == 0);
                        var manual = p.zone.catalog.Get(book.templateId);
                        if (manual?.category != ItemCategory.SkillManual || p.action != null || combatClock < p.lockUntil)
                            return "Cần bí kíp trong túi và nhân vật rảnh";
                        int skill = manual.unlockSkillIndex;
                        if (!CanLearnSkillManual(change.classId, stats.Level, skill < 4 ? 1 : 2, manual.requiredLevel,
                            skill, (uint)p.skills, !p.Alive, out var why)) return why;
                        if (change.skillIds.Contains(skill) || !d.Take(book.id)) return "Đã học bí kíp";
                        change.skillIds = change.skillIds.Append(skill).ToArray();
                        return null;
                    case QuestOp.Allocate:
                    case QuestOp.AllocateMany:
                        // AllocateMany uses the item payload for the count. Validate before narrowing.
                        if (!TrySpendPoints(ref stats, msg.choice, msg.action == QuestOp.Allocate ? 1 : msg.item))
                            return "Điểm thuộc tính không hợp lệ";
                        SetStats(change, stats);
                        return null;
                    case QuestOp.DevLevel:
                        if (!TryAdvanceOneLevel(ref stats)) return "Đã đạt cấp tối đa";
                        SetStats(change, stats);
                        return null;
                    case QuestOp.DevGold:
                        if (change.gold > long.MaxValue - 10000) return "Đã đạt giới hạn vàng";
                        change.gold += 10000;
                        return null;
                    case QuestOp.TurnIn:
                        if (!Near(p, Npc(def.turnInNpcId, change.classId))) return "Hãy đến gần người nhận nhiệm vụ";
                        if (!machine.TryTurnInQuest(q.id, change.classId, out var reward, out var problem)) return problem;
                        if (p.state.rights.Any(r => r.questId == q.id)) return "Còn vật phẩm chưa nhặt";
                        if (q.id == "Q2" && !d.Consume(Wrap, 1) || q.id == "Q8" && !d.Consume(Mark, q.Materials) ||
                            q.id == "Q10" && !d.Consume(Evidence, q.Materials)) return "Thiếu vật phẩm nhiệm vụ";
                        if (q.id == "Q4" && q.version >= 2 && !d.Consume(def.steps[2].targetId, q.Materials))
                            return "Thiếu Nấm Sương";
                        if (q.id != "Q4" || q.version >= 2)
                            for (int i = 0; i < reward.itemIds.Length; i++)
                                if (!d.Give(reward.itemIds[i], reward.itemQuantities[i])) return BagFull;
                        if (q.id == "Q8" && !ClassKit(change.classId, d, reward)) return BagFull;
                        if (q.id == "Q11" && !change.unlockFlags.Contains(TierThree))
                        {
                            if (!ClassKit(change.classId, d, reward)) return BagFull;
                            change.unlockFlags = change.unlockFlags.Append(TierThree).ToArray();
                        }
                        int gap = reward.catchUpTargetLevel > stats.Level
                            ? CumulativeExpAtLevel(reward.catchUpTargetLevel) - CumulativeExpAtLevel(stats.Level) - stats.CurrentExp : 0;
                        AddExp(ref stats, Math.Max(reward.exp, gap), out _, out _, out _, out _);
                        SetStats(change, stats);
                        change.gold += reward.gold;
                        change.journey += QuestCatalog.JourneyForTurnIn(q.id);
                        change.unlockFlags = change.unlockFlags.Union(reward.unlocksAreaIds).ToArray();
                        q.state = QuestState.Completed;
                        return null;
                    default: return "Thao tác không hợp lệ";
                }
            }

            var error = Apply();
            if (error != null) { SendInventory(p, error); return; }
            change.items = d.Snapshot();
            CheckEquipment(q, change);
            CommitProgress(p, change, q, msg.action switch {
                QuestOp.TurnIn => "Đã trả nhiệm vụ",
                QuestOp.DevGold => "DEV · +10.000 vàng",
                QuestOp.DevLevel => $"DEV · Đã lên cấp {stats.Level}",
                _ => "Đã cập nhật"
            });
        }

        static bool ClassKit(int cls, EconomyDraft d, QuestRewardDefinition r) => cls is 1 or 2 &&
            d.Give(cls == 1 ? r.classRewardSwordItemId : r.classRewardBowItemId) &&
            d.Give(cls == 1 ? r.classRewardManualSwordItemId : r.classRewardManualBowItemId);

        static string Accept(Player p, Objective q, ProgressChange change, EconomyDraft d)
        {
            if (q.id == "Q3")
            {
                if (!p.state.items.Any(i => i.templateId == Sword) && !d.Give(Sword, 1, ItemBinding.QuestBound)) return BagFull;
                if (Wearing(p.state.items, Sword)) q.Next(1);
            }
            if (q.id == "Q4")
            {
                const string food = "food_1_mach_huong_binh";
                if (p.food != null) q.Next(2);
                else if (Count(p.state.items, food) > 0) q.Next(1);
                else change.gold = Math.Max(change.gold, p.zone.catalog.Get(food).buyPrice);
            }
            if (q.id == "Q5")
            {
                change.gold += QuestCatalog.Q5AdvanceGold;
                if (!p.state.items.Any(i => i.templateId == Armor) && !d.Give(Armor)) return BagFull;
            }
            if (q.id == "Q7")
            {
                var ring = p.state.items.Where(i => i.templateId == Ring).OrderByDescending(i => i.enhancement)
                    .ThenByDescending(i => i.location == 2).FirstOrDefault();
                q.ring = ring.id;
                if (ring.id == 0 && !d.Give(Ring, 1, ItemBinding.TutorialStarter)) return BagFull;
                if (ring.enhancement == 0)
                {
                    if (Count(p.state.items, "mat_huyen_tinh_thach") == 0 && !d.Give("mat_huyen_tinh_thach")) return BagFull;
                    change.gold = Math.Max(change.gold, 100);
                }
            }
            if (q.id == "Q12") q.Next(1);
            return null;
        }

        static void CheckEquipment(Objective q, ProgressChange change)
        {
            if (q?.state != QuestState.InProgress) return;
            if (q.id == "Q3" && q.group == 0 && Wearing(change.items, Sword)) q.Next(1);
            if (q.id == "Q5" && q.group == 0 && Wearing(change.items, Armor)) q.Next(1);
            if (q.id == "Q6" && q.group == 3 && Wearing(change.items, ClassWeapon(change.classId)) &&
                change.skillIds.Contains(change.classId == 1 ? 1 : 4) && change.attributes.unspent < (change.level - 1) * 5)
                q.Next(6);
            if (q.id == "Q7")
            {
                var selected = change.items.FirstOrDefault(i => i.templateId == Ring &&
                    (q.ring > 0 ? i.id == q.ring : i.binding == (int)ItemBinding.TutorialStarter));
                if (selected.id > 0) q.ring = selected.id;
                if (selected.enhancement > 0)
                {
                    q.Next(1);
                    if (selected.location == 2) q.Ready();
                }
            }
        }
    }
}
#endif
