using System.Collections.Generic;

namespace HuyenLo.Probes.Economy
{
    public static class ShopRules
    {
        public static List<ItemDefinition> GetBuyCatalog(NpcId npc, ArenaItemCatalog catalog, int playerClass)
        {
            var list = new List<ItemDefinition>();
            if (catalog == null) return list;

            foreach (var def in catalog.items)
            {
                if (def == null || !def.IsSoldInShop) continue;
                switch (npc)
                {
                    case NpcId.YenThao:
                        if (def.category == ItemCategory.Food || def.category == ItemCategory.HpPotion || def.category == ItemCategory.MpPotion)
                            list.Add(def);
                        break;
                    case NpcId.BachLuyen:
                        if (def.category == ItemCategory.EnhanceStone)
                            list.Add(def);
                        else if (def.IsEquipment && def.tier is 1 or 2)
                        {
                            // Keep off-class weapons out of or disabled in weapon shop; show current class weapons when chosen.
                            if (def.equipSlot != EquipmentSlot.Weapon || playerClass == 0 || EnhancementRules.MatchesClass(def.classGate, playerClass))
                                list.Add(def);
                        }
                        break;
                    case NpcId.MocAn:
                        if (def.category == ItemCategory.Utility)
                            list.Add(def);
                        break;
                }
            }
            return list;
        }

        public static bool CanBuy(NpcId npc, ItemDefinition def, int playerClass, out string reason)
        {
            if (def == null || !def.IsSoldInShop) { reason = "Món này không bán ở cửa hàng"; return false; }

            switch (npc)
            {
                case NpcId.YenThao:
                    if (def.category != ItemCategory.Food && def.category != ItemCategory.HpPotion && def.category != ItemCategory.MpPotion)
                    { reason = "Yên Thảo chỉ bán thức ăn và bình hồi phục"; return false; }
                    break;
                case NpcId.BachLuyen:
                    if (def.category != ItemCategory.EnhanceStone && !(def.IsEquipment && def.tier is 1 or 2))
                    { reason = "Bách Luyện không bán món này"; return false; }
                    if (def.IsEquipment && def.equipSlot == EquipmentSlot.Weapon && !EnhancementRules.MatchesClass(def.classGate, playerClass))
                    { reason = playerClass == 0 ? "Cần nhập phái Kiếm hoặc Cung trước khi mua vũ khí" : "Vũ khí trái phái không thể mua tại shop"; return false; }
                    break;
                case NpcId.MocAn:
                    if (def.category != ItemCategory.Utility)
                    { reason = "Mộc An chỉ bán Hồi Sinh Phù và Tẩy Mạch Phù"; return false; }
                    break;
                default:
                    reason = "NPC này không mở cửa hàng";
                    return false;
            }
            reason = "";
            return true;
        }

        public static bool CanSell(NpcId npc, ItemInstance inst, ItemDefinition def, bool isEquipped, out string reason)
        {
            if (inst == null || def == null) { reason = "Chưa chọn vật phẩm"; return false; }
            if (isEquipped) { reason = "Đang mặc — hãy tháo trang bị trước khi bán"; return false; }
            if (inst.binding != ItemBinding.None) { reason = "Vật phẩm ràng buộc nhiệm vụ không thể bán"; return false; }
            if (!def.canSell || def.sellPriceCommon <= 0) { reason = "Vật phẩm này không thể bán"; return false; }

            switch (npc)
            {
                case NpcId.BachLuyen:
                    reason = "";
                    return true;
                case NpcId.YenThao:
                    if (def.category == ItemCategory.Food || def.category == ItemCategory.HpPotion || def.category == ItemCategory.MpPotion)
                    { reason = ""; return true; }
                    reason = "Bán tại Bách Luyện";
                    return false;
                case NpcId.MocAn:
                    if (def.category == ItemCategory.Utility)
                    { reason = ""; return true; }
                    reason = "Bán tại Bách Luyện";
                    return false;
                default:
                    reason = "NPC này không thu mua đồ";
                    return false;
            }
        }
    }
}
