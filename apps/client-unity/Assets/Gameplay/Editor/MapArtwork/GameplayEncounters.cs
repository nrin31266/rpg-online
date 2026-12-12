using System;
using System.Collections.Generic;
using System.Linq;
using HuyenLo.Probes.Simulation;
using UnityEngine;

namespace HuyenLo.MapArtwork.Editor
{
    // Gameplay pass on approved terrain. Reuse each original slot of the same
    // species before adding actors. The source artwork/physics exports stay immutable.
    internal static class GameplayEncounters
    {
        public static void Apply(Map01SpatialData data, string physicsPath)
        {
            if (data.mobs == null || data.mobs.Length == 0 || data.mapId == ArenaMockZoneManager.ThanhTrucVienZoneId) return;
            var terrain = MapPhysicsData.Load(physicsPath);
            var candidates = data.mobs.Where(m => m.expectedDefinitionId != "arena-141")
                .GroupBy(m => m.expectedDefinitionId).ToDictionary(g => g.Key, g => new Queue<SpatialMob>(g.OrderBy(m => m.slot)));
            var slots = new List<SpatialMob>(data.mobs);
            int index = 0;
            var additions = new List<SpatialMob>();

            // One invocation = one independent aggro group. Coordinates in local units.
            void Pack(int species, int count, float left, float right, float y)
            {
                string id = "arena-" + species;
                var pool = candidates[id];
                var sample = data.mobs.First(m => m.expectedDefinitionId == id);
                string group = data.mapId + "_" + species + "_" + ++index;
                int py = terrain.height - Mathf.RoundToInt(y * terrain.ppu);
                float min = left * terrain.ppu, max = right * terrain.ppu;
                string floor = terrain.solids.FirstOrDefault(s => s.rect[1] == py && s.rect[0] <= min && s.rect[0] + s.rect[2] >= max)?.id
                    ?? terrain.ResolvedOneWays().FirstOrDefault(e => e.y == py && e.x0 <= min && e.x1 >= max)?.id;
                if (floor == null || count < 1 || count > 5 || right - left < (count == 1 ? 1.5f : count * 1.0f))
                    throw new InvalidOperationException($"Unsupported or crowded pack {group} at {left}..{right}, {y}");
                // Append reinforcements after the established scene bindings so
                // existing slot identities remain stable across reauthoring.
                int size = count;
                float usable = Mathf.Max(0.4f, (right - left) - 0.6f);
                float spacing = size > 1 ? Mathf.Min(usable / (size - 1), size >= 3 ? 1.55f : 1.85f) : 0f;
                for (int i = 0; i < size; i++)
                {
                    SpatialMob slot;
                    if (pool.Count != 0) slot = pool.Dequeue();
                    else
                    {
                        slot = new SpatialMob { expectedDefinitionId = id, expectedLevel = sample.expectedLevel };
                        additions.Add(slot);
                    }
                    float x = (left + right) * .5f + (i - (size - 1) * .5f) * spacing;
                    slot.surface = floor;
                    slot.legacySpawnGroup = slot.placementGroup = group;
                    slot.local = new[] { x, y };
                    slot.walkLocal = new[] { left, right };
                    slot.patrolLocal = new[] { Mathf.Max(left, x - .65f), Mathf.Min(right, x + .65f) };
                }
            }

            switch (data.mapId)
            {
                case ArenaMockZoneManager.SuongHoaZoneId:
                    // Pre-AoE onboarding: strictly 1-2 mobs/pack, West pure Nam Yeu (22), East pure Suong Lang (18). Total 40.
                    Pack(53, 1, 8.5f, 11.5f, 4.5f);
                    Pack(53, 2, 14.5f, 19.5f, 3f); Pack(53, 2, 21f, 26f, 3f); Pack(53, 2, 27.5f, 32.5f, 3f); Pack(53, 2, 33.5f, 38f, 3f);
                    Pack(53, 2, 41.5f, 47f, 5.25f); Pack(53, 2, 49f, 54.5f, 5.25f); Pack(53, 2, 56.5f, 62f, 5.25f); Pack(53, 2, 64f, 70.5f, 5.25f);
                    Pack(53, 2, 45f, 51f, 7.5f); Pack(53, 2, 57f, 62.5f, 8.25f); Pack(53, 1, 64f, 68f, 8.25f);
                    Pack(178, 2, 97.5f, 103.5f, 7.5f); Pack(178, 2, 105.5f, 112f, 7.5f);
                    Pack(178, 2, 74.5f, 80f, 6f); Pack(178, 2, 81.5f, 87.5f, 6f);
                    Pack(178, 2, 92.5f, 98.5f, 4.5f); Pack(178, 2, 100.5f, 106.5f, 4.5f); Pack(178, 2, 109f, 115.5f, 4.5f);
                    Pack(178, 2, 121f, 126.5f, 7.5f); Pack(178, 2, 128f, 133f, 7.5f);
                    break;
                case ArenaMockZoneManager.TrucAnhLamZoneId:
                    // Pre-AoE forest: West pure Suong Lang (8), Center pure Truc Giap Thu (44), East pure Huyen Nhan Phong (26). Total 78.
                    Pack(178, 2, 16f, 21f, 2.25f); Pack(178, 2, 22.5f, 27.5f, 2.25f); Pack(178, 2, 29f, 34f, 2.25f); Pack(178, 2, 35f, 39.5f, 2.25f);
                    Pack(131, 2, 51f, 56.5f, 6f); Pack(131, 2, 58f, 63.5f, 6f); Pack(131, 2, 65f, 70.5f, 6f); Pack(131, 2, 72f, 77.5f, 6f);
                    Pack(131, 2, 49.5f, 55f, 9.75f); Pack(131, 2, 56.5f, 62f, 9.75f);
                    Pack(131, 2, 49f, 55f, 11.25f); Pack(131, 2, 57f, 63f, 11.25f);
                    Pack(131, 2, 86.5f, 92f, 3.75f); Pack(131, 2, 93.5f, 99f, 3.75f); Pack(131, 2, 100.5f, 105.5f, 3.75f);
                    Pack(131, 2, 97f, 102f, 9.75f); Pack(131, 2, 103f, 107.5f, 9.75f);
                    Pack(131, 2, 110.5f, 116.5f, 11.25f);
                    Pack(131, 2, 111f, 116f, 12.75f); Pack(131, 2, 116.5f, 121f, 12.75f);
                    Pack(131, 2, 118.5f, 123.5f, 7.5f); Pack(131, 2, 124f, 128.5f, 7.5f);
                    Pack(131, 1, 125f, 128.5f, 8.25f); Pack(131, 1, 125f, 128.5f, 10.5f);
                    Pack(131, 1, 129.5f, 133f, 6f); Pack(131, 1, 129.5f, 133f, 9f);
                    Pack(131, 2, 134.5f, 139f, 7.5f); Pack(131, 2, 139.5f, 144f, 7.5f);
                    Pack(134, 3, 150.5f, 156.5f, 5.25f); Pack(134, 3, 158f, 164f, 5.25f); Pack(134, 2, 165.5f, 170f, 5.25f);
                    Pack(134, 2, 161.5f, 166.5f, 10.5f); Pack(134, 2, 167f, 172f, 10.5f);
                    Pack(134, 3, 181f, 186f, 9f); Pack(134, 3, 186.5f, 191.5f, 9f);
                    Pack(134, 2, 183f, 190f, 15f);
                    Pack(134, 2, 192f, 196.5f, 13.5f); Pack(134, 2, 197f, 201.2f, 13.5f);
                    Pack(134, 2, 197.5f, 203.5f, 10.5f);
                    break;
                case ArenaMockZoneManager.BachVanNhaiZoneId:
                    // Strictly partitioned non-overlapping sectors: West (x<=68) pure Ong (34), 8u buffer, East (x>=76) pure Tac (52). Total 86.
                    Pack(134, 2, 10f, 17f, 6f); Pack(134, 1, 18.5f, 22f, 6.75f);
                    Pack(134, 3, 23.5f, 30.5f, 7.5f); Pack(134, 3, 32.5f, 39.5f, 7.5f);
                    Pack(134, 2, 41.2f, 45.8f, 8.25f); Pack(134, 3, 47.5f, 54.5f, 9f);
                    Pack(134, 2, 56.2f, 60.8f, 9.75f); Pack(134, 2, 62.5f, 68f, 10.5f);
                    Pack(134, 2, 24.5f, 28f, 9f); Pack(134, 1, 29f, 32.5f, 10.5f);
                    Pack(134, 3, 34f, 40f, 12f); Pack(134, 3, 41f, 47f, 12f);
                    Pack(134, 2, 50f, 53.5f, 10.5f); Pack(134, 2, 54.5f, 58f, 12f);
                    Pack(134, 2, 59f, 62.5f, 13.5f); Pack(134, 1, 63.5f, 67f, 15f);

                    Pack(222, 3, 76f, 82f, 12f); Pack(222, 3, 83f, 88.5f, 12f); Pack(222, 3, 89.5f, 95.5f, 12f);
                    Pack(222, 2, 96.8f, 101.2f, 10.5f); Pack(222, 2, 102.8f, 107.2f, 9f);
                    Pack(222, 4, 109.5f, 116.5f, 7.5f); Pack(222, 4, 118f, 125f, 7.5f); Pack(222, 4, 126.5f, 133.5f, 7.5f);
                    Pack(222, 2, 135.8f, 140.2f, 8.25f); Pack(222, 2, 141.8f, 146.2f, 9f);
                    Pack(222, 1, 143f, 146.5f, 10.5f); Pack(222, 1, 147.5f, 151f, 12f);
                    Pack(222, 4, 148f, 155.5f, 9.75f); Pack(222, 4, 157f, 164.5f, 9.75f);
                    Pack(222, 4, 152.5f, 162.5f, 13.5f); Pack(222, 3, 157f, 164f, 16.5f);
                    Pack(222, 3, 164.5f, 171.5f, 12.75f); Pack(222, 3, 166f, 173.5f, 9f);
                    data.props.Single(p => p.id == "SealPlacement_2").local = new[] { 89.25f, 22.5f };
                    break;
                case ArenaMockZoneManager.XichNhamCocZoneId:
                    // Strictly partitioned non-overlapping sectors: West (x<=55) pure Tac (32), 11.5u buffer, East (x>=66.5) pure Luc Si (69). Total 101.
                    Pack(222, 4, 10.5f, 17.5f, 8.25f);
                    Pack(222, 4, 22.5f, 29.5f, 7.5f); Pack(222, 4, 31f, 38f, 7.5f); Pack(222, 4, 39.5f, 46.5f, 7.5f); Pack(222, 4, 48f, 55f, 7.5f);
                    Pack(222, 4, 28.5f, 36f, 10.5f); Pack(222, 4, 38f, 45.5f, 10.5f); Pack(222, 4, 47.5f, 55f, 10.5f);

                    Pack(203, 4, 66.5f, 73f, 8.25f); Pack(203, 4, 74f, 80.2f, 8.25f);
                    Pack(203, 4, 88.5f, 95f, 6f); Pack(203, 4, 97f, 104f, 6f); Pack(203, 4, 106f, 113f, 6f); Pack(203, 4, 115f, 121.5f, 6f); Pack(203, 4, 123f, 129.5f, 6f);
                    Pack(203, 4, 97f, 102.5f, 12.75f); Pack(203, 4, 103.5f, 109f, 12.75f); Pack(203, 3, 110f, 114.8f, 12.75f);
                    Pack(203, 3, 131.5f, 136.5f, 8.25f);
                    Pack(203, 4, 138f, 144.5f, 8.25f); Pack(203, 4, 145.5f, 152f, 8.25f); Pack(203, 4, 153f, 159.5f, 8.25f);
                    Pack(203, 4, 152f, 157.5f, 11.25f); Pack(203, 4, 158.5f, 164f, 11.25f); Pack(203, 4, 165f, 170.5f, 11.25f);
                    Pack(203, 3, 184f, 190.5f, 11.25f);
                    data.props.Single(p => p.id == "SealPlacement_3").local = new[] { 181.5f, 11.25f };
                    break;
                case ArenaMockZoneManager.CoAnCamDiaZoneId:
                    // Endgame ruins: pure Dao Ve (111 = Low 39 / Mid 51 / High 21) in tight AoE clusters across every wide hall + Boss (1) = 112.
                    // Seed first 22 slots so slot 0=Low, slot 5=Mid, slot 19=High for Map07 tier kill regression while preserving Boss at slot 22.
                    Pack(218, 4, 25f, 31.5f, 15.75f);
                    Pack(218, 4, 25.5f, 31.5f, 22.5f);
                    Pack(218, 4, 33f, 39.5f, 15.75f); Pack(218, 4, 41f, 47f, 15.75f); Pack(218, 3, 78f, 83f, 13.5f);
                    Pack(218, 4, 64f, 69.5f, 28.5f);
                    Pack(218, 4, 55.5f, 61.5f, 13.5f); Pack(218, 4, 63f, 69f, 13.5f); Pack(218, 4, 70.5f, 76.5f, 13.5f);
                    Pack(218, 4, 88.5f, 94.5f, 10.5f); Pack(218, 4, 96f, 102f, 10.5f); Pack(218, 4, 103.5f, 110f, 10.5f);
                    Pack(218, 3, 9.5f, 16.5f, 18f);
                    Pack(218, 4, 33f, 39f, 22.5f); Pack(218, 4, 40.5f, 46.5f, 22.5f); Pack(218, 3, 48f, 53f, 22.5f);
                    Pack(218, 4, 55.5f, 61.5f, 21f); Pack(218, 4, 63f, 69f, 21f); Pack(218, 4, 70.5f, 76.5f, 21f); Pack(218, 3, 78f, 83f, 21f);
                    Pack(218, 4, 88.5f, 94f, 18f); Pack(218, 3, 95.5f, 100.5f, 18f); Pack(218, 2, 101.5f, 106.5f, 18f);
                    Pack(218, 3, 112.5f, 119f, 21f); Pack(218, 3, 121f, 127.5f, 21f); Pack(218, 3, 129.5f, 136.5f, 21f);
                    Pack(218, 4, 71f, 76.5f, 28.5f); Pack(218, 3, 78f, 83f, 28.5f);
                    Pack(218, 4, 88f, 93.5f, 25.5f); Pack(218, 3, 95f, 100.5f, 25.5f); Pack(218, 3, 102f, 107f, 25.5f);
                    var bossSlot = slots.Single(m => m.expectedDefinitionId == "arena-141");
                    bossSlot.local = new[] { 167.25f, 15.75f };
                    bossSlot.walkLocal = new[] { 154.0f, 180.5f };
                    bossSlot.patrolLocal = new[] { 162.25f, 172.25f };
                    break;
                default: return;
            }
            if (candidates.Values.Any(q => q.Count != 0)) throw new InvalidOperationException("Existing actor left unassigned");
            foreach (var slot in additions)
            {
                slot.slot = slots.Count;
                slot.marker = data.mapId + "_extra_" + slot.slot;
                slots.Add(slot);
            }
            data.mobs = slots.ToArray();
        }
    }
}
