"""User-supplied Nấm Yêu artwork; reuse study renderers, never replace NSO assets."""
import argparse
import copy
import importlib.util
import json
import os
import sys
from collections import deque
from functools import lru_cache

from PIL import Image, ImageDraw, ImageOps

import build
import mob_study
import mob_ranged

META = (build.HERE / '../../work/mobs/53_hl/manifest.json').resolve()
KEY = '53-hl'
ARTWORK = build.HERE.parents[2] / 'art/mods/53'
FOLDER = ARTWORK / 'study'
SPRITES = ARTWORK / 'sprites'
NAMES = tuple(f'{KEY}-{kind}.{ext}' for kind, ext in (
    ('frames', 'png'), ('actions', 'gif'), ('combat', 'gif')))


def load():
    return current_metadata('53')


def current_metadata(mid):
    """Legacy relative paths, current artwork contracts; frozen META stays provenance."""
    folder = ARTWORK.parent / mid
    meta = json.loads((folder / 'manifest.json').read_text())
    for entry in (meta['source'], *meta['assets'].values(), *meta['outputs'].values()):
        entry['file'] = os.path.relpath(folder / entry['file'], build.HERE)
    return meta


def verify_current(meta):
    mid = meta['id'].split('-')[0]
    assert meta == current_metadata(mid), 'Stale or altered artwork metadata'
    active_review(mid).verify()
    return nso_inventory(meta)


@lru_cache(None)
def active_review(mid):
    """Use the current mob-local reviewer; frozen META remains provenance only."""
    path = build.HERE.parents[2] / f'art/mods/{mid}/tools/review.py'
    if not path.is_file():
        return None
    name = f'hl_current_review_{mid}'
    spec = importlib.util.spec_from_file_location(name, path)
    module = importlib.util.module_from_spec(spec)
    sys.modules[name] = module
    spec.loader.exec_module(module)
    return module


def artwork_draws(meta):
    """Read canonical remake PNGs without registering them as NSO source assets."""
    folder = build.HERE.parents[2] / 'art/mods' / meta['id'].split('-')[0] / 'sprites'
    draws = []
    for key in meta['mob']['assets']:
        entry = meta['assets'][key]
        path = (build.HERE / entry['file']).resolve()
        assert path.is_relative_to(folder.resolve()), 'Remake outside its canonical sprites folder'
        assert build.sha(path.read_bytes()) == entry['sha256'], ('Artwork hash mismatch', path)
        with Image.open(path) as png:
            assert list(png.size) == entry['size']
            draws.append([(png.convert('RGBA'), None)])
    return draws


def nso_inventory(meta):
    """Legacy NSO callers inventory only NSO-owned files; artwork was fully verified above.

    Remake assets/reviews remain in the separate artwork record, not NSO's source/media
    inventory. This adapter keeps the original NSO verifier and its path guards unchanged.
    """
    return {'assets': {}, 'outputs': {}, 'artwork': meta}


def largest_component(image):
    """Binary alpha threshold then retain the single connected mushroom, not halos."""
    alpha = image.getchannel('A')
    remaining = {(x, y) for y in range(image.height) for x in range(image.width)
                 if alpha.getpixel((x, y)) >= 128}
    groups = []
    while remaining:
        seed = min(remaining)
        remaining.remove(seed)
        group, queue = {seed}, deque([seed])
        while queue:
            x, y = queue.popleft()
            for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                point = x + dx, y + dy
                if point in remaining:
                    remaining.remove(point)
                    group.add(point)
                    queue.append(point)
        groups.append(group)
    assert groups, 'No opaque source sprite'
    main = max(groups, key=len)
    mask = Image.new('L', image.size)
    for point in main:
        mask.putpixel(point, 255)
    result = image.copy()
    result.putalpha(mask)
    result.paste((0, 0, 0, 0), (0, 0), mask.point(lambda a: 255 if not a else 0))
    return result, sum(map(len, groups)) - len(main)


