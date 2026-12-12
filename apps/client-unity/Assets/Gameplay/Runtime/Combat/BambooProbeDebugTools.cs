using Unity.Cinemachine;
using UnityEngine;

namespace HuyenLo.Probes
{
    [RequireComponent(typeof(BambooProbeMotor), typeof(BambooProbeVisual))]
    public sealed class BambooProbeDebugTools : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera ownerCamera;
        [SerializeField] private Camera gameCamera;
        [SerializeField] private GameObject colliderOverlay, overviewOnly;
        [SerializeField] private BambooProbeMobPreview[] mobPreviews = System.Array.Empty<BambooProbeMobPreview>();
        private BambooProbeCombatSession combat;
        private BambooProbeMotor motor;
        private BambooProbeVisual visual;
        private string[] outfitNames, headNames;
        private Vector2 scroll;
        private bool open, overview;
        [SerializeField] private bool useExternalHud;
        public bool UseExternalHud { get => useExternalHud; set => useExternalHud = value; }
        public bool ShowAttackRange { get; set; } = true;
        public bool ShowMobAI { get; set; } = true;
        public bool Overview { get => overview; set => SetOverview(value); }
        public string MapLabel => mapLabel;
        public Checkpoint[] Checkpoints => checkpoints;
        public BambooProbeMobPreview[] MobPreviews => mobPreviews;
        private int mobIndex;
        private static readonly string[] MobModes = { "Đứng", "Chạy", "Đánh", "Phản ứng", "Từng pose" };
        public bool IsOpen
        {
            get => open;
            set { if(value && !open && combat!=null) combat.CancelPending(); open=value; }
        }

        [System.Serializable] public struct Checkpoint { public string label; public Vector2 position; }
        [SerializeField] private string mapLabel;
        [SerializeField] private Checkpoint[] checkpoints = System.Array.Empty<Checkpoint>();
        [SerializeField] private Vector2 mobTestPosition;
        [SerializeField] private Bounds overviewBounds;
        private string[] checkpointNames;
        public enum DevTab { General, Appearance, Map, Mobs, Runtime }
        private static readonly string[] TabNames = { "Chung", "Ngoại hình", "Map", "Quái", "Thông số" };
        public DevTab Tab { get; set; }
        public bool ShowColliders
        {
            get => colliderOverlay != null && colliderOverlay.activeSelf;
            set { if (colliderOverlay != null) colliderOverlay.SetActive(value); }
        }

        public void SetActiveColliderOverlay(GameObject overlay)
        {
            if (colliderOverlay == overlay)
            {
                if (colliderOverlay != null) colliderOverlay.SetActive(ShowColliders);
                return;
            }
            bool visible = ShowColliders;
            if (colliderOverlay != null) colliderOverlay.SetActive(false);
            colliderOverlay = overlay;
            if (colliderOverlay != null) colliderOverlay.SetActive(visible);
        }

        public void SetAllDebugOverlays(bool enabled)
        {
            ShowAttackRange = enabled;
            ShowMobAI = enabled;
            ShowColliders = enabled;
        }
        public string AttackRangeSummary
        {
            get
            {
                int index=combat.SelectedSkill;
                var skill=BambooProbeCombatSession.Skills[index];
                float vertical=BambooProbeCombatSession.SkillVerticalLimit(index);
                string name=index==0 ? "Tân Lữ" : index<4 ? $"Kiếm S{index}" : $"Cung S{index-3}";
                return $"{name} · tầm chính {skill.range:0.##}u" + (vertical<skill.range ? $" · cao ±{vertical:0.##}u" : "") +
                    (skill.cap>1 ? $"\nLan quanh đích · cách người tung tối đa {BambooProbeCombatSession.SplashReach(index):0.##}u" : "");
            }
        }
        public string MobAiSummary
        {
            get
            {
                var mob=combat.Mobs[combat.Focus];
                string attack=mob.state==BambooProbeCombatSession.MobState.Attack || mob.state==BambooProbeCombatSession.MobState.Recovery
                    ? mob.ranged ? " · Đòn xa" : " · Đòn gần" : "";
                bool active=mob.hp>0 && mob.state!=BambooProbeCombatSession.MobState.Return;
                string reason=active && mob.rangedReason!=null ? "\nĐòn xa gần nhất · "+mob.rangedReason : "";
                string approach=active && mob.groundApproachX is float x
                    ? $"\nĐiểm áp sát X {x:0.00}u" : "";
                string flight=mob.IsFlying && active ? $"\nBay lại sau {Mathf.Max(0,mob.flightHoverUntil-combat.Clock):0.00}s" : "";
                return $"{mob.stats.id} · {mob.state}{attack}\nĐòn sau {Mathf.Max(0,mob.nextAttack-combat.Clock):0.00}s"+approach+reason+flight;
            }
        }
        private static readonly Color[] MobBarColors = { new Color(1, .28f, .45f), new Color(.12f, .9f, 1), new Color(1, .8f, .08f) };
        private int barColorOffset;
        public Color MobBarColor(int index) => MobBarColors[(index + barColorOffset) % MobBarColors.Length];

