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

        private void Intent(BambooProbeMotor actor, bool press = false, bool held = false, bool release = false, bool drop = false, float move = 0)
            => actor.SubmitIntent(move, press, held, release, drop);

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
        public void TapAndBriefHoldHaveSameApexAndNoAutoJump()
        {
            Floor();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            float tap = JumpApex(actor, 2);
            Assert.That(actor.JumpCount, Is.EqualTo(1));
            Assert.That(actor.ExtensionCount, Is.Zero);
            Assert.That(actor.Grounded, Is.True);
            actor.ResetProbe(new Vector2(0, .05f));
            Tick(10);
            float shortHold = JumpApex(actor, 7);
            Assert.That(shortHold, Is.EqualTo(tap).Within(.01f));
            Assert.That(shortHold, Is.InRange(1.8f, 2.2f));
            Assert.That(actor.ExtensionCount, Is.Zero);
            actor.ResetProbe(new Vector2(0, .05f));
            Tick(10);
            JumpApex(actor, 200);
            Tick(100);
            Assert.That(actor.JumpCount, Is.EqualTo(1), "Held Up must not restart after landing");
        }

        [Test] public void GroundPlacementUsesOwnSceneAndTwoStageBoostRampsWithoutExtraLaunch()
        {
            var floor = Floor(); floor.gameObject.AddComponent<BambooProbeSurface>();
            var actor = Actor(new Vector2(0, 5));
            Assert.That(actor.PlaceOnGround(new Vector2(0, 5)), Is.True);
            Assert.That(actor.Grounded, Is.True);
            Assert.That(actor.Position.y, Is.EqualTo(.005f).Within(.001f));
            Assert.That(actor.Velocity, Is.EqualTo(Vector2.zero));
            for (int i = 0; i < 3; i++) { Tick(); Assert.That(actor.Grounded, Is.True, "Placed support must survive contact warmup"); }
            Intent(actor, press: true, held: true); Tick(10);
            Assert.That(actor.ExtensionCount, Is.Zero);
            float before = actor.Velocity.y;
            Tick();
            Assert.That(actor.ExtensionCount, Is.EqualTo(1));
            Assert.That(actor.Velocity.y - before, Is.InRange(0, 1.5f), "No full velocity kick at Stage2 start");
            Tick(3); Assert.That(actor.JumpCount, Is.EqualTo(1));
            Assert.That(actor.ExtensionCount, Is.EqualTo(1));
        }

        [Test]
        public void HoldAndRelaxedSecondPressShareOneExtension()
        {
            Floor();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            float hold = JumpApex(actor, 200);
            Assert.That(actor.ExtensionCount, Is.EqualTo(1));
            Assert.That(hold, Is.InRange(2.8f, 3.5f));
            actor.ResetProbe(new Vector2(0, .05f));
            Tick(10);
            float second = JumpApex(actor, 2, 16);
            Assert.That(actor.ExtensionCount, Is.EqualTo(1));
            Assert.That(second, Is.EqualTo(hold).Within(.2f));
        }

        [Test]
        public void EarlySecondPressAndHoldAddTheSameModestJumpHeight()
        {
            Floor();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            float hold = JumpApex(actor, 200);
            foreach (int secondPress in new[] { 2, 5, 8, 12, 16 })
            {
                actor.ResetProbe(new Vector2(0, .05f));
                Tick(10);
                float apex = JumpApex(actor, 1, secondPress);
                TestContext.WriteLine("Hold apex " + hold + ", second press tick " + secondPress + " apex " + apex);
                Assert.That(actor.JumpCount, Is.EqualTo(1));
                Assert.That(actor.ExtensionCount, Is.EqualTo(1));
                Assert.That(apex, Is.EqualTo(hold).Within(.1f), "Second press tick " + secondPress);
            }
        }

        [Test]
        public void RapidPressBurstCannotStackExtraJumpHeight()
        {
            Floor();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            float apex = 0;
            for (int i = 0; i < 75; i++)
            {
                if (i < 10) Intent(actor, press: i % 2 == 0, held: i % 2 == 0, release: i % 2 != 0);
                Tick();
                apex = Mathf.Max(apex, actor.transform.position.y);
            }
            Assert.That(actor.JumpCount, Is.EqualTo(1));
            Assert.That(actor.ExtensionCount, Is.EqualTo(1));
            Assert.That(apex, Is.InRange(2.8f, 3.5f));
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
        public void HoldThenSecondPressCannotBoostAgain()
        {
            Floor();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            Intent(actor, press: true, held: true);
            Tick(19);
            Assert.That(actor.ExtensionCount, Is.EqualTo(1));
            Intent(actor, release: true);
            Tick();
            float before = actor.Velocity.y;
            Intent(actor, press: true, held: true);
            Tick();
            Assert.That(actor.Velocity.y, Is.LessThan(before));
            Assert.That(actor.ExtensionCount, Is.EqualTo(1));
        }

        [TestCase(20)]
        [TestCase(30)]
        public void NearApexOrFallingPressCannotExtend(int tick)
        {
            Floor();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            JumpApex(actor, 2, tick);
            Assert.That(actor.JumpCount, Is.EqualTo(1));
            Assert.That(actor.ExtensionCount, Is.Zero);
        }

        [Test]
        public void ClosedWindowStaysClosedAfterExternalUpwardVelocity()
        {
            Floor();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            Intent(actor, press: true, held: true);
            Tick(2);
            Intent(actor, release: true);
            Tick(20);
            Assert.That(actor.ExtensionWindowOpen, Is.False);
            actor.GetComponent<Rigidbody2D>().linearVelocity = Vector2.up * 4;
            Intent(actor, press: true, held: true);
            Tick();
            Assert.That(actor.ExtensionCount, Is.Zero);
            Assert.That(actor.Velocity.y, Is.LessThan(4));
        }

        [Test]
        public void LandingRearmsNextJumpButFocusCancelClosesCurrentExtension()
        {
            Floor();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            JumpApex(actor, 200);
            Assert.That(actor.Grounded, Is.True);
            Intent(actor, release: true);
            Tick();
            JumpApex(actor, 200);
            Assert.That(actor.JumpCount, Is.EqualTo(2));
            Assert.That(actor.ExtensionCount, Is.EqualTo(2));
            Intent(actor, release: true);
            Tick();
            Intent(actor, press: true, held: true);
            Tick(5);
            actor.ClearInput();
            Intent(actor, press: true, held: true);
            Tick(15);
            Assert.That(actor.ExtensionCount, Is.EqualTo(2));
        }

        [Test]
        public void CeilingClosesExtension()
        {
            Floor();
            Floor(2.2f).transform.position += Vector3.up * .2f;
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            Intent(actor, press: true, held: true);
            Tick(20);
            Assert.That(actor.ExtensionCount, Is.Zero);
            Assert.That(actor.ExtensionWindowOpen, Is.False);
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
        public void PassingUpThroughOneWayDoesNotCloseExtension()
        {
            Floor();
            Floor(2.2f, true);
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            JumpApex(actor, 200);
            Assert.That(actor.ExtensionCount, Is.EqualTo(1));
            Assert.That(actor.transform.position.y, Is.EqualTo(2.2f).Within(.03f));
        }

        [Test]
        public void ReferenceNaturalTopAllowsUpwardJumpButNotDrop()
        {
            var platform = Floor(3, true);
            platform.gameObject.AddComponent<BambooProbeSurface>();
            var actor = Actor(new Vector2(0, 3.05f));
            Tick(10);
            Intent(actor, drop: true);
            Tick(10);
            Assert.That(actor.transform.position.y, Is.EqualTo(3).Within(.03f));
            Assert.That(actor.IgnoredSupport, Is.Null);
            Intent(actor, press: true, held: true, drop: true);
            Tick();
            Assert.That(actor.JumpCount, Is.EqualTo(1));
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
        public void CoyoteAndLandingBufferStartOnlyStageOne()
        {
            var floor = Floor();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            floor.enabled = false;
            Tick(2);
            Intent(actor, press: true, held: true);
            Tick();
            Assert.That(actor.JumpCount, Is.EqualTo(1));
            Assert.That(actor.ExtensionCount, Is.Zero);
            floor.enabled = true;
            actor.ResetProbe(new Vector2(0, .4f));
            actor.GetComponent<Rigidbody2D>().linearVelocity = Vector2.down * 5;
            Intent(actor, press: true, held: true);
            Tick(6);
            Assert.That(actor.JumpCount, Is.EqualTo(1), "Buffered edge should start once at landing");
            Assert.That(actor.ExtensionCount, Is.Zero, "Hold clock starts at accepted launch");
        }

        [Test]
        public void DropOnSolidDoesNotBlockJump()
        {
            Floor();
            var actor = Actor(new Vector2(0, .05f));
            Tick(10);
            Intent(actor, press: true, held: true, drop: true);
            Tick();
            Assert.That(actor.JumpCount, Is.EqualTo(1));
            Assert.That(actor.IgnoredSupport, Is.Null);
        }

        [Test]
        public void DropWinsOnOneWayAndOnlyIgnoresCurrentActorSupportPair()
        {
            var upper = Floor(3, true);
            var lower = Floor(0, true);
            Floor(-2);
            var actor = Actor(new Vector2(-1, 3.05f));
            var other = Actor(new Vector2(1, 3.05f));
            Tick(10);
            Assert.That(actor.Grounded, Is.True);
            Intent(actor, press: true, held: true, drop: true);
            Tick();
            Assert.That(actor.JumpCount, Is.Zero);
            Assert.That(actor.IgnoredSupport, Is.EqualTo(upper));
            Assert.That(Physics2D.GetIgnoreCollision(other.GetComponent<Collider2D>(), upper), Is.False);
            Tick(70);
            Assert.That(actor.transform.position.y, Is.EqualTo(0).Within(.03f), "One edge must not drop through the next platform");
            Assert.That(other.transform.position.y, Is.EqualTo(3).Within(.03f));
            Assert.That(actor.IgnoredSupport, Is.Null);
            Assert.That(Physics2D.GetIgnoreCollision(actor.GetComponent<Collider2D>(), upper), Is.False);
            Assert.That(Physics2D.GetIgnoreCollision(actor.GetComponent<Collider2D>(), lower), Is.False);
        }

        [Test]
        public void ResetAndDisableRestoreIgnoredCollision()
        {
            var platform = Floor(3, true);
            var actor = Actor(new Vector2(0, 3.05f));
            Tick(10);
            Intent(actor, drop: true);
            Tick();
            Assert.That(actor.IgnoredSupport, Is.Not.Null);
            actor.ResetProbe(new Vector2(0, 3.05f));
            Assert.That(Physics2D.GetIgnoreCollision(actor.GetComponent<Collider2D>(), platform), Is.False);
            Tick(10);
            Intent(actor, drop: true);
            Tick();
            actor.gameObject.SetActive(false);
            Assert.That(Physics2D.GetIgnoreCollision(actor.GetComponent<Collider2D>(), platform), Is.False);
        }

        [Test]
        public void AirSteeringReversesPromptlyAndReleaseDoesNotGlide()
        {
            var actor = Actor(new Vector2(0, 10));
            Intent(actor, move: 1);
            Tick(4);
            Assert.That(actor.Velocity.x, Is.EqualTo(4.5f).Within(.01f));
            Intent(actor, move: -1);
            Tick(4);
            Assert.That(actor.Velocity.x, Is.EqualTo(-4.5f).Within(.01f));
            Intent(actor);
            float releaseX = actor.transform.position.x;
            Tick(2);
            Assert.That(actor.Velocity.x, Is.Zero.Within(.01f));
            Assert.That(Mathf.Abs(actor.transform.position.x - releaseX), Is.LessThan(.05f));
        }

        [Test]
        public void GravityIsContinuousAcrossJumpApex()
        {
            var actor = Actor(new Vector2(0, 10));
            var body = actor.GetComponent<Rigidbody2D>();
            body.linearVelocity = new Vector2(0, .2f);
            actor.Step(Dt);
            float ascentGravity = .2f - actor.Velocity.y;
            body.linearVelocity = new Vector2(0, -.2f);
            actor.Step(Dt);
            Assert.That(-.2f - actor.Velocity.y, Is.EqualTo(ascentGravity).Within(.001f));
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
