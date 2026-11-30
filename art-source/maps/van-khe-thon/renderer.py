"""Approved raster composition helpers. No Unity or historical builder imports."""
import hashlib, io, json
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageFont
ROOT=Path(__file__).resolve().parents[3]
INK='#eee8d3';DARK='#26392f'
def sha(raw):return hashlib.sha256(raw).hexdigest()

def font(size):
    return ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', size)


def label(draw, xy, text, size=24, fill=INK, bg=DARK):
    f = font(size)
    box = draw.textbbox(xy, text, font=f)
    if bg:
        draw.rectangle((box[0]-7, box[1]-5, box[2]+7, box[3]+5), fill=bg)
    draw.text(xy, text, font=f, fill=fill)


def read_actor():
    folder = ROOT/'art-source/maps/approved-inputs/player/vo-phuc'
    meta = json.loads((folder/'atlas.json').read_text())
    p = meta['poses'][0]
    x, y, w, h = p['body_rect']
    with Image.open(folder/meta['body_atlas']) as src:
        actor = src.convert('RGBA').crop((x, y, x+w, y+h))
    with Image.open(ROOT/'art-source/maps/approved-inputs/player/heads/h01-idle.png') as src:
        actor.alpha_composite(src.convert('RGBA'), tuple(p['heads']['h01']['xy']))
    if p['front_rect']:
        x, y, w, h = p['front_rect']
        with Image.open(folder/meta['front_atlas']) as src:
            actor.alpha_composite(src.convert('RGBA').crop((x, y, x+w, y+h)))
    return actor, meta['root']


def actor_at(im,actor,root,feet):
    im.alpha_composite(actor,(feet[0]-root[0],feet[1]-root[1]))


def assemble(recipe,assets,include_canopy=True):
    im=Image.new('RGBA',tuple(recipe['size_px']))
    for p in recipe['parts']:
        if p['asset']=='banyan_canopy' and not include_canopy:continue
        src=assets[p['asset']]
        if p.get('crop_px'):src=src.crop(tuple(p['crop_px']))
        x,y=p['xy_px']
        assert 0<=x<=im.width-src.width and 0<=y<=im.height-src.height, p
        im.alpha_composite(src,(x,y))
    return im


def xy(placement,scene):
    anchor=(scene['assemblies'][placement['assembly']]['anchor_px'] if 'assembly' in placement
            else placement['anchor_px'])
    return tuple(a-b for a,b in zip(placement['root_px'],anchor))


def composite_group(canvas,group,scene,assets):
    for p in sorted(scene['placements'],key=lambda p:p.get('order',0)):
        if p['layer']!=group:continue
        src=(assemble(scene['assemblies'][p['assembly']],assets,include_canopy=False)
             if 'assembly' in p else assets[p['asset']])
        canvas.alpha_composite(src,xy(p,scene))


def tile_image(p,tiles):
    im=tiles[p['tile']]
    if 'crop_height_px' in p:im=im.crop((0,0,im.width,p['crop_height_px']))
    return im


def mask_terrain(d,tiles,layers=('earth','structures')):
    im=Image.new('RGBA',(6048,1728))
    for p in d['tile_placements']:
        if p['layer'] in layers:im.alpha_composite(tile_image(p,tiles),tuple(p['xy_px']))
    return im


def decal_overlay(scene,d,tiles,assets):
    ground=mask_terrain(d,tiles,('earth',));alpha=ground.getchannel('A');safe=alpha.copy()
    for dx,dy in [(6,0),(-6,0),(0,-6),(0,24)]:
        shifted=Image.new('L',alpha.size);shifted.paste(alpha,(dx,dy));safe=ImageChops.multiply(safe,shifted)
    im=Image.new('RGBA',(6048,1728));composite_group(im,'terrain_decals',scene,assets)
    im.putalpha(ImageChops.multiply(im.getchannel('A'),safe))
    return safe,im


def in_rect(x,y,rect):
    a,b,w,h=rect;return a<=x<a+w and b<=y<b+h


def cell_module(recipe,layer,p):
    """Select a real exported module; positions and support heights never change."""
    x,y=p['xy_px'];name=p['tile']
    if layer.endswith('_lower') and name.startswith('earth_top_'):
        region=layer.removesuffix('_lower')
        seq=recipe['lower_cap_sequences'][region]
        start=1728 if region=='OV_WAREHOUSE' else 4752
        count=12 if region=='OV_WAREHOUSE' else 14
        index=(x-start)//72
        return 'lower_cap_left' if index==0 else 'lower_cap_right' if index==count-1 else f'lower_cap_{seq[index]}'
    if name.startswith('earth_middle_middle') and any(in_rect(x,y,r) for r in recipe['quiet_material_regions_px']):
        rows=[0,2,1,2,0,1,1,0]
        return f'lower_body_{(x//360+rows[(y//72)%len(rows)])%3}'
    return None


def module_xy(recipe,p):
    anchor=recipe['modules'][p['module']]['anchor_px']
    return tuple(a-b for a,b in zip(p['root_px'],anchor))