        private void Awake()
        {
            useGUILayout = !useExternalHud;
            SetAllDebugOverlays(!useExternalHud);
            checkpointNames = System.Array.ConvertAll(checkpoints, p => p.label);
            combat = GetComponent<BambooProbeCombatSession>();
            motor = GetComponent<BambooProbeMotor>();
            visual = GetComponent<BambooProbeVisual>();
            outfitNames = System.Array.ConvertAll(visual.Appearances.outfits, o => o.displayName);
            headNames = System.Array.ConvertAll(visual.Appearances.heads, h => h.id.ToUpperInvariant());
            barColorOffset = new System.Random().Next(MobBarColors.Length);
        }

        public void ResetPlayer()
        {
            motor.ResetProbe();
            ownerCamera.PreviousStateIsValid = false;
        }

        public void RespawnHere()
        {
            motor.PlaceOnGround(motor.Position, motor.Facing);
            combat.ClearFocus();
            ownerCamera.PreviousStateIsValid = false;
        }

        public void ResetAll()
        {
            visual.OutfitIndex = visual.HeadIndex = 0;
            visual.UseBow = false;
            if(combat!=null && combat.SkillsEnabled) combat.SetPlayerClass(1);
            motor.DebugRunSpeed = 1.5f;
            SetAllDebugOverlays(true);
            foreach (var mob in mobPreviews) mob.ResetPreview();
            if (combat != null) { combat.CombatEnabled = true; combat.AIEnabled = true; combat.Invulnerable = false; combat.ResetCombat(); }
            SetOverview(false);
            ResetPlayer();
        }

        public void TeleportToCheckpoint(int index)
        {
            if (index < 0 || index >= checkpoints.Length) throw new System.ArgumentOutOfRangeException(nameof(index));
            motor.PlaceOnGround(checkpoints[index].position);
            ownerCamera.PreviousStateIsValid = false;
        }

        public void TeleportToMobPreviews()
        {
            motor.PlaceOnGround(mobTestPosition);
            ownerCamera.PreviousStateIsValid = false;
        }

        private void SetOverview(bool value)
        {
            overview = value;
            if(overviewOnly!=null)overviewOnly.SetActive(value);
            ownerCamera.enabled = !value;
            if (value)
            {
                gameCamera.orthographicSize = Mathf.Max(overviewBounds.extents.y, overviewBounds.extents.x / gameCamera.aspect);
                gameCamera.transform.position = new Vector3(overviewBounds.center.x, overviewBounds.center.y, -10);
            }
            else ownerCamera.PreviousStateIsValid = false;
        }

        public bool ContainsPointer(Vector2 screen)
        {
            if (useExternalHud) return false;
            float scale = Mathf.Clamp(Screen.height / 900f, .8f, 1.5f);
            var safe = Screen.safeArea;
            float right = safe.xMax / scale - 12, top = (Screen.height - safe.yMax) / scale + 12;
            var p = new Vector2(screen.x / scale, (Screen.height - screen.y) / scale);
            return new Rect(right - 112, top, 112, 32).Contains(p) || (open &&
            new Rect(right - Mathf.Min(360, safe.width / scale - 24), top + 38, Mathf.Min(360, safe.width / scale - 24), Mathf.Min(590, safe.height / scale - 66)).Contains(p));
        }

