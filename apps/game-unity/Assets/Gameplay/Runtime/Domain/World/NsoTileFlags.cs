using System;

namespace HuyenLo.Gameplay.Domain
{
    /// <summary>
    /// Bitflags matching NSO TileMap.java collision and visual layer semantics across atlases 1..4.
    /// </summary>
    [Flags]
    public enum NsoTileType
    {
        None = 0,
        Top = 2,
        Left = 4,
        Right = 8,
        Tree = 16,
        WaterFall = 32,
        WaterFlow = 64,
        TopFall = 128,
        OutSide = 256,
        SolidGround = 512,
        Bottom = 1024,
        Die = 2048,
        UnderWater = 4096,
        Bridge = 8192
    }

    /// <summary>
    /// Pure-C# NSO 4-face tile classifier and background underlay resolver shared by Client and Dedicated Server.
    /// Ported faithfully from research/SRC NSOACE FIX/TileMap.java and art-source/references/nso/tools/map_reference.py.
    /// </summary>
    public static class NsoTileFlags
    {
        public static NsoTileType GetFlags(int tileId, int tileNumber)
        {
            if (tileNumber <= 0)
                return NsoTileType.None;

            var flags = NsoTileType.None;

            switch (tileId)
            {
                case 1:
                    switch (tileNumber)
                    {
                        case 1: case 2: case 3: case 4: case 5: case 6:
                        case 7: case 36: case 37: case 54: case 91:
                        case 92: case 93: case 94: case 73: case 74:
                        case 97: case 98: case 116: case 117: case 118:
                        case 120: case 61:
                            flags |= NsoTileType.Top;
                            break;
                    }

                    switch (tileNumber)
                    {
                        case 2: case 3: case 4: case 5: case 6: case 20:
                        case 21: case 22: case 23: case 36: case 37:
                        case 38: case 39: case 61:
                            flags |= NsoTileType.SolidGround;
                            break;
                    }

                    switch (tileNumber)
                    {
                        case 8: case 9: case 10: case 12: case 13: case 14: case 30:
                            flags |= NsoTileType.Tree;
                            break;
                    }

                    if (tileNumber == 17) flags |= NsoTileType.WaterFall;
                    if (tileNumber == 18) flags |= NsoTileType.TopFall;
                    if (tileNumber is 37 or 38 or 61) flags |= NsoTileType.Left;
                    if (tileNumber is 36 or 39 or 61) flags |= NsoTileType.Right;
                    if (tileNumber == 19) flags |= NsoTileType.WaterFlow;
                    if (tileNumber == 35) flags |= NsoTileType.UnderWater;
                    if (tileNumber == 7) flags |= NsoTileType.Bridge;
                    if (tileNumber is 32 or 33 or 34) flags |= NsoTileType.OutSide;
                    break;

                case 2:
                    switch (tileNumber)
                    {
                        case 1: case 2: case 3: case 4: case 5: case 6:
                        case 7: case 36: case 37: case 54: case 61: case 73:
                        case 76: case 77: case 78: case 79: case 82:
                        case 83: case 98: case 99: case 100: case 102: case 103:
                        case 108: case 109: case 110: case 112: case 113: case 116:
                        case 117: case 125: case 126: case 127: case 129: case 130:
                            flags |= NsoTileType.Top;
                            break;
                    }

                    switch (tileNumber)
                    {
                        case 1: case 3: case 4: case 5: case 6: case 20:
                        case 21: case 22: case 23: case 36: case 37:
                        case 38: case 39: case 55: case 109: case 111:
                        case 112: case 113: case 114: case 115: case 116:
                        case 127: case 129: case 130:
                            flags |= NsoTileType.SolidGround;
                            break;
                    }

                    switch (tileNumber)
                    {
                        case 8: case 9: case 10: case 12: case 13: case 14: case 30: case 135:
                            flags |= NsoTileType.Tree;
                            break;
                    }

                    if (tileNumber == 17) flags |= NsoTileType.WaterFall;
                    if (tileNumber == 18) flags |= NsoTileType.TopFall;
                    if (tileNumber is 61 or 37 or 38 or 127 or 130 or 131) flags |= NsoTileType.Left;
                    if (tileNumber is 61 or 36 or 39 or 127 or 129 or 132) flags |= NsoTileType.Right;
                    if (tileNumber is 19 or 134) flags |= NsoTileType.WaterFlow;
                    if (tileNumber == 35) flags |= NsoTileType.UnderWater;
                    if (tileNumber == 7) flags |= NsoTileType.Bridge;
                    if (tileNumber is 32 or 33 or 34) flags |= NsoTileType.OutSide;
                    if (tileNumber is 61 or 127) flags |= NsoTileType.Bottom;
                    break;

                case 3:
                    switch (tileNumber)
                    {
                        case 1: case 2: case 3: case 4: case 5: case 6:
                        case 7: case 11: case 14: case 17: case 43: case 51:
                        case 63: case 65: case 67: case 68: case 71:
                        case 72: case 83: case 84: case 85: case 87: case 91:
                        case 94: case 97: case 98: case 106: case 107: case 111:
                        case 113: case 117: case 118: case 119: case 125: case 126:
                        case 129: case 130: case 131: case 133: case 136: case 138:
                        case 139: case 142:
                            flags |= NsoTileType.Top;
                            break;
                    }

                    switch (tileNumber)
                    {
                        case 124: case 116: case 123: case 44: case 12:
                        case 15: case 16: case 45: case 10: case 9:
                            flags |= NsoTileType.SolidGround;
                            break;
                    }

                    if (tileNumber == 23) flags |= NsoTileType.WaterFall;
                    if (tileNumber == 24) flags |= NsoTileType.TopFall;
                    if (tileNumber is 6 or 15 or 51 or 95 or 97 or 106 or 111 or 123 or 125 or 138 or 140)
                        flags |= NsoTileType.Left;
                    if (tileNumber is 7 or 16 or 51 or 96 or 98 or 107 or 111 or 124 or 126 or 139 or 141)
                        flags |= NsoTileType.Right;
                    if (tileNumber == 25) flags |= NsoTileType.WaterFlow;
                    if (tileNumber == 34) flags |= NsoTileType.UnderWater;
                    if (tileNumber is 17 or 136 or 142) flags |= NsoTileType.Bridge;
                    if (tileNumber is 33 or 103 or 104 or 105 or 26) flags |= NsoTileType.OutSide;
                    if (tileNumber is 51 or 111 or 68) flags |= NsoTileType.Bottom;
                    if (tileNumber is 82 or 110 or 143) flags |= NsoTileType.Die;
                    break;

                case 4:
                    switch (tileNumber)
                    {
                        case 1: case 2: case 3: case 4: case 5: case 6:
                        case 9: case 10: case 79: case 80: case 13:
                        case 14: case 43: case 44: case 45: case 50:
                            flags |= NsoTileType.Top;
                            break;
                    }

                    // Atlas 4 sandstone body fill / pillars beneath solid masonry floors
                    switch (tileNumber)
                    {
                        case 11: case 12: case 15: case 16: case 17: case 18:
                        case 19: case 20: case 21: case 22: case 23:
                        case 56: case 57: case 58: case 59: case 60: case 61:
                            flags |= NsoTileType.SolidGround;
                            break;
                    }

                    if (tileNumber is 9 or 11) flags |= NsoTileType.Left;
                    if (tileNumber is 10 or 12) flags |= NsoTileType.Right;
                    if (tileNumber is 13 or 14) flags |= NsoTileType.Bridge;
                    if (tileNumber is 76 or 77) flags |= NsoTileType.WaterFlow;
                    if (tileNumber == 78) flags |= NsoTileType.SolidGround;
                    break;
            }

            return flags;
        }

