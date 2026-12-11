"""Bind only existing22 actors and real Map06 quest/portal policies."""
import csv
from pathlib import Path
import promote_map06_v2 as p
ROOT=p.ROOT;INPUT=ROOT/'art-source/map-integration/inputs/map06-existing-gameplay.json'
def export():
    original=p.read(INPUT);proposal=p.read(p.PREVIEW/'mob-placement.json');spatial=p.read(p.PREVIEW/'spatial-proposal.json');mobs=[]
    for q in proposal['mobs']:
        old=original['mobs'][q['slot']]
        for key in ['id','level','group','fixedAppearance','linhBien','flying']:assert old[key]==q[key],key
        patrol=q['patrol']
        # Native view/body inset otherwise collapses the old 0.25/0.5u patrol.
        # Author a viable span inside this approved same-Y walk region; AI unchanged.
        if patrol[1]-patrol[0]<.7:patrol=[max(q['walk'][0],q['home'][0]-.75),min(q['walk'][1],q['home'][0]+.75)]
        mobs.append(dict(slot=q['slot'],marker='XNC_slot_'+str(q['slot']).zfill(2),placementGroup=q['group'],legacySpawnGroup=q['group'],surface=q['surfaceId'],local=q['home'],walkLocal=q['walk'],patrolLocal=patrol,expectedPatrolLocal=patrol,reviewPatrolLocal=q['patrol'],expectedDefinitionId=q['id'],expectedLevel=q['level'],expectedFixedAppearance=q['fixedAppearance'],expectedLinhBien=q['linhBien'],feetPx=q['feetPx']))
    assert len(mobs)==22;anchors={a['id']:a for a in original['anchors']};exits=[]
    for identity,local,back,arrival in [('exit_xnc_to_bvn',[.8,8.25],'exit_bvn_to_xnc',[1.8,8.25]),('exit_xnc_to_coan',[174,11.25],'exit_coan_to_xnc',[178.5,11.25])]:
        a=anchors[identity];assert a['kind']=='EdgeExit';exits.append(dict(id=identity,kind=a['kind'],zoneId=original['mapId'],local=local,destinationZoneId=a['destination'],destinationLocal=a['arrival'],returnId=back,returnArrivalLocal=arrival,requiredLevel=a['level'],requiredQuestId=a['quest'],interactRange=a['interactRange']))
    prop=anchors['SealPlacement_3'];assert (prop['kind'],prop['level'],prop['quest'])==('QuestProp',15,'Q11')
    deps=[INPUT,Path(__file__).resolve(),p.PREVIEW/'mob-placement.json',p.PREVIEW/'spatial-proposal.json',p.PACKAGE/'layout.json',p.PACKAGE/'approval.json']+[ROOT/'apps/client-unity'/x for x in sorted({m['definitionPath'] for m in original['mobs']})]
    data=dict(schema='huyen-lo-map-spatial-v1',mapId=original['mapId'],artworkVersion=p.VERSION,status=p.read(p.PACKAGE/'approval.json')['runtime'],npcs=[],props=[dict(id=prop['id'],kind=prop['kind'],requiredLevel=prop['level'],requiredQuestId=prop['quest'],local=[113.25,6])],mobs=mobs,spawn=dict(id='XNC_EntrySpawn',local=[6,8.25]),safeAnchor=dict(id='anchor_xnc',local=[6,8.25]),exits=exits,sourceLocks={str(q.relative_to(ROOT)):p.sha(q.read_bytes()) for q in deps})
    p.write(p.OUTPUT/'spatial.json',data)
    with (p.OUTPUT/'mob-placement.csv').open('w') as f:
        w=csv.writer(f,lineterminator='\n');w.writerow(['slot','definition','level','group','surface','x_u','y_u','walk_min_u','walk_max_u','patrol_min_u','patrol_max_u'])
        for m in mobs:w.writerow([m['slot'],m['expectedDefinitionId'],m['expectedLevel'],m['legacySpawnGroup'],m['surface'],*m['local'],*m['walkLocal'],*m['patrolLocal']])
    print('PASS22 original slots, one real Q11 prop, SafeAnchor and two EdgeExits; no quest/progression changes')
if __name__=='__main__':export()
