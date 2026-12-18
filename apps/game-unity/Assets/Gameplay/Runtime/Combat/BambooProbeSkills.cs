using System;
using UnityEngine;

namespace HuyenLo.Probes
{
    // Local combat probe, sharing the existing session clock and authority; no quest progression.
    public sealed partial class BambooProbeCombatSession
    {
        public sealed class Skill
        {
            public readonly int level, mp, cap;
            public readonly float range, cooldown, hit, actionLock, power;
            public Skill(int level, int mp, int cap, float range, float cooldown, float hit, float actionLock, float power)
            { this.level=level; this.mp=mp; this.cap=cap; this.range=range; this.cooldown=cooldown; this.hit=hit; this.actionLock=actionLock; this.power=power; }
        }
        public static readonly Skill[] Skills = {
            new Skill(1,0,1,1.2f,.7f,.10f,.32f,1),
            new Skill(5,2,1,1.55f,.6f,.12f,.30f,1.2f),
            new Skill(10,3,3,1.7f,.6f,.14f,.30f,1.35f),
            new Skill(17,16,5,1.85f,.9f,.16f,.40f,2.8f),
            new Skill(5,2,1,5.7f,.6f,.12f,.30f,1.15f),
            new Skill(10,3,3,5.4f,.6f,.12f,.34f,.7f),
            new Skill(17,16,5,5.6f,.9f,.18f,.40f,2.8f)
        };
        [SerializeField] private bool skillsEnabled;
        [SerializeField] private int playerLevel = 20;
        private int playerClass, selectedSkill, pendingSkill, actionSkill;
        private readonly float[] skillReady = new float[7];
        private readonly int[] skillTargets = new int[5], skillLives = new int[5];
        private readonly bool[] statusChecked = new bool[5];
        private int skillTargetCount;
        private bool masterySnapshot;
        private int accuracySnapshot;
        private float critSnapshot = 0.05f;
        private float skillDamageBonusSnapshot = 1f;
        private bool[] candidateInside;
        private int[] candidateLives;
        private BambooProbeSkillPreview skillArt;
        public bool SkillsEnabled => skillsEnabled;
        public int PlayerLevel => playerLevel;
        public int PlayerClass => playerClass;
        public int PlayerMP { get; private set; }
        public int MaxMP { get; private set; } = 200;
        public bool TestDamageEnabled { get; set; }
        public bool UnlimitedMP { get; set; }
        public bool FastSkillCooldowns { get; set; } = true;
        public float SkillCooldownDuration(int skill)=>Skills[skill].cooldown;
        private int testDamage=5;
        public int TestDamage { get=>testDamage; set {if(value<1)throw new ArgumentOutOfRangeException(nameof(value));testDamage=value;} }
        public bool TrySetTestDamage(string text)
        {
            if (!int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int value) || value < 1)
                return false;
            TestDamage = value;
            return true;
        }
        public int SelectedSkill => selectedSkill;
        public uint SkillUnlockedMask { get; private set; } = 0x7Fu;
        public bool IsSkillUnlocked(int skillIndex) => skillIndex >= 0 && skillIndex < 32 && (SkillUnlockedMask & (1u << skillIndex)) != 0;
        public void UnlockSkill(int skillIndex) { if (skillIndex >= 0 && skillIndex < 32) SkillUnlockedMask |= (1u << skillIndex); }
        public void SetSkillUnlockedMask(uint mask)
        {
            SkillUnlockedMask = mask;
            if (!SkillUnlocked(selectedSkill))
                selectedSkill = playerClass == 0 ? 0 : playerClass == 1 ? 1 : 4;
        }
        public float SkillCooldown(int index) => Mathf.Max(0, skillReady[index]-clock);
        public bool SkillUnlocked(int index) => index >= 0 && index < Skills.Length && playerLevel >= Skills[index].level &&
            IsSkillUnlocked(index) &&
            (playerClass == 0 ? index == 0 : playerClass == 1 ? index >= 1 && index <= 3 : index >= 4);

