using System.Linq;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Economy;
using TMPro;
using HuyenLo.Probes.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static HuyenLo.Probes.UI.ArenaUiStyle;
using Shortcut = HuyenLo.Probes.BambooProbeInput.Shortcut;

namespace HuyenLo.Probes.Network
{
    public sealed partial class FishNetRuntimeBridge
    {
        sealed partial class EconomyHud
        {
            readonly ArenaUiRouter.MenuCursor cursor = new();
            ArenaShopWindow merchant;
            RectTransform quantityPrompt;
            TMP_InputField amountField;
            System.Func<int, bool> submitAmount;
            uint tradeRequest;

            void OpenMerchant(int npc)
            {
                if (npc < 1 || npc > 3 || InArena) return;
                CloseWindow();
                shop = npc;
                overlay.gameObject.SetActive(true);
                overlay.SetAsLastSibling();
                dialogue = CreateRect("Shop", overlay);
                Stretch(dialogue);
                merchant = dialogue.gameObject.AddComponent<ArenaShopWindow>();
                merchant.BindOnline(Zone.theme, Zone.catalog, BackWindow, AskAmount, SubmitTrade);
                RefreshShop();
                merchant.Open((NpcId)shop);
                cursor.Handle(null, merchant.NavigationRoot, Zone.theme, merchant);
                bridge.hud.FitPanel((RectTransform)dialogue.Find("ShopFrame"));
            }

            InventoryContainer ReadBag(int location = 0)
            {
                var bag = new InventoryContainer(location == 0 ? ArenaEconomySession.BagCapacity : ArenaEconomySession.StorageCapacity,
                    () => throw new System.InvalidOperationException("Read-only inventory snapshot"));
                foreach (var item in Items)
                    if (item.location == location && !bag.TryRestoreSlot(item.slot, item.Instance()))
                        throw new System.InvalidOperationException("Invalid inventory snapshot");
                return bag;
            }

            void RefreshShop() => merchant.UpdateOnline(ReadBag(), state.gold, state.level, owner.playerClass);

            OnlineServices service;
            System.Action renderService;

            void OpenService(ArenaModalKind kind)
            {
                if (InArena || quantityPrompt || confirmationBox) return;
                CloseWindow();
                overlay.gameObject.SetActive(true);
                overlay.SetAsLastSibling();
                dialogue = CreateRect(kind.ToString(), overlay);
                Stretch(dialogue);
                service = new OnlineServices {
                    theme = Zone.theme, catalog = Zone.catalog, back = BackWindow,
                    openEnhance = () => OpenService(ArenaModalKind.Enhance),
                    openTransfer = () => OpenService(ArenaModalKind.Transfer),
                    rest = () => { if (CanSubmit()) Trade(EconomyOp.Rest); },
                    move = MoveStoredItem, enhance = EnhanceItem, transfer = TransferItem
                };
                RefreshService();
                var host = dialogue.gameObject;
                if (kind == ArenaModalKind.Storage)
                {
                    var storage = host.AddComponent<ArenaStorageWindow>();
                    storage.Online = service;
                    renderService = storage.Refresh;
                    storage.Open();
                }
                else if (kind == ArenaModalKind.Enhance)
                {
                    var forge = host.AddComponent<ArenaEnhanceWindow>();
                    forge.Online = service;
                    renderService = forge.Refresh;
                    forge.Open();
                }
                else
                {
                    var transfer = host.AddComponent<ArenaTransferWindow>();
                    transfer.Online = service;
                    renderService = transfer.Refresh;
                    transfer.Open();
                }
                bridge.hud.FitPanel((RectTransform)dialogue.Find(kind + "Frame"));
                cursor.Handle(null, dialogue, Zone.theme);
            }

            void RefreshService()
            {
                service.bag = ReadBag();
                service.storage = ReadBag(1);
                service.gold = state.gold;
                service.level = state.level;
                service.playerClass = owner.playerClass;
                renderService?.Invoke();
            }

            void MoveStoredItem(bool deposit, long id)
            {
                if (!CanSubmit()) return;
                var entry = Items.FirstOrDefault(i => i.id == id && i.location == (deposit ? 0 : 1));
                if (entry.id <= 0) return;
                bool Submit(int count)
                {
                    if (!CanSubmit()) return false;
                    if (count < 1 || !Items.Any(i => i.id == id && i.location == entry.location && i.quantity >= count))
                    { Toast("Số lượng không hợp lệ"); return false; }
                    Trade(deposit ? EconomyOp.Deposit : EconomyOp.Withdraw, id, count);
                    return true;
                }
                if (entry.quantity == 1) Submit(1);
                else AskAmount(deposit ? "Số lượng gửi vào kho" : "Số lượng lấy về túi", Submit);
            }

