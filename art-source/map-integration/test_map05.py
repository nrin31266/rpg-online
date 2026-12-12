"""Map05 review contracts: truthful source locks, module assembly and geometry-only preview."""
import json,unittest
from pathlib import Path
import export_map05 as e
import map05_height as h
class Map05Tests(unittest.TestCase):
    def test_approved_inputs_and_production_selection_are_unchanged(self):
        self.assertEqual('bach-van-nhai-approved-v1',e.read(e.PACKAGE/'approval.json')['version']);self.assertGreater(len(e.guard()),130)
        self.assertEqual('bach-van-nhai-approved-v2',next(q['artworkVersion'] for q in e.read(e.ROOT/'art-source/map-integration/zone-sources.json')['zones'] if q['zoneId']=='mock_bachvannhai'))
    def test_all_source_surfaces_and_both_link_directions_are_audited(self):
        for folder in [e.OUTPUT,e.PREVIEW/'exports']:
            r=e.read(folder/'height-audit.json');self.assertEqual(88,r['surfaceCount']);self.assertEqual(193,len(r['links']));self.assertTrue(all(p['role']!='UNCLASSIFIED' for p in r['links']))
            self.assertEqual(3,sum('FALL_TARGET_UNDER_CONTINUOUS_SUPPORT_REQUIRES_EDGE_EXIT' in p['flags'] for p in r['links']))
        r=e.read(e.PREVIEW/'exports/height-audit.json');self.assertTrue(all(p['signedRisePx']<=144 for p in r['links']))
    def test_selective_height_moves_preserve_water_and_native_pixels(self):
        a=e.read(e.PACKAGE/'layout.json');b=e.read(e.PREVIEW/'layout.json');self.assertEqual(a['dimensions'],b['dimensions']);self.assertEqual(a['water'],b['water']);self.assertEqual(3,len(b['overlap_regions']))
        for p,q in zip(a['surfaces'],b['surfaces']):self.assertEqual(h.DELTA.get(p['id'],0),q['y_px']-p['y_px'])
    def test_module_tapes_have_exact_phase_reconstruction_and_no_panorama_source(self):
        for folder in [e.OUTPUT,e.PREVIEW/'exports']:
            for role in ['assembly','reference']:
                d=e.read(folder/(role+'.json'));self.assertEqual(.18,d['frameSeconds']);self.assertEqual(4,d['frameCount']);self.assertEqual(6 if role=='reference' else 0,len(d['referenceActors']))
                self.assertTrue(any(p['frameAssets'] for p in d['commands']))
                for a in d['assets']:self.assertNotIn('panorama',a['path']);self.assertNotEqual([17280,4032],[a['width'],a['height']])
                for frame in range(4):self.assertEqual(d['phaseRgbaSha256'][frame],e.shared.sha(e.shared.reconstruct(d,frame).tobytes()))
                for lock in d['locks']:self.assertEqual(lock['sha256'],e.shared.sha((e.ROOT/lock['path']).read_bytes()),lock['path'])
    def test_physics_has_no_water_hazard_or_closed_overlap_body(self):
        d=e.read(e.PREVIEW/'exports/physics.json');self.assertIsNone(d['water']);self.assertEqual(39,len(d['solids']));self.assertEqual(49,len(d['oneWays']));self.assertTrue(all(not p['allowDropThrough'] for p in d['oneWays']));self.assertTrue(all(p['id'].startswith('base.') for p in d['solids']))
    def test_25_real_slots_and_spatial_policy_are_preserved(self):
        d=e.read(e.PREVIEW/'mob-placement.json');old=e.read(e.ROOT/'art-source/map-integration/inputs/map05-existing-roster.json');self.assertEqual({'arena-134':13,'arena-222':12},d['counts']);self.assertEqual(25,len(d['mobs']))
        for p in d['mobs']:
            s=old['mobs'][p['slot']];self.assertEqual((s['id'],s['level'],s['group']),(p['definition'],p['level'],p['legacySpawnGroup']));self.assertEqual(25,p['respawnSeconds']);self.assertTrue(p['clearancePx'] is None or p['clearancePx']>=0)
        self.assertEqual('SealPlacement_2',d['spatial']['props'][0]['id']);self.assertEqual(8,d['spatial']['exits'][1]['requiredLevel']);self.assertEqual('Q8',d['spatial']['exits'][1]['requiredQuestId']);self.assertFalse(d['spatial']['productionApplied'])
if __name__=='__main__':unittest.main()