        public void ApplyClassFromEconomy(int value)
        {
            if (value < 0 || value > 2) throw new ArgumentOutOfRangeException(nameof(value));
            CancelPending();
            playerClass = value;
            visual.UseBow = value == 2;
            selectedSkill = value == 0 ? 0 : value == 1 ? 1 : 4;
        }

        public void SetPlayerClass(int value)
        {
            if (value < 0 || value > 2) throw new ArgumentOutOfRangeException(nameof(value));
            if (TryGetComponent<HuyenLo.Probes.Economy.ArenaEconomySession>(out var econ) && econ.isActiveAndEnabled)
            {
                econ.TrySwitchClass(value);
                return;
            }
            ApplyClassFromEconomy(value);
            SyncStatsWithoutEconomy();
        }

        public void SetPlayerLevel(int value)
        {
            if (value < 1 || value > 20) throw new ArgumentOutOfRangeException(nameof(value));
            CancelPending();
            playerLevel = value;
            if (!SkillUnlocked(selectedSkill)) selectedSkill = playerClass == 0 ? 0 : playerClass == 1 ? 1 : 4;
            if (TryGetComponent<HuyenLo.Probes.Economy.ArenaEconomySession>(out var econ) && econ.isActiveAndEnabled)
                econ.RecalculateAndSync(refillToMax: false);
            else
                SyncStatsWithoutEconomy();
        }

        private void SyncStatsWithoutEconomy()
        {
            var stats = HuyenLo.Probes.Economy.EquipmentStatEvaluator.EvaluateCharacter(
                playerLevel, playerClass, ClassChosenLevel, default, null, null);
            ApplyEvaluatedStats(stats, refillToMax: false);
        }
        public bool SelectSkill(int index)
        {
            if (!SkillUnlocked(index)) { Feedback="Chiêu chưa mở ở phái / cấp hiện tại"; return false; }
            selectedSkill=index; return true;
        }
        public bool SelectDemoSkill(int index)
        {
            if(index<0 || index>=Skills.Length || playerLevel<Skills[index].level) return false;
            int nextClass=index==0?0:index<=3?1:2;
            if(playerClass!=nextClass)SetPlayerClass(nextClass);
            return SelectSkill(index);
        }
        public bool TryAutoExecute(bool approach)
        {
            if(!live || !skillsEnabled || PlayerHP<=0 || Pending || PlayerActing || SkillCooldown(selectedSkill)>0 || !SkillUnlocked(selectedSkill) || !CanAttackWithWeapon)return false;
            if(!AutoTargetUsable(approach) && Selection!=FocusMode.Explicit)
                AcquireSkillFocus(selectedSkill,approach);
            if(!AutoTargetUsable(approach))return false;
            int casts=PlayerCasts;Execute();return Pending || PlayerCasts>casts;
        }
        private bool AutoTargetUsable(bool approach)
            => Valid(focus,focusLife) && IsSkillCandidate(focus,selectedSkill,approach);

        public float ActionHitDelay { get; private set; }
        public static float BowReleaseDelay(int skill)=>skill==6?.12f:.04f;
        public static int BowFlightTicks(Vector2 displacement,int skill)
        {
            // nameCS advances in native pixels. Use unsigned axes to keep left/right and up/down symmetric.
            var remaining=new Vector2Int(Mathf.RoundToInt(Mathf.Abs(displacement.x)*32),Mathf.RoundToInt(Mathf.Abs(displacement.y)*32));
            var fraction=Vector2Int.zero;
            int cap=skill==6?8:7;
            for(int ticks=1;ticks<=cap;ticks++)
            {
                int shift=remaining.x+remaining.y<60?3:4;
                fraction.x+=remaining.x<<2;
                fraction.y+=remaining.y<<2;
                remaining.x=remaining.x<5?0:Mathf.Max(0,remaining.x-(fraction.x>>shift));
                remaining.y=remaining.y<5?0:Mathf.Max(0,remaining.y-(fraction.y>>shift));
                fraction.x&=15;
                fraction.y&=15;
                if(remaining.x<=6 && remaining.y<=6)return Mathf.Max(3,ticks);
            }
            return cap;
        }
        public void SelectSlot(int slot) => SelectSkill(playerClass==0 ? (slot==0 ? 0 : -1) : (playerClass==1 ? 1 : 4)+slot);
        private void ResizeSkillCandidates()
        {
            int len = mobs != null ? mobs.Length : 0;
            candidateInside = new bool[len];
            candidateLives = new int[len];
        }

