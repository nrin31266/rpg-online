using System;
using System.Collections.Generic;
using UnityEngine;

namespace HuyenLo.Gameplay.Domain
{
    public enum BossPattern
    {
        Basic = 0,
        NhamTrao = 1,
        DiaChan = 2,
        NhamThachRoi = 3
    }

    public enum BossActionShape
    {
        Melee = 0,
        FrontalCone = 1,
        GroundAoE = 2,
        ThreeRockZones = 3
    }

    public readonly struct BossPatternSpec
    {
        public readonly BossPattern Pattern;
        public readonly float PowerMultiplier;
        public readonly float TelegraphSeconds;
        public readonly float CooldownSeconds;
        public readonly BossActionShape Shape;

        public BossPatternSpec(
            BossPattern pattern,
            float powerMultiplier,
            float telegraphSeconds,
            float cooldownSeconds,
            BossActionShape shape)
        {
            Pattern = pattern;
            PowerMultiplier = powerMultiplier;
            TelegraphSeconds = telegraphSeconds;
            CooldownSeconds = cooldownSeconds;
            Shape = shape;
        }
    }

    public struct BossParticipantSnapshot
    {
        public string PlayerId;
        public Vector2 Position;
        public bool IsAlive;
        public bool IsConnected;
    }

    public struct BossActionState
    {
        public bool Active;
        public BossPattern Pattern;
        public BossActionShape Shape;
        public float PowerMultiplier;
        public float StartedAt;
        public float ResolveAt;
        public string PrimaryTargetId;
        public Vector2 OriginPosition;
        public int RockZoneCount;
        public Vector2 RockZone0;
        public Vector2 RockZone1;
        public Vector2 RockZone2;
    }

    public struct BossStepEvents
    {
        public bool DidReset;
        public bool StartedAction;
        public bool ResolvedAction;
        public BossPattern StartedPattern;
        public BossPattern ResolvedPattern;
        public float ResolvedPowerMultiplier;
        public bool TriggeredCuongMachThisStep;
    }

    /// <summary>
    /// Pure simulation state machine for World Boss Huyền Nham Cự Thú:
    /// 15u BossCombatArea isolation, ActualHpLost threat with 1.0s retargeting,
    /// 10s continuous empty-area full reset, 4-pattern priority rotation with telegraphs,
    /// and one-time Cuồng Mạch (HP <= 30% -> x0.8 future cadence).
    /// </summary>
    public sealed class BossEncounterState
    {
        public const int DefaultMaxHp = 18000;
        public const int DefaultAttack = 96;
        public const float CombatAreaRadius = 15f;
        public const float RetargetIntervalSeconds = 1.0f;
        public const float EmptyAreaResetSeconds = 10.0f;
        public const float CuongMachHpThreshold = 0.30f;
        public const float CuongMachCadenceMultiplier = 0.8f;
        public const float BossSlowWaitRate = 0.75f;
        public const float RockZoneMinimumSeparation = 2.0f;
        public const int DefaultBasicAttacksBetweenSkills = 2;

        private static readonly BossPatternSpec[] Specs =
        {
            new BossPatternSpec(BossPattern.Basic, 1.00f, 0.30f, 1.8f, BossActionShape.Melee),
            new BossPatternSpec(BossPattern.NhamTrao, 1.20f, 0.5f, 2.5f, BossActionShape.FrontalCone),
            new BossPatternSpec(BossPattern.DiaChan, 1.50f, 1.0f, 6.0f, BossActionShape.GroundAoE),
            new BossPatternSpec(BossPattern.NhamThachRoi, 1.80f, 1.2f, 8.0f, BossActionShape.ThreeRockZones)
        };

        // Priority order when starting a new action: Địa Chấn -> Nham Thạch Rơi -> Nham Trảo -> Basic.
        private static readonly BossPattern[] SelectionPriority =
        {
            BossPattern.DiaChan,
            BossPattern.NhamThachRoi,
            BossPattern.NhamTrao,
            BossPattern.Basic
        };

        private readonly Dictionary<string, int> threatByPlayer = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> contributionByPlayer = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly float[] patternCooldownRemaining = new float[4];
        private readonly List<BossParticipantSnapshot> validBuffer = new List<BossParticipantSnapshot>(16);

        public Vector2 HomePosition { get; }
        public Vector2 CurrentPosition { get; set; }
        public int MaxHp { get; }
        public int CurrentHp { get; private set; }
        public int BaseAttack { get; }
        public float Clock { get; private set; }
        public bool CuongMachActive { get; private set; }
        public bool ResetPending { get; private set; }
        public float EmptyAreaElapsed { get; private set; }
        public string CurrentTargetId { get; private set; }
        public float NextRetargetAt { get; private set; }
        public float ActionWaitRemaining { get; private set; }
        public float SlowUntil { get; private set; }
        public BossActionState ActiveAction => activeAction;
        private BossActionState activeAction;
        private bool cuongMachAnnounced;
        private int basicsSinceLastSkill;
        private int nextSkillCursor;