def detail_layer(recipe,d,raw,modules):
    # Clip reusable soil modules to existing opaque ground, independently of
    # actor position. Junctions may touch the cap; wide deposits protect it.
    alpha=raw.getchannel('A');safe=alpha.copy()
    for dx,dy in [(9,0),(-9,0),(0,9),(0,-9)]:
        shifted=Image.new('L',alpha.size);shifted.paste(alpha,(dx,dy))
        safe=ImageChops.multiply(safe,shifted)
    draw=ImageDraw.Draw(safe)
    # Protect every top represented by the inherited reference and local delta.
    old={'surfaces':recipe['protected_surfaces']}
    for s in old['surfaces']:
        a,b=s['x_span_px'];y=s['y_px'];draw.rectangle((a,y,b-1,y+47),fill=0)
    for s in d['surfaces']:
        g=s['geometry'];draw.rectangle((g['x_min_px'],g['y_px'],g['x_max_px']-1,g['y_px']+53),fill=0)
    groups={name:Image.new('RGBA',raw.size) for name in ['soil_detail','junction']}
    for p in recipe['placements']:
        groups[p['layer']].alpha_composite(modules[p['module']],module_xy(recipe,p))
    groups['soil_detail'].putalpha(ImageChops.multiply(groups['soil_detail'].getchannel('A'),safe))
    groups['junction'].putalpha(ImageChops.multiply(groups['junction'].getchannel('A'),alpha))
    return groups


def png(im):
    stream=io.BytesIO();im.save(stream,format='PNG');return stream.getvalue()


def actor_origin(anchor, feet):
    return feet[0]-anchor[0], feet[1]-anchor[1]


def body_rect(actor, anchor, feet):
    left, top, right, bottom = actor.getbbox()
    x, y = actor_origin(anchor, feet)
    return x+left, y+top, x+right, y+bottom


def support_query(surface, x, previous_feet_y, next_feet_y):
    """Static descending foot-segment query, NOT a movement/physics engine."""
    g = surface['geometry']
    if not g['x_min_px'] <= x < g['x_max_px']:
        return False
    if surface['collision']['kind'] not in ['one_sided_horizontal_edge', 'solid_rect']:
        raise ValueError('Unsupported probe collision kind')
    return previous_feet_y <= g['y_px'] <= next_feet_y and next_feet_y > previous_feet_y


def rectangle_overlap(a, b):
    return max(a[0], b[0]) < min(a[2], b[2]) and max(a[1], b[1]) < min(a[3], b[3])


def blocked_body(surface, box):
    """Check penetration of the two JSON primitives only; no collider from PNG."""
    c = surface['collision']; g = surface['geometry']
    if c['kind'] == 'solid_rect':
        x, y, w, h = c['rect_px']
        return rectangle_overlap(box, (x, y, x+w, y+h))
    if c['kind'] == 'one_sided_horizontal_edge':
        # Only a crossing of its top plane could matter. Body pixels far
        # below the plane are allowed, regardless of the visual soil bounds.
        return (max(box[0], g['x_min_px']) < min(box[2], g['x_max_px'])
                and box[1] < g['y_px'] < box[3])
    raise ValueError('Unsupported probe collision kind')


def board_label(im, xy, msg, size=26, color='#f7f1dc'):
    draw = ImageDraw.Draw(im)
    font = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', size)
    bounds = draw.textbbox(xy, msg, font=font)
    draw.rectangle((bounds[0]-6, bounds[1]-5, bounds[2]+6, bounds[3]+5), fill='#26392f')
    draw.text(xy, msg, font=font, fill=color)


def bridge_xy(r,p):return tuple(a-b for a,b in zip(p['root_px'],r['modules'][p['module']]['anchor_px']))


def bridge_layers(r,modules,phase):
    layers={key:Image.new('RGBA',tuple(r['dimensions_px'])) for key in ['banks','supports','water','railing_back','deck']}
    for p in r['placements']:layers[p['layer']].alpha_composite(modules[p['module']],bridge_xy(r,p))
    for x in range(3600,4032,72):
        layers['water'].alpha_composite(modules['water_base'],(x,1296))
        layers['water'].alpha_composite(modules[f'water_flow_{phase}'],(x,1296))
    return layers


def board_modules(r,modules):
    im=Image.new('RGBA',(1920,2184),DARK)
    board_label(im,(24,20),'FOREST BRIDGE & STREAM KIT — module native / anchor / layer',29)
    for i,(n,src) in enumerate(modules.items()):
        x=24+i%5*378;y=100+i//5*360
        scale=2 if src.width<=144 and src.height<=144 else 1
        if src.height*scale>240:scale=1
        im.alpha_composite(src.resize((src.width*scale,src.height*scale),Image.Resampling.NEAREST),(x,y+40))
        board_label(im,(x,y),n,21)
        board_label(im,(x,y+285),str(src.size)+' / neo '+str(r['modules'][n]['anchor_px']),16)
        board_label(im,(x,y+314),r['modules'][n]['layer']+f' / xem {scale}x',16)
    board_label(im,(24,1970),'Cột/đế liên tục xuống đáy; nước alpha144/192 để còn thấy phần ngập.',24)
    board_label(im,(24,2030),'4 frame flow riêng, mỗi frame240ms. Không collider sinh từ PNG.',24)
    return im


def gif_bytes(frames,r):
    # One palette shared by all samples; no palette shimmer or dithering.
    strip=Image.new('RGB',(frames[0].width,frames[0].height*len(frames)))
    for i,im in enumerate(frames):strip.paste(im.convert('RGB'),(0,i*im.height))
    palette=strip.quantize(colors=256,method=Image.Quantize.MEDIANCUT,dither=Image.Dither.NONE)
    samples=[im.convert('RGB').quantize(palette=palette,dither=Image.Dither.NONE) for im in frames]
    stream=io.BytesIO();samples[0].save(stream,format='GIF',save_all=True,append_images=samples[1:],
                                      duration=r['gif']['frame_ms'],loop=0,disposal=2,optimize=False)
    raw=stream.getvalue()
    with Image.open(io.BytesIO(raw)) as im:
        durations=[];disposals=[]
        for i in range(im.n_frames):im.seek(i);im.load();durations.append(im.info['duration']);disposals.append(im.disposal_method)
        assert im.n_frames==4 and durations==[240]*4 and disposals==[2]*4 and im.info['loop']==0
    return raw
