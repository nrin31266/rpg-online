"""Read-only surface audit. Candidates/warnings are never traversal PASS.

Supports the approved map surface lists plus solid/structural/one-way tops.
Route roles are supplied by an integration adapter, never guessed from names.
"""
import argparse,hashlib,json
from pathlib import Path
from PIL import Image,ImageDraw


def surfaces(layout):
    result=[];seen=set()
    def add(identity,a,b,y,kind):
        key=(a,b,y)
        if key in seen:return next(p for p in result if (p['x0'],p['x1'],p['y'])==key)
        assert a<b,(identity,'empty surface')
        seen.add(key);rec=dict(id=identity,x0=a,x1=b,y=y,kind=kind,thicknessPx=6);result.append(rec);return rec
    for s in layout.get('surfaces',[])+layout.get('structural_surfaces',[]):
        if 'x_span_px' in s and 'y_px' in s:add(s['id'],*s['x_span_px'],s['y_px'],s.get('kind','unspecified'))
    for s in layout.get('solid_regions',[]):
        if 'rect_px' in s:
            x,y,w,_=s['rect_px'];add(s['id'],x,x+w,y,'solid_top')
    for s in layout.get('one_way_structures',[]):
        x,y,w,_=s['rect_px'];add(s['id'],x,x+w,y,'optional_one_way')['thicknessPx']=s['rect_px'][3]
    return sorted(result,key=lambda s:(s['x0'],s['y'],s['x1']))


def audit(layout,roles=None,profiles=None,ppu=96,single=179.3548,two=276.1843):
    roles=roles or {};profiles=profiles or {'player':dict(heightPx=129.6,widthPx=62.4,headroomPx=0)}
    tops=surfaces(layout);links=[]
    for link in layout.get('route_links',[]):
        if 'a_px' not in link or 'b_px' not in link:continue
        a,b=link['a_px'],link['b_px'];rise=a[1]-b[1];dx=abs(b[0]-a[0]);role=roles.get(link.get('route'),'UNCLASSIFIED')
        flags=[]
        if rise>144:flags.append('ABOVE_MAIN_COMFORT_TARGET')
        if rise>single:flags.append('ABOVE_MEASURED_SHORT_SINGLE_BEAT')
        if rise>two:flags.append('ABOVE_MEASURED_TWO_BEAT_VERTICAL_ENVELOPE')
        if role=='UNCLASSIFIED':flags.append('ROUTE_ROLE_REQUIRES_REVIEW')
        if rise<0 and any(s['y']==a[1] and s['x0']<=min(a[0],b[0]) and max(a[0],b[0])<s['x1'] for s in tops):flags.append('FALL_TARGET_UNDER_CONTINUOUS_SUPPORT_REQUIRES_EDGE_EXIT')
        links.append(dict(id=link['id'],route=link.get('route'),role=role,action=link.get('action','unspecified'),aPx=a,bPx=b,horizontalPx=dx,horizontalU=dx/ppu,signedRisePx=rise,signedRiseU=rise/ppu,flags=flags,runtime='NOT_TESTED_BY_AUDIT'))
    candidates=[]
    for i,a in enumerate(tops):
        for b in tops[i+1:]:
            gap=max(0,b['x0']-a['x1'],a['x0']-b['x1']);overlap=min(a['x1'],b['x1'])-max(a['x0'],b['x0']);dy=abs(a['y']-b['y'])
            if not dy:continue
            kind='overlapping_x' if overlap>0 else 'touching_ends' if gap==0 else 'nearby_gap' if gap<=144 else None
            if kind is None:continue
            clearance={}
            if overlap>0:
                for name,body in profiles.items():clearance[name]=round(dy-(a if a['y']<b['y'] else b)['thicknessPx']-body['heightPx']-body.get('headroomPx',0),3)
            candidates.append(dict(a=a['id'],b=b['id'],kind=kind,gapPx=gap,heightPx=dy,heightU=dy/ppu,overlapSpanPx=[max(a['x0'],b['x0']),min(a['x1'],b['x1'])] if overlap>0 else None,clearanceAfter6pxEdge=clearance,warning='REVIEW_GEOMETRY_NOT_A_DECLARED_ROUTE'))
    markers=[]
    for collection,profile in [('npc_markers','npc'),('dummy_placements','dummy'),('mob_placements','mob'),('spawns','player')]:
        for m in layout.get(collection,[]):
            if 'feet_px' not in m:continue
            x,y=m['feet_px'];body=profiles.get(profile);support=[s['id'] for s in tops if s['x0']<=x<s['x1'] and s['y']==y]
            if body is None:
                markers.append(dict(id=m['id'],profile=profile,feetPx=[x,y],support=support,clearancePass=None,warning='ACTOR_PROFILE_REQUIRED'));continue
            ceilings=[y-s['y']-s['thicknessPx'] for s in tops if s['x0']<x+body['widthPx']/2 and s['x1']>x-body['widthPx']/2 and s['y']<y]
            clear=min(ceilings) if ceilings else None
            markers.append(dict(id=m['id'],profile=profile,feetPx=[x,y],support=support,availableHeightPx=clear,requiredHeightPx=body['heightPx']+body.get('headroomPx',0),clearancePass=clear is None or clear>=body['heightPx']+body.get('headroomPx',0)))
    summary={}
    for route in sorted({p['route'] for p in links}):
        rows=[p for p in links if p['route']==route];summary[route]=dict(role=roles.get(route,'UNCLASSIFIED'),upwardLinks=sum(p['signedRisePx']>0 for p in rows),maxRisePx=max([0]+[p['signedRisePx'] for p in rows]),maxHorizontalPx=max([0]+[p['horizontalPx'] for p in rows]),warnings=sum(bool(p['flags']) for p in rows))
    return dict(schema='huyen-lo-terrain-height-audit-v1',status='STATIC_AUDIT_REQUIRES_UNITY_AND_USER_REVIEW',ppu=ppu,surfaceCount=len(tops),surfaces=tops,profiles=profiles,measuredJumpPx=dict(shortSingle=single,twoBeat=two),links=links,candidates=candidates,markers=markers,routeSummary=summary,limitations=['Vertical envelope is not horizontal reach or clearance proof.','Overlapping-X pairs are not automatic routes or solid ceilings.','Ground mob patrol needs continuous same-height support; player Jump/Fall does not prove mob navigation.','Boss hitbox/telegraph and PvP court require their own authored reviews.'])


