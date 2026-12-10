"""V2 pacing, topology, module provenance and unchanged gameplay proposal contracts."""
import unittest
import export_map05_v2 as e
class Map05V2Tests(unittest.TestCase):
 def test_authored_pacing_has_long_rests_and_one_dominant_waterfall(self):
  c=e.read(e.PREVIEW/'layout-comparison.json');v=c['height-v2'];old=c['height-v1']
  self.assertLess(v['mainTotalVariationPx'],old['mainTotalVariationPx']);self.assertLess(v['mainForwardClimbs'],old['mainForwardClimbs']);self.assertGreater(v['flatRunsAtLeast12u'],old['flatRunsAtLeast12u']);self.assertEqual(0,v['mainAboveShortJump']);self.assertGreater(v['highestTerrainByClusterPx']['waterfall'],v['highestTerrainByClusterPx']['west']);self.assertGreater(v['highestTerrainByClusterPx']['waterfall'],v['highestTerrainByClusterPx']['pine_and_pass'])
 def test_geometry_and_directed_routes_have_explicit_support(self):
  d=e.read(e.PREVIEW/'layout.json');p=e.read(e.OUT/'physics.json');a=e.read(e.OUT/'height-audit.json');self.assertEqual(3,len(d['overlap_regions']));self.assertIsNone(p['water']);self.assertTrue(all(not q['allowDropThrough'] for q in p['oneWays']));self.assertEqual(10,len(p['routes']));self.assertTrue(all(not q['flags'] for q in a['links']))
  for route in d['routes'].values():
   for x,y in route:self.assertTrue(any(q['x_span_px'][0]<=x<q['x_span_px'][1] and q['y_px']==y for q in d['surfaces']),(x,y))
  self.assertEqual(e.read(e.base.PACKAGE/'layout.json')['water'],d['water'])
 def test_module_tape_matches_each_v2_source_phase_and_locks(self):
  d=e.read(e.OUT/'assembly.json');self.assertEqual(.18,d['frameSeconds']);self.assertEqual([],d['referenceActors']);self.assertTrue(any(p['frameAssets'] for p in d['commands']))
  for p in d['assets']:self.assertNotIn('panorama',p['path']);self.assertNotEqual([17280,4032],[p['width'],p['height']])
  for phase in range(4):self.assertEqual(d['phaseRgbaSha256'][phase],e.base.shared.sha(e.base.shared.reconstruct(d,phase).tobytes()))
  for p in d['locks']:self.assertEqual(p['sha256'],e.base.shared.sha((e.ROOT/p['path']).read_bytes()),p['path'])
  self.assertGreater(len(e.base.guard()),130)
 def test_25_slots_and_spatial_policy_are_preserved(self):
  m=e.read(e.PREVIEW/'mob-placement.json');source=e.read(e.ROOT/'art-source/map-integration/inputs/map05-existing-roster.json');self.assertEqual({'arena-134':13,'arena-222':12},m['counts']);self.assertEqual(25,len(m['mobs']))
  for p in m['mobs']:
   old=source['mobs'][p['slot']];self.assertEqual((old['id'],old['group'],old['level'],old['fixedAppearance'],old['linhBien']),(p['definition'],p['legacySpawnGroup'],p['level'],p['fixedAppearance'],p['linhBien']));self.assertTrue(p['clearancePx'] is None or p['clearancePx']>=0);self.assertGreaterEqual(p['minimumNeighborSpacingPx'],150 if p['flying'] else 208)
  self.assertEqual((8,'Q8'),(m['spatial']['exits'][1]['requiredLevel'],m['spatial']['exits'][1]['requiredQuestId']));self.assertFalse(m['spatial']['productionApplied']);self.assertEqual('SealPlacement_2',m['spatial']['props'][0]['id'])
if __name__=='__main__':unittest.main()
