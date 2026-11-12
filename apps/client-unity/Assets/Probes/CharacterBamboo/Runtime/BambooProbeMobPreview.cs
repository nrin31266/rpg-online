using UnityEngine;

namespace HuyenLo.Probes
{
    // Presentation only: neither preview sampling nor combat effects submit damage.
    public sealed class BambooProbeMobPreview : MonoBehaviour
    {
        public enum PreviewMode { Idle, Move, Attack, Reaction, Pose }
        [SerializeField] private BambooProbeMobDefinition definition;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Sprite[] rangedBodies, targetEffects;
        [SerializeField] private BambooProbeCombatDefinition combatDefinition;
        [SerializeField, Range(.25f, 1.5f)] private float visualScale = 1;
        private BambooProbeHitSplash splash;
        private SpriteRenderer effect, hitImpact;
        private Transform effectRoot;
        private readonly SpriteRenderer[] shots = new SpriteRenderer[7];
        private Vector2 shotStart, shotEnd;
        private float shotAt = -100, shotDuration = .36f, damageAt = -100;
        // shortcut: 24 samples cover flights through 0.48s; resize with a longer ranged profile.
        private readonly Vector2[] trailPositions = new Vector2[24];
        private int lastTrailTick = -1;
        private int damage;
        private bool critical;
        public bool CombatDriven { get; set; }
        public SpriteRenderer Visual => visual;
        private float clock;
        private PreviewMode mode = PreviewMode.Move;
        public BambooProbeMobDefinition Definition => definition;
        public int CurrentPose { get; private set; }
        public bool FaceLeft { get; set; }
        public PreviewMode Mode
        {
            get => mode;
            set { if (mode == value) return; mode = value; clock = 0; Sample(0); }
        }

        private void Awake()
        {
            if (definition == null || visual == null || definition.poses.Length == 0 || definition.sampleSeconds <= 0)
            {
                Debug.LogError("Missing mob preview definition/sprites: " + name, this);
                enabled = false;
                return;
            }
            Sample(0);
            if (combatDefinition != null) splash = BambooProbeHitSplash.Create(transform, combatDefinition.hitSplash, visual.sharedMaterial);
            effect = MakeEffect("TargetEffect", 250);
            hitImpact = MakeEffect("SwordHitImpact", 260);
            for (int i = 0; i < shots.Length; i++) shots[i] = MakeEffect("Shot" + i, 240 + i);
        }

        private SpriteRenderer MakeEffect(string label, int order)
        {
            if (effectRoot == null)
            {
                effectRoot = new GameObject("CombatEffects").transform; effectRoot.SetParent(transform, false);
                var group = effectRoot.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
                group.sortingOrder = 200; group.sortAtRoot = true;
            }
            var go = new GameObject(label); go.transform.SetParent(effectRoot, false);
            var r = go.AddComponent<SpriteRenderer>(); r.sharedMaterial = visual.sharedMaterial; r.sortingOrder = order;
            return r;
        }

        private void Update()
        {
            if (CombatDriven) return;
            clock += Time.deltaTime;
            Sample(clock);
        }

        public void ShowDamage(int value, bool crit = false) { damage = value; critical = crit && value > 0; damageAt = Time.time; }

        public void ReleaseEffect(bool ranged, Vector2 target, float now = 0, float hitDelay = .3f)
        {
            if (!ranged || combatDefinition == null) return;
            shotAt = now + .04f; shotDuration = Mathf.Max(.04f, hitDelay - .04f); lastTrailTick = -1;
            shotStart = (Vector2)transform.position + new Vector2(Mathf.Sign(visual.transform.localScale.x) * 65f / 96, 57f / 96);
            shotEnd = target;
        }

        public static Vector2 ShotPoint(Vector2 start, Vector2 end, float progress)
        {
            float t = Mathf.Clamp01(progress);
            return Vector2.Lerp(start, end, t * t) + Vector2.up * (.35f * Mathf.Sin(t * Mathf.PI));
        }

        // NSO nameDK state1: q starts at -5, gravity increments it; one small ground bounce, then fall out.
        public static Vector2 DeathOffset(float age, int direction)
        {
            int ticks = Mathf.Clamp(Mathf.FloorToInt(age * 30), 0, 33);
            int y = 0, velocity = -5; bool bounced = false;
            for (int i = 0; i < ticks; i++)
            {
                y += ++velocity;
                if (!bounced && y >= 0 && velocity > 0) { y = 0; velocity = -Mathf.Min(4, velocity); bounced = true; }
            }
            return new Vector2(direction * ticks * 1.5f / 32, -y / 32f);
        }

