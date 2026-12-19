using HuyenLo.Probes.Presentation;
using HuyenLo.Probes.Simulation;
using UnityEngine;

namespace HuyenLo.Probes
{
    // Offline automation feeds the existing targeting, combat, bag and pickup services.
    public sealed partial class BambooProbeInput
    {
        public const float SupplyInterval = .4f;
        public int AutoHpPercent { get; set; }
        public int AutoMpPercent { get; set; }
        public bool AutoFood { get; set; }
        public bool ShowPickupRadius { get; set; }
        public bool HuntLinhBienPriority { get; set; }
        public const float HuntRadius = 3.5f;
        public bool Hunting { get; private set; }
        public string HuntSpecies { get; private set; }
        public Vector2 HuntCenter { get; private set; }

        private GroundLootSession huntLoot;
        private ArenaFeedbackFxPresenter huntFx;
        private BambooProbeCamera huntCamera;
        private int huntIndex = -1, avoidIndex = -1;
        private float nextSupply, nextHunt, blockedSince, avoidUntil, nextHuntToastAt, nextLinhBienScanAt, nextRepositionAt;
        private bool looting;

        private void ShowThrottledHuntToast(string message)
        {
            if (Time.unscaledTime < nextHuntToastAt) return;
            nextHuntToastAt = Time.unscaledTime + 8f;
            uiRouter?.ShowToast(false, message);
        }

        public void StartHunt(string species)
        {
            if (combat == null || !combat.CombatEnabled || combat.InPractice || combat.PlayerHP <= 0 ||
                !combat.CanAttackWithWeapon || !combat.SkillUnlocked(combat.SelectedSkill))
            {
                uiRouter?.ShowToast(false, "Hãy trang bị vũ khí và chọn một chiêu đã học trước khi bật Auto.");
                return;
            }
            if (!string.IsNullOrEmpty(species) && combat.Mobs != null)
            {
                for (int i = 0; i < combat.Mobs.Length; i++)
                {
                    var def = combat.Mobs[i].view?.Definition;
                    if (def != null && def.id == species && def.boss)
                    {
                        uiRouter?.ShowToast(false, "Auto không hỗ trợ tự đánh Thủ lĩnh (Boss).");
                        return;
                    }
                }
            }
            bool hasNonBossTarget = false;
            if (combat.Mobs != null)
            {
                for (int i = 0; i < combat.Mobs.Length; i++)
                {
                    var def = combat.Mobs[i].view?.Definition;
                    if (def == null || def.boss || def.dummy) continue;
                    if (string.IsNullOrEmpty(species) || def.id == species) { hasNonBossTarget = true; break; }
                }
            }
            if (!hasNonBossTarget)
            {
                uiRouter?.ShowToast(false, "Khu vực này không có quái thường phù hợp để Auto.");
                return;
            }
            StopAutoAttack();
            uiRouter?.CancelWorldApproach();
            uiRouter?.ClearNpcFocus();
            uiRouter?.ClearDropFocus();
            uiRouter?.ClearInteractableFocus();
            combat.ClearFocus();
            combat.SetWorldFocusActive(false);
            if (huntLoot == null) huntLoot = GetComponent<GroundLootSession>();
            if (huntFx == null) huntFx = FindAnyObjectByType<ArenaFeedbackFxPresenter>();
            if (huntCamera == null) huntCamera = FindAnyObjectByType<BambooProbeCamera>();
            HuntCenter = motor.Position;
            HuntSpecies = string.IsNullOrEmpty(species) ? null : species;
            huntIndex = avoidIndex = -1;
            nextHunt = Time.time;
            nextHuntToastAt = 0f;
            nextLinhBienScanAt = 0f;
            nextRepositionAt = 0f;
            looting = HasOwnDropInHuntRadius();
            Hunting = true;
        }

        public void StopHunt()
        {
            if (!Hunting) return;
            Hunting = false;
            HuntSpecies = null;
            combat.ClearFocus();
            motor.ClearInput();
        }

        public void TickSupplies()
        {
            if (AutoHpPercent == 0 && AutoMpPercent == 0 && !AutoFood) return;
            if (economy == null || combat == null || combat.InPractice || combat.PlayerHP <= 0 ||
                Time.time < nextSupply || !combat.CombatEnabled) return;
            nextSupply = Time.time + SupplyInterval;
            if (combat.PlayerHP * 100 < combat.MaxHP * AutoHpPercent && economy.HpPotionCooldownRemaining <= 0)
                economy.TryQuickHpPotion();
            if (combat.PlayerMP * 100 < combat.MaxMP * AutoMpPercent && economy.MpPotionCooldownRemaining <= 0)
                economy.TryQuickMpPotion();
            if (AutoFood && economy.FoodRemainingSeconds <= 0) economy.TryQuickFood();
        }

