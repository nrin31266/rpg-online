using System;
using UnityEngine;

namespace HuyenLo.Probes.Presentation
{
    /// <summary>
    /// Pooled procedural code-based 2D VFX presenter for player level-up, HP/MP heal,
    /// portal warp, and quest completion / chest sparkles. Anchored at scene world root.
    /// </summary>
    public sealed class ArenaFeedbackFxPresenter : MonoBehaviour
    {
        private const int PoolSize = 10;
        private const int RingSegments = 28;
        private const int SparkleCount = 6;

        private sealed class ActiveFx
        {
            public GameObject root;
            public SpriteRenderer spriteFx;
            public Sprite[] frames;
            public bool usesSpriteFrames;
            public bool mist;
            public LineRenderer outerRing;
            public LineRenderer innerRing;
            public SpriteRenderer coreGlow;
            public SpriteRenderer[] sparkles;
            public Vector2[] sparkleDirs;
            public Vector3 origin;
            public Transform followTarget;
            public Vector3 localOffset;
            public Color primaryColor;
            public Color secondaryColor;
            public float startRadius;
            public float endRadius;
            public float riseHeight;
            public float elapsed;
            public float duration;
            public bool active;
        }

        [SerializeField] private Material spriteMaterial;

        [Header("NSO Feedback FX Frames (optional, procedural fallback if empty)")]
        [SerializeField] private Sprite[] levelUpFrames;
        [SerializeField] private Sprite[] healFrames;
        [SerializeField] private Sprite[] mpFrames;
        [SerializeField] private Sprite[] questSparkleFrames;

        private readonly ActiveFx[] pool = new ActiveFx[PoolSize];
        private Transform fxRoot;
        private Sprite glowSprite;
        private Sprite starSprite;
        private Material fallbackLineMaterial;

        public bool HasProceduralFx => true;
        public int ActiveCount { get; private set; }
        public string LastPlayedFxName { get; private set; }

        // Keep the authored frames through scene unload without copying the player,
        // the simulation or the live effect pool. Activate a clone in each new zone.
        public ArenaFeedbackFxPresenter CreateTemplate(Transform parent)
        {
            var host = new GameObject("FeedbackTemplate");
            host.SetActive(false);
            host.transform.SetParent(parent, false);
            var copy = host.AddComponent<ArenaFeedbackFxPresenter>();
            copy.spriteMaterial = spriteMaterial;
            copy.levelUpFrames = levelUpFrames;
            copy.healFrames = healFrames;
            copy.mpFrames = mpFrames;
            copy.questSparkleFrames = questSparkleFrames;
            return copy;
        }

        private void Awake()
        {
            EnsurePool();
        }