        public void PresentCombat(BambooProbeCombatSession.Mob mob, float now, float duration)
        {
            var state = mob.state;
            bool attacking = state == BambooProbeCombatSession.MobState.Attack || state == BambooProbeCombatSession.MobState.Recovery;
            int tick = Mathf.Max(0, (int)((now - mob.actionAt) / duration * definition.attack.Length));
            int pose = attacking ? definition.attack[Mathf.Min(tick, definition.attack.Length - 1)]
                : state == BambooProbeCombatSession.MobState.Chase || state == BambooProbeCombatSession.MobState.Return || state == BambooProbeCombatSession.MobState.Patrol
                ? definition.move[(int)((now + mob.animationOffset) / definition.sampleSeconds) % definition.move.Length]
                : definition.idle[(int)((now + mob.animationOffset) / definition.sampleSeconds) % definition.idle.Length];
            bool dead = state == BambooProbeCombatSession.MobState.Dead;
            if (dead || (!attacking && now - mob.hitAt < .15f)) pose = definition.reaction;
            CurrentPose = pose;
            visual.sprite = attacking && mob.ranged && rangedBodies.Length > pose ? rangedBodies[pose] : definition.poses[pose];
            float face = attacking ? mob.attackFacing : mob.facing;
            visual.transform.localScale = new Vector3(face * visualScale, visualScale, 1);
            if (splash != null) splash.Sample(now, mob.hitAt, mob.position + Vector2.up * .8f, mob.hitDirection);
            int impactFrame = Mathf.FloorToInt((now - mob.hitAt) / .04f);
            hitImpact.sprite = combatDefinition != null && combatDefinition.swordImpact != null && impactFrame >= 0 && impactFrame < combatDefinition.swordImpact.Length
                ? combatDefinition.swordImpact[impactFrame] : null;
            hitImpact.transform.position = mob.position;
            Vector2 offset = Vector2.zero;
            if (dead) offset = DeathOffset(now - mob.deathAt, mob.hitDirection);
            visual.enabled = !dead || now - mob.deathAt < 1.1f;
            visual.transform.localPosition = offset;
            visual.color = Color.white;
            effect.sprite = attacking && mob.ranged && targetEffects.Length > pose && mob.effectReleased ? targetEffects[pose] : null;
            effect.transform.position = mob.aim - Vector2.up * .8f + new Vector2(-144f / 96 * face, 0);
            effect.transform.localScale = new Vector3(face, 1, 1);
            float age = now - shotAt;
            for (int i = 0; i < shots.Length; i++) shots[i].sprite = null;
            if (!dead && attacking && mob.ranged && !mob.resolved) shotEnd = mob.aim;
            if (!dead && state != BambooProbeCombatSession.MobState.Return && targetEffects.Length == 0 && combatDefinition != null && age >= 0 && age < shotDuration)
            {
                int tickNow = Mathf.Min(trailPositions.Length - 1, Mathf.FloorToInt(age / .02f));
                for (int tickIndex = lastTrailTick + 1; tickIndex <= tickNow; tickIndex++)
                    trailPositions[tickIndex] = ShotPoint(shotStart, shotEnd, tickIndex * .02f / shotDuration);
                lastTrailTick = tickNow;
                for (int i = 0; i < shots.Length; i++)
                {
                    int born = tickNow - i;
                    if (born < 0) continue;
                    var p = i == 0 ? ShotPoint(shotStart, shotEnd, age / shotDuration) : trailPositions[born];
                    shots[i].sprite = combatDefinition.projectile[Mathf.Min(3, (i + 1) / 2)];
                    shots[i].transform.position = p;
                    shots[i].transform.localScale = Vector3.one * (5f / 6);
                    shots[i].transform.rotation = Quaternion.identity;
                }
            }
        }

        private void OnGUI()
        {
            if (!CombatDriven || Time.time - damageAt > .8f || Camera.main == null) return;
            BambooProbeCombatText.Draw(transform.position, Time.time - damageAt, damage, critical, false);
        }

        public void ShowPose(int index)
        {
            if (index < 0 || index >= definition.poses.Length) throw new System.ArgumentOutOfRangeException(nameof(index));
            mode = PreviewMode.Pose;
            CurrentPose = index;
            Sample(clock);
        }

        public void ResetPreview()
        {
            shotAt = -100;
            damageAt = -100; lastTrailTick = -1;
            if (effect != null) effect.sprite = null;
            if (hitImpact != null) hitImpact.sprite = null;
            foreach (var shot in shots) if (shot != null) shot.sprite = null;
            visual.enabled = true;
            visual.color = Color.white;
            if (splash != null) splash.Clear();
            clock = 0;
            mode = PreviewMode.Move;
            FaceLeft = false;
            Sample(0);
        }

        public void Sample(float seconds)
        {
            if (seconds < 0 || float.IsNaN(seconds) || float.IsInfinity(seconds)) throw new System.ArgumentOutOfRangeException(nameof(seconds));
            int tick = (int)(seconds / definition.sampleSeconds);
            if (mode == PreviewMode.Idle) CurrentPose = definition.idle[tick % definition.idle.Length];
            else if (mode == PreviewMode.Move) CurrentPose = definition.move[tick % definition.move.Length];
            else if (mode == PreviewMode.Attack)
            {
                int phase = tick % (definition.attack.Length + 12);
                CurrentPose = phase >= 2 && phase < definition.attack.Length + 2
                    ? definition.attack[phase - 2] : definition.idle[tick % definition.idle.Length];
            }
            else if (mode == PreviewMode.Reaction) CurrentPose = definition.reaction;
            visual.sprite = definition.poses[CurrentPose];
            float x = mode == PreviewMode.Move ? Mathf.PingPong(seconds + 1, 2) - 1 : 0;
            visual.transform.localPosition = new Vector3(FaceLeft ? -x : x, 0, 0);
            bool left = mode == PreviewMode.Move && (seconds + 1) % 4 >= 2;
            visual.transform.localScale = new Vector3((left ^ FaceLeft ? -1 : 1) * visualScale, visualScale, 1);
        }
    }
}