def extract(meta):
    source = build.HERE / meta['source']['file']
    assert build.sha(source.read_bytes()) == meta['source']['sha256'], 'Source changed'
    image = Image.open(source).convert('RGBA')
    assert list(image.size) == meta['source']['size']
    scale = meta['normalization']['uniform_scale']
    contact_x, contact_y = meta['normalization']['contact_px']
    images, records = [], []
    for i in range(3):
        region = (i * 724, 0, (i + 1) * 724, 724)
        cleaned, removed = largest_component(image.crop(region))
        bbox = cleaned.getbbox()
        # Foot support, not cap bounds: the tilted cap must not drag the body sideways.
        support = [(x, y) for y in range(bbox[3] - 3, bbox[3])
                   for x in range(bbox[0], bbox[2]) if cleaned.getpixel((x, y))[3]]
        foot_x = round(sum(x for x, _ in support) / len(support))
        resized_size = tuple(round(n * scale) for n in (bbox[2]-bbox[0], bbox[3]-bbox[1]))
        sprite = cleaned.crop(bbox).resize(resized_size, Image.Resampling.NEAREST)
        foot_in_sprite = round((foot_x - bbox[0]) * resized_size[0] / (bbox[2]-bbox[0]))
        pos = contact_x - foot_in_sprite, contact_y - resized_size[1]
        assert min(pos) >= 3 and pos[0]+sprite.width <= meta['canvas'][0]-3
        result = Image.new('RGBA', tuple(meta['canvas']))
        result.alpha_composite(sprite, pos)
        images.append(result)
        records.append({'pose': i, 'source_cell': list(region), 'source_bbox_in_cell': list(bbox),
                        'source_foot_x_in_cell': foot_x, 'removed_detached_pixels': removed,
                        'resized_content_size': list(resized_size), 'paste_px': list(pos),
                        'nearest_rounding_aspect_error': abs(resized_size[0]/resized_size[1] / ((bbox[2]-bbox[0])/(bbox[3]-bbox[1]))-1)})
    # One shared palette, no dithering: suppress source edge color noise consistently.
    colors = [tuple(bytes.fromhex(h)) for h in (
        '2c1129 31142e 3f223e 4c2c48 674362 765275 795778 8c6e8c '
        '9f7292 a1788b a47f8a ae8a99 b6a093 8eb3a0 accdb8 b3d1bb '
        'b6d2be c2dec7 caa997 d0b7a3 e1c6a8 f1dbbe f1e2c7 f6edd5 '
        'fcfae9 234d2c 2d6735 3e7a40 51934b 78b36a b8cca4 241326').split()]
    palette = Image.new('P', (1, 1))
    palette.putpalette([c for color in colors for c in color] + list(colors[0])*(256-len(colors)))
    for i, im in enumerate(images):
        converted = im.convert('RGB').quantize(palette=palette, dither=Image.Dither.NONE).convert('RGBA')
        converted.putalpha(im.getchannel('A'))
        converted.paste((0, 0, 0, 0), (0, 0), im.getchannel('A').point(lambda a: 255 if not a else 0))
        images[i] = converted
    return images, records


def rig(meta):
    mob = copy.deepcopy(meta['mob'])
    return mob, *mob_study.canvases(artwork_draws(meta))


def sheet(mob, images, origin):
    cells = [mob_study.panel(im, f'53-hl Nấm Yêu / pose {i}', origin,
                            'AI remake / density 3 / draft') for i, im in enumerate(images)]
    w, h = cells[0].size
    result = Image.new('RGB', (w * 3, h), build.BG)
    for i, cell in enumerate(cells):
        result.paste(cell, (i*w, 0))
    return result


def combat_frames(meta, mob, images, origin):
    poses, parts, effects, *_ = build.load()
    actors = {p: ImageOps.mirror(build.compose(build.actor(p, poses, parts, weapon=12,
              origin=(120, 170), outfit=meta['target_outfit']), size=(240,190))) for p in (0,21)}
    for mirrored in (False, True):
        for tick in range(mob_ranged.PERIOD):
            frame = Image.new('RGB', (mob_ranged.WIDTH*2, mob_ranged.HEIGHT+60), build.BG)
            ImageDraw.Draw(frame).text((15,12), '53-hl Nấm Yêu — remake / visual review / draft', font=build.FONT, fill='white')
            for col, ranged in enumerate((False,True)):
                frame.paste(mob_ranged.scene(KEY, mob, meta['binding'], images, origin,
                           actors, effects[50], tick, ranged, mirrored), (col*mob_ranged.WIDTH,60))
            yield frame


def save_gif(path, frames):
    frames = list(frames)
    # A global GIF palette prevents per-frame color pumping of the purple cap/green eye.
    samples = Image.new('RGB', (320, 200*len(frames)))
    for i, frame in enumerate(frames):
        samples.paste(frame.resize((320,200), Image.Resampling.NEAREST), (0,200*i))
    palette = samples.quantize(colors=256, method=Image.Quantize.MEDIANCUT)
    frames = [f.quantize(palette=palette, dither=Image.Dither.NONE) for f in frames]
    frames[0].save(path, save_all=True, append_images=frames[1:], duration=100,
                   loop=0, disposal=2, optimize=False)


def file_record(path):
    with Image.open(path) as im:
        duration = 0
        for n in range(im.n_frames):
            im.seek(n); im.load(); duration += im.info.get('duration',0)
        return {'file': os.path.relpath(path.resolve(), build.HERE), 'sha256': build.sha(path.read_bytes()),
                'size': list(im.size), 'frames': im.n_frames, 'duration_ms': duration}