        private void OnDestroy()
        {
            if (fxRoot != null)
                Destroy(fxRoot.gameObject);
            if (glowSprite != null)
            {
                if (glowSprite.texture != null) Destroy(glowSprite.texture);
                Destroy(glowSprite);
            }
            if (starSprite != null)
            {
                if (starSprite.texture != null) Destroy(starSprite.texture);
                Destroy(starSprite);
            }
            if (fallbackLineMaterial != null)
                Destroy(fallbackLineMaterial);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            int live = 0;
            for (int i = 0; i < PoolSize; i++)
            {
                var fx = pool[i];
                if (fx == null || !fx.active || fx.root == null) continue;

                fx.elapsed += dt;
                if (fx.elapsed >= fx.duration)
                {
                    fx.active = false;
                    fx.followTarget = null;
                    fx.root.SetActive(false);
                    continue;
                }

                if (fx.followTarget != null)
                    fx.origin = fx.followTarget.position + fx.localOffset;

                float u = Mathf.Clamp01(fx.elapsed / fx.duration);
                if (fx.usesSpriteFrames && fx.frames != null && fx.frames.Length > 0 && fx.spriteFx != null)
                {
                    fx.root.transform.position = fx.origin;
                    int frameIdx = Mathf.Clamp(Mathf.FloorToInt(u * fx.frames.Length), 0, fx.frames.Length - 1);
                    fx.spriteFx.sprite = fx.frames[frameIdx];
                    float fadeIn = u < 0.12f ? Mathf.Clamp01(u / 0.12f) : 1f;
                    float fadeOut = u > 0.78f ? Mathf.Clamp01((1f - u) / 0.22f) : 1f;
                    fx.spriteFx.color = new Color(1f, 1f, 1f, fadeIn * fadeOut);
                    live++;
                    continue;
                }

                float easeOut = 1f - (1f - u) * (1f - u);
                float alpha = u < 0.2f ? u / 0.2f : Mathf.Clamp01(1f - (u - 0.2f) / 0.8f);

                float rOuter = Mathf.Lerp(fx.startRadius, fx.endRadius, easeOut);
                float rInner = Mathf.Lerp(fx.startRadius * 0.55f, fx.endRadius * 0.72f, u);
                Vector3 center = fx.origin + new Vector3(0f, fx.riseHeight * easeOut, -0.05f);
                fx.root.transform.position = center;

                Color cOuter = fx.primaryColor;
                cOuter.a *= alpha;
                Color cInner = fx.secondaryColor;
                cInner.a *= alpha * 0.9f;

                UpdateRing(fx.outerRing, rOuter, cOuter);
                UpdateRing(fx.innerRing, rInner, cInner);

                if (fx.coreGlow != null)
                {
                    Color cg = fx.secondaryColor;
                    cg.a = alpha * 0.45f;
                    fx.coreGlow.color = cg;
                    float gs = Mathf.Lerp(0.75f, 1.55f, easeOut);
                    fx.coreGlow.transform.localScale = new Vector3(gs, gs * 0.65f, 1f);
                }

                for (int s = 0; s < SparkleCount; s++)
                {
                    var sr = fx.sparkles[s];
                    if (sr == null) continue;
                    Vector2 d = fx.sparkleDirs[s];
                    float spread = Mathf.Lerp(0.15f, fx.endRadius * 0.95f, easeOut);
                    sr.transform.localPosition = new Vector3(d.x * spread, d.y * spread * 0.55f + fx.riseHeight * 0.45f * u, 0f);
                    // Overlapping soft puffs expand and drift up, then dissipate.
                    float ss = fx.mist ? Mathf.Lerp(.24f, .82f, easeOut) : Mathf.Lerp(0.85f, 0.25f, u);
                    sr.transform.localScale = new Vector3(ss, ss, 1f);
                    Color sc = Color.Lerp(fx.primaryColor, Color.white, 0.45f);
                    sc.a = fx.mist ? alpha * .74f : alpha;
                    sr.color = sc;
                }

                live++;
            }
            ActiveCount = live;
        }

        public void PlayMist(Vector3 feet) =>
            PlayBurst("fx_mist_step", feet, null, new Color(.53f, .74f, .74f, .7f),
                new Color(.94f, .99f, 1f), .12f, .76f, .65f, .36f);

        public void PlayLevelUp(Vector3 worldPos, Transform followTarget = null) =>
            PlayBurst("fx_level_up", worldPos, levelUpFrames, new Color(1.00f, 0.84f, 0.22f, 1f), new Color(1.00f, 0.96f, 0.65f, 1f), 0.35f, 1.85f, 1.15f, 0.72f, 0.76f, followTarget, -0.10f);

        public void PlayHeal(Vector3 worldPos, Transform followTarget = null) =>
            PlayBurst("fx_heal_aura", worldPos, healFrames, new Color(0.24f, 0.94f, 0.56f, 1f), new Color(0.72f, 1.00f, 0.82f, 1f), 0.30f, 1.35f, 0.70f, 0.68f, 0.95f, followTarget, -0.14f);

        public void PlayMp(Vector3 worldPos, Transform followTarget = null) =>
            PlayBurst("fx_mp_aura", worldPos, mpFrames, new Color(0.25f, 0.78f, 1f, 1f), new Color(0.74f, 0.94f, 1f, 1f), 0.30f, 1.35f, 0.65f, 0.60f, 0.95f, followTarget, -0.16f);

