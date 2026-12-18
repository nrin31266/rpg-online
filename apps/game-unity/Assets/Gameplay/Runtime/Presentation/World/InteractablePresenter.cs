using System;
using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Simulation;
using UnityEngine;

namespace HuyenLo.Probes.Presentation
{
    /// <summary>
    /// Renders world interactables (SafeAnchor, QuestProp, Chest, SpecialGate, EdgeExit)
    /// using verified NSO sprites with procedural fallbacks, plus high-craft code-based
    /// Boss141 special-skill mock VFX (Địa Chấn, Nham Thạch Rơi, Nham Trảo, Cuồng Mạch).
    /// Boss141's normal Basic attack uses its native sprite animation in Mob_141.asset.
    /// Anchored at scene world root so visuals never follow player transform movement.
    /// </summary>
    public sealed class InteractablePresenter : MonoBehaviour
    {
        private const int RingSegments = 40;
        private const int ConeSegments = 16;
        private const int MaxBossRings = 4;
        private const int MaxBursts = 6;
        private const int DebrisPerBurst = 8;
        private const int FissuresPerBurst = 6;
        private const int CuongMachEmberCount = 4;

        private sealed class AnchorVisual
        {
            public string id;
            public WorldInteractableKind kind;
            public Transform rootTransform;
            public SpriteRenderer pillarRenderer;
            public SpriteRenderer capRenderer;
            public LineRenderer groundRing;
            public Vector3 basePos;
            public bool usesSpriteAsset;
        }

        private enum BossBurstKind
        {
            GroundShockwave = 0,
            MeteorImpact = 1,
            ClawSlash = 2,
            CuongMachRoar = 3
        }

        private sealed class ProceduralBurst
        {
            public GameObject root;
            public LineRenderer ring;
            public LineRenderer secondaryRing;
            public LineRenderer[] arcs;
            public LineRenderer[] coreArcs;
            public LineRenderer[] fissures;
            public Vector2[] fissureDirs;
            public float[] fissureAngles;
            public SpriteRenderer flashDisc;
            public SpriteRenderer[] debris;
            public Vector2[] debrisDirs;
            public BossBurstKind kind;
            public Vector2 origin;
            public int facing;
            public float startRadius;
            public float endRadius;
            public Color primaryColor;
            public Color secondaryColor;
            public float elapsed;
            public float duration;
            public bool active;
        }

        [Header("Dependencies")]
        [SerializeField] private WorldInteractableSession interactableSession;
        [SerializeField] private BambooProbeCombatSession combatSession;
        [SerializeField] private QuestSession questSession;
        [SerializeField] private Material sharedMaterial;
        [SerializeField] private Material spriteMaterial;

        [Header("NSO World Prop Sprites (optional, procedural fallback if null)")]
        [SerializeField] private Sprite safeAnchorSprite;
        [SerializeField] private Sprite questPropSprite;
        [SerializeField] private Sprite sealPillarSprite;
        [SerializeField] private Sprite chestClosedSprite;
        [SerializeField] private Sprite chestOpenSprite;
        [SerializeField] private Sprite specialGateSprite;
        [SerializeField] private Sprite edgeSignSprite;

        private readonly List<AnchorVisual> visuals = new List<AnchorVisual>(12);
        private readonly LineRenderer[] bossRings = new LineRenderer[MaxBossRings];
        private readonly LineRenderer[] bossFillRings = new LineRenderer[MaxBossRings];
        private readonly SpriteRenderer[] bossFillDiscs = new SpriteRenderer[MaxBossRings];
        private readonly LineRenderer[] bossConeLines = new LineRenderer[MaxBossRings];
        private readonly SpriteRenderer[] bossConeFills = new SpriteRenderer[MaxBossRings];
        private readonly SpriteRenderer[] bossMeteorBoulders = new SpriteRenderer[3];
        private readonly SpriteRenderer[] bossMeteorFlames = new SpriteRenderer[3];
        private readonly SpriteRenderer[] bossMeteorShadows = new SpriteRenderer[3];
        private readonly ProceduralBurst[] bossBursts = new ProceduralBurst[MaxBursts];
        private LineRenderer cuongMachAuraRing;
        private LineRenderer cuongMachInnerRing;
        private readonly SpriteRenderer[] cuongMachEmbers = new SpriteRenderer[CuongMachEmberCount];

        private Transform visualRoot;
        private Sprite sharedQuadSprite;
        private Sprite rockDiscSprite;
        private Sprite glowDiscSprite;
        private Sprite telegraphFillDiscSprite;
        private Sprite telegraphConeFillSprite;
        private Sprite meteorFlameSprite;
        private Sprite meteorShadowSprite;
        private Texture2D sharedTexture;
        private Material fallbackLineMaterial;
        private int lastRegisteredCount = -1;
        private BambooProbeCombatSession subscribedCombat;
        private BambooProbeCamera cachedCamera;

        private static readonly AnimationCurve ClawWidthCurve = new AnimationCurve(
            new Keyframe(0f, 0.02f),
            new Keyframe(0.5f, 0.16f),
            new Keyframe(1f, 0.02f));

        private static readonly Color SafeAnchorColor = new Color(0.24f, 0.90f, 0.66f, 0.92f);
        private static readonly Color QuestPropColor = new Color(1.00f, 0.84f, 0.34f, 0.95f);
        private static readonly Color ChestClosedColor = new Color(1.00f, 0.77f, 0.24f, 0.95f);
        private static readonly Color ChestClaimedColor = new Color(0.48f, 0.44f, 0.36f, 0.65f);
        private static readonly Color GateLockedColor = new Color(0.95f, 0.24f, 0.30f, 0.90f);
        private static readonly Color GateOpenColor = new Color(0.24f, 0.88f, 0.62f, 0.45f);
        private static readonly Color EdgeSignPostColor = new Color(0.55f, 0.38f, 0.22f, 0.95f);
        private static readonly Color EdgeSignBoardColor = new Color(0.78f, 0.62f, 0.38f, 0.95f);

        private Material ActiveLineMaterial => sharedMaterial != null ? sharedMaterial : EnsureFallbackLineMaterial();
        private Material ActiveSpriteMaterial => spriteMaterial != null ? spriteMaterial : (sharedMaterial != null ? sharedMaterial : EnsureFallbackLineMaterial());

        public bool HasActiveBossTelegraphVisual { get; private set; }
        public int ActiveBossBurstCount { get; private set; }

        private void Awake()
        {
            ResolveDependencies();
            EnsureSharedAssets();
            EnsureBossVisualPool();
            SubscribeCombat();
            RebuildAnchorVisuals();
        }

        private void OnEnable()
        {
            ResolveDependencies();
            SubscribeCombat();
        }

        private void OnDisable()
        {
            UnsubscribeCombat();
        }

        private void OnDestroy()
        {
            UnsubscribeCombat();
            if (visualRoot != null) Destroy(visualRoot.gameObject);
            if (sharedQuadSprite != null) Destroy(sharedQuadSprite);
            if (sharedTexture != null) Destroy(sharedTexture);
            DestroyGeneratedSprite(rockDiscSprite);
            DestroyGeneratedSprite(glowDiscSprite);
            DestroyGeneratedSprite(telegraphFillDiscSprite);
            DestroyGeneratedSprite(telegraphConeFillSprite);
            DestroyGeneratedSprite(meteorFlameSprite);
            DestroyGeneratedSprite(meteorShadowSprite);
            if (fallbackLineMaterial != null) Destroy(fallbackLineMaterial);
        }

