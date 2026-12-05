using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace HuyenLo.Probes
{
    public sealed class BambooProbeArena : MonoBehaviour
    {
        public const float NpcIdleCycleSeconds = .9f;
        public const float NpcIdleFirstFrameSeconds = .3f;
        [Serializable] public sealed class Npc { public string label; public SpriteRenderer view; public Sprite[] frames; }
        [SerializeField] private BambooProbeMobDefinition[] roster;
        [SerializeField] private Npc[] npcs;
        private BambooProbeCombatSession combat;
        private BambooProbeDebugTools dev;
        private BambooProbeInput input;
        private GUIContent[] names;
        private int selected, level, npcFrame = -1;
        private bool open = true, damageValid = true;
        [SerializeField] private bool useExternalDevUi;
        private string damageText;
        private Vector2 scroll;
        private const string DamageField = "ArenaFixedDamage";
        public bool UseExternalDevUi { get => useExternalDevUi; set => useExternalDevUi = value; }
        public bool EditingDamage { get; private set; }
        public BambooProbeMobDefinition[] Roster => roster;
        public Npc[] Npcs => npcs;
        public int MobLevel => level;
        public int SelectedRosterIndex => selected;
        private void Awake()
        {
            useGUILayout = !useExternalDevUi;
            combat=GetComponent<BambooProbeCombatSession>(); dev=GetComponent<BambooProbeDebugTools>();input=GetComponent<BambooProbeInput>();
            BambooProbeWaterTile.SyncAnimatedTilemaps(GameObject.Find("MapRoot_CombatArena") ?? gameObject);
            string[] labels={"53 · Nấm","131 · Trúc","134 · Ong","178 · Sói","222 · Đạo Tặc","203 · Lực Sĩ","218 · Đao Vệ"};
            names=new GUIContent[labels.Length];for(int i=0;i<names.Length;i++)names[i]=new GUIContent(labels[i],roster[i+1].displayName);
            selected=1;level=roster[selected].level;
            damageText=combat.TestDamage.ToString();
        }
        private void Start() => combat.SetPlayerClass(1);
        private void Update()
        {
            if (!useExternalDevUi && Keyboard.current != null && Keyboard.current.f12Key.wasPressedThisFrame)
                SetOpen(!open || dev.IsOpen);
            float phase = Time.time % NpcIdleCycleSeconds;
            int frame = phase < NpcIdleFirstFrameSeconds ? 0 : 1;
            if (frame == npcFrame) return;
            npcFrame = frame;
            foreach (var npc in npcs)
            {
                if (npc?.view != null && npc.view.gameObject.activeInHierarchy)
                    npc.view.sprite = npc.frames[frame];
            }
        }
        private void SetOpen(bool value)
        {
            open=value;
            if (!open) { EditingDamage=false; return; }
            dev.IsOpen=false;
            combat.CancelPending();
            input.StopAutoAttack();
        }
        public void ChangeMob(int index)
        {
            if(index<1 || index>=roster.Length-1) throw new ArgumentOutOfRangeException(nameof(index));
            selected=index; level=roster[index].level;
            foreach(var mob in combat.Mobs) if(!mob.fixedAppearance) { mob.view.Bind(roster[index]); mob.level=level; }
            RefreshLinhBien();
            combat.ResetCombat();
        }
        public void SetMobLevel(int value)
        {
            if(value<1 || value>20) throw new ArgumentOutOfRangeException(nameof(value));
            level=value; foreach(var mob in combat.Mobs) if(!mob.fixedAppearance) mob.level=value;
            RefreshLinhBien();
            combat.ResetCombat();
        }
        private void RefreshLinhBien()
        {
            bool eligible=level>=8 && !roster[selected].dummy;
            var definition=eligible ? roster[selected] : roster[2];
            foreach(var mob in combat.Mobs) if(mob.linhBien)
            { mob.view.Bind(definition);mob.level=eligible ? level : definition.level; }
        }
        private static float Scale => Mathf.Clamp(Screen.height/900f,.65f,1.5f);
        private static Rect Panel => new Rect(Screen.safeArea.xMax/Scale-Mathf.Min(310,Screen.safeArea.width/Scale-24)-12,
            (Screen.height-Screen.safeArea.yMax)/Scale+52,Mathf.Min(310,Screen.safeArea.width/Scale-24),
            Mathf.Min(640,Screen.safeArea.height/Scale-64));
        public bool ContainsPointer(Vector2 point)
        {
            if (useExternalDevUi) return false;
            var p=new Vector2(point.x/Scale,(Screen.height-point.y)/Scale);
            var panel=Panel;
            return !dev.IsOpen && (new Rect(panel.x,panel.y,panel.width,28).Contains(p) || open && panel.Contains(p));
        }
        private void OnGUI()
        {
            if (useExternalDevUi) return;
            var saved=GUI.matrix; GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1)); var p=Panel;
            if(!dev.IsOpen && GUI.Button(new Rect(p.x,p.y,p.width,28),open ? "Ẩn sân thử [F12]" : "Sân thử · quái / phái [F12]")) SetOpen(!open);
            if(open && !dev.IsOpen)
            {
                GUILayout.BeginArea(new Rect(p.x,p.y+30,p.width,p.height-30),GUI.skin.box);
                scroll=GUILayout.BeginScrollView(scroll);
                GUILayout.Label("Bãi thường · Cấp "+level);
                int next=GUILayout.SelectionGrid(selected-1,names,2,GUILayout.Height(100))+1; if(next!=selected) ChangeMob(next);
                GUILayout.BeginHorizontal(); GUILayout.Label("Cấp quái "+level);
                if(GUILayout.Button("−")) SetMobLevel(Mathf.Max(1,level-1));
                if(GUILayout.Button("+")) SetMobLevel(Mathf.Min(20,level+1)); GUILayout.EndHorizontal();
                int c=GUILayout.Toolbar(combat.PlayerClass,new[]{"Tân Lữ","Kiếm","Cung"}); if(c!=combat.PlayerClass) combat.SetPlayerClass(c);
                GUILayout.BeginHorizontal(); GUILayout.Label("Cấp người chơi "+combat.PlayerLevel);
                if(GUILayout.Button("−")) combat.SetPlayerLevel(Mathf.Max(1,combat.PlayerLevel-1));
                if(GUILayout.Button("+")) combat.SetPlayerLevel(Mathf.Min(20,combat.PlayerLevel+1)); GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if(GUILayout.Button(combat.AIEnabled ? "AI: bật" : "AI: tắt")) { combat.CancelPending(); combat.AIEnabled=!combat.AIEnabled; }
                combat.Invulnerable=GUILayout.Toggle(combat.Invulnerable,"Bất tử"); GUILayout.EndHorizontal();
                bool fullDebug=dev.ShowAttackRange && dev.ShowMobAI && dev.ShowColliders;
                if (GUILayout.Button(fullDebug ? "Tắt tất cả lớp debug" : "Bật tất cả lớp debug"))
                    dev.ShowAttackRange=dev.ShowMobAI=dev.ShowColliders=!fullDebug;
                dev.ShowAttackRange=GUILayout.Toggle(dev.ShowAttackRange,"Tầm đánh · đích chính và vùng lan");
                dev.ShowMobAI=GUILayout.Toggle(dev.ShowMobAI,"AI quái đang chọn · vùng đi / nhịp đòn");
                dev.ShowColliders=GUILayout.Toggle(dev.ShowColliders,"Collider · nền / cầu / vách");
                combat.UnlimitedMP=GUILayout.Toggle(combat.UnlimitedMP,"DEV · Không giới hạn MP");
                combat.FastSkillCooldowns=GUILayout.Toggle(combat.FastSkillCooldowns,"CD test · S2 0,6s / S3 0,9s");
                GUILayout.Label("T tại chỗ · Shift+T tiếp cận · E/Esc dừng");
                input.AutoMode=(BambooProbeInput.AttackMode)GUILayout.Toolbar((int)input.AutoMode,new[]{"Đánh tay","Tại chỗ","Tiếp cận"});
                GUILayout.BeginHorizontal();
                combat.TestDamageEnabled=GUILayout.Toggle(combat.TestDamageEnabled,"Damage cố định");
                var inputEvent=Event.current;
                if (GUI.GetNameOfFocusedControl()==DamageField && inputEvent.type==EventType.KeyDown &&
                    (inputEvent.keyCode==KeyCode.Return || inputEvent.keyCode==KeyCode.KeypadEnter || inputEvent.keyCode==KeyCode.Escape))
                {
                    GUI.FocusControl(string.Empty);
                    inputEvent.Use();
                }
                GUI.SetNextControlName(DamageField);
                string entered=GUILayout.TextField(damageText, GUILayout.MinWidth(108));
                if (entered != damageText) { damageText=entered; damageValid=combat.TrySetTestDamage(entered); }
                EditingDamage=GUI.GetNameOfFocusedControl()==DamageField;
                GUILayout.EndHorizontal();
                if(!damageValid) GUILayout.Label("Nhập số nguyên dương · đang dùng "+combat.TestDamage);
                if(dev.ShowAttackRange) GUILayout.Label(dev.AttackRangeSummary);
                if(dev.ShowMobAI && combat.Focus>=0) GUILayout.Label(dev.MobAiSummary);
                foreach(var mob in combat.Mobs) if(mob.linhBien) GUILayout.Label("Linh Biến: "+mob.view.Definition.displayName+" · Lv"+mob.level);
                GUILayout.Label("Tới bãi · số con 1 / 2 / 3 / 4");
                GUILayout.BeginHorizontal(); for(int i=0;i<4;i++) if(GUILayout.Button((i+1)+" con")) dev.TeleportToCheckpoint(i+1); GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if(GUILayout.Button("Bù Nhìn")) dev.TeleportToCheckpoint(5);
                if(GUILayout.Button("Linh Biến")) dev.TeleportToCheckpoint(6);
                if(GUILayout.Button("Boss · 1 con")) dev.TeleportToCheckpoint(7);GUILayout.EndHorizontal();
                if(GUILayout.Button("Xem đủ 7 NPC · khu đầu map")) dev.TeleportToCheckpoint(0);
                GUILayout.BeginHorizontal();if(GUILayout.Button("Mái nhà"))dev.TeleportToCheckpoint(8);if(GUILayout.Button("Sàn treo"))dev.TeleportToCheckpoint(9);if(GUILayout.Button("Nước nông"))dev.TeleportToCheckpoint(10);GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();if(GUILayout.Button("Cầu hồ"))dev.TeleportToCheckpoint(11);if(GUILayout.Button("Bậc thấp"))dev.TeleportToCheckpoint(12);if(GUILayout.Button("Bậc cao"))dev.TeleportToCheckpoint(13);GUILayout.EndHorizontal();
                GUILayout.Label("HP / ST theo cấp · F5 hồi HP/MP · F1 DEV");
                GUILayout.EndScrollView();
                GUILayout.EndArea();
            }
            else EditingDamage=false;
            GUI.matrix=saved;
            if(Event.current.type!=EventType.Repaint || Camera.main==null) return;
            foreach(var npc in npcs)
            {
                if (npc?.view == null || !npc.view.gameObject.activeInHierarchy) continue;
                var point=Camera.main.WorldToScreenPoint(npc.view.transform.position+Vector3.up*1.85f);
                if(point.z>0) GUI.Label(new Rect(point.x-65,Screen.height-point.y-22,130,22),npc.label);
            }
        }
    }
}
