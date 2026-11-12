"""Export only selected NSO135 terrain/layer data; no Unity scene writes."""
import sys,json,shutil,hashlib
from pathlib import Path
ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0,str(ROOT/'art-source/references/nso/tools'))
import map_reference as m
root=ROOT; src=root/'art-source/references/nso/maps'; out=root/'art-source/maps/majo-probe';out.mkdir(parents=True,exist_ok=True)
e=next(x for x in json.loads((src/'manifest.json').read_text())['maps'] if x['id']==135)
w,h,c=m.decode((src/e['layout']).read_bytes()); supports=m.support_flags(2,c,w)
base=m.probe_base_tiles(2,c,w)
pillarCells=[i for i,v in enumerate(base) if v!=m.base_tile(2,c,w,i,supports)]
front=[v if v in m.FOREGROUND[2] else 0 for v in c]
water=[1 if v in {19,134} else 0 for v in c]
top={1,2,3,4,5,6,7,36,37,54,61,73,76,77,78,79,82,83,98,99,100,102,103,108,109,110,112,113,116,117,125,126,127,129,130}
left={61,37,38,127,130,131};right={61,36,39,127,129,132}
segments=[]
for y in range(h):
 for kind,pred in [('Top',lambda v:v in top and v!=7),('Bridge',lambda v:v==7),('Water',lambda v:v in {19,134})]:
  start=None
  for x in range(w+1):
   on=x<w and pred(c[y*w+x])
   if on and start is None:start=x
   if not on and start is not None:
    yy=(h-y)*.75-(.375 if kind=='Water' else 0)
    segments.append(dict(kind=kind,x=(start+x)*.375,y=yy,width=(x-start)*.75,height=.03125)); start=None
for x in range(w):
 for kind,ids,side in [('Left',left,0),('Right',right,1)]:
  start=None
  for y in range(h+1):
   on=y<h and c[y*w+x] in ids
   if on and start is None:start=y
   if not on and start is not None:
    segments.append(dict(kind=kind,x=(x+side)*.75,y=(h-(start+y)/2)*.75,width=.03125,height=(y-start)*.75));start=None
(out/'layout.json').write_text(json.dumps(dict(width=w,height=h,base=base,front=front,water=water,pillarCells=pillarCells,segments=segments),indent=2)+'\n')
target=root/'apps/client-unity/Assets/GameArt/Environment/Majo';target.mkdir(parents=True,exist_ok=True)
shutil.copyfile(src/'assets/tiles/2.png',target/'tiles.png')
print(w,h,len(segments),sorted(set(base+front)-{0}))
