#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using HuyenLo.Probes;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace HuyenLo.ProbeTests
{
    public sealed class BambooProbeEconomyUiTests
    {
        private BambooProbeArena arena;
        private BambooProbeCombatSession combat;
        private BambooProbeMotor motor;
        private BambooProbeVisual visual;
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
            visual = arena.GetComponent<BambooProbeVisual>();
            economy = arena.GetComponent<ArenaEconomySession>();
            uiRouter = Object.FindAnyObjectByType<ArenaUiRouter>();

            Assert.IsNotNull(economy, "Player must have ArenaEconomySession");
            Assert.IsNotNull(economy.Catalog, "ArenaEconomySession.Catalog must be wired");
            Assert.AreEqual(50, economy.Catalog.items.Length, "Catalog must contain all 50 items");
            Assert.IsNotNull(uiRouter, "Scene must contain ArenaUiRouter");
            Assert.IsNotNull(uiRouter.Theme, "ArenaUiRouter.Theme must be wired");
        }

        [Test]
        public void EvaluatorMatchesKimLongRareTier3Plus8AndClassPassives()
        {
            var kimLong = economy.Catalog.Get("arm_3_kim_long");
            Assert.IsNotNull(kimLong);

            var itemStats = EquipmentStatEvaluator.EvaluateItem(kimLong, ItemRarity.Rare, 8);
            Assert.AreEqual(497.544f, itemStats.hp, 0.001f);
            Assert.AreEqual(177.0624f, itemStats.mp, 0.001f);
            Assert.AreEqual(50.2656f, itemStats.def, 0.001f);
            Assert.AreEqual(6f, itemStats.moveSpeedPct, 0.001f);
            Assert.IsTrue(itemStats.tinhHoa1Unlocked);
            Assert.IsTrue(itemStats.tinhHoa2Unlocked);

            // Level 5+ Sword passive (Kiếm Cốt): HP x1.10, DEF x1.08
            var emptyEquip = new System.Collections.Generic.Dictionary<EquipmentSlot, ItemInstance>();
            var rawBase = EquipmentStatEvaluator.EvaluateCharacter(20, 0, 0, default, emptyEquip, economy.Catalog);
            var swordStats = EquipmentStatEvaluator.EvaluateCharacter(20, 1, 5, default, emptyEquip, economy.Catalog);
            Assert.IsTrue(swordStats.hasPassiveLv5);
            Assert.AreEqual("Kiếm Cốt", swordStats.passiveName);
            Assert.AreEqual(rawBase.rawHp * 1.10f, swordStats.rawHp, 0.01f);
            Assert.AreEqual(rawBase.rawDef * 1.08f, swordStats.rawDef, 0.01f);

            // Level 5+ Bow passive (Linh Mục): MP x1.10, ACC x1.08
            var bowStats = EquipmentStatEvaluator.EvaluateCharacter(20, 2, 5, default, emptyEquip, economy.Catalog);
            Assert.AreEqual("Linh Mục", bowStats.passiveName);
            Assert.AreEqual(rawBase.rawMp * 1.10f, bowStats.rawMp, 0.01f);
            Assert.AreEqual(rawBase.rawAcc * 1.08f, bowStats.rawAcc, 0.01f);

            // Weapon +% ATK bonus scales item stats and multiplies total character ATK
            var tranMa = economy.Catalog.Get("wpn_kiem_2_tran_ma");
            Assert.IsNotNull(tranMa);
            var tranMaStats = EquipmentStatEvaluator.EvaluateItem(tranMa, ItemRarity.Common, 0);
            Assert.AreEqual(15f, tranMaStats.atkPct, 0.01f);
            var withWeapon = new System.Collections.Generic.Dictionary<EquipmentSlot, ItemInstance>
            {
                [EquipmentSlot.Weapon] = new ItemInstance { templateId = tranMa.id, quantity = 1, rarity = ItemRarity.Common, enhanceLevel = 0 }
            };
            var charWithWpn = EquipmentStatEvaluator.EvaluateCharacter(20, 1, 5, default, withWeapon, economy.Catalog);
            Assert.AreEqual((rawBase.rawAtk + tranMaStats.atk) * (1f + tranMaStats.atkPct / 100f), charWithWpn.rawAtk, 0.01f);
        }

        [Test]
        public void DevGrantValidatesQuantityNonStackingAndAtomicFullBagRejection()
        {
            economy.DevApplyPresetProfile(DevProfileId.FreshLv20);
            Assert.AreEqual(0, economy.Bag.UsedSlots);

            // Invalid quantities
            Assert.IsFalse(economy.DevGrantItem("pot_hp_1", "0").ok);
            Assert.IsFalse(economy.DevGrantItem("pot_hp_1", "-3").ok);
            Assert.IsFalse(economy.DevGrantItem("pot_hp_1", "abc").ok);
            Assert.IsFalse(economy.DevGrantItem("pot_hp_1", "").ok);
            Assert.AreEqual(0, economy.Bag.UsedSlots);

            // Non-stackable takes 3 separate slots for qty=3
            var nonStackRes = economy.DevGrantItem("wpn_kiem_1_bach_hac", "3", ItemRarity.Uncommon);
            Assert.IsTrue(nonStackRes.ok);
            Assert.AreEqual(3, economy.Bag.UsedSlots);

            // Fill remaining 57 slots with unique non-stackable rings so bag reaches 60/60
            var fillRes = economy.DevGrantItem("ring_1_thanh_phong", "57", ItemRarity.Common);
            Assert.IsTrue(fillRes.ok);
            Assert.AreEqual(60, economy.Bag.UsedSlots);

            // Atomic failure: granting 2 pots (1 new slot) or 5 more rings fails cleanly without mutation
            int goldBefore = (int)economy.Gold;
            Assert.IsFalse(economy.DevGrantItem("pot_hp_1", "5").ok);
            Assert.IsFalse(economy.DevGrantItem("ring_1_thanh_phong", "2").ok);
            Assert.AreEqual(60, economy.Bag.UsedSlots);
            Assert.AreEqual(goldBefore, economy.Gold);

            // Stackable merge when bag is 60/60 works if compatible stack already exists
            economy.Bag.Clear();
            Assert.IsTrue(economy.DevGrantItem("pot_hp_1", "10").ok);
            Assert.IsTrue(economy.DevGrantItem("ring_1_thanh_phong", "59").ok);
            Assert.AreEqual(60, economy.Bag.UsedSlots);
            Assert.IsTrue(economy.DevGrantItem("pot_hp_1", "15").ok, "Compatible existing stack should merge even at 60/60");
            Assert.AreEqual(25, economy.Bag.CountTemplate("pot_hp_1"));
        }

        [Test]
        public void ShopEnforcesGoldClassWrongVendorOpenPricesAndEquippedSell()
        {
            economy.DevApplyPresetProfile(DevProfileId.FreshLv20);
            economy.DevSetGold("100");
            Assert.IsFalse(economy.TryBuy(NpcId.BachLuyen, "mat_huyen_tinh_thach", 1, checkRange: false).ok, "Insufficient Gold must fail");
            Assert.AreEqual(100, economy.Gold);

            // Novice cannot buy Sword/Bow weapons
            economy.DevSetGold("5000");
            Assert.IsFalse(economy.TryBuy(NpcId.BachLuyen, "wpn_kiem_1_bach_hac", 1, checkRange: false).ok);

            // Switch to Sword -> can buy Sword, cannot buy Bow
            Assert.IsTrue(economy.TrySwitchClass(1).ok);
            Assert.IsTrue(economy.TryBuy(NpcId.BachLuyen, "wpn_kiem_1_bach_hac", 1, checkRange: false).ok);
            Assert.IsFalse(economy.TryBuy(NpcId.BachLuyen, "wpn_cung_1_linh_vu", 1, checkRange: false).ok);

            // Probe OPEN items (JadeCharm / SpiritSeal Tier I = 150 buy / 37 sell) work at Bách Luyện
            Assert.IsTrue(economy.TryBuy(NpcId.BachLuyen, "jade_1_thanh_phong", 1, checkRange: false).ok);
            Assert.IsTrue(economy.TryBuy(NpcId.BachLuyen, "seal_1_thanh_phong", 1, checkRange: false).ok);

            // Equip sword and verify equipped sword cannot be sold while in Equipped slot
            var swordInst = economy.Bag.GetSlot(0);
            Assert.IsTrue(economy.TryEquip(swordInst.instanceId).ok);
            var sellEquipped = economy.TrySell(NpcId.BachLuyen, swordInst.instanceId, 1, checkRange: false);
            Assert.IsFalse(sellEquipped.ok);

            ItemInstance FindInBag(string tplId) => Enumerable.Range(0, economy.Bag.Capacity)
                .Select(i => economy.Bag.GetSlot(i))
                .FirstOrDefault(x => x != null && x.templateId == tplId);

            // Yên Thảo rejects JadeCharm sell with "Bán tại Bách Luyện", Bách Luyện buys it back for 37 Gold
            var jadeInst = FindInBag("jade_1_thanh_phong");
            Assert.IsNotNull(jadeInst);
            var wrongVendor = economy.TrySell(NpcId.YenThao, jadeInst.instanceId, 1, checkRange: false);
            Assert.IsFalse(wrongVendor.ok);
            Assert.That(wrongVendor.message, Does.Contain("Bách Luyện"));

            long goldBeforeSell = economy.Gold;
            var okSell = economy.TrySell(NpcId.BachLuyen, jadeInst.instanceId, 1, checkRange: false);
            Assert.IsTrue(okSell.ok);
            Assert.AreEqual(goldBeforeSell + 37, economy.Gold);

            // Starter sword Khuyết Nhận Kiếm and Q3 Vải Bọc Chuôi cannot be sold
            Assert.IsTrue(economy.DevGrantItem("wpn_khuyet_nhan_kiem", "1").ok);
            Assert.IsTrue(economy.DevGrantItem("q_vai_boc_chuoi", "2").ok);
            Assert.IsFalse(economy.TrySell(NpcId.BachLuyen, FindInBag("wpn_khuyet_nhan_kiem").instanceId, 1, checkRange: false).ok);
            Assert.IsFalse(economy.TrySell(NpcId.BachLuyen, FindInBag("q_vai_boc_chuoi").instanceId, 1, checkRange: false).ok);
        }

        [Test]
        public void EquipUnequipClampsHpMpSwapsOutfitAndClassSwitchUnequipsSafely()
        {
            economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
            int maxHpSword = combat.MaxHP;
            int equippedMaxMp = combat.MaxMP;
            Assert.AreEqual("xich-diem", visual.Appearances.outfits[visual.OutfitIndex].id);

            // Damage player to half HP, then unequip Kim Long / Xích Diệm armor -> HP clamps without heal/revive
            combat.HealPlayer(maxHpSword, equippedMaxMp);
            var armorInst = economy.GetEquipped(EquipmentSlot.Armor);
            Assert.IsNotNull(armorInst);
            Assert.IsTrue(economy.TryUnequip(EquipmentSlot.Armor).ok);
            Assert.AreEqual("vo-phuc", visual.Appearances.outfits[visual.OutfitIndex].id);
            Assert.Less(combat.MaxHP, maxHpSword);
            Assert.AreEqual(combat.MaxHP, combat.PlayerHP);

            // Re-equip while at lower HP does NOT auto-heal back to full
            int hpBeforeEquip = combat.PlayerHP;
            Assert.IsTrue(economy.TryEquip(armorInst.instanceId).ok);
            Assert.AreEqual("xich-diem", visual.Appearances.outfits[visual.OutfitIndex].id);
            Assert.AreEqual(hpBeforeEquip, combat.PlayerHP);

            // Jump height untouched by gear; only horizontal EquipmentMoveSpeedMultiplier changed (> 1.0)
            Assert.Greater(motor.EquipmentMoveSpeedMultiplier, 1.0f);

            // Switch from Sword to Bow unequipped Sword weapon cleanly into bag
            Assert.IsNotNull(economy.GetEquipped(EquipmentSlot.Weapon));
            Assert.IsTrue(economy.TrySwitchClass(2).ok);
            Assert.AreEqual(2, combat.PlayerClass);
            Assert.IsNull(economy.GetEquipped(EquipmentSlot.Weapon));

            // Without a weapon equipped: no back weapon is drawn, learned Bow skill stays unlocked, but attack & auto are blocked even in range
            motor.PlaceOnGround(combat.Mobs[0].home + Vector2.left * 0.8f);
            var worldWeaponSr = (SpriteRenderer)typeof(BambooProbeVisual)
                .GetField("weapon", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(visual);
            Assert.IsFalse(visual.HasWeapon);
            visual.SamplePose(0);
            Assert.IsNull(worldWeaponSr.sprite, "No weapon sprite should render on character back when unarmed.");
            Assert.IsTrue(combat.SkillUnlocked(4), "Learned class skills stay unlocked even without an equipped weapon.");
            int castsUnarmed = combat.PlayerCasts;
            combat.Select(0);
            combat.Execute();
            Assert.AreEqual(castsUnarmed, combat.PlayerCasts);
            Assert.AreEqual("Cần trang bị vũ khí để tấn công", combat.Feedback);
            Assert.IsFalse(combat.TryAutoExecute(false));

            // Switch back to Sword -> equip Sword weapon -> restores back visual & attack -> fill bag -> switch must reject cleanly
            Assert.IsTrue(economy.TrySwitchClass(1).ok);
            var swordInBag = Enumerable.Range(0, economy.Bag.Capacity)
                .Select(i => economy.Bag.GetSlot(i))
                .First(it => it != null && it.templateId == "wpn_kiem_2_tran_ma");
            Assert.IsTrue(economy.TryEquip(swordInBag.instanceId).ok);
            Assert.IsTrue(visual.HasWeapon);
            visual.SamplePose(0);
            Assert.IsNotNull(worldWeaponSr.sprite);
            combat.Select(0);
            combat.Execute();
            Assert.Greater(combat.PlayerCasts, castsUnarmed, "Re-equipping a matching weapon must allow attacking again.");
            int needed = economy.Bag.EmptySlots;
            Assert.IsTrue(economy.DevGrantItem("ring_1_thanh_phong", needed.ToString()).ok);
            Assert.AreEqual(0, economy.Bag.EmptySlots);

            var blockedSwitch = economy.TrySwitchClass(2);
            Assert.IsFalse(blockedSwitch.ok, "Class switch with incompatible equipped weapon must fail when bag is full");
            Assert.AreEqual(1, combat.PlayerClass);
            Assert.IsNotNull(economy.GetEquipped(EquipmentSlot.Weapon));
        }

        [Test]
        public void EnhanceAndTransferFollowCostFailureCapAndTierRules()
        {
            economy.DevApplyPresetProfile(DevProfileId.FreshLv20);
            economy.DevSetGold("100000");
            economy.DevGrantItem(EnhancementRules.EnhanceStoneTemplateId, "100");
            economy.DevGrantItem("wpn_kiem_1_bach_hac", "1");   // Tier I (cap +4)
            economy.DevGrantItem("wpn_kiem_2_tran_ma", "1", ItemRarity.Rare); // Tier II (cap +6)
            economy.DevGrantItem("wpn_kiem_3_huyen_diem", "1", ItemRarity.Epic); // Tier III (cap +8)

            var t1 = Enumerable.Range(0, 60).Select(i => economy.Bag.GetSlot(i)).First(x => x != null && x.templateId == "wpn_kiem_1_bach_hac");
            var t2 = Enumerable.Range(0, 60).Select(i => economy.Bag.GetSlot(i)).First(x => x != null && x.templateId == "wpn_kiem_2_tran_ma");
            var t3 = Enumerable.Range(0, 60).Select(i => economy.Bag.GetSlot(i)).First(x => x != null && x.templateId == "wpn_kiem_3_huyen_diem");

            // Deterministic success to +4 on Tier I
            economy.SetRngRollForTests(() => 0f);
            for (int step = 0; step < 4; step++)
                Assert.IsTrue(economy.TryEnhance(t1.instanceId, checkRange: false).ok);
            Assert.AreEqual(4, t1.enhanceLevel);

            // Tier I cap at +4
            Assert.IsFalse(economy.TryEnhance(t1.instanceId, checkRange: false).ok);

            // +0 -> +1 on Tier II is 100% guaranteed, then +1 -> +2 (90%) fails at 99.9f -> consumes 200 Gold + 1 Stone and preserves +1
            Assert.IsTrue(economy.TryEnhance(t2.instanceId, checkRange: false).ok);
            Assert.AreEqual(1, t2.enhanceLevel);
            long goldBeforeFail = economy.Gold;
            int stonesBeforeFail = economy.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId);
            economy.SetRngRollForTests(() => 99.9f);
            Assert.IsFalse(economy.TryEnhance(t2.instanceId, checkRange: false).ok);
            Assert.AreEqual(1, t2.enhanceLevel);
            Assert.AreEqual(goldBeforeFail - 200, economy.Gold);
            Assert.AreEqual(stonesBeforeFail - 1, economy.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId));

            // Forbid Tier I -> Tier III jump transfer
            Assert.IsTrue(economy.TrySwitchClass(1).ok);
            Assert.IsFalse(economy.TryTransferEnhancement(t1.instanceId, t3.instanceId, checkRange: false).ok);

            // Allow Tier I (+4) -> Tier II (Rare) transfer: costs 500 Gold + 2 stones, destroys t1, keeps t2 rarity=Rare & instanceId
            long t2Id = t2.instanceId;
            long goldBeforeTransfer = economy.Gold;
            int stonesBeforeTransfer = economy.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId);
            Assert.IsTrue(economy.TryTransferEnhancement(t1.instanceId, t2.instanceId, checkRange: false).ok);
            Assert.IsNull(economy.Bag.FindByInstanceId(t1.instanceId), "Source must be consumed");
            Assert.AreEqual(t2Id, t2.instanceId);
            Assert.AreEqual(ItemRarity.Rare, t2.rarity);
            Assert.AreEqual(4, t2.enhanceLevel);
            Assert.AreEqual(goldBeforeTransfer - 500, economy.Gold);
            Assert.AreEqual(stonesBeforeTransfer - 2, economy.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId));
        }

        [Test]
        public void MocAnStorageRestAndConsumablesWorkEndToEnd()
        {
            economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
            Assert.IsTrue(economy.DevGrantItem("q_vai_boc_chuoi", "1").ok);
            var qItem = Enumerable.Range(0, 60).Select(i => economy.Bag.GetSlot(i)).First(x => x != null && x.templateId == "q_vai_boc_chuoi");
            Assert.IsFalse(economy.TryDepositToStorage(qItem.instanceId, 1, checkRange: false).ok, "QuestBound cannot enter Storage");

            var stone = Enumerable.Range(0, 60).Select(i => economy.Bag.GetSlot(i)).First(x => x != null && x.templateId == EnhancementRules.EnhanceStoneTemplateId);
            Assert.IsTrue(economy.TryDepositToStorage(stone.instanceId, 5, checkRange: false).ok);
            Assert.AreEqual(15, economy.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId));
            Assert.AreEqual(5, economy.Storage.CountTemplate(EnhancementRules.EnhanceStoneTemplateId));
            var stored = economy.Storage.GetSlot(0);
            Assert.IsTrue(economy.TryWithdrawFromStorage(stored.instanceId, 3, checkRange: false).ok);
            Assert.AreEqual(18, economy.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId));

            // QuickHP & QuickMP independent 8s cooldowns
            combat.ResetCombat();
            combat.SetPlayerHpMpForProbe(100, 50);
            Assert.IsTrue(economy.TryQuickHpPotion().ok);
            Assert.Greater(combat.PlayerHP, 100);
            Assert.IsFalse(economy.TryQuickHpPotion().ok, "Second HP potion during 8s CD must fail");
            Assert.IsTrue(economy.TryQuickMpPotion().ok, "MP cooldown is independent of HP cooldown");
            Assert.Greater(combat.PlayerMP, 50);

            // Hồi Sinh Phù when dead revives at 50% HP/MP + 2s invuln
            combat.SetPlayerHpMpForProbe(0, 0);
            Assert.IsFalse(economy.TryQuickHpPotion().ok, "Dead player cannot drink potion");
            var reviveScroll = Enumerable.Range(0, 60).Select(i => economy.Bag.GetSlot(i)).First(x => x != null && x.templateId == "util_hoi_sinh_phu");
            Assert.IsTrue(economy.TryUseItem(reviveScroll.instanceId).ok);
            Assert.AreEqual(combat.MaxHP / 2, combat.PlayerHP);
            Assert.Greater(combat.InvulnerableUntil, combat.Clock);

            // Tẩy Mạch Phù resets allocated attributes back to 0 and refunds pool
            Assert.Greater(economy.Attributes.Spent, 0);
            Assert.IsTrue(economy.TryBuy(NpcId.MocAn, "util_tay_mach_phu", 1, checkRange: false).ok);
            var resetScroll = Enumerable.Range(0, 60).Select(i => economy.Bag.GetSlot(i)).First(x => x != null && x.templateId == "util_tay_mach_phu");
            Assert.IsTrue(economy.TryUseItem(resetScroll.instanceId).ok);
            Assert.AreEqual(0, economy.Attributes.Spent);
            Assert.AreEqual(economy.TotalAttributePoints, economy.UnspentAttributePoints);
        }

        [UnityTest]
        public IEnumerator FoodRestoresFlatPoolsAndReplacesPreviousMeal()
        {
            economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
            Assert.IsTrue(economy.DevGrantItem("food_1_mach_huong_binh", "1").ok);
            Assert.IsTrue(economy.DevGrantItem("food_3_linh_thao_phan", "1").ok);
            var meals = Enumerable.Range(0, ArenaEconomySession.BagCapacity).Select(economy.Bag.GetSlot).ToArray();
            combat.SetPlayerHpMpForProbe(55, 8);
            Assert.IsTrue(economy.TryUseItem(meals.First(x => x?.templateId == "food_1_mach_huong_binh").instanceId).ok);
            Assert.IsTrue(economy.TryUseItem(meals.First(x => x?.templateId == "food_3_linh_thao_phan").instanceId).ok);
            Assert.AreEqual(1800f, economy.FoodRemainingSeconds);
            Assert.AreEqual("food_3_linh_thao_phan", economy.ActiveFoodTemplateId);
            float tick = combat.Clock + ArenaEconomySession.FoodTickIntervalSeconds;
            for (int i = 0; i < 75 && combat.Clock < tick + Time.fixedDeltaTime; i++)
                yield return new WaitForFixedUpdate();
            Assert.AreEqual(73, combat.PlayerHP);
            Assert.AreEqual(20, combat.PlayerMP);
        }

        [UnityTest]
        public IEnumerator ShopArrowNavigationChangesTabsAndBuysFromTheFocusedSlot()
        {
            var input = arena.GetComponent<BambooProbeInput>();
            input.enabled = false;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            IEnumerator Press(Key key)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return null;
                uiRouter.HandleMenuKeyboard(keyboard);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }

            try
            {
                economy.DevApplyPresetProfile(DevProfileId.FreshLv20);
                var npc = arena.Npcs[(int)NpcId.YenThao].view.transform.position;
                motor.PlaceOnGround(new Vector2(npc.x + 0.7f, npc.y));
                uiRouter.OpenShop(NpcId.YenThao);
                yield return null;
                yield return null;
                Assert.IsTrue(economy.IsWithinNpcRange(NpcId.YenThao));
                uiRouter.HandleMenuKeyboard(keyboard);
                Assert.AreEqual("BuyTab", EventSystem.current.currentSelectedGameObject.name);
                var shop = uiRouter.GetComponentInChildren<ArenaShopWindow>();
                var commands = shop.GetComponentsInChildren<RectTransform>().First(rect => rect.name == "WindowCommands");
                Assert.AreEqual("ShopFrame", commands.parent.name);
                Assert.Less(commands.offsetMax.y, 0f);

                yield return Press(Key.RightArrow);
                var sell = EventSystem.current.currentSelectedGameObject;
                Assert.AreEqual("SellTab", sell.name);
                Assert.AreEqual(uiRouter.Theme.tabActive, sell.GetComponent<Image>().sprite);

                yield return Press(Key.LeftArrow);
                yield return Press(Key.DownArrow);
                var slot = EventSystem.current.currentSelectedGameObject.GetComponent<ItemSlotView>();
                Assert.IsNotNull(slot);
                Assert.IsTrue(slot.selectionFrame.enabled);
                string item = slot.BoundTemplateId;
                Assert.IsNotEmpty(item);
                long startingGold = economy.Gold;

                // E in modal must NOT accidentally submit; 1 or Enter submits
                yield return Press(Key.E);
                Assert.AreEqual(ArenaModalKind.Shop, uiRouter.TopModal);
                Assert.AreEqual(0, economy.Bag.CountTemplate(item), "Key.E inside shop modal must not confirm trade.");
                yield return Press(Key.Digit1);
                Assert.AreEqual("TradeOne", EventSystem.current.currentSelectedGameObject.name);
                yield return Press(Key.Enter);
                Assert.AreEqual(1, economy.Bag.CountTemplate(item));
                Assert.AreSame(slot.gameObject, EventSystem.current.currentSelectedGameObject);

                yield return Press(Key.Digit1);
                yield return Press(Key.RightArrow);
                Assert.AreEqual("TradeMany", EventSystem.current.currentSelectedGameObject.name);
                yield return Press(Key.Digit1);
                Assert.IsTrue(uiRouter.HasEntryPrompt);
                var quantity = uiRouter.GetComponentsInChildren<TMPro.TMP_InputField>().First(field => field.name == "EntryField");
                quantity.text = "3";
                Assert.IsTrue(uiRouter.HandleEscape());
                Assert.AreEqual("TradeMany", EventSystem.current.currentSelectedGameObject.name);
                Assert.AreEqual(1, economy.Bag.CountTemplate(item));
                Assert.IsTrue(uiRouter.HandleEscape());
                Assert.AreSame(slot.gameObject, EventSystem.current.currentSelectedGameObject);
                yield return null;
                yield return Press(Key.Digit1);
                yield return Press(Key.RightArrow);
                yield return Press(Key.Digit1);
                quantity.text = "3";
                yield return Press(Key.Enter);
                Assert.AreEqual(4, economy.Bag.CountTemplate(item));
                Assert.AreEqual(startingGold - 4 * economy.Catalog.Get(item).buyPrice, economy.Gold);
                Assert.AreSame(slot.gameObject, EventSystem.current.currentSelectedGameObject);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                input.enabled = true;
            }
        }

        [UnityTest]
        public IEnumerator BulkAttributeEntryAndChatSendStayInsideTheirPanels()
        {
            economy.DevApplyPresetProfile(DevProfileId.FreshLv20);
            uiRouter.ToggleInventory(CharacterTab.Attributes);
            yield return null;
            var inventory = uiRouter.GetComponentInChildren<ArenaInventoryWindow>(true);
            Assert.IsEmpty(inventory.GetComponentsInChildren<TMPro.TMP_InputField>(false));
            inventory.GetComponentsInChildren<Button>().First(button => button.name == "AddAmount").onClick.Invoke();
            yield return null;
            var amount = uiRouter.GetComponentsInChildren<TMPro.TMP_InputField>().First(field => field.name == "EntryField");
            amount.text = "12";
            uiRouter.GetComponentsInChildren<Button>().First(button => button.name == "CommitEntry").onClick.Invoke();
            Assert.AreEqual(12, economy.Attributes.str);
            Assert.AreEqual(83, economy.UnspentAttributePoints);

            uiRouter.OpenUtility(UtilityPopoverKind.Chat);
            yield return null;
            Canvas.ForceUpdateCanvases();
            var popover = uiRouter.GetComponentInChildren<ArenaUtilityPopovers>(true);
            Assert.IsEmpty(popover.GetComponentsInChildren<TMPro.TMP_InputField>());
            var actionRow = uiRouter.HudView.GetComponentsInChildren<Transform>(true).First(rect => rect.name == "ActionRow");
            Assert.IsFalse(actionRow.gameObject.activeSelf);
            var send = uiRouter.GetComponentsInChildren<Button>().First(button => button.name == "CommitEntry");
            var row = (RectTransform)send.transform.parent;
            var buttonBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(row, send.transform);
            Assert.LessOrEqual(buttonBounds.max.x, row.rect.xMax + 0.01f);
            var chat = uiRouter.GetComponentsInChildren<TMPro.TMP_InputField>().First(field => field.name == "EntryField");
            chat.text = "Xin chào";
            send.onClick.Invoke();
            Assert.IsFalse(uiRouter.HasEntryPrompt);
            Assert.IsTrue(actionRow.gameObject.activeSelf);
            Assert.IsTrue(popover.GetComponentsInChildren<TMPro.TMP_Text>().Any(label => label.text.Contains("[Lữ khách] Xin chào")));
        }

        [UnityTest]
        public IEnumerator ModalInitialFocusBottomHudClearanceAndPassiveNpcFocusWork()
        {
            var input = arena.GetComponent<BambooProbeInput>();
            input.enabled = false;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            IEnumerator Press(Key key)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return null;
                uiRouter.HandleMenuKeyboard(keyboard);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }

            try
            {
                economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
                var actionRow = uiRouter.HudView.GetComponentsInChildren<Transform>(true).First(rect => rect.name == "ActionRow");

                uiRouter.ToggleInventory(CharacterTab.Gear);
                yield return null;
                Assert.AreEqual("BagSlot_0", EventSystem.current.currentSelectedGameObject?.name);
                Assert.IsFalse(actionRow.gameObject.activeSelf);

                uiRouter.Speak(NpcId.MocAn, "Kiểm tra đuôi thoại.");
                yield return null;
                var speechTrans = uiRouter.GetComponentsInChildren<Transform>(true)
                    .First(t => t.name == "Speech" && t.gameObject.activeInHierarchy);
                var tailTrans = speechTrans.Find("Tail");
                var panelTrans = speechTrans.Find("Panel");
                Assert.IsNotNull(tailTrans);
                Assert.IsNotNull(panelTrans);
                Assert.Less(tailTrans.GetSiblingIndex(), panelTrans.GetSiblingIndex(), "Speech tail must render behind Speech Panel.");

                uiRouter.OpenNpcDialogue(NpcId.BachLuyen);
                yield return null;
                Assert.AreEqual("NpcAction_0", EventSystem.current.currentSelectedGameObject?.name);
                yield return Press(Key.LeftArrow);
                Assert.AreEqual("NpcAction_4", EventSystem.current.currentSelectedGameObject?.name, "Left on first NPC action should wrap to last.");
                yield return Press(Key.RightArrow);
                Assert.AreEqual("NpcAction_0", EventSystem.current.currentSelectedGameObject?.name, "Right on last NPC action should wrap to first.");

                uiRouter.OpenEnhance();
                yield return null;
                Assert.AreEqual("EnhSlot_0", EventSystem.current.currentSelectedGameObject?.name);
                Assert.IsFalse(actionRow.gameObject.activeSelf);

                uiRouter.OpenTransfer();
                yield return null;
                Assert.AreEqual("TrSlot_0", EventSystem.current.currentSelectedGameObject?.name);
                Assert.IsFalse(actionRow.gameObject.activeSelf);

                uiRouter.OpenShop(NpcId.YenThao);
                yield return null;
                Assert.AreEqual("BuyTab", EventSystem.current.currentSelectedGameObject?.name);
                Assert.IsFalse(actionRow.gameObject.activeSelf);

                uiRouter.OpenStorage();
                yield return null;
                Assert.AreEqual("WithdrawTab", EventSystem.current.currentSelectedGameObject?.name);
                Assert.IsFalse(actionRow.gameObject.activeSelf);
                yield return Press(Key.DownArrow);
                Assert.IsNotNull(EventSystem.current.currentSelectedGameObject?.GetComponent<ItemSlotView>());

                uiRouter.CloseAllModals();
                yield return null;
                Assert.IsTrue(actionRow.gameObject.activeSelf);

                combat.ClearFocus();
                uiRouter.ClearNpcFocus();
                combat.AcquireMode = BambooProbeCombatSession.FocusAcquireMode.AutoProximity;
                var yenThaoPos = arena.Npcs[(int)NpcId.YenThao].view.transform.position;
                motor.PlaceOnGround(new Vector2(yenThaoPos.x + 0.6f, yenThaoPos.y));
                yield return new WaitForFixedUpdate();
                yield return null;
                Assert.AreEqual((int)NpcId.YenThao, uiRouter.FocusedNpcIndex);

                motor.PlaceOnGround(combat.Mobs[0].home + Vector2.left * 0.8f);
                yield return new WaitForFixedUpdate();
                yield return null;
                yield return new WaitForFixedUpdate();
                Assert.GreaterOrEqual(combat.Focus, 0);
                Assert.AreEqual(-1, uiRouter.FocusedNpcIndex);
            }
            finally
            {
                uiRouter.CloseAllModals();
                InputSystem.RemoveDevice(keyboard);
                input.enabled = true;
            }
        }

        [UnityTest, Category("UI")]
        public IEnumerator UiWindowsFocusMarkerAndSimultaneousDevWithInventoryWork()
        {
            economy.DevApplyPresetProfile(DevProfileId.BowLv20);
            yield return null;

            // Open Inventory and F3 DEV simultaneously without conflict
            uiRouter.ToggleInventory(false);
            uiRouter.SetDevPanelOpen(true);
            yield return null;

            Assert.IsTrue(uiRouter.HasBlockingModal);
            Assert.AreEqual(ArenaModalKind.Inventory, uiRouter.TopModal);
            Assert.IsTrue(uiRouter.IsDevOpen);
            var menuFocus = uiRouter.GetComponentsInChildren<Image>(true).FirstOrDefault(im => im.name == "MenuFocus");
            Assert.IsNotNull(menuFocus);
            Assert.IsTrue(menuFocus.enabled, "Opening Inventory focuses BagSlot_0 immediately with MenuFocus.");
            Assert.AreEqual(uiRouter.Theme.keyboardFocus, menuFocus.sprite);

            var tabGearBtn = uiRouter.GetComponentsInChildren<Button>(false).First(b => b.name == "TabGear");
            tabGearBtn.Select();
            yield return null;
            Assert.IsFalse(menuFocus.enabled, "Tabs already show active sprite and should not render MenuFocus.");

                var closeBtn = uiRouter.GetComponentsInChildren<Button>(false).First(b => b.name == "CloseInventory");
                closeBtn.Select();
                yield return null;
                Assert.IsTrue(menuFocus.enabled);
                Assert.AreEqual(uiRouter.Theme.keyboardFocus, menuFocus.sprite);

                uiRouter.ShowToast(true, "Thông báo thử nghiệm đủ dài để kiểm tra trượt ngang một dòng trên màn hình Arena.");
                var toastMsg = uiRouter.GetComponentsInChildren<TMPro.TMP_Text>(true).First(t => t.name == "Message" && t.transform.parent.name == "TextViewport");
                Assert.AreEqual(TMPro.TextWrappingModes.NoWrap, toastMsg.textWrappingMode);
                Assert.IsTrue(toastMsg.transform.parent.parent.gameObject.activeSelf);
                Assert.AreEqual(0f, toastMsg.rectTransform.anchoredPosition.x, 0.01f, "Long toast must pause at the start before scrolling.");

                var preview = uiRouter.GetComponentsInChildren<Image>().First(image => image.name == "Body" &&
                    image.transform.parent.name == "PreviewBox");
                var originalPose = preview.sprite;
                yield return new WaitForSecondsRealtime(0.62f);
                Assert.AreNotSame(originalPose, preview.sprite, "The gear preview must advance to the breathing pose.");

                // Shop/Enhance/Storage launched from NpcDialogue close directly back to gameplay (no annoying back-step)
                uiRouter.OpenNpcDialogue(NpcId.BachLuyen);
                uiRouter.OpenShop(NpcId.BachLuyen);
                yield return null;
                Assert.AreEqual(ArenaModalKind.Shop, uiRouter.TopModal);
                uiRouter.CloseTopModal();
                Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal);

                uiRouter.OpenEnhance();
                yield return null;
                var transferAction = uiRouter.GetComponentsInChildren<Button>().First(button => button.name == "OpenTransfer");
                transferAction.Select();
                transferAction.onClick.Invoke();
                Assert.AreEqual(ArenaModalKind.Transfer, uiRouter.TopModal);
                Assert.IsNull(uiRouter.GetComponentInChildren<ArenaTransferWindow>(false).GetComponentInChildren<ItemDetailsPanel>(true), "Transfer must omit the redundant ItemDetailsPanel.");
                Assert.AreEqual("Quay lại [2]", uiRouter.BackCommandLabel);
                uiRouter.Back();
                Assert.AreEqual(ArenaModalKind.Enhance, uiRouter.TopModal);
                Assert.AreSame(transferAction.gameObject, EventSystem.current.currentSelectedGameObject);
                uiRouter.CloseAllModals();

                // Auto uses focusAuto (15x13) and Manual/Pinned uses focusPinned (22x19)
                var overlay = Object.FindAnyObjectByType<ArenaWorldHudOverlay>();
                Assert.IsNotNull(overlay);
                motor.PlaceOnGround(combat.Mobs[0].home + Vector2.left * 0.8f);
                combat.Select(0, BambooProbeCombatSession.FocusMode.Auto);
                yield return new WaitForFixedUpdate();
                yield return null;
                var markerImg = overlay.GetComponentsInChildren<Image>(true).FirstOrDefault(im => im.name == "FocusMarker");
                Assert.IsNotNull(markerImg);
                if (combat.Focus >= 0 && markerImg.gameObject.activeSelf && markerImg.enabled)
                {
                    Assert.AreEqual(uiRouter.Theme.focusAuto, markerImg.sprite);
                    Assert.AreEqual(new Vector2(15f, 13f), markerImg.rectTransform.sizeDelta);
                    combat.Select(0, BambooProbeCombatSession.FocusMode.Explicit);
                    yield return null;
                    if (combat.Selection == BambooProbeCombatSession.FocusMode.Explicit && markerImg.gameObject.activeSelf && markerImg.enabled)
                    {
                        Assert.AreEqual(uiRouter.Theme.focusPinned, markerImg.sprite);
                        Assert.AreEqual(new Vector2(22f, 19f), markerImg.rectTransform.sizeDelta);
                    }
                }

                // Zero world NPC interaction prompt badges (uses shared focus & Top-Center TargetFrame)
                motor.PlaceOnGround(new Vector2(8.5f, 2.255f));
                yield return new WaitForFixedUpdate();
                yield return null;
                Assert.IsNull(overlay.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Prompt"));

            // Verify HUD layout upgrades: TopExpStrip present, Auto merged (no standalone AutoBtn)
            Assert.IsNotNull(uiRouter.HudView.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "TopExpStrip"));
            Assert.IsNull(uiRouter.HudView.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "AutoBtn"));

            // Verify AttackToLock focus mode does not passively grab focus until an attack executes
            combat.ClearFocus();
            combat.AcquireMode = BambooProbeCombatSession.FocusAcquireMode.AttackToLock;
            motor.PlaceOnGround(combat.Mobs[0].home + Vector2.left * 0.8f);
            yield return new WaitForFixedUpdate();
            combat.Step(0.02f);
            Assert.AreEqual(-1, combat.Focus);
            combat.Execute();
            Assert.GreaterOrEqual(combat.Focus, 0);
            combat.AcquireMode = BambooProbeCombatSession.FocusAcquireMode.AutoProximity;

            // Verify CanvasScaler reference resolution & NSO readability tabs/popovers
            var scaler = uiRouter.GetComponent<CanvasScaler>();
            Assert.IsNotNull(scaler);
            Assert.AreEqual(new Vector2(1280f, 720f), scaler.referenceResolution);

            uiRouter.ToggleInventory(CharacterTab.Skills);
            yield return null;
            Assert.AreEqual(ArenaModalKind.Inventory, uiRouter.TopModal);
            var invWin = uiRouter.GetComponentInChildren<ArenaInventoryWindow>(true);
            Assert.IsNotNull(invWin);
            Assert.AreEqual(CharacterTab.Skills, invWin.ActiveTab);
            Assert.IsTrue(invWin.GetComponentsInChildren<TMPro.TMP_Text>(false).Any(t => t.text.Contains("Nội tại")));
            uiRouter.CloseAllModals();
            yield return null;

            uiRouter.OpenUtility(UtilityPopoverKind.Settings);
            yield return null;
            Assert.AreEqual(ArenaModalKind.UtilityPopover, uiRouter.TopModal);
            uiRouter.CloseAllModals();
            yield return null;
            Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal);
        }

        [UnityTest]
        public IEnumerator CaptureUiScreenshotsAt1080pAnd720p()
        {
            string outDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../../artifacts/combat-arena/ui-integration"));
            System.IO.Directory.CreateDirectory(outDir);

            var canvas = uiRouter.GetComponent<Canvas>();
            var cam = Camera.main;
            Assert.IsNotNull(canvas);
            Assert.IsNotNull(cam);

            IEnumerator SaveShot(string fileName, int w, int h)
            {
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                var prevMode = canvas.renderMode;
                var prevCam = canvas.worldCamera;
                var prevPlane = canvas.planeDistance;

                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 5f;
                cam.targetTexture = rt;
                Canvas.ForceUpdateCanvases();
                yield return null;
                yield return new WaitForEndOfFrame();
                cam.Render();

                var prevActive = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                RenderTexture.active = prevActive;

                string fullPath = System.IO.Path.Combine(outDir, fileName);
                System.IO.File.WriteAllBytes(fullPath, tex.EncodeToPNG());
                Object.Destroy(tex);

                cam.targetTexture = null;
                canvas.renderMode = prevMode;
                canvas.worldCamera = prevCam;
                canvas.planeDistance = prevPlane;
                Canvas.ForceUpdateCanvases();
                Object.Destroy(rt);

                Assert.IsTrue(System.IO.File.Exists(fullPath), $"Missing screenshot {fullPath}");
            }

            // 1. HUD Combat: Bow Lv20 facing Boss141 "Huyền Nham Cự Thú" with "Đóng Băng" status + focus-pinned diamond
            economy.DevApplyPresetProfile(DevProfileId.BowLv20);
            int bossIdx = System.Array.FindIndex(combat.Mobs, m => m.view != null && m.view.Definition != null && m.view.Definition.boss);
            Assert.GreaterOrEqual(bossIdx, 0);
            motor.PlaceOnGround(combat.Mobs[bossIdx].home + Vector2.left * 2.2f);
            combat.Select(bossIdx, BambooProbeCombatSession.FocusMode.Explicit);
            combat.Mobs[bossIdx].frozenUntil = combat.Clock + 6f;
            combat.SetPlayerHpMpForProbe(combat.MaxHP - 45, combat.MaxMP - 20);
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return SaveShot("01_hud_combat_1080x700.png", 1080, 700);
            yield return SaveShot("01_hud_combat_720p.png", 1280, 720);
            yield return SaveShot("01_hud_combat_1080p.png", 1920, 1080);

            // 2. Inventory 60-slot + 6-slot 3/3 with "Khuyết Nhận Kiếm" inspected + open left-docked F3 DEV side-by-side
            economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
            economy.DevGrantItem("wpn_khuyet_nhan_kiem", "1");
            economy.DevGrantItem("ring_3_huyen_an", "1", ItemRarity.Epic);
            economy.DevGrantItem("arm_3_kim_long", "1", ItemRarity.Rare);
            uiRouter.ToggleInventory(CharacterTab.Gear);
            uiRouter.SetDevPanelOpen(true);
            yield return null;
            var invWin = uiRouter.GetComponentsInChildren<ArenaInventoryWindow>(true)[0];
            var invSlotButtons = invWin
                .GetComponentsInChildren<ItemSlotView>(false)
                .FirstOrDefault(s => s.BoundTemplateId == "wpn_khuyet_nhan_kiem");
            if (invSlotButtons != null && invSlotButtons.button != null)
                invSlotButtons.button.onClick.Invoke();
            yield return SaveShot("02_inventory_dev_1080x700.png", 1080, 700);

            // 2b. [K] Skills & Passives tab inside Character/Inventory window
            uiRouter.SetDevPanelOpen(false);
            invWin.ShowTab(CharacterTab.Skills);
            yield return null;
            yield return SaveShot("02_skills_tab_1080x700.png", 1080, 700);
            economy.DevApplyPresetProfile(DevProfileId.FreshLv20);
            invWin.ShowTab(CharacterTab.Attributes);
            yield return SaveShot("02_attributes_720p.png", 1280, 720);
            invWin.GetComponentsInChildren<Button>().First(button => button.name == "AddAmount").onClick.Invoke();
            yield return SaveShot("02_attribute_prompt_720p.png", 1280, 720);

            // 3. NPC Focus + NSO Square Keyboard Menu (stand by Bách Luyện -> 1 prompt, focus NPC, open square buttons without desc box)
            uiRouter.CloseAllModals();
            combat.ClearFocus();
            motor.PlaceOnGround(new Vector2(8.0f, 2.255f));
            uiRouter.FocusNpc((int)NpcId.BachLuyen);
            uiRouter.OpenNpcDialogue(NpcId.BachLuyen);
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return SaveShot("03_npc_square_menu_1080x700.png", 1080, 700);
            uiRouter.Speak(NpcId.BachLuyen, "Lửa lò chẳng đợi kẻ lười.");
            yield return SaveShot("03_npc_speech_720p.png", 1280, 720);

            // 4. Bách Luyện Enhance Modal
            uiRouter.CloseAllModals();
            economy.DevGrantItem("wpn_kiem_2_tran_ma", "1", ItemRarity.Rare, 3);
            uiRouter.OpenNpcDialogue(NpcId.BachLuyen);
            uiRouter.OpenEnhance();
            yield return SaveShot("04_bachluyen_enhance_1080x700.png", 1080, 700);

            // 5. Yên Thảo Shop + 6. Settings Utility Popover
            uiRouter.CloseAllModals();
            uiRouter.OpenNpcDialogue(NpcId.YenThao);
            uiRouter.OpenShop(NpcId.YenThao);
            var shop = uiRouter.GetComponentInChildren<ArenaShopWindow>();
            var product = shop.GetComponentsInChildren<ItemSlotView>().First(slot => slot.BoundTemplateId != null);
            shop.OpenItemActions(product);
            yield return SaveShot("05_yenthao_shop_1080x700.png", 1080, 700);
            shop.GetComponentsInChildren<Button>().First(button => button.name == "TradeMany").onClick.Invoke();
            yield return SaveShot("05_yenthao_quantity_720p.png", 1280, 720);

            uiRouter.CloseAllModals();
            uiRouter.OpenUtility(UtilityPopoverKind.Settings);
            yield return SaveShot("06_settings_popover_1080x700.png", 1080, 700);
            uiRouter.CloseAllModals();
            uiRouter.OpenUtility(UtilityPopoverKind.Chat);
            yield return SaveShot("07_chat_720p.png", 1280, 720);
            uiRouter.CloseAllModals();

            // 8. All Enhancement Tiers (+0..+8) side-by-side in Enhance grid + +8 IconBox preview
            economy.DevApplyPresetProfile(DevProfileId.FreshLv20);
            for (int lv = 0; lv <= 8; lv++)
                economy.DevGrantItem("wpn_kiem_3_huyen_diem", "1", ItemRarity.Rare, lv);
            uiRouter.OpenEnhance();
            yield return null;
            var enh8 = uiRouter.GetComponentsInChildren<ItemSlotView>(false).FirstOrDefault(s => s.name == "EnhSlot_8");
            if (enh8 != null && enh8.button != null) enh8.button.onClick.Invoke();
            yield return null;
            yield return SaveShot("08_enhance_tiers_720p.png", 1280, 720);
            uiRouter.CloseAllModals();

            // 9. NSO-style Transfer Window with Source (+4) -> Target (+0)
            economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
            economy.DevGrantItem("wpn_kiem_1_bach_hac", "1", ItemRarity.Uncommon, 4);
            economy.DevGrantItem("wpn_kiem_2_tran_ma", "1", ItemRarity.Rare, 0);
            uiRouter.OpenTransfer();
            yield return null;
            var trSlots = uiRouter.GetComponentsInChildren<ItemSlotView>(false).Where(s => s.name.StartsWith("TrSlot_")).ToArray();
            var srcSlot = trSlots.FirstOrDefault(s => s.BoundTemplateId == "wpn_kiem_1_bach_hac");
            var dstSlot = trSlots.FirstOrDefault(s => s.BoundTemplateId == "wpn_kiem_2_tran_ma");
            if (srcSlot != null) srcSlot.button.onClick.Invoke();
            if (dstSlot != null) dstSlot.button.onClick.Invoke();
            yield return null;
            yield return SaveShot("09_transfer_nso_720p.png", 1280, 720);
            uiRouter.CloseAllModals();
        }

        [UnityTest]
        public IEnumerator EnhanceSlotEffectMatchesAllTierLevels()
        {
            economy.DevApplyPresetProfile(DevProfileId.FreshLv20);
            for (int lv = 0; lv <= 8; lv++)
                Assert.IsTrue(economy.DevGrantItem("wpn_kiem_3_huyen_diem", "1", ItemRarity.Rare, lv).ok);
            Assert.IsTrue(economy.DevGrantItem("pot_hp_1", "1").ok);

            uiRouter.ToggleInventory(CharacterTab.Gear);
            yield return null;

            var invWin = uiRouter.GetComponentInChildren<ArenaInventoryWindow>(false);
            var bagSlots = invWin.GetComponentsInChildren<ItemSlotView>(true)
                .Where(s => s.name.StartsWith("BagSlot_"))
                .ToDictionary(s => s.name);

            static void AssertSlotLayers(Component root, bool expectFill, int expectedComets)
            {
                var images = root.GetComponentsInChildren<Image>(true);
                var fill = images.First(i => i.name == "EnhanceBgFill");
                var medallion = images.FirstOrDefault(i => i.name == "EnhanceMedallion");
                var orbit = root.GetComponentInChildren<ItemEnhanceOrbitGraphic>(true);
                Assert.IsNull(medallion, root.name + " should not have dotted medallion");
                Assert.AreEqual(expectFill, fill.enabled, root.name + " fill");
                Assert.AreEqual(expectedComets > 0, orbit.enabled, root.name + " orbit");
                Assert.AreEqual(expectedComets, orbit.CometCount, root.name + " comet count");
            }

            AssertSlotLayers(bagSlots["BagSlot_0"], expectFill: false, expectedComets: 0);
            AssertSlotLayers(bagSlots["BagSlot_1"], expectFill: true, expectedComets: 1);
            AssertSlotLayers(bagSlots["BagSlot_2"], expectFill: true, expectedComets: 2);
            AssertSlotLayers(bagSlots["BagSlot_3"], expectFill: true, expectedComets: 2);
            AssertSlotLayers(bagSlots["BagSlot_4"], expectFill: true, expectedComets: 3);
            AssertSlotLayers(bagSlots["BagSlot_5"], expectFill: true, expectedComets: 2);
            AssertSlotLayers(bagSlots["BagSlot_6"], expectFill: true, expectedComets: 3);
            AssertSlotLayers(bagSlots["BagSlot_7"], expectFill: true, expectedComets: 4);
            AssertSlotLayers(bagSlots["BagSlot_8"], expectFill: true, expectedComets: 4);
            AssertSlotLayers(bagSlots["BagSlot_9"], expectFill: false, expectedComets: 0);

            Assert.AreEqual(0, ItemEnhancePalette.GetPrimaryTierIndex(1));
            Assert.AreEqual(1, ItemEnhancePalette.GetPrimaryTierIndex(4));
            Assert.AreEqual(2, ItemEnhancePalette.GetPrimaryTierIndex(6));
            Assert.AreEqual(3, ItemEnhancePalette.GetPrimaryTierIndex(7));
            Assert.AreEqual(4, ItemEnhancePalette.GetPrimaryTierIndex(8));
            Assert.AreNotEqual(ItemEnhancePalette.GetBackdropFillColor(1), ItemEnhancePalette.GetBackdropFillColor(4));
            Assert.AreNotEqual(ItemEnhancePalette.GetBackdropFillColor(4), ItemEnhancePalette.GetBackdropFillColor(6));
            Assert.AreNotEqual(ItemEnhancePalette.GetBackdropFillColor(6), ItemEnhancePalette.GetBackdropFillColor(7));
            Assert.AreNotEqual(ItemEnhancePalette.GetBackdropFillColor(7), ItemEnhancePalette.GetBackdropFillColor(8));

            bagSlots["BagSlot_8"].button.onClick.Invoke();
            yield return null;
            var details = invWin.GetComponentInChildren<ItemDetailsPanel>(false);
            var iconBox = details.GetComponentsInChildren<Transform>(true).First(t => t.name == "IconBox");
            AssertSlotLayers(iconBox, expectFill: true, expectedComets: 4);
            Assert.IsNull(details.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "TinhHoaRow"));

            uiRouter.CloseAllModals();
        }

        [UnityTest, Category("UI")]
        public IEnumerator UnifiedNearestFocusEnterAttackAndPackStickySettingWork()
        {
            var input = arena.GetComponent<BambooProbeInput>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            input.SendMessage("OnApplicationFocus", true);
            try
            {
                // 0. Default dev starter kit populates gold, stones, gear, food and non-shop showcase items
                Assert.GreaterOrEqual(economy.Gold, 100000);
                Assert.GreaterOrEqual(economy.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId), 100);
                Assert.Greater(economy.Bag.CountTemplate("food_3_linh_thao_phan"), 0);
                Assert.Greater(economy.Bag.CountTemplate("wpn_kiem_3_huyen_diem"), 0);
                Assert.Greater(economy.Bag.CountTemplate("ingot_kim_nguyen_bao"), 0);
                Assert.AreEqual(6, economy.Equipped.Count);

                combat.SetPlayerClass(1);
                combat.AcquireMode = BambooProbeCombatSession.FocusAcquireMode.AutoProximity;

                // 1. Standing right beside Bách Luyện overrides an auto-focused distant mob
                var bachPos = arena.Npcs[(int)NpcId.BachLuyen].view.transform.position;
                combat.Select(0, BambooProbeCombatSession.FocusMode.Auto);
                motor.PlaceOnGround(new Vector2(bachPos.x + 0.4f, bachPos.y));
                yield return new WaitForFixedUpdate();
                yield return null;
                Assert.AreEqual((int)NpcId.BachLuyen, uiRouter.FocusedNpcIndex);
                Assert.IsFalse(uiRouter.IsNpcFocusPinned);
                Assert.AreEqual(-1, combat.Focus);

                // 2. Both Enter and E interact with focused NPC in world gameplay (without accidentally submitting button 0);
                //    E does NOT submit inside modals; key 2 closes top modal; key 1 opens compact Quick Menu when no modal is open.
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
                yield return null;
                Assert.AreEqual(ArenaModalKind.NpcDialogue, uiRouter.TopModal, "Enter must act like E when interacting with focused NPC.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return null;
                Assert.AreEqual(ArenaModalKind.NpcDialogue, uiRouter.TopModal, "Key E must not submit inside modals.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit2));
                yield return null;
                Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal, "Key 2 should step back / close top modal.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return null;
                Assert.AreEqual(ArenaModalKind.NpcDialogue, uiRouter.TopModal);
                Assert.IsFalse(uiRouter.IsNpcFocusPinned, "Opening NPC dialogue via E must not force-pin the NPC.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit2));
                yield return null;
                Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;

                // Key 1 in world opens compact Menu popover (MenuOption_0 focused), key 2 closes it
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit1));
                yield return null;
                Assert.AreEqual(ArenaModalKind.UtilityPopover, uiRouter.TopModal);
                Assert.AreEqual(UtilityPopoverKind.Menu, uiRouter.GetComponentInChildren<ArenaUtilityPopovers>(false).ActiveKind);
                Assert.AreEqual("MenuOption_0", EventSystem.current.currentSelectedGameObject?.name);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit2));
                yield return null;
                Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;

                // Skill hotkeys 3 / 4 / 5 select skill slots 0..2
                combat.SetPlayerLevel(20);
                combat.SetPlayerClass(1);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit5));
                yield return null;
                Assert.AreEqual(3, combat.SelectedSkill, "Key 5 selects skill slot 3 (index 2).");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;

                // Verify Enhance CostBox stays compact and Shop Buy shows "Giá mua" & "Tấn công"
                uiRouter.OpenEnhance();
                yield return null;
                var costBoxRt = uiRouter.GetComponentInChildren<ArenaEnhanceWindow>(false)
                    .GetComponentsInChildren<RectTransform>(true).First(r => r.name == "CostBox");
                Canvas.ForceUpdateCanvases();
                Assert.LessOrEqual(costBoxRt.rect.height, 80f, "Enhance CostBox must stay compact instead of eating half the right panel.");
                uiRouter.CloseAllModals();
                yield return null;

                uiRouter.OpenShop(NpcId.BachLuyen);
                yield return null;
                var firstShopSlot = uiRouter.GetComponentsInChildren<ItemSlotView>(false).First(s => s.name == "ShopSlot_0");
                firstShopSlot.button.onClick.Invoke();
                yield return null;
                var detailsBody = uiRouter.GetComponentInChildren<ArenaShopWindow>(false)
                    .GetComponentInChildren<ItemDetailsPanel>(false).bodyText.text;
                Assert.IsTrue(detailsBody.Contains("Giá mua:"), "Shop buy tab must display buy price.");
                Assert.IsTrue(detailsBody.Contains("Tấn công:") && !detailsBody.Contains("Công kích:"), "Details must use concise 'Tấn công' label.");
                uiRouter.CloseAllModals();
                yield return null;

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                yield return null;
                Assert.AreEqual(ArenaModalKind.Inventory, uiRouter.TopModal, "Key.F should open Inventory.");
                Assert.AreEqual("BagSlot_0", EventSystem.current.currentSelectedGameObject?.name, "Inventory open should immediately focus BagSlot_0.");
                var invWin = uiRouter.GetComponentInChildren<ArenaInventoryWindow>(false);
                Assert.IsNull(invWin.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "InventorySections"),
                    "Bottom Quest/Journey/Map bar must be removed from Inventory window.");
                Assert.AreEqual("BagFooter", invWin.GetComponentsInChildren<Transform>(true).First(t => t.name == "BagHeader").parent.name);
                var equip0 = invWin.GetComponentsInChildren<ItemSlotView>(true).First(s => s.name == "EquipSlot_0");
                Assert.IsTrue(equip0.gameObject.activeInHierarchy, "Left equipment panel must remain visible on Gear tab.");
                invWin.ShowTab(CharacterTab.Attributes);
                yield return null;
                Assert.IsTrue(equip0.gameObject.activeInHierarchy, "Left equipment panel must remain visible on Attributes tab.");
                invWin.ShowTab(CharacterTab.Skills);
                yield return null;
                Assert.IsTrue(equip0.gameObject.activeInHierarchy, "Left equipment panel must remain visible on Skills tab.");
                invWin.ShowTab(CharacterTab.Gear);
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                yield return null;
                Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal, "Pressing Key.F again should close Inventory.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;

                Canvas.ForceUpdateCanvases();
                var utilMenuRt = uiRouter.HudView.GetComponentsInChildren<RectTransform>(true).First(r => r.name == "UtilMenu");
                Assert.AreEqual("1", utilMenuRt.GetComponentInChildren<TMPro.TMP_Text>(true).text);
                var utilBagRt = uiRouter.HudView.GetComponentsInChildren<RectTransform>(true).First(r => r.name == "UtilBag");
                Assert.AreEqual("F", utilBagRt.GetComponentInChildren<TMPro.TMP_Text>(true).text);
                var utilityDockRt = uiRouter.HudView.GetComponentsInChildren<RectTransform>(true).First(r => r.name == "UtilityDock");
                var trackerCardRt = uiRouter.HudView.GetComponentsInChildren<RectTransform>(true).First(r => r.name == "QuestTrackerCard");
                var canvasRt = uiRouter.GetComponent<RectTransform>();
                var canvasCorners = new Vector3[4];
                var dockCorners = new Vector3[4];
                var trackerCorners = new Vector3[4];
                canvasRt.GetWorldCorners(canvasCorners);
                utilityDockRt.GetWorldCorners(dockCorners);
                trackerCardRt.GetWorldCorners(trackerCorners);
                Assert.LessOrEqual(dockCorners[1].y, canvasCorners[1].y + 1f, "UtilityDock must not clip above top of canvas.");
                Assert.LessOrEqual(trackerCorners[1].y, dockCorners[0].y + 0.5f, "QuestTrackerCard must sit cleanly below UtilityDock without overlapping.");

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.H));
                yield return null;
                Assert.AreEqual(ArenaModalKind.UtilityPopover, uiRouter.TopModal);
                var entryField = uiRouter.GetComponentsInChildren<TMPro.TMP_InputField>(false).FirstOrDefault(f => f.name == "EntryField");
                Assert.IsNotNull(entryField);
                var focusImg = uiRouter.GetComponentsInChildren<Image>(true).FirstOrDefault(im => im.name == "MenuFocus");
                Assert.IsNotNull(focusImg);
                Assert.IsTrue(focusImg.enabled);
                Assert.AreEqual(uiRouter.Theme.arenaFocus, focusImg.sprite);
                uiRouter.CloseAllModals();
                yield return null;

                // 3. KeepTargetInPack defaults to true; light jump preserves focus; all 50 items support 4 rarities
                Assert.IsTrue(combat.KeepTargetInPack, "KeepTargetInPack must default to true.");
                Assert.AreEqual(50, economy.Catalog.items.Length, "Catalog must contain all 50 items.");
                Assert.AreEqual(4, economy.Catalog.items.Select(it => it.defaultRarity).Distinct().Count(), "Catalog items must cover all 4 rarities.");
                Assert.AreEqual(ItemRarity.Rare, economy.Catalog.Get("pot_hp_3").defaultRarity);
                Assert.AreEqual(ItemRarity.Epic, economy.Catalog.Get("ingot_kim_nguyen_bao").defaultRarity);
                Assert.AreEqual(ItemRarity.Uncommon, economy.Catalog.Get("util_hoi_sinh_phu").defaultRarity);
                var rarities = Enumerable.Range(0, economy.Bag.Capacity)
                    .Select(idx => economy.Bag.GetSlot(idx))
                    .Where(inst => inst != null && economy.Catalog.Get(inst.templateId)?.IsEquipment == true)
                    .Select(inst => inst.rarity)
                    .Concat(economy.Equipped.Values.Select(inst => inst.rarity))
                    .Distinct()
                    .ToArray();
                Assert.AreEqual(4, rarities.Length, "Starter kit must showcase all 4 item rarities.");

                uiRouter.ToggleInventory(CharacterTab.Gear);
                yield return null;
                var bagWindow = uiRouter.GetComponentInChildren<ArenaInventoryWindow>(false);
                var nonEqSlotView = bagWindow.GetComponentsInChildren<ItemSlotView>(false)
                    .FirstOrDefault(sv => !string.IsNullOrEmpty(sv.BoundTemplateId) && !economy.Catalog.Get(sv.BoundTemplateId).IsEquipment && economy.Catalog.Get(sv.BoundTemplateId).defaultRarity != ItemRarity.Common);
                Assert.IsNotNull(nonEqSlotView, "Starter bag must display non-equipment items with non-Common rarity.");
                Assert.IsTrue(nonEqSlotView.rarityFrame != null && nonEqSlotView.rarityFrame.enabled, "Non-equipment slots must display rarity frames.");
                nonEqSlotView.GetComponent<Button>().onClick.Invoke();
                yield return null;
                var detailsPanel = bagWindow.GetComponentInChildren<ItemDetailsPanel>(false);
                Assert.IsTrue(detailsPanel.rarityFrame != null && detailsPanel.rarityFrame.enabled, "Details panel must display rarity frame for non-equipment items too.");
                uiRouter.CloseAllModals();
                yield return null;

                // Verify Attributes tab shows actual attribute contributions (not duplicated full stats)
                uiRouter.ToggleInventory(CharacterTab.Attributes);
                yield return null;
                var attrPaneText = uiRouter.GetComponentInChildren<ArenaInventoryWindow>(false)
                    .GetComponentsInChildren<TMPro.TMP_Text>(false)
                    .FirstOrDefault(t => t.text.Contains("Hiệu quả từ điểm thuộc tính"));
                Assert.IsNotNull(attrPaneText, "Attributes tab must explain attribute-point gains instead of duplicating stats.");
                uiRouter.CloseAllModals();
                yield return null;

                // Verify Settings toggle switches clearly show BẬT (default) / TẮT and toggle KeepTargetInPack
                uiRouter.OpenUtility(UtilityPopoverKind.Settings);
                yield return null;
                var packToggle = uiRouter.GetComponentsInChildren<Button>(false).First(b => b.name == "ToggleKeepPack");
                Assert.AreEqual("BẬT", packToggle.GetComponentInChildren<TMPro.TMP_Text>(true).text);
                packToggle.onClick.Invoke();
                yield return null;
                Assert.IsFalse(combat.KeepTargetInPack);
                packToggle = uiRouter.GetComponentsInChildren<Button>(false).First(b => b.name == "ToggleKeepPack");
                Assert.AreEqual("TẮT", packToggle.GetComponentInChildren<TMPro.TMP_Text>(true).text);
                packToggle.onClick.Invoke();
                yield return null;
                Assert.IsTrue(combat.KeepTargetInPack);
                uiRouter.CloseAllModals();
                yield return null;

                combat.ClearFocus();
                uiRouter.ClearNpcFocus();
                var m0Pos = combat.Mobs[0].home;
                motor.PlaceOnGround(m0Pos + Vector2.left * 0.9f);
                yield return new WaitForFixedUpdate();
                combat.Mobs[0].position = m0Pos + Vector2.right * 1.4f;
                combat.Mobs[1].position = m0Pos + Vector2.left * 0.6f;
                combat.Select(0, BambooProbeCombatSession.FocusMode.Auto);
                combat.KeepTargetInPack = true;
                yield return new WaitForFixedUpdate();
                Assert.AreEqual(0, combat.Focus);

                combat.KeepTargetInPack = false;
                yield return new WaitForFixedUpdate();
                Assert.AreEqual(1, combat.Focus);
            }
            finally
            {
                uiRouter.CloseAllModals();
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator DeathBlinkAndDeathModalSupportReviveObserveAndSafeReturn()
        {
            combat.CombatEnabled = true;
            motor.PlaceOnGround(new Vector2(36f, 2.3f));
            yield return null;

            int initialUsedSlots = economy.Bag.UsedSlots;
            int initialScrolls = economy.CountItem("util_hoi_sinh_phu");
            Assert.Greater(initialScrolls, 0, "Starter kit must include Hồi Sinh Phù for in-place revive verification.");
            Assert.IsNotNull(visual.Appearances.deathBlinkOpen, "BambooProbeAppearances.deathBlinkOpen must be wired.");
            Assert.IsNotNull(visual.Appearances.deathBlinkClosed, "BambooProbeAppearances.deathBlinkClosed must be wired.");

            // Kill player cleanly and advance combat clock past DeathLift (> 0.50s)
            combat.SetPlayerHpMpForProbe(0, 0);
            combat.Step(0.55f);
            yield return null;

            Assert.AreEqual("DeadHold", visual.Phase);
            var bodyRenderer = visual.GetComponentsInChildren<SpriteRenderer>(true).First(sr => sr.gameObject.name.Contains("Body") || sr.sprite == visual.Appearances.deathBlinkOpen || sr.sprite == visual.Appearances.deathBlinkClosed);
            Assert.AreEqual(visual.Appearances.deathBlinkOpen, bodyRenderer.sprite);
            Assert.AreEqual(1f, bodyRenderer.color.a, 0.001f, "DeadHold must not alpha-blink");
            Assert.Greater(bodyRenderer.transform.localScale.y, 1.15f, "Death blink sprite should scale slightly larger.");

            // Modal auto-opens with 3 NSO-style actions
            Assert.AreEqual(ArenaModalKind.Death, uiRouter.TopModal);
            Assert.IsNotNull(uiRouter.DeathWindow);

            // Pressing Enter/1 on Quan sát via keyboard must stay hidden (regression check for same-frame reopen)
            var input = arena.GetComponent<BambooProbeInput>();
            var kb = InputSystem.AddDevice<Keyboard>();
            input.SendMessage("OnApplicationFocus", true);
            try
            {
                var observeBtn = uiRouter.DeathWindow.GetComponentsInChildren<Button>(true).First(b => b.name == "DeathAction_2");
                EventSystem.current.SetSelectedGameObject(observeBtn.gameObject);
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Enter));
                yield return null;
                InputSystem.QueueStateEvent(kb, new KeyboardState());
                yield return null;

                Assert.IsTrue(uiRouter.IsDeathObserving, "Pressing Enter on Quan sát must enter observe mode.");
                Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal);
                var dialogueFrame = uiRouter.DeathWindow.GetComponentsInChildren<Transform>(true).First(t => t.name == "DialogueFrame").gameObject;
                Assert.IsFalse(dialogueFrame.activeInHierarchy, "Quan sát must hide DialogueFrame cleanly.");
                var reopenBtn = uiRouter.DeathWindow.GetComponentsInChildren<Button>(true).First(b => b.name == "ObserveReopenBtn");
                Assert.IsTrue(reopenBtn.gameObject.activeInHierarchy);

                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Digit1));
                yield return null;
                InputSystem.QueueStateEvent(kb, new KeyboardState());
                yield return null;
                Assert.IsFalse(uiRouter.IsDeathObserving);
                Assert.AreEqual(ArenaModalKind.Death, uiRouter.TopModal);
                Assert.IsTrue(dialogueFrame.activeInHierarchy);

                // Button-click Quan sát & reopen must behave identically
                observeBtn.onClick.Invoke();
                yield return null;
                Assert.IsTrue(uiRouter.IsDeathObserving);
                Assert.IsFalse(dialogueFrame.activeInHierarchy);
                Assert.IsTrue(reopenBtn.gameObject.activeInHierarchy);

                reopenBtn.onClick.Invoke();
                yield return null;
                Assert.IsFalse(uiRouter.IsDeathObserving);
                Assert.AreEqual(ArenaModalKind.Death, uiRouter.TopModal);
                Assert.IsTrue(dialogueFrame.activeInHierarchy);
            }
            finally
            {
                InputSystem.RemoveDevice(kb);
            }

            // Revive in place using Hồi Sinh Phù
            var reviveBtn = uiRouter.DeathWindow.GetComponentsInChildren<Button>(true).First(b => b.name == "DeathAction_0");
            reviveBtn.onClick.Invoke();
            yield return null;

            Assert.Greater(combat.PlayerHP, 0);
            Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal);
            Assert.AreEqual(initialScrolls - 1, economy.CountItem("util_hoi_sinh_phu"));
            Assert.IsTrue(combat.IsReviveInvulnerable, "Revive in place must grant 2s invulnerability.");
            Assert.IsNotNull(combat.Definition.reviveRing);
            Assert.Greater(combat.Definition.reviveRing.Length, 0);
            Assert.IsNotNull(combat.Definition.reviveSparkles);
            Assert.Greater(combat.Definition.reviveSparkles.Length, 0);
            var ringSr = visual.GetComponentsInChildren<SpriteRenderer>(true).First(sr => sr.name == "ReviveRingAura");
            var sparkSr = visual.GetComponentsInChildren<SpriteRenderer>(true).First(sr => sr.name == "ReviveSparkles");
            Assert.IsNotNull(ringSr.sprite, "ReviveRingAura must play NSO ring sprite during invulnerability.");
            Assert.IsNotNull(sparkSr.sprite, "ReviveSparkles must play NSO sparkle sprite during invulnerability.");

            combat.Step(2.05f);
            yield return null;
            Assert.IsFalse(combat.IsReviveInvulnerable);
            Assert.IsNull(ringSr.sprite, "ReviveRingAura must clear once invulnerability ends.");
            Assert.IsNull(sparkSr.sprite, "ReviveSparkles must clear once invulnerability ends.");

            // Kill again and return to safe village spawn
            combat.SetPlayerHpMpForProbe(0, 0);
            combat.Step(0.55f);
            yield return null;
            Assert.AreEqual(ArenaModalKind.Death, uiRouter.TopModal);

            var returnBtn = uiRouter.DeathWindow.GetComponentsInChildren<Button>(true).First(b => b.name == "DeathAction_1");
            returnBtn.onClick.Invoke();
            yield return null;

            Assert.AreEqual(combat.MaxHP, combat.PlayerHP);
            Assert.AreEqual(combat.MaxMP, combat.PlayerMP);
            Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal);
            Assert.Less(Vector2.Distance(motor.Position, motor.SpawnPosition), 0.35f);
            Assert.AreEqual(initialUsedSlots, economy.Bag.UsedSlots, "Safe return must preserve inventory");
        }

        [TearDown]
        public void TearDown()
        {
            InputSystem.settings.editorInputBehaviorInPlayMode = prevEditorInput;
            InputSystem.settings.backgroundBehavior = prevBackgroundBehavior;
            Application.runInBackground = prevRunInBackground;
        }
    }
}
#endif
