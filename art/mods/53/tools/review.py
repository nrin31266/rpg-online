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
COMPARE_GIF = 'death-motion-178-53-131-134.gif'
SAMPLE_MS = 100
DEATH_SAMPLES = 48
COUNTER_PREP = 8
DEATH_START = COUNTER_PREP + 2  # Counter impact; all earlier living frames are outside Death.
COMBAT_HALF = mob_ranged.PERIOD + DEATH_START + DEATH_SAMPLES


def reference_timeline(pose,airborne=False,mirrored=False):
    """Call the very sampler used by 178; never scale, clamp, shift time or hold."""
    result=[]
    landing=12 if airborne else 8
    for frame in range(DEATH_SAMPLES):
        cycle=frame%24;t=max(0,cycle-2)
        dx,dy=mob_study.death_offset(frame,airborne,mirrored)
        phase=('death-start' if t==0 else 'launch' if t<=(5 if airborne else 4) else
               'first-fall' if t<=landing else 'rebound' if t<=landing+3 else
               'rebound-fall' if t<=landing+6 else 'fall-out')
        result.append(dict(frame=frame,time_ms=frame*100,duration_ms=100,pose=pose,
                           offset_x=dx,offset_y=dy,mirrored=mirrored,phase=phase,
                           cycle_frame=cycle,cycle_reset=cycle==0,
                           ground_impact=cycle in (landing+2,landing+8),
                           fatal_event=frame==0))
    return result


def death_timeline(mirrored=False):
    return reference_timeline(3,mirrored=mirrored)


def reference_guide(stage,root,airborne=False,mirrored=False):
    # Identical line length, floor and direction to mob_study.action_grid / 178.
    a,b=(-160,36) if mirrored else (-36,160)
    floor=root[1]+(96 if airborne else 0)
    ImageDraw.Draw(stage).line((root[0]+a,floor,root[0]+b,floor),fill='#526174')


def reference_layer(image,origin,sample,size,root):
    # Facing mirror matches 178; no rotation, scaling, tint or raster substitution.
    if sample['mirrored']:image=ImageOps.mirror(image)
    layer=Image.new('RGBA',size)
    layer.alpha_composite(image,(root[0]-origin[0]+sample['offset_x'],
                                 root[1]-origin[1]+sample['offset_y']))
    return layer


@lru_cache(None)
def wolf_death_action():
    import mob_178_hl
    return copy.deepcopy(mob_178_hl.load()['mob']['actions']['death'])


