"""Three-pose Nấm Yêu sheet; original colors and exact NSO53 action sampler."""
import argparse
from functools import lru_cache
import json
import importlib.util
from types import SimpleNamespace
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
spec=importlib.util.spec_from_file_location("hl_shared_sheet",HERE/"tools/shared_sheet.py")
pipeline=importlib.util.module_from_spec(spec);spec.loader.exec_module(pipeline)
sha=pipeline.sha

NAMES = ('53-hl-frames.png','53-hl-actions.gif','53-hl-combat.gif')
SAMPLE_MS = 100
DEATH_SAMPLES = 48
COUNTER_PREP = 8
DEATH_START = COUNTER_PREP + 2  # Counter impact; all earlier living frames are outside Death.
COMBAT_HALF = mob_ranged.PERIOD + DEATH_START + DEATH_SAMPLES


def reference_timeline(pose,airborne=False,mirrored=False):
    result=[]
    for frame in range(DEATH_SAMPLES):
        cycle=frame%24;t=max(0,cycle-2)
        dx,dy=mob_study.death_offset(frame,airborne,mirrored)
        landing=12 if airborne else 8
        phase=('death-start' if t==0 else 'launch' if t<=4 else 'first-fall' if t<=landing
               else 'rebound' if t<=landing+3 else 'rebound-fall' if t<=landing+6 else 'fall-out')
        result.append(dict(frame=frame,time_ms=frame*100,duration_ms=100,pose=mob_study.sample({'mode':'ballistic','poses':[pose]},frame,[1,1,0,0] if airborne else [0])[0],
            offset_x=dx,offset_y=dy,mirrored=mirrored,phase=phase,cycle_frame=cycle,
            cycle_reset=cycle==0,ground_impact=cycle in (landing+2,landing+8),fatal_event=frame==0))
    return result


def death_timeline(mirrored=False):
    return reference_timeline(2,mirrored=mirrored)


def reference_guide(stage,root,airborne=False,mirrored=False):
    # Same floor and facing guide as the source action_grid.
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


def reference_cell(images,origin,tick,mirrored=False,pose=2,airborne=False):
    sample=reference_timeline(pose,airborne,mirrored)[tick]
    image=images[sample['pose']]
    size=(max(386,image.width),image.height+176)
    root=(size[0]//2,origin[1]+64)
    stage=Image.new('RGBA',size)
    reference_guide(stage,root,airborne,mirrored)
    stage.alpha_composite(reference_layer(image,origin,sample,size,root))
    return mob_study.panel(stage,'Chết — bật / nảy / văng',root,'NSO motion / shared Hit + Die',
        f"pose {sample['pose']} / {'lật' if mirrored else 'gốc'}")


def contact_origin(images,origin):
    """Bind to opaque body support, not the 3px source padding or faint alpha noise."""
    bottom = images[0].getchannel('A').point(lambda a:255 if a>=128 else 0).getbbox()[3]
    return origin[0],bottom


def death_pivot(images,origin):
    return origin


def death_placement(images,origin,sample,root,direction=1):
    return root[0]-origin[0]+sample['offset_x'],root[1]-origin[1]+sample['offset_y']


def death_layer(images,origin,sample,size,root):
    return reference_layer(images[sample['pose']],origin,sample,size,root)


def death_cell(images,origin,tick,mirror=False):
    return reference_cell(images,origin,tick,mirror,pose=2)


def actions_frame(meta,mob,images,origin,tick,mirror):
    return mob_study.action_grid(mob,images,origin,tick,mirror)


def load():
    return json.loads((HERE/'manifest.json').read_text())


def rig(meta):
    return pipeline.rig(meta)


def sheet(images,origin):
    return pipeline.sheet(load(),images,origin,mob_study,build)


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
    detail = phase if sample is None else f'{phase} / shared Hit-Die / y={sample["offset_y"]}'
    d.text((15,40),detail,font=build.FONT,fill='#b8c7d9')
    d.text((15,65),'Shared Death timeline / '+('trái' if mirror else 'phải'),font=build.FONT,fill='#b8c7d9')
    d.text((15,stage.height-65),'Fatal → NSO53 bật / nảy / văng / rơi khỏi khung',font=build.FONT,fill='#b8c7d9')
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
    return pipeline.record(path,HERE)


def checksum():
    pipeline.checksum()


def render():
    pipeline.render(SimpleNamespace(**globals()))


def verify():
    pipeline.verify(SimpleNamespace(**globals()))


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--verify',action='store_true');args=parser.parse_args()
    if not args.verify:render()
    verify()
