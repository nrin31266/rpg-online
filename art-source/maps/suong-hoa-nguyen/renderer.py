"""Map03: exact shared PNGs, authored cells and independent collision proposals."""
import importlib.util,io,json,hashlib
from pathlib import Path
from PIL import Image,ImageDraw,ImageOps,ImageChops
ROOT=Path(__file__).resolve().parents[3];PACKAGE=ROOT/'art/maps/suong-hoa-nguyen'
spec=importlib.util.spec_from_file_location('approved_academy_readonly',ROOT/'art-source/maps/thanh-truc-vien/renderer.py')
old=importlib.util.module_from_spec(spec);spec.loader.exec_module(old)
shared=old.shared;png=old.png;read=old.read;text=old.text

def supports(d,feet):
    x,y=feet;return any(s['y_px']==y and s['x_span_px'][0]<=x<s['x_span_px'][1] for s in d['surfaces'])
def clear(d,feet):
    x,y=feet;body=(x-30,y-139,x+30,y)
    return not any(shared.rectangle_overlap(body,(a,b,a+w,b+h)) for p in d['solid_regions'] for a,b,w,h in [p['rect_px']])
def load():
    d=read(PACKAGE/'layout.json');s=read(PACKAGE/'scene.json')
    for p,h in s['actor']['inputs'].items():assert hashlib.sha256((ROOT/p).read_bytes()).hexdigest()==h,p
    actor,anchor=shared.read_actor()
    data=dict(layout=d,scene=s,assets=old.images(s['asset_catalog']),tiles=old.images(d['tile_catalog']),actor=actor,anchor=anchor,mobs=old.images(s['mobs']))
    data['layers']=old.layers(data);return data

def put(im,data,p):
    src=data['assets'][p['asset']]
    if p.get('crop_px'):src=src.crop(tuple(p['crop_px']))
    im.alpha_composite(src,tuple(p['xy_px']))
def render(data,terrain_only=False,actors=(),water_frame=0,show_mobs=True):
    d=data['layout'];s=data['scene'];size=tuple(d['dimensions']['native_px'])
    im=Image.new('RGBA',size,'#bac8ba' if not terrain_only else '#68776a')
    if not terrain_only:
        for group in ['far_background','mid_background']:
            for p in s['placements']:
                if p['group']==group:put(im,data,p)
        x,y,w,h=d['water']['bounds_px']
        water=Image.new('RGBA',(w,h))
        for xx in range(0,w,72):
            water.alpha_composite(data['assets']['water_base'],(xx,0));water.alpha_composite(data['assets']['water_flow_'+str(water_frame)],(xx,0))
        mask=Image.new('L',(w,h));ImageDraw.Draw(mask).polygon([(a-x,b-y) for a,b in d['water']['visual_mask_polygon_px']],fill=255)
        water.putalpha(ImageChops.multiply(water.getchannel('A'),mask));im.alpha_composite(water,(x,y))
        for p in s['placements']:
            if p['group']=='creek_bank':put(im,data,p)
    ground=old.terrain(data,data['layers']);im.alpha_composite(ground)
    if not terrain_only:
        im.alpha_composite(old.material_detail(data,ground))
    # Lower lips follow the visible lower floor; decorative, never a second collision source.
    for p in s['ground_details']:put(im,data,p)
    if not terrain_only:
        for p in s['scenery']:shared.actor_at(im,data['tiles'][p['asset']],p['anchor_px'],p['feet_px'])
        for p in s['placements']:
            if p['group']=='surface_props':put(im,data,p)
        if show_mobs:
            for p in d['mob_placements']:
                sprite=data['mobs'][str(p['mob_id'])]
                if p['facing']=='left':sprite=ImageOps.mirror(sprite)
                shared.actor_at(im,sprite,s['mobs'][str(p['mob_id'])]['anchor_px'],p['feet_px'])
        for feet in actors:shared.actor_at(im,data['actor'],data['anchor'],feet)
    return im

def crop(im,rect):
    x,y,w,h=rect;return im.crop((x,y,x+w,y+h))
# Frozen captions reproduce the accepted review raster. approval.json owns status.
def header(im,title,subtitle='REVIEW_PENDING · Python preview / Unity pending'):
    text(im,(24,18),title,30);text(im,(24,66),subtitle,21);return im

def qa(data,clean,spawn=False):
    im=clean.copy();draw=ImageDraw.Draw(im);d=data['layout']
    if spawn:
        a,b=d['safe_entry']['x_span_px'];draw.rectangle((a,1200,b,1800),outline='#e7ddac',width=9)
        text(im,(30,1230),'SAFE 8u / 768px / PPU96',27)
        for g in d['mob_groups']:
            a,b=g['walk_region_px'];y=g['feet_y_px'];draw.line((a,y-168,b,y-168),fill='#f3b36c',width=6)
            draw.line((a,y-186,a,y-150),fill='#f3b36c',width=6);draw.line((b,y-186,b,y-150),fill='#f3b36c',width=6)
            text(im,(a,y-231),f"{g['id']} · {g['active_slot_candidates']}×{g['mob_id']} Lv{g['level']} · Walk {(b-a)/96:g}u",24)
            for p in [p for p in d['mob_placements'] if p['group_id']==g['id']]:
                x,y=p['feet_px'];draw.ellipse((x-12,y-12,x+12,y+12),outline='#f3e6c5',width=3)
        header(im,'QA SPAWN · 10 candidate groups / 6 Nấm +12 Sói','Safe strip → earliest WalkRegion: 7u gap > local detect6u; live AI/LoS/aggro still pending')
    else:
        # Solid boxes are below base floors only, never inferred from upper soil alpha.
        for q in d['solid_regions']:
            x,y,w,h=q['rect_px'];draw.rectangle((x,y,x+w-1,y+h-1),outline='#c18d6e',width=3)
        for s in d['surfaces']:
            a,b=s['x_span_px'];y=s['y_px'];draw.line((a,y,b-1,y),fill='#e7c35d' if s['kind']=='overlap_edge_proposal' else '#a5e4b5',width=6)
        for reg in d['overlap_regions']:
            a,b=reg['lower_profile'][0]['x_span_px'];draw.rectangle((a,1008,b,1656),outline='#a9d1de',width=6)
            text(im,(a+24,1020),reg['id']+' upper edges / opaque soil / independent low floor',24)
        for link in d['route_links']:
            a,b=link['a_px'],link['b_px'];draw.line((*a,*b),fill='#e7ddbb' if link['action']=='walk' else '#cf96b0',width=3)
        header(im,'QA SURFACE / COLLISION / RETURN ROUTES','Green: base solid top · gold: upper one-sided edge PROPOSAL · pink: Jump/Fall pending · NO collider from soil PNG')
    return im

