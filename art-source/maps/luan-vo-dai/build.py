"""Rebuild approved Map08 only; validate every lock before any output write."""
import argparse,json
from pathlib import Path
from PIL import Image
import draw_modules as draw
import renderer as r
ROOT=r.ROOT;PACKAGE=r.PACKAGE;SOURCE=Path(__file__).resolve().parent
VERSION='luan-vo-dai-approved-v1'
SOURCE_NAMES={'build.py','renderer.py','draw_modules.py','test_map.py','source.md'}

def encoded(v):return (json.dumps(v,ensure_ascii=False,indent=2)+'\n').encode()
def canonical(v):return json.dumps(v,sort_keys=True,ensure_ascii=False,separators=(',',':')).encode()

def checksum_guard(root=None):
    root=root or ROOT;package=root/'art/maps/luan-vo-dai';source=root/'art-source/maps/luan-vo-dai'
    ledger=package/'SHA256SUMS';seen=set()
    for line in ledger.read_text().splitlines():
        h,path=line.split('  ',1);p=Path(path)
        assert not p.is_absolute() and '..' not in p.parts and path not in seen,('Invalid ledger path',path)
        seen.add(path);assert r.sha((root/p).read_bytes())==h,('Checksum differs; nothing written',path)
    required={str(p.relative_to(root)) for folder in [package,source] for p in folder.rglob('*') if p.is_file() and p!=ledger}
    required.update(r.read(package/'approval.json')['input_sha256'])
    required.add('art/maps/README.md')
    assert required<=seen,('Missing checksum lock',required-seen)

def input_hashes(data):
    paths={q['path'] for q in data['scene']['asset_catalog'].values() if not q['path'].startswith('art/maps/luan-vo-dai/')}
    paths.update(data['scene']['actor']['inputs'])
    paths.update(['art-source/maps/van-khe-thon/draw.py','art-source/maps/van-khe-thon/renderer.py'])
    return {p:r.sha((ROOT/p).read_bytes()) for p in sorted(paths)}

def data():
    value=r.load();value['approval']=r.read(PACKAGE/'approval.json');return value

def references(value):
    s=value['scene'];catalog=s['asset_catalog'];local=set(s['local_modules']);used={p['asset'] for p in s['placements']}
    assert used==set(catalog) and len(local)==40 and len(catalog)==42
    assert local=={p.stem for p in (PACKAGE/'sprites').glob('*.png')},'Unexpected/missing local module'
    assert set(catalog)-local=={'sword_rack','bow_rack'}
    assert len({q['sha256'] for q in catalog.values()})==42,'Duplicate module'
    for n,q in catalog.items():
        assert q['path']==('art/maps/luan-vo-dai/sprites/' if n in local else 'art/maps/thanh-truc-vien/sprites/')+n+'.png'
        assert r.sha((ROOT/q['path']).read_bytes())==q['sha256'],n
    return local

def validate(value):
    d,s,a=value['layout'],value['scene'],value['approval']
    assert a['version']==VERSION and a['status']=='APPROVED_ARTWORK'
    for n in ['layout','scene']:assert r.sha((PACKAGE/(n+'.json')).read_bytes())==a[n+'_sha256'],n
    assert r.sha(canonical(d))==a['gameplay_proposal_sha256']
    assert r.sha(canonical(s['placements']))==a['placement_sha256']
    assert d['dimensions']['native_px']==[2880,1440] and d['dimensions']['ppu']==96 and d['family']=='Forest'
    assert d['surfaces']==[dict(id='court',x_span_px=[144,2736],y_px=1008,kind='SOLID_TOP',one_way=False)]
    assert [p['rect_px'] for p in d['solid_regions']]==[[144,1008,2592,432],[0,0,144,1440],[2736,0,144,1440]]
    assert [p['feet_px'] for p in d['match_spawns']]==[[1008,1008],[1872,1008]]
    assert [p['facing'] for p in d['match_spawns']]==['right','left']
    assert (1872-1008)/96==9 and (2736-144)/96==27 and 1008-144==2736-1872
    assert not any(d[k] for k in ['overlap_regions','one_way_regions','safe_anchors','safe_zones','npc_markers','mob_placements','quest_markers','edge_exits'])
    assert not d['collision_proposal']['auto_from_sprite'] and not d['route']['jump_required'] and not d['world_graph']['map07_connection']
    for p in s['placements']:
        w,h=s['asset_catalog'][p['asset']]['size_px'];x,y=p['xy_px']
        assert 0<=x and 0<=y and x+w<=2880 and y+h<=1440,p
        assert p['collision']=='NONE' and p['surface'] is None
    for im in value['assets'].values():assert im.mode=='RGBA' and set(im.getchannel('A').getdata())<={0,255}
    return dict(local_modules=40,shared_modules=2,placements=97,review_pngs=19,surfaces=1,spawns=2,court_width_u=27,spawn_gap_u=9,overlap=0,one_way=0,safe_anchors=0,approved_panorama='byte_identical',runtime='PENDING_NOT_IMPORTED_NOT_BALANCE_CERTIFIED')

