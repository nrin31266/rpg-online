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
        private SpriteRenderer freeze, burn,linhOrnament;
        private Sprite[] skillImpact;
        private float skillImpactAt=-100;
        public bool HasSkillImpact => skillImpact!=null && Time.time-skillImpactAt<skillImpact.Length*.04f;
        private Transform effectRoot;
        private readonly SpriteRenderer[] shots = new SpriteRenderer[7];
        private static int damageStaggerIndex;
        private bool combatDriven;
        public bool CombatDriven
        {
            get => combatDriven;
            set
            {
                combatDriven = value;
                if (!value && gameObject != null) enabled = true;
            }
        }
        public SpriteRenderer Visual => visual;
        private float clock;
        private PreviewMode mode = PreviewMode.Move;
        public BambooProbeMobDefinition Definition => definition;
        public float VisualScale => visualScale;
        public int RangedBodyCount => rangedBodies != null ? rangedBodies.Length : 0;
        public int TargetEffectCount => targetEffects != null ? targetEffects.Length : 0;
        public int CurrentPose { get; private set; }
        private PlayerActorRig actorRig;
        public PlayerActorRig ActorRig => actorRig;
        internal Vector2 ActorTargetCenter { get; set; }

        internal static BambooProbeMobPreview CreateRival(BambooProbeVisual player, BambooProbeCombatDefinition combat, bool bow)
        {
            var root = new GameObject("Đồng môn");
            root.SetActive(false);
            var view = root.AddComponent<BambooProbeMobPreview>();
            view.combatDefinition = combat;
            var appearance = player.Appearances;
            int rivalOutfitIdx = (player.OutfitIndex + 1) % appearance.outfits.Length;
            int rivalHeadIdx = (player.HeadIndex + 1) % appearance.heads.Length;
            var rivalOutfit = appearance.outfits[rivalOutfitIdx];
            var bodyRenderer = new GameObject("BodyAnchor").AddComponent<SpriteRenderer>();
            bodyRenderer.transform.SetParent(root.transform, false);
            bodyRenderer.enabled = false;
            view.visual = bodyRenderer;

            var rig = root.AddComponent<PlayerActorRig>();
            var skillPreview = player.GetComponent<BambooProbeSkillPreview>();
            var spriteMat = player.GetComponentInChildren<SpriteRenderer>()?.sharedMaterial;
            rig.Configure(appearance, skillPreview, spriteMat, rivalOutfitIdx, rivalHeadIdx, bow, armed: true);
            view.actorRig = rig;

            var def = ScriptableObject.CreateInstance<BambooProbeMobDefinition>();
            def.id = bow ? "practice-bow" : "practice-sword";
            def.displayName = bow ? "Hạ Lan" : "Tô Mặc";
            def.statusSize = new Vector2(.9f, 1.4f);
            def.projectile = bow;
            def.poses = new[] { rivalOutfit.poses[0].body, bow ? appearance.bow : appearance.sword };
            def.idle = def.attack = def.move = new[] { 0 };
            view.Bind(def);
            view.CombatDriven = true;
            root.SetActive(true);
            return view;
        }

        public static BambooProbeMobPreview CreateNetworkView(Transform parent, BambooProbeMobDefinition species,
            BambooProbeCombatDefinition combat, Material material)
        {
            var root = new GameObject(species.id);
            root.SetActive(false);
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<BambooProbeMobPreview>();
            view.combatDefinition = combat;
            view.visual = new GameObject("Body").AddComponent<SpriteRenderer>();
            view.visual.transform.SetParent(root.transform, false);
            view.visual.sharedMaterial = material;
            view.visual.sortingOrder = PlayerVisualCore.NetworkMobOrder;
            view.Bind(species);
            view.CombatDriven = true;
            root.SetActive(true);
            return view;
        }

        public void SyncFromDefinition()
        {
            if (definition == null) return;
            rangedBodies = definition.rangedBodies ?? System.Array.Empty<Sprite>();
            targetEffects = definition.targetEffects ?? System.Array.Empty<Sprite>();
            visualScale = definition.visualScale;
        }
        public void Bind(BambooProbeMobDefinition value)
        {
            if(value==null || value.poses.Length==0 || value.idle.Length==0 || value.move.Length==0 || value.attack.Length==0) throw new System.ArgumentException("Incomplete mob definition");
            definition=value;
            SyncFromDefinition();
            ResetPreview();
        }
        public bool FaceLeft { get; set; }
        public PreviewMode Mode
        {
            get => mode;
            set { if (mode == value) return; mode = value; clock = 0; Sample(0); }
        }

        private void OnEnable()
        {
            SyncFromDefinition();
            if(shots[0]!=null)return;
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
            freeze=MakeEffect("NsoFreeze290",270);burn=MakeEffect("NsoBurn1013",275);
            linhOrnament=MakeEffect("LinhBodyAura",245);
            if (visual.sortingOrder == PlayerVisualCore.NetworkMobOrder)
            {
                // A persistent body aura stays with its mob, below both players and transient hits.
                linhOrnament.transform.SetParent(transform, false);
                linhOrnament.sortingOrder = PlayerVisualCore.NetworkMobOrder + 1;
            }
            for (int i = 0; i < shots.Length; i++) shots[i] = MakeEffect("Shot" + i, 240 + i);

        }

        private SpriteRenderer MakeEffect(string label, int order)
        {
            if (effectRoot == null)
            {
                effectRoot=transform.Find("CombatEffects");
                if(effectRoot==null){effectRoot=new GameObject("CombatEffects").transform;effectRoot.SetParent(transform,false);}
                var group=effectRoot.GetComponent<UnityEngine.Rendering.SortingGroup>();
                if(group==null)group=effectRoot.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
                group.sortingOrder = 200; group.sortAtRoot = true;
            }
            var existing=effectRoot.Find(label);
            var go=existing!=null?existing.gameObject:new GameObject(label);go.transform.SetParent(effectRoot,false);
            var r=go.GetComponent<SpriteRenderer>();if(r==null)r=go.AddComponent<SpriteRenderer>(); r.sharedMaterial = visual.sharedMaterial; r.sortingOrder = order;
            return r;
        }

        private void Update()
        {
            if (combatDriven) { enabled = false; return; }
            clock += Time.deltaTime;
            Sample(clock);
        }

        public void ShowDamage(int value, bool crit = false)
        {
            bool isCrit = crit && value > 0;
            int slot = damageStaggerIndex++ % 6;
            float ox = ((slot % 3) - 1) * 0.24f;
            float oy = (slot / 3) * 0.22f;
            Vector3 origin = transform.position + new Vector3(ox, oy, 0f);
            BambooProbeCombatText.SpawnFloating(origin, value, isCrit, false, combatDefinition != null ? combatDefinition.critIcon : null);
        }
        public void ShowSkillImpact(Sprite[] sprites)
        { skillImpact=sprites;skillImpactAt=Time.time; }

        // NSO nameDK state1: q starts at -5, gravity increments it; one small ground bounce, then fall out.
        public static Vector2 DeathOffset(float age, int direction)
        {
            int ticks = Mathf.Clamp(Mathf.FloorToInt(age * 30f + 1e-4f), 0, 33);
            int y = 0, velocity = -5; bool bounced = false;
            for (int i = 0; i < ticks; i++)
            {
                y += ++velocity;
                if (!bounced && y >= 0 && velocity > 0) { y = 0; velocity = -Mathf.Min(4, velocity); bounced = true; }
            }
            return new Vector2(direction * ticks * 1.5f / 32, -y / 32f);
        }

        public void PresentCombat(BambooProbeCombatSession.Mob mob, float now, float duration, bool cuongMach = false)
        {
            var state = mob.state;
            bool attacking = state == BambooProbeCombatSession.MobState.Attack || state == BambooProbeCombatSession.MobState.Recovery;
            float age=now-mob.actionAt;
            float hitAt = mob.ranged ? (mob.rangedHitAt > 0f ? mob.rangedHitAt : mob.stats.rangedHit) : combatDefinition != null ? combatDefinition.mobHit : .3f;
            float releaseAt=mob.ranged?BambooProbeCombatSession.MobRangedRelease(hitAt):hitAt;
            bool windingUp=attacking && age<releaseAt;
            int pose = attacking && !(mob.diving && mob.resolved)
                ? windingUp && definition.projectile && !mob.IsFlying ? definition.move[0] : AttackPoseAt(age,releaseAt,duration)
                : mob.IsFlying ?
                    definition.move[(state==BambooProbeCombatSession.MobState.Patrol?mob.flightTick:(int)((now+mob.animationOffset)*30))%definition.move.Length]
                : state == BambooProbeCombatSession.MobState.Chase || state == BambooProbeCombatSession.MobState.Return || state == BambooProbeCombatSession.MobState.Patrol
                ? definition.move[(int)((now + mob.animationOffset) / definition.sampleSeconds) % definition.move.Length]
                : definition.idle[(int)((now + mob.animationOffset) / definition.idleSeconds) % definition.idle.Length];
            bool dead = state == BambooProbeCombatSession.MobState.Dead;
            if(now<mob.frozenUntil)pose=CurrentPose;
            if (dead || (!mob.IsFlying && !attacking && now - mob.hitAt < .15f)) pose = definition.reaction;
            CurrentPose = pose;
            bool splitImpact=targetEffects.Length>0 && (mob.ranged || !definition.boss);
            visual.sprite = attacking && splitImpact && rangedBodies.Length > pose ? rangedBodies[pose] : definition.poses[pose];
            float face = attacking ? mob.attackFacing : mob.facing;
            float scale=visualScale*(mob.IsLinhBien?1.25f:1);
            var size=definition.statusSize*scale;
            var auraFrames=combatDefinition!=null?combatDefinition.linhOrnament:null;
            linhOrnament.sprite=mob.IsLinhBien && !dead && auraFrames?.Length>0 ? auraFrames[(int)(now/.12f)%auraFrames.Length] : null;
            if(linhOrnament.sprite!=null)
            {
                Vector2 source=linhOrnament.sprite.bounds.size;
                linhOrnament.transform.position=PresentationCenter(mob);
                linhOrnament.transform.localScale=new Vector3(size.x*1.15f/source.x,size.y*1.15f/source.y,1);
            }
            if (splash != null) splash.Sample(now, mob.hitAt, mob.position + Vector2.up * .8f, mob.hitDirection);
            int impactFrame = Mathf.FloorToInt((now - mob.hitAt) / .04f);
            hitImpact.sprite = combatDefinition != null && combatDefinition.swordImpact != null && impactFrame >= 0 && impactFrame < combatDefinition.swordImpact.Length
                ? combatDefinition.swordImpact[impactFrame] : null;
            hitImpact.transform.position = mob.position;
            if(HasSkillImpact)
            {
                int frame=Mathf.Clamp((int)((Time.time-skillImpactAt)/.04f),0,skillImpact.Length-1);
                float fit=Mathf.Clamp(definition.statusSize.y*scale/1.5f,.6f,1.15f);
                hitImpact.sprite=skillImpact[frame];hitImpact.transform.position=mob.position+Vector2.up*(hitImpact.sprite.bounds.size.y*fit/2);
                hitImpact.transform.localScale=Vector3.one*fit;
                hitImpact.flipX=mob.hitDirection<0;
            }
            else {hitImpact.flipX=false;hitImpact.transform.localScale=Vector3.one;}
            Vector2 offset = Vector2.zero;
            if (dead) offset = DeathOffset(now - mob.deathAt, mob.hitDirection);
            if(attacking && !mob.IsFlying && definition.projectile)
            {
                float gather=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(0,releaseAt,age));
                offset.x=-face*.06f*gather;
            }
            visual.enabled = actorRig == null && (!dead || now - mob.deathAt < 1.1f);
            visual.transform.localPosition = offset;
            visual.transform.localScale = new Vector3(face*scale,scale,1);
            visual.color = definition.boss && cuongMach && !dead
                ? Color.Lerp(Color.white, new Color(1f, 0.45f, 0.35f, 1f), 0.55f + 0.35f * Mathf.Sin(now * 9f))
                : Color.white;
            if (actorRig != null) actorRig.PresentMob(mob, now, ActorTargetCenter);
            freeze.sprite=!dead && now<mob.frozenUntil && combatDefinition!=null ? combatDefinition.freeze : null;
            freeze.transform.position=mob.position;freeze.transform.localScale=Vector3.one*FreezeScale(size,combatDefinition!=null?combatDefinition.freeze:null);
            int statusTick=Mathf.FloorToInt(now/.04f)%16;
            burn.sprite=!dead && now<mob.burnUntil && combatDefinition!=null && combatDefinition.burn!=null && combatDefinition.burn.Length==4 ? combatDefinition.burn[statusTick%4] : null;
            burn.transform.position=mob.position+BurnOffset(statusTick,size);burn.transform.localScale=Vector3.one*BurnScale(size);
            effect.sprite = actorRig == null && attacking && splitImpact && mob.effectReleased
                ? targetEffects[AttackPoseAt(age,hitAt,duration)] : null;
            float effectScale=visualScale*(definition.boss?1:.6f);
            effect.transform.position = mob.aim - Vector2.up * .8f + new Vector2(definition.effectOffsetX * face * effectScale, 0);
            effect.transform.localScale = new Vector3(face * effectScale, effectScale, 1);
            foreach (var shot in shots) shot.sprite = null;
            if (actorRig != null) return;
            float flightDuration = Mathf.Max(0.15f, hitAt - releaseAt);
            if (attacking && mob.ranged && mob.flight != null &&
                targetEffects.Length == 0 && combatDefinition != null && age >= releaseAt)
            {
                float step = Mathf.Clamp(flightDuration * 0.055f, 1f / 60f, 0.032f);
                if (age <= hitAt + step * shots.Length)
                {
                    for (int i = 0; i < shots.Length; i++)
                    {
                        float trailAge = age - i * step;
                        if (trailAge < releaseAt) break;
                        if (trailAge >= hitAt) continue;
                        float tailAlpha = 1f - (i / (float)shots.Length) * 0.55f;
                        shots[i].sprite = combatDefinition.projectile[Mathf.Min(3, (i + 1) / 2)];
                        shots[i].transform.position = mob.flight.Sample(Mathf.InverseLerp(releaseAt, hitAt, trailAge), mob.aim);
                        shots[i].transform.localScale = Vector3.one * (5f / 6);
                        shots[i].transform.rotation = Quaternion.identity;
                        shots[i].color = new Color(1f, 1f, 1f, tailAlpha);
                    }
                }
            }
            else if (attacking && mob.ranged && !definition.boss && targetEffects.Length > 0 &&
                combatDefinition?.rangedSpark?.Length > 0 && age >= releaseAt)
            {
                float step = Mathf.Clamp(flightDuration * 0.065f, 1f / 60f, 0.034f);
                if (age <= hitAt + step * combatDefinition.rangedSpark.Length)
                {
                    var muzzle = mob.origin + new Vector2(face * .32f, .8f);
                    for (int i = 0; i < combatDefinition.rangedSpark.Length; i++)
                    {
                        float sampleAge = age - i * step;
                        if (sampleAge < releaseAt) break;
                        if (sampleAge >= hitAt) continue;
                        var shot = shots[i];
                        shot.sprite = combatDefinition.rangedSpark[i];
                        float t = Mathf.InverseLerp(releaseAt, hitAt, sampleAge);
                        float tailAlpha = 0.94f - (i / (float)combatDefinition.rangedSpark.Length) * 0.45f;
                        Vector2 arcPos = Vector2.Lerp(muzzle, mob.aim, t) + Vector2.up * (Mathf.Sin(t * Mathf.PI) * 0.24f);
                        shot.transform.position = arcPos;
                        shot.transform.localScale = Vector3.one * .60f;
                        shot.transform.rotation = Quaternion.identity;
                        shot.color = new Color(1f, 1f, 1f, tailAlpha);
                    }
                }
            }
        }

        private int AttackPoseAt(float age,float contact,float duration)
        {
            // The split-atlas study uses its first four samples for the windup.
            int strike=Mathf.Min(targetEffects.Length>0?4:definition.attack.Length/2,definition.attack.Length-1);
            float sample=age<contact?Mathf.InverseLerp(0,contact,age)*strike:
                Mathf.Lerp(strike,definition.attack.Length,Mathf.InverseLerp(contact,duration,age));
            return definition.attack[Mathf.Min((int)sample,definition.attack.Length-1)];
        }
        public static float BurnScale(Vector2 size) => Mathf.Clamp(size.y * 0.22f / (36f / 96f), 0.55f, 1.05f);

        public static Vector2 BurnOffset(int tick,Vector2 size)
        {
            int corner=(tick%16)/4;
            return corner==0 ? new Vector2(-size.x * 0.18f, size.y * 0.58f)
                 : corner==1 ? new Vector2(size.x * 0.18f, size.y * 0.64f)
                 : corner==2 ? new Vector2(-size.x * 0.16f, size.y * 0.32f)
                             : new Vector2(size.x * 0.16f, size.y * 0.42f);
        }
        public static Vector2 PresentationCenter(BambooProbeCombatSession.Mob mob)=>mob.position+Vector2.up*(mob.view.Definition.statusSize.y*mob.view.Definition.visualScale*(mob.IsLinhBien?1.25f:1)/2);
        public static float FreezeScale(Vector2 size,Sprite sprite)=>sprite==null?1:Mathf.Clamp(Mathf.Min(size.x*.7f/sprite.bounds.size.x,size.y*.5f/sprite.bounds.size.y),.6f,1.6f);

        public void ShowPose(int index)
        {
            if (index < 0 || index >= definition.poses.Length) throw new System.ArgumentOutOfRangeException(nameof(index));
            mode = PreviewMode.Pose;
            CurrentPose = index;
            Sample(clock);
        }

        public void ResetPreview()
        {
            skillImpact=null;skillImpactAt=-100;
            if (effect != null) effect.sprite = null;
            if (hitImpact != null) hitImpact.sprite = null;
            if(freeze!=null)freeze.sprite=null;if(burn!=null)burn.sprite=null;
            if(linhOrnament!=null)linhOrnament.sprite=null;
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
            if (mode == PreviewMode.Idle) CurrentPose = definition.idle[(int)(seconds/definition.idleSeconds) % definition.idle.Length];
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
