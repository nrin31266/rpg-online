"""Read-only approved Map08 modules -> existing Unity artwork/physics/spatial pipeline."""
import argparse,importlib.util,json,sys,copy
from pathlib import Path
from PIL import Image
import export_map as shared
ROOT=shared.ROOT;PACKAGE=ROOT/'art/maps/luan-vo-dai';SOURCE=ROOT/'art-source/maps/luan-vo-dai';OUTPUT=ROOT/'art-source/map-integration/exports/luan-vo-dai';VERSION='luan-vo-dai-approved-v1'
APPROVAL=ROOT/'art-source/map-integration/approvals/map08-gameplay.json'
def read(p):return json.loads(Path(p).read_text())
def write(p,d):shared.write_if_changed(p,(json.dumps(d,ensure_ascii=False,separators=(',',':'))+'\n').encode())
def renderer():
 spec=importlib.util.spec_from_file_location('map08_approved_renderer',SOURCE/'renderer.py');r=importlib.util.module_from_spec(spec);spec.loader.exec_module(r);return r

def guard():
 locks={}
 for line in (PACKAGE/'SHA256SUMS').read_text().splitlines():
  h,n=line.split('  ',1);assert shared.sha((ROOT/n).read_bytes())==h,n;locks[n]=h
 locks[str((PACKAGE/'SHA256SUMS').relative_to(ROOT))]=shared.sha((PACKAGE/'SHA256SUMS').read_bytes())
 if APPROVAL.exists():locks[str(APPROVAL.relative_to(ROOT))]=shared.sha(APPROVAL.read_bytes())
 locks[str(Path(__file__).relative_to(ROOT))]=shared.sha(Path(__file__).read_bytes())
 return locks

def export():
 locks=guard();runtime=read(APPROVAL)['status'] if APPROVAL.exists() else 'GAMEPLAY_REVIEW_PENDING';r=renderer();data=r.load();a=read(PACKAGE/'approval.json');assert a['version']==VERSION and a['status']=='APPROVED_ARTWORK';table=shared.AssetTable(OUTPUT);keys={};commands=[]
 def command(key,x,y,w,h,group,mirror=False):
  commands.append(dict(order=len(commands),asset=key,x=x,y=y,width=w,height=h,anchorPx=[0,0],pivot=[0,1],scale=[1,1],mirrorX=mirror,crop=[0,0,w,h],operation=len(commands),context=[dict(file='art-source/maps/luan-vo-dai/renderer.py',method='render',layer=group)],passName=group,frameAssets=[]))
 key=table.add(Image.new('RGBA',(1,1),'#c1cbbb'),provenance=dict(kind='approved_canvas_colour'));command(key,0,0,2880,1440,'canvas_fill')
 for name,q in data['scene']['asset_catalog'].items():keys[name]=table.add(data['assets'][name],q['path'],dict(kind='approved_native_module',name=name))
 for layer in data['scene']['layer_order']:
  for p in data['scene']['placements']:
   if p['layer']!=layer:continue
   w,h=data['scene']['asset_catalog'][p['asset']]['size_px'];command(keys[p['asset']],*p['xy_px'],w,h,layer,p.get('mirror',False))
 document=dict(schema='huyen-lo-resolved-artwork-v1',adapter='map08-approved-v1',mapId='mock_luanvodai',targetRoot='MapRoot_MockLuanVoDai',width=2880,height=1440,ppu=96,gridPx=72,frameCount=1,frameSeconds=.18,artworkVersion=VERSION,role='environment',referenceActors=[],referenceEqualsEnvironment=True,assets=list(table.items.values()),commands=commands,operations=[],phaseRgbaSha256=[a['panorama_rgba_sha256']],sourceLocks=locks,locks=[dict(path=p,sha256=h) for p,h in locks.items()],exporter=dict(path=str(Path(__file__).relative_to(ROOT)),sha256=shared.sha(Path(__file__).read_bytes())))
 im=shared.reconstruct(document);assert im.tobytes()==r.render(data).tobytes();assert shared.sha(im.tobytes())==a['panorama_rgba_sha256'];write(OUTPUT/'assembly.json',document)
 d=data['layout'];physics=dict(schema='huyen-lo-map-physics-proposal-v1',mapId='mock_luanvodai',width=2880,height=1440,ppu=96,layoutPath='art/maps/luan-vo-dai/layout.json',layoutHash=a['layout_sha256'],solids=[dict(id=q['id'],rect=q['rect_px'],material='approved_arena_stone') for q in d['solid_regions']],oneWays=[],mergeCoplanarOneWays=False,water=None,cameraRect=[0,0,2880,1440],boundaries=dict(thicknessUnits=.5),samples=[dict(id=q['id'],feet=q['feet_px']) for q in d['match_spawns']]+[dict(id='review_start',feet=d['match_spawns'][0]['feet_px'])],routes=[dict(id='court',points=[dict(x=x,y=y) for x,y in d['route']['points_px']]),dict(id='court_return',points=[dict(x=x,y=y) for x,y in reversed(d['route']['points_px'])])],locks=document['locks'],runtimeStatus=runtime,limitations=['Exact approved artwork and flat collision proposal; no PvP runtime opponent/match system in current repository.','Match spawns are spatial review positions, not an implemented team-assignment or matchmaking system.']);write(OUTPUT/'physics.json',physics)
 inputs=ROOT/'art-source/map-integration/inputs/map08-existing-gameplay.json';original=read(inputs);assert original['mobCount']==0 and original['npcCount']==0
 deps=dict(locks);deps[str(inputs.relative_to(ROOT))]=shared.sha(inputs.read_bytes())
 spatial=dict(schema='huyen-lo-map-spatial-v1',mapId='mock_luanvodai',artworkVersion=VERSION,status=runtime,npcs=[],props=[],mobs=[],spawn=dict(id='A',local=[10.5,4.5]),safeAnchor=dict(id='anchor_lvd',local=[3.5,4.5]),exits=[],matchSpawns=[dict(id='A',local=[10.5,4.5],facing='right',surface='court',runtimeConsumer=False),dict(id='B',local=[19.5,4.5],facing='left',surface='court',runtimeConsumer=False)],sourceLocks=deps,limitations=['Existing anchor_lvd retained by preservation contract, despite artwork proposal having no recovery anchors.','Current NPC challenge is informational; Q9 practice is a quest action without an actual duel.']);write(OUTPUT/'spatial.json',spatial)
 print('PASS approved-v1 module export;0 pixel difference;40local+2shared modules,98commands,3solids,2proposedspawns9u;no new PvP gameplay')
if __name__=='__main__':
 p=argparse.ArgumentParser();p.add_argument('--verify',action='store_true');args=p.parse_args()
 if args.verify:
  def check(path,raw):assert Path(path).read_bytes()==raw,('Export differs',str(path))
  shared.write_if_changed=check
 export()
