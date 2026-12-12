using System;
using System.Collections.Generic;
using UnityEngine;

namespace HuyenLo.Probes.Economy
{
    public readonly struct EvaluatedItemStats
    {
        public readonly float hp;
        public readonly float mp;
        public readonly float atk;
        public readonly float atkPct;
        public readonly float def;
        public readonly float acc;
        public readonly float eva;
        public readonly float critPct;
        public readonly float moveSpeedPct;
        public readonly bool tinhHoa1Unlocked;
        public readonly bool tinhHoa2Unlocked;
        public readonly string tinhHoa1Text;
        public readonly string tinhHoa2Text;

        public EvaluatedItemStats(
            float hp, float mp, float atk, float atkPct, float def, float acc, float eva, float critPct, float moveSpeedPct,
            bool th1, bool th2, string th1Text, string th2Text)
        {
            this.hp = hp;
            this.mp = mp;
            this.atk = atk;
            this.atkPct = atkPct;
            this.def = def;
            this.acc = acc;
            this.eva = eva;
            this.critPct = critPct;
            this.moveSpeedPct = moveSpeedPct;
            tinhHoa1Unlocked = th1;
            tinhHoa2Unlocked = th2;
            tinhHoa1Text = th1Text;
            tinhHoa2Text = th2Text;
        }
    }

    public readonly struct EvaluatedCharacterStats
    {
        public readonly float rawHp;
        public readonly float rawMp;
        public readonly float rawAtk;
        public readonly float rawDef;
        public readonly float rawAcc;
        public readonly float rawEva;
        public readonly float critPct;
        public readonly float skillDamageBonus;
        public readonly float moveSpeedMultiplier;
        public readonly bool hasPassiveLv5;
        public readonly string passiveName;

        public int MaxHp => Mathf.Max(1, RoundHalfUp(rawHp));
        public int MaxMp => Mathf.Max(0, RoundHalfUp(rawMp));
        public int Attack => Mathf.Max(1, RoundHalfUp(rawAtk));
        public int Defense => Mathf.Max(0, RoundHalfUp(rawDef));
        public int Accuracy => Mathf.Max(1, RoundHalfUp(rawAcc));
        public int Evasion => Mathf.Max(0, RoundHalfUp(rawEva));
        public float CritChance => Mathf.Clamp01(critPct / 100f);

        public EvaluatedCharacterStats(
            float rawHp, float rawMp, float rawAtk, float rawDef, float rawAcc, float rawEva,
            float critPct, float skillDamageBonus, float moveSpeedMultiplier, bool hasPassiveLv5, string passiveName)
        {
            this.rawHp = rawHp;
            this.rawMp = rawMp;
            this.rawAtk = rawAtk;
            this.rawDef = rawDef;
            this.rawAcc = rawAcc;
            this.rawEva = rawEva;
            this.critPct = critPct;
            this.skillDamageBonus = skillDamageBonus;
            this.moveSpeedMultiplier = moveSpeedMultiplier;
            this.hasPassiveLv5 = hasPassiveLv5;
            this.passiveName = passiveName;
        }

        public static int RoundHalfUp(float value) => Mathf.FloorToInt(value + 0.5f);
    }

    public static class EquipmentStatEvaluator
    {
        public static readonly float[] RarityMultipliers = { 1f, 1.08f, 1.16f, 1.25f };
        public static readonly float[] RaritySellMultipliers = { 1f, 1.5f, 2f, 3f };
        public static readonly float[] EnhanceMultipliers = { 1.00f, 1.15f, 1.32f, 1.52f, 1.78f, 2.06f, 2.38f, 2.74f, 3.16f };

        public static string RarityName(ItemRarity rarity) => rarity switch
        {
            ItemRarity.Uncommon => "Tinh xảo",
            ItemRarity.Rare => "Quý hiếm",
            ItemRarity.Epic => "Tuyệt phẩm",
            _ => "Thường"
        };

