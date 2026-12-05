using System;
using System.Collections.Generic;
using System.IO;
using HuyenLo.Gameplay.Domain;
using HuyenLo.Probes.Presentation;
using HuyenLo.Probes.Simulation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace HuyenLo.Probes.Editor
{
    /// <summary>
    /// Shared Unity scene compiler that instantiates any NSO-matrix-backed canonical zone from
    /// art-source/maps/*.json into unified Tilemaps, 4-face colliders, water volumes, backdrop, and ColliderOverlay.
    /// </summary>
    public static class NsoMapMatrixBuilder
    {
        public sealed class BuildResult
        {
            public ZoneMapMatrixData data;
            public GameObject root;
            public GameObject overlay;
            public Collider2D bounds;
        }

        public sealed class BuildContext
        {
            public Material spriteMaterial;
            public PhysicsMaterial2D wallMaterial;
            public Func<int, int, TileBase> kit;
            public Func<string, TileBase> bambooTile;
            public BambooProbeWaterTile waterFall;
            public BambooProbeWaterTile waterFallTop;
            public Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
            public Action<UnityEngine.Object, string, Action<SerializedProperty>> setProp;
        }

        public static ZoneMapMatrixData LoadMatrixJson(string relativeJsonPath)
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "../../.."));
            string fullPath = Path.Combine(projectRoot, relativeJsonPath);
            if (!File.Exists(fullPath))
                throw new FileNotFoundException($"Canonical NSO map JSON not found: {fullPath}");
            var data = JsonUtility.FromJson<ZoneMapMatrixData>(File.ReadAllText(fullPath));
            if (data == null || data.cells == null || data.cells.Length != data.width * data.height)
                throw new InvalidOperationException($"Invalid ZoneMapMatrixData in {relativeJsonPath}");
            return data;
        }

        public static BuildResult BuildFromJson(string mapRootName, string relativeJsonPath, BuildContext ctx)
        {
            var data = LoadMatrixJson(relativeJsonPath);
            return BuildFromData(mapRootName, data, ctx);
        }

        public static Tilemap CreateTilemapLayer(
            GameObject root,
            string layerName,
            int sortingOrder,
            Material spriteMaterial,
            float animFps = 0f,
            Vector3? tileAnchor = null)
        {
            var go = new GameObject(layerName);
            go.transform.SetParent(root.transform, false);
            var tm = go.AddComponent<Tilemap>();
            tm.tileAnchor = tileAnchor ?? new Vector3(0.5f, 0f, 0f);
            if (animFps > 0f)
                tm.animationFrameRate = animFps;
            var tr = go.AddComponent<TilemapRenderer>();
            tr.sortingOrder = sortingOrder;
            tr.sharedMaterial = spriteMaterial;
            return tm;
        }

        public static BoxCollider2D CreateSurfaceCollider(
            GameObject root,
            GameObject overlay,
            string name,
            float centerX,
            float centerY,
            float width,
            float height,
            bool oneWay,
            Color overlayColor,
            Material spriteMaterial,
            PhysicsMaterial2D wallMaterial = null,
            bool verticalLine = false,
            bool bottomLine = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.position = new Vector3(centerX, centerY, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(width, height);
            if (!oneWay && wallMaterial != null)
                col.sharedMaterial = wallMaterial;
            go.AddComponent<BambooProbeSurface>();
            if (oneWay)
            {
                col.usedByEffector = true;
                var eff = go.AddComponent<PlatformEffector2D>();
                eff.useOneWay = true;
                eff.surfaceArc = 179f;
            }

            if (overlay != null)
            {
                var line = new GameObject(name).AddComponent<LineRenderer>();
                line.transform.SetParent(overlay.transform, false);
                line.sharedMaterial = spriteMaterial;
                line.sortingOrder = 5000;
                line.startColor = line.endColor = overlayColor;
                line.startWidth = line.endWidth = 0.04f;
                line.positionCount = 2;
                if (verticalLine)
                {
                    line.SetPosition(0, new Vector3(centerX, centerY - height * 0.5f, 0f));
                    line.SetPosition(1, new Vector3(centerX, centerY + height * 0.5f, 0f));
                }
                else if (bottomLine)
                {
                    line.SetPosition(0, new Vector3(centerX - width * 0.5f, centerY - height * 0.5f, 0f));
                    line.SetPosition(1, new Vector3(centerX + width * 0.5f, centerY - height * 0.5f, 0f));
                }
                else
                {
                    line.SetPosition(0, new Vector3(centerX - width * 0.5f, centerY + height * 0.5f, 0f));
                    line.SetPosition(1, new Vector3(centerX + width * 0.5f, centerY + height * 0.5f, 0f));
                }
            }
            return col;
        }

        public static BoxCollider2D CreateWaterVolume(
            GameObject root,
            string name,
            float minX,
            float maxX,
            float bottomY,
            float topY,
            Action<UnityEngine.Object, string, Action<SerializedProperty>> setProp)
        {
            float wh = Mathf.Max(7f / 16f, topY - bottomY);
            var wGo = new GameObject(name);
            wGo.transform.SetParent(root.transform, false);
            wGo.transform.position = new Vector3((minX + maxX) * 0.5f, bottomY + wh * 0.5f, 0f);
            var trigger = wGo.AddComponent<BoxCollider2D>();
            trigger.size = new Vector2(Mathf.Max(0.1f, maxX - minX), wh);
            trigger.isTrigger = true;
            var surface = wGo.AddComponent<BambooProbeSurface>();
            setProp?.Invoke(surface, "water", p => p.boolValue = true);
            setProp?.Invoke(surface, "runSpeedMultiplier", p => p.floatValue = 0.5f);
            return trigger;
        }

        public static SpriteRenderer CreateLandmarkProp(
            GameObject root,
            string propName,
            Sprite sp,
            float worldX,
            float worldY,
            int sortingOrder,
            float scale,
            Material mat,
            bool flipX = false,
            Color? tint = null)
        {
            if (sp == null || root == null) return null;
            var propsRoot = root.transform.Find("LandmarksProps");
            if (propsRoot == null)
            {
                var prGo = new GameObject("LandmarksProps");
                prGo.transform.SetParent(root.transform, false);
                propsRoot = prGo.transform;
            }
            var go = new GameObject(propName);
            go.transform.SetParent(propsRoot, false);
            go.transform.position = new Vector3(worldX, worldY, 0f);
            float sc = scale > 0.01f ? scale : 1f;
            go.transform.localScale = new Vector3(sc, sc, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sharedMaterial = mat;
            sr.sortingOrder = sortingOrder;
            sr.flipX = flipX;
            if (tint.HasValue)
                sr.color = tint.Value;
            return sr;
        }

        public static PolygonCollider2D CreateCameraBounds(GameObject root, float minX, float minY, float maxX, float maxY)
        {
            var boundsGo = new GameObject("CameraBounds");
            boundsGo.transform.SetParent(root.transform, false);
            var bounds = boundsGo.AddComponent<PolygonCollider2D>();
            bounds.isTrigger = true;
            bounds.points = new[]
            {
                new Vector2(minX, minY),
                new Vector2(maxX, minY),
                new Vector2(maxX, maxY),
                new Vector2(minX, maxY)
            };
            return bounds;
        }

        public static BuildResult BuildFromData(string mapRootName, ZoneMapMatrixData data, BuildContext ctx)
        {
            float tileSize = ZoneMatrixTopology.TileSize;
            float widthUnits = data.width * tileSize;
            float minCamX = tileSize;
            float maxCamX = Mathf.Max(minCamX + tileSize, (data.width - 1) * tileSize);
            float minCamY = 0f;
            int maxCamRow = data.cameraMaxRow > 0 ? data.cameraMaxRow : data.height;
            float rawCamY = maxCamRow * tileSize;
            // Match Sandbox StandardCameraOrthoSize = 5.625f -> viewport height = 11.25u so character & world scale are 1:1 across all zones.
            float maxCamY = Mathf.Max(rawCamY, minCamY + ArenaMockZoneManager.StandardCameraOrthoSize * 2f);
            float heightUnits = maxCamY;

            var root = new GameObject(mapRootName);
            root.AddComponent<Grid>().cellSize = new Vector3(tileSize, tileSize, 1f);

            // Match Sandbox MapRoot_CombatArena sortingOrder stack exactly so Mobs (80) and Player (90..180) always render cleanly above scenery & pillars.
            var back = CreateTilemapLayer(root, "BackgroundBamboo", -100, ctx.spriteMaterial, BambooProbeWaterTile.ArenaAnimationSpeed);
            var architecture = CreateTilemapLayer(root, "VillageWoodHouse", -20, ctx.spriteMaterial);
            var submerged = CreateTilemapLayer(root, "SubmergedGround", -5, ctx.spriteMaterial, BambooProbeWaterTile.ArenaAnimationSpeed);
            var terrain = CreateTilemapLayer(root, "GroundWithCliffEdges", 0, ctx.spriteMaterial);
            var shallow = CreateTilemapLayer(root, "ShallowWater", 190, ctx.spriteMaterial, BambooProbeWaterTile.ArenaAnimationSpeed);
            var front = CreateTilemapLayer(root, "BridgeRopeForeground", 300, ctx.spriteMaterial);

            var foundation = CreateTilemapLayer(root, "StoneFoundation", 0, ctx.spriteMaterial, 0f, new Vector3(0.5f, 0.5f, 0f));
            foundation.gameObject.SetActive(false);

            var overlay = new GameObject("ColliderOverlay");
            overlay.transform.SetParent(root.transform, false);
            overlay.SetActive(false);

            int[] baseFill = data.baseCells != null && data.baseCells.Length == data.cells.Length
                ? data.baseCells
                : NsoTileFlags.ComputeBaseTiles(data.tileId, data.cells, data.width);

            var waterSpans = ZoneMatrixTopology.ExtractWaterSpans(data);
            var openWaterSurface = new bool[data.width, data.height];
            var openWaterBody = new bool[data.width, data.height];
            foreach (var span in waterSpans)
            {
                int rbTop = Mathf.Clamp(span.surfaceRowFromBottom, 0, data.height - 1);
                int rbBot = Mathf.Clamp(span.riverBedRowFromBottom, 0, rbTop);
                for (int x = Math.Max(0, span.xStart); x <= Math.Min(data.width - 1, span.xEnd); x++)
                {
                    openWaterSurface[x, rbTop] = true;
                    for (int rb = rbBot; rb <= rbTop; rb++)
                        openWaterBody[x, rb] = true;
                }
            }

            // Two-pass NSO Paint matching map_reference.py and Map058
            for (int rowTop = 0; rowTop < data.height; rowTop++)
            {
                int rb = data.height - 1 - rowTop;
                for (int x = 0; x < data.width; x++)
                {
                    int idx = rowTop * data.width + x;
                    int tileId = data.cells[idx];
                    if (data.tileId == 3 && NsoTileFlags.IsSnowTileInAtlas3(tileId))
                        throw new InvalidOperationException($"Snow tile #{tileId} is forbidden in Volcano map {data.zoneId} at ({x},{rb})");

                    bool isOpenEdgeSentinel =
                        ((x == 0 && !data.closedLeftWall) || (x == data.width - 1 && !data.closedRightWall)) &&
                        (tileId == 61 || tileId == 127 || tileId == 111);
                    if (isOpenEdgeSentinel) continue;

                    if (tileId == 0 && !openWaterSurface[x, rb]) continue;

                    var cellPos = new Vector3Int(x, rb, 0);
                    int above = rowTop > 0 ? data.cells[(rowTop - 1) * data.width + x] : 0;
                    var flags = NsoTileFlags.GetFlags(data.tileId, tileId);

                    if (openWaterSurface[x, rb] || openWaterBody[x, rb] ||
                        NsoTileFlags.IsWaterSurfaceTile(data.tileId, tileId) ||
                        NsoTileFlags.IsWaterBodyTile(data.tileId, tileId))
                    {
                        int u = baseFill[idx];
                        bool fallCell = NsoTileFlags.IsWaterFallTile(data.tileId, above) || NsoTileFlags.Has(flags, NsoTileType.WaterFall);
                        if (fallCell)
                        {
                            submerged.SetTile(cellPos, ctx.waterFall);
                            back.SetTile(cellPos, ctx.waterFall);
                        }
                        else if (u > 0 && u != tileId)
                            submerged.SetTile(cellPos, ctx.kit(u, data.tileId));

                        if (openWaterSurface[x, rb] || NsoTileFlags.IsWaterSurfaceTile(data.tileId, tileId))
                            shallow.SetTile(cellPos, ctx.bambooTile("Water_Surface"));
                        continue;
                    }

                    if (NsoTileFlags.Has(flags, NsoTileType.TopFall))
                    {
                        back.SetTile(cellPos, ctx.waterFallTop != null ? ctx.waterFallTop : ctx.waterFall);
                        continue;
                    }
                    if (NsoTileFlags.Has(flags, NsoTileType.WaterFall))
                    {
                        back.SetTile(cellPos, ctx.waterFall);
                        continue;
                    }

                    if (NsoTileFlags.Has(flags, NsoTileType.OutSide))
                    {
                        back.SetTile(cellPos, ctx.kit(tileId, data.tileId));
                        continue;
                    }

                    if (NsoTileFlags.IsBackgroundSceneryTile(data.tileId, tileId))
                    {
                        back.SetTile(cellPos, ctx.kit(tileId, data.tileId));
                        continue;
                    }

                    terrain.SetTile(cellPos, ctx.kit(tileId, data.tileId));
                }
            }

            // Optional explicit foreground overlay
            if (data.foregroundCells != null && data.foregroundCells.Length == data.cells.Length)
            {
                for (int rowTop = 0; rowTop < data.height; rowTop++)
                {
                    int rb = data.height - 1 - rowTop;
                    for (int x = 0; x < data.width; x++)
                    {
                        int fgId = data.foregroundCells[rowTop * data.width + x];
                        if (fgId > 0)
                            front.SetTile(new Vector3Int(x, rb, 0), ctx.kit(fgId, data.tileId));
                    }
                }
            }

            // Render crisp Atlas 2 (#53) hanging ropes on SuspendedDecks (identical to Sandbox Map058)
            if (data.suspendedDecks != null)
            {
                foreach (var dk in data.suspendedDecks)
                {
                    if (dk == null || dk.ropeRowTop < dk.rowFromBottom + 2) continue;
                    int xL = dk.xStart;
                    int xR = dk.xEnd;
                    int topRow = Math.Min(data.height - 1, dk.ropeRowTop);
                    foreach (int rx in new[] { xL, xR })
                    {
                        for (int ry = dk.rowFromBottom + 1; ry <= topRow; ry++)
                        {
                            var cp = new Vector3Int(rx, ry, 0);
                            if (architecture.GetTile(cp) == null && back.GetTile(cp) == null)
                                architecture.SetTile(cp, ctx.kit(53, 2));
                        }
                    }
                }
            }

            // Spawn Sandbox-identical WaterVolume triggers for extracted open ponds
            foreach (var span in waterSpans)
            {
                int start = Math.Max(0, span.xStart);
                int endExclusive = Math.Min(data.width, span.xEnd + 1);
                if (endExclusive <= start) continue;
                float bottom = span.riverBedRowFromBottom * tileSize;
                float top = span.surfaceRowFromBottom * tileSize + 7f / 16f;
                CreateWaterVolume(root, span.id, start * tileSize, endExclusive * tileSize, bottom, top, ctx.setProp);
            }

            // Spawn NSO layered Objects (behind / betwen / front) verbatim from manifest
            if (data.objects != null && data.objects.Length > 0)
            {
                var behindRoot = new GameObject("ObjectsBehind");
                behindRoot.transform.SetParent(root.transform, false);
                var betweenRoot = new GameObject("ObjectsBetween");
                betweenRoot.transform.SetParent(root.transform, false);
                var frontRoot = new GameObject("ObjectsFront");
                frontRoot.transform.SetParent(root.transform, false);

                for (int oi = 0; oi < data.objects.Length; oi++)
                {
                    var obj = data.objects[oi];
                    if (obj == null || !ctx.sprites.TryGetValue($"obj_{obj.id}", out var sp) || sp == null)
                        continue;

                    (Transform parentTf, int order) = obj.layer switch
                    {
                        "behind" => (behindRoot.transform, -40),
                        "front" => (frontRoot.transform, 320),
                        _ => (betweenRoot.transform, 15)
                    };

                    var go = new GameObject($"Obj_{obj.id}_{oi}");
                    go.transform.SetParent(parentTf, false);
                    float worldX = (obj.x + 0.5f) * tileSize;
                    float worldY = (data.height - obj.y - 1) * tileSize - (3f / 32f);
                    go.transform.position = new Vector3(worldX, worldY, 0f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = sp;
                    sr.sharedMaterial = ctx.spriteMaterial;
                    sr.sortingOrder = order;
                }
            }

            // Spawn curated NsoProps & VillageProps from PropSpec list (strictly behind NPC 70 / Mobs 80 / Player 90)
            if (data.props != null && data.props.Length > 0)
            {
                for (int pi = 0; pi < data.props.Length; pi++)
                {
                    var prop = data.props[pi];
                    if (prop == null || string.IsNullOrEmpty(prop.spriteKey))
                        continue;
                    if (!ctx.sprites.TryGetValue(prop.spriteKey, out var sp) || sp == null)
                    {
                        Debug.LogWarning($"[NsoMapMatrixBuilder] {data.zoneId}: Missing prop sprite '{prop.spriteKey}' for '{prop.id}'");
                        continue;
                    }

                    Color? tint = (!string.IsNullOrEmpty(prop.tintHex) && ColorUtility.TryParseHtmlString(prop.tintHex, out var parsedTint))
                        ? parsedTint
                        : (Color?)null;
                    CreateLandmarkProp(
                        root,
                        string.IsNullOrEmpty(prop.id) ? $"Prop_{pi}_{prop.spriteKey}" : prop.id,
                        sp,
                        prop.x,
                        prop.y,
                        Mathf.Min(prop.sortingOrder, 18),
                        prop.scale,
                        ctx.spriteMaterial,
                        prop.flipX,
                        tint);
                }
            }

            // Build Physics Colliders & ColliderOverlay from shared Domain ZoneMatrixTopology
            var plan = ZoneMatrixTopology.ExtractColliders(data, tileSize);
            foreach (string warn in plan.warnings)
                Debug.LogWarning($"[NsoMapMatrixBuilder] {data.zoneId}: {warn}");

            foreach (var span in plan.spans)
            {
                Color c = span.category switch
                {
                    "Bridge" or "SuspendedDeck" or "WaterBed" => Color.cyan,
                    "OneWayTop" or "Roof" => Color.yellow,
                    "Ceiling" => new Color(1f, 0.45f, 0.1f, 1f),
                    _ => Color.magenta,
                };
                bool verticalLine = !span.oneWay && span.height > span.width * 1.5f;
                bool bottomLine = span.category == "Ceiling";
                CreateSurfaceCollider(
                    root,
                    overlay,
                    span.name,
                    span.centerX,
                    span.centerY,
                    span.width,
                    span.height,
                    span.oneWay,
                    c,
                    ctx.spriteMaterial,
                    ctx.wallMaterial,
                    verticalLine,
                    bottomLine);
            }

            // Distant Parallax Backdrop (always fills [0f .. maxCamY + 1.5f] across full map width)
            AddBackdrop(root, data, widthUnits, maxCamY, ctx);

            // CameraBounds cropped cleanly inside NSO's 1-tile perimeter frame ([tileSize .. (w - 1) * tileSize])
            var bounds = CreateCameraBounds(root, minCamX, minCamY, maxCamX, maxCamY);

            return new BuildResult
            {
                data = data,
                root = root,
                overlay = overlay,
                bounds = bounds
            };
        }

        private static void AddBackdrop(GameObject root, ZoneMapMatrixData data, float widthUnits, float maxCamY, BuildContext ctx)
        {
            (Sprite bg, Color tint, Color skyColor, float baseHeightTarget) = data.backdropStyle switch
            {
                "village" => (PickSprite(ctx, "bg_bamboo_hills", "bg_village_hills"), new Color(0.92f, 0.96f, 0.94f, 0.96f), new Color(0.52f, 0.74f, 0.90f, 1f), 9.2f),
                "meadow" => (PickSprite(ctx, "bg_meadow_hills", "bg_bamboo_hills"), new Color(0.90f, 0.96f, 0.92f, 0.96f), new Color(0.54f, 0.76f, 0.90f, 1f), 9.5f),
                "bamboo" => (PickSprite(ctx, "bg_deep_forest", "bg_bamboo_hills"), new Color(0.84f, 0.92f, 0.88f, 0.96f), new Color(0.11f, 0.16f, 0.22f, 1f), 9.8f),
                "alpine" or "cliff" => (PickSprite(ctx, "bg_cloud_peaks", "bg_bamboo_hills"), new Color(0.84f, 0.90f, 0.95f, 0.96f), new Color(0.28f, 0.54f, 0.76f, 1f), 9.5f),
                "volcano" => (PickSprite(ctx, "bg_canyon_red_wide", "bg_canyon_red"), new Color(0.88f, 0.62f, 0.58f, 0.98f), new Color(0.18f, 0.05f, 0.05f, 1f), 10.2f),
                "ruins" => (PickSprite(ctx, "bg_ancient_ruins", "bg_canyon_red"), new Color(0.82f, 0.70f, 0.74f, 0.96f), new Color(0.16f, 0.09f, 0.12f, 1f), 10.0f),
                "arena" or "academy" => (PickSprite(ctx, "bg_arena_dusk", "bg_bamboo_hills"), new Color(0.90f, 0.82f, 0.80f, 0.96f), new Color(0.24f, 0.34f, 0.48f, 1f), 9.6f),
                _ => (PickSprite(ctx, "bg_bamboo_hills"), Color.white, new Color(0.45f, 0.68f, 0.85f, 1f), 9.2f)
            };

            var bgRoot = new GameObject("DistantBackdrop");
            bgRoot.transform.SetParent(root.transform, false);

            var skySp = PickSprite(ctx, "bg_sky_fill");
            if (skySp != null)
            {
                var skyGo = new GameObject("SkyFill");
                skyGo.transform.SetParent(bgRoot.transform, false);
                skyGo.transform.position = new Vector3(widthUnits * 0.5f, 0f, 0f);
                skyGo.transform.localScale = new Vector3(
                    (widthUnits + 8f) / Mathf.Max(0.1f, skySp.bounds.size.x),
                    (maxCamY + 6f) / Mathf.Max(0.1f, skySp.bounds.size.y),
                    1f);
                var skySr = skyGo.AddComponent<SpriteRenderer>();
                skySr.sprite = skySp;
                skySr.sharedMaterial = ctx.spriteMaterial;
                skySr.sortingOrder = -240;
                skySr.color = skyColor;
            }

            if (bg == null) return;
            float targetH = Mathf.Clamp(baseHeightTarget + 1.8f, 10.8f, 12.2f);
            float scale = Mathf.Clamp(targetH / Mathf.Max(1f, bg.bounds.size.y), 0.9f, 3.2f);
            float step = Mathf.Max(2f, bg.bounds.size.x * scale);
            int count = Mathf.CeilToInt((widthUnits + 2f) / step) + 1;
            for (int i = 0; i < count; i++)
            {
                var tileGo = new GameObject("Bg_" + i);
                tileGo.transform.SetParent(bgRoot.transform, false);
                tileGo.transform.position = new Vector3((i + 0.5f) * step - 0.5f, 0f, 0f);
                tileGo.transform.localScale = new Vector3(scale, scale, 1f);
                var sr = tileGo.AddComponent<SpriteRenderer>();
                sr.sprite = bg;
                sr.sharedMaterial = ctx.spriteMaterial;
                sr.sortingOrder = -220;
                sr.color = tint;
            }

            // Subtle moon backdrop inside camera ceiling for Arena, Ruins, and Bamboo maps
            if (data.backdropStyle is "arena" or "ruins" or "bamboo" && ctx.sprites.TryGetValue("bg_moon_full", out var moonSp) && moonSp != null)
            {
                var moonGo = new GameObject("SkyMoon");
                moonGo.transform.SetParent(bgRoot.transform, false);
                moonGo.transform.position = new Vector3(widthUnits * 0.55f, Mathf.Min(maxCamY - 1.6f, 9.2f), 0f);
                moonGo.transform.localScale = Vector3.one * (data.backdropStyle == "ruins" ? 1.15f : 0.88f);
                var sr = moonGo.AddComponent<SpriteRenderer>();
                sr.sprite = moonSp;
                sr.sharedMaterial = ctx.spriteMaterial;
                sr.sortingOrder = -195;
                sr.color = data.backdropStyle == "ruins"
                    ? new Color(0.96f, 0.84f, 0.78f, 0.88f)
                    : new Color(0.95f, 0.96f, 0.98f, 0.78f);
            }
        }

        private static Sprite PickSprite(BuildContext ctx, params string[] keys)
        {
            foreach (string k in keys)
                if (ctx.sprites.TryGetValue(k, out var sp) && sp != null)
                    return sp;
            return null;
        }
    }
}