        private static void DestroyGeneratedSprite(Sprite sp)
        {
            if (sp == null) return;
            if (sp.texture != null) Destroy(sp.texture);
            Destroy(sp);
        }

        private void LateUpdate()
        {
            ResolveDependencies();
            SubscribeCombat();
            if (interactableSession != null && interactableSession.Anchors != null &&
                interactableSession.Anchors.Count != lastRegisteredCount)
            {
                RebuildAnchorVisuals();
            }

            UpdateAnchorVisuals();
            UpdateBossTelegraphs();
            UpdateBossCuongMachAura();
            UpdateBossBursts();
        }

        private void ResolveDependencies()
        {
            if (interactableSession == null)
                interactableSession = GetComponent<WorldInteractableSession>() ?? FindAnyObjectByType<WorldInteractableSession>();
            if (combatSession == null)
                combatSession = GetComponent<BambooProbeCombatSession>() ?? FindAnyObjectByType<BambooProbeCombatSession>();
            if (cachedCamera == null)
                cachedCamera = FindAnyObjectByType<BambooProbeCamera>();
        }

        private void SubscribeCombat()
        {
            if (combatSession == null || subscribedCombat == combatSession) return;
            UnsubscribeCombat();
            combatSession.OnBossPatternResolved += HandleBossPatternResolved;
            combatSession.OnBossCuongMachTriggered += HandleBossCuongMachTriggered;
            subscribedCombat = combatSession;
        }

        private void UnsubscribeCombat()
        {
            if (subscribedCombat == null) return;
            subscribedCombat.OnBossPatternResolved -= HandleBossPatternResolved;
            subscribedCombat.OnBossCuongMachTriggered -= HandleBossCuongMachTriggered;
            subscribedCombat = null;
        }

        private Material EnsureFallbackLineMaterial()
        {
            if (fallbackLineMaterial == null)
                fallbackLineMaterial = new Material(Shader.Find("Sprites/Default"));
            return fallbackLineMaterial;
        }