def save(report,path,layout_path):
    report=dict(report,layoutPath=str(layout_path),layoutSha256=hashlib.sha256(Path(layout_path).read_bytes()).hexdigest())
    Path(path).parent.mkdir(parents=True,exist_ok=True);Path(path).write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n')
    lines=['id,role,dx_px,rise_px,rise_u,flags']
    for q in report['links']:lines.append(','.join(map(str,[q['id'],q['role'],q['horizontalPx'],q['signedRisePx'],q['signedRiseU'],';'.join(q['flags'])])))
    Path(path).with_suffix('.csv').write_text('\n'.join(lines)+'\n');return report


def overlay(image,report):
    image=image.copy();d=ImageDraw.Draw(image)
    for s in report['surfaces']:
        d.line((s['x0'],s['y'],s['x1']-1,s['y']),fill='#5fd8be',width=4)
    for p in report['links']:
        if p['signedRisePx']>0:
            color='#fa9270' if p['flags'] else '#ebcc78';d.line([tuple(p['aPx']),tuple(p['bPx'])],fill=color,width=4)
    return image


if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('--layout',type=Path,required=True);p.add_argument('--roles',type=Path);p.add_argument('--output',type=Path,required=True);p.add_argument('--panorama',type=Path)
    a=p.parse_args();l=json.loads(a.layout.read_text());r=audit(l,json.loads(a.roles.read_text()) if a.roles else None);save(r,a.output,a.layout)
    if a.panorama:overlay(Image.open(a.panorama).convert('RGBA'),r).save(a.output.with_suffix('.png'))
    print(json.dumps(dict(surfaces=r['surfaceCount'],links=len(r['links']),status=r['status'])))
