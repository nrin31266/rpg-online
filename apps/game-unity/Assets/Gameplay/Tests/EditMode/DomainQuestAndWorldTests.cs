using System.Linq;
using HuyenLo.Gameplay.Domain;
using NUnit.Framework;
using UnityEngine;

namespace HuyenLo.Gameplay.Domain.Tests
{
    public sealed class DomainQuestAndWorldTests
    {
        [Test]
        public void QuestJourneyMatchesTheThreeChapterEndings()
        {
            CollectionAssert.AreEqual(new[] { "Q7", "Q11", "Q12" },
                QuestCatalog.All.Where(q => QuestCatalog.EndsChapter(q.id)).Select(q => q.id));
            Assert.AreEqual(150, QuestCatalog.JourneyForTurnIn("Q9"));
            Assert.AreEqual(450, QuestCatalog.JourneyForTurnIn("Q11"));
            Assert.AreEqual(2700, QuestCatalog.All.Sum(q => QuestCatalog.JourneyForTurnIn(q.id)));
        }

        [Test]
        public void OnlineSealsRestoreInAnyOrderAndGateQ12()
        {
            var online = new QuestStateMachine(true);
            online.RestoreOnline("Q10", QuestState.Completed, 0, 3);
            Assert.IsFalse(online.TryAcceptQuest("Q12", 20, 2, out _));
            Assert.IsTrue(online.TryAcceptQuest("Q11", 15, 2, out _));
            online.RestoreOnline("Q11", QuestState.InProgress, 3, 0);
            online.OnPropInteracted("SealPlacement_3");
            Assert.AreEqual(4, online.Q11PlacedSealsMask);
            var restored = new QuestStateMachine(true);
            restored.RestoreOnline("Q11", QuestState.InProgress, online.GetActiveStepIndex("Q11"), 0, online.Q11PlacedSealsMask);
            restored.OnPropInteracted("SealPlacement_3");
            Assert.AreEqual(4, restored.GetActiveStepIndex("Q11"));
            restored.OnPropInteracted("SealPlacement_1");
            Assert.IsFalse(restored.TryTurnInQuest("Q11", 2, out _, out _));
            restored.OnPropInteracted("SealPlacement_2");
            Assert.AreEqual(7, restored.Q11PlacedSealsMask);
            Assert.IsTrue(restored.TryTurnInQuest("Q11", 2, out _, out _));
            Assert.IsFalse(restored.TryTurnInQuest("Q11", 2, out _, out _));
            Assert.IsFalse(restored.TryAcceptQuest("Q12", 16, 2, out _));
            Assert.IsTrue(restored.TryAcceptQuest("Q12", 17, 2, out _));
        }

        [TestCase(QuestState.InProgress)]
        [TestCase(QuestState.ReadyToTurnIn)]
        [TestCase(QuestState.Completed)]
        public void LegacyQ12IsPreservedWithoutSynthesizingQ11(QuestState state)
        {
            var online = new QuestStateMachine(true);
            online.RestoreOnline("Q10", QuestState.Completed, 0, 3);
            online.RestoreOnline("Q12", state, 1, 0);
            Assert.AreEqual(state, online.GetQuestState("Q12", 17));
            Assert.IsFalse(online.TryAcceptQuest("Q11", 17, 2, out _));
            Assert.IsFalse(online.IsQuestCompleted("Q11"));
            Assert.IsFalse(online.TryAcceptQuest("Q12", 17, 2, out _));

            var offline = new QuestStateMachine();
            offline.DevSetProgressBeforeQuest("Q11", 2);
            Assert.IsTrue(offline.TryAcceptQuest("Q11", 17, 2, out _));
            Assert.IsFalse(offline.TryAcceptQuest("Q12", 17, 2, out _));
        }

        [Test]
        public void OnlineRestoredProgressIsIndependentAndReadyDoesNotAutoTurnIn()
        {
            var journal = new QuestStateMachine(true);
            journal.RestoreOnline("Q9", QuestState.InProgress, 0, 0);
            journal.RestoreOnline("Q10", QuestState.InProgress, 0, 2);
            Assert.AreEqual(2, journal.GetStepProgress("Q10"));
            Assert.IsFalse(journal.TryTurnInQuest("Q10", 1, out _, out _));
            journal.RestoreOnline("Q10", QuestState.ReadyToTurnIn, 0, 3);
            Assert.IsFalse(journal.IsQuestCompleted("Q10"));
            Assert.IsTrue(journal.TryTurnInQuest("Q10", 1, out _, out _));
            Assert.IsFalse(journal.TryTurnInQuest("Q10", 1, out _, out _));
            Assert.IsTrue(journal.IsQuestActive("Q9"));
        }

