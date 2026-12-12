"""Map05 Height V2: authored pacing recipe using the unchanged module compositor."""
import argparse,copy,csv,json,math,shutil
from pathlib import Path
from PIL import Image,ImageDraw
import export_map05 as base
import terrain_height_audit as audit
ROOT=base.ROOT;PREVIEW=ROOT/'art-source/map-integration/previews/map05-height-v2';OUT=PREVIEW/'exports'
# Native grid columns, row of the standing surface; Y grows downward.
PROFILES={
 'base':[(0,24,48),(24,30,47),(30,54,46),(54,62,45),(62,74,44),(74,82,43),(82,92,42),(92,100,41),(100,128,40),(128,136,42),(136,144,44),(144,180,46),(180,188,45),(188,196,44),(196,220,43),(220,240,44)],
 'OV_A_upper':[(32,38,44),(38,44,42),(44,64,40),(64,68,42)],
 'OV_B_upper':[(66,72,42),(72,78,40),(78,84,38),(84,90,36),(90,96,34),(96,102,32),(102,108,30),(108,114,28),(114,124,26),(124,127,28),(127,130,30),(130,133,32),(133,136,34),(136,139,36),(139,142,38),(142,145,40),(145,148,42),(148,151,44),(151,154,46)],
 'OV_C_upper':[(190,196,42),(196,202,40),(202,218,38),(218,230,39),(230,234,41),(234,238,43),(238,240,44)],
 'overlook_spur':[(204,208,36),(208,212,34),(212,220,34)]}
ROLES={'lower_pass':'required_quest_main','upper_loop_A':'combat_access_west_terrace','upper_loop_B':'combat_access_waterfall_summit','upper_loop_C':'quest_combat_quarry_east_pass','overlook_spur':'optional_exploration_dead_end_return_west'}
ROLES.update({k+'_return':v for k,v in list(ROLES.items())})
PROFILE_BODIES={'player':dict(heightPx=129.6,widthPx=62.4,headroomPx=0),'mob':dict(heightPx=186,widthPx=208,headroomPx=18)}
def read(p):return base.read(p)
def write(p,value):base.write(p,value)
def tops(layer):return [dict(id=layer+'.v2s'+str(i),x_span_px=[a*72,b*72],y_px=y*72,kind='solid_top' if layer=='base' else 'overlap_upper') for i,(a,b,y) in enumerate(PROFILES[layer])]
def surface(layer,x):return next(p for p in tops(layer) if p['x_span_px'][0]<=x<p['x_span_px'][1])
def feet(layer,x):return [x,surface(layer,x)['y_px']]
def tile_layer(layer,order):
 columns={x:y for a,b,y in PROFILES[layer] for x in range(a,b)};tiles=[]
 for col,top in columns.items():
  for row in range(top,56):
   left=columns.get(col-1,56)>row;right=columns.get(col+1,56)>row
   side='left' if left else 'right' if right else 'middle'
   forest=layer=='base' and col<21
   if row==top:
    key=('earth_top_'+side if forest else 'rock_top_'+side)
    if side=='middle':key=('earth_top_middle' if forest else ['rock_top_middle','rock_top_v1','rock_top_v2'][col%3])
   elif row==55:key='earth_bottom_'+side if forest and side in ['left','middle'] else 'rock_bottom_middle'
   else:key=('earth_middle_'+side if forest else 'rock_'+side) if side!='middle' else ('earth_middle_middle' if forest else 'rock_body_'+str((col+row)%3))
   tiles.append(dict(xy_px=[col*72,row*72],tile=key if key.startswith('earth_') else None,module=None if key.startswith('earth_') else key))
 return dict(id=layer,sort_order=order,auto_generate_collision=False,body_collider=None,tiles=tiles)
def ends(profile):
 result=[]
 for q in profile:
  a,b=q['x_span_px'];result.extend([[a+48,q['y_px']],[b-48,q['y_px']]])
 return result

