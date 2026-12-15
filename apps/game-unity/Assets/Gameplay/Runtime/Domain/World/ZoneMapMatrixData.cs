using System;
using System.Collections.Generic;

namespace HuyenLo.Gameplay.Domain
{
    /// <summary>
    /// Pure-C# data contract for an NSO-matrix-backed zone shared by Unity Client and Dedicated Server.
    /// Cells are stored in NSO native row-major top-down order: index = rowFromTop * width + col.
    /// </summary>
    [Serializable]
    public sealed class ZoneMapMatrixData
    {
        public string zoneId;
        public string displayName;
        public string sourceReference;
        public int tileId = 1;
        public int width;
        public int height;
        public int[] cells;
        public int[] baseCells;
        public int[] foregroundCells;
        public bool closedLeftWall;
        public bool closedRightWall;
        public string backdropStyle = "bamboo";
        public float defaultSpawnX;
        public float defaultSpawnY;
        public int cameraMaxRow = -1;
        public SuspendedDeckSpec[] suspendedDecks;
        public BridgeSpec[] bridges;
        public SolidWallSpec[] solidWalls;
        public RoofWalkableSpec[] roofWalkables;
        public WaterZoneSpec[] waterZones;
        public PropSpec[] props;
        public NsoObjectPlacement[] objects;
        public ZoneExitSpec[] exits;
        public ZoneNpcSpec[] npcs;
        public MobPocketSpec[] mobPockets;
        public ZoneInteractableSpec[] interactables;

        public int GetCellTopDown(int x, int rowFromTop)
        {
            if (cells == null || x < 0 || x >= width || rowFromTop < 0 || rowFromTop >= height)
                return 0;
            return cells[rowFromTop * width + x];
        }

        public int GetCellBottomUp(int x, int rowFromBottom)
        {
            int rowFromTop = height - 1 - rowFromBottom;
            return GetCellTopDown(x, rowFromTop);
        }

        public static int GetBaseCellBottomUp(ZoneMapMatrixData map, int x, int rowFromBottom)
        {
            if (map?.baseCells == null || x < 0 || x >= map.width || rowFromBottom < 0 || rowFromBottom >= map.height)
                return 0;
            int rowFromTop = map.height - 1 - rowFromBottom;
            return map.baseCells[rowFromTop * map.width + x];
        }

        public static int GetForegroundCellBottomUp(ZoneMapMatrixData map, int x, int rowFromBottom)
        {
            if (map?.foregroundCells == null || x < 0 || x >= map.width || rowFromBottom < 0 || rowFromBottom >= map.height)
                return 0;
            int rowFromTop = map.height - 1 - rowFromBottom;
            return map.foregroundCells[rowFromTop * map.width + x];
        }
    }

    [Serializable]
    public sealed class SuspendedDeckSpec
    {
        public string id;
        public int xStart;
        public int xEnd;
        public int rowFromBottom;
        public int topTileId;
        public int ropeRowTop = -1;
    }

    [Serializable]
    public sealed class BridgeSpec
    {
        public string id;
        public int xStart;
        public int xEnd;
        public int rowFromBottom;
        public int plankTileId;
        public bool createBridgeObject = true;
    }

    [Serializable]
    public sealed class SolidWallSpec
    {
        public string id;
        public int xStart;
        public int xEnd;
        public int yStart;
        public int yEnd;
        public bool blockLeft = true;
        public bool blockRight = true;
    }

    [Serializable]
    public sealed class RoofWalkableSpec
    {
        public string id;
        public int xStart;
        public int xEnd;
        public int rowFromBottom;
    }

    [Serializable]
    public sealed class WaterZoneSpec
    {
        public string id;
        public int xStart;
        public int xEnd;
        public int surfaceRowFromBottom;
        public int riverBedRowFromBottom;
        public bool isLava;
    }

    [Serializable]
    public sealed class PropSpec
    {
        public string id;
        public string spriteKey;
        public float x;
        public float y;
        public int sortingOrder = -10;
        public float scale = 1f;
        public bool flipX;
        public string tintHex;
    }

    [Serializable]
    public sealed class NsoObjectPlacement
    {
        public string layer; // "behind", "betwen", "front"
        public int id;
        public int x;
        public int y;
    }

    [Serializable]
    public sealed class WaterSpan
    {
        public string id;
        public int xStart;
        public int xEnd;
        public int surfaceRowFromBottom;
        public int riverBedRowFromBottom;
    }