            void EnhanceItem(long id)
            {
                var item = service.bag.FindByInstanceId(id);
                if (item == null) return;
                var def = Zone.catalog.Get(item.templateId);
                if (!EnhancementRules.TryGetNextStepCost(def, item.enhanceLevel, out var cost, out var reason))
                { Toast(reason); return; }
                ConfirmAction($"Cường hóa {def.displayName} · {cost.successRatePct}%?\n{cost.goldCost:N0} vàng · {cost.stoneCost} đá",
                    () => Trade(EconomyOp.Enhance, id));
            }

            void TransferItem(long source, long target)
            {
                var from = service.bag.FindByInstanceId(source);
                var to = service.bag.FindByInstanceId(target);
                if (from == null || to == null) return;
                var src = Zone.catalog.Get(from.templateId);
                var dst = Zone.catalog.Get(to.templateId);
                if (!EnhancementRules.ValidateTransfer(from, src, to, dst, service.level, service.playerClass,
                    out int gold, out int stones, out int level, out var reason))
                { Toast(reason); return; }
                ConfirmAction($"Mất {src.displayName} để chuyển sang {dst.displayName} +{level}?\n{gold:N0} vàng · {stones} đá",
                    () => Trade(EconomyOp.Transfer, source, target: target));
            }

            ArenaInventoryWindow inventory;
            RectTransform confirmationBox;
            void OpenInventory(Shortcut next)
            {
                dialogue = CreateRect("Character", overlay);
                Stretch(dialogue);
                inventory = dialogue.gameObject.AddComponent<ArenaInventoryWindow>();
                RefreshInventory();
                inventory.Open(next == Shortcut.Attributes ? CharacterTab.Attributes :
                    next == Shortcut.Skills ? CharacterTab.Skills : CharacterTab.Gear);
                cursor.Handle(null, dialogue, Zone.theme, inventory: inventory);
            }

            void RefreshInventory()
            {
                inventory.BindOnline(new ArenaInventoryWindow.OnlineInventory {
                    theme = Zone.theme, visual = Zone.avatar, catalog = Zone.catalog, bag = ReadBag(),
                    gold = state.gold, profile = CurrentProfile(), points = quest.points,
                    attributes = new CharacterAttributes { str = quest.str, vit = quest.vit, intel = quest.intl, agi = quest.agi },
                    skill = bridge.combat.SelectedSkill, learned = bridge.combat.Status.skills,
                    back = CloseWindow, allocate = index => { if (CanSubmit()) ActQuest(QuestOp.Allocate, index); },
                    allocateMany = index => AskAmount($"Cộng điểm · Còn {quest.points} điểm", count =>
                    {
                        if (count < 1 || count > quest.points) { Toast($"Chỉ còn {quest.points} điểm"); return false; }
                        if (!CanSubmit()) return false;
                        ActQuest(QuestOp.AllocateMany, index, count);
                        return true;
                    }),
                    sort = () => { if (CanSubmit()) Trade(EconomyOp.Sort); },
                    choose = index => { bridge.combat.ChooseSkill(index); RefreshInventory(); },
                    use = UseSelected, split = SplitSelected, discard = ConfirmDiscard
                });
                inventory.Refresh();
            }

            bool CanSubmit()
            {
                if (!state.pending && !quest.pending && state.request >= requested) return true;
                Toast("Đang xử lý giao dịch…");
                return false;
            }

            void UseSelected(long id)
            {
                var entry = Items.FirstOrDefault(i => i.id == id);
                if (entry.id <= 0 || !CanSubmit()) return;
                var def = Zone.catalog.Get(entry.templateId);
                if (entry.location == 2) Trade(EconomyOp.Unequip, id);
                else if (def.IsEquipment) Trade(EconomyOp.Equip, id);
                else if (def.category == ItemCategory.SkillManual) ActQuest(QuestOp.Learn, item: id);
                else if (def.category is ItemCategory.HpPotion or ItemCategory.MpPotion or ItemCategory.Food) Use(def.category, id);
            }

