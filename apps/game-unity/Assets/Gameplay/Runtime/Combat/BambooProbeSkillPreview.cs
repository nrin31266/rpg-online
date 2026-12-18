using System;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

namespace HuyenLo.Probes
{
    // Visual rehearsal clock only; never calls combat resolution or changes stats/status.
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(BambooProbeVisual), typeof(BambooProbeMotor))]
    public sealed class BambooProbeSkillPreview : MonoBehaviour
    {
        [Serializable] public sealed class Draw { public int sprite, x, y, order; public bool world; public string role; }
        [Serializable] public sealed class Outfit { public string id; public Draw[] draws; public bool hand; }
        [Serializable] public sealed class Frame { public int pose; public bool hasPose; public Draw[] draws; public Outfit[] outfits; }
        [Serializable] public sealed class Profile { public int paint; public string label, iconFile; public bool bow; public float cooldown; public Frame[] stand, fly; }
        [Serializable] public sealed class Fragment { public int[] rect; public string name; }
        [Serializable] public sealed class Catalog { public float sampleSeconds; public Profile[] profiles; public Fragment[] sprites; }
        [SerializeField] private TextAsset catalogSource;
        [SerializeField] private Texture2D fragmentAtlas;
        [SerializeField] private Texture2D[] icons;
        [SerializeField] private bool hideLegacyBar;
        public bool HideLegacyBar { get => hideLegacyBar; set => hideLegacyBar = value; }
        private Sprite[] fragments;
        private Catalog catalog;
        private BambooProbeVisual visual;
        private BambooProbeMotor motor;
        private BambooProbeCombatSession combat;
        private SpriteRenderer[] layers;
        private SortingGroup[] layerGroups;
        private Sprite[][] impactClips;
        private readonly SpriteRenderer[] arrows=new SpriteRenderer[3];
        private readonly BambooProbeCombatSession.Mob[] arrowTargets=new BambooProbeCombatSession.Mob[3];
        private readonly int[] arrowLives=new int[3];
        private BambooProbeNsoChain chain;
        private readonly Vector2[] landedPositions=new Vector2[5];
        private readonly int[] landedIds=new int[5];
        private int arrowCount,landedCount,combatSkill;
        private Sprite arrowSprite;
        private bool bodyReleased;
        private bool airFallback,swordAirFallback,airborne,airEffectReleased;
        private Vector2 airEffectOrigin;
        private Vector2 projectileOrigin;
        public Vector2 ProjectileOrigin=>projectileOrigin+(airborne?airEffectOrigin-castOrigin:Vector2.zero);
        private Frame[] frames;
        private Profile active;
        private float started;
        private int facing, selected;
        private bool playing;
        private bool combatPlayback;
        private float combatHit, combatLock;
        private int lastPose,lastBowPose,contactFrame,releaseFrame;
        private readonly float[] readyAt = new float[7];
        private Vector2 castOrigin;
        private string feedback = "R: phát thử hình • không gây sát thương";
        public bool IsPlaying => playing;
        public bool IsCombatVisual => playing && combatPlayback;
        public bool OverridesPose => playing && frames != null && (combatPlayback ? !bodyReleased && Time.time-started<PoseEndAt : frames[Mathf.Min(frames.Length-1, Mathf.FloorToInt((Time.time-started)/catalog.sampleSeconds))].hasPose);
        public int Selected => selected;
        public int FrameIndex { get; private set; }
        public Catalog Data => catalog;
        public float RemainingCooldown(int index) => Mathf.Max(0,readyAt[index]-Time.time);

        private static readonly Dictionary<(TextAsset source, Texture2D atlas), (Catalog catalog, Sprite[] fragments)> SharedAssets = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSharedCache() => SharedAssets.Clear();

        internal static bool TryGetSharedAssets(TextAsset source, Texture2D atlas, out Catalog sharedCatalog, out Sprite[] sharedFragments)
        {
            sharedCatalog = null;
            sharedFragments = null;
            if (source == null || atlas == null) return false;
            var key = (source, atlas);
            if (SharedAssets.TryGetValue(key, out var cached) &&
                cached.catalog != null && cached.fragments != null &&
                (cached.fragments.Length == 0 || cached.fragments[0] != null))
            {
                sharedCatalog = cached.catalog;
                sharedFragments = cached.fragments;
                return true;
            }
            var parsed = JsonUtility.FromJson<Catalog>(source.text);
            if (parsed?.profiles == null || parsed.profiles.Length != 7 || parsed.sampleSeconds <= 0)
                return false;
            var frags = new Sprite[parsed.sprites.Length];
            for (int i = 0; i < frags.Length; i++)
            {
                var r = parsed.sprites[i].rect;
                frags[i] = Sprite.Create(atlas, new Rect(r[0], atlas.height - r[1] - r[3], r[2], r[3]), new Vector2(.5f, .5f), 96, 0, SpriteMeshType.FullRect);
                frags[i].name = parsed.sprites[i].name;
            }
            SharedAssets[key] = (parsed, frags);
            sharedCatalog = parsed;
            sharedFragments = frags;
            return true;
        }

        internal bool TryGetSkillSources(out TextAsset source, out Texture2D atlas, out Material spriteMaterial)
        {
            source = catalogSource;
            atlas = fragmentAtlas;
            spriteMaterial = layers != null && layers.Length > 0 && layers[0] != null ? layers[0].sharedMaterial : null;
            return source != null && atlas != null;
        }

        // The online visual source can stay disabled, so the hit bank cannot depend on OnEnable.
        public Sprite[] ImpactClip(int skill)
        {
            if ((uint)skill >= 7) return null;
            if (impactClips == null)
            {
                if (!TryGetSharedAssets(catalogSource, fragmentAtlas, out catalog, out fragments)) return null;
                BuildImpacts();
            }
            return impactClips[skill];
        }

        private void BuildImpacts()
        {
            impactClips=new Sprite[7][];
            for(int profile=0;profile<7;profile++)
            {
                var sprites=new List<Sprite>();
                // Tam Tinh's crystal/burst channel belongs to the victim in this game, not the bow muzzle.
                if(profile==5)foreach(var f in catalog.profiles[profile].stand)foreach(var draw in f.draws)
                    if(draw.role=="source-vfx-2" && (sprites.Count==0 || sprites[sprites.Count-1]!=fragments[draw.sprite]))sprites.Add(fragments[draw.sprite]);
                foreach(var f in catalog.profiles[profile].stand)foreach(var draw in f.draws)if(draw.role=="target-impact")
                sprites.Add(fragments[draw.sprite]);
                impactClips[profile]=sprites.ToArray();
            }
        }

        private void OnEnable()
        {
            useGUILayout = !hideLegacyBar;
            if(impactClips!=null && arrows[0]!=null)return;
            visual = GetComponent<BambooProbeVisual>(); motor = GetComponent<BambooProbeMotor>();
            combat = GetComponent<BambooProbeCombatSession>();
            if (!TryGetSharedAssets(catalogSource, fragmentAtlas, out catalog, out fragments) || icons == null || icons.Length != 7)
            { Debug.LogError("Missing or invalid skill preview catalog", this); enabled = false; return; }
            int count = 0;
            foreach (var p in catalog.profiles)
                foreach (var sequence in new[]{p.stand,p.fly}) foreach (var f in sequence) foreach (var o in f.outfits) count = Mathf.Max(count, f.draws.Length + o.draws.Length);
            layers = new SpriteRenderer[count];
            layerGroups=new SortingGroup[count];
            for (int i=0;i<count;i++) {layers[i] = visual.CreatePreviewLayer("SkillPreview" + i);layerGroups[i]=layers[i].GetComponent<SortingGroup>();if(layerGroups[i]==null)layerGroups[i]=layers[i].gameObject.AddComponent<SortingGroup>();layerGroups[i].sortAtRoot=true;layerGroups[i].enabled=false;}
            BuildImpacts();
            for(int i=0;i<3;i++){var existing=transform.Find("CombatArrow"+i);arrows[i]=existing!=null?existing.GetComponent<SpriteRenderer>():new GameObject("CombatArrow"+i).AddComponent<SpriteRenderer>();arrows[i].transform.SetParent(transform,false);arrows[i].sharedMaterial=layers[0].sharedMaterial;arrows[i].sortingOrder=200;}
            chain=BambooProbeNsoChain.Create(transform,layers[0].sharedMaterial);
            Stop();
        }

        public void Select(int index)
        {
            if (catalog == null || index < 0 || index >= catalog.profiles.Length) throw new ArgumentOutOfRangeException(nameof(index));
            selected = index; // Active profile remains snapshotted until this rehearsal ends.
        }

        public bool PlaySelected()
        {
            if (!enabled || catalog == null || (combat != null && combat.CombatEnabled && (combat.PlayerHP <= 0 || combat.PlayerActing))) return false;
            if (RemainingCooldown(selected)>0) { feedback="Đang hồi chiêu thử hình"; return false; }
            var next = catalog.profiles[selected];
            if (!motor.Grounded && next.fly.Length == 0)
            { feedback = "Mẫu này chưa có pose trên không; hãy đứng đất"; return false; }
            Stop(); // Source permits the next accepted cast once its cooldown has elapsed.
            combatPlayback=false;
            active = next; frames = motor.Grounded ? next.stand : next.fly;
            facing = motor.Facing; started = Time.time; playing = true;
            castOrigin=motor.Position;readyAt[selected]=started+active.cooldown;FrameIndex=0;
            if (combat != null) combat.CancelPending();
            feedback = active.label + " • mẫu hình, không sát thương";
            return true;
        }

        public void PlayCombat(int index, int direction, Vector2 origin, Vector2 target, float hit, float actionLock)
        {
            Stop(); active=catalog.profiles[index]; frames=motor.Grounded || active.fly.Length==0 ? active.stand : active.fly;
            airborne=!motor.Grounded;airEffectReleased=false;airEffectOrigin=origin;
            airFallback=airborne && active.bow && active.fly.Length==0;
            swordAirFallback=airborne && !active.bow && active.fly.Length==0;
            facing=direction; castOrigin=origin; started=Time.time;
            combatPlayback=true; combatHit=hit; combatLock=actionLock; playing=true;
            combatSkill=index;bodyReleased=false;landedCount=0;arrowCount=0;arrowSprite=null;
            lastPose=0;contactFrame=0;releaseFrame=-1;bool foundProjectile=false;
            for(int i=0;i<frames.Length;i++)
            {
                if(frames[i].hasPose) lastPose=i;
                foreach(var d in frames[i].draws)
                {
                    if(!foundProjectile && d.role=="projectile") { arrowSprite=fragments[d.sprite]; foundProjectile=true;releaseFrame=i; }
                    if(contactFrame==0 && d.role=="target-impact")contactFrame=i;
                }
            }
            var poses=airFallback?catalog.profiles[4].fly:frames;
            if(airFallback)
            {lastPose=0;for(int i=0;i<poses.Length;i++)if(poses[i].hasPose)lastPose=i;}
            lastBowPose=0;
            if(active.bow)
                for(int i=0;i<=lastPose;i++)
                    foreach(var draw in poses[i].outfits[0].draws)
                        if(draw.order==230)lastBowPose=i;
            // All Bow skills release from the fitted bow's center, including the air fallback.
            var muzzle=(motor.Grounded?catalog.profiles[4].stand:catalog.profiles[4].fly)[0];
            projectileOrigin=castOrigin+new Vector2(.2f*facing,.55f);
            foreach(var outfit in muzzle.outfits)if(outfit.id==visual.Appearances.outfits[visual.OutfitIndex].id)
                foreach(var draw in outfit.draws)if(draw.order==230)
                {var p=BambooProbeVisual.Position(new Vector2(draw.x,draw.y),fragments[draw.sprite]);projectileOrigin=castOrigin+new Vector2(p.x*facing,p.y);break;}
            Sample(0);
        }
        private Frame PoseFrame(int index)
        {
            if(swordAirFallback)
            {
                // S3's two fitted stand swings reuse the matching S1 air hand/body sequence.
                int swing=index<4?0:1+(Mathf.Min(index,lastPose)-4)%5;
                return catalog.profiles[1].fly[swing];
            }
            return airFallback?catalog.profiles[4].fly[Mathf.Min(index,lastPose)]:frames[Mathf.Min(index,lastPose)];
        }
        public static float CombatSampleSeconds(int skill) => skill==3 || skill==6 ? .06f : .04f;
        public float ProjectileReleaseAt=>BambooProbeCombatSession.BowReleaseDelay(combatSkill);
        // Preserve source event order, fit preparation/release to authority hit, then retain a readable follow-through.
        public float SourceFrameAt(float age)
        {
            age=Mathf.Max(0,age);
            if(active.bow && releaseFrame>=0 && age<ProjectileReleaseAt)return age/ProjectileReleaseAt*releaseFrame;
            if(age<combatHit)
            {
                if(active.bow && releaseFrame>=0)return releaseFrame+(age-ProjectileReleaseAt)/(combatHit-ProjectileReleaseAt)*(contactFrame-releaseFrame);
                return age/combatHit*contactFrame;
            }
            return contactFrame+(age-combatHit)/CombatSampleSeconds(combatSkill);
        }
        private float BowStowAt=>Mathf.Max(combatHit+.10f,
            ProjectileReleaseAt+(Mathf.Max(0,lastBowPose-releaseFrame)+1)*CombatSampleSeconds(combatSkill));
        private float PoseEndAt=>active.bow && releaseFrame>=0
            ? BowStowAt+CombatSampleSeconds(combatSkill)
            : Mathf.Max(combatHit+.12f,combatLock-.04f);
        public void BindCombatTargets(BambooProbeCombatSession.Mob[] mobs,int[] indices,int[] lives,int count)
        {
            arrowCount=active.bow && count>0 ? 1 : 0;
            for(int i=0;i<arrowCount;i++){arrowTargets[i]=mobs[indices[i]];arrowLives[i]=lives[i];}
        }
        public void PresentLandedHit(int index,BambooProbeCombatSession.Mob target)
        {
            for(int i=0;i<landedCount;i++)if(landedIds[i]==index)return;
            target.view.ShowSkillImpact(impactClips[combatSkill]);
            landedIds[landedCount]=index;landedPositions[landedCount]=BambooProbeMobPreview.PresentationCenter(target);landedCount++;
        }
        public void PresentLinks(int primary,Vector2 impact)
        {
            if(landedCount==0)return;
            int primaryHit=Array.IndexOf(landedIds,primary,0,landedCount);
            int precedingTargets=primaryHit<0?landedCount:primaryHit;
            Array.Copy(landedPositions,0,landedPositions,1,precedingTargets);
            landedPositions[0]=impact;
            chain.Begin(landedPositions,primaryHit<0?landedCount+1:landedCount,active.bow);
        }
        public int PresentedTargets => landedCount;
        private void PresentProjectiles()
        {
            float age=Time.time-started;
            for(int i=0;i<arrows.Length;i++)
            {
                var target=i<arrowCount?arrowTargets[i]:null;
                bool show=combatPlayback && age>=ProjectileReleaseAt && age<combatHit && target!=null && target.hp>0 && target.life==arrowLives[i];
                arrows[i].sprite=show?arrowSprite:null;
                if(!show)continue;
                Vector2 from=ProjectileOrigin,to=BambooProbeMobPreview.PresentationCenter(target);
                float flightTime=combatHit-ProjectileReleaseAt;
                float elapsed=Mathf.Clamp(age-ProjectileReleaseAt,0,flightTime);
                // Interpolate the visible flight between native ticks, with the source's shorter steps near contact.
                float progress=(1-Mathf.Pow(.68f,elapsed*30))/(1-Mathf.Pow(.68f,flightTime*30));
                var position=Vector2.Lerp(from,to,progress);
                arrows[i].transform.position=position;var direction=to-from;arrows[i].transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg);
            }

        }

        private void LateUpdate()
        {
            if (!playing) return;
            if (combat != null && combat.CombatEnabled && combat.PlayerHP <= 0) { Stop(); return; }
            if(combatPlayback && Time.time-started>=combatLock && (motor.Velocity.sqrMagnitude>.01f || !motor.Grounded))bodyReleased=true;
            float sample=combatPlayback?SourceFrameAt(Time.time-started):(Time.time-started)/catalog.sampleSeconds;
            FrameIndex = Mathf.FloorToInt(sample);
            if (FrameIndex >= frames.Length) { EndPlayback(); return; }
            Sample(FrameIndex);
            PresentProjectiles();
        }

        public void Sample(int index)
        {
            if (frames == null || index < 0 || index >= frames.Length) throw new ArgumentOutOfRangeException(nameof(index));
            FrameIndex=index;
            if(combatPlayback && airborne && !airEffectReleased)
            {
                airEffectOrigin=transform.position;
                airEffectReleased=Time.time-started >= (active.bow?ProjectileReleaseAt:combatHit);
            }
            var frame = frames[index];
            Outfit outfit=null;
            foreach(var candidate in frame.outfits) if(candidate.id==visual.Appearances.outfits[visual.OutfitIndex].id) { outfit=candidate; break; }
            if (outfit == null) throw new InvalidOperationException("Missing selected outfit skill fit");
            Outfit weaponOutfit=outfit;
            bool stowBow=false;
            if(combatPlayback)
            {
                if(OverridesPose)
                {
                    float age=Time.time-started;
                    int poseIndex=active.bow && releaseFrame>=0 && age>=ProjectileReleaseAt
                        ? releaseFrame+Mathf.FloorToInt((age-ProjectileReleaseAt)/CombatSampleSeconds(combatSkill))
                        : FrameIndex;
                    if(active.bow && age>=ProjectileReleaseAt)
                    {
                        stowBow=age>=BowStowAt;
                        poseIndex=stowBow?lastPose:Mathf.Min(poseIndex,lastBowPose);
                    }
                    var pose=PoseFrame(poseIndex);
                    Outfit fit=null;foreach(var o in pose.outfits) if(o.id==outfit.id) { fit=o;break; }
                    weaponOutfit=fit;
                    if(pose.hasPose) visual.SampleSkillPose(pose.pose,fit.hand,facing,stowBow);
                }
            }
            else if(frame.hasPose) visual.SampleSkillPose(frame.pose, outfit.hand, facing);
            int n=0;
            if(!combatPlayback || OverridesPose && !stowBow) foreach (var draw in weaponOutfit.draws) Paint(layers[n++], draw);
            foreach (var draw in frame.draws)
            {
                if(combatPlayback && (draw.role=="mob" || draw.role=="target-impact" || draw.role=="projectile")) continue;
                // Only Tam Tinh's victim crystal/burst channels move to impact; shared sword sprites remain complete.
                if(combatPlayback && combatSkill==5 && (draw.role=="source-vfx-1" || draw.role=="source-vfx-2"))continue;
                Paint(layers[n++],draw);
            }
            for (; n<layers.Length; n++) layers[n].sprite=null;
        }

        private void Paint(SpriteRenderer layer, Draw draw)
        {
            var group=layerGroups[Array.IndexOf(layers,layer)];group.enabled=combatPlayback && draw.role!=null && draw.role.StartsWith("source-vfx");
            group.sortingOrder=draw.role=="source-vfx-0"?90:180;
            layer.sprite = fragments[draw.sprite]; layer.sortingOrder = draw.order;
            if(draw.world || combatPlayback && draw.role!=null && draw.role.StartsWith("source-vfx"))
            {
                // The parent mirrors with the actor; cancel it for world-anchored target/projectile art.
                layer.transform.localScale=new Vector3(facing*visual.FacingScale,1,1);
                var local=BambooProbeVisual.Position(new Vector2(draw.x,draw.y),layer.sprite);
                layer.transform.position=(combatPlayback && airborne?airEffectOrigin:castOrigin)+new Vector2(local.x*facing,local.y);
            }
            else
            {
                layer.transform.localScale=Vector3.one;
                layer.transform.localPosition=BambooProbeVisual.Position(new Vector2(draw.x,draw.y),layer.sprite);
            }
        }

        private void EndPlayback()
        {
            playing = false;
            foreach(var arrow in arrows)if(arrow!=null)arrow.sprite=null;
            if (layers != null) foreach (var layer in layers) layer.sprite = null;
        }
        public void Stop()
        {
            EndPlayback();
            if(chain!=null)chain.Clear();
        }
        public void ResetRehearsal() { Stop();Array.Clear(readyAt,0,readyAt.Length); }
        private void OnDisable() => Stop();
        private void OnDestroy()
        {
            // Shared cached sprites live in SharedAssets for PlayerActorRig & peers; domain reload resets cleanly.
        }

        public bool ContainsPointer(Vector2 screen)
            => !hideLegacyBar && PanelRect().Contains(new Vector2(screen.x, Screen.height-screen.y));
        private static Rect PanelRect() => new Rect(8, Screen.height-112, Mathf.Min(Screen.width-16, 630), 104);
        private void OnGUI()
        {
            if (hideLegacyBar || catalog == null) return;
            bool gameplay=combat!=null && combat.SkillsEnabled;
            var panel = PanelRect(); GUI.Box(panel, "");
            float width=(panel.width-16)/7;
            for (int i=0;i<7;i++)
            {
                var rect=new Rect(panel.x+8+i*width,panel.y+6,width-4,48);
                var color=GUI.backgroundColor;GUI.backgroundColor=i==(gameplay ? combat.SelectedSkill : selected)?Color.cyan:Color.white;
                bool previousEnabled=GUI.enabled; if(gameplay) GUI.enabled=combat.PlayerLevel>=BambooProbeCombatSession.Skills[i].level;
                if(GUI.Button(rect,new GUIContent(icons[i],catalog.profiles[i].label))) { if(gameplay) combat.SelectDemoSkill(i); else Select(i); }
                GUI.enabled=previousEnabled;
                float cd=gameplay ? combat.SkillCooldown(i) : RemainingCooldown(i);
                if(cd>0)
                {
                    var saved=GUI.color;GUI.color=new Color(0,0,0,.65f);
                    float fraction=Mathf.Clamp01(cd/(gameplay ? combat.SkillCooldownDuration(i) : catalog.profiles[i].cooldown));
                    GUI.DrawTexture(new Rect(rect.x,rect.y+rect.height*(1-fraction),rect.width,rect.height*fraction),Texture2D.whiteTexture);
                    GUI.color=saved;GUI.Label(rect,cd.ToString("0.0"));
                }
                GUI.backgroundColor=color;
                GUI.Label(new Rect(rect.x,rect.y+47,width,20),i==0?"Tân Lữ":i<4?"Kiếm S"+i:"Cung S"+(i-3));
            }
            if(gameplay)
            {
                var input=GetComponent<BambooProbeInput>();
                if(GUI.Button(new Rect(panel.x+8,panel.y+77,94,22),input.AutoMode==BambooProbeInput.AttackMode.Manual?"Thi triển [E]":"Dừng [E]"))
                {if(input.AutoMode!=BambooProbeInput.AttackMode.Manual)input.StopAutoAttack();else combat.Execute();}
                GUI.Label(new Rect(panel.x+110,panel.y+77,panel.width-116,24),(combat.UnlimitedMP?"MP ∞":"MP "+combat.PlayerMP+" / "+combat.MaxMP)+" · T tại chỗ / Shift+T đi · "+(input.AutoMode==BambooProbeInput.AttackMode.Manual?"Đánh tay":input.AutoMode==BambooProbeInput.AttackMode.Stationary?"Tại chỗ":"Tự tiếp cận"));
            }
            else
            {
                if(GUI.Button(new Rect(panel.x+8,panel.y+77,94,22),"Thử hình [R]")) PlaySelected();
                GUI.Label(new Rect(panel.x+110,panel.y+77,panel.width-116,24),feedback);
            }
        }
    }
}
