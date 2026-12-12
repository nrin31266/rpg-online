"""Approved academy adapter; reuse Map01's operation tape and Unity compiler.

No approved writer is called. Reference includes the five approved dummy studies;
playable environment excludes them; spatial binding reuses the real gameplay actors.
"""
import argparse,copy,importlib.util,json,sys
from pathlib import Path
from PIL import Image
import export_map as shared
ROOT=shared.ROOT
PACKAGE=ROOT/'art/maps/thanh-truc-vien'
SOURCE=ROOT/'art-source/maps/thanh-truc-vien'
OUTPUT=Path(__file__).resolve().parent/'exports/thanh-truc-vien'


def renderer():
    spec=importlib.util.spec_from_file_location('approved_academy_renderer',SOURCE/'renderer.py')
    mod=importlib.util.module_from_spec(spec);spec.loader.exec_module(mod);return mod


def guard():
    locks={}
    for line in (PACKAGE/'SHA256SUMS').read_text().splitlines():
        digest,path=line.split('  ',1)
        assert shared.sha((ROOT/path).read_bytes())==digest,('approved dependency changed',path)
        locks[path]=digest
    assert json.loads((PACKAGE/'approval.json').read_text())['status']=='APPROVED_ARTWORK'
    return locks


class AcademyTrace(shared.TapeTrace):
    def context(self):
        rows=[];frame=sys._getframe(1)
        while frame:
            p=Path(frame.f_code.co_filename)
            if p.parent in [SOURCE,shared.SOURCE]:
                rec=dict(file=str(p.relative_to(ROOT)),method=frame.f_code.co_name,line=frame.f_lineno)
                if isinstance(frame.f_locals.get('group'),str):rec['group']=frame.f_locals['group']
                rows.append(rec)
            frame=frame.f_back
        return rows


def artwork(reference=False, *, data=None, output=OUTPUT, extra_locks=None, version=None):
    version=version or json.loads((PACKAGE/'approval.json').read_text())['version']
    locks=guard();locks.update(extra_locks or {});r=renderer();data=r.load() if data is None else data
    if not reference:
        data=dict(data,layout=copy.deepcopy(data['layout']));data['layout']['dummy_placements']=[]
    assets=shared.AssetTable(output)
    with AcademyTrace() as trace:
        for images,catalog in [(data['assets'],data['scene']['asset_catalog']),(data['tiles'],data['layout']['tile_catalog'])]:
            for name,rec in catalog.items():trace.register(images[name],rec['path'],name)
        if reference:trace.register(data['dummy'],data['scene']['dummy']['path'],'approved_dummy_reference')
        result=r.render(data);node=trace.get(result)
    commands=shared.resolve(trace,node,assets)
    doc=dict(schema='huyen-lo-resolved-artwork-v1',adapter='thanh-truc-vien-v1',mapId='mock_thanhtrucvien',targetRoot='MapRoot_MockThanhTrucVien',
        width=6912,height=2016,ppu=96,gridPx=72,frameCount=1,frameSeconds=.24,artworkVersion=version,
        role='approved_reference' if reference else 'environment',referenceActors=[p['id'] for p in data['layout']['dummy_placements']] if reference else [],
        referenceEqualsEnvironment=False,assets=list(assets.items.values()),commands=commands,operations=[trace.records()],sourceLocks=locks,
        locks=[dict(path=p,sha256=h) for p,h in locks.items()],exporter=dict(path=str(Path(__file__).relative_to(ROOT)),sha256=shared.sha(Path(__file__).read_bytes())))
    rebuilt=shared.reconstruct(doc);assert rebuilt.tobytes()==result.tobytes(),'tape drift'
    if reference and version==json.loads((PACKAGE/'approval.json').read_text())['version']:
        with Image.open(PACKAGE/'review/panorama.png') as approved:assert approved.convert('RGBA').tobytes()==result.tobytes(),'approved reference drift'
    shared.write_if_changed(output/('reference.json' if reference else 'assembly.json'),(json.dumps(doc,ensure_ascii=False,indent=2)+'\n').encode())
    return doc,result


