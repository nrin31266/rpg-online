using System;
using System.Linq;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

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

        // Match Offline: a closer owned item wins over passive mob focus, never over a pin.
        internal bool WinsProximity(bool owned, float mobSquared, float npcSquared) =>
            Id != null && (owned ? distanceSquared < mobSquared && distanceSquared <= npcSquared :
                float.IsPositiveInfinity(mobSquared) && float.IsPositiveInfinity(npcSquared));

        internal bool Matches(in GroundItem item, Vector2 feet, long utc) =>
            Id != null && Id == item.id && Eligible(item, feet, utc);
    }

    internal sealed class OnlinePreferences
    {
        // Session-scoped: a map admission replaces CombatView, not this preference.
        internal int selectedSkill;
        internal int ResolveSkill(int learned)
        {
            if ((uint)selectedSkill < 7 && (learned & (1 << selectedSkill)) != 0) return selectedSkill;
            for (int i = 0; i < 7; i++)
                if ((learned & (1 << i)) != 0) return i;
            return -1;
        }

        internal byte runMode;
        internal bool colliders, ranges, detection, cycling;
        internal int hpPercent, mpPercent, scale = 100;
        internal bool autoFood, hideMap, hideGuide, showRange, priority, hideExits, showCounts;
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
                // The durable debit completes after the potion has taken effect.
                // Never infer a new use from a cooldown restored on reconnect.
                if (snapshot.potion != PotionCue.None)
                {
                    bridge.cues.PlayHealPotion();
                    var actor = Zone.avatar.transform;
                    if (bridge.effects)
                    {
                        if (snapshot.potion == PotionCue.Hp) bridge.effects.PlayHeal(actor.position, actor);
                        else bridge.effects.PlayMp(actor.position, actor);
                    }
#if HUYENLO_SMOKE
                    Debug.Log($"POTION_CUE epoch={snapshot.epoch} kind={snapshot.potion} fx={bridge.effects?.LastPlayedFxName}");
#endif
                }
                snapshotTime = Time.unscaledTime;
                lastSecond = -1;
                owner.level = snapshot.level;
                long gain = snapshot.epoch == state.epoch ? snapshot.gold - state.gold : 0;
                state = snapshot;
                string message = state.message;
                if (!string.IsNullOrEmpty(message) && message != "Đã cập nhật")
                {
                    bool loot = message.StartsWith("Đã nhặt ", StringComparison.Ordinal);
                    bool ok = message.StartsWith("Đã ", StringComparison.Ordinal) ||
                        message.StartsWith("Cường hóa +", StringComparison.Ordinal) ||
                        message.StartsWith("Nghỉ ngơi", StringComparison.Ordinal) || message.StartsWith("+", StringComparison.Ordinal);
                    if (loot) message = "Nhặt " + message.Substring("Đã nhặt ".Length);
                    if (message != "Đã trả nhiệm vụ") notices.ShowToast(ok, message);
                }
                if (gain > 0 && (string.IsNullOrEmpty(message) || message == "Đã trả nhiệm vụ" || message == "Đã cập nhật"))
                    notices.ShowToast(true, $"Nhận +{gain:N0} Vàng", ToastCategory.Loot);
                if (questSpeech != null && snapshot.request == speechRequest && !snapshot.pending)
                {
                    if (snapshot.message is "Đã cập nhật" or "Đã trả nhiệm vụ") Speak(speechNpc, questSpeech);
                    questSpeech = null;
                }
                if (merchant) RefreshShop();
                else if (service != null) RefreshService();
                else if (Open && (inventory || window == BambooProbeInput.Shortcut.Journey ||
                    window == BambooProbeInput.Shortcut.Gear)) Render();
                if (state.request != 0 && !state.pending && !string.IsNullOrEmpty(state.message))
                    lastDecision = $"#{state.request}  {state.message}";
#if HUYENLO_SMOKE
                var entries = string.Join(",", Items.Select(i =>
                    $"{i.location}:{i.slot}:{i.id}:{i.templateId}:{i.quantity}:{i.enhancement}:{i.binding}"));
                if (state.foodRemaining > 0) Debug.Log($"MEAL id={state.food} remaining={Mathf.CeilToInt(state.foodRemaining)}");
                Debug.Log($"INVENTORY revision={state.revision} gold={state.gold} pending={state.pending} request={state.request} slots={entries} notice={state.message}");
#endif
            }

            uint requested, huntPickup;
            float nextSupply;
            uint NewRequest() => requested = ++bridge.economyRequest;

            internal void TickSupplies()
            {
                var options = bridge.preferences;
                if (!options.SuppliesEnabled || (!bridge.combat.Hunting && (Open || bridge.hud.Inspecting)) ||
                    (!Application.isFocused && !Application.isBatchMode) ||
                    state.request < requested || Time.unscaledTime < nextSupply) return;
                float now = Time.unscaledTime;
                nextSupply = now + BambooProbeInput.SupplyInterval;
                var kind = options.NextSupply(bridge.combat.Status, state, Zone.catalog, now - snapshotTime, InArena, duel.phase);
                if (kind.HasValue) Use(kind.Value);
            }

            void Trade(EconomyOp op, long item = 0, int count = 1, long target = 0, string product = null, int npc = 0)
            {
                bridge.network.ClientManager.Broadcast(new EconomyActionIntent {
                    epoch = bridge.epoch, request = NewRequest(), action = op, item = item,
                    quantity = count, target = target, templateId = product, npc = npc, confirmed = true
                });
            }

            void Use(ItemCategory kind, long item = 0) =>
                bridge.network.ClientManager.Broadcast(new UseConsumableIntent {
                    epoch = bridge.epoch, request = NewRequest(), item = item, kind = kind
                });

            void Pickup(string id, bool duplicate = false)
            {
                var intent = new PickupLootIntent { epoch = bridge.epoch, request = NewRequest(), dropId = id };
                bridge.network.ClientManager.Broadcast(intent);
                if (duplicate) bridge.network.ClientManager.Broadcast(intent);
            }

            bool NearRack => rack && rack.gameObject.activeSelf && Zone.TryRack(out var point) &&
                (bridge.prediction.Position - point).sqrMagnitude <= 4;


            // Yield the next hunt step while an owned drop lands or the current
            // pickup commits. Walk in using the same input and checks as a click.
            internal bool CanContinueHunt => !bridge.leaving && !InArena && duel.phase == DuelPhase.None &&
                !modal && !Editing && !showDeath && !(devMenu && devMenu.gameObject.activeSelf);

            bool CanCollect => CanContinueHunt &&
                (Application.isFocused || Application.isBatchMode);

            internal bool CollectHuntDrop(float now)
            {
                if (!CanCollect) return false;
                if (huntPickup != 0 && (state.request < huntPickup || state.pending)) return true;
                huntPickup = 0;
                if (drops.Count == 0) return false;
                var focus = new OnlinePickupFocus();
                var feet = bridge.prediction.Position;
                long utc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                foreach (var drop in drops.Values)
                    if (!drop.huntAttempted) focus.Consider(drop.item, feet, utc, hunting: true);
                if (focus.Id == null) return false;
                var target = drops[focus.Id];
                if (now - target.born < Simulation.GroundLootSession.DropLandDelaySeconds ||
                    state.epoch != bridge.epoch || state.pending || state.request < requested) return true;
                if (OnlinePickupFocus.Eligible(target.item, feet, utc) &&
                    OnlinePickupFocus.Eligible(target.item, bridge.prediction.ConfirmedPosition, utc))
                    PickForHunt(target);
                else
                    Approach(target.item.position, target.root, () => PickForHunt(target),
                        Gameplay.Domain.GroundLootContainer.DefaultPickupRange, target);
                return true;
            }

            void PickForHunt(DropView target)
            {
                if (state.pending || state.request < requested || !bridge.combat.Hunting ||
                    !OnlinePickupFocus.Eligible(target.item, bridge.prediction.Position,
                        DateTimeOffset.UtcNow.ToUnixTimeSeconds())) return;
                // A rejection (e.g. bag full) must not lock combat in a retry loop.
                // Manual pickup remains available for that visual.
                target.huntAttempted = true;
                Pickup(target.item.id);
                huntPickup = requested;
#if HUYENLO_SMOKE
                Debug.Log($"HUNT_PICKUP id={target.item.id} request={huntPickup} distance={Vector2.Distance(bridge.prediction.ConfirmedPosition, target.item.position):F3}");
#endif
            }

            internal bool Handle(Keyboard keys)
            {
                if (keys == null || bridge.hud.Inspecting) return Open;
                if (!Open && keys.tabKey.wasPressedThisFrame)
                {
                    CycleTarget(keys.shiftKey.isPressed ? -1 : 1);
                    return true;
                }
                if (!Open && (keys.escapeKey.wasPressedThisFrame || keys.digit2Key.wasPressedThisFrame) &&
                    (HasWorldPin || bridge.combat.HasPinnedTarget))
                {
                    ClearApproach();
                    ClearWorldPin();
                    bridge.combat.FocusMob(-1, false);
                    return true;
                }
                if (Navigate(keys)) return true;
                if (Open) return true;
                if (keys.digit6Key.wasPressedThisFrame) Use(ItemCategory.HpPotion);
                if (keys.digit7Key.wasPressedThisFrame) Use(ItemCategory.MpPotion);
                if (!InArena && (keys.rKey.wasPressedThisFrame || keys.digit8Key.wasPressedThisFrame)) Use(ItemCategory.Food);
                if ((keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame) && bridge.hud.Focused == 0)
                {
                    if (HasWorldPin)
                    {
                        if (pinnedDrop != null)
                        {
                            var drop = pinnedDrop;
                            Approach(drop.item.position, drop.root, () =>
                            {
                                if (drop.Landed && OnlinePickupFocus.Eligible(drop.item, bridge.prediction.Position,
                                    DateTimeOffset.UtcNow.ToUnixTimeSeconds())) Pickup(drop.item.id);
                            }, Gameplay.Domain.GroundLootContainer.DefaultPickupRange);
                            return true;
                        }
                        var button = worldPin.GetComponent<Button>();
                        if (button && button.interactable) button.onClick.Invoke();
                        return true;
                    }
                    if (bridge.combat.HasPinnedTarget) return false;
                    if (pickupFocus.Id != null)
                    {
                        if (drops.TryGetValue(pickupFocus.Id, out var candidate) &&
                            pickupFocus.Matches(candidate.item, bridge.prediction.Position, DateTimeOffset.UtcNow.ToUnixTimeSeconds()))
                            Pickup(pickupFocus.Id);
                        return true;
                    }
                    int npc = NearbyNpc();
                    if (npc >= 0) { TalkTo(npc); return true; }
                    if (NearRack)
                    { ActQuest(QuestOp.Rack); return true; }
                    if (CanPlaceSeal && (bridge.prediction.Position - sealPoint).sqrMagnitude <= 4)
                    { ActQuest(QuestOp.PlaceSeal); return true; }
                }
                return false;
            }

#if HUYENLO_SMOKE
            internal void Drive(string command)
            {
                var a = command.Split(':');
                if (a.Length < 2 || a[0] != "econ") return;
                long Number(int i, long fallback = 0) => i < a.Length && long.TryParse(a[i], out var n) ? n : fallback;
                if (a[1] == "Supplies")
                {
                    bridge.preferences.hpPercent = (int)Number(2);
                    bridge.preferences.mpPercent = (int)Number(3);
                    bridge.preferences.autoFood = Number(4) == 1;
                }
                else if (a[1] == "Window" && a.Length > 2 && Enum.TryParse(a[2], out BambooProbeInput.Shortcut tab))
                {
                    ToggleWindow(tab);
                    Debug.Log($"HUNT_WINDOW tab={tab} open={Open} hunting={bridge.combat.Hunting}");
                }
                else if (a[1] == "Journal") ToggleJournal();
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
