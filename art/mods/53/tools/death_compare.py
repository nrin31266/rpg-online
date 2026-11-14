"""Read-only 178 reference and three approved remakes, synchronized in one GIF.

No sprite/source, NSO file, 178 output or gameplay file is written.
"""
import argparse
import importlib.util
import json
from pathlib import Path
import subprocess
import sys

from PIL import Image, ImageDraw

sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parents[1]
ROOT=HERE.parents[2]
NAME='death-motion-178-53-131-134.gif'
GROUND=230
SIZE=(386,330)


def module(mid):
    spec=importlib.util.spec_from_file_location('death_compare_'+mid,ROOT/f'art/mods/{mid}/tools/review.py')
    result=importlib.util.module_from_spec(spec);spec.loader.exec_module(result)
    return result


def rigs():
    shared=module('53')
    import mob_178_hl
    wm=mob_178_hl.load();wolf,images,origin=mob_178_hl.rig(wm)
    result=[('178',wolf,images,origin,4)]
    for mid in ('53','131','134'):
        r=shared if mid=='53' else module(mid)
        mob,images,origin=r.rig(r.load())
        result.append((mid,mob,images,origin,4 if mid=='134' else 3))
    return shared,result


def frame(shared,entries,tick,mirrored):
    board=Image.new('RGB',(820,860),shared.build.BG)
    for i,(mid,mob,images,origin,death_pose) in enumerate(entries):
        airborne=mob.get('type')==4
        root=(SIZE[0]//2,GROUND-(96 if airborne else 0))
        dx,dy=shared.mob_study.death_offset(tick,airborne,mirrored)
        # Preserve the actual 178 raster selection, including its two Idle lead-ins.
        pose=shared.mob_study.sample(mob['actions']['death'],tick,mob['actions']['idle']['poses'])[0] if mid=='178' else death_pose
        image=images[pose]
        if mirrored:image=shared.ImageOps.mirror(image)
        stage=Image.new('RGBA',SIZE)
        shared.reference_guide(stage,root,airborne,mirrored)
        stage.alpha_composite(image,(root[0]-origin[0]+dx,root[1]-origin[1]+dy))
        cell=shared.mob_study.panel(stage,f'{mid} — '+('mẫu chuẩn' if mid=='178' else 'sau sửa'),
                                    (root[0],GROUND), 'Cùng mốc đất / 1× / cùng clock',
                                    f'{tick*100}ms / pose {pose} / '+('lật' if mirrored else 'gốc'))
        board.paste(cell,(i%2*410,i//2*430))
    return board


def render():
    shared,entries=rigs()
    shared.mob_53_hl.save_gif(HERE/'study'/NAME,
        (frame(shared,entries,t,mirrored) for mirrored in (False,True) for t in range(48)))
    return shared.record(HERE/'study'/NAME)


def verify():
    shared,entries=rigs();path=HERE/'study'/NAME
    with Image.open(path) as gif:
        palette=Image.new('P',(1,1));palette.putpalette(gif.getpalette())
        elapsed=tested=0
        for n in range(gif.n_frames):
            gif.seek(n);gif.load();duration=gif.info['duration']
            assert duration%100==0 and gif.disposal_method==2
            for time in range(elapsed,elapsed+duration,100):
                expected=frame(shared,entries,time//100%48,time>=4800).quantize(palette=palette,dither=Image.Dither.NONE).convert('RGB')
                assert expected.tobytes()==gif.convert('RGB').tobytes(),time
                tested+=1
            elapsed+=duration
        assert gif.info['loop']==0 and elapsed==9600 and tested==96
    print('PASS four-mob Death GIF: all96 samples, one common ground230, source178 clock/facing/exit/reset.')


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--verify',action='store_true')
    parser.add_argument('--build-all',action='store_true')
    args=parser.parse_args()
    if args.build_all:
        for mid in ('53','131','134'):
            subprocess.run([sys.executable,str(ROOT/f'art/mods/{mid}/tools/review.py')],check=True)
    elif not args.verify:
        shared=module('53');meta=shared.load();meta['outputs'][NAME]=render()
        (HERE/'manifest.json').write_text(json.dumps(meta,ensure_ascii=False,indent=2)+'\n')
        shared.checksum()
    verify()
