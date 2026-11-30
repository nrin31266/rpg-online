"""Sương Lang: preserve authored quadruped strides using the existing remake pipeline."""
import argparse
import copy
import json
import math

from PIL import Image, ImageDraw, ImageOps

import build
import mob_study
import mob_ranged
import mob_53_hl

META = (build.HERE / '../../work/mobs/178_hl/manifest.json').resolve()
KEY = '178-hl'
ARTWORK = build.HERE.parents[2] / 'art/mods/178'
FOLDER = ARTWORK / 'study'
SPRITES = ARTWORK / 'sprites'
NAMES = tuple(f'{KEY}-{kind}.{ext}' for kind,ext in (
    ('frames','png'),('actions','gif'),('combat','gif')))
file_record = mob_53_hl.file_record
save_gif = mob_53_hl.save_gif


def load():
    return mob_53_hl.current_metadata('178')


def amber(c):
    return c[3] and c[0]>c[1]*1.12 and c[1]>c[2]*1.5 and c[0]>150


def wolf_pixels(image):
    # The blue review background must never count as a visible wolf.
    return sum(b>r*1.2 and b>g*1.02 and 65<b<200 for r,g,b in image.convert('RGB').getdata())


def extract(meta):
    source = build.HERE/meta['source']['file']
    assert build.sha(source.read_bytes())==meta['source']['sha256'], 'Source changed'
    image = Image.open(source).convert('RGBA')
    assert list(image.size)==meta['source']['size']
    norm = meta['normalization']
    relative = norm['common_crop_relative_to_ground_root']
    w,h = relative[2]-relative[0],relative[3]-relative[1]
    size = round(w*norm['uniform_scale']),round(h*norm['uniform_scale'])
    local_root = [round(-relative[0]*size[0]/w),round(-relative[1]*size[1]/h)]
    pos = [norm['ground_root_px'][k]-local_root[k] for k in (0,1)]
    assert min(pos)>=3 and pos[0]+size[0]<=meta['canvas'][0]-3 and pos[1]+size[1]<=meta['canvas'][1]-3
    colors = [tuple(bytes.fromhex(c)) for c in meta['palette_hex']]
    assert len(colors)==norm['palette_colors']==32
    palette = Image.new('P',(1,1))
    palette.putpalette([c for rgb in colors for c in rgb]+list(colors[0])*(256-len(colors)))
    results,records = [],[]
    for i,cell in enumerate(norm['source_cells']):
        cleaned,removed = mob_53_hl.largest_component(image.crop(cell))
        assert list(cleaned.getbbox())==norm['expected_source_bboxes'][i], 'Source cell trims or shifts wolf'
        assert sum(bool(a) for a in cleaned.getchannel('A').getdata())==norm['expected_source_opaque_counts'][i], 'Source silhouette changed'
        root = norm['source_ground_roots_in_cell'][i]
        crop = [root[k%2]+relative[k] for k in range(4)]
        bbox = cleaned.getbbox()
        assert crop[0]<=bbox[0] and crop[1]<=bbox[1] and crop[2]>=bbox[2] and crop[3]>=bbox[3], 'Crop clips mane, legs or tail'
        sprite = cleaned.crop(crop).resize(size,Image.Resampling.NEAREST)
        converted = sprite.convert('RGB').quantize(palette=palette,dither=Image.Dither.NONE).convert('RGBA')
        converted.putalpha(sprite.getchannel('A'))
        converted.paste((0,0,0,0),(0,0),sprite.getchannel('A').point(lambda a:255 if not a else 0))
        result = Image.new('RGBA',tuple(meta['canvas']));result.alpha_composite(converted,tuple(pos))
        results.append(result)
        records.append({'pose':i,'source_cell':cell,'source_bbox_in_cell':list(bbox),
                        'source_ground_root_in_cell':root,'source_crop_in_cell':crop,'resized_crop_size':list(size),
                        'local_ground_root_px':local_root,'paste_px':pos,'content_bbox_px':list(result.getbbox()),
                        'removed_detached_pixels':removed,'nearest_rounding_aspect_error':abs((size[0]/size[1])/(w/h)-1)})
    return results,records


def rig(meta):
    mob = copy.deepcopy(meta['mob'])
    return mob, *mob_study.canvases(mob_53_hl.artwork_draws(meta))


