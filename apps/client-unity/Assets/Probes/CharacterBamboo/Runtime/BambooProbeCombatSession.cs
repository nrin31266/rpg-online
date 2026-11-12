using System;
using UnityEngine;

namespace HuyenLo.Probes
{
    // shortcut: one-player local authority fixture; transport/threat/loot belong to production G-N/G-D.
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(BambooProbeMotor), typeof(BambooProbeVisual))]
    public sealed class BambooProbeCombatSession : MonoBehaviour
    {
        public enum MobState { Idle, Chase, Attack, Recovery, Return, Dead, Patrol }
        public enum FocusMode { None, Auto, Explicit }
        // NSO nameBM: native pixels, downward Y, two fixed-point movement legs per 30 Hz tick.
        public sealed class HomingFlight
        {
            public readonly Vector2[] trail = new Vector2[7];
            public int TrailCount { get; private set; }
            public bool Active { get; private set; }
            public Vector2 Position => origin + new Vector2(x / 32f, -y / 32f);
            private Vector2 origin;
            private int x, y, angle, speed, legs;
            private float accumulator;
            public void Start(Vector2 start, Vector2 target)
            {
                origin = start; x = y = legs = TrailCount = 0;
                angle = target.x >= start.x ? 300 : 240; speed = 256;
                accumulator = 0; Active = true;
            }
            public void Step(float dt, Vector2 target)
            {
                accumulator += dt;
                while (Active && accumulator + .000001f >= 1f / 30)
                {
                    accumulator -= 1f / 30;
                    int vx = 0, vy = 0;
                    for (int leg = 0; leg < 2; leg++)
                    {
                        int dx = Mathf.RoundToInt((target.x - origin.x) * 32) - x;
                        int dy = Mathf.RoundToInt((origin.y - target.y) * 32) - y;
                        if ((Mathf.Abs(dx) < 16 && Mathf.Abs(dy) < 16) || ++legs > 60)
                        { Active = false; return; }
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
                        for (int i = trail.Length - 1; i > 0; i--) trail[i] = trail[i - 1];
                        trail[0] = Position; TrailCount = Mathf.Min(TrailCount + 1, trail.Length);
                        x += (dx + vx) >> 10; y += (dy + vy) >> 10;
                    }
                }
            }
        }
        [Serializable] public sealed class Mob
        {
            public BambooProbeMobPreview view;
            public Vector2 home;
            public Vector2 walkX;
            public string spawnGroup;
            [NonSerialized] public BambooProbeCombatDefinition.Fighter stats;
            [NonSerialized] public Vector2 position, previous, origin, aim;
            [NonSerialized] public int hp, life, facing = -1, attackFacing;
            [NonSerialized] public float actionAt, nextAttack, deathAt, hitAt = -100;
            [NonSerialized] public bool resolved, ranged, effectReleased, engaged;
            [NonSerialized] public float unreachableSince = -1;
            [NonSerialized] public float recoilLeft;
            [NonSerialized] public float patrolTarget, patrolRestUntil;
            [NonSerialized] public float animationOffset;
            [NonSerialized] public int hitDirection;
            [NonSerialized] public MobState state;
            [NonSerialized] public HomingFlight flight;
        }
        [SerializeField] private BambooProbeCombatDefinition definition;
        [SerializeField] private Mob[] mobs;
        private BambooProbeMotor motor;
        private BambooProbeVisual visual;
        private float clock, nextAttack, actionAt = -100, pendingUntil;
        private int actionTarget = -1, actionLife, pendingTarget = -1, pendingLife, focus = -1, focusLife;
        private Vector2 actionOrigin;
        private bool actionResolved, actionAir, live = true;
        private int actionFacing = 1, attackSnapshot;
        public bool AIEnabled { get; set; } = true;
        public bool Invulnerable { get; set; }
        public bool CombatEnabled
        {
            get => live;
            set { if (live == value) return; live = value; ResetCombat(); }
        }
        public BambooProbeCombatDefinition Definition => definition;
        public Mob[] Mobs => mobs;
        public int PlayerHP { get; private set; }
        public int Focus => focus;
        public FocusMode Selection { get; private set; }
        public string Feedback { get; private set; } = "Tab chọn · E đánh · click chỉ chọn";
        public float PlayerHitAt { get; private set; } = -100;
        public float PlayerDeathAt { get; private set; } = -100;
        public int PlayerHitDirection { get; private set; }
        public float PlayerDamageAt { get; private set; } = -100;
        public int PlayerDamage { get; private set; }
        public int PlayerCasts { get; private set; }
        public int ResolvedHits { get; private set; }
        public float Clock => clock;
        public float Cooldown => Mathf.Max(0, nextAttack - clock);
        public bool Pending => pendingTarget >= 0;
        public bool PlayerActing => live && PlayerHP > 0 && clock - actionAt < definition.playerLock;
        public float ActionAge => clock - actionAt;
        public bool ActionAir => actionAir;
        public int ActionFacing => actionFacing;
        public Vector2 PlayerCenter => motor.Position + Vector2.up * .8f;

        private void Awake()
        {
            motor = GetComponent<BambooProbeMotor>();
            visual = GetComponent<BambooProbeVisual>();
            if (definition == null || definition.player == null || mobs == null || Array.Exists(mobs, m => m.view == null))
            {
                Debug.LogError("Missing probe combat definition or mob bindings", this);
                live = false; enabled = false; return;
            }
            ResetCombat();
        }
        private void FixedUpdate() => Step(Time.fixedDeltaTime);
        public void ResetCombat()
        {
            CancelPending();
            actionTarget = -1; actionAt = -100; nextAttack = clock;
            PlayerHP = definition.player.hp;
            PlayerHitAt = PlayerDeathAt = -100;
            PlayerDamageAt = -100;
            PlayerCasts = ResolvedHits = 0;
            ClearFocus();
            for (int i = 0; i < mobs.Length; i++)
            {
                var m = mobs[i];
                m.stats = m.view.Definition.id == "nso-reference-178" ? definition.wolf : definition.bandit;
                m.previous = m.position = m.home; m.hp = m.stats.hp; m.life++;
                RestPatrol(m); m.nextAttack = clock + .4f + i * .3f;
                m.hitAt = -100; m.facing = -1;
                m.animationOffset = UnityEngine.Random.Range(0f, 2f);
                m.engaged = false; m.unreachableSince = -1;
                m.recoilLeft = 0;
                m.view.ResetPreview();
                m.view.CombatDriven = live;
                m.view.transform.position = m.position;
            }
        }
        public void ResetPlayerCombat()
        {
            PlayerHP = definition.player.hp; PlayerHitAt = -100;
            PlayerDeathAt = -100;
            PlayerDamageAt = -100;
            CancelPending(); actionAt = -100; actionTarget = -1; nextAttack = clock;
            foreach (var m in mobs) if (m.state == MobState.Attack || m.state == MobState.Recovery) m.state = MobState.Return;
        }
        public void CancelPending() { bool hadPending = Pending; pendingTarget = -1; if (hadPending && motor != null) motor.SetMove(0); }
        public void ClearFocus() { focus = -1; Selection = FocusMode.None; CancelPending(); }
        private bool Valid(int index, int life) => index >= 0 && index < mobs.Length && mobs[index].hp > 0 && mobs[index].life == life;
        public void Select(int index, FocusMode mode = FocusMode.Explicit)
        {
            CancelPending();
            if (index < 0 || index >= mobs.Length || mobs[index].hp <= 0) { ClearFocus(); return; }
            focus = index; focusLife = mobs[index].life; Selection = mode;
        }
        public void Cycle(int direction)
        {
            int start = focus >= 0 ? focus : direction > 0 ? -1 : 0;
            for (int n = 1; n <= mobs.Length; n++)
            {
                int i = (start + direction * n + mobs.Length * 2) % mobs.Length;
                if (mobs[i].hp > 0 && Vector2.Distance(PlayerCenter, Center(mobs[i])) <= 12) { Select(i); return; }
            }
        }
        public void SelectAt(Vector2 world)
        {
            int chosen = -1; float distance = 1.3f;
            for (int i = 0; i < mobs.Length; i++)
            {
                float d = Vector2.Distance(world, Center(mobs[i]));
                if (mobs[i].hp > 0 && d < distance) { chosen = i; distance = d; }
            }
            if (chosen >= 0) Select(chosen);
        }
        private void AcquireAuto()
        {
            int nearest = -1; float distance = 6;
            for (int i = 0; i < mobs.Length; i++)
            {
                float d = Vector2.Distance(PlayerCenter, Center(mobs[i]));
                if (mobs[i].hp > 0 && d < distance) { nearest = i; distance = d; }
            }
            if (nearest >= 0) Select(nearest, FocusMode.Auto);
            else Selection = FocusMode.Auto;
        }
        private void InvalidateFocus()
        {
            bool auto = Selection == FocusMode.Auto;
            ClearFocus();
            if (auto) AcquireAuto();
        }
        public void Execute()
        {
            CancelPending();
            if (!live || PlayerHP <= 0) return;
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
            attackSnapshot = definition.player.attack; actionAir = !motor.Grounded;
            nextAttack = clock + definition.playerCooldown; PlayerCasts++;
            Feedback = "Kiếm Tân Lữ";
        }
        public void Step(float dt)
        {
            if (dt <= 0 || float.IsNaN(dt) || float.IsInfinity(dt)) throw new ArgumentOutOfRangeException(nameof(dt));
            if (!live) return;
            clock += dt;
            if (focus >= 0 && (!Valid(focus, focusLife) || Vector2.Distance(PlayerCenter, Center(mobs[focus])) > 12)) InvalidateFocus();
            else if (focus < 0 && Selection == FocusMode.Auto) AcquireAuto();
            if (Pending)
            {
                if (clock > pendingUntil + .0001f || !Valid(pendingTarget, pendingLife) || PlayerHP <= 0 || visual.UseBow) CancelPending();
                else if (clock + .0001f >= nextAttack && !PlayerActing)
                {
                    if (InPlayerRange(mobs[pendingTarget])) StartPlayer(pendingTarget);
                    else if (CanApproach(mobs[pendingTarget]))
                        motor.SetMove(Mathf.Sign(mobs[pendingTarget].position.x - motor.Position.x));
                    else CancelPending();
                }
            }
            if (!actionResolved && actionTarget >= 0 && clock + .0001f >= actionAt + definition.playerHit)
            {
                actionResolved = true;
                if (PlayerHP > 0 && Valid(actionTarget, actionLife))
                {
                    var m = mobs[actionTarget];
                    if (Vector2.Distance(actionOrigin, Center(m)) <= definition.playerRange && Mathf.Abs(actionOrigin.y - Center(m).y) <= 1 && HasSight(actionOrigin, Center(m)))
                    {
                        int damage = RollDamage(attackSnapshot, m.stats.defense, definition.player.accuracy, m.stats.evasion, true, out bool critical);
                        HurtMob(actionTarget, damage, actionFacing, critical); ResolvedHits++;
                    }
                    else Feedback = "Hụt: mục tiêu rời tầm";
                }
            }
            foreach (var m in mobs) m.previous = m.position;
            foreach (var m in mobs) StepMob(m, dt);
        }
        public static int Damage(int attack, int defense, float variation, bool crit)
            => Mathf.Max(1, Mathf.FloorToInt(attack * 100f / (100 + defense) * variation * (crit ? 1.5f : 1) + .5f));
        private static int RollDamage(int attack, int defense, int accuracy, int evasion, bool player, out bool critical)
        {
            critical = false;
            float evade = .02f + .43f * evasion / (evasion + 2.5f * accuracy);
            if (UnityEngine.Random.value < evade) return 0;
            float variation = UnityEngine.Random.Range(.95f, 1.05f);
            critical = player && UnityEngine.Random.value < .05f;
            return Damage(attack, defense, variation, critical);
        }
        public void HurtMob(int index, int damage, int strikeFacing = 0, bool critical = false)
        {
            if (index < 0 || index >= mobs.Length || damage < 0) throw new ArgumentOutOfRangeException();
            var m = mobs[index]; if (m.hp <= 0) return;
            int lost = Mathf.Min(damage, m.hp); m.hp -= lost;
            if (lost > 0)
            {
                m.hitAt = clock; m.engaged = true;
                m.hitDirection = strikeFacing == 0 ? (PlayerCenter.x <= Center(m).x ? 1 : -1) : (strikeFacing > 0 ? 1 : -1);
                m.recoilLeft = 6f / 32;
                if (!string.IsNullOrEmpty(m.spawnGroup))
                    foreach (var ally in mobs)
                        if (ally.hp > 0 && ally.spawnGroup == m.spawnGroup && ally.state != MobState.Return) ally.engaged = true;
            }
            m.view.ShowDamage(lost, critical);
            Feedback = lost == 0 ? "Quái né đòn" : "−" + lost + " HP";
            if (m.hp == 0) { m.state = MobState.Dead; m.deathAt = clock; if (focus == index) InvalidateFocus(); }
        }
        private void StepMob(Mob m, float dt)
        {
            float actionDt = dt;
            if (m.state == MobState.Dead)
            {
                if (clock - m.deathAt >= definition.respawn)
                {
                    m.hp = m.stats.hp; m.life++; m.previous = m.position = m.home; m.state = MobState.Idle;
                    m.nextAttack = clock + .5f;
                    m.hitAt = -100; m.recoilLeft = 0; m.engaged = false; m.unreachableSince = -1;
                    RestPatrol(m);
                }
                return;
            }
            if (m.recoilLeft > 0)
            {
                float displacement = Mathf.Min(m.recoilLeft, 60f / 32 * dt);
                MoveMob(m, Mathf.Clamp(m.position.x + m.hitDirection * displacement, m.walkX.x, m.walkX.y), displacement);
                m.recoilLeft -= displacement;
                dt = 0; // Recoil owns translation briefly; action/AI clocks continue normally.
            }
            if (!AIEnabled) { m.state = MobState.Idle; return; }
            Vector2 delta = PlayerCenter - Center(m);
            bool playerValid = PlayerHP > 0 && Vector2.Distance(PlayerCenter, m.home + Vector2.up * .8f) <= definition.leash;
            if (!playerValid && m.engaged) m.state = MobState.Return;
            if (m.state == MobState.Return)
            {
                if (Mathf.Abs(m.home.x - m.position.x) > .02f) m.facing = m.home.x > m.position.x ? 1 : -1;
                MoveMob(m, m.home.x, m.stats.speed * 1.3f * dt);
                if (Mathf.Abs(m.position.x - m.home.x) < .01f) { RestPatrol(m); m.engaged = false; m.unreachableSince = -1; m.nextAttack = clock + .5f; }
                return;
            }
            if (m.state == MobState.Attack || m.state == MobState.Recovery)
            {
                float age = clock - m.actionAt;
                m.aim = PlayerCenter;
                bool projectile = m.ranged && m.view.Definition.id == "nso-reference-178";
                if (projectile && !m.resolved)
                    m.flight.Step(Mathf.Max(0, age - .04f) - Mathf.Max(0, age - actionDt - .04f), PlayerCenter);
                if (!m.resolved && (projectile ? !m.flight.Active : age >= (m.ranged ? m.stats.rangedHit : definition.mobHit)))
                {
                    m.resolved = true;
                    Vector2 hitDelta = PlayerCenter - (m.origin + Vector2.up * .8f);
                    bool hit = PlayerHP > 0 && (m.ranged
                        ? hitDelta.magnitude <= m.stats.ranged && Mathf.Abs(hitDelta.y) <= 3 && HasSight(m.origin + Vector2.up * .8f, PlayerCenter)
                        : Mathf.Abs(hitDelta.x) <= m.stats.melee && Mathf.Abs(hitDelta.y) <= 1 && hitDelta.x * m.attackFacing >= 0 && HasSight(m.origin + Vector2.up * .8f, PlayerCenter));
                    m.aim = PlayerCenter;
                    if (hit)
                    {
                        m.effectReleased = true;
                        int damage = RollDamage(m.stats.attack, definition.player.defense, m.stats.accuracy, definition.player.evasion, false, out _);
                        if (!Invulnerable) PlayerHP = Mathf.Max(0, PlayerHP - damage);
                        PlayerDamage = damage; PlayerDamageAt = clock;
                        if (damage > 0) { PlayerHitAt = clock; PlayerHitDirection = m.attackFacing; }
                        Feedback = damage == 0 ? "Bạn né đòn" : "Bị đánh −" + damage + " HP";
                        if (PlayerHP == 0) { PlayerDeathAt = clock; CancelPending(); actionTarget = -1; actionAt = -100; motor.ClearInput(); Feedback = "Đã gục · F5 hồi sinh"; }
                    }
                }
                if (age >= definition.mobLock && m.resolved) m.state = MobState.Idle;
                else if (m.resolved) m.state = MobState.Recovery;
                return;
            }
            bool passive = Mathf.Abs(motor.Position.y - m.home.y) <= .12f &&
                PlayerCenter.x >= Mathf.Max(m.walkX.x, m.home.x - 1.5f) - .625f &&
                PlayerCenter.x <= Mathf.Min(m.walkX.y, m.home.x + 1.5f) + .625f;
            if (!m.engaged && (!playerValid || !passive))
            {
                Patrol(m, dt);
                return;
            }
            bool melee = Mathf.Abs(delta.x) <= m.stats.melee && Mathf.Abs(delta.y) <= 1 && HasSight(Center(m), PlayerCenter);
            bool ranged = delta.magnitude <= m.stats.ranged && Mathf.Abs(delta.y) <= 3 && HasSight(Center(m), PlayerCenter);
            var nearest = new Vector2(Mathf.Clamp(PlayerCenter.x, m.walkX.x, m.walkX.y), Center(m).y);
            bool canMove = Mathf.Abs(nearest.x - m.position.x) > .08f && HasSight(Center(m), nearest);
            bool sameFloor = Mathf.Abs(motor.Position.y - m.home.y) <= .12f && PlayerCenter.x >= m.walkX.x && PlayerCenter.x <= m.walkX.y;
            bool canApproach = canMove && sameFloor;
            bool canReach = melee || ranged || canApproach || (canMove && Mathf.Abs(delta.y) <= 3 &&
                Vector2.Distance(nearest, PlayerCenter) <= m.stats.ranged && HasSight(nearest, PlayerCenter));
            if (!canReach)
            {
                if (m.engaged)
                {
                    if (m.unreachableSince < 0) m.unreachableSince = clock;
                    if (clock - m.unreachableSince >= .6f) m.state = MobState.Return;
                }
                else Patrol(m, dt);
                return;
            }
            m.engaged = true; m.unreachableSince = -1;
            if (Mathf.Abs(delta.x) > .08f) m.facing = delta.x > 0 ? 1 : -1;
            if (melee || ranged)
            {
                if (!melee && canApproach)
                {
                    Approach(m, dt);
                    if (m.state == MobState.Chase) return;
                }
                m.state = MobState.Idle;
                if (clock >= m.nextAttack)
                {
                    m.state = MobState.Attack; m.ranged = !melee; m.actionAt = clock;
                    m.origin = m.position; m.aim = PlayerCenter; m.attackFacing = m.facing; m.resolved = false; m.effectReleased = false;
                    if (m.ranged && m.view.Definition.id == "nso-reference-178")
                    {
                        if (m.flight == null) m.flight = new HomingFlight();
                        m.flight.Start(m.position + new Vector2(m.attackFacing * 65f / 96, 57f / 96), PlayerCenter);
                    }
                    m.nextAttack = clock + m.stats.interval;
                }
                else if (sameFloor && HasSight(Center(m), nearest)) Approach(m, dt);
            }
            else
            {
                Approach(m, dt);
            }
        }
        private void Approach(Mob m, float dt)
        {
            float side = PlayerCenter.x - m.position.x >= 0 ? 1 : -1;
            float target = Mathf.Clamp(PlayerCenter.x - side * m.stats.melee * .85f, m.walkX.x, m.walkX.y);
            int index = Array.IndexOf(mobs, m);
            for (int i = 0; i < mobs.Length; i++)
            {
                var other = mobs[i];
                if (other == m || other.hp <= 0 || other.state == MobState.Return || Mathf.Abs(other.previous.y - m.previous.y) > .12f) continue;
                float ahead = side * (other.previous.x - m.previous.x);
                if (ahead > .001f || (Mathf.Abs(ahead) <= .001f && i < index))
                    target = side > 0 ? Mathf.Min(target, other.previous.x - 1.1f) : Mathf.Max(target, other.previous.x + 1.1f);
            }
            target = Mathf.Clamp(target, m.walkX.x, m.walkX.y);
            // Contact/separation may stop forward progress, never push a mob away from the player.
            target = side > 0 ? Mathf.Max(m.position.x, target) : Mathf.Min(m.position.x, target);
            if (!HasSight(Center(m), new Vector2(target, Center(m).y))) { m.state = MobState.Idle; return; }
            bool moved = MoveMob(m, target, m.stats.speed * dt);
            m.state = (moved || dt == 0) && Mathf.Abs(target - m.position.x) > .08f ? MobState.Chase : MobState.Idle;
        }
        private void RestPatrol(Mob m)
        {
            m.state = MobState.Idle;
            m.patrolTarget = m.position.x;
            m.patrolRestUntil = clock + UnityEngine.Random.Range(1.2f, 2f);
        }
        private void Patrol(Mob m, float dt)
        {
            if (clock < m.patrolRestUntil) { m.state = MobState.Idle; return; }
            if (m.state != MobState.Patrol)
            {
                m.patrolTarget = UnityEngine.Random.Range(Mathf.Max(m.walkX.x, m.home.x - 1.5f), Mathf.Min(m.walkX.y, m.home.x + 1.5f));
                m.facing = m.patrolTarget > m.position.x ? 1 : -1;
                m.state = MobState.Patrol;
            }
            bool moved = MoveMob(m, m.patrolTarget, m.stats.speed * .45f * dt);
            if (Mathf.Abs(m.position.x - m.patrolTarget) < .01f || (!moved && dt > 0)) RestPatrol(m);
        }
        private static bool MoveMob(Mob m, float target, float distance)
        {
            float x = Mathf.MoveTowards(m.position.x, target, distance);
            float direction = Mathf.Sign(x - m.position.x);
            if (Mathf.Abs(x - m.position.x) < .00001f) return false;
            for (int level = 0; level < 2; level++)
            {
                float height = level == 0 ? .05f : .8f;
                foreach (var hit in Physics2D.LinecastAll(m.position + Vector2.up * height, new Vector2(x, m.position.y + height)))
                    if (hit.collider != null && !hit.collider.isTrigger && hit.collider.GetComponent<BambooProbeSurface>() != null)
                        x = m.position.x + direction * Mathf.Min(Mathf.Abs(x - m.position.x), Mathf.Max(0, hit.distance - .01f));
            }
            if (Mathf.Abs(x - m.position.x) < .00001f) return false;
            foreach (var hit in Physics2D.RaycastAll(new Vector2(x, m.home.y + .1f), Vector2.down, .2f))
                if (hit.collider != null && !hit.collider.isTrigger && hit.normal.y > .5f && hit.collider.GetComponent<BambooProbeSurface>() != null)
                { m.position.x = x; return true; }
            return false;
        }
        private static bool HasSight(Vector2 from, Vector2 to)
        {
            foreach (var hit in Physics2D.LinecastAll(from, to))
                if (hit.collider != null && hit.collider.GetComponent<BambooProbeSurface>() != null && !hit.collider.isTrigger) return false;
            return true;
        }
        private void LateUpdate()
        {
            if (!live) return;
            foreach (var m in mobs)
            {
                m.view.transform.position = Vector2.Lerp(m.previous, m.position, Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime));
                m.view.PresentCombat(m, clock, definition.mobLock);
            }
        }
    }
}
