using System;
using System.Collections.Generic;

namespace HuyenLo.Probes.Economy
{
    public sealed class InventoryContainer
    {
        private readonly ItemInstance[] slots;
        private readonly Func<long> nextId;

        public int Capacity => slots.Length;

        public InventoryContainer(int capacity, Func<long> idGenerator)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            slots = new ItemInstance[capacity];
            nextId = idGenerator ?? throw new ArgumentNullException(nameof(idGenerator));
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

        private int FirstEmptySlot()
        {
            for (int i = 0; i < slots.Length; i++) if (slots[i] == null) return i;
            return -1;
        }
    }
}