def reference_cell(images,origin,tick,mirrored=False,pose=3,airborne=False):
    image=images[pose]
    size=(max(386,image.width),image.height+176)
    root=(size[0]//2,origin[1]+64)
    stage=Image.new('RGBA',size)
    reference_guide(stage,root,airborne,mirrored)
    sample=reference_timeline(pose,airborne,mirrored)[tick]
    stage.alpha_composite(reference_layer(image,origin,sample,size,root))
    action=wolf_death_action()
    return mob_study.panel(stage,action['label'],root,action['basis'],
                           f"pose {pose} / {'lật' if mirrored else 'gốc'}")


def motion_metadata(meta,timeline,airborne=False):
    for key in ('death_before_settle','death_motion_revision'):
        meta.pop(key,None)
    meta['death_timeline']=timeline
    meta['death_timeline_mirrored']=reference_timeline(timeline[0]['pose'],airborne,True)
    meta['death_motion']={
        'sampler':'mob_study.death_offset','reference':'178-hl actions / mob_study.action_grid',
        'airborne':airborne,'curve_scale':1,'time_shift':0,'cycle_samples':24,'sample_ms':100,
        'samples_per_facing':48,'reset_samples':[0,24],'hold_corpse':False,'clamp_y':False,
        'fixed_x':False,'facing_mirror':True,'ground_lines':1,
        'ending':'Continue X/Y off screen; reset next 24-sample preview cycle, not gameplay respawn.',
        'raster_exception':'178 displays Idle during cycle samples0/1; remakes keep only their approved Death raster, including those samples.',
        'reference_files':{str(p.relative_to(ROOT)):sha(p) for p in
            [ROOT/'art/mods/178/study/178-hl-actions.gif',ROOT/'art/mods/178/study/178-hl-combat.gif',
             ROOT/'art-source/work/mobs/178_hl/manifest.json',
             ROOT/'art-source/references/nso/tools/mob_178_hl.py',
             ROOT/'art-source/references/nso/tools/mob_study.py']}}
    if 'death_review' in meta:
        review=meta['death_review']
        for k in ('first_landing_sample','last_landing_sample','terminal_from_sample',
                  'review_start_lift_px','first_support_height_below_start_px','source_tick_offset'):
            review.pop(k,None)
        review.update(controller='mob_study.death_offset',fixed_x=False,fixed_orientation=False,
                      mirror_by_facing=True,only_translation=True)
        if airborne:review['initial_height_above_floor_px']=96
    meta['mob']['actions']['death']={**wolf_death_action(),'mode':'shared-timeline',
        'poses':[timeline[0]['pose']],'basis':'remake-reuse-proposal',
        'note':'178 motion/preview clock unchanged; only approved Death raster from sample0, including loop reset.'}


def motion_montage(images,origin,pose=3,airborne=False):
    ticks=(0,6,10,13,16,18,23,24)
    cells=[reference_cell(images,origin,t,pose=pose,airborne=airborne) for t in ticks]
    w,h=cells[0].size;board=Image.new('RGB',(w*4,h*2),build.BG)
    for i,(tick,cell) in enumerate(zip(ticks,cells)):
        ImageDraw.Draw(cell).text((12,h-25),f'pose {pose} / {tick*100}ms / source178 motion',font=build.FONT,fill='#b8c7d9')
        board.paste(cell,(i%4*w,i//4*h))
    return board


def assert_reference_motion(timeline,pose,airborne=False,mirrored=False):
    assert len(timeline)==48 and {s['pose'] for s in timeline}=={pose}
    for tick,s in enumerate(timeline):
        assert (s['offset_x'],s['offset_y'])==mob_study.death_offset(tick,airborne,mirrored)
        assert s['mirrored']==mirrored
        assert s['cycle_frame']==tick%24
        assert 'terminal' not in s
    assert [s['frame'] for s in timeline if s['cycle_reset']]==[0,24]
    assert [(s['offset_x'],s['offset_y']) for s in timeline[:24]]==[(s['offset_x'],s['offset_y']) for s in timeline[24:]]
    assert abs(timeline[23]['offset_x'])==189
    assert timeline[23]['offset_y']==(420 if airborne else 1764)


def contact_origin(images,origin):
    """Bind to opaque body support, not the 3px source padding or faint alpha noise."""
    bottom = images[0].getchannel('A').point(lambda a:255 if a>=128 else 0).getbbox()[3]
    return origin[0],bottom


def death_pivot(images,origin):
    return origin


def death_placement(images,origin,sample,root,direction=1):
    return root[0]-origin[0]+sample['offset_x'],root[1]-origin[1]+sample['offset_y']


def death_layer(images,origin,sample,size,root):
    assert sample['pose']==3
    return reference_layer(images[3],origin,sample,size,root)


def death_cell(images,origin,tick,mirror=False):
    return reference_cell(images,origin,tick,mirror)


def actions_frame(meta,mob,images,origin,tick,mirror):
    # First five cells use the source sampler exactly; Death reads only image3.
    proxy=copy.deepcopy(mob)
    proxy['actions']['death'].update(mode='loop',poses=[3])
    out=mob_study.action_grid(proxy,images,origin,tick,mirror)
    cell=death_cell(images,origin,tick,mirror)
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


def lethal_state(tick,mirrored=False):
    # tick is local to the inserted counter-demo, not the normal combat loop.
    death_frame = tick-DEATH_START
    sample = None if death_frame<0 else death_timeline(mirrored)[death_frame]
    return death_frame,sample


def lethal_scene(meta,images,origin,tick,ranged,mirror):
    stage = Image.new('RGBA',(mob_ranged.WIDTH,mob_ranged.HEIGHT))
    x,y = mob_ranged.SOURCE
    target_x = mob_ranged.FAR_X if ranged else x+meta['binding']['near_distance']
    ImageDraw.Draw(stage).line((35,y,stage.width-35,y),fill='#526174')
    death_frame,sample = lethal_state(tick,mirror)
    if sample is None:
        # Living counter preparation is explicitly outside the Death timeline.
        pivot=contact_origin(images,origin)
        stage.alpha_composite(images[0],(x-pivot[0],y-pivot[1]))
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
    if sample is not None:
        stage.alpha_composite(death_layer(images,origin,sample,stage.size,(stage.width-x if mirror else x,y)))
    out = Image.new('RGB',stage.size,build.BG)
    out.paste(stage,(0,0),stage)
    d = ImageDraw.Draw(out)
    d.text((15,15),('ĐÁNH XA' if ranged else 'ĐÁNH GẦN')+' / PHẢN ĐÒN CHÍ MẠNG (DEMO)',font=build.FONT,fill='white')
    phase = 'counter windup / projectile (ngoài Death)' if sample is None else sample['phase']
    detail = phase if sample is None else f'{phase} / pose 3 / y={sample["offset_y"]}'
    d.text((15,40),detail,font=build.FONT,fill='#b8c7d9')
    d.text((15,65),'Shared Death timeline / '+('trái' if mirror else 'phải'),font=build.FONT,fill='#b8c7d9')
    d.text((15,stage.height-65),'Fatal → source178 bật / nảy / văng / rơi khỏi khung',font=build.FONT,fill='#b8c7d9')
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
    return motion_montage(images,origin)

def sync_metadata(meta):
    source = mob_study.load()['selection']['53']
    for key in mob_study.ACTIONS[:-1]:
        meta['mob']['actions'][key] = copy.deepcopy(source['actions'][key])
        meta['mob']['actions'][key]['basis'] = 'NSO motion / HL approved raster'
    meta['mob']['actions']['death'] = {
        'label':'Chết — chỉ pose 3 / nảy theo Y','mode':'shared-timeline','poses':[3],
        'basis':'NSO Y arcs + one approved death raster throughout',
        'note':'Only pose3; use178 X/Y, facing and preview reset. Counter preparation is outside Death.'}
    meta['binding']['muzzle'] = [meta['release_socket_px'][0]-meta['normalization']['contact_px'][0],
                                meta['release_socket_px'][1]-meta['normalization']['contact_px'][1]]
    meta['death_review'].pop('combat_hold_samples_per_facing',None)
    meta['death_review']['controller'] = 'tools/review.py:death_timeline'
    meta['death_review']['only_pose']=3
    meta['death_review']['only_translation']=True
    motion_metadata(meta,death_timeline())
    meta['combat_timeline'] = {
        'normal_samples':40,'counter_prep_samples':DEATH_START,'shared_death_samples':DEATH_SAMPLES,
        'samples_per_facing':COMBAT_HALF,'sample_ms':SAMPLE_MS,'fatal_frame_per_facing':50,
        'death_start_per_facing':50,'counter_arrow_samples':len(counter_path(meta)),
        'mob_attacks_after_fatal':False,'counter_reference':'NSO player paint0 / paint16 + arrow1',
        'death_motion':'mob_study.death_offset / facing-aware / loop24 / no hold','note':'Death starts at the impact, only pose3, no corpse tint/impact overlay; no gameplay.'}
    meta['motion_reference'] = {
        'action_sampler':'mob_study.sample','combat_sampler':'mob_ranged.sample / scene',
        'death_curve':'Direct mob_study.death_offset(tick,False,mirrored), as178; no clamp/time shift',
        'exceptions':['Opaque contact root corrects old 3px source padding gap; muzzle moves with it',
                      'lean stays0 to preserve approved pixel shapes; source6-degree lean omitted',
                      'Death exits screen and resets every24 samples as178; no corpse hold',
                      'Lethal counter event appended; source normal combat contains no lethal event',
                      'Death has only approved pose3 from sample0; mirror raster and trajectory with facing as178'],
        'reference_files':{name:sha(ROOT/'art-source/references/nso'/name) for name in
                           ('mobs/study/53-actions.gif','mobs/study/53-combat.gif','mobs/study/53-frames.png',
                            'mobs/study/manifest.json','tools/mob_study.py','tools/mob_ranged.py')}}


def checksum():
    # Update only this mob's entries; leave the four other mobs and legacy scope alone.
    path = ROOT/'art/mods/SHA256SUMS'
    rows = dict((name,digest) for digest,name in (line.split('  ',1) for line in path.read_text().splitlines()))
    for relative in ('source/death.png','sprites/53_hl_3.png',*[f'study/{n}' for n in (*NAMES,COMPARE,COMPARE_GIF)]):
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
    import importlib.util
    spec=importlib.util.spec_from_file_location('death_compare_builder',HERE/'tools/death_compare.py')
    compare=importlib.util.module_from_spec(spec);spec.loader.exec_module(compare)
    meta['outputs'][COMPARE_GIF]=compare.render()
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
            assert entry['duration_ms']==(9600 if name in (NAMES[1],COMPARE_GIF) else COMBAT_HALF*2*100)
            with Image.open(HERE/entry['file']) as gif:
                assert gif.info['loop']==0
                palettes=set()
                palette = Image.new('P',(1,1));palette.putpalette(gif.getpalette())
                pending = dict(probes.get(name,{}));elapsed=0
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
    assert len(timeline)==48 and timeline[-1]['pose']==3
    assert_reference_motion(timeline,3)
    assert_reference_motion(meta['death_timeline_mirrored'],3,mirrored=True)
    for name,digest in meta['death_motion']['reference_files'].items():assert sha(ROOT/name)==digest

    for name,digest in meta['motion_reference']['reference_files'].items():
        assert sha(ROOT/'art-source/references/nso'/name)==digest
    for line in (ROOT/'art/mods/SHA256SUMS').read_text().splitlines():
        digest,name=line.split('  ',1)
        assert sha(ROOT/name)==digest,name
    print('PASS 53-hl: approved death PNG byte-identical; poses0/1/2 unchanged; four-pose sheet;')
    print('exact178 X/Y, facing, fall-out and loop24; only pose3; normal combat + one lethal event; GIF/hash/timing checks.')


if __name__=='__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--verify',action='store_true')
    args = parser.parse_args()
    if not args.verify:render()
    verify()
