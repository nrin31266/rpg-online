using System;
using System.Collections.Generic;
using UnityEngine;

namespace HuyenLo.Gameplay.Domain
{
    /// <summary>
    /// Mutable character progression snapshot for level, EXP, attribute points, and Lv 5 reset state.
    /// </summary>
    public struct ProgressionState
    {
        public int Level;
        public int CurrentExp;
        public int Str;
        public int Vit;
        public int Int;
        public int Agi;
        public int UnspentPoints;
        public bool Lv5ResetApplied;

        public int TotalAttributePoints => Str + Vit + Int + Agi + UnspentPoints;

        public static ProgressionState CreateLv1() => new ProgressionState { Level = ProgressionCurve.MinLevel };
    }

    /// <summary>
    /// Canonical Lv 1..20 EXP curve, mob EXP calculation, Lv 2-4 auto-allocation, Lv 5 class reset,
    /// and skill manual learning validation per combat-and-character.md and world-and-content.md.
    /// </summary>
    public static class ProgressionCurve
    {
        public const int MinLevel = 1;
        public const int MaxLevel = 20;
        public const int TotalExpToMaxLevel = 53100;
        public const int PointsPerLevel = 5;
        public const int MaxLevelDeltaForFarmReward = 3;
        public const float AssistRadiusUnits = 8f;
        public const float AssistRecencySeconds = 10f;

        // Compare integer HP, including the boundary, without rounding the displayed percentage.
        public static bool MeetsCreditThreshold(int actualHpLost, int maxHp, bool boss) =>
            maxHp > 0 && (long)actualHpLost * (boss ? 10 : 5) >= maxHp;

        public static bool MeetsPickupThreshold(int actualHpLost, int maxHp, bool boss) =>
            maxHp > 0 && (long)actualHpLost * (boss ? 10 : 20) >= maxHp;


        // Index 1..20; ExpToNext[level] is EXP required to advance from level -> level + 1.
        private static readonly int[] ExpToNext =
        {
            0,      // unused [0]
            100,    // Lv 1 -> 2  (cumul 0)
            150,    // Lv 2 -> 3  (cumul 100)
            220,    // Lv 3 -> 4  (cumul 250)
            320,    // Lv 4 -> 5  (cumul 470)
            450,    // Lv 5 -> 6  (cumul 790)
            620,    // Lv 6 -> 7  (cumul 1,240)
            830,    // Lv 7 -> 8  (cumul 1,860)
            1080,   // Lv 8 -> 9  (cumul 2,690)
            1380,   // Lv 9 -> 10 (cumul 3,770)
            1750,   // Lv 10 -> 11 (cumul 5,150)
            2200,   // Lv 11 -> 12 (cumul 6,900)
            2700,   // Lv 12 -> 13 (cumul 9,100)
            3300,   // Lv 13 -> 14 (cumul 11,800)
            4000,   // Lv 14 -> 15 (cumul 15,100)
            4800,   // Lv 15 -> 16 (cumul 19,100)
            5700,   // Lv 16 -> 17 (cumul 23,900)
            6700,   // Lv 17 -> 18 (cumul 29,600)
            7800,   // Lv 18 -> 19 (cumul 36,300)
            9000,   // Lv 19 -> 20 (cumul 44,100)
            0       // Lv 20 MAX   (cumul 53,100)
        };

        public static int ExpRequiredForNextLevel(int level)
        {
            if (level < MinLevel || level >= MaxLevel) return 0;
            return ExpToNext[level];
        }

        public static bool TryAdvanceOneLevel(ref ProgressionState state)
        {
            int remaining = ExpRequiredForNextLevel(state.Level) - state.CurrentExp;
            if (state.Level < MinLevel || state.Level >= MaxLevel || remaining <= 0) return false;
            AddExp(ref state, remaining, out _, out _, out _, out _);
            return true;
        }

        public static bool TrySpendPoints(ref ProgressionState state, int attribute, long amount)
        {
            if (amount <= 0 || amount > state.UnspentPoints) return false;
            int points = (int)amount;
            switch (attribute)
            {
                case 0: state.Str += points; break;
                case 1: state.Vit += points; break;
                case 2: state.Int += points; break;
                case 3: state.Agi += points; break;
                default: return false;
            }
            state.UnspentPoints -= points;
            return true;
        }

        public static int CumulativeExpAtLevel(int level)
        {
            int clamped = level < MinLevel ? MinLevel : level > MaxLevel ? MaxLevel : level;
            int total = 0;
            for (int lv = MinLevel; lv < clamped; lv++)
                total += ExpToNext[lv];
            return total;
        }

