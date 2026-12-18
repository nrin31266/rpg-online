#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using HuyenLo.Probes;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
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

        [UnitySetUp]
        public IEnumerator Setup()
        {
            random = Random.state;
            Random.InitState(1);
            editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            background = InputSystem.settings.backgroundBehavior;
            runInBackground = Application.runInBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.runInBackground = true;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/CombatArena.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Object.FindAnyObjectByType<HuyenLo.Probes.Simulation.ArenaMockZoneManager>()?.EnterSandboxMode();
            yield return null;
            arena = Object.FindAnyObjectByType<BambooProbeArena>();
            combat = arena.GetComponent<BambooProbeCombatSession>();
            var econ = arena.GetComponent<HuyenLo.Probes.Economy.ArenaEconomySession>();
            if (econ != null) econ.enabled = false;
            combat.RequireWeaponToAttack = false;
            combat.HasEquippedWeapon = true;
            var vis = arena.GetComponent<BambooProbeVisual>();
            if (vis != null) vis.HasWeapon = true;
            motor = arena.GetComponent<BambooProbeMotor>();
            arena.GetComponent<BambooProbeInput>().enabled = false;
            combat.enabled = false;
            combat.AIEnabled = false;
            combat.Invulnerable = true;
            combat.FastSkillCooldowns = false;
            combat.AcquireMode = BambooProbeCombatSession.FocusAcquireMode.AutoProximity;
            arena.ChangeMob(1);
            arena.SetMobLevel(20);
            Assert.IsTrue(motor.PlaceOnGround(combat.Mobs[0].home + Vector2.left * .8f));
            yield return new WaitForFixedUpdate();
        }

        [TearDown]
        public void Cleanup()
        {
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            InputSystem.settings.backgroundBehavior = background;
            Application.runInBackground = runInBackground;
            Random.state = random;
        }

        private void Advance(float seconds)
        {
            for (int i = 0; i < Mathf.CeilToInt(seconds / .01f); i++) combat.Step(.01f);
        }

        private void ResetFixture(bool enableCombat = false, bool placeAtMob0 = true)
        {
            Random.InitState(1);
            var dbg = arena.GetComponent<BambooProbeDebugTools>();
            if (dbg != null) dbg.IsOpen = false;
            var input = arena.GetComponent<BambooProbeInput>();
            if (input != null)
            {
                input.StopAutoAttack();
                input.enabled = false;
            }
            motor.ClearInput();
            combat.enabled = enableCombat;
            combat.AIEnabled = false;
            combat.Invulnerable = true;
            combat.FastSkillCooldowns = false;
            combat.TestDamageEnabled = false;
            combat.UnlimitedMP = false;
            combat.AcquireMode = BambooProbeCombatSession.FocusAcquireMode.AutoProximity;
            combat.KeepTargetInPack = true;
            arena.ChangeMob(1);
            arena.SetMobLevel(20);
            combat.SetPlayerLevel(20);
            combat.SetPlayerClass(0);
            combat.ResetCombat();
            combat.GetComponent<BambooProbeSkillPreview>()?.Stop();
            if (placeAtMob0) motor.PlaceOnGround(combat.Mobs[0].home + Vector2.left * .8f, 1);
        }

        [Test]
        public void MobCurveAppliesBeforeVariantsAtAllTwentyLevels()
        {
            int[] hp = { 37, 43, 61, 96, 153, 200, 251, 305, 363, 425, 491, 561, 634, 711, 792, 877, 965, 1057, 1153, 1253 };
            int[] atk = { 7, 8, 10, 12, 14, 15, 17, 20, 22, 24, 27, 29, 32, 35, 38, 41, 44, 47, 51, 54 };
            Assert.AreEqual(.02f, BambooProbeCombatSession.LinhBienChance);
            for (int i = 0; i < hp.Length; i++)
            {
                var stats = BambooProbeCombatSession.StatsAtLevel("normal", i + 1, combat.Definition.wolf);
                Assert.AreEqual(hp[i], stats.hp, $"Lv {i + 1}");
                Assert.AreEqual(atk[i], stats.attack, $"Lv {i + 1}");
            }
        }

        [Test]
        public void RosterNpcGalleryBossIdentityAndSwitchingWork()
        {
            // 1. Scene serialization: 9 mob roster defs, 7 NPCs, spawn groups
            Assert.AreEqual(9, arena.Roster.Length);
            Assert.AreEqual(7, arena.Npcs.Length);
            CollectionAssert.AreEquivalent(new[] { "arena-0", "arena-53", "arena-131", "arena-134", "arena-178", "arena-222", "arena-203", "arena-218", "arena-141" }, arena.Roster.Select(d => d.id));
            Assert.AreEqual("arena-141", arena.Roster.Single(d => d.boss).id);
            Assert.IsFalse(arena.Roster[6].boss);
            Assert.IsFalse(arena.Roster[7].boss);
            foreach (var d in arena.Roster) { Assert.IsTrue(d.poses.All(s => s != null)); Assert.Greater(d.attack.Length, 0); }
            foreach (var n in arena.Npcs) { Assert.IsNotNull(n.view); Assert.AreEqual(2, n.frames.Length); Assert.IsTrue(n.frames.All(s => s != null)); }
            Assert.AreEqual(.9f, BambooProbeArena.NpcIdleCycleSeconds);
            Assert.AreEqual(.3f, BambooProbeArena.NpcIdleFirstFrameSeconds);
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3, 4 }, combat.Mobs.Where(m => m.spawnGroup.StartsWith("Regular_")).GroupBy(m => m.spawnGroup).Select(g => g.Count()));
            foreach (string group in new[] { "Roof", "Suspended", "ShallowWest", "ShallowEast", "GroveFloor", "WaterBridge", "TerraceLow", "TerraceMid", "TerraceTop" })
                Assert.IsTrue(combat.Mobs.Any(m => m.spawnGroup == group));

            // 2. Linh ornament only on valid living Linh
            CollectionAssert.AreEqual(new[] { "Effect214-0", "Effect214-1", "Effect214-2", "Effect214-3" }, combat.Definition.linhOrnament.Select(f => f.name));
            foreach (var m in combat.Mobs)
            {
                m.view.PresentCombat(m, combat.Clock, .8f);
                var ornament = m.view.GetComponentsInChildren<SpriteRenderer>().Single(r => r.name == "LinhBodyAura");
                Assert.AreEqual(m.IsLinhBien, ornament.sprite != null);
                if (!m.IsLinhBien) continue;
                Assert.Greater(ornament.bounds.size.x, m.view.Definition.statusSize.x * m.view.Definition.visualScale);
                Assert.AreEqual(Color.white, ornament.color);
                Assert.IsNull(m.view.transform.Find("LinhBienAura"));
                m.state = BambooProbeCombatSession.MobState.Dead;
                m.view.PresentCombat(m, combat.Clock, .8f);
                Assert.IsNull(ornament.sprite);
            }

            // 3. Only Boss141 ignores recoil and receives Slow instead of Freeze
            ResetFixture();
            arena.SetMobLevel(20);
            combat.SetPlayerClass(2);
            combat.SelectSkill(6);
            int bossIndex = System.Array.FindIndex(combat.Mobs, m => m.view.Definition.boss);
            motor.PlaceOnGround(combat.Mobs[bossIndex].home + Vector2.left * .8f);
            combat.Select(bossIndex);
            combat.Execute();
            Advance(combat.ActionHitDelay + .01f);
            var boss = combat.Mobs[bossIndex];
            Assert.AreEqual(0, boss.recoilLeft);
            Assert.AreEqual(0, boss.frozenUntil);
            Assert.Greater(boss.slowUntil, combat.Clock);
            float remaining = boss.nextAttack - combat.Clock;
            Advance(.1f);
            Assert.AreEqual(remaining - .075f, boss.nextAttack - combat.Clock, .0001f);
            Assert.AreEqual(18000, boss.stats.hp);
            Assert.AreEqual(96, boss.stats.attack);
            Assert.LessOrEqual(boss.stats.interval, 1.8f);
            arena.ChangeMob(6);
            var normal = combat.Mobs[0];
            combat.HurtMob(0, 1);
            Assert.Greater(normal.recoilLeft, 0);

            // 4. Roster switch preserves Boss, Dummies, Linh scaling, and level stats
            ResetFixture();
            boss = combat.Mobs.Single(m => m.view.Definition.boss);
            var dummies = combat.Mobs.Where(m => m.view.Definition.dummy).ToArray();
            Assert.AreEqual(5, dummies.Length);
            int hp = -1, attack = -1;
            for (int i = 1; i < arena.Roster.Length - 1; i++)
            {
                arena.ChangeMob(i);
                Assert.AreEqual(arena.Roster[i].level, arena.MobLevel);
                arena.SetMobLevel(13);
                if (i == 1) { hp = combat.Mobs[0].stats.hp; attack = combat.Mobs[0].stats.attack; }
                Assert.IsTrue(combat.Mobs.Where(m => !m.fixedAppearance).All(m => m.stats.hp == hp && m.stats.attack == attack && m.stats.level == 13));
            }
            Assert.AreEqual(634, hp);
            Assert.AreEqual(32, attack);
            Assert.AreEqual(96, BambooProbeCombatSession.StatsAtLevel("fixture", 4, combat.Definition.wolf).hp);
            foreach (int index in new[] { 7, 1, 2, 6 })
            {
                arena.ChangeMob(index);
                arena.SetMobLevel(2);
                Assert.AreSame(boss, combat.Mobs.Single(m => m.view.Definition.boss));
                Assert.AreEqual(20, boss.level);
                Assert.IsTrue(dummies.All(m => m.view.Definition.dummy && !m.IsLinhBien));
                var linh = combat.Mobs.Single(m => m.IsLinhBien);
                Assert.GreaterOrEqual(linh.level, 8);
                Assert.IsFalse(linh.view.Definition.dummy);
                Assert.IsFalse(linh.view.Definition.boss);
                var baseStats = BambooProbeCombatSession.StatsAtLevel("base", linh.level, combat.Definition.bandit);
                Assert.AreEqual(baseStats.hp * 4, linh.stats.hp);
                Assert.AreEqual(Mathf.FloorToInt(baseStats.attack * 1.25f + .5f), linh.stats.attack);
            }
            Assert.Throws<System.ArgumentOutOfRangeException>(() => arena.ChangeMob(8));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => arena.ChangeMob(0));
        }

        [Test]
        public void FocusTargetingStickyReacquireTabCycleAndClickPinWork()
        {
            // 1. Sticky auto-focus, reacquire after death, NSO max-axis distance
            combat.SetPlayerClass(1);
            Advance(.02f);
            Assert.AreEqual(0, combat.Focus);
            Assert.AreEqual(BambooProbeCombatSession.FocusMode.Auto, combat.Selection);
            combat.Mobs[1].position = combat.Mobs[0].position + Vector2.left * .3f;
            Advance(.02f);
            Assert.AreEqual(0, combat.Focus, "A nearer target cannot steal a valid focus");
            combat.HurtMob(0, combat.Mobs[0].hp);
            Assert.AreEqual(1, combat.Focus);
            Assert.AreEqual(0, combat.PlayerCasts);
            Advance(.02f);
            combat.ClearFocus();
            Advance(.1f);
            Assert.AreEqual(-1, combat.Focus, "Esc-clear must not immediately auto-select the same candidates");
            combat.Mobs[2].position = motor.Position + Vector2.right;
            Advance(.02f);
            Assert.GreaterOrEqual(combat.Focus, 0, "A new local candidate event permits acquisition");
            Assert.AreEqual(0, combat.PlayerCasts);
            Assert.AreEqual(combat.MaxMP, combat.PlayerMP);

            combat.ResetCombat();
            combat.SelectDemoSkill(4);
            foreach (var m in combat.Mobs) m.hp = 0;
            combat.Mobs[0].hp = combat.Mobs[1].hp = 100;
            combat.Mobs[0].position = motor.Position + new Vector2(0.45f, 0);
            combat.Mobs[1].position = motor.Position + new Vector2(0.4f, 0.4f);
            combat.ClearFocus();
            Advance(.02f);
            Assert.AreEqual(1, combat.Focus);
            Assert.AreEqual(0, combat.PlayerCasts);

            var skillsField = typeof(BambooProbeCombatSession).GetField("skillsEnabled", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            skillsField.SetValue(combat, false);
            try
            {
                combat.Mobs[0].hp = 100;
                combat.Select(0, BambooProbeCombatSession.FocusMode.Auto);
                combat.HurtMob(0, 100);
                Assert.AreEqual(1, combat.Focus);
            }
            finally { skillsField.SetValue(combat, true); }

            // 2. Existing candidate takeover when previous target moves too far
            ResetFixture();
            combat.SetPlayerClass(1);
            var input = combat.GetComponent<BambooProbeInput>();
            foreach (bool manualPin in new[] { false, true })
            {
                combat.ResetCombat();
                var initial = combat.Mobs[0];
                var candidate = combat.Mobs[1];
                candidate.position = motor.Position + Vector2.left * .8f;
                combat.Select(0, manualPin ? BambooProbeCombatSession.FocusMode.Explicit : BambooProbeCombatSession.FocusMode.Auto);
                Advance(.02f);
                Assert.AreEqual(0, combat.Focus);
                initial.position = motor.Position + Vector2.right * 9;
                if (manualPin) input.AutoMode = BambooProbeInput.AttackMode.Stationary;
                Advance(.02f);
                Assert.AreEqual(manualPin ? 0 : 1, combat.Focus);
                if (manualPin)
                {
                    initial.position = motor.Position + Vector2.right * 13;
                    Advance(.02f);
                    Assert.AreEqual(1, combat.Focus);
                    Assert.AreEqual(BambooProbeInput.AttackMode.Manual, input.AutoMode);
                }
                Assert.AreEqual(BambooProbeCombatSession.FocusMode.Auto, combat.Selection);
                Assert.AreEqual(0, combat.PlayerCasts);
                Assert.AreEqual(combat.MaxMP, combat.PlayerMP);
            }

            // 3. Tab cycling by reachability & group, click hit bounds on large bodies
            ResetFixture();
            foreach (var m in combat.Mobs) m.hp = 0;
            combat.SetPlayerClass(1);
            for (int i = 0; i < 3; i++)
            {
                var m = combat.Mobs[i];
                m.hp = 100;
                m.position = motor.Position + (i == 0 ? Vector2.up * 4 : Vector2.right * (i * .6f));
            }
            combat.Select(0);
            combat.Cycle(1); Assert.AreEqual(1, combat.Focus);
            combat.Cycle(1); Assert.AreEqual(2, combat.Focus);
            combat.Cycle(1); Assert.AreEqual(1, combat.Focus);
            combat.Cycle(-1); Assert.AreEqual(2, combat.Focus);
            Assert.AreEqual(BambooProbeCombatSession.FocusMode.Explicit, combat.Selection);

            foreach (var m in combat.Mobs) m.hp = 0;
            for (int i = 0; i < 3; i++)
            {
                var m = combat.Mobs[i];
                m.hp = 100;
                m.position = motor.Position + Vector2.right * (i + 1);
                m.home = m.position;
                m.walkX = new Vector2(motor.Position.x - 1, motor.Position.x + 5);
                m.spawnGroup = i == 2 ? "other" : "local";
            }
            combat.ClearFocus(); combat.Cycle(1); Assert.AreEqual(0, combat.Focus); combat.Cycle(1); Assert.AreEqual(1, combat.Focus);
            combat.Mobs[1].position = motor.Position + Vector2.right * .1f;
            combat.Cycle(1); Assert.AreEqual(2, combat.Focus); combat.Cycle(1); Assert.AreEqual(0, combat.Focus); combat.Cycle(-1); Assert.AreEqual(2, combat.Focus);
            var boss = combat.Mobs.Single(m => m.view.Definition.boss);
            boss.hp = 100;
            boss.position = motor.Position + Vector2.right * 5;
            float bodyEdge = boss.view.Definition.statusSize.x * boss.view.Definition.visualScale / 2 - .05f;
            Assert.Greater(bodyEdge, 1.3f);
            combat.SelectAt(boss.position + Vector2.right * bodyEdge + Vector2.up * .4f);
            Assert.AreEqual(System.Array.IndexOf(combat.Mobs, boss), combat.Focus, "The edge of a large body remains clickable");
            Assert.AreEqual(0, combat.PlayerCasts);
            Assert.AreEqual(combat.MaxMP, combat.PlayerMP);

            // 4. Clicked pin does not retarget during auto, second click releases
            ResetFixture();
            combat.SelectDemoSkill(1);
            var distant = combat.Mobs[1];
            distant.position = motor.Position + Vector2.right * 4;
            var click = distant.position + Vector2.up * .2f;
            combat.SelectAt(click);
            Assert.AreEqual(1, combat.Focus);
            Assert.AreEqual(BambooProbeCombatSession.FocusMode.Explicit, combat.Selection);
            input.AutoMode = BambooProbeInput.AttackMode.Stationary;
            input.TickAutoAttack();
            Assert.AreEqual(1, combat.Focus);
            Assert.AreEqual(0, combat.PlayerCasts);
            combat.SelectAt(click);
            Assert.AreEqual(BambooProbeCombatSession.FocusMode.Auto, combat.Selection);
            input.TickAutoAttack();
            Assert.AreEqual(0, combat.Focus);
            Assert.AreEqual(1, combat.PlayerCasts);

            combat.ResetCombat();
            distant.position = motor.Position + Vector2.right * 4;
            combat.SelectAt(distant.position + Vector2.up * .2f);
            input.AutoMode = BambooProbeInput.AttackMode.Approach;
            combat.HurtMob(1, distant.hp);
            Assert.AreEqual(-1, combat.Focus);
            Assert.AreEqual(BambooProbeInput.AttackMode.Manual, input.AutoMode);
        }

        [Test]
        public void SkillLocksCooldownsRangesMpAndBufferedIntentWork()
        {
            // 1. Level & class skill lock selection without casting or spending MP
            combat.SetPlayerClass(1);
            combat.SetPlayerLevel(5);
            int mpAfterLv5 = combat.PlayerMP;
            Assert.IsTrue(combat.SelectSkill(1)); Assert.IsFalse(combat.SelectSkill(2)); Assert.AreEqual(1, combat.SelectedSkill);
            combat.SetPlayerLevel(10); Assert.IsTrue(combat.SelectSkill(2)); Assert.IsFalse(combat.SelectSkill(3));
            combat.SetPlayerLevel(17); Assert.IsTrue(combat.SelectSkill(3)); Assert.IsFalse(combat.SelectSkill(6));
            combat.SetPlayerClass(0); combat.SelectSlot(2); Assert.AreEqual(0, combat.SelectedSkill);
            Assert.AreEqual(0, combat.PlayerCasts); Assert.AreEqual(mpAfterLv5, combat.PlayerMP);

            // 2. Seven actions commit once, independent cooldowns, resolve at hit clock
            for (int skill = 0; skill < 7; skill++)
            {
                combat.ResetCombat();
                combat.SetPlayerLevel(20);
                combat.SetPlayerClass(skill == 0 ? 0 : skill <= 3 ? 1 : 2);
                Assert.IsTrue(combat.SelectSkill(skill));
                combat.Select(0);
                int mp = combat.PlayerMP;
                var spec = BambooProbeCombatSession.Skills[skill];
                combat.Execute();
                Assert.AreEqual(1, combat.PlayerCasts);
                Assert.AreEqual(mp - spec.mp, combat.PlayerMP);
                Assert.AreEqual(spec.cooldown, combat.SkillCooldown(skill), .0001f);
                combat.Execute();
                Assert.AreEqual(1, combat.PlayerCasts);
                Advance(combat.ActionHitDelay - .02f);
                Assert.AreEqual(0, combat.ResolvedHits);
                Advance(.03f);
                Assert.AreEqual(skill == 5 ? 3 : 1, combat.ResolvedHits);
                int hits = combat.ResolvedHits;
                Advance(spec.actionLock);
                Assert.AreEqual(hits, combat.ResolvedHits);
            }

            // 3. Buffered skill pins selection/target & empty target has no cost
            ResetFixture();
            combat.SetPlayerClass(1);
            combat.SelectSkill(1);
            combat.Select(0);
            combat.Execute();
            Advance(.45f);
            combat.Execute();
            Assert.IsTrue(combat.Pending);
            combat.SelectSkill(2);
            Advance(.16f);
            Assert.AreEqual(2, combat.PlayerCasts);
            Assert.AreEqual(combat.MaxMP - 4, combat.PlayerMP);
            Assert.Greater(combat.SkillCooldown(1), 0);
            Assert.AreEqual(0, combat.SkillCooldown(2));
            combat.ClearFocus();
            Assert.IsFalse(combat.Pending);
            foreach (var m in combat.Mobs) m.hp = 0;
            Advance(1);
            int mpBefore = combat.PlayerMP, castsBefore = combat.PlayerCasts;
            combat.Execute();
            Assert.AreEqual(mpBefore, combat.PlayerMP);
            Assert.AreEqual(castsBefore, combat.PlayerCasts);

            // 4. Primary range & sword vertical cutoff
            ResetFixture();
            float[] ranges = { 0f, 1.55f, 1.7f, 1.85f, 5.7f, 5.4f, 5.6f };
            var mob0 = combat.Mobs[0];
            for (int skill = 1; skill <= 6; skill++)
            {
                combat.ResetCombat();
                combat.SelectDemoSkill(skill);
                float range = ranges[skill];
                Assert.AreEqual(range, BambooProbeCombatSession.Skills[skill].range);
                Assert.AreEqual(skill < 4 ? 1 : range, BambooProbeCombatSession.SkillVerticalLimit(skill));
                mob0.position = motor.Position + Vector2.right * (range + .10f);
                Assert.AreEqual("Ngoài tầm", combat.SkillTargetBlock(0, skill));
                mob0.position = motor.Position + Vector2.right * (range - .10f);
                Assert.AreEqual("", combat.SkillTargetBlock(0, skill));
                combat.Select(0);
                combat.Execute();
                Assert.AreEqual(1, combat.PlayerCasts);
                if (skill <= 3)
                {
                    combat.ResetCombat();
                    mob0.position = motor.Position + new Vector2(.5f, 1.05f);
                    Assert.AreEqual("Lệch tầng cận chiến", combat.SkillTargetBlock(0, skill));
                    mob0.position = motor.Position + new Vector2(.5f, .95f);
                    Assert.AreEqual("", combat.SkillTargetBlock(0, skill));
                    combat.SelectDemoSkill(skill);
                    combat.Select(0);
                    combat.Execute();
                    Assert.AreEqual(1, combat.PlayerCasts);
                }
            }

            // 5. Insufficient MP blocks commit & opening Dev cancels buffered intent
            ResetFixture();
            combat.SetPlayerClass(1);
            combat.SelectSkill(3);
            int expectedCasts = combat.MaxMP / BambooProbeCombatSession.Skills[3].mp;
            int expectedRemainingMp = combat.MaxMP % BambooProbeCombatSession.Skills[3].mp;
            for (int i = 0; i < expectedCasts; i++)
            {
                combat.Mobs[0].hp = combat.Mobs[0].stats.hp;
                combat.Mobs[0].state = BambooProbeCombatSession.MobState.Idle;
                combat.Mobs[0].position = combat.Mobs[0].previous = combat.Mobs[0].home;
                combat.Mobs[0].recoilLeft = 0;
                combat.Select(0);
                combat.Execute();
                Advance(6.1f);
            }
            Assert.AreEqual(expectedRemainingMp, combat.PlayerMP);
            Assert.AreEqual(expectedCasts, combat.PlayerCasts);
            combat.Execute();
            Assert.AreEqual(expectedRemainingMp, combat.PlayerMP);
            Assert.AreEqual(expectedCasts, combat.PlayerCasts);
            Assert.IsFalse(combat.Pending);
            combat.UnlimitedMP = true;
            combat.Execute();
            Assert.AreEqual(expectedRemainingMp, combat.PlayerMP);
            Assert.AreEqual(expectedCasts + 1, combat.PlayerCasts);
            combat.UnlimitedMP = false;
            combat.ResetCombat();
            combat.SelectSkill(1);
            combat.Select(0);
            combat.Execute();
            Advance(.45f);
            combat.Execute();
            Assert.IsTrue(combat.Pending);
            arena.GetComponent<BambooProbeDebugTools>().IsOpen = true;
            Assert.IsFalse(combat.Pending);

            // 6. Bow pose tail, stowed bow, distance flight delay & source VFX contact
            ResetFixture();
            var art = combat.GetComponent<BambooProbeSkillPreview>();
            var visual = combat.GetComponent<BambooProbeVisual>();
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var started = typeof(BambooProbeSkillPreview).GetField("started", flags);
            bool BowHeld() => art.GetComponentsInChildren<SpriteRenderer>().Any(r => r.name.StartsWith("SkillPreview") && r.sortingOrder == 230 && r.sprite != null);

            combat.SelectDemoSkill(4); combat.Select(0); combat.Execute();
            art.Stop(); Advance(.2f); Assert.IsTrue(combat.PlayerActing);
            visual.SendMessage("LateUpdate");
            Assert.AreEqual("Idle", visual.Phase); Assert.LessOrEqual(visual.CurrentPose, 1); Assert.IsTrue(visual.UseBow);

            foreach (int skill in new[] { 4, 5, 6 })
            {
                combat.ResetCombat(); combat.SelectDemoSkill(skill); combat.Select(0); combat.Execute();
                started.SetValue(art, Time.time - (combat.ActionHitDelay + .08f));
                art.SendMessage("LateUpdate"); Assert.IsTrue(art.OverridesPose); Assert.IsTrue(BowHeld());
                started.SetValue(art, Time.time - (combat.ActionHitDelay + .12f));
                art.SendMessage("LateUpdate"); Assert.IsTrue(art.OverridesPose); Assert.IsFalse(BowHeld());
                Assert.IsTrue(visual.GetComponentsInChildren<SpriteRenderer>().Any(r => r.sprite == visual.Appearances.bow));
                art.Stop();
            }

            var arrows = (SpriteRenderer[])typeof(BambooProbeSkillPreview).GetField("arrows", flags).GetValue(art);
            foreach (int skill in new[] { 5, 6 })
            {
                art.PlayCombat(skill, 1, motor.Position, combat.Mobs[0].home, BambooProbeCombatSession.Skills[skill].hit, .4f);
                art.BindCombatTargets(combat.Mobs, new[] { 0, 1, 2 }, new[] { combat.Mobs[0].life, combat.Mobs[1].life, combat.Mobs[2].life }, 3);
                if (skill == 6)
                {
                    started.SetValue(art, Time.time - .10f); art.SendMessage("LateUpdate");
                    Assert.IsFalse(arrows.Any(r => r.sprite != null));
                    Assert.IsTrue(art.GetComponentsInChildren<SpriteRenderer>().Any(r => r.name.StartsWith("SkillPreview") && r.sprite != null && r.GetComponent<UnityEngine.Rendering.SortingGroup>().enabled));
                }
                started.SetValue(art, Time.time - (art.ProjectileReleaseAt + .01f)); art.SendMessage("LateUpdate");
                Assert.AreEqual(1, arrows.Count(r => r.sprite != null));
                art.Stop();
            }

            foreach (int skill in new[] { 4, 5, 6 })
            {
                combat.ResetCombat(); combat.SelectDemoSkill(skill);
                var near = combat.Mobs[0];
                near.position = motor.Position + Vector2.right * .8f;
                combat.Select(0); combat.Execute(); float nearDelay = combat.ActionHitDelay;
                combat.ResetCombat(); combat.SelectDemoSkill(skill);
                near.position = motor.Position + Vector2.right * (BambooProbeCombatSession.Skills[skill].range - .1f);
                combat.Select(0); combat.Execute(); float farDelay = combat.ActionHitDelay;
                Assert.AreEqual(1, combat.PlayerCasts);
                Assert.Greater(farDelay, nearDelay + .09f);
                Assert.LessOrEqual(farDelay, BambooProbeCombatSession.Skills[skill].actionLock);
                Assert.AreEqual(BambooProbeCombatSession.BowFlightTicks(new Vector2(5, 2), skill), BambooProbeCombatSession.BowFlightTicks(new Vector2(-5, -2), skill));
                Advance(farDelay - .02f); Assert.Zero(combat.ResolvedHits);
                Advance(.04f); Assert.Greater(combat.ResolvedHits, 0); int hits = combat.ResolvedHits;
                Advance(.5f); Assert.AreEqual(hits, combat.ResolvedHits);
            }

            combat.ResetCombat(); combat.SelectDemoSkill(6); combat.TestDamageEnabled = true; combat.TestDamage = 1;
            combat.Mobs[0].position = motor.Position + Vector2.right * 5.55f;
            combat.Select(0); combat.Execute();
            Assert.Greater(combat.ActionHitDelay, .35f);
            Advance(.25f); combat.SelectDemoSkill(4); combat.Execute(); Assert.IsTrue(combat.Pending);
            combat.Step(.1501f);
            Assert.AreEqual(2, combat.PlayerCasts);
            Assert.Greater(combat.ResolvedHits, 0, "The first arrow must resolve before a new action overwrites its snapshot");

            ResetFixture();
            foreach (int skill in new[] { 1, 2, 3, 4, 5, 6 })
            {
                var profile = BambooProbeCombatSession.Skills[skill];
                art.PlayCombat(skill, 1, motor.Position, combat.Mobs[0].home, profile.hit, profile.actionLock);
                Assert.AreEqual(0, art.FrameIndex, "A new cast cannot inherit the previous cast pose index");
                int contact = System.Array.FindIndex(art.Data.profiles[skill].stand, f => f.draws.Any(d => d.role == "target-impact"));
                Assert.AreEqual(contact, art.SourceFrameAt(profile.hit), .001f, "Contact cannot lag behind authority hit");
                if (skill == 3 || skill == 6) Assert.GreaterOrEqual(art.SourceFrameAt(.08f), 4, "The four startup burst frames must finish quickly");
                art.Sample(4); art.Stop();
            }

            combat.SelectDemoSkill(5); combat.Select(0); combat.Execute();
            var impacts = art.Data.profiles[5].stand.SelectMany(f => f.draws).Where(d => d.role == "target-impact" || d.role == "source-vfx-2").Select(d => art.Data.sprites[d.sprite].name).ToArray();
            art.Sample(8);
            var layers = art.GetComponentsInChildren<SpriteRenderer>().Where(r => r.name.StartsWith("SkillPreview") && r.sprite != null).ToArray();
            Assert.IsFalse(layers.Any(r => impacts.Contains(r.sprite.name)), "Target explosions belong only to actual targets");
            combat.ResetCombat(); combat.SelectDemoSkill(3); combat.Select(0); combat.Execute();
            art.Sample(1);
            layers = art.GetComponentsInChildren<SpriteRenderer>().Where(r => r.name.StartsWith("SkillPreview") && r.GetComponent<UnityEngine.Rendering.SortingGroup>()?.enabled == true && r.sprite != null).ToArray();
            Assert.IsNotEmpty(layers);
            var positions = layers.Select(r => r.transform.position).ToArray();
            art.transform.position += Vector3.right;
            visual.SampleSkillPose(14, false, -1);
            art.Sample(1);
            for (int i = 0; i < layers.Length; i++) Assert.AreEqual(positions[i], layers[i].transform.position);
        }

        [Test, Category("Combat")]
        public void SplashPropagationWallsStatusAndPixelChainWork()
        {
            // 1. Bow links distinct secondaries
            var targets = combat.Mobs.Select((m, i) => new { m, i }).Where(e => e.m.spawnGroup == "TrainingMain").ToArray();
            var chain = combat.GetComponentInChildren<BambooProbeNsoChain>();
            foreach (int skill in new[] { 5, 6 })
            {
                combat.ResetCombat();
                foreach (var m in combat.Mobs.Where(m => m.spawnGroup != "TrainingMain")) m.hp = 0;
                Assert.IsTrue(motor.PlaceOnGround(targets[0].m.home + Vector2.left));
                combat.SelectDemoSkill(skill); combat.TestDamageEnabled = true; combat.TestDamage = 1;
                int[] hp = targets.Select(e => e.m.hp).ToArray();
                Random.InitState(6); combat.Select(targets[0].i); combat.Execute();
                Assert.AreEqual(0, chain.TargetCount);
                if (skill == 5) combat.ClearFocus();
                Advance(combat.ActionHitDelay + .01f);
                Assert.AreEqual(3, combat.ResolvedHits);
                for (int i = 0; i < targets.Length; i++) Assert.Less(targets[i].m.hp, hp[i]);
                Assert.AreEqual(3, chain.TargetCount);
                Assert.Greater(chain.VertexCount, 0);
            }

            // 2. Bow propagation stops at a real wall
            ResetFixture();
            var first = combat.Mobs[0];
            var second = combat.Mobs[1];
            var wall = new GameObject("PropagationWall");
            try
            {
                wall.transform.position = motor.Position + new Vector2(2.5f, 1.3f);
                wall.AddComponent<BambooProbeSurface>();
                wall.AddComponent<BoxCollider2D>().size = new Vector2(.12f, .16f);
                Physics2D.SyncTransforms();
                foreach (int skill in new[] { 5, 6 })
                {
                    combat.ResetCombat();
                    foreach (var m in combat.Mobs.Skip(2)) m.hp = 0;
                    first.position = motor.Position + new Vector2(2, 0);
                    second.position = motor.Position + new Vector2(3, 1);
                    combat.SelectDemoSkill(skill); combat.TestDamageEnabled = true; combat.TestDamage = 1;
                    int hp = second.hp;
                    Random.InitState(6); combat.Select(0); combat.Execute();
                    Advance(combat.ActionHitDelay + .01f);
                    Assert.AreEqual(skill == 5 ? 3 : 1, combat.ResolvedHits);
                    Assert.AreEqual(hp, second.hp);
                    Assert.AreEqual(0, combat.GetComponentInChildren<BambooProbeNsoChain>().VertexCount);
                }
            }
            finally { Object.DestroyImmediate(wall); Physics2D.SyncTransforms(); }

            // 3. Splash reach on same lane vs distant floor
            ResetFixture();
            foreach (int skill in new[] { 2, 3, 5, 6 })
            {
                combat.ResetCombat();
                foreach (var m in combat.Mobs.Skip(4)) m.hp = 0;
                foreach (var m in combat.Mobs.Take(4)) m.stats.evasion = 0;
                var primary = motor.Position + Vector2.right * .55f;
                combat.Mobs[0].position = primary;
                combat.Mobs[1].position = primary + Vector2.right * 3.10f;
                combat.Mobs[2].position = primary + new Vector2(.2f, -1.6f);
                combat.Mobs[3].position = primary + Vector2.right * 3.5f;
                var hp = combat.Mobs.Take(4).Select(m => m.hp).ToArray();
                combat.SelectDemoSkill(skill); combat.TestDamageEnabled = true; combat.TestDamage = 1;
                Random.InitState(6); combat.Select(0); combat.Execute(); Advance(combat.ActionHitDelay + .01f);
                Assert.Less(combat.Mobs[1].hp, hp[1]);
                Assert.AreEqual(hp[2], combat.Mobs[2].hp);
                Assert.AreEqual(hp[3], combat.Mobs[3].hp);
                Assert.AreEqual(skill == 5 ? 3 : 2, combat.ResolvedHits);
            }

            // 4. Sword splash hits 3 targets & presents SwordHitImpact
            ResetFixture();
            targets = combat.Mobs.Select((m, i) => new { m, i }).Where(e => e.m.spawnGroup == "TrainingMain").ToArray();
            motor.PlaceOnGround(targets[0].m.home + Vector2.left * .8f);
            combat.SelectDemoSkill(2); combat.TestDamageEnabled = true; combat.TestDamage = 1;
            int[] dummyHp = targets.Select(e => e.m.hp).ToArray();
            Random.InitState(6); combat.Select(targets[0].i); combat.Execute(); Advance(.15f);
            Assert.AreEqual(3, combat.ResolvedHits);
            Assert.IsTrue(targets.Select((e, i) => e.m.hp < dummyHp[i]).All(hit => hit));

            combat.ResetCombat();
            Assert.IsTrue(motor.PlaceOnGround(combat.Mobs[0].home + Vector2.left * .8f));
            combat.SetPlayerClass(1); combat.SelectSkill(2);
            var origin = combat.Mobs[0].position;
            for (int i = 1; i < 3; i++) { combat.Mobs[i].position = origin + Vector2.right * i * .5f; combat.Mobs[i].previous = combat.Mobs[i].position; }
            combat.Select(0); combat.Execute(); Advance(.15f); Assert.AreEqual(3, combat.ResolvedHits);

            combat.ResetCombat();
            var dummies = combat.Mobs.Select((m, i) => new { m, i }).Where(e => e.m.view.Definition.dummy).ToArray();
            motor.PlaceOnGround(dummies[0].m.home + Vector2.left * .8f);
            combat.SetPlayerClass(1); combat.SelectSkill(3); combat.Select(dummies[0].i); combat.TestDamageEnabled = true; combat.TestDamage = 1;
            Random.InitState(1); combat.Execute(); Advance(.17f);
            var art = combat.GetComponent<BambooProbeSkillPreview>();
            Assert.Greater(art.PresentedTargets, 1);
            Assert.AreEqual(art.PresentedTargets, dummies.Count(e => e.m.view.HasSkillImpact));
            foreach (var target in dummies.Where(e => e.m.view.HasSkillImpact))
            {
                var impact = target.m.view.GetComponentsInChildren<SpriteRenderer>().Single(r => r.name == "SwordHitImpact");
                Assert.AreEqual(target.m.position.y, impact.bounds.min.y, .001f);
                Assert.That(impact.transform.localScale.x, Is.InRange(.6f, 1.15f));
            }
            Assert.IsTrue(dummies.All(e => !e.m.IsLinhBien));

            // 5. Independent Burn/Freeze rolls across splash targets
            ResetFixture();
            foreach (int skill in new[] { 3, 6 })
            {
                bool all = false;
                for (int seed = 0; seed < 64 && !all; seed++)
                {
                    combat.ResetCombat(); combat.SelectDemoSkill(skill); combat.UnlimitedMP = true; combat.TestDamageEnabled = true; combat.TestDamage = 1;
                    var org = combat.Mobs[0].home;
                    for (int i = 0; i < 3; i++) combat.Mobs[i].position = org + Vector2.right * i * .6f;
                    Random.InitState(seed); combat.Select(0); combat.Execute(); Advance(combat.ActionHitDelay + .01f);
                    all = combat.Mobs.Take(3).All(m => skill == 3 ? m.burnUntil > combat.Clock : m.frozenUntil > combat.Clock);
                }
                Assert.IsTrue(all, "Secondary landed targets must each receive their own status roll: skill " + skill);
            }

            // 6. NSO status sprites hold frozen pose & clear cleanly
            ResetFixture();
            Assert.AreEqual("Small290", combat.Definition.freeze.name); Assert.AreEqual(0, combat.Definition.freeze.pivot.y);
            CollectionAssert.AreEqual(new[] { "Small1013", "Small1014", "Small1015", "Small1016" }, combat.Definition.burn.Select(s => s.name));
            foreach (var sprite in combat.Definition.burn.Append(combat.Definition.freeze)) Assert.AreEqual(96, sprite.pixelsPerUnit);
            var mobStatus = combat.Mobs[0];
            var view = mobStatus.view;
            view.ShowPose(view.Definition.move[0]);
            int pose = view.CurrentPose;
            mobStatus.hitAt = -100; mobStatus.frozenUntil = .5f; mobStatus.burnUntil = .8f; mobStatus.state = BambooProbeCombatSession.MobState.Patrol;
            view.PresentCombat(mobStatus, .2f, .8f); Assert.AreEqual(pose, view.CurrentPose);
            var sprites = view.GetComponentsInChildren<SpriteRenderer>();
            var ice = sprites.Single(s => s.name == "NsoFreeze290");
            var fire = sprites.Single(s => s.name == "NsoBurn1013");
            // Unity can return distinct managed wrappers for the same native Sprite.
            // Compare Unity object identity, retaining the exact asset requirement.
            Assert.IsTrue(combat.Definition.freeze == ice.sprite, "Freeze effect must use the same native Sprite asset"); Assert.IsNotNull(fire.sprite);
            Assert.That(ice.transform.localScale.x, Is.InRange(.6f, 1.6f));
            Assert.Less(ice.bounds.size.y, view.Definition.statusSize.y * .6f);
            Assert.That(fire.transform.localScale.x, Is.InRange(.55f, 1.05f));
            Assert.IsNotNull(combat.Definition.critIcon);
            Assert.AreEqual("−120", BambooProbeCombatText.Label(120, true));
            Assert.Greater(BambooProbeCombatText.Tint(120, true, false).g, .6f);
            view.PresentCombat(mobStatus, .6f, .8f); Assert.IsNull(ice.sprite); Assert.IsNotNull(fire.sprite);
            mobStatus.state = BambooProbeCombatSession.MobState.Dead; view.PresentCombat(mobStatus, .7f, .8f); Assert.IsNull(ice.sprite); Assert.IsNull(fire.sprite);
            mobStatus.state = BambooProbeCombatSession.MobState.Return; mobStatus.frozenUntil = mobStatus.burnUntil = combat.Clock + 2; Advance(.02f);
            Assert.AreEqual(0, mobStatus.frozenUntil); Assert.AreEqual(0, mobStatus.burnUntil);
            view.PresentCombat(mobStatus, combat.Clock, .8f); Assert.IsNull(ice.sprite); Assert.IsNull(fire.sprite);
            view.ResetPreview(); Assert.IsNull(ice.sprite); Assert.IsNull(fire.sprite);
            Assert.AreEqual(new Vector2(-0.36f, 2.32f), BambooProbeMobPreview.BurnOffset(0, new Vector2(2, 4)));
            Assert.AreEqual(new Vector2(0.36f, 2.56f), BambooProbeMobPreview.BurnOffset(4, new Vector2(2, 4)));
            Assert.AreEqual(new Vector2(-0.32f, 1.28f), BambooProbeMobPreview.BurnOffset(8, new Vector2(2, 4)));
            Assert.AreEqual(new Vector2(0.32f, 1.68f), BambooProbeMobPreview.BurnOffset(12, new Vector2(2, 4)));

            // 7. Native pixel chain draws resolved targets & never consumes Random
            ResetFixture();
            Random.InitState(123); float expected = Random.value; Random.InitState(123);
            chain.Begin(new[] { Vector2.zero, new Vector2(2, 1), new Vector2(2.5f, .5f) }, 3);
            Assert.Greater(chain.VertexCount, 0); Assert.AreEqual(expected, Random.value);
            var renderer = chain.GetComponent<MeshRenderer>(); Assert.IsTrue(renderer.enabled);
            chain.Sample(.401f); Assert.IsFalse(renderer.enabled);
            chain.Begin(new[] { Vector2.zero }, 1); Assert.AreEqual(0, chain.VertexCount); Assert.IsFalse(renderer.enabled);
            chain.Begin(new[] { Vector2.zero, new Vector2(2.9f, 0), new Vector2(-2.9f, 0) }, 3); Assert.AreEqual(3, chain.TargetCount); Assert.Greater(chain.VertexCount, 0);
            chain.Begin(new[] { Vector2.zero, new Vector2(3.3f, 0), new Vector2(0, 1.2f) }, 3);
            Assert.AreEqual(3, chain.TargetCount); Assert.Greater(chain.VertexCount, 0); Assert.IsTrue(renderer.enabled);
            chain.Clear(); Assert.AreEqual(0, chain.TargetCount);
            art = combat.GetComponent<BambooProbeSkillPreview>();
            var primaryMob = combat.Mobs[0];
            var secondaryMob = combat.Mobs[1];
            art.PlayCombat(5, 1, motor.Position, primaryMob.position, .2f, .34f);
            art.PresentLandedHit(1, secondaryMob);
            art.PresentLandedHit(0, primaryMob);
            art.PresentLinks(0, BambooProbeMobPreview.PresentationCenter(primaryMob));
            Assert.AreEqual(2, chain.TargetCount); Assert.Greater(chain.VertexCount, 0);
            art.Stop();
        }

        [UnityTest]
        public IEnumerator GroundSkillActionLocksAndAirCombatWork()
        {
            combat.enabled = true; combat.TestDamageEnabled = true; combat.TestDamage = 1; combat.UnlimitedMP = true;
            for (int skill = 1; skill <= 6; skill++)
            {
                combat.ResetCombat(); combat.SelectDemoSkill(skill); motor.PlaceOnGround(combat.Mobs[0].home + Vector2.left * .8f, -1);
                yield return new WaitForFixedUpdate(); combat.Select(0); combat.Execute(); var at = motor.Position;
                Assert.AreEqual(1, combat.PlayerCasts); Assert.AreEqual(1, motor.Facing);
                while (combat.PlayerActing)
                {
                    motor.SubmitIntent(-1, true, true, false); yield return new WaitForFixedUpdate();
                    if (!combat.PlayerActing) break;
                    Assert.Less(Mathf.Abs(motor.Position.x - at.x), .025f, "Ground lock skill " + skill);
                    Assert.IsTrue(motor.Grounded); Assert.AreEqual(1, motor.Facing);
                }
                motor.SubmitIntent(-1, false, false, true);
                for (int i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
                Assert.Less(motor.Velocity.x, 0); Assert.AreEqual(-1, motor.Facing);
            }

            combat.ResetCombat(); combat.SetPlayerClass(1); motor.PlaceOnGround(combat.Mobs[0].home + Vector2.right * .8f, 1);
            yield return new WaitForFixedUpdate(); combat.Select(0); combat.Execute();
            Assert.AreEqual(-1, combat.ActionFacing); Assert.AreEqual(-1, motor.Facing);
            for (int i = 0; i < 35; i++)
            {
                yield return new WaitForFixedUpdate(); yield return null;
                Assert.AreEqual(-1, motor.Facing);
                Assert.AreEqual(-1, combat.GetComponent<BambooProbeVisual>().FacingScale);
            }

            // Air Bow casts
            ResetFixture(enableCombat: true);
            combat.TestDamageEnabled = true; combat.TestDamage = 1;
            foreach (int skill in new[] { 4, 5, 6 })
            {
                combat.ResetCombat(); combat.SelectDemoSkill(skill); motor.PlaceOnGround(combat.Mobs[0].home + Vector2.left * .8f);
                yield return new WaitForFixedUpdate(); motor.SubmitIntent(skill == 5 ? 1 : 0, true, true, false);
                for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
                Assert.IsFalse(motor.Grounded);
                float vx = motor.Velocity.x, y = motor.Velocity.y;
                combat.Select(0); combat.Execute(); Assert.AreEqual(1, combat.PlayerCasts); Assert.IsTrue(combat.ActionAir);
                var art = combat.GetComponent<BambooProbeSkillPreview>();
                Assert.AreEqual(art.Data.profiles[4].fly[0].pose, combat.GetComponent<BambooProbeVisual>().CurrentPose);
                Assert.That(art.ProjectileOrigin.y - motor.Position.y, Is.InRange(.2f, .8f));
                if (skill == 5)
                {
                    motor.SubmitIntent(-1, false, false, true);
                    for (int i = 0; i < 4; i++) yield return new WaitForFixedUpdate();
                    Assert.AreEqual(vx, motor.Velocity.x, .01f); Assert.Less(motor.Velocity.y, y);
                }
                Advance(combat.ActionHitDelay + .01f);
                Assert.AreEqual(skill == 5 ? 3 : 1, combat.ResolvedHits);
            }

            // Air & Grounded Sword swings
            ResetFixture(enableCombat: false);
            var swordArt = combat.GetComponent<BambooProbeSkillPreview>();
            var visual = combat.GetComponent<BambooProbeVisual>();
            foreach (int skill in new[] { 1, 2, 3 })
            {
                combat.ResetCombat(); combat.SelectDemoSkill(skill);
                motor.PlaceOnGround(combat.Mobs[0].home + Vector2.left * .8f);
                yield return new WaitForFixedUpdate(); motor.SubmitIntent(0, true, true, false);
                for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
                combat.Select(0); combat.Execute(); Assert.AreEqual(1, combat.PlayerCasts); Assert.IsTrue(combat.ActionAir);
                int frame = skill == 1 ? 3 : skill == 2 ? 7 : 6;
                swordArt.Sample(frame); Assert.GreaterOrEqual(visual.CurrentPose, 22);
                var layers = swordArt.GetComponentsInChildren<SpriteRenderer>();
                Assert.IsTrue(layers.Any(r => r.name.StartsWith("SkillPreview") && r.sortingOrder == 230 && r.sprite != null));
                if (skill == 2)
                {
                    var sweep = layers.First(r => r.name.StartsWith("SkillPreview") && r.sprite != null && r.TryGetComponent<UnityEngine.Rendering.SortingGroup>(out var group) && group.enabled);
                    Vector3 before = sweep.transform.position;
                    swordArt.transform.position += Vector3.right * .6f;
                    swordArt.Sample(frame);
                    Assert.AreEqual(before.x + .6f, sweep.transform.position.x, .001f);
                }
                Advance(combat.ActionHitDelay + .01f); Assert.Greater(combat.ResolvedHits, 0);
            }

            combat.ResetCombat(); combat.SelectDemoSkill(2);
            motor.PlaceOnGround(combat.Mobs[0].home + Vector2.left * .8f);
            yield return new WaitForFixedUpdate();
            combat.Select(0); combat.Execute(); swordArt.Sample(3);
            int shared = swordArt.Data.profiles[2].stand[3].draws.Single(d => d.role == "source-vfx-1").sprite;
            Assert.IsTrue(swordArt.GetComponentsInChildren<SpriteRenderer>().Any(r => r.name.StartsWith("SkillPreview") && r.sprite != null && r.sprite.name == swordArt.Data.sprites[shared].name));
        }

        [UnityTest, Category("Combat")]
        public IEnumerator AutoAttackApproachAndCancelWork()
        {
            var input = combat.GetComponent<BambooProbeInput>();
            combat.SelectDemoSkill(1); combat.Select(0); combat.TestDamageEnabled = true; combat.TestDamage = 1;
            input.TickAutoAttack(); Assert.AreEqual(0, combat.PlayerCasts);
            var position = motor.Position;
            input.AutoMode = BambooProbeInput.AttackMode.Stationary;
            for (int i = 0; i < 70; i++) { input.TickAutoAttack(); Advance(.02f); }
            Assert.AreEqual(3, combat.PlayerCasts); Assert.AreEqual(combat.MaxMP - 6, combat.PlayerMP);
            Assert.AreEqual(position, motor.Position); Assert.IsFalse(combat.Pending);
            input.StopAutoAttack(); Advance(1); input.TickAutoAttack(); Assert.AreEqual(3, combat.PlayerCasts);

            combat.ResetCombat(); combat.SelectDemoSkill(1); motor.PlaceOnGround(combat.Mobs[0].home + Vector2.left * 2.2f);
            combat.Select(0); input.AutoMode = BambooProbeInput.AttackMode.Stationary; input.TickAutoAttack();
            Assert.IsFalse(combat.Pending); Assert.AreEqual(0, combat.PlayerCasts);
            input.AutoMode = BambooProbeInput.AttackMode.Approach; input.TickAutoAttack();
            Assert.IsTrue(combat.Pending); Assert.AreEqual(combat.MaxMP, combat.PlayerMP);
            Advance(.82f); input.TickAutoAttack();
            Assert.AreEqual(BambooProbeInput.AttackMode.Manual, input.AutoMode); Assert.IsFalse(combat.Pending); Assert.AreEqual(0, combat.PlayerCasts);

            // Approach requires continuous ground & commits once
            ResetFixture();
            var m = combat.Mobs[0]; m.position = motor.Position + Vector2.right * 3; combat.SelectDemoSkill(1); combat.Select(0);
            var ground = Physics2D.RaycastAll(motor.Position + Vector2.up * .1f, Vector2.down, .2f).Select(h => h.collider).FirstOrDefault(c => c.GetComponent<BambooProbeSurface>() != null);
            Assert.IsNotNull(ground);
            try { ground.enabled = false; Physics2D.SyncTransforms(); combat.Execute(); Assert.IsFalse(combat.Pending); Assert.AreEqual(0, combat.PlayerCasts); Assert.AreEqual(combat.MaxMP, combat.PlayerMP); }
            finally { ground.enabled = true; Physics2D.SyncTransforms(); }

            combat.ResetCombat(); combat.enabled = true; combat.SelectDemoSkill(1); combat.TestDamageEnabled = true; combat.TestDamage = 1;
            motor.PlaceOnGround(new Vector2(m.walkX.x - .2f, m.home.y)); yield return new WaitForFixedUpdate();
            m.position = new Vector2(m.walkX.x + 3, m.home.y); m.previous = m.position; combat.Select(0); combat.Execute();
            Assert.IsTrue(combat.Pending); Assert.AreEqual(combat.MaxMP, combat.PlayerMP);
            for (int i = 0; i < 85 && combat.PlayerCasts == 0; i++) { yield return new WaitForFixedUpdate(); yield return null; }
            Assert.AreEqual(1, combat.PlayerCasts); Assert.IsFalse(combat.Pending); Assert.AreEqual(combat.MaxMP - 2, combat.PlayerMP);

            // Keyboard auto hotkey stops on execute/movement/focus-loss & directional approach
            ResetFixture(enableCombat: true);
            combat.SelectDemoSkill(1); combat.Select(0); combat.TestDamageEnabled = true; combat.TestDamage = 1;
            keyboard = InputSystem.AddDevice<Keyboard>();
            input.enabled = true; input.SendMessage("OnApplicationFocus", true);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.T)); yield return null; yield return new WaitForFixedUpdate();
            Assert.AreEqual(BambooProbeInput.AttackMode.Approach, input.AutoMode);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E)); yield return null;
            Assert.AreEqual(BambooProbeInput.AttackMode.Manual, input.AutoMode);
            input.AutoMode = BambooProbeInput.AttackMode.Approach;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftArrow, Key.T)); yield return null;
            Assert.AreEqual(BambooProbeInput.AttackMode.Manual, input.AutoMode, "Movement wins even when T is pressed in the same frame");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift, Key.T)); yield return null;
            Assert.AreEqual(BambooProbeInput.AttackMode.Stationary, input.AutoMode);
            input.SendMessage("OnApplicationFocus", false); Assert.AreEqual(BambooProbeInput.AttackMode.Manual, input.AutoMode);

            combat.ResetCombat(); combat.SetPlayerClass(1);
            motor.PlaceOnGround(combat.Mobs[0].home + Vector2.left * 2.2f, -1);
            input.SendMessage("OnApplicationFocus", true);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftArrow)); yield return null; yield return new WaitForFixedUpdate();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftArrow, Key.E)); yield return null; yield return new WaitForFixedUpdate();
            Assert.IsTrue(combat.Pending); Assert.AreEqual(0, combat.PlayerCasts); Assert.AreEqual(combat.MaxMP, combat.PlayerMP);
            for (int i = 0; i < 45 && combat.PlayerCasts == 0; i++) { yield return new WaitForFixedUpdate(); yield return null; }
            Assert.AreEqual(1, combat.PlayerCasts); Assert.AreEqual(1, motor.Facing); Assert.AreEqual(1, combat.ActionFacing);
            while (combat.PlayerActing) { yield return new WaitForFixedUpdate(); if (combat.PlayerActing) Assert.AreEqual(1, motor.Facing, "Old held direction cannot flip a running action"); }
            for (int i = 0; i < 45; i++) yield return new WaitForFixedUpdate();
            Assert.AreEqual(1, combat.PlayerCasts, "Holding E never creates another intent");
            Assert.Less(motor.Velocity.x, 0, "The still-held movement key regains control after the intent");

            combat.ResetCombat(); motor.PlaceOnGround(combat.Mobs[0].home + Vector2.left * 2.2f, -1);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftArrow)); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftArrow, Key.E)); yield return null; Assert.IsTrue(combat.Pending);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftArrow, Key.RightArrow)); yield return null; yield return new WaitForFixedUpdate();
            Assert.IsFalse(combat.Pending); Assert.AreEqual(0, combat.PlayerCasts); Assert.AreEqual(combat.MaxMP, combat.PlayerMP);
        }

        [Test]
        public void FlyingMobPatrolDiveAndDummyDeathWork()
        {
            // 1. Flying patrol changes altitude and returns cleanly without ground support
            arena.ChangeMob(3); combat.AIEnabled = true; var m = combat.Mobs[0]; Assert.IsTrue(m.IsFlying);
            Assert.Greater(m.position.y, m.home.y + .5f); motor.PlaceOnGround(new Vector2(9.5f, 2.3f));
            float min = m.position.y, max = min;
            for (int i = 0; i < 500; i++) { combat.Step(.02f); min = Mathf.Min(min, m.position.y); max = Mathf.Max(max, m.position.y); }
            Assert.Greater(max - min, .4f);
            Assert.GreaterOrEqual(min, m.home.y + .14f); Assert.LessOrEqual(max, m.home.y + .9f + 29f / 32);
            m.frozenUntil = combat.Clock + 1; var frozen = m.position; Advance(.5f); Assert.AreEqual(frozen, m.position); m.frozenUntil = 0;
            m.position = m.home + new Vector2(1, 2.5f); m.engaged = true; m.state = BambooProbeCombatSession.MobState.Return;
            for (int i = 0; i < 150 && m.engaged; i++) combat.Step(.02f);
            Assert.IsFalse(m.engaged); Assert.Less(Vector2.Distance(m.position, m.home + Vector2.up * .9f), .2f);

            // 2. Flying mobs keep patrol lanes and never recoil
            ResetFixture();
            arena.ChangeMob(3); combat.AIEnabled = true;
            motor.PlaceOnGround(new Vector2(9.5f, 2.3f));
            var group = combat.Mobs.Where(mb => mb.spawnGroup == "Regular_4").ToArray();
            for (int i = 0; i < 300; i++)
            {
                combat.Step(.02f);
                for (int j = 1; j < group.Length; j++) Assert.GreaterOrEqual(group[j].position.x - group[j - 1].position.x, .99f);
            }
            m = group[0]; var position = m.position; combat.AIEnabled = false;
            combat.HurtMob(System.Array.IndexOf(combat.Mobs, m), 1);
            Advance(.1f); Assert.AreEqual(0, m.recoilLeft); Assert.AreEqual(position, m.position);

            combat.ResetCombat(); combat.AIEnabled = true; m = combat.Mobs[0];
            Assert.IsTrue(motor.PlaceOnGround(m.home + Vector2.left * .5f));
            m.position = m.home; m.previous = m.position; m.engaged = true; m.state = BambooProbeCombatSession.MobState.Patrol;
            m.patrolTarget = m.position.x + 1; m.patrolRestUntil = combat.Clock; m.nextAttack = combat.Clock + 10; m.facing = 1;
            float before = m.position.x; Advance(.10f);
            Assert.Greater(m.position.x, before); Assert.AreEqual(1, m.facing);

            // 3. Flying mob dives, climbs, hovers, resumes lane
            ResetFixture();
            arena.ChangeMob(3); combat.AIEnabled = true;
            m = combat.Mobs[0]; m.nextAttack = combat.Clock; m.engaged = true;
            motor.PlaceOnGround(m.home + new Vector2(1.1f, .05f));
            var airborne = m.position;
            Advance(.02f); Assert.IsTrue(m.diving);
            Advance(.17f); Assert.Less(m.position.y, airborne.y - .2f); Assert.Greater(m.position.x, airborne.x + .2f);
            Advance(.15f); Assert.IsTrue(m.resolved); Assert.IsTrue(m.effectReleased);
            var bitePosition = m.position;
            Advance(.50f); Assert.IsFalse(m.diving); Assert.Greater(m.position.y, bitePosition.y + .4f);
            float lastAttack = m.actionAt; m.nextAttack = combat.Clock;
            var climbPosition = m.position;
            Advance(.35f); Assert.AreEqual(lastAttack, m.actionAt);
            Assert.AreEqual(BambooProbeCombatSession.MobState.Idle, m.state);
            Assert.AreEqual(climbPosition, m.position);

            combat.ResetCombat(); combat.AIEnabled = true;
            m = combat.Mobs[0]; m.nextAttack = combat.Clock; m.engaged = true;
            Assert.IsTrue(motor.PlaceOnGround(m.home + new Vector2(.02f, .05f)));
            Advance(.02f); Assert.IsTrue(m.diving);
            float attack = m.actionAt, ready = m.nextAttack;
            Advance(.90f); Assert.Greater(m.flightRecoveryUntil, combat.Clock);
            Advance(m.flightRecoveryUntil - combat.Clock + .05f);
            position = m.position; var facing = m.facing;
            var poses = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < 4; i++)
            {
                Advance(.04f);
                Assert.AreEqual(position, m.position); Assert.AreEqual(facing, m.facing);
                m.view.PresentCombat(m, combat.Clock, combat.Definition.mobLock);
                poses.Add(m.view.CurrentPose);
            }
            Advance(Mathf.Max(0, m.flightHoverUntil - combat.Clock) + .05f);
            Assert.Greater(poses.Count, 1); Assert.AreEqual(attack, m.actionAt); Assert.AreEqual(ready, m.nextAttack);
            Advance(.75f); Assert.Greater(Vector2.Distance(m.position, position), .05f);
            Advance(ready - combat.Clock + .02f); Assert.IsTrue(m.diving); Assert.That(m.actionAt, Is.InRange(ready, ready + .02f));

            // 4. Training dummy normal death bounce-fall & respawn without changing identity
            ResetFixture();
            var dummy = combat.Mobs.First(mb => mb.spawnGroup == "TrainingMain");
            int life = dummy.life; dummy.hp = 0; dummy.state = BambooProbeCombatSession.MobState.Dead;
            dummy.deathAt = combat.Clock; dummy.hitDirection = 1;
            dummy.view.PresentCombat(dummy, combat.Clock + .2f, .8f);
            Assert.AreEqual(BambooProbeMobPreview.DeathOffset(.2f, 1), (Vector2)dummy.view.Visual.transform.localPosition);
            dummy.view.PresentCombat(dummy, combat.Clock + 1.2f, .8f);
            Assert.IsFalse(dummy.view.Visual.enabled);
            Advance(combat.Definition.respawn + .1f);
            Assert.AreEqual(life + 1, dummy.life); Assert.AreEqual(60, dummy.hp);
            Assert.IsTrue(dummy.view.Definition.dummy); Assert.IsFalse(dummy.IsLinhBien);
        }

        [UnityTest, Category("Combat")]
        public IEnumerator GroundAndRangedMobCombatBehaviorsWork()
        {
            // 1. Weapon mobs proportions & shared impact
            foreach (int index in new[] { 5, 6, 7 })
            {
                combat.ResetCombat();
                arena.ChangeMob(index);
                var wm = combat.Mobs[0];
                Assert.AreEqual(.8f, wm.view.Definition.visualScale, .001f);
                wm.state = BambooProbeCombatSession.MobState.Attack; wm.ranged = true;
                wm.origin = wm.position; wm.aim = wm.position + new Vector2(3, .8f); wm.attackFacing = 1;
                wm.actionAt = 0; wm.resolved = false; wm.effectReleased = false;
                wm.view.PresentCombat(wm, .15f, combat.Definition.mobLock);
                var renderers = wm.view.GetComponentsInChildren<SpriteRenderer>();
                var tracer = renderers.Single(r => r.name == "Shot0");
                var impact = renderers.Single(r => r.name == "TargetEffect");
                Assert.AreEqual("EffG9-0", tracer.sprite.name); Assert.Less(tracer.bounds.size.x, .29f);
                Assert.That(tracer.transform.position.x, Is.InRange(wm.origin.x + .4f, wm.aim.x - .1f));
                Assert.IsNull(impact.sprite);
                wm.resolved = wm.effectReleased = true;
                wm.view.PresentCombat(wm, wm.stats.rangedHit, combat.Definition.mobLock);
                Assert.IsNull(tracer.sprite); Assert.IsNotNull(impact.sprite);
                Assert.AreEqual(wm.view.Definition.visualScale * .6f, impact.transform.localScale.y, .001f);
                if (index == 5) { StringAssert.EndsWith("_P11", impact.sprite.name); Assert.AreEqual(impact.sprite.rect, wm.view.Definition.poses[11].rect); }
                var rangedImpact = impact.sprite; Vector3 rangedScale = impact.transform.localScale;
                wm.ranged = false;
                wm.view.PresentCombat(wm, combat.Definition.mobHit, combat.Definition.mobLock);
                Assert.IsNull(tracer.sprite); Assert.AreSame(rangedImpact, impact.sprite); Assert.AreEqual(rangedScale, impact.transform.localScale);
            }

            // 2. Ground rusher telegraphs, makes contact & can be jumped
            foreach (int appearance in new[] { 1, 2, 4 })
            {
                ResetFixture();
                arena.ChangeMob(appearance); combat.AIEnabled = true; combat.Invulnerable = false;
                var m = combat.Mobs[0];
                motor.PlaceOnGround(m.home + new Vector2(.99f, .05f));
                m.nextAttack = combat.Clock; m.engaged = true; m.stats.accuracy = 100000;
                int hp = combat.PlayerHP;
                Advance(.10f);
                Assert.AreEqual(BambooProbeCombatSession.MobState.Attack, m.state); Assert.IsFalse(m.ranged);
                Assert.AreEqual(m.origin.x, m.position.x, .001f);
                m.view.PresentCombat(m, combat.Clock, combat.Definition.mobLock);
                Assert.AreEqual(m.view.Definition.visualScale, m.view.Visual.transform.localScale.y, .001f);
                Assert.AreEqual(Quaternion.identity, m.view.Visual.transform.localRotation);
                Assert.That(m.view.Visual.transform.localPosition.x, Is.InRange(-.061f, -.01f));
                Advance(.17f);
                Assert.Greater(m.position.x, m.origin.x + .12f); Assert.LessOrEqual(m.position.x - m.origin.x, .361f);
                Assert.AreEqual(hp, combat.PlayerHP);
                Random.InitState(6); Advance(.06f);
                Assert.IsTrue(m.effectReleased); Assert.Less(combat.PlayerHP, hp);
                var visual = combat.GetComponent<BambooProbeVisual>();
                visual.SendMessage("LateUpdate");
                var imprint = visual.transform.Find("MobContactImpact").GetComponent<SpriteRenderer>();
                Assert.IsNotNull(imprint.sprite);
                Assert.Less(Vector2.Distance(combat.PlayerHitPoint - Vector2.up * .18f, (Vector2)imprint.bounds.center), .001f);
            }

            ResetFixture(); arena.ChangeMob(1); combat.AIEnabled = true; combat.Invulnerable = false;
            var rusher = combat.Mobs[0]; motor.PlaceOnGround(rusher.home + Vector2.right * .99f + Vector2.up * .05f);
            rusher.nextAttack = combat.Clock; rusher.engaged = true;
            int playerHp = combat.PlayerHP; Advance(.23f);
            Assert.Greater(rusher.position.x, rusher.origin.x + .1f);
            motor.GetComponent<Rigidbody2D>().position += Vector2.up * 2; Physics2D.SyncTransforms();
            Advance(.12f); Assert.IsTrue(rusher.resolved); Assert.IsFalse(rusher.effectReleased); Assert.AreEqual(playerHp, combat.PlayerHP);

            // 3. Ranged projectile window & rear mob repositioning
            ResetFixture(); combat.AIEnabled = true;
            var rm = combat.Mobs[0]; rm.state = BambooProbeCombatSession.MobState.Attack;
            rm.ranged = true; rm.resolved = false; rm.actionAt = combat.Clock; rm.origin = rm.position;
            rm.flight = new BambooProbeCombatSession.HomingFlight();
            var muzzle = combat.PlayerCenter + new Vector2(3, 0);
            rm.flight.Start(muzzle, combat.PlayerCenter);
            var shot = rm.view.GetComponentsInChildren<SpriteRenderer>().Single(r => r.name == "Shot0");
            Advance(.08f); rm.view.PresentCombat(rm, combat.Clock, combat.Definition.mobLock); Assert.IsNull(shot.sprite); Assert.IsFalse(rm.resolved);
            Advance(.19f); rm.view.PresentCombat(rm, combat.Clock, combat.Definition.mobLock); Assert.IsNotNull(shot.sprite); Assert.IsFalse(rm.resolved);
            Assert.Less(Vector2.Distance(shot.transform.position, combat.PlayerCenter), .8f);
            Assert.AreEqual(combat.PlayerCenter, rm.flight.Sample(1, combat.PlayerCenter));
            rm.flight = null; Advance(.05f); Assert.IsTrue(rm.resolved);

            var pack = combat.Mobs.Where(m => m.spawnGroup == "Regular_4").ToArray();
            var front = pack[0]; var rear = pack[1];
            foreach (int side in new[] { -1, 1 })
            {
                combat.ResetCombat();
                Assert.IsTrue(motor.PlaceOnGround(new Vector2(63, front.home.y + .05f)));
                front.position = new Vector2(motor.Position.x + side * .85f, front.home.y);
                rear.position = new Vector2(motor.Position.x + side * 1.95f, rear.home.y);
                for (int i = 2; i < pack.Length; i++) pack[i].position = new Vector2(motor.Position.x - side * (i - .8f), pack[i].home.y);
                foreach (var m in pack) { m.engaged = true; m.nextAttack = combat.Clock + 10; }
                rear.nextAttack = combat.Clock; combat.AIEnabled = true; Advance(.02f);
                Assert.AreEqual(BambooProbeCombatSession.MobState.Attack, rear.state); Assert.IsTrue(rear.ranged);
                Assert.That(rear.rangedReason, Does.Contain("giữ chỗ"));
                float firedAt = rear.actionAt, readyAt = rear.nextAttack, shotX = rear.origin.x;
                Advance(combat.Definition.mobLock - .04f); Assert.IsTrue(rear.resolved); Assert.AreEqual(shotX, rear.position.x, .001f);
                Advance(.38f); Assert.That(side * (rear.position.x - shotX), Is.InRange(.2f, .46f));
                Advance(.30f); Assert.That(side * (rear.position.x - shotX), Is.InRange(.2f, .46f));
                Assert.AreEqual(firedAt, rear.actionAt); Assert.AreEqual(readyAt, rear.nextAttack);
                Advance(readyAt - combat.Clock + .02f); Assert.IsTrue(rear.ranged);
                Assert.That(rear.actionAt, Is.InRange(readyAt, readyAt + .02f)); Assert.That(side * (rear.origin.x - shotX), Is.InRange(.2f, .46f));
                firedAt = rear.actionAt; readyAt = rear.nextAttack;
                Advance(combat.Definition.mobLock + .10f);
                combat.HurtMob(System.Array.IndexOf(combat.Mobs, front), front.hp, recoil: false);
                Advance(.80f); Assert.Less(Mathf.Abs(rear.position.x - motor.Position.x), rear.stats.melee); Assert.AreEqual(firedAt, rear.actionAt);
                Advance(readyAt - combat.Clock + .02f); Assert.IsFalse(rear.ranged); Assert.That(rear.actionAt, Is.InRange(readyAt, readyAt + .02f));

                combat.ResetCombat(); combat.AIEnabled = false;
                Assert.IsTrue(motor.PlaceOnGround(new Vector2(63, front.home.y + .05f)));
                front.position = new Vector2(motor.Position.x + side * .09f, front.home.y);
                rear.position = new Vector2(motor.Position.x + side * 1.25f, rear.home.y);
                for (int i = 2; i < pack.Length; i++) pack[i].position = new Vector2(motor.Position.x - side * i, pack[i].home.y);
                foreach (var m in pack) { m.engaged = true; m.nextAttack = combat.Clock + 10; }
                rear.origin = rear.position; rear.attackFacing = -side; rear.ranged = rear.resolved = true;
                float ready = rear.nextAttack = combat.Clock + .6f;
                combat.AIEnabled = true; Advance(.01f);
                Assert.That(rear.groundApproachX, Is.EqualTo(motor.Position.x + side * 1.19f).Within(.001f));
                Advance(.12f); Assert.LessOrEqual(Mathf.Abs(rear.position.x - motor.Position.x), rear.stats.melee); Assert.AreEqual(ready, rear.nextAttack);
                Advance(ready - combat.Clock + .02f); Assert.AreEqual(BambooProbeCombatSession.MobState.Attack, rear.state); Assert.IsFalse(rear.ranged);
                combat.AIEnabled = false;
            }

            // 4. Far ranged leash, rooftop counter-fire, running hit-flash, KeepTargetInPack + light jump
            ResetFixture();
            Assert.GreaterOrEqual(combat.Definition.leash, 12f);
            Assert.GreaterOrEqual(combat.Definition.bandit.ranged, 6.0f);
            Assert.GreaterOrEqual(combat.Definition.wolf.ranged, 6.0f);
            Assert.Greater(BambooProbeCombatSession.SplashReach(2), BambooProbeCombatSession.Skills[2].range + 3.3f);

            arena.ChangeMob(5);
            var farM = combat.Mobs[0]; combat.AIEnabled = true;
            farM.state = BambooProbeCombatSession.MobState.Attack; farM.ranged = true; farM.resolved = true; farM.effectReleased = true;
            farM.actionAt = combat.Clock; farM.rangedHitAt = 0.72f;
            float duration = combat.MobActionDuration(farM);
            Assert.GreaterOrEqual(duration, farM.rangedHitAt + 0.35f);
            var fx = farM.view.GetComponentsInChildren<SpriteRenderer>(true).First(r => r.name == "TargetEffect");
            Advance(0.75f); farM.view.PresentCombat(farM, combat.Clock, duration);
            Assert.IsNotNull(fx.sprite);

            combat.ResetCombat(); combat.AIEnabled = true;
            var roof = combat.Mobs.First(mb => mb.home.y >= 5.5f && mb.hp > 0);
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(roof.home.x + 2.0f, 2.3f)));
            roof.nextAttack = combat.Clock; roof.engaged = true; roof.passiveOnly = false; Advance(0.04f);
            Assert.AreEqual(BambooProbeCombatSession.MobState.Attack, roof.state); Assert.IsTrue(roof.ranged);

            combat.ResetCombat(); combat.AIEnabled = true;
            var chaser = combat.Mobs[0]; chaser.position = chaser.home + Vector2.right * 1.0f; chaser.previous = chaser.position;
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(chaser.home.x + 5.2f, chaser.home.y + 0.05f)));
            chaser.engaged = true; chaser.passiveOnly = true; Advance(0.04f);
            Assert.AreEqual(BambooProbeCombatSession.MobState.Return, chaser.state);
            chaser.state = BambooProbeCombatSession.MobState.Idle; chaser.position = chaser.home; chaser.engaged = true; chaser.passiveOnly = false;
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(chaser.home.x + 9.0f, chaser.home.y + 0.05f))); Advance(0.04f);
            Assert.AreNotEqual(BambooProbeCombatSession.MobState.Return, chaser.state);

            var playerVis = motor.GetComponent<BambooProbeVisual>();
            motor.SetMove(1f); yield return new WaitForFixedUpdate();
            typeof(BambooProbeCombatSession).GetProperty("PlayerHitAt", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)?.SetValue(combat, combat.Clock);
            yield return null;
            Assert.AreEqual("Run", playerVis.Phase); Assert.AreNotEqual(21, playerVis.CurrentPose);
            motor.SetMove(0f);

            Assert.IsTrue(combat.KeepTargetInPack, "KeepTargetInPack must default to true.");
            combat.ResetCombat();
            var jumpTarget = combat.Mobs[0];
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(jumpTarget.home.x + 2.1f, jumpTarget.home.y + 0.05f)));
            combat.Select(0, BambooProbeCombatSession.FocusMode.Auto);
            motor.SubmitIntent(0f, true, true, false);
            for (int tick = 0; tick < 8; tick++) { yield return new WaitForFixedUpdate(); motor.SubmitIntent(0f, false, true, false); }
            motor.SubmitIntent(0f, false, false, true); yield return new WaitForFixedUpdate();
            Assert.IsFalse(motor.Grounded); Assert.AreEqual(0, combat.Focus, "Light jump must not lose auto-target focus.");
            motor.ClearInput();
        }

        [UnityTest, Category("Water")]
        public IEnumerator BothShallowChannelsHaveRealBedsAndOnlySlowAtWaterLevel()
        {
            var dev = arena.GetComponent<BambooProbeDebugTools>(); dev.TeleportToCheckpoint(10); yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            Assert.AreEqual(.75f, motor.Position.y, .02f); motor.SetMove(1); for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate(); float waterSpeed = motor.Velocity.x;
            dev.TeleportToCheckpoint(11); yield return new WaitForFixedUpdate(); motor.SetMove(1); for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
            Assert.AreEqual(3.75f, motor.Position.y, .02f); Assert.Greater(motor.Velocity.x, waterSpeed * 1.7f);
            Assert.AreEqual(1, combat.Mobs.Count(m => m.view.Definition.boss)); Assert.IsTrue(combat.Mobs.Single(m => m.view.Definition.boss).home.x > 109);
            var river = GameObject.Find("RiverShallow").GetComponent<BoxCollider2D>();
            Assert.AreEqual(2f, GameObject.Find("MapRoot_CombatArena/ShallowWater").GetComponent<Tilemap>().animationFrameRate);
            Assert.IsTrue(river.isTrigger); Assert.AreEqual(7f / 16, river.bounds.size.y, .001f);
            Assert.IsFalse(combat.Mobs.Any(m => m.home.y < river.bounds.max.y && m.walkX.x < river.bounds.max.x && m.walkX.y > river.bounds.min.x));
            dev.TeleportToCheckpoint(14); yield return new WaitForFixedUpdate();
            Assert.IsTrue(motor.Grounded); Assert.AreEqual(2.25f, motor.Position.y, .03f);
            motor.SetMove(-1); for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
            Assert.AreEqual(-waterSpeed, motor.Velocity.x, .03f);
            motor.SubmitIntent(0, true, false, false);
            float apex = motor.Position.y;
            for (int i = 0; i < 70; i++) { yield return new WaitForFixedUpdate(); apex = Mathf.Max(apex, motor.Position.y); }
            Assert.AreEqual(1, motor.JumpCount);
            Assert.Greater(apex, 3.75f, "A jump from the channel clears its overhead bridge");
            Assert.IsTrue(motor.Grounded); Assert.AreEqual(3.75f, motor.Position.y, .03f, "Jump back onto the bridge from the shallow bed");
        }

        [UnityTest]
        public IEnumerator ArenaGeometryDecksRoofsAndCheckpointsWork()
        {
            // 1. Hanging decks three-step route & Down does not drop through
            var timber = GameObject.Find("VillageWoodHouse").GetComponent<Tilemap>();
            var deck = GameObject.Find("BridgeDeck").GetComponent<Tilemap>();
            var rope = timber.GetTile(new Vector3Int(129, 7, 0));
            Assert.IsNotNull(rope); Assert.AreSame(rope, timber.GetTile(new Vector3Int(129, 24, 0)));
            Assert.IsNull(deck.GetTile(new Vector3Int(129, 13, 0)));
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(103.5f, 3.05f))); yield return new WaitForFixedUpdate();
            foreach (float top in new[] { 5.25f, 6.75f, 8.25f })
            {
                motor.SubmitIntent(0, true, top == 5.25f, false);
                for (int i = 0; i < 90; i++) { yield return new WaitForFixedUpdate(); if (motor.Grounded && Mathf.Abs(motor.Position.y - top) < .03f) break; }
                Assert.IsTrue(motor.Grounded); Assert.AreEqual(top, motor.Position.y, .03f);
                motor.SubmitIntent(0, false, false, true); yield return new WaitForFixedUpdate();
            }
            keyboard = InputSystem.AddDevice<Keyboard>();
            var input = arena.GetComponent<BambooProbeInput>(); input.enabled = true; input.SendMessage("OnApplicationFocus", true);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.DownArrow)); yield return null;
            for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(motor.Grounded); Assert.AreEqual(8.25f, motor.Position.y, .03f);

            // 2. Bow shoots up/down across one-way roof while solid wall blocks
            ResetFixture();
            var lower = combat.Mobs.First(m => m.spawnGroup == "Regular_2");
            var upper = combat.Mobs.First(m => m.spawnGroup == "Roof");
            foreach (int skill in new[] { 4, 5, 6 })
                foreach (bool upward in new[] { true, false })
                {
                    combat.ResetCombat(); combat.SelectDemoSkill(skill); var target = upward ? upper : lower;
                    Assert.IsTrue(motor.PlaceOnGround(new Vector2(target.home.x, upward ? 2.3f : 7.55f))); yield return new WaitForFixedUpdate();
                    Assert.AreEqual("", combat.SkillTargetBlock(System.Array.IndexOf(combat.Mobs, target), skill));
                    combat.Select(System.Array.IndexOf(combat.Mobs, target)); combat.Execute();
                    Assert.AreEqual(1, combat.PlayerCasts); Advance(combat.ActionHitDelay + .01f); Assert.Greater(combat.ResolvedHits, 0);
                }
            combat.ResetCombat(); combat.SelectDemoSkill(6); motor.PlaceOnGround(new Vector2(lower.home.x, 2.3f));
            lower.position = motor.Position + Vector2.right * 2;
            var wall = new GameObject("BowSightSolidWall");
            try
            {
                wall.transform.position = motor.Position + new Vector2(1, 1);
                wall.AddComponent<BoxCollider2D>().size = new Vector2(.2f, 3);
                wall.AddComponent<BambooProbeSurface>();
                Physics2D.SyncTransforms();
                int target = System.Array.IndexOf(combat.Mobs, lower);
                Assert.AreEqual("Vật cản", combat.SkillTargetBlock(target, 6));
                combat.Select(target); combat.Execute(); Assert.AreEqual(0, combat.PlayerCasts);
            }
            finally { Object.DestroyImmediate(wall); Physics2D.SyncTransforms(); }

            // 3. All 15 checkpoints, walk regions & bridge have real support
            ResetFixture();
            var dev = arena.GetComponent<BambooProbeDebugTools>();
            for (int i = 0; i < 15; i++)
            {
                dev.TeleportToCheckpoint(i); yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
                Assert.IsTrue(motor.Grounded, "Checkpoint " + i);
            }
            foreach (var m in combat.Mobs)
                for (float x = m.walkX.x; x <= m.walkX.y; x += .25f)
                    Assert.IsTrue(Physics2D.RaycastAll(new Vector2(x, m.home.y + .1f), Vector2.down, .2f)
                        .Any(h => h.collider.GetComponent<BambooProbeSurface>() != null && h.normal.y > .5f && Mathf.Abs(h.point.y - m.home.y) < .02f), m.spawnGroup + " support at " + x);

            Assert.IsTrue(motor.PlaceOnGround(new Vector2(77, 3.8f))); yield return new WaitForFixedUpdate(); motor.SetMove(1);
            for (int i = 0; i < 180 && motor.Position.x < 95.5f; i++)
            { yield return new WaitForFixedUpdate(); Assert.AreEqual(3.75f, motor.Position.y, .025f, "No gap or height mismatch along the bridge"); }
            Assert.GreaterOrEqual(motor.Position.x, 95.5f); motor.SetMove(-1);
            for (int i = 0; i < 180 && motor.Position.x > 77; i++)
            { yield return new WaitForFixedUpdate(); Assert.AreEqual(3.75f, motor.Position.y, .025f); }
            Assert.LessOrEqual(motor.Position.x, 77); motor.SetMove(0);
        }
    }
}
#endif
