#!/usr/bin/env python3
"""
Slices, pixelizes, and hollows the 14 HUD supplement sprites from art-source/ui/hud-supplement-hd.png
using Huyền Lộ's NSO pixel-art pipeline, writes PNGs into art/non-map/ui/sprites/,
updates art/non-map/ui/manifest.json with exact nine-slice borders, and saves a 4x
visual inspection board at art-source/ui/hud-supplement-sheet.png.
"""
import hashlib
import json
import math
from collections import deque
from pathlib import Path
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

ROOT = Path(__file__).resolve().parents[3]
SPRITES_DIR = ROOT / "art/non-map/ui/sprites"
MANIFEST_PATH = ROOT / "art/non-map/ui/manifest.json"
ART_SOURCE_UI = ROOT / "art-source/ui"
HD_SHEET_PATH = ART_SOURCE_UI / "hud-supplement-hd.png"
SERVICE_SHEET = ART_SOURCE_UI / "arena-services-hd.png"
NAVIGATION_SHEET = ART_SOURCE_UI / "arena-navigation-hd.png"
POINTER_MASTER = ART_SOURCE_UI / "arena-pointer-hd.png"
SKILL_SAMPLE_PATH = ROOT / "apps/client-unity/Assets/GameArt/UI/SkillIcons/skill_sword_1.png"

INK = "#17121b"

# Exact tight source rectangles on the 1536x1024 transparent RGBA sheet
RECT_BAR = (77, 66, 1034, 152)
RECT_PILL = (1097, 64, 1450, 156)
RECT_SLOT = (314, 209, 559, 447)
RECT_SUBPANEL = (964, 209, 1217, 445)

UTIL_SPECS = [
    ("util-bag", (121, 507, 302, 701)),
    ("util-settings", (469, 766, 691, 976)),
]


SERVICE_PARTS = {5: "npc-talk", 6: "util-auto", 7: "enhance-spark"}


def sha256_file(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(65536), b""):
            h.update(chunk)
    return h.hexdigest()


def pixelize_frame(sheet: Image.Image, rect: tuple[int, int, int, int], size: tuple[int, int]) -> Image.Image:
    crop = sheet.crop(rect).convert("RGBA")
    reduced = crop.resize(size, Image.Resampling.LANCZOS)
    mask = reduced.getchannel("A").point(lambda a: 255 if a >= 128 else 0)
    rgb = ImageEnhance.Sharpness(reduced.convert("RGB")).enhance(1.2)
    out = Image.new("RGBA", size, (0, 0, 0, 0))
    out.paste(rgb, (0, 0), mask)
    return out


def pixelize_util_icon(sheet: Image.Image, rect: tuple[int, int, int, int], size: int = 32, content_box: int = 28) -> Image.Image:
    crop = sheet.crop(rect).convert("RGBA")
    bounds = crop.getchannel("A").point(lambda a: 255 if a >= 64 else 0).getbbox()
    if bounds:
        crop = crop.crop(bounds)
    scale = content_box / max(crop.size)
    target = (max(1, round(crop.width * scale)), max(1, round(crop.height * scale)))
    reduced = crop.resize(target, Image.Resampling.LANCZOS)
    mask = reduced.getchannel("A").point(lambda a: 255 if a >= 128 else 0)
    rgb = ImageEnhance.Sharpness(reduced.convert("RGB")).enhance(1.25)

    canvas = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    x = (size - reduced.width) // 2
    y = (size - reduced.height) // 2
    canvas.paste(rgb, (x, y), mask)

    edge = canvas.getchannel("A").filter(ImageFilter.MaxFilter(3))
    outlined = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    outlined.paste(INK, mask=edge)
    outlined.alpha_composite(canvas)
    return outlined


def rgb_dist(c1: tuple[int, ...], c2: tuple[int, ...]) -> float:
    return math.sqrt((c1[0] - c2[0]) ** 2 + (c1[1] - c2[1]) ** 2 + (c1[2] - c2[2]) ** 2)


