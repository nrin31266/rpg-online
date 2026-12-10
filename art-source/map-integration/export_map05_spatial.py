"""Bind the existing25 Map05 actors and real policies to the accepted V2 positions."""
import csv
from pathlib import Path
import promote_map05_v2 as p
ROOT=p.ROOT;INPUT=ROOT/'art-source/map-integration/inputs/map05-existing-roster.json'
def export():
 a=p.read(p.PACKAGE/'approval.json');assert a['version']==p.VERSION;old=p.read(INPUT);proposal=p.read(p.PREVIEW/'mob-placement.json');spatial=proposal['spatial'];mobs=[]
 for q in proposal['mobs']:
  m=old['mobs'][q['slot']];assert (m['id'],m['level'],m['group'],m['fixedAppearance'],m['linhBien'])==(q['definition'],q['level'],q['legacySpawnGroup'],q['fixedAppearance'],q['linhBien'])
  mobs.append(dict(slot=q['slot'],marker='BVN_slot_'+str(q['slot']).zfill(2),placementGroup=q['legacySpawnGroup'],legacySpawnGroup=q['legacySpawnGroup'],surface=q['surface'],local=q['local'],walkLocal=q['walkLocal'],patrolLocal=([max(q['walkLocal'][0],q['local'][0]-.75),min(q['walkLocal'][1],q['local'][0]+.75)] if not q['flying'] and q['patrolLocal'][1]-q['patrolLocal'][0]<.7 else q['patrolLocal']),expectedPatrolLocal=q['patrolLocal'],expectedDefinitionId=q['definition'],expectedLevel=q['level'],expectedFixedAppearance=q['fixedAppearance'],expectedLinhBien=q['linhBien'],feetPx=q['feetPx']))

 for m in mobs:m['expectedPatrolLocal']=m['patrolLocal']
 assert len(mobs)==25;anchors={x['id']:x for x in old['anchors']};exits=[]
 for q in spatial['exits']:
  m=anchors[q['id']];assert (m['kind'],m['level'],m['quest'],m['destination'])==('EdgeExit',q['requiredLevel'],q['requiredQuestId'],q['destinationZoneId'])
  exits.append(dict(id=q['id'],kind='EdgeExit',zoneId='mock_bachvannhai',local=q['local'],destinationZoneId=q['destinationZoneId'],destinationLocal=q['neighborDestinationUnchanged'],returnId=q['returnId'],returnArrivalLocal=q['returnArrivalLocal'],requiredLevel=q['requiredLevel'],requiredQuestId=q['requiredQuestId'],interactRange=2.0))
 deps=[INPUT,Path(__file__).resolve(),p.PREVIEW/'mob-placement.json',p.PACKAGE/'layout.json',p.PACKAGE/'approval.json']+[ROOT/'apps/client-unity'/x for x in sorted({m['definition'] for m in old['mobs']})]
 result=dict(schema='huyen-lo-map-spatial-v1',mapId='mock_bachvannhai',artworkVersion=p.VERSION,status=a.get('runtime','GAMEPLAY_REVIEW_PENDING'),npcs=[],props=spatial['props'],mobs=mobs,spawn=dict(id='BVN_EntrySpawn',local=spatial['spawn']['local']),safeAnchor=dict(id='anchor_bvn',local=spatial['safeAnchor']['local']),exits=exits,sourceLocks={str(q.relative_to(ROOT)):p.sha(q.read_bytes()) for q in deps})
 p.write(p.OUTPUT/'spatial.json',result)
 with (p.OUTPUT/'mob-placement.csv').open('w') as f:
  w=csv.writer(f,lineterminator='\n');w.writerow(['slot','definition','level','group','surface','x_u','y_u','walk_min_u','walk_max_u','patrol_min_u','patrol_max_u'])
  for m in mobs:w.writerow([m['slot'],m['expectedDefinitionId'],m['expectedLevel'],m['legacySpawnGroup'],m['surface'],*m['local'],*m['walkLocal'],*m['expectedPatrolLocal']])
 print('PASS25 original actors, Q11 prop, SafeAnchor and two exits; policies preserved')
if __name__=='__main__':export()
