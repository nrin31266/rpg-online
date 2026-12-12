"""Unapproved Map01 height delta. Reuses the approved renderer and render-tape compiler.

Never calls the approved writer or writes current Phase02A/B exports. All new
data, crops and review images live in the explicitly separate preview folder.
"""
import copy
import json
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw
import export_map as ex
from export_physics import physics_data

PREVIEW = Path(__file__).resolve().parent / 'previews/map01-height-v1'
EXPORT = PREVIEW / 'exports'


def encoded(obj):
    return (json.dumps(obj, ensure_ascii=False, indent=2)+'\n').encode()


def write(path, obj):
    ex.write_if_changed(path, encoded(obj))


def prepare():
    builder = ex.approved_builder()
    data = list(builder.load())
    data[0], data[1], data[5] = copy.deepcopy(data[0]), copy.deepcopy(data[1]), dict(data[5])
    layout, scene, bridge, tiles, assets, modules, *_ = data
    old = copy.deepcopy(layout)
    proposal = json.loads((PREVIEW/'proposal.json').read_text())
    delta = proposal['surface_delta_y_px']
    surfaces = old['surfaces'] + [q['lower'] for q in old['overlap_regions']]

    def point_delta(point):
        x, y = point
        matches = [p for p in surfaces if p['y_px'] == y and p['x_span_px'][0] <= x < p['x_span_px'][1]]
        return delta.get(matches[0]['id'], 0) if matches else 0

    def move_point(point, dy=None):
        point[1] += point_delta(point) if dy is None else dy

    def column_delta(layer, x):
        if layer == 'OV_WAREHOUSE_upper': return delta['warehouse']
        if layer == 'OV_WAREHOUSE_lower': return delta['west_cove']
        if layer == 'OV_PHARMACY_upper': return delta['pharmacy'] if 4896 <= x < 5616 else 0
        if layer == 'OV_PHARMACY_lower': return delta['pharmacy_low']
        return delta['arena'] if layer == 'unchanged' and 4176 <= x < 4752 else 0

    for layer in layout['visual_layers']:
        columns = {}
        for p in layer['tiles']: columns.setdefault(p['xy_px'][0], []).append(p)
        result = []
        for x, column in columns.items():
            dy = column_delta(layer['id'], x)
            if not dy:
                result.extend(column)
                continue
            column=sorted(column,key=lambda p:p['xy_px'][1])
            shifted = []
            # Bottom-edge tiles remain at the fixed map bottom. Moving them
            # upwards would draw a false horizontal seam through the soil.
            for p in column[:-1]:
                p = copy.deepcopy(p); p['xy_px'][1] += dy
                if p['xy_px'][1] < 1656: shifted.append(p)
            # Raising a floor extends its body using the existing body tile;
            # lowering it removes rows. No image resize/stretch or new texture.
            last = max(p['xy_px'][1] for p in shifted)
            for y in range(last+72, 1656, 72):
                p = copy.deepcopy(column[-2]); p['xy_px'] = [x,y]; shifted.append(p)
            shifted.append(copy.deepcopy(column[-1]))
            result.extend(shifted)
        layer['tiles'] = result

    solid_delta = dict(warehouse_root=delta['warehouse'], west_cove=delta['west_cove'],
                       arena=delta['arena'], pharmacy_low=delta['pharmacy_low'])
    for p in layout['solid_regions']:
        dy = solid_delta.get(p['id'], 0); p['rect_px'][1] += dy; p['rect_px'][3] -= dy
    solids = {p['id']: p for p in layout['solid_regions']}
    for p in layout['surfaces']: p['y_px'] += delta.get(p['id'], 0)
    edge_delta = dict(OV_WAREHOUSE_edge_0=delta['warehouse'], OV_WAREHOUSE_edge_1=delta['shelf_step'],
                      OV_PHARMACY_edge_1=delta['pharmacy'])
    for p in layout['overlap_surfaces']:
        c = p['collision']
        if c['kind'] == 'solid_rect':
            c['rect_px'] = list(solids[c['id']]['rect_px']); p['geometry']['y_px'] = c['rect_px'][1]
        else: p['geometry']['y_px'] += edge_delta.get(c['id'], 0)
    for q in layout['overlap_regions']:
        for p in q['upper_profile']:
            p['y_px'] += column_delta(q['id']+'_upper', p['x_span_px'][0])
        if 'visual_profile' in q:
            for p in q['visual_profile']: p['y_px'] += column_delta(q['id']+'_upper', p['x_span_px'][0])
        q['lower']['y_px'] += delta[q['lower']['id']]
        q['bounds_px'][1] = min(p['y_px'] for p in q.get('visual_profile', q['upper_profile']))
        q['bounds_px'][3] = 1728-q['bounds_px'][1]
        if 'retained_solid_root_px' in q: q['retained_solid_root_px'] = list(solids['warehouse_root']['rect_px'])
        for access in q['access']:
            move_point(access['a_px']); move_point(access['b_px'])
            access['rise_px'] = abs(access['a_px'][1]-access['b_px'][1])
        q['flow'] = 'REVIEW_PENDING height delta; same two visual layers and independent upper one-way/lower solid surfaces; no tunnel/drop-through.'
    for p in layout['npc_markers']+layout['spawns']: move_point(p['feet_px'], delta.get(p['surface'], 0))
    for p in layout['exits']: p['trigger_rect_px'][1] += delta.get(p['node'], 0)
    for p in layout['zones']:
        dy=delta.get(p['id'],0);p['yard_px'][1]+=dy;p['bounds_px'][1]+=dy;p['bounds_px'][3]-=dy
    for p in layout['route_edges']:
        move_point(p['launch_px'],delta.get(p['from'],0));move_point(p['land_px'],delta.get(p['to'],0))
        p['action'] = 'walk' if p['launch_px'][1]==p['land_px'][1] else 'jump_up' if p['land_px'][1]<p['launch_px'][1] else 'jump_down'
    for p in layout['local_traversal_links']:
        a=next(s for s in layout['surfaces'] if s['id']==p['a']);b=next(s for s in layout['surfaces'] if s['id']==p['b'])
        p['mode']='walk' if a['y_px']==b['y_px'] else 'Jump/Fall'+str(abs(a['y_px']-b['y_px']))+'px'
    layout['decal_mask_tiles'] = [dict(copy.deepcopy(p),layer=p.get('layer','earth')) for layer in layout['visual_layers'] for p in layer['tiles']]
    layout['status']='REVIEW_PENDING';layout['runtime_status']='PREVIEW_ONLY';layout['id']=proposal['id']
    layout['movement_reference']={'policy':'Unchanged current prefab/motor; actual Physics2D envelope in external evidence; not the obsolete pre-Unity analytic estimate.',
                                  'prefab':'apps/client-unity/Assets/Gameplay/Prefabs/VoPhucH01_LocalMovement.prefab','ppu':96}
    layout['route_validation']={'status':'PENDING_UNITY_PREVIEW_TESTS','static_graph_is_not_runtime_proof':True}

    for p in scene['placements']:
        if p.get('surface') in delta: move_point(p['root_px'],delta[p['surface']])
        # Unbound soil marks stay at their native coordinates; the renderer
        # clips them to the new soil mask. Translating a wide deposit would
        # unnecessarily change adjacent, unmodified terrain.
    finish=scene['terrain_finish'];finish['geometry_policy']='UNAPPROVED_SELECTIVE_HEIGHT_DELTA'
    finish['protected_surfaces']=copy.deepcopy(layout['surfaces'])
    for p in finish['scenery']: move_point(p['feet_px'])
    for p in finish['placements']:
        x,y=p['root_px']
        if p['layer']=='junction':
            dy=(-72 if y==1368 and x in (1728,2592) or y==1296 and x in (4752,5760) else
                72 if x in (2304,2448) and y in (936,1080,1152) else 0)
        else:
            dy=0
        move_point(p['root_px'],dy)
        if p['module'].startswith('wall_roots_'):
            lower = 1296 if x<3000 else 1224
            h=lower-p['root_px'][1];name=p['module'];src=modules[name]
            if 0<h<src.height:
                alias=name+'_preview_'+str(h);path=PREVIEW/'source-crops'/(alias+'.png')
                cropped=src.crop((0,0,src.width,h));raw=ex.png(cropped);ex.write_if_changed(path,raw)
                modules[alias]=cropped;scene['terrain_modules'][alias]=dict(path=str(path.relative_to(ex.ROOT)),sha256=ex.sha(raw),size_px=list(cropped.size),
                    derived_from=scene['terrain_modules'][name]['path'],crop_px=[0,0,src.width,h])
                finish['modules'][alias]=dict(finish['modules'][name],file=path.name,size_px=list(cropped.size));p['module']=alias
    scene['status']='REVIEW_PENDING';scene['preview_proposal']=str((PREVIEW/'proposal.json').relative_to(ex.ROOT))
    return builder,tuple(data),old,proposal


