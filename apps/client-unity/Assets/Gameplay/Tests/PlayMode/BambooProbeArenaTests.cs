#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using HuyenLo.Probes;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Tilemaps;

namespace HuyenLo.ProbeTests
{
    public sealed class BambooProbeArenaTests
    {
        private BambooProbeArena arena;
        private BambooProbeCombatSession combat;
        private BambooProbeMotor motor;
        private Random.State random;
        private Keyboard keyboard;
        private InputSettings.EditorInputBehaviorInPlayMode editorInput;
        private InputSettings.BackgroundBehavior background;
        private bool runInBackground;
        [UnitySetUp] public IEnumerator Setup()
        {
            random=Random.state;Random.InitState(1);
            editorInput=InputSystem.settings.editorInputBehaviorInPlayMode;background=InputSystem.settings.backgroundBehavior;runInBackground=Application.runInBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;Application.runInBackground=true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/CombatArena.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            arena=Object.FindAnyObjectByType<BambooProbeArena>();combat=arena.GetComponent<BambooProbeCombatSession>();
            var econ = arena.GetComponent<HuyenLo.Probes.Economy.ArenaEconomySession>();
            if (econ != null) econ.enabled = false;
            combat.RequireWeaponToAttack = false;
            combat.HasEquippedWeapon = true;
            var vis = arena.GetComponent<BambooProbeVisual>();
            if (vis != null) vis.HasWeapon = true;
            motor=arena.GetComponent<BambooProbeMotor>();
            arena.GetComponent<BambooProbeInput>().enabled=false;combat.enabled=false;combat.AIEnabled=false;combat.Invulnerable=true;
            combat.FastSkillCooldowns=false;
            combat.AcquireMode=BambooProbeCombatSession.FocusAcquireMode.AutoProximity;
            arena.ChangeMob(1);arena.SetMobLevel(20);
            Assert.IsTrue(motor.PlaceOnGround(combat.Mobs[0].home+Vector2.left*.8f));
            yield return new WaitForFixedUpdate();
        }
        [TearDown] public void Cleanup()
        {
            if(keyboard!=null)InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.editorInputBehaviorInPlayMode=editorInput;InputSystem.settings.backgroundBehavior=background;Application.runInBackground=runInBackground;
            Random.state=random;
        }
        private void Advance(float seconds) {for(int i=0;i<Mathf.CeilToInt(seconds/.01f);i++)combat.Step(.01f);}
        [Test] public void CompleteRosterNpcGalleryAndSingleBossSurviveSceneSerialization()
        {
            Assert.AreEqual(9,arena.Roster.Length);Assert.AreEqual(7,arena.Npcs.Length);
            CollectionAssert.AreEquivalent(new[]{"arena-0","arena-53","arena-131","arena-134","arena-178","arena-222","arena-203","arena-218","arena-141"},arena.Roster.Select(d=>d.id));
            Assert.AreEqual("arena-141",arena.Roster.Single(d=>d.boss).id);
            Assert.IsFalse(arena.Roster[6].boss);Assert.IsFalse(arena.Roster[7].boss);
            foreach(var d in arena.Roster) {Assert.IsTrue(d.poses.All(s=>s!=null));Assert.Greater(d.attack.Length,0);}
            foreach(var n in arena.Npcs) {Assert.IsNotNull(n.view);Assert.AreEqual(2,n.frames.Length);Assert.IsTrue(n.frames.All(s=>s!=null));}
            Assert.AreEqual(.9f,BambooProbeArena.NpcIdleCycleSeconds);
            Assert.AreEqual(.3f,BambooProbeArena.NpcIdleFirstFrameSeconds);
            CollectionAssert.AreEquivalent(new[]{1,2,3,4},combat.Mobs.Where(m=>m.spawnGroup.StartsWith("Regular_")).GroupBy(m=>m.spawnGroup).Select(g=>g.Count()));
            foreach(string group in new[]{"Roof","Suspended","ShallowWest","ShallowEast","GroveFloor","WaterBridge","TerraceLow","TerraceMid","TerraceTop"})Assert.IsTrue(combat.Mobs.Any(m=>m.spawnGroup==group));
        }
        [Test] public void FlyingPatrolDirectionIsNotOverwrittenByPlayerSide()
        {
            arena.ChangeMob(3);combat.AIEnabled=true;
            var m=combat.Mobs[0];
            Assert.IsTrue(motor.PlaceOnGround(m.home+Vector2.left*.5f));
            m.position=m.home;m.previous=m.position;m.engaged=true;m.state=BambooProbeCombatSession.MobState.Patrol;
            m.patrolTarget=m.position.x+1;m.patrolRestUntil=combat.Clock;m.nextAttack=combat.Clock+10;m.facing=1;
            float before=m.position.x;Advance(.10f);
            Assert.Greater(m.position.x,before);
            Assert.AreEqual(1,m.facing,"Flight lane direction must win over player-side facing while patrolling");
        }
        [Test] public void ReloadedCombatAndPresentersRebuildCachesWithoutDuplicatingChildren()
        {
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            var preview=arena.GetComponent<BambooProbeSkillPreview>();var view=combat.Mobs[0].view;
            int renderers=arena.GetComponentsInChildren<Renderer>(true).Length+view.GetComponentsInChildren<Renderer>(true).Length;
            preview.enabled=false;view.enabled=false;
            var shots=(SpriteRenderer[])typeof(BambooProbeMobPreview).GetField("shots",flags).GetValue(view);
            System.Array.Clear(shots,0,shots.Length);
            var arrows=(SpriteRenderer[])typeof(BambooProbeSkillPreview).GetField("arrows",flags).GetValue(preview);
            System.Array.Clear(arrows,0,arrows.Length);
            typeof(BambooProbeSkillPreview).GetField("impactClips",flags).SetValue(preview,null);
            combat.Mobs[0].stats=null;
            view.enabled=true;preview.enabled=true;combat.enabled=true;combat.enabled=false;
            Assert.IsNotNull(combat.Mobs[0].stats,"Runtime mob state must be restored after script reload");
            Assert.IsTrue(shots.All(r=>r!=null));Assert.IsTrue(arrows.All(r=>r!=null));
            Assert.AreEqual(renderers,arena.GetComponentsInChildren<Renderer>(true).Length+view.GetComponentsInChildren<Renderer>(true).Length);
            Assert.DoesNotThrow(()=>view.PresentCombat(combat.Mobs[0],combat.Clock,combat.Definition.mobLock));
            Assert.DoesNotThrow(()=>{preview.PlayCombat(5,1,motor.Position,combat.Mobs[0].home,.1f,.3f);preview.PresentLandedHit(0,combat.Mobs[0]);preview.Stop();});
        }
        [Test] public void SameLevelAlwaysUsesTheSameHpAndAttackAcrossEveryAppearance()
        {
            int hp=-1,attack=-1;
            for(int i=1;i<arena.Roster.Length-1;i++)
            {
                arena.ChangeMob(i);Assert.AreEqual(arena.Roster[i].level,arena.MobLevel);
                arena.SetMobLevel(13);
                if(i==1) {hp=combat.Mobs[0].stats.hp;attack=combat.Mobs[0].stats.attack;}
                Assert.IsTrue(combat.Mobs.Where(m=>!m.fixedAppearance).All(m=>m.stats.hp==hp && m.stats.attack==attack && m.stats.level==13));
            }
            Assert.AreEqual(819,hp);Assert.AreEqual(59,attack);
            Assert.AreEqual(114,BambooProbeCombatSession.StatsAtLevel("fixture",4,combat.Definition.wolf).hp);
        }
        [Test] public void LevelAndClassLockSelectionWithoutCastingOrSpendingMp()
        {
            combat.SetPlayerClass(1);combat.SetPlayerLevel(5);
            int mpAfterLv5=combat.PlayerMP;
            Assert.IsTrue(combat.SelectSkill(1));Assert.IsFalse(combat.SelectSkill(2));Assert.AreEqual(1,combat.SelectedSkill);
            combat.SetPlayerLevel(10);Assert.IsTrue(combat.SelectSkill(2));Assert.IsFalse(combat.SelectSkill(3));
            combat.SetPlayerLevel(17);Assert.IsTrue(combat.SelectSkill(3));Assert.IsFalse(combat.SelectSkill(6));
            combat.SetPlayerClass(0);combat.SelectSlot(2);Assert.AreEqual(0,combat.SelectedSkill);
            Assert.AreEqual(0,combat.PlayerCasts);Assert.AreEqual(mpAfterLv5,combat.PlayerMP);
        }
        [Test] public void AutoFocusIsStickyAcquiresOnEntryAndReacquiresWithoutCastingAfterDeath()
        {
            combat.SetPlayerClass(1);Advance(.02f);Assert.AreEqual(0,combat.Focus);Assert.AreEqual(BambooProbeCombatSession.FocusMode.Auto,combat.Selection);
            combat.Mobs[1].position=combat.Mobs[0].position+Vector2.left*.3f;Advance(.02f);Assert.AreEqual(0,combat.Focus,"A nearer target cannot steal a valid focus");
            combat.HurtMob(0,combat.Mobs[0].hp);Assert.AreEqual(1,combat.Focus);Assert.AreEqual(0,combat.PlayerCasts);
            Advance(.02f);combat.ClearFocus();Advance(.1f);Assert.AreEqual(-1,combat.Focus,"Esc-clear must not immediately auto-select the same candidates");
            combat.Mobs[2].position=motor.Position+Vector2.right;Advance(.02f);Assert.GreaterOrEqual(combat.Focus,0,"A new local candidate event permits acquisition");
            Assert.AreEqual(0,combat.PlayerCasts);Assert.AreEqual(combat.MaxMP,combat.PlayerMP);
        }
        [TestCase(false)]
        [TestCase(true)]
        public void AnExistingCandidateCanTakeOverWhenThePreviousTargetIsTooFar(bool manualPin)
        {
            combat.SetPlayerClass(1);
            var initial=combat.Mobs[0];var candidate=combat.Mobs[1];
            candidate.position=motor.Position+Vector2.left*.8f;
            combat.Select(0,manualPin?BambooProbeCombatSession.FocusMode.Explicit:BambooProbeCombatSession.FocusMode.Auto);
            Advance(.02f);
            Assert.AreEqual(0,combat.Focus);
            initial.position=motor.Position+Vector2.right*9;
            var input=combat.GetComponent<BambooProbeInput>();
            if(manualPin)input.AutoMode=BambooProbeInput.AttackMode.Stationary;
            Advance(.02f);
            Assert.AreEqual(manualPin?0:1,combat.Focus);
            if(manualPin)
            {
                initial.position=motor.Position+Vector2.right*13;
                Advance(.02f);
                Assert.AreEqual(1,combat.Focus);
                Assert.AreEqual(BambooProbeInput.AttackMode.Manual,input.AutoMode);
            }
            Assert.AreEqual(BambooProbeCombatSession.FocusMode.Auto,combat.Selection);
            Assert.AreEqual(0,combat.PlayerCasts);
            Assert.AreEqual(combat.MaxMP,combat.PlayerMP);
        }
        [Test] public void TabCyclesReachableTargetsBeforeAnUnreachableLayer()
        {
            foreach(var m in combat.Mobs)m.hp=0;
            combat.SetPlayerClass(1);
            for(int i=0;i<3;i++)
            {
                var m=combat.Mobs[i];m.hp=100;
                m.position=motor.Position+(i==0?Vector2.up*4:Vector2.right*(i*.6f));
            }
            combat.Select(0);
            combat.Cycle(1);Assert.AreEqual(1,combat.Focus);
            combat.Cycle(1);Assert.AreEqual(2,combat.Focus);
            combat.Cycle(1);Assert.AreEqual(1,combat.Focus);
            combat.Cycle(-1);Assert.AreEqual(2,combat.Focus);
            Assert.AreEqual(BambooProbeCombatSession.FocusMode.Explicit,combat.Selection);
        }
        [Test] public void DemoSkillSelectionChangesClassWithoutCastingResettingCooldownOrUnlockingHigherLevels()
        {
            combat.SelectDemoSkill(1);combat.Select(0);combat.Execute();float cooldown=combat.SkillCooldown(1);int mp=combat.PlayerMP;
            Assert.IsTrue(combat.SelectDemoSkill(6));Assert.AreEqual(2,combat.PlayerClass);Assert.AreEqual(6,combat.SelectedSkill);
            Assert.IsTrue(combat.GetComponent<BambooProbeVisual>().UseBow);
            Assert.AreEqual(cooldown,combat.SkillCooldown(1));Assert.AreEqual(mp,combat.PlayerMP);Assert.AreEqual(1,combat.PlayerCasts);
            Advance(.19f);Assert.AreEqual(1,combat.ResolvedHits,"Accepted Sword action survives a DEV class selection");
            combat.SetPlayerLevel(5);Assert.IsFalse(combat.SelectDemoSkill(3));Assert.AreEqual(2,combat.PlayerClass);Assert.AreEqual(4,combat.SelectedSkill);
            Assert.IsTrue(combat.SelectDemoSkill(1));Assert.AreEqual(1,combat.PlayerClass);
        }
        [Test] public void UnlimitedMpBypassesOnlyCostAndDisablingItResumesTheStoredPool()
        {
            combat.UnlimitedMP=true;combat.TestDamageEnabled=true;combat.TestDamage=1;combat.SelectDemoSkill(3);
            for(int i=0;i<15;i++)
            {
                combat.Mobs[0].position=combat.Mobs[0].previous=combat.Mobs[0].home;combat.Mobs[0].recoilLeft=0;
                combat.Select(0);combat.Execute();Assert.AreEqual(i+1,combat.PlayerCasts);
                combat.Execute();Assert.AreEqual(i+1,combat.PlayerCasts,"Unlimited MP cannot bypass cooldown/action lock");Advance(6.1f);
            }
            Assert.AreEqual(combat.MaxMP,combat.PlayerMP);
            combat.UnlimitedMP=false;combat.Select(0);combat.Execute();Assert.AreEqual(combat.MaxMP-16,combat.PlayerMP);
            Advance(6.1f);combat.UnlimitedMP=true;combat.Execute();Assert.AreEqual(combat.MaxMP-16,combat.PlayerMP);
        }
        [Test] public void LocalCycleKeepsGroupsTogetherReversesAndClickUsesTheVisibleBodySize()
        {
            foreach(var m in combat.Mobs)m.hp=0;
            for(int i=0;i<3;i++)
            {
                var m=combat.Mobs[i];m.hp=100;m.position=motor.Position+Vector2.right*(i+1);m.home=m.position;
                m.walkX=new Vector2(motor.Position.x-1,motor.Position.x+5);m.spawnGroup=i==2?"other":"local";
            }
            combat.ClearFocus();combat.Cycle(1);Assert.AreEqual(0,combat.Focus);combat.Cycle(1);Assert.AreEqual(1,combat.Focus);
            combat.Mobs[1].position=motor.Position+Vector2.right*.1f;
            combat.Cycle(1);Assert.AreEqual(2,combat.Focus);combat.Cycle(1);Assert.AreEqual(0,combat.Focus);combat.Cycle(-1);Assert.AreEqual(2,combat.Focus);
            var boss=combat.Mobs.Single(m=>m.view.Definition.boss);boss.hp=100;boss.position=motor.Position+Vector2.right*5;
            float bodyEdge=boss.view.Definition.statusSize.x*boss.view.Definition.visualScale/2-.05f;
            Assert.Greater(bodyEdge,1.3f);
            combat.SelectAt(boss.position+Vector2.right*bodyEdge+Vector2.up*.4f);
            Assert.AreEqual(System.Array.IndexOf(combat.Mobs,boss),combat.Focus,"The edge of a large body remains clickable");
            Assert.AreEqual(0,combat.PlayerCasts);Assert.AreEqual(combat.MaxMP,combat.PlayerMP);
        }
        [Test] public void AutoFocusUsesNsoMaxAxisDistanceInsideTheApprovedExecutionEnvelope()
        {
            combat.SelectDemoSkill(4);foreach(var m in combat.Mobs)m.hp=0;
            combat.Mobs[0].hp=combat.Mobs[1].hp=100;
            combat.Mobs[0].position=motor.Position+new Vector2(1.2f,0);
            combat.Mobs[1].position=motor.Position+new Vector2(1,1);
            combat.ClearFocus();Advance(.02f);Assert.AreEqual(1,combat.Focus);Assert.AreEqual(0,combat.PlayerCasts);
        }
        [Test] public void BasicAutoFocusUsesNsoMaxAxisDistance()
        {
            typeof(BambooProbeCombatSession).GetField("skillsEnabled",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(combat,false);
            foreach(var m in combat.Mobs)m.hp=0;
            combat.Mobs[0].hp=combat.Mobs[1].hp=100;
            combat.Mobs[0].position=motor.Position+new Vector2(1.2f,0);
            combat.Mobs[1].position=motor.Position+new Vector2(1,1);
            combat.Select(0,BambooProbeCombatSession.FocusMode.Auto);combat.HurtMob(0,100);
            Assert.AreEqual(1,combat.Focus);
        }
        [Test] public void NsoStatusSpritesHoldFrozenPoseAndClearOnThawDeathAndReset()
        {
            Assert.AreEqual("Small290",combat.Definition.freeze.name);Assert.AreEqual(0,combat.Definition.freeze.pivot.y);
            CollectionAssert.AreEqual(new[]{"Small1013","Small1014","Small1015","Small1016"},combat.Definition.burn.Select(s=>s.name));
            foreach(var sprite in combat.Definition.burn.Append(combat.Definition.freeze))Assert.AreEqual(96,sprite.pixelsPerUnit);
            var m=combat.Mobs[0];var view=m.view;view.ShowPose(view.Definition.move[0]);int pose=view.CurrentPose;
            m.hitAt=-100;m.frozenUntil=.5f;m.burnUntil=.8f;m.state=BambooProbeCombatSession.MobState.Patrol;
            view.PresentCombat(m,.2f,.8f);Assert.AreEqual(pose,view.CurrentPose);
            var sprites=view.GetComponentsInChildren<SpriteRenderer>();var ice=sprites.Single(s=>s.name=="NsoFreeze290");var fire=sprites.Single(s=>s.name=="NsoBurn1013");
            Assert.AreSame(combat.Definition.freeze,ice.sprite);Assert.IsNotNull(fire.sprite);
            Assert.That(ice.transform.localScale.x,Is.InRange(.6f,1.6f));Assert.Less(ice.bounds.size.y,view.Definition.statusSize.y*.6f);
            Assert.That(fire.transform.localScale.x,Is.InRange(.55f,1.05f));
            Assert.IsNotNull(combat.Definition.critIcon,"BambooProbeCombat.asset must have a critIcon assigned");
            Assert.AreEqual("−120",BambooProbeCombatText.Label(120,true));
            Assert.Greater(BambooProbeCombatText.Tint(120,true,false).g,.6f);
            view.PresentCombat(m,.6f,.8f);Assert.IsNull(ice.sprite);Assert.IsNotNull(fire.sprite);
            m.state=BambooProbeCombatSession.MobState.Dead;view.PresentCombat(m,.7f,.8f);Assert.IsNull(ice.sprite);Assert.IsNull(fire.sprite);
            m.state=BambooProbeCombatSession.MobState.Return;m.frozenUntil=m.burnUntil=combat.Clock+2;Advance(.02f);
            Assert.AreEqual(0,m.frozenUntil);Assert.AreEqual(0,m.burnUntil);view.PresentCombat(m,combat.Clock,.8f);Assert.IsNull(ice.sprite);Assert.IsNull(fire.sprite);
            view.ResetPreview();Assert.IsNull(ice.sprite);Assert.IsNull(fire.sprite);
            Assert.AreEqual(new Vector2(-0.36f,2.32f),BambooProbeMobPreview.BurnOffset(0,new Vector2(2,4)));
            Assert.AreEqual(new Vector2(0.36f,2.56f),BambooProbeMobPreview.BurnOffset(4,new Vector2(2,4)));
            Assert.AreEqual(new Vector2(-0.32f,1.28f),BambooProbeMobPreview.BurnOffset(8,new Vector2(2,4)));
            Assert.AreEqual(new Vector2(0.32f,1.68f),BambooProbeMobPreview.BurnOffset(12,new Vector2(2,4)));
        }
        [Test] public void NativePixelChainDrawsEveryResolvedTargetAndNeverConsumesGameplayRandom()
        {
            var chain=combat.GetComponentInChildren<BambooProbeNsoChain>();
            Random.InitState(123);float expected=Random.value;Random.InitState(123);
            chain.Begin(new[]{Vector2.zero,new Vector2(2,1),new Vector2(2.5f,.5f)},3);
            Assert.Greater(chain.VertexCount,0);Assert.AreEqual(expected,Random.value);
            var renderer=chain.GetComponent<MeshRenderer>();Assert.IsTrue(renderer.enabled);chain.Sample(.401f);Assert.IsFalse(renderer.enabled);
            chain.Begin(new[]{Vector2.zero},1);Assert.AreEqual(0,chain.VertexCount);Assert.IsFalse(renderer.enabled);
            chain.Begin(new[]{Vector2.zero,new Vector2(2.9f,0),new Vector2(-2.9f,0)},3);Assert.AreEqual(3,chain.TargetCount);Assert.Greater(chain.VertexCount,0);
            chain.Begin(new[]{Vector2.zero,new Vector2(3.3f,0),new Vector2(0,1.2f)},3);
            Assert.AreEqual(3,chain.TargetCount,"The renderer does not drop a valid secondary from the authority result");
            Assert.Greater(chain.VertexCount,0);Assert.IsTrue(renderer.enabled);
            chain.Clear();Assert.AreEqual(0,chain.TargetCount);
        }
        [Test] public void BowPoseTailReturnsToIdleDuringRemainingLockWithoutASecondBasicAttack()
        {
            combat.SelectDemoSkill(4);combat.Select(0);combat.Execute();
            combat.GetComponent<BambooProbeSkillPreview>().Stop();Advance(.2f);Assert.IsTrue(combat.PlayerActing);
            var visual=combat.GetComponent<BambooProbeVisual>();visual.SendMessage("LateUpdate");
            Assert.AreEqual("Idle",visual.Phase);Assert.LessOrEqual(visual.CurrentPose,1);Assert.IsTrue(visual.UseBow);
        }
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void BowFollowsThroughWithItsHeldWeaponThenShowsTheStowedBow(int skill)
        {
            var art=combat.GetComponent<BambooProbeSkillPreview>();
            combat.SelectDemoSkill(skill);combat.Select(0);combat.Execute();
            var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
            var started=typeof(BambooProbeSkillPreview).GetField("started",flags);
            bool BowHeld()=>art.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.name.StartsWith("SkillPreview") && r.sortingOrder==230 && r.sprite!=null);
            started.SetValue(art,Time.time-(combat.ActionHitDelay+.08f));
            art.SendMessage("LateUpdate");Assert.IsTrue(art.OverridesPose);Assert.IsTrue(BowHeld());
            started.SetValue(art,Time.time-(combat.ActionHitDelay+.12f));
            art.SendMessage("LateUpdate");Assert.IsTrue(art.OverridesPose);Assert.IsFalse(BowHeld());
            var visual=combat.GetComponent<BambooProbeVisual>();
            Assert.IsTrue(visual.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.sprite==visual.Appearances.bow));
        }
        [Test] public void FastCooldownsAreDevOnlyAndNeverResetAnAlreadyCommittedDeadline()
        {
            combat.FastSkillCooldowns=true;
            foreach(int skill in new[]{2,5})Assert.AreEqual(.6f,combat.SkillCooldownDuration(skill));
            foreach(int skill in new[]{3,6})Assert.AreEqual(.9f,combat.SkillCooldownDuration(skill));
            Assert.AreEqual(.9f,BambooProbeCombatSession.Skills[2].cooldown);Assert.AreEqual(6,BambooProbeCombatSession.Skills[3].cooldown);
            combat.SelectDemoSkill(3);combat.Select(0);combat.Execute();Assert.AreEqual(.9f,combat.SkillCooldown(3),.001f);
            combat.FastSkillCooldowns=false;Assert.AreEqual(.9f,combat.SkillCooldown(3),.001f);Assert.AreEqual(6,combat.SkillCooldownDuration(3));
        }
        [UnityTest] public IEnumerator AllSixClassSkillsLockGroundTranslationAndFacingUntilActionEndsThenRestoreHeldMovement()
        {
            combat.enabled=true;combat.TestDamageEnabled=true;combat.TestDamage=1;combat.UnlimitedMP=true;
            for(int skill=1;skill<=6;skill++)
            {
                combat.ResetCombat();combat.SelectDemoSkill(skill);motor.PlaceOnGround(combat.Mobs[0].home+Vector2.left*.8f,-1);
                yield return new WaitForFixedUpdate();combat.Select(0);combat.Execute();var at=motor.Position;
                Assert.AreEqual(1,combat.PlayerCasts);Assert.AreEqual(1,motor.Facing);
                while(combat.PlayerActing)
                {
                    motor.SubmitIntent(-1,true,true,false);yield return new WaitForFixedUpdate();
                    if(!combat.PlayerActing)break;
                    Assert.Less(Mathf.Abs(motor.Position.x-at.x),.025f,"Ground lock skill "+skill);Assert.IsTrue(motor.Grounded);Assert.AreEqual(1,motor.Facing);
                }
                motor.SubmitIntent(-1,false,false,true);for(int i=0;i<4;i++)yield return new WaitForFixedUpdate();
                Assert.Less(motor.Velocity.x,0);Assert.AreEqual(-1,motor.Facing);
            }
        }
        [UnityTest] public IEnumerator AirCastKeepsHorizontalMomentumAndGravityWithoutTakingReverseInput()
        {
            combat.enabled=true;combat.SelectDemoSkill(5);combat.TestDamageEnabled=true;combat.TestDamage=1;
            motor.SubmitIntent(1,true,true,false);for(int i=0;i<3;i++)yield return new WaitForFixedUpdate();Assert.IsFalse(motor.Grounded);
            float velocity=motor.Velocity.x,y=motor.Velocity.y;combat.Select(0);combat.Execute();Assert.AreEqual(1,combat.PlayerCasts);
            motor.SubmitIntent(-1,false,false,true);for(int i=0;i<4;i++)yield return new WaitForFixedUpdate();
            Assert.AreEqual(velocity,motor.Velocity.x,.01f);Assert.Less(motor.Velocity.y,y);
        }
        [Test] public void BowTargetExplosionSpritesNeverPaintAtTheCasterAndSourceTailDoesNotMirrorWithLocomotion()
        {
            combat.SelectDemoSkill(5);combat.Select(0);combat.Execute();var art=combat.GetComponent<BambooProbeSkillPreview>();
            var impacts=art.Data.profiles[5].stand.SelectMany(f=>f.draws).Where(d=>d.role=="target-impact" || d.role=="source-vfx-2").Select(d=>art.Data.sprites[d.sprite].name).ToArray();
            art.Sample(8);var layers=art.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.name.StartsWith("SkillPreview") && r.sprite!=null).ToArray();
            Assert.IsFalse(layers.Any(r=>impacts.Contains(r.sprite.name)),"Target explosions belong only to actual targets");
            combat.ResetCombat();combat.SelectDemoSkill(3);combat.Select(0);combat.Execute();
            art.Sample(1);layers=art.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.name.StartsWith("SkillPreview") && r.GetComponent<UnityEngine.Rendering.SortingGroup>()?.enabled==true && r.sprite!=null).ToArray();
            Assert.IsNotEmpty(layers);var positions=layers.Select(r=>r.transform.position).ToArray();
            art.transform.position+=Vector3.right;combat.GetComponent<BambooProbeVisual>().SampleSkillPose(14,false,-1);art.Sample(1);
            for(int i=0;i<layers.Length;i++)Assert.AreEqual(positions[i],layers[i].transform.position);
        }
        [Test] public void ApproachRejectsMissingSupportEvenWhenTheTargetIsNearAndVisible()
        {
            var m=combat.Mobs[0];m.position=motor.Position+Vector2.right*3;combat.SelectDemoSkill(1);combat.Select(0);
            var ground=Physics2D.RaycastAll(motor.Position+Vector2.up*.1f,Vector2.down,.2f).Select(h=>h.collider).FirstOrDefault(c=>c.GetComponent<BambooProbeSurface>()!=null);Assert.IsNotNull(ground);
            try{ground.enabled=false;Physics2D.SyncTransforms();combat.Execute();Assert.IsFalse(combat.Pending);Assert.AreEqual(0,combat.PlayerCasts);Assert.AreEqual(combat.MaxMP,combat.PlayerMP);}
            finally{ground.enabled=true;Physics2D.SyncTransforms();}
        }
        [Test] public void LinhOrnamentOnlyAppearsOnValidLivingLinhAndNeverAddsAStatusToDummyOrBoss()
        {
            CollectionAssert.AreEqual(new[]{"Effect214-0","Effect214-1","Effect214-2","Effect214-3"},combat.Definition.linhOrnament.Select(f=>f.name));
            foreach(var m in combat.Mobs)
            {
                m.view.PresentCombat(m,combat.Clock,.8f);var ornament=m.view.GetComponentsInChildren<SpriteRenderer>().Single(r=>r.name=="LinhBodyAura");
                Assert.AreEqual(m.IsLinhBien,ornament.sprite!=null);
                if(!m.IsLinhBien)continue;
                Assert.Greater(ornament.bounds.size.x,m.view.Definition.statusSize.x*m.view.Definition.visualScale);
                Assert.AreEqual(Color.white,ornament.color);
                Assert.IsNull(m.view.transform.Find("LinhBienAura"));
                m.state=BambooProbeCombatSession.MobState.Dead;m.view.PresentCombat(m,combat.Clock,.8f);Assert.IsNull(ornament.sprite);
            }
        }
        [UnityTest] public IEnumerator ApproachCanEnterFromOutsideMobWalkRegionOnContinuousGroundAndCommitsOnce()
        {
            combat.enabled=true;combat.SelectDemoSkill(1);combat.TestDamageEnabled=true;combat.TestDamage=1;
            var m=combat.Mobs[0];motor.PlaceOnGround(new Vector2(m.walkX.x-.2f,m.home.y));yield return new WaitForFixedUpdate();
            m.position=new Vector2(m.walkX.x+3,m.home.y);m.previous=m.position;combat.Select(0);combat.Execute();
            Assert.IsTrue(combat.Pending);Assert.AreEqual(combat.MaxMP,combat.PlayerMP);
            for(int i=0;i<85 && combat.PlayerCasts==0;i++){yield return new WaitForFixedUpdate();yield return null;}
            Assert.AreEqual(1,combat.PlayerCasts);Assert.IsFalse(combat.Pending);Assert.AreEqual(combat.MaxMP-2,combat.PlayerMP);
        }
        [UnityTest, Category("Water")] public IEnumerator BothShallowChannelsHaveRealBedsAndOnlySlowAtWaterLevel()
        {
            var dev=arena.GetComponent<BambooProbeDebugTools>();dev.TeleportToCheckpoint(10);yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
            Assert.AreEqual(.75f,motor.Position.y,.02f);motor.SetMove(1);for(int i=0;i<10;i++)yield return new WaitForFixedUpdate();float waterSpeed=motor.Velocity.x;
            dev.TeleportToCheckpoint(11);yield return new WaitForFixedUpdate();motor.SetMove(1);for(int i=0;i<10;i++)yield return new WaitForFixedUpdate();
            Assert.AreEqual(3.75f,motor.Position.y,.02f);Assert.Greater(motor.Velocity.x,waterSpeed*1.7f);
            Assert.AreEqual(1,combat.Mobs.Count(m=>m.view.Definition.boss));Assert.IsTrue(combat.Mobs.Single(m=>m.view.Definition.boss).home.x>109);
            var river=GameObject.Find("RiverShallow").GetComponent<BoxCollider2D>();
            Assert.AreEqual(2f,GameObject.Find("MapRoot_CombatArena/ShallowWater").GetComponent<Tilemap>().animationFrameRate);
            Assert.IsTrue(river.isTrigger);
            Assert.AreEqual(7f/16,river.bounds.size.y,.001f);
            Assert.IsFalse(combat.Mobs.Any(m=>m.home.y<river.bounds.max.y && m.walkX.x<river.bounds.max.x && m.walkX.y>river.bounds.min.x));
            dev.TeleportToCheckpoint(14);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(motor.Grounded);
            Assert.AreEqual(2.25f,motor.Position.y,.03f);
            motor.SetMove(-1);
            for(int i=0;i<10;i++)yield return new WaitForFixedUpdate();
            Assert.AreEqual(-waterSpeed,motor.Velocity.x,.03f);
            motor.SubmitIntent(0,true,false,false);
            float apex=motor.Position.y;
            for(int i=0;i<70;i++)
            {
                yield return new WaitForFixedUpdate();
                apex=Mathf.Max(apex,motor.Position.y);
            }
            Assert.AreEqual(1,motor.JumpCount);
            Assert.Greater(apex,3.75f,"A jump from the channel clears its overhead bridge");
            Assert.IsTrue(motor.Grounded);
            Assert.AreEqual(3.75f,motor.Position.y,.03f,"Jump back onto the bridge from the shallow bed");
        }
        [UnityTest] public IEnumerator BothMap058FallsLandOnOneShallowBedAndStoneRimAppearsOnlyInOverview()
        {
            var back=GameObject.Find("BackgroundBamboo").GetComponent<UnityEngine.Tilemaps.Tilemap>();
            var fall=back.GetTile(new Vector3Int(67,6,0));
            Assert.AreEqual("Map058Waterfall",fall.name);
            Assert.AreNotSame(fall,back.GetTile(new Vector3Int(67,7,0)));
            for(int y=2;y<=24;y++)for(int x=90;x<=91;x++)
                Assert.AreSame(fall,back.GetTile(new Vector3Int(x,y,0)),"The east waterfall continues to the top of the view");
            var topCrown=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.Tile>("Assets/GameArt/Probes/CombatArena/Terrain_47.asset");
            Assert.IsNotNull(topCrown);
            Assert.AreSame(topCrown,back.GetTile(new Vector3Int(65,10,0)),"058 has another layer of leaves further down the same trunk");
            Assert.AreSame(topCrown,back.GetTile(new Vector3Int(71,11,0)));
            Assert.IsNotNull(back.GetTile(new Vector3Int(71,14,0)),"The enlarged view exposes the crown above the source clip");
            foreach(float x in new[]{51.375f,68f})
            {
                Assert.IsTrue(motor.PlaceOnGround(new Vector2(x,.8f)));
                for(int tick=0;tick<4;tick++)yield return new WaitForFixedUpdate();
                Assert.AreEqual(x,motor.Position.x,.03f);
                Assert.AreEqual(.75f,motor.Position.y,.03f);
                Assert.IsTrue(motor.Grounded);
            }

            var map=GameObject.Find("MapRoot_CombatArena");
            var rim=map.transform.Find("StoneFoundation").gameObject;
            var dev=arena.GetComponent<BambooProbeDebugTools>();
            Assert.IsFalse(rim.activeSelf);
            dev.SendMessage("SetOverview",true);
            Assert.IsTrue(rim.activeSelf);
            dev.SendMessage("SetOverview",false);
            Assert.IsFalse(rim.activeSelf);
        }
        [UnityTest] public IEnumerator HangingDecksFormAThreeStepRouteAndDownDoesNotDropThrough()
        {
            var timber=GameObject.Find("VillageWoodHouse").GetComponent<UnityEngine.Tilemaps.Tilemap>();
            var deck=GameObject.Find("BridgeDeck").GetComponent<UnityEngine.Tilemaps.Tilemap>();
            var rope=timber.GetTile(new Vector3Int(129,7,0));
            Assert.IsNotNull(rope);
            Assert.AreSame(rope,timber.GetTile(new Vector3Int(129,24,0)));
            Assert.IsNull(deck.GetTile(new Vector3Int(129,13,0)),"Hangers run up out of the view");
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(103.5f,3.05f)));
            yield return new WaitForFixedUpdate();
            foreach(float top in new[]{5.25f,6.75f,8.25f})
            {
                motor.SubmitIntent(0,true,top==5.25f,false);
                for(int i=0;i<90;i++)
                {
                    yield return new WaitForFixedUpdate();
                    if(motor.Grounded && Mathf.Abs(motor.Position.y-top)<.03f)break;
                }
                Assert.IsTrue(motor.Grounded);
                Assert.AreEqual(top,motor.Position.y,.03f);
                motor.SubmitIntent(0,false,false,true);
                yield return new WaitForFixedUpdate();
            }
            keyboard=InputSystem.AddDevice<Keyboard>();
            var input=arena.GetComponent<BambooProbeInput>();input.enabled=true;input.SendMessage("OnApplicationFocus",true);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.DownArrow));
            yield return null;
            for(int i=0;i<10;i++)yield return new WaitForFixedUpdate();
            Assert.IsTrue(motor.Grounded);
            Assert.AreEqual(8.25f,motor.Position.y,.03f);
        }

        [TestCase(5)]
        [TestCase(6)]
        public void BowLinksBothDistinctSecondaryHitsFromTheEdgeOfAnAuthoredGroup(int skill)
        {
            var targets=combat.Mobs.Select((m,i)=>new{m,i}).Where(e=>e.m.spawnGroup=="TrainingMain").ToArray();
            foreach(var m in combat.Mobs.Where(m=>m.spawnGroup!="TrainingMain"))m.hp=0;
            Assert.IsTrue(motor.PlaceOnGround(targets[0].m.home+Vector2.left));
            combat.SelectDemoSkill(skill);combat.TestDamageEnabled=true;combat.TestDamage=1;
            int[] hp=targets.Select(e=>e.m.hp).ToArray();
            Random.InitState(6);combat.Select(targets[0].i);combat.Execute();
            var chain=combat.GetComponentInChildren<BambooProbeNsoChain>();
            Assert.AreEqual(0,chain.TargetCount);
            Advance(combat.ActionHitDelay+.01f);
            Assert.AreEqual(3,combat.ResolvedHits);
            for(int i=0;i<targets.Length;i++)Assert.Less(targets[i].m.hp,hp[i]);
            Assert.AreEqual(3,chain.TargetCount);
            Assert.Greater(chain.VertexCount,0);
        }

        [TestCase(5)]
        [TestCase(6)]
        public void BowPropagationStopsAtARealWallBetweenPrimaryAndSecondary(int skill)
        {
            var first=combat.Mobs[0];var second=combat.Mobs[1];
            foreach(var m in combat.Mobs.Skip(2))m.hp=0;
            first.position=motor.Position+new Vector2(2,0);
            second.position=motor.Position+new Vector2(3,1);
            var wall=new GameObject("PropagationWall");
            try
            {
                wall.transform.position=motor.Position+new Vector2(2.5f,1.3f);
                wall.AddComponent<BambooProbeSurface>();
                wall.AddComponent<BoxCollider2D>().size=new Vector2(.12f,.16f);
                Physics2D.SyncTransforms();
                combat.SelectDemoSkill(skill);combat.TestDamageEnabled=true;combat.TestDamage=1;
                int hp=second.hp;
                Random.InitState(6);combat.Select(0);combat.Execute();
                Advance(combat.ActionHitDelay+.01f);
                Assert.AreEqual(skill==5?3:1,combat.ResolvedHits);
                Assert.AreEqual(hp,second.hp);
                Assert.AreEqual(0,combat.GetComponentInChildren<BambooProbeNsoChain>().VertexCount);
            }
            finally { Object.DestroyImmediate(wall); }
        }

        [Test] public void SpreadDoesNotDrawASecondLegToPrimaryIfItsRepeatIsTheOnlyLandedPrimaryHit()
        {
            var art=combat.GetComponent<BambooProbeSkillPreview>();
            var primary=combat.Mobs[0];var secondary=combat.Mobs[1];
            art.PlayCombat(5,1,motor.Position,primary.position,.2f,.34f);
            art.PresentLandedHit(1,secondary);
            art.PresentLandedHit(0,primary);
            art.PresentLinks(0,BambooProbeMobPreview.PresentationCenter(primary));
            var chain=combat.GetComponentInChildren<BambooProbeNsoChain>();
            Assert.AreEqual(2,chain.TargetCount);
            Assert.Greater(chain.VertexCount,0);
        }
        [TestCase(2), Category("Combat")]
        [TestCase(3), Category("Combat")]
        [TestCase(5), Category("Combat")]
        [TestCase(6), Category("Combat")]
        public void SplashReachesFurtherOnTheSameLaneButCannotJumpDownToADistantFloor(int skill)
        {
            foreach(var m in combat.Mobs.Skip(4))m.hp=0;
            foreach(var m in combat.Mobs.Take(4))m.stats.evasion=0;
            var primary=motor.Position+Vector2.right*.55f;
            combat.Mobs[0].position=primary;
            combat.Mobs[1].position=primary+Vector2.right*3.10f;
            combat.Mobs[2].position=primary+new Vector2(.2f,-1.6f);
            combat.Mobs[3].position=primary+Vector2.right*3.5f;
            var hp=combat.Mobs.Take(4).Select(m=>m.hp).ToArray();
            combat.SelectDemoSkill(skill);combat.TestDamageEnabled=true;combat.TestDamage=1;
            Random.InitState(6);combat.Select(0);combat.Execute();Advance(combat.ActionHitDelay+.01f);
            Assert.Less(combat.Mobs[1].hp,hp[1]);
            Assert.AreEqual(hp[2],combat.Mobs[2].hp);
            Assert.AreEqual(hp[3],combat.Mobs[3].hp);
            Assert.AreEqual(skill==5?3:2,combat.ResolvedHits);
        }

        [Test, Category("Combat")] public void SwordSplashReachesThreeAuthoredTargetsFromTheEdgeOfTheGroup()
        {
            var targets=combat.Mobs.Select((m,i)=>new{m,i}).Where(e=>e.m.spawnGroup=="TrainingMain").ToArray();
            motor.PlaceOnGround(targets[0].m.home+Vector2.left*.8f);combat.SelectDemoSkill(2);combat.TestDamageEnabled=true;combat.TestDamage=1;
            int[] hp=targets.Select(e=>e.m.hp).ToArray();Random.InitState(6);combat.Select(targets[0].i);combat.Execute();Advance(.15f);
            Assert.AreEqual(3,combat.ResolvedHits);Assert.IsTrue(targets.Select((e,i)=>e.m.hp<hp[i]).All(hit=>hit),"All three authored slots must receive their own landed result");
        }
        [UnityTest] public IEnumerator GroupCheckpointImmediatelySupportsStationarySwordSplashWithoutWalkingFirst()
        {
            arena.GetComponent<BambooProbeDebugTools>().TeleportToCheckpoint(3);yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
            combat.SelectDemoSkill(2);combat.TestDamageEnabled=true;combat.TestDamage=1;
            var input=combat.GetComponent<BambooProbeInput>();input.AutoMode=BambooProbeInput.AttackMode.Stationary;input.TickAutoAttack();
            Assert.AreEqual(1,combat.PlayerCasts);Advance(.15f);Assert.AreEqual(3,combat.ResolvedHits);Assert.IsFalse(combat.Pending);
        }
        [Test] public void EveryLandedSplashTargetCanRollBurnOrFreezeIndependently()
        {
            foreach(int skill in new[]{3,6})
            {
                bool all=false;
                for(int seed=0;seed<64 && !all;seed++)
                {
                    combat.ResetCombat();combat.SelectDemoSkill(skill);combat.UnlimitedMP=true;combat.TestDamageEnabled=true;combat.TestDamage=1;
                    var origin=combat.Mobs[0].home;
                    for(int i=0;i<3;i++)combat.Mobs[i].position=origin+Vector2.right*i*.6f;
                    Random.InitState(seed);combat.Select(0);combat.Execute();Advance(combat.ActionHitDelay+.01f);
                    all=combat.Mobs.Take(3).All(m=>skill==3?m.burnUntil>combat.Clock:m.frozenUntil>combat.Clock);
                }
                Assert.IsTrue(all,"Secondary landed targets must each receive their own status roll: skill "+skill);
            }
        }
        [Test] public void AutoAttackRequiresOptInRepeatsAtCooldownAndStopsWithoutExtraCasts()
        {
            var input=combat.GetComponent<BambooProbeInput>();combat.SelectDemoSkill(1);combat.Select(0);combat.TestDamageEnabled=true;combat.TestDamage=1;
            input.TickAutoAttack();Assert.AreEqual(0,combat.PlayerCasts);
            var position=motor.Position;input.AutoMode=BambooProbeInput.AttackMode.Stationary;
            for(int i=0;i<70;i++){input.TickAutoAttack();Advance(.02f);}
            Assert.AreEqual(3,combat.PlayerCasts);Assert.AreEqual(combat.MaxMP-6,combat.PlayerMP);Assert.AreEqual(position,motor.Position);Assert.IsFalse(combat.Pending);
            input.StopAutoAttack();Advance(1);input.TickAutoAttack();Assert.AreEqual(3,combat.PlayerCasts);
        }
        [Test] public void StationaryAutoNeverApproachesAndApproachTimeoutStopsRatherThanRetrying()
        {
            var input=combat.GetComponent<BambooProbeInput>();combat.SelectDemoSkill(1);motor.PlaceOnGround(combat.Mobs[0].home+Vector2.left*2.2f);
            combat.Select(0);input.AutoMode=BambooProbeInput.AttackMode.Stationary;input.TickAutoAttack();Assert.IsFalse(combat.Pending);Assert.AreEqual(0,combat.PlayerCasts);
            input.AutoMode=BambooProbeInput.AttackMode.Approach;input.TickAutoAttack();Assert.IsTrue(combat.Pending);Assert.AreEqual(combat.MaxMP,combat.PlayerMP);
            Advance(.82f);input.TickAutoAttack();Assert.AreEqual(BambooProbeInput.AttackMode.Manual,input.AutoMode);Assert.IsFalse(combat.Pending);Assert.AreEqual(0,combat.PlayerCasts);
        }
        [UnityTest, Category("Combat")] public IEnumerator AutoAttackHotkeyStopsOnExecuteMovementAndFocusLoss()
        {
            combat.enabled=true;combat.SelectDemoSkill(1);combat.Select(0);combat.TestDamageEnabled=true;combat.TestDamage=1;
            keyboard=InputSystem.AddDevice<Keyboard>();var input=combat.GetComponent<BambooProbeInput>();input.enabled=true;input.SendMessage("OnApplicationFocus",true);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.T));yield return null;yield return new WaitForFixedUpdate();Assert.AreEqual(BambooProbeInput.AttackMode.Approach,input.AutoMode);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));yield return null;Assert.AreEqual(BambooProbeInput.AttackMode.Manual,input.AutoMode);
            input.AutoMode=BambooProbeInput.AttackMode.Approach;InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftArrow,Key.T));yield return null;Assert.AreEqual(BambooProbeInput.AttackMode.Manual,input.AutoMode,"Movement wins even when T is pressed in the same frame");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftShift,Key.T));yield return null;
            Assert.AreEqual(BambooProbeInput.AttackMode.Stationary,input.AutoMode);
            input.SendMessage("OnApplicationFocus",false);Assert.AreEqual(BambooProbeInput.AttackMode.Manual,input.AutoMode);
        }
        [UnityTest] public IEnumerator BowSkillsCastInAirWithAirPoseAndAProjectileFromTheBowCenter()
        {
            foreach(int skill in new[]{4,5,6})
            {
                combat.ResetCombat();combat.SelectDemoSkill(skill);motor.PlaceOnGround(combat.Mobs[0].home+Vector2.left*.8f);
                yield return new WaitForFixedUpdate();motor.SubmitIntent(0,true,true,false);
                for(int i=0;i<3;i++)yield return new WaitForFixedUpdate();Assert.IsFalse(motor.Grounded);
                combat.Select(0);combat.Execute();Assert.AreEqual(1,combat.PlayerCasts);Assert.IsTrue(combat.ActionAir);
                var art=combat.GetComponent<BambooProbeSkillPreview>();Assert.AreEqual(art.Data.profiles[4].fly[0].pose,combat.GetComponent<BambooProbeVisual>().CurrentPose);
                Assert.That(art.ProjectileOrigin.y-motor.Position.y,Is.InRange(.2f,.8f));
                Advance(combat.ActionHitDelay+.01f);Assert.AreEqual(skill==5?3:1,combat.ResolvedHits);
            }
        }
        [UnityTest] public IEnumerator SwordSkillsCastInAirWithAVisibleBladeAndKeepTheSwingOnThePlayer()
        {
            var art=combat.GetComponent<BambooProbeSkillPreview>();
            var visual=combat.GetComponent<BambooProbeVisual>();
            foreach(int skill in new[]{1,2,3})
            {
                combat.ResetCombat();combat.SelectDemoSkill(skill);
                motor.PlaceOnGround(combat.Mobs[0].home+Vector2.left*.8f);
                yield return new WaitForFixedUpdate();motor.SubmitIntent(0,true,true,false);
                for(int i=0;i<3;i++)yield return new WaitForFixedUpdate();
                combat.Select(0);combat.Execute();
                Assert.AreEqual(1,combat.PlayerCasts);Assert.IsTrue(combat.ActionAir);
                int frame=skill==1?3:skill==2?7:6;
                art.Sample(frame);Assert.GreaterOrEqual(visual.CurrentPose,22);
                var layers=art.GetComponentsInChildren<SpriteRenderer>();
                Assert.IsTrue(layers.Any(r=>r.name.StartsWith("SkillPreview") && r.sortingOrder==230 && r.sprite!=null));
                if(skill==2)
                {
                    var sweep=layers.First(r=>r.name.StartsWith("SkillPreview") && r.sprite!=null &&
                        r.TryGetComponent<UnityEngine.Rendering.SortingGroup>(out var group) && group.enabled);
                    Vector3 before=sweep.transform.position;
                    art.transform.position+=Vector3.right*.6f;
                    art.Sample(frame);
                    Assert.AreEqual(before.x+.6f,sweep.transform.position.x,.001f);
                }
                Advance(combat.ActionHitDelay+.01f);
                Assert.Greater(combat.ResolvedHits,0);
            }
        }
        [Test] public void TrainingDummyUsesNormalDeathBounceFallAndRespawnsWithoutChangingItsIdentity()
        {
            var m=combat.Mobs.First(m=>m.spawnGroup=="TrainingMain");
            int life=m.life;m.hp=0;m.state=BambooProbeCombatSession.MobState.Dead;m.deathAt=combat.Clock;m.hitDirection=1;
            m.view.PresentCombat(m,combat.Clock+.2f,.8f);Assert.AreEqual(BambooProbeMobPreview.DeathOffset(.2f,1),(Vector2)m.view.Visual.transform.localPosition);
            m.view.PresentCombat(m,combat.Clock+1.2f,.8f);Assert.IsFalse(m.view.Visual.enabled);
            Advance(combat.Definition.respawn+.1f);Assert.AreEqual(life+1,m.life);Assert.AreEqual(60,m.hp);Assert.IsTrue(m.view.Definition.dummy);Assert.IsFalse(m.IsLinhBien);
        }
        [UnityTest] public IEnumerator RearTargetTurnsTheMotorOnceAndKeepsFacingAfterTheAnimationEnds()
        {
            combat.enabled=true;combat.SetPlayerClass(1);motor.PlaceOnGround(combat.Mobs[0].home+Vector2.right*.8f,1);
            yield return new WaitForFixedUpdate();combat.Select(0);combat.Execute();
            Assert.AreEqual(-1,combat.ActionFacing);Assert.AreEqual(-1,motor.Facing);
            for(int i=0;i<35;i++){yield return new WaitForFixedUpdate();yield return null;Assert.AreEqual(-1,motor.Facing);Assert.AreEqual(-1,combat.GetComponent<BambooProbeVisual>().FacingScale);}
        }
        [UnityTest] public IEnumerator RunningAwayThenExecutingApproachesOnceDespiteOldHeldDirectionAndDoesNotRepeatOnHold()
        {
            combat.enabled=true;combat.SetPlayerClass(1);combat.TestDamageEnabled=true;combat.TestDamage=1;
            motor.PlaceOnGround(combat.Mobs[0].home+Vector2.left*2.2f,-1);
            keyboard=InputSystem.AddDevice<Keyboard>();var input=combat.GetComponent<BambooProbeInput>();input.enabled=true;input.SendMessage("OnApplicationFocus",true);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftArrow));yield return null;yield return new WaitForFixedUpdate();
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftArrow,Key.E));yield return null;yield return new WaitForFixedUpdate();
            Assert.IsTrue(combat.Pending);Assert.AreEqual(0,combat.PlayerCasts);Assert.AreEqual(combat.MaxMP,combat.PlayerMP);
            for(int i=0;i<45 && combat.PlayerCasts==0;i++){yield return new WaitForFixedUpdate();yield return null;}
            Assert.AreEqual(1,combat.PlayerCasts);Assert.AreEqual(1,motor.Facing);Assert.AreEqual(1,combat.ActionFacing);
            while(combat.PlayerActing){yield return new WaitForFixedUpdate();if(combat.PlayerActing)Assert.AreEqual(1,motor.Facing,"Old held direction cannot flip a running action");}
            for(int i=0;i<45;i++)yield return new WaitForFixedUpdate();Assert.AreEqual(1,combat.PlayerCasts,"Holding E never creates another intent");
            Assert.Less(motor.Velocity.x,0,"The still-held movement key regains control after the intent");
        }
        [UnityTest] public IEnumerator NewOppositeKeyCancelsApproachEvenWhenBothHeldKeysProduceZeroAxis()
        {
            combat.enabled=true;combat.SetPlayerClass(1);motor.PlaceOnGround(combat.Mobs[0].home+Vector2.left*2.2f,-1);
            keyboard=InputSystem.AddDevice<Keyboard>();var input=combat.GetComponent<BambooProbeInput>();input.enabled=true;input.SendMessage("OnApplicationFocus",true);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftArrow));yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftArrow,Key.E));yield return null;Assert.IsTrue(combat.Pending);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftArrow,Key.RightArrow));yield return null;yield return new WaitForFixedUpdate();
            Assert.IsFalse(combat.Pending);Assert.AreEqual(0,combat.PlayerCasts);Assert.AreEqual(combat.MaxMP,combat.PlayerMP);
        }
        [Test] public void SevenActionsCommitOnceUseIndependentCooldownsAndResolveAtTheirOwnHitClock()
        {
            for(int skill=0;skill<7;skill++)
            {
                combat.ResetCombat();combat.SetPlayerLevel(20);combat.SetPlayerClass(skill==0 ? 0 : skill<=3 ? 1 : 2);
                Assert.IsTrue(combat.SelectSkill(skill));combat.Select(0);
                int mp=combat.PlayerMP;var spec=BambooProbeCombatSession.Skills[skill];
                combat.Execute();Assert.AreEqual(1,combat.PlayerCasts);Assert.AreEqual(mp-spec.mp,combat.PlayerMP);
                Assert.AreEqual(spec.cooldown,combat.SkillCooldown(skill),.0001f);
                combat.Execute();Assert.AreEqual(1,combat.PlayerCasts);
                Advance(combat.ActionHitDelay-.02f);Assert.AreEqual(0,combat.ResolvedHits);
                Advance(.03f);Assert.AreEqual(skill==5 ? 3 : 1,combat.ResolvedHits);
                int hits=combat.ResolvedHits;Advance(spec.actionLock);Assert.AreEqual(hits,combat.ResolvedHits);
            }
        }
        [Test] public void BufferedSkillPinsSelectionAndTargetAndNoTargetHasNoCost()
        {
            combat.SetPlayerClass(1);combat.SelectSkill(1);combat.Select(0);combat.Execute();Advance(.45f);
            combat.Execute();Assert.IsTrue(combat.Pending);
            combat.SelectSkill(2);Advance(.16f);
            Assert.AreEqual(2,combat.PlayerCasts);Assert.AreEqual(combat.MaxMP-4,combat.PlayerMP);
            Assert.Greater(combat.SkillCooldown(1),0);Assert.AreEqual(0,combat.SkillCooldown(2));
            combat.ClearFocus();Assert.IsFalse(combat.Pending);
            foreach(var m in combat.Mobs)m.hp=0;
            Advance(1);int mp=combat.PlayerMP,casts=combat.PlayerCasts;combat.Execute();
            Assert.AreEqual(mp,combat.PlayerMP);Assert.AreEqual(casts,combat.PlayerCasts);
        }
        [Test] public void SplashDoesNotRequireMatchingSpawnGroupAndSpreadKeepsThreeIndices()
        {
            combat.SetPlayerClass(1);combat.SelectSkill(2);
            var origin=combat.Mobs[0].position;
            for(int i=1;i<3;i++) {combat.Mobs[i].position=origin+Vector2.right*i*.5f;combat.Mobs[i].previous=combat.Mobs[i].position;}
            combat.Select(0);combat.Execute();Advance(.15f);Assert.AreEqual(3,combat.ResolvedHits);
            combat.ResetCombat();combat.SetPlayerClass(2);combat.SelectSkill(5);combat.Select(0);combat.Execute();
            combat.ClearFocus();Advance(combat.ActionHitDelay+.01f);Assert.AreEqual(3,combat.ResolvedHits);
        }
        [Test] public void BowContactUsesDistanceAndTripsExactlyOnceAtTheAcceptedDelay()
        {
            foreach(int skill in new[]{4,5,6})
            {
                combat.ResetCombat();combat.SelectDemoSkill(skill);
                var near=combat.Mobs[0];
                near.position=motor.Position+Vector2.right*.8f;
                combat.Select(0);combat.Execute();float nearDelay=combat.ActionHitDelay;
                combat.ResetCombat();combat.SelectDemoSkill(skill);
                near.position=motor.Position+Vector2.right*(BambooProbeCombatSession.Skills[skill].range-.1f);
                combat.Select(0);combat.Execute();float farDelay=combat.ActionHitDelay;
                Assert.AreEqual(1,combat.PlayerCasts);
                Assert.Greater(farDelay,nearDelay+.09f);
                Assert.LessOrEqual(farDelay,BambooProbeCombatSession.Skills[skill].actionLock);
                Assert.AreEqual(BambooProbeCombatSession.BowFlightTicks(new Vector2(5,2),skill),BambooProbeCombatSession.BowFlightTicks(new Vector2(-5,-2),skill));
                Advance(farDelay-.02f);Assert.Zero(combat.ResolvedHits);
                Advance(.04f);Assert.Greater(combat.ResolvedHits,0);int hits=combat.ResolvedHits;
                Advance(.5f);Assert.AreEqual(hits,combat.ResolvedHits);
            }
        }

        [Test] public void FarBowHitResolvesWhenBufferedCastBecomesReadyOnTheSameTick()
        {
            combat.SelectDemoSkill(6);combat.TestDamageEnabled=true;combat.TestDamage=1;
            combat.Mobs[0].position=motor.Position+Vector2.right*5.55f;
            combat.Select(0);combat.Execute();
            Assert.Greater(combat.ActionHitDelay,.35f);
            Advance(.25f);combat.SelectDemoSkill(4);combat.Execute();Assert.IsTrue(combat.Pending);
            combat.Step(.15f);
            Assert.AreEqual(2,combat.PlayerCasts);
            Assert.Greater(combat.ResolvedHits,0,"The first arrow must resolve before a new action overwrites its snapshot");
        }

        [TestCase(1,1.55f)]
        [TestCase(2,1.7f)]
        [TestCase(3,1.85f)]
        [TestCase(4,5.7f)]
        [TestCase(5,5.4f)]
        [TestCase(6,5.6f)]
        public void SelectedSkillAndDebugUseTheSamePrimaryBoundary(int skill,float range)
        {
            combat.SelectDemoSkill(skill);
            Assert.AreEqual(range,BambooProbeCombatSession.Skills[skill].range);
            Assert.AreEqual(skill<4?1:range,BambooProbeCombatSession.SkillVerticalLimit(skill));
            var m=combat.Mobs[0];
            m.position=motor.Position+Vector2.right*(range+.10f);
            Assert.AreEqual("Ngoài tầm",combat.SkillTargetBlock(0,skill));
            m.position=motor.Position+Vector2.right*(range-.10f);
            Assert.AreEqual("",combat.SkillTargetBlock(0,skill));
            combat.Select(0);combat.Execute();Assert.AreEqual(1,combat.PlayerCasts);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void SwordDebugShowsTheVerticalCutoffOfTheActualStrike(int skill)
        {
            var m=combat.Mobs[0];
            m.position=motor.Position+new Vector2(.5f,1.05f);
            Assert.AreEqual("Lệch tầng cận chiến",combat.SkillTargetBlock(0,skill));
            m.position=motor.Position+new Vector2(.5f,.95f);
            Assert.AreEqual("",combat.SkillTargetBlock(0,skill));
            combat.SelectDemoSkill(skill);combat.Select(0);combat.Execute();Assert.AreEqual(1,combat.PlayerCasts);
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(5)]
        [TestCase(6)]
        public void SplashDebugOutlineIntersectsTheEllipseWithCasterReach(int skill)
        {
            var origin=combat.PlayerCenter;
            float range=BambooProbeCombatSession.Skills[skill].range;
            var primary=origin+Vector2.right*range;
            var outward=BambooProbeDebugTools.SplashOutlinePoint(origin,primary,skill,0);
            var inward=BambooProbeDebugTools.SplashOutlinePoint(origin,primary,skill,Mathf.PI);
            var upward=BambooProbeDebugTools.SplashOutlinePoint(origin,primary,skill,Mathf.PI/2);
            Assert.AreEqual(BambooProbeCombatSession.SplashReach(skill),Vector2.Distance(origin,outward),.001f);
            Assert.AreEqual(BambooProbeCombatSession.SplashRadii.x,primary.x-inward.x,.001f);
            Assert.AreEqual(BambooProbeCombatSession.SplashRadii.y,upward.y-primary.y,.001f);
        }

        [Test] public void ClickedPinDoesNotRetargetDuringAutoAndSecondClickReleasesIt()
        {
            var input=combat.GetComponent<BambooProbeInput>();
            combat.SelectDemoSkill(1);
            var distant=combat.Mobs[1];
            distant.position=motor.Position+Vector2.right*4;
            var click=distant.position+Vector2.up*.2f;
            combat.SelectAt(click);
            Assert.AreEqual(1,combat.Focus);Assert.AreEqual(BambooProbeCombatSession.FocusMode.Explicit,combat.Selection);
            input.AutoMode=BambooProbeInput.AttackMode.Stationary;input.TickAutoAttack();
            Assert.AreEqual(1,combat.Focus);Assert.AreEqual(0,combat.PlayerCasts);
            combat.SelectAt(click);Assert.AreEqual(BambooProbeCombatSession.FocusMode.Auto,combat.Selection);
            input.TickAutoAttack();Assert.AreEqual(0,combat.Focus);Assert.AreEqual(1,combat.PlayerCasts);

            combat.ResetCombat();distant.position=motor.Position+Vector2.right*4;
            combat.SelectAt(distant.position+Vector2.up*.2f);
            input.AutoMode=BambooProbeInput.AttackMode.Approach;
            combat.HurtMob(1,distant.hp);
            Assert.AreEqual(-1,combat.Focus);Assert.AreEqual(BambooProbeInput.AttackMode.Manual,input.AutoMode);
        }
        [Test] public void SourceVfxEventsReachContactAtTheHitClockWithFastS3Preparation()
        {
            var art=combat.GetComponent<BambooProbeSkillPreview>();
            foreach(int skill in new[]{1,2,3,4,5,6})
            {
                var profile=BambooProbeCombatSession.Skills[skill];art.PlayCombat(skill,1,motor.Position,combat.Mobs[0].home,profile.hit,profile.actionLock);
                Assert.AreEqual(0,art.FrameIndex,"A new cast cannot inherit the previous cast pose index");
                int contact=System.Array.FindIndex(art.Data.profiles[skill].stand,f=>f.draws.Any(d=>d.role=="target-impact"));
                Assert.AreEqual(contact,art.SourceFrameAt(profile.hit),.001f,"Contact cannot lag behind authority hit");
                if(skill==3 || skill==6)Assert.GreaterOrEqual(art.SourceFrameAt(.08f),4,"The four startup burst frames must finish quickly");
                art.Sample(4);art.Stop();
            }
        }
        [Test] public void SwordS2KeepsTheWholeSwingEvenWhenItsSpriteAlsoAppearsInTheVictimImpact()
        {
            combat.SelectDemoSkill(2);combat.Select(0);combat.Execute();var art=combat.GetComponent<BambooProbeSkillPreview>();art.Sample(3);
            int shared=art.Data.profiles[2].stand[3].draws.Single(d=>d.role=="source-vfx-1").sprite;
            Assert.IsTrue(art.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.name.StartsWith("SkillPreview") && r.sprite!=null && r.sprite.name==art.Data.sprites[shared].name));
        }
        [Test] public void BowS2HasOnePrimaryArrowAndS3MuzzleBurstPrecedesRelease()
        {
            var art=combat.GetComponent<BambooProbeSkillPreview>();var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            var arrows=(SpriteRenderer[])typeof(BambooProbeSkillPreview).GetField("arrows",flags).GetValue(art);
            foreach(int skill in new[]{5,6})
            {
                art.PlayCombat(skill,1,motor.Position,combat.Mobs[0].home,BambooProbeCombatSession.Skills[skill].hit,.4f);
                art.BindCombatTargets(combat.Mobs,new[]{0,1,2},new[]{combat.Mobs[0].life,combat.Mobs[1].life,combat.Mobs[2].life},3);
                if(skill==6)
                {
                    typeof(BambooProbeSkillPreview).GetField("started",flags).SetValue(art,Time.time-.10f);art.SendMessage("LateUpdate");
                    Assert.IsFalse(arrows.Any(r=>r.sprite!=null));
                    Assert.IsTrue(art.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.name.StartsWith("SkillPreview") && r.sprite!=null && r.GetComponent<UnityEngine.Rendering.SortingGroup>().enabled));
                }
                typeof(BambooProbeSkillPreview).GetField("started",flags).SetValue(art,Time.time-(art.ProjectileReleaseAt+.01f));art.SendMessage("LateUpdate");
                Assert.AreEqual(1,arrows.Count(r=>r.sprite!=null));art.Stop();
            }
        }
        [Test] public void SwordS3CannotCastAtBowRangeOrSplashOntoDistantTargets()
        {
            combat.SelectDemoSkill(3);combat.Mobs[0].position=motor.Position+new Vector2(4,0);combat.Select(0);combat.Execute();
            Assert.AreEqual(0,combat.PlayerCasts);Assert.AreEqual(1.85f,BambooProbeCombatSession.Skills[3].range);
            combat.ResetCombat();
            combat.Mobs[0].position=motor.Position+Vector2.right*1.6f;
            combat.Mobs[1].position=motor.Position+Vector2.right*(BambooProbeCombatSession.SplashReach(3)+.10f);
            int hp=combat.Mobs[1].hp;
            combat.Select(0);combat.Execute();Advance(.17f);
            Assert.AreEqual(1,combat.PlayerCasts);Assert.Greater(combat.ResolvedHits,0);
            Assert.AreEqual(hp,combat.Mobs[1].hp);
        }
        [UnityTest] public IEnumerator BowCanShootUpAndDownAcrossTheSameSourceRoofWhileSolidWallsStillBlock()
        {
            var lower=combat.Mobs.First(m=>m.spawnGroup=="Regular_2");
            var upper=combat.Mobs.First(m=>m.spawnGroup=="Roof");
            foreach(int skill in new[]{4,5,6})foreach(bool upward in new[]{true,false})
            {
                combat.ResetCombat();combat.SelectDemoSkill(skill);var target=upward?upper:lower;
                Assert.IsTrue(motor.PlaceOnGround(new Vector2(target.home.x,upward?2.3f:7.55f)));yield return new WaitForFixedUpdate();
                Assert.AreEqual("",combat.SkillTargetBlock(System.Array.IndexOf(combat.Mobs,target),skill));combat.Select(System.Array.IndexOf(combat.Mobs,target));combat.Execute();
                Assert.AreEqual(1,combat.PlayerCasts);Advance(combat.ActionHitDelay+.01f);Assert.Greater(combat.ResolvedHits,0);
            }
            combat.ResetCombat();combat.SelectDemoSkill(6);motor.PlaceOnGround(new Vector2(lower.home.x,2.3f));
            lower.position=motor.Position+Vector2.right*2;var wall=new GameObject("BowSightSolidWall");
            try
            {
                wall.transform.position=motor.Position+new Vector2(1,1);wall.AddComponent<BoxCollider2D>().size=new Vector2(.2f,3);wall.AddComponent<BambooProbeSurface>();Physics2D.SyncTransforms();
                int target=System.Array.IndexOf(combat.Mobs,lower);Assert.AreEqual("Vật cản",combat.SkillTargetBlock(target,6));combat.Select(target);combat.Execute();Assert.AreEqual(0,combat.PlayerCasts);
            }
            finally{Object.DestroyImmediate(wall);}
        }
        [Test] public void SourceTerrainHasSeveralRealStandableRowsAtTheSameX()
        {
            foreach(float y in new[]{2.25f,3.75f,6f})
                Assert.IsTrue(Physics2D.RaycastAll(new Vector2(56.5f,y+.1f),Vector2.down,.2f).Any(h=>h.normal.y>.5f && Mathf.Abs(h.point.y-y)<.02f && h.collider.GetComponent<BambooProbeSurface>()!=null));
        }
        [Test] public void Flying134PatrolChangesAltitudeAndReturnsInTwoDimensionsWithoutFootSupport()
        {
            arena.ChangeMob(3);combat.AIEnabled=true;var m=combat.Mobs[0];Assert.IsTrue(m.IsFlying);
            Assert.Greater(m.position.y,m.home.y+.5f);motor.PlaceOnGround(new Vector2(9.5f,2.3f));
            float min=m.position.y,max=min;for(int i=0;i<500;i++){combat.Step(.02f);min=Mathf.Min(min,m.position.y);max=Mathf.Max(max,m.position.y);}
            Assert.Greater(max-min,.4f,"Flying patrol must move vertically, not walk on the floor");
            Assert.GreaterOrEqual(min,m.home.y+.14f);Assert.LessOrEqual(max,m.home.y+.9f+29f/32);
            m.frozenUntil=combat.Clock+1;var frozen=m.position;Advance(.5f);Assert.AreEqual(frozen,m.position);m.frozenUntil=0;
            m.position=m.home+new Vector2(1,2.5f);m.engaged=true;m.state=BambooProbeCombatSession.MobState.Return;
            for(int i=0;i<150 && m.engaged;i++)combat.Step(.02f);
            Assert.IsFalse(m.engaged);Assert.Less(Vector2.Distance(m.position,m.home+Vector2.up*.9f),.2f);
        }
        [Test] public void FlyingMobsKeepTheirOwnPatrolLanesAndNeverRecoil()
        {
            arena.ChangeMob(3);combat.AIEnabled=true;
            motor.PlaceOnGround(new Vector2(9.5f,2.3f));
            var group=combat.Mobs.Where(m=>m.spawnGroup=="Regular_4").ToArray();
            for(int i=0;i<300;i++)
            {
                combat.Step(.02f);
                for(int j=1;j<group.Length;j++)Assert.GreaterOrEqual(group[j].position.x-group[j-1].position.x,.99f);
            }
            var m=group[0];var position=m.position;combat.AIEnabled=false;
            combat.HurtMob(System.Array.IndexOf(combat.Mobs,m),1);
            Advance(.1f);Assert.AreEqual(0,m.recoilLeft);Assert.AreEqual(position,m.position);
        }
        [Test] public void FlyingBiteDivesThenClimbsAndHoversBeforeAnotherAttack()
        {
            arena.ChangeMob(3);combat.AIEnabled=true;
            var m=combat.Mobs[0];m.nextAttack=combat.Clock;m.engaged=true;
            motor.PlaceOnGround(m.home+new Vector2(1.1f,.05f));
            var airborne=m.position;
            Advance(.02f);Assert.IsTrue(m.diving);
            Advance(.17f);Assert.Less(m.position.y,airborne.y-.2f);Assert.Greater(m.position.x,airborne.x+.2f);
            Advance(.15f);Assert.IsTrue(m.resolved);Assert.IsTrue(m.effectReleased);
            var bitePosition=m.position;
            Advance(.50f);Assert.IsFalse(m.diving);Assert.Greater(m.position.y,bitePosition.y+.4f);
            float lastAttack=m.actionAt;m.nextAttack=combat.Clock;
            var climbPosition=m.position;
            Advance(.35f);Assert.AreEqual(lastAttack,m.actionAt);
            Assert.AreEqual(BambooProbeCombatSession.MobState.Idle,m.state);
            Assert.AreEqual(climbPosition,m.position);
        }

        [Test] public void FlyingMobPausesThenResumesItsFlightLaneBeforeNextBite()
        {
            arena.ChangeMob(3);combat.AIEnabled=true;
            var m=combat.Mobs[0];m.nextAttack=combat.Clock;m.engaged=true;
            Assert.IsTrue(motor.PlaceOnGround(m.home+new Vector2(.02f,.05f)));
            Advance(.02f);
            Assert.IsTrue(m.diving);
            float attack=m.actionAt, ready=m.nextAttack;
            Advance(.90f);
            Assert.Greater(m.flightRecoveryUntil,combat.Clock);
            Advance(m.flightRecoveryUntil-combat.Clock+.05f);
            var position=m.position;
            var facing=m.facing;
            var poses=new System.Collections.Generic.HashSet<int>();
            for(int i=0;i<4;i++)
            {
                Advance(.04f);
                Assert.AreEqual(position,m.position,"Hover should not slide around a stationary player");
                Assert.AreEqual(facing,m.facing);
                m.view.PresentCombat(m,combat.Clock,combat.Definition.mobLock);
                poses.Add(m.view.CurrentPose);
            }
            Advance(Mathf.Max(0,m.flightHoverUntil-combat.Clock)+.05f);
            Assert.Greater(poses.Count,1);
            Assert.AreEqual(attack,m.actionAt);
            Assert.AreEqual(ready,m.nextAttack);
            Advance(.75f);
            Assert.Greater(Vector2.Distance(m.position,position),.05f,"The NSO-like short pause should return to flight movement");
            Advance(ready-combat.Clock+.02f);
            Assert.IsTrue(m.diving);
            Assert.That(m.actionAt,Is.InRange(ready,ready+.02f));
        }
        [TestCase(5), Category("Combat")]
        [TestCase(6), Category("Combat")]
        [TestCase(7), Category("Combat")]
        public void WeaponMobsKeepSourceProportionsAndShareOneImpactForMeleeAndRanged(int index)
        {
            arena.ChangeMob(index);
            var m=combat.Mobs[0];
            Assert.AreEqual(.8f,m.view.Definition.visualScale,.001f);
            m.state=BambooProbeCombatSession.MobState.Attack;m.ranged=true;m.origin=m.position;m.aim=m.position+new Vector2(3,.8f);m.attackFacing=1;
            m.actionAt=0;m.resolved=false;m.effectReleased=false;
            m.view.PresentCombat(m,.15f,combat.Definition.mobLock);
            var renderers=m.view.GetComponentsInChildren<SpriteRenderer>();
            var tracer=renderers.Single(r=>r.name=="Shot0");var impact=renderers.Single(r=>r.name=="TargetEffect");
            Assert.AreEqual("EffG9-0",tracer.sprite.name);
            Assert.Less(tracer.bounds.size.x,.29f);
            Assert.That(tracer.transform.position.x,Is.InRange(m.origin.x+.4f,m.aim.x-.1f));
            Assert.IsNull(impact.sprite);
            m.resolved=m.effectReleased=true;
            m.view.PresentCombat(m,m.stats.rangedHit,combat.Definition.mobLock);
            Assert.IsNull(tracer.sprite);Assert.IsNotNull(impact.sprite);
            Assert.AreEqual(m.view.Definition.visualScale*.6f,impact.transform.localScale.y,.001f);
            if(index==5)
            {
                StringAssert.EndsWith("_P11",impact.sprite.name);
                Assert.AreEqual(impact.sprite.rect,m.view.Definition.poses[11].rect);
            }
            var rangedImpact=impact.sprite;
            Vector3 rangedScale=impact.transform.localScale;
            m.ranged=false;
            m.view.PresentCombat(m,combat.Definition.mobHit,combat.Definition.mobLock);
            Assert.IsNull(tracer.sprite);
            Assert.AreSame(rangedImpact,impact.sprite);
            Assert.AreEqual(rangedScale,impact.transform.localScale);
        }
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        public void GroundRusherTelegraphsThenMakesContactBeforePlayerLosesHp(int appearance)
        {
            arena.ChangeMob(appearance);combat.AIEnabled=true;combat.Invulnerable=false;
            var m=combat.Mobs[0];
            motor.PlaceOnGround(m.home+new Vector2(.99f,.05f));
            m.nextAttack=combat.Clock;m.engaged=true;m.stats.accuracy=100000;
            int hp=combat.PlayerHP;
            Advance(.10f);
            Assert.AreEqual(BambooProbeCombatSession.MobState.Attack,m.state);
            Assert.IsFalse(m.ranged);
            Assert.AreEqual(m.origin.x,m.position.x,.001f);
            m.view.PresentCombat(m,combat.Clock,combat.Definition.mobLock);
            Assert.AreEqual(m.view.Definition.visualScale,m.view.Visual.transform.localScale.y,.001f);
            Assert.AreEqual(Quaternion.identity,m.view.Visual.transform.localRotation);
            Assert.That(m.view.Visual.transform.localPosition.x,Is.InRange(-.061f,-.01f));
            Advance(.17f);
            Assert.Greater(m.position.x,m.origin.x+.12f);
            Assert.LessOrEqual(m.position.x-m.origin.x,.361f);
            Assert.AreEqual(hp,combat.PlayerHP);
            Random.InitState(6);
            Advance(.06f);
            Assert.IsTrue(m.effectReleased);
            Assert.Less(combat.PlayerHP,hp);
            var visual=combat.GetComponent<BambooProbeVisual>();
            visual.SendMessage("LateUpdate");
            var imprint=visual.transform.Find("MobContactImpact").GetComponent<SpriteRenderer>();
            Assert.IsNotNull(imprint.sprite);
            Assert.Less(Vector2.Distance(combat.PlayerHitPoint-Vector2.up*.18f,(Vector2)imprint.bounds.center),.001f);
        }
        [Test] public void GroundRushMissesIfThePlayerJumpsOutOfTheStrike()
        {
            combat.AIEnabled=true;combat.Invulnerable=false;
            var m=combat.Mobs[0];
            motor.PlaceOnGround(m.home+new Vector2(.99f,.05f));
            m.nextAttack=combat.Clock;m.engaged=true;
            int hp=combat.PlayerHP;
            Advance(.23f);
            Assert.Greater(m.position.x,m.origin.x+.1f);
            motor.GetComponent<Rigidbody2D>().position+=Vector2.up*2;
            Physics2D.SyncTransforms();
            Advance(.12f);
            Assert.IsTrue(m.resolved);Assert.IsFalse(m.effectReleased);
            Assert.AreEqual(hp,combat.PlayerHP);
        }
        [Test, Category("Combat")] public void RangedMobProjectileFillsTheWindowFromReleaseToAuthoritativeHit()
        {
            combat.AIEnabled=true;
            var m=combat.Mobs[0];m.state=BambooProbeCombatSession.MobState.Attack;
            m.ranged=true;m.resolved=false;m.actionAt=combat.Clock;m.origin=m.position;
            m.flight=new BambooProbeCombatSession.HomingFlight();
            var muzzle=combat.PlayerCenter+new Vector2(3,0);
            m.flight.Start(muzzle,combat.PlayerCenter);
            var shot=m.view.GetComponentsInChildren<SpriteRenderer>().Single(r=>r.name=="Shot0");
            Advance(.08f);m.view.PresentCombat(m,combat.Clock,combat.Definition.mobLock);
            Assert.IsNull(shot.sprite);Assert.IsFalse(m.resolved);
            Advance(.19f);m.view.PresentCombat(m,combat.Clock,combat.Definition.mobLock);
            Assert.IsNotNull(shot.sprite);Assert.IsFalse(m.resolved);
            Assert.Less(Vector2.Distance(shot.transform.position,combat.PlayerCenter),.8f);
            Assert.AreEqual(combat.PlayerCenter,m.flight.Sample(1,combat.PlayerCenter));
            m.flight=null;
            Advance(.05f);Assert.IsTrue(m.resolved);
        }
        [TestCase(-1), Category("Combat")]
        [TestCase(1), Category("Combat")]
        public void RearGroundMobRepositionsAfterShootingAndTakesAnOpening(int side)
        {
            var pack=combat.Mobs.Where(m=>m.spawnGroup=="Regular_4").ToArray();
            var front=pack[0];var rear=pack[1];
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(63,front.home.y+.05f)));
            front.position=new Vector2(motor.Position.x+side*.85f,front.home.y);
            rear.position=new Vector2(motor.Position.x+side*1.95f,rear.home.y);
            for(int i=2;i<pack.Length;i++)pack[i].position=new Vector2(motor.Position.x-side*(i-.8f),pack[i].home.y);
            foreach(var m in pack) {m.engaged=true;m.nextAttack=combat.Clock+10;}
            rear.nextAttack=combat.Clock;
            combat.AIEnabled=true;
            Advance(.02f);
            Assert.AreEqual(BambooProbeCombatSession.MobState.Attack,rear.state);
            Assert.IsTrue(rear.ranged,"Only the rear mob should need its ranged option");
            Assert.That(rear.rangedReason,Does.Contain("giữ chỗ"));
            float firedAt=rear.actionAt,readyAt=rear.nextAttack,shotX=rear.origin.x;
            Advance(combat.Definition.mobLock-.04f);
            Assert.IsTrue(rear.resolved);
            Assert.AreEqual(shotX,rear.position.x,.001f,"The shot keeps its origin through recovery");
            Advance(.38f);
            Assert.That(side*(rear.position.x-shotX),Is.InRange(.2f,.46f),"The blocked rear mob should take a short step between shots");
            Advance(.30f);
            Assert.That(side*(rear.position.x-shotX),Is.InRange(.2f,.46f),"An occupied front should not make the rear walk back and forth");
            Assert.AreEqual(firedAt,rear.actionAt);
            Assert.AreEqual(readyAt,rear.nextAttack);

            Advance(readyAt-combat.Clock+.02f);
            Assert.IsTrue(rear.ranged);
            Assert.That(rear.actionAt,Is.InRange(readyAt,readyAt+.02f),"A blocked rear mob should fire from its new spot on schedule");
            Assert.That(side*(rear.origin.x-shotX),Is.InRange(.2f,.46f));
            firedAt=rear.actionAt;readyAt=rear.nextAttack;
            Advance(combat.Definition.mobLock+.10f);
            combat.HurtMob(System.Array.IndexOf(combat.Mobs,front),front.hp,recoil:false);
            Advance(.80f);
            Assert.Less(Mathf.Abs(rear.position.x-motor.Position.x),rear.stats.melee);
            Assert.AreEqual(firedAt,rear.actionAt,"Taking the opening must not skip the shared interval");
            Advance(readyAt-combat.Clock+.02f);
            Assert.IsFalse(rear.ranged,"The next attack should switch to melee when contact opens");
            Assert.That(rear.actionAt,Is.InRange(readyAt,readyAt+.02f));
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void RearGroundMobTakesASmallStepThatOpensMelee(int side)
        {
            var pack=combat.Mobs.Where(m=>m.spawnGroup=="Regular_4").ToArray();
            var front=pack[0];var rear=pack[1];
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(63,front.home.y+.05f)));
            front.position=new Vector2(motor.Position.x+side*.09f,front.home.y);
            rear.position=new Vector2(motor.Position.x+side*1.25f,rear.home.y);
            for(int i=2;i<pack.Length;i++)pack[i].position=new Vector2(motor.Position.x-side*i,pack[i].home.y);
            foreach(var m in pack) {m.engaged=true;m.nextAttack=combat.Clock+10;}
            rear.origin=rear.position;rear.attackFacing=-side;rear.ranged=rear.resolved=true;
            float ready=rear.nextAttack=combat.Clock+.6f;
            combat.AIEnabled=true;
            Advance(.01f);
            Assert.That(rear.groundApproachX,Is.EqualTo(motor.Position.x+side*1.19f).Within(.001f));
            Advance(.12f);
            Assert.LessOrEqual(Mathf.Abs(rear.position.x-motor.Position.x),rear.stats.melee);
            Assert.AreEqual(ready,rear.nextAttack);
            Advance(ready-combat.Clock+.02f);
            Assert.AreEqual(BambooProbeCombatSession.MobState.Attack,rear.state);
            Assert.IsFalse(rear.ranged);
        }
        [Test] public void SwitchingRegularMobsNeverReplacesBossDummiesOrCreatesDummyLinhBien()
        {
            var boss=combat.Mobs.Single(m=>m.view.Definition.boss);
            var dummies=combat.Mobs.Where(m=>m.view.Definition.dummy).ToArray();
            Assert.AreEqual(5,dummies.Length);
            foreach(int index in new[]{7,1,2,6})
            {
                arena.ChangeMob(index);arena.SetMobLevel(2);
                Assert.AreSame(boss,combat.Mobs.Single(m=>m.view.Definition.boss));Assert.AreEqual(20,boss.level);
                Assert.IsTrue(dummies.All(m=>m.view.Definition.dummy && !m.IsLinhBien));
                var linh=combat.Mobs.Single(m=>m.IsLinhBien);Assert.GreaterOrEqual(linh.level,8);
                Assert.IsFalse(linh.view.Definition.dummy);Assert.IsFalse(linh.view.Definition.boss);
                var baseStats=BambooProbeCombatSession.StatsAtLevel("base",linh.level,combat.Definition.bandit);
                Assert.AreEqual(baseStats.hp*5,linh.stats.hp);Assert.AreEqual(Mathf.FloorToInt(baseStats.attack*1.45f+.5f),linh.stats.attack);
            }
            Assert.Throws<System.ArgumentOutOfRangeException>(()=>arena.ChangeMob(8));
            Assert.Throws<System.ArgumentOutOfRangeException>(()=>arena.ChangeMob(0));
        }
        [Test] public void FixedDamageInputAcceptsLargeValuesAndOnlyOverridesLandedDirectHits()
        {
            combat.TestDamageEnabled=true;combat.TestDamage=1;int hp=combat.Mobs[0].hp;
            combat.HurtMob(0,500);Assert.AreEqual(hp-1,combat.Mobs[0].hp);
            Assert.IsTrue(combat.TrySetTestDamage("250"));
            foreach(string invalid in new[]{"", "-2", "0", "1e4", "2147483648"}) Assert.IsFalse(combat.TrySetTestDamage(invalid));
            combat.HurtMob(0,500);Assert.AreEqual(hp-251,combat.Mobs[0].hp);
            combat.HurtMob(0,0);Assert.AreEqual(hp-251,combat.Mobs[0].hp);
            combat.HurtMob(0,4,recoil:false,direct:false);Assert.AreEqual(hp-255,combat.Mobs[0].hp);
            Assert.IsTrue(combat.TrySetTestDamage("2147483647"));
            combat.HurtMob(0,1);Assert.AreEqual(0,combat.Mobs[0].hp);
            Assert.Throws<System.ArgumentOutOfRangeException>(()=>combat.TestDamage=0);
        }
        [Test] public void SplashPresentsAnImpactAtEveryUniqueLandedTargetIncludingTrainingDummies()
        {
            var dummies=combat.Mobs.Select((m,i)=>new{m,i}).Where(e=>e.m.view.Definition.dummy).ToArray();
            motor.PlaceOnGround(dummies[0].m.home+Vector2.left*.8f);
            combat.SetPlayerClass(1);combat.SelectSkill(3);combat.Select(dummies[0].i);combat.TestDamageEnabled=true;combat.TestDamage=1;
            Random.InitState(1);combat.Execute();Advance(.17f);
            var art=combat.GetComponent<BambooProbeSkillPreview>();
            Assert.Greater(art.PresentedTargets,1);Assert.AreEqual(art.PresentedTargets,dummies.Count(e=>e.m.view.HasSkillImpact));
            foreach(var target in dummies.Where(e=>e.m.view.HasSkillImpact))
            {var impact=target.m.view.GetComponentsInChildren<SpriteRenderer>().Single(r=>r.name=="SwordHitImpact");Assert.AreEqual(target.m.position.y,impact.bounds.min.y,.001f);Assert.That(impact.transform.localScale.x,Is.InRange(.6f,1.15f));}
            Assert.IsTrue(dummies.All(e=>!e.m.IsLinhBien));
        }
        [Test] public void InsufficientMpCannotCommitAndOpeningDevCancelsBufferedIntent()
        {
            combat.SetPlayerClass(1);combat.SelectSkill(3);
            int expectedCasts = combat.MaxMP / BambooProbeCombatSession.Skills[3].mp;
            int expectedRemainingMp = combat.MaxMP % BambooProbeCombatSession.Skills[3].mp;
            for(int i=0;i<expectedCasts;i++)
            {
                combat.Mobs[0].hp=combat.Mobs[0].stats.hp;combat.Mobs[0].state=BambooProbeCombatSession.MobState.Idle;
                combat.Mobs[0].position=combat.Mobs[0].previous=combat.Mobs[0].home;combat.Mobs[0].recoilLeft=0;
                combat.Select(0);combat.Execute();Advance(6.1f);
            }
            Assert.AreEqual(expectedRemainingMp,combat.PlayerMP);Assert.AreEqual(expectedCasts,combat.PlayerCasts);
            combat.Execute();Assert.AreEqual(expectedRemainingMp,combat.PlayerMP);Assert.AreEqual(expectedCasts,combat.PlayerCasts);Assert.IsFalse(combat.Pending);
            combat.UnlimitedMP=true;combat.Execute();Assert.AreEqual(expectedRemainingMp,combat.PlayerMP);Assert.AreEqual(expectedCasts+1,combat.PlayerCasts);
            combat.UnlimitedMP=false;
            combat.ResetCombat();combat.SelectSkill(1);combat.Select(0);combat.Execute();Advance(.45f);combat.Execute();Assert.IsTrue(combat.Pending);
            arena.GetComponent<BambooProbeDebugTools>().IsOpen=true;Assert.IsFalse(combat.Pending);
        }
        [Test] public void OnlyBoss141IgnoresRecoilAndReceivesSlowInsteadOfFreeze()
        {
            arena.SetMobLevel(20);combat.SetPlayerClass(2);combat.SelectSkill(6);
            int bossIndex=System.Array.FindIndex(combat.Mobs,m=>m.view.Definition.boss);
            motor.PlaceOnGround(combat.Mobs[bossIndex].home+Vector2.left*.8f);
            combat.Select(bossIndex);combat.Execute();Advance(combat.ActionHitDelay+.01f);
            var boss=combat.Mobs[bossIndex];Assert.AreEqual(0,boss.recoilLeft);Assert.AreEqual(0,boss.frozenUntil);
            Assert.Greater(boss.slowUntil,combat.Clock);float remaining=boss.nextAttack-combat.Clock;
            Advance(.1f);Assert.AreEqual(remaining-.075f,boss.nextAttack-combat.Clock,.0001f);
            Assert.AreEqual(14859,boss.stats.hp);
            Assert.AreEqual(185,boss.stats.attack);
            Assert.LessOrEqual(boss.stats.interval,1.8f);
            arena.ChangeMob(6);var normal=combat.Mobs[0];combat.HurtMob(0,1);Assert.Greater(normal.recoilLeft,0);
        }
        [UnityTest] public IEnumerator RiverBridgeCarriesThePlayerBetweenBothBanksWithoutJumpingOrFalling()
        {
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(77,3.8f)));
            yield return new WaitForFixedUpdate();motor.SetMove(1);
            for(int i=0;i<180 && motor.Position.x<95.5f;i++)
            {yield return new WaitForFixedUpdate();Assert.AreEqual(3.75f,motor.Position.y,.025f,"No gap or height mismatch along the bridge");}
            Assert.GreaterOrEqual(motor.Position.x,95.5f);motor.SetMove(-1);
            for(int i=0;i<180 && motor.Position.x>77;i++)
            {yield return new WaitForFixedUpdate();Assert.AreEqual(3.75f,motor.Position.y,.025f);}
            Assert.LessOrEqual(motor.Position.x,77);motor.SetMove(0);
        }
        [UnityTest, Category("Combat")]
        public IEnumerator FarRangedMobKeepsImpactAlivePastHitAndMatchesBowRangeLeash()
        {
            Assert.GreaterOrEqual(combat.Definition.leash, 12f, "Leash must stay long enough to resist free kiting.");
            Assert.GreaterOrEqual(combat.Definition.bandit.ranged, 6.0f, "Mob ranged reach should cover Bow max range.");
            Assert.GreaterOrEqual(combat.Definition.wolf.ranged, 6.0f, "Wolf ranged reach should cover Bow max range.");
            Assert.Greater(BambooProbeCombatSession.SplashReach(2), BambooProbeCombatSession.Skills[2].range + 3.3f);

            arena.ChangeMob(5); // split-atlas weapon mob with targetEffects
            var m = combat.Mobs[0];
            combat.AIEnabled = true;
            m.state = BambooProbeCombatSession.MobState.Attack;
            m.ranged = true;
            m.resolved = true;
            m.effectReleased = true;
            m.actionAt = combat.Clock;
            m.rangedHitAt = 0.72f;
            float duration = combat.MobActionDuration(m);
            Assert.GreaterOrEqual(duration, m.rangedHitAt + 0.35f, "Action lock must outlive far rangedHitAt so target impact plays.");

            var fx = m.view.GetComponentsInChildren<SpriteRenderer>(true).First(r => r.name == "TargetEffect");
            Advance(0.75f);
            m.view.PresentCombat(m, combat.Clock, duration);
            Assert.IsNotNull(fx.sprite, "Far-range target hit effect must stay visible after hitAt.");

            // Rooftop mob (3.75u higher, total dist <= 6.2u) can shoot back at ground Bow
            combat.ResetCombat();
            combat.AIEnabled = true;
            var roof = combat.Mobs.First(mb => mb.home.y >= 5.5f && mb.hp > 0);
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(roof.home.x + 2.0f, 2.3f)));
            roof.nextAttack = combat.Clock;
            roof.engaged = true;
            roof.passiveOnly = false;
            Advance(0.04f);
            Assert.AreEqual(BambooProbeCombatSession.MobState.Attack, roof.state, "Rooftop mob must shoot back when player stands below within symmetric ranged circle.");
            Assert.IsTrue(roof.ranged);

            // Passive-only mob returns beyond 4.5u; provoked mob keeps aggro at 9u
            combat.ResetCombat();
            combat.AIEnabled = true;
            var chaser = combat.Mobs[0];
            chaser.position = chaser.home + Vector2.right * 1.0f;
            chaser.previous = chaser.position;
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(chaser.home.x + 5.2f, chaser.home.y + 0.05f)));
            chaser.engaged = true;
            chaser.passiveOnly = true;
            Advance(0.04f);
            Assert.AreEqual(BambooProbeCombatSession.MobState.Return, chaser.state, "Unprovoked passive mob should return instead of chasing/sniping far away.");

            chaser.state = BambooProbeCombatSession.MobState.Idle;
            chaser.position = chaser.home;
            chaser.engaged = true;
            chaser.passiveOnly = false;
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(chaser.home.x + 9.0f, chaser.home.y + 0.05f)));
            Advance(0.04f);
            Assert.AreNotEqual(BambooProbeCombatSession.MobState.Return, chaser.state, "Provoked mob holds aggro within 12u leash.");

            // Player getting hit while running keeps Run pose instead of freezing into pose 21
            var visual = motor.GetComponent<BambooProbeVisual>();
            motor.SetMove(1f);
            yield return new WaitForFixedUpdate();
            typeof(BambooProbeCombatSession)
                .GetProperty("PlayerHitAt", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
                ?.SetValue(combat, combat.Clock);
            yield return null;
            Assert.AreEqual("Run", visual.Phase);
            Assert.AreNotEqual(21, visual.CurrentPose, "Running player must not freeze into hurt pose 21 when hit.");
            motor.SetMove(0f);

            // KeepTargetInPack defaults to true and light jump does not lose auto-target focus
            Assert.IsTrue(combat.KeepTargetInPack, "KeepTargetInPack must default to true.");
            combat.ResetCombat();
            int jumpTargetIdx = 0;
            var jumpTarget = combat.Mobs[jumpTargetIdx];
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(jumpTarget.home.x + 2.1f, jumpTarget.home.y + 0.05f)));
            combat.Select(jumpTargetIdx, BambooProbeCombatSession.FocusMode.Auto);
            motor.SubmitIntent(0f, true, true, false);
            for (int tick = 0; tick < 8; tick++)
            {
                yield return new WaitForFixedUpdate();
                motor.SubmitIntent(0f, false, true, false);
            }
            motor.SubmitIntent(0f, false, false, true);
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(motor.Grounded, "Player should still be airborne or have jumped.");
            Assert.AreEqual(jumpTargetIdx, combat.Focus, "Light jump must not lose auto-target focus.");
            motor.ClearInput();
        }

        [UnityTest] public IEnumerator AllCheckpointsAndWalkRegionsHaveRealSupport()
        {
            var dev=arena.GetComponent<BambooProbeDebugTools>();
            for(int i=0;i<15;i++)
            {
                dev.TeleportToCheckpoint(i);yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
                Assert.IsTrue(motor.Grounded,"Checkpoint "+i);
            }
            foreach(var m in combat.Mobs)
                for(float x=m.walkX.x;x<=m.walkX.y;x+=.25f)
                    Assert.IsTrue(Physics2D.RaycastAll(new Vector2(x,m.home.y+.1f),Vector2.down,.2f).Any(h=>h.collider.GetComponent<BambooProbeSurface>()!=null && h.normal.y>.5f && Mathf.Abs(h.point.y-m.home.y)<.02f),m.spawnGroup+" support at "+x);
        }
    }
}
#endif
