"""Independent Map06 Height V1. Approved renderer/modules are read-only inputs."""
import copy,json,sys
from pathlib import Path
from PIL import Image,ImageDraw
import export_map06 as base
import terrain_height_audit as audit
ROOT=base.ROOT;PREVIEW=ROOT/'art-source/map-integration/previews/map06-height-v1';OUT=PREVIEW/'exports'
HEIGHTS={
 'lower_canyon':[2952,2952,2952,2952,3024,3024,3024,3024,2952,2952,2952,2952,3024,3096,3168,3168,3168,3168,3168,3096,3024,2952,2952,2808,2664,2664,2664],
 'OV_A_upper':[2952,2880,2808]+[2736]*10+[2808,2880,2952,2952],
 'OV_B_upper':[2952,2880,2808,2736,2664,2592,2520,2520,2592,2664,2736,2808,2880,2952,2952,2952,2952,2952],
 'OV_C_upper':[2952,2880,2808,2736]+[2664]*9}
def write(p,v):base.write(p,v)
def surface(d,layer,x):return next(p for p in d['surfaces'] if p['id'].startswith(layer+'.') and p['x_span_px'][0]<=x<p['x_span_px'][1])
def feet(d,layer,x):return [x,surface(d,layer,x)['y_px']]
def ends(ss):
    result=[]
    for s in ss:
        a,b=s['x_span_px'];y=s['y_px']
        if result and result[-1][1]==y:result[-1]=[b-48,y]
        else:result.extend([[a+48,y],[b-48,y]])
    return result
