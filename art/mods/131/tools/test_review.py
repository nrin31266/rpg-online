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

    def test_source_hash_old_poses_and_nearest_reproduction(self):
        self.assertEqual(r.sha(r.HERE/'source/death.png'),r.SOURCE_SHA)
        for i,digest in enumerate(r.OLD_SHA):
            self.assertEqual(r.sha(r.HERE/f'sprites/131_hl_{i}.png'),digest)
        with Image.open(r.HERE/'sprites/131_hl_3.png') as actual:
            self.assertEqual(actual.mode,'RGBA')
            self.assertEqual(actual.size,(168,96))
            self.assertEqual(actual.tobytes(),r.normalize_death().tobytes())

    def test_clean_alpha_source_colors_particles_eye_and_tongue_survive(self):
        with Image.open(r.HERE/'source/death.png') as source:
            colors = {c[:3] for c in source.getdata() if c[3]>=128}
            self.assertEqual(r.alpha_components(source),list(r.COMPONENTS))
        im = r.normalize_death()
        self.assertEqual(set(im.getchannel('A').getdata()),{0,255})
        self.assertTrue(all(c==(0,0,0,0) for c in im.getdata() if c[3]==0))
        self.assertTrue({c[:3] for c in im.getdata() if c[3]} <= colors)
        components = r.alpha_components(im)
        self.assertEqual([c[0] for c in components],[5343,16,10,8])
        self.assertEqual(im.getbbox(),(37,5,164,93))
        # Check source-authored eye/white and red tongue regions, not palette edits.
        tongue = im.crop((125,40,154,65))
        self.assertGreater(sum(a and red>green*1.5 and red>blue*1.5 and red>110
                               for red,green,blue,a in tongue.getdata()),50)
        eye = im.crop((110,22,132,41))
        self.assertGreater(sum(a and red>180 and green>170 and blue>110
                               for red,green,blue,a in eye.getdata()),40)

    def test_existing_frames_panels_preserve_font_bg_and_sprite_scale(self):
        draws=[]
        for i in range(3):
            with Image.open(r.HERE/f'sprites/131_hl_{i}.png') as im:
                draws.append([(im.convert('RGBA'),None)])
        old_images,old_origin = r.mob_study.canvases(draws)
        new = r.sheet(self.images,self.origin)
        self.assertEqual(new.size,(1640,220))
        for i,im in enumerate(old_images):
            old = r.mob_study.panel(im,f'131-hl Trúc Giáp Thú / pose {i}',old_origin,
                                   'AI remake / density 3 / draft')
            self.assertEqual(new.crop((410*i,0,410*(i+1),220)).tobytes(),old.tobytes())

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

    def test_single_fatal_pose3_bounce32_12_two_contacts_and_terminal_hold(self):
        timeline = r.death_timeline()
        self.assertEqual(len(timeline),48)
        self.assertEqual(sum(s['duration_ms'] for s in timeline),4800)
        self.assertEqual({s['pose'] for s in timeline},{3})
        self.assertEqual({s['offset_x'] for s in timeline},{0})
        self.assertEqual([s['frame'] for s in timeline if s['fatal_event']],[0])
        self.assertEqual([s['frame'] for s in timeline if s['ground_impact']],[8,14])
        self.assertEqual([s['offset_y'] for s in timeline[:15]],
                         [0,-14,-24,-30,-32,-30,-24,-14,0,-7,-11,-12,-11,-7,0])
        self.assertTrue(all(s['offset_y']<=0 for s in timeline))
        self.assertTrue(all(s['terminal'] and s['on_ground'] and s['offset_y']==0 for s in timeline[15:]))
        self.assertEqual(timeline,self.meta['death_timeline'])

    def test_all_pose_contacts_and_every_death_bounds(self):
        bottom = r.contact_origin(self.images,self.origin)[1]
        for im in self.images:self.assertEqual(im.getbbox()[3],bottom)
        stage=(386,self.images[3].height+176)
        root=(193,bottom+64)
        for sample in r.death_timeline():
            for size,anchor in ((stage,root),((1000,560),(300,435)),((1000,560),(700,435))):
                x,y = r.death_placement(self.images,self.origin,sample,anchor)
                box=self.images[3].getbbox()
                self.assertGreaterEqual(x+box[0],0);self.assertGreaterEqual(y+box[1],0)
                self.assertLessEqual(x+box[2],size[0]);self.assertLessEqual(y+box[3],anchor[1])
                if sample['on_ground']:self.assertEqual(y+box[3],anchor[1])

    def test_all_death_layers_cells_and_montage_work_without_live_or_hit_rasters(self):
        only = [None,None,None,self.images[3]]
        for sample in r.death_timeline():
            expected=Image.new('RGBA',(1000,560))
            expected.alpha_composite(only[3],r.death_placement(only,self.origin,sample,(300,435)))
            actual=r.death_layer(only,self.origin,sample,expected.size,(300,435))
            self.assertEqual(actual.tobytes(),expected.tobytes())
            self.assertEqual(r.death_cell(only,self.origin,sample['frame']).size,(410,396))
        self.assertEqual(r.comparison(self.meta,only,self.origin).size,(1750,280))

    def test_every_actions_death_cell_matches_translation_in_both_facings(self):
        for mirror in (False,True):
            for sample in r.death_timeline():
                frame=r.actions_frame(self.meta,self.mob,self.images,self.origin,sample['frame'],mirror)
                cell=frame.crop((410,792,820,1188))
                self.assertEqual(cell.tobytes(),r.death_cell(self.images,self.origin,sample['frame']).tobytes())

    def test_every_combat_death_sample_is_exact_pose3_translation_both_panels_and_facings(self):
        only=[None,None,None,self.images[3]]
        transparent=Image.new('RGBA',(240,190))
        assets=({0:transparent,21:transparent,16:transparent},
                {0:[transparent]*6,16:[transparent]*8},{},{},{})
        path=r.counter_path('A7')
        with patch.object(r,'actor_assets',return_value=assets),patch.object(r,'counter_path',return_value=path):
            for sample in r.death_timeline():
                for mirror in (False,True):
                    root=(700 if mirror else 300,435)
                    pos=r.death_placement(only,self.origin,sample,root)
                    box=(*pos,pos[0]+only[3].width,pos[1]+only[3].height)
                    expected=Image.new('RGB',(1000,560),r.build.BG)
                    r.ImageDraw.Draw(expected).line((35,435,965,435),fill='#526174')
                    expected.paste(only[3],pos,only[3])
                    for ranged in (False,True):
                        actual=r.lethal_scene(self.meta,only,self.origin,r.DEATH_START+sample['frame'],ranged,mirror)
                        self.assertEqual(actual.crop(box).tobytes(),expected.crop(box).tobytes())

    def test_counter_arrow_uses_131_aim_and_impacts_exactly_at_fatal(self):
        path=r.counter_path('A7')
        self.assertEqual(len(path),6)
        last=path[-1];im=r.build.image_for(last)
        self.assertEqual((last['x']+im.width//2,last['y']+im.height//2),(324,402))
        self.assertEqual(r.DEATH_START-len(path),4)
        self.assertIsNone(r.lethal_state(9)[1])
        self.assertEqual(r.lethal_state(10)[1]['phase'],'death-start')
        self.assertEqual(r.lethal_state(57)[1]['phase'],'dead')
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