def export_art(builder,data,locks):
    assets=ex.AssetTable(EXPORT);all_commands=[];records=[];pixels=[]
    for phase in range(4):
        with ex.TapeTrace() as trace:
            layout,scene,bridge,tiles,scenery,terrain,bm,*_=data
            for images,catalog in [(tiles,layout['tile_catalog']),(scenery,scene['asset_catalog']),(terrain,scene['terrain_modules'])]:
                for name,rec in catalog.items():
                    if name in images:trace.register(images[name],rec['path'],name)
            for name,im in bm.items():trace.register(im,'art/maps/forest-bridge-stream-01/modules/'+bridge['modules'][name]['file'],name)
            im=builder.render(data,phase=phase);node=trace.get(im)
        all_commands.append(ex.resolve(trace,node,assets));records.append(trace.records());pixels.append(ex.sha(im.tobytes()))
        if phase==0:ex.write_if_changed(PREVIEW/'review/proposed-panorama.png',ex.png(im))
    commands=all_commands[0]
    assert all(len(p)==len(commands) for p in all_commands)
    for n,c in enumerate(commands):
        versions=[p[n] for p in all_commands]
        assert all(all(v[k]==c[k] for k in ['x','y','width','height','scale','pivot','mirrorX']) for v in versions)
        if len({v['asset'] for v in versions})>1:c['frameAssets']=[v['asset'] for v in versions]
    document=dict(schema='huyen-lo-resolved-artwork-v1',adapter='van-khe-thon-height-preview-v1',mapId='mock_vankhe',targetRoot='MapRoot_MockVanKhe',
        width=6048,height=1728,ppu=96,gridPx=72,artworkVersion='REVIEW_PENDING-height-preview-v1',locks=[dict(path=n,sha256=h) for n,h in locks.items()],
        frameSeconds=.24,frameCount=4,assets=list(assets.items.values()),commands=commands,operations=records,referenceActors=[],referenceEqualsEnvironment=True)
    for phase in range(4):assert ex.sha(ex.reconstruct(document,phase).tobytes())==pixels[phase],('preview export drift',phase)
    write(EXPORT/'assembly.json',document)
    return document


