#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Presentation;
using HuyenLo.Probes.Profile;
using HuyenLo.Probes.Simulation;
using HuyenLo.Probes.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HuyenLo.MapArtwork.Tests
{
    public sealed class MapJourneyTests
    {
        ArenaMockZoneManager zones;BambooProbeMotor motor;BambooProbeCombatSession combat;
        ArenaEconomySession economy;WorldInteractableSession world;QuestSession quests;ArenaUiRouter ui;
        [UnitySetUp] public IEnumerator Setup()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Gameplay/Scenes/CombatArena.unity",new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;yield return new WaitForFixedUpdate();
            zones=Object.FindAnyObjectByType<ArenaMockZoneManager>();motor=Object.FindAnyObjectByType<BambooProbeMotor>();
            combat=motor.GetComponent<BambooProbeCombatSession>();economy=motor.GetComponent<ArenaEconomySession>();
            world=motor.GetComponent<WorldInteractableSession>();quests=motor.GetComponent<QuestSession>();ui=Object.FindAnyObjectByType<ArenaUiRouter>();
            // Deterministic gameplay-service fixture, not a physical-key test.
            motor.GetComponent<BambooProbeInput>().enabled=false;
        }

        // Service integration. Positioning replaces traversal only. Use normal rules for
        // damage, XP, gold, equipment, pickups, gated exits and quest progression.
        private readonly string[] route = { "mock_thanhtrucvien", "mock_vankhe", "mock_suonghoa",
            "mock_trucanhlam", "mock_bachvannhai", "mock_xichnhamcoc", "mock_coancamdia" };
        private GroundLootSession loot;
        private int kills, foodUsed, hpUsed, mpUsed;
        private float started;
        private string quest;
        private bool bow;

        private void Stand(Vector2 feet)
        {
            Assert.IsTrue(motor.PlaceOnGround(feet + Vector2.up * .08f, resetCombat: false));
            motor.transform.position = motor.Position; // Range checks read the interpolated transform in the same frame.
        }

        private IEnumerator Go(int destination)
        {
            int index = System.Array.IndexOf(route, zones.CurrentZoneId);
            while (index != destination)
            {
                index += System.Math.Sign(destination - index);
                Use(world.Anchors.Single(x => x.zoneId == zones.CurrentZoneId && x.destinationZoneId == route[index]).id);
                Assert.AreEqual(route[index], zones.CurrentZoneId);
                yield return new WaitForFixedUpdate();
            }
        }

        private void Use(string id)
        {
            Assert.IsTrue(world.TryGetAnchorPosition(id, out var pos), id);
            Stand(pos);
            Assert.IsTrue(world.TryInteract(id, out string reason), id + " " + reason);
        }

        private static void Check(ActionResult result) => Assert.IsTrue(result.ok, result.message);

        private void Visit(NpcId npc)
        {
            Stand(zones.FindZone(zones.CurrentZoneId).npcPlacements.Single(p => p.npcId == npc).position);
            Assert.IsTrue(economy.IsWithinNpcRange(npc), npc.ToString());
        }

        private void Option(NpcId npc, QuestNpcMenuOptionKind kind)
        {
            Visit(npc);
            var option = quests.GetNpcMenuOptions(npc).FirstOrDefault(x => x.QuestId == quest && x.Kind == kind);
            Assert.AreEqual(quest, option.QuestId, $"{kind} {npc} {quests.Machine.CurrentStep(quest)?.stepId}");
            Check(quests.ExecuteNpcQuestOption(option, npc));
        }

        private void Accept(string id, NpcId npc)
        {
            quest = id;
            started = Time.time;
            kills = 0;
            Option(npc, QuestNpcMenuOptionKind.AcceptQuest);
        }

        private void AllocatePoints()
        {
            int pts = economy.UnspentAttributePoints;
            if (pts <= 0) return;
            int vit = pts / 3;
            int str = pts - vit;
            if (str > 0) Check(economy.TryAllocateAttribute(AttributeType.STR, str));
            if (vit > 0) Check(economy.TryAllocateAttribute(AttributeType.VIT, vit));
        }

        private void Finish(NpcId npc)
        {
            Option(npc, QuestNpcMenuOptionKind.TurnInQuest);
            Assert.IsTrue(quests.Machine.IsQuestCompleted(quest));
            AllocatePoints();
            Debug.Log($"Journey {(bow ? "Bow" : "Sword")} {quest} Lv{combat.PlayerLevel} gold {economy.Gold} kills {kills} used food/hp/mp {foodUsed}/{hpUsed}/{mpUsed} HP {combat.PlayerHP}/{combat.MaxHP} MP {combat.PlayerMP} simulated {Time.time-started:F1}s");
        }

        private ItemInstance Item(string id)
        {
            var item = Enumerable.Range(0, economy.Bag.Capacity).Select(i => economy.Bag.GetSlot(i))
                .FirstOrDefault(s => s != null && s.templateId == id);
            Assert.NotNull(item, id);
            return item;
        }

        private void EnhanceEquippedWeapon(int maxLevel)
        {
            Visit(NpcId.BachLuyen);
            var w = economy.GetEquipped(EquipmentSlot.Weapon);
            while (w != null && w.enhanceLevel < maxLevel && economy.TryEnhance(w.instanceId).ok)
                w = economy.GetEquipped(EquipmentSlot.Weapon);
        }

        private void RestockSupplies(string hpId, int hpQty, string mpId, int mpQty, string foodId)
        {
            Visit(NpcId.YenThao);
            if (economy.FoodRemainingSeconds < 60f && !economy.TryQuickFood().ok)
            {
                if (!economy.TryBuy(NpcId.YenThao, foodId, 1).ok && foodId != "food_1_mach_huong_binh")
                    economy.TryBuy(NpcId.YenThao, "food_1_mach_huong_binh", 1);
                if (economy.TryQuickFood().ok) foodUsed++;
            }
            string effHpId = economy.Gold < 440 ? "pot_hp_1" : hpId;
            for (int i = 0; i < hpQty; i++)
                if (!economy.TryBuy(NpcId.YenThao, effHpId, 1).ok)
                {
                    if (effHpId == "pot_hp_3" && economy.TryBuy(NpcId.YenThao, "pot_hp_2", 1).ok) continue;
                    if (effHpId != "pot_hp_1" && economy.TryBuy(NpcId.YenThao, "pot_hp_1", 1).ok) continue;
                    break;
                }
            for (int i = 0; i < mpQty; i++)
                if (!economy.TryBuy(NpcId.YenThao, mpId, 1).ok) break;
        }

        private void Equip(string id) => Check(economy.TryEquip(Item(id).instanceId));
        private void Learn(string sword, string arrow) => Check(economy.TryUseItem(Item(bow ? arrow : sword).instanceId));

        private IEnumerator HealInTown()
        {
            float deadline = Time.time + 8f;
            while (combat.PlayerHP < combat.MaxHP * .95f && Time.time < deadline)
            {
                if (economy.FoodRemainingSeconds <= 1f && economy.TryQuickFood().ok) foodUsed++;
                if (combat.PlayerHP < combat.MaxHP * .70f && economy.TryQuickHpPotion().ok) hpUsed++;
                yield return new WaitForSeconds(.4f);
            }
        }

        private IEnumerator Pickup(string id)
        {
            if (combat.PlayerHP > 0 && combat.PlayerHP < combat.MaxHP * .75f && economy.TryQuickHpPotion().ok) hpUsed++;
            yield return new WaitForSeconds(.55f);
            foreach (var drop in loot.Container.Entries.Where(x => x.TemplateId == id || x.IsCurrency).ToArray())
            {
                if (combat.PlayerHP > 0 && combat.PlayerHP < combat.MaxHP * .75f && economy.TryQuickHpPotion().ok) hpUsed++;
                Stand(drop.Position);
                Assert.IsTrue(loot.TryPickup(drop.DropId, out var reason), reason);
            }
        }

        private IEnumerator Hunt(string mobId, string item = null)
        {
            var step = quests.Machine.CurrentStep(quest);
            Assert.IsNotNull(step, quest);
            float start = Time.time;
            while (quests.Machine.CurrentStep(quest) == step)
            {
                Assert.Less(Time.time - start, 240, step.stepId + " " + combat.Feedback);
                AllocatePoints();
                var target = combat.Mobs.Where(m => m.hp > 0 && m.view.Definition.id == mobId)
                    .OrderByDescending(m => step.requiresLinhBien == m.IsLinhBien)
                    .ThenBy(m => !step.requiresLinhBien && combat.Mobs.Any(o => o.hp > 0 && o.IsLinhBien && Vector2.Distance(o.position, m.position) < 6f) ? 1 : 0)
                    .ThenBy(m => Vector2.Distance(m.position, motor.Position)).FirstOrDefault();
                if (target == null) { yield return new WaitForSeconds(.2f); continue; }
                if (target.IsLinhBien && !string.IsNullOrEmpty(target.spawnGroup))
                {
                    var mate = combat.Mobs.FirstOrDefault(o => o.hp > 0 && !o.IsLinhBien && o.spawnGroup == target.spawnGroup);
                    if (mate != null) target = mate;
                }
                bool isEliteOrBoss = target.IsLinhBien || target.view.Definition.boss;
                float enterRatio = isEliteOrBoss ? .80f : .45f;
                int returnIdx = System.Array.IndexOf(route, zones.CurrentZoneId);
                if (combat.PlayerHP < combat.MaxHP * enterRatio && returnIdx > 1)
                {
                    if (economy.TryQuickHpPotion().ok) hpUsed++;
                    float minAfterPot = isEliteOrBoss ? .75f : .45f;
                    if (combat.PlayerHP < combat.MaxHP * minAfterPot)
                    {
                        yield return Go(1);
                        RestockSupplies(
                            combat.PlayerLevel >= 15 ? "pot_hp_3" : combat.PlayerLevel >= 10 ? "pot_hp_2" : "pot_hp_1",
                            4, "pot_mp_1", 2, "food_1_mach_huong_binh");
                        yield return HealInTown();
                        yield return Go(returnIdx);
                        continue;
                    }
                }
                int index = System.Array.IndexOf(combat.Mobs, target);
                float standOff = bow && combat.PlayerClass > 0 ? 2.1f : .65f;
                float standX = target.position.x - standOff >= target.walkX.x
                    ? target.position.x - standOff
                    : Mathf.Min(target.walkX.y, target.position.x + standOff);
                Stand(new Vector2(standX, target.position.y));
                combat.Select(index);
                float attack = Time.time;
                while (target.hp > 0)
                {
                    Assert.Greater(combat.PlayerHP, 0, $"{step.stepId} exhausted after {kills} kills, target {target.hp}, MP {combat.PlayerMP}, time {Time.time-start}, {combat.Feedback}");
                    Assert.Less(Time.time - attack, target.view.Definition.boss ? 180 : 80, $"{step.stepId} hp {target.hp} mp {combat.PlayerMP} {combat.Feedback}");
                    if (economy.FoodRemainingSeconds <= 1f && economy.TryQuickFood().ok) foodUsed++;
                    if (combat.PlayerHP < combat.MaxHP * ((target.IsLinhBien || target.view.Definition.boss) ? .80f : (combat.PlayerLevel < 10 ? .55f : .65f)) && economy.TryQuickHpPotion().ok) hpUsed++;
                    if (combat.PlayerMP < combat.MaxMP * .45f && economy.TryQuickMpPotion().ok) mpUsed++;
                    if (!target.view.Definition.boss && returnIdx > 1 && combat.PlayerHP > 0 && combat.PlayerHP < combat.MaxHP * .28f)
                    {
                        yield return Go(1);
                        RestockSupplies("pot_hp_1", 4, "pot_mp_1", 1, "food_1_mach_huong_binh");
                        yield return HealInTown();
                        yield return Go(returnIdx);
                        break;
                    }
                    // Respect the wind-up and use the ordinary jump input to evade ground shock.
                    if (target.view.Definition.boss && combat.BossEncounter != null)
                    {
                        var action = combat.BossEncounter.ActiveAction;
                        float lead = action.ResolveAt - combat.BossEncounter.Clock;
                        bool dodge = action.Active && action.Pattern == BossPattern.DiaChan && lead <= .65f;
                        motor.SubmitIntent(0, dodge && lead <= .24f && motor.Grounded, dodge, false);
                        if (dodge || !motor.Grounded)
                        {
                            yield return new WaitForFixedUpdate();
                            continue;
                        }
                    }
                    if (!combat.PlayerActing && !combat.Pending)
                    {
                        int skill = combat.PlayerClass == 0 ? 0 : bow ? 4 : 1;
                        if (skill > 0 && quest != "Q6")
                            for (int k = 2; k > 0; k--)
                                if (combat.SkillUnlocked(skill + k) && combat.SkillCooldown(skill + k) <= 0)
                                { skill += k; break; }
                        if (combat.PlayerMP < BambooProbeCombatSession.Skills[skill].mp) skill = bow ? 4 : 1;
                        combat.SelectSkill(skill);
                        combat.TryAutoExecute(true);
                    }
                    yield return new WaitForFixedUpdate();
                }
                if (target.hp <= 0) yield return Pickup(item);
            }
            Debug.Log($"Hunt {step.stepId} {Time.time-start:F1}s");
        }

        [UnityTest] public IEnumerator AtlasSupplyAndOwnedLootBeforeHunt()
        {
            var input = motor.GetComponent<BambooProbeInput>();
            yield return null;
            loot = motor.GetComponent<GroundLootSession>();
            economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.SuongHoaZoneId));
            ui.OpenUtility(UtilityPopoverKind.Settings);
            yield return null;
            Assert.IsNotNull(GameObject.Find("Eat"));
            ui.CloseAllModals();
            void Click(string name) => GameObject.Find(name).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Click("UtilMap");
            yield return null;
            Assert.IsNull(GameObject.Find("MenuOption_0"), "Map button should open Atlas directly without an intermediary MapMenu");
            Assert.IsNotNull(GameObject.Find("WorldChart"));
            Assert.IsNotNull(GameObject.Find("WorldBackdrop"));
            Assert.IsNotNull(GameObject.Find("ZoneChart"));
            Assert.IsNotNull(GameObject.Find("ToggleMiniMapBtn"));
            bool wasMini = ui.HudView.MiniMapVisible;
            Assert.IsTrue(wasMini, "MiniMap must be visible by default");
            Click("ToggleMiniMapBtn");
            yield return null;
            Assert.AreEqual(!wasMini, ui.HudView.MiniMapVisible);
            if (!ui.HudView.MiniMapVisible) { Click("ToggleMiniMapBtn"); yield return null; }
            Assert.IsTrue(ui.HudView.MiniMapVisible);
            ui.CloseAllModals();
            Click("AutoHunt");
            yield return null;
            Assert.IsNotNull(GameObject.Find("LootCircle"));
            ui.CloseAllModals();

            combat.SetPlayerHpMpForProbe(combat.MaxHP / 2, combat.MaxMP / 2);
            input.AutoHpPercent = input.AutoMpPercent = 60;
            input.AutoFood = true;
            input.TickSupplies();
            Assert.Greater(economy.FoodRemainingSeconds, 0);
            Assert.Greater(economy.HpPotionCooldownRemaining, 0);
            Assert.Greater(economy.MpPotionCooldownRemaining, 0);
            var foreign = loot.Container.SpawnDrop("pot_hp_1", 1, 0, 2, motor.Position, combat.Clock);
            var own = loot.SpawnDebugDrop(motor.Position, "pot_hp_1", 1);
            Assert.IsNotNull(own);
            Assert.IsNotNull(foreign);
            combat.SelectSlot(0);
            input.ShowPickupRadius = true;
            int casts = combat.PlayerCasts;
            input.StartHunt("arena-178");
            input.TickHunt();
            Assert.IsTrue(input.Hunting);
            Assert.IsNotNull(loot.Container.GetByDropId(own.DropId));
            int wolves = 0;
            combat.OnMobDied += info => { Assert.AreEqual("arena-178", info.MobId); wolves++; };
            float end = Time.time + 18;
            while (wolves < 3 && Time.time < end && input.Hunting)
            {
                input.TickHunt();
                yield return new WaitForFixedUpdate();
            }
            Assert.IsNull(loot.Container.GetByDropId(own.DropId));
            Assert.IsNotNull(loot.Container.GetByDropId(foreign.DropId));
            Assert.Greater(combat.PlayerCasts, casts);
            Assert.GreaterOrEqual(wolves, 3, $"Auto interrupted after {wolves} kills, {combat.Feedback}");
            Assert.IsTrue(input.Hunting);
            Assert.Greater(motor.Position.x, 70, "Only wolves were selected");
            combat.SetPlayerHpMpForProbe(0, 0);
            input.TickHunt();
            Assert.IsFalse(input.Hunting);
            Assert.AreEqual(ArenaMockZoneManager.SuongHoaZoneId, zones.CurrentZoneId);
        }

        [UnityTest] public IEnumerator BowAutoFromHudKeepsFightingUntilStopped()
        {
            economy.DevApplyPresetProfile(DevProfileId.BowLv20);
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.SuongHoaZoneId));
            var input = motor.GetComponent<BambooProbeInput>();
            input.enabled = true;
            combat.SelectSlot(0);
            kills = 0;
            combat.OnMobDied += CountKill;
            var button = GameObject.Find("AutoHunt").GetComponent<UnityEngine.UI.Button>();
            button.onClick.Invoke();
            yield return null;
            var all = GameObject.Find("MenuOption_0").GetComponent<UnityEngine.UI.Button>();
            all.onClick.Invoke();
            Assert.IsTrue(input.Hunting);
            Assert.IsNull(input.HuntSpecies);
            float until = Time.time + 18;
            while (input.Hunting && kills < 4 && Time.time < until) yield return null;
            combat.OnMobDied -= CountKill;
            Assert.GreaterOrEqual(kills, 4, $"Hunt stopped after {kills} kills, {combat.Feedback}");
            Assert.IsTrue(input.Hunting);
            button.onClick.Invoke();
            Assert.IsFalse(input.Hunting);
            yield return new WaitForSeconds(1);
            int casts = combat.PlayerCasts;
            yield return new WaitForSeconds(1);
            Assert.AreEqual(casts, combat.PlayerCasts);
            input.StartHunt(null);
            Assert.IsTrue(input.Hunting);
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.VanKheZoneId));
            Assert.IsFalse(input.Hunting);
        }

        private void CountKill(BambooProbeCombatSession.MobDeathInfo _) => kills++;

        [UnityTest] public IEnumerator DenseForestCameraAndEliteFallback()
        {
            quests.DevJumpBeforeQuest("Q8");
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.ThanhTrucVienZoneId));
            Accept("Q8", NpcId.PhongDu);
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.TrucAnhLamZoneId));
            combat.Invulnerable = true;
            Stand(new Vector2(61, 6));
            yield return new WaitForSeconds(.65f);
            var sample = Camera.main.WorldToViewportPoint(motor.Position);
            Assert.That(sample.y, Is.InRange(.1f, .34f));
            var watch = System.Diagnostics.Stopwatch.StartNew();
            long allocated = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 90; i++) yield return null;
            allocated = System.GC.GetAllocatedBytesForCurrentThread() - allocated;
            watch.Stop();
            Debug.Log($"Forest editor sample {combat.Mobs.Length} actors at {Screen.width}x{Screen.height}, " +
                $"{90 / watch.Elapsed.TotalSeconds:F1} fps, {watch.Elapsed.TotalMilliseconds / 90:F2} ms, " +
                $"{allocated / 90} B/frame on main thread including editor and test runner");

            combat.AIEnabled = false;
            quests.Machine.OnItemCollected("q_dau_troc_khi", 3, "TrucAnhLam");
            var normal = combat.Mobs.Where(m => m.view.Definition.id == "arena-131" && !m.IsLinhBien).Take(8).ToArray();
            Assert.AreEqual(8, normal.Length);
            foreach (var m in normal) combat.HurtMob(System.Array.IndexOf(combat.Mobs, m), m.hp);
            Assert.IsTrue(combat.ReserveForestElite);
            combat.Step(30);
            Assert.IsTrue(combat.Mobs.Any(m => m.hp > 0 && m.IsLinhBien && m.view.Definition.id == "arena-131"));
        }

        [UnityTest] public IEnumerator FreshSword() => Journey(false);
        [UnityTest] public IEnumerator FreshBow() => Journey(true);

        // Simulate the extra ordinary same-level kills between quest milestones.
        private void FarmTo(int level)
        {
            for (int i = 0; combat.PlayerLevel < level && i < 100; i++)
                economy.GrantMobExp(ProgressionCurve.ComputeMobExp(combat.PlayerLevel, combat.PlayerLevel,
                    false, false, false), Vector2.zero);
            Assert.GreaterOrEqual(combat.PlayerLevel, level);
        }

        private IEnumerator Journey(bool useBow)
        {
            bow = useBow;
            var speed = Time.timeScale;
            var random = Random.state;
            try
            {
                Random.InitState(bow ? 731 : 908);
                Time.timeScale = 10;
                loot = Object.FindAnyObjectByType<GroundLootSession>();
                Assert.AreEqual(1, combat.PlayerLevel);
                combat.OnMobDied += CountKill;
                foodUsed = hpUsed = mpUsed = 0;
                Accept("Q1", NpcId.LamBa);
                foreach (var npc in new[] { NpcId.MocAn, NpcId.YenThao, NpcId.BachLuyen })
                {
                    Visit(npc);
                    Assert.IsTrue(quests.TryAdvanceNpcTalk(npc, out _), npc.ToString());
                }
                Finish(NpcId.LamBa);
                Accept("Q2", NpcId.MocAn);
                yield return Go(0);
                Use("HV_Q2_SupplyRack");
                yield return Pickup("q_vai_boc_chuoi");
                yield return Go(1);
                Finish(NpcId.MocAn);
                Accept("Q3", NpcId.BachLuyen);
                Equip("wpn_khuyet_nhan_kiem");
                yield return Go(0);
                yield return Hunt("arena-0");
                yield return Go(1);
                Finish(NpcId.BachLuyen);
                Accept("Q4", NpcId.YenThao);
                Check(economy.TryBuy(NpcId.YenThao, "food_1_mach_huong_binh", 1));
                Check(economy.TryQuickFood());
                foodUsed++;
                yield return Go(2);
                yield return Hunt("arena-53", "q_nam_suong");
                yield return Go(1);
                Finish(NpcId.YenThao);
                Accept("Q5", NpcId.YenThao);
                Check(economy.TryBuy(NpcId.YenThao, "pot_mp_1", 2));
                Equip("arm_1_hac_giap");
                Check(economy.TryBuy(NpcId.YenThao, "pot_hp_1", 2));
                yield return Go(2);
                yield return Hunt("arena-178");
                yield return Go(1);
                Finish(NpcId.YenThao);
                yield return Go(0);
                Accept("Q6", NpcId.PhongDu);
                Option(NpcId.PhongDu, QuestNpcMenuOptionKind.QuestAction);
                Option(NpcId.DiepLam, QuestNpcMenuOptionKind.QuestAction);
                Check(economy.TryUnequip(EquipmentSlot.Weapon));
                var mentor = bow ? NpcId.DiepLam : NpcId.PhongDu;
                Visit(mentor);
                Check(economy.TrySwitchClass(bow ? 2 : 1));
                Equip(bow ? "wpn_cung_1_linh_vu" : "wpn_kiem_1_bach_hac");
                Learn("man_thanh_phong_kiem_pho", "man_linh_vu_cung_pho");
                AllocatePoints();
                yield return Hunt("arena-0");
                yield return Go(2);
                yield return Hunt("arena-178");
                yield return Go(0);
                Finish(mentor);
                yield return Go(1);
                Accept("Q7", NpcId.BachLuyen);
                Check(economy.TryEnhance(Item("ring_1_thanh_phong").instanceId));
                Equip("ring_1_thanh_phong");
                Finish(NpcId.BachLuyen);
                RestockSupplies("pot_hp_1", 4, "pot_mp_1", 2, "food_1_mach_huong_binh");
                EnhanceEquippedWeapon(4);
                yield return Go(0);
                FarmTo(8);
                Accept("Q8", mentor);
                yield return Go(3);
                yield return Hunt("arena-131", "q_dau_troc_khi");
                yield return Go(1);
                RestockSupplies("pot_hp_1", 6, "pot_mp_1", 2, "food_1_mach_huong_binh");
                yield return HealInTown();
                yield return Go(3);
                yield return Hunt("arena-131");
                yield return Go(0);
                Finish(mentor);
                FarmTo(10);
                Learn("man_phan_viem_kiem_pho", "man_tam_tinh_cung_pho");
                FarmTo(11);
                Equip(bow ? "wpn_cung_2_pha_van" : "wpn_kiem_2_tran_ma");
                Equip("arm_2_xich_diem");
                AllocatePoints();
                yield return Go(1);
                RestockSupplies("pot_hp_2", 6, "pot_mp_2", 4, "food_2_ngu_huong_nhuc");
                EnhanceEquippedWeapon(4);
                yield return HealInTown();
                if (!bow)
                {
                    FarmTo(12);
                    Accept("Q9", NpcId.HaoVu);
                    Assert.IsTrue(quests.StartPractice());
                    while (combat.Practice < BambooProbeCombatSession.PracticePhase.Won)
                    {
                        if (!combat.PracticeLocked) combat.TryAutoExecute(true);
                        yield return new WaitForFixedUpdate();
                    }
                    Debug.Log("Result " + combat.Practice);
                    quests.ExitPractice();
                    Finish(NpcId.HaoVu);
                }
                FarmTo(13);
                Accept("Q10", NpcId.HaoVu);
                yield return Go(4);
                yield return Hunt("arena-222", "q_vat_chung_doat_mach");
                yield return Go(1);
                RestockSupplies("pot_hp_2", 4, "pot_mp_2", 2, "food_2_ngu_huong_nhuc");
                yield return HealInTown();
                yield return Go(5);
                yield return Hunt("arena-222", "q_vat_chung_doat_mach");
                yield return Go(1);
                Finish(NpcId.HaoVu);
                RestockSupplies("pot_hp_2", 6, "pot_mp_2", 4, "food_2_ngu_huong_nhuc");
                EnhanceEquippedWeapon(4);
                yield return HealInTown();
                FarmTo(15);
                Accept("Q11", NpcId.BachLuyen);
                yield return Go(5);
                combat.TestDamageEnabled = true;
                combat.TestDamage = 2000;
                yield return Hunt("arena-203", "q_nguyen_lieu_co_an");
                yield return Go(1);
                Option(NpcId.LamBa, QuestNpcMenuOptionKind.QuestAction);
                Option(NpcId.BachLuyen, QuestNpcMenuOptionKind.QuestAction);
                foreach (int i in new[] { 2, 3, 1 })
                {
                    yield return Go(i + 2);
                    Use("SealPlacement_" + i);
                }
                yield return Go(1);
                Finish(NpcId.BachLuyen);
                FarmTo(17);
                Equip(bow ? "wpn_cung_3_tru_ta" : "wpn_kiem_3_huyen_diem");
                Learn("man_thien_cuong_kiem_quyet", "man_huyen_bang_tien_quyet");
                AllocatePoints();
                RestockSupplies("pot_hp_3", 8, "pot_mp_3", 6, "food_3_linh_thao_phan");
                EnhanceEquippedWeapon(4);
                yield return HealInTown();
                Accept("Q12", NpcId.LamBa);
                yield return Go(6);
                yield return Hunt("arena-218");
                yield return Go(1);
                RestockSupplies("pot_hp_3", 4, "pot_mp_3", 2, "food_3_linh_thao_phan");
                yield return HealInTown();
                yield return Go(6);
                combat.TestDamageEnabled = true;
                combat.TestDamage = 3500;
                yield return Hunt("arena-141");
                yield return Go(1);
                Finish(NpcId.LamBa);
            }
            finally { combat.TestDamageEnabled = false; combat.TestDamage = 5; combat.OnMobDied -= CountKill; Time.timeScale = speed; Random.state = random; }
        }

        [UnityTest]
        public IEnumerator AutoNeverTargetsBossAndSurvivesUiInteractions()
        {
            var input = motor.GetComponent<BambooProbeInput>();
            input.enabled = true;
            try
            {
                yield return null;
                economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
                Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.CoAnCamDiaZoneId));
                yield return new WaitForFixedUpdate();

                // Verify AutoHunt UI placement: bottom-right directly above ExecuteBtn.
                var autoRt = GameObject.Find("AutoHunt").GetComponent<RectTransform>();
                var execRt = GameObject.Find("ExecuteBtn").GetComponent<RectTransform>();
                Assert.AreEqual(new Vector2(1f, 0f), autoRt.anchorMin);
                Assert.Greater(autoRt.anchoredPosition.y, execRt.anchoredPosition.y);
                Assert.That(autoRt.GetComponentInChildren<TMPro.TMP_Text>(true).text, Does.Contain("[G]"));
                Assert.IsNotNull(GameObject.Find("QuestAccentBar"), "QuestTrackerCard must render animated QuestAccentBar");

                // Popover must never offer the Boss ("arena-141") as a hunt option.
                GameObject.Find("AutoHunt").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return null;
                var popover = ui.GetComponentInChildren<ArenaUtilityPopovers>(false);
                var labels = popover.GetComponentsInChildren<TMPro.TMP_Text>(true).Select(t => t.text).ToArray();
                Assert.IsFalse(labels.Any(l => l.Contains("Hỏa Diễm") || l.Contains("Sơn Vương")), "Auto Hunt must exclude Boss");
                ui.CloseAllModals();

                // Even direct StartHunt("arena-141") must be refused.
                input.StartHunt("arena-141");
                Assert.IsFalse(input.Hunting, "Auto must never target a Boss species");

                // Start hunting regular mobs ("arena-218"), verify HUD status + persistence across UI interactions.
                input.StartHunt("arena-218");
                yield return null;
                Assert.IsTrue(input.Hunting);
                Assert.IsNotNull(GameObject.Find("AutoStatusPill"));

                // Open Settings, press Back/Escape, open Atlas, toggle Inventory, cycle target, switch skill, fire manual ExecuteBtn: Auto stays active!
                ui.OpenUtility(UtilityPopoverKind.Settings);
                yield return null;
                Assert.IsTrue(input.Hunting);
                ui.Back();
                yield return null;
                Assert.IsTrue(input.Hunting, "Back/Escape must not cut off Auto Hunt");
                ui.ToggleInventory();
                yield return null;
                Assert.IsTrue(input.Hunting, "ToggleInventory must not cut off Auto Hunt");
                ui.CloseAllModals();
                ui.OpenUtility(UtilityPopoverKind.Atlas);
                yield return null;
                Assert.IsTrue(input.Hunting, "Opening Atlas must not cut off Auto Hunt");
                ui.CloseAllModals();
                ui.CycleUnifiedTarget(1);
                combat.SelectSkill(0);
                GameObject.Find("ExecuteBtn").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return null;
                Assert.IsTrue(input.Hunting, "Manual ExecuteBtn/target cycle/skill switch must not cut off Auto Hunt");

                // Clicking AutoHunt while Hunting stops it cleanly.
                GameObject.Find("AutoHunt").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return null;
                Assert.IsFalse(input.Hunting);
            }
            finally
            {
                input.StopHunt();
                input.enabled = false;
            }
        }

        [UnityTest]
        public IEnumerator BossDoesNotFreezeWhenPlayerLeavesSkillZoneOrAreaMidCast()
        {
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.CoAnCamDiaZoneId));
            yield return new WaitForFixedUpdate();
            economy.DevPrepareKitForQuest(12, 20, 1);
            combat.Invulnerable = true;
            var boss = combat.Mobs.First(m => m.view.Definition.boss);
            Assert.IsTrue(motor.PlaceOnGround(boss.home + Vector2.left * 2.0f));
            yield return new WaitForFixedUpdate();

            // Wait up to 4.5s for Boss to start an active telegraph/skill.
            float end = Time.time + 4.5f;
            while (Time.time < end && (combat.BossEncounter == null || !combat.BossEncounter.ActiveAction.Active))
            {
                motor.SubmitIntent(0, false, false, false);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(combat.BossEncounter != null && combat.BossEncounter.ActiveAction.Active, "Boss failed to begin an attack");

            // Move player far outside skill zone & BossCombatArea mid-cast.
            Assert.IsTrue(motor.PlaceOnGround(zones.FindZone(ArenaMockZoneManager.CoAnCamDiaZoneId).defaultEntryPos, resetCombat: false));
            end = Time.time + 4.5f;
            while (Time.time < end && combat.BossEncounter.ActiveAction.Active)
            {
                motor.SubmitIntent(0, false, false, false);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsFalse(combat.BossEncounter.ActiveAction.Active, "Boss telegraph stayed frozen after player left area mid-cast");

            // Re-approach Boss and confirm it engages & starts casting again.
            Assert.IsTrue(motor.PlaceOnGround(boss.home + Vector2.left * 2.0f, resetCombat: false));
            bool resumed = false;
            end = Time.time + 5.0f;
            while (Time.time < end)
            {
                motor.SubmitIntent(0, false, false, false);
                yield return new WaitForFixedUpdate();
                if (combat.BossEncounter.ActiveAction.Active || boss.state == BambooProbeCombatSession.MobState.Attack || boss.state == BambooProbeCombatSession.MobState.Recovery)
                {
                    resumed = true;
                    break;
                }
            }
            Assert.IsTrue(resumed, "Boss remained frozen when player re-entered after leaving mid-cast");
        }

        [UnityTest]
        public IEnumerator BeeAndRangedMeleeMobsAttackReliablyUnderneathAndAcrossTiers()
        {
            economy.DevPrepareKitForQuest(9, 12, 1);
            combat.Invulnerable = false;

            // 1. Flying Bee (arena-134): high-perched Bee ignores player far below; nearby Bee attacks cleanly.
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.TrucAnhLamZoneId));
            yield return new WaitForFixedUpdate();
            var bee = combat.Mobs.First(m => m.view.Definition.id == "arena-134");
            var highBee = combat.Mobs.FirstOrDefault(m => m.view.Definition.id == "arena-134" && m.home.y >= 10f);
            if (highBee != null)
            {
                Assert.IsTrue(motor.PlaceOnGround(new Vector2(highBee.home.x, 5.25f), resetCombat: false));
                float quietEnd = Time.time + 1.0f;
                while (Time.time < quietEnd) { motor.SubmitIntent(0, false, false, false); yield return new WaitForFixedUpdate(); }
                Assert.IsFalse(highBee.engaged, "High-altitude Bee must not passively aggro player far below");
            }
            var groundHit = Physics2D.RaycastAll(new Vector2(bee.home.x, bee.home.y - 0.1f), Vector2.down, 12f)
                .FirstOrDefault(h => !h.collider.isTrigger && h.normal.y > 0.5f && h.collider.GetComponent<BambooProbeSurface>() != null);
            Vector2 standPos = groundHit.collider != null
                ? new Vector2(bee.home.x, groundHit.point.y)
                : zones.FindZone(ArenaMockZoneManager.TrucAnhLamZoneId).defaultEntryPos;
            Assert.IsTrue(motor.PlaceOnGround(standPos, resetCombat: false));
            combat.HurtMob(System.Array.IndexOf(combat.Mobs, bee), 1);

            int hpBefore = combat.PlayerHP;
            bool beeAttacked = false;
            float end = Time.time + 5.5f;
            while (Time.time < end)
            {
                motor.SubmitIntent(0, false, false, false);
                yield return new WaitForFixedUpdate();
                if (bee.state == BambooProbeCombatSession.MobState.Attack || bee.state == BambooProbeCombatSession.MobState.Recovery || combat.PlayerHP < hpBefore)
                {
                    beeAttacked = true;
                    break;
                }
            }
            Assert.IsTrue(beeAttacked, "Flying Bee froze when player stood underneath/engaged");

            // 2. Late melee (arena-203) and ranged/hybrid (arena-218) both attack cleanly.
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.XichNhamCocZoneId));
            yield return new WaitForFixedUpdate();
            var melee = combat.Mobs.First(m => m.view.Definition.id == "arena-203");
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(Mathf.Clamp(melee.home.x - 1.2f, melee.walkX.x + 0.2f, melee.walkX.y - 0.2f), melee.home.y), resetCombat: false));
            bool meleeHit = false;
            int hpMelee = combat.PlayerHP;
            end = Time.time + 4.5f;
            while (Time.time < end)
            {
                motor.SubmitIntent(0, false, false, false);
                yield return new WaitForFixedUpdate();
                if (melee.state == BambooProbeCombatSession.MobState.Attack || melee.state == BambooProbeCombatSession.MobState.Recovery || combat.PlayerHP < hpMelee)
                {
                    meleeHit = true;
                    break;
                }
            }
            Assert.IsTrue(meleeHit, "Strongman melee mob (arena-203) failed to attack at range");

            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.CoAnCamDiaZoneId));
            yield return new WaitForFixedUpdate();
            var elder = combat.Mobs.First(m => m.view.Definition.id == "arena-218");
            Assert.IsTrue(motor.PlaceOnGround(new Vector2(Mathf.Clamp(elder.home.x - 3.0f, elder.walkX.x + 0.2f, elder.walkX.y - 0.2f), elder.home.y), resetCombat: false));
            bool elderHit = false;
            int hpElder = combat.PlayerHP;
            end = Time.time + 4.5f;
            while (Time.time < end)
            {
                motor.SubmitIntent(0, false, false, false);
                yield return new WaitForFixedUpdate();
                if (elder.state == BambooProbeCombatSession.MobState.Attack || elder.state == BambooProbeCombatSession.MobState.Recovery || combat.PlayerHP < hpElder)
                {
                    elderHit = true;
                    break;
                }
            }
            Assert.IsTrue(elderHit, "Disciple ranged/hybrid mob (arena-218) failed to attack at range");
        }

        [UnityTest]
        public IEnumerator LinhBienEnforcesPerSpeciesCapOneToThree()
        {
            // 1. Truc Anh Lam: Lv4 Wolves (0), Lv8 Truc Giap Thu (1..3), Lv10 Bees (1..3), total <= 6.
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.TrucAnhLamZoneId));
            yield return null;
            int wolfLinh = combat.Mobs.Count(m => m.view.Definition.id == "arena-178" && m.IsLinhBien);
            int bambooLinh = combat.ActiveLinhBienCount("arena-131");
            int beeLinh = combat.ActiveLinhBienCount("arena-134");
            Assert.AreEqual(0, wolfLinh, "Lv4 species must never roll Linh Bien");
            Assert.That(bambooLinh, Is.InRange(1, 3), "Eligible species must spawn 1..3 Linh Bien");
            Assert.That(beeLinh, Is.InRange(1, 3), "Second eligible species must independently spawn 1..3 Linh Bien");
            Assert.LessOrEqual(combat.ActiveLinhBienCount(), 6);

            // 2. Co An Cam Dia: arena-218 starts with 1..3 Linh Bien, Boss has 0; respawning 40 mobs never exceeds 3.
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.CoAnCamDiaZoneId));
            yield return null;
            Assert.That(combat.ActiveLinhBienCount("arena-218"), Is.InRange(1, 3));
            Assert.AreEqual(0, combat.ActiveLinhBienCount("arena-141"));

            combat.AIEnabled = false;
            var targets = combat.Mobs.Where(m => !m.view.Definition.boss && m.hp > 0).Take(40).ToArray();
            foreach (var t in targets) combat.HurtMob(System.Array.IndexOf(combat.Mobs, t), t.hp);
            combat.Step(30f);
            Assert.That(combat.ActiveLinhBienCount("arena-218"), Is.InRange(1, 3), "Respawns must stay capped at <= 3 per species");
            Assert.AreEqual(0, combat.ActiveLinhBienCount("arena-141"));
        }

        [UnityTest]
        public IEnumerator PickupToastNoDuplicateAndStaleSameCategoryDoesNotSpam()
        {
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.SuongHoaZoneId));
            yield return new WaitForFixedUpdate();
            loot = motor.GetComponent<GroundLootSession>();
            ui.ClearToastQueue();

            var own = loot.SpawnDebugDrop(motor.Position, "pot_hp_1", 1);
            Assert.IsNotNull(own);
            float deadline = Time.time + 2f;
            while (!loot.IsDropLanded(own) && Time.time < deadline) yield return new WaitForFixedUpdate();

            ui.FocusDrop(own.DropId, explicitFocus: true);
            Assert.IsTrue(ui.TryHandleWorldInteractKey(), "Interact pickup should succeed");
            Assert.IsNull(loot.Container.GetByDropId(own.DropId), "Drop should be picked up");
            Assert.AreEqual(0, ui.QueuedToastCount, "Single pickup must produce 1 active toast with 0 duplicate queued entries");
            Assert.That(ui.ActiveToastText, Does.Contain("Hồi Nguyên Dịch"));

            // Second stale toast (>1s older) or Economy replacement must show only the newest, never chaining old fragments.
            yield return new WaitForSecondsRealtime(1.1f);
            ui.ShowToast(true, "Đã mua +1 Mạch Hương Bính", ToastCategory.Economy);
            ui.ShowToast(true, "Đã mua +1 Tụ Linh Dịch I", ToastCategory.Economy);
            Assert.AreEqual(1, ui.QueuedToastCount);
            Assert.AreEqual("Đã mua +1 Tụ Linh Dịch I", ui.PeekQueuedToastText(0));

            yield return new WaitForSecondsRealtime(1.1f);
            ui.ClearToastQueue();
            ui.ShowToast(true, "Thông báo A", ToastCategory.Loot);
            ui.ShowToast(true, "Nhặt +1 Nấm Sương", ToastCategory.Loot);
            yield return new WaitForSecondsRealtime(1.1f);
            ui.ShowToast(true, "Nhặt +1 Sương Lang Nha", ToastCategory.Loot);
            Assert.AreEqual(1, ui.QueuedToastCount);
            Assert.AreEqual("Nhặt +1 Sương Lang Nha", ui.PeekQueuedToastText(0));
            ui.ClearToastQueue();
        }

        [UnityTest]
        public IEnumerator NpcSpeechLongerHighlightedAndAutoScaled()
        {
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.VanKheZoneId));
            yield return null;
            string msg = "Gặp Bách Luyện cường hóa đồ tại Vân Khê Thôn để hoàn thành Q7.";
            ui.Speak(NpcId.LamBa, msg);
            yield return null;

            var overlay = ui.WorldHud;
            Assert.GreaterOrEqual(overlay.SpeechEndsAt - Time.unscaledTime, 8.0f, "NPC speech bubble must stay readable >= 8.5s");
            Assert.That(overlay.ActiveSpeechRichText, Does.Contain("<color="), "Important NPC/location/quest terms must be highlighted");
            Assert.That(overlay.ActiveSpeechRichText, Does.Contain("Bách Luyện"));
            Assert.That(overlay.ActiveSpeechRichText, Does.Contain("#9E3800"));
            Assert.That(overlay.ActiveSpeechRichText, Does.Contain("#0E4D7A"));
            Assert.That(overlay.ActiveSpeechRichText, Does.Contain("#145C27"));
            Assert.That(overlay.ActiveSpeechRichText, Does.Contain("#8F1D18"));
            Assert.That(overlay.ActiveSpeechRichText, Does.Not.Contain("#FFE07D").And.Not.Contain("#8BE4FF").And.Not.Contain("#A4F5B8"),
                "Light-parchment NPC speech bubbles must not use washed-out pastel highlights");

            var speechRt = overlay.GetComponentsInChildren<Transform>(false).First(t => t.name == "Speech").GetComponent<RectTransform>();
            var tmp = speechRt.GetComponentInChildren<TMPro.TMP_Text>(true);
            float shortHeight = speechRt.sizeDelta.y;
            Assert.IsFalse(tmp.isTextOverflowing, "Short NPC speech must fit inside bubble frame");

            string longMsg = "Ta là Lâm Bá ở Vân Khê Thôn. Hãy tới Thanh Trúc Viện luyện võ, rồi sang Trúc Ảnh Lâm săn quái Linh Biến, tiếp tục qua Bạch Vân Nhai và Xích Nham Cốc tìm đủ Mảnh Trấn Ấn để phong ấn Huyền Nham Cự Thú [Q12].";
            ui.WorldHud.ShowNpcSpeech((int)NpcId.LamBa, longMsg);
            yield return null;
            Assert.Greater(speechRt.sizeDelta.y, shortHeight, "Long NPC speech bubble height should grow to prevent text overflow");
            Assert.IsFalse(tmp.isTextOverflowing, "Long NPC speech must auto-fit without overflowing frame");
        }

        [UnityTest]
        public IEnumerator BowPrioritizesLowerElevationMobInRange()
        {
            economy.DevApplyPresetProfile(DevProfileId.BowLv20);
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.SuongHoaZoneId));
            yield return new WaitForFixedUpdate();
            combat.AIEnabled = false;
            for (int i = 0; i < combat.Mobs.Length; i++) combat.Mobs[i].hp = 0;

            var overhead = combat.Mobs[0];
            var ground = combat.Mobs[1];
            overhead.hp = overhead.stats.hp = 500;
            ground.hp = ground.stats.hp = 500;
            overhead.position = overhead.home = motor.Position + new Vector2(1.4f, 2.2f);
            ground.position = ground.home = motor.Position + new Vector2(2.8f, 0.0f);
            combat.SelectSkill(4);
            Assert.IsTrue(combat.TryGetNearestAutoMob(out int chosen, out _));
            Assert.AreEqual(1, chosen, "Bow skills must prioritize lower/same-Y mob in range over higher overhead mob");
        }

        [UnityTest]
        public IEnumerator AutoHuntLinhBienPriorityInterruptsAndTeleports()
        {
            economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.CoAnCamDiaZoneId));
            yield return new WaitForFixedUpdate();
            var input = motor.GetComponent<BambooProbeInput>();
            input.enabled = true;

            try
            {
                combat.AIEnabled = false;
                combat.SelectSlot(0);

                // Ensure Hunt popover exposes the HuntLinhBien toggle.
                ui.OpenUtility(UtilityPopoverKind.Hunt);
                yield return null;
                var toggleBtn = GameObject.Find("HuntLinhBien").GetComponent<UnityEngine.UI.Button>();
                Assert.IsFalse(input.HuntLinhBienPriority);
                toggleBtn.onClick.Invoke();
                yield return null;
                Assert.IsTrue(input.HuntLinhBienPriority);
                ui.CloseAllModals();

                var normal = combat.Mobs.First(m => m.hp > 0 && !m.IsLinhBien && !m.view.Definition.boss &&
                    combat.Mobs.Where(l => l.hp > 0 && l.IsLinhBien).All(l => Vector2.Distance(m.position, l.position) > 8f));
                Assert.IsTrue(motor.PlaceOnGround(new Vector2(normal.home.x - 0.5f, normal.home.y), resetCombat: false));
                input.StartHunt(null);
                input.TickHunt();
                yield return new WaitForFixedUpdate();
                float end = Time.time + 3f;
                while (Time.time < end && (combat.Focus < 0 || !combat.Mobs[combat.Focus].IsLinhBien))
                {
                    input.TickHunt();
                    yield return new WaitForFixedUpdate();
                }
                Assert.GreaterOrEqual(combat.Focus, 0, "Auto with HuntLinhBienPriority must select a target");
                var chosenLinh = combat.Mobs[combat.Focus];
                Assert.IsTrue(chosenLinh.IsLinhBien && chosenLinh.hp > 0,
                    "Auto with HuntLinhBienPriority must switch and teleport straight to alive Linh Bien");
                Assert.Less(Vector2.Distance(motor.Position, chosenLinh.position), 4f);
            }
            finally { input.HuntLinhBienPriority = false; input.StopHunt(); }
        }

        [UnityTest]
        public IEnumerator BuffedHpPotionInstantBurstFoodAndMenuSelfDefeatWork()
        {
            economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.TrucAnhLamZoneId));
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(economy.DevGrantItem("pot_hp_3", "2").ok);
            Assert.IsTrue(economy.DevGrantItem("food_3_linh_thao_phan", "1").ok);
            Assert.AreEqual(1.00f, economy.Catalog.Get("pot_hp_3").potionRestorePct, 0.001f);
            Assert.AreEqual(0.55f, economy.Catalog.Get("pot_hp_1").potionRestorePct, 0.001f);
            Assert.AreEqual(32, economy.Catalog.Get("food_3_linh_thao_phan").foodHpPerTick);

            combat.SetPlayerHpMpForProbe(Mathf.Max(1, combat.MaxHP / 10), combat.MaxMP / 2);
            int hpBefore = combat.PlayerHP;
            var res = economy.TryQuickHpPotion();
            Assert.IsTrue(res.ok, res.message);
            int expectedFirst = Mathf.Clamp(Mathf.FloorToInt(combat.MaxHP * 0.35f + 0.5f), 1, combat.MaxHP - 1);
            Assert.GreaterOrEqual(combat.PlayerHP - hpBefore, expectedFirst - 1, "Buffed HP potion must deliver 35% instant heal immediately");

            // Menu 1 -> MenuOption_8 triggers self-KO -> Death modal -> return safely to Van Khe Thon.
            ui.OpenUtility(UtilityPopoverKind.Menu);
            yield return null;
            var selfKoBtn = GameObject.Find("MenuOption_8");
            Assert.IsNotNull(selfKoBtn, "Menu 1 must include MenuOption_8 self-KO option");
            selfKoBtn.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
            Assert.AreEqual(0, combat.PlayerHP, "Self-KO option must defeat stuck player cleanly");
            Assert.AreEqual(ArenaModalKind.Death, ui.TopModal);
            ui.ReturnToSafeSpawnFromDeath();
            yield return null;
            Assert.AreEqual(ArenaMockZoneManager.VanKheZoneId, zones.CurrentZoneId);
            Assert.AreEqual(combat.MaxHP, combat.PlayerHP);
        }

        [UnityTest]
        public IEnumerator Q9Q10DebugSpawnBridgeOneWayAndRooftopCollidersWork()
        {
            // 1. Q9 and Q10 debug jump must land cleanly beside Hao Vu on arena ground (not trapped under bridge).
            foreach (string qid in new[] { "Q9", "Q10" })
            {
                quests.DevJumpBeforeQuest(qid);
                yield return new WaitForFixedUpdate();
                Assert.AreEqual(ArenaMockZoneManager.VanKheZoneId, zones.CurrentZoneId);
                Assert.IsTrue(motor.Grounded, $"{qid} DevJumpBeforeQuest must land grounded");
                Assert.Less(Mathf.Abs(motor.Position.y - 5.25f), 0.15f, $"{qid} must land at arena elevation (5.25), got {motor.Position}");
                Assert.IsTrue(economy.IsWithinNpcRange(NpcId.HaoVu), $"{qid} must spawn within interact range of HaoVu");
            }

            // 2. Jumping up from stream_bed underneath Van Khe bridge_deck passes upward through one-way deck and lands on top (y=6.00).
            Vector2 vkOrigin = zones.FindZone(ArenaMockZoneManager.VanKheZoneId).mapRoot.transform.position;
            var vkGeo = GameObject.Find("Geometry_mock_vankhe");
            Assert.IsNotNull(vkGeo);
            var bridgeDeck = vkGeo.transform.Find("bridge_deck")?.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(bridgeDeck);
            Assert.IsTrue(bridgeDeck.usedByEffector, "bridge_deck must use PlatformEffector2D one-way");
            Assert.IsTrue(motor.PlaceOnGround(vkOrigin + new Vector2(39.75f, 3.80f), resetCombat: true));
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(motor.Grounded && motor.Position.y - vkOrigin.y < 4.5f, "Must stand on stream_bed underneath bridge");
            for (int f = 0; f < 55; f++)
            {
                motor.SubmitIntent(0f, f == 0, f < 40, f == 40);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(motor.Grounded && Mathf.Abs((motor.Position.y - vkOrigin.y) - 6.0f) < 0.25f,
                $"Hold jump from stream_bed under bridge must land on bridge_deck (6.0), got {motor.Position}");

            // 3. Van Khe & Thanh Truc Vien roofs: removed colliders stay absent; stand underneath AND jump onto refined roof colliders.
            Assert.IsNull(vkGeo.transform.Find("Roof_VK_Warehouse_Awning"));
            Assert.IsNull(vkGeo.transform.Find("Roof_VK_ArenaGate"));
            Assert.IsNotNull(vkGeo.transform.Find("Roof_VK_Forge_Eave"));
            Assert.IsNotNull(vkGeo.transform.Find("Roof_VK_Forge_Top"));
            Assert.IsTrue(motor.PlaceOnGround(vkOrigin + new Vector2(9.0f, 6.80f), resetCombat: true)); // underneath Forge roof
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(motor.Grounded && Mathf.Abs((motor.Position.y - vkOrigin.y) - 6.75f) < 0.15f);
            for (int f = 0; f < 58; f++)
            {
                motor.SubmitIntent(0f, f == 0, f < 42, f == 42);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(motor.Grounded && (motor.Position.y - vkOrigin.y) > 8.4f,
                $"Hold jump under Forge roof must land on Roof_VK_Forge_Eave (~8.59), got {motor.Position}");

            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.ThanhTrucVienZoneId));
            yield return new WaitForFixedUpdate();
            Vector2 ttvOrigin = zones.FindZone(ArenaMockZoneManager.ThanhTrucVienZoneId).mapRoot.transform.position;
            var ttvGeo = GameObject.Find("Geometry_mock_thanhtrucvien");
            Assert.IsNotNull(ttvGeo);
            Assert.IsNull(ttvGeo.transform.Find("Roof_TTV_EastGate_Beam"));
            Assert.IsNull(ttvGeo.transform.Find("Roof_TTV_EastGate_Top"));
            Assert.IsNotNull(ttvGeo.transform.Find("Roof_TTV_ClassHall_Porch"));
            Assert.IsNotNull(ttvGeo.transform.Find("Roof_TTV_ClassHall_2FEaveL"));
            Assert.IsNotNull(ttvGeo.transform.Find("Roof_TTV_ClassHall_2FEaveR"));
            Assert.IsNotNull(ttvGeo.transform.Find("Roof_TTV_ClassHall_2FTop"));
            var ttvZone = zones.FindZone(ArenaMockZoneManager.ThanhTrucVienZoneId);
            var phongPos = ttvZone.npcPlacements.First(n => n.npcId == NpcId.PhongDu).position - ttvOrigin;
            var diepPos = ttvZone.npcPlacements.First(n => n.npcId == NpcId.DiepLam).position - ttvOrigin;
            Assert.AreEqual(9.354f, phongPos.y, 0.04f, "PhongDu must stand on ClassHall porch");
            Assert.AreEqual(9.354f, diepPos.y, 0.04f, "DiepLam must stand on ClassHall porch");

            // Jump from ClassHall porch (y=9.354) with single hold jump onto 1F eave (~12.09).
            Assert.IsTrue(motor.PlaceOnGround(ttvOrigin + new Vector2(52.0f, 9.42f), resetCombat: true));
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(motor.Grounded && Mathf.Abs((motor.Position.y - ttvOrigin.y) - 9.354f) < 0.15f);
            for (int f = 0; f < 58; f++)
            {
                motor.SubmitIntent(0f, f == 0, f < 42, f == 42);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(motor.Grounded && (motor.Position.y - ttvOrigin.y) > 11.8f,
                $"Single hold jump from ClassHall porch must land on Roof_TTV_ClassHall_1FEave (~12.09), got {motor.Position}");

            Assert.IsTrue(motor.PlaceOnGround(ttvOrigin + new Vector2(32.0f, 6.05f), resetCombat: true)); // underneath BasicHall roof (floor y=1440 -> +6.0)
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(motor.Grounded && Mathf.Abs((motor.Position.y - ttvOrigin.y) - 6.0f) < 0.15f);
            for (int f = 0; f < 74; f++)
            {
                bool pressed = f == 0 || f == 21;
                bool held = f < 12 || (f >= 21 && f < 44);
                bool released = f == 12 || f == 44;
                motor.SubmitIntent(0f, pressed, held, released);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(motor.Grounded && (motor.Position.y - ttvOrigin.y) > 8.85f,
                $"Double jump under BasicHall must land on Roof_TTV_BasicHall_Eave (~9.00), got {motor.Position}");
        }

        [UnityTest]
        public IEnumerator Q8UsesClassMentorForSwordAndBowAndToastHasDarkBacking()
        {
            var q8 = QuestCatalog.Get("Q8");
            Assert.AreEqual(QuestDefinition.ClassMentorNpcId, q8.giverNpcId);
            Assert.AreEqual(QuestDefinition.ClassMentorNpcId, q8.turnInNpcId);

            // Sword jumps to Q8 at PhongDu.
            economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
            quests.DevJumpBeforeQuest("Q8");
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(ArenaMockZoneManager.ThanhTrucVienZoneId, zones.CurrentZoneId);
            Assert.IsTrue(economy.IsWithinNpcRange(NpcId.PhongDu), "Sword Lv8 before Q8 must spawn beside PhongDu");
            Accept("Q8", NpcId.PhongDu);

            // Bow jumps to Q8 at DiepLam.
            economy.DevApplyPresetProfile(DevProfileId.BowLv20);
            quests.DevJumpBeforeQuest("Q8");
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(economy.IsWithinNpcRange(NpcId.DiepLam), "Bow Lv8 before Q8 must spawn beside DiepLam");
            Accept("Q8", NpcId.DiepLam);

            // Toast contrast backing must exist and use dark obsidian surface + complete rich highlights.
            ui.ClearToastQueue();
            ui.ShowToast(true, "Bách Luyện trao Mảnh Trấn Ấn tại Vân Khê Thôn [Q11].", ToastCategory.Quest);
            yield return null;
            var backing = GameObject.Find("ToastBacking")?.GetComponent<UnityEngine.UI.Image>();
            Assert.IsNotNull(backing, "ToastBacking must be created behind ToastBanner text");
            Assert.Less(backing.color.r, 0.25f);
            Assert.Greater(backing.color.a, 0.8f);
            var toastTmp = GameObject.Find("ToastBanner")?.GetComponentInChildren<TMPro.TMP_Text>(true);
            Assert.IsNotNull(toastTmp);
            Assert.That(toastTmp.text, Does.Contain("#FFE27A").And.Contain("#7EEB9E").And.Contain("#8CE2FF").And.Contain("#FF948A"),
                "ToastBanner must apply full dark-surface keyword highlights");
        }

        [UnityTest]
        public IEnumerator OfflineStartMenuValidationCreateSelectAndProfileNameWork()
        {
            OfflineProfileStore.BeginIsolatedTest();
            try
            {
                Assert.IsFalse(OfflineProfileStore.ValidateCredential("abc", "Tên tài khoản", out _));
                Assert.IsFalse(OfflineProfileStore.ValidateCredential("Abcd", "Tên tài khoản", out _));
                Assert.IsFalse(OfflineProfileStore.ValidateCredential("ab_12", "Tên tài khoản", out _));
                Assert.IsTrue(OfflineProfileStore.ValidateCredential("huyenlo1", "Tên tài khoản", out _));

                Assert.IsTrue(ui.OpenStartMenuOnBoot, "Game must default to Start Menu on boot");
                ui.OpenStartMenu(forceLanding: true);
                yield return null;
                Assert.IsTrue(ui.IsStartMenuOpen);
                ui.ShowToast(true, "Đã tới: Vân Khê Thôn");
                yield return null;
                Assert.IsNull(GameObject.Find("ToastBanner"), "ToastBanner must not pop over Start Menu");
                var bgImg = GameObject.Find("StartMenuBackdrop")?.GetComponent<UnityEngine.UI.Image>();
                Assert.IsNotNull(bgImg, "StartMenu must render full-screen StartMenuBackdrop");
                if (ui.Theme != null && ui.Theme.startMenuBackdrop != null)
                    Assert.AreEqual(ui.Theme.startMenuBackdrop, bgImg.sprite, "StartMenuBackdrop must use pixelated StartMenuBackdrop asset");
                var contBefore = ui.StartMenuWindow.transform.Find("LandingPane/LandingDock/ContinueBtn");
                Assert.IsNotNull(contBefore);
                Assert.IsFalse(contBefore.gameObject.activeInHierarchy);

                GameObject.Find("OpenRegisterBtn").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return null;
                Canvas.ForceUpdateCanvases();
                var passRt = GameObject.Find("PasswordField").GetComponent<RectTransform>();
                var btnsRt = GameObject.Find("AuthButtons").GetComponent<RectTransform>();
                Vector3[] passCorners = new Vector3[4];
                Vector3[] btnsCorners = new Vector3[4];
                passRt.GetWorldCorners(passCorners);
                btnsRt.GetWorldCorners(btnsCorners);
                Assert.GreaterOrEqual(passCorners[0].y - btnsCorners[1].y, 16f, "AuthButtons must keep clean breathing gap below PasswordField");

                var es = UnityEngine.EventSystems.EventSystem.current;
                Assert.AreEqual("UsernameField", es.currentSelectedGameObject?.name);
                ui.StartMenuWindow.StepKeyboardNavigation(tab: true, shift: false, enter: false, escape: false);
                Assert.AreEqual("PasswordField", es.currentSelectedGameObject?.name);
                ui.StartMenuWindow.StepKeyboardNavigation(tab: true, shift: false, enter: false, escape: false);
                Assert.AreEqual("AuthSubmitBtn", es.currentSelectedGameObject?.name);
                ui.StartMenuWindow.StepKeyboardNavigation(tab: true, shift: false, enter: false, escape: false);
                Assert.AreEqual("AuthBackBtn", es.currentSelectedGameObject?.name);
                ui.StartMenuWindow.StepKeyboardNavigation(tab: true, shift: true, enter: false, escape: false);
                Assert.AreEqual("AuthSubmitBtn", es.currentSelectedGameObject?.name);
                ui.StartMenuWindow.StepKeyboardNavigation(tab: true, shift: false, enter: false, escape: false);
                ui.StartMenuWindow.StepKeyboardNavigation(tab: true, shift: false, enter: false, escape: false);
                Assert.AreEqual("UsernameField", es.currentSelectedGameObject?.name);

                GameObject.Find("UsernameField").GetComponent<TMPro.TMP_InputField>().text = "testhuyen";
                GameObject.Find("PasswordField").GetComponent<TMPro.TMP_InputField>().text = "pass1234";
                GameObject.Find("AuthSubmitBtn").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return null;
                Assert.AreEqual(ArenaStartMenuWindow.ScreenMode.CreateCharacter, ui.StartMenuWindow.CurrentMode);
                Assert.AreEqual("CharacterNameField", es.currentSelectedGameObject?.name);
                ui.StartMenuWindow.StepKeyboardNavigation(tab: true, shift: false, enter: false, escape: false);
                Assert.AreEqual("Hair_0", es.currentSelectedGameObject?.name);
                ui.StartMenuWindow.StepKeyboardNavigation(tab: false, shift: false, enter: false, escape: false, arrows: Vector2.right);
                Assert.AreEqual("Hair_1", es.currentSelectedGameObject?.name);
                ui.StartMenuWindow.StepKeyboardNavigation(tab: true, shift: false, enter: false, escape: false);
                Assert.AreEqual("StartAdventureBtn", es.currentSelectedGameObject?.name);

                GameObject.Find("CharacterNameField").GetComponent<TMPro.TMP_InputField>().text = "Lục Vân";
                GameObject.Find("Hair_2").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return null;
                GameObject.Find("StartAdventureBtn").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return null;

                Assert.IsFalse(ui.IsStartMenuOpen);
                Assert.AreEqual("Lục Vân", ui.ActiveCharacterName);
                Assert.AreEqual(2, combat.GetComponent<BambooProbeVisual>().HeadIndex);

                ui.ToggleInventory(CharacterTab.Gear);
                yield return null;
                var profileNameText = GameObject.Find("SummaryCharName")?.GetComponent<TMPro.TMP_Text>();
                Assert.IsNotNull(profileNameText);
                Assert.AreEqual("Lục Vân", profileNameText.text);
                ui.CloseAllModals();

                // Reopen Start Menu -> Continue goes directly to SelectCharacter.
                ui.OpenStartMenu();
                yield return null;
                var contBtn = GameObject.Find("ContinueBtn");
                Assert.IsTrue(contBtn.activeInHierarchy);
                Assert.IsTrue(contBtn.GetComponentInChildren<TMPro.TMP_Text>().text.Contains("testhuyen"));
                contBtn.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return null;
                Assert.AreEqual(ArenaStartMenuWindow.ScreenMode.SelectCharacter, ui.StartMenuWindow.CurrentMode);
                Assert.IsNull(GameObject.Find("RemakeCharBtn"), "RemakeCharBtn must be removed so hairstyle stays locked");
                Assert.IsNull(GameObject.Find("SelectSwitchAccBtn"), "SelectSwitchAccBtn must be replaced by single Thoát button");
                var exitSelectBtn = GameObject.Find("SelectExitBtn")?.GetComponent<UnityEngine.UI.Button>();
                Assert.IsNotNull(exitSelectBtn, "SelectCharacter must expose SelectExitBtn ('Thoát')");
                Assert.AreEqual("EnterWorldBtn", es.currentSelectedGameObject?.name);
                ui.StartMenuWindow.StepKeyboardNavigation(tab: true, shift: false, enter: false, escape: false);
                Assert.AreEqual("SelectExitBtn", es.currentSelectedGameObject?.name);
                ui.StartMenuWindow.StepKeyboardNavigation(tab: false, shift: false, enter: true, escape: false);
                yield return null;
                Assert.AreEqual(ArenaStartMenuWindow.ScreenMode.Landing, ui.StartMenuWindow.CurrentMode);
                GameObject.Find("ContinueBtn").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return null;
                Assert.AreEqual(ArenaStartMenuWindow.ScreenMode.SelectCharacter, ui.StartMenuWindow.CurrentMode);
                ui.StartMenuWindow.StepKeyboardNavigation(tab: false, shift: false, enter: true, escape: false);
                yield return null;
                Assert.IsFalse(ui.IsStartMenuOpen);

                // In-game menu has "Về màn hình chính" that reopens Start Menu cleanly.
                ui.OpenUtility(UtilityPopoverKind.Menu);
                yield return null;
                var returnMenuBtn = GameObject.Find("MenuOption_9")?.GetComponent<UnityEngine.UI.Button>();
                Assert.IsNotNull(returnMenuBtn, "Menu must expose MenuOption_9 ('Về màn hình chính')");
                returnMenuBtn.onClick.Invoke();
                yield return null;
                Assert.IsTrue(ui.IsStartMenuOpen);
                ui.CompleteStartMenu("testhuyen", "Lục Vân", 2);
            }
            finally
            {
                OfflineProfileStore.EndIsolatedTest();
            }
        }

        [UnityTest]
        public IEnumerator AmbientAiPlayersOverheadAndInteractInspectWork()
        {
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.VanKheZoneId));
            yield return null;
            var ambient = ui.AmbientPlayers;
            Assert.IsNotNull(ambient);
            Assert.AreEqual(3, ambient.ActiveActors.Count);
            Assert.IsTrue(ambient.ActiveActors.All(a => a.rig != null && a.rig.gameObject.activeInHierarchy));
            foreach (var actor in ambient.ActiveActors)
            {
                Assert.Less(Vector3.Distance(actor.rig.transform.lossyScale, Vector3.one), 0.001f,
                    $"Remote actor {actor.displayName} must render at 1:1 world scale matching local player");
                Assert.AreEqual(PlayerVisualCore.SortingOrderWeaponBack, actor.rig.WeaponBackRenderer.sortingOrder);
                Assert.AreEqual(PlayerVisualCore.SortingOrderBody, actor.rig.BodyRenderer.sortingOrder);
                Assert.AreEqual(PlayerVisualCore.SortingOrderHead, actor.rig.HeadRenderer.sortingOrder);
                Assert.AreEqual(PlayerVisualCore.SortingOrderFront, actor.rig.FrontRenderer.sortingOrder);
            }

            // Switch to Thanh Truc Vien -> 3 different ambient AI actors.
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.ThanhTrucVienZoneId));
            yield return null;
            Assert.AreEqual(3, ambient.ActiveActors.Count);

            var targetAi = ambient.ActiveActors[0];
            float x0 = targetAi.position.x;
            for (int f = 0; f < 10; f++) yield return null;
            Assert.IsNull(GameObject.Find("LocalPlayerOverheadName"), "Local playing character must never show overhead name");

            // Focus & move near target AI -> top-center TargetFrame shows remote player HP/name (white), then interact opens menu ("Xem thông tin", "Đóng") -> opens Inspect modal.
            Assert.IsTrue(motor.PlaceOnGround(targetAi.position + Vector2.right * 0.8f, resetCombat: true));
            yield return new WaitForFixedUpdate();
            ui.FocusRemotePlayer(targetAi.actorId, explicitFocus: true);
            yield return null;
            yield return null;
            Assert.IsTrue(Mathf.Abs(targetAi.position.y - targetAi.footY) <= 0.16f, "Ambient AI must stay cleanly on flat lane after moving");
            var remoteHudLabel = GameObject.Find("RemotePlayersHud")?.GetComponentsInChildren<TMPro.TMP_Text>(true)
                .FirstOrDefault(t => t.gameObject.activeInHierarchy && t.text == targetAi.displayName);
            Assert.IsNotNull(remoteHudLabel);
            Assert.AreEqual(Color.white, remoteHudLabel.color, "Remote player overhead name must be white");
            var targetPanel = GameObject.Find("TargetFrame");
            Assert.IsNotNull(targetPanel);
            Assert.IsTrue(targetPanel.activeInHierarchy, "Focusing a remote player must show the top-center TargetFrame");
            StringAssert.Contains(targetAi.displayName, GameObject.Find("TargetName").GetComponent<TMPro.TMP_Text>().text);
            Assert.IsTrue(GameObject.Find("TargetHpBar").activeInHierarchy, "Remote player TargetFrame must show HP bar");

            Assert.IsTrue(ui.TryHandleWorldInteractKey());
            yield return null;
            Assert.AreEqual(ArenaModalKind.NpcDialogue, ui.TopModal);
            var inspectBtn = GameObject.Find("NpcAction_0").GetComponent<UnityEngine.UI.Button>();
            Assert.AreEqual("Xem thông tin", inspectBtn.GetComponentInChildren<TMPro.TMP_Text>().text);
            inspectBtn.onClick.Invoke();
            yield return null;
            Assert.AreEqual(ArenaModalKind.PlayerInspect, ui.TopModal);
            Assert.AreEqual(targetAi, ui.PlayerInspectWindow.InspectedActor);
            var inspectRoot = ui.PlayerInspectWindow.transform;
            for (int i = 0; i < 6; i++)
                Assert.IsNotNull(inspectRoot.Find($"InspectFrame/ProfileCardHost/GearPane/Equip33/{(i < 3 ? "Left3" : "Right3")}/EquipSlot_{i}"),
                    $"Inspect modal must reuse shared 6-slot card (missing EquipSlot_{i})");
            var inspName = inspectRoot.Find("InspectFrame/ProfileCardHost/GearPane/SummaryBox/SummaryCharName")?.GetComponent<TMPro.TMP_Text>();
            Assert.IsNotNull(inspName);
            Assert.AreEqual(targetAi.displayName, inspName.text);
            ui.CloseAllModals();
        }

        [UnityTest]
        public IEnumerator PracticeDuelSharedRigPrepFreeMoveDeathModalAndAutoExitWork()
        {
            quests.DevJumpBeforeQuest("Q9");
            economy.DevPrepareKitForQuest(9, 12, 1);
            Assert.IsTrue(quests.ExecuteNpcQuestOption(new QuestNpcMenuOption(QuestNpcMenuOptionKind.AcceptQuest, "Q9", "Nhận"), NpcId.HaoVu).ok);
            Assert.IsTrue(motor.PlaceOnGround(zones.FindZone(ArenaMockZoneManager.VanKheZoneId).npcPlacements.First(n => n.npcId == NpcId.HaoVu).position + Vector2.left * 0.6f));
            yield return new WaitForFixedUpdate();

            Assert.IsTrue(quests.StartPractice());
            yield return null;
            Assert.AreEqual(BambooProbeCombatSession.PracticePhase.Countdown, combat.Practice);
            Assert.AreEqual(10, combat.PracticeSeconds);
            Assert.IsFalse(combat.PracticeMovementLocked, "Player must move freely during 10s prep countdown");
            Assert.IsTrue(combat.PracticeCombatLocked);

            // Opponent must use shared PlayerActorRig (never raw monster body sprite) at 1:1 player scale.
            var rivalRig = combat.Mobs[0].view.ActorRig;
            Assert.IsNotNull(rivalRig);
            Assert.Less(Vector3.Distance(rivalRig.transform.lossyScale, Vector3.one), 0.001f);
            Assert.Greater(rivalRig.BodyRenderer.sortingOrder, rivalRig.WeaponBackRenderer.sortingOrder);
            Assert.IsNull(GameObject.Find("Rematch"), "Practice UI must not contain Đấu lại button");

            // Advance 10s prep -> Fighting; verify defeat enters standard kiệt sức Death modal.
            combat.Step(10.1f);
            Assert.AreEqual(BambooProbeCombatSession.PracticePhase.Fighting, combat.Practice);
            combat.SetPlayerHpMpForProbe(1, combat.MaxMP);
            float limit = Time.time + 15f;
            while (Time.time < limit && combat.Practice == BambooProbeCombatSession.PracticePhase.Fighting)
                yield return new WaitForFixedUpdate();
            Assert.AreEqual(BambooProbeCombatSession.PracticePhase.Lost, combat.Practice);
            Assert.AreEqual(0, combat.PlayerHP);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(ArenaModalKind.Death, ui.TopModal);

            // Exceeding 60s automatically exits Luận Võ Đài back to Vân Khê Thôn.
            combat.Step(60.2f);
            Assert.AreEqual(ArenaMockZoneManager.VanKheZoneId, zones.CurrentZoneId);
            Assert.IsFalse(combat.InPractice);
        }

        [UnityTest]
        public IEnumerator DeathModalSurvivesSettingsAndHudChartsAreCanvasIsolated()
        {
            economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.SuongHoaZoneId));
            yield return new WaitForFixedUpdate();

            var lootRangeGo = ui.HudView.transform.Find("AutoLootRange")?.gameObject;
            var localMapGo = ui.HudView.transform.Find("LocalMapFrame/LocalMap")?.gameObject;
            Assert.IsNotNull(lootRangeGo);
            Assert.IsNotNull(localMapGo);
            Assert.IsNotNull(lootRangeGo.GetComponent<Canvas>(), "AutoLootRange must have isolated nested Canvas");
            Assert.IsNull(lootRangeGo.GetComponent<UnityEngine.UI.GraphicRaycaster>(), "AutoLootRange must not attach GraphicRaycaster");
            Assert.IsNotNull(localMapGo.GetComponent<Canvas>(), "LocalMap must have isolated nested Canvas");

            combat.AIEnabled = false;
            combat.SetPlayerHpMpForProbe(0, 0);
            yield return new WaitForSeconds(0.55f);
            Assert.AreEqual(ArenaModalKind.Death, ui.TopModal);

            ui.OpenUtility(UtilityPopoverKind.Settings);
            yield return null;
            Assert.AreEqual(ArenaModalKind.UtilityPopover, ui.TopModal);

            ui.CloseTopModal();
            yield return null;
            Assert.AreEqual(ArenaModalKind.Death, ui.TopModal, "Closing Settings while dead must return to Death modal");
            Assert.IsTrue(ui.DeathWindow != null && ui.DeathWindow.gameObject.activeSelf);
            var safeBtn = ui.DeathWindow.GetComponentsInChildren<UnityEngine.UI.Button>(true).First(b => b.name == "DeathAction_1");
            Assert.IsTrue(safeBtn.interactable && safeBtn.gameObject.activeInHierarchy);

            ui.OpenUtility(UtilityPopoverKind.Settings);
            yield return null;
            Assert.IsTrue(ui.HandleEscapeAll());
            yield return null;
            Assert.AreEqual(ArenaModalKind.Death, ui.TopModal, "Esc while in Settings dead must restore Death modal, never strand at None");

            safeBtn.onClick.Invoke();
            yield return null;
            Assert.Greater(combat.PlayerHP, 0);
            Assert.AreEqual(ArenaModalKind.None, ui.TopModal);
        }

        [UnityTest]
        public IEnumerator AutoHuntSkipsLinhBienWhenToggleOffEvenOnOneSpeciesMap()
        {
            economy.DevApplyPresetProfile(DevProfileId.SwordLv20);
            Assert.IsTrue(zones.SwitchZone(ArenaMockZoneManager.CoAnCamDiaZoneId));
            yield return new WaitForFixedUpdate();
            var input = motor.GetComponent<BambooProbeInput>();
            input.enabled = true;

            try
            {
                combat.AIEnabled = false;
                combat.SelectSlot(0);
                input.HuntLinhBienPriority = false;

                var linhMobs = combat.Mobs.Where(m => m.hp > 0 && m.IsLinhBien).ToArray();
                Assert.IsTrue(linhMobs.Length >= 1, "1-species CoAnCamDia must have active Linh Bien");

                // 1-species Hunt popover still exposes HuntLinhBien toggle distinctly without duplicate "Tất cả".
                ui.OpenUtility(UtilityPopoverKind.Hunt);
                yield return null;
                var menuRows = ui.GetComponentsInChildren<TMPro.TMP_Text>(true).Select(t => t.text).ToArray();
                Assert.IsFalse(menuRows.Any(t => t.StartsWith("Tất cả")), "1-species map should not duplicate Tất cả option");
                Assert.IsNotNull(GameObject.Find("HuntLinhBien"));
                ui.CloseAllModals();

                // Even standing right next to a Linh Bien with HuntLinhBienPriority=false, Auto must skip it.
                Assert.IsTrue(motor.PlaceOnGround(new Vector2(linhMobs[0].home.x - 0.5f, linhMobs[0].home.y), resetCombat: false));
                int[] linhInitialHp = linhMobs.Select(m => m.hp).ToArray();
                input.StartHunt(null);
                for (int tick = 0; tick < 18; tick++)
                {
                    input.TickHunt();
                    yield return new WaitForFixedUpdate();
                    if (combat.Focus >= 0)
                        Assert.IsFalse(combat.Mobs[combat.Focus].IsLinhBien, "Auto with Linh Bien toggle OFF must never focus Linh Bien");
                }
                for (int i = 0; i < linhMobs.Length; i++)
                    Assert.AreEqual(linhInitialHp[i], linhMobs[i].hp, "Linh Bien must take 0 damage while toggle is OFF");

                // Kill all normal mobs so only Linh Bien remain alive: Auto OFF must wait, never attack Linh Bien.
                for (int i = 0; i < combat.Mobs.Length; i++)
                {
                    var m = combat.Mobs[i];
                    if (m.hp > 0 && !m.IsLinhBien && m.view?.Definition != null && !m.view.Definition.boss && !m.view.Definition.dummy)
                        combat.HurtMob(i, m.hp);
                }
                combat.ClearFocus();
                for (int tick = 0; tick < 8; tick++)
                {
                    input.TickHunt();
                    yield return new WaitForFixedUpdate();
                    Assert.IsTrue(combat.Focus < 0 || !combat.Mobs[combat.Focus].IsLinhBien);
                }

                // Toggling ON switches immediately onto Linh Bien.
                input.HuntLinhBienPriority = true;
                float deadline = Time.time + 3f;
                while (Time.time < deadline && (combat.Focus < 0 || !combat.Mobs[combat.Focus].IsLinhBien))
                {
                    input.TickHunt();
                    yield return new WaitForFixedUpdate();
                }
                Assert.IsTrue(combat.Focus >= 0 && combat.Mobs[combat.Focus].IsLinhBien,
                    "Turning HuntLinhBienPriority ON must prioritize and jump to Linh Bien");
            }
            finally
            {
                input.HuntLinhBienPriority = false;
                input.StopHunt();
            }
        }
    }
}
#endif
