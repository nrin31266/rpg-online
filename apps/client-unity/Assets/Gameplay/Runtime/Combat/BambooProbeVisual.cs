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
        [SerializeField] private bool hasWeapon = true;
        [SerializeField] private float deathBlinkScale = 1.22f;
        private BambooProbeMotor motor;
        private float phaseClock;
        private float lastPlayerDamageAt = float.NegativeInfinity;
        private Vector3 playerDamageOrigin;
        private SpriteRenderer[] layers;
        private BambooProbeHitSplash splash;
        private SpriteRenderer incomingImpact;
        private SpriteRenderer reviveRingAura;
        private SpriteRenderer reviveSparkles;
        private SpriteRenderer reviveSparklesAlt;
        private BambooProbeSkillPreview skillPreview;

        public bool UseBow { get => useBow; set => useBow = value; }
        public bool HasWeapon { get => hasWeapon; set => hasWeapon = value; }
        public int OutfitIndex { get => outfitIndex; set => outfitIndex = Mathf.Clamp(value, 0, appearances.outfits.Length - 1); }
        public int HeadIndex { get => headIndex; set => headIndex = Mathf.Clamp(value, 0, appearances.heads.Length - 1); }
        public BambooProbeAppearances Appearances => appearances;
        public string Phase { get; private set; }
        public int CurrentPose { get; private set; }
        public int FacingScale => visualRoot.localScale.x<0?-1:1;

        private PlayerVisualLayers Layers => new PlayerVisualLayers
        {
            figure = visualRoot,
            body = body,
            head = head,
            front = front,
            weapon = weapon,
            actionWeapon = actionWeapon,
            weaponHand = weaponHand
        };

        public bool SetOutfitById(string outfitId)
        {
            if (appearances == null || appearances.outfits == null || appearances.outfits.Length == 0) return false;
            OutfitIndex = PlayerVisualCore.ResolveOutfitIndex(appearances, outfitId);
            return System.Array.Exists(appearances.outfits, o => string.Equals(o.id, outfitId, System.StringComparison.Ordinal));
        }

        public Sprite GetPreviewIdleBody()
        {
            var outfit = appearances.outfits[OutfitIndex];
            var pose = System.Array.Find(outfit.poses, p => p.id == 0) ?? outfit.poses[0];
            return pose.body;
        }

        public Sprite GetPreviewIdleHead() => appearances.heads[HeadIndex].idle;

        public Sprite GetPreviewWeapon(bool showBow) => showBow ? appearances.bow : appearances.sword;

        private void Awake()
        {
            motor = GetComponent<BambooProbeMotor>(); combat = GetComponent<BambooProbeCombatSession>();
            skillPreview = GetComponent<BambooProbeSkillPreview>();
            layers = visualRoot.GetComponentsInChildren<SpriteRenderer>();
            if (combat != null && combat.Definition != null)
            {
                BambooProbeCombatText.CritIcon = combat.Definition.critIcon;
                splash = BambooProbeHitSplash.Create(transform, combat.Definition.hitSplash, body.sharedMaterial);
                var impact=transform.Find("MobContactImpact");
                if (impact!=null) incomingImpact=impact.GetComponent<SpriteRenderer>();
                else
                {
                    incomingImpact=new GameObject("MobContactImpact").AddComponent<SpriteRenderer>();
                    incomingImpact.transform.SetParent(transform,false);
                }
                incomingImpact.sharedMaterial=body.sharedMaterial;
                incomingImpact.sortingOrder=205;
                incomingImpact.transform.localScale=Vector3.one*.75f;

                reviveRingAura = FindOrCreateAuraRenderer("ReviveRingAura", 208);
                reviveSparkles = FindOrCreateAuraRenderer("ReviveSparkles", 209);
                reviveSparklesAlt = FindOrCreateAuraRenderer("ReviveSparklesAlt", 209);
            }
        }

        private SpriteRenderer FindOrCreateAuraRenderer(string childName, int order)
        {
            var existing = transform.Find(childName);
            var sr = existing != null ? existing.GetComponent<SpriteRenderer>() : null;
            if (sr == null)
            {
                var go = existing != null ? existing.gameObject : new GameObject(childName);
                go.transform.SetParent(transform, false);
                sr = go.GetComponent<SpriteRenderer>();
                if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            }
            sr.sharedMaterial = body.sharedMaterial;
            sr.sortingOrder = order;
            sr.sprite = null;
            return sr;
        }

        private void LateUpdate()
        {
            if (splash != null)
            {
                splash.Sample(combat.Clock, combat.PlayerHitAt, combat.PlayerHitPoint, combat.PlayerHitDirection);
                var frames=combat.Definition.swordImpact;
                int tick=Mathf.FloorToInt((combat.Clock-combat.PlayerHitAt)/.05f);
                incomingImpact.sprite=combat.CombatEnabled && frames!=null && tick>=0 && tick<frames.Length?frames[tick]:null;
                if(incomingImpact.sprite!=null)
                    incomingImpact.transform.position=(Vector3)combat.PlayerHitPoint-Vector3.up*.18f-
                        incomingImpact.sprite.bounds.center*incomingImpact.transform.localScale.x;
            }
            if (combat != null && combat.PlayerDamageAt != lastPlayerDamageAt)
            {
                lastPlayerDamageAt = combat.PlayerDamageAt;
                playerDamageOrigin = motor != null ? (Vector3)motor.Position : transform.position;
                if (combat.CombatEnabled && lastPlayerDamageAt >= 0f)
                    BambooProbeCombatText.SpawnFloating(playerDamageOrigin, combat.PlayerDamage, false, true, combat.Definition != null ? combat.Definition.critIcon : null);
            }
            bool dead = combat != null && combat.CombatEnabled && combat.PlayerHP <= 0;
            float hitAge = combat != null && combat.CombatEnabled ? combat.Clock - combat.PlayerHitAt : 100f;
            bool hurtFlash = !dead && hitAge >= 0f && hitAge < 0.11f;
            bool reviveInvuln = !dead && combat != null && combat.CombatEnabled && combat.IsReviveInvulnerable;
            SampleReviveAura(reviveInvuln);
            float deathAge = dead ? combat.Clock - combat.PlayerDeathAt : 0;
            Color tint = hurtFlash
                ? Color.Lerp(new Color(1f, 0.56f, 0.52f, 1f), Color.white, hitAge / 0.11f)
                : reviveInvuln
                    ? Color.Lerp(Color.white, new Color(0.76f, 0.96f, 1f, 1f), 0.35f + 0.25f * Mathf.Sin((combat.Clock - combat.ReviveAt) * 14f))
                    : Color.white;
            foreach (var layer in layers) layer.enabled = true;
            visualRoot.localPosition = Vector3.zero;
            body.transform.localScale = Vector3.one;
            foreach (var layer in layers) layer.color = tint;
            if (skillPreview != null && skillPreview.OverridesPose && !dead) return;
            if (dead)
            {
                bool landed = PlayerVisualCore.ApplyDeathPose(Layers, appearances, deathAge, outfitIndex, headIndex, motor.Facing, deathBlinkScale);
                Phase = landed ? "DeadHold" : "Dead";
                CurrentPose = landed ? -1 : 21;
                return;
            }
            if (combat != null && combat.PlayerActing && !combat.SkillsEnabled)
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
            if (phase == "Idle") { phaseClock = Mathf.Repeat(phaseClock, 1.5f); pose = IdlePoseAt(phaseClock); }
            else if (phase == "Run") { phaseClock %= .4f; pose = 2 + Mathf.Min(4, (int)(phaseClock / .08f)); }
            else pose = phase == "Jump" ? 7 : 12;
            SamplePose(pose);
            if (phase == "Idle" && hitAge >= 0f && hitAge < .12f) SamplePose(21);
            visualRoot.localScale = new Vector3(motor.Facing, 1, 1);
        }

        public void SamplePose(int id)
        {
            if (appearances == null || appearances.outfits == null || appearances.outfits.Length == 0) return;
            var pose = System.Array.Find(appearances.outfits[outfitIndex].poses, p => p.id == id);
            if (pose == null) throw new System.ArgumentOutOfRangeException(nameof(id));
            CurrentPose = id;
            int facing = visualRoot != null && visualRoot.localScale.x < 0 ? -1 : 1;
            PlayerVisualCore.ApplyCharacterPose(Layers, appearances, outfitIndex, headIndex, id,
                useBow, hasWeapon, stowed: id != 21, hand: false, hit: id == 21, facing: facing);
        }

        internal static void ComputeHeadPose(
            string id, Sprite sprite, Vector2 topLeft, bool action, bool hit,
            out Vector3 localPos, out Vector3 localScale, out float rotationZ)
        {
            // Native neck sockets from art/characters/player/head-anchors.json.
            Vector3 center = Position(topLeft, sprite);
            Vector2 socket;
            float scale, tilt, lift;
            if (id == "h04")
            {
                socket = hit ? new Vector2(48, 71) : new Vector2(action ? 52 : 48, 69);
                scale = hit ? 1.02f : action ? 1.07f : 1.03f;
                tilt = -4;
                lift = hit ? 3 : 0;
            }
            else if (id == "h01")
            {
                socket = hit ? new Vector2(40, 65) : new Vector2(action ? 41 : 40, 67);
                scale = hit ? 1 : action ? 1.16f : 1.17f;
                tilt = -3;
                lift = hit ? 1 : 0;
            }
            else
            {
                localPos = center + Vector3.up * (hit ? 2f / 96f : 0f);
                localScale = Vector3.one;
                rotationZ = 0f;
                return;
            }
            Vector3 neckToPivot = new Vector3(sprite.pivot.x - socket.x, socket.y - sprite.rect.height + sprite.pivot.y) / 96f;
            Quaternion rotation = Quaternion.Euler(0, 0, tilt);
            localPos = center - neckToPivot + rotation * (neckToPivot * scale) + Vector3.up * (lift / 96f);
            localScale = new Vector3(scale, scale, 1);
            rotationZ = tilt;
        }

        public struct PreviewLayer
        {
            public Sprite sprite;
            public Vector2 localUnits;
            public Vector3 localScale;
            public float rotationZ;
        }

        internal static int IdlePoseAt(float time) => Mathf.Repeat(time, 1.5f) < 0.5f ? 0 : 1;

        public void GetIdlePreviewLayout(
            bool bowWeapon,
            out PreviewLayer bodyLayer,
            out PreviewLayer headLayer,
            out PreviewLayer weaponLayer,
            out PreviewLayer frontLayer,
            int idlePose = 0)
        {
            GetIdlePreviewLayout(outfitIndex, headIndex, bowWeapon, hasWeapon,
                out bodyLayer, out headLayer, out weaponLayer, out frontLayer, idlePose);
        }

        public void GetIdlePreviewLayout(
            int previewOutfitIndex,
            int previewHeadIndex,
            bool bowWeapon,
            bool armed,
            out PreviewLayer bodyLayer,
            out PreviewLayer headLayer,
            out PreviewLayer weaponLayer,
            out PreviewLayer frontLayer,
            int idlePose = 0)
        {
            int oIdx = Mathf.Clamp(previewOutfitIndex, 0, appearances.outfits.Length - 1);
            int hIdx = Mathf.Clamp(previewHeadIndex, 0, appearances.heads.Length - 1);
            var outfit = appearances.outfits[oIdx];
            var pose = System.Array.Find(outfit.poses, p => p.id == idlePose) ?? outfit.poses[0];
            var selectedHead = appearances.heads[hIdx];
            Sprite hSprite = pose.actionHead ? selectedHead.action : selectedHead.idle;
            Sprite wSprite = armed ? (bowWeapon ? appearances.bow : appearances.sword) : null;

            bodyLayer = new PreviewLayer
            {
                sprite = pose.body,
                localUnits = pose.body != null ? (Vector2)Position(Vector2.zero, pose.body) : Vector2.zero,
                localScale = Vector3.one,
                rotationZ = 0f
            };
            frontLayer = new PreviewLayer
            {
                sprite = pose.front,
                localUnits = pose.front != null ? (Vector2)Position(Vector2.zero, pose.front) : Vector2.zero,
                localScale = Vector3.one,
                rotationZ = 0f
            };
            if (hSprite != null)
            {
                ComputeHeadPose(selectedHead.id, hSprite, pose.headTopLeft[Mathf.Clamp(hIdx, 0, pose.headTopLeft.Length - 1)], pose.actionHead, false,
                    out var hPos, out var hScale, out float hRot);
                headLayer = new PreviewLayer { sprite = hSprite, localUnits = hPos, localScale = hScale, rotationZ = hRot };
            }
            else
            {
                headLayer = new PreviewLayer { localScale = Vector3.one };
            }
            weaponLayer = new PreviewLayer
            {
                sprite = wSprite,
                localUnits = wSprite != null ? (Vector2)Position(bowWeapon ? pose.bowTopLeft : pose.swordTopLeft, wSprite) : Vector2.zero,
                localScale = Vector3.one,
                rotationZ = 0f
            };
        }

        public void SampleAttack(int frame, bool air, int facing)
        {
            var outfit = appearances.outfits[outfitIndex];
            var samples = air ? outfit.airAttack : outfit.groundAttack;
            if (frame < 0 || frame >= samples.Length) throw new System.ArgumentOutOfRangeException(nameof(frame));
            var sample = samples[frame];
            CurrentPose = sample.pose;
            PlayerVisualCore.ApplyCharacterPose(Layers, appearances, outfitIndex, headIndex, sample.pose,
                useBow, hasWeapon, stowed: false, hand: sample.hand, hit: false, facing: facing,
                actionWeaponSprite: sample.weapon, actionWeaponTopLeft: sample.topLeft);
        }

        public SpriteRenderer CreatePreviewLayer(string label)
        {
            var existing=visualRoot.Find(label);
            var go=existing!=null?existing.gameObject:new GameObject(label);go.transform.SetParent(visualRoot,false);
            var renderer=go.GetComponent<SpriteRenderer>();if(renderer==null)renderer=go.AddComponent<SpriteRenderer>(); renderer.sharedMaterial = body.sharedMaterial;
            return renderer;
        }

        public void SampleSkillPose(int poseId, bool hand, int facing, bool stowed = false)
        {
            CurrentPose = poseId;
            PlayerVisualCore.ApplyCharacterPose(Layers, appearances, outfitIndex, headIndex, poseId,
                useBow: true, hasWeapon: hasWeapon, stowed: stowed, hand: hand, hit: false, facing: facing);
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

        private void SampleReviveAura(bool active)
        {
            if (reviveRingAura != null)
                reviveRingAura.sprite = null;

            if (reviveSparkles == null) return;
            var def = combat != null ? combat.Definition : null;
            if (!active || def == null)
            {
                reviveSparkles.sprite = null;
                if (reviveSparklesAlt != null) reviveSparklesAlt.sprite = null;
                return;
            }

            float elapsed = Mathf.Max(0f, combat.Clock - combat.ReviveAt);
            float fade = Mathf.Clamp01(combat.ReviveInvulnerableRemaining / 0.3f);

            var sparks = def.reviveSparkles;
            if (sparks != null && sparks.Length > 0)
            {
                int sparkIdx = Mathf.FloorToInt(elapsed * 9f) % sparks.Length;
                float cycleA = (elapsed * 1.4f) % 1f;
                reviveSparkles.sprite = sparks[sparkIdx];
                reviveSparkles.transform.localPosition = new Vector3(-0.24f + Mathf.Sin(elapsed * 4.5f) * 0.06f, 0.35f + cycleA * 0.72f, 0f);
                reviveSparkles.transform.localScale = Vector3.one * (0.95f + 0.15f * Mathf.Sin(elapsed * 8f));
                reviveSparkles.color = new Color(1f, 1f, 1f, fade * (0.65f + 0.35f * Mathf.Sin(cycleA * Mathf.PI)));

                if (reviveSparklesAlt != null)
                {
                    int altIdx = (sparkIdx + sparks.Length / 2) % sparks.Length;
                    float cycleB = (elapsed * 1.4f + 0.5f) % 1f;
                    reviveSparklesAlt.sprite = sparks[altIdx];
                    reviveSparklesAlt.transform.localPosition = new Vector3(0.24f + Mathf.Cos(elapsed * 4.2f) * 0.06f, 0.42f + cycleB * 0.72f, 0f);
                    reviveSparklesAlt.transform.localScale = Vector3.one * (0.88f + 0.15f * Mathf.Cos(elapsed * 8f));
                    reviveSparklesAlt.color = new Color(1f, 1f, 1f, fade * (0.65f + 0.35f * Mathf.Sin(cycleB * Mathf.PI)));
                }
            }
            else
            {
                reviveSparkles.sprite = null;
                if (reviveSparklesAlt != null) reviveSparklesAlt.sprite = null;
            }
        }
    }
}
