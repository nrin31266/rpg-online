"""Export the pixel UI kit from the three painted Huyền Lộ source sheets."""

import hashlib
import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

UI = Path(__file__).resolve().parent.parent / "ui"
POINT = Image.Resampling.NEAREST

# Insets are left, top, right, bottom in output pixels.
FRAMES = {
    "panel": ((44, 62, 895, 303), (304, 84), (21, 20, 20, 20)),
    "tooltip": ((933, 85, 1500, 284), (138, 43), (12, 12, 12, 12)),
    "button-normal": ((32, 365, 275, 468), (80, 26), (13, 9, 13, 9)),
    "button-hover": ((282, 365, 525, 468), (80, 26), (13, 9, 13, 9)),
    "button-pressed": ((533, 365, 772, 468), (80, 26), (13, 9, 13, 9)),
    "button-disabled": ((778, 365, 1018, 468), (80, 26), (13, 9, 13, 9)),
    "tab-active": ((1024, 362, 1267, 467), (73, 26)),
    "tab-idle": ((1268, 363, 1517, 467), (73, 26)),
    "banner": ((45, 508, 808, 609), (182, 24), (18, 9, 18, 9)),
    "divider": ((860, 521, 1491, 595), (166, 20)),
    "meter-track": ((46, 647, 1159, 730), (184, 20), (10, 7, 10, 7)),
    "meter-hp": ((45, 740, 1160, 807), (174, 10)),
    "meter-mp": ((45, 818, 1160, 887), (174, 10)),
    "meter-exp": ((45, 897, 1160, 966), (174, 10)),
    "scroll-track": ((1257, 642, 1322, 980), (11, 70), (0, 8, 0, 8)),
    "scroll-thumb": ((1376, 725, 1438, 886), (11, 29), (0, 6, 0, 6)),
}

SLOT_ROWS = (
    (("slot-item", (40, 40)), ("slot-skill", (40, 40)), ("slot-selection", (40, 40)),
     ("rarity-common", (40, 40)), ("rarity-uncommon", (40, 40)), ("rarity-rare", (40, 40))),
    (("rarity-epic", (40, 40)), ("keyboard-focus", (40, 40)), ("slot-unavailable-overlay", (40, 40)),
     ("cooldown-ring", (34, 34)), ("hud-level-badge", (44, 44)), ("keycap", (24, 18))),
    (("class-sword", (60, 57)), ("class-bow", (60, 57)), ("arrow-right", (18, 15)),
     ("arrow-double", (16, 15)), ("arrow-left", (16, 15)), ("close", (15, 15))),
)

GLYPH_ROWS = (
    (("equip-weapon", (24, 24)), ("equip-armor", (24, 24)), ("equip-ring", (24, 24)),
     ("equip-necklace", (24, 24)), ("equip-jade-charm", (24, 24))),
    (("equip-spirit-seal", (24, 24)), ("menu", (24, 24)), ("map-info", (24, 24)),
     ("chat", (24, 24)), ("enhance-star-on", (24, 24))),
    (("enhance-star-off", (24, 24)), ("focus-auto", (15, 13)), ("focus-pinned", (15, 13)),
     ("tracker-pin-on", (24, 24)), ("tracker-pin-off", (24, 24))),
    (("pending", (18, 18)), ("quest-bound", (18, 18)), ("special-gate", (22, 22)),
     ("tooltip-tail", (22, 18)), ("check", (19, 16))),
    (("cross", (16, 16)), ("lock", (16, 20)), ("unlock", (17, 20)),
     ("quest-available", (8, 22)), ("quest-ready", (14, 22))),
)

MARKERS = ("focus-auto", "focus-pinned")
OPEN_CENTER = {
    "slot-selection", "rarity-common", "rarity-uncommon", "rarity-rare",
    "rarity-epic", "keyboard-focus", "cooldown-ring", "enhance-star-off",
}

INK = "#17121b"
MUTED = "#bbafa1"
LIGHT = "#ffe3a2"


