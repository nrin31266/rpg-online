using System;
using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.UI;
using UnityEngine;

namespace HuyenLo.Probes.Simulation
{
    public sealed class RemotePlayerActor
    {
        public string actorId;
        public string zoneId;
        public string displayName;
        public int playerClass; // 0 = Tân Lữ, 1 = Kiếm, 2 = Cung
        public int level;
        public int outfitIndex;
        public int headIndex;
        public float walkMinX;
        public float walkMaxX;
        public float footY;
        public float speed;
        public Vector2 position;
        public float targetX;
        public float pauseUntil;
        public int facing = 1;
        public bool moving;
        public int hp;
        public EvaluatedCharacterStats stats;
        public readonly Dictionary<EquipmentSlot, ItemInstance> gear = new Dictionary<EquipmentSlot, ItemInstance>();
        public PlayerActorRig rig;

        public bool UseBow => rig != null ? rig.UseBow : playerClass == 2;
        public bool HasWeapon => gear.ContainsKey(EquipmentSlot.Weapon);

        public PlayerProfileSnapshot ToProfileSnapshot()
        {
            return new PlayerProfileSnapshot
            {
                characterName = displayName,
                level = level,
                playerClass = playerClass,
                outfitIndex = outfitIndex,
                headIndex = headIndex,
                useBow = UseBow,
                hasWeapon = HasWeapon,
                hp = hp,
                maxHp = stats.MaxHp,
                mp = stats.MaxMp,
                maxMp = stats.MaxMp,
                stats = stats,
                getEquipped = slot => gear.TryGetValue(slot, out var inst) ? inst : null
            };
        }
    }

    /// <summary>
    /// Pooled ambient AI players wandering Van Khe Thon and Thanh Truc Vien
    /// built on top of the shared PlayerActorRig and EquipmentStatEvaluator contracts.
    /// </summary>
    public sealed class ArenaAmbientPlayersSession : MonoBehaviour
    {
        private readonly List<RemotePlayerActor> allActors = new List<RemotePlayerActor>(8);
        private readonly List<RemotePlayerActor> activeZoneActors = new List<RemotePlayerActor>(8);
        private static readonly RaycastHit2D[] GroundHits = new RaycastHit2D[16];

        private ArenaMockZoneManager zoneManager;
        private BambooProbeCombatSession combat;
        private BambooProbeVisual playerVisual;
        private ArenaEconomySession economy;
        private BambooProbeSkillPreview skillSource;
        private Material spriteMat;
        private string currentZoneId;
        private Transform container;
        private bool initialized;

        public IReadOnlyList<RemotePlayerActor> ActiveActors => activeZoneActors;

        private void Awake()
        {
            ResolveDependencies();
        }

        private void OnEnable()
        {
            ResolveDependencies();
            if (zoneManager != null) zoneManager.OnZoneChanged += HandleZoneChanged;
        }

        private void OnDisable()
        {
            if (zoneManager != null) zoneManager.OnZoneChanged -= HandleZoneChanged;
        }

        private void OnDestroy()
        {
            if (container != null && container.parent != transform)
                Destroy(container.gameObject);
        }

        private void ResolveDependencies()
        {
            if (zoneManager == null) zoneManager = FindAnyObjectByType<ArenaMockZoneManager>();
            if (combat == null) combat = FindAnyObjectByType<BambooProbeCombatSession>();
            if (playerVisual == null && combat != null) playerVisual = combat.GetComponent<BambooProbeVisual>();
            if (skillSource == null && combat != null) skillSource = combat.GetComponent<BambooProbeSkillPreview>();
            if (economy == null) economy = FindAnyObjectByType<ArenaEconomySession>();
            if (spriteMat == null && playerVisual != null)
                spriteMat = playerVisual.GetComponentInChildren<SpriteRenderer>()?.sharedMaterial;
        }

        private void Start()
        {
            EnsureInitialized();
            HandleZoneChanged(zoneManager != null ? zoneManager.CurrentZoneId : string.Empty, string.Empty);
        }