            void SplitSelected(long id)
            {
                AskAmount("Tách vật phẩm", count =>
                {
                    if (!CanSubmit()) return false;
                    var item = Items.FirstOrDefault(i => i.id == id && i.location == 0);
                    if (count < 1 || count >= item.quantity) { Toast("Số lượng tách không hợp lệ."); return false; }
                    Trade(EconomyOp.Split, id, count);
                    return true;
                });
            }

            void ConfirmDiscard(long id)
            {
                var entry = Items.FirstOrDefault(i => i.id == id && i.location == 0);
                if (entry.id <= 0) return;
                ConfirmAction($"Hủy {Zone.catalog.Get(entry.templateId).displayName} ×{entry.quantity}?",
                    () => Trade(EconomyOp.Discard, id, entry.quantity));
            }

            void ConfirmAction(string title, System.Action apply)
            {
                if (confirmationBox || !CanSubmit()) return;
                long revision = state.revision;
                cursor.SaveFocus();
                confirmationBox = CreateRect("ConfirmDiscard", overlay);
                Stretch(confirmationBox);
                confirmationBox.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .55f);
                var box = Panel(confirmationBox, "Confirm", 426, 160);
                Label(box, title, 0, 33, 396, 56, 16, TextGold);
                Btn(box, "Quay lại [2]", -87, -40, 156, CancelDiscard);
                Btn(box, "Xác nhận", 87, -40, 156, () =>
                {
                    CancelDiscard();
                    if (revision != state.revision) { Toast("Hành trang đã thay đổi, hãy chọn lại"); return; }
                    if (CanSubmit()) apply();
                });
                cursor.Handle(null, confirmationBox, Zone.theme);
            }

            void CancelDiscard()
            {
                if (!confirmationBox) return;
                confirmationBox.gameObject.SetActive(false);
                Destroy(confirmationBox.gameObject);
                confirmationBox = null;
                cursor.RestoreFocus();
            }

            bool SubmitTrade(bool sell, string product, long item, int count)
            {
                if (!merchant || state.pending || state.request < tradeRequest) { Toast("Đang xử lý giao dịch…"); return false; }
                if (count <= 0) { Toast("Nhập số lượng lớn hơn 0."); return false; }
                Trade(sell ? EconomyOp.Sell : EconomyOp.Buy, sell ? item : 0, count,
                    product: sell ? null : product, npc: shop);
                tradeRequest = requested;
                return true;
            }

            void AskAmount(string title, System.Func<int, bool> submit)
            {
                if (quantityPrompt) return;
                cursor.SaveFocus();
                quantityPrompt = CreateRect("ShopQuantity", overlay);
                Stretch(quantityPrompt);
                quantityPrompt.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .55f);
                var box = Panel(quantityPrompt, "Entry", 426, 180);
                Label(box, title, 0, 58, 404, 32, 16, TextGold);
                amountField = CreateInputField("Amount", box, Zone.theme, "Số lượng", 330, 40, 16,
                    TMP_InputField.ContentType.IntegerNumber);
                amountField.characterLimit = 8;
                submitAmount = submit;
                Btn(box, "Đồng ý [Enter]", -88, -55, 160, SendAmount);
                Btn(box, "Quay lại [Esc]", 88, -55, 160, CancelAmount);
                amountField.Select();
                amountField.ActivateInputField();
            }

            void SendAmount()
            {
                if (!quantityPrompt) return;
                if (submitAmount(int.TryParse(amountField.text, out int n) ? n : 0)) CancelAmount();
                else amountField.ActivateInputField();
            }

            void CancelAmount()
            {
                if (!quantityPrompt) return;
                quantityPrompt.gameObject.SetActive(false);
                Destroy(quantityPrompt.gameObject);
                quantityPrompt = null;
                submitAmount = null;
                cursor.RestoreFocus();
            }

            void BackWindow()
            {
                if (quantityPrompt) CancelAmount();
                else if (confirmationBox) CancelDiscard();
                else if (!merchant || !merchant.CancelItemActions()) CloseWindow();
            }

            Shortcut window;
            bool journal => window == Shortcut.Quest;
            RectTransform mini, pickupRange;
            bool logout, showShortcuts;

