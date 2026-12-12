"""Comparison proposals only. Does not write gameplay bindings or actor assets."""
import json,csv,sys
from pathlib import Path
from collections import Counter,defaultdict
from PIL import Image,ImageDraw
import export_map03 as exporter
ROOT=exporter.ROOT;OUT=exporter.PREVIEW

def make():
    layout=exporter.read(OUT/'layout.json');roster=exporter.read(OUT/'gameplay-roster.json');by=defaultdict(list)
    for row in roster:by[row['group']].append(row)
    # Keep every live slot identity/level/group. The new lane coordinates are a
    # review proposal, not an instruction to replace the live source roster.
    lanes={
      'SHN_WestUpper':('GROUND_02',15,24),
      'SHN_NamWestLow':('GROUND_02',28.5,38.25),
      'SHN_NamWestDeck':('GROUND_04',44.25,52.5),
      'SHN_NamMidFloor':('GROUND_04',55,66),
      'SHN_NamMidBridge':('GROUND_09',98,106),
      'SHN_NamWaterfallDeck':('GROUND_09',107,114),
      'SHN_SoiMidDeck':('OV_A_top_2',44.25,54.75),
      'SHN_SoiMidIsle':('OV_A_top_4',58.5,67.5),
      'SHN_SoiCenterFloor':('GROUND_06',75,86.25),
      'SHN_SoiEastStep':('OV_B_top_2',98,110.25),
      'SHN_SoiEastBank':('GROUND_12',122.5,127.5)}
    tops=layout['surfaces'];groups={g['id']:g for g in layout['mob_groups']};current=[];art=[]
    def validate(p):
        x,y=p['feetPx'];a,b=p['walkPx'];height=78 if p['mob']==178 else 69;width=139 if p['mob']==178 else 75
        for t in range(a,b+1):
            assert any(s['y_px']==y and s['x_span_px'][0]<=t<s['x_span_px'][1] for s in tops),(p['slot'],'unsupported walk',t)
        above=[y-s['y_px']-6 for s in tops if s['y_px']<y and s['x_span_px'][0]<b+width/2 and s['x_span_px'][1]>a-width/2]
        clearance=min(above) if above else None
        assert clearance is None or clearance>=height+36,(p['slot'],'headroom',clearance)
        p.update(availableHeadroomPx=clearance,bodyPx=[width,height],sameHeightWalkSupport=True,
          edgeMarginPx=min(a-s['x_span_px'][0] for s in tops if s['id']==p['surface']),
          portalGapU=round(min(a-72,13176-b)/96,3),runtime='NOT_TESTED: no actors bound in review',
          chasePolicy='Retain native ground support, WalkRegion, PatrolLane and leash checks. Never infer mob navigation from player jump routes.')
    for group,rows in by.items():
        surface,a,b=lanes[group];s=next(s for s in tops if s['id']==surface);a=round(a*96);b=round(b*96)
        for i,row in enumerate(rows):
            x=round(a+(b-a)*(i+.5)/len(rows));p=dict(slot=row['slot'],originalGroup=group,mob=int(row['id'].split('-')[1]),level=row['level'],feetPx=[x,s['y_px']],walkPx=[a,b],surface=surface,definition=row['definition']);validate(p);current.append(p)
    for row in layout['mob_placements']:
        g=groups[row['group_id']];p=dict(slot=row['id'],originalGroup=g['id'],mob=row['mob_id'],level=row['level'],feetPx=row['feet_px'],walkPx=g['walk_region_px'],surface=row['surface_id']);validate(p);art.append(p)
    result=dict(status='REVIEW_PENDING; neither option applied',ppu=96,gameplayCurrent=dict(counts=dict(Counter(str(p['mob']) for p in current)),slots=current),artworkProposal=dict(counts=dict(Counter(str(p['mob']) for p in art)),slots=art),
      preserve=['AI','HP','damage','EXP','drop','Q4 RNG 35% Nam Suong x5','Q5 Soi x8','respawn25s','detect6u','leash12u'],
      issues=['Artwork DS10 patrol ends only 2.25u before east portal; review before binding. Current-count proposal stops at127.5u,9.75u before trigger.',
       'Artwork metadata leash_reference_u=8 is historical proposal; live combat definition is12u. Neither changed.',
       'No mob AI/chase/respawn runtime proof yet. These slots are data/QA only; later integration must run actual actors.',
       'Players can jump between surfaces; grounded mobs remain on same-height continuous lanes. Spawn home and entire lane require support.',
       'Overlapping walk lanes on the same ground floor in current-count option may increase encounter density; user decision pending.'])
    exporter.write(OUT/'mob-placement-options.json',result)
    with (OUT/'mob-placement-options.csv').open('w') as f:
        w=csv.writer(f,lineterminator='\n');w.writerow(['option','slot','mob','level','group','x_px','y_px','surface','walk_min_px','walk_max_px','headroom_px','portal_gap_u'])
        for option,rows in [('current25',current),('art18',art)]:
            for p in rows:w.writerow([option,p['slot'],p['mob'],p['level'],p['originalGroup'],*p['feetPx'],p['surface'],*p['walkPx'],p['availableHeadroomPx'],p['portalGapU']])
    base=Image.open(OUT/'review/environment.png').convert('RGBA');board=Image.new('RGBA',(base.width,base.height*2+96),'#263d32')
    for idx,(label,rows) in enumerate([('GAMEPLAY CURRENT: 14 Nam / 11 Soi - proposal only',current),('ARTWORK PROPOSAL: 6 Nam / 12 Soi - proposal only',art)]):
        im=base.copy();d=ImageDraw.Draw(im)
        for p in rows:
            x,y=p['feetPx'];color='#f9ce67' if p['mob']==53 else '#f68b92';d.line((p['walkPx'][0],y-6,p['walkPx'][1],y-6),fill=color,width=3);d.rectangle((x-22,y-95,x+22,y),outline=color,width=3);exporter.renderer().text(im,(x-35,y-130),str(p['slot']),20)
        board.alpha_composite(im,(0,idx*(base.height+48)));exporter.renderer().text(board,(24,idx*(base.height+48)+10),label,26)
    (OUT/'review').mkdir(exist_ok=True);(OUT/'review/mob-options.png').write_bytes(exporter.shared.png(board));print(json.dumps({k:result[k]['counts'] for k in ['gameplayCurrent','artworkProposal']}))
if __name__=='__main__':make()
