"""Same-scale review comparisons and explicit terrain pacing metrics, no art generation."""
import statistics
from pathlib import Path
from PIL import Image,ImageDraw
import export_map05_v2 as e

def build():
 r=e.PREVIEW/'review';files=[r/'approved-v1.png',r/'height-v1.png',r/'environment.png'];out=Image.new('RGB',(2880,2190),(29,37,36));draw=ImageDraw.Draw(out)
 for i,p in enumerate(files):
  with Image.open(p) as im:
   draw.text((16,i*730+10),p.name+' '+str(im.size)+' native / all rows 1:6',fill='white');out.paste(im.convert('RGB').resize((2880,672),Image.Resampling.NEAREST),(0,i*730+42))
 e.base.shared.write_if_changed(r/'comparison.png',e.base.shared.png(out))
 summary={};chart=Image.new('RGB',(2160,940),'#1e2928');draw=ImageDraw.Draw(chart)
 layers=['OV_A_upper','OV_B_upper','OV_C_upper','overlook_spur'];layouts=[e.read(e.base.PACKAGE/'layout.json'),e.read(e.base.PREVIEW/'layout.json'),e.read(e.PREVIEW/'layout.json')]
 for i,(label,d) in enumerate(zip(['approved-v1','height-v1','height-v2'],layouts)):
  base=[p for p in d['surfaces'] if p['kind']=='solid_top'];widths=[p['x_span_px'][1]-p['x_span_px'][0] for p in base]
  summary[label]=dict(terrainPeakHeightPx={layer:4032-min(p['y_px'] for p in d['surfaces'] if p['id'].startswith(layer+'.')) for layer in layers},baseSurfaceChanges=len(base)-1,medianBaseFlatRunPx=statistics.median(widths),baseLongRunTotalPx=sum(x for x in widths if x>=1152),combatCandidateShelves=[dict(id=p['id'],widthU=(p['x_span_px'][1]-p['x_span_px'][0])/96,heightU=(4032-p['y_px'])/96) for p in base if p['x_span_px'][1]-p['x_span_px'][0]>=864],landmarks=d['landmarks'],foregroundPropCount=sum(p['group']=='surface_props' for p in layouts_scene(label)['placements']))
  y0=40+i*300;draw.text((22,y0),label+' / base path in gold; skyline in teal; same axes 0..180u, 0..30u',fill='white')
  for h in [0,6,12,18,24,30]:
   y=y0+250-h*6.5;draw.line((60,y,2110,y),fill='#384744');draw.text((16,y-7),str(h)+'u',fill='#becbc2')
  for x in [0,30,60,90,120,150,180]:draw.text((60+x*11.38,y0+262),str(x),fill='#becbc2')
  for color,sky in [('#73d0ba',True),('#ecc57b',False)]:
   points=[]
   for col in range(240):
    candidates=[p['y_px'] for p in d['surfaces'] if p['x_span_px'][0]<=col*72<p['x_span_px'][1] and (sky or p['kind']=='solid_top')];height=(4032-min(candidates))/96;points.extend([(60+col*.75*11.38,y0+250-height*6.5),(60+(col+1)*.75*11.38,y0+250-height*6.5)])
   draw.line(points,fill=color,width=3)
 e.write(e.PREVIEW/'design-audit.json',summary);e.base.shared.write_if_changed(r/'terrain-profiles.png',e.base.shared.png(chart))
 print('PASS: same-scale panoramas, terrain profiles and design metrics')
def layouts_scene(label):return e.read((e.base.PACKAGE if label=='approved-v1' else e.base.PREVIEW if label=='height-v1' else e.PREVIEW)/'scene.json')
if __name__=='__main__':build()
