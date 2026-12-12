"""Promote exact approved Height V2 with independent canonical source, never mutate review history."""
import argparse,json,subprocess,copy
from pathlib import Path
from PIL import Image
import export_map07 as base
ROOT=base.ROOT;PREVIEW=ROOT/'art-source/map-integration/previews/map07-height-v2';PACKAGE=ROOT/'art/maps/co-an-cam-dia-approved-v2';SOURCE=ROOT/'art-source/maps/co-an-cam-dia-approved-v2';OUTPUT=ROOT/'art-source/map-integration/exports/co-an-cam-dia-approved-v2';VERSION='co-an-cam-dia-approved-v2';read=base.read;write=base.write;sha=base.shared.sha

def promote():
 base.guard();doc=read(PREVIEW/'exports/assembly.json')
 for lock in doc['locks']:assert sha((ROOT/lock['path']).read_bytes())==lock['sha256'],lock['path']
 assert read(PREVIEW/'verification/verification.json')['nativeParity']['changedPixels']==0
 previous=read(PACKAGE/'approval.json') if (PACKAGE/'approval.json').exists() else {}
 gameplay=previous.get('gameplay_approval') if previous.get('runtime')=='GAMEPLAY_APPROVED' else None
 runtime='GAMEPLAY_APPROVED' if gameplay else 'GAMEPLAY_REVIEW_PENDING'
 history={str(p.relative_to(ROOT)):sha(p.read_bytes()) for folder in [base.PACKAGE,PREVIEW] for p in folder.rglob('*') if p.is_file()}
 approval=dict(version=VERSION,status='APPROVED_ARTWORK',runtime=runtime,reviewer='Người dùng',approved_date='2026-12-11',approved_from='map07-height-v2',approval_scope='Exact Height V2 artwork, Ancient architecture, geometry, multi-level routes, four overlaps, two bridges, sanctum and Boss court approved; real gameplay integration authorized and pending user review.',dimensions_px=[18144,4032],ppu=96,phase_rgba_sha256=doc['phaseRgbaSha256'],history_sha256=history,layout_sha256=sha((PREVIEW/'layout.json').read_bytes()),source_package='co-an-cam-dia-approved-v1 / Final Polish03 and Height V1/V2 preserved')
 if gameplay:
  approval['gameplay_approval']=gameplay
  approval['approval_scope']=approval['approval_scope'].replace('real gameplay integration authorized and pending user review.','real gameplay integration explicitly user-approved.')
 write(PACKAGE/'approval.json',approval)
 (PACKAGE/'README.md').write_text('# Cổ Ấn Cấm Địa — approved-v2\n\nExact Height V2 được người dùng duyệt11/12/2026. Canvas18144×4032,PPU96,189×42u;37surface IDs,4overlap,2khu3tầng,2cầu,3routehai chiều. Không thay geometry/pixel.\n\nGameplay: RUNTIME_STATUS. Source canonical riêng, không cần cache/preview khi rebuild: `artifacts/macos-dev/python art-source/maps/co-an-cam-dia-approved-v2/build.py --verify`.\n'.replace('RUNTIME_STATUS',runtime))
 subprocess.run([__import__('sys').executable,str(SOURCE/'build.py')],check=True,cwd=ROOT)
 for name in ['surface-connectivity.json','mob-placement-proposal.json','spatial-proposal.json','boss-audit.json','combat-spaces.json','design-audit.json']:
  base.shared.write_if_changed(PACKAGE/name,(PREVIEW/name).read_bytes())
 # Extend the ledger only with copied approved graph/proposal data; source rebuild also inventories it.
 subprocess.run([__import__('sys').executable,str(SOURCE/'build.py')],check=True,cwd=ROOT)
 verify()
def verify():
 a=read(PACKAGE/'approval.json');assert a['version']==VERSION
 for p,h in a['history_sha256'].items():assert sha((ROOT/p).read_bytes())==h,p
 for name in ['layout.json','surface-connectivity.json','mob-placement-proposal.json','spatial-proposal.json','boss-audit.json','combat-spaces.json','design-audit.json']:assert (PACKAGE/name).read_bytes()==(PREVIEW/name).read_bytes(),name
 old=read(PREVIEW/'exports/assembly.json');new=read(OUTPUT/'assembly.json')
 for key in ['commands','phaseRgbaSha256','frameCount','frameSeconds']:
  if key=='commands':
   for p,q in zip(old[key],new[key]):assert {k:v for k,v in p.items() if k!='context'}=={k:v for k,v in q.items() if k!='context'}
  else:assert old[key]==new[key],key
 before=read(PREVIEW/'exports/physics.json');after=read(OUTPUT/'physics.json')
 for k in ['solids','oneWays','samples','routes','mergeCoplanarOneWays','cameraRect','water']:assert before[k]==after[k],k
 image=base.shared.reconstruct(new)
 with Image.open(PREVIEW/'review/environment.png') as im:assert image.tobytes()==im.convert('RGBA').tobytes()
 for p,h in new['sourceLocks'].items():assert 'previews/' not in p and sha((ROOT/p).read_bytes())==h,p
 for line in (PACKAGE/'SHA256SUMS').read_text().splitlines():h,p=line.split('  ',1);assert sha((ROOT/p).read_bytes())==h,p
 print('PASS exact Height V2 -> canonical approved-v2; physics/graph/history frozen;0pixel difference; no preview dependencies')
if __name__=='__main__':
 p=argparse.ArgumentParser();p.add_argument('--verify',action='store_true');a=p.parse_args();verify() if a.verify else promote()
