"""Map04 native module, physics and preview contract checks."""
import json,unittest
from pathlib import Path
import export_map04 as e
import map04_height as h
class Map04Tests(unittest.TestCase):
    def test_approved_guard_and_preview_separation(self):
        self.assertEqual('APPROVED_ARTWORK',e.read(e.PACKAGE/'approval.json')['status']);self.assertGreater(len(e.guard()),100)
        d=e.read(e.PREVIEW/'layout.json');self.assertEqual([20160,2592],d['dimensions']['native_px']);self.assertEqual(3,len(d['overlap_regions']))
        a=e.read(e.PACKAGE/'layout.json');self.assertEqual(a['exits'],d['exits']);self.assertEqual(3,len(d['bridge_routes']))
    def test_all_tapes_reconstruct_and_have_no_panorama_input(self):
        for out in [e.OUTPUT,e.PREVIEW/'exports']:
            for role in ['reference','assembly']:
                d=e.read(out/(role+'.json'));self.assertEqual(4,d['frameCount']);self.assertEqual(22 if role=='reference' else 0,len(d['referenceActors']))
                for p in d['assets']:
                    self.assertNotIn('panorama',p['path']);self.assertNotEqual((20160,2592),(p['width'],p['height']))
                for phase in range(4):self.assertEqual(d['phaseRgbaSha256'][phase],e.shared.sha(e.shared.reconstruct(d,phase).tobytes()))
    def test_preview_changes_are_selective_and_approved_geometry_not_written(self):
        a=e.read(e.SOURCE/'approvals/layout-v1.json');b=e.read(e.PACKAGE/'layout.json')
        for p,q in zip(a['surfaces'],b['surfaces']):self.assertEqual(h.DELTA.get(p['id'],0),q['y_px']-p['y_px'])
        self.assertEqual(a['dimensions'],b['dimensions']);self.assertEqual(a['water'],b['water'])
        report=e.read(e.PREVIEW/'exports/height-audit.json');self.assertTrue(all(p['maxRisePx']<=144 for p in report['routeSummary'].values()))
    def test_physics_visual_and_dropthrough_contract(self):
        d=e.read(e.PREVIEW/'layout.json');p=e.read(e.PREVIEW/'exports/physics.json');self.assertIsNone(p['water']);self.assertEqual(len(d['overlap_surfaces'])+len(d['structural_surfaces']),len(p['oneWays']));self.assertTrue(all(not q['allowDropThrough'] for q in p['oneWays']))
        for q in p['oneWays']:
            src=next(s for s in d['overlap_surfaces']+d['structural_surfaces'] if s['id']==q['id']);self.assertEqual(src['geometry']['y_px'],q['y'])
        for out in [e.PREVIEW/'exports']:
            for name in ['assembly','reference','physics']:
                for lock in e.read(out/(name+'.json'))['locks']:self.assertEqual(lock['sha256'],e.shared.sha((e.ROOT/lock['path']).read_bytes()),lock['path'])
    def test_existing_roster_and_real_quest_prop_have_production_bindings(self):
        d=e.read(e.PREVIEW/'mob-placement.json');source=e.read(e.ROOT/'art-source/map-integration/inputs/map04-existing-roster.json');self.assertEqual(24,len(d['mobs']));self.assertEqual({'arena-178':4,'arena-131':10,'arena-134':10},d['counts'])
        for p in d['mobs']:
            old=source['mobs'][p['slot']];self.assertEqual(old['id'],p['definition']);self.assertEqual(old['level'],p['level']);self.assertEqual(old['group'],p['legacySpawnGroup']);self.assertLessEqual(p['walkLocal'][0],p['local'][0]);self.assertGreaterEqual(p['walkLocal'][1],p['local'][0])
        self.assertEqual('Q11',d['props'][0]['requiredQuestId']);self.assertEqual('SealPlacement_1',e.read(e.OUTPUT/'spatial.json')['props'][0]['id']);self.assertIn('mock_trucanhlam',[p['zoneId'] for p in e.read(e.ROOT/'art-source/map-integration/zone-sources.json')['zones']])
if __name__=='__main__':unittest.main()
