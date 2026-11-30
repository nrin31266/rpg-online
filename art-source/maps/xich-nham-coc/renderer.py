"""Map06 review compositor; approved map helpers are read-only imports."""
import hashlib, importlib.util, io, json
from pathlib import Path
from PIL import Image, ImageDraw, ImageChops

ROOT=Path(__file__).resolve().parents[3]
PACKAGE=ROOT/'art/maps/xich-nham-coc'
spec=importlib.util.spec_from_file_location('map06_approved_helpers',ROOT/'art-source/maps/bach-van-nhai/renderer.py')
old=importlib.util.module_from_spec(spec);spec.loader.exec_module(old)
shared=old.shared;read=old.read;png=old.png;text=old.text
layers=old.layers;terrain=old.terrain;layer_crop=old.layer_crop
supports=old.supports;clear=old.clear;crop=old.crop


def layers(data):
    """Exact 72px cell alpha masks; all accepted source cells were opaque.

    Removed historical tile colours were entirely replaced by the approved
    world-space fields. These masks preserve coverage without unused PNGs.
    """
    result={};origins={}
    for layer in data['layout']['visual_layers']:
        assert not layer['auto_generate_collision'] and layer['body_collider'] is None
        ps=layer['tiles'];left=min(p['xy_px'][0] for p in ps);top=min(p['xy_px'][1] for p in ps)
        right=max(p['xy_px'][0]+72 for p in ps);bottom=max(p['xy_px'][1]+72 for p in ps)
        im=Image.new('RGBA',(right-left,bottom-top));dr=ImageDraw.Draw(im)
        for p in ps:
            x,y=p['xy_px'];dr.rectangle((x-left,y-top,x-left+71,y-top+71),fill='#ffffff')
        result[layer['id']]=im;origins[layer['id']]=(left,top)
    data['layer_origins']=origins;return result

def load():
    d=read(PACKAGE/'layout.json');s=read(PACKAGE/'scene.json');a=read(PACKAGE/'approval.json')
    for n in ['layout','scene']:
        assert hashlib.sha256((PACKAGE/(n+'.json')).read_bytes()).hexdigest()==a[n+'_sha256'],n
    for p,h in s['actor']['inputs'].items():
        assert hashlib.sha256((ROOT/p).read_bytes()).hexdigest()==h,p
    actor,anchor=shared.read_actor();m=a['material']
    catalog=dict(m['catalog'],**a['shared_asset_catalog'])
    images=old.old.old.images(catalog)
    data=dict(layout=d,scene=s,approval=a,effective_asset_catalog=catalog,assets=dict(images),
              tiles={},actor=actor,anchor=anchor,mobs={},full_material=m,
              full_assets={n:images[n] for n in m['catalog']})
    for original,replacement in dict(m['asset_overrides'],**m['prop_overrides']).items():
        data['assets'][original]=images[replacement]
    for i,name in m['placement_overrides'].items():data['assets'][s['placements'][int(i)]['asset']]=images[name]
    data['layers']=layers(data)
    return data

def effective_name(data,p,index=None):
    m=data['full_material']
    return m['placement_overrides'].get(str(index)) or m['asset_overrides'].get(p['asset']) or m['prop_overrides'].get(p['asset']) or p['asset']


def put(im,data,p):
    src=data['assets'][p['asset']]
    if p.get('crop_px'):src=src.crop(tuple(p['crop_px']))
    im.alpha_composite(src,tuple(p['xy_px']))


def render(data,terrain_only=False,actors=()):
    d=data['layout'];s=data['scene'];m=data['full_material']
    im=Image.new('RGBA',tuple(d['dimensions']['native_px']),'#c7b9a1' if not terrain_only else '#96958a')
    def effective(p,index):
        name=effective_name(data,p,index);src=data['assets'][name]
        if p.get('crop_px'):src=src.crop(tuple(p['crop_px']))
        im.alpha_composite(src,tuple(p['xy_px']))
    if not terrain_only:
        for group in ['far_background','mid_background','near_background']:
            for i,p in enumerate(s['placements']):
                if p['group']==group:effective(p,i)
    for p in m['fields']:im.alpha_composite(data['full_assets'][p['asset']],tuple(p['xy_px']))
    if not terrain_only:
        for i,p in enumerate(s['placements']):
            if p['group']=='surface_props':effective(p,i)
        for p in m['extra_decor']:im.alpha_composite(data['full_assets'][p['asset']],tuple(p['xy_px']))
        import draw_modules
        draw_modules.reveal_supported_edges(im,data)
        for feet in actors:shared.actor_at(im,data['actor'],data['anchor'],feet)
    return im


