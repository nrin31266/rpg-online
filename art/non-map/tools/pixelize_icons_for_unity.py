"""Pixelize the 50 item icons and 15 skill/status/gold icons from 256x256 sources to 48x48 NSO level-3 pixel art."""

from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
REPO = ROOT.parent.parent
UNITY_ITEMS = REPO / "apps/client-unity/Assets/GameArt/Items/Icons"
UNITY_SKILLS = REPO / "apps/client-unity/Assets/GameArt/UI/SkillIcons"
PREVIEW_OUT = REPO / "artifacts/combat-arena/ui-integration/pixelized-icons-48px.png"

SIZE = 48
CONTENT_BOX = 40
INK = "#17121b"


def pixelize_icon(src_path: Path) -> Image.Image:
    with Image.open(src_path) as im:
        rgba = im.convert("RGBA")
    bounds = rgba.getchannel("A").point(lambda a: 255 if a >= 128 else 0).getbbox()
    assert bounds, f"Empty alpha in {src_path}"
    cropped = rgba.crop(bounds)
    scale = CONTENT_BOX / max(cropped.size)
    target_size = (max(1, round(cropped.width * scale)), max(1, round(cropped.height * scale)))
    reduced = cropped.resize(target_size, Image.Resampling.LANCZOS)
    mask = reduced.getchannel("A").point(lambda a: 255 if a >= 128 else 0)
    rgb = reduced.convert("RGB")

    canvas = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    x = (SIZE - reduced.width) // 2
    y = (SIZE - reduced.height) // 2
    canvas.paste(rgb, (x, y), mask)

    # Crisp 1 px dark silhouette matching level-3 UI kit markers.
    edge = canvas.getchannel("A").filter(ImageFilter.MaxFilter(3))
    outlined = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    outlined.paste(INK, mask=edge)
    outlined.alpha_composite(canvas)
    return outlined


def main():
    UNITY_ITEMS.mkdir(parents=True, exist_ok=True)
    UNITY_SKILLS.mkdir(parents=True, exist_ok=True)
    PREVIEW_OUT.parent.mkdir(parents=True, exist_ok=True)

    exported = []
    for sub in ("equipment", "clothing", "supplies"):
        for src in sorted((ROOT / "items" / sub).glob("*.png")):
            out = pixelize_icon(src)
            out.save(UNITY_ITEMS / src.name)
            exported.append((src.stem, out))

    for src in sorted((ROOT / "skills/icons").glob("*.png")):
        out = pixelize_icon(src)
        out.save(UNITY_SKILLS / src.name)
        exported.append((src.stem, out))

    cols = 10
    rows = (len(exported) + cols - 1) // cols
    cell = 120
    board = Image.new("RGB", (cols * cell, rows * cell), "#202533")
    draw = ImageDraw.Draw(board)
    for idx, (name, icon) in enumerate(exported):
        cx = (idx % cols) * cell
        cy = (idx // cols) * cell
        draw.rectangle((cx + 8, cy + 4, cx + 112, cy + 108), fill="#2a3142", outline="#485269")
        zoomed = icon.resize((96, 96), Image.Resampling.NEAREST)  # 2x crisp preview
        board.paste(zoomed, (cx + 12, cy + 8), zoomed)
        draw.text((cx + 10, cy + 108), name.split("_")[0], fill="#d9d1c2")

    board.save(PREVIEW_OUT)
    print(f"PASS: pixelized {len(exported)} icons to 48x48 binary-alpha PNGs.")


if __name__ == "__main__":
    main()
