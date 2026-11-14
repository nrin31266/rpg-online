using Unity.Cinemachine;
using UnityEngine;

namespace HuyenLo.Probes
{
    [RequireComponent(typeof(BambooProbeMotor), typeof(BambooProbeVisual))]
    public sealed class BambooProbeDebugTools : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera ownerCamera;
        [SerializeField] private Camera gameCamera;
        [SerializeField] private GameObject colliderOverlay;
        [SerializeField] private BambooProbeMobPreview[] mobPreviews = System.Array.Empty<BambooProbeMobPreview>();
        private BambooProbeCombatSession combat;
        private BambooProbeMotor motor;
        private BambooProbeVisual visual;
        private string[] outfitNames, headNames;
        private Vector2 scroll;
        private bool open, overview;
        private int mobIndex;
        private static readonly string[] MobModes = { "Đứng", "Chạy", "Đánh", "Phản ứng", "Từng pose" };
        public bool IsOpen
        {
            get => open;
            set => open = value;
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
        public bool ShowColliders { get => colliderOverlay.activeSelf; set => colliderOverlay.SetActive(value); }
        private static readonly Color[] MobBarColors = { new Color(1, .28f, .45f), new Color(.12f, .9f, 1), new Color(1, .8f, .08f) };
        private int barColorOffset;
        public Color MobBarColor(int index) => MobBarColors[(index + barColorOffset) % MobBarColors.Length];

        private void Awake()
        {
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
            motor.DebugRunSpeed = 1.5f;
            colliderOverlay.SetActive(false);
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
            float scale = Mathf.Clamp(Screen.height / 900f, .8f, 1.5f);
            var safe = Screen.safeArea;
            float right = safe.xMax / scale - 12, top = (Screen.height - safe.yMax) / scale + 12;
            var p = new Vector2(screen.x / scale, (Screen.height - screen.y) / scale);
            return new Rect(right - 112, top, 112, 32).Contains(p) || (open &&
            new Rect(right - Mathf.Min(360, safe.width / scale - 24), top + 38, Mathf.Min(360, safe.width / scale - 24), Mathf.Min(590, safe.height / scale - 66)).Contains(p));
        }

        private void DrawCombatHUD()
        {
            if (combat == null || !combat.CombatEnabled) return;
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
                GUI.Box(new Rect(left, top + 85, width, 96), target.stats.id + " · Cấp " + target.stats.level);
                GUI.Label(new Rect(left + 10, top + 110, width - 20, 24), "HP " + target.hp + " / " + target.stats.hp);
                var old = GUI.color;
                GUI.color = Color.black; GUI.DrawTexture(new Rect(left + 10, top + 136, width - 20, 8), Texture2D.whiteTexture);
                GUI.color = MobBarColor(combat.Focus); GUI.DrawTexture(new Rect(left + 11, top + 137, (width - 22) * target.hp / target.stats.hp, 6), Texture2D.whiteTexture);
                GUI.color = old;
                GUI.Label(new Rect(left + 10, top + 150, width - 20, 24), "Trạng thái: " + target.state);
            }
            GUI.matrix = previous;
            for (int i = 0; i < combat.Mobs.Length; i++)
            {
                var m = combat.Mobs[i];
                if (m.hp <= 0) continue;
                var p = gameCamera.WorldToScreenPoint((Vector3)m.position + Vector3.up * 1.9f);
                if (p.z <= 0) continue;
                float y = Screen.height - p.y;
                var old = GUI.color;
                GUI.color = i == combat.Focus ? Color.yellow : Color.white;
                if (i == combat.Focus) GUI.Label(new Rect(p.x - 8, y - 22, 24, 24), "▼");
                GUI.color = Color.black; GUI.DrawTexture(new Rect(p.x - 50, y + 2, 100, 8), Texture2D.whiteTexture);
                GUI.color = MobBarColor(i); GUI.DrawTexture(new Rect(p.x - 49, y + 3, 98f * m.hp / m.stats.hp, 6), Texture2D.whiteTexture);
                GUI.color = old;
            }
        }

        private void OnGUI()
        {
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
                    visual.UseBow = GUILayout.SelectionGrid(visual.UseBow ? 1 : 0, new[] { "Kiếm", "Cung" }, 2, GUILayout.Height(30)) == 1;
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
                    bool show = GUILayout.Toggle(colliderOverlay.activeSelf, "Hiện collider");
                    GUILayout.Label("Vàng = nền · Cyan = cầu · Magenta = vách");
                    colliderOverlay.SetActive(show);
                    bool nextOverview = GUILayout.Toggle(overview, "Toàn cảnh map");
                    if (nextOverview != overview) SetOverview(nextOverview);
                    int point = GUILayout.SelectionGrid(-1, checkpointNames, 2, GUILayout.Height(28 * Mathf.CeilToInt(checkpoints.Length / 2f)));
                    if (point >= 0) TeleportToCheckpoint(point);
                    var travel = GetComponent<BambooProbeMapTravel>();
                    if (travel != null && GUILayout.Button("Chuyển tới " + travel.DestinationLabel)) travel.Travel();
                }
                if (Tab == DevTab.General)
                {
                    if (GUILayout.Button("Hồi sinh tại chỗ", GUILayout.Height(30))) RespawnHere();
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
                    " · vy " + motor.Velocity.y.ToString("0.00") + " · Stage2 " + motor.ExtensionConsumed);
                }
                GUILayout.Label("Vẫn chạy/nhảy khi mở DEV. Esc đóng bảng.");
                GUILayout.EndScrollView();
                GUILayout.EndArea();
            }
            GUILayout.BeginArea(new Rect(safe.xMin / scale + 12, top, Mathf.Min(540, safe.width / scale - 140), 54), GUI.skin.box);
            GUILayout.Label("← → chạy  ·  ↑ nhảy: tap thấp / giữ hoặc nhấn lần hai để lên cao");
            GUILayout.Label("↓ xuyên cầu  ·  F2 kiếm/cung  ·  F5 về điểm đầu");
            GUILayout.EndArea();
            GUI.matrix = previous;
        }
    }
}