        private bool JumpTo(Vector2 feet, int facing)
        {
            if ((motor.Position - feet).sqrMagnitude < .05f) return true;
            Vector2 origin = motor.Position;
            if (!motor.PlaceOnGround(feet, facing, resetCombat: false)) return false;
            huntFx?.PlayMist(origin);
            huntFx?.PlayMist(motor.Position);
            if ((origin - motor.Position).sqrMagnitude > 16) huntCamera?.SnapAfterTeleport(motor.Position);
            return true;
        }

        private bool HasOwnDropInHuntRadius()
        {
            if (huntLoot == null) return false;
            var entries = huntLoot.Container.Entries;
            float maxDistSqr = HuntRadius * HuntRadius;
            for (int i = 0; i < entries.Count; i++)
            {
                var drop = entries[i];
                if (drop.OwnerId == GroundLootSession.LocalPlayerActorId &&
                    (drop.Position - HuntCenter).sqrMagnitude <= maxDistSqr)
                    return true;
            }
            return false;
        }

        private bool CollectHuntLoot()
        {
            if (huntLoot == null) return false;
            var entries = huntLoot.Container.Entries;
            float huntDistSqr = HuntRadius * HuntRadius;
            float pickupDistSqr = huntLoot.Container.PickupRange * huntLoot.Container.PickupRange;
            for (int i = 0; i < entries.Count; i++)
            {
                var drop = entries[i];
                if (drop.OwnerId != GroundLootSession.LocalPlayerActorId ||
                    (drop.Position - HuntCenter).sqrMagnitude > huntDistSqr) continue;
                if (!huntLoot.IsDropLanded(drop)) return true;
                if ((drop.Position - motor.Position).sqrMagnitude > pickupDistSqr &&
                    !JumpTo(drop.Position, motor.Facing)) continue;
                if (huntLoot.TryPickup(drop.DropId, out var message)) return true;
                if (economy.Bag.EmptySlots == 0)
                {
                    ShowThrottledHuntToast("Túi đầy · không thể nhặt thêm (" + message + ")");
                    continue;
                }
            }
            return false;
        }

        private bool IsMobInSkillRange(int index)
        {
            if (combat == null || combat.Mobs == null || index < 0 || index >= combat.Mobs.Length) return false;
            var m = combat.Mobs[index];
            if (m.hp <= 0 || m.view == null || m.state == BambooProbeCombatSession.MobState.Return) return false;
            return combat.SkillTargetBlock(index, combat.SelectedSkill).Length == 0;
        }

        // Rarity changes priority only inside the selected species.
        public static bool HuntEligible(bool speciesMatches, bool rare, bool huntRare) =>
            speciesMatches && (!rare || huntRare);

        // Approach from the current side when there is room on the target's lane.
        public static int HuntFacing(float playerX, float x, Vector2 lane, float gap)
        {
            if (x - lane.x < gap) return -1;
            return playerX > x && lane.y - x >= gap ? -1 : 1;
        }

        private int FindLinhBienMob()
        {
            if (combat == null || combat.Mobs == null) return -1;
            int anyBest = -1;
            float anyDist = float.PositiveInfinity;
            for (int i = 0; i < combat.Mobs.Length; i++)
            {
                var m = combat.Mobs[i];
                if (m.hp <= 0 || m.view == null || !m.IsLinhBien || m.state == BambooProbeCombatSession.MobState.Return ||
                    (i == avoidIndex && Time.time < avoidUntil)) continue;
                var def = m.view.Definition;
                if (def == null || def.boss || def.dummy) continue;
                float dist = (m.position - motor.Position).sqrMagnitude;
                if (!HuntEligible(HuntSpecies == null || def.id == HuntSpecies, m.IsLinhBien, HuntLinhBienPriority)) continue;
                if (dist < anyDist)
                {
                    anyDist = dist;
                    anyBest = i;
                }
            }
            return anyBest;
        }

        private bool TeleportToHuntTarget(int targetIndex)
        {
            var target = combat.Mobs[targetIndex];
            float gap = combat.PlayerClass == 2 ? 1.8f : .75f;
            float x = target.IsFlying ? target.home.x : target.position.x;
            int facing = HuntFacing(motor.Position.x, x, target.walkX, gap);
            var feet = new Vector2(Mathf.Clamp(x - facing * gap, target.walkX.x, target.walkX.y), target.home.y);
            if (!JumpTo(feet, facing))
            {
                avoidIndex = targetIndex;
                avoidUntil = Time.time + 2f;
                return false;
            }
            huntIndex = targetIndex;
            blockedSince = Time.time;
            HuntCenter = motor.Position;
            nextHunt = Time.time + .22f;
            return true;
        }

