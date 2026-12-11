"""V2 source/export/physics regressions; static proofs do not replace Unity traversal."""
import unittest,json,hashlib
from pathlib import Path
from PIL import Image
import export_map07 as base
from map07_v2_layout import PREVIEW,LANES
import export_map07_v2 as exporter

class V2Tests(unittest.TestCase):
 @classmethod
 def setUpClass(cls):cls.d=base.read(PREVIEW/'layout.json');cls.p=base.read(PREVIEW/'exports/physics.json');cls.s=base.read(PREVIEW/'scene.json')
 def test_approved_dependencies_unchanged(self):self.assertGreater(len(base.guard()),100)
 def test_v2_checksum_ledger(self):
  for line in (PREVIEW/'SHA256SUMS').read_text().splitlines():
   h,n=line.split('  ',1);self.assertEqual(h,hashlib.sha256((base.ROOT/n).read_bytes()).hexdigest(),n)
 def test_all_standing_floors_have_physics_or_exact_alias(self):
  physical={q['id']:q for q in self.p['solids']+self.p['oneWays']};self.assertEqual(37,len(self.d['surfaces']));self.assertEqual(36,len(physical))
  for s in self.d['surfaces']:
   self.assertIn(s.get('physicsAlias',s['id']),physical)
  self.assertTrue(all(not q['allowDropThrough'] for q in self.p['oneWays']))
 def test_main_route_contiguous_and_comfortable(self):
  rows=LANES['low'];self.assertEqual(0,rows[0][0]);self.assertEqual(189,rows[-1][1]);self.assertTrue(all(a[1]==b[0] for a,b in zip(rows,rows[1:])));self.assertTrue(all(abs(a[2]-b[2])<=1.5 for a,b in zip(rows,rows[1:])))
 def test_three_level_regions_have_real_clearance(self):
  self.assertEqual(4,len(self.d['overlap_regions']));three=[q for q in self.d['overlap_regions'] if len(q['levels'])==3];self.assertEqual(2,len(three))
  for q in three:
   ys=sorted(l['feet_px'][1] for l in q['levels']);self.assertTrue(all(b-a>=7.5*96 for a,b in zip(ys,ys[1:])))
 def test_three_end_to_end_alternatives_and_returns(self):
  self.assertEqual(6,len(self.d['routes']))
  for name in ['low','middle','high']:
   p=self.d['routes'][name];self.assertEqual(p[0],[58,2304]);self.assertEqual(p[-1],[18086,2520]);self.assertEqual(list(reversed(p)),self.d['routes'][name+'_return'])
 def test_boss_court_no_upper_platforms(self):
  self.assertEqual([13968,18144],self.d['boss']['floor_span_px']);self.assertEqual(2520,self.d['boss']['floor_y_px'])
  self.assertTrue(all(q['x1']<=145.5*96 for q in self.p['oneWays']))
 def test_assets_are_native_and_source_owned(self):
  for name,q in self.s['asset_catalog'].items():
   with Image.open(base.ROOT/q['path']) as im:self.assertEqual(list(im.size),q['size_px']);self.assertEqual('RGBA',im.mode)
  self.assertTrue(all(not p['asset'].startswith('NSO') for p in self.s['placements']))
  self.assertEqual(1,sum(p['asset']=='v2_seal_drum' for p in self.s['placements']))
 def test_actual_roster_and_tiers_preserved(self):
  p=base.read(PREVIEW/'mob-placement-proposal.json');b=base.read(base.ROOT/'art-source/map-integration/inputs/map07-existing-gameplay.json');self.assertEqual([q['actor'] for q in b['mobs']],[q['actor'] for q in p['rows']]);self.assertEqual({'low':6,'middle':10,'high':6},p['normalByTier']);self.assertEqual(23,len(p['rows']))
 def test_spatial_contract_retained(self):
  p=base.read(PREVIEW/'spatial-proposal.json');self.assertFalse(p['productionBinding']);self.assertIn('Lv17',p['q12']);self.assertIn('EdgeExit Lv1',p['returnRule'])
if __name__=='__main__':unittest.main()
