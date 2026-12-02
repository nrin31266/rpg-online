using System;
using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Presentation;
using UnityEngine;

namespace HuyenLo.Probes.Economy
{
    [DefaultExecutionOrder(-45)]
    public sealed class ArenaEconomySession : MonoBehaviour
    {
        public const int BagCapacity = 60;
        public const int StorageCapacity = 40;
        public const float PotionCooldownSeconds = 8f;
        // Note: docs/01-design/items-and-economy.md specifies 0.5s Food ticks; deferred to catalog/test sync wave.
        public const float FoodTickIntervalSeconds = 1.0f;
        public const float NpcInteractRange = 2.0f;

        [SerializeField] private ArenaItemCatalog catalog;
        [SerializeField] private long startingGold = 15000;

        private readonly Dictionary<EquipmentSlot, ItemInstance> equipped = new Dictionary<EquipmentSlot, ItemInstance>();
        private long nextInstanceId = 1;
        private Func<float> rngRoll = () => UnityEngine.Random.Range(0f, 100f);

        private BambooProbeCombatSession combat;
        private BambooProbeVisual visual;
        private BambooProbeMotor motor;
        private BambooProbeArena arena;
        private ArenaAudioPresenter audioPresenter;

        public ArenaItemCatalog Catalog => catalog;
        public InventoryContainer Bag { get; private set; }
        public InventoryContainer Storage { get; private set; }
        public IReadOnlyDictionary<EquipmentSlot, ItemInstance> Equipped => equipped;
        public long Gold { get; private set; }
        public int CurrentExp { get; private set; }
        public bool Lv5ResetApplied { get; private set; }
        public CharacterAttributes Attributes;
        public EvaluatedCharacterStats CurrentStats { get; private set; }
        public string LastNotice { get; private set; } = "";

        public string ActiveFoodTemplateId { get; private set; }
        public float FoodRemainingSeconds { get; private set; }
        private float foodNextTickAt;
        private float hpPotionReadyAt = -100f;
        private float mpPotionReadyAt = -100f;

        public event Action OnStateChanged;
        public event Action<string, int> OnItemGained;
        public event Action<string> OnItemEquipped;
        public event Action OnMpPotionUsed;

        public float HpPotionCooldownRemaining => combat != null ? Mathf.Max(0f, hpPotionReadyAt - combat.Clock) : 0f;
        public float MpPotionCooldownRemaining => combat != null ? Mathf.Max(0f, mpPotionReadyAt - combat.Clock) : 0f;
        public int ExpToNextLevel => ProgressionCurve.ExpRequiredForNextLevel(combat != null ? combat.PlayerLevel : 1);
        public int TotalAttributePoints => combat != null ? Mathf.Max(0, 5 * (combat.PlayerLevel - 1)) : 0;
        public int UnspentAttributePoints => Mathf.Max(0, TotalAttributePoints - Attributes.Spent);

        public void SetRngRollForTests(Func<float> rollPercentZeroToHundred)
        {
            rngRoll = rollPercentZeroToHundred ?? (() => UnityEngine.Random.Range(0f, 100f));
        }

        public void InitializeForTests(ArenaItemCatalog overrideCatalog)
        {
            if (overrideCatalog != null) catalog = overrideCatalog;
            EnsureInitialized();
        }

        private void Awake()
        {
            combat = GetComponent<BambooProbeCombatSession>();
            visual = GetComponent<BambooProbeVisual>();
            motor = GetComponent<BambooProbeMotor>();
            arena = GetComponent<BambooProbeArena>();
            audioPresenter = GetComponent<ArenaAudioPresenter>() ?? FindAnyObjectByType<ArenaAudioPresenter>();
            EnsureInitialized();
        }

        private void Start()
        {
            EnsureInitialized();
            if (Bag.UsedSlots == 0 && equipped.Count == 0 && Attributes.Spent == 0)
                ApplyDefaultDevStarterKit();
            RecalculateAndSync(refillToMax: true);
        }

        private void EnsureInitialized()
        {
            if (Bag == null)
            {
                Bag = new InventoryContainer(BagCapacity, () => nextInstanceId++);
                Gold = Math.Max(0, startingGold);
            }
            if (Storage == null) Storage = new InventoryContainer(StorageCapacity, () => nextInstanceId++);
            if (catalog != null) catalog.RebuildIndex();
        }

        private void FixedUpdate()
        {
            if (combat == null || !combat.CombatEnabled) return;
            if (combat.PlayerHP <= 0)
            {
                if (!string.IsNullOrEmpty(ActiveFoodTemplateId))
                {
                    ActiveFoodTemplateId = null;
                    FoodRemainingSeconds = 0f;
                    NotifyChanged();
                }
                return;
            }
            if (!string.IsNullOrEmpty(ActiveFoodTemplateId) && FoodRemainingSeconds > 0f)
            {
                float dt = Time.fixedDeltaTime;
                FoodRemainingSeconds = Mathf.Max(0f, FoodRemainingSeconds - dt);
                if (combat.Clock + 0.0001f >= foodNextTickAt)
                {
                    foodNextTickAt += FoodTickIntervalSeconds;
                    var def = catalog != null ? catalog.Get(ActiveFoodTemplateId) : null;
                    if (def != null)
                    {
                        int hpGain = def.foodHpPerTick;
                        int mpGain = def.foodMpPerTick;
                        combat.HealPlayer(hpGain, mpGain);
                    }
                }
                if (FoodRemainingSeconds <= 0f)
                {
                    ActiveFoodTemplateId = null;
                    NotifyChanged();
                }
            }
        }

        public void RecalculateAndSync(bool refillToMax = false)
        {
            EnsureInitialized();
            if (combat == null) return;
            ClampAttributesToLevel();
            CurrentStats = EquipmentStatEvaluator.EvaluateCharacter(
                combat.PlayerLevel,
                combat.PlayerClass,
                combat.ClassChosenLevel,
                Attributes,
                equipped,
                catalog);
            combat.ApplyEvaluatedStats(CurrentStats, refillToMax);
            bool hasWeapon = equipped.TryGetValue(EquipmentSlot.Weapon, out var wpn) && wpn != null;
            combat.HasEquippedWeapon = hasWeapon;
            if (visual != null) visual.HasWeapon = hasWeapon;

            if (motor != null)
                motor.EquipmentMoveSpeedMultiplier = CurrentStats.moveSpeedMultiplier;

            if (visual != null)
            {
                string outfitId = "vo-phuc";
                if (equipped.TryGetValue(EquipmentSlot.Armor, out var armor) && armor != null)
                {
                    var def = catalog != null ? catalog.Get(armor.templateId) : null;
                    if (def != null && !string.IsNullOrEmpty(def.armorVisualId))
                        outfitId = def.armorVisualId;
                }
                visual.SetOutfitById(outfitId);
            }
            NotifyChanged();
        }