        public void EnsureInitialized()
        {
            if (initialized) return;
            ResolveDependencies();
            if (zoneManager == null || playerVisual == null || playerVisual.Appearances == null || economy == null || economy.Catalog == null)
                return;
            initialized = true;

            container = new GameObject("AmbientAIPlayers").transform;
            if ((transform.lossyScale - Vector3.one).sqrMagnitude < 0.0001f)
                container.SetParent(transform, false);
            container.localScale = Vector3.one;

            // Vân Khê Thôn (3 ambient AI players safely inset inside continuous flat ledges)
            SpawnPreset("ai_vk_1", ArenaMockZoneManager.VanKheZoneId, "Lăng Tiêu", 1, 14, 1,
                localX: 33.8f, walkLocalMin: 30.8f, walkLocalMax: 36.6f, localY: 6.75f, speed: 2.9f,
                wpn: "wpn_kiem_2_tran_ma", arm: "arm_2_xich_diem", ring: "ring_1_thanh_phong",
                neck: "neck_2_lang_van", jade: "jade_2_lang_van", seal: "seal_1_thanh_phong");

            SpawnPreset("ai_vk_2", ArenaMockZoneManager.VanKheZoneId, "Bạch Lộ", 2, 11, 2,
                localX: 48.0f, walkLocalMin: 44.5f, walkLocalMax: 56.0f, localY: 5.25f, speed: 2.75f,
                wpn: "wpn_cung_1_linh_vu", arm: "arm_1_hac_giap", ring: "ring_1_thanh_phong",
                neck: "neck_1_thanh_phong", jade: "jade_1_thanh_phong", seal: null);

            SpawnPreset("ai_vk_3", ArenaMockZoneManager.VanKheZoneId, "Tiểu Mặc", 0, 4, 0,
                localX: 9.4f, walkLocalMin: 7.6f, walkLocalMax: 11.2f, localY: 6.75f, speed: 2.45f,
                wpn: "wpn_khuyet_nhan_kiem", arm: null, ring: null,
                neck: null, jade: null, seal: null);

            // Thanh Trúc Viện (3 ambient AI players safely inset inside dummy yard & porch)
            SpawnPreset("ai_ttv_1", ArenaMockZoneManager.ThanhTrucVienZoneId, "Thanh Phong", 1, 9, 0,
                localX: 30.5f, walkLocalMin: 26.8f, walkLocalMax: 39.5f, localY: 6.00f, speed: 2.95f,
                wpn: "wpn_kiem_1_bach_hac", arm: "arm_1_hac_giap", ring: "ring_1_thanh_phong",
                neck: "neck_1_thanh_phong", jade: null, seal: null);

            SpawnPreset("ai_ttv_2", ArenaMockZoneManager.ThanhTrucVienZoneId, "Ngọc Sương", 2, 10, 2,
                localX: 42.0f, walkLocalMin: 36.0f, walkLocalMax: 47.0f, localY: 6.00f, speed: 2.75f,
                wpn: "wpn_cung_1_linh_vu", arm: "arm_2_xich_diem", ring: "ring_1_thanh_phong",
                neck: "neck_1_thanh_phong", jade: "jade_1_thanh_phong", seal: null);

            SpawnPreset("ai_ttv_3", ArenaMockZoneManager.ThanhTrucVienZoneId, "Hàn Vũ", 1, 16, 1,
                localX: 53.0f, walkLocalMin: 50.8f, walkLocalMax: 55.2f, localY: 9.354f, speed: 2.55f,
                wpn: "wpn_kiem_3_huyen_diem", arm: "arm_3_kim_long", ring: "ring_2_lang_van",
                neck: "neck_2_lang_van", jade: "jade_2_lang_van", seal: "seal_2_lang_van");
        }

