#!/usr/bin/env python3
"""
Generate all 8 canonical Huyền Lộ map matrices (art-source/maps/*.json) from
the 8 user-selected compact NSO .bin maps (art-source/references/nso/maps/layouts/).

Lineup & purposeful customizations:
  1. mock_vankhe        -> #017 Làng Sanzu (70x15, Atlas 1), wood hall recolor + NPCs shifted left/across river & stairs
  2. mock_thanhtrucvien -> #028 Ký túc xá Haruna (pure flip 4<->5 + 10-col East yard inserted before original c47..49 + 1 earth pad = 60x15, Atlas 2),
                           zero deletions, BOTH water moats, PhongDu/DiepLam evenly inside wooden hall bays + 5 dummies evenly in East yard
  3. mock_luanvodai     -> #110 Khu báo danh (symmetric +1 pad -> 31x15, Atlas 1), wood/stone recolor, empty PvP duel arena
  4. mock_suonghoa      -> #004 Rừng đào Sakura (120x12 -> +3 pad -> 120x15, Atlas 1), mobs distributed across all tiers + waterfall open pond
  5. mock_trucanhlam    -> #135 Rừng Majo (110x15, Atlas 2), intact West/Mid trees + bamboo groves, mobs across paths & tree canopies
  6. mock_bachvannhai   -> #059 Mũi Hone (60x14 -> +1 pad -> 60x15, Atlas 2), top-right East exit (6.00u) + mobs on hanging decks & cliffs
  7. mock_xichnhamcoc   -> #096 Hang kỳ đà (51x15, Atlas 3 Volcano, 0% snow), evenly distributed lava-safe pockets
  8. mock_coancamdia    -> #097 Thiên Vương Động (30x31, Atlas 3 Volcano, 0% snow), +1 bottom stone row so lava pit at rb=1 (0.75..1.50u) stays 100% visible, mobs on all descent tiers + Boss bridge

Usage:
    python3 art-source/maps/build_canonical_maps.py
"""

from pathlib import Path
import json
import math
import sys

ROOT = Path(__file__).resolve().parents[2]
MAPS_DIR = ROOT / "art-source" / "references" / "nso" / "maps"
OUT_DIR = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT / "art-source" / "references" / "nso" / "tools"))
import map_reference as mr  # noqa: E402

TILE_SIZE = 0.75

# Exact NSO T_TOP, T_SOLIDGROUND & T_DIE subsets matching NsoTileFlags.cs
T_TOP = {
    1: {1, 2, 3, 4, 5, 6, 7, 36, 37, 54, 91, 92, 93, 94, 73, 74, 97, 98, 116, 117, 118, 120, 61},
    2: {1, 2, 3, 4, 5, 6, 7, 36, 37, 54, 61, 73, 76, 77, 78, 79, 82, 83, 98, 99, 100, 102, 103, 108, 109, 110, 112, 113, 116, 117, 125, 126, 127, 129, 130},
    3: {1, 2, 3, 4, 5, 6, 7, 11, 14, 17, 43, 51, 63, 65, 67, 68, 71, 72, 83, 84, 85, 87, 91, 94, 97, 98, 106, 107, 111, 113, 117, 118, 119, 125, 126, 129, 130, 131, 133, 136, 138, 139, 142},
    4: {1, 2, 3, 4, 5, 6, 9, 10, 79, 80, 13, 14, 43, 44, 45, 50},
}
T_SOLID = {
    1: {2, 3, 4, 5, 6, 20, 21, 22, 23, 36, 37, 38, 39, 61},
    2: {1, 3, 4, 5, 6, 20, 21, 22, 23, 36, 37, 38, 39, 55, 109, 111, 112, 113, 114, 115, 116, 127, 129, 130},
    3: {124, 116, 123, 44, 12, 15, 16, 45, 10, 9, 111},
    4: {11, 12, 15, 16, 17, 18, 19, 20, 21, 22, 23, 56, 57, 58, 59, 60, 61, 78},
}
T_DIE = {1: set(), 2: set(), 3: {82, 110, 143}, 4: set()}
T_SNOW_ATLAS3 = set(range(1, 103)) - {82}


def load_nso_whole(map_id: int):
    manifest = json.loads((MAPS_DIR / "manifest.json").read_text())
    entry = next(m for m in manifest["maps"] if m["id"] == map_id)
    w, h, cells = mr.decode((MAPS_DIR / entry["layout"]).read_bytes())
    objects = []
    for layer in ("behind", "betwen", "front"):
        for obj in entry.get(layer, []):
            objects.append({
                "layer": layer,
                "id": int(obj["id"]),
                "x": int(obj["x"]),
                "y": int(obj["y"]),
            })
    return entry, w, h, cells, objects


def has_top_at(tid: int, cells: list[int], w: int, h: int, col: int, rb: int) -> bool:
    if not (0 <= col < w and 0 <= rb < h - 1):
        return False
    tile = cells[(h - 1 - rb) * w + col]
    return tile in T_TOP[tid] and tile not in T_DIE[tid]


def pad_bottom_rows(w: int, h: int, cells: list[int], pad_rows: int, fill_fn) -> tuple[int, list[int]]:
    """
    Raise a shallow NSO map cleanly by keeping bedrock row rb=0 and inserting `pad_rows`
    matching solid earth/stone foundation rows (`rb=1..pad_rows`), shifting all original rows rb>=1 upward.
    """
    if pad_rows <= 0:
        return h, cells
    new_h = h + pad_rows
    out = [0] * (w * new_h)
    # Row 0: copy bedrock row 0
    for x in range(w):
        out[(new_h - 1 - 0) * w + x] = cells[(h - 1 - 0) * w + x]
    # Inserted foundation rows 1..pad_rows
    for rb in range(1, pad_rows + 1):
        for x in range(w):
            orig_rb1 = cells[(h - 1 - 1) * w + x]
            out[(new_h - 1 - rb) * w + x] = fill_fn(x, rb, orig_rb1)
    # Original rows rb >= 1 shifted up by +pad_rows
    for rb in range(1, h):
        for x in range(w):
            out[(new_h - 1 - (rb + pad_rows)) * w + x] = cells[(h - 1 - rb) * w + x]
    return new_h, out


def prepend_bottom_bedrock(w: int, h: int, cells: list[int], bedrock_tile: int) -> tuple[int, list[int]]:
    """
    Prepend a full solid sentinel bedrock row at rb=0, shifting ALL original rows (rb=0..h-1) upward +1.
    Used on #097 so the original bottom lava pit (rb=0) moves to rb=1 inside visible CameraBounds [minCamY=0.75..].
    """
    new_h = h + 1
    out = [0] * (w * new_h)
    for x in range(w):
        out[(new_h - 1 - 0) * w + x] = bedrock_tile
    for rb in range(h):
        for x in range(w):
            out[(new_h - 1 - (rb + 1)) * w + x] = cells[(h - 1 - rb) * w + x]
    return new_h, out


