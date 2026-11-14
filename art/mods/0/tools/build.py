"""Pillow-only Bù Nhìn review builder. Writes exclusively inside art/mods/0.

NSO helpers are imported read-only for player/effect composition, never their builders.
No generation, gameplay, sprite rotation, palette recoloring or NSO registry writes.
"""
import argparse
from collections import deque
from functools import lru_cache
import hashlib
import importlib.util
import json
from pathlib import Path
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageOps

HERE = Path(__file__).resolve().parents[1]
ROOT = HERE.parents[2]
NSO = ROOT / 'art-source/references/nso'
SOURCE_SHA = '80218e6d667d7d98a1c9fc2c8b3ec05b86ed9268e65ae1d56cc41b89db2bf815'
CANVAS = (200, 132)
GROUND = (100, 128)
SCALE = 0.18
# Authored whitespace divisions, including every detached piece of straw.
CELLS = ((0, 0, 600, 683), (600, 0, 1250, 683), (1250, 0, 2048, 683))
BASES = ((278, 655), (896, 646), (1413, 628))
OFFSETS = ((0, 0), (0, 0), (-24, -5))
STATES = ('Idle', 'Hit', 'Break')
BG = '#202633'
TEXT = '#b8c7d9'
DT = 100
HALF = 48
FILES = ('sprites/0_hl_0.png', 'sprites/0_hl_1.png', 'sprites/0_hl_2.png',
         'study/0-hl-frames.png', 'study/0-hl-actions.gif', 'study/0-hl-combat.gif')


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


@lru_cache(None)
def reference():
    """Load the existing renderer under an alias to avoid this file's build.py name."""
    spec = importlib.util.spec_from_file_location('hl0_nso_reference', NSO / 'tools/build.py')
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def components(mask):
    w, h = mask.size
    data = mask.tobytes()
    remaining = {i for i, value in enumerate(data) if value}
    groups = []
    while remaining:
        seed = min(remaining)
        remaining.remove(seed)
        q, group = deque([seed]), []
        while q:
            i = q.popleft()
            group.append(i)
            x, y = i % w, i // w
            for j in ((i-1 if x else -1), (i+1 if x+1<w else -1),
                      (i-w if y else -1), (i+w if y+1<h else -1)):
                if j in remaining:
                    remaining.remove(j)
                    q.append(j)
        groups.append(group)
    return sorted(groups, key=lambda g: (-len(g), min(g)))


