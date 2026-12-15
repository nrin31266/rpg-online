using System;
using System.Collections.Generic;
using UnityEngine;

namespace HuyenLo.Probes.Economy
{
    public sealed class ArenaItemCatalog : ScriptableObject
    {
        public ItemDefinition[] items = Array.Empty<ItemDefinition>();
        private Dictionary<string, ItemDefinition> byId;

        public void RebuildIndex()
        {
            byId = new Dictionary<string, ItemDefinition>(items.Length, StringComparer.Ordinal);
            foreach (var item in items)
            {
                if (item != null && !string.IsNullOrEmpty(item.id))
                    byId[item.id] = item;
            }
        }

        public ItemDefinition Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (byId == null || byId.Count != items.Length) RebuildIndex();
            return byId.TryGetValue(id, out var def) ? def : null;
        }
    }
}
