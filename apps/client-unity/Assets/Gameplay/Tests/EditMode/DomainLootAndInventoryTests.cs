using System;
using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using NUnit.Framework;
using UnityEngine;

namespace HuyenLo.Gameplay.Domain.Tests
{
    public sealed class DomainLootAndInventoryTests
    {
        private static ItemDefinition MakeStackableDef(string id) => new ItemDefinition
        {
            id = id,
            displayName = id,
            category = ItemCategory.HpPotion,
            stackable = true,
            defaultRarity = ItemRarity.Common
        };

        private static ItemDefinition MakeGearDef(string id) => new ItemDefinition
        {
            id = id,
            displayName = id,
            category = ItemCategory.Equipment,
            equipSlot = EquipmentSlot.Weapon,
            stackable = false,
            defaultRarity = ItemRarity.Common
        };

        [Test]
        public void GroundLoot_ZoneCap_RejectsAbove100UntilRemovedOrDespawned()
        {
            var container = new GroundLootContainer();
            for (int i = 0; i < GroundLootContainer.DefaultMaxActiveDropsPerZone; i++)
            {
                var spawned = container.SpawnDrop(
                    "mat_nam_suong", 1, 0, ownerId: 1,
                    new Vector2(i * 0.1f, 0f), spawnTime: 10f);
                Assert.IsNotNull(spawned, $"Drop #{i} should spawn");
            }

            Assert.AreEqual(100, container.Count);
            var overflow = container.SpawnDrop("mat_nam_suong", 1, 0, ownerId: 1, Vector2.zero, spawnTime: 10f);
            Assert.IsNull(overflow, "Zone cap at 100 must block additional drops");

            Assert.IsTrue(container.TryRemove(container.Entries[0].DropId, out _));
            var afterFree = container.SpawnDrop("mat_nam_suong", 1, 0, ownerId: 1, Vector2.zero, spawnTime: 10f);
            Assert.IsNotNull(afterFree, "Drop should succeed after removing an active entry");
            Assert.AreEqual(100, container.Count);
        }

        [Test]
        public void GroundLoot_ComputeScatterX_ClampsDeterministicallyToBounds()
        {
            float left = GroundLootContainer.ComputeScatterX(2f, minX: 1f, maxX: 10f, halfSpread: 3f, () => 0f);
            float mid = GroundLootContainer.ComputeScatterX(5f, minX: 1f, maxX: 10f, halfSpread: 2f, () => 0.5f);
            float right = GroundLootContainer.ComputeScatterX(9f, minX: 1f, maxX: 10f, halfSpread: 3f, () => 1f);

            Assert.AreEqual(1f, left, 1e-4f);
            Assert.AreEqual(5f, mid, 1e-4f);
            Assert.AreEqual(10f, right, 1e-4f);
        }

        [Test]
        public void GroundLoot_NormalOwnershipAndContributorWindows_TransitionToFfa()
        {
            var soloContainer = new GroundLootContainer();
            var soloDrop = soloContainer.SpawnDrop(
                "mat_truc_tam", 2, 0, ownerId: 10, new Vector2(4f, 0f), spawnTime: 0f);

            Assert.IsTrue(soloContainer.CanPickup(soloDrop.DropId, 10, new Vector2(4f, 0f), 1f, out _));
            Assert.IsFalse(soloContainer.CanPickup(soloDrop.DropId, 20, new Vector2(4f, 0f), 7.9f, out _));
            Assert.IsTrue(soloContainer.CanPickup(soloDrop.DropId, 20, new Vector2(4f, 0f), 8.0f, out _),
                "Solo normal drop without contributors should become FFA at 8s");

            var coopContainer = new GroundLootContainer();
            var coopDrop = coopContainer.SpawnDrop(
                "mat_truc_tam", 2, 0, ownerId: 10, new Vector2(4f, 0f), spawnTime: 0f,
                contributors: new[] { 15 });

            Assert.IsFalse(coopContainer.CanPickup(coopDrop.DropId, 15, new Vector2(4f, 0f), 7.9f, out _),
                "Contributor cannot bypass 0-8s owner lock");
            Assert.IsTrue(coopContainer.CanPickup(coopDrop.DropId, 15, new Vector2(4f, 0f), 8.0f, out _),
                "Contributor can pick up during 8-20s contributor window");
            Assert.IsFalse(coopContainer.CanPickup(coopDrop.DropId, 99, new Vector2(4f, 0f), 19.9f, out _),
                "Bystander blocked during 8-20s contributor window");
            Assert.IsTrue(coopContainer.CanPickup(coopDrop.DropId, 99, new Vector2(4f, 0f), 20.0f, out _),
                "Bystander allowed once 20s FFA window begins");
        }

