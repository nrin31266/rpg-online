"""Map04 recipe adapter: approved modules -> render tape + explicit physics preview."""
import argparse,copy,gc,importlib.util,json,sys
from pathlib import Path
from PIL import Image,ImageOps
import export_map as shared
import terrain_height_audit as audit
import map04_height as height
ROOT=shared.ROOT;PACKAGE=ROOT/'art/maps/truc-anh-lam';SOURCE=ROOT/'art-source/maps/truc-anh-lam'
OUTPUT=Path(__file__).resolve().parent/'exports/truc-anh-lam';PREVIEW=Path(__file__).resolve().parent/'previews/map04-height-v1'
def read(p):return json.loads(p.read_text())
def write(p,d):shared.write_if_changed(p,(json.dumps(d,ensure_ascii=False,indent=2)+'\n').encode())
def guard():
    locks={}
    for line in (PACKAGE/'SHA256SUMS').read_text().splitlines():
        h,p=line.split('  ',1);assert shared.sha((ROOT/p).read_bytes())==h,p;locks[p]=h
    return locks
def renderer():
    spec=importlib.util.spec_from_file_location('map04_approved_renderer',SOURCE/'renderer_v2.py');r=importlib.util.module_from_spec(spec);spec.loader.exec_module(r);return r
class ForestTrace(shared.TapeTrace):
    def __init__(self,out):super().__init__();self.out=out
    def context(self):
        records=[];f=sys._getframe(1)
        while f:
            p=Path(f.f_code.co_filename)
            if p.parent in [SOURCE,ROOT/'art-source/maps/thanh-truc-vien',shared.SOURCE]:records.append(dict(file=str(p.relative_to(ROOT)),method=f.f_code.co_name,line=f.f_lineno))
            f=f.f_back
        return records
    def __enter__(self):
        super().__enter__();self.mirror=ImageOps.mirror
        def mirror(im):
            out=self.mirror(im)
            if hasattr(im,'_hl_node'):
                raw=shared.png(out);path=self.out/'derived'/(shared.sha(raw)+'.png');shared.write_if_changed(path,raw);self.register(out,str(path.relative_to(ROOT)),'lossless source mirror')
            return out
        ImageOps.mirror=mirror;return self
    def __exit__(self,*args):ImageOps.mirror=self.mirror;super().__exit__(*args)
def artwork(r,data,reference,out,locks,version,evidence):
    assets=shared.AssetTable(out);frames=[];records=[];hashes=[];clean=dict(data,layout=copy.deepcopy(data['layout']),layers=None)
    if not reference:clean['layout']['mob_placements']=[]
    for phase in range(4):
        with ForestTrace(out) as trace:
            for images,catalog in [(clean['assets'],clean['effective_asset_catalog']),(clean['tiles'],clean['layout']['tile_catalog'])]+([(clean['mobs'],clean['scene']['mobs'])] if reference else []):
                for name,rec in catalog.items():trace.register(images[name],rec['path'],name)
            clean['layers']=r.layers(clean);im=r.render(clean,water_frame=phase,show_mobs=reference);node=trace.get(im)
        commands=shared.resolve(trace,node,assets);frames.append(commands);records.append(trace.records());hashes.append(shared.sha(im.tobytes()))
        assert shared.reconstruct(dict(width=20160,height=2592,assets=list(assets.items.values()),commands=commands)).tobytes()==im.tobytes()
        if phase==0 and reference and version.startswith('truc-anh-lam-approved-'):
            with Image.open(PACKAGE/'review/panorama.png') as original:assert original.convert('RGBA').tobytes()==im.tobytes(),'approved renderer drift'
        if evidence:evidence.mkdir(parents=True,exist_ok=True);shared.write_if_changed(evidence/('source-'+('reference' if reference else 'environment')+'-'+str(phase)+'.png'),shared.png(im))
        clean['layers']=None
        del trace,node,im
        gc.collect()
    commands=frames[0]
    for i,c in enumerate(commands):
        assert all(len(p)==len(commands) for p in frames)
        if len({p[i]['asset'] for p in frames})>1:c['frameAssets']=[p[i]['asset'] for p in frames]
    doc=dict(schema='huyen-lo-resolved-artwork-v1',adapter='truc-anh-lam-v1',mapId='mock_trucanhlam',targetRoot='MapRoot_MockTrucAnhLam',width=20160,height=2592,ppu=96,gridPx=72,frameCount=4,frameSeconds=.24,artworkVersion=version,role='approved_reference' if reference else 'environment',referenceActors=[p['id'] for p in clean['layout']['mob_placements']] if reference else [],referenceEqualsEnvironment=False,assets=list(assets.items.values()),commands=commands,operations=records,phaseRgbaSha256=hashes,sourceLocks=locks,locks=[dict(path=p,sha256=h) for p,h in locks.items()],exporter=dict(path=str(Path(__file__).relative_to(ROOT)),sha256=shared.sha(Path(__file__).read_bytes())))
    write(out/('reference.json' if reference else 'assembly.json'),doc);return doc

