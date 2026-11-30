"""Map04 deterministic raster recipe; approved helpers are imported read-only."""
import importlib.util,io,json,hashlib
from pathlib import Path
from PIL import Image,ImageDraw,ImageOps,ImageChops
ROOT=Path(__file__).resolve().parents[3];PACKAGE=ROOT/'art/maps/truc-anh-lam'
spec=importlib.util.spec_from_file_location('map04_approved_helpers',ROOT/'art-source/maps/thanh-truc-vien/renderer.py')
old=importlib.util.module_from_spec(spec);spec.loader.exec_module(old)
shared=old.shared;png=old.png;read=old.read;text=old.text

def supports(d,feet):
    x,y=feet;return any(s['y_px']==y and s['x_span_px'][0]<=x<s['x_span_px'][1] for s in d['surfaces'])
def clear(d,feet):
    x,y=feet;body=(x-30,y-139,x+30,y)
    return not any(shared.rectangle_overlap(body,(a,b,a+w,b+h)) for p in d['solid_regions'] for a,b,w,h in [p['rect_px']])
def layers(data):
    # Same cell composition as Map02; tight image bounds avoid allocating seven
    # world-sized transparent canvases. Origins are explicit world coordinates.
    result={};origins={}
    for layer in data['layout']['visual_layers']:
        assert not layer['auto_generate_collision'] and layer['body_collider'] is None
        ps=layer['tiles'];left=min(p['xy_px'][0] for p in ps);top=min(p['xy_px'][1] for p in ps)
        right=max(p['xy_px'][0]+72 for p in ps);bottom=max(p['xy_px'][1]+72 for p in ps)
        im=Image.new('RGBA',(right-left,bottom-top))
        for p in ps:
            src=data['assets'][p['module']] if p['module'] else data['tiles'][p['tile']]
            x,y=p['xy_px'];im.alpha_composite(src,(x-left,y-top))
        result[layer['id']]=im;origins[layer['id']]=(left,top)
    data['layer_origins']=origins;return result

def layer_crop(data,name,box):
    x,y=data['layer_origins'][name];return data['layers'][name].crop((box[0]-x,box[1]-y,box[2]-x,box[3]-y))
def approved_records(scene):
    a=read(PACKAGE/'approval.json')
    assert a['status']=='APPROVED_ARTWORK' and a['version']=='truc-anh-lam-approved-v1'
    for name in ['layout','scene']:
        assert hashlib.sha256((PACKAGE/(name+'.json')).read_bytes()).hexdigest()==a[name+'_sha256'],name
    records=a['artwork_records']
    assert set(records)=={'cliff_wall','cliff_bands','rock_face','moss_rocks','moss_outcrop'}
    for name,record in records.items():
        assert set(record)==set(scene['asset_catalog'][name]),name
        for key,value in scene['asset_catalog'][name].items():
            if key not in ['sha256','bbox_px']:assert record[key]==value,(name,key)
    return records

def rock_placements(data):
    names=read(PACKAGE/'approval.json')['rock_correction']['module_names'];found=[]
    for group in ['material_placements','placements']:
        for p in data['scene'][group]:
            if p['asset'] in names:found.append(dict(p,placement_group=group,id=f'RC{len(found)+1:02}'))
    return found

def rock_qa(data,clean):
    # Preserve the approved QA image. Its count is evidence recorded at the
    # accepted application, not a new comparison against deleted rejects.
    record=read(PACKAGE/'approval.json')['rock_correction'];places=rock_placements(data)
    assert places==record['placements'] and len(places)==16
    qa=clean.copy();draw=ImageDraw.Draw(qa)
    colors={'cliff_wall':'#efd171','cliff_bands':'#d8a779','rock_face':'#cb9adf','moss_rocks':'#8ed8c4','moss_outcrop':'#b2d177'}
    for p in places:
        x,y=p['xy_px'];a,b,c,d=data['assets'][p['asset']].getbbox()
        draw.rectangle((x+a,y+b,x+c-1,y+d-1),outline=colors[p['asset']],width=6)
        text(qa,(x+a,max(114,y+b-42)),p['id']+' '+p['asset'],24)
    header(qa,f"ROCK CORRECTION · {len(places)} LOCATIONS / {len(colors)} EXISTING MODULE TYPES",'Yellow wall · tan beds · violet large block · cyan moss boulder · green low outcrop. All other layers unchanged; runtime PENDING.')
    text(qa,(24,114),'Pixel audit: '+str(record['previous_application_audit']['changed_pixels'])+' changed; 0 outside old/new rock alpha; layout and scene byte-identical.',24)
    return qa

