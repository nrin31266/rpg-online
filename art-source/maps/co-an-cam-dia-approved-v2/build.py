"""Canonical approved-v2 rebuild. No preview paths/cache required at runtime or build time."""
import sys,copy,argparse,json
from pathlib import Path
from PIL import Image
ROOT=Path(__file__).resolve().parents[3]
sys.path.insert(0,str(ROOT/'art-source/map-integration'))
import export_map07 as base
import terrain_height_audit as audit
import layout as topology
import draw_modules as art
PACKAGE=ROOT/'art/maps/co-an-cam-dia-approved-v2';OUT=ROOT/'art-source/map-integration/exports/co-an-cam-dia-approved-v2'
write=base.write
EXPECTED_RGBA='35523b8fc56200ad3b148d1bb1f9e508607839c7021e3dddb64aeb24bea9e97c'
def graph(scene,locks):
 table=base.shared.AssetTable(OUT);keys={}
 for name,p in scene['asset_catalog'].items():
  with Image.open(ROOT/p['path']) as f:keys[name]=table.add(f.convert('RGBA'),p['path'],dict(kind='authored_native_module',name=name,provenance=p['provenance']))
 commands=[]
 for group in scene['environment']['render_groups']:
  for p in scene['placements']:
   if p['group']!=group:continue
   w,h=scene['asset_catalog'][p['asset']]['size_px'];x,y=p['xy_px']
   commands.append(dict(order=len(commands),asset=keys[p['asset']],x=x,y=y,width=w,height=h,anchorPx=[0,0],pivot=[0,1],scale=[1,1],mirrorX=False,crop=[0,0,w,h],operation=len(commands),context=[dict(file='art-source/maps/co-an-cam-dia-approved-v2/draw_modules.py',method='build',group=group,module=p['asset'])],passName=group,frameAssets=[]))
 environment=art.render(scene)
 document=dict(schema='huyen-lo-resolved-artwork-v1',adapter='map07-height-v2',mapId='mock_coancamdia',targetRoot='MapRoot_MockCoAnCamDia',width=18144,height=4032,ppu=96,gridPx=72,frameCount=1,frameSeconds=.18,artworkVersion='co-an-cam-dia-approved-v2',role='environment',referenceActors=[],referenceEqualsEnvironment=True,assets=list(table.items.values()),commands=commands,operations=[],phaseRgbaSha256=[base.shared.sha(environment.tobytes())],sourceLocks=locks,locks=[dict(path=p,sha256=h) for p,h in locks.items()],exporter=dict(path=str(Path(__file__).relative_to(ROOT)),sha256=base.shared.sha(Path(__file__).read_bytes())))
 assert base.shared.reconstruct(document).tobytes()==environment.tobytes(),'Render graph differs from V2 canonical compositor'
 write(OUT/'assembly.json',document);return document,environment

def build():
 locks=base.guard();runtime=base.read(PACKAGE/'approval.json')['runtime'];d=topology.build();write(PACKAGE/'layout.json',d);scene=art.build(d)
 # Retained approved-v1 module bytes become explicit canonical package inputs.
 for name,rec in scene['asset_catalog'].items():
  old=ROOT/rec['path'];path=PACKAGE/'sprites'/(name+'.png')
  if old!=path:base.shared.write_if_changed(path,old.read_bytes())
  rec['path']=str(path.relative_to(ROOT));assert base.shared.sha(path.read_bytes())==rec['sha256']
 write(PACKAGE/'scene.json',scene)
 for q in [Path(__file__),Path(topology.__file__),Path(art.__file__),Path(base.__file__),Path(base.shared.__file__),Path(audit.__file__),PACKAGE/'layout.json',PACKAGE/'scene.json',PACKAGE/'approval.json']:
  locks[str(q.relative_to(ROOT))]=base.shared.sha(q.read_bytes())
 for rec in scene['asset_catalog'].values():locks[rec['path']]=rec['sha256']
 doc,image=graph(scene,locks);assert doc['phaseRgbaSha256']==[EXPECTED_RGBA]
 report=audit.audit(d,topology.ROLES,{'player':dict(heightPx=129.6,widthPx=62.4,headroomPx=18),'guardLinhBienAboveFeet':dict(heightPx=333,widthPx=727,headroomPx=18),'bossAboveFeet':dict(heightPx=248.4,widthPx=456.55,headroomPx=18)})
 report.update(layoutPath=str((PACKAGE/'layout.json').relative_to(ROOT)),layoutSha256=base.shared.sha((PACKAGE/'layout.json').read_bytes()));write(PACKAGE/'height-audit.json',report)
 oldwrite=base.write
 try:
  base.write=lambda p,v:None;physics=base.geometry(dict(layout=d),locks,OUT,PACKAGE/'layout.json')
 finally:base.write=oldwrite
 for reg in d['overlap_regions']:
  if 'middle_y_px' in reg:physics['samples'].append(dict(id=reg['id']+'_middle',feet=[reg['sample_x'],reg['middle_y_px']]))
 physics.update(runtimeStatus=runtime,limitations=['Exact user-approved Height V2 geometry; original actors and local gameplay bound separately.','Upper bodies opaque; only authored top edges collide. No DropThrough/new mechanics/Boss platforms.']);write(OUT/'physics.json',physics)
 base.shared.write_if_changed(PACKAGE/'review/panorama.png',base.shared.png(image))
 manifest=dict(id='co-an-cam-dia',version='co-an-cam-dia-approved-v2',status='APPROVED_ARTWORK',runtime=runtime,dimensions=d['dimensions'],ppu=96,modules=scene['asset_catalog'],source_sha256={str(q.relative_to(ROOT)):base.shared.sha(q.read_bytes()) for q in [Path(__file__),Path(topology.__file__),Path(art.__file__)]},input_sha256=locks,phase_rgba_sha256=doc['phaseRgbaSha256'],approved_from='map07-height-v2',module_only=True)
 write(PACKAGE/'manifest.json',manifest)
 paths=[q for q in PACKAGE.rglob('*') if q.is_file() and q.name!='SHA256SUMS']+list(Path(__file__).parent.glob('*.py'))+[OUT/'assembly.json',OUT/'physics.json']
 ledger=dict(locks);ledger.update({str(q.relative_to(ROOT)):base.shared.sha(q.read_bytes()) for q in paths})
 base.shared.write_if_changed(PACKAGE/'SHA256SUMS',''.join(h+'  '+n+'\n' for n,h in sorted(ledger.items())).encode())
 print('PASS canonical approved-v2 rebuild;40module,70placements,37surfaces,exact approved RGBA; no preview/cache inputs')
if __name__=='__main__':
 parser=argparse.ArgumentParser();parser.add_argument('--verify',action='store_true');args=parser.parse_args()
 if args.verify:
  def check(path,raw):assert Path(path).read_bytes()==raw,('Canonical rebuild differs',str(path))
  base.shared.write_if_changed=check
 build()
