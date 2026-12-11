import unittest,json,hashlib
from pathlib import Path
import export_map08 as e
class Map08Tests(unittest.TestCase):
 def test_locked_approved_v1_and_exact_render(self):
  e.guard();d=e.read(e.OUTPUT/'assembly.json');self.assertEqual('luan-vo-dai-approved-v1',d['artworkVersion']);self.assertEqual(e.read(e.PACKAGE/'approval.json')['panorama_rgba_sha256'],e.shared.sha(e.shared.reconstruct(d).tobytes()));self.assertEqual(98,len(d['commands']));self.assertEqual([],d['referenceActors'])
 def test_exact_flat_geometry_no_new_mechanics(self):
  p=e.read(e.OUTPUT/'physics.json');d=e.read(e.PACKAGE/'layout.json');self.assertEqual([q['rect_px'] for q in d['solid_regions']],[q['rect'] for q in p['solids']]);self.assertEqual([],p['oneWays']);self.assertIsNone(p['water']);self.assertEqual(2,len(p['routes']));self.assertEqual([2880,1440,96],[p['width'],p['height'],p['ppu']])
 def test_spawns_and_legacy_anchor_not_new_pvp(self):
  p=e.read(e.OUTPUT/'spatial.json');self.assertEqual([],p['npcs']);self.assertEqual([],p['mobs']);self.assertEqual([],p['exits']);self.assertEqual([],p['props']);self.assertEqual('anchor_lvd',p['safeAnchor']['id']);self.assertEqual([3.5,4.5],p['safeAnchor']['local']);self.assertEqual([10.5,4.5],p['spawn']['local']);self.assertEqual(9,p['matchSpawns'][1]['local'][0]-p['matchSpawns'][0]['local'][0]);self.assertTrue(all(not q['runtimeConsumer'] for q in p['matchSpawns']))
 def test_all_eight_sources_and_previous_source_bytes(self):
  d=e.read(e.ROOT/'art-source/map-integration/zone-sources.json');self.assertEqual(8,len(d['zones']));self.assertEqual('NsoMatrix',d['defaultSource']);self.assertEqual(e.VERSION,next(q['artworkVersion'] for q in d['zones'] if q['zoneId']=='mock_luanvodai'))
 def test_export_dependencies_match(self):
  for name in ['assembly','spatial']:
   for p,h in e.read(e.OUTPUT/(name+'.json'))['sourceLocks'].items():self.assertEqual(h,e.shared.sha((e.ROOT/p).read_bytes()),p)
if __name__=='__main__':unittest.main()
