"""Map02 adapter contract and Map01 isolation, no approved writes."""
import copy,json,unittest
from pathlib import Path
from PIL import Image,ImageChops
import export_map as shared
import export_map02 as adapter

class AcademyExportTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.ref=json.loads((adapter.OUTPUT/'reference.json').read_text());cls.env=json.loads((adapter.OUTPUT/'assembly.json').read_text());cls.physics=json.loads((adapter.OUTPUT/'physics.json').read_text())
    def test_approved_reference_exact_and_environment_no_actors(self):
        actual=shared.reconstruct(self.ref)
        with Image.open(adapter.PACKAGE/'review/panorama.png') as im:self.assertEqual(actual.tobytes(),im.convert('RGBA').tobytes())
        self.assertEqual(len(self.ref['referenceActors']),5);self.assertEqual(self.env['referenceActors'],[])
        actor_path=json.loads((adapter.PACKAGE/'scene.json').read_text())['dummy']['path']
        self.assertNotIn(actor_path,[x['path'] for x in self.env['assets']])
    def test_actor_exclusion_only_changes_approved_actor_bounds(self):
        ref=shared.reconstruct(self.ref);env=shared.reconstruct(self.env);scene=json.loads((adapter.PACKAGE/'scene.json').read_text());layout=json.loads((adapter.PACKAGE/'layout.json').read_text())
        from PIL import ImageDraw
        mask=Image.new('L',ref.size,0);d=ImageDraw.Draw(mask);w,h=scene['dummy']['size_px'];ax,ay=scene['dummy']['anchor_px']
        for p in layout['dummy_placements']:
            x,y=p['feet_px'];d.rectangle((x-ax,y-ay,x-ax+w-1,y-ay+h-1),fill=255)
        diff=ImageChops.difference(ref,env).convert('RGB');self.assertIsNone(ImageChops.multiply(diff,ImageChops.invert(mask).convert('RGB')).getbbox())
    def test_physics_follows_source_and_keeps_overlap_bodies_open(self):
        l=json.loads((adapter.PACKAGE/'layout.json').read_text());p=self.physics
        self.assertEqual([x['rect'] for x in p['solids']],[x['rect_px'] for x in l['solid_regions']]);self.assertEqual((p['width'],p['height'],p['ppu']),(6912,2016,96));self.assertEqual(len(p['oneWays']),13);self.assertIsNone(p['water']);self.assertTrue(p['mergeCoplanarOneWays'])
        self.assertTrue(all(not x['allowDropThrough'] for x in p['oneWays']));self.assertTrue(p['oneWays'][-1]['sourceRequestedDropThrough'])
    def test_sources_and_no_panorama_import(self):
        for doc in [self.ref,self.env]:
            for a in doc['assets']:
                self.assertNotIn('/review/',a['path']);self.assertLess(a['width']*a['height'],6912*2016)
            self.assertEqual(doc['frameCount'],1)
        self.assertTrue(adapter.guard().items() <= self.env['sourceLocks'].items())
        self.assertTrue(any(k.endswith('/height-audit.json') for k in self.env['sourceLocks']))
    def test_registration_preserves_approved_academy_and_eight_map_selection(self):
        d=json.loads((Path(__file__).parent/'zone-sources.json').read_text());self.assertEqual([x['zoneId'] for x in d['zones']],['mock_vankhe','mock_thanhtrucvien','mock_suonghoa','mock_trucanhlam','mock_bachvannhai','mock_xichnhamcoc','mock_coancamdia','mock_luanvodai']);self.assertEqual(d['reviews'][0]['zoneId'],'mock_thanhtrucvien')
    def test_spatial_counts_groups_and_native_coordinates(self):
        s=json.loads((adapter.OUTPUT/'spatial.json').read_text());self.assertEqual([n['id'] for n in s['npcs']],['PhongDu','DiepLam']);self.assertEqual(len(s['mobs']),5)
        from collections import Counter
        self.assertEqual(sorted(Counter(p['placementGroup'] for p in s['mobs']).values()),[2,3]);self.assertEqual(s['spawn']['local'],[68.625,8.25]);self.assertEqual(s['status'],'LOCAL_COMBATARENA_REVIEW_PENDING')
