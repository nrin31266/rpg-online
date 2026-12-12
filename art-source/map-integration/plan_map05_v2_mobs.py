"""Prepare unchanged gameplay actors/policies; never writes CombatArena or runtime definitions."""
import csv,json
from pathlib import Path
import export_map05_v2 as ex
LANES=[([0,1,2],'base.v2s2',41*.75,54*.75),([8,9,10,11,12],'base.v2s11',154*.75,180*.75),([13,14],'base.v2s8',101*.75,126*.75),([18,19],'base.v2s14',204*.75,220*.75),([3,4],'OV_A_upper.v2s2',44*.75,64*.75),([5,6],'base.v2s2',41*.75,54*.75),([7],'OV_B_upper.v2s8',114*.75,124*.75),([15,16,17],'base.v2s8',100*.75,128*.75),([20,21,22],'OV_C_upper.v2s3',218*.75,230*.75),([23,24],'overlook_spur.v2s2',212*.75,220*.75)]
def plan():
    source=ex.read(ex.ROOT/'art-source/map-integration/inputs/map05-existing-roster.json');d=ex.read(ex.PREVIEW/'layout.json');tops={p['id']:p for p in d['surfaces']};rows=[]
    for slots,surface,a,b in LANES:
        top=tops[surface];a=max(a,top['x_span_px'][0]/96+1.2);b=min(b,top['x_span_px'][1]/96-1.2);assert b>a,(surface,a,b)
        for i,index in enumerate(slots):
            old=source['mobs'][index];x=a+(b-a)*(i+.5)/len(slots);y=(4032-top['y_px'])/96;hover=86.4 if old['flying'] else 0;body=138 if old['flying'] else 186
            ceilings=[top['y_px']-p['y_px']-6 for p in d['surfaces'] if p['x_span_px'][0]<(b*96+104) and p['x_span_px'][1]>(a*96-104) and p['y_px']<top['y_px']]
            available=min(ceilings) if ceilings else None;clearance=None if available is None else round(available-body-hover-18,2)
            patrol=sorted(min(b,max(a,x+v-old['home'][0])) for v in old['patrol'])
            rows.append(dict(slot=index,definition=old['id'],level=old['level'],legacySpawnGroup=old['group'],fixedAppearance=old['fixedAppearance'],linhBien=old['linhBien'],flying=old['flying'],surface=surface,terrainLayer=surface.split('.')[0],feetPx=[round(x*96),top['y_px']],local=[x,y],walkLocal=[a,b],patrolLocal=patrol,respawnSeconds=source['respawn'],clearancePx=clearance,proxyHeightPx=body,hoverPx=hover,minimumNeighborSpacingPx=round((b-a)*96/len(slots),2),distanceWestPortalU=round(x-.375,3),distanceEastPortalU=round(179.625-x,3),distanceSafeAnchorU=round(abs(x-3),3),aiPolicy='Preserve bounded flying lane/hover/dive/return; runtime check at integration' if old['flying'] else 'Same-Y continuous support only; clamp chase/patrol at original WalkRegion; no cross-tier navigation',status='REVIEW_ONLY_NOT_APPLIED'))
    rows.sort(key=lambda p:p['slot']);assert len(rows)==25 and len({p['slot'] for p in rows})==25;assert all(p['clearancePx'] is None or p['clearancePx']>=0 for p in rows),[(p['slot'],p['surface'],p['clearancePx']) for p in rows if p['clearancePx'] is not None and p['clearancePx']<0]
    counts={k:sum(p['definition']==k for p in rows) for k in ['arena-134','arena-222']};assert counts=={'arena-134':13,'arena-222':12}
    spatial=dict(status='REVIEW_PENDING_NOT_APPLIED',mapId='mock_bachvannhai',npcs=[],spawn=dict(local=[3,6],feetPx=[288,3456]),safeAnchor=dict(id='anchor_bvn',local=[3,6],feetPx=[288,3456]),revive='Existing SafeAnchor/session policy; no second durable save',props=[dict(id='SealPlacement_2',kind='QuestProp',requiredLevel=15,requiredQuestId='Q11',surface='base.v2s11',local=[132.75,7.5],feetPx=[12744,3312],meaning='Existing Q11 object; SealScar is decor, not a new quest')],exits=[dict(id='exit_bvn_to_tal',destinationZoneId='mock_trucanhlam',requiredLevel=1,requiredQuestId='',local=[.375,6],returnId='exit_tal_to_bvn',returnArrivalLocal=[3,6],neighborDestinationUnchanged=[208.5,10.5]),dict(id='exit_bvn_to_xnc',destinationZoneId='mock_xichnhamcoc',requiredLevel=8,requiredQuestId='Q8',local=[179.625,9],returnId='exit_xnc_to_bvn',returnArrivalLocal=[178.5,9],neighborDestinationUnchanged=[1.8,7.5])],policyMismatch='Artwork proposal east gate Lv12/Q8Completed differs from real Lv8/Q8: preserve real gameplay policy',productionApplied=False)
    output=dict(status='REVIEW_PENDING',counts=counts,mobs=rows,artwork=dict(banditNewHuyenLo='MISSING_ART; no generation or identity replacement',banditExistingDefinition='Assets/GameArt/Probes/CombatArena/Mob_222.asset',banditExistingSprite='Assets/GameArt/Characters/NSOMobReference/nso-222-poses.png',policy='Existing NSO actor exists for later gameplay binding; not imported into environment or used as new HL art'),spatial=spatial,limitations=['Static same-height support/clearance only; production AI, combat, death/respawn and runtime density require later binding approval.','Status/hover dimensions are conservative proxies; actual rendered pose/hurtbox must be checked at integration.','No mob or quest actor is instantiated in the movement-only review.'])
    ex.write(ex.PREVIEW/'mob-placement.json',output);ex.write(ex.PREVIEW/'spatial-proposal.json',spatial)
    with (ex.PREVIEW/'mob-placement.csv').open('w') as f:
        w=csv.writer(f,lineterminator='\n');w.writerow(['slot','definition','level','source_group','surface','feet_x_px','feet_y_px','home_x_u','home_y_u','walk_min_u','walk_max_u','patrol_min_u','patrol_max_u','respawn_s','clearance_px','spacing_px','safe_distance_u','west_portal_u','east_portal_u','flying'])
        for p in rows:w.writerow([p['slot'],p['definition'],p['level'],p['legacySpawnGroup'],p['surface'],*p['feetPx'],*p['local'],*p['walkLocal'],*p['patrolLocal'],p['respawnSeconds'],p['clearancePx'],p['minimumNeighborSpacingPx'],p['distanceSafeAnchorU'],p['distanceWestPortalU'],p['distanceEastPortalU'],p['flying']])
    print(counts)
    from PIL import ImageDraw
    doc=ex.read(ex.OUT/'assembly.json');board=ex.base.shared.reconstruct(doc);draw=ImageDraw.Draw(board)
    for p in rows:
        x,y=p['feetPx'];a,b=p['walkLocal'];c='#c9a5e1' if p['flying'] else '#e8bd78';draw.line((int(a*96),y-12,int(b*96),y-12),fill=c,width=5);draw.rectangle((x-104,y-p['proxyHeightPx'],x+104,y),outline=c,width=4);draw.text((x-15,y-p['proxyHeightPx']-30),str(p['slot']),fill='white')
    ex.base.shared.write_if_changed(ex.PREVIEW/'review/mob-placement.png',ex.base.shared.png(board))
if __name__=='__main__':plan()
