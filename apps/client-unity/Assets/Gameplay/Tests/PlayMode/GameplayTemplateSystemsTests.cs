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

            dev.TeleportToCheckpoint(16);
            yield return new WaitForFixedUpdate();
            yield return null;

            economy.DevApplyPresetProfile(DevProfileId.FreshLv20);
            var drop = loot.SpawnDebugDrop(motor.Position, "mat_huyen_tinh_thach", 1, goldAmount: 0, rarityIndex: 1);
            Assert.IsNotNull(drop);
            yield return null;
            Assert.GreaterOrEqual(lootPresenter.ActiveVisualCount, 1);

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
            Assert.AreEqual(NpcQuestMarker.AvailableExclamation, questSession.GetNpcMarker(NpcId.LamBa));

            var lamPos = arena.Npcs[(int)NpcId.LamBa].view.transform.position;
            motor.PlaceOnGround(new Vector2(lamPos.x + 0.5f, lamPos.y));
            yield return new WaitForFixedUpdate();

            uiRouter.OpenNpcDialogue(NpcId.LamBa);
            yield return null;
            var dlg = uiRouter.GetComponentInChildren<ArenaNpcDialogueWindow>(false);
            var qOpt0 = dlg.GetComponentsInChildren<Button>(false).FirstOrDefault(b => b.name == "QuestOpt_0");
            var nAct0 = dlg.GetComponentsInChildren<Button>(false).FirstOrDefault(b => b.name == "NpcAction_0");
            Assert.IsNotNull(qOpt0, "QuestOpt_0 must be prepended in NPC dialogue");
            Assert.IsNotNull(nAct0, "Existing NpcAction_0 service button must remain intact");

            qOpt0.onClick.Invoke();
            yield return null;
            Assert.AreEqual(QuestState.InProgress, questSession.Machine.GetQuestState("Q1", combat.PlayerLevel));

            questSession.Machine.OnNpcTalked("YenThao");
            questSession.Machine.OnNpcTalked("BachLuyen");
            questSession.Machine.OnNpcTalked("MocAn");
            questSession.Machine.OnAreaEntered("VK_VillageExit");
            Assert.AreEqual(NpcQuestMarker.TurnInQuestion, questSession.GetNpcMarker(NpcId.LamBa));

            uiRouter.OpenNpcDialogue(NpcId.LamBa);
            yield return null;
            dlg.GetComponentsInChildren<Button>(false).First(b => b.name == "QuestOpt_0").onClick.Invoke();
            yield return null;
            Assert.IsTrue(questSession.Machine.IsQuestCompleted("Q1"));
            Assert.GreaterOrEqual(combat.PlayerLevel, 2);
            Assert.AreEqual(NpcQuestMarker.AvailableExclamation, questSession.GetNpcMarker(NpcId.LamBa));

            // Accept Q2 -> interact with HV_Q2_SupplyRack -> Q2 advances
            dlg.GetComponentsInChildren<Button>(false).First(b => b.name == "QuestOpt_0").onClick.Invoke();
            yield return null;
            Assert.IsTrue(questSession.Machine.IsQuestActive("Q2"));
            uiRouter.CloseAllModals();

            dev.TeleportToCheckpoint(17);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(worldInter.TryInteract("HV_Q2_SupplyRack", out _));
            Assert.GreaterOrEqual(questSession.Machine.GetActiveStepIndex("Q2"), 1);
        }

        [UnityTest]
        public IEnumerator EastExpansionInteractablesGateChestAnchorBossAndChatBubbleWork()
        {
            var dev = arena.GetComponent<BambooProbeDebugTools>();
            var worldInter = Object.FindAnyObjectByType<WorldInteractableSession>();
            var camCtrl = Object.FindAnyObjectByType<BambooProbeCamera>();
            Assert.IsNotNull(worldInter);
            Assert.IsNotNull(camCtrl);

            Assert.AreEqual(19, dev.Checkpoints.Length, "CombatArena must expose 19 checkpoints (0..18)");
            var boundsCol = GameObject.Find("CameraBounds").GetComponent<Collider2D>();
            Assert.GreaterOrEqual(boundsCol.bounds.max.x, 185f);

            // SafeAnchor binds & heals
            motor.PlaceOnGround(new Vector2(166.5f, 2.3f));
            yield return new WaitForFixedUpdate();
            combat.SetPlayerHpMpForProbe(10, 10);
            Assert.IsTrue(worldInter.TryInteract("anchor_east_camp", out _));
            Assert.AreEqual("anchor_east_camp", worldInter.BoundSafeAnchorId);
            Assert.AreEqual(combat.MaxHP, combat.PlayerHP);

            // Chest single-claim
            motor.PlaceOnGround(new Vector2(173.5f, 2.3f));
            yield return new WaitForFixedUpdate();
            long goldBefore = economy.Gold;
            int stonesBefore = economy.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId);
            Assert.IsTrue(worldInter.TryInteract("chest_east_relic", out _));
            Assert.Greater(economy.Gold, goldBefore);
            Assert.Greater(economy.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId), stonesBefore);
            Assert.IsFalse(worldInter.TryInteract("chest_east_relic", out _), "Second chest claim must fail");

            // SpecialGate blocks when Q12 incomplete and toggles open via DevToggleGate
            motor.PlaceOnGround(new Vector2(177.5f, 2.3f));
            yield return new WaitForFixedUpdate();
            Assert.IsFalse(worldInter.IsGateOpen("gate_east_trial"));
            Assert.IsFalse(worldInter.TryInteract("gate_east_trial", out _));
            worldInter.DevToggleGate("gate_east_trial", true);
            Assert.IsTrue(worldInter.IsGateOpen("gate_east_trial"));
            Assert.IsTrue(worldInter.TryInteract("gate_east_trial", out _));

            // BossEncounter records ActualHpLost threat and resets cleanly
            int bossIdx = System.Array.FindIndex(combat.Mobs, m => m.view != null && m.view.Definition != null && m.view.Definition.boss);
            Assert.GreaterOrEqual(bossIdx, 0);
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
            uiRouter.GetComponentsInChildren<TMP_InputField>().First(f => f.name == "EntryField").text = "Xin chào Đông Lộ";
            uiRouter.GetComponentsInChildren<Button>().First(b => b.name == "CommitEntry").onClick.Invoke();
            yield return null;
            yield return null;

            var playerSpeech = uiRouter.WorldHud.GetComponentsInChildren<Transform>(false)
                .FirstOrDefault(t => t.name == "PlayerSpeech");
            Assert.IsNotNull(playerSpeech, "PlayerSpeech bubble must appear in ArenaWorldHudOverlay");
            Assert.IsTrue(playerSpeech.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text.Contains("Xin chào Đông Lộ")));
            uiRouter.CloseAllModals();
        }
    }
}
#endif
