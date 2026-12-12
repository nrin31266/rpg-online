using System;
using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Presentation;
using UnityEngine;

namespace HuyenLo.Probes.Simulation
{
    /// <summary>
    /// Scene-level authoritative wrapper around <see cref="GroundLootContainer"/>:
    /// spawns mob/boss drops & grants mob EXP on <see cref="BambooProbeCombatSession.OnMobDied"/>,
    /// snaps drops onto <see cref="BambooProbeSurface"/>, ticks expiry, and executes pickup into <see cref="ArenaEconomySession"/>.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public sealed class GroundLootSession : MonoBehaviour
    {
        public const int LocalPlayerActorId = 1;
        private const float DefaultScatterHalfSpread = 0.0f;
        private const float BossScatterHalfSpread = 2.05f;
        private const float SurfaceProbeUpOffset = 1.2f;
        private const float SurfaceProbeMaxDistance = 8.0f;

        [SerializeField] private BambooProbeCombatSession combat;
        [SerializeField] private ArenaEconomySession economy;
        [SerializeField] private BambooProbeMotor motor;
        [SerializeField] private ArenaAudioPresenter audioPresenter;

        private readonly RaycastHit2D[] rayHits = new RaycastHit2D[16];
        private readonly List<long> removedIdsBuffer = new List<long>(16);
        private Func<float> rngUnit = () => UnityEngine.Random.value;
        private BambooProbeCombatSession subscribedCombat;
        private HuyenLo.Probes.UI.ArenaUiRouter uiRouter;

        private readonly Dictionary<string, GroundLootContainer> dropsByZone = new Dictionary<string, GroundLootContainer>();
        private string activeZoneId;
        private long nextDropId = 1;
        private GroundLootContainer container;

        public GroundLootContainer Container => container ??= CreateZoneContainer();

        public event Action OnActiveZoneChanged;
        public event Action<GroundDropEntry> OnDropSpawned;
        public event Action<long, Vector2> OnDropPickedUp;
        public event Action<long, Vector2, string, Color> OnDropPickupFeedback;
        public event Action<long> OnDropRemoved;

        private float CurrentTime => combat != null ? combat.Clock : Time.time;
        private Vector2 PlayerPosition => motor != null ? motor.Position : (Vector2)transform.position;
        private bool IsPlayerDead => combat != null && combat.PlayerHP <= 0;

        public void SetRngForTests(Func<float> nextZeroToOne)
        {
            rngUnit = nextZeroToOne ?? (() => UnityEngine.Random.value);
        }

        public void Bind(
            BambooProbeCombatSession combatSession,
            ArenaEconomySession economySession,
            BambooProbeMotor playerMotor = null,
            ArenaAudioPresenter audio = null)
        {
            UnsubscribeCombat();
            combat = combatSession;
            economy = economySession;
            motor = playerMotor != null ? playerMotor : motor;
            audioPresenter = audio != null ? audio : audioPresenter;
            SubscribeCombat();
        }

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            ResolveReferences();
            SubscribeCombat();
        }

        private void OnDisable()
        {
            UnsubscribeCombat();
        }

        private GroundLootContainer CreateZoneContainer()
            => new GroundLootContainer(allocateDropId: () => nextDropId++);

        public void SetActiveZone(string zoneId)
        {
            if (string.IsNullOrEmpty(zoneId) || zoneId == activeZoneId) return;
            if (!dropsByZone.TryGetValue(zoneId, out var next))
            {
                next = activeZoneId == null ? Container : CreateZoneContainer();
                dropsByZone.Add(zoneId, next);
            }
            activeZoneId = zoneId;
            container = next;
            container.TickDespawn(CurrentTime);
            OnActiveZoneChanged?.Invoke();
        }

        public void ResetWorldDrops()
        {
            foreach (var zone in dropsByZone.Values)
                if (zone != container) zone.ClearAll();
            ClearAllDrops();
        }

        public void ClearAllDrops()
        {
            if (Container.Count == 0) return;
            removedIdsBuffer.Clear();
            int removed = Container.ClearAll(removedIdsBuffer);
            if (removed <= 0) return;
            for (int i = 0; i < removedIdsBuffer.Count; i++)
                OnDropRemoved?.Invoke(removedIdsBuffer[i]);
        }

