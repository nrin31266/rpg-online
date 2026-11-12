"""Shared shadow-form probe; authored geometry, no third-party pixels."""
from pathlib import Path
from PIL import Image, ImageDraw
HERE = Path(__file__).resolve().parent
image = Image.new('RGBA', (72, 42))
draw = ImageDraw.Draw(image)
draw.ellipse((0, 9, 71, 41), fill=(7, 9, 15, 255))
draw.ellipse((9, 0, 62, 35), fill=(7, 9, 15, 255))
for x in (22, 43): draw.rectangle((x, 15, x + 6, 20), fill=(255, 246, 202, 255))
image.save(HERE / 'player-shadow.png')
(HERE.parents[2] / 'apps/client-unity/Assets/GameArt/Characters/NSOMobReference/player-shadow.png').write_bytes((HERE / 'player-shadow.png').read_bytes())