def recolor_017_wood_house(w: int, h: int, cells: list[int]) -> list[int]:
    """Recolor #017 red-lacquer hall tiles (78,79,80,87,88,89) to warm wood & shoji matching Sandbox."""
    out = list(cells)
    for rb in range(h):
        rt = h - 1 - rb
        for x in range(w):
            idx = rt * w + x
            t = out[idx]
            if t == 78:
                out[idx] = 55
            elif t == 79:
                out[idx] = 119 if rb >= 7 else 55
            elif t == 87:
                out[idx] = 58
            elif t == 88:
                out[idx] = 59
            elif t == 89:
                out[idx] = 69
            elif t == 80:
                out[idx] = 56
    return out


def transform_028_flip_and_insert_east_yard(w: int, h: int, cells: list[int], insert_cols: int = 10) -> tuple[int, int, list[int]]:
    """
    Pure horizontal flip of #028 (50x14, Atlas 2) with zero deletions:
    - Keeps cols 0..46 untouched (terraces, fences, dorm, center island, both water moats)
    - Inserts `insert_cols` flat grass & bamboo training-yard columns BEFORE original flipped cols 47..49
    - Preserves original flipped cols 47..49 (stone lantern #137, gate walls #26/#85, sentinel #127) at the East end
    - Adds +1 bottom earth pad -> 60x15.
    """
    flip_map = {
        4: 5, 5: 4,
        36: 37, 37: 36,
        38: 39, 39: 38,
        2: 102, 102: 2,
        80: 81, 81: 80,
        82: 83, 83: 82,
        125: 126, 126: 125,
        129: 130, 130: 129,
        131: 132, 132: 131,
        99: 100, 100: 99,
    }
    flipped = [0] * (w * h)
    for row_top in range(h):
        for x in range(w):
            t = cells[row_top * w + (w - 1 - x)]
            flipped[row_top * w + x] = flip_map.get(t, t)

    split_col = 47
    new_w = w + insert_cols
    ext = [0] * (new_w * h)
    for rb in range(h):
        rt = h - 1 - rb
        # Left portion (0..46) verbatim
        for x in range(split_col):
            ext[rt * new_w + x] = flipped[rt * w + x]
        # Inserted East yard (47..47+insert_cols-1): flat grass & bedrock
        for x in range(split_col, split_col + insert_cols):
            if rb == 0:
                ext[rt * new_w + x] = 127
            elif rb == 1:
                ext[rt * new_w + x] = 1
        # Original East gate/lantern/wall columns (47..49) shifted right verbatim to cols 57..59
        for ox in range(split_col, w):
            ext[rt * new_w + ox + insert_cols] = flipped[rt * w + ox]

    def set_cell(col: int, rb_pos: int, val: int):
        if 0 <= col < new_w and 0 <= rb_pos < h:
            ext[(h - 1 - rb_pos) * new_w + col] = val

    # Lush Atlas 2 bamboo stalks & ground grass/fence across inserted training yard cols 47..56
    for i, x in enumerate(range(split_col, split_col + insert_cols)):
        if i % 2 == 0:
            height_top = 8 + (x * 3) % 4
            fg = (i % 4 == 0)
            for rb_pos in range(2, height_top + 1):
                if rb_pos == height_top:
                    set_cell(x, rb_pos, 11)
                elif fg and rb_pos >= 3:
                    set_cell(x, rb_pos, 33 if (x + rb_pos) % 2 == 0 else 34)
                else:
                    set_cell(x, rb_pos, 8 if (x + rb_pos) % 2 == 0 else (10 if rb_pos == height_top - 1 else 9))
        if i in (0, 1, 2, 3, 4, 5):
            set_cell(x, 2, 24)
        elif i == 7:
            set_cell(x, 2, 28)

    def fill_028(x: int, rb: int, _orig: int) -> int:
        if x == 0 or x == new_w - 1:
            return 127
        return 23 if (x + rb) % 7 == 0 else 22

    new_h, padded = pad_bottom_rows(new_w, h, ext, 1, fill_028)
    return new_w, new_h, padded


def expand_and_recolor_110(w: int, h: int, cells: list[int]) -> tuple[int, int, list[int]]:
    """
    Symmetrically widen #110 (23x14 -> 31x15, Atlas 1), replacing red house tiles with warm wood/shoji
    and dirt base blocks with 2 rows of grey stone masonry plinth (`26`) below veranda `54`.
    """
    col_map = (
        [0, 1, 2]
        + [3, 4, 5, 6, 4, 5, 6, 7, 8, 9, 8]
        + [10, 11, 12]
        + [14, 13, 14, 15, 16, 17, 18, 17, 18, 19, 19]
        + [20, 21, 22]
    )
    assert len(col_map) == 31
    new_w = 31
    out = [0] * (new_w * h)

    for rb in range(h):
        rt = h - 1 - rb
        for nx, ox in enumerate(col_map):
            if nx == 0 or nx == new_w - 1:
                out[rt * new_w + nx] = 61
                continue
            if rb == 1:
                out[rt * new_w + nx] = 26
                continue
            if rb == 2:
                out[rt * new_w + nx] = 54
                continue
            t = cells[rt * w + ox]
            if t == 78:
                t = 55
            elif t == 79:
                t = 119 if rb >= 7 else 55
            elif t == 90:
                t = 58
            elif t == 88:
                t = 59
            elif t == 89:
                t = 69
            elif t in (80, 81, 82, 85, 86):
                t = 56
            elif t == 57:
                t = 60
            out[rt * new_w + nx] = t

    def fill_110(x: int, rb: int, _orig: int) -> int:
        return 61 if (x == 0 or x == new_w - 1) else 26

    new_h, padded = pad_bottom_rows(new_w, h, out, 1, fill_110)
    return new_w, new_h, padded


def transform_135_replace_giant_trees_with_bamboo(w: int, h: int, cells: list[int]) -> list[int]:
    """
    Keep #135's intact West tree cluster (cols 3..15) and intact Mid accent tree (cols 46..55)
    plus natural ground blossoms/ferns/vines, while replacing the four central/east giant trunks
    and their canopy clusters (cols 30..45 and 65..78) with lush Atlas 2 bamboo groves.
    """
    out = list(cells)
    giant_tree_tiles = set(range(40, 53)) | {138, 139, 140}
    replace_trunk_zones = set(range(30, 46)) | set(range(65, 79))

    for rb in range(3, h):
        rt = h - 1 - rb
        for x in replace_trunk_zones:
            idx = rt * w + x
            t = out[idx]
            # Preserve solid ground/platform/bridge/water/fence/blossoms below canopy while stripping giant trunk & leaf canopy
            if t in giant_tree_tiles or (rb >= 6 and t in (8, 9, 10, 11, 33, 34)):
                out[idx] = 0

    def get_cell(col: int, rb_pos: int) -> int:
        return out[(h - 1 - rb_pos) * w + col]

    def set_cell(col: int, rb_pos: int, val: int):
        if 1 <= col < w - 1 and 0 <= rb_pos < h:
            out[(h - 1 - rb_pos) * w + col] = val

    bamboo_groves = [
        (33, 3, 11, False), (34, 3, 13, True), (35, 3, 12, False), (37, 3, 10, False),
        (39, 3, 12, True), (41, 3, 13, False), (42, 3, 12, True), (44, 3, 11, False),
        (65, 4, 12, True), (66, 4, 11, False),
        (68, 5, 13, False), (69, 5, 12, True), (71, 5, 11, False),
        (75, 5, 13, True), (76, 5, 12, False), (78, 3, 10, False),
        (96, 5, 12, False), (97, 5, 13, True), (99, 5, 11, False),
        (101, 5, 13, True), (103, 5, 12, False), (105, 5, 11, False), (107, 5, 10, True),
    ]
    for col, base_rb, top_rb, fg in bamboo_groves:
        for rb_pos in range(base_rb, min(h, top_rb + 1)):
            existing = get_cell(col, rb_pos)
            if existing in (1, 3, 4, 5, 6, 7, 17, 18, 22, 23, 27, 36, 37, 38, 39, 54, 118, 127):
                continue
            if rb_pos == top_rb:
                set_cell(col, rb_pos, 11)
            elif fg:
                set_cell(col, rb_pos, 33 if (col + rb_pos) % 2 == 0 else 34)
            else:
                set_cell(col, rb_pos, 8 if (col + rb_pos) % 2 == 0 else (10 if rb_pos == top_rb - 1 else 9))

    return out


