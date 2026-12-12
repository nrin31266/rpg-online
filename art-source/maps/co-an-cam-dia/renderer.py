"""Map07 modular raster review. Shared accepted helpers are read-only imports."""
import hashlib,importlib.util,io,json,sys
from pathlib import Path
from PIL import Image,ImageDraw
ROOT=Path(__file__).resolve().parents[3];PACKAGE=ROOT/'art/maps/co-an-cam-dia'
spec=importlib.util.spec_from_file_location('map07_accepted_helpers',ROOT/'art-source/maps/xich-nham-coc/renderer.py')
old=importlib.util.module_from_spec(spec);spec.loader.exec_module(old)
shared=old.shared;read=old.read;png=old.png;text=old.text
REVIEW_STATUS='APPROVED_ARTWORK'
layers=old.layers;layer_crop=old.layer_crop;supports=old.supports;clear=old.clear;crop=old.crop

def prepare(d,s):
    for p,h in s['actor']['inputs'].items():assert hashlib.sha256((ROOT/p).read_bytes()).hexdigest()==h,p
    actor,anchor=shared.read_actor();data=dict(layout=d,scene=s,actor=actor,anchor=anchor,assets={},mobs={})
    data['layers']=layers(data);return data

def load():
    approval=read(PACKAGE/'approval.json')
    for name in ['layout','scene']:assert hashlib.sha256((PACKAGE/(name+'.json')).read_bytes()).hexdigest()==approval[name+'_sha256']
    d=read(PACKAGE/'layout.json');s=read(PACKAGE/'scene.json');data=prepare(d,s)
    for n,rec in s['asset_catalog'].items():
        raw=(ROOT/rec['path']).read_bytes();assert hashlib.sha256(raw).hexdigest()==rec['sha256'],n
        with Image.open(io.BytesIO(raw)) as im:im.load();assert im.mode=='RGBA' and list(im.size)==rec['size_px'];data['assets'][n]=im.copy()
    data['approval']=approval
    return data

def render(data,terrain_only=False,actors=(),layer=None):
    import draw_modules
    im=Image.new('RGBA',tuple(data['layout']['dimensions']['native_px']),'#b8c2bb' if not terrain_only else '#919d97')
    for group in data['scene'].get('environment',{}).get('render_groups',['far','mid','terrain_fields','architecture','scenery']):
        if terrain_only and group not in ['terrain_fields']:continue
        if layer and group!=layer:continue
        for p in data['scene']['placements']:
            if p['group']==group:im.alpha_composite(data['assets'][p['asset']],tuple(p['xy_px']))
    # Fine surface caps are the existing authored surfaces, not extra geometry.
    if not layer:
        for i in range(6):
            x=i*3072;w=min(3072,18144-x);
            cap=draw_modules.caps(data,(x,0,w,4032))
            im.alpha_composite(cap,(x,0))
    for feet in actors:shared.actor_at(im,data['actor'],data['anchor'],feet)
    return im

def header(im,title,subtitle='SAMPLE_REVIEW_PENDING / artwork + gameplay proposal / Unity runtime PENDING'):
    if subtitle.startswith('SAMPLE_REVIEW_PENDING'):subtitle=subtitle.replace('SAMPLE_REVIEW_PENDING',REVIEW_STATUS,1)
    text(im,(24,16),title,28);text(im,(24,60),subtitle,20);return im

def actor_crop(data,clean,rect,feet,markers=True):
    im=crop(clean,rect)
    if markers:missing_markers(im,data,rect)
    shared.actor_at(im,data['actor'],data['anchor'],[feet[0]-rect[0],feet[1]-rect[1]])
    return im

def missing_markers(im,data,rect=None):
    x0,y0,w,h=rect or [0,0,im.width,im.height];dr=ImageDraw.Draw(im)
    for p in data['layout']['mob_placements']:
        x,y=p['feet_px'];x-=x0;y-=y0
        if not(-30<x<w+30 and 0<y<h+180):continue
        dr.rectangle((x-30,y-139,x+30,y-1),outline='#dabd84',width=3)
        dr.line((x-30,y-139,x+30,y-1),fill='#dabd84',width=2);dr.line((x+30,y-139,x-30,y-1),fill='#dabd84',width=2)
        text(im,(max(0,min(w-240,x-100)),y+12),p['id']+' MISSING ART',16)
    b=data['layout']['boss'];x,y=b['feet_px'];x-=x0;y-=y0
    if -240<x<w+240 and 0<y<h+400:
        dr.line((x-84,y-100,x+84,y-100),fill='#d0b291',width=4);dr.line((x,y-184,x,y-16),fill='#d0b291',width=4)
        text(im,(max(0,min(w-820,x-350)),y-260),'Huyền Nham Cự Thú Lv20 / MISSING ART · rig/scale OPEN',20)
    return im

