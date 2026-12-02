#!/usr/bin/env python3
"""Deterministic NSO revive & 2s invulnerability VFX exporter for Huyền Lộ.

Provenance:
- Client bytecode: research/NSO_Local_148_TB2.jar -> nameBK.o() calls nameBX.a(20, this, 2),
  which plays nj_effect ID 21 (rising cyan '+' sparkles: Small324..326 and Small1017..1019).
- Server effect_data ID 0: research/SRC NSOACE FIX/Data/Img/Effect/3/0.png
  with 8 frames defined at 1x in research/SRC NSOACE FIX/nsoz.sql (row 0, scaled x3 here).
"""

import argparse
import hashlib
from pathlib import Path
from PIL import Image

REPO_ROOT = Path(__file__).resolve().parents[3]
SRC_RING = REPO_ROOT / "research/SRC NSOACE FIX/Data/Img/Effect/3/0.png"
SRC_SPARKLES = [
    REPO_ROOT / "research/SRC NSOACE FIX/Data/Img/Small/3/Small324.png",
    REPO_ROOT / "research/SRC NSOACE FIX/Data/Img/Small/3/Small325.png",
    REPO_ROOT / "research/SRC NSOACE FIX/Data/Img/Small/3/Small326.png",
    REPO_ROOT / "research/SRC NSOACE FIX/Data/Img/Small/3/Small1017.png",
    REPO_ROOT / "research/SRC NSOACE FIX/Data/Img/Small/3/Small1018.png",
    REPO_ROOT / "research/SRC NSOACE FIX/Data/Img/Small/3/Small1019.png",
]
OUT_DIR = REPO_ROOT / "apps/client-unity/Assets/GameArt/VFX/Revive"
OUT_RING = OUT_DIR / "nso-revive-ring.png"
OUT_SPARKLES = OUT_DIR / "nso-revive-sparkles.png"

# effect_data ID 0 sprites (x, y, w, h at 1x -> x3 for Effect/3/0.png) ordered by id 0..7
RING_FRAMES_1X = [
    (0, 74, 32, 13),  # id 0
    (0, 32, 32, 14),  # id 1
    (0, 46, 32, 14),  # id 2
    (0, 60, 32, 14),  # id 3
    (0, 87, 32, 13),  # id 4
    (0, 0, 32, 16),   # id 5
    (0, 16, 32, 16),  # id 6
    (0, 100, 32, 13), # id 7
]
RING_CELL = (96, 48)
SPARKLE_CELL = (24, 90)


def sha256_file(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def build_ring_strip() -> Image.Image:
    src = Image.open(SRC_RING).convert("RGBA")
    cw, ch = RING_CELL
    strip = Image.new("RGBA", (cw * len(RING_FRAMES_1X), ch), (0, 0, 0, 0))
    for i, (x1, y1, w1, h1) in enumerate(RING_FRAMES_1X):
        x, y, w, h = x1 * 3, y1 * 3, w1 * 3, h1 * 3
        crop = src.crop((x, y, x + w, y + h))
        dx = i * cw + (cw - w) // 2
        dy = ch - h  # bottom-aligned
        strip.paste(crop, (dx, dy))
    return strip


def build_sparkles_strip() -> Image.Image:
    cw, ch = SPARKLE_CELL
    strip = Image.new("RGBA", (cw * len(SRC_SPARKLES), ch), (0, 0, 0, 0))
    for i, path in enumerate(SRC_SPARKLES):
        im = Image.open(path).convert("RGBA")
        dx = i * cw + (cw - im.width) // 2
        dy = (ch - im.height) // 2
        strip.paste(im, (dx, dy))
    return strip


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--verify", action="store_true")
    args = parser.parse_args()

    OUT_DIR.mkdir(parents=True, exist_ok=True)
    ring = build_ring_strip()
    sparkles = build_sparkles_strip()

    if args.verify:
        assert OUT_RING.exists() and OUT_SPARKLES.exists(), "Missing exported revive VFX PNGs"
        cur_ring = Image.open(OUT_RING).convert("RGBA")
        cur_sp = Image.open(OUT_SPARKLES).convert("RGBA")
        assert cur_ring.tobytes() == ring.tobytes() and cur_ring.size == ring.size, "nso-revive-ring.png pixel mismatch"
        assert cur_sp.tobytes() == sparkles.tobytes() and cur_sp.size == sparkles.size, "nso-revive-sparkles.png pixel mismatch"
        print(f"VERIFIED nso-revive-ring ({cur_ring.size}), nso-revive-sparkles ({cur_sp.size})")
        return 0

    ring.save(OUT_RING, format="PNG")
    sparkles.save(OUT_SPARKLES, format="PNG")
    print(f"Exported {OUT_RING.name}: {ring.size}, sha256={sha256_file(OUT_RING)[:16]}...")
    print(f"Exported {OUT_SPARKLES.name}: {sparkles.size}, sha256={sha256_file(OUT_SPARKLES)[:16]}...")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