def review(builder,data,old,proposal):
    layout,scene,bridge,tiles,assets,modules,*_=data;r=builder.r
    before=Image.open(ex.PACKAGE/'review/panorama.png').convert('RGBA');after=Image.open(PREVIEW/'review/proposed-panorama.png').convert('RGBA')
    ex.write_if_changed(PREVIEW/'review/current-panorama.png',(ex.PACKAGE/'review/panorama.png').read_bytes())
    board=Image.new('RGBA',(6048,3552),'#263239')
    for i,(title,im) in enumerate([('CURRENT / APPROVED + PHASE02B',before),('PROPOSED / REVIEW_PENDING / NO MOVEMENT TUNING',after)]):
        board.alpha_composite(im,(0,48+i*1776));r.label(ImageDraw.Draw(board),(24,8+i*1776),title,26)
    ex.write_if_changed(PREVIEW/'review/before-after.png',ex.png(board))
    marked=after.copy();draw=ImageDraw.Draw(marked)
    for box,label in [((1320,432,2808,1720),'A: kho -72px / bac -72px / nen thap +72px'),((4176,576,6047,1720),'B: nha thuoc -72px / tuyen thap +72px; attached bamboo moves intact')]:
        draw.rectangle(box,outline='#ffce62',width=6);r.label(draw,(box[0]+12,box[1]+12),label,22)
    ex.write_if_changed(PREVIEW/'review/adjusted-areas.png',ex.png(marked))
    layers,_=builder.terrain_layers(layout,scene,tiles,modules);terrain=builder.combined_terrain(layout,layers)
    for im in r.detail_layer(scene['terrain_finish'],{'surfaces':layout['overlap_surfaces']},terrain,modules).values():terrain.alpha_composite(im)
    for im in r.bridge_layers(bridge,data[6],0).values():terrain.alpha_composite(im)
    ex.write_if_changed(PREVIEW/'review/terrain-only.png',ex.png(terrain))
    heights=[]
    for p in old['surfaces']+[q['lower'] for q in old['overlap_regions']]:
        sid=p['id'];dy=proposal['surface_delta_y_px'].get(sid,0)
        if dy and not any(v['id']==sid for v in heights):heights.append(dict(id=sid,old_y_px=p['y_px'],new_y_px=p['y_px']+dy,old_height_u=(1728-p['y_px'])/96,new_height_u=(1728-p['y_px']-dy)/96,delta_height_u=-dy/96))
    write(PREVIEW/'height-table.json',heights)
    survey=[]
    lookup={p['id']:p for p in old['surfaces']+[q['lower'] for q in old['overlap_regions']]}
    for edge in old['route_edges']:
        a,b=edge['from'],edge['to'];rise=lookup[a]['y_px']-lookup[b]['y_px'];new_rise=rise+proposal['surface_delta_y_px'].get(a,0)-proposal['surface_delta_y_px'].get(b,0)
        survey.append(dict(link=edge['id'],old_signed_rise_px=rise,new_signed_rise_px=new_rise,old_signed_rise_u=rise/96,new_signed_rise_u=new_rise/96))
    write(PREVIEW/'survey.json',survey)
    # Bridge design and all pixels outside the two bounded adjustment areas stay exact.
    assert before.crop((3456,0,4176,1728)).tobytes()==after.crop((3456,0,4176,1728)).tobytes(),'bridge/stream or central approach changed'
    for a,b in [(0,1320),(2808,4176)]:
        assert before.crop((a,0,b,1728)).tobytes()==after.crop((a,0,b,1728)).tobytes(),('unrelated pixels changed',a,b)
    assert before.crop((5760,1152,6048,1728)).tobytes()==after.crop((5760,1152,6048,1728)).tobytes(),'east ground changed'


