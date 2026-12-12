"""Read-only actual NSO097 roster -> review-only placement, never production bindings."""
import json,copy,hashlib
from pathlib import Path
import export_map07 as base
from export_map07_height import PREVIEW,surface
ROOT=base.ROOT
BASE=ROOT/'art-source/map-integration/inputs/map07-existing-gameplay.json'

def build():
    b=base.read(BASE);d=base.read(PREVIEW/'layout.json')
    plans={
     'CA_DaoVeTop':('OV_A_upper',[60,68,76],[56.1,81.9]),
     'CA_DaoVeUpperEast':('OV_B_upper',[114,123],[111.6,125.4]),
     'CA_DaoVeUpperWest':('lower_ruins',[30,36,42],[29.1,44.4]),
     'CA_DaoVeMidHigh':('lower_ruins',[60,68,76],[56.1,81.9]),
     'CA_DaoVeMidWest':('lower_ruins',[11,15,18.5],[10.1,18.9]),
     'CA_DaoVeMidEast':('lower_ruins',[93,97],[92.1,98.4]),
     'CA_DaoVeLowerEast':('lower_ruins',[131.5,135.5,139.5],[131.1,141.5]),
     'CA_DaoVeLowerMid':('lower_ruins',[112,116.5,120.5],[110,120.9]),
     'HT_Boss':('lower_ruins',[167.25],[162.25,172.25])}
    cursor={};rows=[]
    for old in b['mobs']:
        group=old['group'];layer,xs,walk=plans[group];i=cursor.get(group,0);cursor[group]=i+1;x=xs[i];s=surface(d,layer,x*96);y=(4032-s['y_px'])/96
        patrol=[x+old['patrol'][0]-old['home'][0],x+old['patrol'][1]-old['home'][0]]
        patrol=[max(walk[0],patrol[0]),min(walk[1],patrol[1])]
        # Preserve the narrow per-slot patrol offsets and original Boss ±5 leash.
        row=dict(slot=old['slot'],actor=old['actor'],definitionPath=old['definitionPath'],id=old['id'],level=old['level'],group=group,
            feet=[x,y],feetPx=[x*96,s['y_px']],surfaceId=s['id'],walk=walk,patrol=patrol,
            original=old,respawnSeconds=60 if old['boss'] else b['respawn'],leash='Existing walkX clamp; no new leash rule',
            support='Continuous same-Y surface; no mob jump path required',bodyCollider2DCount=old['colliderCount'],
            logicalStatusSizeU=[3.01875,2.2520834] if old['boss'] else [3.25,1.775],
            maxPoseCanvasU=[4.75573,3.01875] if old['boss'] else [6.05833,3],
            safeAnchorDistanceU=abs(x-4),returnExitDistanceU=abs(x-.8),bossCourtDistanceU=max(0,145.5-walk[1]),
            fixedAppearance=old['fixedAppearance'],linhBien=old['linhBien'],flying=old['flying'],boss=old['boss'])
        # Whole walk interval must be supported, including under the two overlaps.
        supports=[q for q in d['surfaces'] if q['id'].startswith(layer+'.') and q['y_px']==s['y_px'] and q['x_span_px'][0]<=walk[0]*96 and q['x_span_px'][1]>=walk[1]*96]
        assert supports,(group,walk)
        half=3.01875/2 if old['boss'] else 3.25*1.25/2
        assert any(q['x_span_px'][0]/96 <= walk[0]-half and q['x_span_px'][1]/96 >= walk[1]+half for q in supports),(group,'status clearance')
        if not old['boss']:
            assert walk[0]-3.25*1.25/2>=8 and walk[1]+3.25*1.25/2<145.5,(group,walk)
            assert abs(167.25-walk[1])>15
        rows.append(row)
    output=dict(schema='huyen-lo-map07-review-placement-v1',status='REVIEW_PENDING_NOT_BOUND',mapId='mock_coancamdia',baselineSha256=base.shared.sha(BASE.read_bytes()),layoutSha256=base.shared.sha((PREVIEW/'layout.json').read_bytes()),normalCount=22,bossCount=1,npcCount=0,rows=rows,
        limitations=['No production actor is moved or instantiated by this file.','Logical status rectangles differ from visual atlas canvases; alpha/attack FX can overlap neighboring patrol pockets.','Linh Bien visual head above feet is 3.46875u; overlap A thin-edge clearance is 3.6875u (21px, only 3px beyond 18px visual headroom target).','Combat, crowding, loot and Boss AI need a later approved gameplay integration review.'])
    base.write(PREVIEW/'mob-placement-proposal.json',output)
    spatial=dict(schema='huyen-lo-map07-review-spatial-v1',status='PROPOSAL_ONLY_NO_PRODUCTION_BINDING',mapId='mock_coancamdia',baselineAnchors=b['anchors'],
        playerSpawn=dict(feet=[4,15.75],surface='lower_ruins.s0'),arrivalFromMap06=dict(feet=[1.8,15.75],sourceGate='exit_xnc_to_coan',unchangedGateRule='Lv15 and Q11Completed'),
        returnExit=dict(id='exit_coan_to_xnc',kind='EdgeExit',feet=[.8,15.75],level=1,quest='',destination='mock_xichnhamcoc',arrival=[178.5,11.25],unchanged=True),
        safeAnchor=dict(id='anchor_coan',feet=[4,15.70],surfaceFeet=[4,15.75],heal=True,range=2),
        q12=dict(level=17,prerequisite='Q11Completed',giver='LamBa',turnIn='LamBa',steps=['Enter mock_coancamdia','Kill 10 arena-218','Kill 1 arena-141'],bossCredit='Existing QuestSession kill event; no new credit rule'),
        noNew=['NPC','QuestProp','boss gate','Lv20 lock','Map08 portal','arena instance'])
    base.write(PREVIEW/'spatial-proposal.json',spatial)
    lines=['| Slot | Identity / Lv | Group | Feet u | Surface | Walk u | Patrol u | Respawn s |','|---|---|---|---|---|---|---|---|']
    for q in rows:lines.append(f"| {q['slot']} | {q['id']} / {q['level']} | {q['group']} | {q['feet']} | {q['surfaceId']} | {q['walk']} | {q['patrol']} | {q['respawnSeconds']} |")
    (PREVIEW/'mob-placement.md').write_text('\n'.join(lines)+'\n')
    print('Actual roster:22 guards+1 Boss; all walk intervals supported; normal logical bodies outside safe8u/Boss court/disk; no production binding.')
if __name__=='__main__':build()
