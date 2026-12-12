"""Rebuild only approved Map07; all locks are checked before any output write."""
import argparse, hashlib, io, json
from pathlib import Path
from PIL import Image
import renderer as r
import draw_modules
ROOT=r.ROOT;PACKAGE=r.PACKAGE;SOURCE=Path(__file__).resolve().parent
VERSION='co-an-cam-dia-approved-v1'
W,H=18144,4032

def sha(raw):return hashlib.sha256(raw).hexdigest()
def encoded(v):return (json.dumps(v,ensure_ascii=False,indent=2)+'\n').encode()
def canonical(v):return json.dumps(v,ensure_ascii=False,sort_keys=True,separators=(',',':')).encode()

def checksum_guard(root=None):
    """Fail closed on changed/missing package, source or dependency; never repair."""
    root=root or ROOT;package=root/'art/maps/co-an-cam-dia';source=root/'art-source/maps/co-an-cam-dia'
    ledger=package/'SHA256SUMS';seen=set()
    for line in ledger.read_text().splitlines():
        h,p=line.split('  ',1);assert p not in seen,('Duplicate checksum entry',p);seen.add(p)
        assert sha((root/p).read_bytes())==h,('Checksum differs; nothing written',p)
    required={str(p.relative_to(root)) for folder in [package,source] for p in folder.rglob('*') if p.is_file() and p!=ledger}
    assert required<=seen,('Missing checksum lock',required-seen)

def inputs(data):
    paths={q['path'] for q in data['scene']['asset_catalog'].values()}
    paths.update(data['scene']['actor']['inputs'])
    paths.update('art-source/maps/'+n+'/renderer.py' for n in ['van-khe-thon','thanh-truc-vien','truc-anh-lam','bach-van-nhai','xich-nham-coc'])
    paths.add('art-source/maps/van-khe-thon/draw.py')
    return {p:sha((ROOT/p).read_bytes()) for p in sorted(paths)}

def references(data):
    s=data['scene'];catalog=s['asset_catalog'];used={p['asset'] for p in s['placements']}
    assert used==set(catalog)==set(s['local_modules']),'Unused or missing module'
    assert used=={p.stem for p in (PACKAGE/'sprites').glob('*.png')},'Unexpected local PNG'
    assert len(used)==55 and len({q['sha256'] for q in catalog.values()})==55,'Duplicate/changed module inventory'
    for n,q in catalog.items():
        assert q['path']=='art/maps/co-an-cam-dia/sprites/'+n+'.png'
        assert sha((ROOT/q['path']).read_bytes())==q['sha256'],n
    return used

def validate(data):
    d,s=data['layout'],data['scene'];a=data['approval']
    assert a['version']==VERSION and a['status']=='APPROVED_ARTWORK'
    for name in ['layout','scene']:assert sha((PACKAGE/(name+'.json')).read_bytes())==a[name+'_sha256']
    assert sha(canonical(d))==a['gameplay_proposal_sha256']
    assert sha(canonical(s['placements']))==a['placement_sha256']
    assert d['dimensions']['native_px']==[W,H] and d['dimensions']['ppu']==96
    assert len(d['mob_groups'])==8 and len(d['mob_placements'])==20 and len(d['overlap_regions'])==2
    for layer in d['visual_layers']:
        assert all(p['coverage_only'] and p['module'] is None and p['tile'] is None for p in layer['tiles']), 'Coverage cells are geometry, not texture references'
    assert sum(p['mob_id']==203 for p in d['mob_placements'])==4;assert sum(p['mob_id']==218 for p in d['mob_placements'])==16
    assert not d['npc_markers'] and not s['mobs'] and d['entry_gate']=={'quest':'Q11Completed'}
    for p in d['mob_placements']+d['spawns']+d['quest_markers']+[d['boss']]:assert r.supports(d,p['feet_px']) and r.clear(d,p['feet_px']),p['id']
    for g in d['mob_groups']:
        lo,hi=g['walk_region_px'];y=g['feet_y_px']
        for x in range(lo,hi,6):assert r.supports(d,[x,y]) and r.clear(d,[x,y]),g['id']
        assert lo>768 and hi<13968,'Safety/boss approach exclusion'
        bx,by=d['boss']['combat_area']['center_px'];radius=1440
        nearest=max(lo,min(hi,bx));assert (nearest-bx)**2+(y-by)**2>radius**2,g['id']
    for q in d['route_links']:
        assert abs(q['a_px'][1]-q['b_px'][1])<=72
        for p in [q['a_px'],q['b_px']]:assert r.supports(d,p) and r.clear(d,p),q['id']
    for q in d['overlap_regions']:
        x=q['sample_x'];lo=q['lower_y_px'];hi=q['upper_y_px'];assert lo-hi>139
        assert r.supports(d,[x,hi]) and r.supports(d,[x,lo]) and r.clear(d,[x,lo])
        assert r.layer_crop(data,q['id']+'_upper',(x-30,lo-139,x+30,lo)).getchannel('A').getextrema()==(255,255)
    assert all(s['y_px']==2520 for s in d['surfaces'] if s['x_span_px'][0]>=13968)
    return dict(status='APPROVED_ARTWORK',zones=6,normal_groups=8,normal_slots=20,strongmen=4,guards=16,boss=1,overlaps=2,boss_radius_u=15,safe_entry_u=8,runtime='PENDING_NOT_IMPORTED')