        private void SpawnPreset(
            string actorId, string zoneId, string displayName, int cls, int level, int headIdx,
            float localX, float walkLocalMin, float walkLocalMax, float localY, float speed,
            string wpn, string arm, string ring, string neck, string jade, string seal)
        {
            var zone = zoneManager.FindZone(zoneId);
            if (zone == null || zone.mapRoot == null) return;
            Vector2 origin = zone.mapRoot.transform.position;

            var actor = new RemotePlayerActor
            {
                actorId = actorId,
                zoneId = zoneId,
                displayName = displayName,
                playerClass = cls,
                level = level,
                headIndex = headIdx,
                walkMinX = origin.x + walkLocalMin,
                walkMaxX = origin.x + walkLocalMax,
                footY = origin.y + localY,
                speed = speed,
                position = new Vector2(origin.x + localX, origin.y + localY),
                targetX = origin.x + localX,
                pauseUntil = Time.time + UnityEngine.Random.Range(0.4f, 2.0f),
                facing = UnityEngine.Random.value < 0.5f ? -1 : 1
            };

            void Equip(EquipmentSlot slot, string id)
            {
                if (!string.IsNullOrEmpty(id) && economy.Catalog.Get(id) != null)
                    actor.gear[slot] = new ItemInstance { templateId = id, quantity = 1, rarity = ItemRarity.Common, enhanceLevel = level >= 12 ? 4 : 2 };
            }
            Equip(EquipmentSlot.Weapon, wpn);
            Equip(EquipmentSlot.Armor, arm);
            Equip(EquipmentSlot.Ring, ring);
            Equip(EquipmentSlot.Necklace, neck);
            Equip(EquipmentSlot.JadeCharm, jade);
            Equip(EquipmentSlot.SpiritSeal, seal);

            PlayerVisualCore.ResolveAppearanceFromGear(actor.gear, economy.Catalog, playerVisual.Appearances, cls,
                out actor.outfitIndex, out bool useBow, out bool armed);

            int points = Mathf.Max(0, (level - 1) * ProgressionCurve.PointsPerLevel);
            var attrs = new CharacterAttributes
            {
                vit = points / 3,
                agi = points / 4,
                intel = points / 6
            };
            attrs.str = points - attrs.vit - attrs.agi - attrs.intel;
            actor.stats = EquipmentStatEvaluator.EvaluateCharacter(level, cls, level >= 5 ? 4 : 0, attrs, actor.gear, economy.Catalog);
            actor.hp = actor.stats.MaxHp;

            var go = new GameObject($"AmbientPlayer_{actorId}_{displayName}");
            go.transform.SetParent(container, false);
            go.transform.position = actor.position;
            var rig = go.AddComponent<PlayerActorRig>();
            rig.Configure(playerVisual.Appearances, skillSource, spriteMat, actor.outfitIndex, actor.headIndex, useBow, armed);
            actor.rig = rig;
            go.SetActive(false);

            allActors.Add(actor);
        }

        private void HandleZoneChanged(string zoneId, string previousZone)
        {
            EnsureInitialized();
            currentZoneId = zoneId;
            activeZoneActors.Clear();
            Physics2D.SyncTransforms();

            for (int i = 0; i < allActors.Count; i++)
            {
                var a = allActors[i];
                bool match = !string.IsNullOrEmpty(zoneId) && string.Equals(a.zoneId, zoneId, StringComparison.Ordinal);
                if (a.rig != null && a.rig.gameObject.activeSelf != match)
                    a.rig.gameObject.SetActive(match);
                if (!match) continue;

                a.position.x = Mathf.Clamp(a.position.x, a.walkMinX, a.walkMaxX);
                // Snap cleanly onto current map surface on zone activation.
                if (TrySampleSurfaceY(a.position.x, a.footY, out float floorY, 2.5f))
                    a.position.y = floorY;
                else
                    a.position.y = a.footY;
                a.targetX = Mathf.Clamp(a.targetX, a.walkMinX, a.walkMaxX);
                if (a.rig != null) a.rig.transform.position = a.position;
                activeZoneActors.Add(a);
            }
        }

        private bool TrySampleSurfaceY(float x, float refY, out float surfaceY, float maxSnapDiff = 0.16f)
        {
            surfaceY = refY;
            int hits = gameObject.scene.GetPhysicsScene2D().Raycast(new Vector2(x, refY + 0.35f), Vector2.down, maxSnapDiff + 0.7f, ContactFilter2D.noFilter, GroundHits);
            float bestDiff = float.MaxValue;
            bool found = false;
            for (int h = 0; h < hits; h++)
            {
                var col = GroundHits[h].collider;
                if (col == null || col.isTrigger || GroundHits[h].normal.y <= 0.5f || !col.TryGetComponent<BambooProbeSurface>(out _))
                    continue;
                float diff = Mathf.Abs(GroundHits[h].point.y - refY);
                if (diff <= maxSnapDiff && diff < bestDiff)
                {
                    bestDiff = diff;
                    surfaceY = GroundHits[h].point.y;
                    found = true;
                }
            }
            return found;
        }