        private void FixedUpdate()
        {
            if (Container.Count == 0) return;
            removedIdsBuffer.Clear();
            int removed = Container.TickDespawn(CurrentTime, removedIdsBuffer);
            if (removed <= 0) return;

            for (int i = 0; i < removedIdsBuffer.Count; i++)
                OnDropRemoved?.Invoke(removedIdsBuffer[i]);
        }

        public GroundDropEntry SpawnDebugDrop(
            Vector2 pos,
            string templateId,
            int qty,
            int goldAmount = 0,
            int rarityIndex = 0,
            Vector2? spawnOrigin = null)
        {
            ResolveReferences();
            string resolvedId = ResolveCatalogTemplateId(templateId);
            Vector2 snapped = SnapDropPosition(pos, pos);
            GroundLootCategory category = InferCategory(resolvedId, goldAmount);

            var entry = Container.SpawnDrop(
                templateId: resolvedId,
                quantity: goldAmount > 0 && string.IsNullOrEmpty(resolvedId) ? 1 : qty,
                rarityIndex: rarityIndex,
                ownerId: LocalPlayerActorId,
                position: snapped,
                spawnTime: CurrentTime,
                isBossDrop: false,
                isQuestItem: category == GroundLootCategory.QuestItem,
                goldAmount: goldAmount,
                category: category,
                spawnOrigin: spawnOrigin ?? (snapped + Vector2.up * 0.60f));

            if (entry != null)
                OnDropSpawned?.Invoke(entry);
            return entry;
        }

        public GroundDropEntry SpawnQuestDrop(
            Vector2 pos,
            string templateId,
            int qty = 1,
            string questId = null,
            Vector2? spawnOrigin = null)
        {
            ResolveReferences();
            string resolvedId = ResolveCatalogTemplateId(templateId);
            Vector2 snapped = SnapDropPosition(pos, pos);

            var entry = Container.SpawnDrop(
                templateId: resolvedId,
                quantity: Math.Max(1, qty),
                rarityIndex: 2,
                ownerId: LocalPlayerActorId,
                position: snapped,
                spawnTime: CurrentTime,
                isBossDrop: false,
                isQuestItem: true,
                goldAmount: 0,
                questId: questId,
                category: GroundLootCategory.QuestItem,
                spawnOrigin: spawnOrigin ?? (snapped + Vector2.up * 0.65f));

            if (entry != null)
                OnDropSpawned?.Invoke(entry);
            return entry;
        }

        public const float DropLandDelaySeconds = 0.46f;

        public float GetDropAge(GroundDropEntry entry) => Mathf.Max(0f, CurrentTime - entry.SpawnTime);

        public bool IsDropLanded(GroundDropEntry entry)
            => entry != null && GetDropAge(entry) >= DropLandDelaySeconds;

        public bool IsDropLanded(long dropId) => IsDropLanded(Container.GetByDropId(dropId));

        public GroundDropEntry FindNearestInteractable(Vector2 pos, bool ownerOnly = false)
            => Container.FindNearestPickupable(LocalPlayerActorId, pos, Container.PickupRange, CurrentTime,
                IsPlayerDead, combat != null ? combat.PlayerLevel : 0, DropLandDelaySeconds, ownerOnly);

        public bool TryPickupNearest(out string message)
        {
            var nearest = FindNearestInteractable(PlayerPosition);
            if (nearest == null)
            {
                message = "Không có vật phẩm nào đã rơi xuống đất đủ gần để nhặt";
                return false;
            }
            return TryPickup(nearest.DropId, out message);
        }

