"""Source-parity, ground contacts and shared terminal Death regressions."""
import importlib.util
from pathlib import Path
import unittest
from unittest.mock import patch

from PIL import Image, ImageChops, ImageOps

spec = importlib.util.spec_from_file_location('hl53_review',Path(__file__).with_name('review.py'))
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)


class MushroomMotionChecks(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.meta = r.load()
        cls.mob,cls.images,cls.origin = r.rig(cls.meta)
        cls.source = r.mob_study.load()['selection']['53']

    def test_reference_gifs_really_animate_with_review_timing(self):
        for kind,total in (('actions',9600),('combat',8000)):
            path = r.ROOT/f'art-source/references/nso/mobs/study/53-{kind}.gif'
            with Image.open(path) as gif:
                self.assertGreater(gif.n_frames,1)
                self.assertEqual(gif.info['loop'],0)
                duration=0
                for n in range(gif.n_frames):
                    gif.seek(n);gif.load()
                    duration+=gif.info['duration']
                    self.assertEqual(gif.info['duration']%100,0)
                    self.assertEqual(gif.disposal_method,2)
                self.assertEqual(duration,total)

    def test_five_non_death_actions_keep_source_sampler_and_sequence(self):
        for key in r.mob_study.ACTIONS[:-1]:
            for tick in range(48):
                expected = r.mob_study.sample(self.source['actions'][key],tick,[0])
                actual = r.mob_study.sample(self.mob['actions'][key],tick,[0])
                self.assertEqual(actual,expected,(key,tick))
        self.assertEqual(self.mob['actions']['attack-b']['mode'],'none')






    def test_normal_combat_phases_stay_source_exact_except_documented_lean(self):
        data=r.mob_study.load()
        binding=data['combat_probes']['bindings']['53']
        for ranged in (False,True):
            for tick in range(40):
                expected=r.mob_ranged.sample(self.source,binding,tick,ranged)
                actual=r.mob_ranged.sample(self.mob,self.meta['binding'],tick,ranged)
                expected.pop('lean');actual.pop('lean')
                self.assertEqual(actual,expected)
        self.assertEqual(self.meta['binding']['muzzle'],[20,-21])


    def test_counter_arrow_arrives_at_shared_fatal_sample_and_clears(self):
        path=r.counter_path(self.meta)
        fatal=r.COUNTER_PREP+2
        release=fatal-len(path)
        self.assertGreaterEqual(release-4,0)
        self.assertEqual(len(path),6)
        # The helper's terminal sample lands at the source silhouette aim.
        last=path[-1];im=r.build.image_for(last)
        self.assertEqual((last['x']+im.width//2,last['y']+im.height//2),(288,414))
        self.assertEqual(r.lethal_state(fatal)[1]['phase'],'death-start')
        self.assertIsNone(r.lethal_state(fatal-1)[1])
        self.assertEqual(r.lethal_state(r.DEATH_START+47)[1]['pose'],3)

    def test_melee_counter_first_contacts_pre_hit_silhouette_on_fatal_tick(self):
        poses,parts,effects,_,skills,_=r.build.load()
        target=Image.new('RGBA',(1000,560))
        pivot=r.contact_origin(self.images,self.origin)
        target.alpha_composite(self.images[0],(300-pivot[0],435-pivot[1]))
        frames=r.build.action(0,poses,parts,effects,skills,outfit=self.meta['target_outfit'])
        for step,should_touch in ((1,False),(2,True)):
            weapon=ImageOps.mirror(r.build.compose(frames[step],size=(240,190),
                    offset=(r.build.ORIGIN[0]-120,r.build.ORIGIN[1]-170),role='weapon-action'))
            stage=Image.new('RGBA',target.size);stage.alpha_composite(weapon,(280,265))
            overlap=ImageChops.multiply(stage.getchannel('A'),target.getchannel('A'))
            self.assertEqual(overlap.getbbox() is not None,should_touch)

    def test_lethal_scene_never_calls_the_mob_attack_renderer(self):
        with patch.object(r.mob_ranged,'scene',side_effect=AssertionError('dead mob attacked')):
            for tick in range(r.DEATH_START,r.DEATH_START+48):
                for ranged in (False,True):
                    frame=r.lethal_scene(self.meta,self.images,self.origin,tick,ranged,False)
                    self.assertEqual(frame.size,(1000,560))



    def test_encoded_gifs_and_probes_match_shared_timeline(self):
        r.verify()




if __name__=='__main__':unittest.main()
