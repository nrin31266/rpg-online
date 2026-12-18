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
            const int PageSize = 7;
            static readonly string[] Tabs = { "Túi", "Kho", "Trang bị", "Cửa hàng" };
            static readonly string[] Shops = { "", "Yên Thảo", "Bách Luyện", "Mộc An" };
            readonly RectTransform canvas, overlay;
            readonly TMP_Text toast;
            readonly TMP_Text[] quick = new TMP_Text[3];
            readonly Dictionary<string, (GroundItem item, RectTransform root, float born, TMP_Text label)> drops = new();
            readonly List<(RectTransform rect, Vector2 from, uint picker, float start)> flights = new();
            long lastUtc;
            readonly List<(int npc, Vector2 point, RectTransform root)> shops = new();
            RectTransform frame;
            float hideAt;
            int tab, page, selected, quantity = 1, shop, lastSecond = -1;
            long source;
            string confirmation;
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
                At("Túi [B]", 55, ToggleBag);
                quick[0] = At("HP [6]", 143, () => Use(ItemCategory.HpPotion)).GetComponentInChildren<TMP_Text>();
                quick[1] = At("MP [7]", 231, () => Use(ItemCategory.MpPotion)).GetComponentInChildren<TMP_Text>();
                quick[2] = At("Ăn [8]", 319, () => Use(ItemCategory.Food)).GetComponentInChildren<TMP_Text>();
                CreateQuestControls();
                CreateSocial();
                foreach (var npc in Zone.npcs)
                {
                    int id = (int)npc.npcId;
                    if (id < 0 || id >= People.Length) continue;
                    if (id is 0 or > 3)
                    {
                        shops.Add((id, npc.position, (RectTransform)Btn(canvas, People[id] + " [Q]", 0, 0, 144, ToggleJournal).transform));
                        continue;
                    }
                    var button = Btn(canvas, Shops[id] + " [E]", 0, 0, 138, () => {
                        if (Nearby() == id) ToggleBag();
                        else Toast("Hãy đến gần " + Shops[id]);
                    });
                    shops.Add((id, npc.position, (RectTransform)button.transform));
                }
                overlay = CreateRect("Inventory", canvas);
                Stretch(overlay);
                overlay.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .5f);
                overlay.gameObject.SetActive(false);
                toast = Label(canvas, "", 0, 84, 640, 28, 16, TextGold);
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
                hideAt = Time.unscaledTime + 2.5f;
            }

            int Nearby()
            {
                foreach (var s in shops)
                    if (s.npc is >= 1 and <= 3 && (bridge.prediction.Position - s.point).sqrMagnitude <= 4) return s.npc;
                return 0;
            }

            void ToggleBag()
            {
                journal = false;
                overlay.gameObject.SetActive(!Open);
                if (!Open) return;
                bridge.hud.Focus(0);
                overlay.SetAsLastSibling();
                shop = Nearby();
                SelectTab(shop > 0 ? 3 : 0);
            }

            void SelectTab(int value)
            {
                tab = value;
                page = selected = 0;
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
                if (frame)
                {
                    frame.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(frame.gameObject);
                }
                frame = CreateSlicedImage("Bag", overlay, Zone.theme.panel).rectTransform;
                frame.sizeDelta = new Vector2(760, 454);
                if (journal) { RenderJournal(); return; }
                Label(frame, (shop == 0 ? "Hành trang" : Shops[shop]) + "     ·     " + state.gold + " Vàng" +
                    (state.pending ? "    Đang lưu…" : ""), 0, 193, 620, 34, 20, TextGold);
                Btn(frame, "Đóng", 310, 191, 84, ToggleBag);
                for (int i = 0; i < Tabs.Length; i++)
                {
                    int t = i;
                    var b = Btn(frame, Tabs[i], -276 + 138 * i, 147, 130, () => SelectTab(t));
                    b.interactable = i != tab && (i != 3 || shop != 0);
                }
                if (tab == 0) Btn(frame, "Xếp túi", 276, 147, 130, () => Trade(EconomyOp.Sort));
                var rows = tab == 3
                    ? ShopRules.GetBuyCatalog((NpcId)shop, Zone.catalog, owner.playerClass)
                        .Select(d => new InventoryEntry { templateId = d.id, quantity = 1 }).ToArray()
                    : Items.Where(i => i.location == tab).OrderBy(i => i.slot).ToArray();
                int pages = Math.Max(1, (rows.Length + PageSize - 1) / PageSize);
                page = Mathf.Clamp(page, 0, pages - 1);
                int start = page * PageSize;
                selected = Mathf.Clamp(selected, start, Math.Max(start, rows.Length - 1));
                if (rows.Length == 0)
                {
                    Label(frame, "Chưa có vật phẩm", 0, 0, 400, 40, 18, TextMuted);
                    return;
                }
                for (int n = start; n < Math.Min(rows.Length, start + PageSize); n++)
                {
                    int row = n;
                    var entry = rows[n];
                    var d = Zone.catalog.Get(entry.templateId);
                    string title = (d?.displayName ?? entry.templateId) + (entry.enhancement > 0 ? $" +{entry.enhancement}" : "");
                    if (entry.quantity > 1) title += $"  ×{entry.quantity}";
                    var b = Btn(frame, (n == selected ? "› " : "") + title, -183, 103 - 39 * (n - start), 320,
                        () => { selected = row; ResetSelection(); });
                    if (d?.icon)
                    {
                        var image = CreateSlicedImage("Icon", b.transform, d.icon);
                        image.type = Image.Type.Simple;
                        image.preserveAspect = true;
                        image.rectTransform.sizeDelta = Vector2.one * 27;
                        image.rectTransform.anchoredPosition = new Vector2(-140, 0);
                    }
                }
                Btn(frame, "<", -305, -182, 69, () => { page--; ResetSelection(); }).interactable = page > 0;
                Btn(frame, ">", -61, -182, 69, () => { page++; ResetSelection(); }).interactable = page + 1 < pages;
                Label(frame, $"{page+1} / {pages}    ·    {rows.Length} ô", -183, -182, 164, 38, 15, TextLight);
                Detail(rows[selected]);
            }

            void Detail(InventoryEntry item)
            {
                var d = Zone.catalog.Get(item.templateId);
                if (d == null) return;
                var rarity = (ItemRarity)item.rarity;
                Label(frame, d.displayName + (d.IsEquipment ? $" +{item.enhancement}" : ""), 167, 102, 350, 34, 18, TextGold);
                string description = d.description;
                if (d.IsEquipment)
                {
                    var v = EvaluateItem(d, rarity, item.enhancement);
                    description = $"{RarityName(rarity)} · Bậc {EnhancementRules.TierRoman(d.tier)} · Cấp {d.requiredLevel}\n" +
                        $"HP {v.hp:0}   MP {v.mp:0}   Công {v.atk:0}   Thủ {v.def:0}\n" +
                        (v.tinhHoa1Unlocked ? v.tinhHoa1Text : "") + (v.tinhHoa2Unlocked ? "  " + v.tinhHoa2Text : "");
                }
                Label(frame, description, 167, 50, 344, 74, 14, TextLight);
                int max = tab == 3 ? (d.stackable ? 99 : 1) : item.quantity;
                quantity = Mathf.Clamp(quantity, 1, max);
                if (max > 1)
                {
                    Btn(frame, "−", 65, -12, 69, () => { quantity--; confirmation = null; Render(); });
                    Label(frame, quantity.ToString(), 167, -12, 120, 34, 16, TextGold);
                    Btn(frame, "+", 269, -12, 69, () => { quantity++; confirmation = null; Render(); });
                }
                void Act(string label, EconomyOp op, int cell, bool confirm = false, long target = 0)
                {
                    string key = $"{op}/{item.id}/{target}/{quantity}";
                    Btn(frame, confirm && confirmation == key ? "Xác nhận" : label,
                        81 + 173 * (cell % 2), -60 - 42 * (cell / 2), 166, () => {
                            if (confirm && confirmation != key) { confirmation = key; Render(); return; }
                            confirmation = null;
                            Trade(op, target == 0 ? item.id : source, quantity, target, d.id, shop);
                            source = 0;
                        }).interactable = !state.pending;
                }
                if (tab == 3) { Act($"Mua · {d.buyPrice * quantity} V", EconomyOp.Buy, 0); return; }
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

            internal void Drop(GroundItem item)
            {
#if HUYENLO_SMOKE
                Debug.Log($"DROP id={item.id} template={item.templateId} removed={item.removed} unlock={item.unlock} expires={item.expires} pos={item.position}");
#endif
                if (drops.Remove(item.id, out var old))
                {
                    if (item.picker == 0) UnityEngine.Object.Destroy(old.root.gameObject);
                    else
                    {
                        old.root.GetComponent<Button>().interactable = false;
                        flights.Add((old.root, old.root.anchoredPosition, item.picker, Time.unscaledTime));
                    }
                }
                if (item.removed) return;
                var button = Btn(canvas, "Vật phẩm", 0, 0, 205, () => Pickup(item.id));
                button.transform.SetAsFirstSibling();
                drops[item.id] = (item, (RectTransform)button.transform, Time.unscaledTime,
                    button.GetComponentInChildren<TMP_Text>());
                lastUtc = 0;
            }

            void Position(RectTransform r, Vector2 point, float y)
            {
                Vector2 screen = bridge.view.WorldToScreenPoint(point);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screen, null, out var local);
                r.anchoredPosition = local + Vector2.up * y;
            }

            internal void Draw()
            {
                float now = Time.unscaledTime;
                if (now > hideAt && toast.text.Length > 0) toast.text = "";
                int elapsed = (int)(now - snapshotTime);
                if (elapsed != lastSecond)
                {
                    lastSecond = elapsed;
                    string Timer(string name, float duration) => duration > elapsed ? $"{name} {Mathf.CeilToInt(duration) - elapsed}s" : name;
                    quick[0].text = Timer("HP [6]", state.hpCooldown);
                    quick[1].text = Timer("MP [7]", state.mpCooldown);
                    quick[2].text = Timer("Ăn [8]", state.foodRemaining);
                }
                if (rack && Zone.TryRack(out var point)) Position(rack, point, 48);
                foreach (var shopView in shops) Position(shopView.root, shopView.point, 44);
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
                long utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                foreach (var view in drops.Values)
                {
                    if (utc != lastUtc)
                    {
                        var item = view.item;
                        string name = Zone.catalog.Get(item.templateId)?.displayName ?? item.templateId;
                        string action = item.unlock > utc ? $" · {item.unlock - utc}s" : " [E]";
                        view.label.text = name + (item.quantity > 1 ? $" ×{item.quantity}" : "") + action;
                    }
                    float age = now - view.born;
                    float offset = age < .4f ? Mathf.Sin(age * 7.85f) * 25 : Mathf.Sin(age * 4) * 3;
                    float height = view.item.id.StartsWith("quest-", StringComparison.Ordinal)
                        ? view.item.templateId == "mat_nam_suong" ? 104 : 63 : 19;
                    Position(view.root, view.item.position, height + offset);
                }
                lastUtc = utc;
            }
        }
    }
}
