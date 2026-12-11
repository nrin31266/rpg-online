"""Native 3px Ancient masonry kit. Procedural authored modules, never panorama-derived.
Reuses accepted Map07 structures at native dimensions. No external/AI generation.
"""
import math,json
from pathlib import Path
from PIL import Image,ImageDraw
import export_map07 as base
from map07_v2_layout import PREVIEW
W,H=18144,4032

def rgb(s):return tuple(bytes.fromhex(s.lstrip('#')))
def color(x,role='body'):
 t=max(0,min(1,x/W));a,b={'body':('#657c7c','#334d59'),'edge':('#adb49c','#a6ab8a'),'shadow':('#394f58','#243942'),'sky':('#9aac9f','#435a6b'),'jade':('#8ea98c','#79b8a4'),'gold':('#b7af81','#bdab70')}[role]
 return tuple(round(x*(1-t)+y*t) for x,y in zip(rgb(a),rgb(b)))+(255,)
def png(im):return base.shared.png(im)
def emit(name,im,catalog,provenance):
 path=PREVIEW/'sprites'/(name+'.png');base.shared.write_if_changed(path,png(im));catalog[name]=dict(path=str(path.relative_to(base.ROOT)),sha256=base.shared.sha(path.read_bytes()),size_px=list(im.size),anchor_px=[im.width//2,im.height],provenance=provenance);return name

def canvas(w,h):return Image.new('RGBA',(w//3,h//3))
def finish(im):return im.resize((im.width*3,im.height*3),Image.Resampling.NEAREST)
def brick(d,box,seed,xworld=9000):
 x0,y0,x1,y1=map(int,box);c=color(xworld);v=(seed*29)%13-6;c=tuple(max(0,min(255,k+v)) for k in c[:3])+(255,);dark=color(xworld,'shadow');lit=tuple(min(255,k+13) for k in c[:3])+(255,)
 d.rectangle((x0,y0,x1,y1),fill=dark);d.polygon([(x0+1,y0+1),(x1-1,y0),(x1,y1-2),(x1-2,y1),(x0,y1-1)],fill=c)
 d.line((x0+2,y0+1,x1-2,y0+1),fill=lit,width=1)
 if (seed*17)%5<3:
  x=x0+(seed*13)%max(1,x1-x0);d.line((x,y0+2,x+3,y0+7,x+1,y0+12),fill=dark,width=1)
 if seed%3==0:d.line((x0+5,y1-2,x0+12,y1-4,x0+17,y1-3),fill=lit,width=1)

def sigil(d,cx,cy,r,accent='#8fbfaa',broken=False):
 for rr,width,col in [(r+4,4,'#253d47'),(r,2,'#ab9d72'),(r-7,2,accent),(r-12,1,'#587d7b')]:d.ellipse((cx-rr,cy-rr,cx+rr,cy+rr),outline=col,width=width)
 pts=[(cx+round(math.cos(a*math.pi/4)*r*.68),cy+round(math.sin(a*math.pi/4)*r*.68)) for a in range(8)];d.line(pts+[pts[0]],fill='#b3ab7a',width=2)
 for k in range(8):
  a=k*math.pi/4;xx=cx+round(math.cos(a)*r*.83);yy=cy+round(math.sin(a)*r*.83);d.line((xx-3,yy-4,xx+4,yy-4,xx+4,yy+4,xx-1,yy+4),fill=accent,width=1)
 d.line((cx-r*.25,cy-r*.45,cx+r*.20,cy-r*.45,cx+r*.20,cy-r*.18,cx-r*.12,cy-r*.18,cx-r*.12,cy+r*.22,cx+r*.35,cy+r*.22),fill=accent,width=3)
 if broken:d.line((cx+r*.2,cy-r-8,cx+r*.05,cy-r*.45,cx+r*.4,cy-r*.1,cx+r*.15,cy+r*.5,cx+r*.35,cy+r+6),fill='#202f3c',width=5)

def background(i):
 # A source background module in world coordinates, with no terrain/actor baked in.
 x0=i*3072;w=min(3072,W-x0);im=canvas(w,H);d=ImageDraw.Draw(im);sw,sh=im.size
 for xx in range(sw):d.line((xx,0,xx,sh),fill=color(x0+xx*3,'sky'))
 for layer in range(3):
  shade=[(108,132,131),(83,113,119),(64,94,103)][layer];shade=tuple(shade)+(255,)
  for j in range(-2,21):
   gx=j*1024+200*layer;xx=(gx-x0)//3;y=120+layer*95+((j*13+layer*7)%9)*13;ww=220+(j%3)*65;hh=350+((j+layer)%4)*65
   d.rectangle((xx,y+40,xx+ww,y+hh),fill=shade);d.polygon([(xx-8,y+40),(xx+ww//4,y+40),(xx+ww//4,y),(xx+ww*3//4,y),(xx+ww*3//4,y+40),(xx+ww+8,y+40)],fill=shade)
   # Broken layered roofs; no modern flat tower rows.
   d.polygon([(xx-12,y+49),(xx+20,y+30),(xx+ww//2,y+14),(xx+ww-22,y+31),(xx+ww+10,y+49)],fill=shade)
   if j%3==1:d.polygon([(xx+ww*.4,y),(xx+ww*.6,y),(xx+ww*.6,y+31),(xx+ww*.4,y+40)],fill=color(gx,'sky'))
   for q in range(1,4):d.rectangle((xx+q*ww//5,y+68,xx+q*ww//5+9,y+hh-10),outline=tuple(min(255,v+9) for v in shade[:3])+(255,),width=2)
 return finish(im)

def field(i,layout):
 x0=i*3072;w=min(3072,W-x0);tops=[s for s in layout['surfaces'] if s['x_span_px'][0]<x0+w and s['x_span_px'][1]>x0]
 miny=min(s['y_px'] for s in tops);im=canvas(w,H-miny);d=ImageDraw.Draw(im)
 for row,y in enumerate(range(0,H-miny,108)):
  for gx in range((x0//216-2)*216,(x0+w+216),216):
   gx+=108 if row%2 else 0;brick(d,((gx-x0)//3,y//3,(gx-x0+213)//3,(y+105)//3),row*41+gx//216,gx)
 # Opaque foundation union. Every standing floor gets its own architectural lip after body masking.
 mask=Image.new('L',im.size);md=ImageDraw.Draw(mask)
 for s in tops:
  a,b=s['x_span_px'];md.rectangle((max(0,a-x0)//3,(s['y_px']-miny)//3,min(w,b-x0)//3,im.height),fill=255)
 im.putalpha(mask)
 # Vertical bonded piers + restrained recessed masonry panels give the stacked body scale.
 for gx in range((x0//864)*864,x0+w,864):
  for s in sorted(tops,key=lambda q:q['y_px']):
   if s['x_span_px'][0]<=gx<s['x_span_px'][1]:
    yy=(s['y_px']-miny)//3;xx=(gx-x0)//3;dd=ImageDraw.Draw(im);dd.rectangle((xx,yy+15,xx+12,im.height),fill=color(gx,'shadow'));dd.line((xx+3,yy+15,xx+3,im.height),fill=color(gx,'edge'),width=1);break
 # Recessed foundation panels and worn joints break broad wall repetition, with opaque infill.
 for gx in range((x0//1728)*1728,x0+w,1728):
  ss=[q for q in tops if q['x_span_px'][0]<=gx+864<q['x_span_px'][1]]
  if not ss:continue
  top=min(q['y_px'] for q in ss);xx=(gx+324-x0)//3;yy=(top+300-miny)//3;ww=300;hh=180
  d=ImageDraw.Draw(im);d.rectangle((xx,yy,xx+ww,yy+hh),fill=color(gx,'shadow'));d.line((xx+2,yy+2,xx+ww-2,yy+2),fill=color(gx),width=3)
  d.rectangle((xx+9,yy+9,xx+ww-9,yy+hh-9),outline=color(gx),width=3)
  # A low-contrast eight-sided seal relief, with incomplete carving on alternate piers.
  sigil(d,xx+ww//2,yy+hh//2,50,'#698a83',gx//1728%3==1)
  d.line((xx+12,yy+hh+22,xx+72,yy+hh+18,xx+93,yy+hh+25),fill=color(gx),width=2)
 # Reapply union alpha after decoration so no pixels exist outside the authored body.
 im.putalpha(mask)
 for s in tops:
  a,b=s['x_span_px'];yy=(s['y_px']-miny)//3;aa=max(0,a-x0)//3;bb=min(w,b-x0)//3-1
  d=ImageDraw.Draw(im);d.rectangle((aa,yy,bb,yy+3),fill=color((a+b)/2,'edge'));d.rectangle((aa,yy+4,bb,yy+11),fill=color((a+b)/2,'shadow'));d.line((aa,yy+12,bb,yy+12),fill=color((a+b)/2,'jade'),width=2)
  for xx in range(aa+12,bb,48):d.line((xx,yy+6,xx+7,yy+6),fill=color((a+b)/2,'gold'),width=1)
 # World-space court pavement, closed opaque body and broken seal tracks under the Boss.
 for gx in range(max(13968,x0),min(W,x0+w),144):
  yy=(2520-miny)//3;xx=(gx-x0)//3;d=ImageDraw.Draw(im);d.line((xx,yy+16,xx+25,yy+16),fill='#b0a06e',width=1);d.line((xx+12,yy+13,xx+12,yy+22),fill='#639b94',width=1)
 return finish(im),[x0,miny]

def support(height=648,broken=False):
 im=canvas(288,height);d=ImageDraw.Draw(im);w,h=im.size
 for y in range(22,h-12,36):brick(d,(20,y,75,min(h-12,y+35)),y,9000)
 for box in [(8,h-15,87,h-7),(2,h-6,93,h-1),(12,13,83,23),(4,4,91,12)]:brick(d,box,13,9000)
 d.line((25,25,25,h-18),fill='#b0b39a',width=2);d.line((66,25,66,h-18),fill='#344e59',width=3)
 if broken:d.polygon([(3,0),(42,0),(31,14),(10,17)],fill=(0,0,0,0))
 return finish(im)

def bridge(width=1728,height=576,kind=0):
 im=canvas(width,height);d=ImageDraw.Draw(im);sw,sh=im.size;d.rectangle((0,0,sw-1,sh-1),fill='#3d5660')
 for j in range(3):
  cx=(j*2+1)*sw//6;r=sw//7;cy=sh-10
  d.pieslice((cx-r,cy-r,cx+r,cy+r),180,360,fill='#253e4c',outline='#a4aa91',width=3)
  d.rectangle((cx-r+4,cy,cx+r-4,sh),fill='#253e4c')
  for k in range(7):
   a=math.pi+k*math.pi/6;x=cx+math.cos(a)*(r+2);y=cy+math.sin(a)*(r+2);d.line((x,y,x+math.cos(a)*7,y+math.sin(a)*7),fill='#667f80',width=3)
  if kind:sigil(d,cx,sh//2,12,'#7cafa1')
 for y in [0,7,14]:d.rectangle((0,y,sw-1,y+3),fill=['#a8ad91','#536e75','#92aa91'][y//7])
 return finish(im)

def hall():
 im=canvas(1440,1152);d=ImageDraw.Draw(im);w,h=im.size
 for y in range(20,h,36):
  for x in range(0,w,72):brick(d,(x,y,x+70,min(h-1,y+34)),x+y,10000)
 for j in range(3):
  cx=80+j*160;d.pieslice((cx-60,95,cx+60,215),180,360,fill='#2e4856',outline='#969f86',width=5);d.rectangle((cx-58,155,cx+58,h-1),fill='#2e4856')
  sigil(d,cx,145,24,'#91b5a2')
 for x in [0,146,306,466]:d.rectangle((x,44,x+14,h-1),fill='#667d7c');d.line((x+2,44,x+2,h-1),fill='#b0af91',width=2)
 for y in [0,12,26]:d.rectangle((0,y,w-1,y+6),fill=['#9ea991','#3d5661','#7b978b'][y//12 if y<24 else 2])
 return finish(im)

def seal_drum():
 im=canvas(1728,1344);d=ImageDraw.Draw(im);w,h=im.size
 # A stepped octagonal sanctum, not an enlarged copy of the common arched door.
 shell=[(0,h),(0,128),(36,128),(36,92),(108,92),(108,54),(180,54),(180,20),(396,20),(396,54),(468,54),(468,92),(540,92),(540,128),(575,128),(575,h)]
 d.polygon(shell,fill='#29424e');d.line(shell+[shell[0]],fill='#9a9f86',width=4)
 for y in range(100,h-25,36):
  for x in range(16,w-20,72):brick(d,(x,y,x+68,y+32),x*3+y,17000)
 d.polygon([(112,h-30),(112,222),(160,174),(416,174),(464,222),(464,h-30)],fill='#1f3443',outline='#a69b71',width=4)
 sigil(d,288,338,52,'#95c0a9',True)  # Entire near seal fits the unchanged gameplay camera at Boss feet.
 # Ancient bronze anchor bars and restrained seal-script accents.
 for x in [76,132,440,496]:
  d.rectangle((x,110,x+8,h-18),fill='#9c966e');d.line((x+2,116,x+2,h-24),fill='#425f67',width=2)
  for y in range(136,h-30,40):d.line((x-3,y,x+10,y+8,x+2,y+12),fill='#86ac9c',width=1)
 for y,aa,bb in [(38,196,380),(66,160,416),(103,120,456),(h-22,16,560),(h-10,0,575)]:d.rectangle((aa,y,bb,y+6),fill='#889982');d.line((aa,y,bb,y),fill='#b9ac7c',width=1)
 return finish(im)

def pylon():
 im=canvas(576,1728);d=ImageDraw.Draw(im);w,h=im.size
 for y in range(72,h-32,40):brick(d,(36,y,155,y+38),y,17000)
 for y,a,b in [(h-30,8,183),(h-14,0,191),(60,20,171),(40,32,159),(20,48,143)]:d.rectangle((a,y,b,y+10),fill='#7e9186');d.line((a,y,b,y),fill='#acaa83',width=2)
 d.line((54,90,54,h-36),fill='#344d5b',width=8);d.line((135,90,135,h-36),fill='#a5a988',width=3)
 sigil(d,96,165,30,'#85b5a2');d.line((83,225,108,260,91,310,110,350,92,412),fill='#84ac99',width=2)
 return finish(im)

def sanctum_rear():
 im=canvas(3264,2304);d=ImageDraw.Draw(im);w,h=im.size
 shape=[(0,h),(0,244),(48,244),(48,188),(144,188),(144,118),(252,118),(252,66),(372,66),(372,20),(716,20),(716,66),(836,66),(836,118),(944,118),(944,188),(1040,188),(1040,244),(w-1,244),(w-1,h)]
 d.polygon(shape,fill='#35515d');d.line(shape+[shape[0]],fill='#899880',width=5)
 for y in range(240,h-25,48):
  for x in range(36,w-36,96):brick(d,(x,y,x+91,y+43),x+y,17800)
 for a,b,y in [(372,716,38),(252,836,87),(144,944,145),(48,1040,215),(0,w-1,h-24)]:
  d.rectangle((a,y,b,y+13),fill='#5c787b');d.line((a,y,b,y),fill='#b3a67a',width=3);d.line((a,y+17,b,y+17),fill='#243e4d',width=4)
 for x in [72,216,840,984]:
  d.rectangle((x,250,x+28,h-30),fill='#789086');d.line((x+5,250,x+5,h-30),fill='#b0ad87',width=3)
 sigil(d,w//2,237,65,'#7da99b',True)
 # Tall recessed wings frame the near seal without creating any rear standing floor.
 for x in [96,856]:
  d.polygon([(x,650),(x,370),(x+60,302),(x+132,370),(x+132,650)],fill='#293f50',outline='#819689',width=4)
  for y in range(395,640,42):d.line((x+45,y,x+88,y+9,x+70,y+18),fill='#7eaa98',width=2)
 return finish(im)

def build(layout):
 r=base.renderer();original=r.load();catalog={};placements=[]
 def add(name,x,y,group='architecture',anchor='feet'):
  w,h=catalog[name]['size_px'];placements.append(dict(asset=name,xy_px=[round(x-(w/2 if anchor=='feet' else 0)),round(y-(h if anchor=='feet' else 0))],group=group,assembly='v2_'+group))
 # Native selected source modules are reused, not recolored/scaled. Empty margins can be cropped on import.
 selected=['rf_column_broken','rf_column_intact','rf_column_cracked','rf_column_special','rf_cornice_0','rf_cornice_1','rf_cornice_2','rf_door_broken','rf_wall_ruin','rf_wall_half','rf_crown','rf_relief','rf_debris_0','rf_debris_1','rf_grass_0','rf_grass_1','p03_fallen','p03_vine','rf_roots','rf_plinth']
 for name in selected:catalog[name]=dict(original['scene']['asset_catalog'][name],provenance=dict(kind='accepted_native_module',source=original['scene']['asset_catalog'][name]['path']))
 for i in range(6):
  name=emit(f'v2_backdrop_{i}',background(i),catalog,dict(recipe='background',section=i));add(name,i*3072,0,'background','top')
  field_im,xy=field(i,layout);name=emit(f'v2_foundation_{i}',field_im,catalog,dict(recipe='field',section=i,layout='layout.json'));add(name,*xy,'terrain','top')
 for name,im,recipe in [('v2_short_pier',support(), 'support648'),('v2_broken_pier',support(864,True),'support864_broken'),('v2_outer_bridge',bridge(1728,432), 'bridge18u'),('v2_hall_bridge',bridge(1728,576,1),'bridge18u_sigil'),('v2_hall_vault',hall(),'hall_colonnade'),('v2_seal_drum',seal_drum(),'octagonal_broken_seal'),('v2_boss_pylon',pylon(),'giant_binding_pylon'),('v2_sanctum_rear',sanctum_rear(),'layered_rear_sanctum')]:emit(name,im,catalog,dict(recipe=recipe,source='map07_v2_art.py',pixelCluster=3))
 def feet(name,x,y,group='architecture'):add(name,x*96,H-y*96,group)
 # Entry: an asymmetric broken gate, not another complete doorway cluster.
 feet('rf_column_broken',11,18);feet('v2_broken_pier',17,18);feet('rf_door_broken',12,18);feet('p03_fallen',7,18,'scenery');feet('rf_roots',14,18,'scenery')
 # Outer: functional viaduct, supported short piers, exposed lower combat road.
 for x in [29,37,46]:feet('v2_short_pier',x,15.75)
 add('v2_outer_bridge',30*96,H-22.5*96,'architecture','top')
 for x in [33,49]:feet('rf_column_broken',x,22.5)
 feet('rf_wall_ruin',39,22.5);feet('rf_debris_1',42,15.75,'scenery')
 # Left archive: three standing levels with varied walls/columns; no repeated door kit.
 for x,y in [(58,21),(72,21),(80,21),(66,28.5),(80,28.5)]:feet('rf_column_cracked' if x<75 else 'rf_column_intact',x,y)
 for x in [64,71,78]:feet('rf_cornice_1',x,28.5)
 feet('rf_relief',73,28.5);feet('p03_fallen',69,13.5,'scenery');feet('rf_wall_half',62,21)
 # Central: a multi-storey colonnaded landmark and the high skybridge.
 feet('v2_hall_vault',99,18);feet('rf_relief',99,25.5)
 for x in [91,107]:feet('rf_column_special',x,18)
 add('v2_hall_bridge',90*96,H-25.5*96,'architecture','top')
 for x in [94,104]:feet('rf_crown',x,25.5)
 # Right: lower broken nave -> rising covered balcony, meeting the low road before the Boss.
 for x in [119,132,137]:feet('rf_column_special',x,21)
 for x in [124,131]:feet('rf_cornice_2',x,28.5)
 feet('rf_wall_ruin',126,21);feet('p03_fallen',135,15.75,'scenery');feet('rf_relief',138,21)
 # Sanctum: single unique octagonal seal + giant binding pylons; no walkable rear platform.
 feet('v2_sanctum_rear',167.25,15.75)
 feet('v2_seal_drum',167.25,15.75)
 for x in [153,181.5]:feet('v2_boss_pylon',x,15.75)
 for x in [148,186]:feet('rf_column_broken',x,15.75)
 for x in [157,177.5]:feet('rf_relief',x,15.75)
 for x in [149,158,176,185]:feet('rf_plinth',x,15.75)
 # Sparse floor debris follows actual low or middle supports; no collider on scenery.
 for name,x,y in [('rf_grass_0',23,16.5),('rf_grass_1',45,15.75),('rf_debris_0',58,13.5),('rf_roots',82,13.5),('rf_debris_1',100,10.5),('rf_grass_0',114,12),('rf_debris_0',141,15.75)]:feet(name,x,y,'scenery')
 scene=dict(id='co-an-cam-dia',version='map07-height-v2',status='REVIEW_PENDING',asset_catalog=catalog,placements=placements,environment=dict(render_groups=['background','terrain','architecture','scenery']))
 return scene

def render(scene):
 im=Image.new('RGBA',(W,H),'#718884')
 for group in scene['environment']['render_groups']:
  for p in scene['placements']:
   if p['group']!=group:continue
   with Image.open(base.ROOT/scene['asset_catalog'][p['asset']]['path']) as src:im.alpha_composite(src.convert('RGBA'),tuple(p['xy_px']))
 return im