        private void ClampAttributesToLevel()
        {
            int cap = TotalAttributePoints;
            if (Attributes.Spent <= cap) return;
            // Reset cleanly if level was lowered in DEV below currently spent points.
            Attributes = default;
        }

        public ItemInstance GetEquipped(EquipmentSlot slot) => equipped.TryGetValue(slot, out var inst) ? inst : null;

        public bool IsEquippedInstance(long instanceId)
        {
            foreach (var kv in equipped)
                if (kv.Value != null && kv.Value.instanceId == instanceId) return true;
            return false;
        }

        public bool TryGetItemAndDef(long instanceId, out ItemInstance inst, out ItemDefinition def, out bool isEquipped, out EquipmentSlot slot)
        {
            slot = default;
            isEquipped = false;
            def = null;
            inst = Bag.FindByInstanceId(instanceId);
            if (inst != null)
            {
                def = catalog != null ? catalog.Get(inst.templateId) : null;
                return def != null;
            }
            foreach (var kv in equipped)
            {
                if (kv.Value != null && kv.Value.instanceId == instanceId)
                {
                    inst = kv.Value;
                    isEquipped = true;
                    slot = kv.Key;
                    def = catalog != null ? catalog.Get(inst.templateId) : null;
                    return def != null;
                }
            }
            return false;
        }

        public bool CanEquip(ItemInstance inst, ItemDefinition def, out string reason)
        {
            if (inst == null || def == null) { reason = "Chưa chọn trang bị"; return false; }
            if (!def.IsEquipment) { reason = "Vật phẩm này không thể mặc"; return false; }
            if (combat != null && combat.PlayerLevel < def.requiredLevel)
            { reason = $"Cần cấp {def.requiredLevel} (hiện Lv.{combat.PlayerLevel})"; return false; }
            if (def.equipSlot == EquipmentSlot.Weapon && combat != null && !EnhancementRules.MatchesClass(def.classGate, combat.PlayerClass))
            {
                reason = def.classGate switch
                {
                    WeaponClassGate.Novice => "Chỉ dành cho Tân Lữ",
                    WeaponClassGate.Sword => "Chỉ dành cho phái Kiếm",
                    WeaponClassGate.Bow => "Chỉ dành cho phái Cung",
                    _ => "Không đúng phái"
                };
                return false;
            }
            reason = "";
            return true;
        }

        public ActionResult TryEquip(long instanceId)
        {
            EnsureInitialized();
            int bagSlot = Bag.FindSlotByInstanceId(instanceId);
            if (bagSlot < 0) return Fail("Không tìm thấy món trong hành trang");
            var inst = Bag.GetSlot(bagSlot);
            var def = catalog.Get(inst.templateId);
            if (!CanEquip(inst, def, out string reason)) return Fail(reason);

            if (!Bag.TryRemoveFromSlot(bagSlot, 1, out var removed))
                return Fail("Không thể lấy trang bị từ hành trang");

            var slot = def.equipSlot;
            if (equipped.TryGetValue(slot, out var previous) && previous != null)
            {
                // Atomic swap back into bag (uses the slot just freed by removing `inst`).
                Bag.TryAddExistingUnique(previous);
            }
            removed.binding = removed.binding == ItemBinding.TutorialStarter ? ItemBinding.None : removed.binding;
            equipped[slot] = removed;
            RecalculateAndSync(refillToMax: false);
            OnItemEquipped?.Invoke(removed.templateId);
            return Ok($"Đã mặc {def.displayName}");
        }

        public ActionResult TryUnequip(EquipmentSlot slot)
        {
            EnsureInitialized();
            if (!equipped.TryGetValue(slot, out var current) || current == null)
                return Fail("Ô trang bị đang trống");
            if (Bag.EmptySlots < 1)
                return Fail($"Hành trang đầy ({Bag.UsedSlots}/{Bag.Capacity}), cần 1 ô trống để tháo");

            equipped.Remove(slot);
            Bag.TryAddExistingUnique(current);
            var def = catalog.Get(current.templateId);
            RecalculateAndSync(refillToMax: false);
            return Ok($"Đã tháo {def?.displayName ?? current.templateId}");
        }

        public ActionResult TrySwitchClass(int newClass)
        {
            EnsureInitialized();
            if (newClass < 0 || newClass > 2) return Fail("Phái không hợp lệ");
            if (combat == null) return Fail("Thiếu CombatSession");
            if (combat.PlayerClass == newClass) return Ok("Đang ở phái này");

            if (equipped.TryGetValue(EquipmentSlot.Weapon, out var weapon) && weapon != null)
            {
                var def = catalog.Get(weapon.templateId);
                if (def != null && !EnhancementRules.MatchesClass(def.classGate, newClass))
                {
                    if (Bag.EmptySlots < 1)
                        return Fail($"Hành trang đầy ({Bag.UsedSlots}/{Bag.Capacity}), cần 1 ô trống để tháo {def.displayName} trước khi đổi phái");
                    equipped.Remove(EquipmentSlot.Weapon);
                    Bag.TryAddExistingUnique(weapon);
                }
            }

            bool wasNovice = combat.PlayerClass == 0;
            combat.ApplyClassFromEconomy(newClass);
            if (wasNovice && newClass != 0 && combat.PlayerLevel >= 5 && !Lv5ResetApplied)
            {
                var progState = new ProgressionState
                {
                    Level = combat.PlayerLevel,
                    CurrentExp = CurrentExp,
                    Str = Attributes.str,
                    Vit = Attributes.vit,
                    Int = Attributes.intel,
                    Agi = Attributes.agi,
                    UnspentPoints = UnspentAttributePoints,
                    Lv5ResetApplied = Lv5ResetApplied
                };
                if (ProgressionCurve.TryApplyLv5ClassReset(ref progState))
                {
                    Attributes = default;
                    Lv5ResetApplied = true;
                }
            }
            RecalculateAndSync(refillToMax: false);
            string className = newClass == 0 ? "Tân Lữ" : newClass == 1 ? "Kiếm" : "Cung";
            return Ok($"Đã chuyển sang phái {className}");
        }