        private int NextMob()
        {
            if (HuntLinhBienPriority)
            {
                int linhIdx = FindLinhBienMob();
                if (linhIdx >= 0) return linhIdx;
            }
            float best = float.PositiveInfinity;
            int index = -1;
            for (int i = 0; i < combat.Mobs.Length; i++)
            {
                var m = combat.Mobs[i];
                if (m.hp <= 0 || m.view == null || m.state == BambooProbeCombatSession.MobState.Return ||
                    (i == avoidIndex && Time.time < avoidUntil)) continue;
                var def = m.view.Definition;
                if (def == null || def.boss || def.dummy) continue;
                if (!HuntEligible(HuntSpecies == null || def.id == HuntSpecies, m.IsLinhBien, HuntLinhBienPriority)) continue;
                float dist = (m.position - motor.Position).sqrMagnitude;
                if (dist >= best) continue;
                best = dist;
                index = i;
            }
            return index;
        }

        public void TickHunt(bool yieldToManualInput = false)
        {
            if (!Hunting) return;
            if (combat == null || combat.PlayerHP <= 0 || combat.InPractice || !combat.CombatEnabled)
            { StopHunt(); return; }
            if (yieldToManualInput) return;
            if (!combat.CanAttackWithWeapon || !combat.SkillUnlocked(combat.SelectedSkill))
            {
                ShowThrottledHuntToast("Auto tạm chờ · Hãy trang bị vũ khí và chọn chiêu đã học.");
                return;
            }
            if (Time.time < nextHunt || combat.PlayerActing || combat.Pending) return;
            nextHunt = Time.time + .12f;

            if (huntIndex >= 0)
            {
                bool invalidTarget = huntIndex >= combat.Mobs.Length ||
                    combat.Mobs[huntIndex].hp <= 0 ||
                    combat.Mobs[huntIndex].view?.Definition == null ||
                    combat.Mobs[huntIndex].view.Definition.boss ||
                    (HuntSpecies != null && combat.Mobs[huntIndex].view.Definition.id != HuntSpecies) ||
                    (combat.Mobs[huntIndex].IsLinhBien && !HuntLinhBienPriority);
                if (invalidTarget)
                {
                    if (huntIndex < combat.Mobs.Length && combat.Mobs[huntIndex].hp <= 0)
                        HuntCenter = combat.Mobs[huntIndex].position;
                    huntIndex = -1;
                    combat.ClearFocus();
                    if (HasOwnDropInHuntRadius())
                    {
                        looting = true;
                        nextHunt = Time.time + GroundLootSession.DropLandDelaySeconds;
                        return;
                    }
                    looting = false;
                }
            }

            if (looting && CollectHuntLoot()) return;
            looting = false;

            if (HuntLinhBienPriority &&
                (huntIndex < 0 || huntIndex >= combat.Mobs.Length || !combat.Mobs[huntIndex].IsLinhBien) &&
                (huntIndex < 0 || Time.time >= nextLinhBienScanAt))
            {
                nextLinhBienScanAt = Time.time + 0.25f;
                int linhIdx = FindLinhBienMob();
                if (linhIdx >= 0)
                {
                    if (IsMobInSkillRange(linhIdx) || TeleportToHuntTarget(linhIdx))
                    {
                        huntIndex = linhIdx;
                        blockedSince = Time.time;
                        combat.Select(huntIndex);
                        ShowThrottledHuntToast("Phát hiện Linh Biến · Tự dịch chuyển săn ngay!");
                    }
                    else
                    {
                        huntIndex = -1;
                    }
                    return;
                }
            }

            if (huntIndex < 0)
            {
                int nextIdx = NextMob();
                if (nextIdx < 0) { nextHunt = Time.time + .4f; return; }
                if (IsMobInSkillRange(nextIdx))
                {
                    huntIndex = nextIdx;
                    blockedSince = Time.time;
                }
                else if (!TeleportToHuntTarget(nextIdx))
                {
                    huntIndex = -1;
                    return;
                }
            }

            float cd = combat.Cooldown;
            if (cd > 0)
            {
                nextHunt = Time.time + Mathf.Min(cd, 0.20f);
                return;
            }
            if (combat.PlayerMP < BambooProbeCombatSession.Skills[combat.SelectedSkill].mp && !combat.UnlimitedMP)
            {
                if (Time.time - blockedSince > 2f)
                    ShowThrottledHuntToast("Auto tạm chờ hồi linh lực · Dùng [7] hoặc đổi chiêu.");
                return;
            }
            if (combat.Focus != huntIndex || combat.Selection != BambooProbeCombatSession.FocusMode.Explicit)
                combat.Select(huntIndex);
            if (combat.TryAutoExecute(false))
            {
                blockedSince = Time.time;
                return;
            }

            string blockReason = combat.SkillTargetBlock(huntIndex, combat.SelectedSkill);
            if ((blockReason == "Ngoài tầm" || blockReason == "Lệch tầng cận chiến") && Time.time >= nextRepositionAt)
            {
                nextRepositionAt = Time.time + 0.55f;
                if (TeleportToHuntTarget(huntIndex)) return;
            }
            if (Time.time - blockedSince > 1.4f)
            {
                avoidIndex = huntIndex;
                avoidUntil = Time.time + 2f;
                huntIndex = -1;
            }
        }
    }
}
