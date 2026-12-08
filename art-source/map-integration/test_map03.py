"""Map03 integration contract tests, without modifying approved source data."""
import json,unittest,hashlib
from pathlib import Path
from PIL import Image,ImageChops
import export_map03 as e
import map03_height as h
ROOT=e.ROOT
class Map03Tests(unittest.TestCase):
    def test_source_approval_and_exact_module_locks(self):
        self.assertGreater(len(e.guard()),30)
        for folder in [e.OUTPUT]:
            for name in ['assembly.json','reference.json','physics.json']:
                doc=e.read(folder/name)
                for lock in doc['locks']:self.assertEqual(lock['sha256'],e.shared.sha((ROOT/lock['path']).read_bytes()),lock['path'])
    def test_both_roles_four_frames_losslessly_reconstruct(self):
        for folder in [e.OUTPUT]:
            for role,file in [('reference','reference.json'),('environment','assembly.json')]:
                d=e.read(folder/file);self.assertEqual(4,d['frameCount']);self.assertEqual(18 if role=='reference' else 0,len(d['referenceActors']))
                for phase in range(4):
                    self.assertEqual(d['phaseRgbaSha256'][phase],e.shared.sha(e.shared.reconstruct(d,phase).tobytes()))
    def test_no_panorama_input_or_monolithic_map_sprite(self):
        for f in [e.OUTPUT]:
            d=e.read(f/'assembly.json')
            for asset in d['assets']:
                self.assertNotIn('panorama',asset['path']);self.assertNotEqual((13248,2016),(asset['width'],asset['height']))
                self.assertTrue((ROOT/asset['path']).is_file())
            self.assertGreater(len(d['commands']),2000)
    def test_preview_keeps_ground_and_lower_contact_closed(self):
        old=e.read(e.SOURCE/'approvals/layout-v1.json');new=e.read(e.PREVIEW/'layout.json')
        self.assertEqual(old['solid_regions'],new['solid_regions']);self.assertEqual(old['exits'],new['exits'])
        for a,b in zip(old['visual_layers'],new['visual_layers']):
            if not a['id'].endswith('_upper'):self.assertEqual(a,b)
            else:
                columns={}
                for tile in b['tiles']:columns.setdefault(tile['xy_px'][0],[]).append(tile['xy_px'][1])
                for ys in columns.values():self.assertEqual(list(range(min(ys),2016,72)),sorted(ys))
        for a,b in zip(old['surfaces'],new['surfaces']):self.assertEqual(a['y_px']+h.DELTA.get(a['id'],0),b['y_px'])
    def test_modules_translate_without_resize_and_markers_follow(self):
        old=e.read(e.SOURCE/'approvals/scene-v1.json');new=e.read(e.PREVIEW/'scene.json')
        for a,b in zip(old['placements'],new['placements']):
            self.assertEqual(a['asset'],b['asset']);self.assertEqual(a['xy_px'][0],b['xy_px'][0]);self.assertIn(b['xy_px'][1]-a['xy_px'][1],[0,72,144])
            if a['group']!='surface_props':self.assertEqual(a,b)
        self.assertEqual(old['asset_catalog'],new['asset_catalog'])
        a=e.read(e.SOURCE/'approvals/layout-v1.json');b=e.read(e.PREVIEW/'layout.json')
        self.assertEqual(len(a['mob_placements']),len(b['mob_placements']))
        for p,q in zip(a['mob_placements'],b['mob_placements']):
            s=next(x for x in a['surfaces'] if x['id']==p['surface_id']);self.assertEqual([p['feet_px'][0],p['feet_px'][1]+h.DELTA.get(s['id'],0)],q['feet_px'])
    def test_height_routes_are_classified_and_under_comfort_target(self):
        report=e.read(e.PREVIEW/'exports/height-audit.json')
        self.assertEqual(27,report['surfaceCount'])
        self.assertTrue(all(x['maxRisePx']<=144 and x['warnings']==0 for x in report['routeSummary'].values()))
        self.assertTrue(all(m['clearancePass'] for m in report['markers']))
        for r in e.read(e.PREVIEW/'layout.json')['overlap_regions']:
            s=next(p for p in r['upper_profile'] if p['x_span_px'][0]<=r['sample_x']<p['x_span_px'][1]);self.assertEqual(288,r['lower_y_px']-s['y_px'])
    def test_two_mob_options_keep_actual_identity_and_source_count(self):
        d=e.read(e.PREVIEW/'mob-placement-options.json');self.assertEqual({'53':14,'178':11},d['gameplayCurrent']['counts']);self.assertEqual({'53':6,'178':12},d['artworkProposal']['counts'])
        roster=e.read(e.PREVIEW/'gameplay-roster.json');self.assertEqual(sorted(p['slot'] for p in roster),sorted(p['slot'] for p in d['gameplayCurrent']['slots']))
        self.assertTrue(all(p['sameHeightWalkSupport'] for option in ['gameplayCurrent','artworkProposal'] for p in d[option]['slots']))
        zones=e.read(ROOT/'art-source/map-integration/zone-sources.json')['zones'];self.assertIn('mock_suonghoa',[p['zoneId'] for p in zones])
    def test_promoted_geometry_matches_accepted_preview_and_mob_bindings_keep_identity(self):
        official=e.read(e.PACKAGE/'layout.json');preview=e.read(e.PREVIEW/'layout.json')
        for key in ['surfaces','overlap_surfaces','solid_regions','visual_layers','spawns','quest_markers','routes']:self.assertEqual(official[key],preview[key],key)
        self.assertEqual((e.PACKAGE/'review/panorama.png').read_bytes(),(e.PREVIEW/'review/panorama.png').read_bytes())
        approval=e.read(e.PACKAGE/'approval.json')
        for key,h in approval['history_sha256'].items():self.assertEqual(e.shared.sha((ROOT/key).read_bytes()),h)
        spatial=e.read(e.OUTPUT/'spatial.json');source=e.read(ROOT/'art-source/map-integration/inputs/map03-existing-roster.json')
        self.assertEqual(25,len(spatial['mobs']));self.assertEqual(list(range(25)),[p['slot'] for p in spatial['mobs']])
        for p in spatial['mobs']:
            old=source['mobs'][p['slot']];self.assertEqual(old['id'],p['expectedDefinitionId']);self.assertEqual(old['level'],p['expectedLevel']);self.assertEqual(old['group'],p['legacySpawnGroup'])
            self.assertTrue(p['walkLocal'][0]<=p['local'][0]<=p['walkLocal'][1]);self.assertTrue(p['walkLocal'][0]<=p['expectedPatrolLocal'][0]<=p['expectedPatrolLocal'][1]<=p['walkLocal'][1])
        self.assertEqual([1,5],[p['requiredLevel'] for p in spatial['exits']]);self.assertEqual(['','Q6'],[p['requiredQuestId'] for p in spatial['exits']])
        for path,h in spatial['sourceLocks'].items():self.assertEqual(e.shared.sha((ROOT/path).read_bytes()),h)
if __name__=='__main__':unittest.main()
