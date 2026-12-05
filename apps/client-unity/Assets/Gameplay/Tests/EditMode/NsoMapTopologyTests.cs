using System.Linq;
using HuyenLo.Gameplay.Domain;
using NUnit.Framework;

namespace HuyenLo.Gameplay.Domain.Tests
{
    public sealed class NsoMapTopologyTests
    {
        [Test]
        public void GetFlags_CoversAllFourNsoAtlasesAndVolcanicLavaWithoutSnow()
        {
            // Atlas 1 (Bamboo): 4-face cliff + waterfall + bridge
            var a1TopLeft = NsoTileFlags.GetFlags(1, 37);
            Assert.IsTrue(NsoTileFlags.Has(a1TopLeft, NsoTileType.Top));
            Assert.IsTrue(NsoTileFlags.Has(a1TopLeft, NsoTileType.Left));
            Assert.IsTrue(NsoTileFlags.Has(a1TopLeft, NsoTileType.SolidGround));
            Assert.IsTrue(NsoTileFlags.Has(NsoTileFlags.GetFlags(1, 7), NsoTileType.Bridge));
            Assert.IsTrue(NsoTileFlags.Has(NsoTileFlags.GetFlags(1, 17), NsoTileType.WaterFall));

            // Atlas 2 (Majo): 4-face ledge + waterflow 134
            var a2Corner = NsoTileFlags.GetFlags(2, 127);
            Assert.IsTrue(NsoTileFlags.Has(a2Corner, NsoTileType.Top));
            Assert.IsTrue(NsoTileFlags.Has(a2Corner, NsoTileType.Left));
            Assert.IsTrue(NsoTileFlags.Has(a2Corner, NsoTileType.Right));
            Assert.IsTrue(NsoTileFlags.Has(NsoTileFlags.GetFlags(2, 134), NsoTileType.WaterFlow));

            // Atlas 3 (Volcano subset): lava #110/#143, volcanic bridge #136/#142, stone walls #106/#107/#111/#123/#124
            Assert.IsTrue(NsoTileFlags.IsLavaTile(3, 110));
            Assert.IsTrue(NsoTileFlags.IsLavaTile(3, 143));
            Assert.IsTrue(NsoTileFlags.Has(NsoTileFlags.GetFlags(3, 110), NsoTileType.Die));
            Assert.IsTrue(NsoTileFlags.Has(NsoTileFlags.GetFlags(3, 136), NsoTileType.Bridge));
            Assert.IsTrue(NsoTileFlags.Has(NsoTileFlags.GetFlags(3, 106), NsoTileType.Left));
            Assert.IsTrue(NsoTileFlags.Has(NsoTileFlags.GetFlags(3, 107), NsoTileType.Right));
            Assert.IsTrue(NsoTileFlags.IsSnowTileInAtlas3(12));
            Assert.IsFalse(NsoTileFlags.IsSnowTileInAtlas3(110));
            Assert.IsFalse(NsoTileFlags.IsSnowTileInAtlas3(143));

            // Atlas 4 (Ruins): floor, left/right sandstone corners, bridge, swamp water
            Assert.IsTrue(NsoTileFlags.Has(NsoTileFlags.GetFlags(4, 9), NsoTileType.Top | NsoTileType.Left));
            Assert.IsTrue(NsoTileFlags.Has(NsoTileFlags.GetFlags(4, 10), NsoTileType.Top | NsoTileType.Right));
            Assert.IsTrue(NsoTileFlags.Has(NsoTileFlags.GetFlags(4, 13), NsoTileType.Bridge));
            Assert.IsTrue(NsoTileFlags.Has(NsoTileFlags.GetFlags(4, 76), NsoTileType.WaterFlow));
        }

