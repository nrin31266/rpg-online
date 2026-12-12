using System;
using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Presentation;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace HuyenLo.Probes.Simulation
{
    /// <summary>
    /// Switches between the main PR #4 Sandbox Arena and 5 docs-matched layered mock maps
    /// (Vân Khê Thôn, Thanh Trúc Viện, Sương Hoa Nguyên, Trúc Ảnh Lâm, Cổ Ấn Cấm Địa)
    /// while preserving player HP, MP, EXP, Inventory, and Quests, and managing F12 Dev & Mock Gameplay mode.
    /// </summary>
    public sealed class ArenaMockZoneManager : MonoBehaviour
    {
        public const string SandboxZoneId = "zone_sandbox";
        public const string VanKheZoneId = "mock_vankhe";
        public const string ThanhTrucVienZoneId = "mock_thanhtrucvien";
        public const string LuanVoDaiZoneId = "mock_luanvodai";
        public const string SuongHoaZoneId = "mock_suonghoa";
        public const string TrucAnhLamZoneId = "mock_trucanhlam";
        public const string BachVanNhaiZoneId = "mock_bachvannhai";
        public const string XichNhamCocZoneId = "mock_xichnhamcoc";
        public const string CoAnCamDiaZoneId = "mock_coancamdia";
        public const float StandardCameraOrthoSize = 5.625f;
        public const float StandardCameraBoundsHeight = 18f;

        [Serializable]
        public struct ZoneNpcPlacement
        {
            public NpcId npcId;
            public Vector2 position;
        }

        [Serializable]
        public sealed class ZoneEntry
        {
            public string zoneId;
            public string displayName;
            public GameObject mapRoot;
            public GameObject spawnRoot;
            public GameObject colliderOverlay;
            public Collider2D cameraBounds;
            public BambooProbeCombatSession.Mob[] mobs;
            public ZoneNpcPlacement[] npcPlacements;
            public Vector2 defaultEntryPos;
            public string leftExitLabel;
            public string rightExitLabel;
        }

        [SerializeField] private ZoneEntry[] zones;
        [SerializeField] private BambooProbeMotor motor;
        [SerializeField] private BambooProbeCombatSession combat;
        [SerializeField] private BambooProbeArena arena;
        [SerializeField] private BambooProbeDebugTools devTools;
        [SerializeField] private ArenaEconomySession economy;
        [SerializeField] private GroundLootSession lootSession;
        [SerializeField] private WorldInteractableSession interactables;
        [SerializeField] private QuestSession questSession;
        [SerializeField] private ArenaFeedbackFxPresenter feedbackFx;
        [SerializeField] private HuyenLo.Probes.UI.ArenaUiRouter uiRouter;
        [SerializeField] private CinemachineConfiner2D confiner;
        [SerializeField] private CinemachineCamera vcam;
        [SerializeField] private BambooProbeCamera probeCamera;
        [SerializeField] private bool startInMockGameplayMode = true;

        public string CurrentZoneId { get; private set; } = VanKheZoneId;
        public string CurrentZoneName { get; private set; } = "Vân Khê Thôn";
        public string CurrentLeftExitLabel { get; private set; } = string.Empty;
        public string CurrentRightExitLabel { get; private set; } = string.Empty;
        public Collider2D CurrentCameraBounds { get; private set; }
        public IReadOnlyList<ZoneEntry> Zones => zones;

        public bool IsMockGameplayMode { get; private set; }
        public bool DevUnlockAllExits { get; set; }
        public float TransitionGraceUntil { get; private set; }
        private bool hasBootedInitialMode;

        public event Action<string, string> OnZoneChanged;

        private void Awake()
        {
            ResolveDependencies();
            if (zones == null || zones.Length == 0) return;

            ZoneEntry initialZone = startInMockGameplayMode
                ? (FindZone(VanKheZoneId) ?? FindZone(SandboxZoneId) ?? zones[0])
                : (FindZone(SandboxZoneId) ?? zones[0]);
            for (int i = 0; i < zones.Length; i++)
            {
                var z = zones[i];
                if (z == null) continue;
                if (z.mapRoot != null)
                {
                    BambooProbeWaterTile.SyncAnimatedTilemaps(z.mapRoot);
                    if (z.colliderOverlay == null)
                    {
                        var overlayTf = z.mapRoot.transform.Find("ColliderOverlay");
                        if (overlayTf != null) z.colliderOverlay = overlayTf.gameObject;
                    }
                }
                bool active = z == initialZone;
                if (z.mapRoot != null) z.mapRoot.SetActive(active);
                if (z.spawnRoot != null) z.spawnRoot.SetActive(active);
            }

            if (initialZone != null)
            {
                CurrentZoneId = string.IsNullOrEmpty(initialZone.zoneId) ? VanKheZoneId : initialZone.zoneId;
                CurrentZoneName = string.IsNullOrEmpty(initialZone.displayName) ? "Vân Khê Thôn" : initialZone.displayName;
                CurrentLeftExitLabel = initialZone.leftExitLabel ?? string.Empty;
                CurrentRightExitLabel = initialZone.rightExitLabel ?? string.Empty;
                IsMockGameplayMode = !string.Equals(CurrentZoneId, SandboxZoneId, StringComparison.Ordinal);
                ApplyConfinerBounds(initialZone);
                ApplyNpcPlacements(initialZone);
                interactables?.SetActiveZone(CurrentZoneId);
                lootSession?.SetActiveZone(CurrentZoneId);
                devTools?.SetActiveColliderOverlay(initialZone.colliderOverlay);
                if (devTools != null && IsMockGameplayMode)
                {
                    devTools.ShowColliders = false;
                    devTools.ShowAttackRange = false;
                    devTools.ShowMobAI = false;
                }
            }
        }

        private void Start()
        {
            if (startInMockGameplayMode && !hasBootedInitialMode)
                EnterMockGameplayMode();
        }

        private void ResolveDependencies()
        {
            if (motor == null) motor = GetComponent<BambooProbeMotor>() ?? FindAnyObjectByType<BambooProbeMotor>();
            if (combat == null) combat = GetComponent<BambooProbeCombatSession>() ?? FindAnyObjectByType<BambooProbeCombatSession>();
            if (arena == null) arena = GetComponent<BambooProbeArena>() ?? FindAnyObjectByType<BambooProbeArena>();
            if (devTools == null) devTools = GetComponent<BambooProbeDebugTools>() ?? FindAnyObjectByType<BambooProbeDebugTools>();
            if (economy == null) economy = GetComponent<ArenaEconomySession>() ?? FindAnyObjectByType<ArenaEconomySession>();
            if (lootSession == null) lootSession = GetComponent<GroundLootSession>() ?? FindAnyObjectByType<GroundLootSession>();
            if (interactables == null) interactables = GetComponent<WorldInteractableSession>() ?? FindAnyObjectByType<WorldInteractableSession>();
            if (questSession == null) questSession = GetComponent<QuestSession>() ?? FindAnyObjectByType<QuestSession>();
            if (feedbackFx == null) feedbackFx = GetComponent<ArenaFeedbackFxPresenter>() ?? FindAnyObjectByType<ArenaFeedbackFxPresenter>();
            if (uiRouter == null) uiRouter = FindAnyObjectByType<HuyenLo.Probes.UI.ArenaUiRouter>();
            if (confiner == null) confiner = FindAnyObjectByType<CinemachineConfiner2D>();
            if (probeCamera == null) probeCamera = FindAnyObjectByType<BambooProbeCamera>();
            if (vcam == null) vcam = probeCamera != null ? probeCamera.GetComponent<CinemachineCamera>() : FindAnyObjectByType<CinemachineCamera>();
        }

        private void ApplyConfinerBounds(ZoneEntry zone)
        {
            if (zone == null) return;
            if (vcam != null)
            {
                var lens = vcam.Lens;
                lens.OrthographicSize = StandardCameraOrthoSize;
                vcam.Lens = lens;
            }
            probeCamera?.FrameZone(zone.zoneId != SandboxZoneId, zone.zoneId == CoAnCamDiaZoneId);
            Collider2D bounds = zone.cameraBounds;
            if (bounds == null && zone.mapRoot != null)
            {
                var boundsTf = zone.mapRoot.transform.Find("CameraBounds");
                if (boundsTf != null) bounds = zone.cameraBounds = boundsTf.GetComponent<Collider2D>();
            }
            CurrentCameraBounds = bounds;
            if (confiner != null && bounds != null)
            {
                Physics2D.SyncTransforms();
                confiner.BoundingShape2D = bounds;
                confiner.InvalidateBoundingShapeCache();
            }
        }

        public ZoneEntry FindZone(string zoneId)
        {
            if (zones == null || string.IsNullOrEmpty(zoneId)) return null;
            for (int i = 0; i < zones.Length; i++)
            {
                var z = zones[i];
                if (z != null && string.Equals(z.zoneId, zoneId, StringComparison.Ordinal))
                    return z;
            }
            return null;
        }

        public bool SwitchZone(string targetZoneId, Vector2? overrideSpawnPos = null, bool resetMobs = false)
        {
            ResolveDependencies();
            hasBootedInitialMode = true;
            var target = FindZone(targetZoneId);
            if (target == null) return false;
            GetComponent<BambooProbeInput>()?.StopHunt();
            combat?.LeavePractice();

            for (int i = 0; i < zones.Length; i++)
            {
                var z = zones[i];
                if (z == null) continue;
                bool active = z == target;
                if (z.mapRoot != null) z.mapRoot.SetActive(active);
                if (z.spawnRoot != null) z.spawnRoot.SetActive(active);
            }

            ApplyNpcPlacements(target);

            if (uiRouter != null)
            {
                uiRouter.CancelWorldApproach(clearMotorMove: true);
                uiRouter.CloseAllModals();
                uiRouter.ClearNpcFocus();
                uiRouter.ClearRemotePlayerFocus();
                uiRouter.ClearDropFocus();
                uiRouter.ClearInteractableFocus();
            }

            CurrentZoneId = target.zoneId;
            CurrentZoneName = string.IsNullOrEmpty(target.displayName) ? target.zoneId : target.displayName;
            CurrentLeftExitLabel = target.leftExitLabel ?? string.Empty;
            CurrentRightExitLabel = target.rightExitLabel ?? string.Empty;
            IsMockGameplayMode = !string.Equals(target.zoneId, SandboxZoneId, StringComparison.Ordinal);

            ApplyConfinerBounds(target);

            var targetOverlay = target.colliderOverlay;
            if (targetOverlay == null && target.mapRoot != null)
            {
                var tf = target.mapRoot.transform.Find("ColliderOverlay");
                if (tf != null) targetOverlay = target.colliderOverlay = tf.gameObject;
            }
            devTools?.SetActiveColliderOverlay(targetOverlay);

            lootSession?.SetActiveZone(CurrentZoneId);
            if (resetMobs) lootSession?.ClearAllDrops();
            interactables?.SetActiveZone(CurrentZoneId);

            Vector2 prevPos = motor != null ? motor.Position : Vector2.zero;
            Vector2 dest = overrideSpawnPos ?? target.defaultEntryPos;
            if (motor != null)
            {
                motor.SetSpawnPosition(dest);
                if (!motor.PlaceOnGround(dest, resetCombat: false))
                    motor.ResetProbe(dest, resetCombat: false);
            }
            Vector2 actualPos = motor != null ? motor.Position : dest;

            interactables?.GuardArrival(actualPos);
            combat?.SetActiveZoneMobs(target.mobs, resetMobs);
            TransitionGraceUntil = Time.unscaledTime + 0.85f;
            probeCamera?.SnapAfterTeleport(actualPos);
            if (vcam != null)
            {
                if (motor != null)
                    vcam.OnTargetObjectWarped(motor.transform, (Vector3)(actualPos - prevPos));
                vcam.PreviousStateIsValid = false;
            }

            questSession?.NotifyZoneEntered(CurrentZoneId);
            uiRouter?.ShowToast(true, $"Đã tới: {CurrentZoneName}");

            OnZoneChanged?.Invoke(CurrentZoneId, CurrentZoneName);
            return true;
        }

        public void EnterMockGameplayMode()
        {
            ResolveDependencies();
            hasBootedInitialMode = true;
            IsMockGameplayMode = true;
            if (combat != null)
                combat.FastSkillCooldowns = true;
            if (devTools != null)
            {
                devTools.ShowColliders = false;
                devTools.ShowAttackRange = false;
                devTools.ShowMobAI = false;
            }
            if (economy != null)
            {
                economy.DevApplyPresetProfile(DevProfileId.NoviceLv1);
                economy.DevSetGold("0");
                economy.ResetJourneyTracking();
            }
            questSession?.DevResetToQ1();
            lootSession?.ResetWorldDrops();
            foreach (var zone in zones ?? Array.Empty<ZoneEntry>())
            {
                if (zone?.mobs == null) continue;
                foreach (var mob in zone.mobs)
                    mob.stats = null;
            }
            var vk = FindZone(VanKheZoneId);
            Vector2 vkSpawn = vk != null && vk.defaultEntryPos != Vector2.zero
                ? vk.defaultEntryPos
                : new Vector2(16.5f, 2.30f);
            SwitchZone(VanKheZoneId, vkSpawn);
            uiRouter?.ShowToast(true, "Gặp Lâm Bá tại Vân Khê Thôn để bắt đầu hành trình.");
        }

        public void EnterSandboxMode()
        {
            ResolveDependencies();
            hasBootedInitialMode = true;
            IsMockGameplayMode = false;
            if (combat != null)
                combat.FastSkillCooldowns = true;
            if (devTools != null)
            {
                devTools.ShowColliders = true;
                devTools.ShowAttackRange = true;
                devTools.ShowMobAI = true;
            }
            economy?.DevRestoreSandboxStarterKit();
            SwitchZone(SandboxZoneId, new Vector2(9.5f, 2.30f), resetMobs: true);
            uiRouter?.ShowToast(true, "Đã quay về Sân Test Chính (Sandbox)");
        }

        private void ApplyNpcPlacements(ZoneEntry zone)
        {
            if (arena == null || arena.Npcs == null) return;

            for (int i = 0; i < arena.Npcs.Length; i++)
            {
                if (arena.Npcs[i]?.view != null)
                    arena.Npcs[i].view.gameObject.SetActive(false);
            }

            if (zone == null || zone.npcPlacements == null) return;
            for (int i = 0; i < zone.npcPlacements.Length; i++)
            {
                var p = zone.npcPlacements[i];
                int idx = (int)p.npcId;
                if (idx < 0 || idx >= arena.Npcs.Length) continue;
                var npc = arena.Npcs[idx];
                if (npc?.view == null) continue;
                npc.view.gameObject.SetActive(true);
                npc.view.transform.position = new Vector3(p.position.x, p.position.y, 0f);
            }
        }
    }
}
