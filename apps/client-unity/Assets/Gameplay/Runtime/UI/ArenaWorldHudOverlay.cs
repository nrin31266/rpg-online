using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    [DefaultExecutionOrder(200)]
    public sealed class ArenaWorldHudOverlay : MonoBehaviour
    {
        [SerializeField] private ArenaUiRouter router;
        [SerializeField] private RectTransform mobContainer;
        [SerializeField] private RectTransform npcContainer;
        [SerializeField] private Image focusMarker;

        private sealed class MobEntry
        {
            public RectTransform root;
            public Image hpFill;
            public TMP_Text label;
            public TMP_Text status;
            public bool lastActive;
            public float lastWidth = -1f;
            public float lastHeight = -1f;
            public float lastFill = -1f;
            public int lastElement = -1;
            public string lastLabel;
            public string lastStatus;
        }

        private sealed class NpcEntry
        {
            public RectTransform root;
            public TMP_Text label;
            public TMP_Text questMarker;
            public TMP_Text speech;
            public RectTransform speechTail;
            public bool lastActive;
            public string lastLabel;
            public NpcQuestMarker lastMarker;
        }

        private sealed class ArrowIndicator
        {
            public RectTransform root;
            public RectTransform iconRt;
            public Image icon;
            public TMP_Text label;
            public bool lastActive;
            public string lastLabel;
        }

        private sealed class FloatingTextEntry
        {
            public RectTransform root;
            public CanvasGroup group;
            public Image critIcon;
            public TMP_Text label;
            public Vector3 worldOrigin;
            public float spawnTime;
            public bool active;
        }

        private readonly List<MobEntry> mobEntries = new List<MobEntry>();
        private readonly List<NpcEntry> npcEntries = new List<NpcEntry>();
        private readonly List<FloatingTextEntry> floatingTexts = new List<FloatingTextEntry>(24);
        private ArrowIndicator leftExitArrow;
        private ArrowIndicator rightExitArrow;
        private ArrowIndicator questGuideArrow;
        private Transform extraArrowRoot;
        private Transform floatingTextRoot;
        private Camera cachedCam;
        private RectTransform selfRect;
        private bool lastMarkerActive;
        private Sprite lastMarkerSprite;
        private int speakingNpc = -1;
        private float speechEndsAt;
        private string speechLine;
        private int lastQuestDistMeters = int.MinValue;
        private RectTransform playerSpeechRoot;
        private RectTransform playerSpeechTail;
        private TMP_Text playerSpeechText;
        private float playerSpeechEndsAt;
        private string playerSpeechLine;
        private RectTransform worldInteractCueRoot;
        private TMP_Text worldInteractCueText;
        private Collider2D cameraBoundsCollider;

        public void ShowNpcSpeech(int npcIndex, string line)
        {
            speakingNpc = npcIndex;
            speechLine = line;
            speechEndsAt = Time.unscaledTime + 5f;
        }

        public void ShowPlayerSpeech(string message, float duration = 5f)
        {
            if (string.IsNullOrEmpty(message)) return;
            playerSpeechLine = message;
            playerSpeechEndsAt = Time.unscaledTime + Mathf.Max(0.5f, duration);
        }

        private void Awake()
        {
            selfRect = (RectTransform)transform;
            cachedCam = Camera.main;
            var subCanvas = GetComponent<Canvas>();
            if (subCanvas == null)
            {
                subCanvas = gameObject.AddComponent<Canvas>();
                subCanvas.overrideSorting = false;
                subCanvas.pixelPerfect = false;
            }
            EnsureExtraArrows();
        }

        private void OnEnable()
        {
            BambooProbeCombatText.OnFloatingSpawn += HandleFloatingSpawn;
        }

        private void OnDisable()
        {
            BambooProbeCombatText.OnFloatingSpawn -= HandleFloatingSpawn;
        }

        private void LateUpdate()
        {
            if (router == null) router = GetComponentInParent<ArenaUiRouter>();
            if (cachedCam == null || !cachedCam.isActiveAndEnabled) cachedCam = Camera.main;
            if (router == null || cachedCam == null || router.Combat == null) return;
            if (selfRect == null) selfRect = (RectTransform)transform;
            EnsureExtraArrows();

            bool focusShown = UpdateMobs(cachedCam);
            UpdateNpcs(cachedCam, focusShown);
            UpdatePlayerSpeech(cachedCam);
            UpdateWorldInteractCue(cachedCam);
            UpdateArrows(cachedCam);
            UpdateFloatingTexts(cachedCam);
        }

        private void EnsureExtraArrows()
        {
            if (extraArrowRoot == null && router != null && router.Theme != null)
            {
                var go = ArenaUiStyle.CreateRect("ArrowsLayer", transform);
                ArenaUiStyle.Stretch(go);
                extraArrowRoot = go;

                leftExitArrow = CreateArrowIndicator("LeftExitArrow", go, router.Theme, router.Theme.arrowLeft, new Vector2(22, 20), "Khu trước");
                rightExitArrow = CreateArrowIndicator("RightExitArrow", go, router.Theme, router.Theme.arrowRight, new Vector2(22, 20), "Khu kế");
                questGuideArrow = CreateArrowIndicator("QuestGuideArrow", go, router.Theme, router.Theme.questGuideArrow, new Vector2(24, 24), "Nhiệm vụ");
            }
            if (floatingTextRoot == null && router != null && router.Theme != null)
            {
                var ftGo = ArenaUiStyle.CreateRect("FloatingTextLayer", transform);
                ArenaUiStyle.Stretch(ftGo);
                floatingTextRoot = ftGo;
                while (floatingTexts.Count < 24)
                    floatingTexts.Add(CreateFloatingTextEntry(ftGo, router.Theme));
            }
        }

        private bool UpdateMobs(Camera cam)
        {
            var combat = router.Combat;
            var theme = router.Theme;
            var mobs = combat.Mobs;
            if (mobs == null || mobContainer == null) return false;

            while (mobEntries.Count < mobs.Length)
                mobEntries.Add(CreateMobEntry(mobContainer, theme));

            bool focusShown = false;
            Vector2 canvasSize = selfRect.rect.size;
            for (int i = 0; i < mobs.Length; i++)
            {
                var m = mobs[i];
                var entry = mobEntries[i];
                if (!combat.CombatEnabled || m.hp <= 0 || m.view == null)
                {
                    if (entry.lastActive)
                    {
                        entry.root.gameObject.SetActive(false);
                        entry.lastActive = false;
                    }
                    continue;
                }

                float height = Mathf.Max(1.85f, m.view.Definition.statusSize.y * m.view.Definition.visualScale * (m.IsLinhBien ? 1.25f : 1f) + 0.2f);
                // Project the interpolated visual transform so world bars and focus markers glide smoothly with camera motion.
                Vector3 worldAnchor = m.view.transform.position + Vector3.up * height;
                Vector3 vp = cam.WorldToViewportPoint(worldAnchor);
                if (vp.z <= 0f || vp.x < -0.08f || vp.x > 1.08f || vp.y < -0.08f || vp.y > 1.08f)
                {
                    if (entry.lastActive)
                    {
                        entry.root.gameObject.SetActive(false);
                        entry.lastActive = false;
                    }
                    continue;
                }

                if (!entry.lastActive)
                {
                    entry.root.gameObject.SetActive(true);
                    entry.lastActive = true;
                }

                Vector2 pos = new Vector2((vp.x - 0.5f) * canvasSize.x, (vp.y - 0.5f) * canvasSize.y);
                if ((entry.root.anchoredPosition - pos).sqrMagnitude > 0.04f)
                    entry.root.anchoredPosition = pos;

                // Shorter, chunkier elemental HP bars (Fire vs Ice)
                float barW = m.IsLinhBien ? 58f : m.view.Definition.boss ? 74f : 44f;
                float barH = m.IsLinhBien ? 11f : m.view.Definition.boss ? 12f : 10f;
                if (Mathf.Abs(entry.lastWidth - barW) > 0.1f || Mathf.Abs(entry.lastHeight - barH) > 0.1f)
                {
                    entry.lastWidth = barW;
                    entry.lastHeight = barH;
                    entry.root.sizeDelta = new Vector2(barW, barH);
                }

                int elemIdx = (int)m.element;
                if (entry.lastElement != elemIdx && theme != null)
                {
                    entry.lastElement = elemIdx;
                    Sprite barSp = m.element == BambooProbeCombatSession.MobElement.Ice
                        ? (theme.meterMobIce != null ? theme.meterMobIce : theme.meterMp)
                        : (theme.meterMobFire != null ? theme.meterMobFire : theme.meterHp);
                    entry.hpFill.sprite = barSp;
                }

                float fill = m.stats.hp > 0 ? Mathf.Clamp01((float)m.hp / m.stats.hp) : 0f;
                if (Mathf.Abs(entry.lastFill - fill) > 0.002f)
                {
                    entry.lastFill = fill;
                    entry.hpFill.fillAmount = fill;
                }

                string lbl = m.IsLinhBien ? "Linh Biến" : m.view.Definition.boss ? "Huyền Nham Cự Thú" : "";
                if (entry.lastLabel != lbl)
                {
                    entry.lastLabel = lbl;
                    entry.label.text = lbl;
                }

                string st = combat.SkillsEnabled
                    ? (combat.Clock < m.frozenUntil ? "Đóng Băng"
                        : combat.Clock < m.slowUntil ? "Làm Chậm"
                        : combat.Clock < m.burnUntil ? "Bỏng" : "")
                    : "";
                if (entry.lastStatus != st)
                {
                    entry.lastStatus = st;
                    entry.status.text = st;
                }

                if (i == combat.Focus && focusMarker != null && theme != null)
                {
                    focusShown = true;
                    float markerOffsetY = string.IsNullOrEmpty(lbl) ? 12f : 28f;
                    bool pinned = combat.Selection == BambooProbeCombatSession.FocusMode.Explicit;
                    Sprite sp = pinned && theme.focusPinned != null ? theme.focusPinned : theme.focusAuto;
                    Vector2 sz = pinned && theme.focusPinned != null ? new Vector2(22f, 19f) : new Vector2(15f, 13f);
                    ShowFocus(sp, sz, pos, markerOffsetY);
                }
            }

            return focusShown;
        }

        private void UpdateNpcs(Camera cam, bool mobFocusShown)
        {
            var arena = router.Arena;
            var theme = router.Theme;
            if (arena == null || arena.Npcs == null || npcContainer == null) return;

            while (npcEntries.Count < arena.Npcs.Length)
                npcEntries.Add(CreateNpcEntry(npcContainer, theme));

            bool npcFocusShown = false;
            Vector2 canvasSize = selfRect.rect.size;
            for (int i = 0; i < arena.Npcs.Length; i++)
            {
                var npc = arena.Npcs[i];
                var entry = npcEntries[i];
                if (npc.view == null)
                {
                    if (entry.lastActive) { entry.root.gameObject.SetActive(false); entry.lastActive = false; }
                    continue;
                }
                Vector3 vp = cam.WorldToViewportPoint(npc.view.transform.position + Vector3.up * 1.95f);
                if (vp.z <= 0f || vp.x < -0.1f || vp.x > 1.1f || vp.y < -0.1f || vp.y > 1.1f)
                {
                    if (entry.lastActive) { entry.root.gameObject.SetActive(false); entry.lastActive = false; }
                    continue;
                }
                if (!entry.lastActive) { entry.root.gameObject.SetActive(true); entry.lastActive = true; }
                Vector2 pos = new Vector2((vp.x - 0.5f) * canvasSize.x, (vp.y - 0.5f) * canvasSize.y);
                if ((entry.root.anchoredPosition - pos).sqrMagnitude > 0.04f)
                    entry.root.anchoredPosition = pos;
                if (entry.lastLabel != npc.label)
                {
                    entry.lastLabel = npc.label;
                    entry.label.text = npc.label;
                }
                NpcQuestMarker marker = router.QuestSession != null
                    ? router.QuestSession.GetNpcMarker((NpcId)i)
                    : NpcQuestMarker.None;
                if (entry.lastMarker != marker && entry.questMarker != null)
                {
                    entry.lastMarker = marker;
                    bool showMarker = marker != NpcQuestMarker.None;
                    if (entry.questMarker.gameObject.activeSelf != showMarker)
                        entry.questMarker.gameObject.SetActive(showMarker);
                    if (showMarker)
                    {
                        entry.questMarker.text = marker == NpcQuestMarker.TurnInQuestion ? "?" : "!";
                        entry.questMarker.color = marker == NpcQuestMarker.TurnInQuestion
                            ? new Color(0.32f, 0.96f, 0.56f)
                            : ArenaUiStyle.TextGold;
                    }
                }
                bool talking = i == speakingNpc && Time.unscaledTime < speechEndsAt && !router.HasBlockingModal;
                var speechRect = (RectTransform)entry.speech.transform.parent;
                var bubble = speechRect.gameObject;
                if (bubble.activeSelf != talking) bubble.SetActive(talking);
                if (talking)
                {
                    if (entry.speech.text != speechLine) entry.speech.text = speechLine;
                    float maxOffset = Mathf.Max(0f, canvasSize.x * 0.5f - 130f);
                    float clampedX = Mathf.Clamp(pos.x, -maxOffset, maxOffset);
                    float bubbleY = marker != NpcQuestMarker.None ? 44f : 28f;
                    speechRect.anchoredPosition = new Vector2(clampedX - pos.x, bubbleY);
                    if (entry.speechTail != null)
                        entry.speechTail.anchoredPosition = new Vector2(Mathf.Clamp(pos.x - clampedX, -96f, 96f), 6f);
                }

                if (!mobFocusShown && i == router.FocusedNpcIndex && focusMarker != null && theme != null)
                {
                    npcFocusShown = true;
                    bool pinned = router.IsNpcFocusPinned;
                    Sprite sp = pinned && theme.focusPinned != null ? theme.focusPinned : theme.focusAuto;
                    Vector2 sz = pinned && theme.focusPinned != null ? new Vector2(22f, 19f) : new Vector2(15f, 13f);
                    float markerOffsetY = talking ? 108f : marker != NpcQuestMarker.None ? 42f : 22f;
                    ShowFocus(sp, sz, pos, markerOffsetY);
                }
            }

            if (!mobFocusShown && !npcFocusShown && focusMarker != null && lastMarkerActive)
            {
                focusMarker.enabled = false;
                focusMarker.gameObject.SetActive(false);
                lastMarkerActive = false;
            }
        }

        private void ShowFocus(Sprite sprite, Vector2 size, Vector2 position, float offsetY)
        {
            if (!lastMarkerActive)
            {
                focusMarker.gameObject.SetActive(true);
                focusMarker.enabled = true;
                lastMarkerActive = true;
            }
            if (lastMarkerSprite != sprite)
            {
                focusMarker.sprite = sprite;
                focusMarker.rectTransform.sizeDelta = size;
                lastMarkerSprite = sprite;
            }
            float bob = Mathf.Sin(Time.unscaledTime * 5f) * 2.5f;
            focusMarker.rectTransform.anchoredPosition = position + new Vector2(0f, offsetY + bob);
        }

        private void UpdateArrows(Camera cam)
        {
            if (extraArrowRoot == null) return;
            Vector2 canvasSize = selfRect.rect.size;
            float bob = Mathf.Sin(Time.unscaledTime * 5.2f) * 5f;

            void PlaceWorldExit(ArrowIndicator arr, Vector3 worldPos, bool faceLeft)
            {
                if (arr == null) return;
                if (!router.ShowExitArrows)
                {
                    if (arr.lastActive) { arr.root.gameObject.SetActive(false); arr.lastActive = false; }
                    return;
                }
                Vector3 vp = cam.WorldToViewportPoint(worldPos);
                bool visible = vp.z > 0f && vp.x >= -0.05f && vp.x <= 1.05f && vp.y >= -0.05f && vp.y <= 1.05f;
                if (!visible)
                {
                    if (arr.lastActive) { arr.root.gameObject.SetActive(false); arr.lastActive = false; }
                    return;
                }
                if (!arr.lastActive) { arr.root.gameObject.SetActive(true); arr.lastActive = true; }
                Vector2 pos = new Vector2((vp.x - 0.5f) * canvasSize.x, (vp.y - 0.5f) * canvasSize.y);
                arr.root.anchoredPosition = pos + new Vector2(faceLeft ? -bob : bob, 0f);
                arr.iconRt.localScale = Vector3.one;
                arr.iconRt.localRotation = Quaternion.identity;
            }

            if (cameraBoundsCollider == null)
            {
                var confiner = FindAnyObjectByType<CinemachineConfiner2D>();
                if (confiner != null) cameraBoundsCollider = confiner.BoundingShape2D;
                if (cameraBoundsCollider == null)
                {
                    var boundsGo = GameObject.Find("CameraBounds");
                    if (boundsGo != null) cameraBoundsCollider = boundsGo.GetComponent<Collider2D>();
                }
            }
            float rightExitX = cameraBoundsCollider != null ? cameraBoundsCollider.bounds.max.x - 1.1f : 124.9f;
            PlaceWorldExit(leftExitArrow, new Vector3(1.1f, 3.35f, 0f), faceLeft: true);
            PlaceWorldExit(rightExitArrow, new Vector3(rightExitX, 4.1f, 0f), faceLeft: false);

            // Quest Guide Arrow
            if (questGuideArrow == null) return;
            if (!router.ShowQuestArrow || router.Arena == null || router.Combat == null)
            {
                if (questGuideArrow.lastActive) { questGuideArrow.root.gameObject.SetActive(false); questGuideArrow.lastActive = false; }
                lastQuestDistMeters = int.MinValue;
                return;
            }

            Vector3 targetWorld = new Vector3(11.5f, 4.1f, 0f);
            string targetOnScreenLabel = "NV · Phong Du";
            bool wantQ6 = router.TrackedQuestIndex == 1 || (router.TrackedQuestIndex == 0 && router.Combat.PlayerClass == 0);
            if (wantQ6)
            {
                if (router.Arena.Npcs != null && router.Arena.Npcs.Length > 4 && router.Arena.Npcs[4].view != null)
                    targetWorld = router.Arena.Npcs[4].view.transform.position + Vector3.up * 2.65f;
            }
            else
            {
                targetOnScreenLabel = "NV · Boss";
                var mobs = router.Combat.Mobs;
                if (mobs != null)
                {
                    for (int i = 0; i < mobs.Length; i++)
                    {
                        if (mobs[i].view != null && mobs[i].view.Definition != null && mobs[i].view.Definition.boss)
                        {
                            targetWorld = (mobs[i].hp > 0 ? mobs[i].view.transform.position : (Vector3)mobs[i].home) + Vector3.up * 3.4f;
                            break;
                        }
                    }
                }
            }

            Vector3 playerPos = router.Combat.transform.position;
            float dx = targetWorld.x - playerPos.x;
            Vector3 tvp = cam.WorldToViewportPoint(targetWorld);
            if (!questGuideArrow.lastActive) { questGuideArrow.root.gameObject.SetActive(true); questGuideArrow.lastActive = true; }

            if (tvp.z > 0f && tvp.x >= 0.08f && tvp.x <= 0.92f && Mathf.Abs(dx) <= 6f)
            {
                // Target is nearby on screen: point down with crisp vertical bob
                Vector2 tPos = new Vector2((tvp.x - 0.5f) * canvasSize.x, (tvp.y - 0.5f) * canvasSize.y);
                questGuideArrow.root.anchoredPosition = tPos + new Vector2(0f, 12f + Mathf.Abs(bob) * 0.8f);
                questGuideArrow.iconRt.localScale = Vector3.one;
                questGuideArrow.iconRt.localRotation = Quaternion.Euler(0f, 0f, -90f);
                lastQuestDistMeters = int.MinValue;
                if (questGuideArrow.lastLabel != targetOnScreenLabel)
                {
                    questGuideArrow.lastLabel = targetOnScreenLabel;
                    questGuideArrow.label.text = targetOnScreenLabel;
                }
            }
            else
            {
                // Point horizontally along left or right margin toward target
                bool rightSide = dx >= 0f;
                float edgeX = rightSide ? (canvasSize.x * 0.44f + bob) : (-canvasSize.x * 0.44f - bob);
                questGuideArrow.root.anchoredPosition = new Vector2(edgeX, 18f);
                questGuideArrow.iconRt.localScale = new Vector3(rightSide ? 1f : -1f, 1f, 1f);
                questGuideArrow.iconRt.localRotation = Quaternion.identity;
                int meters = Mathf.RoundToInt(Mathf.Abs(dx));
                if (meters != lastQuestDistMeters)
                {
                    lastQuestDistMeters = meters;
                    string nextQLabel = $"NV · {meters}m";
                    questGuideArrow.lastLabel = nextQLabel;
                    questGuideArrow.label.text = nextQLabel;
                }
            }
        }

        private void HandleFloatingSpawn(Vector3 worldPos, int value, bool critical, bool isPlayer, Sprite critIcon)
        {
            if (router == null) router = GetComponentInParent<ArenaUiRouter>();
            EnsureExtraArrows();
            if (floatingTexts.Count == 0) return;

            FloatingTextEntry chosen = null;
            float oldestTime = float.MaxValue;
            for (int i = 0; i < floatingTexts.Count; i++)
            {
                var candidate = floatingTexts[i];
                if (!candidate.active) { chosen = candidate; break; }
                if (candidate.spawnTime < oldestTime) { oldestTime = candidate.spawnTime; chosen = candidate; }
            }
            if (chosen == null) return;

            chosen.worldOrigin = worldPos + Vector3.up * 2.15f;
            chosen.spawnTime = Time.unscaledTime;
            chosen.active = true;
            chosen.label.text = BambooProbeCombatText.Label(value, critical);
            chosen.label.fontSize = value < 0 ? 22f * BambooProbeCombatText.CurrentFeedbackScale : (critical ? 27f : 22f);
            chosen.label.color = BambooProbeCombatText.Tint(value, critical, isPlayer);

            Sprite icon = critical && value > 0 ? (critIcon != null ? critIcon : BambooProbeCombatText.CritIcon) : null;
            bool hasIcon = icon != null;
            if (chosen.critIcon.gameObject.activeSelf != hasIcon)
                chosen.critIcon.gameObject.SetActive(hasIcon);
            if (hasIcon) chosen.critIcon.sprite = icon;

            chosen.group.alpha = 1f;
            if (!chosen.root.gameObject.activeSelf)
                chosen.root.gameObject.SetActive(true);
        }

        private void UpdateFloatingTexts(Camera cam)
        {
            if (floatingTexts.Count == 0) return;
            float now = Time.unscaledTime;
            Vector2 canvasSize = selfRect.rect.size;
            for (int i = 0; i < floatingTexts.Count; i++)
            {
                var entry = floatingTexts[i];
                if (!entry.active) continue;
                float age = now - entry.spawnTime;
                if (age < 0f || age > 0.85f)
                {
                    entry.active = false;
                    entry.root.gameObject.SetActive(false);
                    continue;
                }
                float t = Mathf.Clamp01(age / 0.85f);
                float rise = 0.85f * (1f - (1f - t) * (1f - t));
                Vector3 vp = cam.WorldToViewportPoint(entry.worldOrigin + Vector3.up * rise);
                if (vp.z <= 0f) continue;
                entry.root.anchoredPosition = new Vector2((vp.x - 0.5f) * canvasSize.x, (vp.y - 0.5f) * canvasSize.y);
                entry.group.alpha = age <= 0.60f ? 1f : Mathf.InverseLerp(0.85f, 0.60f, age);
            }
        }

        private static FloatingTextEntry CreateFloatingTextEntry(Transform parent, ArenaUiTheme theme)
        {
            var root = ArenaUiStyle.CreateRect("FloatingText", parent);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(180f, 34f);

            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            var hlg = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var iconGo = ArenaUiStyle.CreateRect("CritIcon", root);
            iconGo.sizeDelta = new Vector2(24f, 24f);
            var iconImg = iconGo.gameObject.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            iconGo.gameObject.SetActive(false);

            var lbl = ArenaUiStyle.CreateText("Value", root, theme, "", 22f, Color.white, TextAlignmentOptions.Center, bold: true, outlined: true);
            lbl.raycastTarget = false;
            var fitter = lbl.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            root.gameObject.SetActive(false);
            return new FloatingTextEntry { root = root, group = group, critIcon = iconImg, label = lbl };
        }

        private static ArrowIndicator CreateArrowIndicator(string name, Transform parent, ArenaUiTheme theme, Sprite sprite, Vector2 iconSize, string initialLabel)
        {
            var root = ArenaUiStyle.CreateRect(name, parent);
            root.sizeDelta = new Vector2(96f, 44f);
            var iconImg = ArenaUiStyle.CreateRect("Icon", root).gameObject.AddComponent<Image>();
            iconImg.sprite = sprite;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            iconImg.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            iconImg.rectTransform.sizeDelta = iconSize;

            var lbl = ArenaUiStyle.CreateText("Label", root, theme, initialLabel, 11f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, outlined: true);
            lbl.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            lbl.rectTransform.sizeDelta = new Vector2(96f, 16f);
            root.gameObject.SetActive(false);
            return new ArrowIndicator { root = root, iconRt = iconImg.rectTransform, icon = iconImg, label = lbl };
        }

        private static MobEntry CreateMobEntry(Transform parent, ArenaUiTheme theme)
        {
            var root = ArenaUiStyle.CreateRect("MobBar", parent);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(44, 10);

            var bg = root.gameObject.AddComponent<Image>();
            bg.color = new Color(0.06f, 0.05f, 0.08f, 0.94f);
            bg.raycastTarget = false;

            var fill = ArenaUiStyle.CreateRect("Fill", root).gameObject.AddComponent<Image>();
            ArenaUiStyle.Stretch(fill.rectTransform, 1f, 1f, 1f, 1f);
            fill.sprite = theme != null ? (theme.meterMobFire != null ? theme.meterMobFire : theme.meterHp) : null;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.raycastTarget = false;

            var lbl = ArenaUiStyle.CreateText("Name", root, theme, "", 12f, ArenaUiStyle.TextGold, TextAlignmentOptions.Bottom, bold: true, outlined: true);
            lbl.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            lbl.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            lbl.rectTransform.pivot = new Vector2(0.5f, 0f);
            lbl.rectTransform.anchoredPosition = new Vector2(0, 3);
            lbl.rectTransform.sizeDelta = new Vector2(180, 18);

            var st = ArenaUiStyle.CreateText("Status", root, theme, "", 11f, new Color(0.68f, 0.90f, 1f), TextAlignmentOptions.Top, bold: true, outlined: true);
            st.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            st.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            st.rectTransform.pivot = new Vector2(0.5f, 1f);
            st.rectTransform.anchoredPosition = new Vector2(0, -2);
            st.rectTransform.sizeDelta = new Vector2(150, 16);

            root.gameObject.SetActive(false);
            return new MobEntry { root = root, hpFill = fill, label = lbl, status = st };
        }

        private static NpcEntry CreateNpcEntry(Transform parent, ArenaUiTheme theme)
        {
            var root = ArenaUiStyle.CreateRect("NpcLabel", parent);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0f);
            root.sizeDelta = new Vector2(160, 42);

            var lbl = ArenaUiStyle.CreateText("Name", root, theme, "", 12.5f, new Color(0.96f, 0.94f, 0.72f), TextAlignmentOptions.Center, bold: true, outlined: true);
            lbl.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            lbl.rectTransform.pivot = new Vector2(0.5f, 0f);
            lbl.rectTransform.anchoredPosition = Vector2.zero;
            lbl.rectTransform.sizeDelta = new Vector2(150, 18);

            var questMarker = ArenaUiStyle.CreateText("QuestMarker", root, theme, "", 16f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, outlined: true);
            questMarker.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            questMarker.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            questMarker.rectTransform.pivot = new Vector2(0.5f, 0f);
            questMarker.rectTransform.anchoredPosition = new Vector2(0f, 19f);
            questMarker.rectTransform.sizeDelta = new Vector2(28f, 22f);
            questMarker.gameObject.SetActive(false);

            var speechRoot = ArenaUiStyle.CreateRect("Speech", root);
            speechRoot.anchorMin = speechRoot.anchorMax = new Vector2(0.5f, 0f);
            speechRoot.pivot = new Vector2(0.5f, 0f);
            speechRoot.anchoredPosition = new Vector2(0f, 28f);
            speechRoot.sizeDelta = new Vector2(242f, 64f);

            var tail = ArenaUiStyle.CreateRect("Tail", speechRoot).gameObject.AddComponent<Image>();
            tail.sprite = theme != null ? theme.tooltipTail : null;
            tail.enabled = tail.sprite != null;
            tail.preserveAspect = true;
            tail.raycastTarget = false;
            tail.rectTransform.anchorMin = tail.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            tail.rectTransform.pivot = new Vector2(0.5f, 1f);
            tail.rectTransform.anchoredPosition = new Vector2(0f, 6f);
            tail.rectTransform.sizeDelta = new Vector2(22f, 18f);

            var speechPanel = ArenaUiStyle.CreateSlicedImage("Panel", speechRoot, theme != null ? theme.tooltip : null, 1f);
            ArenaUiStyle.Stretch(speechPanel.rectTransform);
            speechPanel.raycastTarget = false;

            var speech = ArenaUiStyle.CreateText("Line", speechRoot, theme, "", 12f, ArenaUiStyle.TextPaper, TextAlignmentOptions.Center);
            speech.enableAutoSizing = true;
            speech.fontSizeMin = 10.5f;
            speech.fontSizeMax = 12f;
            ArenaUiStyle.Stretch(speech.rectTransform, 10, 6, 10, 6);
            speechRoot.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
            return new NpcEntry { root = root, label = lbl, questMarker = questMarker, speech = speech, speechTail = tail.rectTransform };
        }

        private void EnsurePlayerSpeechBubble()
        {
            if (playerSpeechRoot != null || router == null || router.Theme == null) return;
            var theme = router.Theme;
            var parent = npcContainer != null ? (Transform)npcContainer : transform;

            playerSpeechRoot = ArenaUiStyle.CreateRect("PlayerSpeech", parent);
            playerSpeechRoot.anchorMin = playerSpeechRoot.anchorMax = new Vector2(0.5f, 0.5f);
            playerSpeechRoot.pivot = new Vector2(0.5f, 0f);
            playerSpeechRoot.sizeDelta = new Vector2(242f, 64f);

            var tail = ArenaUiStyle.CreateRect("Tail", playerSpeechRoot).gameObject.AddComponent<Image>();
            tail.sprite = theme.tooltipTail;
            tail.enabled = tail.sprite != null;
            tail.preserveAspect = true;
            tail.raycastTarget = false;
            tail.rectTransform.anchorMin = tail.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            tail.rectTransform.pivot = new Vector2(0.5f, 1f);
            tail.rectTransform.anchoredPosition = new Vector2(0f, 6f);
            tail.rectTransform.sizeDelta = new Vector2(22f, 18f);
            playerSpeechTail = tail.rectTransform;

            var panel = ArenaUiStyle.CreateSlicedImage("Panel", playerSpeechRoot, theme.tooltip, 1f);
            ArenaUiStyle.Stretch(panel.rectTransform);
            panel.raycastTarget = false;

            playerSpeechText = ArenaUiStyle.CreateText("Line", playerSpeechRoot, theme, "", 12f, ArenaUiStyle.TextPaper, TextAlignmentOptions.Center);
            playerSpeechText.enableAutoSizing = true;
            playerSpeechText.fontSizeMin = 10.5f;
            playerSpeechText.fontSizeMax = 12f;
            ArenaUiStyle.Stretch(playerSpeechText.rectTransform, 10, 6, 10, 6);
            playerSpeechRoot.gameObject.SetActive(false);
        }

        private void UpdatePlayerSpeech(Camera cam)
        {
            bool active = Time.unscaledTime < playerSpeechEndsAt && !string.IsNullOrEmpty(playerSpeechLine) &&
                          (!router.HasBlockingModal || router.TopModal == ArenaModalKind.UtilityPopover) && router.Combat != null;
            if (!active)
            {
                if (playerSpeechRoot != null && playerSpeechRoot.gameObject.activeSelf)
                    playerSpeechRoot.gameObject.SetActive(false);
                return;
            }

            EnsurePlayerSpeechBubble();
            if (playerSpeechRoot == null) return;

            Vector3 vp = cam.WorldToViewportPoint(router.Combat.transform.position + Vector3.up * 2.1f);
            if (vp.z <= 0f || vp.x < -0.1f || vp.x > 1.1f || vp.y < -0.1f || vp.y > 1.1f)
            {
                if (playerSpeechRoot.gameObject.activeSelf) playerSpeechRoot.gameObject.SetActive(false);
                return;
            }

            if (!playerSpeechRoot.gameObject.activeSelf) playerSpeechRoot.gameObject.SetActive(true);
            if (playerSpeechText.text != playerSpeechLine) playerSpeechText.text = playerSpeechLine;

            Vector2 canvasSize = selfRect.rect.size;
            Vector2 pos = new Vector2((vp.x - 0.5f) * canvasSize.x, (vp.y - 0.5f) * canvasSize.y);
            float maxOffset = Mathf.Max(0f, canvasSize.x * 0.5f - 130f);
            float clampedX = Mathf.Clamp(pos.x, -maxOffset, maxOffset);
            playerSpeechRoot.anchoredPosition = new Vector2(clampedX, pos.y + 18f);
            if (playerSpeechTail != null)
                playerSpeechTail.anchoredPosition = new Vector2(Mathf.Clamp(pos.x - clampedX, -96f, 96f), 6f);
        }

        private void EnsureWorldInteractCue()
        {
            if (worldInteractCueRoot != null || router == null || router.Theme == null) return;
            var parent = npcContainer != null ? (Transform)npcContainer : transform;
            var bg = ArenaUiStyle.CreateSlicedImage("WorldInteractCue", parent, router.Theme.tooltip, 0.94f);
            bg.raycastTarget = false;
            worldInteractCueRoot = bg.rectTransform;
            worldInteractCueRoot.anchorMin = worldInteractCueRoot.anchorMax = new Vector2(0.5f, 0.5f);
            worldInteractCueRoot.pivot = new Vector2(0.5f, 0f);
            worldInteractCueRoot.sizeDelta = new Vector2(180f, 26f);

            worldInteractCueText = ArenaUiStyle.CreateText("Label", worldInteractCueRoot, router.Theme, "", 11.5f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, outlined: true);
            worldInteractCueText.raycastTarget = false;
            ArenaUiStyle.Stretch(worldInteractCueText.rectTransform, 8, 2, 8, 2);
            worldInteractCueRoot.gameObject.SetActive(false);
        }

        private void UpdateWorldInteractCue(Camera cam)
        {
            if (router.HasBlockingModal || !router.Combat.CombatEnabled || router.Combat.PlayerHP <= 0 || router.FocusedNpcIndex >= 0)
            {
                if (worldInteractCueRoot != null && worldInteractCueRoot.gameObject.activeSelf)
                    worldInteractCueRoot.gameObject.SetActive(false);
                return;
            }

            Vector2 playerPos = router.Combat.transform.position;
            Vector3 worldTarget = Vector3.zero;
            string label = null;

            var drop = router.LootSession != null ? router.LootSession.FindNearestInteractable(playerPos) : null;
            if (drop != null)
            {
                worldTarget = new Vector3(drop.Position.x, drop.Position.y + 0.95f, 0f);
                if (drop.IsCurrency)
                {
                    label = $"[E] Nhặt {drop.GoldAmount} Vàng";
                }
                else
                {
                    var def = router.Economy != null && router.Economy.Catalog != null
                        ? router.Economy.Catalog.Get(drop.TemplateId)
                        : null;
                    string itemName = def != null && !string.IsNullOrEmpty(def.displayName) ? def.displayName : drop.TemplateId;
                    label = drop.Quantity > 1 ? $"[E] Nhặt {itemName} x{drop.Quantity}" : $"[E] Nhặt {itemName}";
                }
            }
            else if (router.InteractableSession != null)
            {
                var inter = router.InteractableSession.FindNearestInteractable(playerPos);
                if (inter != null)
                {
                    worldTarget = new Vector3(inter.position.x, inter.position.y + 1.2f, 0f);
                    string objName = !string.IsNullOrEmpty(inter.displayName) ? inter.displayName : inter.id;
                    label = $"[E] {objName}";
                }
            }

            if (string.IsNullOrEmpty(label))
            {
                if (worldInteractCueRoot != null && worldInteractCueRoot.gameObject.activeSelf)
                    worldInteractCueRoot.gameObject.SetActive(false);
                return;
            }

            EnsureWorldInteractCue();
            if (worldInteractCueRoot == null) return;

            Vector3 vp = cam.WorldToViewportPoint(worldTarget);
            if (vp.z <= 0f || vp.x < -0.1f || vp.x > 1.1f || vp.y < -0.1f || vp.y > 1.1f)
            {
                if (worldInteractCueRoot.gameObject.activeSelf) worldInteractCueRoot.gameObject.SetActive(false);
                return;
            }

            if (!worldInteractCueRoot.gameObject.activeSelf) worldInteractCueRoot.gameObject.SetActive(true);
            if (worldInteractCueText.text != label)
            {
                worldInteractCueText.text = label;
                float preferredW = Mathf.Clamp(worldInteractCueText.preferredWidth + 20f, 110f, 240f);
                worldInteractCueRoot.sizeDelta = new Vector2(preferredW, 26f);
            }
            Vector2 canvasSize = selfRect.rect.size;
            worldInteractCueRoot.anchoredPosition = new Vector2((vp.x - 0.5f) * canvasSize.x, (vp.y - 0.5f) * canvasSize.y);
        }
    }
}
