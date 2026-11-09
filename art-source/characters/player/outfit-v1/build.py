"""Approved outfit + selected local heads; NSO weapons/basic attacks for review only."""
from collections import deque
from copy import deepcopy
import math
import hashlib
import importlib.util
import json
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont, ImageOps

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
OUT = HERE/'preview'
BG = '#303b4e'
FONT = ImageFont.truetype('/usr/share/fonts/dejavu-sans-fonts/DejaVuSans.ttf',18)
POSES = list(range(8))+list(range(12,30))
GIF_SAMPLE_MS = 140
MOTION_SAMPLE_MS = 100  # Review speed, not a measured client update interval.
BOW_STAND_LIFT = 3
WEAPON_HAND_SLOTS = {244:(37,14),267:(58,76),268:(57,76),269:(34,79)}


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


def load():
    data=json.loads((HERE/'alignment.json').read_text())
    assert data['local_root_px']==[96,164] and data['stage_ground_y']==260, 'Review fixed preview coordinate space'
    meta_path=ROOT/'art/characters/player/head-anchors.json'
    for path,expected in [(ROOT/data['source'],data['source_sha256']),(meta_path,data['head_metadata_sha256'])]:
        assert hashlib.sha256(path.read_bytes()).hexdigest()==expected, 'Source changed; review anchors'
    assert [e['pose'] for e in data['poses']]==POSES
    meta=json.loads(meta_path.read_text());heads={}
    for e in meta['fragments']:
        path=ROOT/'art/characters/player'/e['file']
        assert hashlib.sha256(path.read_bytes()).hexdigest()==e['png_sha256'], 'Head pixels changed'
        heads[e['id']]=(Image.open(path).convert('RGBA'),e['neck_top_left_px'])
    assert len(heads)==9 and {k[:3] for k in heads}=={'h01','h04','h05'}
    source=Image.open(ROOT/data['source']).convert('RGBA'); bodies={}
    for e in data['poses']:
        x,y,w,h=e['cell']; raw=isolate(source.crop((x,y,x+w,y+h)))
        box=raw.getbbox();raw=raw.crop(box)
        image=raw.resize(tuple(round(n*data['body_scale']) for n in raw.size),Image.Resampling.LANCZOS)
        image.putalpha(image.getchannel('A').point(lambda a:255 if a>=128 else 0))
        bodies[e['pose']]={'raw':raw,'image':image,'box':box}
    samples=[px[:3] for b in bodies.values() for px in b['image'].get_flattened_data() if px[3]]
    palette_image=Image.new('RGB',(len(samples),1));palette_image.putdata(samples)
    palette=palette_image.quantize(colors=255,dither=Image.Dither.NONE)
    for e in data['poses']:
        b=bodies[e['pose']]; im=b['image'];alpha=im.getchannel('A')
        im=im.convert('RGB').quantize(palette=palette,dither=Image.Dither.NONE).convert('RGBA');im.putalpha(alpha)
        edge=ImageChops.subtract(alpha,alpha.filter(ImageFilter.MinFilter(3)))
        im.paste((20,20,26,255),mask=edge);b['image']=im
        size=im.size;trim=im.getbbox();im=im.crop(trim);b['image']=im
        b['pixel_trim']=list(trim);b['scaled_size']=list(size)
        alpha=im.getchannel('A')
        def local(point):
            return [round((point[i]-b['box'][i])*size[i]/b['raw'].size[i])-trim[i] for i in (0,1)]
        pelvis=local(e['pelvis_source'])
        sole=164+e.get('root_offset_y',0)
        b['xy']=[e['pelvis_target'][0]-pelvis[0],sole-im.height]
        b['body_neck']=[b['xy'][i]+local(e['neck_source'])[i] for i in (0,1)]
        b['neck']=[b['body_neck'][i]+e['head_correction'][i] for i in (0,1)]
        b['hands']={k:[b['xy'][i]+local(v)[i] for i in (0,1)] for k,v in e.get('hands',{}).items()}
        bottom=[x for x in range(im.width) if alpha.getpixel((x,im.height-1))]
        b['sole']=[b['xy'][0]+round(sum(bottom)/len(bottom)),sole]
        b['pelvis']=[b['xy'][i]+pelvis[i] for i in (0,1)]
        fore=Image.new('L',im.size)
        for poly in e['foreground']:ImageDraw.Draw(fore).polygon([tuple(local(p)) for p in poly],fill=255)
        b['fore']=im.copy();b['fore'].putalpha(ImageChops.multiply(alpha,fore))
    spec=importlib.util.spec_from_file_location('nso_reference',ROOT/'art-source/references/nso/tools/build.py')
    nso=importlib.util.module_from_spec(spec);spec.loader.exec_module(nso)
    nso.FLY_ORIGIN=(nso.ORIGIN[0],nso.ORIGIN[1]-data['fly_height_px'])
    return data,heads,bodies,nso,nso.load()


