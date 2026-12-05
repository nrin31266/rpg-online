#!/usr/bin/env python3
"""
Extract 11 grounded painted props from the 4x3 sheet (1024x768) into crisp 2x pixel-art PNGs
with zero bottom padding (bottom_pad_any == 0, bottom_pad_opaque == 0) so every prop sits flush
on tile surfaces with pivot (0.5, 0) and Point filtering.
"""
import os
from collections import deque
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.abspath(__file__))
RAW_PATH = os.path.join(ROOT, "sheet_raw.png")
EXPORT_DIR = os.path.join(ROOT, "exported")
PREVIEW_PATH = "/home/nguyenvanrin/.gemini/antigravity/brain/f57ed985-7437-458b-9d00-b8c506fbbfa1/scratch/sheet_village_props_pixel.png"

# (row, col, filename, pixel_base_height_before_2x_zoom)
SPECS = [
    (0, 0, "prop_signpost_weathered.png", 56),  # -> ~112px tall (1.17u at PPU 96)
    (0, 1, "prop_apothecary_table.png", 46),    # -> ~92px tall (0.96u)
    (0, 2, "prop_herb_basket.png", 30),         # -> ~60px tall (0.63u)
    (0, 3, "prop_anvil.png", 38),               # -> ~76px tall (0.79u)
    (1, 0, "prop_brazier.png", 38),             # -> ~76px tall (0.79u)
    (1, 1, "prop_sword_rack.png", 50),          # -> ~100px tall (1.04u)
    (1, 2, "prop_bow_rack.png", 50),            # -> ~100px tall (1.04u)
    (1, 3, "prop_chest_closed.png", 36),        # -> ~72px tall (0.75u)
    (2, 0, "prop_chest_open.png", 44),          # -> ~88px tall (0.92u)
    (2, 1, "prop_wooden_bench.png", 32),        # -> ~64px tall (0.67u)
    (2, 2, "prop_banner_crimson.png", 58),      # -> ~116px tall (1.21u)
]


def is_bg_pixel(r: int, g: int, b: int) -> bool:
    mn = min(r, g, b)
    mx = max(r, g, b)
    return mn >= 220 and (mx - mn) <= 22


