"""Review-only selective mountain height recipe; approved source stays immutable."""
import copy
DELTA={'OV_C_upper.s11':72,'OV_C_upper.s12':216,'OV_C_upper.s13':216,'OV_C_upper.s14':144,'OV_C_upper.s15':72,'OV_C_upper.s17':-72}
ROLES={'lower_pass':'required_quest_main','upper_loop_A':'combat_access_west_terrace','upper_loop_B':'combat_access_waterfall_summit','upper_loop_C':'quest_combat_quarry_east_pass','overlook_spur':'optional_exploration_dead_end_return_west'}
ROLES.update({k+'_return':v for k,v in list(ROLES.items())});ROLES['controlled_return']='proposal_fall_requires_edge_exit_not_dropthrough'
PROFILES={'player':dict(heightPx=129.6,widthPx=62.4,headroomPx=0),'mob':dict(heightPx=138,widthPx=150,headroomPx=18)}
def prepare(source,modified):
    d=copy.deepcopy(source['layout']);s=copy.deepcopy(source['scene']);old=source['layout'];changes=DELTA if modified else {};tops=old['surfaces'];moved=[]
    def at(x,y):
        options=[p for p in tops if p['x_span_px'][0]<=x<p['x_span_px'][1]]
        return min(options,key=lambda p:abs(p['y_px']-y)) if options else None
    def shift(point):
        p=at(*point);return changes.get(p['id'],0) if p else 0
    def move(point):return [point[0],point[1]+shift(point)]
    for p in d['surfaces']:p['y_px']+=changes.get(p['id'],0)
    for p in d['overlap_surfaces']+d['structural_surfaces']:p['geometry']['y_px']+=changes.get(p['id'],0)
    for p in d['solid_regions']:
        dy=changes.get(p['id'],0);p['rect_px'][1]+=dy;p['rect_px'][3]-=dy
    for reg in d['overlap_regions']:
        for layer in [reg['upper_profile'],reg.get('summit_spur',{}).get('profile',[])]:
            for p in layer:
                src=next(t for t in tops if t['x_span_px']==p['x_span_px'] and t['y_px']==p['y_px']);p['y_px']+=changes.get(src['id'],0)
    for layer in d['visual_layers']:
        if not modified:continue
        columns={}
        for tile in layer['tiles']:columns.setdefault(tile['xy_px'][0],[]).append(tile)
        out=[]
        for x,col in columns.items():
            col.sort(key=lambda p:p['xy_px'][1]);before=col[0]['xy_px'][1];src=at(x,before);dy=changes.get(src['id'],0) if src else 0
            if not dy:out.extend(col);continue
            ys={p['xy_px'][1]:p for p in col}
            for y in range(before+dy,col[-1]['xy_px'][1]+72,72):
                q=copy.deepcopy(ys.get(y-dy,col[-2] if len(col)>1 else col[0]));q['xy_px']=[x,y]
                if y==col[-1]['xy_px'][1]:q=copy.deepcopy(col[-1]);q['xy_px']=[x,y]
                out.append(q)
        layer['tiles']=out
    for group in ['placements','material_placements','ground_details']:
        for p in s[group]:
            if group=='placements' and p['group']!='surface_props':continue
            anchor=s['asset_catalog'][p['asset']]['anchor_px'];root=[p['xy_px'][i]+anchor[i] for i in range(2)];dy=shift(root)
            if dy:
                before=list(p['xy_px']);p['xy_px'][1]+=dy;moved.append(dict(collection=group,asset=p['asset'],before=before,after=list(p['xy_px']),deltaY=dy))
    for collection in ['mob_placements','spawns','quest_markers','npc_markers']:
        for p in d.get(collection,[]):
            if p.get('support_px'):p['support_px']=move(p['support_px'])
            p['feet_px']=move(p['feet_px'])
    for p in d['mob_groups']:p['feet_y_px']+=shift([sum(p['walk_region_px'])/2,p['feet_y_px']])
    for key,p in s['camera_actor_feet'].items():s['camera_actor_feet'][key]=move(p)
    for p in s['zone_reviews'].values():p['actor_feet_px']=move(p['actor_feet_px'])
    # Same waypoints and identities; the source endpoints are outside the 0.65u body margin.
    d['routes']=copy.deepcopy(old['routes']);d['routes']['lower_pass'][0]=[96,3456];d['routes']['lower_pass'][-1]=[17184,2880]
    for name,points in d['routes'].items():
        for p in points:p[1]+=shift(p)
    # Explicit points at both ends of each actual surface. Plateau centers alone
    # are not enough to request a jump before the opposite edge on the return.
    if modified:
        def ends(profile):
            result=[]
            for q in profile:
                a,b=q['x_span_px'];margin=48 if b-a>=96 else (b-a)//2
                result.extend([[a+margin,q['y_px']],[b-margin,q['y_px']]] if b-a>96 else [[(a+b)//2,q['y_px']]])
            return result
        base=[q for q in d['surfaces'] if q['kind']=='solid_top'];d['routes']['lower_pass']=ends(base);d['routes']['lower_pass'][0]=[96,3456];d['routes']['lower_pass'][-1]=[17184,2880]
        for reg in d['overlap_regions']:
            name='upper_loop_'+reg['id'][-1];d['routes'][name]=[list(d['routes'][name][0])]+ends(reg['upper_profile'])+[list(d['routes'][name][-1])]
        reg=d['overlap_regions'][2];d['routes']['overlook_spur']=[list(d['routes']['overlook_spur'][0])]+ends(reg['summit_spur']['profile'])
    d['route_links']=[]
    for original in old['route_links']:
        q=copy.deepcopy(original);name=q['id'].split('.')[0] if '.' in q['id'] else 'controlled_return'
        q['route']=name;q['a_px']=move(q['a_px']);q['b_px']=move(q['b_px'])
        d['route_links'].append(q)
        if q.get('bidirectional'):
            back=copy.deepcopy(q);back['id']+='__reverse';back['route']=name+'_return';back['a_px'],back['b_px']=back['b_px'],back['a_px'];back['action']=q.get('reverse_action','unspecified');d['route_links'].append(back)
    for name,points in list(d['routes'].items()):d['routes'][name+'_return']=list(reversed(copy.deepcopy(points)))
    if modified:
        original_points=copy.deepcopy(d['routes']['lower_pass'])
        def compile_lower(points):
            result=[list(points[0])];prior=points[0][1]
            for x,base_y in points[1:]:
                # Upward motion uses the measured short-jump apex; walking/falling
                # cannot catch a floor above the current feet. Include the body's
                # native footprint at ledge contacts, not only its centre X.
                limit=prior-179.3548 if base_y<prior else prior
                options=[q['y_px'] for q in d['surfaces'] if q['x_span_px'][0]<x+31.2 and q['x_span_px'][1]>x-31.2 and limit<=q['y_px']<=base_y]
                if not options:raise ValueError(('No short-jump supported lower route',x,prior,base_y))
                prior=min(options);result.append([x,prior])
            return result
        d['routes']['lower_pass']=compile_lower(original_points)
        d['routes']['lower_pass_return']=compile_lower(list(reversed(original_points)))
    if modified:d['id']='map05-height-v1';d['status']='REVIEW_PENDING';s['id']='map05-height-v1';s['status']='REVIEW_PENDING'
    return dict(source,layout=d,scene=s,layers=None),moved
