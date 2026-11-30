using UnityEngine;

namespace HuyenLo.Probes
{
    [RequireComponent(typeof(BambooProbeMotor))]
    public sealed class BambooProbeVisual : MonoBehaviour
    {
        [SerializeField] private Transform visualRoot;
        [SerializeField] private BambooProbeAppearances appearances;
        [SerializeField] private SpriteRenderer body, head, front, weapon;
        [SerializeField] private SpriteRenderer actionWeapon, weaponHand;
        private BambooProbeCombatSession combat;
        [SerializeField] private int outfitIndex, headIndex;
        [SerializeField] private bool useBow;
        private BambooProbeMotor motor;
        private float phaseClock;
        private SpriteRenderer[] layers;
        private BambooProbeHitSplash splash;
        private BambooProbeSkillPreview skillPreview;

        public bool UseBow { get => useBow; set => useBow = value; }
        public int OutfitIndex { get => outfitIndex; set => outfitIndex = Mathf.Clamp(value, 0, appearances.outfits.Length - 1); }
        public int HeadIndex { get => headIndex; set => headIndex = Mathf.Clamp(value, 0, appearances.heads.Length - 1); }
        public BambooProbeAppearances Appearances => appearances;
        public string Phase { get; private set; }
        public int CurrentPose { get; private set; }
        public int FacingScale => visualRoot.localScale.x<0?-1:1;

        private void OnGUI()
        {
            if (combat != null && combat.CombatEnabled)
                BambooProbeCombatText.Draw(motor.Position, combat.Clock - combat.PlayerDamageAt, combat.PlayerDamage, false, true);
        }

        private void Awake()
        {
            motor = GetComponent<BambooProbeMotor>(); combat = GetComponent<BambooProbeCombatSession>();
            skillPreview = GetComponent<BambooProbeSkillPreview>();
            layers = visualRoot.GetComponentsInChildren<SpriteRenderer>();
            if (combat != null && combat.Definition != null)
            {
                splash = BambooProbeHitSplash.Create(transform, combat.Definition.hitSplash, body.sharedMaterial);
            }
        }

        private void LateUpdate()
        {
            if (splash != null) splash.Sample(combat.Clock, combat.PlayerHitAt, combat.PlayerCenter, combat.PlayerHitDirection);
            bool dead = combat != null && combat.CombatEnabled && combat.PlayerHP <= 0;
            float deathAge = dead ? combat.Clock - combat.PlayerDeathAt : 0;
            foreach (var layer in layers) layer.enabled = true;
            visualRoot.localPosition = Vector3.zero;
            foreach (var layer in layers) layer.color = Color.white;
            if (skillPreview != null && skillPreview.OverridesPose && !dead) return;
            if (dead)
            {
                float lift = DeathLift(deathAge);
                bool landed = deathAge >= 7f / 30 && lift == 0;
                Phase = landed ? "DeadHold" : "Dead"; SamplePose(21);
                visualRoot.localPosition = Vector3.up * lift;
                if (landed)
                    foreach (var layer in layers) layer.color = new Color(1, 1, 1, .65f + .1f * Mathf.Sin((deathAge - .5f) * Mathf.PI * 4));
                visualRoot.localScale = new Vector3(motor.Facing, 1, 1);
                return;
            }
            if (combat != null && combat.PlayerActing)
            {
                Phase = "Attack";
                int frame = combat.ActionAge < .04f ? 0 : combat.ActionAge < .10f ? 1 : combat.ActionAge < .16f ? 2 : combat.ActionAge < .22f ? 3 : combat.ActionAge < .27f ? 4 : 5;
                SampleAttack(frame, combat.ActionAir, combat.ActionFacing);
                return;
            }
            string phase = motor.Grounded ? (Mathf.Abs(motor.Velocity.x) > .05f ? "Run" : "Idle")
                : motor.Velocity.y > .1f ? "Jump" : "Fall";
            phaseClock = phase == Phase ? phaseClock + Time.deltaTime : 0;
            Phase = phase;
            int pose;
            if (phase == "Idle") { phaseClock %= 1.5f; pose = phaseClock < .5f ? 0 : 1; }
            else if (phase == "Run") { phaseClock %= .4f; pose = 2 + Mathf.Min(4, (int)(phaseClock / .08f)); }
            else pose = phase == "Jump" ? 7 : 12;
            SamplePose(pose);
            if (combat != null && combat.CombatEnabled && combat.Clock - combat.PlayerHitAt < .15f) SamplePose(21);
            visualRoot.localScale = new Vector3(motor.Facing, 1, 1);
        }

