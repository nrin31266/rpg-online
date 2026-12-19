using System.Collections;
using System.Collections.Generic;
using HuyenLo.Probes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HuyenLo.ProbeTests
{
    public sealed class BambooProbeMotorTests
    {
        private const float Dt = .02f;
        private Scene scene;
        private PhysicsScene2D physics;
        private readonly List<BambooProbeMotor> actors = new List<BambooProbeMotor>();
        private PhysicsMaterial2D noFriction;

        [SetUp]
        public void SetUp()
        {
            scene = SceneManager.CreateScene("IsolatedBambooPhysics", new CreateSceneParameters(LocalPhysicsMode.Physics2D));
            physics = scene.GetPhysicsScene2D();
            noFriction = new PhysicsMaterial2D { friction = 0, bounciness = 0 };
        }

        private GameObject Object(string name, Vector2 position)
        {
            var obj = new GameObject(name);
            SceneManager.MoveGameObjectToScene(obj, scene);
            obj.transform.position = position;
            return obj;
        }

        private BoxCollider2D Floor(float top = 0, bool oneWay = false, float width = 40)
        {
            var obj = Object("Support", new Vector2(0, top - .1f));
            var collider = obj.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(width, .2f);
            if (oneWay)
            {
                collider.usedByEffector = true;
                var effector = obj.AddComponent<PlatformEffector2D>();
                effector.useOneWay = true;
                effector.surfaceArc = 180;
            }
            return collider;
        }

        private BambooProbeMotor Actor(Vector2 position)
        {
            var obj = Object("Actor", position);
            var body = obj.AddComponent<Rigidbody2D>();
            body.freezeRotation = true;
            var collider = obj.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(.65f, 1.35f);
            collider.offset = new Vector2(0, .675f);
            collider.sharedMaterial = noFriction;
            var motor = obj.AddComponent<BambooProbeMotor>();
            motor.enabled = false; motor.DebugRunSpeed = 1;
            actors.Add(motor);
            return motor;
        }

        private void Tick(int ticks = 1)
        {
            for (int i = 0; i < ticks; i++)
            {
                foreach (var actor in actors) actor.Step(Dt);
                physics.Simulate(Dt);
            }
        }

        private void Intent(BambooProbeMotor actor, bool press = false, bool held = false, bool release = false, float move = 0, bool sink = false)
            => actor.SubmitIntent(move, press, held, release, sink);

        private float JumpApex(BambooProbeMotor actor, int holdTicks, int secondPress = -1)
        {
            Intent(actor, press: true, held: true);
            float apex = actor.transform.position.y;
            for (int i = 0; i < 100; i++)
            {
                if (i == holdTicks) Intent(actor, release: true);
                if (i == secondPress) Intent(actor, press: true, held: true);
                Tick();
                apex = Mathf.Max(apex, actor.transform.position.y);
            }
            return apex;
        }

        [Test]
        public void WorldApproachStopsBeforeGapsAndRejectsAirborneOrDistantTargets()
        {
            Floor(width: 6).gameObject.AddComponent<BambooProbeSurface>();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            bool Reach(float x, float y = 0) =>
                BambooProbeCombatSession.TryApproachDestination(actor, new Vector2(x, y), 2, out float end) &&
                BambooProbeCombatSession.HasContinuousGroundSupport(physics, false, actor.Position.x, end, actor.Position.y);
            Assert.IsTrue(Reach(4));
            Assert.IsFalse(Reach(6));
            Assert.IsFalse(Reach(2, 3));
            Assert.IsFalse(Reach(15));
            Intent(actor, press: true, held: true);
            Tick(2);
            Assert.IsFalse(Reach(4));
        }

        [Test]
        public void DescendOnDeckKeepsBothActorsSupportedAfterReplay()
        {
            Floor();
            var deck = Floor(2, true);
            var first = Actor(new Vector2(-1, 2.05f));
            var second = Actor(new Vector2(1, 2.05f));
            first.BindNetworkSurfaces(new Collider2D[] { deck });
            Tick(10);
            first.SubmitIntent(0, false, false, false, true);
            Tick(2);
            var correction = first.CaptureMotor();
            Assert.That(correction.dropping, Is.Zero);
            first.RestoreMotor(correction);
            Tick(40);
            Assert.That(first.Position.y, Is.EqualTo(2).Within(.03f));
            Assert.That(second.Position.y, Is.EqualTo(2).Within(.03f));
            Assert.IsFalse(Physics2D.GetIgnoreCollision(first.GetComponent<BoxCollider2D>(), deck));
        }

        [Test]
        public void RewindBeforeLandingDoesNotUseFutureFloorContact()
        {
            var floor = Floor();
            var actor = Actor(new Vector2(0, .55f));
            actor.BindNetworkSurfaces(new Collider2D[] { floor });
            Tick(4);
            var falling = actor.CaptureMotor();
            Assert.IsFalse(falling.grounded);
            Intent(actor, press: true, held: true);
            Tick();
            var expected = actor.Position;
            Tick(60);
            Assert.IsTrue(actor.Grounded);

            actor.RestoreMotor(falling);
            Intent(actor, press: true, held: true);
            Tick();
            Assert.IsFalse(actor.Grounded);
            Assert.That(actor.Position.y, Is.EqualTo(expected.y).Within(.01f));
            Assert.That(actor.Velocity.y, Is.LessThan(0f));
        }

        [Test]
        public void NetworkBufferExpiresAfterTheSixthTickEvenAcrossARewind()
        {
            var floor = Floor();
            var actor = Actor(new Vector2(0, 3));
            actor.BindNetworkSurfaces(new Collider2D[] { floor });
            Intent(actor, press: true, held: true);
            Tick(4);
            var state = actor.CaptureMotor();
            actor.RestoreMotor(state);
            for (int i = 0; i < 2; i++)
            {
                Tick();
                state = actor.CaptureMotor();
                actor.RestoreMotor(state);
            }
            // Simulate the server's contact at the last valid input tick.
            state.position = Vector2.up * .015f;
            state.velocity = Vector2.zero;
            state.contact = 1;
            actor.RestoreMotor(state);
            Tick();
            Assert.That(actor.Velocity.y, Is.GreaterThan(9));
            state.bufferRemaining -= Dt;
            actor.RestoreMotor(state);
            Tick();
            Assert.That(actor.Velocity.y, Is.LessThan(.1f));
        }

        [Test]
        public void RewindToLandingKeepsBufferedJumpOnTheSameTick()
        {
            var floor = Floor(oneWay: true);
            var actor = Actor(new Vector2(0, .45f));
            actor.BindNetworkSurfaces(new Collider2D[] { floor });
            Tick(5);
            Intent(actor, press: true, held: true);
            Tick();
            for (int i = 0; i < 6 && actor.Velocity.y < -.1f; ++i) Tick();
            var landed = actor.CaptureMotor();
            Assert.That(landed.bufferRemaining, Is.GreaterThan(0f));
            Tick();
            var expected = actor.Velocity.y;
            Assert.That(expected, Is.GreaterThan(9f));
            Tick(5);

            actor.RestoreMotor(landed);
            Intent(actor, held: true);
            Tick();
            Assert.That(actor.Velocity.y, Is.EqualTo(expected).Within(.01f));
        }

        [TestCase(9)]
        [TestCase(10)]
        [TestCase(11)]
        [TestCase(12)]
        [TestCase(13)]
        [TestCase(14)]
        [TestCase(15)]
        [TestCase(16)]
        public void RewindDuringOneWayAscentPreservesJumpHeight(int rewind)
        {
            var floor = Floor();
            var bridge = Floor(2.25f, true);
            var actor = Actor(new Vector2(0, .05f));
            actor.BindNetworkSurfaces(new Collider2D[] { floor, bridge });
            Tick(10);
            void JumpStep(int tick)
            {
                Intent(actor, press: tick == 0 || tick == 12,
                    held: tick < 5 || tick >= 12 && tick < 24, release: tick == 5 || tick == 24);
                Tick();
            }
            for (int i = 0; i < rewind; i++) JumpStep(i);
            var state = actor.CaptureMotor();
            Assert.That(state.velocity.y, Is.GreaterThan(0));
            Assert.That(state.position.y, Is.LessThan(2.25f));
            for (int i = rewind; i < rewind + 15; i++) JumpStep(i);
            var expected = actor.Position;
            Assert.That(expected.y, Is.GreaterThan(2.25f));
            actor.RestoreMotor(state);
            for (int i = rewind; i < rewind + 15; i++) JumpStep(i);
            Assert.That(actor.Position.y, Is.EqualTo(expected.y).Within(.01f), "Restored from " + state.position);
            Tick(45);
            Assert.That(actor.Grounded, Is.True);
            Assert.That(actor.Position.y, Is.EqualTo(2.25f).Within(.03f));
        }

        [Test]
        public void RewindInsideBridgeDoesNotDisableAnotherActorsSupportOrSurviveReset()
        {
            var floor = Floor();
            var bridge = Floor(2.25f, true);
            var actor = Actor(new Vector2(-1, .05f));
            var other = Actor(new Vector2(1, 2.3f));
            actor.BindNetworkSurfaces(new Collider2D[] { floor, bridge });
            Tick(10);
            Intent(actor, press: true, held: true);
            Tick(11);
            var ascending = actor.CaptureMotor();
            Tick(18);
            actor.RestoreMotor(ascending);
            Intent(actor, held: true);
            Tick();
            Assert.That(actor.Position.y, Is.LessThan(2.25f));
            Assert.IsTrue(other.Grounded);

            actor.ResetProbe(new Vector2(-1, 2.4f));
            Tick(25);
            Assert.That(actor.Position.y, Is.EqualTo(2.25f).Within(.03f));
            Assert.That(other.Position.y, Is.EqualTo(2.25f).Within(.03f));
        }

        [Test]
        public void ReplayingFromMidJumpPreservesSecondBeat()
        {
            var floor = Floor();
            var actor = Actor(new Vector2(0, .05f));
            actor.BindNetworkSurfaces(new Collider2D[] { floor });
            Tick(10);
            Intent(actor, press: true, held: true, move: 1);
            Tick(6);
            var correction = actor.CaptureMotor();
            Tick(18);
            var expected = actor.Position;
            Assert.That(actor.AirJumpCount, Is.EqualTo(1));
            actor.RestoreMotor(correction);
            Intent(actor, held: true, move: 1);
            Tick(18);
            Assert.That(Vector2.Distance(expected, actor.Position), Is.LessThan(.01f));
        }

        [Test]
        public void ReplayingWaterSinkKeepsOtherActorOnSurface()
        {
            Floor(-.5f);
            var water = Object("Water", new Vector2(0, -.22f));
            var trigger = water.AddComponent<BoxCollider2D>();
            trigger.size = new Vector2(12, .44f);
            trigger.isTrigger = true;
            var surface = water.AddComponent<BambooProbeSurface>();
            typeof(BambooProbeSurface).GetField("water", System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance).SetValue(surface, true);
            var a = Actor(new Vector2(-1, .15f));
            var b = Actor(new Vector2(1, .15f));
            a.BindNetworkSurfaces(new Collider2D[] { trigger });
            Tick(8);
            Intent(a, sink: true);
            Intent(b, move: 1);
            Tick(2);
            var correction = a.CaptureMotor();
            Assert.IsTrue(correction.submerged);
            a.RestoreMotor(correction);
            Tick(15);
            Assert.IsTrue(a.Submerged);
            Assert.IsTrue(b.OnWaterSurface);
        }

        [Test]
        public void TapHoldAndMidAirSecondBeatScaleSmoothlyWithNoAutoRejump()
        {
            Floor();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            float tap = JumpApex(actor, 2);
            Assert.That(actor.JumpCount, Is.EqualTo(1));
            Assert.That(actor.AirJumpCount, Is.Zero);
            Assert.That(tap, Is.InRange(1.7f, 2.3f));
            Assert.That(actor.Grounded, Is.True);

            actor.ResetProbe(new Vector2(0, .05f));
            Tick(10);
            float hold = JumpApex(actor, 40);
            Assert.That(actor.AirJumpCount, Is.EqualTo(1));
            Assert.That(hold, Is.InRange(2.7f, 3.5f));
            Assert.That(hold, Is.GreaterThan(tap + 0.5f));

            actor.ResetProbe(new Vector2(0, .05f));
            Tick(10);
            float doubleTap = JumpApex(actor, 2, 12);
            Assert.That(actor.AirJumpCount, Is.EqualTo(1));
            Assert.That(doubleTap, Is.GreaterThan(tap + 0.5f));

            actor.ResetProbe(new Vector2(0, .05f));
            Tick(10);
            JumpApex(actor, 200);
            Tick(100);
            Assert.That(actor.JumpCount, Is.EqualTo(1), "Held Up must not restart after landing");

            Intent(actor, release: true);
            Tick();
            JumpApex(actor, 40);
            Assert.That(actor.JumpCount, Is.EqualTo(2), "Landing and releasing Up must rearm next jump");
        }

        [Test]
        public void GroundPlacementUsesOwnSceneAndTwoBeatJumpTriggersCleanly()
        {
            var floor = Floor(); floor.gameObject.AddComponent<BambooProbeSurface>();
            var actor = Actor(new Vector2(0, 5));
            Assert.That(actor.PlaceOnGround(new Vector2(0, 5)), Is.True);
            Assert.That(actor.Grounded, Is.True);
            Assert.That(actor.Position.y, Is.EqualTo(.005f).Within(.001f));
            Assert.That(actor.Velocity, Is.EqualTo(Vector2.zero));
            for (int i = 0; i < 3; i++) { Tick(); Assert.That(actor.Grounded, Is.True, "Placed support must survive contact warmup"); }
            Intent(actor, press: true, held: true);
            Tick();
            Assert.That(actor.AirJumpCount, Is.Zero);
            for (int i = 0; i < 30 && actor.AirJumpCount == 0; i++)
            {
                Intent(actor, held: true);
                Tick();
            }
            Assert.That(actor.JumpCount, Is.EqualTo(1));
            Assert.That(actor.AirJumpCount, Is.EqualTo(1));
        }

        [Test]
        public void RapidPressBurstCannotStackExtraJumpHeight()
        {
            Floor();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            float hold = JumpApex(actor, 40);
            actor.ResetProbe(new Vector2(0, .05f));
            Tick(10);
            float apex = 0;
            for (int i = 0; i < 75; i++)
            {
                if (i < 10) Intent(actor, press: i % 2 == 0, held: i % 2 == 0, release: i % 2 != 0);
                Tick();
                apex = Mathf.Max(apex, actor.transform.position.y);
            }
            Assert.That(actor.JumpCount, Is.EqualTo(1));
            Assert.That(actor.AirJumpCount, Is.LessThanOrEqualTo(1));
            Assert.That(apex, Is.LessThanOrEqualTo(hold + 0.3f));
        }

        [Test]
        public void LedgeSupportHoldsWhenStoppedOrReleasedWithoutCreeping()
        {
            Floor(width: 2);
            var actor = Actor(new Vector2(0, .05f));
            foreach (int direction in new[] { -1, 1 })
            {
                float x = direction * 1.12f;
                actor.ResetProbe(new Vector2(x, .05f));
                Tick(150);
                Assert.That(actor.Grounded, Is.True);
                Assert.That(actor.transform.position.y, Is.EqualTo(0).Within(.03f));
                Assert.That(actor.transform.position.x, Is.EqualTo(x).Within(.04f));

                actor.ResetProbe(new Vector2(0, .05f));
                Tick(10);
                Intent(actor, move: direction);
                Tick(12);
                Intent(actor);
                Tick(100);
                Assert.That(actor.Grounded, Is.True);
                Assert.That(actor.transform.position.y, Is.EqualTo(0).Within(.03f));
                Assert.That(Mathf.Abs(actor.transform.position.x), Is.InRange(1, 1.15f));
            }
        }

        [TestCase(.025f)]
        [TestCase(.08f)]
        [TestCase(.19f)]
        public void MissingOneWayByAFewPixelsMatchesFreeFall(float gap)
        {
            Floor();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            var path = new List<float>();
            void Jump(bool compare)
            {
                for (int i = 0; i < 52; i++)
                {
                    Intent(actor, press: i == 0, held: i < 18, release: i == 18);
                    Tick();
                    if (compare) Assert.That(actor.Position.y, Is.EqualTo(path[i]).Within(.012f), "tick " + i);
                    else path.Add(actor.Position.y);
                }
            }
            Jump(false);
            Floor(Mathf.Max(path.ToArray()) + gap, true);
            actor.ResetProbe(new Vector2(0, .05f));
            Tick(10);
            Jump(true);
        }

        [Test]
        public void JumpBelowOneWayTopCannotBecomeGroundedOrRearmInAir()
        {
            Floor();
            Floor(2.2f, true);
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            Intent(actor, press: true, held: true);
            Tick(18);
            Intent(actor, release: true);
            Tick(8);
            Assert.That(actor.AirJumpCount, Is.EqualTo(1), "Beat 2 consumed before upper pass-through");
            for (int i = 0; i < 6; i++)
            {
                Tick();
                Assert.That(actor.Grounded, Is.False, "Feet below upper top at " + actor.Position);
            }
            Intent(actor, press: true, held: true);
            Tick();
            Assert.That(actor.JumpCount, Is.EqualTo(1), "Upper pass-through contact must not rearm ground jump");
            Assert.That(actor.AirJumpCount, Is.EqualTo(1), "Upper pass-through contact must not rearm beat 2");
            Assert.That(actor.Velocity.y, Is.LessThan(0));
        }

        [Test]
        public void OneWayAllowsJumpFromBelowAndHoldsUntilWalkingOffTheEdge()
        {
            Floor();
            var highDeck = Floor(2.2f, true);
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            JumpApex(actor, 40);
            Assert.That(actor.transform.position.y, Is.EqualTo(2.2f).Within(.03f));

            highDeck.enabled = false;
            var upper = Floor(1.5f, true);
            upper.size = new Vector2(3, upper.size.y);
            actor.ResetProbe(new Vector2(0, .05f));
            Tick(10);
            JumpApex(actor, 2);
            Tick(35);
            Assert.That(actor.Grounded, Is.True);
            Assert.That(actor.Position.y, Is.EqualTo(1.5f).Within(.03f));
            Intent(actor, move: 1);
            Tick(30);
            Intent(actor);
            Tick(35);
            Assert.That(actor.Position.y, Is.EqualTo(0).Within(.03f));
        }

        [Test]
        public void CoyoteAndLandingBufferTriggerJumpCleanly()
        {
            var floor = Floor();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            floor.enabled = false;
            Tick(2);
            Intent(actor, press: true, held: true);
            Tick();
            Assert.That(actor.JumpCount, Is.EqualTo(1));
            floor.enabled = true;
            actor.ResetProbe(new Vector2(0, .4f));
            actor.GetComponent<Rigidbody2D>().linearVelocity = Vector2.down * 5;
            Intent(actor, press: true, held: true);
            Tick(6);
            Assert.That(actor.JumpCount, Is.EqualTo(1), "Buffered edge should start once at landing");
        }

        [Test]
        public void AirSteeringReversesCleanlyAndGlidesGentlyOnRelease()
        {
            var actor = Actor(new Vector2(0, 10));
            Intent(actor, move: 1);
            Tick(4);
            Assert.That(actor.Velocity.x, Is.EqualTo(4.5f).Within(.01f));
            Intent(actor, move: -1);
            Tick(6);
            Assert.That(actor.Velocity.x, Is.EqualTo(-4.5f).Within(.01f));
            Intent(actor);
            Tick(2);
            Assert.That(Mathf.Abs(actor.Velocity.x), Is.InRange(2.0f, 3.2f));
            Tick(6);
            Assert.That(actor.Velocity.x, Is.Zero.Within(.01f));
        }

        [Test]
        public void ApexHangSoftensGravityAndFallIsSnappierThanAscent()
        {
            Floor();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            Intent(actor, press: true, held: true);
            Tick();
            Intent(actor, held: true);
            float highAscentBefore = actor.Velocity.y;
            actor.Step(Dt);
            float ascentGravity = highAscentBefore - actor.Velocity.y;

            var body = actor.GetComponent<Rigidbody2D>();
            body.linearVelocity = new Vector2(0, 1.0f);
            actor.Step(Dt);
            float apexGravity = 1.0f - actor.Velocity.y;

            body.linearVelocity = new Vector2(0, -4.0f);
            actor.Step(Dt);
            float fallGravity = -4.0f - actor.Velocity.y;

            Assert.That(apexGravity, Is.LessThan(ascentGravity));
            Assert.That(fallGravity, Is.GreaterThan(ascentGravity));
        }

        [Test, Category("Water")]
        public void WaterSurfaceWalksOnTriggerSinksAfterGraceMovesUnderwaterAndRearmsOnlyOnJumpOut()
        {
            Floor(-0.5f);
            var waterGo = Object("WaterZone", new Vector2(0, -0.22f));
            var waterCol = waterGo.AddComponent<BoxCollider2D>();
            waterCol.size = new Vector2(12f, 0.44f);
            waterCol.isTrigger = true; // top surface at y = 0.0f
            var surface = waterGo.AddComponent<BambooProbeSurface>();
            typeof(BambooProbeSurface).GetField("water", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.SetValue(surface, true);

            var actor = Actor(new Vector2(0, .15f));
            Tick(8);
            Assert.That(actor.Grounded, Is.True);
            Assert.That(actor.OnWaterSurface, Is.True, "Should stand/skim on water trigger surface");
            Assert.That(actor.Position.y, Is.InRange(-0.11f, -0.02f), "Boots should kiss/dip slightly into waves without sinking too deep.");

            // Walking along water surface keeps full run speed (no slowdown on top of water)
            Intent(actor, move: 1);
            Tick(35);
            Assert.That(actor.OnWaterSurface, Is.True);
            Assert.That(actor.Velocity.x, Is.GreaterThanOrEqualTo(4.0f), "Running on water surface must not slow down.");
            Intent(actor, move: 0);

            // Stopping longer than 0.18s sinks promptly like NSO and reaches riverbed rapidly
            Tick(14);
            Assert.That(actor.OnWaterSurface, Is.False);
            Assert.That(actor.Submerged, Is.True);
            Tick(18);
            Assert.That(actor.Grounded, Is.True, "Should land rapidly on riverbed floor underwater");
            Assert.That(actor.Position.y, Is.LessThan(-0.35f));

            // Walking underwater keeps Submerged and does not pop back onto surface
            Intent(actor, move: -1);
            Tick(10);
            Assert.That(actor.Submerged, Is.True);
            Assert.That(actor.OnWaterSurface, Is.False);
            Intent(actor, move: 0);

            // Jumping clear above water surface re-arms surface walk when coming back down
            Intent(actor, press: true, held: true);
            for (int i = 0; i < 70; i++)
            {
                Intent(actor, held: i < 20);
                Tick();
                if (i > 12 && actor.OnWaterSurface) break;
            }
            Assert.That(actor.OnWaterSurface, Is.True, "Jumping clear above water re-arms water-surface walking");

            // Voluntary Down/S key sinks immediately
            Intent(actor, sink: true);
            Tick(2);
            Assert.That(actor.OnWaterSurface, Is.False);
            Assert.That(actor.Submerged, Is.True);
        }

        [Test]
        public void RunStopsAtWallAndPreservesFacingAfterRelease()
        {
            Floor();
            var wall = Object("Wall", new Vector2(3, 2)).AddComponent<BoxCollider2D>();
            wall.size = new Vector2(.5f, 4);
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            Intent(actor, move: 1);
            Tick(80);
            Assert.That(actor.transform.position.x, Is.InRange(2.3f, 2.44f));
            Intent(actor, move: -1);
            Tick(12);
            Intent(actor);
            Tick(15);
            Assert.That(actor.Velocity.x, Is.EqualTo(0).Within(.001f));
            Assert.That(actor.Facing, Is.EqualTo(-1));
        }

        [Test]
        public void ReferenceWallBlocksOutsideApproachButAllowsLeavingInterior()
        {
            Floor();
            var wall = Object("NSO_LeftFace", new Vector2(3, 1.5f));
            var collider = wall.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(.03125f, 3);
            collider.usedByEffector = true;
            var effector = wall.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 179;
            effector.rotationalOffset = 90;
            var actor = Actor(new Vector2(1, .05f));
            Tick(10);
            Intent(actor, move: 1);
            Tick(50);
            Assert.That(actor.transform.position.x, Is.LessThan(2.7f));
            actor.ResetProbe(new Vector2(4, .05f));
            Tick(10);
            Intent(actor, move: -1);
            Tick(50);
            Assert.That(actor.transform.position.x, Is.LessThan(2.7f));
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            actors.Clear();
            yield return SceneManager.UnloadSceneAsync(scene);
            UnityEngine.Object.Destroy(noFriction);
        }
    }
}
