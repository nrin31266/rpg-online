"""Rebuild the approved mountain package; validate all locks before any write."""
import argparse,hashlib,io,json
from pathlib import Path
from PIL import Image
import renderer as r
import draw_modules
ROOT=r.ROOT;PACKAGE=r.PACKAGE;SOURCE=Path(__file__).resolve().parent
VERSION='bach-van-nhai-approved-v1'
def sha(raw):return hashlib.sha256(raw).hexdigest()
def encoded(v):return (json.dumps(v,ensure_ascii=False,indent=2)+'\n').encode()
def canonical(v):return json.dumps(v,ensure_ascii=False,sort_keys=True,separators=(',',':')).encode()

def inputs(data):
    paths={v['path'] for c in [data['effective_asset_catalog'],data['layout']['tile_catalog'],data['scene']['mobs']] for v in c.values()}
    paths.update(data['scene']['actor']['inputs']);paths.update(draw_modules.SOURCE_INPUTS)
    paths.update(['art-source/maps/van-khe-thon/renderer.py','art-source/maps/thanh-truc-vien/renderer.py','art-source/maps/truc-anh-lam/renderer.py'])
    return {p:sha((ROOT/p).read_bytes()) for p in sorted(paths)}

def references(data):
    d,s=data['layout'],data['scene'];catalog=data['effective_asset_catalog']
    used={p['asset'] for k in ['placements','material_placements','ground_details','geology_fields'] for p in s[k]}
    used|={p['module'] for l in d['visual_layers'] for p in l['tiles'] if p['module']}
    used|={f'falls_{part}_{i}' for part in ['top','body','foot','impact'] for i in range(4)}|{f'falls_body_s{j}_{i}' for j in [1,2] for i in range(4)}
    assert used==set(catalog),('unused/missing asset',used^set(catalog))
    tiles={p['tile'] for l in d['visual_layers'] for p in l['tiles'] if p['tile']}
    assert tiles==set(d['tile_catalog']),('unused/missing tile',tiles^set(d['tile_catalog']))
    local=set(s['local_modules'])
    assert local=={n for n,v in catalog.items() if v['path'].startswith('art/maps/bach-van-nhai/sprites/')}
    assert local=={p.stem for p in (PACKAGE/'sprites').glob('*.png')}
    hashes=[catalog[n]['sha256'] for n in local];assert len(hashes)==len(set(hashes)),'Duplicate local PNG'
    for c in [catalog,d['tile_catalog'],s['mobs']]:
        for rec in c.values():assert 'references/nso' not in rec['path']
    return used

def validate(data):
    d,s,a=data['layout'],data['scene'],data['approval']
    assert a['version']==VERSION and a['status']=='APPROVED_ARTWORK'
    for n in ['layout','scene']:assert sha((PACKAGE/(n+'.json')).read_bytes())==a[n+'_sha256']
    assert sha(canonical(d))==a['gameplay_proposal_sha256']
    assert d['dimensions']['native_px']==a['dimensions_px']==[17280,4032] and d['dimensions']['ppu']==96
    assert len(d['zones'])==6 and len(d['mob_groups'])==8 and len(d['mob_placements'])==20 and not d['npc_markers']
    assert sum(p['mob_id']==134 for p in d['mob_placements'])==6
    assert sum(p['mob_id']=='doat_mach_tac' for p in d['mob_placements'])==14
    assert set(s['mobs'])=={'134'} and a['missing_art']['status']=='PENDING_MISSING_ART'
    for p in d['mob_placements']+d['spawns']+d['quest_markers']:
        xy=p.get('support_px',p['feet_px']);assert r.supports(d,xy) and r.clear(d,xy),p['id']
    for g in d['mob_groups']:
        lo,hi=g['walk_region_px'];y=g['feet_y_px']
        for x in range(lo,hi,12):assert r.supports(d,[x,y]) and r.clear(d,[x,y]),g['id']
        assert lo>768+576 and hi<17280-768-576
    for link in d['route_links']:
        for p in [link['a_px'],link['b_px']]:assert r.supports(d,p) and r.clear(d,p),link['id']
        if link['bidirectional']:assert abs(link['a_px'][1]-link['b_px'][1])<=216
    assert len(d['overlap_regions'])==3
    for reg in d['overlap_regions']:
        x=reg['sample_x'];y=reg['lower_y_px']
        assert r.layer_crop(data,reg['id']+'_upper',(x-30,y-139,x+30,y)).getchannel('A').getextrema()==(255,255)
        assert r.clear(d,[x,y]) and r.supports(d,[x,y])
    names=set(a['rock_material']['module_names'])
    actual=[dict(collection=k,index=i,asset=p['asset'],xy_px=p['xy_px']) for k in ['geology_fields','material_placements','placements'] for i,p in enumerate(s[k]) if p['asset'] in names]
    assert actual==a['rock_material']['placements'] and len(actual)==29
    for n,rec in a['artwork_records'].items():assert list(data['assets'][n].getbbox())==rec['bbox_px'],n
    return dict(status='APPROVED_ARTWORK',version=VERSION,local_modules=77,review_outputs=27,groups=8,slots=20,flying=6,missing_bandit_art_slots=14,overlaps=3,rock_modules=9,rock_placements=29,safe_strips_u=[8,8],tile_placements=sum(len(l['tiles']) for l in d['visual_layers']),approved_panorama='byte_identical',approved_pixels='identical',runtime='PENDING_NOT_IMPORTED')

