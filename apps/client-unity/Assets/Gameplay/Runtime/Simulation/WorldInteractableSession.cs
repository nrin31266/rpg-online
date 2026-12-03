using System;
using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Presentation;
using UnityEngine;

namespace HuyenLo.Probes.Simulation
{
    [Serializable]
    public sealed class WorldInteractableAnchor
    {
        public string id;
        public WorldInteractableKind kind;
        public string displayName;
        public Transform anchor;
        public Collider2D gateBlocker;
        public Vector2 destinationPos;
        public string requiredQuestId;
        public int requiredLevel = 1;
        public string rewardItemId;
        public int rewardQty;
        public int rewardGold;
        public bool grantsSafeHeal = true;
        public float interactRange = WorldInteractableRegistry.DefaultInteractRange;
        public bool devForceUnlocked;
    }

    /// <summary>
    /// Scene authority MonoBehaviour wrapping <see cref="WorldInteractableRegistry"/> for
    /// SafeAnchor, QuestProp, Chest, SpecialGate, and EdgeExit interactions.
    /// </summary>
    public sealed class WorldInteractableSession : MonoBehaviour
    {
        [SerializeField] private List<WorldInteractableAnchor> anchors = new List<WorldInteractableAnchor>();
        [SerializeField] private BambooProbeMotor motor;
        [SerializeField] private BambooProbeCombatSession combat;
        [SerializeField] private ArenaEconomySession economy;
        [SerializeField] private QuestSession questSession;
        [SerializeField] private ArenaAudioPresenter audioPresenter;

        private readonly Dictionary<string, WorldInteractableAnchor> anchorById =
            new Dictionary<string, WorldInteractableAnchor>(StringComparer.Ordinal);

        public WorldInteractableRegistry Registry { get; } = new WorldInteractableRegistry();
        public IReadOnlyList<WorldInteractableAnchor> Anchors => anchors;
        public string BoundSafeAnchorId { get; private set; }
        public Vector2 BoundSafePosition { get; private set; }

        public event Action<string, WorldInteractableKind> OnInteracted;

        private void Awake()
        {
            ResolveDependencies();
            RebuildRegistryFromAnchors();
        }

        private void ResolveDependencies()
        {
            if (motor == null) motor = GetComponent<BambooProbeMotor>() ?? FindAnyObjectByType<BambooProbeMotor>();
            if (combat == null) combat = GetComponent<BambooProbeCombatSession>() ?? FindAnyObjectByType<BambooProbeCombatSession>();
            if (economy == null) economy = GetComponent<ArenaEconomySession>() ?? FindAnyObjectByType<ArenaEconomySession>();
            if (questSession == null) questSession = GetComponent<QuestSession>() ?? FindAnyObjectByType<QuestSession>();
            if (audioPresenter == null) audioPresenter = GetComponent<ArenaAudioPresenter>() ?? FindAnyObjectByType<ArenaAudioPresenter>();
        }

        private void RebuildRegistryFromAnchors()
        {
            anchorById.Clear();
            if (anchors == null) return;

            for (int i = 0; i < anchors.Count; i++)
            {
                var entry = anchors[i];
                if (entry == null || string.IsNullOrEmpty(entry.id)) continue;

                var def = BuildDef(entry);
                anchorById[entry.id] = entry;
                Registry.Register(def);
                SyncGateBlockerState(entry);
            }
        }

        private static WorldInteractableDef BuildDef(WorldInteractableAnchor entry)
        {
            return new WorldInteractableDef
            {
                id = entry.id,
                kind = entry.kind,
                displayName = string.IsNullOrEmpty(entry.displayName) ? entry.id : entry.displayName,
                position = entry.anchor != null ? (Vector2)entry.anchor.position : Vector2.zero,
                interactRange = entry.interactRange > 0f ? entry.interactRange : WorldInteractableRegistry.DefaultInteractRange,
                targetAnchorPosition = entry.destinationPos,
                requiredMinLevel = Math.Max(1, entry.requiredLevel),
                requiredCompletedQuestId = entry.kind == WorldInteractableKind.QuestProp ? null : entry.requiredQuestId,
                requiredActiveQuestId = entry.kind == WorldInteractableKind.QuestProp ? entry.requiredQuestId : null,
                rewardItemId = entry.rewardItemId,
                rewardQuantity = entry.rewardQty,
                rewardGold = entry.rewardGold,
                grantsSafeHeal = entry.grantsSafeHeal
            };
        }

