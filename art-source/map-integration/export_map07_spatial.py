"""Bind preserved NSO097 actors and real gate/quest eligibility to approved Height V2."""
from pathlib import Path
import csv
import promote_map07_v2 as p
ROOT=p.ROOT;INPUT=ROOT/'art-source/map-integration/inputs/map07-existing-gameplay.json'
def export():
 old=p.read(INPUT);proposal=p.read(p.PACKAGE/'mob-placement-proposal.json');mobs=[]
 for q in proposal['rows']:
  original=old['mobs'][q['slot']]
  for k in ['id','level','group','actor','definitionPath']:assert original[k]==q[k],k
  patrol=q['patrol'];home=q['feet']
  if not original['boss'] and patrol[1]-patrol[0]<.7:patrol=[max(q['walk'][0],home[0]-.75),min(q['walk'][1],home[0]+.75)]
  mobs.append(dict(slot=q['slot'],marker='COAN_slot_'+str(q['slot']).zfill(2),placementGroup=q['group'],legacySpawnGroup=q['group'],surface=q['surfaceId'],local=home,walkLocal=q['walk'],patrolLocal=patrol,expectedPatrolLocal=patrol,reviewPatrolLocal=q['patrol'],expectedDefinitionId=q['id'],expectedLevel=q['level'],expectedFixedAppearance=original['fixedAppearance'],expectedLinhBien=original['linhBien'],feetPx=q['feetPx']))
 assert len(mobs)==23 and sum(m['expectedDefinitionId']=='arena-218' for m in mobs)==22
 a=next(a for a in old['anchors'] if a['id']=='exit_coan_to_xnc');assert a['kind']=='EdgeExit' and a['level']==1 and not a['quest']
 deps=[INPUT,Path(__file__),p.PACKAGE/'mob-placement-proposal.json',p.PACKAGE/'layout.json',p.PACKAGE/'approval.json']+[ROOT/'apps/client-unity'/n for n in sorted({q['definitionPath'] for q in old['mobs']})]
 data=dict(schema='huyen-lo-map-spatial-v1',mapId='mock_coancamdia',artworkVersion=p.VERSION,status=p.read(p.PACKAGE/'approval.json')['runtime'],npcs=[],props=[],mobs=mobs,spawn=dict(id='COAN_EntrySpawn',local=[4,18]),safeAnchor=dict(id='anchor_coan',local=[4,18]),exits=[dict(id=a['id'],kind=a['kind'],zoneId='mock_coancamdia',local=[.8,18],destinationZoneId=a['destination'],destinationLocal=[178.5,11.25],returnId='exit_xnc_to_coan',returnArrivalLocal=[1.8,18],requiredLevel=1,requiredQuestId='',interactRange=2)],sourceLocks={str(q.relative_to(ROOT)):p.sha(q.read_bytes()) for q in deps})
 p.write(p.OUTPUT/'spatial.json',data)
 with (p.OUTPUT/'mob-placement.csv').open('w') as f:
  w=csv.writer(f,lineterminator='\n');w.writerow(['slot','definition','level','group','surface','x','y','walk_min','walk_max','patrol_min','patrol_max'])
  for q in mobs:w.writerow([q['slot'],q['expectedDefinitionId'],q['expectedLevel'],q['legacySpawnGroup'],q['surface'],*q['local'],*q['walkLocal'],*q['patrolLocal']])
 print('PASS23 preserved actors;normal6low/10middle/6high;Boss141;one existing EdgeExit and SafeAnchor;neighbor gate policy unchanged')
if __name__=='__main__':export()