        [Test]
        public void ExtractColliders_ProducesZeroGapFloorSuspendedDeckValidationAndSealedWalls()
        {
            const int w = 12;
            const int h = 8;
            var cells = new int[w * h];
            for (int x = 0; x < w; x++)
            {
                // bottom 2 rows earth (22), row 2 grass top (3) => walkable terrace at y = 2.25u, top frame (row h-1) ignored
                cells[(h - 1) * w + x] = 22;
                cells[(h - 2) * w + x] = 22;
                cells[(h - 3) * w + x] = 3;
                cells[0 * w + x] = 3;
            }
            // Pond in columns 3..5 AND retaining-bank moat in columns 8..9 at rowFromBottom = 2 (NSO #028 style: 22 above 19)
            cells[(h - 3) * w + 3] = 19;
            cells[(h - 3) * w + 4] = 19;
            cells[(h - 3) * w + 5] = 19;
            cells[(h - 2) * w + 8] = 22;
            cells[(h - 4) * w + 8] = 22;
            cells[(h - 3) * w + 8] = 19;
            cells[(h - 2) * w + 9] = 22;
            cells[(h - 4) * w + 9] = 22;
            cells[(h - 3) * w + 9] = 19;
            // Suspended deck 3 tiles above ground (rowFromBottom = 6, valid >= 2 above row 3)
            var map = new ZoneMapMatrixData
            {
                zoneId = "test_zone",
                tileId = 2,
                width = w,
                height = h,
                cells = cells,
                closedLeftWall = true,
                closedRightWall = true,
                suspendedDecks = new[]
                {
                    new SuspendedDeckSpec { id = "ValidDeck", xStart = 3, xEnd = 6, rowFromBottom = 6, topTileId = 98, ropeRowTop = 7 },
                    new SuspendedDeckSpec { id = "LowDeck", xStart = 7, xEnd = 9, rowFromBottom = 3, topTileId = 98, ropeRowTop = 7 }
                }
            };

            var plan = ZoneMatrixTopology.ExtractColliders(map);
            Assert.IsTrue(plan.spans.Any(s => s.category == "Bedrock" && s.width >= w * ZoneMatrixTopology.TileSize));
            Assert.IsTrue(plan.spans.Any(s => s.category == "OneWayTop" && s.name == "NsoTop_2_0_2"));
            Assert.IsFalse(plan.spans.Any(s => s.name.StartsWith($"NsoTop_{h - 1}_")), "Outer top border row must not generate a walkable roof collider");
            Assert.IsTrue(plan.spans.Any(s => s.category == "WallLeft" && s.name == "BoundaryWall_West"));
            Assert.IsTrue(plan.spans.Any(s => s.category == "WallRight" && s.name == "BoundaryWall_East"));
            Assert.IsTrue(plan.spans.Any(s => s.category == "SuspendedDeck" && s.name == "ValidDeck" && s.oneWay));
            Assert.IsTrue(plan.warnings.Any(msg => msg.Contains("LowDeck")));

            // Verify exposed interior cliff faces (37/38 Left, 36/39 Right) generate solid horizontal walls without affecting OneWayTop
            var cliffCells = new int[w * h];
            for (int x = 0; x < w; x++) cliffCells[(h - 1) * w + x] = 22;
            for (int x = 4; x <= 7; x++)
            {
                cliffCells[(h - 2) * w + x] = x == 4 ? 38 : x == 7 ? 39 : 22;
                cliffCells[(h - 3) * w + x] = x == 4 ? 37 : x == 7 ? 36 : 3;
            }
            var cliffMap = new ZoneMapMatrixData { zoneId = "cliff_test", tileId = 1, width = w, height = h, cells = cliffCells };
            var cliffPlan = ZoneMatrixTopology.ExtractColliders(cliffMap);
            Assert.IsTrue(cliffPlan.spans.Any(s => s.category == "WallLeft" && !s.oneWay && s.name.StartsWith("NsoLeftWall_4_")));
            Assert.IsTrue(cliffPlan.spans.Any(s => s.category == "WallRight" && !s.oneWay && s.name.StartsWith("NsoRightWall_7_")));

            var waters = ZoneMatrixTopology.ExtractWaterSpans(map);
            Assert.AreEqual(2, waters.Count);
            Assert.AreEqual(3, waters[0].xStart);
            Assert.AreEqual(5, waters[0].xEnd);
            Assert.AreEqual(2, waters[0].surfaceRowFromBottom);
            Assert.AreEqual(2, waters[0].riverBedRowFromBottom);
            Assert.AreEqual(8, waters[1].xStart);
            Assert.AreEqual(9, waters[1].xEnd);
            Assert.IsTrue(plan.spans.Any(s => s.category == "WaterBed" && s.name == "WaterBed_2_3_5" && s.oneWay),
                "Submerging in padded water moat must land on WaterBed at riverBedRowFromBottom rather than dropping to bedrock");
        }

        [Test]
        public void ExtractColliders_EmitsMergedCeilingAndOuterWallsOnlyForAtlas3StoneBlocks()
        {
            const int w = 10;
            const int h = 8;
            var cells = new int[w * h];
            // Bedrock at rb=0, horizontal 111 beam across cols 3..6 at rb=4, plus a vertical pillar at col 5 rb=3
            for (int x = 0; x < w; x++) cells[(h - 1) * w + x] = 111;
            for (int x = 3; x <= 6; x++) cells[(h - 1 - 4) * w + x] = 111;
            cells[(h - 1 - 3) * w + 5] = 111;

            var map = new ZoneMapMatrixData { zoneId = "cavern_test", tileId = 3, width = w, height = h, cells = cells };
            var plan = ZoneMatrixTopology.ExtractColliders(map);

            // Exposed ceilings at rb=4 should only cover cols 3..4 and col 6 (skipped where pillar col 5 supports underneath at rb=3)
            Assert.IsTrue(plan.spans.Any(s => s.category == "Ceiling" && !s.oneWay && s.name == "NsoCeiling_4_3_4"));
            Assert.IsTrue(plan.spans.Any(s => s.category == "Ceiling" && !s.oneWay && s.name == "NsoCeiling_4_6_6"));
            Assert.IsTrue(plan.spans.Any(s => s.category == "Ceiling" && !s.oneWay && s.name == "NsoCeiling_3_5_5"));
            // Outer horizontal beam ends emit WallLeft on col 3 and WallRight on col 6, with NO internal walls at cols 4 or 5
            Assert.IsTrue(plan.spans.Any(s => s.category == "WallLeft" && s.name.StartsWith("NsoLeftWall_3_")));
            Assert.IsTrue(plan.spans.Any(s => s.category == "WallRight" && s.name.StartsWith("NsoRightWall_6_")));
            Assert.IsFalse(plan.spans.Any(s => s.name.StartsWith("NsoLeftWall_4_") || s.name.StartsWith("NsoRightWall_4_")));
            // Col 5 at rb=3 is covered directly above by 111 at rb=4, so OneWayTop at rb=3 must be suppressed
            Assert.IsFalse(plan.spans.Any(s => s.category == "OneWayTop" && s.name.StartsWith("NsoTop_3_")));
        }
    }
}
