using System.Collections.Generic;
using HuyenLo.Probes.Economy;
using TMPro;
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
            public GameObject promptObj;
            public TMP_Text promptText;
            public TMP_Text speech;
            public bool lastActive;
            public string lastLabel;
            public bool lastPromptActive;
        }

        private sealed class ArrowIndicator
        {
            public RectTransform root;
            public RectTransform iconRt;
            public Image icon;
            public TMP_Text label;
            public bool lastActive;
        }

        private readonly List<MobEntry> mobEntries = new List<MobEntry>();
        private readonly List<NpcEntry> npcEntries = new List<NpcEntry>();
        private ArrowIndicator leftExitArrow;
        private ArrowIndicator rightExitArrow;
        private ArrowIndicator questGuideArrow;
        private Transform extraArrowRoot;
        private Camera cachedCam;
        private RectTransform selfRect;
        private bool lastMarkerActive;
        private Sprite lastMarkerSprite;
        private int speakingNpc = -1;
        private float speechEndsAt;
        private string speechLine;

        public void ShowNpcSpeech(int npcIndex, string line)
        {
            speakingNpc = npcIndex;
            speechLine = line;
            speechEndsAt = Time.unscaledTime + 5f;
        }

        private void Awake()
        {
            selfRect = (RectTransform)transform;
            cachedCam = Camera.main;
            EnsureExtraArrows();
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
            UpdateArrows(cachedCam);
        }

        private void EnsureExtraArrows()
        {
            if (extraArrowRoot != null || router == null || router.Theme == null) return;
            var go = ArenaUiStyle.CreateRect("ArrowsLayer", transform);
            ArenaUiStyle.Stretch(go);
            extraArrowRoot = go;

            leftExitArrow = CreateArrowIndicator("LeftExitArrow", go, router.Theme, router.Theme.arrowLeft, new Vector2(22, 20), "Khu trước");
            rightExitArrow = CreateArrowIndicator("RightExitArrow", go, router.Theme, router.Theme.arrowRight, new Vector2(22, 20), "Khu kế");
            questGuideArrow = CreateArrowIndicator("QuestGuideArrow", go, router.Theme, router.Theme.questGuideArrow, new Vector2(24, 24), "Nhiệm vụ");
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
                    ShowFocus(theme.focusAuto, pos, markerOffsetY);
                }
            }

            return focusShown;
        }

        private void UpdateNpcs(Camera cam, bool mobFocusShown)
        {
            var arena = router.Arena;
            var econ = router.Economy;
            var theme = router.Theme;
            if (arena == null || arena.Npcs == null || npcContainer == null) return;

            while (npcEntries.Count < arena.Npcs.Length)
                npcEntries.Add(CreateNpcEntry(npcContainer, theme));

            // Strictly show at most ONE [E] Tương tác prompt at a time (focused NPC in range, else nearest in range).
            int promptNpcIdx = -1;
            if (econ != null)
            {
                if (router.FocusedNpcIndex >= 0 && econ.IsWithinNpcRange((NpcId)router.FocusedNpcIndex))
                    promptNpcIdx = router.FocusedNpcIndex;
                else if (econ.TryFindNearestNpcInRange(out var nearestNpcId, out _))
                    promptNpcIdx = (int)nearestNpcId;
            }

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
                entry.root.anchoredPosition = pos;
                if (entry.lastLabel != npc.label)
                {
                    entry.lastLabel = npc.label;
                    entry.label.text = npc.label;
                }
                bool talking = i == speakingNpc && Time.unscaledTime < speechEndsAt && !router.HasBlockingModal;
                var bubble = entry.speech.transform.parent.gameObject;
                if (bubble.activeSelf != talking) bubble.SetActive(talking);
                if (talking && entry.speech.text != speechLine) entry.speech.text = speechLine;
                bool showPrompt = i == promptNpcIdx && !talking && !router.HasBlockingModal;
                if (showPrompt)
                {
                    string prompt = router.Combat.Focus >= 0 ? "[↓] Chọn NPC" : "[E] Tương tác";
                    if (entry.promptText.text != prompt) entry.promptText.text = prompt;
                }
                if (entry.lastPromptActive != showPrompt)
                {
                    entry.lastPromptActive = showPrompt;
                    entry.promptObj.SetActive(showPrompt);
                }

                if (!mobFocusShown && i == router.FocusedNpcIndex && focusMarker != null && theme != null)
                {
                    npcFocusShown = true;
                    ShowFocus(theme.focusAuto, pos, talking ? 84f : showPrompt ? 46f : 22f);
                }
            }

            if (!mobFocusShown && !npcFocusShown && focusMarker != null && lastMarkerActive)
            {
                focusMarker.enabled = false;
                focusMarker.gameObject.SetActive(false);
                lastMarkerActive = false;
            }
        }

        private void ShowFocus(Sprite sprite, Vector2 position, float offsetY)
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

            PlaceWorldExit(leftExitArrow, new Vector3(1.1f, 3.35f, 0f), faceLeft: true);
            PlaceWorldExit(rightExitArrow, new Vector3(124.9f, 4.1f, 0f), faceLeft: false);

            // Quest Guide Arrow
            if (questGuideArrow == null) return;
            if (!router.ShowQuestArrow || router.Arena == null || router.Combat == null)
            {
                if (questGuideArrow.lastActive) { questGuideArrow.root.gameObject.SetActive(false); questGuideArrow.lastActive = false; }
                return;
            }

            Vector3 targetWorld = new Vector3(11.5f, 4.1f, 0f);
            string targetShort = "Phong Du";
            bool wantQ6 = router.TrackedQuestIndex == 1 || (router.TrackedQuestIndex == 0 && router.Combat.PlayerClass == 0);
            if (wantQ6)
            {
                if (router.Arena.Npcs != null && router.Arena.Npcs.Length > 4 && router.Arena.Npcs[4].view != null)
                    targetWorld = router.Arena.Npcs[4].view.transform.position + Vector3.up * 2.65f;
            }
            else
            {
                targetShort = "Boss";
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
                questGuideArrow.label.text = $"NV · {targetShort}";
            }
            else
            {
                // Point horizontally along left or right margin toward target
                bool rightSide = dx >= 0f;
                float edgeX = rightSide ? (canvasSize.x * 0.44f + bob) : (-canvasSize.x * 0.44f - bob);
                questGuideArrow.root.anchoredPosition = new Vector2(edgeX, 18f);
                questGuideArrow.iconRt.localScale = new Vector3(rightSide ? 1f : -1f, 1f, 1f);
                questGuideArrow.iconRt.localRotation = Quaternion.identity;
                questGuideArrow.label.text = $"NV · {Mathf.RoundToInt(Mathf.Abs(dx))}m";
            }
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

            var promptSprite = theme != null && theme.hudPillBg != null ? theme.hudPillBg : (theme != null ? theme.buttonNormal : null);
            var promptBg = ArenaUiStyle.CreateSlicedImage("Prompt", root, promptSprite, 1.0f);
            promptBg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            promptBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            promptBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            promptBg.rectTransform.anchoredPosition = new Vector2(0, 19);
            promptBg.rectTransform.sizeDelta = new Vector2(118, 22);
            promptBg.raycastTarget = false;
            var pTxt = ArenaUiStyle.CreateText("Text", promptBg.transform, theme, "[E] Tương tác", 11f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, outlined: true);
            ArenaUiStyle.Stretch(pTxt.rectTransform, 6, 2, 6, 2);

            var speechBg = ArenaUiStyle.CreateSlicedImage("Speech", root, theme != null ? theme.tooltip : null, 1f);
            speechBg.rectTransform.anchorMin = speechBg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            speechBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            speechBg.rectTransform.anchoredPosition = new Vector2(0f, 28f);
            speechBg.rectTransform.sizeDelta = new Vector2(242f, 56f);
            speechBg.raycastTarget = false;
            var tail = ArenaUiStyle.CreateRect("Tail", speechBg.transform).gameObject.AddComponent<Image>();
            tail.sprite = theme != null ? theme.tooltipTail : null;
            tail.enabled = tail.sprite != null;
            tail.preserveAspect = true;
            tail.raycastTarget = false;
            tail.rectTransform.anchorMin = tail.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            tail.rectTransform.pivot = new Vector2(0.5f, 1f);
            tail.rectTransform.anchoredPosition = new Vector2(0f, 4f);
            tail.rectTransform.sizeDelta = new Vector2(22f, 18f);
            var speech = ArenaUiStyle.CreateText("Line", speechBg.transform, theme, "", 12f, ArenaUiStyle.TextPaper, TextAlignmentOptions.Center);
            ArenaUiStyle.Stretch(speech.rectTransform, 10, 6, 10, 6);
            speechBg.gameObject.SetActive(false);
            promptBg.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
            return new NpcEntry { root = root, label = lbl, promptObj = promptBg.gameObject, promptText = pTxt, speech = speech };
        }
    }
}
