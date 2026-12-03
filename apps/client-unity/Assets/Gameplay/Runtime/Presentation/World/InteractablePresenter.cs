using System;
using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Simulation;
using UnityEngine;

namespace HuyenLo.Probes.Presentation
{
    /// <summary>
    /// Renders 2D visuals for world interactables (SafeAnchor, QuestProp, Chest,
    /// SpecialGate, EdgeExit), Boss telegraph rings, and impact detonation bursts using
    /// imported NSO sprites/frame strips with procedural fallback when unconfigured.
    /// </summary>
    public sealed class InteractablePresenter : MonoBehaviour
    {
        private const int RingSegments = 36;
        private const int MaxBossRings = 4;
        private const float RingFps = 10f;
        private const float BurstDurationSeconds = 0.48f;
        private const float NativeRingRadiusUnits = 302f / (2f * 96f);

        private sealed class AnchorVisual
        {
            public string id;
            public WorldInteractableKind kind;
            public SpriteRenderer pillarRenderer;
            public SpriteRenderer capRenderer;
            public SpriteRenderer auraRenderer;
            public bool usesSpriteAsset;
            public Vector3 basePos;
        }

        private sealed class BurstSlot
        {
            public SpriteRenderer renderer;
            public Sprite[] frames;
            public float elapsed;
            public float duration;
            public bool active;
        }

        [SerializeField] private WorldInteractableSession interactableSession;
        [SerializeField] private BambooProbeCombatSession combatSession;
        [SerializeField] private Material sharedMaterial;
        [SerializeField] private Material spriteMaterial;

        [Header("World Object Sprites")]
        [SerializeField] private Sprite chestSprite;
        [SerializeField] private Sprite gateSprite;
        [SerializeField] private Sprite safeAnchorSprite;
        [SerializeField] private Sprite supplyRackSprite;

        [Header("Animated FX Strips")]
        [SerializeField] private Sprite[] portalRingFrames;
        [SerializeField] private Sprite[] safeRingFrames;
        [SerializeField] private Sprite[] fireRingFrames;
        [SerializeField] private Sprite[] meteorRingFrames;
        [SerializeField] private Sprite[] eruptionFrames;
        [SerializeField] private Sprite[] clawFrames;
        [SerializeField] private Sprite[] meteorImpactFrames;

        private readonly List<AnchorVisual> visuals = new List<AnchorVisual>(8);
        private readonly LineRenderer[] bossRings = new LineRenderer[MaxBossRings];
        private readonly LineRenderer[] bossFillRings = new LineRenderer[MaxBossRings];
        private readonly SpriteRenderer[] bossSpriteTelegraphs = new SpriteRenderer[MaxBossRings];
        private readonly BurstSlot[] bossBursts = new BurstSlot[MaxBossRings];

        private Transform visualRoot;
        private Sprite sharedQuadSprite;
        private Texture2D sharedTexture;
        private Material fallbackLineMaterial;
        private int lastRegisteredCount = -1;

        private bool trackedTelegraphActive;
        private BossActionShape trackedShape;
        private BossPattern trackedPattern;
        private float trackedResolveAt;
        private Vector2 trackedOrigin;
        private int trackedRockCount;
        private Vector2 trackedRock0;
        private Vector2 trackedRock1;
        private Vector2 trackedRock2;

        private static readonly Color SafeAnchorColor = new Color(0.24f, 0.90f, 0.66f, 0.92f);
        private static readonly Color QuestPropColor = new Color(1.00f, 0.88f, 0.40f, 0.92f);
        private static readonly Color ChestClosedColor = new Color(1.00f, 0.77f, 0.24f, 0.95f);
        private static readonly Color ChestClaimedColor = new Color(0.48f, 0.44f, 0.36f, 0.65f);
        private static readonly Color ChestSpriteClaimedTint = new Color(0.55f, 0.52f, 0.48f, 0.72f);
        private static readonly Color GateLockedColor = new Color(1.00f, 0.28f, 0.35f, 0.88f);
        private static readonly Color GateOpenColor = new Color(0.24f, 0.90f, 0.66f, 0.50f);
        private static readonly Color GateSpriteLockedTint = new Color(1.00f, 0.68f, 0.68f, 1.00f);
        private static readonly Color GateSpriteOpenTint = new Color(0.62f, 1.00f, 0.76f, 0.60f);
        private static readonly Color EdgeExitColor = new Color(0.43f, 0.86f, 1.00f, 0.90f);

