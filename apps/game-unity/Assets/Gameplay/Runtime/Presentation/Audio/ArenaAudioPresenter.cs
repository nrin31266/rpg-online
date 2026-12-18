using System;
using System.Collections.Generic;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Online;
using HuyenLo.Probes.Simulation;
using UnityEngine;

namespace HuyenLo.Probes.Presentation
{
    public enum ArenaAudioCue
    {
        None = 0,
        Bgm,
        Ambient,
        FootstepGround,
        FootstepWater,
        Jump,
        Land,
        SwordSwing1,
        SwordSwing2,
        SwordSwing3,
        BowShot1,
        BowShot2,
        BowShot3,
        HitImpact,
        PlayerHurt,
        HealPotion,
        PickupLoot,
        LevelUp,
        QuestComplete,
        UiClick,
        DuelStart,
        DuelEnd,
        Splash
    }

    // Client-only event-driven audio presenter modeled on NSO Sound.cs / Char.updateCharSound / SoundWater.
    // Never owns gameplay authority; silently no-ops whenever clips or AudioSources are unassigned.
    public sealed class ArenaAudioPresenter : MonoBehaviour
    {
        private const int MaxCueHistory = 64;

        [Header("Observed Gameplay Sources")]
        [SerializeField] private BambooProbeMotor motor;
        [SerializeField] private BambooProbeCombatSession combat;
        [SerializeField] private ArenaEconomySession economy;

