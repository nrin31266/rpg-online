using System;
using System.Linq;
using HuyenLo.Probes.Economy;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HuyenLo.Probes.Network
{
    // One displayed pickup per frame. Never retarget an admitted press to a
    // different instance if another player wins the race before Update.
    internal struct OnlinePickupFocus
    {
        internal string Id { get; private set; }
        float distanceSquared;

        internal static bool Eligible(in GroundItem item, Vector2 feet, long utc,
            float range = Gameplay.Domain.GroundLootContainer.DefaultPickupRange) =>
            !item.removed && item.unlock <= utc && item.expires > utc &&
            (item.position - feet).sqrMagnitude <= range * range;

        internal void Consider(in GroundItem item, Vector2 feet, long utc, bool hunting = false)
        {
            float range = hunting ? BambooProbeInput.HuntRadius : Gameplay.Domain.GroundLootContainer.DefaultPickupRange;
            if ((hunting && !item.owned) || !Eligible(item, feet, utc, range)) return;
            float distance = (item.position - feet).sqrMagnitude;
            if (Id != null && distance >= distanceSquared) return;
            Id = item.id;
            distanceSquared = distance;
        }

        internal bool Matches(in GroundItem item, Vector2 feet, long utc) =>
            Id != null && Id == item.id && Eligible(item, feet, utc);
    }

    internal sealed class OnlinePreferences
    {
        internal int hpPercent, mpPercent, scale = 100;
        internal bool autoFood, hideMap, hideGuide, showRange;
        internal bool SuppliesEnabled => hpPercent != 0 || mpPercent != 0 || autoFood;

        // Only choose a category. Dedicated picks the item, validates the use
        // and publishes the resulting inventory and effect timers.
        internal ItemCategory? NextSupply(CombatOwner player, InventoryState bag, ArenaItemCatalog catalog,
            float elapsed, bool inArena, DuelPhase phase)
        {
            if (!SuppliesEnabled || inArena || phase != DuelPhase.None || player.hp <= 0 ||
                bag.epoch == 0 || player.epoch != bag.epoch || bag.pending || bag.items == null) return null;
            bool hp = player.hp * 100L < player.maxHp * (long)hpPercent && bag.hpCooldown <= elapsed;
            bool mp = player.mp * 100L < player.maxMp * (long)mpPercent && bag.mpCooldown <= elapsed;
            // Food expiry is pushed by Dedicated. Never replace an active meal
            // on the strength of a client-side countdown.
            bool eat = autoFood && bag.foodRemaining <= 0 && string.IsNullOrEmpty(bag.food);
            if (!hp && !mp && !eat) return null;
            ItemCategory? fallback = null;
            foreach (var item in bag.items)
            {
                if (item.location != 0 || item.quantity <= 0) continue;
                var def = catalog.Get(item.templateId);
                if (def == null || def.requiredLevel > bag.level) continue;
                if (hp && def.category == ItemCategory.HpPotion) return def.category;
                if (mp && def.category == ItemCategory.MpPotion) fallback = def.category;
                if (eat && def.category == ItemCategory.Food && !fallback.HasValue) fallback = def.category;
            }
            return fallback;
        }
    }

    public sealed partial class FishNetRuntimeBridge
    {
        EconomyHud economy;
        uint economyRequest;

        void RegisterEconomy()
        {
            var client = network.ClientManager;
            client.RegisterBroadcast<QuestView>((s, _) => { if (s.epoch == epoch) economy?.Apply(s); });
            client.RegisterBroadcast<InventoryState>((s, _) => { if (s.epoch == epoch) economy?.Apply(s); });
            client.RegisterBroadcast<GroundItem>((s, _) => { if (s.epoch == epoch) economy?.Drop(s); });
            client.RegisterBroadcast<GearChanged>((s, _) => { if (s.epoch == epoch) economy?.Dress(s.player); });
        }

        sealed partial class EconomyHud
        {
            readonly FishNetRuntimeBridge bridge;
            OnlineZone Zone => bridge.zone;
            PublicPlayer owner;
            InventoryState state;
            float snapshotTime;
            InventoryEntry[] Items => state.items ?? Array.Empty<InventoryEntry>();

            internal void Dress(PublicPlayer p)
            {
                if (p.spawn == owner.spawn)
                {
                    owner = p;
                    Zone.avatar.OutfitIndex = p.outfit;
                    Zone.avatar.UseBow = p.bow;
                    Zone.avatar.HasWeapon = p.armed;
                    bridge.prediction.SetSpeed(p.speed);
                    bridge.combat.Dress(p);
                }
                else if (bridge.peers.TryGetValue(p.spawn, out var avatar))
                {
                    avatar.Dress(Zone, p);
                    bridge.hud.RefreshGear(p.spawn);
                }
#if HUYENLO_SMOKE
                Debug.Log($"GEAR id={p.id} outfit={p.outfit} armed={p.armed} maxHp={p.maxHp}");
#endif
            }

            internal void Apply(InventoryState snapshot)
            {
                if (snapshot.revision < state.revision) return;
                snapshotTime = Time.unscaledTime;
                lastSecond = -1;
                owner.level = snapshot.level;
                state = snapshot;
                if (!string.IsNullOrEmpty(state.message)) Toast(state.message);
                if (Open) Render();
#if HUYENLO_SMOKE
                var entries = string.Join(",", Items.Select(i =>
                    $"{i.location}:{i.slot}:{i.id}:{i.templateId}:{i.quantity}:{i.enhancement}:{i.binding}"));
                Debug.Log($"INVENTORY revision={state.revision} gold={state.gold} pending={state.pending} request={state.request} slots={entries} notice={state.message}");
#endif
            }

            void Trade(EconomyOp op, long item = 0, int count = 1, long target = 0, string product = null, int npc = 0)
            {
                bridge.network.ClientManager.Broadcast(new EconomyActionIntent {
                    epoch = bridge.epoch, request = ++bridge.economyRequest, action = op, item = item,
                    quantity = count, target = target, templateId = product, npc = npc, confirmed = true
                });
            }

            void Use(ItemCategory kind, long item = 0) =>
                bridge.network.ClientManager.Broadcast(new UseConsumableIntent {
                    epoch = bridge.epoch, request = ++bridge.economyRequest, item = item, kind = kind
                });

            void Pickup(string id, bool duplicate = false)
            {
                var intent = new PickupLootIntent { epoch = bridge.epoch, request = ++bridge.economyRequest, dropId = id };
                bridge.network.ClientManager.Broadcast(intent);
                if (duplicate) bridge.network.ClientManager.Broadcast(intent);
            }

            internal bool Handle(Keyboard keys)
            {
                if (keys == null || bridge.hud.Inspecting) return Open;
                if (keys.qKey.wasPressedThisFrame || keys.cKey.wasPressedThisFrame) { ToggleJournal(); return true; }
                if (keys.bKey.wasPressedThisFrame || keys.iKey.wasPressedThisFrame ||
                    Open && keys.escapeKey.wasPressedThisFrame)
                {
                    ToggleBag();
                    return true;
                }
                if (Open) return true;
                if (keys.digit6Key.wasPressedThisFrame) Use(ItemCategory.HpPotion);
                if (keys.digit7Key.wasPressedThisFrame) Use(ItemCategory.MpPotion);
                if (!InArena && keys.digit8Key.wasPressedThisFrame) Use(ItemCategory.Food);
                if ((keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame) && bridge.hud.Focused == 0)
                {
                    if (Nearby() > 0) { ToggleBag(); return true; }
                    var closest = drops.Values.OrderBy(x => (x.item.position - bridge.prediction.Position).sqrMagnitude)
                        .FirstOrDefault(x => x.item.unlock <= DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                    if (closest.root) Pickup(closest.item.id);
                }
                return false;
            }

#if HUYENLO_SMOKE
            internal void Drive(string command)
            {
                var a = command.Split(':');
                if (a.Length < 2 || a[0] != "econ") return;
                long Number(int i, long fallback = 0) => i < a.Length && long.TryParse(a[i], out var n) ? n : fallback;
                if (a[1] == "Journal") ToggleJournal();
                else if (a[1] == "Quest" && a.Length > 2 && Enum.TryParse(a[2], out QuestOp action))
                    ActQuest(action, (int)Number(3), Number(4), string.IsNullOrEmpty(a.ElementAtOrDefault(5)) ? null : a[5]);
                else if (a[1] == "Capture")
                    ScreenCapture.CaptureScreenshot(bridge.controls + ".png");
                else if (a[1] == "Bag") ToggleBag();
                else if (a[1] == "Pickup") Pickup(a[2], true);
                else if (Enum.TryParse(a[1], out ItemCategory kind)) Use(kind, Number(2));
                else if (Enum.TryParse(a[1], out EconomyOp op))
                    Trade(op, Number(2), (int)Number(3, 1), Number(4), a.ElementAtOrDefault(5), (int)Number(6));
            }
#endif
        }
    }
}
