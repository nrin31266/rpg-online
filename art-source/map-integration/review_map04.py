"""Review overlays from the same module reconstruction and proposal JSON."""
from PIL import Image,ImageDraw
import export_map04 as ex

def build():
    data=ex.read(ex.PREVIEW/'exports/assembly.json');im=ex.shared.reconstruct(data);phys=ex.read(ex.PREVIEW/'exports/physics.json');mob=ex.read(ex.PREVIEW/'mob-placement.json');qa=im.copy();d=ImageDraw.Draw(qa)
    for p in phys['solids']:
        x,y,w,h=p['rect'];d.rectangle((x,y,x+w-1,y+h-1),outline='#f6a66e',width=4)
    for p in phys['oneWays']:d.line((p['x0'],p['y'],p['x1'],p['y']),fill='#e8cf79' if p['optional'] else '#77d4c3',width=5)
    ex.shared.write_if_changed(ex.PREVIEW/'review/collider-overlay.png',ex.shared.png(qa));board=im.copy();draw=ImageDraw.Draw(board);r=ex.renderer()
    for p in mob['mobs']:
        x,y=p['feetPx'];a,b=p['walkLocal'];draw.line((round(a*96),y-12,round(b*96),y-12),fill='#eac887',width=5);draw.rectangle((x-30,y-138,x+30,y),outline='#ec9faf' if p['flying'] else '#eac887',width=4);r.text(board,(x-24,y-180),str(p['slot']),22)
    q=mob['props'][0];x,y=q['feetPx'];draw.ellipse((x-20,y-20,x+20,y+20),outline='#c78ced',width=6);r.text(board,(x-160,y-220),'SealPlacement_1 / Q11 proposal',26)
    ex.shared.write_if_changed(ex.PREVIEW/'review/mob-placement.png',ex.shared.png(board));print('PASS review overlays from module + physics + roster proposal')
if __name__=='__main__':build()
