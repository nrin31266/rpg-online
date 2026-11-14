"""Rebuild four-pose 53-hl reviews; all writes stay inside art/mods.

Keep the approved death PNG byte-for-byte. Normalize only its review view with
nearest-neighbor; do not regenerate sprites 0/1/2 or call any NSO render/verify writer.
"""
import argparse
import copy
from functools import lru_cache
import hashlib
import json
import math
from pathlib import Path
import sys

from PIL import Image, ImageDraw, ImageOps

HERE = Path(__file__).resolve().parents[1]
ROOT = HERE.parents[2]
sys.path.insert(0,str(ROOT/'art-source/references/nso/tools'))
import build
import mob_study
import mob_ranged
import mob_53_hl

NAMES = ('53-hl-frames.png','53-hl-actions.gif','53-hl-combat.gif')
COMPARE = '53-hl-death-compare.png'
SAMPLE_MS = 100
DEATH_SAMPLES = 48
COUNTER_PREP = 8
DEATH_START = COUNTER_PREP + 2  # Counter impact; all earlier living frames are outside Death.
COMBAT_HALF = mob_ranged.PERIOD + DEATH_START + DEATH_SAMPLES


def death_timeline():
    """Only pose3, fixed X. Reuse NSO Y arcs, then hold grounded for the rest."""
    result = []
    for frame in range(DEATH_SAMPLES):
        if frame < 3:
            phase,dy = 'death-start',0
        elif frame <= 16:
            _,dy = mob_study.death_offset(frame)
            phase = ('launch' if frame<=6 else 'first-fall' if frame<=10 else
                     'rebound' if frame<=13 else 'final-fall')
        else:
            phase,dy = 'dead',0
        result.append({'frame':frame,'time_ms':frame*SAMPLE_MS,'duration_ms':SAMPLE_MS,
                       'pose':3,'offset_x':0,'offset_y':dy,'phase':phase,
                       'on_ground':dy==0,'ground_impact':frame in (10,16),
                       'fatal_event':frame==0,'terminal':frame>=17})
    return result


def contact_origin(images,origin):
    """Bind to opaque body support, not the 3px source padding or faint alpha noise."""
    bottom = images[0].getchannel('A').point(lambda a:255 if a>=128 else 0).getbbox()[3]
    return origin[0],bottom


def death_pivot(images,origin):
    # Death has no dependency on any live/Hit raster, including for its ground anchor.
    bottom = images[3].getchannel('A').point(lambda a:255 if a>=128 else 0).getbbox()[3]
    return origin[0],bottom


def death_placement(images,origin,sample,root,direction=1):
    pivot=death_pivot(images,origin)
    return (root[0]-pivot[0]+direction*sample['offset_x'],
            root[1]-pivot[1]+sample['offset_y'])


def death_layer(images,origin,sample,size,root):
    """The single shared raster compositor: translation only, never blend/rotate/scale."""
    assert sample['pose']==3 and sample['offset_x']==0
    layer = Image.new('RGBA',size)
    layer.alpha_composite(images[3],death_placement(images,origin,sample,root))
    return layer