        public static string SlotDisplayName(EquipmentSlot slot) => slot switch
        {
            EquipmentSlot.Weapon => "Vũ khí",
            EquipmentSlot.Armor => "Giáp",
            EquipmentSlot.Ring => "Nhẫn",
            EquipmentSlot.Necklace => "Dây chuyền",
            EquipmentSlot.JadeCharm => "Ngọc bội",
            EquipmentSlot.SpiritSeal => "Pháp ấn",
            _ => slot.ToString()
        };

        private enum TinhHoaStat { None, Attack, AttackPct, Defense, Crit, Evasion, Health, Mana, Accuracy }

        private static readonly (TinhHoaStat stat, float amount)[] WeaponTh1 = { (TinhHoaStat.Attack, 28f), (TinhHoaStat.AttackPct, 8f) };
        private static readonly (TinhHoaStat stat, float amount)[] WeaponTh2 = { (TinhHoaStat.Attack, 65f), (TinhHoaStat.AttackPct, 18f), (TinhHoaStat.Crit, 12f) };
        private static readonly (TinhHoaStat stat, float amount)[] ArmorTh1 = { (TinhHoaStat.Defense, 32f), (TinhHoaStat.Health, 140f) };
        private static readonly (TinhHoaStat stat, float amount)[] ArmorTh2 = { (TinhHoaStat.Defense, 80f), (TinhHoaStat.Health, 360f), (TinhHoaStat.Evasion, 28f) };
        private static readonly (TinhHoaStat stat, float amount)[] RingTh1 = { (TinhHoaStat.Crit, 10f), (TinhHoaStat.Accuracy, 35f) };
        private static readonly (TinhHoaStat stat, float amount)[] RingTh2 = { (TinhHoaStat.Crit, 20f), (TinhHoaStat.Accuracy, 85f), (TinhHoaStat.Attack, 45f) };
        private static readonly (TinhHoaStat stat, float amount)[] NecklaceTh1 = { (TinhHoaStat.Mana, 90f), (TinhHoaStat.Evasion, 36f) };
        private static readonly (TinhHoaStat stat, float amount)[] NecklaceTh2 = { (TinhHoaStat.Mana, 220f), (TinhHoaStat.Evasion, 95f), (TinhHoaStat.Crit, 8f) };
        private static readonly (TinhHoaStat stat, float amount)[] JadeTh1 = { (TinhHoaStat.Health, 160f), (TinhHoaStat.Defense, 22f) };
        private static readonly (TinhHoaStat stat, float amount)[] JadeTh2 = { (TinhHoaStat.Health, 420f), (TinhHoaStat.Defense, 60f), (TinhHoaStat.AttackPct, 10f) };
        private static readonly (TinhHoaStat stat, float amount)[] SealTh1 = { (TinhHoaStat.Accuracy, 45f), (TinhHoaStat.Mana, 55f) };
        private static readonly (TinhHoaStat stat, float amount)[] SealTh2 = { (TinhHoaStat.Accuracy, 110f), (TinhHoaStat.Mana, 140f), (TinhHoaStat.AttackPct, 14f) };

        private static readonly string[] TinhHoa1Descriptions = BuildTinhHoaDescriptions(false);
        private static readonly string[] TinhHoa2Descriptions = BuildTinhHoaDescriptions(true);

        private static string[] BuildTinhHoaDescriptions(bool second)
        {
            var arr = new string[6];
            for (int i = 0; i < arr.Length; i++)
                arr[i] = FormatTinhHoa(TinhHoa((EquipmentSlot)i, second));
            return arr;
        }

        private static (TinhHoaStat stat, float amount)[] TinhHoa(EquipmentSlot slot, bool second) => (slot, second) switch
        {
            (EquipmentSlot.Weapon, false) => WeaponTh1,
            (EquipmentSlot.Weapon, true) => WeaponTh2,
            (EquipmentSlot.Armor, false) => ArmorTh1,
            (EquipmentSlot.Armor, true) => ArmorTh2,
            (EquipmentSlot.Ring, false) => RingTh1,
            (EquipmentSlot.Ring, true) => RingTh2,
            (EquipmentSlot.Necklace, false) => NecklaceTh1,
            (EquipmentSlot.Necklace, true) => NecklaceTh2,
            (EquipmentSlot.JadeCharm, false) => JadeTh1,
            (EquipmentSlot.JadeCharm, true) => JadeTh2,
            (EquipmentSlot.SpiritSeal, false) => SealTh1,
            (EquipmentSlot.SpiritSeal, true) => SealTh2,
            _ => Array.Empty<(TinhHoaStat, float)>()
        };

