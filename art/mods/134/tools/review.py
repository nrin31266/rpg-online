"""Five-pose 134-hl review owner. Approved PNGs are never regenerated.

Reuse the NSO134 action sampler, legacy HL bobbing/combat and shared GIF writer.
Only Death is replaced: one approved pose4, exact source airborne X/Y, facing and exit/reset.
"""
import argparse
import copy
import hashlib
import json
from pathlib import Path
import sys

from PIL import Image, ImageDraw

sys.dont_write_bytecode = True
HERE = Path(__file__).resolve().parents[1]
ROOT = HERE.parents[2]
sys.path.insert(0,str(ROOT/'art-source/references/nso/tools'))
import build
import mob_study
import mob_ranged
import mob_53_hl
import mob_134_hl as legacy
shared = mob_53_hl.active_review("53")

NAMES = legacy.NAMES
COMPARE = '134-hl-death-compare.png'
APPROVED_SHA = 'c12cc3be2d22e65586cf46d9364d2388ac22355005383af658efe2f92bcc7821'
OLD_SHA = (
    'ff02636fcdf75ed4ea6684be258f4a9508db822a66a943d35433f3787d5d601e',
    '31a7e61ab83cc637ec533b046cb1248c48cb8336e922885816ae3e15144ca5f8',
    '7481eeea4f2f6d08844cbb810e7a911348a4be8a087f458ff8aa969a002c117f',
    '6ba3ad0ccb8a7fafa1a82342252fd51955cf429b7c2e7e65bcae8455e0203e26',
)
SAMPLE_MS, DEATH_SAMPLES, AIR_HEIGHT = 100, 48, 96


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def load():
    return json.loads((HERE/'manifest.json').read_text())


def rig(meta):
    draws = []
    for i in range(5):
        with Image.open(HERE/meta['assets'][f'134_hl_{i}']['file']) as image:
            draws.append([(image.convert('RGBA'),None)])
    return copy.deepcopy(meta['mob']), *mob_study.canvases(draws)


def death_timeline(mirrored=False):
    return shared.reference_timeline(4,airborne=True,mirrored=mirrored)


def death_pivot(images,origin):
    return origin


def death_placement(images,origin,sample,root):
    return root[0]-origin[0]+sample['offset_x'],root[1]-origin[1]+sample['offset_y']


def death_layer(images,origin,sample,size,root):
    assert sample['pose']==4
    return shared.reference_layer(images[4],origin,sample,size,root)


def death_cell(images,origin,tick,mirror=False):
    return shared.reference_cell(images,origin,tick,mirror,pose=4,airborne=True)


def actions_frame(meta,mob,images,origin,tick,mirror):
    proxy = copy.deepcopy(mob)
    proxy['actions']['death'].update(mode='loop',poses=[4])
    # Retain all five living cells, including the previously authored HL bob.
    frame = legacy.action_grid(meta,proxy,images,origin,tick,mirror)
    cell = death_cell(images,origin,tick,mirror)
    frame.paste(cell,(cell.width,2*cell.height))
    return frame


def sheet(mob,images,origin):
    old = legacy.sheet(mob,images[:4],origin)
    cell = mob_study.panel(images[4],'134-hl Huyền Nhãn Phong / pose 4 / Death',origin,
                          'Pillow pixel edit / approved / density 3')
    out = Image.new('RGB',(old.width+cell.width,old.height),build.BG)
    out.paste(old,(0,0));out.paste(cell,(old.width,0))
    return out


def combat_frames(meta,mob,images,origin):
    # The NSO134 combat template has no lethal event. No extra timeline or VFX.
    mob_study.load()  # Initialize g99 even when this builder starts in a fresh process.
    yield from legacy.combat_frames(meta,mob,images,origin)


def comparison(meta,images,origin):
    return shared.motion_montage(images,origin,pose=4,airborne=True)

def record(path):
    with Image.open(path) as im:
        duration=0;disposal=set()
        for i in range(im.n_frames):
            im.seek(i);im.load();duration+=im.info.get('duration',0)
            if path.suffix=='.gif':disposal.add(im.disposal_method)
        entry=dict(file=path.relative_to(HERE).as_posix(),sha256=sha(path),size=list(im.size),
                   frames=im.n_frames,duration_ms=duration)
        if path.suffix=='.gif':entry.update(loop=im.info['loop'],disposal=sorted(disposal))
        return entry


def checksum():
    ledger = ROOT/'art/mods/SHA256SUMS'
    rows={name:digest for digest,name in (r.split('  ',1) for r in ledger.read_text().splitlines())}
    for name in ('source/death.png','sprites/134_hl_4.png',*[f'study/{n}' for n in (*NAMES,COMPARE)]):
        relative='art/mods/134/'+name;rows[relative]=sha(ROOT/relative)
    ledger.write_text(''.join(f'{digest}  {name}\n' for name,digest in sorted(rows.items())))