    [Serializable]
    public sealed class ZoneExitSpec
    {
        public string id;
        public string label;
        public float x;
        public float y;
        public string destinationZoneId;
        public float destinationX;
        public float destinationY;
        public string side; // "left" or "right"
    }

    [Serializable]
    public sealed class ZoneNpcSpec
    {
        public string npcId;
        public float x;
        public float y;
    }

    [Serializable]
    public sealed class MobPocketSpec
    {
        public string name;
        public int mobTemplateId;
        public int count;
        public float minX;
        public float maxX;
        public float y;
        public bool fixedAppearance;
        public bool linhBien;
    }

    [Serializable]
    public sealed class ZoneInteractableSpec
    {
        public string id;
        public string kind; // "SafeAnchor", "QuestProp", "BossGate", "SealPlacement"
        public string label;
        public float x;
        public float y;
        public string questPropId;
        public int visualStyle; // 0=auto, 1=signpost, 2=supply, 3=seal, 4=gate
    }

    public sealed class ZoneColliderSpan
    {
        public string name;
        public float centerX;
        public float centerY;
        public float width;
        public float height;
        public bool oneWay;
        public string category; // "Floor", "OneWayTop", "Bridge", "SuspendedDeck", "WallLeft", "WallRight", "Roof", "Bedrock"
    }

    public sealed class ZoneColliderPlan
    {
        public readonly List<ZoneColliderSpan> spans = new List<ZoneColliderSpan>();
        public readonly List<string> warnings = new List<string>();
    }

    /// <summary>
    /// Extracts zero-gap physics collider spans from a ZoneMapMatrixData using NSO 4-face tile flags.
    /// Deterministic across Unity Client and Dedicated Server.
    /// </summary>
    public static class ZoneMatrixTopology
    {
        public const float TileSize = 0.75f;

