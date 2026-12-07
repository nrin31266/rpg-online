"""Map01 space only; preserve existing NPC identities and portal eligibility."""
import json
from pathlib import Path
from export_map import ROOT,PACKAGE,OUTPUT,sha,write_if_changed,approval_guard


def export():
    locks=approval_guard();layout=json.loads((PACKAGE/'layout.json').read_text())
    previous=json.loads((ROOT/'art-source/maps/van_khe_thon.json').read_text())
    ttv=json.loads((ROOT/'art-source/maps/thanh_truc_vien.json').read_text());shn=json.loads((ROOT/'art-source/maps/suong_hoa_nguyen.json').read_text())
    def local(feet):return [feet[0]/96,(1728-feet[1])/96]
    identities=dict(lam_ba='LamBa',yen_thao='YenThao',bach_luyen='BachLuyen',moc_an='MocAn',hao_vu='HaoVu')
    npcs=[dict(id=identities[p['id']],marker=p['id'],name=p['name'],feetPx=p['feet_px'],local=local(p['feet_px']),surface=p['surface'],interactRange=2.0) for p in layout['npc_markers']]
    spawn=next(p for p in layout['spawns'] if p['id']=='review_start')
    entries={p['id']:p for p in layout['spawns']};exits=[]
    for lid,rid,arrival,neighbor in [('west_exit','exit_vk_to_ttv','from_academy',ttv),('east_exit','exit_vk_to_shn','from_fields',shn)]:
        p=next(p for p in layout['exits'] if p['id']==lid);base=next(e for e in previous['exits'] if e['id']==rid);x,y,w,h=p['trigger_rect_px'];point=[x+w/2,y+h]
        reverse=next(e for e in neighbor['exits'] if e['destinationZoneId']=='mock_vankhe')
        exits.append(dict(id=rid,kind='EdgeExit',zoneId='mock_vankhe',triggerRectPx=p['trigger_rect_px'],local=local(point),
            destinationZoneId=base['destinationZoneId'],destinationLocal=[base['destinationX'],base['destinationY']],
            returnId=reverse['id'],returnTriggerLocal=[reverse['x'],reverse['y']],returnArrivalLocal=local(entries[arrival]['feet_px']),
            returnArrivalFeetPx=entries[arrival]['feet_px'],requiredLevel=1,requiredQuestId='',interactRange=2.0,
            sourcePolicy='Copy current CombatArena anchor eligibility; no level/quest changes; source neighbor geometry untouched',
            activationPolicy='PREPARED_DATA_ONLY; original WorldInteractableSession EdgeExit uses x tolerance0.42u and y[-1.2,+2.8]; no review teleport service'))
    data=dict(schema='huyen-lo-map01-spatial-v1',mapId='mock_vankhe',artworkVersion='van-khe-thon-approved-v2',status='PHASE02C_REVIEW_PENDING',
        width=6048,height=1728,ppu=96,reviewOrigin=[300,0],npcs=npcs,
        spawn=dict(id='player_spawn',feetPx=spawn['feet_px'],local=local(spawn['feet_px'])),
        safeAnchor=dict(id='anchor_vankhe',kind='SafeAnchor',feetPx=spawn['feet_px'],local=local(spawn['feet_px']),grantsSafeHeal=True,interactRange=2.0),
        exits=exits,specialGate=dict(id='arena_exit',policy='Hạo Vũ existing PvP interaction; no automatic EdgeExit to Luận Võ Đài'),
        # CombatArena consumes this export; locking that output would create a
        # dependency cycle. Eligibility still comes from unchanged canonical
        # inputs and the original runtime owners below.
        sourceLocks={n:sha((ROOT/n).read_bytes()) for n in ['art/maps/van-khe-thon/layout.json','art/maps/van-khe-thon/approval.json','art-source/maps/van_khe_thon.json','art-source/maps/thanh_truc_vien.json','art-source/maps/suong_hoa_nguyen.json','apps/client-unity/Assets/Gameplay/Runtime/Economy/ArenaEconomySession.cs','apps/client-unity/Assets/Gameplay/Runtime/Simulation/ArenaMockZoneManager.cs','apps/client-unity/Assets/Gameplay/Runtime/Simulation/WorldInteractableSession.cs']})
    write_if_changed(OUTPUT/'spatial.json',(json.dumps(data,ensure_ascii=False,indent=2)+'\n').encode());print(json.dumps(dict(npcs=len(npcs),edgeExits=len(exits),safeAnchor=data['safeAnchor'],status=data['status'])))
    return data


if __name__=='__main__':export()
