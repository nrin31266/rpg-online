using System;
using UnityEngine;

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
        private Sprite[] fragments;
        private Catalog catalog;
        private BambooProbeVisual visual;
        private BambooProbeMotor motor;
        private BambooProbeCombatSession combat;
        private SpriteRenderer[] layers;
        private Frame[] frames;
        private Profile active;
        private float started;
        private int facing, selected;
        private bool playing;
        private readonly float[] readyAt = new float[7];
        private Vector2 castOrigin;
        private string feedback = "R: phát thử hình • không gây sát thương";
        public bool IsPlaying => playing;
        public bool OverridesPose => playing && frames != null && frames[Mathf.Min(frames.Length-1, Mathf.FloorToInt((Time.time-started)/catalog.sampleSeconds))].hasPose;
        public int Selected => selected;
        public int FrameIndex { get; private set; }
        public Catalog Data => catalog;
        public float RemainingCooldown(int index) => Mathf.Max(0,readyAt[index]-Time.time);

        private void Awake()
        {
            visual = GetComponent<BambooProbeVisual>(); motor = GetComponent<BambooProbeMotor>();
            combat = GetComponent<BambooProbeCombatSession>();
            if (catalogSource == null || fragmentAtlas == null || icons == null)
            { Debug.LogError("Missing skill preview assets", this); enabled = false; return; }
            catalog = JsonUtility.FromJson<Catalog>(catalogSource.text);
            if (catalog?.profiles == null || catalog.profiles.Length != 7 || icons.Length != 7 || catalog.sampleSeconds <= 0)
            { Debug.LogError("Invalid skill preview catalog", this); enabled = false; return; }
            fragments = new Sprite[catalog.sprites.Length];
            for (int i=0;i<fragments.Length;i++)
            {
                var r = catalog.sprites[i].rect;
                fragments[i] = Sprite.Create(fragmentAtlas, new Rect(r[0],fragmentAtlas.height-r[1]-r[3],r[2],r[3]),new Vector2(.5f,.5f),96,0,SpriteMeshType.FullRect);
                fragments[i].name = catalog.sprites[i].name;
            }
            int count = 0;
            foreach (var p in catalog.profiles)
                foreach (var sequence in new[]{p.stand,p.fly}) foreach (var f in sequence) foreach (var o in f.outfits) count = Mathf.Max(count, f.draws.Length + o.draws.Length);
            layers = new SpriteRenderer[count];
            for (int i=0;i<count;i++) layers[i] = visual.CreatePreviewLayer("SkillPreview" + i);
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
            active = next; frames = motor.Grounded ? next.stand : next.fly;
            facing = motor.Facing; started = Time.time; playing = true;
            castOrigin=motor.Position;readyAt[selected]=started+active.cooldown;FrameIndex=0;
            if (combat != null) combat.CancelPending();
            feedback = active.label + " • mẫu hình, không sát thương";
            return true;
        }

        private void LateUpdate()
        {
            if (!playing) return;
            if (combat != null && combat.CombatEnabled && combat.PlayerHP <= 0) { Stop(); return; }
            FrameIndex = Mathf.FloorToInt((Time.time-started)/catalog.sampleSeconds);
            if (FrameIndex >= frames.Length) { Stop(); return; }
            Sample(FrameIndex);
        }

        public void Sample(int index)
        {
            if (frames == null || index < 0 || index >= frames.Length) throw new ArgumentOutOfRangeException(nameof(index));
            var frame = frames[index];
            var outfit = Array.Find(frame.outfits, o => o.id == visual.Appearances.outfits[visual.OutfitIndex].id);
            if (outfit == null) throw new InvalidOperationException("Missing selected outfit skill fit");
            if(frame.hasPose) visual.SampleSkillPose(frame.pose, outfit.hand, facing);
            int n=0;
            foreach (var draw in outfit.draws) Paint(layers[n++], draw);
            foreach (var draw in frame.draws) Paint(layers[n++], draw);
            for (; n<layers.Length; n++) layers[n].sprite=null;
        }

        private void Paint(SpriteRenderer layer, Draw draw)
        {
            layer.sprite = fragments[draw.sprite]; layer.sortingOrder = draw.order;
            if(draw.world)
            {
                // The parent mirrors with the actor; cancel it for world-anchored target/projectile art.
                layer.transform.localScale=new Vector3(facing*visual.FacingScale,1,1);
                var local=BambooProbeVisual.Position(new Vector2(draw.x,draw.y),layer.sprite);
                layer.transform.position=castOrigin+new Vector2(local.x*facing,local.y);
            }
            else
            {
                layer.transform.localScale=Vector3.one;
                layer.transform.localPosition=BambooProbeVisual.Position(new Vector2(draw.x,draw.y),layer.sprite);
            }
        }

        public void Stop()
        {
            playing = false;
            if (layers != null) foreach (var layer in layers) layer.sprite = null;
        }
        public void ResetRehearsal() { Stop();Array.Clear(readyAt,0,readyAt.Length); }
        private void OnDisable() => Stop();
        private void OnDestroy()
        {
            if (fragments != null) foreach(var sprite in fragments) if(sprite != null) Destroy(sprite);
        }

        public bool ContainsPointer(Vector2 screen)
            => PanelRect().Contains(new Vector2(screen.x, Screen.height-screen.y));
        private static Rect PanelRect() => new Rect(8, Screen.height-112, Mathf.Min(Screen.width-16, 630), 104);
        private void OnGUI()
        {
            if (catalog == null) return;
            var panel = PanelRect(); GUI.Box(panel, "");
            float width=(panel.width-16)/7;
            for (int i=0;i<7;i++)
            {
                var rect=new Rect(panel.x+8+i*width,panel.y+6,width-4,48);
                var color=GUI.backgroundColor;GUI.backgroundColor=i==selected?Color.cyan:Color.white;
                if(GUI.Button(rect,new GUIContent(icons[i],catalog.profiles[i].label))) Select(i);
                float cd=RemainingCooldown(i);
                if(cd>0)
                {
                    var saved=GUI.color;GUI.color=new Color(0,0,0,.65f);
                    float fraction=Mathf.Clamp01(cd/catalog.profiles[i].cooldown);
                    GUI.DrawTexture(new Rect(rect.x,rect.y+rect.height*(1-fraction),rect.width,rect.height*fraction),Texture2D.whiteTexture);
                    GUI.color=saved;GUI.Label(rect,cd.ToString("0.0"));
                }
                GUI.backgroundColor=color;
                GUI.Label(new Rect(rect.x,rect.y+47,width,20),i==0?"Tân Lữ":i<4?"Kiếm S"+i:"Cung S"+(i-3));
            }
            if(GUI.Button(new Rect(panel.x+8,panel.y+77,94,22),"Thử hình [R]")) PlaySelected();
            GUI.Label(new Rect(panel.x+110,panel.y+77,panel.width-116,24),feedback);
        }
    }
}
