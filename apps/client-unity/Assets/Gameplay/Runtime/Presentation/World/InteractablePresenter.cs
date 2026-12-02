using System;
using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Simulation;
using UnityEngine;

namespace HuyenLo.Probes.Presentation
{
    /// <summary>
    /// Renders procedural 2D indicators for world interactables (SafeAnchor, QuestProp, Chest,
    /// SpecialGate, EdgeExit) and live Boss telegraph warning rings without per-frame allocations.
    /// </summary>
    public sealed class InteractablePresenter : MonoBehaviour
    {
        private const int RingSegments = 36;
        private const int MaxBossRings = 4;

        private sealed class AnchorVisual
        {
            public string id;
            public WorldInteractableKind kind;
            public SpriteRenderer pillarRenderer;
            public SpriteRenderer capRenderer;
            public Vector3 basePos;
        }

        [SerializeField] private WorldInteractableSession interactableSession;
        [SerializeField] private BambooProbeCombatSession combatSession;
        [SerializeField] private Material sharedMaterial;

        private readonly List<AnchorVisual> visuals = new List<AnchorVisual>(8);
        private readonly LineRenderer[] bossRings = new LineRenderer[MaxBossRings];
        private readonly LineRenderer[] bossFillRings = new LineRenderer[MaxBossRings];
        private Transform visualRoot;
        private Sprite sharedQuadSprite;
        private Texture2D sharedTexture;
        private Material fallbackLineMaterial;
        private int lastRegisteredCount = -1;

        private static readonly Color SafeAnchorColor = new Color(0.24f, 0.90f, 0.66f, 0.92f);
        private static readonly Color QuestPropColor = new Color(1.00f, 0.88f, 0.40f, 0.92f);
        private static readonly Color ChestClosedColor = new Color(1.00f, 0.77f, 0.24f, 0.95f);
        private static readonly Color ChestClaimedColor = new Color(0.48f, 0.44f, 0.36f, 0.65f);
        private static readonly Color GateLockedColor = new Color(1.00f, 0.28f, 0.35f, 0.88f);
        private static readonly Color GateOpenColor = new Color(0.24f, 0.90f, 0.66f, 0.50f);
        private static readonly Color EdgeExitColor = new Color(0.43f, 0.86f, 1.00f, 0.90f);