        [TestCase("123")]
        [TestCase("132")]
        [TestCase("213")]
        [TestCase("231")]
        [TestCase("312")]
        [TestCase("321")]
        public void SealsAreIndependentAndIdempotent(string order)
        {
            var q = new QuestStateMachine();
            q.DevSetProgressBeforeQuest("Q11", 2);
            Assert.IsTrue(q.TryAcceptQuest("Q11", 15, 2, out _));
            q.OnItemCollected("q_nguyen_lieu_co_an", 4, "XichNhamCoc");
            q.OnNpcTalked("LamBa");
            q.OnNpcTalked("BachLuyen");
            int mask = 0;
            foreach (char seal in order)
            {
                q.OnPropInteracted("SealPlacement_" + seal);
                q.OnPropInteracted("SealPlacement_" + seal);
                mask |= 1 << (seal - '1');
                Assert.AreEqual(mask, q.Q11PlacedSealsMask);
            }
            Assert.IsTrue(q.TryTurnInQuest("Q11", 2, out _, out _));
            Assert.IsFalse(q.TryTurnInQuest("Q11", 2, out _, out _));
        }

        [Test]
        public void CatalogContainsQ1ThroughQ12WithCanonicalFlagsAndSentinel()
        {
            Assert.AreEqual(12, QuestCatalog.All.Length);
            for (int i = 1; i <= 12; i++)
            {
                var def = QuestCatalog.Get("Q" + i);
                Assert.IsNotNull(def);
                Assert.AreEqual(i, def.order);
                Assert.IsNotEmpty(def.title);
                Assert.Greater(def.steps.Length, 0);
            }

            Assert.IsTrue(QuestCatalog.Get("Q9").isOptional);
            Assert.IsFalse(QuestCatalog.Get("Q10").isOptional);
            Assert.AreEqual(QuestDefinition.ClassMentorNpcId, QuestCatalog.Get("Q6").turnInNpcId);
            Assert.AreEqual("PhongDu", QuestDefinition.ResolveNpcId(QuestDefinition.ClassMentorNpcId, 1));
            Assert.AreEqual("DiepLam", QuestDefinition.ResolveNpcId(QuestDefinition.ClassMentorNpcId, 2));
            Assert.IsNull(QuestDefinition.ResolveNpcId(QuestDefinition.ClassMentorNpcId, 0));
        }

