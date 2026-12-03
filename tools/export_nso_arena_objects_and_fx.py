#!/usr/bin/env python3
"""Export verified density-3 NSO world objects, animated effect strips, and Boss sheets for CombatArena."""

import json
import os
import re
import shutil
from PIL import Image

REPO_ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
NSO_ROOT = os.path.join(REPO_ROOT, "research", "SRC NSOACE FIX")
NSO_SQL = os.path.join(NSO_ROOT, "nsoz.sql")
IMG_ROOT = os.path.join(NSO_ROOT, "Data", "Img")

OUT_ARENA = os.path.join(REPO_ROOT, "apps", "client-unity", "Assets", "GameArt", "Probes", "CombatArena")
OUT_OBJECTS = os.path.join(OUT_ARENA, "WorldObjects")
MANIFEST_PATH = os.path.join(REPO_ROOT, "tools", "nso_arena_export_manifest.json")

SCALE = 3


def load_sql():
    with open(NSO_SQL, "r", encoding="utf-8", errors="ignore") as f:
        return f.read()


def parse_effect_data(sql_text, effect_id):
    block = sql_text[sql_text.find("INSERT INTO `effect_data`"):sql_text.find("INSERT INTO `effect_data_auto`")]
    m = re.search(rf"\({effect_id},\s*'([^']+)',\s*'([^']+)',\s*'([^']+)',\s*'([^']+)'\)", block)
    if not m:
        raise ValueError(f"effect_data id={effect_id} not found")
    sprites = {s["id"]: s for s in json.loads(m.group(1).replace('\\"', '"'))}
    frames = json.loads(m.group(2).replace('\\"', '"'))
    return sprites, frames


def parse_effect_auto(sql_text, effect_id):
    start = sql_text.find("INSERT INTO `effect_data_auto`")
    block = sql_text[start:start + 150000]
    m = re.search(rf"\({effect_id},\s*'([^']+)',\s*'([^']+)',\s*'([^']+)'\)", block)
    if not m:
        raise ValueError(f"effect_data_auto id={effect_id} not found")
    sprites = {s["id"]: s for s in json.loads(m.group(1).replace('\\"', '"'))}
    frames = json.loads(m.group(2).replace('\\"', '"'))
    return sprites, frames


def parse_mob(sql_text, mob_id):
    block = sql_text[sql_text.find("INSERT INTO `monster`"):sql_text.find("INSERT INTO `npc`")]
    m = re.search(
        rf"\({mob_id},\s*'([^']+)',\s*(\d+),\s*(\d+),\s*\d+,\s*\d+,\s*\d+,\s*\d+,\s*\d+,\s*\d+,\s*'([^']*)',\s*'([^']*)',\s*'([^']*)',\s*'([^']*)',\s*'([^']*)'",
        block,
    )
    if not m:
        raise ValueError(f"monster id={mob_id} not found")
    sprites = {s["id"]: s for s in json.loads(m.group(6).replace('\\"', '"'))}
    frames = json.loads(m.group(7).replace('\\"', '"'))
    move = json.loads(m.group(4).replace('\\"', '"')) if m.group(4) else []
    attack = json.loads(m.group(5).replace('\\"', '"')) if m.group(5) else []
    return m.group(1), sprites, frames, move, attack