        public void SamplePose(int id)
        {
            var pose = System.Array.Find(appearances.outfits[outfitIndex].poses, p => p.id == id);
            if (pose == null) throw new System.ArgumentOutOfRangeException(nameof(id));
            if (actionWeapon != null) actionWeapon.sprite = null;
            if (weaponHand != null) weaponHand.sprite = null;
            CurrentPose = id;
            body.sprite = pose.body;
            body.transform.localPosition = Position(Vector2.zero, body.sprite);
            front.sprite = pose.front;
            if (front.sprite != null) front.transform.localPosition = Position(Vector2.zero, front.sprite);
            var selectedHead = appearances.heads[headIndex];
            head.sprite = id == 21 && selectedHead.hit != null ? selectedHead.hit : pose.actionHead ? selectedHead.action : selectedHead.idle;
            head.transform.localPosition = Position(pose.headTopLeft[headIndex], head.sprite);
            weapon.sprite = id == 21 ? null : useBow ? appearances.bow : appearances.sword;
            if (weapon.sprite != null) weapon.transform.localPosition = Position(useBow ? pose.bowTopLeft : pose.swordTopLeft, weapon.sprite);
        }

        public void SampleAttack(int frame, bool air, int facing)
        {
            var outfit = appearances.outfits[outfitIndex];
            var samples = air ? outfit.airAttack : outfit.groundAttack;
            if (frame < 0 || frame >= samples.Length) throw new System.ArgumentOutOfRangeException(nameof(frame));
            var sample = samples[frame];
            SamplePose(sample.pose);
            var pose = System.Array.Find(outfit.poses, p => p.id == sample.pose);
            weapon.sprite = null;
            actionWeapon.sprite = sample.weapon;
            if (sample.weapon != null) actionWeapon.transform.localPosition = Position(sample.topLeft, sample.weapon);
            weaponHand.sprite = sample.hand ? pose.hand : null;
            if (weaponHand.sprite != null) weaponHand.transform.localPosition = Position(Vector2.zero, weaponHand.sprite);
            visualRoot.localScale = new Vector3(facing, 1, 1);
        }

        public SpriteRenderer CreatePreviewLayer(string label)
        {
            var go = new GameObject(label); go.transform.SetParent(visualRoot, false);
            var renderer = go.AddComponent<SpriteRenderer>(); renderer.sharedMaterial = body.sharedMaterial;
            return renderer;
        }

        public void SampleSkillPose(int poseId, bool hand, int facing)
        {
            SamplePose(poseId);
            weapon.sprite = null;
            var pose = System.Array.Find(appearances.outfits[outfitIndex].poses, p => p.id == poseId);
            weaponHand.sprite = hand ? pose.hand : null;
            if (weaponHand.sprite != null) weaponHand.transform.localPosition = Position(Vector2.zero, weaponHand.sprite);
            visualRoot.localScale = new Vector3(facing, 1, 1);
        }

        public static Vector3 Position(Vector2 xy, Sprite sprite)
            => new Vector3((xy.x + sprite.pivot.x - 96) / 96, (164 - xy.y - sprite.rect.height + sprite.pivot.y) / 96, 0);

        // NSO state5: seven upward ticks, then integer quarter-distance settling to the death anchor.
        public static float DeathLift(float age)
        {
            int y = 0;
            for (int tick = 1; tick <= Mathf.Min(30, Mathf.FloorToInt(age * 30)); tick++)
            {
                y += tick <= 7 ? tick - 10 : -y / 4;
                if (tick > 7 && Mathf.Abs(y) < 10) return 0;
            }
            return -y / 32f;
        }
    }
}
