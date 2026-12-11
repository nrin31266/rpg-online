"""Build/verify isolated Map07 Height V2 native modules, render graph and real physics."""
import argparse,json,copy
from pathlib import Path
from PIL import Image,ImageDraw
import export_map07 as base
import terrain_height_audit as audit
import map07_v2_layout as topology
import map07_v2_art as art
ROOT=base.ROOT;PREVIEW=topology.PREVIEW;OUT=PREVIEW/'exports';write=base.write

def graph(scene,locks):
 table=base.shared.AssetTable(OUT);keys={}
 for name,p in scene['asset_catalog'].items():
  with Image.open(ROOT/p['path']) as f:keys[name]=table.add(f.convert('RGBA'),p['path'],dict(kind='authored_native_module',name=name,provenance=p['provenance']))
 commands=[]
 for group in scene['environment']['render_groups']:
  for p in scene['placements']:
   if p['group']!=group:continue
   w,h=scene['asset_catalog'][p['asset']]['size_px'];x,y=p['xy_px']
   commands.append(dict(order=len(commands),asset=keys[p['asset']],x=x,y=y,width=w,height=h,anchorPx=[0,0],pivot=[0,1],scale=[1,1],mirrorX=False,crop=[0,0,w,h],operation=len(commands),context=[dict(file='art-source/map-integration/map07_v2_art.py',method='build',group=group,module=p['asset'])],passName=group,frameAssets=[]))
 environment=art.render(scene)
 document=dict(schema='huyen-lo-resolved-artwork-v1',adapter='map07-height-v2',mapId='mock_coancamdia',targetRoot='MapRoot_MockCoAnCamDia',width=18144,height=4032,ppu=96,gridPx=72,frameCount=1,frameSeconds=.18,artworkVersion='map07-height-v2',role='environment',referenceActors=[],referenceEqualsEnvironment=True,assets=list(table.items.values()),commands=commands,operations=[],phaseRgbaSha256=[base.shared.sha(environment.tobytes())],sourceLocks=locks,locks=[dict(path=p,sha256=h) for p,h in locks.items()],exporter=dict(path=str(Path(__file__).relative_to(ROOT)),sha256=base.shared.sha(Path(__file__).read_bytes())))
 assert base.shared.reconstruct(document).tobytes()==environment.tobytes(),'Render graph differs from V2 canonical compositor'
 write(OUT/'assembly.json',document);return document,environment

