"""Local player composition helpers and source-driven NSO review sequences."""
from collections import deque
from copy import deepcopy
import math
from pathlib import Path
from PIL import Image, ImageChops, ImageFilter, ImageFont

BG = '#303b4e'
FONT = ImageFont.truetype('/usr/share/fonts/dejavu-sans-fonts/DejaVuSans.ttf',18)
POSES = list(range(8))+list(range(12,30))
GIF_SAMPLE_MS = 140
NSO_TICK_MS = 40
RUN_POSE_MS = NSO_TICK_MS * 2
BOW_STAND_LIFT = 0
IDLE_POSES = [0]*5+[1]*10
WEAPON_HAND_SLOTS = {244:(38,10),267:(60,70),268:(60,72),269:(34,79)}
BOW_STRING_SLOT = (5,71)
REPAIRED_WEAPONS = (244,267,268,269)


def accent_colors(images):
    # Small cyan gems/eyes need palette slots even when gold dominates the image.
    colors=[]
    for image in images:
        for _,px in image.getcolors(image.width*image.height):
            r,g,b=px[:3]
            if (len(px)==3 or px[3]>=128) and g>r*1.15 and b>r*1.15 and g>=b*.7 and max(r,g,b)-min(r,g,b)>45:
                colors.append((r,g,b))
    if not colors:return []
    swatch=Image.new('RGB',(len(colors),1));swatch.putdata(colors)
    reduced=swatch.quantize(colors=8,dither=Image.Dither.NONE)
    return list(zip(*[iter(reduced.getpalette()[:24])]*3))


def weapon_image(image_id,nso):
    if image_id in REPAIRED_WEAPONS:
        with Image.open(Path(__file__).parent/'weapon-repairs'/f'{image_id}.png') as im:
            return im.convert('RGBA')
    return nso.fragment(image_id)


def isolate(image):
    w,h=image.size
    pending=bytearray(image.getchannel('A').tobytes())
    largest=[]
    for i,a in enumerate(pending):
        if a<100: continue
        pending[i]=0; queue=deque([i]); component=[]
        while queue:
            j=queue.popleft(); x,y=j%w,j//w; component.append((x,y))
            for xx,yy in [(x-1,y),(x+1,y),(x,y-1),(x,y+1)]:
                if 0<=xx<w and 0<=yy<h and pending[yy*w+xx]>=100:
                    pending[yy*w+xx]=0;queue.append(yy*w+xx)
        if len(component)>len(largest):largest=component
    assert len(largest)>2000, 'Missing body'
    mask=Image.new('L',image.size)
    for xy in largest:mask.putpixel(xy,255)
    image.putalpha(ImageChops.multiply(image.getchannel('A'),mask.filter(ImageFilter.MaxFilter(3))))
    return image


def weapon_placement(draw,entry,body,nso,root):
    sprite=nso.image_for(draw)
    if draw['role']=='weapon-action' and draw['image'] in REPAIRED_WEAPONS:
        # shortcut: basic samples only; transform sprite and hand mask together before adding other skills.
        assert not draw.get('transform') and not draw.get('mirror'), 'Repaired weapon needs transformed hand masking'
        sprite=weapon_image(draw['image'],nso)
    xy=[draw['x']+root[0]-nso.ORIGIN[0],draw['y']+root[1]-nso.ORIGIN[1]]
    if draw['role']=='weapon-action' and body['hands']:
        side='b' if draw['image'] in WEAPON_HAND_SLOTS else 'a'
        hand=[root[i]-(96,164)[i]+body['hands'][side][i] for i in (0,1)]
        grip=WEAPON_HAND_SLOTS.get(draw['image'])
        if grip:
            if draw['image'] in (267,268,269):
                hand[1]-=draw.get('preview_bow_lift',0)
            xy=[hand[i]-grip[i] for i in (0,1)]
            if draw['image']==268:
                string_hand=[root[i]-(96,164)[i]+body['hands']['a'][i] for i in (0,1)]
                string_hand[1]-=draw.get('preview_bow_lift',0)
                xy=[round((xy[i]+string_hand[i]-BOW_STRING_SLOT[i])/2) for i in (0,1)]
        else:xy=[xy[i]+body['hands'][side][i]-entry['reference_hands'][side][i] for i in (0,1)]
    return sprite,xy


