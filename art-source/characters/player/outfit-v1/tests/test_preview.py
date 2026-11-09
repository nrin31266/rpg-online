import importlib.util
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch
from PIL import Image

SPEC=importlib.util.spec_from_file_location('outfit_preview',Path(__file__).resolve().parents[1]/'build.py')
fit=importlib.util.module_from_spec(SPEC);SPEC.loader.exec_module(fit)


class PreviewTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.data,cls.heads,cls.bodies,cls.nso,cls.ref=fit.load()

    def test_selected_roster_and_all_pose_compositions(self):
        self.assertEqual({k[:3] for k in self.heads},{'h01','h04','h05'})
        self.assertEqual(len(list((fit.ROOT/'art/characters/player/heads').glob('*.png'))),9)
        count=0
        for e in self.data['poses']:
            for h in (1,4,5):
                im,_=fit.actor(e,h,self.heads,self.bodies)
                self.assertEqual(im.size,(192,192));count+=1
        self.assertEqual(count,78)
        self.assertEqual(self.data['body_scale'],.6)
        self.assertGreater(len({tuple(e['head_correction']) for e in self.data['poses']}),4)
        for e in self.data['poses']:
            b=self.bodies[e['pose']]
            self.assertEqual(b['xy'][1]+b['image'].height,164+e.get('root_offset_y',0))
            self.assertEqual(b['image'].getbbox(),(0,0,*b['image'].size))

    def test_basic_attacks_keep_projectile_impact_and_fit_canvas(self):
        entries={e['pose']:e for e in self.data['poses']}
        for pid in (0,16):
            for branch in ('stand','fly'):
                frames,timing=fit.basic_sequence(pid,branch,entries,self.bodies,self.nso,self.ref)
                self.assertGreaterEqual(timing['lead_in_samples'],10)
                self.assertTrue(all(f['pose'] in (0,1) and f['preview_branch']=='stand' for f in frames[:timing['lead_in_samples']]))
                self.assertEqual(timing['preview_floor_y'],260)
                self.assertEqual(timing['preview_fly_height'],36)
                self.assertTrue(all(y==self.nso.ORIGIN[1] for _,y in timing['target_feet']))
                self.assertTrue(any(d['role']=='weapon-action' for f in frames for d in f['draws']))
                self.assertTrue(any(d['role']=='target-impact' for f in frames for d in f['draws']))
                for f in frames:
                    self.assertFalse({'weapon-action','weapon-back'} <= {d['role'] for d in f['draws']})
                    for d in f['draws']:
                        if d['role']=='mob':
                            self.assertEqual(d['y']+self.nso.image_for(d).height,self.nso.ORIGIN[1])
                    im=fit.frame_image(f,1,entries,self.heads,self.bodies,self.nso,branch)
                    self.assertIsNotNone(im.getbbox())
                if pid==16:
                    self.assertTrue(timing['release_steps'])
                    self.assertTrue(any(d['role']=='projectile' for f in frames for d in f['draws']))
                    release=frames[timing['release_steps'][0]]
                    arrow=next(d for d in release['draws'] if d['role']=='projectile')
                    sprite=self.nso.image_for(arrow)
                    origin=self.nso.FLY_ORIGIN if branch=='fly' else self.nso.ORIGIN
                    hand=list(self.bodies[release['pose']]['hands']['b'])
                    if branch=='stand':hand[1]-=3
                    for i,key in enumerate(('x','y')):
                        center=arrow[key]+sprite.size[i]//2
                        self.assertLessEqual(abs(center-(origin[i]+hand[i]-(96,164)[i])),2)

    def test_exported_slices_reassemble_all_78_fits_without_pixel_drift(self):
        with tempfile.TemporaryDirectory() as tmp:
            directory=Path(tmp)
            data=fit.export_slices(self.data,self.heads,self.bodies,directory)
            body=Image.open(directory/data['body_atlas']).convert('RGBA')
            heads=Image.open(directory/data['head_atlas']).convert('RGBA')
            def crop(atlas,record):
                x,y,w,h=record['rect']
                return atlas.crop((x,y,x+w,y+h))
            for e,p in zip(self.data['poses'],data['poses']):
                for h in (1,4,5):
                    record=data['heads'][f'h{h:02}-{e["variant"]}']
                    out=Image.new('RGBA',(192,192))
                    out.alpha_composite(crop(body,p['body']),tuple(p['body']['offset']))
                    xy=tuple(p['neck'][i]-record['neck'][i] for i in (0,1))
                    out.alpha_composite(crop(heads,record),xy)
                    if p['front_arm']:
                        out.alpha_composite(crop(body,p['front_arm']),tuple(p['front_arm']['offset']))
                    expected,_=fit.actor(e,h,self.heads,self.bodies)
                    self.assertEqual(out.tobytes(),expected.tobytes(),(e['pose'],h))
                grip=fit.grip_slice(self.bodies[e['pose']])
                grip=grip.crop(grip.getbbox())
                clean=Image.new('RGBA',grip.size);clean.alpha_composite(grip)
                self.assertEqual(crop(body,p['grip']).tobytes(),clean.tobytes())

    def test_sword_opening_preserves_source_poses_and_weapon_frames(self):
        entries={e['pose']:e for e in self.data['poses']}
        for branch in ('stand','fly'):
            frames,_=fit.basic_sequence(0,branch,entries,self.bodies,self.nso,self.ref)
            active=[f for f in frames if f.get('source_step') is not None]
            source=self.nso.action(0,*self.ref[:3],self.ref[4],branch)
            self.assertEqual([f['pose'] for f in active],[f['pose'] for f in source])
            self.assertFalse(any(f.get('preview_phase') in ('reach','draw','ready') for f in frames))
            for actual,expected in zip(active,source):
                action=lambda f:[d['image'] for d in f['draws'] if d['role']=='weapon-action']
                self.assertEqual(action(actual),action(expected))
                self.assertFalse(any(d.get('preview_grip') for d in actual['draws']))
            self.assertFalse(any(d['role']=='weapon-action' for d in active[0]['draws']))
            self.assertEqual([d['image'] for d in active[1]['draws'] if d['role']=='weapon-action'],[244])

    def test_native_weapon_pixels_and_transparent_hand_slots(self):
        entries={e['pose']:e for e in self.data['poses']}
        for pid in (0,16):
            for branch in ('stand','fly'):
                frames,_=fit.basic_sequence(pid,branch,entries,self.bodies,self.nso,self.ref)
                for f in frames:
                    self.assertEqual(f['pose'],f['render_pose'])
                    for d in f['draws']:
                        if d['role']!='weapon-action':continue
                        lift=self.nso.ORIGIN[1]-self.nso.FLY_ORIGIN[1] if branch=='fly' else 0
                        draw=dict(d,y=d['y']+lift,preview_bow_lift=3 if branch=='stand' else 0)
                        image,xy=fit.weapon_placement(draw,entries[f['pose']],self.bodies[f['pose']],self.nso,(140,260-lift))
                        self.assertEqual(image.tobytes(),self.nso.image_for(d).tobytes())
                        if d['image'] in fit.WEAPON_HAND_SLOTS:
                            slot=fit.WEAPON_HAND_SLOTS[d['image']]
                            self.assertEqual(image.getpixel(slot)[3],0)
                            b=self.bodies[f['pose']]
                            point=tuple(xy[i]+slot[i]-(140,260-lift)[i]+(96,164)[i]-b['xy'][i] for i in (0,1))
                            self.assertGreater(b['image'].getpixel(point)[3],0,(branch,f['pose'],d['image'],point))

    def test_heads_are_tight_cropped_with_recorded_anchor_compensation(self):
        meta=json.loads((fit.ROOT/'art/characters/player/head-anchors.json').read_text())
        self.assertEqual(meta['revision'],9)
        for e in meta['fragments']:
            image,neck=self.heads[e['id']]
            self.assertEqual(image.getbbox(),(0,0,*image.size))
            self.assertEqual(list(image.size),e['size'])
            trim=e['trim_from_revision8_px']
            self.assertEqual(image.size,(trim[2]-trim[0],trim[3]-trim[1]))

    def test_grounded_poses_share_the_standing_sole_line(self):
        for e in self.data['poses']:
            if e['pose'] in list(range(7))+list(range(13,21)):
                im,_=fit.actor(e,1,self.heads,self.bodies)
                self.assertEqual(im.getbbox()[3],164+e.get('root_offset_y',0),e['id'])

    def test_motion_uses_source_run_jump_hit_and_death_branches(self):
        samples=fit.motion_samples()
        run=[s['pose'] for s in samples if s['phase']=='run']
        self.assertEqual(run,[2,3,4,5,6]*4)
        hit=[s for s in samples if s['phase']=='hit']
        self.assertEqual([(s['pose'],s['lift'],s['x']) for s in hit],[(21,0,0)]*4)
        jump=[s for s in samples if s['phase'] in ('ascent','fall')]
        self.assertEqual([s['lift'] for s in jump[:3]],[30,57,81])
        self.assertEqual(max(s['lift'] for s in jump),165)
        death=[s for s in samples if s['phase']=='death']
        self.assertEqual([s['lift'] for s in death[:8]],[27,51,72,90,105,117,126,96])
        self.assertTrue(all(s['pose']==21 for s in death))
        self.assertEqual((death[-1]['x'],death[-1]['lift']),(-36,0))
        self.assertEqual(samples[-1]['phase'],'dead-hold')
        # Source lower pixels retain the raised run contact at P05; no per-frame floor clamp.
        for p in range(2,8):
            source=self.nso.actor(p,*self.ref[:2])
            lower=self.nso.compose(source,(192,192),(self.nso.ORIGIN[0]-96,self.nso.ORIGIN[1]-164),role='lower')
            idle=self.nso.compose(self.nso.actor(0,*self.ref[:2]),(192,192),(self.nso.ORIGIN[0]-96,self.nso.ORIGIN[1]-164),role='lower')
            self.assertEqual(self.bodies[p]['sole'][1]-164,lower.getbbox()[3]-idle.getbbox()[3])

    def test_changed_body_source_stops_before_export(self):
        with tempfile.TemporaryDirectory() as tmp:
            data=dict(self.data,source_sha256='0'*64)
            Path(tmp,'alignment.json').write_text(json.dumps(data))
            with patch.object(fit,'HERE',Path(tmp)):
                with self.assertRaisesRegex(AssertionError,'Source changed'):
                    fit.load()


if __name__=='__main__':unittest.main()