def geometry(*, layout=None, output=OUTPUT, extra_locks=None, layout_path=PACKAGE/'layout.json'):
    locks=guard();locks.update(extra_locks or {});layout=json.loads(layout_path.read_text()) if layout is None else layout;w,h=layout['dimensions']['native_px']
    edges=[]
    for p in layout['overlap_surfaces']:
        g,c=p['geometry'],p['collision'];assert c['kind']=='one_sided_horizontal_edge' and not c['allow_dropthrough']
        edges.append(dict(id=c['id'],x0=g['x_min_px'],x1=g['x_max_px'],y=g['y_px'],allowDropThrough=False,thicknessPx=6))
    for p in layout['one_way_structures']:
        x,y,width,thickness=p['rect_px'];edges.append(dict(id=p['id'],x0=x,x1=x+width,y=y,thicknessPx=thickness,allowDropThrough=False,sourceRequestedDropThrough=p['allow_dropthrough'],optional=p['optional']))
    samples=[dict(id=p['id'],feet=p['feet_px']) for k in ['spawns','npc_markers','dummy_placements','quest_markers'] for p in layout[k]]
    samples.append(dict(id='review_start',feet=next(p['feet_px'] for p in layout['spawns'] if p['id']=='HV_EntrySpawn')))
    for region in layout['overlap_regions']:
        x=region['sample_x'];upper=next(p['y_px'] for p in region['upper_profile'] if p['x_span_px'][0]<=x<p['x_span_px'][1])
        samples.extend([dict(id=region['id']+'_upper',feet=[x,upper]),dict(id=region['id']+'_lower',feet=[x,region['lower_y_px']])])
    if layout['one_way_structures']:
        wx,wy,ww,_=layout['one_way_structures'][0]['rect_px'];cx=wx+ww//2;lower=next(s['y_px'] for s in layout['surfaces'] if s['kind']=='overlap_surface' and s['x_span_px'][0]<=cx<s['x_span_px'][1])
        samples.extend([dict(id='optional_wood_upper',feet=[cx,wy]),dict(id='optional_wood_lower',feet=[cx,lower])])
    samples.extend(dict(id='surface_'+p['id'],feet=[sum(p['x_span_px'])//2,p['y_px']]) for p in layout['surfaces'])
    d=dict(schema='huyen-lo-map-physics-proposal-v1',mapId='mock_thanhtrucvien',width=w,height=h,ppu=96,layoutPath=str(layout_path.relative_to(ROOT)),layoutHash=shared.sha(layout_path.read_bytes()),sourceLocks=locks,locks=[dict(path=p,sha256=v) for p,v in locks.items()],
        mergeCoplanarOneWays=True,solids=[dict(id=p['id'],rect=p['rect_px'],material=p['material']) for p in layout['solid_regions']],oneWays=edges,water=None,cameraRect=[0,0,w,h],samples=samples,
        boundaries=dict(thicknessUnits=.5,policy='outside approved canvas'),runtimeStatus='REVIEW_PENDING',
        routes=[dict(id=k,points=[dict(x=p[0],y=p[1]) for p in v]) for k,v in layout['routes'].items()],
        limitations=['Source optional wood requests DropThrough; current movement supports Jump/Fall only. No DropThrough implemented; leave its edge.'])
    shared.write_if_changed(output/'physics.json',(json.dumps(d,ensure_ascii=False,indent=2)+'\n').encode());return d


def spatial(*, layout=None, output=OUTPUT):
    l=json.loads((PACKAGE/'layout.json').read_text()) if layout is None else layout;legacy=json.loads((ROOT/'art-source/maps/thanh_truc_vien.json').read_text())
    def point(p):return [p[0]/96,(2016-p[1])/96]
    exit_rect=l['exits'][0]['trigger_rect_px'];exit_feet=[exit_rect[0]+exit_rect[2]/2,exit_rect[1]+exit_rect[3]]
    data=dict(schema='huyen-lo-map-review-spatial-v1',mapId=legacy['zoneId'],status='PROPOSED_NOT_BOUND',
        npcs=[dict(id=p['id'],name=p['name'],feetPx=p['feet_px'],local=point(p['feet_px']),legacyLocal=[next(n['x'] for n in legacy['npcs'] if n['npcId']==p['id']),next(n['y'] for n in legacy['npcs'] if n['npcId']==p['id'])]) for p in l['npc_markers']],
        dummies=[dict(p,local=point(p['feet_px']),legacySlot=i,legacyGroup=legacy['mobPockets'][0]['name']) for i,p in enumerate(l['dummy_placements'])],
        safeAnchor=dict(id='anchor_ttv',local=point(next(p['feet_px'] for p in l['spawns'] if p['id']=='SafeAnchor'))),
        arrival=point(next(p['feet_px'] for p in l['spawns'] if p['id']=='HV_EntrySpawn')),
        exits=[dict(id=legacy['exits'][0]['id'],kind='EdgeExit',local=point(exit_feet),destinationZoneId=legacy['exits'][0]['destinationZoneId'],legacy=legacy['exits'][0])],
        questMarkers=l['quest_markers'],questContract=l['quest_contract'],notes=['No NPC, dummy combat, quest or portal bindings applied in this phase.','Existing runtime has one five-slot pocket; art proposes three main and two auxiliary slots. Identity/count/AI unchanged.'])
    shared.write_if_changed(output/'spatial.json',(json.dumps(data,ensure_ascii=False,indent=2)+'\n').encode());return data


def export(evidence=None):
    import terrain_height_audit as audit
    change=json.loads((SOURCE/'approvals/height-v1-change.json').read_text())['proposal']
    layout_path=PACKAGE/'layout.json';layout=json.loads(layout_path.read_text())
    report=audit.audit(layout,change['route_roles'],change['actor_profiles'])
    assert all(m['support'] and m['clearancePass'] for m in report['markers']), 'Unsupported or obstructed actor marker'
    audit_path=OUTPUT/'height-audit.json'
    audit.save(report,audit_path,layout_path.relative_to(ROOT))
    extra={str(p.relative_to(ROOT)):shared.sha(p.read_bytes()) for p in [audit_path,Path(audit.__file__).resolve(),SOURCE/'approvals/height-v1-change.json']}
    ref,im=artwork(True,extra_locks=extra);env,clean=artwork(False,extra_locks=extra);phys=geometry(extra_locks=extra)
    if json.loads((PACKAGE/'approval.json').read_text())['version']=='thanh-truc-vien-approved-v2':
        from export_map02_spatial import export as bind
        sp=bind()
    else:sp=spatial()
    report=dict(status='PASS',referenceChangedPixels=0,referenceRgbaSha256=shared.sha(im.tobytes()),environmentRgbaSha256=shared.sha(clean.tobytes()),dimensions=[6912,2016],referenceActors=5,environmentActors=0,solids=len(phys['solids']),oneWays=len(phys['oneWays']),water=0)
    if evidence:
        evidence.mkdir(parents=True,exist_ok=True);shared.write_if_changed(evidence/'source-reference.png',shared.png(im));shared.write_if_changed(evidence/'source-environment.png',shared.png(clean));shared.write_if_changed(evidence/'python-parity.json',(json.dumps(report,indent=2)+'\n').encode())
    print(json.dumps(report));return report


if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('--evidence',type=Path);export(parser.parse_args().evidence)
