"""Propose preserved actual roster on V2's flat reachable tier pockets; never bind production."""
import copy,json
from pathlib import Path
import export_map07 as base
from map07_v2_layout import PREVIEW

def build():
 b=base.read(base.ROOT/'art-source/map-integration/inputs/map07-existing-gameplay.json');d=base.read(PREVIEW/'layout.json')
 plans={
 'CA_DaoVeTop':('high',[67,73,79],[65.1,81.9]),
 'CA_DaoVeUpperEast':('middle',[120,130],[116.1,135.5]),
 'CA_DaoVeUpperWest':('middle',[31,39,47],[29.1,51.9]),
 'CA_DaoVeMidHigh':('high',[92,99,105],[89.1,105.9]),
 'CA_DaoVeMidWest':('middle',[60,69,78],[59.1,81.9]),
 'CA_DaoVeMidEast':('middle',[94,103],[89.1,105.9]),
 'CA_DaoVeLowerEast':('low',[93,99,105],[89.1,108.9]),
 'CA_DaoVeLowerMid':('low',[60,69,78],[56.1,81.9]),
 'HT_Boss':('low',[167.25],[162.25,172.25])}
 index={};rows=[]
 for old in b['mobs']:
  lane,xs,walk=plans[old['group']];i=index.get(old['group'],0);index[old['group']]=i+1;x=xs[i]
  support=next(p for p in d['surfaces'] if p['lane']==lane and p['x_span_px'][0]/96<=x<p['x_span_px'][1]/96);y=(4032-support['y_px'])/96
  half=3.01875/2 if old['boss'] else 3.25*1.25/2
  assert support['x_span_px'][0]/96<=walk[0]-half and support['x_span_px'][1]/96>=walk[1]+half,(old['group'],'logical edge clearance')
  head=2.5875 if old['boss'] else 3.46875
  ceiling=[(support['y_px']-p['y_px']-6)/96 for p in d['surfaces'] if p['y_px']<support['y_px'] and p['x_span_px'][0]/96<walk[1]+half and p['x_span_px'][1]/96>walk[0]-half]
  clearance=min(ceiling) if ceiling else None
  assert clearance is None or clearance>=head+18/96,(old['group'],'headroom')
  patrol=[max(walk[0],x+old['patrol'][0]-old['home'][0]),min(walk[1],x+old['patrol'][1]-old['home'][0])]
  rows.append(dict(slot=old['slot'],id=old['id'],actor=old['actor'],definitionPath=old['definitionPath'],level=old['level'],group=old['group'],lane=lane,feet=[x,y],feetPx=[x*96,support['y_px']],surfaceId=support['id'],walk=walk,patrol=patrol,leash='Original per-group walkX clamp; no cross-tier AI introduced',respawnSeconds=60 if old['boss'] else b['respawn'],headroomU=clearance,maxAboveFeetU=head,nearestPeerDistanceU=min([abs(x-q) for q in xs if q!=x] or [None]),safeAnchorDistanceU=abs(x-4),exitDistanceU=abs(x-.8),bossCourtGapU=max(0,145.5-(walk[1]+(4.75573/2 if old['boss'] else 7.572917/2))),original=old))
  if not old['boss']:assert walk[0]-half>=8 and walk[1]+7.572917/2<145.5
 rows[-1]['respawnSeconds']=60
 result=dict(schema='huyen-lo-map07-height-v2-placement-v1',status='REVIEW_PENDING_NO_PRODUCTION_BINDING',normal=22,boss=1,npc=0,normalByTier=dict(low=6,middle=10,high=6),layoutSha256=base.shared.sha((PREVIEW/'layout.json').read_bytes()),rows=rows,limitations=['Actual AI/combat not integrated. Patrol remains within continuous flat support.','Logical status/pose margins measured; multiplayer crowding, aggro and pursuit require gameplay review.','No Mob203 added; all actual NSO218/141 definitions/scale/flags remain unchanged.'])
 base.write(PREVIEW/'mob-placement-proposal.json',result);base.write(PREVIEW/'spatial-proposal.json',dict(status='PROPOSAL_ONLY',**d['spatial_proposal'],existing=b['anchors']))
 lines=['|Slot|Identity/Lv|Group|Tier|Feet u|Surface|Walk u|Patrol u|Headroom u|','|---|---|---|---|---|---|---|---|---|']
 for q in rows:lines.append(f"|{q['slot']}|{q['id']}/{q['level']}|{q['group']}|{q['lane']}|{q['feet']}|{q['surfaceId']}|{q['walk']}|{q['patrol']}|{q['headroomU']}|")
 base.shared.write_if_changed(PREVIEW/'mob-placement.md',('\n'.join(lines)+'\n').encode())
 print('Preserved23 identities; normal tiers6/10/6; flat walk/status/headroom and Boss exclusion PASS')
if __name__=='__main__':build()