def actor(entry,head,heads,bodies):
    b=bodies[entry['pose']];out=Image.new('RGBA',(192,192))
    im,neck=heads[f'h{head:02}-{entry["variant"]}'];xy=[b['neck'][i]-neck[i] for i in (0,1)]
    for image,pos in [(b['image'],b['xy']),(im,xy),(b['fore'],b['xy'])]:
        assert all(0<=pos[i] and pos[i]+image.size[i]<=192 for i in (0,1)), (entry['id'],pos,image.size)
        out.alpha_composite(image,tuple(pos))
    bl=Image.new('L',out.size);bl.paste(b['image'].getchannel('A'),tuple(b['xy']))
    hl=Image.new('L',out.size);hl.paste(im.getchannel('A'),tuple(xy))
    contact=ImageChops.multiply(bl,hl).crop((b['neck'][0]-10,b['neck'][1]-8,b['neck'][0]+22,b['neck'][1]+15))
    assert contact.getbbox() is not None, ('Open neck',entry['id'],head)
    return out,xy


def weapon_placement(draw,entry,body,nso,root):
    sprite=nso.image_for(draw)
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
                xy=[round((xy[i]+string_hand[i]-(-4,71)[i])/2) for i in (0,1)]
        else:xy=[xy[i]+body['hands'][side][i]-entry['reference_hands'][side][i] for i in (0,1)]
    return sprite,xy


def grip_slice(body):
    mask=Image.new('L',body['image'].size);draw=ImageDraw.Draw(mask)
    for hand in body['hands'].values():
        x,y=hand[0]-body['xy'][0],hand[1]-body['xy'][1]
        draw.ellipse((x-5,y-5,x+5,y+5),fill=255)
    image=body['image'].copy()
    image.putalpha(ImageChops.multiply(mask,body['image'].getchannel('A')))
    return image


def frame_image(frame,head,entries,heads,bodies,nso,branch='stand',weapons=True):
    pose=frame['pose'];e=entries[pose];b=bodies[pose]
    branch=frame.get('preview_branch',branch)
    origin=nso.FLY_ORIGIN if branch=='fly' else nso.ORIGIN
    ground=frame.get('preview_ground_y',260)
    stage_delta=(140-nso.ORIGIN[0],ground-nso.ORIGIN[1])
    lift=frame.get('preview_lift',nso.ORIGIN[1]-origin[1])
    root=(140+frame.get('preview_x',0),ground-lift)
    image=Image.new('RGBA',(480,ground+50));draw=ImageDraw.Draw(image)
    draw.rectangle((0,ground,479,ground+49),fill='#252e3c')
    draw.line((12,ground,468,ground),fill='#80919f',width=1)
    draw.ellipse((root[0]-28,ground-4,root[0]+28,ground+4),fill='#17212e')
    draws=frame['draws']
    def draw_role(roles):
        for item in draws:
            if item['role'] not in roles:continue
            sprite=nso.image_for(item);xy=[item['x']+stage_delta[0],item['y']+stage_delta[1]]
            if item['role'] in ('weapon-back','weapon-action'):
                # Normalize source-Fly coordinates before applying this preview's root/sole correction.
                normalized=dict(item,y=item['y']+nso.ORIGIN[1]-origin[1],
                                preview_bow_lift=BOW_STAND_LIFT if branch=='stand' else 0)
                sprite,xy=weapon_placement(normalized,e,b,nso,root)
                if item['role']=='weapon-back':
                    xy[1]+=b['pelvis'][1]-e['pelvis_target_reference_y']
            if item['role'].startswith('source-vfx') and frame.get('weapon')==14 and b['hands']:
                xy=[xy[i]+b['hands']['b'][i]-e['reference_hands']['b'][i] for i in (0,1)]
                if branch=='stand':xy[1]-=BOW_STAND_LIFT
            assert all(0<=xy[i] and xy[i]+sprite.size[i]<=image.size[i] for i in (0,1)),(pose,item,xy,sprite.size)
            image.alpha_composite(sprite,tuple(xy))
    draw_role(['mob']+(['weapon-back'] if weapons else []))
    actor_image,_=actor(e,head,heads,bodies)
    image.alpha_composite(actor_image,(root[0]-96,root[1]-164))
    if weapons:draw_role(['weapon-action'])
    draw_role(['source-vfx-0','source-vfx-1','source-vfx-2','projectile','target-impact'])
    return image


