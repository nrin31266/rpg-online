"""Rebuild module-based integration review images; never use panorama as input."""
from pathlib import Path
from PIL import ImageDraw
import export_map03 as e
OUT=Path(__file__).resolve().parent/'review/map03'
def build():
    e.guard();doc=e.read(e.OUTPUT/'assembly.json');image=e.shared.reconstruct(doc);sp=e.read(e.OUTPUT/'spatial.json');OUT.mkdir(parents=True,exist_ok=True)
    e.shared.write_if_changed(OUT/'panorama-environment.png',e.shared.png(image));board=image.copy();d=ImageDraw.Draw(board);r=e.renderer()
    for p in sp['mobs']:
        x,y=p['feetPx'];a,b=p['walkLocal'];pa,pb=p['expectedPatrolLocal'];color='#efc567' if p['expectedDefinitionId']=='arena-53' else '#f08b9a'
        d.line((round(a*96),y-6,round(b*96),y-6),fill=color,width=3);d.line((round(pa*96),y-18,round(pb*96),y-18),fill='#b1e3e1',width=4);d.rectangle((x-27,y-105,x+27,y),outline=color,width=4);r.text(board,(x-35,y-145),f"{p['slot']:02d}",23)
    for p in [sp['spawn'],sp['safeAnchor']]+sp['exits']:
        x=round(p['local'][0]*96);y=round(2016-p['local'][1]*96);d.line((x,y-200,x,y),fill='#83e8ba',width=4);r.text(board,(max(12,min(x+20,image.width-500)),y-200),p['id'],23)
    r.text(board,(24,24),'MAP03 / runtime placement: 14 Nam Lv2 + 11 Soi Lv4 / 25 existing slots',30);r.text(board,(24,76),'Gold: mushroom / pink: wolf / cyan: patrol / line: WalkRegion / marker: native contact feet',23)
    e.shared.write_if_changed(OUT/'mob-distribution.png',e.shared.png(board));phys=e.read(e.OUTPUT/'physics.json');qa=image.copy();d=ImageDraw.Draw(qa)
    for p in phys['solids']:
        x,y,w,h=p['rect'];d.rectangle((x,y,x+w-1,y+h-1),outline='#f6a66e',width=3)
    for p in phys['oneWays']:d.line((p['x0'],p['y'],p['x1'],p['y']),fill='#f0db79',width=5)
    e.shared.write_if_changed(OUT/'collider-surface-plan.png',e.shared.png(qa));print('PASS: module-based panorama, mob distribution and surface plan')
if __name__=='__main__':build()
