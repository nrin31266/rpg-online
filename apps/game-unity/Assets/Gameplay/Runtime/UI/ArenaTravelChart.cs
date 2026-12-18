using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    // One batched mesh per chart. Only labels need separate UI objects.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ArenaTravelChart : MaskableGraphic
    {
        public enum Mode { World, Local, Radius }
        private Mode mode;
        private BambooProbeCombatSession combat;
        private BambooProbeMotor motor;
        private BambooProbeInput control;
        private ArenaMockZoneManager zones;
        private WorldInteractableSession interactables;
        private Camera worldCamera;
        private string current;
        private float refreshAt;
        private Bounds bounds;
        private readonly List<Bounds> platforms = new();
        private readonly List<Vector2> exitPositions = new();
        private readonly List<Vector2> npcPositions = new();
        private readonly List<TMP_Text> labels = new();

        private Vector2 lastRadiusCenter, lastRectSize;
        private Vector3 lastCamPos;
        private float lastCamOrtho;
        private bool lastRadiusDrawn;

        private static readonly Color32 Gold = new(255, 218, 97, 255);
        private static readonly Color32 Ink = new(30, 22, 37, 255);
        private static readonly Color32 Light = new(255, 244, 201, 255);
        private static readonly Color32 RadiusDashColor = new(236, 224, 178, 72);
        private static readonly Color32 RadiusTickColor = new(236, 224, 178, 96);
        private static readonly Color32 RadiusCenterColor = new(236, 224, 178, 56);
        private bool hasBackdrop;
        private Transform trackedPlayer;
        private int mobCount;
        private System.Func<int, (Vector2 position, bool alive, bool boss, bool ice)> mobAt;
        private static readonly (string id, float x, float y)[] Places =
        {
            (ArenaMockZoneManager.ThanhTrucVienZoneId, .115f, .525f),
            (ArenaMockZoneManager.VanKheZoneId, .265f, .215f),
            (ArenaMockZoneManager.SuongHoaZoneId, .520f, .450f),
            (ArenaMockZoneManager.TrucAnhLamZoneId, .700f, .210f),
            (ArenaMockZoneManager.BachVanNhaiZoneId, .885f, .490f),
            (ArenaMockZoneManager.XichNhamCocZoneId, .755f, .745f),
            (ArenaMockZoneManager.CoAnCamDiaZoneId, .530f, .770f),
            (ArenaMockZoneManager.LuanVoDaiZoneId, .315f, .715f)
        };

        public void Bind(ArenaUiRouter router, Mode display)
        {
            raycastTarget = false;
            mode = display;
            combat = router.Combat;
            zones = combat.GetComponent<ArenaMockZoneManager>();
            interactables = combat.GetComponent<WorldInteractableSession>();
            motor = combat.GetComponent<BambooProbeMotor>();
            control = combat.GetComponent<BambooProbeInput>();
            worldCamera = Camera.main;
            if (mode == Mode.World) BuildLabels(router.Theme, id => zones.FindZone(id).displayName);
            RefreshZone();
        }

        // For a replicated world the player and mobs are views. No local session,
        // save store, physics or quest state is needed to draw either map.
        public void BindWorld(ArenaUiTheme theme, string id)
        {
            raycastTarget = false;
            mode = Mode.World;
            current = id;
            BuildLabels(theme, ArenaStartMenuWindow.ResolveZoneDisplayName);
            HighlightCurrent();
        }

        public void BindPickupRange(string zoneId, Transform player, Camera camera)
        {
            raycastTarget = false;
            mode = Mode.Radius;
            current = zoneId;
            trackedPlayer = player;
            worldCamera = camera;
            SetVerticesDirty();
        }

        bool ShowRadius => worldCamera && (trackedPlayer || control && control.Hunting);
        Vector2 RadiusCenter => trackedPlayer ? (Vector2)trackedPlayer.position : control.HuntCenter;

        public void BindLocal(ArenaMockZoneManager.ZoneEntry zone, Transform player,
            Vector2[] exits, int count, System.Func<int, (Vector2 position, bool alive, bool boss, bool ice)> getMob)
        {
            raycastTarget = false;
            mode = Mode.Local;
            current = zone.zoneId;
            trackedPlayer = player;
            mobCount = count;
            mobAt = getMob;
            ReadTerrain(zone);
            exitPositions.AddRange(exits);
            SetVerticesDirty();
        }

        private void BuildLabels(ArenaUiTheme theme, System.Func<string, string> nameOf)
        {
            hasBackdrop = theme != null && theme.worldMapSprite != null;
            if (mode == Mode.World)
            {
                foreach (var place in Places)
                {
                    string displayName = nameOf(place.id);
                    var pill = ArenaUiStyle.CreateRect("RegionPill", transform).gameObject.AddComponent<Image>();
                    pill.color = new Color(0.09f, 0.08f, 0.12f, 0.80f);
                    pill.raycastTarget = false;
                    var prt = pill.rectTransform;
                    prt.anchorMin = prt.anchorMax = new Vector2(place.x, place.y);
                    prt.anchoredPosition = Vector2.up * 20f;
                    var label = ArenaUiStyle.CreateText("Region", prt, theme, displayName,
                        12.5f, Light, TextAlignmentOptions.Center, bold: true, outlined: true);
                    label.raycastTarget = false;
                    float w = Mathf.Clamp(label.GetPreferredValues(displayName).x + 14f, 84f, 152f);
                    prt.sizeDelta = new Vector2(w, 20f);
                    ArenaUiStyle.Stretch(label.rectTransform, 4f, 1f, 4f, 1f);
                    labels.Add(label);
                }
            }
        }

        private void HighlightCurrent()
        {
            for (int i = 0; i < labels.Count; i++)
                labels[i].color = current == Places[i].id ? Gold : Light;
            SetVerticesDirty();
        }

        private void RefreshZone()
        {
            current = zones.CurrentZoneId;
            if (mode == Mode.World) HighlightCurrent();
            if (mode == Mode.Local) ReadTerrain(zones.FindZone(current));
            SetVerticesDirty();
        }

        private void ReadTerrain(ArenaMockZoneManager.ZoneEntry zone)
        {
            platforms.Clear();
            if (zone?.cameraBounds == null) return;
            bounds = zone.cameraBounds.bounds;
            // Frame the playable tiers without the sky and underground camera margins.
            float low = zone.defaultEntryPos.y, high = low;
            foreach (var surface in zone.mapRoot.GetComponentsInChildren<BambooProbeSurface>())
                foreach (var collider in surface.GetComponents<Collider2D>())
                {
                    if (collider.isTrigger || !collider.enabled) continue;
                    var floor = collider.bounds;
                    float top = floor.max.y;
                    if (floor.size.x < 1 || top < bounds.min.y || top > bounds.max.y) continue;
                    platforms.Add(floor);
                    low = Mathf.Min(low, top);
                    high = Mathf.Max(high, top);
                }
            bounds.center = new Vector3(bounds.center.x, (low + high) * .5f + .5f);
            bounds.size = new Vector3(bounds.size.x, Mathf.Max(6, high - low + 3));
            exitPositions.Clear();
            if (interactables != null && interactables.Anchors != null)
            {
                var anchors = interactables.Anchors;
                for (int i = 0; i < anchors.Count; i++)
                {
                    var a = anchors[i];
                    if (a != null && a.kind == WorldInteractableKind.EdgeExit && a.zoneId == current && a.anchor != null)
                        exitPositions.Add(a.anchor.position);
                }
            }
            npcPositions.Clear();
            if (zone.npcPlacements != null)
            {
                for (int i = 0; i < zone.npcPlacements.Length; i++)
                    npcPositions.Add(zone.npcPlacements[i].position);
            }
        }

        private void LateUpdate()
        {
            if (zones == null && !trackedPlayer) return;
            if (mode == Mode.Radius)
            {
                if (worldCamera == null) worldCamera = Camera.main;
                bool shouldDraw = ShowRadius;
                Vector2 center = shouldDraw ? RadiusCenter : Vector2.zero;
                Vector3 camPos = shouldDraw ? worldCamera.transform.position : Vector3.zero;
                float camOrtho = shouldDraw ? worldCamera.orthographicSize : 0f;
                Vector2 rectSize = rectTransform.rect.size;
                if (shouldDraw != lastRadiusDrawn ||
                    (shouldDraw && ((center - lastRadiusCenter).sqrMagnitude > 0.0001f ||
                                    (camPos - lastCamPos).sqrMagnitude > 0.0001f ||
                                    Mathf.Abs(camOrtho - lastCamOrtho) > 0.0005f ||
                                    (rectSize - lastRectSize).sqrMagnitude > 0.25f)))
                {
                    lastRadiusDrawn = shouldDraw;
                    lastRadiusCenter = center;
                    lastCamPos = camPos;
                    lastCamOrtho = camOrtho;
                    lastRectSize = rectSize;
                    SetVerticesDirty();
                }
                return;
            }
            if (zones && current != zones.CurrentZoneId) RefreshZone();
            if (mode == Mode.World || Time.unscaledTime < refreshAt) return;
            refreshAt = Time.unscaledTime + .12f;
            SetVerticesDirty();
        }

        private static void Segment(VertexHelper vh, Vector2 a, Vector2 b, float thickness, Color32 color)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) return;
            Vector2 n = new Vector2(-d.y, d.x) * (thickness * 0.5f / len);
            int i = vh.currentVertCount;
            vh.AddVert(a - n, color, Vector2.zero);
            vh.AddVert(a + n, color, Vector2.zero);
            vh.AddVert(b + n, color, Vector2.zero);
            vh.AddVert(b - n, color, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        private static void Box(VertexHelper vh, Vector2 center, float w, float h, Color32 color)
        {
            int i = vh.currentVertCount;
            Vector2 half = new(w / 2, h / 2);
            vh.AddVert(center - half, color, Vector2.zero);
            vh.AddVert(center + new Vector2(-half.x, half.y), color, Vector2.zero);
            vh.AddVert(center + half, color, Vector2.zero);
            vh.AddVert(center + new Vector2(half.x, -half.y), color, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        private static void Diamond(VertexHelper vh, Vector2 p, int radius, Color32 color)
        {
            for (int i = -radius; i <= radius; i += 2)
                Box(vh, p + Vector2.up * i, 2 * (radius - Mathf.Abs(i) + 1), 2, color);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (current == null || mode == Mode.Local && !motor && !trackedPlayer) return;
            var r = rectTransform.rect;
            if (mode == Mode.Radius)
            {
                if (!ShowRadius) return;
                var pos = worldCamera.WorldToViewportPoint(RadiusCenter);
                var center = r.min + Vector2.Scale(r.size, pos);
                // The ring shows where to seek loot. Actual pickup still requires reaching it.
                const float range = BambooProbeInput.HuntRadius;
                float radius = r.height * range / (2f * worldCamera.orthographicSize);
                if (radius < 4f) return;

                const int dashCount = 48;
                const float dashFraction = 0.38f;
                const float thickness = 1.25f;
                float stepAngle = Mathf.PI * 2f / dashCount;
                float arcSpan = stepAngle * dashFraction;
                for (int i = 0; i < dashCount; i++)
                {
                    float a0 = i * stepAngle;
                    float a1 = a0 + arcSpan;
                    Vector2 p0 = center + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius;
                    Vector2 p1 = center + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radius;
                    Segment(vh, p0, p1, thickness, RadiusDashColor);
                }

                float innerR = Mathf.Max(2f, radius - 3.5f);
                for (int k = 0; k < 4; k++)
                {
                    float a = k * (Mathf.PI * 0.5f);
                    Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    Segment(vh, center + dir * innerR, center + dir * radius, thickness, RadiusTickColor);
                }

                Segment(vh, center + Vector2.left * 3f, center + Vector2.right * 3f, 1f, RadiusCenterColor);
                Segment(vh, center + Vector2.down * 3f, center + Vector2.up * 3f, 1f, RadiusCenterColor);
                return;
            }
            if (hasBackdrop)
            {
                // Thin border frame around the illustrated world map backdrop.
                Box(vh, new Vector2(r.center.x, r.yMax - 1.5f), r.width, 3f, Ink);
                Box(vh, new Vector2(r.center.x, r.yMin + 1.5f), r.width, 3f, Ink);
                Box(vh, new Vector2(r.xMin + 1.5f, r.center.y), 3f, r.height, Ink);
                Box(vh, new Vector2(r.xMax - 1.5f, r.center.y), 3f, r.height, Ink);
            }
            else
            {
                Box(vh, r.center, r.width, r.height, Ink);
                if (mode == Mode.Local)
                {
                    Box(vh, r.center, r.width - 2f, r.height - 2f, new Color32(198, 166, 98, 195));
                    Box(vh, r.center, r.width - 4f, r.height - 4f, new Color32(18, 32, 38, 232));
                }
                else
                {
                    Box(vh, r.center, r.width - 3f, r.height - 3f, new Color32(31, 52, 57, 236));
                }
            }
            if (mode == Mode.World) DrawWorld(vh, r);
            else DrawLocal(vh, r);
        }

        private void DrawWorld(VertexHelper vh, Rect r)
        {
            Vector2 Point(float x, float y) => r.min + Vector2.Scale(new Vector2(x, y), r.size);
            if (!hasBackdrop)
            {
                // Layered ridge silhouettes, distant sun and a river dividing the valley.
                Diamond(vh, Point(.884f, .77f), 18, new Color32(223, 145, 97, 255));
                for (int i = 0; i < 152; i++)
                {
                    float x = (i + .5f) / 152;
                    float ridge = .48f + Mathf.PingPong(x * 3.8f, .32f) + .065f * Mathf.Sin(i * .87f);
                    float hills = .21f + Mathf.PingPong(x * 2.7f, .24f) + .025f * Mathf.Cos(i * .6f);
                    float w = r.width / 152 + .2f;
                    Box(vh, Point(x, ridge / 2), w, ridge * r.height, new Color32(55, 83, 79, 255));
                    Box(vh, Point(x, hills / 2), w, hills * r.height, new Color32(40, 68, 60, 255));
                    Box(vh, Point(x, .09f + .05f * Mathf.Sin(i * .12f)), w, 7, new Color32(59, 114, 125, 255));
                }
            }
            for (int i = 0; i < Places.Length; i++)
            {
                var place = Places[i];
                Vector2 p = Point(place.x, place.y);
                if (i != 0)
                {
                    var from = Places[i == 7 ? 1 : i - 1];
                    var start = Point(from.x, from.y);
                    int n = Mathf.CeilToInt(Vector2.Distance(start, p) / 9f);
                    for (int j = 1; j < n; j++)
                    {
                        var dot = Vector2.Lerp(start, p, (float)j / n);
                        Box(vh, dot, 5f, 5f, Ink);
                        Box(vh, dot, 3f, 3f, i == 7 ? Color.cyan : Light);
                    }
                }
                bool here = current == place.id;
                if (here) Diamond(vh, p, 14, new Color32(255, 218, 97, 90));
                Diamond(vh, p, here ? 11 : 7, Ink);
                Diamond(vh, p, here ? 8 : 5, here ? Gold : Light);
                if (here) Diamond(vh, p, 3, Ink);
            }
        }

        private void DrawLocal(VertexHelper vh, Rect r)
        {
            if (bounds.size.x <= 0 || bounds.size.y <= 0) return;
            Vector2 Project(Vector2 p) => new(
                Mathf.Lerp(r.xMin + 7, r.xMax - 7, Mathf.InverseLerp(bounds.min.x, bounds.max.x, p.x)),
                Mathf.Lerp(r.yMin + 6, r.yMax - 9, Mathf.InverseLerp(bounds.min.y, bounds.max.y, p.y)));
            for (int i = 0; i < platforms.Count; i++)
            {
                var floor = platforms[i];
                Vector2 a = Project(new Vector2(floor.min.x, floor.max.y)), b = Project(floor.max);
                if (b.x <= a.x) continue;
                Vector2 mid = (a + b) * 0.5f;
                float w = Mathf.Max(2f, b.x - a.x);
                Box(vh, mid + Vector2.down * 1.1f, w, 1.4f, new Color32(10, 16, 20, 220));
                Box(vh, mid, w, 1.8f, new Color32(188, 204, 170, 245));
            }
            for (int i = 0; i < exitPositions.Count; i++)
            {
                var ep = Project(exitPositions[i]) + Vector2.up * 4f;
                Diamond(vh, ep, 4, Ink);
                Diamond(vh, ep, 3, new Color32(96, 232, 246, 255));
            }
            for (int i = 0; i < npcPositions.Count; i++)
            {
                var np = Project(npcPositions[i]) + Vector2.up * 4f;
                Box(vh, np, 6f, 7f, Ink);
                Box(vh, np, 4f, 5f, new Color32(106, 242, 152, 255));
            }
            int count = mobAt != null ? mobCount : combat.Mobs?.Length ?? 0;
            for (int i = 0; i < count; i++)
            {
                bool boss, ice;
                Vector2 point;
                if (mobAt != null)
                {
                    var sample = mobAt(i);
                    if (!sample.alive) continue;
                    point = sample.position;
                    boss = sample.boss;
                    ice = sample.ice;
                }
                else
                {
                    var m = combat.Mobs[i];
                    if (m == null || m.hp <= 0 || m.view == null) continue;
                    point = m.position;
                    boss = m.view.Definition.boss;
                    ice = m.element == BambooProbeCombatSession.MobElement.Ice;
                }
                Color32 tint = ice ? new Color32(71, 179, 255, 255) : new Color32(255, 86, 54, 255);
                var pos = Project(point) + Vector2.up * 4f;
                int size = boss ? 7 : r.width < 300 ? 3 : 4;
                if (boss) Box(vh, pos, size + 4, size + 4, Gold);
                Box(vh, pos, size + 2, size + 2, Ink);
                Box(vh, pos, size, size, tint);
            }
            var player = Project(trackedPlayer ? (Vector2)trackedPlayer.position : motor.Position) + Vector2.up * 5f;
            Diamond(vh, player, 6, Ink);
            Diamond(vh, player, 4, Gold);
            Box(vh, player, 2f, 2f, Ink);
        }
    }
}