            ArenaUtilityPopovers OpenUtilityPanel()
            {
                CloseWindow();
                ClearWorldPin();
                bridge.combat.EndManualAssist();
                bridge.hud.Focus(0);
                CloseChat();
                overlay.gameObject.SetActive(true);
                overlay.SetAsLastSibling();
                dialogue = CreateRect("Utility", overlay);
                Stretch(dialogue);
                return dialogue.gameObject.AddComponent<ArenaUtilityPopovers>();
            }

            void OpenMenu()
            {
                OpenUtilityPanel().OpenOnlineMenu(Zone.theme, CloseWindow, key =>
                {
                    CloseWindow();
                    OpenShortcut(key);
                });
                bridge.hud.FitPanel((RectTransform)dialogue.Find("UtilityFrame"));
            }

            internal void ToggleHuntMenu()
            {
                if (bridge.combat.Hunting) { bridge.combat.StopHunt(); return; }
                if (!bridge.combat.CanHunt) { Toast("Khu vực này không có quái thường để tự đánh."); return; }
                if (Open && window == Shortcut.Hunt) { CloseWindow(); return; }
                var panel = OpenUtilityPanel();
                window = Shortcut.Hunt;
                panel.OpenOnlineHunt(Zone.theme, bridge.combat.Definitions, bridge.preferences.priority,
                    bridge.preferences.showRange, value => bridge.preferences.priority = value,
                    value => bridge.preferences.showRange = value, id =>
                    {
                        bridge.combat.StartHunt(id);
                    }, () => ToggleWindow(Shortcut.Settings), CloseWindow);
                bridge.hud.FitPanel((RectTransform)dialogue.Find("UtilityFrame"));
            }

            void DrawPickupRange()
            {
                bool visible = bridge.preferences.showRange && bridge.combat.Hunting && !Open &&
                    !bridge.hud.Inspecting && !InArena;
                if (visible && !pickupRange)
                {
                    pickupRange = CreateRect("OnlinePickupRange", canvas);
                    Stretch(pickupRange);
                    pickupRange.SetAsFirstSibling();
                    pickupRange.gameObject.AddComponent<Canvas>();
                    pickupRange.gameObject.AddComponent<ArenaTravelChart>().BindPickupRange(
                        Zone.id, Zone.avatar.transform, bridge.view);
                }
                if (pickupRange && pickupRange.gameObject.activeSelf != visible)
                    pickupRange.gameObject.SetActive(visible);
            }

            void CreateNavigation()
            {
                if (bridge.sharedHud)
                {
                    var hud = bridge.sharedHud;
                    hud.BindOnline(Zone.theme, ArenaStartMenuWindow.ResolveZoneDisplayName(Zone.id), InArena,
                        bridge.combat.CanHunt, OpenShortcut,
                        ToggleDiagnostics, bridge.combat.CastSlot,
                        slot => Use(slot == 0 ? Economy.ItemCategory.HpPotion :
                            slot == 1 ? Economy.ItemCategory.MpPotion : Economy.ItemCategory.Food));
                    hud.gameObject.SetActive(true);
                    if (hud.MiniChart)
                    {
                        bridge.combat.BindMinimap(hud.MiniChart);
                        mini = hud.MiniFrame;
                        return;
                    }
                }
                var menu = Btn(canvas, "Menu", -51, -26, 86, () => ToggleWindow(Shortcut.Settings));
                var rect = (RectTransform)menu.transform;
                rect.anchorMin = rect.anchorMax = Vector2.one;
                mini = CreateRect("Minimap", canvas);
                mini.anchorMin = mini.anchorMax = Vector2.one;
                mini.anchoredPosition = new Vector2(-113, -102);
                mini.sizeDelta = new Vector2(206, 98);
                mini.gameObject.AddComponent<Image>().color = new Color(.05f, .07f, .11f, .76f);
                mini.gameObject.AddComponent<Button>().onClick.AddListener(() => ToggleWindow(Shortcut.Atlas));
                Label(mini, ArenaStartMenuWindow.ResolveZoneDisplayName(Zone.id) + " [M]", 0, 34, 204, 24, 14, TextGold);
                LocalMap(mini, 0, -11, 192, 65);
            }

            void OpenShortcut(Shortcut key)
            {
                if (modal || Editing || showDeath || Open || bridge.hud.Inspecting) return;
                if (key == Shortcut.Chat) OpenChat();
                else if (key == Shortcut.Hunt) ToggleHuntMenu();
                else if (key == Shortcut.None) OpenMenu();
                else ToggleWindow(key);
            }

