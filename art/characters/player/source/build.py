"""Fit the supplied VoPhuc and approved heads; reuse the NSO weapon compositor."""
import hashlib
import importlib.util
import json
import math
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageOps

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
SPEC = importlib.util.spec_from_file_location('player_animation', HERE / 'animation.py')
animation = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(animation)
SIZE, ORIGIN = 192, (96, 164)
BG, FONT = animation.BG, animation.FONT
HEADS = (6, 1, 4)
OUTPUT = HERE.parent / 'vo-phuc'
PREVIEW = OUTPUT / 'demo'
DIAGNOSTICS = ROOT / 'artifacts/character-concepts/vo-phuc'
OUTFITS = ('VoPhuc', 'HacGiap', 'XichDiem', 'KimLong')
HEAD_SOURCE = ROOT/'art/characters/head-references/native-r9'


def write_json(path, value):
    path.write_text(json.dumps(value, indent=2, ensure_ascii=False) + '\n')


def pixel_image(image, palette=None, outline=True):
    alpha = image.getchannel('A').point(lambda a: 255 if a >= 128 else 0)
    image = image.convert('RGB').quantize(palette=palette, dither=Image.Dither.NONE).convert('RGBA') if palette else image
    image.putalpha(alpha)
    if outline:
        edge = ImageChops.subtract(alpha, alpha.filter(ImageFilter.MinFilter(3)))
        image.paste((20, 20, 26, 255), mask=edge)
    return image


def palette_for(images):
    colors = [px[:3] for image in images for px in image.get_flattened_data() if px[3] >= 128]
    samples = Image.new('RGB', (len(colors), 1)); samples.putdata(colors)
    return samples.quantize(colors=255, dither=Image.Dither.NONE)