        private void Awake()
        {
            ResolveDependencies();
            EnsureSharedAssets();
            EnsureBossRingPool();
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

        private void EnsureBossRingPool()
        {
            EnsureSharedAssets();
            for (int i = 0; i < MaxBossRings; i++)
            {
                if (bossRings[i] == null)
                    bossRings[i] = CreateRingRenderer($"BossTelegraphRing_{i}", 185, 0.08f);
                if (bossFillRings[i] == null)
                    bossFillRings[i] = CreateRingRenderer($"BossTelegraphFill_{i}", 186, 0.045f);
            }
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

            for (int i = 0; i < anchors.Count; i++)
            {
                var anchor = anchors[i];
                if (anchor == null || string.IsNullOrEmpty(anchor.id)) continue;

                Vector3 pos = anchor.anchor != null ? anchor.anchor.position : Vector3.zero;
                var go = new GameObject($"Interactable_{anchor.kind}_{anchor.id}");
                go.transform.SetParent(visualRoot, false);
                go.transform.position = pos;

                var pillar = go.AddComponent<SpriteRenderer>();
                pillar.sprite = sharedQuadSprite;
                pillar.sortingOrder = 55;
                if (sharedMaterial != null) pillar.sharedMaterial = sharedMaterial;

                var capGo = new GameObject("Beacon");
                capGo.transform.SetParent(go.transform, false);
                var cap = capGo.AddComponent<SpriteRenderer>();
                cap.sprite = sharedQuadSprite;
                cap.sortingOrder = 56;
                if (sharedMaterial != null) cap.sharedMaterial = sharedMaterial;

                ConfigureVisualShape(anchor.kind, pillar, cap);

                visuals.Add(new AnchorVisual
                {
                    id = anchor.id,
                    kind = anchor.kind,
                    pillarRenderer = pillar,
                    capRenderer = cap,
                    basePos = pos
                });
            }
        }

        private static void ConfigureVisualShape(WorldInteractableKind kind, SpriteRenderer pillar, SpriteRenderer cap)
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

                Color color;
                switch (v.kind)
                {
                    case WorldInteractableKind.SafeAnchor:
                        color = SafeAnchorColor;
                        if (v.capRenderer != null)
                            v.capRenderer.transform.localPosition = new Vector3(0f, 1.45f + Mathf.Sin(t * 2.5f + i) * 0.06f, 0f);
                        break;
                    case WorldInteractableKind.QuestProp:
                        color = QuestPropColor;
                        if (v.capRenderer != null)
                            v.capRenderer.transform.localPosition = new Vector3(0f, 1.05f + Mathf.Sin(t * 3.0f + i) * 0.07f, 0f);
                        break;
                    case WorldInteractableKind.Chest:
                        var state = interactableSession.Registry.GetState(v.id);
                        color = state != null && state.claimed ? ChestClaimedColor : ChestClosedColor;
                        break;
                    case WorldInteractableKind.SpecialGate:
                        color = interactableSession.IsGateOpen(v.id) ? GateOpenColor : GateLockedColor;
                        break;
                    case WorldInteractableKind.EdgeExit:
                        float shimmer = 0.70f + 0.25f * Mathf.Sin(t * 3.5f + i);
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
        }

        private void UpdateBossTelegraphs()
        {
            if (combatSession == null || !combatSession.HasActiveBossTelegraph)
            {
                HideAllBossRings();
                return;
            }

            var encounter = combatSession.BossEncounter;
            var action = encounter.ActiveAction;
            float duration = Mathf.Max(0.05f, action.ResolveAt - action.StartedAt);
            float progress = Mathf.Clamp01((encounter.Clock - action.StartedAt) / duration);
            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 14f);

            switch (action.Shape)
            {
                case BossActionShape.GroundAoE:
                    DrawTelegraphCircle(0, action.OriginPosition, 5.5f, progress, new Color(1f, 0.35f, 0.12f, pulse));
                    HideBossRingsFrom(1);
                    break;

                case BossActionShape.ThreeRockZones:
                    Color rockCol = new Color(1f, 0.52f, 0.10f, pulse);
                    int count = Mathf.Clamp(action.RockZoneCount, 0, 3);
                    if (count >= 1) DrawTelegraphCircle(0, action.RockZone0, 1.6f, progress, rockCol);
                    if (count >= 2) DrawTelegraphCircle(1, action.RockZone1, 1.6f, progress, rockCol);
                    if (count >= 3) DrawTelegraphCircle(2, action.RockZone2, 1.6f, progress, rockCol);
                    HideBossRingsFrom(count);
                    break;

                case BossActionShape.FrontalCone:
                    DrawTelegraphCircle(0, action.OriginPosition, 2.8f, progress, new Color(1f, 0.22f, 0.22f, pulse));
                    HideBossRingsFrom(1);
                    break;

                default:
                    HideAllBossRings();
                    break;
            }
        }

        private void DrawTelegraphCircle(int slot, Vector2 center, float radius, float progress, Color color)
        {
            if (slot < 0 || slot >= MaxBossRings) return;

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

        private void HideAllBossRings() => HideBossRingsFrom(0);

        private void HideBossRingsFrom(int startIndex)
        {
            for (int i = startIndex; i < MaxBossRings; i++)
            {
                if (bossRings[i] != null && bossRings[i].gameObject.activeSelf)
                    bossRings[i].gameObject.SetActive(false);
                if (bossFillRings[i] != null && bossFillRings[i].gameObject.activeSelf)
                    bossFillRings[i].gameObject.SetActive(false);
            }
        }
    }
}