        [Test]
        public void GroundLoot_BossWindows_Respect12sOwnerAnd90sDespawn()
        {
            var container = new GroundLootContainer();
            var bossDrop = container.SpawnDrop(
                "wpn_kiem_3_huyen_diem", 1, 2, ownerId: 7, new Vector2(10f, 3f),
                spawnTime: 100f, isBossDrop: true, contributors: new[] { 8 });

            Assert.AreEqual(112f, bossDrop.OwnerLockUntil, 1e-4f);
            Assert.AreEqual(130f, bossDrop.ContributorLockUntil, 1e-4f);
            Assert.AreEqual(190f, bossDrop.ExpiresAt, 1e-4f);

            Assert.IsFalse(container.CanPickup(bossDrop.DropId, 8, new Vector2(10f, 3f), 111.9f, out _));
            Assert.IsTrue(container.CanPickup(bossDrop.DropId, 8, new Vector2(10f, 3f), 112.0f, out _));
            Assert.IsFalse(container.CanPickup(bossDrop.DropId, 9, new Vector2(10f, 3f), 129.9f, out _));
            Assert.IsTrue(container.CanPickup(bossDrop.DropId, 9, new Vector2(10f, 3f), 130.0f, out _));

            var removed = new List<long>();
            Assert.AreEqual(0, container.TickDespawn(189.9f, removed));
            Assert.AreEqual(1, container.TickDespawn(190.0f, removed));
            Assert.AreEqual(new[] { bossDrop.DropId }, removed);
        }

        [Test]
        public void GroundLoot_AutoOwnershipAndLandingFilterKeepsSharedLootEligible()
        {
            var container = new GroundLootContainer();
            var foreign = container.SpawnDrop("foreign", 1, 0, 2, new Vector2(0.1f, 0f), 0f);
            var own = container.SpawnDrop("owned", 1, 0, 1, new Vector2(0.5f, 0f), 0f);
            container.SpawnDrop("airborne", 1, 0, 1, new Vector2(0.05f, 0f), 20.9f);

            Assert.AreSame(foreign, container.FindNearestPickupable(1, Vector2.zero, 1.5f, 21f, minimumAge: 0.46f));
            Assert.AreSame(own, container.FindNearestPickupable(1, Vector2.zero, 1.5f, 21f,
                minimumAge: 0.46f, ownerOnly: true));
        }

        [Test]
        public void GroundLoot_QuestItem_StaysLockedToOwnerUntilDespawn()
        {
            var container = new GroundLootContainer();
            var questDrop = container.SpawnDrop(
                "q_dau_tich_linh_thu", 1, 1, ownerId: 5, Vector2.zero,
                spawnTime: 0f, isBossDrop: false, isQuestItem: true, questId: "Q8");

            Assert.IsTrue(container.CanPickup(questDrop.DropId, 5, Vector2.zero, 59f, out _));
            Assert.IsFalse(container.CanPickup(questDrop.DropId, 6, Vector2.zero, 59f, out var reason));
            StringAssert.Contains("nhiệm vụ", reason);

            var removed = new List<long>();
            Assert.AreEqual(1, container.TickDespawn(60f, removed));
        }

