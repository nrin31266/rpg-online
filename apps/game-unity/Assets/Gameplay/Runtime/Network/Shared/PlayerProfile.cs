using System.Collections.Generic;
using HuyenLo.Probes.Economy;
using HuyenLo.Probes.UI;

namespace HuyenLo.Probes.Network
{
    internal static class PlayerProfile
    {
        // A public projection only. Never send an aggregate, bag, account or lease to a peer.
        internal static PlayerProfileSnapshot Read(InspectResult result, ArenaItemCatalog catalog)
        {
            var p = result.player;
            var gear = new Dictionary<EquipmentSlot, ItemInstance>();
            foreach (var piece in result.equipped)
                gear[(EquipmentSlot)piece.slot] = new ItemInstance {
                    templateId = piece.templateId, rarity = (ItemRarity)piece.rarity,
                    enhanceLevel = piece.enhancement, quantity = 1
                };
            var stats = EquipmentStatEvaluator.EvaluateCharacter(p.level, p.playerClass, result.chosenLevel,
                new CharacterAttributes { str = result.str, vit = result.vit, intel = result.intel, agi = result.agi },
                gear, catalog);
            return new PlayerProfileSnapshot {
                characterName = p.name, headIndex = p.head, outfitIndex = p.outfit, playerClass = p.playerClass,
                level = p.level, hp = p.hp, maxHp = stats.MaxHp, mp = result.mp, maxMp = stats.MaxMp,
                hasWeapon = p.armed, useBow = p.bow, stats = stats,
                getEquipped = slot => gear.TryGetValue(slot, out var item) ? item : null
            };
        }

#if UNITY_SERVER || UNITY_EDITOR
        internal static InspectResult Project(ServerBackendClient.Aggregate state, ArenaItemCatalog catalog)
        {
            var c = state.character;
            var a = state.attributes;
            var pieces = new List<VisibleEquipment>(6);
            var gear = new Dictionary<EquipmentSlot, ItemInstance>();
            foreach (var item in state.items)
            {
                if (item.location != 2 || item.slot < 0 || item.slot >= 6) continue;
                pieces.Add(new VisibleEquipment { slot = item.slot, templateId = item.templateId,
                    enhancement = item.enhancement, rarity = item.rarity });
                gear[(EquipmentSlot)item.slot] = new ItemInstance { templateId = item.templateId };
            }
            PlayerVisualCore.ResolveAppearanceFromGear(gear, catalog, null, c.classId,
                out _, out var bow, out var armed);
            var result = new InspectResult {
                player = new PublicPlayer { id = c.id, name = c.name, level = c.level, head = c.headIndex,
                    outfit = c.outfitId, playerClass = c.classId, hp = state.checkpoint.hp, bow = bow, armed = armed },
                str = a.str, vit = a.vit, intel = a.intl, agi = a.agi, mp = state.checkpoint.mp,
                chosenLevel = c.classChosenLevel, equipped = pieces.ToArray()
            };
            var stats = Read(result, catalog).stats;
            result.player.maxHp = stats.MaxHp;
            result.player.speed = stats.moveSpeedMultiplier;
            return result;
        }
#endif
    }
}
