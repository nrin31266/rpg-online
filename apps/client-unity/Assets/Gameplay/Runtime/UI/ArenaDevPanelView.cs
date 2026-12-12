using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    public sealed class ArenaDevPanelView : MonoBehaviour
    {
        private enum DevTab { Combat = 0, Profile = 1, Items = 2, Map = 3 }
        private enum ItemFilter { All = 0, Weapon = 1, Armor = 2, Accessory = 3, Consumable = 4, Material = 5, Quest = 6 }

        private sealed class ToggleRowBinding
        {
            public Image pillBg;
            public TMP_Text pillLabel;
            public Func<bool> getter;
        }

        private sealed class HighlightBinding
        {
            public Image bg;
            public TMP_Text label;
            public Func<bool> isActive;
        }

        [SerializeField] private ArenaUiRouter router;
        private bool built;
        private DevTab activeTab = DevTab.Combat;
        private ItemFilter itemFilter = ItemFilter.All;
        private ItemRarity grantRarity = ItemRarity.Common;
        private string selectedTemplateId = "wpn_kiem_1_bach_hac";
        private float nextLiveSyncAt;

        private GameObject panelRoot;
        private readonly Button[] tabButtons = new Button[4];
        private readonly GameObject[] tabContents = new GameObject[4];
        private readonly List<ToggleRowBinding> toggleRows = new List<ToggleRowBinding>();
        private readonly List<HighlightBinding> highlightBtns = new List<HighlightBinding>();
        private readonly List<HighlightBinding> dynamicHighlightBtns = new List<HighlightBinding>();
        private RectTransform mobSelectorContainer;
        private int lastMobRosterCount = -1;

        private TMP_Text masterDebugText;
        private TMP_Text combatStatusText;
        private TMP_InputField testDmgInput;
        private TMP_Text profileSummaryText;
        private readonly TMP_Text[] attrValueTexts = new TMP_Text[4];

        private TMP_Text goldReadoutText;
        private TMP_InputField goldInput;
        private TMP_InputField searchInput;
        private TMP_InputField qtyInput;
        private TMP_Text selectedItemText;
        private Button rarityBtn;
        private TMP_Text rarityBtnLabel;
        private readonly List<Button> catalogRowButtons = new List<Button>();
        private readonly List<ItemDefinition> filteredCatalog = new List<ItemDefinition>();
        private RectTransform catalogListContent;

        private TMP_Text mapTelemetryText;
        private RectTransform cpContainer;
        private int lastCheckpointCount = -1;

        private BambooProbeDebugTools cachedDebugTools;
        private BambooProbeInput cachedInput;
        private BambooProbeVisual cachedVisual;
        private BambooProbeMotor cachedMotor;
        private ArenaMockZoneManager cachedZoneManager;

        private static readonly Color BgDark = new Color(0.08f, 0.09f, 0.12f, 0.95f);
        private static readonly Color BorderSlate = new Color(0.28f, 0.35f, 0.46f, 0.96f);
        private static readonly Color SurfaceBox = new Color(0.12f, 0.14f, 0.19f, 1f);
        private static readonly Color CardRow = new Color(0.13f, 0.16f, 0.22f, 0.96f);
        private static readonly Color BtnIdle = new Color(0.19f, 0.23f, 0.31f, 1f);
        private static readonly Color BtnActive = new Color(0.19f, 0.45f, 0.82f, 1f);
        private static readonly Color PillOnBg = new Color(0.14f, 0.56f, 0.34f, 1f);
        private static readonly Color PillOffBg = new Color(0.23f, 0.26f, 0.33f, 1f);
        private static readonly Color BtnOnAccent = new Color(0.13f, 0.48f, 0.30f, 1f);
        private static readonly Color BtnOffAccent = new Color(0.42f, 0.20f, 0.22f, 1f);
        private static readonly Color TxtPrimary = new Color(0.93f, 0.95f, 0.98f, 1f);
        private static readonly Color TxtMuted = new Color(0.66f, 0.72f, 0.82f, 1f);
        private static readonly Color TxtAccent = new Color(0.98f, 0.82f, 0.36f, 1f);
        private static readonly Color TxtGreen = new Color(0.45f, 0.94f, 0.62f, 1f);
        private static readonly Color DividerLine = new Color(0.32f, 0.42f, 0.56f, 0.50f);

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        private void Update()
        {
            if (!IsOpen || Time.unscaledTime < nextLiveSyncAt) return;
            nextLiveSyncAt = Time.unscaledTime + 0.25f;
            if (router != null && router.IsTextInputFocused) return;
            RefreshLiveReadouts();
        }

        public void SetOpen(bool open)
        {
            EnsureBuilt();
            panelRoot.SetActive(open);
            if (open)
            {
                nextLiveSyncAt = Time.unscaledTime + 0.25f;
                Refresh();
            }
        }

        private void ResolveSceneRefs()
        {
            if (cachedDebugTools == null) cachedDebugTools = FindAnyObjectByType<BambooProbeDebugTools>();
            if (cachedInput == null) cachedInput = FindAnyObjectByType<BambooProbeInput>();
            if (cachedVisual == null) cachedVisual = FindAnyObjectByType<BambooProbeVisual>();
            if (cachedMotor == null) cachedMotor = FindAnyObjectByType<BambooProbeMotor>();
            if (cachedZoneManager == null) cachedZoneManager = FindAnyObjectByType<ArenaMockZoneManager>();
        }

        private void EnsureBuilt()
        {
            if (built) return;
            built = true;
            if (router == null) router = GetComponentInParent<ArenaUiRouter>();
            var theme = router.Theme;

            var bg = MakeFlatBox("DevFrame", transform, BgDark, BorderSlate);
            panelRoot = bg.gameObject;
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(8f, -16f);
            rt.sizeDelta = new Vector2(342f, 552f);

            // Header bar
            var header = ArenaUiStyle.CreateRect("Header", bg.transform);
            header.anchorMin = new Vector2(0f, 1f); header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.anchoredPosition = new Vector2(0f, -6f);
            header.sizeDelta = new Vector2(-16f, 24f);
            var hTitle = ArenaUiStyle.CreateText("Title", header, theme, "DEV TOOLS [F12]", 12.5f, TxtAccent, TextAlignmentOptions.MidlineLeft, bold: true);
            ArenaUiStyle.Stretch(hTitle.rectTransform, 2, 0, 28, 0);

            var closeBtn = MakeFlatBtn("Close", header, theme, "×", 22, 22, 14f, () => router.SetDevPanelOpen(false));
            var crt = (RectTransform)closeBtn.transform;
            crt.anchorMin = crt.anchorMax = new Vector2(1f, 0.5f);
            crt.pivot = new Vector2(1f, 0.5f);
            crt.anchoredPosition = Vector2.zero;

            // Persistent Master Debug Strip
            var debugStrip = MakeFlatBox("MasterDebugStrip", bg.transform, SurfaceBox, BorderSlate);
            debugStrip.rectTransform.anchorMin = new Vector2(0f, 1f);
            debugStrip.rectTransform.anchorMax = new Vector2(1f, 1f);
            debugStrip.rectTransform.pivot = new Vector2(0.5f, 1f);
            debugStrip.rectTransform.anchoredPosition = new Vector2(0f, -32f);
            debugStrip.rectTransform.sizeDelta = new Vector2(-16f, 28f);

            var stripHlg = debugStrip.gameObject.AddComponent<HorizontalLayoutGroup>();
            stripHlg.padding = new RectOffset(8, 5, 3, 3);
            stripHlg.spacing = 4f;
            stripHlg.childAlignment = TextAnchor.MiddleLeft;
            stripHlg.childControlWidth = true;
            stripHlg.childControlHeight = true;
            stripHlg.childForceExpandWidth = false;

            masterDebugText = ArenaUiStyle.CreateText("DebugStatus", debugStrip.transform, theme, "Debug: 5/5", 11f, TxtGreen, TextAlignmentOptions.MidlineLeft, bold: true);
            masterDebugText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var allOnBtn = MakeFlatBtn("DebugAllOn", debugStrip.transform, theme, "Bật All Debug", 92, 22, 10f, () => SetAllDebugOverlays(true));
            SetBtnColor(allOnBtn, BtnOnAccent);
            allOnBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 92f;

            var allOffBtn = MakeFlatBtn("DebugAllOff", debugStrip.transform, theme, "Tắt All Debug", 92, 22, 10f, () => SetAllDebugOverlays(false));
            SetBtnColor(allOffBtn, BtnOffAccent);
            allOffBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 92f;

            // Play Mode Switcher Strip (Sandbox vs Mock Gameplay Lv 1)
            var modeRowTop = ArenaUiStyle.CreateRect("PlayModeStrip", bg.transform);
            modeRowTop.anchorMin = new Vector2(0f, 1f); modeRowTop.anchorMax = new Vector2(1f, 1f);
            modeRowTop.pivot = new Vector2(0.5f, 1f);
            modeRowTop.anchoredPosition = new Vector2(0f, -64f);
            modeRowTop.sizeDelta = new Vector2(-16f, 24f);
            var modeTopHlg = modeRowTop.gameObject.AddComponent<HorizontalLayoutGroup>();
            modeTopHlg.spacing = 4f; modeTopHlg.childControlWidth = true; modeTopHlg.childControlHeight = true; modeTopHlg.childForceExpandWidth = true;
            AddHighlightBtn("ModeSandbox", modeRowTop, theme, "Sân Test Chính", 10.5f,
                () => { ResolveSceneRefs(); return cachedZoneManager == null || !cachedZoneManager.IsMockGameplayMode; },
                () => { ResolveSceneRefs(); cachedZoneManager?.EnterSandboxMode(); Refresh(); });
            AddHighlightBtn("ModeMockLv1", modeRowTop, theme, "Mock Gameplay (Lv 1)", 10.5f,
                () => { ResolveSceneRefs(); return cachedZoneManager != null && cachedZoneManager.IsMockGameplayMode; },
                () => { ResolveSceneRefs(); cachedZoneManager?.EnterMockGameplayMode(); Refresh(); });

            // Tab row
            var tabRow = ArenaUiStyle.CreateRect("Tabs", bg.transform);
            tabRow.anchorMin = new Vector2(0f, 1f); tabRow.anchorMax = new Vector2(1f, 1f);
            tabRow.pivot = new Vector2(0.5f, 1f);
            tabRow.anchoredPosition = new Vector2(0f, -92f);
            tabRow.sizeDelta = new Vector2(-16f, 24f);
            var tabHlg = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabHlg.spacing = 4f; tabHlg.childControlWidth = true; tabHlg.childControlHeight = true; tabHlg.childForceExpandWidth = true;

            string[] tabLabels = { "Debug", "Hồ sơ", "Vật phẩm", "Bản đồ" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                tabButtons[i] = MakeFlatBtn($"Tab_{i}", tabRow, theme, tabLabels[i], 70, 24, 11f, () =>
                {
                    activeTab = (DevTab)idx;
                    Refresh();
                });
            }

            // Tab body container
            var bodyHost = ArenaUiStyle.CreateRect("Body", bg.transform);
            ArenaUiStyle.Stretch(bodyHost, 8, 8, 8, 122);

            BuildCombatTab(bodyHost, theme);
            BuildProfileTab(bodyHost, theme);
            BuildItemsTab(bodyHost, theme);
            BuildMapTab(bodyHost, theme);
        }

        private void BuildCombatTab(RectTransform parent, ArenaUiTheme theme)
        {
            var root = MakeScrollTab("Tab_Combat", parent, out var content);
            tabContents[0] = root;

            combatStatusText = AddSummaryBox("CombatStats", content, theme, "", 50f);

            AddSectionHeader(content, theme, "Hiển thị Debug");
            AddTogglePillRow(content, theme, "ToggleAttackRange", "Tầm đánh & Vùng lan",
                () => { ResolveSceneRefs(); return cachedDebugTools != null && cachedDebugTools.ShowAttackRange; },
                () => { ResolveSceneRefs(); if (cachedDebugTools != null) cachedDebugTools.ShowAttackRange = !cachedDebugTools.ShowAttackRange; });

            AddTogglePillRow(content, theme, "ToggleMobAi", "Thông số AI Quái",
                () => { ResolveSceneRefs(); return cachedDebugTools != null && cachedDebugTools.ShowMobAI; },
                () => { ResolveSceneRefs(); if (cachedDebugTools != null) cachedDebugTools.ShowMobAI = !cachedDebugTools.ShowMobAI; });

            AddTogglePillRow(content, theme, "ToggleColliders", "Khung Collider Map",
                () => { ResolveSceneRefs(); return cachedDebugTools != null && cachedDebugTools.ShowColliders; },
                () => { ResolveSceneRefs(); if (cachedDebugTools != null) cachedDebugTools.ShowColliders = !cachedDebugTools.ShowColliders; });

            AddTogglePillRow(content, theme, "ToggleOverview", "Camera Toàn cảnh",
                () => { ResolveSceneRefs(); return cachedDebugTools != null && cachedDebugTools.Overview; },
                () => { ResolveSceneRefs(); if (cachedDebugTools != null) cachedDebugTools.Overview = !cachedDebugTools.Overview; });

            AddSectionHeader(content, theme, "Chiến đấu & Thử nghiệm");
            AddTogglePillRow(content, theme, "ToggleCombat", "Cho phép Chiến đấu",
                () => router?.Combat != null && router.Combat.CombatEnabled,
                () => { if (router?.Combat != null) router.Combat.CombatEnabled = !router.Combat.CombatEnabled; });

            AddTogglePillRow(content, theme, "ToggleMobActive", "AI Quái chủ động",
                () => router?.Combat != null && router.Combat.AIEnabled,
                () => { if (router?.Combat != null) router.Combat.AIEnabled = !router.Combat.AIEnabled; });

            AddTogglePillRow(content, theme, "ToggleUnlimitedMp", "Không tốn Linh lực (MP)",
                () => router?.Combat != null && router.Combat.UnlimitedMP,
                () => { if (router?.Combat != null) router.Combat.UnlimitedMP = !router.Combat.UnlimitedMP; });

            AddTogglePillRow(content, theme, "ToggleFastCd", "Hồi chiêu nhanh",
                () => router?.Combat != null && router.Combat.FastSkillCooldowns,
                () => { if (router?.Combat != null) router.Combat.FastSkillCooldowns = !router.Combat.FastSkillCooldowns; });

            AddTogglePillRow(content, theme, "ToggleGodMode", "Bất tử (God Mode)",
                () => router?.Combat != null && router.Combat.Invulnerable,
                () => { if (router?.Combat != null) router.Combat.Invulnerable = !router.Combat.Invulnerable; });

            AddTogglePillRow(content, theme, "ToggleTestDmg", "Sát thương thử cố định",
                () => router?.Combat != null && router.Combat.TestDamageEnabled,
                () => { if (router?.Combat != null) router.Combat.TestDamageEnabled = !router.Combat.TestDamageEnabled; });

            var dmgRow = MakeRow("TestDmgRow", content, 26f, 4f);
            var dmgLbl = ArenaUiStyle.CreateText("Lbl", dmgRow, theme, "Giá trị Test DMG:", 10.5f, TxtMuted, TextAlignmentOptions.MidlineLeft);
            dmgLbl.gameObject.AddComponent<LayoutElement>().preferredWidth = 104f;
            testDmgInput = MakeFlatInput("TestDmgVal", dmgRow, theme, "500", 88, 24, 11f, TMP_InputField.ContentType.IntegerNumber);
            testDmgInput.text = "500";
            testDmgInput.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var applyDmgBtn = MakeFlatBtn("ApplyDmg", dmgRow, theme, "Áp dụng", 74, 24, 10.5f, () =>
            {
                if (router.Combat != null && router.Combat.TrySetTestDamage(testDmgInput.text))
                    router.ShowToast(true, $"Test DMG = {router.Combat.TestDamage}");
                else
                    router.ShowToast(false, "Số không hợp lệ");
                Refresh();
            });
            applyDmgBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 74f;

            AddSectionHeader(content, theme, "Chế độ Tự đánh");
            var modeRow = MakeRow("AutoModes", content, 24f, 4f);
            AddHighlightBtn("ModeManual", modeRow, theme, "Thủ công", 10.5f,
                () => { ResolveSceneRefs(); return cachedInput != null && cachedInput.AutoMode == BambooProbeInput.AttackMode.Manual; },
                () => { ResolveSceneRefs(); if (cachedInput != null) { cachedInput.AutoMode = BambooProbeInput.AttackMode.Manual; Refresh(); } });
            AddHighlightBtn("ModeStationary", modeRow, theme, "Đứng yên", 10.5f,
                () => { ResolveSceneRefs(); return cachedInput != null && cachedInput.AutoMode == BambooProbeInput.AttackMode.Stationary; },
                () => { ResolveSceneRefs(); if (cachedInput != null) { cachedInput.AutoMode = BambooProbeInput.AttackMode.Stationary; Refresh(); } });
            AddHighlightBtn("ModeApproach", modeRow, theme, "Áp sát", 10.5f,
                () => { ResolveSceneRefs(); return cachedInput != null && cachedInput.AutoMode == BambooProbeInput.AttackMode.Approach; },
                () => { ResolveSceneRefs(); if (cachedInput != null) { cachedInput.AutoMode = BambooProbeInput.AttackMode.Approach; Refresh(); } });

            AddSectionHeader(content, theme, "Thao tác nhanh");
            var actRow1 = MakeRow("Actions_1", content, 25f, 4f);
            var reviveBtn = MakeFlatBtn("Revive", actRow1, theme, "Hồi sinh 2s", 140, 24, 10.5f, () =>
            {
                router.Combat?.RevivePlayer(0.25f, 2.0f);
                router.ShowToast(true, "Đã hồi phục (bất tử 2s)");
                Refresh();
            });
            reviveBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var cdBtn = MakeFlatBtn("ResetCd", actRow1, theme, "Hồi toàn bộ CD", 140, 24, 10.5f, () =>
            {
                router.Economy?.ResetCooldownsForProbe();
                router.ShowToast(true, "Đã hồi chiêu & thuốc");
                Refresh();
            });
            cdBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var actRow2 = MakeRow("Actions_2", content, 25f, 4f);
            var resetFightBtn = MakeFlatBtn("ResetCombat", actRow2, theme, "Reset Trận đấu", 140, 24, 10.5f, () =>
            {
                router.Combat?.ResetCombat();
                router.ShowToast(true, "Đã reset quái & máu");
                Refresh();
            });
            resetFightBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var randElBtn = MakeFlatBtn("RandElem", actRow2, theme, "Đổi Hệ Quái", 140, 24, 10.5f, () =>
            {
                router.Combat?.RandomizeMobElements();
                router.ShowToast(true, "Đã đảo nguyên tố quái");
                Refresh();
            });
            randElBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            AddSectionHeader(content, theme, "Thử nghiệm Hệ thống Mới");
            var newSysRow1 = MakeRow("NewSysRow_1", content, 25f, 4f);
            var dropLootBtn = MakeFlatBtn("DevDropLoot", newSysRow1, theme, "Rơi đồ thử", 140, 24, 10.5f, () =>
            {
                var loot = router.LootSession ?? FindAnyObjectByType<GroundLootSession>();
                if (loot == null)
                {
                    router.ShowToast(false, "Chưa gắn GroundLootSession");
                    return;
                }
                Vector2 pos = router.Combat != null
                    ? (Vector2)router.Combat.transform.position + Vector2.right * 0.8f
                    : Vector2.zero;
                loot.SpawnDebugDrop(pos, "pot_hp_1", 1, 50, 1);
                router.ShowToast(true, "Đã rơi vật phẩm thử gần nhân vật");
                Refresh();
            });
            dropLootBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var grantExpBtn = MakeFlatBtn("DevGrantExp", newSysRow1, theme, "+500 EXP", 140, 24, 10.5f, () =>
            {
                if (router.Economy == null) return;
                Vector2 pos = router.Combat != null ? (Vector2)router.Combat.transform.position : Vector2.zero;
                router.Economy.GrantMobExp(500, pos);
                router.ShowToast(true, "Đã cộng +500 EXP");
                Refresh();
            });
            grantExpBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var newSysRowLv = MakeRow("NewSysRow_Lv", content, 25f, 4f);
            var debugLvMinusBtn = MakeFlatBtn("DebugLvMinus", newSysRowLv, theme, "-1 Lv", 140, 24, 10.5f, () =>
            {
                if (router.Combat == null) return;
                int targetLv = Mathf.Max(1, router.Combat.PlayerLevel - 1);
                if (router.Economy != null) router.Economy.SetDevPlayerLevel(targetLv);
                else router.Combat.SetPlayerLevel(targetLv);
                router.ShowToast(true, $"Cấp nhân vật: Lv {targetLv}");
                Refresh();
            });
            debugLvMinusBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var debugLvPlusBtn = MakeFlatBtn("DebugLvPlus", newSysRowLv, theme, "+1 Lv", 140, 24, 10.5f, () =>
            {
                if (router.Combat == null) return;
                int targetLv = Mathf.Min(20, router.Combat.PlayerLevel + 1);
                if (router.Economy != null) router.Economy.SetDevPlayerLevel(targetLv, playLevelUpFx: true);
                else router.Combat.SetPlayerLevel(targetLv);
                router.ShowToast(true, $"Cấp nhân vật: Lv {targetLv}");
                Refresh();
            });
            debugLvPlusBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var newSysRow2 = MakeRow("NewSysRow_2", content, 25f, 4f);
            var toggleGateBtn = MakeFlatBtn("DevToggleGate", newSysRow2, theme, "Mở Khóa Cổng Map", 140, 24, 10.5f, () =>
            {
                var zoneMgr = FindAnyObjectByType<Simulation.ArenaMockZoneManager>();
                if (zoneMgr == null)
                {
                    router.ShowToast(false, "Chưa gắn ArenaMockZoneManager");
                    return;
                }
                zoneMgr.DevUnlockAllExits = !zoneMgr.DevUnlockAllExits;
                router.ShowToast(true, zoneMgr.DevUnlockAllExits ? "Đã mở khóa toàn bộ cổng chuyển map" : "Đã khóa lại cổng chuyển map theo NV");
                Refresh();
            });
            toggleGateBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var resetQuestBtn = MakeFlatBtn("DevResetQuest", newSysRow2, theme, "Reset NV Q1", 140, 24, 10.5f, () =>
            {
                var quests = router.QuestSession ?? FindAnyObjectByType<QuestSession>();
                if (quests == null)
                {
                    router.ShowToast(false, "Chưa gắn QuestSession");
                    return;
                }
                quests.DevResetToQ1();
                router.ShowToast(true, "Đã đặt lại nhiệm vụ về Q1");
                Refresh();
            });
            resetQuestBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var jumpHeader = ArenaUiStyle.CreateText("DevQuestJumpHeader", content, theme, "Nhảy tới trước Nhiệm vụ (Q1–Q12)", 10.5f, TxtMuted, TextAlignmentOptions.MidlineLeft, bold: true);
            jumpHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;

            for (int rowIdx = 0; rowIdx < 2; rowIdx++)
            {
                var qRow = MakeRow($"DevQuestJumpRow{rowIdx + 1}", content, 23f, 3f);
                int startQ = rowIdx * 6 + 1;
                for (int qNum = startQ; qNum < startQ + 6; qNum++)
                {
                    string qId = $"Q{qNum}";
                    AddHighlightBtn($"DevJump_{qId}", qRow, theme, qId, 9.8f,
                        () =>
                        {
                            var quests = router != null ? (router.QuestSession ?? FindAnyObjectByType<QuestSession>()) : FindAnyObjectByType<QuestSession>();
                            if (quests == null || quests.Machine == null) return false;
                            int lv = router != null && router.Combat != null ? router.Combat.PlayerLevel : 1;
                            return quests.Machine.IsQuestActive(qId) || quests.Machine.GetQuestState(qId, lv) == QuestState.Available;
                        },
                        () =>
                        {
                            var quests = router != null ? (router.QuestSession ?? FindAnyObjectByType<QuestSession>()) : FindAnyObjectByType<QuestSession>();
                            if (quests == null)
                            {
                                router?.ShowToast(false, "Chưa gắn QuestSession");
                                return;
                            }
                            quests.DevJumpBeforeQuest(qId);
                            Refresh();
                        });
                }
            }

            var newSysRow3 = MakeRow("NewSysRow_3", content, 25f, 4f);
            var bossCuongMachBtn = MakeFlatBtn("DevBossCuongMach", newSysRow3, theme, "Boss 30% (Cuồng Mạch)", 280, 24, 10.5f, () =>
            {
                ResolveSceneRefs();
                if (router.Combat == null) return;
                int bIdx = -1;
                var mobs = router.Combat.Mobs;
                if (mobs != null)
                {
                    for (int i = 0; i < mobs.Length; i++)
                    {
                        if (mobs[i].view != null && mobs[i].view.Definition != null && mobs[i].view.Definition.boss)
                        { bIdx = i; break; }
                    }
                }
                if (bIdx < 0 && cachedZoneManager != null)
                {
                    cachedZoneManager.SwitchZone(ArenaMockZoneManager.SandboxZoneId);
                    mobs = router.Combat.Mobs;
                    if (mobs != null)
                    {
                        for (int i = 0; i < mobs.Length; i++)
                        {
                            if (mobs[i].view != null && mobs[i].view.Definition != null && mobs[i].view.Definition.boss)
                            { bIdx = i; break; }
                        }
                    }
                }
                if (bIdx < 0)
                {
                    router.ShowToast(false, "Không tìm thấy Boss trong khu vực");
                    return;
                }
                var boss = mobs[bIdx];
                cachedMotor?.PlaceOnGround(boss.home + Vector2.left * 2.2f, resetCombat: false);
                int targetHp = Mathf.Max(1, Mathf.FloorToInt(boss.stats.hp * 0.29f));
                if (boss.hp > targetHp)
                {
                    bool prevTest = router.Combat.TestDamageEnabled;
                    router.Combat.TestDamageEnabled = false;
                    router.Combat.HurtMob(bIdx, boss.hp - targetHp, 1, false, false, false);
                    router.Combat.TestDamageEnabled = prevTest;
                }
                router.ShowToast(true, "Đã dịch chuyển tới Boss (Cuồng Mạch)");
                Refresh();
            });
            bossCuongMachBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var promoteLinhBienBtn = MakeFlatBtn("DevPromoteLinhBien", newSysRow3, theme, "Hóa Linh Biến (Map)", 240, 24, 10.5f, () =>
            {
                ResolveSceneRefs();
                if (router.Combat == null) return;
                bool promoted = router.Combat.DevPromoteRandomMobToLinhBien();
                router.ShowToast(promoted, promoted
                    ? "Đã hóa 1 quái trong map thành Linh Biến!"
                    : "Map hiện tại không có quái thường Lv.8+ chưa hóa Linh Biến");
                Refresh();
            });
            promoteLinhBienBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            AddSectionHeader(content, theme, "Chọn Quái thử nghiệm");
            mobSelectorContainer = ArenaUiStyle.CreateRect("MobSelectors", content);
            var mbVlg = mobSelectorContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            mbVlg.spacing = 4f;
            mbVlg.childControlWidth = true;
            mbVlg.childControlHeight = true;
            mbVlg.childForceExpandWidth = true;
            mbVlg.childForceExpandHeight = false;
        }

        private void BuildProfileTab(RectTransform parent, ArenaUiTheme theme)
        {
            var root = MakeScrollTab("Tab_Profile", parent, out var content);
            tabContents[1] = root;

            profileSummaryText = AddSummaryBox("ProfileSummary", content, theme, "", 54f);

            AddSectionHeader(content, theme, "Preset nhanh");
            var pRow1 = MakeRow("Presets_1", content, 25f, 4f);
            AddPresetBtn(pRow1, theme, "Kiếm Lv20", DevProfileId.SwordLv20, () => router.Combat != null && router.Combat.PlayerClass == 1 && router.Combat.PlayerLevel >= 20);
            AddPresetBtn(pRow1, theme, "Cung Lv20", DevProfileId.BowLv20, () => router.Combat != null && router.Combat.PlayerClass == 2 && router.Combat.PlayerLevel >= 20);

            var pRow2 = MakeRow("Presets_2", content, 25f, 4f);
            AddPresetBtn(pRow2, theme, "Lv20 Rỗng", DevProfileId.FreshLv20, () => router.Combat != null && router.Combat.PlayerLevel == 20 && router.Economy != null && router.Economy.Attributes.Spent == 0);
            AddPresetBtn(pRow2, theme, "Tân Thủ Lv1", DevProfileId.NoviceLv1, () => router.Combat != null && router.Combat.PlayerClass == 0 && router.Combat.PlayerLevel == 1);

            AddSectionHeader(content, theme, "Đổi Phái & Cấp độ");
            var classRow = MakeRow("Classes", content, 24f, 4f);
            AddHighlightBtn("ClassNovice", classRow, theme, "Tân Lữ (0)", 10.5f,
                () => router.Combat != null && router.Combat.PlayerClass == 0,
                () => { router.ShowToast(router.Economy.TrySwitchClass(0)); Refresh(); });
            AddHighlightBtn("ClassSword", classRow, theme, "Kiếm (1)", 10.5f,
                () => router.Combat != null && router.Combat.PlayerClass == 1,
                () => { router.ShowToast(router.Economy.TrySwitchClass(1)); Refresh(); });
            AddHighlightBtn("ClassBow", classRow, theme, "Cung (2)", 10.5f,
                () => router.Combat != null && router.Combat.PlayerClass == 2,
                () => { router.ShowToast(router.Economy.TrySwitchClass(2)); Refresh(); });

            var lvRow = MakeRow("Levels", content, 24f, 4f);
            int[] levels = { 1, 5, 10, 20 };
            foreach (int lv in levels)
            {
                int targetLv = lv;
                AddHighlightBtn($"Lv_{lv}", lvRow, theme, $"Lv {lv}", 10.5f,
                    () => router.Combat != null && router.Combat.PlayerLevel == targetLv,
                    () =>
                    {
                        if (router.Economy != null) router.Economy.SetDevPlayerLevel(targetLv);
                        else router.Combat?.SetPlayerLevel(targetLv);
                        router.ShowToast(true, $"Đặt cấp nhân vật = Lv {targetLv}");
                        Refresh();
                    });
            }

            var lvStepRow = MakeRow("LevelStepRow", content, 24f, 4f);
            var lvMinusBtn = MakeFlatBtn("DevLvMinus", lvStepRow, theme, "-1 Lv", 140, 23, 10.5f, () =>
            {
                if (router.Combat == null) return;
                int targetLv = Mathf.Max(1, router.Combat.PlayerLevel - 1);
                if (router.Economy != null) router.Economy.SetDevPlayerLevel(targetLv);
                else router.Combat.SetPlayerLevel(targetLv);
                router.ShowToast(true, $"Cấp nhân vật: Lv {targetLv}");
                Refresh();
            });
            lvMinusBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var lvPlusBtn = MakeFlatBtn("DevLvPlus", lvStepRow, theme, "+1 Lv", 140, 23, 10.5f, () =>
            {
                if (router.Combat == null) return;
                int targetLv = Mathf.Min(20, router.Combat.PlayerLevel + 1);
                if (router.Economy != null) router.Economy.SetDevPlayerLevel(targetLv, playLevelUpFx: true);
                else router.Combat.SetPlayerLevel(targetLv);
                router.ShowToast(true, $"Cấp nhân vật: Lv {targetLv}");
                Refresh();
            });
            lvPlusBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            AddSectionHeader(content, theme, "Cộng nhanh Thuộc tính (+1 / +5)");
            (string label, AttributeType type)[] attrs =
            {
                ("Công lực (STR)", AttributeType.STR),
                ("Sinh lực (VIT)", AttributeType.VIT),
                ("Linh lực (INT)", AttributeType.INT),
                ("Thân pháp (AGI)", AttributeType.AGI)
            };
            for (int i = 0; i < attrs.Length; i++)
            {
                int idx = i;
                var a = attrs[i];
                var card = MakeCardRow($"AttrRow_{a.type}", content, 28f, out var cardHlg);
                var nameTxt = ArenaUiStyle.CreateText("Name", card, theme, a.label, 11f, TxtPrimary, TextAlignmentOptions.MidlineLeft);
                nameTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                attrValueTexts[idx] = ArenaUiStyle.CreateText("Val", card, theme, "0", 11.5f, TxtAccent, TextAlignmentOptions.MidlineRight, bold: true);
                attrValueTexts[idx].gameObject.AddComponent<LayoutElement>().preferredWidth = 34f;

                var b1 = MakeFlatBtn("Plus1", card, theme, "+1", 34, 21, 10.5f, () =>
                {
                    router.ShowToast(router.Economy.TryAllocateAttribute(a.type, 1));
                    Refresh();
                });
                b1.gameObject.AddComponent<LayoutElement>().preferredWidth = 34f;

                var b5 = MakeFlatBtn("Plus5", card, theme, "+5", 34, 21, 10.5f, () =>
                {
                    router.ShowToast(router.Economy.TryAllocateAttribute(a.type, 5));
                    Refresh();
                });
                b5.gameObject.AddComponent<LayoutElement>().preferredWidth = 34f;
            }
        }

        private void BuildItemsTab(RectTransform parent, ArenaUiTheme theme)
        {
            var root = ArenaUiStyle.CreateRect("Tab_Items", parent);
            ArenaUiStyle.Stretch(root);
            tabContents[2] = root.gameObject;

            var topBar = MakeFlatBox("GoldBar", root, SurfaceBox, BorderSlate);
            topBar.rectTransform.anchorMin = new Vector2(0f, 1f); topBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            topBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            topBar.rectTransform.anchoredPosition = Vector2.zero;
            topBar.rectTransform.sizeDelta = new Vector2(0f, 54f);

            goldReadoutText = ArenaUiStyle.CreateText("GoldTxt", topBar.transform, theme, "Vàng: 0", 11.5f, TxtAccent, TextAlignmentOptions.TopLeft, bold: true);
            goldReadoutText.rectTransform.anchorMin = new Vector2(0f, 1f); goldReadoutText.rectTransform.anchorMax = new Vector2(1f, 1f);
            goldReadoutText.rectTransform.pivot = new Vector2(0.5f, 1f);
            goldReadoutText.rectTransform.anchoredPosition = new Vector2(0f, -4f);
            goldReadoutText.rectTransform.sizeDelta = new Vector2(-12f, 18f);

            var gRow = ArenaUiStyle.CreateRect("GoldRow", topBar.transform);
            gRow.anchorMin = new Vector2(0f, 0f); gRow.anchorMax = new Vector2(1f, 0f);
            gRow.pivot = new Vector2(0.5f, 0f);
            gRow.anchoredPosition = new Vector2(0f, 5f);
            gRow.sizeDelta = new Vector2(-12f, 24f);
            var gHlg = gRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            gHlg.spacing = 4f; gHlg.childControlWidth = true; gHlg.childControlHeight = true;

            goldInput = MakeFlatInput("GoldInput", gRow, theme, "Số vàng...", 116, 24, 10.5f, TMP_InputField.ContentType.IntegerNumber);
            goldInput.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var setGoldBtn = MakeFlatBtn("SetGold", gRow, theme, "Đặt", 46, 24, 10.5f, () => { router.ShowToast(router.Economy.DevSetGold(goldInput.text)); Refresh(); });
            setGoldBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 46f;
            var add100k = MakeFlatBtn("Add100k", gRow, theme, "+100k", 52, 24, 10f, () => { router.ShowToast(router.Economy.DevGrantGold(100000)); Refresh(); });
            add100k.gameObject.AddComponent<LayoutElement>().preferredWidth = 52f;
            var add1m = MakeFlatBtn("Add1M", gRow, theme, "+1M", 46, 24, 10f, () => { router.ShowToast(router.Economy.DevGrantGold(1000000)); Refresh(); });
            add1m.gameObject.AddComponent<LayoutElement>().preferredWidth = 46f;

            // Search box
            searchInput = MakeFlatInput("Search", root, theme, "Tìm tên hoặc mã (vd: kiem, cuong, hp)...", 280, 24, 10.5f);
            var srt = (RectTransform)searchInput.transform;
            srt.anchorMin = new Vector2(0f, 1f); srt.anchorMax = new Vector2(1f, 1f);
            srt.pivot = new Vector2(0.5f, 1f);
            srt.anchoredPosition = new Vector2(0f, -60f);
            srt.sizeDelta = new Vector2(0f, 24f);
            searchInput.onValueChanged.AddListener(_ => RebuildItemCatalogList());

            // 2-row Filter bar with active state highlights
            var filterBox = ArenaUiStyle.CreateRect("Filters", root);
            filterBox.anchorMin = new Vector2(0f, 1f); filterBox.anchorMax = new Vector2(1f, 1f);
            filterBox.pivot = new Vector2(0.5f, 1f);
            filterBox.anchoredPosition = new Vector2(0f, -88f);
            filterBox.sizeDelta = new Vector2(0f, 44f);
            var fVlg = filterBox.gameObject.AddComponent<VerticalLayoutGroup>();
            fVlg.spacing = 2f; fVlg.childControlWidth = true; fVlg.childControlHeight = true; fVlg.childForceExpandHeight = true;

            var fRow1 = ArenaUiStyle.CreateRect("FRow1", filterBox);
            var h1 = fRow1.gameObject.AddComponent<HorizontalLayoutGroup>();
            h1.spacing = 3f; h1.childControlWidth = true; h1.childControlHeight = true; h1.childForceExpandWidth = true;
            AddFilterBtn(fRow1, theme, "Tất cả", ItemFilter.All);
            AddFilterBtn(fRow1, theme, "Vũ khí", ItemFilter.Weapon);
            AddFilterBtn(fRow1, theme, "Giáp", ItemFilter.Armor);
            AddFilterBtn(fRow1, theme, "Trang sức", ItemFilter.Accessory);

            var fRow2 = ArenaUiStyle.CreateRect("FRow2", filterBox);
            var h2 = fRow2.gameObject.AddComponent<HorizontalLayoutGroup>();
            h2.spacing = 3f; h2.childControlWidth = true; h2.childControlHeight = true; h2.childForceExpandWidth = true;
            AddFilterBtn(fRow2, theme, "Tiêu hao", ItemFilter.Consumable);
            AddFilterBtn(fRow2, theme, "NL / Đá", ItemFilter.Material);
            AddFilterBtn(fRow2, theme, "Sách / NV", ItemFilter.Quest);

            // Catalog Scroll View
            var scrollBg = MakeFlatBox("CatalogScroll", root, SurfaceBox, BorderSlate);
            ArenaUiStyle.Stretch(scrollBg.rectTransform, 0, 58, 0, 136);
            var sr = scrollBg.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.scrollSensitivity = 28f;
            var vp = ArenaUiStyle.CreateRect("Viewport", scrollBg.transform);
            ArenaUiStyle.Stretch(vp, 2, 2, 2, 2);
            vp.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.01f);
            vp.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            catalogListContent = ArenaUiStyle.CreateRect("Content", vp);
            catalogListContent.anchorMin = new Vector2(0f, 1f); catalogListContent.anchorMax = new Vector2(1f, 1f);
            catalogListContent.pivot = new Vector2(0.5f, 1f);
            catalogListContent.anchoredPosition = Vector2.zero;
            catalogListContent.sizeDelta = Vector2.zero;
            var vlg = catalogListContent.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 2f; vlg.padding = new RectOffset(3, 3, 3, 3);
            vlg.childControlWidth = true; vlg.childControlHeight = false; vlg.childForceExpandWidth = true;
            catalogListContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = vp;
            sr.content = catalogListContent;

            // Grant footer
            var footer = MakeFlatBox("GrantFooter", root, SurfaceBox, BorderSlate);
            footer.rectTransform.anchorMin = new Vector2(0f, 0f); footer.rectTransform.anchorMax = new Vector2(1f, 0f);
            footer.rectTransform.pivot = new Vector2(0.5f, 0f);
            footer.rectTransform.anchoredPosition = Vector2.zero;
            footer.rectTransform.sizeDelta = new Vector2(0f, 54f);

            selectedItemText = ArenaUiStyle.CreateText("Selected", footer.transform, theme, "Đã chọn: ...", 11f, TxtAccent, TextAlignmentOptions.TopLeft, bold: true);
            selectedItemText.textWrappingMode = TextWrappingModes.NoWrap;
            selectedItemText.overflowMode = TextOverflowModes.Ellipsis;
            selectedItemText.rectTransform.anchorMin = new Vector2(0f, 1f); selectedItemText.rectTransform.anchorMax = new Vector2(1f, 1f);
            selectedItemText.rectTransform.pivot = new Vector2(0.5f, 1f);
            selectedItemText.rectTransform.anchoredPosition = new Vector2(0f, -4f);
            selectedItemText.rectTransform.sizeDelta = new Vector2(-12f, 18f);

            var grantRow = ArenaUiStyle.CreateRect("GrantRow", footer.transform);
            grantRow.anchorMin = new Vector2(0f, 0f); grantRow.anchorMax = new Vector2(1f, 0f);
            grantRow.pivot = new Vector2(0.5f, 0f);
            grantRow.anchoredPosition = new Vector2(0f, 5f);
            grantRow.sizeDelta = new Vector2(-12f, 24f);
            var grHlg = grantRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            grHlg.spacing = 4f; grHlg.childControlWidth = true; grHlg.childControlHeight = true;

            rarityBtn = MakeFlatBtn("Rarity", grantRow, theme, "Thường", 118, 24, 10.5f, () =>
            {
                grantRarity = (ItemRarity)(((int)grantRarity + 1) % 4);
                UpdateRarityBtnDisplay();
            });
            rarityBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            rarityBtnLabel = rarityBtn.GetComponentInChildren<TMP_Text>();

            qtyInput = MakeFlatInput("Qty", grantRow, theme, "1", 56, 24, 11f, TMP_InputField.ContentType.IntegerNumber);
            qtyInput.text = "1";
            qtyInput.gameObject.AddComponent<LayoutElement>().preferredWidth = 56f;

            var grantBtn = MakeFlatBtn("GrantBtn", grantRow, theme, "Cấp ngay", 88, 24, 10.5f, () =>
            {
                string qtyStr = string.IsNullOrEmpty(qtyInput.text) ? "1" : qtyInput.text;
                router.ShowToast(router.Economy.DevGrantItem(selectedTemplateId, qtyStr, grantRarity));
                Refresh();
            });
            SetBtnColor(grantBtn, BtnOnAccent);
            grantBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 88f;
        }

        private void BuildMapTab(RectTransform parent, ArenaUiTheme theme)
        {
            var root = MakeScrollTab("Tab_Map", parent, out var content);
            tabContents[3] = root;

            mapTelemetryText = AddSummaryBox("Telemetry", content, theme, "", 56f);

            AddSectionHeader(content, theme, "Vận tốc Chạy thử nghiệm");
            var spRow = MakeRow("Speeds", content, 24f, 4f);
            float[] speeds = { 1.0f, 1.5f, 2.0f, 3.0f };
            foreach (float spd in speeds)
            {
                float target = spd;
                AddHighlightBtn($"Speed_{spd:0.0}", spRow, theme, $"{spd:0.#}x", 10.5f,
                    () => { ResolveSceneRefs(); return cachedMotor != null && Mathf.Abs(cachedMotor.DebugRunSpeed - target) < 0.08f; },
                    () =>
                    {
                        ResolveSceneRefs();
                        if (cachedMotor != null) cachedMotor.DebugRunSpeed = target;
                        Refresh();
                    });
            }

            AddSectionHeader(content, theme, "Hỗ trợ Di chuyển");
            var qRow = MakeRow("MapActions", content, 25f, 4f);
            var bHome = MakeFlatBtn("ResetPlayer", qRow, theme, "Về điểm đầu", 96, 24, 10f, () =>
            {
                ResolveSceneRefs();
                cachedDebugTools?.ResetPlayer();
                Refresh();
            });
            bHome.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var bRespawn = MakeFlatBtn("RespawnHere", qRow, theme, "Hồi phục tại chỗ", 96, 24, 10f, () =>
            {
                ResolveSceneRefs();
                cachedDebugTools?.RespawnHere();
                Refresh();
            });
            bRespawn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var bResetAll = MakeFlatBtn("ResetAll", qRow, theme, "Reset Tất cả", 90, 24, 10f, () =>
            {
                ResolveSceneRefs();
                cachedDebugTools?.ResetAll();
                router?.ShowToast(true, "Đã reset toàn bộ bản đồ thử");
                Refresh();
            });
            SetBtnColor(bResetAll, BtnOffAccent);
            bResetAll.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            AddSectionHeader(content, theme, "Chuyển khu vực (Sandbox & 8 Maps)");
            AddTogglePillRow(content, theme, "ToggleDevUnlockExits", "Mở khóa lối/cổng (DEV)",
                () => { ResolveSceneRefs(); return cachedZoneManager != null && cachedZoneManager.DevUnlockAllExits; },
                () =>
                {
                    ResolveSceneRefs();
                    if (cachedZoneManager != null)
                    {
                        cachedZoneManager.DevUnlockAllExits = !cachedZoneManager.DevUnlockAllExits;
                        FindAnyObjectByType<WorldInteractableSession>()?.SyncAllGates();
                    }
                });

            var zoneRow1 = MakeRow("ZoneRow1", content, 25f, 4f);
            AddHighlightBtn("Zone_Sandbox", zoneRow1, theme, "Sân Test Chính", 9.4f,
                () => { ResolveSceneRefs(); return cachedZoneManager == null || cachedZoneManager.CurrentZoneId == ArenaMockZoneManager.SandboxZoneId; },
                () => { ResolveSceneRefs(); cachedZoneManager?.SwitchZone(ArenaMockZoneManager.SandboxZoneId); Refresh(); });
            AddHighlightBtn("Zone_VanKhe", zoneRow1, theme, "Vân Khê Thôn", 9.4f,
                () => { ResolveSceneRefs(); return cachedZoneManager != null && cachedZoneManager.CurrentZoneId == ArenaMockZoneManager.VanKheZoneId; },
                () => { ResolveSceneRefs(); cachedZoneManager?.SwitchZone(ArenaMockZoneManager.VanKheZoneId); Refresh(); });
            AddHighlightBtn("Zone_ThanhTruc", zoneRow1, theme, "Thanh Trúc Viện", 9.4f,
                () => { ResolveSceneRefs(); return cachedZoneManager != null && cachedZoneManager.CurrentZoneId == ArenaMockZoneManager.ThanhTrucVienZoneId; },
                () => { ResolveSceneRefs(); cachedZoneManager?.SwitchZone(ArenaMockZoneManager.ThanhTrucVienZoneId); Refresh(); });

            var zoneRow2 = MakeRow("ZoneRow2", content, 25f, 4f);
            AddHighlightBtn("Zone_LuanVoDai", zoneRow2, theme, "Luận Võ Đài", 9.4f,
                () => { ResolveSceneRefs(); return cachedZoneManager != null && cachedZoneManager.CurrentZoneId == ArenaMockZoneManager.LuanVoDaiZoneId; },
                () => { ResolveSceneRefs(); cachedZoneManager?.SwitchZone(ArenaMockZoneManager.LuanVoDaiZoneId); Refresh(); });
            AddHighlightBtn("Zone_SuongHoa", zoneRow2, theme, "Sương Hoa Nguyên", 9.4f,
                () => { ResolveSceneRefs(); return cachedZoneManager != null && cachedZoneManager.CurrentZoneId == ArenaMockZoneManager.SuongHoaZoneId; },
                () => { ResolveSceneRefs(); cachedZoneManager?.SwitchZone(ArenaMockZoneManager.SuongHoaZoneId); Refresh(); });
            AddHighlightBtn("Zone_TrucAnhLam", zoneRow2, theme, "Trúc Ảnh Lâm", 9.4f,
                () => { ResolveSceneRefs(); return cachedZoneManager != null && cachedZoneManager.CurrentZoneId == ArenaMockZoneManager.TrucAnhLamZoneId; },
                () => { ResolveSceneRefs(); cachedZoneManager?.SwitchZone(ArenaMockZoneManager.TrucAnhLamZoneId); Refresh(); });

            var zoneRow3 = MakeRow("ZoneRow3", content, 25f, 4f);
            AddHighlightBtn("Zone_BachVanNhai", zoneRow3, theme, "Bạch Vân Nhai", 9.4f,
                () => { ResolveSceneRefs(); return cachedZoneManager != null && cachedZoneManager.CurrentZoneId == ArenaMockZoneManager.BachVanNhaiZoneId; },
                () => { ResolveSceneRefs(); cachedZoneManager?.SwitchZone(ArenaMockZoneManager.BachVanNhaiZoneId); Refresh(); });
            AddHighlightBtn("Zone_XichNhamCoc", zoneRow3, theme, "Xích Nham Cốc", 9.4f,
                () => { ResolveSceneRefs(); return cachedZoneManager != null && cachedZoneManager.CurrentZoneId == ArenaMockZoneManager.XichNhamCocZoneId; },
                () => { ResolveSceneRefs(); cachedZoneManager?.SwitchZone(ArenaMockZoneManager.XichNhamCocZoneId); Refresh(); });
            AddHighlightBtn("Zone_CoAn", zoneRow3, theme, "Cổ Ấn Cấm Địa", 9.4f,
                () => { ResolveSceneRefs(); return cachedZoneManager != null && cachedZoneManager.CurrentZoneId == ArenaMockZoneManager.CoAnCamDiaZoneId; },
                () => { ResolveSceneRefs(); cachedZoneManager?.SwitchZone(ArenaMockZoneManager.CoAnCamDiaZoneId); Refresh(); });

            AddSectionHeader(content, theme, "Điểm dịch chuyển (Sân Test Chính)");
            cpContainer = ArenaUiStyle.CreateRect("Checkpoints", content);
            var cpVlg = cpContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            cpVlg.spacing = 4f;
            cpVlg.childControlWidth = true;
            cpVlg.childControlHeight = true;
            cpVlg.childForceExpandWidth = true;
            cpVlg.childForceExpandHeight = false;
        }

        private void RebuildCheckpointsIfNeeded(ArenaUiTheme theme)
        {
            ResolveSceneRefs();
            int count = cachedDebugTools != null && cachedDebugTools.Checkpoints != null ? cachedDebugTools.Checkpoints.Length : 0;
            if (count == lastCheckpointCount) return;
            lastCheckpointCount = count;

            for (int i = cpContainer.childCount - 1; i >= 0; i--)
                Destroy(cpContainer.GetChild(i).gameObject);

            if (count == 0)
            {
                var emptyLbl = ArenaUiStyle.CreateText("NoCp", cpContainer, theme, "Chưa có checkpoint trong map.", 10.5f, TxtMuted);
                emptyLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;
                return;
            }

            for (int i = 0; i < count; i += 2)
            {
                var row = MakeRow($"CpRow_{i}", cpContainer, 24f, 4f);
                for (int col = 0; col < 2; col++)
                {
                    int idx = i + col;
                    if (idx < count)
                    {
                        string label = cachedDebugTools.Checkpoints[idx].label;
                        var btn = MakeFlatBtn($"CP_{idx}", row, theme, label, 140, 24, 10f, () =>
                        {
                            ResolveSceneRefs();
                            if (cachedZoneManager != null && cachedZoneManager.CurrentZoneId != ArenaMockZoneManager.SandboxZoneId)
                                cachedZoneManager.SwitchZone(ArenaMockZoneManager.SandboxZoneId);
                            cachedDebugTools?.TeleportToCheckpoint(idx);
                            RefreshLiveReadouts();
                        });
                        btn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    }
                    else
                    {
                        var spacer = ArenaUiStyle.CreateRect("Spacer", row);
                        spacer.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    }
                }
            }
        }

        private void SetAllDebugOverlays(bool enabled)
        {
            ResolveSceneRefs();
            if (cachedDebugTools != null)
            {
                cachedDebugTools.SetAllDebugOverlays(enabled);
                if (!enabled) cachedDebugTools.Overview = false;
            }
            if (router != null)
            {
                router.ShowToast(true, enabled ? "Đã bật tất cả debug" : "Đã tắt tất cả debug");
            }
            Refresh();
        }

        public void Refresh()
        {
            if (!built) return;
            ResolveSceneRefs();

            for (int i = 0; i < 4; i++)
            {
                if (tabContents[i] != null) tabContents[i].SetActive((int)activeTab == i);
                if (tabButtons[i] != null)
                {
                    bool on = (int)activeTab == i;
                    SetBtnColor(tabButtons[i], on ? BtnActive : BtnIdle);
                    var lbl = tabButtons[i].GetComponentInChildren<TMP_Text>();
                    if (lbl != null) lbl.color = on ? Color.white : TxtMuted;
                }
            }

            if (activeTab == DevTab.Combat)
                RebuildMobSelectorsIfNeeded(router != null ? router.Theme : null);
            else if (activeTab == DevTab.Items)
                RebuildItemCatalogList();
            else if (activeTab == DevTab.Map)
                RebuildCheckpointsIfNeeded(router != null ? router.Theme : null);

            RefreshLiveReadouts();
        }

        private void RebuildMobSelectorsIfNeeded(ArenaUiTheme theme)
        {
            if (mobSelectorContainer == null) return;
            var arena = router != null ? router.Arena : null;
            int mobCount = arena != null && arena.Roster != null ? arena.Roster.Length : 0;
            if (mobCount == lastMobRosterCount) return;

            lastMobRosterCount = mobCount;
            dynamicHighlightBtns.Clear();

            for (int i = mobSelectorContainer.childCount - 1; i >= 0; i--)
                Destroy(mobSelectorContainer.GetChild(i).gameObject);

            if (arena == null || mobCount <= 2) return;

            var mobLbl = ArenaUiStyle.CreateText("MobLbl", mobSelectorContainer, theme, "Thử Quái:", 10.5f, TxtMuted, TextAlignmentOptions.MidlineLeft, bold: true);
            mobLbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;

            int firstMob = 1;
            int lastMobExclusive = mobCount - 1;
            for (int i = firstMob; i < lastMobExclusive; i += 3)
            {
                var row = MakeRow($"MobRow_{i}", mobSelectorContainer, 24f, 4f);
                for (int col = 0; col < 3; col++)
                {
                    int idx = i + col;
                    if (idx < lastMobExclusive)
                    {
                        var def = arena.Roster[idx];
                        string label = FormatMobShortLabel(def);
                        AddDynamicHighlightBtn($"MobPick_{idx}", row, theme, label, 9.8f,
                            () => router?.Arena != null && router.Arena.SelectedRosterIndex == idx,
                            () =>
                            {
                                if (router?.Arena == null) return;
                                router.Arena.ChangeMob(idx);
                                router.ShowToast(true, $"Đổi quái: {def?.displayName ?? label}");
                                Refresh();
                            });
                    }
                    else
                    {
                        var spacer = ArenaUiStyle.CreateRect("Spacer", row);
                        spacer.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                    }
                }
            }
        }

        private void AddDynamicHighlightBtn(string name, Transform parent, ArenaUiTheme theme, string label, float fontSize, Func<bool> isActive, Action onClick)
        {
            var btn = MakeFlatBtn(name, parent, theme, label, 80, 24, fontSize, onClick);
            btn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            dynamicHighlightBtns.Add(new HighlightBinding
            {
                bg = (Image)btn.targetGraphic,
                label = btn.GetComponentInChildren<TMP_Text>(),
                isActive = isActive
            });
        }

        private static string FormatMobShortLabel(BambooProbeMobDefinition def)
        {
            if (def == null) return "Quái";
            return def.id switch
            {
                "arena-53" => "53 Nấm",
                "arena-131" => "131 Trúc",
                "arena-134" => "134 Ong",
                "arena-178" => "178 Sói",
                "arena-222" => "222 Đạo Tặc",
                "arena-203" => "203 Lực Sĩ",
                "arena-218" => "218 Đao Vệ",
                _ => string.IsNullOrEmpty(def.displayName) ? def.id : def.displayName
            };
        }

        private void RefreshLiveReadouts()
        {
            if (!built || router == null) return;
            ResolveSceneRefs();

            // 1. Master Debug strip count (arrows are player assistance, not debug)
            int activeOverlays = 0;
            if (cachedDebugTools != null)
            {
                if (cachedDebugTools.ShowAttackRange) activeOverlays++;
                if (cachedDebugTools.ShowMobAI) activeOverlays++;
                if (cachedDebugTools.ShowColliders) activeOverlays++;
            }
            if (masterDebugText != null)
            {
                masterDebugText.text = $"Debug: {activeOverlays}/3";
                masterDebugText.color = activeOverlays == 3 ? TxtGreen : (activeOverlays > 0 ? TxtAccent : TxtMuted);
            }

            // 2. Sync all toggle pills & highlighted option pills
            for (int i = 0; i < toggleRows.Count; i++)
            {
                var tr = toggleRows[i];
                bool on = tr.getter != null && tr.getter();
                tr.pillBg.color = on ? PillOnBg : PillOffBg;
                tr.pillLabel.text = on ? "BẬT" : "TẮT";
                tr.pillLabel.color = on ? Color.white : TxtMuted;
            }
            for (int i = 0; i < highlightBtns.Count; i++)
            {
                var hb = highlightBtns[i];
                bool on = hb.isActive != null && hb.isActive();
                hb.bg.color = on ? BtnActive : BtnIdle;
                hb.label.color = on ? Color.white : TxtMuted;
            }
            for (int i = 0; i < dynamicHighlightBtns.Count; i++)
            {
                var hb = dynamicHighlightBtns[i];
                if (hb.bg == null || hb.label == null) continue;
                bool on = hb.isActive != null && hb.isActive();
                hb.bg.color = on ? BtnActive : BtnIdle;
                hb.label.color = on ? Color.white : TxtMuted;
            }

            // 3. Tab-specific live telemetry
            if (activeTab == DevTab.Combat && combatStatusText != null && router.Combat != null)
            {
                var c = router.Combat;
                string cls = c.PlayerClass == 1 ? "Kiếm" : c.PlayerClass == 2 ? "Cung" : "Tân Lữ";
                string mobInfo = "Không khóa mục tiêu";
                if (c.Focus >= 0 && c.Mobs != null && c.Focus < c.Mobs.Length)
                {
                    var m = c.Mobs[c.Focus];
                    mobInfo = $"Mục tiêu: {m.stats.id} ({m.hp}/{m.stats.hp} HP · {m.state})";
                }
                combatStatusText.text =
                    $"{cls} Lv.{c.PlayerLevel} · HP {c.PlayerHP} · MP {c.PlayerMP}\n" +
                    $"{mobInfo}\n" +
                    $"Test DMG: {(c.TestDamageEnabled ? $"BẬT ({c.TestDamage})" : "TẮT")} · CD nhanh: {(c.FastSkillCooldowns ? "BẬT" : "TẮT")}";
            }
            else if (activeTab == DevTab.Profile && router.Economy != null && router.Combat != null)
            {
                var e = router.Economy;
                var c = router.Combat;
                var st = e.CurrentStats;
                string cls = c.PlayerClass == 1 ? "Kiếm" : c.PlayerClass == 2 ? "Cung" : "Tân Lữ";
                if (profileSummaryText != null)
                {
                    profileSummaryText.text =
                        $"{cls} Lv.{c.PlayerLevel} · Điểm còn: {e.UnspentAttributePoints}/{e.TotalAttributePoints}\n" +
                        $"ATK {Mathf.RoundToInt(st.rawAtk)} · DEF {Mathf.RoundToInt(st.rawDef)} · ACC {Mathf.RoundToInt(st.rawAcc)} · EVA {Mathf.RoundToInt(st.rawEva)}\n" +
                        $"Túi: {e.Bag.UsedSlots}/{e.Bag.Capacity} ô · Vàng: {e.Gold.ToString("N0", CultureInfo.InvariantCulture)}";
                }
                if (attrValueTexts[0] != null) attrValueTexts[0].text = e.Attributes.str.ToString();
                if (attrValueTexts[1] != null) attrValueTexts[1].text = e.Attributes.vit.ToString();
                if (attrValueTexts[2] != null) attrValueTexts[2].text = e.Attributes.intel.ToString();
                if (attrValueTexts[3] != null) attrValueTexts[3].text = e.Attributes.agi.ToString();
            }
            else if (activeTab == DevTab.Items && router.Economy != null)
            {
                if (goldReadoutText != null)
                    goldReadoutText.text = $"Vàng hiện có: {router.Economy.Gold.ToString("N0", CultureInfo.InvariantCulture)}";
                var def = router.Economy.Catalog?.Get(selectedTemplateId);
                if (selectedItemText != null)
                {
                    if (def != null)
                    {
                        Color rc = RarityTint(grantRarity);
                        string hex = ColorUtility.ToHtmlStringRGB(rc);
                        selectedItemText.text = $"Chọn: <color=#{hex}>{def.displayName}</color> [{def.id}]";
                    }
                    else
                    {
                        selectedItemText.text = "Chưa chọn vật phẩm";
                    }
                }
                UpdateRarityBtnDisplay();
            }
            else if (activeTab == DevTab.Map && mapTelemetryText != null)
            {
                string mapName = cachedZoneManager != null && !string.IsNullOrEmpty(cachedZoneManager.CurrentZoneName)
                    ? cachedZoneManager.CurrentZoneName
                    : (cachedDebugTools != null && !string.IsNullOrEmpty(cachedDebugTools.MapLabel)
                        ? cachedDebugTools.MapLabel
                        : "Bản đồ thử nghiệm");
                string posStr = cachedMotor != null
                    ? $"Vị trí: X={cachedMotor.Position.x:0.0}u, Y={cachedMotor.Position.y:0.0}u"
                    : "Vị trí: N/A";
                string surface = cachedMotor == null ? ""
                    : cachedMotor.Submerged ? "Dưới nước"
                    : cachedMotor.OnWaterSurface ? "Trên mặt nước"
                    : cachedMotor.Grounded ? "Trên mặt đất"
                    : "Trên không";
                string ov = cachedDebugTools != null && cachedDebugTools.Overview ? "BẬT" : "TẮT";
                float spd = cachedMotor != null ? cachedMotor.DebugRunSpeed : 1f;
                mapTelemetryText.text =
                    $"{mapName}\n" +
                    $"{posStr} · {surface}\n" +
                    $"Tốc độ thử: {spd:0.#}x · Overview: {ov}";
            }
        }

        private void RebuildItemCatalogList()
        {
            if (catalogListContent == null || router == null || router.Economy == null || router.Economy.Catalog == null) return;
            var all = router.Economy.Catalog.items;
            string q = searchInput != null ? searchInput.text.Trim().ToLowerInvariant() : "";

            filteredCatalog.Clear();
            foreach (var d in all)
            {
                if (d == null) continue;
                if (!FilterMatches(d, itemFilter)) continue;
                if (!string.IsNullOrEmpty(q) &&
                    !d.id.ToLowerInvariant().Contains(q) &&
                    !d.displayName.ToLowerInvariant().Contains(q))
                    continue;
                filteredCatalog.Add(d);
            }

            while (catalogRowButtons.Count < filteredCatalog.Count)
            {
                int rowIdx = catalogRowButtons.Count;
                var b = MakeFlatBtn($"CatRow_{rowIdx}", catalogListContent, router.Theme, "", 280, 21, 10.5f, null);
                var lbl = b.GetComponentInChildren<TMP_Text>();
                if (lbl != null)
                {
                    lbl.alignment = TextAlignmentOptions.MidlineLeft;
                    ArenaUiStyle.Stretch(lbl.rectTransform, 6, 1, 6, 1);
                }
                catalogRowButtons.Add(b);
            }

            for (int i = 0; i < catalogRowButtons.Count; i++)
            {
                bool show = i < filteredCatalog.Count;
                catalogRowButtons[i].gameObject.SetActive(show);
                if (!show) continue;

                var d = filteredCatalog[i];
                bool isSel = d.id == selectedTemplateId;
                string tag = d.category == ItemCategory.Equipment
                    ? EquipmentStatEvaluator.SlotDisplayName(d.equipSlot)
                    : ShortCategoryLabel(d.category);

                SetBtnColor(catalogRowButtons[i], isSel ? BtnActive : SurfaceBox);
                var lbl = catalogRowButtons[i].GetComponentInChildren<TMP_Text>();
                if (lbl != null)
                {
                    lbl.text = $"{d.displayName}  <color=#8896AA>[{tag}]</color>";
                    lbl.color = isSel ? Color.white : TxtPrimary;
                }

                string id = d.id;
                catalogRowButtons[i].onClick.RemoveAllListeners();
                catalogRowButtons[i].onClick.AddListener(() =>
                {
                    selectedTemplateId = id;
                    RebuildItemCatalogList();
                    RefreshLiveReadouts();
                });
            }
        }

        private void UpdateRarityBtnDisplay()
        {
            if (rarityBtn == null || rarityBtnLabel == null) return;
            rarityBtnLabel.text = EquipmentStatEvaluator.RarityName(grantRarity);
            rarityBtnLabel.color = RarityTint(grantRarity);
        }

        private static Color RarityTint(ItemRarity rarity) => rarity switch
        {
            ItemRarity.Common => TxtPrimary,
            ItemRarity.Uncommon => new Color(0.46f, 0.90f, 0.52f, 1f),
            ItemRarity.Rare => new Color(0.42f, 0.72f, 1.00f, 1f),
            ItemRarity.Epic => new Color(0.86f, 0.52f, 0.96f, 1f),
            _ => TxtPrimary
        };

        private static string ShortCategoryLabel(ItemCategory c) => c switch
        {
            ItemCategory.Food => "Thức ăn",
            ItemCategory.HpPotion => "Hồi HP",
            ItemCategory.MpPotion => "Hồi MP",
            ItemCategory.Utility => "Hỗ trợ",
            ItemCategory.EnhanceStone => "Đá cường hóa",
            ItemCategory.Material => "Nguyên liệu",
            ItemCategory.GoldIngot => "Thỏi vàng",
            ItemCategory.SkillManual => "Bí kíp",
            ItemCategory.QuestItem => "Nhiệm vụ",
            _ => c.ToString()
        };

        private static bool FilterMatches(ItemDefinition d, ItemFilter f) => f switch
        {
            ItemFilter.All => true,
            ItemFilter.Weapon => d.category == ItemCategory.Equipment && d.equipSlot == EquipmentSlot.Weapon,
            ItemFilter.Armor => d.category == ItemCategory.Equipment && d.equipSlot == EquipmentSlot.Armor,
            ItemFilter.Accessory => d.category == ItemCategory.Equipment && d.equipSlot != EquipmentSlot.Weapon && d.equipSlot != EquipmentSlot.Armor,
            ItemFilter.Consumable => d.category == ItemCategory.HpPotion || d.category == ItemCategory.MpPotion || d.category == ItemCategory.Food || d.category == ItemCategory.Utility,
            ItemFilter.Material => d.category == ItemCategory.EnhanceStone || d.category == ItemCategory.Material || d.category == ItemCategory.GoldIngot,
            ItemFilter.Quest => d.category == ItemCategory.SkillManual || d.category == ItemCategory.QuestItem,
            _ => true
        };

        // --- UI Builders ---

        private GameObject MakeScrollTab(string name, RectTransform parent, out RectTransform content)
        {
            var root = ArenaUiStyle.CreateRect(name, parent);
            ArenaUiStyle.Stretch(root);

            var sr = root.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.scrollSensitivity = 28f;

            var vp = ArenaUiStyle.CreateRect("Viewport", root);
            ArenaUiStyle.Stretch(vp);
            vp.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0.01f);
            vp.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            content = ArenaUiStyle.CreateRect("Content", vp);
            content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.padding = new RectOffset(0, 2, 0, 4);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = vp;
            sr.content = content;
            return root.gameObject;
        }

        private TMP_Text AddSummaryBox(string name, Transform parent, ArenaUiTheme theme, string initial, float height)
        {
            var box = MakeFlatBox(name, parent, SurfaceBox, BorderSlate);
            box.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            var txt = ArenaUiStyle.CreateText("Text", box.transform, theme, initial, 10.8f, TxtPrimary, TextAlignmentOptions.TopLeft);
            ArenaUiStyle.Stretch(txt.rectTransform, 7, 5, 7, 5);
            return txt;
        }

        private void AddSectionHeader(Transform parent, ArenaUiTheme theme, string title)
        {
            var hdr = ArenaUiStyle.CreateRect("Section_" + title, parent);
            hdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;
            var lbl = ArenaUiStyle.CreateText("Label", hdr, theme, title, 11f, TxtAccent, TextAlignmentOptions.BottomLeft, bold: true);
            ArenaUiStyle.Stretch(lbl.rectTransform, 2, 2, 2, 0);
            var line = ArenaUiStyle.CreateRect("Line", hdr).gameObject.AddComponent<Image>();
            line.color = DividerLine;
            line.raycastTarget = false;
            line.rectTransform.anchorMin = new Vector2(0f, 0f); line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.pivot = new Vector2(0.5f, 0f);
            line.rectTransform.anchoredPosition = Vector2.zero;
            line.rectTransform.sizeDelta = new Vector2(0f, 1f);
        }

        private RectTransform MakeRow(string name, Transform parent, float height, float spacing)
        {
            var row = ArenaUiStyle.CreateRect(name, parent);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            return row;
        }

        private RectTransform MakeCardRow(string name, Transform parent, float height, out HorizontalLayoutGroup hlg)
        {
            var card = ArenaUiStyle.CreateRect(name, parent).gameObject.AddComponent<Image>();
            card.color = CardRow;
            card.raycastTarget = false;
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 5, 3, 3);
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            return card.rectTransform;
        }

        private void AddTogglePillRow(Transform parent, ArenaUiTheme theme, string btnName, string label, Func<bool> getter, Action onToggle)
        {
            var card = MakeCardRow(btnName + "_Row", parent, 26f, out _);
            var lbl = ArenaUiStyle.CreateText("Label", card, theme, label, 11f, TxtPrimary, TextAlignmentOptions.MidlineLeft);
            lbl.enableAutoSizing = true; lbl.fontSizeMin = 9f; lbl.fontSizeMax = 11f;
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var pillBg = ArenaUiStyle.CreateRect(btnName, card).gameObject.AddComponent<Image>();
            pillBg.color = PillOffBg;
            pillBg.gameObject.AddComponent<LayoutElement>().preferredWidth = 56f;
            var btn = pillBg.gameObject.AddComponent<Button>();
            btn.targetGraphic = pillBg;
            btn.onClick.AddListener(() =>
            {
                onToggle?.Invoke();
                Refresh();
            });

            var pillLbl = ArenaUiStyle.CreateText("State", pillBg.transform, theme, "TẮT", 10.5f, Color.white, TextAlignmentOptions.Center, bold: true);
            ArenaUiStyle.Stretch(pillLbl.rectTransform, 2, 1, 2, 1);

            toggleRows.Add(new ToggleRowBinding { pillBg = pillBg, pillLabel = pillLbl, getter = getter });
        }

        private void AddHighlightBtn(string name, Transform parent, ArenaUiTheme theme, string label, float fontSize, Func<bool> isActive, Action onClick)
        {
            var btn = MakeFlatBtn(name, parent, theme, label, 70, 24, fontSize, onClick);
            btn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            highlightBtns.Add(new HighlightBinding
            {
                bg = btn.targetGraphic as Image,
                label = btn.GetComponentInChildren<TMP_Text>(),
                isActive = isActive
            });
        }

        private void AddPresetBtn(Transform parent, ArenaUiTheme theme, string label, DevProfileId profile, Func<bool> isActive)
        {
            AddHighlightBtn($"Preset_{profile}", parent, theme, label, 10.5f, isActive, () =>
            {
                router.ShowToast(router.Economy.DevApplyPresetProfile(profile));
                Refresh();
            });
        }

        private void AddFilterBtn(Transform parent, ArenaUiTheme theme, string label, ItemFilter f)
        {
            AddHighlightBtn($"Filter_{f}", parent, theme, label, 10f,
                () => itemFilter == f,
                () => { itemFilter = f; RebuildItemCatalogList(); RefreshLiveReadouts(); });
        }

        private Image MakeFlatBox(string name, Transform parent, Color fillColor, Color borderColor)
        {
            var outer = ArenaUiStyle.CreateRect(name, parent).gameObject.AddComponent<Image>();
            outer.color = borderColor;
            var inner = ArenaUiStyle.CreateRect("Fill", outer.transform).gameObject.AddComponent<Image>();
            inner.color = fillColor;
            ArenaUiStyle.Stretch(inner.rectTransform, 1, 1, 1, 1);
            inner.raycastTarget = false;
            return outer;
        }

        private Button MakeFlatBtn(string name, Transform parent, ArenaUiTheme theme, string label, float w, float h, float fontSize, Action onClick)
        {
            var bg = ArenaUiStyle.CreateRect(name, parent).gameObject.AddComponent<Image>();
            bg.color = BtnIdle;
            bg.rectTransform.sizeDelta = new Vector2(w, h);
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.24f, 1f);
            colors.pressedColor = new Color(0.84f, 0.86f, 0.92f, 1f);
            btn.colors = colors;

            var lbl = ArenaUiStyle.CreateText("Label", bg.transform, theme, label, fontSize, TxtPrimary, TextAlignmentOptions.Center, bold: true);
            lbl.enableAutoSizing = true; lbl.fontSizeMin = 8.5f; lbl.fontSizeMax = fontSize;
            lbl.textWrappingMode = TextWrappingModes.NoWrap;
            ArenaUiStyle.Stretch(lbl.rectTransform, 4, 1, 4, 1);
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }

        private TMP_InputField MakeFlatInput(string name, Transform parent, ArenaUiTheme theme, string placeholder, float w, float h, float fontSize, TMP_InputField.ContentType contentType = TMP_InputField.ContentType.Standard)
        {
            var outer = MakeFlatBox(name, parent, SurfaceBox, BorderSlate);
            outer.rectTransform.sizeDelta = new Vector2(w, h);
            var field = outer.gameObject.AddComponent<TMP_InputField>();
            field.targetGraphic = outer;
            field.contentType = contentType;
            field.onFocusSelectAll = false;
            field.restoreOriginalTextOnEscape = false;
            field.onSelect.AddListener(_ =>
            {
                int end = field.text != null ? field.text.Length : 0;
                field.caretPosition = end;
                field.selectionAnchorPosition = end;
                field.selectionFocusPosition = end;
            });

            var vp = ArenaUiStyle.CreateRect("TextArea", outer.transform);
            ArenaUiStyle.Stretch(vp, 6, 2, 6, 2);
            vp.gameObject.AddComponent<RectMask2D>();
            var ph = ArenaUiStyle.CreateText("Placeholder", vp, theme, placeholder, fontSize, TxtMuted, TextAlignmentOptions.MidlineLeft);
            ArenaUiStyle.Stretch(ph.rectTransform);
            var txt = ArenaUiStyle.CreateText("Text", vp, theme, "", fontSize, TxtPrimary, TextAlignmentOptions.MidlineLeft);
            ArenaUiStyle.Stretch(txt.rectTransform);

            field.textViewport = vp;
            field.placeholder = ph;
            field.textComponent = txt;
            return field;
        }

        private static void SetBtnColor(Button b, Color c)
        {
            if (b != null && b.targetGraphic is Image img) img.color = c;
        }
    }
}
