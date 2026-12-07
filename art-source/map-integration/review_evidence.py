"""Compare real Unity camera PNGs and create review crops outside the repository."""
import argparse
import json
import shutil
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw
from export_map import ROOT, PACKAGE


def compare(expected, actual):
    assert expected.size == actual.size and actual.mode == 'RGBA'
    delta = ImageChops.difference(expected, actual)
    mask = delta.getchannel('R')
    for c in delta.split()[1:]:
        mask = ImageChops.lighter(mask, c)
    histogram = mask.histogram()
    return dict(changedPixels=sum(histogram[1:]), totalPixels=expected.width * expected.height,
                maxChannelError=max(i for i, count in enumerate(histogram) if count), bbox=mask.getbbox()), delta


def generate(output):
    output = output.resolve()
    assert not output.is_relative_to(ROOT / 'art'), 'Do not write evidence into approved artwork'
    approved = Image.open(PACKAGE / 'review/panorama.png').convert('RGBA')
    unity = Image.open(output / 'unity-map01-frame-0.png').convert('RGBA')
    report, difference = compare(approved, unity)
    report.update(dimensions=list(unity.size), mode='RGBA', projectColorSpace='Linear')
    report['phases'] = []
    for frame in range(4):
        expected = Image.open(output / f'python-reconstruction-{frame}.png').convert('RGBA')
        actual = Image.open(output / f'unity-map01-frame-{frame}.png').convert('RGBA')
        result, _ = compare(expected, actual)
        report['phases'].append(dict(frame=frame, **result))
    (output / 'pixel-parity-final.json').write_text(json.dumps(report, indent=2))
    difference.convert('RGB').save(output / 'difference.png')
    shutil.copy2(PACKAGE / 'review/panorama.png', output / 'approved-panorama.png')
    board = Image.new('RGB', (6048, 1728 * 2 + 96), '#1d2730')
    draw = ImageDraw.Draw(board)
    for i, (im, title) in enumerate([(approved, 'APPROVED source'), (unity, 'UNITY render — Linear, native 6048x1728')]):
        y = i * (1728 + 48)
        draw.text((12, y + 12), title, fill='white')
        board.paste(im.convert('RGB'), (0, y + 48))
    board.save(output / 'comparison-native.png')
    layout = json.loads((PACKAGE / 'layout.json').read_text())
    scene = json.loads((PACKAGE / 'scene.json').read_text())
    crops = dict(scene['terrain_finish']['cameras'])
    crops.update({q['id'].lower(): q['bounds_px'] for q in layout['overlap_regions']})
    crops['bridge-stream'] = json.loads((ROOT / 'art-source/maps/forest-bridge-stream-01/recipe.json').read_text())['crop_px']
    files = [output / 'approved-panorama.png', output / 'unity-map01-frame-0.png', output / 'difference.png']
    for name, (x, y, w, h) in crops.items():
        path = output / ('unity-closeup-' + name + '.png')
        unity.crop((x, y, x+w, y+h)).save(path)
        files.append(path)
    native_scene = ROOT / 'apps/client-unity/Temp/Map01Phase02A/map01-scene-view.png'
    if native_scene.exists():
        shutil.copy2(native_scene, output / 'unity-scene-view.png')
        files.append(output / 'unity-scene-view.png')
    sheet = Image.new('RGB', (1800, ((len(files) + 1) // 2) * 420), '#1d2730')
    draw = ImageDraw.Draw(sheet)
    for i, path in enumerate(files):
        with Image.open(path) as im:
            size = im.size
            view = im.convert('RGB')
            view.thumbnail((876, 370))
        x, y = i % 2 * 900 + 12, i // 2 * 420 + 36
        sheet.paste(view, (x, y))
        draw.text((x, y-24), f'{path.name} | {size[0]}x{size[1]}', fill='white')
    sheet.save(output / 'review-contact-sheet.png')
    print(json.dumps(report))


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('output', type=Path)
    generate(parser.parse_args().output)
