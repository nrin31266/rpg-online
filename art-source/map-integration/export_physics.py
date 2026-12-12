"""Map01 collision proposal -> Unity primitives; never infer geometry from PNGs."""
import json
from pathlib import Path
from export_map import ROOT, OUTPUT, approval_guard, sha, write_if_changed


def physics_data(layout, bridge, layout_hash, bridge_hash):
    solids = [dict(id=p['id'], rect=p['rect_px'], material=p['material']) for p in layout['solid_regions']]
    ids = {p['id']: p for p in solids}
    edges = []
    for p in layout['overlap_surfaces']:
        g, c = p['geometry'], p['collision']
        if c['kind'] == 'solid_rect':
            assert ids[c['id']]['rect'] == c['rect_px']
        elif c['kind'] == 'one_sided_horizontal_edge':
            assert not c['allow_dropthrough']
            edges.append(dict(id=c['id'], x0=g['x_min_px'], x1=g['x_max_px'], y=g['y_px'], allowDropThrough=False))
        else:
            raise ValueError(c['kind'])
    for p in bridge['add_solid_regions']:
        assert ids[p['id']]['rect'] == p['rect_px']
    assert layout['water']['trigger_rect_px'] == bridge['water']['trigger_rect_px']
    w, h = layout['dimensions']['native_px']
    samples = [dict(id=p['id'], feet=p['feet_px']) for p in layout['spawns'] + layout['npc_markers']]
    samples += [dict(id=q['id']+'_lower', feet=[q['sample_x'], q['lower']['y_px']]) for q in layout['overlap_regions']]
    samples += [dict(id=q['id']+'_upper', feet=[q['sample_x'], next(p['y_px'] for p in q['upper_profile'] if p['x_span_px'][0] <= q['sample_x'] < p['x_span_px'][1])]) for q in layout['overlap_regions']]
    samples += [dict(id=q['id']+'_entry_low',feet=q['access'][0]['b_px']) for q in layout['overlap_regions']]
    samples += [dict(id='bridge', feet=bridge['actor_feet_px']), dict(id='water_floor', feet=[sum(bridge['water']['x_span_px'])//2, bridge['water']['bottom_y_px']])]
    # Test-only navigation landmarks, all derived from source spans. No NPCs.
    samples += [dict(id='surface_'+p['id'], feet=[sum(p['x_span_px'])//2,p['y_px']]) for p in layout['surfaces']]
    if layout.get('artwork_version')=='van-khe-thon-approved-v2':
        shelf=next(p for p in layout['surfaces'] if p['id']=='shelf_step')
        low=next(p for p in layout['overlap_regions'] if p['id']=='OV_WAREHOUSE')['lower']
        samples.append(dict(id='warehouse_below_step',feet=[sum(shelf['x_span_px'])//2,low['y_px']]))
    data = dict(schema='huyen-lo-map01-physics-proposal-v1', width=w, height=h, ppu=96,
                layoutHash=layout_hash, bridgeHash=bridge_hash,
                solids=solids, oneWays=edges, water=dict(id='stream_water', rect=layout['water']['trigger_rect_px']),
                cameraRect=[0,0,w,h], samples=samples,
                boundaries=dict(thicknessUnits=.5, policy='review boundaries outside the declared canvas; no NSO sentinel crop'),
                runtimeStatus='REVIEW_PENDING; geometry is not proof of reachability')
    return data


def export():
    approval_guard()
    lp = ROOT / 'art/maps/van-khe-thon/layout.json'
    bp = ROOT / 'art-source/maps/forest-bridge-stream-01/recipe.json'
    layout, bridge = json.loads(lp.read_text()), json.loads(bp.read_text())
    data = physics_data(layout, bridge, sha(lp.read_bytes()), sha(bp.read_bytes()))
    write_if_changed(OUTPUT / 'physics.json', (json.dumps(data,ensure_ascii=False,indent=2)+'\n').encode())
    print(json.dumps(dict(solids=len(data['solids']),oneWays=len(data['oneWays']),waterTriggers=1,boundaryWalls=2,cameraBounds=1)))
    return data


if __name__ == '__main__':
    export()
