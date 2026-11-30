"""Trúc Giáp Thú remake, using the established 53-hl study/review pipeline."""
import argparse
import copy
import json

from PIL import Image, ImageDraw, ImageOps

import build
import mob_study
import mob_ranged
import mob_53_hl

META = (build.HERE / '../../work/mobs/131_hl/manifest.json').resolve()
KEY = '131-hl'
ARTWORK = build.HERE.parents[2] / 'art/mods/131'
FOLDER = ARTWORK / 'study'
SPRITES = ARTWORK / 'sprites'
NAMES = tuple(f'{KEY}-{kind}.{ext}' for kind, ext in (
    ('frames', 'png'), ('actions', 'gif'), ('combat', 'gif')))
# The same cleanup/GIF writer as the completed mushroom, without mutating its metadata.
largest_component = mob_53_hl.largest_component
save_gif = mob_53_hl.save_gif
file_record = mob_53_hl.file_record


def load():
    return mob_53_hl.current_metadata('131')


def amber(c):
    return c[3] and c[0] > c[1] * 1.12 and c[1] > c[2] * 1.25 and c[0] > 140


def extract(meta):
    source = build.HERE / meta['source']['file']
    assert build.sha(source.read_bytes()) == meta['source']['sha256'], 'Source changed'
    image = Image.open(source).convert('RGBA')
    assert list(image.size) == meta['source']['size']
    norm = meta['normalization']
    clean_poses, records = [], []
    for i, cell in enumerate(norm['source_cells']):
        clean, removed = largest_component(image.crop(cell))
        clean_poses.append(clean)
        records.append({'pose': i, 'source_cell': cell, 'source_bbox_in_cell': list(clean.getbbox()),
                        'removed_detached_pixels': removed})
    # A single transform and source root across poses: a moving front foot is not a new pivot.
    crop = norm['common_crop_in_cell']
    width, height = crop[2]-crop[0], crop[3]-crop[1]
    size = tuple(round(n * norm['uniform_scale']) for n in (width,height))
    root_x = round((norm['source_root_px'][0]-crop[0])*size[0]/width)
    pos = norm['contact_px'][0]-root_x, norm['contact_px'][1]-size[1]
    colors = [tuple(bytes.fromhex(h)) for h in meta['palette_hex']]
    assert len(colors) == norm['palette_colors'] == 32
    palette = Image.new('P',(1,1))
    palette.putpalette([v for color in colors for v in color]+list(colors[0])*(256-len(colors)))
    results = []
    for clean, record in zip(clean_poses,records):
        bbox = clean.getbbox()
        assert crop[0] <= bbox[0] and crop[1] <= bbox[1] and crop[2] >= bbox[2] and crop[3] >= bbox[3]
        sprite = clean.crop(crop).resize(size,Image.Resampling.NEAREST)
        converted = sprite.convert('RGB').quantize(palette=palette,dither=Image.Dither.NONE).convert('RGBA')
        converted.putalpha(sprite.getchannel('A'))
        converted.paste((0,0,0,0),(0,0),sprite.getchannel('A').point(lambda a:255 if not a else 0))
        result = Image.new('RGBA',tuple(meta['canvas']))
        result.alpha_composite(converted,pos)
        results.append(result)
        record.update({'common_crop_in_cell': crop, 'resized_crop_size': list(size), 'paste_px': list(pos),
                       'content_bbox_px': list(result.getbbox()),
                       'nearest_rounding_aspect_error': abs((size[0]/size[1])/(width/height)-1)})
    return results, records


def rig(meta):
    mob = copy.deepcopy(meta['mob'])
    return mob, *mob_study.canvases(mob_53_hl.artwork_draws(meta))


def sheet(mob, images, origin):
    cells = [mob_study.panel(im,f'131-hl Trúc Giáp Thú / pose {i}',origin,
             'AI remake / density 3 / draft') for i,im in enumerate(images)]
    w,h = cells[0].size
    result = Image.new('RGB',(3*w,h),build.BG)
    for i,cell in enumerate(cells):result.paste(cell,(i*w,0))
    return result


def combat_frames(meta,mob,images,origin):
    poses,parts,effects,*_ = build.load()
    actors = {p:ImageOps.mirror(build.compose(build.actor(p,poses,parts,weapon=12,
             origin=(120,170),outfit=meta['target_outfit']),size=(240,190))) for p in (0,21)}
    for mirrored in (False,True):
        for tick in range(mob_ranged.PERIOD):
            frame = Image.new('RGB',(mob_ranged.WIDTH*2,mob_ranged.HEIGHT+60),build.BG)
            ImageDraw.Draw(frame).text((15,12),'131-hl Trúc Giáp Thú — remake / visual review / draft',font=build.FONT,fill='white')
            for column,ranged in enumerate((False,True)):
                frame.paste(mob_ranged.scene(KEY,mob,meta['binding'],images,origin,actors,
                            effects[50],tick,ranged,mirrored),(column*mob_ranged.WIDTH,60))
            yield frame


