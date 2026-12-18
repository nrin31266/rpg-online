using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Simulation;
using UnityEngine;

namespace HuyenLo.Probes.Presentation
{
    /// <summary>
    /// Client-side visual presenter for <see cref="GroundLootSession"/> drops implementing NSO's
    /// 3-state ItemMap presentation lifecycle: PopIn -> Resting -> FlyToPicker.
    /// </summary>
    public sealed class GroundLootPresenter : MonoBehaviour
    {
        private enum DropVisualPhase
        {
            PopIn = 0,
            Resting = 1,
            FlyToPicker = 2
        }

        private sealed class ActiveVisual
        {
            public long DropId;
            public GameObject Root;
            public SpriteRenderer IconRenderer;
            public SpriteRenderer GlowRenderer;
            public Vector2 SpawnOrigin;
            public Vector2 AnchorPosition;
            public Vector2 FlyStartPosition;
            public Vector2 FlyTargetPosition;
            public Transform Picker;
            public DropVisualPhase Phase;
            public float PhaseTime;
            public bool IsQuest;
            public bool HasPickupFeedback;
            public string PickupText;
            public Color PickupColor;
        }

        private const float PopInDuration = GroundLootSession.DropLandDelaySeconds;
        private const float PopInArcHeight = 0.46f;
        private const float FlyDuration = 0.34f;

        [SerializeField] private GroundLootSession lootSession;
        [SerializeField] private ArenaEconomySession economy;
        [SerializeField] private BambooProbeMotor motor;

        private readonly Dictionary<long, ActiveVisual> active = new Dictionary<long, ActiveVisual>();
        private readonly Stack<ActiveVisual> visualPool = new Stack<ActiveVisual>(32);
        private readonly List<long> finishedFlyIds = new List<long>(8);
        private GroundLootSession subscribedLoot;
        private Transform lootVisualRoot;
        private ArenaAudioPresenter audioPresenter;

        private Sprite fallbackPouchSprite;
        private Sprite fallbackCoinSprite;
        private Sprite fallbackGlowSprite;

        public int ActiveVisualCount => active.Count;
        private ArenaItemCatalog onlineCatalog;

        public static GroundLootPresenter CreateOnline(Transform zone, ArenaItemCatalog catalog)
        {
            // Set the mode before Awake so no local session or other player's motor is discovered.
            var root = new GameObject("OnlineLoot");
            root.SetActive(false);
            root.transform.SetParent(zone, false);
            var presenter = root.AddComponent<GroundLootPresenter>();
            presenter.onlineCatalog = catalog;
            root.SetActive(true);
            return presenter;
        }

        public void ShowOnline(long id, string template, int rarity, Vector2 position, Vector2 origin)
        {
            var def = onlineCatalog.Get(template);
            HandleDropSpawned(new GroundDropEntry(id, template, 0, 1, rarity, 0, 0, 0, 0, 0, 0,
                position, def?.category == ItemCategory.QuestItem, false, spawnOrigin: origin));
        }

        public void RemoveOnline(long id, Transform picker)
        {
            if (!picker) { DestroyVisual(id); return; }
            if (!active.TryGetValue(id, out var visual)) return;
            visual.Picker = picker;
            HandleDropPickedUp(id, picker.position);
        }

        public void Bind(GroundLootSession session, ArenaEconomySession econ = null, BambooProbeMotor playerMotor = null)
        {
            Unsubscribe();
            ClearAllVisuals();
            lootSession = session;
            economy = econ != null ? econ : economy;
            motor = playerMotor != null ? playerMotor : motor;
            Subscribe();
            SyncExistingEntries();
        }

        private void Awake()
        {
            ResolveReferences();
        }

