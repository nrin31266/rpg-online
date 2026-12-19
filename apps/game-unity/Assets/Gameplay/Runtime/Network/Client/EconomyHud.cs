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
            readonly RectTransform canvas, overlay;
            readonly ArenaToastFeed notices;
            readonly TMP_Text[] quick = new TMP_Text[3];
            sealed class DropView
            {
                internal GroundItem item;
                internal RectTransform root;
                internal long visualId;
                internal TMP_Text countdown;
                internal float born;
                internal bool huntAttempted;
                internal Vector2 iconPoint;
                internal string caption;
                internal bool Landed => Time.unscaledTime - born >= Simulation.GroundLootSession.DropLandDelaySeconds;
            }
            readonly Dictionary<string, DropView> drops = new();
            OnlinePickupFocus pickupFocus;
            TMP_Text pickupHint;
            Presentation.GroundLootPresenter loot;
            long nextVisual;
            DropView pinnedDrop;
            long lastUtc;
            readonly List<(int npc, Vector2 point, RectTransform root)> shops = new();
            RectTransform frame;
            int shop, lastSecond = -1;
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
                overlay.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .12f);
                overlay.gameObject.SetActive(false);
                var banner = ArenaToastFeed.CreateBanner(canvas, Zone.theme, out var label);
                notices = new ArenaToastFeed(banner.gameObject, label, Zone.theme);
                notices.ShowToast(true, "Đã tới " + ArenaStartMenuWindow.ResolveZoneDisplayName(Zone.id), ToastCategory.Zone);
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

            void Toast(string message) => notices.ShowToast(false, message);

            internal void LevelUp(int level) =>
                notices.ShowToast(true, $"Đã lên cấp {level}!", ToastCategory.Progression);

            void ToggleBag() => ToggleWindow(BambooProbeInput.Shortcut.Gear);

            void Render()
            {
                if (inventory) { RefreshInventory(); return; }
                if (dialogue) return;
                if (frame)
                {
                    frame.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(frame.gameObject);
                }
                frame = CreateSlicedImage("Window", overlay, Zone.theme.panel).rectTransform;
                frame.sizeDelta = new Vector2(760, 454);
                bridge.hud.FitPanel(frame);
                if (journal) { RenderJournal(); return; }
                RenderWindow();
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

            // Only separate overlapping artwork. Server checks and approaches always use item.position.
            Vector2 FreeIconPoint(Vector2 feet)
            {
                const float spacing = .56f;
                for (int row = 0; row <= drops.Count; row++)
                for (int column = 0; column < 3; column++)
                {
                    var point = feet + new Vector2(column == 2 ? -1 : column, row) * spacing;
                    bool free = true;
                    foreach (var other in drops.Values)
                    {
                        var delta = point - other.iconPoint;
                        if (Mathf.Abs(delta.x) >= .52f || Mathf.Abs(delta.y) >= .52f) continue;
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
                    Transform picker = item.picker == 0 ? null : item.picker == owner.spawn ? Zone.avatar.transform :
                        bridge.peers.TryGetValue(item.picker, out var peer) ? peer.rig.transform : null;
                    loot.RemoveOnline(old.visualId, picker);
                    old.root.gameObject.SetActive(false);
                    Destroy(old.root.gameObject);
                    if (item.removed && item.picker == owner.spawn) bridge.cues.PlayPickupLoot();
                }
                if (item.removed) { ResolveGuide(); return; }
                if (!loot) loot = Presentation.GroundLootPresenter.CreateOnline(Zone.transform, Zone.catalog);
                var def = Zone.catalog.Get(item.templateId);
                var root = CreateRect("GroundItem", canvas);
                root.SetAsFirstSibling();
                root.sizeDelta = new Vector2(24, 24);
                root.gameObject.AddComponent<Image>().color = Color.clear;
                var button = root.gameObject.AddComponent<Button>();
                string label = (def?.displayName ?? item.templateId) + (item.quantity > 1 ? $" ×{item.quantity}" : "");
                var view = new DropView {
                    item = item, root = root, born = Time.unscaledTime, visualId = ++nextVisual,
                    iconPoint = FreeIconPoint(item.position), caption = label,
                    countdown = item.unlock > 0 ? Label(root, "", 0, 0, 65, 22, 12, Color.white) : null
                };
                loot.ShowOnline(view.visualId, item.templateId, item.rarity, view.iconPoint, item.position + Vector2.up * .65f);
                drops[item.id] = view;
                button.onClick.AddListener(() =>
                {
                    if (!view.root || Open || modal || showDeath || Editing || !view.Landed) return;
                    long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    if (item.unlock > now) { Toast($"Vật phẩm được bảo vệ còn {item.unlock - now}s"); return; }
                    if (item.expires <= now) return;
                    ClearApproach();
                    bridge.combat.StopHunt();
                    bridge.combat.FocusMob(-1, false);
                    bridge.hud.Focus(0);
                    worldPin = root;
                    pinnedDrop = view;
                    pinnedPoint = item.position;
                    pinLabel = label;
                });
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
                bridge.hud.RefitWindow();
                if (bridge.sharedHud)
                    bridge.sharedHud.SetOnlineWindow(Open || bridge.hud.Inspecting || Editing || modal || showDeath);
                notices.UpdateToast();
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
                if (seal) DrawQuestTarget(seal, sealArt, sealPoint, true);
                if (rack && Zone.TryRack(out var point)) DrawQuestTarget(rack, rackArt, point, false);
                DrawPickupRange();
                DrawVillagers();
                if (drops.Count == 0)
                {
                    if (pickupHint) pickupHint.gameObject.SetActive(false);
                    return;
                }
                long utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                foreach (var view in drops.Values)
                {
                    if (utc != lastUtc && view.countdown)
                    {
                        long remaining = view.item.unlock - utc;
                        view.countdown.text = remaining > 0 ? $"{remaining}s" : "";
                    }
                    if (loot.TryGetVisualPosition(view.visualId, out var dropPoint)) Position(view.root, dropPoint, 0);
                }
                var active = pinnedDrop;
                if (active == null && pickupFocus.Id != null) drops.TryGetValue(pickupFocus.Id, out active);
                if (active != null && !pickupHint)
                {
                    pickupHint = Label(canvas, "", -36, 66, 292, 36, 14, TextGold);
                    pickupHint.rectTransform.anchorMin = pickupHint.rectTransform.anchorMax = new Vector2(.5f, 0);
                    pickupHint.transform.SetAsFirstSibling();
                }
                if (pickupHint)
                {
                    bool show = active != null && !Open && !Editing && !modal && !showDeath && !bridge.hud.Inspecting;
                    pickupHint.gameObject.SetActive(show);
                    if (show) pickupHint.text = "[E] Nhặt " + active.caption;
                }
                lastUtc = utc;
            }
        }
    }
}
