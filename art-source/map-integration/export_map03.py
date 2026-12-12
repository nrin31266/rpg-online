"""Read-only Map03 adapter and separate Height V1; reuse the resolved module tape."""
import argparse,copy,importlib.util,json,sys
from pathlib import Path
from PIL import Image,ImageOps
import export_map as shared
import terrain_height_audit as audit
import map03_height as height
ROOT=shared.ROOT;PACKAGE=ROOT/'art/maps/suong-hoa-nguyen';SOURCE=ROOT/'art-source/maps/suong-hoa-nguyen'
OUTPUT=Path(__file__).resolve().parent/'exports/suong-hoa-nguyen';PREVIEW=Path(__file__).resolve().parent/'previews/map03-height-v1'

def read(path):return json.loads(path.read_text())
def write(path,data):shared.write_if_changed(path,(json.dumps(data,ensure_ascii=False,indent=2)+'\n').encode())
def guard():
    locks={}
    for line in (PACKAGE/'SHA256SUMS').read_text().splitlines():
        digest,path=line.split('  ',1);assert shared.sha((ROOT/path).read_bytes())==digest,path;locks[path]=digest
    assert read(PACKAGE/'approval.json')['status']=='APPROVED_ARTWORK';return locks

def renderer():
    spec=importlib.util.spec_from_file_location('approved_meadow_renderer',SOURCE/'renderer.py');mod=importlib.util.module_from_spec(spec);spec.loader.exec_module(mod);return mod

class MeadowTrace(shared.TapeTrace):
    def __init__(self,output):super().__init__();self.output=output
    def context(self):
        rows=[];frame=sys._getframe(1)
        while frame:
            p=Path(frame.f_code.co_filename)
            if p.parent in [SOURCE,ROOT/'art-source/maps/thanh-truc-vien',shared.SOURCE]:
                row=dict(file=str(p.relative_to(ROOT)),method=frame.f_code.co_name,line=frame.f_lineno)
                if isinstance(frame.f_locals.get('group'),str):row['group']=frame.f_locals['group']
                rows.append(row)
            frame=frame.f_back
        return rows
    def __enter__(self):
        super().__enter__();self.original_mirror=ImageOps.mirror
        def mirror(im):
            out=self.original_mirror(im)
            # QA actor facing is an exact lossless transform of the source PNG,
            # not a new pose or an environment actor baked into the panorama.
            if hasattr(im,'_hl_node'):
                raw=shared.png(out);path=self.output/'derived'/(shared.sha(raw)+'.png');shared.write_if_changed(path,raw);self.register(out,str(path.relative_to(ROOT)),'reference mirror')
            return out
        ImageOps.mirror=mirror;return self
    def __exit__(self,*args):ImageOps.mirror=self.original_mirror;super().__exit__(*args)

