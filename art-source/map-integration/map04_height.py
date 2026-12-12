"""Selective Map04 Height V1; approved inputs and module pixels are read-only."""
import copy
DELTA={'GROUND_18':-72,'OV_A_top_3':72,'OV_A_top_4':144,'OV_A_top_5':144,'OV_A_top_7':72,'BR_A_0':72,'BR_B_0':72,'BR_B_1':72}
ROLES={'main_outbound':'quest_main','main_return':'quest_main','upper_loop_A':'combat_access','upper_loop_B':'quest_access','upper_loop_C':'combat_access','BR_A':'optional_bridge','BR_B':'optional_bridge','BR_C':'optional_bridge','upper_loop_A_return':'combat_access'}
PROFILES={'player':dict(heightPx=129.6,widthPx=62.4,headroomPx=0),'mob':dict(heightPx=138,widthPx=150,headroomPx=18)}
def prepare(source,modified):
    if source['layout'].get('version')=='truc-anh-lam-approved-v2':
        assert not modified,'Height V1 is already promoted; never apply delta twice'
        return dict(source,layout=copy.deepcopy(source['layout']),scene=copy.deepcopy(source['scene']),layers=None),[]
    d=copy.deepcopy(source['layout']);s=copy.deepcopy(source['scene']);old=source['layout'];changes=DELTA if modified else {};tops=old['surfaces']
    def at(x,y):
        options=[p for p in tops if p['x_span_px'][0]<=x<p['x_span_px'][1]]
        return min(options,key=lambda p:abs(p['y_px']-y)) if options else None
    def dy(point):
        p=at(*point);return changes.get(p['id'],0) if p else 0
    def move(point):return [point[0],point[1]+dy(point)]
    for p in d['surfaces']:p['y_px']+=changes.get(p['id'],0)
    for p in d['solid_regions']:
        shift=changes.get(p['id'],0);p['rect_px'][1]+=shift;p['rect_px'][3]-=shift
    for p in d['overlap_surfaces']+d['structural_surfaces']:p['geometry']['y_px']+=changes.get(p['id'],0)
    for region in d['overlap_regions']:
        for p in region['upper_profile']:p['y_px']+=changes.get(p['id'],0)
        for p in region['lower_profile']:
            q=next(q for q in old['surfaces'] if q['kind']=='base_solid' and q['x_span_px'][0]<=p['x_span_px'][0]<q['x_span_px'][1]);p['y_px']+=changes.get(q['id'],0)
    # Reuse authored column pixels; crop/extend vertically by whole existing cells.
    for layer in d['visual_layers']:
        if not modified:continue
        candidates=[p for p in d['surfaces'] if (p['kind']=='base_solid' if layer['id']=='ground' or layer['id'].endswith('_lower') else p.get('visual_layer_id')==layer['id'])]
        columns={}
        for tile in layer['tiles']:columns.setdefault(tile['xy_px'][0],[]).append(tile)
        out=[]
        def top(x):return next((p['y_px'] for p in candidates if p['x_span_px'][0]<=x<p['x_span_px'][1]),2592)
        for x,col in columns.items():
            col.sort(key=lambda p:p['xy_px'][1]);before=col[0]['xy_px'][1];after=top(x);shift=after-before
            if not shift:out.extend(col);continue
            ys={p['xy_px'][1]:p for p in col}
            for y in range(after,col[-1]['xy_px'][1]+72,72):
                src=col[0] if y==after else ys.get(y-shift,col[-2] if len(col)>1 else col[0]);q=copy.deepcopy(src);q['xy_px']=[x,y]
                if y==col[-1]['xy_px'][1]:q=copy.deepcopy(col[-1]);q['xy_px']=[x,y]
                if q.get('tile'):
                    side='left' if top(x-72)>y else 'right' if top(x+72)>y else 'middle'
                    q['tile']=('earth_top_' if y==after else 'earth_bottom_' if y==2520 else 'earth_middle_')+side
                out.append(q)
        layer['tiles']=out
    # Decks move by their own source spans. Post feet stay attached to terrain.
    for p in d['wood_tiles']:
        x,y=p['xy_px'];span=next(q for q in old['structural_surfaces'] if q['geometry']['x_min_px']<=x<q['geometry']['x_max_px'] and q['geometry']['y_px']==y);p['xy_px'][1]+=changes.get(span['id'],0)
    for p in d['bridge_supports']:
        x=p['x_px'];deck=next(q for q in old['structural_surfaces'] if q['id'].startswith(p['bridge']+'_') and q['geometry']['x_min_px']<=x<q['geometry']['x_max_px'] and q['geometry']['y_px']==p['top_px']-18)
        p['top_px']+=changes.get(deck['id'],0);p['bottom_px']+=dy([x,p['bottom_px']]);p['bottom_px']=max(p['bottom_px'],p['top_px']+8)
    moved=[]
    for group in ['placements','material_placements','ground_details']:
        for p in s[group]:
            if group=='placements' and p['group']!='surface_props':continue
            anchor=s['asset_catalog'][p['asset']]['anchor_px'];root=[p['xy_px'][i]+anchor[i] for i in range(2)];shift=dy(root)
            if shift:
                before=list(p['xy_px']);p['xy_px'][1]+=shift;moved.append(dict(group=group,asset=p['asset'],before=before,after=p['xy_px'],deltaY=shift))
    for collection in ['mob_placements','spawns','quest_markers','npc_markers']:
        for p in d.get(collection,[]):p['feet_px']=move(p['feet_px'])
    for p in d['mob_groups']:
        p['feet_y_px']+=changes.get(p.get('surface_id'),0)
    for p in s['scenery']:p['feet_px']=move(p['feet_px'])
    for k,p in s['camera_actor_feet'].items():s['camera_actor_feet'][k]=move(p)
    # Explicit review routes; every reverse direction is driven, no inferred reachability.
    routes=copy.deepcopy(old['routes']);ground=routes.pop('lower_forest');ground[0]=[288,ground[0][1]];ground[-1]=[20016,ground[-1][1]];routes={'main_outbound':ground,'main_return':list(reversed(copy.deepcopy(ground))),**routes}
    for name,points in routes.items():
        for p in points:
            if name.startswith('BR_'):
                spans=[q for q in old['structural_surfaces'] if q['id'].startswith(name+'_') and q['geometry']['x_min_px']<=p[0]<q['geometry']['x_max_px'] and q['geometry']['y_px']==p[1]]
                shift=changes.get(spans[0]['id'],0) if spans else dy(p)
            else:shift=dy(p)
            p[1]+=shift
    # BR_A approaches must stand on terrain before/after the deck, not empty air.
    routes['BR_A'][0]=[4512,1584 if modified else 1440];routes['BR_A'][-1]=[6240,1512 if modified else 1440]
    # The lower trail naturally lands on the short overlapping step at x12432.
    # It cannot fall through that support into the buried floor at the same X.
    for name in ['main_outbound','main_return']:
        pts=[]
        for point in routes[name]:
            if point[0]==12432:pts.extend([[12432,1944],[12648,2016 if modified else 2088]] if name=='main_outbound' else [[12648,2016 if modified else 2088],[12432,1944]])
            else:pts.append(point)
        routes[name]=pts
    if modified:
        for region in d['overlap_regions']:
            if region['id']!='OV_B':continue
            name='upper_loop_'+region['id'][-1];old_route=routes[name];points=[list(old_route[0])]
            for span in region['upper_profile']:
                a,b=span['x_span_px'];y=span['y_px']
                for x in [a+48,b-48]:
                    top=y
                    if region['id']=='OV_B' and 10368<=x<10584:top=1512
                    if region['id']=='OV_C' and 16920<=x<17208:top=1440
                    points.append([x,top])
            routes[name]=points+[list(old_route[-1])]
    if modified:
        # At deck contacts the traversable top is the bridge itself; no falling
        # through an overlapping support to reach a lower waypoint at the same X.
        routes['upper_loop_B']=[([p[0],1512] if p[0]==10416 else p) for p in routes['upper_loop_B']]
        routes['upper_loop_C']=[([p[0],1440] if p[0]==17112 else p) for p in routes['upper_loop_C']]
        routes['upper_loop_A_return']=[([p[0],1512] if 4608<=p[0]<6192 and p[1]==1656 else list(p)) for p in reversed(routes['upper_loop_A'])]
    if modified:
        # Source review crops used deck centers as targets. Crossing a long span
        # before requesting a jump can step off its edge; author entry/exit points
        # on each actual span so the unmodified motor jumps before the edge.
        for name in ['BR_A','BR_B','BR_C']:
            start=list(routes[name][0]);end=list(routes[name][-1]);points=[start]
            for span in d['structural_surfaces']:
                if not span['id'].startswith(name+'_'):continue
                g=span['geometry'];points.extend([[g['x_min_px']+48,g['y_px']],[g['x_max_px']-48,g['y_px']]])
            routes[name]=points+[end]
    d['routes']=routes;d['route_links']=[]
    for name,points in routes.items():
        for i,(a,b) in enumerate(zip(points,points[1:])):d['route_links'].append(dict(id=name+'_'+str(i),route=name,a_px=a,b_px=b,action='walk' if a[1]==b[1] else 'jump' if a[1]>b[1] else 'fall'))
    if modified:d['id']='map04-height-v1';d['status']='REVIEW_PENDING';s['id']='map04-height-v1';s['status']='REVIEW_PENDING'
    return dict(source,layout=d,scene=s,layers=None),moved
