"""Architecture preview from original modules + the immutable approved Layout02.

python3 -B art/maps/van-khe-thon-architecture/source/build.py [--verify]
Writes only inside this architecture directory. No AI, Unity, NSO or kit build.
"""
import argparse
import hashlib
import importlib.util
import io
import json
from pathlib import Path

from PIL import Image, ImageChops, ImageColor, ImageDraw

import draw as art

PACKAGE=Path(__file__).resolve().parents[1]
ROOT=PACKAGE.parents[2]
LAYOUT_SOURCE=ROOT/'art/maps/van-khe-thon-layout/source/build.py'
spec=importlib.util.spec_from_file_location('village_layout_readonly',LAYOUT_SOURCE)
layout_helper=importlib.util.module_from_spec(spec);spec.loader.exec_module(layout_helper)
INK='#eee8d3';DARK='#26372f';GOLD='#e7bd77';TEAL='#90d3bf'


def sha(data):return hashlib.sha256(data).hexdigest()


def load():
    scene=json.loads((PACKAGE/'source/scene.json').read_text())
    assert sha((ROOT/scene['layout_path']).read_bytes())==scene['layout_sha256'], 'approved layout changed'
    layout,tiles=layout_helper.load()
    assert layout['revision']==2 and layout['dimensions']['cells']==[84,24]
    return scene,layout,tiles


def text(image,xy,label,size=22,color=INK):
    layout_helper.label(ImageDraw.Draw(image),xy,label,size,color,DARK)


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


def terrain_overlay(scene,layout,tiles,assets):
    """Only RGB inside existing earth may change; never the walking silhouette.

    Protect 24px beneath every surface, 6px at walls/undersides. Shift masks use
    transparent fill (no wraparound). Decals have binary alpha, no dark holes.
    """
    ground=Image.new('RGBA',tuple(scene['dimensions_px']))
    for p in layout['layers']['solid_ground']:
        ground.alpha_composite(tiles[p['tile']],layout_helper.position(p,72))
    alpha=ground.getchannel('A');safe=alpha.copy()
    for dx,dy in [(6,0),(-6,0),(0,-6),(0,24)]:
        shifted=Image.new('L',alpha.size);shifted.paste(alpha,(dx,dy))
        safe=ImageChops.multiply(safe,shifted)
    overlay=Image.new('RGBA',ground.size)
    composite_group(overlay,'terrain_decals',scene,assets)
    overlay.putalpha(ImageChops.multiply(overlay.getchannel('A'),safe))
    return ground,safe,overlay


def environment(scene,layout,tiles,assets,actors=False,canopy=True):
    im=Image.new('RGBA',tuple(scene['dimensions_px']),art.P[scene['sky']])
    composite_group(im,'far_background',scene,assets)
    composite_group(im,'mid_background',scene,assets)
    composite_group(im,'architecture_back',scene,assets)
    composite_group(im,'props_back',scene,assets)
    for layer in layout['layer_order']:
        for p in layout['layers'][layer]:
            im.alpha_composite(tiles[p['tile']],layout_helper.position(p,72))
    if any(p['layer']=='terrain_decals' for p in scene['placements']):
        im.alpha_composite(terrain_overlay(scene,layout,tiles,assets)[2])
    composite_group(im,'signage_back',scene,assets)
    if actors:
        actor,anchor=layout_helper.read_actor()
        for feet in layout['review_views']['actor_feet_px']:
            layout_helper.actor_at(im,actor,anchor,feet)
    if canopy:
        tree=next(p for p in scene['placements'] if p['id']=='banyan')
        im.alpha_composite(assets['banyan_canopy'],xy(tree,scene))
    return im


def foreground_mask(scene,assets):
    result=Image.new('L',tuple(scene['dimensions_px']))
    p=next(p for p in scene['placements'] if p['id']=='banyan')
    result.paste(assets['banyan_canopy'].getchannel('A'),xy(p,scene))
    return result


