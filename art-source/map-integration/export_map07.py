"""Read-only approved Map07 compositor -> shared Unity artwork/physics review."""
import argparse, copy, importlib.util, json, sys
from pathlib import Path
from PIL import Image
import export_map as shared
import terrain_height_audit as audit

ROOT=shared.ROOT; PACKAGE=ROOT/'art/maps/co-an-cam-dia'; SOURCE=ROOT/'art-source/maps/co-an-cam-dia'
OUTPUT=Path(__file__).resolve().parent/'exports/co-an-cam-dia'
ROLES={'lower_ruins':'required_main_route','OV_A_upper':'optional_west_combat_branch','OV_B_upper':'optional_right_gallery','junctions':'branch_entry_and_return'}
ROLES.update({k+'_return':v for k,v in list(ROLES.items())})
def read(path): return json.loads(Path(path).read_text())
def write(path,data): shared.write_if_changed(path,(json.dumps(data,ensure_ascii=False,separators=(',',':'))+'\n').encode())
def guard():
    locks={}
    for line in (PACKAGE/'SHA256SUMS').read_text().splitlines():
        digest,path=line.split('  ',1);assert shared.sha((ROOT/path).read_bytes())==digest,path;locks[path]=digest
    return locks
def load_module(name,path):
    spec=importlib.util.spec_from_file_location(name,path);module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module);return module
def renderer(): return load_module('map07_integration_renderer',SOURCE/'renderer.py')
class AncientTrace(shared.TapeTrace):
    def context(self):
        records=[];frame=sys._getframe(1)
        while frame:
            path=Path(frame.f_code.co_filename)
            if path.parent in [SOURCE,ROOT/'art-source/maps/xich-nham-coc',ROOT/'art-source/maps/bach-van-nhai',ROOT/'art-source/maps/truc-anh-lam',ROOT/'art-source/maps/thanh-truc-vien',shared.SOURCE]:
                records.append(dict(file=str(path.relative_to(ROOT)),method=frame.f_code.co_name,line=frame.f_lineno))
            frame=frame.f_back
        return records
def routes(layout):
    result=copy.deepcopy(layout['routes'])
    for name,points in list(result.items()):
        if not name.endswith('_return') and name+'_return' not in result:result[name+'_return']=list(reversed(copy.deepcopy(points)))
    return result
def geometry(data,locks,out=OUTPUT,layout_path=PACKAGE/'layout.json',merge_solids=False):
    layout=data['layout'];edges=[]
    solids=[]
    for p in layout['solid_regions']:
        x,y,w,h=p['rect_px']
        if merge_solids and solids and solids[-1]['rect'][0]+solids[-1]['rect'][2]==x and solids[-1]['rect'][1]==y and solids[-1]['rect'][3]==h:
            solids[-1]['rect'][2]+=w;solids[-1]['sourceSurfaceIds'].append(p['id'])
        else:solids.append(dict(id=p['id'],rect=[x,y,w,h],material='approved_ancient_foundation',sourceSurfaceIds=[p['id']]))
    for p in layout['overlap_surfaces']+layout['structural_surfaces']:
        g=p['geometry'];edges.append(dict(id=p['id'],x0=g['x_min_px'],x1=g['x_max_px'],y=g['y_px'],thicknessPx=6,allowDropThrough=False,sourceRequestedDropThrough=p['collision'].get('allow_dropthrough',False),optional=p in layout['structural_surfaces']))
    samples=[dict(id=p['id'],feet=p['feet_px']) for p in layout['spawns']+layout['quest_markers']]
    samples.append(dict(id='review_start',feet=layout['spawns'][0]['feet_px']))
    for reg in layout['overlap_regions']:
        samples.extend([dict(id=reg['id']+'_upper',feet=[reg['sample_x'],reg['upper_y_px']]),dict(id=reg['id']+'_lower',feet=[reg['sample_x'],reg['lower_y_px']])])
    physics=dict(schema='huyen-lo-map-physics-proposal-v1',mapId='mock_coancamdia',width=18144,height=4032,ppu=96,
        layoutPath=str(layout_path.relative_to(ROOT)),layoutHash=shared.sha(layout_path.read_bytes()),
        solids=solids,oneWays=edges,
        mergeCoplanarOneWays=True,water=None,cameraRect=[0,0,18144,4032],boundaries=dict(thicknessUnits=.5),samples=samples,
        routes=[dict(id=name,points=[dict(x=p[0],y=p[1]) for p in points]) for name,points in routes(layout).items()],
        locks=[dict(path=p,sha256=h) for p,h in locks.items()],runtimeStatus='ARTWORK_PHYSICS_REVIEW_PENDING',
        limitations=[('Independent Height V1: coplanar source solids merged without changing coverage.' if merge_solids else 'Exact approved-v1 geometry; no collider generated from alpha.'),'Static environment: no water, lava, heat hazard or environmental animation.','No NPC/mob/quest/portal gameplay actors instantiated; existing gameplay baseline is separate.'])
    write(out/'physics.json',physics);return physics