        public ActionResult TryBuy(NpcId npc, string templateId, int quantity, bool checkRange = true)
        {
            EnsureInitialized();
            if (checkRange && !IsWithinNpcRange(npc)) return Fail("Hãy đứng gần NPC (≤ 2u) để giao dịch");
            if (combat != null && combat.PlayerHP <= 0) return Fail("Đang gục, không thể mua hàng");
            var def = catalog != null ? catalog.Get(templateId) : null;
            if (!ShopRules.CanBuy(npc, def, combat != null ? combat.PlayerClass : 0, out string reason))
                return Fail(reason);
            if (quantity <= 0) return Fail("Số lượng mua phải là số nguyên dương");

            long totalPrice;
            try
            {
                checked { totalPrice = (long)def.buyPrice * quantity; }
            }
            catch (OverflowException)
            {
                return Fail("Tổng giá trị vượt giới hạn cho phép");
            }
            if (Gold < totalPrice)
                return Fail($"Không đủ Vàng (cần {totalPrice:N0}, hiện có {Gold:N0})");

            ItemRarity buyRarity = def.IsEquipment ? ItemRarity.Common : def.defaultRarity;
            var sim = Bag.SimulateAdd(def, quantity, buyRarity);
            if (!sim.ok) return Fail(sim.reason);

            Gold -= totalPrice;
            Bag.TryAdd(def, quantity, out _, buyRarity);
            NotifyChanged();
            OnItemGained?.Invoke(def.id, quantity);
            return Ok($"Đã mua {quantity}× {def.displayName} (−{totalPrice:N0} Vàng)");
        }

        public ActionResult TrySell(NpcId npc, long instanceId, int quantity, bool checkRange = true)
        {
            EnsureInitialized();
            if (checkRange && !IsWithinNpcRange(npc)) return Fail("Hãy đứng gần NPC (≤ 2u) để bán");
            if (combat != null && combat.PlayerHP <= 0) return Fail("Đang gục, không thể bán hàng");

            if (!TryGetItemAndDef(instanceId, out var inst, out var def, out bool isEq, out _))
                return Fail("Không tìm thấy vật phẩm");

            if (!ShopRules.CanSell(npc, inst, def, isEq, out string reason))
                return Fail(reason);

            if (quantity <= 0 || quantity > inst.quantity)
                return Fail($"Số lượng bán không hợp lệ (1..{inst.quantity})");

            int unitSell = EquipmentStatEvaluator.ComputeSellPrice(def, inst.rarity);
            long totalGain;
            try
            {
                checked { totalGain = (long)unitSell * quantity; }
            }
            catch (OverflowException)
            {
                return Fail("Giá trị bán vượt giới hạn cho phép");
            }

            if (!Bag.TryRemoveByInstanceId(instanceId, quantity, out _))
                return Fail("Không thể trừ vật phẩm khỏi túi");

            checked { Gold += totalGain; }
            NotifyChanged();
            return Ok($"Đã bán {quantity}× {def.displayName} (+{totalGain:N0} Vàng)");
        }

        public ActionResult TryEnhance(long instanceId, bool checkRange = true)
        {
            EnsureInitialized();
            if (checkRange && !IsWithinNpcRange(NpcId.BachLuyen))
                return Fail("Hãy đứng gần Bách Luyện (≤ 2u) để cường hóa");
            if (combat != null && combat.PlayerHP <= 0)
                return Fail("Đang gục, không thể cường hóa");

            var inst = Bag.FindByInstanceId(instanceId);
            if (inst == null)
                return Fail(IsEquippedInstance(instanceId) ? "Hãy tháo trang bị vào hành trang trước khi cường hóa" : "Không tìm thấy trang bị trong túi");

            var def = catalog != null ? catalog.Get(inst.templateId) : null;
            if (!EnhancementRules.TryGetNextStepCost(def, inst.enhanceLevel, out var cost, out string reason))
                return Fail(reason);

            if (Gold < cost.goldCost)
                return Fail($"Thiếu Vàng (cần {cost.goldCost:N0}, có {Gold:N0})");
            int ownedStones = Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId);
            if (ownedStones < cost.stoneCost)
                return Fail($"Thiếu Huyền Tinh Thạch (cần {cost.stoneCost}, có {ownedStones})");

            Gold -= cost.goldCost;
            Bag.TryRemoveTemplateQuantity(EnhancementRules.EnhanceStoneTemplateId, cost.stoneCost);

            float roll = rngRoll();
            bool succeeded = roll < cost.successRatePct;
            if (succeeded)
            {
                inst.enhanceLevel = cost.targetLevel;
                NotifyChanged();
                string tinhHoaMsg = cost.targetLevel == 4 ? " · Mở Tinh Hoa I!" : cost.targetLevel == 8 ? " · Mở Tinh Hoa II!" : "";
                return Ok($"Cường hóa thành công: {def.displayName} +{inst.enhanceLevel}{tinhHoaMsg}");
            }
            else
            {
                NotifyChanged();
                return Fail($"Cường hóa thất bại — giữ nguyên +{inst.enhanceLevel}, đã tiêu {cost.goldCost:N0} Vàng và {cost.stoneCost} Huyền Tinh Thạch");
            }
        }

        public ActionResult TryTransferEnhancement(long sourceInstanceId, long targetInstanceId, bool checkRange = true)
        {
            EnsureInitialized();
            if (checkRange && !IsWithinNpcRange(NpcId.BachLuyen))
                return Fail("Hãy đứng gần Bách Luyện (≤ 2u) để chuyển giao");
            if (combat != null && combat.PlayerHP <= 0)
                return Fail("Đang gục, không thể chuyển giao");

            var src = Bag.FindByInstanceId(sourceInstanceId);
            var dst = Bag.FindByInstanceId(targetInstanceId);
            if (src == null || dst == null)
                return Fail("Cả trang bị nguồn và đích đều phải nằm trong hành trang");

            var srcDef = catalog.Get(src.templateId);
            var dstDef = catalog.Get(dst.templateId);
            int lv = combat != null ? combat.PlayerLevel : 1;
            int cls = combat != null ? combat.PlayerClass : 0;

            if (!EnhancementRules.ValidateTransfer(src, srcDef, dst, dstDef, lv, cls,
                    out int goldCost, out int stoneCost, out int nextLevel, out string reason))
                return Fail(reason);

            if (Gold < goldCost)
                return Fail($"Thiếu Vàng (cần {goldCost:N0}, có {Gold:N0})");
            int ownedStones = Bag.CountTemplate(EnhancementRules.EnhanceStoneTemplateId);
            if (ownedStones < stoneCost)
                return Fail($"Thiếu Huyền Tinh Thạch (cần {stoneCost}, có {ownedStones})");

            Gold -= goldCost;
            if (stoneCost > 0)
                Bag.TryRemoveTemplateQuantity(EnhancementRules.EnhanceStoneTemplateId, stoneCost);
            Bag.TryRemoveByInstanceId(sourceInstanceId, 1, out _);
            dst.enhanceLevel = nextLevel;
            NotifyChanged();
            return Ok($"Chuyển giao thành công: {dstDef.displayName} lên +{dst.enhanceLevel} (đã tiêu {srcDef.displayName})");
        }