        private void DrawCombatHUD()
        {
            if (useExternalHud || combat == null || !combat.CombatEnabled) return;
            float scale = Mathf.Clamp(Screen.height / 900f, .8f, 1.5f);
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float left = Screen.safeArea.xMin / scale + 12;
            float top = (Screen.height - Screen.safeArea.yMax) / scale + 78;
            float width = Mathf.Min(340, Screen.safeArea.width / scale - 24);
            GUI.Box(new Rect(left, top, width, 77), "HP " + combat.PlayerHP + " / " + combat.Definition.player.hp + " · CD " + combat.Cooldown.ToString("0.00"));
            GUI.Label(new Rect(left + 10, top + 24, width - 20, 26), combat.Feedback);
            GUI.Label(new Rect(left + 10, top + 49, width - 20, 24), "E đánh · Tab đổi đích · Esc hủy/chọn");
            if (combat.Focus >= 0)
            {
                var target = combat.Mobs[combat.Focus];
                GUI.Box(new Rect(left, top + 85, width, 96), target.stats.id + (target.IsLinhBien?" · Linh Biến":"") + " · Cấp " + target.stats.level);
                GUI.Label(new Rect(left + 10, top + 110, width - 20, 24), "HP " + target.hp + " / " + target.stats.hp);
                var old = GUI.color;
                GUI.color = Color.black; GUI.DrawTexture(new Rect(left + 10, top + 136, width - 20, 8), Texture2D.whiteTexture);
                GUI.color = MobBarColor(combat.Focus); GUI.DrawTexture(new Rect(left + 11, top + 137, (width - 22) * target.hp / target.stats.hp, 6), Texture2D.whiteTexture);
                GUI.color = old;
                GUI.Label(new Rect(left + 10, top + 150, width - 20, 24), (combat.Selection==BambooProbeCombatSession.FocusMode.Explicit?"Ghim · ":"Tự chọn · ") + target.state);
            }
            GUI.matrix = previous;
            for (int i = 0; i < combat.Mobs.Length; i++)
            {
                var m = combat.Mobs[i];
                if (m.hp <= 0) continue;
                float height=Mathf.Max(1.9f,m.view.Definition.statusSize.y*m.view.Definition.visualScale*(m.IsLinhBien?1.25f:1)+.25f);
                var p = gameCamera.WorldToScreenPoint((Vector3)m.position + Vector3.up * height);
                if (p.z <= 0) continue;
                float y = Screen.height - p.y;
                var old = GUI.color;
                GUI.color = i == combat.Focus ? Color.yellow : Color.white;
                if (i == combat.Focus) GUI.Label(new Rect(p.x - 8, y - 22, 24, 24), combat.Selection==BambooProbeCombatSession.FocusMode.Explicit?"◆":"▼");
                float barWidth=m.IsLinhBien?140:100,barHeight=m.IsLinhBien?11:8;
                GUI.color = Color.black; GUI.DrawTexture(new Rect(p.x-barWidth/2,y+2,barWidth,barHeight),Texture2D.whiteTexture);
                GUI.color = MobBarColor(i); GUI.DrawTexture(new Rect(p.x-barWidth/2+1,y+3,(barWidth-2)*m.hp/m.stats.hp,barHeight-2),Texture2D.whiteTexture);
                GUI.color = old;
                if(m.IsLinhBien) GUI.Label(new Rect(p.x-45,y-20,100,22),"Linh Biến");
                if(combat.SkillsEnabled)
                {
                    string status=combat.Clock<m.frozenUntil ? "Đóng Băng" : combat.Clock<m.slowUntil ? "Làm Chậm" : combat.Clock<m.burnUntil ? "Bỏng" : "";
                    if(status.Length>0) GUI.Label(new Rect(p.x-45,y+12,100,22),status);
                }
            }
        }

