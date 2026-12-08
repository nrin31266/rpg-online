"""Rebuild the approved meadow only. Validate every lock before any output writes."""
import argparse, hashlib, io, json
from pathlib import Path
from PIL import Image
import renderer as r
import draw_modules
ROOT=r.ROOT;PACKAGE=r.PACKAGE;SOURCE=Path(__file__).resolve().parent
VERSION='suong-hoa-nguyen-approved-v2'

def encoded(v):return (json.dumps(v,ensure_ascii=False,indent=2)+'\n').encode()
def sha(raw):return hashlib.sha256(raw).hexdigest()
def canonical(v):return json.dumps(v,ensure_ascii=False,sort_keys=True,separators=(',',':')).encode()
def gameplay_content(d):
    # Administration and catalog pruning cannot change authored gameplay geometry.
    return {k:v for k,v in d.items() if k not in ['status','version','art_revision','tile_catalog']}

def inputs(data):
    paths={v['path'] for c in [data['scene']['asset_catalog'],data['layout']['tile_catalog'],data['scene']['mobs']] for v in c.values()}
    paths.update(data['scene']['actor']['inputs'])
    paths.update(draw_modules.SOURCE_INPUTS+['art-source/maps/van-khe-thon/renderer.py','art-source/maps/thanh-truc-vien/renderer.py'])
    return {p:sha((ROOT/p).read_bytes()) for p in sorted(paths)}

def references(data):
    d,s=data['layout'],data['scene']
    used={p['asset'] for key in ['placements','material_placements','ground_details'] for p in s[key]}
    used|={p['module'] for layer in d['visual_layers'] for p in layer['tiles'] if p['module']}
    used|={'water_base',*[f'water_flow_{i}' for i in range(4)]}
    assert used==set(s['asset_catalog']),('unused or missing assets',used^set(s['asset_catalog']))
    tiles={p['tile'] for layer in d['visual_layers'] for p in layer['tiles'] if p['tile']}|{p['asset'] for p in s['scenery']}
    assert tiles==set(d['tile_catalog']),('unused or missing tiles',tiles^set(d['tile_catalog']))
    assert set(s['local_modules'])=={n for n,v in s['asset_catalog'].items() if v['path'].startswith('art/maps/suong-hoa-nguyen/sprites/')}
    assert set(s['local_modules'])=={p.stem for p in (PACKAGE/'sprites').glob('*.png')}
    hashes=[v['sha256'] for n,v in s['asset_catalog'].items() if n in s['local_modules']]
    assert len(hashes)==len(set(hashes)),'duplicate local PNG assets'
    return used