def checksum_guard(root=None):
    """Refuse dirty/incomplete approved packages before generation or writes."""
    root=root or ROOT;package=root/'art/maps/bach-van-nhai';source=root/'art-source/maps/bach-van-nhai';ledger=package/'SHA256SUMS';seen=set()
    for line in ledger.read_text().splitlines():
        h,p=line.split('  ',1);assert p not in seen,('duplicate ledger entry',p);seen.add(p)
        assert sha((root/p).read_bytes())==h,('Checksum differs; nothing written',p)
    required={str(p.relative_to(root)) for folder in [package,source] for p in folder.rglob('*') if p.is_file() and p!=ledger}
    assert required<=seen,('Missing checksum lock',required-seen)

def approved(data,pending,approval=None):
    a=approval if approval is not None else data['approval']
    assert a['version']==VERSION and a['status']=='APPROVED_ARTWORK'
    for n in ['layout','scene']:assert sha((PACKAGE/(n+'.json')).read_bytes())==a[n+'_sha256']
    assert inputs(data)==a['input_sha256'],'Approved dependency changed'
    assert set(pending)=={ROOT/p for p in a['locked_outputs']},'Approved output set changed'
    for p,h in a['locked_outputs'].items():assert sha(pending[ROOT/p])==h,('Approved output differs; nothing written',p)
    raw=pending[PACKAGE/'review/panorama.png'];assert sha(raw)==a['panorama_sha256']
    with Image.open(io.BytesIO(raw)) as im:
        assert list(im.size)==a['dimensions_px'];assert sha(im.convert('RGBA').tobytes())==a['panorama_rgba_sha256']
    for n,h in a['overlap_layer_sha256'].items():assert sha(data['layers'][n].tobytes())==h,n
    assert data['layer_origins']=={k:tuple(v) for k,v in a['layer_origins'].items()}
    return a

def generated(data):
    modules=draw_modules.assets();assert set(data['scene']['local_modules'])==set(modules)
    pending={PACKAGE/'sprites'/f'{n}.png':r.png(modules[n]) for n in data['scene']['local_modules']}
    # Do not retain a duplicate set of large generated modules during rendering.
    del modules
    pending.update({PACKAGE/'review'/n:raw for n,raw in r.outputs(data).items()});return pending

def metadata(data,outputs):
    checks=validate(data);a=data['approval'];deps=inputs(data)
    source={str(p.relative_to(ROOT)):sha(p.read_bytes()) for p in sorted(SOURCE.rglob('*')) if p.is_file()}
    manifest=dict(id='bach-van-nhai',version=VERSION,status='APPROVED_ARTWORK',reviewer=a['reviewer'],approved_from=a['approved_from'],approval_scope=a['approval_scope'],dimensions=data['layout']['dimensions'],local_modules=data['scene']['local_modules'],effective_asset_catalog=data['effective_asset_catalog'],shared_dependencies={p:h for p,h in deps.items() if not p.startswith('art/maps/bach-van-nhai/')},input_sha256=deps,source_sha256=source,layout_sha256=a['layout_sha256'],scene_sha256=a['scene_sha256'],approval_sha256=sha((PACKAGE/'approval.json').read_bytes()),outputs=outputs,checks=checks,missing_art=a['missing_art'],gameplay_review_outputs=a['gameplay_review_outputs'],ignored_frozen_scene_history=a['ignored_frozen_scene_history'],runtime='PENDING_NOT_IMPORTED')
    raw=encoded(manifest);ledger=dict(deps,**source,**outputs)
    for p in [PACKAGE/'layout.json',PACKAGE/'scene.json',PACKAGE/'approval.json',PACKAGE/'README.md',ROOT/'art/maps/README.md']:ledger[str(p.relative_to(ROOT))]=sha(p.read_bytes())
    ledger[str((PACKAGE/'manifest.json').relative_to(ROOT))]=sha(raw)
    return {PACKAGE/'manifest.json':raw,PACKAGE/'SHA256SUMS':''.join(f'{h}  {p}\n' for p,h in sorted(ledger.items())).encode()}

def write_outputs(pending,verify=False):
    for p,raw in pending.items():
        if verify:assert p.is_file() and p.read_bytes()==raw,('Not reproducible',str(p))
        elif not p.exists() or p.read_bytes()!=raw:p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(raw)

def run(verify=False):
    checksum_guard();data=r.load();references(data);validate(data)
    pending=generated(data);a=approved(data,pending)
    pending.update(metadata(data,{str(p.relative_to(ROOT)):sha(raw) for p,raw in pending.items()}))
    expected={str(p) for p in pending}|{str(PACKAGE/n) for n in ['layout.json','scene.json','approval.json','README.md']}
    assert expected=={str(p) for p in PACKAGE.rglob('*') if p.is_file()},'Unexpected package file'
    assert {str(p.relative_to(SOURCE)) for p in SOURCE.rglob('*') if p.is_file()}=={'build.py','renderer.py','draw_modules.py','test_map.py','source.md'}
    write_outputs(pending,verify)
    print(json.dumps(dict(verify=verify,**validate(data)),ensure_ascii=False))

if __name__=='__main__':
    cli=argparse.ArgumentParser();cli.add_argument('--verify',action='store_true');run(cli.parse_args().verify)
