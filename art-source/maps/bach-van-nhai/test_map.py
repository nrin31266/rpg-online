"""Map05 authoring regressions; static data/image checks never prove Unity runtime."""
import unittest,hashlib,json
from collections import Counter
from PIL import Image,ImageChops
import build
import renderer as r

class MountainReview(unittest.TestCase):
    @classmethod
    def setUpClass(cls):cls.data=r.load();cls.d=cls.data['layout'];cls.s=cls.data['scene']
    def test_candidate_groups_slots_and_missing_art_are_honest(self):
        self.assertEqual(build.validate(self.data)['slots'],20)
        self.assertEqual(Counter((p['mob_id'],p['level']) for p in self.d['mob_placements']),{(134,10):6,('doat_mach_tac',13):14})
        self.assertEqual([g['id'] for g in self.d['mob_groups']],[f'BV{i}' for i in range(1,9)])
        self.assertEqual(set(self.s['mobs']),{'134'});self.assertEqual(self.s['missing_mob_art']['doat_mach_tac']['status'],'MISSING_ART')
        self.assertFalse(self.d['npc_markers']);self.assertEqual(self.data['approval']['status'],'APPROVED_ARTWORK')
    def test_safe_anchor_gates_and_quest_contract(self):
        self.assertEqual(sum(p['id']=='SafeAnchor' for p in self.d['spawns']),1)
        self.assertEqual([q['world_units'] for q in self.d['safe_entries']],[8,8])
        self.assertEqual(self.d['entry_gate'],dict(quest='Q8Completed',min_level=8))
        self.assertEqual(self.d['exits'][1]['gate'],dict(quest='Q8Completed',min_level=12))
        self.assertEqual([q['target'] for q in self.d['exits']],['truc-anh-lam','xich-nham-coc'])
        self.assertEqual(self.d['quest_contract']['Q10']['giver'],'Lâm Bá')
        self.assertIn('OPEN',self.d['quest_contract']['Q11']);self.assertNotIn('item_placements',self.d)
        for p in self.d['quest_markers']:self.assertIn('environmental clue only',p['role'])
    def test_ground_and_flying_regions_do_not_invent_navigation(self):
        for g in self.d['mob_groups']:
            a,b=g['walk_region_px'];y=g['feet_y_px']
            self.assertGreaterEqual(g['home_region_px'][0],a);self.assertLessEqual(g['home_region_px'][1],b)
            for x in range(a,b,12):self.assertTrue(r.supports(self.d,[x,y]) and r.clear(self.d,[x,y]))
            if g['mob_id']==134:
                self.assertIn('fly_region_px',g)
                for p in self.d['mob_placements']:
                    if p['group_id']==g['id']:self.assertEqual(p['support_px'][1]-p['feet_px'][1],96)
            else:self.assertIn('no jump/fall/drop',g['ai'])
    def test_overlap_has_both_floors_and_opaque_rock(self):
        self.assertEqual(len(self.d['overlap_regions']),3)
        for reg in self.d['overlap_regions']:
            x=reg['sample_x'];low=reg['lower_y_px'];high=next(p['y_px'] for p in reg['upper_profile'] if p['x_span_px'][0]<=x<p['x_span_px'][1])
            self.assertGreaterEqual(low-high,139)
            self.assertTrue(r.supports(self.d,[x,low]) and r.supports(self.d,[x,high]) and r.clear(self.d,[x,low]))
            self.assertEqual(r.layer_crop(self.data,reg['id']+'_upper',(x-30,low-139,x+30,low)).getchannel('A').getextrema(),(255,255))
        bad=json.loads(json.dumps(self.d));q=self.d['overlap_regions'][0];x=q['sample_x'];y=q['lower_y_px'];bad['solid_regions'].append(dict(rect_px=[x-60,y-200,120,201]));self.assertFalse(r.clear(bad,[x,y]))
    def test_collision_is_explicit_not_generated_from_visual(self):
        for l in self.d['visual_layers']:self.assertFalse(l['auto_generate_collision']);self.assertIsNone(l['body_collider'])
        for q in self.d['overlap_surfaces']:
            e=q['geometry'];x=(e['x_min_px']+e['x_max_px'])//2;y=e['y_px']
            self.assertTrue(r.shared.support_query(q,x,y-1,y+1));self.assertFalse(r.shared.support_query(q,x,y+1,y-1));self.assertFalse(q['collision']['allow_dropthrough'])
            self.assertFalse(r.shared.blocked_body(q,(x-30,y+20,x+30,y+160)))
    def test_routes_have_supported_returns_without_new_climb(self):
        self.assertEqual(set(self.d['routes']),{'lower_pass','upper_loop_A','upper_loop_B','upper_loop_C','overlook_spur'})
        for q in self.d['route_links']:
            for p in [q['a_px'],q['b_px']]:self.assertTrue(r.supports(self.d,p) and r.clear(self.d,p),q['id'])
            self.assertIn(q['action'],['walk','jump','fall'])
            if q['bidirectional']:self.assertLessEqual(abs(q['a_px'][1]-q['b_px'][1]),216)
        for e in self.d['exits']:
            x,y,w,h=e['trigger_rect_px'];self.assertTrue(r.supports(self.d,[x+w//2,y+h]) and r.clear(self.d,[x+w//2,y+h]))
    def test_alpha_cluster_grid_and_repeat_seams(self):
        silhouettes=[]
        for n in self.s['local_modules']:
            im=self.data['assets'][n];self.assertEqual(im.mode,'RGBA');self.assertLessEqual(set(im.getchannel('A').getdata()),{0,255})
            restored=im.resize((im.width//3,im.height//3),Image.Resampling.NEAREST).resize(im.size,Image.Resampling.NEAREST)
            self.assertEqual(restored.tobytes(),im.tobytes(),n)
            if n.startswith('cliff_mass'):silhouettes.append(hashlib.sha256(im.getchannel('A').tobytes()).hexdigest())
        self.assertEqual(len(set(silhouettes)),3)
        for prefix,names in [('body',[f'rock_body_{i}' for i in range(3)]),('top',['rock_top_middle','rock_top_v1','rock_top_v2'])]:
            for n in names:
                im=self.data['assets'][n]
                self.assertEqual(im.crop((0,0,3,72)).tobytes(),im.crop((69,0,72,72)).tobytes(),n)
    def test_module_references_no_duplicates_or_nso_art(self):
        self.assertEqual(set(self.s['local_modules']),{p.stem for p in (r.PACKAGE/'sprites').glob('*.png')})
        used={p['asset'] for k in ['placements','material_placements','ground_details','geology_fields'] for p in self.s[k]}|{p['module'] for l in self.d['visual_layers'] for p in l['tiles'] if p['module']}|{f'falls_{p}_{i}' for p in ['top','body','foot','impact'] for i in range(4)}|{f'falls_body_s{j}_{i}' for j in [1,2] for i in range(4)}
        self.assertEqual(used,set(self.s['asset_catalog']))
        hashes=[v['sha256'] for n,v in self.s['asset_catalog'].items() if n in self.s['local_modules']];self.assertEqual(len(hashes),len(set(hashes)))
        for n,rec in self.data['approval']['artwork_records'].items():
            self.assertEqual(list(self.data['assets'][n].getbbox()),rec['bbox_px'])
        for catalog in [self.s['asset_catalog'],self.s['mobs'],self.d['tile_catalog']]:
            for rec in catalog.values():self.assertNotIn('references/nso',rec['path']);self.assertEqual(build.sha((r.ROOT/rec['path']).read_bytes()),rec['sha256'])
    def test_cell_coverage_boundaries_and_clipped_materials(self):
        W,H=self.d['dimensions']['native_px']
        for l in self.d['visual_layers']:
            coords=[tuple(q['xy_px']) for q in l['tiles']];self.assertEqual(len(coords),len(set(coords)))
            for x in {x for x,y in coords}:
                ys=sorted(y for xx,y in coords if xx==x);self.assertEqual(ys,list(range(min(ys),H,72)))
        ground=r.terrain(self.data);detail=r.material_detail(self.data,ground)
        self.assertEqual(ImageChops.multiply(detail.getchannel('A'),ImageChops.invert(ground.getchannel('A'))).getextrema(),(0,0))
        for p in self.s['placements']:
            im=self.data['assets'][p['asset']]
            if p.get('crop_px'):im=im.crop(tuple(p['crop_px']))
            x,y=p['xy_px'];self.assertGreaterEqual(x,0);self.assertGreaterEqual(y,0);self.assertLessEqual(x+im.width,W);self.assertLessEqual(y+im.height,H)
    def test_surface_prop_contact_is_continuously_supported(self):
        for p in self.s['placements']:
            if p['group']!='surface_props':continue
            im=self.data['assets'][p['asset']];x,y=p['xy_px']
            for xx in range(im.width):
                if im.getpixel((xx,im.height-1))[3]:self.assertTrue(r.supports(self.d,[x+xx,y+im.height]),(p['asset'],x+xx,y+im.height))

    def test_approved_environment_preserves_gameplay_proposal_and_recipes(self):
        a=self.data['approval']
        self.assertEqual(a['version'],'bach-van-nhai-approved-v1')
        for n in ['layout','scene']:
            self.assertEqual(build.sha((r.PACKAGE/(n+'.json')).read_bytes()),a[n+'_sha256'])
        self.assertEqual(build.sha(build.canonical(self.d)),a['gameplay_proposal_sha256'])
        self.assertEqual(self.d['dimensions']['native_px'],[17280,4032])
        self.assertEqual(a['missing_art']['status'],'PENDING_MISSING_ART')
        self.assertEqual(a['missing_art']['candidate_slots'],14)
        self.assertEqual(a['runtime'],'PENDING_NOT_IMPORTED')

    def test_connected_geology_and_unique_backgrounds(self):
        fields=self.s['geology_fields'];self.assertEqual(len(fields),5)
        self.assertEqual([p['xy_px'] for p in fields],[[i*3456,1008] for i in range(5)])
        for p in fields:self.assertEqual(self.data['assets'][p['asset']].getchannel('A').getextrema(),(255,255))
        # Weathered faces legitimately contain more local contrast than P02's
        # bedding. A module join must not be a stronger stripe than nearby
        # native logical-column transitions; a fabricated full-height seam fails.
        def jump_fraction(a,x,b,xx):
            return sum(max(abs(c-d) for c,d in zip(a.getpixel((x,y))[:3],b.getpixel((xx,y))[:3]))>12 for y in range(0,a.height,3))/(a.height//3)
        for left,right in zip(fields,fields[1:]):
            a=self.data['assets'][left['asset']];b=self.data['assets'][right['asset']]
            neighbours=[jump_fraction(a,x,a,x+3) for x in range(a.width-49,a.width-1,3)]
            neighbours += [jump_fraction(b,x,b,x+3) for x in range(0,48,3)]
            limit=max(neighbours)+.01
            self.assertLessEqual(jump_fraction(a,a.width-1,b,0),limit)
            broken=b.crop((0,0,3,b.height));broken.paste((255,0,255,255),(0,0,3,b.height))
            self.assertGreater(jump_fraction(a,a.width-1,broken,0),limit)
        for group in ['far_background','mid_background']:
            self.assertEqual(len({p['asset'] for p in self.s['placements'] if p['group']==group}),5)

    def test_water_is_continuous_across_contacts_and_phases(self):
        fall=self.d['water']['falls'][0];x=fall['x_px'];top=fall['top_px'];bottom=fall['bottom_px']
        rect=[x,top+144,fall['width_px'],bottom-top-192]
        phases=[]
        for phase in range(4):
            im=r.water_overlay(self.data,phase,rect[:2],rect[2:]);phases.append(build.sha(im.tobytes()))
            for y in range(im.height):
                self.assertTrue(any(im.getpixel((xx,y))[3] for xx in range(100,190)),(phase,y))
        self.assertEqual(len(set(phases)),4)
        for n in ['falls','cliff-mass','upper-east']:
            with Image.open(r.PACKAGE/f'review/closeup-{n}.png') as im:self.assertEqual(im.width,1920)

    def test_approval_owns_current_catalog_and_29_rock_placements(self):
        a=self.data['approval']
        self.assertEqual(len(a['artwork_records']),9);self.assertEqual(len(a['rock_material']['placements']),29)
        raw=r.read(r.PACKAGE/'scene.json')
        self.assertEqual(dict(self.s,asset_catalog=raw['asset_catalog']),raw)
        self.assertEqual(self.data['effective_asset_catalog'],dict(raw['asset_catalog'],**a['artwork_records']))
        for p,h in a['locked_outputs'].items():self.assertEqual(build.sha((r.ROOT/p).read_bytes()),h,p)
        with Image.open(r.PACKAGE/'review/panorama.png') as im:
            self.assertEqual(build.sha(im.convert('RGBA').tobytes()),a['panorama_rgba_sha256'])

    def test_refined_material_contact_and_palette(self):
        import draw_modules as drawing
        for n in self.data['approval']['rock_material']['module_names']:
            im=self.data['assets'][n]
            self.assertEqual(list(im.getbbox()),self.data['approval']['artwork_records'][n]['bbox_px'])
            colors=im.getcolors(1024);self.assertIsNotNone(colors);self.assertLessEqual(len(colors),110)
            if n.startswith('geology_field'):self.assertEqual(im.getchannel('A').getextrema(),(255,255))
        # This contact-only helper is required to retain the approved outer pixels.
        rock=self.data['assets']['large_boulder'];contact=drawing._boulder_contact_master()
        self.assertEqual(rock.getchannel('A').tobytes(),contact.getchannel('A').tobytes())
        self.assertFalse(any(p[:3]==(0,0,0) and p[3] for p in rock.getdata()))

    def test_current_dependencies_and_unique_package(self):
        self.assertEqual({p.name for p in build.SOURCE.iterdir()}, {'build.py','renderer.py','draw_modules.py','test_map.py','source.md'})
        self.assertEqual(build.inputs(self.data),self.data['approval']['input_sha256'])
        self.assertTrue(all('references/nso' not in p for p in build.inputs(self.data)))
        self.assertEqual(set(build.references(self.data)),set(self.data['effective_asset_catalog']))
        paths={str(p.relative_to(r.ROOT)) for p in (r.PACKAGE/'review').rglob('*') if p.is_file()}
        self.assertEqual(paths,{p for p in self.data['approval']['locked_outputs'] if '/review/' in p})
        hashes=[build.sha((r.ROOT/p).read_bytes()) for p in paths]
        self.assertEqual(len(hashes),len(set(hashes)),'Duplicate retained review')

    def test_approval_rejects_corrupt_generated_output_before_write(self):
        pending={r.ROOT/p:(r.ROOT/p).read_bytes() for p in self.data['approval']['locked_outputs']}
        target=r.PACKAGE/'sprites/geology_field_0.png';original=pending[target]
        pending[target]=original+b'bad'
        with self.assertRaisesRegex(AssertionError,'Approved output differs'):build.approved(self.data,pending)
        self.assertEqual(target.read_bytes(),original)

    def test_checksum_guard_rejects_dirty_or_unlocked_files(self):
        from pathlib import Path
        from tempfile import TemporaryDirectory
        with TemporaryDirectory() as tmp:
            root=Path(tmp);pkg=root/'art/maps/bach-van-nhai';src=root/'art-source/maps/bach-van-nhai';pkg.mkdir(parents=True);src.mkdir(parents=True)
            f=pkg/'approval.json';f.write_bytes(b'approved');ledger=pkg/'SHA256SUMS'
            ledger.write_text(build.sha(f.read_bytes())+'  '+str(f.relative_to(root))+'\n')
            build.checksum_guard(root)
            f.write_bytes(b'changed')
            with self.assertRaisesRegex(AssertionError,'Checksum differs'):build.checksum_guard(root)
            f.write_bytes(b'approved');(src/'unexpected.py').write_text('unexpected')
            with self.assertRaisesRegex(AssertionError,'Missing checksum lock'):build.checksum_guard(root)

    def test_dirty_guard_precedes_generation_and_writes(self):
        from unittest.mock import patch
        with patch.object(build,'checksum_guard',side_effect=AssertionError('dirty')),patch.object(build,'generated') as gen,patch.object(build,'write_outputs') as write:
            with self.assertRaisesRegex(AssertionError,'dirty'):build.run()
            gen.assert_not_called();write.assert_not_called()

    def test_h01_native_and_overlap_review(self):
        actor=self.data['actor'];ax,ay=self.data['anchor'];self.assertEqual(actor.size,(192,192));self.assertEqual([ax,ay],[96,164])
        with Image.open(r.PACKAGE/'review/overlap-h01.png') as src:board=src.convert('RGBA')
        for row,reg in enumerate(self.d['overlap_regions']):
            x=reg['sample_x'];low=reg['lower_y_px'];high=next(p['y_px'] for p in reg['upper_profile'] if p['x_span_px'][0]<=x<p['x_span_px'][1])
            for col,y in enumerate([high,low]):
                ox=col*1296+648-ax;oy=row*1152+y-(low-936)-ay;piece=board.crop((ox,oy,ox+192,oy+192));mask=actor.getchannel('A').point(lambda a:255 if a==255 else 0)
                self.assertEqual(Image.composite(piece,actor,mask).tobytes(),actor.tobytes())
        for n,q in self.s['zone_reviews'].items():
            with Image.open(r.PACKAGE/'review'/self.data['approval']['gameplay_review_outputs'][n]) as im:self.assertEqual(im.size,(1920,1080))
            self.assertTrue(r.supports(self.d,q['actor_feet_px']) and r.clear(self.d,q['actor_feet_px']))
    def test_checksum_png_and_water_gif_full_decode(self):
        for line in (r.PACKAGE/'SHA256SUMS').read_text().splitlines():
            h,p=line.split('  ',1);self.assertEqual(build.sha((r.ROOT/p).read_bytes()),h,p)
        for p in (r.PACKAGE/'review').glob('*.png'):
            with Image.open(p) as im:im.load();self.assertEqual(im.mode,'RGBA')
        with Image.open(r.PACKAGE/'review/waterfall-flow.gif') as im:
            self.assertEqual(im.n_frames,4);self.assertEqual(im.info['loop'],0)
            for i in range(4):im.seek(i);im.load();self.assertEqual(im.info['duration'],180);self.assertEqual(im.disposal_method,2)

if __name__=='__main__':unittest.main()