def sheet(mob,images,origin):
    cells = [mob_study.panel(im,f'178-hl Sương Lang / pose {i}',origin,
             'AI remake / density 3 / draft') for i,im in enumerate(images)]
    w,h=cells[0].size;columns=min(4,len(cells))
    result=Image.new('RGB',(columns*w,math.ceil(len(cells)/columns)*h),build.BG)
    for i,cell in enumerate(cells):result.paste(cell,(i%columns*w,i//columns*h))
    return result


def combat_frames(meta,mob,images,origin):
    poses,parts,effects,*_=build.load()
    actors={p:ImageOps.mirror(build.compose(build.actor(p,poses,parts,weapon=12,origin=(120,170),
            outfit=meta['target_outfit']),size=(240,190))) for p in (0,21)}
    for mirrored in (False,True):
        for tick in range(mob_ranged.PERIOD):
            frame=Image.new('RGB',(mob_ranged.WIDTH*2,mob_ranged.HEIGHT+60),build.BG)
            ImageDraw.Draw(frame).text((15,12),'178-hl Sương Lang — remake / visual review / draft',font=build.FONT,fill='white')
            for column,ranged in enumerate((False,True)):
                frame.paste(mob_ranged.scene(KEY,mob,meta['binding'],images,origin,actors,effects[50],
                            tick,ranged,mirrored),(column*mob_ranged.WIDTH,60))
            yield frame


def render(meta):
    current=mob_53_hl.active_review('178')
    if current is not None:
        return current.render()
    images,meta['extraction']=extract(meta);meta['assets']={}
    for i,image in enumerate(images):
        path=SPRITES/f'178_hl_{i}.png';image.save(path)
        meta['assets'][f'178_hl_{i}']=file_record(path)
    socket=meta['release_socket_px'];pose=meta['release_pose']
    assert images[pose].getpixel(tuple(socket))[3]==255, 'Release socket outside attack body'
    meta['binding']['muzzle']=[socket[0]-images[pose].width//2,socket[1]-images[pose].height]
    mob,canvases,origin=rig(meta)
    sheet(mob,canvases,origin).save(FOLDER/NAMES[0])
    save_gif(FOLDER/NAMES[1],(mob_study.action_grid(mob,canvases,origin,t,mirror)
             for mirror in (False,True) for t in range(48)))
    save_gif(FOLDER/NAMES[2],combat_frames(meta,mob,canvases,origin))
    meta['outputs']={name:file_record(FOLDER/name) for name in NAMES}
    META.write_text(json.dumps(meta,ensure_ascii=False,indent=2)+'\n')


def verify(meta=None):
    if meta is not None and 'restored_from' in meta:
        return mob_53_hl.verify_current(meta)
    if meta is None:
        current=mob_53_hl.active_review('178')
        if current is not None:
            current.verify()
            return mob_53_hl.nso_inventory(current.load())
    meta=meta or load()
    assert meta['id']==KEY and meta['origin']=='user-supplied-ai-remake-referencing-nso'
    assert meta['density']==3 and meta['pivot']==[0.5,0]
    expected,records=extract(meta);assert records==meta['extraction']
    shared_colors={tuple(bytes.fromhex(h)) for h in meta['palette_hex']}
    for i,image in enumerate(expected):
        entry=meta['assets'][f'178_hl_{i}'];path=build.HERE/entry['file']
        with Image.open(path) as png:png.verify()
        new=Image.open(path).convert('RGBA')
        assert list(new.size)==meta['canvas'] and new.tobytes()==image.tobytes()
        assert file_record(path)==entry
        assert set(new.getchannel('A').getdata())=={0,255}
        assert all(c==(0,0,0,0) for c in new.getdata() if not c[3])
        assert {c[:3] for c in new.getdata() if c[3]}<=shared_colors
        main,_=mob_53_hl.largest_component(new)
        assert main.getchannel('A').tobytes()==new.getchannel('A').tobytes(),'Detached halo/noise'
        bbox=new.getbbox();assert bbox[0]>=3 and bbox[1]>=3 and new.width-bbox[2]>=3 and new.height-bbox[3]>=3
        assert sum(amber(c) for c in new.getdata())>=3,'Amber eye/fangs lost'
        assert records[i]['nearest_rounding_aspect_error']<.015
        assert [records[i]['paste_px'][k]+records[i]['local_ground_root_px'][k] for k in (0,1)]==meta['normalization']['ground_root_px']
    assert len({tuple(r['resized_crop_size']) for r in records})==1
    assert len({tuple(r['paste_px']) for r in records})==1
    assert len({build.pixel_hash(expected[i]) for i in (1,2,3)})==3,'Run phases collapsed'
    ground=meta['normalization']['ground_root_px'][1]
    assert all(expected[i].getbbox()[3]==ground for i in (0,1,3,4))
    assert expected[2].getbbox()[3]<ground,'Extended airborne stride was flattened'
    mob,images,origin=rig(meta)
    assert mob['actions']['move']['poses']==[1,2,3]
    assert mob['actions']['hit']['reaction_pose']==4 and mob['actions']['death']['poses']==[4]
    assert all(4 not in a['poses'] for key,a in mob['actions'].items() if key in ('idle','move','attack-a','attack-b'))
    assert mob['actions']['attack-b']['mode']=='none'
    assert meta['binding']['lean']==meta['binding']['hover']==0
    assert mob_ranged.sample(mob,meta['binding'],mob_ranged.RELEASE,True)['pose']==meta['release_pose']==1
    assert expected[1].getpixel(tuple(meta['release_socket_px']))[3]==255
    assert sheet(mob,images,origin).tobytes()==Image.open(FOLDER/NAMES[0]).tobytes()
    assert set(meta['outputs'])==set(NAMES)
    for name,entry in meta['outputs'].items():
        path=FOLDER/name;assert file_record(path)==entry
        if path.suffix!='.gif':continue
        with Image.open(path) as gif:
            assert gif.info['loop']==0 and entry['duration_ms']==(9600 if 'actions' in name else 8000)
            palettes,elapsed=set(),0
            for n in range(gif.n_frames):
                gif.seek(n);gif.load()
                if gif.getpalette():palettes.add(tuple(gif.getpalette()))
                if 'combat' in name:
                    mirror=elapsed>=4000
                    for column in (0,1):
                        left=630 if mirror else 220
                        crop=gif.convert('RGB').crop((column*1000+left,350,column*1000+left+150,505))
                        assert wolf_pixels(crop)>150,'Wolf caster missing'
                elapsed+=gif.info['duration']
            assert len(palettes)<=1
    print('PASS 178-hl: 5 RGBA poses; clean alpha, shared ground root, stride1/2/3, eye/socket, palette, bounds, GIF timing/hashes')
    return mob_53_hl.nso_inventory(meta)


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--verify',action='store_true');args=parser.parse_args()
    mob_study.load();meta=load()
    if not args.verify:render(meta)
    verify(meta)