        private static void SyncGateBlockerState(WorldInteractableAnchor entry)
        {
            if (entry == null || entry.kind != WorldInteractableKind.SpecialGate || entry.gateBlocker == null)
                return;

            entry.gateBlocker.enabled = !entry.devForceUnlocked;
        }

        public void RegisterRuntimeAnchor(WorldInteractableAnchor anchor, WorldInteractableDef def)
        {
            if (anchor == null || def == null || string.IsNullOrEmpty(def.id)) return;

            anchor.id = def.id;
            if (string.IsNullOrEmpty(anchor.displayName))
                anchor.displayName = def.displayName;
            if (anchors == null)
                anchors = new List<WorldInteractableAnchor>();

            int existing = anchors.FindIndex(a => a != null && string.Equals(a.id, def.id, StringComparison.Ordinal));
            if (existing >= 0) anchors[existing] = anchor;
            else anchors.Add(anchor);

            anchorById[def.id] = anchor;
            Registry.Register(def);
            SyncGateBlockerState(anchor);
        }

        public bool IsGateOpen(string gateId)
        {
            if (string.IsNullOrEmpty(gateId) || !anchorById.TryGetValue(gateId, out var entry))
                return false;

            if (entry.gateBlocker != null)
                return !entry.gateBlocker.enabled;

            return entry.devForceUnlocked;
        }

        public void DevToggleGate(string gateId, bool unlocked)
        {
            if (string.IsNullOrEmpty(gateId) || !anchorById.TryGetValue(gateId, out var entry))
                return;

            entry.devForceUnlocked = unlocked;
            if (entry.gateBlocker != null)
                entry.gateBlocker.enabled = !unlocked;

            Vector2 pos = entry.anchor != null ? (Vector2)entry.anchor.position : Vector2.zero;
            BambooProbeCombatText.SpawnWorldFeedback(
                pos + Vector2.up * 1.6f,
                unlocked ? "Mở cổng" : "Đóng cổng",
                unlocked ? new Color(0.24f, 0.90f, 0.66f) : new Color(1f, 0.45f, 0.35f));
        }

        public bool TryGetAnchorPosition(string id, out Vector3 worldPos)
        {
            if (!string.IsNullOrEmpty(id))
            {
                if (anchorById.TryGetValue(id, out var entry) && entry.anchor != null)
                {
                    worldPos = entry.anchor.position;
                    return true;
                }

                var def = Registry.GetDefinition(id);
                if (def != null)
                {
                    worldPos = new Vector3(def.position.x, def.position.y, 0f);
                    return true;
                }
            }

            worldPos = default;
            return false;
        }

        public bool TryGetDef(string id, out WorldInteractableDef def)
        {
            def = null;
            if (string.IsNullOrEmpty(id))
                return false;

            def = Registry.GetDefinition(id);
            if (def == null)
                return false;

            if (anchorById.TryGetValue(id, out var entry) && entry.anchor != null)
                def.position = entry.anchor.position;

            return true;
        }

        public WorldInteractableDef FindNearestInteractable(Vector2 pos)
        {
            if (anchors == null) return null;

            WorldInteractableDef best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < anchors.Count; i++)
            {
                var entry = anchors[i];
                if (entry == null || string.IsNullOrEmpty(entry.id)) continue;

                var def = Registry.GetDefinition(entry.id);
                if (def == null) continue;

                if (entry.anchor != null)
                    def.position = entry.anchor.position;

                float range = def.interactRange > 0f ? def.interactRange : WorldInteractableRegistry.DefaultInteractRange;
                float distSq = (def.position - pos).sqrMagnitude;
                if (distSq <= range * range && distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = def;
                }
            }

            return best;
        }

        public bool TryInteractNearest(out string message)
        {
            ResolveDependencies();
            Vector2 pos = motor != null ? motor.Position : (Vector2)transform.position;
            var nearest = FindNearestInteractable(pos);
            if (nearest == null)
            {
                message = "Không có vật thể tương tác gần đây";
                return false;
            }

            return TryInteract(nearest.id, out message);
        }

