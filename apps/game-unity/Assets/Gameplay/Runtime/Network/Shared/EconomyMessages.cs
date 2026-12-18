using System;
using FishNet.Broadcast;
using HuyenLo.Probes.Economy;
using UnityEngine;

namespace HuyenLo.Probes.Network
{
    public enum EconomyOp : byte
    {
        Buy, Sell, Equip, Unequip, Enhance, Transfer, Deposit, Withdraw, Split, Sort, Discard, Rest
    }

    // Sequence numbers are scoped to the connection. Prices, rolls, final
    // quantities and the character identity never come from the client.
    public struct EconomyActionIntent : IBroadcast
    {
        public int epoch;
        public uint request;
        public EconomyOp action;
        public int npc, quantity;
        public long item, target;
        public string templateId;
        public bool confirmed;
    }

    public struct PickupLootIntent : IBroadcast
    {
        public int epoch;
        public uint request;
        public string dropId;
    }

    public struct UseConsumableIntent : IBroadcast
    {
        public int epoch;
        public uint request;
        public ItemCategory kind;
        public long item;
    }

    [Serializable]
    public struct InventoryEntry
    {
        public long id;
        public int location, slot, rarity, enhancement, quantity, binding;
        public string templateId;

        public ItemInstance Instance() => new ItemInstance {
            instanceId = id, templateId = templateId, quantity = quantity, binding = (ItemBinding)binding,
            rarity = (ItemRarity)rarity, enhanceLevel = enhancement
        };
    }

    // Emitted once with the accepted potion. State refreshes and re-entry carry None.
    public enum PotionCue : byte { None, Hp, Mp }

    public struct InventoryState : IBroadcast
    {
        public int epoch;
        public int level;
        public long revision, gold;
        public uint request;
        public bool pending;
        public PotionCue potion;
        public string message, food;
        public float hpCooldown, mpCooldown, foodRemaining;
        public InventoryEntry[] items;
    }

    public struct GroundItem : IBroadcast
    {
        public int epoch, quantity, rarity;
        public string id, templateId;
        public Vector2 position;
        public uint picker;
        public bool removed, owned;
        public long unlock, expires;
    }

    public struct GearChanged : IBroadcast
    {
        public int epoch;
        public PublicPlayer player;
    }
}
