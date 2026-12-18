using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Combat = HuyenLo.Probes.BambooProbeCombatSession;

namespace HuyenLo.Probes.Network
{
    // Render only the local view. The server still resolves visibility, targets and damage.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DevGeometry : MaskableGraphic
    {
        OnlineZone zone;
        Camera view;
        OnlinePreferences options;
        BambooProbeMobDefinition[] definitions;
        MobSample[] samples;
        Collider2D[] surfaces;
        Vector2 owner;
        int skill, focus;

        internal void Bind(OnlineZone map, Camera camera, OnlinePreferences preferences,
            BambooProbeMobDefinition[] species, MobSample[] mobs)
        {
            raycastTarget = false;
            zone = map;
            view = camera;
            options = preferences;
            samples = mobs;
            definitions = species;
            surfaces = map.GetComponentsInChildren<Collider2D>()
                .Where(c => c.TryGetComponent<BambooProbeSurface>(out _)).ToArray();
        }

        internal void Draw(Vector2 feet, int selected, int target)
        {
            owner = feet + Vector2.up * .8f;
            skill = selected;
            focus = target;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!zone || !view) return;
            var frame = rectTransform.rect;
            float scale = frame.height / (2 * view.orthographicSize);
            Vector2 center = view.transform.position;
            void Line(Vector2 from, Vector2 to, Color32 tint)
            {
                int start = mesh.currentVertCount;
                if (start >= 64000) return;
                Vector2 a = frame.center + (from - center) * scale;
                Vector2 b = frame.center + (to - center) * scale;
                var normal = Vector2.Perpendicular(b - a).normalized * .85f;
                mesh.AddVert(a - normal, tint, Vector2.zero);
                mesh.AddVert(a + normal, tint, Vector2.zero);
                mesh.AddVert(b + normal, tint, Vector2.zero);
                mesh.AddVert(b - normal, tint, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start, start + 2, start + 3);
            }
            void Box(Vector2 min, Vector2 max, Color tint)
            {
                var tl = new Vector2(min.x, max.y);
                var br = new Vector2(max.x, min.y);
                Line(min, tl, tint); Line(tl, max, tint); Line(max, br, tint); Line(br, min, tint);
            }
            void Ring(Vector2 origin, Vector2 radii, float height, Color tint)
            {
                var last = origin + Vector2.right * radii.x;
                for (int i = 1; i <= 64; i++)
                {
                    float a = i * Mathf.PI / 32;
                    var point = origin + new Vector2(Mathf.Cos(a) * radii.x,
                        Mathf.Clamp(Mathf.Sin(a) * radii.y, -height, height));
                    Line(last, point, tint);
                    last = point;
                }
            }
            if (options.colliders)
                foreach (var c in surfaces)
                {
                    if (!c || !c.enabled) continue;
                    var b = c.bounds;
                    if (Mathf.Abs(b.center.x - center.x) <= b.extents.x + view.orthographicSize * view.aspect)
                        Box(b.min, b.max, c.usedByEffector ? Color.cyan : Color.green);
                }
            if (options.ranges && (uint)skill < Combat.Skills.Length)
            {
                var spec = Combat.Skills[skill];
                Ring(owner, Vector2.one * spec.range, Combat.SkillVerticalLimit(skill), Color.yellow);
                if (spec.cap > 1 && (uint)focus < samples.Length && samples[focus].hp > 0)
                    Ring(samples[focus].position + Vector2.up * .8f, Combat.SplashRadii, Combat.SplashRadii.y, Color.magenta);
            }
            if (!options.detection) return;
            for (int i = 0; i < samples.Length; i++)
            {
                var def = definitions[i];
                if (samples[i].hp <= 0 || !def || def.boss || def.dummy) continue;
                var spawn = zone.mobs[i];
                float y = def.flying ? 2.6f : .12f;
                float x = OnlineZone.DetectionX;
                Box(new Vector2(Mathf.Max(spawn.walkX.x, spawn.home.x - x), spawn.home.y - y),
                    new Vector2(Mathf.Min(spawn.walkX.y, spawn.home.x + x), spawn.home.y + y), new Color(1, .38f, .15f));
            }
        }
    }
}