        public bool TryInteract(string id, out string message)
        {
            ResolveDependencies();
            if (string.IsNullOrEmpty(id) || !anchorById.TryGetValue(id, out var entry))
            {
                message = "Đối tượng tương tác không tồn tại";
                return false;
            }

            var def = Registry.GetDefinition(id);
            if (def == null)
            {
                message = "Thiếu định nghĩa tương tác";
                return false;
            }

            if (entry.anchor != null)
                def.position = entry.anchor.position;

            Vector2 actorPos = motor != null ? motor.Position : (Vector2)transform.position;
            int playerLevel = combat != null ? combat.PlayerLevel : 1;
            int effectiveLevel = entry.devForceUnlocked ? Math.Max(playerLevel, def.requiredMinLevel) : playerLevel;

            bool IsCompleted(string qId) => entry.devForceUnlocked || (questSession != null && questSession.Machine.IsQuestCompleted(qId));
            bool IsActive(string qId) => entry.devForceUnlocked || (questSession != null && questSession.Machine.IsQuestActive(qId));

            if (!Registry.EvaluateInteraction(id, actorPos, effectiveLevel, IsCompleted, IsActive, out var outcome))
            {
                message = outcome.reason;
                if (outcome.blocked)
                {
                    BambooProbeCombatText.SpawnWorldFeedback(
                        def.position + Vector2.up * 1.4f,
                        outcome.reason,
                        new Color(1f, 0.45f, 0.3f));
                }
                return false;
            }

            switch (outcome.kind)
            {
                case WorldInteractableKind.SafeAnchor:
                    BoundSafeAnchorId = outcome.boundSafeAnchorId;
                    BoundSafePosition = outcome.boundSafePosition;
                    if (outcome.safeHealApplied && combat != null && combat.PlayerHP > 0)
                        combat.HealPlayer(combat.MaxHP, combat.MaxMP);
                    message = $"Đã lưu điểm hồi sinh: {def.displayName}";
                    BambooProbeCombatText.SpawnWorldFeedback(def.position + Vector2.up * 1.4f, "Hồi phục & Lưu điểm", new Color(0.24f, 0.90f, 0.66f));
                    audioPresenter?.PlayUiClick();
                    break;

                case WorldInteractableKind.Chest:
                    economy?.GrantQuestReward(0, outcome.grantedGold, outcome.grantedItemId, outcome.grantedQuantity, def.position);
                    message = $"Đã mở {def.displayName}";
                    audioPresenter?.PlayPickupLoot();
                    break;

                case WorldInteractableKind.QuestProp:
                    if (!string.IsNullOrEmpty(outcome.grantedItemId) && outcome.grantedQuantity > 0)
                        economy?.GrantQuestReward(0, 0, outcome.grantedItemId, outcome.grantedQuantity, def.position);
                    message = $"Đã kiểm tra {def.displayName}";
                    BambooProbeCombatText.SpawnWorldFeedback(def.position + Vector2.up * 1.4f, def.displayName, new Color(1f, 0.88f, 0.40f));
                    audioPresenter?.PlayUiClick();
                    break;

                case WorldInteractableKind.SpecialGate:
                    bool open = entry.gateBlocker == null || entry.gateBlocker.enabled;
                    if (entry.gateBlocker != null)
                        entry.gateBlocker.enabled = !open;
                    message = open ? $"Đã mở {def.displayName}" : $"Đã đóng {def.displayName}";
                    BambooProbeCombatText.SpawnWorldFeedback(def.position + Vector2.up * 1.5f, open ? "Mở cổng" : "Đóng cổng", new Color(0.24f, 0.90f, 0.66f));
                    audioPresenter?.PlayUiClick();
                    break;

                case WorldInteractableKind.EdgeExit:
                    Vector2 dest = entry.destinationPos != Vector2.zero ? entry.destinationPos : outcome.teleportPosition;
                    if (dest != Vector2.zero && motor != null)
                        motor.PlaceOnGround(dest, resetCombat: false);
                    message = $"Chuyển khu vực: {def.displayName}";
                    BambooProbeCombatText.SpawnWorldFeedback(def.position + Vector2.up * 1.4f, def.displayName, new Color(0.43f, 0.86f, 1.0f));
                    audioPresenter?.PlayUiClick();
                    break;

                default:
                    message = def.displayName;
                    break;
            }

            OnInteracted?.Invoke(id, outcome.kind);
            return true;
        }
    }
}
