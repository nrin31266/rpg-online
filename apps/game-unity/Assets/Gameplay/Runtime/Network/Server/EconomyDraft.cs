#if UNITY_SERVER || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using HuyenLo.Probes.Economy;
using static HuyenLo.Probes.Economy.EnhancementRules;
using static HuyenLo.Probes.Network.ServerBackendClient;

namespace HuyenLo.Probes.Network
{
    // Only mutate a private copy until the API supplies canonical IDs and revision.
    internal sealed class EconomyDraft
    {
        readonly InventoryContainer bag, storage;
        readonly Dictionary<EquipmentSlot, ItemInstance> equipped = new();
        readonly ArenaItemCatalog catalog;
        readonly Core owner;
        readonly string[] outfitIds;
        public long Gold { get; private set; }
        public int Outfit { get; private set; }
        public string Notice { get; private set; } = "Đã cập nhật";
        public bool GearChanged { get; private set; }

        public EconomyDraft(Aggregate state, OnlineZone zone)
        {
            catalog = zone.catalog;
            outfitIds = zone.outfitIds;
            owner = state.character;
            Gold = owner.gold;
            Outfit = owner.outfitId;
            long temporary = 0;
            bag = new InventoryContainer(ArenaEconomySession.BagCapacity, () => --temporary);
            storage = new InventoryContainer(ArenaEconomySession.StorageCapacity, () => --temporary);
            foreach (var i in state.items)
            {
                if (i.location == 2) equipped.Add((EquipmentSlot)i.slot, i.Instance());
                else if (!(i.location == 0 ? bag : storage).TryRestoreSlot(i.slot, i.Instance()))
                    throw new InvalidOperationException("Invalid saved item slot");
            }
        }

        public InventoryEntry[] Snapshot()
        {
            var items = new List<InventoryEntry>();
            void Add(ItemInstance i, int location, int slot)
            {
                if (i != null) items.Add(new InventoryEntry {
                    id = Math.Max(0, i.instanceId), slot = slot, location = location, templateId = i.templateId,
                    quantity = i.quantity, binding = (int)i.binding, rarity = (int)i.rarity, enhancement = i.enhanceLevel
                });
            }
            for (int i = 0; i < bag.Capacity; i++) Add(bag.GetSlot(i), 0, i);
            for (int i = 0; i < storage.Capacity; i++) Add(storage.GetSlot(i), 1, i);
            foreach (var pair in equipped) Add(pair.Value, 2, (int)pair.Key);
            return items.ToArray();
        }

        public bool Give(string id, int count = 1, ItemBinding binding = ItemBinding.None)
        {
            var def = catalog.Get(id);
            return def != null && bag.TryAdd(def, count, out _, def.defaultRarity, 0, binding);
        }

        public bool Take(long id) => bag.TryRemoveByInstanceId(id, 1, out _);
        public bool Consume(string id, int count) => bag.TryRemoveTemplateQuantity(id, count);

        bool Stackable(string id) => catalog.Get(id)?.stackable == true;

