namespace HuyenLo.Probes.Economy
{
    public readonly struct EnhanceStepCost
    {
        public readonly int targetLevel;
        public readonly int successRatePct;
        public readonly int goldCost;
        public readonly int stoneCost;

        public EnhanceStepCost(int targetLevel, int successRatePct, int goldCost, int stoneCost)
        {
            this.targetLevel = targetLevel;
            this.successRatePct = successRatePct;
            this.goldCost = goldCost;
            this.stoneCost = stoneCost;
        }
    }

    public static class EnhancementRules
    {
        public const string EnhanceStoneTemplateId = "mat_huyen_tinh_thach";

        private static readonly EnhanceStepCost[] Steps =
        {
            default, // +0 unused
            new EnhanceStepCost(1, 100, 100, 1),
            new EnhanceStepCost(2, 90, 200, 1),
            new EnhanceStepCost(3, 80, 350, 2),
            new EnhanceStepCost(4, 65, 550, 3),
            new EnhanceStepCost(5, 45, 850, 5),
            new EnhanceStepCost(6, 35, 1300, 7),
            new EnhanceStepCost(7, 25, 2000, 10),
            new EnhanceStepCost(8, 15, 3200, 14)
        };

        public static int MaxEnhanceLevelForTier(int tier) => tier switch
        {
            1 => 4,
            2 => 6,
            3 => 8,
            _ => 0
        };

        public static bool TryGetNextStepCost(ItemDefinition def, int currentEnhanceLevel, out EnhanceStepCost cost, out string reason)
        {
            cost = default;
            if (def == null) { reason = "Chưa chọn trang bị"; return false; }
            if (!def.canEnhance) { reason = $"{def.displayName} không thể cường hóa"; return false; }
            int cap = MaxEnhanceLevelForTier(def.tier);
            if (currentEnhanceLevel >= cap)
            {
                reason = $"Đã chạm trần bậc {TierRoman(def.tier)} (+{cap})";
                return false;
            }
            cost = Steps[currentEnhanceLevel + 1];
            reason = "";
            return true;
        }

        public static string TierRoman(int tier) => tier switch
        {
            1 => "I",
            2 => "II",
            3 => "III",
            _ => "0"
        };

        public static bool ValidateTransfer(
            ItemInstance source, ItemDefinition srcDef,
            ItemInstance target, ItemDefinition dstDef,
            int playerLevel, int playerClass,
            out int goldCost, out int stoneCost, out int newTargetEnhance, out string reason)
        {
            goldCost = stoneCost = newTargetEnhance = 0;
            if (source == null || srcDef == null) { reason = "Chưa chọn trang bị nguồn trong túi"; return false; }
            if (target == null || dstDef == null) { reason = "Chưa chọn trang bị đích trong túi"; return false; }
            if (source.instanceId == target.instanceId) { reason = "Nguồn và đích phải là hai món khác nhau"; return false; }
            if (!srcDef.IsEquipment || !dstDef.IsEquipment) { reason = "Chỉ chuyển giao giữa các trang bị"; return false; }
            if (!srcDef.canTransfer || !dstDef.canTransfer || source.binding != ItemBinding.None || target.binding != ItemBinding.None)
            {
                reason = "Vật phẩm nhiệm vụ / khởi đầu không thể chuyển giao";
                return false;
            }
            if (srcDef.equipSlot != dstDef.equipSlot)
            {
                reason = "Nguồn và đích phải cùng loại ô trang bị";
                return false;
            }
            if (dstDef.equipSlot == EquipmentSlot.Weapon)
            {
                if (srcDef.classGate != dstDef.classGate)
                {
                    reason = "Vũ khí nguồn và đích phải cùng loại Kiếm hoặc Cung";
                    return false;
                }
                if (!MatchesClass(dstDef.classGate, playerClass))
                {
                    reason = "Chưa đúng phái để nhận chuyển giao vũ khí này";
                    return false;
                }
            }
            if (playerLevel < dstDef.requiredLevel)
            {
                reason = $"Cần cấp {dstDef.requiredLevel} để mặc trang bị đích";
                return false;
            }

            int tierDiff = dstDef.tier - srcDef.tier;
            if (tierDiff < 0 || tierDiff > 1)
            {
                reason = tierDiff < 0
                    ? "Không thể chuyển giao xuống bậc thấp hơn"
                    : "Chỉ được chuyển cùng bậc hoặc lên đúng 1 bậc kế tiếp (cấm I → III)";
                return false;
            }

            int targetCap = MaxEnhanceLevelForTier(dstDef.tier);
            int candidate = source.enhanceLevel > target.enhanceLevel ? source.enhanceLevel : target.enhanceLevel;
            if (candidate <= target.enhanceLevel)
            {
                reason = $"Cấp đích (+{target.enhanceLevel}) không tăng sau khi chuyển từ nguồn (+{source.enhanceLevel})";
                return false;
            }
            if (candidate > targetCap)
            {
                reason = $"Cấp chuyển (+{candidate}) vượt trần bậc {TierRoman(dstDef.tier)} (+{targetCap})";
                return false;
            }

            newTargetEnhance = candidate;
            if (tierDiff == 0)
            {
                goldCost = 800;
                stoneCost = 0;
            }
            else
            {
                goldCost = 500;
                stoneCost = 2;
            }
            reason = "";
            return true;
        }

        public static bool MatchesClass(WeaponClassGate gate, int playerClass) => gate switch
        {
            WeaponClassGate.Any => true,
            WeaponClassGate.Novice => playerClass == 0,
            WeaponClassGate.Sword => playerClass == 1,
            WeaponClassGate.Bow => playerClass == 2,
            _ => false
        };
    }
}