        private Material ActiveSpriteMaterial => spriteMaterial != null ? spriteMaterial : sharedMaterial;

        private static bool HasFrames(Sprite[] frames) => frames != null && frames.Length > 0;

        private void Awake()
        {
            ResolveDependencies();
            EnsureSharedAssets();
            EnsureBossVisualPool();
            RebuildAnchorVisuals();
        }

        private void OnDestroy()
        {
            if (sharedQuadSprite != null) Destroy(sharedQuadSprite);
            if (sharedTexture != null) Destroy(sharedTexture);
            if (fallbackLineMaterial != null) Destroy(fallbackLineMaterial);
        }

        private void LateUpdate()
        {
            ResolveDependencies();
            if (interactableSession != null && interactableSession.Anchors != null &&
                interactableSession.Anchors.Count != lastRegisteredCount)
            {
                RebuildAnchorVisuals();
            }

            UpdateAnchorVisuals();
            UpdateBossTelegraphs();
            UpdateBossBursts();
        }

        private void ResolveDependencies()
        {
            if (interactableSession == null)
                interactableSession = GetComponent<WorldInteractableSession>() ?? FindAnyObjectByType<WorldInteractableSession>();
            if (combatSession == null)
                combatSession = GetComponent<BambooProbeCombatSession>() ?? FindAnyObjectByType<BambooProbeCombatSession>();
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
                sharedTexture.Apply();
            }

            if (sharedQuadSprite == null)
            {
                sharedQuadSprite = Sprite.Create(
                    sharedTexture,
                    new Rect(0, 0, 16, 16),
                    new Vector2(0.5f, 0f),
                    16f);
            }

            if (visualRoot == null)
            {
                var rootGo = new GameObject("InteractableVisuals");
                rootGo.transform.SetParent(transform, false);
                visualRoot = rootGo.transform;
            }
        }

        private void EnsureBossVisualPool()
        {
            EnsureSharedAssets();
            var mat = ActiveSpriteMaterial;
            for (int i = 0; i < MaxBossRings; i++)
            {
                if (bossRings[i] == null)
                    bossRings[i] = CreateRingRenderer($"BossTelegraphRing_{i}", 185, 0.08f);
                if (bossFillRings[i] == null)
                    bossFillRings[i] = CreateRingRenderer($"BossTelegraphFill_{i}", 186, 0.045f);
                if (bossSpriteTelegraphs[i] == null)
                    bossSpriteTelegraphs[i] = CreateSpriteRenderer($"BossTelegraphSprite_{i}", 185, mat);
                if (bossBursts[i] == null)
                {
                    bossBursts[i] = new BurstSlot
                    {
                        renderer = CreateSpriteRenderer($"BossBurst_{i}", 188, mat)
                    };
                }
            }
        }