def header(im,title,subtitle='REVIEW_PENDING · artwork/layout proposal · Unity runtime PENDING'):
    text(im,(24,18),title,30);text(im,(24,65),subtitle,21)
    return im


def missing_markers(im,data,rect=None):
    # Same crossed empty proxy as Map05; stagger close labels rather than
    # allowing three MISSING ART captions to overwrite each other.
    ox,oy,w,h=rect or [0,0,im.width,im.height];dr=ImageDraw.Draw(im)
    for p in data['layout']['mob_placements']:
        x,y=p['feet_px'];x-=ox;y-=oy
        if not (-30<x<w+30 and 0<y<h+100):continue
        dr.rectangle((x-30,y-139,x+30,y-1),outline='#edbc85',width=3)
        dr.line((x-30,y-139,x+30,y-1),fill='#d39d6e',width=2)
        dr.line((x+30,y-139,x-30,y-1),fill='#d39d6e',width=2)
        slot=int(p['id'].rsplit('slot',1)[1])
        label=p['group_id']+'.'+str(slot)+' MISSING ART'
        label_y=y+18+(slot-1)*28 if y<260 else y-180-(slot-1)*28
        text(im,(max(3,min(x-84,w-220)),label_y),label,16)
    return im


def overview(data,clean):
    im=missing_markers(clean.copy(),data);dr=ImageDraw.Draw(im);d=data['layout']
    for z in d['zones']:
        a,b=z['x_span_px'];dr.line((a+18,180,b-18,180),fill='#ecd6a7',width=6)
        text(im,(a+30,125),z['name'],28)
    for p in d['spawns']+d['quest_markers']:
        x,y=p['feet_px'];dr.line((x,y-240,x,y),fill='#e8d7a4',width=3)
        text(im,(max(24,min(x-100,im.width-700)),y-285),p['id'],23)
    for e in d['exits']:
        x,y,w,h=e['trigger_rect_px'];dr.rectangle((x,y,x+w-1,y+h-1),outline='#a6d0bd',width=6)
        text(im,(max(24,min(x-190,im.width-780)),y-260),e['type']+' → '+e['target_display'],26)
    return header(im,'XÍCH NHAM CỐC · MAP06 · 192×39u / PPU96',
                  '9 groups / 27 candidate slots · both mob artworks MISSING · 3 old scenery seals ≠ Q11 restored placements')


def qa(data,clean,spawn=False):
    im=missing_markers(clean.copy(),data);dr=ImageDraw.Draw(im);d=data['layout']
    if spawn:
        for q in d['safe_entries']:
            a,b=q['x_span_px'];dr.rectangle((a,150,b-1,im.height-1),outline='#a6d0bd',width=6)
            text(im,(a+12,230),q['label'],26)
        for g in d['mob_groups']:
            a,b=g['walk_region_px'];y=g['feet_y_px'];c='#d9bc87' if g['mob_id']==222 else '#9ac7bd'
            dr.line((a,y-195,b,y-195),fill=c,width=6)
            text(im,(a,y-255),f"{g['id']} · {g['active_slot_candidates']}×Lv{g['level']} · {(b-a)/96:g}u / MISSING ART",22)
        return header(im,'QA SPAWN · 12 Đoạt Mạch Tặc Lv13 / 15 Xích Nham Lực Sĩ Lv16',
                      'All counts/placements PROPOSAL · independent home/walk/leash · no normal mob in safe corridors · no NSO mob art')
    for q in d['solid_regions']:
        x,y,w,h=q['rect_px'];dr.rectangle((x,y,x+w-1,y+h-1),outline='#a59c8c',width=3)
    for q in d['surfaces']:
        a,b=q['x_span_px'];y=q['y_px'];dr.line((a,y,b-1,y),fill='#f0d287' if q['kind']=='overlap_upper' else '#9fdbbf',width=6)
    for i,(name,points) in enumerate(d['routes'].items()):
        dr.line([tuple(p) for p in points],fill=['#e6d89a','#a0c7d5','#d4acd0','#a4cead'][i%4],width=4)
    for q in d['overlap_regions']:
        x=q['sample_x'];y=q['lower_y_px'];text(im,(x-270,y+60),q['id']+' / opaque upper body; independent floors',23)
    return header(im,'QA VISUAL / SURFACE / COLLISION / RETURN ROUTES',
                  'Green=solid support · yellow=one-sided upper proposal · visual bodies never generate collision · all jumps/runtime PENDING')