def build():
 locks=base.guard();layout=topology.build();write(PREVIEW/'layout.json',layout);scene=art.build(layout);write(PREVIEW/'scene.json',scene)
 report=audit.audit(layout,topology.ROLES,{'player':dict(heightPx=129.6,widthPx=62.4,headroomPx=18),'guardLinhBienAboveFeet':dict(heightPx=333,widthPx=727,headroomPx=18),'bossAboveFeet':dict(heightPx=248.4,widthPx=456.55,headroomPx=18)})
 report.update(layoutPath=str((PREVIEW/'layout.json').relative_to(ROOT)),layoutSha256=base.shared.sha((PREVIEW/'layout.json').read_bytes()))
 write(OUT/'height-audit.json',report)
 for p in [Path(__file__),Path(topology.__file__),Path(art.__file__),Path(base.__file__),Path(audit.__file__),Path(base.shared.__file__),PREVIEW/'layout.json',PREVIEW/'scene.json',OUT/'height-audit.json']:
  locks[str(p.relative_to(ROOT))]=base.shared.sha(p.read_bytes())
 for rec in scene['asset_catalog'].values():locks[rec['path']]=rec['sha256']
 document,environment=graph(scene,locks)
 # The base adapter returns data and writes an intermediate Map07 review proposal.
 # Only publish the final V2 data once, so --verify compares final outputs, never intermediates.
 original_write=base.write
 try:
  base.write=lambda path,data:None
  physics=base.geometry(dict(layout=layout),locks,OUT,PREVIEW/'layout.json')
 finally:base.write=original_write
 physics['runtimeStatus']='HEIGHT_V2_REVIEW_PENDING';physics['limitations']=['Independent V2: gameplay logic/actors and production binding unchanged.','All upper bodies remain visually opaque; collision only on authored tops.','No DropThrough, no Boss platform, no environmental hazards.']
 for reg in layout['overlap_regions']:
  if 'middle_y_px' in reg:physics['samples'].append(dict(id=reg['id']+'_middle',feet=[reg['sample_x'],reg['middle_y_px']]))
 write(OUT/'physics.json',physics)
 for name,im in [('environment',environment),('height-audit',audit.overlay(environment,report))]:base.shared.write_if_changed(PREVIEW/'review'/(name+'.png'),base.shared.png(im))
 overlay=environment.copy();dr=ImageDraw.Draw(overlay)
 for p in physics['solids']:
  x,y,w,h=p['rect'];dr.rectangle((x,y,x+w-1,y+h-1),outline='#edb780',width=5)
 for p in physics['oneWays']:dr.line((p['x0'],p['y'],p['x1']-1,p['y']),fill='#88e4d1',width=6)
 base.shared.write_if_changed(PREVIEW/'review/collider-overlay.png',base.shared.png(overlay))
 comparisons=[('APPROVED-V1 / immutable',ROOT/'art/maps/co-an-cam-dia/review/panorama.png'),('HEIGHT-V1 / not approved / immutable',ROOT/'art-source/map-integration/previews/map07-height-v1/review/environment.png'),('HEIGHT-V2 / REVIEW_PENDING',PREVIEW/'review/environment.png')]
 board=Image.new('RGB',(2016,1500),'#202e35');dr=ImageDraw.Draw(board)
 for i,(label,p) in enumerate(comparisons):
  with Image.open(p) as f:board.paste(f.convert('RGB').resize((2016,448),Image.Resampling.NEAREST),(0,500*i+40))
  dr.text((16,500*i+12),label,fill='white')
 base.shared.write_if_changed(PREVIEW/'review/three-versions.png',base.shared.png(board))
 stats={}
 for lane,rows in topology.LANES.items():stats[lane]=dict(surfaces=len(rows),variationU=sum(abs(a[2]-b[2]) for a,b in zip(rows,rows[1:])),forwardRises=sum(a[2]<b[2] for a,b in zip(rows,rows[1:])),returnRises=sum(a[2]>b[2] for a,b in zip(rows,rows[1:])),maxRisePx=max(abs(a[2]-b[2])*96 for a,b in zip(rows,rows[1:])),flatRunsU=[b-a for a,b,h in rows])
 write(PREVIEW/'design-audit.json',dict(lanes=stats,surfaces=len(layout['surfaces']),physicalSurfaces=len(physics['solids'])+len(physics['oneWays']),overlaps=4,threeLevelRegions=2,twoLevelRegions=2,bridges=layout['bridges'],routes=6,bossCourtWidthU=43.5,notes='Geometry counts only; continuous motor traversal and user review decide acceptance.'))
 manifest=dict(schema='huyen-lo-map07-height-v2-modules-v1',status='REVIEW_PENDING',ppu=96,pixelCluster=3,source='Native procedural Pillow + accepted Ancient modules; no AI or NSO bitmap used',moduleCount=len(scene['asset_catalog']),placements=len(scene['placements']),modules=scene['asset_catalog'],dependencies=locks)
 write(PREVIEW/'manifest.json',manifest)
 # A ledger of authored inputs and deterministic outputs; evidence/captures are intentionally excluded.
 paths=[Path(__file__),Path(topology.__file__),Path(art.__file__),PREVIEW/'layout.json',PREVIEW/'scene.json',PREVIEW/'manifest.json',PREVIEW/'design-audit.json']+sorted((PREVIEW/'sprites').glob('*.png'))+sorted(OUT.glob('*.json'))+[PREVIEW/'review/environment.png']
 raw=''.join(base.shared.sha(p.read_bytes())+'  '+str(p.relative_to(ROOT))+'\n' for p in paths);base.shared.write_if_changed(PREVIEW/'SHA256SUMS',raw.encode())
 print(json.dumps(dict(modules=len(scene['asset_catalog']),placements=len(scene['placements']),surfaces=len(layout['surfaces']),colliderTops=len(physics['solids'])+len(physics['oneWays']),canonicalRgba=document['phaseRgbaSha256'][0],pythonParityPixels=0)))
if __name__=='__main__':
 p=argparse.ArgumentParser();p.add_argument('--verify',action='store_true');args=p.parse_args()
 if args.verify:
  def check(path,raw):
   assert Path(path).read_bytes()==raw,('Rebuild differs',str(path))
  base.shared.write_if_changed=check
 build()
