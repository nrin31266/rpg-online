"""Isolated Ancient Height V1; approved Final Polish03 and shared helpers stay immutable."""
import copy,json,sys
from pathlib import Path
from PIL import Image,ImageDraw
import export_map07 as base
import terrain_height_audit as audit
ROOT=base.ROOT
PREVIEW=ROOT/'art-source/map-integration/previews/map07-height-v1'
OUT=PREVIEW/'exports'
PROFILES={
 'OV_A_upper':[(4032,4320,2736),(4320,4608,2592),(4608,4896,2448),(4896,5184,2304),(5184,8064,2160),(8064,8352,2304),(8352,8640,2448),(8640,8928,2592),(8928,9072,2736)],
 'OV_B_upper':[(9648,9936,2736),(9936,10224,2592),(10224,10512,2448),(10512,12240,2304),(12240,12528,2376),(12528,12960,2520)]}
write=base.write

def surface(d,layer,x):return next(p for p in d['surfaces'] if p['id'].startswith(layer+'.') and p['x_span_px'][0]<=x<p['x_span_px'][1])
def feet(d,layer,x):return [x,surface(d,layer,x)['y_px']]
def ends(ss):
    result=[]
    for p in ss:
        a,b=p['x_span_px'];y=p['y_px']
        if result and result[-1][1]==y:result[-1]=[b-48,y]
        else:result.extend([[a+48,y],[b-48,y]])
    return result

