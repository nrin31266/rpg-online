using System;
using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using UnityEngine;

namespace HuyenLo.Probes
{
    public sealed partial class BambooProbeCombatSession
    {
        public const float PracticePrepSeconds = 10f;
        public const float PracticeAutoExitDelaySeconds = 60f;

        public enum PracticePhase { None, Countdown, Fighting, Won, Lost, Draw }
        public PracticePhase Practice { get; private set; }
        public bool InPractice => Practice != PracticePhase.None;
        public bool PracticeCombatLocked => InPractice && Practice != PracticePhase.Fighting;
        public bool PracticeMovementLocked => InPractice && Practice >= PracticePhase.Won;
        public bool PracticeLocked => PracticeCombatLocked;
        public int RivalClass => InPractice ? (rivalBow ? 2 : 1) : 0;
        public int PracticeSeconds => Mathf.Max(0, Mathf.CeilToInt(practiceDeadline - clock));
        public int PracticeAutoExitSeconds => InPractice && Practice >= PracticePhase.Won
            ? Mathf.Max(0, Mathf.CeilToInt(practiceAutoExitAt - clock))
            : 0;

        private Mob opponent;
        private int savedHp, savedMp, rivalMp, rivalSkill, rivalDirection, rivalCombo;
        private bool rivalBow;
        private float practiceDeadline, practiceAutoExitAt, thinkAt, rivalReady, retreatUntil;
        private readonly float[] savedCooldowns = new float[Skills.Length];
        private readonly HomingFlight practiceShot = new HomingFlight();
        private UI.ArenaUiRouter practiceUiRouter;

        // The opponent is a transient combat target. It never enters the zone's spawn table.
        internal void BeginPractice(Vector2 home, ArenaItemCatalog catalog)
        {
            savedHp = PlayerHP;
            savedMp = PlayerMP;
            for (int i = 0; i < skillReady.Length; i++) savedCooldowns[i] = SkillCooldown(i);
            rivalBow = playerClass == 1;
            var view = BambooProbeMobPreview.CreateRival(visual, definition, rivalBow);
            opponent = new Mob
            {
                view = view, level = PlayerLevel, fixedAppearance = true, home = home,
                walkX = new Vector2(home.x - 17f, home.x + 8f), patrolX = new Vector2(home.x - 9, home.x)
            };
            SetActiveZoneMobs(new[] { opponent }, true);
            var gear = new Dictionary<EquipmentSlot, ItemInstance>();
            void Equip(EquipmentSlot slot, string id) =>
                gear[slot] = new ItemInstance { templateId = id, quantity = 1, rarity = ItemRarity.Common };
            bool high = PlayerLevel >= 17;
            Equip(EquipmentSlot.Weapon, rivalBow
                ? (high ? "wpn_cung_3_tru_ta" : "wpn_cung_2_pha_van")
                : (high ? "wpn_kiem_3_huyen_diem" : "wpn_kiem_2_tran_ma"));
            Equip(EquipmentSlot.Armor, high ? "arm_3_kim_long" : "arm_2_xich_diem");
            Equip(EquipmentSlot.Ring, "ring_2_lang_van");
            opponent.view.ActorRig?.ApplyGearAppearance(gear, catalog, rivalBow ? 2 : 1);
            int points = (PlayerLevel - 1) * ProgressionCurve.PointsPerLevel;
            var attrs = new CharacterAttributes { vit = points / 3, agi = points / 4, intel = points / 6 };
            attrs.str = points - attrs.vit - attrs.agi - attrs.intel;
            var stats = EquipmentStatEvaluator.EvaluateCharacter(PlayerLevel, rivalBow ? 2 : 1, 5, attrs, gear, catalog);
            var f = opponent.stats;
            f.hp = opponent.hp = stats.MaxHp;
            f.attack = stats.Attack;
            f.defense = stats.Defense;
            f.accuracy = stats.Accuracy;
            f.evasion = stats.Evasion;
            rivalMp = stats.MaxMp;
            PlayerHP = MaxHP;
            PlayerMP = MaxMP;
            Array.Clear(skillReady, 0, skillReady.Length);
            rivalDirection = rivalCombo = 0;
            rivalReady = retreatUntil = 0;
            Practice = PracticePhase.Countdown;
            practiceDeadline = clock + PracticePrepSeconds;
            practiceAutoExitAt = 0f;
            opponent.facing = PlayerCenter.x < opponent.position.x ? -1 : 1;
            motor.ClearInput();
            GetComponent<BambooProbeInput>()?.StopAutoAttack();
            Select(0);
        }

        internal void LeavePractice()
        {
            if (!InPractice) return;
            Practice = PracticePhase.None;
            PlayerHP = Mathf.Clamp(savedHp, 1, MaxHP);
            PlayerMP = Mathf.Clamp(savedMp, 0, MaxMP);
            for (int i = 0; i < skillReady.Length; i++) skillReady[i] = clock + savedCooldowns[i];
            GetComponent<BambooProbeInput>()?.StopAutoAttack();
            SetActiveZoneMobs(Array.Empty<Mob>());
            if (opponent != null && opponent.view != null)
            {
                opponent.view.ActorRig?.StopSkill();
                if (opponent.view.Definition != null) Destroy(opponent.view.Definition);
                Destroy(opponent.view.gameObject);
            }
            opponent = null;
        }

