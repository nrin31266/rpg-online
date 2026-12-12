"""Rebuild approved Map06; checksum/approval locks are checked before all writes."""
import argparse,hashlib,io,json,sys
from pathlib import Path
from PIL import Image
import renderer as r
import draw_modules
ROOT=r.ROOT;PACKAGE=r.PACKAGE;SOURCE=Path(__file__).resolve().parent
VERSION='xich-nham-coc-approved-v1'

def sha(raw):return hashlib.sha256(raw).hexdigest()

def encoded(v):return (json.dumps(v,ensure_ascii=False,indent=2)+'\n').encode()

def canonical(v):return json.dumps(v,ensure_ascii=False,sort_keys=True,separators=(',',':')).encode()

def checksum_guard(root=None):
    """Refuse dirty/incomplete approved packages before generation or writes."""
    root=root or ROOT;package=root/'art/maps/xich-nham-coc';source=root/'art-source/maps/xich-nham-coc';ledger=package/'SHA256SUMS';seen=set()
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
    for n,rec in a['geometry_masks'].items():
        assert list(data['layers'][n].size)==rec['size'] and list(data['layer_origins'][n])==rec['origin']
        assert sha(data['layers'][n].getchannel('A').tobytes())==rec['alpha_sha256'],n
    return a

def metadata(data,outputs):
    checks=validate(data);a=data['approval'];deps=inputs(data)
    source={str(p.relative_to(ROOT)):sha(p.read_bytes()) for p in sorted(SOURCE.rglob('*')) if p.is_file()}
    manifest=dict(id='xich-nham-coc',version=VERSION,status='APPROVED_ARTWORK',reviewer=a['reviewer'],approved_from=a['approved_from'],approval_scope=a['approval_scope'],dimensions=data['layout']['dimensions'],local_modules=list(data['full_material']['catalog']),effective_asset_catalog=data['effective_asset_catalog'],shared_dependencies={p:h for p,h in deps.items() if not p.startswith('art/maps/xich-nham-coc/')},input_sha256=deps,source_sha256=source,layout_sha256=a['layout_sha256'],scene_sha256=a['scene_sha256'],approval_sha256=sha((PACKAGE/'approval.json').read_bytes()),outputs=dict(sorted(outputs.items())),checks=checks,missing_art=a['missing_art'],ignored_frozen_scene_history=a['ignored_frozen_scene_history'],runtime='PENDING_NOT_IMPORTED')
    raw=encoded(manifest);ledger=dict(deps,**source,**outputs)
    for p in [PACKAGE/'layout.json',PACKAGE/'scene.json',PACKAGE/'approval.json',PACKAGE/'README.md',ROOT/'art/maps/README.md']:ledger[str(p.relative_to(ROOT))]=sha(p.read_bytes())
    ledger[str((PACKAGE/'manifest.json').relative_to(ROOT))]=sha(raw)
    return {PACKAGE/'manifest.json':raw,PACKAGE/'SHA256SUMS':''.join(f'{h}  {p}\n' for p,h in sorted(ledger.items())).encode()}

def write_outputs(pending,verify=False):
    for p,raw in pending.items():
        if verify:assert p.is_file() and p.read_bytes()==raw,('Not reproducible',str(p))
        elif not p.exists() or p.read_bytes()!=raw:p.parent.mkdir(parents=True,exist_ok=True);p.write_bytes(raw)


def inputs(data):
    paths={v['path'] for v in data['effective_asset_catalog'].values()}
    paths.update(data['scene']['actor']['inputs'])
    paths.update(['art-source/maps/van-khe-thon/draw.py','art-source/maps/van-khe-thon/renderer.py','art-source/maps/thanh-truc-vien/renderer.py','art-source/maps/truc-anh-lam/renderer.py','art-source/maps/bach-van-nhai/renderer.py'])
    return {p:sha((ROOT/p).read_bytes()) for p in sorted(paths)}

def references(data):
    m=data['full_material'];used={p['asset'] for p in m['fields']+m['extra_decor']}
    used|={r.effective_name(data,p,i) for i,p in enumerate(data['scene']['placements'])}
    assert used==set(data['effective_asset_catalog']),('unused/missing module',used^set(data['effective_asset_catalog']))
    local=set(m['catalog']);assert local=={p.stem for p in (PACKAGE/'sprites').glob('*.png')}
    hashes=[m['catalog'][n]['sha256'] for n in local];assert len(hashes)==len(set(hashes)),'Duplicate local PNG'
    for n,rec in data['effective_asset_catalog'].items():
        assert 'references/nso' not in rec['path']
        assert sha((ROOT/rec['path']).read_bytes())==rec['sha256'],n
    return used