def load():
    d=read(PACKAGE/'layout.json');s=read(PACKAGE/'scene.json')
    for p,h in s['actor']['inputs'].items():assert hashlib.sha256((ROOT/p).read_bytes()).hexdigest()==h,p
    # Approval owns the final five image hashes; the authored scene stays frozen.
    catalog=dict(s['asset_catalog']);catalog.update(approved_records(s))
    actor,anchor=shared.read_actor();data=dict(layout=d,scene=s,effective_asset_catalog=catalog,assets=old.images(catalog),tiles=old.images(d['tile_catalog']),actor=actor,anchor=anchor,mobs=old.images(s['mobs']))
    data['layers']=layers(data);return data

def put(im,data,p):
    src=data['assets'][p['asset']]
    if p.get('crop_px'):src=src.crop(tuple(p['crop_px']))
    im.alpha_composite(src,tuple(p['xy_px']))
def terrain(data):
    im=Image.new('RGBA',tuple(data['layout']['dimensions']['native_px']))
    for l in sorted(data['layout']['visual_layers'],key=lambda p:p['sort_order']):im.alpha_composite(data['layers'][l['id']],data['layer_origins'][l['id']])
    return im

def brace_spans(d,p):
    height=p['bottom_px']-p['top_px']
    if height<108:return []
    x=p['x_px'];y=p['top_px']-18
    span=next(q['geometry'] for q in d['structural_surfaces'] if q['id'].startswith(p['bridge']+'_') and q['geometry']['y_px']==y and q['geometry']['x_min_px']<=x<q['geometry']['x_max_px'])
    rooms={'left':x-span['x_min_px'],'right':span['x_max_px']-x}
    side=max(rooms,key=rooms.get);length=min(216,height,rooms[side]+18)//3*3
    out=[(side,length)]
    other='left' if side=='right' else 'right'
    if p['style']=='trestle' and height>=360 and rooms[other]+18>=length:out.append((other,length))
    return out

def render(data,terrain_only=False,actors=(),water_frame=0,show_mobs=True):
    d=data['layout'];s=data['scene'];im=Image.new('RGBA',tuple(d['dimensions']['native_px']),'#afc1b2' if not terrain_only else '#67776b')
    if not terrain_only:
        for group in ['far_background','mid_background']:
            for p in s['placements']:
                if p['group']==group:put(im,data,p)
        x,y,w,h=d['water']['bounds_px'];water=Image.new('RGBA',(w,h))
        for xx in range(0,w,72):
            water.alpha_composite(data['assets']['water_base'],(xx,0));water.alpha_composite(data['assets']['water_flow_'+str(water_frame)],(xx,0))
        mask=Image.new('L',(w,h));ImageDraw.Draw(mask).polygon([(a-x,b-y) for a,b in d['water']['visual_mask_polygon_px']],fill=255)
        water.putalpha(ImageChops.multiply(water.getchannel('A'),mask));im.alpha_composite(water,(x,y))
        for p in s['placements']:
            if p['group']=='creek_bank':put(im,data,p)
    ground=terrain(data);im.alpha_composite(ground)
    if not terrain_only:im.alpha_composite(old.material_detail(data,ground))
    for p in s['ground_details']:put(im,data,p)
    del ground
    for p in d['bridge_supports']:
        x=p['x_px'];top=p['top_px'];bottom=p['bottom_px']
        for y in range(top,bottom,72):im.alpha_composite(data['assets']['bridge_post'].crop((0,0,36,min(72,bottom-y))),(x-18,y))
        # Contact pieces reuse the approved bridge kit, entirely visual. Feet
        # end at the recorded support ground, not below it; no new collision.
        if not terrain_only and bottom-top>=108:
            im.alpha_composite(data['assets']['bridge_pier_foot'],(x-36,bottom-72))
            im.alpha_composite(data['assets']['bridge_post_neck'],(x-18,top))
        for side,length in brace_spans(d,p):
            # Diagonal runs from the deck toward its own post, not from the
            # post outward to an unsupported free end. Keep both ends attached.
            brace=data['assets']['timber_brace']
            if side=='right':im.alpha_composite(ImageOps.mirror(brace).crop((216-length,0,216,length)),(x-18,top))
            else:im.alpha_composite(brace.crop((0,0,length,length)),(x-length+18,top))
    for p in d['wood_tiles']:
        n={'wood_floor_left':'bridge_deck_left','wood_floor_right':'bridge_deck_right','wood_floor_middle':'bridge_deck_repeat'}[p['tile']]
        x,y=p['xy_px'];im.alpha_composite(data['assets']['bridge_rail'],(x,y-72));im.alpha_composite(data['assets'][n],(x,y))
        # Beam is inset inside the existing 42px deck depth, preserving headroom.
        if not terrain_only:im.alpha_composite(data['assets']['bridge_beam'].crop((0,0,72,9)),(x,y+33))
    if not terrain_only:
        for p in s['placements']:
            if p['group']=='surface_props':put(im,data,p)
        if show_mobs:
            for p in d['mob_placements']:
                src=data['mobs'][str(p['mob_id'])]
                anchor=s['mobs'][str(p['mob_id'])]['anchor_px']
                if p['facing']=='left':src=ImageOps.mirror(src);anchor=[src.width-anchor[0],anchor[1]]
                shared.actor_at(im,src,anchor,p['feet_px'])
        for feet in actors:shared.actor_at(im,data['actor'],data['anchor'],feet)
    return im