def assert_outputs(pending,approval):
    """Check the complete proposed output set before permitting a single write."""
    locked=approval['locked_outputs']
    assert {str(p.relative_to(ROOT)) for p in pending}==set(locked),'Approved output set changed'
    for p,h in locked.items():assert sha(pending[ROOT/p])==h,('Approved output differs; nothing written',p)

def approved(data,pending):
    a=data['approval'];assert inputs(data)==a['input_sha256'],'Approved dependency changed'
    assert_outputs(pending,a)
    raw=pending[PACKAGE/'review/panorama.png'];assert sha(raw)==a['panorama_sha256']
    with Image.open(io.BytesIO(raw)) as im:
        assert list(im.size)==a['dimensions_px']
        assert sha(im.convert('RGBA').tobytes())==a['panorama_rgba_sha256']
    for n,q in a['geometry_masks'].items():
        assert list(data['layers'][n].size)==q['size'] and list(data['layer_origins'][n])==q['origin']
        assert sha(data['layers'][n].getchannel('A').tobytes())==q['alpha_sha256'],n
    return a

def generated(data):
    data['assets']={};modules=draw_modules.assets(data,r)
    assert list(modules)==data['scene']['local_modules'],'Module order changed'
    for n,im in modules.items():assert sha(r.png(im))==data['scene']['asset_catalog'][n]['sha256'],n
    data['assets']=modules
    pending={PACKAGE/'sprites'/f'{n}.png':r.png(im) for n,im in modules.items()}
    pending.update({PACKAGE/'review'/n:raw for n,raw in r.outputs(data).items()})
    return pending

def metadata(data,outputs):
    a=data['approval'];deps=inputs(data)
    sources={str(p.relative_to(ROOT)):sha(p.read_bytes()) for p in sorted(SOURCE.rglob('*')) if p.is_file()}
    manifest=dict(id='co-an-cam-dia',version=VERSION,status='APPROVED_ARTWORK',reviewer=a['reviewer'],approved_from=a['approved_from'],approval_scope=a['approval_scope'],
        dimensions=data['layout']['dimensions'],family='Ancient',local_modules=data['scene']['local_modules'],asset_catalog=data['scene']['asset_catalog'],
        input_sha256=deps,shared_dependencies={p:h for p,h in deps.items() if not p.startswith('art/maps/co-an-cam-dia/')},source_sha256=sources,
        layout_sha256=a['layout_sha256'],scene_sha256=a['scene_sha256'],approval_sha256=sha((PACKAGE/'approval.json').read_bytes()),
        outputs=dict(sorted(outputs.items())),checks=validate(data),missing_art=a['missing_art'],runtime='PENDING_NOT_IMPORTED',
        frozen_scene_metadata='Historical artwork version/status retained byte-for-byte; approval.json owns current approval. All gameplay placements remain PROPOSAL.')
    raw=encoded(manifest);ledger=dict(deps,**sources,**outputs)
    for p in [PACKAGE/'layout.json',PACKAGE/'scene.json',PACKAGE/'approval.json',PACKAGE/'README.md',ROOT/'art/maps/README.md']:ledger[str(p.relative_to(ROOT))]=sha(p.read_bytes())
    ledger[str((PACKAGE/'manifest.json').relative_to(ROOT))]=sha(raw)
    return {PACKAGE/'manifest.json':raw,PACKAGE/'SHA256SUMS':''.join(f'{h}  {p}\n' for p,h in sorted(ledger.items())).encode()}

def write_outputs(pending,verify=False):
    for p,raw in pending.items():
        if verify:assert p.is_file() and p.read_bytes()==raw,('Not reproducible',str(p))
        elif not p.exists() or p.read_bytes()!=raw:p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(raw)

def run(verify=False):
    checksum_guard();data=r.load();references(data);validate(data)
    pending=generated(data);approved(data,pending)
    pending.update(metadata(data,{str(p.relative_to(ROOT)):sha(raw) for p,raw in pending.items()}))
    expected=set(pending)|{PACKAGE/n for n in ['layout.json','scene.json','approval.json','README.md']}
    assert expected=={p for p in PACKAGE.rglob('*') if p.is_file()},'Unexpected package file'
    assert {p.name for p in SOURCE.iterdir()}=={'build.py','renderer.py','draw_modules.py','test_map.py','source.md'},'Unexpected source artifact'
    write_outputs(pending,verify)
    print(json.dumps(dict(verify=verify,version=VERSION,modules=55,reviews=sum('/review/' in str(p) for p in pending),**validate(data)),ensure_ascii=False))

if __name__=='__main__':
    cli=argparse.ArgumentParser();cli.add_argument('--verify',action='store_true');run(cli.parse_args().verify)
