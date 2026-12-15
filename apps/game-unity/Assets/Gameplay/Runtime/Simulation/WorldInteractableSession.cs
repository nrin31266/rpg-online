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
        public string zoneId;
        public WorldInteractableKind kind;
        public string displayName;
        public Transform anchor;
        public Collider2D gateBlocker;
        public string destinationZoneId;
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
        [SerializeField] private GroundLootSession lootSession;
        [SerializeField] private ArenaMockZoneManager zoneManager;
        [SerializeField] private ArenaAudioPresenter audioPresenter;
        [SerializeField] private ArenaFeedbackFxPresenter feedbackFx;

        private readonly Dictionary<string, WorldInteractableAnchor> anchorById =
            new Dictionary<string, WorldInteractableAnchor>(StringComparer.Ordinal);
        private HuyenLo.Probes.UI.ArenaUiRouter uiRouter;
        private float nextEdgeBounceAt;
        private string arrivalExit;

        // Use map-local feet positions. The east step in Vân Khê is only 3u
        // wide, so arrivals stand on the pharmacy floor just inside it.
        public static Vector2 ExitFeet(string id, Vector2 feet) =>
            id == "exit_xnc_to_coan" ? new Vector2(191.25f, 11.25f) : feet;

        public static Vector2 ArrivalFeet(string id, Vector2 feet, bool west)
        {
            if (id == "exit_vk_to_shn") return new Vector2(59.25f, 5.25f);
            float inset = id == "exit_xnc_to_coan" ? 3.75f : 3f;
            return feet + (west ? Vector2.right : Vector2.left) * inset;
        }

        public static bool InsideExit(Vector2 pos, Vector2 feet) =>
            Mathf.Abs(pos.x - feet.x) <= 0.42f && pos.y >= feet.y - 1.2f && pos.y <= feet.y + 2.8f;

        public void GuardArrival(Vector2 feet)
        {
            arrivalExit = null;
            if (anchors == null) return;
            foreach (var entry in anchors)
                if (entry != null && entry.kind == WorldInteractableKind.EdgeExit &&
                    entry.zoneId == ActiveZoneId && entry.anchor != null && InsideExit(feet, entry.anchor.position))
                {
                    arrivalExit = entry.id;
                    break;
                }
        }

        public WorldInteractableRegistry Registry { get; } = new WorldInteractableRegistry();
        public IReadOnlyList<WorldInteractableAnchor> Anchors => anchors;
        public string ActiveZoneId { get; private set; } = ArenaMockZoneManager.SandboxZoneId;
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
            if (lootSession == null) lootSession = GetComponent<GroundLootSession>() ?? FindAnyObjectByType<GroundLootSession>();
            if (zoneManager == null) zoneManager = GetComponent<ArenaMockZoneManager>() ?? FindAnyObjectByType<ArenaMockZoneManager>();
            if (audioPresenter == null) audioPresenter = GetComponent<ArenaAudioPresenter>() ?? FindAnyObjectByType<ArenaAudioPresenter>();
            if (feedbackFx == null) feedbackFx = GetComponent<ArenaFeedbackFxPresenter>() ?? FindAnyObjectByType<ArenaFeedbackFxPresenter>();
            if (uiRouter == null) uiRouter = FindAnyObjectByType<HuyenLo.Probes.UI.ArenaUiRouter>();
        }

        private void FixedUpdate()
        {
            ResolveDependencies();
            if (motor == null || combat == null || combat.PlayerHP <= 0 || zoneManager == null) return;
            if (arrivalExit != null && TryGetDef(arrivalExit, out var exit) &&
                !InsideExit(motor.Position, exit.position)) arrivalExit = null;
            if (Time.unscaledTime < zoneManager.TransitionGraceUntil || Time.unscaledTime < nextEdgeBounceAt) return;
            if ((combat != null && combat.Pending) || (uiRouter != null && uiRouter.HasPendingWorldApproach)) return;
            if (anchors == null || anchors.Count == 0) return;

            Vector2 pos = motor.Position;
            for (int i = 0; i < anchors.Count; i++)
            {
                var entry = anchors[i];
                if (entry == null || entry.kind != WorldInteractableKind.EdgeExit || string.IsNullOrEmpty(entry.id)) continue;
                if (!IsAnchorActiveInCurrentZone(entry.id)) continue;
                if (!TryGetDef(entry.id, out var def)) continue;

                if (entry.id != arrivalExit && InsideExit(pos, def.position))
                {
                    if (!TryInteract(entry.id, out string msg))
                    {
                        var bounds = zoneManager.CurrentCameraBounds;
                        float dir = bounds != null && def.position.x < bounds.bounds.center.x ? 1f : -1f;
                        motor.PlaceOnGround(new Vector2(def.position.x + dir * 1.15f, def.position.y + 0.1f), resetCombat: false);
                        nextEdgeBounceAt = Time.unscaledTime + 1.0f;
                        uiRouter?.ShowToast(false, msg);
                    }
                    break;
                }
            }
        }

        public bool IsAnchorActiveInCurrentZone(string id)
        {
            if (string.IsNullOrEmpty(id) || !anchorById.TryGetValue(id, out var entry) || entry == null)
                return false;
            return string.IsNullOrEmpty(entry.zoneId) || string.Equals(entry.zoneId, ActiveZoneId, StringComparison.Ordinal);
        }

        public void SetActiveZone(string zoneId)
        {
            ActiveZoneId = string.IsNullOrEmpty(zoneId) ? ArenaMockZoneManager.SandboxZoneId : zoneId;
            if (anchors == null) return;
            for (int i = 0; i < anchors.Count; i++)
                SyncGateBlockerState(anchors[i]);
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

        private void SyncGateBlockerState(WorldInteractableAnchor entry)
        {
            if (entry == null || entry.kind != WorldInteractableKind.SpecialGate || entry.gateBlocker == null)
                return;

            bool activeInZone = string.IsNullOrEmpty(entry.zoneId) || string.Equals(entry.zoneId, ActiveZoneId, StringComparison.Ordinal);
            bool unlocked = entry.devForceUnlocked || (zoneManager != null && zoneManager.DevUnlockAllExits);
            entry.gateBlocker.enabled = activeInZone && !unlocked;
        }

        public void SyncAllGates()
        {
            if (anchors == null) return;
            for (int i = 0; i < anchors.Count; i++)
                SyncGateBlockerState(anchors[i]);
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

            if (zoneManager != null && zoneManager.DevUnlockAllExits)
                return true;

            if (entry.gateBlocker != null)
                return !entry.gateBlocker.enabled;

            return entry.devForceUnlocked;
        }

        public void DevToggleGate(string gateId, bool unlocked)
        {
            if (string.IsNullOrEmpty(gateId) || !anchorById.TryGetValue(gateId, out var entry))
                return;

            ResolveDependencies();
            entry.devForceUnlocked = unlocked;
            if (entry.gateBlocker != null)
                entry.gateBlocker.enabled = IsAnchorActiveInCurrentZone(entry.id) && !unlocked;

            Vector2 pos = entry.anchor != null ? (Vector2)entry.anchor.position : Vector2.zero;
            feedbackFx?.PlayMp(pos);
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
                if (entry.kind == WorldInteractableKind.SafeAnchor || entry.kind == WorldInteractableKind.EdgeExit) continue;
                if (!IsAnchorActiveInCurrentZone(entry.id)) continue;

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
            if (!IsAnchorActiveInCurrentZone(id))
            {
                message = "Đối tượng không ở khu vực hiện tại";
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
            if (entry.kind == WorldInteractableKind.EdgeExit && entry.id == arrivalExit)
            {
                message = "Hãy bước ra khỏi lối đi trước khi quay lại.";
                return false;
            }
            int playerLevel = combat != null ? combat.PlayerLevel : 1;
            bool devBypass = entry.devForceUnlocked || (zoneManager != null && zoneManager.DevUnlockAllExits);
            int effectiveLevel = devBypass ? Math.Max(playerLevel, def.requiredMinLevel) : playerLevel;

            bool IsCompleted(string qId) => devBypass || (questSession != null && questSession.Machine.IsQuestCompleted(qId));
            bool IsActive(string qId) => devBypass || (questSession != null && questSession.Machine.IsQuestActive(qId));

            if (!Registry.EvaluateInteraction(id, actorPos, effectiveLevel, IsCompleted, IsActive, out var outcome))
            {
                message = outcome.reason;
                return false;
            }

            switch (outcome.kind)
            {
                case WorldInteractableKind.SafeAnchor:
                    BoundSafeAnchorId = outcome.boundSafeAnchorId;
                    BoundSafePosition = outcome.boundSafePosition;
                    if (outcome.safeHealApplied && combat != null && combat.PlayerHP > 0)
                        combat.HealPlayer(combat.MaxHP, combat.MaxMP);
                    message = $"Đã ghi nhận mốc khôi phục an toàn: {def.displayName}";
                    break;

                case WorldInteractableKind.Chest:
                    economy?.GrantQuestReward(0, outcome.grantedGold, outcome.grantedItemId, outcome.grantedQuantity, def.position);
                    message = $"Đã mở {def.displayName}";
                    feedbackFx?.PlayQuestSparkle(def.position);
                    audioPresenter?.PlayPickupLoot();
                    break;

                case WorldInteractableKind.QuestProp:
                    if (id == "HV_Q2_SupplyRack" && lootSession != null)
                    {
                        bool alreadyOwned = economy != null && economy.CountItem("q_vai_boc_chuoi") > 0;
                        bool alreadyOnGround = false;
                        var entries = lootSession.Container.Entries;
                        for (int i = 0; i < entries.Count; i++)
                        {
                            if (entries[i].TemplateId == "q_vai_boc_chuoi") { alreadyOnGround = true; break; }
                        }
                        if (!alreadyOwned && !alreadyOnGround)
                            lootSession.SpawnQuestDrop(def.position + Vector2.left * 0.6f, "q_vai_boc_chuoi", 1, "Q2");
                        message = "Đã tìm thấy Vải Bọc Chuôi — bấm [E] để nhặt!";
                    }
                    else if (id.StartsWith("SealPlacement_", StringComparison.Ordinal))
                    {
                        int bit = id == "SealPlacement_1" ? 1 : id == "SealPlacement_2" ? 2 : id == "SealPlacement_3" ? 4 : 0;
                        string shardId = id == "SealPlacement_1" ? "q_manh_tran_an_1" : id == "SealPlacement_2" ? "q_manh_tran_an_2" : "q_manh_tran_an_3";
                        bool alreadyPlaced = bit != 0 && questSession != null && (questSession.Machine.Q11PlacedSealsMask & bit) != 0;
                        if (alreadyPlaced)
                        {
                            message = $"{def.displayName} đã được khai mở!";
                            feedbackFx?.PlayQuestSparkle(def.position);
                            audioPresenter?.PlayUiClick();
                            return false;
                        }
                        if (!devBypass && economy != null && economy.CountItem(shardId) <= 0)
                        {
                            message = "Cần rèn Mảnh Trấn Ấn tại Thợ Rèn Bách Luyện trước!";
                            return false;
                        }
                        economy?.ConsumeQuestItem(shardId, 1);
                        message = $"Đã khảm Mảnh Trấn Ấn & khai mở {def.displayName}!";
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(outcome.grantedItemId) && outcome.grantedQuantity > 0)
                            economy?.GrantQuestReward(0, 0, outcome.grantedItemId, outcome.grantedQuantity, def.position);
                        message = $"Đã kiểm tra {def.displayName}";
                    }
                    feedbackFx?.PlayQuestSparkle(def.position);
                    audioPresenter?.PlayUiClick();
                    break;

                case WorldInteractableKind.SpecialGate:
                    if (!string.IsNullOrEmpty(entry.destinationZoneId))
                    {
                        Vector2 gateDest = entry.destinationPos != Vector2.zero ? entry.destinationPos : outcome.teleportPosition;
                        var zm = zoneManager != null ? zoneManager : FindAnyObjectByType<ArenaMockZoneManager>();
                        if (zm != null)
                        {
                            zm.SwitchZone(entry.destinationZoneId, gateDest != Vector2.zero ? (Vector2?)gateDest : null);
                            message = $"Vào {def.displayName}";
                            feedbackFx?.PlayMp(def.position);
                            audioPresenter?.PlayUiClick();
                            break;
                        }
                    }
                    bool open = entry.gateBlocker == null || entry.gateBlocker.enabled;
                    if (entry.gateBlocker != null)
                        entry.gateBlocker.enabled = !open;
                    message = open ? $"Đã mở {def.displayName}" : $"Đã đóng {def.displayName}";
                    feedbackFx?.PlayMp(def.position);
                    audioPresenter?.PlayUiClick();
                    break;

                case WorldInteractableKind.EdgeExit:
                    Vector2 dest = entry.destinationPos != Vector2.zero ? entry.destinationPos : outcome.teleportPosition;
                    if (!string.IsNullOrEmpty(entry.destinationZoneId))
                    {
                        var zm = zoneManager != null ? zoneManager : FindAnyObjectByType<ArenaMockZoneManager>();
                        if (zm != null)
                        {
                            zm.SwitchZone(entry.destinationZoneId, dest != Vector2.zero ? (Vector2?)dest : null);
                            message = $"Chuyển khu vực: {def.displayName}";
                            break;
                        }
                    }
                    if (dest != Vector2.zero && motor != null)
                        motor.PlaceOnGround(dest, resetCombat: false);
                    message = $"Chuyển khu vực: {def.displayName}";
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
