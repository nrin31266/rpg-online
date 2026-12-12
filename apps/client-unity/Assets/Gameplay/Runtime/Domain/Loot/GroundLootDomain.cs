using System;
using System.Collections.Generic;
using UnityEngine;

namespace HuyenLo.Gameplay.Domain
{
    public enum GroundLootCategory
    {
        None = 0,
        Gold = 1,
        Material = 2,
        Potion = 3,
        EnhanceStone = 4,
        Gear = 5,
        QuestItem = 6,
        ReviveScroll = 7,
        GoldIngot = 8
    }

    /// <summary>
    /// Authoritative ground loot drop entity in a map zone, decoupled from scene presentation.
    /// </summary>
    public sealed class GroundDropEntry
    {
        private readonly HashSet<int> contributorIds;

        public long DropId { get; }
        public string TemplateId { get; }
        public int GoldAmount { get; }
        public int Quantity { get; }
        public int RarityIndex { get; }
        public int EnhanceLevel { get; }
        public int OwnerId { get; }
        public float SpawnTime { get; }
        public float OwnerLockUntil { get; }
        public float ContributorLockUntil { get; }
        public float ExpiresAt { get; }
        public Vector2 Position { get; }
        public Vector2 SpawnOrigin { get; }
        public bool IsQuestItem { get; }
        public bool IsBossDrop { get; }
        public bool IsLinhBienDrop { get; }
        public int MobLevel { get; }
        public int OwnerLevelAtDeath { get; }
        public string QuestId { get; }
        public GroundLootCategory Category { get; }

        public bool IsCurrency => GoldAmount > 0 && string.IsNullOrEmpty(TemplateId);
        public bool HasContributorWindow => contributorIds != null && contributorIds.Count > 0;

        public GroundDropEntry(
            long dropId,
            string templateId,
            int goldAmount,
            int quantity,
            int rarityIndex,
            int enhanceLevel,
            int ownerId,
            float spawnTime,
            float ownerLockUntil,
            float contributorLockUntil,
            float expiresAt,
            Vector2 position,
            bool isQuestItem,
            bool isBossDrop,
            bool isLinhBienDrop = false,
            string questId = null,
            GroundLootCategory category = GroundLootCategory.None,
            IEnumerable<int> contributors = null,
            Vector2? spawnOrigin = null,
            int mobLevel = 0,
            int ownerLevelAtDeath = 0)
        {
            DropId = dropId;
            TemplateId = templateId ?? string.Empty;
            GoldAmount = goldAmount;
            Quantity = quantity;
            RarityIndex = rarityIndex;
            EnhanceLevel = enhanceLevel;
            OwnerId = ownerId;
            SpawnTime = spawnTime;
            OwnerLockUntil = ownerLockUntil;
            ContributorLockUntil = contributorLockUntil;
            ExpiresAt = expiresAt;
            Position = position;
            SpawnOrigin = spawnOrigin ?? position;
            IsQuestItem = isQuestItem;
            IsBossDrop = isBossDrop;
            IsLinhBienDrop = isLinhBienDrop;
            MobLevel = mobLevel;
            OwnerLevelAtDeath = ownerLevelAtDeath;
            QuestId = questId ?? string.Empty;
            Category = category;

            if (contributors != null)
            {
                foreach (var id in contributors)
                {
                    if (id <= 0) continue;
                    contributorIds ??= new HashSet<int>();
                    contributorIds.Add(id);
                }
            }
        }

        public bool IsContributor(int actorId) => contributorIds != null && contributorIds.Contains(actorId);
    }

    /// <summary>
    /// Pure C# ground drop ledger for one map/zone: enforces zone cap, ownership/contributor/FFA windows,
    /// quest-item permanent owner lock, pickup range, and expiry cleanup.
    /// </summary>
    public sealed class GroundLootContainer
    {
        public const int DefaultMaxActiveDropsPerZone = 100;
        public const float DefaultPickupRange = 1.5f;
        public const float NormalOwnerLockSeconds = 8f;
        public const float NormalContributorWindowSeconds = 20f;
        public const float NormalDespawnSeconds = 60f;
        public const float BossOwnerLockSeconds = 12f;
        public const float BossContributorWindowSeconds = 30f;
        public const float BossDespawnSeconds = 90f;

