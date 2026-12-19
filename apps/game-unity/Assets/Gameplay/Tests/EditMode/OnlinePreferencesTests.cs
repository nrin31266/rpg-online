using HuyenLo.Probes;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Network;
using HuyenLo.Probes.UI;
using NUnit.Framework;
using UnityEngine;

namespace HuyenLo.Gameplay.Domain.Tests
{
    public sealed class ManualStrikeTests
    {
        [Test]
        public void WalkOnceWaitForAuthorityAndNeverRepeat()
        {
            var strike = new ManualStrike();
            Assert.True(strike.Begin(0, 5, 17, 0, 0, 0));
            ManualStrike.Step Step(float t, float x, float confirmed) => strike.Advance(t, 0, 5, 17,
                Vector2.right * x, Vector2.right * confirmed, Vector2.right * 3, false);
            Assert.AreEqual(ManualStrike.Step.Walk, Step(0, 0, 0));
            Assert.AreEqual(ManualStrike.Step.Walk, Step(.2f, 1, .4f));
            Assert.AreEqual(ManualStrike.Step.Wait, Step(.4f, 2, 1));
            Assert.AreEqual(ManualStrike.Step.Cast, Step(.5f, 2, 2));
            Assert.AreEqual(ManualStrike.Step.Cancel, Step(.6f, 2, 2));
        }

        [Test]
        public void ShortBufferAndCancelConditions()
        {
            var strike = new ManualStrike();
            Assert.False(strike.Begin(0, 1, 1, 0, .19f, 0));
            Assert.True(strike.Begin(0, 1, 1, 0, .14f, 0));
            Assert.AreEqual(ManualStrike.Step.Wait, strike.Advance(.1f, .14f, 1, 1, default, default, Vector2.right, false));
            Assert.AreEqual(ManualStrike.Step.Cast, strike.Advance(.15f, .14f, 1, 1, default, default, Vector2.right, false));
            void Cancel(float t, float x, float y = 0, int life = 1, bool moving = false)
            {
                strike.Begin(0, 1, 1, 0, 0, 0);
                Assert.AreEqual(ManualStrike.Step.Cancel, strike.Advance(t, 0, 1, life, default, default,
                    new Vector2(x,y), moving));
                Assert.False(strike.Active);
            }
            Cancel(.36f, 2);
            Cancel(1.61f, 1);
            Cancel(0, 6);
            Cancel(0, 2, .5f);
            Cancel(0, 1, life: 2);
            Cancel(0, 2, moving: true);
        }
    }

    public sealed class OnlinePickupFocusTests
    {
        static GroundItem Drop(string id, float x, long unlock = 0, long expires = 60) =>
            new GroundItem { id = id, position = Vector2.right * x, unlock = unlock, expires = expires };

        [Test]
        public void OwnedLootBeatsAFartherAutomaticMobButNotAPinOrCloserNpc()
        {
            var focus = new OnlinePickupFocus();
            var drop = Drop("mine", .8f);
            drop.owned = true;
            focus.Consider(drop, Vector2.zero, 10);
            Assert.True(focus.WinsProximity(true, 1, 1));
            Assert.False(focus.WinsProximity(true, 0, 1));
            Assert.False(focus.WinsProximity(true, 1, .5f));
            Assert.False(focus.WinsProximity(false, 1, 1));
            Assert.True(focus.WinsProximity(false, float.PositiveInfinity, float.PositiveInfinity));
        }

        [Test]
        public void NearestAvailableDropWinsAtTheRangeBoundary()
        {
            var focus = new OnlinePickupFocus();
            focus.Consider(Drop("locked", 0, unlock: 11), Vector2.zero, 10);
            focus.Consider(Drop("expired", 0, expires: 10), Vector2.zero, 10);
            focus.Consider(Drop("far", 1.51f), Vector2.zero, 10);
            Assert.That(focus.Id, Is.Null);
            focus.Consider(Drop("edge", 1.5f, unlock: 10), Vector2.zero, 10);
            Assert.That(focus.Id, Is.EqualTo("edge"));
            focus.Consider(Drop("near", .6f), Vector2.zero, 10);
            Assert.That(focus.Id, Is.EqualTo("near"));
        }

