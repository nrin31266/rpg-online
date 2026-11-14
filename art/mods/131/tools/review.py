"""Three-pose Trúc Giáp Thú owner; preserve NSO131 clock and existing combat scenes."""
import argparse
from functools import lru_cache
import importlib.util
import json
from types import SimpleNamespace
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
pipeline=shared.pipeline
mob_53_hl=shared.mob_53_hl
contact_origin, death_pivot = shared.contact_origin, shared.death_pivot
death_layer, death_placement = shared.death_layer, shared.death_placement

NAMES = ('131-hl-frames.png', '131-hl-actions.gif', '131-hl-combat.gif')
SAMPLE_MS, DEATH_SAMPLES, DEATH_START = 100, 48, 10
COMBAT_HALF = mob_ranged.PERIOD + DEATH_START + DEATH_SAMPLES
COUNTER_AIM = (90,60)


@lru_cache(None)
def actor_assets(outfit):
    assets = shared.actor_assets(outfit)
    # build.load inside the actor helper resets supplemental mob/ranged entries.
    mob_study.load()
    return assets


def load():
    return json.loads((HERE/'manifest.json').read_text())


def rig(meta):
    return pipeline.rig(meta)


def death_timeline(mirrored=False):
    return shared.reference_timeline(2,mirrored=mirrored)


def sheet(images,origin):
    return pipeline.sheet(load(),images,origin,mob_study,build)


def death_cell(images,origin,tick,mirror=False):
    return shared.reference_cell(images,origin,tick,mirror,pose=2)


def actions_frame(meta,mob,images,origin,tick,mirror):
    return mob_study.action_grid(mob,images,origin,tick,mirror)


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


def lethal_state(tick,mirrored=False):
    index = tick-DEATH_START
    return index, None if index<0 else death_timeline(mirrored)[index]


def lethal_scene(meta,images,origin,tick,ranged,mirror):
    stage = Image.new('RGBA',(mob_ranged.WIDTH,mob_ranged.HEIGHT))
    x,y = mob_ranged.SOURCE
    target_x = mob_ranged.FAR_X if ranged else x+meta['binding']['near_distance']
    ImageDraw.Draw(stage).line((35,y,stage.width-35,y),fill='#526174')
    _,sample = lethal_state(tick,mirror)
    if sample is None:
        pivot = contact_origin(images,origin)
        stage.alpha_composite(images[0],(x-pivot[0],y-pivot[1]))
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
    if sample is not None:
        stage.alpha_composite(death_layer(images,origin,sample,stage.size,(stage.width-x if mirror else x,y)))
    out = Image.new('RGB',stage.size,build.BG);out.paste(stage,(0,0),stage)
    d = ImageDraw.Draw(out)
    d.text((15,15),('ĐÁNH XA' if ranged else 'ĐÁNH GẦN')+' / PHẢN ĐÒN CHÍ MẠNG (DEMO)',font=build.FONT,fill='white')
    detail = 'counter windup / projectile (ngoài Death)' if sample is None else f'{sample["phase"]} / shared Hit-Die / y={sample["offset_y"]}'
    d.text((15,40),detail,font=build.FONT,fill='#b8c7d9')
    d.text((15,65),'Shared Death timeline / '+('trái' if mirror else 'phải'),font=build.FONT,fill='#b8c7d9')
    d.text((15,stage.height-65),'Fatal → NSO131 bật / nảy / văng / rơi khỏi khung',font=build.FONT,fill='#b8c7d9')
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
