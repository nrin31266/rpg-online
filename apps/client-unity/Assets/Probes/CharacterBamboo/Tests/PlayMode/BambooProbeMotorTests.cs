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
        public void TapAndFullHoldScaleSmoothlyWithNoAutoRejump()
        {
            Floor();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            float tap = JumpApex(actor, 2);
            Assert.That(actor.JumpCount, Is.EqualTo(1));
            Assert.That(tap, Is.InRange(1.8f, 2.5f));
            Assert.That(actor.Grounded, Is.True);

            actor.ResetProbe(new Vector2(0, .05f));
            Tick(10);
            float hold = JumpApex(actor, 40);
            Assert.That(hold, Is.InRange(2.8f, 3.4f));
            Assert.That(hold, Is.GreaterThan(tap + 0.45f));

            actor.ResetProbe(new Vector2(0, .05f));
            Tick(10);
            JumpApex(actor, 200);
            Tick(100);
            Assert.That(actor.JumpCount, Is.EqualTo(1), "Held Up must not restart after landing");
        }

        [Test]
        public void GroundPlacementUsesOwnSceneAndAscentDeceleratesSmoothlyWithoutSecondKick()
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
            float prevY = actor.Velocity.y;
            for (int i = 0; i < 20; i++)
            {
                Intent(actor, held: true);
                Tick();
                Assert.That(actor.Velocity.y, Is.LessThan(prevY), "Ascent must slow smoothly without mid-air velocity spikes");
                prevY = actor.Velocity.y;
                if (prevY <= 0f) break;
            }
            Assert.That(actor.JumpCount, Is.EqualTo(1));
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
            Assert.That(apex, Is.LessThanOrEqualTo(hold + 0.05f));
        }

        [TestCase(-1.12f)]
        [TestCase(1.12f)]
        public void StoppingWithFootOverLedgeDoesNotCreepDown(float x)
        {
            Floor(width: 2);
            var actor = Actor(new Vector2(x, .05f));
            Tick(150);
            Assert.That(actor.Grounded, Is.True);
            Assert.That(actor.transform.position.y, Is.EqualTo(0).Within(.03f));
            Assert.That(actor.transform.position.x, Is.EqualTo(x).Within(.04f));
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void RunningThenReleasingAtLedgeKeepsFlatFootSupport(int direction)
        {
            Floor(width: 2);
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            Intent(actor, move: direction);
            Tick(12);
            Intent(actor);
            Tick(100);
            Assert.That(actor.Grounded, Is.True);
            Assert.That(actor.transform.position.y, Is.EqualTo(0).Within(.03f));
            Assert.That(Mathf.Abs(actor.transform.position.x), Is.InRange(1, 1.15f));
        }

        [Test]
        public void LandingRearmsNextJump()
        {
            Floor();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            JumpApex(actor, 40);
            Assert.That(actor.Grounded, Is.True);
            Intent(actor, release: true);
            Tick();
            JumpApex(actor, 40);
            Assert.That(actor.JumpCount, Is.EqualTo(2));
        }

        [Test]
        public void JumpBelowOneWayTopCannotBecomeGroundedOrRearmInAir()
        {
            Floor();
            Floor(2.2f, true);
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            Intent(actor, press: true, held: true);
            Tick(2);
            Intent(actor, release: true);
            Tick(18);
            for (int i = 0; i < 10; i++)
            {
                Tick();
                Assert.That(actor.Grounded, Is.False, "Feet below upper top at " + actor.Position);
            }
            Intent(actor, press: true, held: true);
            Tick();
            Assert.That(actor.JumpCount, Is.EqualTo(1), "Upper pass-through contact must not rearm jump");
            Assert.That(actor.Velocity.y, Is.LessThan(0));
        }

        [Test]
        public void PassingUpThroughOneWayReachesUpperDeck()
        {
            Floor();
            Floor(2.2f, true);
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            JumpApex(actor, 40);
            Assert.That(actor.transform.position.y, Is.EqualTo(2.2f).Within(.03f));
        }

        [Test]
        public void OneWayAllowsJumpFromBelowAndHoldsUntilWalkingOffTheEdge()
        {
            Floor();
            var upper = Floor(1.5f, true);
            upper.size = new Vector2(3, upper.size.y);
            var actor = Actor(new Vector2(0, .05f));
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
        public void DebugRunSpeedDoesNotChangeJumpHeight()
        {
            Floor();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            float baseline = JumpApex(actor, 2);
            actor.ResetProbe(new Vector2(0, .05f));
            actor.DebugRunSpeed = 3;
            Tick(10);
            Assert.That(JumpApex(actor, 2), Is.EqualTo(baseline).Within(.01f));
            Intent(actor, move: 1);
            Tick(25);
            Assert.That(actor.Velocity.x, Is.EqualTo(13.5f).Within(.01f));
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

        [Test]
        public void WaterSurfaceHoldsBeforeSinkAndDownKeySinksImmediately()
        {
            Floor(-1.5f);
            var waterGo = Object("Water", new Vector2(0, 0f));
            var waterCol = waterGo.AddComponent<BoxCollider2D>();
            waterCol.size = new Vector2(12f, 0.2f);
            var surface = waterGo.AddComponent<BambooProbeSurface>();
            typeof(BambooProbeSurface).GetField("water", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.SetValue(surface, true);

            var actor = Actor(new Vector2(0, .2f));
            Tick(10);
            Assert.That(actor.Grounded, Is.True, "Water surface holds up to 0.40s grace");
            Tick(18);
            Assert.That(actor.Grounded, Is.False, "Standing still >= 0.40s sinks through water plane");
            Assert.That(actor.Submerged, Is.True);

            actor.ResetProbe(new Vector2(0, .2f));
            Tick(10);
            Assert.That(actor.Grounded, Is.True);
            Intent(actor, sink: true);
            Tick(2);
            Assert.That(actor.Grounded, Is.False, "Holding Down/S sinks immediately on water");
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
