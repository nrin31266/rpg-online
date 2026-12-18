#if UNITY_SERVER || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using UnityEngine;
using static HuyenLo.Probes.Network.ServerBackendClient;

namespace HuyenLo.Probes.Network
{
    public sealed partial class GameTicketAuthenticator
    {
        sealed partial class Player
        {
            public readonly Dictionary<string, (Right right, GroundItem view)> personal = new();
            public readonly HashSet<string> retired = new();
        }

        static Right NewRight(Player p, string quest, string source, string item, Vector2 point)
        {
            if (!p.zone.Ground(point, out var ground)) ground = p.zone.safe;
            return new Right { id = Guid.NewGuid().ToString(), questId = quest, source = source,
                templateId = item, mapId = p.zone.id, x = ground.x, y = ground.y };
        }

        void PresentRights(Player p, bool entering, bool recover = false)
        {
            if (!Active(p)) return;
            if (entering) { p.personal.Clear(); p.retired.Clear(); }
            foreach (var r in p.state.rights)
            {
                if (r.mapId != p.zone.id || p.personal.Values.Any(v => v.right.id == r.id)) continue;
                if (!p.zone.Ground(new Vector2(r.x, r.y), out var feet, true)) feet = p.zone.safe;
                if (p.retired.Contains(r.id) && (!recover || Vector2.Distance(p.Feet, feet) > 2)) continue;
                p.retired.Remove(r.id);
                // Use a new visual handle on each appearance. Never accept the durable right ID over UDP.
                var view = new GroundItem { id = "quest-" + Guid.NewGuid().ToString("N"),
                    epoch = p.epoch, templateId = r.templateId, quantity = 1, position = feet, owned = true,
                    expires = UtcSeconds + 60 };
                p.personal.Add(view.id, (r, view));
                NetworkManager.ServerManager.Broadcast(p.connection, view);
            }
        }

        void HideRight(Player p, string key, bool picked)
        {
            if (!p.personal.Remove(key, out var current)) return;
            if (!picked) p.retired.Add(current.right.id);
            if (!Active(p)) return;
            var view = current.view;
            view.removed = true;
            view.picker = picked ? p.profile.player.spawn : 0;
            NetworkManager.ServerManager.Broadcast(p.connection, view);
        }

        void ExpireRights(Player p)
        {
            if (p.personal.Count == 0) return;
            foreach (var pair in p.personal)
            {
                if (pair.Value.view.expires > UtcSeconds) continue;
                HideRight(p, pair.Key, false);
                SendQuestView(p);
                break;
            }
        }

        void ApplyRights(Player p, Right[] add, string claimed = "")
        {
            if (string.IsNullOrEmpty(claimed) && add.Length == 0) return;
            if (!string.IsNullOrEmpty(claimed))
            {
                var key = p.personal.FirstOrDefault(pair => pair.Value.right.id == claimed).Key;
                if (key != null) HideRight(p, key, true);
                p.retired.Remove(claimed);
            }
            p.state.rights = p.state.rights.Where(r => r.id != claimed).Concat(add).ToArray();
            PresentRights(p, false);
        }

        void ClaimPersonal(Player p, string key)
        {
            var q = ActiveQuest(p);
            if (p.writing || !p.personal.TryGetValue(key, out var pick) || q?.id != pick.right.questId ||
                q.state != QuestState.InProgress || pick.view.expires <= UtcSeconds ||
                pick.right.mapId != p.zone.id || Vector2.Distance(p.Feet, pick.view.position) > GroundLootContainer.DefaultPickupRange)
            { SendInventory(p, "Không thể nhặt vật phẩm này"); return; }
            var d = new EconomyDraft(p.state, p.zone);
            var r = pick.right;
            if (!d.Give(r.templateId, 1, q.id == "Q4" && q.version < 2 ? ItemBinding.TutorialStarter : ItemBinding.QuestBound))
            { SendInventory(p, BagFull); return; }
            var change = Draft(p);
            change.claimRight = r.id;
            change.items = d.Snapshot();
            switch (q.id)
            {
                case "Q2": q.Ready(); break;
                case "Q4" when q.version >= 2:
                    q.count = Count(change.items, r.templateId);
                    if (q.count == q.Materials) q.Ready();
                    break;
                case "Q4":
                    if (change.items.Count(i => i.binding == (int)ItemBinding.TutorialStarter &&
                        i.templateId is Armor or SampleItem) == 2) q.Next(3);
                    break;
                case "Q8":
                    q.count = Count(change.items, Mark);
                    if (q.count == q.Materials) q.Next(1);
                    break;
                case "Q10":
                    int total = Count(change.items, Evidence);
                    int first = QuestCatalog.Get(q.id).steps[0].requiredCount;
                    q.count = total - (q.group == 1 ? first : 0);
                    if (total == q.Materials) q.Ready();
                    else if (total == first) q.Next(1);
                    break;
                case "Q11":
                    q.count = Count(change.items, r.templateId);
                    if (q.count == q.Materials) q.Next(1);
                    break;
            }
            CommitProgress(p, change, q, "Đã nhặt " + p.zone.catalog.Get(r.templateId).displayName);
        }

        static bool BlocksTrade(Objective q, InventoryEntry[] items, EconomyActionIntent op)
        {
            if (op.action is EconomyOp.Sort or EconomyOp.Withdraw or EconomyOp.Unequip or EconomyOp.Buy) return false;
            var i = items.FirstOrDefault(x => x.id == op.item);
            if (q.id == "Q6" && (i.templateId == ClassWeapon(1) || i.templateId == ClassWeapon(2)) &&
                op.action is EconomyOp.Sell or EconomyOp.Discard or EconomyOp.Transfer) return true;
            if (q.id == "Q7" && (q.ring > 0 ? i.id == q.ring : i.templateId == Ring && i.binding == 2))
                return op.action is not (EconomyOp.Equip or EconomyOp.Enhance);
            if (q.id == "Q4" && i.templateId == Armor && i.binding == 2) return q.group != 3 || op.action != EconomyOp.Equip;
            if (i.templateId == SampleItem && i.binding == 2)
                return q.id != "Q4" || q.group != 4 || op.action != EconomyOp.Sell || op.npc != (int)NpcId.BachLuyen || op.quantity != 1;
            return false;
        }

        static void AdvanceTrade(Objective q, ProgressChange change, EconomyActionIntent op)
        {
            if (op.action == EconomyOp.Buy)
            {
                if (q.id == "Q4" && q.group == 0 && op.templateId == "food_1_mach_huong_binh") q.Next(1);
                if (q.id == "Q5" && q.group == 1)
                {
                    if (op.templateId == "pot_hp_1") q.hp = Math.Min(2, q.hp + op.quantity);
                    if (op.templateId == "pot_mp_1") q.mp = Math.Min(2, q.mp + op.quantity);
                    if (q.hp == 2 && q.mp == 2) q.Next(3);
                }
            }
            if (q.id == "Q4" && q.group == 4 && op.action == EconomyOp.Sell &&
                !change.items.Any(i => i.templateId == SampleItem && i.binding == 2)) q.Ready();
            CheckEquipment(q, change);
            for (int j = 0; j < change.items.Length; j++)
            {
                ref var item = ref change.items[j];
                if (item.location != 2 || item.binding != (int)ItemBinding.TutorialStarter) continue;
                if (q.id == "Q4" && q.group == 3 && item.templateId == Armor)
                {
                    item.binding = 0;
                    q.Next(4);
                }
                if (q.id == "Q7" && item.id == q.ring && q.state == QuestState.ReadyToTurnIn) item.binding = 0;
            }
        }
    }
}
#endif
