"""Rebuild square slot icons from recorded masters, never from resized outputs."""
import hashlib
import json
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
SIZE, CONTENT = 256, 224


def main():
    index = ROOT / 'icons.json'
    clothing = ROOT / 'items/clothing/manifest.json'
    manifests = [(index, json.loads(index.read_text())), (clothing, json.loads(clothing.read_text()))]
    records = []
    for path, manifest in manifests:
        for entry in manifest['entries']:
            source = entry.get('source', manifest.get('source'))
            original = Image.open(ROOT / source).convert('RGBA').crop(entry['source_rect_xyxy'])
            bounds = original.getchannel('A').point(lambda a: 255 if a >= 128 else 0).getbbox()
            assert bounds, entry['art_id']
            bounds = (max(0, bounds[0]-2), max(0, bounds[1]-2), min(original.width, bounds[2]+2), min(original.height, bounds[3]+2))
            image = original.crop(bounds)
            scale = CONTENT / max(image.size)
            size = tuple(max(1, round(n * scale)) for n in image.size)
            image = image.resize(size, Image.Resampling.LANCZOS)
            xy = tuple((SIZE-n)//2 for n in size)
            slot = Image.new('RGBA', (SIZE, SIZE))
            slot.alpha_composite(image, xy)
            target = ROOT / entry['file']
            slot.save(target)
            entry['sha256'] = hashlib.sha256(target.read_bytes()).hexdigest()
            entry['slot_layout'] = dict(canvas=[SIZE, SIZE], content_limit=CONTENT, source_visible_crop_xyxy=bounds, uniform_scale=scale, placement_xy=xy, resized_size=list(size))
            assert Image.open(target).size == (SIZE, SIZE)
            assert abs((xy[0]+size[0]/2)-SIZE/2) <= .5 and abs((xy[1]+size[1]/2)-SIZE/2) <= .5
            assert min(xy) >= 16 and max(size) == CONTENT
            records.append(entry)
        manifest['status'] = 'Square 256px inventory icons; uniform aspect-preserving fit within 224px, visible artwork centered; source masters unchanged; not Unity imported'
        path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2)+'\n')
    board = Image.new('RGB', (8*144, ((len(records)+7)//8)*166), '#303b4e')
    draw = ImageDraw.Draw(board)
    for i, entry in enumerate(records):
        x, y = i%8*144, i//8*166
        draw.rectangle((x+7,y+3,x+136,y+132), outline='#a0a0a0')
        image = Image.open(ROOT/entry['file']).convert('RGBA').resize((128,128), Image.Resampling.LANCZOS)
        board.paste(image,(x+8,y+4),image)
        draw.text((x+8,y+140),entry['art_id'],fill='white')
    board.save(ROOT/'items/slot-preview.png')
    print(f'PASS: {len(records)} square icons, centered with equal minimum padding, source-based export.')


if __name__ == '__main__':
    main()