def selected_sources():
    selected=HERE/'selected/outfits';selected.mkdir(parents=True,exist_ok=True)
    patches=json.loads((HERE/'run-patches.json').read_text())
    for name in OUTFITS:
        master=Image.open(HERE/'originals/outfits'/f'{name}.png').convert('RGBA')
        idle=Image.open(HERE/'originals/idles-v5'/f'{name}_Idle_P00-P01_v5.png').convert('RGBA')
        assert idle.size==(458,229)
        assert idle.crop((0,180,229,229)).tobytes()==idle.crop((229,180,458,229)).tobytes(),('Idle feet',name)
        master.paste(idle,(0,0))
        if name in patches:
            patch=patches[name];source=Image.open(HERE/patch['file']).convert('RGBA')
            for pose in patch['poses']:
                rect=pose['source_rect'];scale=patch['scale']
                image=animation.isolate(source.crop(rect))
                image=image.resize(tuple(round(n*scale) for n in image.size),Image.Resampling.LANCZOS)
                xy=[pose['target_neck'][i]-round((pose['source_neck'][i]-rect[i])*scale) for i in (0,1)]
                assert all(0<=xy[i] and xy[i]+image.size[i]<=229 for i in (0,1)),('Run patch clipped',name,pose['pose'])
                tile=Image.new('RGBA',(229,229));tile.alpha_composite(image,tuple(xy))
                index=animation.POSES.index(pose['pose']);master.paste(tile,(index%6*229,index//6*229))
        master.save(selected/f'{name}.png')


def load(alignment_file=None, shared_heads=None):
    provenance = json.loads((HERE / 'provenance.json').read_text())
    for archive in provenance['archives']:
        for name, expected in archive['files'].items():
            assert hashlib.sha256((HERE / name).read_bytes()).hexdigest() == expected, ('Changed original', name)
    data = json.loads((alignment_file or OUTPUT / 'source/alignment.json').read_text())
    meta=json.loads((HEAD_SOURCE/'head-anchors.json').read_text());heads={}
    for entry in meta['fragments']:
        path=HEAD_SOURCE/entry['file']
        assert hashlib.sha256(path.read_bytes()).hexdigest()==entry['png_sha256'],('Head changed',entry['id'])
        heads[entry['id']]=(Image.open(path).convert('RGBA'),entry['neck_top_left_px'])
    assert len(heads)==9 and {k[:3] for k in heads}=={'h01','h04','h06'}
    spec=importlib.util.spec_from_file_location('nso_reference',ROOT/'art-source/references/nso/tools/build.py')
    nso=importlib.util.module_from_spec(spec);spec.loader.exec_module(nso)
    nso.FLY_ORIGIN=(nso.ORIGIN[0],nso.ORIGIN[1]-36)
    reference=nso.load()
    assert data['canvas'] == [192, 192] and data['root'] == [96, 164]
    assert [e['pose'] for e in data['poses']] == animation.POSES
    atlas = Image.open(HERE / data['source']).convert('RGBA')
    clean_atlas = Image.new('RGBA',atlas.size)
    bodies = {};scale=data['pixel_scale']['native_span']/data['pixel_scale']['source_span']
    for entry in data['poses']:
        x, y, w, h = entry['cell']; rect=entry['source_rect'];source=atlas.crop(rect)
        if entry['pose']<2:
            clean=animation.isolate(source.copy())
        elif data.get('outfit_id','VoPhuc')!='VoPhuc':
            source.putalpha(source.getchannel('A').point(lambda a:a if a>=100 else 0))
            clean=animation.isolate(source)
        else:
            # This matte cleanup applies only to the old blue master, never the colored armor.
            pixels = [(r,g,b,0 if (r>120 and g<55 and b<65) or (r>150 and g>140 and b<60) else a)
                      for r,g,b,a in source.get_flattened_data()]
            clean = Image.new('RGBA', source.size); clean.putdata(pixels); clean = animation.isolate(clean)
        bounds=clean.getbbox()
        assert min(bounds[0],bounds[1],clean.width-bounds[2],clean.height-bounds[3])>=2,('Source gutter',entry['pose'],bounds)
        captured=sum(a>=100 for a in clean.getchannel('A').get_flattened_data())
        assert captured==entry['source_component_pixels'],('Source pixels lost',entry['pose'],captured)
        clean_atlas.alpha_composite(clean,tuple(rect[:2]))
        bodies[entry['pose']] = dict(entry=entry, source=clean, scale=scale,captured_source_pixels=captured)
    scaled_atlas=clean_atlas.resize(tuple(round(n*scale) for n in atlas.size),Image.Resampling.LANCZOS)
    for body in bodies.values():
        rect=body['entry']['source_rect'];native_rect=[math.floor(rect[0]*scale),math.floor(rect[1]*scale),math.ceil(rect[2]*scale),math.ceil(rect[3]*scale)]
        if body['entry']['pose']<2:
            pose=body['entry']['pose'];native_rect=[pose*114,0,(pose+1)*114,114]
            body.update(scaled=body['source'].resize((114,114),Image.Resampling.LANCZOS),native_source_rect=native_rect)
        else:body.update(scaled=scaled_atlas.crop(native_rect),native_source_rect=native_rect)
    idle_sources={}
    for name in OUTFITS:
        strip=Image.open(HERE/data['idle_source']/f'{name}_Idle_P00-P01_v5.png').convert('RGBA')
        idle_sources[name]=[animation.isolate(strip.crop((pose*229,0,(pose+1)*229,229))).resize((114,114),Image.Resampling.LANCZOS) for pose in (0,1)]
    images=[b['scaled'] for b in bodies.values()]+[im for pair in idle_sources.values() for im in pair]
    if shared_heads:
        images=[b['scaled'] for b in bodies.values()]
        # Keep approved head colors exact while giving each armor the remaining palette slots.
        colors=sorted({px[:3] for im,_ in shared_heads.values() for px in im.get_flattened_data() if px[3]})
        samples=[px[:3] for im in images for px in im.get_flattened_data() if px[3]>=128]
        colors+=animation.accent_colors(images)
        swatch=Image.new('RGB',(len(samples),1));swatch.putdata(samples)
        reduced=swatch.quantize(colors=256-len(colors),dither=Image.Dither.NONE)
        colors+=list(zip(*[iter(reduced.getpalette()[:(256-len(colors))*3])]*3))
        palette=Image.new('P',(1,1));palette.putpalette([v for color in colors for v in color])
        heads=shared_heads
    else:
        palette = palette_for(images+[im for im,_ in heads.values()])
        heads={key:(pixel_image(im,palette),anchor) for key,(im,anchor) in heads.items()}
    for pose, body in bodies.items():
        e, scale = body['entry'], body['scale']
        image = pixel_image(body.pop('scaled'), palette)
        rect=body['native_source_rect'];cell=e['cell']
        if pose<2:
            translation=[40-pose*114,55]
            point=lambda p:[round(cell[i]*scale)+round(p[i]*scale)+translation[i] for i in (0,1)]
        else:
            translation = [e['pelvis_target_x'] - round((cell[0]+e['hip'][0])*scale), ORIGIN[1]+e['root_offset_y']-rect[1]-image.getbbox()[3]]
            point = lambda p: [round((cell[i]+p[i])*scale)+translation[i] for i in (0,1)]
        image_xy=[rect[i]+translation[i] for i in (0,1)]
        assert all(0<=image_xy[i] and image_xy[i]+image.size[i]<=SIZE for i in (0,1)),('Body canvas clip',pose,image_xy,image.size)
        body.update(image=image, xy=point((0,0)), image_xy=image_xy, neck=point(e['neck']), hip=point(e['hip']),
                    hands={k:point(p) for k,p in e['hands'].items()}, cut=[point(p) for p in e['neck_cut']])
        body['weapon_hand_front_centers']={k:point(p) for k,p in e.get('weapon_hand_front_centers',e['hands']).items()}
        body['layer'] = Image.new('RGBA', (SIZE,SIZE)); body['layer'].alpha_composite(image, tuple(image_xy))
        if fix := e.get('foot_fix'):
            rect, dy = fix['rect'], fix['dy']
            patch = body['layer'].crop(rect)
            body['layer'].paste((0,0,0,0), rect)
            body['layer'].alpha_composite(patch, (rect[0],rect[1]+dy))
            body['layer'].alpha_composite(patch.crop((0,0,patch.width,dy)), (rect[0],rect[1]))
        for repair in e.get('pixel_repairs',[]):
            body['layer'].putpixel(tuple(repair['xy']),body['layer'].getpixel(tuple(repair['copy_from'])))
        body['reference'] = dict(reference_hands=e['reference_hands'],pelvis_target_reference_y=e['reference_pelvis_y'])
        body['weapon_back_offset'] = data['weapon_back_offset']
        body['weapon_action_offset'] = data['weapon_action_offset']
        mask = Image.new('L', (SIZE,SIZE)); md = ImageDraw.Draw(mask)
        for polygon in e['front_polygons']: md.polygon([tuple(point(p)) for p in polygon], fill=255)
        body['front'] = body['layer'].copy(); body['front'].putalpha(ImageChops.multiply(mask,body['layer'].getchannel('A')))
        if pose<2:body['idle_source']=str((HERE/data['idle_source']/f'{data.get("outfit_id","VoPhuc")}_Idle_P00-P01_v5.png').relative_to(ROOT))
    idle_outfits={}
    for name,pair in idle_sources.items():
        idle_outfits[name]=[]
        for pose,im in enumerate(pair):
            body=dict(bodies[pose]);body['layer']=Image.new('RGBA',(SIZE,SIZE))
            body['layer'].alpha_composite(pixel_image(im,palette),(40,55))
            body['idle_source']=str((HERE/data['idle_source']/f'{name}_Idle_P00-P01_v5.png').relative_to(ROOT))
            idle_outfits[name].append(body)
            if name==data.get('outfit_id','VoPhuc'):assert body['layer'].tobytes()==bodies[pose]['layer'].tobytes()
    weapons = {str(i): dict(image=animation.weapon_image(i,nso),source_id=i,file=str((nso.HERE/nso.ASSETS['fragments'][str(i)]['file']).relative_to(ROOT))) for i in (262,244,252,245,246,301,283,267,268,269)}
    return data, heads, bodies, weapons, nso, reference, idle_outfits


def actor(body, head_id, heads):
    entry=body['entry']; head, anchor=heads[f'h{head_id:02}-{entry["variant"]}']
    correction=entry['head_fits'][f'h{head_id:02}']
    xy=[body['neck'][i]+correction[i]-anchor[i] for i in (0,1)]
    assert all(0<=xy[i] and xy[i]+head.size[i]<=SIZE for i in (0,1)), ('Head bounds',entry['pose'],head_id,xy)
    image=body['layer'].copy(); image.alpha_composite(head,tuple(xy)); image.alpha_composite(body['front'])
    return image,xy


def neck_metrics(body,head_id,heads):
    image,xy=actor(body,head_id,heads);head,_=heads[f'h{head_id:02}-{body["entry"]["variant"]}']
    head_layer=Image.new('RGBA',(SIZE,SIZE));head_layer.alpha_composite(head,tuple(xy))
    skin=Image.new('L',(SIZE,SIZE));skin.putdata([255 if a and r>100 and r>g*1.15 and g>b*1.1 else 0 for r,g,b,a in head_layer.get_flattened_data()])
    contact=ImageChops.multiply(skin,body['layer'].getchannel('A'))
    x,y=body['neck'];region=contact.crop((x-16,y-8,x+12,y+16))
    visible=ImageChops.subtract(body['layer'].getchannel('A'),head_layer.getchannel('A')).crop((x-19,y-6,x+19,y+20))
    filled=image.getchannel('A');ImageDraw.floodfill(filled,(0,0),255)
    holes=ImageChops.invert(filled).crop((x-3,y-6,x+(15 if head_id==6 and body['entry']['pose']<2 else 13),y+9))
    # H06 side locks extend below the jaw; measure the chin, not the hair tips.
    return dict(xy=xy,skin_body_contact_pixels=sum(bool(a) for a in region.get_flattened_data()),
                contact_row_width=max(sum(bool(a) for a in region.crop((0,row,28,row+1)).get_flattened_data()) for row in range(24)),
                visible_body_neck_roi_pixels=sum(bool(a) for a in visible.get_flattened_data()),chin_depth=xy[1]+({'idle':62,'action':63,'hit':66}[body['entry']['variant']] if head_id==6 else head.height-1)-y,
                enclosed_neck_hole_pixels=sum(bool(a) for a in holes.get_flattened_data()))


def foot_metrics(body):
    result=[]
    for rect in body['entry'].get('foot_rois',[]):
        patch=body['layer'].crop(rect);box=patch.getbbox()
        result.append(dict(rect=rect,sole_y=rect[1]+box[3],contact_pixels=sum(bool(a) for a in patch.getchannel('A').crop((0,box[3]-1,patch.width,box[3])).get_flattened_data())))
    return result


def source_board(bodies,path):
    board=Image.new('RGB',(6*538,5*566),BG);draw=ImageDraw.Draw(board)
    for i,(pose,b) in enumerate(bodies.items()):
        panel=Image.new('RGBA',(269,269),BG);pd=ImageDraw.Draw(panel);e=b['entry']
        cx,cy,_,_=e['cell'];sx,sy,_,_=e['source_rect']
        panel.alpha_composite(b['source'],(sx-cx+20,sy-cy+20))
        for t in range(0,230,40):
            pd.line((t+20,20,t+20,249),fill='#47566c');pd.line((20,t+20,249,t+20),fill='#47566c')
            pd.text((t+20,8),str(t),fill='white');pd.text((2,t+20),str(t),fill='white')
        pd.rectangle((20,20,248,248),outline='#8291a4')
        for key,color in [('neck','#ff80bc'),('hip','#80ff8a')]:
            x,y=e[key];x+=20;y+=20;pd.line((x-3,y,x+3,y),fill=color);pd.line((x,y-3,x,y+3),fill=color)
        for k,(x,y) in e['hands'].items():
            x+=20;y+=20;pd.line((x-3,y,x+3,y),fill='#ffd37b');pd.line((x,y-3,x,y+3),fill='#ffd37b');pd.text((x+4,y),k,fill='#ffd37b')
        x,y=i%6*538,i//6*566;board.paste(panel.resize((538,538),Image.Resampling.NEAREST).convert('RGB'),(x,y+26))
        draw.text((x+5,y),f'P{pose:02} source / recovered {e["old_grid_lost_pixels"]} px',font=FONT,fill='white')
    board.save(path)


def cut_audit(bodies,heads,path):
    board=Image.new('RGB',(3*538,2*566),BG);draw=ImageDraw.Draw(board)
    for row,pose in enumerate((27,28)):
        b=bodies[pose];e=b['entry'];cx,cy,_,_=e['cell'];sx,sy,_,_=e['source_rect']
        for col,label in enumerate(('OLD GRID CUT','FULL SOURCE CUT','ASSEMBLED / 4x')):
            panel=Image.new('RGBA',(269,269),BG)
            if col<2:
                capture=b['source'].copy()
                if col==0:
                    for y in range(capture.height):
                        for x in range(capture.width):
                            if not(cx<=sx+x<cx+229 and cy<=sy+y<cy+229):capture.putpixel((x,y),(0,0,0,0))
                panel.alpha_composite(capture,(sx-cx+20,sy-cy+20))
                ImageDraw.Draw(panel).line((20,20,248,20),fill='#ff80bc')
                panel=panel.resize((538,538),Image.Resampling.NEAREST)
            else:
                actor_image,_=actor(b,1,heads);nx,ny=b['neck']
                crop=actor_image.crop((nx-65,ny-60,nx+65,ny+70))
                zoom=crop.resize((520,520),Image.Resampling.NEAREST)
                panel=Image.new('RGBA',(538,538),BG);panel.alpha_composite(zoom,(9,9))
            board.paste(panel.convert('RGB'),(col*538,row*566+26))
            draw.text((col*538+5,row*566),f'P{pose:02} {label}',font=FONT,fill='white')
    board.save(path)


def weapon_hand_front(body):
    mask=Image.new('L',(SIZE,SIZE));draw=ImageDraw.Draw(mask)
    if body['entry']['pose'] in (14,17,18,23,26,27):
        for side in (('a','b') if body['entry']['pose'] in (18,27) else ('b',)):
            x,y=body.get('weapon_hand_front_centers',body['hands'])[side];draw.ellipse((x-6,y-5,x+6,y+5),fill=255)
    hand=body['layer'].copy();hand.putalpha(ImageChops.multiply(hand.getchannel('A'),mask))
    clean=Image.new('RGBA',hand.size);clean.alpha_composite(hand)
    return clean


def render_pose(body,head_id,heads,frame,nso,branch='stand'):
    image,_=actor(body,head_id,heads)
    layer=Image.new('RGBA',(320,260)); offset=(64,30)
    origin=nso.FLY_ORIGIN if branch=='fly' else nso.ORIGIN
    placements=[]
    def weapon_draw(role):
        for draw in frame['draws']:
            if draw['role']!=role:continue
            normalized=dict(draw,y=draw['y']+nso.ORIGIN[1]-origin[1],preview_bow_lift=0)
            sprite,xy=animation.weapon_placement(normalized,body['reference'],body,nso,ORIGIN)
            delta=[0,0]
            if role=='weapon-back':
                if frame['weapon']==12 and body['entry']['pose']<2:
                    delta=body['weapon_back_offset']['sword_idle']
                    xy=[body['neck'][i]+delta[i] for i in (0,1)]
                elif frame['weapon']==12:
                    # Run artwork already has the source lift; adding hip lift again doubles its bounce.
                    if body['entry']['pose'] not in range(2,7):
                        xy[1]+=body['hip'][1]-body['reference']['pelvis_target_reference_y']
                    delta=body['weapon_back_offset']['sword']
                    xy=[xy[i]+delta[i] for i in (0,1)]
                else:
                    delta=body['weapon_back_offset']['bow']
                    xy=[body['neck'][i]+delta[i] for i in (0,1)]
            else:
                delta=body['weapon_action_offset'].get(str(draw['image']),[0,0])
                xy=[xy[i]+delta[i] for i in (0,1)]
            assert all(0<=xy[i]+offset[i] and xy[i]+offset[i]+sprite.size[i]<=layer.size[i] for i in (0,1)),('Weapon clipped',draw['image'],xy)
            layer.alpha_composite(sprite,tuple(xy[i]+offset[i] for i in (0,1)))
            place=dict(role=role,image=draw['image'],xy=xy,size=list(sprite.size),correction_xy=delta)
            if role=='weapon-action' and (slot:=animation.WEAPON_HAND_SLOTS.get(draw['image'])):
                place['grip_slot']=list(slot)
                place['grip_error']=[xy[i]+slot[i]-body['hands']['b'][i] for i in (0,1)]
                if draw['image']==268:
                    place['string_slot']=list(animation.BOW_STRING_SLOT)
                    place['string_error']=[xy[i]+animation.BOW_STRING_SLOT[i]-body['hands']['a'][i] for i in (0,1)]
            placements.append(place)
    weapon_draw('weapon-back')
    layer.alpha_composite(image,offset)
    weapon_draw('weapon-action')
    if any(p['role']=='weapon-action' and p['image'] in animation.REPAIRED_WEAPONS for p in placements):
        layer.alpha_composite(weapon_hand_front(body),offset)
    return layer,placements


def layer_audit(bodies,heads,path):
    board=Image.new('RGB',(3*384,4*384),BG);draw=ImageDraw.Draw(board)
    for row,pose in enumerate((12,19,21,28)):
        b=bodies[pose]
        for col,(label,image) in enumerate((('BODY',b['layer']),('FULL FRONT',b['front']),('ASSEMBLED',actor(b,1,heads)[0]))):
            nx,ny=b['neck'];crop=image.crop((nx-48,ny-48,nx+48,ny+48));panel=Image.new('RGBA',crop.size,BG);panel.alpha_composite(crop)
            board.paste(panel.resize((384,384),Image.Resampling.NEAREST).convert('RGB'),(col*384,row*384))
            draw.text((col*384+5,row*384),f'P{pose:02} {label}',font=FONT,fill='white')
    board.save(path)


def carry_audit(bodies,heads,nso,reference,path):
    board=Image.new('RGB',(6*256,2*384),BG);draw=ImageDraw.Draw(board)
    for col,pose in enumerate((0,3,4,7,12,21)):
        frame=nso.actor(pose,*reference[:2],weapon=14)
        source=Image.new('RGBA',(192,192),BG)
        for item in frame['draws']:
            source.alpha_composite(nso.image_for(item),(item['x']+96-nso.ORIGIN[0],item['y']+164-nso.ORIGIN[1]))
        new,_=render_pose(bodies[pose],1,heads,frame,nso)
        for row,(label,img,box) in enumerate((('NSO',source,(20,0,148,182)),('NEW',new,(84,30,212,212)))):
            panel=Image.new('RGBA',img.size,BG);panel.alpha_composite(img);panel=panel.crop(box).resize((256,364),Image.Resampling.NEAREST)
            board.paste(panel.convert('RGB'),(col*256,row*384+20));draw.text((col*256+5,row*384),f'{label} BOW P{pose:02}',font=FONT,fill='white')
    board.save(path)


def quality_audit(bodies,heads,nso,reference,path):
    ref=nso.compose(nso.actor(0,*reference[:2],weapon=12),(192,192),(nso.ORIGIN[0]-96,nso.ORIGIN[1]-164))
    board=Image.new('RGB',(1536,690),BG);draw=ImageDraw.Draw(board)
    for col,(label,image) in enumerate([('NSO DENSITY 3',ref)]+[(f'H{hid:02} SHARED PIXELS',actor(bodies[0],hid,heads)[0]) for hid in HEADS]):
        zoom=image.crop((48,18,144,174)).resize((384,624),Image.Resampling.NEAREST)
        board.paste(zoom,(col*384,32),zoom);draw.text((col*384+4,5),label,font=FONT,fill='white')
    board.save(path)


def fit_review(bodies,heads,nso,reference,out,revision=6,baseline_revision=4):
    records=[]
    repair_board=Image.new('RGB',(1440,8*410),BG);repair_row=0
    def previous(body):
        return dict(body,entry=dict(body['entry'],head_fits=body['entry']['previous_head_fits']))
    def cross(image,point,color):
        x,y=point;draw=ImageDraw.Draw(image)
        draw.line((x-2,y,x+2,y),fill=color);draw.line((x,y-2,x,y+2),fill=color)
    def panel(image,rect,scale):
        crop=image.crop(rect);bg=Image.new('RGBA',crop.size,BG);bg.alpha_composite(crop)
        return bg.convert('RGB').resize((crop.width*scale,crop.height*scale),Image.Resampling.NEAREST)
    for hid in HEADS:
        board=Image.new('RGB',(2048,7*350),BG);draw=ImageDraw.Draw(board)
        for i,(pose,b) in enumerate(bodies.items()):
            old=previous(b);before=neck_metrics(old,hid,heads);after=neck_metrics(b,hid,heads)
            delta=[after['xy'][axis]-before['xy'][axis] for axis in (0,1)]
            nx,ny=b['neck'];rect=(nx-32,ny-42,nx+32,ny+30);x,y=i%4*512,i//4*350
            original,_=actor(old,hid,heads);current,xy=actor(b,hid,heads)
            anchor=heads[f'h{hid:02}-{b["entry"]["variant"]}'][1]
            cross(current,b['neck'],'#ffd37b');cross(current,[xy[a]+anchor[a] for a in (0,1)],'#68e6ef')
            board.paste(panel(original,rect,4),(x,y+28));board.paste(panel(current,rect,4),(x+256,y+28))
            draw.text((x+4,y+3),f'P{pose:02} OLD / NEW dXY={delta}',font=FONT,fill='white')
            draw.text((x+4,y+318),f'contact {before["skin_body_contact_pixels"]}>{after["skin_body_contact_pixels"]}; body {before["visible_body_neck_roi_pixels"]}>{after["visible_body_neck_roi_pixels"]}',font=FONT,fill='white')
            records.append(dict(pose=pose,head=f'h{hid:02}',delta_xy=delta,before=before,after=after))
        board.save(out/f'head-fit-h{hid:02}.png')
    assert len(records)==78
    weapon_records=[]
    for kind,cases in (('sword',((14,244),(23,244))),('bow',((14,267),(23,267),(18,268),(27,268),(17,269),(26,269)))):
        board=Image.new('RGB',(900,len(cases)*400),BG);draw=ImageDraw.Draw(board)
        for row,(pose,wid) in enumerate(cases):
            b=bodies[pose];branch='fly' if pose>=22 else 'stand';pid=0 if kind=='sword' else 16
            sequence=nso.action(pid,*reference[:3],reference[4],branch)
            frame=next(f for f in sequence if f['pose']==pose and any(d['role']=='weapon-action' and d['image']==wid for d in f['draws']))
            current,places=render_pose(b,1,heads,frame,nso,branch);place=next(p for p in places if p['role']=='weapon-action')
            old=Image.new('RGBA',current.size);old.alpha_composite(actor(previous(b),1,heads)[0],(64,30))
            old_xy=b['entry']['previous_weapon_xy'][str(wid)];old.alpha_composite(nso.fragment(wid),tuple(old_xy[a]+(64,30)[a] for a in (0,1)))
            marked=current.copy()
            for side,slot in [('b',place['grip_slot'])]+([('a',place['string_slot'])] if wid==268 else []):
                target=[b['hands'][side][a]+(64,30)[a] for a in (0,1)]
                socket=[place['xy'][a]+slot[a]+(64,30)[a] for a in (0,1)]
                ImageDraw.Draw(marked).line((*target,*socket),fill='#ff80bc')
                cross(marked,target,'#ffd37b');cross(marked,socket,'#68e6ef')
            for col,im in enumerate((old,current,marked)):board.paste(panel(im,(85,25,235,205),2),(col*300,row*400+35))
            raw=Image.new('RGBA',current.size);raw.alpha_composite(actor(b,1,heads)[0],(64,30))
            raw.alpha_composite(nso.fragment(wid),tuple(place['xy'][a]+(64,30)[a] for a in (0,1)))
            ImageDraw.Draw(repair_board).text((4,repair_row*410),f'P{pose:02}/{wid} ORIGINAL / REPAIRED | GRIP ORIGINAL / REPAIRED',font=FONT,fill='white')
            for col,im in enumerate((raw,current)):
                repair_board.paste(panel(im,(80,25,240,215),2),(col*360,repair_row*410+25))
                x,y=b['hands']['b'];rect=(x+48,y+14,x+80,y+46)
                repair_board.paste(panel(im,rect,10),(720+col*360,repair_row*410+50))
            repair_row+=1
            draw.text((4,row*400+5),f'P{pose:02}/{wid}: OLD | NEW | SOCKETS   XY {old_xy}>{place["xy"]}',font=FONT,fill='white')
            weapon_records.append(dict(pose=pose,weapon=wid,before_xy=old_xy,after=place))
        board.save(out/f'weapon-grip-{kind}.png')
    repair_board.save(out/'weapon-repair.png')
    write_json(out/'fit-review.json',dict(baseline_revision=baseline_revision,revision=revision,units='native density3 pixels; gold=body neck/hand, cyan=head anchor/fixed PNG socket, pink=grip residual',heads=records,weapons=weapon_records))


def export(data,heads,bodies,weapons,out):
    out.mkdir(parents=True,exist_ok=True);slices=out.parent;slices.mkdir(parents=True,exist_ok=True)
    diagnostics=ROOT/'artifacts/character-concepts'/slices.name;diagnostics.mkdir(parents=True,exist_ok=True)
    atlas=Image.new('RGBA',(1152,960));front_atlas=Image.new('RGBA',(1920,192));records=[];front_index=0
    for i,(pose,b) in enumerate(bodies.items()):
        x,y=i%6*192,i//6*192;atlas.alpha_composite(b['layer'],(x,y));front_rect=None
        if b['front'].getbbox():
            front_rect=[front_index*192,0,192,192];front_atlas.alpha_composite(b['front'],(front_rect[0],0));front_index+=1
        fits={f'h{h:02}':neck_metrics(b,h,heads) for h in HEADS}
        for h,m in fits.items():assert m['skin_body_contact_pixels']>=4 and 2<=m['chin_depth']<=9 and not m['enclosed_neck_hole_pixels'],('Neck fit',pose,h,m)
        feet=foot_metrics(b)
        for foot in feet:assert foot['sole_y']==164 and foot['contact_pixels']>=3,('Foot contact',pose,foot)
        records.append(dict(pose=pose,body_rect=[x,y,192,192],front_rect=front_rect,source_rect=b['entry']['source_rect'],source_core_bounds=b['entry']['source_core_bounds'],source_pixels=b['captured_source_pixels'],recovered_pixels=b['entry']['old_grid_lost_pixels'],source_grid_origin_native_xy=b['xy'],native_source_rect=b['native_source_rect'],image_xy=b['image_xy'],reference_hands=b['reference']['reference_hands'],reference_pelvis_y=b['reference']['pelvis_target_reference_y'],variant=b['entry']['variant'],neck=b['neck'],hip=b['hip'],hands=b['hands'],heads=fits,feet=feet))
    for record in records:
        hand=weapon_hand_front(bodies[record['pose']]);record['weapon_hand_front_rect']=None
        if hand.getbbox():
            record['weapon_hand_front_rect']=[front_index*192,0,192,192]
            front_atlas.alpha_composite(hand,(front_index*192,0));front_index+=1
    assert front_index==10
    atlas.save(slices/'body-atlas.png');front_atlas.save(slices/'front-atlas.png')
    for record in records:
        for role, key, source in [('body','body_rect',atlas),('front','front_rect',front_atlas),('hand','weapon_hand_front_rect',front_atlas)]:
            if not record[key]: continue
            x,y,w,h=record[key]; path=slices/'fragments'/role/f'P{record["pose"]:02}.png'
            path.parent.mkdir(parents=True,exist_ok=True); source.crop((x,y,x+w,y+h)).save(path)
    weapon_atlas=Image.new('RGBA',(800,256));weapon_records={}
    for i,(key,weapon) in enumerate(weapons.items()):
        sprite=weapon['image'];xy=(i%5*160+4,i//5*128+4)
        assert sprite.width<=152 and sprite.height<=120,('Weapon gutter',key)
        weapon_atlas.paste(sprite,xy)
        weapon_records[key]=dict(source_id=weapon['source_id'],source_file=weapon['file'],rect=[*xy,*sprite.size])
        if int(key) in animation.REPAIRED_WEAPONS:
            weapon_records[key]['edited_source']=str((HERE/'weapon-repairs'/f'{key}.png').relative_to(ROOT))
            weapon_records[key]['hand_front_after_weapon']=True
        if slot:=animation.WEAPON_HAND_SLOTS.get(int(key)):weapon_records[key]['grip_slot']=list(slot)
        if key=='268':weapon_records[key]['string_slot']=list(animation.BOW_STRING_SLOT)
    weapon_path='weapon-atlas.png' if slices==OUTPUT else '../vo-phuc/weapon-atlas.png'
    if slices==OUTPUT:
        weapon_atlas.save(slices/weapon_path)
        folder=slices/'fragments/weapon';folder.mkdir(parents=True,exist_ok=True)
        for key,weapon in weapons.items():weapon['image'].save(folder/f'{key}.png')
    write_json(slices/'atlas.json',dict(revision=data['revision'],canvas=[192,192],root=[96,164],effective_body_scale=114/229,units='native pixels; top-left; rect=[x,y,width,height]',order=['weapon-back','body','head','front','weapon-action','weapon-hand-front','vfx'],body_atlas='body-atlas.png',front_atlas='front-atlas.png',weapon_atlas=weapon_path,idle_source=data['idle_source'],pixel_quality=data['pixel_quality'],weapon_fit={k:data[k] for k in ('weapon_back_offset','weapon_back_note','weapon_action_offset','weapon_fit_note')},head_source='art/characters/player/head-anchors.json',poses=records,weapons=weapon_records))
    source_board(bodies,diagnostics/'source-measurements.png');cut_audit(bodies,heads,diagnostics/'cut-audit.png');layer_audit(bodies,heads,diagnostics/'layer-audit.png')
    for head_id in HEADS:
        board=Image.new('RGB',(6*384,5*410),BG);draw=ImageDraw.Draw(board)
        for i,(pose,b) in enumerate(bodies.items()):
            im,_=actor(b,head_id,heads);panel=Image.new('RGBA',(192,192),BG);panel.alpha_composite(im);pd=ImageDraw.Draw(panel);pd.line((0,164,191,164),fill='#8193a4')
            x,y=i%6*384,i//6*410;board.paste(panel.resize((384,384),Image.Resampling.NEAREST).convert('RGB'),(x,y+24));draw.text((x+6,y+2),f'H{head_id:02} P{pose:02}',font=FONT,fill='white')
        board.save(out/('full-26-poses.png' if head_id==1 else f'h{head_id:02}-26-poses.png'))
    board=Image.new('RGB',(6*384,5*410),BG);draw=ImageDraw.Draw(board)
    for i,(pose,b) in enumerate(bodies.items()):
        im,_=actor(b,1,heads);panel=Image.new('RGBA',(192,192),BG);panel.alpha_composite(im);pd=ImageDraw.Draw(panel)
        for point,color in [(b['neck'],'#68e6ef'),(b['hip'],'#80ff8a'),*[(h,'#ffd37b') for h in b['hands'].values()]]:
            x,y=point;pd.line((x-2,y,x+2,y),fill=color);pd.line((x,y-2,x,y+2),fill=color)
        for foot in foot_metrics(b):
            x0,y0,x1,y1=foot['rect'];pd.line((x0,164,x1,164),fill='white')
        x,y=i%6*384,i//6*410;board.paste(panel.resize((384,384),Image.Resampling.NEAREST).convert('RGB'),(x,y+24));draw.text((x+5,y+2),f'P{pose:02} neck/hip/hands/soles',font=FONT,fill='white')
    board.save(out/'calibration.png')


def movies(data,heads,bodies,weapons,nso,reference,out):
    def scene(frame,h,branch='stand',lift=0,dx=0,ground=260,height=310):
        branch=frame.get('preview_branch',branch)
        sprite,placements=render_pose(bodies[frame['pose']],h,heads,frame,nso,branch)
        image=Image.new('RGBA',(480,height),BG);draw=ImageDraw.Draw(image)
        draw.rectangle((0,ground,479,height-1),fill='#252e3c');draw.line((0,ground,479,ground),fill='#8193a4')
        draw.ellipse((115+dx,ground-3,165+dx,ground+3),fill='#17212e')
        stage_delta=(140-nso.ORIGIN[0],ground-nso.ORIGIN[1])
        def source_layers(roles):
            for item in frame['draws']:
                if item['role'] not in roles:continue
                im=nso.image_for(item);xy=[item['x']+stage_delta[0],item['y']+stage_delta[1]]
                if item['role'].startswith('source-vfx') and frame.get('weapon')==14:
                    body=bodies[frame['pose']]
                    xy=[xy[i]+body['hands']['b'][i]-body['reference']['reference_hands']['b'][i] for i in (0,1)]
                assert 0<=xy[0] and 0<=xy[1] and xy[0]+im.width<=480 and xy[1]+im.height<=height,('Stage crop',item,xy)
                image.alpha_composite(im,tuple(xy))
        source_layers(['mob'])
        image.alpha_composite(sprite,(140+dx-96-64,ground-lift-164-30))
        source_layers(['source-vfx-0','source-vfx-1','source-vfx-2','projectile','target-impact'])
        return image,placements

    samples=animation.motion_samples();movement=[];run=[]
    locomotion_count=next(i for i,sample in enumerate(samples) if sample['phase']=='ascent')
    for i,sample in enumerate(samples):
        pose=sample['pose'];weapon_rows=[]
        for weapon in ((12,14) if i<locomotion_count else (12,)):
            frame=nso.actor(pose,*reference[:2],weapon=weapon)
            frame['draws'].append(dict(nso.mob_draw(0,0,nso.ORIGIN[0]+165,nso.ORIGIN[1]),mirror=True))
            row=Image.new('RGB',(960,430),BG);rd=ImageDraw.Draw(row)
            for c,h in enumerate(HEADS):
                im,_=scene(frame,h,lift=sample['lift'],dx=sample['x'],ground=390,height=430)
                row.paste(im.crop((0,0,320,430)).convert('RGB'),(c*320,0))
                rd.text((c*320+5,5),f'H{h:02} {sample["phase"]} P{pose:02}',font=FONT,fill='white')
            if weapon==12:movement.append(row)
            if i<locomotion_count:
                crop=row.crop((0,180,960,430));cd=ImageDraw.Draw(crop)
                for c,h in enumerate(HEADS):cd.text((c*320+5,5),f'H{h:02} {"SWORD" if weapon==12 else "BOW"} {sample["phase"]} P{pose:02}',font=FONT,fill='white')
                weapon_rows.append(crop)
        if weapon_rows:
            panel=Image.new('RGB',(960,500),BG)
            for j,row in enumerate(weapon_rows):panel.paste(row,(0,j*250))
            run.append(panel)
    # Mirror each complete actor row, then redraw labels outside the mirrored pixels.
    left=[]
    for i,im in enumerate(run):
        panel=Image.new('RGB',im.size,BG)
        for row,kind in enumerate(('SWORD','BOW')):
            panel.paste(ImageOps.mirror(im.crop((0,row*250+30,960,row*250+250))),(0,row*250+30))
            for c,h in enumerate(reversed(HEADS)):ImageDraw.Draw(panel).text((c*320+5,row*250+5),f'H{h:02} {kind} left {samples[i]["phase"]}',font=FONT,fill='white')
        left.append(panel)
    animation.save_gif(out/'idle.gif',run[:15]*4,100)
    durations=[animation.RUN_POSE_MS if s['phase']=='run' else 100 for s in samples]
    animation.save_gif(out/'idle-run-stop.gif',run+left,durations[:len(run)]*2)
    animation.save_gif(out/'movement.gif',movement,durations)
    old_bodies={p:dict(hands=b['hands']) for p,b in bodies.items()}
    placement_records=[];timings={};sequence_records={}
    for pid,kind in ((0,'sword'),(16,'bow')):
        frames=[]
        for branch in ('stand','fly'):
            sequence,timing=animation.basic_sequence(pid,branch,old_bodies,nso,reference)
            timings[f'{kind}-{branch}']=timing
            sequence_records[f'{kind}-{branch}']=[dict(pose=f['pose'],source_step=f.get('source_step'),weapon_ids=[item['image'] for item in f['draws'] if item['role'] in ('weapon-back','weapon-action')]) for f in sequence]
            for index,frame in enumerate(sequence):
                actual_branch=frame.get('preview_branch',branch);lift=36 if actual_branch=='fly' else 0
                im,placements=scene(frame,1,branch,lift=lift)
                caption=f'H01 / {kind.upper()} / {actual_branch.upper()} / P{frame["pose"]:02}'
                panel=im.crop((0,50,480,310)).resize((960,520),Image.Resampling.NEAREST).convert('RGB')
                ImageDraw.Draw(panel).text((10,5),caption,font=FONT,fill='white');frames.append(panel)
                placement_records.append(dict(weapon=kind,branch=branch,step=index,pose=frame['pose'],placements=placements))
        animation.save_gif(out/f'{kind}-basic.gif',frames,140)
        with Image.open(out/f'{kind}-basic.gif') as gif:
            sheet=Image.new('RGB',(gif.width*3,(gif.height+28)*math.ceil(gif.n_frames/3)),BG)
            draw=ImageDraw.Draw(sheet);elapsed=0
            for index in range(gif.n_frames):
                gif.seek(index);gif.load();duration=gif.info['duration']
                x,y=index%3*gif.width,index//3*(gif.height+28)
                draw.text((x+10,y+4),f'F{index+1:02} | t={elapsed}ms | hold={duration}ms',font=FONT,fill='white')
                sheet.paste(gif.convert('RGB'),(x,y+28));elapsed+=duration
            assert elapsed==len(frames)*140
            sheet.save(out/f'{kind}-frames.png')
    write_json(out/'placements.json',placement_records)
    write_json(out/'motion.json',dict(samples=samples,sample_durations_ms=durations,sequences=sequence_records,timing=timings,scope='NSO source rasters/order; run80ms per pose at default40ms source tick; other movement100ms review samples, combat140ms review samples; fixture terrain, borrowed-demo, no Unity runtime validation'))


def export_heads(data,heads):
    target=ROOT/'art/characters/player'
    meta=json.loads((HEAD_SOURCE/'head-anchors.json').read_text())
    meta.update(revision=12,pixel_conversion=data['pixel_quality'],native_r9_source=str(HEAD_SOURCE.relative_to(ROOT)))
    board=Image.new('RGB',(1152,768),BG);draw=ImageDraw.Draw(board)
    for entry in meta['fragments']:
        image,anchor=heads[entry['id']];path=target/entry['file'];path.parent.mkdir(parents=True,exist_ok=True);image.save(path)
        entry['native_r9_png_sha256']=entry['png_sha256'];entry['png_sha256']=hashlib.sha256(path.read_bytes()).hexdigest()
        hid,variant=entry['id'].split('-');row=HEADS.index(int(hid[1:]));col=('idle','action','hit').index(variant)
        zoom=image.resize((image.width*2,image.height*2),Image.Resampling.NEAREST)
        board.paste(zoom,(col*384+184-anchor[0]*2,row*256+200-anchor[1]*2),zoom)
        draw.text((col*384+6,row*256+5),f'{hid.upper()} {variant.upper()}',font=FONT,fill='white')
    board.save(target/'active-heads-sheet.png');write_json(target/'head-anchors.json',meta)


def main():
    selected_sources()
    data,heads,bodies,weapons,nso,reference,idle_outfits=load()
    export_heads(data,heads)
    export(data,heads,bodies,weapons,PREVIEW)
    quality_audit(bodies,heads,nso,reference,PREVIEW/'pixel-quality.png')
    fit_review(bodies,heads,nso,reference,PREVIEW,revision=data['revision'])
    carry_audit(bodies,heads,nso,reference,DIAGNOSTICS/'carry-fit.png')
    movies(data,heads,bodies,weapons,nso,reference,PREVIEW)
    print('Built VoPhuc 26 poses x 3 heads, NSO sword/bow; preview only, no Unity import')


if __name__=='__main__':main()