def composite_strip(src_img_path, sprites, frames, out_path, flip_horizontally=False):
    sheet = Image.open(src_img_path).convert("RGBA")
    non_empty_indices = [i for i, fr in enumerate(frames) if fr]
    if not non_empty_indices:
        raise ValueError(f"All frames empty in {src_img_path}")

    min_x = min(
        part["dx"] * SCALE
        for i in non_empty_indices
        for part in frames[i]
        if part["id"] in sprites
    )
    min_y = min(
        part["dy"] * SCALE
        for i in non_empty_indices
        for part in frames[i]
        if part["id"] in sprites
    )
    max_x = max(
        (part["dx"] + sprites[part["id"]]["w"]) * SCALE
        for i in non_empty_indices
        for part in frames[i]
        if part["id"] in sprites
    )
    max_y = max(
        (part["dy"] + sprites[part["id"]]["h"]) * SCALE
        for i in non_empty_indices
        for part in frames[i]
        if part["id"] in sprites
    )

    pad = 4
    min_x -= pad
    min_y -= pad
    max_x += pad
    max_y += pad
    cell_w = max_x - min_x
    cell_h = max_y - min_y

    # Export every frame index (for Boss compatibility with move/attack indices) or only non-empty for FX
    # Wait: for Bosses, keep exact non-empty frames cleanly mapped, or keep N frames (filling empty with clone of 0)
    count = len(frames)
    strip = Image.new("RGBA", (cell_w * count, cell_h), (0, 0, 0, 0))

    for i in range(count):
        fr = frames[i] if frames[i] else frames[non_empty_indices[0]]
        cell = Image.new("RGBA", (cell_w, cell_h), (0, 0, 0, 0))
        # Draw parts back-to-front (onTop == 0 first, then onTop != 0 preserving order)
        ordered = sorted(fr, key=lambda p: 1 if p.get("onTop", 0) else 0)
        for part in ordered:
            sp = sprites.get(part["id"])
            if not sp:
                continue
            sx, sy, sw, sh = sp["x"] * SCALE, sp["y"] * SCALE, sp["w"] * SCALE, sp["h"] * SCALE
            crop = sheet.crop((sx, sy, sx + sw, sy + sh))
            if part.get("flip", 0) == 1:
                crop = crop.transpose(Image.FLIP_LEFT_RIGHT)
            px = part["dx"] * SCALE - min_x
            py = part["dy"] * SCALE - min_y
            cell.alpha_composite(crop, (px, py))
        if flip_horizontally:
            cell = cell.transpose(Image.FLIP_LEFT_RIGHT)
        strip.paste(cell, (i * cell_w, 0))

    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    strip.save(out_path)
    pivot_x = max(0.0, min(1.0, (0 - min_x) / float(cell_w)))
    if flip_horizontally:
        pivot_x = 1.0 - pivot_x
    pivot_y = max(0.0, min(1.0, (max_y - 0) / float(cell_h)))
    return {
        "frameCount": count,
        "cellWidth": cell_w,
        "cellHeight": cell_h,
        "pivotX": round(pivot_x, 6),
        "pivotY": round(pivot_y, 6),
    }


def main():
    os.makedirs(OUT_OBJECTS, exist_ok=True)
    sql = load_sql()
    manifest = {"objects": {}, "effects": {}}

    # 1. Standalone NSO Objects & Loot icons (density-3 originals)
    static_copies = {
        "obj_supply_shrine": os.path.join(IMG_ROOT, "Object/3/0.png"),
        "obj_safe_pillar": os.path.join(IMG_ROOT, "Object/3/2.png"),
        "obj_gate": os.path.join(IMG_ROOT, "Object/3/12.png"),
        "obj_chest": os.path.join(IMG_ROOT, "Object/3/13.png"),
        "obj_gold_coin": os.path.join(IMG_ROOT, "Small/3/Small493.png"),
        "obj_loot_pouch": os.path.join(IMG_ROOT, "Small/3/Small1227.png"),
    }
    for key, src in static_copies.items():
        dst = os.path.join(OUT_OBJECTS, f"{key}.png")
        shutil.copyfile(src, dst)
        with Image.open(dst) as im:
            w, h = im.size
        pivot_y = 0.08 if key.startswith("obj_") and key not in ("obj_gold_coin", "obj_loot_pouch") else 0.5
        manifest["objects"][key] = {"width": w, "height": h, "pivotX": 0.5, "pivotY": pivot_y}

    # 2. Animated NSO Effects (World interactables + Boss141 Huyền Nham Cự Thú)
    fx_specs = [
        ("fx_ring_portal", "effect_data", 91, os.path.join(IMG_ROOT, "Effect/3/91.png")),
        ("fx_ring_fire", "effect_data", 93, os.path.join(IMG_ROOT, "Effect/3/93.png")),
        ("fx_ring_meteor", "effect_data", 94, os.path.join(IMG_ROOT, "Effect/3/94.png")),
        ("fx_ring_safe", "effect_data", 96, os.path.join(IMG_ROOT, "Effect/3/96.png")),
        ("fx_boss_eruption", "effect_data_auto", 2, os.path.join(IMG_ROOT, "EffectAuto/3/2.png")),
        ("fx_boss_claw", "effect_data_auto", 3, os.path.join(IMG_ROOT, "EffectAuto/3/3.png")),
        ("fx_boss_meteor", "effect_data_auto", 8, os.path.join(IMG_ROOT, "EffectAuto/3/8.png")),
    ]
    for key, table, eid, src_img in fx_specs:
        sprites, frames = parse_effect_data(sql, eid) if table == "effect_data" else parse_effect_auto(sql, eid)
        out_img = os.path.join(OUT_OBJECTS, f"{key}.png")
        info = composite_strip(src_img, sprites, frames, out_img)
        info["centered"] = True
        manifest["effects"][key] = info

    with open(MANIFEST_PATH, "w", encoding="utf-8") as f:
        json.dump(manifest, f, ensure_ascii=False, indent=2)
    print(f"Exported {len(manifest['objects'])} objects and {len(manifest['effects'])} effects -> {MANIFEST_PATH}")


if __name__ == "__main__":
    main()
