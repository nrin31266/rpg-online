#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using HuyenLo.Probes;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HuyenLo.ProbeTests
{
    public sealed class BambooProbeCombatTests
    {
        private InputSettings.BackgroundBehavior originalInputBackground;
        private bool originalBackground;
        private BambooProbeCombatSession session;
        private BambooProbeMotor motor;
        private BambooProbeVisual visual;
        private Random.State random;
        private Keyboard keyboard;
        [UnitySetUp] public IEnumerator SetUp()
        {
            originalInputBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            originalBackground = Application.runInBackground; Application.runInBackground = true;
            random = Random.state; Random.InitState(1);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Probes/CharacterBamboo/CharacterMajoCombat.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null; // Let the room's Start/arrival finish before placing the test actor.
            session = Object.FindAnyObjectByType<BambooProbeCombatSession>();
            session.enabled = false; session.AIEnabled = false;
            motor = session.GetComponent<BambooProbeMotor>(); visual = session.GetComponent<BambooProbeVisual>();
            session.GetComponent<BambooProbeInput>().enabled = false;
            session.GetComponent<BambooProbeInput>().SendMessage("OnApplicationFocus", true);
            motor.ResetProbe(session.Mobs[0].home + new Vector2(-1, .03f));
            session.ResetCombat();
            for (int i = 0; i < 8; i++) yield return new WaitForFixedUpdate();
        }
        [TearDown] public void TearDown()
        {
            Random.state = random;
            InputSystem.settings.backgroundBehavior = originalInputBackground;
            Application.runInBackground = originalBackground;
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
        }
        private void Advance(float seconds) { for (int i = 0; i < Mathf.CeilToInt(seconds / .02f); i++) session.Step(.02f); }

        [Test] public void PassiveAcquisitionNeedsHomeFloorButHostileHitWakesRangedAndCadenceIsThreeSeconds()
        {
            session.AIEnabled = true; var m = session.Mobs[0];
            motor.GetComponent<Rigidbody2D>().position = m.home + new Vector2(3, .01f);
            Advance(6); Assert.That(m.engaged, Is.False); Assert.That(session.PlayerHP, Is.EqualTo(250));
            motor.GetComponent<Rigidbody2D>().position = m.home + new Vector2(0, 1.5f);
            Advance(4); Assert.That(m.engaged, Is.False);
            session.HurtMob(0, 1); Advance(.02f);
            Assert.That(m.engaged, Is.True); Assert.That(m.ranged, Is.True);
            Assert.That(m.state, Is.EqualTo(BambooProbeCombatSession.MobState.Attack));
            Assert.That(m.nextAttack - m.actionAt, Is.EqualTo(3).Within(.001f));
            session.ResetCombat();
            motor.GetComponent<Rigidbody2D>().position = m.home + new Vector2(.5f, .01f);
            Advance(.02f); Assert.That(m.engaged, Is.True);
        }

        [Test] public void BothGroundMobVisualsPreferAReachableMeleeApproachAndRearMobsCanStillAttack()
        {
            session.AIEnabled=true;
            foreach(string group in new[]{"SoloWolf","HangingBandit"})
            {
                session.ResetCombat(); var m=session.Mobs.Single(mob=>mob.spawnGroup==group);
                float x=group=="SoloWolf"?m.home.x+2.5f:m.walkX.y-.05f;
                m.position.x=m.walkX.x+.05f;
                motor.GetComponent<Rigidbody2D>().position=new Vector2(x,m.home.y+.005f);
                m.engaged=true; m.nextAttack=session.Clock;
                float previous=m.position.x; Advance(.02f);
                Assert.That(m.state, Is.EqualTo(BambooProbeCombatSession.MobState.Chase), group);
                Assert.That(m.position.x, Is.GreaterThan(previous));
                for(int i=0;i<200&&m.state!=BambooProbeCombatSession.MobState.Attack;i++)Advance(.02f);
                Assert.That(m.state, Is.EqualTo(BambooProbeCombatSession.MobState.Attack)); Assert.That(m.ranged, Is.False);
            }
            session.ResetCombat();
            var rear=session.Mobs.First(mob=>mob.spawnGroup=="Pair"); var front=session.Mobs.Last(mob=>mob.spawnGroup=="Pair");
            rear.position.x=35; front.position.x=36.1f;
            motor.GetComponent<Rigidbody2D>().position=new Vector2(39, rear.home.y+.005f);
            rear.engaged=true; rear.nextAttack=session.Clock; front.nextAttack=session.Clock+10;
            Advance(.02f);
            Assert.That(rear.state, Is.EqualTo(BambooProbeCombatSession.MobState.Attack)); Assert.That(rear.ranged, Is.True);
        }

        [Test] public void IndividualHomePatrolAndAnimationDoNotMarchAsOneGroup()
        {
            session.AIEnabled = true; motor.GetComponent<Rigidbody2D>().position = new Vector2(2.5f, 3.01f);
            var group = session.Mobs.Where(m => m.spawnGroup == "Four").ToArray();
            Assert.That(group.Length, Is.EqualTo(4));
            foreach(var m in group) Assert.That(m.patrolRestUntil-session.Clock, Is.InRange(1.2f,2f));
            Assert.That(group.Select(m => m.animationOffset).Distinct().Count(), Is.EqualTo(4));
            for (int i = 0; i < 800; i++)
            {
                Advance(.02f);
                foreach (var m in group)
                {
                    Assert.That(Mathf.Abs(m.patrolTarget - m.home.x), Is.LessThanOrEqualTo(1.5f));
                    Assert.That(Mathf.Abs(m.position.x - m.home.x), Is.LessThanOrEqualTo(1.5f));
                    Assert.That(m.position.y, Is.EqualTo(m.home.y));
                }
            }
        }

        [Test] public void HomingFlightUsesSourceAccelerationDistanceAndBoundedLifetime()
        {
            var near = new BambooProbeCombatSession.HomingFlight();
            var far = new BambooProbeCombatSession.HomingFlight();
            near.Start(Vector2.zero, new Vector2(2,0)); far.Start(Vector2.zero,new Vector2(5,0));
            int nearTicks=0,farTicks=0;
            while(near.Active && nearTicks<40) { near.Step(1f/30,new Vector2(2,0)); nearTicks++; }
            while(far.Active && farTicks<40) { far.Step(1f/30,new Vector2(5,0)); farTicks++; }
            Assert.That(near.Active || far.Active,Is.False);
            Assert.That(nearTicks,Is.EqualTo(18)); Assert.That(farTicks,Is.EqualTo(14));
            // Source steering can loop at short range; arrival is not a monotonic distance/speed ratio.
            var whole=new BambooProbeCombatSession.HomingFlight(); var split=new BambooProbeCombatSession.HomingFlight();
            whole.Start(Vector2.zero,Vector2.right*5); split.Start(Vector2.zero,Vector2.right*5);
            whole.Step(.2f,Vector2.right*5);
            for(int i=0;i<10;i++) split.Step(.02f,Vector2.right*5);
            Assert.That(split.Position,Is.EqualTo(whole.Position));
            Assert.That(split.Position,Is.EqualTo(new Vector2(42f/32,4f/32)),"Native source checkpoint after six ticks");
            Assert.That(split.TrailCount,Is.EqualTo(7));
            var runaway=new BambooProbeCombatSession.HomingFlight(); runaway.Start(Vector2.zero,Vector2.right*5);
            for(int i=0;i<32;i++) runaway.Step(1f/30,runaway.Position+Vector2.right*100);
            Assert.That(runaway.Active,Is.False,"Source counter bounds a permanently fleeing target");
        }

        [Test] public void RecoilDoesNotPauseOrRestartAnAcceptedHomingFlight()
        {
            session.AIEnabled=true; var m=session.Mobs[0];
            motor.GetComponent<Rigidbody2D>().position=m.home+new Vector2(3.5f,1.5f);
            session.HurtMob(0,1); m.nextAttack=session.Clock; Advance(.16f);
            float at=m.actionAt; var flight=m.flight;
            session.HurtMob(0,1); Advance(.12f);
            var expected=new BambooProbeCombatSession.HomingFlight();
            expected.Start(m.origin+new Vector2(m.attackFacing*65f/96,57f/96),session.PlayerCenter);
            expected.Step(session.Clock-at-.04f,session.PlayerCenter);
            Assert.That(m.actionAt,Is.EqualTo(at)); Assert.That(m.flight,Is.SameAs(flight));
            Assert.That(m.flight.Position,Is.EqualTo(expected.Position));
        }

        [Test] public void ProjectileRetargetsThenResolvesOnlyOnceAndRechecksWallsAtArrival()
        {
            session.AIEnabled=true; var m=session.Mobs[0];
            motor.GetComponent<Rigidbody2D>().position=m.home+new Vector2(3.5f,1.5f);
            session.HurtMob(0,1); m.nextAttack=session.Clock;
            Advance(.16f); var before=m.flight.Position;
            motor.GetComponent<Rigidbody2D>().position+=Vector2.right*.3f;
            Advance(.04f); Assert.That(m.flight.Position,Is.Not.EqualTo(before));
            var wall=new GameObject("ArrivalWall");
            wall.transform.position=m.home+new Vector2(1.5f,1.5f);
            wall.AddComponent<BoxCollider2D>().size=new Vector2(.1f,4);
            wall.AddComponent<BambooProbeSurface>(); Physics2D.SyncTransforms();
            try
            {
                for(int i=0;i<60 && !m.resolved;i++) Advance(.02f);
                Assert.That(m.resolved,Is.True); Assert.That(session.PlayerDamageAt,Is.EqualTo(-100));
                Assert.That(session.PlayerHP,Is.EqualTo(250));
            }
            finally { Object.DestroyImmediate(wall); }
            session.ResetCombat(); motor.GetComponent<Rigidbody2D>().position=m.home+new Vector2(3.5f,1.5f);
            session.HurtMob(0,1); m.nextAttack=session.Clock; Advance(.02f);
            for(int i=0;i<60 && !m.resolved;i++) Advance(.02f);
            var at=session.PlayerDamageAt; int hp=session.PlayerHP;
            Assert.That(at,Is.GreaterThan(0)); Advance(1);
            Assert.That(session.PlayerHP,Is.EqualTo(hp)); Assert.That(session.PlayerDamageAt,Is.EqualTo(at));
        }

        [Test] public void RangedFlightEndsAtResolveAndPlayerGetsImmediateHitPoseBloodAndNumber()
        {
            var m = session.Mobs[0]; session.AIEnabled = true;
            motor.GetComponent<Rigidbody2D>().position = m.home + new Vector2(3.5f, 1.5f);
            session.HurtMob(0, 1); m.nextAttack = session.Clock;
            Advance(.02f); float start = m.actionAt;
            Assert.That(m.ranged, Is.True);
            m.view.PresentCombat(m, session.Clock, session.Definition.mobLock);
            var head = m.view.transform.Find("CombatEffects/Shot0").GetComponent<SpriteRenderer>();
            Assert.That(head.sprite, Is.Null);
            Advance(.14f); m.view.PresentCombat(m, session.Clock, session.Definition.mobLock);
            Assert.That(head.sprite, Is.EqualTo(session.Definition.projectile[0]));
            Assert.That(head.transform.localScale.x, Is.EqualTo(5f / 6).Within(.001f));
            Assert.That(session.PlayerHP, Is.EqualTo(250), "Projectile must not cause early damage");
            var trail = m.view.transform.Find("CombatEffects/Shot1").position;
            motor.GetComponent<Rigidbody2D>().position += Vector2.up * .1f;
            Advance(.02f); m.view.PresentCombat(m, session.Clock, session.Definition.mobLock);
            Assert.That(Enumerable.Range(1, 6).Any(i => Vector3.Distance(m.view.transform.Find("CombatEffects/Shot" + i).position, trail) < .001f), Is.True, "Old trail stays at its birth position");
            Random.InitState(1);
            for (int i = 0; i < 60 && !m.resolved; i++)
            {
                Assert.That(session.PlayerHP, Is.EqualTo(250), "No damage before authoritative arrival");
                Advance(.02f);
            }
            Assert.That(m.resolved, Is.True);
            Assert.That(session.Clock - start, Is.InRange(.2f, 1.1f));
            m.view.PresentCombat(m, session.Clock, session.Definition.mobLock);
            visual.SendMessage("LateUpdate");
            Assert.That(head.sprite, Is.Null);
            Assert.That(session.PlayerHP, Is.LessThan(250));
            Assert.That(session.PlayerDamage, Is.GreaterThan(0));
            Assert.That(session.PlayerDamageAt, Is.EqualTo(session.PlayerHitAt));
            Assert.That(visual.CurrentPose, Is.EqualTo(21));
            Assert.That(visual.transform.Find("HitSplash").GetComponent<SpriteRenderer>().sprite, Is.Not.Null);
            Advance(.22f); visual.SendMessage("LateUpdate");
            Assert.That(visual.transform.Find("HitSplash").GetComponent<SpriteRenderer>().sprite, Is.Null);
            session.ResetPlayerCombat(); Assert.That(session.PlayerDamageAt, Is.EqualTo(-100));
        }

        [Test] public void DisablingAiCancelsPendingDamageAndHidesTheProjectileImmediately()
        {
            var m = session.Mobs[0]; session.AIEnabled = true;
            motor.GetComponent<Rigidbody2D>().position = m.home + new Vector2(3.5f, 1.5f);
            session.HurtMob(0, 1); m.nextAttack = session.Clock;
            Advance(.14f); m.view.PresentCombat(m, session.Clock, session.Definition.mobLock);
            var head = m.view.transform.Find("CombatEffects/Shot0").GetComponent<SpriteRenderer>();
            Assert.That(head.sprite, Is.Not.Null);
            session.AIEnabled = false;
            Advance(.02f); m.view.PresentCombat(m, session.Clock, session.Definition.mobLock);
            Assert.That(head.sprite, Is.Null, "A cancelled AI action must not leave an active-looking shot");
            Advance(.4f); Assert.That(session.PlayerHP, Is.EqualTo(250));
            Assert.That(session.PlayerDamageAt, Is.EqualTo(-100));
            session.AIEnabled = true; m.nextAttack = session.Clock + 3;
            Advance(.02f); m.view.PresentCombat(m, session.Clock, session.Definition.mobLock);
            Assert.That(head.sprite, Is.Null, "Re-enabling AI does not revive an old flight");
        }

        [Test] public void TerrainStopsRecoilAndPatrolWithoutTriggeringAFalseHeal()
        {
            var m = session.Mobs[0];
            var wall = new GameObject("RecoilWall"); wall.transform.position = m.home + new Vector2(.1f,.8f);
            var box = wall.AddComponent<BoxCollider2D>(); box.size = new Vector2(.04f,1.5f);
            wall.AddComponent<BambooProbeSurface>(); Physics2D.SyncTransforms();
            try
            {
                session.HurtMob(0,10,1); Advance(.12f);
                Assert.That(m.position.x, Is.LessThan(box.bounds.min.x), "Recoil cannot put a living mob behind the wall");
                session.AIEnabled = true; m.nextAttack = session.Clock+100;
                Advance(1.2f); Assert.That(m.hp, Is.EqualTo(m.stats.hp-10));
                Assert.That(m.state, Is.Not.EqualTo(BambooProbeCombatSession.MobState.Return));
                session.ResetCombat(); motor.GetComponent<Rigidbody2D>().position = new Vector2(2,10);
                m.state = BambooProbeCombatSession.MobState.Patrol; m.patrolRestUntil = session.Clock;
                m.patrolTarget = m.home.x+.5f;
                Advance(.5f); Assert.That(m.position.x, Is.LessThan(box.bounds.min.x), "Patrol obeys the same terrain route");
            }
            finally { Object.DestroyImmediate(wall); }
        }

        [Test] public void TerrainBlocksPlayerStartApproachAndAnAlreadyAcceptedHit()
        {
            var m = session.Mobs[0];
            motor.GetComponent<Rigidbody2D>().position = m.home + new Vector2(-.8f,.01f);
            var wall = new GameObject("SwordWall"); wall.transform.position = m.home + new Vector2(-.4f,.8f);
            var box = wall.AddComponent<BoxCollider2D>(); box.size = new Vector2(.04f,1.5f);
            wall.AddComponent<BambooProbeSurface>(); Physics2D.SyncTransforms();
            try
            {
                session.Select(0); session.Execute();
                Assert.That(session.PlayerCasts, Is.Zero); Assert.That(session.Pending, Is.False);
                wall.SetActive(false); Physics2D.SyncTransforms(); session.Execute();
                Assert.That(session.PlayerCasts, Is.EqualTo(1));
                wall.SetActive(true); Physics2D.SyncTransforms(); int hp=m.hp;
                Advance(.12f); Assert.That(m.hp, Is.EqualTo(hp));
                Assert.That(session.ResolvedHits, Is.Zero, "Terrain revalidates before damage");
            }
            finally { Object.DestroyImmediate(wall); }
        }

        [Test] public void BanditTargetFlamesFollowThePlayerAfterResolveWithoutRepeatingDamage()
        {
            session.AIEnabled = true; session.Invulnerable = true;
            var m = session.Mobs.Single(m => m.spawnGroup=="HangingBandit");
            motor.GetComponent<Rigidbody2D>().position = m.home + new Vector2(.5f,.01f);
            m.engaged=true; m.state=BambooProbeCombatSession.MobState.Attack;
            m.ranged=true; m.origin=m.position; m.actionAt=session.Clock;
            m.attackFacing=1; m.resolved=false; m.nextAttack=session.Clock+3;
            Random.InitState(1); Advance(.32f);
            m.view.PresentCombat(m,session.Clock,session.Definition.mobLock);
            var effect=m.view.transform.Find("CombatEffects/TargetEffect");
            Assert.That(effect.GetComponent<SpriteRenderer>().sprite, Is.Not.Null);
            Assert.That(effect.localScale, Is.EqualTo(new Vector3(.8f,.8f,1)));
            Assert.That(effect.position.x, Is.EqualTo(m.aim.x-1.5f*.8f).Within(.001f));
            Vector3 previous=effect.position; float resultAt=session.PlayerDamageAt; var origin=m.origin;
            motor.GetComponent<Rigidbody2D>().position += new Vector2(2,.5f);
            Advance(.04f); m.view.PresentCombat(m,session.Clock,session.Definition.mobLock);
            Assert.That(effect.position.x-previous.x, Is.EqualTo(2).Within(.001f));
            Assert.That(effect.position.y-previous.y, Is.EqualTo(.5f).Within(.001f));
            Assert.That(session.PlayerDamageAt, Is.EqualTo(resultAt));
            Assert.That(m.origin, Is.EqualTo(origin)); Assert.That(session.PlayerHP, Is.EqualTo(250));
            session.ResetPlayerCombat(); Advance(.02f);
            m.view.PresentCombat(m,session.Clock,session.Definition.mobLock);
            Assert.That(effect.GetComponent<SpriteRenderer>().sprite, Is.Null);
        }

        [Test] public void DevRespawnsAtTheCurrentSupportedSpotAndCancelsOldActionsWithoutResettingMobs()
        {
            session.AIEnabled=true;
            var m=session.Mobs.Single(m=>m.spawnGroup=="HangingBandit");
            motor.PlaceOnGround(m.home+new Vector2(.5f,.05f)); Physics2D.SyncTransforms();
            for(int i=0;i<10000&&session.PlayerHP>0;i++) session.Step(.02f);
            Assert.That(session.PlayerHP, Is.Zero);
            Vector2 position=motor.Position; int[] hp=session.Mobs.Select(mob=>mob.hp).ToArray();
            session.Select(System.Array.IndexOf(session.Mobs,m));
            session.Invulnerable=true; motor.DebugRunSpeed=2;
            var dev=motor.GetComponent<BambooProbeDebugTools>(); dev.RespawnHere();
            Assert.That(motor.Position.x, Is.EqualTo(position.x).Within(.01f));
            Assert.That(motor.Grounded, Is.True); Assert.That(session.PlayerHP, Is.EqualTo(250));
            Assert.That(session.PlayerDeathAt, Is.EqualTo(-100)); Assert.That(session.Focus, Is.EqualTo(-1));
            Assert.That(session.Mobs.Select(mob=>mob.hp).ToArray(), Is.EqualTo(hp));
            Assert.That(session.Mobs.Any(mob=>mob.state==BambooProbeCombatSession.MobState.Attack||mob.state==BambooProbeCombatSession.MobState.Recovery), Is.False);
            Assert.That(session.Invulnerable, Is.True); Assert.That(motor.DebugRunSpeed, Is.EqualTo(2));
        }

        [Test] public void ThinTerrainWallBlocksMeleeAcquisitionAndAnAlreadyStartedBite()
        {
            var m=session.Mobs[0]; session.AIEnabled=true;
            motor.GetComponent<Rigidbody2D>().position=m.home+new Vector2(.8f,.01f);
            var wall=new GameObject("TestThinWall"); wall.transform.position=m.home+new Vector2(.4f,.8f);
            var box=wall.AddComponent<BoxCollider2D>();box.size=new Vector2(.1f,1.4f);
            wall.AddComponent<BambooProbeSurface>();Physics2D.SyncTransforms();
            try
            {
                m.nextAttack=session.Clock; Advance(.1f);
                Assert.That(m.state, Is.Not.EqualTo(BambooProbeCombatSession.MobState.Attack));
                m.engaged=true;m.state=BambooProbeCombatSession.MobState.Attack;
                m.origin=m.position;m.actionAt=session.Clock;m.attackFacing=1;m.ranged=false;m.resolved=false;
                Advance(.32f);
                Assert.That(m.resolved, Is.True); Assert.That(session.PlayerDamageAt, Is.EqualTo(-100));
                Assert.That(session.PlayerHP, Is.EqualTo(250));
                // A neighbor can suggest a backwards staging point; terrain still owns that route.
                wall.transform.position=m.home+new Vector2(-.2f,.8f); Physics2D.SyncTransforms();
                var ally=session.Mobs[1]; ally.position=m.home+Vector2.right*.1f;
                ally.patrolRestUntil=session.Clock+100;
                m.state=BambooProbeCombatSession.MobState.Idle;m.nextAttack=session.Clock+100;
                Advance(.6f);
                Assert.That(m.position.x, Is.GreaterThanOrEqualTo(m.home.x-.15f), "Crowd adjustment must not back through terrain");
            }
            finally { Object.DestroyImmediate(wall); }
        }

        [Test] public void CooldownApproachAdvancesWithoutRetreatAndReturnCancelsPendingStrike()
        {
            session.AIEnabled = true; session.Invulnerable = true;
            var group = session.Mobs.Where(m => m.spawnGroup == "Four").ToArray();
            motor.GetComponent<Rigidbody2D>().position = new Vector2(65, 3.76f);
            for (int i = 0; i < group.Length; i++)
            {
                group[i].position.x = 61 + i * .02f; group[i].engaged = true;
                group[i].nextAttack = session.Clock + 20;
            }
            Advance(5);
            Assert.That(group.Max(m => m.position.x), Is.GreaterThan(63.5f), "Approach while waiting for cooldown");
            var ordered = group.OrderBy(m => m.position.x).ToArray();
            for (int i = 1; i < ordered.Length; i++)
                Assert.That(ordered[i].position.x - ordered[i-1].position.x, Is.GreaterThan(.6f), "No pile of four at one contact point");
            foreach (var m in group)
            {
                Assert.That(m.position.y, Is.EqualTo(m.home.y));
                Assert.That(m.position.x, Is.InRange(m.walkX.x, m.walkX.y));
                m.nextAttack = session.Clock;
            }
            session.ResetCombat(); session.Invulnerable=true;
            foreach(var m in group) {m.engaged=true;m.nextAttack=session.Clock+20;}
            Advance(5);
            Assert.That(group.Single(m => Mathf.Abs(m.home.x - motor.Position.x) < .01f).position.x, Is.EqualTo(motor.Position.x).Within(.001f), "Contact does not force a mob off the player anchor");
            foreach(var m in group) m.nextAttack=session.Clock;
            Advance(.02f); var first = group[0];
            Assert.That(first.state, Is.EqualTo(BambooProbeCombatSession.MobState.Attack));
            var origin = first.position; float attackAt = first.actionAt, nextAt = first.nextAttack;
            session.HurtMob(System.Array.IndexOf(session.Mobs, first), 1, 1);
            Advance(.12f);
            Assert.That(first.actionAt, Is.EqualTo(attackAt)); Assert.That(first.nextAttack, Is.EqualTo(nextAt));
            Assert.That(first.position.x - origin.x, Is.EqualTo(6f/32).Within(.001f));
            motor.GetComponent<Rigidbody2D>().position = new Vector2(2, 10);
            Advance(.04f); Assert.That(first.state, Is.EqualTo(BambooProbeCombatSession.MobState.Return));
            first.view.PresentCombat(first, session.Clock, session.Definition.mobLock);
            Assert.That(first.view.transform.Find("CombatEffects/Shot0").GetComponent<SpriteRenderer>().sprite, Is.Null);
            session.Invulnerable = false; int hp = session.PlayerHP;
            Advance(.5f); Assert.That(session.PlayerHP, Is.EqualTo(hp));
        }

        [Test] public void MovingPlayerDoesNotPushThePackOrUnengagedNeighborsBackwards()
        {
            session.AIEnabled = true; session.Invulnerable = true;
            var group = session.Mobs.Where(m => m.spawnGroup == "Four").ToArray();
            float[] x = {63.05f, 64.15f, 65.85f, 66.95f};
            for (int i = 0; i < group.Length; i++)
            {
                group[i].position.x = x[i]; group[i].engaged = true;
                group[i].nextAttack = session.Clock + 100;
            }
            motor.GetComponent<Rigidbody2D>().position = new Vector2(65.6f, 3.76f);
            Advance(1);
            Assert.That(group[0].position.x, Is.GreaterThanOrEqualTo(x[0]));
            Assert.That(group[1].position.x, Is.GreaterThan(x[1]), "Still approaches a departing player");
            Assert.That(group[2].position.x, Is.EqualTo(x[2]).Within(.001f), "Player walking into contact does not shove the front mob");
            Assert.That(group[3].position.x, Is.EqualTo(x[3]).Within(.001f), "No chain push to the rear mob");
            motor.GetComponent<Rigidbody2D>().position = new Vector2(66, 3.76f);
            Advance(.4f);
            Assert.That(group[2].position.x, Is.EqualTo(x[2]).Within(.001f), "Crossing its anchor does not force retreat");
            var untouched = group.Select(m => m.position.x).ToArray();
            session.HurtMob(System.Array.IndexOf(session.Mobs, group[2]), 1, 1);
            Advance(.1f);
            Assert.That(group[2].position.x - untouched[2], Is.EqualTo(6f / 32).Within(.001f));
            Assert.That(group[3].position.x, Is.EqualTo(untouched[3]).Within(.001f), "Recoil does not propagate");

            session.ResetCombat();
            var solo = session.Mobs[0]; var neighbor = session.Mobs[1];
            neighbor.position = solo.home + Vector2.right * .1f;
            neighbor.patrolRestUntil = session.Clock + 100;
            solo.engaged = true; solo.nextAttack = session.Clock + 100;
            motor.GetComponent<Rigidbody2D>().position = solo.home + new Vector2(1, .01f);
            Advance(.5f);
            Assert.That(solo.position.x, Is.EqualTo(solo.home.x).Within(.001f), "An unrelated resting neighbor can limit advance, never demand retreat");
            Assert.That(neighbor.engaged, Is.False);
        }

        [TestCase(false, false)] [TestCase(true, false)]
        [TestCase(false, true)] [TestCase(true, true)]
        public void InvulnerabilityOnlyPreservesHpWithIdenticalHitOrEvadeFeedback(bool ranged, bool evade)
        {
            session.AIEnabled = true;
            var m = session.Mobs[0];
            int seed = 1;
            if (evade)
                for (; seed < 1000; seed++)
                {
                    Random.InitState(seed);
                    if (Random.value < .02f + .43f * session.Definition.player.evasion /
                        (session.Definition.player.evasion + 2.5f * m.stats.accuracy)) break;
                }
            int expectedDamage = -1; float nextRandom = -1;
            foreach (bool immortal in new[] {false, true, false})
            {
                session.ResetCombat(); session.Invulnerable = immortal;
                motor.GetComponent<Rigidbody2D>().position = m.home + new Vector2(ranged ? -3 : -.8f, ranged ? 1.5f : .01f);
                m.state = BambooProbeCombatSession.MobState.Attack; m.engaged = true;
                m.origin = m.position; m.actionAt = session.Clock; m.attackFacing = -1;
                m.ranged = ranged; m.resolved = false; m.nextAttack = session.Clock + 3;
                if (ranged)
                {
                    m.flight = new BambooProbeCombatSession.HomingFlight();
                    m.flight.Start(m.origin + new Vector2(-65f/96,57f/96),session.PlayerCenter);
                }
                Random.InitState(seed);
                for (int i=0;i<60 && !m.resolved;i++) Advance(.02f);
                visual.SendMessage("LateUpdate");
                int damage = session.PlayerDamage;
                float after = Random.value;
                if (expectedDamage < 0) { expectedDamage = damage; nextRandom = after; }
                Assert.That(damage, Is.EqualTo(expectedDamage));
                Assert.That(after, Is.EqualTo(nextRandom), "DEV must consume the same combat RNG");
                Assert.That(damage, evade ? Is.Zero : Is.GreaterThan(0));
                Assert.That(session.PlayerHP, Is.EqualTo(immortal ? 250 : 250 - damage));
                Assert.That(session.Clock - session.PlayerDamageAt, Is.InRange(0, .04f));
                Assert.That(session.PlayerHitAt, evade ? Is.EqualTo(-100) : Is.EqualTo(session.PlayerDamageAt));
                Assert.That(visual.CurrentPose == 21, Is.EqualTo(!evade));
                Assert.That(visual.transform.Find("HitSplash").GetComponent<SpriteRenderer>().sprite != null, Is.EqualTo(!evade));
                Assert.That(m.resolved, Is.True);
                Assert.That(m.nextAttack - m.actionAt, Is.EqualTo(3).Within(.001f));
            }
        }

        [Test] public void ResultLabelsDistinguishCritEvadeAndPlayerAndMobDeathBouncesOnceThenLeavesQuickly()
        {
            Assert.That(BambooProbeCombatText.Label(0, true), Is.EqualTo("NÉ"));
            Assert.That(BambooProbeCombatText.Label(42, true), Is.EqualTo("CHÍ MẠNG −42"));
            Assert.That(BambooProbeCombatText.Tint(42, true, false), Is.Not.EqualTo(BambooProbeCombatText.Tint(42, false, false)));
            Assert.That(BambooProbeCombatText.Tint(42, false, true), Is.Not.EqualTo(BambooProbeCombatText.Tint(0, false, true)));
            Assert.That(BambooProbeMobPreview.DeathOffset(.1f, 1).y, Is.GreaterThan(0));
            Assert.That(BambooProbeMobPreview.DeathOffset(.4f, 1).y, Is.GreaterThan(0));
            Assert.That(BambooProbeMobPreview.DeathOffset(1, 1).y, Is.LessThan(-2));
            var m = session.Mobs[0]; session.HurtMob(0, m.hp);
            m.view.PresentCombat(m, m.deathAt + 1.12f, session.Definition.mobLock);
            Assert.That(m.view.Visual.enabled, Is.False);
            Assert.That(m.hp, Is.Zero); Assert.That(m.life, Is.GreaterThan(0));
        }

        [Test] public void HitPoseUsesAllArtHeadsAndDeathArcSettlesAtAnchor()
        {
            var root = visual.transform.Find("VisualRoot");
            for (int outfit = 0; outfit < 4; outfit++)
                for (int head = 0; head < 3; head++)
                {
                    visual.OutfitIndex = outfit; visual.HeadIndex = head; visual.SamplePose(21);
                    Assert.That(root.Find("Head").GetComponent<SpriteRenderer>().sprite, Is.EqualTo(visual.Appearances.heads[head].hit));
                    Assert.That(root.Find("WeaponBack").GetComponent<SpriteRenderer>().sprite, Is.Null);
                }
            Assert.That(BambooProbeVisual.DeathLift(0), Is.Zero);
            Assert.That(BambooProbeVisual.DeathLift(7f / 30), Is.EqualTo(42f / 32).Within(.001f));
            Assert.That(BambooProbeVisual.DeathLift(.4f), Is.LessThan(BambooProbeVisual.DeathLift(7f / 30)));
            Assert.That(BambooProbeVisual.DeathLift(.6f), Is.Zero);
        }

        [Test] public void GroupHitAlertsOnlyItsLivingMembersAndMobsStayOnTheirFloor()
        {
            Assert.That(session.Mobs.Length, Is.EqualTo(11));
            foreach (int size in new[] {1, 2, 3, 4})
                Assert.That(session.Mobs.GroupBy(m => m.spawnGroup).Any(g => g.Count() == size), Is.True);
            session.HurtMob(1, 0);
            Assert.That(session.Mobs[2].engaged, Is.False);
            session.HurtMob(1, 1);
            Assert.That(session.Mobs[2].engaged, Is.True);
            Assert.That(session.Mobs[4].engaged, Is.False);
            Assert.That(session.Mobs[0].engaged, Is.False);
            session.ResetCombat();
            var hanging = session.Mobs.Where(m => m.spawnGroup == "Four").ToArray();
            motor.GetComponent<Rigidbody2D>().position = new Vector2(65, 7.75f);
            session.AIEnabled = true;
            for (int i = 0; i < 300; i++)
            {
                Advance(.02f);
                foreach (var m in hanging)
                {
                    Assert.That(m.position.x, Is.InRange(m.walkX.x, m.walkX.y));
                    Assert.That(m.position.y, Is.EqualTo(m.home.y));
                    Assert.That(m.engaged, Is.False);
                }
            }
        }

        [Test] public void HangingBanditKeepsFloorThroughPatrolRecoilChaseReturnDeathAndRespawn()
        {
            var m = session.Mobs.Single(m => m.spawnGroup == "HangingBandit");
            Assert.That(m.view.Definition.id, Is.EqualTo("nso-reference-222"));
            Assert.That(m.stats.rangedHit, Is.EqualTo(.3f));
            foreach (float x in new[] {m.walkX.x, m.home.x, m.walkX.y})
                Assert.That(Physics2D.RaycastAll(new Vector2(x,m.home.y+.1f), Vector2.down, .2f)
                    .Any(h => h.collider.GetComponent<BambooProbeSurface>() != null), Is.True, "Authored support under WalkRegion");
            session.AIEnabled = true; motor.GetComponent<Rigidbody2D>().position = new Vector2(2, 10);
            for (int i=0;i<600;i++) { Advance(.02f); Assert.That(m.position.y, Is.EqualTo(7.5f)); }
            Assert.That(m.patrolRestUntil-session.Clock, Is.LessThanOrEqualTo(2.02f));
            motor.GetComponent<Rigidbody2D>().position = m.position + Vector2.right * .5f;
            m.nextAttack = session.Clock+10; session.HurtMob(System.Array.IndexOf(session.Mobs,m),1);
            Advance(.12f);
            Assert.That(m.engaged, Is.True); Assert.That(m.position.x, Is.InRange(13,15.5f));
            motor.GetComponent<Rigidbody2D>().position = new Vector2(2,10); Advance(2);
            Assert.That(m.hp, Is.EqualTo(m.stats.hp - 1)); Assert.That(m.position.y, Is.EqualTo(7.5f));
            int life=m.life; session.HurtMob(System.Array.IndexOf(session.Mobs,m),m.hp);
            Advance(session.Definition.respawn+.02f);
            Assert.That(m.life, Is.EqualTo(life+1)); Assert.That(m.position, Is.EqualTo(m.home));
        }

        [UnityTest] public IEnumerator MapTravelResetsEncounterKeepsAppearanceAndBothGatesWork()
        {
            visual.OutfitIndex = 2; visual.HeadIndex = 1; visual.UseBow = true; motor.DebugRunSpeed = 2;
            session.Select(0); session.HurtMob(0, 1);
            session.CombatEnabled=false; session.AIEnabled=false; session.Invulnerable=true;
            var dev=motor.GetComponent<BambooProbeDebugTools>();
            dev.ShowColliders=true; dev.IsOpen=true; dev.Tab=BambooProbeDebugTools.DevTab.Map;
            // Majo's right gate loads bamboo; its left gate loads Majo again.
            motor.GetComponent<Rigidbody2D>().position = new Vector2(80.5f, 3.8f);
            for (int i = 0; i < 400 && SceneManager.GetActiveScene().name != "CharacterBambooMovement"; i++) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("CharacterBambooMovement"));
            yield return null;
            var current = Object.FindAnyObjectByType<BambooProbeMotor>();
            var combat = current.GetComponent<BambooProbeCombatSession>();
            Assert.That(combat.Mobs.Length, Is.EqualTo(6));
            Assert.That(combat.Mobs[0].view.Definition.id, Is.EqualTo("nso-reference-222"));
            Assert.That(combat.PlayerHP, Is.EqualTo(250)); Assert.That(combat.Focus, Is.EqualTo(-1));
            Assert.That(current.GetComponent<BambooProbeVisual>().OutfitIndex, Is.EqualTo(2));
            Assert.That(current.GetComponent<BambooProbeVisual>().HeadIndex, Is.EqualTo(1));
            Assert.That(current.GetComponent<BambooProbeVisual>().UseBow, Is.True);
            Assert.That(current.DebugRunSpeed, Is.EqualTo(2));
            Assert.That(combat.Invulnerable, Is.True); Assert.That(combat.AIEnabled, Is.False); Assert.That(combat.CombatEnabled, Is.False);
            dev=current.GetComponent<BambooProbeDebugTools>();
            Assert.That(dev.ShowColliders, Is.True); Assert.That(dev.IsOpen, Is.True); Assert.That(dev.Tab, Is.EqualTo(BambooProbeDebugTools.DevTab.Map));
            Assert.That(current.Position.x, Is.EqualTo(2.5f).Within(.05f));
            Assert.That(current.Facing, Is.EqualTo(1));
            Assert.That(current.Grounded, Is.True);
            for (int i = 0; i < 20; i++) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("CharacterBambooMovement"), "Arrival must be outside the exit trigger");
            current.GetComponent<Rigidbody2D>().position = new Vector2(1.2f, 7.55f);
            for (int i = 0; i < 400 && SceneManager.GetActiveScene().name != "CharacterMajoCombat"; i++) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("CharacterMajoCombat"));
            yield return null;
            current = Object.FindAnyObjectByType<BambooProbeMotor>(); combat = current.GetComponent<BambooProbeCombatSession>();
            Assert.That(combat.Mobs.Length, Is.EqualTo(11));
            Assert.That(combat.Invulnerable, Is.True); Assert.That(combat.AIEnabled, Is.False); Assert.That(combat.CombatEnabled, Is.False);
            Assert.That(current.DebugRunSpeed, Is.EqualTo(2));
            Assert.That(current.GetComponent<BambooProbeDebugTools>().ShowColliders, Is.True);
            Assert.That(combat.Mobs.All(m => m.hp == m.stats.hp), Is.True);
            Assert.That(combat.Focus, Is.EqualTo(-1)); Assert.That(combat.PlayerCasts, Is.Zero);
            Assert.That(current.Position.x, Is.EqualTo(78.5f).Within(.05f));
            Assert.That(current.Facing, Is.EqualTo(-1));
            Assert.That(current.Grounded, Is.True);
            for (int i = 0; i < 20; i++) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("CharacterMajoCombat"), "Arrival must not bounce back through its right gate");
        }

        [UnityTest] public IEnumerator MajoCheckpointsLandOnAuthoredGroundAndBridge()
        {
            var tools = motor.GetComponent<BambooProbeDebugTools>();
            float[] floors = {3.75f, 1.5f, 2.25f, 3, 3.75f, 6};
            for (int point = 0; point < floors.Length; point++)
            {
                tools.TeleportToCheckpoint(point);
                for (int i = 0; i < 15; i++) yield return new WaitForFixedUpdate();
                Assert.That(motor.Grounded, Is.True, "Checkpoint " + point);
                Assert.That(motor.Position.y, Is.EqualTo(floors[point]).Within(.04f));
            }
        }

        [Test] public void PlayerHitResolvesOnceAndLatestBufferWaitsForCooldown()
        {
            session.Select(0); session.Execute();
            Assert.That(session.PlayerCasts, Is.EqualTo(1));
            Assert.That(session.Mobs[0].hp, Is.EqualTo(107));
            var target = session.Mobs[0];
            var impact = target.view.transform.Find("CombatEffects/SwordHitImpact").GetComponent<SpriteRenderer>();
            target.view.PresentCombat(target, session.Clock, session.Definition.mobLock);
            Assert.That(impact.sprite, Is.Null, "Windup must not show contact impact");
            Advance(.12f);
            Assert.That(session.Mobs[0].hp, Is.LessThan(107));
            target.view.PresentCombat(target, session.Clock, session.Definition.mobLock);
            Assert.That(impact.sprite, Is.EqualTo(session.Definition.swordImpact[0]));
            int hp = session.Mobs[0].hp;
            Advance(.4f); Assert.That(session.Mobs[0].hp, Is.EqualTo(hp));
            session.Execute(); Assert.That(session.Pending, Is.True);
            session.Execute(); Assert.That(session.Pending, Is.True);
            Advance(.2f); Assert.That(session.PlayerCasts, Is.EqualTo(2));
            Advance(.4f); Assert.That(session.ResolvedHits, Is.EqualTo(2));
        }
        [Test] public void CancellingBufferedIntentPreservesJumpHoldAndApproachStaysInsideRegion()
        {
            session.Select(0); session.Execute(); Advance(.54f);
            motor.SubmitIntent(0, true, true, false, false); motor.Step(.02f);
            Assert.That(motor.ExtensionWindowOpen, Is.True);
            session.Execute(); Assert.That(session.Pending, Is.True);
            session.Select(0); Assert.That(session.Pending, Is.False);
            Assert.That(motor.ExtensionWindowOpen, Is.True);
            session.Execute();
            motor.GetComponent<Rigidbody2D>().position = new Vector2(35, 2.28f);
            Advance(.2f); Assert.That(session.Pending, Is.False);
            Assert.That(session.PlayerCasts, Is.EqualTo(1));
        }
        [Test] public void ImmutableOriginCannotBeDraggedAfterCastAndDeadLifeCannotBeHit()
        {
            session.Select(0); session.Execute();
            session.Mobs[0].position += Vector2.right * 2;
            motor.GetComponent<Rigidbody2D>().position += Vector2.right * 2;
            Advance(.12f); Assert.That(session.ResolvedHits, Is.Zero);
            motor.GetComponent<Rigidbody2D>().position = session.Mobs[0].home + new Vector2(-1, .03f);
            session.ResetCombat(); session.Select(0); session.Execute();
            session.HurtMob(0, 9999); Advance(.14f);
            Assert.That(session.ResolvedHits, Is.Zero); Assert.That(session.Mobs[0].hp, Is.Zero);
            int life = session.Mobs[0].life;
            Advance(25.1f);
            Assert.That(session.Mobs[0].life, Is.EqualTo(life + 1));
            Assert.That(session.Focus, Is.EqualTo(-1)); Assert.That(session.PlayerCasts, Is.EqualTo(1));
        }
        [Test] public void ResetCancelsAcceptedHitAndDoesNotHarmNewLife()
        {
            session.Select(0); session.Execute();
            var m = session.Mobs[0];

            m.view.PresentCombat(m, session.Clock, session.Definition.mobLock);
            session.ResetCombat(); Advance(.2f);
            foreach (var r in m.view.transform.Find("CombatEffects").GetComponentsInChildren<SpriteRenderer>())
                Assert.That(r.sprite, Is.Null, "Reset must clear old-life cosmetics");
            Assert.That(session.Mobs[0].hp, Is.EqualTo(107)); Assert.That(session.ResolvedHits, Is.Zero);
        }
        [Test] public void FocusSelectsWithoutCastingAndBowRejectsSwordIntent()
        {
            session.Cycle(1); Assert.That(session.Focus, Is.EqualTo(0));
            Assert.That(session.PlayerCasts, Is.Zero);
            visual.UseBow = true; session.Execute(); Assert.That(session.PlayerCasts, Is.Zero);
            Assert.That(session.Focus, Is.EqualTo(0));
            session.ClearFocus(); Assert.That(session.Selection, Is.EqualTo(BambooProbeCombatSession.FocusMode.None));
        }
        [Test] public void AutoFocusReacquiresWithoutCastingAndDeathPreservesExplicitLivingFocus()
        {
            session.Mobs[1].position = session.Mobs[0].home + Vector2.right * 1.5f;
            session.Select(0, BambooProbeCombatSession.FocusMode.Auto);
            session.HurtMob(0, 9999);
            Assert.That(session.Focus, Is.EqualTo(1)); Assert.That(session.PlayerCasts, Is.Zero);
            session.ResetCombat(); session.Select(0); session.AIEnabled = true;
            motor.GetComponent<Rigidbody2D>().position = session.Mobs[0].home + new Vector2(-1, .03f);
            for(int i=0;i<70 && session.PlayerHP>0;i++) Advance(3);
            Assert.That(session.PlayerHP, Is.Zero);
            Assert.That(session.Focus, Is.EqualTo(0));
            session.Execute(); Assert.That(session.PlayerCasts, Is.Zero);
            motor.ResetProbe(); Assert.That(session.PlayerHP, Is.EqualTo(250));
        }
        [Test] public void PendingApproachIsBoundedAndCanBeCancelled()
        {
            session.Mobs[0].position = session.Mobs[0].home + Vector2.right * 1.1f;
            session.Select(0); session.Execute(); Assert.That(session.Pending, Is.True);
            Advance(.04f); Assert.That(session.PlayerCasts, Is.Zero);
            session.CancelPending(); Advance(1);
            Assert.That(session.Pending, Is.False); Assert.That(session.PlayerCasts, Is.Zero);
            session.Execute(); Assert.That(session.Pending, Is.True);
            var input = session.GetComponent<BambooProbeInput>(); input.enabled = true;
            input.SendMessage("OnApplicationFocus", false); Assert.That(session.Pending, Is.False);
            input.enabled = false;
            session.Mobs[0].position += Vector2.up * 2; session.Execute();
            Assert.That(session.Pending, Is.False);
        }
        [Test] public void MobMeleeCanBeDodgedAndRangedSharesTheSameCadence()
        {
            session.AIEnabled = true; Advance(.6f);
            var m = session.Mobs[0];
            Assert.That(m.state, Is.EqualTo(BambooProbeCombatSession.MobState.Attack));
            Assert.That(m.ranged, Is.False);
            int hp = session.PlayerHP;
            motor.ResetProbe(new Vector2(40, 2.28f));
            // Reset is a lifecycle boundary; use the body directly to test a dodge within the same life.
            session.ResetCombat();
            motor.GetComponent<Rigidbody2D>().position = m.home + new Vector2(-1, .03f);
            Advance(.6f);
            motor.GetComponent<Rigidbody2D>().position = m.home + new Vector2(.5f, .03f);
            Advance(.3f); Assert.That(session.PlayerHP, Is.EqualTo(hp));
            motor.GetComponent<Rigidbody2D>().position = m.home + new Vector2(3.5f, 1.5f);
            Advance(3f);
            Assert.That(m.ranged, Is.True);
            for (int i=0;i<60 && !m.resolved;i++) Advance(.02f);
            Assert.That(m.nextAttack - m.actionAt, Is.EqualTo(3f).Within(.001f));
            Assert.That(m.resolved, Is.True); Assert.That(session.PlayerDamageAt, Is.GreaterThan(0), "In-range resolve reports either damage or a legitimate evade");
        }
        [Test] public void DistantMobsPatrolAndUnreachableHeightDoesNotOscillate()
        {
            session.AIEnabled = true;
            motor.GetComponent<Rigidbody2D>().position = new Vector2(20, 2.28f);
            var m = session.Mobs[0];
            m.state = BambooProbeCombatSession.MobState.Patrol;
            m.patrolRestUntil = session.Clock; m.patrolTarget = m.walkX.y; m.facing = 1;
            Advance(.4f);
            Assert.That(Mathf.Abs(m.position.x - m.home.x), Is.GreaterThan(.2f), "Distant mob must patrol");
            motor.GetComponent<Rigidbody2D>().position = m.position + Vector2.up * 4;
            m.position.x = m.home.x; m.facing = 1;
            Advance(.1f);
            float x = m.position.x; int face = m.facing;
            Advance(.5f);
            Assert.That(m.position.x, Is.GreaterThan(x), "Unreachable vertical target must not interrupt patrol");
            Assert.That(m.facing, Is.EqualTo(face));
            Assert.That(m.position.x, Is.InRange(m.walkX.x, m.walkX.y));
        }

        [Test] public void PatrolRestsDesynchronizesAndAggroInterruptsImmediately()
        {
            session.AIEnabled = true;
            motor.GetComponent<Rigidbody2D>().position = new Vector2(2.5f, 3.05f);
            var m = session.Mobs[0];
            Assert.That(session.Mobs.Select(x => x.patrolRestUntil).Distinct().Count(), Is.GreaterThan(1));
            Assert.That(m.patrolRestUntil - session.Clock, Is.InRange(1.2f, 2f));
            float rest = m.patrolRestUntil;
            Advance(1.1f);
            Assert.That(m.position, Is.EqualTo(m.home));
            Assert.That(m.state, Is.EqualTo(BambooProbeCombatSession.MobState.Idle));
            Advance(rest - session.Clock + .02f);
            Assert.That(m.state, Is.EqualTo(BambooProbeCombatSession.MobState.Patrol));
            for (int i = 0; i < 600 && m.state == BambooProbeCombatSession.MobState.Patrol; i++) Advance(.02f);
            Assert.That(m.state, Is.EqualTo(BambooProbeCombatSession.MobState.Idle));
            Assert.That(m.patrolRestUntil - session.Clock, Is.InRange(1.2f, 2f));
            Vector2 stopped = m.position;
            Advance(1.1f); Assert.That(m.position, Is.EqualTo(stopped));
            motor.GetComponent<Rigidbody2D>().position = m.position + Vector2.right * .5f;
            Advance(.02f);
            Assert.That(m.state, Is.EqualTo(BambooProbeCombatSession.MobState.Attack));
            session.ResetCombat();
            m.patrolRestUntil = session.Clock + 100;
            m.nextAttack = session.Clock;
            motor.GetComponent<Rigidbody2D>().position = m.home - Vector2.right * 2;
            session.HurtMob(0, 1); Advance(.02f);
            Assert.That(m.engaged, Is.True);
            Assert.That(m.state, Is.Not.EqualTo(BambooProbeCombatSession.MobState.Idle));
            session.HurtMob(0, m.hp);
            motor.GetComponent<Rigidbody2D>().position = new Vector2(2.5f, 3.05f);
            Advance(session.Definition.respawn + .02f);
            Assert.That(m.state, Is.EqualTo(BambooProbeCombatSession.MobState.Idle));
            Assert.That(m.patrolRestUntil - session.Clock, Is.InRange(1.17f, 2f));
        }

        [Test] public void ThreeBarColorsStayStableAndDoNotConsumeCombatRandom()
        {
            var dev = session.GetComponent<BambooProbeDebugTools>();
            var colors = Enumerable.Range(0, 3).Select(dev.MobBarColor).ToArray();
            Assert.That(colors.Distinct().Count(), Is.EqualTo(3));
            for (int i = 0; i < session.Mobs.Length; i++) Assert.That(dev.MobBarColor(i), Is.EqualTo(colors[i % 3]));
            var before = Random.state;
            typeof(BambooProbeDebugTools).GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(dev, null);
            Assert.That(Random.state, Is.EqualTo(before), "Cosmetic palette must not alter authority RNG");
            Color first = dev.MobBarColor(0);
            session.Select(0); session.ResetCombat();
            Assert.That(dev.MobBarColor(0), Is.EqualTo(first));
        }

        [Test] public void SwordContactImpactUsesArtFramesAnchorAndExpiresOnEvadeResetAndRespawn()
        {
            var m = session.Mobs[1];
            var frames = session.Definition.swordImpact;
            Assert.That(frames.Select(x => x.name), Is.EqualTo(new[] { "impact50-997", "impact50-288" }));
            var impact = m.view.transform.Find("CombatEffects/SwordHitImpact").GetComponent<SpriteRenderer>();
            session.HurtMob(1, 1); m.view.PresentCombat(m, session.Clock, session.Definition.mobLock);
            Assert.That(impact.sprite, Is.EqualTo(frames[0]));
            Assert.That((Vector2)impact.transform.position, Is.EqualTo(m.position));
            Assert.That(impact.sprite.pixelsPerUnit, Is.EqualTo(96));
            Assert.That(impact.sprite.pivot, Is.EqualTo(new Vector2(impact.sprite.rect.width / 2, 0)));
            Assert.That(impact.transform.localScale, Is.EqualTo(Vector3.one), "Bandit body scale/facing must not scale impact");
            Assert.That(impact.GetComponentInParent<UnityEngine.Rendering.SortingGroup>().sortingOrder, Is.EqualTo(200));
            Advance(.04f); m.position.x += .1f; m.facing = -1;
            m.view.PresentCombat(m, session.Clock, session.Definition.mobLock);
            Assert.That(impact.sprite, Is.EqualTo(frames[1]));
            Assert.That((Vector2)impact.transform.position, Is.EqualTo(m.position));
            Advance(.06f); session.HurtMob(1, 0); m.view.PresentCombat(m, session.Clock, session.Definition.mobLock);
            Assert.That(impact.sprite, Is.Null, "Evade must not replay contact impact");
            session.HurtMob(1, m.hp); m.view.PresentCombat(m, session.Clock, session.Definition.mobLock);
            Assert.That(impact.sprite, Is.EqualTo(frames[0]), "Lethal hit still presents impact");
            Advance(session.Definition.respawn + .02f); m.view.PresentCombat(m, session.Clock, session.Definition.mobLock);
            Assert.That(impact.sprite, Is.Null);
            session.HurtMob(1, 1); m.view.PresentCombat(m, session.Clock, session.Definition.mobLock);
            session.ResetCombat(); Assert.That(impact.sprite, Is.Null);
        }

        [Test] public void ReturnAndPatrolNeverHealDamageAndOnlyRespawnOrDevResetRestoresHP()
        {
            session.AIEnabled = true; var m = session.Mobs[0];
            m.position.x = m.home.x + 1.5f; session.HurtMob(0, 20);
            motor.GetComponent<Rigidbody2D>().position = new Vector2(20, 2.28f);
            Advance(.02f); Assert.That(m.state, Is.EqualTo(BambooProbeCombatSession.MobState.Return));
            Assert.That(m.hp, Is.EqualTo(87));
            for (int i = 0; i < 100 && m.state == BambooProbeCombatSession.MobState.Return; i++) Advance(.02f);
            Assert.That(m.position.x, Is.EqualTo(m.home.x).Within(.01f));
            Assert.That(m.hp, Is.EqualTo(87));
            Advance(60); Assert.That(m.hp, Is.EqualTo(87));
            Assert.That(m.engaged, Is.False);
            motor.GetComponent<Rigidbody2D>().position = new Vector2(44, 8);
            Advance(4); Assert.That(m.position.x, Is.InRange(m.walkX.x, m.walkX.y));
        }
        [Test] public void LandedHitRecoilsInsideRegionWithoutRestartingActionAndEvadeDoesNotReact()
        {
            var m = session.Mobs[0];
            float x = m.position.x;
            m.state = BambooProbeCombatSession.MobState.Attack; m.actionAt = session.Clock; m.attackFacing = -1;
            session.HurtMob(0, 1); float actionAt = m.actionAt;
            // Preserve the authoritative attack while testing recoil without AI choosing a new action.
            session.AIEnabled = true;
            Advance(.12f);
            Assert.That(m.position.x - x, Is.EqualTo(6f / 32).Within(.001f));
            Assert.That(m.actionAt, Is.EqualTo(actionAt));
            Assert.That(m.state, Is.EqualTo(BambooProbeCombatSession.MobState.Attack));
            m.view.PresentCombat(m, session.Clock, session.Definition.mobLock);
            Assert.That(m.view.CurrentPose, Is.Not.EqualTo(m.view.Definition.reaction));
            float hitAt = m.hitAt;
            session.HurtMob(0, 0); Assert.That(m.hitAt, Is.EqualTo(hitAt));
            m.position.x = m.walkX.y - .01f;
            session.HurtMob(0, 1); Advance(.12f);
            Assert.That(m.position.x, Is.LessThanOrEqualTo(m.walkX.y));
            session.ResetCombat();
            x = m.position.x; // Keep real authored support while testing recoil during chase.
            motor.GetComponent<Rigidbody2D>().position = m.position - Vector2.right * 6.3f;
            session.HurtMob(0, 1); Advance(.1f);
            Assert.That(m.position.x, Is.GreaterThan(x), "Chase translation must not swallow the short recoil");
            Assert.That(m.state, Is.EqualTo(BambooProbeCombatSession.MobState.Chase), "Recoil must not turn a valid chase into Return");
        }

        [Test] public void AcceptedAttackKeepsRecoilDirectionWhenPlayerCrossesTarget()
        {
            session.Select(0); session.Execute();
            motor.GetComponent<Rigidbody2D>().position = session.Mobs[0].position + Vector2.right * .1f;
            Advance(.12f);
            Assert.That(session.ResolvedHits, Is.EqualTo(1));
            Assert.That(session.Mobs[0].hitDirection, Is.EqualTo(1), "Recoil follows the accepted strike facing, not the caster's later position");
            Assert.That(session.Mobs[0].position.x, Is.GreaterThan(session.Mobs[0].home.x));
        }

        [Test] public void UnreachableEngagedTargetGetsGraceThenReturnsWithoutFacingJitter()
        {
            session.AIEnabled = true;
            var m = session.Mobs[0];
            m.position.x += .8f;
            motor.GetComponent<Rigidbody2D>().position = m.position + Vector2.up * 4;
            session.HurtMob(0, 10);
            int facing = m.facing;
            Advance(.4f);
            Assert.That(m.state, Is.Not.EqualTo(BambooProbeCombatSession.MobState.Return));
            Assert.That(m.hp, Is.EqualTo(m.stats.hp - 10));
            Assert.That(m.facing, Is.EqualTo(facing));
            Advance(.3f);
            Assert.That(m.state, Is.EqualTo(BambooProbeCombatSession.MobState.Return));
            Advance(.5f);
            Assert.That(m.hp, Is.EqualTo(m.stats.hp - 10));
        }

        [Test] public void PlayerHitShowsReactionDuringLocomotionAndPreservesAcceptedAttack()
        {
            session.AIEnabled = true;
            var m = session.Mobs[0];
            m.state = BambooProbeCombatSession.MobState.Attack;
            m.origin = m.position; m.actionAt = session.Clock - .3f; m.attackFacing = -1; m.resolved = false;
            Random.InitState(1);
            Advance(.02f);
            Assert.That(session.PlayerHP, Is.LessThan(250));
            visual.SendMessage("LateUpdate");
            Assert.That(visual.CurrentPose, Is.EqualTo(21));
            session.Select(0); session.Execute();
            Assert.That(session.PlayerActing, Is.True);
            int casts = session.PlayerCasts;
            visual.SendMessage("LateUpdate");
            Assert.That(visual.Phase, Is.EqualTo("Attack"));
            Assert.That(visual.CurrentPose, Is.Not.EqualTo(21));
            Advance(.12f);
            Assert.That(session.PlayerCasts, Is.EqualTo(casts));
            Assert.That(session.ResolvedHits, Is.EqualTo(1));
        }

        [Test] public void NativeSplashAndLocomotionHitPoseExpireWithoutChangingDamage()
        {
            var m = session.Mobs[0];
            Assert.That(session.Definition.hitSplash.Length, Is.EqualTo(3));
            session.HurtMob(0, 1);
            m.view.PresentCombat(m, session.Clock, session.Definition.mobLock);
            Assert.That(m.view.CurrentPose, Is.EqualTo(m.view.Definition.reaction));
            Assert.That(m.view.Visual.color, Is.EqualTo(Color.white));
            var splash = m.view.transform.Find("HitSplash");
            var renderer = splash.GetComponent<SpriteRenderer>();
            Assert.That(renderer.sprite, Is.EqualTo(session.Definition.hitSplash[0]));
            Assert.That(renderer.sprite.pixelsPerUnit, Is.EqualTo(96));
            Assert.That(splash.GetComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder, Is.EqualTo(95));
            Advance(.1f); m.view.PresentCombat(m, session.Clock, session.Definition.mobLock);
            Assert.That(renderer.sprite, Is.EqualTo(session.Definition.hitSplash[1]));
            Advance(.12f); m.view.PresentCombat(m, session.Clock, session.Definition.mobLock);
            Assert.That(renderer.sprite, Is.Null);
            Assert.That(m.view.CurrentPose, Is.Not.EqualTo(m.view.Definition.reaction));
            Assert.That(m.hp, Is.EqualTo(m.stats.hp - 1));
        }

        [UnityTest] public IEnumerator PlayerDeathUsesArtHitPoseAndSettlesWithoutDetachedGear()
        {
            session.AIEnabled = true;
            motor.GetComponent<Rigidbody2D>().position = session.Mobs[1].position - Vector2.right * .5f;
            session.Select(1);
            for(int i=0;i<70 && session.PlayerHP>0;i++) Advance(3);
            Assert.That(session.PlayerHP, Is.Zero);
            Advance(.6f); yield return null;
            Assert.That(visual.Phase, Is.EqualTo("DeadHold"));
            var root = visual.transform.Find("VisualRoot");
            Assert.That(root.Find("Head").GetComponent<SpriteRenderer>().sprite, Is.EqualTo(visual.Appearances.heads[visual.HeadIndex].hit));
            Assert.That(root.Find("WeaponBack").GetComponent<SpriteRenderer>().sprite, Is.Null);
            Assert.That(root.Find("Body").GetComponent<SpriteRenderer>().enabled, Is.True);
            Assert.That(root.Find("Body").GetComponent<SpriteRenderer>().color.a, Is.InRange(.54f, .76f));
            Assert.That(session.Focus, Is.EqualTo(1));
            motor.ResetProbe(); yield return null;
            Assert.That(root.Find("Body").GetComponent<SpriteRenderer>().enabled, Is.True);
            Assert.That(root.Find("Body").GetComponent<SpriteRenderer>().color, Is.EqualTo(Color.white));
            Assert.That(root.localPosition, Is.EqualTo(Vector3.zero));
        }

        [Test] public void PresentationCannotCauseDamageAndMirrorNeverChangesPhysics()
        {
            var view = session.Mobs[0].view;
            int hp = session.PlayerHP;
            view.Mode = BambooProbeMobPreview.PreviewMode.Attack;
            for (int i = 0; i < 100; i++) view.Sample(i * .1f);
            Assert.That(session.PlayerHP, Is.EqualTo(hp));
            float x = motor.Position.x;
            for (int outfit = 0; outfit < 4; outfit++)
            {
                visual.OutfitIndex = outfit;
                Assert.That(visual.Appearances.outfits[outfit].groundAttack.Length, Is.EqualTo(6));
                Assert.That(visual.Appearances.outfits[outfit].airAttack.Length, Is.EqualTo(6));
                for (int frame = 0; frame < 6; frame++)
                    foreach (int face in new[] {-1, 1}) { visual.SampleAttack(frame, false, face); visual.SampleAttack(frame, true, face); }
            }
            Assert.That(motor.Position.x, Is.EqualTo(x));
            var root = visual.transform.Find("VisualRoot");
            int playerOrder = root.GetComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder;
            foreach (var m in session.Mobs)
            {
                Assert.That(m.view.GetComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder, Is.LessThan(playerOrder));
                var effects = m.view.transform.Find("CombatEffects").GetComponent<UnityEngine.Rendering.SortingGroup>();
                Assert.That(effects.sortAtRoot, Is.True);
                Assert.That(effects.sortingOrder, Is.GreaterThan(playerOrder));
            }
            Assert.That(root.Find("Body").GetComponent<SpriteRenderer>().sortingOrder, Is.EqualTo(10));
            Assert.That(root.Find("Head").GetComponent<SpriteRenderer>().sortingOrder, Is.EqualTo(20));
            Assert.That(root.Find("Front").GetComponent<SpriteRenderer>().sortingOrder, Is.EqualTo(30));
            Assert.That(root.Find("ActionWeapon").GetComponent<SpriteRenderer>().sortingOrder, Is.EqualTo(40));
            Assert.That(root.Find("WeaponHand").GetComponent<SpriteRenderer>().sortingOrder, Is.EqualTo(50));
        }
        [TestCase(45, 5, 1f, false, 43)]
        [TestCase(45, 5, 1f, true, 64)]
        [TestCase(1, 1000, .95f, false, 1)]
        public void DamageUsesContractRoundingAndMinimum(int atk, int def, float variation, bool crit, int result)
            => Assert.That(BambooProbeCombatSession.Damage(atk, def, variation, crit), Is.EqualTo(result));

        [UnityTest] public IEnumerator HoldingExecuteDoesNotRepeatAndDevPointerIsExcluded()
        {
            keyboard = InputSystem.AddDevice<Keyboard>();
            var input = session.GetComponent<BambooProbeInput>(); input.enabled = true;
            input.SendMessage("OnApplicationFocus", true);
            session.enabled = true; session.Select(0);
            yield return null; // Settle action enable/device state before the first button edge.
            input.SendMessage("OnApplicationFocus", true);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            yield return null;
            for (int i = 0; i < 50; i++) yield return new WaitForFixedUpdate();
            Assert.That(session.PlayerCasts, Is.EqualTo(1), session.Feedback+" pos="+motor.Position+" focus="+session.Focus);
            var tools = session.GetComponent<BambooProbeDebugTools>(); tools.IsOpen = true;
            Assert.That(tools.ContainsPointer(new Vector2(Screen.safeArea.xMax - 30, Screen.safeArea.yMax - 90)), Is.True);
            Assert.That(tools.ContainsPointer(new Vector2(30, 200)), Is.False);
            InputSystem.RemoveDevice(keyboard); keyboard = null;
        }
    }
}
#endif