        [Test]
        public void HuntingIgnoresPublicDropsEvenAfterProtectionExpires()
        {
            var focus = new OnlinePickupFocus();
            var owned = Drop("mine", 3.5f);
            owned.owned = true;
            var other = Drop("other", .25f, unlock: 1);
            focus.Consider(other, Vector2.zero, 10, hunting: true);
            focus.Consider(owned, Vector2.left * .01f, 10, hunting: true);
            focus.Consider(owned, Vector2.zero, 60, hunting: true);
            Assert.That(focus.Id, Is.Null);
            focus.Consider(owned, Vector2.zero, 10, hunting: true);
            focus.Consider(other, Vector2.zero, 10, hunting: true);
            Assert.That(focus.Id, Is.EqualTo("mine"));
            Assert.That(focus.Matches(owned, Vector2.zero, 10), Is.False);
            Assert.That(focus.Matches(owned, Vector2.right * 2, 10), Is.True);
            focus.Consider(other, Vector2.zero, 10);
            Assert.That(focus.Id, Is.EqualTo("other"));
        }

        [Test]
        public void PressDoesNotSwitchToAnotherInstanceAtTheSamePosition()
        {
            var focus = new OnlinePickupFocus();
            var item = Drop("original", .5f);
            focus.Consider(item, Vector2.zero, 1);
            focus.Consider(Drop("second", .5f), Vector2.zero, 1);
            Assert.That(focus.Matches(item, Vector2.zero, 1), Is.True);
            Assert.That(focus.Matches(Drop("second", .5f), Vector2.zero, 1), Is.False);
            Assert.That(focus.Matches(item, Vector2.zero, 60), Is.False);
            Assert.That(focus.Matches(item, Vector2.left * 2, 1), Is.False);
            item.removed = true;
            Assert.That(focus.Matches(item, Vector2.zero, 1), Is.False);
        }
    }

    public sealed class OnlinePreferencesTests
    {
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void SkillChoiceSurvivesMapAdmissionsButRequiresLearnedSkill(int selection)
        {
            var session = new OnlinePreferences { selectedSkill = selection };
            int first = selection < 4 ? 1 : 4;
            int learned = (1 << first) | (1 << selection);
            Assert.AreEqual(selection, session.ResolveSkill(learned));
            Assert.AreEqual(-1, session.ResolveSkill(0));
            Assert.AreEqual(selection, session.ResolveSkill(learned));
            Assert.AreEqual(first, session.ResolveSkill(1 << first));
            Assert.AreEqual(first, new OnlinePreferences().ResolveSkill(learned));
        }

        [TestCase("Q4", 2, 5)]
        [TestCase("Q4", 3, 3)]
        [TestCase("Q8", 1, 2)]
        [TestCase("Q8", 2, 5)]
        [TestCase("Q8", 3, 3)]
        [TestCase("Q10", 1, 3)]
        [TestCase("Q10", 2, 6)]
        [TestCase("Q10", 3, 4)]
        [TestCase("Q11", 2, 6)]
        [TestCase("Q11", 3, 4)]
        public void AcceptedQuestRetainsExactlyItsOwnMaterialCost(string id, int version, int expected)
        {
            var row = new GameTicketAuthenticator.Objective { id = id, version = version, state = QuestState.InProgress };
            var restored = GameTicketAuthenticator.Objective.Read(row.Save());
            Assert.AreEqual(expected, restored.Materials);
            if (id == "Q10" && version >= 2) Assert.AreEqual(expected / 2, restored.FirstEvidence);
        }

        [Test]
        public void MealTimeRunsDuringLogoutAndCannotResetOnReconnect()
        {
            Assert.AreEqual(1800f, ServerBackendClient.FoodEffect.RemainingSeconds(1900000, 100000));
            Assert.AreEqual(120.5f, ServerBackendClient.FoodEffect.RemainingSeconds(1900000, 1779500));
            Assert.AreEqual(0f, ServerBackendClient.FoodEffect.RemainingSeconds(1900000, 1900010));
        }

        [Test]
        public void BagFollowsTheInstanceAfterSortAndNeverSelectsReplacementGear()
        {
            var ring = new InventoryEntry { id = 6, templateId = "ring", enhancement = 1 };
            var copy = ring;
            copy.id++;
            var moved = ring;
            moved.slot = 44;
            var rows = new InventoryEntry[45];
            rows[0] = copy;
            rows[44] = moved;
            Assert.AreEqual(44, InventorySelection.Find(rows, ring, false));
            Assert.AreEqual(-1, InventorySelection.Find(new[] { copy }, ring, false));
            moved.location = 2;
            Assert.AreEqual(-1, InventorySelection.Find(new[] { moved }, ring, false));
        }

        [Test]
        public void OnlyAnUnambiguousSortMergeMayChangeTheSelectedStackId()
        {
            var old = new InventoryEntry { id = 8, templateId = "mp", quantity = 3 };
            var merged = new InventoryEntry { id = 9, templateId = "mp", quantity = 6 };
            var bound = merged;
            bound.binding = 1;
            bound.id++;
            Assert.AreEqual(-1, InventorySelection.Find(new[] { merged }, old, false));
            Assert.AreEqual(1, InventorySelection.Find(new[] { bound, merged }, old, true));
            bound.binding = 0;
            Assert.AreEqual(-1, InventorySelection.Find(new[] { bound, merged }, old, true));
            var catalog = new InventoryEntry { templateId = "mp" };
            Assert.AreEqual(1, InventorySelection.Find(new[] { new InventoryEntry { templateId = "hp" }, catalog }, catalog, false));
        }

