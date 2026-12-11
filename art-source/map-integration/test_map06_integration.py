"""Exact promotion and gameplay binding regression; no runtime claims from static data."""
import unittest
import promote_map06_v2 as p
class Map06IntegrationTests(unittest.TestCase):
    def test_accepted_geometry_and_module_graph_are_exact(self):
        for name in ['layout.json','scene.json']:self.assertEqual((p.PREVIEW/name).read_bytes(),(p.PACKAGE/name).read_bytes())
        old=p.read(p.PREVIEW/'exports/assembly.json');new=p.read(p.OUTPUT/'assembly.json')
        for key in ['commands','assets','operations','phaseRgbaSha256','frameCount','frameSeconds']:self.assertEqual(old[key],new[key],key)
        old=p.read(p.PREVIEW/'exports/physics.json');new=p.read(p.OUTPUT/'physics.json')
        for key in ['solids','oneWays','mergeCoplanarOneWays','water','cameraRect','samples','routes']:self.assertEqual(old[key],new[key],key)
    def test_history_dependency_locks_and_current_map_selection(self):
        a=p.read(p.PACKAGE/'approval.json');self.assertEqual('APPROVED_ARTWORK',a['status']);self.assertEqual('GAMEPLAY_APPROVED',a['runtime']);self.assertEqual('Người dùng',a['gameplay_approval']['reviewer'])
        for name,h in dict(a['input_sha256'],**a['history_sha256']).items():self.assertEqual(h,p.sha((p.ROOT/name).read_bytes()),name)
        for doc in ['assembly','spatial']:
            d=p.read(p.OUTPUT/(doc+'.json'));locks=d['sourceLocks']
            for name,h in locks.items():self.assertEqual(h,p.sha((p.ROOT/name).read_bytes()),name)
        z=p.read(p.ROOT/'art-source/map-integration/zone-sources.json');self.assertEqual(7,len(z['zones']));self.assertEqual(p.VERSION,next(s['artworkVersion'] for s in z['zones'] if s['zoneId']=='mock_xichnhamcoc'));self.assertEqual('co-an-cam-dia-approved-v2',next(s['artworkVersion'] for s in z['zones'] if s['zoneId']=='mock_coancamdia'))
    def test_original_actor_identity_and_world_policies_are_retained(self):
        old=p.read(p.ROOT/'art-source/map-integration/inputs/map06-existing-gameplay.json');s=p.read(p.OUTPUT/'spatial.json');self.assertEqual(22,len(s['mobs']));self.assertEqual([],s['npcs']);self.assertEqual([6,8.25],s['spawn']['local'])
        for m in s['mobs']:
            q=old['mobs'][m['slot']];self.assertEqual((q['id'],q['level'],q['group'],q['fixedAppearance'],q['linhBien']),(m['expectedDefinitionId'],m['expectedLevel'],m['legacySpawnGroup'],m['expectedFixedAppearance'],m['expectedLinhBien']));self.assertLessEqual(m['walkLocal'][0],m['patrolLocal'][0]);self.assertGreaterEqual(m['walkLocal'][1],m['patrolLocal'][1]);self.assertGreaterEqual(m['patrolLocal'][1]-m['patrolLocal'][0],1.5)
        self.assertEqual(['SealPlacement_3'],[x['id'] for x in s['props']]);self.assertEqual((15,'Q11'),(s['props'][0]['requiredLevel'],s['props'][0]['requiredQuestId']))
        for e in s['exits']:
            q=next(a for a in old['anchors'] if a['id']==e['id']);self.assertEqual((q['kind'],q['level'],q['quest'],q['destination'],q['arrival']),(e['kind'],e['requiredLevel'],e['requiredQuestId'],e['destinationZoneId'],e['destinationLocal']))
if __name__=='__main__':unittest.main()