            void LocalMap(Transform parent, float x, float y, float width, float height)
            {
                var map = CreateRect("LocalMap", parent);
                map.anchoredPosition = new Vector2(x, y);
                map.sizeDelta = new Vector2(width, height);
                bridge.combat.BindMinimap(map.gameObject.AddComponent<ArenaTravelChart>());
            }

            void CloseWindow()
            {
                cursor.Clear();
                CancelAmount();
                CancelDiscard();
                inventory = null;
                merchant = null;
                if (frame) frame.gameObject.SetActive(false);
                service = null;
                renderService = null;
                if (dialogue)
                {
                    dialogue.gameObject.SetActive(false);
                    Destroy(dialogue.gameObject);
                    dialogue = null;
                }
                window = Shortcut.None;
                logout = showShortcuts = false;
                overlay.gameObject.SetActive(false);
            }

            void ToggleWindow(Shortcut next)
            {
                if (modal || Editing || showDeath || bridge.hud.Inspecting) return;
                if (inventory && next is Shortcut.Gear or Shortcut.Skills or Shortcut.Attributes)
                {
                    var tab = next == Shortcut.Attributes ? CharacterTab.Attributes :
                        next == Shortcut.Skills ? CharacterTab.Skills : CharacterTab.Gear;
                    if (inventory.ActiveTab == tab) CloseWindow();
                    else { inventory.ShowTab(tab); window = next; }
                    return;
                }
                if (Open && next == window) { CloseWindow(); return; }
                if (Open) CloseWindow();
                ClearWorldPin();
                bridge.combat.EndManualAssist();
                CloseChat();
                window = next;
                journalEntry = null;
                logout = showShortcuts = false;
                bridge.hud.Focus(0);
                overlay.gameObject.SetActive(true);
                overlay.SetAsLastSibling();
                if (next is Shortcut.Gear or Shortcut.Skills or Shortcut.Attributes)
                {
                    OpenInventory(next);
                    return;
                }
                Render();
            }

            bool Navigate(Keyboard keys)
            {
                if (quantityPrompt)
                {
                    if (keys.escapeKey.wasPressedThisFrame) CancelAmount();
                    else if (keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame) SendAmount();
                    return true;
                }
                if (Open && keys.digit2Key.wasPressedThisFrame) { BackWindow(); return true; }
                if (keys.escapeKey.wasPressedThisFrame)
                {
                    if (Open) BackWindow();
                    else if (bridge.hud.Focused == 0) OpenMenu();
                    else return false;
                    return true;
                }
                if (confirmationBox) { cursor.Handle(keys, confirmationBox, Zone.theme); return true; }
                var key = BambooProbeInput.ReadShortcut(keys);
                if (keys.iKey.wasPressedThisFrame) key = Shortcut.Gear;
                if (key is Shortcut.None or Shortcut.Chat)
                {
                    if (!Open) return false;
                    cursor.Handle(keys, merchant ? merchant.NavigationRoot : dialogue ? dialogue : overlay, Zone.theme, merchant, inventory);
                    if (inventory) window = inventory.ActiveTab == CharacterTab.Gear ? Shortcut.Gear :
                        inventory.ActiveTab == CharacterTab.Attributes ? Shortcut.Attributes : Shortcut.Skills;
                    return true;
                }
                if (key == Shortcut.Hunt) { ToggleHuntMenu(); return true; }
                ToggleWindow(key);
                return true;
            }

            static readonly int[] Thresholds = { 0, 20, 30, 40, 50, 60, 80 };
            static readonly int[] Scales = { 90, 100, 115 };
            static readonly int[] Volumes = { 0, 40, 70, 100 };

            void OptionRow(string title, float y, int[] choices, int value, System.Action<int> apply)
            {
                Label(frame, title, -242, y, 182, 36, 16, TextGold).alignment = TMPro.TextAlignmentOptions.Left;
                var buttons = new Button[choices.Length];
                float width = 486f / buttons.Length;
                void Select(int selected)
                {
                    for (int n = 0; n < choices.Length; n++)
                        SetTabActive(buttons[n], Zone.theme, choices[n] == selected);
                }
                for (int i = 0; i < choices.Length; i++)
                {
                    int choice = choices[i];
                    var b = CreateTabButton(title + choice, frame, Zone.theme, choice == 0 ? "Tắt" : choice + "%",
                        width - 4, 33, 15, () => { apply(choice); Select(choice); });
                    ((RectTransform)b.transform).anchoredPosition = new Vector2(-146 + width * (i + .5f), y);
                    buttons[i] = b;
                }
                Select(value);
            }

