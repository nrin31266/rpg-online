"""Bind existing Map03 actor identities to the accepted 25-slot placement proposal."""
import json,csv
from pathlib import Path
import export_map03 as ex
ROOT=ex.ROOT;INPUT=Path(__file__).resolve().parent/'inputs/map03-existing-roster.json'
def export():
    ex.guard();layout=ex.read(ex.PACKAGE/'layout.json');approval=ex.read(ex.PACKAGE/'approval.json');assert approval['version']=='suong-hoa-nguyen-approved-v2'
    source=ex.read(INPUT);proposal=ex.read(ex.PREVIEW/'mob-placement-options.json')['gameplayCurrent']['slots'];mobs=[]
    def point(p):return [p[0]/96,(2016-p[1])/96]
    for p in sorted(proposal,key=lambda p:p['slot']):
        old=next(m for m in source['mobs'] if m['slot']==p['slot']);assert old['id']=='arena-'+str(p['mob']) and old['level']==p['level'] and old['group']==p['originalGroup']
        x,y=p['feetPx'];a,b=p['walkPx'];assert a<=x<=b
        assert all(any(s['y_px']==y and s['x_span_px'][0]<=xx<s['x_span_px'][1] for s in layout['surfaces']) for xx in range(a,b+1))
        home=point([x,y]);walk=[a/96,b/96];patrol=[max(walk[0],min(walk[1],home[0]+v-old['home'][0])) for v in old['patrol']]
        mobs.append(dict(slot=p['slot'],marker='SHN_slot_'+str(p['slot']).zfill(2),placementGroup=p['originalGroup'],legacySpawnGroup=old['group'],surface=p['surface'],local=home,walkLocal=walk,expectedPatrolLocal=patrol,expectedDefinitionId=old['id'],expectedLevel=old['level'],feetPx=[x,y],expectedFixedAppearance=old['fixedAppearance'],expectedLinhBien=old['linhBien']))
    assert len(mobs)==25 and sum(m['expectedDefinitionId']=='arena-53' for m in mobs)==14 and sum(m['expectedDefinitionId']=='arena-178' for m in mobs)==11
    anchors={p['id']:p for p in source['anchors']};exits=[]
    for side,id,back,spawn in [('west','exit_shn_to_vk','exit_vk_to_shn','SafeAnchor'),('east','exit_shn_to_tal','exit_tal_to_shn','east_arrival_candidate')]:
        old=anchors[id];rect=next(e['trigger_rect_px'] for e in layout['exits'] if e['id']==side);x,y,w,h=rect
        arrival=next(p['feet_px'] for p in layout['spawns'] if p['id']==spawn)
        exits.append(dict(id=id,kind=old['kind'],zoneId=old['zone'],local=point([x+w/2,y+h]),destinationZoneId=old['destinationZoneId'],destinationLocal=old['destination'],returnId=back,returnArrivalLocal=point(arrival),requiredLevel=old['requiredLevel'],requiredQuestId=old['requiredQuestId'],interactRange=2.0))
    safe=next(p['feet_px'] for p in layout['spawns'] if p['id']=='SafeAnchor')
    dependencies=['art/maps/suong-hoa-nguyen/layout.json','art/maps/suong-hoa-nguyen/approval.json','art-source/maps/suong_hoa_nguyen.json',str(INPUT.relative_to(ROOT)),'art-source/map-integration/previews/map03-height-v1/mob-placement-options.json',str(Path(__file__).resolve().relative_to(ROOT))]+sorted({'apps/client-unity/'+p['definition'] for p in source['mobs']})
    result=dict(schema='huyen-lo-map-spatial-v1',mapId='mock_suonghoa',artworkVersion=approval['version'],status='LOCAL_COMBATARENA_REVIEW_PENDING',npcs=[],props=[],mobs=mobs,spawn=dict(id='SHN_EntrySpawn',local=point(safe)),safeAnchor=dict(id='anchor_shn',local=point(safe)),exits=exits,sourceLocks={p:ex.shared.sha((ROOT/p).read_bytes()) for p in dependencies})
    ex.write(ex.OUTPUT/'spatial.json',result)
    with (ex.OUTPUT/'mob-placement.csv').open('w') as f:
        w=csv.writer(f,lineterminator='\n');w.writerow(['slot','definition','level','group','surface','x_u','y_u','walk_min_u','walk_max_u','patrol_min_u','patrol_max_u'])
        for p in mobs:w.writerow([p['slot'],p['expectedDefinitionId'],p['expectedLevel'],p['legacySpawnGroup'],p['surface'],*p['local'],*p['walkLocal'],*p['expectedPatrolLocal']])
    print(json.dumps(dict(mobs=len(mobs),mushrooms=14,wolves=11,exits=2,source=approval['version'])));return result
if __name__=='__main__':export()