def hollow_interior(img: Image.Image, seed: tuple[int, int], is_bar: bool) -> Image.Image:
    out = img.copy()
    px = out.load()
    w, h = out.size
    center_rgb = px[seed[0], seed[1]][:3]
    visited = set([seed])
    q = deque([seed])
    cleared = 0

    while q:
        cx, cy = q.popleft()
        px[cx, cy] = (0, 0, 0, 0)
        cleared += 1
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = cx + dx, cy + dy
            if 0 <= nx < w and 0 <= ny < h and (nx, ny) not in visited:
                r, g, b, a = px[nx, ny]
                if a == 0:
                    continue
                if is_bar:
                    is_interior = (r < 95 and g < 85 and b < 105) or rgb_dist((r, g, b), center_rgb) < 45
                else:
                    is_interior = r < 95 and rgb_dist((r, g, b), center_rgb) < 45
                if is_interior:
                    visited.add((nx, ny))
                    q.append((nx, ny))

    assert cleared > 100, f"Hollowing cleared too few pixels ({cleared})"
    return out


def outline_silhouette(im: Image.Image) -> Image.Image:
    edge = im.getchannel("A").filter(ImageFilter.MaxFilter(3))
    out = Image.new("RGBA", im.size, (0, 0, 0, 0))
    out.paste(INK, mask=edge)
    out.alpha_composite(im)
    return out


def make_beveled_square(size: int, rim_px: int, bg_rgb: tuple[int, int, int], bg_hi_rgb: tuple[int, int, int]) -> Image.Image:
    im = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    px = im.load()
    ink = (23, 18, 27, 255)
    b_hi = (248, 233, 198, 255)
    b_lt = (224, 193, 146, 255)
    b_md = (166, 122, 82, 255)
    b_dk = (112, 76, 46, 255)

    for y in range(size):
        for x in range(size):
            # 1px corner chamfer
            if (x == 0 or x == size - 1) and (y == 0 or y == size - 1):
                continue
            d = min(x, y, size - 1 - x, size - 1 - y)
            if d == 0 or (x == 1 and y == 1) or (x == size - 2 and y == 1) or (x == 1 and y == size - 2) or (x == size - 2 and y == size - 2):
                px[x, y] = ink
            elif d <= rim_px:
                top_or_left = (y == d or x == d) and not (y == size - 1 - d or x == size - 1 - d)
                if d == 1:
                    px[x, y] = b_hi if (y == 1 and x < size - 2) else (b_lt if top_or_left else b_dk)
                elif d == rim_px:
                    px[x, y] = b_dk if top_or_left else b_md
                else:
                    px[x, y] = b_lt if top_or_left else b_md
            elif d == rim_px + 1:
                px[x, y] = ink
            else:
                # Dark plum-slate interior with crisp top/left subtle depth bevel
                if y == rim_px + 2 or x == rim_px + 2:
                    px[x, y] = (bg_rgb[0] - 8, bg_rgb[1] - 6, bg_rgb[2] - 8, 255)
                elif y == size - rim_px - 3:
                    px[x, y] = (bg_hi_rgb[0], bg_hi_rgb[1], bg_hi_rgb[2], 255)
                else:
                    px[x, y] = (bg_rgb[0], bg_rgb[1], bg_rgb[2], 255)
    return im


def make_gradient_bar(width: int, height: int, rows_rgba: list[tuple[int, int, int, int]]) -> Image.Image:
    im = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    px = im.load()
    for y in range(height):
        c = rows_rgba[min(y, len(rows_rgba) - 1)]
        for x in range(width):
            px[x, y] = c
    return im


def make_world_exit_arrow() -> Image.Image:
    im = Image.new("RGBA", (26, 22), (0, 0, 0, 0))
    px = im.load()
    # Trailing jade chevron + leading warm gold chevron pointing right
    for x in range(3, 22):
        for y in range(2, 20):
            dy = abs(y - 10)
            # Leading bright gold chevron tip at x=21
            d_gold = (21 - x) - dy
            if 0 <= d_gold <= 3 and x >= 11:
                px[x, y] = (255, 244, 184, 255) if y < 10 else ((232, 184, 75, 255) if y == 10 else (178, 118, 34, 255))
            # Trailing jade chevron tip at x=12
            d_jade = (12 - x) - dy
            if 0 <= d_jade <= 2 and dy <= 6 and x >= 3:
                px[x, y] = (146, 255, 194, 255) if y < 10 else (46, 178, 108, 255)
    return outline_silhouette(im)


def make_quest_guide_arrow() -> Image.Image:
    im = Image.new("RGBA", (24, 24), (0, 0, 0, 0))
    px = im.load()
    # Crisp bright amber-gold pixel arrow pointing right (rotatable at runtime)
    for y in range(3, 21):
        dy = abs(y - 12)
        for x in range(3, 21):
            # Tail shaft
            if 3 <= x <= 11 and dy <= 2:
                px[x, y] = (255, 242, 166, 255) if y <= 11 else (204, 136, 36, 255)
            # Arrow head (tip at x=20)
            if 11 <= x <= 20 and dy <= (20 - x):
                if dy == (20 - x) and y <= 12:
                    px[x, y] = (255, 248, 198, 255)
                elif y <= 11:
                    px[x, y] = (252, 210, 74, 255)
                else:
                    px[x, y] = (196, 124, 30, 255)
    return outline_silhouette(im)


