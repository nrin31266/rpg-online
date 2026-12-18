#if UNITY_SERVER || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FishNet.Connection;
using HuyenLo.Gameplay.Domain;
using UnityEngine;
using static HuyenLo.Probes.Network.ServerBackendClient;

namespace HuyenLo.Probes.Network
{
    public sealed partial class GameTicketAuthenticator
    {
        [Serializable] sealed class ClaimDrop
        {
            public string commandId = Guid.NewGuid().ToString(), itemInstanceId, mapId;
            public long characterId, sessionGeneration, expectedRevision;
            public int targetSlot, mergeQuantity;
            public bool mergeExisting;
        }

#pragma warning disable CS0649
        [Serializable] sealed class ActiveDrops { public SavedDrop[] rows; }
        [Serializable] sealed class SavedDrop
        {
            public string itemInstanceId, mapId, payloadJson, protectUntilUtc, expiresAtUtc;
            public long ownerCharacterId;
        }
#pragma warning restore CS0649

        sealed class Pile
        {
            public string map;
            public Drop row;
            public Loot loot;
            public bool claiming;
            public long Unlock(long id)
            {
                if (row.owner == 0 || id == row.owner) return 0;
                return loot.contributors != null && Array.IndexOf(loot.contributors, id) >= 0
                    ? row.protectUntil : Math.Max(row.protectUntil, loot.contributorUntil);
            }
        }

        readonly Dictionary<string, Pile> ground = new();
        readonly List<Pile> expired = new();
        static long UtcSeconds => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        IEnumerator LoadDrops()
        {
            string after = "";
            while (true)
            {
                var get = new Post<ActiveDrops>();
                yield return get.Send("loot/active" + after, null);
                if (get.response?.rows == null) { yield return new WaitForSecondsRealtime(2); continue; }
                foreach (var row in get.response.rows)
                {
                    Publish(row.mapId, new Drop {
                        itemInstanceId = row.itemInstanceId, payload = row.payloadJson, owner = row.ownerCharacterId,
                        protectUntil = DateTimeOffset.Parse(row.protectUntilUtc, CultureInfo.InvariantCulture).ToUnixTimeSeconds(),
                        expiresAt = DateTimeOffset.Parse(row.expiresAtUtc, CultureInfo.InvariantCulture).ToUnixTimeSeconds()
                    });
                    after = "?after=" + row.itemInstanceId;
                }
                if (get.response.rows.Length < 500) yield break;
            }
        }

        void Publish(string map, Drop row)
        {
            if (row.expiresAt <= UtcSeconds || !host.Maps.TryGetValue(map, out var zone)) return;
            var loot = JsonUtility.FromJson<Loot>(row.payload);
            if (loot == null || loot.quantity < 1 || zone.catalog.Get(loot.templateId) == null) return;
            var pile = new Pile { map = map, row = row, loot = loot };
            if (!ground.TryAdd(row.itemInstanceId, pile)) return;
            foreach (var viewer in players.Values) ShowDrop(viewer, pile, false);
        }

        void ShowDrop(Player p, Pile pile, bool remove, uint picker = 0)
        {
            if (!Active(p) || p.zone.id != pile.map) return;
            var d = pile.loot;
            NetworkManager.ServerManager.Broadcast(p.connection, new GroundItem {
                epoch = p.epoch, id = pile.row.itemInstanceId, removed = remove, picker = picker, quantity = d.quantity,
                position = d.position, templateId = d.templateId, rarity = d.rarity,
                expires = pile.row.expiresAt, unlock = pile.Unlock(p.Id), owned = pile.row.owner == p.Id
            });
        }

        void SendGround(Player p)
        {
            foreach (var pile in ground.Values) ShowDrop(p, pile, false);
        }

        void RemoveDrop(Pile pile, uint picker = 0)
        {
            if (!ground.Remove(pile.row.itemInstanceId)) return;
            foreach (var p in players.Values) ShowDrop(p, pile, true, picker);
        }

