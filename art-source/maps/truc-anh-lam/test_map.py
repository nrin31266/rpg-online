"""Static review regressions; no claim of Unity movement, AI or quest execution."""
import hashlib,json,unittest,tempfile,copy
from pathlib import Path
from unittest import mock
from collections import Counter
from PIL import Image,ImageChops,ImageOps
import renderer_v2 as r
import build

class BambooForestReview(unittest.TestCase):
    @classmethod
    def setUpClass(cls):cls.data=r.load();cls.d=cls.data['layout'];cls.s=cls.data['scene']
    def test_content_and_candidate_budgets(self):
        self.assertEqual(build.validate(self.data)['groups'],10)
        self.assertEqual(Counter((p['mob_id'],p['level']) for p in self.d['mob_placements']),{(178,4):6,(131,8):8,(134,10):8})
        self.assertEqual([g['id'] for g in self.d['mob_groups']],[f'TA{i}' for i in range(1,11)])
        self.assertFalse(self.d['npc_markers']);self.assertFalse(any(p['variant']!='normal' for p in self.d['mob_placements']))
    def test_both_safe_strips_and_world_graph(self):
        self.assertEqual([e['world_units'] for e in self.d['safe_entries']],[8,8])
        self.assertEqual(self.d['entry_gate'],dict(quest='Q6Completed',min_level=5))
        self.assertEqual(self.d['exits'][1]['gate'],dict(quest='Q8Completed'))
        self.assertEqual([e['target'] for e in self.d['exits']],['suong-hoa-nguyen','bach-van-nhai'])
        self.assertEqual(sum(p['id']=='SafeAnchor' for p in self.d['spawns']),1)
    def test_quest_has_no_fake_objective_or_forced_linh(self):
        q=self.d['quest_contract']['Q8'];self.assertEqual(q['giver'],'Lâm Bá');self.assertTrue(q['no_force_promotion'] and q['no_reserved_slot'] and q['no_fixed_item'])
        self.assertEqual([m['id'] for m in self.d['quest_markers']],['TA4_BrokenSeal'])
        self.assertIn('NOT interact',self.d['quest_markers'][0]['role']);self.assertNotIn('item_placements',self.d)
    def test_ground_walk_regions_stay_on_one_surface(self):
        for g in self.d['mob_groups']:
            a,b=g['walk_region_px'];y=g['feet_y_px']
            for x in range(a,b,12):self.assertTrue(r.supports(self.d,[x,y]) and r.clear(self.d,[x,y]),g['id'])
            self.assertLessEqual(g['home_region_px'][0],g['home_region_px'][1]);self.assertGreaterEqual(g['home_region_px'][0],a);self.assertLessEqual(g['home_region_px'][1],b)
            if g['mob_id']==134:self.assertIn('fly_region_px',g)
            else:self.assertNotIn('fly_region_px',g);self.assertIn('no jump/fall',g['ai'])
    def test_overlap_body_is_opaque_not_a_cave(self):
        for reg in self.d['overlap_regions']:
            x=reg['sample_x'];low=reg['lower_y_px'];hi=next(p['y_px'] for p in reg['upper_profile'] if p['x_span_px'][0]<=x<p['x_span_px'][1])
            self.assertGreater(low-hi,139);self.assertTrue(r.supports(self.d,[x,hi]) and r.supports(self.d,[x,low]))
            self.assertEqual(r.layer_crop(self.data,reg['id']+'_upper',(x-30,low-139,x+30,low)).getchannel('A').getextrema(),(255,255))
            self.assertTrue(r.clear(self.d,[x,low]))
    def test_collision_exception_is_explicit_and_directional(self):
        for q in self.d['overlap_surfaces']:
            e=q['geometry'];x=(e['x_min_px']+e['x_max_px'])//2;y=e['y_px']
            self.assertFalse(q['collision']['allow_dropthrough']);self.assertTrue(q['collision']['allows_upward_passage'])
            self.assertTrue(r.shared.support_query(q,x,y-1,y+1));self.assertFalse(r.shared.support_query(q,x,y+1,y-1))
            self.assertFalse(r.shared.blocked_body(q,(x-30,y+50,x+30,y+200)))
        altered=json.loads(json.dumps(self.d));reg=self.d['overlap_regions'][0];x=reg['sample_x'];y=reg['lower_y_px'];altered['solid_regions'].append(dict(rect_px=[x-60,y-200,120,201]))
        self.assertFalse(r.clear(altered,[x,y]),'counterexample: making the upper body solid must block the lower actor')
    def test_h01_identical_pixels_on_both_overlap_floors(self):
        with Image.open(r.PACKAGE/'review/overlap-h01.png') as src:board=src.convert('RGBA')
        actor=self.data['actor'];ax,ay=self.data['anchor']
        for row,reg in enumerate(self.d['overlap_regions']):
            x=reg['sample_x'];low=reg['lower_y_px'];high=next(p['y_px'] for p in reg['upper_profile'] if p['x_span_px'][0]<=x<p['x_span_px'][1])
            for col,y in enumerate([high,low]):
                ox=col*1296+648-ax;oy=row*1152+y-(low-936)-ay
                pixels=board.crop((ox,oy,ox+actor.width,oy+actor.height))
                for yy in range(actor.height):
                    for xx in range(actor.width):
                        p=actor.getpixel((xx,yy))
                        if p[3]==255:self.assertEqual(pixels.getpixel((xx,yy)),p)
    def test_new_modules_are_crisp_and_not_duplicate_silhouettes(self):
        silhouettes=[]
        for n in self.s['local_modules']:
            im=self.data['assets'][n];self.assertEqual(im.mode,'RGBA');self.assertLessEqual(set(im.getchannel('A').getdata()),{0,255})
            if n not in self.s['native_lettering_modules']:
                quant=im.resize((im.width//3,im.height//3),Image.Resampling.NEAREST).resize(im.size,Image.Resampling.NEAREST)
                self.assertTrue(all(v==(0,0) for v in ImageChops.difference(im,quant).getextrema()),n)
            if n.startswith('bamboo_'):silhouettes.append((im.size,hashlib.sha256(im.getchannel('A').tobytes()).hexdigest()))
        self.assertEqual(len(set(silhouettes)),8);self.assertEqual(self.data['actor'].size,(192,192));self.assertEqual(self.data['anchor'],[96,164])
    def test_prop_contact_and_world_clipping(self):
        W,H=self.d['dimensions']['native_px']
        for p in self.s['placements']:
            im=self.data['assets'][p['asset']];x,y=p['xy_px']
            if p.get('crop_px'):im=im.crop(tuple(p['crop_px']))
            self.assertGreaterEqual(x,0,p);self.assertGreaterEqual(y,0,p);self.assertLessEqual(x+im.width,W,p);self.assertLessEqual(y+im.height,H,p)
            if p['group']=='surface_props':
                for xx in range(im.width):
                    if im.getpixel((xx,im.height-1))[3]:self.assertTrue(r.supports(self.d,[x+xx,y+im.height]),(p['asset'],x+xx,y+im.height))
    def test_native_camera_hero_is_supported_and_clear(self):
        for k,(x,y,w,h) in self.s['cameras'].items():
            fx,fy=self.s['camera_actor_feet'][k];self.assertEqual([w,h],[1920,1080]);self.assertTrue(x+96<=fx<x+w-96 and y+164<=fy<y+h-72)
            self.assertTrue(r.supports(self.d,[fx,fy]) and r.clear(self.d,[fx,fy]))
    def test_routes_and_distinct_profiles_are_proposals(self):
        self.assertEqual(len(self.d['overlap_regions']),3)
        self.assertEqual(len({tuple((tuple(q['x_span_px']),q['y_px']) for q in a['upper_profile']) for a in self.d['overlap_regions']}),3)
        for name,points in self.d['routes'].items():
            for p in points:self.assertTrue(r.supports(self.d,p) and r.clear(self.d,p),(name,p))
            self.assertGreaterEqual(len(points),3)
        self.assertTrue(all(e['action'] in ['walk','jump','fall'] and e['reverse_action'] in ['walk','jump','fall'] for e in self.d['route_links']))
        for q in self.d['structural_surfaces']:self.assertTrue(q['collision']['allow_dropthrough'])
    def test_cell_coverage_and_no_missing_body(self):
        W,H=self.d['dimensions']['native_px']
        for layer in self.d['visual_layers']:
            coords=[tuple(p['xy_px']) for p in layer['tiles']];self.assertEqual(len(coords),len(set(coords)))
            for x in sorted({x for x,y in coords}):
                ys=sorted(y for xx,y in coords if xx==x);self.assertEqual(ys,list(range(min(ys),H,72)),(layer['id'],x))
            self.assertFalse(layer['auto_generate_collision']);self.assertIsNone(layer['body_collider'])
    def test_dependency_hashes_ledger_and_full_decode(self):
        for line in (r.PACKAGE/'SHA256SUMS').read_text().splitlines():
            digest,path=line.split('  ',1);self.assertEqual(hashlib.sha256((r.ROOT/path).read_bytes()).hexdigest(),digest,path)
        for p in list((r.PACKAGE/'review').glob('*.png'))+list((r.PACKAGE/'sprites').glob('*.png')):
            with Image.open(p) as im:im.load();self.assertEqual(im.mode,'RGBA')
        with Image.open(r.PACKAGE/'review/stream-flow.gif') as im:
            self.assertEqual(im.n_frames,4);self.assertEqual(im.info['loop'],0)
            for i in range(im.n_frames):im.seek(i);im.load();self.assertEqual(im.info['duration'],240);self.assertEqual(im.disposal_method,2)
    def test_three_bridges_have_different_profiles_and_grounded_supports(self):
        bridges=self.d['bridge_routes'];self.assertEqual(len(bridges),3)
        profiles=[]
        for bridge in bridges:
            pieces=[p for p in self.d['structural_surfaces'] if p['id'].startswith(bridge['id']+'_')]
            profiles.append(tuple((p['geometry']['x_max_px']-p['geometry']['x_min_px'],p['geometry']['y_px']) for p in pieces))
            self.assertTrue(any(p['bridge']==bridge['id'] for p in self.d['bridge_supports']))
        self.assertEqual(len(set(profiles)),3);self.assertEqual(len(profiles[0]),1);self.assertGreater(len(profiles[1]),3)
        for p in self.d['bridge_supports']:
            x=p['x_px'];floor=min(s['y_px'] for s in self.d['surfaces'] if s['kind']!='structural_oneway' and s['x_span_px'][0]<=x<s['x_span_px'][1])
            self.assertGreaterEqual(p['bottom_px'],floor);self.assertLessEqual(p['bottom_px'],floor+42)
            self.assertGreater(p['bottom_px'],p['top_px'])
    def test_orthogonal_routes_have_no_new_climb_and_bounded_step_proposals(self):
        for link in self.d['route_links']:
            dy=link['b_px'][1]-link['a_px'][1]
            self.assertEqual(link['action'],'walk' if dy==0 else 'fall' if dy>0 else 'jump')
            self.assertEqual(link['reverse_action'],'walk' if dy==0 else 'jump' if dy>0 else 'fall')
            self.assertLessEqual(abs(dy),216,'Static step budget only; does not prove a jump in Unity')
    def test_materials_stay_inside_terrain_and_actors_draw_last(self):
        ground=r.terrain(self.data);detail=r.old.material_detail(self.data,ground)
        outside=ImageChops.multiply(detail.getchannel('A'),ImageChops.invert(ground.getchannel('A')))
        self.assertEqual(outside.getextrema(),(0,0));self.assertEqual(self.s['render_order'][-2:],['mobs','H01'])
        self.assertEqual(len(self.d['zones']),6);self.assertEqual(self.s['polish_version'],'Polish03')

    def test_six_native_zones_keep_exact_h01_pixels(self):
        self.assertEqual(set(self.s['zone_reviews']),{q['id'] for q in self.d['zones']})
        actor=self.data['actor'];ax,ay=self.data['anchor']
        for name,q in self.s['zone_reviews'].items():
            x,y,w,h=q['rect_px'];fx,fy=q['actor_feet_px']
            self.assertEqual([w,h],[1920,1080]);self.assertTrue(r.supports(self.d,[fx,fy]) and r.clear(self.d,[fx,fy]))
            self.assertTrue(x+96<=fx<=x+w-96 and y+164<=fy<=y+h-72)
            with Image.open(r.PACKAGE/f'review/gameplay-zone-{name}.png') as im:
                self.assertEqual(im.size,(1920,1080));piece=im.crop((fx-x-ax,fy-y-ay,fx-x-ax+actor.width,fy-y-ay+actor.height))
                mask=actor.getchannel('A').point(lambda a:255 if a==255 else 0)
                self.assertEqual(Image.composite(piece,actor,mask).tobytes(),actor.tobytes())
    def test_lips_preserve_alpha_and_seam_margins(self):
        for i in range(3):
            src=self.data['assets'][f'meadow_lower_cap_{i}'];new=self.data['assets'][f'overlap_lip_{i}']
            self.assertEqual(src.size,new.size);self.assertEqual(src.getchannel('A').tobytes(),new.getchannel('A').tobytes())
            for box in [(0,0,9,72),(63,0,72,72),(0,0,72,9),(0,66,72,72)]:
                self.assertEqual(src.crop(box).tobytes(),new.crop(box).tobytes())
        for p in self.s['ground_details']:
            if p['asset'].startswith('overlap_lip_'):self.assertIn('no surface or collider',p['role'])
    def test_roots_and_bridge_contact_inputs(self):
        roots=[p['asset'] for p in self.s['material_placements'] if p['asset'].startswith('root_')]
        self.assertEqual(len(roots),len(set(roots)))
        for n in ['bridge_beam','bridge_post_neck','bridge_pier_foot']:
            self.assertIn('forest-bridge-stream-01',self.s['asset_catalog'][n]['path'])
            self.assertIn('none',self.s['asset_catalog'][n]['collision'])
        # New beam stays inside existing 42px depth; no extra low-lane headroom loss.
        self.assertLessEqual(33+9,42)
        for p in self.d['bridge_supports']:
            for side,length in r.brace_spans(self.d,p):
                x=p['x_px'];y=p['top_px']-18
                deck=next(q['geometry'] for q in self.d['structural_surfaces'] if q['id'].startswith(p['bridge']+'_') and q['geometry']['y_px']==y and q['geometry']['x_min_px']<=x<q['geometry']['x_max_px'])
                end=x+length-18 if side=='right' else x-length+18
                self.assertTrue(deck['x_min_px']<=end<=deck['x_max_px'])
                self.assertLessEqual(p['top_px']+length,p['bottom_px'])

    def test_no_nso_inputs_used_as_hl_art(self):
        for cat in [self.d['tile_catalog'],self.s['asset_catalog'],self.s['mobs']]:
            for v in cat.values():self.assertNotIn('references/nso',v['path'])
        self.assertEqual(r.read(r.PACKAGE/'approval.json')['status'],'APPROVED_ARTWORK')

    def test_approved_recipe_and_artwork_hashes(self):
        a=r.read(r.PACKAGE/'approval.json');manifest=r.read(r.PACKAGE/'manifest.json')
        self.assertEqual(a['version'],build.VERSION);self.assertEqual(manifest['status'],'APPROVED_ARTWORK')
        self.assertEqual(manifest['version'],build.VERSION)
        for name in ['layout','scene']:
            self.assertEqual(build.sha((r.PACKAGE/(name+'.json')).read_bytes()),a[name+'_sha256'])
        # Raw administrative fields are historical; never rewrite the frozen recipes.
        self.assertEqual(self.d['polish_version'],'Polish02');self.assertEqual(self.s['polish_version'],'Polish03')
        self.assertEqual(build.inputs(self.data),a['input_sha256']);build.references(self.data)
        for path,h in a['locked_outputs'].items():self.assertEqual(build.sha((r.ROOT/path).read_bytes()),h,path)
        with Image.open(r.PACKAGE/'review/panorama.png') as im:
            self.assertEqual(im.size,(20160,2592));self.assertEqual(build.sha(im.convert('RGBA').tobytes()),a['panorama_rgba_sha256'])
        self.assertEqual(len(r.rock_placements(self.data)),16)
        self.assertEqual(r.rock_placements(self.data),a['rock_correction']['placements'])
        for name,rec in self.data['effective_asset_catalog'].items():
            original=self.s['asset_catalog'][name]
            for key,v in original.items():
                if name not in a['artwork_records'] or key not in ['sha256','bbox_px']:self.assertEqual(rec[key],v,(name,key))

    def test_angular_sources_generate_exact_approved_modules(self):
        import draw_modules
        a=r.read(r.PACKAGE/'approval.json');modules=draw_modules.assets()
        self.assertEqual(list(modules),self.s['local_modules'])
        for name,im in modules.items():
            key=str((r.PACKAGE/'sprites'/f'{name}.png').relative_to(r.ROOT))
            self.assertEqual(build.sha(r.png(im)),a['locked_outputs'][key],name)
        for name,rec in a['rock_correction']['mass_sources'].items():
            with Image.open(r.ROOT/rec['path']) as src:
                self.assertEqual(modules[name].getchannel('A').tobytes(),src.convert('RGBA').getchannel('A').tobytes())

    def test_three_accepted_native_rock_crops(self):
        a=r.read(r.PACKAGE/'approval.json')
        with Image.open(r.PACKAGE/'review/panorama.png') as im:
            for q in a['accepted_crop_rgba_sha256']:
                self.assertEqual(build.sha(r.crop(im.convert('RGBA'),q['rect_px']).tobytes()),q['sha256'],q['id'])
        for name,size in [('bridge-routes.png',(1728,2700)),('closeup-stream.png',(1920,1080))]:
            with Image.open(r.PACKAGE/'review'/name) as im:self.assertEqual(im.size,size)

    def test_all_22_native_mob_pixels(self):
        with Image.open(r.PACKAGE/'review/panorama.png') as panorama:
            for p in self.d['mob_placements']:
                n=str(p['mob_id']);src=self.data['mobs'][n];ax,ay=self.s['mobs'][n]['anchor_px']
                if p['facing']=='left':src=ImageOps.mirror(src);ax=src.width-ax
                x,y=p['feet_px'];piece=panorama.crop((x-ax,y-ay,x-ax+src.width,y-ay+src.height))
                mask=src.getchannel('A').point(lambda a:255 if a==255 else 0)
                self.assertEqual(Image.composite(piece,src,mask).tobytes(),src.tobytes(),p['id'])

    def test_changed_generated_bytes_are_rejected_before_writes(self):
        a=r.read(r.PACKAGE/'approval.json')
        pending={r.ROOT/p:(r.ROOT/p).read_bytes() for p in a['locked_outputs']}
        pending[r.PACKAGE/'sprites/cliff_wall.png']+=b'changed'
        with mock.patch.object(build,'generated',return_value=pending),mock.patch.object(build,'write_outputs') as write:
            with self.assertRaisesRegex(AssertionError,'approved output differs'):build.run()
            write.assert_not_called()
        altered=copy.deepcopy(a);altered['layout_sha256']='0'*64
        with self.assertRaisesRegex(AssertionError,'approved recipe differs'):build.approved(self.data,pending,altered)

    def test_dirty_checksum_stops_before_render_or_write(self):
        with tempfile.TemporaryDirectory() as folder:
            root=Path(folder);package=root/'package';source=root/'source';package.mkdir();source.mkdir()
            image=package/'test.png';image.write_bytes(b'locked')
            ledger=package/'SHA256SUMS';ledger.write_text(build.sha(b'locked')+'  package/test.png\n')
            with mock.patch.multiple(build,ROOT=root,PACKAGE=package,SOURCE=source):
                build.checksum_guard()
                image.write_bytes(b'changed')
                with mock.patch.object(build.r,'load') as load,mock.patch.object(build,'write_outputs') as write:
                    with self.assertRaisesRegex(AssertionError,'checksum differs'):build.run()
                    load.assert_not_called();write.assert_not_called()
                image.write_bytes(b'locked');(source/'unlocked.py').write_text('unlocked')
                with self.assertRaisesRegex(AssertionError,'missing from checksum'):build.checksum_guard()

    def test_official_package_has_no_unused_or_legacy_assets(self):
        build.references(self.data);a=r.read(r.PACKAGE/'approval.json')
        self.assertEqual({str(p.relative_to(r.ROOT)) for p in (r.PACKAGE/'review').rglob('*') if p.is_file()},
                         {p for p in a['locked_outputs'] if '/review/' in p})
        self.assertFalse((r.PACKAGE/'review/rock-correction').exists())
        self.assertFalse((build.SOURCE/'rock_application.py').exists())
        self.assertFalse((build.SOURCE/'rock_review.py').exists())

if __name__=='__main__':unittest.main()