        public static ZoneColliderPlan ExtractColliders(ZoneMapMatrixData map, float tileSize = TileSize)
        {
            var plan = new ZoneColliderPlan();
            if (map == null || map.cells == null || map.width <= 0 || map.height <= 0)
                return plan;

            int w = map.width;
            int h = map.height;

            // 1. Always emit solid bedrock across the map base (y = -0.50..0.75u) so actors never fall through row 0
            plan.spans.Add(new ZoneColliderSpan
            {
                name = "SolidBedrock",
                centerX = w * tileSize * 0.5f,
                centerY = 0.125f,
                width = w * tileSize + 0.50f,
                height = 1.25f,
                oneWay = false,
                category = "Bedrock"
            });

            var explicitWallMask = new bool[w, h];
            if (map.solidWalls != null)
            {
                foreach (var sw in map.solidWalls)
                {
                    if (sw == null) continue;
                    int x0 = Math.Max(0, sw.xStart);
                    int x1 = Math.Min(w - 1, sw.xEnd);
                    int y0 = Math.Max(0, sw.yStart);
                    int y1 = Math.Min(h - 1, sw.yEnd);
                    for (int x = x0; x <= x1; x++)
                        for (int y = y0; y <= y1; y++)
                            explicitWallMask[x, y] = true;
                }
            }

            // 2. Emit outer boundary walls aligned to NSO's cropped playable boundary ([tileSize .. (w - 1) * tileSize])
            if (map.closedLeftWall)
            {
                plan.spans.Add(new ZoneColliderSpan
                {
                    name = "BoundaryWall_West",
                    centerX = tileSize - 0.25f,
                    centerY = h * tileSize * 0.5f,
                    width = 0.50f,
                    height = h * tileSize + 4f,
                    oneWay = false,
                    category = "WallLeft"
                });
            }
            if (map.closedRightWall)
            {
                plan.spans.Add(new ZoneColliderSpan
                {
                    name = "BoundaryWall_East",
                    centerX = (w - 1) * tileSize + 0.25f,
                    centerY = h * tileSize * 0.5f,
                    width = 0.50f,
                    height = h * tileSize + 4f,
                    oneWay = false,
                    category = "WallRight"
                });
            }

            if (map.solidWalls != null)
            {
                foreach (var sw in map.solidWalls)
                {
                    if (sw == null) continue;
                    int x0 = Math.Max(0, sw.xStart);
                    int x1 = Math.Min(w - 1, sw.xEnd);
                    int y0 = Math.Max(0, sw.yStart);
                    int y1 = Math.Min(h - 1, sw.yEnd);
                    if (x1 < x0 || y1 < y0) continue;

                    float cx = (x0 + x1 + 1) * 0.5f * tileSize;
                    float cy = (y0 + y1 + 1) * 0.5f * tileSize - 0.03f;
                    float cw = (x1 - x0 + 1) * tileSize;
                    float ch = (y1 - y0 + 1) * tileSize - 0.06f;
                    if (ch > 0.05f)
                    {
                        plan.spans.Add(new ZoneColliderSpan
                        {
                            name = string.IsNullOrEmpty(sw.id) ? $"SolidCliff_{x0}_{y0}" : sw.id,
                            centerX = cx,
                            centerY = cy,
                            width = cw,
                            height = ch,
                            oneWay = false,
                            category = sw.blockLeft ? "WallLeft" : "WallRight"
                        });
                    }
                    if (y1 < h - 1)
                    {
                        plan.spans.Add(new ZoneColliderSpan
                        {
                            name = $"{(string.IsNullOrEmpty(sw.id) ? $"SolidCliff_{x0}_{y0}" : sw.id)}_Top",
                            centerX = cx,
                            centerY = (y1 + 1) * tileSize - 0.08f,
                            width = cw + 0.06f,
                            height = 0.16f,
                            oneWay = true,
                            category = "OneWayTop"
                        });
                    }
                }
            }

            // 2b. Emit vertically-merged horizontal cliff-face walls matching NSO TileMap.java T_LEFT / T_RIGHT
            bool IsSolidBlockingTile(int tileId, int tile)
            {
                if (tile <= 0) return false;
                var tf = NsoTileFlags.GetFlags(tileId, tile);
                return NsoTileFlags.Has(tf, NsoTileType.SolidGround) || NsoTileFlags.Has(tf, NsoTileType.Bottom);
            }

            bool IsExposedCliffSide(int x, int rb, bool leftSide)
            {
                int tile = map.GetCellBottomUp(x, rb);
                if (tile <= 0) return false;
                var f = NsoTileFlags.GetFlags(map.tileId, tile);
                if (!NsoTileFlags.Has(f, leftSide ? NsoTileType.Left : NsoTileType.Right))
                    return false;
                int neighborX = leftSide ? x - 1 : x + 1;
                if (neighborX < 0 || neighborX >= w) return false;
                int neighborTile = map.GetCellBottomUp(neighborX, rb);
                if (IsSolidBlockingTile(map.tileId, neighborTile))
                    return false;
                return !explicitWallMask[x, rb];
            }

            for (int x = 1; x < w - 1; x++)
            {
                for (int sideIdx = 0; sideIdx < 2; sideIdx++)
                {
                    bool leftSide = sideIdx == 0;
                    int runStart = -1;
                    for (int rb = 1; rb <= h - 1; rb++)
                    {
                        bool hit = rb < h - 1 && IsExposedCliffSide(x, rb, leftSide);
                        if (hit && runStart < 0)
                        {
                            runStart = rb;
                        }
                        else if (!hit && runStart >= 0)
                        {
                            int ry1 = rb - 1;
                            // Inset top edge below OneWayTop surface so horizontal walking over cliff crests never snags.
                            float yBot = runStart * tileSize + 0.02f;
                            float yTop = (ry1 + 1) * tileSize - 0.08f;
                            float ch = yTop - yBot;
                            if (ch > 0.05f)
                            {
                                plan.spans.Add(new ZoneColliderSpan
                                {
                                    name = $"Nso{(leftSide ? "Left" : "Right")}Wall_{x}_{runStart}_{ry1}",
                                    centerX = leftSide ? x * tileSize + 0.025f : (x + 1) * tileSize - 0.025f,
                                    centerY = (yBot + yTop) * 0.5f,
                                    width = 0.05f,
                                    height = ch,
                                    oneWay = false,
                                    category = leftSide ? "WallLeft" : "WallRight"
                                });
                            }
                            runStart = -1;
                        }
                    }
                }
            }

            // 2c. Emit merged solid T_BOTTOM ceilings for overhanging cave/platform soffits exposed from below
            for (int rb = 1; rb < h - 1; rb++)
            {
                int runStart = -1;
                for (int x = 1; x <= w - 1; x++)
                {
                    bool isExposedBottom = false;
                    if (x < w - 1)
                    {
                        int tile = map.GetCellBottomUp(x, rb);
                        var f = NsoTileFlags.GetFlags(map.tileId, tile);
                        bool hasBottom = NsoTileFlags.Has(f, NsoTileType.Bottom);
                        int belowTile = map.GetCellBottomUp(x, rb - 1);
                        isExposedBottom = hasBottom && !explicitWallMask[x, rb] && !IsSolidBlockingTile(map.tileId, belowTile);
                    }

                    if (isExposedBottom && runStart < 0)
                    {
                        runStart = x;
                    }
                    else if (!isExposedBottom && runStart >= 0)
                    {
                        int rx1 = x - 1;
                        float cw = Math.Max(0.05f, (rx1 - runStart + 1) * tileSize - 0.04f);
                        plan.spans.Add(new ZoneColliderSpan
                        {
                            name = $"NsoCeiling_{rb}_{runStart}_{rx1}",
                            centerX = (runStart + rx1 + 1) * 0.5f * tileSize,
                            centerY = rb * tileSize + 0.07f,
                            width = cw,
                            height = 0.14f,
                            oneWay = false,
                            category = "Ceiling"
                        });
                        runStart = -1;
                    }
                }
            }

            // 3. Track explicit overrides for BridgeSpec, SuspendedDeckSpec, RoofWalkableSpec
            var handledByBridge = new bool[w, h];
            if (map.bridges != null)
            {
                foreach (var br in map.bridges)
                {
                    if (br == null) continue;
                    if (br.rowFromBottom >= 0 && br.rowFromBottom < h)
                    {
                        for (int x = Math.Max(0, br.xStart); x <= Math.Min(w - 1, br.xEnd); x++)
                            handledByBridge[x, br.rowFromBottom] = true;
                    }
                }
            }

            var handledByDeck = new bool[w, h];
            if (map.suspendedDecks != null)
            {
                foreach (var dk in map.suspendedDecks)
                {
                    if (dk == null) continue;
                    if (dk.rowFromBottom >= 0 && dk.rowFromBottom < h)
                    {
                        for (int x = Math.Max(0, dk.xStart); x <= Math.Min(w - 1, dk.xEnd); x++)
                            handledByDeck[x, dk.rowFromBottom] = true;
                    }
                }
            }

            var handledByRoof = new bool[w, h];
            if (map.roofWalkables != null)
            {
                foreach (var rf in map.roofWalkables)
                {
                    if (rf == null) continue;
                    if (rf.rowFromBottom >= 0 && rf.rowFromBottom < h)
                    {
                        for (int x = Math.Max(0, rf.xStart); x <= Math.Min(w - 1, rf.xEnd); x++)
                            handledByRoof[x, rf.rowFromBottom] = true;
                    }
                }
            }

            // 4. Emit merged one-way T_TOP platforms across interior rows (1 <= y < h - 1; skip row 0 covered by SolidBedrock & row h-1 outer frame ceiling)
            for (int y = 1; y < h - 1; y++)
            {
                int runStart = -1;
                for (int x = 0; x <= w; x++)
                {
                    bool validTop = false;
                    if (x < w)
                    {
                        int tile = map.GetCellBottomUp(x, y);
                        var f = NsoTileFlags.GetFlags(map.tileId, tile);
                        bool isTop = NsoTileFlags.Has(f, NsoTileType.Top);
                        int aboveTile = y + 1 < h ? map.GetCellBottomUp(x, y + 1) : 0;
                        bool coveredAboveBySolidCeiling = aboveTile > 0 && NsoTileFlags.Has(NsoTileFlags.GetFlags(map.tileId, aboveTile), NsoTileType.Bottom);
                        bool insideSolidWall = explicitWallMask[x, y] || (y + 1 < h && explicitWallMask[x, y + 1]);
                        validTop = isTop && !coveredAboveBySolidCeiling && !handledByBridge[x, y] && !handledByDeck[x, y] && !handledByRoof[x, y] && !insideSolidWall;
                    }

                    if (validTop && runStart < 0)
                    {
                        runStart = x;
                    }
                    else if (!validTop && runStart >= 0)
                    {
                        int rx1 = x - 1;
                        if (!(runStart == rx1 && (runStart == 0 || runStart == w - 1)))
                        {
                            float topY = (y + 1) * tileSize;
                            plan.spans.Add(new ZoneColliderSpan
                            {
                                name = $"NsoTop_{y}_{runStart}_{rx1}",
                                centerX = (runStart + rx1 + 1) * 0.5f * tileSize,
                                centerY = topY - 0.08f,
                                width = (rx1 - runStart + 1) * tileSize + 0.06f,
                                height = 0.16f,
                                oneWay = true,
                                category = "OneWayTop"
                            });
                        }
                        runStart = -1;
                    }
                }
            }

            // 4b. Emit one-way WaterBed colliders at riverBedRowFromBottom when tiles beneath open water lack T_TOP (e.g., #028 padded earth below moats)
            var extractedWaters = ExtractWaterSpans(map);
            foreach (var ws in extractedWaters)
            {
                if (ws == null || ws.riverBedRowFromBottom < 2) continue;
                int x0 = Math.Max(0, ws.xStart);
                int x1 = Math.Min(w - 1, ws.xEnd);
                if (x1 < x0) continue;

                int supportRow = ws.riverBedRowFromBottom - 1;
                bool missingTop = false;
                for (int x = x0; x <= x1; x++)
                {
                    if (!NsoTileFlags.Has(NsoTileFlags.GetFlags(map.tileId, map.GetCellBottomUp(x, supportRow)), NsoTileType.Top))
                    {
                        missingTop = true;
                        break;
                    }
                }
                if (!missingTop) continue;

                float bedY = ws.riverBedRowFromBottom * tileSize;
                plan.spans.Add(new ZoneColliderSpan
                {
                    name = $"WaterBed_{ws.surfaceRowFromBottom}_{x0}_{x1}",
                    centerX = (x0 + x1 + 1) * 0.5f * tileSize,
                    centerY = bedY - 0.08f,
                    width = (x1 - x0 + 1) * tileSize + 0.06f,
                    height = 0.16f,
                    oneWay = true,
                    category = "WaterBed"
                });
            }

            // 5. Emit explicit Bridges, SuspendedDecks, and RoofWalkables
            if (map.bridges != null)
            {
                foreach (var br in map.bridges)
                {
                    if (br == null) continue;
                    int x0 = Math.Max(0, br.xStart);
                    int x1 = Math.Min(w - 1, br.xEnd);
                    if (x1 < x0) continue;
                    float topY = (br.rowFromBottom + 1) * tileSize;
                    plan.spans.Add(new ZoneColliderSpan
                    {
                        name = string.IsNullOrEmpty(br.id) ? "BridgeOverWater" : br.id,
                        centerX = (x0 + x1 + 1) * 0.5f * tileSize,
                        centerY = topY - 0.08f,
                        width = (x1 - x0 + 1) * tileSize + 0.08f,
                        height = 0.16f,
                        oneWay = true,
                        category = "Bridge"
                    });
                }
            }

            if (map.suspendedDecks != null)
            {
                foreach (var dk in map.suspendedDecks)
                {
                    if (dk == null) continue;
                    int x0 = Math.Max(0, dk.xStart);
                    int x1 = Math.Min(w - 1, dk.xEnd);
                    if (x1 < x0) continue;

                    for (int x = x0; x <= x1; x++)
                    {
                        int groundRow = 0;
                        for (int gy = dk.rowFromBottom - 1; gy >= 0; gy--)
                        {
                            if (NsoTileFlags.Has(NsoTileFlags.GetFlags(map.tileId, map.GetCellBottomUp(x, gy)), NsoTileType.Top))
                            {
                                groundRow = gy + 1;
                                break;
                            }
                        }
                        if (dk.rowFromBottom - groundRow < 2)
                            plan.warnings.Add($"SuspendedDeck {dk.id} at col {x} row {dk.rowFromBottom} is less than 2 tiles above ground row {groundRow}");
                    }

                    float topY = (dk.rowFromBottom + 1) * tileSize;
                    plan.spans.Add(new ZoneColliderSpan
                    {
                        name = string.IsNullOrEmpty(dk.id) ? $"SuspendedDeck_{x0}_{dk.rowFromBottom}" : dk.id,
                        centerX = (x0 + x1 + 1) * 0.5f * tileSize,
                        centerY = topY - 0.08f,
                        width = (x1 - x0 + 1) * tileSize + 0.06f,
                        height = 0.16f,
                        oneWay = true,
                        category = "SuspendedDeck"
                    });
                }
            }

            if (map.roofWalkables != null)
            {
                foreach (var rf in map.roofWalkables)
                {
                    if (rf == null) continue;
                    int x0 = Math.Max(0, rf.xStart);
                    int x1 = Math.Min(w - 1, rf.xEnd);
                    if (x1 < x0) continue;
                    float topY = (rf.rowFromBottom + 1) * tileSize;
                    plan.spans.Add(new ZoneColliderSpan
                    {
                        name = string.IsNullOrEmpty(rf.id) ? $"HouseRoof_{x0}_{rf.rowFromBottom}" : rf.id,
                        centerX = (x0 + x1 + 1) * 0.5f * tileSize,
                        centerY = topY - 0.08f,
                        width = (x1 - x0 + 1) * tileSize + 0.06f,
                        height = 0.16f,
                        oneWay = true,
                        category = "Roof"
                    });
                }
            }

            return plan;
        }

