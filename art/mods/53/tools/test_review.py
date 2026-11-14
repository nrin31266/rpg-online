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

    def test_ballistic_curve_matches_source_through_both_landings(self):
        timeline=r.death_timeline()
        self.assertEqual(sum(s['duration_ms'] for s in timeline),4800)
        for s in timeline[2:17]:
            self.assertEqual(s['offset_x'],0)
            self.assertEqual(s['offset_y'],r.mob_study.death_offset(s['frame'])[1])
        self.assertEqual(min(s['offset_y'] for s in timeline[2:11]),-48)
        self.assertEqual(min(s['offset_y'] for s in timeline[11:17]),-18)
        self.assertEqual([s['frame'] for s in timeline if s['ground_impact']],[10,16])
        self.assertTrue(all(s['offset_y']<=0 for s in timeline))

    def test_fatal_is_one_event_and_terminal_never_returns_to_idle(self):
        timeline=r.death_timeline()
        self.assertEqual([s['frame'] for s in timeline if s['fatal_event']],[0])
        self.assertEqual({s['pose'] for s in timeline},{3})
        self.assertTrue(all(s['pose']==3 and s['on_ground'] for s in timeline[17:]))
        self.assertEqual({(s['offset_x'],s['offset_y']) for s in timeline[17:]},{(0,0)})
        self.assertEqual(timeline,r.death_timeline())

    def test_all_four_poses_share_opaque_contact_and_death_never_crosses_ground(self):
        bottom=r.contact_origin(self.images,self.origin)[1]
        for image in self.images:
            self.assertEqual(image.getchannel('A').point(lambda a:255 if a>=128 else 0).getbbox()[3],bottom)
        for sample in r.death_timeline():
            for sign in (1,-1):
                pos=r.death_placement(self.images,self.origin,sample,(300,435),sign)
                self.assertLessEqual(pos[1]+bottom,435)
                if sample['on_ground']:self.assertEqual(pos[1]+bottom,435)

    def test_throw_bounds_fit_actions_and_combat_including_faint_alpha(self):
        stage=(max(386,self.images[0].width),self.images[0].height+176)
        root=(stage[0]//2,r.death_pivot(self.images,self.origin)[1]+64)
        for sample in r.death_timeline():
            box=self.images[sample['pose']].getbbox()
            for size,anchor,sign in ((stage,root,1),((1000,560),(300,435),-1)):
                x,y=r.death_placement(self.images,self.origin,sample,anchor,sign)
                self.assertGreaterEqual(x+box[0],0)
                self.assertGreaterEqual(y+box[1],0)
                self.assertLessEqual(x+box[2],size[0])
                self.assertLessEqual(y+box[3],size[1])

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

    def test_death_panel_keeps_one_fixed_x_and_exact_pose3_pixels(self):
        sample=r.death_timeline()[17]
        stage=(max(386,self.images[0].width),self.images[0].height+176)
        root=(stage[0]//2,r.death_pivot(self.images,self.origin)[1]+64)
        x,y=r.death_placement(self.images,self.origin,sample,root)
        cell_width=max(410,stage[0]+24);cell_height=stage[1]+100
        left=(cell_width-stage[0])//2
        expected=Image.new('RGB',(cell_width,cell_height),r.build.BG)
        expected.paste(self.images[3],(left+x,60+y),self.images[3])
        frame=r.actions_frame(self.meta,self.mob,self.images,self.origin,17,False)
        actual=frame.crop((cell_width,2*cell_height,2*cell_width,3*cell_height))
        # Ignore the guide/crosshair itself, but preserve body and all other alpha pixels.
        alpha=self.images[3].getchannel('A');tested=0
        for sy in range(alpha.height):
            for sx in range(alpha.width):
                px,py=left+x+sx,60+y+sy
                if alpha.getpixel((sx,sy)) and abs(py-(60+root[1]))>4:
                    self.assertTrue(0<=px<cell_width and 0<=py<cell_height)
                    self.assertEqual(actual.getpixel((px,py)),expected.getpixel((px,py)))
                    tested+=1
        self.assertGreater(tested,1000)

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
        target.alpha_composite(self.images[0],r.death_placement(self.images,self.origin,
                               r.death_timeline()[0],(300,435),-1))
        frames=r.build.action(0,poses,parts,effects,skills,outfit=self.meta['target_outfit'])
        for step,should_touch in ((1,False),(2,True)):
            weapon=ImageOps.mirror(r.build.compose(frames[step],size=(240,190),
                    offset=(r.build.ORIGIN[0]-120,r.build.ORIGIN[1]-170),role='weapon-action'))
            stage=Image.new('RGBA',target.size);stage.alpha_composite(weapon,(280,265))
            overlap=ImageChops.multiply(stage.getchannel('A'),target.getchannel('A'))
            self.assertEqual(overlap.getbbox() is not None,should_touch)

    def test_lethal_scene_never_calls_the_mob_attack_renderer(self):
        with patch.object(r.mob_ranged,'scene',side_effect=AssertionError('dead mob attacked')):
            for ranged in (False,True):
                frame=r.lethal_scene(self.meta,self.images,self.origin,r.DEATH_START+47,ranged,False)
                self.assertEqual(frame.size,(1000,560))

    def test_every_death_layer_is_exactly_pose3_translated_with_no_live_raster_access(self):
        only_death=[None,None,None,self.images[3]]
        for s in r.death_timeline():
            expected=Image.new('RGBA',(1000,560))
            pos=r.death_placement(only_death,self.origin,s,(300,435))
            expected.alpha_composite(self.images[3],pos)
            actual=r.death_layer(only_death,self.origin,s,expected.size,(300,435))
            self.assertEqual(actual.tobytes(),expected.tobytes())
            cell=r.death_cell(only_death,self.origin,s['frame'])
            self.assertEqual(cell.size,(410,458))
        # The montage must also build with all living/Hit rasters unavailable.
        self.assertEqual(r.comparison(self.meta,only_death,self.origin).size,(2000,280))

    def test_every_combat_death_frame_keeps_pose3_orientation_and_translation(self):
        only_death=[None,None,None,self.images[3]]
        transparent=Image.new('RGBA',(240,190))
        assets=({0:transparent,21:transparent,16:transparent},
                {0:[transparent]*6,16:[transparent]*8},{},{},{})
        path=r.counter_path(self.meta)
        with patch.object(r,'actor_assets',return_value=assets),patch.object(r,'counter_path',return_value=path):
            for s in r.death_timeline():
                for mirror in (False,True):
                    root=(700 if mirror else 300,435)
                    pos=r.death_placement(only_death,self.origin,s,root)
                    box=(*pos,pos[0]+self.images[3].width,pos[1]+self.images[3].height)
                    expected=Image.new('RGB',(1000,560),r.build.BG)
                    r.ImageDraw.Draw(expected).line((35,435,965,435),fill='#526174')
                    expected.paste(self.images[3],pos,self.images[3])
                    for ranged in (False,True):
                        actual=r.lethal_scene(self.meta,only_death,self.origin,
                                              r.DEATH_START+s['frame'],ranged,mirror)
                        self.assertEqual(actual.crop(box).tobytes(),expected.crop(box).tobytes())

    def test_encoded_gifs_and_probes_match_shared_timeline(self):
        r.verify()


if __name__=='__main__':unittest.main()