        [Test]
        public void GearPreviewShowsLostBonusesAndBothEnhancementMilestones()
        {
            var ring = new ItemDefinition {
                category = ItemCategory.Equipment, equipSlot = EquipmentSlot.Ring,
                tier = 3, canEnhance = true, baseMp = 10, baseAcc = 3
            };
            var equipped = EquipmentStatEvaluator.EvaluateItem(ring, ItemRarity.Common, 8);
            var text = ItemDetailsPanel.CompactEquipment(ring, ItemRarity.Common, 0, equipped, false, 20, 1);
            StringAssert.Contains("So với đang mặc", text);
            StringAssert.Contains("MP 10", text);
            StringAssert.Contains("Chính xác 3", text);
            StringAssert.Contains("Chí mạng 0%", text);
            StringAssert.Contains("(-42%)", text);
            StringAssert.Contains("Công 0", text);
            StringAssert.Contains("Khóa +4", text);
            StringAssert.Contains("Khóa +8", text);
            string worn = ItemDetailsPanel.CompactEquipment(ring, ItemRarity.Common, 8, null, true, 20, 1);
            StringAssert.Contains("Đã mở +8", worn);
            StringAssert.DoesNotContain("So với", worn);
            ring.tier = 1;
            StringAssert.DoesNotContain("+8 ·", ItemDetailsPanel.CompactEquipment(ring, ItemRarity.Common, 0, null, false, 20, 1));
        }

        [Test]
        public void JumpCuesFollowAReplayedSecondBeatOnceAndResetOnLanding()
        {
            var cues = new JumpCues();
            void Check(bool ground, int beat, bool jump, bool land)
            {
                var pose = new BambooProbeMotor.MotorState {
                    grounded = ground, jumping = beat > 0, airJumps = beat == 2 ? 1 : 0 };
                cues.Sample(pose, out var jumped, out var landed);
                Assert.AreEqual(jump, jumped);
                Assert.AreEqual(land, landed);
            }
            Check(true, 0, false, false);
            Check(false, 1, true, false);
            Check(false, 1, false, false);
            Check(false, 2, true, false);
            Check(false, 1, false, false);
            Check(false, 2, false, false);
            Check(true, 0, false, true);
            Check(true, 0, false, false);
            Check(false, 1, true, false);
            Check(true, 0, false, true);
            Check(false, 0, false, false);
            Check(true, 0, false, true);
        }

        [Test]
        public void JournalRetainsParallelOptionalAndMainQuestsIncludingOldSaves()
        {
            var machine = new QuestStateMachine(true);
            var view = new QuestView();
            var order = new System.Collections.Generic.HashSet<int>();
            foreach (var def in QuestCatalog.All)
            {
                Assert.That(def.order, Is.InRange(1, 16));
                Assert.True(order.Add(def.order));
                if (def.order <= 8) machine.RestoreOnline(def.id, QuestState.Completed, 0, 0);
            }
            view.SetJournal(machine, 20);
            Assert.AreEqual(QuestState.Available, view.StateOf(QuestCatalog.Get("Q9")));
            Assert.AreEqual(QuestState.Available, view.StateOf(QuestCatalog.Get("Q10")));
            machine.RestoreOnline("Q9", QuestState.ReadyToTurnIn, 0, 1);
            machine.RestoreOnline("Q10", QuestState.Completed, 0, 0);
            machine.RestoreOnline("Q12", QuestState.InProgress, 1, 2);
            view.SetJournal(machine, 20);
            Assert.True(view.SkippedSealQuest);
            foreach (var def in QuestCatalog.All)
                Assert.AreEqual(machine.GetQuestState(def.id, 20), view.StateOf(def), def.id);
            machine.RestoreOnline("Q11", QuestState.Completed, 5, 0, 7);
            view.SetJournal(machine, 20);
            Assert.False(view.SkippedSealQuest);
            view.SetJournal(new QuestStateMachine(true), 1);
            Assert.AreEqual(QuestState.Available, view.StateOf(QuestCatalog.Get("Q1")));
            Assert.AreEqual(QuestState.Locked, view.StateOf(QuestCatalog.Get("Q9")));
        }

