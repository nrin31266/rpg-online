using System;
using System.Collections.Generic;
using UnityEngine;

namespace HuyenLo.Gameplay.Domain
{
    public enum WorldInteractableKind
    {
        EdgeExit = 0,
        SpecialGate = 1,
        SafeAnchor = 2,
        QuestProp = 3,
        Chest = 4
    }

    public sealed class WorldInteractableDef
    {
        public string id;
        public WorldInteractableKind kind;
        public string displayName;
        public Vector2 position;
        public float interactRange = 2.0f;
        public string targetMapId;
        public Vector2 targetAnchorPosition;
        public int requiredMinLevel = 1;
        public string requiredCompletedQuestId;
        public string requiredActiveQuestId;
        public string rewardItemId;
        public int rewardQuantity;
        public int rewardGold;
        public bool grantsSafeHeal;
    }

    public sealed class WorldInteractableRuntimeState
    {
        public string id;
        public bool claimed;
        public int activatedCount;
    }

    public sealed class InteractOutcome
    {
        public bool success;
        public bool blocked;
        public string reason;
        public WorldInteractableKind kind;
        public string interactableId;
        public string teleportMapId;
        public Vector2 teleportPosition;
        public string boundSafeAnchorId;
        public Vector2 boundSafePosition;
        public bool safeHealApplied;
        public string grantedItemId;
        public int grantedQuantity;
        public int grantedGold;
        public string questPropTriggeredId;
    }

    /// <summary>
    /// Pure C# registry and interaction evaluator for EdgeExit, SpecialGate, SafeAnchor, QuestProp, and Chest objects.
    /// </summary>
    public sealed class WorldInteractableRegistry
    {
        public const float DefaultInteractRange = 2.0f;

        private readonly Dictionary<string, WorldInteractableDef> definitions = new Dictionary<string, WorldInteractableDef>();
        private readonly Dictionary<string, WorldInteractableRuntimeState> states = new Dictionary<string, WorldInteractableRuntimeState>();

        public void Register(WorldInteractableDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.id))
                throw new ArgumentException("WorldInteractableDef and id must be non-empty.");

            definitions[def.id] = def;
            if (!states.ContainsKey(def.id))
            {
                states[def.id] = new WorldInteractableRuntimeState { id = def.id };
            }
        }

        public WorldInteractableDef GetDefinition(string id)
            => !string.IsNullOrEmpty(id) && definitions.TryGetValue(id, out var def) ? def : null;

        public WorldInteractableRuntimeState GetState(string id)
            => !string.IsNullOrEmpty(id) && states.TryGetValue(id, out var state) ? state : null;

        public bool EvaluateInteraction(
            string id,
            Vector2 actorPos,
            int playerLevel,
            Func<string, bool> isQuestCompleted,
            Func<string, bool> isQuestActive,
            out InteractOutcome outcome)
        {
            outcome = new InteractOutcome { interactableId = id };

            if (string.IsNullOrEmpty(id) || !definitions.TryGetValue(id, out var def))
            {
                outcome.reason = "Đối tượng tương tác không tồn tại";
                return false;
            }

            outcome.kind = def.kind;
            var state = states[id];

            float maxRange = def.interactRange > 0f ? def.interactRange : DefaultInteractRange;
            if (Vector2.Distance(actorPos, def.position) > maxRange)
            {
                outcome.reason = "Quá xa để tương tác";
                return false;
            }

            if (playerLevel < def.requiredMinLevel)
            {
                outcome.blocked = true;
                outcome.reason = $"Cần đạt Lv.{def.requiredMinLevel}";
                return false;
            }

            if (!string.IsNullOrEmpty(def.requiredCompletedQuestId) &&
                !(isQuestCompleted?.Invoke(def.requiredCompletedQuestId) ?? false))
            {
                outcome.blocked = true;
                outcome.reason = $"Cần hoàn thành nhiệm vụ {def.requiredCompletedQuestId}";
                return false;
            }

            if (!string.IsNullOrEmpty(def.requiredActiveQuestId) &&
                !(isQuestActive?.Invoke(def.requiredActiveQuestId) ?? false))
            {
                outcome.blocked = true;
                outcome.reason = $"Cần đang thực hiện nhiệm vụ {def.requiredActiveQuestId}";
                return false;
            }

            switch (def.kind)
            {
                case WorldInteractableKind.EdgeExit:
                case WorldInteractableKind.SpecialGate:
                    state.activatedCount++;
                    outcome.success = true;
                    outcome.teleportMapId = def.targetMapId;
                    outcome.teleportPosition = def.targetAnchorPosition;
                    return true;

                case WorldInteractableKind.SafeAnchor:
                    state.activatedCount++;
                    outcome.success = true;
                    outcome.boundSafeAnchorId = def.id;
                    outcome.boundSafePosition = def.position;
                    outcome.safeHealApplied = def.grantsSafeHeal;
                    return true;

                case WorldInteractableKind.Chest:
                    if (state.claimed)
                    {
                        outcome.blocked = true;
                        outcome.reason = "Rương đã được mở trước đó";
                        return false;
                    }
                    state.claimed = true;
                    state.activatedCount++;
                    outcome.success = true;
                    outcome.grantedItemId = def.rewardItemId;
                    outcome.grantedQuantity = def.rewardQuantity;
                    outcome.grantedGold = def.rewardGold;
                    return true;

                case WorldInteractableKind.QuestProp:
                    state.activatedCount++;
                    outcome.success = true;
                    outcome.questPropTriggeredId = def.id;
                    outcome.grantedItemId = def.rewardItemId;
                    outcome.grantedQuantity = def.rewardQuantity;
                    return true;

                default:
                    outcome.reason = "Loại tương tác không hợp lệ";
                    return false;
            }
        }
    }
}
