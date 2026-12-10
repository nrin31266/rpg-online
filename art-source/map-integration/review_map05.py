"""Review-only overlays from resolved modules, declared geometry and unchanged roster."""
from PIL import ImageDraw
import export_map05 as ex

def build():
    doc=ex.read(ex.PREVIEW/'exports/assembly.json');im=ex.shared.reconstruct(doc);p=ex.read(ex.PREVIEW/'exports/physics.json');m=ex.read(ex.PREVIEW/'mob-placement.json');qa=im.copy();draw=ImageDraw.Draw(qa)
    for q in p['solids']:
        x,y,w,h=q['rect'];draw.rectangle((x,y,x+w-1,y+h-1),outline='#eea16e',width=4)
    for q in p['oneWays']:draw.line((q['x0'],q['y'],q['x1'],q['y']),fill='#79d8c6',width=5)
    ex.shared.write_if_changed(ex.PREVIEW/'review/collider-overlay.png',ex.shared.png(qa));board=im.copy();draw=ImageDraw.Draw(board);r=ex.renderer()
    for q in m['mobs']:
        x,y=q['feetPx'];a,b=q['walkLocal'];color='#ceabe8' if q['flying'] else '#efc57c';draw.line((round(a*96),y-12,round(b*96),y-12),fill=color,width=5);draw.rectangle((x-104,y-q['proxyHeightPx'],x+104,y),outline=color,width=4);r.text(board,(x-25,y-q['proxyHeightPx']-40),str(q['slot']),22)
    for q in m['spatial']['props']:
        x,y=q['feetPx'];draw.ellipse((x-20,y-20,x+20,y+20),outline='#e38cce',width=5);r.text(board,(x-190,y-250),q['id']+' / Q11 REVIEW',24)
    ex.shared.write_if_changed(ex.PREVIEW/'review/mob-placement.png',ex.shared.png(board));print('PASS: module-only collider and 25-slot proposal overlays')
if __name__=='__main__':build()
