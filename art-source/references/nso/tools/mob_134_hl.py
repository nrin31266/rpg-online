"""Huyền Nhãn Phong: body-anchored flying remake using the existing study pipeline."""
import argparse
import copy
import json

from PIL import Image, ImageDraw, ImageOps

import build
import mob_study
import mob_ranged
import mob_53_hl

META = (build.HERE / '../../work/mobs/134_hl/manifest.json').resolve()
KEY = '134-hl'
ARTWORK = build.HERE.parents[2] / 'art/mods/134'
FOLDER = ARTWORK / 'study'
SPRITES = ARTWORK / 'sprites'
NAMES = tuple(f'{KEY}-{kind}.{ext}' for kind,ext in (
    ('frames','png'),('actions','gif'),('combat','gif')))
file_record = mob_53_hl.file_record
save_gif = mob_53_hl.save_gif


def load():
    return mob_53_hl.current_metadata('134')


def clean_pose(image, particle_regions):
    """Keep one insect plus explicitly authored reaction particles; discard other alpha."""
    cleaned,removed = mob_53_hl.largest_component(image)
    for box in particle_regions:
        assert 0<=box[0]<box[2]<=image.width and 0<=box[1]<box[3]<=image.height
        part = image.crop(box)
        part.putalpha(part.getchannel('A').point(lambda a:255 if a>=128 else 0))
        assert part.getbbox(), 'Missing authored reaction particle'
        cleaned.alpha_composite(part,(box[0],box[1]))
        removed -= sum(bool(a) for a in part.getchannel('A').getdata())
    assert removed>=0, 'Particle region overlaps the body or another particle'
    cleaned.paste((0,0,0,0),(0,0),cleaned.getchannel('A').point(lambda a:255 if not a else 0))
    return cleaned,removed


def amber(c):
    return c[3] and c[0]>c[1]*1.12 and c[1]>c[2]*1.4 and c[0]>150


def extract(meta):
    source = build.HERE/meta['source']['file']
    assert build.sha(source.read_bytes())==meta['source']['sha256'], 'Source changed'
    image = Image.open(source).convert('RGBA')
    assert list(image.size)==meta['source']['size']
    norm = meta['normalization'];scale = norm['uniform_scale']
    colors = [tuple(bytes.fromhex(h)) for h in meta['palette_hex']]
    assert len(colors)==norm['palette_colors']==32
    palette = Image.new('P',(1,1))
    palette.putpalette([c for rgb in colors for c in rgb]+list(colors[0])*(256-len(colors)))
    results,records = [],[]
    for i,cell in enumerate(norm['source_cells']):
        cleaned,removed = clean_pose(image.crop(cell),norm['particle_regions_in_cell'][i])
        bbox = cleaned.getbbox();w,h = bbox[2]-bbox[0],bbox[3]-bbox[1]
        assert list(bbox)==norm['expected_source_bboxes'][i], 'Source cell trims or shifts a wing'
        assert sum(bool(a) for a in cleaned.getchannel('A').getdata())==norm['expected_source_opaque_counts'][i], 'Source components changed'
        size = round(w*scale),round(h*scale)
        root = norm['source_body_roots_in_cell'][i]
        local_root = [round((root[0]-bbox[0])*size[0]/w),round((root[1]-bbox[1])*size[1]/h)]
        pos = [norm['body_root_px'][k]-local_root[k] for k in (0,1)]
        assert min(pos)>=3 and pos[0]+size[0]<=meta['canvas'][0]-3 and pos[1]+size[1]<=meta['canvas'][1]-3, 'Pose exceeds padded canvas'
        sprite = cleaned.crop(bbox).resize(size,Image.Resampling.NEAREST)
        converted = sprite.convert('RGB').quantize(palette=palette,dither=Image.Dither.NONE).convert('RGBA')
        converted.putalpha(sprite.getchannel('A'))
        converted.paste((0,0,0,0),(0,0),sprite.getchannel('A').point(lambda a:255 if not a else 0))
        result = Image.new('RGBA',tuple(meta['canvas']));result.alpha_composite(converted,tuple(pos))
        results.append(result)
        records.append({'pose':i,'source_cell':cell,'source_bbox_in_cell':list(bbox),
                        'source_body_root_in_cell':root,'resized_size':list(size),'local_body_root_px':local_root,
                        'paste_px':pos,'content_bbox_px':list(result.getbbox()),'removed_detached_pixels':removed,
                        'nearest_rounding_aspect_error':abs((size[0]/size[1])/(w/h)-1)})
    return results,records


def rig(meta):
    mob = copy.deepcopy(meta['mob'])
    return mob, *mob_study.canvases(mob_53_hl.artwork_draws(meta))


def sheet(mob,images,origin):
    cells = [mob_study.panel(im,f'134-hl Huyền Nhãn Phong / pose {i}',origin,
             'AI remake / body anchor / density 3 / draft') for i,im in enumerate(images)]
    w,h = cells[0].size;result = Image.new('RGB',(4*w,h),build.BG)
    for i,cell in enumerate(cells):result.paste(cell,(i*w,0))
    return result