        public bool TryPickup(long dropId, out string message)
        {
            ResolveReferences();
            Vector2 pickerPos = PlayerPosition;
            int actorLv = combat != null ? combat.PlayerLevel : 0;
            var entry = Container.GetByDropId(dropId);
            if (entry != null && !IsDropLanded(entry))
            {
                message = string.Empty;
                return false;
            }
            if (!Container.CanPickup(dropId, LocalPlayerActorId, pickerPos, CurrentTime, out message, IsPlayerDead, actorLv))
                return false;
            if (entry == null)
            {
                message = "Vật phẩm không còn tồn tại";
                return false;
            }

            if (economy == null)
            {
                message = "Thiếu ArenaEconomySession";
                return false;
            }

            if (!entry.IsCurrency)
            {
                string resolvedTemplate = ResolveCatalogTemplateId(entry.TemplateId);
                if (!economy.CanGrantLootToBag(resolvedTemplate, entry.Quantity, entry.RarityIndex, entry.EnhanceLevel, entry.IsQuestItem, out message))
                {
                    economy.NotifyChanged();
                    uiRouter?.ShowToast(false, message);
                    return false;
                }
            }

            if (!Container.TryRemove(dropId, out var removed))
            {
                message = "Vật phẩm không còn tồn tại";
                return false;
            }

            bool hasGold = removed.GoldAmount > 0;
            if (hasGold)
                economy.GrantGold(removed.GoldAmount);

            string toastMsg;
            if (!removed.IsCurrency && !string.IsNullOrEmpty(removed.TemplateId))
            {
                string resolvedTemplate = ResolveCatalogTemplateId(removed.TemplateId);
                economy.TryGrantLootToBag(resolvedTemplate, removed.Quantity, removed.RarityIndex, removed.EnhanceLevel, removed.IsQuestItem, out _);
                var def = economy.Catalog != null ? economy.Catalog.Get(resolvedTemplate) : null;
                string label = def != null
                    ? (removed.Quantity > 1 ? $"+{removed.Quantity} {def.displayName}" : $"+1 {def.displayName}")
                    : $"+{removed.Quantity} {resolvedTemplate}";
                message = hasGold ? $"Nhặt {label} (+{removed.GoldAmount:N0} Vàng)" : $"Nhặt {label}";
                toastMsg = hasGold ? $"Nhặt <b>{label}</b> (<b>+{removed.GoldAmount:N0} Vàng</b>)" : $"Nhặt <b>{label}</b>";
            }
            else
            {
                message = $"Nhặt +{removed.GoldAmount:N0} Vàng";
                toastMsg = $"Nhặt <b>+{removed.GoldAmount:N0} Vàng</b>";
            }

            audioPresenter?.PlayPickupLoot();
            uiRouter?.ShowToast(true, toastMsg, UI.ToastCategory.Loot);
            Color pickupColor = removed.IsCurrency || removed.Category == GroundLootCategory.GoldIngot
                ? new Color(1.00f, 0.86f, 0.24f)
                : removed.IsQuestItem
                    ? new Color(1.00f, 0.72f, 0.25f)
                    : removed.RarityIndex >= 3
                        ? new Color(0.86f, 0.56f, 1.00f)
                        : removed.RarityIndex == 2
                            ? new Color(0.42f, 0.82f, 1.00f)
                            : new Color(0.76f, 0.98f, 0.72f);
            OnDropPickedUp?.Invoke(removed.DropId, pickerPos);
            if (OnDropPickupFeedback != null)
            {
                OnDropPickupFeedback.Invoke(removed.DropId, pickerPos, message, pickupColor);
            }
            else
            {
                BambooProbeCombatText.SpawnWorldFeedback(pickerPos + Vector2.up * 0.45f, message, pickupColor, 0.80f, 1.65f);
            }
            return true;
        }

