using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HuyenLo.Probes.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    public sealed class ArenaDevPanelView : MonoBehaviour
    {
        private enum DevTab { Combat = 0, Profile = 1, Items = 2, Map = 3 }
        private enum ItemFilter { All = 0, Weapon = 1, Armor = 2, Accessory = 3, Consumable = 4, Material = 5, Quest = 6 }

        [SerializeField] private ArenaUiRouter router;
        private bool built;
        private DevTab activeTab = DevTab.Items;
        private ItemFilter itemFilter = ItemFilter.All;
        private ItemRarity grantRarity = ItemRarity.Common;
        private string selectedTemplateId = "wpn_kiem_1_bach_hac";

        private GameObject panelRoot;
        private readonly Button[] tabButtons = new Button[4];
        private readonly GameObject[] tabContents = new GameObject[4];

        private TMP_Text combatStatusText;
        private TMP_InputField testDmgInput;
        private TMP_Text profileSummaryText;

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
        private BambooProbeDebugTools cachedDebugTools;
        private BambooProbeInput cachedInput;
        private BambooProbeVisual cachedVisual;

        private void ResolveSceneRefs()
        {
            if (cachedDebugTools == null) cachedDebugTools = FindAnyObjectByType<BambooProbeDebugTools>();
            if (cachedInput == null) cachedInput = FindAnyObjectByType<BambooProbeInput>();
            if (cachedVisual == null) cachedVisual = FindAnyObjectByType<BambooProbeVisual>();
        }

        private static readonly Color BgDark = new Color(0.08f, 0.09f, 0.12f, 0.94f);
        private static readonly Color BorderSlate = new Color(0.27f, 0.33f, 0.43f, 0.95f);
        private static readonly Color SurfaceBox = new Color(0.12f, 0.14f, 0.19f, 1f);
        private static readonly Color BtnIdle = new Color(0.18f, 0.22f, 0.29f, 1f);
        private static readonly Color BtnActive = new Color(0.17f, 0.40f, 0.78f, 1f);
        private static readonly Color TxtPrimary = new Color(0.92f, 0.94f, 0.98f, 1f);
        private static readonly Color TxtMuted = new Color(0.68f, 0.74f, 0.84f, 1f);
        private static readonly Color TxtAccent = new Color(0.98f, 0.82f, 0.36f, 1f);

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public void SetOpen(bool open)
        {
            EnsureBuilt();
            panelRoot.SetActive(open);
            if (open) Refresh();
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

        private void EnsureBuilt()
        {
            if (built) return;
            built = true;
            if (router == null) router = GetComponentInParent<ArenaUiRouter>();
            var theme = router.Theme;

            // Minimalist flat dark tool panel — compact & low footprint
            var bg = MakeFlatBox("DevFrame", transform, BgDark, BorderSlate);
            panelRoot = bg.gameObject;
            var rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(8f, -16f);
            rt.sizeDelta = new Vector2(272f, 458f);

            var header = ArenaUiStyle.CreateRect("Header", bg.transform);
            header.anchorMin = new Vector2(0, 1); header.anchorMax = new Vector2(1, 1);
            header.pivot = new Vector2(0.5f, 1);
            header.anchoredPosition = new Vector2(0, -6);
            header.sizeDelta = new Vector2(-16, 24);
            var hTitle = ArenaUiStyle.CreateText("Title", header, theme, "DEV TOOLS [F3]", 12.5f, TxtAccent, TextAlignmentOptions.MidlineLeft, bold: true);
            ArenaUiStyle.Stretch(hTitle.rectTransform, 2, 0, 28, 0);

            var closeBtn = MakeFlatBtn("Close", header, theme, "×", 22, 22, 14f, () => router.SetDevPanelOpen(false));
            var crt = (RectTransform)closeBtn.transform;
            crt.anchorMin = crt.anchorMax = new Vector2(1, 0.5f);
            crt.pivot = new Vector2(1, 0.5f);
            crt.anchoredPosition = Vector2.zero;

            var tabRow = ArenaUiStyle.CreateRect("Tabs", bg.transform);
            tabRow.anchorMin = new Vector2(0, 1); tabRow.anchorMax = new Vector2(1, 1);
            tabRow.pivot = new Vector2(0.5f, 1);
            tabRow.anchoredPosition = new Vector2(0, -32);
            tabRow.sizeDelta = new Vector2(-16, 24);
            var tabHlg = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabHlg.spacing = 3; tabHlg.childControlWidth = true; tabHlg.childControlHeight = true; tabHlg.childForceExpandWidth = true;

            string[] tabLabels = { "Chiến đấu", "Hồ sơ", "Vật phẩm", "Bản đồ" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                tabButtons[i] = MakeFlatBtn($"Tab_{i}", tabRow, theme, tabLabels[i], 62, 24, 10.5f, () => { activeTab = (DevTab)idx; Refresh(); });
            }

            var bodyHost = ArenaUiStyle.CreateRect("Body", bg.transform);
            ArenaUiStyle.Stretch(bodyHost, 8, 8, 8, 60);

            tabContents[0] = BuildCombatTab(bodyHost, theme);
            tabContents[1] = BuildProfileTab(bodyHost, theme);
            tabContents[2] = BuildItemsTab(bodyHost, theme);
            tabContents[3] = BuildMapTab(bodyHost, theme);
        }

        private GameObject BuildCombatTab(Transform parent, ArenaUiTheme theme)
        {
            var root = ArenaUiStyle.CreateRect("CombatTab", parent);
            ArenaUiStyle.Stretch(root);
            var vlg = root.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 4; vlg.childControlWidth = true; vlg.childControlHeight = false;

            var statusBox = MakeFlatBox("StatusBg", root, SurfaceBox, BorderSlate);
            statusBox.rectTransform.sizeDelta = new Vector2(0, 58);
            combatStatusText = ArenaUiStyle.CreateText("Status", statusBox.transform, theme, "", 10.5f, TxtPrimary);
            ArenaUiStyle.Stretch(combatStatusText.rectTransform, 6, 4, 6, 4);

            void RowButtons(params (string label, Action action)[] items)
            {
                var row = ArenaUiStyle.CreateRect("Row", root);
                row.sizeDelta = new Vector2(0, 24);
                var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.spacing = 3; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true;
                foreach (var it in items) MakeFlatBtn("Btn", row, theme, it.label, 80, 24, 10.5f, () => { it.action(); Refresh(); });
            }

            RowButtons(
                ("Bật/Tắt Đấu", () => { if (router.Combat != null) router.Combat.CombatEnabled = !router.Combat.CombatEnabled; }),
                ("MP vô hạn", () => { if (router.Combat != null) router.Combat.UnlimitedMP = !router.Combat.UnlimitedMP; }));
            RowButtons(
                ("CD nhanh", () => { if (router.Combat != null) router.Combat.FastSkillCooldowns = !router.Combat.FastSkillCooldowns; }),
                ("AI quái", () => { if (router.Combat != null) router.Combat.AIEnabled = !router.Combat.AIEnabled; }));
            RowButtons(
                ("Bất tử", () => { if (router.Combat != null) router.Combat.Invulnerable = !router.Combat.Invulnerable; }),
                ("Reset HP/CD", () => { router.Combat?.ResetCombat(); router.Economy?.ResetCooldownsForProbe(); }));
            RowButtons(
                ("Quái trước", () => CycleMob(-1)),
                ("Quái kế", () => CycleMob(1)),
                ("Đổi Hỏa/Băng", () => router.Combat?.RandomizeMobElements()));
            RowButtons(
                ("Lv -5", () => AdjMobLevel(-5)),
                ("Lv -1", () => AdjMobLevel(-1)),
                ("Lv +1", () => AdjMobLevel(1)),
                ("Lv +5", () => AdjMobLevel(5)));
            RowButtons(
                ("Auto: Tắt", () => SetAuto(BambooProbeInput.AttackMode.Manual)),
                ("Tại chỗ", () => SetAuto(BambooProbeInput.AttackMode.Stationary)),
                ("Áp sát", () => SetAuto(BambooProbeInput.AttackMode.Approach)));
            RowButtons(
                ("Tầm đánh", () => { ResolveSceneRefs(); if (cachedDebugTools != null) cachedDebugTools.ShowAttackRange = !cachedDebugTools.ShowAttackRange; }),
                ("AI Debug", () => { ResolveSceneRefs(); if (cachedDebugTools != null) cachedDebugTools.ShowMobAI = !cachedDebugTools.ShowMobAI; }),
                ("Collider", () => { ResolveSceneRefs(); if (cachedDebugTools != null) cachedDebugTools.ShowColliders = !cachedDebugTools.ShowColliders; }));

            var dmgRow = ArenaUiStyle.CreateRect("DmgRow", root);
            dmgRow.sizeDelta = new Vector2(0, 26);
            var dh = dmgRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            dh.spacing = 4; dh.childControlWidth = false; dh.childControlHeight = false;
            MakeFlatBtn("ToggleTestDmg", dmgRow, theme, "Test DMG", 82, 24, 10.5f, () =>
            {
                if (router.Combat != null) router.Combat.TestDamageEnabled = !router.Combat.TestDamageEnabled;
                Refresh();
            });
            testDmgInput = MakeFlatInput("TestDmgVal", dmgRow, theme, "25", 82, 24, 11.5f, TMP_InputField.ContentType.IntegerNumber);
            testDmgInput.text = "25";
            MakeFlatBtn("ApplyDmg", dmgRow, theme, "Áp dụng", 82, 24, 10.5f, () =>
            {
                if (router.Combat != null && router.Combat.TrySetTestDamage(testDmgInput.text))
                    router.ShowToast(true, $"[DEV] Test Damage = {router.Combat.TestDamage}");
                Refresh();
            });

            return root.gameObject;
        }

        private GameObject BuildProfileTab(Transform parent, ArenaUiTheme theme)
        {
            var root = ArenaUiStyle.CreateRect("ProfileTab", parent);
            ArenaUiStyle.Stretch(root);
            var vlg = root.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 4; vlg.childControlWidth = true; vlg.childControlHeight = false;

            var sumBox = MakeFlatBox("SumBg", root, SurfaceBox, BorderSlate);
            sumBox.rectTransform.sizeDelta = new Vector2(0, 86);
            profileSummaryText = ArenaUiStyle.CreateText("Summary", sumBox.transform, theme, "", 10.5f, TxtPrimary);
            ArenaUiStyle.Stretch(profileSummaryText.rectTransform, 6, 4, 6, 4);

            void Row(params (string label, Action action)[] items)
            {
                var row = ArenaUiStyle.CreateRect("Row", root);
                row.sizeDelta = new Vector2(0, 24);
                var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.spacing = 3; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true;
                foreach (var it in items) MakeFlatBtn("Btn", row, theme, it.label, 80, 24, 10.5f, () => { it.action(); Refresh(); });
            }

            Row(
                ("Kiếm Lv20", () => router.ShowToast(router.Economy.DevApplyPresetProfile(DevProfileId.SwordLv20))),
                ("Cung Lv20", () => router.ShowToast(router.Economy.DevApplyPresetProfile(DevProfileId.BowLv20))));
            Row(
                ("Tân Lữ 20", () => router.ShowToast(router.Economy.DevApplyPresetProfile(DevProfileId.FreshLv20))),
                ("Tân Lữ Lv1", () => router.ShowToast(router.Economy.DevApplyPresetProfile(DevProfileId.NoviceLv1))));
            Row(
                ("Tân Lữ", () => router.ShowToast(router.Economy.TrySwitchClass(0))),
                ("Phái Kiếm", () => router.ShowToast(router.Economy.TrySwitchClass(1))),
                ("Phái Cung", () => router.ShowToast(router.Economy.TrySwitchClass(2))));
            Row(
                ("Lv -5", () => SetPlayerLvDelta(-5)),
                ("Lv -1", () => SetPlayerLvDelta(-1)),
                ("Lv +1", () => SetPlayerLvDelta(1)),
                ("Lv +5", () => SetPlayerLvDelta(5)));
            Row(
                ("+5 Lực", () => router.ShowToast(router.Economy.TryAllocateAttribute(AttributeType.STR, 5))),
                ("+5 Sinh", () => router.ShowToast(router.Economy.TryAllocateAttribute(AttributeType.VIT, 5))),
                ("+5 Linh", () => router.ShowToast(router.Economy.TryAllocateAttribute(AttributeType.INT, 5))),
                ("+5 Pháp", () => router.ShowToast(router.Economy.TryAllocateAttribute(AttributeType.AGI, 5))));
            Row(
                ("Mặt trước", () => CycleHead(-1)),
                ("Mặt kế", () => CycleHead(1)));

            return root.gameObject;
        }

        private GameObject BuildItemsTab(Transform parent, ArenaUiTheme theme)
        {
            var root = ArenaUiStyle.CreateRect("ItemsTab", parent);
            ArenaUiStyle.Stretch(root);
            var vlg = root.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 4; vlg.childControlWidth = true; vlg.childControlHeight = false;

            goldReadoutText = ArenaUiStyle.CreateText("GoldReadout", root, theme, "Vàng: 0", 11.5f, TxtAccent, bold: true);
            goldReadoutText.rectTransform.sizeDelta = new Vector2(0, 18);

            var goldQuickRow = ArenaUiStyle.CreateRect("GoldQuick", root);
            goldQuickRow.sizeDelta = new Vector2(0, 22);
            var gqH = goldQuickRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            gqH.spacing = 3; gqH.childControlWidth = true; gqH.childControlHeight = true; gqH.childForceExpandWidth = true;
            MakeFlatBtn("G1k", goldQuickRow, theme, "+1.000", 70, 22, 10.5f, () => { router.ShowToast(router.Economy.DevGrantGold(1000)); Refresh(); });
            MakeFlatBtn("G10k", goldQuickRow, theme, "+10.000", 70, 22, 10.5f, () => { router.ShowToast(router.Economy.DevGrantGold(10000)); Refresh(); });
            MakeFlatBtn("G100k", goldQuickRow, theme, "+100.000", 70, 22, 10.5f, () => { router.ShowToast(router.Economy.DevGrantGold(100000)); Refresh(); });

            var goldSetRow = ArenaUiStyle.CreateRect("GoldSet", root);
            goldSetRow.sizeDelta = new Vector2(0, 24);
            var gsH = goldSetRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            gsH.spacing = 4; gsH.childControlWidth = false; gsH.childControlHeight = false;
            goldInput = MakeFlatInput("GoldInput", goldSetRow, theme, "50000", 158, 24, 11.5f, TMP_InputField.ContentType.IntegerNumber);
            MakeFlatBtn("SetGold", goldSetRow, theme, "Đặt Vàng", 94, 24, 10.5f, () => { router.ShowToast(router.Economy.DevSetGold(goldInput.text)); Refresh(); });

            searchInput = MakeFlatInput("Search", root, theme, "Tìm tên hoặc ID...", 256, 24, 11.5f);
            searchInput.onValueChanged.AddListener(_ => RebuildItemList());

            var filterRow = ArenaUiStyle.CreateRect("Filters", root);
            filterRow.sizeDelta = new Vector2(0, 22);
            var fH = filterRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            fH.spacing = 2; fH.childControlWidth = true; fH.childControlHeight = true; fH.childForceExpandWidth = true;
            (string lbl, ItemFilter flt)[] flts =
            {
                ("Tất", ItemFilter.All), ("VK", ItemFilter.Weapon), ("Giáp", ItemFilter.Armor),
                ("Phụ", ItemFilter.Accessory), ("Dùng", ItemFilter.Consumable), ("Đá", ItemFilter.Material), ("NV", ItemFilter.Quest)
            };
            foreach (var f in flts)
            {
                var captured = f.flt;
                MakeFlatBtn($"F_{captured}", filterRow, theme, f.lbl, 34, 22, 9.5f, () => { itemFilter = captured; RebuildItemList(); });
            }

            var listBg = MakeFlatBox("CatalogBg", root, SurfaceBox, BorderSlate);
            listBg.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            listBg.rectTransform.sizeDelta = new Vector2(0, 200);
            var sr = listBg.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.scrollSensitivity = 20f;
            var vp = ArenaUiStyle.CreateRect("Viewport", listBg.transform);
            ArenaUiStyle.Stretch(vp, 4, 4, 12, 4);
            vp.gameObject.AddComponent<RectMask2D>();
            sr.viewport = vp;

            catalogListContent = ArenaUiStyle.CreateRect("Content", vp);
            catalogListContent.anchorMin = new Vector2(0, 1); catalogListContent.anchorMax = new Vector2(1, 1);
            catalogListContent.pivot = new Vector2(0.5f, 1);
            catalogListContent.offsetMin = Vector2.zero;
            catalogListContent.offsetMax = Vector2.zero;
            var cVlg = catalogListContent.gameObject.AddComponent<VerticalLayoutGroup>();
            cVlg.spacing = 2; cVlg.childControlWidth = true; cVlg.childControlHeight = false;
            cVlg.padding = new RectOffset(1, 1, 1, 1);
            catalogListContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = catalogListContent;

            var sbTrack = ArenaUiStyle.CreateRect("Scrollbar", listBg.transform).gameObject.AddComponent<Image>();
            sbTrack.color = new Color(0.15f, 0.18f, 0.24f, 1f);
            sbTrack.rectTransform.anchorMin = new Vector2(1, 0); sbTrack.rectTransform.anchorMax = new Vector2(1, 1);
            sbTrack.rectTransform.pivot = new Vector2(1, 0.5f);
            sbTrack.rectTransform.anchoredPosition = new Vector2(-2, 0);
            sbTrack.rectTransform.sizeDelta = new Vector2(6, -6);
            var sb = sbTrack.gameObject.AddComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;
            var sbThumb = ArenaUiStyle.CreateRect("Handle", sbTrack.transform).gameObject.AddComponent<Image>();
            sbThumb.color = new Color(0.42f, 0.50f, 0.65f, 1f);
            ArenaUiStyle.Stretch(sbThumb.rectTransform);
            sb.handleRect = sbThumb.rectTransform; sb.targetGraphic = sbThumb;
            sr.verticalScrollbar = sb;

            selectedItemText = ArenaUiStyle.CreateText("SelItem", root, theme, "Chọn vật phẩm từ danh sách", 10.5f, TxtPrimary);
            selectedItemText.rectTransform.sizeDelta = new Vector2(0, 24);

            var grantRow = ArenaUiStyle.CreateRect("GrantRow", root);
            grantRow.sizeDelta = new Vector2(0, 26);
            var grH = grantRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            grH.spacing = 3; grH.childControlWidth = false; grH.childControlHeight = false;

            rarityBtn = MakeFlatBtn("Rarity", grantRow, theme, "Thường", 74, 24, 10.5f, CycleRarity);
            rarityBtnLabel = rarityBtn.GetComponentInChildren<TMP_Text>();
            qtyInput = MakeFlatInput("Qty", grantRow, theme, "1", 56, 24, 11.5f, TMP_InputField.ContentType.Standard);
            qtyInput.text = "1";
            MakeFlatBtn("GrantBtn", grantRow, theme, "Cấp vào túi", 120, 24, 11f, OnGrantItem);

            return root.gameObject;
        }

        private GameObject BuildMapTab(Transform parent, ArenaUiTheme theme)
        {
            var root = ArenaUiStyle.CreateRect("MapTab", parent);
            ArenaUiStyle.Stretch(root);
            var vlg = root.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 4; vlg.childControlWidth = true; vlg.childControlHeight = false;

            var telBox = MakeFlatBox("TelBg", root, SurfaceBox, BorderSlate);
            telBox.rectTransform.sizeDelta = new Vector2(0, 48);
            mapTelemetryText = ArenaUiStyle.CreateText("Telemetry", telBox.transform, theme, "", 10.5f, TxtPrimary);
            ArenaUiStyle.Stretch(mapTelemetryText.rectTransform, 6, 4, 6, 4);

            var toggleRow = ArenaUiStyle.CreateRect("ArrowToggles", root);
            toggleRow.sizeDelta = new Vector2(0, 24);
            var tH = toggleRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            tH.spacing = 3; tH.childControlWidth = true; tH.childControlHeight = true; tH.childForceExpandWidth = true;
            MakeFlatBtn("ToggleExitArrows", toggleRow, theme, "Mũi tên map", 120, 24, 10f, () => { router.ShowExitArrows = !router.ShowExitArrows; });
            MakeFlatBtn("ToggleQuestArrow", toggleRow, theme, "Mũi tên NV", 120, 24, 10f, () => { router.ShowQuestArrow = !router.ShowQuestArrow; });

            var gridHost = ArenaUiStyle.CreateRect("Checkpoints", root);
            gridHost.sizeDelta = new Vector2(0, 310);
            var grid = gridHost.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(126, 24);
            grid.spacing = new Vector2(4, 3);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;

            ResolveSceneRefs();
            var dbg = cachedDebugTools;
            var cps = dbg != null ? dbg.Checkpoints : null;
            int count = cps != null ? cps.Length : 0;
            for (int i = 0; i < count; i++)
            {
                int idx = i;
                MakeFlatBtn($"CP_{i}", gridHost, theme, cps[i].label, 126, 24, 10f, () =>
                {
                    ResolveSceneRefs();
                    cachedDebugTools?.TeleportToCheckpoint(idx);
                    Refresh();
                });
            }

            return root.gameObject;
        }

        public void Refresh()
        {
            if (!built) return;
            for (int i = 0; i < 4; i++)
            {
                if (tabContents[i] != null) tabContents[i].SetActive((int)activeTab == i);
                if (tabButtons[i] != null && tabButtons[i].image != null)
                    tabButtons[i].image.color = (int)activeTab == i ? BtnActive : BtnIdle;
            }

            var econ = router.Economy;
            var combat = router.Combat;
            var arena = router.Arena;
            ResolveSceneRefs();
            var dbg = cachedDebugTools;
            var input = cachedInput;
            var vis = cachedVisual;

            if (activeTab == DevTab.Combat && combat != null)
            {
                string mobName = arena != null && arena.Roster != null && arena.SelectedRosterIndex < arena.Roster.Length
                    ? arena.Roster[arena.SelectedRosterIndex].displayName : "?";
                int mobLv = arena != null ? arena.MobLevel : 1;
                combatStatusText.text =
                    $"Chiến đấu: {(combat.CombatEnabled ? "BẬT" : "TẮT")} · MP ∞: {combat.UnlimitedMP} · CD nhanh: {combat.FastSkillCooldowns}\n" +
                    $"AI: {combat.AIEnabled} · Bất tử: {combat.Invulnerable} · Tự đánh: {input?.AutoMode}\n" +
                    $"Quái thử: {mobName} (Lv.{mobLv}) · Test DMG: {(combat.TestDamageEnabled ? combat.TestDamage.ToString() : "Tắt")}";
            }
            else if (activeTab == DevTab.Profile && econ != null && combat != null)
            {
                var st = econ.CurrentStats;
                string headId = vis != null && vis.Appearances != null && vis.Appearances.heads != null && vis.HeadIndex < vis.Appearances.heads.Length
                    ? vis.Appearances.heads[vis.HeadIndex].id : vis?.HeadIndex.ToString();
                string cls = combat.PlayerClass == 1 ? "Kiếm" : combat.PlayerClass == 2 ? "Cung" : "Tân Lữ";
                profileSummaryText.text =
                    $"Phái: {cls} · Cấp {combat.PlayerLevel} · Vàng: {econ.Gold:N0} · Túi: {econ.Bag.UsedSlots}/{econ.Bag.Capacity}\n" +
                    $"Tiềm năng: {econ.UnspentAttributePoints}/{econ.TotalAttributePoints} (Công {econ.Attributes.str} / Sinh {econ.Attributes.vit} / Linh {econ.Attributes.intel} / Pháp {econ.Attributes.agi})\n" +
                    $"Máu {combat.PlayerHP}/{st.MaxHp} · Linh lực {combat.PlayerMP}/{st.MaxMp} · Công {st.Attack} · Thủ {st.Defense}\n" +
                    $"Chính xác {st.Accuracy} · Né {st.Evasion} · Chí mạng {st.critPct:0.#}% · Mặt {headId}";
            }
            else if (activeTab == DevTab.Items && econ != null)
            {
                goldReadoutText.text = $"Vàng: {econ.Gold:N0} · Túi: {econ.Bag.UsedSlots}/{econ.Bag.Capacity}";
                rarityBtnLabel.text = EquipmentStatEvaluator.RarityName(grantRarity);
                if (catalogRowButtons.Count == 0) RebuildItemList();
                UpdateSelectedItemSummary();
            }
            else if (activeTab == DevTab.Map && dbg != null)
            {
                mapTelemetryText.text = $"{dbg.MapLabel}\n{dbg.Overview}";
            }
        }

        private void RebuildItemList()
        {
            var catalog = router.Economy != null ? router.Economy.Catalog : null;
            if (catalog == null || catalogListContent == null) return;

            foreach (var b in catalogRowButtons)
                if (b != null) Destroy(b.gameObject);
            catalogRowButtons.Clear();
            filteredCatalog.Clear();

            string q = NormalizeSearch(searchInput != null ? searchInput.text : "");
            foreach (var def in catalog.items)
            {
                if (def == null) continue;
                if (!MatchesFilter(def, itemFilter)) continue;
                if (!string.IsNullOrEmpty(q))
                {
                    string nameNorm = NormalizeSearch(def.displayName);
                    string idNorm = NormalizeSearch(def.id);
                    if (!nameNorm.Contains(q) && !idNorm.Contains(q)) continue;
                }
                filteredCatalog.Add(def);
            }

            var theme = router.Theme;
            foreach (var def in filteredCatalog)
            {
                var captured = def;
                string tag = def.IsEquipment ? $"[B{def.tier}] " : def.stackable ? "" : "[1/ô] ";
                var btn = MakeFlatBtn($"Item_{def.id}", catalogListContent, theme, $"{tag}{def.displayName}", 238, 22, 10.5f, () =>
                {
                    selectedTemplateId = captured.id;
                    UpdateSelectedItemSummary();
                });
                var lbl = btn.GetComponentInChildren<TMP_Text>();
                lbl.alignment = TextAlignmentOptions.MidlineLeft;
                ArenaUiStyle.Stretch(lbl.rectTransform, 6, 1, 6, 1);
                catalogRowButtons.Add(btn);
            }
            UpdateSelectedItemSummary();
        }

        private void UpdateSelectedItemSummary()
        {
            var def = router.Economy?.Catalog?.Get(selectedTemplateId);
            if (def == null)
            {
                selectedItemText.text = "Chưa chọn vật phẩm trong catalog";
                return;
            }
            string stackText = def.stackable ? "Xếp chồng" : "Không xếp chồng (1/ô)";
            selectedItemText.text = $"{def.displayName} ({def.id}) · {stackText}";
        }

        private void OnGrantItem()
        {
            var res = router.Economy.DevGrantItem(selectedTemplateId, qtyInput != null ? qtyInput.text : "1", grantRarity, 0);
            router.ShowToast(res);
            Refresh();
        }

        private void CycleRarity()
        {
            grantRarity = (ItemRarity)(((int)grantRarity + 1) % 4);
            Refresh();
        }

        private void CycleMob(int delta)
        {
            if (router.Arena == null || router.Arena.Roster == null || router.Arena.Roster.Length == 0) return;
            int n = router.Arena.Roster.Length;
            router.Arena.ChangeMob((router.Arena.SelectedRosterIndex + delta + n) % n);
        }

        private void AdjMobLevel(int delta)
        {
            if (router.Arena == null) return;
            router.Arena.SetMobLevel(Mathf.Clamp(router.Arena.MobLevel + delta, 1, 99));
        }

        private void SetAuto(BambooProbeInput.AttackMode mode)
        {
            ResolveSceneRefs();
            if (cachedInput != null) cachedInput.AutoMode = mode;
        }

        private void SetPlayerLvDelta(int delta)
        {
            if (router.Combat == null) return;
            router.Combat.SetPlayerLevel(Mathf.Clamp(router.Combat.PlayerLevel + delta, 1, 99));
        }

        private void CycleHead(int delta)
        {
            ResolveSceneRefs();
            var vis = cachedVisual;
            if (vis == null || vis.Appearances == null || vis.Appearances.heads == null || vis.Appearances.heads.Length == 0) return;
            int n = vis.Appearances.heads.Length;
            vis.HeadIndex = (vis.HeadIndex + delta + n) % n;
        }

        private static bool MatchesFilter(ItemDefinition def, ItemFilter filter) => filter switch
        {
            ItemFilter.Weapon => def.IsEquipment && def.equipSlot == EquipmentSlot.Weapon,
            ItemFilter.Armor => def.IsEquipment && def.equipSlot == EquipmentSlot.Armor,
            ItemFilter.Accessory => def.IsEquipment && (def.equipSlot == EquipmentSlot.Ring || def.equipSlot == EquipmentSlot.Necklace || def.equipSlot == EquipmentSlot.JadeCharm || def.equipSlot == EquipmentSlot.SpiritSeal),
            ItemFilter.Consumable => def.category == ItemCategory.Food || def.category == ItemCategory.HpPotion || def.category == ItemCategory.MpPotion || def.category == ItemCategory.Utility,
            ItemFilter.Material => def.category == ItemCategory.EnhanceStone || def.category == ItemCategory.Material || def.category == ItemCategory.GoldIngot || def.category == ItemCategory.SkillManual,
            ItemFilter.Quest => def.category == ItemCategory.QuestItem,
            _ => true
        };

        private static string NormalizeSearch(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            var decomposed = s.Trim().ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            foreach (char ch in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            }
            return sb.ToString();
        }
    }
}
