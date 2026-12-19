using System.Collections.Generic;
using HuyenLo.Probes.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    // UI reads server snapshots. All mutations go through the Online intent callbacks.
    public sealed class OnlineServices
    {
        public ArenaUiTheme theme;
        public InventoryContainer bag, storage;
        public ArenaItemCatalog catalog;
        public int level, playerClass;
        public long gold;
        public System.Action back, rest, openTransfer, openEnhance;
        public System.Action<long> enhance;
        public System.Action<long, long> transfer;
        public System.Action<bool, long> move;
    }

    public sealed class ArenaStorageWindow : MonoBehaviour
    {
        [SerializeField] private ArenaUiRouter router;
        public OnlineServices Online { get; set; }
        private ArenaUiTheme Theme => Online?.theme ?? router.Theme;
        private string BackLabel => Online != null ? "Đóng [2]" : router.BackCommandLabel;
        private void Back() { if (Online != null) Online.back(); else router.Back(); }
        private bool built;
        private TMP_Text backLabel;
        private bool depositMode; // false = Kho 40 ô (Rút), true = Hành trang 60 ô (Gửi)

        private TMP_Text titleText;
        private TMP_Text capacityText;
        private Button withdrawTabBtn;
        private Button depositTabBtn;
        private readonly List<ItemSlotView> gridSlots = new List<ItemSlotView>();
        private ItemDetailsPanel detailsPanel;
        private Button confirmBtn;
        private TMP_Text confirmLabel;

        private long selectedInstanceId;

        public bool Depositing => depositMode;
        public void SwitchTab() => (depositMode ? withdrawTabBtn : depositTabBtn).onClick.Invoke();

        public void Open()
        {
            EnsureBuilt();
            backLabel.text = BackLabel;
            depositMode = false;
            selectedInstanceId = 0;
            Refresh();
        }

        private void EnsureBuilt()
        {
            if (built) return;
            built = true;
            if (router == null) router = GetComponentInParent<ArenaUiRouter>();
            var theme = Theme;

            var bg = ArenaUiStyle.CreateSlicedImage("StorageFrame", transform, theme.panel, 1.0f);
            bg.rectTransform.sizeDelta = new Vector2(760, 500);

            var banner = ArenaUiStyle.CreateSlicedImage("Banner", bg.transform, theme.banner, 1.0f);
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            banner.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            banner.rectTransform.anchoredPosition = new Vector2(0, -4);
            banner.rectTransform.sizeDelta = new Vector2(280, 36);
            titleText = ArenaUiStyle.CreateText("Title", banner.transform, theme, "Kho Đồ Mộc An", 17f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, title: true, outlined: true);
            ArenaUiStyle.Stretch(titleText.rectTransform, 18, 4, 18, 4);

            var topBar = ArenaUiStyle.CreateRect("TopBar", bg.transform);
            topBar.anchorMin = new Vector2(0, 1); topBar.anchorMax = new Vector2(1, 1);
            topBar.pivot = new Vector2(0.5f, 1);
            topBar.anchoredPosition = new Vector2(0, -36);
            topBar.sizeDelta = new Vector2(-40, 32);
            var topHlg = topBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            topHlg.spacing = 8;
            topHlg.childAlignment = TextAnchor.MiddleLeft;
            topHlg.childControlWidth = false;
            topHlg.childControlHeight = false;
            topHlg.childForceExpandWidth = false;
            topHlg.childForceExpandHeight = false;

            withdrawTabBtn = ArenaUiStyle.CreateTabButton("WithdrawTab", topBar, theme, "Kho Mộc An (Rút)", 148, 28, 13f, () => { depositMode = false; selectedInstanceId = 0; Refresh(); });
            depositTabBtn = ArenaUiStyle.CreateTabButton("DepositTab", topBar, theme, "Hành Trang (Gửi)", 148, 28, 13f, () => { depositMode = true; selectedInstanceId = 0; Refresh(); });
            ArenaUiStyle.CreateButton("RestBtn", topBar, theme, "Nghỉ ngơi", 100, 28, 13f, () =>
            {
                if (Online != null) { Online.rest(); return; }
                router.ShowToast(router.Economy.TryRestAtMocAn());
                Refresh();
            });
            capacityText = ArenaUiStyle.CreateText("Capacity", topBar, theme, "Kho: 0/40 · Túi: 0/60", 13.5f, ArenaUiStyle.TextGold, TextAlignmentOptions.MidlineRight, bold: true);
            capacityText.rectTransform.sizeDelta = new Vector2(260, 28);

            var body = ArenaUiStyle.CreateRect("Body", bg.transform);
            ArenaUiStyle.Stretch(body, 20, 18, 20, 74);
            var hlg = body.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12;
            hlg.childControlWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var scrollBg = ArenaUiStyle.CreateSlicedImage("GridBg", body, theme.hudSubpanel, 1.0f);
            scrollBg.rectTransform.sizeDelta = new Vector2(396, 0);
            var sr = scrollBg.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.scrollSensitivity = 20f;

            var viewport = ArenaUiStyle.CreateRect("Viewport", scrollBg.transform);
            ArenaUiStyle.Stretch(viewport, 4, 4, 16, 4);
            viewport.gameObject.AddComponent<RectMask2D>();
            sr.viewport = viewport;

            var content = ArenaUiStyle.CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(61, 61);
            grid.spacing = new Vector2(1, 1);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 6;
            grid.padding = new RectOffset(1, 1, 1, 1);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = content;

            var sbTrack = ArenaUiStyle.CreateSlicedImage("Scrollbar", scrollBg.transform, theme.scrollTrack, 1.0f);
            sbTrack.rectTransform.anchorMin = new Vector2(1, 0); sbTrack.rectTransform.anchorMax = new Vector2(1, 1);
            sbTrack.rectTransform.pivot = new Vector2(1, 0.5f);
            sbTrack.rectTransform.anchoredPosition = new Vector2(-4, 0);
            sbTrack.rectTransform.sizeDelta = new Vector2(10, -14);
            var sb = sbTrack.gameObject.AddComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;
            var sbThumb = ArenaUiStyle.CreateSlicedImage("Handle", sbTrack.transform, theme.scrollThumb, 1.0f);
            ArenaUiStyle.Stretch(sbThumb.rectTransform);
            sb.handleRect = sbThumb.rectTransform; sb.targetGraphic = sbThumb;
            sr.verticalScrollbar = sb;

            for (int i = 0; i < ArenaEconomySession.BagCapacity; i++)
            {
                int idx = i;
                var slot = ItemSlotView.Create($"StorSlot_{i}", content, theme, 61f, 50f);
                slot.button.onClick.AddListener(() => OnSlotClicked(idx));
                gridSlots.Add(slot);
            }

            var rightCol = ArenaUiStyle.CreateRect("RightCol", body);
            rightCol.sizeDelta = new Vector2(312, 0);
            var rVlg = rightCol.gameObject.AddComponent<VerticalLayoutGroup>();
            rVlg.spacing = 6; rVlg.childControlWidth = true; rVlg.childControlHeight = true; rVlg.childForceExpandHeight = false;

            detailsPanel = ItemDetailsPanel.Create("Details", rightCol, theme);
            detailsPanel.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            detailsPanel.actionsContainer.gameObject.SetActive(false);

            var commands = ArenaUiStyle.CreateWindowCommands(bg.rectTransform);
            confirmBtn = ArenaUiStyle.CreateWindowCommand("ConfirmStorage", commands, theme, "Lấy về túi [1]", 192f, false, BeginQuantity);
            var backButton = ArenaUiStyle.CreateWindowCommand("CloseWindow", commands, theme, BackLabel, 122f, true, Back);
            backLabel = backButton.GetComponentInChildren<TMP_Text>();
            confirmLabel = confirmBtn.GetComponentInChildren<TMP_Text>();
        }

        public void Refresh()
        {
            if (!built) return;
            var bag = Online?.bag ?? router?.Economy?.Bag;
            var catalog = Online?.catalog ?? router?.Economy?.Catalog;
            if (bag == null || catalog == null) return;
            var combat = router?.Combat;
            var storage = Online?.storage ?? router.Economy.Storage;

            ArenaUiStyle.SetTabActive(withdrawTabBtn, Theme, !depositMode);
            ArenaUiStyle.SetTabActive(depositTabBtn, Theme, depositMode);
            capacityText.text = $"Kho: {storage.UsedSlots}/{storage.Capacity} · Túi: {bag.UsedSlots}/{bag.Capacity}";

            var container = depositMode ? bag : storage;
            ItemInstance selectedInst = null;

            for (int i = 0; i < gridSlots.Count; i++)
            {
                var slot = gridSlots[i];
                if (i >= container.Capacity)
                {
                    slot.gameObject.SetActive(false);
                    continue;
                }
                slot.gameObject.SetActive(true);
                var inst = container.GetSlot(i);
                var def = inst != null ? catalog.Get(inst.templateId) : null;
                bool canMove = inst != null && def != null && (!depositMode || (def.canStoreInStorage && inst.binding != ItemBinding.QuestBound));
                bool isSel = inst != null && inst.instanceId == selectedInstanceId;
                slot.BindInstance(Theme, inst, def, isSel, unavailable: inst != null && !canMove);
                if (isSel) selectedInst = inst;
            }

            if (selectedInst != null)
            {
                var def = catalog.Get(selectedInst.templateId);
                string warn = depositMode && (!def.canStoreInStorage || selectedInst.binding == ItemBinding.QuestBound)
                    ? "Vật phẩm nhiệm vụ không thể gửi kho"
                    : "";
                detailsPanel.ShowInstance(selectedInst, def, Online?.level ?? (combat != null ? combat.PlayerLevel : 1), Online?.playerClass ?? (combat != null ? combat.PlayerClass : 0), false, warn);
            }
            else
            {
                detailsPanel.Clear(depositMode ? "Chọn vật phẩm trong Hành trang để gửi vào Kho." : "Chọn vật phẩm trong Kho Mộc An để lấy về túi.");
            }
            confirmLabel.text = depositMode ? "Gửi vào kho [1]" : "Lấy về túi [1]";
        }

        private void OnSlotClicked(int idx)
        {
            var container = depositMode ? Online?.bag ?? router.Economy.Bag : Online?.storage ?? router.Economy.Storage;
            if (idx >= container.Capacity) return;
            var inst = container.GetSlot(idx);
            selectedInstanceId = inst != null ? inst.instanceId : 0;
            Refresh();
        }

        private void BeginQuantity()
        {
            if (selectedInstanceId == 0) return;
            long item = selectedInstanceId;
            if (Online != null) { Online.move(depositMode, item); return; }
            bool deposit = depositMode;
            var econ = router.Economy;
            if (econ == null) return;
            var container = deposit ? econ.Bag : econ.Storage;
            var inst = container.FindByInstanceId(item);
            if (inst == null) return;
            var def = econ.Catalog != null ? econ.Catalog.Get(inst.templateId) : null;
            if (def == null || !def.stackable || inst.quantity <= 1)
            {
                var result = deposit
                    ? econ.TryDepositToStorage(item, 1)
                    : econ.TryWithdrawFromStorage(item, 1);
                router.ShowToast(result);
                if (result.ok) selectedInstanceId = 0;
                Refresh();
                return;
            }

            router.OpenEntryPrompt(deposit ? "Số lượng gửi vào kho" : "Số lượng lấy về túi", "", true, "Đồng ý [Enter]", value =>
            {
                int quantity = int.TryParse(value, out int amount) ? amount : 0;
                var result = deposit
                    ? router.Economy.TryDepositToStorage(item, quantity)
                    : router.Economy.TryWithdrawFromStorage(item, quantity);
                router.ShowToast(result);
                if (result.ok) selectedInstanceId = 0;
                Refresh();
                return result.ok;
            });
        }

        public void ConfirmFromSlot(ItemSlotView slot)
        {
            if (slot.BoundInstanceId == 0) return;
            slot.button.onClick.Invoke();
            BeginQuantity();
        }
    }
}
