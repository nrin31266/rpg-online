"""Focused checks for white-matte extraction, anchors and passive target timelines."""
import importlib.util
from pathlib import Path
import unittest

from PIL import Image, ImageDraw, ImageChops, ImageFilter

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
        self.assertEqual([len(r['foreground_components']) for r in records],[1,4,5])
        self.assertTrue(all(n>0 for r in records for n in r['component_output_pixels']))
        self.assertEqual([im.size for im in sprites],[(200,132)]*3)
        self.assertEqual([im.getbbox()[3] for im in sprites[:2]],[128,128])
        self.assertEqual(records[2]['visual_offset_px'],[-24,-5])

    def test_actions_use_source_hit_clock_and_no_dummy_move_or_attack(self):
        study,mob = builder.action_reference()
        for tick in range(builder.HALF):
            for name in ('move','attack-a','attack-b'):
                self.assertIsNone(study.sample(mob['actions'][name],tick,[0])[0])
        hits = [study.sample(mob['actions']['hit'],tick,[0]) for tick in range(builder.HALF)]
        self.assertEqual(hits[5],(1,255,True))
        self.assertEqual(hits[6],(1,255,True))
        self.assertEqual(hits[7],(0,255,False))
        self.assertEqual(hits[26],(0,255,True))
        self.assertEqual(mob['actions']['death']['poses'],[2])
        self.assertEqual(mob['actions']['death']['mode'],'ballistic')

    def test_density3_preserves_approved_size_palette_and_distinct_terminal_pose(self):
        sprites,_ = builder.extract()
        idle,hit,dead = sprites
        self.assertEqual(idle.getbbox()[3]-idle.getbbox()[1],124)
        self.assertLess(dead.getbbox()[3]-dead.getbbox()[1],124)
        self.assertNotEqual(hit.tobytes(),dead.tobytes())
        colors = {c[:3] for im in sprites for c in im.getdata() if c[3]}
        self.assertLessEqual(len(colors),256)
        self.assertEqual(idle.getpixel(builder.IMPACT)[3],255)
        red,green,blue,_ = idle.getpixel(builder.IMPACT)
        self.assertGreater(red,2*green)

    def test_native_outline_and_alpha_follow_the_player_pixel_rules(self):
        sprites,_ = builder.extract()
        for sprite in sprites:
            alpha = sprite.getchannel('A')
            self.assertEqual(set(alpha.getdata()),{0,255})
            edge = ImageChops.subtract(alpha,alpha.filter(ImageFilter.MinFilter(3)))
            pixels = [pixel for pixel,marked in zip(sprite.getdata(),edge.getdata()) if marked]
            self.assertTrue(pixels)
            self.assertEqual(set(pixels),{(20,20,26,255)})

    def test_fatal_contact_uses_death_instead_of_nonlethal_hit(self):
        for ranged in (False,True):
            first,fatal = builder.combat_sample(0,ranged)['contacts']
            self.assertEqual(builder.combat_sample(first,ranged)['pose'],1)
            self.assertEqual(builder.combat_sample(fatal,ranged)['pose'],2)
            self.assertTrue(all(builder.combat_sample(t,ranged)['pose']==2
                                for t in range(fatal,builder.COMBAT_HALF)))

    def test_death_moves_with_source_curve_and_keeps_the_simulation_root(self):
        study,_ = builder.action_reference()
        for ranged in (False,True):
            fatal = builder.combat_sample(0,ranged)['contacts'][1]
            for tick in range(builder.COMBAT_HALF):
                state = builder.combat_sample(tick,ranged)
                self.assertEqual(state['dummy_root'],[760 if ranged else 470,435])
                expected = study.death_offset(tick-fatal) if tick>=fatal else (0,0)
                self.assertEqual(state['visual_offset'],expected)
            offsets = [builder.combat_sample(t,ranged)['visual_offset']
                       for t in range(fatal,builder.COMBAT_HALF)]
            self.assertGreater(len(set(offsets)),10)
            self.assertLess(min(y for x,y in offsets),0)
            self.assertGreater(max(y for x,y in offsets),0)

    def test_combat_target_is_stationary_and_stays_broken(self):
        for ranged in (False,True):
            states = [builder.combat_sample(t,ranged) for t in range(builder.COMBAT_HALF)]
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
        for tick in range(builder.COMBAT_HALF):
            state = builder.combat_sample(tick,True)
            self.assertTrue(all(a<b for a,b in zip(state['release_ticks'],state['contacts'])))
            if state['pose']==2:
                self.assertTrue(all(r<tick for r in state['release_ticks']))

    def test_saved_outputs_and_timelines(self):
        builder.verify()


if __name__=='__main__': unittest.main()