def prepare(r,original):
    data=dict(original,layout=copy.deepcopy(original['layout']),scene=copy.deepcopy(original['scene']),assets=dict(original['assets']))
    d=data['layout'];s=data['scene']
    d['original_artwork_proposal']=dict(quest_contract=copy.deepcopy(d['quest_contract']),boss_lifecycle=d['boss']['lifecycle'])
    d.update(version='map07-height-v1',status='REVIEW_PENDING')
    s.update(sourceVersion=s['version'],version='map07-height-v1',status='REVIEW_PENDING')
    d['quest_contract']=dict(Q11='Current Map06 entry: Lv15 and Q11Completed. Review does not change the gate.',Q12='Current QuestCatalog: Lv17 and Q11Completed; enter area, kill10 arena-218, kill1 arena-141 with IsBoss. No new credit threshold.',binding='PROPOSAL_ONLY; see spatial-proposal.json. Original artwork text retained separately as proposal.')
    d['boss']['lifecycle']='Existing local runtime: death+60s; BossEncounterState empty area10s reset; no online lifecycle acceptance.'
    for exit in d['exits']:exit['gameplay_binding_note']='Scenery/proposal rectangle only. Current return is EdgeExit Lv1 without quest lock; see spatial-proposal.json.'
    d['surfaces']=[p for p in d['surfaces'] if p['id'].startswith('lower_ruins.')]
    for layer,rows in PROFILES.items():
        for i,(a,b,y) in enumerate(rows):d['surfaces'].append(dict(id=f'{layer}.h1s{i}',x_span_px=[a,b],y_px=y,kind='overlap_upper'))
    d['overlap_surfaces']=[dict(id=p['id'],geometry=dict(x_min_px=p['x_span_px'][0],x_max_px=p['x_span_px'][1],y_px=p['y_px']),collision=dict(kind='one_sided_horizontal_edge',allows_upward_passage=True,allow_dropthrough=False)) for p in d['surfaces'] if p['kind']=='overlap_upper']
    for layer in d['visual_layers']:
        layer['tiles']=[dict(xy_px=[x,y],module=None,tile=None,coverage_only=True) for p in d['surfaces'] if p['id'].startswith(layer['id']+'.') for x in range(*p['x_span_px'],72) for y in range(p['y_px'],4032,72)]
    for reg in d['overlap_regions']:
        layer=reg['id']+'_upper';x=reg['sample_x'];reg.update(upper_y_px=surface(d,layer,x)['y_px'],upper_profile=[dict(x_span_px=p['x_span_px'],y_px=p['y_px']) for p in d['surfaces'] if p['id'].startswith(layer+'.')])
    changes=[]
    # Translate the entire bonded assembly: never pull columns away from cornices.
    for i,p in enumerate(s['placements']):
        if p['assembly']=='left_court' and (p['group']=='architecture' or p['asset']=='p03_vine'):p['xy_px'][1]+=288;changes.append(dict(index=i,asset=p['asset'],dy=288,reason='Whole left court follows its 2160px roof'))
    for a in s['assemblies']:
        if a['id']=='left_court':a['root_px'][1]+=288
    # Surface props outside assemblies keep their original nearest support binding.
    for i,p in enumerate(s['placements']):
        if p['group'] not in ['scenery','connections'] or p['asset'] in ['p03_vine','p03_boss_back']:continue
        im=data['assets'][p['asset']];x=min(18143,max(0,p['xy_px'][0]+im.width//2));y=p['xy_px'][1]+im.height
        old=min([q for q in original['layout']['surfaces'] if q['x_span_px'][0]<=x<q['x_span_px'][1]],key=lambda q:abs(q['y_px']-y))
        delta=surface(d,old['id'].split('.')[0],x)['y_px']-old['y_px'];p['xy_px'][1]+=delta
        if delta:changes.append(dict(index=i,asset=p['asset'],dy=delta,reason='Native prop follows original support family'))
    d['mob_placements']=[];d['mob_groups']=[]
    d['boss']['status']='SPATIAL_PROPOSAL_ONLY_ACTUAL_BOSS_141';d['boss']['art']='Existing NSO arena-141 definition is available; no actor integrated by this preview.'
    raw={layer:ends([p for p in d['surfaces'] if p['id'].startswith(layer+'.')]) for layer in ['lower_ruins',*PROFILES]}
    raw['OV_A_upper']=[feet(d,'lower_ruins',3744)]+raw['OV_A_upper']+[feet(d,'lower_ruins',9360)]
    raw['OV_B_upper']=[feet(d,'lower_ruins',9360)]+raw['OV_B_upper']+[feet(d,'lower_ruins',13248)]
    corrections=[]
    def compile_route(points,name):
        result=[points[0]];prior=points[0][1]
        for x,y in points[1:]:
            limit=prior-179.3548 if y<prior else prior
            candidates=[p['y_px'] for p in d['surfaces'] if p['x_span_px'][0]<x+31.2 and p['x_span_px'][1]>x-31.2 and limit<=p['y_px']<=y]
            assert candidates,(name,x,y,prior);prior=min(candidates);result.append([x,prior])
            if prior!=y:corrections.append(dict(route=name,x=x,sourceY=y,landingY=prior))
        return result
    d['routes']={}
    for name,points in raw.items():
        for suffix,ps in [('',points),('_return',list(reversed(points)))]:d['routes'][name+suffix]=compile_route(ps,name+suffix)
    d['route_links']=[dict(id=name+'.'+str(i),route=name,a_px=a,b_px=b,action='Jump' if b[1]<a[1] else 'Fall' if b[1]>a[1] else 'Walk',bidirectional=False) for name,points in d['routes'].items() for i,(a,b) in enumerate(zip(points,points[1:]))]
    for p in s.get('zone_reviews',{}).values():
        x,y=p['actor_feet_px'];old=min([q for q in original['layout']['surfaces'] if q['x_span_px'][0]<=x<q['x_span_px'][1]],key=lambda q:abs(q['y_px']-y));p['actor_feet_px']=feet(d,old['id'].split('.')[0],x)
    data['layers']=r.layers(data)
    draw=base.load_module('map07_preview_draw',base.SOURCE/'draw_modules.py')
    for p in s['placements']:
        if p['group']!='terrain_fields':continue
        name=p['asset'];x=p['xy_px'][0];im=draw.material(data,r,(x,0,min(3072,18144-x),4032));path=PREVIEW/'sprites'/(name+'.png');base.shared.write_if_changed(path,base.shared.png(im));data['assets'][name]=im;s['asset_catalog'][name].update(path=str(path.relative_to(ROOT)),sha256=base.shared.sha(path.read_bytes()))
    write(PREVIEW/'placement-changes.json',changes);write(PREVIEW/'compiled-route-audit.json',corrections);write(PREVIEW/'layout.json',d);write(PREVIEW/'scene.json',s)
    return data

def metrics(d):
    result={}
    for layer in ['lower_ruins',*PROFILES]:
        ss=[p for p in d['surfaces'] if p['id'].startswith(layer+'.')];dy=[a['y_px']-b['y_px'] for a,b in zip(ss,ss[1:])]
        result[layer]=dict(variationU=sum(abs(x) for x in dy)/96,forwardRises=sum(x>0 for x in dy),returnRises=sum(x<0 for x in dy),maxRisePx=max(abs(x) for x in dy),flatRunsU=[(p['x_span_px'][1]-p['x_span_px'][0])/96 for p in ss])
    return result

def export():
    locks=base.guard();r=base.renderer();original=r.load();data=prepare(r,original)
    report=audit.audit(data['layout'],base.ROLES,{'player':dict(heightPx=129.6,widthPx=62.4,headroomPx=0),'guardMaxPose':dict(heightPx=288,widthPx=581.6,headroomPx=18),'bossMaxPose':dict(heightPx=289.8,widthPx=456.55,headroomPx=18)})
    audit.save(report,OUT/'height-audit.json',(PREVIEW/'layout.json').relative_to(ROOT))
    for p in [Path(__file__),Path(base.__file__),Path(base.shared.__file__),Path(audit.__file__),PREVIEW/'layout.json',PREVIEW/'scene.json',OUT/'height-audit.json']+sorted((PREVIEW/'sprites').glob('*.png')):locks[str(p.relative_to(ROOT))]=base.shared.sha(p.read_bytes())
    base.geometry(data,locks,OUT,PREVIEW/'layout.json',merge_solids=True)
    doc=base.artwork(r,data,locks,OUT,'map07-height-v1',evidence=PREVIEW/'review')
    draw=base.load_module('map07_preview_render_draw',base.SOURCE/'draw_modules.py');previous=sys.modules.get('draw_modules');sys.modules['draw_modules']=draw
    try:environment=r.render(data)
    finally:
        if previous is None:sys.modules.pop('draw_modules',None)
        else:sys.modules['draw_modules']=previous
    for name,im in [('environment',environment),('height-audit',audit.overlay(environment,report))]:base.shared.write_if_changed(PREVIEW/'review'/(name+'.png'),base.shared.png(im))
    overlay=environment.copy();dr=ImageDraw.Draw(overlay)
    for p in data['layout']['solid_regions']:
        x,y,w,h=p['rect_px'];dr.rectangle((x,y,x+w-1,y+h-1),outline='#eda36e',width=4)
    for p in data['layout']['overlap_surfaces']:
        g=p['geometry'];dr.line((g['x_min_px'],g['y_px'],g['x_max_px']-1,g['y_px']),fill='#68d9c0',width=6)
    base.shared.write_if_changed(PREVIEW/'review/collider-overlay.png',base.shared.png(overlay))
    with Image.open(base.PACKAGE/'review/panorama.png') as im:approved=im.convert('RGBA')
    board=Image.new('RGB',(2016,1000),'#202d32');dr=ImageDraw.Draw(board)
    for i,(name,im) in enumerate([('APPROVED-V1 / FINAL POLISH03 / immutable',approved),('HEIGHT-V1 / REVIEW_PENDING / same native Ancient modules',environment)]):
        dr.text((16,i*500+10),name,fill='white');board.paste(im.resize((2016,448),Image.Resampling.NEAREST),(0,i*500+40))
    base.shared.write_if_changed(PREVIEW/'review/before-after.png',base.shared.png(board))
    stats={'approved-v1':metrics(original['layout']),'height-v1':metrics(data['layout'])};write(PREVIEW/'design-audit.json',stats)
    print(json.dumps(dict(placements=len(doc['commands']),assets=len(doc['assets']),metrics=stats,pythonParityPixels=0)))
if __name__=='__main__':export()