def actor_crop(data,clean,rect,feet,markers=True):
    im=crop(clean,rect)
    if markers:missing_markers(im,data,rect)
    x,y=feet;shared.actor_at(im,data['actor'],data['anchor'],[x-rect[0],y-rect[1]])
    return im


def overlap_board(data,clean):
    board=Image.new('RGBA',(2592,3996),'#373d3a')
    for row,reg in enumerate(data['layout']['overlap_regions']):
        x=reg['sample_x'];low=reg['lower_y_px'];high=reg['upper_y_px'];rect=[x-648,low-1140,1296,1296]
        for col,y in enumerate([high,low]):
            im=actor_crop(data,clean,rect,[x,y],False)
            text(im,(24,24),reg['id']+(' / H01 upper' if col==0 else ' / H01 lower in opaque upper rock'),22)
            board.alpha_composite(im,(col*1296,row*1296+108))
    return header(board,'MAP06 · THREE SELECTIVE OVERLAPS · H01 NATIVE',
                  'Same X per pair. No cave, tunnel cutout, transparent rock, bridge or body collider. Static proposal only.')


def modules_board(data,names):
    cw,rh=768,900;im=Image.new('RGBA',(2304,((len(names)+2)//3)*rh+108),'#363c38')
    for i,n in enumerate(names):
        src=data['assets'][n];scale=1
        while src.width//scale>720 or src.height//scale>744:scale*=2
        view=src if scale==1 else src.resize((src.width//scale,src.height//scale),Image.Resampling.NEAREST)
        x=i%3*cw;y=i//3*rh+108;im.alpha_composite(view,(x+(cw-view.width)//2,y+24))
        text(im,(x+15,y+786),n,22);text(im,(x+15,y+825),f'{src.width}×{src.height} / '+('native' if scale==1 else f'1:{scale} NN'),20)
    return header(im,'MAP06 · ORIGINAL SANDSTONE / CANYON MODULES','Native 3px clusters · explicit anchors · no NSO pixels / no Map05 palette swap')


def anchor_board(data,r):
    out=Image.new('RGBA',(2304,1908),'#363c38')
    for i,name in enumerate(['p03_tree_0','p03_tree_1','p03_tree_2','p03_seal_0','p03_huyen_mon','H01/P00']):
        src=data['actor'] if name=='H01/P00' else data['full_assets'][name]
        anchor=data['anchor'] if name=='H01/P00' else [src.width//2,src.height]
        scale=1
        while src.width//scale>720 or src.height//scale>720:scale*=2
        view=src.resize((src.width//scale,src.height//scale),Image.Resampling.NEAREST)
        x=i%3*768+(768-view.width)//2;y=i//3*900+132
        out.alpha_composite(view,(x,y));ax=x+anchor[0]//scale;ay=y+anchor[1]//scale
        dr=ImageDraw.Draw(out);dr.line((ax-15,ay,ax+15,ay),fill='#e3a369',width=2);dr.line((ax,ay-12,ax,ay+12),fill='#e3a369',width=2)
        r.text(out,(i%3*768+18,i//3*900+894),name+f' / 1:{scale} NN / anchor {anchor}',20)
    return r.header(out,'NATIVE ROOT / ANCHOR QA','Cross = declared root; H01 stays native, environment reductions labeled. No sprite/functional root moved.')

def current_reviews(data,clean):
    import draw_modules
    import sys
    r=sys.modules[__name__];out={}
    out['qa-seams-anchor.png']=png(anchor_board(data,r))
    # Three monuments: original functional coordinates, native crop and H01.
    sealboard=Image.new('RGBA',(2880,864),'#303a36')
    for i,q in enumerate(data['layout']['quest_markers'][:3]):
        x,y=q['feet_px'];rect=[x-480,y-648,960,756]
        panel=r.actor_crop(data,clean,rect,[x+192,y],False);r.text(panel,(18,18),q['id']+' / SCENERY ONLY',22)
        sealboard.alpha_composite(panel,(i*960,108))
    out['three-seals.png']=r.png(r.header(sealboard,'THREE OLD SEALS / NATIVE','No restoration objective, activation, light effect or added monument. Q11 placement/endpoint remain OPEN.'))
    names=list(data['full_assets']);view=dict(data,assets=data['full_assets'])
    for filename,selected,title in [('modules.png',names,'FINAL POLISH03 / CURRENT VISUAL MODULES'),
        ('modules-scenery.png',[n for n in names if any(k in n for k in ['tree','grass','shrub','seal'])],'DRY WOOD / VEGETATION / OLD SEALS')]:
        im=r.modules_board(view,selected);im.paste('#363c38',(0,0,im.width,108));r.header(im,title,'Original Pixel/Pillow modules; native size or labeled NN reduction; no copied NSO pixels.');out[filename]=r.png(im)
    # Geometry/safe zone QA reuses the current rendered scene, immutable data.
    qa=r.qa(data,clean,True);qa.paste('#303a36',(0,0,qa.width,108));r.header(qa,'SAFEANCHOR / WEST 8u / PRE-GATE 8.25u','Unchanged supported route, no proposed spawn/patrol in safety strips; decoration has no collision.');out['qa-safeanchor-gate.png']=r.png(qa)
    # Five independent joins, deliberately cropped to the visible rock band.
    seams=Image.new('RGBA',(1920,2160),'#303a36')
    for i in range(5):
        rect=(3072*(i+1)-192,0,384,3744);expected=draw_modules.field(data,r,rect)
        joined=Image.new('RGBA',(384,3744));joined.alpha_composite(data['full_assets'][f'p03_field_{i}'].crop((2880,0,3072,3744)))
        joined.alpha_composite(data['full_assets'][f'p03_field_{i+1}'].crop((0,0,192,3744)),(192,0))
        assert joined.tobytes()==expected.tobytes(),('Polish03 world seam',i)
        seams.alpha_composite(joined.crop((0,1728,384,3744)),(i*384,108))
        ImageDraw.Draw(seams).line((i*384+192,110,i*384+192,140),fill='#d6c497',width=3)
    out['qa-seams.png']=r.png(r.header(seams,'FINAL POLISH03 / FIVE EXACT RGBA MODULE JOINS','Native strips y1728–3744. Independent reconstruction, no painted fixes.'))
    return out


def outputs(data):
    clean=render(data);out={}
    out['panorama.png']=png(clean);out['terrain-only.png']=png(render(data,True))
    out['overview.png']=png(overview(data,clean))
    for name,q in data['scene']['cameras'].items():out['gameplay-'+name+'.png']=png(actor_crop(data,clean,q['rect_px'],q['actor_feet_px']))
    for name,q in data['scene']['zone_reviews'].items():out['gameplay-zone-'+name+'.png']=png(actor_crop(data,clean,q['rect_px'],q['actor_feet_px']))
    for name,q in data['scene']['closeups'].items():out['closeup-'+name+'.png']=png(actor_crop(data,clean,q['rect_px'],q['actor_feet_px']))
    out['overlap-h01.png']=png(overlap_board(data,clean))
    out['qa-surfaces-collision-routes.png']=png(qa(data,clean))
    out['qa-spawn-safeanchor.png']=png(qa(data,clean,True))
    out.update(current_reviews(data,clean))
    return out