        /// <summary>
        /// Computes mob kill EXP using the base curve round(10 + 2.5*L + 0.12*L^2) with NSO level-delta
        /// gating (|mobLevel - playerLevel| <= 3 -> 1.0, >= 4 -> 0), dummy/Boss/Lv20 -> 0, x4 from player level 7 and x3 Linh Bien.
        /// </summary>
        public static int ComputeMobExp(int mobLevel, int playerLevel, bool isDummy, bool isLinhBien, bool isBoss, float contribution = 1f)
        {
            if (isDummy || isBoss || mobLevel < MinLevel || playerLevel < MinLevel || playerLevel >= MaxLevel) return 0;
            if (Math.Abs(mobLevel - playerLevel) > MaxLevelDeltaForFarmReward) return 0;
            float clamped = contribution < 0f ? 0f : contribution > 1f ? 1f : contribution;
            if (clamped <= 0f) return 0;

            double l = mobLevel;
            int baseExp = (int)Math.Floor(10.0 + 2.5 * l + 0.12 * l * l + 0.5);
            if (playerLevel >= 7) baseExp *= 4;
            int variantExp = isLinhBien ? baseExp * 3 : baseExp;
            return (int)Math.Floor(variantExp * clamped);
        }

        /// <summary>
        /// Computes direct auto-credited Gold on Normal/Linh Bien mob death using
        /// floor(4 + 1.1*L + 0.05*L^2), x3 for Linh Bien, 0 for Dummy/Boss, and |mobLevel - playerLevel| <= 3
        /// (Lv 20 remains eligible for direct Gold even though EXP caps at 0).
        /// </summary>
        public static int ComputeMobGold(int mobLevel, int playerLevel, bool isDummy, bool isLinhBien, bool isBoss, float contribution = 1f)
        {
            if (isDummy || isBoss || mobLevel < MinLevel || playerLevel < MinLevel) return 0;
            if (Math.Abs(mobLevel - playerLevel) > MaxLevelDeltaForFarmReward) return 0;
            float clamped = contribution < 0f ? 0f : contribution > 1f ? 1f : contribution;
            if (clamped <= 0f) return 0;

            double l = mobLevel;
            int baseGold = (int)Math.Floor(4.0 + 1.1 * l + 0.05 * l * l);
            int variantGold = isLinhBien ? baseGold * 3 : baseGold;
            return (int)Math.Floor(variantGold * clamped);
        }

        public readonly struct MobRewardParticipant
        {
            public readonly int ActorId;
            public readonly int LevelAtDeath;
            public readonly float ActualHpLost;
            public readonly float RuntimeMaxHp;
            public readonly Vector2 Position;
            public readonly bool SameMap;
            public readonly bool IsAlive;
            public readonly bool IsConnected;
            public readonly float SecondsSinceLastDamage;

            public MobRewardParticipant(
                int actorId,
                int levelAtDeath,
                float actualHpLost,
                float runtimeMaxHp,
                Vector2 position,
                bool sameMap,
                bool isAlive,
                bool isConnected,
                float secondsSinceLastDamage)
            {
                ActorId = actorId;
                LevelAtDeath = levelAtDeath;
                ActualHpLost = actualHpLost;
                RuntimeMaxHp = runtimeMaxHp;
                Position = position;
                SameMap = sameMap;
                IsAlive = isAlive;
                IsConnected = isConnected;
                SecondsSinceLastDamage = secondsSinceLastDamage;
            }
        }

        public readonly struct MobRewardGrant
        {
            public readonly int ActorId;
            public readonly int Exp;
            public readonly int Gold;
            public readonly float Contribution;

            public MobRewardGrant(int actorId, int exp, int gold, float contribution)
            {
                ActorId = actorId;
                Exp = exp;
                Gold = gold;
                Contribution = contribution;
            }
        }

        /// <summary>
        /// Splits Normal/Linh Bien EXP & Gold across damaging participants by ActualHpLost / RuntimeMaxHP.
        /// Disqualified participants (dead/disconnected/wrongMap/out of 8u radius/stale > 10s/|delta| >= 4)
        /// receive 0 and their share is NEVER redistributed to remaining participants.
        /// </summary>
        public static void DistributeMobRewards(
            int mobLevel,
            bool isDummy,
            bool isLinhBien,
            bool isBoss,
            Vector2 mobDeathPos,
            IReadOnlyList<MobRewardParticipant> participants,
            List<MobRewardGrant> dest)
        {
            if (dest == null) return;
            dest.Clear();
            if (isDummy || isBoss || participants == null || participants.Count == 0) return;

            float remainingBudget = 1f;
            float maxDistSq = AssistRadiusUnits * AssistRadiusUnits;

            for (int i = 0; i < participants.Count; i++)
            {
                var p = participants[i];
                if (p.ActorId <= 0 || p.ActualHpLost <= 0f || p.RuntimeMaxHp <= 0f) continue;

                float share = Mathf.Clamp01(p.ActualHpLost / p.RuntimeMaxHp);
                if (share > remainingBudget) share = remainingBudget;
                remainingBudget = Mathf.Max(0f, remainingBudget - share);
                if (share <= 0f) continue;

                bool eligible = p.SameMap
                    && p.IsAlive
                    && p.IsConnected
                    && p.SecondsSinceLastDamage >= 0f
                    && p.SecondsSinceLastDamage <= AssistRecencySeconds
                    && (p.Position - mobDeathPos).sqrMagnitude <= maxDistSq;

                if (!eligible) continue;

                int exp = ComputeMobExp(mobLevel, p.LevelAtDeath, false, isLinhBien, false, share);
                int gold = ComputeMobGold(mobLevel, p.LevelAtDeath, false, isLinhBien, false, share);
                if (exp > 0 || gold > 0)
                    dest.Add(new MobRewardGrant(p.ActorId, exp, gold, share));
            }
        }