        private bool IsWallAhead(float x, float footY, int dir)
        {
            int hits = gameObject.scene.GetPhysicsScene2D().Raycast(new Vector2(x, footY + 0.45f), new Vector2(dir, 0f), 0.42f, ContactFilter2D.noFilter, GroundHits);
            for (int h = 0; h < hits; h++)
            {
                var col = GroundHits[h].collider;
                if (col == null || col.isTrigger || col.GetComponent<PlatformEffector2D>() != null)
                    continue;
                if (col.TryGetComponent<BambooProbeSurface>(out _))
                    return true;
            }
            return false;
        }

        private void Update()
        {
            if (!initialized || activeZoneActors.Count == 0) return;
            float now = Time.time;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            for (int i = 0; i < activeZoneActors.Count; i++)
            {
                var a = activeZoneActors[i];
                if (now < a.pauseUntil)
                {
                    a.moving = false;
                }
                else
                {
                    float dx = a.targetX - a.position.x;
                    if (Mathf.Abs(dx) <= 0.06f)
                    {
                        a.moving = false;
                        a.pauseUntil = now + UnityEngine.Random.Range(1.4f, 4.2f);
                        a.targetX = UnityEngine.Random.Range(a.walkMinX, a.walkMaxX);
                    }
                    else
                    {
                        int dir = dx < 0f ? -1 : 1;
                        float nextX = Mathf.Clamp(Mathf.MoveTowards(a.position.x, a.targetX, a.speed * dt), a.walkMinX, a.walkMaxX);
                        if (!TrySampleSurfaceY(nextX + dir * 0.25f, a.footY, out float floorY) || IsWallAhead(a.position.x, a.position.y, dir))
                        {
                            a.moving = false;
                            a.pauseUntil = now + UnityEngine.Random.Range(1.2f, 2.8f);
                            float mid = (a.walkMinX + a.walkMaxX) * 0.5f;
                            a.targetX = dir > 0
                                ? UnityEngine.Random.Range(a.walkMinX, Mathf.Max(a.walkMinX, mid))
                                : UnityEngine.Random.Range(Mathf.Min(a.walkMaxX, mid), a.walkMaxX);
                        }
                        else
                        {
                            a.moving = true;
                            a.facing = dir;
                            a.position.x = nextX;
                            a.position.y = floorY;
                        }
                    }
                }
                if (a.rig != null)
                {
                    a.rig.transform.position = a.position;
                    a.rig.PresentLocomotion(now, a.facing, a.moving, dead: false, deathAge: 0f, hitAge: 99f);
                }
            }
        }

        public RemotePlayerActor GetById(string actorId)
        {
            if (string.IsNullOrEmpty(actorId)) return null;
            for (int i = 0; i < activeZoneActors.Count; i++)
                if (string.Equals(activeZoneActors[i].actorId, actorId, StringComparison.Ordinal))
                    return activeZoneActors[i];
            return null;
        }

        public bool TryFindActorAtWorld(Vector2 worldPos, out RemotePlayerActor actor)
        {
            actor = null;
            float best = float.MaxValue;
            for (int i = 0; i < activeZoneActors.Count; i++)
            {
                var a = activeZoneActors[i];
                var bounds = new Rect(a.position.x - 0.55f, a.position.y - 0.08f, 1.1f, 1.55f);
                if (!bounds.Contains(worldPos)) continue;
                float d = (worldPos - a.position).sqrMagnitude;
                if (d < best) { best = d; actor = a; }
            }
            return actor != null;
        }

        public RemotePlayerActor FindNearestActorInRange(Vector2 playerPos, float range)
        {
            RemotePlayerActor best = null;
            float bestDist = range;
            for (int i = 0; i < activeZoneActors.Count; i++)
            {
                float d = Vector2.Distance(playerPos, activeZoneActors[i].position);
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = activeZoneActors[i];
                }
            }
            return best;
        }
    }
}