        private const float DistanceEpsilon = 1e-4f;

        private readonly List<GroundDropEntry> entries = new List<GroundDropEntry>();
        private long nextDropId = 1;
        private readonly Func<long> allocateDropId;

        public int Capacity { get; }
        public float PickupRange { get; }
        public int Count => entries.Count;
        public IReadOnlyList<GroundDropEntry> Entries => entries;

        public GroundLootContainer(
            int capacity = DefaultMaxActiveDropsPerZone,
            float pickupRange = DefaultPickupRange,
            long startingDropId = 1,
            Func<long> allocateDropId = null)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (pickupRange <= 0f) throw new ArgumentOutOfRangeException(nameof(pickupRange));
            Capacity = capacity;
            PickupRange = pickupRange;
            nextDropId = Math.Max(1L, startingDropId);
            this.allocateDropId = allocateDropId;
        }

        /// <summary>
        /// Deterministic horizontal scatter helper modeled on NSO's drop scatter & platform edge clamp.
        /// </summary>
        public static float ComputeScatterX(
            float originX,
            float minX,
            float maxX,
            float halfSpread,
            Func<float> nextZeroToOne)
        {
            if (maxX < minX)
            {
                float swap = minX;
                minX = maxX;
                maxX = swap;
            }

            float u = nextZeroToOne != null ? Mathf.Clamp01(nextZeroToOne()) : 0.5f;
            float offset = (u * 2f - 1f) * Mathf.Max(0f, halfSpread);
            return Mathf.Clamp(originX + offset, minX, maxX);
        }

        public GroundDropEntry SpawnDrop(
            string templateId,
            int quantity,
            int rarityIndex,
            int ownerId,
            Vector2 position,
            float spawnTime,
            bool isBossDrop = false,
            bool isQuestItem = false,
            int goldAmount = 0,
            int enhanceLevel = 0,
            bool isLinhBienDrop = false,
            string questId = null,
            GroundLootCategory category = GroundLootCategory.None,
            IEnumerable<int> contributors = null,
            Vector2? spawnOrigin = null,
            int mobLevel = 0,
            int ownerLevelAtDeath = 0)
        {
            return TrySpawnDrop(
                templateId,
                quantity,
                rarityIndex,
                ownerId,
                position,
                spawnTime,
                out var entry,
                isBossDrop,
                isQuestItem,
                goldAmount,
                enhanceLevel,
                isLinhBienDrop,
                questId,
                category,
                contributors,
                spawnOrigin,
                mobLevel,
                ownerLevelAtDeath)
                ? entry
                : null;
        }

        public bool TrySpawnDrop(
            string templateId,
            int quantity,
            int rarityIndex,
            int ownerId,
            Vector2 position,
            float spawnTime,
            out GroundDropEntry entry,
            bool isBossDrop = false,
            bool isQuestItem = false,
            int goldAmount = 0,
            int enhanceLevel = 0,
            bool isLinhBienDrop = false,
            string questId = null,
            GroundLootCategory category = GroundLootCategory.None,
            IEnumerable<int> contributors = null,
            Vector2? spawnOrigin = null,
            int mobLevel = 0,
            int ownerLevelAtDeath = 0)
        {
            entry = null;
            if (entries.Count >= Capacity)
                return false;

            if (goldAmount <= 0 && (string.IsNullOrEmpty(templateId) || quantity <= 0))
                return false;

            float ownerDuration = isBossDrop ? BossOwnerLockSeconds : NormalOwnerLockSeconds;
            float contributorDuration = isBossDrop ? BossContributorWindowSeconds : NormalContributorWindowSeconds;
            float despawnDuration = isBossDrop ? BossDespawnSeconds : NormalDespawnSeconds;

            entry = new GroundDropEntry(
                dropId: allocateDropId?.Invoke() ?? nextDropId++,
                templateId: templateId,
                goldAmount: Math.Max(0, goldAmount),
                quantity: Math.Max(0, quantity),
                rarityIndex: Mathf.Clamp(rarityIndex, 0, 3),
                enhanceLevel: Math.Max(0, enhanceLevel),
                ownerId: ownerId,
                spawnTime: spawnTime,
                ownerLockUntil: spawnTime + ownerDuration,
                contributorLockUntil: spawnTime + contributorDuration,
                expiresAt: spawnTime + despawnDuration,
                position: position,
                isQuestItem: isQuestItem,
                isBossDrop: isBossDrop,
                isLinhBienDrop: isLinhBienDrop,
                questId: questId,
                category: category,
                contributors: contributors,
                spawnOrigin: spawnOrigin,
                mobLevel: mobLevel,
                ownerLevelAtDeath: ownerLevelAtDeath);

            entries.Add(entry);
            return true;
        }

