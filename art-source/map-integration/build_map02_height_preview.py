"""Map02 Height V1, isolated from approved packages and existing review exports."""
import argparse,copy,json,hashlib
from pathlib import Path
from PIL import Image,ImageDraw
import export_map02 as academy
import terrain_height_audit as audit
ex=academy.shared
PREVIEW=Path(__file__).resolve().parent/'previews/map02-height-v1'
EXPORT=PREVIEW/'exports'

def write(path,obj):ex.write_if_changed(path,(json.dumps(obj,ensure_ascii=False,indent=2)+'\n').encode())
def read(path):return json.loads(path.read_text())

def prepare():
    academy.guard();r=academy.renderer();data=r.load();
    if read(academy.PACKAGE/'approval.json')['version']=='thanh-truc-vien-approved-v2':
        data['layout']=read(academy.SOURCE/'approvals/layout-v1.json');data['scene']=read(academy.SOURCE/'approvals/scene-v1.json')
    old=copy.deepcopy(data['layout']);scene=copy.deepcopy(data['scene']);layout=copy.deepcopy(old)
    proposal=read(PREVIEW/'proposal.json');delta=proposal['surface_delta_y_px'];surfaces=old['surfaces'];byid={s['id']:s for s in surfaces}
    def at(x,y=None,ground=False):
        candidates=[s for s in surfaces if s['x_span_px'][0]<=x<s['x_span_px'][1] and (not ground or s['kind']=='solid')]
        return min(candidates,key=lambda s:abs(s['y_px']-y)) if y is not None else candidates[0]
    def dy(point):return delta.get(at(*point)['id'],0)
    def move(point):point[1]+=dy(point)
    def floor(x,layer):
        if x<0 or x>=6912:return 2016
        if layer=='ground' or layer.endswith('_lower'):return at(x,ground=True)['y_px']+delta.get(at(x,ground=True)['id'],0)
        region=next(q for q in old['overlap_regions'] if layer==q['id']+'_upper')
        upper=next((s for s in surfaces if s['kind']=='overlap_surface' and s['x_span_px'][0]<=x<s['x_span_px'][1]),None)
        if upper and region['columns'][0]*72<=x<region['columns'][1]*72:return upper['y_px']+delta.get(upper['id'],0)
        return floor(x,'ground')
    for layer in layout['visual_layers']:
        columns={}
        for tile in layer['tiles']:columns.setdefault(tile['xy_px'][0],[]).append(tile)
        rows=[]
        for x,col in columns.items():
            col=sorted(col,key=lambda t:t['xy_px'][1]);top=floor(x,layer['id']);change=top-col[0]['xy_px'][1]
            # Retile only changed columns/junctions; fixed bottom, no sprite scaling.
            adjacent_changed=any(delta.get(at(n,ground=layer['id']=='ground')['id'],0) for n in [max(0,x-72),min(6911,x+72)]) if layer['id']=='ground' else True
            if change==0 and not adjacent_changed and layer['id']=='ground':rows.extend(col);continue
            original={p['xy_px'][1]:p for p in col};left=floor(x-72,layer['id']);right=floor(x+72,layer['id'])
            for y in range(top,2016,72):
                source=original.get(y-change,col[-2])
                if y<1944 and source['tile'].startswith('earth_bottom_'):source=col[-2]
                p=copy.deepcopy(source);p['xy_px']=[x,y]
                side='left' if left>y else 'right' if right>y else 'middle'
                if y==1944:p=copy.deepcopy(col[-1]);p['xy_px']=[x,y]
                elif y==top:
                    p=copy.deepcopy(col[0]);p['xy_px']=[x,y]
                    if not layer['id'].endswith('_lower'):
                        p['module']=None;p['tile']='earth_top_'+side
                        if side=='middle' and col[0]['tile'].startswith('earth_top_middle'):p['tile']=col[0]['tile']
                elif side!='middle':p['tile']='earth_middle_'+side;p['module']=None
                elif p['tile'] in ['earth_middle_left','earth_middle_right']:
                    p['tile']='earth_middle_middle';p['module']='lower_body_'+str((x//72+y//72)%3)
                rows.append(p)
        layer['tiles']=rows
    for s in layout['surfaces']:s['y_px']+=delta.get(s['id'],0)
    for p in layout['solid_regions']:
        change=delta.get(p['id'],0);p['rect_px'][1]+=change;p['rect_px'][3]-=change
    for p in layout['overlap_surfaces']:p['geometry']['y_px']+=delta.get(p['id'],0)
    for region in layout['overlap_regions']:
        for profile in ['upper_profile','lower_profile']:
            for p in region[profile]:p['y_px']+=delta.get(at(p['x_span_px'][0],p['y_px'])['id'],0)
        region['lower_y_px']+=delta.get(at(region['sample_x'],region['lower_y_px'])['id'],0)
    for key in ['npc_markers','dummy_placements','quest_markers','spawns']:
        for p in layout[key]:
            move(p['feet_px'])
            p['feet_px'][0]+=proposal.get('marker_delta_x_px',{}).get(p['id'],0)
    for points in layout['routes'].values():
        for p in points:move(p)
    for link in layout['route_links']:
        move(link['a_px']);move(link['b_px']);a,b=link['a_px'],link['b_px'];link['action']='walk' if a[1]==b[1] else 'jump' if b[1]<a[1] else 'fall';link['verification']='PREVIEW_REQUIRES_UNITY'
    # Explicit optional shortcut and training access routes for actual motor checks.
    layout['routes']['east_shortcut']=[[5724,1440],[5940,1296],[6084,1224]]
    layout['routes']['dummy_access']=[[4104,1440],[3852,1440],[3312,1440],[2772,1440],[2412,1512],[2340,1368],[2124,1368],[2340,1368],[2556,1440],[4104,1440],[4536,1440],[4104,1440]]
    for name in ['east_shortcut','dummy_access']:
        for i,(a,b) in enumerate(zip(layout['routes'][name],layout['routes'][name][1:])):
            layout['route_links'].append(dict(id=name+'_'+str(i),route=name,a_px=a,b_px=b,action='walk' if a[1]==b[1] else 'jump' if b[1]<a[1] else 'fall',verification='PREVIEW_REQUIRES_UNITY'))
    wood=proposal['optional_wood_delta_y_px']
    for p in layout['wood_tiles']:p['xy_px'][1]+=wood
    for p in layout['one_way_structures']:p['rect_px'][1]+=wood
    for p in layout['exits']:
        x,y,w,h=p['trigger_rect_px'];p['trigger_rect_px'][1]+=dy([x+w/2,y+h])
    layout['base_profile_cells']=[floor(x*72,'ground')//72 for x in range(96)]
    # Zone rectangles are review labels, not colliders. Preserve their lower bounds.
    for p in layout['zones']:
        change={'entrance':72,'class_hall':144,'movement':72,'q2':144}.get(p['id'],0);p['bounds_px'][1]+=change;p['bounds_px'][3]-=change
    placement_changes=[]
    for p in scene['placements']:
        original=list(p['root_px'])
        if p['layer']=='far_background' or p['id'].startswith('far_stand_'):continue
        if p['id'].startswith('wood_post_'):p['root_px'][1]+=wood
        elif p['id'] in ['sword_sign','bow_sign']:p['root_px'][1]+=delta['HV_HALL_OVERLAP_TOP_2']
        else:move(p['root_px'])
        if p['root_px']!=original:placement_changes.append(dict(id=p['id'],before=original,after=list(p['root_px'])))
    for p in scene['scenery']:move(p['feet_px'])
    for p in scene.get('ground_details',[]):move(p['xy_px'])
    # Wide body deposits remain in place and are clipped by the regenerated soil mask.
    layout['id']=proposal['id'];layout['status']='REVIEW_PENDING';layout['runtime']='HEIGHT_PREVIEW_ONLY'
    scene['id']=proposal['id'];scene['status']='REVIEW_PENDING';scene['layout_path']=str((PREVIEW/'layout.json').relative_to(ex.ROOT));scene['art_revision']=proposal['id']
    data=dict(data,layout=layout,scene=scene)
    return data,old,proposal,placement_changes


def validate(data):
    l=data['layout'];r=academy.renderer();raw=r.layers(data);tops=l['surfaces'];actor=data['actor'];anchor=data['anchor']
    for p in l['npc_markers']+l['dummy_placements']+l['spawns']+l['quest_markers']:
        x,y=p['feet_px'];assert any(s['x_span_px'][0]<=x<s['x_span_px'][1] and s['y_px']==y for s in tops),('unsupported',p['id'])
    for region in l['overlap_regions']:
        upper=raw[region['id']+'_upper']
        for s in region['upper_profile']:
            a,b=s['x_span_px'];assert upper.getchannel('A').crop((a+12,s['y_px']+12,b-12,region['lower_y_px'])).getextrema()==(255,255),'upper soil hole'
        x=region['sample_x'];y=region['lower_y_px']
        assert upper.getchannel('A').crop((x-24,y-130,x+24,y)).getextrema()==(255,255),'lower actor must overlap closed upper soil'
    # Complete unchanged assemblies are translated, never cropped/resized.
    before=read(academy.PACKAGE/'scene.json');assert l['dimensions']['native_px']==[6912,2016]
    assert data['scene']['assemblies']==before['assemblies'] and data['scene']['asset_catalog']==before['asset_catalog']
    assert [p for p in data['scene']['placements'] if p['layer']=='far_background' or p['id'].startswith('far_stand_')]==[p for p in before['placements'] if p['layer']=='far_background' or p['id'].startswith('far_stand_')]
    for p in data['scene']['placements']:
        if 'assembly' not in p:continue
        assembly=data['scene']['assemblies'][p['assembly']];x,y=p['root_px'];left=x-assembly['anchor_px'][0]
        for px in range(left,left+assembly['size_px'][0],12):assert any(s['x_span_px'][0]<=px<s['x_span_px'][1] and s['y_px']==y for s in tops),('foundation',p['id'],px)


def marker_view(data,image):
    r=academy.renderer();image=audit.overlay(image,audit.audit(data['layout'],read(PREVIEW/'proposal.json')['route_roles']));draw=ImageDraw.Draw(image)
    for key,color in [('npc_markers','#86ddbc'),('dummy_placements','#e5bb78'),('spawns','#80cbe2')]:
        for p in data['layout'][key]:
            x,y=p['feet_px'];draw.line((x,y-140,x,y),fill=color,width=4);r.text(image,(x-60,y-180),p['id'],18,color)
    for p in data['layout']['exits']:
        x,y,w,h=p['trigger_rect_px'];draw.rectangle((x,y,x+w-1,y+h-1),outline='#ef967b',width=4)
    r.text(image,(24,24),'MAP02 HEIGHT V1 / REVIEW_PENDING / markers only; no production actors')
    return image


def build(verify=False):
    if read(academy.PACKAGE/'approval.json')['version']=='thanh-truc-vien-approved-v2':
        academy.guard();assert (academy.PACKAGE/'review/panorama.png').read_bytes()==(PREVIEW/'review/proposed-panorama.png').read_bytes();print('PROMOTED: approved-v2 is byte-identical to accepted Height V1');return
    data,old,proposal,placements=prepare();validate(data);r=academy.renderer()
    if verify:
        for line in (PREVIEW/'SHA256SUMS').read_text().splitlines():
            digest,path=line.split('  ',1);assert ex.sha((ex.ROOT/path).read_bytes())==digest,path
        assert ex.reconstruct(read(EXPORT/'reference.json')).tobytes()==r.render(data).tobytes()
        clean=copy.deepcopy(data['layout']);clean['dummy_placements']=[]
        assert ex.reconstruct(read(EXPORT/'assembly.json')).tobytes()==r.render(dict(data,layout=clean)).tobytes()
        assert read(PREVIEW/'layout.json')==data['layout'] and read(PREVIEW/'scene.json')==data['scene']
        print('PASS: preview checksum, approved locks, layout/scene, reference and environment reconstruction');return
    PREVIEW.mkdir(parents=True,exist_ok=True);(PREVIEW/'review').mkdir(exist_ok=True)
    write(PREVIEW/'layout.json',data['layout']);write(PREVIEW/'scene.json',data['scene']);write(PREVIEW/'placement-changes.json',placements)
    reports=[]
    for name,layout,path in [('before',old,academy.PACKAGE/'layout.json'),('after',data['layout'],PREVIEW/'layout.json')]:
        report=audit.audit(layout,proposal['route_roles'],proposal['actor_profiles']);audit.save(report,PREVIEW/('audit-'+name+'.json'),path);reports.append(report)
    assert all(m['support'] and m['clearancePass'] for m in reports[1]['markers']),[m for m in reports[1]['markers'] if not m['clearancePass']]
    locks={str(p.relative_to(ex.ROOT)):ex.sha(p.read_bytes()) for p in [Path(__file__).resolve(),Path(audit.__file__).resolve(),Path(academy.__file__).resolve(),Path(ex.__file__).resolve(),PREVIEW/'proposal.json',PREVIEW/'layout.json',PREVIEW/'scene.json',PREVIEW/'audit-after.json']}
    ref,after=academy.artwork(True,data=data,output=EXPORT,extra_locks=locks,version=proposal['id'])
    env,environment=academy.artwork(False,data=data,output=EXPORT,extra_locks=locks,version=proposal['id'])
    physics=academy.geometry(layout=data['layout'],output=EXPORT,extra_locks=locks,layout_path=PREVIEW/'layout.json')
    wood=data['layout']['one_way_structures'][0]['rect_px'];wx=wood[0]+wood[2]//2;lower=next(p['y_px'] for p in data['layout']['surfaces'] if p['kind']=='overlap_surface' and p['x_span_px'][0]<=wx<p['x_span_px'][1])
    physics['samples']+= [dict(id='optional_wood_upper',feet=[wx,wood[1]]),dict(id='optional_wood_lower',feet=[wx,lower])]
    write(EXPORT/'physics.json',physics);academy.spatial(layout=data['layout'],output=EXPORT)
    before=r.render(r.load());reviews={'current-panorama':before,'proposed-panorama':after,'environment-panorama':environment,'terrain-only':r.render(data,terrain_only=True),'markers':marker_view(data,after),'height-audit':audit.overlay(after,reports[1])}
    changes=[]
    for a,b in zip(old['surfaces'],data['layout']['surfaces']):
        changes.append(dict(id=a['id'],xSpanPx=a['x_span_px'],oldY=a['y_px'],newY=b['y_px'],deltaY=b['y_px']-a['y_px'],oldHeightU=(2016-a['y_px'])/96,newHeightU=(2016-b['y_px'])/96))
    write(PREVIEW/'height-table.json',changes)
    marked=after.copy();d=ImageDraw.Draw(marked)
    for p in changes:
        if p['deltaY']:
            a,b=p['xSpanPx'];d.rectangle((a,min(p['oldY'],p['newY'])-30,b-1,max(p['oldY'],p['newY'])+60),outline='#f1b76c',width=5)
    reviews['adjusted-areas']=marked
    board=Image.new('RGBA',(6912,4128),'#263239')
    for i,(title,im) in enumerate([('CURRENT APPROVED',before),('MAP02 HEIGHT V1 / REVIEW_PENDING',after)]):board.alpha_composite(im,(0,48+i*2064));r.text(board,(24,10+i*2064),title)
    reviews['before-after']=board
    # The central training yard and all its approved art placements stay exact.
    assert before.crop((2520,0,4176,2016)).tobytes()==after.crop((2520,0,4176,2016)).tobytes(),'central yard changed'
    for name,im in reviews.items():ex.write_if_changed(PREVIEW/'review'/(name+'.png'),ex.png(im))
    write(PREVIEW/'build-report.json',dict(status='REVIEW_PENDING',referenceParityPixels=0,environmentParityPixels=0,changedSurfaces=sum(bool(p['deltaY']) for p in changes),translatedPlacements=len(placements),centralYard='core x2520..4176 byte-identical RGBA; 72px west border receives translated adjacent soil decal',solids=len(physics['solids']),oneWays=len(physics['oneWays']),npcs=2,dummies=5,productionBindings=0))
    files=[p for p in PREVIEW.rglob('*') if p.is_file() and p.name not in ['SHA256SUMS','build-report.json'] and '__pycache__' not in str(p)]+[Path(__file__).resolve(),Path(audit.__file__).resolve()]
    ex.write_if_changed(PREVIEW/'SHA256SUMS',(''.join(ex.sha(p.read_bytes())+'  '+str(p.relative_to(ex.ROOT))+'\n' for p in sorted(files))).encode())
    print(json.dumps(read(PREVIEW/'build-report.json')))


if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--verify',action='store_true');build(p.parse_args().verify)
