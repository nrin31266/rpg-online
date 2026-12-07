"""Rebuild/verify the one approved Van Khe map. Python/Pillow; no Unity writes."""
import argparse
import hashlib
import importlib.util
import io
import json
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw
import renderer as r

ROOT=Path(__file__).resolve().parents[3]
SOURCE=Path(__file__).resolve().parent
PACKAGE=ROOT/'art/maps/van-khe-thon'
KIT=ROOT/'art-source/maps/forest-bridge-stream-01'

def digest(raw):return hashlib.sha256(raw).hexdigest()
def encoded(obj):return (json.dumps(obj,ensure_ascii=False,indent=2)+'\n').encode()
def read(path):return json.loads(path.read_text())
def imported(name,path):
    spec=importlib.util.spec_from_file_location(name,path)
    module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module);return module

def images(catalog):
    result={}
    for name,info in catalog.items():
        raw=(ROOT/info['path']).read_bytes()
        assert digest(raw)==info['sha256'],('asset changed',info['path'])
        with Image.open(io.BytesIO(raw)) as im:
            assert im.mode=='RGBA',(name,im.mode)
            if 'size_px' in info:assert list(im.size)==info['size_px'],name
            result[name]=im.copy()
    return result

def load():
    layout=read(PACKAGE/'layout.json');scene=read(PACKAGE/'scene.json');bridge=read(KIT/'recipe.json')
    tiles=images(layout['tile_catalog']);assets=images(scene['asset_catalog']);modules=images(scene['terrain_modules'])
    for path,h in scene['actor']['inputs'].items():assert digest((ROOT/path).read_bytes())==h,path
    actor,anchor=r.read_actor()
    assert list(actor.size)==scene['actor']['canvas_px'] and anchor==scene['actor']['root_px']
    bm=images({n:dict(info,path='art/maps/forest-bridge-stream-01/modules/'+info['file'],sha256=read(KIT/'approval.json')['output_sha256']['art/maps/forest-bridge-stream-01/modules/'+info['file']]) for n,info in bridge['modules'].items()})
    bm={n:bm[n] for n in bridge['module_order']}
    tiles.update({n:bm[n] for n in ['stream_bed','stream_bed_b']})
    return layout,scene,bridge,tiles,assets,modules,bm,actor,anchor

def approval_guard():
    """Reject edited layout/source before any official output can be written."""
    approval=read(PACKAGE/'approval.json')
    assert approval['status']=='APPROVED_ARTWORK'
    for name,h in approval.get('locked_sources',{}).items():
        assert digest((ROOT/name).read_bytes())==h,('approved source changed; nothing written',name)
    return approval

def terrain_layers(layout,scene,tiles,modules):
    result={};placements=[]
    recipe=scene['terrain_finish']
    for layer in layout['visual_layers']:
        im=Image.new('RGBA',tuple(layout['dimensions']['native_px']))
        for p in layer['tiles']:
            selected=r.cell_module(recipe,layer['id'],p)
            src=modules[selected] if selected else tiles[p['tile']]
            im.alpha_composite(src,tuple(p['xy_px']))
            placements.append(dict(layer=layer['id'],xy_px=p['xy_px'],module=selected,source_tile=p['tile']))
        result[layer['id']]=im
    return result,placements

def combined_terrain(layout,layers):
    im=Image.new('RGBA',tuple(layout['dimensions']['native_px']))
    for layer in sorted(layout['visual_layers'],key=lambda p:p['sort_order']):im.alpha_composite(layers[layer['id']])
    return im

