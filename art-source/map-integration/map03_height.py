"""Map03 height proposal only: translate approved modules, never edit approved files."""
import copy
DELTA={'OV_A_top_1':72,'OV_A_top_2':72,'OV_A_top_3':72,'OV_A_top_4':144,'OV_A_top_5':72,'OV_B_top_1':72,'OV_B_top_3':72}
ROLES={'main_outbound':'quest_main','main_return':'quest_main','wolf_loop_A':'combat_access','wolf_loop_B':'combat_access'}
PROFILES={'player':dict(heightPx=129.6,widthPx=62.4,headroomPx=0),'mob':dict(heightPx=93,widthPx=150,headroomPx=36)}

def routes(layout):
    """Explicit approach/return waypoints; never infer traversal from adjacency."""
    original=layout['routes']
    if set(ROLES).issubset(original):return copy.deepcopy(original)
    ground=copy.deepcopy(original['main_return_route'])
    # Start/end safely inside boundaries. Routes are review motor intents only.
    ground[0]=[288,ground[0][1]];ground[-1]=[13104,ground[-1][1]]
    west=copy.deepcopy(original['wolf_loop_A'])
    west=[[3936,1512]]+west+[[7008,1512],[6864,1512],[3936,1512]]
    east=[[8736,1584]]+copy.deepcopy(original['wolf_loop_B'])+[[11280,1512],[11328,1512],[11424,1440],[11472,1440],[11568,1296]]
    return dict(main_outbound=ground,main_return=list(reversed(ground)),wolf_loop_A=west,wolf_loop_B=east)

def prepare(data,modified=True):
    old=data['layout'];layout=copy.deepcopy(old);scene=copy.deepcopy(data['scene']);surfaces=old['surfaces'];delta=DELTA if modified else {}
    def at(x,y):
        candidates=[s for s in surfaces if s['x_span_px'][0]<=x<s['x_span_px'][1]]
        if not candidates:return None
        return min(candidates,key=lambda s:abs(s['y_px']-y))
    def shift(point):
        s=at(*point);return delta.get(s['id'],0) if s else 0
    def moved(point):
        out=list(point);out[1]+=shift(point);return out
    moves=[]
    for s in layout['surfaces']:s['y_px']+=delta.get(s['id'],0)
    for e in layout['overlap_surfaces']:e['geometry']['y_px']+=delta.get(e['id'],0)
    for region in layout['overlap_regions']:
        for p in region['upper_profile']:p['y_px']+=delta.get(p['id'],0)
    # Only changed upper columns are retiled. Ground/lower-contact pixels stay exact.
    for layer in layout['visual_layers']:
        if not layer['id'].endswith('_upper') or not modified:continue
        region=next(r for r in layout['overlap_regions'] if r['id']+'_upper'==layer['id'])
        profile=region['upper_profile'];columns={}
        for tile in layer['tiles']:columns.setdefault(tile['xy_px'][0],[]).append(tile)
        def floor(x):
            match=next((s for s in profile if s['x_span_px'][0]<=x<s['x_span_px'][1]),None)
            if match:return match['y_px']
            return next((s['y_px'] for s in surfaces if s['kind']=='solid' and s['x_span_px'][0]<=x<s['x_span_px'][1]),2016)
        result=[]
        for x,col in columns.items():
            col=sorted(col,key=lambda t:t['xy_px'][1]);top=floor(x);change=top-col[0]['xy_px'][1]
            neighbors_changed=any(delta.get((at(xx,col[0]['xy_px'][1]) or {}).get('id'),0) for xx in [x-72,x,x+72])
            if not change and not neighbors_changed:result.extend(col);continue
            original={q['xy_px'][1]:q for q in col}
            for y in range(top,2016,72):
                q=copy.deepcopy(original.get(y-change,col[-2]));q['xy_px']=[x,y]
                side='left' if floor(x-72)>y else 'right' if floor(x+72)>y else 'middle'
                if y==1944:q=copy.deepcopy(col[-1]);q['xy_px']=[x,y]
                elif y==top:
                    q=copy.deepcopy(col[0]);q['xy_px']=[x,y];q['module']=None;q['tile']='earth_top_'+side
                    if side=='middle' and (col[0]['tile'] or '').startswith('earth_top_middle'):q['tile']=col[0]['tile']
                else:
                    if (q.get('tile') or '').startswith('earth_bottom_'):q=copy.deepcopy(col[-2]);q['xy_px']=[x,y]
                    if side!='middle':q['tile']='earth_middle_'+side;q['module']=None
                    elif q.get('tile') in ['earth_middle_left','earth_middle_right']:q['tile']='earth_middle_middle';q['module']=None
                result.append(q)
        layer['tiles']=result
    for key in ['mob_placements','quest_markers','spawns','npc_markers']:
        for p in layout.get(key,[]):p['feet_px']=moved(p['feet_px'])
    for group in layout['mob_groups']:
        s=next(s for s in surfaces if s['id']==group['surface_id']);group['feet_y_px']+=delta.get(s['id'],0)
    # A module's authored anchor locates its supporting surface. Translate the
    # whole module including foliage/root; no image scaling or pixel redraw.
    for p in scene['placements']:
        if p['group']!='surface_props':continue
        anchor=scene['asset_catalog'][p['asset']]['anchor_px'];root=[p['xy_px'][i]+anchor[i] for i in range(2)];dy=shift(root)
        if dy:
            before=list(p['xy_px']);p['xy_px'][1]+=dy;moves.append(dict(asset=p['asset'],rootBefore=root,before=before,after=list(p['xy_px']),deltaY=dy))
    for p in scene['scenery']:p['feet_px']=moved(p['feet_px'])
    for p in scene['ground_details']:p['xy_px']=moved(p['xy_px'])
    for name,point in scene['camera_actor_feet'].items():scene['camera_actor_feet'][name]=moved(point)
    # Build route sidecar without touching the approved route/source files.
    layout['routes']=routes(old)
    if modified:
        for points in layout['routes'].values():
            for p in points:p[1]+=shift(p)
    layout['route_links']=[]
    for name,points in layout['routes'].items():
        for i,(a,b) in enumerate(zip(points,points[1:])):
            layout['route_links'].append(dict(id=name+'_'+str(i),route=name,a_px=list(a),b_px=list(b),action='walk' if a[1]==b[1] else 'jump' if b[1]<a[1] else 'fall',verification='REVIEW_PENDING'))
    if modified:
        layout['id']='map03-height-v1';layout['status']='REVIEW_PENDING';scene['id']='map03-height-v1';scene['status']='REVIEW_PENDING'
        scene['source_artwork_version']=scene['version'];scene['version']='map03-height-v1'
        scene['layout_path']='art-source/map-integration/previews/map03-height-v1/layout.json'
        scene['approval_notes']='Unapproved placement/height proposal; original approved-v1 remains unchanged.'
    return dict(data,layout=layout,scene=scene,layers=None),moves
