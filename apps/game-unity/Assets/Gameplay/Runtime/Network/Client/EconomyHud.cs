using System;
using System.Collections.Generic;
using System.Linq;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static HuyenLo.Probes.UI.ArenaUiStyle;
using static HuyenLo.Probes.Economy.EquipmentStatEvaluator;

namespace HuyenLo.Probes.Network
{
    internal static class InventorySelection
    {
        // A position is meaningful only at click time. A refresh can move an item
        // to a different page or replace it with another copy of the same gear.
        internal static int Find(InventoryEntry[] rows, InventoryEntry key, bool merged)
        {
            int survivor = -1;
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                if (row.templateId != key.templateId || row.location != key.location) continue;
                if (row.id == key.id) return i;
                if (!merged || row.rarity != key.rarity || row.binding != key.binding ||
                    row.enhancement != key.enhancement) continue;
                // If several compatible stacks remain the snapshot is ambiguous.
                survivor = survivor == -1 ? i : -2;
            }
            return survivor >= 0 ? survivor : -1;
        }
    }

    public sealed partial class FishNetRuntimeBridge
    {
        sealed partial class EconomyHud
        {
            const int Columns = 6, PageSize = Columns * 6;
            readonly ItemSlotView[] cells = new ItemSlotView[PageSize];
            readonly Button[] bagTabs = new Button[4];
            RectTransform bagPanel, details;
            PlayerProfileCardView profileCard;
            Button previous, next, sort, rest;
            TMP_Text bagTitle, paging;
            static readonly string[] Tabs = { "Túi", "Kho", "Trang bị", "Cửa hàng" };
            static readonly string[] Shops = { "", "Yên Thảo", "Bách Luyện", "Mộc An" };
            readonly RectTransform canvas, overlay;
            readonly TMP_Text toast;
            readonly TMP_Text[] quick = new TMP_Text[3];
            sealed class DropView
            {
                internal GroundItem item;
                internal RectTransform root;
                internal Image border;
                internal TMP_Text countdown;
                internal float born;
                internal bool huntAttempted;
                internal Vector2 iconPoint;
                internal string caption;
            }
            readonly Dictionary<string, DropView> drops = new();
            OnlinePickupFocus pickupFocus;
            TMP_Text pickupHint;
            readonly List<(RectTransform rect, Vector2 from, uint picker, float start)> flights = new();
            long lastUtc;
            readonly List<(int npc, Vector2 point, RectTransform root)> shops = new();
            RectTransform frame;
            float hideAt;
            int tab, page, quantity = 1, shop, lastSecond = -1;
            int? selectIndex;
            InventoryEntry? inspected;
            uint sortRequest;
            long source;
            string confirmation;
            internal int ClassId => owner.playerClass;
            internal bool Open => overlay.gameObject.activeSelf;

            internal EconomyHud(FishNetRuntimeBridge bridge, PublicPlayer owner)
            {
                this.bridge = bridge;
                this.owner = owner;
                canvas = bridge.hud.canvas;
                Button At(string caption, float x, Action click)
                {
                    var b = Btn(canvas, caption, x, -90, 84, click);
                    var r = (RectTransform)b.transform;
                    r.anchorMin = r.anchorMax = Vector2.up;
                    return b;
                }
                CreateNavigation();
                mini.gameObject.SetActive(!bridge.preferences.hideMap);
                if (!bridge.sharedHud)
                {
                    At("Túi [B]", 55, () => ToggleWindow(BambooProbeInput.Shortcut.Gear));
                    quick[0] = At("HP [6]", 143, () => Use(ItemCategory.HpPotion)).GetComponentInChildren<TMP_Text>();
                    quick[1] = At("MP [7]", 231, () => Use(ItemCategory.MpPotion)).GetComponentInChildren<TMP_Text>();
                    quick[2] = At("Ăn [8]", 319, () => Use(ItemCategory.Food)).GetComponentInChildren<TMP_Text>();
                }
                CreateQuestControls();
                CreateSocial();
                CreateVillagers();
                overlay = CreateRect("Inventory", canvas);
                Stretch(overlay);
                overlay.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .5f);
                overlay.gameObject.SetActive(false);
                toast = Label(canvas, "", 0, 92, 620, 80, 16, TextGold);
                toast.rectTransform.anchorMin = toast.rectTransform.anchorMax = new Vector2(.5f, 0);
            }

            Button Btn(Transform parent, string text, float x, float y, float width, Action click)
            {
                var b = CreateButton(text, parent, Zone.theme, text, width, 34, 15, click);
                ((RectTransform)b.transform).anchoredPosition = new Vector2(x, y);
                return b;
            }

            TMP_Text Label(Transform parent, string text, float x, float y, int w, int h, int size, Color color)
            {
                var label = CreateText("Label", parent, Zone.theme, text, size, color, TextAlignmentOptions.Center,
                    bold: true, outlined: true);
                label.raycastTarget = false;
                label.rectTransform.anchoredPosition = new Vector2(x, y);
                label.rectTransform.sizeDelta = new Vector2(w, h);
                return label;
            }

            void Toast(string message)
            {
                toast.text = message;
                toast.transform.SetAsLastSibling();
                hideAt = Time.unscaledTime + (message.Length > 55 ? 6f : 2.5f);
            }

            void PlaceToast(bool inBag)
            {
                var rect = toast.rectTransform;
                var parent = inBag ? bagPanel : canvas;
                if (rect.parent == parent) return;
                // Follow FitPanel at every UI scale. Leave the forge cost on the right.
                rect.SetParent(parent, false);
                rect.anchorMin = rect.anchorMax = inBag ? new Vector2(.5f, .5f) : new Vector2(.5f, 0);
                rect.anchoredPosition = inBag ? new Vector2(-183, -204) : new Vector2(0, 92);
                rect.sizeDelta = inBag ? new Vector2(516, 36) : new Vector2(620, 80);
                toast.fontSize = inBag ? 14 : 16;
            }

            int Nearby()
            {
                foreach (var s in shops)
                    if (s.npc is >= 1 and <= 3 && (bridge.prediction.Position - s.point).sqrMagnitude <= 4) return s.npc;
                return 0;
            }

            void ToggleBag()
            {
                if (Open) { CloseWindow(); return; }
                ToggleWindow(BambooProbeInput.Shortcut.Gear);
                if (Open && shop > 0) SelectTab(3);
            }

            void SelectTab(int value)
            {
                if (value == 3) { OpenMerchant(shop); return; }
                tab = value;
                page = 0;
                selectIndex = 0;
                sortRequest = 0;
                source = 0;
                ResetSelection();
            }

            void ResetSelection()
            {
                quantity = 1;
                confirmation = null;
                Render();
            }

            void Render()
            {
                if (inventory) { RefreshInventory(); return; }
                if (dialogue) return;
                if (bagPanel) bagPanel.gameObject.SetActive(window == BambooProbeInput.Shortcut.Gear);
                if (frame)
                {
                    frame.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(frame.gameObject);
                }
                if (window == BambooProbeInput.Shortcut.Gear) { RenderBag(); return; }
                frame = CreateSlicedImage("Window", overlay, Zone.theme.panel).rectTransform;
                frame.sizeDelta = new Vector2(760, 454);
                bridge.hud.FitPanel(frame);
                if (journal) { RenderJournal(); return; }
                RenderWindow();
            }

            void BuildBag()
            {
                bagPanel = CreateSlicedImage("Bag", overlay, Zone.theme.panel).rectTransform;
                bagPanel.sizeDelta = new Vector2(920, 458);
                var host = CreateRect("Character", bagPanel);
                host.sizeDelta = new Vector2(284, 422);
                host.anchoredPosition = new Vector2(-324, 0);
                host.localScale = Vector3.one * .84f;
                profileCard = PlayerProfileCardView.Build(host, Zone.theme, slot =>
                {
                    var equipped = Items.Where(i => i.location == 2).OrderBy(i => i.slot).ToArray();
                    int index = Array.FindIndex(equipped, i => i.slot == (int)slot);
                    if (index < 0) return;
                    tab = 2;
                    selectIndex = index;
                    page = 0;
                    source = 0;
                    ResetSelection();
                });
                bagTitle = Label(bagPanel, "", 75, 193, 544, 34, 19, TextGold);
                Btn(bagPanel, "Đóng", 392, 191, 84, ToggleBag);
                for (int i = 0; i < Tabs.Length; i++)
                {
                    int t = i;
                    bagTabs[i] = Btn(bagPanel, Tabs[i], -136 + 124 * i, 147, 118, () => SelectTab(t));
                }
                rest = Btn(bagPanel, "Nghỉ ngơi", 370, 147, 128, () => Trade(EconomyOp.Rest));
                sort = Btn(bagPanel, "Xếp túi", 370, 147, 128, () => {
                    confirmation = null;
                    Trade(EconomyOp.Sort);
                    sortRequest = requested;
                });
                for (int i = 0; i < cells.Length; i++)
                {
                    int slot = i;
                    var cell = cells[i] = ItemSlotView.Create("Cell" + i, bagPanel, Zone.theme, 42, 34);
                    ((RectTransform)cell.transform).anchoredPosition = new Vector2(-172 + 44 * (i % Columns), 96 - 44 * (i / Columns));
                    cell.button.onClick.AddListener(() => { selectIndex = page * PageSize + slot; ResetSelection(); });
                }
                previous = Btn(bagPanel, "<", -163, -166, 60, () => { selectIndex = (page - 1) * PageSize; ResetSelection(); });
                next = Btn(bagPanel, ">", 39, -166, 60, () => { selectIndex = (page + 1) * PageSize; ResetSelection(); });
                paging = Label(bagPanel, "", -62, -166, 140, 38, 14, TextLight);
            }

            PlayerProfileSnapshot CurrentProfile()
            {
                var status = bridge.combat.Status;
                var inspect = new InspectResult {
                    player = owner, chosenLevel = quest.chosenLevel, str = quest.str, vit = quest.vit, intel = quest.intl,
                    agi = quest.agi, mp = status.mp, equipped = Items.Where(i => i.location == 2)
                        .Select(i => new VisibleEquipment { slot = i.slot, templateId = i.templateId,
                            enhancement = i.enhancement, rarity = i.rarity }).ToArray()
                };
                inspect.player.hp = status.hp;
                var profile = PlayerProfile.Read(inspect, Zone.catalog);
                var gear = Items.Where(i => i.location == 2).ToArray();
                profile.getEquipped = slot =>
                {
                    foreach (var entry in gear)
                        if (entry.slot == (int)slot) return entry.Instance();
                    return null;
                };
                return profile;
            }

            void RenderBag()
            {
                if (!bagPanel) BuildBag();
                bagPanel.gameObject.SetActive(true);
                // Keep all six inventory columns on screen at the largest scale.
                bridge.hud.FitPanel(bagPanel);
                bagPanel.SetAsLastSibling();
                bagTitle.text = (shop == 0 ? "Hành trang" : Shops[shop]) + "     ·     " + state.gold + " Vàng" +
                    (state.pending ? "    Đang lưu…" : "");
                for (int i = 0; i < bagTabs.Length; i++)
                    bagTabs[i].interactable = i != tab && (i != 3 || shop != 0);
                rest.gameObject.SetActive(tab == 1 && shop == (int)NpcId.MocAn);
                rest.interactable = !state.pending;
                sort.gameObject.SetActive(tab == 0);
                sort.interactable = !state.pending;
                var rows = Items.Where(i => i.location == tab).OrderBy(i => i.slot).ToArray();
                int pages = Math.Max(1, (rows.Length + PageSize - 1) / PageSize);
                bool sorted = sortRequest != 0 && state.request == sortRequest && !state.pending;
                if (sorted || state.request > sortRequest) sortRequest = 0;
                int selected = selectIndex ?? -1;
                if (!selectIndex.HasValue && inspected is InventoryEntry key)
                    selected = InventorySelection.Find(rows, key,
                        sorted && tab == 0 && Zone.catalog.Get(key.templateId)?.stackable == true);
                selectIndex = null;
                if (selected >= rows.Length) selected = -1;
                inspected = selected >= 0 ? rows[selected] : null;
                if (selected < 0 || sorted) { quantity = 1; confirmation = null; }
                if (source != 0 && !rows.Any(i => i.id == source)) { source = 0; confirmation = null; }
                page = selected >= 0 ? selected / PageSize : Mathf.Clamp(page, 0, pages - 1);
                int start = page * PageSize;
                for (int n = 0; n < cells.Length; n++)
                {
                    var cell = cells[n];
                    int index = start + n;
                    cell.button.interactable = index < rows.Length;
                    if (index >= rows.Length) { cell.BindEmpty(); continue; }
                    var entry = rows[index];
                    var def = Zone.catalog.Get(entry.templateId);
                    cell.BindInstance(Zone.theme, entry.Instance(), def, index == selected);
                }
                previous.interactable = page > 0;
                next.interactable = page + 1 < pages;
                paging.text = $"{page+1} / {pages}    ·    {rows.Length} ô";
                profileCard.Bind(CurrentProfile(), Zone.theme, Zone.catalog, Zone.avatar,
                    tab == 2 && selected >= 0 ? (EquipmentSlot)rows[selected].slot : null, Time.unscaledTime);
                if (details)
                {
                    details.gameObject.SetActive(false);
                    Destroy(details.gameObject);
                }
                details = CreateRect("Details", bagPanel);
                details.anchoredPosition = new Vector2(94, 0);
                if (selected >= 0) Detail(details, rows[selected]);
                else Label(details, rows.Length == 0 ? "Chưa có vật phẩm" : "Chọn một ô để xem chi tiết", 167, 0, 330, 40, 18, TextMuted);
            }

            void Detail(RectTransform frame, InventoryEntry item)
            {
                var d = Zone.catalog.Get(item.templateId);
                if (d == null) return;
                var rarity = (ItemRarity)item.rarity;
                Label(frame, d.displayName + (d.IsEquipment ? $" +{item.enhancement}" : ""), 167, 102, 350, 34, 18, TextGold);
                if (d.IsEquipment)
                {
                    var worn = Items.FirstOrDefault(i => i.location == 2 && i.slot == (int)d.equipSlot);
                    EvaluatedItemStats? old = worn.id != 0 && worn.id != item.id
                        ? EvaluateItem(Zone.catalog.Get(worn.templateId), (ItemRarity)worn.rarity, worn.enhancement) : null;
                    var body = CreateTextScroller("Stats", frame, Zone.theme, TextLight, out var scroll);
                    var rect = (RectTransform)scroll.transform;
                    rect.anchoredPosition = new Vector2(167, 25);
                    rect.sizeDelta = new Vector2(350, 116);
                    body.alignment = TextAlignmentOptions.Top;
                    body.text = ItemDetailsPanel.CompactEquipment(d, rarity, item.enhancement, old,
                        tab == 2, owner.level, owner.playerClass);
                }
                else Label(frame, d.description, 167, 46, 344, 85, 13, TextLight);
                int max = item.quantity;
                quantity = Mathf.Clamp(quantity, 1, max);
                if (max > 1)
                {
                    Btn(frame, "−", 65, -12, 69, () => { quantity--; confirmation = null; Render(); });
                    Label(frame, quantity.ToString(), 167, -12, 120, 34, 16, TextGold);
                    Btn(frame, "+", 269, -12, 69, () => { quantity++; confirmation = null; Render(); });
                }
                void Act(string label, EconomyOp op, int cell, bool confirm = false, long target = 0)
                {
                    string key = $"{state.revision}/{op}/{item.id}/{target}/{source}/{quantity}";
                    long revision = state.revision;
                    Btn(frame, confirm && confirmation == key ? "Xác nhận" : label,
                        81 + 173 * (cell % 2), -60 - 42 * (cell / 2), 166, () => {
                            if (frame != details || !Open || state.pending || revision != state.revision) return;
                            if (confirm && confirmation != key) { confirmation = key; Render(); return; }
                            confirmation = null;
                            Trade(op, target == 0 ? item.id : source, quantity, target, d.id, shop);
                            source = 0;
                        }).interactable = !state.pending;
                }
                if (tab == 2) { Act("Tháo", EconomyOp.Unequip, 0); return; }
                if (tab == 1) { Act("Rút kho", EconomyOp.Withdraw, 0); return; }
                if (d.category == ItemCategory.SkillManual)
                    Btn(frame, "Học bí kíp", 81, -60, 166, () => ActQuest(QuestOp.Learn, item: item.id));
                if (d.IsEquipment) Act("Trang bị", EconomyOp.Equip, 0);
                else if (d.category is ItemCategory.HpPotion or ItemCategory.MpPotion or ItemCategory.Food)
                    Btn(frame, "Dùng 1", 81, -60, 166, () => Use(d.category, item.id));
                if (item.quantity > 1) Act("Tách ô", EconomyOp.Split, 1);
                if (item.binding == 0 && d.category is not (ItemCategory.SkillManual or ItemCategory.QuestItem))
                    Act("Hủy cả ô", EconomyOp.Discard, 2, true);
                if (shop == 2 && item.templateId == "mat_nam_suong" && item.binding == 2 && quest.group == 4)
                    Act("Bán mẫu · 2 V", EconomyOp.Sell, 3, true);
                if (shop != 0 && ShopRules.CanSell((NpcId)shop, item.Instance(), d, false, out _))
                    Act($"Bán · {(long)ComputeSellPrice(d, rarity) * quantity} V", EconomyOp.Sell, 3, true);
                if (shop == (int)NpcId.MocAn) Act("Gửi kho", EconomyOp.Deposit, 4);
                if (shop != (int)NpcId.BachLuyen || !d.IsEquipment) return;
                string hint = "";
                if (EnhancementRules.TryGetNextStepCost(d, item.enhancement, out var step, out _))
                {
                    Act($"Cường hóa {step.successRatePct}%", EconomyOp.Enhance, 4, true);
                    hint = $"{step.goldCost} Vàng · {step.stoneCost} đá";
                }
                if (source == 0 || source == item.id)
                    Btn(frame, source == 0 ? "Chọn nguồn" : "Hủy chọn", 254, -144, 166,
                        () => { source = source == 0 ? item.id : 0; ResetSelection(); });
                if (source == item.id) hint = "Chọn trang bị đích trong túi";
                else if (source != 0)
                {
                    var src = Items.FirstOrDefault(i => i.id == source);
                    if (EnhancementRules.ValidateTransfer(src.Instance(), Zone.catalog.Get(src.templateId),
                        item.Instance(), d, owner.level, owner.playerClass, out int gold, out int stones, out int level, out hint))
                    {
                        Act($"Chuyển +{level}", EconomyOp.Transfer, 5, true, item.id);
                        hint = $"Mất món nguồn · {gold} Vàng · {stones} đá";
                    }
                }
                Label(frame, hint, 167, -185, 350, 40, 14, TextGold);
            }

            // Reserve a stable visual position once. Spread a pile along the
            // floor first to keep the character's face and name unobstructed.
            // Walking, E and Dedicated validation always use item.position.
            Vector2 FreeIconPoint(Vector2 feet)
            {
                // 28 px icons at 115% have at least 41 canvas units per metre.
                const float spacing = .8f;
                for (int row = 0; row <= drops.Count; row++)
                for (int column = 0; column < 3; column++)
                {
                    var point = feet + new Vector2(column == 2 ? -1 : column, row) * spacing;
                    bool free = true;
                    foreach (var other in drops.Values)
                    {
                        var delta = point - other.iconPoint;
                        if (Mathf.Abs(delta.x) >= .73f || Mathf.Abs(delta.y) >= .73f) continue;
                        free = false;
                        break;
                    }
                    if (free) return point;
                }
                return feet;
            }

            internal void Drop(GroundItem item)
            {
#if HUYENLO_SMOKE
                Debug.Log($"DROP id={item.id} template={item.templateId} removed={item.removed} unlock={item.unlock} expires={item.expires} pos={item.position} owned={item.owned}");
#endif
                if (drops.Remove(item.id, out var old))
                {
                    if (worldPin == old.root) ClearWorldPin();
                    if (approachTarget == old.root) ClearApproach();
                    if (item.picker == 0) UnityEngine.Object.Destroy(old.root.gameObject);
                    else
                    {
                        if (item.removed && item.picker == owner.spawn) bridge.cues.PlayPickupLoot();
                        old.root.GetComponent<Button>().interactable = false;
                        flights.Add((old.root, old.root.anchoredPosition, item.picker, Time.unscaledTime));
                    }
                }
                if (item.removed) { ResolveGuide(); return; }
                var def = Zone.catalog.Get(item.templateId);
                var bg = CreateSlicedImage("GroundItem", canvas, Zone.theme.slotItem);
                var root = bg.rectTransform;
                root.SetAsFirstSibling();
                root.sizeDelta = new Vector2(28, 28);
                var icon = CreateSlicedImage("Icon", root, def?.icon ? def.icon : Zone.theme.utilBag);
                icon.raycastTarget = false;
                icon.preserveAspect = true;
                icon.rectTransform.sizeDelta = new Vector2(23, 23);
                var border = CreateSlicedImage("Rarity", root, Zone.theme.RarityFrame(item.rarity));
                border.raycastTarget = false;
                Stretch(border.rectTransform);
                var button = bg.gameObject.AddComponent<Button>();
                button.targetGraphic = bg;
                button.onClick.AddListener(() => {
                    if (!drops.TryGetValue(item.id, out var drop) || drop.root != root) return;
                    long remaining = item.unlock - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    if (remaining > 0) { Toast($"Vật phẩm được bảo vệ còn {remaining}s"); return; }
                    Approach(item.position, root, () => Pickup(item.id), Gameplay.Domain.GroundLootContainer.DefaultPickupRange);
                });
                string name = def?.displayName ?? item.templateId;
                drops[item.id] = new DropView {
                    item = item, root = root, born = Time.unscaledTime, border = border, iconPoint = FreeIconPoint(item.position),
                    caption = "[E] Nhặt " + name + (item.quantity > 1 ? $" ×{item.quantity}" : ""),
                    countdown = item.unlock > 0 ? Label(root, "", 0, 0, 65, 22, 12, Color.white) : null
                };
                ResolveGuide();
                lastUtc = 0;
            }

            void Position(RectTransform r, Vector2 point, float y)
            {
                Vector2 screen = bridge.view.WorldToScreenPoint(point);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screen, null, out var local);
                r.anchoredPosition = local + Vector2.up * y;
            }

            void RefreshQuickItems(int elapsed)
            {
                void Present(int slot, ItemCategory category, string fallback, float remaining)
                {
                    int total = 0;
                    var chosen = Zone.catalog.Get(fallback);
                    foreach (var item in Items)
                    {
                        if (item.location != 0) continue;
                        var def = Zone.catalog.Get(item.templateId);
                        if (def == null || def.category != category) continue;
                        total += item.quantity;
                        if (chosen == null || def.requiredLevel > chosen.requiredLevel) chosen = def;
                    }
                    bridge.sharedHud.PresentQuick(slot, total, chosen?.icon, Mathf.Max(0, remaining - elapsed));
                }
                Present(0, ItemCategory.HpPotion, "pot_hp_1", state.hpCooldown);
                Present(1, ItemCategory.MpPotion, "pot_mp_1", state.mpCooldown);
                Present(2, ItemCategory.Food, "food_1_mach_huong_binh", state.foodRemaining);
                bridge.sharedHud.PresentFood(Zone.catalog, state.food, state.foodRemaining - elapsed);
            }

            internal void Draw()
            {
                float now = Time.unscaledTime;
                // The offline view includes nested canvases. Hide the entire HUD
                // while a modal owns focus so its buttons cannot cover or eat clicks.
                if (bridge.sharedHud)
                {
                    var root = bridge.sharedHud.gameObject;
                    bool visible = !Open && !Editing && !modal && !showDeath && !bridge.hud.Inspecting;
                    if (root.activeSelf != visible) root.SetActive(visible);
                }
                bool inBag = Open && bagPanel && bagPanel.gameObject.activeSelf;
                if (inBag) profileCard.TickPreview(now);
                if (toast.text.Length > 0)
                {
                    if (now > hideAt) toast.text = "";
                    else PlaceToast(inBag);
                }
                int elapsed = (int)(now - snapshotTime);
                if (elapsed != lastSecond)
                {
                    lastSecond = elapsed;
                    string Timer(string name, float duration) => duration > elapsed ? $"{name} {Mathf.CeilToInt(duration) - elapsed}s" : name;
                    if (bridge.sharedHud) RefreshQuickItems(elapsed);
                    else
                    {
                        quick[0].text = Timer("HP [6]", state.hpCooldown);
                        quick[1].text = Timer("MP [7]", state.mpCooldown);
                        quick[2].text = Timer("Ăn [8]", state.foodRemaining);
                    }
                }
                if (CanPlaceSeal) Position(seal, sealPoint, 48);
                if (rack && Zone.TryRack(out var point)) Position(rack, point, 48);
                DrawPickupRange();
                DrawVillagers();
                for (int i = flights.Count - 1; i >= 0; i--)
                {
                    var f = flights[i];
                    float part = (now - f.start) / .24f;
                    if (part >= 1)
                    {
                        UnityEngine.Object.Destroy(f.rect.gameObject);
                        flights.RemoveAt(i);
                        continue;
                    }
                    Vector2 to = f.picker == owner.spawn ? bridge.prediction.Position :
                        bridge.peers.TryGetValue(f.picker, out var peer) ? (Vector2)peer.Position : (Vector2)Zone.avatar.transform.position;
                    Position(f.rect, to, 40);
                    f.rect.anchoredPosition = Vector2.Lerp(f.from, f.rect.anchoredPosition, part);
                    f.rect.localScale = Vector3.one * (1 - part);
                }
                if (drops.Count == 0 && pickupFocus.Id == null) return;
                long utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                var next = new OnlinePickupFocus();
                bool canFocus = !Open && !modal && !Editing && !showDeath && !bridge.hud.Inspecting &&
                    !(chat && chat.gameObject.activeSelf) && bridge.hud.Focused == 0 &&
                    !bridge.combat.HasTarget && !HasWorldPin && NearbyNpc() < 0;
                foreach (var view in drops.Values)
                {
                    if (canFocus) next.Consider(view.item, bridge.prediction.Position, utc);
                    if (utc != lastUtc && view.countdown)
                    {
                        long remaining = view.item.unlock - utc;
                        view.countdown.text = remaining > 0 ? $"{remaining}s" : "";
                    }
                    float age = now - view.born;
                    float offset = age < .4f ? Mathf.Sin(age * 7.85f) * 25 : Mathf.Sin(age * 4) * 3;
                    Position(view.root, view.iconPoint, 7 + offset);
                }
                if (pickupFocus.Id != next.Id)
                {
                    if (pickupFocus.Id != null && drops.TryGetValue(pickupFocus.Id, out var previousDrop))
                        previousDrop.border.sprite = Zone.theme.RarityFrame(previousDrop.item.rarity);
                    if (!pickupHint)
                    {
                        pickupHint = Label(canvas, "", -36, 66, 292, 36, 14, TextGold);
                        pickupHint.rectTransform.anchorMin = pickupHint.rectTransform.anchorMax = new Vector2(.5f, 0);
                        pickupHint.transform.SetAsFirstSibling();
                    }
                    if (next.Id != null)
                    {
                        var active = drops[next.Id];
                        active.border.sprite = Zone.theme.slotSelection;
                        pickupHint.text = active.caption;
                    }
                    pickupHint.gameObject.SetActive(next.Id != null);
                    pickupFocus = next;
                }
                lastUtc = utc;
            }
        }
    }
}