        [Test]
        public void FullQ1ToQ12MainLineQ6NonBlockingMpTutorialQ9OptionalAndQ12BossWorkEndToEnd()
        {
            var q = new QuestStateMachine();

            // Q1 available at Lv1 from LamBa; Q2 locked
            Assert.AreEqual(QuestState.Available, q.GetQuestState("Q1", 1));
            Assert.AreEqual(QuestState.Locked, q.GetQuestState("Q2", 2));
            Assert.AreEqual(NpcQuestMarker.AvailableExclamation, q.GetNpcMarker("LamBa", 1, 0));

            Assert.IsTrue(q.TryAcceptQuest("Q1", 1, 0, out _));
            Assert.AreEqual(NpcQuestMarker.ActiveStepExclamation, q.GetNpcMarker("YenThao", 1, 0));
            q.OnNpcTalked("MocAn");
            q.OnNpcTalked("MocAn");
            Assert.AreEqual(NpcQuestMarker.None, q.GetNpcMarker("MocAn", 1, 0));
            q.OnNpcTalked("BachLuyen");
            q.OnNpcTalked("YenThao");
            Assert.AreEqual(QuestState.ReadyToTurnIn, q.GetQuestState("Q1", 1));
            Assert.AreEqual(NpcQuestMarker.TurnInQuestion, q.GetNpcMarker("LamBa", 1, 0));
            StringAssert.Contains("Quay về gặp Lâm Bá", q.GetActiveTrackerSummary(0));

            Assert.IsTrue(q.TryTurnInQuest("Q1", 0, out var r1, out _));
            Assert.AreEqual(2, r1.catchUpTargetLevel);
            Assert.AreEqual(60, r1.gold);

            // Q2: Interact HV_Q2_SupplyRack + Collect q_vai_boc_chuoi -> Lv3 + 90 Gold
            Assert.IsTrue(q.TryAcceptQuest("Q2", 2, 0, out _));
            q.OnPropInteracted("HV_Q2_SupplyRack");
            q.OnItemCollected("q_vai_boc_chuoi", 1, mapId: "ThanhTrucVien");
            Assert.IsTrue(q.TryTurnInQuest("Q2", 0, out var r2, out _));
            Assert.AreEqual(3, r2.catchUpTargetLevel);
            Assert.AreEqual(90, r2.gold);

            // Q3: Equip Khuyet Nhan Kiem + kill 3 dummies (arena-0) -> 0 EXP
            Assert.IsTrue(q.TryAcceptQuest("Q3", 3, 0, out _));
            q.OnItemEquipped("wpn_khuyet_nhan_kiem");
            for (int i = 0; i < 3; i++) q.OnMobKilled("arena-0", false, false, mapId: "ThanhTrucVien");
            Assert.IsTrue(q.TryTurnInQuest("Q3", 0, out var r3, out _));
            Assert.AreEqual(0, r3.exp);

            // Q4: Collect 3 q_nam_suong -> Lv4 + 50 Gold + arm_1_hac_giap (guaranteed quest armor reward)
            Assert.IsTrue(q.TryAcceptQuest("Q4", 3, 0, out _));
            q.OnActionTriggered("BuyFood");
            q.OnActionTriggered("UseFood");
            q.OnItemCollected("q_nam_suong", 3, mapId: "SuongHoaNguyen");
            Assert.AreEqual(NpcQuestMarker.TurnInQuestion, q.GetNpcMarker("YenThao", 3, 0));
            Assert.IsTrue(q.TryTurnInQuest("Q4", 0, out var r4, out _));
            Assert.AreEqual(4, r4.catchUpTargetLevel);
            Assert.AreEqual(50, r4.gold);
            CollectionAssert.Contains(r4.itemIds, "arm_1_hac_giap");

            // Q5: Equip arm_1_hac_giap + BuyHp + BuyMp + kill 6 arena-178 -> Lv5 + 80 Gold
            Assert.IsTrue(q.TryAcceptQuest("Q5", 4, 0, out _));
            q.OnItemEquipped("arm_1_hac_giap");
            Assert.AreEqual(1, q.GetActiveStepIndex("Q5"));
            Assert.AreEqual(NpcQuestMarker.ActiveStepExclamation, q.GetNpcMarker("YenThao", 4, 0));
            q.OnPotionPurchase("pot_mp_1", 2);
            q.OnPotionPurchase("pot_hp_1", 1);
            Assert.AreEqual(1, q.GetStepProgress("Q5"));
            q.OnPotionPurchase("pot_hp_1", 1);
            for (int i = 0; i < 6; i++) q.OnMobKilled("arena-178", false, false, mapId: "SuongHoaNguyen");
            Assert.IsTrue(q.TryTurnInQuest("Q5", 0, out var r5, out _));
            Assert.AreEqual(5, r5.catchUpTargetLevel);
            Assert.AreEqual(80, r5.gold);

            // Q6: Talk DiepLam FIRST then PhongDu (reverse order allowed!), choose Bow, equip bow, learn manual, allocate attr, finish training and hunting with S1.
            // Must turn in at DiepLam (-1 mentor resolver) WITHOUT needing UseMpPotion!
            Assert.IsTrue(q.TryAcceptQuest("Q6", 5, 0, out _));
            Assert.AreEqual(NpcQuestMarker.ActiveStepExclamation, q.GetNpcMarker("DiepLam", 5, 0));
            Assert.AreEqual(NpcQuestMarker.ActiveStepExclamation, q.GetNpcMarker("PhongDu", 5, 0));
            q.OnNpcTalked("DiepLam");
            Assert.AreEqual(NpcQuestMarker.None, q.GetNpcMarker("DiepLam", 5, 0));
            Assert.AreEqual(NpcQuestMarker.ActiveStepExclamation, q.GetNpcMarker("PhongDu", 5, 0));
            q.OnNpcTalked("PhongDu");
            Assert.AreEqual(2, q.GetActiveStepIndex("Q6"));

            q.OnActionTriggered("ChooseClassBow");
            Assert.AreEqual(2, q.SelectedClassId);
            Assert.IsTrue(q.MpPotionTutorialArmed);
            Assert.IsFalse(q.MpPotionTutorialCompleted);

            q.OnItemEquipped("wpn_cung_1_linh_vu");
            q.OnActionTriggered("LearnIntroManual");
            q.OnActionTriggered("AllocateAttribute");
            q.OnActionTriggered("CastIntroSkill");
            q.OnMobKilled("arena-0", false, false, "ThanhTrucVien", 1);
            q.OnMobKilled("arena-0", false, false, "Sandbox", 4);
            Assert.AreEqual(0, q.GetStepProgress("Q6"));
            for (int i = 0; i < 2; i++) q.OnMobKilled("arena-0", false, false, "ThanhTrucVien", 4);
            for (int i = 0; i < 4; i++) q.OnMobKilled("arena-178", false, false, "SuongHoaNguyen", 4);
            Assert.AreEqual(QuestState.ReadyToTurnIn, q.GetQuestState("Q6", 5));
            Assert.AreEqual(NpcQuestMarker.TurnInQuestion, q.GetNpcMarker("DiepLam", 5, 2));
            Assert.AreEqual(NpcQuestMarker.None, q.GetNpcMarker("PhongDu", 5, 2));
            Assert.IsTrue(q.TryTurnInQuest("Q6", 2, out var r6, out _));
            Assert.IsTrue(q.IsQuestCompleted("Q6"));
            Assert.IsFalse(q.MpPotionTutorialCompleted, "Q6 must complete without blocking on MP potion tutorial");
            CollectionAssert.Contains(r6.unlocksAreaIds, "TrucAnhLam");

            // Later MP potion consumption completes onboarding once
            q.OnActionTriggered("UseMpPotion");
            Assert.IsTrue(q.MpPotionTutorialCompleted);

            // Q7: Enhance ring + equip -> 500 EXP
            Assert.IsTrue(q.TryAcceptQuest("Q7", 7, 2, out _));
            q.OnActionTriggered("EnhanceRingPlus1");
            q.OnItemEquipped("ring_1_thanh_phong");
            Assert.IsTrue(q.TryTurnInQuest("Q7", 2, out var r7, out _));
            Assert.AreEqual(500, r7.exp);
            Assert.AreEqual(0, r7.catchUpTargetLevel);

            // Q8: Collect 3 q_dau_troc_khi BEFORE Linh Bien kill counts
            Assert.IsTrue(q.TryAcceptQuest("Q8", 8, 2, out _));
            q.OnMobKilled("arena-131", isLinhBien: true, isBoss: false, mapId: "TrucAnhLam");
            Assert.AreEqual(0, q.GetActiveStepIndex("Q8"), "Early Linh Bien kill during collect step must not credit step 2");
            q.OnItemCollected("q_dau_troc_khi", 3, mapId: "TrucAnhLam");
            Assert.AreEqual(1, q.GetActiveStepIndex("Q8"));
            q.OnMobKilled("arena-131", isLinhBien: false, isBoss: false, mapId: "TrucAnhLam");
            Assert.AreEqual(QuestState.InProgress, q.GetQuestState("Q8", 8), "Normal mob must not complete Linh Bien objective");
            q.OnMobKilled("arena-131", isLinhBien: true, isBoss: false, mapId: "TrucAnhLam");
            Assert.IsTrue(q.TryTurnInQuest("Q8", 2, out var r8, out _));
            Assert.AreEqual(1000, r8.exp);
            Assert.AreEqual(0, r8.catchUpTargetLevel);
            Assert.AreEqual("man_tam_tinh_cung_pho", r8.classRewardManualBowItemId);

            // Q9 (optional) & Q10 can run in parallel at Lv13 without Q9 blocking Q10
            Assert.AreEqual(QuestState.Available, q.GetQuestState("Q9", 13));
            Assert.AreEqual(QuestState.Available, q.GetQuestState("Q10", 13));
            Assert.AreEqual(13, QuestCatalog.Get("Q10").requiredLevel);
            Assert.IsTrue(q.TryAcceptQuest("Q10", 13, 2, out _));
            Assert.IsTrue(q.TryAcceptQuest("Q9", 13, 2, out _));
            Assert.IsTrue(q.Q9OptionalStarted);
            StringAssert.Contains("[Tùy chọn]", q.GetActiveTrackerSummary(2));

            q.OnItemCollected("q_vat_chung_doat_mach", 2, "XichNhamCoc");
            Assert.AreEqual(0, q.GetStepProgress("Q10"));
            q.OnItemCollected("q_vat_chung_doat_mach", 2, "BachVanNhai");
            q.OnItemCollected("q_vat_chung_doat_mach", 2, "BachVanNhai");
            Assert.AreEqual(0, q.GetStepProgress("Q10"));
            q.OnItemCollected("q_vat_chung_doat_mach", 2, "XichNhamCoc");
            Assert.IsTrue(q.TryTurnInQuest("Q10", 2, out var r10, out _));
            Assert.AreEqual(2000, r10.exp);
            Assert.AreEqual(0, r10.catchUpTargetLevel);

            q.OnActionTriggered("CompletePvpMatch");
            Assert.IsTrue(q.TryTurnInQuest("Q9", 2, out var r9, out _));
            Assert.AreEqual(1350, r9.exp);
            Assert.AreEqual(0, r9.catchUpTargetLevel);
            Assert.AreEqual(200, r9.gold);

            // Q11: 4 Materials -> LamBa -> BachLuyen -> 3 seals in arbitrary order -> 3000 EXP + Rare III Bow
            Assert.IsTrue(q.TryAcceptQuest("Q11", 15, 2, out _));
            q.OnItemCollected("q_nguyen_lieu_co_an", 4, mapId: "XichNhamCoc");
            q.OnNpcTalked("LamBa");
            q.OnNpcTalked("BachLuyen");
            q.OnPropInteracted("SealPlacement_3");
            q.OnPropInteracted("SealPlacement_1");
            q.OnPropInteracted("SealPlacement_2");
            Assert.AreEqual(7, q.Q11PlacedSealsMask);
            Assert.IsTrue(q.TryTurnInQuest("Q11", 2, out var r11, out _));
            Assert.AreEqual(3000, r11.exp);
            Assert.AreEqual(0, r11.catchUpTargetLevel);
            Assert.AreEqual("wpn_cung_3_tru_ta", r11.classRewardBowItemId);

            // Q12: Enter CoAnCamDia -> 6 arena-218 -> arena-141 Boss -> 1000 Gold
            Assert.AreEqual(QuestState.Locked, q.GetQuestState("Q12", 16));
            Assert.IsTrue(q.TryAcceptQuest("Q12", 17, 2, out _));
            q.OnAreaEntered("CoAnCamDia");
            for (int i = 0; i < 6; i++) q.OnMobKilled("arena-218", false, false, mapId: "CoAnCamDia");
            q.OnMobKilled("arena-141", false, isBoss: true, mapId: "CoAnCamDia");
            Assert.IsTrue(q.TryTurnInQuest("Q12", 2, out var r12, out _));
            Assert.AreEqual(1000, r12.gold);
            Assert.AreEqual(0, r12.exp);
        }