def reduce_art(master, name, rect, size, fixed_shape):
    art = master.crop(rect)
    bounds = art.getchannel("A").point(lambda value: 255 if value >= 128 else 0).getbbox()
    assert bounds, name
    art = art.crop(bounds)
    width, height = size
    marker = name in MARKERS
    if fixed_shape:
        art = art.resize(size, Image.Resampling.LANCZOS)
    else:
        padding = 2 if name.startswith("equip-") else 0
        available = (width - 2 * padding, height - 2 * padding)
        if marker:
            available = (13, 9 if name == "focus-auto" else 11)
        art.thumbnail(available, Image.Resampling.LANCZOS)

    mask = art.getchannel("A").point(lambda value: 255 if value >= 128 else 0)
    if marker:
        visible = mask.getbbox()
        assert visible, name
        art, mask = art.crop(visible), mask.crop(visible)
    x = (width - art.width) // 2
    y = height - 1 - art.height if marker else (height - art.height) // 2
    sprite = Image.new("RGBA", size)
    sprite.paste(art.convert("RGB"), (x, y), mask)
    if marker:
        # Keep a dark 1 px silhouette at the smallest world-marker size.
        edge = sprite.getchannel("A").filter(ImageFilter.MaxFilter(3))
        outline = Image.new("RGBA", size)
        outline.paste(INK, mask=edge)
        outline.alpha_composite(sprite)
        return outline
    return sprite


def build_assets(masters):
    assets = {}
    frames = "frames-hd.png"
    assert masters[frames].size == (1536, 1024)
    for name, (rect, size, *insets) in FRAMES.items():
        meta = {"source": frames, "source_rect": rect}
        if insets:
            meta["nine_slice_ltrb"] = insets[0]
        assets[name] = reduce_art(masters[frames], name, rect, size, True), meta

    grids = (
        ("slots-hd.png", SLOT_ROWS, (0, 312, 609, 891, 1168, 1460, 1774), (0, 290, 573, 887)),
        ("glyphs-hd.png", GLYPH_ROWS, (0, 249, 501, 750, 997, 1261), (0, 288, 520, 748, 979, 1247)),
    )
    for source, rows, xs, ys in grids:
        assert masters[source].size == (xs[-1], ys[-1])
        for row, cells in enumerate(rows):
            for column, (name, size) in enumerate(cells):
                rect = (xs[column], ys[row], xs[column + 1], ys[row + 1])
                meta = {"source": source, "source_rect": rect}
                if name == "keyboard-focus":
                    meta["nine_slice_ltrb"] = (14, 14, 14, 14)
                if name in MARKERS:
                    meta["pivot"] = "bottom-center"
                assets[name] = reduce_art(masters[source], name, rect, size, size == (40, 40)), meta
    return assets