        private void OnEnable()
        {
            ResolveReferences();
            Subscribe();
            SyncExistingEntries();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnDestroy()
        {
            ClearAllVisuals();
            while (visualPool.Count > 0)
            {
                var pooled = visualPool.Pop();
                if (pooled != null && pooled.Root != null)
                    Destroy(pooled.Root);
            }
            if (lootVisualRoot != null)
                Destroy(lootVisualRoot.gameObject);
            DestroyFallbackSprite(ref fallbackCoinSprite);
            DestroyFallbackSprite(ref fallbackPouchSprite);
            DestroyFallbackSprite(ref fallbackGlowSprite);
        }

        private static void DestroyFallbackSprite(ref Sprite sprite)
        {
            if (sprite == null) return;
            var tex = sprite.texture;
            Destroy(sprite);
            if (tex != null) Destroy(tex);
            sprite = null;
        }

        private Transform EnsureLootVisualRoot()
        {
            if (lootVisualRoot != null) return lootVisualRoot;
            var go = new GameObject("GroundLootVisuals");
            if (onlineCatalog) go.transform.SetParent(transform, false);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            lootVisualRoot = go.transform;
            return lootVisualRoot;
        }

        private void Update()
        {
            if (active.Count == 0) return;

            float dt = Time.deltaTime;
            finishedFlyIds.Clear();

            foreach (var kv in active)
            {
                var v = kv.Value;
                v.PhaseTime += dt;

                switch (v.Phase)
                {
                    case DropVisualPhase.PopIn:
                    {
                        float t = Mathf.Clamp01(v.PhaseTime / PopInDuration);
                        float easeX = 1f - (1f - t) * (1f - t);
                        float curX = Mathf.Lerp(v.SpawnOrigin.x, v.AnchorPosition.x, easeX);
                        float baseEndY = v.AnchorPosition.y + 0.22f;
                        float arc = t < 0.80f
                            ? Mathf.Sin((t / 0.80f) * Mathf.PI) * PopInArcHeight
                            : Mathf.Sin(((t - 0.80f) / 0.20f) * Mathf.PI) * 0.07f;
                        float curY = Mathf.Lerp(v.SpawnOrigin.y, baseEndY, t < 0.80f ? t / 0.80f : 1f) + arc;
                        v.Root.transform.position = new Vector3(curX, curY, 0f);
                        float popScale = t < 0.22f ? Mathf.Lerp(0.62f, 1.0f, t / 0.22f) : 1.0f;
                        v.Root.transform.localScale = new Vector3(popScale, popScale, 1f);
                        if (t >= 1f)
                        {
                            v.Phase = DropVisualPhase.Resting;
                            v.PhaseTime = 0f;
                        }
                        break;
                    }

                    case DropVisualPhase.Resting:
                    {
                        // NSO ItemMap state 1: grounded on the floor with gentle idle float.
                        float hover = Mathf.Sin(v.PhaseTime * 3.2f) * 0.03f;
                        v.Root.transform.position = new Vector3(v.AnchorPosition.x, v.AnchorPosition.y + 0.22f + hover, 0f);
                        v.Root.transform.localScale = Vector3.one;
                        break;
                    }

                    case DropVisualPhase.FlyToPicker:
                    {
                        Vector2 liveTarget = v.Picker ? (Vector2)v.Picker.position + Vector2.up * .62f : motor != null
                            ? motor.Position + Vector2.up * 0.62f
                            : v.FlyTargetPosition + Vector2.up * 0.62f;
                        float t = Mathf.Clamp01(v.PhaseTime / FlyDuration);
                        float ease = t * t * (0.4f + 0.6f * t);
                        Vector2 pos = Vector2.Lerp(v.FlyStartPosition, liveTarget, ease);
                        pos.y += Mathf.Sin(t * Mathf.PI) * 0.20f;
                        v.Root.transform.position = new Vector3(pos.x, pos.y, 0f);
                        float scale = t < 0.50f ? 1f : Mathf.Lerp(1f, 0.24f, (t - 0.50f) / 0.50f);
                        v.Root.transform.localScale = new Vector3(scale, scale, 1f);
                        if (t > 0.72f && v.IconRenderer != null)
                        {
                            Color ic = v.IconRenderer.color;
                            ic.a = Mathf.Clamp01((1f - t) / 0.28f);
                            v.IconRenderer.color = ic;
                        }
                        if (t >= 1f)
                        {
                            if (v.HasPickupFeedback && !string.IsNullOrEmpty(v.PickupText))
                                BambooProbeCombatText.SpawnWorldFeedback(liveTarget + Vector2.up * 0.22f, v.PickupText, v.PickupColor, 0.80f, 1.65f);
                            finishedFlyIds.Add(v.DropId);
                        }
                        break;
                    }
                }
            }

            for (int i = 0; i < finishedFlyIds.Count; i++)
                DestroyVisual(finishedFlyIds[i]);
        }

        private ActiveVisual AcquireVisual(GroundDropEntry entry)
        {
            while (visualPool.Count > 0)
            {
                var recycled = visualPool.Pop();
                if (recycled != null && recycled.Root != null)
                {
                    recycled.Root.name = $"GroundDrop_{entry.DropId}";
                    recycled.Root.SetActive(true);
                    recycled.Root.transform.localScale = Vector3.one;
                    recycled.HasPickupFeedback = false;
                    recycled.PickupText = null;
                    recycled.PickupColor = Color.white;
                    return recycled;
                }
            }
            var root = new GameObject($"GroundDrop_{entry.DropId}");
            root.transform.SetParent(EnsureLootVisualRoot(), worldPositionStays: false);
            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(root.transform, false);
            var iconRenderer = iconGo.AddComponent<SpriteRenderer>();
            iconRenderer.sortingOrder = 215;

            var glowGo = new GameObject("Aura");
            glowGo.transform.SetParent(root.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, -0.06f, 0f);
            var glowRenderer = glowGo.AddComponent<SpriteRenderer>();
            glowRenderer.sprite = EnsureGlowSprite();
            glowRenderer.sortingOrder = 214;

            return new ActiveVisual
            {
                Root = root,
                IconRenderer = iconRenderer,
                GlowRenderer = glowRenderer
            };
        }

        private void HandleDropSpawned(GroundDropEntry entry)
        {
            if (entry == null) return;
            if (active.ContainsKey(entry.DropId)) DestroyVisual(entry.DropId);

            var visual = AcquireVisual(entry);
            var root = visual.Root;
            Vector2 origin = entry.SpawnOrigin;
            float age = lootSession != null ? lootSession.GetDropAge(entry) : 0f;
            bool landed = age >= PopInDuration;
            Vector2 start = landed ? entry.Position + Vector2.up * 0.22f : origin;
            root.transform.position = start;

            Sprite iconSprite = ResolveSprite(entry);
            var iconRenderer = visual.IconRenderer;
            iconRenderer.sprite = iconSprite;
            bool isFallbackProcedural = iconSprite == fallbackPouchSprite || iconSprite == fallbackCoinSprite;
            iconRenderer.color = isFallbackProcedural ? ResolveTint(entry) : Color.white;

            float spriteSize = iconSprite != null ? iconSprite.bounds.size.y : 0.5f;
            float s = spriteSize > 0.01f ? (entry.IsCurrency ? 0.42f : 0.48f) / spriteSize : 1f;
            iconRenderer.transform.localScale = new Vector3(s, s, 1f);

            var glowRenderer = visual.GlowRenderer;
            if (glowRenderer.sprite == null) glowRenderer.sprite = EnsureGlowSprite();
            Color tint = ResolveTint(entry);
            tint.a = 0.65f;
            glowRenderer.color = tint;

            visual.Picker = null;
            visual.DropId = entry.DropId;
            visual.SpawnOrigin = origin;
            visual.AnchorPosition = entry.Position;
            visual.Phase = landed ? DropVisualPhase.Resting : DropVisualPhase.PopIn;
            visual.PhaseTime = landed ? 0f : age;
            visual.IsQuest = entry.IsQuestItem;
            active[entry.DropId] = visual;
        }

        private void HandleDropPickedUp(long dropId, Vector2 pickerPos)
        {
            if (!active.TryGetValue(dropId, out var visual)) return;
            visual.Phase = DropVisualPhase.FlyToPicker;
            visual.PhaseTime = 0f;
            visual.FlyStartPosition = visual.Root.transform.position;
            visual.FlyTargetPosition = pickerPos;
        }

        private void HandleDropPickupFeedback(long dropId, Vector2 pickerPos, string message, Color color)
        {
            if (active.TryGetValue(dropId, out var visual))
            {
                visual.PickupText = message;
                visual.PickupColor = color;
                visual.HasPickupFeedback = true;
                return;
            }
            BambooProbeCombatText.SpawnWorldFeedback(pickerPos + Vector2.up * 0.65f, message, color, 0.80f, 1.65f);
        }

        private void HandleDropRemoved(long dropId)
        {
            DestroyVisual(dropId);
        }

        private void DestroyVisual(long dropId)
        {
            if (!active.TryGetValue(dropId, out var visual)) return;
            active.Remove(dropId);
            ReleaseVisual(visual);
        }

        private void ReleaseVisual(ActiveVisual visual)
        {
            if (visual == null || visual.Root == null) return;
            visual.Root.SetActive(false);
            visual.HasPickupFeedback = false;
            visual.PickupText = null;
            visualPool.Push(visual);
        }

        private void ClearAllVisuals()
        {
            foreach (var kv in active)
                ReleaseVisual(kv.Value);
            active.Clear();
        }

        private void RefreshActiveZone()
        {
            ClearAllVisuals();
            SyncExistingEntries();
        }

        private void SyncExistingEntries()
        {
            if (lootSession == null) return;
            var entries = lootSession.Container.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                if (!active.ContainsKey(entries[i].DropId))
                    HandleDropSpawned(entries[i]);
            }
        }

