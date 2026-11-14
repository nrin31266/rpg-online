"""Focused checks for white-matte extraction, anchors and passive target timelines."""
import importlib.util
from pathlib import Path
import unittest

from PIL import Image, ImageDraw, ImageChops

spec = importlib.util.spec_from_file_location('hl0_builder',Path(__file__).with_name('build.py'))
builder = importlib.util.module_from_spec(spec)
spec.loader.exec_module(builder)


class DummyArtworkChecks(unittest.TestCase):
    def test_edge_connected_white_preserves_enclosed_white_highlight(self):
        source = Image.new('RGB',(40,40),'white')
        d = ImageDraw.Draw(source)
        d.rectangle((8,8,30,30),fill='#372a17')
        d.rectangle((14,14,24,24),fill='white')
        clean,_,_ = builder.remove_white(source)
        self.assertEqual(clean.getpixel((0,0)),(0,0,0,0))
        self.assertEqual(clean.getpixel((19,19)),(255,255,255,255))

    def test_detached_straw_survives_while_source_speck_is_recorded(self):
        source = Image.new('RGB',(50,40),'white')
        d = ImageDraw.Draw(source)
        d.rectangle((5,8,25,30),fill='#694219')
        d.rectangle((37,12,40,15),fill='#694219')
        d.point((46,33),fill='black')
        clean,record,_ = builder.remove_white(source)
        self.assertEqual(len(record['foreground_components']),2)
        self.assertEqual(clean.getpixel((38,13))[3],255)
        self.assertEqual(record['discarded_noise_pixels'],1)
        self.assertEqual(clean.getpixel((46,33))[3],0)

    def test_white_matte_edge_is_removed_without_blurring_interior(self):
        source = Image.new('RGB',(30,30),'white')
        d = ImageDraw.Draw(source)
        d.rectangle((6,6,23,23),fill='#cccccc')
        d.rectangle((7,7,22,22),fill='#222222')
        clean,record,_ = builder.remove_white(source)
        self.assertEqual(clean.getpixel((6,15))[3],0)
        self.assertEqual(clean.getpixel((15,15)),(34,34,34,255))
        self.assertGreater(record['edge_removed_pixels'],0)

    def test_real_extraction_preserves_every_source_island_and_post_anchor(self):
        sprites,records = builder.extract()
        self.assertEqual([len(r['foreground_components']) for r in records],[1,4,11])
        self.assertTrue(all(n>0 for r in records for n in r['component_output_pixels']))
        self.assertEqual([im.size for im in sprites],[(200,132)]*3)
        self.assertEqual([im.getbbox()[3] for im in sprites[:2]],[128,128])
        self.assertEqual(records[2]['visual_offset_px'],[-24,-5])

    def test_actions_are_passive_and_break_does_not_recover_within_a_review(self):
        for tick in range(builder.HALF):
            self.assertIsNone(builder.action_pose('Move',tick))
            self.assertIsNone(builder.action_pose('Attack',tick))
            self.assertEqual(builder.action_pose('Broken',tick),2)
        states = [builder.action_pose('Break',t) for t in range(builder.HALF)]
        self.assertEqual(states,sorted(states))
        hit = [builder.action_pose('Hit',t) for t in range(builder.HALF)]
        self.assertEqual((hit[0],hit[11],hit[-1]),(0,1,0))

    def test_combat_target_is_stationary_and_stays_broken(self):
        for ranged in (False,True):
            states = [builder.combat_sample(t,ranged) for t in range(builder.HALF)]
            self.assertEqual(len({tuple(s['dummy_root']) for s in states}),1)
            self.assertEqual([s['pose'] for s in states[-8:]],[2]*8)
            self.assertEqual(sum(s['contact'] for s in states),2)
            self.assertFalse(any('dummy_attack' in s for s in states))

    def test_melee_weapon_really_overlaps_the_target_at_contact(self):
        ref = builder.reference()
        actions,_,_,_,_ = builder.player_reference()
        source = actions[0][3]
        weapon = ref.compose(source,size=(1000,560),offset=(ref.ORIGIN[0]-400,ref.ORIGIN[1]-435),role='weapon-action')
        dummy = Image.open(builder.HERE/'sprites/0_hl_0.png').convert('RGBA')
        target = Image.new('RGBA',weapon.size)
        target.alpha_composite(dummy,(470-builder.GROUND[0],435-builder.GROUND[1]))
        overlap = ImageChops.multiply(weapon.getchannel('A'),target.getchannel('A'))
        self.assertIsNotNone(overlap.getbbox())

    def test_combat_arrow_releases_before_impact_and_no_shot_follows_break(self):
        for tick in range(builder.HALF):
            state = builder.combat_sample(tick,True)
            self.assertTrue(all(a<b for a,b in zip(state['release_ticks'],state['contacts'])))
            if state['pose']==2:
                self.assertTrue(all(r<tick for r in state['release_ticks']))

    def test_saved_outputs_and_timelines(self):
        builder.verify()


if __name__=='__main__': unittest.main()
