"""Every shared Hit/Die reaction follows its own NSO sampler and trajectory."""
import copy
import json
import unittest
from pathlib import Path

from PIL import Image, ImageOps
import death_compare as c


class SharedReactionChecks(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.shared,cls.entries=c.rigs()
        cls.modules={mid:c.module(mid) for mid in ('53','131','134','178')}
        cls.source=cls.shared.mob_study.load()['selection']

    def test_sampler_matches_own_nso_id_all48_samples(self):
        for mid,mob,images,origin,pose in self.entries:
            source=self.source[mid]
            for tick in range(48):
                self.assertEqual(self.shared.mob_study.sample(mob['actions']['death'],tick,mob['actions']['idle']['poses']),
                    self.shared.mob_study.sample(source['actions']['death'],tick,source['actions']['idle']['poses']))
                actual=self.shared.mob_study.sample(mob['actions']['hit'],tick,mob['actions']['idle']['poses'])
                # Wolf keeps three authored strides between brief Hit samples.
                expected=copy.deepcopy(source['actions']['hit'])
                if mid=='178':expected['poses']=[1,2,3]
                self.assertEqual(actual,self.shared.mob_study.sample(expected,tick,mob['actions']['idle']['poses']))
            self.assertEqual(mob['actions']['hit']['reaction_pose'],mob['actions']['death']['poses'][0])

    def test_all_death_layers_use_sampler_pose_and_exact_offsets_in_two_facings(self):
        for mid,mob,images,origin,pose in self.entries:
            r=self.modules[mid];size=(386,images[0].height+176);root=(193,origin[1]+64)
            for mirror in (False,True):
                visibility=[]
                for t,s in enumerate(r.death_timeline(mirror)):
                    key=self.shared.mob_study.sample(mob['actions']['death'],t,mob['actions']['idle']['poses'])[0]
                    self.assertEqual(s['pose'],key)
                    dx,dy=self.shared.mob_study.death_offset(t,mid=='134',mirror)
                    self.assertEqual((s['offset_x'],s['offset_y']),(dx,dy))
                    im=ImageOps.mirror(images[key]) if mirror else images[key]
                    expected=Image.new('RGBA',size);expected.alpha_composite(im,(root[0]-origin[0]+dx,root[1]-origin[1]+dy))
                    actual=r.death_layer(images,origin,s,size,root)
                    self.assertEqual(actual.tobytes(),expected.tobytes(),(mid,t,mirror))
                    visibility.append(actual.getbbox() is not None)
                self.assertTrue(visibility[0]);self.assertFalse(visibility[23])
                self.assertEqual(visibility[:24],visibility[24:])

    def test_living_pngs_are_exact_and_no_separate_die_exists(self):
        for mid,mob,images,origin,pose in self.entries:
            r=self.modules[mid];meta=r.load()
            r.pipeline.assert_original(meta)
            native,records=r.pipeline.extract(meta)
            self.assertEqual(records,meta['extraction'])
            self.assertEqual(len(native),r.pipeline.CONFIG[mid][0])
            self.assertEqual(native[0].getbbox()[3]-native[0].getbbox()[1],r.pipeline.CONFIG[mid][1])
            self.assertFalse((r.HERE/'source/death.png').exists())
            self.assertFalse((r.HERE/f'sprites/{mid}_hl_{pose+1}.png').exists())

    def test_pixel3_reaction_keeps_roots_particles_white_eyes_and_binary_alpha(self):
        for mid,mob,images,origin,pose in self.entries:
            r=self.modules[mid];meta=r.load();image=Image.open(r.HERE/meta['assets'][f'{mid}_hl_{pose}']['file']).convert('RGBA')
            data=meta['hit_override']['normalization']
            self.assertEqual(data['uniform_scale'],1/3)
            self.assertEqual(data['native_master_size'],[458,382])
            self.assertEqual(set(image.getchannel('A').get_flattened_data()),{0,255})
            self.assertTrue(all(c==(0,0,0,0) for c in image.get_flattened_data() if not c[3]))
            self.assertGreater(data['source_components'],1)
            self.assertEqual(len(data['native_component_pixels']),data['source_components'])
            self.assertTrue(all(n>0 for n in data['native_component_pixels']))
            old=data['reference_body_bbox'];new=data['body_bbox']
            self.assertEqual(new[3]-image.height,old[3]-data['reference_root_px'][1])
            self.assertLessEqual(abs(new[3]-new[1]-(old[3]-old[1])),2)
            palette={tuple(bytes.fromhex(c)) for c in data['palette_hex']}
            self.assertTrue({c[:3] for c in image.get_flattened_data() if c[3]}<=palette)
            eye_boxes={'53':(58,55,80,83),'131':(88,24,113,59),'134':(72,80,103,121),'178':(125,48,148,77)}
            face=image.crop(eye_boxes[mid])
            # Warm ivory and cool neutral whites belong to the original palette; cyan is not white.
            whites=sum(c[3] and min(c[:3])>=220 and max(c[:3])-min(c[:3])<32 for c in face.get_flattened_data())
            self.assertGreater(whites,3,(mid,'Neutral white eye/tear lost'))

    def test_changed_reaction_source_hash_is_rejected(self):
        meta=copy.deepcopy(self.modules['53'].load())
        meta['hit_override']['sha256']='0'*64
        with self.assertRaises(AssertionError):self.shared.pipeline.extract(meta)

    def test_unused_iteration_folders_are_absent(self):
        source=c.ROOT/'art-source/mobs'
        self.assertFalse(list(source.glob('training-dummy-*')))
        self.assertFalse(list(source.glob('shared-hit-die-*')))
        for r in self.modules.values():
            self.assertTrue((c.ROOT/r.load()['restored_from']['manifest']).is_file())

    def test_four_mob_gif_and_comparison_sheets(self):
        c.verify()

    def test_original_nso_gifs_decode_to_own_sampler_at_all96_samples(self):
        study=self.shared.mob_study
        for mid in ('131','134','178','53'):
            mob=self.source[mid];images,origin=study.canvases(study.pose_draws(mob))
            path=c.ROOT/f'art-source/references/nso/mobs/study/{mid}-actions.gif'
            with Image.open(path) as gif:
                elapsed=tested=0
                for i in range(gif.n_frames):
                    gif.seek(i);gif.load();duration=gif.info['duration']
                    self.assertEqual(duration%100,0)
                    for time in range(elapsed,elapsed+duration,100):
                        expected=study.action_grid(mob,images,origin,time//100%48,time>=4800)
                        # Original NSO writer uses an adaptive palette per frame, unlike HL's global palette.
                        expected=expected.convert('P',palette=Image.Palette.ADAPTIVE).convert('RGB')
                        self.assertEqual(gif.convert('RGB').tobytes(),expected.tobytes(),(mid,time))
                        tested+=1
                    elapsed+=duration
                self.assertEqual((elapsed,tested,gif.info['loop']),(9600,96,0))


if __name__=='__main__':unittest.main()