def validate(data):
    d,s,a=data['layout'],data['scene'],data['approval'];W,H=18432,3744
    assert a['version']==VERSION and a['status']=='APPROVED_ARTWORK'
    for n in ['layout','scene']:assert sha((PACKAGE/(n+'.json')).read_bytes())==a[n+'_sha256']
    assert sha(canonical(d))==a['gameplay_proposal_sha256']
    assert d['dimensions']['native_px']==[W,H] and d['dimensions']['ppu']==96
    assert len(d['zones'])==6 and len(d['mob_groups'])==9 and len(d['mob_placements'])==27
    assert sum(p['mob_id']==222 for p in d['mob_placements'])==12
    assert sum(p['mob_id']==203 for p in d['mob_placements'])==15
    assert set(s['missing_mob_art'])=={'203','222'} and not s['mobs'] and not d['npc_markers']
    for p in d['mob_placements']+d['spawns']+d['quest_markers']:
        assert r.supports(d,p['feet_px']) and r.clear(d,p['feet_px']),p['id']
    for g in d['mob_groups']:
        lo,hi=g['walk_region_px'];y=g['feet_y_px']
        for x in range(lo,hi,6):assert r.supports(d,[x,y]) and r.clear(d,[x,y]),g['id']
        for safe in d['safe_entries']:
            a,b=safe['x_span_px'];assert hi<=a or lo>=b,('mob in safe corridor',g['id'])
    for link in d['route_links']:
        a,b=link['a_px'],link['b_px']
        assert all(r.supports(d,p) and r.clear(d,p) for p in [a,b]),link['id']
        assert abs(a[1]-b[1])<=72,link['id']
        if link['action']=='walk':
            for x in range(min(a[0],b[0]),max(a[0],b[0])+1,6):assert r.supports(d,[x,a[1]]) and r.clear(d,[x,a[1]]),link['id']
    assert len(d['overlap_regions'])==3
    for reg in d['overlap_regions']:
        x,y=reg['sample_x'],reg['lower_y_px'];assert r.clear(d,[x,y]) and r.supports(d,[x,y]) and r.supports(d,[x,reg['upper_y_px']])
        assert r.layer_crop(data,reg['id']+'_upper',(x-30,y-139,x+30,y)).getchannel('A').getextrema()==(255,255)
    gate=next(q for q in d['quest_markers'] if q['id']=='XN_HuyenMon_Outer')
    safe=next(q for q in d['safe_entries'] if q['id']=='gate_safe')
    trigger=next(q for q in d['exits'] if q['type']=='SpecialGate')
    gx,gy=gate['feet_px'];assert (min(gx,trigger['trigger_rect_px'][0])-safe['x_span_px'][0])/96==8.25
    for x in range(safe['x_span_px'][0],gx+1,6):assert r.supports(d,[x,gy]) and r.clear(d,[x,gy]),'Unsafe gate approach'
    for i,p in enumerate(s['placements']):
        im=data['assets'][r.effective_name(data,p,i)];x,y=p['xy_px']
        assert x>=0 and y>=0 and x+im.width<=W and y+im.height<=H,p['asset']
    return dict(status='APPROVED_ARTWORK',size_px=[W,H],ppu=96,local_modules=35,overlaps=3,groups=9,candidate_slots=27,bandit_missing=12,strongman_missing=15,safe_gate_approach_u=8.25,water=False,lava=False,runtime='PENDING_NOT_IMPORTED')

def generated(data):
    modules=draw_modules.assets(data,r);assert set(modules)==set(data['full_material']['catalog'])
    pending={PACKAGE/'sprites'/f'{n}.png':r.png(im) for n,im in modules.items()};del modules
    pending.update({PACKAGE/'review'/n:raw for n,raw in r.outputs(data).items()});return pending

def run(verify=False):
    checksum_guard();data=r.load();references(data);validate(data)
    pending=generated(data);approved(data,pending)
    pending.update(metadata(data,{str(p.relative_to(ROOT)):sha(raw) for p,raw in pending.items()}))
    expected={str(p) for p in pending}|{str(PACKAGE/n) for n in ['layout.json','scene.json','approval.json','README.md']}
    assert expected=={str(p) for p in PACKAGE.rglob('*') if p.is_file()},'Unexpected package file'
    assert {p.name for p in SOURCE.iterdir() if p.is_file()}=={'build.py','renderer.py','draw_modules.py','test_map.py','source.md'}
    assert not any(p.is_dir() for p in SOURCE.iterdir()),'Unexpected source directory'
    write_outputs(pending,verify);print(json.dumps(dict(verify=verify,**validate(data)),ensure_ascii=False))

if __name__=='__main__':
    cli=argparse.ArgumentParser();cli.add_argument('--verify',action='store_true');run(cli.parse_args().verify)