        [Test]
        public void NpcMenuOrderingPrioritizesTurnInThenAcceptThenActiveAction()
        {
            var q = new QuestStateMachine();
            Assert.IsTrue(q.TryAcceptQuest("Q1", 1, 0, out _));
            q.OnNpcTalked("YenThao");
            q.OnNpcTalked("BachLuyen");
            q.OnNpcTalked("MocAn");
            Assert.IsTrue(q.TryTurnInQuest("Q1", 0, out _, out _));

            Assert.IsTrue(q.TryAcceptQuest("Q2", 2, 0, out _));
            q.OnPropInteracted("HV_Q2_SupplyRack");
            q.OnItemCollected("q_vai_boc_chuoi", 1, mapId: "ThanhTrucVien");
            Assert.IsTrue(q.TryTurnInQuest("Q2", 0, out _, out _));

            Assert.IsTrue(q.TryAcceptQuest("Q3", 3, 0, out _));
            q.OnItemEquipped("wpn_khuyet_nhan_kiem");
            for (int i = 0; i < 3; i++) q.OnMobKilled("arena-0", false, false, mapId: "ThanhTrucVien");
            // Now Q3 is ReadyToTurnIn at BachLuyen; Q4 is still Locked until Q3 completes.
            var options = q.GetNpcQuestMenuOptions("BachLuyen", 3, 0);
            Assert.AreEqual(1, options.Count);
            Assert.AreEqual(QuestNpcMenuOptionKind.TurnInQuest, options[0].Kind);
            Assert.AreEqual("Q3", options[0].QuestId);

            // Turn in Q3 -> Q4 becomes Available at YenThao; Q5 stays Locked
            Assert.IsTrue(q.TryTurnInQuest("Q3", 0, out _, out _));
            options = q.GetNpcQuestMenuOptions("YenThao", 3, 0);
            Assert.AreEqual(QuestNpcMenuOptionKind.AcceptQuest, options[0].Kind);
            Assert.AreEqual("Q4", options[0].QuestId);

            // Collect Q4 -> TurnInQuest at YenThao; Accept Q5 + equip armor -> BuyHp QuestAction appears at YenThao
            Assert.IsTrue(q.TryAcceptQuest("Q4", 3, 0, out _));
            q.OnActionTriggered("BuyFood");
            q.OnActionTriggered("UseFood");
            q.OnItemCollected("q_nam_suong", 3, mapId: "SuongHoaNguyen");
            options = q.GetNpcQuestMenuOptions("YenThao", 3, 0);
            Assert.AreEqual(QuestNpcMenuOptionKind.TurnInQuest, options[0].Kind);
            Assert.AreEqual("Q4", options[0].QuestId);
            Assert.IsTrue(q.TryTurnInQuest("Q4", 0, out _, out _));

            Assert.IsTrue(q.TryAcceptQuest("Q5", 4, 0, out _));
            q.OnItemEquipped("arm_1_hac_giap");
            options = q.GetNpcQuestMenuOptions("YenThao", 4, 0);
            Assert.AreEqual(QuestNpcMenuOptionKind.QuestAction, options[0].Kind);
            Assert.AreEqual("BuyHp", options[0].ActionId);
        }

