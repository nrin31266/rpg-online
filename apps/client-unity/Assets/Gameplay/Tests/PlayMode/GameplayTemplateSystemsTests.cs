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
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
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
        public IEnumerator GroundLootPickupBagFullExpAndSkillManualWork()
        {
            var dev = arena.GetComponent<BambooProbeDebugTools>();
            var loot = Object.FindAnyObjectByType<GroundLootSession>();
            var lootPresenter = Object.FindAnyObjectByType<GroundLootPresenter>();
            var audio = Object.FindAnyObjectByType<ArenaAudioPresenter>();
            Assert.IsNotNull(loot);
            Assert.IsNotNull(lootPresenter);
            Assert.IsNotNull(audio);

            dev.TeleportToCheckpoint(15);
            yield return new WaitForFixedUpdate();
            yield return null;

            economy.DevApplyPresetProfile(DevProfileId.FreshLv20);
            combat.ClearFocus();
            uiRouter.ClearNpcFocus();
            var drop = loot.SpawnDebugDrop(motor.Position, "mat_huyen_tinh_thach", 1, goldAmount: 0, rarityIndex: 1);
            Assert.IsNotNull(drop);
            yield return new WaitForSeconds(0.35f);
            Assert.GreaterOrEqual(lootPresenter.ActiveVisualCount, 1);

            Assert.IsTrue(lootPresenter.TryGetVisualPosition(drop.DropId, out Vector3 dropPosA));
            yield return new WaitForSeconds(0.15f);
            Assert.IsTrue(lootPresenter.TryGetVisualPosition(drop.DropId, out Vector3 dropPosB));
            Assert.LessOrEqual(Mathf.Abs(dropPosA.y - dropPosB.y), 0.001f, "Resting ground drop must stay stationary with zero vertical bob");

            Assert.AreEqual(drop.DropId, uiRouter.FocusedDropId, "Nearby ground drop must acquire unified focus when no Mob/NPC owns focus");
            var targetFrame = uiRouter.HudView.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "TargetFrame");
            Assert.IsNotNull(targetFrame);
            Assert.IsTrue(targetFrame.gameObject.activeInHierarchy);
            Assert.IsTrue(targetFrame.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text.Contains("[E] Nhặt")),
                "ArenaHudView target frame must render [E] Nhặt for focused drop");

            // Bag full keeps drop on ground
            Assert.IsTrue(economy.DevGrantItem("ring_1_thanh_phong", "60").ok);
            Assert.AreEqual(60, economy.Bag.UsedSlots);
            Assert.IsFalse(loot.TryPickupNearest(out _), "Bag full must reject pickup and preserve ground drop");
            Assert.AreEqual(1, loot.Container.Count);

            // Free a slot and spawn a gold pile -> pick up both
            Assert.IsTrue(economy.TryDiscardBagSlot(0, false, out _).ok);
            long goldBefore = economy.Gold;
            var goldDrop = loot.SpawnDebugDrop(motor.Position + Vector2.right * 0.4f, null, 1, goldAmount: 250);
            Assert.IsNotNull(goldDrop);

            Assert.IsTrue(loot.TryPickupNearest(out _));
            Assert.IsTrue(loot.TryPickupNearest(out _));
            Assert.AreEqual(0, loot.Container.Count);
            Assert.GreaterOrEqual(economy.Bag.CountTemplate("mat_huyen_tinh_thach"), 1);
            Assert.AreEqual(goldBefore + 250, economy.Gold);
            Assert.AreEqual(ArenaAudioCue.PickupLoot, audio.LastPlayedCue);

            // Novice Lv1 -> EXP grant past Lv5 (Lv2-4 auto stats) -> Sword class Lv5 reset -> Skill Manual unlock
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
        public IEnumerator InventorySplitSortMergeAndDiscardUiActionsWork()
        {
            economy.DevApplyPresetProfile(DevProfileId.FreshLv20);
            Assert.IsTrue(economy.DevGrantItem("pot_hp_1", "10").ok);
            Assert.IsTrue(economy.DevGrantItem("ring_1_thanh_phong", "1", ItemRarity.Rare, 2).ok);
            Assert.IsTrue(economy.DevGrantItem("q_vai_boc_chuoi", "1").ok);
            Assert.IsTrue(economy.DevGrantItem("man_thanh_phong_kiem_pho", "1").ok);
            Assert.AreEqual(4, economy.Bag.UsedSlots);

            uiRouter.ToggleInventory(CharacterTab.Gear);
            yield return null;

            var invWin = uiRouter.GetComponentInChildren<ArenaInventoryWindow>(false);
            var potSlot = invWin.GetComponentsInChildren<ItemSlotView>(false).First(s => s.BoundTemplateId == "pot_hp_1");
            potSlot.button.onClick.Invoke();
            yield return null;

            var splitBtn = invWin.GetComponentsInChildren<Button>(false).First(b => b.name == "SplitBtn");
            splitBtn.onClick.Invoke();
            yield return null;
            Assert.IsTrue(uiRouter.HasEntryPrompt);
            uiRouter.GetComponentsInChildren<TMP_InputField>().First(f => f.name == "EntryField").text = "4";
            uiRouter.GetComponentsInChildren<Button>().First(b => b.name == "CommitEntry").onClick.Invoke();
            yield return null;
            Assert.AreEqual(5, economy.Bag.UsedSlots);
            Assert.AreEqual(10, economy.Bag.CountTemplate("pot_hp_1"));

            // SortBagBtn merges compatible stacks and orders Equipment before consumables/quest items
            var sortBtn = invWin.GetComponentsInChildren<Button>(false).First(b => b.name == "SortBagBtn");
            sortBtn.onClick.Invoke();
            yield return null;
            Assert.AreEqual(4, economy.Bag.UsedSlots);
            Assert.AreEqual("ring_1_thanh_phong", economy.Bag.GetSlot(0).templateId);

            // QuestItem discard is blocked
            var qSlotView = invWin.GetComponentsInChildren<ItemSlotView>(false).First(s => s.BoundTemplateId == "q_vai_boc_chuoi");
            qSlotView.button.onClick.Invoke();
            yield return null;
            Assert.IsNull(invWin.GetComponentsInChildren<Button>(false).FirstOrDefault(b => b.name == "DiscardBtn"));
            int qBagSlot = Enumerable.Range(0, economy.Bag.Capacity).First(i => economy.Bag.GetSlot(i)?.templateId == "q_vai_boc_chuoi");
            Assert.IsFalse(economy.TryDiscardBagSlot(qBagSlot, true, out _).ok);

            // Rare +2 discard opens confirmation prompt; cancel keeps it, confirm deletes it
            var ringSlotView = invWin.GetComponentsInChildren<ItemSlotView>(false).First(s => s.BoundTemplateId == "ring_1_thanh_phong");
            ringSlotView.button.onClick.Invoke();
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
        }

        [UnityTest, Category("UI")]
        public IEnumerator QuestSessionQ1Q2FlowNpcMarkersAndDynamicMenuWork()
        {
            var dev = arena.GetComponent<BambooProbeDebugTools>();
            var questSession = Object.FindAnyObjectByType<QuestSession>();
            var worldInter = Object.FindAnyObjectByType<WorldInteractableSession>();
            Assert.IsNotNull(questSession);
            Assert.IsNotNull(worldInter);

            economy.DevApplyPresetProfile(DevProfileId.NoviceLv1);
            questSession.DevResetToQ1();
            yield return null;
            Assert.AreEqual(NpcQuestMarker.AvailableExclamation, questSession.GetNpcMarker(NpcId.LamBa));

            var trackerCard = uiRouter.HudView.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "QuestTrackerCard");
            Assert.IsNotNull(trackerCard);
            var trackerBody = trackerCard.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == "TrackerBody");
            Assert.IsNotNull(trackerBody);
            Assert.IsTrue(trackerBody.text.Contains("Nhận NV") || trackerBody.text.Contains("Sơ Nhập Vân Khê"),
                $"Unexpected initial tracker text: {trackerBody.text}");

            var lamPos = arena.Npcs[(int)NpcId.LamBa].view.transform.position;
            motor.PlaceOnGround(new Vector2(lamPos.x + 0.5f, lamPos.y));
            yield return new WaitForFixedUpdate();

            uiRouter.OpenNpcDialogue(NpcId.LamBa);
            yield return null;
            var dlg = uiRouter.GetComponentInChildren<ArenaNpcDialogueWindow>(false);
            var activeButtons = dlg.GetComponentsInChildren<Button>(false);
            var qOpt0 = activeButtons.FirstOrDefault(b => b.name == "QuestOpt_0");
            var qOpt1 = activeButtons.FirstOrDefault(b => b.name == "QuestOpt_1");
            var nAct0 = activeButtons.FirstOrDefault(b => b.name == "NpcAction_0");
            var nAct1 = activeButtons.FirstOrDefault(b => b.name == "NpcAction_1");
            Assert.IsNotNull(qOpt0, "QuestOpt_0 must appear for available Q1");
            Assert.IsNull(qOpt1, "Only one QuestOpt button expected");
            Assert.IsNotNull(nAct0, "NpcAction_0 (Trò chuyện) must remain intact");
            Assert.IsNotNull(nAct1, "NpcAction_1 (Đóng) must remain intact");
            Assert.IsTrue(qOpt0.GetComponentInChildren<TMP_Text>(true).text.Contains("Nhận nhiệm vụ"));
            Assert.IsTrue(nAct0.GetComponentInChildren<TMP_Text>(true).text.Contains("Trò chuyện"));
            Assert.IsTrue(nAct1.GetComponentInChildren<TMP_Text>(true).text.Contains("Đóng"));

            qOpt0.onClick.Invoke();
            yield return null;
            Assert.AreEqual(QuestState.InProgress, questSession.Machine.GetQuestState("Q1", combat.PlayerLevel));
            Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal, "Accepting Q1 must auto-close NPC dialogue");
            Assert.IsTrue(trackerBody.text.Contains("[Q1]") && trackerBody.text.Contains("Yên Thảo"),
                $"TrackerBody should reflect live Q1 step 1, got: {trackerBody.text}");

            // Reopen LamBa -> NO QuestOpt for Talk step
            uiRouter.OpenNpcDialogue(NpcId.LamBa);
            yield return null;
            Assert.IsNull(dlg.GetComponentsInChildren<Button>(false).FirstOrDefault(b => b.name.StartsWith("QuestOpt_")),
                "Talk steps must not emit QuestOpt buttons");
            uiRouter.CloseAllModals();

            // Talk to YenThao via normal "Trò chuyện" button -> advances Q1 step 0 -> 1
            var yenPos = arena.Npcs[(int)NpcId.YenThao].view.transform.position;
            motor.PlaceOnGround(new Vector2(yenPos.x + 0.5f, yenPos.y));
            yield return new WaitForFixedUpdate();
            uiRouter.OpenNpcDialogue(NpcId.YenThao);
            yield return null;
            Assert.IsNull(dlg.GetComponentsInChildren<Button>(false).FirstOrDefault(b => b.name.StartsWith("QuestOpt_")),
                "YenThao Q1 Talk step must not emit QuestOpt button");
            var talkBtn = dlg.GetComponentsInChildren<Button>(false)
                .First(b => b.GetComponentInChildren<TMP_Text>(true).text.Contains("Trò chuyện"));
            talkBtn.onClick.Invoke();
            yield return null;
            Assert.GreaterOrEqual(questSession.Machine.GetActiveStepIndex("Q1"), 1, "Clicking Trò chuyện on YenThao must advance Q1 Talk step");
            Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal, "Trò chuyện speaks and closes dialogue cleanly");

            questSession.Machine.OnNpcTalked("BachLuyen");
            questSession.Machine.OnNpcTalked("MocAn");
            questSession.Machine.OnAreaEntered("VK_VillageExit");
            Assert.AreEqual(NpcQuestMarker.TurnInQuestion, questSession.GetNpcMarker(NpcId.LamBa));

            motor.PlaceOnGround(new Vector2(lamPos.x + 0.5f, lamPos.y));
            yield return new WaitForFixedUpdate();
            uiRouter.OpenNpcDialogue(NpcId.LamBa);
            yield return null;
            var turnInBtn = dlg.GetComponentsInChildren<Button>(false).First(b => b.name == "QuestOpt_0");
            Assert.IsTrue(turnInBtn.GetComponentInChildren<TMP_Text>(true).text.Contains("Trả nhiệm vụ"));
            turnInBtn.onClick.Invoke();
            yield return null;
            Assert.IsTrue(questSession.Machine.IsQuestCompleted("Q1"));
            Assert.GreaterOrEqual(combat.PlayerLevel, 2);
            Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal, "Turning in Q1 must auto-close NPC dialogue");
            Assert.AreEqual(NpcQuestMarker.AvailableExclamation, questSession.GetNpcMarker(NpcId.LamBa));

            // Reopen LamBa -> Accept Q2 -> auto-closes -> teleport to CP16 -> interact with HV_Q2_SupplyRack -> Q2 advances
            uiRouter.OpenNpcDialogue(NpcId.LamBa);
            yield return null;
            var q2Btn = dlg.GetComponentsInChildren<Button>(false).First(b => b.name == "QuestOpt_0");
            Assert.IsTrue(q2Btn.GetComponentInChildren<TMP_Text>(true).text.Contains("Nhận nhiệm vụ"));
            q2Btn.onClick.Invoke();
            yield return null;
            Assert.IsTrue(questSession.Machine.IsQuestActive("Q2"));
            Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal, "Accepting Q2 must auto-close NPC dialogue");

            dev.TeleportToCheckpoint(16);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(worldInter.TryInteract("HV_Q2_SupplyRack", out _));
            Assert.GreaterOrEqual(questSession.Machine.GetActiveStepIndex("Q2"), 1);
        }

        [UnityTest]
        public IEnumerator WestExpansionInteractablesGateChestAnchorBossAndChatBubbleWork()
        {
            var dev = arena.GetComponent<BambooProbeDebugTools>();
            var worldInter = Object.FindAnyObjectByType<WorldInteractableSession>();
            var camCtrl = Object.FindAnyObjectByType<BambooProbeCamera>();
            Assert.IsNotNull(worldInter);
            Assert.IsNotNull(camCtrl);

            Assert.AreEqual(19, dev.Checkpoints.Length, "CombatArena must expose 19 checkpoints (0..18)");
            Assert.AreEqual("Loot · bãi Tây", dev.Checkpoints[15].label);
            Assert.AreEqual("Tương tác · Rương/NV", dev.Checkpoints[16].label);
            Assert.AreEqual("Cổng · Portal Tây", dev.Checkpoints[17].label);
            Assert.AreEqual("Boss · sân rộng", dev.Checkpoints[18].label);

            var boundsCol = GameObject.Find("CameraBounds").GetComponent<Collider2D>();
            Assert.LessOrEqual(boundsCol.bounds.min.x, -47f);
            Assert.GreaterOrEqual(boundsCol.bounds.max.x, 137f);

            Assert.IsTrue(worldInter.TryGetAnchorPosition("anchor_west_camp", out _));
            Assert.IsTrue(worldInter.TryGetAnchorPosition("HV_Q2_SupplyRack", out Vector3 rackPos));
            Assert.LessOrEqual(rackPos.x, -20f, "HV_Q2_SupplyRack must be located in West expansion");
            Assert.IsTrue(worldInter.TryGetAnchorPosition("chest_west_relic", out _));
            Assert.IsTrue(worldInter.TryGetAnchorPosition("gate_west_trial", out _));
            Assert.IsTrue(worldInter.TryGetAnchorPosition("exit_west_portal", out _));

            // SafeAnchor binds & heals
            worldInter.TryGetAnchorPosition("anchor_west_camp", out Vector3 campPos);
            motor.PlaceOnGround(new Vector2(campPos.x, campPos.y + 0.1f));
            yield return new WaitForFixedUpdate();
            combat.SetPlayerHpMpForProbe(10, 10);
            Assert.IsTrue(worldInter.TryInteract("anchor_west_camp", out _));
            Assert.AreEqual("anchor_west_camp", worldInter.BoundSafeAnchorId);
            Assert.AreEqual(combat.MaxHP, combat.PlayerHP);

            // Chest single-claim
            worldInter.TryGetAnchorPosition("chest_west_relic", out Vector3 chestPos);
            motor.PlaceOnGround(new Vector2(chestPos.x, chestPos.y + 0.1f));
            yield return new WaitForFixedUpdate();
            long goldBefore = economy.Gold;
            int stonesBefore = economy.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId);
            Assert.IsTrue(worldInter.TryInteract("chest_west_relic", out _));
            Assert.Greater(economy.Gold, goldBefore);
            Assert.Greater(economy.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId), stonesBefore);
            Assert.IsFalse(worldInter.TryInteract("chest_west_relic", out _), "Second chest claim must fail");

            // SpecialGate blocks when Q12 incomplete and toggles open via DevToggleGate
            worldInter.TryGetAnchorPosition("gate_west_trial", out Vector3 gatePos);
            motor.PlaceOnGround(new Vector2(gatePos.x, gatePos.y + 0.1f));
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(worldInter.IsGateOpen("gate_west_trial"));
            Assert.IsFalse(worldInter.TryInteract("gate_west_trial", out _));
            worldInter.DevToggleGate("gate_west_trial", true);
            Assert.IsTrue(worldInter.IsGateOpen("gate_west_trial"));
            Assert.IsTrue(worldInter.TryInteract("gate_west_trial", out _));

            // Canonical single Boss (Boss141 / arena-141) + wired NSO Object/Boss141 FX sprites + BossEncounter threat & reset
            var bosses = combat.Mobs.Where(m => m.view != null && m.view.Definition != null && m.view.Definition.boss).ToArray();
            Assert.AreEqual(1, bosses.Length, "CombatArena must contain exactly 1 canonical Boss");
            Assert.AreEqual("arena-141", bosses[0].view.Definition.id);
            int bossIdx = System.Array.IndexOf(combat.Mobs, bosses[0]);
            Assert.GreaterOrEqual(bossIdx, 0);

            var presenter = Object.FindAnyObjectByType<InteractablePresenter>();
            Assert.IsNotNull(presenter);
            using (var soPresenter = new UnityEditor.SerializedObject(presenter))
            {
                Assert.IsNotNull(soPresenter.FindProperty("chestSprite").objectReferenceValue);
                Assert.IsNotNull(soPresenter.FindProperty("gateSprite").objectReferenceValue);
                Assert.IsNotNull(soPresenter.FindProperty("safeAnchorSprite").objectReferenceValue);
                Assert.IsNotNull(soPresenter.FindProperty("supplyRackSprite").objectReferenceValue);
                Assert.Greater(soPresenter.FindProperty("fireRingFrames").arraySize, 0);
                Assert.Greater(soPresenter.FindProperty("meteorRingFrames").arraySize, 0);
                Assert.Greater(soPresenter.FindProperty("eruptionFrames").arraySize, 0);
                Assert.Greater(soPresenter.FindProperty("clawFrames").arraySize, 0);
                Assert.Greater(soPresenter.FindProperty("meteorImpactFrames").arraySize, 0);
            }
            Assert.IsTrue(presenter.GetComponentsInChildren<SpriteRenderer>(true).Any(r => r.sprite != null));

            Assert.IsNotNull(combat.BossEncounter);
            combat.AIEnabled = true;
            motor.PlaceOnGround(combat.Mobs[bossIdx].home + Vector2.left * 1.5f);
            yield return new WaitForFixedUpdate();
            combat.HurtMob(bossIdx, 200);
            Assert.IsTrue(combat.BossEncounter.ThreatByPlayer.TryGetValue("player", out int threat) && threat > 0);
            combat.BossEncounter.ResetEncounter();
            Assert.AreEqual(0, combat.BossEncounter.ThreatByPlayer.Count);
            Assert.AreEqual(combat.BossEncounter.MaxHp, combat.BossEncounter.CurrentHp);

            // Camera shake + PlayerSpeech bubble from Chat (snap camera to player via checkpoint)
            dev.TeleportToCheckpoint(0);
            yield return new WaitForFixedUpdate();
            camCtrl.TriggerShake(0.25f, 0.25f);
            Assert.IsTrue(camCtrl.IsShaking);

            uiRouter.OpenUtility(UtilityPopoverKind.Chat);
            yield return null;
            uiRouter.GetComponentsInChildren<TMP_InputField>().First(f => f.name == "EntryField").text = "Xin chào Tây Lộ";
            uiRouter.GetComponentsInChildren<Button>().First(b => b.name == "CommitEntry").onClick.Invoke();
            yield return null;
            yield return null;

            var playerSpeech = uiRouter.WorldHud.GetComponentsInChildren<Transform>(false)
                .FirstOrDefault(t => t.name == "PlayerSpeech");
            Assert.IsNotNull(playerSpeech, "PlayerSpeech bubble must appear in ArenaWorldHudOverlay");
            Assert.IsTrue(playerSpeech.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text.Contains("Xin chào Tây Lộ")));
            uiRouter.CloseAllModals();
        }
    }
}
#endif