def basic_sequence(pid,branch,bodies,nso,reference):
    poses,parts,effects,arrows,skills,_=reference
    selected=deepcopy(skills)
    for sample in selected[pid][branch]:
        if sample['arrowId']:
            hand=bodies[sample['status']]['hands']['b']
            sample['adx']=round((hand[0]-96)/3)
            sample['ady']=round((hand[1]-164)/3)
            if branch=='stand':sample['ady']-=BOW_STAND_LIFT//3
    _,frames,timing=nso.encounter(pid,0,1,poses,parts,effects,arrows,selected,branch)
    frames=deepcopy(frames)
    if branch=='fly' and pid==0:
        for f in frames:
            f.pop('target_platform',None)
            for d in f['draws']:
                if d['role'] in ('mob','target-impact'):d['y']+=nso.ORIGIN[1]-nso.FLY_ORIGIN[1]
        timing['target_feet']=[(x,nso.ORIGIN[1]) for x,_ in timing['target_feet']]
    target_x=timing['target_feet'][0][0]
    idle=nso.actor(0,poses,parts,weapon=12 if pid==0 else 14)
    idle['draws'].append(dict(nso.mob_draw(0,0,target_x,nso.ORIGIN[1]),mirror=True))
    idle_alt=nso.actor(1,poses,parts,weapon=12 if pid==0 else 14)
    idle_alt['draws'].append(dict(nso.mob_draw(0,0,target_x,nso.ORIGIN[1]),mirror=True))
    idle_cycle=[dict(idle if p==0 else idle_alt,preview_branch='stand') for p in IDLE_POSES]
    # Separate the attack posture study from the source-driven locomotion study.
    result=idle_cycle+frames+idle_cycle
    offset=len(idle_cycle)
    timing['lead_in_samples']=offset;timing['launch_samples']=0
    timing['contact_step']+=offset
    timing['impact_steps']=[i+offset for i in timing['impact_steps']]
    timing['release_steps']=[i+offset for i in timing['release_steps']]
    timing['gif_sample_ms']=GIF_SAMPLE_MS
    timing['source_default_tick_ms']=NSO_TICK_MS
    timing['clock_note']='140ms review samples; source default tick40ms, configurable delay; no runtime measurement'
    timing['stand_bow_lift_px']=BOW_STAND_LIFT
    timing['preview_floor_y']=260;timing['preview_fly_height']=nso.ORIGIN[1]-nso.FLY_ORIGIN[1]
    timing['projectile_start']='New measured bow grip, rounded to the source 3px coordinate grid'
    timing['target_context']='Dummy remains on the common ground for both branches; no raised floating target'
    return result,timing


def save_gif(path,frames,duration=GIF_SAMPLE_MS):
    durations=[duration]*len(frames) if isinstance(duration,int) else duration
    assert len(durations)==len(frames) and all(d>0 and d%10==0 for d in durations)
    # One palette prevents fixed head pixels from changing RGB between idle samples.
    swatches=[]
    for frame in frames:
        sample=frame.copy();sample.thumbnail((320,180),Image.Resampling.NEAREST);swatches.append(sample)
    colors=Image.new('RGB',(320,180*len(swatches)),BG)
    for i,sample in enumerate(swatches):colors.paste(sample,(0,i*180))
    accents=accent_colors(frames)
    palette=colors.quantize(colors=256-len(accents),dither=Image.Dither.NONE)
    if accents:
        palette.putpalette(palette.getpalette()[:(256-len(accents))*3]+[v for color in accents for v in color])
    indexed=[frame.convert('RGB').quantize(palette=palette,dither=Image.Dither.NONE) for frame in frames]
    indexed[0].save(path,save_all=True,append_images=indexed[1:],duration=durations,loop=0,disposal=2,optimize=False)
    with Image.open(path) as im:
        assert im.n_frames>1
        assert sum(im.seek(i) or im.info.get('duration',0) for i in range(im.n_frames))==sum(durations)


def motion_samples():
    """Selected flat-ground branches of nameBK.e/u; fixture inputs, no collision simulation."""
    samples=[]
    def add(pose,phase,lift=0,x=0):
        samples.append(dict(pose=pose,phase=phase,lift=lift,x=x))
    def idle():
        for p in IDLE_POSES:add(p,'idle')
    idle()
    for p in [2,3,4,5,6]*4:add(p,'run')
    idle()
    y=0;velocity=-10
    while velocity<0:
        y+=velocity;velocity+=1
        add(7,'ascent',-y*3)
    # Non-tumble branch; u() advances Y by d, then increments d (capped at20).
    velocity=1
    while y<0:
        y=min(0,y+velocity);velocity=min(20,velocity+1)
        add(12 if y<0 else 0,'fall' if y<0 else 'land',-y*3)
    idle()
    for _ in range(4):add(21,'hit')
    idle()
    x=y=0
    # Server death destination: 12 native pixels to the left, same floor, solely a fixture.
    for counter in range(1,100):
        x+=math.trunc((-12-x)/4)
        y+=counter-10 if counter<=7 else math.trunc(-y/4)
        if abs(-12-x)<4 and abs(y)<10:
            x,y=-12,0
            add(21,'death',-y*3,x*3)
            break
        add(21,'death',-y*3,x*3)
    else:raise AssertionError('Death fixture did not settle')
    for _ in range(12):add(21,'dead-hold',0,x*3)
    return samples
