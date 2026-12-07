import copy,json,unittest
from pathlib import Path
from PIL import Image
import build_map02_height_preview as preview
import terrain_height_audit as audit

class HeightPreviewTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):cls.data,cls.old,cls.proposal,_=preview.prepare()
    def test_locked_base_and_native_modules_unchanged(self):
        preview.validate(self.data)
        self.assertEqual(self.data['layout']['dimensions'],self.old['dimensions'])
        self.assertEqual(self.data['scene']['assemblies'],preview.read(preview.academy.PACKAGE/'scene.json')['assemblies'])
    def test_surface_geometry_markers_and_colliders_share_source(self):
        l=self.data['layout'];d=preview.read(preview.EXPORT/'physics.json')
        self.assertEqual([p['rect_px'] for p in l['solid_regions']],[p['rect'] for p in d['solids']])
        self.assertEqual([p['geometry']['y_px'] for p in l['overlap_surfaces']],[p['y'] for p in d['oneWays'][:12]])
        for key in ['npc_markers','dummy_placements','spawns']:
            for p in l[key]:self.assertEqual(p['feet_px'],next(s['feet'] for s in d['samples'] if s['id']==p['id']))
        self.assertTrue(all(not p['allowDropThrough'] for p in d['oneWays']))
    def test_height_reduction_comfort_and_closed_soil(self):
        l=self.data['layout'];self.assertEqual([p['lower_y_px']-min(s['y_px'] for s in p['upper_profile']) for p in l['overlap_regions']],[288,288])
        r=audit.audit(l,self.proposal['route_roles'],self.proposal['actor_profiles'])
        self.assertTrue(all(m['support'] and m['clearancePass'] for m in r['markers']))
        self.assertTrue(all(p['signedRisePx']<=144 for p in r['links'] if p['role']=='quest_main'))
        before=audit.audit(self.old,self.proposal['route_roles'],self.proposal['actor_profiles'])
        self.assertLess(r['routeSummary']['q2_outbound']['upwardLinks'],before['routeSummary']['q2_outbound']['upwardLinks'])
        for layer in l['visual_layers']:
            self.assertTrue(all(p['xy_px'][1]==1944 for p in layer['tiles'] if p['tile'].startswith('earth_bottom_')))
        self.assertEqual(next(s['y_px'] for s in l['surfaces'] if s['id']=='HV_GROUND_04'),1440)
    def test_audit_does_not_infer_routes_or_accept_missing_profiles(self):
        l=copy.deepcopy(self.data['layout']);r=audit.audit(l)
        self.assertTrue(all(p['role']=='UNCLASSIFIED' for p in r['links']))
        self.assertTrue(all(m['clearancePass'] is None for m in r['markers'] if m['profile'] in ['npc','dummy']))
        l['route_links'][0]['b_px'][1]=l['route_links'][0]['a_px'][1]-300;r=audit.audit(l)
        self.assertIn('ABOVE_MEASURED_TWO_BEAT_VERTICAL_ENVELOPE',r['links'][0]['flags'])
    def test_audit_flags_a_descent_without_leaving_upper_edge(self):
        l=copy.deepcopy(self.data['layout']);l['route_links']=[dict(id='invalid_return',route='test',a_px=[2340,1368],b_px=[2412,1512],action='fall')]
        r=audit.audit(l,{'test':'training_access'})
        self.assertIn('FALL_TARGET_UNDER_CONTINUOUS_SUPPORT_REQUIRES_EDGE_EXIT',r['links'][0]['flags'])
    def test_reference_environment_parity_and_preview_checksum(self):preview.build(verify=True)
    def test_all_remaining_maps_scan_without_artwork_writes(self):
        for name in ['suong-hoa-nguyen','truc-anh-lam','bach-van-nhai','xich-nham-coc','co-an-cam-dia','luan-vo-dai']:
            path=preview.ex.ROOT/'art/maps'/name/'layout.json';raw=path.read_bytes();r=audit.audit(json.loads(raw))
            self.assertGreater(r['surfaceCount'],0);self.assertEqual(raw,path.read_bytes())
