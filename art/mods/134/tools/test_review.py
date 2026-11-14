"""Ong: native wings, authored expression particles and airborne shared Hit/Die."""
import importlib.util
from pathlib import Path
import unittest
from unittest.mock import patch
from PIL import Image

spec=importlib.util.spec_from_file_location('hl134_review',Path(__file__).with_name('review.py'))
r=importlib.util.module_from_spec(spec);spec.loader.exec_module(r)


class BeeReviewChecks(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.meta=r.load();cls.mob,cls.images,cls.origin=r.rig(cls.meta)
        cls.source=r.mob_study.load()['selection']['134']

    def test_old_four_poses_are_exact_and_no_die_raster_remains(self):
        self.assertEqual(len(self.images),4)
        r.pipeline.assert_original(self.meta)
        self.assertFalse((r.HERE/'sprites/134_hl_4.png').exists())
        self.assertFalse((r.HERE/'source/death.png').exists())
        self.assertEqual(self.images[0].getbbox()[3]-self.images[0].getbbox()[1],98)

    def test_samplers_match_nso134_in_both_facings_and_both_hit_contexts(self):
        for key in r.mob_study.ACTIONS:
            for tick in range(48):
                self.assertEqual(r.mob_study.sample(self.mob['actions'][key],tick,self.mob['actions']['idle']['poses']),
                    r.mob_study.sample(self.source['actions'][key],tick,self.source['actions']['idle']['poses']),(key,tick))
        self.assertEqual([s['pose'] for s in r.death_timeline()[:3]],[1,1,3])
        self.assertEqual(r.death_timeline()[23]['offset_y'],420)

    def test_living_cells_keep_bob_but_death_uses_unbobbed_airborne_source(self):
        for mirror in (False,True):
            for tick in range(48):
                old=r.legacy.action_grid(self.meta,self.mob,self.images,self.origin,tick,mirror)
                actual=r.actions_frame(self.meta,self.mob,self.images,self.origin,tick,mirror)
                w,h=old.width//2,old.height//3
                for i in range(5):
                    box=(i%2*w,i//2*h,(i%2+1)*w,(i//2+1)*h)
                    self.assertEqual(old.crop(box).tobytes(),actual.crop(box).tobytes())
                self.assertEqual(actual.crop((w,2*h,2*w,3*h)).tobytes(),r.death_cell(self.images,self.origin,tick,mirror).tobytes())

    def test_combat_excludes_reaction_and_keeps_80_samples(self):
        images=self.images[:3]+[None]
        with patch.object(r,'death_layer',side_effect=AssertionError('Death in nonlethal combat')):
            self.assertEqual(sum(1 for _ in r.combat_frames(self.meta,self.mob,images,self.origin)),80)
        self.assertEqual(Image.open(r.HERE/'sprites/134_hl_2.png').getpixel(tuple(self.meta['release_socket_px']))[3],255)
        binding=r.mob_study.load()['combat_probes']['bindings']['134']
        for tick in range(40):
            for ranged in (False,True):
                self.assertEqual(r.mob_ranged.sample(self.mob,self.meta['binding'],tick,ranged),
                    r.mob_ranged.sample(self.source,binding,tick,ranged))

    def test_legacy_routes_to_current_owner(self):
        current=r.mob_53_hl.active_review('134')
        with patch.object(current,'render') as render,patch.object(r.legacy,'extract',side_effect=AssertionError('stale extractor')):
            r.legacy.render(r.legacy.load());render.assert_called_once_with()


if __name__=='__main__':unittest.main()