def geometry(data,out,locks,path):
    d=data['layout'];edges=[]
    for p in d['overlap_surfaces']+d['structural_surfaces']:
        g=p['geometry'];edges.append(dict(id=p['id'],x0=g['x_min_px'],x1=g['x_max_px'],y=g['y_px'],thicknessPx=6,allowDropThrough=False,sourceRequestedDropThrough=p['collision'].get('allow_dropthrough',False),optional=p in d['structural_surfaces']))
    samples=[dict(id=p['id'],feet=p['feet_px']) for p in d['spawns']+d['quest_markers']];samples.append(dict(id='review_start',feet=d['spawns'][0]['feet_px']))
    for reg in d['overlap_regions']:
        x=reg['sample_x'];y=next(p['y_px'] for p in reg['upper_profile'] if p['x_span_px'][0]<=x<p['x_span_px'][1]);samples.extend([dict(id=reg['id']+'_upper',feet=[x,y]),dict(id=reg['id']+'_lower',feet=[x,reg['lower_y_px']])])
    for p in d['surfaces']:samples.append(dict(id='surface_'+p['id'],feet=[sum(p['x_span_px'])//2,p['y_px']]))
    physics=dict(schema='huyen-lo-map-physics-proposal-v1',mapId='mock_trucanhlam',width=20160,height=2592,ppu=96,layoutPath=str(path.relative_to(ROOT)),layoutHash=shared.sha(path.read_bytes()),solids=[dict(id=p['id'],rect=p['rect_px'],material='approved_forest_earth') for p in d['solid_regions']],oneWays=edges,mergeCoplanarOneWays=True,water=None,cameraRect=[0,0,20160,2592],boundaries=dict(thicknessUnits=.5),samples=samples,routes=[dict(id=k,points=[dict(x=p[0],y=p[1]) for p in v]) for k,v in d['routes'].items()],locks=[dict(path=p,sha256=h) for p,h in locks.items()],runtimeStatus='REVIEW_PENDING',limitations=['Creek is decorative; no water mechanic added.','Wood source requests DropThrough, unsupported by existing review physics; use edge return, not a new mechanic.','Production actor/quest binding is separate spatial.json; QA artwork actors are excluded.'])
    write(out/'physics.json',physics);return physics

def export(modified=False,evidence=None):
    locks=guard();r=renderer();source=r.load();source['layers']=None;data,moves=height.prepare(source,modified);version='map04-height-v1' if modified else read(PACKAGE/'approval.json')['version'];out=PREVIEW/'exports' if modified else OUTPUT
    if modified:
        write(PREVIEW/'layout.json',data['layout']);write(PREVIEW/'scene.json',data['scene']);write(PREVIEW/'placement-changes.json',moves);write(PREVIEW/'height-table.json',[dict(id=p['id'],oldY=p.get('y_px',p.get('geometry',{}).get('y_px')),deltaY=height.DELTA.get(p['id'],0),newY=p.get('y_px',p.get('geometry',{}).get('y_px'))+height.DELTA.get(p['id'],0)) for p in source['layout']['surfaces']]);path=PREVIEW/'layout.json'
    else:path=PACKAGE/'layout.json'
    report=audit.audit(data['layout'],height.ROLES,height.PROFILES);audit.save(report,out/'height-audit.json',path.relative_to(ROOT))
    for p in [Path(__file__),Path(height.__file__),Path(shared.__file__),Path(audit.__file__),out/'height-audit.json']+([path,PREVIEW/'scene.json'] if modified else []):p=p.resolve();locks[str(p.relative_to(ROOT))]=shared.sha(p.read_bytes())
    geometry(data,out,locks,path);ref=artwork(r,data,True,out,locks,version,evidence);env=artwork(r,data,False,out,locks,version,evidence)
    if modified:
        data['layers']=r.layers(data);im=r.render(data,show_mobs=False);pan=r.render(data);terrain=r.render(data,terrain_only=True)
        for name,image in [('panorama',pan),('environment',im),('terrain-only',terrain),('height-audit',audit.overlay(im,report))]:shared.write_if_changed(PREVIEW/'review'/(name+'.png'),shared.png(image))
        with Image.open(PACKAGE/'review/panorama.png') as old:
            board=Image.new('RGBA',(20160,5256),'#26382e');board.alpha_composite(old.convert('RGBA'));board.alpha_composite(pan,(0,2664));r.text(board,(24,2604),'Approved v1 above / Height V1 below / same native scale',30);shared.write_if_changed(PREVIEW/'review/before-after.png',shared.png(board))
    print(json.dumps(dict(variant=version,placements=len(env['commands']),assets=len(env['assets']),sourceSurfaces=report['surfaceCount'],routeSummary=report['routeSummary'],pythonParityPixels=0)));return env
def refresh_routes():
    """Re-export metadata-only route changes; reject any visual/geometry difference."""
    if read(PACKAGE/'approval.json')['version']=='truc-anh-lam-approved-v2':
        current=dict(layout=read(PACKAGE/'layout.json'),scene=read(PACKAGE/'scene.json'))
        report=audit.audit(current['layout'],height.ROLES,height.PROFILES)
        audit.save(report,OUTPUT/'height-audit.json',(PACKAGE/'layout.json').relative_to(ROOT))
        locks=guard()
        for p in [Path(__file__),Path(height.__file__),Path(shared.__file__),Path(audit.__file__),OUTPUT/'height-audit.json']:
            locks[str(p.resolve().relative_to(ROOT))]=shared.sha(p.read_bytes())
        geometry(current,OUTPUT,locks,PACKAGE/'layout.json')
        for out in [OUTPUT,PREVIEW/'exports']:
            for name in ['assembly','reference']:
                doc=read(out/(name+'.json'));doc['sourceLocks']=locks;doc['locks']=[dict(path=p,sha256=h) for p,h in locks.items()];doc['exporter']['sha256']=shared.sha(Path(__file__).read_bytes());write(out/(name+'.json'),doc)
        physics=read(PREVIEW/'exports/physics.json');physics['locks']=[dict(path=p,sha256=h) for p,h in locks.items()];write(PREVIEW/'exports/physics.json',physics)
        print('PASS: current metadata refreshed; accepted module tapes unchanged');return
    for modified,out in [(False,OUTPUT),(True,PREVIEW/'exports')]:
        original=dict(layout=read(PACKAGE/'layout.json'),scene=read(PACKAGE/'scene.json'))
        data,_=height.prepare(original,modified);path=PREVIEW/'layout.json' if modified else PACKAGE/'layout.json'
        if modified:
            previous=read(path)
            assert {k:v for k,v in previous.items() if k not in ['routes','route_links']}=={k:v for k,v in data['layout'].items() if k not in ['routes','route_links']},'Route refresh cannot change terrain or artwork'
            write(path,data['layout'])
        report=audit.audit(data['layout'],height.ROLES,height.PROFILES);audit.save(report,out/'height-audit.json',path.relative_to(ROOT))
        locks=guard()
        for p in [Path(__file__),Path(height.__file__),Path(shared.__file__),Path(audit.__file__),out/'height-audit.json']+([path,PREVIEW/'scene.json'] if modified else []):
            p=p.resolve();locks[str(p.relative_to(ROOT))]=shared.sha(p.read_bytes())
        geometry(data,out,locks,path)
        for name in ['assembly','reference']:
            doc=read(out/(name+'.json'));doc['sourceLocks']=locks;doc['locks']=[dict(path=p,sha256=h) for p,h in locks.items()];doc['exporter']['sha256']=shared.sha(Path(__file__).read_bytes());write(out/(name+'.json'),doc)
    print('PASS: route metadata refreshed; artwork command/asset tapes unchanged')
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--height-preview',action='store_true');p.add_argument('--refresh-routes',action='store_true');p.add_argument('--evidence',type=Path);a=p.parse_args()
    if a.refresh_routes:refresh_routes()
    else:export(a.height_preview,a.evidence)