        public void PlayQuestSparkle(Vector3 worldPos, Transform followTarget = null) =>
            PlayBurst("fx_quest_sparkle", worldPos, questSparkleFrames, new Color(1.00f, 0.74f, 0.20f, 1f), new Color(1.00f, 0.94f, 0.55f, 1f), 0.28f, 1.55f, 0.85f, 0.72f, 0.90f, followTarget, -0.20f);

        private void PlayBurst(
            string fxName,
            Vector3 worldPos,
            Sprite[] frames,
            Color primaryColor,
            Color secondaryColor,
            float startRadius,
            float endRadius,
            float riseHeight,
            float duration,
            float spriteScale = 1.0f,
            Transform followTarget = null,
            float footOffsetY = 0.05f)
        {
            LastPlayedFxName = fxName;
            EnsurePool();

            ActiveFx chosen = pool[0];
            for (int i = 0; i < PoolSize; i++)
            {
                if (!pool[i].active)
                {
                    chosen = pool[i];
                    break;
                }
            }

            bool hasFrames = frames != null && frames.Length > 0;
            chosen.usesSpriteFrames = hasFrames;
            chosen.mist = fxName == "fx_mist_step";
            chosen.frames = frames;
            chosen.followTarget = followTarget;
            float resolvedOffsetY = hasFrames ? footOffsetY : Mathf.Max(0.05f, footOffsetY + 0.16f);
            chosen.localOffset = new Vector3(0f, resolvedOffsetY, 0f);
            chosen.origin = followTarget != null
                ? followTarget.position + chosen.localOffset
                : new Vector3(worldPos.x, worldPos.y + resolvedOffsetY, 0f);
            chosen.primaryColor = primaryColor;
            chosen.secondaryColor = secondaryColor;
            chosen.startRadius = startRadius;
            chosen.endRadius = endRadius;
            chosen.riseHeight = riseHeight;
            chosen.elapsed = 0f;
            chosen.duration = Mathf.Max(0.25f, duration);
            chosen.active = true;

            chosen.root.transform.position = chosen.origin;
            chosen.root.SetActive(true);

            if (chosen.spriteFx != null)
            {
                chosen.spriteFx.gameObject.SetActive(hasFrames);
                if (hasFrames)
                {
                    chosen.spriteFx.sprite = frames[0];
                    chosen.spriteFx.color = Color.white;
                    chosen.spriteFx.transform.localScale = new Vector3(spriteScale, spriteScale, 1f);
                }
            }
            if (chosen.outerRing != null) chosen.outerRing.gameObject.SetActive(!hasFrames && !chosen.mist);
            if (chosen.innerRing != null) chosen.innerRing.gameObject.SetActive(!hasFrames && !chosen.mist);
            if (chosen.coreGlow != null) chosen.coreGlow.gameObject.SetActive(!hasFrames);
            if (chosen.sparkles != null)
            {
                for (int s = 0; s < chosen.sparkles.Length; s++)
                {
                    var sparkle = chosen.sparkles[s];
                    if (sparkle == null) continue;
                    sparkle.sprite = chosen.mist ? glowSprite : starSprite;
                    sparkle.gameObject.SetActive(!hasFrames);
                }
            }

            if (!hasFrames)
            {
                UpdateRing(chosen.outerRing, startRadius, primaryColor);
                UpdateRing(chosen.innerRing, startRadius * 0.55f, secondaryColor);
            }
            ActiveCount++;
        }