        public bool TryGetVisualPosition(long dropId, out Vector3 worldPos)
        {
            if (active.TryGetValue(dropId, out var visual) && visual.Root != null)
            {
                worldPos = visual.Root.transform.position;
                return true;
            }

            if (lootSession != null)
            {
                var entry = lootSession.Container.GetByDropId(dropId);
                if (entry != null)
                {
                    worldPos = new Vector3(entry.Position.x, entry.Position.y + 0.22f, 0f);
                    return true;
                }
            }

            worldPos = default;
            return false;
        }

        private Sprite ResolveSprite(GroundDropEntry entry)
        {
            if (entry.IsCurrency)
                return EnsureCoinSprite();

            var catalog = onlineCatalog ? onlineCatalog : economy?.Catalog;
            if (catalog && !string.IsNullOrEmpty(entry.TemplateId))
            {
                var def = catalog.Get(entry.TemplateId);
                if (def != null && def.icon != null)
                    return def.icon;
            }

            if (entry.Category == GroundLootCategory.GoldIngot)
                return EnsureCoinSprite();

            return EnsurePouchSprite();
        }

        private static Color ResolveTint(GroundDropEntry entry)
        {
            if (entry.IsQuestItem) return new Color(1f, 0.78f, 0.25f);
            if (entry.IsCurrency || entry.Category == GroundLootCategory.GoldIngot) return new Color(1f, 0.88f, 0.22f);

            return entry.RarityIndex switch
            {
                1 => new Color(0.32f, 0.90f, 0.48f),
                2 => new Color(0.38f, 0.72f, 1.00f),
                3 => new Color(0.84f, 0.46f, 1.00f),
                _ => new Color(0.94f, 0.94f, 0.90f)
            };
        }

