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
        public static readonly float[] EnhanceMultipliers = { 1.00f, 1.09f, 1.19f, 1.30f, 1.43f, 1.57f, 1.72f, 1.88f, 2.06f };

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

        private enum TinhHoaStat { None, Attack, Defense, Crit, Evasion, Health, Mana, Accuracy }

        private static (TinhHoaStat stat, float amount) TinhHoa(EquipmentSlot slot, bool second) => slot switch
        {
            EquipmentSlot.Weapon => second ? (TinhHoaStat.Crit, 10f) : (TinhHoaStat.Attack, 12f),
            EquipmentSlot.Armor => (TinhHoaStat.Defense, second ? 22f : 10f),
            EquipmentSlot.Ring => (TinhHoaStat.Crit, second ? 20f : 7f),
            EquipmentSlot.Necklace => second ? (TinhHoaStat.Evasion, 40f) : (TinhHoaStat.Mana, 42f),
            EquipmentSlot.JadeCharm => (TinhHoaStat.Health, second ? 160f : 65f),
            EquipmentSlot.SpiritSeal => (TinhHoaStat.Accuracy, second ? 50f : 22f),
            _ => (TinhHoaStat.None, 0f)
        };

        private static string FormatTinhHoa((TinhHoaStat stat, float amount) bonus) => bonus.stat switch
        {
            TinhHoaStat.Attack => $"Sát thương: +{bonus.amount:0}",
            TinhHoaStat.Defense => $"Phòng thủ: +{bonus.amount:0}",
            TinhHoaStat.Crit => $"Chí mạng: +{bonus.amount:0}%",
            TinhHoaStat.Evasion => $"Né tránh: +{bonus.amount:0}",
            TinhHoaStat.Health => $"Máu: +{bonus.amount:0}",
            TinhHoaStat.Mana => $"Linh lực: +{bonus.amount:0}",
            TinhHoaStat.Accuracy => $"Chính xác: +{bonus.amount:0}",
            _ => ""
        };

        public static void DescribeTinhHoa(EquipmentSlot slot, out string th1, out string th2)
        {
            th1 = FormatTinhHoa(TinhHoa(slot, second: false));
            th2 = FormatTinhHoa(TinhHoa(slot, second: true));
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
            float atkPct = def.baseAtkPct > 0f ? def.baseAtkPct * rMult + eIdx * 1.5f : 0f;
            float defStat = def.baseDef * rMult * eMult;

            // ACC/EVA gốc chịu phẩm chất nhưng KHÔNG nhân hệ số cường hóa.
            float acc = def.baseAcc * rMult;
            float eva = def.baseEva * rMult;
            float crit = def.baseCritPct;
            float speed = def.baseMoveSpeedPct;

            switch (def.equipSlot)
            {
                case EquipmentSlot.Weapon: crit += eIdx * 0.75f; break;
                case EquipmentSlot.Ring: crit += eIdx * 1.25f; acc += eIdx * 2f; break;
                case EquipmentSlot.Necklace: eva += eIdx * 4f; break;
                case EquipmentSlot.SpiritSeal: acc += eIdx * 3f; break;
            }

            bool th1 = eIdx >= 4;
            bool th2 = eIdx >= 8;
            if (th1) ApplyTinhHoa(TinhHoa(def.equipSlot, second: false));
            if (th2) ApplyTinhHoa(TinhHoa(def.equipSlot, second: true));

            void ApplyTinhHoa((TinhHoaStat stat, float amount) bonus)
            {
                switch (bonus.stat)
                {
                    case TinhHoaStat.Attack: atk += bonus.amount; break;
                    case TinhHoaStat.Defense: defStat += bonus.amount; break;
                    case TinhHoaStat.Crit: crit += bonus.amount; break;
                    case TinhHoaStat.Evasion: eva += bonus.amount; break;
                    case TinhHoaStat.Health: hp += bonus.amount; break;
                    case TinhHoaStat.Mana: mp += bonus.amount; break;
                    case TinhHoaStat.Accuracy: acc += bonus.amount; break;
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