        private static string FormatTinhHoaOne((TinhHoaStat stat, float amount) bonus) => bonus.stat switch
        {
            TinhHoaStat.Attack => $"Sát thương +{bonus.amount:0}",
            TinhHoaStat.AttackPct => $"Công +{bonus.amount:0}%",
            TinhHoaStat.Defense => $"Phòng thủ +{bonus.amount:0}",
            TinhHoaStat.Crit => $"Chí mạng +{bonus.amount:0}%",
            TinhHoaStat.Evasion => $"Né tránh +{bonus.amount:0}",
            TinhHoaStat.Health => $"Máu +{bonus.amount:0}",
            TinhHoaStat.Mana => $"Linh lực +{bonus.amount:0}",
            TinhHoaStat.Accuracy => $"Chính xác +{bonus.amount:0}",
            _ => ""
        };

        private static string FormatTinhHoa((TinhHoaStat stat, float amount)[] bonuses)
        {
            if (bonuses == null || bonuses.Length == 0) return "";
            var parts = new string[bonuses.Length];
            for (int i = 0; i < bonuses.Length; i++) parts[i] = FormatTinhHoaOne(bonuses[i]);
            return string.Join(", ", parts);
        }

        public static void DescribeTinhHoa(EquipmentSlot slot, out string th1, out string th2)
        {
            int idx = (int)slot;
            if (idx >= 0 && idx < TinhHoa1Descriptions.Length)
            {
                th1 = TinhHoa1Descriptions[idx];
                th2 = TinhHoa2Descriptions[idx];
                return;
            }
            th1 = string.Empty;
            th2 = string.Empty;
        }

        public static EvaluatedItemStats EvaluateItem(ItemDefinition def, ItemRarity rarity, int enhanceLevel)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            int rIdx = Mathf.Clamp((int)rarity, 0, RarityMultipliers.Length - 1);
            int eIdx = def.canEnhance ? Mathf.Clamp(enhanceLevel, 0, EnhancementRules.MaxEnhanceLevelForTier(def.tier)) : 0;
            float rMult = RarityMultipliers[rIdx];
            float eMult = EnhanceMultipliers[eIdx];

            float hp = def.baseHp * rMult * eMult;
            float mp = def.baseMp * rMult * eMult;
            float atk = def.baseAtk * rMult * eMult;
            float atkPct = def.baseAtkPct > 0f ? def.baseAtkPct * rMult + eIdx * 2.5f : 0f;
            float defStat = def.baseDef * rMult * eMult;

            // ACC/EVA gốc chịu phẩm chất nhưng KHÔNG nhân hệ số cường hóa; thưởng theo cấp mở thêm từ +1..+8.
            float acc = def.baseAcc * rMult;
            float eva = def.baseEva * rMult;
            float crit = def.baseCritPct;
            float speed = def.baseMoveSpeedPct;

            switch (def.equipSlot)
            {
                case EquipmentSlot.Weapon: crit += eIdx * 1.0f; break;
                case EquipmentSlot.Ring: crit += eIdx * 1.5f; acc += eIdx * 4f; break;
                case EquipmentSlot.Necklace: eva += eIdx * 6f; break;
                case EquipmentSlot.SpiritSeal: acc += eIdx * 5f; break;
            }

            bool th1 = eIdx >= 4;
            bool th2 = eIdx >= 8;
            if (th1) ApplyTinhHoa(TinhHoa(def.equipSlot, second: false));
            if (th2) ApplyTinhHoa(TinhHoa(def.equipSlot, second: true));