def crop(im,rect):
    x,y,w,h=rect;return im.crop((x,y,x+w,y+h))
def header(im,title,subtitle='REVIEW_PENDING · artwork/layout proposal / Unity PENDING'):
    text(im,(24,18),title,30);text(im,(24,66),subtitle,21);return im

def overview(data,clean):
    im=clean.copy();draw=ImageDraw.Draw(im);d=data['layout']
    for z in d['zones']:
        a,b=z['x_span_px'];draw.line((a+12,180,b-12,180),fill='#e5d6a6',width=6);text(im,(a+18,126),z['name'],30)
    for p in d['spawns']+d['quest_markers']:
        x,y=p['feet_px'];draw.line((x,y-240,x,y),fill='#eee1a7',width=3);text(im,(max(24,min(x-120,im.width-700)),y-288),p['id'],24)
    for p in d['exits']:
        x,y,w,h=p['trigger_rect_px'];draw.rectangle((x,y,x+w-1,y+h-1),outline='#e3aaab',width=6)
        text(im,(max(24,min(x-240,im.width-780)),y-360),'EdgeExit → '+p['target_display'],27)
    for g in d['mob_groups']:
        x,y=next(p['feet_px'] for p in d['mob_placements'] if p['group_id']==g['id']);text(im,(x-140,y-180),f"{g['id']} · Lv{g['level']}",24)
    return header(im,'TRÚC ẢNH LÂM · MAP04 · POLISH02 / REVIEW_PENDING','280×36 cells / 20160×2592px / PPU96 · 10 candidate groups / 22 mobs · no NPC / no new quest')

def qa(data,clean,spawn=False):
    im=clean.copy();draw=ImageDraw.Draw(im);d=data['layout']
    if spawn:
        for entry in d['safe_entries']:
            a,b=entry['x_span_px'];draw.rectangle((a,150,b-1,im.height-1),outline='#e7ddac',width=9);text(im,(a+24,240),'SAFE 8u / 768px',27)
        for g in d['mob_groups']:
            a,b=g['walk_region_px'];y=g['feet_y_px'];color='#d8bcea' if g['mob_id']==134 else '#edb379'
            draw.line((a,y-168,b,y-168),fill=color,width=6)
            text(im,(a,y-228),f"{g['id']} · {g['active_slot_candidates']}×{g['mob_id']} Lv{g['level']} · {(b-a)/96:g}u",24)
            for p in [p for p in d['mob_placements'] if p['group_id']==g['id']]:
                x,yy=p['feet_px'];draw.ellipse((x-12,yy-12,x+12,yy+12),outline=color,width=3)
            if g.get('fly_region_px'):
                x,y,w,h=g['fly_region_px'];draw.rectangle((x,y,x+w,y+h),outline=color,width=3)
        return header(im,'QA SPAWN · 6 Sói Lv4 / 8 Trúc Giáp Lv8 / 8 Huyền Nhãn Phong Lv10','10 candidate groups · no forced Linh / no quest reservation · ground WalkRegion and flight bounds separated · AI/LoS PENDING')
    for q in d['solid_regions']:
        x,y,w,h=q['rect_px'];draw.rectangle((x,y,x+w-1,y+h-1),outline='#c18d6e',width=3)
    for q in d['surfaces']:
        a,b=q['x_span_px'];y=q['y_px'];color={'base_solid':'#a5e4b5','overlap_edge_proposal':'#e7c35d','structural_oneway':'#d59bce'}[q['kind']];draw.line((a,y,b-1,y),fill=color,width=6)
    for reg in d['overlap_regions']:
        a=reg['upper_profile'][0]['x_span_px'][0];b=reg['upper_profile'][-1]['x_span_px'][1]
        top=min(q['y_px'] for q in reg['upper_profile']);draw.rectangle((a,top,b-1,im.height-1),outline='#99d3dc',width=3);text(im,(a+24,top-90),reg['id']+' opaque soil / independent lower top',24)
    for link in d['route_links']:
        draw.line((*link['a_px'],*link['b_px']),fill='#ece1ad' if link['action']=='walk' else '#df9cb7',width=3)
    return header(im,'QA SURFACES / COLLISION / ROUTE PROPOSAL','Green base solid · gold upper edge exception PROPOSAL · purple wood one-way · pink Jump/Fall PENDING · no collider from PNG alpha')

