"""Preserve living artwork; normalize the approved reaction and rebuild three reviews."""
import copy
import hashlib
import importlib
import importlib.util
from functools import lru_cache
import json
import os
from pathlib import Path

from PIL import Image

ROOT=Path(__file__).resolve().parents[4]
CONFIG={'53':(3,69),'131':(3,84),'134':(4,98),'178':(5,78)}


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def write_json(path,value):
    path.write_text(json.dumps(value,ensure_ascii=False,indent=2)+'\n')


def record(path,base):
    with Image.open(path) as image:
        duration=0
        for n in range(image.n_frames):
            image.seek(n);image.load();duration+=image.info.get('duration',0)
        return dict(file=path.relative_to(base).as_posix(),sha256=sha(path),
                    size=list(image.size),frames=image.n_frames,duration_ms=duration)


def legacy_metadata(meta):
    local=copy.deepcopy(meta);mid=meta['id'].split('-')[0]
    for entry in (local['source'],*local['assets'].values(),*local['outputs'].values()):
        entry['file']=os.path.relpath(ROOT/'art/mods'/mid/entry['file'],ROOT/'art-source/references/nso')
    return local


@lru_cache(None)
def hit_builder():
    path=ROOT/'art-source/mobs/hit-reactions/build.py'
    spec=importlib.util.spec_from_file_location('hl_selected_hit',path)
    module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)
    return module


def extract(meta):
    mid=meta['id'].split('-')[0]
    images,records=importlib.import_module(f'mob_{mid}_hl').extract(legacy_metadata(meta))
    if 'hit_override' in meta:
        override=meta['hit_override'];builder=hit_builder()
        assert override['pose']==len(images)-1
        assert sha(ROOT/override['source'])==override['sha256']==builder.SOURCE_SHA
        images[-1],normal=builder.normalize(mid,images)
        assert normal==override['normalization'],'Reaction normalization changed'
    return images,records


def rig(meta):
    mid=meta['id'].split('-')[0]
    return importlib.import_module(f'mob_{mid}_hl').rig(legacy_metadata(meta))


def sheet(meta,images,origin,study,build):
    cells=[study.panel(im,f"{meta['id']} {meta['mob']['name']} / pose {i}"+(' / Hit + Die' if i==len(images)-1 else ''),
                       origin,'Pose nền giữ nguyên / Hit-Die đã duyệt / pixel 3') for i,im in enumerate(images)]
    w,h=cells[0].size;board=Image.new('RGB',(w*len(cells),h),build.BG)
    for i,cell in enumerate(cells):board.paste(cell,(i*w,0))
    return board


def checksum():
    files=[ROOT/'art/mods/preview.png']
    for mid in CONFIG:
        files.extend(p for p in (ROOT/'art/mods'/mid).rglob('*') if p.suffix in ('.png','.gif'))
    rows={p.relative_to(ROOT).as_posix():sha(p) for p in files if p.exists()}
    (ROOT/'art/mods/SHA256SUMS').write_text(''.join(f'{digest}  {name}\n' for name,digest in sorted(rows.items())))


def assert_original(meta):
    mid=meta['id'].split('-')[0];folder=ROOT/'art/mods'/mid
    original=json.loads((ROOT/f'art-source/work/mobs/{mid}_hl/manifest.json').read_text())
    for current,reference in [(meta['source'],original['source']),
                              *[(entry,original['assets'][key]) for key,entry in meta['assets'].items()
                                 if key!=f"{mid}_hl_{meta.get('hit_override',{}).get('pose',-1)}"]]:
        path=folder/current['file']
        assert sha(path)==current['sha256']==reference['sha256'],('Original artwork changed',path)