        private void ResolveReferences()
        {
            if (onlineCatalog) return;
            if (lootSession == null) lootSession = GetComponent<GroundLootSession>() ?? FindAnyObjectByType<GroundLootSession>();
            if (economy == null) economy = GetComponent<ArenaEconomySession>() ?? FindAnyObjectByType<ArenaEconomySession>();
            if (motor == null) motor = GetComponent<BambooProbeMotor>() ?? FindAnyObjectByType<BambooProbeMotor>();
            if (audioPresenter == null) audioPresenter = GetComponent<ArenaAudioPresenter>() ?? FindAnyObjectByType<ArenaAudioPresenter>();
        }

        private void Subscribe()
        {
            if (lootSession == null || subscribedLoot == lootSession) return;
            Unsubscribe();
            lootSession.OnActiveZoneChanged += RefreshActiveZone;
            lootSession.OnDropSpawned += HandleDropSpawned;
            lootSession.OnDropPickedUp += HandleDropPickedUp;
            lootSession.OnDropPickupFeedback += HandleDropPickupFeedback;
            lootSession.OnDropRemoved += HandleDropRemoved;
            subscribedLoot = lootSession;
        }

        private void Unsubscribe()
        {
            if (subscribedLoot == null) return;
            subscribedLoot.OnActiveZoneChanged -= RefreshActiveZone;
            subscribedLoot.OnDropSpawned -= HandleDropSpawned;
            subscribedLoot.OnDropPickedUp -= HandleDropPickedUp;
            subscribedLoot.OnDropPickupFeedback -= HandleDropPickupFeedback;
            subscribedLoot.OnDropRemoved -= HandleDropRemoved;
            subscribedLoot = null;
        }