def prepare(r,original):
    data=dict(original,layout=copy.deepcopy(original['layout']),scene=copy.deepcopy(original['scene']),full_material=copy.deepcopy(original['full_material']),assets=dict(original['assets']),full_assets=dict(original['full_assets']),effective_asset_catalog=copy.deepcopy(original['effective_asset_catalog']))
    d=data['layout'];s=data['scene'];old=original['layout'];changes=[]
    for layer,ys in HEIGHTS.items():
        ss=[p for p in d['surfaces'] if p['id'].startswith(layer+'.')];assert len(ss)==len(ys)
        for p,y in zip(ss,ys):changes.append(dict(id=p['id'],oldY=p['y_px'],newY=y));p['y_px']=y
    for p in d['solid_regions']:
        q=next(q for q in d['surfaces'] if q['id']==p['id']);a,b=q['x_span_px'];y=q['y_px'];p['rect_px']=[a,y,b-a,3744-y]
    for p in d['overlap_surfaces']:
        q=next(q for q in d['surfaces'] if q['id']==p['id']);p['geometry']['y_px']=q['y_px']
    for layer in d['visual_layers']:
        ss=[p for p in d['surfaces'] if p['id'].startswith(layer['id']+'.')];tiles=[]
        for p in ss:
            for x in range(*p['x_span_px'],72):
                for y in range(p['y_px'],3744,72):tiles.append(dict(tile=None,module='mask_only_approved_field',xy_px=[x,y]))
        layer['tiles']=tiles
    for reg in d['overlap_regions']:
        layer=reg['id']+'_upper';x=14760 if reg['id']=='OV_C' else reg['sample_x'];reg.update(sample_x=x,upper_y_px=surface(d,layer,x)['y_px'],lower_y_px=surface(d,'lower_canyon',x)['y_px'],upper_profile=[{k:q[k] for k in ['x_span_px','y_px']} for q in d['surfaces'] if q['id'].startswith(layer+'.')])
    # Retain each bitmap at native dimensions; translate only to its bound surface.
    def reanchor(p,x,y):
        candidates=[q for q in old['surfaces'] if q['x_span_px'][0]<=x<q['x_span_px'][1]]
        q=min(candidates,key=lambda q:abs(q['y_px']-y));new=surface(d,q['id'].split('.')[0],x)['y_px'];delta=new-q['y_px'];p['xy_px'][1]+=delta
        if 'feet_px' in p:p['feet_px'][1]+=delta
        return delta
    placement_changes=[]
    for i,p in enumerate(s['placements']):
        name=r.effective_name(data,p,i)
        if p['group']=='surface_props' or 'gate_backwall' in name:
            im=data['assets'][name];x=min(18431,max(0,p['xy_px'][0]+im.width//2));y=p['xy_px'][1]+im.height
            delta=reanchor(p,x,y);placement_changes.append(dict(index=i,asset=name,dy=delta))
    for p in data['full_material']['extra_decor']:reanchor(p,*p['feet_px'])
    d['spawns']=[dict(id='SafeAnchor',feet_px=feet(d,'lower_canyon',576),facing='right'),dict(id='EastArrivalCandidate',feet_px=feet(d,'lower_canyon',17856),facing='left')]
    for p in d['quest_markers']:
        x,y=p['feet_px'];q=min([q for q in old['surfaces'] if q['x_span_px'][0]<=x<q['x_span_px'][1]],key=lambda q:abs(q['y_px']-y));p['feet_px']=feet(d,q['id'].split('.')[0],x)
    d['mob_placements']=[];d['mob_groups']=[]
    for p in d['exits']:
        p['trigger_rect_px'][1]=(2952 if p['id']=='WestToBachVan' else 2664)-192
    for name,p in s.get('camera_actor_feet',{}).items():s['camera_actor_feet'][name]=feet(d,'lower_canyon',p[0])
    for p in s.get('zone_reviews',{}).values():p['actor_feet_px']=feet(d,'lower_canyon',p['actor_feet_px'][0])
    raw={layer:ends([p for p in d['surfaces'] if p['id'].startswith(layer+'.')]) for layer in HEIGHTS}
    # Starts include the real branch approach; no intermediate warp is a route.
    raw['OV_A_upper']=[feet(d,'lower_canyon',1632)]+raw['OV_A_upper']+[feet(d,'lower_canyon',7872)]
    raw['OV_B_upper']=[feet(d,'lower_canyon',7392)]+raw['OV_B_upper']+[feet(d,'lower_canyon',14064)]
    raw['OV_C_upper']=[feet(d,'lower_canyon',13440)]+raw['OV_C_upper']
    compiled_changes=[]
    def compile_route(points,name):
        result=[points[0]];prior=points[0][1]
        for x,y in points[1:]:
            limit=prior-179.3548 if y<prior else prior
            candidates=[p['y_px'] for p in d['surfaces'] if p['x_span_px'][0]<x+31.2 and p['x_span_px'][1]>x-31.2 and limit<=p['y_px']<=y]
            assert candidates,(name,x,y,prior);prior=min(candidates);result.append([x,prior])
            if prior!=y:compiled_changes.append(dict(route=name,x=x,sourceY=y,landingY=prior))
        return result
    d['routes']={}
    for name,points in raw.items():
        for suffix,ps in [('',points),('_return',list(reversed(points)))]:d['routes'][name+suffix]=compile_route(ps,name+suffix)
    d['route_links']=[]
    for name,points in d['routes'].items():
        for i,(a,b) in enumerate(zip(points,points[1:])):d['route_links'].append(dict(id=name+'.'+str(i),route=name,a_px=a,b_px=b,action='Jump' if b[1]<a[1] else 'Fall' if b[1]>a[1] else 'Walk',bidirectional=False))
    write(PREVIEW/'height-table.json',changes);write(PREVIEW/'placement-changes.json',placement_changes);write(PREVIEW/'compiled-route-audit.json',compiled_changes)
    data['layers']=r.layers(data)
    draw=base.load_module('map06_height_draw',base.SOURCE/'draw_modules.py')
    for p in data['full_material']['fields']:
        name=p['asset'];im=draw.field(data,r,(*p['xy_px'],3072,3744));path=PREVIEW/'sprites'/(name+'.png');base.shared.write_if_changed(path,base.shared.png(im));data['full_assets'][name]=im;data['assets'][name]=im
        data['effective_asset_catalog'][name].update(path=str(path.relative_to(ROOT)),sha256=base.shared.sha(path.read_bytes()))
    write(PREVIEW/'layout.json',d);write(PREVIEW/'scene.json',s)
    return data
def metrics(d):
    ss=[p for p in d['surfaces'] if p['id'].startswith('lower_canyon.')];ys=[p['y_px'] for p in ss];flats=[]
    for p in ss:
        width=p['x_span_px'][1]-p['x_span_px'][0]
        if flats and flats[-1]['y']==p['y_px']:flats[-1]['widthPx']+=width
        else:flats.append(dict(y=p['y_px'],widthPx=width))
    dy=[a-b for a,b in zip(ys,ys[1:])]
    return dict(mainVariationU=sum(abs(x) for x in dy)/96,mainForwardRises=sum(x>0 for x in dy),mainReturnRises=sum(x<0 for x in dy),maxMainRisePx=max(abs(x) for x in dy),mainFlatRuns=flats,platformsAtLeast12u=sum(p['widthPx']>=1152 for p in flats),note='Geometry counts only. Real jump requests require continuous Unity traversal.')
def export():
    locks=base.guard();r=base.renderer();original=r.load();data=prepare(r,original)
    report=audit.audit(data['layout'],base.ROLES,{'player':dict(heightPx=129.6,widthPx=62.4,headroomPx=0),'mob':dict(heightPx=186,widthPx=207,headroomPx=18),'bandit':dict(heightPx=186,widthPx=207,headroomPx=18),'strongman':dict(heightPx=147,widthPx=156,headroomPx=18)})
    audit.save(report,OUT/'height-audit.json',(PREVIEW/'layout.json').relative_to(ROOT))
    for p in [Path(__file__),Path(base.__file__),Path(base.shared.__file__),Path(audit.__file__),PREVIEW/'layout.json',PREVIEW/'scene.json',OUT/'height-audit.json']+list((PREVIEW/'sprites').glob('*.png')):locks[str(p.relative_to(ROOT))]=base.shared.sha(p.read_bytes())
    base.geometry(data,locks,OUT,PREVIEW/'layout.json',merge_solids=True);doc=base.artwork(r,data,locks,OUT,'map06-height-v1',evidence=PREVIEW/'review')
    draw=base.load_module('map06_height_render_draw',base.SOURCE/'draw_modules.py');previous=sys.modules.get('draw_modules');sys.modules['draw_modules']=draw
    try:environment=r.render(data);terrain=r.render(data,terrain_only=True)
    finally:
        if previous is None:sys.modules.pop('draw_modules',None)
        else:sys.modules['draw_modules']=previous
    for name,im in [('environment',environment),('terrain-only',terrain),('height-audit',audit.overlay(environment,report))]:base.shared.write_if_changed(PREVIEW/'review'/(name+'.png'),base.shared.png(im))
    overlay=environment.copy();dr=ImageDraw.Draw(overlay)
    for p in data['layout']['solid_regions']:
        x,y,w,h=p['rect_px'];dr.rectangle((x,y,x+w-1,y+h-1),outline='#eda36e',width=4)
    for p in data['layout']['overlap_surfaces']:
        g=p['geometry'];dr.line((g['x_min_px'],g['y_px'],g['x_max_px']-1,g['y_px']),fill='#68d9c0',width=5)
    base.shared.write_if_changed(PREVIEW/'review/collider-overlay.png',base.shared.png(overlay))
    with Image.open(base.PACKAGE/'review/panorama.png') as im:approved=im.convert('RGBA')
    board=Image.new('RGB',(1920,880),'#20282d');dr=ImageDraw.Draw(board)
    for i,(name,im) in enumerate([('APPROVED-V1 (immutable)',approved),('HEIGHT-V1 (REVIEW_PENDING)',environment)]):
        dr.text((16,i*440+10),name,fill='white');board.paste(im.resize((1920,390),Image.Resampling.NEAREST),(0,i*440+40))
    base.shared.write_if_changed(PREVIEW/'review/before-after.png',base.shared.png(board))
    stats={'approved-v1':metrics(original['layout']),'height-v1':metrics(data['layout'])};write(PREVIEW/'design-audit.json',stats)
    print(json.dumps(dict(placements=len(doc['commands']),assets=len(doc['assets']),metrics=stats,pythonParityPixels=0)))
if __name__=='__main__':export()
