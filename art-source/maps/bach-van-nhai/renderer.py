"""Map05 compositor. Read-only approved loaders, terrain and actor helpers; native pixels."""
import importlib.util,hashlib,io,json
from pathlib import Path
from PIL import Image,ImageDraw,ImageOps,ImageChops
ROOT=Path(__file__).resolve().parents[3];PACKAGE=ROOT/'art/maps/bach-van-nhai'
spec=importlib.util.spec_from_file_location('approved_map04_helpers',ROOT/'art-source/maps/truc-anh-lam/renderer.py')
old=importlib.util.module_from_spec(spec);spec.loader.exec_module(old)
shared=old.shared;read=old.read;png=old.png;text=old.text
layers=old.layers;layer_crop=old.layer_crop;terrain=old.terrain;supports=old.supports;clear=old.clear;crop=old.crop

def load():
    d=read(PACKAGE/'layout.json');frozen=read(PACKAGE/'scene.json');a=read(PACKAGE/'approval.json')
    assert a['status']=='APPROVED_ARTWORK' and a['version']=='bach-van-nhai-approved-v1'
    for name in ['layout','scene']:
        assert hashlib.sha256((PACKAGE/(name+'.json')).read_bytes()).hexdigest()==a[name+'_sha256']
    records=a['artwork_records']
    assert set(records)==set(a['rock_material']['module_names'])
    for n,rec in records.items():
        old_rec=frozen['asset_catalog'][n]
        assert {k:v for k,v in rec.items() if k not in ['sha256','bbox_px']}=={k:v for k,v in old_rec.items() if k not in ['sha256','bbox_px']},n
    catalog=dict(frozen['asset_catalog'],**records);s=dict(frozen,asset_catalog=catalog)
    for p,h in s['actor']['inputs'].items():assert hashlib.sha256((ROOT/p).read_bytes()).hexdigest()==h,p
    actor,anchor=shared.read_actor()
    data=dict(layout=d,scene=s,source_scene=frozen,approval=a,effective_asset_catalog=catalog,
              assets=old.old.images(catalog),tiles=old.old.images(d['tile_catalog']),
              actor=actor,anchor=anchor,mobs=old.old.images(s['mobs']))
    data['layers']=layers(data);return data

def put(im,data,p):
    src=data['assets'][p['asset']]
    if p.get('crop_px'):src=src.crop(tuple(p['crop_px']))
    im.alpha_composite(src,tuple(p['xy_px']))