            void ToggleOption(string title, float x, float y, bool enabled, System.Action<bool> apply)
            {
                var b = CreateTabButton(title, frame, Zone.theme, title, 327, 34, 15);
                ((RectTransform)b.transform).anchoredPosition = new Vector2(x, y);
                var caption = b.GetComponentInChildren<TMPro.TMP_Text>();
                void Refresh()
                {
                    caption.text = title + (enabled ? "  ·  Bật" : "  ·  Tắt");
                    SetTabActive(b, Zone.theme, enabled);
                }
                b.onClick.AddListener(() => { enabled = !enabled; apply(enabled); Refresh(); });
                Refresh();
            }

            void RenderSettings()
            {
                var options = bridge.preferences;
                Btn(frame, showShortcuts ? "Cài đặt" : "Phím tắt", -270, 189, 148, () =>
                {
                    showShortcuts = !showShortcuts;
                    logout = false;
                    Render();
                });
                if (showShortcuts)
                {
                    Label(frame, "A/D hoặc trái/phải  Đi     W/Space hoặc lên  Nhảy     S hoặc xuống  Lặn\n" +
                        "F/B  Túi     C  Thuộc tính     K  Kỹ năng     Q  Nhiệm vụ     J  Hành trình\n" +
                        "M  Bản đồ     G  Tự săn     T  Tự đánh     H  Chat     V  Tỷ thí\n" +
                        "E / Enter  Tương tác     Tab / Shift+Tab  Đổi mục tiêu     6 / 7 / R  Dùng đồ\n" +
                        "O  Tùy chọn     F11  Toàn màn hình     F12  Chẩn đoán và báo lỗi", 0, 82, 708, 138, 16, Color.white);
                    return;
                }
                ToggleOption("Mũi tên cổng", -170, 152, !options.hideExits, on => options.hideExits = !on);
                ToggleOption("Thông tin khu vực", 170, 152, options.showCounts, on => options.showCounts = on);
                OptionRow("HP dưới", 114, Thresholds, options.hpPercent, n => options.hpPercent = n);
                OptionRow("MP dưới", 76, Thresholds, options.mpPercent, n => options.mpPercent = n);
                ToggleOption("Ăn khi hết hiệu lực", -170, 38, options.autoFood, on => options.autoFood = on);
                ToggleOption("Vòng nhặt đồ khi tự săn", 170, 38, options.showRange, on => options.showRange = on);
                OptionRow("Tỷ lệ giao diện", 0, Scales, options.scale, n =>
                {
                    options.scale = n;
                    bridge.hud.SetScale(n);
                    bridge.hud.FitPanel(frame);
                });
                OptionRow("Âm lượng", -38, Volumes, Mathf.RoundToInt(AudioListener.volume * 100),
                    n => AudioListener.volume = n / 100f);
                ToggleOption("Bản đồ nhỏ", -170, -76, !options.hideMap, on =>
                {
                    options.hideMap = !on;
                    mini.gameObject.SetActive(on);
                });
                ToggleOption("Mũi tên nhiệm vụ", 170, -76, !options.hideGuide, on => options.hideGuide = !on);
                DesktopDisplayOptions.Create(frame, Zone.theme, false).anchoredPosition = Vector2.down * 116;
                Label(frame, logout ? "Rời trận đang đấu có thể bị xử thua." : "Màn hình giữ nguyên khi đăng xuất.",
                    -110, -164, 460, 38, 15, Color.white);
                Btn(frame, logout ? "Xác nhận đăng xuất" : "Đăng xuất", 226, -164, 224, () => {
                    if (logout)
                    {
                        Online.OnlineRuntimeRegistry.ActiveSession.Clear();
                        bridge.Disconnect();
                    }
                    else { logout = true; Render(); }
                });
            }

            internal JourneySession journey;