        public static bool Has(NsoTileType flags, NsoTileType bit) => (flags & bit) == bit;

        public static bool IsSnowTileInAtlas3(int tileNumber)
            => tileNumber > 0 && tileNumber <= 102 && tileNumber != 82;

        public static bool IsLavaTile(int tileId, int tileNumber)
            => tileId == 3 && tileNumber is 110 or 143;

        public static bool IsWaterFallTile(int tileId, int tileNumber)
        {
            var f = GetFlags(tileId, tileNumber);
            return Has(f, NsoTileType.WaterFall) || Has(f, NsoTileType.TopFall);
        }

        public static bool IsWaterSurfaceTile(int tileId, int tileNumber)
            => Has(GetFlags(tileId, tileNumber), NsoTileType.WaterFlow);

        public static bool IsWaterBodyTile(int tileId, int tileNumber)
            => Has(GetFlags(tileId, tileNumber), NsoTileType.UnderWater);

        public static bool IsBackgroundSceneryTile(int tileId, int tileNumber)
        {
            if (tileNumber <= 0) return false;
            var f = GetFlags(tileId, tileNumber);
            if (Has(f, NsoTileType.Tree)) return true;

            switch (tileId)
            {
                case 1:
                    return tileNumber is (>= 8 and <= 16) or (>= 24 and <= 31) or (>= 40 and <= 53) or (>= 55 and <= 60);
                case 2:
                    // Pillars, lanterns, screens, trees, arches, window lattices that sit behind player walk lanes
                    return tileNumber is (>= 8 and <= 16) or (>= 24 and <= 31) or (>= 40 and <= 53) or 55 or 135;
                case 3:
                    // Stalactites, hanging vines, background stone columns
                    return tileNumber is (>= 103 and <= 105) or 108 or 109 or (>= 120 and <= 122) or 132 or 134 or 135 or 137;
                case 4:
                    // Ruined arches, windows, ladder struts, foliage
                    return tileNumber is 7 or 8 or (>= 24 and <= 42) or (>= 51 and <= 55);
                default:
                    return false;
            }
        }