        [Header("Audio Sources")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource ambientSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource footstepSource;
        private AudioSource impactSource, inventorySource, noticeSource;
        private float nextImpact, nextHurt, nextPickup, nextProgress;

        [Header("Mix Settings")]
        [Range(0f, 1f)] [SerializeField] private float masterVolume = 1f;
        [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.55f;
        [Range(0f, 1f)] [SerializeField] private float ambientVolume = 0.45f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 1f;
        [SerializeField] private bool syncAudioListener;
        [SerializeField] private float groundFootstepInterval = 0.26f;
        [SerializeField] private float waterFootstepInterval = 0.32f;

        [Header("AudioClip Banks")]
        [SerializeField] private AudioClip[] bgmClips;
        [SerializeField] private AudioClip[] ambientClips;
        [SerializeField] private AudioClip[] footstepGroundClips;
        [SerializeField] private AudioClip[] footstepWaterClips;
        [SerializeField] private AudioClip[] jumpClips;
        [SerializeField] private AudioClip[] landClips;
        [SerializeField] private AudioClip[] swordSwing1Clips;
        [SerializeField] private AudioClip[] swordSwing2Clips;
        [SerializeField] private AudioClip[] swordSwing3Clips;
        [SerializeField] private AudioClip[] bowShot1Clips;
        [SerializeField] private AudioClip[] bowShot2Clips;
        [SerializeField] private AudioClip[] bowShot3Clips;
        [SerializeField] private AudioClip[] hitImpactClips;
        [SerializeField] private AudioClip[] playerHurtClips;
        [SerializeField] private AudioClip[] healPotionClips;
        [SerializeField] private AudioClip[] pickupLootClips;
        [SerializeField] private AudioClip[] levelUpClips;
        [SerializeField] private AudioClip[] questCompleteClips;
        [SerializeField] private AudioClip[] uiClickClips;
        private AudioClip[] duelStartClips, duelEndClips, splashClips;
        bool inWaterLastStep;

        private readonly List<ArenaAudioCue> cueHistory = new List<ArenaAudioCue>(MaxCueHistory);
        private int clipRotationIndex;

        private bool snapshotInitialized;
        private bool wasGrounded;
        private Vector2 lastMotorPosition;
        private int lastJumpCount;
        private int lastAirJumpCount;
        private float footstepTimer;

        private int lastPlayerCasts;
        private int lastResolvedHits;
        private float lastPlayerDamageAt = -100f;
        private int lastPlayerLevel;

        private float lastHpPotionCd;
        private float lastMpPotionCd;
        private ArenaEconomySession subscribedEconomy;

        public ArenaAudioCue LastPlayedCue { get; private set; } = ArenaAudioCue.None;
        public IReadOnlyList<ArenaAudioCue> CueHistory => cueHistory;
        public event Action<ArenaAudioCue> OnCuePlayed;

        public float MasterVolume
        {
            get => masterVolume;
            set
            {
                masterVolume = Mathf.Clamp01(value);
                ApplyVolumes();
            }
        }

        public float BgmVolume
        {
            get => bgmVolume;
            set
            {
                bgmVolume = Mathf.Clamp01(value);
                ApplyVolumes();
            }
        }

        public float AmbientVolume
        {
            get => ambientVolume;
            set
            {
                ambientVolume = Mathf.Clamp01(value);
                ApplyVolumes();
            }
        }

        public float SfxVolume
        {
            get => sfxVolume;
            set
            {
                sfxVolume = Mathf.Clamp01(value);
                ApplyVolumes();
            }
        }

        public bool SyncAudioListener
        {
            get => syncAudioListener;
            set
            {
                syncAudioListener = value;
                ApplyVolumes();
            }
        }

        public void Bind(BambooProbeMotor newMotor, BambooProbeCombatSession newCombat, ArenaEconomySession newEconomy)
        {
            UnsubscribeEconomy();
            motor = newMotor;
            combat = newCombat;
            economy = newEconomy;
            SubscribeEconomy();
            CaptureSnapshots();
            ApplyVolumes();
        }

        // Only the owner emits local cues. The online presenter receives confirmed
        // events explicitly, with no LateUpdate observer on the prediction motor.
        public void UseOnlineBank(ArenaAudioPresenter source)
        {
            enabled = false;
            if (source)
            {
                masterVolume = source.masterVolume;
                sfxVolume = source.sfxVolume;
                groundFootstepInterval = source.groundFootstepInterval;
                waterFootstepInterval = source.waterFootstepInterval;
                for (var cue = ArenaAudioCue.FootstepGround; cue <= ArenaAudioCue.Splash; cue++)
                {
                    var clips = source.GetBank(cue);
                    if (clips != null && clips.Length > 0) SetClips(cue, clips);
                }
            }
            BindClientEffects();
            ApplyVolumes();
        }

        private void BindClientEffects()
        {
#if !UNITY_SERVER
            if (noticeSource || OnlineConfig.IsDedicatedServerBuild) return;

            // Keep authored overrides. The menu may have disabled the Offline player
            // before Awake, so a new online camera can also load the bank directly.
            void Fill(ArenaAudioCue cue, string name)
            {
                if (GetBank(cue) is { Length: > 0 }) return;
                var clip = Resources.Load<AudioClip>("HuyenLoSfx/" + name);
                if (!clip) return;
                if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
                SetClip(cue, clip);
            }
            Fill(ArenaAudioCue.Jump, "Jump");
            Fill(ArenaAudioCue.Land, "Land");
            Fill(ArenaAudioCue.Splash, "Splash");
            Fill(ArenaAudioCue.SwordSwing1, "Sword");
            Fill(ArenaAudioCue.SwordSwing2, "SwordFlame");
            Fill(ArenaAudioCue.SwordSwing3, "SwordWave");
            Fill(ArenaAudioCue.BowShot1, "Bow");
            Fill(ArenaAudioCue.BowShot2, "BowVolley");
            Fill(ArenaAudioCue.BowShot3, "BowIce");
            Fill(ArenaAudioCue.HitImpact, "Strike");
            Fill(ArenaAudioCue.PlayerHurt, "Hurt");
            Fill(ArenaAudioCue.HealPotion, "Potion");
            Fill(ArenaAudioCue.PickupLoot, "Loot");
            Fill(ArenaAudioCue.LevelUp, "LevelUp");
            Fill(ArenaAudioCue.QuestComplete, "Progress");
            Fill(ArenaAudioCue.DuelStart, "DuelStart");
            Fill(ArenaAudioCue.DuelEnd, "DuelEnd");

            AudioSource Voice()
            {
                var voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                return voice;
            }
            if (!sfxSource) sfxSource = Voice();
            if (!footstepSource) footstepSource = Voice();
            impactSource = Voice();
            inventorySource = Voice();
            noticeSource = Voice();
#endif
        }

        public void ObserveStep(BambooProbeMotor actor, bool jumped, bool landed, float elapsed)
        {
            if (jumped) PlayCue(ArenaAudioCue.Jump);
            bool water = actor.OnWaterSurface || actor.Submerged;
            ObserveLanding(water, landed);
            ObserveFootsteps(water, (actor.Grounded || water) && Mathf.Abs(actor.Velocity.x) > .35f, elapsed);
        }

        ArenaMockZoneManager zones;
        Coroutine fade;
        string ambienceName;
        float ambienceGain = 1;
        float AmbientLevel => (syncAudioListener ? 1 : masterVolume) * ambientVolume * ambienceGain;

        void ZoneChanged(string id, string _) => SetZone(id);

        // Online disables the polling presenter, but retains this camera and its audio across zones.
        public void SetZone(string id)
        {
#if !UNITY_SERVER
            if (OnlineConfig.IsDedicatedServerBuild) return;
            string name = id switch
            {
                ArenaMockZoneManager.VanKheZoneId => "VanKhe",
                ArenaMockZoneManager.ThanhTrucVienZoneId => "ThanhTruc",
                _ => null
            };
            if (ambienceName == name) return;
            ambienceName = name;
            if (fade != null) StopCoroutine(fade);
            if (!ambientSource)
            {
                ambientSource = gameObject.AddComponent<AudioSource>();
                ambientSource.playOnAwake = false;
            }
            fade = StartCoroutine(Transition(name));
#endif
        }

        System.Collections.IEnumerator Transition(string name)
        {
            while (ambientSource.clip && ambienceGain > 0)
            {
                ambienceGain = Mathf.MoveTowards(ambienceGain, 0, Time.unscaledDeltaTime * 3);
                ambientSource.volume = AmbientLevel;
                yield return null;
            }
            ambientSource.Stop();
            ambienceGain = 0;
            ambientSource.clip = name == null ? null : Resources.Load<AudioClip>("HuyenLoSfx/" + name);
            if (!ambientSource.clip) yield break;
            ambientSource.loop = true;
            ambientSource.volume = 0;
            ambientSource.Play();
            while (ambienceGain < 1)
            {
                ambienceGain = Mathf.MoveTowards(ambienceGain, 1, Time.unscaledDeltaTime * 8);
                ambientSource.volume = AmbientLevel;
                yield return null;
            }
            fade = null;
        }

        public void ResetSteps()
        {
            footstepTimer = 0;
            inWaterLastStep = false;
        }

        private void ObserveLanding(bool water, bool landed)
        {
            if (water && !inWaterLastStep) PlayCue(ArenaAudioCue.Splash);
            else if (landed && !water) PlayCue(ArenaAudioCue.Land);
            inWaterLastStep = water;
        }

        public void ClearHistory()
        {
            cueHistory.Clear();
            LastPlayedCue = ArenaAudioCue.None;
        }

        public void SetClip(ArenaAudioCue cue, AudioClip clip)
        {
            SetClips(cue, clip != null ? new[] { clip } : null);
        }

        public void SetClips(ArenaAudioCue cue, AudioClip[] clips)
        {
            switch (cue)
            {
                case ArenaAudioCue.Bgm: bgmClips = clips; break;
                case ArenaAudioCue.Ambient: ambientClips = clips; break;
                case ArenaAudioCue.FootstepGround: footstepGroundClips = clips; break;
                case ArenaAudioCue.FootstepWater: footstepWaterClips = clips; break;
                case ArenaAudioCue.Jump: jumpClips = clips; break;
                case ArenaAudioCue.Land: landClips = clips; break;
                case ArenaAudioCue.SwordSwing1: swordSwing1Clips = clips; break;
                case ArenaAudioCue.SwordSwing2: swordSwing2Clips = clips; break;
                case ArenaAudioCue.SwordSwing3: swordSwing3Clips = clips; break;
                case ArenaAudioCue.BowShot1: bowShot1Clips = clips; break;
                case ArenaAudioCue.BowShot2: bowShot2Clips = clips; break;
                case ArenaAudioCue.BowShot3: bowShot3Clips = clips; break;
                case ArenaAudioCue.HitImpact: hitImpactClips = clips; break;
                case ArenaAudioCue.PlayerHurt: playerHurtClips = clips; break;
                case ArenaAudioCue.HealPotion: healPotionClips = clips; break;
                case ArenaAudioCue.PickupLoot: pickupLootClips = clips; break;
                case ArenaAudioCue.LevelUp: levelUpClips = clips; break;
                case ArenaAudioCue.QuestComplete: questCompleteClips = clips; break;
                case ArenaAudioCue.UiClick: uiClickClips = clips; break;
                case ArenaAudioCue.DuelStart: duelStartClips = clips; break;
                case ArenaAudioCue.DuelEnd: duelEndClips = clips; break;
                case ArenaAudioCue.Splash: splashClips = clips; break;
            }
        }

        public void PlayBgm() => PlayCue(ArenaAudioCue.Bgm);
        public void StopBgm() { if (bgmSource != null) bgmSource.Stop(); }
        public void PlayAmbient() => PlayCue(ArenaAudioCue.Ambient);
        public void StopAmbient() { if (ambientSource != null) ambientSource.Stop(); }
        public void PlayUiClick() => PlayCue(ArenaAudioCue.UiClick);
        public void PlayPickupLoot() => PlayCue(ArenaAudioCue.PickupLoot);
        public void PlayLevelUp() => PlayCue(ArenaAudioCue.LevelUp);
        public void PlayQuestComplete() => PlayCue(ArenaAudioCue.QuestComplete);
        public void PlayHealPotion() => PlayCue(ArenaAudioCue.HealPotion);

        public void PlayCue(ArenaAudioCue cue, float volumeScale = 1f)
        {
            if (cue == ArenaAudioCue.None) return;

            RecordCue(cue);

            AudioClip clip = SelectClip(cue);
            if (clip == null) return;

            float clampedScale = Mathf.Clamp01(volumeScale);
            if (cue == ArenaAudioCue.Bgm)
            {
                PlayLooping(bgmSource, clip, masterVolume * bgmVolume * clampedScale);
                return;
            }

            if (cue == ArenaAudioCue.Ambient)
            {
                PlayLooping(ambientSource, clip, masterVolume * ambientVolume * clampedScale);
                return;
            }

            if (masterVolume * sfxVolume * clampedScale <= 0.0001f || AudioListener.volume <= 0f) return;
            var target = VoiceFor(cue);
            if (!target || !target.isActiveAndEnabled) return;
            // One voice per group. A burst of hits cannot stack dozens of sounds
            // or cut off the match bell.
            target.clip = clip;
            target.volume = EffectsVolume * clampedScale;
            target.pitch = ShouldVaryPitch(cue) ? 0.96f + (clipRotationIndex % 5) * 0.02f : 1f;
            target.Play();
        }

        private AudioSource VoiceFor(ArenaAudioCue cue)
        {
            float now = Time.unscaledTime;
            switch (cue)
            {
                case ArenaAudioCue.FootstepGround:
                case ArenaAudioCue.FootstepWater:
                case ArenaAudioCue.Jump:
                case ArenaAudioCue.Land:
                case ArenaAudioCue.Splash:
                    return footstepSource;
                case ArenaAudioCue.PlayerHurt:
                    if (now < nextHurt) return null;
                    nextHurt = nextImpact = now + .12f;
                    return impactSource;
                case ArenaAudioCue.HitImpact:
                    if (now < nextImpact) return null;
                    nextImpact = now + .09f;
                    return impactSource;
                case ArenaAudioCue.PickupLoot:
                    if (now < nextPickup) return null;
                    nextPickup = now + .15f;
                    return inventorySource;
                case ArenaAudioCue.HealPotion:
                    nextPickup = now + .3f;
                    return inventorySource;
                case ArenaAudioCue.LevelUp:
                case ArenaAudioCue.QuestComplete:
                    // A single turn-in can deliver both snapshots.
                    if (now < nextProgress) return null;
                    nextProgress = now + .75f;
                    return noticeSource;
                case ArenaAudioCue.DuelStart:
                case ArenaAudioCue.DuelEnd:
                    nextProgress = now + 1.2f;
                    return noticeSource;
                default:
                    return sfxSource;
            }
        }

        private void Awake()
        {
            ResolveReferencesIfNeeded();
            if (motor) BindClientEffects();
            ApplyVolumes();
        }

        private void OnEnable()
        {
            ResolveReferencesIfNeeded();
            zones = GetComponent<ArenaMockZoneManager>();
            if (zones)
            {
                zones.OnZoneChanged += ZoneChanged;
                SetZone(zones.CurrentZoneId);
            }
            SubscribeEconomy();
            CaptureSnapshots();
            ApplyVolumes();
        }

        private void OnDisable()
        {
            if (zones) zones.OnZoneChanged -= ZoneChanged;
            if (fade != null) StopCoroutine(fade);
            fade = null;
            if (ambienceName != null && ambientSource) { ambientSource.Stop(); ambientSource.clip = null; }
            ambienceName = null;
            UnsubscribeEconomy();
        }

        private void LateUpdate()
        {
            if (!snapshotInitialized)
            {
                ResolveReferencesIfNeeded();
                SubscribeEconomy();
                CaptureSnapshots();
                return;
            }

            ObserveMotor();
            ObserveCombat();
            ObserveEconomyCooldowns();
        }

        private void ResolveReferencesIfNeeded()
        {
            if (motor == null) motor = GetComponent<BambooProbeMotor>();
            if (combat == null) combat = GetComponent<BambooProbeCombatSession>();
            if (economy == null) economy = GetComponent<ArenaEconomySession>();
        }

        private void SubscribeEconomy()
        {
            if (economy == null || subscribedEconomy == economy) return;
            UnsubscribeEconomy();
            subscribedEconomy = economy;
            subscribedEconomy.OnStateChanged += HandleEconomyStateChanged;
        }

        private void UnsubscribeEconomy()
        {
            if (subscribedEconomy == null) return;
            subscribedEconomy.OnStateChanged -= HandleEconomyStateChanged;
            subscribedEconomy = null;
        }

        private void CaptureSnapshots()
        {
            snapshotInitialized = true;
            footstepTimer = 0f;

            if (motor != null)
            {
                wasGrounded = motor.Grounded;
                inWaterLastStep = motor.OnWaterSurface || motor.Submerged;
                lastMotorPosition = motor.Position;
                lastJumpCount = motor.JumpCount;
                lastAirJumpCount = motor.AirJumpCount;
            }

            if (combat != null)
            {
                lastPlayerCasts = combat.PlayerCasts;
                lastResolvedHits = combat.ResolvedHits;
                lastPlayerDamageAt = combat.PlayerDamageAt;
                lastPlayerLevel = combat.PlayerLevel;
            }

            if (economy != null)
            {
                lastHpPotionCd = economy.HpPotionCooldownRemaining;
                lastMpPotionCd = economy.MpPotionCooldownRemaining;
            }
        }

        private void ObserveMotor()
        {
            if (motor == null) return;

            Vector2 pos = motor.Position;
            bool teleported = Vector2.Distance(pos, lastMotorPosition) > 3f;
            lastMotorPosition = pos;

            int jumpCount = motor.JumpCount;
            int airJumpCount = motor.AirJumpCount;
            if (!teleported && (jumpCount > lastJumpCount || airJumpCount > lastAirJumpCount))
                PlayCue(ArenaAudioCue.Jump);
            lastJumpCount = jumpCount;
            lastAirJumpCount = airJumpCount;

            bool grounded = motor.Grounded;
            bool inWater = motor.OnWaterSurface || motor.Submerged;
            if (teleported) inWaterLastStep = inWater;
            else ObserveLanding(inWater, !wasGrounded && grounded);
            wasGrounded = grounded;
            bool movingOnSurface = (grounded || inWater) && Mathf.Abs(motor.Velocity.x) > 0.35f;
            ObserveFootsteps(inWater, movingOnSurface && !teleported, Time.deltaTime);
        }

        private void ObserveFootsteps(bool inWater, bool moving, float elapsed)
        {
            if (moving)
            {
                float interval = inWater ? Mathf.Max(0.1f, waterFootstepInterval) : Mathf.Max(0.1f, groundFootstepInterval);
                footstepTimer += elapsed;
                if (footstepTimer >= interval)
                {
                    footstepTimer -= interval;
                    PlayCue(inWater ? ArenaAudioCue.FootstepWater : ArenaAudioCue.FootstepGround);
                }
            }
            else
            {
                footstepTimer = 0f;
            }
        }

        private void ObserveCombat()
        {
            if (combat == null) return;

            int casts = combat.PlayerCasts;
            if (casts > lastPlayerCasts)
                PlayCue(ResolveAttackCue(combat.PlayerClass, combat.SelectedSkill));
            lastPlayerCasts = casts;

            int hits = combat.ResolvedHits;
            if (hits > lastResolvedHits)
                PlayCue(ArenaAudioCue.HitImpact);
            lastResolvedHits = hits;

            float dmgAt = combat.PlayerDamageAt;
            if (dmgAt > lastPlayerDamageAt + 0.0001f)
                PlayCue(ArenaAudioCue.PlayerHurt);
            lastPlayerDamageAt = dmgAt;

            int level = combat.PlayerLevel;
            if (lastPlayerLevel > 0 && level > lastPlayerLevel)
                PlayCue(ArenaAudioCue.LevelUp);
            lastPlayerLevel = level;
        }

        private void HandleEconomyStateChanged()
        {
            ObserveEconomyCooldowns();
        }

        private void ObserveEconomyCooldowns()
        {
            if (economy == null) return;

            float hpCd = economy.HpPotionCooldownRemaining;
            float mpCd = economy.MpPotionCooldownRemaining;
            if (hpCd > lastHpPotionCd + 0.5f || mpCd > lastMpPotionCd + 0.5f)
                PlayCue(ArenaAudioCue.HealPotion);
            lastHpPotionCd = hpCd;
            lastMpPotionCd = mpCd;
        }

        public static ArenaAudioCue ResolveAttackCue(int playerClass, int selectedSkill)
        {
            bool isBow = playerClass == 2 || selectedSkill >= 4;
            if (isBow)
            {
                return selectedSkill switch
                {
                    5 => ArenaAudioCue.BowShot2,
                    6 => ArenaAudioCue.BowShot3,
                    _ => ArenaAudioCue.BowShot1
                };
            }

            return selectedSkill switch
            {
                2 => ArenaAudioCue.SwordSwing2,
                3 => ArenaAudioCue.SwordSwing3,
                _ => ArenaAudioCue.SwordSwing1
            };
        }

        private void RecordCue(ArenaAudioCue cue)
        {
            LastPlayedCue = cue;
            if (cueHistory.Count >= MaxCueHistory)
                cueHistory.RemoveAt(0);
            cueHistory.Add(cue);
            OnCuePlayed?.Invoke(cue);
        }

        private AudioClip SelectClip(ArenaAudioCue cue)
        {
            AudioClip[] bank = GetBank(cue);
            if (bank == null || bank.Length == 0) return null;

            int start = clipRotationIndex % bank.Length;
            clipRotationIndex = (clipRotationIndex + 1) & 0x7fffffff;
            for (int i = 0; i < bank.Length; i++)
            {
                AudioClip candidate = bank[(start + i) % bank.Length];
                if (candidate != null) return candidate;
            }
            return null;
        }

        private AudioClip[] GetBank(ArenaAudioCue cue) => cue switch
        {
            ArenaAudioCue.Bgm => bgmClips,
            ArenaAudioCue.Ambient => ambientClips,
            ArenaAudioCue.FootstepGround => footstepGroundClips,
            ArenaAudioCue.FootstepWater => footstepWaterClips,
            ArenaAudioCue.Jump => jumpClips,
            ArenaAudioCue.Land => landClips,
            ArenaAudioCue.SwordSwing1 => swordSwing1Clips,
            ArenaAudioCue.SwordSwing2 => swordSwing2Clips,
            ArenaAudioCue.SwordSwing3 => swordSwing3Clips,
            ArenaAudioCue.BowShot1 => bowShot1Clips,
            ArenaAudioCue.BowShot2 => bowShot2Clips,
            ArenaAudioCue.BowShot3 => bowShot3Clips,
            ArenaAudioCue.HitImpact => hitImpactClips,
            ArenaAudioCue.PlayerHurt => playerHurtClips,
            ArenaAudioCue.HealPotion => healPotionClips,
            ArenaAudioCue.PickupLoot => pickupLootClips,
            ArenaAudioCue.LevelUp => levelUpClips,
            ArenaAudioCue.QuestComplete => questCompleteClips,
            ArenaAudioCue.UiClick => uiClickClips,
            ArenaAudioCue.DuelStart => duelStartClips,
            ArenaAudioCue.DuelEnd => duelEndClips,
            ArenaAudioCue.Splash => splashClips,
            _ => null
        };

        private static bool ShouldVaryPitch(ArenaAudioCue cue) => cue switch
        {
            ArenaAudioCue.FootstepGround => true,
            ArenaAudioCue.FootstepWater => true,
            ArenaAudioCue.SwordSwing1 => true,
            ArenaAudioCue.SwordSwing2 => true,
            ArenaAudioCue.SwordSwing3 => true,
            ArenaAudioCue.BowShot1 => true,
            ArenaAudioCue.BowShot2 => true,
            ArenaAudioCue.BowShot3 => true,
            ArenaAudioCue.HitImpact => true,
            _ => false
        };

        private static void PlayLooping(AudioSource source, AudioClip clip, float volume)
        {
            if (source == null || !source.isActiveAndEnabled) return;
            source.loop = true;
            source.volume = volume;
            if (source.clip != clip)
                source.clip = clip;
            if (!source.isPlaying && volume > 0.0001f)
                source.Play();
        }

        // Keep 2.5 dB of headroom when all five groups overlap at full settings.
        private float EffectsVolume => .75f * (syncAudioListener ? 1f : masterVolume) * sfxVolume;

        private void ApplyVolumes()
        {
            if (syncAudioListener)
                AudioListener.volume = masterVolume;
            if (bgmSource != null)
                bgmSource.volume = masterVolume * bgmVolume;
            if (ambientSource != null)
                ambientSource.volume = AmbientLevel;
            if (sfxSource != null)
                sfxSource.volume = EffectsVolume;
            if (footstepSource != null)
                footstepSource.volume = EffectsVolume;
            if (impactSource) impactSource.volume = EffectsVolume;
            if (inventorySource) inventorySource.volume = EffectsVolume;
            if (noticeSource) noticeSource.volume = EffectsVolume;
        }
    }
}
