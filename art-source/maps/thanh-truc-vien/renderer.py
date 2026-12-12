"""Map02 composition using approved Map01 assembly/actor/support helpers read-only."""
import hashlib,importlib.util,io,json
from pathlib import Path
from PIL import Image,ImageChops,ImageDraw
ROOT=Path(__file__).resolve().parents[3]
spec=importlib.util.spec_from_file_location('approved_map01_raster_helpers',ROOT/'art-source/maps/van-khe-thon/renderer.py')
shared=importlib.util.module_from_spec(spec);spec.loader.exec_module(shared)
PACKAGE=ROOT/'art/maps/thanh-truc-vien'

def sha(raw):return hashlib.sha256(raw).hexdigest()
def png(im):
    stream=io.BytesIO();im.save(stream,format='PNG');return stream.getvalue()
def read(path):return json.loads(path.read_text())
def images(catalog):
    out={}
    for name,rec in catalog.items():
        raw=(ROOT/rec['path']).read_bytes();assert sha(raw)==rec['sha256'],('changed input',rec['path'])
        with Image.open(io.BytesIO(raw)) as im:
            im.load();assert im.mode=='RGBA' and list(im.size)==rec['size_px'],name
            out[name]=im.copy()
    return out

def load():
    layout=read(PACKAGE/'layout.json');scene=read(PACKAGE/'scene.json')
    assets=images(scene['asset_catalog'])
    tiles=images(layout['tile_catalog'])
    for path,h in scene['actor']['inputs'].items():assert sha((ROOT/path).read_bytes())==h,path
    actor,anchor=shared.read_actor();dummy=images({'dummy':scene['dummy']})['dummy']
    return dict(layout=layout,scene=scene,assets=assets,tiles=tiles,actor=actor,anchor=anchor,dummy=dummy)

def layers(data):
    d=data['layout'];result={}
    for layer in d['visual_layers']:
        im=Image.new('RGBA',tuple(d['dimensions']['native_px']))
        assert layer['auto_generate_collision'] is False and layer['body_collider'] is None
        for p in layer['tiles']:
            source=data['assets'][p['module']] if p['module'] else data['tiles'][p['tile']]
            im.alpha_composite(source,tuple(p['xy_px']))
        result[layer['id']]=im
    return result

def terrain(data,raw_layers=None):
    d=data['layout'];raw_layers=raw_layers or layers(data)
    im=Image.new('RGBA',tuple(d['dimensions']['native_px']))
    for layer in sorted(d['visual_layers'],key=lambda p:p['sort_order']):im.alpha_composite(raw_layers[layer['id']])
    return im

def material_detail(data,ground):
    # Same clipped-module approach as Map01, with all playable top rows protected.
    safe=ground.getchannel('A').copy()
    for dx,dy in [(9,0),(-9,0),(0,9),(0,-9)]:
        shifted=Image.new('L',safe.size);shifted.paste(ground.getchannel('A'),(dx,dy));safe=ImageChops.multiply(safe,shifted)
    draw=ImageDraw.Draw(safe)
    for s in data['layout']['surfaces']:
        a,b=s['x_span_px'];y=s['y_px'];draw.rectangle((a,y,b-1,y+47),fill=0)
    im=Image.new('RGBA',ground.size)
    for p in data['scene']['material_placements']:im.alpha_composite(data['assets'][p['asset']],tuple(p['xy_px']))
    im.putalpha(ImageChops.multiply(im.getchannel('A'),safe));return im

def render(data,raw_layers=None,actors=(),terrain_only=False):
    d=data['layout'];scene=data['scene'];assets=data['assets'];tiles=data['tiles']
    ground=terrain(data,raw_layers)
    im=Image.new('RGBA',ground.size,(0,0,0,0) if terrain_only else '#c0ccbb')
    if not terrain_only:
        for group in ['far_background','mid_background','architecture_back','props_back','structure_back']:
            shared.composite_group(im,group,scene,assets)
    im.alpha_composite(ground);im.alpha_composite(material_detail(data,ground))
    detail=Image.new('RGBA',ground.size)
    for p in scene.get('ground_details',[]):detail.alpha_composite(assets[p['asset']],tuple(p['xy_px']))
    detail.putalpha(ImageChops.multiply(detail.getchannel('A'),ground.getchannel('A')));im.alpha_composite(detail)
    for p in d['wood_tiles']:im.alpha_composite(tiles[p['tile']],tuple(p['xy_px']))
    if not terrain_only:
        for p in scene['scenery']:im.alpha_composite(tiles[p['asset']],tuple(a-b for a,b in zip(p['feet_px'],p['anchor_px'])))
        shared.composite_group(im,'path_props',scene,assets)
        for slot in d['dummy_placements']:
            shared.actor_at(im,data['dummy'],scene['dummy']['anchor_px'],slot['feet_px'])
        for feet in actors:shared.actor_at(im,data['actor'],data['anchor'],feet)
    return im

def crop(im,rect):
    x,y,w,h=rect;return im.crop((x,y,x+w,y+h))
def text(im,xy,s,size=24,color='#eee8d3'):
    shared.label(ImageDraw.Draw(im),xy,s,size,color)