def prepare(source):
 d=copy.deepcopy(source['layout']);s=copy.deepcopy(source['scene']);d.update(id='map05-height-v2',version='map05-height-v2',status='REVIEW_PENDING');s.update(id='map05-height-v2',version='map05-height-v2',status='REVIEW_PENDING')
 d['surfaces']=[p for layer in PROFILES for p in tops(layer)]
 d['solid_regions']=[dict(id=p['id'],rect_px=[p['x_span_px'][0],p['y_px'],p['x_span_px'][1]-p['x_span_px'][0],4032-p['y_px']]) for p in tops('base')]
 d['overlap_surfaces']=[dict(id=p['id'],geometry=dict(x_min_px=p['x_span_px'][0],x_max_px=p['x_span_px'][1],y_px=p['y_px']),collision=dict(kind='one_sided_horizontal_edge',allows_upward_passage=True,allow_dropthrough=False),runtime='REVIEW_PENDING') for p in d['surfaces'] if p['kind']!='solid_top']
 d['structural_surfaces']=[];d['visual_layers']=[tile_layer(k,i*10) for i,k in enumerate(PROFILES)]
 d['overlap_regions']=[]
 for letter,x in [('A',3600),('B',8352),('C',15120)]:
  name='OV_'+letter;profile=tops(name+'_upper');reg=dict(id=name,upper_profile=[{k:v for k,v in p.items() if k in ['x_span_px','y_px']} for p in profile],lower_profile=[{k:v for k,v in p.items() if k in ['x_span_px','y_px']} for p in tops('base') if p['x_span_px'][1]>profile[0]['x_span_px'][0] and p['x_span_px'][0]<profile[-1]['x_span_px'][1]],sample_x=x,lower_y_px=surface('base',x)['y_px'],visual='opaque rock to world bottom; independent one-way floors; actor in front, no tunnel')
  if letter=='C':reg['summit_spur']=dict(layer_id='overlook_spur',profile=[{k:v for k,v in p.items() if k in ['x_span_px','y_px']} for p in tops('overlook_spur')],role='pine overlook optional branch; return west')
  d['overlap_regions'].append(reg)
 routes={'lower_pass':ends(tops('base')),'upper_loop_A':[feet('base',32*72-96)]+ends(tops('OV_A_upper'))+[feet('OV_B_upper',72*72-48),feet('base',73*72)],'upper_loop_B':[feet('OV_A_upper',65*72)]+ends(tops('OV_B_upper'))+[feet('base',155*72)],'upper_loop_C':[feet('base',190*72-96)]+ends(tops('OV_C_upper')),'overlook_spur':[feet('OV_C_upper',204*72-96)]+ends(tops('overlook_spur'))}
 routes['lower_pass'][0]=[96,3456];routes['lower_pass'][-1]=[17184,3168]
 # Directed support reconciliation is the V1 rule, scoped to this new recipe.
 def compile_main(points):
  result=[points[0]];prior=points[0][1]
  for x,y in points[1:]:
   limit=prior-179.3548 if y<prior else prior
   candidates=[p['y_px'] for p in d['surfaces'] if p['x_span_px'][0]<x+31.2 and p['x_span_px'][1]>x-31.2 and limit<=p['y_px']<=y]
   assert candidates,(x,y,prior);prior=min(candidates);result.append([x,prior])
  return result
 d['routes']={}
 for name,points in routes.items():
  d['routes'][name]=compile_main(points) if name=='lower_pass' else points
  d['routes'][name+'_return']=compile_main(list(reversed(points))) if name=='lower_pass' else list(reversed(copy.deepcopy(points)))
 d['route_links']=[]
 for name,points in d['routes'].items():
  for i,(a,b) in enumerate(zip(points,points[1:])):d['route_links'].append(dict(id=name+'.'+str(i),route=name,a_px=a,b_px=b,action='Jump' if b[1]<a[1] else 'Fall' if b[1]>a[1] else 'Walk',bidirectional=False))
 d['spawns']=[dict(id='SafeAnchor',feet_px=[288,3456],facing='right'),dict(id='EastArrivalCandidate',feet_px=[16992,3168],facing='left')]
 d['quest_markers']=[dict(id='ChiselMarks',feet_px=feet('base',12024),role='decor only'),dict(id='SealScar',feet_px=feet('base',12744),role='decor only; not actual Q11 object')]
 d['mob_placements']=[];d['mob_groups']=[]
 d['landmarks']=[dict(id='wind_pine_overlook',feet_px=feet('overlook_spur',15408),role='natural pine, no interaction'),dict(id='main_waterfall',role='unchanged four-phase flow at x8208,1152..3672')]
 for p in d['exits']:
  y=3456 if p['id']=='to_bamboo' else 3168;p['trigger_rect_px'][1]=y-144
 # Preserve every background placement and approved geology field; author foreground deliberately.
 s['placements']=[p for p in s['placements'] if p['group']!='surface_props']
 def prop(asset,layer,x):
  x,y=feet(layer,x);ax,ay=s['asset_catalog'][asset]['anchor_px'];s['placements'].append(dict(asset=asset,group='surface_props',xy_px=[x-ax,y-ay],role='V2 authored landmark/rest/combat edge'))
 for asset,layer,x in [('bamboo_young','base',720),('large_boulder','base',1440),('cliff_pine_0','OV_A_upper',3744),('camp_awning','base',2808),('crate','base',3096),('low_juniper','base',2088),('cliff_pine_0','OV_B_upper',7056),('cliff_pine_1','OV_B_upper',9072),('camp_awning','base',11808),('carrying_baskets','base',12240),('chisel_marks','base',12528),('cliff_pine_2','overlook_spur',15408),('firewood','OV_C_upper',16056),('crate','OV_C_upper',16344),('cliff_pine_1','OV_C_upper',16992),('low_juniper','base',13248),('mountain_scree','base',9936),('mountain_scree','OV_C_upper',14472),('mountain_grass_0','base',3888),('mountain_grass_1','OV_A_upper',4392),('mountain_grass_1','OV_B_upper',7632),('mountain_grass_0','base',11160),('mountain_grass_1','base',12600),('mountain_grass_0','OV_C_upper',15768),('mountain_grass_1','base',17352-288)]:prop(asset,layer,x)
 # Re-anchor existing material pieces to the corresponding new tier at the same X.
 old=source['layout']['surfaces']
 for p in s['material_placements']:
  ax,ay=s['asset_catalog'][p['asset']]['anchor_px'];x=p['xy_px'][0]+ax;y=p['xy_px'][1]+ay
  candidates=[q for q in old if q['x_span_px'][0]<=x<q['x_span_px'][1]]
  if not candidates:continue
  q=min(candidates,key=lambda q:abs(q['y_px']-y));layer=q['id'].split('.')[0];layer=layer if layer in PROFILES and any(a*72<=x<b*72 for a,b,_ in PROFILES[layer]) else 'base'
  p['xy_px'][1]+=surface(layer,x)['y_px']-q['y_px']
 s['ground_details']=[]
 for layer in PROFILES:
  for q in tops(layer):
   for x in range(*q['x_span_px'],72):
    if any(p['x_span_px'][0]<=x<p['x_span_px'][1] and p['y_px']<q['y_px'] for p in d['surfaces']):s['ground_details'].append(dict(asset='rock_lower_cap_'+str((x//72)%3),xy_px=[x,q['y_px']],role='opaque independent lower floor lip'))
 for name,p in s['camera_actor_feet'].items():s['camera_actor_feet'][name]=feet('base',min(17184,max(96,p[0])))
 for p in s['zone_reviews'].values():p['actor_feet_px']=feet('base',min(17184,max(96,p['actor_feet_px'][0])))
 return dict(source,layout=d,scene=s,layers=None)

def comparison(data):
 def metrics(d):
  ss=d['surfaces'];points=d['routes']['lower_pass'];dy=[a[1]-b[1] for a,b in zip(points,points[1:])];flat=[p['x_span_px'][1]-p['x_span_px'][0] for p in ss if p['kind']=='solid_top'];bands={'west':[0,5832],'waterfall':[5832,11088],'pine_and_pass':[11088,17280]}
  return dict(surfaceCount=len(ss),directedLinks=len(d['route_links']),mainTotalVariationPx=sum(abs(x) for x in dy),mainForwardClimbs=sum(x>0 for x in dy),mainReverseClimbs=sum(x<0 for x in dy),mainAboveShortJump=sum(abs(x)>179.3548 for x in dy),flatRunsPx=flat,flatRunsAtLeast12u=sum(x>=1152 for x in flat),baseCombatShelvesAtLeast9u=sum(x>=864 for x in flat),highestTerrainByClusterPx={k:4032-min(p['y_px'] for p in ss if p['x_span_px'][0]<b and p['x_span_px'][1]>a) for k,(a,b) in bands.items()},note='Geometry counts are level transitions, not measured key presses; runtime traversal records jump requests separately.')
 approved=read(base.PACKAGE/'layout.json');v1=read(base.PREVIEW/'layout.json');result={k:metrics(v) for k,v in [('approved-v1',approved),('height-v1',v1),('height-v2',data['layout'])]};write(PREVIEW/'layout-comparison.json',result);return result

def export(evidence):
 locks=base.guard();r=base.renderer();original=r.load();original['layers']=None;data=prepare(original)
 for name in ['layout','scene']:write(PREVIEW/(name+'.json'),data[name])
 report=audit.audit(data['layout'],ROLES,PROFILE_BODIES);audit.save(report,OUT/'height-audit.json',(PREVIEW/'layout.json').relative_to(ROOT))
 assert all(not p['flags'] for p in report['links']),[(p['id'],p['flags']) for p in report['links'] if p['flags']]
 for p in [Path(__file__),Path(base.__file__),Path(base.shared.__file__),Path(audit.__file__),PREVIEW/'layout.json',PREVIEW/'scene.json',OUT/'height-audit.json']:locks[str(p.relative_to(ROOT))]=base.shared.sha(p.read_bytes())
 base.geometry(data,OUT,locks,PREVIEW/'layout.json');doc=base.artwork(r,data,False,OUT,locks,'map05-height-v2',evidence);doc.update(adapter='bach-van-nhai-height-v2',exporter=dict(path=str(Path(__file__).relative_to(ROOT)),sha256=base.shared.sha(Path(__file__).read_bytes())));write(OUT/'assembly.json',doc)
 data['layers']=r.layers(data);environment=r.render(data,show_mobs=False)
 for n,im in [('environment',environment),('height-audit',audit.overlay(environment,report)),('terrain-only',r.render(data,terrain_only=True,show_mobs=False))]:base.shared.write_if_changed(PREVIEW/'review'/(n+'.png'),base.shared.png(im))
 original['layers']=r.layers(original);approved=r.render(original,show_mobs=False);base.shared.write_if_changed(PREVIEW/'review/approved-v1.png',base.shared.png(approved));shutil.copyfile(base.PREVIEW/'review/environment.png',PREVIEW/'review/height-v1.png')
 overlays=environment.copy();draw=ImageDraw.Draw(overlays)
 for p in data['layout']['solid_regions']:
  x,y,w,h=p['rect_px'];draw.rectangle((x,y,x+w-1,y+h-1),outline='#eda36e',width=4)
 for p in data['layout']['overlap_surfaces']:
  g=p['geometry'];draw.line((g['x_min_px'],g['y_px'],g['x_max_px'],g['y_px']),fill='#68d9c0',width=5)
 base.shared.write_if_changed(PREVIEW/'review/collider-overlay.png',base.shared.png(overlays))
 stats=comparison(data);print(json.dumps(dict(placements=len(doc['commands']),assets=len(doc['assets']),metrics=stats['height-v2']),ensure_ascii=False))
if __name__=='__main__':
 p=argparse.ArgumentParser();p.add_argument('--evidence',type=Path,default=Path('/tmp/huyen-lo-map05-v2/source'));a=p.parse_args();export(a.evidence)