def build_all_maps() -> list[tuple[str, dict]]:
    specs = []

    # ------------------------------------------------------------------
    # 1. VAN KHE THON -> #017 Lang Sanzu (70x15, Atlas 1), wood recolor
    # ------------------------------------------------------------------
    e, w, h, cells, objs = load_nso_whole(17)
    cells_017 = recolor_017_wood_house(w, h, cells)
    specs.append(("van_khe_thon.json", {
        "zoneId": "mock_vankhe",
        "displayName": "Vân Khê Thôn",
        "sourceReference": f"NSO #{e['id']:03d} {e['name']} ({w}x{h}, wood house recolor)",
        "tileId": e["tile_id"],
        "width": w,
        "height": h,
        "cells": cells_017,
        "objects": objs,
        "closedLeftWall": False,
        "closedRightWall": False,
        "backdropStyle": "village",
        "defaultSpawnX": 24.5,
        "defaultSpawnY": 3.75,
        "cameraMaxRow": h,
        "suspendedDecks": [],
        "bridges": [],
        "solidWalls": [],
        "roofWalkables": [
            {"id": "HouseRoof_MidEave", "xStart": 32, "xEnd": 52, "rowFromBottom": 8},
            {"id": "HouseRoof_MidPeak", "xStart": 33, "xEnd": 51, "rowFromBottom": 9},
        ],
        "waterZones": [],
        "props": [
            {"id": "vk_apothecary", "spriteKey": "prop_apothecary_table", "x": 5.7, "y": 2.98, "sortingOrder": -20, "scale": 1.0, "flipX": False},
            {"id": "vk_herb_basket", "spriteKey": "prop_herb_basket", "x": 6.6, "y": 2.98, "sortingOrder": -20, "scale": 1.0, "flipX": False},
            {"id": "vk_bench_left", "spriteKey": "prop_wooden_bench", "x": 28.4, "y": 3.73, "sortingOrder": -15, "scale": 1.0, "flipX": False},
            {"id": "vk_anvil", "spriteKey": "prop_anvil", "x": 30.9, "y": 3.73, "sortingOrder": -15, "scale": 1.0, "flipX": False},
            {"id": "vk_brazier_mid", "spriteKey": "prop_brazier", "x": 33.3, "y": 3.73, "sortingOrder": -15, "scale": 1.0, "flipX": False},
            {"id": "vk_chest_storage", "spriteKey": "prop_chest_closed", "x": 36.2, "y": 3.73, "sortingOrder": -15, "scale": 1.0, "flipX": False},
            {"id": "vk_brazier_stairs", "spriteKey": "prop_brazier", "x": 44.2, "y": 2.98, "sortingOrder": -18, "scale": 1.0, "flipX": False},
        ],
        "exits": [
            {
                "id": "exit_vk_to_ttv",
                "label": "Sang Thanh Trúc Viện",
                "x": 0.80,
                "y": 3.00,
                "destinationZoneId": "mock_thanhtrucvien",
                "destinationX": 43.20,
                "destinationY": 2.25,
                "side": "left",
            },
            {
                "id": "exit_vk_to_shn",
                "label": "Ra Sương Hoa Nguyên",
                "x": 51.70,
                "y": 6.75,
                "destinationZoneId": "mock_suonghoa",
                "destinationX": 1.80,
                "destinationY": 4.50,
                "side": "right",
            },
        ],
        "npcs": [
            {"npcId": "YenThao", "x": 7.5, "y": 3.00},
            {"npcId": "LamBa", "x": 26.5, "y": 3.75},
            {"npcId": "BachLuyen", "x": 32.0, "y": 3.75},
            {"npcId": "MocAn", "x": 37.5, "y": 3.75},
            {"npcId": "HaoVu", "x": 45.5, "y": 3.00},
        ],
        "mobPockets": [],
        "interactables": [
            {"id": "anchor_vankhe", "kind": "SafeAnchor", "label": "Trụ hồi sinh Vân Khê", "x": 23.5, "y": 3.75, "questPropId": "", "visualStyle": 0},
            {"id": "prop_vk_sign", "kind": "QuestProp", "label": "Cột mốc đầu làng", "x": 4.25, "y": 3.00, "questPropId": "VK_Q1_Signpost", "visualStyle": 1},
        ],
    }))

    # ------------------------------------------------------------------
    # 2. THANH TRUC VIEN -> #028 Ky tuc xa Haruna (pure flip + 10-col East yard + 1 pad = 60x15, Atlas 2, zero deletions)
    # ------------------------------------------------------------------
    e, w0, h0, cells0, _ = load_nso_whole(28)
    w028, h028, cells028 = transform_028_flip_and_insert_east_yard(w0, h0, cells0, insert_cols=10)
    specs.append(("thanh_truc_vien.json", {
        "zoneId": "mock_thanhtrucvien",
        "displayName": "Thanh Trúc Viện",
        "sourceReference": f"NSO #{e['id']:03d} {e['name']} (pure flip 4<->5 + 10-col East yard + 1 earth pad {w028}x{h028}, zero deletions)",
        "tileId": e["tile_id"],
        "width": w028,
        "height": h028,
        "cells": cells028,
        "objects": [],
        "closedLeftWall": True,
        "closedRightWall": False,
        "backdropStyle": "academy",
        "defaultSpawnX": 22.5,
        "defaultSpawnY": 3.75,
        "cameraMaxRow": h028,
        "suspendedDecks": [],
        "bridges": [],
        "solidWalls": [],
        "roofWalkables": [],
        "waterZones": [],
        "props": [
            {"id": "ttv_sword_rack", "spriteKey": "prop_sword_rack", "x": 16.1, "y": 3.73, "sortingOrder": -15, "scale": 1.0, "flipX": False},
            {"id": "ttv_bench_hall", "spriteKey": "prop_wooden_bench", "x": 21.0, "y": 3.73, "sortingOrder": -15, "scale": 1.0, "flipX": False},
            {"id": "ttv_brazier_hall", "spriteKey": "prop_brazier", "x": 24.0, "y": 3.73, "sortingOrder": -15, "scale": 1.0, "flipX": False},
            {"id": "ttv_bow_rack", "spriteKey": "prop_bow_rack", "x": 28.9, "y": 3.73, "sortingOrder": -15, "scale": 1.0, "flipX": True},
            {"id": "ttv_banner_yard_w", "spriteKey": "prop_banner_crimson", "x": 34.0, "y": 2.23, "sortingOrder": -18, "scale": 1.0, "flipX": False},
            {"id": "ttv_banner_yard_e", "spriteKey": "prop_banner_crimson", "x": 41.6, "y": 2.23, "sortingOrder": -18, "scale": 1.0, "flipX": True},
        ],
        "exits": [
            {
                "id": "exit_ttv_to_vk",
                "label": "Về Vân Khê Thôn",
                "x": 44.20,
                "y": 2.25,
                "destinationZoneId": "mock_vankhe",
                "destinationX": 1.80,
                "destinationY": 3.00,
                "side": "right",
            },
        ],
        "npcs": [
            {"npcId": "PhongDu", "x": 17.65, "y": 3.75},
            {"npcId": "DiepLam", "x": 27.35, "y": 3.75},
        ],
        "mobPockets": [
            {"name": "HV_TrainingEastYard", "mobTemplateId": 0, "count": 5, "minX": 34.2, "maxX": 42.2, "y": 2.25, "fixedAppearance": True, "linhBien": False},
        ],
        "interactables": [
            {"id": "prop_hv_supply", "kind": "QuestProp", "label": "Giá binh khí Thanh Trúc Viện", "x": 1.85, "y": 9.00, "questPropId": "HV_Q2_SupplyRack", "visualStyle": 2},
        ],
    }))

    # ------------------------------------------------------------------
    # 3. LUAN VO DAI -> #110 Khu bao danh (31x15 wood & stone recolor, EMPTY PvP duel arena)
    # ------------------------------------------------------------------
    e, w0, h0, cells0, _ = load_nso_whole(110)
    w110, h110, cells110 = expand_and_recolor_110(w0, h0, cells0)
    specs.append(("luan_vo_dai.json", {
        "zoneId": "mock_luanvodai",
        "displayName": "Luận Võ Đài",
        "sourceReference": f"NSO #{e['id']:03d} {e['name']} ({w110}x{h110} wood/stone recolor, empty PvP arena)",
        "tileId": e["tile_id"],
        "width": w110,
        "height": h110,
        "cells": cells110,
        "objects": [],
        "closedLeftWall": True,
        "closedRightWall": True,
        "backdropStyle": "arena",
        "defaultSpawnX": 11.6,
        "defaultSpawnY": 3.00,
        "cameraMaxRow": h110,
        "suspendedDecks": [],
        "bridges": [],
        "solidWalls": [],
        "roofWalkables": [
            {"id": "HallRoof_Eave", "xStart": 1, "xEnd": 29, "rowFromBottom": 9},
            {"id": "HallRoof_Peak", "xStart": 2, "xEnd": 28, "rowFromBottom": 10},
        ],
        "waterZones": [],
        "props": [
            {"id": "lvd_banner_w", "spriteKey": "prop_banner_crimson", "x": 1.9, "y": 2.98, "sortingOrder": -15, "scale": 1.0, "flipX": False},
            {"id": "lvd_brazier_w", "spriteKey": "prop_brazier", "x": 3.0, "y": 2.98, "sortingOrder": -15, "scale": 1.0, "flipX": False},
            {"id": "lvd_brazier_e", "spriteKey": "prop_brazier", "x": 20.2, "y": 2.98, "sortingOrder": -15, "scale": 1.0, "flipX": False},
            {"id": "lvd_banner_e", "spriteKey": "prop_banner_crimson", "x": 21.3, "y": 2.98, "sortingOrder": -15, "scale": 1.0, "flipX": True},
        ],
        "exits": [],
        "npcs": [],
        "mobPockets": [],
        "interactables": [
            {"id": "anchor_luanvodai", "kind": "SafeAnchor", "label": "Đài trụ tỷ thí", "x": 3.5, "y": 3.00, "questPropId": "", "visualStyle": 0},
        ],
    }))

    # ------------------------------------------------------------------
    # 4. SUONG HOA NGUYEN -> #004 Rung dao Sakura (120x12 -> +3 pad -> 120x15, Atlas 1)
    # ------------------------------------------------------------------
    e, w, h0, cells0, objs = load_nso_whole(4)
    def fill_004(x: int, rb: int, _orig: int) -> int:
        if x == 0 or x == w - 1:
            return 61
        return 23 if (x + rb) % 7 == 0 else 22
    h, cells = pad_bottom_rows(w, h0, cells0, 3, fill_004)
    specs.append(("suong_hoa_nguyen.json", {
        "zoneId": "mock_suonghoa",
        "displayName": "Sương Hoa Nguyên",
        "sourceReference": f"NSO #{e['id']:03d} {e['name']} ({w}x{h} raised +3 rows, evenly distributed tiers)",
        "tileId": e["tile_id"],
        "width": w,
        "height": h,
        "cells": cells,
        "objects": objs,
        "closedLeftWall": False,
        "closedRightWall": False,
        "backdropStyle": "meadow",
        "defaultSpawnX": 4.8,
        "defaultSpawnY": 4.50,
        "cameraMaxRow": h,
        "suspendedDecks": [],
        "bridges": [
            {"id": "BridgeOverWestCreek", "xStart": 32, "xEnd": 37, "rowFromBottom": 6, "plankTileId": 7, "createBridgeObject": False},
        ],
        "solidWalls": [],
        "roofWalkables": [],
        "waterZones": [],
        "props": [
            {"id": "shn_signpost", "spriteKey": "prop_signpost_weathered", "x": 4.0, "y": 4.48, "sortingOrder": -18, "scale": 1.0, "flipX": False},
            {"id": "shn_herb_west", "spriteKey": "landmark_herb_plant", "x": 40.5, "y": 4.48, "sortingOrder": -18, "scale": 1.0, "flipX": False},
            {"id": "shn_grass_mid", "spriteKey": "prop_grass_tuft", "x": 57.0, "y": 3.73, "sortingOrder": -18, "scale": 0.95, "flipX": False},
        ],
        "exits": [
            {
                "id": "exit_shn_to_vk",
                "label": "Về Vân Khê Thôn",
                "x": 0.80,
                "y": 4.50,
                "destinationZoneId": "mock_vankhe",
                "destinationX": 50.70,
                "destinationY": 6.75,
                "side": "left",
            },
            {
                "id": "exit_shn_to_tal",
                "label": "Sang Trúc Ảnh Lâm",
                "x": 89.20,
                "y": 4.50,
                "destinationZoneId": "mock_trucanhlam",
                "destinationX": 1.80,
                "destinationY": 3.00,
                "side": "right",
            },
        ],
        "npcs": [],
        "mobPockets": [
            {"name": "SHN_WestUpper", "mobTemplateId": 1, "count": 2, "minX": 3.0, "maxX": 7.5, "y": 4.50, "fixedAppearance": False, "linhBien": False},
            {"name": "SHN_NamWestLow", "mobTemplateId": 1, "count": 2, "minX": 10.5, "maxX": 16.5, "y": 3.75, "fixedAppearance": False, "linhBien": False},
            {"name": "SHN_NamWestDeck", "mobTemplateId": 1, "count": 2, "minX": 18.4, "maxX": 22.8, "y": 5.25, "fixedAppearance": False, "linhBien": False},
            {"name": "SHN_SoiMidDeck", "mobTemplateId": 4, "count": 2, "minX": 24.4, "maxX": 28.2, "y": 5.25, "fixedAppearance": False, "linhBien": False},
            {"name": "SHN_NamMidFloor", "mobTemplateId": 1, "count": 3, "minX": 24.5, "maxX": 33.4, "y": 3.75, "fixedAppearance": False, "linhBien": False},
            {"name": "SHN_NamMidBridge", "mobTemplateId": 1, "count": 3, "minX": 35.0, "maxX": 46.5, "y": 4.50, "fixedAppearance": False, "linhBien": False},
            {"name": "SHN_SoiMidIsle", "mobTemplateId": 4, "count": 2, "minX": 50.2, "maxX": 55.0, "y": 4.50, "fixedAppearance": False, "linhBien": False},
            {"name": "SHN_SoiCenterFloor", "mobTemplateId": 4, "count": 3, "minX": 56.5, "maxX": 64.8, "y": 3.75, "fixedAppearance": False, "linhBien": False},
            {"name": "SHN_NamWaterfallDeck", "mobTemplateId": 1, "count": 2, "minX": 72.1, "maxX": 74.1, "y": 5.25, "fixedAppearance": False, "linhBien": False},
            {"name": "SHN_SoiEastStep", "mobTemplateId": 4, "count": 2, "minX": 79.8, "maxX": 82.9, "y": 5.25, "fixedAppearance": False, "linhBien": False},
            {"name": "SHN_SoiEastBank", "mobTemplateId": 4, "count": 2, "minX": 84.0, "maxX": 87.8, "y": 4.50, "fixedAppearance": False, "linhBien": False},
        ],
        "interactables": [],
    }))

    # ------------------------------------------------------------------
    # 5. TRUC ANH LAM -> #135 Rung Majo (110x15, Atlas 2), intact West/Mid trees + bamboo groves
    # ------------------------------------------------------------------
    e, w, h, cells, objs = load_nso_whole(135)
    cells_135 = transform_135_replace_giant_trees_with_bamboo(w, h, cells)
    specs.append(("truc_anh_lam.json", {
        "zoneId": "mock_trucanhlam",
        "displayName": "Trúc Ảnh Lâm",
        "sourceReference": f"NSO #{e['id']:03d} {e['name']} ({w}x{h}, natural trees + bamboo groves)",
        "tileId": e["tile_id"],
        "width": w,
        "height": h,
        "cells": cells_135,
        "objects": objs,
        "closedLeftWall": False,
        "closedRightWall": False,
        "backdropStyle": "bamboo",
        "defaultSpawnX": 4.5,
        "defaultSpawnY": 3.00,
        "cameraMaxRow": h,
        "suspendedDecks": [],
        "bridges": [
            {"id": "BridgeOverWater", "xStart": 57, "xEnd": 63, "rowFromBottom": 3, "plankTileId": 7, "createBridgeObject": False},
        ],
        "solidWalls": [],
        "roofWalkables": [],
        "waterZones": [],
        "props": [
            {"id": "tal_grass_west", "spriteKey": "prop_grass_tuft", "x": 3.2, "y": 2.98, "sortingOrder": -18, "scale": 0.95, "flipX": False},
            {"id": "tal_herb_mid", "spriteKey": "landmark_herb_plant", "x": 28.5, "y": 2.23, "sortingOrder": -18, "scale": 1.0, "flipX": False},
            {"id": "tal_grass_east", "spriteKey": "prop_grass_tuft", "x": 35.0, "y": 2.23, "sortingOrder": -18, "scale": 0.95, "flipX": True},
        ],
        "exits": [
            {
                "id": "exit_tal_to_shn",
                "label": "Về Sương Hoa Nguyên",
                "x": 0.80,
                "y": 3.00,
                "destinationZoneId": "mock_suonghoa",
                "destinationX": 88.20,
                "destinationY": 4.50,
                "side": "left",
            },
            {
                "id": "exit_tal_to_bvn",
                "label": "Lên Bạch Vân Nhai",
                "x": 81.70,
                "y": 3.75,
                "destinationZoneId": "mock_bachvannhai",
                "destinationX": 2.60,
                "destinationY": 3.00,
                "side": "right",
            },
        ],
        "npcs": [],
        "mobPockets": [
            {"name": "TAL_GiapThuWestEntry", "mobTemplateId": 2, "count": 2, "minX": 2.8, "maxX": 6.8, "y": 3.00, "fixedAppearance": False, "linhBien": False},
            {"name": "TAL_OngCanopyLow", "mobTemplateId": 3, "count": 1, "minX": 7.7, "maxX": 8.8, "y": 4.50, "fixedAppearance": False, "linhBien": False},
            {"name": "TAL_OngCanopyMid", "mobTemplateId": 3, "count": 2, "minX": 9.9, "maxX": 11.8, "y": 6.00, "fixedAppearance": False, "linhBien": False},
            {"name": "TAL_OngCanopyHigh", "mobTemplateId": 3, "count": 2, "minX": 13.0, "maxX": 15.5, "y": 7.50, "fixedAppearance": False, "linhBien": False},
            {"name": "TAL_OngUpperCanopy", "mobTemplateId": 3, "count": 2, "minX": 16.8, "maxX": 20.0, "y": 6.75, "fixedAppearance": False, "linhBien": False},
            {"name": "TAL_GiapThuMidBranch", "mobTemplateId": 2, "count": 2, "minX": 21.3, "maxX": 24.4, "y": 4.50, "fixedAppearance": False, "linhBien": False},
            {"name": "TAL_SoiMidWest", "mobTemplateId": 4, "count": 4, "minX": 26.2, "maxX": 40.0, "y": 2.25, "fixedAppearance": False, "linhBien": False},
            {"name": "TAL_GiapThuMidBridge", "mobTemplateId": 2, "count": 3, "minX": 41.2, "maxX": 49.0, "y": 3.00, "fixedAppearance": False, "linhBien": False},
            {"name": "TAL_GiapThuBoardwalk", "mobTemplateId": 2, "count": 3, "minX": 51.0, "maxX": 67.5, "y": 3.75, "fixedAppearance": False, "linhBien": False},
            {"name": "TAL_OngEastClearing", "mobTemplateId": 3, "count": 3, "minX": 69.5, "maxX": 79.5, "y": 3.75, "fixedAppearance": False, "linhBien": False},
        ],
        "interactables": [
            {"id": "SealPlacement_1", "kind": "SealPlacement", "label": "Ấn Tích Cổ Lâm", "x": 76.5, "y": 3.75, "questPropId": "", "visualStyle": 3},
        ],
    }))

    # ------------------------------------------------------------------
    # 6. BACH VAN NHAI -> #059 Mui Hone (60x14 -> +1 pad -> 60x15, Atlas 2), TOP-RIGHT East exit (6.00u)
    # ------------------------------------------------------------------
    e, w, h0, cells0, objs = load_nso_whole(59)
    def fill_059(x: int, rb: int, _orig: int) -> int:
        if x == 0 or x == w - 1:
            return 127
        return 111
    h, cells = pad_bottom_rows(w, h0, cells0, 1, fill_059)
    specs.append(("bach_van_nhai.json", {
        "zoneId": "mock_bachvannhai",
        "displayName": "Bạch Vân Nhai",
        "sourceReference": f"NSO #{e['id']:03d} {e['name']} ({w}x{h} raised +1 row, top-right exit & hanging deck mobs)",
        "tileId": e["tile_id"],
        "width": w,
        "height": h,
        "cells": cells,
        "objects": objs,
        "closedLeftWall": False,
        "closedRightWall": False,
        "backdropStyle": "cliff",
        "defaultSpawnX": 6.0,
        "defaultSpawnY": 3.00,
        "cameraMaxRow": h,
        "suspendedDecks": [],
        "bridges": [],
        "solidWalls": [],
        "roofWalkables": [],
        "waterZones": [],
        "props": [
            {"id": "bvn_signpost_west", "spriteKey": "prop_signpost_weathered", "x": 6.8, "y": 2.98, "sortingOrder": -18, "scale": 1.0, "flipX": False},
            {"id": "bvn_monolith_cliff", "spriteKey": "landmark_rock_monolith", "x": 25.5, "y": 5.98, "sortingOrder": -20, "scale": 0.95, "flipX": False},
        ],
        "exits": [
            {
                "id": "exit_bvn_to_tal",
                "label": "Về Trúc Ảnh Lâm",
                "x": 1.60,
                "y": 3.00,
                "destinationZoneId": "mock_trucanhlam",
                "destinationX": 80.70,
                "destinationY": 3.75,
                "side": "left",
            },
            {
                "id": "exit_bvn_to_xnc",
                "label": "Vào Xích Nham Cốc",
                "x": 44.20,
                "y": 6.00,
                "destinationZoneId": "mock_xichnhamcoc",
                "destinationX": 1.80,
                "destinationY": 7.50,
                "side": "right",
            },
        ],
        "npcs": [],
        "mobPockets": [
            {"name": "BVN_DmtWest", "mobTemplateId": 5, "count": 3, "minX": 7.5, "maxX": 15.0, "y": 3.00, "fixedAppearance": False, "linhBien": False},
            {"name": "BVN_OngHangLeft", "mobTemplateId": 3, "count": 2, "minX": 4.0, "maxX": 6.5, "y": 5.25, "fixedAppearance": False, "linhBien": False},
            {"name": "BVN_OngHangMid", "mobTemplateId": 3, "count": 2, "minX": 9.2, "maxX": 11.0, "y": 5.25, "fixedAppearance": False, "linhBien": False},
            {"name": "BVN_OngHangHigh", "mobTemplateId": 3, "count": 1, "minX": 18.2, "maxX": 19.9, "y": 9.00, "fixedAppearance": False, "linhBien": False},
            {"name": "BVN_DmtEastValley", "mobTemplateId": 5, "count": 5, "minX": 25.0, "maxX": 42.5, "y": 2.25, "fixedAppearance": False, "linhBien": False},
            {"name": "BVN_DmtStepMid", "mobTemplateId": 5, "count": 2, "minX": 22.8, "maxX": 24.5, "y": 4.50, "fixedAppearance": False, "linhBien": False},
            {"name": "BVN_OngMidCliff", "mobTemplateId": 3, "count": 3, "minX": 23.6, "maxX": 28.8, "y": 6.00, "fixedAppearance": False, "linhBien": False},
            {"name": "BVN_DmtEastStep", "mobTemplateId": 5, "count": 2, "minX": 29.5, "maxX": 32.7, "y": 4.50, "fixedAppearance": False, "linhBien": False},
            {"name": "BVN_OngEastPlateau", "mobTemplateId": 3, "count": 3, "minX": 30.4, "maxX": 35.6, "y": 6.00, "fixedAppearance": False, "linhBien": False},
            {"name": "BVN_OngSummit", "mobTemplateId": 3, "count": 2, "minX": 38.6, "maxX": 42.3, "y": 6.75, "fixedAppearance": False, "linhBien": False},
        ],
        "interactables": [
            {"id": "SealPlacement_2", "kind": "SealPlacement", "label": "Ấn Tích Bạch Vân", "x": 40.5, "y": 6.75, "questPropId": "", "visualStyle": 3},
        ],
    }))

    # ------------------------------------------------------------------
    # 7. XICH NHAM COC -> #096 Hang ky da (51x15, Atlas 3, 0% snow, ZERO lava/spike mob spawns)
    # ------------------------------------------------------------------
    e, w, h, cells, objs = load_nso_whole(96)
    specs.append(("xich_nham_coc.json", {
        "zoneId": "mock_xichnhamcoc",
        "displayName": "Xích Nham Cốc",
        "sourceReference": f"NSO #{e['id']:03d} {e['name']} ({w}x{h}, evenly distributed lava-safe pockets)",
        "tileId": e["tile_id"],
        "width": w,
        "height": h,
        "cells": cells,
        "objects": objs,
        "closedLeftWall": False,
        "closedRightWall": False,
        "backdropStyle": "volcano",
        "defaultSpawnX": 3.6,
        "defaultSpawnY": 7.50,
        "cameraMaxRow": h,
        "suspendedDecks": [],
        "bridges": [],
        "solidWalls": [],
        "roofWalkables": [],
        "waterZones": [],
        "props": [
            {"id": "xnc_brazier_altar", "spriteKey": "prop_brazier", "x": 32.6, "y": 7.48, "sortingOrder": -18, "scale": 1.0, "flipX": False},
            {"id": "xnc_skull_east", "spriteKey": "prop_skull_mound", "x": 35.6, "y": 2.98, "sortingOrder": -18, "scale": 0.95, "flipX": False},
        ],
        "exits": [
            {
                "id": "exit_xnc_to_bvn",
                "label": "Về Bạch Vân Nhai",
                "x": 0.80,
                "y": 7.50,
                "destinationZoneId": "mock_bachvannhai",
                "destinationX": 43.20,
                "destinationY": 6.00,
                "side": "left",
            },
            {
                "id": "exit_xnc_to_coan",
                "label": "Vào Cổ Ấn Cấm Địa",
                "x": 37.45,
                "y": 3.00,
                "destinationZoneId": "mock_coancamdia",
                "destinationX": 1.80,
                "destinationY": 19.50,
                "side": "right",
            },
        ],
        "npcs": [],
        "mobPockets": [
            {"name": "XNC_DmtWestEntry", "mobTemplateId": 5, "count": 3, "minX": 2.4, "maxX": 8.4, "y": 7.50, "fixedAppearance": False, "linhBien": False},
            {"name": "XNC_DmtFloorMid1", "mobTemplateId": 5, "count": 3, "minX": 19.8, "maxX": 23.0, "y": 3.00, "fixedAppearance": False, "linhBien": False},
            {"name": "XNC_LucSiFloorMid2", "mobTemplateId": 6, "count": 3, "minX": 25.8, "maxX": 29.0, "y": 3.00, "fixedAppearance": False, "linhBien": False},
            {"name": "XNC_LucSiFloorEast", "mobTemplateId": 6, "count": 4, "minX": 31.8, "maxX": 35.4, "y": 3.00, "fixedAppearance": False, "linhBien": False},
            {"name": "XNC_LucSiUpperMid1", "mobTemplateId": 6, "count": 3, "minX": 19.7, "maxX": 22.3, "y": 7.50, "fixedAppearance": False, "linhBien": False},
            {"name": "XNC_LucSiUpperMid2", "mobTemplateId": 6, "count": 3, "minX": 26.4, "maxX": 29.0, "y": 7.50, "fixedAppearance": False, "linhBien": False},
            {"name": "XNC_DmtUpperEast", "mobTemplateId": 5, "count": 3, "minX": 31.8, "maxX": 35.4, "y": 7.50, "fixedAppearance": False, "linhBien": False},
        ],
        "interactables": [
            {"id": "SealPlacement_3", "kind": "SealPlacement", "label": "Ấn Tích Xích Nham", "x": 34.5, "y": 7.50, "questPropId": "", "visualStyle": 3},
        ],
    }))

    # ------------------------------------------------------------------
    # 8. CO AN CAM DIA -> #097 Thien Vuong Dong (30x31, Atlas 3, 0% snow, bottom +1 stone bedrock so lava at rb=1 is 100% visible)
    # ------------------------------------------------------------------
    e, w, h0, cells0, objs = load_nso_whole(97)
    h, cells = prepend_bottom_bedrock(w, h0, cells0, 111)
    specs.append(("co_an_cam_dia.json", {
        "zoneId": "mock_coancamdia",
        "displayName": "Cổ Ấn Cấm Địa",
        "sourceReference": f"NSO #{e['id']:03d} {e['name'].strip()} ({w}x{h}, visible bottom lava + mobs on all tiers)",
        "tileId": e["tile_id"],
        "width": w,
        "height": h,
        "cells": cells,
        "objects": objs,
        "closedLeftWall": True,
        "closedRightWall": True,
        "backdropStyle": "volcano",
        "defaultSpawnX": 4.00,
        "defaultSpawnY": 19.50,
        "cameraMaxRow": h - 1,
        "suspendedDecks": [],
        "bridges": [],
        "solidWalls": [],
        "roofWalkables": [],
        "waterZones": [],
        "props": [
            {"id": "ca_shrine_entry", "spriteKey": "prop_ancient_shrine", "x": 3.0, "y": 19.48, "sortingOrder": -18, "scale": 1.0, "flipX": False},
            {"id": "ca_skull_vault_w", "spriteKey": "prop_skull_mound", "x": 5.4, "y": 5.23, "sortingOrder": -18, "scale": 0.95, "flipX": False},
            {"id": "ca_skull_vault_e", "spriteKey": "prop_skull_mound", "x": 16.5, "y": 5.23, "sortingOrder": -18, "scale": 0.95, "flipX": True},
            {"id": "ca_brazier_boss_w", "spriteKey": "prop_brazier", "x": 6.8, "y": 2.23, "sortingOrder": -18, "scale": 1.0, "flipX": False},
            {"id": "ca_brazier_boss_e", "spriteKey": "prop_brazier", "x": 15.2, "y": 2.23, "sortingOrder": -18, "scale": 1.0, "flipX": False},
        ],
        "exits": [
            {
                "id": "exit_coan_to_xnc",
                "label": "Về Xích Nham Cốc",
                "x": 0.80,
                "y": 19.50,
                "destinationZoneId": "mock_xichnhamcoc",
                "destinationX": 36.45,
                "destinationY": 3.00,
                "side": "left",
            },
        ],
        "npcs": [],
        "mobPockets": [
            {"name": "CA_DaoVeTop", "mobTemplateId": 7, "count": 3, "minX": 12.6, "maxX": 16.6, "y": 19.50, "fixedAppearance": False, "linhBien": False},
            {"name": "CA_DaoVeUpperEast", "mobTemplateId": 7, "count": 2, "minX": 18.2, "maxX": 21.4, "y": 16.50, "fixedAppearance": False, "linhBien": False},
            {"name": "CA_DaoVeUpperWest", "mobTemplateId": 7, "count": 3, "minX": 5.5, "maxX": 10.2, "y": 16.50, "fixedAppearance": False, "linhBien": False},
            {"name": "CA_DaoVeMidHigh", "mobTemplateId": 7, "count": 3, "minX": 12.6, "maxX": 16.6, "y": 15.00, "fixedAppearance": False, "linhBien": False},
            {"name": "CA_DaoVeMidWest", "mobTemplateId": 7, "count": 3, "minX": 5.5, "maxX": 10.2, "y": 12.75, "fixedAppearance": False, "linhBien": False},
            {"name": "CA_DaoVeMidEast", "mobTemplateId": 7, "count": 2, "minX": 13.0, "maxX": 16.2, "y": 12.00, "fixedAppearance": False, "linhBien": False},
            {"name": "CA_DaoVeLowerEast", "mobTemplateId": 7, "count": 3, "minX": 17.0, "maxX": 21.4, "y": 10.50, "fixedAppearance": False, "linhBien": False},
            {"name": "CA_DaoVeLowerMid", "mobTemplateId": 7, "count": 3, "minX": 12.5, "maxX": 16.8, "y": 8.25, "fixedAppearance": False, "linhBien": False},
            {"name": "CA_DaoVeVault", "mobTemplateId": 7, "count": 5, "minX": 3.5, "maxX": 17.5, "y": 5.25, "fixedAppearance": False, "linhBien": False},
            {"name": "HT_Boss", "mobTemplateId": 8, "count": 1, "minX": 7.5, "maxX": 17.5, "y": 2.25, "fixedAppearance": True, "linhBien": False},
        ],
        "interactables": [],
    }))

    return specs