        /// <summary>
        /// Computes full support and background fill tiles for every cell, matching NSO map_reference.probe_base_tiles
        /// so waterfalls, water surfaces, and pier posts always have clean backing tiles without seams or black holes.
        /// </summary>
        public static int[] ComputeBaseTiles(int tileId, int[] cells, int width)
        {
            if (cells == null || cells.Length == 0 || width <= 0)
                return Array.Empty<int>();

            int count = cells.Length;
            var supports = new bool[count];
            for (int i = 0; i < count; i++)
            {
                int n = cells[i];
                var f = GetFlags(tileId, n);
                bool isSupport = Has(f, NsoTileType.SolidGround);
                bool inheritedWater = tileId is 1 or 2 or 3 && Has(f, NsoTileType.WaterFlow) && i >= width && supports[i - width];
                supports[i] = isSupport || inheritedWater;
            }

            var result = new int[count];
            for (int i = 0; i < count; i++)
            {
                int n = cells[i];
                var f = GetFlags(tileId, n);
                if (Has(f, NsoTileType.OutSide))
                {
                    result[i] = 0;
                    continue;
                }

                int above = i >= width ? cells[i - width] : 0;

                if (tileId == 4 && Has(f, NsoTileType.WaterFlow))
                {
                    if (above is 16 or 19 or 23) result[i] = 18;
                    else if (above == 6) result[i] = 8;
                    else if (above is 45 or 53 or 52) result[i] = 57;
                    else result[i] = above is 25 or 24 or 21 or 22 or 20 or 13 or 14 ? 0 : above;
                    continue;
                }

                if (tileId == 2 && n == 134)
                {
                    result[i] = 133;
                    continue;
                }

                bool waterSurfOrBody = Has(f, NsoTileType.WaterFlow) || Has(f, NsoTileType.UnderWater);
                if (waterSurfOrBody && i >= width && supports[i - width])
                {
                    if (tileId == 1) { result[i] = 22; continue; }
                    if (tileId == 2)
                    {
                        if (above == 55) { result[i] = 55; continue; }
                        if (above is not (19 or 35))
                        {
                            result[i] = above < 40 ? 22 : 111;
                            continue;
                        }
                        int twoAbove = i >= 2 * width ? cells[i - 2 * width] : 1000;
                        result[i] = twoAbove == 55 ? 55 : (twoAbove < 40 ? 22 : twoAbove + 1);
                        continue;
                    }
                    if (tileId == 3)
                    {
                        if (above == 25)
                            above = i >= 2 * width ? cells[i - 2 * width] : 1000;
                        result[i] = above == 45 ? 44 : above;
                        continue;
                    }
                }

                result[i] = n;
            }

            if (tileId == 2)
            {
                for (int i = width; i < count; i++)
                {
                    var f = GetFlags(tileId, cells[i]);
                    if ((Has(f, NsoTileType.WaterFlow) || Has(f, NsoTileType.UnderWater)) &&
                        (result[i - width] is 55 or 101))
                    {
                        result[i] = 55;
                    }
                }
            }

            return result;
        }
    }
}