        private void ResetSkills()
        {
            if(TryGetComponent<BambooProbeInput>(out var input))input.StopAutoAttack();
            Array.Clear(skillReady,0,skillReady.Length); PlayerMP=MaxMP;
            ResizeSkillCandidates();
            if (skillArt == null) skillArt=GetComponent<BambooProbeSkillPreview>();
            if (skillArt != null) skillArt.Stop();
        }
        public static BambooProbeCombatDefinition.Fighter StatsAtLevel(string label, int level, BambooProbeCombatDefinition.Fighter movement)
        {
            if (level < 1 || level > 20) throw new ArgumentOutOfRangeException(nameof(level));
            float x = level - 5;
            return new BambooProbeCombatDefinition.Fighter {
                id = label,
                level = level,
                hp = Round(level <= 5 ? 40 + 1.15f * level * level * level : 185 + 56f * x + 7.5f * x * x),
                attack = Round(level <= 5 ? 10 + 2.5f * level + .12f * level * level : 25.5f + 2.2f * x + .36f * x * x),
                defense = Round(level <= 5 ? 2 + .8f * level : 6f + .6f * x + .18f * x * x),
                accuracy = 60 + 4 * level,
                evasion = 20 + 2 * level,
                speed = movement.speed,
                melee = movement.melee,
                ranged = movement.ranged,
                interval = Mathf.Min(movement.interval, 2.1f),
                rangedHit = movement.rangedHit
            };
        }
        private static int Round(float value) => Mathf.FloorToInt(value+.5f);
        public static float SkillVerticalLimit(int skill) => skill<4?1:Skills[skill].range;
        public Vector2 MobCenter(int index) => Center(mobs[index]);
        public string SkillTargetBlock(int index,int skill)
        {
            if(skill<0 || skill>=Skills.Length)return "Chưa chọn kỹ năng";
            if(index<0 || index>=mobs.Length || mobs[index].hp<=0)return "Mục tiêu không còn sống";
            return PrimaryBlock(PlayerCenter, MobCenter(index), skill);
        }
        private string PrimaryBlock(Vector2 origin, Vector2 target, int skill)
        {
            if(Vector2.Distance(origin,target)>Skills[skill].range)return "Ngoài tầm";
            if(Mathf.Abs(origin.y-target.y)>SkillVerticalLimit(skill))return "Lệch tầng cận chiến";
            return HasSight(origin,target)?"":"Vật cản";
        }
        private bool SkillEligible(int index, int life, Vector2 origin, int skill)
            => Valid(index,life) && PrimaryBlock(origin, MobCenter(index), skill).Length == 0;
        public bool CanApproachWorldPoint(Vector2 targetPos, float interactRange, float maxExtraHorizDist = 9.0f, float maxVerticalDelta = 1.15f)
        {
            if (PlayerHP <= 0 || !TryApproachDestination(motor, targetPos, interactRange, out float destination,
                    maxExtraHorizDist, maxVerticalDelta)) return false;
            return HasSight(PlayerCenter, targetPos + Vector2.up * 0.5f) &&
                HasContinuousGroundSupport(motor.Position.x, destination, motor.Position.y);
        }

