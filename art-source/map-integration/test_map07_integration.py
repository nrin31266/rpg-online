"""Approved Map07 source/pixel/geometry/roster boundary regressions."""
import unittest,json,hashlib
from pathlib import Path
from PIL import Image
import promote_map07_v2 as p
class Map07IntegrationTests(unittest.TestCase):
 def test_exact_approval_and_frozen_history(self):p.verify()
 def test_no_preview_dependency_in_canonical_runtime(self):
  d=p.read(p.OUTPUT/'assembly.json');self.assertEqual('co-an-cam-dia-approved-v2',d['artworkVersion'])
  for a in d['assets']:self.assertTrue(a['path'].startswith('art/maps/co-an-cam-dia-approved-v2/sprites/'))
  self.assertFalse(any('previews/' in q for q in d['sourceLocks']))
 def test_geometry_and_route_counts(self):
  d=p.read(p.PACKAGE/'layout.json');f=p.read(p.OUTPUT/'physics.json');self.assertEqual(37,len(d['surfaces']));self.assertEqual(4,len(d['overlap_regions']));self.assertEqual(2,len(d['bridges']));self.assertEqual(6,len(f['routes']));self.assertEqual(16,len(f['solids']));self.assertEqual(20,len(f['oneWays']));self.assertTrue(all(not q['allowDropThrough'] for q in f['oneWays']))
 def test_real_roster_identity_and_boss(self):
  old=p.read(p.ROOT/'art-source/map-integration/inputs/map07-existing-gameplay.json')['mobs'];new=p.read(p.OUTPUT/'spatial.json')['mobs'];self.assertEqual(23,len(new))
  for a,b in zip(old,new):
   self.assertEqual(a['id'],b['expectedDefinitionId']);self.assertEqual(a['level'],b['expectedLevel']);self.assertEqual(a['group'],b['legacySpawnGroup']);self.assertEqual(a['fixedAppearance'],b['expectedFixedAppearance'])
  self.assertEqual([167.25,15.75],new[-1]['local']);self.assertEqual([162.25,172.25],new[-1]['walkLocal']);self.assertEqual([162.25,172.25],new[-1]['patrolLocal'])
 def test_only_existing_gate_safe_and_no_props(self):
  d=p.read(p.OUTPUT/'spatial.json');self.assertEqual([],d['npcs']);self.assertEqual([],d['props']);self.assertEqual(1,len(d['exits']));e=d['exits'][0];self.assertEqual('EdgeExit',e['kind']);self.assertEqual(1,e['requiredLevel']);self.assertEqual('',e['requiredQuestId']);self.assertEqual([1.8,18],e['returnArrivalLocal']);self.assertEqual([4,18],d['spawn']['local']);self.assertEqual('anchor_coan',d['safeAnchor']['id'])
 def test_source_selection_preserves_other_six(self):
  s=p.read(p.ROOT/'art-source/map-integration/zone-sources.json')['zones'];self.assertEqual(7,len(s));self.assertEqual('co-an-cam-dia-approved-v2',next(q for q in s if q['zoneId']=='mock_coancamdia')['artworkVersion']);self.assertEqual('xich-nham-coc-approved-v2',next(q for q in s if q['zoneId']=='mock_xichnhamcoc')['artworkVersion'])
if __name__=='__main__':unittest.main()