def generated(value):
    modules=draw.assets();assert list(modules)==value['scene']['local_modules'],'Generator inventory differs'
    for n,im in modules.items():assert r.sha(r.png(im))==value['scene']['asset_catalog'][n]['sha256'],('Module drift; nothing written',n)
    value['assets']=dict(value['assets'],**modules)
    pending={PACKAGE/'sprites'/f'{n}.png':r.png(im) for n,im in modules.items()}
    pending.update({PACKAGE/'review'/n:raw for n,raw in r.outputs(value).items()})
    return pending

def assert_outputs(pending,approval):
    expected={str(p.relative_to(ROOT)) for p in pending}
    assert expected==set(approval['locked_outputs']),'Approved output set differs; nothing written'
    for p,h in approval['locked_outputs'].items():assert r.sha(pending[ROOT/p])==h,('Approved output drift; nothing written',p)

def approved(value,pending):
    a=value['approval'];assert input_hashes(value)==a['input_sha256'],'Approved shared input differs'
    assert_outputs(pending,a)
    raw=pending[PACKAGE/'review/panorama.png'];assert r.sha(raw)==a['panorama_sha256']
    import io
    with Image.open(io.BytesIO(raw)) as im:
        assert list(im.size)==a['dimensions_px'] and r.sha(im.convert('RGBA').tobytes())==a['panorama_rgba_sha256']
    for name,h in a['visual_alpha_sha256'].items():assert r.sha(r.layer(value,name).getchannel('A').tobytes())==h,name
    return a

def metadata(value,pending):
    a=value['approval'];sources={str(p.relative_to(ROOT)):r.sha(p.read_bytes()) for p in sorted(SOURCE.iterdir()) if p.is_file()}
    deps=input_hashes(value);out={str(p.relative_to(ROOT)):r.sha(raw) for p,raw in pending.items()}
    font=Path('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf')
    manifest=dict(id='luan-vo-dai',version=VERSION,status='APPROVED_ARTWORK',reviewer=a['reviewer'],approved_from=a['approved_from'],approval_scope=a['approval_scope'],family='Forest',dimensions=value['layout']['dimensions'],
      local_modules=value['scene']['local_modules'],asset_catalog=value['scene']['asset_catalog'],shared_dependencies=deps,input_sha256=deps,source_sha256=sources,outputs=out,
      layout_sha256=a['layout_sha256'],scene_sha256=a['scene_sha256'],approval_sha256=r.sha((PACKAGE/'approval.json').read_bytes()),checks=validate(value),
      environment=dict(font_path=str(font),font_sha256=r.sha(font.read_bytes())),missing_art={},animation='NONE',runtime='PENDING_NOT_IMPORTED',
      frozen_metadata='layout/scene and retained QA labels preserve Polish02 bytes; approval.json owns current approval; all gameplay coordinates/proposals remain PROPOSAL',
      reference_scope='NSO and seven approved maps documented in source.md; no reference/before-after/panorama raster input')
    pending[PACKAGE/'manifest.json']=encoded(manifest)
    ledger=dict(deps,**sources,**{str(p.relative_to(ROOT)):r.sha(raw) for p,raw in pending.items()})
    for p in [PACKAGE/'layout.json',PACKAGE/'scene.json',PACKAGE/'approval.json',PACKAGE/'README.md',ROOT/'art/maps/README.md']:ledger[str(p.relative_to(ROOT))]=r.sha(p.read_bytes())
    pending[PACKAGE/'SHA256SUMS']=''.join(f'{h}  {p}\n' for p,h in sorted(ledger.items())).encode()
    return pending

def write_outputs(pending,verify=False):
    for p,raw in pending.items():
        if verify:assert p.exists() and p.read_bytes()==raw,('Not reproducible',str(p))
        elif p.read_bytes()!=raw:p.write_bytes(raw)

def run(verify=False):
    checksum_guard();value=data();references(value);checks=validate(value)
    pending=generated(value);approved(value,pending);metadata(value,pending)
    assert set(SOURCE_NAMES)=={p.name for p in SOURCE.iterdir()},'Unexpected source artifact'
    expected=set(pending)|{PACKAGE/n for n in ['layout.json','scene.json','approval.json','README.md']}
    assert expected=={p for p in PACKAGE.rglob('*') if p.is_file()},'Unexpected package artifact'
    # Approval of the complete candidate and dependencies precedes the first possible write.
    write_outputs(pending,verify)
    print(json.dumps(dict(verify=verify,version=VERSION,status='APPROVED_ARTWORK',**checks),ensure_ascii=False))
if __name__=='__main__':
    cli=argparse.ArgumentParser();cli.add_argument('--verify',action='store_true');run(cli.parse_args().verify)