def bobbed(images,tick,meta):
    dy = meta['presentation_bob_px'][(tick//2)%len(meta['presentation_bob_px'])]
    results=[]
    for image in images:
        shifted=Image.new('RGBA',image.size);shifted.alpha_composite(image,(0,dy));results.append(shifted)
    return results


def action_grid(meta,mob,images,origin,tick,mirrored=False):
    # Existing six-cell renderer; shift the rasters, never stretch/rotate the wings.
    return mob_study.action_grid(mob,bobbed(images,tick,meta),origin,tick,mirrored)


def combat_frames(meta,mob,images,origin):
    poses,parts,effects,*_=build.load()
    actors={p:ImageOps.mirror(build.compose(build.actor(p,poses,parts,weapon=12,origin=(120,170),
            outfit=meta['target_outfit']),size=(240,190))) for p in (0,21)}
    for mirrored in (False,True):
        for tick in range(mob_ranged.PERIOD):
            frame=Image.new('RGB',(mob_ranged.WIDTH*2,mob_ranged.HEIGHT+60),build.BG)
            ImageDraw.Draw(frame).text((15,12),'134-hl Huyền Nhãn Phong — flying remake / visual review / draft',font=build.FONT,fill='white')
            for column,ranged in enumerate((False,True)):
                frame.paste(mob_ranged.scene(KEY,mob,meta['binding'],images,origin,actors,effects[50],
                            tick,ranged,mirrored),(column*mob_ranged.WIDTH,60))
            yield frame


def render(meta):
    current = mob_53_hl.active_review('134')
    if current is not None:
        return current.render()
    images,meta['extraction']=extract(meta);meta['assets']={}
    for i,im in enumerate(images):
        path=SPRITES/f'134_hl_{i}.png';im.save(path)
        meta['assets'][f'134_hl_{i}']=file_record(path)
    socket=meta['release_socket_px'];pose=meta['release_pose']
    assert images[pose].getpixel(tuple(socket))[3]==255, 'Release socket outside attack body'
    meta['binding']['muzzle']=[socket[0]-images[pose].width//2,socket[1]-images[pose].height]
    mob,canvases,origin=rig(meta)
    sheet(mob,canvases,origin).save(FOLDER/NAMES[0])
    save_gif(FOLDER/NAMES[1],(action_grid(meta,mob,canvases,origin,t,mirror)
             for mirror in (False,True) for t in range(48)))
    save_gif(FOLDER/NAMES[2],combat_frames(meta,mob,canvases,origin))
    meta['outputs']={name:file_record(FOLDER/name) for name in NAMES}
    META.write_text(json.dumps(meta,ensure_ascii=False,indent=2)+'\n')


def verify(meta=None):
    if meta is not None and 'restored_from' in meta:
        return mob_53_hl.verify_current(meta)
    if meta is None:
        current = mob_53_hl.active_review('134')
        if current is not None:
            current.verify()
            return mob_53_hl.nso_inventory(current.load())
    meta=meta or load()
    assert meta['id']==KEY and meta['origin']=='user-supplied-ai-remake-referencing-nso'
    assert meta['density']==3 and meta['pivot']==[0.5,0]
    expected,records=extract(meta);assert records==meta['extraction']
    shared_colors={tuple(bytes.fromhex(h)) for h in meta['palette_hex']}
    for i,image in enumerate(expected):
        path=build.HERE/meta['assets'][f'134_hl_{i}']['file']
        with Image.open(path) as png:png.verify()
        new=Image.open(path).convert('RGBA')
        assert list(new.size)==meta['canvas'] and new.tobytes()==image.tobytes()
        assert file_record(path)==meta['assets'][f'134_hl_{i}']
        assert set(new.getchannel('A').getdata())=={0,255}
        assert all(c==(0,0,0,0) for c in new.getdata() if not c[3])
        assert {c[:3] for c in new.getdata() if c[3]}<=shared_colors
        bbox=new.getbbox();assert bbox[0]>=3 and bbox[1]>=3 and new.width-bbox[2]>=3 and new.height-bbox[3]>=3
        root=[records[i]['paste_px'][k]+records[i]['local_body_root_px'][k] for k in (0,1)]
        assert root==meta['normalization']['body_root_px'], 'Body anchor drift'
        assert sum(amber(c) for c in new.getdata())>=3, 'Amber eye/beak lost'
        assert records[i]['nearest_rounding_aspect_error']<.015
        # Pixel-for-pixel extraction and explicit particle rectangles whitelist the 3 Hit dots.
        main,_=mob_53_hl.largest_component(new)
        detached=sum(a>0 for a in new.getchannel('A').getdata())-sum(a>0 for a in main.getchannel('A').getdata())
        assert (detached==0 if i!=3 else 20<=detached<=80), 'Unexpected detached pixels'
    for tick in range(16):
        shifted=bobbed(expected,tick,meta)
        for image,original in zip(shifted,expected):
            assert sum(bool(a) for a in image.getchannel('A').getdata())==sum(bool(a) for a in original.getchannel('A').getdata()), 'Bobbing clips a wing'
    mob,images,origin=rig(meta)
    assert mob['type']==4 and mob['actions']['attack-a']['poses']==[2]
    assert mob['actions']['hit']['reaction_pose']==3 and mob['actions']['attack-b']['mode']=='none'
    assert meta['binding']['hover']==-60 and meta['binding']['lean']==0
    assert mob_ranged.sample(mob,meta['binding'],mob_ranged.RELEASE,True)['pose']==meta['release_pose']==2
    assert expected[2].getpixel(tuple(meta['release_socket_px']))[3]==255
    assert amber(expected[2].getpixel(tuple(meta['release_socket_px']))), 'Socket must stay on the golden beak'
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
                        left=580 if mirror else 210
                        crop=gif.convert('RGB').crop((column*1000+left,250,column*1000+left+210,500))
                        assert sum(b>r*1.1 and b>g*1.15 and b>40 for r,g,b in crop.getdata())>100,'Flying caster missing'
                elapsed+=gif.info['duration']
            assert len(palettes)<=1
    print('PASS 134-hl: 4 RGBA poses; body anchors, wings, Hit particles, bobbing, socket, palette, bounds, GIF timing/hashes')
    return mob_53_hl.nso_inventory(meta)


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--verify',action='store_true');args=parser.parse_args()
    mob_study.load();meta=load()
    if not args.verify:render(meta)
    verify()
