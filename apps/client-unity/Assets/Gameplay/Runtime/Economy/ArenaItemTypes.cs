using System;
using System.Collections.Generic;
using UnityEngine;

namespace HuyenLo.Probes.Economy
{
    public enum ItemCategory
    {
        Equipment,
        Food,
        HpPotion,
        MpPotion,
        Utility,
        EnhanceStone,
        Material,
        GoldIngot,
        SkillManual,
        QuestItem
    }

    public enum EquipmentSlot
    {
        Weapon = 0,
        Armor = 1,
        Ring = 2,
        Necklace = 3,
        JadeCharm = 4,
        SpiritSeal = 5
    }

    public enum WeaponClassGate
    {
        Any = 0,
        Novice = 1,
        Sword = 2,
        Bow = 3
    }

    public enum ItemRarity
    {
        Common = 0,
        Uncommon = 1,
        Rare = 2,
        Epic = 3
    }

    public enum ItemBinding
    {
        None = 0,
        QuestBound = 1,
        TutorialStarter = 2
    }

    public enum PriceStatus
    {
        Canonical = 0,
        ProbeOpenEstimate = 1,
        DropOnly = 2,
        Unsellable = 3
    }

    public enum AttributeType
    {
        STR = 0,
        VIT = 1,
        INT = 2,
        AGI = 3
    }

    public enum NpcId
    {
        LamBa = 0,
        YenThao = 1,
        BachLuyen = 2,
        MocAn = 3,
        PhongDu = 4,
        DiepLam = 5,
        HaoVu = 6
    }

    public enum DevProfileId
    {
        SwordLv20 = 0,
        BowLv20 = 1,
        FreshLv20 = 2,
        NoviceLv1 = 3
    }

    [Serializable]
    public struct CharacterAttributes
    {
        public int str;
        public int vit;
        public int intel;
        public int agi;

        public int Spent => Mathf.Max(0, str) + Mathf.Max(0, vit) + Mathf.Max(0, intel) + Mathf.Max(0, agi);
    }

    [Serializable]
    public sealed class ItemDefinition
    {
        public string id;
        public string artCode;
        public string displayName;
        [TextArea(1, 3)] public string description;
        public ItemCategory category;
        public EquipmentSlot equipSlot;
        public int tier; // 0: starter/none, 1..3: Bậc I..III
        public int requiredLevel = 1;
        public WeaponClassGate classGate = WeaponClassGate.Any;
        public ItemRarity defaultRarity = ItemRarity.Common;
        public bool stackable = true;
        public bool canSell = true;
        public bool canEnhance;
        public bool canStoreInStorage = true;
        public bool canTransfer;
        public PriceStatus priceStatus = PriceStatus.Canonical;
        public int buyPrice; // 0 = not sold in shop
        public int sellPriceCommon;
        public string armorVisualId; // "hac-giap", "xich-diem", "kim-long"
        public int unlockSkillIndex = -1; // 1..6 for manuals

        [Header("Equipment Base Stats (Common +0)")]
        public float baseHp;
        public float baseMp;
        public float baseAtk;
        public float baseAtkPct;
        public float baseDef;
        public float baseAcc;
        public float baseEva;
        public float baseCritPct;
        public float baseMoveSpeedPct;

        [Header("Consumable Effects")]
        public int foodHpPerTick;
        public int foodMpPerTick;
        public float foodDurationSeconds;
        public float potionRestorePct;

        public Sprite icon;

        public bool IsEquipment => category == ItemCategory.Equipment;
        public bool IsSoldInShop => buyPrice > 0;
    }

    [Serializable]
    public sealed class ItemInstance
    {
        public long instanceId;
        public string templateId;
        public int quantity;
        public ItemRarity rarity;
        public int enhanceLevel;
        public ItemBinding binding;

        public ItemInstance Clone() => new ItemInstance
        {
            instanceId = instanceId,
            templateId = templateId,
            quantity = quantity,
            rarity = rarity,
            enhanceLevel = enhanceLevel,
            binding = binding
        };

        public bool IsCompatibleWith(string otherTemplate, ItemBinding otherBinding, ItemRarity otherRarity, int otherEnhance)
            => string.Equals(templateId, otherTemplate, StringComparison.Ordinal)
               && binding == otherBinding
               && rarity == otherRarity
               && enhanceLevel == otherEnhance;
    }

    public readonly struct ActionResult
    {
        public readonly bool ok;
        public readonly string message;

        public ActionResult(bool ok, string message)
        {
            this.ok = ok;
            this.message = message;
        }

        public static ActionResult Success(string msg) => new ActionResult(true, msg);
        public static ActionResult Fail(string msg) => new ActionResult(false, msg);
    }
}