            void ApplyTinhHoa((TinhHoaStat stat, float amount)[] bonuses)
            {
                if (bonuses == null) return;
                for (int i = 0; i < bonuses.Length; i++)
                {
                    var bonus = bonuses[i];
                    switch (bonus.stat)
                    {
                        case TinhHoaStat.Attack: atk += bonus.amount; break;
                        case TinhHoaStat.AttackPct: atkPct += bonus.amount; break;
                        case TinhHoaStat.Defense: defStat += bonus.amount; break;
                        case TinhHoaStat.Crit: crit += bonus.amount; break;
                        case TinhHoaStat.Evasion: eva += bonus.amount; break;
                        case TinhHoaStat.Health: hp += bonus.amount; break;
                        case TinhHoaStat.Mana: mp += bonus.amount; break;
                        case TinhHoaStat.Accuracy: acc += bonus.amount; break;
                    }
                }
            }

            DescribeTinhHoa(def.equipSlot, out string th1Text, out string th2Text);
            return new EvaluatedItemStats(hp, mp, atk, atkPct, defStat, acc, eva, crit, speed, th1, th2, th1Text, th2Text);
        }

        public static EvaluatedCharacterStats EvaluateCharacter(
            int level,
            int playerClass,
            int classChosenLevel,
            CharacterAttributes attrs,
            IReadOnlyDictionary<EquipmentSlot, ItemInstance> equipped,
            ArenaItemCatalog catalog)
        {
            int lv = Mathf.Clamp(level, 1, 20);
            int c = Mathf.Clamp(classChosenLevel, 5, 20);

            float hp = (playerClass == 2 && lv >= c)
                ? 120f + 10f * (c - 1) + 8f * (lv - c)
                : 120f + 10f * (lv - 1);
            float mp = 60f + 4f * (lv - 1);
            float atk = 12f + 1.2f * (lv - 1);
            float def = 5f + 0.6f * (lv - 1);
            float acc = 60f + 4f * (lv - 1);
            float eva = 20f + 2f * (lv - 1);
            float crit = 5f;

            hp += attrs.vit * 8f;
            def += attrs.vit * 0.10f;
            atk += attrs.str * 0.70f;
            mp += attrs.intel * 5f;
            float skillDmgBonus = 1f + attrs.intel * 0.0035f;
            acc += attrs.agi * 6f;
            eva += attrs.agi * 6f;
            float armorMovePct = 0f;
            float totalAtkPct = 0f;

            if (equipped != null && catalog != null)
            {
                foreach (var kv in equipped)
                {
                    var inst = kv.Value;
                    if (inst == null) continue;
                    var defItem = catalog.Get(inst.templateId);
                    if (defItem == null) continue;
                    var itemStats = EvaluateItem(defItem, inst.rarity, inst.enhanceLevel);
                    hp += itemStats.hp;
                    mp += itemStats.mp;
                    atk += itemStats.atk;
                    totalAtkPct += itemStats.atkPct;
                    def += itemStats.def;
                    acc += itemStats.acc;
                    eva += itemStats.eva;
                    crit += itemStats.critPct;
                    armorMovePct += itemStats.moveSpeedPct;
                }
            }
            if (totalAtkPct > 0f)
                atk *= 1f + totalAtkPct / 100f;

            bool passive = lv >= 5 && (playerClass == 1 || playerClass == 2);
            string passiveName = playerClass == 1 ? "Kiếm Cốt" : playerClass == 2 ? "Linh Mục" : "";
            if (passive && playerClass == 1)
            {
                hp *= 1.10f;
                def *= 1.08f;
            }
            else if (passive && playerClass == 2)
            {
                mp *= 1.10f;
                acc *= 1.08f;
            }

            float moveMult = 1f + 0.0005f * attrs.agi + armorMovePct / 100f;
            return new EvaluatedCharacterStats(hp, mp, atk, def, acc, eva, crit, skillDmgBonus, moveMult, passive, passiveName);
        }

        public static int ComputeSellPrice(ItemDefinition def, ItemRarity rarity)
        {
            if (def == null || !def.canSell) return 0;
            if (!def.IsEquipment) return Mathf.Max(0, def.sellPriceCommon);
            int idx = Mathf.Clamp((int)rarity, 0, RaritySellMultipliers.Length - 1);
            return Mathf.FloorToInt(def.sellPriceCommon * RaritySellMultipliers[idx]);
        }
    }
}
