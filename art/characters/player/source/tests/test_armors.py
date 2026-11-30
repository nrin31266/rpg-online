"""Regressions for the three measured outfit sets; shared compositor stays authoritative."""
import hashlib
import json
import unittest
from PIL import Image,ImageChops,ImageDraw
from test_fit import fit


class ArmorFitTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        _,heads,cls.base,_,_,_,_=fit.load()
        cls.sets={slug:fit.load(fit.ROOT/'art/characters/player'/slug/'source/alignment.json',heads)
                  for slug in ('hac-giap','xich-diem','kim-long')}
        cls.approved_heads=heads

    def test_all_234_heads_contact_and_keep_approved_pixels(self):
        for slug,(data,heads,bodies,*_) in self.sets.items():
            self.assertEqual(list(bodies),fit.animation.POSES)
            colors=set()
            for key,(image,anchor) in heads.items():
                self.assertEqual(image.tobytes(),self.approved_heads[key][0].tobytes())
                self.assertEqual(anchor,self.approved_heads[key][1])
                colors.update(px[:3] for px in image.get_flattened_data() if px[3])
            for pose,body in bodies.items():
                self.assertEqual(body['scale'],114/229)
                self.assertEqual(body['captured_source_pixels'],body['entry']['source_component_pixels'])
                self.assertLessEqual(set(body['layer'].getchannel('A').get_flattened_data()),{0,255})
                colors.update(px[:3] for px in body['layer'].get_flattened_data() if px[3])
                for hid in fit.HEADS:
                    metric=fit.neck_metrics(body,hid,heads)
                    self.assertGreaterEqual(metric['skin_body_contact_pixels'],6,(slug,pose,hid))
                    self.assertGreaterEqual(metric['contact_row_width'],3,(slug,pose,hid))
                    self.assertTrue(2<=metric['chin_depth']<=9,(slug,pose,hid))
            self.assertLessEqual(len(colors),256,slug)

    def test_h06_jaw_stays_aligned_with_measured_h01_jaw(self):
        # Lower-jaw landmarks measured on each native expression, excluding hair tips.
        landmarks = {'idle': ((51,66),(54,59)), 'action': ((56,66),(57,59)), 'hit': ((53,64),(54,62))}
        loaded = {'vo-phuc': (self.approved_heads, self.base),
                  **{slug: (value[1], value[2]) for slug, value in self.sets.items()}}
        for slug, (heads, bodies) in loaded.items():
            for pose, body in bodies.items():
                _, old_xy = fit.actor(body, 1, heads)
                _, new_xy = fit.actor(body, 6, heads)
                old_jaw, new_jaw = landmarks[body['entry']['variant']]
                for axis in (0,1):
                    self.assertLessEqual(abs(new_xy[axis]+new_jaw[axis]-old_xy[axis]-old_jaw[axis]), 6 if axis==0 else 2,
                                         (slug, pose, axis, old_xy, new_xy))

    def test_h06_idle_does_not_sink_chin_into_collar(self):
        loaded = {'vo-phuc': (self.approved_heads, self.base),
                  **{slug: (value[1], value[2]) for slug, value in self.sets.items()}}
        for slug, (heads, bodies) in loaded.items():
            for pose in (0,1):
                _, ref = fit.actor(bodies[pose],1,heads)
                _, xy = fit.actor(bodies[pose],6,heads)
                # Native lower-jaw rows: H01 y66, H06 y59. A low head hides the neck.
                delta = xy[1]+59-ref[1]-66
                self.assertTrue(-3 <= delta <= 1, (slug, pose, delta))

    def test_idle_feet_height_and_attachment_continuity(self):
        heights=[]
        for slug,(_,heads,bodies,_,nso,ref,_) in self.sets.items():
            self.assertEqual(bodies[0]['layer'].crop((0,148,192,192)).tobytes(),bodies[1]['layer'].crop((0,148,192,192)).tobytes())
            heights.append(fit.actor(bodies[0],1,heads)[0].getbbox()[1])
            for pose,body in bodies.items():
                for foot in fit.foot_metrics(body):
                    self.assertEqual(foot['sole_y'],164,(slug,pose))
                    self.assertGreaterEqual(foot['contact_pixels'],3)
            for hid in fit.HEADS:
                first=fit.actor(bodies[0],hid,heads)[1];second=fit.actor(bodies[1],hid,heads)[1]
                self.assertEqual([second[i]-first[i] for i in (0,1)],[0,1])
                run_y=[fit.actor(bodies[p],hid,heads)[1][1] for p in range(2,7)]
                self.assertLessEqual(max(run_y)-min(run_y),3 if slug=='hac-giap' and hid==4 else 2,(slug,hid,run_y))
            for weapon in (12,14):
                xy=[]
                for pose in (0,1):
                    _,places=fit.render_pose(bodies[pose],1,heads,nso.actor(pose,*ref[:2],weapon=weapon),nso)
                    xy.append(next(p['xy'] for p in places if p['role']=='weapon-back'))
                self.assertEqual([xy[1][i]-xy[0][i] for i in (0,1)],[0,1])
        self.assertLessEqual(max(heights)-min(heights),1)

    def test_idle_same_head_height_all_four_sets_and_no_chin_holes(self):
        bodies_by_set={'vo-phuc':self.base,**{slug:loaded[2] for slug,loaded in self.sets.items()}}
        for pose in (0,1):
            for hid in fit.HEADS:
                reference,reference_xy=fit.actor(self.base[pose],hid,self.approved_heads)
                for slug,bodies in bodies_by_set.items():
                    with self.subTest(outfit=slug,pose=pose,head=hid):
                        image,xy=fit.actor(bodies[pose],hid,self.approved_heads)
                        self.assertEqual(xy,reference_xy)
                        self.assertEqual(image.getbbox()[1::2],reference.getbbox()[1::2])
                        # Pixel overlap alone misses enclosed gaps between chin and collar.
                        filled=image.getchannel('A');ImageDraw.floodfill(filled,(0,0),255)
                        x,y=bodies[pose]['neck']
                        self.assertIsNone(ImageChops.invert(filled).crop((x-2,y-6,x+15,y+9)).getbbox())

    def test_running_heads_do_not_swing_backward_between_frames(self):
        for slug,(_,heads,bodies,*_) in self.sets.items():
            for hid in fit.HEADS:
                xy=[fit.actor(bodies[p],hid,heads)[1] for p in range(2,7)]
                for axis in (0,1):
                    limit=3 if slug=='hac-giap' and hid==4 and axis==1 else 2
                    self.assertLessEqual(max(p[axis] for p in xy)-min(p[axis] for p in xy),limit,(slug,hid,xy))
                    for i in range(5):
                        self.assertLessEqual(abs(xy[(i+1)%5][axis]-xy[i][axis]),2,(slug,hid,xy))

    def test_all_312_fits_have_no_enclosed_chin_collar_gaps(self):
        loaded={'vo-phuc':(self.approved_heads,self.base),
                **{slug:(value[1],value[2]) for slug,value in self.sets.items()}}
        for slug,(heads,bodies) in loaded.items():
            for pose,body in bodies.items():
                for hid in fit.HEADS:
                    with self.subTest(outfit=slug,pose=pose,head=hid):
                        self.assertEqual(fit.neck_metrics(body,hid,heads)['enclosed_neck_hole_pixels'],0)

    def test_running_clearance_matches_source_and_keeps_original_boot_pixels(self):
        nso,ref=self.sets['hac-giap'][4:6]
        bottoms=[]
        for pose in range(2,7):
            lower=next(d for d in nso.actor(pose,*ref[:2],weapon=12)['draws'] if d['role']=='lower')
            bottoms.append(lower['y']+nso.image_for(lower).getbbox()[3])
        reference=[max(bottoms)-y for y in bottoms]
        self.assertEqual(reference,[0,1,0,6,0])
        report=json.loads((fit.HERE.parent/'comparison/run-measurements.json').read_text())
        self.assertEqual(report['sample_ms'],80)
        for slug,bodies in {'vo-phuc':self.base,**{s:v[2] for s,v in self.sets.items()}}.items():
            self.assertEqual([164-bodies[p]['layer'].getbbox()[3] for p in range(2,7)],reference,slug)
            self.assertEqual(report['outfits'][slug]['clearance_px'],reference)
            for hid in fit.HEADS:
                self.assertEqual(report['outfits'][slug]['heads'][f'h{hid:02}'],
                                 [fit.neck_metrics(bodies[p],hid,self.approved_heads) for p in range(2,7)])
            for pose in range(2,7):
                self.assertFalse(bodies[pose]['entry'].get('pixel_repairs'),(slug,pose,'Rejected boot edits'))
                self.assertNotIn('boot_repair',bodies[pose]['entry'])
                self.assertNotIn('boot_retouch',bodies[pose]['entry'])
        with Image.open(fit.HERE.parent/'comparison/four-outfits-running.gif') as gif:
            self.assertEqual(gif.size,(1536,820))
            self.assertEqual(sum(gif.seek(i) or gif.info['duration'] for i in range(gif.n_frames)),400)
            self.assertEqual(gif.info['loop'],0)

    def test_running_carried_sword_does_not_add_hip_lift_twice(self):
        loaded={'vo-phuc':fit.load(),**self.sets}
        for slug,(data,heads,bodies,_,nso,ref,_) in loaded.items():
            positions=[]
            for pose in range(2,7):
                frame=nso.actor(pose,*ref[:2],weapon=12)
                source=next(d for d in frame['draws'] if d['role']=='weapon-back')
                _,places=fit.render_pose(bodies[pose],1,heads,frame,nso)
                xy=next(p['xy'] for p in places if p['role']=='weapon-back')
                self.assertEqual(xy,[source[axis]+fit.ORIGIN[i]-nso.ORIGIN[i]+data['weapon_back_offset']['sword'][i] for i,axis in enumerate(('x','y'))],slug)
                positions.append(xy[1])
            self.assertEqual(max(positions)-min(positions),6)

    def test_comparison_sheets_and_gifs_cover_all_sets_on_the_same_clock(self):
        root=fit.HERE.parent/'comparison'
        for hid in fit.HEADS:
            with Image.open(root/f'h{hid:02}-all-poses.png') as im:self.assertEqual(im.size,(1536,26*410))
        for kind in ('movement','sword-basic','bow-basic'):
            with Image.open(root/f'four-outfits-{kind}.gif') as combined,Image.open(fit.PREVIEW/f'{kind}.gif') as original:
                total=lambda gif:sum(gif.seek(i) or gif.info['duration'] for i in range(gif.n_frames))
                self.assertEqual(total(combined),total(original),kind)
                self.assertEqual(combined.info['loop'],0)
        for slug in ('vo-phuc',*self.sets):
            motion=json.loads((fit.HERE.parent/slug/'demo/motion.json').read_text())
            self.assertEqual(motion['sample_durations_ms'],[80 if s['phase']=='run' else 100 for s in motion['samples']])

    def test_kim_long_keeps_cyan_gems_and_eagle_eyes(self):
        bodies=self.sets['kim-long'][2]
        def cyan(px):
            r,g,b,a=px
            return a>=128 and g>r*1.15 and b>r*1.15 and g>=b*.7 and max(r,g,b)-min(r,g,b)>45
        for pose in (0,1,18,22):
            self.assertGreater(sum(cyan(px) for px in bodies[pose]['source'].get_flattened_data()),20)
            self.assertGreater(sum(cyan(px) for px in bodies[pose]['layer'].get_flattened_data()),0,pose)

    def test_exported_body_front_and_hand_reassemble_exactly(self):
        for slug,(_,heads,bodies,weapons,*_) in self.sets.items():
            root=fit.ROOT/'art/characters/player'/slug;meta=json.loads((root/'atlas.json').read_text())
            atlas=Image.open(root/'body-atlas.png').convert('RGBA');front=Image.open(root/'front-atlas.png').convert('RGBA')
            crop=lambda im,r:im.crop((r[0],r[1],r[0]+r[2],r[1]+r[3]))
            self.assertEqual(atlas.size,(1152,960));self.assertEqual(front.size,(1920,192))
            self.assertEqual((root/meta['weapon_atlas']).resolve(),(fit.OUTPUT/'weapon-atlas.png').resolve())
            self.assertFalse((root/'weapon-atlas.png').exists(),'Do not duplicate shared weapons')
            for rec in meta['poses']:
                pose=rec['pose'];body=bodies[pose]
                self.assertEqual(crop(atlas,rec['body_rect']).tobytes(),body['layer'].tobytes())
                for hid in fit.HEADS:
                    expected,xy=fit.actor(body,hid,heads);image=crop(atlas,rec['body_rect'])
                    image.alpha_composite(heads[f'h{hid:02}-{rec["variant"]}'][0],tuple(xy))
                    if rec['front_rect']:image.alpha_composite(crop(front,rec['front_rect']))
                    self.assertEqual(image.tobytes(),expected.tobytes(),(slug,pose,hid))
                if rec['weapon_hand_front_rect']:
                    self.assertEqual(crop(front,rec['weapon_hand_front_rect']).tobytes(),fit.weapon_hand_front(body).tobytes())
            source=json.loads((root/'source/provenance.json').read_text())
            self.assertEqual(source['master_sha256'],hashlib.sha256((fit.HERE/source['master']).read_bytes()).hexdigest())

    def test_action_hand_slots_and_source_sequences(self):
        for slug,(_,heads,bodies,weapons,nso,ref,_) in self.sets.items():
            for pid in (0,16):
                for branch in ('stand','fly'):
                    frames,_=fit.animation.basic_sequence(pid,branch,{p:dict(hands=b['hands']) for p,b in bodies.items()},nso,ref)
                    source=nso.action(pid,*ref[:3],ref[4],branch)
                    self.assertEqual([f['pose'] for f in frames if f.get('source_step') is not None],[f['pose'] for f in source])
                    for frame in frames:
                        image,places=fit.render_pose(bodies[frame['pose']],1,heads,frame,nso,frame.get('preview_branch',branch))
                        for p in places:
                            if 'grip_slot' not in p:continue
                            self.assertLessEqual(max(abs(v) for v in p['grip_error']),3 if p['image']==268 else 0,(slug,frame['pose'],p))
                            for side,slot in [('b',p['grip_slot'])]+([('a',p['string_slot'])] if 'string_slot' in p else []):
                                x,y=[p['xy'][i]+slot[i] for i in (0,1)]
                                self.assertGreater(bodies[frame['pose']]['layer'].getpixel((x,y))[3],0,(slug,frame['pose'],side))
                            hand=fit.weapon_hand_front(bodies[frame['pose']])
                            for y in range(192):
                                for x in range(192):
                                    if hand.getpixel((x,y))[3]:self.assertEqual(image.getpixel((x+64,y+30)),hand.getpixel((x,y)),(slug,frame['pose']))
            for wid,w in weapons.items():
                self.assertEqual(w['image'].tobytes(),fit.animation.weapon_image(int(wid),nso).tobytes())

    def test_foreground_masks_keep_full_fists_without_cloth(self):
        for slug,(_,heads,bodies,*_) in self.sets.items():
            for pose in (12,19,21,28):
                body=bodies[pose];x,y=body['hands']['a']
                # Every opaque palm pixel survives; sleeve/cloth outside the authored polygon stays behind.
                for yy in range(y-4,y+5):
                    for xx in range(x-4,x+5):
                        if body['layer'].getpixel((xx,yy))[3]:self.assertEqual(body['front'].getpixel((xx,yy)),body['layer'].getpixel((xx,yy)),(slug,pose))
                self.assertIsNone(ImageChops.subtract(body['front'].getchannel('A'),body['layer'].getchannel('A')).getbbox())
            self.assertGreater(len({tuple(b['entry']['head_fits']['h01']) for b in bodies.values()}),10)

    def test_demo_gifs_and_frame_sheets_keep_source_duration(self):
        for slug in self.sets:
            root=fit.ROOT/'art/characters/player'/slug/'demo'
            for kind in ('sword','bow'):
                with Image.open(root/f'{kind}-basic.gif') as gif:
                    duration=sum(gif.seek(i) or gif.info['duration'] for i in range(gif.n_frames))
                    self.assertEqual(duration,11200 if kind=='sword' else 12880)
                    self.assertTrue((root/f'{kind}-frames.png').is_file())
            with Image.open(root/'idle.gif') as gif:
                self.assertEqual([gif.seek(i) or gif.info['duration'] for i in range(gif.n_frames)],[500,1000]*4)
                if slug=='kim-long':
                    gif.seek(0);decoded=gif.convert('RGB')
                    _,heads,bodies,*_=self.sets[slug]
                    actor,_=fit.actor(bodies[0],fit.HEADS[0],heads);checked=0
                    for y in range(192):
                        for x in range(192):
                            r,g,b,a=actor.getpixel((x,y))
                            if a and g>r*1.15 and b>r*1.15 and g>=b*.7 and max(r,g,b)-min(r,g,b)>45:
                                r,g,b=decoded.getpixel((x+44,y+46))
                                self.assertGreater(g,r*1.15);self.assertGreater(b,r*1.15);checked+=1
                    self.assertGreater(checked,0)


if __name__=='__main__':unittest.main()