        private SpriteRenderer CreateSpriteRenderer(string name, int sortingOrder, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(visualRoot, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = sortingOrder;
            if (mat != null) sr.sharedMaterial = mat;
            go.SetActive(false);
            return sr;
        }

        private LineRenderer CreateRingRenderer(string name, int sortingOrder, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(visualRoot, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.loop = true;
            lr.positionCount = RingSegments;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.sortingOrder = sortingOrder;
            if (sharedMaterial != null) lr.sharedMaterial = sharedMaterial;
            else
            {
                if (fallbackLineMaterial == null) fallbackLineMaterial = new Material(Shader.Find("Sprites/Default"));
                lr.sharedMaterial = fallbackLineMaterial;
            }
            go.SetActive(false);
            return lr;
        }

        public void RebuildAnchorVisuals()
        {
            EnsureSharedAssets();
            for (int i = 0; i < visuals.Count; i++)
            {
                if (visuals[i].pillarRenderer != null)
                    Destroy(visuals[i].pillarRenderer.gameObject);
            }
            visuals.Clear();

            if (interactableSession == null || interactableSession.Anchors == null)
            {
                lastRegisteredCount = 0;
                return;
            }

            var anchors = interactableSession.Anchors;
            lastRegisteredCount = anchors.Count;
            var mat = ActiveSpriteMaterial;

            for (int i = 0; i < anchors.Count; i++)
            {
                var anchor = anchors[i];
                if (anchor == null || string.IsNullOrEmpty(anchor.id)) continue;

                Vector3 pos = anchor.anchor != null ? anchor.anchor.position : Vector3.zero;
                var go = new GameObject($"Interactable_{anchor.kind}_{anchor.id}");
                go.transform.SetParent(visualRoot, false);
                go.transform.position = pos;

                var pillar = go.AddComponent<SpriteRenderer>();
                pillar.sortingOrder = 55;
                if (mat != null) pillar.sharedMaterial = mat;

                var capGo = new GameObject("Beacon");
                capGo.transform.SetParent(go.transform, false);
                var cap = capGo.AddComponent<SpriteRenderer>();
                cap.sprite = sharedQuadSprite;
                cap.sortingOrder = 56;
                if (mat != null) cap.sharedMaterial = mat;

                var auraGo = new GameObject("GroundAura");
                auraGo.transform.SetParent(go.transform, false);
                auraGo.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                var aura = auraGo.AddComponent<SpriteRenderer>();
                aura.sortingOrder = 54;
                if (mat != null) aura.sharedMaterial = mat;
                auraGo.SetActive(false);

                bool usesSprite = ConfigureVisualAppearance(anchor.kind, pillar, cap, aura);

                visuals.Add(new AnchorVisual
                {
                    id = anchor.id,
                    kind = anchor.kind,
                    pillarRenderer = pillar,
                    capRenderer = cap,
                    auraRenderer = aura,
                    usesSpriteAsset = usesSprite,
                    basePos = pos
                });
            }
        }

        private bool ConfigureVisualAppearance(WorldInteractableKind kind, SpriteRenderer pillar, SpriteRenderer cap, SpriteRenderer aura)
        {
            Sprite resolved = null;
            Vector3 scale = Vector3.one;

            switch (kind)
            {
                case WorldInteractableKind.SafeAnchor:
                    resolved = safeAnchorSprite;
                    break;
                case WorldInteractableKind.QuestProp:
                    resolved = supplyRackSprite;
                    break;
                case WorldInteractableKind.Chest:
                    resolved = chestSprite;
                    break;
                case WorldInteractableKind.SpecialGate:
                    resolved = gateSprite;
                    scale = new Vector3(1.25f, 1.25f, 1f);
                    break;
                case WorldInteractableKind.EdgeExit:
                    if (HasFrames(portalRingFrames))
                    {
                        resolved = portalRingFrames[0];
                        scale = new Vector3(0.85f, 0.85f, 1f);
                        pillar.sortingOrder = 54;
                    }
                    break;
            }

            if (resolved != null)
            {
                pillar.sprite = resolved;
                pillar.transform.localScale = scale;
                cap.gameObject.SetActive(false);

                if (kind == WorldInteractableKind.SafeAnchor && HasFrames(safeRingFrames))
                {
                    aura.gameObject.SetActive(true);
                    aura.sprite = safeRingFrames[0];
                    aura.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
                }
                else if (kind == WorldInteractableKind.SpecialGate && HasFrames(fireRingFrames))
                {
                    aura.gameObject.SetActive(true);
                    aura.sprite = fireRingFrames[0];
                    aura.transform.localScale = new Vector3(0.68f, 0.68f, 1f);
                }
                return true;
            }

            pillar.sprite = sharedQuadSprite;
            ConfigureProceduralShape(kind, pillar, cap);
            return false;
        }

        private static void ConfigureProceduralShape(WorldInteractableKind kind, SpriteRenderer pillar, SpriteRenderer cap)
        {
            switch (kind)
            {
                case WorldInteractableKind.SafeAnchor:
                    pillar.transform.localScale = new Vector3(0.28f, 1.35f, 1f);
                    cap.transform.localPosition = new Vector3(0f, 1.45f, 0f);
                    cap.transform.localScale = new Vector3(0.45f, 0.35f, 1f);
                    break;
                case WorldInteractableKind.QuestProp:
                    pillar.transform.localScale = new Vector3(0.90f, 0.85f, 1f);
                    cap.transform.localPosition = new Vector3(0f, 1.05f, 0f);
                    cap.transform.localScale = new Vector3(0.32f, 0.32f, 1f);
                    break;
                case WorldInteractableKind.Chest:
                    pillar.transform.localScale = new Vector3(0.85f, 0.55f, 1f);
                    cap.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                    cap.transform.localScale = new Vector3(0.85f, 0.16f, 1f);
                    break;
                case WorldInteractableKind.SpecialGate:
                    pillar.transform.localScale = new Vector3(0.55f, 4.50f, 1f);
                    cap.transform.localPosition = new Vector3(0f, 4.60f, 0f);
                    cap.transform.localScale = new Vector3(0.80f, 0.35f, 1f);
                    break;
                case WorldInteractableKind.EdgeExit:
                    pillar.transform.localScale = new Vector3(0.95f, 2.20f, 1f);
                    cap.transform.localPosition = new Vector3(0f, 1.10f, 0f);
                    cap.transform.localScale = new Vector3(0.55f, 1.60f, 1f);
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
                if (v.pillarRenderer == null) continue;

                if (v.usesSpriteAsset)
                {
                    UpdateSpriteAnchorVisual(v, i, t);
                    continue;
                }

                UpdateProceduralAnchorVisual(v, i, t);
            }
        }

        private void UpdateSpriteAnchorVisual(AnchorVisual v, int index, float t)
        {
            switch (v.kind)
            {
                case WorldInteractableKind.SafeAnchor:
                    v.pillarRenderer.color = Color.white;
                    if (v.auraRenderer != null && HasFrames(safeRingFrames))
                    {
                        int frame = Mathf.FloorToInt((t * RingFps + index) % safeRingFrames.Length);
                        v.auraRenderer.sprite = safeRingFrames[frame];
                        v.auraRenderer.color = new Color(1f, 1f, 1f, 0.85f + 0.15f * Mathf.Sin(t * 3f + index));
                    }
                    break;

                case WorldInteractableKind.QuestProp:
                    v.pillarRenderer.color = Color.white;
                    break;

                case WorldInteractableKind.Chest:
                    var state = interactableSession.Registry.GetState(v.id);
                    v.pillarRenderer.color = state != null && state.claimed ? ChestSpriteClaimedTint : Color.white;
                    break;

                case WorldInteractableKind.SpecialGate:
                    bool open = interactableSession.IsGateOpen(v.id);
                    v.pillarRenderer.color = open ? GateSpriteOpenTint : GateSpriteLockedTint;
                    if (v.auraRenderer != null)
                    {
                        bool showBarrier = !open && HasFrames(fireRingFrames);
                        if (v.auraRenderer.gameObject.activeSelf != showBarrier)
                            v.auraRenderer.gameObject.SetActive(showBarrier);
                        if (showBarrier)
                        {
                            int frame = Mathf.FloorToInt((t * RingFps + index) % fireRingFrames.Length);
                            v.auraRenderer.sprite = fireRingFrames[frame];
                            v.auraRenderer.color = new Color(1f, 0.52f, 0.52f, 0.82f + 0.16f * Mathf.Sin(t * 6f));
                        }
                    }
                    break;

                case WorldInteractableKind.EdgeExit:
                    if (HasFrames(portalRingFrames))
                    {
                        int frame = Mathf.FloorToInt((t * RingFps + index) % portalRingFrames.Length);
                        v.pillarRenderer.sprite = portalRingFrames[frame];
                    }
                    v.pillarRenderer.color = Color.white;
                    break;
            }
        }

        private void UpdateProceduralAnchorVisual(AnchorVisual v, int index, float t)
        {
            Color color;
            switch (v.kind)
            {
                case WorldInteractableKind.SafeAnchor:
                    color = SafeAnchorColor;
                    if (v.capRenderer != null)
                        v.capRenderer.transform.localPosition = new Vector3(0f, 1.45f + Mathf.Sin(t * 2.5f + index) * 0.06f, 0f);
                    break;
                case WorldInteractableKind.QuestProp:
                    color = QuestPropColor;
                    if (v.capRenderer != null)
                        v.capRenderer.transform.localPosition = new Vector3(0f, 1.05f + Mathf.Sin(t * 3.0f + index) * 0.07f, 0f);
                    break;
                case WorldInteractableKind.Chest:
                    var state = interactableSession.Registry.GetState(v.id);
                    color = state != null && state.claimed ? ChestClaimedColor : ChestClosedColor;
                    break;
                case WorldInteractableKind.SpecialGate:
                    color = interactableSession.IsGateOpen(v.id) ? GateOpenColor : GateLockedColor;
                    break;
                case WorldInteractableKind.EdgeExit:
                    float shimmer = 0.70f + 0.25f * Mathf.Sin(t * 3.5f + index);
                    color = new Color(EdgeExitColor.r, EdgeExitColor.g, EdgeExitColor.b, shimmer);
                    break;
                default:
                    color = Color.white;
                    break;
            }

            v.pillarRenderer.color = color;
            if (v.capRenderer != null)
                v.capRenderer.color = new Color(color.r, color.g, color.b, Mathf.Clamp01(color.a + 0.08f));
        }

        private void UpdateBossTelegraphs()
        {
            var encounter = combatSession != null ? combatSession.BossEncounter : null;
            bool hasTelegraph = combatSession != null && combatSession.HasActiveBossTelegraph && encounter != null;

            if (trackedTelegraphActive && (!hasTelegraph || encounter.ActiveAction.Pattern != trackedPattern || encounter.ActiveAction.StartedAt > trackedResolveAt - 0.05f))
            {
                if (encounter != null && encounter.Clock >= trackedResolveAt - 0.08f)
                    TriggerResolutionBursts();
                trackedTelegraphActive = false;
            }

            if (!hasTelegraph)
            {
                HideBossTelegraphsFrom(0);
                return;
            }

            var action = encounter.ActiveAction;
            trackedTelegraphActive = true;
            trackedShape = action.Shape;
            trackedPattern = action.Pattern;
            trackedResolveAt = action.ResolveAt;
            trackedOrigin = action.OriginPosition;
            trackedRockCount = action.RockZoneCount;
            trackedRock0 = action.RockZone0;
            trackedRock1 = action.RockZone1;
            trackedRock2 = action.RockZone2;

            float duration = Mathf.Max(0.05f, action.ResolveAt - action.StartedAt);
            float progress = Mathf.Clamp01((encounter.Clock - action.StartedAt) / duration);
            float pulse = 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 14f);

            switch (action.Shape)
            {
                case BossActionShape.GroundAoE:
                    ShowTelegraphSlot(0, action.OriginPosition, 5.5f, progress, new Color(1f, 0.35f, 0.12f, pulse), fireRingFrames, false);
                    HideBossTelegraphsFrom(1);
                    break;

                case BossActionShape.ThreeRockZones:
                    Color rockCol = new Color(1f, 0.52f, 0.10f, pulse);
                    int count = Mathf.Clamp(action.RockZoneCount, 0, 3);
                    if (count >= 1) ShowTelegraphSlot(0, action.RockZone0, 1.6f, progress, rockCol, meteorRingFrames, false);
                    if (count >= 2) ShowTelegraphSlot(1, action.RockZone1, 1.6f, progress, rockCol, meteorRingFrames, false);
                    if (count >= 3) ShowTelegraphSlot(2, action.RockZone2, 1.6f, progress, rockCol, meteorRingFrames, false);
                    HideBossTelegraphsFrom(count);
                    break;

                case BossActionShape.FrontalCone:
                    ShowTelegraphSlot(0, action.OriginPosition, 2.8f, progress, new Color(1f, 0.22f, 0.22f, pulse), clawFrames, true);
                    HideBossTelegraphsFrom(1);
                    break;

                default:
                    HideBossTelegraphsFrom(0);
                    break;
            }
        }

        private void TriggerResolutionBursts()
        {
            if (trackedShape == BossActionShape.GroundAoE && HasFrames(eruptionFrames))
            {
                StartBurst(0, trackedOrigin, eruptionFrames, 1.55f);
            }
            else if (trackedShape == BossActionShape.ThreeRockZones && HasFrames(meteorImpactFrames))
            {
                int count = Mathf.Clamp(trackedRockCount, 0, 3);
                if (count >= 1) StartBurst(0, trackedRock0, meteorImpactFrames, 1.05f);
                if (count >= 2) StartBurst(1, trackedRock1, meteorImpactFrames, 1.05f);
                if (count >= 3) StartBurst(2, trackedRock2, meteorImpactFrames, 1.05f);
            }
        }

        private void StartBurst(int slot, Vector2 pos, Sprite[] frames, float scale)
        {
            if (slot < 0 || slot >= MaxBossRings || !HasFrames(frames)) return;
            var burst = bossBursts[slot];
            if (burst == null || burst.renderer == null) return;
            burst.frames = frames;
            burst.elapsed = 0f;
            burst.duration = BurstDurationSeconds;
            burst.active = true;
            burst.renderer.gameObject.SetActive(true);
            burst.renderer.transform.position = new Vector3(pos.x, pos.y + 0.04f, 0f);
            burst.renderer.transform.localScale = new Vector3(scale, scale, 1f);
            burst.renderer.sprite = frames[0];
            burst.renderer.color = Color.white;
        }

        private void UpdateBossBursts()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < MaxBossRings; i++)
            {
                var burst = bossBursts[i];
                if (burst == null || !burst.active || burst.renderer == null) continue;
                burst.elapsed += dt;
                if (burst.elapsed >= burst.duration || !HasFrames(burst.frames))
                {
                    burst.active = false;
                    burst.renderer.gameObject.SetActive(false);
                    continue;
                }

                float u = Mathf.Clamp01(burst.elapsed / burst.duration);
                int idx = Mathf.Min(burst.frames.Length - 1, Mathf.FloorToInt(u * burst.frames.Length));
                burst.renderer.sprite = burst.frames[idx];
                burst.renderer.color = new Color(1f, 1f, 1f, u > 0.72f ? 1f - (u - 0.72f) / 0.28f : 1f);
            }
        }

        private void ShowTelegraphSlot(int slot, Vector2 center, float radius, float progress, Color fallbackColor, Sprite[] frames, bool oneShotSprite)
        {
            if (slot < 0 || slot >= MaxBossRings) return;

            if (HasFrames(frames))
            {
                SetRingPairActive(slot, false);
                var sr = bossSpriteTelegraphs[slot];
                if (sr == null) return;
                sr.gameObject.SetActive(true);
                sr.transform.position = new Vector3(center.x, center.y + 0.04f, 0f);
                if (oneShotSprite)
                {
                    int idx = Mathf.Min(frames.Length - 1, Mathf.FloorToInt(progress * frames.Length));
                    sr.sprite = frames[idx];
                    sr.transform.localScale = Vector3.one * 1.15f;
                    sr.color = new Color(1f, 1f, 1f, 0.92f);
                }
                else
                {
                    int idx = Mathf.FloorToInt((Time.unscaledTime * RingFps + slot) % frames.Length);
                    sr.sprite = frames[idx];
                    float ringScale = Mathf.Max(0.65f, radius / NativeRingRadiusUnits);
                    sr.transform.localScale = new Vector3(ringScale, ringScale, 1f);
                    sr.color = new Color(1f, 1f, 1f, 0.78f + 0.22f * progress);
                }
                return;
            }

            if (bossSpriteTelegraphs[slot] != null && bossSpriteTelegraphs[slot].gameObject.activeSelf)
                bossSpriteTelegraphs[slot].gameObject.SetActive(false);
            DrawProceduralTelegraphCircle(slot, center, radius, progress, fallbackColor);
        }

        private void DrawProceduralTelegraphCircle(int slot, Vector2 center, float radius, float progress, Color color)
        {
            var outer = bossRings[slot];
            var inner = bossFillRings[slot];
            if (outer == null || inner == null) return;

            outer.gameObject.SetActive(true);
            inner.gameObject.SetActive(true);
            outer.startColor = outer.endColor = color;
            inner.startColor = inner.endColor = new Color(1f, 0.82f, 0.20f, color.a * 0.9f);

            float fillRadius = Mathf.Max(0.15f, radius * progress);
            for (int i = 0; i < RingSegments; i++)
            {
                float angle = i * (2f * Mathf.PI / RingSegments);
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                outer.SetPosition(i, new Vector3(center.x + cos * radius, center.y + sin * radius * 0.35f + 0.08f, 0f));
                inner.SetPosition(i, new Vector3(center.x + cos * fillRadius, center.y + sin * fillRadius * 0.35f + 0.08f, 0f));
            }
        }

        private void SetRingPairActive(int slot, bool active)
        {
            if (bossRings[slot] != null && bossRings[slot].gameObject.activeSelf != active)
                bossRings[slot].gameObject.SetActive(active);
            if (bossFillRings[slot] != null && bossFillRings[slot].gameObject.activeSelf != active)
                bossFillRings[slot].gameObject.SetActive(active);
        }

        private void HideBossTelegraphsFrom(int startIndex)
        {
            for (int i = startIndex; i < MaxBossRings; i++)
            {
                SetRingPairActive(i, false);
                if (bossSpriteTelegraphs[i] != null && bossSpriteTelegraphs[i].gameObject.activeSelf)
                    bossSpriteTelegraphs[i].gameObject.SetActive(false);
            }
        }
    }
}
