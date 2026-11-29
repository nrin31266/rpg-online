import importlib.util
import json
import hashlib
import tempfile
from pathlib import Path
import unittest
from copy import deepcopy
from PIL import Image, ImageChops

SPEC = importlib.util.spec_from_file_location('fit', Path(__file__).resolve().parents[1]/'build.py')
fit = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(fit)


class FitTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.data,cls.heads,cls.bodies,cls.weapons,cls.nso,cls.ref,cls.idle_outfits=fit.load()

    def test_repaired_grips_restore_material_and_keep_actual_hands(self):
        for wid in (244,267,268,269):
            old=self.nso.fragment(wid);new=self.weapons[str(wid)]['image']
            self.assertEqual(new.size,old.size)
            self.assertEqual(new.getpixel(fit.animation.WEAPON_HAND_SLOTS[wid])[3],255,wid)
            for original,repaired in zip(old.get_flattened_data(),new.get_flattened_data()):
                if original[3]:self.assertEqual(original,repaired)
        atlas=json.loads((fit.OUTPUT/'atlas.json').read_text())
        front_atlas=Image.open(fit.OUTPUT/'front-atlas.png').convert('RGBA')
        for pose,wid in ((14,244),(23,244),(14,267),(23,267),(18,268),(27,268),(17,269),(26,269)):
            body=self.bodies[pose];branch='fly' if pose>=22 else 'stand'
            frame=next(f for f in self.nso.action(0 if wid==244 else 16,*self.ref[:3],self.ref[4],branch)
                       if f['pose']==pose and any(d['role']=='weapon-action' and d['image']==wid for d in f['draws']))
            result,_=fit.render_pose(body,1,self.heads,frame,self.nso,branch)
            hand=fit.weapon_hand_front(body)
            self.assertIsNotNone(hand.getbbox())
            for y in range(192):
                for x in range(192):
                    if hand.getpixel((x,y))[3]:self.assertEqual(result.getpixel((x+64,y+30)),hand.getpixel((x,y)))
            rect=next(e['weapon_hand_front_rect'] for e in atlas['poses'] if e['pose']==pose)
            self.assertEqual(front_atlas.crop((rect[0],rect[1],rect[0]+rect[2],rect[1]+rect[3])).tobytes(),hand.tobytes())

    def test_grip_measurement_uses_fixed_png_socket(self):
        body=self.bodies[14]
        frame=next(f for f in self.nso.action(0,*self.ref[:3],self.ref[4])
                   if f['pose']==14 and any(d['role']=='weapon-action' for d in f['draws']))
        _,places=fit.render_pose(body,1,self.heads,frame,self.nso)
        place=next(p for p in places if p['role']=='weapon-action')
        self.assertEqual(place['grip_slot'],list(fit.animation.WEAPON_HAND_SLOTS[place['image']]))
        moved=deepcopy(body);moved['weapon_action_offset']['244']=[2,-1]
        _,shifted=fit.render_pose(moved,1,self.heads,frame,self.nso)
        other=next(p for p in shifted if p['role']=='weapon-action')
        self.assertEqual(other['grip_slot'],place['grip_slot'])
        self.assertEqual(other['grip_error'],[place['grip_error'][i]+[2,-1][i]-body['weapon_action_offset'].get('244',[0,0])[i] for i in (0,1)])

    def test_all_78_neck_reviews_keep_contact_and_expose_deep_collars(self):
        report=json.loads((fit.PREVIEW/'fit-review.json').read_text())
        self.assertEqual(len(report['heads']),78)
        improved=0
        for rec in report['heads']:
            p,h=rec['pose'],rec['head'];body=self.bodies[p]
            after=fit.neck_metrics(body,int(h[1:]),self.heads)
            self.assertEqual(after,rec['after'])
            self.assertGreaterEqual(after['skin_body_contact_pixels'],4,(p,h))
            self.assertGreaterEqual(after['contact_row_width'],2,(p,h))
            delta=[body['entry']['head_fits'][h][i]-body['entry']['previous_head_fits'][h][i] for i in (0,1)]
            self.assertEqual(delta,rec['delta_xy'])
            gain=after['visible_body_neck_roi_pixels']-rec['before']['visible_body_neck_roi_pixels']
            # Closing a chin gap can legitimately cover one more row of the collar.
            improved+=h!='h06' and p>=2 and (gain>0 or rec['before']['enclosed_neck_hole_pixels']>after['enclosed_neck_hole_pixels'])
            # Run X now prioritizes revision9 continuity over the old forward-shift baseline.
            if h!='h06' and p in (16,19,20,25,28,29):
                self.assertLessEqual(delta[1],-2)
                self.assertGreater(gain,0,(p,h))
        # Keep the exposure improvements while prioritizing a continuous chin/collar seam.
        self.assertGreaterEqual(improved,38)

    def test_idle_and_locomotion_attachment_continuity(self):
        for hid in fit.HEADS:
            self.assertEqual([fit.actor(self.bodies[1],hid,self.heads)[1][i]-fit.actor(self.bodies[0],hid,self.heads)[1][i] for i in (0,1)],[0,1])
            run_y=[fit.actor(self.bodies[p],hid,self.heads)[1][1] for p in range(2,7)]
            self.assertLessEqual(max(run_y)-min(run_y),2,(hid,run_y))
        positions=[]
        for p in range(8):
            body=self.bodies[p];frame=self.nso.actor(p,*self.ref[:2],weapon=14)
            _,places=fit.render_pose(body,1,self.heads,frame,self.nso)
            positions.append(next(place['xy'] for place in places if place['role']=='weapon-back'))
        self.assertEqual([positions[1][i]-positions[0][i] for i in (0,1)],[0,1])
        for p in range(1,8):
            self.assertEqual([positions[p][i]-positions[p-1][i] for i in (0,1)],
                             [self.bodies[p]['neck'][i]-self.bodies[p-1]['neck'][i] for i in (0,1)])
        samples=fit.animation.motion_samples()
        self.assertEqual([v['pose'] for v in samples[:15]],[0]*5+[1]*10)

    def test_vo_phuc_run_head_x_does_not_jerk_between_frames(self):
        for hid in fit.HEADS:
            xs=[fit.actor(self.bodies[p],hid,self.heads)[1][0] for p in range(2,7)]
            self.assertLessEqual(max(xs)-min(xs),2,(hid,xs))
            self.assertTrue(all(abs(xs[(i+1)%5]-xs[i])<=2 for i in range(5)),(hid,xs))

    def test_selected_masters_replace_only_idles_and_six_selected_run_poses(self):
        patches=json.loads((fit.HERE/'run-patches.json').read_text())
        self.assertEqual({name:[p['pose'] for p in patch['poses']] for name,patch in patches.items()},
                         {'XichDiem':[2,3,4,5,6],'KimLong':[6]})
        for name in fit.OUTFITS:
            master=Image.open(fit.HERE/'selected/outfits'/f'{name}.png').convert('RGBA')
            original=Image.open(fit.HERE/'originals/outfits'/f'{name}.png').convert('RGBA')
            idle=Image.open(fit.HERE/'originals/idles-v5'/f'{name}_Idle_P00-P01_v5.png').convert('RGBA')
            self.assertEqual(master.crop((0,0,458,229)).tobytes(),idle.tobytes())
            unchanged=master.copy();expected=original.copy();expected.paste(idle,(0,0))
            for patch in patches.get(name,{}).get('poses',[]):
                index=fit.animation.POSES.index(patch['pose']);x,y=index%6*229,index//6*229
                rect=(x,y,x+229,y+229)
                self.assertIsNotNone(ImageChops.difference(master.crop(rect),original.crop(rect)).getbbox(),(name,patch['pose']))
                unchanged.paste((0,0,0,0),rect);expected.paste((0,0,0,0),rect)
            self.assertEqual(unchanged.tobytes(),expected.tobytes(),name)
            pair=self.idle_outfits[name]
            self.assertEqual(pair[0]['layer'].crop((0,148,192,192)).tobytes(),pair[1]['layer'].crop((0,148,192,192)).tobytes())
            for weapon in (12,14):
                positions=[]
                for pose,body in enumerate(pair):
                    frame=self.nso.actor(pose,*self.ref[:2],weapon=weapon)
                    _,places=fit.render_pose(body,1,self.heads,frame,self.nso)
                    positions.append(next(p['xy'] for p in places if p['role']=='weapon-back'))
                    for hid in fit.HEADS:self.assertGreaterEqual(fit.neck_metrics(body,hid,self.heads)['skin_body_contact_pixels'],4)
                self.assertEqual([positions[1][i]-positions[0][i] for i in (0,1)],[0,1])

    def test_heads_and_bodies_share_one_native_pixel_treatment(self):
        images=[v[0] for v in self.heads.values()]+[b['layer'] for b in self.bodies.values()]+[b['layer'] for pair in self.idle_outfits.values() for b in pair]
        colors=set()
        for image in images:
            colors.update(p[:3] for p in image.get_flattened_data() if p[3])
            self.assertLessEqual(set(image.getchannel('A').get_flattened_data()),{0,255})
        self.assertLessEqual(len(colors),256)
        meta=json.loads((fit.ROOT/'art/characters/player/head-anchors.json').read_text())
        self.assertEqual(meta['revision'],12)
        for entry in meta['fragments']:
            path=fit.ROOT/'art/characters/player'/entry['file']
            image=Image.open(path).convert('RGBA');source=Image.open(fit.HEAD_SOURCE/entry['file']).convert('RGBA')
            self.assertEqual(image.tobytes(),self.heads[entry['id']][0].tobytes())
            self.assertEqual(image.getchannel('A').tobytes(),source.getchannel('A').tobytes())
            self.assertEqual(hashlib.sha256(path.read_bytes()).hexdigest(),entry['png_sha256'])

    def test_idle_gif_has_no_palette_shimmer(self):
        frames=[]
        for pose in (0,1):
            image=Image.new('RGB',(192,192),fit.BG)
            image.paste(fit.actor(self.bodies[pose],1,self.heads)[0],(0,0),fit.actor(self.bodies[pose],1,self.heads)[0])
            frames.append(image)
        with tempfile.TemporaryDirectory() as tmp:
            path=Path(tmp)/'idle.gif';fit.animation.save_gif(path,frames,100)
            with Image.open(path) as gif:
                gif.seek(0);first=gif.convert('RGB');gif.seek(1);second=gif.convert('RGB')
                head=self.heads['h01-idle'][0];xy=fit.actor(self.bodies[0],1,self.heads)[1]
                for y in range(min(50,head.height)):
                    for x in range(head.width):
                        if head.getpixel((x,y))[3]:
                            self.assertEqual(first.getpixel((xy[0]+x,xy[1]+y)),second.getpixel((xy[0]+x,xy[1]+y+1)))

    def test_gif_keeps_mixed_durations_when_identical_frames_merge(self):
        a=Image.new('RGB',(8,8),'red');b=Image.new('RGB',(8,8),'blue')
        with tempfile.TemporaryDirectory() as tmp:
            path=Path(tmp)/'timing.gif'
            fit.animation.save_gif(path,[a,b,b,a],[100,80,80,100])
            with Image.open(path) as gif:
                self.assertEqual([gif.seek(i) or gif.info['duration'] for i in range(gif.n_frames)],[100,160,100])

    def test_raised_fists_overflowing_source_cells_are_preserved(self):
        for pose,point in ((27,(53,-2)),(28,(140,-8))):
            body=self.bodies[pose]
            native=tuple(round(point[i]*body['scale'])+body['xy'][i] for i in (0,1))
            self.assertEqual(body['layer'].getpixel(native)[3],255,('Fist was cut by the source grid',pose,point,native))

    def test_front_masks_preserve_complete_hands(self):
        rois={12:(20,14,80,60),19:(111,28,148,64),21:(29,3,91,42),28:(120,-17,165,19)}
        for pose,roi in rois.items():
            b=self.bodies[pose];e=b['entry'];scale=b['scale']
            xy=lambda x,y:[round((e['cell'][i]+(x,y)[i])*scale)+b['xy'][i]-round(e['cell'][i]*scale) for i in (0,1)]
            rect=xy(*roi[:2])+xy(*roi[2:])
            self.assertEqual(b['front'].getchannel('A').crop(rect).tobytes(),b['layer'].getchannel('A').crop(rect).tobytes(),pose)

    def test_foreground_fist_above_grid_is_complete(self):
        body=self.bodies[28]
        native=tuple(round((140,-8)[i]*body['scale'])+body['xy'][i] for i in (0,1))
        self.assertEqual(body['front'].getpixel(native)[3],255)

    def test_78_fits_and_export_reassembly(self):
        meta=json.loads((fit.OUTPUT/'atlas.json').read_text())
        atlas=Image.open(fit.OUTPUT/'body-atlas.png').convert('RGBA')
        front=Image.open(fit.OUTPUT/'front-atlas.png').convert('RGBA')
        weapon_atlas=Image.open(fit.OUTPUT/'weapon-atlas.png').convert('RGBA')
        for key,record in meta['weapons'].items():
            x,y,w,h=record['rect']
            self.assertEqual(weapon_atlas.crop((x,y,x+w,y+h)).tobytes(),self.weapons[key]['image'].tobytes())
        self.assertEqual(atlas.size,(1152,960))
        self.assertEqual(front.size,(1920,192))
        def crop(rect,image=atlas):
            x,y,w,h=rect
            return image.crop((x,y,x+w,y+h))
        for rec in meta['poses']:
            body=self.bodies[rec['pose']]
            for hid in fit.HEADS:
                expected,xy=fit.actor(body,hid,self.heads)
                self.assertEqual(rec['heads'][f'h{hid:02}']['xy'],xy)
                image=crop(rec['body_rect'])
                head,_=self.heads[f'h{hid:02}-{rec["variant"]}']
                image.alpha_composite(head,tuple(xy))
                if rec['front_rect']:image.alpha_composite(crop(rec['front_rect'],front))
                self.assertEqual(image.tobytes(),expected.tobytes(),(rec['pose'],hid))
                metric=fit.neck_metrics(body,hid,self.heads)
                self.assertGreaterEqual(metric['skin_body_contact_pixels'],4,(rec['pose'],hid))
                self.assertTrue(2<=metric['chin_depth']<=9)
        self.assertEqual(len(meta['poses'])*len(fit.HEADS),78)
        self.assertEqual(sum(rec['recovered_pixels'] for rec in meta['poses']),510)
        for body in self.bodies.values():
            self.assertEqual(body['captured_source_pixels'],body['entry']['source_component_pixels'])
        # This detects a detached head rather than merely an overlapping hair silhouette.
        bad=deepcopy(self.bodies[0]);bad['entry']['head_fits']['h01'][1]-=12
        self.assertEqual(fit.neck_metrics(bad,1,self.heads)['skin_body_contact_pixels'],0)

    def test_each_grounded_foot_not_just_overall_bbox(self):
        for body in self.bodies.values():
            for foot in fit.foot_metrics(body):
                self.assertEqual(foot['sole_y'],164,body['entry']['pose'])
                self.assertGreaterEqual(foot['contact_pixels'],3)
        p15=deepcopy(self.bodies[15]);r=p15['entry']['foot_rois'][0]
        p15['layer'].paste((0,0,0,0),(r[0],163,r[2],164))
        self.assertEqual(fit.foot_metrics(p15)[0]['sole_y'],163)
        for p,offset in zip(range(2,8),(0,-1,0,-6,0,-6)):
            self.assertEqual(self.bodies[p]['layer'].getbbox()[3],164+offset)

    def test_quality_and_layers_preserve_body_pixels(self):
        colors=set()
        for body in self.bodies.values():
            self.assertEqual(body['scale'],114/229)
            colors.update(px[:3] for px in body['layer'].get_flattened_data() if px[3])
            self.assertLessEqual(set(body['layer'].getchannel('A').get_flattened_data()),{0,255})
            self.assertIsNone(ImageChops.subtract(body['front'].getchannel('A'),body['layer'].getchannel('A')).getbbox())
            for hid in fit.HEADS:
                actual,xy=fit.actor(body,hid,self.heads)
                head,_=self.heads[f'h{hid:02}-{body["entry"]["variant"]}']
                opaque=head.getchannel('A').point(lambda a:255 if a else 0)
                mask=Image.new('L',(192,192));mask.paste(opaque,tuple(xy))
                # All body pixels outside the head and the foreground exception are unchanged.
                for actual_px,body_px,covered in zip(actual.get_flattened_data(),body['layer'].get_flattened_data(),mask.get_flattened_data()):
                    if not covered:self.assertEqual(actual_px,body_px)
            if body['entry']['pose'] not in (12,19,21,28):self.assertIsNone(body['front'].getbbox())
        self.assertLessEqual(len(colors),256)
        self.assertGreater(len({tuple(b['entry']['head_fits']['h01']) for b in self.bodies.values()}),10)

    def test_nso_source_timeline_rasters_and_hand_slots(self):
        for pose,body in self.bodies.items():
            frame=self.nso.actor(pose,*self.ref[:2],weapon=14)
            _,places=fit.render_pose(body,1,self.heads,frame,self.nso)
            for place in places:
                if place['role']=='weapon-back':
                    source=next(d for d in frame['draws'] if d['role']=='weapon-back')
                    self.assertEqual(place['xy'],[body['neck'][i]+self.data['weapon_back_offset']['bow'][i] for i in (0,1)])
        for pose in (15,16,24,25):
            self.assertGreater(self.bodies[pose]['hands']['a'][0],self.bodies[pose]['hands']['b'][0],('Sword follow-through uses the forward hand',pose))
        bodies={p:dict(hands=b['hands']) for p,b in self.bodies.items()}
        for pid in (0,16):
            for branch in ('stand','fly'):
                frames,timing=fit.animation.basic_sequence(pid,branch,bodies,self.nso,self.ref)
                active=[f for f in frames if f.get('source_step') is not None]
                source=self.nso.action(pid,*self.ref[:3],self.ref[4],branch)
                self.assertEqual([f['pose'] for f in active],[f['pose'] for f in source])
                self.assertTrue(any(d['role']=='target-impact' for f in frames for d in f['draws']))
                for actual,expected in zip(active,source):
                    ids=lambda f:[d['image'] for d in f['draws'] if d['role']=='weapon-action']
                    self.assertEqual(ids(actual),ids(expected))
                for frame in frames:
                    sprite,places=fit.render_pose(self.bodies[frame['pose']],1,self.heads,frame,self.nso,frame.get('preview_branch',branch))
                    self.assertFalse({'weapon-back','weapon-action'}<={p['role'] for p in places})
                    for place in places:
                        self.assertEqual(place['size'],list(self.nso.fragment(place['image']).size))
                        slot=place.get('grip_slot')
                        if slot:
                            self.assertEqual(self.nso.fragment(place['image']).getpixel(slot)[3],0)
                            x,y=[place['xy'][i]+slot[i] for i in (0,1)]
                            self.assertGreater(self.bodies[frame['pose']]['layer'].getpixel((x,y))[3],0)
                            self.assertEqual(slot,list(fit.animation.WEAPON_HAND_SLOTS[place['image']]))
                            self.assertLessEqual(max(abs(n) for n in place['grip_error']),3 if place['image']==268 else 0)
                            if 'string_error' in place:
                                self.assertEqual(place['string_slot'],list(fit.animation.BOW_STRING_SLOT))
                                self.assertLessEqual(max(abs(n) for n in place['string_error']),3)
                                x,y=[place['xy'][i]+place['string_slot'][i] for i in (0,1)]
                                self.assertGreater(self.bodies[frame['pose']]['layer'].getpixel((x,y))[3],0)
                if pid==16:self.assertTrue(timing['release_steps'])
        for w in self.weapons.values():
            if w['source_id'] not in fit.animation.REPAIRED_WEAPONS:
                self.assertEqual(w['image'].tobytes(),self.nso.fragment(w['source_id']).tobytes())
        self.assertEqual([s['pose'] for s in fit.animation.motion_samples() if s['phase']=='run'],[2,3,4,5,6]*4)


if __name__=='__main__':unittest.main()