def render(data,phase=0,feet=()):
    layout,scene,bridge,tiles,assets,modules,bm,actor,anchor=data
    layers,_=terrain_layers(layout,scene,tiles,modules)
    im=Image.new('RGBA',tuple(layout['dimensions']['native_px']),'#c0ccbb')
    finish=scene['terrain_finish']
    for p in finish['background']:im.alpha_composite(modules[p['module']],r.module_xy(finish,p))
    for p in finish['groves']:im.alpha_composite(assets[p['asset']],tuple(p['xy_px']))
    r.composite_group(im,'mid_background',scene,assets)
    for x in range(3816,4032,72):im.alpha_composite(tiles['stream_low_decor'],(x,1368))
    for p in layout['rear_supports']:im.alpha_composite(r.tile_image(p,tiles),tuple(p['xy_px']))
    for group in ['architecture_back','props_back']:r.composite_group(im,group,scene,assets)
    raw=combined_terrain(layout,layers);im.alpha_composite(raw)
    im.alpha_composite(r.decal_overlay(scene,{'tile_placements':layout['decal_mask_tiles']},tiles,assets)[1])
    for layer in r.detail_layer(finish,{'surfaces':layout['overlap_surfaces']},raw,modules).values():im.alpha_composite(layer)
    for p in finish['scenery']:
        im.alpha_composite(tiles[p['asset'].removeprefix('kit:')],tuple(a-b for a,b in zip(p['feet_px'],p['anchor_px'])))
    r.composite_group(im,'signage_back',scene,assets)
    tree=next(p for p in scene['placements'] if p['id']=='banyan')
    im.alpha_composite(assets['banyan_canopy'],r.xy(tree,scene))
    for layer in r.bridge_layers(bridge,bm,phase).values():im.alpha_composite(layer)
    for point in feet:r.actor_at(im,actor,anchor,point)
    return im

def clear(layout,bounds):
    return not any(r.rectangle_overlap(bounds,(x,y,x+w,y+h)) for p in layout['solid_regions'] for x,y,w,h in [p['rect_px']])

