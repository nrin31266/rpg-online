"""Focused static art/placement regressions. These are not Unity playtests."""
import hashlib,io,json,unittest
from pathlib import Path
from PIL import Image,ImageChops,ImageOps
import renderer as r
import build

class MeadowReview(unittest.TestCase):
    @classmethod
    def setUpClass(cls):cls.data=r.load();cls.d=cls.data['layout'];cls.s=cls.data['scene']
    def test_geometry_and_slot_contract(self):
        report=build.validate(self.data);self.assertEqual(report['mushroom_slots'],6);self.assertEqual(report['wolf_slots'],12)
        self.assertEqual([g['id'] for g in self.d['mob_groups']],[f'DS{i}' for i in range(1,11)])
    def test_entry_distance_uses_ppu_not_tile(self):
        d=self.d;self.assertEqual(d['dimensions']['cell_px']/d['dimensions']['ppu'],.75)
        self.assertEqual(d['safe_entry']['x_span_px'][1]/96,8)
        minwalk=min(g['walk_region_px'][0] for g in d['mob_groups'])
        self.assertGreater((minwalk-768)/96,6)
        self.assertEqual(sum(p['id']=='SafeAnchor' for p in d['spawns']),1)
        self.assertEqual(d['exits'][1]['gate'],dict(quest='Q6Completed',min_level=5))
    def test_quest_identity_and_no_fake_pickup(self):
        self.assertEqual([m['id'] for m in self.d['quest_markers']],['DS2_MushroomPatch','DS4_ExitTrail'])
        self.assertFalse(self.d['npc_markers']);self.assertNotIn('item_placements',self.d)
        self.assertEqual(self.d['quest_markers'][0]['group'],'DS2')
        self.assertEqual(self.d['quest_markers'][1]['group'],'DS4')
    def test_native_inputs_and_pixel_cluster_grid(self):
        self.assertEqual(self.data['actor'].size,(192,192));self.assertEqual(self.data['anchor'],[96,164])
        self.assertEqual(self.data['mobs']['53'].size,(102,78));self.assertEqual(self.data['mobs']['178'].size,(200,96))
        for n in self.s['local_modules']:
            im=self.data['assets'][n];self.assertEqual(im.mode,'RGBA');self.assertLessEqual(set(im.getchannel('A').getdata()),{0,255})
            # Same exception as Map01/02: binary native lettering on the sign plaque.
            if n not in self.s['native_lettering_modules']:
                self.assertTrue(all(v==(0,0) for v in ImageChops.difference(im,im.resize((im.width//3,im.height//3),Image.Resampling.NEAREST).resize(im.size,Image.Resampling.NEAREST)).getextrema()),n)
        for path,expected in self.s['actor']['inputs'].items():self.assertEqual(r.old.sha((r.ROOT/path).read_bytes()),expected)
    def test_overlap_has_no_hole_and_two_independent_tops(self):
        for reg in self.d['overlap_regions']:
            x=reg['sample_x'];low=reg['lower_y_px'];high=next(p['y_px'] for p in reg['upper_profile'] if p['x_span_px'][0]<=x<p['x_span_px'][1])
            self.assertTrue(r.supports(self.d,[x,high]) and r.supports(self.d,[x,low]))
            body=(x-30,low-139,x+30,low);upper=self.data['layers'][reg['id']+'_upper']
            self.assertEqual(upper.getchannel('A').crop(body).getextrema(),(255,255))
            self.assertTrue(r.clear(self.d,[x,low]))
            for e in [e for e in self.d['overlap_surfaces'] if e['visual_layer_id']==reg['id']+'_upper']:
                self.assertFalse(r.shared.blocked_body(e,body))
                y=e['geometry']['y_px'];xx=(e['geometry']['x_min_px']+e['geometry']['x_max_px'])//2
                self.assertTrue(r.shared.support_query(e,xx,y-1,y+1));self.assertFalse(r.shared.support_query(e,xx,y+1,y-1))
    def test_native_h01_pixels_visible_on_both_floors(self):
        with Image.open(r.PACKAGE/'review/overlap-h01.png') as src:board=src.convert('RGBA')
        actor=self.data['actor'];ax,ay=self.data['anchor']
        for row,reg in enumerate(self.d['overlap_regions']):
            x=reg['sample_x'];low=reg['lower_y_px']
            high=next(p['y_px'] for p in reg['upper_profile'] if p['x_span_px'][0]<=x<p['x_span_px'][1])
            for col,y in enumerate([high,low]):
                ox=col*1296+648-ax;oy=row*1152+y-600-ay
                for yy in range(actor.height):
                    for xx in range(actor.width):
                        pixel=actor.getpixel((xx,yy))
                        if pixel[3]==255:self.assertEqual(board.getpixel((ox+xx,oy+yy)),pixel)
    def test_source_of_collision_is_not_alpha(self):
        d=json.loads(json.dumps(self.d));reg=d['overlap_regions'][0];x=reg['sample_x'];low=reg['lower_y_px']
        d['solid_regions'].append(dict(rect_px=[x-60,low-200,120,201]))
        self.assertFalse(r.clear(d,[x,low]),'counterexample: full solid soil blocks low route')
        self.assertTrue(r.clear(self.d,[x,low]))
    def test_upper_loops_have_return_connections(self):
        for name in ['wolf_loop_A','wolf_loop_B']:
            links=[p for p in self.d['route_links'] if p['route']==name]
            self.assertGreaterEqual(len(links),10)
            self.assertTrue(any(p['action']=='jump' for p in links))
            self.assertTrue(any(p['action']=='fall' for p in links))
            self.assertTrue(all(r.supports(self.d,p['a_px']) and r.supports(self.d,p['b_px']) for p in links))
            self.assertTrue(all(p['a_px'][1]-p['b_px'][1]<=144 for p in links))
    def test_tree_root_contact_and_module_bounds(self):
        W,H=self.d['dimensions']['native_px']
        for p in self.s['placements']:
            im=self.data['assets'][p['asset']];x,y=p['xy_px']
            if p.get('crop_px'):im=im.crop(tuple(p['crop_px']))
            self.assertGreaterEqual(x,0);self.assertGreaterEqual(y,0);self.assertLessEqual(x+im.width,W);self.assertLessEqual(y+im.height,H)
            if p['asset'].startswith('flower_tree'):
                for xx in range(im.width):
                    if im.getpixel((xx,im.height-1))[3]:self.assertTrue(r.supports(self.d,[x+xx,y+im.height]),(p['asset'],x+xx,y+im.height))
    def test_camera_hero_has_ground_and_native_clearance(self):
        for k,(x,y,w,h) in self.s['cameras'].items():
            fx,fy=self.s['camera_actor_feet'][k];self.assertEqual([w,h],[1920,1080])
            self.assertTrue(x+96<=fx<x+w-96 and y+164<=fy<y+h-72)
            self.assertTrue(r.supports(self.d,[fx,fy]) and r.clear(self.d,[fx,fy]))

    def test_distinct_hills_and_orthogonal_step_budget(self):
        west,east=self.d['overlap_regions']
        self.assertEqual(len({p['y_px'] for p in west['upper_profile'] if p['x_span_px'][1]-p['x_span_px'][0]>=1000}),2)
        self.assertNotEqual([p['y_px'] for p in west['upper_profile']],[p['y_px'] for p in east['upper_profile']])
        for profile in [west['upper_profile'],east['upper_profile']]:
            self.assertTrue(all(abs(a['y_px']-b['y_px'])<=144 for a,b in zip(profile,profile[1:])))
        for g in self.d['mob_groups']:
            a,b=g['combat_bay_px'];self.assertGreaterEqual((b-a)/96,12)
            for x in range(a+48,b-47,24):self.assertTrue(r.supports(self.d,[x,g['feet_y_px']]),g['id'])
    def test_landmark_and_original_tree_silhouettes(self):
        landmark=self.s['landmark'];self.assertIsNone(landmark['quest_effect'])
        self.assertTrue(r.supports(self.d,landmark['feet_px']))
        masks=[]
        for kind in ['wide','leaning','branches','bloom','ancient']:
            alpha=self.data['assets']['flower_tree_'+kind].getchannel('A')
            masks.append(alpha.resize((96,96),Image.Resampling.NEAREST).tobytes())
        self.assertEqual(len(set(masks)),5,'not merely recolors or resized copies')
    def test_surface_prop_contacts_follow_their_real_floor(self):
        for p in self.s['placements']:
            if p['group']!='surface_props' or p['asset'].startswith('sign_'):continue
            im=self.data['assets'][p['asset']];x,y=p['xy_px']
            # Real last-row alpha, not a generous bbox or merely the centre anchor.
            contact=[xx for xx in range(im.width) if im.getpixel((xx,im.height-1))[3]]
            self.assertTrue(contact,p['asset'])
            for xx in contact:self.assertTrue(r.supports(self.d,[x+xx,y+im.height]),(p['asset'],x+xx,y+im.height))
    def test_mob_pixels_stay_visible_over_all_scenery(self):
        with Image.open(r.PACKAGE/'review/panorama.png') as src:panorama=src.convert('RGBA')
        for p in self.d['mob_placements']:
            im=self.data['mobs'][str(p['mob_id'])]
            if p['facing']=='left':im=ImageOps.mirror(im)
            root=self.s['mobs'][str(p['mob_id'])]['anchor_px'];x=p['feet_px'][0]-root[0];y=p['feet_px'][1]-root[1]
            piece=panorama.crop((x,y,x+im.width,y+im.height))
            for yy in range(im.height):
                for xx in range(im.width):
                    pixel=im.getpixel((xx,yy))
                    if pixel[3]==255:self.assertEqual(piece.getpixel((xx,yy)),pixel,p['id'])
    def test_review_decode_and_water_timing(self):
        for p in (r.PACKAGE/'review').glob('*'):
            with Image.open(p) as im:
                for n in range(getattr(im,'n_frames',1)):im.seek(n);im.load()
        with Image.open(r.PACKAGE/'review/stream-flow.gif') as im:
            self.assertEqual(im.n_frames,4);self.assertEqual(im.info['loop'],0)
            duration=0;frames=[]
            for i in range(im.n_frames):
                im.seek(i);im.load();self.assertEqual(im.disposal_method,2);duration+=im.info['duration'];frames.append(im.convert('RGB'))
            self.assertEqual(duration,960)
            x,y,w,h=self.d['water']['bounds_px'];allowed=(x-1944,y-1224,x+w-1944,y+h-1224)
            for f in frames[1:]:
                box=ImageChops.difference(frames[0],f).getbbox();self.assertIsNotNone(box)
                self.assertTrue(box[0]>=allowed[0] and box[1]>=allowed[1] and box[2]<=allowed[2] and box[3]<=allowed[3])
    def test_approved_artwork_inputs_geometry_and_render_lock(self):
        data=self.data;approval=r.read(r.PACKAGE/'approval.json')
        pending=build.generated(data);build.approved(data,pending)
        self.assertEqual(approval['version'],'suong-hoa-nguyen-approved-v2')
        self.assertEqual(approval['panorama_sha256'],r.read(Path(__file__).parent/'approvals/height-v1-change.json')['preview_panorama_sha256'])
        # Negative case exercises the write gate without touching an on-disk PNG.
        altered=dict(pending);path=r.PACKAGE/'sprites/flower_tree_ancient.png'
        im=data['assets']['flower_tree_ancient'].copy();im.putpixel((720,1149),(255,0,0,255))
        altered[path]=r.png(im)
        with self.assertRaisesRegex(AssertionError,'approved output differs'):build.approved(data,altered)
        changed=dict(approval,gameplay_content_sha256='0'*64)
        with self.assertRaises(AssertionError):build.approved(data,pending,changed)

    def test_dependency_closure_generator_and_no_obsolete_artifacts(self):
        build.references(self.data)
        import draw_modules
        generated=draw_modules.assets()
        self.assertEqual(set(generated),set(self.s['local_modules']))
        self.assertEqual(len(generated),28)
        for n,im in generated.items():self.assertEqual(r.png(im),(r.PACKAGE/'sprites'/f'{n}.png').read_bytes(),n)
        self.assertEqual({p.name for p in Path(__file__).parent.iterdir()},
            {'build.py','renderer.py','draw_modules.py','test_map.py','source.md','approvals'})
        expected={Path(p).name for p in r.read(r.PACKAGE/'approval.json')['locked_outputs'] if '/review/' in p}
        self.assertEqual({p.name for p in (r.PACKAGE/'review').iterdir()},expected)
        self.assertFalse(any(n.startswith('before-') or 'comparison' in n for n in expected))
        # Each lower cap retains alpha and both 9px seam margins of its shared input.
        for i in range(3):
            im=self.data['assets'][f'meadow_lower_cap_{i}']
            with Image.open(r.ROOT/f'art/maps/van-khe-thon/sprites/terrain/lower_cap_{i}.png') as src:shared=src.convert('RGBA')
            self.assertEqual(im.getchannel('A').tobytes(),shared.getchannel('A').tobytes())
            for box in [(0,0,9,72),(63,0,72,72)]:self.assertEqual(im.crop(box).tobytes(),shared.crop(box).tobytes())

    def test_manifest_refs_and_checksum(self):
        m=r.read(r.PACKAGE/'manifest.json');self.assertEqual(m['status'],'APPROVED_ARTWORK')
        for p,h in m['shared_dependencies'].items():self.assertEqual(r.old.sha((r.ROOT/p).read_bytes()),h,p)
        for p,h in m['outputs'].items():self.assertEqual(r.old.sha((r.ROOT/p).read_bytes()),h,p)
        for line in (r.PACKAGE/'SHA256SUMS').read_text().splitlines():
            h,p=line.split('  ',1);self.assertEqual(r.old.sha((r.ROOT/p).read_bytes()),h,p)

if __name__=='__main__':unittest.main()
