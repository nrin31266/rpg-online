using System;
using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using UnityEngine;

namespace HuyenLo.Probes
{
    // shortcut: one-player local authority fixture; transport/threat/loot belong to production G-N/G-D.
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(BambooProbeMotor), typeof(BambooProbeVisual))]
    public sealed partial class BambooProbeCombatSession : MonoBehaviour
    {
        public enum MobState { Idle, Chase, Attack, Recovery, Return, Dead, Patrol }
        public enum FocusMode { None, Auto, Explicit }
        public enum MobElement { Fire = 0, Ice = 1 }
        public enum FocusAcquireMode { AutoProximity = 0, AttackToLock = 1 }
        public const int MaxLinhBienPerSpeciesPerMap = 3;
        public const int MaxRandomActiveLinhBienPerMapId = 3;
        public const float LinhBienChance = 0.02f;

        public readonly struct MobDeathInfo
        {
            public readonly string MobId;
            public readonly int MobLevel;
            public readonly Vector2 Position;
            public readonly bool IsDummy;
            public readonly bool IsLinhBien;
            public readonly bool IsBoss;
            public readonly int SkillIndex;
            public readonly string ZoneId;

            public MobDeathInfo(string mobId, int mobLevel, Vector2 position, bool isDummy, bool isLinhBien, bool isBoss, int skillIndex = -1, string zoneId = null)
            {
                MobId = mobId;
                MobLevel = mobLevel;
                Position = position;
                IsDummy = isDummy;
                IsLinhBien = isLinhBien;
                IsBoss = isBoss;
                SkillIndex = skillIndex;
                ZoneId = zoneId;
            }
        }

        public event Action<MobDeathInfo> OnMobDied;
        public event Action<BossPattern, Vector2, int> OnBossPatternStarted;
        public event Action<BossPattern, Vector2, int, Vector2[], int> OnBossPatternResolved;
        public event Action<Vector2> OnBossCuongMachTriggered;
        public event Action<int> OnPlayerSkillCast;
        // NSO nameBM: native pixels, downward Y, two fixed-point movement legs per 30 Hz tick.
        public sealed class HomingFlight
        {
            private readonly Vector2[] path = new Vector2[32];
            private Vector2 aim;
            private int count;

            public void Start(Vector2 start, Vector2 target)
            {
                aim = target;
                path[0] = start;
                count = 1;
                int x = 0, y = 0, speed = 256;
                int angle = target.x >= start.x ? 300 : 240;
                int targetX = Mathf.RoundToInt((target.x-start.x)*32);
                int targetY = Mathf.RoundToInt((start.y-target.y)*32);
                for (int tick=0;tick<30;tick++)
                {
                    int vx = 0, vy = 0;
                    for (int leg = 0; leg < 2; leg++)
                    {
                        int dx = targetX-x, dy = targetY-y;
                        if (Mathf.Abs(dx)<16 && Mathf.Abs(dy)<16)
                        { path[count++]=target; return; }
                        int desired = (Mathf.RoundToInt(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg) + 360) % 360;
                        int diff = desired - angle;
                        if (Mathf.Abs(diff) < 90 || dx * dx + dy * dy > 4096)
                            angle = Mathf.Abs(diff) < 15 ? desired : (angle + (diff >= 0 && diff < 180 || diff < -180 ? 15 : -15) + 360) % 360;
                        if (leg == 0)
                        {
                            if (speed < 8192) speed += 1024;
                            vx = speed * Mathf.RoundToInt(Mathf.Cos(angle * Mathf.Deg2Rad) * 1024) >> 10;
                            vy = speed * Mathf.RoundToInt(Mathf.Sin(angle * Mathf.Deg2Rad) * 1024) >> 10;
                        }
                        x += (dx + vx) >> 10; y += (dy + vy) >> 10;
                    }
                    path[count++]=start+new Vector2(x/32f,-y/32f);
                }
                path[count++]=target;
            }

            public Vector2 Sample(float progress, Vector2 target)
            {
                float t=Mathf.Clamp01(progress);
                float index=t*(count-1);
                int from=Mathf.FloorToInt(index);
                return Vector2.Lerp(path[from],path[Mathf.Min(from+1,count-1)],index-from)+(target-aim)*Mathf.SmoothStep(0f,1f,t);
            }
        }
        [Serializable] public sealed class Mob
        {
            public BambooProbeMobPreview view;
            public Vector2 home;
            public Vector2 walkX;
            public Vector2 patrolX;
            public string spawnGroup;
            public int level;
            public bool fixedAppearance, linhBien;
            public bool IsLinhBien => linhBien && level >= 8 && !view.Definition.boss && !view.Definition.dummy;
            [NonSerialized] public BambooProbeCombatDefinition.Fighter stats;
            [NonSerialized] public Vector2 position, previous, origin, aim;
            [NonSerialized] public int hp, life, facing = -1, attackFacing;
            [NonSerialized] public float actionAt, nextAttack, deathAt, hitAt = -100;
            [NonSerialized] public float rangedHitAt;
            [NonSerialized] public bool resolved, ranged, effectReleased, engaged, passiveOnly;
            [NonSerialized] public float unreachableSince = -1;
            [NonSerialized] public float recoilLeft;
            [NonSerialized] public float patrolTarget, patrolRestUntil;
            [NonSerialized] public float animationOffset;
            [NonSerialized] public int hitDirection;
            [NonSerialized] public MobState state;
            [NonSerialized] public float burnUntil, burnNext, frozenUntil, freezeProtectedUntil, slowUntil;
            public bool IsFlying=>view.Definition.flying;
            [NonSerialized] public int flightVerticalDirection=1;
            [NonSerialized] public int flightTick, flightSpeedPhase;
            [NonSerialized] public float flightTickRemainder;
            [NonSerialized] public int burnAttack;
            [NonSerialized] public HomingFlight flight;
            [NonSerialized] public bool diving;
            [NonSerialized] public Vector2 diveTarget;
            [NonSerialized] public float strikeX;
            [NonSerialized] public float flightRecoveryUntil;
            [NonSerialized] public float flightHoverUntil;
            [NonSerialized] public BossEncounterState bossEncounter;
            [NonSerialized] public float bossLeftAt = -1f;
            [NonSerialized] public float? groundApproachX;
            [NonSerialized] public string rangedReason;
            [NonSerialized] public MobElement element;
        }
        [SerializeField] private BambooProbeCombatDefinition definition;
        [SerializeField] private Mob[] mobs;
        private BambooProbeMotor motor;
        private BambooProbeVisual visual;
        private static readonly RaycastHit2D[] LineHits = new RaycastHit2D[32];
        private static readonly Collider2D[] PointHits = new Collider2D[16];
        private static readonly Dictionary<Collider2D, bool> SurfaceCache = new Dictionary<Collider2D, bool>(256);

        private static bool IsSurfaceCollider(Collider2D col)
        {
            if (col == null) return false;
            if (SurfaceCache.TryGetValue(col, out bool cached)) return cached;
            bool hasSurface = col.TryGetComponent<BambooProbeSurface>(out _);
            SurfaceCache[col] = hasSurface;
            return hasSurface;
        }
        private float clock, nextAttack, actionAt = -100, pendingUntil, lastAutoSwitchAt = -10f;
        private int actionTarget = -1, actionLife, pendingTarget = -1, pendingLife, focus = -1, focusLife;
        private Vector2 actionOrigin, playerPrevious, playerCurrent;
        private bool actionResolved, actionAir, live = true;
        private int actionFacing = 1, attackSnapshot;
        public bool AIEnabled { get; set; } = true;
        public bool Invulnerable { get; set; }
        public FocusAcquireMode AcquireMode { get; set; } = FocusAcquireMode.AutoProximity;
        public bool KeepTargetInPack { get; set; } = true;
        private bool worldFocusActive;
        private int bossMobIndex = -1;
        private readonly List<BossParticipantSnapshot> bossParticipants = new List<BossParticipantSnapshot>(1);
        private readonly Vector2[] bossRockZonesBuffer = new Vector2[3];
        private float bossRecoveryUntil;
        private BambooProbeCamera cachedCamera;
        private Camera cachedMainCam;
        private HuyenLo.Probes.UI.ArenaUiRouter cachedUiRouter;
        private HuyenLo.Probes.Simulation.ArenaMockZoneManager cachedZoneManager;

        private bool IsInMockZone()
        {
            if (cachedZoneManager == null)
                cachedZoneManager = GetComponent<HuyenLo.Probes.Simulation.ArenaMockZoneManager>()
                    ?? FindAnyObjectByType<HuyenLo.Probes.Simulation.ArenaMockZoneManager>();
            return cachedZoneManager != null &&
                   !string.Equals(cachedZoneManager.CurrentZoneId, HuyenLo.Probes.Simulation.ArenaMockZoneManager.SandboxZoneId, StringComparison.Ordinal);
        }

        public BossEncounterState BossEncounter { get; private set; }
        public bool HasActiveBossTelegraph => BossEncounter != null && BossEncounter.ActiveAction.Active && BossEncounter.ActiveAction.Shape != BossActionShape.Melee;
        public int BossAttackFacing { get; private set; } = -1;
        public bool IsBossCuongMachActive => BossEncounter != null && BossEncounter.CuongMachActive;

        public void SetWorldFocusActive(bool active)
        {
            if (worldFocusActive && !active && focus < 0)
                Selection = FocusMode.Auto;
            worldFocusActive = active;
        }
        public bool CombatEnabled
        {
            get => live;
            set { if (live == value) return; live = value; ResetCombat(); }
        }
        public BambooProbeCombatDefinition Definition => definition;
        public Mob[] Mobs => mobs;
        public int MaxHP { get; private set; } = 250;
        public int EffectiveAttack { get; private set; } = 45;
        public int EffectiveDefense { get; private set; } = 12;
        public int EffectiveAccuracy { get; private set; } = 100;
        public int EffectiveEvasion { get; private set; } = 30;
        public float EffectiveCritChance { get; private set; } = 0.05f;
        public float SkillDamageBonus { get; private set; } = 1f;
        public bool HasEquippedWeapon { get; set; } = true;
        public bool RequireWeaponToAttack { get; set; } = true;
        public bool CanAttackWithWeapon => !RequireWeaponToAttack || HasEquippedWeapon;
        public int ClassChosenLevel { get; set; } = 5;
        public float InvulnerableUntil { get; private set; } = -100f;
        public float ReviveAt { get; private set; } = -100f;
        public bool IsReviveInvulnerable => clock < InvulnerableUntil;
        public float ReviveInvulnerableRemaining => Mathf.Max(0f, InvulnerableUntil - clock);

        public int PlayerHP { get; private set; }
        public int Focus => focus;
        public FocusMode Selection { get; private set; }
        private string feedback;
        private float feedbackUntil;
        public string Feedback
        {
            get => Time.unscaledTime < feedbackUntil ? feedback : null;
            private set
            {
                feedback = value;
                feedbackUntil = Time.unscaledTime + 1.5f;
            }
        }
        public float PlayerHitAt { get; private set; } = -100;
        public float PlayerDeathAt { get; private set; } = -100;
        public int PlayerHitDirection { get; private set; }
        public Vector2 PlayerHitPoint { get; private set; }
        public float PlayerDamageAt { get; private set; } = -100;
        public int PlayerDamage { get; private set; }
        public int PlayerCasts { get; private set; }
        public int ResolvedHits { get; private set; }
        public float Clock => clock;
        public float Cooldown => SkillsEnabled ? SkillCooldown(SelectedSkill) : Mathf.Max(0, nextAttack - clock);
        public bool Pending => pendingTarget >= 0;
        public bool PlayerActing => live && PlayerHP > 0 && clock - actionAt < (SkillsEnabled ? Skills[actionSkill].actionLock : definition.playerLock);
        public float ActionAge => clock - actionAt;
        public bool ActionAir => actionAir;
        public int ActionFacing => actionFacing;
        public Vector2 PlayerCenter => motor.Position + Vector2.up * .8f;
        public static float MobRangedRelease(float hitAt)=>Mathf.Min(.12f,hitAt*.45f);
        public float MobActionDuration(Mob m)
        {
            if (m == null) return definition.mobLock;
            if (m.view != null && m.view.Definition != null && m.view.Definition.boss && BossEncounter != null && BossEncounter.ActiveAction.Active)
            {
                if (BossEncounter.ActiveAction.Shape == BossActionShape.Melee)
                    return definition.mobLock;
                return Mathf.Max(definition.mobLock, BossEncounter.ActiveAction.ResolveAt - BossEncounter.ActiveAction.StartedAt);
            }
            if (!m.ranged) return definition.mobLock;
            float hitDelay = m.rangedHitAt > 0f ? m.rangedHitAt : m.stats.rangedHit;
            return Mathf.Max(definition.mobLock, hitDelay + 0.36f);
        }

        private void Awake()
        {
            SurfaceCache.Clear();
            motor = GetComponent<BambooProbeMotor>();
            visual = GetComponent<BambooProbeVisual>();
            if (definition == null || definition.player == null || mobs == null || Array.Exists(mobs, m => m.view == null))
            {
                Debug.LogError("Missing probe combat definition or mob bindings", this);
                live = false; enabled = false; return;
            }
            ResetCombat();
        }
        private void OnEnable()
        {
            // Script reload discards the explicitly nonserialized simulation state; restart this local fixture.
            if(definition!=null && mobs!=null && Array.Exists(mobs,m=>m.stats==null)) Awake();
        }
        private void OnDisable() => worldFocusActive = false;
        private void OnDestroy()
        {
            if (opponent?.view != null) Destroy(opponent.view.Definition);
            SurfaceCache.Clear();
        }
        private void FixedUpdate() => Step(Time.fixedDeltaTime);
        private void ResetCombatStatsAndPools()
        {
            if (TryGetComponent<HuyenLo.Probes.Economy.ArenaEconomySession>(out var econ) && econ.isActiveAndEnabled)
            {
                econ.RecalculateAndSync(refillToMax: true);
                econ.ResetCooldownsForProbe();
            }
            else
            {
                var fallbackStats = HuyenLo.Probes.Economy.EquipmentStatEvaluator.EvaluateCharacter(
                    playerLevel, playerClass, ClassChosenLevel, default, null, null);
                ApplyEvaluatedStats(fallbackStats, refillToMax: true);
            }
        }

        public void ApplyEvaluatedStats(HuyenLo.Probes.Economy.EvaluatedCharacterStats stats, bool refillToMax)
        {
            MaxHP = stats.MaxHp;
            MaxMP = stats.MaxMp;
            EffectiveAttack = stats.Attack;
            EffectiveDefense = stats.Defense;
            EffectiveAccuracy = stats.Accuracy;
            EffectiveEvasion = stats.Evasion;
            EffectiveCritChance = stats.CritChance;
            SkillDamageBonus = stats.skillDamageBonus;
            if (refillToMax)
            {
                PlayerHP = MaxHP;
                PlayerMP = MaxMP;
            }
            else
            {
                PlayerHP = PlayerHP <= 0 ? 0 : Mathf.Min(PlayerHP, MaxHP);
                PlayerMP = Mathf.Clamp(PlayerMP, 0, MaxMP);
            }
        }

        public void HealPlayer(int hpGain, int mpGain)
        {
            if (PlayerHP <= 0) return;
            if (hpGain > 0) PlayerHP = Mathf.Min(MaxHP, PlayerHP + hpGain);
            if (mpGain > 0) PlayerMP = Mathf.Min(MaxMP, PlayerMP + mpGain);
        }

        public void SetPlayerHpMpForProbe(int hp, int mp)
        {
            PlayerHP = Mathf.Clamp(hp, 0, MaxHP);
            PlayerMP = Mathf.Clamp(mp, 0, MaxMP);
            if (PlayerHP <= 0) PlayerDeathAt = clock;
        }

        public bool TriggerSelfDefeat()
        {
            if (!live || PlayerHP <= 0) return false;
            PlayerHP = 0;
            PlayerDeathAt = clock;
            CancelPending();
            actionTarget = -1;
            actionAt = -100f;
            ClearFocus();
            motor?.ClearInput();
            Feedback = IsInMockZone() ? "Bạn đã tự kết liễu để thoát kẹt" : "Bạn đã kiệt sức · F5 hồi sinh";
            return true;
        }

        public void RevivePlayer(float ratio, float invulnSeconds)
        {
            PlayerHP = Mathf.Max(1, Mathf.FloorToInt(MaxHP * ratio + 0.5f));
            PlayerMP = Mathf.Max(0, Mathf.FloorToInt(MaxMP * ratio + 0.5f));
            PlayerDeathAt = -100f;
            PlayerHitAt = -100f;
            ReviveAt = clock;
            InvulnerableUntil = clock + invulnSeconds;
            CancelPending();
            actionAt = -100f;
            actionTarget = -1;
            nextAttack = clock;
        }

        public void ReturnPlayerToSafeSpawn(Vector2 safePosition)
        {
            RevivePlayer(1f, 2f);
            if (mobs != null)
            {
                for (int i = 0; i < mobs.Length; i++)
                {
                    var m = mobs[i];
                    if (m == null) continue;
                    m.engaged = false;
                    m.unreachableSince = -1f;
                    if (m.hp > 0) RestPatrol(m);
                }
            }
            if (motor != null && !motor.PlaceOnGround(safePosition, resetCombat: false))
                motor.ResetProbe(safePosition, resetCombat: false);
            playerPrevious = playerCurrent = motor != null ? motor.Position : safePosition;
        }

        public void ResetCombat()
        {
            CancelPending();
            actionTarget = -1; actionAt = -100; nextAttack = clock;
            lastAutoSwitchAt = -10f;
            InvulnerableUntil = -100f;
            ReviveAt = -100f;
            PlayerHitAt = PlayerDeathAt = -100;
            PlayerDamageAt = -100;
            PlayerCasts = ResolvedHits = 0;
            if (motor != null) playerPrevious = playerCurrent = motor.Position;
            ResetCombatStatsAndPools();
            ResetSkills();
            ClearFocus();
            InitializeActiveMobs();
        }

        public void SetActiveZoneMobs(Mob[] zoneMobs, bool reset = false)
        {
            CancelPending();
            ClearFocus();
            actionTarget = -1;
            actionAt = -100f;
            lastAutoSwitchAt = -10f;
            if (motor != null) playerPrevious = playerCurrent = motor.Position;
            Feedback = null;
            var next = zoneMobs ?? Array.Empty<Mob>();
            bool changed = mobs != next;
            if (changed)
            {
                foreach (var mob in mobs)
                {
                    if (mob.bossEncounter != null)
                    {
                        mob.bossEncounter.SuspendCombat();
                        mob.bossLeftAt = clock;
                        if (mob.hp > 0) mob.state = MobState.Idle;
                    }
                    else if (mob.state == MobState.Attack || mob.state == MobState.Recovery)
                    {
                        mob.flight = null;
                        mob.diving = false;
                        mob.state = MobState.Return;
                    }
                }
                mobs = next;
                ResizeSkillCandidates();
            }
            if (reset || Array.Exists(mobs, mob => mob.stats == null))
                InitializeActiveMobs();
            else if (changed)
                BindActiveBoss();
        }

        private void RebuildMobStats(Mob m)
        {
            if (m?.view == null || m.view.Definition == null) return;
            var def = m.view.Definition;
            m.stats = BuildMobStats(def, m.level, m.IsLinhBien, definition);
        }

        public static BambooProbeCombatDefinition.Fighter BuildMobStats(BambooProbeMobDefinition def,
            int level, bool linhBien, BambooProbeCombatDefinition definition)
        {
            var template = def.id == "nso-reference-178" ? definition.wolf : definition.bandit;
            var stats = StatsAtLevel(def.displayName, level > 0 ? level : def.level > 0 ? def.level : template.level, template);
            switch (def.id)
            {
                case "arena-53":
                    stats.speed = 1.65f; stats.melee = 1.25f; stats.ranged = 5.0f; stats.interval = 2.1f; stats.rangedHit = 0.30f;
                    break;
                case "arena-178":
                case "nso-reference-178":
                    stats.speed = 2.4f; stats.melee = 1.0f; stats.ranged = 5.2f; stats.interval = 2.05f; stats.rangedHit = 0.35f;
                    break;
                case "arena-131":
                    stats.speed = 2.4f; stats.melee = 1.0f; stats.ranged = 5.2f; stats.interval = 2.1f; stats.rangedHit = 0.35f;
                    break;
                case "arena-134":
                    stats.speed = 2.1f; stats.melee = 0.8f; stats.ranged = 5.6f; stats.interval = 1.95f; stats.rangedHit = 0.35f;
                    break;
                case "arena-222":
                    stats.speed = 2.2f; stats.melee = 1.2f; stats.ranged = 5.4f; stats.interval = 1.85f; stats.rangedHit = 0.30f;
                    break;
                case "arena-203":
                    stats.speed = 1.45f; stats.melee = 1.15f; stats.ranged = 4.8f; stats.interval = 2.15f; stats.rangedHit = 0.32f;
                    break;
                case "arena-218":
                    stats.speed = 1.85f; stats.melee = 1.4f; stats.ranged = 6.0f; stats.interval = 1.85f; stats.rangedHit = 0.30f;
                    break;
            }
            if (def.boss)
            {
                stats.hp = BossEncounterState.DefaultMaxHp;
                stats.attack = BossEncounterState.DefaultAttack;
                stats.defense = 18;
                stats.accuracy = 140;
                stats.evasion = 60;
                stats.interval = Mathf.Min(stats.interval, 1.8f);
            }
            else if (linhBien && !def.dummy)
            {
                stats.hp *= 4;
                stats.attack = Mathf.FloorToInt(stats.attack * 1.25f + .5f);
                stats.interval = Mathf.Min(stats.interval, 2.0f);
            }
            if (def.dummy) stats.hp = 60;
            return stats;
        }

        public bool DevPromoteRandomMobToLinhBien()
        {
            if (mobs == null || mobs.Length == 0) return false;
            var candidates = new List<int>();
            for (int i = 0; i < mobs.Length; i++)
            {
                var m = mobs[i];
                if (m.fixedAppearance || m.hp <= 0 || m.view == null || m.view.Definition == null) continue;
                if (m.view.Definition.boss || m.view.Definition.dummy || m.level < 8 || m.IsLinhBien) continue;
                candidates.Add(i);
            }
            if (candidates.Count == 0) return false;

            var underCap = new List<int>();
            for (int i = 0; i < candidates.Count; i++)
            {
                var c = mobs[candidates[i]];
                if (ActiveLinhBienCount(c.view.Definition.id) < MaxLinhBienPerSpeciesPerMap)
                    underCap.Add(candidates[i]);
            }
            int pick;
            if (underCap.Count > 0)
            {
                pick = underCap[UnityEngine.Random.Range(0, underCap.Count)];
            }
            else
            {
                pick = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                string targetSpecies = mobs[pick].view.Definition.id;
                for (int i = 0; i < mobs.Length; i++)
                {
                    if (!mobs[i].fixedAppearance && mobs[i].linhBien && mobs[i].view != null &&
                        mobs[i].view.Definition != null && mobs[i].view.Definition.id == targetSpecies)
                    {
                        mobs[i].linhBien = false;
                        RebuildMobStats(mobs[i]);
                        mobs[i].hp = Mathf.Min(mobs[i].hp, mobs[i].stats.hp);
                        break;
                    }
                }
            }

            var chosen = mobs[pick];
            chosen.linhBien = true;
            RebuildMobStats(chosen);
            chosen.hp = chosen.stats.hp;
            return true;
        }

        private void InitializeActiveMobs()
        {
            if (mobs == null) return;
            var countsBySpecies = new Dictionary<string, int>(StringComparer.Ordinal);
            bool hasFixedLinh = false;
            for (int i = 0; i < mobs.Length; i++)
            {
                var fm = mobs[i];
                if (fm.fixedAppearance && fm.IsLinhBien && fm.view != null && fm.view.Definition != null)
                {
                    hasFixedLinh = true;
                    string id = fm.view.Definition.id;
                    countsBySpecies[id] = countsBySpecies.TryGetValue(id, out int c) ? c + 1 : 1;
                }
            }
            for (int i = 0; i < mobs.Length; i++)
            {
                var m = mobs[i];
                if (!m.fixedAppearance)
                {
                    bool canRollLinh = m.level >= 8 && m.view != null && m.view.Definition != null && !m.view.Definition.boss && !m.view.Definition.dummy;
                    string spId = canRollLinh ? m.view.Definition.id : null;
                    int cur = spId != null && countsBySpecies.TryGetValue(spId, out int v) ? v : 0;
                    if (canRollLinh && !hasFixedLinh && cur < MaxLinhBienPerSpeciesPerMap && UnityEngine.Random.value < LinhBienChance)
                    {
                        m.linhBien = true;
                        countsBySpecies[spId] = cur + 1;
                    }
                    else
                    {
                        m.linhBien = false;
                    }
                }
                RebuildMobStats(m);
                m.bossEncounter = m.view.Definition.boss ? new BossEncounterState(m.home, m.stats.hp, m.stats.attack) : null;
                m.bossLeftAt = -1f;
                ClearStatuses(m);
                m.previous = m.position = HomePosition(m); m.hp = m.stats.hp; m.life++;
                RestPatrol(m); m.nextAttack = clock + .4f + i * .3f;
                m.hitAt = -100; m.facing = -1;
                m.animationOffset = UnityEngine.Random.Range(0f, 2f);m.flightVerticalDirection=1;
                m.flightTick=(i*7)%20;m.flightSpeedPhase=i%2;m.flightTickRemainder=0;
                m.flight=null;
                m.diving=false;m.flightRecoveryUntil=0;m.flightHoverUntil=0;
                m.engaged = false; m.passiveOnly = false; m.unreachableSince = -1;
                m.recoilLeft = 0;
                m.view.SyncFromDefinition();
                m.view.ResetPreview();
                m.view.CombatDriven = live;
                m.view.transform.position = m.position;
            }
            if (!hasFixedLinh)
            {
                // Guarantee every eligible Lv8+ species on a farm map starts with 1..3 Linh Bien.
                var missingSpecies = new Dictionary<string, List<int>>(StringComparer.Ordinal);
                for (int i = 0; i < mobs.Length; i++)
                {
                    var m = mobs[i];
                    if (m.fixedAppearance || m.level < 8 || m.view == null || m.view.Definition == null || m.view.Definition.boss || m.view.Definition.dummy)
                        continue;
                    string spId = m.view.Definition.id;
                    if (countsBySpecies.TryGetValue(spId, out int c) && c > 0) continue;
                    if (!missingSpecies.TryGetValue(spId, out var list))
                    {
                        list = new List<int>();
                        missingSpecies[spId] = list;
                    }
                    list.Add(i);
                }
                foreach (var kv in missingSpecies)
                {
                    var list = kv.Value;
                    if (list.Count == 0) continue;
                    int minPick = list.Count > 4 ? 4 : 0;
                    var picked = mobs[list[UnityEngine.Random.Range(minPick, list.Count)]];
                    picked.linhBien = true;
                    RebuildMobStats(picked);
                    picked.hp = picked.stats.hp;
                }
            }
            RandomizeMobElements();
            BindActiveBoss();
        }

        private void BindActiveBoss()
        {
            bossMobIndex = Array.FindIndex(mobs, mob => mob.bossEncounter != null);
            BossEncounter = bossMobIndex >= 0 ? mobs[bossMobIndex].bossEncounter : null;
            BossAttackFacing = -1;
            bossRecoveryUntil = 0f;
            if (BossEncounter == null) return;

            var boss = mobs[bossMobIndex];
            if (boss.hp > 0 && boss.bossLeftAt >= 0f && boss.engaged)
            {
                BossEncounter.Step(clock - boss.bossLeftAt, Array.Empty<BossParticipantSnapshot>(), out var result);
                if (result.DidReset) ApplyBossWipeReset(boss);
            }
            boss.bossLeftAt = -1f;
        }

        public void RandomizeMobElements(int? seed = null)
        {
            if (mobs == null) return;
            var rng = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
            for (int i = 0; i < mobs.Length; i++)
                mobs[i].element = (MobElement)rng.Next(2);
        }
        public void ResetPlayerCombat()
        {
            InvulnerableUntil = -100f;
            ReviveAt = -100f;
            PlayerHitAt = -100;
            PlayerDeathAt = -100;
            PlayerDamageAt = -100;
            lastAutoSwitchAt = -10f;
            ResetCombatStatsAndPools();
            ResetSkills();
            CancelPending(); actionAt = -100; actionTarget = -1; nextAttack = clock;
            foreach (var m in mobs) if (m.state == MobState.Attack || m.state == MobState.Recovery) m.state = MobState.Return;
        }
        public void CancelPending() { bool hadPending = Pending; pendingTarget = -1; if (hadPending && motor != null) motor.SetMove(0); }
        public void ClearFocus() { focus = -1; Selection = FocusMode.None; CancelPending(); }
        public void ReleaseAutoFocusForWorldTarget()
        {
            if (Selection == FocusMode.Explicit) return;
            focus = -1;
            CancelPending();
            Selection = FocusMode.Auto;
        }
        public bool TryGetNearestAutoMob(out int mobIndex, out float distance)
        {
            if (SkillsEnabled)
                return TryGetNearestSkillMob(selectedSkill, true, out mobIndex, out distance);
            mobIndex = -1;
            distance = float.MaxValue;
            for (int i = 0; i < mobs.Length; i++)
            {
                if (mobs[i].hp <= 0) continue;
                float axis = NsoMaxAxisDistance(PlayerCenter, Center(mobs[i]));
                if (axis > 6f) continue;
                float d = Vector2.Distance(PlayerCenter, Center(mobs[i]));
                if (d < distance) { mobIndex = i; distance = d; }
            }
            return mobIndex >= 0;
        }
        private bool Valid(int index, int life) => index >= 0 && index < mobs.Length && mobs[index].hp > 0 && mobs[index].life == life;
        public void Select(int index, FocusMode mode = FocusMode.Explicit)
        {
            CancelPending();
            if (index < 0 || index >= mobs.Length || mobs[index].hp <= 0) { ClearFocus(); return; }
            focus = index; focusLife = mobs[index].life; Selection = mode;
        }
        public void Cycle(int direction)
        {
            var local=new List<int>();
            var usable=new List<int>();
            for(int i=0;i<mobs.Length;i++)
            {
                if(!LocalCandidate(mobs[i]))continue;
                local.Add(i);
                if(SkillsEnabled && IsSkillCandidate(i,selectedSkill,true))usable.Add(i);
            }
            if(usable.Count>1 || usable.Count==1 && usable[0]!=focus)local=usable;
            if(local.Count==0)return;
            // Sort on input only; authored groups stay contiguous despite patrol/nearest changes.
            local.Sort((a,b)=>{
                int priority=CyclePriority(mobs[a]).CompareTo(CyclePriority(mobs[b]));
                if(priority!=0)return priority;
                int group=string.CompareOrdinal(mobs[a].spawnGroup,mobs[b].spawnGroup);
                return group!=0?group:a.CompareTo(b);
            });
            int current=local.IndexOf(focus),step=direction<0?-1:1;
            int next=current<0?(step>0?0:local.Count-1):(current+step+local.Count)%local.Count;
            Select(local[next]);
        }
        private static float NsoMaxAxisDistance(Vector2 a,Vector2 b)=>Mathf.Max(Mathf.Abs(a.x-b.x),Mathf.Abs(a.y-b.y));
        private bool LocalCandidate(Mob m)=>m.hp>0 && NsoMaxAxisDistance(PlayerCenter,Center(m))<=12;
        private int CyclePriority(Mob m)=>Mathf.Abs(motor.Position.y-m.home.y)<.12f ?
            motor.Position.x>=m.walkX.x && motor.Position.x<=m.walkX.y?0:1 : HasSight(PlayerCenter,Center(m))?2:3;
        public void SelectAt(Vector2 world)
        {
            int chosen = -1; float distance = float.MaxValue;
            for (int i = 0; i < mobs.Length; i++)
            {
                var m=mobs[i];if(!LocalCandidate(m))continue;
                var size=m.view.Definition.statusSize*m.view.Definition.visualScale*(m.IsLinhBien?1.25f:1);
                var bounds=new Rect(m.position.x-size.x/2-.1f,m.position.y-.1f,size.x+.2f,size.y+.2f);
                float d=(world-bounds.center).sqrMagnitude;
                if(bounds.Contains(world) && d<distance){chosen=i;distance=d;}
            }
            if(chosen<0)return;
            if(chosen==focus && Selection==FocusMode.Explicit)Select(chosen,FocusMode.Auto);
            else Select(chosen);
        }
        private void AcquireAuto()
        {
            if (SkillsEnabled) { AcquireSkillFocus(selectedSkill); return; }
            int nearest = -1; float distance = 6;
            for (int i = 0; i < mobs.Length; i++)
            {
                float d = NsoMaxAxisDistance(PlayerCenter, Center(mobs[i]));
                if (mobs[i].hp > 0 && d < distance) { nearest = i; distance = d; }
            }
            if (nearest >= 0) Select(nearest, FocusMode.Auto);
            else Selection = FocusMode.Auto;
        }
        private void InvalidateFocus(bool outOfRetention=false)
        {
            var oldMode=Selection;
            ClearFocus();
            if(oldMode==FocusMode.Explicit)
            {
                // A hunt owns its next target. Let it finish the drop pass before
                // choosing another mob, without falling back to proximity targeting.
                if (TryGetComponent<BambooProbeInput>(out var input))
                {
                    if (input.Hunting) return;
                    input.StopAutoAttack();
                }
                if(!outOfRetention)return;
            }
            if(PlayerHP>0 && oldMode!=FocusMode.None)AcquireAuto();
        }
        public void Execute()
        {
            if (SkillsEnabled) { ExecuteSkill(); return; }
            CancelPending();
            if (!live || PlayerHP <= 0) return;
            if (!CanAttackWithWeapon) { Feedback = "Cần trang bị vũ khí để tấn công"; return; }
            if (visual.UseBow) { Feedback = "Bản thử này dùng Kiếm; F2 đổi lại Kiếm"; return; }
            if (!Valid(focus, focusLife)) AcquireAuto();
            if (!Valid(focus, focusLife)) { Feedback = "Không có mục tiêu trong vùng tìm"; return; }
            float ready = Mathf.Max(nextAttack, actionAt + definition.playerLock);
            if (ready - clock > .1801f) { Feedback = "Đang hồi chiêu"; return; }
            if (ready > clock)
            {
                pendingTarget = focus; pendingLife = focusLife; pendingUntil = clock + .18f;
                Feedback = "Đã đệm một đòn"; return;
            }
            if (InPlayerRange(mobs[focus])) { StartPlayer(focus); return; }
            var m = mobs[focus];
            // Only this authored continuous ledge permits bounded approach; no cross-tier navigation.
            if (CanApproach(m))
            {
                pendingTarget = focus; pendingLife = focusLife; pendingUntil = clock + .8f;
                Feedback = "Đang tiếp cận trong cùng nền";
            }
            else Feedback = "Ngoài tầm / khác nền; giữ mục tiêu";
        }
        private bool CanApproach(Mob m) => motor.Grounded && Mathf.Abs(motor.Position.y - m.position.y) < .12f &&
            motor.Position.x >= m.walkX.x && motor.Position.x <= m.walkX.y &&
            Mathf.Abs(motor.Position.x - m.position.x) <= definition.playerRange + 1.5f && HasSight(PlayerCenter, Center(m));
        private static Vector2 Center(Mob m) => m.position + Vector2.up * .8f;
        private bool InPlayerRange(Mob m) => Mathf.Abs(PlayerCenter.y - Center(m).y) <= 1 &&
            Vector2.Distance(PlayerCenter, Center(m)) <= definition.playerRange && HasSight(PlayerCenter, Center(m));
        private void StartPlayer(int index)
        {
            var m = mobs[index]; pendingTarget = -1;
            actionTarget = index; actionLife = m.life; actionAt = clock;
            actionResolved = false; actionOrigin = PlayerCenter;
            actionFacing = m.position.x >= motor.Position.x ? 1 : -1;
            attackSnapshot = EffectiveAttack; actionAir = !motor.Grounded;
            nextAttack = clock + definition.playerCooldown; PlayerCasts++;
            Feedback = "Kiếm Tân Lữ";
            OnPlayerSkillCast?.Invoke(0);
        }
        public void Step(float dt)
        {
            if (dt <= 0 || float.IsNaN(dt) || float.IsInfinity(dt)) throw new ArgumentOutOfRangeException(nameof(dt));
            if (!live) return;
            clock += dt;
            if (motor != null)
            {
                playerPrevious = playerCurrent;
                playerCurrent = motor.Position;
            }
            if(focus>=0)
            {
                if(!Valid(focus,focusLife))InvalidateFocus();
                else if(!LocalCandidate(mobs[focus]))InvalidateFocus(outOfRetention:true);
            }
            else if(!SkillsEnabled && Selection==FocusMode.Auto && PlayerHP>0)AcquireAuto();
            if (PracticeLocked) { StepPractice(dt); return; }
            if (SkillsEnabled) StepSkills();
            if (InPractice) { StepPractice(dt); return; }
            if (!SkillsEnabled && Pending)
            {
                if (clock > pendingUntil + .0001f || !Valid(pendingTarget, pendingLife) || PlayerHP <= 0 || visual.UseBow || !CanAttackWithWeapon) CancelPending();
                else if (clock + .0001f >= nextAttack && !PlayerActing)
                {
                    if (InPlayerRange(mobs[pendingTarget])) StartPlayer(pendingTarget);
                    else if (CanApproach(mobs[pendingTarget]))
                        motor.SetMove(Mathf.Sign(mobs[pendingTarget].position.x - motor.Position.x));
                    else CancelPending();
                }
            }
            if (!SkillsEnabled && !actionResolved && actionTarget >= 0 && clock + .0001f >= actionAt + definition.playerHit)
            {
                actionResolved = true;
                if (PlayerHP > 0 && Valid(actionTarget, actionLife))
                {
                    var m = mobs[actionTarget];
                    if (Vector2.Distance(actionOrigin, Center(m)) <= definition.playerRange && Mathf.Abs(actionOrigin.y - Center(m).y) <= 1 && HasSight(actionOrigin, Center(m)))
                    {
                        int damage = RollDamage(attackSnapshot, m.stats.defense, EffectiveAccuracy, m.stats.evasion, true, out bool critical, EffectiveCritChance);
                        HurtMob(actionTarget, damage, actionFacing, critical); ResolvedHits++;
                    }
                    else Feedback = "Hụt: mục tiêu rời tầm";
                }
            }
            foreach (var m in mobs) m.previous = m.position;
            foreach (var m in mobs) StepMob(m, dt);
            StepBossEncounter(dt);
        }

        private const float BossAggroRange = 6.5f;
        private const float BossArenaVerticalMargin = 5.5f;
        private const float BossChaseSpeed = 3.2f;

        private void StepBossEncounter(float dt)
        {
            if (bossMobIndex < 0 || bossMobIndex >= mobs.Length || BossEncounter == null || !AIEnabled) return;
            var boss = mobs[bossMobIndex];
            if (boss.hp <= 0) return;

            BossEncounter.CurrentPosition = boss.position;
            bossParticipants.Clear();
            bool inMeleeRange = false;
            bool inDiaChanRange = false;
            if (motor != null)
            {
                float dx = Mathf.Abs(motor.Position.x - boss.position.x);
                float dy = Mathf.Abs(motor.Position.y - boss.position.y);
                bool insideBossArena = BossEncounter.IsInsideCombatArea(motor.Position) && dy <= BossArenaVerticalMargin;
                inMeleeRange = dx <= 2.35f && dy <= 1.6f;
                inDiaChanRange = dx <= 5.5f && dy <= 2.5f;
                bool aggroTriggered = insideBossArena &&
                    (boss.engaged || (PlayerHP > 0 && dx <= BossAggroRange && dy <= 3.0f));
                if (aggroTriggered)
                {
                    if (!boss.engaged && PlayerHP > 0)
                        boss.engaged = true;
                    bossParticipants.Add(new BossParticipantSnapshot
                    {
                        PlayerId = "player",
                        Position = motor.Position,
                        IsAlive = PlayerHP > 0,
                        IsConnected = true
                    });
                }
            }

            if (!boss.engaged && !BossEncounter.ActiveAction.Active && bossParticipants.Count == 0 && BossEncounter.CurrentHp == BossEncounter.MaxHp)
                return;

            var preStepAction = BossEncounter.ActiveAction;
            BossEncounter.Step(
                dt,
                bossParticipants,
                out var bossEv,
                allowMeleeStart: inMeleeRange || BossEncounter.ActiveAction.Active,
                allowDiaChanStart: inDiaChanRange || BossEncounter.ActiveAction.Active);
            if (bossEv.DidReset)
            {
                ApplyBossWipeReset(boss);
                return;
            }

            if (bossEv.TriggeredCuongMachThisStep)
            {
                OnBossCuongMachTriggered?.Invoke(boss.position);
                if (cachedCamera == null) cachedCamera = FindAnyObjectByType<BambooProbeCamera>();
                cachedCamera?.TriggerShake(0.32f, 0.38f);
                BambooProbeCombatText.SpawnWorldFeedback(boss.position + Vector2.up * 2.4f, "CUỒNG MẠCH!", new Color(1f, 0.25f, 0.18f), 1.35f);
                if (cachedUiRouter == null) cachedUiRouter = FindAnyObjectByType<HuyenLo.Probes.UI.ArenaUiRouter>();
                cachedUiRouter?.ShowToast(false, "Huyền Nham Cự Thú tiến vào Cuồng Mạch!");
            }

            if (bossEv.StartedAction)
            {
                BossAttackFacing = motor != null && PlayerCenter.x >= Center(boss).x ? 1 : -1;
                boss.facing = BossAttackFacing;
                boss.attackFacing = BossAttackFacing;
                boss.state = MobState.Attack;
                boss.actionAt = clock;
                boss.ranged = false;
                boss.resolved = false;
                boss.engaged = true;
                OnBossPatternStarted?.Invoke(bossEv.StartedPattern, BossEncounter.ActiveAction.OriginPosition, BossAttackFacing);
            }

            if (bossEv.ResolvedAction)
            {
                var resolved = bossEv.StartedAction ? BossEncounter.ActiveAction : preStepAction;
                boss.resolved = true;
                boss.state = MobState.Recovery;
                bossRecoveryUntil = clock + 0.30f;

                bossRockZonesBuffer[0] = resolved.RockZone0;
                bossRockZonesBuffer[1] = resolved.RockZone1;
                bossRockZonesBuffer[2] = resolved.RockZone2;
                OnBossPatternResolved?.Invoke(bossEv.ResolvedPattern, resolved.OriginPosition, BossAttackFacing, bossRockZonesBuffer, resolved.RockZoneCount);

                if (motor != null && PlayerHP > 0)
                {
                    bool hit = false;
                    switch (bossEv.ResolvedPattern)
                    {
                        case BossPattern.Basic:
                            hit = Mathf.Abs(PlayerCenter.x - Center(boss).x) <= 2.1f &&
                                  (PlayerCenter.x - Center(boss).x) * BossAttackFacing >= -0.45f &&
                                  Mathf.Abs(PlayerCenter.y - Center(boss).y) <= 1.35f;
                            break;

                        case BossPattern.NhamTrao:
                            float coneDx = (PlayerCenter.x - resolved.OriginPosition.x) * BossAttackFacing;
                            hit = coneDx >= -0.35f && coneDx <= 2.95f &&
                                  Mathf.Abs(motor.Position.y - resolved.OriginPosition.y) <= 1.45f;
                            break;

                        case BossPattern.DiaChan:
                            if (Mathf.Abs(motor.Position.x - resolved.OriginPosition.x) <= 5.5f)
                            {
                                if (motor.Position.y > resolved.OriginPosition.y + 0.55f)
                                {
                                    Feedback = "Né Địa Chấn!";
                                    BambooProbeCombatText.SpawnWorldFeedback(PlayerCenter + Vector2.up * 0.6f, "Né!", new Color(0.45f, 0.95f, 0.65f), 0.9f);
                                }
                                else
                                {
                                    hit = true;
                                }
                            }
                            break;

                        case BossPattern.NhamThachRoi:
                            int zoneCount = Mathf.Clamp(resolved.RockZoneCount, 0, 3);
                            for (int z = 0; z < zoneCount; z++)
                            {
                                Vector2 zonePos = z == 0 ? resolved.RockZone0 : z == 1 ? resolved.RockZone1 : resolved.RockZone2;
                                if (Mathf.Abs(motor.Position.x - zonePos.x) <= 1.6f &&
                                    Mathf.Abs(motor.Position.y - zonePos.y) <= 1.6f)
                                {
                                    hit = true;
                                    break;
                                }
                            }
                            break;
                    }

                    if (hit)
                        ApplyBossPatternDamage(boss, bossEv.ResolvedPowerMultiplier, BossAttackFacing);
                }
            }
        }

        private void ApplyBossWipeReset(Mob boss)
        {
            BossEncounter.ClearResetPending();
            bossRecoveryUntil = 0f;
            if (boss.hp == boss.stats.hp && !boss.engaged && boss.state == MobState.Idle) return;
            boss.hp = boss.stats.hp;
            boss.previous = boss.position = HomePosition(boss);
            boss.state = MobState.Idle;
            boss.engaged = false;
            boss.passiveOnly = false;
            boss.unreachableSince = -1;
            boss.nextAttack = clock + .5f;
            ClearStatuses(boss);
            RestPatrol(boss);
            if (focus == bossMobIndex) InvalidateFocus();
        }

        private void ApplyBossPatternDamage(Mob boss, float powerMultiplier, int attackFacing)
        {
            if (clock < InvulnerableUntil)
            {
                Feedback = "Miễn thương sau hồi sinh";
                return;
            }
            int damage = RollDamage(boss.stats.attack * powerMultiplier, EffectiveDefense, boss.stats.accuracy, EffectiveEvasion, false, out _);
            if (!Invulnerable) PlayerHP = Mathf.Max(0, PlayerHP - damage);
            PlayerDamage = damage;
            PlayerDamageAt = clock;
            if (damage > 0)
            {
                PlayerHitAt = clock;
                PlayerHitDirection = attackFacing;
                PlayerHitPoint = PlayerCenter;
            }
            Feedback = damage == 0 ? "Bạn né đòn" : "Bị đánh −" + damage + " HP";
            if (PlayerHP == 0)
            {
                PlayerDeathAt = clock;
                CancelPending();
                actionTarget = -1;
                actionAt = -100;
                motor.ClearInput();
                Feedback = IsInMockZone() ? "Bạn đã kiệt sức" : "Bạn đã kiệt sức · F5 hồi sinh";
            }
        }

        public int ActiveLinhBienCount()
        {
            if (mobs == null) return 0;
            int count = 0;
            for (int i = 0; i < mobs.Length; i++)
                if (mobs[i].hp > 0 && mobs[i].IsLinhBien) count++;
            return count;
        }

        public int ActiveLinhBienCount(string speciesId)
        {
            if (mobs == null || string.IsNullOrEmpty(speciesId)) return 0;
            int count = 0;
            for (int i = 0; i < mobs.Length; i++)
            {
                var m = mobs[i];
                if (m.hp > 0 && m.IsLinhBien && m.view != null && m.view.Definition != null && m.view.Definition.id == speciesId)
                    count++;
            }
            return count;
        }
        public static int Damage(float attack, int defense, float variation, bool crit)
            => Mathf.Max(1, Mathf.FloorToInt(attack * 100f / (100 + defense) * variation * (crit ? 1.5f : 1) + .5f));
        public static int RollDamage(float attack, int defense, int accuracy, int evasion, bool player, out bool critical, float critChance = 0.05f)
        {
            critical = false;
            float evade = .02f + .43f * evasion / (evasion + 2.5f * accuracy);
            if (UnityEngine.Random.value < evade) return 0;
            float variation = UnityEngine.Random.Range(.95f, 1.05f);
            critical = player && UnityEngine.Random.value < critChance;
            return Damage(attack, defense, variation, critical);
        }
        public void HurtMob(int index, int damage, int strikeFacing = 0, bool critical = false, bool recoil = true, bool direct = true, int skillIndex = -1)
        {
            if (index < 0 || index >= mobs.Length || damage < 0) throw new ArgumentOutOfRangeException();
            if (PracticeLocked) return;
            if(TestDamageEnabled && direct && damage>0) damage=TestDamage;
            var m = mobs[index]; if (m.hp <= 0) return;
            int lost = Mathf.Min(damage, m.hp); m.hp -= lost;
            if (index == bossMobIndex && BossEncounter != null && lost > 0)
                BossEncounter.RecordDamage("player", lost);
            if (lost > 0)
            {
                m.hitAt = clock; m.engaged = true; m.passiveOnly = false;
                m.hitDirection = strikeFacing == 0 ? (PlayerCenter.x <= Center(m).x ? 1 : -1) : (strikeFacing > 0 ? 1 : -1);
                if (recoil) m.recoilLeft = m.IsFlying || m.view.Definition.boss || m.view.Definition.dummy ? 0 : 6f / 32;
                if (!string.IsNullOrEmpty(m.spawnGroup))
                {
                    int assisted = 0;
                    foreach (var ally in mobs)
                    {
                        if (ally == m || ally.hp <= 0 || ally.spawnGroup != m.spawnGroup || ally.state == MobState.Return || ally.engaged)
                            continue;
                        ally.engaged = true;
                        ally.passiveOnly = false;
                        ally.nextAttack = Mathf.Max(ally.nextAttack, clock + 0.65f);
                        if (++assisted >= 1) break;
                    }
                }
            }
            m.view.ShowDamage(lost, critical);
            Feedback = lost == 0 ? "Quái né đòn" : "−" + lost + " HP";
            if (m.hp == 0)
            {
                if (m == opponent) return;
                m.state = MobState.Dead;
                m.deathAt = clock;
                if (focus == index) InvalidateFocus();
                OnMobDied?.Invoke(new MobDeathInfo(
                    m.view != null && m.view.Definition != null ? m.view.Definition.id : m.stats?.id,
                    m.stats != null ? m.stats.level : m.level,
                    m.position,
                    m.view != null && m.view.Definition != null && m.view.Definition.dummy,
                    m.IsLinhBien,
                    m.view != null && m.view.Definition != null && m.view.Definition.boss,
                    skillIndex, IsInMockZone() ? cachedZoneManager.CurrentZoneId : null));
            }
        }
        // Offline Q8 reserves the next eligible respawn. Never replace a fighting elite.
        public bool ReserveForestElite { get; set; }

        private bool CanSpawnForestElite(Mob candidate)
        {
            return ReserveForestElite && candidate?.view?.Definition != null &&
                candidate.view.Definition.id == "arena-131" &&
                ActiveLinhBienCount("arena-131") < MaxLinhBienPerSpeciesPerMap;
        }

        private void StepMob(Mob m, float dt)
        {
            if (m.state == MobState.Dead)
            {
                float respawnDelay = m.view != null && m.view.Definition != null && m.view.Definition.boss ? 60f : definition.respawn;
                if (clock - m.deathAt >= respawnDelay)
                {
                    if (!m.fixedAppearance)
                    {
                        bool canRollLinh = m.level >= 8 && m.view != null && m.view.Definition != null && !m.view.Definition.boss && !m.view.Definition.dummy;
                        if (canRollLinh)
                        {
                            int spActive = ActiveLinhBienCount(m.view.Definition.id);
                            if (spActive >= MaxLinhBienPerSpeciesPerMap)
                                m.linhBien = false;
                            else
                                m.linhBien = CanSpawnForestElite(m) || UnityEngine.Random.value < LinhBienChance;
                        }
                        else
                        {
                            m.linhBien = false;
                        }
                    }
                    RebuildMobStats(m);
                    m.hp = m.stats.hp; m.life++; m.previous = m.position = HomePosition(m); m.state = MobState.Idle;
                    m.nextAttack = clock + .5f;
                    m.hitAt = -100; m.recoilLeft = 0; m.engaged = false; m.passiveOnly = false; m.unreachableSince = -1;
                    m.diving=false;m.flightRecoveryUntil=0;m.flightHoverUntil=0;
                    ClearStatuses(m);
                    RestPatrol(m);
                    if (Array.IndexOf(mobs, m) == bossMobIndex && BossEncounter != null)
                        BossEncounter.ResetEncounter();
                }
                return;
            }
            if (SkillsEnabled && StepStatuses(m, dt)) return;
            if (SkillsEnabled && clock < m.slowUntil) dt *= .85f;
            if (m.view.Definition.dummy) { m.state = MobState.Idle; return; }
            if (m.recoilLeft > 0)
            {
                float displacement = Mathf.Min(m.recoilLeft, 60f / 32 * dt);
                MoveMob(m, Mathf.Clamp(m.position.x + m.hitDirection * displacement, m.walkX.x, m.walkX.y), displacement);
                m.recoilLeft -= displacement;
                dt = 0; // Recoil owns translation briefly; action/AI clocks continue normally.
            }
            if (!AIEnabled) { m.state = MobState.Idle; return; }
            if (m.view.Definition.boss && BossEncounter != null)
            {
                StepBossMovement(m, dt);
                return;
            }
            Vector2 delta = PlayerCenter - Center(m);
            float effectiveLeash = m.passiveOnly ? (m.IsFlying ? 5.6f : 4.8f) : definition.leash;
            float effectiveRanged = m.passiveOnly ? Mathf.Min(m.stats.ranged, m.IsFlying ? 5.2f : 4.2f) : m.stats.ranged;
            float unreachableGrace = m.passiveOnly ? 0.8f : 2.2f;
            bool playerValid = PlayerHP > 0 && Vector2.Distance(PlayerCenter, m.home + Vector2.up * .8f) <= effectiveLeash;
            if (!playerValid && m.engaged) m.state = MobState.Return;
            if (m.state == MobState.Return)
            {
                if (Mathf.Abs(m.home.x - m.position.x) > .02f) m.facing = m.home.x > m.position.x ? 1 : -1;
                if (m.IsFlying)
                {
                    Vector2 homePos = HomePosition(m);
                    Vector2 before = m.position;
                    FlyTo(m, homePos, m.stats.speed * 0.85f * dt);
                    if ((m.position - before).sqrMagnitude <= 1e-8f)
                    {
                        m.unreachableSince = m.unreachableSince < 0f ? clock : m.unreachableSince;
                        if (clock - m.unreachableSince >= 2.0f) m.position = homePos;
                    }
                    else
                    {
                        m.unreachableSince = -1f;
                    }
                }
                else
                {
                    MoveMob(m, m.home.x, m.stats.speed * 0.78f * dt);
                }
                if (Vector2.Distance(m.position, HomePosition(m)) < .05f) { m.position = HomePosition(m); RestPatrol(m); m.engaged = false; m.passiveOnly = false; m.unreachableSince = -1; m.nextAttack = clock + .5f; }
                return;
            }
            if (m.state == MobState.Attack || m.state == MobState.Recovery)
            {
                float age = clock - m.actionAt;
                m.aim = PlayerCenter;
                if(m.diving)
                {
                    float travel=m.resolved?Mathf.InverseLerp(definition.mobHit,definition.mobLock,age):
                        Mathf.InverseLerp(.06f,definition.mobHit,age);
                    Vector2 next=m.resolved?Vector2.Lerp(m.diveTarget,m.origin,travel):Vector2.Lerp(m.origin,m.diveTarget,travel);
                    if(HasSight(Center(m),next+Vector2.up*.8f))m.position=next;
                }
                else if(!m.ranged && !m.IsFlying && dt>0)
                {
                    float strike=m.resolved
                        ? 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(definition.mobHit+.05f,definition.mobLock,age))
                        : Mathf.SmoothStep(0,1,Mathf.InverseLerp(definition.mobHit*.36f,definition.mobHit,age));
                    MoveMob(m,Mathf.Lerp(m.origin.x,m.strikeX,strike),m.stats.speed*5*dt);
                }
                float hitDelay = m.ranged ? (m.rangedHitAt > 0f ? m.rangedHitAt : m.stats.rangedHit) : definition.mobHit;
                if (!m.resolved && age + .0001f >= hitDelay)
                {
                    m.resolved = true;
                    Vector2 hitOrigin=(m.ranged?m.origin:m.position)+Vector2.up*.8f;
                    Vector2 hitDelta = PlayerCenter - hitOrigin;
                    bool hit = PlayerHP > 0 && HasSight(hitOrigin,PlayerCenter) && (m.diving
                        ? hitDelta.sqrMagnitude<=.80f*.80f
                        : m.ranged
                        ? InMobRangedRange(hitDelta, effectiveRanged) && (!m.IsFlying || Mathf.Abs(hitDelta.y) <= 2.8f)
                        : Mathf.Abs(hitDelta.x) <= m.stats.melee && Mathf.Abs(hitDelta.y) <= 1 && hitDelta.x * m.attackFacing >= -0.35f);
                    m.aim = PlayerCenter;
                    if (hit)
                    {
                        m.effectReleased = true;
                        if (clock < InvulnerableUntil)
                        {
                            Feedback = "Miễn thương sau hồi sinh";
                        }
                        else
                        {
                            int damage = RollDamage(m.stats.attack, EffectiveDefense, m.stats.accuracy, EffectiveEvasion, false, out _);
                            if (!Invulnerable) PlayerHP = Mathf.Max(0, PlayerHP - damage);
                            PlayerDamage = damage; PlayerDamageAt = clock;
                            if (damage > 0) { PlayerHitAt = clock; PlayerHitDirection = m.attackFacing; PlayerHitPoint = PlayerCenter; }
                            Feedback = damage == 0 ? "Bạn né đòn" : "Bị đánh −" + damage + " HP";
                            if (PlayerHP == 0) { PlayerDeathAt = clock; CancelPending(); actionTarget = -1; actionAt = -100; motor.ClearInput(); Feedback = IsInMockZone() ? "Bạn đã kiệt sức" : "Bạn đã kiệt sức · F5 hồi sinh"; }
                        }
                    }
                }
                float endLock = MobActionDuration(m);
                if (age >= endLock && m.resolved)
                {
                    m.state=MobState.Idle;
                    if(m.diving)
                    {
                        m.diving=false;
                        m.flightRecoveryUntil=clock+.25f;
                        m.flightHoverUntil=m.flightRecoveryUntil+.20f;
                    }
                }
                else if (m.resolved) m.state = MobState.Recovery;
                return;
            }
            if(m.IsFlying && (clock<m.flightRecoveryUntil || clock<m.flightHoverUntil))
            {
                m.state = MobState.Idle;
                return;
            }
            m.groundApproachX = null;
            bool passive = (m.IsFlying
                    ? Vector2.Distance(PlayerCenter, Center(m)) <= 4.6f && Mathf.Abs(PlayerCenter.y - Center(m).y) <= 2.35f && HasSight(Center(m), PlayerCenter)
                    : Mathf.Abs(motor.Position.y - m.home.y) <= .12f) &&
                PlayerCenter.x >= Mathf.Max(m.walkX.x, m.home.x - 1.5f) - .625f &&
                PlayerCenter.x <= Mathf.Min(m.walkX.y, m.home.x + 1.5f) + .625f;
            if (!m.engaged && (!playerValid || !passive))
            {
                Patrol(m, dt);
                return;
            }
            bool melee = !m.IsFlying && CanMobMeleeFrom(m, m.position.x);
            bool ranged = InMobRangedRange(delta, effectiveRanged) && (!m.IsFlying || Mathf.Abs(delta.y) <= 2.6f) && HasSight(Center(m), PlayerCenter);
            var nearest = new Vector2(Mathf.Clamp(PlayerCenter.x, m.walkX.x, m.walkX.y), Center(m).y);
            bool canMove = Mathf.Abs(nearest.x - m.position.x) > .08f && HasSight(Center(m), nearest);
            bool onLevel = m.IsFlying ? Mathf.Abs(motor.Position.y - m.position.y) <= 2.6f : Mathf.Abs(motor.Position.y - m.home.y) <= .12f;
            bool inWalkRegion = PlayerCenter.x>=m.walkX.x && PlayerCenter.x<=m.walkX.y;
            bool sameFloor = onLevel && inWalkRegion;
            bool canApproach = m.IsFlying?sameFloor && HasSight(Center(m),PlayerCenter):canMove && sameFloor;
            bool canReach = melee || ranged || canApproach || (canMove &&
                InMobRangedRange(PlayerCenter - nearest, effectiveRanged) && HasSight(nearest, PlayerCenter));
            if (!canReach)
            {
                if (m.engaged)
                {
                    m.state = MobState.Idle;
                    if (m.unreachableSince < 0) m.unreachableSince = clock;
                    if (clock - m.unreachableSince >= unreachableGrace) m.state = MobState.Return;
                }
                else Patrol(m, dt);
                return;
            }
            if (!m.engaged) m.passiveOnly = true;
            m.engaged = true; m.unreachableSince = -1;
            if (melee || ranged)
            {
                bool afterRanged = m.ranged && m.resolved && !m.IsFlying && !m.view.Definition.boss;
                Vector2 bite=new Vector2(Mathf.Clamp(motor.Position.x-m.facing*.44f,m.walkX.x,m.walkX.y),
                    Mathf.Clamp(motor.Position.y+.15f,m.home.y-1.5f,m.home.y+3.15f));
                bool dive=m.IsFlying && delta.sqrMagnitude<=2.35f*2.35f &&
                    (bite+Vector2.up*.8f-PlayerCenter).sqrMagnitude<=.65f*.65f && HasSight(Center(m),bite+Vector2.up*.8f);
                string rangedReason = m.IsFlying ? "Chưa có đường lao cắn" : !onLevel ? "Khác tầng" : !inWalkRegion ? "Đích ngoài vùng đi" : "Vướng nền hoặc vách";
                bool canAttackNow = clock >= m.nextAttack;
                if (!melee && !dive && canApproach && (!m.IsFlying || (!canAttackNow && m.position.y > motor.Position.y + .85f)))
                {
                    if (Mathf.Abs(delta.x) > .08f) m.facing = delta.x > 0 ? 1 : -1;
                    rangedReason = Approach(m, dt, afterRanged) ?? rangedReason;
                    if (m.state == MobState.Chase) return;
                }
                m.state = MobState.Idle;
                if (canAttackNow)
                {
                    if (Mathf.Abs(delta.x) > .08f) m.facing = delta.x > 0 ? 1 : -1;
                    m.state = MobState.Attack; m.diving=dive;m.diveTarget=bite;
                    m.ranged = !melee && !dive; m.actionAt = clock;
                    if (m.ranged)
                    {
                        float dist = Vector2.Distance(Center(m), PlayerCenter);
                        float rel = MobRangedRelease(m.stats.rangedHit);
                        m.rangedHitAt = Mathf.Max(m.stats.rangedHit, rel + Mathf.Clamp(dist / 6.5f, 0.28f, 0.68f));
                    }
                    else
                    {
                        m.rangedHitAt = 0f;
                    }
                    m.rangedReason = m.ranged ? rangedReason : null;
                    m.origin = m.position; m.aim = PlayerCenter; m.attackFacing = m.facing; m.resolved = false; m.effectReleased = false;
                    if(!m.ranged && !dive)
                    {
                        float stop=Mathf.Clamp(MobWidth(m)*.4f,.32f,.85f);
                        float forward=Mathf.Clamp(delta.x*m.attackFacing-stop,0,m.view.Definition.projectile?.36f:.22f);
                        m.strikeX=Mathf.Clamp(m.origin.x+forward*m.attackFacing,m.walkX.x,m.walkX.y);
                    }
                    if (m.ranged && (m.view.Definition.projectile || m.view.Definition.id == "nso-reference-178"))
                    {
                        if (m.flight == null) m.flight = new HomingFlight();
                        Vector2 muzzle=m.view.Definition.id switch
                        {
                            "arena-53"=>new Vector2(34,33),
                            "arena-131"=>new Vector2(44,42),
                            "arena-134"=>new Vector2(38,44),
                            _=>new Vector2(65,57)
                        };
                        muzzle.x*=m.attackFacing;
                        m.flight.Start(m.position+muzzle*m.view.Definition.visualScale/96,PlayerCenter);
                    }
                    m.nextAttack = clock + m.stats.interval;
                }
                else if (m.IsFlying) Patrol(m,dt);
                else if (afterRanged && !melee) RepositionAfterRanged(m, dt);
                else if (!m.IsFlying && sameFloor && HasSight(Center(m), nearest)) { if (Mathf.Abs(delta.x) > .08f) m.facing = delta.x > 0 ? 1 : -1; Approach(m, dt); }
            }
            else
            {
                if (Mathf.Abs(delta.x) > .08f) m.facing = delta.x > 0 ? 1 : -1;
                Approach(m, dt);
            }
        }
        private static bool InMobRangedRange(Vector2 delta, float range) => delta.sqrMagnitude <= range * range;

        private bool CanMobMeleeFrom(Mob m, float x)
        {
            var origin = new Vector2(x, Center(m).y);
            var delta = PlayerCenter - origin;
            return Mathf.Abs(delta.x) <= m.stats.melee && Mathf.Abs(delta.y) <= 1 && HasSight(origin,PlayerCenter);
        }

        private string Approach(Mob m, float dt, bool afterRanged = false)
        {
            float side = PlayerCenter.x - m.position.x >= 0 ? 1 : -1;
            if(m.IsFlying)
            {
                Vector2 lane = m.walkX.y > m.walkX.x ? m.walkX : m.patrolX;
                var flightTarget = new Vector2(Mathf.Clamp(PlayerCenter.x - side * .9f, lane.x, lane.y), Mathf.Clamp(motor.Position.y + .45f, m.home.y - 1.5f, m.home.y + 3.15f));
                var before = m.position;
                FlyTo(m, flightTarget, m.stats.speed * dt);
                m.state = (m.position - before).sqrMagnitude > .00001f ? MobState.Chase : MobState.Idle;
                return null;
            }
            float target = GroundStagingTarget(m, PlayerCenter.x - side * m.stats.melee * .85f, side);
            m.groundApproachX = target;
            float step = Mathf.Abs(target - m.position.x);
            if (step <= .0001f)
            { m.state = MobState.Idle; return "Cụm quái giữ chỗ"; }
            // Resume pursuit once an opening leads past the firing spot, without undoing the backstep each tick.
            bool heldAtFiringSpot = afterRanged && side == m.attackFacing && side * (target - m.origin.x) <= .08f;
            bool opensMelee = (heldAtFiringSpot || step<=.02f) && CanMobMeleeFrom(m, target);
            if (heldAtFiringSpot && !opensMelee)
            { m.state = MobState.Idle; return "Cụm quái giữ chỗ · chưa vào tầm cận"; }
            GroundStep(m, target, dt, opensMelee ? .0001f : .02f);
            return m.state == MobState.Chase ? null : "Bước áp sát bị chặn";
        }

        private void RepositionAfterRanged(Mob m, float dt)
        {
            int side = m.attackFacing;
            if (side * (PlayerCenter.x - m.position.x) <= .08f || side * (m.position.x - m.origin.x) > .08f) return;
            float x = GroundStagingTarget(m, m.origin.x - side * .45f, -side);
            float remaining=Mathf.Abs(x - m.position.x);
            if (remaining <= .02f) return;
            var target = new Vector2(x, Center(m).y);
            if (InMobRangedRange(PlayerCenter - target, m.stats.ranged) && HasSight(target, PlayerCenter))
                GroundStep(m, x, dt * Mathf.Lerp(.35f,.65f,remaining/.15f));
        }

        private float GroundStagingTarget(Mob m, float target, float side)
        {
            int index = Array.IndexOf(mobs, m);
            for (int i = 0; i < mobs.Length; i++)
            {
                var other = mobs[i];
                if (other == m || other.hp <= 0 || other.state == MobState.Return || other.IsFlying || other.view.Definition.dummy ||
                    Mathf.Abs(other.previous.y - m.previous.y) > .12f || other.previous.x < m.walkX.x || other.previous.x > m.walkX.y) continue;
                float ahead = side * (other.previous.x - m.previous.x);
                if (ahead > .001f || (Mathf.Abs(ahead) <= .001f && i < index))
                {
                    float gap=Mathf.Max(1.1f,(MobWidth(m)+MobWidth(other))*.5f);
                    target = side > 0 ? Mathf.Min(target, other.previous.x - gap) : Mathf.Max(target, other.previous.x + gap);
                }
            }
            target = Mathf.Clamp(target, m.walkX.x, m.walkX.y);
            return side > 0 ? Mathf.Max(m.position.x, target) : Mathf.Min(m.position.x, target);
        }

        private void StepBossMovement(Mob m, float dt)
        {
            if (BossEncounter.ActiveAction.Active)
            {
                m.facing = BossAttackFacing;
                m.state = MobState.Attack;
                return;
            }
            if (m.state == MobState.Recovery)
            {
                if (clock >= bossRecoveryUntil)
                    m.state = MobState.Idle;
                return;
            }
            if (!string.IsNullOrEmpty(BossEncounter.CurrentTargetId) && PlayerHP > 0 && motor != null)
            {
                m.engaged = true;
                float dx = motor.Position.x - m.position.x;
                if (Mathf.Abs(dx) > 0.08f) m.facing = dx > 0f ? 1 : -1;
                if (Mathf.Abs(dx) > 1.7f)
                {
                    float targetX = Mathf.Clamp(motor.Position.x - m.facing * 1.5f, m.walkX.x, m.walkX.y);
                    GroundStep(m, targetX, dt, 0.05f, Mathf.Max(m.stats.speed, BossChaseSpeed));
                }
                else
                {
                    m.state = MobState.Idle;
                }
            }
            else
            {
                bool wasEngaged = m.engaged;
                m.engaged = false;
                if (wasEngaged || m.state == MobState.Return || m.state == MobState.Chase)
                {
                    if (Mathf.Abs(m.home.x - m.position.x) > 0.15f)
                    {
                        m.facing = m.home.x > m.position.x ? 1 : -1;
                        m.state = MoveMob(m, m.home.x, Mathf.Max(m.stats.speed, BossChaseSpeed) * 0.78f * dt)
                            ? MobState.Return
                            : MobState.Idle;
                        if (Mathf.Abs(m.home.x - m.position.x) <= 0.15f)
                            RestPatrol(m);
                        return;
                    }
                    RestPatrol(m);
                }
                Patrol(m, dt);
            }
        }

        private void GroundStep(Mob m, float target, float dt, float stopDistance = .02f, float speedOverride = -1f)
        {
            float spd = speedOverride > 0f ? speedOverride : m.stats.speed;
            bool canStep = Mathf.Abs(target - m.position.x) > stopDistance && HasSight(Center(m), new Vector2(target, Center(m).y));
            m.state = canStep && (dt == 0 || MoveMob(m, target, spd * dt)) ? MobState.Chase : MobState.Idle;
        }
        private void RestPatrol(Mob m)
        {
            m.state = MobState.Idle;
            m.ranged = false;
            m.groundApproachX = null;
            m.rangedReason = null;
            m.patrolTarget = m.position.x;
            m.patrolRestUntil = clock + (m.IsFlying?(1+m.flightTick%3)/30f:UnityEngine.Random.Range(1.2f, 2f));
        }
        private void Patrol(Mob m, float dt)
        {
            if (clock < m.patrolRestUntil) { m.state = MobState.Idle; return; }
            if(m.IsFlying)
            {
                // nameDK type 4 and template 134: native speed 2, range 33px, vertical gate 7 of 10 ticks.
                m.state=MobState.Patrol;
                m.flightTickRemainder+=dt*30;
                Vector2 lane=PatrolLane(m);
                float left=Mathf.Max(lane.x,m.home.x-33f/32),right=Mathf.Min(lane.y,m.home.x+33f/32);
                float step=(2+m.flightSpeedPhase)/32f;
                while(m.flightTickRemainder>=1)
                {
                    m.flightTickRemainder-=1;
                    int phase=++m.flightTick%10;
                    float x=m.position.x+m.facing*step;
                    if(x>=right)m.facing=-1;else if(x<=left)m.facing=1;
                    float y=m.position.y+(phase>2?m.flightVerticalDirection*step:0);
                    float ceiling=HomePosition(m).y+(20+phase)/32f;
                    if(y>=ceiling)m.flightVerticalDirection=-1;else if(y<=m.home.y+.15f)m.flightVerticalDirection=1;
                    var before=m.position;
                    FlyTo(m,new Vector2(Mathf.Clamp(x,left,right),Mathf.Clamp(y,m.home.y+.15f,ceiling)),step*1.5f);
                    if(m.position==before)m.facing=-m.facing;
                }
                return;
            }
            if (m.state != MobState.Patrol)
            {
                Vector2 lane = PatrolLane(m);
                float span = m.view != null && m.view.Definition != null && m.view.Definition.boss ? 3.5f : 1.5f;
                float minX = Mathf.Max(lane.x, m.home.x - span);
                float maxX = Mathf.Min(lane.y, m.home.x + span);
                float targetX = UnityEngine.Random.Range(minX, maxX);
                if (maxX - minX >= 0.75f && Mathf.Abs(targetX - m.position.x) < 0.35f)
                    targetX = (m.position.x - minX >= maxX - m.position.x) ? minX : maxX;
                m.patrolTarget = targetX;
                m.facing = m.patrolTarget > m.position.x ? 1 : -1;
                m.state = MobState.Patrol;
            }
            bool moved = MoveMob(m, m.patrolTarget, m.stats.speed * .45f * dt);
            if (Mathf.Abs(m.position.x - m.patrolTarget) < .01f || (!moved && dt > 0)) RestPatrol(m);
        }
        private static float MobWidth(Mob m)=>m.view.Definition.statusSize.x*m.view.Definition.visualScale*(m.IsLinhBien?1.25f:1);
        private static Vector2 PatrolLane(Mob m)
        {
            if(m.patrolX.y<=m.patrolX.x)return m.walkX;
            float inset=Mathf.Clamp((MobWidth(m)-1.1f)*.5f,0,.25f);
            return new Vector2(m.patrolX.x==m.walkX.x?m.patrolX.x:m.patrolX.x+inset,
                m.patrolX.y==m.walkX.y?m.patrolX.y:m.patrolX.y-inset);
        }
        private static Vector2 HomePosition(Mob m)=>m.home+(m.IsFlying?Vector2.up*.9f:Vector2.zero);
        private void FlyTo(Mob m, Vector2 target, float distance)
        {
            var next = Vector2.MoveTowards(m.position, target, distance);
            if (HasSight(Center(m), next + Vector2.up * .8f))
            {
                m.position = next;
                return;
            }
            // Fallback to axis-separated flight so solid ledge corners cannot wedge flying mobs.
            var horiz = Vector2.MoveTowards(m.position, new Vector2(target.x, m.position.y), distance);
            if ((horiz - m.position).sqrMagnitude > 1e-8f && HasSight(Center(m), horiz + Vector2.up * .8f))
            {
                m.position = horiz;
                return;
            }
            var vert = Vector2.MoveTowards(m.position, new Vector2(m.position.x, target.y), distance);
            if ((vert - m.position).sqrMagnitude > 1e-8f && HasSight(Center(m), vert + Vector2.up * .8f))
                m.position = vert;
        }
        private bool MoveMob(Mob m, float target, float distance)
        {
            float x = Mathf.MoveTowards(m.position.x, target, distance);
            float direction = Mathf.Sign(x - m.position.x);
            if (Mathf.Abs(x - m.position.x) < .00001f) return false;
            // Fast path: distant idle/patrol mobs inside their authored patrol lane need no per-tick Physics2D raycasts.
            if (!m.engaged && m.state == MobState.Patrol && m.patrolX.y > m.patrolX.x &&
                target >= m.patrolX.x && target <= m.patrolX.y &&
                m.position.x >= m.patrolX.x && m.position.x <= m.patrolX.y &&
                motor != null && Mathf.Abs(motor.Position.x - m.position.x) > 22f)
            {
                m.position.x = x;
                return true;
            }
            var physics2D = gameObject.scene.GetPhysicsScene2D();
            var filter = ContactFilter2D.noFilter;
            for (int level = 0; level < 2; level++)
            {
                float height = level == 0 ? .05f : .8f;
                int count = physics2D.Linecast(m.position + Vector2.up * height, new Vector2(x, m.position.y + height), filter, LineHits);
                for (int i = 0; i < count; i++)
                {
                    var hit = LineHits[i];
                    if (hit.collider != null && !hit.collider.isTrigger && !hit.collider.usedByEffector && IsSurfaceCollider(hit.collider))
                        x = m.position.x + direction * Mathf.Min(Mathf.Abs(x - m.position.x), Mathf.Max(0, hit.distance - .01f));
                }
            }
            if (Mathf.Abs(x - m.position.x) < .00001f) return false;
            int groundCount = physics2D.Raycast(new Vector2(x, m.home.y + .1f), Vector2.down, .2f, filter, LineHits);
            for (int i = 0; i < groundCount; i++)
            {
                var hit = LineHits[i];
                if (hit.collider != null && !hit.collider.isTrigger && hit.normal.y > .5f && IsSurfaceCollider(hit.collider))
                { m.position.x = x; return true; }
            }
            return false;
        }
        private bool HasSight(Vector2 from, Vector2 to)
        {
            int count = gameObject.scene.GetPhysicsScene2D().Linecast(from, to, ContactFilter2D.noFilter, LineHits);
            for (int i = 0; i < count; i++)
            {
                var col = LineHits[i].collider;
                if (col != null && !col.isTrigger && !col.usedByEffector && IsSurfaceCollider(col)) return false;
            }
            return true;
        }
        private void LateUpdate()
        {
            if (!live) return;
            float alpha = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
            float renderClock = clock + Mathf.Clamp(Time.time - Time.fixedTime, 0f, Time.fixedDeltaTime);
            Vector2 renderPlayerCenter = motor != null && (playerCurrent - playerPrevious).sqrMagnitude <= 4f
                ? Vector2.Lerp(playerPrevious, playerCurrent, alpha) + Vector2.up * .8f
                : PlayerCenter;
            Camera cam = cachedMainCam != null && cachedMainCam.isActiveAndEnabled ? cachedMainCam : (cachedMainCam = Camera.main);
            bool cullOffscreen = cam != null && cam.orthographic;
            float camX = cullOffscreen ? cam.transform.position.x : 0f;
            float halfW = cullOffscreen ? cam.orthographicSize * cam.aspect + 6f : 0f;
            for (int i = 0; i < mobs.Length; i++)
            {
                var m = mobs[i];
                m.view.transform.position = Vector2.Lerp(m.previous, m.position, alpha);
                if ((m.state == MobState.Attack || m.state == MobState.Recovery) && m.ranged && !m.resolved)
                    m.aim = renderPlayerCenter;
                bool isBoss = m.view.Definition != null && m.view.Definition.boss;
                if (cullOffscreen && Mathf.Abs(m.position.x - camX) > halfW &&
                    !m.engaged && m.state != MobState.Attack && m.state != MobState.Recovery && m.state != MobState.Dead &&
                    !isBoss && renderClock - m.hitAt > 0.3f)
                    continue;
                bool bossCuongMach = isBoss && IsBossCuongMachActive;
                m.view.PresentCombat(m, renderClock, MobActionDuration(m), bossCuongMach);
            }
        }
    }
}
