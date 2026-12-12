using System.Collections.Generic;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Presentation;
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
            public float duration = 0.85f;
            public float riseHeight = 0.85f;
            public bool active;
        }

        private readonly List<MobEntry> mobEntries = new List<MobEntry>();
        private readonly List<NpcEntry> npcEntries = new List<NpcEntry>();
        private readonly List<MobEntry> remotePlayerEntries = new List<MobEntry>();
        private readonly List<FloatingTextEntry> floatingTexts = new List<FloatingTextEntry>(24);
        private Transform remotePlayerContainer;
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
        private string formattedSpeechLine;
        private string lastMeasuredSpeechLine;
        public float SpeechEndsAt => speechEndsAt;
        public string ActiveSpeechRichText => formattedSpeechLine;
        private int lastQuestDistMeters = int.MinValue;
        private float lastFeedbackSpawnAt = -10f;
        private float lastFeedbackOriginX;
        private int feedbackStaggerCount;
        private RectTransform playerSpeechRoot;
        private TMP_Text playerSpeechText;
        private float playerSpeechEndsAt;
        private string playerSpeechLine;
        private GroundLootPresenter lootPresenter;
        private Collider2D cameraBoundsCollider;
        private bool searchedCameraBoundsFallback;
        private CinemachineConfiner2D cachedConfiner;
        private Simulation.ArenaMockZoneManager cachedZoneManager;
        private int focusedMobShownIndex = -1;
        private int focusedNpcShownIndex = -1;

        // Local-client-only NPC dialogue bubble with extended reading duration and keyword highlights.
        public void ShowNpcSpeech(int npcIndex, string line)
        {
            speakingNpc = npcIndex;
            speechLine = line ?? string.Empty;
            formattedSpeechLine = FormatNpcSpeechRichText(speechLine);
            lastMeasuredSpeechLine = null;
            float duration = Mathf.Clamp(8.5f + speechLine.Length * 0.035f, 8.5f, 14.0f);
            speechEndsAt = Time.unscaledTime + duration;
        }

        private static readonly (string phrase, string color)[] NpcSpeechHighlights =
        {
            ("Vân Khê Thôn", "#0E4D7A"),
            ("Thanh Trúc Viện", "#0E4D7A"),
            ("Sương Hoa Nguyên", "#0E4D7A"),
            ("Trúc Ảnh Lâm", "#0E4D7A"),
            ("Bạch Vân Nhai", "#0E4D7A"),
            ("Xích Nham Cốc", "#0E4D7A"),
            ("Cổ Ấn Cấm Địa", "#0E4D7A"),
            ("Luận Võ Đài", "#0E4D7A"),
            ("Huyền Nham Cự Thú", "#8F1D18"),
            ("Huyền Tinh Thạch", "#145C27"),
            ("Mảnh Trấn Ấn", "#145C27"),
            ("Vải Bọc Chuôi", "#145C27"),
            ("bản đồ mạch đá", "#145C27"),
            ("Nấm Sương", "#145C27"),
            ("Linh Biến", "#8F1D18"),
            ("Thủ lĩnh", "#8F1D18"),
            ("Học Viện", "#0E4D7A"),
            ("Vân Khê", "#0E4D7A"),
            ("Lâm Bá", "#9E3800"),
            ("Mộc An", "#9E3800"),
            ("Yên Thảo", "#9E3800"),
            ("Bách Luyện", "#9E3800"),
            ("Hạo Vũ", "#9E3800"),
            ("Phong Du", "#9E3800"),
            ("Phong Dư", "#9E3800"),
            ("Diệp Lam", "#9E3800"),
            ("cường hóa", "#145C27"),
            ("phong ấn", "#145C27"),
            ("vật chứng", "#145C27"),
            ("tỷ thí", "#145C27"),
            ("Cự Thú", "#8F1D18"),
            ("Bí kíp", "#145C27"),
            ("bí kíp", "#145C27"),
            ("Kinh nghiệm", "#145C27"),
            ("Vàng", "#9E3800")
        };

        private static string FormatNpcSpeechRichText(string raw)
        {
            if (string.IsNullOrEmpty(raw) || raw.IndexOf('<') >= 0) return raw ?? string.Empty;
            string current = raw;
            for (int i = 0; i < NpcSpeechHighlights.Length; i++)
                current = WrapOutsideRichTags(current, NpcSpeechHighlights[i].phrase, NpcSpeechHighlights[i].color);
            for (int q = 12; q >= 1; q--)
            {
                current = WrapOutsideRichTags(current, $"[Q{q}]", "#8F1D18");
                current = WrapOutsideRichTags(current, $"Q{q}", "#8F1D18");
            }
            return current;
        }

        private static string WrapOutsideRichTags(string input, string term, string hexColor)
        {
            if (string.IsNullOrEmpty(input) || string.IsNullOrEmpty(term) || input.IndexOf(term, System.StringComparison.Ordinal) < 0)
                return input;
            var sb = new System.Text.StringBuilder(input.Length + 32);
            bool inTag = false;
            int colorDepth = 0;
            int i = 0;
            while (i < input.Length)
            {
                if (input[i] == '<')
                {
                    if (i + 7 <= input.Length && string.CompareOrdinal(input, i, "<color=", 0, 7) == 0)
                        colorDepth++;
                    else if (i + 8 <= input.Length && string.CompareOrdinal(input, i, "</color>", 0, 8) == 0)
                        colorDepth = Mathf.Max(0, colorDepth - 1);
                    inTag = true;
                    sb.Append(input[i++]);
                    continue;
                }
                if (input[i] == '>' && inTag)
                {
                    inTag = false;
                    sb.Append(input[i++]);
                    continue;
                }
                if (!inTag && colorDepth == 0 && i + term.Length <= input.Length && string.CompareOrdinal(input, i, term, 0, term.Length) == 0)
                {
                    bool prevOk = i == 0 || !char.IsLetterOrDigit(input[i - 1]);
                    bool nextOk = i + term.Length == input.Length || !char.IsLetterOrDigit(input[i + term.Length]);
                    if (prevOk && nextOk)
                    {
                        sb.Append("<b><color=").Append(hexColor).Append('>').Append(term).Append("</color></b>");
                        i += term.Length;
                        continue;
                    }
                }
                sb.Append(input[i++]);
            }
            return sb.ToString();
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
            focusShown = UpdateNpcs(cachedCam, focusShown);
            focusShown = UpdateRemotePlayers(cachedCam, focusShown);
            focusShown = UpdateWorldFocus(cachedCam, focusShown);
            if (!focusShown && focusMarker != null && lastMarkerActive)
            {
                focusMarker.enabled = false;
                focusMarker.gameObject.SetActive(false);
                lastMarkerActive = false;
            }
            UpdatePlayerSpeech(cachedCam);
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
                questGuideArrow = CreateArrowIndicator("QuestGuideArrow", go, router.Theme, router.Theme.questGuideArrow, new Vector2(20, 20), "");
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
            int mobCount = mobs != null ? mobs.Length : 0;
            for (int i = mobCount; i < mobEntries.Count; i++)
            {
                var stale = mobEntries[i];
                if (stale != null && stale.lastActive)
                {
                    stale.root.gameObject.SetActive(false);
                    stale.lastActive = false;
                }
            }
            focusedMobShownIndex = -1;
            if (mobs == null || mobCount == 0 || mobContainer == null) return false;

            while (mobEntries.Count < mobs.Length)
                mobEntries.Add(CreateMobEntry(mobContainer, theme));

            bool focusShown = false;
            Vector2 canvasSize = selfRect.rect.size;
            for (int i = 0; i < mobs.Length; i++)
            {
                var m = mobs[i];
                var entry = mobEntries[i];
                if (!combat.CombatEnabled || m.hp <= 0 || m.view == null || !m.view.gameObject.activeInHierarchy)
                {
                    if (entry.lastActive)
                    {
                        entry.root.gameObject.SetActive(false);
                        entry.lastActive = false;
                    }
                    continue;
                }

                float height = m.view.ActorRig != null
                    ? 1.72f
                    : Mathf.Max(.95f, m.view.Definition.statusSize.y * m.view.Definition.visualScale * (m.IsLinhBien ? 1.25f : 1f) + 0.2f);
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

                bool isRival = m.view.Definition != null &&
                    (m.view.Definition.id == "practice-sword" || m.view.Definition.id == "practice-bow");
                int elemIdx = isRival ? (100 + (m.view.Definition.projectile ? 2 : 1)) : (int)m.element;
                if (entry.lastElement != elemIdx && theme != null)
                {
                    entry.lastElement = elemIdx;
                    if (isRival)
                    {
                        ApplyPlayerClassOverheadStyle(m.view.Definition.projectile ? 2 : 1, entry.hpFill, entry.label, theme);
                    }
                    else
                    {
                        Sprite barSp = m.element == BambooProbeCombatSession.MobElement.Ice
                            ? (theme.meterMobIce != null ? theme.meterMobIce : theme.meterMp)
                            : (theme.meterMobFire != null ? theme.meterMobFire : theme.meterHp);
                        entry.hpFill.sprite = barSp;
                        entry.hpFill.color = Color.white;
                        entry.label.color = ArenaUiStyle.TextGold;
                    }
                }

                float fill = m.stats.hp > 0 ? Mathf.Clamp01((float)m.hp / m.stats.hp) : 0f;
                if (Mathf.Abs(entry.lastFill - fill) > 0.002f)
                {
                    entry.lastFill = fill;
                    entry.hpFill.fillAmount = fill;
                }

                string bossName = router.QuestSession != null && router.QuestSession.Machine.IsQuestCompleted("Q12")
                    ? "Dư Ảnh Huyền Nham"
                    : "Huyền Nham Cự Thú";
                string lbl = isRival ? m.view.Definition.displayName : m.IsLinhBien ? "Linh Biến" : m.view.Definition.boss ? bossName : "";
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
                    focusedMobShownIndex = i;
                    float markerOffsetY = string.IsNullOrEmpty(lbl) ? 14f : 36f;
                    bool pinned = combat.Selection == BambooProbeCombatSession.FocusMode.Explicit;
                    Sprite sp = pinned && theme.focusPinned != null ? theme.focusPinned : theme.focusAuto;
                    Vector2 sz = pinned && theme.focusPinned != null ? new Vector2(22f, 19f) : new Vector2(15f, 13f);
                    ShowFocus(sp, sz, pos, markerOffsetY);
                }
            }

            return focusShown;
        }

        private bool UpdateNpcs(Camera cam, bool mobFocusShown)
        {
            focusedNpcShownIndex = -1;
            var arena = router.Arena;
            var theme = router.Theme;
            if (arena == null || arena.Npcs == null || npcContainer == null) return mobFocusShown;

            while (npcEntries.Count < arena.Npcs.Length)
                npcEntries.Add(CreateNpcEntry(npcContainer, theme));

            bool npcFocusShown = false;
            Vector2 canvasSize = selfRect.rect.size;
            for (int i = 0; i < arena.Npcs.Length; i++)
            {
                var npc = arena.Npcs[i];
                var entry = npcEntries[i];
                if (npc.view == null || !npc.view.gameObject.activeInHierarchy)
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
                bool inView = vp.z > 0f && vp.x >= 0.04f && vp.x <= 0.96f && vp.y >= 0.04f && vp.y <= 0.96f;
                bool withinTalkRange = router.Combat == null ||
                    Vector2.Distance(router.Combat.transform.position, npc.view.transform.position) <= 6.5f;
                bool talking = i == speakingNpc && Time.unscaledTime < speechEndsAt && !router.HasBlockingModal && inView && withinTalkRange;
                var speechRect = (RectTransform)entry.speech.transform.parent;
                var bubble = speechRect.gameObject;
                if (bubble.activeSelf != talking) bubble.SetActive(talking);
                if (talking)
                {
                    string displayLine = string.IsNullOrEmpty(formattedSpeechLine) ? speechLine : formattedSpeechLine;
                    if (lastMeasuredSpeechLine != displayLine)
                    {
                        entry.speech.text = displayLine;
                        int plainLen = string.IsNullOrEmpty(speechLine) ? 0 : speechLine.Length;
                        float targetW = plainLen <= 38 ? 256f : plainLen <= 85 ? 316f : 368f;
                        float maxW = selfRect != null && selfRect.rect.width > 120f ? selfRect.rect.width - 80f : 368f;
                        float bubbleW = Mathf.Min(targetW, maxW);
                        Vector2 pref = entry.speech.GetPreferredValues(displayLine, Mathf.Max(120f, bubbleW - 24f), 0f);
                        float bubbleH = Mathf.Clamp(Mathf.Ceil(pref.y) + 20f, 54f, 176f);
                        speechRect.sizeDelta = new Vector2(bubbleW, bubbleH);
                        entry.speech.ForceMeshUpdate();
                        lastMeasuredSpeechLine = displayLine;
                    }
                    float bubbleY = marker != NpcQuestMarker.None ? 38f : 22f;
                    speechRect.anchoredPosition = new Vector2(0f, bubbleY);
                }

                if (!mobFocusShown && i == router.FocusedNpcIndex && focusMarker != null && theme != null)
                {
                    npcFocusShown = true;
                    focusedNpcShownIndex = i;
                    bool pinned = router.IsNpcFocusPinned;
                    Sprite sp = pinned && theme.focusPinned != null ? theme.focusPinned : theme.focusAuto;
                    Vector2 sz = pinned && theme.focusPinned != null ? new Vector2(22f, 19f) : new Vector2(15f, 13f);
                    float bubbleBaseY = marker != NpcQuestMarker.None ? 38f : 22f;
                    float markerOffsetY = talking
                        ? bubbleBaseY + speechRect.sizeDelta.y + 12f
                        : (marker != NpcQuestMarker.None ? 47f : 27f);
                    ShowFocus(sp, sz, pos, markerOffsetY);
                }
            }

            return mobFocusShown || npcFocusShown;
        }

        private static void ApplyPlayerClassOverheadStyle(int playerClass, Image hpFill, TMP_Text label, ArenaUiTheme theme)
        {
            if (hpFill != null && theme != null)
            {
                if (playerClass == 2)
                {
                    hpFill.sprite = theme.meterMobIce != null ? theme.meterMobIce : theme.meterMp;
                    hpFill.color = new Color(0.28f, 0.85f, 1.0f, 1f);
                }
                else if (playerClass == 1)
                {
                    hpFill.sprite = theme.meterMobFire != null ? theme.meterMobFire : theme.meterHp;
                    hpFill.color = new Color(0.96f, 0.28f, 0.24f, 1f);
                }
                else
                {
                    hpFill.sprite = theme.meterExpBright != null ? theme.meterExpBright : theme.meterHp;
                    hpFill.color = new Color(0.38f, 0.88f, 0.52f, 1f);
                }
            }
            if (label != null)
            {
                label.color = Color.white;
            }
        }

        private bool UpdateRemotePlayers(Camera cam, bool focusAlreadyShown)
        {
            var ambient = router.AmbientPlayers;
            var actors = ambient != null ? ambient.ActiveActors : null;
            int count = actors != null ? actors.Count : 0;
            if (count < remotePlayerEntries.Count)
            {
                for (int i = count; i < remotePlayerEntries.Count; i++)
                {
                    var stale = remotePlayerEntries[i];
                    if (stale.lastActive) { stale.root.gameObject.SetActive(false); stale.lastActive = false; }
                }
            }
            if (count == 0) return focusAlreadyShown;

            if (remotePlayerContainer == null)
            {
                Transform host = npcContainer != null ? npcContainer.parent : transform;
                var go = new GameObject("RemotePlayersHud", typeof(RectTransform));
                go.transform.SetParent(host, false);
                ArenaUiStyle.Stretch((RectTransform)go.transform);
                remotePlayerContainer = go.transform;
            }

            var theme = router.Theme;
            while (remotePlayerEntries.Count < count)
                remotePlayerEntries.Add(CreateMobEntry(remotePlayerContainer, theme));

            bool focusShown = focusAlreadyShown;
            Vector2 canvasSize = selfRect.rect.size;
            for (int i = 0; i < count; i++)
            {
                var actor = actors[i];
                var entry = remotePlayerEntries[i];
                if (actor == null || actor.rig == null || !actor.rig.gameObject.activeInHierarchy)
                {
                    if (entry.lastActive) { entry.root.gameObject.SetActive(false); entry.lastActive = false; }
                    continue;
                }
                Vector3 vp = cam.WorldToViewportPoint(actor.rig.transform.position + Vector3.up * 1.72f);
                if (vp.z <= 0f || vp.x < -0.08f || vp.x > 1.08f || vp.y < -0.08f || vp.y > 1.08f)
                {
                    if (entry.lastActive) { entry.root.gameObject.SetActive(false); entry.lastActive = false; }
                    continue;
                }
                if (!entry.lastActive) { entry.root.gameObject.SetActive(true); entry.lastActive = true; }
                Vector2 pos = new Vector2((vp.x - 0.5f) * canvasSize.x, (vp.y - 0.5f) * canvasSize.y);
                if ((entry.root.anchoredPosition - pos).sqrMagnitude > 0.04f)
                    entry.root.anchoredPosition = pos;
                if (Mathf.Abs(entry.lastWidth - 48f) > 0.1f || Mathf.Abs(entry.lastHeight - 9f) > 0.1f)
                {
                    entry.lastWidth = 48f;
                    entry.lastHeight = 9f;
                    entry.root.sizeDelta = new Vector2(48f, 9f);
                }
                if (entry.lastElement != actor.playerClass && theme != null)
                {
                    entry.lastElement = actor.playerClass;
                    ApplyPlayerClassOverheadStyle(actor.playerClass, entry.hpFill, entry.label, theme);
                }
                float fill = actor.stats.MaxHp > 0 ? Mathf.Clamp01((float)actor.hp / actor.stats.MaxHp) : 1f;
                if (Mathf.Abs(entry.lastFill - fill) > 0.002f)
                {
                    entry.lastFill = fill;
                    entry.hpFill.fillAmount = fill;
                }
                if (entry.lastLabel != actor.displayName)
                {
                    entry.lastLabel = actor.displayName;
                    entry.label.text = actor.displayName;
                }
                if (entry.lastStatus != string.Empty)
                {
                    entry.lastStatus = string.Empty;
                    entry.status.text = string.Empty;
                }

                if (!focusShown && focusMarker != null && theme != null &&
                    !string.IsNullOrEmpty(router.FocusedRemotePlayerId) &&
                    string.Equals(router.FocusedRemotePlayerId, actor.actorId, System.StringComparison.Ordinal))
                {
                    focusShown = true;
                    bool pinned = router.IsRemotePlayerFocusPinned;
                    Sprite sp = pinned && theme.focusPinned != null ? theme.focusPinned : theme.focusAuto;
                    Vector2 sz = pinned && theme.focusPinned != null ? new Vector2(22f, 19f) : new Vector2(15f, 13f);
                    ShowFocus(sp, sz, pos, 36f);
                }
            }
            return focusShown;
        }

        private bool UpdateWorldFocus(Camera cam, bool focusAlreadyShown)
        {
            if (focusAlreadyShown || focusMarker == null || router.Theme == null)
                return focusAlreadyShown;

            var theme = router.Theme;
            Vector2 canvasSize = selfRect.rect.size;

            if (router.FocusedDropId >= 0)
            {
                if (lootPresenter == null) lootPresenter = FindAnyObjectByType<GroundLootPresenter>();
                Vector3 dropPos = default;
                bool hasPos = lootPresenter != null && lootPresenter.TryGetVisualPosition(router.FocusedDropId, out dropPos);
                if (!hasPos && router.LootSession != null)
                {
                    var dropEntry = router.LootSession.Container.GetByDropId(router.FocusedDropId);
                    if (dropEntry != null)
                    {
                        dropPos = new Vector3(dropEntry.Position.x, dropEntry.Position.y + 0.22f, 0f);
                        hasPos = true;
                    }
                }
                if (hasPos)
                {
                    Vector3 vp = cam.WorldToViewportPoint(dropPos + Vector3.up * 0.55f);
                    if (vp.z > 0f && vp.x >= -0.05f && vp.x <= 1.05f && vp.y >= -0.05f && vp.y <= 1.05f)
                    {
                        Vector2 pos = new Vector2((vp.x - 0.5f) * canvasSize.x, (vp.y - 0.5f) * canvasSize.y);
                        bool pinned = router.IsDropFocusPinned;
                        Sprite sp = pinned && theme.focusPinned != null ? theme.focusPinned : theme.focusAuto;
                        Vector2 sz = pinned && theme.focusPinned != null ? new Vector2(22f, 19f) : new Vector2(15f, 13f);
                        ShowFocus(sp, sz, pos, 14f);
                        return true;
                    }
                }
            }

            if (!string.IsNullOrEmpty(router.FocusedInteractableId) && router.InteractableSession != null &&
                router.InteractableSession.TryGetAnchorPosition(router.FocusedInteractableId, out Vector3 interPos))
            {
                Vector3 vp = cam.WorldToViewportPoint(interPos + Vector3.up * 1.45f);
                if (vp.z > 0f && vp.x >= -0.05f && vp.x <= 1.05f && vp.y >= -0.05f && vp.y <= 1.05f)
                {
                    Vector2 pos = new Vector2((vp.x - 0.5f) * canvasSize.x, (vp.y - 0.5f) * canvasSize.y);
                    bool pinned = router.IsInteractableFocusPinned;
                    Sprite sp = pinned && theme.focusPinned != null ? theme.focusPinned : theme.focusAuto;
                    Vector2 sz = pinned && theme.focusPinned != null ? new Vector2(22f, 19f) : new Vector2(15f, 13f);
                    ShowFocus(sp, sz, pos, 14f);
                    return true;
                }
            }

            return false;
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
            float bob = Mathf.Sin(Time.unscaledTime * 5f) * 2.0f;
            focusMarker.rectTransform.anchoredPosition = position + new Vector2(0f, offsetY + bob);
        }

        private void UpdateArrows(Camera cam)
        {
            if (extraArrowRoot == null) return;
            Vector2 canvasSize = selfRect.rect.size;
            float bob = Mathf.Sin(Time.unscaledTime * 5.2f) * 5f;

            void PlaceWorldExit(ArrowIndicator arr, Vector3 worldPos, bool faceLeft, string exitLabel)
            {
                if (arr == null) return;
                if (!router.ShowExitArrows || string.IsNullOrEmpty(exitLabel))
                {
                    if (arr.lastActive) { arr.root.gameObject.SetActive(false); arr.lastActive = false; }
                    return;
                }
                if (arr.lastLabel != exitLabel && arr.label != null)
                {
                    arr.lastLabel = exitLabel;
                    arr.label.text = exitLabel;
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

            if (cachedZoneManager == null) cachedZoneManager = FindAnyObjectByType<Simulation.ArenaMockZoneManager>();
            if (cachedConfiner == null) cachedConfiner = FindAnyObjectByType<CinemachineConfiner2D>();
            Collider2D activeBounds = cachedZoneManager != null ? cachedZoneManager.CurrentCameraBounds : null;
            if (activeBounds == null && cachedConfiner != null)
                activeBounds = cachedConfiner.BoundingShape2D;
            if (activeBounds != null && activeBounds.gameObject.activeInHierarchy)
                cameraBoundsCollider = activeBounds;
            else if ((cameraBoundsCollider == null || !cameraBoundsCollider.gameObject.activeInHierarchy) && !searchedCameraBoundsFallback)
            {
                searchedCameraBoundsFallback = true;
                var boundsGo = GameObject.Find("CameraBounds");
                if (boundsGo != null) cameraBoundsCollider = boundsGo.GetComponent<Collider2D>();
            }
            string leftLabel = cachedZoneManager != null ? cachedZoneManager.CurrentLeftExitLabel : "Khu trước";
            string rightLabel = cachedZoneManager != null ? cachedZoneManager.CurrentRightExitLabel : "Khu kế";

            float leftExitX = cameraBoundsCollider != null ? cameraBoundsCollider.bounds.min.x + 1.1f : 1.1f;
            float rightExitX = cameraBoundsCollider != null ? cameraBoundsCollider.bounds.max.x - 1.1f : 124.9f;
            float leftY = cameraBoundsCollider != null ? Mathf.Max(3.2f, cameraBoundsCollider.bounds.min.y + 3.2f) : 3.35f;
            float rightY = cameraBoundsCollider != null ? Mathf.Max(3.5f, cameraBoundsCollider.bounds.min.y + 4.0f) : 4.1f;
            var interSession = router != null ? router.InteractableSession : null;
            if (interSession != null && interSession.Anchors != null)
            {
                bool hasLeftExit = false;
                bool hasRightExit = false;
                Vector2 bestLeft = default;
                Vector2 bestRight = default;
                float boundsMidX = cameraBoundsCollider != null ? cameraBoundsCollider.bounds.center.x : 40f;
                for (int i = 0; i < interSession.Anchors.Count; i++)
                {
                    var a = interSession.Anchors[i];
                    if (a == null || a.kind != HuyenLo.Gameplay.Domain.WorldInteractableKind.EdgeExit || string.IsNullOrEmpty(a.id)) continue;
                    if (!interSession.IsAnchorActiveInCurrentZone(a.id)) continue;
                    Vector2 pos = a.anchor != null ? (Vector2)a.anchor.position : Vector2.zero;
                    if (pos.x < boundsMidX)
                    {
                        if (!hasLeftExit || pos.x < bestLeft.x) { bestLeft = pos; hasLeftExit = true; }
                    }
                    else
                    {
                        if (!hasRightExit || pos.x > bestRight.x) { bestRight = pos; hasRightExit = true; }
                    }
                }
                if (hasLeftExit)
                {
                    leftExitX = bestLeft.x + 0.55f;
                    leftY = bestLeft.y + 1.15f;
                }
                if (hasRightExit)
                {
                    rightExitX = bestRight.x - 0.55f;
                    rightY = bestRight.y + 1.15f;
                }
            }
            PlaceWorldExit(leftExitArrow, new Vector3(leftExitX, leftY, 0f), faceLeft: true, leftLabel);
            PlaceWorldExit(rightExitArrow, new Vector3(rightExitX, rightY, 0f), faceLeft: false, rightLabel);

            // Quest Guide Arrow
            if (questGuideArrow == null) return;
            if (!router.ShowQuestArrow || router.Arena == null || router.Combat == null || router.QuestSession == null ||
                !router.QuestSession.TryResolveQuestTarget(out Vector2 qPos, out string qLabel, out _))
            {
                if (questGuideArrow.lastActive) { questGuideArrow.root.gameObject.SetActive(false); questGuideArrow.lastActive = false; }
                lastQuestDistMeters = int.MinValue;
                return;
            }

            Vector3 targetWorld = new Vector3(qPos.x, qPos.y, 0f);
            Vector3 playerPos = router.Combat.transform.position;
            float dx = targetWorld.x - playerPos.x;
            Vector3 tvp = cam.WorldToViewportPoint(targetWorld);
            if (!questGuideArrow.lastActive) { questGuideArrow.root.gameObject.SetActive(true); questGuideArrow.lastActive = true; }

            if (tvp.z > 0f && tvp.x >= 0.03f && tvp.x <= 0.97f && tvp.y >= 0.03f && tvp.y <= 0.97f)
            {
                // On-screen: pure chevron arrow without redundant "Nhiệm vụ" text, strictly layered above name / !? / focus pin / speech
                if (questGuideArrow.label != null && questGuideArrow.label.gameObject.activeSelf)
                    questGuideArrow.label.gameObject.SetActive(false);
                if (questGuideArrow.lastLabel != string.Empty)
                {
                    questGuideArrow.lastLabel = string.Empty;
                    if (questGuideArrow.label != null) questGuideArrow.label.text = string.Empty;
                }

                Vector2 tPos = new Vector2((tvp.x - 0.5f) * canvasSize.x, (tvp.y - 0.5f) * canvasSize.y);
                tPos.x = Mathf.Clamp(tPos.x, -canvasSize.x * 0.46f, canvasSize.x * 0.46f);
                float clearance = 26f;
                bool matchedNpc = false;
                if (router.Arena.Npcs != null)
                {
                    for (int i = 0; i < router.Arena.Npcs.Length; i++)
                    {
                        var npcView = router.Arena.Npcs[i]?.view;
                        if (npcView == null || !npcView.gameObject.activeInHierarchy) continue;
                        if (Mathf.Abs(npcView.transform.position.x - qPos.x) > 1.0f) continue;

                        matchedNpc = true;
                        bool hasMarker = router.QuestSession.GetNpcMarker((NpcId)i) != NpcQuestMarker.None;
                        bool isFocused = (i == focusedNpcShownIndex);
                        bool talking = i == speakingNpc && Time.unscaledTime < speechEndsAt && !router.HasBlockingModal &&
                            (router.Combat == null || Vector2.Distance(router.Combat.transform.position, npcView.transform.position) <= 6.5f);

                        if (talking)
                            clearance = (hasMarker ? 114f : 96f) + (isFocused ? 20f : 0f);
                        else
                            clearance = (hasMarker ? 47f : 27f) + (isFocused ? 20f : 0f);
                        break;
                    }
                }
                if (!matchedNpc && focusedMobShownIndex >= 0 && router.Combat.Mobs != null &&
                    focusedMobShownIndex < router.Combat.Mobs.Length)
                {
                    var fm = router.Combat.Mobs[focusedMobShownIndex];
                    if (fm?.view != null && fm.view.gameObject.activeInHierarchy &&
                        Mathf.Abs(fm.view.transform.position.x - qPos.x) <= 1.0f)
                    {
                        clearance = Mathf.Max(clearance, 48f);
                    }
                }
                if (Time.unscaledTime < playerSpeechEndsAt && Mathf.Abs(playerPos.x - qPos.x) <= 1.2f)
                    clearance = Mathf.Max(clearance, 96f);

                float guideBob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5.0f)) * 3.5f;
                float maxArrowY = canvasSize.y * 0.5f - 28f;
                float desiredY = Mathf.Min(tPos.y + clearance + guideBob, maxArrowY);
                questGuideArrow.root.anchoredPosition = new Vector2(tPos.x, desiredY);
                questGuideArrow.iconRt.anchoredPosition = Vector2.zero;
                questGuideArrow.iconRt.localScale = Vector3.one;
                questGuideArrow.iconRt.localRotation = Quaternion.Euler(0f, 0f, -90f);
                lastQuestDistMeters = int.MinValue;
            }
            else
            {
                // Off-screen: point horizontally along left/right margin with target hint + distance readout
                if (questGuideArrow.label != null && !questGuideArrow.label.gameObject.activeSelf)
                    questGuideArrow.label.gameObject.SetActive(true);
                bool rightSide = dx >= 0f;
                float edgeX = rightSide ? (canvasSize.x * 0.44f + bob) : (-canvasSize.x * 0.44f - bob);
                questGuideArrow.root.anchoredPosition = new Vector2(edgeX, 18f);
                questGuideArrow.iconRt.anchoredPosition = new Vector2(0f, 8f);
                questGuideArrow.iconRt.localScale = new Vector3(rightSide ? 1f : -1f, 1f, 1f);
                questGuideArrow.iconRt.localRotation = Quaternion.identity;
                if (questGuideArrow.label != null)
                {
                    questGuideArrow.label.rectTransform.anchoredPosition = new Vector2(0f, -12f);
                    questGuideArrow.label.rectTransform.sizeDelta = new Vector2(148f, 18f);
                }
                int meters = Mathf.RoundToInt(Mathf.Abs(dx));
                string shortTarget = qLabel ?? "";
                int dotIdx = shortTarget.IndexOf("·", System.StringComparison.Ordinal);
                if (dotIdx >= 0 && dotIdx + 1 < shortTarget.Length)
                    shortTarget = shortTarget.Substring(dotIdx + 1).Trim();
                string nextQLabel = string.IsNullOrEmpty(shortTarget) ? $"{meters}m" : $"{shortTarget} · {meters}m";
                if (meters != lastQuestDistMeters || questGuideArrow.lastLabel != nextQLabel)
                {
                    lastQuestDistMeters = meters;
                    questGuideArrow.lastLabel = nextQLabel;
                    if (questGuideArrow.label != null) questGuideArrow.label.text = nextQLabel;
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

            float staggerY = 0f;
            if (value < 0)
            {
                if (Time.unscaledTime - lastFeedbackSpawnAt <= 0.45f && Mathf.Abs(worldPos.x - lastFeedbackOriginX) <= 2.4f)
                    feedbackStaggerCount = (feedbackStaggerCount + 1) % 4;
                else
                    feedbackStaggerCount = 0;
                lastFeedbackSpawnAt = Time.unscaledTime;
                lastFeedbackOriginX = worldPos.x;
                staggerY = feedbackStaggerCount * 0.38f;
            }

            chosen.worldOrigin = worldPos + Vector3.up * ((value < 0 ? 1.85f : 2.15f) + staggerY);
            chosen.spawnTime = Time.unscaledTime;
            chosen.duration = value < 0 ? BambooProbeCombatText.CurrentFeedbackDuration : 0.85f;
            chosen.riseHeight = value < 0 && chosen.duration > 1.1f ? 1.10f : 0.85f;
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
                float dur = entry.duration > 0.1f ? entry.duration : 0.85f;
                float age = now - entry.spawnTime;
                if (age < 0f || age > dur)
                {
                    entry.active = false;
                    entry.root.gameObject.SetActive(false);
                    continue;
                }
                float t = Mathf.Clamp01(age / dur);
                float rise = entry.riseHeight * (1f - (1f - t) * (1f - t));
                Vector3 vp = cam.WorldToViewportPoint(entry.worldOrigin + Vector3.up * rise);
                if (vp.z <= 0f) continue;
                entry.root.anchoredPosition = new Vector2((vp.x - 0.5f) * canvasSize.x, (vp.y - 0.5f) * canvasSize.y);
                float fadeStart = dur * 0.70f;
                entry.group.alpha = age <= fadeStart ? 1f : Mathf.InverseLerp(dur, fadeStart, age);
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
            speechRoot.anchoredPosition = new Vector2(0f, 22f);
            speechRoot.sizeDelta = new Vector2(236f, 58f);

            var speechPanel = ArenaUiStyle.CreateSlicedImage("Panel", speechRoot, theme != null ? theme.tooltip : null, 1f);
            ArenaUiStyle.Stretch(speechPanel.rectTransform);
            speechPanel.raycastTarget = false;

            var speech = ArenaUiStyle.CreateText("Line", speechRoot, theme, "", 14f, ArenaUiStyle.TextPaper, TextAlignmentOptions.Center);
            speech.richText = true;
            speech.textWrappingMode = TextWrappingModes.Normal;
            speech.enableAutoSizing = true;
            speech.fontSizeMin = 10.5f;
            speech.fontSizeMax = 14.5f;
            ArenaUiStyle.Stretch(speech.rectTransform, 12, 8, 12, 8);
            speechRoot.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
            return new NpcEntry { root = root, label = lbl, questMarker = questMarker, speech = speech };
        }

        private void EnsurePlayerSpeechBubble()
        {
            if (playerSpeechRoot != null || router == null || router.Theme == null) return;
            var theme = router.Theme;
            var parent = npcContainer != null ? (Transform)npcContainer : transform;

            playerSpeechRoot = ArenaUiStyle.CreateRect("PlayerSpeech", parent);
            playerSpeechRoot.anchorMin = playerSpeechRoot.anchorMax = new Vector2(0.5f, 0.5f);
            playerSpeechRoot.pivot = new Vector2(0.5f, 0f);
            playerSpeechRoot.sizeDelta = new Vector2(236f, 58f);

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
        }
    }
}
