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
        private const float DefaultScatterHalfSpread = 0.85f;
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

        public GroundLootContainer Container { get; } = new GroundLootContainer();

        public event Action<GroundDropEntry> OnDropSpawned;
        public event Action<long, Vector2> OnDropPickedUp;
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
            int rarityIndex = 0)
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
                category: category);

            if (entry != null)
                OnDropSpawned?.Invoke(entry);
            return entry;
        }

        public GroundDropEntry FindNearestInteractable(Vector2 pos)
            => Container.FindNearestPickupable(LocalPlayerActorId, pos, Container.PickupRange, CurrentTime, IsPlayerDead);

        public bool TryPickupNearest(out string message)
        {
            var nearest = FindNearestInteractable(PlayerPosition);
            if (nearest == null)
            {
                message = "Không có vật phẩm nào đủ gần để nhặt";
                return false;
            }
            return TryPickup(nearest.DropId, out message);
        }

        public bool TryPickup(long dropId, out string message)
        {
            ResolveReferences();
            Vector2 pickerPos = PlayerPosition;
            if (!Container.CanPickup(dropId, LocalPlayerActorId, pickerPos, CurrentTime, out message, IsPlayerDead))
                return false;

            var entry = Container.GetByDropId(dropId);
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
                    BambooProbeCombatText.SpawnWorldFeedback(entry.Position, "Túi đầy!", new Color(1f, 0.28f, 0.28f), 1.05f);
                    economy.NotifyChanged();
                    return false;
                }
            }

            if (!Container.TryRemove(dropId, out var removed))
            {
                message = "Vật phẩm không còn tồn tại";
                return false;
            }

            if (removed.GoldAmount > 0)
            {
                economy.GrantGold(removed.GoldAmount);
                BambooProbeCombatText.SpawnWorldFeedback(removed.Position, $"+{removed.GoldAmount:N0} Vàng", new Color(1f, 0.86f, 0.22f));
            }

            if (!removed.IsCurrency && !string.IsNullOrEmpty(removed.TemplateId))
            {
                string resolvedTemplate = ResolveCatalogTemplateId(removed.TemplateId);
                economy.TryGrantLootToBag(resolvedTemplate, removed.Quantity, removed.RarityIndex, removed.EnhanceLevel, removed.IsQuestItem, out _);
                var def = economy.Catalog != null ? economy.Catalog.Get(resolvedTemplate) : null;
                string label = def != null
                    ? (removed.Quantity > 1 ? $"+{removed.Quantity}× {def.displayName}" : $"+{def.displayName}")
                    : $"+{removed.Quantity}× {resolvedTemplate}";
                BambooProbeCombatText.SpawnWorldFeedback(removed.Position, label, new Color(0.42f, 0.95f, 0.56f));
                message = $"Đã nhặt {label}";
            }
            else
            {
                message = $"Đã nhặt +{removed.GoldAmount:N0} Vàng";
            }

            audioPresenter?.PlayPickupLoot();
            OnDropPickedUp?.Invoke(removed.DropId, pickerPos);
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

            if (info.IsBoss)
            {
                var bossPile = GroundLootTable.RollBossLootPile(NextUnit);
                for (int i = 0; i < bossPile.Count; i++)
                {
                    SpawnOutcome(bossPile[i], info.Position, isBossDrop: true, isLinhBienDrop: false);
                }
                return;
            }

            var ctx = new MobDropContext(
                mobId: info.MobId,
                mobLevel: info.MobLevel,
                playerLevel: playerLevel,
                isLinhBien: info.IsLinhBien,
                excludeWeaponSlot: ShouldExcludeWeaponSlot(info.MobId, info.MobLevel),
                mapMaterialTemplateId: ResolveMapMaterial(info.Position.x, info.MobLevel),
                potionTier: info.MobLevel >= 16 ? 3 : info.MobLevel >= 10 ? 2 : 1);

            var outcome = GroundLootTable.RollMobDrop(ctx, NextUnit);
            if (outcome.HasDrop)
                SpawnOutcome(outcome, info.Position, isBossDrop: false, isLinhBienDrop: info.IsLinhBien);
        }

        private void SpawnOutcome(RolledLootOutcome outcome, Vector2 mobPos, bool isBossDrop, bool isLinhBienDrop)
        {
            string resolvedId = ResolveCatalogTemplateId(outcome.TemplateId);
            float scatterX = GroundLootContainer.ComputeScatterX(
                mobPos.x,
                mobPos.x - DefaultScatterHalfSpread,
                mobPos.x + DefaultScatterHalfSpread,
                DefaultScatterHalfSpread,
                NextUnit);
            Vector2 dropPos = SnapDropPosition(new Vector2(scatterX, mobPos.y), mobPos);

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
                category: outcome.Category);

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
            int hits = Physics2D.Raycast(origin, Vector2.down, ContactFilter2D.noFilter, rayHits, SurfaceProbeMaxDistance);
            float bestY = float.NegativeInfinity;
            bool found = false;

            for (int i = 0; i < hits; i++)
            {
                var hit = rayHits[i];
                if (hit.collider == null || hit.collider.isTrigger) continue;
                if (hit.normal.y <= 0.5f) continue;
                if (!hit.collider.TryGetComponent<BambooProbeSurface>(out _)) continue;
                if (!found || hit.point.y > bestY)
                {
                    bestY = hit.point.y;
                    found = true;
                }
            }

            groundY = found ? bestY : referenceY;
            return found;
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

        private static string ResolveMapMaterial(float x, int mobLevel)
        {
            if (mobLevel <= 2) return "mat_nam_suong";
            if (mobLevel <= 4) return x >= 45f ? "mat_truc_tam" : "mat_suong_lang_nha";
            if (mobLevel <= 8) return "mat_truc_tam";
            if (mobLevel <= 11) return x >= 85f ? "mat_van_thach" : "mat_phong_duc";
            if (mobLevel <= 14) return "mat_doat_mach_lenh_bai";
            if (mobLevel <= 17) return "mat_xich_nham_khoang";
            return "mat_manh_co_an";
        }

        private void ResolveReferences()
        {
            if (combat == null) combat = GetComponent<BambooProbeCombatSession>() ?? FindAnyObjectByType<BambooProbeCombatSession>();
            if (economy == null) economy = GetComponent<ArenaEconomySession>() ?? FindAnyObjectByType<ArenaEconomySession>();
            if (motor == null) motor = GetComponent<BambooProbeMotor>() ?? FindAnyObjectByType<BambooProbeMotor>();
            if (audioPresenter == null) audioPresenter = GetComponent<ArenaAudioPresenter>() ?? FindAnyObjectByType<ArenaAudioPresenter>();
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
