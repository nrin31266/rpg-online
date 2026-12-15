using System;
using System.Collections.Generic;

namespace HuyenLo.Probes.Economy
{
    public sealed class InventoryContainer
    {
        private readonly ItemInstance[] slots;
        private readonly Func<long> nextId;
        private readonly Dictionary<string, bool> knownStackable = new Dictionary<string, bool>(StringComparer.Ordinal);

        public int Capacity => slots.Length;

        public InventoryContainer(int capacity, Func<long> idGenerator)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            slots = new ItemInstance[capacity];
            nextId = idGenerator ?? throw new ArgumentNullException(nameof(idGenerator));
        }

        // Restore the authoritative slot layout without merging partial stacks or allocating new IDs.
        public bool TryRestoreSlot(int index, ItemInstance item)
        {
            if ((uint)index >= slots.Length || slots[index] != null || item == null ||
                item.quantity < 1 || item.instanceId <= 0 || FindSlotByInstanceId(item.instanceId) >= 0) return false;
            slots[index] = item;
            return true;
        }

        internal InventoryContainer CreatePreview()
        {
            long previewId = 0;
            var preview = new InventoryContainer(Capacity, () => ++previewId);
            for (int i = 0; i < slots.Length; i++)
                preview.slots[i] = slots[i]?.Clone();
            return preview;
        }

        public ItemInstance GetSlot(int index) => index >= 0 && index < slots.Length ? slots[index] : null;

        public int UsedSlots
        {
            get
            {
                int used = 0;
                for (int i = 0; i < slots.Length; i++) if (slots[i] != null) used++;
                return used;
            }
        }

        public int EmptySlots => slots.Length - UsedSlots;