def render(owner):
    meta=owner.load();mid=meta['id'].split('-')[0]
    assert_original(meta)
    # The base extractor still validates all living poses; only the selected reaction is replaced.
    expected,meta['extraction']=extract(meta)
    for i,image in enumerate(expected):
        path=owner.HERE/f'sprites/{mid}_hl_{i}.png'
        if i==meta.get('hit_override',{}).get('pose'):
            image.save(path);meta['assets'][f'{mid}_hl_{i}']=record(path,owner.HERE)
        else:
            assert Image.open(path).convert('RGBA').tobytes()==image.tobytes()
    mob,images,origin=owner.rig(meta)
    meta['review_canvas']=dict(size=list(images[0].size),origin=list(origin))
    owner.sheet(images,origin).save(owner.HERE/'study'/owner.NAMES[0])
    owner.mob_53_hl.save_gif(owner.HERE/'study'/owner.NAMES[1],
        (owner.actions_frame(meta,mob,images,origin,t,m) for m in (False,True) for t in range(48)))
    owner.mob_53_hl.save_gif(owner.HERE/'study'/owner.NAMES[2],owner.combat_frames(meta,mob,images,origin))
    meta['outputs']={name:record(owner.HERE/'study'/name,owner.HERE) for name in owner.NAMES}
    meta['death_timeline']=owner.death_timeline()
    meta['death_timeline_mirrored']=owner.death_timeline(True)
    meta['combat_timeline']=dict(samples_per_facing=98 if mid in ('53','131') else 40,sample_ms=100)
    write_json(owner.HERE/'manifest.json',meta);checksum()


def check_gif(path,frames,expected_ms):
    with Image.open(path) as gif:
        palette=Image.new('P',(1,1));palette.putpalette(gif.getpalette())
        elapsed=0;decoded=iter(frames)
        for i in range(gif.n_frames):
            gif.seek(i);gif.load();duration=gif.info['duration']
            assert duration>0 and duration%100==0 and gif.disposal_method==2
            for _ in range(duration//100):
                expected=next(decoded).quantize(palette=palette,dither=Image.Dither.NONE).convert('RGB')
                assert gif.convert('RGB').tobytes()==expected.tobytes(),(path.name,elapsed)
            elapsed+=duration
        assert next(decoded,None) is None
        assert elapsed==expected_ms and gif.info['loop']==0


def verify(owner):
    meta=owner.load();mid=meta['id'].split('-')[0];n,height=CONFIG[mid]
    assert_original(meta)
    expected,records=extract(meta)
    assert records==meta['extraction'] and len(meta['assets'])==n
    assert {p.name for p in (owner.HERE/'sprites').glob('*.png')}=={f'{mid}_hl_{i}.png' for i in range(n)}
    assert not (owner.HERE/'source/death.png').exists()
    assert {p.name for p in (owner.HERE/'study').iterdir()}==set(owner.NAMES)
    assert set(meta['outputs'])==set(owner.NAMES)
    for i,image in enumerate(expected):
        assert Image.open(owner.HERE/f'sprites/{mid}_hl_{i}.png').convert('RGBA').tobytes()==image.tobytes()
    assert expected[0].getbbox()[3]-expected[0].getbbox()[1]==height
    for entry in meta['outputs'].values():assert record(owner.HERE/entry['file'],owner.HERE)==entry
    mob,images,origin=owner.rig(meta)
    assert mob['actions']['hit']['reaction_pose']==mob['actions']['death']['poses'][0]==n-1
    for mirror in (False,True):
        timeline=owner.death_timeline(mirror)
        assert timeline==meta['death_timeline_mirrored' if mirror else 'death_timeline']
        for t,s in enumerate(timeline):
            assert (s['offset_x'],s['offset_y'])==owner.mob_study.death_offset(t,mid=='134',mirror)
            assert s['pose']==owner.mob_study.sample(mob['actions']['death'],t,mob['actions']['idle']['poses'])[0]
    assert owner.sheet(images,origin).tobytes()==Image.open(owner.HERE/'study'/owner.NAMES[0]).tobytes()
    check_gif(owner.HERE/'study'/owner.NAMES[1],
        (owner.actions_frame(meta,mob,images,origin,t,m) for m in (False,True) for t in range(48)),9600)
    check_gif(owner.HERE/'study'/owner.NAMES[2],owner.combat_frames(meta,mob,images,origin),19600 if mid in ('53','131') else 8000)
    print(f'PASS {mid}: living PNGs unchanged; approved pixel3 Hit/Die; exactly3 reviews; all decoded GIF samples')