def preview(assets):
    wides = ("panel", "tooltip", "banner", "divider", "meter-track", "meter-hp", "meter-mp", "meter-exp")
    smalls = [name for name in assets if name not in wides]
    width = 1100
    row_height = 118
    rows = (len(smalls) + 7) // 8
    board = Image.new("RGB", (width, 608 + rows * row_height), "#171b25")
    draw = ImageDraw.Draw(board)
    heading = ImageFont.truetype("DejaVuSans.ttf", 25)
    label = ImageFont.truetype("DejaVuSans.ttf", 12)

    def place(name, center, multiplier, background=None):
        sprite = assets[name][0]
        sprite = sprite.resize((sprite.width * multiplier, sprite.height * multiplier), POINT)
        x, y = center[0] - sprite.width // 2, center[1] - sprite.height // 2
        if background:
            draw.rectangle((x - 4, y - 4, x + sprite.width + 3, y + sprite.height + 3), fill=background)
        board.paste(sprite, (x, y), sprite)

    draw.text((22, 19), "Huyền Lộ · UI kit", fill=LIGHT, font=heading)
    for name, x, y in [("panel", 340, 145), ("tooltip", 880, 104), ("banner", 880, 192),
                       ("divider", 340, 269), ("meter-track", 216, 338), ("meter-hp", 589, 313),
                       ("meter-mp", 589, 338), ("meter-exp", 589, 363)]:
        place(name, (x, y), 2)
        if name not in ("meter-hp", "meter-mp", "meter-exp"):
            draw.text((x, y + (assets[name][0].height + 7)), name, fill=MUTED, font=label, anchor="mt")
    for i, name in enumerate(("focus-auto", "focus-pinned")):
        for j, shade in enumerate(("#eee3c6", "#263d31")):
            x = 841 + 100 * i
            place(name, (x, 313 + j * 39), 2, shade)
        draw.text((841 + 100 * i, 375), name, font=label, fill=MUTED, anchor="mt")

    draw.rectangle((22, 409, 1075, 573), fill="#202533")
    draw.text((40, 424), "HUD ghép từ các sprite rời", font=label, fill=MUTED)
    place("hud-level-badge", (98, 497), 2)
    draw.text((98, 497), "12", font=heading, fill=LIGHT, anchor="mm")
    for name, y, value, text in [("meter-hp", 470, 0.8, "HP 428 / 530"),
                                 ("meter-mp", 496, 0.58, "MP 176 / 304"),
                                 ("meter-exp", 522, 0.42, "EXP 42%")]:
        place("meter-track", (239, y), 1)
        fill = assets[name][0]
        fill = fill.crop((0, 0, round(fill.width * value), fill.height))
        board.paste(fill, (239 - 87, y - 5), fill)
        draw.text((239, y), text, font=label, stroke_width=1, stroke_fill=INK, fill="#ffffff", anchor="mm")
    draw.text((520, 424), "Trang bị · 3 ô mỗi bên", font=label, fill=MUTED)
    for x, names in [(600, ("weapon", "armor", "ring")), (986, ("necklace", "jade-charm", "spirit-seal"))]:
        for i, name in enumerate(names):
            y = 458 + i * 43
            place("slot-item", (x, y), 1)
            place(f"equip-{name}", (x, y), 1)
    draw.text((793, 502), "Xem nhân vật", font=label, fill=MUTED, anchor="mm")

    for i, name in enumerate(smalls):
        x = 77 + (i % 8) * 135
        y = 625 + (i // 8) * row_height
        draw.rectangle((x - 59, y - 32, x + 59, y + 78), fill="#222938")
        sprite = assets[name][0]
        scale = 1 if max(sprite.size) > 58 else 2
        place(name, (x, y + 14), scale)
        draw.text((x, y + 64), name, font=label, fill="#e9e1d2", anchor="mt")

    board.save(UI / "preview.png")


def main():
    master_paths = [UI / name for name in ("frames-hd.png", "slots-hd.png", "glyphs-hd.png")]
    masters = {}
    for path in master_paths:
        with Image.open(path) as painting:
            masters[path.name] = painting.convert("RGBA")
    assets = build_assets(masters)
    assert len(assets) == 59
    assert all(assets[name][0].getbbox()[3] == 13 for name in MARKERS)
    for name, (sprite, _) in assets.items():
        alpha = sprite.getchannel("A")
        assert alpha.getbbox() and not any(alpha.histogram()[1:255]), name
        if name in OPEN_CENTER:
            x, y = sprite.width // 2, sprite.height // 2
            assert not alpha.crop((x - 2, y - 2, x + 2, y + 2)).getbbox(), name

    folder = UI / "sprites"
    folder.mkdir(exist_ok=True)
    entries = {}
    for name, (sprite, metadata) in assets.items():
        target = folder / f"{name}.png"
        sprite.save(target)
        entries[name] = {"file": f"sprites/{target.name}", "size": sprite.size,
                         "sha256": hashlib.sha256(target.read_bytes()).hexdigest(), **metadata}
    manifest = {
        "masters": {p.name: {"size": masters[p.name].size,
                             "sha256": hashlib.sha256(p.read_bytes()).hexdigest()} for p in master_paths},
        "reduction": "Lanczos, binary alpha after resizing",
        "filter": "point", "alpha": "binary", "sprites": entries,
    }
    (UI / "manifest.json").write_text(json.dumps(manifest, indent=2) + "\n")
    preview(assets)
    print(f"PASS: {len(assets)} RGBA UI sprites from {len(masters)} painted HD sheets.")


if __name__ == "__main__":
    main()
