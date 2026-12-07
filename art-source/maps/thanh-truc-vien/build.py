"""Rebuild/verify approved academy art; refuse changed artwork before any writes."""
import argparse,io,json
from pathlib import Path
from PIL import Image
import renderer as r
import draw_modules
ROOT=r.ROOT;PACKAGE=r.PACKAGE;SOURCE=Path(__file__).resolve().parent

def encoded(x):return (json.dumps(x,ensure_ascii=False,indent=2)+'\n').encode()
def clear(d,body):
    return not any(r.shared.rectangle_overlap(body,(x,y,x+w,y+h)) for q in d['solid_regions'] for x,y,w,h in [q['rect_px']])
def supports(d,feet):
    x,y=feet
    return any(s['y_px']==y and s['x_span_px'][0]<=x<s['x_span_px'][1] for s in d['surfaces'])
def validate(data,raw_layers):
    d=data['layout'];s=data['scene'];actor=data['actor'];anchor=data['anchor']
    assert d['status']==s['status']=='APPROVED_ARTWORK';assert d['safe_zone'] and not d['hostile_mobs']
    assert d['dimensions']['native_px']==[6912,2016] and d['dimensions']['cells']==[96,28]
    assert len(d['npc_markers'])==2 and len(d['dummy_placements'])==5
    assert [p['class_role'] for p in d['npc_markers']]==['Kiếm','Cung']
    assert d['npc_markers'][0]['feet_px'][1]==d['npc_markers'][1]['feet_px'][1]
    for p in d['npc_markers']+d['spawns']+d['quest_markers']+d['dummy_placements']:
        feet=p['feet_px'];assert supports(d,feet),('unsupported marker',p['id'],feet)
        assert clear(d,r.shared.body_rect(actor,anchor,feet)),('blocked marker',p['id'])
    for p in d['exits']:
        x,y,w,h=p['trigger_rect_px'];assert clear(d,(x,y,x+w,y+h)) and supports(d,[x+w//2,y+h]),p['id']
    count=0
    for key,points in d['routes'].items():
        for feet in points:
            assert supports(d,feet),('unsupported route waypoint',key,feet)
            assert clear(d,r.shared.body_rect(actor,anchor,feet)),('blocked route waypoint',key,feet)
            count+=1
    walk_samples=0
    for link in d['route_links']:
        a,b=link['a_px'],link['b_px']
        if link['action']=='walk':
            assert a[1]==b[1]
            for px in range(min(a[0],b[0]),max(a[0],b[0])+1,6):
                assert supports(d,[px,a[1]]) and clear(d,r.shared.body_rect(actor,anchor,[px,a[1]])),('blocked walk link',link['id'],px)
                walk_samples+=1
        else:assert link['action'] in ['jump','fall']
    for region in d['overlap_regions']:
        upper=raw_layers[region['id']+'_upper'];low=region['lower_y_px'];x=region['sample_x']
        assert all(not v['auto_generate_collision'] and v['body_collider'] is None for v in d['visual_layers'])
        for p in region['upper_profile']:
            a,b=p['x_span_px'];floor=next(q['y_px'] for q in region['lower_profile'] if q['x_span_px'][0]<=a<q['x_span_px'][1])
            assert upper.getchannel('A').crop((a+12,p['y_px']+12,b-12,floor)).getextrema()==(255,255),'hole in upper soil'
        body=r.shared.body_rect(actor,anchor,[x,low]);assert clear(d,body)
        for ay in range(actor.height):
            for ax in range(actor.width):
                if actor.getpixel((ax,ay))[3]:assert upper.getpixel((x-anchor[0]+ax,low-anchor[1]+ay))[3]==255
        edges=[e for e in d['overlap_surfaces'] if e['visual_layer_id']==region['id']+'_upper']
        assert not any(r.shared.blocked_body(e,body) for e in edges)
        for edge in edges:
            g=edge['geometry'];px=(g['x_min_px']+g['x_max_px'])//2;y=g['y_px']
            assert r.shared.support_query(edge,px,y-1,y+1) and not r.shared.support_query(edge,px,y+1,y-1)
        for segment in region['lower_profile']:
            a,b=segment['x_span_px'];floor=segment['y_px']
            for px in range(a+46,b-33):
                assert clear(d,r.shared.body_rect(actor,anchor,[px,floor]))
    for p in s['placements']:
        if 'assembly' not in p:continue
        assembly=s['assemblies'][p['assembly']];r.shared.assemble(assembly,data['assets'])
        assert supports(d,p['root_px']),('floating assembly',p['id'])
        left=p['root_px'][0]-assembly['anchor_px'][0];right=left+assembly['size_px'][0]
        # Entire foundation, not merely its root, must sit on the same authored top.
        for px in range(left,right,36):assert supports(d,[px,p['root_px'][1]]),('unsupported foundation',p['id'],px)
    structure=Image.new('RGBA',tuple(d['dimensions']['native_px']))
    r.shared.composite_group(structure,'structure_back',s,data['assets'])
    for px in [1692,1836]:
        ground=next(p['y_px'] for region in d['overlap_regions'] for p in region['upper_profile'] if p['x_span_px'][0]<=px<p['x_span_px'][1])
        assert all(structure.getpixel((px,py))[3]==255 for py in range(d['one_way_structures'][0]['rect_px'][1]+18,ground)),('floating optional deck support',px)
    for prop in s['scenery']:
        image=data['tiles'][prop['asset']]
        assert prop['anchor_px'][1]==image.getbbox()[3],('floating prop contact',prop['asset'])
    yard=d['dummy_placements'][:3];assert all(p['feet_px'][1]==1440 for p in yard)
    gaps=[b['feet_px'][0]-a['feet_px'][0] for a,b in zip(yard,yard[1:])];assert min(gaps)>=432
    assert d['quest_contract']['Q3']['valid_life_kills']==4 and not d['quest_contract']['Q3']['distinct_slots_required']
    assert d['quest_contract']['Q2']['manual_pickup'] and not d['quest_contract']['Q2']['required_dropthrough']
    for name,im in data['assets'].items():
        assert set(im.getchannel('A').getdata())<={0,255},name
        rec=s['asset_catalog'][name];assert len(rec['anchor_px'])==2
    seams=0
    for name in ['earth_top_middle','earth_top_middle_v2','earth_top_middle_v3','earth_middle_middle','earth_middle_middle_v2','earth_middle_middle_v3']:
        im=data['tiles'][name]
        assert im.crop((0,0,1,72)).tobytes()==im.crop((71,0,72,72)).tobytes(),name
        seams+=1
    return dict(regions=2,overlap='intact upper soil; independent edge proposals; no body collider',route_waypoints_supported=count,static_walk_samples=walk_samples,main_dummy_gaps_px=gaps,npcs=2,dummy_placements=5,required_dropthrough=False,repeat_seams=seams,runtime='PENDING: Jump/Fall, camera, collision, range/LoS, ground pickup, quest and online contention not tested in Unity')

def outputs(data,clean):
    out={}
    def emit(name,im):out[name]=r.png(im)
    emit('panorama.png',clean);emit('terrain-only.png',r.render(data,terrain_only=True))
    d=data['layout'];s=data['scene']
    def top(x):return min(p['y_px'] for p in d['surfaces'] if p['x_span_px'][0]<=x<p['x_span_px'][1])
    actor_feet={name:[[x,top(x)]] for name,x in [('west',1350),('center',3096),('east',5148)]}
    # Native renderer remains shared and immutable. Its historical QA palette
    # has three named routes; the additional audited routes stay in layout.
    qa=dict(data,layout=dict(d,routes={k:v for k,v in d['routes'].items() if k in ['q2_outbound','q2_return','hall_lower_return']}))
    emit('overview.png',r.marker_view(qa,clean))
    for name,rect in s['cameras'].items():
        im=r.crop(clean,rect)
        for feet in actor_feet[name]:r.shared.actor_at(im,data['actor'],data['anchor'],[feet[0]-rect[0],feet[1]-rect[1]])
        emit('gameplay-'+name+'.png',im)
    for name,rect in s['closeups'].items():emit('closeup-'+name.replace('_','-')+'.png',r.crop(clean,rect))
    emit('overlap-qa.png',r.overlap_board(data,clean));emit('modules-sheet.png',r.module_board(data));emit('qa.png',r.marker_view(qa,clean,True))
    return out

def canonical(obj):
    return (json.dumps(obj,ensure_ascii=False,sort_keys=True,separators=(',',':'))+'\n').encode()

def references(data):
    """All image uses, including material tiles and props, from the current recipe."""
    d,s=data['layout'],data['scene']
    used={p['asset'] for p in s['placements'] if 'asset' in p}
    used|={p['asset'] for a in s['assemblies'].values() for p in a['parts']}
    for p in s['scenery']:assert p['asset'] in d['tile_catalog'],p
    used|={p['asset'] for key in ['ground_details','material_placements'] for p in s.get(key,[])}
    used|={p['module'] for layer in d['visual_layers'] for p in layer['tiles'] if p['module']}
    assert used==set(s['asset_catalog']),('unused or missing catalog entries',used^set(s['asset_catalog']))
    assert set(s['local_modules'])=={n for n,v in s['asset_catalog'].items() if v['path'].startswith('art/maps/thanh-truc-vien/sprites/')}
    for p in s['placements']:
        if 'assembly' in p:assert p['assembly'] in s['assemblies'],p['id']
    for layer in d['visual_layers']:
        for p in layer['tiles']:assert p['tile'] in d['tile_catalog'],p
    for p in d['wood_tiles']:assert p['tile'] in d['tile_catalog'],p
    return used

def approved(data,raw_layers,clean,pending):
    """Fail before writes if any locked artwork, input, placement or support differs."""
    approval=r.read(PACKAGE/'approval.json')
    assert approval['status']=='APPROVED_ARTWORK'
    for path,h in approval.get('history_sha256',{}).items():assert r.sha((ROOT/path).read_bytes())==h,('approval history changed',path)
    assert r.sha(r.png(clean))==approval['panorama_sha256'],'approved panorama PNG differs'
    assert r.sha(clean.convert('RGBA').tobytes())==approval['panorama_rgba_sha256'],'approved panorama pixels differ'
    assert r.sha(canonical({k:v for k,v in data['layout'].items() if k!='status'}))==approval['layout_content_sha256'],'approved gameplay/layout content differs'
    for file,key in [('layout.json','layout_sha256'),('scene.json','scene_sha256')]:
        assert r.sha((PACKAGE/file).read_bytes())==approval[key],('approved recipe differs',file)
    for name,h in approval['overlap_layer_sha256'].items():assert r.sha(raw_layers[name].tobytes())==h,name
    for path,h in approval['locked_outputs'].items():
        p=ROOT/path;raw=pending[p] if p in pending else p.read_bytes()
        assert r.sha(raw)==h,('approved output differs; nothing written',path)
    for path,h in approval['shared_input_sha256'].items():assert r.sha((ROOT/path).read_bytes())==h,('shared input differs',path)
    return approval

def run(verify=False):
    data=r.load();references(data);raw_layers=r.layers(data);checks=validate(data,raw_layers)
    clean=r.render(data,raw_layers);generated=draw_modules.assets()
    assert set(generated)==set(data['scene']['local_modules'])
    pending={PACKAGE/'sprites'/f'{n}.png':r.png(im) for n,im in generated.items()}
    review=outputs(data,clean);pending.update({PACKAGE/'review'/n:raw for n,raw in review.items()})
    approval=approved(data,raw_layers,clean,pending)
    checks.update(approved_panorama='byte_identical',approved_pixels='identical',approved_recipe='locked',runtime=approval.get('runtime','PENDING_NOT_IMPORTED'))
    for raw in pending.values():
        with Image.open(io.BytesIO(raw)) as im:im.load()
    source={str(p.relative_to(ROOT)):r.sha(p.read_bytes()) for p in sorted(SOURCE.iterdir()) if p.suffix in ['.py','.md']}
    inputs={v['path']:v['sha256'] for cat in [data['layout']['tile_catalog'],data['scene']['asset_catalog'],{'dummy':data['scene']['dummy']}] for v in cat.values()}
    inputs.update(approval['shared_input_sha256'])
    external={p:h for p,h in inputs.items() if not p.startswith('art/maps/thanh-truc-vien/')}
    sizes={}
    for p,raw in pending.items():
        with Image.open(io.BytesIO(raw)) as im:sizes[str(p.relative_to(ROOT))]=list(im.size)
    manifest=dict(id='thanh-truc-vien',map_id='Academy',status='APPROVED_ARTWORK',version=approval['version'],approved_from=approval['approved_from'],reviewer=approval['reviewer'],dimensions_px=[6912,2016],local_modules=data['scene']['local_modules'],referenced_assets=len(data['scene']['asset_catalog'])-len(generated),shared_dependencies=external,generator_inputs={p:inputs[p] for p in draw_modules.SOURCE_INPUTS},checks=checks,input_sha256=inputs,source_sha256=source,layout_sha256=approval['layout_sha256'],scene_sha256=approval['scene_sha256'],approval_sha256=r.sha((PACKAGE/'approval.json').read_bytes()),outputs={str(p.relative_to(ROOT)):r.sha(raw) for p,raw in pending.items()},sizes=sizes,overlap_layer_sha256=approval['overlap_layer_sha256'],runtime=approval.get('runtime','PENDING_NOT_IMPORTED'),npc_visuals='Phong Du/Diệp Lam remain markers only; no approved NPC sprite added.',water='not used; no water GIF dependency',reference_scope='NSO research documented in source.md; no NSO pixels or old reviews required to build')
    pending[PACKAGE/'manifest.json']=encoded(manifest)
    ledger=dict(inputs,**source);ledger.update(approval.get('history_sha256',{}))
    for p in [PACKAGE/'layout.json',PACKAGE/'scene.json',PACKAGE/'approval.json',PACKAGE/'README.md',ROOT/'art/maps/README.md']:ledger[str(p.relative_to(ROOT))]=r.sha(p.read_bytes())
    ledger.update({str(p.relative_to(ROOT)):r.sha(raw) for p,raw in pending.items()})
    pending[PACKAGE/'SHA256SUMS']=''.join(f'{h}  {p}\n' for p,h in sorted(ledger.items())).encode()
    for p,raw in pending.items():
        if verify:assert p.read_bytes()==raw,('not reproducible',str(p))
        elif not p.exists() or p.read_bytes()!=raw:p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(raw)
    print(json.dumps(dict(verify=verify,status=approval['status'],local_modules=len(generated),review_pngs=len(review),checksum_files=len(ledger),checks=checks),ensure_ascii=False))

if __name__=='__main__':
    cli=argparse.ArgumentParser();cli.add_argument('--verify',action='store_true');run(cli.parse_args().verify)
