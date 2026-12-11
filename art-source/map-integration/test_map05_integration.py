"""Promotion selection, immutable accepted recipe and existing real gameplay bindings."""
import unittest
import promote_map05_v2 as p
class Map05IntegrationTests(unittest.TestCase):
 def test_exact_acceptance_and_module_graph(self):
  a=p.read(p.PACKAGE/'approval.json');self.assertEqual('APPROVED_ARTWORK',a['status']);self.assertEqual(p.VERSION,a['version'])
  for n in ['layout.json','scene.json']:self.assertEqual((p.PACKAGE/n).read_bytes(),(p.PREVIEW/n).read_bytes())
  old=p.read(p.PREVIEW/'exports/assembly.json');new=p.read(p.OUTPUT/'assembly.json')
  for k in ['commands','assets','operations','phaseRgbaSha256']:self.assertEqual(old[k],new[k])
  for q in new['locks']:self.assertEqual(q['sha256'],p.sha((p.ROOT/q['path']).read_bytes()),q['path'])
 def test_immutable_history_and_selected_sources(self):
  a=p.read(p.PACKAGE/'approval.json')
  for name,h in a['history_sha256'].items():self.assertEqual(h,p.sha((p.ROOT/name).read_bytes()),name)
  z=p.read(p.ROOT/'art-source/map-integration/zone-sources.json');self.assertEqual(6,len(z['zones']));self.assertEqual('NsoMatrix',z['defaultSource']);self.assertEqual(p.VERSION,next(s['artworkVersion'] for s in z['zones'] if s['zoneId']=='mock_bachvannhai'))
  self.assertEqual('xich-nham-coc-approved-v2',next(s['artworkVersion'] for s in z['zones'] if s['zoneId']=='mock_xichnhamcoc'))
 def test_actual_actor_mapping_and_policy(self):
  s=p.read(p.OUTPUT/'spatial.json');old=p.read(p.ROOT/'art-source/map-integration/inputs/map05-existing-roster.json');self.assertEqual(25,len(s['mobs']));self.assertEqual([],s['npcs'])
  for m in s['mobs']:
   q=old['mobs'][m['slot']];self.assertEqual((q['id'],q['level'],q['group'],q['fixedAppearance'],q['linhBien']),(m['expectedDefinitionId'],m['expectedLevel'],m['legacySpawnGroup'],m['expectedFixedAppearance'],m['expectedLinhBien']))
  for name,h in s['sourceLocks'].items():self.assertEqual(h,p.sha((p.ROOT/name).read_bytes()),name)
  self.assertEqual('SealPlacement_2',s['props'][0]['id']);self.assertEqual((8,'Q8'),(s['exits'][1]['requiredLevel'],s['exits'][1]['requiredQuestId']))
if __name__=='__main__':unittest.main()