def basic_sequence(pid,branch,entries,bodies,nso,reference):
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
    idle_cycle=[dict(idle_alt if i<6 else idle,preview_branch='stand') for i in range(11)]
    # Separate the attack posture study from the source-driven locomotion study.
    result=idle_cycle+frames+idle_cycle
    offset=len(idle_cycle)
    timing['lead_in_samples']=offset;timing['launch_samples']=0
    timing['contact_step']+=offset
    timing['impact_steps']=[i+offset for i in timing['impact_steps']]
    timing['release_steps']=[i+offset for i in timing['release_steps']]
    timing['gif_sample_ms']=GIF_SAMPLE_MS
    timing['source_sample_ms']=100
    timing['stand_bow_lift_px']=BOW_STAND_LIFT
    timing['preview_floor_y']=260;timing['preview_fly_height']=nso.ORIGIN[1]-nso.FLY_ORIGIN[1]
    timing['projectile_start']='New measured bow grip, rounded to the source 3px coordinate grid'
    timing['target_context']='Dummy remains on the common ground for both branches; no raised floating target'
    return result,timing


def export_slices(data,heads,bodies,destination):
    destination.mkdir(exist_ok=True)
    atlas=Image.new('RGBA',(1152,2496))
    head_atlas=Image.new('RGBA',(384,384))
    manifest={'revision':data['revision'],'units':'native pixels; top-left; rect=[x,y,width,height]',
              'canvas':[192,192],'root':data['local_root_px'],'body_scale':data['body_scale'],
              'body_atlas':'body-atlas.png','head_atlas':'head-atlas.png',
              'order':['body','head','front_arm','weapon_action','vfx'],
              'source_sha256':data['source_sha256'],'poses':[],'heads':{}}
    def place(image,xy,index):
        box=image.getbbox()
        if box is None:return None
        offset=[xy[i]+box[i] for i in (0,1)]
        pos=[index%6*192+offset[0],index//6*192+offset[1]]
        crop=image.crop(box);atlas.alpha_composite(crop,tuple(pos))
        return {'rect':pos+list(crop.size),'offset':offset}
    for i,e in enumerate(data['poses']):
        b=bodies[e['pose']]
        manifest['poses'].append({
            'pose':e['pose'],'variant':e['variant'],
            'body':place(b['image'],b['xy'],i),
            'front_arm':place(b['fore'],b['xy'],26+i),
            'grip':place(grip_slice(b),b['xy'],52+i),
            'source_cell':e['cell'],'source_crop':list(b['box']),
            'scaled_size_before_trim':b['scaled_size'],'pixel_trim':b['pixel_trim'],
            'neck':b['neck'],'body_neck':b['body_neck'],'pelvis':b['pelvis'],
            'sole':b['sole'],'hands':b['hands'],
            'neck_visibility':e['neck_visibility']})
    for i,(name,(image,neck)) in enumerate(heads.items()):
        pos=[i%3*128+64-neck[0],i//3*128+96-neck[1]]
        assert all(pos[j]>=0 and pos[j]+image.size[j]<=head_atlas.size[j] for j in (0,1))
        head_atlas.alpha_composite(image,tuple(pos))
        manifest['heads'][name]={'rect':pos+list(image.size),'neck':neck,
                                 'png_sha256':hashlib.sha256((ROOT/'art/characters/player/heads'/f'{name}.png').read_bytes()).hexdigest()}
    atlas.save(destination/'body-atlas.png');head_atlas.save(destination/'head-atlas.png')
    for key in ('body_atlas','head_atlas'):
        manifest[key+'_sha256']=hashlib.sha256((destination/manifest[key]).read_bytes()).hexdigest()
    (destination/'atlas.json').write_text(json.dumps(manifest,indent=2)+'\n')
    return manifest


def calibration_sheet(data,heads,bodies,nso,reference):
    entries={e['pose']:e for e in data['poses']}
    sheet=Image.new('RGB',(1800,2030),BG);draw=ImageDraw.Draw(sheet)
    draw.text((12,8),f'R{data["revision"]} / SAME FLOOR / N neck  S head socket  H hands  P pelvis  R root / sole edge',font=FONT,fill='white')
    colors={'N':'#60d8ff','S':'#ff82d1','H':'#ffbc62','P':'#9ce96b','R':'white'}
    def mark(image,point,label):
        d=ImageDraw.Draw(image);x,y=point;c=colors[label]
        d.line((x-3,y,x+3,y),fill=c);d.line((x,y-3,x,y+3),fill=c)
    for col,h in enumerate(data['active_heads']):
        f=nso.actor(0,reference[0],reference[1],weapon=12)
        f['draws'].append(dict(nso.mob_draw(0,0,nso.ORIGIN[0]+270,nso.ORIGIN[1]),mirror=True))
        image=frame_image(f,h,entries,heads,bodies,nso)
        b=bodies[0]
        for key,label in [('body_neck','N'),('neck','S'),('pelvis','P'),('sole','R')]:
            mark(image,[b[key][0]+44,b[key][1]+96],label)
        image=image.resize((600,388),Image.Resampling.NEAREST)
        sheet.paste(image,(col*600,40),image)
        draw.text((col*600+10,48),f'H{h:02} / BOTH FEET ON Y=260',font=FONT,fill='white')
    for index,e in enumerate(data['poses']):
        im,_=actor(e,1,heads,bodies);b=bodies[e['pose']]
        panel=Image.new('RGBA',(192,192),BG);panel.alpha_composite(im)
        ImageDraw.Draw(panel).line((2,164,190,164),fill='#80919f')
        for key,label in [('body_neck','N'),('neck','S'),('pelvis','P'),('sole','R')]:mark(panel,b[key],label)
        for point in b['hands'].values():mark(panel,point,'H')
        mark(panel,data['local_root_px'],'R')
        x=index%6*300;y=445+index//6*310
        sheet.paste(panel.resize((288,288),Image.Resampling.NEAREST),(x,y+20))
        draw.text((x+6,y),f'{e["id"]} S{tuple(b["neck"])}',font=FONT,fill='white')
    sheet.save(OUT/'calibration.png')


def tile(image,title,mirror=False):
    height=image.height*2
    bg=Image.new('RGB',(960,height+40),BG)
    if mirror:image=ImageOps.mirror(image)
    image=image.resize((960,height),Image.Resampling.NEAREST);bg.paste(image,(0,35),image)
    ImageDraw.Draw(bg).text((12,8),title,font=FONT,fill='white')
    return bg


def save_gif(path,frames,duration=GIF_SAMPLE_MS):
    frames[0].save(path,save_all=True,append_images=frames[1:],duration=duration,loop=0,disposal=2)
    with Image.open(path) as im:
        assert im.n_frames>1
        assert sum(im.seek(i) or im.info.get('duration',0) for i in range(im.n_frames))==len(frames)*duration


def motion_samples():
    """Selected flat-ground branches of nameBK.e/u; fixture inputs, no collision simulation."""
    samples=[]
    def add(pose,phase,lift=0,x=0):
        samples.append(dict(pose=pose,phase=phase,lift=lift,x=x))
    def idle():
        for p in [1]*6+[0]*5:add(p,'idle')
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


def main():
    data,heads,bodies,nso,reference=load();poses,parts,effects,arrows,skills,_=reference
    entries={e['pose']:e for e in data['poses']};OUT.mkdir(exist_ok=True)
    export_slices(data,heads,bodies,HERE/'slices')
    calibration_sheet(data,heads,bodies,nso,reference)
    # Export the calibrated bodies alone for authoring the next outfit on the same pose layout.
    body_guide=Image.new('RGB',(2304,2140),BG);bd=ImageDraw.Draw(body_guide)
    bd.text((12,8),'APPROVED BODY / 26 POSES / 2x NEAREST / NO HEAD OR WEAPON',font=FONT,fill='white')
    for index,e in enumerate(data['poses']):
        b=bodies[e['pose']];panel=Image.new('RGBA',(192,192),BG)
        panel.alpha_composite(b['image'],tuple(b['xy']))
        ImageDraw.Draw(panel).line((0,164,191,164),fill='#80919f')
        x=index%6*384;y=40+index//6*420
        body_guide.paste(panel.resize((384,384),Image.Resampling.NEAREST),(x,y+30))
        bd.text((x+8,y+4),e['id'],font=FONT,fill='white')
    body_guide.save(OUT/'body-26-aligned.png')
    placements=[]
    for head in data['active_heads']:
        solo=Image.new('RGB',(1800,1590),BG);sd=ImageDraw.Draw(solo)
        sd.text((12,8),f'H{head:02} / APPROVED BODY / 26 POSES',font=FONT,fill='white')
        for index,e in enumerate(data['poses']):
            im,xy=actor(e,head,heads,bodies);x=index%6*300;y=40+index//6*310
            im=im.resize((288,288),Image.Resampling.NEAREST);solo.paste(im,(x,y+15),im)
            sd.text((x+5,y),e['id'],font=FONT,fill='white')
            placements.append({'head':head,'pose':e['pose'],'head_xy':xy,'body_xy':bodies[e['pose']]['xy'],'neck':bodies[e['pose']]['neck'],'body_neck':bodies[e['pose']]['body_neck'],'sole':bodies[e['pose']]['sole'],'hands':bodies[e['pose']]['hands']})
        solo.save(OUT/f'h{head:02}-poses.png')
    idle=Image.new('RGB',(900,390),BG);d=ImageDraw.Draw(idle)
    for i,h in enumerate(data['active_heads']):
        im,_=actor(entries[0],h,heads,bodies);im=im.resize((384,384),Image.Resampling.NEAREST)
        idle.paste(im,(i*300-40,0),im);d.text((i*300+12,8),f'H{h:02}',font=FONT,fill='white')
    idle.save(OUT/'selected-heads.png')
    closeup=Image.new('RGB',(1200,1100),BG);cd=ImageDraw.Draw(closeup)
    for i,p in enumerate([0,4,13,15,16,18,19,24,27]):
        im,_=actor(entries[p],1,heads,bodies)
        im=im.crop((20,20,172,192)).resize((304,344),Image.Resampling.NEAREST)
        x=i%3*400;y=i//3*365;closeup.paste(im,(x+35,y+20),im)
        cd.text((x+10,y+5),f'H01 / P{p:02}',font=FONT,fill='white')
    closeup.save(OUT/'head-fit-closeup.png')
    locomotion=[];comparison=[];movement=motion_samples()
    for sample in movement:
        p=sample['pose'];lift=sample['lift'];phase=sample['phase']
        board=Image.new('RGB',(960,1290),BG)
        for row,h in enumerate(data['active_heads']):
            for col,w in enumerate([12,14]):
                f=nso.actor(p,poses,parts,weapon=w)
                f['draws'].append(dict(nso.mob_draw(0,0,nso.ORIGIN[0]+270,nso.ORIGIN[1]),mirror=True))
                f.update(preview_lift=lift,preview_x=sample['x'],preview_ground_y=360)
                own=frame_image(f,h,entries,heads,bodies,nso)
                board.paste(own,(col*480,row*430+20),own)
                ImageDraw.Draw(board).text((col*480+8,row*430),f'H{h:02} / {"SWORD" if w==12 else "BOW"} / {phase} P{p:02}',font=FONT,fill='white')
                if row==0 and col==0:
                    source=nso.actor(p,poses,parts,weapon=w,origin=(140+sample['x'],360-lift-3))
                    original=Image.new('RGBA',(480,410),BG)
                    sd=ImageDraw.Draw(original);sd.rectangle((0,360,479,409),fill='#252e3c');sd.line((12,360,468,360),fill='#80919f')
                    original.alpha_composite(nso.compose(source,original.size))
                    mob=nso.mob_draw(0,0,410,360);original.alpha_composite(nso.image_for(mob),(mob['x'],mob['y']))
                    pair=Image.new('RGB',(960,445),BG)
                    pair.paste(original,(0,35));pair.paste(own,(480,35),own)
                    pd=ImageDraw.Draw(pair)
                    pd.text((8,8),f'NSO / {phase} P{p:02}',font=FONT,fill='white')
                    pd.text((488,8),f'H01 / same input / {phase} P{p:02}',font=FONT,fill='white')
                    comparison.append(pair)
        locomotion.append(board)
    save_gif(OUT/'movement-three-heads.gif',locomotion,MOTION_SAMPLE_MS)
    save_gif(OUT/'movement-source-comparison.gif',comparison,MOTION_SAMPLE_MS)
    motion_record={'sample_ms':MOTION_SAMPLE_MS,'clock':'illustrative review speed, not measured client cadence',
                   'jump':'nameBK.e state3, d=-10, d+=1; u state4, non-tumble, flat-ground fixture',
                   'hit':'a(int,int,boolean,int) sets e:B=4; e() holds S21 without displacement',
                   'death':'nameBE ME_DIE(-11)/PLAYER_DIE(0) -> a(short,short) -> b(short,short) -> f5 -> f14; destination(-12,0) is fixture input',
                   'loop':'dead-hold -> GIF restart is a review boundary, not a resurrection animation',
                   'samples':movement}
    (OUT/'motion-reference.json').write_text(json.dumps(motion_record,indent=2)+'\n')
    # A contact sheet makes source pose-shape differences visible without chasing a GIF.
    run_sheet=Image.new('RGB',(1500,700),BG);rd=ImageDraw.Draw(run_sheet)
    for col,p in enumerate(range(2,7)):
        source=nso.actor(p,poses,parts,origin=(96,161))
        for row,im in enumerate((nso.compose(source,(192,192)),actor(entries[p],1,heads,bodies)[0])):
            panel=Image.new('RGBA',(192,192),BG);panel.alpha_composite(im)
            ImageDraw.Draw(panel).line((0,164,191,164),fill='#80919f')
            run_sheet.paste(panel.resize((288,288),Image.Resampling.NEAREST),(col*300,row*350+30))
            rd.text((col*300+8,row*350+6),f'{"NSO" if row==0 else "H01"} / P{p:02}',font=FONT,fill='white')
    run_sheet.save(OUT/'run-source-comparison.png')
    sequences={}
    timing={}
    for pid,label in [(0,'sword'),(16,'bow')]:
        for branch in ['stand','fly']:
            frames,t=basic_sequence(pid,branch,entries,bodies,nso,reference)
            sequences[label,branch]=frames;timing[label+'-'+branch]=t
        length=max(len(sequences[label,b]) for b in ['stand','fly'])
        movie=[]
        for i in range(length):
            board=Image.new('RGB',(1920,1980),BG)
            for row,h in enumerate(data['active_heads']):
                for col,branch in enumerate(['stand','fly']):
                    frames=sequences[label,branch];f=frames[min(i,len(frames)-1)]
                    board.paste(tile(frame_image(f,h,entries,heads,bodies,nso,branch),f'H{h:02} / {label.upper()} BASIC / {branch.upper()} / {i:02}',mirror=False),(col*960,row*660))
            movie.append(board)
        save_gif(OUT/f'{label}-basic-three-heads.gif',movie)
        # A compact H01 sample is easy to preview inline.
        frames=[]
        for branch in ('stand','fly'):
            for f in sequences[label,branch]:
                phase=f.get('preview_phase','attack' if f.get('source_step') is not None else 'stand / recover')
                full=tile(frame_image(f,1,entries,heads,bodies,nso,branch),f'H01 / {label.upper()} / {branch.upper()} / {phase.upper()}')
                frames.append(full.crop((0,0,960,620)))
        save_gif(OUT/f'h01-{label}-basic.gif',frames)
    board=Image.new('RGB',(1920,1320),BG)
    for row,branch in enumerate(['stand','fly']):
        for col,label in enumerate(['sword','bow']):
            f=next(f for f in sequences[label,branch] if f.get('source_step')==(2 if label=='sword' else 3))
            board.paste(tile(frame_image(f,1,entries,heads,bodies,nso,branch),f'H01 / {label.upper()} / {branch.upper()}'),(col*960,row*660))
    board.save(OUT/'combat-keyframes.png')
    grip_board=Image.new('RGB',(1440,500),BG);gd=ImageDraw.Draw(grip_board)
    for col,branch in enumerate(('stand','fly')):
        f=next(f for f in sequences['sword',branch] if f.get('source_step')==1)
        im=frame_image(f,1,entries,heads,bodies,nso,branch)
        im=im.crop((65,100 if branch=='fly' else 136,245,210 if branch=='fly' else 246)).resize((720,440),Image.Resampling.NEAREST)
        grip_board.paste(im,(col*720,35),im)
        gd.text((col*720+10,8),f'{branch.upper()} / HAND IN GAP / native slot (37,14)',font=FONT,fill='white')
    grip_board.save(OUT/'sword-grip-review.png')
    (OUT/'placements.json').write_text(json.dumps(placements,indent=2)+'\n')
    (OUT/'timing-reference.json').write_text(json.dumps(timing,indent=2)+'\n')
    assert len(placements)==78
    for p in OUT.glob('*.png'):
        with Image.open(p) as im:im.verify()
    print('PASS: 9 heads, 26 body poses, 78 fits, movement + sword/bow Stand/Fly + projectiles/impact; canvas and neck checks')


if __name__=='__main__':
    main()