        void ExpireDrops()
        {
            long now = UtcSeconds;
            expired.Clear();
            foreach (var pile in ground.Values)
                if (pile.row.expiresAt <= now) expired.Add(pile);
            foreach (var pile in expired) RemoveDrop(pile);
        }

        void Pickup(NetworkConnection connection, PickupLootIntent msg)
        {
            if (!AdmitRequest(connection, msg.epoch, msg.request, out var p)) return;
            if (p.Busy || p.use.HasValue) { SendInventory(p, "Chờ giao dịch trước"); return; }
            if (msg.dropId?.StartsWith("quest-", StringComparison.Ordinal) == true)
            {
                ClaimPersonal(p, msg.dropId);
                return;
            }
            if (msg.dropId == null || !ground.TryGetValue(msg.dropId, out var pile) || pile.map != p.zone.id ||
                pile.claiming || pile.row.expiresAt <= UtcSeconds)
            { SendInventory(p, "Vật phẩm đã có người nhặt hoặc hết hạn"); return; }
            var loot = pile.loot;
            if (Vector2.Distance(p.Feet, loot.position) > GroundLootContainer.DefaultPickupRange)
            { SendInventory(p, "Hãy đến gần vật phẩm"); return; }
            if (pile.Unlock(p.Id) > UtcSeconds)
            { SendInventory(p, "Chưa đến lượt nhặt"); return; }
            int i = loot.actors == null ? -1 : Array.IndexOf(loot.actors, p.Id);
            int level = i >= 0 && i < loot.levels?.Length ? loot.levels[i] : p.state.character.level;
            if (!loot.boss && loot.mobLevel > 0 && Math.Abs(level - loot.mobLevel) > 3)
            { SendInventory(p, "Chênh lệch cấp độ"); return; }

            var bag = p.state.items.Where(x => x.location == 0).ToArray();
            var def = p.zone.catalog.Get(loot.templateId);
            var stack = bag.FirstOrDefault(x => def.stackable && x.templateId == loot.templateId &&
                x.rarity == loot.rarity && x.binding == loot.binding && x.enhancement == 0 &&
                x.quantity <= int.MaxValue - loot.quantity);
            int slot = stack.slot;
            if (stack.id == 0)
            {
                while (bag.Any(x => x.slot == slot)) slot++;
                if (slot >= Economy.ArenaEconomySession.BagCapacity) { SendInventory(p, "Túi đầy!"); return; }
            }
            var claim = new ClaimDrop { characterId = p.Id, sessionGeneration = p.state.sessionGeneration,
                mapId = pile.map, itemInstanceId = msg.dropId, expectedRevision = p.state.character.revision,
                targetSlot = slot, mergeExisting = stack.id > 0, mergeQuantity = stack.quantity + loot.quantity };
            pile.claiming = true;
            p.mutations.Enqueue(claim);
            StartCoroutine(ClaimItem(p, pile, claim));
        }

        IEnumerator ClaimItem(Player p, Pile pile, ClaimDrop claim)
        {
            var post = new Post<Result>();
            yield return Submit("loot/claim", claim, post);
            p.mutations.Dequeue();
            pile.claiming = false;
            if (post.response?.ok != true)
            {
                if (post.status == 403) SendInventory(p, "Không đủ điều kiện nhặt");
                else if (post.status == 404 || post.status == 410 || post.errorCode == "ALREADY_CLAIMED")
                {
                    RemoveDrop(pile);
                    SendInventory(p, "Vật phẩm không còn");
                }
                else Isolate(p, "claim " + post.status);
                yield break;
            }
            RemoveDrop(pile, p.profile.player.spawn);
            var added = post.response.claimedItem;
            p.state.items = p.state.items.Where(i => i.id != added.id).Append(added).ToArray();
            p.state.character.revision = post.response.newRevision;
            SendInventory(p, "Đã nhặt " + p.zone.catalog.Get(added.templateId).displayName);
        }
    }
}
#endif
