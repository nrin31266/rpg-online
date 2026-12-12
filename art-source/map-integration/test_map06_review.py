"""Acceptance checks for the independent Map06 review, never production completion."""
import hashlib,json,unittest
from pathlib import Path
import export_map06 as base
P=base.ROOT/'art-source/map-integration/previews/map06-height-v1'
def read(p):return json.loads(p.read_text())
class Map06ReviewAcceptance(unittest.TestCase):
    def test_approved_source_ledger_is_unchanged(self):self.assertGreater(len(base.guard()),30)
    def test_artwork_is_module_only_without_qa_actors(self):
        for out in [base.OUTPUT,P/'exports']:
            d=read(out/'assembly.json');self.assertEqual((d['width'],d['height'],d['ppu']),(18432,3744,96));self.assertEqual(d['referenceActors'],[]);self.assertEqual(d['role'],'environment');self.assertEqual(d['frameCount'],1)
            self.assertTrue(all('panorama' not in p['path'] and 'MISSING' not in p['path'] for p in d['assets']))
            for lock in d['locks']:self.assertEqual(hashlib.sha256((base.ROOT/lock['path']).read_bytes()).hexdigest(),lock['sha256'],lock['path'])
    def test_every_explicit_floor_is_audited_without_new_hazard(self):
        p=read(P/'exports/physics.json');a=read(P/'exports/height-audit.json');d=read(P/'layout.json');self.assertEqual(len(p['solids']),11);self.assertEqual(len(p['oneWays']),48)
        self.assertEqual({q['id'] for q in d['solid_regions']},{identity for q in p['solids'] for identity in q['sourceSurfaceIds']})
        for q in a['surfaces']:
            self.assertTrue(any(s['rect'][0]<=q['x0'] and s['rect'][0]+s['rect'][2]>=q['x1'] and s['rect'][1]==q['y'] for s in p['solids']) or any(s['x0']==q['x0'] and s['x1']==q['x1'] and s['y']==q['y'] for s in p['oneWays']),q['id'])
        self.assertIsNone(p['water']);self.assertTrue(all(not q['allowDropThrough'] for q in p['oneWays']))
    def test_height_comfort_and_three_independent_overlaps(self):
        d=read(P/'layout.json');a=read(P/'exports/height-audit.json');self.assertEqual(len(d['overlap_regions']),3)
        for p in d['overlap_regions']:self.assertGreaterEqual(p['lower_y_px']-p['upper_y_px'],288)
        self.assertTrue(all(not p['flags'] for p in a['links']));self.assertEqual(len(d['routes']),8)
        m=read(P/'design-audit.json');self.assertLess(m['height-v1']['mainVariationU'],m['approved-v1']['mainVariationU']);self.assertLessEqual(m['height-v1']['maxMainRisePx'],144)
    def test_gate_has_walkable_safe_approach(self):
        d=read(P/'layout.json');s=read(P/'spatial-proposal.json');self.assertEqual(s['safeApproachU'],8.25)
        for x in range(round(s['gateSafeStartX']*96),round(s['gateX']*96),24):self.assertTrue(any(q['y_px']==2664 and q['x_span_px'][0]<=x<q['x_span_px'][1] for q in d['surfaces']))
    def test_actual_roster_identity_and_policies_are_preserved(self):
        old=read(base.ROOT/'art-source/map-integration/inputs/map06-existing-gameplay.json');new=read(P/'mob-placement.json');self.assertEqual(new['counts'],{'arena-222':9,'arena-203':13});self.assertEqual(len(new['mobs']),22)
        for a,b in zip(old['mobs'],new['mobs']):
            for k in ['slot','id','actor','definitionPath','level','group','flying','fixedAppearance','linhBien']:self.assertEqual(a[k],b[k],k)
            self.assertEqual(old['respawn'],b['respawnSeconds']);self.assertTrue(b['clearancePx'] is None or b['clearancePx']>=0);self.assertGreater(b['spacingPx'],b['bodyPx'][0]);self.assertLessEqual(b['walk'][0],min(b['patrol']));self.assertGreaterEqual(b['walk'][1],max(b['patrol']))
    def test_spatial_proposal_cannot_change_quest_or_portal_semantics(self):
        old=read(base.ROOT/'art-source/map-integration/inputs/map06-existing-gameplay.json');new=read(P/'spatial-proposal.json');self.assertFalse(new['productionApplied']);self.assertEqual(new['npcCount'],0)
        for a,b in zip(old['anchors'],new['anchors']):
            for k in a:self.assertEqual(a[k],b[k],(a['id'],k))
        self.assertEqual(sum(a['kind']=='QuestProp' for a in new['anchors']),1)
if __name__=='__main__':unittest.main()
