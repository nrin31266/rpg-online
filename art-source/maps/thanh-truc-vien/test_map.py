"""Approved academy art/data regression. Does not simulate Unity movement or quest authority."""
import io,unittest
from PIL import Image
import build
import renderer as r
import draw_modules

class AcademyTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.data=r.load();cls.layers=r.layers(cls.data)

    def test_map_contract_markers_foundations_and_static_support(self):
        checks=build.validate(self.data,self.layers)
        self.assertEqual(checks['main_dummy_gaps_px'],[540,540])
        self.assertEqual(checks['npcs'],2)
        self.assertIn('PENDING',checks['runtime'])

    def test_quest_content_has_no_extra_mentor_or_training_identity(self):
        d=self.data['layout'];q=d['quest_contract']
        self.assertEqual({p['name'] for p in d['npc_markers']},{'Phong Du','Diệp Lam'})
        self.assertEqual([p['group'] for p in d['dummy_placements']].count('HV_DummyYard'),3)
        self.assertEqual({p['mob_id'] for p in d['dummy_placements']},{0})
        self.assertTrue(all(not p['attacks'] and not p['rewards'] for p in d['dummy_placements']))
        self.assertEqual(q['Q2']['source'],'HV_Q2_SupplyRack');self.assertEqual(q['Q2']['item'],'item_q2_grip_wrap')
        self.assertTrue(q['Q2']['manual_pickup']);self.assertFalse(q['Q2']['required_dropthrough'])
        self.assertEqual(q['Q3']['giver'],q['Q3']['turn_in']);self.assertEqual(q['Q3']['giver'],'Bách Luyện')
        self.assertEqual(q['Q3']['valid_life_kills'],4);self.assertFalse(q['Q3']['distinct_slots_required'])
        self.assertEqual(set(q['Q6']['talk_to_both']),{'PhongDu','DiepLam'})
        self.assertEqual(d['exits'][0]['kind'],'EdgeExit');self.assertEqual(d['exits'][0]['target_map_id'],'Village')

    def test_overlap_rejects_carving_holes_and_solid_fill(self):
        actor=self.data['actor'];anchor=self.data['anchor'];d=self.data['layout']
        region=d['overlap_regions'][0];x=region['sample_x'];y=region['lower_y_px']
        edge=next(e for e in d['overlap_surfaces'] if e['visual_layer_id']==region['id']+'_upper')
        body=r.shared.body_rect(actor,anchor,[x,y])
        self.assertFalse(r.shared.blocked_body(edge,body))
        fake=dict(edge,collision=dict(kind='solid_rect',rect_px=[576,1080,1872,936]))
        self.assertTrue(r.shared.blocked_body(fake,body))
        altered=dict(self.layers);im=altered[region['id']+'_upper'].copy();im.putpixel((x,y-60),(0,0,0,0));altered[region['id']+'_upper']=im
        with self.assertRaises(AssertionError):build.validate(self.data,altered)

    def test_native_actor_visible_in_both_overlap_board_panels(self):
        with Image.open(r.PACKAGE/'review/overlap-qa.png') as image:
            board=image.convert('RGBA')
        actor=self.data['actor'];anchor=self.data['anchor']
        for row,region in enumerate(self.data['layout']['overlap_regions']):
            x=region['sample_x'];low=region['lower_y_px'];left=max(0,x-648);top=max(0,low-1008)
            high=next(p['y_px'] for p in region['upper_profile'] if p['x_span_px'][0]<=x<p['x_span_px'][1])
            for col,y in enumerate([high,low]):
                ox=col*1296+x-left-anchor[0];oy=row*1152+72+y-top-anchor[1]
                for ay in range(actor.height):
                    for ax in range(actor.width):
                        pixel=actor.getpixel((ax,ay))
                        if pixel[3]:self.assertEqual(board.getpixel((ox+ax,oy+ay)),pixel)

    def test_no_internal_vertical_wall_caps_or_transparent_gaps(self):
        d=self.data['layout'];tops=d['base_profile_cells'].copy()
        for region in d['overlap_regions']:
            for p in region['upper_profile']:
                for x in range(p['x_span_px'][0]//72,p['x_span_px'][1]//72):tops[x]=min(tops[x],p['y_px']//72)
        merged=r.terrain(self.data,self.layers)
        for layer in d['visual_layers']:
            own={}
            for q in layer['tiles']:own[q['xy_px'][0]//72]=min(own.get(q['xy_px'][0]//72,28),q['xy_px'][1]//72)
            # Independent overlap layers do not share a flattened wall profile.
            # A base-solid side can remain real below a separate upper visual.
            layer_tops=[own.get(i,d['base_profile_cells'][i]) for i in range(96)]
            for p in layer['tiles']:
                x,y=[v//72 for v in p['xy_px']]
                if 0<x<95 and y>=max(layer_tops[x-1],layer_tops[x+1]) and '_middle_' in p['tile']:
                    self.assertFalse(p['tile'].endswith(('_left','_right')),p)
        for x,top in enumerate(tops):
            for y in range(top,28):
                self.assertEqual(merged.getpixel((x*72+36,y*72+36))[3],255)

    def test_new_modules_rebuild_exactly_with_binary_alpha_and_pixel_grid(self):
        for name,im in draw_modules.assets().items():
            path=r.PACKAGE/'sprites'/f'{name}.png'
            self.assertEqual(r.png(im),path.read_bytes(),name)
            self.assertEqual(im.mode,'RGBA');self.assertLessEqual(set(im.getchannel('A').getdata()),{0,255})
            if name not in self.data['scene']['native_lettering_modules']:
                small=im.resize((im.width//3,im.height//3),Image.Resampling.NEAREST)
                self.assertEqual(small.resize(im.size,Image.Resampling.NEAREST).tobytes(),im.tobytes(),name)
        self.assertEqual(set(draw_modules.assets()),set(self.data['scene']['local_modules']))

    def test_external_assets_are_referenced_without_copies(self):
        s=self.data['scene'];local='art/maps/thanh-truc-vien/sprites/'
        self.assertEqual({name for name,rec in s['asset_catalog'].items() if rec['path'].startswith(local)},set(s['local_modules']))
        self.assertEqual(s['dummy']['path'],'art-source/maps/approved-inputs/mobs/0_hl_0.png');self.assertEqual(s['dummy']['anchor_px'],[100,128])
        self.assertEqual(self.data['anchor'],[96,164]);self.assertEqual(self.data['actor'].size,(192,192))
        self.assertFalse(any('references/nso/' in rec['path'] for rec in s['asset_catalog'].values()))

    def test_review_sizes_decode_and_references(self):
        manifest=r.read(r.PACKAGE/'manifest.json')
        self.assertEqual(manifest['status'],'APPROVED_ARTWORK')
        for path,h in manifest['outputs'].items():
            raw=(r.ROOT/path).read_bytes();self.assertEqual(r.sha(raw),h)
            with Image.open(io.BytesIO(raw)) as im:im.load();self.assertEqual(list(im.size),manifest['sizes'][path])
        for side in ['west','center','east']:
            with Image.open(r.PACKAGE/f'review/gameplay-{side}.png') as im:self.assertEqual(im.size,(1920,1080))
        self.assertEqual(self.data['layout']['one_way_structures'][0]['optional'],True)



    def test_material_variants_keep_alpha_contact_and_seam_columns(self):
        for style in ['course','hall']:
            for suffix in ['left','0','1','2','right']:
                a=Image.open(r.ROOT/f'art/maps/van-khe-thon/sprites/terrain/lower_cap_{suffix}.png').convert('RGBA');b=self.data['assets'][style+'_cap_'+suffix]
                self.assertEqual(a.getchannel('A').tobytes(),b.getchannel('A').tobytes())
                for rect in [(0,0,72,3),(0,0,3,72),(69,0,72,72)]:self.assertEqual(a.crop(rect).tobytes(),b.crop(rect).tobytes())
        self.assertNotEqual(self.data['assets']['course_cap_0'].tobytes(),self.data['assets']['hall_cap_0'].tobytes())
        palette={tuple(bytes.fromhex(h.lstrip('#')))+(255,) for h in draw_modules.P.values()}
        for name in [n for n in self.data['scene']['local_modules'] if n.startswith('bamboo_')]+['academy_ridge_far','academy_ridge_mid','yard_notice','training_weights']:
            colors={p for p in self.data['assets'][name].getdata() if p[3]}
            self.assertLessEqual(colors,palette,name)

    def test_training_targets_remain_native_visible_and_bamboo_is_not_evenly_spaced(self):
        with Image.open(r.PACKAGE/'review/panorama.png') as im:panorama=im.convert('RGBA')
        dummy=self.data['dummy'];ax,ay=self.data['scene']['dummy']['anchor_px']
        for slot in self.data['layout']['dummy_placements']:
            x,y=slot['feet_px']
            for py in range(dummy.height):
                for px in range(dummy.width):
                    p=dummy.getpixel((px,py))
                    if p[3]:self.assertEqual(panorama.getpixel((x-ax+px,y-ay+py)),p)
        stands=[p for p in self.data['scene']['placements'] if p['id'].startswith('near_stand_')]
        gaps=[b['root_px'][0]-a['root_px'][0] for a,b in zip(stands,stands[1:])]
        self.assertGreater(len(set(gaps)),4);self.assertGreaterEqual(len({p['asset'] for p in stands}),5)
        for p in self.data['scene']['placements']:
            if p['layer']=='far_background':self.assertTrue(p['asset'].startswith('academy_ridge_'))


    def test_lower_wayfinding_does_not_create_collision_or_exits(self):
        props=[p for p in self.data['scene']['placements'] if p['layer']=='path_props']
        self.assertEqual(len(props),3)
        for p in props:
            self.assertEqual(p['interaction'],'none');self.assertEqual(p['collision'],'none')
            self.assertIn(p['route_reference'],self.data['layout']['routes'])
            self.assertTrue(build.supports(self.data['layout'],p['root_px']))
            self.assertTrue(build.clear(self.data['layout'],r.shared.body_rect(self.data['actor'],self.data['anchor'],p['root_px'])))
        self.assertEqual(props[-1]['route_reference'],'hall_lower_return')
        self.assertEqual(len(self.data['layout']['exits']),1)

    def test_approval_locks_artwork_shared_inputs_and_geometry(self):
        approval=r.read(r.PACKAGE/'approval.json')
        clean=r.render(self.data,self.layers)
        self.assertEqual(r.sha(r.png(clean)),approval['panorama_sha256'])
        self.assertEqual(r.sha(clean.tobytes()),approval['panorama_rgba_sha256'])
        for path,h in {**approval['locked_outputs'],**approval['shared_input_sha256']}.items():
            self.assertEqual(r.sha((r.ROOT/path).read_bytes()),h,path)
        build.approved(self.data,self.layers,clean,{})
        changed=clean.copy();changed.putpixel((300,300),(0,0,0,255))
        with self.assertRaisesRegex(AssertionError,'panorama'):build.approved(self.data,self.layers,changed,{})
        import copy
        altered=copy.deepcopy(self.data['layout']);altered['dummy_placements'][0]['feet_px'][0]+=3
        with self.assertRaisesRegex(AssertionError,'layout content'):
            build.approved(dict(self.data,layout=altered),self.layers,clean,{})

    def test_dependency_closure_and_no_stale_outputs(self):
        used=build.references(self.data)
        self.assertEqual(used,set(self.data['scene']['asset_catalog']))
        local=set(self.data['scene']['local_modules'])
        self.assertEqual({p.stem for p in (r.PACKAGE/'sprites').glob('*.png')},local)
        manifest=r.read(r.PACKAGE/'manifest.json')
        expected={r.ROOT/p for p in manifest['outputs'] if '/review/' in p}
        self.assertEqual(set((r.PACKAGE/'review').iterdir()),expected)
        source=r.Path(__file__).parent
        self.assertEqual({p.name for p in source.iterdir()},{'build.py','renderer.py','draw_modules.py','test_map.py','source.md','approvals'})
        self.assertFalse(any('references/nso/' in p for p in manifest['input_sha256']))
        self.assertEqual(manifest['runtime'],'LOCAL_COMBATARENA_REVIEW_PENDING')
        history=r.read(r.PACKAGE/'approval.json')['history_sha256']
        self.assertEqual(len(history),4)
        for path,h in history.items():self.assertEqual(r.sha((r.ROOT/path).read_bytes()),h)

if __name__=='__main__':unittest.main()
