"""Review-only spatial proposal for the unchanged 24-slot Map04 roster."""
import csv,json
from pathlib import Path
import export_map04 as ex
ROOT=ex.ROOT
# slot lists keep the original spawnGroup identity, including airborne groups.
LANES=[([0,1],'OV_A_top_6',49.5,62.0),([9,10],'GROUND_07',65,77),([11,12,13,14],'GROUND_02',18,37),([15,16,17],'GROUND_17',118.5,128.25),([18,19,20],'GROUND_22',151,169),([2],'BR_A_0',52,60),([3,4],'OV_B_top_4',96.5,106.5),([5,6],'BR_B_1',111,120),([7,8],'OV_C_top_4',161,171),([21,22,23],'BR_C_2',183,190)]
def plan():
    source=ex.read(ROOT/'art-source/map-integration/inputs/map04-existing-roster.json');d=ex.read(ex.PREVIEW/'layout.json');tops={p['id']:p for p in d['surfaces']};tops.update({p['id']:dict(x_span_px=[p['geometry']['x_min_px'],p['geometry']['x_max_px']],y_px=p['geometry']['y_px']) for p in d['structural_surfaces']});slots=[]
    for ids,surface,a,b in LANES:
        top=tops[surface];a=max(a,top['x_span_px'][0]/96+.35);b=min(b,top['x_span_px'][1]/96-.35);assert b>a
        for i,idx in enumerate(ids):
            old=source['mobs'][idx];x=a+(b-a)*(i+.5)/len(ids);y=(2592-top['y_px'])/96
            patrol=[max(a,x+v-old['home'][0]) for v in old['patrol']];patrol=[min(b,p) for p in patrol];patrol.sort()
            slots.append(dict(slot=idx,definition=old['id'],level=old['level'],legacySpawnGroup=old['group'],flying=old['flying'],surface=surface,feetPx=[round(x*96),top['y_px']],local=[x,y],walkLocal=[a,b],patrolLocal=patrol,proposal='REVIEW_ONLY; no production binding',aiPolicy='Original flying AI: bounded home/hover/dive/return' if old['flying'] else 'Original ground AI: continuous same-Y support; no navigation across step'))
    slots.sort(key=lambda p:p['slot']);assert len(slots)==24 and len({p['slot'] for p in slots})==24
    counts={k:sum(p['definition']==k for p in slots) for k in ['arena-178','arena-131','arena-134']};assert counts=={'arena-178':4,'arena-131':10,'arena-134':10}
    prop=dict(id='SealPlacement_1',kind='QuestProp',requiredLevel=15,requiredQuestId='Q11',surface='OV_B_top_4',feetPx=[10080,1656],local=[105,9.75],meaning='Real Q11 restoration point; artwork TA4_BrokenSeal/Q8 remains decor',productionApplied=False)
    out=dict(status='REVIEW_PENDING',source='inputs/map04-existing-roster.json',counts=counts,mobs=slots,props=[prop],safeAnchor=dict(id='anchor_tal',feetPx=d['spawns'][0]['feet_px']),exits=d['exits'],limitations=['Airborne slots must be validated with real AI during later binding; no claim from empty review.','Ground patrol intervals have native support but not a production chase test.','Quest marker is proposed placement only; Q11 policy remains unchanged.'])
    ex.write(ex.PREVIEW/'mob-placement.json',out)
    with (ex.PREVIEW/'mob-placement.csv').open('w') as f:
        w=csv.writer(f,lineterminator='\n');w.writerow(['slot','definition','level','source_group','surface','x_u','y_u','walk_min_u','walk_max_u','patrol_min_u','patrol_max_u','flying'])
        for p in slots:w.writerow([p['slot'],p['definition'],p['level'],p['legacySpawnGroup'],p['surface'],*p['local'],*p['walkLocal'],*p['patrolLocal'],p['flying']])
    print(counts)
if __name__=='__main__':plan()
