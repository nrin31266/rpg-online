#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Presentation;
using HuyenLo.Probes.Simulation;
using HuyenLo.Probes.UI;
using NUnit.Framework;
using TMPro;
using Unity.Cinemachine;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace HuyenLo.ProbeTests
{
    public sealed class GameplayTemplateSystemsTests
    {
        private BambooProbeArena arena;
        private BambooProbeCombatSession combat;
        private BambooProbeMotor motor;
        private ArenaEconomySession economy;
        private ArenaUiRouter uiRouter;
        private InputSettings.EditorInputBehaviorInPlayMode prevEditorInput;
        private InputSettings.BackgroundBehavior prevBackgroundBehavior;
        private bool prevRunInBackground;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            prevEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            prevBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            prevRunInBackground = Application.runInBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.runInBackground = true;

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Gameplay/Scenes/CombatArena.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            arena = Object.FindAnyObjectByType<BambooProbeArena>();
            combat = arena.GetComponent<BambooProbeCombatSession>();
            motor = arena.GetComponent<BambooProbeMotor>();
            economy = arena.GetComponent<ArenaEconomySession>();
            uiRouter = Object.FindAnyObjectByType<ArenaUiRouter>();

            Assert.IsNotNull(economy, "Player must have ArenaEconomySession");
            Assert.IsNotNull(uiRouter, "Scene must contain ArenaUiRouter");
        }

        [TearDown]
        public void TearDown()
        {
            InputSystem.settings.editorInputBehaviorInPlayMode = prevEditorInput;
            InputSystem.settings.backgroundBehavior = prevBackgroundBehavior;
            Application.runInBackground = prevRunInBackground;
        }

        [UnityTest]
        public IEnumerator DemoAudioRoutesOfflineAndOnlineClipsAndLimitsOverlaps()
        {
            var bank = Object.FindAnyObjectByType<ArenaAudioPresenter>();
            var host = new GameObject("OnlineAudioTest");
            float previousVolume = AudioListener.volume;
            try
            {
                AudioListener.volume = 1f;
                bank.PlayCue(ArenaAudioCue.SwordSwing1);
                Assert.IsTrue(bank.GetComponents<AudioSource>().Any(v => v.clip && v.clip.name == "Sword"));

                var online = host.AddComponent<ArenaAudioPresenter>();
                online.UseOnlineBank(bank);
                online.UseOnlineBank(bank);
                var voices = host.GetComponents<AudioSource>();
                Assert.AreEqual(5, voices.Length);
                online.MasterVolume = .4f;
                void Check(ArenaAudioCue cue, string expected)
                {
                    online.PlayCue(cue);
                    var source = voices.Single(v => v.clip && v.clip.name == expected);
                    Assert.AreEqual(.4f * .75f, source.volume, .001f);
                    Assert.IsFalse(source.playOnAwake || source.loop);
                    Assert.AreEqual(1, source.clip.channels);
                    Assert.Greater(source.clip.samples, 0);
                }

                Check(ArenaAudioCue.Jump, "Jump");
                Check(ArenaAudioCue.Land, "Land");
                Check(ArenaAudioCue.Splash, "Splash");
                Check(ArenaAudioCue.BowShot1, "Bow");
                Check(ArenaAudioCue.BowShot2, "BowVolley");
                Check(ArenaAudioCue.BowShot3, "BowIce");
                Check(ArenaAudioCue.SwordSwing1, "Sword");
                Check(ArenaAudioCue.SwordSwing2, "SwordFlame");
                Check(ArenaAudioCue.SwordSwing3, "SwordWave");
                Check(ArenaAudioCue.HitImpact, "Strike");
                Check(ArenaAudioCue.PlayerHurt, "Hurt");
                Check(ArenaAudioCue.PickupLoot, "Loot");
                Check(ArenaAudioCue.HealPotion, "Potion");
                Check(ArenaAudioCue.QuestComplete, "Progress");
                bank.PlayLevelUp();
                Assert.True(bank.GetComponents<AudioSource>().Any(v => v.clip && v.clip.name == "LevelUp"));
                online.PlayLevelUp();
                online.PlayPickupLoot();
                online.PlayCue(ArenaAudioCue.HitImpact);
                CollectionAssert.AreEquivalent(new[] { "Splash", "SwordWave", "Hurt", "Potion", "Progress" },
                    voices.Select(v => v.clip.name));
                Check(ArenaAudioCue.DuelStart, "DuelStart");
                Check(ArenaAudioCue.DuelEnd, "DuelEnd");
                online.MasterVolume = 0f;
                online.PlayCue(ArenaAudioCue.BowShot1);
                Assert.IsTrue(voices.All(v => v.volume == 0f && v.clip.name != "Bow"));
            }
            finally
            {
                AudioListener.volume = previousVolume;
                Object.Destroy(host);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator OnlineWorldUsesEveryQuestPropAndSharedToastQueue()
        {
            var world = Object.FindAnyObjectByType<WorldInteractableSession>(FindObjectsInactive.Include);
            var props = world.Anchors.Where(a => a.kind != WorldInteractableKind.SafeAnchor &&
                a.kind != WorldInteractableKind.EdgeExit).ToArray();
            CollectionAssert.AreEquivalent(new[] { "HV_Q2_SupplyRack", "SealPlacement_1", "SealPlacement_2", "SealPlacement_3" },
                props.Select(a => a.id));
            var root = new GameObject("ClientViews", typeof(RectTransform));
            using var art = Object.FindAnyObjectByType<InteractablePresenter>(FindObjectsInactive.Include).CaptureQuestArt();
            try
            {
                foreach (var anchor in props)
                {
                    var prop = art.Create(root.transform, anchor.id, anchor.anchor.position);
                    Assert.True(prop.body && prop.body.sprite && prop.beacon.sprite);
                    Assert.AreEqual(anchor.id.StartsWith("Seal") ? 2.15f : 1, prop.body.bounds.size.y, .01f);
                    Assert.Less(prop.beacon.sortingOrder, PlayerVisualCore.NetworkMobOrder);
                }
                var banner = ArenaToastFeed.CreateBanner(root.transform, uiRouter.Theme, out var label);
                var feed = new ArenaToastFeed(banner.gameObject, label, uiRouter.Theme);
                feed.ShowToast(false, "Túi đầy!");
                feed.ShowToast(true, "Nhặt Vải Bọc Chuôi");
                feed.ShowToast(true, "Nhặt Nấm Sương");
                feed.ShowToast(true, "Đã hoàn thành nhiệm vụ", ToastCategory.Quest);
                Assert.AreEqual("Túi đầy!", feed.ActiveToastText);
                Assert.AreEqual(2, feed.QueuedToastCount);
                StringAssert.Contains("Nấm Sương", feed.PeekQueuedToastText(0));
                Assert.False(banner.GetComponent<CanvasGroup>().blocksRaycasts);
                Assert.Greater(banner.transform.Find("ToastBacking").GetComponent<Image>().color.a, .9f);
                yield return null;
            }
            finally { Object.Destroy(root); }
        }

        [UnityTest]
        public IEnumerator OnlineMobBarsAndSkillLayersAreOrderedAroundBothPlayers()
        {
            var root = new GameObject("OnlineOverlap", typeof(RectTransform));
            try
            {
                var visual = combat.GetComponent<BambooProbeVisual>();
                var skills = combat.GetComponent<BambooProbeSkillPreview>();
                var material = visual.GetComponentInChildren<SpriteRenderer>().sharedMaterial;
                var def = arena.Roster.First(d => d && d.id == "arena-178");
                var view = BambooProbeMobPreview.CreateNetworkView(root.transform, def, combat.Definition, material);
                var mob = new BambooProbeCombatSession.Mob { view = view, hp = 5, facing = 1, level = 9,
                    deathAt = -100, hitAt = -100, stats = BambooProbeCombatSession.BuildMobStats(def, 9, false, combat.Definition) };
                var actor = root.AddComponent<PlayerActorRig>();
                void Dress(bool local) => actor.Configure(visual.Appearances, skills, material, 0, 0, false, true, local);
                Dress(false);
                var player = actor.FigureTransform.GetComponent<SortingGroup>();
                int peer = player.sortingOrder;
                Assert.Less(view.transform.Find("Body").GetComponent<SpriteRenderer>().sortingOrder, peer);
                Assert.Less(view.transform.Find("LinhBodyAura").GetComponent<SpriteRenderer>().sortingOrder, peer);
                Dress(true);
                Assert.Greater(player.sortingOrder, peer);
                var effects = view.transform.Find("CombatEffects").GetComponent<SortingGroup>();
                Assert.True(effects.sortAtRoot);
                Assert.Greater(effects.sortingOrder, player.sortingOrder);
                var hit = effects.transform.Find("SwordHitImpact").GetComponent<SpriteRenderer>();
                bool seenFront = false, seenBack = false;
                for (int i = 0; i < 7; ++i)
                {
                    var clip = skills.ImpactClip(i);
                    if (i == 5) Assert.IsNotEmpty(clip);
                    if (clip.Length > 0)
                    {
                        view.ShowSkillImpact(clip);
                        view.PresentCombat(mob, 1, .5f);
                        Assert.AreSame(clip[0], hit.sprite);
                    }
                    var onPlayer = clip.Length > 0 ? clip : combat.Definition.swordImpact;
                    Assert.IsNotEmpty(onPlayer);
                    actor.NetworkHit(1, onPlayer);
                    var victim = actor.transform.Find("VictimImpact").GetComponent<SpriteRenderer>();
                    Assert.AreSame(onPlayer[0], victim.sprite);
                    Assert.Greater(victim.sortingOrder, player.sortingOrder);
                    actor.PlaySkill(i, 1, Vector2.zero, Vector2.right, .3f, .6f, 1);
                    for (int tick = 0; tick < 30; tick++)
                    {
                        actor.PresentNetwork(1 + tick * .025f, 1, false, false, 0, false, 0);
                        if (tick == 0) Assert.AreSame(onPlayer[0], victim.sprite);
                        foreach (var layer in actor.FigureTransform.GetComponentsInChildren<SortingGroup>())
                        {
                            if (layer == player || !layer.enabled || !layer.GetComponent<SpriteRenderer>().sprite) continue;
                            Assert.True(layer.sortAtRoot);
                            seenFront |= layer.sortingOrder > player.sortingOrder;
                            seenBack |= layer.sortingOrder < peer;
                        }
                    }
                }
                actor.PresentNetwork(10, 1, false, false, 0, false, 0);
                Assert.IsNull(actor.transform.Find("VictimImpact").GetComponent<SpriteRenderer>().sprite);
                Assert.True(seenFront && seenBack, $"Front {seenFront}, back {seenBack}");
                var cam = root.AddComponent<Camera>();
                cam.enabled = false;
                cam.orthographic = true;
                cam.orthographicSize = 5;
                cam.transform.position = Vector3.back * 10;
                view.transform.position = Vector3.zero;
                var theme = uiRouter.Theme;
                var bar = ArenaWorldHudOverlay.CreateMobEntry(root.transform, theme);
                bool Draw() => ArenaWorldHudOverlay.PresentMobBar(bar, mob, 20, cam, new Vector2(960,540), theme, "", "", out _, out _);
                Assert.True(Draw());
                Assert.AreEqual(.25f, bar.hpFill.fillAmount);
                var fire = bar.hpFill.sprite;
                mob.element = BambooProbeCombatSession.MobElement.Ice;
                Assert.True(Draw());
                Assert.True(fire && bar.hpFill.sprite);
                Assert.AreNotSame(fire, bar.hpFill.sprite);
                mob.hp = 0;
                Assert.False(Draw());
                Assert.False(bar.root.gameObject.activeSelf);
                yield return null;
            }
            finally { Object.Destroy(root); }
        }

        [UnityTest]
        public IEnumerator OnlineHitRecoversAndDeathOverridesHit()
        {
            var actor = new GameObject("NetworkRig").AddComponent<PlayerActorRig>();
            try
            {
                var visual = combat.GetComponent<BambooProbeVisual>();
                actor.Configure(visual.Appearances, combat.GetComponent<BambooProbeSkillPreview>(),
                    visual.GetComponentInChildren<SpriteRenderer>().sharedMaterial, 0, 0, false);
                void Show(float time, bool dead = false) => actor.PresentNetwork(time, 1, false, dead, 0, false, 0);
                Show(1);
                var idle = actor.BodyRenderer.sprite;
                actor.NetworkHit(1);
                Show(1);
                Assert.Less(actor.BodyRenderer.color.g, .7f);
                Assert.AreNotSame(idle, actor.BodyRenderer.sprite);
                Show(1.2f);
                Assert.AreEqual(Color.white, actor.BodyRenderer.color);
                actor.NetworkHit(2);
                Show(2, true);
                Assert.AreEqual(Color.white, actor.BodyRenderer.color);
                yield return null;
            }
            finally { Object.Destroy(actor.gameObject); }
        }

        [UnityTest]
        public IEnumerator OnlineAmbienceFadesBetweenSafeMapsAndStopsInCombat()
        {
            var host = new GameObject("Ambience");
            try
            {
                var bank = Object.FindAnyObjectByType<ArenaAudioPresenter>();
                var online = host.AddComponent<ArenaAudioPresenter>();
                online.UseOnlineBank(bank);
                online.SetZone(ArenaMockZoneManager.VanKheZoneId);
                yield return null;
                var loop = host.GetComponents<AudioSource>().Single(v => v.loop && v.clip);
                Assert.AreEqual("VanKhe", loop.clip.name);
                online.SetZone(ArenaMockZoneManager.ThanhTrucVienZoneId);
                yield return new WaitForSecondsRealtime(.6f);
                Assert.AreEqual("ThanhTruc", loop.clip.name);
                Assert.Greater(loop.volume, 0);
                online.AmbientVolume = 0;
                Assert.AreEqual(0, loop.volume);
                online.SetZone("combat");
                yield return new WaitForSecondsRealtime(.55f);
                Assert.IsNull(loop.clip);
            }
            finally { Object.Destroy(host); }
        }

        [UnityTest]
        public IEnumerator OnlineFeedbackReusesAuthoredFramesWithoutCloningGameplay()
        {
            var source = Object.FindAnyObjectByType<ArenaFeedbackFxPresenter>();
            var bank = Object.FindAnyObjectByType<ArenaAudioPresenter>();
            var host = new GameObject("FeedbackTest");
            var template = source.CreateTemplate(host.transform);
            Assert.False(template.gameObject.activeSelf);
            var fx = Object.Instantiate(template, host.transform, false);
            fx.gameObject.SetActive(true);
            Assert.IsNull(host.GetComponentInChildren<BambooProbeCombatSession>(true));
            Assert.IsNull(host.GetComponentInChildren<ArenaEconomySession>(true));
            fx.PlayLevelUp(motor.transform.position, motor.transform);
            fx.PlayHeal(motor.transform.position, motor.transform);
            fx.PlayMp(motor.transform.position, motor.transform);
            fx.PlayQuestSparkle(motor.transform.position, motor.transform);
            var cues = host.AddComponent<ArenaAudioPresenter>();
            cues.UseOnlineBank(bank);
            cues.ObserveStep(motor, true, false, .02f);
            cues.ObserveStep(motor, false, true, .02f);
            cues.PlayCue(ArenaAudioPresenter.ResolveAttackCue(1, 3));
            cues.PlayCue(ArenaAudioPresenter.ResolveAttackCue(2, 5));
            yield return null;
            Assert.AreEqual(4, fx.ActiveCount);
            CollectionAssert.AreEqual(new[] { ArenaAudioCue.Jump, ArenaAudioCue.Land,
                ArenaAudioCue.SwordSwing3, ArenaAudioCue.BowShot2 }, cues.CueHistory);
            Object.Destroy(host);
            yield return null;
            Assert.True(source && bank);
            Assert.False(fx || cues);
        }

        [UnityTest]
        public IEnumerator OnlineLootUsesWorldSpriteLandsAndTracksTheActualPicker()
        {
            var zone = new GameObject("TestZone");
            var picker = new GameObject("RemotePicker");
            var presenter = GroundLootPresenter.CreateOnline(zone.transform, economy.Catalog);
            try
            {
                var feet = new Vector2(3, 4);
                string item = "mat_huyen_tinh_thach";
                presenter.ShowOnline(1, item, 2, feet, feet + Vector2.up * .65f);
                Assert.True(presenter.TryGetVisualPosition(1, out var start));
                Assert.AreEqual(4.65f, start.y, .001f);
                var sprites = presenter.GetComponentsInChildren<SpriteRenderer>();
                Assert.AreSame(economy.Catalog.Get(item).icon, sprites.Single(s => s.name == "Icon").sprite);
                Assert.AreEqual(.72f, sprites.Single(s => s.name == "Aura").color.g, .01f);
                yield return new WaitForSeconds(.6f);
                Assert.True(presenter.TryGetVisualPosition(1, out var rest));
                Assert.That(rest.y, Is.InRange(4.18f, 4.26f));
                picker.transform.position = feet;
                presenter.RemoveOnline(1, picker.transform);
                picker.transform.position += Vector3.right * 5;
                yield return new WaitForSeconds(.17f);
                Assert.True(presenter.TryGetVisualPosition(1, out var flight));
                Assert.Greater(flight.x, 3.1f);
                yield return new WaitForSeconds(.28f);
                Assert.AreEqual(0, presenter.ActiveVisualCount);
                presenter.ShowOnline(2, item, 0, feet, feet);
                presenter.RemoveOnline(2, null);
                Assert.False(presenter.TryGetVisualPosition(2, out _));
                Assert.AreEqual(3, GroundLootSession.DropX(3, null, () => 1));
                Assert.AreEqual(5.05f, GroundLootSession.DropX(3, 2.05f, () => 1), .001f);
            }
            finally { Object.Destroy(zone); Object.Destroy(picker); }
        }

        [UnityTest]
        public IEnumerator GroundLootPickupBagFullExpManualAndToastCoalescingWork()
        {
            var loot = Object.FindAnyObjectByType<GroundLootSession>();
            var lootPresenter = Object.FindAnyObjectByType<GroundLootPresenter>();
            var audio = Object.FindAnyObjectByType<ArenaAudioPresenter>();
            var zoneMgr = Object.FindAnyObjectByType<ArenaMockZoneManager>();
            Assert.IsNotNull(loot);
            Assert.IsNotNull(lootPresenter);
            Assert.IsNotNull(audio);
            Assert.IsNotNull(zoneMgr);

            Assert.IsTrue(zoneMgr.SwitchZone(ArenaMockZoneManager.SuongHoaZoneId, new Vector2(4.8f, 4.55f)));
            yield return new WaitForFixedUpdate();
            yield return null;

            economy.DevApplyPresetProfile(DevProfileId.FreshLv20);
            combat.ClearFocus();
            uiRouter.ClearNpcFocus();

            // Spawn both test drops together -> verify unlanded rejection immediately, wait once for landing
            var drop = loot.SpawnDebugDrop(motor.Position, "mat_huyen_tinh_thach", 1, goldAmount: 0, rarityIndex: 1);
            var goldDrop = loot.SpawnDebugDrop(motor.Position + Vector2.right * 0.4f, null, 1, goldAmount: 250);
            Assert.IsNotNull(drop);
            Assert.IsNotNull(goldDrop);
            Assert.IsFalse(loot.IsDropLanded(goldDrop));
            Assert.IsFalse(loot.TryPickup(goldDrop.DropId, out _), "Unlanded drop must wait until it lands on ground");
            yield return new WaitForSeconds(0.50f);
            Assert.GreaterOrEqual(lootPresenter.ActiveVisualCount, 2);
            Assert.IsTrue(loot.IsDropLanded(goldDrop));

            Assert.IsTrue(lootPresenter.TryGetVisualPosition(drop.DropId, out Vector3 dropPosA));
            yield return new WaitForSeconds(0.15f);
            Assert.IsTrue(lootPresenter.TryGetVisualPosition(drop.DropId, out Vector3 dropPosB));
            Assert.LessOrEqual(Mathf.Abs(dropPosA.y - dropPosB.y), 0.08f, "Resting ground drop must stay anchored near floor");

            Assert.IsTrue(drop.DropId == uiRouter.FocusedDropId || goldDrop.DropId == uiRouter.FocusedDropId,
                "Nearby ground drop must acquire unified focus when no Mob/NPC owns focus");
            var targetFrame = uiRouter.HudView.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "TargetFrame");
            Assert.IsNotNull(targetFrame);
            Assert.IsTrue(targetFrame.gameObject.activeInHierarchy);
            Assert.IsTrue(targetFrame.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text.Contains("[E] Nhặt")));

            // NSO categorized bottom toast queue coalesces same-category bursts with ", " & replaces stale Zone banners
            uiRouter.ClearToastQueue();
            uiRouter.ShowToast(true, "Thông báo mở đầu", ToastCategory.System);
            uiRouter.ShowToast(true, "Nhặt +1 Đá Cường Hóa");
            uiRouter.ShowToast(true, "Nhặt +250 Vàng");
            uiRouter.ShowToast(true, "Nhặt +1 Bình Máu");
            Assert.AreEqual(1, uiRouter.QueuedToastCount, "Same-category Loot bursts must coalesce into 1 queued banner");
            Assert.AreEqual("Nhặt +1 Đá Cường Hóa, +250 Vàng, +1 Bình Máu", uiRouter.PeekQueuedToastText(0));

            uiRouter.ShowToast(true, "Hoàn thành nhiệm vụ Q1");
            Assert.AreEqual(2, uiRouter.QueuedToastCount, "Different toast category (Quest) stays in a separate queue item");

            uiRouter.ShowToast(true, "Đã tới: Vân Khê Thôn");
            uiRouter.ShowToast(true, "Đã tới: Sương Hoa Nguyên");
            Assert.AreEqual(3, uiRouter.QueuedToastCount, "Queued Zone toast must replace stale queued Zone instead of appending");
            Assert.AreEqual("Đã tới: Sương Hoa Nguyên", uiRouter.PeekQueuedToastText(2));
            uiRouter.ClearToastQueue();

            // Bag full keeps drops on ground
            Assert.IsTrue(economy.DevGrantItem("ring_1_thanh_phong", "60").ok);
            Assert.AreEqual(60, economy.Bag.UsedSlots);
            Assert.IsFalse(loot.TryPickupNearest(out _));
            Assert.AreEqual(2, loot.Container.Count);

            // Free a slot, pick up both + test auto-stack merge
            Assert.IsTrue(economy.TryDiscardBagSlot(0, false, out _).ok);
            long goldBefore = economy.Gold;
            Assert.IsTrue(loot.TryPickup(goldDrop.DropId, out _));
            Assert.IsTrue(loot.TryPickup(drop.DropId, out _));
            Assert.AreEqual(0, loot.Container.Count);
            Assert.GreaterOrEqual(economy.Bag.CountTemplate("mat_huyen_tinh_thach"), 1);
            Assert.AreEqual(goldBefore + 250, economy.Gold);
            Assert.AreEqual(ArenaAudioCue.PickupLoot, audio.LastPlayedCue);

            int usedBeforeAutoStack = economy.Bag.UsedSlots;
            int stonesBefore = economy.Bag.CountTemplate("mat_huyen_tinh_thach");
            var mergeDrop = loot.SpawnDebugDrop(motor.Position, "mat_huyen_tinh_thach", 2, goldAmount: 0, rarityIndex: 1);
            Assert.IsNotNull(mergeDrop);
            yield return new WaitForSeconds(0.50f);
            Assert.IsTrue(loot.TryPickup(mergeDrop.DropId, out _));
            Assert.AreEqual(usedBeforeAutoStack, economy.Bag.UsedSlots);
            Assert.AreEqual(stonesBefore + 2, economy.Bag.CountTemplate("mat_huyen_tinh_thach"));

            // Novice Lv1 -> EXP grant past Lv5 -> Sword class Lv5 reset -> Skill Manual unlock
            economy.DevApplyPresetProfile(DevProfileId.NoviceLv1);
            yield return null;
            Assert.AreEqual(1, combat.PlayerLevel);
            Assert.AreEqual(1u, combat.SkillUnlockedMask);
            Assert.IsTrue(combat.IsSkillUnlocked(0));
            Assert.IsFalse(combat.IsSkillUnlocked(1));

            economy.GrantMobExp(ProgressionCurve.CumulativeExpAtLevel(5), motor.Position);
            Assert.AreEqual(5, combat.PlayerLevel);
            Assert.AreEqual(6, economy.Attributes.str);
            Assert.AreEqual(6, economy.Attributes.vit);
            Assert.AreEqual(3, economy.Attributes.intel);
            Assert.AreEqual(5, economy.UnspentAttributePoints);

            Assert.IsTrue(economy.TrySwitchClass(1).ok);
            Assert.IsTrue(economy.Lv5ResetApplied);
            Assert.AreEqual(0, economy.Attributes.Spent);
            Assert.AreEqual(20, economy.UnspentAttributePoints);

            Assert.IsTrue(economy.DevGrantItem("man_thanh_phong_kiem_pho", "1").ok);
            int manualSlot = Enumerable.Range(0, economy.Bag.Capacity)
                .First(i => economy.Bag.GetSlot(i)?.templateId == "man_thanh_phong_kiem_pho");
            Assert.IsTrue(economy.TryUseSkillManual(manualSlot).ok);
            Assert.IsTrue(combat.IsSkillUnlocked(1));
        }

        [UnityTest, Category("UI")]
        public IEnumerator InventorySplitSortMergeDiscardAndQuestFlowWork()
        {
            // 1. Inventory Split, Sort/Merge, QuestItem protection & Rare+2 Discard confirm
            economy.DevApplyPresetProfile(DevProfileId.FreshLv20);
            Assert.IsTrue(economy.DevGrantItem("pot_hp_1", "10").ok);
            Assert.IsTrue(economy.DevGrantItem("ring_1_thanh_phong", "1", ItemRarity.Rare, 2).ok);
            Assert.IsTrue(economy.DevGrantItem("q_vai_boc_chuoi", "1").ok);
            Assert.IsTrue(economy.DevGrantItem("man_thanh_phong_kiem_pho", "1").ok);
            Assert.AreEqual(4, economy.Bag.UsedSlots);

            uiRouter.ToggleInventory(CharacterTab.Gear);
            yield return null;

            var invWin = uiRouter.GetComponentInChildren<ArenaInventoryWindow>(false);
            invWin.GetComponentsInChildren<ItemSlotView>(false).First(s => s.BoundTemplateId == "pot_hp_1").button.onClick.Invoke();
            yield return null;

            invWin.GetComponentsInChildren<Button>(false).First(b => b.name == "SplitBtn").onClick.Invoke();
            yield return null;
            Assert.IsTrue(uiRouter.HasEntryPrompt);
            uiRouter.GetComponentsInChildren<TMP_InputField>().First(f => f.name == "EntryField").text = "4";
            uiRouter.GetComponentsInChildren<Button>().First(b => b.name == "CommitEntry").onClick.Invoke();
            yield return null;
            Assert.AreEqual(5, economy.Bag.UsedSlots);
            Assert.AreEqual(10, economy.Bag.CountTemplate("pot_hp_1"));

            invWin.GetComponentsInChildren<Button>(false).First(b => b.name == "SortBagBtn").onClick.Invoke();
            yield return null;
            Assert.AreEqual(4, economy.Bag.UsedSlots);
            Assert.AreEqual("ring_1_thanh_phong", economy.Bag.GetSlot(0).templateId);

            invWin.GetComponentsInChildren<ItemSlotView>(false).First(s => s.BoundTemplateId == "q_vai_boc_chuoi").button.onClick.Invoke();
            yield return null;
            Assert.IsNull(invWin.GetComponentsInChildren<Button>(false).FirstOrDefault(b => b.name == "DiscardBtn"));
            int qBagSlot = Enumerable.Range(0, economy.Bag.Capacity).First(i => economy.Bag.GetSlot(i)?.templateId == "q_vai_boc_chuoi");
            Assert.IsFalse(economy.TryDiscardBagSlot(qBagSlot, true, out _).ok);

            invWin.GetComponentsInChildren<ItemSlotView>(false).First(s => s.BoundTemplateId == "ring_1_thanh_phong").button.onClick.Invoke();
            yield return null;
            var discardBtn = invWin.GetComponentsInChildren<Button>(false).First(b => b.name == "DiscardBtn");
            discardBtn.onClick.Invoke();
            yield return null;
            Assert.IsTrue(uiRouter.HasEntryPrompt);
            uiRouter.GetComponentsInChildren<Button>().First(b => b.name == "CancelEntry").onClick.Invoke();
            yield return null;
            Assert.AreEqual(1, economy.Bag.CountTemplate("ring_1_thanh_phong"));

            discardBtn.onClick.Invoke();
            yield return null;
            uiRouter.GetComponentsInChildren<Button>().First(b => b.name == "CommitEntry").onClick.Invoke();
            yield return null;
            Assert.AreEqual(0, economy.Bag.CountTemplate("ring_1_thanh_phong"));
            uiRouter.CloseAllModals();
            yield return null;

            // 2. QuestSession Q1 -> Q2 flow, NPC markers & clean NSO dynamic buttons
            var questSession = Object.FindAnyObjectByType<QuestSession>();
            var worldInter = Object.FindAnyObjectByType<WorldInteractableSession>();
            Assert.IsNotNull(questSession);
            Assert.IsNotNull(worldInter);

            economy.DevApplyPresetProfile(DevProfileId.NoviceLv1);
            questSession.DevResetToQ1();
            yield return null;
            Assert.AreEqual(NpcQuestMarker.AvailableExclamation, questSession.GetNpcMarker(NpcId.LamBa));

            var trackerCard = uiRouter.HudView.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "QuestTrackerCard");
            var trackerBody = trackerCard.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == "TrackerBody");
            Assert.IsTrue(trackerBody.text.Contains("Nhận NV") || trackerBody.text.Contains("Sơ Nhập Vân Khê"));

            var lamPos = arena.Npcs[(int)NpcId.LamBa].view.transform.position;
            motor.PlaceOnGround(new Vector2(lamPos.x + 0.5f, lamPos.y));
            yield return new WaitForFixedUpdate();

            uiRouter.OpenNpcDialogue(NpcId.LamBa);
            yield return null;
            var dlg = uiRouter.GetComponentInChildren<ArenaNpcDialogueWindow>(false);
            var activeButtons = dlg.GetComponentsInChildren<Button>(false);
            var qOpt0 = activeButtons.FirstOrDefault(b => b.name == "QuestOpt_0");
            Assert.IsNotNull(qOpt0);
            Assert.IsNull(activeButtons.FirstOrDefault(b => b.name == "QuestOpt_1"));
            Assert.IsNotNull(activeButtons.FirstOrDefault(b => b.name == "NpcAction_0"));
            Assert.IsNotNull(activeButtons.FirstOrDefault(b => b.name == "NpcAction_1"));
            Assert.AreEqual("Nhận nhiệm vụ", qOpt0.GetComponentInChildren<TMP_Text>(true).text);

            qOpt0.onClick.Invoke();
            yield return null;
            Assert.AreEqual(QuestState.InProgress, questSession.Machine.GetQuestState("Q1", combat.PlayerLevel));
            Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal);
            Assert.IsTrue(trackerBody.text.Contains("Sơ Nhập Vân Khê") && trackerBody.text.Contains("Yên Thảo"));

            uiRouter.OpenNpcDialogue(NpcId.LamBa);
            yield return null;
            Assert.IsNull(dlg.GetComponentsInChildren<Button>(false).FirstOrDefault(b => b.name.StartsWith("QuestOpt_")));
            uiRouter.CloseAllModals();

            var yenPos = arena.Npcs[(int)NpcId.YenThao].view.transform.position;
            motor.PlaceOnGround(new Vector2(yenPos.x + 0.5f, yenPos.y));
            yield return new WaitForFixedUpdate();
            uiRouter.OpenNpcDialogue(NpcId.YenThao);
            yield return null;
            Assert.IsNotNull(dlg.GetComponentsInChildren<Button>(false).FirstOrDefault(b => b.name == "QuestOpt_0"),
                "Active Q1 quest action button must render in YenThao dialogue");
            dlg.GetComponentsInChildren<Button>(false).First(b => b.GetComponentInChildren<TMP_Text>(true).text.Contains("Trò chuyện")).onClick.Invoke();
            yield return null;
            Assert.GreaterOrEqual(questSession.Machine.GetActiveStepIndex("Q1"), 1);
            Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal);

            questSession.Machine.OnNpcTalked("BachLuyen");
            questSession.Machine.OnNpcTalked("MocAn");
            Assert.AreEqual(NpcQuestMarker.TurnInQuestion, questSession.GetNpcMarker(NpcId.LamBa));

            motor.PlaceOnGround(new Vector2(lamPos.x + 0.5f, lamPos.y));
            yield return new WaitForFixedUpdate();
            uiRouter.OpenNpcDialogue(NpcId.LamBa);
            yield return null;
            var turnInBtn = dlg.GetComponentsInChildren<Button>(false).First(b => b.name == "QuestOpt_0");
            Assert.AreEqual("Trả nhiệm vụ", turnInBtn.GetComponentInChildren<TMP_Text>(true).text);
            turnInBtn.onClick.Invoke();
            yield return null;
            Assert.IsTrue(questSession.Machine.IsQuestCompleted("Q1"));
            Assert.GreaterOrEqual(combat.PlayerLevel, 2);
            Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal);
            Assert.AreEqual(NpcQuestMarker.AvailableExclamation, questSession.GetNpcMarker(NpcId.MocAn));
            var mocPos = arena.Npcs[(int)NpcId.MocAn].view.transform.position;
            motor.PlaceOnGround((Vector2)mocPos + Vector2.left * 0.5f, resetCombat: false);
            yield return new WaitForFixedUpdate();
            uiRouter.OpenNpcDialogue(NpcId.MocAn);
            yield return null;
            var q2Btn = dlg.GetComponentsInChildren<Button>(false).First(b => b.name == "QuestOpt_0");
            Assert.AreEqual("Nhận nhiệm vụ", q2Btn.GetComponentInChildren<TMP_Text>(true).text);
            q2Btn.onClick.Invoke();
            yield return null;
            Assert.IsTrue(questSession.Machine.IsQuestActive("Q2"));
            Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal);

            Assert.IsTrue(worldInter.TryGetAnchorPosition("HV_Q2_SupplyRack", out Vector3 rackPos));
            var zoneMgr = Object.FindAnyObjectByType<ArenaMockZoneManager>();
            Assert.IsTrue(zoneMgr.SwitchZone(ArenaMockZoneManager.ThanhTrucVienZoneId, new Vector2(rackPos.x, rackPos.y + 0.1f)));
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(worldInter.TryInteract("HV_Q2_SupplyRack", out _));
            Assert.GreaterOrEqual(questSession.Machine.GetActiveStepIndex("Q2"), 1);
            var loot = Object.FindAnyObjectByType<GroundLootSession>();
            Assert.IsTrue(loot.Container.Entries.Any(e => e.TemplateId == "q_vai_boc_chuoi"));
            yield return new WaitForSeconds(0.50f);
            Assert.IsTrue(loot.TryPickupNearest(out _));
            Assert.AreEqual(QuestState.ReadyToTurnIn, questSession.Machine.GetQuestState("Q2", combat.PlayerLevel));
            Assert.GreaterOrEqual(economy.CountItem("q_vai_boc_chuoi"), 1);

            Assert.IsTrue(zoneMgr.SwitchZone(ArenaMockZoneManager.VanKheZoneId, new Vector2(mocPos.x, mocPos.y + 0.1f)));
            yield return new WaitForFixedUpdate();
            uiRouter.OpenNpcDialogue(NpcId.MocAn);
            yield return null;
            dlg.GetComponentsInChildren<Button>(false).First(b => b.name == "QuestOpt_0").onClick.Invoke();
            yield return null;
            Assert.IsTrue(questSession.Machine.IsQuestCompleted("Q2"));
            Assert.AreEqual(0, economy.CountItem("q_vai_boc_chuoi"), "Turning in Q2 must consume quest item q_vai_boc_chuoi");

            // DevJumpBeforeQuest("Q5"): prepares Lv4 + equips arm_1_hac_giap + buys both potions via YenThao to advance Q5_S1..S4
            questSession.DevJumpBeforeQuest("Q5");
            yield return null;
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(4, combat.PlayerLevel);
            Assert.AreEqual(QuestState.Available, questSession.Machine.GetQuestState("Q5", combat.PlayerLevel));
            var ytPos = arena.Npcs[(int)NpcId.YenThao].view.transform.position;
            motor.PlaceOnGround(new Vector2(ytPos.x - 0.8f, ytPos.y + 0.1f), resetCombat: false);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(questSession.ExecuteNpcQuestOption(new QuestNpcMenuOption(QuestNpcMenuOptionKind.AcceptQuest, "Q5", "Nhận nhiệm vụ"), NpcId.YenThao).ok);
            Assert.AreEqual(0, questSession.Machine.GetActiveStepIndex("Q5"));
            var armorSlot = Enumerable.Range(0, economy.Bag.Capacity)
                .Select(idx => economy.Bag.GetSlot(idx))
                .FirstOrDefault(s => s != null && s.templateId == "arm_1_hac_giap");
            Assert.IsNotNull(armorSlot, "DevJumpBeforeQuest(Q5) should leave arm_1_hac_giap unequipped in bag for Q5_S1");
            Assert.IsTrue(economy.TryEquip(armorSlot.instanceId).ok);
            Assert.AreEqual(1, questSession.Machine.GetActiveStepIndex("Q5"));
            Assert.IsTrue(economy.TryBuy(NpcId.YenThao, "pot_hp_1", 2, checkRange: false).ok);
            Assert.AreEqual(2, questSession.Machine.GetActiveStepIndex("Q5"));
            Assert.IsTrue(economy.TryBuy(NpcId.YenThao, "pot_mp_1", 2, checkRange: false).ok);
            Assert.AreEqual(3, questSession.Machine.GetActiveStepIndex("Q5"));

            // DevJumpBeforeQuest("Q6"): Lv5ResetApplied remains false until >= Q7
            questSession.DevJumpBeforeQuest("Q6");
            yield return null;
            Assert.AreEqual(5, combat.PlayerLevel);
            Assert.IsFalse(economy.Lv5ResetApplied, "Q6 prep must keep Lv5ResetApplied false so Lv5 attribute reset works in Q6");

            Assert.IsTrue(questSession.ExecuteNpcQuestOption(new QuestNpcMenuOption(QuestNpcMenuOptionKind.AcceptQuest, "Q6", ""), NpcId.PhongDu).ok);
            Assert.IsTrue(questSession.TryAdvanceNpcTalk(NpcId.PhongDu, out _));
            Assert.IsTrue(questSession.TryAdvanceNpcTalk(NpcId.DiepLam, out _));
            Assert.IsTrue(economy.DevGrantItem("arm_1_hac_giap", (economy.Bag.EmptySlots - 1).ToString()).ok);
            Assert.IsFalse(economy.TrySwitchClass(1).ok);
            Assert.AreEqual(0, combat.PlayerClass);
            Assert.AreEqual(2, questSession.Machine.GetActiveStepIndex("Q6"));
            economy.Bag.Clear();
            Assert.IsTrue(economy.TrySwitchClass(1).ok);
            Assert.AreEqual(1, economy.CountItem("wpn_kiem_1_bach_hac"));
            Assert.AreEqual(1, economy.CountItem("man_thanh_phong_kiem_pho"));

            // DevJumpBeforeQuest("Q11"): prepares Lv15 + leaves optional Q9 unforced; test BachLuyen smithing & SealPlacement shard consumption
            questSession.DevJumpBeforeQuest("Q11");
            yield return null;
            Assert.AreEqual(15, combat.PlayerLevel);
            Assert.AreEqual(QuestState.Available, questSession.Machine.GetQuestState("Q11", combat.PlayerLevel));
            Assert.IsFalse(questSession.Machine.IsQuestCompleted("Q9"));

            var lbPos11 = arena.Npcs[(int)NpcId.LamBa].view.transform.position;
            motor.PlaceOnGround(new Vector2(lbPos11.x - 0.8f, lbPos11.y + 0.1f), resetCombat: false);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(questSession.ExecuteNpcQuestOption(new QuestNpcMenuOption(QuestNpcMenuOptionKind.AcceptQuest, "Q11", "Nhận nhiệm vụ"), NpcId.BachLuyen).ok);
            Assert.IsTrue(zoneMgr.SwitchZone(ArenaMockZoneManager.XichNhamCocZoneId));
            economy.GrantQuestReward(0, 0, "q_nguyen_lieu_co_an", 4, motor.Position);
            Assert.IsTrue(zoneMgr.SwitchZone(ArenaMockZoneManager.VanKheZoneId, lbPos11));
            Assert.AreEqual(1, questSession.Machine.GetActiveStepIndex("Q11"));
            var lbOpt = questSession.GetNpcMenuOptions(NpcId.LamBa).FirstOrDefault(o => o.QuestId == "Q11" && o.Kind == QuestNpcMenuOptionKind.QuestAction);
            Assert.IsNotNull(lbOpt);
            Assert.IsTrue(questSession.ExecuteNpcQuestOption(lbOpt, NpcId.LamBa).ok);
            Assert.AreEqual(2, questSession.Machine.GetActiveStepIndex("Q11"));

            int freeBefore = economy.Bag.EmptySlots;
            Assert.IsTrue(economy.DevGrantItem("arm_1_hac_giap", freeBefore.ToString()).ok);
            var smithOption = questSession.GetNpcMenuOptions(NpcId.BachLuyen)
                .Single(o => o.QuestId == "Q11" && o.Kind == QuestNpcMenuOptionKind.QuestAction);
            Assert.IsFalse(questSession.ExecuteNpcQuestOption(smithOption, NpcId.BachLuyen).ok);
            Assert.AreEqual(2, questSession.Machine.GetActiveStepIndex("Q11"));
            Assert.AreEqual(4, economy.CountItem("q_nguyen_lieu_co_an"));
            Assert.AreEqual(0, economy.CountItem("q_manh_tran_an_1"));
            Assert.IsTrue(economy.Bag.TryRemoveFromSlot(economy.Bag.Capacity - 1, 1, out _));
            Assert.IsTrue(economy.Bag.TryRemoveFromSlot(economy.Bag.Capacity - 2, 1, out _));

            var blPos11 = arena.Npcs[(int)NpcId.BachLuyen].view.transform.position;
            motor.PlaceOnGround(new Vector2(blPos11.x - 0.8f, blPos11.y + 0.1f), resetCombat: false);
            yield return new WaitForFixedUpdate();
            uiRouter.OpenNpcDialogue(NpcId.BachLuyen);
            yield return null;
            var blSmithBtn = Object.FindAnyObjectByType<ArenaNpcDialogueWindow>()?
                .GetComponentsInChildren<Button>(false)
                .FirstOrDefault(b => b.name.StartsWith("QuestOpt_") && b.GetComponentInChildren<TMP_Text>()?.text.Contains("Trấn Ấn") == true);
            Assert.IsNotNull(blSmithBtn, "BachLuyen Q11_S3 must render explicit QuestAction smithing button");
            blSmithBtn.onClick.Invoke();
            yield return null;
            Assert.AreEqual(0, economy.CountItem("q_nguyen_lieu_co_an"));
            Assert.AreEqual(1, economy.CountItem("q_manh_tran_an_1"));
            Assert.AreEqual(1, economy.CountItem("q_manh_tran_an_2"));
            Assert.AreEqual(1, economy.CountItem("q_manh_tran_an_3"));
            uiRouter.CloseAllModals();

            combat.AIEnabled = false;
            var sealZones = new[] { ArenaMockZoneManager.TrucAnhLamZoneId,
                ArenaMockZoneManager.BachVanNhaiZoneId, ArenaMockZoneManager.XichNhamCocZoneId };
            for (int i = 0; i < sealZones.Length; i++)
            {
                string sealId = $"SealPlacement_{i + 1}";
                Assert.IsTrue(worldInter.TryGetAnchorPosition(sealId, out var sealPos));
                Assert.IsTrue(zoneMgr.SwitchZone(sealZones[i], sealPos));
                Assert.IsTrue(worldInter.TryInteract(sealId, out string message), message);
            }
            Assert.AreEqual(QuestState.ReadyToTurnIn, questSession.Machine.GetQuestState("Q11", combat.PlayerLevel));
            economy.GrantQuestReward(0, 0, "q_nguyen_lieu_co_an", 1, motor.Position);
            Assert.IsTrue(zoneMgr.SwitchZone(ArenaMockZoneManager.VanKheZoneId, blPos11));
            var turnInQ11 = questSession.GetNpcMenuOptions(NpcId.BachLuyen)
                .Single(o => o.QuestId == "Q11" && o.Kind == QuestNpcMenuOptionKind.TurnInQuest);
            Assert.IsTrue(questSession.ExecuteNpcQuestOption(turnInQ11, NpcId.BachLuyen).ok);
            Assert.AreEqual(0, economy.CountItem("q_nguyen_lieu_co_an"));
            Assert.GreaterOrEqual(combat.PlayerLevel, 17);
            Assert.AreEqual(QuestState.Available, questSession.Machine.GetQuestState("Q12", combat.PlayerLevel));
            yield return null;
        }

        [UnityTest]
        public IEnumerator OwnedDropBeatsFartherAutoMobButNotExplicitMob()
        {
            var zone = Object.FindAnyObjectByType<ArenaMockZoneManager>();
            zone.SwitchZone(ArenaMockZoneManager.SandboxZoneId, new Vector2(25.5f, 3f));
            combat.AIEnabled = false;
            var loot = Object.FindAnyObjectByType<GroundLootSession>();
            combat.Select(0, BambooProbeCombatSession.FocusMode.Auto);
            long gold = economy.Gold;
            var own = loot.SpawnDebugDrop(motor.Position, null, 1, goldAmount: 3);
            yield return new WaitForSeconds(GroundLootSession.DropLandDelaySeconds + 0.1f);

            Assert.AreEqual(own.DropId, uiRouter.FocusedDropId);
            Assert.Less(combat.Focus, 0);
            Assert.IsTrue(uiRouter.TryHandleWorldInteractKey());
            Assert.AreEqual(gold + 3, economy.Gold);
            Assert.IsNull(loot.Container.GetByDropId(own.DropId));

            combat.Select(0);
            var second = loot.SpawnDebugDrop(motor.Position, null, 1, goldAmount: 3);
            yield return new WaitForSeconds(GroundLootSession.DropLandDelaySeconds + 0.1f);
            Assert.AreEqual(0, combat.Focus);
            Assert.AreNotEqual(second.DropId, uiRouter.FocusedDropId);
        }

        [UnityTest]
        public IEnumerator OwnedDropsSurviveMapChangesAndKeepTheirExpiry()
        {
            var zone = Object.FindAnyObjectByType<ArenaMockZoneManager>();
            var loot = Object.FindAnyObjectByType<GroundLootSession>();
            var presenter = Object.FindAnyObjectByType<GroundLootPresenter>();
            Assert.IsTrue(zone.SwitchZone(ArenaMockZoneManager.SuongHoaZoneId));
            combat.AIEnabled = false;
            var drop = loot.SpawnDebugDrop(motor.Position, "pot_hp_1", 1);
            var expiring = loot.Container.SpawnDrop("pot_hp_1", 1, 0, GroundLootSession.LocalPlayerActorId,
                motor.Position, combat.Clock - GroundLootContainer.NormalDespawnSeconds + 1f);
            yield return new WaitForSeconds(0.55f);
            Assert.IsTrue(loot.IsDropLanded(drop));

            Assert.IsTrue(zone.SwitchZone(ArenaMockZoneManager.VanKheZoneId));
            Assert.IsNull(loot.Container.GetByDropId(drop.DropId));
            Assert.IsFalse(presenter.TryGetVisualPosition(drop.DropId, out _));
            var otherMapDrop = loot.SpawnDebugDrop(motor.Position, "pot_hp_1", 1);
            Assert.AreNotEqual(drop.DropId, otherMapDrop.DropId);
            combat.Step(2f);

            Assert.IsTrue(zone.SwitchZone(ArenaMockZoneManager.SuongHoaZoneId));
            Assert.AreSame(drop, loot.Container.GetByDropId(drop.DropId));
            Assert.IsNull(loot.Container.GetByDropId(expiring.DropId));
            Assert.IsNull(loot.Container.GetByDropId(otherMapDrop.DropId));
            Assert.IsTrue(presenter.TryGetVisualPosition(drop.DropId, out var restored));
            Assert.AreEqual(drop.Position.x, restored.x, 0.01f);
            Assert.AreEqual(drop.Position.y + 0.22f, restored.y, 0.01f);
            Assert.IsTrue(loot.TryPickup(drop.DropId, out string result), result);
        }

        [UnityTest]
        public IEnumerator OwnerCanFocusAndPickUpAfterLevelingFromTheKill()
        {
            var zone = Object.FindAnyObjectByType<ArenaMockZoneManager>();
            var loot = Object.FindAnyObjectByType<GroundLootSession>();
            Assert.IsTrue(zone.SwitchZone(ArenaMockZoneManager.SuongHoaZoneId));
            combat.AIEnabled = false;
            loot.SetRngForTests(() => 0.05f);
            economy.SetDevPlayerLevel(7);
            economy.GrantMobExp(ProgressionCurve.CumulativeExpAtLevel(8) -
                ProgressionCurve.CumulativeExpAtLevel(7) - 1, motor.Position);
            int index = System.Array.FindIndex(combat.Mobs, mob => mob.level == 4);
            Assert.GreaterOrEqual(index, 0);
            var wolf = combat.Mobs[index];
            Assert.IsTrue(motor.PlaceOnGround(wolf.position, resetCombat: false));
            combat.HurtMob(index, wolf.hp, direct: false);
            Assert.AreEqual(8, combat.PlayerLevel);
            var drop = loot.Container.Entries.Single();
            Assert.AreEqual(7, drop.OwnerLevelAtDeath);
            yield return new WaitForSeconds(0.55f);
            Assert.AreSame(drop, loot.FindNearestInteractable(motor.Position, ownerOnly: true));
            Assert.IsTrue(loot.TryPickup(drop.DropId, out string result), result);
        }

        [UnityTest]
        public IEnumerator ZoneRoundTripKeepsMobLifeAndBossRespawnDeadline()
        {
            var zone = Object.FindAnyObjectByType<ArenaMockZoneManager>();
            zone.SwitchZone(ArenaMockZoneManager.TrucAnhLamZoneId);
            combat.AIEnabled = false;
            var normal = combat.Mobs[0];
            combat.HurtMob(0, 1, direct: false);
            int hp = normal.hp;
            int life = normal.life;
            bool variant = normal.IsLinhBien;

            zone.SwitchZone(ArenaMockZoneManager.CoAnCamDiaZoneId);
            int bossIndex = System.Array.FindIndex(combat.Mobs, m => m.view.Definition.boss);
            var boss = combat.Mobs[bossIndex];
            var encounter = combat.BossEncounter;
            int bossLife = boss.life;
            combat.HurtMob(bossIndex, boss.hp, direct: false);
            zone.SwitchZone(ArenaMockZoneManager.TrucAnhLamZoneId);
            yield return new WaitForFixedUpdate();

            Assert.AreSame(normal, combat.Mobs[0]);
            Assert.AreEqual(hp, normal.hp);
            Assert.AreEqual(life, normal.life);
            Assert.AreEqual(variant, normal.IsLinhBien);

            zone.SwitchZone(ArenaMockZoneManager.CoAnCamDiaZoneId);
            yield return new WaitForFixedUpdate();
            Assert.AreSame(encounter, combat.BossEncounter);
            Assert.AreEqual(0, boss.hp);
            Assert.AreEqual(bossLife, boss.life);
            Assert.IsFalse(combat.Mobs.Any(m => m.spawnGroup == "CA_DaoVeVault"));
        }

        [UnityTest]
        public IEnumerator CameraFollowsAHighJumpInCompactMap()
        {
            var zone = Object.FindAnyObjectByType<ArenaMockZoneManager>();
            Assert.IsTrue(zone.SwitchZone(ArenaMockZoneManager.BachVanNhaiZoneId, new Vector2(25.125f, 6f)));
            combat.AIEnabled = false;
            arena.GetComponent<BambooProbeInput>().enabled = false;
            yield return new WaitForSeconds(0.2f);

            var camera = Camera.main;
            float settledY = camera.transform.position.y;
            motor.SubmitIntent(0f, jumpPressed: true, jumpHeld: true, jumpReleased: false);
            float highestY = settledY;
            float until = Time.time + 0.75f;
            while (Time.time < until)
            {
                yield return null;
                highestY = Mathf.Max(highestY, camera.transform.position.y);
            }

            Assert.Greater(motor.AirJumpCount, 0);
            Assert.Greater(highestY - settledY, 0.25f);
        }

        [UnityTest]
        public IEnumerator Boss141FullPatternsCuongMachAndJumpDodgeWork()
            => RunBoss141Encounter(ArenaMockZoneManager.SandboxZoneId);

        [UnityTest]
        public IEnumerator CoAnBossUsesSandboxPatternsAndJumpDodge()
            => RunBoss141Encounter(ArenaMockZoneManager.CoAnCamDiaZoneId);

        private IEnumerator RunBoss141Encounter(string zoneId)
        {
            var zoneMgr = Object.FindAnyObjectByType<ArenaMockZoneManager>();
            var loot = Object.FindAnyObjectByType<GroundLootSession>();
            var interPresenter = Object.FindAnyObjectByType<InteractablePresenter>();
            Assert.IsTrue(zoneMgr.SwitchZone(zoneId));
            yield return null;

            economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
            combat.AIEnabled = true;
            combat.Invulnerable = false;

            int bossIdx = System.Array.FindIndex(combat.Mobs, m => m.view != null && m.view.Definition != null && m.view.Definition.boss);
            Assert.GreaterOrEqual(bossIdx, 0);
            var boss = combat.Mobs[bossIdx];
            Assert.IsNotNull(combat.BossEncounter);

            if (zoneId == ArenaMockZoneManager.SandboxZoneId)
                motor.PlaceOnGround(new Vector2(boss.home.x - 10.0f, boss.home.y), resetCombat: false);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.IsFalse(boss.engaged);
            Assert.IsFalse(combat.BossEncounter.ActiveAction.Active);

            Vector2 bossGround = new Vector2(boss.home.x - 1.8f, boss.home.y);
            Assert.IsTrue(motor.PlaceOnGround(bossGround, resetCombat: false));
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.IsTrue(combat.BossEncounter.ActiveAction.Active);
            Assert.AreEqual(BossPattern.Basic, combat.BossEncounter.ActiveAction.Pattern);
            Assert.IsFalse(interPresenter.HasActiveBossTelegraphVisual);

            for (int step = 0; step < 50 && combat.BossEncounter.ActiveAction.Pattern != BossPattern.DiaChan; step++)
                combat.Step(0.10f);
            yield return null;
            Assert.IsTrue(combat.BossEncounter.ActiveAction.Active && combat.BossEncounter.ActiveAction.Pattern == BossPattern.DiaChan);
            Assert.IsTrue(interPresenter.HasActiveBossTelegraphVisual);

            int hpBeforeDodge = combat.PlayerHP;
            motor.transform.position = new Vector3(bossGround.x, bossGround.y + 1.1f, 0f);
            Physics2D.SyncTransforms();
            for (int step = 0; step < 15 && combat.BossEncounter.ActiveAction.Active && combat.BossEncounter.ActiveAction.Pattern == BossPattern.DiaChan; step++)
                combat.Step(0.10f);
            Assert.AreEqual(hpBeforeDodge, combat.PlayerHP);
            yield return null;
            Assert.GreaterOrEqual(interPresenter.ActiveBossBurstCount, 1);

            int targetHp = Mathf.FloorToInt(boss.stats.hp * 0.28f);
            combat.HurtMob(bossIdx, boss.hp - targetHp, 1, false, false, false);
            Assert.IsTrue(combat.IsBossCuongMachActive);

            combat.SetPlayerHpMpForProbe(combat.MaxHP, combat.MaxMP);
            Assert.IsTrue(motor.PlaceOnGround(bossGround, resetCombat: false));
            yield return new WaitForFixedUpdate();
            int hpBeforeHit = combat.PlayerHP;
            for (int step = 0; step < 80 && combat.PlayerHP == hpBeforeHit; step++)
                combat.Step(0.1f);
            Assert.Less(combat.PlayerHP, hpBeforeHit);

            combat.Invulnerable = true;
            bool sawNhamTrao = false, sawBasic = false;
            void TrackBossPattern(BossPattern pattern, Vector2 _, int __, Vector2[] ___, int ____)
            {
                if (pattern == BossPattern.NhamTrao) sawNhamTrao = true;
                else if (sawNhamTrao && pattern == BossPattern.Basic) sawBasic = true;
            }
            combat.OnBossPatternResolved += TrackBossPattern;
            try
            {
                for (int safety = 0; safety < 140 && !sawNhamTrao; safety++) { combat.Step(0.10f); yield return null; }
                Assert.IsTrue(sawNhamTrao);
                combat.AIEnabled = false;
                yield return new WaitForSeconds(0.55f);
                Assert.AreEqual(0, interPresenter.ActiveBossBurstCount);
                combat.AIEnabled = true;
                for (int safety = 0; safety < 40 && !sawBasic; safety++) { combat.Step(0.10f); yield return null; }
                Assert.IsTrue(sawBasic);
                Assert.AreEqual(0, interPresenter.ActiveBossBurstCount);
            }
            finally { combat.OnBossPatternResolved -= TrackBossPattern; }
            combat.Invulnerable = false;

            loot.ClearAllDrops();
            combat.HurtMob(bossIdx, boss.hp, 1, false, false, false);
            Assert.AreEqual(0, boss.hp);
            Assert.GreaterOrEqual(loot.Container.Count, 6);
            Assert.IsFalse(loot.Container.Entries.Any(e => e.IsCurrency));
        }

        [UnityTest]
        public IEnumerator MockGameplayLv1MultiZoneNpcsAndSandboxSwitchWork()
        {
            var dev = arena.GetComponent<BambooProbeDebugTools>();
            var worldInter = Object.FindAnyObjectByType<WorldInteractableSession>();
            var zoneMgr = Object.FindAnyObjectByType<ArenaMockZoneManager>();
            var feedbackFx = Object.FindAnyObjectByType<ArenaFeedbackFxPresenter>();
            var camCtrl = Object.FindAnyObjectByType<BambooProbeCamera>();
            Assert.IsNotNull(worldInter);
            Assert.IsNotNull(zoneMgr);
            Assert.IsNotNull(feedbackFx);
            Assert.IsNotNull(camCtrl);

            // Default boot starts directly in Mock Gameplay Mode (Van Khe Thon, overlays off, unified canonical cooldowns)
            Assert.AreEqual(ArenaMockZoneManager.VanKheZoneId, zoneMgr.CurrentZoneId);
            Assert.IsTrue(zoneMgr.IsMockGameplayMode);
            Assert.IsFalse(dev.ShowColliders);
            Assert.IsTrue(combat.FastSkillCooldowns);
            Assert.AreEqual(0.7f, BambooProbeCombatSession.Skills[0].cooldown, 0.001f);
            Assert.AreEqual(0.6f, BambooProbeCombatSession.Skills[2].cooldown, 0.001f);
            Assert.AreEqual(0.9f, BambooProbeCombatSession.Skills[3].cooldown, 0.001f);

            // Switch to Sandbox -> verify layout & 15 checkpoints & 7 NPCs & water-backdrop height invariant
            zoneMgr.EnterSandboxMode();
            yield return null;
            Assert.AreEqual(ArenaMockZoneManager.SandboxZoneId, zoneMgr.CurrentZoneId);
            Assert.IsFalse(zoneMgr.IsMockGameplayMode);
            Assert.AreEqual(15, dev.Checkpoints.Length);
            var boundsCol = GameObject.Find("MapRoot_CombatArena/CameraBounds").GetComponent<Collider2D>();
            Assert.AreEqual(0f, boundsCol.bounds.min.x, 0.05f);
            Assert.AreEqual(126f, boundsCol.bounds.max.x, 0.05f);
            Assert.AreEqual(7, arena.Npcs.Count(n => n.view != null && n.view.gameObject.activeInHierarchy));
            var sandboxBg0 = GameObject.Find("MapRoot_CombatArena/DistantBackdrop/Bg_0");
            Assert.IsNotNull(sandboxBg0);
            Assert.LessOrEqual(sandboxBg0.transform.position.y, 0.60f, "Sandbox DistantBackdrop must extend below pond water row 1 (0.75u)");

            var utilDevBtn = uiRouter.HudView.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == "UtilDev");
            Assert.IsNotNull(utilDevBtn);
            bool devBefore = uiRouter.IsDevOpen;
            utilDevBtn.onClick.Invoke(); yield return null; Assert.AreEqual(!devBefore, uiRouter.IsDevOpen);
            utilDevBtn.onClick.Invoke(); yield return null; Assert.AreEqual(devBefore, uiRouter.IsDevOpen);

            // Enter Mock Gameplay Mode -> Van Khe Thon
            zoneMgr.EnterMockGameplayMode();
            yield return null;
            Assert.IsTrue(zoneMgr.IsMockGameplayMode);
            Assert.AreEqual(ArenaMockZoneManager.VanKheZoneId, zoneMgr.CurrentZoneId);
            Assert.AreEqual(1, combat.PlayerLevel);
            Assert.AreEqual(0, combat.PlayerClass);
            Assert.AreEqual(0, economy.Gold);
            Assert.IsTrue(arena.Npcs[(int)NpcId.LamBa].view.gameObject.activeInHierarchy);
            Assert.IsFalse(arena.Npcs[(int)NpcId.PhongDu].view.gameObject.activeInHierarchy);
            Assert.IsFalse(arena.Npcs[(int)NpcId.DiepLam].view.gameObject.activeInHierarchy);

            var mobContainer = uiRouter.WorldHud.transform.Find("Mobs");
            int activeMobBarsInVillage = 0;
            if (mobContainer != null)
                for (int i = 0; i < mobContainer.childCount; i++)
                    if (mobContainer.GetChild(i).gameObject.activeSelf) activeMobBarsInVillage++;
            Assert.AreEqual(0, activeMobBarsInVillage);

            // Map01 now uses approved native modules, independent of NSO017 cells.
            var vkRoot = zoneMgr.FindZone(ArenaMockZoneManager.VanKheZoneId).mapRoot;
            Assert.IsNull(vkRoot.transform.Find("GroundWithCliffEdges"), "NSO017 geometry must be replaced, not left underneath");
            Assert.Greater(vkRoot.GetComponentsInChildren<Tilemap>(true).Length, 0);
            var moduleViews = vkRoot.GetComponentsInChildren<SpriteRenderer>(true);
            Assert.Greater(moduleViews.Length, 0);
            foreach (var view in moduleViews)
            {
                Assert.IsTrue(UnityEditor.AssetDatabase.GetAssetPath(view.sprite).StartsWith("Assets/GameArt/Environment/HuyenLo/Textures/"));
                Assert.AreEqual(96f, view.sprite.pixelsPerUnit);
                Assert.Less(view.sprite.rect.width * view.sprite.rect.height, 6048f * 1728f, "Panorama cannot replace modules");
            }
            var sequence = vkRoot.GetComponentsInChildren<MapArtworkWaterSequence>(true).Single();
            Assert.AreEqual(4, sequence.frames.Length);
            Assert.IsNull(GameObject.Find("MapRoot_MockVanKhe/WorldInteractables/SpecialGate_VkToLvd"), "Hidden gravestone portal to Luan Vo Dai must be removed");
            Assert.IsFalse(worldInter.Anchors.Any(a => a.id == "gate_vk_to_lvd"), "gate_vk_to_lvd must not exist in offline village");
            // The two approved overlapping surfaces replace NSO house-roof checks.
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(22.5f, 7.52f), resetCombat: false));
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(motor.Grounded);
            Assert.IsNotNull(vkRoot.GetComponentsInChildren<PlatformEffector2D>(true).FirstOrDefault());
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(22.5f, 4.52f), resetCombat: false));
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(motor.Grounded);

            var lamWorldPos = arena.Npcs[(int)NpcId.LamBa].view.transform.position;
            motor.PlaceOnGround(new Vector2(lamWorldPos.x - 1.0f, lamWorldPos.y + 0.1f), resetCombat: false);
            yield return new WaitForFixedUpdate();
            yield return new WaitForSecondsRealtime(.55f); // Allow the camera and world overlay to evaluate the teleport.
            var questArrowRt = uiRouter.WorldHud.transform.Find("ArrowsLayer/QuestGuideArrow") as RectTransform;
            var npcLabels = uiRouter.WorldHud.transform.Find("Npcs");
            Assert.IsNotNull(questArrowRt);
            Assert.IsTrue(questArrowRt.gameObject.activeSelf);
            var questArrowLabel = questArrowRt.Find("Label");
            Assert.IsTrue(questArrowLabel == null || !questArrowLabel.gameObject.activeSelf);
            RectTransform lamLabelRt = null;
            if (npcLabels != null)
                for (int i = 0; i < npcLabels.childCount; i++)
                {
                    var rt = npcLabels.GetChild(i) as RectTransform;
                    if (rt != null && rt.gameObject.activeSelf && rt.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text.Contains("Lâm Bá")))
                    { lamLabelRt = rt; break; }
                }
            Assert.IsNotNull(lamLabelRt);
            Assert.Greater(questArrowRt.anchoredPosition.y, lamLabelRt.anchoredPosition.y + 20f);
            Assert.Less(questArrowRt.anchoredPosition.y, lamLabelRt.anchoredPosition.y + 85f);

            worldInter.TryGetAnchorPosition("anchor_vankhe", out Vector3 campPos);
            motor.PlaceOnGround(new Vector2(campPos.x, campPos.y + 0.1f));
            yield return new WaitForFixedUpdate();
            combat.SetPlayerHpMpForProbe(10, 10);
            Assert.IsTrue(worldInter.TryInteract("anchor_vankhe", out _));
            Assert.AreEqual("anchor_vankhe", worldInter.BoundSafeAnchorId);
            Assert.AreEqual(combat.MaxHP, combat.PlayerHP);

            // Thanh Truc Vien approved-v2: native modules, no NSO028 moat/sentinel.
            Assert.IsTrue(zoneMgr.SwitchZone(ArenaMockZoneManager.ThanhTrucVienZoneId));
            yield return null;
            Assert.IsTrue(arena.Npcs[(int)NpcId.PhongDu].view.gameObject.activeInHierarchy);
            Assert.IsTrue(arena.Npcs[(int)NpcId.DiepLam].view.gameObject.activeInHierarchy);
            Assert.IsFalse(arena.Npcs[(int)NpcId.LamBa].view.gameObject.activeInHierarchy);
            Assert.IsTrue(questArrowRt.gameObject.activeSelf);
            Assert.IsTrue(uiRouter.QuestSession.TryResolveQuestTarget(out var guide, out var nextMap, out var direction));
            Assert.IsTrue(worldInter.TryGetAnchorPosition("exit_ttv_to_vk", out var villageExit));
            Assert.AreEqual(villageExit.x, guide.x, .01f);
            Assert.AreEqual(zoneMgr.FindZone(ArenaMockZoneManager.VanKheZoneId).displayName, nextMap);
            Assert.AreEqual("Sang phải", direction);
            Assert.AreEqual(5, combat.Mobs.Count(m => m.view != null && m.view.Definition != null && m.view.Definition.dummy));
            var ttvMobSr = combat.Mobs[0].view.GetComponentInChildren<SpriteRenderer>();
            var ttvRoot=zoneMgr.FindZone(ArenaMockZoneManager.ThanhTrucVienZoneId).mapRoot;
            Assert.IsNull(ttvRoot.transform.Find("GroundWithCliffEdges"));
            var ttvScenery=ttvRoot.GetComponentsInChildren<Renderer>(true).Where(r=>r is TilemapRenderer || r is SpriteRenderer).ToArray();
            Assert.IsNotEmpty(ttvScenery);Assert.IsTrue(ttvScenery.All(r=>r.sortingOrder<ttvMobSr.sortingOrder), "Real dummies must render ahead of native environment layers");
            Assert.IsTrue(worldInter.TryGetAnchorPosition("HV_Q2_SupplyRack", out Vector3 ttvRackPos));
            Assert.AreEqual(12.375f,ttvRackPos.x,.001f);Assert.AreEqual(8.25f,ttvRackPos.y,.001f);
            foreach(var feet in new[]{new Vector2(12.75f,8.25f),new Vector2(12.75f,5.25f),new Vector2(57.6f,9f),new Vector2(56.25f,6f)})
            {
                Assert.IsTrue(motor.PlaceOnGround(feet,resetCombat:false));yield return new WaitForFixedUpdate();
                Assert.IsTrue(motor.Grounded);Assert.AreEqual(feet.y,motor.Position.y,.04f,"Both approved overlap floors must support the actor");
            }
            Assert.IsFalse(ttvRoot.GetComponentsInChildren<BambooProbeSurface>(true).Any(s=>s.Water),"Approved Map02 has no NSO028 moat");
            motor.PlaceOnGround(new Vector2(2.6f,6.1f),resetCombat:false);yield return new WaitForFixedUpdate();motor.SetMove(-1f);
            for(int f=0;f<30;f++)yield return new WaitForFixedUpdate();motor.ClearInput();
            Assert.GreaterOrEqual(motor.Position.x,.30f,"Native canvas boundary must contain the unchanged player body");

            // Map03 approved-v2 replaces NSO004: native modules, grouped patrols.
            Assert.IsTrue(zoneMgr.SwitchZone(ArenaMockZoneManager.SuongHoaZoneId));
            yield return null;
            var shnRoot = zoneMgr.FindZone(ArenaMockZoneManager.SuongHoaZoneId).mapRoot;
            Assert.IsNull(shnRoot.transform.Find("DistantBackdrop"));
            Assert.IsNull(shnRoot.transform.Find("GroundWithCliffEdges"));
            Assert.Greater(shnRoot.GetComponentsInChildren<Tilemap>(true).Length, 0);
            Assert.IsFalse(worldInter.Anchors.Any(a => a.kind == WorldInteractableKind.Chest), "Free farm chests must be removed from offline maps");
            Assert.AreEqual(40, combat.Mobs.Length);
            Assert.AreEqual(22, combat.Mobs.Count(m => m.view.Definition.id == "arena-53"));
            Assert.AreEqual(18, combat.Mobs.Count(m => m.view.Definition.id == "arena-178"));
            Assert.LessOrEqual(combat.Mobs.GroupBy(m => m.spawnGroup).Max(g => g.Count()), 2);
            Assert.IsFalse(shnRoot.GetComponentsInChildren<BambooProbeSurface>(true).Any(s => s.Water), "Approved creek is visual-only; no NSO004 pond collision remains");
            foreach (var renderer in shnRoot.GetComponentsInChildren<SpriteRenderer>(true))
                Assert.IsTrue(UnityEditor.AssetDatabase.GetAssetPath(renderer.sprite).StartsWith("Assets/GameArt/Environment/HuyenLo/Textures/"));

            worldInter.TryGetAnchorPosition("exit_shn_to_tal", out Vector3 talExitPos);
            uiRouter.FocusInteractable("exit_shn_to_tal", explicitFocus: true);
            Assert.IsTrue(string.IsNullOrEmpty(uiRouter.FocusedInteractableId));
            Assert.IsNull(worldInter.FindNearestInteractable(talExitPos));

            // EdgeExit only triggers very close to map border (<= 0.42u), NOT ~0.95u inside!
            motor.PlaceOnGround(new Vector2(1.75f, 4.55f), resetCombat: false);
            for (int f = 0; f < 10; f++) yield return new WaitForFixedUpdate();
            Assert.AreEqual(ArenaMockZoneManager.SuongHoaZoneId, zoneMgr.CurrentZoneId, "Player standing ~0.95u inside edge must NOT prematurely trigger exit");

            // Independent native overlap floors replace the old NSO004 water probe.
            foreach (var feet in new[] { new Vector2(61.125f, 8.25f), new Vector2(61.125f, 5.25f), new Vector2(103f, 7.5f), new Vector2(103f, 4.5f) })
            {
                Assert.IsTrue(motor.PlaceOnGround(feet, resetCombat: false));
                yield return new WaitForFixedUpdate();
                Assert.IsTrue(motor.Grounded);
                Assert.AreEqual(feet.y, motor.Position.y, .04f);
                Assert.IsFalse(motor.OnWaterSurface);
            }

            motor.PlaceOnGround(new Vector2(talExitPos.x, talExitPos.y + 0.1f));
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(worldInter.TryInteract("exit_shn_to_tal", out _));
            zoneMgr.DevUnlockAllExits = true;
            Assert.IsTrue(worldInter.TryInteract("exit_shn_to_tal", out _));
            yield return null;

            // Truc Anh Lam approved-v2 -> original Linh Bien promotion, native module topology.
            Assert.AreEqual(ArenaMockZoneManager.TrucAnhLamZoneId, zoneMgr.CurrentZoneId);
            Assert.IsFalse(combat.Mobs.Any(m => m.linhBien && m.fixedAppearance), "Farm zones must not hardcode fixed Linh Bien slots");
            bool promoted = combat.DevPromoteRandomMobToLinhBien();
            Assert.IsTrue(promoted || combat.Mobs.Any(m => m.IsLinhBien));
            Assert.IsTrue(combat.Mobs.Any(m => m.IsLinhBien));
            // Map04 approved-v2 replaces NSO135 topology; gameplay promotion rules above remain unchanged.
            var talRoot = zoneMgr.FindZone(ArenaMockZoneManager.TrucAnhLamZoneId).mapRoot;
            Assert.IsNull(talRoot.transform.Find("DistantBackdrop"));
            Assert.IsNull(talRoot.transform.Find("GroundWithCliffEdges"));
            Assert.Greater(talRoot.GetComponentsInChildren<Tilemap>(true).Length, 0);
            Assert.AreEqual(78, combat.Mobs.Length);
            Assert.AreEqual(8, combat.Mobs.Count(m => m.view.Definition.id == "arena-178"));
            Assert.AreEqual(44, combat.Mobs.Count(m => m.view.Definition.id == "arena-131"));
            Assert.AreEqual(26, combat.Mobs.Count(m => m.view.Definition.id == "arena-134"));
            Assert.AreEqual(new Vector2(210,27), (Vector2)zoneMgr.FindZone(ArenaMockZoneManager.TrucAnhLamZoneId).cameraBounds.bounds.size);
            Assert.IsFalse(talRoot.GetComponentsInChildren<BambooProbeSurface>(true).Any(surface => surface.Water), "Approved Map04 creek remains visual-only");
            foreach (var renderer in talRoot.GetComponentsInChildren<SpriteRenderer>(true))
                Assert.IsTrue(UnityEditor.AssetDatabase.GetAssetPath(renderer.sprite).StartsWith("Assets/GameArt/Environment/HuyenLo/Textures/"));

            // Approved Map08 flat27u court, authored side piers, no NPCs/dummies.
            Assert.IsTrue(zoneMgr.SwitchZone(ArenaMockZoneManager.LuanVoDaiZoneId));
            yield return null;
            var lvdRoot=zoneMgr.FindZone(ArenaMockZoneManager.LuanVoDaiZoneId).mapRoot;
            Assert.IsNull(lvdRoot.transform.Find("DistantBackdrop"));Assert.AreEqual(0,lvdRoot.GetComponentsInChildren<Tilemap>(true).Length);
            Assert.Greater(lvdRoot.GetComponentsInChildren<SpriteRenderer>(true).Length,0);Assert.AreEqual(6,lvdRoot.GetComponentsInChildren<Collider2D>(true).Length);
            Assert.IsFalse(arena.Npcs[(int)NpcId.HaoVu].view.gameObject.activeInHierarchy);
            Assert.AreEqual(0,combat.Mobs.Length,"Arena remains empty; no NPC/dummy/opponent invented");
            var lvdInput=arena.GetComponent<BambooProbeInput>();bool lvdEnabled=lvdInput.enabled;lvdInput.enabled=false;
            try
            {
                Assert.IsTrue(motor.PlaceOnGround(new Vector2(2f,4.5f),resetCombat:false));
                for(int f=0;f<40;f++){motor.SubmitIntent(-1,false,false,false);yield return new WaitForFixedUpdate();}
                Assert.Less(motor.Position.x,2f);Assert.GreaterOrEqual(motor.Position.x,1.5f,"Approved west pier blocks exiting");
                Assert.IsTrue(motor.PlaceOnGround(new Vector2(28f,4.5f),resetCombat:false));
                for(int f=0;f<40;f++){motor.SubmitIntent(1,false,false,false);yield return new WaitForFixedUpdate();}
                Assert.Greater(motor.Position.x,28f);Assert.LessOrEqual(motor.Position.x,28.5f,"Approved east pier blocks exiting");Assert.IsTrue(motor.Grounded);
            }
            finally{motor.ClearInput();lvdInput.enabled=lvdEnabled;}

            // Approved Map05 Height V2 and Map06 Height V1 retain real quest props and roster.
            Assert.IsTrue(zoneMgr.SwitchZone(ArenaMockZoneManager.BachVanNhaiZoneId));
            yield return null;
            Assert.IsTrue(worldInter.IsAnchorActiveInCurrentZone("SealPlacement_2"));
            var bvnRoot = zoneMgr.FindZone(ArenaMockZoneManager.BachVanNhaiZoneId).mapRoot;
            Assert.IsNull(bvnRoot.transform.Find("DistantBackdrop"));
            Assert.Greater(bvnRoot.GetComponentsInChildren<Tilemap>(true).Length, 0);
            Assert.AreEqual(86, combat.Mobs.Length);
            Assert.AreEqual(new Vector2(180,42), (Vector2)zoneMgr.FindZone(ArenaMockZoneManager.BachVanNhaiZoneId).cameraBounds.bounds.size);
            Assert.AreEqual(34, combat.Mobs.Count(m => m.view.Definition.id == "arena-134"));
            Assert.AreEqual(52, combat.Mobs.Count(m => m.view.Definition.id == "arena-222"));

            Assert.IsTrue(zoneMgr.SwitchZone(ArenaMockZoneManager.XichNhamCocZoneId));
            yield return null;
            Assert.IsTrue(worldInter.IsAnchorActiveInCurrentZone("SealPlacement_3"));
            Assert.IsTrue(combat.Mobs.Any(m => m.home.x >= 10f && m.home.x <= 18f && Mathf.Abs(m.home.y - 8.25f) < 0.1f), "Approved Map06 west pocket preserves the entry safe lane");
            var xncRoot = zoneMgr.FindZone(ArenaMockZoneManager.XichNhamCocZoneId).mapRoot;
            Assert.IsNull(xncRoot.transform.Find("DistantBackdrop"));
            Assert.Greater(xncRoot.GetComponentsInChildren<SpriteRenderer>(true).Length,0);
            Assert.AreEqual(101,combat.Mobs.Length);Assert.AreEqual(32,combat.Mobs.Count(m=>m.view.Definition.id=="arena-222"));Assert.AreEqual(69,combat.Mobs.Count(m=>m.view.Definition.id=="arena-203"));

            // Co An Cam Dia (097 Thien Vuong Dong) -> Open Boss sanctum (NO gate_coan_boss blocker) + East closed wall
            zoneMgr.DevUnlockAllExits = false;
            Assert.IsTrue(zoneMgr.SwitchZone(ArenaMockZoneManager.CoAnCamDiaZoneId));
            yield return null;
            Assert.IsFalse(worldInter.Anchors.Any(a => a.id == "gate_coan_boss"), "Redundant gate_coan_boss must be removed");
            Assert.IsNull(GameObject.Find("MapRoot_MockCoAnCamDia/SpecialGate_CoAnBoss"));
            Assert.AreEqual(1, combat.Mobs.Count(m => m.view != null && m.view.Definition != null && m.view.Definition.boss));

            Assert.AreEqual(112,combat.Mobs.Length);
            Assert.AreEqual(111,combat.Mobs.Count(m=>m.view.Definition.id=="arena-218"));
            var coanRoot=zoneMgr.FindZone(ArenaMockZoneManager.CoAnCamDiaZoneId).mapRoot;
            Assert.AreEqual(38,coanRoot.GetComponentsInChildren<Collider2D>(true).Length);
            var wallInput=arena.GetComponent<BambooProbeInput>();bool wallInputEnabled=wallInput.enabled;wallInput.enabled=false;
            try
            {
                Assert.IsTrue(motor.PlaceOnGround(new Vector2(188.0f, 15.75f), resetCombat: false));
                for(int f=0;f<30;f++){motor.SubmitIntent(1f,false,false,false);yield return new WaitForFixedUpdate();}
                Assert.Greater(motor.Position.x,188.2f,"Player reaches the approved east wall");
                Assert.LessOrEqual(motor.Position.x,189f,"Approved Map07 east boundary must block passage");
                Assert.IsTrue(motor.Grounded);
            }
            finally{motor.ClearInput();wallInput.enabled=wallInputEnabled;}

            // Dying on any non-Sandbox map must return player to Van Khe Thon even when entered directly via zoneMgr
            combat.SetPlayerHpMpForProbe(0, 0);
            uiRouter.ReturnToSafeSpawnFromDeath();
            yield return null;
            Assert.AreEqual(ArenaMockZoneManager.VanKheZoneId, zoneMgr.CurrentZoneId);
            Assert.AreEqual(combat.MaxHP, combat.PlayerHP);

            zoneMgr.EnterSandboxMode();
            yield return null;
            Assert.IsFalse(zoneMgr.IsMockGameplayMode);
            Assert.AreEqual(ArenaMockZoneManager.SandboxZoneId, zoneMgr.CurrentZoneId);
            Assert.AreEqual(ArenaMockZoneManager.StandardCameraOrthoSize, Object.FindAnyObjectByType<CinemachineCamera>().Lens.OrthographicSize, 0.01f, "Sandbox must match StandardCameraOrthoSize 5.625");
            Assert.AreEqual(7, arena.Npcs.Count(n => n.view != null && n.view.gameObject.activeInHierarchy));

            Assert.IsTrue(feedbackFx.HasProceduralFx);
            feedbackFx.PlayLevelUp(motor.Position); Assert.AreEqual("fx_level_up", feedbackFx.LastPlayedFxName);
            feedbackFx.PlayHeal(motor.Position); Assert.AreEqual("fx_heal_aura", feedbackFx.LastPlayedFxName);
            feedbackFx.PlayMp(motor.Position); Assert.AreEqual("fx_mp_aura", feedbackFx.LastPlayedFxName);
            feedbackFx.PlayQuestSparkle(motor.Position); Assert.AreEqual("fx_quest_sparkle", feedbackFx.LastPlayedFxName);
            Assert.GreaterOrEqual(feedbackFx.ActiveCount, 1);

            dev.TeleportToCheckpoint(0);
            yield return new WaitForFixedUpdate();
            camCtrl.TriggerShake(0.25f, 0.25f);
            Assert.IsTrue(camCtrl.IsShaking);

            uiRouter.OpenUtility(UtilityPopoverKind.Chat);
            yield return null;
            uiRouter.GetComponentsInChildren<TMP_InputField>().First(f => f.name == "EntryField").text = "Xin chào Huyền Lộ";
            uiRouter.GetComponentsInChildren<Button>().First(b => b.name == "CommitEntry").onClick.Invoke();
            yield return null;
            yield return null;
            var playerSpeech = uiRouter.WorldHud.GetComponentsInChildren<Transform>(false).FirstOrDefault(t => t.name == "PlayerSpeech");
            Assert.IsNotNull(playerSpeech);
            Assert.IsTrue(playerSpeech.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text.Contains("Xin chào Huyền Lộ")));
            uiRouter.CloseAllModals();
        }

        [UnityTest]
        public IEnumerator WorldAnchorsAndFocusedAutoApproachWork()
        {
            var zoneMgr = Object.FindAnyObjectByType<ArenaMockZoneManager>();
            var loot = Object.FindAnyObjectByType<GroundLootSession>();
            var lootPresenter = Object.FindAnyObjectByType<GroundLootPresenter>();
            var interPresenter = Object.FindAnyObjectByType<InteractablePresenter>();
            Assert.IsNotNull(zoneMgr);
            Assert.IsNotNull(loot);
            Assert.IsNotNull(lootPresenter);
            Assert.IsNotNull(interPresenter);

            // 1. Interactable & drop visuals stay world-anchored when player moves
            Assert.IsTrue(zoneMgr.SwitchZone(ArenaMockZoneManager.ThanhTrucVienZoneId, new Vector2(21.0f, 3.80f)));
            yield return new WaitForFixedUpdate();
            yield return null;

            var shnDrop = loot.SpawnDebugDrop(new Vector2(21.0f, 3.80f), "pot_hp_1", 1, goldAmount: 0, rarityIndex: 0);
            Assert.IsNotNull(shnDrop);
            yield return new WaitForSeconds(0.50f);

            Assert.IsTrue(lootPresenter.TryGetVisualPosition(shnDrop.DropId, out Vector3 dropPosBefore));
            Assert.IsNull(GameObject.Find("InteractableVisuals/Interactable_SafeAnchor_anchor_ttv"));
            Assert.IsNull(GameObject.Find("InteractableVisuals/Interactable_EdgeExit_exit_ttv_to_vk"));
            var rackVisual = GameObject.Find("InteractableVisuals/Interactable_QuestProp_HV_Q2_SupplyRack");
            Assert.IsNotNull(rackVisual);
            Assert.IsNull(rackVisual.transform.parent.parent);
            Vector3 anchorPosBefore = rackVisual.transform.position;

            motor.PlaceOnGround(new Vector2(24.0f, 3.80f), resetCombat: false);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.IsTrue(lootPresenter.TryGetVisualPosition(shnDrop.DropId, out Vector3 dropPosAfter));
            Assert.Less(Mathf.Abs(dropPosBefore.x - dropPosAfter.x), 0.001f);
            Assert.Less(Vector3.Distance(dropPosBefore, dropPosAfter), 0.08f);
            Assert.Less(Vector3.Distance(anchorPosBefore, rackVisual.transform.position), 0.01f);

            // 2. Out-of-range focused NPC & Drop auto-approach + cross-elevation reject
            Assert.IsTrue(zoneMgr.SwitchZone(ArenaMockZoneManager.VanKheZoneId));
            yield return null;
            yield return new WaitForFixedUpdate();

            int npcIdx = (int)NpcId.LamBa;
            var npcView = arena.Npcs[npcIdx].view;
            Assert.IsNotNull(npcView);
            float npcX = npcView.transform.position.x;
            float startX = npcX + 4.5f;
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(startX, npcView.transform.position.y + 0.1f)));
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(economy.IsWithinNpcRange((NpcId)npcIdx));

            uiRouter.FocusNpc(npcIdx, explicitFocus: true);
            Assert.IsTrue(uiRouter.TryHandleWorldInteractKey());
            Assert.IsTrue(uiRouter.HasPendingWorldApproach);

            float elapsed = 0f;
            while (elapsed < 3.0f && uiRouter.TopModal != ArenaModalKind.NpcDialogue)
            { yield return new WaitForFixedUpdate(); elapsed += Time.fixedDeltaTime; }
            Assert.AreEqual(ArenaModalKind.NpcDialogue, uiRouter.TopModal);
            Assert.IsFalse(uiRouter.HasPendingWorldApproach);
            uiRouter.CloseAllModals();
            uiRouter.ClearNpcFocus();
            yield return null;

            // Both NPC and player face each other upon NPC interaction regardless of side
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(npcX - 1.2f, npcView.transform.position.y + 0.1f)));
            yield return new WaitForFixedUpdate();
            motor.FaceAction(-1);
            uiRouter.OpenNpcDialogue(NpcId.LamBa);
            Assert.IsTrue(npcView.flipX, "NPC must flip toward player standing on the left");
            Assert.AreEqual(1, motor.Facing, "Player must turn right toward NPC on OpenNpcDialogue");
            uiRouter.CloseAllModals();
            uiRouter.ClearNpcFocus();

            Assert.IsTrue(motor.PlaceOnGround(new Vector2(npcX + 1.2f, npcView.transform.position.y + 0.1f)));
            yield return new WaitForFixedUpdate();
            motor.FaceAction(1);
            uiRouter.OpenNpcDialogue(NpcId.LamBa);
            Assert.IsFalse(npcView.flipX, "NPC must flip toward player standing on the right");
            Assert.AreEqual(-1, motor.Facing, "Player must turn left toward NPC on OpenNpcDialogue");
            uiRouter.CloseAllModals();
            uiRouter.ClearNpcFocus();
            yield return null;

            float dropX = motor.Position.x + 4.2f;
            var spawnedDrop = loot.SpawnDebugDrop(new Vector2(dropX, motor.Position.y + 0.1f), "pot_hp_1", 2, goldAmount: 0, rarityIndex: 0);
            Assert.IsNotNull(spawnedDrop);
            yield return new WaitForSeconds(0.50f);
            uiRouter.FocusDrop(spawnedDrop.DropId, explicitFocus: true);
            Assert.IsTrue(uiRouter.TryHandleWorldInteractKey());
            Assert.IsTrue(uiRouter.HasPendingWorldApproach);

            elapsed = 0f;
            while (elapsed < 3.0f && loot.Container.GetByDropId(spawnedDrop.DropId) != null)
            { yield return new WaitForFixedUpdate(); elapsed += Time.fixedDeltaTime; }
            Assert.IsNull(loot.Container.GetByDropId(spawnedDrop.DropId));
            Assert.IsFalse(uiRouter.HasPendingWorldApproach);

            Assert.IsTrue(motor.PlaceOnGround(new Vector2(30.0f, 6.85f), resetCombat: false));
            yield return new WaitForFixedUpdate();
            uiRouter.FocusNpc(npcIdx, explicitFocus: true);
            Assert.IsTrue(uiRouter.TryHandleWorldInteractKey());
            Assert.IsFalse(uiRouter.HasPendingWorldApproach);
            uiRouter.ClearNpcFocus();

            // 3. Revive sparkles-only & Sandbox NPC speech bounds + Mob vs Drop [E] consistency + mob death drop X/sortingOrder
            combat.SetPlayerHpMpForProbe(0, combat.MaxMP);
            combat.RevivePlayer(1f, 3f);
            yield return null;
            var ringTf = combat.transform.Find("ReviveRingAura");
            var sparksTf = combat.transform.Find("ReviveSparkles");
            Assert.IsNotNull(sparksTf);
            Assert.IsNotNull(sparksTf.GetComponent<SpriteRenderer>().sprite);
            Assert.IsTrue(ringTf == null || ringTf.GetComponent<SpriteRenderer>().sprite == null);

            zoneMgr.EnterSandboxMode();
            yield return null;
            yield return new WaitForFixedUpdate();

            var lamPos = arena.Npcs[(int)NpcId.LamBa].view.transform.position;
            motor.PlaceOnGround(new Vector2(lamPos.x + 1.0f, lamPos.y + 0.1f), resetCombat: false);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(economy.IsWithinNpcRange(NpcId.LamBa));
            uiRouter.Speak(NpcId.LamBa, "Kiểm tra bong bóng thoại không đuôi");
            Transform speechRt = null;
            float speechDeadline = Time.realtimeSinceStartup + 1f;
            while (speechRt == null && Time.realtimeSinceStartup < speechDeadline)
            {
                yield return null;
                speechRt = uiRouter.WorldHud.GetComponentsInChildren<Transform>(false)
                    .FirstOrDefault(t => t.name == "Speech");
            }
            Assert.IsNotNull(speechRt);
            Assert.IsNull(speechRt.Find("Tail"));

            motor.PlaceOnGround(new Vector2(lamPos.x + 8.5f, lamPos.y + 0.1f), resetCombat: false);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.IsFalse(speechRt.gameObject.activeInHierarchy);

            var qArrowRt = uiRouter.WorldHud.transform.Find("ArrowsLayer/QuestGuideArrow") as RectTransform;
            var qArrowLabel = qArrowRt != null ? qArrowRt.Find("Label") : null;
            Assert.IsNotNull(qArrowRt);
            Assert.IsTrue(qArrowRt.gameObject.activeSelf);
            Assert.IsTrue(qArrowLabel == null || !qArrowLabel.gameObject.activeSelf);

            int focusMobIdx = System.Array.FindIndex(combat.Mobs, m => m.hp > 0 && !m.view.Definition.dummy && m.view.gameObject.activeInHierarchy);
            Assert.GreaterOrEqual(focusMobIdx, 0);
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(combat.Mobs[focusMobIdx].position.x, combat.Mobs[focusMobIdx].position.y + 0.1f), resetCombat: false));
            yield return new WaitForFixedUpdate();
            uiRouter.ClearNpcFocus();
            uiRouter.ClearDropFocus();
            var nearDrop = loot.SpawnDebugDrop(motor.Position, "pot_hp_1", 1, goldAmount: 0, rarityIndex: 0);
            Assert.IsNotNull(nearDrop);
            yield return new WaitForSeconds(0.50f);
            combat.Select(focusMobIdx);
            uiRouter.ClearNpcFocus();
            uiRouter.ClearDropFocus();
            Assert.IsFalse(uiRouter.TryHandleWorldInteractKey(), "Interact key must NOT loot while a Mob is focused");
            Assert.IsNotNull(loot.Container.GetByDropId(nearDrop.DropId));
            combat.ClearFocus();
            uiRouter.FocusDrop(nearDrop.DropId, explicitFocus: true);
            Assert.IsTrue(uiRouter.TryHandleWorldInteractKey(), "Interact key must pick up landed drop once focused");
            Assert.IsNull(loot.Container.GetByDropId(nearDrop.DropId));

            loot.ClearAllDrops();
            loot.SetRngForTests(() => 0.05f);
            int regIdx = System.Array.FindIndex(combat.Mobs, m => m.hp > 0 && !m.view.Definition.dummy && !m.view.Definition.boss);
            Assert.GreaterOrEqual(regIdx, 0);
            float mobDeathX = combat.Mobs[regIdx].position.x;
            long goldBeforeKill = economy.Gold;
            combat.SetPlayerLevel(combat.Mobs[regIdx].level);
            combat.HurtMob(regIdx, combat.Mobs[regIdx].hp + 10);
            yield return null;
            Assert.Greater(economy.Gold, goldBeforeKill, "Killing an eligible mob must auto-credit Gold directly");
            var regDrop = loot.Container.Entries.LastOrDefault();
            Assert.IsNotNull(regDrop);
            Assert.AreNotEqual(GroundLootCategory.Material, regDrop.Category, "Mobs must not drop junk Material items");
            Assert.Less(Mathf.Abs(regDrop.Position.x - mobDeathX), 0.02f);
            var dropRenderer = GameObject.Find($"GroundLootVisuals/GroundDrop_{regDrop.DropId}/Icon")?.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(dropRenderer);
            Assert.GreaterOrEqual(dropRenderer.sortingOrder, 200);
        }

        [UnityTest]
        public IEnumerator MultiTierOverhaul_Loot_MobWalls_ElevatedExits_AndAll8MapsValid()
        {
            var zoneMgr = Object.FindAnyObjectByType<ArenaMockZoneManager>();
            var loot = Object.FindAnyObjectByType<GroundLootSession>();
            var worldInter = Object.FindAnyObjectByType<WorldInteractableSession>();
            var dev = arena.GetComponent<BambooProbeDebugTools>();
            Assert.IsNotNull(zoneMgr);
            Assert.IsNotNull(loot);
            Assert.IsNotNull(worldInter);

            // 1. Canonical skill cooldowns are enabled by default in Mock Gameplay Mode too
            zoneMgr.EnterMockGameplayMode();
            yield return null;
            Assert.IsTrue(combat.FastSkillCooldowns, "Canonical fast test skill cooldowns must be active by default");

            // 2. Loot spawned on lower terrace directly underneath upper T_TOP tiers stays on lower terrace (never teleports upward)
            Assert.IsTrue(zoneMgr.SwitchZone(ArenaMockZoneManager.SuongHoaZoneId));
            yield return null;
            yield return new WaitForFixedUpdate();
            var lowDrop = loot.SpawnDebugDrop(new Vector2(61.125f, 5.30f), "pot_hp_1", 1, goldAmount: 0, rarityIndex: 0);
            Assert.IsNotNull(lowDrop);
            yield return new WaitForSeconds(0.55f);
            Assert.AreEqual(5.25f, lowDrop.Position.y, .10f, "Loot must stay on native lower overlap floor, below upper floor at8.25u");

            // 3. Mobs walking under overhanging one-way T_TOP terraces move freely horizontally and multi-mob pockets use Sandbox PocketTo patrol lanes
            int underMobIdx = System.Array.FindIndex(combat.Mobs, m => m.hp > 0 && Mathf.Abs(m.home.y - 5.25f) < 0.1f && m.home.x > 55f && m.home.x < 66f && !m.view.Definition.dummy);
            Assert.GreaterOrEqual(underMobIdx, 0);
            Assert.GreaterOrEqual(combat.Mobs[underMobIdx].walkX.y - combat.Mobs[underMobIdx].walkX.x, 2.0f, "Inner mobs must receive generous walkX lane matching Sandbox");
            float xStart = combat.Mobs[underMobIdx].position.x;
            float maxDisplacement = 0f;
            bool prevInvul = combat.Invulnerable;
            combat.Invulnerable = true;
            combat.AIEnabled = true;
            for (int f = 0; f < 220; f++)
            {
                yield return new WaitForFixedUpdate();
                maxDisplacement = Mathf.Max(maxDisplacement, Mathf.Abs(combat.Mobs[underMobIdx].position.x - xStart));
            }
            combat.Invulnerable = prevInvul;
            Assert.AreEqual(5.25f, combat.Mobs[underMobIdx].position.y, 0.05f);
            Assert.Greater(maxDisplacement, 0.15f, "Mob beneath one-way terrace must patrol horizontally without hitting T_TOP wall");

            // 4. Horizontal cliff-wall collision check on Van Khe (walking left at y=2.25u hits NsoRightWall at x=9.00u, not passing through cliff)
            Assert.IsTrue(zoneMgr.SwitchZone(ArenaMockZoneManager.VanKheZoneId));
            yield return null;
            motor.PlaceOnGround(new Vector2(10.0f, 2.30f), resetCombat: false);
            yield return new WaitForFixedUpdate();
            motor.SetMove(-1f);
            for (int f = 0; f < 25; f++) yield return new WaitForFixedUpdate();
            motor.ClearInput();
            Assert.GreaterOrEqual(motor.Position.x, 8.95f, "Exposed horizontal NSO cliff wall at col 11 must block walking straight into raised dirt terrace");

            // 5. Approved Height V2 east pass at9u, native180u canvas and existing ColliderOverlay behavior
            Assert.IsTrue(zoneMgr.SwitchZone(ArenaMockZoneManager.BachVanNhaiZoneId));
            yield return null;
            dev.ShowColliders = true;
            Assert.IsTrue(GameObject.Find("MapRoot_MockBachVanNhai/ColliderOverlay").activeSelf, "F3 ColliderOverlay must activate for the active mock zone");
            dev.ShowColliders = false;
            motor.PlaceOnGround(new Vector2(177f, 9.10f), resetCombat: false);
            yield return new WaitForFixedUpdate();
            motor.SetMove(1f);
            for (int f = 0; f < 40; f++) yield return new WaitForFixedUpdate();
            motor.ClearInput();
            Assert.Less(motor.Position.x, 180f, "Approved Map05 East boundary keeps player inside180u canvas");

            Assert.IsTrue(worldInter.TryGetAnchorPosition("exit_bvn_to_xnc", out Vector3 bvnExitPos));
            Assert.AreEqual(9.00f, bvnExitPos.y, 0.05f);
            motor.PlaceOnGround(new Vector2(178.5f, 9.10f), resetCombat: false);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.IsTrue(motor.Grounded);
            var rightArrowRt = uiRouter.WorldHud.transform.Find("ArrowsLayer/RightExitArrow") as RectTransform;
            Assert.IsNotNull(rightArrowRt);
            Assert.IsTrue(rightArrowRt.gameObject.activeSelf);

            // 6. Approved Map06 sandstone modules and exact accepted transition elevations.
            Assert.IsTrue(zoneMgr.SwitchZone(ArenaMockZoneManager.XichNhamCocZoneId));
            yield return null;
            var xncApproved = zoneMgr.FindZone(ArenaMockZoneManager.XichNhamCocZoneId).mapRoot;
            Assert.IsNull(xncApproved.transform.Find("GroundWithCliffEdges"));
            Assert.Greater(xncApproved.GetComponentsInChildren<SpriteRenderer>(true).Length,0);
            Assert.AreEqual(40,xncApproved.GetComponentsInChildren<Collider2D>(true).Length);

            Assert.IsTrue(worldInter.TryGetAnchorPosition("exit_xnc_to_bvn", out Vector3 xncWestPos));
            Assert.AreEqual(8.25f, xncWestPos.y, 0.05f);
            Assert.IsTrue(worldInter.TryGetAnchorPosition("exit_xnc_to_coan", out Vector3 xncExitPos));
            Assert.AreEqual(11.25f, xncExitPos.y, 0.05f);

            // 7. All 8 canonical maps share StandardCameraOrthoSize=5.625f with Sandbox, ColliderOverlay, Camera Confiner bounds (>=11.20u tall, cropped sentinel edges, OversizeWindow),
            //    synchronized waterfall FPS, zero floor gaps across full width, varied matched exit elevations, and grounded mob packs
            var confiner = Object.FindAnyObjectByType<CinemachineConfiner2D>();
            var vcam = Object.FindAnyObjectByType<CinemachineCamera>();
            Assert.IsNotNull(confiner);
            Assert.IsNotNull(vcam);
            Assert.IsTrue(confiner.OversizeWindow.Enabled, "OversizeWindow.Enabled must be true so narrow maps center cleanly");
            var filter = new ContactFilter2D { useTriggers = false };
            var hits = new RaycastHit2D[16];
            var distinctExitYs = new System.Collections.Generic.HashSet<int>();
            foreach (var z in zoneMgr.Zones)
            {
                if (z == null || z.zoneId == ArenaMockZoneManager.SandboxZoneId) continue;
                Assert.IsTrue(zoneMgr.SwitchZone(z.zoneId));
                yield return new WaitForFixedUpdate();
                Assert.AreEqual(ArenaMockZoneManager.StandardCameraOrthoSize, vcam.Lens.OrthographicSize, 0.01f, $"Zone {z.zoneId} must match StandardCameraOrthoSize=5.625");
                Assert.AreSame(z.cameraBounds, confiner.BoundingShape2D, $"Zone {z.zoneId} switch must bind confiner.BoundingShape2D");
                Assert.AreSame(z.cameraBounds, zoneMgr.CurrentCameraBounds, $"Zone {z.zoneId} switch must update CurrentCameraBounds");
                Assert.IsNotNull(z.colliderOverlay, $"Zone {z.zoneId} must bind ColliderOverlay");
                foreach (var tm in z.mapRoot.GetComponentsInChildren<Tilemap>(true))
                {
                    if (tm.name is "ShallowWater" or "BackgroundBamboo" or "SubmergedGround")
                        Assert.AreEqual(BambooProbeWaterTile.ArenaAnimationSpeed, tm.animationFrameRate, 0.01f, $"{z.zoneId}/{tm.name} frame rate mismatch");
                }

                // Cropped CameraBounds check + Full-width downward raycast seam sweep every 0.25u -> zero fall-through seams
                Bounds cb = z.cameraBounds.bounds;
                if (z.zoneId == ArenaMockZoneManager.VanKheZoneId)
                {
                    Assert.AreEqual(0f, cb.min.x, 0.02f, "Approved module canvas has no NSO sentinel column");
                    Assert.AreEqual(63f, cb.max.x, 0.02f);
                    Assert.AreEqual(18f, cb.size.y, 0.02f);
                }
                else if(z.zoneId==ArenaMockZoneManager.ThanhTrucVienZoneId)
                {
                    Assert.AreEqual(0f,cb.min.x,.02f);Assert.AreEqual(72f,cb.max.x,.02f);Assert.AreEqual(21f,cb.size.y,.02f);
                }
                else if(z.zoneId==ArenaMockZoneManager.SuongHoaZoneId)
                {
                    Assert.AreEqual(0f,cb.min.x,.02f);Assert.AreEqual(138f,cb.max.x,.02f);Assert.AreEqual(21f,cb.size.y,.02f);
                }
                else if(z.zoneId==ArenaMockZoneManager.TrucAnhLamZoneId)
                {
                    Assert.AreEqual(0f,cb.min.x,.02f);Assert.AreEqual(210f,cb.max.x,.02f);Assert.AreEqual(27f,cb.size.y,.02f);
                }
                else if(z.zoneId==ArenaMockZoneManager.BachVanNhaiZoneId)
                {
                    Assert.AreEqual(0f,cb.min.x,.02f);Assert.AreEqual(180f,cb.max.x,.02f);Assert.AreEqual(42f,cb.size.y,.02f);
                }
                else if(z.zoneId==ArenaMockZoneManager.XichNhamCocZoneId)
                {
                    Assert.AreEqual(0f,cb.min.x,.02f);Assert.AreEqual(192f,cb.max.x,.02f);Assert.AreEqual(39f,cb.size.y,.02f);
                }
                else if(z.zoneId==ArenaMockZoneManager.LuanVoDaiZoneId)
                {
                    Assert.AreEqual(0f,cb.min.x,.02f);Assert.AreEqual(30f,cb.max.x,.02f);Assert.AreEqual(15f,cb.size.y,.02f);
                }
                else if(z.zoneId==ArenaMockZoneManager.CoAnCamDiaZoneId)
                {
                    Assert.AreEqual(0f,cb.min.x,.02f);Assert.AreEqual(189f,cb.max.x,.02f);Assert.AreEqual(42f,cb.size.y,.02f);
                }
                else
                    Assert.AreEqual(ZoneMatrixTopology.TileSize, cb.min.x, 0.02f, $"{z.zoneId} CameraBounds must crop col 0 sentinel frame");
                if(z.zoneId==ArenaMockZoneManager.LuanVoDaiZoneId)
                    Assert.GreaterOrEqual(cb.size.y,2*ArenaMockZoneManager.StandardCameraOrthoSize-.01f,"Approved15u arena must contain original11.25u camera viewport");
                else Assert.GreaterOrEqual(cb.size.y, ArenaMockZoneManager.StandardCameraBoundsHeight - 0.01f, $"{z.zoneId} CameraBounds must preserve Sandbox vertical travel");
                for (float sx = cb.min.x + 0.50f; sx <= cb.max.x - 0.50f; sx += 0.25f)
                {
                    float sweepTop=z.zoneId==ArenaMockZoneManager.CoAnCamDiaZoneId?cb.max.y+.5f:14f;
                    float sweepDepth=z.zoneId==ArenaMockZoneManager.CoAnCamDiaZoneId?cb.size.y+1f:16f;
                    int c = motor.gameObject.scene.GetPhysicsScene2D().Raycast(new Vector2(sx, sweepTop), Vector2.down, sweepDepth, filter, hits);
                    bool hitGround = false;
                    for (int k = 0; k < c; k++)
                    {
                        if (hits[k].normal.y > 0.5f && hits[k].point.y >= 0.50f && hits[k].collider.TryGetComponent<BambooProbeSurface>(out _))
                        {
                            hitGround = true;
                            break;
                        }
                    }
                    Assert.IsTrue(hitGround, $"Seam/fall-through hole in {z.zoneId} at x={sx:0.00}");
                }

                // Every EdgeExit in this zone sits at grounded elevation and contributes to multi-elevation variety
                foreach (var anchor in worldInter.Anchors)
                {
                    if (anchor == null || anchor.zoneId != z.zoneId || anchor.kind != WorldInteractableKind.EdgeExit) continue;
                    Assert.IsTrue(worldInter.TryGetAnchorPosition(anchor.id, out Vector3 ep));
                    distinctExitYs.Add(Mathf.RoundToInt(ep.y * 100f));
                    int ec = motor.gameObject.scene.GetPhysicsScene2D().Raycast(new Vector2(ep.x, ep.y + 0.30f), Vector2.down, 0.70f, filter, hits);
                    bool exitSupported = false;
                    for (int k = 0; k < ec; k++)
                        if (hits[k].normal.y > 0.5f && hits[k].collider.TryGetComponent<BambooProbeSurface>(out _))
                            exitSupported = true;
                    Assert.IsTrue(exitSupported, $"EdgeExit {anchor.id} at ({ep.x:0.00}, {ep.y:0.00}) lacks floor support");
                }

                if (z.mobs != null)
                {
                    foreach (var m in z.mobs)
                    {
                        float midX = (m.walkX.x + m.walkX.y) * 0.5f;
                        int c = motor.gameObject.scene.GetPhysicsScene2D().Raycast(new Vector2(midX, m.home.y + 0.15f), Vector2.down, 0.4f, filter, hits);
                        bool hasFloor = false;
                        for (int k = 0; k < c; k++)
                            if (hits[k].normal.y > 0.5f && hits[k].collider.TryGetComponent<BambooProbeSurface>(out _))
                                hasFloor = true;
                        Assert.IsTrue(hasFloor, $"Mob group {m.spawnGroup} in {z.zoneId} at ({midX:0.00}, {m.home.y:0.00}) lacks grounded collider");
                        if (m?.view != null && m.view.Definition != null)
                        {
                            Assert.AreEqual(m.view.Definition.visualScale, m.view.VisualScale, 0.001f, $"Mob {m.spawnGroup} in {z.zoneId} visualScale mismatch");
                            Assert.AreEqual(m.view.Definition.rangedBodies != null ? m.view.Definition.rangedBodies.Length : 0, m.view.RangedBodyCount, $"Mob {m.spawnGroup} in {z.zoneId} rangedBodies mismatch");
                            Assert.AreEqual(m.view.Definition.targetEffects != null ? m.view.Definition.targetEffects.Length : 0, m.view.TargetEffectCount, $"Mob {m.spawnGroup} in {z.zoneId} targetEffects mismatch");
                        }
                    }
                }
            }
            Assert.GreaterOrEqual(distinctExitYs.Count, 4, "Canonical map transitions must span at least 4 distinct elevations (not flat 2.25u on every edge)");
            var utilDevGo = GameObject.Find("UtilDev");
            Assert.IsNotNull(utilDevGo, "UtilDev HUD button must exist");
            var utilDevKeyTxt = utilDevGo.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == "Key");
            Assert.IsNotNull(utilDevKeyTxt, "UtilDev Key label must exist");
            Assert.AreEqual("F12", utilDevKeyTxt.text, "UtilDev HUD button label must show F12");

            // Verify Fn+Number (F1..F9 / Alt+digits) quick map switching + F12 Dev Panel toggle
            var kbDev = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(kbDev, new KeyboardState(Key.F3));
                yield return null;
                Assert.AreEqual(ArenaMockZoneManager.LuanVoDaiZoneId, zoneMgr.CurrentZoneId, "F3 (Fn+3) must switch directly to Luận Võ Đài");
                Assert.IsFalse(uiRouter.IsDevOpen, "F3 must not open Dev Panel once moved to F12");

                InputSystem.QueueStateEvent(kbDev, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(kbDev, new KeyboardState(Key.LeftAlt, Key.Digit2));
                yield return null;
                Assert.AreEqual(ArenaMockZoneManager.ThanhTrucVienZoneId, zoneMgr.CurrentZoneId, "Alt+2 must switch directly to Thanh Trúc Viện");

                InputSystem.QueueStateEvent(kbDev, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(kbDev, new KeyboardState(Key.F12));
                yield return null;
                Assert.IsTrue(uiRouter.IsDevOpen, "F12 must toggle Dev Panel open");

                InputSystem.QueueStateEvent(kbDev, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(kbDev, new KeyboardState(Key.F12));
                yield return null;
                Assert.IsFalse(uiRouter.IsDevOpen, "Second F12 must toggle Dev Panel closed");

                InputSystem.QueueStateEvent(kbDev, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(kbDev, new KeyboardState(Key.F9));
                yield return null;
                Assert.AreEqual(ArenaMockZoneManager.SandboxZoneId, zoneMgr.CurrentZoneId, "F9 must switch directly to Sandbox");
            }
            finally
            {
                InputSystem.RemoveDevice(kbDev);
            }

            zoneMgr.EnterSandboxMode();
            yield return null;
        }
    }
}
#endif