def build():
    current=json.loads((ex.PACKAGE/'approval.json').read_text())
    if current['version']=='van-khe-thon-approved-v2':
        assert ex.sha((ex.PACKAGE/'review/panorama.png').read_bytes())==ex.sha((PREVIEW/'review/proposed-panorama.png').read_bytes())
        print(json.dumps(dict(status='PROMOTED',version=current['version'],preview_matches_official=True)))
        return
    locks=ex.approval_guard();builder,data,old,proposal=prepare()
    write(PREVIEW/'layout.json',data[0]);write(PREVIEW/'scene.json',data[1])
    for path in [PREVIEW/'proposal.json',PREVIEW/'layout.json',PREVIEW/'scene.json',Path(__file__),*sorted((PREVIEW/'source-crops').glob('*.png'))]:locks[str(path.relative_to(ex.ROOT))]=ex.sha(path.read_bytes())
    doc=export_art(builder,data,locks)
    physics=physics_data(data[0],data[2],ex.sha((PREVIEW/'layout.json').read_bytes()),ex.sha((ex.ROOT/'art-source/maps/forest-bridge-stream-01/recipe.json').read_bytes()))
    physics['layoutPath']=str((PREVIEW/'layout.json').relative_to(ex.ROOT))
    physics['samples'].append(dict(id='warehouse_below_step',feet=[2376,1296]))
    write(EXPORT/'physics.json',physics);review(builder,data,old,proposal)
    report=dict(status='REVIEW_PENDING',placements=len(doc['commands']),images=len(doc['assets']),solids=len(physics['solids']),oneWays=len(physics['oneWays']),
                source_approval='unchanged',four_phase_offline_parity='PASS',bridge_pixels='unchanged',unrelated_columns='unchanged')
    write(PREVIEW/'build-report.json',report);print(json.dumps(report))


if __name__=='__main__':build()