        public ActionResult TryDepositToStorage(long bagInstanceId, int quantity, bool checkRange = true)
        {
            EnsureInitialized();
            if (checkRange && !IsWithinNpcRange(NpcId.MocAn))
                return Fail("Hãy đứng gần Mộc An (≤ 2u) để mở kho");
            var inst = Bag.FindByInstanceId(bagInstanceId);
            if (inst == null) return Fail("Không tìm thấy món trong hành trang");
            var def = catalog.Get(inst.templateId);
            if (def == null) return Fail("Thiếu định nghĩa vật phẩm");
            if (!def.canStoreInStorage || inst.binding == ItemBinding.QuestBound)
                return Fail("Vật phẩm nhiệm vụ không thể gửi vào kho");
            if (quantity <= 0 || quantity > inst.quantity)
                return Fail($"Số lượng gửi không hợp lệ (1..{inst.quantity})");

            var sim = Storage.SimulateAdd(def, quantity, inst.rarity, inst.enhanceLevel, inst.binding);
            if (!sim.ok) return Fail($"Kho Mộc An đã đầy ({Storage.UsedSlots}/{Storage.Capacity})");

            if (!def.stackable)
            {
                Bag.TryRemoveByInstanceId(bagInstanceId, 1, out var removed);
                Storage.TryAddExistingUnique(removed);
            }
            else
            {
                Bag.TryRemoveByInstanceId(bagInstanceId, quantity, out _);
                Storage.TryAdd(def, quantity, out _, inst.rarity, inst.enhanceLevel, inst.binding);
            }
            NotifyChanged();
            return Ok($"Đã gửi {quantity}× {def.displayName} vào kho");
        }

        public ActionResult TryWithdrawFromStorage(long storageInstanceId, int quantity, bool checkRange = true)
        {
            EnsureInitialized();
            if (checkRange && !IsWithinNpcRange(NpcId.MocAn))
                return Fail("Hãy đứng gần Mộc An (≤ 2u) để lấy đồ");
            var inst = Storage.FindByInstanceId(storageInstanceId);
            if (inst == null) return Fail("Không tìm thấy món trong kho");
            var def = catalog.Get(inst.templateId);
            if (def == null) return Fail("Thiếu định nghĩa vật phẩm");
            if (quantity <= 0 || quantity > inst.quantity)
                return Fail($"Số lượng lấy không hợp lệ (1..{inst.quantity})");

            var sim = Bag.SimulateAdd(def, quantity, inst.rarity, inst.enhanceLevel, inst.binding);
            if (!sim.ok) return Fail(sim.reason);

            if (!def.stackable)
            {
                Storage.TryRemoveByInstanceId(storageInstanceId, 1, out var removed);
                Bag.TryAddExistingUnique(removed);
            }
            else
            {
                Storage.TryRemoveByInstanceId(storageInstanceId, quantity, out _);
                Bag.TryAdd(def, quantity, out _, inst.rarity, inst.enhanceLevel, inst.binding);
            }
            NotifyChanged();
            return Ok($"Đã lấy {quantity}× {def.displayName} về hành trang");
        }

        public ActionResult TryRestAtMocAn(bool checkRange = true)
        {
            EnsureInitialized();
            if (checkRange && !IsWithinNpcRange(NpcId.MocAn))
                return Fail("Hãy đứng gần Mộc An (≤ 2u) để nghỉ ngơi");
            if (combat == null) return Fail("Thiếu CombatSession");
            if (combat.PlayerHP <= 0) return Fail("Đang gục — dùng Hồi Sinh Phù hoặc F5");
            combat.HealPlayer(combat.MaxHP, combat.MaxMP);
            NotifyChanged();
            return Ok("Nghỉ ngơi tại Mộc An: đã hồi đầy HP và MP");
        }

        public int CountItem(string templateId)
        {
            EnsureInitialized();
            return Bag != null ? Bag.CountTemplate(templateId) : 0;
        }

        public ActionResult TryReviveWithScroll()
        {
            EnsureInitialized();
            if (Bag != null)
            {
                for (int i = 0; i < Bag.Capacity; i++)
                {
                    var item = Bag.GetSlot(i);
                    if (item != null && item.templateId == "util_hoi_sinh_phu" && item.quantity > 0)
                        return TryUseItem(item.instanceId);
                }
            }
            return Fail("Cần Hồi Sinh Phù để hồi sinh tại chỗ");
        }