def validate_all(specs: list[tuple[str, dict]]) -> None:
    by_zone = {data["zoneId"]: data for _, data in specs}
    exit_ys = set()
    errors = []

    for fname, data in specs:
        zid = data["zoneId"]
        tid = data["tileId"]
        w, h, cells = data["width"], data["height"], data["cells"]

        if len(cells) != w * h:
            errors.append(f"{fname}: len(cells)={len(cells)} != {w*h}")

        if tid == 3:
            snow = [c for c in cells if c in T_SNOW_ATLAS3]
            if snow:
                errors.append(f"{fname}: contains {len(snow)} forbidden Atlas 3 snow tiles ({sorted(set(snow))[:8]})")

        if zid == "mock_suonghoa":
            for mp in data["mobPockets"]:
                if mp["count"] > 3:
                    errors.append(f"{zid} mobPocket {mp['name']} count={mp['count']} > 3 (max 3 required)")

        if zid == "mock_coancamdia" and any(i["id"] == "gate_coan_boss" for i in data["interactables"]):
            errors.append(f"{zid} must not have redundant gate_coan_boss")

        def check_point(d: dict, kind_label: str, px: float, py: float):
            dtid, dw, dh, dcells = d["tileId"], d["width"], d["height"], d["cells"]
            col = max(0, min(dw - 1, int(px / TILE_SIZE)))
            rb = int(round(py / TILE_SIZE)) - 1
            if not has_top_at(dtid, dcells, dw, dh, col, rb):
                errors.append(f"{zid} {kind_label} at ({px:.2f}, {py:.2f}) -> col={col}, rb={rb} lacks T_TOP!")

        check_point(data, "defaultSpawn", data["defaultSpawnX"], data["defaultSpawnY"])
        for ex in data["exits"]:
            dist = math.hypot(data["defaultSpawnX"] - ex["x"], data["defaultSpawnY"] - ex["y"])
            if dist < 2.5:
                errors.append(f"{zid} defaultSpawn is only {dist:.2f}u from exit {ex['id']} (need >= 2.5u)")

        for ex in data["exits"]:
            check_point(data, f"exit:{ex['id']}", ex["x"], ex["y"])
            exit_ys.add(round(ex["y"] * 100))
            dst = by_zone[ex["destinationZoneId"]]
            check_point(dst, f"exit_dst:{ex['id']}->{dst['zoneId']}", ex["destinationX"], ex["destinationY"])
            back_match = [de for de in dst["exits"] if de["destinationZoneId"] == zid]
            for dst_ex in back_match:
                dist = math.hypot(ex["destinationX"] - dst_ex["x"], ex["destinationY"] - dst_ex["y"])
                if dist < 0.75 or dist > 1.80:
                    errors.append(f"{zid} {ex['id']} arrival ({ex['destinationX']},{ex['destinationY']}) is {dist:.2f}u from paired {dst['zoneId']}.{dst_ex['id']} (expected 0.75..1.80u)")

        for npc in data["npcs"]:
            check_point(data, f"npc:{npc['npcId']}", npc["x"], npc["y"])

        for inter in data["interactables"]:
            check_point(data, f"inter:{inter['id']}", inter["x"], inter["y"])

        for prop in data.get("props", []):
            sk = prop["spriteKey"]
            if sk == "prop_seal_pillar":
                errors.append(f"{zid} prop {prop['id']}: prop_seal_pillar is reserved for Q11 SealPlacement interactables")
                continue
            col = max(0, min(w - 1, int(prop["x"] / TILE_SIZE)))
            rb_self = int(round((prop["y"] + 0.02) / TILE_SIZE))
            rb_under = rb_self - 1
            if not has_top_at(tid, cells, w, h, col, rb_under):
                errors.append(f"{zid} prop:{prop['id']} at ({prop['x']:.2f}, {prop['y']:.2f}) -> col={col}, rb={rb_under} lacks T_TOP!")
                continue
            if has_top_at(tid, cells, w, h, col, rb_self):
                errors.append(f"{zid} prop:{prop['id']} buried inside solid T_TOP at col={col}, rb={rb_self}!")
            at_tile = cells[(h - 1 - rb_self) * w + col] if 0 <= rb_self < h else 0
            if at_tile in (82, 103, 104):
                errors.append(f"{zid} prop:{prop['id']} overlaps spike/column tile #{at_tile} at col={col}, rb={rb_self}!")
            under_tile = cells[(h - 1 - rb_under) * w + col] if 0 <= rb_under < h else 0
            plant_keys = (
                "prop_grass_tuft",
                "landmark_herb_plant",
                "prop_dead_stump",
                "prop_dead_branch_tall",
                "landmark_dead_pine",
            )
            if sk in plant_keys or sk.startswith("landmark_tree_") or sk.startswith("prop_vine_"):
                if tid == 3:
                    errors.append(f"{zid} prop:{prop['id']} ({sk}) is a plant/vine not allowed in volcanic cave tileId=3!")
                if under_tile in (3, 54, 109, 111, 136, 142):
                    errors.append(f"{zid} prop:{prop['id']} ({sk}) cannot grow on stone/bridge tile #{under_tile}!")
            if sk in ("landmark_rock_monolith", "prop_skull_mound", "prop_ancient_shrine", "prop_brazier") and under_tile in (3, 142):
                errors.append(f"{zid} prop:{prop['id']} ({sk}) cannot sit on thin bridge tile #{under_tile}!")
            for inter in data["interactables"]:
                if inter["kind"] in ("QuestProp", "SealPlacement"):
                    if math.hypot(prop["x"] - inter["x"], prop["y"] - inter["y"]) < 1.0:
                        errors.append(f"{zid} prop:{prop['id']} overlaps {inter['kind']} {inter['id']} (<1.0u)!")

        for mp in data["mobPockets"]:
            rb = int(round(mp["y"] / TILE_SIZE)) - 1
            c0 = max(1, int(math.floor(mp["minX"] / TILE_SIZE)))
            c1 = min(w - 2, int(math.floor(mp["maxX"] / TILE_SIZE)))
            for col in range(c0, c1 + 1):
                if not has_top_at(tid, cells, w, h, col, rb):
                    errors.append(f"{zid} mobPocket {mp['name']} col={col} rb={rb} (y={mp['y']:.2f}) lacks T_TOP!")
                for body_rb in (rb + 1, rb + 2):
                    if body_rb < h - 1:
                        bt = cells[(h - 1 - body_rb) * w + col]
                        if bt in T_DIE[tid]:
                            errors.append(f"{zid} mobPocket {mp['name']} col={col} rb={body_rb} overlaps T_DIE tile #{bt}!")
                        # Atlas 2 earth fill (22/23), timber pillars (55), and mountain slopes (108..116) have no T_LEFT/T_RIGHT walls
                        is_blocking_solid = bt in T_SOLID[tid] and not (tid == 2 and (bt in (1, 22, 23, 55) or bt in range(108, 117)))
                        if is_blocking_solid:
                            errors.append(f"{zid} mobPocket {mp['name']} col={col} rb={body_rb} overlaps blocking T_SOLID tile #{bt}!")
            if mp["count"] > 1 and not mp.get("fixedAppearance", False) and (mp["maxX"] - mp["minX"]) < 1.5:
                errors.append(f"{zid} mobPocket {mp['name']} patrol span {mp['maxX'] - mp['minX']:.2f}u < 1.5u")

    if len(exit_ys) < 4:
        errors.append(f"Only {len(exit_ys)} distinct exit elevations ({sorted(y/100 for y in exit_ys)}), need >= 4")

    if errors:
        raise SystemExit("VALIDATION FAILED:\n  " + "\n  ".join(errors))


def write_outputs(specs: list[tuple[str, dict]]) -> None:
    for fname, data in specs:
        out_path = OUT_DIR / fname
        out_path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print(f"Wrote {out_path.name}: {data['zoneId']} | {data['sourceReference']} | mobs={sum(m['count'] for m in data['mobPockets'])} | objs={len(data['objects'])}")


if __name__ == "__main__":
    all_specs = build_all_maps()
    validate_all(all_specs)
    write_outputs(all_specs)
    print("All 8 customized compact NSO canonical maps validated cleanly.")