        [Test]
        public void GroundLoot_RangeDeadAndNearestLookup_BehaveAsSpecified()
        {
            var container = new GroundLootContainer();
            var lockedDrop = container.SpawnDrop("mat_a", 1, 0, ownerId: 99, new Vector2(0.5f, 0f), spawnTime: 0f);
            var farDrop = container.SpawnDrop("mat_b", 1, 0, ownerId: 1, new Vector2(1.51f, 0f), spawnTime: 0f);
            var edgeDrop = container.SpawnDrop("mat_c", 1, 0, ownerId: 1, new Vector2(1.5f, 0f), spawnTime: 0f);
            var nearDrop = container.SpawnDrop("mat_d", 1, 0, ownerId: 1, new Vector2(1.0f, 0f), spawnTime: 0f);

            Assert.IsFalse(container.CanPickup(farDrop.DropId, 1, Vector2.zero, 0.5f, out var farReason));
            StringAssert.Contains("xa", farReason);
            Assert.IsTrue(container.CanPickup(edgeDrop.DropId, 1, Vector2.zero, 0.5f, out _));
            Assert.IsFalse(container.CanPickup(nearDrop.DropId, 1, Vector2.zero, 0.5f, out _, actorDead: true));

            var nearest = container.FindNearestPickupable(1, Vector2.zero, maxRange: 3f, now: 0.5f);
            Assert.IsNotNull(nearest);
            Assert.AreEqual(nearDrop.DropId, nearest.DropId);
            Assert.AreNotEqual(lockedDrop.DropId, nearest.DropId);

            // Regular non-boss non-quest drops enforce |actorLevel - MobLevel| <= 3 at pickup; quest drops ignore level delta
            var mobDropLv2 = container.SpawnDrop("pot_hp_1", 1, 0, ownerId: 1, new Vector2(0.4f, 0f), spawnTime: 0f,
                isBossDrop: false, isQuestItem: false, category: GroundLootCategory.Potion, mobLevel: 2);
            var questDrop = container.SpawnDrop("q_dau_troc_khi", 1, 0, ownerId: 1, new Vector2(0.5f, 0f), spawnTime: 0f,
                isBossDrop: false, isQuestItem: true, questId: "Q8", category: GroundLootCategory.QuestItem, mobLevel: 8);

            Assert.IsFalse(container.CanPickup(mobDropLv2.DropId, 1, Vector2.zero, 0.5f, out _, actorLevel: 6), "|6 - 2| == 4 must block regular loot pickup");
            Assert.IsTrue(container.CanPickup(mobDropLv2.DropId, 1, Vector2.zero, 0.5f, out _, actorLevel: 5), "|5 - 2| == 3 must allow regular loot pickup");
            Assert.IsTrue(container.CanPickup(questDrop.DropId, 1, Vector2.zero, 0.5f, out _, actorLevel: 15), "Quest drops must remain claimable regardless of level delta");
        }

        [Test]
        public void GroundLootTable_RespectsLevelDeltaCutoffAndExcludeWeaponRule()
        {
            var tooFar = GroundLootTable.RollMobDrop(
                new MobDropContext("nam_yeu", mobLevel: 2, playerLevel: 6, isLinhBien: false,
                    excludeWeaponSlot: true, mapMaterialTemplateId: null, potionTier: 1),
                () => 0f);
            Assert.IsFalse(tooFar.HasDrop, "|PlayerLevel - MobLevel| >= 4 must drop no regular loot");

            // Previously the "Material" roll range (uCat=0.10): verify mobs no longer drop junk Material items
            var matBandRoll = GroundLootTable.RollMobDrop(
                new MobDropContext("nam_yeu", mobLevel: 2, playerLevel: 2, isLinhBien: false,
                    excludeWeaponSlot: true, mapMaterialTemplateId: "mat_nam_suong", potionTier: 1),
                () => 0.05f);
            if (matBandRoll.HasDrop)
                Assert.AreNotEqual(GroundLootCategory.Material, matBandRoll.Category, "Normal mobs must never drop junk Material items");

            // Force gear branch: uDrop=0.1 (<0.28), uCat=0.90 (Gear), uSlot=0.0 (first non-weapon slot), uSword=0.0, uRarity=0.9 (Common)
            var samples = new Queue<float>(new[] { 0.1f, 0.90f, 0.0f, 0.0f, 0.9f });
            var gear = GroundLootTable.RollMobDrop(
                new MobDropContext("nam_yeu", mobLevel: 2, playerLevel: 2, isLinhBien: false,
                    excludeWeaponSlot: true, mapMaterialTemplateId: null, potionTier: 1),
                () => samples.Dequeue());

            Assert.IsTrue(gear.HasDrop);
            Assert.AreEqual(GroundLootCategory.Gear, gear.Category);
            Assert.GreaterOrEqual(gear.EquipSlotIndex, 1, "ExcludeWeaponSlot must skip weapon slot 0");
            Assert.AreEqual("arm_1_hac_giap", gear.TemplateId);

            // Boss pile guarantees split GoldIngot + split EnhanceStone piles + Band-3 Gear even with max rolls for optional channels
            var bossSamples = new Queue<float>(new[] { 0.5f, 0.5f, 0.99f, 0.99f, 0.99f });
            var bossPile = GroundLootTable.RollBossLootPile(() => bossSamples.Count > 0 ? bossSamples.Dequeue() : 0.99f);
            Assert.GreaterOrEqual(bossPile.Count, 6);
            int ingotPiles = 0, ingotTotal = 0, stonePiles = 0, stoneTotal = 0, gearPiles = 0;
            foreach (var p in bossPile)
            {
                if (p.Category == GroundLootCategory.GoldIngot) { ingotPiles++; ingotTotal += p.Quantity; }
                else if (p.Category == GroundLootCategory.EnhanceStone) { stonePiles++; stoneTotal += p.Quantity; }
                else if (p.Category == GroundLootCategory.Gear) gearPiles++;
            }
            Assert.GreaterOrEqual(ingotPiles, 2);
            Assert.GreaterOrEqual(ingotTotal, 6);
            Assert.GreaterOrEqual(stonePiles, 2);
            Assert.GreaterOrEqual(stoneTotal, 6);
            Assert.GreaterOrEqual(gearPiles, 1);
        }