        /// <summary>
        /// Grants EXP to <paramref name="state"/>, processing multi-level overflow, Lv 2-4 auto stats
        /// (+2 STR / +2 VIT / +1 INT per level), Lv 5+ unspent points (+5 per level), and Lv 20 cap.
        /// </summary>
        public static void AddExp(
            ref ProgressionState state,
            int rawExp,
            out int levelsGained,
            out int autoStr,
            out int autoVit,
            out int autoInt)
        {
            levelsGained = 0;
            autoStr = 0;
            autoVit = 0;
            autoInt = 0;

            if (state.Level < MinLevel) state.Level = MinLevel;
            if (state.Level >= MaxLevel)
            {
                state.Level = MaxLevel;
                state.CurrentExp = 0;
                return;
            }
            if (rawExp <= 0) return;

            long pool = Math.Max(0, state.CurrentExp) + (long)rawExp;
            while (state.Level < MaxLevel)
            {
                int needed = ExpRequiredForNextLevel(state.Level);
                if (pool < needed) break;

                pool -= needed;
                state.Level++;
                levelsGained++;

                if (state.Level <= 4)
                {
                    state.Str += 2;
                    state.Vit += 2;
                    state.Int += 1;
                    autoStr += 2;
                    autoVit += 2;
                    autoInt += 1;
                }
                else
                {
                    state.UnspentPoints += PointsPerLevel;
                }
            }

            if (state.Level >= MaxLevel)
            {
                state.Level = MaxLevel;
                state.CurrentExp = 0;
            }
            else
            {
                state.CurrentExp = (int)pool;
            }
        }

        /// <summary>
        /// Performs the one-time Lv 5 attribute refund (returning all allocated points into UnspentPoints,
        /// yielding 20 free points at Lv 5 or 5*(Level-1) at Lv 6+).
        /// </summary>
        public static bool TryApplyLv5ClassReset(ref ProgressionState state)
        {
            if (state.Level < 5 || state.Lv5ResetApplied) return false;

            int refunded = state.Str + state.Vit + state.Int + state.Agi;
            state.Str = 0;
            state.Vit = 0;
            state.Int = 0;
            state.Agi = 0;
            state.UnspentPoints += refunded;
            state.Lv5ResetApplied = true;
            return true;
        }

        /// <summary>
        /// Validates whether a player can consume a skill manual to unlock <paramref name="skillIndex"/> (1..6).
        /// Sword uses skills 1..3 (class 1); Bow uses skills 4..6 (class 2). S2/S3 require S1, S3 does not require S2.
        /// </summary>
        public static bool CanLearnSkillManual(
            int playerClass,
            int playerLevel,
            int requiredClass,
            int requiredLevel,
            int skillIndex,
            uint unlockedMask,
            bool isDead,
            out string reason)
        {
            if (isDead)
            {
                reason = "Nhân vật đang kiệt sức, không thể học bí kíp.";
                return false;
            }
            if (playerClass == 0)
            {
                reason = "Chưa nhập phái, chưa thể học bí kíp.";
                return false;
            }
            if (requiredClass != 0 && playerClass != requiredClass)
            {
                reason = "Bí kíp không phù hợp với phái hiện tại.";
                return false;
            }
            if (playerLevel < requiredLevel)
            {
                reason = $"Cần Lv {requiredLevel} để học bí kíp.";
                return false;
            }
            if (skillIndex < 1 || skillIndex > 6)
            {
                reason = "Bí kíp không hợp lệ.";
                return false;
            }
            uint bit = 1u << skillIndex;
            if ((unlockedMask & bit) != 0)
            {
                reason = "Kỹ năng này đã được học.";
                return false;
            }

            if (skillIndex == 2 || skillIndex == 3)
            {
                if ((unlockedMask & (1u << 1)) == 0)
                {
                    reason = "Cần học kỹ năng nhập môn (S1) trước.";
                    return false;
                }
            }
            else if (skillIndex == 5 || skillIndex == 6)
            {
                if ((unlockedMask & (1u << 4)) == 0)
                {
                    reason = "Cần học kỹ năng nhập môn (S1) trước.";
                    return false;
                }
            }

            reason = string.Empty;
            return true;
        }
    }
}