        public ActionResult TryUseItem(long bagInstanceId)
        {
            EnsureInitialized();
            var inst = Bag.FindByInstanceId(bagInstanceId);
            if (inst == null) return Fail("Không tìm thấy vật phẩm trong túi");
            var def = catalog.Get(inst.templateId);
            if (def == null) return Fail("Thiếu định nghĩa vật phẩm");

            if (def.category == ItemCategory.Equipment) return TryEquip(bagInstanceId);

            if (def.id == "util_hoi_sinh_phu")
            {
                if (combat == null || combat.PlayerHP > 0)
                    return Fail("Hồi Sinh Phù chỉ dùng khi nhân vật đã gục");
                Bag.TryRemoveByInstanceId(bagInstanceId, 1, out _);
                combat.RevivePlayer(0.5f, 2f);
                NotifyChanged();
                return Ok("Đã dùng Hồi Sinh Phù: hồi sinh với 50% HP/MP và 2s miễn thương");
            }

            if (combat != null && combat.PlayerHP <= 0)
                return Fail("Đang gục, không thể dùng vật phẩm này");
            if (combat != null && combat.PlayerLevel < def.requiredLevel)
                return Fail($"Cần cấp {def.requiredLevel} để sử dụng {def.displayName}");

            switch (def.category)
            {
                case ItemCategory.Food:
                    Bag.TryRemoveByInstanceId(bagInstanceId, 1, out _);
                    ActiveFoodTemplateId = def.id;
                    FoodRemainingSeconds = def.foodDurationSeconds > 0 ? def.foodDurationSeconds : 1800f;
                    foodNextTickAt = combat != null ? combat.Clock + FoodTickIntervalSeconds : FoodTickIntervalSeconds;
                    NotifyChanged();
                    return Ok($"Đã dùng {def.displayName} (+{def.foodHpPerTick} HP / +{def.foodMpPerTick} MP mỗi 1 giây)");

                case ItemCategory.HpPotion:
                    if (combat == null) return Fail("Thiếu CombatSession");
                    if (HpPotionCooldownRemaining > 0.001f)
                        return Fail($"Bình HP đang hồi ({HpPotionCooldownRemaining:0.0}s)");
                    if (combat.PlayerHP >= combat.MaxHP)
                        return Fail("HP đã đầy, không tiêu bình");
                    Bag.TryRemoveByInstanceId(bagInstanceId, 1, out _);
                    int hpGain = Mathf.Max(1, EvaluatedCharacterStats.RoundHalfUp(combat.MaxHP * def.potionRestorePct));
                    combat.HealPlayer(hpGain, 0);
                    hpPotionReadyAt = combat.Clock + PotionCooldownSeconds;
                    NotifyChanged();
                    return Ok($"Đã uống {def.displayName} (+{hpGain} HP)");

                case ItemCategory.MpPotion:
                    if (combat == null) return Fail("Thiếu CombatSession");
                    if (MpPotionCooldownRemaining > 0.001f)
                        return Fail($"Bình MP đang hồi ({MpPotionCooldownRemaining:0.0}s)");
                    if (combat.PlayerMP >= combat.MaxMP)
                        return Fail("MP đã đầy, không tiêu bình");
                    Bag.TryRemoveByInstanceId(bagInstanceId, 1, out _);
                    int mpGain = Mathf.Max(1, EvaluatedCharacterStats.RoundHalfUp(combat.MaxMP * def.potionRestorePct));
                    combat.HealPlayer(0, mpGain);
                    mpPotionReadyAt = combat.Clock + PotionCooldownSeconds;
                    NotifyChanged();
                    OnMpPotionUsed?.Invoke();
                    return Ok($"Đã uống {def.displayName} (+{mpGain} MP)");

                case ItemCategory.Utility when def.id == "util_tay_mach_phu":
                    if (Attributes.Spent <= 0)
                        return Fail("Chưa phân bổ điểm thuộc tính nào để tẩy");
                    Bag.TryRemoveByInstanceId(bagInstanceId, 1, out _);
                    Attributes = default;
                    RecalculateAndSync(refillToMax: false);
                    return Ok("Đã dùng Tẩy Mạch Phù: hoàn toàn bộ điểm thuộc tính về chưa phân bổ");

                case ItemCategory.SkillManual:
                    if (combat == null) return Fail("Thiếu CombatSession");
                    if (def.unlockSkillIndex >= 1 && !combat.IsSkillUnlocked(def.unlockSkillIndex))
                        return TryUseSkillManual(Bag.FindSlotByInstanceId(bagInstanceId));
                    if (def.unlockSkillIndex >= 1 && def.unlockSkillIndex <= 3 && combat.PlayerClass != 1)
                        return Fail("Cần phái Kiếm để học bí kíp này");
                    if (def.unlockSkillIndex >= 4 && def.unlockSkillIndex <= 6 && combat.PlayerClass != 2)
                        return Fail("Cần phái Cung để học bí kíp này");
                    return Ok($"Bản thử Arena mở sẵn kỹ năng khi đủ cấp {def.requiredLevel} (bí kíp giữ nguyên làm vật phẩm thử)");

                default:
                    return Fail($"{def.displayName} không dùng trực tiếp được");
            }
        }

        public ActionResult TryQuickHpPotion()
        {
            if (combat == null) return Fail("Thiếu CombatSession");
            if (combat.PlayerHP <= 0) return Fail("Đang gục, không thể dùng bình HP");
            if (combat.PlayerHP >= combat.MaxHP) return Fail("HP đã đầy");
            if (HpPotionCooldownRemaining > 0.001f) return Fail($"Bình HP đang hồi ({HpPotionCooldownRemaining:0.0}s)");

            int missing = combat.MaxHP - combat.PlayerHP;
            ItemInstance chosen = PickQuickPotion(ItemCategory.HpPotion, missing);
            if (chosen == null) return Fail("Không có bình HP hợp cấp trong hành trang");
            return TryUseItem(chosen.instanceId);
        }

        public ActionResult TryQuickMpPotion()
        {
            if (combat == null) return Fail("Thiếu CombatSession");
            if (combat.PlayerHP <= 0) return Fail("Đang gục, không thể dùng bình MP");
            if (combat.PlayerMP >= combat.MaxMP) return Fail("MP đã đầy");
            if (MpPotionCooldownRemaining > 0.001f) return Fail($"Bình MP đang hồi ({MpPotionCooldownRemaining:0.0}s)");

            int missing = combat.MaxMP - combat.PlayerMP;
            ItemInstance chosen = PickQuickPotion(ItemCategory.MpPotion, missing);
            if (chosen == null) return Fail("Không có bình MP hợp cấp trong hành trang");
            return TryUseItem(chosen.instanceId);
        }

        public ActionResult TryQuickFood()
        {
            if (combat == null) return Fail("Thiếu CombatSession");
            if (combat.PlayerHP <= 0) return Fail("Đang gục, không thể ăn thức ăn");
            ItemInstance best = null;
            int bestTier = -1;
            for (int i = 0; i < Bag.Capacity; i++)
            {
                var inst = Bag.GetSlot(i);
                if (inst == null) continue;
                var def = catalog.Get(inst.templateId);
                if (def == null || def.category != ItemCategory.Food || combat.PlayerLevel < def.requiredLevel) continue;
                if (def.tier > bestTier) { bestTier = def.tier; best = inst; }
            }
            if (best == null) return Fail("Không có thức ăn hợp cấp trong hành trang");
            return TryUseItem(best.instanceId);
        }

        private ItemInstance PickQuickPotion(ItemCategory category, int missingAmount)
        {
            int maxAmount = category == ItemCategory.HpPotion ? combat.MaxHP : combat.MaxMP;
            ItemInstance lowestSufficient = null;
            int lowestSufficientTier = int.MaxValue;
            ItemInstance highestValid = null;
            int highestValidTier = -1;

            for (int i = 0; i < Bag.Capacity; i++)
            {
                var inst = Bag.GetSlot(i);
                if (inst == null) continue;
                var def = catalog.Get(inst.templateId);
                if (def == null || def.category != category || combat.PlayerLevel < def.requiredLevel) continue;

                int restore = EvaluatedCharacterStats.RoundHalfUp(maxAmount * def.potionRestorePct);
                if (restore >= missingAmount && def.tier < lowestSufficientTier)
                {
                    lowestSufficientTier = def.tier;
                    lowestSufficient = inst;
                }
                if (def.tier > highestValidTier)
                {
                    highestValidTier = def.tier;
                    highestValid = inst;
                }
            }
            return lowestSufficient ?? highestValid;
        }