        private Sprite EnsureCoinSprite()
        {
            if (fallbackCoinSprite != null) return fallbackCoinSprite;
            var tex = new Texture2D(12, 12, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < 12; y++)
            {
                for (int x = 0; x < 12; x++)
                {
                    float dx = x - 5.5f;
                    float dy = y - 5.5f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = Color.clear;
                    if (r <= 5.2f) c = r >= 4.0f ? new Color(0.75f, 0.48f, 0.08f, 1f) : new Color(1f, 0.88f, 0.25f, 1f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(false, true);
            fallbackCoinSprite = Sprite.Create(tex, new Rect(0, 0, 12, 12), new Vector2(0.5f, 0.5f), 24f);
            return fallbackCoinSprite;
        }

        private Sprite EnsurePouchSprite()
        {
            if (fallbackPouchSprite != null) return fallbackPouchSprite;
            var tex = new Texture2D(14, 14, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < 14; y++)
            {
                for (int x = 0; x < 14; x++)
                {
                    bool body = x >= 2 && x <= 11 && y >= 1 && y <= 9;
                    bool neck = x >= 4 && x <= 9 && y >= 10 && y <= 12;
                    bool border = body && (x == 2 || x == 11 || y == 1 || y == 9);
                    Color c = Color.clear;
                    if (neck) c = new Color(0.95f, 0.82f, 0.45f, 1f);
                    else if (border) c = new Color(0.32f, 0.22f, 0.14f, 1f);
                    else if (body) c = new Color(0.86f, 0.74f, 0.55f, 1f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(false, true);
            fallbackPouchSprite = Sprite.Create(tex, new Rect(0, 0, 14, 14), new Vector2(0.5f, 0.5f), 28f);
            return fallbackPouchSprite;
        }

        private Sprite EnsureGlowSprite()
        {
            if (fallbackGlowSprite != null) return fallbackGlowSprite;
            var tex = new Texture2D(16, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    float dx = (x - 7.5f) / 7.5f;
                    float dy = (y - 3.5f) / 3.5f;
                    float a = Mathf.Clamp01(1f - (dx * dx + dy * dy));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }
            tex.Apply(false, true);
            fallbackGlowSprite = Sprite.Create(tex, new Rect(0, 0, 16, 8), new Vector2(0.5f, 0.5f), 24f);
            return fallbackGlowSprite;
        }
    }
}
