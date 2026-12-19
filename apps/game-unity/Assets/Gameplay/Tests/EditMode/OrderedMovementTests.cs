using HuyenLo.Probes;
using HuyenLo.Probes.Network;
using HuyenLo.Probes.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace HuyenLo.Gameplay.Domain.Tests
{
    public sealed class OrderedMovementTests
    {
        [TestCase(1)]
        [TestCase(-1)]
        public void SmoothRunAt100Hz_DoesNotReverseOnCorrectionBetweenTicks(int direction)
        {
            // The owner predicts at 50 Hz. One render frame in two has no new tick.
            var view = new OwnerPresentation();
            var step = Vector2.right * (direction * .135f);
            var predicted = Vector2.zero;
            float previous = 0;
            for (int frame = 0; frame < 64; frame++)
            {
                if (frame % 2 == 0) predicted += step;
                if (frame == 9)
                {
                    predicted -= step * 3;
                    Assert.False(view.Correct(step * 3, false));
                }
                float x = view.Render(predicted, step, frame % 2 * .01f, .01f).x * direction;
                if (frame > 1) Assert.That(x - previous, Is.InRange(.001f, .069f), $"frame {frame}");
                previous = x;
            }
            Assert.That(view.Offset.magnitude, Is.LessThan(.002f));
        }

        [Test]
        public void LargePlacementOrHuntWarpNeverInterpolatesThroughWalls()
        {
            var view = new OwnerPresentation();
            Assert.False(view.Correct(Vector2.left * .28f, false));
            Assert.True(view.Correct(Vector2.left * .35f, true));
            Assert.AreEqual(Vector2.zero, view.Offset);
            Assert.True(view.Correct(Vector2.right * 2, false));
            Assert.AreEqual(Vector2.zero, view.Offset);
        }

        [TestCase(0, false)]
        [TestCase(3, false)]
        [TestCase(5, false)]
        [TestCase(8, true)]
        [TestCase(10, true)]
        [TestCase(11, true)]
        public void RedundantPacketsRecoverAfterShortDeliveryGapWithoutReversingTheRun(int heldTicks, bool bothWays)
        {
            var queue = new InputQueue();
            var history = new MoveInputPayload[128];
            var replay = new HeldInputReplay();
            var view = new OwnerPresentation();
            var step = Vector2.right * .135f;
            float server = 0, predicted = 0, shown = 0;
            uint previousAck = 0;
            for (uint tick = 1; tick <= 80; tick++)
            {
                history[tick] = new MoveInputPayload { tick = tick, horizontal = 1 };
                bool interrupted = tick >= 25 && tick < 25 + heldTicks;
                if (!interrupted)
                {
                    for (uint i = tick > 2 ? tick - 2 : 1; i <= tick; i++) queue.Push(history[i]);
                }
                server += queue.Next().horizontal * step.x;
                predicted += step.x;
                if (tick % 2 == 0 && !(bothWays && interrupted))
                {
                    uint start = replay.Start(tick, previousAck, queue.Acknowledged, tick, history);
                    float corrected = server + (tick - start) * step.x;
                    Assert.False(view.Correct(view.Offset + Vector2.right * (predicted - corrected), false));
                    predicted = corrected;
                    previousAck = queue.Acknowledged;
                }
                for (int half = 0; half < 2; half++)
                {
                    var x = view.Render(predicted * Vector2.right, step, half * .01f, .01f).x;
                    Assert.GreaterOrEqual(x, shown - .0001f, $"tick {tick} half {half}");
                    shown = x;
                }
            }
            // The server consumes one sample per step. Drain any recovered commands
            // before comparing at the same tick, without adding another held step.
            for (int i = 0; queue.Acknowledged < 80 && i < InputQueue.TargetDepth; i++)
                server += queue.Next().horizontal * step.x;
            Assert.AreEqual(80u, queue.Acknowledged);
            Assert.AreEqual(server, predicted, .001f);
        }

        [TestCase(0, 1.5f)]
        [TestCase(1, 2f)]
        [TestCase(2, 3f)]
        public void RunModeIsBoundedAndPreservedAcrossBurst(int mode, float expected)
        {
            var queue = new InputQueue();
            Assert.IsFalse(queue.Push(new MoveInputPayload { tick = 1, runMode = 3 }));
            Assert.IsTrue(queue.Push(new MoveInputPayload { tick = 1, runMode = (byte)mode }));
            for (uint i = 2; i <= 8; i++)
                Assert.IsTrue(queue.Push(new MoveInputPayload { tick = i, runMode = (byte)((mode + 1) % 3) }));
            var first = queue.Next();
            Assert.AreEqual(1u, first.tick);
            Assert.AreEqual(expected, first.RunSpeed);
        }

        [Test]
        public void DuelMarksMirrorTheEntryInsteadOfTheRecoveryAnchorAndRequireBothFloors()
        {
            var root = new GameObject("Duel court test") { hideFlags = HideFlags.DontSave };
            try
            {
                // Place the court away from any editor scene and check the world offset.
                root.transform.position = new Vector3(-100, -100, 0);
                var zone = root.AddComponent<OnlineZone>();
                zone.id = ArenaMockZoneManager.LuanVoDaiZoneId;
                zone.exits = System.Array.Empty<OnlineZone.Exit>();
                var bounds = root.AddComponent<BoxCollider2D>();
                bounds.size = new Vector2(30, 15);
                bounds.offset = bounds.size * .5f;
                bounds.isTrigger = true;
                zone.bounds = bounds;
                var floor = root.AddComponent<BoxCollider2D>();
                root.AddComponent<BambooProbeSurface>();
                floor.size = new Vector2(27, 1);
                floor.offset = new Vector2(15, 4);
                Physics2D.SyncTransforms();
                zone.safe = new Vector2(-96.5f, -95.5f);
                zone.entry = new Vector2(-89.5f, -95.5f);
                Assert.IsTrue(zone.TryDuelSpawns(out var a, out var b));
                Assert.AreEqual(zone.entry.x, a.x, .001f);
                Assert.AreEqual(9f, b.x - a.x, .001f);
                Assert.AreEqual(bounds.bounds.center.x, (a.x + b.x) / 2, .001f);
                Assert.AreEqual(a.y, b.y, .001f);
                Assert.AreEqual(-96.5f, zone.safe.x);
                floor.size = new Vector2(12, 1);
                floor.offset = new Vector2(9, 4);
                Physics2D.SyncTransforms();
                Assert.IsFalse(zone.TryDuelSpawns(out _, out _));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void HuntRespectsSpeciesAndApproachesFromTheNearSide()
        {
            Assert.False(BambooProbeInput.HuntEligible(false, true, true));
            Assert.False(BambooProbeInput.HuntEligible(false, false, true));
            Assert.False(BambooProbeInput.HuntEligible(true, true, false));
            Assert.True(BambooProbeInput.HuntEligible(true, true, true));
            Assert.True(BambooProbeInput.HuntEligible(true, false, false));
            var lane = new Vector2(0, 10);
            Assert.AreEqual(-1, BambooProbeInput.HuntFacing(8, 5, lane, .75f));
            Assert.AreEqual(1, BambooProbeInput.HuntFacing(2, 5, lane, .75f));
            Assert.AreEqual(1, BambooProbeInput.HuntFacing(11, 9, lane, 1.8f));
        }

        [Test]
        public void DuelImpactRequiresPositiveDamageToAPlayerAndAnEncodedSkill()
        {
            var hit = new DamagePopupRpc { slot = -1, player = 5, amount = 12 };
            Assert.AreEqual(-1, hit.DuelImpactSkill);
            for (int i = 0; i < 7; i++)
            {
                hit.life = i + 1;
                Assert.AreEqual(i, hit.DuelImpactSkill);
            }
            hit.amount = 0;
            Assert.AreEqual(-1, hit.DuelImpactSkill);
            hit.amount = 12;
            hit.slot = 0;
            Assert.AreEqual(-1, hit.DuelImpactSkill);
            hit.slot = -1;
            hit.player = 0;
            Assert.AreEqual(-1, hit.DuelImpactSkill);
        }

        [Test]
        public void DuelMovementStartsAfterAdmissionAndEndsAtSettlement()
        {
            foreach (DuelPhase phase in System.Enum.GetValues(typeof(DuelPhase)))
                Assert.AreEqual(phase is DuelPhase.Prepare or DuelPhase.Opening or DuelPhase.Active,
                    phase.AllowsMovement(), phase.ToString());
        }

        [Test]
        public void DiscardingLockedBurstAcknowledgesTicksWithoutCarryingMotionIntoPlay()
        {
            var queue = new InputQueue();
            for (uint tick = 1; tick <= 10; tick++)
                Assert.IsTrue(queue.Push(new MoveInputPayload { tick = tick, jump = true, pressed = true, horizontal = 1 }));
            queue.DiscardPending();
            Assert.AreEqual(10u, queue.Acknowledged);
            Assert.IsFalse(queue.Push(new MoveInputPayload { tick = 9, pressed = true }));
            var idle = queue.Next();
            Assert.IsFalse(idle.jump || idle.pressed || idle.horizontal != 0);
            Assert.IsTrue(queue.Push(new MoveInputPayload { tick = 11, horizontal = -1 }));
            Assert.AreEqual(-1, queue.Next().horizontal);
        }

        [Test]
        public void FallingDuringBurst_ReusesHeldTicksUntilAcknowledgementsCatchUp()
        {
            var replay = new HeldInputReplay();
            var history = new MoveInputPayload[128];
            for (uint i = 1222; i <= 1245; i++)
                history[i % history.Length] = new MoveInputPayload { tick = i, horizontal = 1 };
            Assert.AreEqual(1222u, replay.Start(2560, 1220, 1222, 1232, history));
            Assert.AreEqual(1228u, replay.Start(2566, 1222, 1228, 1245, history));
            Assert.AreEqual(1230u, replay.Start(2568, 1228, 1228, 1245, history));
            Assert.AreEqual(1232u, replay.Start(2570, 1228, 1228, 1245, history));
            Assert.AreEqual(1234u, replay.Start(2572, 1228, 1228, 1245, history));
            Assert.AreEqual(1236u, replay.Start(2574, 1228, 1232, 1245, history));
            Assert.AreEqual(1240u, replay.Start(2578, 1232, 1240, 1245, history));
        }

        [Test]
        public void ReplayPreservesEdgesDirectionAndNormalQueueEvenWhenAckStalls()
        {
            var history = new MoveInputPayload[128];
            foreach (var change in new[] {
                new MoveInputPayload { pressed = true }, new MoveInputPayload { released = true },
                new MoveInputPayload { drop = true }, new MoveInputPayload { down = true },
                new MoveInputPayload { jump = true }, new MoveInputPayload { horizontal = -1 }
            })
            {
                var replay = new HeldInputReplay();
                history[3] = change;
                replay.Start(10, 0, 1, 11, history);
                Assert.AreEqual(2u, replay.Start(16, 1, 1, 11, history));
            }
            var fresh = new HeldInputReplay();
            fresh.Start(10, 0, 1, 6, history);
            Assert.AreEqual(1u, fresh.Start(18, 1, 1, 6, history));
            Assert.AreEqual(1u, fresh.Start(60, 1, 1, 50, history));
        }

        [Test]
        public void Activity_OnlyAdvancesWithNewValidMovement()
        {
            var queue = new InputQueue();
            Assert.IsTrue(queue.Push(new MoveInputPayload { tick = 2 }));
            Assert.IsFalse(queue.Push(new MoveInputPayload { tick = 2 }));
            Assert.IsFalse(queue.Push(new MoveInputPayload { tick = 1, pressed = true }));
            Assert.IsFalse(queue.Push(new MoveInputPayload { tick = 3, horizontal = 2 }));
            Assert.IsFalse(queue.Push(new MoveInputPayload { tick = 200 }));
            Assert.IsTrue(queue.Next().pressed);
            Assert.IsFalse(queue.Push(new MoveInputPayload { tick = 1 }));
            Assert.IsTrue(queue.Push(new MoveInputPayload { tick = 3 }));
        }

        [Test]
        public void HuntStep_SequenceChangeSurvivesPoseSuppressionAndByteWrap()
        {
            var previous = new NetworkPlayerSnapshot { spawn = 1, tick = 8, huntSequence = 255, grounded = true };
            var next = previous;
            next.tick += 5;
            Assert.IsTrue(next.SamePose(previous));
            next.huntSequence = 0;
            Assert.IsFalse(next.SamePose(previous));
        }

        [Test]
        public void DelayedBurst_PreservesBothJumpEdgesAndDropOnce()
        {
            var queue = new InputQueue();
            for (uint tick = 16; tick > 0; --tick)
            {
                var input = new MoveInputPayload {
                    tick = tick, jump = tick < 5 || tick >= 7 && tick < 10,
                    pressed = tick == 1 || tick == 7, released = tick == 5 || tick == 10,
                    drop = tick == 11, down = tick == 11
                };
                queue.Push(input);
                queue.Push(input);
            }
            var edges = new System.Collections.Generic.List<uint>();
            while (queue.Acknowledged < 16)
            {
                uint prior = queue.Acknowledged;
                var cmd = queue.Next();
                Assert.That(queue.Acknowledged, Is.GreaterThan(prior));
                if (cmd.pressed || cmd.released || cmd.drop) edges.Add(cmd.tick);
            }
            CollectionAssert.AreEqual(new uint[] { 1, 5, 7, 10, 11 }, edges);
        }

        [Test]
        public void Burst_ShedsBacklogGraduallyWithoutMovingTwiceInOneTick()
        {
            var queue = new InputQueue();
            for (uint tick = 1; tick <= 14; ++tick)
                queue.Push(new MoveInputPayload { tick = tick, horizontal = 1 });
            for (int step = 0; step < 5; ++step)
            {
                uint before = queue.Acknowledged;
                Assert.That(queue.Next().horizontal, Is.EqualTo(1));
                Assert.That(queue.Acknowledged - before, Is.InRange(1u, 2u));
            }
            Assert.That(queue.Acknowledged, Is.GreaterThan(5u));
        }

        [Test]
        public void Loss_RecoversRisingEdgeButNeverReplaysItOrOldInputsAfterDeath()
        {
            var queue = new InputQueue();
            queue.Push(new MoveInputPayload { tick = 1 });
            queue.Next();
            queue.Push(new MoveInputPayload { tick = 5, jump = true });
            Assert.That(queue.Next().pressed, Is.True);
            Assert.That(queue.Next().pressed, Is.False);
            queue.Push(new MoveInputPayload { tick = 5, pressed = true });
            queue.Push(new MoveInputPayload { tick = 6, horizontal = 100, pressed = true });
            queue.Push(new MoveInputPayload { tick = 200, pressed = true });
            Assert.That(queue.Next().pressed, Is.False);
            Assert.That(queue.Acknowledged, Is.EqualTo(5u));
            queue.Push(new MoveInputPayload { tick = 6, drop = true });
            queue.DiscardPending();
            Assert.That(queue.Next().drop, Is.False);
            Assert.That(queue.Acknowledged, Is.EqualTo(6u));
        }

        [Test]
        public void MidairGap_HoldsOnlyJumpThroughSecondBeatWithoutAdvancingAck()
        {
            var queue = new InputQueue();
            queue.Push(new MoveInputPayload { tick = 1, pressed = true, jump = true, horizontal = 1 });
            Assert.That(queue.Next().pressed, Is.True);
            for (int step = 1; step <= 14; step++)
            {
                var next = queue.Next();
                Assert.That(next.jump, Is.True);
                Assert.That(next.pressed || next.released || next.down || next.drop, Is.False);
                Assert.That(next.horizontal, Is.EqualTo(step <= 5 ? 1 : 0));
                Assert.That(queue.Acknowledged, Is.EqualTo(1u));
            }
            Assert.That(queue.Next().jump, Is.False);
        }

        [Test]
        public void MidairGap_ExplicitReleaseImmediatelyEndsHold()
        {
            var queue = new InputQueue();
            queue.Push(new MoveInputPayload { tick = 1, pressed = true, jump = true });
            queue.Next();
            for (int i = 0; i < 7; i++) queue.Next();
            queue.Push(new MoveInputPayload { tick = 2, released = true });
            Assert.That(queue.Next().released, Is.True);
            for (int i = 0; i < 15; i++) Assert.That(queue.Next().jump, Is.False);
        }

        [Test]
        public void Outage_DoesNotReplayStaleJump()
        {
            var queue = new InputQueue();
            queue.Push(new MoveInputPayload { tick = 1, pressed = true, jump = true });
            queue.Push(new MoveInputPayload { tick = 80 });
            Assert.That(queue.Next().pressed, Is.False);
            Assert.That(queue.Acknowledged, Is.EqualTo(80u));
        }
    }
}