def water_overlay(data,phase,origin=(0,0),size=None):
    W,H=size or data['layout']['dimensions']['native_px'];im=Image.new('RGBA',(W,H));ox,oy=origin
    for fall in data['layout']['water']['falls']:
        x=fall['x_px'];top=fall['top_px'];bottom=fall['bottom_px'];w=fall['width_px']
        im.alpha_composite(data['assets'][f'falls_top_{phase}'],(x-ox,top-oy))
        for j,y in enumerate(range(top+144,bottom-216,288)):
            hh=min(288,bottom-216-y);key=f'falls_body_s{j%3}_{phase}' if j%3 else f'falls_body_{phase}'
            im.alpha_composite(data['assets'][key].crop((0,0,w,hh)),(x-ox,y-oy))
        im.alpha_composite(data['assets'][f'falls_foot_{phase}'],(x-w//2-ox,bottom-216-oy))
        # Flow stays continuous behind the independent foreground floor lips.
        # Contact foam explains each crossing; no black horizontal water cut.
        ys=sorted({s['y_px'] for s in data['layout']['surfaces'] if s['x_span_px'][0]<=x+w//2<s['x_span_px'][1] and top+144<s['y_px']<bottom-216})
        for y in ys:im.alpha_composite(data['assets'][f'falls_impact_{phase}'],(x-72-ox,y-90-oy))
    return im

def material_mask(data,ground):
    """Visual body mask, independent of collision; protect all 27px floor lips."""
    safe=ground.getchannel('A').copy()
    for dx,dy in [(9,0),(-9,0),(0,9),(0,-9)]:
        shifted=Image.new('L',safe.size);shifted.paste(ground.getchannel('A'),(dx,dy));safe=ImageChops.multiply(safe,shifted)
    dr=ImageDraw.Draw(safe)
    for surface in data['layout']['surfaces']:
        a,b=surface['x_span_px'];y=surface['y_px'];dr.rectangle((a,y,b-1,y+26),fill=0)
    return safe

def material_detail(data,ground):
    """Continuous fields clipped to opaque terrain; never generate collision."""
    safe=material_mask(data,ground)
    im=Image.new('RGBA',ground.size)
    for p in data['scene']['geology_fields']:put(im,data,p)
    for p in data['scene']['material_placements']:put(im,data,p)
    im.putalpha(ImageChops.multiply(im.getchannel('A'),safe));return im

def missing_markers(im,data,rect=None):
    x0,y0,w,h=rect or [0,0,im.width,im.height];d=ImageDraw.Draw(im)
    for p in data['layout']['mob_placements']:
        if str(p['mob_id']) in data['mobs']:continue
        x,y=p['feet_px'];x-=x0;y-=y0
        if not (0<x<w and 0<y<h+100):continue
        # An explicit proxy marker, never a new mob sprite or NSO replacement.
        d.rectangle((x-30,y-139,x+30,y-1),outline='#edbc85',width=3)
        d.line((x-30,y-139,x+30,y-1),fill='#d39d6e',width=2)
        d.line((x+30,y-139,x-30,y-1),fill='#d39d6e',width=2)
        text(im,(max(3,min(x-84,w-190)),y-180),p['group_id']+' MISSING ART',17)
    return im

def render(data,terrain_only=False,actors=(),water_frame=0,show_mobs=True,water=True):
    d=data['layout'];s=data['scene'];im=Image.new('RGBA',tuple(d['dimensions']['native_px']),'#bccac8' if not terrain_only else '#8b9c97')
    if not terrain_only:
        for group in ['far_background','mid_background','cloud_background','near_background']:
            for p in s['placements']:
                if p['group']==group:put(im,data,p)
    ground=terrain(data);im.alpha_composite(ground)
    im.alpha_composite(material_detail(data,ground));del ground
    if not terrain_only and water:im.alpha_composite(water_overlay(data,water_frame))
    for p in s['ground_details']:put(im,data,p)
    if not terrain_only:
        for p in s['placements']:
            if p['group']=='surface_props':put(im,data,p)
        if show_mobs:
            for p in d['mob_placements']:
                key=str(p['mob_id'])
                if key not in data['mobs']:continue
                src=data['mobs'][key];ax,ay=s['mobs'][key]['anchor_px']
                if p['facing']=='left':src=ImageOps.mirror(src);ax=src.width-ax
                shared.actor_at(im,src,[ax,ay],p['feet_px'])
        for feet in actors:shared.actor_at(im,data['actor'],data['anchor'],feet)
    return im

# Frozen review captions reproduce approved pixels; approval.json owns status.
def header(im,title,subtitle='REVIEW_PENDING · artwork/layout proposal · Unity runtime PENDING'):
    text(im,(24,18),title,30);text(im,(24,65),subtitle,21);return im

def overview(data,clean):
    im=missing_markers(clean.copy(),data);dr=ImageDraw.Draw(im);d=data['layout']
    for z in d['zones']:
        a,b=z['x_span_px'];dr.line((a+12,180,b-12,180),fill='#e1cea0',width=6);text(im,(a+24,130),z['name'],28)
    for p in d['spawns']+d['quest_markers']:
        x,y=p['feet_px'];dr.line((x,y-230,x,y),fill='#eee1b1',width=3);text(im,(max(24,x-100),y-270),p['id'],23)
    for p in d['exits']:
        x,y,w,h=p['trigger_rect_px'];dr.rectangle((x,y,x+w-1,y+h-1),outline='#e1a894',width=6)
        text(im,(max(24,min(x-120,im.width-700)),y-240),'EdgeExit → '+p['target_display'],26)
    return header(im,'BẠCH VÂN NHAI · MAP05 · 180×42u / PPU96','8 candidate groups / 20 slots · 6 approved bee sprites + 14 bandit MISSING ART markers · no NPC / no new quest')

def qa(data,clean,spawn=False):
    im=missing_markers(clean.copy(),data);dr=ImageDraw.Draw(im);d=data['layout']
    if spawn:
        for q in d['safe_entries']:
            a,b=q['x_span_px'];dr.rectangle((a,100,b-1,im.height-1),outline='#e6dca8',width=9);text(im,(a+15,230),'SAFE 8u',25)
        for g in d['mob_groups']:
            a,b=g['walk_region_px'];y=g['feet_y_px'];c='#d1b4e3' if g['mob_id']==134 else '#e8b17c'
            dr.line((a,y-190,b,y-190),fill=c,width=6);text(im,(a,y-250),g['id']+f" · {g['active_slot_candidates']} slots · Lv{g['level']} · {(b-a)/96:g}u",24)
            if g.get('fly_region_px'):
                x,y,w,h=g['fly_region_px'];dr.rectangle((x,y,x+w,y+h),outline=c,width=3)
        return header(im,'QA SPAWN · 6 Huyền Nhãn Phong Lv10 / 14 Đoạt Mạch Tặc Lv13','Counts/placements PROPOSAL; ground turn at WalkRegion edge, separate fly bounds; no AI or quest-runtime validation')
    for q in d['solid_regions']:
        x,y,w,h=q['rect_px'];dr.rectangle((x,y,x+w-1,y+h-1),outline='#bd9272',width=3)
    for q in d['surfaces']:
        a,b=q['x_span_px'];y=q['y_px'];dr.line((a,y,b-1,y),fill='#e7c56d' if q['kind']=='overlap_upper' else '#a3dbb2',width=6)
    colors=['#e5c06f','#b5b0e0','#82c7c3','#d7a6c4']
    for i,(name,points) in enumerate(d['routes'].items()):dr.line([tuple(p) for p in points],fill=colors[i%4],width=4)
    for reg in d['overlap_regions']:
        x=reg['sample_x'];y=reg['lower_y_px'];text(im,(x-240,y+60),reg['id']+' / opaque rock; upper edge proposal',24)
    return header(im,'QA VISUAL / SURFACE / COLLISION / ROUTE','Green = solid lower floor · yellow = upper one-sided proposal · visual rock bodies never auto-generate colliders · no caves')

def overlap_board(data,clean):
    # Keep the same accepted side-by-side H01 upper/lower format as Map04.
    return old.overlap_board(data,clean)

def modules_board(data,names=None):
    names=names or data['scene']['local_modules'];W=2592;cw=864;rh=1008;im=Image.new('RGBA',(W,((len(names)+2)//3)*rh+108),'#2c3c36')
    for i,n in enumerate(names):
        src=data['assets'][n];scale=1
        while src.width//scale>816 or src.height//scale>864:scale*=2
        view=src if scale==1 else src.resize((src.width//scale,src.height//scale),Image.Resampling.NEAREST)
        x=i%3*cw;y=i//3*rh+108;im.alpha_composite(view,(x+(cw-view.width)//2,y+36));text(im,(x+18,y+927),n,24);text(im,(x+18,y+963),f'{src.width}×{src.height} / native' if scale==1 else f'{src.width}×{src.height} / 1:{scale} NN',21)
    return header(im,'MAP05 · ORIGINAL MOUNTAIN MODULES','3px clusters · angular masses + painted fracture details · shared modules referenced without copying')

def seam_board(data):
    im=Image.new('RGBA',(1920,1512),'#8b9c97')
    a=data['assets'];rows=[['rock_top_left','rock_top_middle','rock_top_v1','rock_top_v2','rock_top_right'],['rock_left','rock_body_0','rock_body_1','rock_body_2','rock_right'],['rock_left','rock_body_2','rock_body_0','rock_body_1','rock_right'],['rock_left','rock_body_1','rock_body_2','rock_body_0','rock_right']]
    for block,x in enumerate([72,696,1320]):
        for y,row in enumerate(rows):
            for j,n in enumerate(row):im.alpha_composite(a[n],(x+j*72,144+y*72))
        # Macro fracture is built from the same standalone module, clipped to
        # the assembled tile silhouette just as in the world compositor.
        panel=Image.new('RGBA',(360,576));
        for y in range(8):
            for j in range(5):panel.alpha_composite(a['rock_body_'+str((j+y+block)%3)],(j*72,y*72))
        face=a['geology_field_'+str(block)].crop((480,480,840,1056));panel.alpha_composite(face);im.alpha_composite(panel,(x,648))
        text(im,(x,492),'Native joins / variants '+str(block+1),22)
    # Two exported modules meet at the exact same authored horizon, native 1:1.
    for j in range(4):
        x=24+j*474;im.alpha_composite(a[f'geology_field_{j}'].crop((3240,864,3456,1080)),(x,1272))
        im.alpha_composite(a[f'geology_field_{j+1}'].crop((0,864,216,1080)),(x+216,1272))
        ImageDraw.Draw(im).line((x+216,1254,x+216,1270),fill='#f4cd81',width=3)
    return header(im,'MOUNTAIN JOIN QA · native tiles + connected field boundaries','No closed boulder per cell. Bottom row: 4 actual module joins at native scale; arrow marks join without painting over it.')

def waterfall_gif(data):
    # Crop-only rendering avoids rebuilding the whole world for each flow phase.
    rect=[7920,1008,864,2880];base=render(data,water=False,show_mobs=False);base=crop(base,rect);frames=[]
    for i in range(4):
        view=base.copy();view.alpha_composite(water_overlay(data,i,rect[:2],rect[2:]))
        # Identical layer ordering in stills and animation: floor lips precede actors.
        for p in data['scene']['ground_details']:
            x,y=p['xy_px'];view.alpha_composite(data['assets'][p['asset']],(x-rect[0],y-rect[1]))
        frames.append(view.convert('RGB'))
    strip=Image.new('RGB',(864,2880*4))
    for i,f in enumerate(frames):strip.paste(f,(0,i*2880))
    pal=strip.quantize(colors=256,method=Image.Quantize.MEDIANCUT);indexed=[f.quantize(palette=pal,dither=Image.Dither.NONE) for f in frames]
    stream=io.BytesIO();indexed[0].save(stream,format='GIF',save_all=True,append_images=indexed[1:],duration=180,loop=0,disposal=2,optimize=False);return stream.getvalue()

def outputs(data):
    clean=render(data);out={}
    def emit(n,im):out[n]=png(im)
    emit('panorama.png',clean);emit('terrain-only.png',render(data,True));emit('overview.png',overview(data,clean))
    for name,rect in data['scene']['cameras'].items():
        im=missing_markers(crop(clean,rect),data,rect);x,y=data['scene']['camera_actor_feet'][name];shared.actor_at(im,data['actor'],data['anchor'],[x-rect[0],y-rect[1]]);emit('gameplay-'+name+'.png',im)
    for name,q in data['scene']['zone_reviews'].items():
        output=data['approval']['gameplay_review_outputs'][name]
        if output in out:continue  # primary camera already covers this zone byte-for-byte
        rect=q['rect_px'];im=missing_markers(crop(clean,rect),data,rect);x,y=q['actor_feet_px'];shared.actor_at(im,data['actor'],data['anchor'],[x-rect[0],y-rect[1]]);emit(output,im)
    for name,rect in data['scene']['closeups'].items():emit('closeup-'+name+'.png',missing_markers(crop(clean,rect),data,rect))
    emit('overlap-h01.png',overlap_board(data,clean));emit('qa-surfaces-collision-routes.png',qa(data,clean));emit('qa-mob-spawns.png',qa(data,clean,True));emit('modules-sheet.png',modules_board(data))
    rocks=[n for n in data['scene']['local_modules'] if n.startswith(('cliff_mass','geology_field')) or n in ['large_boulder','mountain_scree','forest_rock_transition','wet_cliff']];emit('rock-modules.png',modules_board(data,rocks));emit('qa-seams.png',seam_board(data));out['waterfall-flow.gif']=waterfall_gif(data)
    return out