        public static bool TryApproachDestination(BambooProbeMotor motor, Vector2 targetPos, float interactRange,
            out float destination, float maxExtraHorizDist = 9f, float maxVerticalDelta = 1.15f)
        {
            destination = 0;
            if (!motor || !motor.Grounded) return false;
            float dy = Mathf.Abs(motor.Position.y - targetPos.y);
            float effectiveRange = Mathf.Max(0.35f, interactRange - 0.15f);
            float allowedDy = Mathf.Min(maxVerticalDelta, Mathf.Max(0.25f, effectiveRange - 0.05f));
            if (dy > allowedDy || Mathf.Abs(motor.Position.x - targetPos.x) > interactRange + maxExtraHorizDist)
                return false;

            float horizReach = Mathf.Sqrt(Mathf.Max(0.0625f, effectiveRange * effectiveRange - dy * dy));
            destination = Mathf.MoveTowards(targetPos.x, motor.Position.x, horizReach);
            return true;
        }

        private bool SkillApproach(Mob m, int skill)
        {
            float dy = Mathf.Abs(PlayerCenter.y - Center(m).y);
            float maxApproachDy = skill < 4 ? 0.35f : SkillVerticalLimit(skill);
            if (!motor.Grounded ||
                dy > maxApproachDy ||
                Mathf.Abs(motor.Position.x - m.position.x) > Skills[skill].range + 4.5f ||
                !HasSight(PlayerCenter, Center(m)))
                return false;

            float reach = Mathf.Max(0.25f, Skills[skill].range - 0.22f);
            float horizReach = dy < reach ? Mathf.Sqrt(Mathf.Max(0.0625f, reach * reach - dy * dy)) : 0.25f;
            float destination = Mathf.MoveTowards(m.position.x, motor.Position.x, horizReach);
            return HasContinuousGroundSupport(motor.Position.x, destination, motor.Position.y);
        }

        private bool HasContinuousGroundSupport(float startX, float destinationX, float footY)
            => HasContinuousGroundSupport(gameObject.scene.GetPhysicsScene2D(), motor.OnWaterSurface,
                startX, destinationX, footY);