        public int FindSlotByInstanceId(long instanceId)
        {
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] != null && slots[i].instanceId == instanceId) return i;
            return -1;
        }

        public ItemInstance FindByInstanceId(long instanceId)
        {
            int idx = FindSlotByInstanceId(instanceId);
            return idx >= 0 ? slots[idx] : null;
        }

        public int CountTemplate(string templateId)
        {
            long sum = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && string.Equals(slots[i].templateId, templateId, StringComparison.Ordinal))
                    sum += slots[i].quantity;
            }
            return sum > int.MaxValue ? int.MaxValue : (int)sum;
        }

        public void Clear() => Array.Clear(slots, 0, slots.Length);

        public (bool ok, int missingSlots, string reason) SimulateAdd(
            ItemDefinition def, long quantity, ItemRarity rarity = ItemRarity.Common, int enhanceLevel = 0, ItemBinding binding = ItemBinding.None)
        {
            if (def == null) return (false, 0, "Vật phẩm không tồn tại");
            if (!string.IsNullOrEmpty(def.id)) knownStackable[def.id] = def.stackable;
            if (quantity <= 0 || quantity > int.MaxValue) return (false, 0, "Số lượng phải là số nguyên dương (1..2.147.483.647)");

            if (!def.stackable)
            {
                if (quantity > EmptySlots)
                {
                    int missing = (int)quantity - EmptySlots;
                    return (false, missing, $"Hành trang đầy ({UsedSlots}/{Capacity}), cần thêm {missing} ô trống");
                }
                return (true, 0, "");
            }

            long remaining = quantity;
            for (int i = 0; i < slots.Length && remaining > 0; i++)
            {
                var cur = slots[i];
                if (cur != null && cur.IsCompatibleWith(def.id, binding, rarity, enhanceLevel))
                {
                    long room = (long)int.MaxValue - cur.quantity;
                    if (room > 0) remaining -= Math.Min(room, remaining);
                }
            }

            int empty = EmptySlots;
            while (remaining > 0 && empty > 0)
            {
                long take = Math.Min(int.MaxValue, remaining);
                remaining -= take;
                empty--;
            }

            if (remaining > 0)
            {
                int needed = (int)((remaining + int.MaxValue - 1) / int.MaxValue);
                return (false, needed, $"Hành trang đầy ({UsedSlots}/{Capacity}), cần thêm {needed} ô trống");
            }
            return (true, 0, "");
        }

        public bool TryAdd(
            ItemDefinition def, int quantity, out List<ItemInstance> touched,
            ItemRarity rarity = ItemRarity.Common, int enhanceLevel = 0, ItemBinding binding = ItemBinding.None)
        {
            touched = null;
            var sim = SimulateAdd(def, quantity, rarity, enhanceLevel, binding);
            if (!sim.ok) return false;

            touched = new List<ItemInstance>();
            if (!def.stackable)
            {
                for (int n = 0; n < quantity; n++)
                {
                    int free = FirstEmptySlot();
                    var created = new ItemInstance
                    {
                        instanceId = nextId(),
                        templateId = def.id,
                        quantity = 1,
                        rarity = rarity,
                        enhanceLevel = enhanceLevel,
                        binding = binding
                    };
                    slots[free] = created;
                    touched.Add(created);
                }
                return true;
            }

            long remaining = quantity;
            for (int i = 0; i < slots.Length && remaining > 0; i++)
            {
                var cur = slots[i];
                if (cur != null && cur.IsCompatibleWith(def.id, binding, rarity, enhanceLevel))
                {
                    long room = (long)int.MaxValue - cur.quantity;
                    if (room > 0)
                    {
                        int add = (int)Math.Min(room, remaining);
                        cur.quantity += add;
                        remaining -= add;
                        touched.Add(cur);
                    }
                }
            }

            while (remaining > 0)
            {
                int free = FirstEmptySlot();
                int add = (int)Math.Min(int.MaxValue, remaining);
                var created = new ItemInstance
                {
                    instanceId = nextId(),
                    templateId = def.id,
                    quantity = add,
                    rarity = rarity,
                    enhanceLevel = enhanceLevel,
                    binding = binding
                };
                slots[free] = created;
                remaining -= add;
                touched.Add(created);
            }
            return true;
        }

        public bool TryAddExistingUnique(ItemInstance instance)
        {
            if (instance == null) return false;
            int free = FirstEmptySlot();
            if (free < 0) return false;
            if (!string.IsNullOrEmpty(instance.templateId) && !knownStackable.ContainsKey(instance.templateId))
                knownStackable[instance.templateId] = false;
            instance.quantity = 1;
            slots[free] = instance;
            return true;
        }

        public bool TryRemoveFromSlot(int slotIndex, int quantity, out ItemInstance removed)
        {
            removed = null;
            if (slotIndex < 0 || slotIndex >= slots.Length || quantity <= 0) return false;
            var cur = slots[slotIndex];
            if (cur == null || cur.quantity < quantity) return false;

            if (cur.quantity == quantity)
            {
                removed = cur;
                slots[slotIndex] = null;
            }
            else
            {
                cur.quantity -= quantity;
                removed = new ItemInstance
                {
                    instanceId = nextId(),
                    templateId = cur.templateId,
                    quantity = quantity,
                    rarity = cur.rarity,
                    enhanceLevel = cur.enhanceLevel,
                    binding = cur.binding
                };
            }
            return true;
        }

        public bool TryRemoveByInstanceId(long instanceId, int quantity, out ItemInstance removed)
        {
            removed = null;
            int idx = FindSlotByInstanceId(instanceId);
            return idx >= 0 && TryRemoveFromSlot(idx, quantity, out removed);
        }

        public bool TryRemoveTemplateQuantity(string templateId, int quantity)
        {
            if (quantity <= 0 || CountTemplate(templateId) < quantity) return false;
            int remaining = quantity;
            for (int i = 0; i < slots.Length && remaining > 0; i++)
            {
                var cur = slots[i];
                if (cur == null || !string.Equals(cur.templateId, templateId, StringComparison.Ordinal)) continue;
                int take = Math.Min(cur.quantity, remaining);
                cur.quantity -= take;
                remaining -= take;
                if (cur.quantity == 0) slots[i] = null;
            }
            return true;
        }

        public bool TrySplitStack(int slotIndex, int splitQuantity, out int destinationSlot, out string reason)
            => TrySplitStack(slotIndex, splitQuantity, null, out destinationSlot, out reason);

        public bool TrySplitStack(
            int slotIndex,
            int splitQuantity,
            Func<string, bool> isStackable,
            out int destinationSlot,
            out string reason)
        {
            destinationSlot = -1;
            if (slotIndex < 0 || slotIndex >= slots.Length)
            {
                reason = "Ô hành trang không hợp lệ";
                return false;
            }

            var cur = slots[slotIndex];
            if (cur == null)
            {
                reason = "Ô hành trang trống";
                return false;
            }

            if (!IsEntryStackable(cur, isStackable))
            {
                reason = "Vật phẩm này không thể chia chồng";
                return false;
            }

            if (splitQuantity < 1 || splitQuantity >= cur.quantity)
            {
                reason = "Số lượng tách phải nằm trong 1..(số lượng hiện có - 1)";
                return false;
            }

            int free = FirstEmptySlot();
            if (free < 0)
            {
                reason = $"Hành trang đầy ({UsedSlots}/{Capacity}), cần thêm 1 ô trống để tách";
                return false;
            }

            cur.quantity -= splitQuantity;
            slots[free] = new ItemInstance
            {
                instanceId = nextId(),
                templateId = cur.templateId,
                quantity = splitQuantity,
                rarity = cur.rarity,
                enhanceLevel = cur.enhanceLevel,
                binding = cur.binding
            };
            destinationSlot = free;
            reason = string.Empty;
            return true;
        }

        public void SortAndMerge(Func<string, int> categoryOrder)
            => SortAndMerge(categoryOrder, null);

        public void SortAndMerge(Func<string, int> categoryOrder, Func<string, bool> isStackable)
        {
            // Pass 1 (NSO bagSort/boxSort style): merge compatible stackable stacks forward.
            for (int i = 0; i < slots.Length; i++)
            {
                var target = slots[i];
                if (target == null || !IsEntryStackable(target, isStackable)) continue;

                for (int j = i + 1; j < slots.Length; j++)
                {
                    var source = slots[j];
                    if (source == null || !IsEntryStackable(source, isStackable)) continue;
                    if (!target.IsCompatibleWith(source.templateId, source.binding, source.rarity, source.enhanceLevel)) continue;

                    long room = (long)int.MaxValue - target.quantity;
                    if (room <= 0) break;

                    int move = (int)Math.Min(room, source.quantity);
                    target.quantity += move;
                    source.quantity -= move;
                    if (source.quantity <= 0) slots[j] = null;
                }
            }

            // Pass 2: deterministic category + template + enhance + rarity ordering, compacted to slot 0..N-1.
            var items = new List<ItemInstance>(UsedSlots);
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null) items.Add(slots[i]);
            }

            items.Sort((a, b) =>
            {
                int catA = categoryOrder != null ? categoryOrder(a.templateId) : 0;
                int catB = categoryOrder != null ? categoryOrder(b.templateId) : 0;
                int cmp = catA.CompareTo(catB);
                if (cmp != 0) return cmp;

                cmp = string.Compare(a.templateId, b.templateId, StringComparison.Ordinal);
                if (cmp != 0) return cmp;

                cmp = b.enhanceLevel.CompareTo(a.enhanceLevel);
                if (cmp != 0) return cmp;

                cmp = ((int)b.rarity).CompareTo((int)a.rarity);
                if (cmp != 0) return cmp;

                cmp = ((int)a.binding).CompareTo((int)b.binding);
                if (cmp != 0) return cmp;

                return a.instanceId.CompareTo(b.instanceId);
            });

            Array.Clear(slots, 0, slots.Length);
            for (int i = 0; i < items.Count; i++) slots[i] = items[i];
        }

        public bool CanDiscard(
            int slotIndex,
            Func<string, bool> isQuestItem,
            out bool requiresConfirmation,
            out string reason)
        {
            requiresConfirmation = false;
            if (slotIndex < 0 || slotIndex >= slots.Length || slots[slotIndex] == null)
            {
                reason = "Ô hành trang trống";
                return false;
            }

            var cur = slots[slotIndex];
            if (cur.binding == ItemBinding.QuestBound ||
                cur.binding == ItemBinding.TutorialStarter ||
                (isQuestItem != null && isQuestItem(cur.templateId)))
            {
                reason = "Không thể hủy vật phẩm nhiệm vụ hoặc vật phẩm gắn kết";
                return false;
            }

            requiresConfirmation = cur.rarity >= ItemRarity.Rare || cur.enhanceLevel >= 1;
            reason = string.Empty;
            return true;
        }

        public bool TryDiscard(
            int slotIndex,
            Func<string, bool> isQuestItem,
            bool confirmed,
            out string reason)
        {
            if (!CanDiscard(slotIndex, isQuestItem, out var requiresConfirmation, out reason))
                return false;

            if (requiresConfirmation && !confirmed)
            {
                reason = "Vật phẩm Hiếm trở lên hoặc đã cường hóa cần xác nhận để hủy";
                return false;
            }

            slots[slotIndex] = null;
            reason = string.Empty;
            return true;
        }

        private bool IsEntryStackable(ItemInstance entry, Func<string, bool> isStackable)
        {
            if (entry == null) return false;
            if (isStackable != null) return isStackable(entry.templateId);
            if (entry.quantity > 1) return true;
            if (entry.enhanceLevel > 0) return false;
            return !knownStackable.TryGetValue(entry.templateId, out var known) || known;
        }

        private int FirstEmptySlot()
        {
            for (int i = 0; i < slots.Length; i++) if (slots[i] == null) return i;
            return -1;
        }
    }
}