def artwork(data,reference,output,locks,version,evidence):
    r=renderer();assets=shared.AssetTable(output);all_commands=[];records=[];hashes=[]
    clean=dict(data,layout=copy.deepcopy(data['layout']),layers=None)
    if not reference:clean['layout']['mob_placements']=[]
    for phase in range(4):
        with MeadowTrace(output) as trace:
            for images,catalog in [(clean['assets'],clean['scene']['asset_catalog']),(clean['tiles'],clean['layout']['tile_catalog'])]+([(clean['mobs'],clean['scene']['mobs'])] if reference else []):
                for name,rec in catalog.items():trace.register(images[name],rec['path'],name)
            clean['layers']=r.old.layers(clean)
            result=r.render(clean,water_frame=phase,show_mobs=reference);node=trace.get(result)
        commands=shared.resolve(trace,node,assets);all_commands.append(commands);records.append(trace.records());hashes.append(shared.sha(result.tobytes()))
        doc=dict(width=13248,height=2016,assets=list(assets.items.values()),commands=commands)
        assert shared.reconstruct(doc).tobytes()==result.tobytes(),('operation tape drift',phase,reference)
        if evidence:
            evidence.mkdir(parents=True,exist_ok=True);shared.write_if_changed(evidence/('source-'+('reference' if reference else 'environment')+'-'+str(phase)+'.png'),shared.png(result))
        if reference and phase==0 and version.startswith('suong-hoa-nguyen-approved-'):
            with Image.open(PACKAGE/'review/panorama.png') as official:assert official.convert('RGBA').tobytes()==result.tobytes(),'approved panorama drift'
        clean['layers']=None
    commands=all_commands[0]
    for i,c in enumerate(commands):
        versions=[p[i] for p in all_commands];assert all(len(p)==len(commands) for p in all_commands)
        assert all(all(v[k]==c[k] for k in ['x','y','width','height','scale','pivot','mirrorX']) for v in versions),'water-frame geometry drift'
        if len({v['asset'] for v in versions})>1:c['frameAssets']=[v['asset'] for v in versions]
    doc=dict(schema='huyen-lo-resolved-artwork-v1',adapter='suong-hoa-nguyen-v1',mapId='mock_suonghoa',targetRoot='MapRoot_MockSuongHoa',width=13248,height=2016,ppu=96,gridPx=72,frameCount=4,frameSeconds=.24,artworkVersion=version,
             role='approved_reference' if reference else 'environment',referenceActors=[p['id'] for p in clean['layout']['mob_placements']] if reference else [],referenceEqualsEnvironment=False,
             assets=list(assets.items.values()),commands=commands,operations=records,phaseRgbaSha256=hashes,sourceLocks=locks,locks=[dict(path=p,sha256=h) for p,h in locks.items()],exporter=dict(path=str(Path(__file__).relative_to(ROOT)),sha256=shared.sha(Path(__file__).read_bytes())))
    write(output/('reference.json' if reference else 'assembly.json'),doc);return doc

