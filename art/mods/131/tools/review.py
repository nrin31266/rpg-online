"""Build/verify 131-hl reviews. Writes only 131 and its checksum ledger entries.

NSO renderers and the completed 53 translation/compositing helpers are read-only
dependencies. No original build entry point or sprite extractor is invoked.
"""
import argparse
import copy
from functools import lru_cache
import importlib.util
import json
import math
from pathlib import Path
import sys

from PIL import Image, ImageDraw, ImageOps

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parents[1]
ROOT = HERE.parents[2]
spec = importlib.util.spec_from_file_location('hl53_readonly', ROOT/'art/mods/53/tools/review.py')
shared = importlib.util.module_from_spec(spec)
spec.loader.exec_module(shared)
build, mob_study, mob_ranged = shared.build, shared.mob_study, shared.mob_ranged
sha = shared.sha
contact_origin, death_pivot = shared.contact_origin, shared.death_pivot
death_layer, death_placement = shared.death_layer, shared.death_placement

NAMES = ('131-hl-frames.png', '131-hl-actions.gif', '131-hl-combat.gif')
COMPARE = '131-hl-death-compare.png'
SAMPLE_MS, DEATH_SAMPLES, DEATH_START = 100, 48, 10
COMBAT_HALF = mob_ranged.PERIOD + DEATH_START + DEATH_SAMPLES
SOURCE_SHA = '9b1579a036d43332e03725ff61e6ac0e6747a6dfc61dcb619f814259031fe6e4'
OLD_SHA = (
    '662fcae4e4e4f0373a2c530dbe90bc920477145358453e776154c8d8ab6c73e6',
    '74f4b7923fa41213d99d23cc7f9b1a62c87c02b3c7487bbb26a40ec3ffa53b57',
    '58d71f6f53304f01f507bae0d0dae8b2ef16c39f2ea19dc07456550b0ca9e0d3',
)
COMPONENTS = ((203878, (333,311,1054,793)), (509, (1019,276,1046,301)),
              (408, (1071,247,1095,268)), (365, (1095,311,1118,329)))
SCALE = math.sqrt(5351 / 203878)
CANVAS, SOURCE_CONTACT, CONTACT = (168,96), (623,793), (84,93)
COUNTER_AIM = (90,60)  # Authored on Idle PNG, not on NSO 53's silhouette.


@lru_cache(None)
def actor_assets(outfit):
    assets = shared.actor_assets(outfit)
    # build.load inside the actor helper resets supplemental mob/ranged entries.
    mob_study.load()
    return assets


def load():
    return json.loads((HERE/'manifest.json').read_text())


