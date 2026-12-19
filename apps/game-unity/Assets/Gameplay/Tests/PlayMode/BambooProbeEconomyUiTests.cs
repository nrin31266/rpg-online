#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using HuyenLo.Probes;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.UI;
using NUnit.Framework;
using TMPro;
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
            Object.FindAnyObjectByType<HuyenLo.Probes.Simulation.ArenaMockZoneManager>()?.EnterSandboxMode();
            yield return null;

            arena = Object.FindAnyObjectByType<BambooProbeArena>();
            combat = arena.GetComponent<BambooProbeCombatSession>();
            motor = arena.GetComponent<BambooProbeMotor>();
            visual = arena.GetComponent<BambooProbeVisual>();
            economy = arena.GetComponent<ArenaEconomySession>();
            uiRouter = Object.FindAnyObjectByType<ArenaUiRouter>();

            Assert.IsNotNull(economy, "Player must have ArenaEconomySession");
            Assert.IsNotNull(economy.Catalog, "ArenaEconomySession.Catalog must be wired");
            Assert.AreEqual(57, economy.Catalog.items.Length, "Catalog must contain all 57 items");
            Assert.IsNotNull(uiRouter, "Scene must contain ArenaUiRouter");
            Assert.IsNotNull(uiRouter.Theme, "ArenaUiRouter.Theme must be wired");
        }

        [TearDown]
        public void TearDown()
        {
            InputSystem.settings.editorInputBehaviorInPlayMode = prevEditorInput;
            InputSystem.settings.backgroundBehavior = prevBackgroundBehavior;
            Application.runInBackground = prevRunInBackground;
        }

        [Test]
        public void EconomyCatalogGrantShopEnhanceAndTransferRulesWork()
        {
            // 1. Stat evaluator & class passives
            var kimLong = economy.Catalog.Get("arm_3_kim_long");
            Assert.IsNotNull(kimLong);
            var itemStats = EquipmentStatEvaluator.EvaluateItem(kimLong, ItemRarity.Rare, 8);
            Assert.AreEqual(1453.056f, itemStats.hp, 0.01f);
            Assert.AreEqual(351.8976f, itemStats.mp, 0.01f);
            Assert.AreEqual(199.9744f, itemStats.def, 0.01f);
            Assert.AreEqual(6f, itemStats.moveSpeedPct, 0.001f);
            Assert.IsTrue(itemStats.tinhHoa1Unlocked);
            Assert.IsTrue(itemStats.tinhHoa2Unlocked);

            foreach (int playerClass in new[] { 1, 2 })
            {
                var bestSet = economy.Catalog.items.Where(item => item.IsEquipment && item.tier == 3 &&
                    EnhancementRules.MatchesClass(item.classGate, playerClass))
                    .ToDictionary(item => item.equipSlot, item => new ItemInstance
                    {
                        templateId = item.id, rarity = ItemRarity.Epic, enhanceLevel = 8, quantity = 1
                    });
                Assert.AreEqual(6, bestSet.Count);
                var fullStats = EquipmentStatEvaluator.EvaluateCharacter(20, playerClass, 5, default, bestSet, economy.Catalog);
                Assert.AreEqual(playerClass == 1 ? 0.785f : 0.77f, fullStats.CritChance, 0.0001f);
                foreach (var gear in bestSet.Values)
                {
                    var def = economy.Catalog.Get(gear.templateId);
                    for (int level = 1; level <= 8; level++)
                    {
                        var previous = EquipmentStatEvaluator.EvaluateItem(def, gear.rarity, level - 1);
                        var next = EquipmentStatEvaluator.EvaluateItem(def, gear.rarity, level);
                        Assert.Greater(next.hp, previous.hp, def.id + " at +" + level);
                        Assert.AreEqual(level >= 4, next.tinhHoa1Unlocked);
                        Assert.AreEqual(level == 8, next.tinhHoa2Unlocked);
                    }
                }
            }

            var emptyEquip = new System.Collections.Generic.Dictionary<EquipmentSlot, ItemInstance>();
            var rawBase = EquipmentStatEvaluator.EvaluateCharacter(20, 0, 0, default, emptyEquip, economy.Catalog);
            var swordStats = EquipmentStatEvaluator.EvaluateCharacter(20, 1, 5, default, emptyEquip, economy.Catalog);
            Assert.IsTrue(swordStats.hasPassiveLv5);
            Assert.AreEqual("Kiếm Cốt", swordStats.passiveName);
            Assert.AreEqual(rawBase.rawHp * 1.10f, swordStats.rawHp, 0.01f);
            Assert.AreEqual(rawBase.rawDef * 1.08f, swordStats.rawDef, 0.01f);

            var bowStats = EquipmentStatEvaluator.EvaluateCharacter(20, 2, 5, default, emptyEquip, economy.Catalog);
            Assert.AreEqual("Linh Mục", bowStats.passiveName);
            Assert.AreEqual(rawBase.rawMp * 1.10f, bowStats.rawMp, 0.01f);
            Assert.AreEqual(rawBase.rawAcc * 1.08f, bowStats.rawAcc, 0.01f);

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

            // 2. DevGrant quantity validation, non-stacking & atomic full bag rejection
            economy.DevApplyPresetProfile(DevProfileId.FreshLv20);
            Assert.AreEqual(0, economy.Bag.UsedSlots);
            Assert.IsFalse(economy.DevGrantItem("pot_hp_1", "0").ok);
            Assert.IsFalse(economy.DevGrantItem("pot_hp_1", "-3").ok);
            Assert.IsFalse(economy.DevGrantItem("pot_hp_1", "abc").ok);
            Assert.IsFalse(economy.DevGrantItem("pot_hp_1", "").ok);
            Assert.AreEqual(0, economy.Bag.UsedSlots);
            Assert.IsTrue(economy.DevGrantItem("wpn_kiem_1_bach_hac", "3", ItemRarity.Uncommon).ok);
            Assert.AreEqual(3, economy.Bag.UsedSlots);
            Assert.IsTrue(economy.DevGrantItem("ring_1_thanh_phong", "57", ItemRarity.Common).ok);
            Assert.AreEqual(60, economy.Bag.UsedSlots);

            int goldBefore = (int)economy.Gold;
            Assert.IsFalse(economy.DevGrantItem("pot_hp_1", "5").ok);
            Assert.IsFalse(economy.DevGrantItem("ring_1_thanh_phong", "2").ok);
            Assert.AreEqual(60, economy.Bag.UsedSlots);
            Assert.AreEqual(goldBefore, economy.Gold);

            economy.Bag.Clear();
            Assert.IsTrue(economy.DevGrantItem("pot_hp_1", "10").ok);
            Assert.IsTrue(economy.DevGrantItem("ring_1_thanh_phong", "59").ok);
            Assert.AreEqual(60, economy.Bag.UsedSlots);
            Assert.IsTrue(economy.DevGrantItem("pot_hp_1", "15").ok);
            Assert.AreEqual(25, economy.Bag.CountTemplate("pot_hp_1"));

            // 3. Shop gold, class lock, vendor enforcement, OPEN item prices & equipped protection
            ItemInstance FindInBag(string tplId) => Enumerable.Range(0, economy.Bag.Capacity)
                .Select(i => economy.Bag.GetSlot(i))
                .FirstOrDefault(x => x != null && x.templateId == tplId);

            economy.DevApplyPresetProfile(DevProfileId.FreshLv20);
            economy.DevSetGold("100");
            Assert.IsFalse(economy.TryBuy(NpcId.BachLuyen, "mat_huyen_tinh_thach", 1, checkRange: false).ok);
            Assert.AreEqual(100, economy.Gold);
            economy.DevSetGold("5000");
            Assert.IsFalse(economy.TryBuy(NpcId.BachLuyen, "wpn_kiem_1_bach_hac", 1, checkRange: false).ok);
            Assert.IsTrue(economy.TrySwitchClass(1).ok);
            Assert.IsTrue(economy.TryBuy(NpcId.BachLuyen, "wpn_kiem_1_bach_hac", 1, checkRange: false).ok);
            Assert.IsFalse(economy.TryBuy(NpcId.BachLuyen, "wpn_cung_1_linh_vu", 1, checkRange: false).ok);
            Assert.IsTrue(economy.TryBuy(NpcId.BachLuyen, "jade_1_thanh_phong", 1, checkRange: false).ok);
            Assert.IsTrue(economy.TryBuy(NpcId.BachLuyen, "seal_1_thanh_phong", 1, checkRange: false).ok);

            var swordInst = economy.Bag.GetSlot(0);
            Assert.IsTrue(economy.TryEquip(swordInst.instanceId).ok);
            Assert.IsFalse(economy.TrySell(NpcId.BachLuyen, swordInst.instanceId, 1, checkRange: false).ok);

            var jadeInst = FindInBag("jade_1_thanh_phong");
            var wrongVendor = economy.TrySell(NpcId.YenThao, jadeInst.instanceId, 1, checkRange: false);
            Assert.IsFalse(wrongVendor.ok);
            Assert.That(wrongVendor.message, Does.Contain("Bách Luyện"));

            long goldBeforeSell = economy.Gold;
            Assert.IsTrue(economy.TrySell(NpcId.BachLuyen, jadeInst.instanceId, 1, checkRange: false).ok);
            Assert.AreEqual(goldBeforeSell + 37, economy.Gold);

            Assert.IsTrue(economy.DevGrantItem("wpn_khuyet_nhan_kiem", "1").ok);
            Assert.IsTrue(economy.DevGrantItem("q_vai_boc_chuoi", "2").ok);
            Assert.IsFalse(economy.TrySell(NpcId.BachLuyen, FindInBag("wpn_khuyet_nhan_kiem").instanceId, 1, checkRange: false).ok);
            Assert.IsFalse(economy.TrySell(NpcId.BachLuyen, FindInBag("q_vai_boc_chuoi").instanceId, 1, checkRange: false).ok);

            // 4. Enhance & Transfer cost, failure, cap & tier rules
            economy.DevApplyPresetProfile(DevProfileId.FreshLv20);
            economy.DevSetGold("100000");
            economy.DevGrantItem(EnhancementRules.EnhanceStoneTemplateId, "100");
            economy.DevGrantItem("wpn_kiem_1_bach_hac", "1");
            economy.DevGrantItem("wpn_kiem_2_tran_ma", "1", ItemRarity.Rare);
            economy.DevGrantItem("wpn_kiem_3_huyen_diem", "1", ItemRarity.Epic);

            var t1 = FindInBag("wpn_kiem_1_bach_hac");
            var t2 = FindInBag("wpn_kiem_2_tran_ma");
            var t3 = FindInBag("wpn_kiem_3_huyen_diem");

            economy.SetRngRollForTests(() => 0f);
            for (int step = 0; step < 4; step++)
                Assert.IsTrue(economy.TryEnhance(t1.instanceId, checkRange: false).ok);
            Assert.AreEqual(4, t1.enhanceLevel);
            Assert.IsFalse(economy.TryEnhance(t1.instanceId, checkRange: false).ok);

            Assert.IsTrue(economy.TryEnhance(t2.instanceId, checkRange: false).ok);
            Assert.AreEqual(1, t2.enhanceLevel);
            long goldBeforeFail = economy.Gold;
            int stonesBeforeFail = economy.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId);
            economy.SetRngRollForTests(() => 99.9f);
            Assert.IsFalse(economy.TryEnhance(t2.instanceId, checkRange: false).ok);
            Assert.AreEqual(1, t2.enhanceLevel);
            Assert.AreEqual(goldBeforeFail - 200, economy.Gold);
            Assert.AreEqual(stonesBeforeFail - 1, economy.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId));

            Assert.IsTrue(economy.TrySwitchClass(1).ok);
            Assert.IsFalse(economy.TryTransferEnhancement(t1.instanceId, t3.instanceId, checkRange: false).ok);
            long t2Id = t2.instanceId;
            long goldBeforeTransfer = economy.Gold;
            int stonesBeforeTransfer = economy.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId);
            Assert.IsTrue(economy.TryTransferEnhancement(t1.instanceId, t2.instanceId, checkRange: false).ok);
            Assert.IsNull(economy.Bag.FindByInstanceId(t1.instanceId));
            Assert.AreEqual(t2Id, t2.instanceId);
            Assert.AreEqual(ItemRarity.Rare, t2.rarity);
            Assert.AreEqual(4, t2.enhanceLevel);
            Assert.AreEqual(goldBeforeTransfer - 500, economy.Gold);
            Assert.AreEqual(stonesBeforeTransfer - 2, economy.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId));
            economy.SetRngRollForTests(null);
        }

        [UnityTest]
        public IEnumerator DesktopMovementBindingsShareOneAxisAndOneJump()
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                var map = InputSystem.actions.FindActionMap("BambooProbe", true);
                var move = map.FindAction("Move", true);
                var jump = map.FindAction("Jump", true);
                var descend = map.FindAction("Descend", true);
                void Press(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                Press(Key.A, Key.LeftArrow);
                yield return null;
                Assert.AreEqual(-1f, move.ReadValue<float>());
                Press(Key.LeftArrow, Key.D);
                yield return null;
                Assert.AreEqual(0f, move.ReadValue<float>());
                Assert.IsTrue(BambooProbeInput.HorizontalPressed(move));
                Press(Key.D);
                yield return null;
                Assert.AreEqual(1f, move.ReadValue<float>());
                Press(Key.RightArrow);
                yield return null;
                Assert.AreEqual(1f, move.ReadValue<float>());
                Press(Key.W);
                yield return null;
                Assert.IsTrue(jump.WasPressedThisFrame());
                Press(Key.W, Key.Space);
                yield return null;
                Assert.IsTrue(jump.IsPressed());
                Assert.IsFalse(jump.WasPressedThisFrame());
                Press(Key.Space);
                yield return null;
                Assert.IsTrue(jump.IsPressed());
                Assert.IsFalse(jump.WasReleasedThisFrame());
                Press();
                yield return null;
                Assert.IsTrue(jump.WasReleasedThisFrame());
                foreach (var key in new[] { Key.UpArrow, Key.Space })
                {
                    Press(key);
                    yield return null;
                    Assert.IsTrue(jump.WasPressedThisFrame(), key.ToString());
                    Press();
                    yield return null;
                }
                foreach (var key in new[] { Key.S, Key.DownArrow })
                {
                    Press(key);
                    yield return null;
                    Assert.IsTrue(descend.WasPressedThisFrame(), key.ToString());
                    Press();
                    yield return null;
                }
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }

        [UnityTest]
        public IEnumerator OnlineMocAnServicesFitWithQuestAtLargestScale()
        {
            var root = new GameObject("Dialogue", typeof(RectTransform), typeof(ArenaNpcDialogueWindow));
            root.transform.SetParent(uiRouter.transform, false);
            try
            {
                var actions = new[] { "Trả nhiệm vụ", "Kho đồ", "Nghỉ ngơi", "Tiện ích", "Trò chuyện", "Đóng" };
                root.GetComponent<ArenaNpcDialogueWindow>().OpenOnline(uiRouter.Theme, NpcId.MocAn,
                    actions.Select(title => (title, (System.Action)(() => { }))).ToList());
                yield return null;
                Canvas.ForceUpdateCanvases();
                var panel = (RectTransform)root.transform.Find("DialogueFrame");
                Assert.LessOrEqual(panel.rect.width, 960f / 1.15f);
                var buttons = panel.GetComponentsInChildren<Button>();
                Assert.AreEqual(actions.Length, buttons.Length);
                float right = panel.rect.xMin;
                foreach (var button in buttons)
                {
                    var r = (RectTransform)button.transform;
                    Assert.GreaterOrEqual(panel.InverseTransformPoint(r.TransformPoint(r.rect.min)).x, right);
                    right = panel.InverseTransformPoint(r.TransformPoint(r.rect.max)).x;
                }
                Assert.LessOrEqual(right, panel.rect.xMax);
            }
            finally { Object.Destroy(root); }
        }

        [UnityTest]
        public IEnumerator OnlineWindowsUseKeyboardAndOnlySubmitIntents()
        {
            var host = new GameObject("Online", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            host.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var cursor = new ArenaUiRouter.MenuCursor();
            var theme = uiRouter.Theme;
            var player = combat.GetComponent<BambooProbeInput>();
            player.enabled = false;
            uiRouter.enabled = false;
            var bag = new InventoryContainer(60, () => 999);
            var potion = economy.Catalog.items.First(d => d.category == ItemCategory.HpPotion);
            Assert.True(bag.TryRestoreSlot(0, new ItemInstance { instanceId = 771, templateId = potion.id, quantity = 4 }));
            RectTransform Window(string title)
            {
                var panel = ArenaUiStyle.CreateRect(title, host.transform);
                ArenaUiStyle.Stretch(panel);
                return panel;
            }
            Button ButtonNamed(string id) => host.GetComponentsInChildren<Button>().Single(b => b.name == id);
            IEnumerator Press(Key key, Transform root, ArenaShopWindow shop = null, ArenaInventoryWindow inventory = null)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                yield return null;
                cursor.Handle(keyboard, root, theme, shop, inventory);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }
            try
            {
                var inv = Window("Inventory").gameObject.AddComponent<ArenaInventoryWindow>();
                long used = -1;
                int attribute = -1, skill = -1, bulk = -1;
                inv.BindOnline(new ArenaInventoryWindow.OnlineInventory {
                    theme = theme, catalog = economy.Catalog, bag = bag, visual = visual,
                    profile = new PlayerProfileSnapshot { characterName = "Thử", level = 1, getEquipped = _ => null },
                    learned = 1, points = 2, use = id => used = id, allocate = idx => attribute = idx, allocateMany = idx => bulk = idx, choose = idx => skill = idx
                });
                inv.Open();
                yield return null;
                cursor.Handle(null, inv.transform, theme, inventory: inv);
                Assert.AreEqual("TabGear", EventSystem.current.currentSelectedGameObject.name);
                Assert.AreEqual(60, inv.GetComponentsInChildren<ItemSlotView>().Count(s => s.name.StartsWith("BagSlot_")));
                IEnumerator BagKey(Key key) => Press(key, inv.transform, inventory: inv);
                void Focus(string name) => Assert.AreEqual(name, EventSystem.current.currentSelectedGameObject?.name);
                yield return BagKey(Key.DownArrow);
                Focus("BagSlot_0");
                yield return BagKey(Key.RightArrow);
                Focus("BagSlot_1");
                for (int i = 0; i < 9; i++) yield return BagKey(Key.DownArrow);
                Focus("BagSlot_55");
                yield return BagKey(Key.DownArrow);
                Focus("SortBagBtn");
                yield return BagKey(Key.UpArrow);
                Focus("BagSlot_55");
                for (int i = 0; i < 9; i++) yield return BagKey(Key.UpArrow);
                yield return BagKey(Key.LeftArrow);
                Focus("BagSlot_0");
                yield return BagKey(Key.Tab);
                Focus("PrimaryAction");
                yield return BagKey(Key.RightArrow);
                Focus("SplitBtn");
                yield return BagKey(Key.UpArrow);
                Focus("BagSlot_0");
                yield return BagKey(Key.E);
                Assert.AreEqual(771, used);
                Assert.AreEqual(4, bag.GetSlot(0).quantity);
                yield return BagKey(Key.UpArrow);
                Focus("TabGear");
                yield return BagKey(Key.RightArrow);
                Focus("TabAttr");
                yield return BagKey(Key.DownArrow);
                Focus("Add1");
                yield return BagKey(Key.Enter);
                Assert.AreEqual(0, attribute);
                yield return BagKey(Key.RightArrow);
                Focus("AddAmount");
                yield return BagKey(Key.E);
                Assert.AreEqual(0, bulk);
                yield return BagKey(Key.LeftArrow);
                Focus("Add1");
                yield return BagKey(Key.UpArrow);
                Focus("TabAttr");
                yield return BagKey(Key.RightArrow);
                Focus("TabSkills");
                yield return BagKey(Key.DownArrow);
                Focus("ActiveSkill_0");
                yield return Press(Key.Digit1, inv.transform, inventory: inv);
                Assert.AreEqual(0, skill);
                inv.gameObject.SetActive(false);

                var services = new OnlineServices {
                    bag = bag, storage = new InventoryContainer(40, () => 999), theme = theme,
                    catalog = economy.Catalog, level = 20, playerClass = 1, back = () => { },
                    move = (deposit, id) => used = deposit ? id : -1,
                    enhance = id => used = id
                };
                var storage = Window("Storage").gameObject.AddComponent<ArenaStorageWindow>();
                storage.Online = services;
                storage.Open();
                used = 0;
                yield return Press(Key.Tab, storage.transform);
                Focus("DepositTab");
                yield return Press(Key.DownArrow, storage.transform);
                Focus("StorSlot_0");
                yield return Press(Key.Enter, storage.transform);
                Assert.AreEqual(771, used);
                Assert.AreEqual(4, bag.GetSlot(0).quantity);
                storage.gameObject.SetActive(false);
                for (int i = 1; i <= 2; i++)
                    Assert.True(bag.TryRestoreSlot(i, new ItemInstance { instanceId = 771 + i, templateId = "wpn_kiem_1_bach_hac",
                        quantity = 1, enhanceLevel = 2 - i }));
                var forge = Window("Enhance").gameObject.AddComponent<ArenaEnhanceWindow>();
                forge.Online = services;
                forge.Open();
                yield return Press(Key.E, forge.transform);
                Assert.AreEqual(772, used);
                forge.gameObject.SetActive(false);
                int transfers = 0;
                services.transfer = (source, target) => {
                    Assert.AreEqual((772L, 773L), (source, target));
                    transfers++;
                };
                var transfer = Window("Transfer").gameObject.AddComponent<ArenaTransferWindow>();
                transfer.Online = services;
                transfer.Open();
                yield return Press(Key.E, transfer.transform);
                yield return Press(Key.RightArrow, transfer.transform);
                Focus("TrSlot_1");
                yield return Press(Key.Enter, transfer.transform);
                Assert.AreEqual(0, transfers);
                yield return Press(Key.Digit1, transfer.transform);
                Assert.AreEqual(1, transfers);
                Assert.AreEqual(1, bag.GetSlot(1).enhanceLevel);
                transfer.gameObject.SetActive(false);

                var shop = Window("Shop").gameObject.AddComponent<ArenaShopWindow>();
                int count = 0;
                System.Func<int, bool> submit = null;
                shop.BindOnline(theme, economy.Catalog, () => { }, (_, send) => submit = send,
                    (sell, product, id, amount) => { count = amount; return !sell && product != null; });
                shop.UpdateOnline(bag, 10000, 1, 0);
                shop.Open(NpcId.YenThao);
                yield return null;
                cursor.Handle(null, shop.NavigationRoot, theme, shop);
                Assert.AreEqual("BuyTab", EventSystem.current.currentSelectedGameObject.name);
                yield return Press(Key.RightArrow, shop.transform, shop);
                Assert.AreEqual("SellTab", EventSystem.current.currentSelectedGameObject.name);
                yield return Press(Key.LeftArrow, shop.transform, shop);
                yield return Press(Key.Tab, shop.transform, shop);
                Focus("SellTab");
                yield return Press(Key.DownArrow, shop.transform, shop);
                Focus("ShopSlot_0");
                yield return Press(Key.UpArrow, shop.transform, shop);
                Focus("SellTab");
                yield return Press(Key.Tab, shop.transform, shop);
                Focus("BuyTab");
                yield return Press(Key.DownArrow, shop.transform, shop);
                Focus("ShopSlot_0");
                yield return Press(Key.Enter, shop.transform, shop);
                Assert.AreNotEqual(shop.transform, shop.NavigationRoot);
                Focus("TradeOne");
                yield return Press(Key.RightArrow, shop.NavigationRoot, shop);
                Focus("TradeMany");
                cursor.SaveFocus();
                EventSystem.current.SetSelectedGameObject(null);
                cursor.RestoreFocus();
                Focus("TradeMany");
                yield return Press(Key.Enter, shop.NavigationRoot, shop);
                Assert.NotNull(submit);
                Assert.True(submit(3));
                Assert.AreEqual(3, count);
                Focus("ShopSlot_0");
                Assert.AreEqual(4, bag.GetSlot(0).quantity);
                shop.gameObject.SetActive(false);

                var death = Window("Death").gameObject.AddComponent<ArenaDeathModalWindow>();
                int action = -1;
                death.OpenOnline(theme, 2, () => action = 0, () => action = 1,
                    () => death.SetObserving(true), () => death.SetObserving(false));
                ButtonNamed("DeathAction_0").Select();
                yield return Press(Key.RightArrow, death.transform);
                yield return Press(Key.Enter, death.transform);
                Assert.AreEqual(1, action);
                ButtonNamed("DeathAction_2").onClick.Invoke();
                Assert.NotNull(ButtonNamed("ObserveReopenBtn"));
                yield return Press(Key.Digit1, death.transform);
                Assert.NotNull(ButtonNamed("DeathAction_0"));
            }
            finally
            {
                cursor.Clear();
                InputSystem.RemoveDevice(keyboard);
                Object.Destroy(host);
            }
        }

        [UnityTest]
        public IEnumerator OnlineHuntAndExitMarkersUseTheSharedViews()
        {
            var root = new GameObject("Utility", typeof(RectTransform), typeof(Canvas), typeof(ArenaUtilityPopovers));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var mob = ScriptableObject.CreateInstance<BambooProbeMobDefinition>();
            var boss = ScriptableObject.CreateInstance<BambooProbeMobDefinition>();
            mob.id = "test";
            mob.displayName = "Sương Lang";
            boss.boss = true;
            try
            {
                string chosen = null;
                root.GetComponent<ArenaUtilityPopovers>().OpenOnlineHunt(uiRouter.Theme,
                    new[] { mob, boss, mob }, true, false, _ => { }, _ => { }, id => chosen = id, () => { }, () => { });
                yield return null;
                var option = root.GetComponentsInChildren<Button>().Single(b => b.name.StartsWith("MenuOption_"));
                option.onClick.Invoke();
                Assert.AreEqual(mob.id, chosen);
                var camera = Camera.main;
                foreach (bool left in new[] { true, false })
                {
                    var arrow = ArenaWorldHudOverlay.CreateArrowIndicator("Exit", root.transform, uiRouter.Theme,
                        left ? uiRouter.Theme.arrowLeft : uiRouter.Theme.arrowRight, new Vector2(22, 20), "");
                    var gate = camera.ViewportToWorldPoint(new Vector3(left ? .2f : .8f, .5f, 10));
                    void Show(bool on) => ArenaWorldHudOverlay.PlaceWorldExit(camera, new Vector2(960, 540),
                        1, on, arrow, gate, left, "Lối ra");
                    Show(true);
                    Assert.True(arrow.root.gameObject.activeSelf);
                    Assert.AreEqual(left, arrow.root.anchoredPosition.x < 0);
                    Show(false);
                    Assert.False(arrow.root.gameObject.activeSelf);
                }
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(mob);
                Object.Destroy(boss);
            }
        }

        [UnityTest]
        public IEnumerator OnlineTrackerFitsQuestCounterAndShrinksOnTurnIn()
        {
            var hud = Object.Instantiate(uiRouter.HudView, uiRouter.HudView.transform.parent, false);
            try
            {
                hud.BindOnline(uiRouter.Theme, "Vân Khê Thôn", false, false, _ => { }, () => { }, _ => { }, _ => { });
                hud.gameObject.SetActive(true);
                hud.PresentOnlineFocus(uiRouter.Theme, "Sương Lang", "Đã khóa", "Đánh", true, 12, 20);
                var hp = hud.GetComponentsInChildren<TMP_Text>().Single(t => t.text == "12 / 20");
                hud.PresentOnlineFocus(uiRouter.Theme, "Mộc An");
                Assert.False(hp.gameObject.activeInHierarchy);
                hud.PresentOnlineFocus(uiRouter.Theme, null);
                hud.PresentOnlineAuto(BambooProbeInput.AttackMode.Manual, true, "Sương Lang", true);
                Assert.True(hud.transform.Find("AutoStatusPill").gameObject.activeSelf);
                Assert.True(hud.PresentFood(economy.Catalog, "food_1_mach_huong_binh", 70));
                var food = hud.GetComponentsInChildren<TMP_Text>().First(t => t.text == "01:10");
                hud.PresentFood(economy.Catalog, null, 0);
                Assert.False(food.gameObject.activeInHierarchy);
                var card = hud.TrackerCard;
                var body = card.GetComponentsInChildren<TMP_Text>(true).First(t => t.name == "TrackerBody");
                hud.gameObject.SetActive(false); // Progress can arrive while a window owns focus.
                hud.SetOnlineTracker("<color=#FFE27A>Bái Sư Nhập Môn</color>\nHạ Sương Lang\n0/6");
                hud.gameObject.SetActive(true);
                yield return null;
                Canvas.ForceUpdateCanvases();
                body.ForceMeshUpdate();
                var height = card.rect.height;
                var top = card.anchoredPosition.y;
                hud.PresentMapCount("Quái còn lại 15");
                hud.SetOnlineWindow(true);
                yield return null;
                Canvas.ForceUpdateCanvases();
                var map = (RectTransform)card.parent.Find("MapInfoCard");
                Assert.IsTrue(card.gameObject.activeInHierarchy);
                Assert.Less(card.GetSiblingIndex(), map.GetSiblingIndex());
                Assert.AreEqual(top, card.anchoredPosition.y, 1);
                Assert.AreEqual(height, card.rect.height, 1);
                Assert.Less(map.position.y, card.position.y);
                hud.SetOnlineWindow(false);
                Assert.GreaterOrEqual(body.textInfo.lineCount, 3);
                Assert.GreaterOrEqual(body.rectTransform.rect.height + 1f, body.preferredHeight);
                var bottom = card.InverseTransformPoint(body.rectTransform.TransformPoint(body.rectTransform.rect.min));
                Assert.GreaterOrEqual(bottom.y, card.rect.yMin - .5f);
                hud.SetOnlineTracker("Bái Sư Nhập Môn · Xong\nTrả nhiệm vụ · Phong Du");
                yield return null;
                Canvas.ForceUpdateCanvases();
                Assert.Less(card.rect.height, height);
            }
            finally { Object.Destroy(hud.gameObject); }
        }

        [UnityTest]
        public IEnumerator EquipmentOutfitStorageRestConsumablesAndFoodWork()
        {
            // 1. Equip/unequip clamps HP/MP, swaps outfit, weaponless attack gate, class switch safely
            economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
            int maxHpSword = combat.MaxHP;
            int equippedMaxMp = combat.MaxMP;
            Assert.AreEqual("xich-diem", visual.Appearances.outfits[visual.OutfitIndex].id);

            combat.HealPlayer(maxHpSword, equippedMaxMp);
            var armorInst = economy.GetEquipped(EquipmentSlot.Armor);
            Assert.IsNotNull(armorInst);
            Assert.IsTrue(economy.TryUnequip(EquipmentSlot.Armor).ok);
            Assert.AreEqual("vo-phuc", visual.Appearances.outfits[visual.OutfitIndex].id);
            Assert.Less(combat.MaxHP, maxHpSword);
            Assert.AreEqual(combat.MaxHP, combat.PlayerHP);

            int hpBeforeEquip = combat.PlayerHP;
            Assert.IsTrue(economy.TryEquip(armorInst.instanceId).ok);
            Assert.AreEqual("xich-diem", visual.Appearances.outfits[visual.OutfitIndex].id);
            Assert.AreEqual(hpBeforeEquip, combat.PlayerHP);
            Assert.Greater(motor.EquipmentMoveSpeedMultiplier, 1.0f);

            Assert.IsNotNull(economy.GetEquipped(EquipmentSlot.Weapon));
            Assert.IsTrue(economy.TrySwitchClass(2).ok);
            Assert.AreEqual(2, combat.PlayerClass);
            Assert.IsNull(economy.GetEquipped(EquipmentSlot.Weapon));

            motor.PlaceOnGround(combat.Mobs[0].home + Vector2.left * 0.8f);
            var worldWeaponSr = (SpriteRenderer)typeof(BambooProbeVisual)
                .GetField("weapon", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(visual);
            Assert.IsFalse(visual.HasWeapon);
            visual.SamplePose(0);
            Assert.IsNull(worldWeaponSr.sprite);
            Assert.IsTrue(combat.SkillUnlocked(4));
            int castsUnarmed = combat.PlayerCasts;
            combat.Select(0);
            combat.Execute();
            Assert.AreEqual(castsUnarmed, combat.PlayerCasts);
            Assert.AreEqual("Cần trang bị vũ khí để tấn công", combat.Feedback);
            Assert.IsFalse(combat.TryAutoExecute(false));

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
            Assert.Greater(combat.PlayerCasts, castsUnarmed);
            int needed = economy.Bag.EmptySlots;
            Assert.IsTrue(economy.DevGrantItem("ring_1_thanh_phong", needed.ToString()).ok);
            Assert.AreEqual(0, economy.Bag.EmptySlots);
            Assert.IsFalse(economy.TrySwitchClass(2).ok);
            Assert.AreEqual(1, combat.PlayerClass);
            Assert.IsNotNull(economy.GetEquipped(EquipmentSlot.Weapon));

            // 2. Moc An Storage, Hồi Sinh Phù, Tẩy Mạch Phù
            economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
            Assert.IsTrue(economy.DevGrantItem("q_vai_boc_chuoi", "1").ok);
            var qItem = Enumerable.Range(0, 60).Select(i => economy.Bag.GetSlot(i)).First(x => x != null && x.templateId == "q_vai_boc_chuoi");
            Assert.IsFalse(economy.TryDepositToStorage(qItem.instanceId, 1, checkRange: false).ok);

            var stone = Enumerable.Range(0, 60).Select(i => economy.Bag.GetSlot(i)).First(x => x != null && x.templateId == EnhancementRules.EnhanceStoneTemplateId);
            Assert.IsTrue(economy.TryDepositToStorage(stone.instanceId, 5, checkRange: false).ok);
            Assert.AreEqual(15, economy.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId));
            Assert.AreEqual(5, economy.Storage.CountTemplate(EnhancementRules.EnhanceStoneTemplateId));
            var stored = economy.Storage.GetSlot(0);
            Assert.IsTrue(economy.TryWithdrawFromStorage(stored.instanceId, 3, checkRange: false).ok);
            Assert.AreEqual(18, economy.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId));

            combat.SetPlayerHpMpForProbe(0, 0);
            Assert.IsFalse(economy.TryQuickHpPotion().ok);
            var reviveScroll = Enumerable.Range(0, 60).Select(i => economy.Bag.GetSlot(i)).First(x => x != null && x.templateId == "util_hoi_sinh_phu");
            Assert.IsTrue(economy.TryUseItem(reviveScroll.instanceId).ok);
            Assert.AreEqual(combat.MaxHP / 2, combat.PlayerHP);
            Assert.Greater(combat.InvulnerableUntil, combat.Clock);

            Assert.Greater(economy.Attributes.Spent, 0);
            Assert.IsTrue(economy.TryBuy(NpcId.MocAn, "util_tay_mach_phu", 1, checkRange: false).ok);
            var resetScroll = Enumerable.Range(0, 60).Select(i => economy.Bag.GetSlot(i)).First(x => x != null && x.templateId == "util_tay_mach_phu");
            Assert.IsTrue(economy.TryUseItem(resetScroll.instanceId).ok);
            Assert.AreEqual(0, economy.Attributes.Spent);
            Assert.AreEqual(economy.TotalAttributePoints, economy.UnspentAttributePoints);

            // 3. Food replacement, persistence across death & NSO HP/MP Potion HoT + ~1s post-effect cooldown
            economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
            Assert.IsTrue(economy.DevGrantItem("food_1_mach_huong_binh", "1").ok);
            Assert.IsTrue(economy.DevGrantItem("food_3_linh_thao_phan", "2").ok);
            var meals = Enumerable.Range(0, ArenaEconomySession.BagCapacity).Select(economy.Bag.GetSlot).ToArray();
            combat.SetPlayerHpMpForProbe(55, 8);
            Assert.IsTrue(economy.TryUseItem(meals.First(x => x?.templateId == "food_1_mach_huong_binh").instanceId).ok);
            Assert.IsTrue(economy.TryUseItem(meals.First(x => x?.templateId == "food_3_linh_thao_phan").instanceId).ok);
            Assert.AreEqual(1800f, economy.FoodRemainingSeconds);
            Assert.AreEqual("food_3_linh_thao_phan", economy.ActiveFoodTemplateId);

            // Lower-tier or same-tier food must be rejected without consuming bag items while tier-3 food is active.
            Assert.IsTrue(economy.DevGrantItem("food_1_mach_huong_binh", "1").ok);
            int lowCountBefore = economy.CountItem("food_1_mach_huong_binh");
            int sameCountBefore = economy.CountItem("food_3_linh_thao_phan");
            var lowItem = Enumerable.Range(0, ArenaEconomySession.BagCapacity).Select(economy.Bag.GetSlot).First(x => x?.templateId == "food_1_mach_huong_binh");
            var sameItem = Enumerable.Range(0, ArenaEconomySession.BagCapacity).Select(economy.Bag.GetSlot).First(x => x?.templateId == "food_3_linh_thao_phan");
            var rejectLow = economy.TryUseItem(lowItem.instanceId);
            var rejectSame = economy.TryUseItem(sameItem.instanceId);
            var rejectQuick = economy.TryQuickFood();
            Assert.IsFalse(rejectLow.ok, "Lower tier food must be rejected while higher tier food is active");
            Assert.IsFalse(rejectSame.ok, "Same tier food must be rejected while equal tier food is active");
            Assert.IsFalse(rejectQuick.ok, "QuickFood must reject when no strictly higher tier food exists");
            Assert.AreEqual(lowCountBefore, economy.CountItem("food_1_mach_huong_binh"));
            Assert.AreEqual(sameCountBefore, economy.CountItem("food_3_linh_thao_phan"));
            float tick = combat.Clock + ArenaEconomySession.FoodTickIntervalSeconds;
            for (int i = 0; i < 75 && combat.Clock < tick + Time.fixedDeltaTime; i++)
                yield return new WaitForFixedUpdate();
            Assert.AreEqual(87, combat.PlayerHP);
            Assert.AreEqual(26, combat.PlayerMP);

            combat.SetPlayerHpMpForProbe(0, 0);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual("food_3_linh_thao_phan", economy.ActiveFoodTemplateId, "Food effect must NOT be wiped on death");
            Assert.Greater(economy.FoodRemainingSeconds, 1790f);
            combat.RevivePlayer(0.2f, 2f);
            int hpRevived = combat.PlayerHP;
            int mpRevived = combat.PlayerMP;
            float nextFoodTick = combat.Clock + ArenaEconomySession.FoodTickIntervalSeconds;
            for (int i = 0; i < 80 && combat.Clock < nextFoodTick + Time.fixedDeltaTime; i++)
                yield return new WaitForFixedUpdate();
            Assert.GreaterOrEqual(combat.PlayerHP, hpRevived + 18, "Food must resume healing HP after revival");
            Assert.GreaterOrEqual(combat.PlayerMP, mpRevived + 12, "Food must resume healing MP after revival");

            combat.SetPlayerHpMpForProbe(100, 50);
            Assert.IsTrue(economy.TryQuickHpPotion().ok);
            Assert.IsFalse(economy.TryQuickHpPotion().ok, "Second HP potion while HoT/cooldown active must fail");
            Assert.IsTrue(economy.TryQuickMpPotion().ok, "MP cooldown/HoT is independent of HP");
            yield return null;
            Assert.IsNotNull(GameObject.Find("HpPotionBuffPill"));
            Assert.IsNotNull(GameObject.Find("MpPotionBuffPill"));

            int hpAfterFirstTick = combat.PlayerHP;
            int mpAfterFirstTick = combat.PlayerMP;
            float potionEnd = combat.Clock + ArenaEconomySession.PotionEffectDurationSeconds + 0.1f;
            for (int i = 0; i < 260 && combat.Clock < potionEnd; i++)
                yield return new WaitForFixedUpdate();
            Assert.Greater(combat.PlayerHP, hpAfterFirstTick);
            Assert.Greater(combat.PlayerMP, mpAfterFirstTick);
            Assert.AreEqual(0f, economy.HpPotionEffectRemaining, 0.05f);
            Assert.LessOrEqual(economy.HpPotionCooldownRemaining, ArenaEconomySession.PotionPostCooldownSeconds + 0.05f);
            Assert.IsFalse(economy.TryQuickHpPotion().ok);

            float unlockAt = combat.Clock + ArenaEconomySession.PotionPostCooldownSeconds + 0.15f;
            for (int i = 0; i < 90 && combat.Clock < unlockAt; i++)
                yield return new WaitForFixedUpdate();
            Assert.AreEqual(0f, economy.HpPotionCooldownRemaining, 0.05f);
            combat.SetPlayerHpMpForProbe(100, 50);
            Assert.IsTrue(economy.TryQuickHpPotion().ok);
        }

        [UnityTest, Category("UI")]
        public IEnumerator ShopNavigationBulkInputAndModalLayoutWork()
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
                // 1. Shop navigation, buy prompt, storage quantity rules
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

                yield return Press(Key.E);
                Assert.AreEqual(ArenaModalKind.Shop, uiRouter.TopModal);
                Assert.AreEqual(0, economy.Bag.CountTemplate(item));
                yield return Press(Key.Digit1);
                Assert.AreEqual("TradeOne", EventSystem.current.currentSelectedGameObject.name);
                Assert.AreEqual("Xác nhận [1]", EventSystem.current.currentSelectedGameObject.GetComponentInChildren<TMP_Text>(true).text);
                yield return Press(Key.Enter);
                Assert.AreEqual(1, economy.Bag.CountTemplate(item));
                Assert.AreSame(slot.gameObject, EventSystem.current.currentSelectedGameObject);

                yield return Press(Key.Digit1);
                yield return Press(Key.RightArrow);
                Assert.AreEqual("TradeMany", EventSystem.current.currentSelectedGameObject.name);
                Assert.AreEqual("Mua nhiều", EventSystem.current.currentSelectedGameObject.GetComponentInChildren<TMP_Text>(true).text);
                yield return Press(Key.Digit1);
                Assert.IsTrue(uiRouter.HasEntryPrompt);
                var quantity = uiRouter.GetComponentsInChildren<TMP_InputField>().First(field => field.name == "EntryField");
                Assert.AreEqual("", quantity.text);
                Assert.IsFalse(quantity.onFocusSelectAll);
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

                uiRouter.CloseAllModals();
                yield return null;
                var mocAn = arena.Npcs[(int)NpcId.MocAn].view.transform.position;
                motor.PlaceOnGround(new Vector2(mocAn.x + 0.5f, mocAn.y));
                Assert.IsTrue(economy.DevGrantItem("wpn_kiem_1_bach_hac", "1").ok);
                Assert.IsTrue(economy.DevGrantItem("pot_hp_1", "5").ok);
                uiRouter.OpenStorage();
                yield return null;
                var storage = uiRouter.GetComponentInChildren<ArenaStorageWindow>();
                storage.GetComponentsInChildren<Button>().First(b => b.name == "DepositTab").onClick.Invoke();
                yield return null;
                var bagSwordSlot = storage.GetComponentsInChildren<ItemSlotView>(false).First(s => s.BoundTemplateId == "wpn_kiem_1_bach_hac");
                storage.ConfirmFromSlot(bagSwordSlot);
                yield return null;
                Assert.IsFalse(uiRouter.HasEntryPrompt);
                Assert.AreEqual(1, economy.Storage.CountTemplate("wpn_kiem_1_bach_hac"));
                var bagPotSlot = storage.GetComponentsInChildren<ItemSlotView>(false).First(s => s.BoundTemplateId == "pot_hp_1");
                storage.ConfirmFromSlot(bagPotSlot);
                yield return null;
                Assert.IsTrue(uiRouter.HasEntryPrompt);
                var storQty = uiRouter.GetComponentsInChildren<TMP_InputField>().First(field => field.name == "EntryField");
                Assert.AreEqual("", storQty.text);
                storQty.text = "3";
                yield return Press(Key.Enter);
                Assert.AreEqual(3, economy.Storage.CountTemplate("pot_hp_1"));
                Assert.AreEqual(2, economy.Bag.CountTemplate("pot_hp_1"));
                uiRouter.CloseAllModals();
                yield return null;

                // 2. Bulk Attribute entry & Chat send stay inside panels
                economy.DevApplyPresetProfile(DevProfileId.FreshLv20);
                uiRouter.ToggleInventory(CharacterTab.Attributes);
                yield return null;
                var inventory = uiRouter.GetComponentInChildren<ArenaInventoryWindow>(true);
                Assert.IsEmpty(inventory.GetComponentsInChildren<TMP_InputField>(false));
                inventory.GetComponentsInChildren<Button>().First(button => button.name == "AddAmount").onClick.Invoke();
                yield return null;
                var amount = uiRouter.GetComponentsInChildren<TMP_InputField>().First(field => field.name == "EntryField");
                amount.text = "12";
                uiRouter.GetComponentsInChildren<Button>().First(button => button.name == "CommitEntry").onClick.Invoke();
                Assert.AreEqual(12, economy.Attributes.str);
                Assert.AreEqual(83, economy.UnspentAttributePoints);

                uiRouter.OpenUtility(UtilityPopoverKind.Chat);
                yield return null;
                Canvas.ForceUpdateCanvases();
                var popover = uiRouter.GetComponentInChildren<ArenaUtilityPopovers>(true);
                Assert.IsEmpty(popover.GetComponentsInChildren<TMP_InputField>());
                var actionRow = uiRouter.HudView.GetComponentsInChildren<Transform>(true).First(rect => rect.name == "ActionRow");
                Assert.IsFalse(actionRow.gameObject.activeSelf);
                var send = uiRouter.GetComponentsInChildren<Button>().First(button => button.name == "CommitEntry");
                var row = (RectTransform)send.transform.parent;
                var buttonBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(row, send.transform);
                Assert.LessOrEqual(buttonBounds.max.x, row.rect.xMax + 0.01f);
                var chat = uiRouter.GetComponentsInChildren<TMP_InputField>().First(field => field.name == "EntryField");
                chat.text = "Xin chào";
                send.onClick.Invoke();
                Assert.IsFalse(uiRouter.HasEntryPrompt);
                Assert.IsTrue(actionRow.gameObject.activeSelf);
                Assert.IsTrue(popover.GetComponentsInChildren<TMP_Text>().Any(label => label.text.Contains($"[{uiRouter.ActiveCharacterName}] Xin chào")));
                uiRouter.CloseAllModals();
                yield return null;

                // 3. Modal initial focus, bottom HUD clearance, speech no-tail & passive NPC focus
                economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
                uiRouter.ToggleInventory(CharacterTab.Gear);
                yield return null;
                Assert.AreEqual("BagSlot_0", EventSystem.current.currentSelectedGameObject?.name);
                Assert.IsFalse(actionRow.gameObject.activeSelf);

                uiRouter.Speak(NpcId.MocAn, "Kiểm tra đuôi thoại.");
                yield return null;
                var speechTrans = uiRouter.GetComponentsInChildren<Transform>(true).First(t => t.name == "Speech" && t.gameObject.activeInHierarchy);
                Assert.IsNull(speechTrans.Find("Tail"));
                Assert.IsNotNull(speechTrans.Find("Panel"));

                uiRouter.OpenNpcDialogue(NpcId.BachLuyen);
                yield return null;
                Assert.AreEqual("NpcAction_0", EventSystem.current.currentSelectedGameObject?.name);
                yield return Press(Key.LeftArrow);
                Assert.AreEqual("NpcAction_4", EventSystem.current.currentSelectedGameObject?.name);
                yield return Press(Key.RightArrow);
                Assert.AreEqual("NpcAction_0", EventSystem.current.currentSelectedGameObject?.name);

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
        public IEnumerator UiWindowsFocusMarkerDevAndEnhanceEffectsWork()
        {
            // 1. Simultaneous Inventory & Dev, debug toggles, toast marquee, preview pose, back navigation & Enhance Slot FX
            economy.DevApplyPresetProfile(DevProfileId.BowLv20);
            yield return null;

            uiRouter.ToggleInventory(false);
            uiRouter.SetDevPanelOpen(true);
            yield return null;

            Assert.IsTrue(uiRouter.HasBlockingModal);
            Assert.AreEqual(ArenaModalKind.Inventory, uiRouter.TopModal);
            Assert.IsTrue(uiRouter.IsDevOpen);

            Canvas.ForceUpdateCanvases();
            var devTabCombat = uiRouter.GetComponentsInChildren<RectTransform>(true).FirstOrDefault(r => r.name == "Tab_Combat");
            Assert.IsNotNull(devTabCombat);
            var devViewport = devTabCombat.Find("Viewport") as RectTransform;
            var devContent = devViewport != null ? devViewport.Find("Content") as RectTransform : null;
            Assert.IsNotNull(devViewport);
            Assert.IsNotNull(devContent);
            Assert.LessOrEqual(devContent.rect.width, devViewport.rect.width + 1f);

            var dbg = Object.FindAnyObjectByType<BambooProbeDebugTools>();
            Assert.IsNotNull(dbg);
            Assert.IsTrue(dbg.ShowAttackRange && dbg.ShowMobAI && dbg.ShowColliders);
            Assert.IsTrue(uiRouter.ShowExitArrows && uiRouter.ShowQuestArrow);
            Assert.IsFalse(dbg.Overview);

            uiRouter.GetComponentsInChildren<Button>(false).First(b => b.name == "DebugAllOff").onClick.Invoke();
            yield return null;
            Assert.IsFalse(dbg.ShowAttackRange || dbg.ShowMobAI || dbg.ShowColliders || dbg.Overview);
            Assert.IsTrue(uiRouter.ShowExitArrows && uiRouter.ShowQuestArrow, "Player nav arrows stay ON when Debug overlays are turned off");
            Assert.AreEqual("TẮT", uiRouter.GetComponentsInChildren<Button>(false).First(b => b.name == "ToggleMobAi").GetComponentInChildren<TMP_Text>(true).text);

            uiRouter.GetComponentsInChildren<Button>(false).First(b => b.name == "DebugAllOn").onClick.Invoke();
            yield return null;
            Assert.IsTrue(dbg.ShowAttackRange && dbg.ShowMobAI && dbg.ShowColliders);
            Assert.IsTrue(uiRouter.ShowExitArrows && uiRouter.ShowQuestArrow);
            Assert.AreEqual("BẬT", uiRouter.GetComponentsInChildren<Button>(false).First(b => b.name == "ToggleMobAi").GetComponentInChildren<TMP_Text>(true).text);

            var menuFocus = uiRouter.GetComponentsInChildren<Image>(true).FirstOrDefault(im => im.name == "MenuFocus");
            Assert.IsNotNull(menuFocus);
            Assert.IsTrue(menuFocus.enabled);
            Assert.AreEqual(uiRouter.Theme.keyboardFocus, menuFocus.sprite);

            uiRouter.GetComponentsInChildren<Button>(false).First(b => b.name == "TabGear").Select();
            yield return null;
            Assert.IsFalse(menuFocus.enabled);

            uiRouter.GetComponentsInChildren<Button>(false).First(b => b.name == "CloseInventory").Select();
            yield return null;
            Assert.IsTrue(menuFocus.enabled);
            Assert.AreEqual(uiRouter.Theme.keyboardFocus, menuFocus.sprite);

            uiRouter.ClearToastQueue();
            uiRouter.ShowToast(true, "Thông báo thử nghiệm đủ dài để kiểm tra trượt ngang một dòng trên màn hình Arena.");
            var toastMsg = uiRouter.GetComponentsInChildren<TMP_Text>(true).First(t => t.name == "Message" && t.transform.parent.name == "TextViewport");
            var toastBanner = toastMsg.transform.parent.parent;
            Assert.AreEqual(TextWrappingModes.NoWrap, toastMsg.textWrappingMode);
            Assert.IsTrue(toastMsg.richText);
            Assert.IsTrue(toastBanner.gameObject.activeSelf);
            var oldIcon = toastBanner.Find("Icon");
            Assert.IsTrue(oldIcon == null || !oldIcon.gameObject.activeSelf, "ToastBanner must not show tick/cross icons");
            Assert.AreEqual(0f, toastMsg.rectTransform.anchoredPosition.x, 0.01f);

            // Pure Gold Loot toasts sum together when queued
            uiRouter.ShowToast(true, "Nhận <b>+100 Vàng</b>", ToastCategory.Loot);
            uiRouter.ShowToast(true, "Nhận <b>+150 Vàng</b>", ToastCategory.Loot);
            Assert.AreEqual(1, uiRouter.QueuedToastCount);
            Assert.AreEqual("Nhận <b>+250 Vàng</b>", uiRouter.PeekQueuedToastText(0));
            uiRouter.ClearToastQueue();

            var preview = uiRouter.GetComponentsInChildren<Image>().First(image => image.name == "Body" && image.transform.parent.name == "PreviewBox");
            var originalPose = preview.sprite;
            yield return new WaitForSecondsRealtime(0.62f);
            Assert.AreNotSame(originalPose, preview.sprite);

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
            Assert.IsNull(uiRouter.GetComponentInChildren<ArenaTransferWindow>(false).GetComponentInChildren<ItemDetailsPanel>(true));
            Assert.AreEqual("Quay lại [2]", uiRouter.BackCommandLabel);
            uiRouter.Back();
            Assert.AreEqual(ArenaModalKind.Enhance, uiRouter.TopModal);
            Assert.AreSame(transferAction.gameObject, EventSystem.current.currentSelectedGameObject);
            uiRouter.CloseAllModals();
            uiRouter.SetDevPanelOpen(false);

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

            motor.PlaceOnGround(new Vector2(8.5f, 2.255f));
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.IsNull(overlay.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Prompt"));
            Assert.IsNotNull(uiRouter.HudView.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "TopExpStrip"));
            Assert.IsNull(uiRouter.HudView.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "AutoBtn"));

            combat.ClearFocus();
            combat.AcquireMode = BambooProbeCombatSession.FocusAcquireMode.AttackToLock;
            motor.PlaceOnGround(combat.Mobs[0].home + Vector2.left * 0.8f);
            yield return new WaitForFixedUpdate();
            combat.Step(0.02f);
            Assert.AreEqual(-1, combat.Focus);
            combat.Execute();
            Assert.GreaterOrEqual(combat.Focus, 0);
            combat.AcquireMode = BambooProbeCombatSession.FocusAcquireMode.AutoProximity;

            var scaler = uiRouter.GetComponent<CanvasScaler>();
            Assert.IsNotNull(scaler);
            Assert.AreEqual(new Vector2(1280f, 720f), scaler.referenceResolution);

            uiRouter.ToggleInventory(CharacterTab.Skills);
            yield return null;
            var invWin = uiRouter.GetComponentInChildren<ArenaInventoryWindow>(true);
            Assert.AreEqual(CharacterTab.Skills, invWin.ActiveTab);
            Assert.IsTrue(invWin.GetComponentsInChildren<TMP_Text>(false).Any(t => t.text.Contains("Nội tại")));
            uiRouter.CloseAllModals();
            yield return null;

            uiRouter.OpenUtility(UtilityPopoverKind.Settings);
            yield return null;
            Assert.AreEqual(ArenaModalKind.UtilityPopover, uiRouter.TopModal);
            uiRouter.CloseAllModals();
            yield return null;

            // 2. Enhance Slot VFX across +0..+8
            economy.DevApplyPresetProfile(DevProfileId.FreshLv20);
            for (int lv = 0; lv <= 8; lv++)
                Assert.IsTrue(economy.DevGrantItem("wpn_kiem_3_huyen_diem", "1", ItemRarity.Rare, lv).ok);
            Assert.IsTrue(economy.DevGrantItem("pot_hp_1", "1").ok);

            uiRouter.ToggleInventory(CharacterTab.Gear);
            yield return null;

            invWin = uiRouter.GetComponentInChildren<ArenaInventoryWindow>(false);
            var bagSlots = invWin.GetComponentsInChildren<ItemSlotView>(true)
                .Where(s => s.name.StartsWith("BagSlot_"))
                .ToDictionary(s => s.name);

            static void AssertSlotLayers(Component root, bool expectFill, int expectedComets)
            {
                var images = root.GetComponentsInChildren<Image>(true);
                var fill = images.First(i => i.name == "EnhanceBgFill");
                var medallion = images.FirstOrDefault(i => i.name == "EnhanceMedallion");
                var orbit = root.GetComponentInChildren<ItemEnhanceOrbitGraphic>(true);
                Assert.IsNull(medallion);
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
                Assert.GreaterOrEqual(economy.Gold, 100000);
                Assert.GreaterOrEqual(economy.Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId), 100);
                Assert.Greater(economy.Bag.CountTemplate("food_3_linh_thao_phan"), 0);
                Assert.Greater(economy.Bag.CountTemplate("wpn_kiem_3_huyen_diem"), 0);
                Assert.Greater(economy.Bag.CountTemplate("ingot_kim_nguyen_bao"), 0);
                Assert.AreEqual(6, economy.Equipped.Count);

                combat.SetPlayerClass(1);
                combat.AcquireMode = BambooProbeCombatSession.FocusAcquireMode.AutoProximity;

                var bachPos = arena.Npcs[(int)NpcId.BachLuyen].view.transform.position;
                combat.Select(0, BambooProbeCombatSession.FocusMode.Auto);
                motor.PlaceOnGround(new Vector2(bachPos.x + 0.4f, bachPos.y));
                yield return new WaitForFixedUpdate();
                yield return null;
                Assert.AreEqual((int)NpcId.BachLuyen, uiRouter.FocusedNpcIndex);
                Assert.IsFalse(uiRouter.IsNpcFocusPinned);
                Assert.AreEqual(-1, combat.Focus);

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
                yield return null;
                Assert.AreEqual(ArenaModalKind.NpcDialogue, uiRouter.TopModal);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return null;
                Assert.AreEqual(ArenaModalKind.NpcDialogue, uiRouter.TopModal);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit2));
                yield return null;
                Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return null;
                Assert.AreEqual(ArenaModalKind.NpcDialogue, uiRouter.TopModal);
                Assert.IsFalse(uiRouter.IsNpcFocusPinned);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit2));
                yield return null;
                Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;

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

                combat.SetPlayerLevel(20);
                combat.SetPlayerClass(1);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit5));
                yield return null;
                Assert.AreEqual(3, combat.SelectedSkill);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;

                uiRouter.OpenEnhance();
                yield return null;
                var costBoxRt = uiRouter.GetComponentInChildren<ArenaEnhanceWindow>(false).GetComponentsInChildren<RectTransform>(true).First(r => r.name == "CostBox");
                Canvas.ForceUpdateCanvases();
                Assert.LessOrEqual(costBoxRt.rect.height, 80f);
                uiRouter.CloseAllModals();
                yield return null;

                uiRouter.OpenShop(NpcId.BachLuyen);
                yield return null;
                uiRouter.GetComponentsInChildren<ItemSlotView>(false).First(s => s.name == "ShopSlot_0").button.onClick.Invoke();
                yield return null;
                var detailsBody = uiRouter.GetComponentInChildren<ArenaShopWindow>(false).GetComponentInChildren<ItemDetailsPanel>(false).bodyText.text;
                Assert.IsTrue(detailsBody.Contains("Giá mua:"));
                Assert.IsTrue(detailsBody.Contains("Tấn công:") && !detailsBody.Contains("Công kích:"));
                uiRouter.CloseAllModals();
                yield return null;

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                yield return null;
                Assert.AreEqual(ArenaModalKind.Inventory, uiRouter.TopModal);
                Assert.AreEqual("BagSlot_0", EventSystem.current.currentSelectedGameObject?.name);
                var invWin = uiRouter.GetComponentInChildren<ArenaInventoryWindow>(false);
                Assert.IsNull(invWin.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "InventorySections"));
                Assert.AreEqual("BagFooter", invWin.GetComponentsInChildren<Transform>(true).First(t => t.name == "BagHeader").parent.name);
                var equip0 = invWin.GetComponentsInChildren<ItemSlotView>(true).First(s => s.name == "EquipSlot_0");
                Assert.IsTrue(equip0.gameObject.activeInHierarchy);
                invWin.ShowTab(CharacterTab.Attributes); yield return null; Assert.IsTrue(equip0.gameObject.activeInHierarchy);
                invWin.ShowTab(CharacterTab.Skills); yield return null; Assert.IsTrue(equip0.gameObject.activeInHierarchy);
                invWin.ShowTab(CharacterTab.Gear); yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F)); yield return null;
                Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.B)); yield return null;
                Assert.AreEqual(ArenaModalKind.Inventory, uiRouter.TopModal);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.B)); yield return null;
                Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;

                Canvas.ForceUpdateCanvases();
                Assert.AreEqual("1", uiRouter.HudView.GetComponentsInChildren<RectTransform>(true).First(r => r.name == "UtilMenu").GetComponentInChildren<TMP_Text>(true).text);
                Assert.AreEqual("F", uiRouter.HudView.GetComponentsInChildren<RectTransform>(true).First(r => r.name == "UtilBag").GetComponentInChildren<TMP_Text>(true).text);
                var utilityDockRt = uiRouter.HudView.GetComponentsInChildren<RectTransform>(true).First(r => r.name == "UtilityDock");
                var trackerCardRt = uiRouter.HudView.GetComponentsInChildren<RectTransform>(true).First(r => r.name == "QuestTrackerCard");
                var canvasRt = uiRouter.GetComponent<RectTransform>();
                var canvasCorners = new Vector3[4]; var dockCorners = new Vector3[4]; var trackerCorners = new Vector3[4];
                canvasRt.GetWorldCorners(canvasCorners); utilityDockRt.GetWorldCorners(dockCorners); trackerCardRt.GetWorldCorners(trackerCorners);
                Assert.LessOrEqual(dockCorners[1].y, canvasCorners[1].y + 1f);
                Assert.LessOrEqual(trackerCorners[1].y, dockCorners[0].y + 0.5f);

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.H));
                yield return null;
                Assert.AreEqual(ArenaModalKind.UtilityPopover, uiRouter.TopModal);
                Assert.IsNotNull(uiRouter.GetComponentsInChildren<TMP_InputField>(false).FirstOrDefault(f => f.name == "EntryField"));
                var focusImg = uiRouter.GetComponentsInChildren<Image>(true).FirstOrDefault(im => im.name == "MenuFocus");
                Assert.IsNotNull(focusImg); Assert.IsTrue(focusImg.enabled); Assert.AreEqual(uiRouter.Theme.arenaFocus, focusImg.sprite);
                uiRouter.CloseAllModals();
                yield return null;

                Assert.IsTrue(combat.KeepTargetInPack);
                Assert.AreEqual(57, economy.Catalog.items.Length);
                Assert.AreEqual(4, economy.Catalog.items.Select(it => it.defaultRarity).Distinct().Count());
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
                Assert.AreEqual(4, rarities.Length);

                uiRouter.ToggleInventory(CharacterTab.Gear);
                yield return null;
                var bagWindow = uiRouter.GetComponentInChildren<ArenaInventoryWindow>(false);
                var nonEqSlotView = bagWindow.GetComponentsInChildren<ItemSlotView>(false)
                    .FirstOrDefault(sv => !string.IsNullOrEmpty(sv.BoundTemplateId) && !economy.Catalog.Get(sv.BoundTemplateId).IsEquipment && economy.Catalog.Get(sv.BoundTemplateId).defaultRarity != ItemRarity.Common);
                Assert.IsNotNull(nonEqSlotView);
                Assert.IsTrue(nonEqSlotView.rarityFrame != null && nonEqSlotView.rarityFrame.enabled);
                nonEqSlotView.GetComponent<Button>().onClick.Invoke();
                yield return null;
                var detailsPanel = bagWindow.GetComponentInChildren<ItemDetailsPanel>(false);
                Assert.IsTrue(detailsPanel.rarityFrame != null && detailsPanel.rarityFrame.enabled);
                uiRouter.CloseAllModals();
                yield return null;

                uiRouter.ToggleInventory(CharacterTab.Attributes);
                yield return null;
                Assert.IsNotNull(uiRouter.GetComponentInChildren<ArenaInventoryWindow>(false).GetComponentsInChildren<TMP_Text>(false).FirstOrDefault(t => t.text.Contains("Hiệu quả từ điểm thuộc tính")));
                uiRouter.CloseAllModals();
                yield return null;

                uiRouter.OpenUtility(UtilityPopoverKind.Settings);
                yield return null;
                var packToggle = uiRouter.GetComponentsInChildren<Button>(false).First(b => b.name == "ToggleKeepPack");
                Assert.AreEqual("BẬT", packToggle.GetComponentInChildren<TMP_Text>(true).text);
                packToggle.onClick.Invoke(); yield return null;
                Assert.IsFalse(combat.KeepTargetInPack);
                packToggle = uiRouter.GetComponentsInChildren<Button>(false).First(b => b.name == "ToggleKeepPack");
                Assert.AreEqual("TẮT", packToggle.GetComponentInChildren<TMP_Text>(true).text);
                packToggle.onClick.Invoke(); yield return null;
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
            Assert.Greater(initialScrolls, 0);
            Assert.IsNotNull(visual.Appearances.deathBlinkOpen);
            Assert.IsNotNull(visual.Appearances.deathBlinkClosed);

            combat.SetPlayerHpMpForProbe(0, 0);
            combat.Step(0.55f);
            yield return null;

            Assert.AreEqual("DeadHold", visual.Phase);
            var bodyRenderer = visual.GetComponentsInChildren<SpriteRenderer>(true).First(sr => sr.gameObject.name.Contains("Body") || sr.sprite == visual.Appearances.deathBlinkOpen || sr.sprite == visual.Appearances.deathBlinkClosed);
            Assert.AreEqual(visual.Appearances.deathBlinkOpen, bodyRenderer.sprite);
            Assert.AreEqual(1f, bodyRenderer.color.a, 0.001f);
            Assert.Greater(bodyRenderer.transform.localScale.y, 1.15f);
            Assert.AreEqual(ArenaModalKind.Death, uiRouter.TopModal);
            Assert.IsNotNull(uiRouter.DeathWindow);

            var input = arena.GetComponent<BambooProbeInput>();
            var kb = InputSystem.AddDevice<Keyboard>();
            input.SendMessage("OnApplicationFocus", true);
            try
            {
                var observeBtn = uiRouter.DeathWindow.GetComponentsInChildren<Button>(true).First(b => b.name == "DeathAction_2");
                EventSystem.current.SetSelectedGameObject(observeBtn.gameObject);
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Enter)); yield return null;
                InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null;

                Assert.IsTrue(uiRouter.IsDeathObserving);
                Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal);
                var dialogueFrame = uiRouter.DeathWindow.GetComponentsInChildren<Transform>(true).First(t => t.name == "DialogueFrame").gameObject;
                Assert.IsFalse(dialogueFrame.activeInHierarchy);
                var reopenBtn = uiRouter.DeathWindow.GetComponentsInChildren<Button>(true).First(b => b.name == "ObserveReopenBtn");
                Assert.IsTrue(reopenBtn.gameObject.activeInHierarchy);

                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Digit1)); yield return null;
                InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null;
                Assert.IsFalse(uiRouter.IsDeathObserving);
                Assert.AreEqual(ArenaModalKind.Death, uiRouter.TopModal);
                Assert.IsTrue(dialogueFrame.activeInHierarchy);

                observeBtn.onClick.Invoke(); yield return null;
                Assert.IsTrue(uiRouter.IsDeathObserving);
                Assert.IsFalse(dialogueFrame.activeInHierarchy);
                Assert.IsTrue(reopenBtn.gameObject.activeInHierarchy);

                reopenBtn.onClick.Invoke(); yield return null;
                Assert.IsFalse(uiRouter.IsDeathObserving);
                Assert.AreEqual(ArenaModalKind.Death, uiRouter.TopModal);
                Assert.IsTrue(dialogueFrame.activeInHierarchy);
            }
            finally { InputSystem.RemoveDevice(kb); }

            uiRouter.DeathWindow.GetComponentsInChildren<Button>(true).First(b => b.name == "DeathAction_0").onClick.Invoke();
            yield return null;

            Assert.Greater(combat.PlayerHP, 0);
            Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal);
            Assert.AreEqual(initialScrolls - 1, economy.CountItem("util_hoi_sinh_phu"));
            Assert.IsTrue(combat.IsReviveInvulnerable);
            var ringSr = visual.GetComponentsInChildren<SpriteRenderer>(true).First(sr => sr.name == "ReviveRingAura");
            var sparkSr = visual.GetComponentsInChildren<SpriteRenderer>(true).First(sr => sr.name == "ReviveSparkles");
            Assert.IsNull(ringSr.sprite);
            Assert.IsNotNull(sparkSr.sprite);

            combat.Step(2.05f);
            yield return null;
            Assert.IsFalse(combat.IsReviveInvulnerable);
            Assert.IsNull(ringSr.sprite);
            Assert.IsNull(sparkSr.sprite);

            combat.SetPlayerHpMpForProbe(0, 0);
            combat.Step(0.55f);
            yield return null;
            Assert.AreEqual(ArenaModalKind.Death, uiRouter.TopModal);

            uiRouter.DeathWindow.GetComponentsInChildren<Button>(true).First(b => b.name == "DeathAction_1").onClick.Invoke();
            yield return null;

            Assert.AreEqual(combat.MaxHP, combat.PlayerHP);
            Assert.AreEqual(combat.MaxMP, combat.PlayerMP);
            Assert.AreEqual(ArenaModalKind.None, uiRouter.TopModal);
            Assert.Less(Vector2.Distance(motor.Position, motor.SpawnPosition), 0.35f);
            Assert.AreEqual(initialUsedSlots, economy.Bag.UsedSlots);
        }
    }
}
#endif