        /// <summary>
        /// Extracts navigable non-buried open water surface spans (excluding waterfall spillways over open air)
        /// for Sandbox-identical WaterVolume trigger generation.
        /// </summary>
        public static List<WaterSpan> ExtractWaterSpans(ZoneMapMatrixData map)
        {
            var spans = new List<WaterSpan>();
            if (map == null || map.cells == null || map.width <= 0 || map.height <= 0)
                return spans;

            int w = map.width;
            int h = map.height;

            bool HasWalkableBed(int x, int rb, out int floorTopRow)
            {
                floorTopRow = rb;
                for (int y = rb - 1; y >= 0; y--)
                {
                    int tileBelow = map.GetCellBottomUp(x, y);
                    var fBelow = NsoTileFlags.GetFlags(map.tileId, tileBelow);
                    if (y == rb - 1 && NsoTileFlags.Has(fBelow, NsoTileType.TopFall))
                        return false;
                    if (NsoTileFlags.Has(fBelow, NsoTileType.UnderWater))
                        continue;
                    if (NsoTileFlags.Has(fBelow, NsoTileType.Top) || NsoTileFlags.Has(fBelow, NsoTileType.SolidGround))
                    {
                        floorTopRow = y + 1;
                        return true;
                    }
                    return false;
                }
                return false;
            }

            for (int rb = 1; rb < h - 1; rb++)
            {
                var isWaterCol = new bool[w];
                var bedTopRow = new int[w];
                for (int x = 0; x < w; x++)
                {
                    int tile = map.GetCellBottomUp(x, rb);
                    var f = NsoTileFlags.GetFlags(map.tileId, tile);
                    if (NsoTileFlags.Has(f, NsoTileType.WaterFlow) && HasWalkableBed(x, rb, out int floorRow))
                    {
                        isWaterCol[x] = true;
                        bedTopRow[x] = floorRow;
                    }
                }

                // Bridge short horizontal waterfall gaps between open water segments on the same row (e.g., NSO 126 center river).
                for (int x = 1; x < w - 1; x++)
                {
                    if (isWaterCol[x]) continue;
                    int tile = map.GetCellBottomUp(x, rb);
                    var f = NsoTileFlags.GetFlags(map.tileId, tile);
                    if (!NsoTileFlags.Has(f, NsoTileType.WaterFall) || !HasWalkableBed(x, rb, out int floorRow)) continue;
                    bool leftWater = false, rightWater = false;
                    for (int lx = x - 1; lx >= Math.Max(0, x - 4); lx--)
                        if (isWaterCol[lx]) { leftWater = true; break; }
                    for (int rx = x + 1; rx <= Math.Min(w - 1, x + 4); rx++)
                        if (isWaterCol[rx]) { rightWater = true; break; }
                    if (leftWater && rightWater)
                    {
                        isWaterCol[x] = true;
                        bedTopRow[x] = floorRow;
                    }
                }

                int runStart = -1;
                int minBed = int.MaxValue;
                for (int x = 0; x <= w; x++)
                {
                    if (x < w && isWaterCol[x])
                    {
                        if (runStart < 0) { runStart = x; minBed = bedTopRow[x]; }
                        else if (bedTopRow[x] < minBed) minBed = bedTopRow[x];
                    }
                    else if (runStart >= 0)
                    {
                        spans.Add(new WaterSpan
                        {
                            id = $"WaterVolume_{rb}_{runStart}_{x - 1}",
                            xStart = runStart,
                            xEnd = x - 1,
                            surfaceRowFromBottom = rb,
                            riverBedRowFromBottom = minBed
                        });
                        runStart = -1;
                        minBed = int.MaxValue;
                    }
                }
            }

            return spans;
        }
    }
}