def overlap_board(data,clean):
    board=Image.new('RGBA',(2592,3528),'#26392f')
    for row,reg in enumerate(data['layout']['overlap_regions']):
        x=reg['sample_x'];low=reg['lower_y_px'];high=next(s['y_px'] for s in reg['upper_profile'] if s['x_span_px'][0]<=x<s['x_span_px'][1]);top=low-936
        for col,y in enumerate([high,low]):
            piece=crop(clean,[x-648,top,1296,1080]);shared.actor_at(piece,data['actor'],data['anchor'],[648,y-top]);board.alpha_composite(piece,(col*1296,row*1152))
            text(board,(col*1296+24,row*1152+24),f"{reg['id']} / H01 {'UPPER' if col==0 else 'LOWER IN OPAQUE UPPER SOIL'} / native",22)
    text(board,(24,3470),'Same X. Two supports. Opaque soil preserved. Upper edge proposal; Unity movement/camera/collision PENDING.',23);return board

def module_board(data):
    names=data['scene']['local_modules'];im=Image.new('RGBA',(2160,((len(names)+4)//5)*648+108),'#26392f')
    for i,n in enumerate(names):
        x=(i%5)*432;y=(i//5)*648+90;src=data['assets'][n];scale=1
        while src.width//scale>408 or src.height//scale>540:scale*=2
        view=src if scale==1 else src.resize((src.width//scale,src.height//scale),Image.Resampling.NEAREST);im.alpha_composite(view,(x+(432-view.width)//2,y+24))
        text(im,(x+12,y+576),n,18);text(im,(x+12,y+606),f'{src.width}×{src.height} / '+('native' if scale==1 else f'1/{scale} NN'),16)
    return header(im,f'MAP04 · ROCK CORRECTION · {len(names)} ORIGINAL LOCAL MODULES','Forest family / hand-authored silhouettes / no NSO sprites or recoloring')


def bridge_board(data,clean):
    board=Image.new('RGBA',(1728,2700),'#26392f')
    rects=[[4032,936,3456,1584],[10008,1008,3456,1584],[16704,720,3456,1584]]
    captions=['BR_A · cầu ngang ngắn / vai đất hai đầu','BR_B · giàn men vách / nhịp hạ dần không đối xứng','BR_C · tuyến vượt cao / yên lệch tầng / giàn chống chéo']
    for i,(rect,caption) in enumerate(zip(rects,captions)):
        piece=crop(clean,rect).resize((1728,792),Image.Resampling.NEAREST);board.alpha_composite(piece,(0,108+i*864+54));text(board,(24,108+i*864+8),caption,24)
    return header(board,'ROCK CORRECTION · BA TUYẾN GỖ / cùng tỷ lệ 1:2','Kết cấu/đường về riêng; không thay đất overlap bằng cầu. Jump/Fall/LoS Unity PENDING.')




def stream_gif(data,clean):
    rect=[2376,1944,1440,648];frames=[]
    for i in range(4):frames.append(crop(clean if i==0 else render(data,water_frame=i),rect).convert('RGB'))
    strip=Image.new('RGB',(1440,648*4))
    for i,f in enumerate(frames):strip.paste(f,(0,648*i))
    palette=strip.quantize(colors=256,method=Image.Quantize.MEDIANCUT);indexed=[f.quantize(palette=palette,dither=Image.Dither.NONE) for f in frames]
    out=io.BytesIO();indexed[0].save(out,format='GIF',save_all=True,append_images=indexed[1:],duration=240,loop=0,disposal=2,optimize=False);return out.getvalue()

def outputs(data):
    clean=render(data);out={}
    def emit(name,im):out[name]=png(im)
    emit('panorama.png',clean);emit('terrain-only.png',render(data,True));emit('overview.png',overview(data,clean));emit('bridge-routes.png',bridge_board(data,clean))
    for name,rect in data['scene']['cameras'].items():
        im=crop(clean,rect);x,y=data['scene']['camera_actor_feet'][name];shared.actor_at(im,data['actor'],data['anchor'],[x-rect[0],y-rect[1]]);emit('gameplay-'+name+'.png',im)
    for name,record in data['scene']['zone_reviews'].items():
        rect=record['rect_px'];im=crop(clean,rect);x,y=record['actor_feet_px'];shared.actor_at(im,data['actor'],data['anchor'],[x-rect[0],y-rect[1]]);emit('gameplay-zone-'+name+'.png',im)
    for name,rect in data['scene']['closeups'].items():emit('closeup-'+name+'.png',crop(clean,rect))
    emit('overlap-h01.png',overlap_board(data,clean));emit('qa-surfaces-collision-routes.png',qa(data,clean));emit('qa-mob-spawns.png',qa(data,clean,True));emit('modules-sheet.png',module_board(data));out['stream-flow.gif']=stream_gif(data,clean)
    emit('qa-rock-correction.png',rock_qa(data,clean))
    return out