def artwork(r,data,locks,out=OUTPUT,version=None,approved=False,evidence=None):
    draw=load_module('map07_integration_draw',SOURCE/'draw_modules.py')
    previous=sys.modules.get('draw_modules');sys.modules['draw_modules']=draw
    try:
        assets=shared.AssetTable(out)
        # ImageDraw cap details are native surface-recipe overlays, not panorama crops.
        caps={}
        for i in range(6):
            rect=(i*3072,0,min(3072,18144-i*3072),4032)
            im=draw.caps(data,rect);path=out/'derived'/('surface-cap-'+str(i)+'.png')
            shared.write_if_changed(path,shared.png(im));caps[rect]=(im,str(path.relative_to(ROOT)))
        draw.caps=lambda d,rect:caps[tuple(rect)][0]
        with AncientTrace() as trace:
            for i,(im,path) in enumerate(caps.values()):trace.register(im,path,'native_surface_cap_'+str(i))
            for name,rec in data['scene']['asset_catalog'].items():trace.register(data['assets'][name],rec['path'],name)
            image=r.render(data);node=trace.get(image)
        commands=shared.resolve(trace,node,assets)
        document=dict(schema='huyen-lo-resolved-artwork-v1',adapter='co-an-cam-dia-v1',mapId='mock_coancamdia',targetRoot='MapRoot_MockCoAnCamDia',
            width=18144,height=4032,ppu=96,gridPx=72,frameCount=1,frameSeconds=.18,artworkVersion=version or read(PACKAGE/'approval.json')['version'],
            role='environment',referenceActors=[],referenceEqualsEnvironment=True,assets=list(assets.items.values()),commands=commands,
            operations=[trace.records()],phaseRgbaSha256=[shared.sha(image.tobytes())])
        assert shared.reconstruct(document).tobytes()==image.tobytes(),'Operation graph differs from approved renderer'
        if approved:
            with Image.open(PACKAGE/'review/panorama.png') as source:assert source.convert('RGBA').tobytes()==image.tobytes(),'Approved artwork drift'
        document.update(sourceLocks=locks,locks=[dict(path=p,sha256=h) for p,h in locks.items()],exporter=dict(path=str(Path(__file__).relative_to(ROOT)),sha256=shared.sha(Path(__file__).read_bytes())))
        write(out/'assembly.json',document)
        if evidence:
            evidence.mkdir(parents=True,exist_ok=True);shared.write_if_changed(evidence/'source-environment.png',shared.png(image))
        return document
    finally:
        if previous is None:sys.modules.pop('draw_modules',None)
        else:sys.modules['draw_modules']=previous
def export(evidence=None):
    locks=guard();r=renderer();data=r.load();layout=copy.deepcopy(data['layout']);links=[]
    for p in layout['route_links']:
        p=copy.deepcopy(p);p['route']=next((name for name in ROLES if p['id'].startswith(name+'.')),'junctions');links.append(p)
        if p.get('bidirectional'):
            q=copy.deepcopy(p);q['id']+='__reverse';q['route']+='_return';q['a_px'],q['b_px']=q['b_px'],q['a_px'];links.append(q)
    layout['route_links']=links
    report=audit.audit(layout,ROLES,{'player':dict(heightPx=129.6,widthPx=62.4,headroomPx=0),'mob':dict(heightPx=186,widthPx=207,headroomPx=18),'bandit':dict(heightPx=186,widthPx=207,headroomPx=18),'strongman':dict(heightPx=147,widthPx=156,headroomPx=18)})
    audit.save(report,OUTPUT/'height-audit.json',(PACKAGE/'layout.json').relative_to(ROOT))
    for path in [Path(__file__),Path(shared.__file__),Path(audit.__file__),OUTPUT/'height-audit.json']:
        path=path.resolve();locks[str(path.relative_to(ROOT))]=shared.sha(path.read_bytes())
    document=artwork(r,data,locks,approved=True,evidence=evidence);geometry(data,locks)
    print(json.dumps(dict(version=document['artworkVersion'],placements=len(document['commands']),assets=len(document['assets']),surfaces=report['surfaceCount'],pythonParityPixels=0,runtime='ARTWORK_PHYSICS_REVIEW_PENDING')))
    return document
if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--evidence',type=Path);args=parser.parse_args();export(args.evidence)