def render_plan(scene,assets):
    """Flatten actual recipe coordinates/layers for a later importer to inspect."""
    result=[]
    for p in sorted(scene['placements'],key=lambda p:p.get('order',0)):
        x,y=xy(p,scene)
        parts=(scene['assemblies'][p['assembly']]['parts'] if 'assembly' in p
               else [{'asset':p['asset'],'xy_px':[0,0]}])
        for part in parts:
            px,py=part['xy_px'];key=part['asset']
            result.append({'placement':p['id'],'asset':key,'world_xy_px':[x+px,y+py],
                           'crop_px':part.get('crop_px'),
                           'layer':'foreground_canopy' if key=='banyan_canopy' else p['layer'],
                           'clip_to_map_bounds':p['layer']=='far_background',
                           'clip_to_ground_interior':p['layer']=='terrain_decals'})
    return result


def validate(scene,layout,tiles,assets):
    geometry=layout_helper.validate(layout,tiles)
    colors=set();opaque=0
    allowed={ImageColor.getrgb(c) for c in art.P.values()}
    for name,im in assets.items():
        assert im.mode=='RGBA' and im.getbbox(),name
        assert set(im.getchannel('A').getdata())<={0,255},name
        seen={p[:3] for p in im.getdata() if p[3]}
        assert seen<=allowed,(name,seen-allowed)
        colors|=seen;opaque+=sum(1 for p in im.getdata() if p[3])
    assert len(colors)<=len(art.P)
    for k,rec in scene['assemblies'].items():
        assembled=assemble(rec,assets)
        assert assembled.getbbox(),k
    # Each architecture root still resolves from the approved placeholder.
    placeholders={p['id']:p['rect_px'] for p in layout['architecture_placeholders']}
    for p in scene['placements']:
        if 'assembly' in p:
            x,y,w,h=placeholders[p['binding']]
            assert p['root_px']==[x+w//2,y+h],p['id']
    for p in render_plan(scene,assets):
        if p['clip_to_map_bounds']:continue
        im=assets[p['asset']];size=(im.crop(tuple(p['crop_px'])).size if p['crop_px'] else im.size)
        x,y=p['world_xy_px']
        assert 0<=x<=6048-size[0] and 0<=y<=1728-size[1],('clipped architecture',p)
    # Background repeats share exact edges; no stretched panoramic source image.
    edge_pairs=0
    for prefix in ['mountain_','grove_']:
        variants=[k for k in assets if k.startswith(prefix)]
        for a in variants:
            for b in variants:
                left,right=assets[a],assets[b];edge_pairs+=1
                assert left.crop((left.width-1,0,left.width,left.height)).tobytes()==right.crop((0,0,1,right.height)).tobytes(),(prefix,a,b)
    front=foreground_mask(scene,assets);actor,root=layout_helper.read_actor()
    checked=layout['npc_markers']+layout['spawns']+[{'feet_px':p,'id':f'actor_{i}'} for i,p in enumerate(layout['review_views']['actor_feet_px'])]
    for marker in checked:
        x,y=marker['feet_px'];a=front.crop((x-root[0],y-root[1],x-root[0]+actor.width,y-root[1]+actor.height))
        assert ImageChops.multiply(a,actor.getchannel('A')).getbbox() is None,('foreground occludes actor',marker['id'])
    # Also protect all possible standing positions along the entire main road.
    bbox=actor.getbbox();body_top=1152-root[1]+bbox[1]
    assert front.crop((0,body_top,6048,1152)).getbbox() is None,'foreground crosses walking silhouette'
    # Main structures cannot intrude into NPC/spawn body envelopes. Small back
    # props can sit behind an actor; they never render in front or create collision.
    primary=Image.new('RGBA',tuple(scene['dimensions_px']))
    composite_group(primary,'architecture_back',scene,assets)
    composite_group(primary,'signage_back',scene,assets)
    for marker in layout['npc_markers']+layout['spawns']:
        x,y=marker['feet_px'];region=primary.getchannel('A').crop((x-root[0],y-root[1],x-root[0]+actor.width,y-root[1]+actor.height))
        assert ImageChops.multiply(region,actor.getchannel('A')).getbbox() is None,('building in standing space',marker['id'])
    # The edge exits retain an unobscured approach. Frame artwork at SpecialGate
    # is intentional; its central opening must be at least actor-height and wide.
    for e in layout['exits']:
        x,y,w,h=e['trigger_rect_px']
        if e['kind']=='EdgeExit':
            assert primary.getchannel('A').crop((x,y,x+w,y+h)).getbbox() is None, e['id']
    gate=assets['arena_gate'].getchannel('A')
    assert gate.crop((78,84,138,216)).getbbox() is None,'arena frame blocks central visual opening'
    gate_actor=Image.new('L',gate.size)
    gate_actor.paste(actor.getchannel('A'),(108-root[0],216-root[1]))
    assert ImageChops.multiply(gate,gate_actor).getbbox() is None,'arena frame overlaps native H01 opening'
    clean=environment(scene,layout,tiles,assets)
    ground,safe,overlay=terrain_overlay(scene,layout,tiles,assets)
    # Every change to approved terrain RGB must be under an explicit safe decal.
    # Top grass, edges and underside remain literally the source tile pixels.
    diff=ImageChops.difference(clean.convert('RGB'),ground.convert('RGB'))
    protected=ImageChops.subtract(ground.getchannel('A'),overlay.getchannel('A'))
    assert ImageChops.multiply(diff,Image.merge('RGB',[protected]*3)).getbbox() is None,'undeclared terrain pixel change'
    assert ImageChops.subtract(overlay.getchannel('A'),safe).getbbox() is None,'decal crosses terrain edge'
    assert all(v>=255 for v in clean.getchannel('A').getextrema()),'map alpha hole'
    for p in scene['placements']:
        if p['layer']!='terrain_decals':continue
        mask=Image.new('L',safe.size);mask.paste(assets[p['asset']].getchannel('A'),xy(p,scene))
        assert ImageChops.multiply(mask,safe).getbbox(),('decal has no earth interior',p['id'])
    # Actors remain source pixels in the final scale review, including foreground.
    with_actor=environment(scene,layout,tiles,assets,actors=True)
    actor_pixels=0
    for feet in layout['review_views']['actor_feet_px']:
        region=with_actor.crop((feet[0]-root[0],feet[1]-root[1],feet[0]-root[0]+actor.width,feet[1]-root[1]+actor.height))
        for src,dst in zip(actor.getdata(),region.getdata()):
            if src[3]==255:
                assert src==dst,'actor RGB/alpha changed or occluded';actor_pixels+=1
    return {'assets':len(assets),'assemblies':len(scene['assemblies']),'scene_placements':len(scene['placements']),
            'new_art_palette_colors':len(colors),'new_art_opaque_pixels':opaque,
            'alpha':'binary 0/255','foreground_body_overlaps':0,'standing_markers_checked':len(checked),
            'actor_opaque_pixels_checked':actor_pixels,'terrain_edges_and_surface_unchanged':True,
            'terrain_RGB_changes_only_in_declared_decals':True,
            'terrain_decal_pixels':overlay.getchannel('A').histogram()[255],
            'background_edge_pairs':edge_pairs,'layout_geometry':geometry,
            'arena_opening_native_H01_overlap_pixels':0,
            'runtime':'PENDING — no Unity import, collider, NPC implementation, camera or movement test',
            'provenance':'Original hand-authored Python/Pillow pixel geometry. No AI or NSO raster input.'}


def annotated(clean,scene,layout):
    im=clean.copy();dr=ImageDraw.Draw(im)
    for i,z in enumerate(layout['zones']):
        x,y,w,h=z['bounds_px'];dr.rectangle((x,y,x+w,y+h),outline=GOLD,width=3)
        text(im,(x+8,190),f'{i+1}. {z["name"]}',24)
    layout_helper.npc_markers(im,layout)
    for e in layout['exits']:
        x,y,w,h=e['trigger_rect_px'];dr.rectangle((x,y,x+w-1,y+h-1),outline=TEAL,width=3)
        text(im,(min(x,5490),y-72),e['name'],24,TEAL)
    text(im,(32,28),'VÂN KHÊ THÔN • ARCHITECTURE REVIEW 02 • Layout02 giữ nguyên • CHƯA DUYỆT ART',32)
    text(im,(32,82),'7 khu / 5 marker NPC / 3 cửa • Vùng an toàn, không quái • Artwork NPC chưa được vẽ trong lượt này',24)
    text(im,(32,1640),'Đất/cầu/route/collision đề xuất giữ nguyên • Không Unity • Năm NPC hiện chỉ là marker, H01 chỉ dùng đối tỷ lệ',25)
    return im


def architecture_sheet(scene,assets):
    keys=['forge','pharmacy','warehouse','banyan','arena','west','east','directions']
    im=Image.new('RGBA',(1920,1320),DARK)
    text(im,(24,16),'VÂN KHÊ THÔN • KIẾN TRÚC MỚI / NATIVE 1:1 • ARTWORK CHỜ DUYỆT',26)
    actor,anchor=layout_helper.read_actor()
    for i,k in enumerate(keys):
        x=(i%4)*480;y=80+(i//4)*610;rec=scene['assemblies'][k]
        dr=ImageDraw.Draw(im);dr.rectangle((x+8,y,x+470,y+588),fill='#aebbaa')
        text(im,(x+18,y+12),rec['name'],19)
        sprite=assemble(rec,assets);px=x+(480-sprite.width)//2;py=y+505-sprite.height
        im.alpha_composite(sprite,(px,py))
        dr.line((x+18,y+505,x+462,y+505),fill='#6e826a',width=2)
        text(im,(x+18,y+524),f'{k} • {sprite.width}×{sprite.height}px',17)
        layer='back + canopy front' if k=='banyan' else 'back'
        text(im,(x+18,y+551),f'anchor {tuple(rec["anchor_px"])} • {layer}',16)
    return im


def modules_sheet(assets):
    selected=[k for k,v in assets.items() if v.width<=216 and v.height<=216]
    im=Image.new('RGBA',(1728,80+((len(selected)+5)//6)*272),DARK)
    text(im,(20,16),'MODULE DÙNG LẠI • NATIVE 1:1 • NGÓI / GỖ / ĐÁ / BIỂN / VẬT DỤNG',24)
    for i,key in enumerate(selected):
        x=(i%6)*288;y=72+(i//6)*272;src=assets[key]
        ImageDraw.Draw(im).rectangle((x+6,y,x+282,y+260),fill='#aebbaa')
        im.alpha_composite(src,(x+(288-src.width)//2,y+216-src.height))
        text(im,(x+12,y+222),key,16);text(im,(x+12,y+245),f'{src.width}×{src.height}px',14)
    return im


def layer_review(scene,layout,tiles,assets):
    crop=(2448,360,3408,1224);cw,ch=960,864
    far=Image.new('RGBA',tuple(scene['dimensions_px']),art.P['sky']);composite_group(far,'far_background',scene,assets)
    mid=environment(scene,layout,tiles,assets,actors=True,canopy=False)
    final=environment(scene,layout,tiles,assets,actors=True)
    diagnostic=final.copy();dr=ImageDraw.Draw(diagnostic)
    tree=next(p for p in scene['placements'] if p['id']=='banyan');tx,ty=xy(tree,scene)
    b=assets['banyan_canopy'].getbbox();dr.rectangle((tx+b[0],ty+b[1],tx+b[2],ty+b[3]),outline='#df9cc5',width=3)
    for feet in layout['review_views']['actor_feet_px']:
        dr.rectangle((feet[0]-46,feet[1]-132,feet[0]+33,feet[1]),outline=TEAL,width=2)
    result=Image.new('RGBA',(1920,1900),DARK)
    labels=['1. Núi / rừng xa: không physics','2. Back + tile + H01: chưa tán trước',
            '3. Final: tán trước ở trên đầu, H01 giữ pixel','4. QA: hồng=tán / xanh=body; không collider']
    for i,(src,title) in enumerate(zip([far,mid,final,diagnostic],labels)):
        x=(i%2)*cw;y=62+(i//2)*940
        text(result,(x+18,y-42),title,20)
        result.alpha_composite(src.crop(crop),(x,y))
    return result


def baseline(layout,tiles):
    """Re-render Review01 from its preserved drawing source and recipe."""
    path=PACKAGE/'source/baseline_draw.py'
    spec=importlib.util.spec_from_file_location('village_art_review01',path)
    old=importlib.util.module_from_spec(spec);spec.loader.exec_module(old)
    scene=json.loads((PACKAGE/'source/baseline_scene.json').read_text())
    return environment(scene,layout,tiles,old.all_assets(),actors=True)


def polish_comparison(before,after):
    im=Image.new('RGBA',(2016,1384),DARK)
    text(im,(24,14),'VÂN KHÊ THÔN — REVIEW01 / REVIEW02 • CÙNG LAYOUT02',27)
    text(im,(24,60),'TRƯỚC • tái dựng từ baseline_draw.py + baseline_scene.json; cùng tỷ lệ 1/3 nearest.',20)
    im.alpha_composite(before.resize((2016,576),Image.Resampling.NEAREST),(0,96))
    text(im,(24,690),'SAU • hiên / vật liệu / sinh hoạt / núi-rừng nhiều lớp / decal đất; không đổi gameplay.',20)
    im.alpha_composite(after.resize((2016,576),Image.Resampling.NEAREST),(0,730))
    text(im,(24,1320),'H01/P00 nguyên pixel ở bản native. Đây là artwork preview, chưa Unity / chưa duyệt.',20)
    return im


def detail_comparison(before,after):
    im=Image.new('RGBA',(2880,1320),DARK)
    crops=[(480,648,1440,1224),(2400,648,3360,1224),(4512,648,5472,1224)]
    for i,(box,name) in enumerate(zip(crops,['TÂY • BÁCH LUYỆN','TRUNG TÂM • ĐA LÂM BÁ','ĐÔNG • YÊN THẢO'])):
        x=i*960;text(im,(x+18,12),name+' • NATIVE 1:1',22)
        for row,src in enumerate([before,after]):
            y=70+row*630;text(im,(x+18,y-28),'REVIEW01' if row==0 else 'REVIEW02',19)
            im.alpha_composite(src.crop(box),(x,y))
    return im


def landscape_sheet(assets):
    keys=['ridge_far']+[k for k in assets if k.startswith(('mountain_','grove_','bamboo_back_','earth_'))]+['embedded_stones']
    rows=(len(keys)+1)//2;im=Image.new('RGBA',(1920,80+rows*390),DARK)
    text(im,(24,16),'CẢNH QUAN / DECAL RIÊNG • MODULE MỚI • KHÔNG COLLIDER',25)
    for i,k in enumerate(keys):
        x=(i%2)*960;y=80+(i//2)*390;src=assets[k]
        ratio=3 if src.width>900 or src.height>360 else 1
        if ratio>1:src=src.resize((src.width//3,src.height//3),Image.Resampling.NEAREST)
        fill=art.P['earth_base'] if k.startswith('earth_') or k=='embedded_stones' else art.P['sky']
        ImageDraw.Draw(im).rectangle((x+12,y,x+948,y+330),fill=fill)
        im.alpha_composite(src,(x+(960-src.width)//2,y+322-src.height))
        text(im,(x+20,y+340),f'{k} • {assets[k].width}×{assets[k].height} • hiển thị 1:{ratio}',18)
    return im


def route_qa(scene,layout,tiles,assets):
    im=environment(scene,layout,tiles,assets,actors=True);dr=ImageDraw.Draw(im)
    dr.line([(72,1152),(5976,1152)],fill=TEAL,width=4)
    layout_helper.npc_markers(im,layout)
    for p in layout['spawns']:
        x,y=p['feet_px'];dr.ellipse((x-9,y-9,x+9,y+9),outline=GOLD,width=3)
        text(im,(x-45,y+24),p['id'],17,GOLD)
    for e in layout['exits']:
        x,y,w,h=e['trigger_rect_px'];dr.rectangle((x,y,x+w-1,y+h-1),outline=GOLD,width=3)
        text(im,(min(x,5480),y-75),e['kind']+' / '+e['name'],22)
    # Show the exact mask of allowed ground overlays in one diagnostic band.
    front=foreground_mask(scene,assets);b=front.getbbox()
    if b:dr.rectangle(b,outline='#df9cc5',width=3)
    text(im,(24,30),'QA • xanh = mặt đường Layout02 • vàng = spawn / trigger • hồng = tán foreground',28)
    text(im,(24,78),'5 NPC nguyên tọa độ / 3 cửa đúng loại • decal chỉ trong đất đặc • kiểm movement Unity còn PENDING',24)
    return im


def outputs(scene,layout,tiles,assets):
    clean=environment(scene,layout,tiles,assets);marked=annotated(clean,scene,layout)
    with_actor=environment(scene,layout,tiles,assets,actors=True)
    result={'review/architecture-sheet.png':architecture_sheet(scene,assets),
            'review/modules-sheet.png':modules_sheet(assets),
            'review/van-khe-thon-art-native.png':clean,
            'review/van-khe-thon-art-annotated.png':marked,
            'review/layer-review.png':layer_review(scene,layout,tiles,assets)}
    before=baseline(layout,tiles)
    result['review/before-after-panorama.png']=polish_comparison(before,with_actor)
    result['review/before-after-detail.png']=detail_comparison(before,with_actor)
    result['review/landscape-modules.png']=landscape_sheet(assets)
    result['review/route-layer-qa.png']=route_qa(scene,layout,tiles,assets)
    for name,x in [('west',0),('center',2112),('east',4128)]:
        im=with_actor.crop((x,288,x+1920,1368))
        text(im,(22,20),f'REVIEW02 • {name.upper()} • H01/P00 NATIVE 1:1 • 1920×1080',24)
        result[f'review/gameplay-{name}.png']=im
    scale=with_actor.crop(tuple(layout['review_views']['camera_crop_px']))
    text(scale,(22,20),'H01/P00 NATIVE 1:1 • 1920×1080 CAMERA REFERENCE • KHÔNG PHẢI ART NPC',24)
    result['review/character-scale.png']=scale
    names={z['id']:z['name'] for z in layout['zones']}
    for key,(x,y) in layout['review_views']['closeup_origins_px'].items():
        cw,ch=layout['review_views']['closeup_size_px'];im=with_actor.crop((x,y,x+cw,y+ch))
        text(im,(20,18),names[key]+' • NATIVE 1:1',24)
        text(im,(20,56),'H01 chỉ để đối tỷ lệ; NPC thật giữ marker ở bản annotated.',19)
        result[f'review/{key}.png']=im
    comparison=Image.new('RGBA',(2016,1384),DARK)
    text(comparison,(24,14),'VÂN KHÊ THÔN — PLACEHOLDER LAYOUT02 / ARTWORK PREVIEW',27)
    text(comparison,(24,60),'TRƯỚC: dựng trực tiếp từ layout.json đã duyệt; không dùng ảnh chụp làm nền.',20)
    previous=layout_helper.compose(layout,tiles)
    comparison.alpha_composite(previous.resize((2016,576),Image.Resampling.NEAREST),(0,96))
    text(comparison,(24,690),'SAU: cùng tile / tọa độ / route; thay hình giữ chỗ bằng module kiến trúc nguyên bản.',20)
    comparison.alpha_composite(clean.resize((2016,576),Image.Resampling.NEAREST),(0,730))
    text(comparison,(24,1320),'Bảng so sánh thu 1/3 nearest; native/cận cảnh giữ 1:1. Art chưa duyệt, chưa Unity.',20)
    result['review/placeholder-to-art.png']=comparison
    return result


def asset_record(key,im,scene):
    groups=[k for k,rec in scene['assemblies'].items() if any(p['asset']==key for p in rec['parts'])]
    layer=('foreground_canopy' if key=='banyan_canopy' else 'far_background' if key.startswith(('mountain_','grove_')) or key=='ridge_far'
           else 'mid_background' if key.startswith('bamboo_back_') else 'terrain_decals_clipped' if key.startswith('earth_') or key=='embedded_stones'
           else 'back_architecture_or_prop')
    return {'file':f'sprites/{key}.png','size_px':list(im.size),'anchor_px':[im.width//2,im.height],
            'anchor_note':'bottom-center module default; actual assembly/local placements override explicitly',
            'layer':layer,'assemblies':groups,'bbox_px':list(im.getbbox()),'collision':'none authored; visual only'}


def run(verify=False):
    scene,layout,tiles=load();assets=art.all_assets();checks=validate(scene,layout,tiles,assets)
    images={f'sprites/{k}.png':v for k,v in assets.items()};images.update(outputs(scene,layout,tiles,assets))
    hashes={}
    for rel,im in images.items():
        b=io.BytesIO();(im if rel.startswith('sprites/') else im.convert('RGB')).save(b,format='PNG');data=b.getvalue()
        path=PACKAGE/rel
        if verify:assert path.read_bytes()==data,('rebuild mismatch',rel)
        else:path.write_bytes(data)
        with Image.open(io.BytesIO(data)) as src:src.load();assert src.size==im.size
        hashes[rel]=sha(data)
    inputs={scene['layout_path']:scene['layout_sha256']}
    for rec in layout['tile_catalog'].values():inputs[rec['path']]=rec['sha256']
    for rel in ['art/maps/van-khe-thon-layout/source/build.py','art/characters/player/vo-phuc/atlas.json',
                'art/characters/player/vo-phuc/body-atlas.png','art/characters/player/heads/h01-idle.png']:
        inputs[rel]=sha((ROOT/rel).read_bytes())
    record={'revision':scene['revision'],'status':'artwork REVIEW02 UNAPPROVED; user approved Layout02 only',
            'provenance':checks['provenance'],'lighting':'local proposal: soft upper-left, clustered shading, no blur/dithering',
            'ppu_reference':96,'density_cluster_px':3,'palette':art.P,'inputs':inputs,
            'assets':{k:asset_record(k,v,scene) for k,v in assets.items()},
            'assemblies':scene['assemblies'],'placements':scene['placements'],
            'render_plan':render_plan(scene,assets),
            'layer_order':scene['render_order'],'exceptions':scene['draw_notes'],'checks':checks,
            'outputs':hashes,'source_sha256':{f'source/{n}':sha((PACKAGE/'source'/n).read_bytes()) for n in ['draw.py','polish.py','build.py','scene.json','baseline_draw.py','baseline_scene.json']}}
    data=json.dumps(record,ensure_ascii=False,indent=2)+'\n';path=PACKAGE/'manifest.json'
    if verify:assert path.read_text()==data,'manifest mismatch'
    else:path.write_text(data)
    print(f"{'PASS' if verify else 'BUILT'} {len(assets)} original RGBA modules, {len(scene['assemblies'])} assemblies, {len(images)-len(assets)} review PNG; Layout02 unchanged. Unity acceptance PENDING.")


if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--verify',action='store_true')
    run(parser.parse_args().verify)