def render():
    meta=load()
    # Source and selected PNGs are inputs, never builder outputs.
    assert sha(HERE/'source/death.png')==sha(HERE/'sprites/134_hl_4.png')==APPROVED_SHA
    for i,digest in enumerate(OLD_SHA):assert sha(HERE/f'sprites/134_hl_{i}.png')==digest
    shared.motion_metadata(meta,death_timeline(),airborne=True)
    meta['motion_reference']['death']='Direct mob_study.death_offset(tick,True,mirrored); existing airborne branch, full fall-out, loop24'
    meta['motion_reference']['exceptions']=['Only pose4 even in the two source Idle lead-in samples; no bob during Death']


    mob,images,origin=rig(meta)
    with Image.open(HERE/'study'/NAMES[0]) as old:assert sheet(mob,images,origin).tobytes()==old.tobytes()
    mob_53_hl.save_gif(HERE/'study'/NAMES[1],
        (actions_frame(meta,mob,images,origin,t,mirror) for mirror in (False,True) for t in range(48)))
    mob_53_hl.save_gif(HERE/'study'/NAMES[2],combat_frames(meta,mob,images,origin))
    comparison(meta,images,origin).save(HERE/'study'/COMPARE)
    meta['outputs']={name:record(HERE/'study'/name) for name in (*NAMES,COMPARE)}
    meta['review_canvas']=dict(size=list(images[0].size),origin=list(origin),all_pose_scale=1)
    (HERE/'manifest.json').write_text(json.dumps(meta,ensure_ascii=False,indent=2)+'\n')
    checksum()


def verify():
    meta=load()
    assert set(meta['outputs'])==set((*NAMES,COMPARE)), 'Incomplete review build'
    assert sha(HERE/'source/death.png')==sha(HERE/'sprites/134_hl_4.png')==APPROVED_SHA
    assert sha(HERE/'source/source.png')==meta['source']['sha256']
    for i,digest in enumerate(OLD_SHA):assert sha(HERE/f'sprites/134_hl_{i}.png')==digest
    for entry in meta['assets'].values():assert record(HERE/entry['file'])==entry
    with Image.open(HERE/'sprites/134_hl_4.png') as im:
        assert im.mode=='RGBA' and im.size==(144,130) and im.getbbox()==(18,90,119,127)
        assert set(im.getchannel('A').getdata())=={0,255}
        palette={tuple(bytes.fromhex(c)) for c in meta['palette_hex']}
        assert {c[:3] for c in im.getdata() if c[3]}<=palette
        assert all(c==(0,0,0,0) for c in im.getdata() if not c[3])
    mob,images,origin=rig(meta)
    assert meta['death_timeline']==death_timeline()
    shared.assert_reference_motion(death_timeline(),4,airborne=True)
    shared.assert_reference_motion(meta['death_timeline_mirrored'],4,airborne=True,mirrored=True)
    for name,digest in meta['death_motion']['reference_files'].items():assert sha(ROOT/name)==digest
    with Image.open(HERE/'study'/NAMES[0]) as im:assert im.tobytes()==sheet(mob,images,origin).tobytes()
    probes={NAMES[1]:{},NAMES[2]:{}}
    for mirror in (False,True):
        for t in (0,5,12,15,18,19,47):
            probes[NAMES[1]][(48*mirror+t)*100]=actions_frame(meta,mob,images,origin,t,mirror)
    for n,frame in enumerate(combat_frames(meta,mob,images,origin)):
        if n%40 in (0,8,12,16,20,28,39):probes[NAMES[2]][n*100]=frame
    for name,entry in meta['outputs'].items():
        path=HERE/entry['file'];assert record(path)==entry
        if path.suffix!='.gif':continue
        assert entry['duration_ms']==(9600 if name==NAMES[1] else 8000)
        assert entry['loop']==0 and entry['disposal']==[2] and entry['frames']>1
        with Image.open(path) as gif:
            palette=Image.new('P',(1,1));palette.putpalette(gif.getpalette())
            elapsed=0;pending=dict(probes[name]);palettes=set()
            for n in range(gif.n_frames):
                gif.seek(n);gif.load();duration=gif.info['duration']
                assert duration>0 and duration%100==0 and gif.disposal_method==2
                if gif.getpalette():palettes.add(tuple(gif.getpalette()))
                for time in list(pending):
                    if elapsed<=time<elapsed+duration:
                        expected=pending.pop(time).quantize(palette=palette,dither=Image.Dither.NONE).convert('RGB')
                        assert gif.convert('RGB').tobytes()==expected.tobytes(),(name,time)
                elapsed+=duration
            assert not pending and len(palettes)==1
    # Normal combat is deliberately byte-identical to the already approved cycle.
    assert sha(HERE/'study'/NAMES[2])==meta['combat_reference_sha256']
    for name,digest in meta['motion_reference']['reference_files'].items():assert sha(ROOT/name)==digest
    for row in (ROOT/'art/mods/SHA256SUMS').read_text().splitlines():
        digest,name=row.split('  ',1);assert sha(ROOT/name)==digest,name
    print('PASS 134-hl: five unchanged/approved RGBA poses; only pose4 in airborne Death;')
    print('exact source airborne X/Y, facing, full fall-out and loop24; normal combat unchanged8s; GIF/hash/ledger checks.')


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--verify',action='store_true');args=parser.parse_args()
    if not args.verify:render()
    verify()