def render(meta):
    current = active_review('53')
    if current is not None:
        return current.render()
    images, meta['extraction'] = extract(meta)
    meta['assets'] = {}
    for i, im in enumerate(images):
        path = SPRITES / f'53_hl_{i}.png'
        im.save(path)
        meta['assets'][f'53_hl_{i}'] = file_record(path)
    # Green pupil in pose 0 is the explicit release socket; never inherit NSO muzzle.
    eye = [(x,y) for y in range(images[0].height) for x in range(images[0].width)
           if (lambda c:c[3] and c[1]>c[0]*1.3 and c[1]>c[2]*1.15)(images[0].getpixel((x,y)))]
    assert eye, 'Green eye disappeared after normalization'
    eye_center = [round(sum(p[k] for p in eye)/len(eye)) for k in (0,1)]
    meta['release_socket_px'] = eye_center
    meta['binding']['muzzle'] = [eye_center[0]-images[0].width//2, eye_center[1]-images[0].height]
    mob, canvases, origin = rig(meta)
    sheet(mob, canvases, origin).save(FOLDER/NAMES[0])
    period = 48
    save_gif(FOLDER/NAMES[1], (mob_study.action_grid(mob,canvases,origin,t,mirror)
             for mirror in (False,True) for t in range(period)))
    save_gif(FOLDER/NAMES[2], combat_frames(meta,mob,canvases,origin))
    meta['outputs'] = {name:file_record(FOLDER/name) for name in NAMES}
    META.write_text(json.dumps(meta, ensure_ascii=False, indent=2)+'\n')


def verify(meta=None):
    if meta is not None and 'restored_from' in meta:
        return verify_current(meta)
    if meta is None:
        current = active_review('53')
        if current is not None:
            current.verify()
            return nso_inventory(current.load())
    meta = meta or load()
    assert meta['origin'] == 'user-supplied-ai-remake-referencing-nso'
    assert meta['density'] == 3 and meta['pivot'] == [0.5,0]
    expected, records = extract(meta)
    assert records == meta['extraction']
    for i, im in enumerate(expected):
        entry = meta['assets'][f'53_hl_{i}']; actual = build.HERE/entry['file']
        with Image.open(actual) as png:
            png.verify()
        new = Image.open(actual).convert('RGBA')
        assert new.tobytes() == im.tobytes() and list(new.size) == meta['canvas']
        assert build.sha(actual.read_bytes()) == entry['sha256']
        assert set(new.getchannel('A').getdata()) == {0,255}
        cleaned,_ = largest_component(new)
        assert cleaned.getchannel('A').tobytes() == new.getchannel('A').tobytes(), 'Detached noise'
        bbox = new.getbbox()
        assert bbox[3] == meta['normalization']['contact_px'][1]
        assert bbox[0]>=3 and bbox[1]>=3 and new.width-bbox[2]>=3 and new.height-bbox[3]>=3
        assert records[i]['nearest_rounding_aspect_error'] < .015
        assert sum(c[3] and c[1]>c[0]*1.3 and c[1]>c[2]*1.15
                   for c in new.getdata()) >= 2, 'Green pupil lost'
    mob, images, origin = rig(meta)
    socket=meta['release_socket_px']
    assert expected[0].getpixel(tuple(socket))[3] == 255, 'Muzzle in empty space'
    assert meta['binding']['lean'] == 0, 'No whole-sprite rotation for remake'
    assert mob['actions']['attack-b']['mode']=='none'
    assert sheet(mob,images,origin).tobytes() == Image.open(FOLDER/NAMES[0]).tobytes()
    assert set(meta['outputs']) == set(NAMES)
    for name, entry in meta['outputs'].items():
        path=FOLDER/name
        assert file_record(path)==entry
        if path.suffix == '.gif':
            with Image.open(path) as gif:
                assert gif.info['loop']==0
                assert entry['duration_ms']==(9600 if 'actions' in name else 8000)
                palettes=set()
                elapsed=0
                for n in range(gif.n_frames):
                    gif.seek(n); gif.load()
                    assert ImageOps.grayscale(gif.convert('RGB')).getextrema()[1] > 100
                    if 'combat' in name:
                        rgb = gif.convert('RGB')
                        # Both encounters always retain the caster, also after mirroring.
                        mirror = elapsed >= 4000
                        for column in (0, 1):
                            left = 600 if mirror else 220
                            crop = rgb.crop((column*1000+left, 350, column*1000+left+180, 505))
                            assert sum(r>g*1.15 and b>g*1.15 and max(r,g,b)>40
                                       for r,g,b in crop.getdata()) > 80, 'Caster missing'
                    elapsed += gif.info['duration']
                    # GIF stores one stable color table, not frame-specific recolors.
                    if gif.getpalette(): palettes.add(tuple(gif.getpalette()))
                assert len(palettes)<=1
    print('PASS 53-hl: 3 RGBA poses, exact extraction/alpha/contact/padding/scale; 3 media, sockets, timing, hashes')
    return nso_inventory(meta)


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--verify',action='store_true');args=parser.parse_args()
    mob_study.load()
    meta=load()
    if not args.verify: render(meta)
    verify()