        [Test]
        public void Inventory_TrySplitStack_SplitsIntoFirstEmptySlotWithNewId()
        {
            long id = 100;
            var bag = new InventoryContainer(4, () => id++);
            var pot = MakeStackableDef("pot_hp_1");
            Assert.IsTrue(bag.TryAdd(pot, 10, out _));
            var source = bag.GetSlot(0);
            long originalId = source.instanceId;

            Assert.IsFalse(bag.TrySplitStack(0, 0, out _, out _));
            Assert.IsFalse(bag.TrySplitStack(0, 10, out _, out _));

            Assert.IsTrue(bag.TrySplitStack(0, 4, out int destSlot, out var reason), reason);
            Assert.AreEqual(1, destSlot);
            Assert.AreEqual(6, bag.GetSlot(0).quantity);
            Assert.AreEqual(4, bag.GetSlot(1).quantity);
            Assert.AreEqual(originalId, bag.GetSlot(0).instanceId);
            Assert.AreNotEqual(originalId, bag.GetSlot(1).instanceId);
            Assert.AreEqual(10, bag.CountTemplate("pot_hp_1"));

            // Fill remaining slots and verify split fails cleanly without mutating source
            var gear = MakeGearDef("wpn_kiem_1");
            Assert.IsTrue(bag.TryAdd(gear, 2, out _));
            Assert.AreEqual(0, bag.EmptySlots);
            Assert.IsFalse(bag.TrySplitStack(0, 2, out _, out var fullReason));
            StringAssert.Contains("đầy", fullReason);
            Assert.AreEqual(6, bag.GetSlot(0).quantity);
            Assert.IsFalse(bag.TrySplitStack(2, 1, out _, out _), "Non-stackable gear cannot split");
        }

        [Test]
        public void Inventory_SortAndMerge_MergesCompatibleAndCompactsDeterministically()
        {
            long id = 1;
            var bag = new InventoryContainer(12, () => id++);
            var pot = MakeStackableDef("pot_hp_1");
            var mat = new ItemDefinition { id = "mat_truc", displayName = "Trúc", category = ItemCategory.Material, stackable = true };
            var sword = MakeGearDef("wpn_kiem_2");

            // Add sword (+0 Common, +3 Rare) and two stackable pots (after split) plus bound variant
            Assert.IsTrue(bag.TryAdd(sword, 1, out _, ItemRarity.Common, enhanceLevel: 0));
            Assert.IsTrue(bag.TryAdd(pot, 8, out _));
            Assert.IsTrue(bag.TrySplitStack(1, 3, out _, out _)); // slot 1=5, slot 2=3 (both unbound)
            Assert.IsTrue(bag.TryAdd(pot, 2, out _, ItemRarity.Common, enhanceLevel: 0, ItemBinding.QuestBound)); // slot 3 bound
            Assert.IsTrue(bag.TryAdd(sword, 1, out _, ItemRarity.Rare, enhanceLevel: 3)); // slot 4
            Assert.IsTrue(bag.TryAdd(sword, 1, out _, ItemRarity.Common, enhanceLevel: 0)); // slot 5 duplicate Common+0
            Assert.IsTrue(bag.TryAdd(mat, 4, out _)); // slot 6

            // Leave a gap by discarding slot 0 (sword Common+0)
            Assert.IsTrue(bag.TryDiscard(0, null, confirmed: false, out _));
            Assert.IsNull(bag.GetSlot(0));

            int CategoryOrder(string templateId)
            {
                if (templateId.StartsWith("wpn_", StringComparison.Ordinal)) return 0;
                if (templateId.StartsWith("pot_", StringComparison.Ordinal)) return 1;
                return 2;
            }

            bag.SortAndMerge(CategoryOrder);

            // Expect: slot0 = sword +3 Rare, slot1 = sword +0 Common (NOT merged!),
            //         slot2 = pot unbound (5+3=8), slot3 = pot QuestBound (2), slot4 = mat (4), rest empty.
            Assert.AreEqual(5, bag.UsedSlots);
            Assert.AreEqual("wpn_kiem_2", bag.GetSlot(0).templateId);
            Assert.AreEqual(3, bag.GetSlot(0).enhanceLevel);
            Assert.AreEqual("wpn_kiem_2", bag.GetSlot(1).templateId);
            Assert.AreEqual(0, bag.GetSlot(1).enhanceLevel);
            Assert.AreEqual("pot_hp_1", bag.GetSlot(2).templateId);
            Assert.AreEqual(8, bag.GetSlot(2).quantity);
            Assert.AreEqual(ItemBinding.None, bag.GetSlot(2).binding);
            Assert.AreEqual("pot_hp_1", bag.GetSlot(3).templateId);
            Assert.AreEqual(2, bag.GetSlot(3).quantity);
            Assert.AreEqual(ItemBinding.QuestBound, bag.GetSlot(3).binding);
            Assert.AreEqual("mat_truc", bag.GetSlot(4).templateId);
            Assert.IsNull(bag.GetSlot(5));
        }