        private void StepPractice(float dt)
        {
            var m = opponent;
            if (m != null && m.view != null) m.view.ActorTargetCenter = PlayerCenter;

            if (Practice >= PracticePhase.Won)
            {
                if (clock >= practiceAutoExitAt)
                {
                    GetComponent<Simulation.QuestSession>()?.ExitPractice();
                    if (practiceUiRouter == null) practiceUiRouter = FindAnyObjectByType<UI.ArenaUiRouter>();
                    practiceUiRouter?.ShowToast(
                        true, "Hết 60 giây trên Luận Võ Đài · Tự động trở về Vân Khê Thôn.");
                }
                return;
            }

            if (Practice == PracticePhase.Countdown)
            {
                if (m != null) m.facing = PlayerCenter.x < m.position.x ? -1 : 1;
                if (clock < practiceDeadline) return;
                Practice = PracticePhase.Fighting;
                practiceDeadline = clock + 90f;
                thinkAt = clock + .45f;
            }
            if (Practice != PracticePhase.Fighting || m == null) return;
            m.previous = m.position;
            if (m.hp > 0) StepStatuses(m, dt);
            if (clock >= m.frozenUntil)
            {
                // Resolve a strike already in flight even on a simultaneous knockout.
                if (m.state == MobState.Attack && !m.resolved && clock >= m.actionAt + m.rangedHitAt)
                {
                    m.resolved = true;
                    m.state = MobState.Recovery;
                    if (PrimaryBlock(m.origin, PlayerCenter, rivalSkill) == "" &&
                        (rivalBow || (PlayerCenter.x - m.origin.x) * m.attackFacing >= 0))
                    {
                        int damage = 0;
                        for (int i = 0; i < (rivalSkill == 5 ? 3 : 1); i++)
                        {
                            float power = rivalSkill == 5 ? SpreadPower(i) : Skills[rivalSkill].power;
                            damage += RollDamage(m.stats.attack * power, EffectiveDefense,
                                m.stats.accuracy, EffectiveEvasion, false, out _);
                        }
                        PlayerDamage = damage;
                        PlayerDamageAt = clock;
                        if (damage > 0)
                        {
                            PlayerHitAt = clock;
                            PlayerHitDirection = m.attackFacing;
                            PlayerHitPoint = PlayerCenter;
                        }
                        PlayerHP = Mathf.Max(0, PlayerHP - damage);
                        Feedback = damage == 0 ? "Bạn né đòn" : $"Bị đánh −{damage} HP";
                    }
                }
                if (m.hp > 0 && PlayerHP > 0) MoveRival(m, dt);
            }
            if (m.hp > 0 && PlayerHP > 0 && clock < practiceDeadline) return;
            Practice = PlayerHP == 0 && m.hp == 0 ? PracticePhase.Draw :
                PlayerHP == 0 ? PracticePhase.Lost : m.hp == 0 ? PracticePhase.Won : PracticePhase.Draw;
            practiceAutoExitAt = clock + PracticeAutoExitDelaySeconds;
            m.view?.ActorRig?.StopSkill();
            if (Practice == PracticePhase.Lost)
            {
                PlayerHP = 0;
                PlayerDeathAt = clock;
                Feedback = "Bạn đã kiệt sức";
            }
            else
            {
                PlayerHP = Mathf.Max(1, PlayerHP);
            }
            CancelPending();
            ClearFocus();
            motor.ClearInput();
            GetComponent<BambooProbeInput>()?.StopAutoAttack();
            GetComponent<Simulation.QuestSession>()?.RecordPracticeResult();
        }

        private void MoveRival(Mob m, float dt)
        {
            if (m.state == MobState.Attack) return;
            if (m.state == MobState.Recovery && clock < m.actionAt + m.rangedHitAt + .22f) return;
            if (clock >= thinkAt)
            {
                thinkAt = clock + UnityEngine.Random.Range(.35f, .65f);
                float dx = PlayerCenter.x - m.position.x;
                m.facing = dx < 0 ? -1 : 1;
                int skill = (rivalBow ? 4 : 1) + (rivalCombo % 3 == 2 ? 1 : 0);
                if (rivalMp < Skills[skill].mp) skill = rivalBow ? 4 : 1;
                bool inRange = PrimaryBlock(Center(m), PlayerCenter, skill) == "";
                rivalDirection = inRange ? 0 : m.facing;
                if (rivalBow && Mathf.Abs(dx) < 2.3f && clock >= retreatUntil)
                {
                    retreatUntil = clock + 2.5f;
                    rivalDirection = (dx > 0 ? m.position.x - m.walkX.x : m.walkX.y - m.position.x) < 1.5f
                        ? m.facing : -m.facing;
                }
                else if (inRange && clock >= rivalReady && rivalMp >= Skills[skill].mp)
                {
                    rivalSkill = skill;
                    var profile = Skills[skill];
                    rivalMp -= profile.mp;
                    rivalReady = clock + profile.cooldown + (++rivalCombo % 3 == 0 ? .75f : 0);
                    m.attackFacing = m.facing;
                    m.origin = Center(m);
                    m.aim = PlayerCenter;
                    m.actionAt = clock;
                    m.ranged = rivalBow;
                    m.rangedHitAt = profile.hit + (rivalBow ? BowFlightTicks(m.aim - m.origin, skill) / 30f : 0);
                    if (rivalBow) { practiceShot.Start(m.origin, m.aim); m.flight = practiceShot; }
                    m.resolved = false;
                    m.state = MobState.Attack;
                    if (m.view != null)
                    {
                        m.view.ActorTargetCenter = PlayerCenter;
                        m.view.ActorRig?.PlaySkill(skill, m.attackFacing, m.position, PlayerCenter, m.rangedHitAt, profile.actionLock, now: clock);
                    }
                    return;
                }
            }
            m.state = rivalDirection == 0 ? MobState.Idle : MobState.Chase;
            float speed = (rivalBow ? 3.3f : 5f) * (clock < m.slowUntil ? .85f : 1);
            m.position.x = Mathf.Clamp(m.position.x + rivalDirection * speed * dt, m.walkX.x, m.walkX.y);
        }
    }
}
