"""Approved Map02 placements for existing actors/services, no runtime simulation."""
import json
from pathlib import Path
import export_map02 as ex
ROOT=ex.ROOT

def export():
    ex.guard();l=json.loads((ex.PACKAGE/'layout.json').read_text());base=json.loads((ROOT/'art-source/maps/thanh_truc_vien.json').read_text());village=json.loads((ROOT/'art-source/map-integration/exports/van-khe-thon/spatial.json').read_text())
    def pt(p):return [p[0]/96,(2016-p[1])/96]
    def feet(id):return next(p['feet_px'] for p in l['spawns'] if p['id']==id)
    mobs=[]
    for i,p in enumerate(l['dummy_placements']):
        x,y=p['feet_px'];surface=next(s for s in l['surfaces'] if s['x_span_px'][0]<=x<s['x_span_px'][1] and s['y_px']==y)
        if p['group']=='HV_DummyYard':span=[2448,4176]
        elif i==4:span=next(q['lower_profile'][0]['x_span_px'] for q in l['overlap_regions'] if q['id']=='HV_HALL_OVERLAP')
        else:
            same=sorted(s['x_span_px'] for s in l['surfaces'] if s['y_px']==y);span=list(surface['x_span_px'])
            for a,b in same:
                if a<=span[1] and b>=span[0]:span=[min(span[0],a),max(span[1],b)]
        mobs.append(dict(slot=i,marker=p['id'],placementGroup=p['group'],surface=surface['id'],local=pt(p['feet_px']),walkLocal=[span[0]/96+.325,span[1]/96-.325],expectedDefinitionId='arena-0',expectedLevel=1,legacySpawnGroup=base['mobPockets'][0]['name'],feetPx=p['feet_px']))
    target=next(e for e in village['exits'] if e['id']=='exit_vk_to_ttv');rect=l['exits'][0]['trigger_rect_px'];x,y,w,h=rect
    dependencies=['art/maps/thanh-truc-vien/layout.json','art/maps/thanh-truc-vien/approval.json','art-source/maps/thanh_truc_vien.json','art-source/map-integration/exports/van-khe-thon/spatial.json','apps/client-unity/Assets/GameArt/Probes/CombatArena/Mob_0.asset']
    result=dict(schema='huyen-lo-map-spatial-v1',mapId='mock_thanhtrucvien',artworkVersion='thanh-truc-vien-approved-v2',status='LOCAL_COMBATARENA_REVIEW_PENDING',
        npcs=[dict(id=p['id'],name=p['name'],local=pt(p['feet_px']),feetPx=p['feet_px'],surface=next(s['id'] for s in l['surfaces'] if s['x_span_px'][0]<=p['feet_px'][0]<s['x_span_px'][1] and s['y_px']==p['feet_px'][1])) for p in l['npc_markers']],
        mobs=mobs,props=[dict(id='HV_Q2_SupplyRack',kind='QuestProp',local=pt(next(p['feet_px'] for p in l['quest_markers'] if p['id']=='HV_Q2_SupplyRack')),requiredLevel=1,requiredQuestId='Q2')],
        spawn=dict(id='HV_EntrySpawn',local=pt(feet('HV_EntrySpawn'))),safeAnchor=dict(id='anchor_ttv',local=pt(feet('SafeAnchor')),grantsSafeHeal=True),
        exits=[dict(id='exit_ttv_to_vk',kind='EdgeExit',zoneId='mock_thanhtrucvien',local=pt([x+w/2,y+h]),destinationZoneId='mock_vankhe',destinationLocal=target['returnArrivalLocal'],returnId='exit_vk_to_ttv',returnArrivalLocal=pt(feet('HV_EntrySpawn')),requiredLevel=1,requiredQuestId='',interactRange=2.0)],
        sourceLocks={p:ex.shared.sha((ROOT/p).read_bytes()) for p in dependencies})
    ex.shared.write_if_changed(ex.OUTPUT/'spatial.json',(json.dumps(result,ensure_ascii=False,indent=2)+'\n').encode());return result
if __name__=='__main__':export()