def marker_view(data,clean,qa=False):
    im=clean.copy();draw=ImageDraw.Draw(im);d=data['layout']
    for zone in d['zones']:
        x,y,w,h=zone['bounds_px'];draw.rectangle((x,y,x+w-1,y+h-1),outline='#d2b773',width=3)
        text(im,(x+12,max(60,y-45)),zone['name'],27)
    for p in d['npc_markers']:
        x,y=p['feet_px'];draw.line((x,y-150,x,y),fill='#78d1ba',width=4);text(im,(x-80,y-210),p['name']+' / '+p['class_role'],22)
    for p in d['quest_markers']:
        x,y=p['feet_px'];draw.ellipse((x-9,y-9,x+9,y+9),fill='#e1c568');text(im,(x-48,y+30),p['id'],18)
    for i,p in enumerate(d['dummy_placements']):text(im,(p['feet_px'][0]-45,p['feet_px'][1]-150),f'Bù Nhìn {i+1}',18)
    for p in d['exits']:
        x,y,w,h=p['trigger_rect_px'];draw.rectangle((x,y,x+w-1,y+h-1),outline='#e99d76',width=4);text(im,(x-300,y-50),'EdgeExit → Vân Khê',20)
    colors={'q2_outbound':'#e3b650','q2_return':'#56b9b1','hall_lower_return':'#c59fc6'}
    for name,pts in d['routes'].items():draw.line([tuple(p) for p in pts],fill=colors[name],width=4)
    if qa:
        for p in d['solid_regions']:
            x,y,w,h=p['rect_px'];draw.rectangle((x,y,x+w-1,y+h-1),outline='#af9b77',width=3)
        for p in d['surfaces']:
            a,b=p['x_span_px'];y=p['y_px'];draw.line((a,y,b-1,y),fill='#7ed2ad' if p['kind']=='overlap_surface' else '#edbf73',width=5)
        for p in d['one_way_structures']:
            x,y,w,h=p['rect_px'];draw.line((x,y,x+w-1,y),fill='#e98cb4',width=6)
        for p in d['overlap_regions']:
            a,b=p['columns'];draw.rectangle((a*72,min(q['y_px'] for q in p['upper_profile']),b*72-1,2015),outline='#69cbd2',width=3)
        for p in data['scene']['placements']:
            if p['layer']=='path_props':
                x,y=p['root_px'];draw.ellipse((x-12,y-12,x+12,y+12),outline='#eac47d',width=4)
                text(im,(x-130,y+45),p['route_reference']+' / biển decor',18)
    text(im,(24,18),'THANH TRÚC VIỆN / APPROVED_ARTWORK / vàng: Q2 tới — xanh: đường về — tím: nhánh sân phụ',27)
    if qa:text(im,(24,64),'Solid rect + upper edges tách khỏi visual / optional wood hồng / mọi movement-camera Unity PENDING',25)
    return im

def module_board(data):
    names=data['scene']['local_modules'];out=Image.new('RGBA',(2160,132+((len(names)+4)//5)*420),'#26392f')
    text(out,(24,20),'THANH TRÚC VIỆN — module đã duyệt / không chứa tile NSO',30)
    for i,name in enumerate(names):
        im=data['assets'][name];x=24+i%5*432;y=90+i//5*420
        scale=1
        while im.width*scale>384 or im.height*scale>288:scale/=2
        view=im if scale==1 else im.resize((int(im.width*scale),int(im.height*scale)),Image.Resampling.NEAREST)
        out.alpha_composite(view,(x,y+32));text(out,(x,y),name,20)
        text(out,(x,y+335),str(im.size)+' / neo '+str(data['scene']['asset_catalog'][name]['anchor_px']),16)
        text(out,(x,y+364),f'view {scale}x / PNG native, RGBA',16)
    return out

def overlap_board(data,clean):
    out=Image.new('RGBA',(2592,2304),'#26392f')
    for row,region in enumerate(data['layout']['overlap_regions']):
        x=region['sample_x'];top=next(p['y_px'] for p in region['upper_profile'] if p['x_span_px'][0]<=x<p['x_span_px'][1]);low=region['lower_y_px']
        rect=[max(0,x-648),max(0,low-1008),1296,1080]
        for col,(title,feet) in enumerate([('H01 trên mặt cỏ', [x,top]),('H01 trong hình thân đất trên', [x,low])]):
            panel=crop(clean,rect);draw=ImageDraw.Draw(panel)
            for profile,color in [(region['upper_profile'],'#6ac9c3'),(region['lower_profile'],'#e6b66c')]:
                for p in profile:
                    a,b=p['x_span_px'];y=p['y_px'];draw.line((a-rect[0],y-rect[1],b-rect[0]-1,y-rect[1]),fill=color,width=3)
            shared.actor_at(panel,data['actor'],data['anchor'],[feet[0]-rect[0],feet[1]-rect[1]])
            out.alpha_composite(panel,(col*1296,row*1152+72));text(out,(col*1296+24,row*1152+20),region['id']+' — '+title,23)
            text(out,(col*1296+24,row*1152+48),'Xanh: upper edge / vàng: lower solid / thân upper không có body collider',16)
    return out