        public static bool HasContinuousGroundSupport(PhysicsScene2D physics2D, bool onWater, float startX,
            float destinationX, float footY)
        {
            var filter = ContactFilter2D.noFilter;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(destinationX - startX) / 0.25f));
            for (int step = 0; step <= steps; step++)
            {
                float x = Mathf.Lerp(startX, destinationX, (float)step / steps);
                bool supported = false;
                int hitCount = physics2D.Raycast(new Vector2(x, footY + 0.14f), Vector2.down, 0.34f, filter, LineHits);
                for (int i = 0; i < hitCount; i++)
                {
                    var hit = LineHits[i];
                    if (hit.collider != null && !hit.collider.isTrigger && hit.normal.y > 0.5f &&
                        IsSurfaceCollider(hit.collider) &&
                        Mathf.Abs(hit.point.y - footY) < 0.20f)
                    {
                        supported = true;
                        break;
                    }
                }
                if (!supported && onWater)
                {
                    int ptCount = physics2D.OverlapPoint(new Vector2(x, footY), filter, PointHits);
                    for (int i = 0; i < ptCount; i++)
                    {
                        var col = PointHits[i];
                        if (col != null && col.isTrigger && col.TryGetComponent<BambooProbeSurface>(out var ws) && ws.Water)
                        {
                            supported = true;
                            break;
                        }
                    }
                }
                if (!supported) return false;
            }
            return true;
        }
        private float approachProgressAt,approachProgressX;

        private bool IsSkillCandidate(int index,int skill,bool approach)
            => mobs[index].hp>0 && (SkillEligible(index,mobs[index].life,PlayerCenter,skill) ||
                approach && SkillApproach(mobs[index],skill));

        private int BowElevationTier(Mob m)
        {
            if (motor == null) return 0;
            float dy = m.position.y - motor.Position.y;
            if (dy <= 0.45f) return 0;
            if (dy <= 1.60f) return 1;
            return 2;
        }

        private bool TryGetNearestSkillMob(int skill, bool approach, out int mobIndex, out float distance)
        {
            mobIndex = -1;
            distance = float.MaxValue;
            bool bowSkill = skill >= 4 && skill <= 6;
            int bestTier = int.MaxValue;
            float bestY = float.MaxValue;
            for (int pass = 0; pass < (approach ? 2 : 1) && mobIndex < 0; pass++)
                for (int i = 0; i < mobs.Length; i++)
                    if (mobs[i].hp > 0 && (pass == 0 ? SkillEligible(i, mobs[i].life, PlayerCenter, skill) : SkillApproach(mobs[i], skill)))
                    {
                        Vector2 delta = Center(mobs[i]) - PlayerCenter;
                        float d = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
                        int tier = bowSkill ? BowElevationTier(mobs[i]) : 0;
                        float my = mobs[i].position.y;
                        if (tier < bestTier ||
                            (tier == bestTier && (d < distance - 0.001f || (Mathf.Abs(d - distance) <= 0.001f && my < bestY))))
                        {
                            mobIndex = i;
                            distance = d;
                            bestTier = tier;
                            bestY = my;
                        }
                    }
            return mobIndex >= 0;
        }

        private void AcquireSkillFocus(int skill,bool approach=true)
        {
            if (TryGetNearestSkillMob(skill, approach, out int best, out _)) Select(best, FocusMode.Auto);
            else Selection=FocusMode.Auto;
        }
        private bool AutoTargetRetained(int index)
        {
            if (!Valid(index, mobs[index].life)) return false;
            Vector2 delta = Center(mobs[index]) - PlayerCenter;
            float maxDx = Skills[selectedSkill].range + 5.0f;
            float maxDy = motor != null && !motor.Grounded ? 4.5f : 2.4f;
            return Mathf.Abs(delta.x) <= maxDx && Mathf.Abs(delta.y) <= maxDy;
        }
        private void UpdateCandidatePresence()
        {
            if(PlayerHP<=0)return;
            if (candidateInside == null || candidateInside.Length != mobs.Length)
                ResizeSkillCandidates();
            bool entered=false, available=false;
            for(int i=0;i<mobs.Length;i++)
            {
                bool inside=IsSkillCandidate(i,selectedSkill,true);
                if(inside && (!candidateInside[i] || candidateLives[i]!=mobs[i].life))entered=true;
                available|=inside;
                candidateInside[i]=inside;candidateLives[i]=mobs[i].life;
            }
            bool airborneHold = motor != null && !motor.Grounded && focus >= 0 && AutoTargetRetained(focus);
            bool keepCurrent = focus >= 0 && (airborneHold || candidateInside[focus] || (KeepTargetInPack && AutoTargetRetained(focus)));
            bool handoff = Selection == FocusMode.Auto && focus >= 0 && !keepCurrent && !PlayerActing && !Pending;
            bool allowPassiveAuto = !worldFocusActive && AcquireMode == FocusAcquireMode.AutoProximity && focus < 0 && (entered || Selection == FocusMode.Auto);
            if(available && (handoff || allowPassiveAuto))
                AcquireSkillFocus(selectedSkill);
            else if (handoff)
            {
                focus = -1;
                CancelPending();
            }
            else if (!KeepTargetInPack && motor != null && motor.Grounded && !worldFocusActive && Selection == FocusMode.Auto && focus >= 0 && !PlayerActing && !Pending && available && clock - lastAutoSwitchAt >= 0.35f)
            {
                if (TryGetNearestAutoMob(out int nearestMob, out float nearestDist) && nearestMob != focus)
                {
                    Vector2 delta = Center(mobs[focus]) - PlayerCenter;
                    float curDist = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
                    bool bowSkill = selectedSkill >= 4 && selectedSkill <= 6;
                    bool betterTier = bowSkill && BowElevationTier(mobs[nearestMob]) < BowElevationTier(mobs[focus]);
                    bool worseTier = bowSkill && BowElevationTier(mobs[nearestMob]) > BowElevationTier(mobs[focus]);
                    if (betterTier || (!worseTier && nearestDist + 0.45f < curDist))
                    {
                        Select(nearestMob, FocusMode.Auto);
                        lastAutoSwitchAt = clock;
                    }
                }
            }
        }

        private void ExecuteSkill()
        {
            CancelPending();
            if (PracticeLocked || !live || PlayerHP<=0 || !SkillUnlocked(selectedSkill)) return;
            if (!CanAttackWithWeapon) { Feedback="Cần trang bị vũ khí để tấn công"; return; }
            int skill=selectedSkill;
            if (!UnlimitedMP && PlayerMP<Skills[skill].mp) { Feedback="Không đủ MP"; return; }
            float ready=Mathf.Max(skillReady[skill],actionAt+Skills[actionSkill].actionLock);
            if (ready-clock>.1801f) { Feedback="Đang hồi chiêu / khóa động tác"; return; }
            if (!Valid(focus,focusLife) || Selection==FocusMode.Auto && !AutoTargetUsable(true))
            {
                // Prefer immediately executable targets, then a bounded same-floor approach.
                AcquireSkillFocus(skill);
            }
            if (!Valid(focus,focusLife)) { Feedback="Không có mục tiêu hợp lệ"; return; }
            if (ready<=clock && SkillEligible(focus,focusLife,PlayerCenter,skill)) { StartSkill(focus,skill); return; }
            if (!SkillEligible(focus,focusLife,PlayerCenter,skill) && !SkillApproach(mobs[focus],skill))
            { Feedback="Ngoài tầm / khác nền / bị vách chắn; giữ mục tiêu"; return; }
            pendingSkill=skill; pendingTarget=focus; pendingLife=focusLife;
            pendingUntil=clock+(ready>clock ? .18f : 1.6f);
            approachProgressAt=clock;approachProgressX=motor.Position.x;
            Feedback=ready>clock ? "Đệm một lần thi triển" : "Tiếp cận cùng nền";
        }
        private void StartSkill(int target, int skill)
        {
            if (!CanAttackWithWeapon) { CancelPending(); Feedback = "Cần trang bị vũ khí để tấn công"; return; }
            if(!SkillUnlocked(skill) || !UnlimitedMP && PlayerMP<Skills[skill].mp)
            { CancelPending(); Feedback="Không còn đủ điều kiện thi triển"; return; }
            actionSkill=skill; actionTarget=target; actionLife=mobs[target].life; actionAt=clock; actionOrigin=PlayerCenter;
            actionFacing=mobs[target].position.x>=motor.Position.x ? 1 : -1; actionAir=!motor.Grounded;
            if(skill>=4)bowAimAtCast=Center(mobs[target]);
            ActionHitDelay=skill<4?Skills[skill].hit:BowReleaseDelay(skill)+BowFlightTicks(bowAimAtCast-actionOrigin,skill)/30f;
            motor.FaceAction(actionFacing);
            actionResolved=false; attackSnapshot=EffectiveAttack;
            masterySnapshot=playerLevel>=13;
            accuracySnapshot=EffectiveAccuracy;
            critSnapshot=EffectiveCritChance;
            skillDamageBonusSnapshot=SkillDamageBonus;
            if(!UnlimitedMP)PlayerMP-=Skills[skill].mp;
            skillReady[skill]=clock+SkillCooldownDuration(skill); PlayerCasts++;
            CancelPending(); skillTargetCount=0; AddSkillTarget(target);
            if(skill==5)
            {
                AddNearestTargets(target,skill);
                if(skillTargetCount==1) { AddSkillTarget(target); AddSkillTarget(target); }
                else if(skillTargetCount==2) AddSkillTarget(target);
            }
            if(skillArt!=null) {skillArt.PlayCombat(skill,actionFacing,motor.Position,Center(mobs[target]),ActionHitDelay,Skills[skill].actionLock);skillArt.BindCombatTargets(mobs,skillTargets,skillLives,skillTargetCount);}
            Feedback=skillArt!=null ? skillArt.Data.profiles[skill].label : "Thi triển";
            OnPlayerSkillCast?.Invoke(skill);
        }
        private void AddSkillTarget(int index)
        { skillTargets[skillTargetCount]=index; skillLives[skillTargetCount]=mobs[index].life; skillTargetCount++; }
        public static Vector2 SplashRadii { get; } = new Vector2(3.35f, 1.35f);
        public static float SplashReach(int skill) => Skills[skill].range + SplashRadii.x;
        private Vector2 bowAimAtCast;

        internal bool CanPropagate(Vector2 origin, Vector2 primary, Vector2 secondary, int skill)
        {
            Vector2 normalized = (secondary-primary)/SplashRadii;
            float reach=SplashReach(skill);
            return normalized.sqrMagnitude<=1 && (secondary-origin).sqrMagnitude<=reach*reach &&
                HasSight(primary,secondary);
        }

        private void AddNearestTargets(int primary, int skill)
        {
            Vector2 origin=Center(mobs[primary]);
            while(skillTargetCount<Skills[skill].cap)
            {
                int best=-1; float distance=float.MaxValue;
                for(int i=0;i<mobs.Length;i++)
                {
                    if(i==primary || !Valid(i,mobs[i].life)) continue;
                    bool exists=false; for(int j=0;j<skillTargetCount;j++) if(skillTargets[j]==i) exists=true;
                    if(exists) continue;
                    Vector2 center=Center(mobs[i]); float d=(center-origin).sqrMagnitude;
                    if(d<distance && CanPropagate(actionOrigin,origin,center,skill)) { distance=d; best=i; }
                }
                if(best<0) break;
                AddSkillTarget(best);
            }
        }
        private void StepSkills()
        {
            UpdateCandidatePresence();
            ResolveSkillHit();
            if(Pending)
            {
                if(clock>pendingUntil+.0001f || !Valid(pendingTarget,pendingLife) || PlayerHP<=0 || !CanAttackWithWeapon || !UnlimitedMP && PlayerMP<Skills[pendingSkill].mp) CancelPending();
                else if(!PlayerActing && clock+.0001f>=skillReady[pendingSkill])
                {
                    if(SkillEligible(pendingTarget,pendingLife,PlayerCenter,pendingSkill)) StartSkill(pendingTarget,pendingSkill);
                    else if(SkillApproach(mobs[pendingTarget],pendingSkill))
                    {
                        if(Mathf.Abs(motor.Position.x-approachProgressX)>.05f){approachProgressAt=clock;approachProgressX=motor.Position.x;}
                        if(clock-approachProgressAt>.35f){CancelPending();Feedback="Tiếp cận bị chặn / không tiến triển";}
                        else motor.SetMove(Mathf.Sign(mobs[pendingTarget].position.x-motor.Position.x));
                    }
                    else CancelPending();
                }
            }
        }

        private void ResolveSkillHit()
        {
            if(actionResolved || actionTarget<0 || clock+.0001f<actionAt+ActionHitDelay) return;
            actionResolved=true;
            if(PlayerHP<=0) return;
            bool primary=SkillEligible(actionTarget,actionLife,actionOrigin,actionSkill);
            if(actionSkill!=5 && !primary) { Feedback="Hụt: mục tiêu không còn hợp lệ"; return; }
            if(actionSkill==2 || actionSkill==3 || actionSkill==6) AddNearestTargets(actionTarget,actionSkill);
            bool samePrimary=Valid(actionTarget,actionLife);
            Vector2 linkOrigin=samePrimary?Center(mobs[actionTarget]):bowAimAtCast;
            Vector2 linkVisual=samePrimary?BambooProbeMobPreview.PresentationCenter(mobs[actionTarget]):linkOrigin;
            Array.Clear(statusChecked,0,statusChecked.Length);
            for(int i=0;i<skillTargetCount;i++)
            {
                int index=skillTargets[i];
                if(!Valid(index,skillLives[i])) continue;
                if(actionSkill==5 && (index==actionTarget?!primary:!CanPropagate(actionOrigin,linkOrigin,Center(mobs[index]),actionSkill))) continue;
                float power = SkillPower(actionSkill, i, Vector2.Distance(actionOrigin, Center(mobs[index])),
                    masterySnapshot, skillDamageBonusSnapshot);
                var m=mobs[index];
                int damage=RollDamage(attackSnapshot*power,m.stats.defense,accuracySnapshot,m.stats.evasion,true,out bool critical,critSnapshot);
                HurtMob(index,damage,actionFacing,critical,skillIndex:actionSkill); ResolvedHits++;
                if(damage>0 && skillArt!=null)skillArt.PresentLandedHit(index,m);
                if(damage<=0 || m.hp<=0) continue;
                bool duplicate=false; for(int j=0;j<i;j++) if(statusChecked[j] && skillTargets[j]==index) duplicate=true;
                if(!duplicate) { statusChecked[i]=true; ApplySkillStatus(m,actionSkill); }
            }
            if(skillArt!=null)skillArt.PresentLinks(actionTarget,linkVisual);
        }
        public static float SkillPower(int skill, int index, float distance, bool mastery, float bonus)
        {
            float power = skill == 5 ? SpreadPower(index) : skill == 3 ? 2.8f - index * .2f :
                skill == 6 && index > 0 ? 1.6f : Skills[skill].power;
            if (mastery && (skill >= 1 && skill <= 3 && distance <= 1.2f || skill >= 4 && distance >= 4))
                power *= 1.12f;
            return skill >= 1 ? power * bonus : power;
        }

        public static float StatusChance(int skill, bool boss, bool linh) => skill switch {
            2 => .04f, 3 => .7f, 5 => boss ? .02f : linh ? .03f : .05f,
            6 => boss ? 1 : linh ? .40f : .55f, _ => 0
        };

        public static int BurnDamage(int attack, int defense) => Mathf.Max(1, Round(.06f * attack * 100 / (100 + defense)));

        private static float SpreadPower(int index) => index==0 ? .7f : index==1 ? .6f : .5f;
        private void ApplySkillStatus(Mob m,int skill)
        {
            if((skill==2 || skill==3) && UnityEngine.Random.value<StatusChance(skill, false, false))
            { if(m.burnUntil<clock) m.burnNext=clock+1; m.burnUntil=clock+6; m.burnAttack=attackSnapshot; }
            if((skill!=5 && skill!=6) || clock<m.frozenUntil || clock<m.freezeProtectedUntil) return;
            float chance=StatusChance(skill, m.view.Definition.boss, m.IsLinhBien);
            if(UnityEngine.Random.value>=chance) return;
            if(m.view.Definition.boss) { m.slowUntil=clock+3; BossEncounter?.ApplySlow(3f); }
            else { m.frozenUntil=clock+1.5f; m.freezeProtectedUntil=m.frozenUntil+3; m.resolved=true; m.ranged=false; m.state=MobState.Idle; m.flight=null; }
        }
        private static void ClearStatuses(Mob m)
        { m.burnUntil=m.burnNext=m.frozenUntil=m.freezeProtectedUntil=m.slowUntil=0; }
        private bool StepStatuses(Mob m, float dt)
        {
            if(m.state==MobState.Return) { ClearStatuses(m); return false; }
            if(m.burnUntil>0 && clock>=m.burnNext && m.burnNext<=m.burnUntil+.0001f)
            {
                m.burnNext+=1; int index=Array.IndexOf(mobs,m);
                HurtMob(index,BurnDamage(m.burnAttack, m.stats.defense),recoil:false,direct:false);
                if(m.hp<=0) return true;
            }
            if(clock<m.slowUntil && m.nextAttack>clock && m.state!=MobState.Attack && m.state!=MobState.Recovery) m.nextAttack+=dt*.25f;
            return clock<m.frozenUntil;
        }
    }
}