def geometry(layout,output,locks,layout_path):
    edges=[]
    for e in layout['overlap_surfaces']:
        g=e['geometry'];assert e['collision']['kind']=='one_sided_horizontal_edge' and not e['collision']['allow_dropthrough']
        edges.append(dict(id=e['id'],x0=g['x_min_px'],x1=g['x_max_px'],y=g['y_px'],thicknessPx=6,allowDropThrough=False))
    samples=[dict(id=p['id'],feet=p['feet_px']) for key in ['spawns','quest_markers'] for p in layout[key]]
    samples.append(dict(id='review_start',feet=layout['spawns'][0]['feet_px']))
    for reg in layout['overlap_regions']:
        x=reg['sample_x'];y=next(q['y_px'] for q in reg['upper_profile'] if q['x_span_px'][0]<=x<q['x_span_px'][1]);samples.extend([dict(id=reg['id']+'_upper',feet=[x,y]),dict(id=reg['id']+'_lower',feet=[x,reg['lower_y_px']])])
    samples.extend(dict(id='surface_'+s['id'],feet=[sum(s['x_span_px'])//2,s['y_px']]) for s in layout['surfaces'])
    data=dict(schema='huyen-lo-map-physics-proposal-v1',mapId='mock_suonghoa',width=13248,height=2016,ppu=96,layoutPath=str(layout_path.relative_to(ROOT)),layoutHash=shared.sha(layout_path.read_bytes()),sourceLocks=locks,locks=[dict(path=p,sha256=h) for p,h in locks.items()],
              solids=[dict(id=p['id'],rect=p['rect_px'],material='approved_earth') for p in layout['solid_regions']],oneWays=edges,mergeCoplanarOneWays=True,water=None,cameraRect=[0,0,13248,2016],boundaries=dict(thicknessUnits=.5),samples=samples,
              routes=[dict(id=k,points=[dict(x=p[0],y=p[1]) for p in v]) for k,v in layout['routes'].items()],runtimeStatus='REVIEW_PENDING',limitations=['Approved creek is decorative visual-only, behind the bank; no swim trigger or mechanic is invented.','Spatial actor/spawn/portal bindings are owned by spatial.json; gameplay review is pending.'])
    write(output/'physics.json',data);return data

def export(modified=False,evidence=None):
    locks=guard();approval=read(PACKAGE/'approval.json')
    if modified and approval['version']=='suong-hoa-nguyen-approved-v2':
        with Image.open(PACKAGE/'review/panorama.png') as a,Image.open(PREVIEW/'review/panorama.png') as b:assert a.convert('RGBA').tobytes()==b.convert('RGBA').tobytes()
        print(json.dumps(dict(status='PASS',acceptedPreview='map03-height-v1',official=approval['version'],deltaReapplied=False)));return
    r=renderer();source=r.load();source['layers']=None
    data,moves=height.prepare(source,modified);version='map03-height-v1' if modified else approval['version'];output=PREVIEW/'exports' if modified else OUTPUT
    # Only the source-approved artwork render uses the original route-free input;
    # audit roles and explicit review routes are integration data, not a new map.
    if modified:
        write(PREVIEW/'layout.json',data['layout']);write(PREVIEW/'scene.json',data['scene']);write(PREVIEW/'placement-changes.json',moves)
        layout_path=PREVIEW/'layout.json';write(PREVIEW/'proposal.json',dict(id=version,status='REVIEW_PENDING',base='suong-hoa-nguyen-approved-v1',surface_delta_y_px=height.DELTA,route_roles=height.ROLES,actor_profiles=height.PROFILES,policy='No change to approved package or production NSO004. Whole modules translate; no scaling or recolor.'))
    else:layout_path=PACKAGE/'layout.json'
    report=audit.audit(data['layout'],height.ROLES,height.PROFILES);audit.save(report,output/'height-audit.json',layout_path.relative_to(ROOT))
    for p in [Path(__file__).resolve(),Path(shared.__file__).resolve(),Path(height.__file__).resolve(),Path(audit.__file__).resolve(),output/'height-audit.json']+([PREVIEW/'layout.json',PREVIEW/'scene.json',PREVIEW/'proposal.json'] if modified else []):locks[str(p.relative_to(ROOT))]=shared.sha(p.read_bytes())
    phys=geometry(data['layout'],output,locks,layout_path)
    # Export preview reference first for visual review, but keep production empty
    # of all QA actors. Both roles are compared independently in Unity.
    ref=artwork(data,True,output,locks,version,evidence);env=artwork(data,False,output,locks,version,evidence)
    if modified:
        render=dict(data,layers=r.old.layers(data));clean=r.render(render,show_mobs=False);terrain=r.render(render,terrain_only=True)
        for name,im in [('panorama',r.render(render)),('environment',clean),('terrain-only',terrain),('height-audit',audit.overlay(clean,report)),('overlap-h01',r.overlap_board(render,clean))]:shared.write_if_changed(PREVIEW/'review'/(name+'.png'),shared.png(im))
        rows=[dict(id=s['id'],xSpanPx=s['x_span_px'],oldY=s['y_px'],newY=s['y_px']+height.DELTA.get(s['id'],0),deltaY=height.DELTA.get(s['id'],0)) for s in source['layout']['surfaces']];write(PREVIEW/'height-table.json',rows)
        with Image.open(PACKAGE/'review/panorama.png') as before:
            board=Image.new('RGBA',(13248,4104),'#24352c');board.alpha_composite(before.convert('RGBA'));board.alpha_composite(r.render(render),(0,2088));r.text(board,(24,2028),'Approved v1 above / Height V1 proposal below / same native scale',26);shared.write_if_changed(PREVIEW/'review/before-after.png',shared.png(board))
    result=dict(status='PASS',variant=version,referenceParityPixels=0,environmentParityPixels=0,frames=4,sourceSurfaces=len(data['layout']['surfaces']),solids=len(phys['solids']),sourceOneWays=len(phys['oneWays']),moduleAssets=len(env['assets']),placements=len(env['commands']),runtime='LOCAL_COMBATARENA_REVIEW_PENDING')
    if evidence:write(evidence/'export-result.json',result)
    print(json.dumps(result));return result

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--height-preview',action='store_true');p.add_argument('--evidence',type=Path);a=p.parse_args();export(a.height_preview,a.evidence)
