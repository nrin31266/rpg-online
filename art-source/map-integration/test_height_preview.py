"""Height V1 promotion must preserve the exact user-approved preview."""
import json
import unittest
from pathlib import Path
import export_map as ex
from export_physics import physics_data
from export_spatial import export as spatial_export


class HeightV1Tests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.builder=ex.approved_builder();cls.data=cls.builder.load()
        cls.preview=Path(__file__).parent/'previews/map01-height-v1'

    def test_panorama_bytes_and_all_four_pixel_hashes_match_approved_preview(self):
        self.assertEqual((ex.PACKAGE/'review/panorama.png').read_bytes(),(self.preview/'review/proposed-panorama.png').read_bytes())
        record=json.loads((ex.SOURCE/'approvals/height-v1-change.json').read_text())
        self.assertEqual([ex.sha(self.builder.render(self.data,phase=f).tobytes()) for f in range(4)],record['pixel_hashes'])

    def test_approval_sources_history_and_six_heights(self):
        ex.approval_guard();a=self.builder.approval_guard();self.assertEqual(a['version'],'van-khe-thon-approved-v2')
        self.assertEqual(ex.sha((ex.ROOT/a['previous_approval']['path']).read_bytes()),a['previous_approval']['sha256'])
        old=json.loads((self.preview/'layout.json').read_text());live=self.data[0]
        for k in ['visual_layers','solid_regions','overlap_surfaces','npc_markers','spawns','exits']:
            self.assertEqual(live[k],old[k],k)

    def test_official_module_sources_are_independent_of_preview(self):
        for cat in [self.data[0]['tile_catalog'],self.data[1]['asset_catalog'],self.data[1]['terrain_modules']]:
            for rec in cat.values():self.assertNotIn('/previews/',rec['path'])
        self.assertNotIn('preview_proposal',self.data[1])

    def test_physics_export_uses_new_ground_and_existing_recipe(self):
        raw=json.loads((ex.OUTPUT/'physics.json').read_text())
        self.assertEqual(raw,physics_data(self.data[0],self.data[2],raw['layoutHash'],raw['bridgeHash']))

    def test_spatial_data_preserves_ids_conditions_and_safe_arrival_clearance(self):
        d=spatial_export();self.assertEqual({n['id'] for n in d['npcs']},{'LamBa','YenThao','BachLuyen','MocAn','HaoVu'})
        self.assertEqual({e['id'] for e in d['exits']},{'exit_vk_to_ttv','exit_vk_to_shn'})
        for e in d['exits']:
            self.assertEqual(e['requiredLevel'],1);self.assertEqual(e['requiredQuestId'],'')
            self.assertGreater(abs(e['returnArrivalLocal'][0]-e['local'][0]),.42+.325)
            self.assertGreater(abs(e['destinationLocal'][0]-e['returnTriggerLocal'][0]),.42+.325)
        self.assertEqual(d['safeAnchor']['id'],'anchor_vankhe');self.assertEqual(d['spawn']['local'],[32.25,6.75])

    def test_spatial_export_does_not_lock_its_generated_scene_consumer(self):
        data=spatial_export()
        self.assertNotIn('apps/client-unity/Assets/Gameplay/Scenes/CombatArena.unity',data['sourceLocks'])
        self.assertIn('art/maps/van-khe-thon/approval.json',data['sourceLocks'])
        self.assertIn('apps/client-unity/Assets/Gameplay/Runtime/Simulation/WorldInteractableSession.cs',data['sourceLocks'])

    def test_marker_ground_support_and_no_solid_head_intersection(self):
        l=self.data[0]
        for p in l['npc_markers']+l['spawns']:
            x,y=p['feet_px'];body=self.builder.r.body_rect(self.data[-2],self.data[-1],[x,y])
            self.assertTrue(any(s['y_px']==y and s['x_span_px'][0]<=x<s['x_span_px'][1] for s in l['surfaces']))
            self.assertTrue(self.builder.clear(l,body))


if __name__=='__main__':unittest.main()