def alpha_components(image):
    """Four-connected opaque regions; keep body AND the three approved particles."""
    w,h = image.size
    opaque = {y*w+x for y in range(h) for x in range(w)
              if image.getpixel((x,y))[3] >= 128}
    result = []
    while opaque:
        seed = opaque.pop()
        todo, pixels = [seed], [seed]
        while todo:
            p = todo.pop(); x,y = p%w,p//w
            for q,valid in ((p-1,x>0),(p+1,x+1<w),(p-w,y>0),(p+w,y+1<h)):
                if valid and q in opaque:
                    opaque.remove(q);todo.append(q);pixels.append(q)
        xs,ys = [p%w for p in pixels],[p//w for p in pixels]
        result.append((len(pixels),(min(xs),min(ys),max(xs)+1,max(ys)+1)))
    return sorted(result,reverse=True)


def normalize_death():
    path = HERE/'source/death.png'
    assert sha(path) == SOURCE_SHA, 'Approved death source changed'
    with Image.open(path) as source:
        assert source.mode == 'RGBA' and source.size == (1427,1102)
        source = source.copy()
    assert alpha_components(source) == list(COMPONENTS), 'Unexpected opaque source regions'
    # Preserve RGB exactly at opaque samples; transparent RGB is explicitly clean.
    source.putdata([(*c[:3],255) if c[3]>=128 else (0,0,0,0) for c in source.getdata()])
    transform = (1/SCALE,0,SOURCE_CONTACT[0]-CONTACT[0]/SCALE,
                 0,1/SCALE,SOURCE_CONTACT[1]-CONTACT[1]/SCALE)
    return source.transform(CANVAS,Image.Transform.AFFINE,transform,
                            resample=Image.Resampling.NEAREST,fillcolor=(0,0,0,0))


def death_timeline():
    result = []
    for frame in range(DEATH_SAMPLES):
        dy = round(mob_study.death_offset(frame+2)[1]*2/3) if frame<=14 else 0
        phase = ('death-start' if frame==0 else 'launch' if frame<=4 else
                 'first-fall' if frame<=8 else 'rebound' if frame<=11 else
                 'final-fall' if frame<=14 else 'dead')
        result.append(dict(frame=frame,time_ms=frame*100,duration_ms=100,pose=3,
                           offset_x=0,offset_y=dy,phase=phase,on_ground=dy==0,
                           ground_impact=frame in (8,14),fatal_event=frame==0,terminal=frame>=15))
    return result


def rig(meta):
    draws = []
    for i in range(4):
        with Image.open(HERE/meta['assets'][f'131_hl_{i}']['file']) as image:
            draws.append([(image.convert('RGBA'),None)])
    return copy.deepcopy(meta['mob']), *mob_study.canvases(draws)


def sheet(images,origin):
    cells = [mob_study.panel(im,f'131-hl Trúc Giáp Thú / pose {i}'+(' / death' if i==3 else ''),
                            origin,'AI remake / density 3 / draft') for i,im in enumerate(images)]
    w,h = cells[0].size
    board = Image.new('RGB',(w*len(cells),h),build.BG)
    for i,cell in enumerate(cells):board.paste(cell,(i*w,0))
    return board


def death_cell(images,origin,tick):
    size = (max(386,images[3].width),images[3].height+176)
    root = (size[0]//2,death_pivot(images,origin)[1]+64)
    sample = death_timeline()[tick]
    stage = Image.new('RGBA',size)
    ImageDraw.Draw(stage).line((30,root[1],size[0]-30,root[1]),fill='#526174')
    stage.alpha_composite(death_layer(images,origin,sample,size,root))
    cell = Image.new('RGB',(max(410,size[0]+24),size[1]+100),build.BG)
    left = (cell.width-size[0])//2
    cell.paste(stage,(left,60),stage)
    d = ImageDraw.Draw(cell)
    d.text((12,8),'Chết — bật / nảy / rơi / pose 3',font=build.FONT,fill='white')
    d.text((12,30),'Chỉ pose 3 / X, hướng cố định / dịch Y',font=build.FONT,fill='#b8c7d9')
    x,y = left+root[0],60+root[1]
    d.line((x-7,y,x+7,y),fill='#718096');d.line((x,y-3,x,y+3),fill='#718096')
    d.text((12,cell.height-25),f'{sample["phase"]} / pose 3 / y={sample["offset_y"]}',
           font=build.FONT,fill='#b8c7d9')
    return cell


def actions_frame(meta,mob,images,origin,tick,mirror):
    proxy = copy.deepcopy(mob)
    proxy['actions']['death'].update(mode='loop',poses=[3])
    frame = mob_study.action_grid(proxy,images,origin,tick,mirror)
    cell = death_cell(images,origin,tick)
    frame.paste(cell,(cell.width,2*cell.height))
    return frame


@lru_cache(None)
def counter_path(outfit):
    """NSO build.arrow_path fixed-point algorithm, parameterized for HL 131 aim.

    Keep source integer launch, direction variants, remainder integration and
    terminal sample; do not mutate the reference module's global AIM_OFFSETS.
    """
    _,_,_,arrows,skills = actor_assets(outfit)
    entry = skills[16]['stand'][4]
    px,py = mob_ranged.FAR_X//build.SCALE-entry['adx'],mob_ranged.SOURCE[1]//build.SCALE+entry['ady']
    aim = (mob_ranged.SOURCE[0]+COUNTER_AIM[0]-66,
           mob_ranged.SOURCE[1]+COUNTER_AIM[1]-93)
    tx,ty = (n//build.SCALE for n in aim)
    source = build.mob_image(131,0)
    qw,qh = source.width//build.SCALE//4,source.height//build.SCALE//4
    rx=ry=0;path=[]
    for age in range(11):
        variant,transform = build.arrow_direction(tx-px,-(ty-py))
        entry_image = arrows[entry['arrowId']][variant]
        im = build.image_for(dict(image=entry_image,transform=transform))
        path.append(dict(role='projectile',image=entry_image,transform=transform,
                         x=px*build.SCALE-im.width//2,y=py*build.SCALE-im.height//2))
        dx,dy = tx-px,ty-py
        shift = 3 if dx+dy<60 else 4
        if px!=tx:
            if 0<abs(dx)<5:px=tx
            else:rx+=dx<<2;px+=rx>>shift;rx&=15
        if py!=ty:
            if 0<abs(dy)<5:py=ty
            else:ry+=dy<<2;py+=ry>>shift;ry&=15
        if age+1>=10 or (tx-qw<=px<=tx+qw and ty-qh<=py<=ty+qh):
            path.append(dict(path[-1],x=tx*build.SCALE-im.width//2,y=ty*build.SCALE-im.height//2))
            return path
    raise AssertionError('Counter arrow did not resolve')


def lethal_state(tick):
    index = tick-DEATH_START
    return index, None if index<0 else death_timeline()[index]


def lethal_scene(meta,images,origin,tick,ranged,mirror):
    stage = Image.new('RGBA',(mob_ranged.WIDTH,mob_ranged.HEIGHT))
    x,y = mob_ranged.SOURCE
    target_x = mob_ranged.FAR_X if ranged else x+meta['binding']['near_distance']
    ImageDraw.Draw(stage).line((35,y,stage.width-35,y),fill='#526174')
    _,sample = lethal_state(tick)
    if sample is None:
        pivot = contact_origin(images,origin)
        stage.alpha_composite(images[0],(x-pivot[0],y-pivot[1]))
    else:
        root = (stage.width-x if mirror else x,y)
        layer = death_layer(images,origin,sample,stage.size,root)
        # Cancel only Death's scene flip so its original orientation is fixed.
        stage.alpha_composite(ImageOps.mirror(layer) if mirror else layer)
    actors,attacks,_,_,_ = actor_assets(meta['target_outfit'])
    path = counter_path(meta['target_outfit']) if ranged else []
    release = DEATH_START-len(path)
    attack_start = release-4 if ranged else DEATH_START-2
    step = tick-attack_start; pid = 16 if ranged else 0
    actor = attacks[pid][step] if 0<=step<len(attacks[pid]) else actors[pid]
    stage.alpha_composite(actor,(target_x-120,y-170))
    if ranged and release<=tick<DEATH_START:
        arrow = path[tick-release]
        stage.alpha_composite(build.image_for(arrow),(arrow['x'],arrow['y']))
    if mirror:stage = ImageOps.mirror(stage)
    out = Image.new('RGB',stage.size,build.BG);out.paste(stage,(0,0),stage)
    d = ImageDraw.Draw(out)
    d.text((15,15),('ĐÁNH XA' if ranged else 'ĐÁNH GẦN')+' / PHẢN ĐÒN CHÍ MẠNG (DEMO)',font=build.FONT,fill='white')
    detail = 'counter windup / projectile (ngoài Death)' if sample is None else f'{sample["phase"]} / pose 3 / y={sample["offset_y"]}'
    d.text((15,40),detail,font=build.FONT,fill='#b8c7d9')
    d.text((15,65),'Shared Death timeline / '+('trái' if mirror else 'phải'),font=build.FONT,fill='#b8c7d9')
    d.text((15,stage.height-65),'Fatal một lần → bật 32px → nảy 12px → tiếp đất → pose 3',font=build.FONT,fill='#b8c7d9')
    d.text((15,stage.height-40),'Minh họa review; không HP/damage/skill mới hoặc Unity gameplay',font=build.FONT,fill='#b8c7d9')
    return out


def combat_frames(meta,mob,images,origin):
    actors,_,effects,_,_ = actor_assets(meta['target_outfit'])
    mob_study.load()
    pivot = contact_origin(images,origin)
    for mirror in (False,True):
        for tick in range(COMBAT_HALF):
            frame = Image.new('RGB',(2000,620),build.BG)
            ImageDraw.Draw(frame).text((15,12),'131-hl Trúc Giáp Thú — remake / visual review / draft',font=build.FONT,fill='white')
            for col,ranged in enumerate((False,True)):
                if tick<mob_ranged.PERIOD:
                    scene = mob_ranged.scene('131-hl',mob,meta['binding'],images,pivot,
                                            actors,effects[50],tick,ranged,mirror)
                else:
                    scene = lethal_scene(meta,images,origin,tick-mob_ranged.PERIOD,ranged,mirror)
                frame.paste(scene,(col*1000,60))
            yield frame


def comparison(meta,images,origin):
    ticks = (0,4,8,11,14,15,47)
    board = Image.new('RGB',(250*len(ticks),280),build.BG)
    ImageDraw.Draw(board).text((12,12),'Trúc Giáp Thú 131 / chỉ sprite 3 / cùng tỷ lệ, hướng, X / chỉ dịch Y',font=build.FONT,fill='white')
    for col,tick in enumerate(ticks):
        tile = Image.new('RGBA',(250,220));root=(125,160)
        ImageDraw.Draw(tile).line((6,160,244,160),fill='#526174')
        sample = death_timeline()[tick]
        tile.alpha_composite(death_layer(images,origin,sample,tile.size,root))
        d = ImageDraw.Draw(tile)
        d.text((8,5),f'f{tick} / {tick*100}ms / pose 3',font=build.FONT,fill='white')
        d.text((8,27),f'X=0, Y={sample["offset_y"]}',font=build.FONT,fill='#b8c7d9')
        d.text((8,190),sample['phase'],font=build.FONT,fill='#b8c7d9')
        board.paste(tile,(250*col,60),tile)
    return board


def record(path):
    with Image.open(path) as image:
        duration=0;disposal=set()
        for n in range(image.n_frames):
            image.seek(n);image.load();duration+=image.info.get('duration',0)
            if path.suffix=='.gif':disposal.add(image.disposal_method)
        entry = dict(file=path.relative_to(HERE).as_posix(),sha256=sha(path),
                     size=list(image.size),frames=image.n_frames,duration_ms=duration)
        if path.suffix=='.gif':entry.update(loop=image.info['loop'],disposal=sorted(disposal))
        return entry


def checksum():
    ledger = ROOT/'art/mods/SHA256SUMS'
    rows = {name:digest for digest,name in (s.split('  ',1) for s in ledger.read_text().splitlines())}
    for name in ('source/death.png','sprites/131_hl_3.png',*[f'study/{n}' for n in (*NAMES,COMPARE)]):
        relative = 'art/mods/131/'+name
        rows[relative] = sha(ROOT/relative)
    ledger.write_text(''.join(f'{digest}  {name}\n' for name,digest in sorted(rows.items())))


def render():
    meta = load()
    for i,digest in enumerate(OLD_SHA):assert sha(HERE/f'sprites/131_hl_{i}.png')==digest
    normalize_death().save(HERE/'sprites/131_hl_3.png')
    meta['assets']['131_hl_3'] = record(HERE/'sprites/131_hl_3.png')
    mob,images,origin = rig(meta)
    sheet(images,origin).save(HERE/'study'/NAMES[0])
    shared.mob_53_hl.save_gif(HERE/'study'/NAMES[1],
        (actions_frame(meta,mob,images,origin,t,mirror) for mirror in (False,True) for t in range(48)))
    shared.mob_53_hl.save_gif(HERE/'study'/NAMES[2],combat_frames(meta,mob,images,origin))
    comparison(meta,images,origin).save(HERE/'study'/COMPARE)
    meta['review_canvas'] = dict(size=list(images[0].size),origin=list(origin),pose_scale=1)
    meta['outputs'] = {n:record(HERE/'study'/n) for n in (*NAMES,COMPARE)}
    (HERE/'manifest.json').write_text(json.dumps(meta,ensure_ascii=False,indent=2)+'\n')
    checksum()


def verify():
    meta = load()
    assert sha(HERE/'source/death.png')==SOURCE_SHA
    assert sha(HERE/'source/source.png')==meta['source']['sha256']
    expected = normalize_death()
    with Image.open(HERE/'sprites/131_hl_3.png') as actual:
        assert actual.mode=='RGBA' and actual.tobytes()==expected.tobytes()
        assert actual.size==CANVAS and actual.getbbox()==(37,5,164,93)
    for i,digest in enumerate(OLD_SHA):assert sha(HERE/f'sprites/131_hl_{i}.png')==digest
    for entry in meta['assets'].values():assert record(HERE/entry['file'])==entry
    assert meta['death_timeline']==death_timeline()
    mob,images,origin = rig(meta)
    with Image.open(HERE/'study'/NAMES[0]) as actual:assert sheet(images,origin).tobytes()==actual.tobytes()
    probes = {NAMES[1]:{},NAMES[2]:{}}
    for mirror in (False,True):
        for t in (0,4,8,11,14,15,47):
            probes[NAMES[1]][(48*mirror+t)*100] = actions_frame(meta,mob,images,origin,t,mirror)
    for n,frame in enumerate(combat_frames(meta,mob,images,origin)):
        if n%COMBAT_HALF in (12,20,44,49,50,54,58,61,64,65,97):probes[NAMES[2]][n*100]=frame
    for name,entry in meta['outputs'].items():
        path = HERE/entry['file'];assert record(path)==entry
        if path.suffix!='.gif':continue
        assert entry['duration_ms']==(9600 if name==NAMES[1] else 19600)
        assert entry['loop']==0 and entry['disposal']==[2]
        with Image.open(path) as gif:
            palette = Image.new('P',(1,1));palette.putpalette(gif.getpalette())
            palettes=set();elapsed=0;pending=dict(probes[name])
            for n in range(gif.n_frames):
                gif.seek(n);gif.load();duration=gif.info['duration']
                assert duration>0 and duration%100==0 and gif.disposal_method==2
                if gif.getpalette():palettes.add(tuple(gif.getpalette()))
                for time in list(pending):
                    if elapsed<=time<elapsed+duration:
                        expected = pending.pop(time).quantize(palette=palette,dither=Image.Dither.NONE).convert('RGB')
                        assert gif.convert('RGB').tobytes()==expected.tobytes(),(name,time)
                elapsed+=duration
            assert not pending and len(palettes)==1
    for name,digest in meta['motion_reference']['reference_files'].items():assert sha(ROOT/name)==digest
    for row in (ROOT/'art/mods/SHA256SUMS').read_text().splitlines():
        digest,name = row.split('  ',1);assert sha(ROOT/name)==digest,name
    print('PASS 131-hl: four poses; shared pose3-only Death 32/12; GIF decode/probes/timing; ledger hashes.')


if __name__=='__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--verify',action='store_true');args=parser.parse_args()
    if not args.verify:render()
    verify()