def box_for(group, width):
    xs, ys = [i % width for i in group], [i // width for i in group]
    return [min(xs), min(ys), max(xs)+1, max(ys)+1]


def remove_white(image, noise_limit=8):
    """Edge-connected near-white only; enclosed whites stay with the subject.

    Tiny <=8 px disconnected source speckles are recorded, not confused with straw
    (the smallest real straw island is >200 source pixels). Keep every larger island.
    Estimate the white matte only in the two-pixel exterior edge band. Threshold alpha
    at 0.5 and un-composite its white contribution; no blur or interior color changes.
    """
    image = image.convert('RGB')
    w, h = image.size
    rgb = list(image.getdata())
    bg = bytearray(w*h)
    q = deque()

    def push(i):
        if not bg[i] and min(rgb[i]) >= 240:
            bg[i] = 255
            q.append(i)

    for x in range(w):
        push(x)
        push((h-1)*w+x)
    for y in range(h):
        push(y*w)
        push(y*w+w-1)
    while q:
        i = q.popleft()
        x, y = i % w, i // w
        if x: push(i-1)
        if x+1<w: push(i+1)
        if y: push(i-w)
        if y+1<h: push(i+w)
    initial = Image.frombytes('L', (w,h), bytes(255-v for v in bg))
    groups = components(initial)
    keep = [g for g in groups if len(g)>noise_limit]
    alpha = bytearray(w*h)
    for group in keep:
        for i in group: alpha[i] = 255
    # MaxFilter is used only to find an edge band, never to blur artwork or erode it.
    exterior = Image.frombytes('L', (w,h), bytes(255-v for v in alpha))
    band = exterior.filter(ImageFilter.MaxFilter(5)).tobytes()
    rgba = [(r,g,b,alpha[i]) if alpha[i] else (0,0,0,0) for i,(r,g,b) in enumerate(rgb)]
    unmatted = removed = 0
    for i, value in enumerate(alpha):
        if not value or not band[i]: continue
        x, y = i % w, i // w
        near = [rgb[ny*w+nx] for ny in range(max(0,y-3),min(h,y+4))
                for nx in range(max(0,x-3),min(w,x+4)) if alpha[ny*w+nx]]
        foreground = min(near, key=lambda c: sum(c))
        color = rgb[i]
        if min(color) <= min(foreground)+24: continue
        direction = [255-c for c in foreground]
        denominator = sum(v*v for v in direction)
        if not denominator: continue
        a = sum((255-c)*v for c,v in zip(color,direction))/denominator
        residual = max(abs((255-c)-a*v) for c,v in zip(color,direction))
        if 0 < a < 0.98 and residual < 22:
            if a < 0.5:
                rgba[i] = (0,0,0,0)
                removed += 1
            else:
                rgba[i] = (*[max(0,min(255,round((c-255*(1-a))/a))) for c in color],255)
                unmatted += 1
    result = Image.new('RGBA', image.size)
    result.putdata(rgba)
    return result, {
        'foreground_components': [{'area':len(g),'bbox':box_for(g,w)} for g in keep],
        'discarded_noise_components':len(groups)-len(keep),
        'discarded_noise_pixels':sum(len(g) for g in groups if len(g)<=noise_limit),
        'edge_unmatted_pixels':unmatted, 'edge_removed_pixels':removed,
    }, keep


def transform(image, index, binary=False):
    left = CELLS[index][0]
    bx, by = BASES[index]
    dx, dy = OFFSETS[index]
    return image.transform(CANVAS, Image.Transform.AFFINE,
                           (1/SCALE,0,bx-left-(GROUND[0]+dx)/SCALE,
                            0,1/SCALE,by-(GROUND[1]+dy)/SCALE),
                           resample=Image.Resampling.NEAREST,
                           fillcolor=0 if binary else (0,0,0,0))


def extract():
    path = HERE/'source/source.png'
    assert digest(path) == SOURCE_SHA, 'Approved source changed'
    with Image.open(path) as png:
        assert png.size == (2048,683) and png.mode == 'RGB'
        source = png.copy()
    sprites, records = [], []
    for i, cell in enumerate(CELLS):
        clean, info, groups = remove_white(source.crop(cell))
        sprite = transform(clean,i)
        # Every real island must survive common-scale nearest sampling, not be pruned.
        surviving = []
        for comp,group in zip(info['foreground_components'],groups):
            mask = Image.new('L',clean.size)
            values = bytearray(clean.width*clean.height)
            alpha = clean.getchannel('A').tobytes()
            for pixel in group: values[pixel] = alpha[pixel]
            mask.frombytes(bytes(values))
            scaled = transform(mask,i,binary=True)
            count = sum(v>0 for v in scaled.getdata())
            assert count > 0, ('Lost source island',i,comp)
            surviving.append(count)
        sprite.paste((0,0,0,0),(0,0),sprite.getchannel('A').point(lambda a:0 if a else 255))
        sprites.append(sprite)
        records.append({'pose':i,'state':STATES[i],'source_cell':list(cell),
                        'source_post_base':list(BASES[i]),'visual_offset_px':list(OFFSETS[i]),
                        'content_bbox':list(sprite.getbbox()),
                        **info,'component_output_pixels':surviving})
    return sprites, records


def action_pose(kind, tick):
    assert 0 <= tick < HALF
    if kind == 'Idle': return 0
    if kind == 'Hit': return 1 if 10<=tick<14 else 0
    if kind == 'Break': return 0 if tick<10 else 1 if tick<14 else 2
    if kind == 'Broken': return 2
    if kind in ('Move','Attack'): return None
    raise ValueError(kind)


def frame_panel(sprite, title, subtitle, mirror=False, footer=''):
    # Same dark/labels/crosshair style as mob_study.panel; fixed canvas at native scale.
    ref = reference()
    out = Image.new('RGB',(410,232),BG)
    d = ImageDraw.Draw(out)
    d.text((12,8),title,font=ref.FONT,fill='white')
    d.text((12,32),subtitle,font=ref.FONT,fill=TEXT)
    if sprite is not None:
        visual = ImageOps.mirror(sprite) if mirror else sprite
        x,y = 205-CANVAS[0]//2,62
        out.paste(visual,(x,y),visual)
        # Reflect the root once (edge coordinates), leaving labels unmirrored.
        ax,ay = (CANVAS[0]-GROUND[0] if mirror else GROUND[0])+x,GROUND[1]+y
        d.line((ax-6,ay,ax+6,ay),fill='#718096')
        d.line((ax,ay-3,ax,ay+3),fill='#718096')
    else:
        d.text((64,112),'N/A — stationary target',font=ref.FONT,fill=TEXT)
    d.text((12,207),footer,font=ref.FONT,fill=TEXT)
    return out


def frames_review(sprites):
    out = Image.new('RGB',(1230,232),BG)
    for i,sprite in enumerate(sprites):
        cell = frame_panel(sprite,f'0-hl Bù Nhìn / pose {i} — {STATES[i]}',
                           'Artwork đã chọn / density 3 / PPU 96',
                           footer='Neo cọc cố định' if i<2 else 'Gãy lệch (-24,-5); chưa tan hoàn toàn')
        out.paste(cell,(i*410,0))
    return out


def actions_frame(sprites, tick, mirror):
    out = Image.new('RGB',(820,696),BG)
    for i,kind in enumerate(('Idle','Hit','Break','Broken','Move','Attack')):
        pose = action_pose(kind,tick)
        subtitle = ('N/A — không chạy/ra đòn' if pose is None else
                    f'pose {pose} / '+('mirror' if mirror else 'nguồn'))
        footer = 'Giữ pose 2; không hồi sinh' if kind in ('Break','Broken') else 'Review 100ms/sample; không gameplay'
        cell = frame_panel(None if pose is None else sprites[pose],f'0-hl / {kind}',
                           subtitle,mirror,footer)
        out.paste(cell,(i%2*410,i//2*232))
    return out


@lru_cache(None)
def player_reference():
    ref = reference()
    poses,parts,effects,arrows,skills,_ = ref.load()
    actions = {pid:ref.action(pid,poses,parts,effects,skills,outfit='A1') for pid in (0,16)}
    idle = {pid:ref.actor(0,poses,parts,weapon=12 if pid==0 else 14,outfit='A1') for pid in actions}
    return actions,idle,effects,arrows,skills


def combat_sample(tick, ranged):
    starts = (6,24) if ranged else (8,26)
    contacts = (18,36) if ranged else (11,29)
    pose = (2 if tick>=contacts[1]+3 else
            1 if any(c<=tick<c+3 for c in contacts) else 0)
    start = next((s for s in starts if s<=tick<s+(8 if ranged else 6)),None)
    return {'pose':pose,'player_step':None if start is None else tick-start,
            'contact':tick in contacts,'contacts':contacts,'release_ticks':[s+4 for s in starts] if ranged else [],
            'dummy_root':[760 if ranged else 470,435]}


def combat_scene(sprites,tick,ranged,mirror):
    ref = reference()
    actions,idles,effects,arrows,skills = player_reference()
    state = combat_sample(tick,ranged)
    ax,ground = (300 if ranged else 400),435
    tx,ty = state['dummy_root']
    stage = Image.new('RGBA',(1000,560))
    ImageDraw.Draw(stage).line((35,ground+1,965,ground+1),fill='#526174')
    sprite = sprites[state['pose']]
    stage.alpha_composite(sprite,(tx-GROUND[0],ty-GROUND[1]))
    pid = 16 if ranged else 0
    actor = idles[pid] if state['player_step'] is None else actions[pid][state['player_step']]
    stage.alpha_composite(ref.compose(actor,size=stage.size,offset=(ref.ORIGIN[0]-ax,ref.ORIGIN[1]-ground)))
    # Card/body anchor, authored on the normalized idle raster; this is presentation only.
    aim = (tx,ty-66)
    if ranged:
        entry = skills[16]['stand'][4]
        launch = (ax+entry['adx']*3,ground+entry['ady']*3)
        variant,transform_id = ref.arrow_direction(aim[0]-launch[0],-(aim[1]-launch[1]))
        arrow = ref.image_for({'image':arrows[entry['arrowId']][variant],'transform':transform_id})
        for release,contact in zip(state['release_ticks'],state['contacts']):
            if release <= tick < contact:
                phase = (tick-release)/(contact-release)
                x,y = [round(a+(b-a)*phase) for a,b in zip(launch,aim)]
                stage.alpha_composite(arrow,(x-arrow.width//2,y-arrow.height//2))
    for contact in state['contacts']:
        age = tick-contact
        if 0<=age<len(effects[50]):
            fx = ref.fragment(effects[50][age]['id'])
            stage.alpha_composite(fx,(aim[0]-fx.width//2,aim[1]-fx.height//2))
    if mirror: stage = ImageOps.mirror(stage)
    out = Image.new('RGB',stage.size,BG)
    out.paste(stage,(0,0),stage)
    d = ImageDraw.Draw(out)
    d.text((15,15),'ĐÁNH XA VÀO MỤC TIÊU' if ranged else 'ĐÁNH GẦN VÀO MỤC TIÊU',font=ref.FONT,fill='white')
    d.text((15,42),f'Bù Nhìn: {STATES[state["pose"]]} / pose {state["pose"]} / '+('mirror' if mirror else 'nguồn'),font=ref.FONT,fill=TEXT)
    d.text((15,69),'Bù nhìn cố định; chỉ nhân vật mẫu ra đòn',font=ref.FONT,fill=TEXT)
    d.text((15,495),'Pose 2 giữ tới hết lượt; reset lượt xem không phải respawn',font=ref.FONT,fill=TEXT)
    d.text((15,522),'Player/VFX NSO tham khảo; không damage, skill mới hoặc Unity runtime',font=ref.FONT,fill=TEXT)
    return out


def combat_frame(sprites,tick,mirror):
    out = Image.new('RGB',(2000,620),BG)
    d = ImageDraw.Draw(out)
    d.text((15,12),'0-hl Bù Nhìn Rơm — combat TARGET review / không gameplay',font=reference().FONT,fill='white')
    d.text((15,35),'Đổi phía sau 4.8s; timeline mới chỉ để so hình, không mô phỏng hồi sinh',font=reference().FONT,fill=TEXT)
    for col,ranged in enumerate((False,True)):
        out.paste(combat_scene(sprites,tick,ranged,mirror),(col*1000,60))
    return out


def save_gif(path,frames):
    frames = list(frames)
    samples = Image.new('RGB',(320,200*len(frames)))
    for i,frame in enumerate(frames):
        samples.paste(frame.resize((320,200),Image.Resampling.NEAREST),(0,i*200))
    palette = samples.quantize(colors=256,method=Image.Quantize.MEDIANCUT)
    frames = [f.quantize(palette=palette,dither=Image.Dither.NONE) for f in frames]
    frames[0].save(path,save_all=True,append_images=frames[1:],duration=DT,
                   loop=0,disposal=2,optimize=False)


def media_record(path):
    with Image.open(path) as im:
        duration = 0
        frames = im.n_frames
        for n in range(frames):
            im.seek(n)
            im.load()
            duration += im.info.get('duration',0)
        return {'file':path.relative_to(HERE).as_posix(),'sha256':digest(path),
                'size':list(im.size),'frames':frames,'duration_ms':duration}


def render():
    sprites,records = extract()
    for folder in ('sprites','study'): (HERE/folder).mkdir(exist_ok=True)
    for i,im in enumerate(sprites): im.save(HERE/f'sprites/0_hl_{i}.png')
    frames_review(sprites).save(HERE/FILES[3])
    save_gif(HERE/FILES[4],(actions_frame(sprites,t,mirror) for mirror in (False,True) for t in range(HALF)))
    save_gif(HERE/FILES[5],(combat_frame(sprites,t,mirror) for mirror in (False,True) for t in range(HALF)))
    meta = {'schema':1,'id':'0-hl','game_name':'Bù Nhìn Rơm / Bù Nhìn Luyện Võ',
            'status':{'source_artwork':'user-selected-official-design','normalized_outputs':'review-required','unity_imported':False},
            'source':{'file':'source/source.png','sha256':SOURCE_SHA,'size':[2048,683],'mode':'RGB',
                      'origin':'user-supplied ChatGPT image; model/job unknown','received':'2026-11-12'},
            'density':3,'ppu':96,'canvas':list(CANVAS),'unity_pivot':[0.5,0],
            'post_anchor_px':list(GROUND),'visual_offset_from_bottom_px':[0,-4],
            'normalization':{'uniform_scale':SCALE,'resampling':'nearest','rotate':False,'recolor':False,
                             'white_background':'edge-connected min(RGB)>=240; 2px edge unmatting; binary alpha',
                             'noise_limit_source_pixels':8},
            'poses':records,
            'actions':{'Idle':{'poses':[0],'status':'source'},'Hit':{'poses':[0,1,0],'status':'source poses reused'},
                       'Break':{'poses':[0,1,2],'status':'source poses reused'},'Broken':{'poses':[2],'status':'held source; not a straw pile'},
                       'Move':{'poses':[],'status':'N/A stationary target'},'Attack':{'poses':[],'status':'N/A no attack'}},
            'missing':['Fully collapsed straw-pile raster','Separate recoil recovery raster; idle reused'],
            'review':{'sample_ms':DT,'samples_per_facing':HALF,'facing':['source','mirror'],
                      'duration_ms':HALF*2*DT,'loop':'orientation/review reset only, no respawn logic',
                      'combat':'target receives two illustrative hits; no gameplay HP/damage/reward/skill rules',
                      'impact_socket_idle_px':[100,62],
                      'borrowed_demo':{'player':'NSO A1/head23; sword12/paint0, bow14/paint16',
                                       'impact':'NSO effect50 IDs997/288','arrow':'NSO arrow1 sprites264/265/266',
                                       'rights':'third-party rights unverified; review-only; not Huyen Lo original art'}},
            'outputs':{name:media_record(HERE/name) for name in FILES}}
    (HERE/'manifest.json').write_text(json.dumps(meta,ensure_ascii=False,indent=2)+'\n')


def verify():
    meta = json.loads((HERE/'manifest.json').read_text())
    assert meta['source']['sha256'] == digest(HERE/meta['source']['file']) == SOURCE_SHA
    expected,records = extract()
    assert meta['poses'] == records
    assert set(meta['outputs']) == set(FILES)
    assert {p.name for p in (HERE/'sprites').glob('*.png')} == {f'0_hl_{i}.png' for i in range(3)}
    for i,im in enumerate(expected):
        with Image.open(HERE/FILES[i]) as png:
            png.verify()
        png = Image.open(HERE/FILES[i]).convert('RGBA')
        assert png.size == CANVAS and png.tobytes() == im.tobytes()
        assert set(png.getchannel('A').getdata()) == {0,255}
        assert all(c==(0,0,0,0) for c in png.getdata() if not c[3])
        bbox = png.getbbox()
        assert min(bbox[:2])>=3 and CANVAS[0]-bbox[2]>=3 and CANVAS[1]-bbox[3]>=3
        assert all(min(c[:3])<240 for c in png.getdata() if c[3]), 'White backdrop/halo survived'
        if i<2:
            bottom = [(x,y) for y in range(GROUND[1]-2,GROUND[1]+1) for x in range(GROUND[0]-6,GROUND[0]+7)
                      if png.getpixel((x,y))[3]]
            assert bottom and abs(sum(x for x,y in bottom)/len(bottom)-GROUND[0])<=2, 'Post base drift'
        assert len(records[i]['foreground_components']) == (1,4,11)[i], 'Detached straw count changed'
    assert frames_review(expected).tobytes() == Image.open(HERE/FILES[3]).tobytes()
    for name,entry in meta['outputs'].items():
        assert media_record(HERE/name)==entry
        if name.endswith('.gif'):
            assert entry['duration_ms']==9600
            with Image.open(HERE/name) as gif:
                assert gif.info['loop']==0
                palettes = set()
                for i in range(gif.n_frames):
                    gif.seek(i);gif.load()
                    assert gif.info['duration']>0 and gif.info['duration']%DT==0
                    if gif.getpalette(): palettes.add(tuple(gif.getpalette()))
                assert len(palettes)<=1
    for ranged in (False,True):
        states = [combat_sample(t,ranged) for t in range(HALF)]
        assert {tuple(s['dummy_root']) for s in states} == {(760 if ranged else 470,435)}
        assert [s['pose'] for s in states[-8:]] == [2]*8
        assert not any('dummy_attack' in s for s in states)
    print('PASS 0-hl: 3 source poses; connected-white removal, all straw islands, alpha, fixed post anchor,')
    print('shared scale, PNG bounds/hashes, Idle/Hit/Break/Broken, no Move/Attack; GIF timeline 9600ms each.')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--verify',action='store_true',help='Read-only checks; no rendering')
    args = parser.parse_args()
    if not args.verify: render()
    verify()


if __name__=='__main__': main()