        private static void UpdateRing(LineRenderer lr, float radius, Color color)
        {
            if (lr == null) return;
            lr.startColor = lr.endColor = color;
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = i * (2f * Mathf.PI / RingSegments);
                lr.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * 0.42f, 0f));
            }
        }

        private void EnsurePool()
        {
            if (fxRoot != null) return;
            EnsureSprites();

            var rootGo = new GameObject("ArenaFeedbackFxRoot");
            rootGo.transform.SetParent(null, false);
            rootGo.transform.position = Vector3.zero;
            rootGo.transform.rotation = Quaternion.identity;
            rootGo.transform.localScale = Vector3.one;
            fxRoot = rootGo.transform;

            Material mat = spriteMaterial != null ? spriteMaterial : EnsureFallbackMaterial();

            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject($"Fx_{i}");
                go.transform.SetParent(fxRoot, false);
                go.SetActive(false);

                var outer = CreateRingChild(go.transform, "OuterRing", 0.055f, 24, mat);
                var inner = CreateRingChild(go.transform, "InnerRing", 0.035f, 25, mat);

                var spriteFxGo = new GameObject("SpriteFx");
                spriteFxGo.transform.SetParent(go.transform, false);
                var spriteFxSr = spriteFxGo.AddComponent<SpriteRenderer>();
                spriteFxSr.sortingOrder = 160;
                spriteFxSr.sharedMaterial = mat;
                spriteFxGo.SetActive(false);

                var glowGo = new GameObject("Glow");
                glowGo.transform.SetParent(go.transform, false);
                var glowSr = glowGo.AddComponent<SpriteRenderer>();
                glowSr.sprite = glowSprite;
                glowSr.sortingOrder = 22;
                glowSr.sharedMaterial = mat;

                var sparkles = new SpriteRenderer[SparkleCount];
                var dirs = new Vector2[SparkleCount];
                for (int s = 0; s < SparkleCount; s++)
                {
                    float angle = (s * (2f * Mathf.PI / SparkleCount)) + (i * 0.35f);
                    dirs[s] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.65f + 0.55f).normalized;

                    var sGo = new GameObject($"Sparkle_{s}");
                    sGo.transform.SetParent(go.transform, false);
                    var sSr = sGo.AddComponent<SpriteRenderer>();
                    sSr.sprite = starSprite;
                    sSr.sortingOrder = 26;
                    sSr.sharedMaterial = mat;
                    sparkles[s] = sSr;
                }

                pool[i] = new ActiveFx
                {
                    root = go,
                    spriteFx = spriteFxSr,
                    outerRing = outer,
                    innerRing = inner,
                    coreGlow = glowSr,
                    sparkles = sparkles,
                    sparkleDirs = dirs
                };
            }
        }

        private static LineRenderer CreateRingChild(Transform parent, string name, float width, int sortingOrder, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = RingSegments;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.sortingOrder = sortingOrder;
            lr.sharedMaterial = mat;
            return lr;
        }

        private Material EnsureFallbackMaterial()
        {
            if (fallbackLineMaterial == null)
                fallbackLineMaterial = new Material(Shader.Find("Sprites/Default"));
            return fallbackLineMaterial;
        }

        private void EnsureSprites()
        {
            if (glowSprite == null)
            {
                var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
                for (int y = 0; y < 16; y++)
                {
                    for (int x = 0; x < 16; x++)
                    {
                        float dx = (x - 7.5f) / 7.5f;
                        float dy = (y - 7.5f) / 7.5f;
                        float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, d * d));
                    }
                }
                tex.Apply(false, true);
                glowSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 12f);
            }

            if (starSprite == null)
            {
                var tex = new Texture2D(9, 9, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                for (int y = 0; y < 9; y++)
                {
                    for (int x = 0; x < 9; x++)
                    {
                        int adx = Mathf.Abs(x - 4);
                        int ady = Mathf.Abs(y - 4);
                        bool cross = (adx == 0 && ady <= 3) || (ady == 0 && adx <= 3) || (adx <= 1 && ady <= 1);
                        float a = cross ? (adx == 0 && ady == 0 ? 1f : 0.85f) : 0f;
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                tex.Apply(false, true);
                starSprite = Sprite.Create(tex, new Rect(0, 0, 9, 9), new Vector2(0.5f, 0.5f), 36f);
            }
        }
    }
}