        public int ClearAll(List<long> removedIds = null)
        {
            int count = entries.Count;
            if (count == 0) return 0;
            if (removedIds != null)
            {
                for (int i = 0; i < count; i++)
                    removedIds.Add(entries[i].DropId);
            }
            entries.Clear();
            return count;
        }

        public int TickDespawn(float now, List<long> removedIds = null)
        {
            int removed = 0;
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (now >= entries[i].ExpiresAt)
                {
                    removedIds?.Add(entries[i].DropId);
                    entries.RemoveAt(i);
                    removed++;
                }
            }
            return removed;
        }

        public GroundDropEntry GetByDropId(long dropId)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].DropId == dropId)
                    return entries[i];
            }
            return null;
        }

        public bool CanPickup(
            long dropId,
            int actorId,
            Vector2 actorPos,
            float now,
            out string failReason,
            bool actorDead = false,
            int actorLevel = 0)
        {
            if (actorDead)
            {
                failReason = "Không thể nhặt vật phẩm khi đang kiệt sức";
                return false;
            }

            var entry = GetByDropId(dropId);
            if (entry == null || now >= entry.ExpiresAt)
            {
                failReason = "Vật phẩm không còn tồn tại";
                return false;
            }

            if (!HasPickupRights(entry, actorId, now, actorLevel, out failReason))
                return false;

            float dist = Vector2.Distance(actorPos, entry.Position);
            if (dist > PickupRange + DistanceEpsilon)
            {
                failReason = "Đứng quá xa vật phẩm";
                return false;
            }

            failReason = string.Empty;
            return true;
        }

        public bool TryRemove(long dropId, out GroundDropEntry entry)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].DropId == dropId)
                {
                    entry = entries[i];
                    entries.RemoveAt(i);
                    return true;
                }
            }

            entry = null;
            return false;
        }

        public GroundDropEntry FindNearestPickupable(
            int actorId,
            Vector2 actorPos,
            float maxRange,
            float now,
            bool actorDead = false,
            int actorLevel = 0,
            float minimumAge = 0f,
            bool ownerOnly = false)
        {
            if (actorDead || maxRange <= 0f)
                return null;

            float effectiveRange = Math.Min(maxRange, PickupRange) + DistanceEpsilon;
            float bestDistSqr = effectiveRange * effectiveRange;
            GroundDropEntry best = null;

            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (now >= entry.ExpiresAt || now - entry.SpawnTime < minimumAge ||
                    (ownerOnly && entry.OwnerId != actorId)) continue;
                if (!HasPickupRights(entry, actorId, now, actorLevel, out _)) continue;

                float distSqr = (actorPos - entry.Position).sqrMagnitude;
                if (distSqr > bestDistSqr) continue;

                if (best == null || distSqr < bestDistSqr - 1e-6f ||
                    (Mathf.Abs(distSqr - bestDistSqr) <= 1e-6f && entry.DropId < best.DropId))
                {
                    best = entry;
                    bestDistSqr = distSqr;
                }
            }

            return best;
        }

        private static bool HasPickupRights(GroundDropEntry entry, int actorId, float now, int actorLevel, out string failReason)
        {
            if (entry.IsQuestItem)
            {
                if (actorId != entry.OwnerId)
                {
                    failReason = "Vật phẩm nhiệm vụ thuộc quyền nhặt riêng";
                    return false;
                }

                failReason = string.Empty;
                return true;
            }

            int eligibilityLevel = actorId == entry.OwnerId && entry.OwnerLevelAtDeath > 0
                ? entry.OwnerLevelAtDeath : actorLevel;
            if (!entry.IsBossDrop && eligibilityLevel > 0 && entry.MobLevel > 0 &&
                Math.Abs(eligibilityLevel - entry.MobLevel) > ProgressionCurve.MaxLevelDeltaForFarmReward)
            {
                failReason = "Chênh lệch cấp độ quá lớn để nhặt vật phẩm này";
                return false;
            }

            if (entry.OwnerId <= 0 || actorId == entry.OwnerId)
            {
                failReason = string.Empty;
                return true;
            }

            if (now < entry.OwnerLockUntil)
            {
                failReason = "Chưa hết thời gian ưu tiên chủ sở hữu";
                return false;
            }

            if (entry.HasContributorWindow && now < entry.ContributorLockUntil)
            {
                if (entry.IsContributor(actorId))
                {
                    failReason = string.Empty;
                    return true;
                }

                failReason = "Đang trong thời gian ưu tiên người góp sát thương";
                return false;
            }

            failReason = string.Empty;
            return true;
        }
    }

    public readonly struct MobDropContext
    {
        public readonly string MobId;
        public readonly int MobLevel;
        public readonly int PlayerLevel;
        public readonly bool IsLinhBien;
        public readonly bool ExcludeWeaponSlot;
        public readonly string MapMaterialTemplateId;
        public readonly int PotionTier;

        public MobDropContext(
            string mobId,
            int mobLevel,
            int playerLevel,
            bool isLinhBien,
            bool excludeWeaponSlot,
            string mapMaterialTemplateId,
            int potionTier)
        {
            MobId = mobId ?? string.Empty;
            MobLevel = mobLevel;
            PlayerLevel = playerLevel;
            IsLinhBien = isLinhBien;
            ExcludeWeaponSlot = excludeWeaponSlot;
            MapMaterialTemplateId = mapMaterialTemplateId ?? string.Empty;
            PotionTier = Mathf.Clamp(potionTier, 1, 3);
        }
    }

    public readonly struct RolledLootOutcome
    {
        public static readonly RolledLootOutcome None = new RolledLootOutcome(
            GroundLootCategory.None, string.Empty, 0, 0, 0, false);

        public readonly GroundLootCategory Category;
        public readonly string TemplateId;
        public readonly int Quantity;
        public readonly int RarityIndex;
        public readonly int EquipSlotIndex; // 0=Weapon, 1=Armor, 2=Ring, 3=Necklace, 4=JadeCharm, 5=SpiritSeal
        public readonly bool HasDrop;

        public RolledLootOutcome(
            GroundLootCategory category,
            string templateId,
            int quantity,
            int rarityIndex,
            int equipSlotIndex,
            bool hasDrop)
        {
            Category = category;
            TemplateId = templateId ?? string.Empty;
            Quantity = quantity;
            RarityIndex = rarityIndex;
            EquipSlotIndex = equipSlotIndex;
            HasDrop = hasDrop;
        }
    }

    /// <summary>
    /// Stateless deterministic loot outcome tables aligned with items-and-economy.md (0..1 non-boss outcome;
    /// independent Boss pile channels).
    /// </summary>
    public static class GroundLootTable
    {
        public const string EnhanceStoneTemplateId = "mat_huyen_tinh_thach";
        public const string ReviveScrollTemplateId = "util_hoi_sinh_phu";
        public const string GoldIngotTemplateId = "ingot_kim_nguyen_bao";

        public static RolledLootOutcome RollMobDrop(MobDropContext ctx, Func<float> nextZeroToOne)
        {
            if (Mathf.Abs(ctx.PlayerLevel - ctx.MobLevel) > ProgressionCurve.MaxLevelDeltaForFarmReward)
                return RolledLootOutcome.None;

            float uDrop = SampleUnit(nextZeroToOne);
            float dropChance = ctx.IsLinhBien ? 0.55f : 0.22f;
            if (uDrop >= dropChance)
                return RolledLootOutcome.None;

            // Regular junk Material drops removed: Gold is auto-credited on kill, so physical drops
            // only surface useful Potions, Huyền Tinh Thạch, or Equipment.
            float uCat = SampleUnit(nextZeroToOne);
            if (uCat < 0.38f)
            {
                bool isHp = SampleUnit(nextZeroToOne) < 0.5f;
                string potionId = BuildPotionTemplateId(isHp, ctx.PotionTier);
                return new RolledLootOutcome(
                    GroundLootCategory.Potion,
                    potionId,
                    1,
                    rarityIndex: 0,
                    equipSlotIndex: -1,
                    hasDrop: true);
            }

            if (uCat < 0.70f)
            {
                int qty = ctx.IsLinhBien ? 2 : 1;
                return new RolledLootOutcome(
                    GroundLootCategory.EnhanceStone,
                    EnhanceStoneTemplateId,
                    qty,
                    rarityIndex: 2,
                    equipSlotIndex: -1,
                    hasDrop: true);
            }

            int gearBand = ctx.MobLevel >= 17 ? 3 : (ctx.MobLevel >= 10 ? 2 : 1);
            int slotCount = ctx.ExcludeWeaponSlot ? 5 : 6;
            int rawSlot = Mathf.Clamp((int)(SampleUnit(nextZeroToOne) * slotCount), 0, slotCount - 1);
            int equipSlot = ctx.ExcludeWeaponSlot ? rawSlot + 1 : rawSlot;
            bool isSwordWeapon = equipSlot == 0 && SampleUnit(nextZeroToOne) < 0.5f;
            int rarity = RollGearRarity(ctx.IsLinhBien, SampleUnit(nextZeroToOne));
            string gearId = BuildGearTemplateId(gearBand, equipSlot, isSwordWeapon);

            return new RolledLootOutcome(
                GroundLootCategory.Gear,
                gearId,
                1,
                rarityIndex: rarity,
                equipSlotIndex: equipSlot,
                hasDrop: true);
        }

        /// <summary>
        /// Splits a total stack quantity into varied small ground piles (e.g. 8 stones -> 2, 2, 3, 1)
        /// for generous NSO-style Boss loot showers, while preserving exact total sum.
        /// </summary>
        public static void SplitQuantityIntoPiles(
            int total,
            int minPile,
            int maxPile,
            Func<float> nextZeroToOne,
            List<int> dest)
        {
            if (dest == null || total <= 0) return;
            minPile = Math.Max(1, minPile);
            maxPile = Math.Max(minPile, maxPile);
            int remaining = total;
            while (remaining > 0)
            {
                if (remaining <= maxPile)
                {
                    if (remaining > minPile && remaining >= minPile + 2 && SampleUnit(nextZeroToOne) < 0.45f)
                    {
                        int first = Math.Clamp(minPile + Mathf.FloorToInt(SampleUnit(nextZeroToOne) * (remaining - minPile)), 1, remaining - 1);
                        dest.Add(first);
                        dest.Add(remaining - first);
                        remaining = 0;
                    }
                    else
                    {
                        dest.Add(remaining);
                        remaining = 0;
                    }
                    break;
                }
                int span = maxPile - minPile + 1;
                int take = minPile + Mathf.Clamp((int)(SampleUnit(nextZeroToOne) * span), 0, span - 1);
                take = Math.Min(take, remaining);
                dest.Add(take);
                remaining -= take;
            }
        }

        public static List<RolledLootOutcome> RollBossLootPile(Func<float> nextZeroToOne)
        {
            var pile = new List<RolledLootOutcome>(16);
            var splits = new List<int>(8);

            // 1. Kim Nguyên Bảo (6..10 total, split into 1..3-sized piles)
            int totalIngots = 6 + Mathf.Clamp((int)(SampleUnit(nextZeroToOne) * 5f), 0, 4);
            splits.Clear();
            SplitQuantityIntoPiles(totalIngots, 1, 3, nextZeroToOne, splits);
            for (int i = 0; i < splits.Count; i++)
                pile.Add(new RolledLootOutcome(GroundLootCategory.GoldIngot, GoldIngotTemplateId, splits[i], 3, -1, true));

            // 2. Huyền Tinh Thạch (6..10 total, split e.g. 2-2-3-1)
            int totalStones = 6 + Mathf.Clamp((int)(SampleUnit(nextZeroToOne) * 5f), 0, 4);
            splits.Clear();
            SplitQuantityIntoPiles(totalStones, 1, 3, nextZeroToOne, splits);
            for (int i = 0; i < splits.Count; i++)
                pile.Add(new RolledLootOutcome(GroundLootCategory.EnhanceStone, EnhanceStoneTemplateId, splits[i], 2, -1, true));

            // 3. Tier 3 Potions (75% chance for 3..5 split into 1..2 piles)
            if (SampleUnit(nextZeroToOne) < 0.75f)
            {
                bool isHp = SampleUnit(nextZeroToOne) < 0.5f;
                int potQty = 3 + Mathf.Clamp((int)(SampleUnit(nextZeroToOne) * 3f), 0, 2);
                splits.Clear();
                SplitQuantityIntoPiles(potQty, 1, 2, nextZeroToOne, splits);
                for (int i = 0; i < splits.Count; i++)
                    pile.Add(new RolledLootOutcome(GroundLootCategory.Potion, BuildPotionTemplateId(isHp, 3), splits[i], 0, -1, true));
            }

            // 4. Hồi Sinh Phù (45% chance for 1..2 scrolls)
            if (SampleUnit(nextZeroToOne) < 0.45f)
            {
                int scrollQty = SampleUnit(nextZeroToOne) < 0.35f ? 2 : 1;
                for (int i = 0; i < scrollQty; i++)
                    pile.Add(new RolledLootOutcome(GroundLootCategory.ReviveScroll, ReviveScrollTemplateId, 1, 2, -1, true));
            }

            // 5. Band-3 Equipment: 1 guaranteed (25% Epic / 75% Rare) + 45% bonus 2nd piece
            int gearCount = SampleUnit(nextZeroToOne) < 0.45f ? 2 : 1;
            for (int g = 0; g < gearCount; g++)
            {
                float uGear = SampleUnit(nextZeroToOne);
                int rarity = uGear < (g == 0 ? 0.25f : 0.15f) ? 3 : 2;
                int equipSlot = Mathf.Clamp((int)(SampleUnit(nextZeroToOne) * 6f), 0, 5);
                bool isSword = equipSlot == 0 && SampleUnit(nextZeroToOne) < 0.5f;
                pile.Add(new RolledLootOutcome(
                    GroundLootCategory.Gear,
                    BuildGearTemplateId(3, equipSlot, isSword),
                    1,
                    rarityIndex: rarity,
                    equipSlotIndex: equipSlot,
                    hasDrop: true));
            }

            return pile;
        }

        private static int RollGearRarity(bool isLinhBien, float u)
        {
            if (isLinhBien)
            {
                if (u < 0.05f) return 3;
                if (u < 0.35f) return 2;
                if (u < 0.80f) return 1;
                return 0;
            }

            if (u < 0.05f) return 2;
            if (u < 0.25f) return 1;
            return 0;
        }

        private static string BuildPotionTemplateId(bool isHp, int tier)
        {
            string prefix = isHp ? "pot_hp" : "pot_mp";
            return $"{prefix}_{tier}";
        }

        private static string BuildGearTemplateId(int band, int equipSlot, bool isSwordWeapon)
        {
            return equipSlot switch
            {
                0 => isSwordWeapon
                    ? (band == 1 ? "wpn_kiem_1_bach_hac" : band == 2 ? "wpn_kiem_2_tran_ma" : "wpn_kiem_3_huyen_diem")
                    : (band == 1 ? "wpn_cung_1_linh_vu" : band == 2 ? "wpn_cung_2_pha_van" : "wpn_cung_3_tru_ta"),
                1 => band == 1 ? "arm_1_hac_giap" : band == 2 ? "arm_2_xich_diem" : "arm_3_kim_long",
                2 => band == 1 ? "ring_1_thanh_phong" : band == 2 ? "ring_2_lang_van" : "ring_3_huyen_an",
                3 => band == 1 ? "neck_1_thanh_phong" : band == 2 ? "neck_2_lang_van" : "neck_3_huyen_an",
                4 => band == 1 ? "jade_1_thanh_phong" : band == 2 ? "jade_2_lang_van" : "jade_3_huyen_an",
                _ => band == 1 ? "seal_1_thanh_phong" : band == 2 ? "seal_2_lang_van" : "seal_3_huyen_nguyen"
            };
        }

        private static float SampleUnit(Func<float> nextZeroToOne)
        {
            if (nextZeroToOne == null) return 0f;
            float v = nextZeroToOne();
            if (float.IsNaN(v) || v <= 0f) return 0f;
            return v >= 1f ? 0.999999f : v;
        }
    }
}
