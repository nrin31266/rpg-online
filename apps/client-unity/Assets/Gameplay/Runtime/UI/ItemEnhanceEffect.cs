using System;
using UnityEngine;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    public readonly struct ItemEnhanceCometSpec
    {
        public readonly float phaseOffset;
        public readonly int tierIndex;

        public ItemEnhanceCometSpec(float phaseOffset, int tierIndex)
        {
            this.phaseOffset = phaseOffset;
            this.tierIndex = tierIndex;
        }
    }

    public static class ItemEnhancePalette
    {
        private static readonly Color32[] BackdropFills =
        {
            new Color32(0, 0, 0, 0),       // +0 (unused)
            new Color32(13, 37, 61, 199),  // +1 Blue (#0D253D, a=0.78)
            new Color32(15, 45, 74, 214),  // +2 Blue (#0F2D4A, a=0.84)
            new Color32(11, 51, 24, 209),  // +3 Green (#0B3318, a=0.82)
            new Color32(13, 66, 30, 224),  // +4 Green (#0D421E, a=0.88)
            new Color32(62, 29, 5, 214),   // +5 Orange/Gold (#3E1D05, a=0.84)
            new Color32(79, 37, 6, 224),   // +6 Orange/Gold (#4F2506, a=0.88)
            new Color32(58, 10, 71, 224),  // +7 Violet (#3A0A47, a=0.88)
            new Color32(84, 10, 22, 235),  // +8+ Crimson (#540A16, a=0.92)
        };

        private static readonly Color32[] LabelAccents =
        {
            new Color32(255, 224, 143, 255), // +0
            new Color32(150, 220, 255, 255), // +1..+2 Blue
            new Color32(142, 255, 164, 255), // +3..+4 Green
            new Color32(255, 210, 117, 255), // +5..+6 Orange/Gold
            new Color32(240, 166, 255, 255), // +7 Violet
            new Color32(255, 143, 154, 255), // +8+ Crimson
        };

        private static readonly Color32[][] CometGradients =
        {
            // Tier 0 (Blue, +1..+2)
            new[]
            {
                Hex(0x48B8FF), Hex(0x2B98F0), Hex(0x197AD6),
                Hex(0x0E60B8), Hex(0x084994), Hex(0x05336B)
            },
            // Tier 1 (Green, +3..+4)
            new[]
            {
                Hex(0x38F056), Hex(0x24D442), Hex(0x16B532),
                Hex(0x0E9624), Hex(0x087518), Hex(0x04540F)
            },
            // Tier 2 (Orange/Gold, +5..+6)
            new[]
            {
                Hex(0xFFA524), Hex(0xEB8B12), Hex(0xD47306),
                Hex(0xBA5D02), Hex(0x9E4A00), Hex(0x803700)
            },
            // Tier 3 (Violet, +7)
            new[]
            {
                Hex(0xE04DFF), Hex(0xC82EF0), Hex(0xAE18D6),
                Hex(0x930CB8), Hex(0x780599), Hex(0x5E007A)
            },
            // Tier 4 (Crimson, +8+)
            new[]
            {
                Hex(0xFF334B), Hex(0xE81C34), Hex(0xCE1026),
                Hex(0xB3081C), Hex(0x960313), Hex(0x7A000D)
            }
        };

        private static readonly ItemEnhanceCometSpec[][] CometsByLevel =
        {
            Array.Empty<ItemEnhanceCometSpec>(),
            new[] { new ItemEnhanceCometSpec(0.00f, 0) }, // +1
            new[] { new ItemEnhanceCometSpec(0.00f, 0), new ItemEnhanceCometSpec(0.50f, 0) }, // +2
            new[] { new ItemEnhanceCometSpec(0.00f, 1), new ItemEnhanceCometSpec(0.50f, 0) }, // +3
            new[] { new ItemEnhanceCometSpec(0.00f, 1), new ItemEnhanceCometSpec(0.25f, 1), new ItemEnhanceCometSpec(0.50f, 1) }, // +4
            new[] { new ItemEnhanceCometSpec(0.00f, 2), new ItemEnhanceCometSpec(0.50f, 1) }, // +5
            new[] { new ItemEnhanceCometSpec(0.00f, 2), new ItemEnhanceCometSpec(0.25f, 2), new ItemEnhanceCometSpec(0.50f, 2) }, // +6
            new[] { new ItemEnhanceCometSpec(0.00f, 3), new ItemEnhanceCometSpec(0.25f, 3), new ItemEnhanceCometSpec(0.50f, 3), new ItemEnhanceCometSpec(0.75f, 2) }, // +7
            new[] { new ItemEnhanceCometSpec(0.00f, 4), new ItemEnhanceCometSpec(0.25f, 4), new ItemEnhanceCometSpec(0.50f, 4), new ItemEnhanceCometSpec(0.75f, 4) }, // +8+
        };

        private static Color32 Hex(uint rgb)
            => new Color32((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF), 255);

        public static Color GetBackdropFillColor(int enhanceLevel)
        {
            int idx = Mathf.Clamp(enhanceLevel, 0, BackdropFills.Length - 1);
            return BackdropFills[idx];
        }

        public static int GetPrimaryTierIndex(int enhanceLevel)
        {
            if (enhanceLevel <= 0) return -1;
            if (enhanceLevel <= 2) return 0;
            if (enhanceLevel <= 4) return 1;
            if (enhanceLevel <= 6) return 2;
            if (enhanceLevel == 7) return 3;
            return 4;
        }

        public static Color GetLabelAccentColor(int enhanceLevel)
        {
            int tier = GetPrimaryTierIndex(enhanceLevel);
            return LabelAccents[tier < 0 ? 0 : tier + 1];
        }

        public static ItemEnhanceCometSpec[] GetComets(int enhanceLevel)
        {
            if (enhanceLevel <= 0) return CometsByLevel[0];
            int idx = Mathf.Clamp(enhanceLevel, 1, CometsByLevel.Length - 1);
            return CometsByLevel[idx];
        }

        public static Color32[] GetTrailGradient(int tierIndex)
        {
            int idx = Mathf.Clamp(tierIndex, 0, CometGradients.Length - 1);
            return CometGradients[idx];
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ItemEnhanceOrbitGraphic : MaskableGraphic
    {
        private int enhanceLevel;
        private int slotIndex;
        private int lastTick = -1;
        private readonly UIVertex[] quad = new UIVertex[4];

        public int EnhanceLevel => enhanceLevel;
        public int CometCount => ItemEnhancePalette.GetComets(enhanceLevel).Length;

        public void SetState(int level, int slotIdx = 0)
        {
            int clamped = Mathf.Max(0, level);
            bool shouldEnable = clamped > 0;
            if (clamped == enhanceLevel && slotIdx == slotIndex && enabled == shouldEnable)
                return;
            enhanceLevel = clamped;
            slotIndex = slotIdx;
            raycastTarget = false;
            enabled = shouldEnable;
            lastTick = -1;
            if (shouldEnable) SetVerticesDirty();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            lastTick = -1;
        }

        private void Update()
        {
            if (enhanceLevel <= 0 || canvasRenderer.cull) return;
            int tick = Mathf.FloorToInt(Time.unscaledTime * 20f);
            if (tick != lastTick)
            {
                lastTick = tick;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (enhanceLevel <= 0) return;

            var comets = ItemEnhancePalette.GetComets(enhanceLevel);
            if (comets.Length == 0) return;

            Rect r = GetPixelAdjustedRect();
            const float pad = 1.5f;
            float xMin = r.xMin + pad;
            float xMax = r.xMax - pad;
            float yMin = r.yMin + pad;
            float yMax = r.yMax - pad;
            float w = xMax - xMin;
            float h = yMax - yMin;
            if (w <= 2f || h <= 2f) return;

            float perimeter = 2f * (w + h);
            float sizeScale = Mathf.Clamp(Mathf.Min(w, h) / 40f, 0.85f, 1.8f);
            float stepDist = 2.8f * sizeScale;
            float baseHeadU = Time.unscaledTime * 0.28f + slotIndex * 0.07f;

            for (int c = 0; c < comets.Length; c++)
            {
                var spec = comets[c];
                var grad = ItemEnhancePalette.GetTrailGradient(spec.tierIndex);
                float cometHeadU = baseHeadU + spec.phaseOffset;

                for (int s = grad.Length - 1; s >= 0; s--)
                {
                    float u = cometHeadU - (s * stepDist) / perimeter;
                    Vector2 center = SamplePerimeter(xMin, xMax, yMin, yMax, w, h, perimeter, u);
                    float half = (s == 0 ? 1.7f : Mathf.Lerp(1.25f, 0.8f, (s - 1) / 4f)) * sizeScale;
                    AddSquareDot(vh, center, half, grad[s]);
                }
            }
        }

        private static Vector2 SamplePerimeter(float xMin, float xMax, float yMin, float yMax, float w, float h, float perimeter, float u)
        {
            float d = Mathf.Repeat(u, 1f) * perimeter;
            if (d < w) return new Vector2(xMin + d, yMax);
            d -= w;
            if (d < h) return new Vector2(xMax, yMax - d);
            d -= h;
            if (d < w) return new Vector2(xMax - d, yMin);
            d -= w;
            return new Vector2(xMin, yMin + d);
        }

        private void AddSquareDot(VertexHelper vh, Vector2 center, float half, Color32 col)
        {
            var v = UIVertex.simpleVert;
            v.color = col;
            v.position = new Vector3(center.x - half, center.y - half, 0f);
            quad[0] = v;
            v.position = new Vector3(center.x - half, center.y + half, 0f);
            quad[1] = v;
            v.position = new Vector3(center.x + half, center.y + half, 0f);
            quad[2] = v;
            v.position = new Vector3(center.x + half, center.y - half, 0f);
            quad[3] = v;
            vh.AddUIVertexQuad(quad);
        }
    }

    public static class ItemEnhanceSlotVisual
    {
        public static void CreateBackdropLayers(Transform parent, float inset, out Image bgFill)
        {
            bgFill = ArenaUiStyle.CreateRect("EnhanceBgFill", parent).gameObject.AddComponent<Image>();
            ArenaUiStyle.Stretch(bgFill.rectTransform, inset, inset, inset, inset);
            bgFill.raycastTarget = false;
            bgFill.enabled = false;
        }

        public static ItemEnhanceOrbitGraphic CreateOrbitLayer(Transform parent, float inset)
        {
            var rect = ArenaUiStyle.CreateRect("EnhanceOrbit", parent);
            ArenaUiStyle.Stretch(rect, inset, inset, inset, inset);
            var orbit = rect.gameObject.AddComponent<ItemEnhanceOrbitGraphic>();
            orbit.raycastTarget = false;
            orbit.SetState(0, 0);
            return orbit;
        }

        public static void Apply(Image bgFill, ItemEnhanceOrbitGraphic orbit, bool isEquipment, int enhanceLevel, int slotIndex = 0)
        {
            bool hasEnhance = isEquipment && enhanceLevel > 0;
            if (bgFill != null)
            {
                bgFill.enabled = hasEnhance;
                if (hasEnhance)
                    bgFill.color = ItemEnhancePalette.GetBackdropFillColor(enhanceLevel);
            }
            if (orbit != null)
            {
                orbit.SetState(hasEnhance ? enhanceLevel : 0, slotIndex);
            }
        }
    }
}
