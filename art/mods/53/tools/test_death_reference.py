"""Exact 178 algorithm, raster isolation, facing, clipping, reset and encoded GIFs."""
import importlib.util
from pathlib import Path
import unittest
from unittest.mock import patch

from PIL import Image, ImageOps

spec=importlib.util.spec_from_file_location('four_mob_compare_tests',Path(__file__).with_name('death_compare.py'))
c=importlib.util.module_from_spec(spec);spec.loader.exec_module(c)


class ReferenceDeathChecks(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.shared,cls.entries=c.rigs()
        cls.modules={mid:c.module(mid) for mid in ('53','131','134')}
        cls.rigs={mid:(mob,images,origin,pose) for mid,mob,images,origin,pose in cls.entries}

    def test_calls_actual_178_sampler_for_all_offsets_and_both_facings(self):
        for mid,r in self.modules.items():
            airborne=mid=='134';pose=4 if airborne else 3
            for mirror in (False,True):
                with patch.object(r.mob_study,'death_offset',wraps=r.mob_study.death_offset) as spy:
                    timeline=r.death_timeline(mirror)
                    self.assertEqual(spy.call_args_list,
                        [unittest.mock.call(t,airborne,mirror) for t in range(48)])
                self.shared.assert_reference_motion(timeline,pose,airborne,mirror)
                self.assertEqual([(s['offset_x'],s['offset_y']) for s in timeline],
                                 [r.mob_study.death_offset(t,airborne,mirror) for t in range(48)])
                self.assertFalse(r.load()['death_motion']['hold_corpse'])
                self.assertFalse(r.load()['death_motion']['clamp_y'])

    def test_death_layers_use_only_one_raster_and_exit_then_reset(self):
        for mid,r in self.modules.items():
            mob,images,origin,pose=self.rigs[mid]
            only=[None]*len(images);only[pose]=images[pose]
            size=(max(386,images[pose].width),images[pose].height+176)
            root=(size[0]//2,origin[1]+64)
            for mirror in (False,True):
                visibility=[]
                for t,s in enumerate(r.death_timeline(mirror)):
                    im=ImageOps.mirror(images[pose]) if mirror else images[pose]
                    dx,dy=r.mob_study.death_offset(t,mid=='134',mirror)
                    expected=Image.new('RGBA',size)
                    expected.alpha_composite(im,(root[0]-origin[0]+dx,root[1]-origin[1]+dy))
                    actual=r.death_layer(only,origin,s,size,root)
                    self.assertEqual(actual.tobytes(),expected.tobytes(),(mid,t,mirror))
                    visibility.append(actual.getbbox() is not None)
                    self.assertEqual(r.death_cell(only,origin,t,mirror).size,
                                     (max(410,size[0]+24),size[1]+100))
                self.assertTrue(visibility[0]);self.assertFalse(visibility[23])
                self.assertTrue(visibility[24]);self.assertFalse(visibility[47])
                self.assertEqual(visibility[:24],visibility[24:])

    def test_death_cell_matches_178_renderer_with_only_raster_substitution(self):
        for mid,r in self.modules.items():
            mob,images,origin,pose=self.rigs[mid]
            import copy
            proxy=copy.deepcopy(mob)
            proxy['actions']['death']={**self.shared.wolf_death_action(),'poses':[pose]}
            # Source lead-in samples must also select the approved corpse.
            proxy['actions']['idle']['poses']=[pose]
            for mirror in (False,True):
                for t in range(48):
                    frame=r.mob_study.action_grid(proxy,images,origin,t,mirror)
                    w,h=frame.width//2,frame.height//3
                    expected=frame.crop((w,2*h,2*w,3*h))
                    self.assertEqual(r.death_cell(images,origin,t,mirror).tobytes(),expected.tobytes(),(mid,t,mirror))

    def test_actual_178_gif_matches_its_builder_at_every_decoded_sample(self):
        mob,images,origin,pose=self.rigs['178']
        self.assertEqual(mob['type'],1)
        self.assertEqual(mob['actions']['death']['mode'],'ballistic')
        with Image.open(c.ROOT/'art/mods/178/study/178-hl-actions.gif') as gif:
            palette=Image.new('P',(1,1));palette.putpalette(gif.getpalette())
            elapsed=tested=0;w,h=gif.width//2,gif.height//3
            for n in range(gif.n_frames):
                gif.seek(n);gif.load();duration=gif.info['duration']
                cell=gif.convert('RGB').crop((w,2*h,2*w,3*h))
                for time in range(elapsed,elapsed+duration,100):
                    expected=self.shared.mob_study.action_grid(mob,images,origin,time//100%48,time>=4800)
                    expected=expected.quantize(palette=palette,dither=Image.Dither.NONE).convert('RGB').crop((w,2*h,2*w,3*h))
                    self.assertEqual(cell.tobytes(),expected.tobytes(),time);tested+=1
                elapsed+=duration
            self.assertEqual(tested,96);self.assertEqual(elapsed,9600)

    def test_five_living_cells_keep_their_existing_renderer(self):
        import copy
        for mid in ('53','131'):
            r=self.modules[mid];mob,images,origin,pose=self.rigs[mid]
            proxy=copy.deepcopy(mob);proxy['actions']['death'].update(mode='loop',poses=[pose])
            for mirror in (False,True):
                for t in range(48):
                    before=r.mob_study.action_grid(proxy,images,origin,t,mirror)
                    after=r.actions_frame(r.load(),mob,images,origin,t,mirror)
                    w,h=before.width//2,before.height//3
                    for i in range(5):
                        box=(i%2*w,i//2*h,i%2*w+w,i//2*h+h)
                        self.assertEqual(before.crop(box).tobytes(),after.crop(box).tobytes(),(mid,t,mirror,i))

    def test_every_encoded_death_sample_matches_shared_sampler_and_facing(self):
        for mid,r in self.modules.items():
            _,images,origin,_=self.rigs[mid]
            with Image.open(r.HERE/'study'/r.NAMES[1]) as gif:
                palette=Image.new('P',(1,1));palette.putpalette(gif.getpalette())
                elapsed=tested=0;w,h=gif.width//2,gif.height//3
                for n in range(gif.n_frames):
                    gif.seek(n);gif.load();duration=gif.info['duration']
                    cell=gif.convert('RGB').crop((w,2*h,2*w,3*h))
                    for time in range(elapsed,elapsed+duration,100):
                        expected=r.death_cell(images,origin,time//100%48,time>=4800)
                        expected=expected.quantize(palette=palette,dither=Image.Dither.NONE).convert('RGB')
                        self.assertEqual(cell.tobytes(),expected.tobytes(),(mid,time));tested+=1
                    elapsed+=duration
                self.assertEqual(tested,96)

    def test_combat_death_uses_same_offsets_facing_and_single_raster(self):
        transparent=Image.new('RGBA',(240,190))
        assets=({0:transparent,21:transparent,16:transparent},
                {0:[transparent]*6,16:[transparent]*8},{},{},{})
        for mid in ('53','131'):
            r=self.modules[mid];_,images,origin,pose=self.rigs[mid]
            only=[None]*len(images);only[pose]=images[pose];meta=r.load()
            path=r.counter_path(meta) if mid=='53' else r.counter_path(meta['target_outfit'])
            with patch.object(r,'actor_assets',return_value=assets),patch.object(r,'counter_path',return_value=path):
                for mirror in (False,True):
                    for t,s in enumerate(r.death_timeline(mirror)):
                        x=700 if mirror else 300;dx,dy=r.mob_study.death_offset(t,False,mirror)
                        im=ImageOps.mirror(images[pose]) if mirror else images[pose]
                        expected=Image.new('RGBA',(1000,560))
                        # The fatal demo retains its original single ground line.
                        r.ImageDraw.Draw(expected).line((35,435,965,435),fill='#526174')
                        if mirror:expected=ImageOps.mirror(expected)
                        expected.alpha_composite(im,(x-origin[0]+dx,435-origin[1]+dy))
                        rgb=Image.new('RGB',expected.size,r.build.BG);rgb.paste(expected,(0,0),expected)
                        for ranged in (False,True):
                            actual=r.lethal_scene(meta,only,origin,r.DEATH_START+t,ranged,mirror)
                            # Exclude captions; compare the entire actual mob/exit viewport.
                            self.assertEqual(actual.crop((0,100,1000,490)).tobytes(),rgb.crop((0,100,1000,490)).tobytes(),(mid,t,mirror,ranged))

    def test_approved_178_tree_and_nso_media_are_frozen(self):
        # Frozen input baseline for this motion-only revision; never auto-update in a builder.
        import hashlib
        def digest(paths):
            h=hashlib.sha256()
            for path in sorted(paths):
                name=path.relative_to(c.ROOT).as_posix()
                value=hashlib.sha256(path.read_bytes()).hexdigest()
                h.update(name.encode()+b'\0'+value.encode()+b'\n')
            return h.hexdigest()
        wolf=[p for p in (c.ROOT/'art/mods/178').rglob('*') if p.is_file() and '__pycache__' not in p.parts]
        media=[p for p in (c.ROOT/'art-source/references/nso').rglob('*') if p.suffix in ('.png','.gif','.aseprite','.ase')]
        self.assertEqual(digest(wolf),'5b66fe99fe6ee7da563ee665b162325d5fbf1df6822ba2f624e99fb229345e77')
        self.assertEqual(digest(media),'d3414f5b09b78e268462acaf064d8b762c303d0876f535b7187d3f14a30a8b05')

    def test_four_mob_comparison_decodes_and_uses_one_ground_reference(self):
        self.assertEqual(c.GROUND,230)
        c.verify()


if __name__=='__main__':unittest.main()
