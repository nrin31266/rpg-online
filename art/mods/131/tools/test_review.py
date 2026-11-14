"""Regression checks for approved 131 artwork and its shared review timeline."""
import importlib.util
from pathlib import Path
import unittest
from unittest.mock import patch

from PIL import Image, ImageChops, ImageOps

spec = importlib.util.spec_from_file_location('hl131_review',Path(__file__).with_name('review.py'))
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)


class ArmoredBeastChecks(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.meta = r.load()
        cls.mob,cls.images,cls.origin = r.rig(cls.meta)
        cls.source = r.mob_study.load()['selection']['131']

    def test_source_hash_whole_sheet_and_native_reproduction(self):
        images,records=r.pipeline.extract(self.meta)
        self.assertEqual(len(images),3)
        self.assertEqual(records,self.meta['extraction'])
        for i,image in enumerate(images):
            with Image.open(r.HERE/f'sprites/131_hl_{i}.png') as actual:
                self.assertEqual(actual.convert('RGBA').tobytes(),image.tobytes())
        self.assertFalse((r.HERE/'sprites/131_hl_3.png').exists())

    def test_old_hit_and_palette_are_byte_identical(self):
        r.pipeline.assert_original(self.meta)
        path=r.HERE/'sprites/131_hl_2.png'
        original=r.ROOT/'art-source/work/mobs/131_hl/manifest.json'
        import json
        expected=json.loads(original.read_text())['assets']['131_hl_2']['sha256']
        self.assertEqual(r.sha(path),expected)

    def test_frames_preserve_native_scale(self):
        board=r.sheet(self.images,self.origin)
        self.assertEqual(board.size,(1230,220))
        self.assertEqual(self.images[0].getbbox()[3]-self.images[0].getbbox()[1],84)

    def test_five_non_death_actions_keep_nso131_sampler(self):
        for key in r.mob_study.ACTIONS[:-1]:
            for tick in range(48):
                self.assertEqual(r.mob_study.sample(self.mob['actions'][key],tick,[0]),
                                 r.mob_study.sample(self.source['actions'][key],tick,[0]),(key,tick))
        self.assertEqual(self.mob['actions']['move']['poses'],[1,1,0,0])
        self.assertEqual(self.mob['actions']['hit']['reaction_pose'],2)
        self.assertEqual(self.mob['actions']['attack-b']['mode'],'none')

    def test_normal_combat_keeps_source_phases_projectile_and_impact(self):
        binding = r.mob_study.load()['combat_probes']['bindings']['131']
        for ranged in (False,True):
            for tick in range(40):
                expected = r.mob_ranged.sample(self.source,binding,tick,ranged)
                actual = r.mob_ranged.sample(self.mob,self.meta['binding'],tick,ranged)
                expected.pop('lean');actual.pop('lean')
                self.assertEqual(actual,expected)
        self.assertEqual(self.meta['target_outfit'],'A7')
        self.assertEqual(self.meta['binding']['muzzle'],[53,-49])
        self.assertEqual(self.meta['binding']['lean'],0)







    def test_counter_arrow_uses_131_aim_and_impacts_exactly_at_fatal(self):
        path=r.counter_path('A7')
        self.assertEqual(len(path),6)
        last=path[-1];im=r.build.image_for(last)
        self.assertEqual((last['x']+im.width//2,last['y']+im.height//2),(324,402))
        self.assertEqual(r.DEATH_START-len(path),4)
        self.assertIsNone(r.lethal_state(9)[1])
        self.assertEqual(r.lethal_state(10)[1]['phase'],'death-start')
        self.assertEqual(r.lethal_state(57)[1]['phase'],'fall-out')
        with Image.open(r.HERE/'sprites/131_hl_0.png') as idle:
            self.assertEqual(idle.getpixel(r.COUNTER_AIM)[3],255)

    def test_counter_arrow_matches_original_integer_algorithm_with_131_aim(self):
        _,_,_,arrows,skills=r.actor_assets('A7')
        r.mob_study.load()
        entry=dict(skills[16]['stand'][4]);entry['adx']=-entry['adx']
        with patch.object(r.build,'target_aim',return_value=(324,402)):
            expected=r.build.arrow_path(entry,arrows[entry['arrowId']],131,300,435,origin=(800,435))
        self.assertEqual(r.counter_path('A7'),expected)

    def test_original_nso_gifs_decode_with_source_review_timing(self):
        for kind,total in (('actions',9600),('combat',8000)):
            with Image.open(r.ROOT/f'art-source/references/nso/mobs/study/131-{kind}.gif') as gif:
                self.assertGreater(gif.n_frames,1);self.assertEqual(gif.info['loop'],0)
                elapsed=0
                for n in range(gif.n_frames):
                    gif.seek(n);gif.load();elapsed+=gif.info['duration']
                    self.assertEqual(gif.disposal_method,2)
                self.assertEqual(elapsed,total)

    def test_melee_counter_contacts_pre_hit_body_at_step2(self):
        poses,parts,effects,_,skills,_=r.build.load()
        target=Image.new('RGBA',(1000,560))
        pivot=r.contact_origin(self.images,self.origin)
        target.alpha_composite(self.images[0],(300-pivot[0],435-pivot[1]))
        frames=r.build.action(0,poses,parts,effects,skills,outfit='A7')
        for step,touch in ((1,False),(2,True)):
            weapon=ImageOps.mirror(r.build.compose(frames[step],size=(240,190),
                   offset=(r.build.ORIGIN[0]-120,r.build.ORIGIN[1]-170),role='weapon-action'))
            stage=Image.new('RGBA',target.size);stage.alpha_composite(weapon,(290,265))
            self.assertEqual(ImageChops.multiply(stage.getchannel('A'),target.getchannel('A')).getbbox() is not None,touch)

    def test_no_mob_attack_renderer_after_fatal(self):
        with patch.object(r.mob_ranged,'scene',side_effect=AssertionError('dead mob attacked')):
            for tick in range(r.DEATH_START,r.DEATH_START+48):
                for ranged in (False,True):
                    frame=r.lethal_scene(self.meta,self.images,self.origin,tick,ranged,False)
                    self.assertEqual(frame.size,(1000,560))

    def test_full_combat_only_routes_first40_samples_to_source_renderer(self):
        with patch.object(r.mob_ranged,'scene',wraps=r.mob_ranged.scene) as spy:
            count=sum(1 for _ in r.combat_frames(self.meta,self.mob,self.images,self.origin))
            self.assertEqual(count,196)
            self.assertEqual(spy.call_count,40*2*2)
            self.assertTrue(all(call.args[7]<40 for call in spy.call_args_list))

    def test_decoded_gifs_metadata_checksums_and_phase_probes(self):
        r.verify()




if __name__=='__main__':unittest.main()