        private void DrawCombatDebug()
        {
            if(Event.current.type!=EventType.Repaint || combat==null || !combat.CombatEnabled || !combat.SkillsEnabled ||
                !ShowAttackRange && !ShowMobAI)return;
            var saved=GUI.color;var matrix=GUI.matrix;GUI.matrix=Matrix4x4.identity;
            if (ShowAttackRange) DrawAttackRange();
            if (ShowMobAI && combat.Focus>=0)
            {
                var mob=combat.Mobs[combat.Focus];
                var from=new Vector2(mob.walkX.x,mob.home.y+.10f);
                var to=new Vector2(mob.walkX.y,from.y);
                Line(from,to,Color.yellow);
                Line(from,from+Vector2.up*.3f,Color.yellow);
                Line(to,to+Vector2.up*.3f,Color.yellow);
                if(!mob.IsFlying && !mob.view.Definition.dummy && mob.hp>0)
                {
                    var center=combat.MobCenter(combat.Focus);
                    var min=center-new Vector2(mob.stats.melee,1);
                    var max=center+new Vector2(mob.stats.melee,1);
                    var lowerRight=new Vector2(max.x,min.y);
                    var upperLeft=new Vector2(min.x,max.y);
                    var meleeColor=new Color(1f,.58f,.2f,.8f);
                    Line(min,lowerRight,meleeColor);Line(lowerRight,max,meleeColor);
                    Line(max,upperLeft,meleeColor);Line(upperLeft,min,meleeColor);
                    if(mob.groundApproachX is float x && mob.state!=BambooProbeCombatSession.MobState.Return)
                    {
                        var destination=new Vector2(x,center.y);
                        Line(center,destination,Color.white);
                        Line(destination+Vector2.down*.17f,destination+Vector2.up*.17f,Color.white);
                    }
                }
            }
            GUI.color=saved;GUI.matrix=matrix;
        }
        private void Line(Vector2 a,Vector2 b,Color color)
        {
            var pa=gameCamera.WorldToScreenPoint(a);var pb=gameCamera.WorldToScreenPoint(b);
            var from=new Vector2(pa.x,Screen.height-pa.y);var to=new Vector2(pb.x,Screen.height-pb.y);var delta=to-from;
            GUI.color=color;GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,from);
            GUI.DrawTexture(new Rect(from.x,from.y-1,delta.magnitude,2),Texture2D.whiteTexture);GUI.matrix=Matrix4x4.identity;
        }
        private void DrawAttackRange()
        {
            int skill=combat.SelectedSkill;
            float range=BambooProbeCombatSession.Skills[skill].range;
            float vertical=BambooProbeCombatSession.SkillVerticalLimit(skill);
            float angle=Mathf.Asin(vertical/range);
            var origin=combat.PlayerCenter;
            Vector2 ArcPoint(float t)=>new Vector2(Mathf.Cos(t),Mathf.Sin(t))*range;
            for(int i=0;i<48;i++)
            {
                var a=ArcPoint(Mathf.Lerp(-angle,angle,i/48f));
                var b=ArcPoint(Mathf.Lerp(-angle,angle,(i+1)/48f));
                Line(origin+a,origin+b,Color.cyan);Line(origin-a,origin-b,Color.cyan);
            }
            if(vertical<range)
            {
                var corner=ArcPoint(angle);
                var across=new Vector2(-corner.x,corner.y);
                Line(origin+corner,origin+across,Color.cyan);Line(origin-corner,origin-across,Color.cyan);
            }
            int focus=combat.Focus;
            if(focus<0)return;
            string reason=combat.SkillTargetBlock(focus,skill);
            var primary=combat.MobCenter(focus);
            Line(origin,primary,reason.Length==0?new Color(.3f,1,.4f,.65f):new Color(1,.55f,.2f,.65f));
            var screen=gameCamera.WorldToScreenPoint(primary);GUI.color=Color.white;
            GUI.Label(new Rect(screen.x+8,Screen.height-screen.y-24,215,24),reason.Length==0?"Trong tầm · có đường ngắm":reason);
            if(reason.Length!=0 || BambooProbeCombatSession.Skills[skill].cap<=1)return;

            var previous=SplashOutlinePoint(origin,primary,skill,0);
            var splashColor=new Color(.96f,.60f,1,.80f);
            for(int i=1;i<=64;i++)
            {
                var next=SplashOutlinePoint(origin,primary,skill,i*(2*Mathf.PI/64));
                Line(previous,next,splashColor);previous=next;
            }
            for(int i=0;i<combat.Mobs.Length;i++)
                if(i!=focus && combat.Mobs[i].hp>0 && BambooProbeCombatSession.CanPropagate(origin,primary,combat.MobCenter(i),skill))
                    Line(primary,combat.MobCenter(i),splashColor);
        }
        public static Vector2 SplashOutlinePoint(Vector2 origin, Vector2 primary, int skill, float angle)
        {
            var direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            float ellipseDistance=1/(direction/BambooProbeCombatSession.SplashRadii).magnitude;
            var offset=primary-origin;
            float projected=Vector2.Dot(offset,direction), radius=BambooProbeCombatSession.SplashReach(skill);
            float circleDistance=-projected+Mathf.Sqrt(Mathf.Max(0,projected*projected+radius*radius-offset.sqrMagnitude));
            return primary+direction*Mathf.Min(ellipseDistance,circleDistance);
        }
        private void OnGUI()
        {
            DrawCombatDebug();
            if (useExternalHud) return;
            DrawCombatHUD();
            float scale = Mathf.Clamp(Screen.height / 900f, .8f, 1.5f);
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            var safe = Screen.safeArea;
            float right = safe.xMax / scale - 12;
            float top = (Screen.height - safe.yMax) / scale + 12;
            if (GUI.Button(new Rect(right - 112, top, 112, 32), open ? "Đóng DEV [F1]" : "DEV [F1]")) IsOpen = !open;
            if (open)
            {
                float width = Mathf.Min(360, safe.width / scale - 24);
                float height = Mathf.Min(590, safe.height / scale - 66);
                var panel = new Rect(right - width, top + 38, width, height);
                var previousColor = GUI.color;
                GUI.color = new Color(.08f, .09f, .10f, .96f);
                GUI.DrawTexture(panel, Texture2D.whiteTexture);
                GUI.color = previousColor;
                GUILayout.BeginArea(panel, GUI.skin.box);
                GUILayout.Label("DEV · " + mapLabel);
                var nextTab = (DevTab)GUILayout.Toolbar((int)Tab, TabNames, GUILayout.Height(32));
                if (nextTab != Tab) { Tab = nextTab; scroll = Vector2.zero; }
                scroll = GUILayout.BeginScrollView(scroll);

                GUILayout.Space(8);
                if (Tab == DevTab.Appearance)
                {
                    visual.HeadIndex = GUILayout.SelectionGrid(visual.HeadIndex, headNames, 3, GUILayout.Height(30));
                    GUILayout.Label("Trang phục full-body");
                    visual.OutfitIndex = GUILayout.SelectionGrid(visual.OutfitIndex, outfitNames, 2, GUILayout.Height(60));
                    bool bow=GUILayout.SelectionGrid(visual.UseBow ? 1 : 0, new[] { "Kiếm", "Cung" }, 2, GUILayout.Height(30)) == 1;
                    if(bow!=visual.UseBow) {if(combat!=null && combat.SkillsEnabled) combat.SetPlayerClass(bow ? 2 : 1);else visual.UseBow=bow;}
                    GUILayout.Space(8);
                }
                if (Tab == DevTab.General)
                {
                    GUILayout.Label("Tốc chạy ×" + motor.DebugRunSpeed.ToString("0.0") + " · lực nhảy giữ riêng");
                    motor.DebugRunSpeed = GUILayout.HorizontalSlider(motor.DebugRunSpeed, 1, 3);
                    GUILayout.BeginHorizontal();
                    foreach (float speed in new[] { 1, 1.5f, 2, 3 })
                    if (GUILayout.Button(speed + "×", GUILayout.Height(27))) motor.DebugRunSpeed = speed;
                    GUILayout.EndHorizontal();
                    GUILayout.Space(8);
                }
                if (Tab == DevTab.Map)
                {
                    ShowColliders = GUILayout.Toggle(ShowColliders, "Hiện collider");
                    GUILayout.Label("Vàng = nền · Cyan = cầu · Magenta = vách");
                    bool nextOverview = GUILayout.Toggle(overview, "Toàn cảnh map");
                    if (nextOverview != overview) SetOverview(nextOverview);
                    int point = GUILayout.SelectionGrid(-1, checkpointNames, 2, GUILayout.Height(28 * Mathf.CeilToInt(checkpoints.Length / 2f)));
                    if (point >= 0) TeleportToCheckpoint(point);
                }
                if (Tab == DevTab.General)
                {
                    if (GUILayout.Button("Hồi phục tại chỗ", GUILayout.Height(30))) RespawnHere();
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Về điểm đầu [F5]", GUILayout.Height(30))) ResetPlayer();
                    if (GUILayout.Button("Reset tất cả", GUILayout.Height(30))) ResetAll();
                    GUILayout.EndHorizontal();
                }
                GUILayout.Space(8);
                if (mobPreviews.Length > 0)
                {
                    if (Tab == DevTab.General)
                    {
                        if (combat != null)
                        {
                            combat.CombatEnabled = GUILayout.Toggle(combat.CombatEnabled, "Bật chiến đấu (tắt để xem pose)");
                            combat.AIEnabled = GUILayout.Toggle(combat.AIEnabled, "Quái phát hiện / đuổi / đánh");
                            combat.Invulnerable = GUILayout.Toggle(combat.Invulnerable, "Bất tử · giữ HP, vẫn nhận Hit/FX");
                            if (GUILayout.Button("Reset HP / hồi sinh quái")) combat.ResetCombat();
                            GUILayout.Label(combat.Feedback);
                        }
                    }
                    if (Tab == DevTab.Mobs)
                    {
                        GUI.enabled = combat == null || !combat.CombatEnabled;

                        for (int i = 0; i < mobPreviews.Length; i++)
                        if (GUILayout.Toggle(mobIndex == i, mobPreviews[i].Definition.displayName)) mobIndex = i;
                        var mob = mobPreviews[mobIndex];
                        mob.Mode = (BambooProbeMobPreview.PreviewMode)GUILayout.SelectionGrid((int)mob.Mode, MobModes, 3);
                        mob.FaceLeft = GUILayout.Toggle(mob.FaceLeft, "Đảo hướng");
                        GUILayout.BeginHorizontal();
                        if (GUILayout.Button("◀ Pose")) mob.ShowPose((mob.CurrentPose + mob.Definition.poses.Length - 1) % mob.Definition.poses.Length);
                        GUILayout.Label("P" + mob.CurrentPose.ToString("00") + " / " + (mob.Definition.poses.Length - 1));
                        if (GUILayout.Button("Pose ▶")) mob.ShowPose((mob.CurrentPose + 1) % mob.Definition.poses.Length);
                        GUILayout.EndHorizontal();
                        GUI.enabled = true;
                        if (GUILayout.Button("Tới khu xem quái")) TeleportToMobPreviews();
                        if (GUILayout.Button("Reset quái")) { if (combat != null) combat.ResetCombat(); else foreach (var sample in mobPreviews) sample.ResetPreview(); }
                        GUILayout.Label("Click chọn · Tab/Shift Tab đổi đích · E đánh");
                        GUILayout.Space(8);
                    }
                }
                if (Tab == DevTab.Runtime)
                {
                    GUILayout.Label(visual.Phase + " · P" + visual.CurrentPose.ToString("00") + " · Grounded " + motor.Grounded);
                    GUILayout.Label("XY " + transform.position.x.ToString("0.00") + ", " + transform.position.y.ToString("0.00") +
                    " · vy " + motor.Velocity.y.ToString("0.00") + " · Nước " + motor.Submerged);
                }
                GUILayout.Label("Vẫn chạy/nhảy khi mở DEV. Esc đóng bảng.");
                GUILayout.EndScrollView();
                GUILayout.EndArea();
            }
            GUILayout.BeginArea(new Rect(safe.xMin / scale + 12, top, Mathf.Min(540, safe.width / scale - 140), 54), GUI.skin.box);
            GUILayout.Label("← → chạy  ·  ↑ nhảy: tap thấp / giữ hoặc nhấn lần hai để lên cao");
            GUILayout.Label("F2 kiếm/cung  ·  F5 về điểm đầu");
            GUILayout.EndArea();
            GUI.matrix = previous;
        }
    }
}