def validate(data,panorama):
    layout,scene,bridge,tiles,assets,modules,bm,actor,anchor=data
    approval=approval_guard()
    assert panorama.size==(6048,1728) and panorama.mode=='RGBA'
    assert digest(r.png(panorama))==approval['panorama_sha256'],'approved panorama drift'
    assert layout['safe_zone'] and layout['mobs']==[]
    assert len(layout['npc_markers'])==5 and len(layout['exits'])==3
    layers,_=terrain_layers(layout,scene,tiles,modules)
    for name,h in approval['overlap_layer_sha256'].items():assert digest(layers[name].tobytes())==h,name
    for region in layout['overlap_regions']:
        x=region['sample_x'];low=region['lower']['y_px']
        top=next(p['y_px'] for p in region['upper_profile'] if p['x_span_px'][0]<=x<p['x_span_px'][1])
        upper=layers[region['id']+'_upper']
        for p in region['upper_profile']:
            a,b=p['x_span_px'];assert upper.getchannel('A').crop((a+12,p['y_px']+12,b-12,low)).getextrema()==(255,255),'hole in upper soil'
        for y in [top,low]:
            surface=next(s for s in layout['overlap_surfaces'] if s['geometry']['y_px']==y and s['geometry']['x_min_px']<=x<s['geometry']['x_max_px'])
            assert r.support_query(surface,x,y-1,y+1)
            assert not r.support_query(surface,x,y+1,y-1)
            assert clear(layout,r.body_rect(actor,anchor,[x,y]))
        for px in range(region['lower']['x_span_px'][0]+46,region['lower']['x_span_px'][1]-33+1):
            bounds=r.body_rect(actor,anchor,[px,low]);assert clear(layout,bounds)
            for s in layout['overlap_surfaces']:
                if s['visual_layer_id']!=region['id']+'_upper':continue
                c=s['collision']
                if c['kind']=='solid_rect':assert not r.blocked_body(s,bounds)
                else:
                    # A low one-way lip can intersect the upper body while the
                    # feet stay on the lower floor. This is permitted upward
                    # passage, not a solid head-block; tested in Unity as well.
                    assert c['kind']=='one_sided_horizontal_edge' and c['allows_upward_passage'] and not c['allow_dropthrough']
        sample=render(data,feet=[[x,low]])
        for ay in range(actor.height):
            for ax in range(actor.width):
                c=actor.getpixel((ax,ay))
                if c[3]:
                    point=(x-anchor[0]+ax,low-anchor[1]+ay)
                    assert upper.getpixel(point)[3]==255,'actor not inside intact soil'
                    assert sample.getpixel(point)==c,'actor obscured'
    for marker in layout['npc_markers']+layout['spawns']:assert clear(layout,r.body_rect(actor,anchor,marker['feet_px'])),marker['id']
    for gate in layout['exits']:
        x,y,w,h=gate['trigger_rect_px'];assert clear(layout,(x,y,x+w,y+h)),gate['id']
    groups=r.bridge_layers(bridge,bm,0)
    for x in [3726,3942]:assert all(groups['supports'].getpixel((x,y))[3]==255 for y in range(1200,1368)),'floating pier'
    for x in range(3646,4000):assert clear(layout,r.body_rect(actor,anchor,[x,1152]))
    for name,im in modules.items():assert set(im.getchannel('A').getdata())<={0,255},name
    for name,im in bm.items():
        assert list(im.size)==bridge['modules'][name]['size_px']
        assert set(im.getchannel('A').getdata())<={0,144,192,255}
        assert im.resize((im.width//3,im.height//3),Image.Resampling.NEAREST).resize(im.size,Image.Resampling.NEAREST).tobytes()==im.tobytes(),name
    return dict(approved_panorama='byte_identical',overlap_regions=2,overlap_visuals='byte_identical',npc_markers=5,exits=3,bridge_static_clearance_samples=354,runtime='PHASE02B_VERIFIED; PHASE02C_REVIEW; COMBATARENA_PENDING')

def crop(im,rect):
    x,y,w,h=rect;return im.crop((x,y,x+w,y+h))

def module_sheet(data):
    layout,scene,bridge,tiles,assets,modules,bm,*_=data
    items=[('tile:'+n,im) for n,im in tiles.items()]+[('architecture:'+n,im) for n,im in assets.items()]+[('terrain:'+n,im) for n,im in modules.items()]+[('bridge:'+n,im) for n,im in bm.items()]
    out=Image.new('RGBA',(2400,120+((len(items)+5)//6)*280),'#26372f')
    for i,(name,im) in enumerate(items):
        x=i%6*400+12;y=i//6*280+72;scale=min(1,370/im.width,212/im.height)
        view=im if scale==1 else im.resize((int(im.width*scale),int(im.height*scale)),Image.Resampling.NEAREST)
        out.alpha_composite(view,(x,y));r.label(ImageDraw.Draw(out),(x,y+220),name,14)
        r.label(ImageDraw.Draw(out),(x,y+244),f'{im.width}x{im.height}; view {scale:.2f}x',14)
    r.label(ImageDraw.Draw(out),(24,20),'VÂN KHÊ THÔN — module catalog; review scales only',25)
    return out

def outputs(data,panorama):
    layout,scene,bridge,tiles,assets,modules,bm,actor,anchor=data
    layers,_=terrain_layers(layout,scene,tiles,modules)
    terrain=combined_terrain(layout,layers)
    for value in r.detail_layer(scene['terrain_finish'],{'surfaces':layout['overlap_surfaces']},terrain,modules).values():terrain.alpha_composite(value)
    for layer in r.bridge_layers(bridge,bm,0).values():terrain.alpha_composite(layer)
    result={'panorama.png':r.png(panorama),'terrain-only.png':r.png(terrain),'modules-sheet.png':r.png(module_sheet(data))}
    for key,rect in scene['terrain_finish']['cameras'].items():
        feet=[p['feet_px'] for p in layout['npc_markers'] if rect[0]<=p['feet_px'][0]<rect[0]+rect[2]]
        if key=='center':feet.append(bridge['actor_feet_px'])
        result['gameplay-'+key+'.png']=r.png(crop(render(data,feet=feet),rect))
    result['bridge-stream.png']=r.png(crop(panorama,bridge['crop_px']))
    result['bridge-h01.png']=r.png(crop(render(data,feet=[bridge['actor_feet_px']]),bridge['crop_px']))
    result['bridge-modules.png']=r.png(r.board_modules(bridge,bm))
    result['stream-flow.gif']=r.gif_bytes([crop(render(data,phase=i),bridge['crop_px']) for i in range(4)],bridge)
    # Rebuild the approved bridge QA boards from the same source layers.
    groups=r.bridge_layers(bridge,bm,0)
    board=Image.new('RGBA',(2592,2916),r.DARK)
    actor_view=render(data,feet=[bridge['actor_feet_px']])
    panels=[('Terrain / đáy suối',terrain),('Cột / dầm / đế trước nước',groups['supports']),
            ('WaterBase + flow sau cột',groups['water']),('Lan can sau + mặt cầu',None),
            ('Composite sạch',panorama),('H01 phía trước, không splash trên cầu',actor_view)]
    # The terrain QA panel excludes bridge additions, as in the approved board.
    base_ground=combined_terrain(layout,layers)
    for value in r.detail_layer(scene['terrain_finish'],{'surfaces':layout['overlap_surfaces']},base_ground,modules).values():base_ground.alpha_composite(value)
    panels[0]=(panels[0][0],base_ground)
    for i,(title,im) in enumerate(panels):
        if im is None:
            im=groups['railing_back'].copy();im.alpha_composite(groups['deck'])
        x=i%2*1296;y=i//2*972
        panel=Image.new('RGBA',(1296,864),'#b4c1b0');panel.alpha_composite(crop(im,bridge['crop_px']))
        board.alpha_composite(panel,(x,y+72));r.board_label(board,(x+24,y+18),title,26)
    result['bridge-layers.png']=r.png(board)
    qa=crop(actor_view,bridge['crop_px']);draw=ImageDraw.Draw(qa);cx,cy,_,_=bridge['crop_px']
    for p in bridge['add_solid_regions']:
        x,y,w,h=p['rect_px'];draw.rectangle((x-cx,y-cy,x+w-cx-1,y+h-cy-1),outline='#e7b55e',width=4)
    for s in layout['surfaces']:
        a,b=s['x_span_px'];y=s['y_px']
        if a<4176 and b>3456:draw.line((max(a,3456)-cx,y-cy,min(b,4176)-cx,y-cy),fill='#efc966',width=5)
    draw.rectangle((3600-cx,1296-cy,4032-cx,1368-cy),outline='#66bcb8',width=4)
    r.board_label(qa,(24,20),'QA: deck solid ngang y1152 / dày42 / nước1296 / đáy1368',24)
    r.board_label(qa,(24,65),'Approach có bậc72px: Jump/Fall PENDING; không slope / không bơi.',23)
    r.board_label(qa,(24,780),'Cột/lan can chỉ visual; collision từ rect riêng, không từ alpha.',22)
    result['bridge-collision.png']=r.png(qa)
    qa=render(data,feet=[[q['sample_x'],q['lower']['y_px']] for q in layout['overlap_regions']]);draw=ImageDraw.Draw(qa)
    for region in layout['overlap_regions']:
        x,y,w,h=region['bounds_px'];draw.rectangle((x,y,x+w-1,y+h-1),outline='#e6ab43',width=4)
    for surface in layout['overlap_surfaces']:
        g=surface['geometry'];draw.line((g['x_min_px'],g['y_px'],g['x_max_px'],g['y_px']),fill='#45c9cc',width=4)
    for p in layout['solid_regions']:
        x,y,w,h=p['rect_px'];draw.rectangle((x,y,x+w-1,y+h-1),outline='#a09f7c',width=2)
    for p in layout['npc_markers']:r.label(draw,(p['feet_px'][0]-48,p['feet_px'][1]-210),p['name'],22)
    for p in layout['exits']:
        x,y,w,h=p['trigger_rect_px'];draw.rectangle((x,y,x+w,y+h),outline='#b3d9a0',width=4);r.label(draw,(x,max(0,y-48)),p['kind'],22)
    r.label(draw,(24,20),'APPROVED ART / solid rects + separate overlap surfaces / Unity runtime PENDING',27)
    result['qa.png']=r.png(qa)
    return result

def run(verify=False):
    approval_guard()
    data=load();panorama=render(data);checks=validate(data,panorama)
    pending={PACKAGE/'review'/n:raw for n,raw in outputs(data,panorama).items()}
    approval=read(PACKAGE/'approval.json')
    for path,h in approval['locked_outputs'].items():
        p=ROOT/path;raw=pending.get(p) if p in pending else p.read_bytes()
        assert digest(raw)==h,('approved output differs; nothing written',path)
    source_hashes={str(p.relative_to(ROOT)):digest(p.read_bytes()) for folder in [SOURCE,KIT] for p in sorted(folder.iterdir()) if p.suffix in ['.py','.md','.json'] and p.name not in ['manifest.json']}
    source_hashes.update({str(p.relative_to(ROOT)):digest(p.read_bytes()) for p in sorted((SOURCE/'approvals').glob('*.json'))})
    asset_inputs={v['path']:v['sha256'] for catalog in [data[0]['tile_catalog'],data[1]['asset_catalog'],data[1]['terrain_modules']] for v in catalog.values()}
    asset_inputs.update(data[1]['actor']['inputs'])
    for p in (ROOT/'art/maps/forest-bridge-stream-01/modules').rglob('*.png'):asset_inputs[str(p.relative_to(ROOT))]=digest(p.read_bytes())
    manifest=dict(id='van-khe-thon',status='APPROVED_ARTWORK',version=approval['version'],bridge_version=approval['bridge_version'],checks=checks,dimensions_px=[6048,1728],input_sha256=asset_inputs,source_sha256=source_hashes,outputs={str(p.relative_to(ROOT)):digest(raw) for p,raw in pending.items()},layout_sha256=digest((PACKAGE/'layout.json').read_bytes()),scene_sha256=digest((PACKAGE/'scene.json').read_bytes()),asset_catalog=data[1]['asset_catalog'],terrain_modules=data[1]['terrain_modules'],gif=dict(frames=4,duration_ms=960,loop=0,disposal=2),runtime=checks['runtime'])
    pending[PACKAGE/'manifest.json']=encoded(manifest)
    shared=dict(id='forest-bridge-stream-01',status='APPROVED_ARTWORK',version=approval['bridge_version'],map_entry='art/maps/van-khe-thon/README.md',modules=data[2]['modules'],outputs={p:h for p,h in asset_inputs.items() if p.startswith('art/maps/forest-bridge-stream-01/')},recipe_sha256=digest((KIT/'recipe.json').read_bytes()))
    pending[KIT/'manifest.json']=encoded(shared)
    ledger=dict(asset_inputs,**manifest['source_sha256'])
    for path in [PACKAGE/'layout.json',PACKAGE/'scene.json',PACKAGE/'approval.json',PACKAGE/'README.md',ROOT/'art/maps/README.md',ROOT/'art/maps/forest-bridge-stream-01/README.md']:
        ledger[str(path.relative_to(ROOT))]=digest(path.read_bytes())
    ledger.update({str(p.relative_to(ROOT)):digest(raw) for p,raw in pending.items()})
    pending[PACKAGE/'SHA256SUMS']=''.join(f'{h}  {p}\n' for p,h in sorted(ledger.items())).encode()
    pending[KIT/'SHA256SUMS']=''.join(f'{h}  {p}\n' for p,h in sorted(shared['outputs'].items())).encode()
    for p,raw in pending.items():
        if verify:assert p.read_bytes()==raw,('rebuild differs',str(p))
        elif not p.exists() or p.read_bytes()!=raw:p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(raw)
    print(json.dumps(dict(verify=verify,review_outputs=len(manifest['outputs']),checksum_files=len(ledger),checks=checks),ensure_ascii=False))

if __name__=='__main__':
    cli=argparse.ArgumentParser();cli.add_argument('--verify',action='store_true');run(cli.parse_args().verify)