def validate(data):
    d=data['layout'];s=data['scene'];W,H=d['dimensions']['native_px']
    assert d['status']==s['status']=='APPROVED_ARTWORK' and d['dimensions']['world_units']==[W/96,H/96]
    assert len(d['mob_groups'])==10 and len(d['mob_placements'])==18 and not d['npc_markers']
    assert sum(p['mob_id']==53 for p in d['mob_placements'])==6
    assert sum(p['mob_id']==178 for p in d['mob_placements'])==12
    assert d['safe_entry']['x_span_px']==[0,8*96]
    assert min(g['walk_region_px'][0] for g in d['mob_groups'])-768>6*96
    for p in d['mob_placements']+d['spawns']+d['quest_markers']:
        assert r.supports(d,p['feet_px']),p
        assert r.clear(d,p['feet_px']),('blocked',p['id'])
    for g in d['mob_groups']:
        a,b=g['walk_region_px'];y=g['feet_y_px']
        for x in range(a,b+1,6):assert r.supports(d,[x,y]) and r.clear(d,[x,y]),('walk bound',g['id'],x)
    for link in d['route_links']:
        for feet in [link['a_px'],link['b_px']]:assert r.supports(d,feet) and r.clear(d,feet),link['id']
        if link['action']=='walk':
            a,b=link['a_px'],link['b_px'];assert a[1]==b[1]
            for x in range(min(a[0],b[0]),max(a[0],b[0])+1,6):assert r.supports(d,[x,a[1]]) and r.clear(d,[x,a[1]])
    for e in d['exits']:
        x,y,w,h=e['trigger_rect_px'];assert r.supports(d,[x+w//2,y+h]) and r.clear(d,[x+w//2,y+h])
    seams=0
    for n,im in data['tiles'].items():
        if n in ['earth_top_middle','earth_top_middle_v2','earth_top_middle_v3','earth_middle_middle','earth_middle_middle_v2','earth_middle_middle_v3']:
            assert im.crop((0,0,1,72)).tobytes()==im.crop((71,0,72,72)).tobytes();seams+=1
    for layer in d['visual_layers']:
        assert layer['auto_generate_collision'] is False and layer['body_collider'] is None
        for p in layer['tiles']:
            x,y=p['xy_px'];assert 0<=x<=W-72 and 0<=y<=H-72
    for reg in d['overlap_regions']:
        upper=data['layers'][reg['id']+'_upper'];x=reg['sample_x'];low=reg['lower_y_px']
        for p in reg['upper_profile']:
            a,b=p['x_span_px'];assert upper.getchannel('A').crop((a+12,p['y_px']+24,b-12,low)).getextrema()==(255,255),'hole in upper soil'
        body=(x-30,low-139,x+30,low)
        assert upper.getchannel('A').crop(body).getextrema()==(255,255)
        assert r.clear(d,[x,low])
    for n,im in data['assets'].items():
        if not n.startswith('water_'):assert set(im.getchannel('A').getdata())<={0,255},n
    return dict(groups=10,mushroom_slots=6,wolf_slots=12,new_modules=len(s['local_modules']),tile_placements=sum(len(v['tiles']) for v in d['visual_layers']),repeat_seams=seams,safe_strip_u=8,overlap_regions=2,walk_checks='support + body proxy sampled each6px',runtime='PENDING: all Unity behavior, Jump/Fall, camera, AI, LoS, combat, quest and contention')

def approved(data,pending,approval=None):
    """Guard both current PNG inputs and proposed generated bytes; fail before writes."""
    a=approval if approval is not None else r.read(PACKAGE/'approval.json')
    assert a['status']=='APPROVED_ARTWORK' and a['version']==VERSION
    for path,h in a.get('history_sha256',{}).items():assert sha((ROOT/path).read_bytes())==h,('approval history differs',path)
    for file,key in [('layout.json','layout_sha256'),('scene.json','scene_sha256')]:
        assert sha((PACKAGE/file).read_bytes())==a[key],('approved recipe differs',file)
    assert sha(canonical(gameplay_content(data['layout'])))==a['gameplay_content_sha256']
    assert sha(canonical({k:data['scene'][k] for k in a['render_recipe_keys']}))==a['render_recipe_sha256']
    assert inputs(data)==a['input_sha256'],'approved local/shared inputs differ'
    assert set(pending)=={ROOT/p for p in a['locked_outputs']},'approved output set differs'
    for p,h in a['locked_outputs'].items():
        assert sha(pending[ROOT/p])==h,('approved output differs; nothing written',p)
    raw=pending[PACKAGE/'review/panorama.png']
    assert sha(raw)==a['panorama_sha256'],'approved panorama PNG differs'
    with Image.open(io.BytesIO(raw)) as im:
        assert list(im.size)==a['dimensions_px']
        assert sha(im.convert('RGBA').tobytes())==a['panorama_rgba_sha256'],'approved panorama pixels differ'
    for name,h in a['overlap_layer_sha256'].items():assert sha(data['layers'][name].tobytes())==h,name
    return a

def generated(data):
    modules=draw_modules.assets();assert list(modules)==data['scene']['local_modules']
    out={PACKAGE/'sprites'/f'{n}.png':r.png(im) for n,im in modules.items()}
    out.update({PACKAGE/'review'/n:raw for n,raw in r.outputs(data).items()})
    return out

def run(verify=False):
    data=r.load();references(data);checks=validate(data);pending=generated(data)
    a=approved(data,pending)
    checks.update(approved_panorama='byte_identical',approved_pixels='identical',approved_recipe='locked',runtime=a['runtime'])
    source={str(p.relative_to(ROOT)):sha(p.read_bytes()) for p in sorted(SOURCE.iterdir()) if p.suffix in ['.py','.md']}
    all_inputs=inputs(data);external={p:h for p,h in all_inputs.items() if not p.startswith('art/maps/suong-hoa-nguyen/')}
    outputs={str(p.relative_to(ROOT)):sha(raw) for p,raw in pending.items()}
    manifest=dict(id='suong-hoa-nguyen',version=VERSION,status='APPROVED_ARTWORK',approved_from='Polish03',reviewer=a['reviewer'],dimensions=data['layout']['dimensions'],local_modules=data['scene']['local_modules'],shared_dependencies=external,input_sha256=all_inputs,source_sha256=source,layout_sha256=a['layout_sha256'],scene_sha256=a['scene_sha256'],approval_sha256=sha((PACKAGE/'approval.json').read_bytes()),outputs=outputs,checks=checks,runtime=a['runtime'],reference_scope='NSO research documented in source.md only; no reference screenshots or old full-map raster used by build')
    pending[PACKAGE/'manifest.json']=encoded(manifest)
    ledger=dict(all_inputs,**source);ledger.update(a.get('history_sha256',{}))
    for p in [PACKAGE/'layout.json',PACKAGE/'scene.json',PACKAGE/'approval.json',PACKAGE/'README.md',ROOT/'art/maps/README.md']:ledger[str(p.relative_to(ROOT))]=sha(p.read_bytes())
    ledger.update({str(p.relative_to(ROOT)):sha(raw) for p,raw in pending.items()})
    pending[PACKAGE/'SHA256SUMS']=''.join(f'{h}  {p}\n' for p,h in sorted(ledger.items())).encode()
    expected={str(p) for p in pending}|{str(PACKAGE/n) for n in ['layout.json','scene.json','approval.json','README.md']}
    assert expected=={str(p) for p in PACKAGE.rglob('*') if p.is_file()},'unexpected package file'
    assert {p.name for p in SOURCE.iterdir()}=={'build.py','renderer.py','draw_modules.py','test_map.py','source.md','approvals'},'unexpected source artifact'
    # All approval and dependency checks have passed before the first possible write.
    for p,raw in pending.items():
        if verify:assert p.exists() and p.read_bytes()==raw,('not reproducible',str(p))
        elif not p.exists() or p.read_bytes()!=raw:p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(raw)
    print(json.dumps(dict(verify=verify,status=a['status'],version=VERSION,local_modules=len(data['scene']['local_modules']),review_outputs=sum('/review/' in str(p) for p in pending),checksum_files=len(ledger),checks=checks),ensure_ascii=False))

if __name__=='__main__':
    cli=argparse.ArgumentParser();cli.add_argument('--verify',action='store_true');run(cli.parse_args().verify)