def render(meta):
    current = mob_53_hl.active_review('131')
    if current is not None:
        return current.render()
    images,meta['extraction'] = extract(meta)
    meta['assets'] = {}
    for i,im in enumerate(images):
        path = SPRITES / f'131_hl_{i}.png'
        im.save(path)
        meta['assets'][f'131_hl_{i}'] = file_record(path)
    # Artist-selected nose socket, authored on the normalized source, not inherited from NSO.
    socket = meta['release_socket_px']
    assert images[0].getpixel(tuple(socket))[3] == 255, 'Release socket outside body'
    meta['binding']['muzzle'] = [socket[0]-images[0].width//2,socket[1]-images[0].height]
    mob,canvases,origin = rig(meta)
    sheet(mob,canvases,origin).save(FOLDER/NAMES[0])
    save_gif(FOLDER/NAMES[1],(mob_study.action_grid(mob,canvases,origin,t,mirror)
             for mirror in (False,True) for t in range(48)))
    save_gif(FOLDER/NAMES[2],combat_frames(meta,mob,canvases,origin))
    meta['outputs'] = {name:file_record(FOLDER/name) for name in NAMES}
    META.write_text(json.dumps(meta,ensure_ascii=False,indent=2)+'\n')


def verify(meta=None):
    if meta is not None and 'restored_from' in meta:
        return mob_53_hl.verify_current(meta)
    if meta is None:
        current = mob_53_hl.active_review('131')
        if current is not None:
            current.verify()
            return mob_53_hl.nso_inventory(current.load())
    meta = meta or load()
    assert meta['id'] == KEY and meta['origin'] == 'user-supplied-ai-remake-referencing-nso'
    assert meta['density'] == 3 and meta['pivot'] == [0.5,0]
    expected,records = extract(meta)
    assert meta['extraction'] == records
    shared_colors = set(tuple(bytes.fromhex(h)) for h in meta['palette_hex'])
    for i,im in enumerate(expected):
        entry = meta['assets'][f'131_hl_{i}'];path = build.HERE/entry['file']
        with Image.open(path) as png:png.verify()
        new = Image.open(path).convert('RGBA')
        assert list(new.size) == meta['canvas'] and new.tobytes() == im.tobytes()
        assert file_record(path) == entry
        assert set(new.getchannel('A').getdata()) == {0,255}
        assert all(c==(0,0,0,0) for c in new.getdata() if not c[3])
        assert {c[:3] for c in new.getdata() if c[3]} <= shared_colors
        cleaned,_ = largest_component(new)
        assert cleaned.getchannel('A').tobytes() == new.getchannel('A').tobytes(), 'Detached noise'
        bbox = new.getbbox()
        assert bbox[3] == meta['normalization']['contact_px'][1]
        assert bbox[0]>=3 and bbox[1]>=3 and new.width-bbox[2]>=3 and new.height-bbox[3]>=3
        assert sum(amber(c) for c in new.getdata()) >= 3, 'Amber eye lost'
        assert records[i]['nearest_rounding_aspect_error'] < .015
    assert len({tuple(r['paste_px']) for r in records}) == 1, 'Pose root drift'
    assert len({tuple(r['resized_crop_size']) for r in records}) == 1, 'Inconsistent scale'
    assert meta['binding']['lean'] == 0
    socket = meta['release_socket_px']
    assert expected[0].getpixel(tuple(socket))[3] == 255
    mob,images,origin = rig(meta)
    assert mob['actions']['attack-b']['mode'] == 'none'
    assert mob['actions']['move']['poses'] == [1,1,0,0]
    assert sheet(mob,images,origin).tobytes() == Image.open(FOLDER/NAMES[0]).tobytes()
    assert set(meta['outputs']) == set(NAMES)
    for name,entry in meta['outputs'].items():
        path = FOLDER/name
        assert file_record(path) == entry
        if path.suffix != '.gif':continue
        with Image.open(path) as gif:
            assert gif.info['loop'] == 0
            assert entry['duration_ms'] == (9600 if 'actions' in name else 8000)
            palettes,elapsed = set(),0
            for n in range(gif.n_frames):
                gif.seek(n);gif.load()
                if gif.getpalette():palettes.add(tuple(gif.getpalette()))
                if 'combat' in name:
                    mirror = elapsed >= 4000
                    for column in (0,1):
                        left = 600 if mirror else 210
                        crop = gif.convert('RGB').crop((column*1000+left,340,column*1000+left+190,505))
                        assert sum(g>r*1.15 and g>b*1.25 and g>35 for r,g,b in crop.getdata())>150,'Caster missing'
                elapsed += gif.info['duration']
            assert len(palettes)<=1
    print('PASS 131-hl: 3 RGBA poses; alpha, shared transform, eye, socket, palette, padding, bounds, GIF timing/hashes')
    return mob_53_hl.nso_inventory(meta)


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--verify',action='store_true');args=parser.parse_args()
    mob_study.load()
    meta=load()
    if not args.verify:render(meta)
    verify()
