"""Authored Ancient dungeon topology; units -> native pixels, no NSO layout copying."""
import copy
import export_map07 as base
PREVIEW=base.ROOT/'art-source/map-integration/previews/map07-height-v2'
# A continuous low road, a middle pilgrimage balcony, and a high archive/bridge loop.
LANES={
 'low':[(0,18,18),(18,21,17.25),(21,24,16.5),(24,48,15.75),(48,51,15),(51,54,14.25),(54,84,13.5),(84,87,12),(87,111,10.5),(111,114,11.25),(114,117,12),(117,120,12.75),(120,123,13.5),(123,126,14.25),(126,129,15),(129,189,15.75)],
 'middle':[(18,21,19.5),(21,24,21),(24,27,22.5),(27,54,22.5),(54,84,21),(84,87,19.5),(87,108,18),(108,111,19.5),(111,138,21),(138,141,19.5),(141,144,18),(144,145.5,16.5)],
 'high':[(51,54,22.5),(54,57,24),(57,60,25.5),(60,63,27),(63,84,28.5),(84,87,27),(87,108,25.5),(108,111,24),(111,114,22.5)]}
ROLES={'low':'required_main_route','middle':'optional_middle_combat_and_return','high':'optional_high_archive_and_bridge'}
ROLES.update({k+'_return':v for k,v in list(ROLES.items())})
def px(point):return [round(point[0]*96),round(4032-point[1]*96)]
def surfaces(d,lane):return [p for p in d['surfaces'] if p['lane']==lane]
def ends(rows):
 result=[]
 for a,b,h in rows:result.extend([px((a+.5,h)),px((b-.5,h))])
 return result

def build():
 d=dict(id='co-an-cam-dia',version='map07-height-v2',status='REVIEW_PENDING',dimensions=dict(native_px=[18144,4032],ppu=96,cell_px=72,world_units=[189,42]),surfaces=[],solid_regions=[],overlap_surfaces=[],structural_surfaces=[],visual_layers=[],routes={},route_links=[],spawns=[dict(id='PlayerSpawn',feet_px=px((4,18)))],quest_markers=[],mob_placements=[],mob_groups=[],exits=[])
 for lane,rows in LANES.items():
  for i,(a,b,h) in enumerate(rows):
   p=dict(id=f'v2.{lane}.{i:02}',lane=lane,x_span_px=[round(a*96),round(b*96)],y_px=round(4032-h*96),kind='solid_top' if lane=='low' else 'overlap_upper');d['surfaces'].append(p)
   if lane=='low':d['solid_regions'].append(dict(id=p['id'],rect_px=[round(a*96),p['y_px'],round((b-a)*96),round(h*96)]))
   else:
    # Suppress the exact high-start duplicate of middle22.5; stable source surface still records its alias.
    if lane=='high' and i==0:p['physicsAlias']='v2.middle.03';continue
    d['overlap_surfaces'].append(dict(id=p['id'],geometry=dict(x_min_px=round(a*96),x_max_px=round(b*96),y_px=p['y_px']),collision=dict(kind='one_sided_horizontal_edge',allows_upward_passage=True,allow_dropthrough=False)))
 for lane in LANES:
  d['visual_layers'].append(dict(id=lane,sort_order=['low','middle','high'].index(lane)*10,tiles=[dict(xy_px=[x,y]) for p in surfaces(d,lane) for x in range(*p['x_span_px'],72) for y in range(p['y_px'],4032,72)]))
 d['zones']=[dict(id=n,name=label,x_span_px=[round(a*96),round(b*96)]) for n,label,a,b in [('entry','Tiền môn',0,24),('outer','Ngoại vi',24,55.5),('left','Cánh tả',55.5,88.5),('hall','Trung sảnh',88.5,121.5),('right','Cánh hữu',121.5,145.5),('boss','Cấm Điện',145.5,189)]]
 d['overlap_regions']=[]
 for n,x,hs in [('OV_OUTER',39,[15.75,22.5]),('OV_LEFT',72,[13.5,21,28.5]),('OV_HALL',99,[10.5,18,25.5]),('OV_RIGHT',132,[15.75,21])]:
  q=dict(id=n,sample_x=round(x*96),lower_y_px=px((x,hs[0]))[1],upper_y_px=px((x,hs[-1]))[1],levels=[dict(lane=lane,feet_px=px((x,h))) for lane,h in zip(['low','middle','high'] if len(hs)==3 else ['low','middle'],hs)],visual='Opaque masonry foundation, separate thin one-way tops; all actors/effects retain original front sorting.')
  if len(hs)==3:q['middle_y_px']=px((x,hs[1]))[1]
  d['overlap_regions'].append(q)
 d['bridges']=[dict(id='outer_viaduct',lane='middle',span_u=[30,48],height_u=22.5,purpose='First upper/lower choice; 18u flat combat and return'),dict(id='hall_skybridge',lane='high',span_u=[90,108],height_u=25.5,purpose='Upper archive -> right convergence; 18u flat elevated crossing')]
 # End-to-end route alternatives start at the same real arrival and finish beyond the Boss court.
 low=ends(LANES['low']);low[0]=px((.6,18));low[-1]=px((188.4,15.75))
 middle=[px((.6,18)),px((17.5,18))]+ends(LANES['middle'])+[px((148,15.75)),px((188.4,15.75))]
 high=[px((.6,18)),px((17.5,18))]+ends(LANES['middle'][:3])+[px((27.5,22.5)),px((50.5,22.5))]+ends(LANES['high'])+[px((114.5,21)),px((137.5,21))]+ends(LANES['middle'][9:])+[px((148,15.75)),px((188.4,15.75))]
 for name,points in [('low',low),('middle',middle),('high',high)]:
  d['routes'][name]=points;d['routes'][name+'_return']=list(reversed(copy.deepcopy(points)))
 for name,points in d['routes'].items():
  for i,(a,b) in enumerate(zip(points,points[1:])):d['route_links'].append(dict(id=name+'.'+str(i),route=name,a_px=a,b_px=b,action='Jump' if b[1]<a[1] else 'Fall' if b[1]>a[1] else 'Walk',bidirectional=False))
 d['boss']=dict(id='arena-141',status='STATIC_PROXY_ONLY',feet_px=px((167.25,15.75)),floor_span_px=[13968,18144],floor_y_px=2520,combat_area=dict(center_px=px((167.25,15.75)),radius_px=1440),scale=1.15,walk_u=[162.25,172.25],noNewBossPlatforms=True)
 d['spatial_proposal']=dict(spawn=[4,18],arrival=[1.8,18],safeAnchor=[4,17.95],returnExit=[.8,18],entryRule='Existing Lv15 + Q11Completed',returnRule='Existing EdgeExit Lv1, no quest',q12='Existing Lv17 + Q11Completed, kill10 arena-218 then1 arena-141 with IsBoss; no new credit/reward rule',productionBinding=False)
 return d
if __name__=='__main__':base.write(PREVIEW/'layout.json',build())