        [Test]
        public void WorldInteractablesEnforceRangeGateLockChestSingleClaimSafeAnchorAndQuestProp()
        {
            var q = new QuestStateMachine();
            var registry = new WorldInteractableRegistry();

            registry.Register(new WorldInteractableDef
            {
                id = "XN_HuyenMon_Outer",
                kind = WorldInteractableKind.SpecialGate,
                displayName = "Huyền Môn",
                position = new Vector2(177.5f, 2.25f),
                targetMapId = "CoAnCamDia",
                targetAnchorPosition = new Vector2(4f, 2.25f),
                requiredMinLevel = 17,
                requiredCompletedQuestId = "Q11"
            });
            registry.Register(new WorldInteractableDef
            {
                id = "Chest_Ruins_01",
                kind = WorldInteractableKind.Chest,
                displayName = "Rương Cổ Ấn",
                position = new Vector2(173.5f, 2.25f),
                rewardItemId = "mat_huyen_tinh_thach",
                rewardQuantity = 2,
                rewardGold = 150
            });
            registry.Register(new WorldInteractableDef
            {
                id = "Anchor_Campsite",
                kind = WorldInteractableKind.SafeAnchor,
                displayName = "Bia An Toàn",
                position = new Vector2(166.5f, 2.25f),
                grantsSafeHeal = true
            });
            registry.Register(new WorldInteractableDef
            {
                id = "HV_Q2_SupplyRack",
                kind = WorldInteractableKind.QuestProp,
                displayName = "Giá Vật Dụng",
                position = new Vector2(170.0f, 2.25f),
                requiredActiveQuestId = "Q2",
                rewardItemId = "q_vai_boc_chuoi",
                rewardQuantity = 1
            });

            // Range guard (> 2.0u fails)
            Assert.IsFalse(registry.EvaluateInteraction("Anchor_Campsite", new Vector2(163.0f, 2.25f), 20, q.IsQuestCompleted, q.IsQuestActive, out var outOfRange));
            Assert.IsFalse(outOfRange.blocked);

            // SafeAnchor binds respawn & safe heal
            Assert.IsTrue(registry.EvaluateInteraction("Anchor_Campsite", new Vector2(167.2f, 2.25f), 5, q.IsQuestCompleted, q.IsQuestActive, out var anchorOut));
            Assert.AreEqual("Anchor_Campsite", anchorOut.boundSafeAnchorId);
            Assert.IsTrue(anchorOut.safeHealApplied);

            // Chest single-claim
            Assert.IsTrue(registry.EvaluateInteraction("Chest_Ruins_01", new Vector2(173.0f, 2.25f), 5, q.IsQuestCompleted, q.IsQuestActive, out var chest1));
            Assert.AreEqual("mat_huyen_tinh_thach", chest1.grantedItemId);
            Assert.AreEqual(2, chest1.grantedQuantity);
            Assert.AreEqual(150, chest1.grantedGold);
            Assert.IsFalse(registry.EvaluateInteraction("Chest_Ruins_01", new Vector2(173.0f, 2.25f), 5, q.IsQuestCompleted, q.IsQuestActive, out var chest2));
            Assert.IsTrue(chest2.blocked);

            // QuestProp requires Q2 active
            Assert.IsFalse(registry.EvaluateInteraction("HV_Q2_SupplyRack", new Vector2(170.0f, 2.25f), 2, q.IsQuestCompleted, q.IsQuestActive, out var propBlocked));
            Assert.IsTrue(propBlocked.blocked);
            Assert.IsTrue(q.TryAcceptQuest("Q1", 1, 0, out _));
            q.OnNpcTalked("YenThao"); q.OnNpcTalked("BachLuyen"); q.OnNpcTalked("MocAn");
            Assert.IsTrue(q.TryTurnInQuest("Q1", 0, out _, out _));
            Assert.IsTrue(q.TryAcceptQuest("Q2", 2, 0, out _));
            Assert.IsTrue(registry.EvaluateInteraction("HV_Q2_SupplyRack", new Vector2(170.0f, 2.25f), 2, q.IsQuestCompleted, q.IsQuestActive, out var propOk));
            Assert.AreEqual("q_vai_boc_chuoi", propOk.grantedItemId);

            // SpecialGate locked bounce-back -> unlocked pass once Q11 completed & Lv >= 17
            bool q11Done = false;
            Assert.IsFalse(registry.EvaluateInteraction("XN_HuyenMon_Outer", new Vector2(177.0f, 2.25f), 17, id => id == "Q11" && q11Done, q.IsQuestActive, out var gateLocked));
            Assert.IsTrue(gateLocked.blocked);
            StringAssert.Contains("Q11", gateLocked.reason);

            q11Done = true;
            Assert.IsFalse(registry.EvaluateInteraction("XN_HuyenMon_Outer", new Vector2(177.0f, 2.25f), 16, id => id == "Q11" && q11Done, q.IsQuestActive, out var gateLowLv));
            Assert.IsTrue(gateLowLv.blocked);

            Assert.IsTrue(registry.EvaluateInteraction("XN_HuyenMon_Outer", new Vector2(177.0f, 2.25f), 17, id => id == "Q11" && q11Done, q.IsQuestActive, out var gateOpen));
            Assert.AreEqual("CoAnCamDia", gateOpen.teleportMapId);

            // EdgeExit transition
            registry.Register(new WorldInteractableDef
            {
                id = "VK_WestExit",
                kind = WorldInteractableKind.EdgeExit,
                displayName = "Thanh Trúc Viện",
                position = new Vector2(1.1f, 2.25f),
                targetMapId = "ThanhTrucVien",
                targetAnchorPosition = new Vector2(4.0f, 2.25f)
            });
            Assert.IsTrue(registry.EvaluateInteraction("VK_WestExit", new Vector2(1.5f, 2.25f), 1, q.IsQuestCompleted, q.IsQuestActive, out var exitOut));
            Assert.AreEqual("ThanhTrucVien", exitOut.teleportMapId);
        }

        [Test]
        public void DevSetProgressBeforeQuestPreparesPrereqsWithoutForcingOptionalQ9()
        {
            var q = new QuestStateMachine();

            q.DevSetProgressBeforeQuest("Q5", 0);
            Assert.IsTrue(q.IsQuestCompleted("Q1"));
            Assert.IsTrue(q.IsQuestCompleted("Q4"));
            Assert.AreEqual(QuestState.Available, q.GetQuestState("Q5", 4));
            Assert.AreEqual(QuestState.Locked, q.GetQuestState("Q6", 5));

            q.DevSetProgressBeforeQuest("Q11", 2);
            Assert.IsTrue(q.IsQuestCompleted("Q8"));
            Assert.IsTrue(q.IsQuestCompleted("Q10"));
            Assert.IsFalse(q.IsQuestCompleted("Q9"), "Optional Q9 must stay optional when jumping to Q11");
            Assert.AreEqual(QuestState.Available, q.GetQuestState("Q9", 15));
            Assert.AreEqual(QuestState.Available, q.GetQuestState("Q11", 15));
            Assert.AreEqual(2, q.SelectedClassId);
        }
    }
}
