"""Bind the 24 existing Map04 actors and real Q11 prop to approved Height V1."""
import csv,json
from pathlib import Path
import export_map04 as ex
ROOT=ex.ROOT;INPUT=Path(__file__).resolve().parent/'inputs/map04-existing-roster.json'
def export():
    ex.guard();a=ex.read(ex.PACKAGE/'approval.json');assert a['version']=='truc-anh-lam-approved-v2'
    source=ex.read(INPUT);proposal=ex.read(ex.PREVIEW/'mob-placement.json');mobs=[]
    for p in proposal['mobs']:
        old=source['mobs'][p['slot']];assert (old['id'],old['level'],old['group'])==(p['definition'],p['level'],p['legacySpawnGroup'])
        mobs.append(dict(slot=p['slot'],marker='TAL_slot_'+str(p['slot']).zfill(2),placementGroup=p['legacySpawnGroup'],legacySpawnGroup=p['legacySpawnGroup'],surface=p['surface'],local=p['local'],walkLocal=p['walkLocal'],expectedPatrolLocal=p['patrolLocal'],expectedDefinitionId=p['definition'],expectedLevel=p['level'],expectedFixedAppearance=old['fixedAppearance'],expectedLinhBien=old['linhBien'],feetPx=p['feetPx']))
    assert len(mobs)==24 and {n:sum(p['expectedDefinitionId']==n for p in mobs) for n in ['arena-178','arena-131','arena-134']}=={'arena-178':4,'arena-131':10,'arena-134':10}
    layout=ex.read(ex.PACKAGE/'layout.json');anchors={p['id']:p for p in source['anchors']}
    def point(p):return [p[0]/96,(2592-p[1])/96]
    exits=[]
    for id,back,index,arrival in [('exit_tal_to_shn','exit_shn_to_tal',0,[288,2232]),('exit_tal_to_bvn','exit_bvn_to_tal',1,[20016,1584])]:
        old=anchors[id];x,y,w,h=layout['exits'][index]['trigger_rect_px']
        exits.append(dict(id=id,kind=old['kind'],zoneId='mock_trucanhlam',local=point([x+w/2,y+h]),destinationZoneId=old['destinationZoneId'],destinationLocal=old['destination'],returnId=back,returnArrivalLocal=point(arrival),requiredLevel=old['requiredLevel'],requiredQuestId=old['requiredQuestId'],interactRange=2.0))
    prop=anchors['SealPlacement_1'];assert (prop['kind'],prop['requiredLevel'],prop['requiredQuestId'])==('QuestProp',15,'Q11')
    deps=[str(INPUT.relative_to(ROOT)),str(Path(__file__).resolve().relative_to(ROOT)),str((ex.PREVIEW/'mob-placement.json').relative_to(ROOT)),str((ex.PACKAGE/'layout.json').relative_to(ROOT)),str((ex.PACKAGE/'approval.json').relative_to(ROOT))]+sorted({'apps/client-unity/'+p['definition'] for p in source['mobs']})
    result=dict(schema='huyen-lo-map-spatial-v1',mapId='mock_trucanhlam',artworkVersion=a['version'],status='LOCAL_COMBATARENA_REVIEW_PENDING',npcs=[],props=[dict(id='SealPlacement_1',kind='QuestProp',requiredLevel=15,requiredQuestId='Q11',local=[105,9.75])],mobs=mobs,spawn=dict(id='TAL_EntrySpawn',local=[3,3.75]),safeAnchor=dict(id='anchor_tal',local=[3,3.75]),exits=exits,sourceLocks={p:ex.shared.sha((ROOT/p).read_bytes()) for p in deps})
    ex.write(ex.OUTPUT/'spatial.json',result)
    with (ex.OUTPUT/'mob-placement.csv').open('w') as f:
        w=csv.writer(f,lineterminator='\n');w.writerow(['slot','definition','level','group','surface','x_u','y_u','walk_min_u','walk_max_u','patrol_min_u','patrol_max_u'])
        for p in mobs:w.writerow([p['slot'],p['expectedDefinitionId'],p['expectedLevel'],p['legacySpawnGroup'],p['surface'],*p['local'],*p['walkLocal'],*p['expectedPatrolLocal']])
    print('PASS: 24 original actors, one Q11 prop, two exits');return result
if __name__=='__main__':export()