        [Test]
        public void JournalShowsRealQuestGoldAndKitForTheSelectedClass()
        {
            string Summary(string id, int cls, bool items = true, bool kit = true) =>
                ArenaUtilityPopovers.FormatQuestRewardSummary(QuestCatalog.Get(id).reward, cls, catalog, items, kit);
            StringAssert.Contains("+60 Vàng", Summary("Q1", 0));
            StringAssert.Contains("+200 Vàng", Summary("Q9", 2));
            StringAssert.Contains("+80 Vàng", Summary("Q5", 0));
            StringAssert.DoesNotContain("320", Summary("Q5", 0));
            StringAssert.DoesNotContain("arm_1_hac_giap", Summary("Q4", 0, items: false));
            var reward = QuestCatalog.Get("Q11").reward;
            StringAssert.Contains($"{3000:N0} EXP", Summary("Q11", 1));
            StringAssert.DoesNotContain("cấp 17", Summary("Q11", 1));
            StringAssert.Contains(reward.classRewardSwordItemId, Summary("Q11", 1));
            StringAssert.Contains(reward.classRewardManualBowItemId, Summary("Q11", 2));
            StringAssert.DoesNotContain(reward.classRewardSwordItemId, Summary("Q11", 0));
            StringAssert.DoesNotContain(reward.classRewardBowItemId, Summary("Q11", 2, kit: false));
        }

        OnlinePreferences settings;
        ArenaItemCatalog catalog;
        CombatOwner player;
        InventoryState bag;

        [SetUp]
        public void Prepare()
        {
            settings = new OnlinePreferences { hpPercent = 40, mpPercent = 30, autoFood = true };
            player = new CombatOwner { epoch = 7, hp = 39, maxHp = 100, mp = 29, maxMp = 100 };
            catalog = ScriptableObject.CreateInstance<ArenaItemCatalog>();
            catalog.items = new[] {
                new ItemDefinition { id = "food", category = ItemCategory.Food },
                new ItemDefinition { id = "mp", category = ItemCategory.MpPotion },
                new ItemDefinition { id = "hp", category = ItemCategory.HpPotion }
            };
            bag = new InventoryState { epoch = 7, level = 3, items = new[] {
                new InventoryEntry { templateId = "food", quantity = 1 },
                new InventoryEntry { templateId = "mp", quantity = 2 },
                new InventoryEntry { templateId = "hp", quantity = 5 }
            }};
        }

        [TearDown]
        public void Dispose() => Object.DestroyImmediate(catalog);

        ItemCategory? Pick(float elapsed = 0) =>
            settings.NextSupply(player, bag, catalog, elapsed, false, DuelPhase.None);

        [Test]
        public void DisabledOnLoginAndStrictThresholds()
        {
            Assert.IsNull(new OnlinePreferences().NextSupply(player, bag, catalog, 0, false, DuelPhase.None));
            Assert.AreEqual(ItemCategory.HpPotion, Pick());
            player.hp = 40;
            Assert.AreEqual(ItemCategory.MpPotion, Pick());
            player.mp = 30;
            Assert.AreEqual(ItemCategory.Food, Pick());
            Assert.AreEqual(5, bag.items[2].quantity);
            Assert.AreEqual(40, player.hp);
        }

        [Test]
        public void WaitsForCooldownAndServerFoodExpiry()
        {
            bag.hpCooldown = 4;
            bag.mpCooldown = 2;
            bag.food = "food";
            bag.foodRemaining = 1;
            Assert.IsNull(Pick(1.9f));
            Assert.AreEqual(ItemCategory.MpPotion, Pick(2));
            Assert.AreEqual(ItemCategory.HpPotion, Pick(4));
        }

        [Test]
        public void RejectsStorageEmptyStacksAndLevelLockedItems()
        {
            bag.items[0].location = 1;
            bag.items[1].quantity = 0;
            catalog.items[2].requiredLevel = 4;
            Assert.IsNull(Pick());
            bag.level = 4;
            Assert.AreEqual(ItemCategory.HpPotion, Pick());
        }

        [Test]
        public void IgnoresStalePendingAndDeadCharacters()
        {
            bag.epoch = 6;
            Assert.IsNull(Pick());
            bag.epoch = 7;
            bag.pending = true;
            Assert.IsNull(Pick());
            bag.pending = false;
            player.hp = 0;
            Assert.IsNull(Pick());
        }

        [Test]
        public void NeverSpendsSuppliesInArenaOrDuringDuelTransitions()
        {
            Assert.IsNull(settings.NextSupply(player, bag, catalog, 0, true, DuelPhase.None));
            foreach (DuelPhase phase in System.Enum.GetValues(typeof(DuelPhase)))
                if (phase != DuelPhase.None)
                    Assert.IsNull(settings.NextSupply(player, bag, catalog, 0, false, phase), phase.ToString());
        }
    }
}
