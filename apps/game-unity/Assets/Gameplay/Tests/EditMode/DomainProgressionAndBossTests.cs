using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace HuyenLo.Gameplay.Domain.Tests
{
    public sealed class DomainProgressionAndBossTests
    {
        [Test]
        public void DevStepAndBulkPointsRespectCapAndBudget()
        {
            var s = new ProgressionState { Level = 8, CurrentExp = 1079, UnspentPoints = 2 };
            Assert.True(ProgressionCurve.TryAdvanceOneLevel(ref s));
            Assert.AreEqual((9, 0, 7), (s.Level, s.CurrentExp, s.UnspentPoints));
            foreach (long invalid in new long[] { -1, 0, 8, long.MaxValue })
                Assert.False(ProgressionCurve.TrySpendPoints(ref s, 1, invalid));
            Assert.False(ProgressionCurve.TrySpendPoints(ref s, 4, 2));
            Assert.True(ProgressionCurve.TrySpendPoints(ref s, 1, 7));
            Assert.AreEqual((7, 0), (s.Vit, s.UnspentPoints));
            for (int lv = 10; lv <= 20; lv++)
            {
                Assert.True(ProgressionCurve.TryAdvanceOneLevel(ref s));
                Assert.AreEqual(lv, s.Level);
            }
            Assert.False(ProgressionCurve.TryAdvanceOneLevel(ref s));
            Assert.AreEqual(55, s.UnspentPoints);
            Assert.AreEqual(33, ProgressionCurve.ComputeMobExp(7, 6, false, false, false));
            Assert.AreEqual(33 * 4, ProgressionCurve.ComputeMobExp(7, 7, false, false, false));
        }

        [Test]
        public void OnlineDuelResolvesBothHitsBeforeTheDeadlineAndUsesNoIdTieBreaker()
        {
            foreach (var (a, b) in new[] { (1L, 20L), (20L, 1L) })
            {
                Assert.AreEqual(("DRAW", 0L), OnlineDuelRules.ResolveTick((a, true, 0), (b, true, 0), false));
                Assert.AreEqual(("DRAW", 0L), OnlineDuelRules.ResolveTick((a, true, 20), (b, true, 1), true));
                Assert.AreEqual(("WIN", b), OnlineDuelRules.ResolveTick((a, true, 0), (b, true, 1), true));
                Assert.AreEqual(("SYSTEM_ABORT", 0L), OnlineDuelRules.ResolveTick((a, false, 5), (b, false, 6), true));
                Assert.AreEqual(("FORFEIT", a), OnlineDuelRules.ResolveTick((a, true, 5), (b, false, 6), false));
                Assert.IsNull(OnlineDuelRules.ResolveTick((a, true, 1), (b, true, 10), false).outcome);
            }
            for (int i = 1; i <= 10; i++)
            {
                Assert.IsTrue(OnlineDuelRules.CanStake(i * 1000, -5));
                Assert.IsTrue(OnlineDuelRules.CanStake(i * 1000, 5));
                Assert.IsFalse(OnlineDuelRules.CanStake(i * 1000, 6));
            }
            foreach (int amount in new[] { 0, 500, 1500, 11000 })
                Assert.IsFalse(OnlineDuelRules.CanStake(amount, 0));
        }

        [TestCase(3199, 32000, true, false, false)]
        [TestCase(3200, 32000, true, true, true)]
        [TestCase(3201, 32000, true, true, true)]
        [TestCase(4, 100, false, false, false)]
        [TestCase(5, 100, false, false, true)]
        [TestCase(19, 100, false, false, true)]
        [TestCase(20, 100, false, true, true)]
        [TestCase(21, 100, false, true, true)]
        [TestCase(9, 49, false, false, true)]
        [TestCase(10, 49, false, true, true)]
        public void CreditAndPickupUseRuntimeHp(int lost, int max, bool boss, bool credit, bool pickup)
        {
            Assert.AreEqual(credit, ProgressionCurve.MeetsCreditThreshold(lost, max, boss));
            Assert.AreEqual(pickup, ProgressionCurve.MeetsPickupThreshold(lost, max, boss));
        }

        [Test]
        public void BossUsesNewTargetRangeAndKeepsRockPositionsUntilImpact()
        {
            var boss = new BossEncounterState(Vector2.zero);
            var near = new BossParticipantSnapshot { PlayerId = "one", IsAlive = true, IsConnected = true };
            var far = new BossParticipantSnapshot { PlayerId = "two", IsAlive = true, IsConnected = true,
                Position = Vector2.right * 9 };
            boss.RecordDamage("one", 100);
            boss.RecordDamage("two", 110);
            boss.Step(.02f, new[] { near, far }, out var ev, useTargetRange: true);
            Assert.IsTrue(ev.StartedAction);
            Assert.AreEqual(BossPattern.NhamThachRoi, ev.StartedPattern);
            var cast = boss.ActiveAction;
            far.IsConnected = false;
            boss.Step(.2f, new[] { near, far }, out _, useTargetRange: true);
            Assert.AreEqual("one", boss.CurrentTargetId);
            Assert.AreEqual(cast.RockZone1, boss.ActiveAction.RockZone1);
            Assert.IsTrue(BossEncounterState.Hits(cast, 1, near.Position));
            Assert.IsFalse(BossEncounterState.Hits(cast, 1, Vector2.up * 5));
            boss.Step(1.02f, new[] { near }, out ev, useTargetRange: true);
            Assert.IsTrue(ev.ResolvedAction);
            boss.Step(.02f, new[] { near }, out ev, useTargetRange: true);
            Assert.IsFalse(ev.ResolvedAction);
        }

        [Test]
        public void BossFacingAndJumpAreEvaluatedAtImpact()
        {
            var cast = new BossActionState { Pattern = BossPattern.NhamTrao };
            Assert.IsTrue(BossEncounterState.Hits(cast, -1, Vector2.left * 2.95f));
            Assert.IsFalse(BossEncounterState.Hits(cast, 1, Vector2.left * 2.95f));
            cast.Pattern = BossPattern.DiaChan;
            Assert.IsTrue(BossEncounterState.Hits(cast, 1, new Vector2(5.5f, .55f)));
            Assert.IsFalse(BossEncounterState.Hits(cast, 1, new Vector2(5.5f, .56f)));
        }

        [Test]
        public void ExpTableMatchesCanonicalTotalsAndCapsAtLevel20()
        {
            Assert.AreEqual(0, ProgressionCurve.CumulativeExpAtLevel(1));
            Assert.AreEqual(790, ProgressionCurve.CumulativeExpAtLevel(5));
            Assert.AreEqual(5150, ProgressionCurve.CumulativeExpAtLevel(10));
            Assert.AreEqual(29600, ProgressionCurve.CumulativeExpAtLevel(17));
            Assert.AreEqual(53100, ProgressionCurve.CumulativeExpAtLevel(20));
            Assert.AreEqual(ProgressionCurve.TotalExpToMaxLevel, ProgressionCurve.CumulativeExpAtLevel(20));
            Assert.AreEqual(0, ProgressionCurve.ExpRequiredForNextLevel(20));

            var state = ProgressionState.CreateLv1();
            ProgressionCurve.AddExp(ref state, 100000, out int gained, out int aStr, out int aVit, out int aInt);

            Assert.AreEqual(20, state.Level);
            Assert.AreEqual(19, gained);
            Assert.AreEqual(0, state.CurrentExp, "Lv 20 must zero CurrentExp with no hidden overflow");
            Assert.AreEqual(6, aStr);
            Assert.AreEqual(6, aVit);
            Assert.AreEqual(3, aInt);
            Assert.AreEqual(95, state.TotalAttributePoints, "Lv 20 total points = 5*(20-1) = 95");

            ProgressionCurve.AddExp(ref state, 5000, out int extraGained, out _, out _, out _);
            Assert.AreEqual(0, extraGained);
            Assert.AreEqual(20, state.Level);
            Assert.AreEqual(0, state.CurrentExp);
        }

        [Test]
        public void ComputeMobExpEnforcesDummyZeroLevelDeltaGateAndVariantMultipliers()
        {
            Assert.AreEqual(0, ProgressionCurve.ComputeMobExp(10, 10, isDummy: true, isLinhBien: false, isBoss: false));
            Assert.AreEqual(0, ProgressionCurve.ComputeMobExp(15, 4, isDummy: false, isLinhBien: false, isBoss: false));
            Assert.AreEqual(0, ProgressionCurve.ComputeMobExp(2, 13, isDummy: false, isLinhBien: true, isBoss: false));
            Assert.AreEqual(0, ProgressionCurve.ComputeMobExp(8, 12, isDummy: false, isLinhBien: false, isBoss: false), "|8 - 12| == 4 must yield 0 EXP");
            Assert.Greater(ProgressionCurve.ComputeMobExp(8, 11, isDummy: false, isLinhBien: false, isBoss: false), 0, "|8 - 11| == 3 must remain eligible");

            int normalLv8 = ProgressionCurve.ComputeMobExp(8, 8, isDummy: false, isLinhBien: false, isBoss: false);
            int linhLv8 = ProgressionCurve.ComputeMobExp(8, 11, isDummy: false, isLinhBien: true, isBoss: false);
            int bossLv20 = ProgressionCurve.ComputeMobExp(20, 20, isDummy: false, isLinhBien: false, isBoss: true);
            int normalLv20AtCap = ProgressionCurve.ComputeMobExp(20, 20, isDummy: false, isLinhBien: false, isBoss: false);

            Assert.AreEqual(38 * 4, normalLv8); // round(10 + 20 + 7.68) = 38
            Assert.AreEqual(normalLv8 * 3, linhLv8);
            Assert.AreEqual(0, bossLv20, "Boss must grant 0 direct EXP");
            Assert.AreEqual(0, normalLv20AtCap, "Lv 20 cap grants 0 regular EXP");
        }

        [Test]
        public void ComputeMobGoldAndMultiRecipientDistributionEnforceDeltaAndNoRedistribution()
        {
            Assert.AreEqual(0, ProgressionCurve.ComputeMobGold(10, 10, isDummy: true, isLinhBien: false, isBoss: false));
            Assert.AreEqual(0, ProgressionCurve.ComputeMobGold(20, 20, isDummy: false, isLinhBien: false, isBoss: true));
            Assert.AreEqual(0, ProgressionCurve.ComputeMobGold(8, 12, isDummy: false, isLinhBien: false, isBoss: false));

            int soloGold = ProgressionCurve.ComputeMobGold(10, 10, isDummy: false, isLinhBien: false, isBoss: false);
            int linhGold = ProgressionCurve.ComputeMobGold(10, 10, isDummy: false, isLinhBien: true, isBoss: false);
            int lv20Gold = ProgressionCurve.ComputeMobGold(20, 20, isDummy: false, isLinhBien: false, isBoss: false);
            Assert.Greater(soloGold, 0);
            Assert.AreEqual(soloGold * 3, linhGold);
            Assert.Greater(lv20Gold, 0, "Lv 20 still earns Gold from Lv 17-20 mobs");

            var mobPos = new Vector2(10f, 2f);
            var participants = new[]
            {
                new ProgressionCurve.MobRewardParticipant(1, 10, 60f, 100f, new Vector2(12f, 2f), sameMap: true, isAlive: true, isConnected: true, secondsSinceLastDamage: 1f),
                new ProgressionCurve.MobRewardParticipant(2, 10, 20f, 100f, new Vector2(22f, 2f), sameMap: true, isAlive: true, isConnected: true, secondsSinceLastDamage: 1f), // >8u disqualified
                new ProgressionCurve.MobRewardParticipant(3, 15, 20f, 100f, new Vector2(11f, 2f), sameMap: true, isAlive: true, isConnected: true, secondsSinceLastDamage: 1f), // delta 5 disqualified
            };
            var grants = new List<ProgressionCurve.MobRewardGrant>();
            ProgressionCurve.DistributeMobRewards(10, isDummy: false, isLinhBien: false, isBoss: false, mobPos, participants, grants);

            Assert.AreEqual(1, grants.Count);
            Assert.AreEqual(1, grants[0].ActorId);
            // Must receive 60% share ONLY, NOT 100% (disqualified shares are never redistributed)
            int fullExp = ProgressionCurve.ComputeMobExp(10, 10, false, false, false, 1f);
            Assert.AreEqual(ProgressionCurve.ComputeMobExp(10, 10, false, false, false, 0.6f), grants[0].Exp);
            Assert.Less(grants[0].Exp, fullExp);
            Assert.AreEqual(ProgressionCurve.ComputeMobGold(10, 10, false, false, false, 0.6f), grants[0].Gold);
        }

        [Test]
        public void MultiLevelOverflowAutoAllocatesLv2To4AndLv5ClassResetRunsOnce()
        {
            var state = ProgressionState.CreateLv1();
            // 100 + 150 + 220 = 470 reaches exact Lv 4
            ProgressionCurve.AddExp(ref state, 470, out int gainedTo4, out int s4, out int v4, out int i4);
            Assert.AreEqual(4, state.Level);
            Assert.AreEqual(3, gainedTo4);
            Assert.AreEqual(6, s4);
            Assert.AreEqual(6, v4);
            Assert.AreEqual(3, i4);
            Assert.AreEqual(0, state.UnspentPoints);
            Assert.AreEqual(15, state.TotalAttributePoints);

            // Add 320 to reach Lv 5 -> +5 unspent, before one-time reset
            ProgressionCurve.AddExp(ref state, 320, out int gainedTo5, out int s5, out int v5, out int i5);
            Assert.AreEqual(5, state.Level);
            Assert.AreEqual(1, gainedTo5);
            Assert.AreEqual(0, s5 + v5 + i5);
            Assert.AreEqual(5, state.UnspentPoints);

            Assert.IsTrue(ProgressionCurve.TryApplyLv5ClassReset(ref state));
            Assert.AreEqual(20, state.UnspentPoints);
            Assert.AreEqual(0, state.Str + state.Vit + state.Int + state.Agi);
            Assert.IsTrue(state.Lv5ResetApplied);

            // Second call must be rejected and preserve allocated points
            state.Str = 10;
            state.UnspentPoints = 10;
            Assert.IsFalse(ProgressionCurve.TryApplyLv5ClassReset(ref state));
            Assert.AreEqual(10, state.Str);
            Assert.AreEqual(10, state.UnspentPoints);
        }

        [Test]
        public void LateClassAdmissionRetainsTotalPointsAbove20()
        {
            var state = ProgressionState.CreateLv1();
            ProgressionCurve.AddExp(ref state, ProgressionCurve.CumulativeExpAtLevel(7), out _, out _, out _, out _);
            Assert.AreEqual(7, state.Level);
            Assert.IsTrue(ProgressionCurve.TryApplyLv5ClassReset(ref state));
            Assert.AreEqual(30, state.UnspentPoints);
        }

        [Test]
        public void SkillManualValidationChecksAliveClassLevelDuplicateAndS1Prerequisite()
        {
            uint none = 0u;
            uint swordS1 = 1u << 1;
            uint bowS1 = 1u << 4;

            Assert.IsFalse(ProgressionCurve.CanLearnSkillManual(1, 10, 1, 10, 2, swordS1, isDead: true, out _));
            Assert.IsFalse(ProgressionCurve.CanLearnSkillManual(0, 5, 1, 5, 1, none, isDead: false, out _));
            Assert.IsFalse(ProgressionCurve.CanLearnSkillManual(1, 10, 2, 10, 5, swordS1, isDead: false, out _));
            Assert.IsFalse(ProgressionCurve.CanLearnSkillManual(1, 9, 1, 10, 2, swordS1, isDead: false, out _));
            Assert.IsFalse(ProgressionCurve.CanLearnSkillManual(1, 10, 1, 10, 2, none, isDead: false, out _));
            Assert.IsTrue(ProgressionCurve.CanLearnSkillManual(1, 5, 1, 5, 1, none, isDead: false, out _));
            Assert.IsFalse(ProgressionCurve.CanLearnSkillManual(1, 5, 1, 5, 1, swordS1, isDead: false, out _));

            // S3 (Lv 17) requires S1, does NOT require S2
            Assert.IsTrue(ProgressionCurve.CanLearnSkillManual(1, 17, 1, 17, 3, swordS1, isDead: false, out _));
            Assert.IsTrue(ProgressionCurve.CanLearnSkillManual(2, 17, 2, 17, 6, bowS1, isDead: false, out _));
            Assert.IsFalse(ProgressionCurve.CanLearnSkillManual(2, 17, 2, 17, 6, none, isDead: false, out _));
        }

        [Test]
        public void SeededRandomSourceIsDeterministicAcrossRuns()
        {
            var a = new SeededRandomSource(42);
            var b = new SeededRandomSource(42);
            for (int i = 0; i < 10; i++)
            {
                Assert.AreEqual(a.NextFloat(), b.NextFloat());
                Assert.AreEqual(a.Range(-5f, 5f), b.Range(-5f, 5f));
                Assert.AreEqual(a.Range(1, 100), b.Range(1, 100));
            }
        }

        [Test]
        public void BossThreatRetargetsEveryOneSecondAndIgnoresOutsideCombatArea()
        {
            var boss = new BossEncounterState(new Vector2(124f, 3f), maxHp: 32000, baseAttack: 160);
            var players = new List<BossParticipantSnapshot>
            {
                new BossParticipantSnapshot { PlayerId = "p1", Position = new Vector2(120f, 3f), IsAlive = true, IsConnected = true },
                new BossParticipantSnapshot { PlayerId = "p2", Position = new Vector2(128f, 3f), IsAlive = true, IsConnected = true },
                new BossParticipantSnapshot { PlayerId = "p3", Position = new Vector2(145f, 3f), IsAlive = true, IsConnected = true } // >15u outside
            };

            boss.RecordDamage("p1", 500);
            boss.RecordDamage("p3", 9999);
            boss.Step(0.1f, players, out _);
            Assert.AreEqual("p1", boss.CurrentTargetId, "Outside-area damage leader cannot take aggro");

            // Even a slight threat lead retargets at the 1.0s mark (no 1.25x sticky normal rule)
            boss.RecordDamage("p2", 520);
            boss.Step(0.5f, players, out _);
            Assert.AreEqual("p1", boss.CurrentTargetId, "Retarget waits for 1.0s cadence while p1 remains valid");
            boss.Step(0.6f, players, out _);
            Assert.AreEqual("p2", boss.CurrentTargetId);
        }

        [Test]
        public void BossEmptyAreaResetTakesTenContinuousSecondsAndCorpsesDoNotPreventIt()
        {
            var boss = new BossEncounterState(new Vector2(124f, 3f), maxHp: 32000, baseAttack: 160);
            var alive = new[]
            {
                new BossParticipantSnapshot { PlayerId = "p1", Position = new Vector2(122f, 3f), IsAlive = true, IsConnected = true }
            };
            boss.RecordDamage("p1", 25000);
            Assert.IsTrue(boss.CuongMachActive);
            boss.Step(0.1f, alive, out _);

            // Corpse inside area must NOT block the 10s empty-area reset
            var corpseOnly = new[]
            {
                new BossParticipantSnapshot { PlayerId = "p1", Position = new Vector2(122f, 3f), IsAlive = false, IsConnected = true }
            };
            for (int i = 0; i < 9; i++)
            {
                boss.Step(1.0f, corpseOnly, out var ev);
                Assert.IsFalse(ev.DidReset);
            }
            boss.Step(1.0f, corpseOnly, out var resetEv);
            Assert.IsTrue(resetEv.DidReset);
            Assert.IsTrue(boss.ResetPending);
            Assert.AreEqual(32000, boss.CurrentHp);
            Assert.IsFalse(boss.CuongMachActive);
            Assert.AreEqual(0, boss.ThreatByPlayer.Count);
            Assert.AreEqual(0, boss.ContributionByPlayer.Count);
        }

        [Test]
        public void BossSelectsPatternsByPriorityWithTelegraphsAndCuongMachAcceleratesFutureCadenceOnly()
        {
            var boss = new BossEncounterState(new Vector2(124f, 3f), maxHp: 1000, baseAttack: 160, basicAttacksBetweenSkills: 0);
            var players = new[]
            {
                new BossParticipantSnapshot { PlayerId = "p1", Position = new Vector2(121f, 3f), IsAlive = true, IsConnected = true }
            };

            // 1. DiaChan starts first (1.0s telegraph, 6.0s CD)
            boss.Step(0.05f, players, out var s1);
            Assert.IsTrue(s1.StartedAction);
            Assert.AreEqual(BossPattern.DiaChan, s1.StartedPattern);
            Assert.IsTrue(boss.ActiveAction.Active);

            // Trigger CuongMach mid-telegraph -> must NOT cancel or accelerate active telegraph
            Assert.IsTrue(boss.RecordDamage("p1", 750));
            Assert.IsTrue(boss.CuongMachActive);
            boss.Step(0.90f, players, out var mid);
            Assert.IsFalse(mid.ResolvedAction);
            boss.Step(0.15f, players, out var fin);
            Assert.IsTrue(fin.ResolvedAction);
            Assert.AreEqual(BossPattern.DiaChan, fin.ResolvedPattern);

            // Advance remaining wait (DiaChan wait = max(1.8, 1.0)=1.8s; elapsed 1.05s -> ~0.75s left)
            boss.Step(0.80f, players, out var s2);
            Assert.IsTrue(s2.StartedAction);
            Assert.AreEqual(BossPattern.NhamThachRoi, s2.StartedPattern);
            Assert.AreEqual(3, boss.ActiveAction.RockZoneCount);
            Assert.GreaterOrEqual(Vector2.Distance(boss.ActiveAction.RockZone0, boss.ActiveAction.RockZone1), BossEncounterState.RockZoneMinimumSeparation - 0.01f);
            Assert.GreaterOrEqual(Vector2.Distance(boss.ActiveAction.RockZone0, boss.ActiveAction.RockZone2), BossEncounterState.RockZoneMinimumSeparation - 0.01f);
            // Future cooldown scaled by CuongMach x0.8 (8.0 * 0.8 = 6.4s)
            Assert.AreEqual(6.4f, boss.GetPatternCooldownRemaining(BossPattern.NhamThachRoi), 0.01f);

            // Resolve NhamThachRoi (1.2s telegraph), then wait remaining (1.8 * 0.8 = 1.44s -> 0.24s after telegraph) -> NhamTrao
            boss.Step(1.25f, players, out var s2Res);
            Assert.IsTrue(s2Res.ResolvedAction);
            boss.Step(0.25f, players, out var s3);
            Assert.IsTrue(s3.StartedAction);
            Assert.AreEqual(BossPattern.NhamTrao, s3.StartedPattern);

            // Apply Slow -> running NhamTrao telegraph (0.5s) still resolves on un-slowed clock,
            // while action wait decreases at 75% rate
            boss.ApplySlow(3.0f);
            boss.Step(0.51f, players, out var s3Res);
            Assert.IsTrue(s3Res.ResolvedAction);
            float waitAfterResolve = boss.ActionWaitRemaining;
            boss.Step(0.20f, players, out _);
            Assert.AreEqual(waitAfterResolve - 0.15f, boss.ActionWaitRemaining, 0.001f);
        }

        [Test]
        public void BossPacesSpecialSkillsBetweenNormalBasicAttacks()
        {
            var boss = new BossEncounterState(new Vector2(124f, 3f), maxHp: 32000, baseAttack: 160);
            var players = new[]
            {
                new BossParticipantSnapshot { PlayerId = "p1", Position = new Vector2(122f, 3f), IsAlive = true, IsConnected = true }
            };

            var started = new List<BossPattern>();
            for (int i = 0; i < 95; i++)
            {
                boss.Step(0.2f, players, out var ev);
                if (ev.StartedAction)
                    started.Add(ev.StartedPattern);
            }

            Assert.GreaterOrEqual(started.Count, 9);
            Assert.AreEqual(BossPattern.Basic, started[0]);
            Assert.AreEqual(BossPattern.Basic, started[1]);
            Assert.AreEqual(BossPattern.DiaChan, started[2]);
            Assert.AreEqual(BossPattern.Basic, started[3]);
            Assert.AreEqual(BossPattern.Basic, started[4]);
            Assert.AreEqual(BossPattern.NhamThachRoi, started[5]);
            Assert.AreEqual(BossPattern.Basic, started[6]);
            Assert.AreEqual(BossPattern.Basic, started[7]);
            Assert.AreEqual(BossPattern.NhamTrao, started[8]);
        }

        [Test]
        public void BossUsesRangedSpecialPatternsWhenTargetKitesOutsideMeleeRange()
        {
            var boss = new BossEncounterState(new Vector2(124f, 3f), maxHp: 32000, baseAttack: 160);
            var players = new[]
            {
                new BossParticipantSnapshot { PlayerId = "archer", Position = new Vector2(118.5f, 3f), IsAlive = true, IsConnected = true }
            };

            // Outside melee range (allowMeleeStart: false), within DiaChan range (allowDiaChanStart: true) -> DiaChan starts immediately.
            boss.Step(0.1f, players, out var ev1, allowMeleeStart: false, allowDiaChanStart: true);
            Assert.IsTrue(ev1.StartedAction);
            Assert.AreEqual(BossPattern.DiaChan, ev1.StartedPattern);

            // Resolve DiaChan (1.0s) and wait ActionWaitRemaining (1.8s), now target kited even farther (allowDiaChanStart: false) -> NhamThachRoi.
            boss.Step(1.05f, players, out _, allowMeleeStart: false, allowDiaChanStart: false);
            boss.Step(0.90f, players, out var ev2, allowMeleeStart: false, allowDiaChanStart: false);
            Assert.IsTrue(ev2.StartedAction);
            Assert.AreEqual(BossPattern.NhamThachRoi, ev2.StartedPattern);
            Assert.AreEqual(3, boss.ActiveAction.RockZoneCount);
        }

        [Test]
        public void BossFinishesActiveCastAndClearsTelegraphWhenPlayerLeavesAreaMidCast()
        {
            var boss = new BossEncounterState(new Vector2(167f, 3f), maxHp: 32000, baseAttack: 160);
            var inside = new[]
            {
                new BossParticipantSnapshot { PlayerId = "p1", Position = new Vector2(162f, 3f), IsAlive = true, IsConnected = true }
            };

            boss.Step(0.1f, inside, out var startEv, allowMeleeStart: false, allowDiaChanStart: true);
            Assert.IsTrue(startEv.StartedAction);
            Assert.IsTrue(boss.ActiveAction.Active);

            // Player leaves both skill zone and BossCombatArea mid-cast.
            var outside = System.Array.Empty<BossParticipantSnapshot>();
            bool resolved = false;
            for (int i = 0; i < 12; i++)
            {
                boss.Step(0.15f, outside, out var stepEv);
                resolved |= stepEv.ResolvedAction;
            }
            Assert.IsTrue(resolved, "Active cast must resolve even after all players leave the combat area mid-cast");
            Assert.IsFalse(boss.ActiveAction.Active, "Telegraph / ActiveAction must clear cleanly once resolved");

            // After 10s empty reset, Boss resets cleanly and immediately accepts a new target returning to area.
            bool reset = false;
            for (int i = 0; i < 75; i++)
            {
                boss.Step(0.15f, outside, out var stepEv);
                reset |= stepEv.DidReset;
            }
            Assert.IsTrue(reset, "Boss should reset cleanly after EmptyResetSeconds");

            boss.Step(0.1f, inside, out var restartEv, allowMeleeStart: false, allowDiaChanStart: true);
            Assert.IsTrue(restartEv.StartedAction, "Boss must resume casting cleanly when player re-enters");
        }
    }
}