        public string Apply(EconomyActionIntent op, bool sellSample = false)
        {
            var npc = (NpcId)op.npc;
            int count = op.quantity;
            string reason;
            if (op.action == EconomyOp.Sort)
            {
                Notice = "Đã sắp xếp hành trang";
                bag.SortAndMerge(id => (int)(catalog.Get(id)?.category ?? ItemCategory.Material), Stackable);
                return null;
            }
            if (op.action == EconomyOp.Buy)
            {
                var product = catalog.Get(op.templateId);
                if (!ShopRules.CanBuy(npc, product, owner.classId, out reason)) return reason;
                if (count <= 0) return "Số lượng không hợp lệ";
                long price = (long)product.buyPrice * count;
                if (Gold < price) return "Không đủ Vàng";
                if (!bag.TryAdd(product, count, out _, product.IsEquipment ? ItemRarity.Common : product.defaultRarity))
                    return "Túi đầy!";
                Gold -= price;
                Notice = $"Đã mua {count} × {product.displayName}";
                return null;
            }
            if (op.action == EconomyOp.Unequip)
            {
                var worn = equipped.Values.FirstOrDefault(i => i.instanceId == op.item);
                if (worn == null) return "Trang bị đã thay đổi";
                if (!bag.TryAddExistingUnique(worn)) return "Túi đầy!";
                var slot = catalog.Get(worn.templateId).equipSlot;
                equipped.Remove(slot);
                Notice = "Đã tháo " + catalog.Get(worn.templateId).displayName;
                if (slot == EquipmentSlot.Armor) Outfit = 0;
                GearChanged = true;
                return null;
            }

            var from = op.action == EconomyOp.Withdraw ? storage : bag;
            int index = from.FindSlotByInstanceId(op.item);
            var item = from.GetSlot(index);
            var def = catalog.Get(item?.templateId);
            if (item == null || def == null) return "Vật phẩm không còn ở vị trí này";
            if (sellSample && op.action == EconomyOp.Sell && item.templateId == "mat_nam_suong" &&
                npc == NpcId.BachLuyen && count == 1 && item.binding == ItemBinding.TutorialStarter)
                item.binding = ItemBinding.None;
            if (op.action is EconomyOp.Discard or EconomyOp.Sell or EconomyOp.Transfer &&
                (item.binding != ItemBinding.None || def.category is ItemCategory.SkillManual or ItemCategory.QuestItem))
                return "Vật phẩm đang ràng buộc";
            switch (op.action)
            {
                case EconomyOp.Split:
                    Notice = $"Đã tách {count} × {def.displayName}";
                    return bag.TrySplitStack(index, count, Stackable, out _, out reason) ? null : reason;
                case EconomyOp.Discard:
                    Notice = $"Đã bỏ {def.displayName}";
                    return bag.TryDiscard(index, id => catalog.Get(id)?.category == ItemCategory.QuestItem,
                        op.confirmed, out reason) ? null : reason;
                case EconomyOp.Sell:
                    if (!ShopRules.CanSell(npc, item, def, false, out reason)) return reason;
                    if (!bag.TryRemoveFromSlot(index, count, out _)) return "Số lượng không hợp lệ";
                    long gain = (long)EquipmentStatEvaluator.ComputeSellPrice(def, item.rarity) * count;
                    if (gain < 0 || Gold > long.MaxValue - gain) return "Vượt giới hạn Vàng";
                    Gold += gain;
                    Notice = $"Đã bán {count} × {def.displayName} (+{gain} Vàng)";
                    return null;
                case EconomyOp.Equip:
                    if (!def.IsEquipment || owner.level < def.requiredLevel ||
                        !MatchesClass(def.classGate, owner.classId)) return "Chưa đủ cấp hoặc sai phái";
                    bag.TryRemoveFromSlot(index, 1, out _);
                    if (equipped.TryGetValue(def.equipSlot, out var previous)) bag.TryAddExistingUnique(previous);
                    equipped[def.equipSlot] = item;
                    // Resolve the same outfit indices as Client, without loading sprites in Dedicated.
                    if (def.equipSlot == EquipmentSlot.Armor)
                        Outfit = Math.Max(0, Array.IndexOf(outfitIds, def.armorVisualId));
                    GearChanged = true;
                    Notice = $"Đã mặc {def.displayName}";
                    return null;
                case EconomyOp.Deposit:
                case EconomyOp.Withdraw:
                    if (from == bag && (!def.canStoreInStorage || item.binding != ItemBinding.None))
                        return "Không thể gửi vật phẩm này";
                    if (!from.TryRemoveFromSlot(index, count, out var moved)) return "Số lượng không hợp lệ";
                    Notice = (from == bag ? "Đã gửi kho " : "Đã rút khỏi kho ") + $"{count} × {def.displayName}";
                    var to = from == bag ? storage : bag;
                    if (!def.stackable) return to.TryAddExistingUnique(moved) ? null : "Không đủ ô trống";
                    if (!to.TryAdd(def, count, out var touched, item.rarity, item.enhanceLevel, item.binding))
                        return "Không đủ ô trống";
                    // Preserve the identity of a whole stack moved into a free slot.
                    var fresh = touched.Find(i => i.instanceId < 0);
                    if (fresh != null) fresh.instanceId = moved.instanceId;
                    return null;
                case EconomyOp.Enhance:
                    if (!TryGetNextStepCost(def, item.enhanceLevel, out var step, out reason)) return reason;
                    if (!Pay(step.goldCost, step.stoneCost)) return "Thiếu Vàng hoặc Huyền Tinh Thạch";
                    if (UnityEngine.Random.Range(0, 100) < step.successRatePct)
                    {
                        item.enhanceLevel = step.targetLevel;
                        Notice = $"Cường hóa +{step.targetLevel}" +
                            (step.targetLevel == 4 ? " · Tinh Hoa I" : step.targetLevel == 8 ? " · Tinh Hoa II" : "");
                    }
                    else Notice = $"Thất bại, giữ +{item.enhanceLevel}. Đã tiêu {step.goldCost} Vàng và {step.stoneCost} đá";
                    return null;
                case EconomyOp.Transfer:
                    var target = bag.FindByInstanceId(op.target);
                    if (!ValidateTransfer(item, def, target, catalog.Get(target?.templateId), owner.level,
                        owner.classId, out var gold, out var stones, out var level, out reason)) return reason;
                    if (!Pay(gold, stones)) return "Thiếu Vàng hoặc Huyền Tinh Thạch";
                    bag.TryRemoveFromSlot(index, 1, out _);
                    target.enhanceLevel = level;
                    Notice = $"Đã chuyển giao +{level}";
                    return null;
                default: return "Thao tác không hợp lệ";
            }
        }

        bool Pay(int gold, int stones)
        {
            if (Gold < gold || stones > 0 && !bag.TryRemoveTemplateQuantity(EnhanceStoneTemplateId, stones)) return false;
            Gold -= gold;
            return true;
        }
    }
}
#endif