def overview(data,clean):
    im=clean.copy();draw=ImageDraw.Draw(im);d=data['layout']
    for z in d['zones']:
        a,b=z['x_span_px'];draw.line((a+12,180,b-12,180),fill='#e5d6a6',width=6);text(im,(a+18,126),z['name'],30)
    for p in d['spawns']+d['quest_markers']:
        x,y=p['feet_px'];draw.line((x,y-230,x,y),fill='#eee1a7',width=3);text(im,(max(12,min(x-90,im.width-600)),y-280),p['id'],24)
    for p in d['exits']:
        x,y,w,h=p['trigger_rect_px'];draw.rectangle((x,y,x+w-1,y+h-1),outline='#e3aaab',width=6)
        text(im,(max(12,min(x-240,im.width-700)),y-360),'EdgeExit → '+p['target_display'],27)
    return header(im,'SƯƠNG HOA NGUYÊN · MAP03 · POLISH03 / REVIEW_PENDING','184×28 cells · 13248×2016px · 138×21u · 10 groups / 18 candidate mobs · Q4/Q5 farm / Q6 gate')

def overlap_board(data,clean):
    board=Image.new('RGBA',(2592,2304),'#26392f')
    for row,reg in enumerate(data['layout']['overlap_regions']):
        x=reg['sample_x'];low=reg['lower_y_px'];high=next(s['y_px'] for s in reg['upper_profile'] if s['x_span_px'][0]<=x<s['x_span_px'][1])
        rect=[x-648,600,1296,1080]
        for col,y in enumerate([high,low]):
            piece=crop(clean,rect);shared.actor_at(piece,data['actor'],data['anchor'],[648,y-600]);board.alpha_composite(piece,(col*1296,row*1152))
            text(board,(col*1296+24,row*1152+24),f"{reg['id']} / H01 {'UPPER' if col==0 else 'LOWER IN OPAQUE UPPER SOIL'} / native",24)
    text(board,(24,2250),'Same X, separate surfaces. No hole / no cave / no soil-body collider. Edge policy PROPOSAL, Unity pending.',24)
    return board

def module_board(data):
    names=data['scene']['local_modules'];W,H=2160,((len(names)+4)//5)*648+108;im=Image.new('RGBA',(W,H),'#26392f')
    for i,n in enumerate(names):
        x=(i%5)*432;y=(i//5)*648+90;src=data['assets'][n];scale=1
        while src.width//scale>408 or src.height//scale>540:scale*=2
        view=src if scale==1 else src.resize((src.width//scale,src.height//scale),Image.Resampling.NEAREST)
        im.alpha_composite(view,(x+(432-view.width)//2,y+24))
        text(im,(x+12,y+576),n,18);text(im,(x+12,y+606),f'{src.width}×{src.height} / '+('native' if scale==1 else f'1/{scale} NN'),16)
    return header(im,f'MAP03 · POLISH03 · {len(names)} LOCAL MODULES','Native 3px clusters · Forest family · no NSO pixels / no recolor')


def stream_gif(data,clean):
    # Four renders from the same recipe; paired shore masks the original water PNGs.
    # A fixed shared palette prevents whole-scene quantization flicker.
    rect=[1944,1224,1440,720];frames=[]
    for i in range(4):frames.append(crop(clean if i==0 else render(data,water_frame=i),rect).convert('RGB'))
    strip=Image.new('RGB',(1440,720*4))
    for i,f in enumerate(frames):strip.paste(f,(0,720*i))
    palette=strip.quantize(colors=256,method=Image.Quantize.MEDIANCUT)
    indexed=[f.quantize(palette=palette,dither=Image.Dither.NONE) for f in frames]
    out=io.BytesIO();indexed[0].save(out,format='GIF',save_all=True,append_images=indexed[1:],duration=240,loop=0,disposal=2,optimize=False);return out.getvalue()



def outputs(data):
    clean=render(data);out={}
    def emit(name,im):out[name]=png(im)
    emit('panorama.png',clean);emit('terrain-only.png',render(data,True));emit('overview.png',overview(data,clean))
    for name,rect in data['scene']['cameras'].items():
        im=crop(clean,rect);x,y=data['scene']['camera_actor_feet'][name];shared.actor_at(im,data['actor'],data['anchor'],[x-rect[0],y-rect[1]]);emit('gameplay-'+name+'.png',im)
    for name,rect in data['scene']['closeups'].items():emit('closeup-'+name+'.png',crop(clean,rect))
    emit('overlap-h01.png',overlap_board(data,clean));emit('qa-surfaces-collision-routes.png',qa(data,clean));emit('qa-mob-spawns.png',qa(data,clean,True));emit('modules-sheet.png',module_board(data));out['stream-flow.gif']=stream_gif(data,clean)
    return out