        public int BasicAttacksBetweenSkills { get; }
        public IReadOnlyDictionary<string, int> ThreatByPlayer => threatByPlayer;
        public IReadOnlyDictionary<string, int> ContributionByPlayer => contributionByPlayer;

        public BossEncounterState(
            Vector2 homePosition,
            int maxHp = DefaultMaxHp,
            int baseAttack = DefaultAttack,
            int basicAttacksBetweenSkills = DefaultBasicAttacksBetweenSkills)
        {
            HomePosition = homePosition;
            MaxHp = Math.Max(1, maxHp);
            BaseAttack = Math.Max(1, baseAttack);
            BasicAttacksBetweenSkills = Math.Max(0, basicAttacksBetweenSkills);
            ResetEncounter();
        }

        public static BossPatternSpec GetSpec(BossPattern pattern) => Specs[(int)pattern];

        public float GetPatternCooldownRemaining(BossPattern pattern) => patternCooldownRemaining[(int)pattern];

        public bool IsInsideCombatArea(Vector2 position)
        {
            Vector2 delta = position - HomePosition;
            return delta.sqrMagnitude <= CombatAreaRadius * CombatAreaRadius;
        }

        public bool IsSlowed => Clock < SlowUntil;

        /// <summary>
        /// Records ActualHpLost from a valid attacker, updates threat/contribution,
        /// and activates Cuồng Mạch once when HP drops to <= 30% (never altering ATK or running telegraph).
        /// </summary>
        public bool RecordDamage(string playerId, int rawDamage)
        {
            if (CurrentHp <= 0 || rawDamage <= 0 || string.IsNullOrEmpty(playerId)) return false;

            int actualHpLost = Math.Min(CurrentHp, rawDamage);
            CurrentHp -= actualHpLost;

            threatByPlayer.TryGetValue(playerId, out int existingThreat);
            threatByPlayer[playerId] = existingThreat + actualHpLost;

            contributionByPlayer.TryGetValue(playerId, out int existingContrib);
            contributionByPlayer[playerId] = existingContrib + actualHpLost;

            if (!CuongMachActive && CurrentHp > 0 && (long)CurrentHp * 10L <= (long)MaxHp * 3L)
            {
                CuongMachActive = true;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Refreshes Boss Slow (Băng Hàn) deadline without resetting cooldowns or slowing running telegraphs.
        /// </summary>
        public void ApplySlow(float durationSeconds = 3.0f)
        {
            if (durationSeconds <= 0f) return;
            SlowUntil = Math.Max(SlowUntil, Clock + durationSeconds);
        }

        public void ClearResetPending() => ResetPending = false;

        public void SuspendCombat()
        {
            activeAction = default;
            CurrentTargetId = null;
        }

        public void ResetEncounter()
        {
            CurrentPosition = HomePosition;
            CurrentHp = MaxHp;
            CuongMachActive = false;
            cuongMachAnnounced = false;
            EmptyAreaElapsed = 0f;
            CurrentTargetId = null;
            NextRetargetAt = Clock;
            ActionWaitRemaining = 0f;
            SlowUntil = -100f;
            activeAction = default;
            basicsSinceLastSkill = 0;
            nextSkillCursor = 0;
            Array.Clear(patternCooldownRemaining, 0, patternCooldownRemaining.Length);
            threatByPlayer.Clear();
            contributionByPlayer.Clear();
        }

        public static bool Hits(BossActionState action, int facing, Vector2 feet)
        {
            var delta = feet - action.OriginPosition;
            float forward = delta.x * facing;
            switch (action.Pattern)
            {
                case BossPattern.Basic:
                    return forward >= -.45f && forward <= 2.1f && Math.Abs(delta.y) <= 1.35f;
                case BossPattern.NhamTrao:
                    return forward >= -.35f && forward <= 2.95f && Math.Abs(delta.y) <= 1.45f;
                case BossPattern.DiaChan:
                    return Math.Abs(delta.x) <= 5.5f && delta.y <= .55f;
                case BossPattern.NhamThachRoi:
                    for (int i = 0; i < action.RockZoneCount; i++)
                    {
                        var d = feet - (i == 0 ? action.RockZone0 : i == 1 ? action.RockZone1 : action.RockZone2);
                        if (Math.Abs(d.x) <= 1.6f && Math.Abs(d.y) <= 1.6f) return true;
                    }
                    break;
            }
            return false;
        }

        public void Step(
            float deltaTime,
            IReadOnlyList<BossParticipantSnapshot> participants,
            out BossStepEvents events,
            bool allowMeleeStart = true,
            bool allowDiaChanStart = true,
            bool useTargetRange = false)
        {
            events = default;
            if (deltaTime < 0f || CurrentHp <= 0) return;

            if (CuongMachActive && !cuongMachAnnounced)
            {
                cuongMachAnnounced = true;
                events.TriggeredCuongMachThisStep = true;
            }
            float waitRate = Clock < SlowUntil ? BossSlowWaitRate : 1.0f;
            Clock += deltaTime;

            // Cooldown / next-action wait clocks run at 75% rate while slowed.
            float waitStep = deltaTime * waitRate;
            ActionWaitRemaining = Math.Max(0f, ActionWaitRemaining - waitStep);
            for (int i = 0; i < patternCooldownRemaining.Length; i++)
                patternCooldownRemaining[i] = Math.Max(0f, patternCooldownRemaining[i] - waitStep);

            // Active telegraph/action resolves on exact un-slowed authority clock even if players leave the skill zone or area mid-cast.
            bool resolvedThisStep = false;
            if (activeAction.Active && Clock + 0.00001f >= activeAction.ResolveAt)
            {
                events.ResolvedAction = true;
                events.ResolvedPattern = activeAction.Pattern;
                events.ResolvedPowerMultiplier = activeAction.PowerMultiplier;
                activeAction.Active = false;
                resolvedThisStep = true;
            }

            CollectValidLivingInsideArea(participants);

            // Empty-area wipe check: corpses (!IsAlive) do not prevent the 10s reset.
            if (validBuffer.Count == 0)
            {
                CurrentTargetId = null;
                EmptyAreaElapsed += deltaTime;
                if (EmptyAreaElapsed >= EmptyAreaResetSeconds)
                {
                    ResetEncounter();
                    ResetPending = true;
                    events = default;
                    events.DidReset = true;
                }
                return;
            }

            EmptyAreaElapsed = 0f;

            // Threat retargeting every 1.0s or immediately when current target leaves/dies.
            if (!IsParticipantValid(CurrentTargetId) || Clock >= NextRetargetAt)
            {
                CurrentTargetId = SelectHighestThreatTarget();
                NextRetargetAt = Clock + RetargetIntervalSeconds;
            }

            if (activeAction.Active || resolvedThisStep) return;

            if (ActionWaitRemaining > 0f || string.IsNullOrEmpty(CurrentTargetId)) return;

            if (useTargetRange)
            {
                foreach (var p in validBuffer)
                {
                    if (p.PlayerId != CurrentTargetId) continue;
                    var delta = p.Position - CurrentPosition;
                    allowMeleeStart = Math.Abs(delta.x) <= 2.35f && Math.Abs(delta.y) <= 1.6f;
                    allowDiaChanStart = Math.Abs(delta.x) <= 5.5f && Math.Abs(delta.y) <= 2.5f;
                    break;
                }
            }
            StartNextAction(ref events, allowMeleeStart, allowDiaChanStart);
        }

        private void CollectValidLivingInsideArea(IReadOnlyList<BossParticipantSnapshot> participants)
        {
            validBuffer.Clear();
            if (participants == null) return;

            for (int i = 0; i < participants.Count; i++)
            {
                var p = participants[i];
                if (!p.IsAlive || !p.IsConnected || string.IsNullOrEmpty(p.PlayerId)) continue;
                if (!IsInsideCombatArea(p.Position)) continue;
                validBuffer.Add(p);
            }
        }

        private bool IsParticipantValid(string playerId)
        {
            if (string.IsNullOrEmpty(playerId)) return false;
            for (int i = 0; i < validBuffer.Count; i++)
                if (string.Equals(validBuffer[i].PlayerId, playerId, StringComparison.Ordinal))
                    return true;
            return false;
        }

        private string SelectHighestThreatTarget()
        {
            string bestId = null;
            int bestThreat = -1;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < validBuffer.Count; i++)
            {
                var p = validBuffer[i];
                threatByPlayer.TryGetValue(p.PlayerId, out int threat);
                float distSq = (p.Position - CurrentPosition).sqrMagnitude;

                if (bestId == null)
                {
                    bestId = p.PlayerId;
                    bestThreat = threat;
                    bestDistSq = distSq;
                    continue;
                }

                if (threat > bestThreat)
                {
                    bestId = p.PlayerId;
                    bestThreat = threat;
                    bestDistSq = distSq;
                }
                else if (threat == bestThreat)
                {
                    bool pick = threat == 0
                        ? distSq < bestDistSq - 0.0001f ||
                          (Math.Abs(distSq - bestDistSq) <= 0.0001f && string.CompareOrdinal(p.PlayerId, bestId) < 0)
                        : string.CompareOrdinal(p.PlayerId, bestId) < 0;
                    if (pick)
                    {
                        bestId = p.PlayerId;
                        bestDistSq = distSq;
                    }
                }
            }

            return bestId;
        }

        private void StartNextAction(ref BossStepEvents events, bool allowMeleeStart, bool allowDiaChanStart)
        {
            BossPattern chosen = BossPattern.Basic;
            int chosenSpecialIdx = -1;
            if (!allowMeleeStart)
            {
                // When target kites at range (e.g. Bow), Boss uses ranged-capable skills (DiaChan if in AoE radius, or NhamThachRoi) instead of stalling on Basic.
                if (allowDiaChanStart && patternCooldownRemaining[(int)BossPattern.DiaChan] <= 0f)
                {
                    chosen = BossPattern.DiaChan;
                    chosenSpecialIdx = 0;
                }
                else if (patternCooldownRemaining[(int)BossPattern.NhamThachRoi] <= 0f)
                {
                    chosen = BossPattern.NhamThachRoi;
                    chosenSpecialIdx = 1;
                }
                else
                {
                    return;
                }
            }
            else if (basicsSinceLastSkill >= BasicAttacksBetweenSkills)
            {
                const int specialCount = 3;
                for (int offset = 0; offset < specialCount; offset++)
                {
                    int idx = (nextSkillCursor + offset) % specialCount;
                    BossPattern candidate = SelectionPriority[idx];
                    if (patternCooldownRemaining[(int)candidate] <= 0f)
                    {
                        chosen = candidate;
                        chosenSpecialIdx = idx;
                        break;
                    }
                }
            }

            if (chosen == BossPattern.Basic)
            {
                basicsSinceLastSkill++;
            }
            else
            {
                basicsSinceLastSkill = 0;
                if (chosenSpecialIdx >= 0)
                    nextSkillCursor = (chosenSpecialIdx + 1) % 3;
            }

            BossPatternSpec spec = Specs[(int)chosen];
            float cadence = CuongMachActive ? CuongMachCadenceMultiplier : 1.0f;

            patternCooldownRemaining[(int)chosen] = spec.CooldownSeconds * cadence;
            // Basic interval sets minimum cadence between actions; special skills keep at least Basic cadence.
            ActionWaitRemaining = Math.Max(Specs[(int)BossPattern.Basic].CooldownSeconds, spec.TelegraphSeconds) * cadence;

            activeAction = new BossActionState
            {
                Active = true,
                Pattern = chosen,
                Shape = spec.Shape,
                PowerMultiplier = spec.PowerMultiplier,
                StartedAt = Clock,
                ResolveAt = Clock + spec.TelegraphSeconds,
                PrimaryTargetId = CurrentTargetId,
                OriginPosition = CurrentPosition
            };

            if (chosen == BossPattern.NhamThachRoi)
                PopulateThreeRockZones(ref activeAction);

            events.StartedAction = true;
            events.StartedPattern = chosen;

            if (spec.TelegraphSeconds <= 0f)
            {
                events.ResolvedAction = true;
                events.ResolvedPattern = chosen;
                events.ResolvedPowerMultiplier = spec.PowerMultiplier;
                activeAction.Active = false;
            }
        }

        private void PopulateThreeRockZones(ref BossActionState action)
        {
            // Place 3 non-overlapping zones around up to 3 valid living targets; spread offsets if fewer targets exist.
            Vector2 z0 = validBuffer[0].Position;
            Vector2 z1 = validBuffer.Count > 1 ? validBuffer[1].Position : z0 + new Vector2(RockZoneMinimumSeparation, 0f);
            Vector2 z2 = validBuffer.Count > 2 ? validBuffer[2].Position : z0 + new Vector2(-RockZoneMinimumSeparation, 0f);

            z1 = EnsureSeparated(z1, z0, new Vector2(RockZoneMinimumSeparation, 0f));
            z2 = EnsureSeparated(z2, z0, new Vector2(-RockZoneMinimumSeparation, 0f));
            z2 = EnsureSeparated(z2, z1, new Vector2(0f, RockZoneMinimumSeparation));

            action.RockZoneCount = 3;
            action.RockZone0 = z0;
            action.RockZone1 = z1;
            action.RockZone2 = z2;
        }

        private static Vector2 EnsureSeparated(Vector2 candidate, Vector2 other, Vector2 fallbackOffset)
        {
            Vector2 delta = candidate - other;
            float minSq = RockZoneMinimumSeparation * RockZoneMinimumSeparation;
            if (delta.sqrMagnitude >= minSq) return candidate;
            if (delta.sqrMagnitude > 0.0001f)
                return other + delta.normalized * RockZoneMinimumSeparation;
            return other + fallbackOffset;
        }
    }
}