def build_inspection_board(
    sprites: dict[str, Image.Image],
) -> Image.Image:
    meter_hp_path = SPRITES_DIR / "meter-hp.png"
    meter_hp = Image.open(meter_hp_path).convert("RGBA") if meter_hp_path.exists() else None
    sample_skill = Image.open(SKILL_SAMPLE_PATH).convert("RGBA") if SKILL_SAMPLE_PATH.exists() else None

    scale = 4
    w, h = 1120, 1310
    board = Image.new("RGBA", (w, h), (24, 26, 36, 255))
    draw = ImageDraw.Draw(board)

    # Subtle checkerboard background patch behind frames so hollow alpha is unmistakable
    def draw_checker(rx: int, ry: int, rw: int, rh: int, cell: int = 8):
        for yy in range(ry, ry + rh, cell):
            for xx in range(rx, rx + rw, cell):
                c = (38, 42, 56, 255) if ((xx // cell + yy // cell) & 1) == 0 else (50, 55, 72, 255)
                draw.rectangle((xx, yy, min(rx + rw - 1, xx + cell - 1), min(ry + rh - 1, yy + cell - 1)), fill=c)

    def paste_4x(im: Image.Image, x: int, y: int, label: str, checker: bool = False):
        up = im.resize((im.width * scale, im.height * scale), Image.Resampling.NEAREST)
        if checker:
            draw_checker(x - 4, y - 4, up.width + 8, up.height + 8)
        board.paste(up, (x, y), up)
        draw.text((x, y + up.height + 6), f"{label} ({im.width}x{im.height})", fill=(235, 224, 198, 255))

    draw.text((20, 14), "Huyen Lo - Pixelized HD HUD Supplement Sheet (4x Nearest Preview)", fill=(255, 227, 162, 255))

    # Row 1: Bar BG, Hollow Bar Frame, Composite Bar
    paste_4x(sprites["hud-bar-bg"], 20, 48, "hud-bar-bg")
    paste_4x(sprites["hud-bar-frame"], 20, 156, "hud-bar-frame (hollow)", checker=True)

    comp_bar = sprites["hud-bar-bg"].copy()
    if meter_hp:
        hp_crop = meter_hp.resize((166, 12), Image.Resampling.NEAREST)
        comp_bar.paste(hp_crop, (9, 4), hp_crop)
    comp_bar.alpha_composite(sprites["hud-bar-frame"])
    paste_4x(comp_bar, 20, 264, "composite bar (bg + hp + frame)")

    # Right side upper: Pill BG, Subpanel
    paste_4x(sprites["hud-pill-bg"], 800, 48, "hud-pill-bg")
    paste_4x(sprites["hud-subpanel"], 800, 196, "hud-subpanel")

    # Row 2: Slot BG, Hollow Slot Frame, Composite Slot
    paste_4x(sprites["hud-slot-bg"], 20, 386, "hud-slot-bg")
    paste_4x(sprites["hud-slot-frame-overlay"], 260, 386, "hud-slot-frame-overlay (hollow)", checker=True)

    comp_slot = sprites["hud-slot-bg"].copy()
    if sample_skill:
        sk = sample_skill.resize((40, 40), Image.Resampling.NEAREST)
        comp_slot.paste(sk, (4, 4), sk)
    comp_slot.alpha_composite(sprites["hud-slot-frame-overlay"])
    paste_4x(comp_slot, 540, 386, "composite slot (bg + skill + frame)")

    # Row 3: 8 Utility icons (32x32 -> 128x128)
    ux = 20
    uy = 602
    for key in [key for key, _ in UTIL_SPECS] + ["util-auto"]:
        paste_4x(sprites[key], ux, uy, key, checker=False)
        ux += 136

    # Row 4: New NSO square tiles, element/EXP meters, strong focus pin & directional arrows
    paste_4x(sprites["hud-util-btn"], 20, 764, "hud-util-btn")
    paste_4x(sprites["hud-action-square"], 200, 724, "hud-action-square")
    paste_4x(sprites["arena-target"], 450, 796, "arena-target")
    paste_4x(sprites["world-exit-arrow"], 580, 790, "world-exit-arrow")
    paste_4x(sprites["quest-guide-arrow"], 720, 786, "quest-guide-arrow")
    paste_4x(sprites["meter-mob-fire"], 840, 740, "meter-mob-fire")
    paste_4x(sprites["meter-mob-ice"], 840, 800, "meter-mob-ice")
    paste_4x(sprites["meter-exp-bright"].resize((104, 10), Image.Resampling.NEAREST), 420, 896, "meter-exp-bright")

    for index, key in enumerate(SERVICE_PARTS.values()):
        paste_4x(sprites[key], 20 + index * 136, 966, key)

    for index, key in enumerate(("arena-target", "arena-focus", "arena-key", "arena-next", "arena-confirm", "arena-quantity")):
        paste_4x(sprites[key], 20 + index * 176, 1120, key)
    return board


def main():
    assert HD_SHEET_PATH.exists(), f"Missing HD source sheet at {HD_SHEET_PATH}"
    SPRITES_DIR.mkdir(parents=True, exist_ok=True)
    ART_SOURCE_UI.mkdir(parents=True, exist_ok=True)

    with Image.open(HD_SHEET_PATH) as src:
        hd = src.convert("RGBA")

    hud_bar_bg = pixelize_frame(hd, RECT_BAR, (184, 20))
    hud_bar_frame = hollow_interior(hud_bar_bg, (92, 10), is_bar=True)
    assert hud_bar_frame.getpixel((92, 10))[3] == 0, "hud-bar-frame center not transparent"
    for bx, by in ((92, 1), (92, 18), (5, 10), (178, 10)):
        assert hud_bar_frame.getpixel((bx, by))[3] == 255, f"hud-bar-frame rim broken at {(bx, by)}"

    hud_slot_bg = pixelize_frame(hd, RECT_SLOT, (48, 48))
    hud_slot_frame = hollow_interior(hud_slot_bg, (24, 24), is_bar=False)
    assert hud_slot_frame.getpixel((24, 24))[3] == 0, "hud-slot-frame center not transparent"
    for bx, by in ((24, 2), (24, 45), (2, 24), (45, 24), (5, 5), (42, 42)):
        assert hud_slot_frame.getpixel((bx, by))[3] == 255, f"hud-slot-frame rim broken at {(bx, by)}"

    hud_pill_bg = pixelize_frame(hd, RECT_PILL, (64, 28))
    hud_subpanel = pixelize_frame(hd, RECT_SUBPANEL, (64, 64))

    hud_util_btn = make_beveled_square(36, 2, (38, 32, 46), (48, 40, 58))
    hud_action_square = make_beveled_square(56, 3, (43, 36, 53), (58, 48, 70))
    meter_exp_bright = make_gradient_bar(174, 10, [
        (154, 255, 200, 255), (79, 227, 146, 255), (79, 227, 146, 255),
        (36, 181, 102, 255), (36, 181, 102, 255), (36, 181, 102, 255),
        (36, 181, 102, 255), (24, 133, 73, 255), (24, 133, 73, 255), (15, 89, 49, 255),
    ])
    meter_mob_fire = make_gradient_bar(64, 10, [
        (255, 194, 122, 255), (255, 107, 56, 255), (255, 107, 56, 255),
        (224, 53, 34, 255), (224, 53, 34, 255), (224, 53, 34, 255),
        (224, 53, 34, 255), (168, 30, 24, 255), (168, 30, 24, 255), (110, 17, 18, 255),
    ])
    meter_mob_ice = make_gradient_bar(64, 10, [
        (212, 247, 255, 255), (98, 213, 255, 255), (98, 213, 255, 255),
        (36, 148, 227, 255), (36, 148, 227, 255), (36, 148, 227, 255),
        (36, 148, 227, 255), (24, 98, 168, 255), (24, 98, 168, 255), (16, 60, 115, 255),
    ])
    world_exit_arrow = make_world_exit_arrow()
    quest_guide_arrow = make_quest_guide_arrow()

    items = [
        ("hud-bar-bg", hud_bar_bg, [12, 4, 12, 4], "hud-supplement-hd.png", None),
        ("hud-bar-frame", hud_bar_frame, [12, 4, 12, 4], "hud-supplement-hd.png", None),
        ("hud-slot-bg", hud_slot_bg, [12, 12, 12, 12], "hud-supplement-hd.png", None),
        ("hud-slot-frame-overlay", hud_slot_frame, [12, 12, 12, 12], "hud-supplement-hd.png", None),
        ("hud-pill-bg", hud_pill_bg, [12, 6, 12, 6], "hud-supplement-hd.png", None),
        ("hud-subpanel", hud_subpanel, [10, 10, 10, 10], "hud-supplement-hd.png", None),
        ("hud-util-btn", hud_util_btn, [6, 6, 6, 6], "hud-supplement-sheet.png", None),
        ("hud-action-square", hud_action_square, [8, 8, 8, 8], "hud-supplement-sheet.png", None),
        ("meter-exp-bright", meter_exp_bright, None, "hud-supplement-sheet.png", None),
        ("meter-mob-fire", meter_mob_fire, None, "hud-supplement-sheet.png", None),
        ("meter-mob-ice", meter_mob_ice, None, "hud-supplement-sheet.png", None),
        ("world-exit-arrow", world_exit_arrow, None, "hud-supplement-sheet.png", None),
        ("quest-guide-arrow", quest_guide_arrow, None, "hud-supplement-sheet.png", None),
    ]
    for key, rect in UTIL_SPECS:
        items.append((key, pixelize_util_icon(hd, rect), None, "hud-supplement-hd.png", None))

    with Image.open(SERVICE_SHEET) as source:
        services = source.convert("RGBA")
    for index, key in SERVICE_PARTS.items():
        col, row = index % 4, index // 4
        rect = (services.width * col // 4, services.height * row // 2,
                services.width * (col + 1) // 4, services.height * (row + 1) // 2)
        sprite = pixelize_util_icon(services, rect, content_box=26)
        assert sprite.getchannel("A").getbbox(), key
        items.append((key, sprite, None, f"art-source/ui/{SERVICE_SHEET.name}", None))

    with Image.open(NAVIGATION_SHEET) as source:
        navigation = source.convert("RGBA")
    navigation_parts = (
        ("arena-target", (13, 7), None, "bottom-center"),
        ("arena-focus", (40, 40), [3, 3, 3, 3], None),
        ("arena-key", (40, 18), [7, 5, 7, 5], None),
        ("arena-next", (14, 7), None, None),
        ("arena-confirm", (14, 12), None, None),
        ("arena-quantity", (18, 14), None, None),
    )
    for index, (key, size, border, pivot) in enumerate(navigation_parts):
        row, col = divmod(index, 3)
        w, h = navigation.width // 3, navigation.height // 2
        source_path = NAVIGATION_SHEET
        if key == "arena-target":
            source_path = POINTER_MASTER
            with Image.open(source_path) as source:
                cell = source.convert("RGBA")
        else:
            cell = navigation.crop((w * col, h * row, w * (col + 1), h * (row + 1)))
        bounds = cell.getchannel("A").point(lambda a: 255 if a >= 200 else 0).getbbox()
        assert bounds, key
        sprite = pixelize_frame(cell, bounds, size)
        assert sprite.getchannel("A").getbbox(), key
        items.append((key, sprite, border, f"art-source/ui/{source_path.name}", pivot))

    manifest = json.loads(MANIFEST_PATH.read_text(encoding="utf-8"))
    for old_key in ("focus-pinned-strong", "npc-trade", "npc-enhance", "npc-transfer", "npc-storage", "npc-rest"):
        manifest["sprites"].pop(old_key, None)
    sprites_meta = manifest["sprites"]
    for tab_key in ("tab-active", "tab-idle"):
        if tab_key in sprites_meta:
            sprites_meta[tab_key]["nine_slice_ltrb"] = [14, 6, 14, 6]

    sprite_map = {}
    for key, img, ltrb, src_name, pivot_mode in items:
        sprite_map[key] = img
        out_path = SPRITES_DIR / f"{key}.png"
        img.save(out_path)
        entry = {
            "file": f"sprites/{key}.png",
            "size": [img.width, img.height],
            "sha256": sha256_file(out_path),
            "source": src_name,
        }
        if ltrb:
            entry["nine_slice_ltrb"] = ltrb
        if pivot_mode:
            entry["pivot"] = pivot_mode
        sprites_meta[key] = entry

    MANIFEST_PATH.write_text(json.dumps(manifest, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

    board = build_inspection_board(sprite_map)
    board.save(ART_SOURCE_UI / "hud-supplement-sheet.png")
    print(f"PASS: wrote {len(items)} HUD supplement sprites + updated manifest.json")


if __name__ == "__main__":
    main()