def qa(data,clean,kind='surface'):
    im=clean.copy();dr=ImageDraw.Draw(im);d=data['layout']
    if kind=='spawn':
        missing_markers(im,data)
        for g in d['mob_groups']:
            a,b=g['walk_region_px'];y=g['feet_y_px'];dr.line((a,y-204,b,y-204),fill='#e2c18f',width=5);text(im,(a,y-248),g['id']+' / '+g['name']+f" Lv{g['level']} / {g['active_slot_candidates']} candidates",21)
        bx,by=d['boss']['combat_area']['center_px'];rr=1440;dr.ellipse((bx-rr,by-rr,bx+rr,by+rr),outline='#d5a87b',width=6)
        dr.rectangle((13968,1050,18143,3960),outline='#b4cbc0',width=5)
        dr.rectangle((0,108,767,4031),outline='#a4cfb7',width=6);text(im,(24,2400),'SafeAnchor / 8u NO NORMAL SPAWN',24)
        return header(im,'QA SPAWN / 4 Lực Sĩ + 16 Đao Vệ + ONE shared Boss','Normal exclusion includes patrol bounds and 15u TEST circle; no normal mobs at or beyond boss approach. All placements PROPOSAL.')
    if kind=='layer':
        for i,q in enumerate(d['overlap_regions']):
            x=q['sample_x'];lo=q['lower_y_px'];hi=q['upper_y_px'];dr.rectangle((x-600,hi,x+600,lo+480),outline='#e0bd85',width=7)
            text(im,(x-600,hi-96),q['id']+' opaque foundation / separate floors / actor front',23)
        return header(im,'QA VISUAL LAYERS / OPAQUE OVERLAP BODIES','far → mid → natural/foundation fields → architecture → scenery → declared support lips → H01. No automatic body collision.')
    for q in d['solid_regions']:
        x,y,w,h=q['rect_px'];dr.rectangle((x,y,x+w-1,y+h-1),outline='#72988d',width=3)
    for s in d['surfaces']:
        a,b=s['x_span_px'];y=s['y_px'];dr.line((a,y,b-1,y),fill='#dfbd7d' if s['kind']=='overlap_upper' else '#a5d6bd',width=5)
    for i,(n,points) in enumerate(d['routes'].items()):dr.line([tuple(p) for p in points],fill=['#c7debb','#c3b2dc','#d4ba85'][i],width=4)
    return header(im,'QA SURFACE / COLLISION PROPOSAL / RETURN ROUTES','Green=solid top; ochre=independent upper edge proposal; no cave. Orthogonal72px steps; Jump/Fall, LoS and camera must be tested in Unity.')

def overlap_board(data,clean):
    im=Image.new('RGBA',(2592,2700),'#2d3e42')
    for row,q in enumerate(data['layout']['overlap_regions']):
        x=q['sample_x'];lo=q['lower_y_px'];rect=[x-648,lo-1080,1296,1296]
        for col,y in enumerate([q['upper_y_px'],lo]):
            v=actor_crop(data,clean,rect,[x,y],False);text(v,(18,18),q['id']+(' / H01 UPPER' if not col else ' / H01 LOWER · in opaque foundation'),20)
            im.alpha_composite(v,(col*1296,row*1296+108))
    return header(im,'TWO SELECTIVE OVERLAPS / SAME X / H01 NATIVE','Visual body stays filled. Independent low solid + upper surface proposal. No tunnel, platform swap, hidden character or body collider.')