        private void EnsureSharedAssets()
        {
            if (sharedTexture == null)
            {
                sharedTexture = new Texture2D(16, 16, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                var pixels = new Color[16 * 16];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
                sharedTexture.SetPixels(pixels);
                sharedTexture.Apply(false, true);
            }

            if (sharedQuadSprite == null)
            {
                sharedQuadSprite = Sprite.Create(
                    sharedTexture,
                    new Rect(0, 0, 16, 16),
                    new Vector2(0.5f, 0f),
                    16f);
            }

            if (rockDiscSprite == null)
            {
                var tex = new Texture2D(24, 24, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                for (int y = 0; y < 24; y++)
                {
                    for (int x = 0; x < 24; x++)
                    {
                        float dx = (x - 11.5f) / 10.8f;
                        float dy = (y - 11.5f) / 10.8f;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        Color c = Color.clear;
                        if (r <= 1f)
                        {
                            float seam = Mathf.Abs(Mathf.Sin(dx * 4.5f + dy * 3.1f));
                            if (r > 0.78f) c = new Color(1.00f, 0.34f, 0.08f, 1f);
                            else if (seam > 0.86f) c = new Color(1.00f, 0.56f, 0.14f, 1f);
                            else if (dx + dy > 0.35f) c = new Color(0.46f, 0.22f, 0.15f, 1f);
                            else c = new Color(0.22f, 0.13f, 0.11f, 1f);
                        }
                        tex.SetPixel(x, y, c);
                    }
                }
                tex.Apply(false, true);
                rockDiscSprite = Sprite.Create(tex, new Rect(0, 0, 24, 24), new Vector2(0.5f, 0.5f), 24f);
            }

            if (glowDiscSprite == null) glowDiscSprite = CreateGlowDisc();

            if (telegraphFillDiscSprite == null)
            {
                var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
                for (int y = 0; y < 32; y++)
                {
                    for (int x = 0; x < 32; x++)
                    {
                        float dx = (x - 15.5f) / 15.2f;
                        float dy = (y - 15.5f) / 15.2f;
                        float r = Mathf.Sqrt(dx * dx + dy * dy);
                        Color c = Color.clear;
                        if (r <= 1f)
                        {
                            float rim = r > 0.80f ? Mathf.InverseLerp(0.80f, 0.96f, r) * 0.45f : 0f;
                            float body = Mathf.Lerp(0.18f, 0.34f, r);
                            c = new Color(1f, 1f, 1f, Mathf.Clamp01(body + rim));
                        }
                        tex.SetPixel(x, y, c);
                    }
                }
                tex.Apply(false, true);
                telegraphFillDiscSprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 16f);
            }

            if (telegraphConeFillSprite == null)
            {
                // Wedge extending along +X from pivot (0, 0.5) inside [-0.55..+0.55] rad
                const int w = 40;
                const int h = 32;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        float ux = (x + 0.5f) / w;
                        float uy = ((y + 0.5f) / h - 0.5f) * 2f; // -1..+1
                        float r = Mathf.Sqrt(ux * ux + uy * uy * 0.48f);
                        float ang = Mathf.Atan2(uy * 0.65f, Mathf.Max(0.02f, ux));
                        Color c = Color.clear;
                        if (r <= 1f && Mathf.Abs(ang) <= 0.56f && ux > 0.04f)
                        {
                            float rim = r > 0.80f ? 0.35f : 0f;
                            float a = Mathf.Lerp(0.22f, 0.44f, ux) + rim;
                            c = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                        }
                        tex.SetPixel(x, y, c);
                    }
                }
                tex.Apply(false, true);
                telegraphConeFillSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0f, 0.5f), w);
            }

            if (meteorFlameSprite == null)
            {
                const int w = 18;
                const int h = 36;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
                for (int y = 0; y < h; y++)
                {
                    float ny = y / (float)(h - 1); // 0 at bottom (meteor head) -> 1 at top tail
                    float halfWidth = Mathf.Lerp(0.88f, 0.14f, ny);
                    for (int x = 0; x < w; x++)
                    {
                        float nx = Mathf.Abs((x - (w - 1) * 0.5f) / ((w - 1) * 0.5f));
                        float d = nx / Mathf.Max(0.08f, halfWidth);
                        Color c = Color.clear;
                        if (d < 1f)
                        {
                            float intensity = (1f - d) * (1f - ny * 0.88f);
                            c = Color.Lerp(new Color(1f, 0.32f, 0.06f, intensity), new Color(1f, 0.90f, 0.32f, intensity), (1f - d) * (1f - ny));
                        }
                        tex.SetPixel(x, y, c);
                    }
                }
                tex.Apply(false, true);
                meteorFlameSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.12f), 20f);
            }

            if (meteorShadowSprite == null)
            {
                var tex = new Texture2D(24, 12, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
                for (int y = 0; y < 12; y++)
                {
                    for (int x = 0; x < 24; x++)
                    {
                        float dx = (x - 11.5f) / 11.5f;
                        float dy = (y - 5.5f) / 5.5f;
                        float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        tex.SetPixel(x, y, new Color(0.06f, 0.02f, 0.02f, d * 0.65f));
                    }
                }
                tex.Apply(false, true);
                meteorShadowSprite = Sprite.Create(tex, new Rect(0, 0, 24, 12), new Vector2(0.5f, 0.5f), 24f);
            }

            if (visualRoot == null)
            {
                var rootGo = new GameObject("InteractableVisuals");
                rootGo.transform.SetParent(null, false);
                rootGo.transform.position = Vector3.zero;
                rootGo.transform.rotation = Quaternion.identity;
                rootGo.transform.localScale = Vector3.one;
                visualRoot = rootGo.transform;
            }
        }

        private void EnsureBossVisualPool()
        {
            EnsureSharedAssets();
            var lineMat = ActiveLineMaterial;
            var spMat = ActiveSpriteMaterial;

            for (int i = 0; i < MaxBossRings; i++)
            {
                if (bossRings[i] == null)
                    bossRings[i] = CreateRingRenderer($"BossTelegraphRing_{i}", 185, 0.085f, true, lineMat);
                if (bossFillRings[i] == null)
                    bossFillRings[i] = CreateRingRenderer($"BossTelegraphFill_{i}", 186, 0.05f, true, lineMat);
                if (bossConeLines[i] == null)
                    bossConeLines[i] = CreateRingRenderer($"BossTelegraphCone_{i}", 186, 0.075f, true, lineMat);

                if (bossFillDiscs[i] == null)
                {
                    var discGo = new GameObject($"BossTelegraphDisc_{i}");
                    discGo.transform.SetParent(visualRoot, false);
                    var sr = discGo.AddComponent<SpriteRenderer>();
                    sr.sprite = telegraphFillDiscSprite;
                    sr.sortingOrder = 183;
                    sr.sharedMaterial = spMat;
                    discGo.SetActive(false);
                    bossFillDiscs[i] = sr;
                }

                if (bossConeFills[i] == null)
                {
                    var cfGo = new GameObject($"BossTelegraphConeFill_{i}");
                    cfGo.transform.SetParent(visualRoot, false);
                    var sr = cfGo.AddComponent<SpriteRenderer>();
                    sr.sprite = telegraphConeFillSprite;
                    sr.sortingOrder = 184;
                    sr.sharedMaterial = spMat;
                    cfGo.SetActive(false);
                    bossConeFills[i] = sr;
                }
            }

            for (int i = 0; i < 3; i++)
            {
                if (bossMeteorShadows[i] == null)
                {
                    var sGo = new GameObject($"BossMeteorShadow_{i}");
                    sGo.transform.SetParent(visualRoot, false);
                    var sSr = sGo.AddComponent<SpriteRenderer>();
                    sSr.sprite = meteorShadowSprite;
                    sSr.sortingOrder = 182;
                    sSr.sharedMaterial = spMat;
                    sGo.SetActive(false);
                    bossMeteorShadows[i] = sSr;
                }

                if (bossMeteorFlames[i] == null)
                {
                    var fGo = new GameObject($"BossMeteorFlame_{i}");
                    fGo.transform.SetParent(visualRoot, false);
                    var fSr = fGo.AddComponent<SpriteRenderer>();
                    fSr.sprite = meteorFlameSprite;
                    fSr.sortingOrder = 191;
                    fSr.sharedMaterial = spMat;
                    fGo.SetActive(false);
                    bossMeteorFlames[i] = fSr;
                }

                if (bossMeteorBoulders[i] == null)
                {
                    var go = new GameObject($"BossMeteorBoulder_{i}");
                    go.transform.SetParent(visualRoot, false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = rockDiscSprite;
                    sr.sortingOrder = 192;
                    sr.sharedMaterial = spMat;
                    go.SetActive(false);
                    bossMeteorBoulders[i] = sr;
                }
            }

            if (cuongMachAuraRing == null)
                cuongMachAuraRing = CreateRingRenderer("BossCuongMachAura", 79, 0.08f, true, lineMat);
            if (cuongMachInnerRing == null)
                cuongMachInnerRing = CreateRingRenderer("BossCuongMachInner", 80, 0.045f, true, lineMat);

            for (int e = 0; e < CuongMachEmberCount; e++)
            {
                if (cuongMachEmbers[e] != null) continue;
                var eGo = new GameObject($"BossCuongMachEmber_{e}");
                eGo.transform.SetParent(visualRoot, false);
                var eSr = eGo.AddComponent<SpriteRenderer>();
                eSr.sprite = glowDiscSprite;
                eSr.sortingOrder = 193;
                eSr.sharedMaterial = spMat;
                eGo.SetActive(false);
                cuongMachEmbers[e] = eSr;
            }

            for (int i = 0; i < MaxBursts; i++)
            {
                if (bossBursts[i] != null) continue;
                var bGo = new GameObject($"BossBurst_{i}");
                bGo.transform.SetParent(visualRoot, false);
                bGo.SetActive(false);

                var ring = CreateRingChild(bGo.transform, "MainRing", 0.095f, 188, RingSegments, true, lineMat);
                var secRing = CreateRingChild(bGo.transform, "SecondaryRing", 0.055f, 189, RingSegments, true, lineMat);

                var arcs = new LineRenderer[3];
                var coreArcs = new LineRenderer[3];
                for (int a = 0; a < 3; a++)
                {
                    arcs[a] = CreateRingChild(bGo.transform, $"SlashArc_{a}", 0.14f, 190, 14, false, lineMat);
                    arcs[a].widthCurve = ClawWidthCurve;
                    arcs[a].widthMultiplier = 1.0f;

                    coreArcs[a] = CreateRingChild(bGo.transform, $"SlashCore_{a}", 0.06f, 191, 14, false, lineMat);
                    coreArcs[a].widthCurve = ClawWidthCurve;
                    coreArcs[a].widthMultiplier = 0.48f;
                }

                var fissures = new LineRenderer[FissuresPerBurst];
                var fDirs = new Vector2[FissuresPerBurst];
                var fAngles = new float[FissuresPerBurst];
                for (int f = 0; f < FissuresPerBurst; f++)
                {
                    float ang = f * (2f * Mathf.PI / FissuresPerBurst) + (i % 2) * 0.25f;
                    fAngles[f] = ang;
                    fDirs[f] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.38f);
                    fissures[f] = CreateRingChild(bGo.transform, $"Fissure_{f}", 0.075f, 187, 4, false, lineMat);
                }

                var discGo = new GameObject("FlashDisc");
                discGo.transform.SetParent(bGo.transform, false);
                var flash = discGo.AddComponent<SpriteRenderer>();
                flash.sprite = glowDiscSprite;
                flash.sortingOrder = 187;
                flash.sharedMaterial = spMat;

                var debris = new SpriteRenderer[DebrisPerBurst];
                var dirs = new Vector2[DebrisPerBurst];
                for (int d = 0; d < DebrisPerBurst; d++)
                {
                    float ang = (d * (2f * Mathf.PI / DebrisPerBurst)) + 0.20f;
                    dirs[d] = new Vector2(Mathf.Cos(ang), Mathf.Abs(Mathf.Sin(ang)) * 0.90f + 0.40f).normalized;
                    var dGo = new GameObject($"Debris_{d}");
                    dGo.transform.SetParent(bGo.transform, false);
                    var dSr = dGo.AddComponent<SpriteRenderer>();
                    dSr.sprite = rockDiscSprite;
                    dSr.sortingOrder = 191;
                    dSr.sharedMaterial = spMat;
                    debris[d] = dSr;
                }

                bossBursts[i] = new ProceduralBurst
                {
                    root = bGo,
                    ring = ring,
                    secondaryRing = secRing,
                    arcs = arcs,
                    coreArcs = coreArcs,
                    fissures = fissures,
                    fissureDirs = fDirs,
                    fissureAngles = fAngles,
                    flashDisc = flash,
                    debris = debris,
                    debrisDirs = dirs
                };
            }
        }

        private LineRenderer CreateRingRenderer(string name, int sortingOrder, float width, bool loop, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(visualRoot, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = loop;
            lr.positionCount = RingSegments;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.sortingOrder = sortingOrder;
            lr.sharedMaterial = mat;
            go.SetActive(false);
            return lr;
        }

        private static LineRenderer CreateRingChild(Transform parent, string name, float width, int sortingOrder, int points, bool loop, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = loop;
            lr.positionCount = points;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.sortingOrder = sortingOrder;
            lr.sharedMaterial = mat;
            return lr;
        }

        public void RebuildAnchorVisuals()
        {
            EnsureSharedAssets();
            for (int i = 0; i < visuals.Count; i++)
            {
                if (visuals[i].rootTransform != null)
                    Destroy(visuals[i].rootTransform.gameObject);
            }
            visuals.Clear();

            if (interactableSession == null || interactableSession.Anchors == null)
            {
                lastRegisteredCount = 0;
                return;
            }

            var anchors = interactableSession.Anchors;
            lastRegisteredCount = anchors.Count;
            var spMat = ActiveSpriteMaterial;
            var lineMat = ActiveLineMaterial;

            for (int i = 0; i < anchors.Count; i++)
            {
                var anchor = anchors[i];
                if (anchor == null || string.IsNullOrEmpty(anchor.id)) continue;
                // SafeAnchor is an invisible logical session-recovery coordinate (death always revives in village);
                // EdgeExit uses clean HUD edge arrows instead of physical map-border signs.
                if (anchor.kind == WorldInteractableKind.SafeAnchor ||
                    anchor.kind == WorldInteractableKind.EdgeExit)
                    continue;

                Vector3 pos = anchor.anchor != null ? anchor.anchor.position : Vector3.zero;
                var go = new GameObject($"Interactable_{anchor.kind}_{anchor.id}");
                go.transform.SetParent(visualRoot, false);
                go.transform.position = pos;

                Sprite assigned = ResolveAnchorSprite(anchor.id, anchor.kind, false);
                bool hasSprite = assigned != null;

                var bodyGo = new GameObject("Body");
                bodyGo.transform.SetParent(go.transform, false);
                var pillar = bodyGo.AddComponent<SpriteRenderer>();
                pillar.sprite = hasSprite ? assigned : sharedQuadSprite;
                pillar.sortingOrder = 55;
                pillar.sharedMaterial = spMat;

                var capGo = new GameObject("Beacon");
                capGo.transform.SetParent(go.transform, false);
                var cap = capGo.AddComponent<SpriteRenderer>();
                cap.sprite = sharedQuadSprite;
                cap.sortingOrder = 56;
                cap.sharedMaterial = spMat;

                LineRenderer ring = null;
                if (anchor.kind == WorldInteractableKind.SafeAnchor)
                {
                    ring = CreateRingChild(go.transform, "SafeRing", 0.045f, 54, RingSegments, true, lineMat);
                    DrawLocalEllipse(ring, 0.72f, 0.24f, 0.04f, new Color(SafeAnchorColor.r, SafeAnchorColor.g, SafeAnchorColor.b, 0.55f));
                }

                if (hasSprite)
                    ConfigureSpriteShape(anchor.id, anchor.kind, pillar, cap, glowDiscSprite);
                else
                    ConfigureProceduralShape(anchor.kind, pillar, cap);

                visuals.Add(new AnchorVisual
                {
                    id = anchor.id,
                    kind = anchor.kind,
                    rootTransform = go.transform,
                    pillarRenderer = pillar,
                    capRenderer = cap,
                    groundRing = ring,
                    basePos = pos,
                    usesSpriteAsset = hasSprite
                });
            }
        }

        private static Sprite CreateGlowDisc()
        {
            var tex = new Texture2D(24, 24, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 24; y++)
            {
                for (int x = 0; x < 24; x++)
                {
                    float dx = (x - 11.5f) / 11.5f;
                    float dy = (y - 11.5f) / 11.5f;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, d * d));
                }
            }
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, 24, 24), new Vector2(0.5f, 0.5f), 12f);
        }

        // Keep the authored visuals across scene loads without retaining the offline session.
        public QuestArt CaptureQuestArt() => new QuestArt(questPropSprite, sealPillarSprite, spriteMaterial);

        public sealed class QuestArt : IDisposable
        {
            readonly Sprite rack, seal;
            readonly Material material;
            Sprite glow;

            internal QuestArt(Sprite rack, Sprite seal, Material material)
            {
                this.rack = rack;
                this.seal = seal;
                this.material = material;
            }

            public void Dispose()
            {
                DestroyGeneratedSprite(glow);
                glow = null;
            }

            public (SpriteRenderer body, SpriteRenderer beacon) Create(Transform parent, string id, Vector2 feet)
            {
                Sprite sprite = id.StartsWith("SealPlacement_", StringComparison.Ordinal) ? seal : rack;
                if (!sprite) return default;
                var root = new GameObject("Interactable_QuestProp_" + id).transform;
                root.SetParent(parent, false);
                root.position = feet;
                SpriteRenderer Part(string name)
                {
                    var part = new GameObject(name).AddComponent<SpriteRenderer>();
                    part.transform.SetParent(root, false);
                    if (material) part.sharedMaterial = material;
                    return part;
                }
                var body = Part("Body");
                body.sprite = sprite;
                body.sortingOrder = 55;
                var beacon = Part("Beacon");
                if (!glow) glow = CreateGlowDisc();
                ConfigureSpriteShape(id, WorldInteractableKind.QuestProp, body, beacon, glow);
                return (body, beacon);
            }
        }

        public static Color QuestGlow(bool seal, bool lit, float t)
        {
            if (!seal) return new Color(1f, .88f, .42f, .28f + .18f * Mathf.Sin(t * 3.4f));
            return lit ? new Color(1f, .78f, .25f, .68f + .24f * Mathf.Sin(t * 4.5f))
                : new Color(.55f, .65f, .85f, .14f + .08f * Mathf.Sin(t * 2.2f));
        }

        private Sprite ResolveAnchorSprite(string id, WorldInteractableKind kind, bool claimedOrOpen) => kind switch
        {
            WorldInteractableKind.SafeAnchor => safeAnchorSprite,
            WorldInteractableKind.QuestProp => (id != null && id.StartsWith("SealPlacement_", StringComparison.Ordinal) && sealPillarSprite != null)
                ? sealPillarSprite
                : questPropSprite,
            WorldInteractableKind.Chest => (claimedOrOpen && chestOpenSprite != null) ? chestOpenSprite : chestClosedSprite,
            WorldInteractableKind.SpecialGate => specialGateSprite,
            WorldInteractableKind.EdgeExit => edgeSignSprite,
            _ => null
        };

        private static void ConfigureSpriteShape(string id, WorldInteractableKind kind, SpriteRenderer pillar, SpriteRenderer cap, Sprite glowSprite)
        {
            bool isSealPillar = id != null && id.StartsWith("SealPlacement_", StringComparison.Ordinal);
            pillar.transform.localPosition = Vector3.zero;
            if (cap != null)
            {
                bool enableGlow = glowSprite != null && (kind == WorldInteractableKind.Chest || kind == WorldInteractableKind.QuestProp);
                cap.gameObject.SetActive(enableGlow);
                if (enableGlow)
                {
                    cap.sprite = glowSprite;
                    cap.sortingOrder = 56;
                    cap.transform.localPosition = isSealPillar
                        ? new Vector3(0f, 1.18f, 0f)
                        : new Vector3(0f, kind == WorldInteractableKind.Chest ? 0.36f : 0.48f, 0f);
                    cap.transform.localScale = isSealPillar
                        ? new Vector3(1.55f, 1.55f, 1f)
                        : (kind == WorldInteractableKind.Chest ? new Vector3(1.15f, 0.85f, 1f) : new Vector3(1.25f, 1.05f, 1f));
                }
            }

            float targetHeight = kind switch
            {
                WorldInteractableKind.SafeAnchor => 1.35f,
                WorldInteractableKind.QuestProp => isSealPillar ? 2.15f : 1.00f,
                WorldInteractableKind.Chest => 0.78f,
                WorldInteractableKind.SpecialGate => 2.65f,
                WorldInteractableKind.EdgeExit => 1.15f,
                _ => 1.0f
            };
            float spHeight = pillar.sprite != null ? pillar.sprite.bounds.size.y : 1f;
            float s = spHeight > 0.01f ? targetHeight / spHeight : 1f;
            pillar.transform.localScale = new Vector3(s, s, 1f);
        }

        private static void ConfigureProceduralShape(WorldInteractableKind kind, SpriteRenderer pillar, SpriteRenderer cap)
        {
            cap.gameObject.SetActive(true);
            switch (kind)
            {
                case WorldInteractableKind.SafeAnchor:
                    pillar.transform.localScale = new Vector3(0.28f, 1.30f, 1f);
                    cap.transform.localPosition = new Vector3(0f, 1.45f, 0f);
                    cap.transform.localScale = new Vector3(0.42f, 0.34f, 1f);
                    break;
                case WorldInteractableKind.QuestProp:
                    pillar.transform.localScale = new Vector3(0.85f, 0.80f, 1f);
                    cap.transform.localPosition = new Vector3(0f, 0.98f, 0f);
                    cap.transform.localScale = new Vector3(0.32f, 0.32f, 1f);
                    break;
                case WorldInteractableKind.Chest:
                    pillar.transform.localScale = new Vector3(0.82f, 0.50f, 1f);
                    cap.transform.localPosition = new Vector3(0f, 0.50f, 0f);
                    cap.transform.localScale = new Vector3(0.84f, 0.16f, 1f);
                    break;
                case WorldInteractableKind.SpecialGate:
                    pillar.transform.localScale = new Vector3(0.48f, 4.40f, 1f);
                    cap.transform.localPosition = new Vector3(0f, 4.50f, 0f);
                    cap.transform.localScale = new Vector3(0.76f, 0.32f, 1f);
                    break;
                case WorldInteractableKind.EdgeExit:
                    pillar.transform.localScale = new Vector3(0.14f, 0.95f, 1f);
                    cap.transform.localPosition = new Vector3(0f, 0.78f, 0f);
                    cap.transform.localScale = new Vector3(0.56f, 0.20f, 1f);
                    break;
            }
        }

        private void UpdateAnchorVisuals()
        {
            if (interactableSession == null) return;
            float t = Time.unscaledTime;

            for (int i = 0; i < visuals.Count; i++)
            {
                var v = visuals[i];
                if (v.rootTransform == null) continue;

                bool activeInZone = interactableSession.IsAnchorActiveInCurrentZone(v.id);
                if (v.rootTransform.gameObject.activeSelf != activeInZone)
                    v.rootTransform.gameObject.SetActive(activeInZone);
                if (!activeInZone) continue;

                if (interactableSession.TryGetAnchorPosition(v.id, out Vector3 anchorWorldPos))
                    v.rootTransform.position = anchorWorldPos;

                Color bodyColor = Color.white;
                Color capColor = Color.white;
                switch (v.kind)
                {
                    case WorldInteractableKind.SafeAnchor:
                        bodyColor = v.usesSpriteAsset ? Color.white : SafeAnchorColor;
                        capColor = new Color(0.55f, 1f, 0.84f, 0.95f);
                        if (!v.usesSpriteAsset && v.capRenderer != null)
                            v.capRenderer.transform.localPosition = new Vector3(0f, 1.45f + Mathf.Sin(t * 2.5f + i) * 0.06f, 0f);
                        if (v.groundRing != null)
                        {
                            float pulse = 0.45f + 0.30f * Mathf.Sin(t * 3.0f + i);
                            DrawLocalEllipse(v.groundRing, 0.74f, 0.25f, 0.04f, new Color(SafeAnchorColor.r, SafeAnchorColor.g, SafeAnchorColor.b, pulse));
                        }
                        break;

                    case WorldInteractableKind.QuestProp:
                        bodyColor = v.usesSpriteAsset ? Color.white : QuestPropColor;
                        if (v.usesSpriteAsset)
                        {
                            if (v.id != null && v.id.StartsWith("SealPlacement_", StringComparison.Ordinal))
                            {
                                if (questSession == null) questSession = FindAnyObjectByType<QuestSession>();
                                int bit = v.id == "SealPlacement_1" ? 1 : v.id == "SealPlacement_2" ? 2 : 4;
                                bool lit = questSession != null && (questSession.Machine.Q11PlacedSealsMask & bit) != 0;
                                capColor = QuestGlow(true, lit, t);
                            }
                            else
                            {
                                capColor = QuestGlow(false, false, t);
                            }
                        }
                        else
                        {
                            capColor = new Color(1f, 0.95f, 0.65f, 0.95f);
                            if (v.capRenderer != null)
                                v.capRenderer.transform.localPosition = new Vector3(0f, 0.98f + Mathf.Sin(t * 3.0f + i) * 0.07f, 0f);
                        }
                        break;

                    case WorldInteractableKind.Chest:
                        var state = interactableSession.Registry.GetState(v.id);
                        bool claimed = state != null && state.claimed;
                        if (v.usesSpriteAsset)
                        {
                            Sprite nextSp = ResolveAnchorSprite(v.id, WorldInteractableKind.Chest, claimed);
                            if (nextSp != null && v.pillarRenderer != null && v.pillarRenderer.sprite != nextSp)
                                v.pillarRenderer.sprite = nextSp;
                            bodyColor = claimed ? new Color(0.58f, 0.56f, 0.52f, 0.80f) : Color.white;
                            float cPulse = claimed ? 0f : (0.30f + 0.18f * Mathf.Sin(t * 3.6f + i));
                            capColor = new Color(1.00f, 0.82f, 0.28f, cPulse);
                        }
                        else
                        {
                            bodyColor = claimed ? ChestClaimedColor : ChestClosedColor;
                            capColor = claimed ? ChestClaimedColor : new Color(1f, 0.92f, 0.48f, 0.98f);
                        }
                        break;

                    case WorldInteractableKind.SpecialGate:
                        bool open = interactableSession.IsGateOpen(v.id);
                        if (v.usesSpriteAsset)
                        {
                            bodyColor = open ? new Color(0.55f, 0.95f, 0.78f, 0.38f) : Color.white;
                        }
                        else
                        {
                            bodyColor = open ? GateOpenColor : GateLockedColor;
                            capColor = bodyColor;
                        }
                        break;

                    case WorldInteractableKind.EdgeExit:
                        bodyColor = v.usesSpriteAsset ? Color.white : EdgeSignPostColor;
                        capColor = EdgeSignBoardColor;
                        break;
                }

                if (v.pillarRenderer != null) v.pillarRenderer.color = bodyColor;
                if (v.capRenderer != null && v.capRenderer.gameObject.activeSelf) v.capRenderer.color = capColor;
            }
        }

        private void UpdateBossTelegraphs()
        {
            var encounter = combatSession != null ? combatSession.BossEncounter : null;
            bool hasTelegraph = combatSession != null && combatSession.HasActiveBossTelegraph && encounter != null;
            HasActiveBossTelegraphVisual = hasTelegraph;

            if (!hasTelegraph)
            {
                HideBossTelegraphsFrom(0);
                HideMeteorBouldersFrom(0);
                return;
            }

            var action = encounter.ActiveAction;
            float duration = Mathf.Max(0.05f, action.ResolveAt - action.StartedAt);
            float progress = Mathf.Clamp01((encounter.Clock - action.StartedAt) / duration);
            float pulse = 0.80f + 0.20f * Mathf.Sin(Time.unscaledTime * 16f);

            switch (action.Shape)
            {
                case BossActionShape.GroundAoE:
                    ShowProceduralRingTelegraph(0, action.OriginPosition, 5.5f, progress, new Color(1f, 0.34f, 0.12f, pulse));
                    HideBossTelegraphsFrom(1);
                    HideMeteorBouldersFrom(0);
                    break;

                case BossActionShape.ThreeRockZones:
                    Color rockCol = new Color(1f, 0.48f, 0.10f, pulse);
                    int count = Mathf.Clamp(action.RockZoneCount, 0, 3);
                    if (count >= 1) ShowProceduralRingTelegraph(0, action.RockZone0, 1.6f, progress, rockCol);
                    if (count >= 2) ShowProceduralRingTelegraph(1, action.RockZone1, 1.6f, progress, rockCol);
                    if (count >= 3) ShowProceduralRingTelegraph(2, action.RockZone2, 1.6f, progress, rockCol);
                    for (int i = 0; i < count; i++)
                    {
                        Vector2 zPos = i == 0 ? action.RockZone0 : i == 1 ? action.RockZone1 : action.RockZone2;
                        UpdateMeteorBoulder(i, zPos, progress);
                    }
                    HideBossTelegraphsFrom(count);
                    HideMeteorBouldersFrom(count);
                    break;

                case BossActionShape.FrontalCone:
                    int facing = combatSession.BossAttackFacing != 0 ? combatSession.BossAttackFacing : -1;
                    ShowFrontalConeTelegraph(0, action.OriginPosition, facing, 2.8f, progress, new Color(1f, 0.22f, 0.20f, pulse));
                    HideBossTelegraphsFrom(1);
                    HideMeteorBouldersFrom(0);
                    break;

                default:
                    HideBossTelegraphsFrom(0);
                    HideMeteorBouldersFrom(0);
                    break;
            }
        }

        private void UpdateBossCuongMachAura()
        {
            if (cuongMachAuraRing == null) return;
            bool show = false;
            Vector2 bossPos = Vector2.zero;
            if (combatSession != null && combatSession.IsBossCuongMachActive && combatSession.Mobs != null)
            {
                for (int i = 0; i < combatSession.Mobs.Length; i++)
                {
                    var m = combatSession.Mobs[i];
                    if (m != null && m.hp > 0 && m.view != null && m.view.Definition != null && m.view.Definition.boss)
                    {
                        show = true;
                        bossPos = m.position;
                        break;
                    }
                }
            }

            if (cuongMachAuraRing.gameObject.activeSelf != show)
                cuongMachAuraRing.gameObject.SetActive(show);
            if (cuongMachInnerRing != null && cuongMachInnerRing.gameObject.activeSelf != show)
                cuongMachInnerRing.gameObject.SetActive(show);
            for (int e = 0; e < CuongMachEmberCount; e++)
            {
                if (cuongMachEmbers[e] != null && cuongMachEmbers[e].gameObject.activeSelf != show)
                    cuongMachEmbers[e].gameObject.SetActive(show);
            }
            if (!show) return;

            float t = Time.unscaledTime;
            float pulse = 0.60f + 0.35f * Mathf.Sin(t * 8f);
            float radOuter = 1.52f + 0.14f * Mathf.Sin(t * 6f);
            float radInner = 1.08f + 0.10f * Mathf.Cos(t * 7f);
            cuongMachAuraRing.startColor = cuongMachAuraRing.endColor = new Color(1f, 0.20f, 0.12f, pulse);
            if (cuongMachInnerRing != null)
                cuongMachInnerRing.startColor = cuongMachInnerRing.endColor = new Color(1f, 0.68f, 0.20f, pulse * 0.9f);

            for (int i = 0; i < RingSegments; i++)
            {
                float angle = i * (2f * Mathf.PI / RingSegments);
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                cuongMachAuraRing.SetPosition(i, new Vector3(bossPos.x + cos * radOuter, bossPos.y + sin * radOuter * 0.34f + 0.10f, 0f));
                if (cuongMachInnerRing != null)
                    cuongMachInnerRing.SetPosition(i, new Vector3(bossPos.x + cos * radInner, bossPos.y + sin * radInner * 0.34f + 0.12f, 0f));
            }

            for (int e = 0; e < CuongMachEmberCount; e++)
            {
                var ember = cuongMachEmbers[e];
                if (ember == null) continue;
                float phase = t * 2.8f + e * (2f * Mathf.PI / CuongMachEmberCount);
                float rise = (t * 0.9f + e * 0.25f) % 1.0f;
                ember.transform.position = new Vector3(
                    bossPos.x + Mathf.Cos(phase) * 1.15f,
                    bossPos.y + 0.35f + rise * 1.95f,
                    0f);
                float s = Mathf.Lerp(0.42f, 0.18f, rise);
                ember.transform.localScale = new Vector3(s, s, 1f);
                ember.color = new Color(1f, Mathf.Lerp(0.32f, 0.85f, 1f - rise), 0.14f, (1f - rise) * 0.88f);
            }
        }

        private void HandleBossPatternResolved(BossPattern pattern, Vector2 origin, int facing, Vector2[] rockZones, int rockCount)
        {
            switch (pattern)
            {
                case BossPattern.DiaChan:
                    StartBurst(BossBurstKind.GroundShockwave, origin, facing, 0.65f, 5.8f,
                        new Color(1.00f, 0.48f, 0.12f, 1f), new Color(1.00f, 0.88f, 0.34f, 1f), 0.48f);
                    cachedCamera?.TriggerShake(0.24f, 0.25f);
                    break;

                case BossPattern.NhamThachRoi:
                    int count = Mathf.Clamp(rockCount, 0, 3);
                    for (int i = 0; i < count; i++)
                    {
                        Vector2 zPos = rockZones != null && i < rockZones.Length ? rockZones[i] : origin;
                        StartBurst(BossBurstKind.MeteorImpact, zPos, facing, 0.35f, 1.90f,
                            new Color(1.00f, 0.40f, 0.10f, 1f), new Color(1.00f, 0.84f, 0.28f, 1f), 0.44f);
                    }
                    cachedCamera?.TriggerShake(0.20f, 0.22f);
                    break;

                case BossPattern.NhamTrao:
                    StartBurst(BossBurstKind.ClawSlash, origin, facing, 0.50f, 2.95f,
                        new Color(1.00f, 0.20f, 0.16f, 1f), new Color(1.00f, 0.86f, 0.42f, 1f), 0.32f);
                    break;

                case BossPattern.Basic:
                    // Boss141's normal attack uses its existing native sprite animation in Mob_141.asset.
                    break;
            }
        }

        private void HandleBossCuongMachTriggered(Vector2 bossPos)
        {
            StartBurst(BossBurstKind.CuongMachRoar, bossPos, 1, 0.55f, 4.8f,
                new Color(1.00f, 0.14f, 0.14f, 1f), new Color(1.00f, 0.62f, 0.20f, 1f), 0.48f);
        }

        private void StartBurst(
            BossBurstKind kind,
            Vector2 pos,
            int facing,
            float startRadius,
            float endRadius,
            Color primaryColor,
            Color secondaryColor,
            float duration)
        {
            EnsureBossVisualPool();
            ProceduralBurst slot = bossBursts[0];
            for (int i = 0; i < MaxBursts; i++)
            {
                if (!bossBursts[i].active)
                {
                    slot = bossBursts[i];
                    break;
                }
            }

            slot.kind = kind;
            slot.origin = pos;
            slot.facing = facing != 0 ? facing : -1;
            slot.startRadius = startRadius;
            slot.endRadius = endRadius;
            slot.primaryColor = primaryColor;
            slot.secondaryColor = secondaryColor;
            slot.elapsed = 0f;
            slot.duration = duration;
            slot.active = true;

            slot.root.transform.position = new Vector3(pos.x, pos.y + 0.08f, 0f);
            slot.root.SetActive(true);

            bool isClaw = kind == BossBurstKind.ClawSlash;
            bool isQuake = kind == BossBurstKind.GroundShockwave;
            bool isMeteorOrRoar = kind == BossBurstKind.MeteorImpact || kind == BossBurstKind.CuongMachRoar;

            slot.ring.gameObject.SetActive(!isClaw);
            slot.secondaryRing.gameObject.SetActive(isQuake || isMeteorOrRoar);
            slot.flashDisc.gameObject.SetActive(isQuake || isMeteorOrRoar);

            for (int a = 0; a < slot.arcs.Length; a++)
            {
                slot.arcs[a].gameObject.SetActive(isClaw);
                slot.coreArcs[a].gameObject.SetActive(isClaw);
            }

            for (int f = 0; f < slot.fissures.Length; f++)
                slot.fissures[f].gameObject.SetActive(isQuake);

            bool showDebris = isQuake || kind == BossBurstKind.MeteorImpact;
            for (int d = 0; d < slot.debris.Length; d++)
                slot.debris[d].gameObject.SetActive(showDebris);
        }

        private void UpdateBossBursts()
        {
            float dt = Time.unscaledDeltaTime;
            int live = 0;
            for (int i = 0; i < MaxBursts; i++)
            {
                var b = bossBursts[i];
                if (b == null || !b.active || b.root == null) continue;
                b.elapsed += dt;
                if (b.elapsed >= b.duration)
                {
                    b.active = false;
                    b.root.SetActive(false);
                    continue;
                }

                live++;
                float u = Mathf.Clamp01(b.elapsed / b.duration);
                float easeOut = 1f - (1f - u) * (1f - u);
                float alpha = u < 0.14f ? u / 0.14f : Mathf.Clamp01(1f - (u - 0.14f) / 0.86f);

                Color c1 = b.primaryColor; c1.a *= alpha;
                Color c2 = b.secondaryColor; c2.a *= alpha;

                if (b.ring.gameObject.activeSelf)
                {
                    float r = Mathf.Lerp(b.startRadius, b.endRadius, easeOut);
                    DrawLocalEllipse(b.ring, r, r * 0.35f, 0f, c1);
                }

                if (b.secondaryRing.gameObject.activeSelf)
                {
                    float r2 = Mathf.Lerp(b.startRadius * 0.6f, b.endRadius * 0.80f, u);
                    DrawLocalEllipse(b.secondaryRing, r2, r2 * 0.35f, 0.04f, c2);
                }

                if (b.flashDisc.gameObject.activeSelf)
                {
                    float s = Mathf.Lerp(0.8f, b.endRadius * 1.05f, easeOut);
                    b.flashDisc.transform.localScale = new Vector3(s, s * 0.42f, 1f);
                    Color cf = c2; cf.a *= 0.58f;
                    b.flashDisc.color = cf;
                }

                for (int f = 0; f < b.fissures.Length; f++)
                {
                    var fiss = b.fissures[f];
                    if (!fiss.gameObject.activeSelf) continue;
                    fiss.startColor = Color.Lerp(c2, c1, 0.35f);
                    fiss.endColor = new Color(c1.r, c1.g, c1.b, c1.a * 0.4f);
                    Vector2 dir = b.fissureDirs[f];
                    Vector2 perp = new Vector2(-dir.y, dir.x * 0.35f).normalized;
                    float len = b.endRadius * 0.88f * easeOut;
                    fiss.SetPosition(0, Vector3.zero);
                    fiss.SetPosition(1, (Vector3)(dir * (len * 0.35f) + perp * 0.18f));
                    fiss.SetPosition(2, (Vector3)(dir * (len * 0.70f) - perp * 0.20f));
                    fiss.SetPosition(3, (Vector3)(dir * len));
                }

                for (int d = 0; d < b.debris.Length; d++)
                {
                    var sr = b.debris[d];
                    if (!sr.gameObject.activeSelf) continue;
                    Vector2 dir = b.debrisDirs[d];
                    float reach = b.kind == BossBurstKind.GroundShockwave ? 3.4f : 1.6f;
                    float arcY = dir.y * reach * Mathf.Sin(u * Mathf.PI) * 1.25f;
                    sr.transform.localPosition = new Vector3(dir.x * reach * easeOut, arcY, 0f);
                    float ds = Mathf.Lerp(0.58f, 0.22f, u);
                    sr.transform.localScale = new Vector3(ds, ds, 1f);
                    sr.transform.Rotate(0f, 0f, 360f * dt);
                    sr.color = new Color(1f, 1f, 1f, alpha);
                }

                for (int a = 0; a < b.arcs.Length; a++)
                {
                    var arc = b.arcs[a];
                    var core = b.coreArcs[a];
                    if (!arc.gameObject.activeSelf) continue;
                    arc.startColor = arc.endColor = c1;
                    if (core != null) core.startColor = core.endColor = new Color(1f, 0.96f, 0.72f, alpha);
                    float baseY = 0.68f + (a - 1) * 0.36f;
                    float reach = Mathf.Lerp(0.55f, b.endRadius, easeOut);
                    int pts = arc.positionCount;
                    for (int p = 0; p < pts; p++)
                    {
                        float t = p / (float)(pts - 1);
                        float sweepAngle = Mathf.Lerp(-0.74f, 0.74f, t);
                        float r = reach * (0.86f + 0.14f * Mathf.Cos(sweepAngle));
                        float lx = Mathf.Cos(sweepAngle) * r * b.facing;
                        float ly = baseY + Mathf.Sin(sweepAngle) * (0.68f + a * 0.14f);
                        var pt = new Vector3(lx, ly, 0f);
                        arc.SetPosition(p, pt);
                        if (core != null) core.SetPosition(p, pt + new Vector3(-0.04f * b.facing, 0.02f, 0f));
                    }
                }
            }
            ActiveBossBurstCount = live;
        }

        private void ShowProceduralRingTelegraph(int slot, Vector2 center, float radius, float progress, Color color)
        {
            if (slot < 0 || slot >= MaxBossRings) return;
            if (bossConeLines[slot] != null && bossConeLines[slot].gameObject.activeSelf)
                bossConeLines[slot].gameObject.SetActive(false);
            if (bossConeFills[slot] != null && bossConeFills[slot].gameObject.activeSelf)
                bossConeFills[slot].gameObject.SetActive(false);

            var fillDisc = bossFillDiscs[slot];
            if (fillDisc != null)
            {
                fillDisc.gameObject.SetActive(true);
                fillDisc.transform.position = new Vector3(center.x, center.y + 0.06f, 0f);
                fillDisc.transform.localScale = new Vector3(radius * 1.02f, radius * 0.35f, 1f);
                fillDisc.color = new Color(color.r, color.g * 0.6f, 0.08f, 0.42f + progress * 0.38f);
            }

            var outer = bossRings[slot];
            var inner = bossFillRings[slot];
            if (outer == null || inner == null) return;

            outer.gameObject.SetActive(true);
            inner.gameObject.SetActive(true);
            outer.startColor = outer.endColor = color;
            inner.startColor = inner.endColor = new Color(1f, 0.86f, 0.24f, color.a * 0.94f);

            float fillRadius = Mathf.Max(0.18f, radius * progress);
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = i * (2f * Mathf.PI / RingSegments);
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                outer.SetPosition(i, new Vector3(center.x + cos * radius, center.y + sin * radius * 0.35f + 0.08f, 0f));
                inner.SetPosition(i, new Vector3(center.x + cos * fillRadius, center.y + sin * fillRadius * 0.35f + 0.08f, 0f));
            }
        }

        private void ShowFrontalConeTelegraph(int slot, Vector2 origin, int facing, float range, float progress, Color color)
        {
            if (slot < 0 || slot >= MaxBossRings) return;
            SetRingPairActive(slot, false);
            var cone = bossConeLines[slot];
            var coneFill = bossConeFills[slot];
            if (coneFill != null)
            {
                coneFill.gameObject.SetActive(true);
                coneFill.transform.position = new Vector3(origin.x, origin.y + 0.65f, 0f);
                coneFill.transform.localScale = new Vector3(range * facing, 2.35f, 1f);
                coneFill.color = new Color(1f, 0.22f, 0.14f, 0.45f + progress * 0.35f);
            }
            if (cone == null) return;

            cone.gameObject.SetActive(true);
            Color c = Color.Lerp(color, new Color(1f, 0.85f, 0.20f, color.a), progress * 0.65f);
            cone.startColor = cone.endColor = c;

            int total = ConeSegments + 2;
            if (cone.positionCount != total) cone.positionCount = total;
            cone.SetPosition(0, new Vector3(origin.x, origin.y + 0.65f, 0f));
            for (int i = 0; i < ConeSegments; i++)
            {
                float t = i / (float)(ConeSegments - 1);
                float ang = Mathf.Lerp(-0.55f, 0.55f, t);
                float wx = origin.x + Mathf.Cos(ang) * range * facing;
                float wy = origin.y + 0.65f + Mathf.Sin(ang) * 1.15f;
                cone.SetPosition(i + 1, new Vector3(wx, wy, 0f));
            }
            cone.SetPosition(total - 1, new Vector3(origin.x, origin.y + 0.65f, 0f));
        }

        private void UpdateMeteorBoulder(int index, Vector2 targetCenter, float progress)
        {
            if (index < 0 || index >= bossMeteorBoulders.Length) return;
            var sr = bossMeteorBoulders[index];
            var flame = bossMeteorFlames[index];
            var shadow = bossMeteorShadows[index];

            float fallStartHeight = 7.2f;
            float yOffset = Mathf.Lerp(fallStartHeight, 0.28f, progress * progress);
            Vector3 meteorPos = new Vector3(targetCenter.x, targetCenter.y + yOffset, 0f);
            float scale = Mathf.Lerp(0.58f, 1.12f, progress);
            float visAlpha = Mathf.Clamp01(progress * 2.5f);

            if (sr != null)
            {
                sr.gameObject.SetActive(true);
                sr.transform.position = meteorPos;
                sr.transform.localScale = new Vector3(scale, scale, 1f);
                sr.transform.Rotate(0f, 0f, 220f * Time.unscaledDeltaTime);
                sr.color = new Color(1f, 1f, 1f, visAlpha);
            }

            if (flame != null)
            {
                flame.gameObject.SetActive(true);
                flame.transform.position = meteorPos + new Vector3(0f, 0.15f, 0f);
                flame.transform.localScale = new Vector3(scale * 1.1f, scale * (0.9f + progress * 0.6f), 1f);
                flame.color = new Color(1f, 1f, 1f, visAlpha * 0.92f);
            }

            if (shadow != null)
            {
                shadow.gameObject.SetActive(true);
                shadow.transform.position = new Vector3(targetCenter.x, targetCenter.y + 0.05f, 0f);
                float shScale = Mathf.Lerp(0.45f, 1.35f, progress * progress);
                shadow.transform.localScale = new Vector3(shScale, shScale, 1f);
                shadow.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.25f, 0.80f, progress));
            }
        }

        private void SetRingPairActive(int slot, bool active)
        {
            if (bossRings[slot] != null && bossRings[slot].gameObject.activeSelf != active)
                bossRings[slot].gameObject.SetActive(active);
            if (bossFillRings[slot] != null && bossFillRings[slot].gameObject.activeSelf != active)
                bossFillRings[slot].gameObject.SetActive(active);
            if (bossFillDiscs[slot] != null && bossFillDiscs[slot].gameObject.activeSelf != active)
                bossFillDiscs[slot].gameObject.SetActive(active);
        }

        private void HideBossTelegraphsFrom(int startIndex)
        {
            for (int i = startIndex; i < MaxBossRings; i++)
            {
                SetRingPairActive(i, false);
                if (bossConeLines[i] != null && bossConeLines[i].gameObject.activeSelf)
                    bossConeLines[i].gameObject.SetActive(false);
                if (bossConeFills[i] != null && bossConeFills[i].gameObject.activeSelf)
                    bossConeFills[i].gameObject.SetActive(false);
            }
        }

        private void HideMeteorBouldersFrom(int startIndex)
        {
            for (int i = startIndex; i < bossMeteorBoulders.Length; i++)
            {
                if (bossMeteorBoulders[i] != null && bossMeteorBoulders[i].gameObject.activeSelf)
                    bossMeteorBoulders[i].gameObject.SetActive(false);
                if (bossMeteorFlames[i] != null && bossMeteorFlames[i].gameObject.activeSelf)
                    bossMeteorFlames[i].gameObject.SetActive(false);
                if (bossMeteorShadows[i] != null && bossMeteorShadows[i].gameObject.activeSelf)
                    bossMeteorShadows[i].gameObject.SetActive(false);
            }
        }

        private static void DrawLocalEllipse(LineRenderer lr, float rx, float ry, float yOffset, Color color)
        {
            lr.startColor = lr.endColor = color;
            int count = lr.positionCount;
            for (int i = 0; i < count; i++)
            {
                float angle = i * (2f * Mathf.PI / count);
                lr.SetPosition(i, new Vector3(Mathf.Cos(angle) * rx, Mathf.Sin(angle) * ry + yOffset, 0f));
            }
        }
    }
}