        public ActionResult TryAllocateAttribute(AttributeType type, int amount = 1)
        {
            EnsureInitialized();
            if (amount <= 0) return Fail("Số điểm cộng phải dương");
            if (UnspentAttributePoints < amount) return Fail($"Không đủ điểm tiềm năng (còn {UnspentAttributePoints})");

            switch (type)
            {
                case AttributeType.STR: Attributes.str += amount; break;
                case AttributeType.VIT: Attributes.vit += amount; break;
                case AttributeType.INT: Attributes.intel += amount; break;
                case AttributeType.AGI: Attributes.agi += amount; break;
            }
            RecalculateAndSync(refillToMax: false);
            return Ok($"Đã cộng +{amount} {type}");
        }

        public ActionResult DevGrantItem(string templateId, string quantityText, ItemRarity rarity = ItemRarity.Common, int enhanceLevel = 0)
        {
            EnsureInitialized();
            var def = catalog != null ? catalog.Get(templateId) : null;
            if (def == null) return Fail("Chưa chọn vật phẩm hợp lệ");
            if (string.IsNullOrWhiteSpace(quantityText) ||
                !long.TryParse(quantityText.Trim(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out long qty) ||
                qty <= 0 || qty > int.MaxValue)
            {
                return Fail("Số lượng sai — nhập số nguyên dương (1..2.147.483.647)");
            }

            int clampedEnhance = def.canEnhance ? Mathf.Clamp(enhanceLevel, 0, EnhancementRules.MaxEnhanceLevelForTier(def.tier)) : 0;
            ItemRarity appliedRarity = def.IsEquipment && def.id != "wpn_khuyet_nhan_kiem" ? rarity : def.defaultRarity;
            ItemBinding binding = def.id == "q_vai_boc_chuoi" ? ItemBinding.QuestBound : ItemBinding.None;

            var sim = Bag.SimulateAdd(def, qty, appliedRarity, clampedEnhance, binding);
            if (!sim.ok) return Fail(sim.reason);

            Bag.TryAdd(def, (int)qty, out _, appliedRarity, clampedEnhance, binding);
            NotifyChanged();
            OnItemGained?.Invoke(def.id, (int)qty);
            return Ok($"[DEV] Đã cấp {qty}× {def.displayName} vào hành trang");
        }

        public ActionResult TrySplitBagSlot(int slotIndex, int splitQty)
        {
            EnsureInitialized();
            if (combat != null && combat.PlayerHP <= 0) return Fail("Đang gục, không thể thao tác hành trang");
            if (!Bag.TrySplitStack(slotIndex, splitQty, id => catalog != null && catalog.Get(id)?.stackable == true, out int destSlot, out string reason))
                return Fail(reason);

            NotifyChanged();
            return Ok($"Đã tách {splitQty} vật phẩm sang ô #{destSlot + 1}");
        }

        public ActionResult TrySortAndMergeBag()
        {
            EnsureInitialized();
            Bag.SortAndMerge(CanonicalCategoryOrder, id => catalog != null && catalog.Get(id)?.stackable == true);
            NotifyChanged();
            return Ok("Đã sắp xếp và gộp hành trang");
        }

        public ActionResult TryDiscardBagSlot(int slotIndex, bool confirmed, out bool needsConfirmation)
        {
            EnsureInitialized();
            if (!Bag.CanDiscard(slotIndex, IsTemplateQuestItem, out needsConfirmation, out string checkReason))
                return Fail(checkReason);

            if (!Bag.TryDiscard(slotIndex, IsTemplateQuestItem, confirmed, out string reason))
                return Fail(reason);

            NotifyChanged();
            return Ok("Đã hủy vật phẩm khỏi hành trang");
        }

        public ActionResult TryUseSkillManual(int slotIndex)
        {
            EnsureInitialized();
            if (combat == null) return Fail("Thiếu CombatSession");
            var inst = Bag.GetSlot(slotIndex);
            if (inst == null) return Fail("Ô hành trang trống");
            var def = catalog != null ? catalog.Get(inst.templateId) : null;
            if (def == null || def.category != ItemCategory.SkillManual)
                return Fail("Vật phẩm này không phải bí kíp võ học");

            int requiredClass = def.unlockSkillIndex >= 1 && def.unlockSkillIndex <= 3 ? 1
                : def.unlockSkillIndex >= 4 && def.unlockSkillIndex <= 6 ? 2 : 0;

            if (!ProgressionCurve.CanLearnSkillManual(
                    combat.PlayerClass,
                    combat.PlayerLevel,
                    requiredClass,
                    def.requiredLevel,
                    def.unlockSkillIndex,
                    combat.SkillUnlockedMask,
                    combat.PlayerHP <= 0,
                    out string reason))
            {
                return Fail(reason);
            }

            if (!Bag.TryRemoveFromSlot(slotIndex, 1, out _))
                return Fail("Không thể tiêu hao bí kíp");

            combat.UnlockSkill(def.unlockSkillIndex);
            BambooProbeCombatText.SpawnWorldFeedback(combat.PlayerCenter, $"Lĩnh ngộ: {def.displayName}!", new Color(0.35f, 0.90f, 1f), 1.15f);
            NotifyChanged();
            return Ok($"Đã học kỹ năng từ {def.displayName}");
        }

        public void GrantMobExp(int rawExp, Vector2 worldPos)
        {
            EnsureInitialized();
            if (combat == null || rawExp <= 0) return;

            var state = new ProgressionState
            {
                Level = combat.PlayerLevel,
                CurrentExp = CurrentExp,
                Str = Attributes.str,
                Vit = Attributes.vit,
                Int = Attributes.intel,
                Agi = Attributes.agi,
                UnspentPoints = UnspentAttributePoints,
                Lv5ResetApplied = Lv5ResetApplied
            };

            ProgressionCurve.AddExp(ref state, rawExp, out int levelsGained, out _, out _, out _);
            CurrentExp = state.CurrentExp;
            Attributes = new CharacterAttributes
            {
                str = state.Str,
                vit = state.Vit,
                intel = state.Int,
                agi = state.Agi
            };

            if (levelsGained > 0)
            {
                combat.SetPlayerLevel(state.Level);
                RecalculateAndSync(refillToMax: true);
            }
            else
            {
                NotifyChanged();
            }

            BambooProbeCombatText.SpawnWorldFeedback(worldPos, $"+{rawExp} EXP", new Color(0.55f, 0.92f, 1f));
            if (levelsGained > 0)
            {
                BambooProbeCombatText.SpawnWorldFeedback(combat.PlayerCenter, $"LÊN CẤP {state.Level}!", new Color(1f, 0.85f, 0.25f), 1.25f);
                ResolveAudioPresenter()?.PlayLevelUp();
            }
        }

        public void GrantQuestReward(int exp, long gold, string itemId, int itemQty, Vector2 worldPos)
        {
            EnsureInitialized();
            if (gold > 0)
            {
                checked { Gold += gold; }
                BambooProbeCombatText.SpawnWorldFeedback(worldPos, $"+{gold:N0} Vàng", new Color(1f, 0.86f, 0.22f));
            }

            if (!string.IsNullOrEmpty(itemId) && itemQty > 0)
            {
                var def = catalog != null ? catalog.Get(itemId) : null;
                if (def != null)
                {
                    ItemBinding binding = def.category == ItemCategory.QuestItem
                        ? ItemBinding.QuestBound
                        : def.id == "wpn_khuyet_nhan_kiem"
                            ? ItemBinding.TutorialStarter
                            : ItemBinding.None;
                    var sim = Bag.SimulateAdd(def, itemQty, def.defaultRarity, 0, binding);
                    if (sim.ok)
                    {
                        Bag.TryAdd(def, itemQty, out _, def.defaultRarity, 0, binding);
                        OnItemGained?.Invoke(def.id, itemQty);
                        BambooProbeCombatText.SpawnWorldFeedback(worldPos, $"+{itemQty}× {def.displayName}", new Color(0.45f, 0.95f, 0.55f));
                    }
                }
            }

            if (exp > 0)
                GrantMobExp(exp, worldPos);
            else
                NotifyChanged();
        }

        public bool CanGrantLootToBag(string templateId, int quantity, int rarityIndex, int enhanceLevel, bool isQuestItem, out string failReason)
        {
            EnsureInitialized();
            var def = catalog != null ? catalog.Get(templateId) : null;
            if (def == null)
            {
                failReason = "Vật phẩm không tồn tại trong catalog";
                return false;
            }
            ItemRarity rarity = (ItemRarity)Mathf.Clamp(rarityIndex, 0, (int)ItemRarity.Epic);
            ItemBinding binding = isQuestItem || def.category == ItemCategory.QuestItem ? ItemBinding.QuestBound : ItemBinding.None;
            var sim = Bag.SimulateAdd(def, quantity, rarity, enhanceLevel, binding);
            failReason = sim.reason;
            return sim.ok;
        }

        public bool TryGrantLootToBag(string templateId, int quantity, int rarityIndex, int enhanceLevel, bool isQuestItem, out string failReason)
        {
            EnsureInitialized();
            var def = catalog != null ? catalog.Get(templateId) : null;
            if (def == null)
            {
                failReason = "Vật phẩm không tồn tại trong catalog";
                return false;
            }
            ItemRarity rarity = (ItemRarity)Mathf.Clamp(rarityIndex, 0, (int)ItemRarity.Epic);
            ItemBinding binding = isQuestItem || def.category == ItemCategory.QuestItem ? ItemBinding.QuestBound : ItemBinding.None;
            if (!Bag.TryAdd(def, quantity, out _, rarity, enhanceLevel, binding))
            {
                var sim = Bag.SimulateAdd(def, quantity, rarity, enhanceLevel, binding);
                failReason = sim.reason;
                return false;
            }

            failReason = string.Empty;
            NotifyChanged();
            OnItemGained?.Invoke(def.id, quantity);
            return true;
        }

        public void GrantGold(long amount)
        {
            EnsureInitialized();
            if (amount <= 0) return;
            checked { Gold += amount; }
            NotifyChanged();
        }

        private int CanonicalCategoryOrder(string templateId)
        {
            var def = catalog != null ? catalog.Get(templateId) : null;
            if (def == null) return 99;
            return def.category switch
            {
                ItemCategory.Equipment => def.equipSlot == EquipmentSlot.Weapon ? 0 : 1,
                ItemCategory.Food => 2,
                ItemCategory.HpPotion => 3,
                ItemCategory.MpPotion => 4,
                ItemCategory.Utility => 5,
                ItemCategory.EnhanceStone => 6,
                ItemCategory.SkillManual => 7,
                ItemCategory.GoldIngot => 8,
                ItemCategory.Material => 9,
                ItemCategory.QuestItem => 10,
                _ => 50
            };
        }

        private bool IsTemplateQuestItem(string templateId)
        {
            if (string.Equals(templateId, "wpn_khuyet_nhan_kiem", StringComparison.Ordinal)) return true;
            var def = catalog != null ? catalog.Get(templateId) : null;
            return def != null && (def.category == ItemCategory.QuestItem || def.category == ItemCategory.SkillManual);
        }

        private ArenaAudioPresenter ResolveAudioPresenter()
        {
            if (audioPresenter == null)
                audioPresenter = GetComponent<ArenaAudioPresenter>() ?? FindAnyObjectByType<ArenaAudioPresenter>();
            return audioPresenter;
        }

        public ActionResult DevGrantGold(long delta)
        {
            EnsureInitialized();
            if (delta < 0 && Gold + delta < 0) return Fail("Vàng không thể âm");
            checked { Gold += delta; }
            NotifyChanged();
            return Ok($"[DEV] {(delta >= 0 ? "+" : "")}{delta:N0} Vàng (hiện có {Gold:N0})");
        }

        public ActionResult DevSetGold(string goldText)
        {
            EnsureInitialized();
            if (!long.TryParse(goldText?.Trim(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out long val) || val < 0)
                return Fail("Nhập số Vàng không âm hợp lệ");
            Gold = val;
            NotifyChanged();
            return Ok($"[DEV] Đặt Vàng = {Gold:N0}");
        }

        public ActionResult DevApplyPresetProfile(DevProfileId profile)
        {
            EnsureInitialized();
            Bag.Clear();
            equipped.Clear();
            Attributes = default;
            ActiveFoodTemplateId = null;
            FoodRemainingSeconds = 0f;
            hpPotionReadyAt = mpPotionReadyAt = -100f;

            if (combat != null)
            {
                CurrentExp = 0;
                switch (profile)
                {
                    case DevProfileId.SwordLv20:
                        Lv5ResetApplied = true;
                        combat.SetSkillUnlockedMask(0x7Fu);
                        combat.SetPlayerLevel(20);
                        combat.ApplyClassFromEconomy(1);
                        Attributes = new CharacterAttributes { str = 45, vit = 30, intel = 10, agi = 10 };
                        EquipStarter("wpn_kiem_2_tran_ma");
                        EquipStarter("arm_2_xich_diem");
                        EquipStarter("ring_2_lang_van");
                        EquipStarter("neck_2_lang_van");
                        EquipStarter("jade_2_lang_van");
                        EquipStarter("seal_2_lang_van");
                        AddStarterSupplies();
                        Gold = 15000;
                        break;
                    case DevProfileId.BowLv20:
                        Lv5ResetApplied = true;
                        combat.SetSkillUnlockedMask(0x7Fu);
                        combat.SetPlayerLevel(20);
                        combat.ApplyClassFromEconomy(2);
                        Attributes = new CharacterAttributes { str = 45, vit = 15, intel = 15, agi = 20 };
                        EquipStarter("wpn_cung_2_pha_van");
                        EquipStarter("arm_2_xich_diem");
                        EquipStarter("ring_2_lang_van");
                        EquipStarter("neck_2_lang_van");
                        EquipStarter("jade_2_lang_van");
                        EquipStarter("seal_2_lang_van");
                        AddStarterSupplies();
                        Gold = 15000;
                        break;
                    case DevProfileId.FreshLv20:
                        Lv5ResetApplied = true;
                        combat.SetSkillUnlockedMask(0x7Fu);
                        combat.SetPlayerLevel(20);
                        combat.ApplyClassFromEconomy(0);
                        Gold = 5000;
                        break;
                    case DevProfileId.NoviceLv1:
                        Lv5ResetApplied = false;
                        combat.SetSkillUnlockedMask(1u);
                        combat.SetPlayerLevel(1);
                        combat.ApplyClassFromEconomy(0);
                        Gold = 1000;
                        break;
                }
            }
            RecalculateAndSync(refillToMax: true);
            return Ok($"[DEV] Đã nạp hồ sơ {profile}");
        }

        private void EquipStarter(string templateId, ItemRarity rarity = ItemRarity.Common, int enhanceLevel = 0)
        {
            var def = catalog != null ? catalog.Get(templateId) : null;
            if (def == null) return;
            equipped[def.equipSlot] = new ItemInstance
            {
                instanceId = nextInstanceId++,
                templateId = def.id,
                quantity = 1,
                rarity = rarity,
                enhanceLevel = def.canEnhance ? Mathf.Clamp(enhanceLevel, 0, EnhancementRules.MaxEnhanceLevelForTier(def.tier)) : 0,
                binding = ItemBinding.None
            };
        }

        private void ApplyDefaultDevStarterKit()
        {
            Gold = 200000;
            CurrentExp = 0;
            Lv5ResetApplied = true;
            Attributes = new CharacterAttributes { str = 35, vit = 25, intel = 15, agi = 15 };
            EquipStarter("wpn_kiem_2_tran_ma", ItemRarity.Uncommon, 3);
            EquipStarter("arm_2_xich_diem", ItemRarity.Uncommon, 2);
            EquipStarter("ring_2_lang_van", ItemRarity.Uncommon, 2);
            EquipStarter("neck_2_lang_van", ItemRarity.Uncommon, 2);
            EquipStarter("jade_2_lang_van", ItemRarity.Uncommon, 2);
            EquipStarter("seal_2_lang_van", ItemRarity.Uncommon, 2);

            void Add(string id, int qty, ItemRarity? rarity = null, int enhance = 0, ItemBinding binding = ItemBinding.None)
            {
                var def = catalog != null ? catalog.Get(id) : null;
                if (def != null) Bag.TryAdd(def, qty, out _, rarity ?? def.defaultRarity, enhance, binding);
            }

            Add(EnhancementRules.EnhanceStoneTemplateId, 200);
            Add("food_3_linh_thao_phan", 20);
            Add("food_2_ngu_huong_nhuc", 10);
            Add("pot_hp_3", 30);
            Add("pot_mp_3", 30);
            Add("util_hoi_sinh_phu", 5);
            Add("util_tay_mach_phu", 3);

            // Non-shop & showcase items covering all 4 rarities so dev testing doesn't require opening DEV panel immediately
            Add("wpn_kiem_3_huyen_diem", 1, ItemRarity.Rare, 6);
            Add("wpn_cung_3_tru_ta", 1, ItemRarity.Rare, 5);
            Add("arm_3_kim_long", 1, ItemRarity.Epic, 4);
            Add("ring_3_huyen_an", 1, ItemRarity.Epic, 0);
            Add("wpn_kiem_1_bach_hac", 1, ItemRarity.Common, 4);
            Add("ingot_kim_nguyen_bao", 5);
            Add("mat_manh_co_an", 15);
            Add("mat_xich_nham_khoang", 15);
            Add("man_thien_cuong_kiem_quyet", 1);
            Add("q_vai_boc_chuoi", 1, binding: ItemBinding.QuestBound);
        }

        private void AddStarterSupplies()
        {
            void Add(string id, int qty)
            {
                var def = catalog != null ? catalog.Get(id) : null;
                if (def != null) Bag.TryAdd(def, qty, out _);
            }
            Add(EnhancementRules.EnhanceStoneTemplateId, 20);
            Add("food_3_linh_thao_phan", 5);
            Add("pot_hp_3", 10);
            Add("pot_mp_3", 10);
            Add("util_hoi_sinh_phu", 2);
        }

        public bool IsWithinNpcRange(NpcId npc)
        {
            if (arena == null || arena.Npcs == null) return true; // Unit tests without NPC array
            int idx = (int)npc;
            if (idx < 0 || idx >= arena.Npcs.Length || arena.Npcs[idx].view == null) return true;
            Vector2 npcPos = arena.Npcs[idx].view.transform.position;
            return Vector2.Distance(transform.position, npcPos) <= NpcInteractRange;
        }

        public bool TryFindNearestNpcInRange(out NpcId npcId, out float distance)
        {
            npcId = default;
            distance = float.MaxValue;
            if (arena == null || arena.Npcs == null) return false;
            bool found = false;
            for (int i = 0; i < arena.Npcs.Length; i++)
            {
                var entry = arena.Npcs[i];
                if (entry.view == null) continue;
                float d = Vector2.Distance(transform.position, entry.view.transform.position);
                if (d <= NpcInteractRange && d < distance)
                {
                    distance = d;
                    npcId = (NpcId)i;
                    found = true;
                }
            }
            return found;
        }

        public void ResetCooldownsForProbe()
        {
            hpPotionReadyAt = mpPotionReadyAt = -100f;
            ActiveFoodTemplateId = null;
            FoodRemainingSeconds = 0f;
            NotifyChanged();
        }

        private ActionResult Ok(string msg) { LastNotice = msg; return ActionResult.Success(msg); }
        private ActionResult Fail(string msg) { LastNotice = msg; NotifyChanged(); return ActionResult.Fail(msg); }
        public void NotifyChanged() => OnStateChanged?.Invoke();
    }
}
