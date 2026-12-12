"""Map07 review preserves approved source, real roster and spatial/gameplay boundaries."""
import unittest,json
from pathlib import Path
import export_map07 as base
from export_map07_height import PREVIEW
class Map07ReviewTests(unittest.TestCase):
 def test_original_approval_and_dependencies(self):
  self.assertGreater(len(base.guard()),100)
  a=base.read(base.PACKAGE/'approval.json');self.assertEqual(a['version'],'co-an-cam-dia-approved-v1');self.assertEqual(a['status'],'APPROVED_ARTWORK')
 def test_main_and_boss_floor_immutable(self):
  old=base.read(base.PACKAGE/'layout.json');new=base.read(PREVIEW/'layout.json')
  self.assertEqual(old['solid_regions'],new['solid_regions'])
  self.assertEqual([p for p in old['surfaces'] if p['id'].startswith('lower_ruins.')],[p for p in new['surfaces'] if p['id'].startswith('lower_ruins.')])
  self.assertEqual(new['boss']['floor_span_px'],[13968,18144]);self.assertEqual(new['boss']['floor_y_px'],2520)
 def test_two_opaque_overlap_profiles(self):
  d=base.read(PREVIEW/'layout.json');self.assertEqual(2,len(d['overlap_regions']));self.assertEqual(15,len(d['overlap_surfaces']))
  self.assertEqual(28,len(d['surfaces']));self.assertTrue(all(not q['collision']['allow_dropthrough'] for q in d['overlap_surfaces']))
  self.assertEqual([360,432],[q['lower_y_px']-q['upper_y_px'] for q in d['overlap_regions']])
 def test_art_modules_stay_native_and_bonded(self):
  a=base.read(base.PACKAGE/'scene.json');b=base.read(PREVIEW/'scene.json');self.assertEqual(55,len(b['asset_catalog']));self.assertEqual(112,len(b['placements']))
  for name,q in b['asset_catalog'].items():
   self.assertEqual(a['asset_catalog'][name]['size_px'],q['size_px'])
   if not name.startswith('rf_field_'):self.assertEqual(a['asset_catalog'][name],q)
  for p,q in zip(a['placements'],b['placements']):
   if p['assembly']=='left_court' and (p['group']=='architecture' or p['asset']=='p03_vine'):self.assertEqual(q['xy_px'],[p['xy_px'][0],p['xy_px'][1]+288])
 def test_roster_identity_and_walk_support(self):
  p=base.read(PREVIEW/'mob-placement-proposal.json');b=base.read(base.ROOT/'art-source/map-integration/inputs/map07-existing-gameplay.json')
  self.assertEqual(23,len(p['rows']));self.assertEqual([q['actor'] for q in b['mobs']],[q['actor'] for q in p['rows']])
  self.assertEqual(22,sum(q['id']=='arena-218' for q in p['rows']));self.assertEqual(1,sum(q['id']=='arena-141' for q in p['rows']))
  self.assertTrue(all(q['level']==20 for q in p['rows']));self.assertEqual([162.25,172.25],p['rows'][-1]['walk'])
 def test_routes_have_authored_returns_and_comfort_rises(self):
  d=base.read(PREVIEW/'layout.json');self.assertEqual(6,len(d['routes']))
  for name,points in d['routes'].items():
   self.assertTrue(name.endswith('_return') or name+'_return' in d['routes'])
   self.assertTrue(all(a[1]-b[1]<=144 for a,b in zip(points,points[1:])))
 def test_quest_and_gate_are_proposals_not_new_rules(self):
  p=base.read(PREVIEW/'spatial-proposal.json');self.assertEqual(17,p['q12']['level']);self.assertEqual('EdgeExit',p['returnExit']['kind']);self.assertEqual('',p['returnExit']['quest'])
  self.assertEqual('PROPOSAL_ONLY_NO_PRODUCTION_BINDING',p['status'])
if __name__=='__main__':unittest.main()
