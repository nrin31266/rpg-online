"""Review-only relocation proposal; existing actors, definitions and rules stay unchanged."""
import copy,csv,json
from PIL import ImageDraw
import export_map06_height as ex
LANES=[([0,1,2],'lower_canyon',10,18),([3,4,5],'lower_canyon',29,54),([6,7,8],'lower_canyon',91,109),([9,10,11,12],'lower_canyon',115,128),([13,14,15],'OV_B_upper',100.5,114),([16,17,18],'OV_A_upper',35,65),([19,20,21],'OV_C_upper',152,159)]
def plan():
    source=ex.base.read(ex.ROOT/'art-source/map-integration/inputs/map06-existing-gameplay.json');d=ex.base.read(ex.PREVIEW/'layout.json');rows=[]
    for slots,layer,a,b in LANES:
        top=ex.surface(d,layer,int((a+b)*48));y=top['y_px'];ss=[p for p in d['surfaces'] if p['id'].startswith(layer+'.') and p['x_span_px'][0]<b*96 and p['x_span_px'][1]>a*96];assert all(p['y_px']==y for p in ss)
        for i,index in enumerate(slots):
            old=source['mobs'][index];x=a+(b-a)*(i+.5)/len(slots);body=186 if old['id']=='arena-222' else 147;width=207 if old['id']=='arena-222' else 156
            ceilings=[y-p['y_px']-6 for p in d['surfaces'] if p['x_span_px'][0]<b*96+width/2 and p['x_span_px'][1]>a*96-width/2 and p['y_px']<y]
            clearance=min(ceilings)-body-18 if ceilings else None
            assert clearance is None or clearance>=0,(index,clearance)
            assert (b-a)*96/len(slots)>width,(index,'crowded')
            patrol=sorted(min(b,max(a,x+v-old['home'][0])) for v in old['patrol'])
            rows.append(dict(slot=index,id=old['id'],actor=old['actor'],definitionPath=old['definitionPath'],level=old['level'],group=old['group'],flying=old['flying'],fixedAppearance=old['fixedAppearance'],linhBien=old['linhBien'],respawnSeconds=source['respawn'],terrainLayer=layer,feetPx=[round(x*96),y],home=[x,(3744-y)/96],walk=[a,b],patrol=patrol,bodyPx=[width,body],clearancePx=clearance,spacingPx=(b-a)*96/len(slots),policy='Same-Y support only; original walk/chase/attack/death/respawn implementation unchanged',status='PROPOSAL_NOT_APPLIED'))
    for p in rows:
        p['surfaceId']=ex.surface(d,p['terrainLayer'],p['feetPx'][0])['id'];p['continuousSurfaceIds']=[q['id'] for q in d['surfaces'] if q['id'].startswith(p['terrainLayer']+'.') and q['y_px']==p['feetPx'][1] and q['x_span_px'][0]<p['walk'][1]*96 and q['x_span_px'][1]>p['walk'][0]*96]
        x=p['home'][0];p.update(distanceWestPortalU=round(abs(x-.8),3),distanceEastPortalU=round(abs(x-174),3),distanceSafeAnchorU=round(abs(x-6),3),distanceQuestPropU=round(((x-113.25)**2+(p['home'][1]-6)**2)**.5,3))
    rows.sort(key=lambda p:p['slot']);assert len(rows)==22
    counts={k:sum(p['id']==k for p in rows) for k in ['arena-222','arena-203']};assert counts=={'arena-222':9,'arena-203':13}
    assert min(p['walk'][0] for p in rows)>8 and max(p['walk'][1] for p in rows)<165.75
    anchors=copy.deepcopy(source['anchors']);positions={'exit_xnc_to_bvn':[.8,8.25],'anchor_xnc':[6,8.25],'SealPlacement_3':[113.25,6],'exit_xnc_to_coan':[174,11.25]}
    for p in anchors:
        if p['id'] in positions:p['proposedPosition']=positions[p['id']]
        if p['id']=='exit_bvn_to_xnc':p['proposedArrival']=[1.8,8.25]
        if p['id']=='exit_coan_to_xnc':p['proposedArrival']=[178.5,11.25]
        p['status']='PROPOSAL_NOT_APPLIED'
    spatial=dict(status='REVIEW_PENDING',mapId=source['mapId'],npcCount=0,spawn=[6,8.25],safeAnchor='anchor_xnc',anchors=anchors,gateSafeStartX=165.75,gateX=174,safeApproachU=8.25,questMapping=dict(Q10='Existing arena-222 collector and return NPC unchanged',Q11='Existing arena-203 material, smith, shard inventory and SealPlacement_3 only; three artwork seals remain decoration'),mismatches=['Artwork entry proposal Lv12/Q8 differs from actual Lv8/Q8: preserve actual policy.','Artwork HuyenMon SpecialGate differs from actual EdgeExit Lv15/Q11: preserve actual kind/conditions; user decision before integration.','27 artwork placeholders vs 22 actual actors: preserve actual 9+13 roster.','Legacy XNC_LucSiUpperMid2 group is proposed on broad western roof; stable group ID, species and behavior remain unchanged.'],productionApplied=False)
    ex.write(ex.PREVIEW/'mob-placement.json',dict(status='REVIEW_PENDING',counts=counts,mobs=rows,artwork=dict(arena222=dict(status='MISSING_HUYEN_LO_ART_REUSE_EXISTING_NSO',sprite='apps/client-unity/Assets/GameArt/Characters/NSOMobReference/nso-222-poses.png'),arena203=dict(status='MISSING_HUYEN_LO_ART_REUSE_EXISTING_NSO',sprite='apps/client-unity/Assets/GameArt/Probes/CombatArena/mob-203.png')),limitations=['Static placement/clearance proposal; no gameplay actors in movement review.','Native pose/collision, chase bounds, combat/death/respawn and quest/portal smoke require approval and subsequent integration.']))
    ex.write(ex.PREVIEW/'spatial-proposal.json',spatial)
    with (ex.PREVIEW/'mob-placement.csv').open('w') as f:
        w=csv.writer(f,lineterminator='\n');w.writerow(['slot','id','level','legacy_group','layer','x_px','y_px','walk_a','walk_b','clearance_px','spacing_px'])
        for p in rows:w.writerow([p['slot'],p['id'],p['level'],p['group'],p['terrainLayer'],*p['feetPx'],*p['walk'],p['clearancePx'],p['spacingPx']])
    image=ex.base.shared.reconstruct(ex.base.read(ex.OUT/'assembly.json'));dr=ImageDraw.Draw(image)
    for p in rows:
        x,y=p['feetPx'];w,h=p['bodyPx'];a,b=p['walk'];c='#e8bd78' if p['id']=='arena-222' else '#c9a5e1';dr.line((a*96,y-6,b*96,y-6),fill=c,width=4);dr.rectangle((x-w/2,y-h,x+w/2,y),outline=c,width=4);dr.text((x-14,y-h-25),str(p['slot']),fill='white')
    ex.base.shared.write_if_changed(ex.PREVIEW/'review/mob-placement.png',ex.base.shared.png(image));print(json.dumps(counts))
if __name__=='__main__':plan()