def clean_cell(cell: Image.Image) -> Image.Image:
    w, h = cell.size
    rgba = cell.convert("RGBA")
    px = rgba.load()

    # 1. Flood-fill remove outer white/paper background from cell borders
    bg = [[False] * w for _ in range(h)]
    q = deque()
    for x in range(w):
        for y in (0, h - 1):
            r, g, b, _ = px[x, y]
            if is_bg_pixel(r, g, b):
                bg[y][x] = True
                q.append((x, y))
    for y in range(h):
        for x in (0, w - 1):
            if not bg[y][x]:
                r, g, b, _ = px[x, y]
                if is_bg_pixel(r, g, b):
                    bg[y][x] = True
                    q.append((x, y))

    while q:
        cx, cy = q.popleft()
        px[cx, cy] = (0, 0, 0, 0)
        for nx, ny in ((cx - 1, cy), (cx + 1, cy), (cx, cy - 1), (cx, cy + 1)):
            if 0 <= nx < w and 0 <= ny < h and not bg[ny][nx]:
                r, g, b, _ = px[nx, ny]
                if is_bg_pixel(r, g, b):
                    bg[ny][nx] = True
                    q.append((nx, ny))

    # 2. Aggressively strip faint drop-shadows and near-white neutral fringe pixels
    for _ in range(2):
        updates = []
        for y in range(h):
            for x in range(w):
                r, g, b, a = px[x, y]
                if a == 0:
                    continue
                adj_bg = any(
                    not (0 <= nx < w and 0 <= ny < h) or px[nx, ny][3] == 0
                    for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1))
                )
                if not adj_bg:
                    continue
                lum = (r * 299 + g * 587 + b * 114) // 1000
                chroma = max(r, g, b) - min(r, g, b)
                if lum >= 180 and chroma <= 26:
                    updates.append((x, y, (0, 0, 0, 0)))
                elif lum >= 135 and chroma <= 28:
                    updates.append((x, y, (int(r * 0.45), int(g * 0.45), int(b * 0.45), 255)))
        for x, y, col in updates:
            px[x, y] = col

    # 3. Remove tiny disconnected noise specks (< 30 px) so bottom bbox isn't polluted by a stray speck
    vis = [[False] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            if vis[y][x] or px[x, y][3] == 0:
                continue
            comp = []
            dq = deque([(x, y)])
            vis[y][x] = True
            while dq:
                cx, cy = dq.popleft()
                comp.append((cx, cy))
                for dy in (-1, 0, 1):
                    for dx in (-1, 0, 1):
                        nx, ny = cx + dx, cy + dy
                        if 0 <= nx < w and 0 <= ny < h and not vis[ny][nx] and px[nx, ny][3] > 0:
                            vis[ny][nx] = True
                            dq.append((nx, ny))
            if len(comp) < 30:
                for cx, cy in comp:
                    px[cx, cy] = (0, 0, 0, 0)

    bbox = rgba.getbbox()
    if bbox is None:
        raise RuntimeError("Empty cell after cleaning")
    return rgba.crop(bbox)


def pixelize_and_zoom(cropped: Image.Image, base_h: int) -> Image.Image:
    scale = base_h / cropped.height
    bw = max(6, int(round(cropped.width * scale)))
    bh = max(6, int(round(cropped.height * scale)))

    # Box/Bilinear downsample to low-res pixel grid
    small = cropped.resize((bw, bh), Image.Resampling.BILINEAR)
    spx = small.load()

    # Harden alpha (>= 150 -> 255, else 0) so zero semi-transparent glow/shadow remains
    rgb = Image.new("RGB", (bw, bh), (0, 0, 0))
    rpx = rgb.load()
    mask = [[0] * bw for _ in range(bh)]
    for y in range(bh):
        for x in range(bw):
            r, g, b, a = spx[x, y]
            if a >= 150:
                mask[y][x] = 255
                rpx[x, y] = (r, g, b)
            else:
                mask[y][x] = 0

    # Light palette quantization (28 colors, no dither) to give crisp pixel-art shading
    q_rgb = rgb.quantize(colors=28, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
    qpx = q_rgb.load()

    pixel_rgba = Image.new("RGBA", (bw, bh), (0, 0, 0, 0))
    ppx = pixel_rgba.load()
    for y in range(bh):
        for x in range(bw):
            if mask[y][x] == 255:
                r, g, b = qpx[x, y]
                ppx[x, y] = (r, g, b, 255)

    # Re-crop tightly around opaque pixels (guarantees bottom_pad == 0)
    bbox = pixel_rgba.getbbox()
    if bbox is None:
        raise RuntimeError("Empty pixelized prop")
    pixel_tight = pixel_rgba.crop(bbox)

    # Slight 2x pixel-art zoom using NEAREST, with 1px side/top padding and 0px bottom padding
    zoomed = pixel_tight.resize((pixel_tight.width * 2, pixel_tight.height * 2), Image.Resampling.NEAREST)
    out = Image.new("RGBA", (zoomed.width + 2, zoomed.height + 1), (0, 0, 0, 0))
    out.alpha_composite(zoomed, (1, 1))
    return out


def main():
    os.makedirs(EXPORT_DIR, exist_ok=True)
    sheet = Image.open(RAW_PATH).convert("RGBA")
    cw, ch = sheet.width // 4, sheet.height // 3

    results = []
    for row, col, fname, base_h in SPECS:
        cell = sheet.crop((col * cw, row * ch, (col + 1) * cw, (row + 1) * ch))
        cropped = clean_cell(cell)
        out_img = pixelize_and_zoom(cropped, base_h)

        # Verify zero bottom padding
        w, h = out_img.size
        px = out_img.load()
        max_y_any = max(y for y in range(h) for x in range(w) if px[x, y][3] > 0)
        max_y_opaque = max(y for y in range(h) for x in range(w) if px[x, y][3] > 128)
        b_any = h - 1 - max_y_any
        b_opa = h - 1 - max_y_opaque
        assert b_any == 0 and b_opa == 0, f"{fname} had bottom padding: any={b_any}, opa={b_opa}"

        out_img.save(os.path.join(EXPORT_DIR, fname))
        results.append((fname, out_img))
        print(f"Exported {fname:28s} {w:3d}x{h:3d} bottom_pad_any={b_any} bottom_pad_opaque={b_opa}")

    # Render contact sheet with green ground baseline
    cols, rows = 4, 3
    cell_w, cell_h = 200, 160
    pad = 8
    preview = Image.new("RGBA", (cols * cell_w + pad * 2, rows * cell_h + pad * 2), (24, 28, 36, 255))
    draw = ImageDraw.Draw(preview)
    for idx, (fname, img) in enumerate(results):
        r, c = divmod(idx, cols)
        ox = pad + c * cell_w
        oy = pad + r * cell_h
        floor_y = oy + cell_h - 20
        draw.rectangle([ox + 2, oy + 2, ox + cell_w - 4, oy + cell_h - 4], fill=(32, 38, 48, 255), outline=(72, 92, 118, 255))
        draw.line([(ox + 16, floor_y), (ox + cell_w - 16, floor_y)], fill=(95, 195, 95, 255), width=2)
        px_x = ox + (cell_w - img.width) // 2
        px_y = floor_y - img.height
        preview.alpha_composite(img, (px_x, px_y))
        draw.text((ox + 8, oy + 6), f"{fname.replace('.png','')}\n({img.width}x{img.height})", fill=(240, 224, 152, 255))
    preview.save(PREVIEW_PATH)
    print(f"Preview saved: {PREVIEW_PATH}")


if __name__ == "__main__":
    main()