        private void HandleMobDied(BambooProbeCombatSession.MobDeathInfo info)
        {
            ResolveReferences();

            int playerLevel = combat != null ? combat.PlayerLevel : 1;
            int rawExp = ProgressionCurve.ComputeMobExp(info.MobLevel, playerLevel, info.IsDummy, info.IsLinhBien, info.IsBoss);
            if (rawExp > 0 && economy != null)
                economy.GrantMobExp(rawExp, info.Position);

            if (info.IsDummy) return;

            int rawGold = ProgressionCurve.ComputeMobGold(info.MobLevel, playerLevel, info.IsDummy, info.IsLinhBien, info.IsBoss);
            if (rawGold > 0 && economy != null)
                economy.GrantMobGold(rawGold, info.Position);

            if (info.IsBoss)
            {
                var bossPile = GroundLootTable.RollBossLootPile(NextUnit);
                int totalSlots = bossPile.Count;
                for (int i = 0; i < bossPile.Count; i++)
                {
                    float slotOffset = totalSlots > 1
                        ? Mathf.Lerp(-BossScatterHalfSpread, BossScatterHalfSpread, i / (float)(totalSlots - 1))
                        : 0f;
                    SpawnOutcome(bossPile[i], info.Position, info.MobLevel, isBossDrop: true, isLinhBienDrop: false, bossSlotOffset: slotOffset);
                }
                return;
            }

            var ctx = new MobDropContext(
                mobId: info.MobId,
                mobLevel: info.MobLevel,
                playerLevel: playerLevel,
                isLinhBien: info.IsLinhBien,
                excludeWeaponSlot: ShouldExcludeWeaponSlot(info.MobId, info.MobLevel),
                mapMaterialTemplateId: null,
                potionTier: info.MobLevel >= 16 ? 3 : info.MobLevel >= 10 ? 2 : 1);

            var outcome = GroundLootTable.RollMobDrop(ctx, NextUnit);
            if (outcome.HasDrop)
                SpawnOutcome(outcome, info.Position, info.MobLevel, isBossDrop: false, isLinhBienDrop: info.IsLinhBien,
                    ownerLevelAtDeath: playerLevel);
        }

        private void SpawnOutcome(RolledLootOutcome outcome, Vector2 mobPos, int mobLevel, bool isBossDrop,
            bool isLinhBienDrop, float? bossSlotOffset = null, int ownerLevelAtDeath = 0)
        {
            string resolvedId = ResolveCatalogTemplateId(outcome.TemplateId);
            float scatterX;
            if (isBossDrop)
            {
                float targetCenter = mobPos.x + (bossSlotOffset ?? 0f);
                scatterX = GroundLootContainer.ComputeScatterX(
                    targetCenter,
                    mobPos.x - BossScatterHalfSpread,
                    mobPos.x + BossScatterHalfSpread,
                    0.26f,
                    NextUnit);
            }
            else
            {
                // Regular and Linh Bien mobs drop directly at their final death position.
                scatterX = mobPos.x;
            }
            Vector2 dropPos = SnapDropPosition(new Vector2(scatterX, mobPos.y), mobPos);
            Vector2 originPos = mobPos + Vector2.up * (isBossDrop ? 0.90f : 0.65f);

            var entry = Container.SpawnDrop(
                templateId: resolvedId,
                quantity: Math.Max(1, outcome.Quantity),
                rarityIndex: outcome.RarityIndex,
                ownerId: LocalPlayerActorId,
                position: dropPos,
                spawnTime: CurrentTime,
                isBossDrop: isBossDrop,
                isQuestItem: outcome.Category == GroundLootCategory.QuestItem,
                goldAmount: 0,
                enhanceLevel: 0,
                isLinhBienDrop: isLinhBienDrop,
                questId: null,
                category: outcome.Category,
                spawnOrigin: originPos,
                mobLevel: mobLevel,
                ownerLevelAtDeath: ownerLevelAtDeath);

            if (entry != null)
                OnDropSpawned?.Invoke(entry);
        }

        private Vector2 SnapDropPosition(Vector2 candidate, Vector2 fallbackOrigin)
        {
            if (TryFindGroundY(candidate.x, candidate.y, out float groundY) &&
                Mathf.Abs(groundY - fallbackOrigin.y) <= 1.75f)
            {
                return new Vector2(candidate.x, groundY);
            }

            if (TryFindGroundY(fallbackOrigin.x, fallbackOrigin.y, out float fallbackY))
                return new Vector2(fallbackOrigin.x, fallbackY);

            return candidate;
        }