        [Test]
        public void Inventory_DiscardRules_BlockQuestItemsAndRequireConfirmForRareOrEnhanced()
        {
            long id = 1;
            var bag = new InventoryContainer(8, () => id++);
            var questMat = MakeStackableDef("q_dau_tich");
            var starterSword = MakeGearDef("wpn_khuyet_nhan");
            var commonSword = MakeGearDef("wpn_kiem_1");
            var rareSword = MakeGearDef("wpn_kiem_2");
            var enhancedUncommon = MakeGearDef("wpn_kiem_1");

            Assert.IsTrue(bag.TryAdd(questMat, 3, out _, ItemRarity.Common, 0, ItemBinding.QuestBound));       // slot 0
            Assert.IsTrue(bag.TryAdd(starterSword, 1, out _, ItemRarity.Common, 0, ItemBinding.TutorialStarter)); // slot 1
            Assert.IsTrue(bag.TryAdd(commonSword, 1, out _, ItemRarity.Common, 0, ItemBinding.None));         // slot 2
            Assert.IsTrue(bag.TryAdd(rareSword, 1, out _, ItemRarity.Rare, 0, ItemBinding.None));             // slot 3
            Assert.IsTrue(bag.TryAdd(enhancedUncommon, 1, out _, ItemRarity.Uncommon, 1, ItemBinding.None));  // slot 4

            bool IsQuest(string tpl) => tpl == "q_callback_only";
            Assert.IsTrue(bag.TryAdd(MakeStackableDef("q_callback_only"), 1, out _)); // slot 5

            // Blocked quest-bound / starter / callback quest items
            Assert.IsFalse(bag.CanDiscard(0, IsQuest, out _, out _));
            Assert.IsFalse(bag.TryDiscard(0, IsQuest, confirmed: true, out _));
            Assert.IsFalse(bag.TryDiscard(1, IsQuest, confirmed: true, out _));
            Assert.IsFalse(bag.TryDiscard(5, IsQuest, confirmed: true, out _));

            // Common +0 discards without confirmation
            Assert.IsTrue(bag.CanDiscard(2, IsQuest, out bool needConfirmCommon, out _));
            Assert.IsFalse(needConfirmCommon);
            Assert.IsTrue(bag.TryDiscard(2, IsQuest, confirmed: false, out _));
            Assert.IsNull(bag.GetSlot(2));

            // Rare +0 and Uncommon +1 require confirmation
            Assert.IsTrue(bag.CanDiscard(3, IsQuest, out bool needConfirmRare, out _));
            Assert.IsTrue(needConfirmRare);
            Assert.IsFalse(bag.TryDiscard(3, IsQuest, confirmed: false, out _));
            Assert.IsNotNull(bag.GetSlot(3));
            Assert.IsTrue(bag.TryDiscard(3, IsQuest, confirmed: true, out _));
            Assert.IsNull(bag.GetSlot(3));

            Assert.IsTrue(bag.CanDiscard(4, IsQuest, out bool needConfirmEnh, out _));
            Assert.IsTrue(needConfirmEnh);
            Assert.IsFalse(bag.TryDiscard(4, IsQuest, confirmed: false, out _));
            Assert.IsTrue(bag.TryDiscard(4, IsQuest, confirmed: true, out _));
            Assert.IsNull(bag.GetSlot(4));
        }
    }
}