def modules_board(data,names,title,anchors=False):
    im=Image.new('RGBA',(2304,((len(names)+2)//3)*804+108),'#2e3c40')
    for i,n in enumerate(names):
        src=data['assets'][n];scale=1
        while src.width//scale>720 or src.height//scale>660:scale*=2
        view=src.resize((src.width//scale,src.height//scale),Image.Resampling.NEAREST)
        x=i%3*768+(768-view.width)//2;y=i//3*804+120;im.alpha_composite(view,(x,y))
        if anchors:
            ax=x+src.width//2//scale;ay=y+src.height//scale;dr=ImageDraw.Draw(im);dr.line((ax-15,ay,ax+15,ay),fill='#d7aa7f',width=2);dr.line((ax,ay-12,ax,ay+12),fill='#d7aa7f',width=2)
        text(im,(i%3*768+12,i//3*804+828),n,20);text(im,(i%3*768+12,i//3*804+858),f'{src.width}×{src.height} / 1:{scale} NN / bottom-center',17)
    return header(im,title,'Original HL recipes; native3px clusters. Reductions labeled. No panorama-as-input or NSO bitmap reuse.')



def outputs(data,clean=None):
    import draw_modules
    global REVIEW_STATUS
    REVIEW_STATUS=data['approval']['status']
    clean=clean if clean is not None else render(data);out={'panorama.png':png(clean),'terrain-only.png':png(render(data,True))}
    overview=missing_markers(clean.copy(),data);dr=ImageDraw.Draw(overview)
    for z in data['layout']['zones']:
        a,b=z['x_span_px'];dr.line((a+15,160,b-15,160),fill='#d4c399',width=5);text(overview,(a+24,108),z['name'],26)
    for q in data['layout']['spawns']+data['layout']['quest_markers']:
        x,y=q['feet_px'];text(overview,(max(18,x-200),y-380),q['id'],25)
    text(overview,(24,2100),'SpecialGate → Xích Nham Cốc / Q11Completed / interaction OPEN',24)
    out['overview.png']=png(header(overview,'CỔ ẤN CẤM ĐỊA / ANCIENT / 189×42u / PPU96','8 normal groups /20 candidates +1 shared Boss. All mob art MISSING. Q11 access, Q12 Lv20; no boss arena gate.'))
    for name,q in data['scene']['cameras'].items():out['gameplay-'+name+'.png']=png(actor_crop(data,clean,q['rect_px'],q['actor_feet_px']))
    for name,q in data['scene']['zone_reviews'].items():out['gameplay-zone-'+name+'.png']=png(actor_crop(data,clean,q['rect_px'],q['actor_feet_px']))
    for name,q in data['scene']['zone_reviews'].items():
        x,y=q['actor_feet_px'];rect=[max(0,min(18144-2304,x-1152)),max(0,y-1512),2304,1728]
        out['closeup-'+name+'.png']=png(actor_crop(data,clean,rect,[x,y]))
    out['overlap-h01.png']=png(overlap_board(data,clean))
    for k in ['surface','spawn','layer']:out['qa-'+k+'.png']=png(qa(data,clean,k))
    for group,pred in [('terrain',lambda n:n.startswith(('ruins_field','rf_field'))),('architecture',lambda n:not n.startswith(('ruins_field','far_','mid_','foliage','rubble','rf_field','rf_far','rf_mid','rf_ruins','rf_grass','rf_roots','rf_debris'))),('scenery',lambda n:n.startswith(('foliage','rubble','far_','mid_','rf_far','rf_mid','rf_ruins','rf_grass','rf_roots','rf_debris')))]:
        out['modules-'+group+'.png']=png(modules_board(data,[n for n in data['assets'] if pred(n)],'MAP07 / '+group.upper()+' MODULES'))
    seams=Image.new('RGBA',(1920,2124),'#2e3c40')
    for i in range(5):
        x=(i+1)*3072;rect=(x-192,0,384,4032)
        expected=draw_modules.material(data,sys.modules[__name__],rect)
        prefix=data['scene'].get('field_prefix','ruins_field')
        joined=Image.new('RGBA',(384,4032));joined.alpha_composite(data['assets'][f'{prefix}_{i}'].crop((2880,0,3072,4032)));joined.alpha_composite(data['assets'][f'{prefix}_{i+1}'].crop((0,0,192,4032)),(192,0))
        assert joined.tobytes()==expected.tobytes(),('Independent world field seam',i)
        seams.alpha_composite(joined.crop((0,2016,384,4032)),(i*384,108))
    out['qa-seams.png']=png(header(seams,'FIVE INDEPENDENT WORLD-SPACE JOINS','Exact RGBA, native strips y2016–4032; no manual seam paint.'))
    out['qa-anchor.png']=png(modules_board(data,data['scene'].get('anchor_review_modules',['pier_base','pier_shaft_0','pier_cap','mach_an_relief','rubble_0']),'ROOT / ASSEMBLY MODULES',anchors=True))
    out.update(official_details(data,clean))
    return out


def official_details(data,clean):
    """Current artwork only; no old raster/fixture or comparison recipe."""
    out={}
    for name,names,title in [
        ('closeup-columns',['rf_column_intact','rf_column_special','rf_column_cracked'],'NATIVE STRUCTURE / WORN EDGES + PRINCIPAL BAND'),
        ('closeup-doors',['rf_door_plain','rf_door_broken','rf_door_sealed'],'DIFFERENT RECESS LEAVES / ALL SCENERY, NOT PORTALS')]:
        out[name+'.png']=png(modules_board(data,names,title,True))
    out['closeup-landmark.png']=png(actor_crop(data,clean,[15264,1512,1920,1080],[15912,2520],False))
    q=data['scene']['cameras']['east'];im=actor_crop(data,clean,q['rect_px'],q['actor_feet_px'])
    out['world-boss-h01.png']=png(header(im,'WORLD BOSS / H01 NATIVE / FLAT SHARED FLOOR','MISSING ART. Rig/scale/collider/telegraph OPEN; no runtime acceptance.'))
    im=crop(clean,(13968,0,4176,4032));missing_markers(im,data,(13968,0,4176,4032));dr=ImageDraw.Draw(im)
    dr.line((0,2520,4175,2520),fill='#c4d8ab',width=6)
    dr.ellipse((16056-13968-1440,2520-1440,16056-13968+1440,2520+1440),outline='#c9ab84',width=5)
    shared.actor_at(im,data['actor'],data['anchor'],[16056-13968,2520])
    out['qa-world-boss.png']=png(header(im,'WORLD BOSS AREA / 15u TEST / NORMAL EXCLUSION','Same floor y2520; 20 normal slots remain outside. New rear hall is scenery only. Runtime PENDING.'))
    return out
