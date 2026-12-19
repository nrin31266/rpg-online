using System.Collections.Generic;
using HuyenLo.Probes.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HuyenLo.Probes.UI
{
    public sealed class ArenaShopWindow : MonoBehaviour
    {
        [SerializeField] private ArenaUiRouter router;
        private bool built;
        private NpcId currentNpc;
        private bool sellTab;

        private TMP_Text titleText;
        private TMP_Text goldText;
        private Button buyTabBtn;
        private Button sellTabBtn;
        private readonly List<ItemSlotView> gridSlots = new List<ItemSlotView>();
        private ItemDetailsPanel detailsPanel;
        private Button confirmBtn;
        private TMP_Text confirmBtnLabel;
        private RectTransform choices;
        private Button oneButton;
        private TMP_Text oneLabel;
        private TMP_Text manyLabel;
        private TMP_Text backLabel;
        private Selectable actionSource;

        private string selectedBuyTemplateId;
        private long selectedSellInstanceId;
        private List<ItemDefinition> currentBuyCatalog = new List<ItemDefinition>();

        internal bool Selling => sellTab;

        public void SwitchTab()
        {
            var next = sellTab ? buyTabBtn : sellTabBtn;
            next.Select();
            next.onClick.Invoke();
        }

        public Transform NavigationRoot => choices != null && choices.gameObject.activeSelf ? choices : transform;

        ArenaUiTheme onlineTheme;
        ArenaItemCatalog onlineCatalog;
        InventoryContainer onlineBag;
        int onlineClass, onlineLevel;
        long onlineGold;
        System.Action onlineBack;
        System.Action<string, System.Func<int, bool>> onlineQuantity;
        System.Func<bool, string, long, int, bool> onlineTrade;
        ArenaUiTheme Theme => router ? router.Theme : onlineTheme;
        string BackLabel => router ? router.BackCommandLabel : "Đóng [2]";
        ArenaItemCatalog Catalog => router ? router.Economy.Catalog : onlineCatalog;
        InventoryContainer Bag => router ? router.Economy.Bag : onlineBag;

        public void BindOnline(ArenaUiTheme theme, ArenaItemCatalog catalog, System.Action back,
            System.Action<string, System.Func<int, bool>> quantity,
            System.Func<bool, string, long, int, bool> trade)
        {
            onlineTheme = theme;
            onlineCatalog = catalog;
            onlineBack = back;
            onlineQuantity = quantity;
            onlineTrade = trade;
        }

        public void UpdateOnline(InventoryContainer bag, long gold, int level, int playerClass)
        {
            onlineBag = bag;
            onlineGold = gold;
            onlineLevel = level;
            onlineClass = playerClass;
            Refresh();
        }

        public void Open(NpcId npcId)
        {
            EnsureBuilt();
            currentNpc = npcId;
            sellTab = false;
            selectedBuyTemplateId = null;
            selectedSellInstanceId = 0;
            CancelItemActions();
            backLabel.text = BackLabel;
            Refresh();
            if (EventSystem.current != null) buyTabBtn.Select();
        }

        private void EnsureBuilt()
        {
            if (built) return;
            built = true;
            if (router == null) router = GetComponentInParent<ArenaUiRouter>();
            var theme = Theme;

            var bg = ArenaUiStyle.CreateSlicedImage("ShopFrame", transform, theme.panel, 1.0f);
            bg.rectTransform.sizeDelta = new Vector2(760, 500);

            var banner = ArenaUiStyle.CreateSlicedImage("Banner", bg.transform, theme.banner, 1.0f);
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            banner.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            banner.rectTransform.anchoredPosition = new Vector2(0, -4);
            banner.rectTransform.sizeDelta = new Vector2(280, 36);
            titleText = ArenaUiStyle.CreateText("Title", banner.transform, theme, "Cửa Hàng", 17f, ArenaUiStyle.TextGold, TextAlignmentOptions.Center, bold: true, title: true, outlined: true);
            ArenaUiStyle.Stretch(titleText.rectTransform, 18, 4, 18, 4);

            // Top bar: Buy / Sell tabs + Gold
            var topBar = ArenaUiStyle.CreateRect("TopBar", bg.transform);
            topBar.anchorMin = new Vector2(0, 1); topBar.anchorMax = new Vector2(1, 1);
            topBar.pivot = new Vector2(0.5f, 1);
            topBar.anchoredPosition = new Vector2(0, -36);
            topBar.sizeDelta = new Vector2(-40, 32);

            buyTabBtn = ArenaUiStyle.CreateTabButton("BuyTab", topBar, theme, "Mua", 104, 30, 13.5f, () => { CancelItemActions(); sellTab = false; Refresh(); });
            ((RectTransform)buyTabBtn.transform).anchoredPosition = new Vector2(-308, 0);
            sellTabBtn = ArenaUiStyle.CreateTabButton("SellTab", topBar, theme, "Bán", 104, 30, 13.5f, () => { CancelItemActions(); sellTab = true; Refresh(); });
            ((RectTransform)sellTabBtn.transform).anchoredPosition = new Vector2(-198, 0);

            var balance = ArenaUiStyle.CreateRect("ShopGold", topBar);
            balance.anchorMin = balance.anchorMax = new Vector2(1f, 0.5f);
            balance.pivot = new Vector2(1f, 0.5f);
            balance.anchoredPosition = new Vector2(-4f, 0f);
            balance.sizeDelta = new Vector2(156f, 32f);
            var balanceLayout = balance.gameObject.AddComponent<HorizontalLayoutGroup>();
            balanceLayout.spacing = 6f;
            balanceLayout.childAlignment = TextAnchor.MiddleRight;
            balanceLayout.childControlWidth = true;
            balanceLayout.childControlHeight = true;
            balanceLayout.childForceExpandWidth = false;
            balanceLayout.childForceExpandHeight = false;
            var goldIcon = ArenaUiStyle.CreateRect("GoldIcon", balance).gameObject.AddComponent<Image>();
            goldIcon.sprite = theme.goldIcon;
            goldIcon.preserveAspect = true;
            goldIcon.raycastTarget = false;
            var coinSize = goldIcon.gameObject.AddComponent<LayoutElement>();
            coinSize.preferredWidth = coinSize.preferredHeight = 16f;
            goldText = ArenaUiStyle.CreateText("GoldText", balance, theme, "0", 14.5f, ArenaUiStyle.TextGold, TextAlignmentOptions.MidlineRight, bold: true);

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
                var slot = ItemSlotView.Create($"ShopSlot_{i}", content, theme, 61f, 50f);
                slot.Setup(theme, null, i);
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
            var close = ArenaUiStyle.CreateWindowCommand("CloseShop", commands, theme, BackLabel, 122f, true, () => { if (router) router.Back(); else onlineBack(); });
            backLabel = close.GetComponentInChildren<TMP_Text>();
            confirmBtn = ArenaUiStyle.CreateWindowCommand("ShopAction", commands, theme, "Mua [1]", 116f, false,
                () => OpenItemActions(SelectedItemSlot()));
            confirmBtnLabel = confirmBtn.GetComponentInChildren<TMP_Text>();
            choices = ArenaUiStyle.CreateRect("ShopChoices", commands);
            choices.sizeDelta = new Vector2(258f, 34f);
            ArenaUiStyle.PlaceWindowCommand(choices, false);
            var choicesLayout = choices.gameObject.AddComponent<HorizontalLayoutGroup>();
            choicesLayout.spacing = 6f;
            choicesLayout.childControlHeight = false;
            choicesLayout.childControlWidth = false;
            choicesLayout.childForceExpandWidth = false;
            choicesLayout.childForceExpandHeight = false;
            choicesLayout.childAlignment = TextAnchor.MiddleLeft;
            oneButton = ArenaUiStyle.CreateButton("TradeOne", choices, theme, "Xác nhận [1]", 124, 34, 14f, () => ConfirmQuantity(1));
            oneLabel = oneButton.GetComponentInChildren<TMP_Text>();
            var many = ArenaUiStyle.CreateButton("TradeMany", choices, theme, "Mua nhiều", 128, 34, 14f, BeginQuantity);
            manyLabel = many.GetComponentInChildren<TMP_Text>();
            choices.gameObject.SetActive(false);

        }

        private ItemSlotView SelectedItemSlot() => gridSlots.Find(slot => sellTab
            ? selectedSellInstanceId != 0 && slot.BoundInstanceId == selectedSellInstanceId
            : selectedBuyTemplateId != null && slot.BoundTemplateId == selectedBuyTemplateId && slot.gameObject.activeSelf);

        public void OpenItemActions(ItemSlotView slot)
        {
            if (NavigationRoot != transform || slot == null || string.IsNullOrEmpty(slot.BoundTemplateId)) return;
            OnSlotClicked(slot.SlotIndex);
            if (!confirmBtn.interactable) return;
            actionSource = slot.button;
            confirmBtn.gameObject.SetActive(false);
            choices.gameObject.SetActive(true);
            backLabel.text = "Quay lại [2]";
            oneLabel.text = "Xác nhận [1]";
            manyLabel.text = sellTab ? "Bán nhiều" : "Mua nhiều";
            oneButton.Select();
        }

        private void BeginQuantity()
        {
            string title = sellTab ? "Nhập số lượng bán" : "Nhập số lượng mua";
            if (!sellTab && Catalog.Get(selectedBuyTemplateId) is ItemDefinition item)
                title += $" · {item.buyPrice:N0} Vàng/món";
            if (!router) { onlineQuantity(title, ConfirmQuantity); return; }
            router.OpenEntryPrompt(title, "", true, "Đồng ý [Enter]",
                value => ConfirmQuantity(int.TryParse(value, out int amount) ? amount : 0));
        }

        public bool CancelItemActions()
        {
            if (choices == null || !choices.gameObject.activeSelf) return false;
            choices.gameObject.SetActive(false);
            confirmBtn.gameObject.SetActive(true);
            backLabel.text = BackLabel;
            if (actionSource != null && actionSource.IsActive()) actionSource.Select();
            actionSource = null;
            return true;
        }

        private void OnSlotClicked(int idx)
        {
            if (NavigationRoot != transform) return;
            if (!sellTab)
            {
                if (idx >= 0 && idx < currentBuyCatalog.Count)
                {
                    selectedBuyTemplateId = currentBuyCatalog[idx].id;
                }
            }
            else
            {
                var inst = Bag.GetSlot(idx);
                selectedSellInstanceId = inst != null ? inst.instanceId : 0;
            }
            Refresh();
        }

        private bool ConfirmQuantity(int qty)
        {
            if (!router)
            {
                if (!onlineTrade(sellTab, selectedBuyTemplateId, selectedSellInstanceId, qty)) return false;
                CancelItemActions();
                return true;
            }
            var econ = router.Economy;
            if (econ == null) return false;
            ActionResult res = !sellTab
                ? econ.TryBuy(currentNpc, selectedBuyTemplateId, qty)
                : econ.TrySell(currentNpc, selectedSellInstanceId, qty);
            router.ShowToast(res);
            if (res.ok) CancelItemActions();
            Refresh();
            return res.ok;
        }

        public void Refresh()
        {
            if (!built) return;
            if (router && (!router.Economy || !router.Combat)) return;
            int playerClass = router ? router.Combat.PlayerClass : onlineClass;
            int playerLevel = router ? router.Combat.PlayerLevel : onlineLevel;
            long gold = router ? router.Economy.Gold : onlineGold;

            string npcName = currentNpc == NpcId.BachLuyen ? "Bách Luyện"
                : currentNpc == NpcId.YenThao ? "Yên Thảo" : "Mộc An";
            titleText.text = $"Cửa Hàng · {npcName}";
            goldText.text = $"{gold:N0}";
            ArenaUiStyle.SetTabActive(buyTabBtn, Theme, !sellTab);
            ArenaUiStyle.SetTabActive(sellTabBtn, Theme, sellTab);

            if (!sellTab)
            {
                currentBuyCatalog = ShopRules.GetBuyCatalog(currentNpc, Catalog, playerClass);
                for (int i = 0; i < gridSlots.Count; i++)
                {
                    bool visible = i < currentBuyCatalog.Count;
                    gridSlots[i].gameObject.SetActive(visible);
                    if (!visible) continue;
                    var def = currentBuyCatalog[i];
                    bool canBuy = ShopRules.CanBuy(currentNpc, def, playerClass, out _);
                    gridSlots[i].BindCatalogEntry(Theme, def, def.id == selectedBuyTemplateId, !canBuy);
                }
                var selDef = Catalog.Get(selectedBuyTemplateId);
                if (selDef == null)
                {
                    detailsPanel.Clear("Chọn món hàng để xem thông số và mua.");
                    confirmBtn.interactable = false;
                }
                else
                {
                    ShopRules.CanBuy(currentNpc, selDef, playerClass, out string reason);
                    detailsPanel.ShowCatalogEntry(selDef, playerLevel, playerClass, reason);
                    confirmBtn.interactable = string.IsNullOrEmpty(reason);
                }
                confirmBtnLabel.text = "Mua [1]";
            }
            else
            {
                for (int i = 0; i < gridSlots.Count; i++)
                {
                    gridSlots[i].gameObject.SetActive(true);
                    var inst = Bag.GetSlot(i);
                    var def = inst != null ? Catalog.Get(inst.templateId) : null;
                    bool canSell = inst != null && ShopRules.CanSell(currentNpc, inst, def, false, out _);
                    gridSlots[i].BindInstance(Theme, inst, def, inst != null && inst.instanceId == selectedSellInstanceId, inst != null && !canSell);
                }
                var selInst = Bag.FindByInstanceId(selectedSellInstanceId);
                if (selInst == null)
                {
                    selectedSellInstanceId = 0;
                    detailsPanel.Clear("Chọn món trong hành trang để bán.");
                    confirmBtn.interactable = false;
                }
                else
                {
                    var def = Catalog.Get(selInst.templateId);
                    bool canSell = ShopRules.CanSell(currentNpc, selInst, def, false, out string reason);
                    detailsPanel.ShowInstance(selInst, def, playerLevel, playerClass, false, reason);
                    confirmBtn.interactable = canSell;
                }
                confirmBtnLabel.text = "Bán [1]";
            }
        }
    }
}