def death_cell(images,origin,tick):
    stage_size = (max(386,images[3].width),images[3].height+176)
    root = (stage_size[0]//2,death_pivot(images,origin)[1]+64)
    sample = death_timeline()[tick]
    stage = Image.new('RGBA',stage_size)
    ImageDraw.Draw(stage).line((30,root[1],stage.width-30,root[1]),fill='#526174')
    stage.alpha_composite(death_layer(images,origin,sample,stage_size,root))
    panel_root = root
    # Keep this exact death orientation even when the five living cells switch facing.
    cell = Image.new('RGB',(max(410,stage.width+24),stage.height+100),build.BG)
    left = (cell.width-stage.width)//2
    cell.paste(stage,(left,60),stage)
    d = ImageDraw.Draw(cell)
    d.text((12,8),'Chết — bật / nảy / rơi / pose 3',font=build.FONT,fill='white')
    d.text((12,30),'Chỉ pose 3 / X cố định / chỉ dịch Y',font=build.FONT,fill='#b8c7d9')
    ax,ay=left+panel_root[0],60+panel_root[1]
    d.line((ax-7,ay,ax+7,ay),fill='#718096')
    d.line((ax,ay-3,ax,ay+3),fill='#718096')
    d.text((12,cell.height-25),f'{sample["phase"]} / pose {sample["pose"]} / y={sample["offset_y"]}',
           font=build.FONT,fill='#b8c7d9')
    return cell


def actions_frame(meta,mob,images,origin,tick,mirror):
    # First five cells use the source sampler exactly; Death reads only image3.
    proxy=copy.deepcopy(mob)
    proxy['actions']['death'].update(mode='loop',poses=[3])
    out=mob_study.action_grid(proxy,images,origin,tick,mirror)
    cell=death_cell(images,origin,tick)
    out.paste(cell,(cell.width,2*cell.height))
    return out


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def load():
    return json.loads((HERE/'manifest.json').read_text())


def death_view(meta):
    """Whole source canvas, one uniform nearest transform, no alpha/palette changes."""
    with Image.open(HERE/meta['assets']['53_hl_3']['file']) as im:
        source = im.convert('RGBA')
    s = meta['death_review']['scale']
    size = tuple(math.ceil(n*s) for n in source.size)
    view = source.transform(size,Image.Transform.AFFINE,(1/s,0,0,0,1/s,0),
                            resample=Image.Resampling.NEAREST,fillcolor=(0,0,0,0))
    x,y = meta['death_review']['source_contact_px']
    dx,dy = meta['death_review']['world_contact_offset_px']
    return view,(-round(x*s)+dx,-round(y*s)+dy)


def rig(meta):
    draws = []
    for i in range(3):
        with Image.open(HERE/meta['assets'][f'53_hl_{i}']['file']) as im:
            draws.append([(im.convert('RGBA'),None)])
    view,pos = death_view(meta)
    draws.append([(view,pos)])
    images,origin = mob_study.canvases(draws)
    return copy.deepcopy(meta['mob']),images,origin


def sheet(images,origin):
    cells = [mob_study.panel(im,f'53-hl Nấm Yêu / pose {i}'+(' / death' if i==3 else ''),
                             origin,'AI remake / density 3 / draft') for i,im in enumerate(images)]
    w,h = cells[0].size
    out = Image.new('RGB',(w*4,h),build.BG)
    for i,cell in enumerate(cells):out.paste(cell,(w*i,0))
    return out


@lru_cache(None)
def actor_assets(outfit):
    mob_study.load()
    poses,parts,effects,arrows,skills,*_ = build.load()
    actors = {p:ImageOps.mirror(build.compose(build.actor(p,poses,parts,weapon=12,
              origin=(120,170),outfit=outfit),size=(240,190))) for p in (0,21)}
    actors[16] = ImageOps.mirror(build.compose(build.actor(0,poses,parts,weapon=14,
                        origin=(120,170),outfit=outfit),size=(240,190)))
    # Recompose the existing player action at the same actor-window root as its idle.
    attacks = {pid:[ImageOps.mirror(build.compose(frame,size=(240,190),
                          offset=(build.ORIGIN[0]-120,build.ORIGIN[1]-170))) for frame in
                    build.action(pid,poses,parts,effects,skills,outfit=outfit)] for pid in (0,16)}
    return actors,attacks,effects,arrows,skills


def counter_path(meta):
    _,_,_,arrows,skills = actor_assets(meta['target_outfit'])
    entry = dict(skills[16]['stand'][4])
    entry['adx'] = -entry['adx']  # The existing target faces the mushroom on its left.
    target_x = mob_ranged.FAR_X
    return build.arrow_path(entry,arrows[entry['arrowId']],53,*mob_ranged.SOURCE,
                            origin=(target_x,mob_ranged.SOURCE[1]))


def lethal_state(tick):
    # tick is local to the inserted counter-demo, not the normal combat loop.
    death_frame = tick-DEATH_START
    sample = None if death_frame<0 else death_timeline()[death_frame]
    return death_frame,sample


def lethal_scene(meta,images,origin,tick,ranged,mirror):
    stage = Image.new('RGBA',(mob_ranged.WIDTH,mob_ranged.HEIGHT))
    x,y = mob_ranged.SOURCE
    target_x = mob_ranged.FAR_X if ranged else x+meta['binding']['near_distance']
    ImageDraw.Draw(stage).line((35,y,stage.width-35,y),fill='#526174')
    death_frame,sample = lethal_state(tick)
    if sample is None:
        # Living counter preparation is explicitly outside the Death timeline.
        pivot=contact_origin(images,origin)
        stage.alpha_composite(images[0],(x-pivot[0],y-pivot[1]))
    else:
        final_root=(stage.width-x if mirror else x,y)
        layer=death_layer(images,origin,sample,stage.size,final_root)
        # Cancel the scene's later facing mirror for this layer only: final death pixels
        # keep exactly their original orientation and change position only.
        stage.alpha_composite(ImageOps.mirror(layer) if mirror else layer)
    actors,attacks,effects,_,_ = actor_assets(meta['target_outfit'])
    fatal = COUNTER_PREP+2
    path = counter_path(meta) if ranged else []
    release = fatal-len(path)
    attack_start = release-4 if ranged else fatal-2
    step = tick-attack_start
    actor = actors[16 if ranged else 0]
    if 0<=step<len(attacks[16 if ranged else 0]):actor = attacks[16 if ranged else 0][step]
    stage.alpha_composite(actor,(target_x-120,y-170))
    if ranged and release<=tick<fatal:
        arrow = path[tick-release]
        stage.alpha_composite(build.image_for(arrow),(arrow['x'],arrow['y']))
    if mirror:stage = ImageOps.mirror(stage)
    out = Image.new('RGB',stage.size,build.BG)
    out.paste(stage,(0,0),stage)
    d = ImageDraw.Draw(out)
    d.text((15,15),('ĐÁNH XA' if ranged else 'ĐÁNH GẦN')+' / PHẢN ĐÒN CHÍ MẠNG (DEMO)',font=build.FONT,fill='white')
    phase = 'counter windup / projectile (ngoài Death)' if sample is None else sample['phase']
    detail = phase if sample is None else f'{phase} / pose 3 / y={sample["offset_y"]}'
    d.text((15,40),detail,font=build.FONT,fill='#b8c7d9')
    d.text((15,65),'Shared Death timeline / '+('trái' if mirror else 'phải'),font=build.FONT,fill='#b8c7d9')
    d.text((15,stage.height-65),'Fatal event một lần → bật 48px → nảy 18px → tiếp đất → pose 3',font=build.FONT,fill='#b8c7d9')
    d.text((15,stage.height-40),'Đoạn thêm để thẩm Death; không HP/damage/skill mới hoặc Unity gameplay',font=build.FONT,fill='#b8c7d9')
    return out


def combat_frames(meta,mob,images,origin):
    actors,_,effects,_,_ = actor_assets(meta['target_outfit'])
    pivot = contact_origin(images,origin)
    for mirror in (False,True):
        for tick in range(COMBAT_HALF):
            frame = Image.new('RGB',(2000,620),build.BG)
            ImageDraw.Draw(frame).text((15,12),'53-hl Nấm Yêu — remake / visual review / draft',font=build.FONT,fill='white')
            for col,ranged in enumerate((False,True)):
                if tick<mob_ranged.PERIOD:
                    scene = mob_ranged.scene('53-hl',mob,meta['binding'],images,pivot,
                                            actors,effects[50],tick,ranged,mirror)
                else:
                    scene = lethal_scene(meta,images,origin,tick-mob_ranged.PERIOD,ranged,mirror)
                frame.paste(scene,(col*1000,60))
            yield frame


def record(path):
    with Image.open(path) as im:
        duration = 0
        for i in range(im.n_frames):
            im.seek(i);im.load();duration += im.info.get('duration',0)
        return {'file':path.relative_to(HERE).as_posix(),'sha256':sha(path),
                'size':list(im.size),'frames':im.n_frames,'duration_ms':duration}


def comparison(meta,images,origin):
    """Only approved pose3 at different Y positions; no other poses in this montage."""
    ticks = (0,2,6,10,13,16,17,47)
    width,height = 250,220
    board = Image.new('RGB',(width*len(ticks),60+height),build.BG)
    d = ImageDraw.Draw(board)
    d.text((12,12),'Nấm 53 / chỉ một sprite pose 3 / cùng tỷ lệ, hướng và X / chỉ thay đổi Y',font=build.FONT,fill='white')
    for col,tick in enumerate(ticks):
        tile = Image.new('RGBA',(width,height));root=(width//2,160)
        ImageDraw.Draw(tile).line((6,root[1],width-6,root[1]),fill='#526174')
        s=death_timeline()[tick]
        tile.alpha_composite(death_layer(images,origin,s,tile.size,root))
        td=ImageDraw.Draw(tile)
        td.text((8,5),f'f{tick} / {tick*100}ms / pose 3',font=build.FONT,fill='white')
        td.text((8,27),f'X=0, Y={s["offset_y"]}',font=build.FONT,fill='#b8c7d9')
        td.text((8,190),s['phase'],font=build.FONT,fill='#b8c7d9')
        board.paste(tile,(col*width,60),tile)
    return board


def sync_metadata(meta):
    source = mob_study.load()['selection']['53']
    for key in mob_study.ACTIONS[:-1]:
        meta['mob']['actions'][key] = copy.deepcopy(source['actions'][key])
        meta['mob']['actions'][key]['basis'] = 'NSO motion / HL approved raster'
    meta['mob']['actions']['death'] = {
        'label':'Chết — chỉ pose 3 / nảy theo Y','mode':'shared-timeline','poses':[3],
        'basis':'NSO Y arcs + one approved death raster throughout',
        'note':'Every Death sample uses pose3; X/orientation fixed. Live counter preparation is outside Death.'}
    meta['binding']['muzzle'] = [meta['release_socket_px'][0]-meta['normalization']['contact_px'][0],
                                meta['release_socket_px'][1]-meta['normalization']['contact_px'][1]]
    meta['death_review'].pop('combat_hold_samples_per_facing',None)
    meta['death_review']['controller'] = 'tools/review.py:death_timeline'
    meta['death_review']['only_pose']=3
    meta['death_review']['only_translation']=True
    meta['death_review']['fixed_x']=True
    meta['death_review']['fixed_orientation']=True
    meta['death_timeline'] = death_timeline()
    meta['combat_timeline'] = {
        'normal_samples':40,'counter_prep_samples':DEATH_START,'shared_death_samples':DEATH_SAMPLES,
        'samples_per_facing':COMBAT_HALF,'sample_ms':SAMPLE_MS,'fatal_frame_per_facing':50,
        'death_start_per_facing':50,'counter_arrow_samples':len(counter_path(meta)),
        'mob_attacks_after_fatal':False,'counter_reference':'NSO player paint0 / paint16 + arrow1',
        'knockback_x':0,'note':'Death starts at the impact, only pose3, no corpse tint/impact overlay; no gameplay.'}
    meta['motion_reference'] = {
        'action_sampler':'mob_study.sample','combat_sampler':'mob_ranged.sample / scene',
        'death_curve':'Only Y from mob_study.death_offset(frame), frame3..16; X=0, pose3 for all48 samples',
        'exceptions':['Opaque contact root corrects old 3px source padding gap; muzzle moves with it',
                      'lean stays0 to preserve approved pixel shapes; source6-degree lean omitted',
                      'Death tail does not fall through ground/out of frame; one terminal pose3 hold',
                      'Lethal counter event appended; source normal combat contains no lethal event',
                      'Death has only approved pose3 from its first frame; X and orientation stay fixed'],
        'reference_files':{name:sha(ROOT/'art-source/references/nso'/name) for name in
                           ('mobs/study/53-actions.gif','mobs/study/53-combat.gif','mobs/study/53-frames.png',
                            'mobs/study/manifest.json','tools/mob_study.py','tools/mob_ranged.py')}}


def checksum():
    # Update only this mob's entries; leave the four other mobs and legacy scope alone.
    path = ROOT/'art/mods/SHA256SUMS'
    rows = dict((name,digest) for digest,name in (line.split('  ',1) for line in path.read_text().splitlines()))
    for relative in ('source/death.png','sprites/53_hl_3.png',*[f'study/{n}' for n in (*NAMES,COMPARE)]):
        name = 'art/mods/53/'+relative
        rows[name] = sha(ROOT/name)
    path.write_text(''.join(f'{digest}  {name}\n' for name,digest in sorted(rows.items())))


def render():
    meta = load()
    sync_metadata(meta)
    mob,images,origin = rig(meta)
    # The four-pose source sheet is unchanged in this animation-only revision.
    assert sheet(images,origin).tobytes()==Image.open(HERE/'study'/NAMES[0]).tobytes()
    mob_53_hl.save_gif(HERE/'study'/NAMES[1],(actions_frame(meta,mob,images,origin,t,mirror)
                        for mirror in (False,True) for t in range(48)))
    mob_53_hl.save_gif(HERE/'study'/NAMES[2],combat_frames(meta,mob,images,origin))
    comparison(meta,images,origin).save(HERE/'study'/COMPARE)
    meta['review_canvas'] = {'size':list(images[0].size),'origin':list(origin),'scale_of_poses0_2':1,
                            'death_view_only':True,'sprite_files_not_padded_or_resized':True}
    meta['outputs'] = {n:record(HERE/'study'/n) for n in (*NAMES,COMPARE)}
    (HERE/'manifest.json').write_text(json.dumps(meta,ensure_ascii=False,indent=2)+'\n')
    checksum()


def verify():
    meta = load()
    assert sha(HERE/'source/source.png')==meta['source']['sha256']
    for entry in meta['assets'].values():
        path = HERE/entry['file']
        assert sha(path)==entry['sha256'],path
        with Image.open(path) as im:
            assert list(im.size)==entry['size']
            im.verify()
    assert (HERE/'source/death.png').read_bytes()==(HERE/'sprites/53_hl_3.png').read_bytes()
    assert sha(HERE/'source/death.png')==meta['death_source']['sha256']
    with Image.open(HERE/'source/death.png') as source:
        assert source.mode=='RGBA' and source.getchannel('A').getextrema()==(0,255)
        source_colors = set(source.getdata())
    view,pos = death_view(meta)
    assert set(view.getdata())<=source_colors|{(0,0,0,0)},'Review introduced interpolated colors'
    mob,images,origin = rig(meta)
    # All review pixels including faint source-alpha noise stay inside the common canvas.
    box = images[3].getbbox()
    assert min(box[:2])>=3 and images[3].width-box[2]>=3 and images[3].height-box[3]>=3
    for i in range(3):
        with Image.open(HERE/f'sprites/53_hl_{i}.png') as old:
            old = old.convert('RGBA')
            x,y = origin[0]-old.width//2,origin[1]-old.height
            assert images[i].crop((x,y,x+old.width,y+old.height)).tobytes()==old.tobytes()
    for key in ('idle','move','attack-a','hit'):
        assert 3 not in mob['actions'][key]['poses']
    assert mob['actions']['death']['poses']==[3] and mob['actions']['death']['mode']=='shared-timeline'
    assert meta['death_timeline']==death_timeline()
    assert sheet(images,origin).tobytes()==Image.open(HERE/'study'/NAMES[0]).tobytes()
    probes = {
        NAMES[1]:{t*100:actions_frame(meta,mob,images,origin,t,False) for t in (2,6,13,17,47)},
        NAMES[2]:{},
    }
    # Check actual encoded death frames in both directions, not only file metadata.
    for n,frame in enumerate(combat_frames(meta,mob,images,origin)):
        if n in (12,20,50,56,63,67,97,148,154,161,165,195):probes[NAMES[2]][n*100]=frame
    for name,entry in meta['outputs'].items():
        assert record(HERE/entry['file'])==entry
        if name.endswith('.gif'):
            assert entry['duration_ms']==(9600 if 'actions' in name else COMBAT_HALF*2*100)
            with Image.open(HERE/entry['file']) as gif:
                assert gif.info['loop']==0
                palettes=set()
                palette = Image.new('P',(1,1));palette.putpalette(gif.getpalette())
                pending = dict(probes[name]);elapsed=0
                for n in range(gif.n_frames):
                    gif.seek(n);gif.load()
                    assert gif.info['duration']%100==0
                    if gif.getpalette():palettes.add(tuple(gif.getpalette()))
                    for time in list(pending):
                        if elapsed<=time<elapsed+gif.info['duration']:
                            expected = pending.pop(time).quantize(palette=palette,dither=Image.Dither.NONE).convert('RGB')
                            assert gif.convert('RGB').tobytes()==expected.tobytes(),('Death review mismatch',name,time)
                    elapsed+=gif.info['duration']
                assert len(palettes)<=1
                assert not pending
    timeline = death_timeline()
    assert len(timeline)==48 and timeline[-1]['pose']==3 and timeline[-1]['terminal']
    assert min(s['offset_y'] for s in timeline)==-48
    assert all(s['offset_y']<=0 for s in timeline)
    assert {s['offset_y'] for s in timeline} != {0}
    for s in timeline[2:17]:
        assert s['pose']==3 and s['offset_x']==0
        assert s['offset_y']==mob_study.death_offset(s['frame'])[1]
    assert all(s['pose']==3 and s['offset_x']==0 for s in timeline)
    for s in timeline[17:]:assert (s['pose'],s['offset_y'])==(3,0)
    for name,digest in meta['motion_reference']['reference_files'].items():
        assert sha(ROOT/'art-source/references/nso'/name)==digest
    for line in (ROOT/'art/mods/SHA256SUMS').read_text().splitlines():
        digest,name=line.split('  ',1)
        assert sha(ROOT/name)==digest,name
    print('PASS 53-hl: approved death PNG byte-identical; poses0/1/2 unchanged; four-pose sheet;')
    print('shared source pop48/rebound18/grounded pose3; normal combat + one lethal event; GIF/hash/timing checks.')


if __name__=='__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--verify',action='store_true')
    args = parser.parse_args()
    if not args.verify:render()
    verify()
