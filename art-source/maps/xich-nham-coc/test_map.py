"""Approved Map06 authoring regressions; Unity/runtime acceptance remains pending."""
import hashlib,json,unittest,tempfile
from pathlib import Path
from collections import Counter,defaultdict
from PIL import Image,ImageChops
import build
import renderer as r
import draw_modules

class CanyonReview(unittest.TestCase):

    @classmethod
    def setUpClass(cls):
        cls.data=r.load();cls.d=cls.data['layout'];cls.s=cls.data['scene']

    def test_world_gates_and_open_quest_decisions(self):
        d=self.d
        self.assertEqual(d['entry_gate'],dict(quest='Q8Completed',min_level=12))
        self.assertEqual([(e['type'],e['target']) for e in d['exits']],
            [('EdgeExit','bach-van-nhai'),('SpecialGate','co-an-cam-dia')])
        self.assertEqual(d['exits'][1]['gate'],dict(quest='Q11Completed'))
        self.assertEqual([p['id'] for p in d['quest_markers']],['XN4_SealA','XN5_SealB','XN6_SealC','XN_HuyenMon_Outer'])
        for p in d['quest_markers'][:3]:self.assertIn('NOT restored-fragment',p['role'])
        self.assertIn('OPEN',d['quest_contract']['Q11']);self.assertNotIn('item_placements',d)
        self.assertFalse(d['npc_markers']);self.assertFalse(self.s['environment']['lava'])
        self.assertFalse(self.s['environment']['hazards']);self.assertFalse(self.s['environment']['water'])

    def test_candidate_population_and_missing_art(self):
        self.assertEqual(Counter((p['mob_id'],p['level']) for p in self.d['mob_placements']),{(222,13):12,(203,16):15})
        self.assertEqual({g['id'] for g in self.d['mob_groups']},{f'XN{i}' for i in range(1,10)})
        self.assertEqual({g['active_slot_candidates'] for g in self.d['mob_groups']},{3})
        self.assertFalse(self.s['mobs'])
        self.assertEqual(set(self.s['missing_mob_art']),{'222','203'})
        for p in self.d['mob_placements']:
            self.assertEqual(p['status'],'PROPOSED_MISSING_ART')
            self.assertTrue(r.supports(self.d,p['feet_px']) and r.clear(self.d,p['feet_px']))

    def test_no_spawns_or_patrol_in_safe_corridors(self):
        self.assertEqual(len(self.d['spawns']),1)
        anchor=self.d['spawns'][0];self.assertEqual(anchor['id'],'SafeAnchor');self.assertTrue(anchor['fixed'])
        for g in self.d['mob_groups']:
            a,b=g['walk_region_px']
            for safe in self.d['safe_entries']:
                lo,hi=safe['x_span_px'];self.assertTrue(b<=lo or a>=hi)
            for x in range(a,b,6):self.assertTrue(r.supports(self.d,[x,g['feet_y_px']]) and r.clear(self.d,[x,g['feet_y_px']]))
        for p in self.d['spawns']+self.d['quest_markers']:
            self.assertTrue(r.supports(self.d,p['feet_px']) and r.clear(self.d,p['feet_px']))

    def test_eight_safe_walkable_units_precede_the_gate_not_follow_it(self):
        gate=next(q for q in self.d['quest_markers'] if q['id']=='XN_HuyenMon_Outer')
        safe=next(q for q in self.d['safe_entries'] if q['id']=='gate_safe')
        trigger=next(q for q in self.d['exits'] if q['type']=='SpecialGate')
        x,y=gate['feet_px'];start=safe['x_span_px'][0]
        self.assertGreaterEqual(x-start,768)
        self.assertGreaterEqual(trigger['trigger_rect_px'][0]-start,768)
        for xx in range(start,x+1,6):self.assertTrue(r.supports(self.d,[xx,y]) and r.clear(self.d,[xx,y]))
        # Counting space beyond the portal would have passed a width-only test.
        bad_start=x-144
        self.assertGreater(self.d['dimensions']['native_px'][0]-bad_start,768)
        self.assertLess(x-bad_start,768)

    def test_routes_walk_on_surfaces_and_have_bounded_step_links(self):
        for q in self.d['route_links']:
            a,b=q['a_px'],q['b_px'];self.assertTrue(q['bidirectional'])
            self.assertTrue(all(r.supports(self.d,p) and r.clear(self.d,p) for p in [a,b]),q['id'])
            self.assertLessEqual(abs(a[1]-b[1]),72)
            if q['action']=='walk':
                self.assertEqual(a[1],b[1])
                for x in range(min(a[0],b[0]),max(a[0],b[0])+1,6):self.assertTrue(r.supports(self.d,[x,a[1]]) and r.clear(self.d,[x,a[1]]))
            else:self.assertLessEqual(abs(a[0]-b[0]),96)

    def test_branch_junctions_support_both_routes_and_return(self):
        links=[q for q in self.d['route_links'] if q['id'].startswith('merge.')]
        self.assertEqual(len(links),6)
        for name in ['OV_A_upper','OV_B_upper','OV_C_upper']:
            js=[q for q in links if name in q['id']];self.assertEqual(len(js),2)
            for q in js:
                x,y=q['a_px'];ids={s['id'].split('.')[0] for s in self.d['surfaces'] if s['y_px']==y and s['x_span_px'][0]<=x<s['x_span_px'][1]}
                self.assertGreaterEqual(ids,{'lower_canyon',name})
            self.assertGreater(js[1]['a_px'][0]-js[0]['a_px'][0],2000)

    def test_overlap_is_opaque_with_two_independent_supported_floors(self):
        self.assertEqual(len(self.d['overlap_regions']),3)
        for q in self.d['overlap_regions']:
            x=q['sample_x'];low=q['lower_y_px'];high=q['upper_y_px']
            self.assertGreater(low-high,139)
            self.assertTrue(r.supports(self.d,[x,high]) and r.supports(self.d,[x,low]) and r.clear(self.d,[x,low]))
            self.assertEqual(r.layer_crop(self.data,q['id']+'_upper',(x-30,low-139,x+30,low)).getchannel('A').getextrema(),(255,255))
        bad=json.loads(json.dumps(self.d));q=self.d['overlap_regions'][0];x=q['sample_x'];y=q['lower_y_px']
        bad['solid_regions'].append(dict(rect_px=[x-48,y-180,96,181]))
        self.assertFalse(r.clear(bad,[x,y]),'A mistakenly generated body collider must fail clearance')

    def test_visual_layers_never_generate_colliders(self):
        for layer in self.d['visual_layers']:
            self.assertFalse(layer['auto_generate_collision']);self.assertIsNone(layer['body_collider'])
        for edge in self.d['overlap_surfaces']:
            self.assertEqual(edge['collision']['kind'],'one_sided_horizontal_edge')
            self.assertTrue(edge['collision']['allows_upward_passage']);self.assertFalse(edge['collision']['allow_dropthrough'])
            g=edge['geometry'];x=(g['x_min_px']+g['x_max_px'])//2;y=g['y_px']
            self.assertTrue(r.shared.support_query(edge,x,y-1,y+1))
            self.assertFalse(r.shared.support_query(edge,x,y+1,y-1))
            self.assertFalse(r.shared.blocked_body(edge,(x-30,y+18,x+30,y+160)))

    def test_tiles_cover_full_depth_and_caps_have_real_support(self):
        for layer in self.d['visual_layers']:
            coords=[tuple(q['xy_px']) for q in layer['tiles']];self.assertEqual(len(coords),len(set(coords)))
            byx=defaultdict(list)
            for x,y in coords:byx[x].append(y)
            for x,ys in byx.items():self.assertEqual(sorted(ys),list(range(min(ys),3744,72)))
        for p in self.s['ground_details']:
            x,y=p['xy_px'];self.assertEqual(p['crop_px'],[0,0,72,27])
            self.assertTrue(r.supports(self.d,[x+36,y]))

    def test_h01_native_on_gameplay_and_overlap_pairs(self):
        actor=self.data['actor'];ax,ay=self.data['anchor']
        self.assertEqual(actor.size,(192,192));self.assertEqual([ax,ay],[96,164])
        def match(im,feet):
            x,y=feet;patch=im.crop((x-ax,y-ay,x-ax+192,y-ay+192))
            mask=actor.getchannel('A').point(lambda a:255 if a==255 else 0)
            self.assertEqual(Image.composite(patch,actor,mask).tobytes(),actor.tobytes())
        for name,q in self.s['zone_reviews'].items():
            with Image.open(r.PACKAGE/f'review/gameplay-zone-{name}.png') as im:
                self.assertEqual(im.size,(1920,1080));x,y=q['actor_feet_px'];match(im,[x-q['rect_px'][0],y-q['rect_px'][1]])
        with Image.open(r.PACKAGE/'review/overlap-h01.png') as im:
            for row,q in enumerate(self.d['overlap_regions']):
                for col,y in enumerate([q['upper_y_px'],q['lower_y_px']]):
                    match(im,[col*1296+648,108+row*1296+y-(q['lower_y_px']-1140)])

    def test_representative_native_views_show_independent_pockets(self):
        for name,minimum in [('west',6),('center',5)]:
            x,y,w,h=self.s['cameras'][name]['rect_px']
            visible=[p for p in self.d['mob_placements'] if x<=p['feet_px'][0]<x+w and y+139<=p['feet_px'][1]<y+h]
            self.assertGreaterEqual(len(visible),minimum)
            self.assertGreaterEqual(len({p['group_id'] for p in visible}),2)
            self.assertGreaterEqual(len({p['feet_px'][1] for p in visible}),2)

    def test_full_map_independent_world_joins(self):
        for i in range(5):
            rect=(3072*(i+1)-192,0,384,3744)
            expected=draw_modules.field(self.data,r,rect)
            a=self.data['full_assets'][f'p03_field_{i}'].crop((2880,0,3072,3744))
            b=self.data['full_assets'][f'p03_field_{i+1}'].crop((0,0,192,3744))
            joined=Image.new('RGBA',expected.size);joined.alpha_composite(a);joined.alpha_composite(b,(192,0))
            self.assertEqual(joined.tobytes(),expected.tobytes(),i)
            joined.paste((255,0,255,255),(192,2000,195,2300))
            self.assertNotEqual(joined.tobytes(),expected.tobytes())

    def test_background_registration_and_zone_variation(self):
        m=self.data['full_material'];hashes=[]
        for n in m['catalog']:
            if n.startswith(('p03_far_','p03_mid_')):hashes.append(m['catalog'][n]['sha256'])
        self.assertEqual(len(hashes),12);self.assertEqual(len(set(hashes)),12)
        for near in [False,True]:
            for i in range(5):
                rect=(3072*(i+1)-96,720,192,1200);x,y,w,h=rect
                expected=draw_modules.background(rect,near)
                joined=Image.new('RGBA',(w,h))
                for j in [i,i+1]:
                    key=('mid_canyon_' if near else 'far_canyon_')+str(j)
                    p=next(p for p in self.s['placements'] if p['asset']==key)
                    im=self.data['full_assets'][m['asset_overrides'][key]]
                    xx,yy=p['xy_px'];joined.alpha_composite(im,(xx-x,yy-y))
                self.assertEqual(joined.tobytes(),expected.tobytes(),(near,i))
                joined.paste((255,0,255,255),(96,200,99,400));self.assertNotEqual(joined.tobytes(),expected.tobytes())

    def test_approval_and_canonical_gameplay_lock(self):
        self.assertEqual(build.validate(self.data)['status'],'APPROVED_ARTWORK')
        a=self.data['approval']
        self.assertEqual(a['missing_art']['candidate_slots'],27)
        self.assertEqual(a['runtime'],'PENDING_NOT_IMPORTED')
        for n in ['layout','scene']:
            self.assertEqual(build.sha((r.PACKAGE/(n+'.json')).read_bytes()),a[n+'_sha256'])
        self.assertEqual(build.sha(build.canonical(self.d)),a['gameplay_proposal_sha256'])

    def test_effective_references_inventory_and_no_duplicates(self):
        build.references(self.data)
        self.assertEqual(len(self.data['full_assets']),35)
        self.assertEqual({p.name for p in build.SOURCE.iterdir()}, {'build.py','draw_modules.py','renderer.py','test_map.py','source.md'})
        a=self.data['approval'];self.assertEqual(a['ignored_frozen_scene_history'],r.read(r.PACKAGE/'manifest.json')['ignored_frozen_scene_history'])

    def test_clean_alpha_palette_clusters_and_geometry_masks(self):
        for n,im in self.data['full_assets'].items():
            self.assertEqual(im.mode,'RGBA');self.assertLessEqual(set(im.getchannel('A').getdata()),{0,255})
            self.assertIsNotNone(im.getcolors(256),n)
            restored=im.resize((im.width//3,im.height//3),Image.Resampling.NEAREST).resize(im.size,Image.Resampling.NEAREST)
            self.assertEqual(im.tobytes(),restored.tobytes(),n)
        for n,rec in self.data['approval']['geometry_masks'].items():
            self.assertEqual(build.sha(self.data['layers'][n].getchannel('A').tobytes()),rec['alpha_sha256'])
            self.assertEqual(list(self.data['layer_origins'][n]),rec['origin'])
        for i,(x,y,w,h) in enumerate(draw_modules.PANELS):
            mask=Image.new('RGBA',(w,h))
            for layer in self.d['visual_layers']:mask.alpha_composite(r.layer_crop(self.data,layer['id'],(x,y,x+w,y+h)))
            self.assertEqual(mask.getchannel('A').tobytes(),self.data['full_assets'][f'p03_field_{i}'].getchannel('A').tobytes())
        for i in range(3):
            self.assertEqual(draw_modules.boulder_mask().getchannel('A').tobytes(),self.data['full_assets'][f'p02r_sand_boulder_{i}'].getchannel('A').tobytes())

    def test_native_roots_decor_and_supported_upper_caps(self):
        m=self.data['full_material'];self.assertEqual(len(m['placement_overrides']),7);self.assertEqual(m['checks']['seals'],3)
        for i,p in enumerate(self.s['placements']):
            im=self.data['assets'][r.effective_name(self.data,p,i)];x,y=p['xy_px']
            self.assertTrue(0<=x<=18432-im.width and 0<=y<=3744-im.height)
            if p['group']=='surface_props':self.assertTrue(r.supports(self.d,[x+im.width//2,y+im.height]))
        self.assertEqual(len(m['extra_decor']),6)
        for p in m['extra_decor']:
            self.assertTrue(r.supports(self.d,p['feet_px']) and r.clear(self.d,p['feet_px']))
            x,y=p['feet_px'];z=next(z for z in self.d['zones'] if z['id']==p['zone_id'])
            self.assertTrue(z['x_span_px'][0]<=x<z['x_span_px'][1])
            for safe in self.d['safe_entries']:self.assertFalse(safe['x_span_px'][0]<=x<safe['x_span_px'][1])
        with Image.open(r.PACKAGE/'review/panorama.png') as im:
            field=self.data['full_assets']['p03_field_5']
            for x in [16128,17208]:self.assertEqual(im.crop((x,2088,x+3,2106)).tobytes(),field.crop((x-15360,2088,x-15357,2106)).tobytes())
        for n in ['p03_tree_0','p03_tree_1','p03_tree_2','p03_huyen_mon','p03_seal_0','p03_seal_1','p03_seal_2']:
            im=self.data['full_assets'][n];self.assertIsNotNone(im.getchannel('A').crop((im.width//2-18,im.height-6,im.width//2+18,im.height)).getbbox())

    def test_checksum_reviews_and_exact_approved_panorama(self):
        build.checksum_guard();m=r.read(r.PACKAGE/'manifest.json');a=self.data['approval']
        self.assertEqual(m['status'],'APPROVED_ARTWORK')
        reviews=[]
        for p,h in a['locked_outputs'].items():
            raw=(r.ROOT/p).read_bytes();self.assertEqual(build.sha(raw),h)
            with Image.open(r.ROOT/p) as im:im.load();self.assertEqual(im.mode,'RGBA')
            if '/review/' in p:reviews.append(h)
        self.assertEqual(len(reviews),len(set(reviews)))
        with Image.open(r.PACKAGE/'review/panorama.png') as im:
            self.assertEqual(im.size,(18432,3744));self.assertEqual(build.sha(im.convert('RGBA').tobytes()),a['panorama_rgba_sha256'])

    def test_checksum_guard_refuses_changed_input_before_any_write(self):
        with tempfile.TemporaryDirectory() as t:
            root=Path(t);p=root/'art/maps/xich-nham-coc';s=root/'art-source/maps/xich-nham-coc';p.mkdir(parents=True);s.mkdir(parents=True)
            sentinel=p/'approved.png';sentinel.write_bytes(b'approved');source=s/'draw_modules.py';source.write_bytes(b'original')
            ledger=p/'SHA256SUMS';ledger.write_text(''.join(build.sha(f.read_bytes())+'  '+str(f.relative_to(root))+'\n' for f in [sentinel,source]))
            build.checksum_guard(root)
            source.write_bytes(b'changed')
            with self.assertRaisesRegex(AssertionError,'Checksum differs'):build.checksum_guard(root)
            self.assertEqual(sentinel.read_bytes(),b'approved')
            source.write_bytes(b'original');(p/'unlocked.txt').write_text('unexpected')
            with self.assertRaisesRegex(AssertionError,'Missing checksum lock'):build.checksum_guard(root)

    def test_approval_rejects_missing_or_modified_output(self):
        # Avoid a full render: the guard inspects output keys before bytes.
        with self.assertRaisesRegex(AssertionError,'output set changed'):build.approved(self.data,{})
        a=dict(self.data['approval']);a['locked_outputs']={'art/maps/xich-nham-coc/review/panorama.png':'0'*64}
        with self.assertRaisesRegex(AssertionError,'output differs'):
            build.approved(self.data,{r.PACKAGE/'review/panorama.png':b'wrong'},a)
        a=dict(self.data['approval']);a['input_sha256']={}
        with self.assertRaisesRegex(AssertionError,'dependency changed'):build.approved(self.data,{},a)

if __name__=='__main__':unittest.main()