            void RenderJourney()
            {
                var status = bridge.combat.Status;
                int done = 0;
                foreach (var def in QuestCatalog.All)
                    if (quest.StateOf(def) == QuestState.Completed) done++;
                Label(frame, $"{status.journey} điểm Hành Trình   ·   Đã xong {done}/{QuestCatalog.All.Length} nhiệm vụ",
                    0, 144, 675, 32, 20, TextGold);

                Chapter("I   ·   Dấu Nứt Vân Khê", "Q7", 7, 108);
                Chapter("II   ·   Theo Dấu Huyền Lộ", "Q11", 17, 79);
                Chapter("III   ·   Cổ Ấn Thức Tỉnh", "Q12", 20, 50);

                bool finished = quest.StateOf(QuestCatalog.Get("Q12")) == QuestState.Completed;
                string objective = finished ? "CHÍNH TUYẾN ĐÃ HOÀN THÀNH" : $"{quest.questId}   {quest.objective}";
                Label(frame, objective, 0, 6, 668, 52, 17, finished ? TextGold : Color.white);
                Label(frame, $"Phiên này   ·   +{journey.points:N0} điểm", 0, -43, 660, 30, 18, TextGold);
                Entry("Quái thường", journey.normal, 5, -222, -77);
                Entry("Linh Biến", journey.linh, 100, 0, -77);
                Entry("Boss", journey.bosses, 500, 222, -77);
                Entry("Nhiệm vụ", journey.quests, QuestCatalog.QuestJourneyPoints, -222, -108);
                Entry("Cuối chương", journey.chapters, QuestCatalog.ChapterJourneyPoints, 0, -108);
                Entry("Thắng tỷ thí", journey.wins, 200, 222, -108);

                void Entry(string name, int count, int points, int x, int y)
                {
                    Label(frame, $"{name}  {count}  (+{points})", x, y, 220, 29, 16, count > 0 ? TextGreen : TextLight);
                }

                void Chapter(string name, string id, int level, int y)
                {
                    bool cleared = quest.StateOf(QuestCatalog.Get(id)) == QuestState.Completed;
                    bool skipped = id == "Q11" && quest.SkippedSealQuest;
                    string progress = skipped ? "Bỏ qua trên hồ sơ cũ" : !cleared ? $"Trả {id} và đạt cấp {level}" :
                        status.level < level ? $"Cần đạt cấp {level}" : "Hoàn thành";
                    Label(frame, name, -151, y, 354, 32, 17, Color.white);
                    Label(frame, progress, 170, y, 300, 32, 16, cleared && status.level >= level ? TextGreen : TextMuted);
                }
            }

            void RenderWindow()
            {
                string title = window switch {
                    Shortcut.Atlas => "Bản đồ", Shortcut.Journey => "Hành trình",
                    _ => "Tùy chọn"
                };
                Label(frame, title, 0, 189, 500, 36, 22, TextGold);
                Btn(frame, "Đóng", 310, 189, 84, CloseWindow);
                if (window == Shortcut.Atlas)
                {
                    var atlas = CreateRect("Atlas", frame);
                    atlas.sizeDelta = new Vector2(692, 227);
                    atlas.anchoredPosition = Vector2.up * 50;
                    if (Zone.theme.worldMapSprite)
                    {
                        var image = atlas.gameObject.AddComponent<Image>();
                        image.sprite = Zone.theme.worldMapSprite;
                        image.raycastTarget = false;
                    }
                    var layer = CreateRect("Regions", atlas);
                    Stretch(layer);
                    layer.gameObject.AddComponent<ArenaTravelChart>().BindWorld(Zone.theme, Zone.id);
                    LocalMap(frame, 0, -121, 678, 102);
                    Label(frame, "Vàng · Bạn     Xanh lá · NPC     Xanh lam · Cổng     Đỏ · Quái", 0, -190, 710, 24, 15, TextGold);
                    return;
                }
                if (window == Shortcut.Journey)
                {
                    RenderJourney();
                }
                else
                {
                    RenderSettings();
                    if (!showShortcuts) return;
                }
                Btn(frame, "Hành trang", -243, -164, 150, () => ToggleWindow(Shortcut.Gear));
                Btn(frame, "Thuộc tính", -81, -164, 150, () => ToggleWindow(Shortcut.Attributes));
                Btn(frame, "Kỹ năng", 81, -164, 150, () => ToggleWindow(Shortcut.Skills));
                Btn(frame, "Hành trình", 243, -164, 150, () => ToggleWindow(Shortcut.Journey));
            }
        }
    }
}
