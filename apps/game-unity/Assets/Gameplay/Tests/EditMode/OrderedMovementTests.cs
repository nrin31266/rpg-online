using HuyenLo.Probes.Network;
using NUnit.Framework;

namespace HuyenLo.Gameplay.Domain.Tests
{
    public sealed class OrderedMovementTests
    {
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