        private bool TryFindGroundY(float x, float referenceY, out float groundY)
        {
            var origin = new Vector2(x, referenceY + SurfaceProbeUpOffset);
            int hits = gameObject.scene.GetPhysicsScene2D().Raycast(origin, Vector2.down, SurfaceProbeMaxDistance, ContactFilter2D.noFilter, rayHits);
            float bestBelow = float.NegativeInfinity;
            bool foundBelow = false;
            float bestAbove = float.PositiveInfinity;
            bool foundAbove = false;

            for (int i = 0; i < hits; i++)
            {
                var hit = rayHits[i];
                if (hit.collider == null || hit.collider.isTrigger) continue;
                if (hit.normal.y <= 0.5f) continue;
                if (!hit.collider.TryGetComponent<BambooProbeSurface>(out _)) continue;
                if (hit.point.y <= referenceY + 0.25f)
                {
                    if (!foundBelow || hit.point.y > bestBelow)
                    {
                        bestBelow = hit.point.y;
                        foundBelow = true;
                    }
                }
                else
                {
                    if (!foundAbove || hit.point.y < bestAbove)
                    {
                        bestAbove = hit.point.y;
                        foundAbove = true;
                    }
                }
            }

            if (foundBelow) { groundY = bestBelow; return true; }
            if (foundAbove) { groundY = bestAbove; return true; }
            groundY = referenceY;
            return false;
        }

        private float NextUnit()
        {
            float v = rngUnit != null ? rngUnit() : UnityEngine.Random.value;
            if (float.IsNaN(v) || v <= 0f) return 0f;
            return v >= 1f ? 0.999999f : v;
        }

        private GroundLootCategory InferCategory(string templateId, int goldAmount)
        {
            if (goldAmount > 0 && string.IsNullOrEmpty(templateId)) return GroundLootCategory.Gold;
            var def = economy != null && economy.Catalog != null ? economy.Catalog.Get(templateId) : null;
            if (def == null) return GroundLootCategory.Material;

            return def.category switch
            {
                ItemCategory.Equipment => GroundLootCategory.Gear,
                ItemCategory.HpPotion or ItemCategory.MpPotion => GroundLootCategory.Potion,
                ItemCategory.EnhanceStone => GroundLootCategory.EnhanceStone,
                ItemCategory.GoldIngot => GroundLootCategory.GoldIngot,
                ItemCategory.QuestItem => GroundLootCategory.QuestItem,
                ItemCategory.Utility when def.id == "util_hoi_sinh_phu" => GroundLootCategory.ReviveScroll,
                _ => GroundLootCategory.Material
            };
        }

        private static string ResolveCatalogTemplateId(string rawId) => rawId ?? string.Empty;

        private static bool ShouldExcludeWeaponSlot(string mobId, int mobLevel)
        {
            if (mobLevel <= 4) return true;
            return !string.IsNullOrEmpty(mobId) &&
                   (mobId.IndexOf("53", StringComparison.Ordinal) >= 0 ||
                    mobId.IndexOf("178", StringComparison.Ordinal) >= 0);
        }

        private void ResolveReferences()
        {
            if (combat == null) combat = GetComponent<BambooProbeCombatSession>() ?? FindAnyObjectByType<BambooProbeCombatSession>();
            if (economy == null) economy = GetComponent<ArenaEconomySession>() ?? FindAnyObjectByType<ArenaEconomySession>();
            if (motor == null) motor = GetComponent<BambooProbeMotor>() ?? FindAnyObjectByType<BambooProbeMotor>();
            if (audioPresenter == null) audioPresenter = GetComponent<ArenaAudioPresenter>() ?? FindAnyObjectByType<ArenaAudioPresenter>();
            if (uiRouter == null) uiRouter = FindAnyObjectByType<HuyenLo.Probes.UI.ArenaUiRouter>();
        }

        private void SubscribeCombat()
        {
            if (combat == null || subscribedCombat == combat) return;
            UnsubscribeCombat();
            combat.OnMobDied += HandleMobDied;
            subscribedCombat = combat;
        }

        private void UnsubscribeCombat()
        {
            if (subscribedCombat == null) return;
            subscribedCombat.OnMobDied -= HandleMobDied;
            subscribedCombat = null;
        }
    }
}
