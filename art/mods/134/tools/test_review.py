"""Approved single-raster airborne Death; source134 actions and nonlethal combat."""
import importlib.util
from pathlib import Path
import unittest
from unittest.mock import patch

from PIL import Image

spec=importlib.util.spec_from_file_location('hl134_review_tests',Path(__file__).with_name('review.py'))
r=importlib.util.module_from_spec(spec);spec.loader.exec_module(r)


class FlyingDeathChecks(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.meta=r.load();cls.mob,cls.images,cls.origin=r.rig(cls.meta)
        cls.source=r.mob_study.load()['selection']['134']

    def test_five_poses_and_approved_source_are_byte_identical(self):
        self.assertEqual(len(self.images),5)
        self.assertEqual(r.sha(r.HERE/'source/death.png'),r.APPROVED_SHA)
        self.assertEqual(r.sha(r.HERE/'sprites/134_hl_4.png'),r.APPROVED_SHA)
        self.assertEqual((r.HERE/'source/death.png').read_bytes(),(r.HERE/'sprites/134_hl_4.png').read_bytes())
        for i,digest in enumerate(r.OLD_SHA):self.assertEqual(r.sha(r.HERE/f'sprites/134_hl_{i}.png'),digest)
        for i in range(5):
            with Image.open(r.HERE/f'sprites/134_hl_{i}.png') as im:self.assertEqual(im.size,(144,130))

    def test_death_alpha_palette_padding_and_no_detached_pixels(self):
        with Image.open(r.HERE/'sprites/134_hl_4.png') as im:
            self.assertEqual(im.mode,'RGBA');self.assertEqual(im.getbbox(),(18,90,119,127))
            self.assertEqual(set(im.getchannel('A').getdata()),{0,255})
            palette={tuple(bytes.fromhex(c)) for c in self.meta['palette_hex']}
            self.assertTrue({c[:3] for c in im.getdata() if c[3]}<=palette)
            self.assertTrue(all(c==(0,0,0,0) for c in im.getdata() if not c[3]))
            pixels={(x,y) for y in range(im.height) for x in range(im.width) if im.getpixel((x,y))[3]}
            seed=next(iter(pixels));seen={seed};todo=[seed]
            while todo:
                x,y=todo.pop()
                for dx in (-1,0,1):
                    for dy in (-1,0,1):
                        p=(x+dx,y+dy)
                        if p in pixels and p not in seen:seen.add(p);todo.append(p)
            self.assertEqual(pixels,seen)

    def test_original_frames_panels_and_authored_body_root_are_preserved(self):
        old=r.legacy.sheet(self.mob,self.images[:4],self.origin)
        new=r.sheet(self.mob,self.images,self.origin)
        self.assertEqual(new.size,(2050,254))
        self.assertEqual(new.crop((0,0,1640,254)).tobytes(),old.tobytes())
        self.assertEqual(self.meta['normalization']['body_root_px'],[72,102])
        for i in range(5):
            with Image.open(r.HERE/f'sprites/134_hl_{i}.png') as im:
                x,y=self.origin[0]-72,self.origin[1]-130
                self.assertEqual(self.images[i].crop((x,y,x+144,y+130)).tobytes(),im.tobytes())

    def test_five_non_death_samplers_match_correct_nso134_not_mushroom(self):
        for key in r.mob_study.ACTIONS[:-1]:
            for tick in range(48):
                self.assertEqual(r.mob_study.sample(self.mob['actions'][key],tick,[1,1,0,0]),
                                 r.mob_study.sample(self.source['actions'][key],tick,[1,1,0,0]))
        self.assertEqual(self.mob['actions']['idle']['poses'],[1,1,0,0])
        self.assertEqual(self.mob['actions']['move']['poses'],[1,1,0,0])
        self.assertEqual(self.mob['actions']['attack-a']['poses'],[2])
        self.assertEqual(self.mob['actions']['attack-b']['mode'],'none')
        self.assertEqual(self.mob['actions']['hit']['reaction_pose'],3)

    def test_all_living_action_cells_keep_existing_hl_pixels_bobbing_clock_and_facing(self):
        old_meta=r.legacy.load();old_mob=old_meta['mob']
        w,h=410,430
        for mirror in (False,True):
            for tick in range(48):
                old=r.legacy.action_grid(old_meta,old_mob,self.images[:4],self.origin,tick,mirror)
                new=r.actions_frame(self.meta,self.mob,self.images,self.origin,tick,mirror)
                for index in range(5):
                    x,y=index%2*w,index//2*h
                    box=(x,y,x+w,y+h)
                    self.assertEqual(new.crop(box).tobytes(),old.crop(box).tobytes(),(mirror,tick,index))






    def test_combat_cannot_read_pose4_or_call_death_and_has_only80_samples(self):
        images=self.images[:4]+[None]
        with patch.object(r,'death_layer',side_effect=AssertionError('Death in normal combat')):
            count=sum(1 for _ in r.combat_frames(self.meta,self.mob,images,self.origin))
        self.assertEqual(count,80)
        self.assertFalse(self.meta['combat_timeline']['death_appended'])
        self.assertEqual(r.sha(r.HERE/'study'/r.NAMES[2]),self.meta['combat_reference_sha256'])

    def test_combat_keeps_source134_phases_effect_timing_binding_and_beak_socket(self):
        binding=r.mob_study.load()['combat_probes']['bindings']['134']
        for ranged in (False,True):
            for tick in range(40):
                self.assertEqual(r.mob_ranged.sample(self.mob,self.meta['binding'],tick,ranged),
                                 r.mob_ranged.sample(self.source,binding,tick,ranged))
        self.assertEqual(self.meta['target_outfit'],'default')
        self.assertEqual(self.meta['binding']['hover'],-60)
        self.assertEqual(self.meta['binding']['muzzle'],[25,-20])
        self.assertEqual(self.meta['release_socket_px'],[97,110])
        self.assertEqual(self.meta['binding']['lean'],0)


    def test_current_legacy_entry_point_resolves_this_five_pose_owner(self):
        current=r.mob_53_hl.active_review('134')
        self.assertEqual(current.HERE,r.HERE)
        with patch.object(current,'render') as render,patch.object(r.legacy,'extract',side_effect=AssertionError('old builder')):
            r.legacy.render(r.legacy.load());render.assert_called_once_with()

    def test_full_verifier_decodes_gifs_and_checks_hashes(self):
        r.verify()


if __name__=='__main__':unittest.main()
