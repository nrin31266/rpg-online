"""Focused static regression for Map08; never claims live PvP validation."""
import json,tempfile,unittest
from pathlib import Path
from unittest.mock import patch
from PIL import Image,ImageChops,ImageOps
import build as b
import renderer as r
import draw_modules as draw

class ArenaReview(unittest.TestCase):
    @classmethod
    def setUpClass(cls):cls.data=b.data();cls.d=cls.data['layout'];cls.s=cls.data['scene']
    def test_contract_and_no_unrequested_gameplay(self):
        d=self.d;self.assertEqual(d['family'],'Forest');self.assertEqual(d['pvp_contract']['format'],'1v1')
        self.assertEqual(d['pvp_contract']['level_gap_max'],5);self.assertEqual(d['pvp_contract']['general_min_level'],'UNSPECIFIED_OPEN')
        self.assertEqual(d['pvp_contract']['duration_seconds'],120);self.assertIn('no HP comparison',d['pvp_contract']['timeout'])
        self.assertFalse(d['world_graph']['map07_connection']);self.assertIn('SpecialGate',d['world_graph']['admission'])
        for k in ['safe_anchors','safe_zones','npc_markers','mob_placements','quest_markers','edge_exits','one_way_regions','overlap_regions']:self.assertEqual(d[k],[])
    def test_single_flat_solid_floor(self):
        self.assertEqual(self.d['surfaces'],[dict(id='court',x_span_px=[144,2736],y_px=1008,kind='SOLID_TOP',one_way=False)])
        self.assertEqual([q['rect_px'] for q in self.d['solid_regions']],[[144,1008,2592,432],[0,0,144,1440],[2736,0,144,1440]])
        self.assertFalse(self.d['route']['jump_required']);self.assertFalse(self.d['collision_proposal']['auto_from_sprite'])
    def test_continuous_walk_support_and_clearance(self):
        # Rectangle intersection with an explicit proposal body, not sprite masks.
        for x in range(180,2701,3):
            y=1008;body=(x-30,y-139,x+30,y)
            self.assertTrue(144<=body[0] and body[2]<=2736)
            for q in self.d['solid_regions']:
                a,z,w,h=q['rect_px'];self.assertFalse(body[0]<a+w and a<body[2] and body[1]<z+h and z<body[3],(x,q))
    def test_spawn_symmetry_and_safe_boundary_margin(self):
        a,c=self.d['match_spawns'];self.assertEqual(a['feet_px'],[1008,1008]);self.assertEqual(c['feet_px'],[1872,1008])
        self.assertEqual([a['facing'],c['facing']],['right','left'])
        self.assertEqual((c['feet_px'][0]-a['feet_px'][0])/96,9)
        self.assertEqual(a['feet_px'][0]-144,2736-c['feet_px'][0]);self.assertGreater(a['feet_px'][0]-144,624)
    def test_primary_range_analysis_and_camera_limit(self):
        a=self.d['spatial_analysis'];self.assertAlmostEqual(a['spawn_gap_u']-a['sword_primary_u'],a['gap_to_primary_u']['sword'])
        self.assertAlmostEqual(a['spawn_gap_u']-a['bow_primary_u'],a['gap_to_primary_u']['bow'])
        self.assertEqual(a['camera']['world_u'],[20,11.25]);self.assertFalse(a['camera']['extreme_pair_fits']);self.assertFalse(a['camera']['auto_zoom'])
        self.assertGreater((2700-180+192)/96,20) # both canvases cannot fit one native view
    def test_catalog_is_complete_and_shared_is_not_copied(self):
        self.assertEqual({p['asset'] for p in self.s['placements']},set(self.s['asset_catalog']))
        local=set(self.s['local_modules']);self.assertEqual(len(local),40)
        self.assertEqual(local,{p.stem for p in (r.PACKAGE/'sprites').glob('*.png')})
        self.assertEqual(set(self.s['asset_catalog'])-local,{'sword_rack','bow_rack'})
        self.assertEqual(len({q['sha256'] for q in self.s['asset_catalog'].values()}),42)
    def test_decorations_have_no_surface_or_collision(self):
        for p in self.s['placements']:self.assertEqual(p['collision'],'NONE');self.assertIsNone(p['surface'])
        self.assertEqual(self.s['surface_owner'],'layout.json only; decorations do not generate collision')
    def test_modules_rgba_binary_alpha_palette_and_clusters(self):
        for n,im in self.data['assets'].items():
            self.assertEqual(im.mode,'RGBA');self.assertLessEqual(len(set(im.getdata())),256,n)
            self.assertLessEqual(set(im.getchannel('A').getdata()),{0,255},n)
            if n in self.s['local_modules'] and n!='gate_plaque':
                small=im.resize((im.width//3,im.height//3),Image.Resampling.NEAREST).resize(im.size,Image.Resampling.NEAREST)
                self.assertEqual(im.tobytes(),small.tobytes(),n)
    def test_foundation_seams_against_world_reference(self):
        whole=draw.foundation((0,1008,2880,432));joined=Image.new('RGBA',whole.size)
        for i in range(5):joined.alpha_composite(self.data['assets'][f'court_field_{i}'],(576*i,0))
        self.assertEqual(whole.tobytes(),joined.tobytes())
        for x in [576,1152,1728,2304]:self.assertEqual(joined.crop((x-12,0,x+12,432)).tobytes(),whole.crop((x-12,0,x+12,432)).tobytes())
    def test_background_seams_against_world_reference(self):
        for name in ['far','mid','foliage','precinct']:
            whole=draw.background_architecture((0,0,2880,1440)) if name=='precinct' else draw.background((0,0,2880,1440),name)
            joined=Image.new('RGBA',whole.size)
            for i in range(3):joined.alpha_composite(self.data['assets'][f'bg_{name}_{i}'],(960*i,0))
            self.assertEqual(whole.tobytes(),joined.tobytes(),name)
    def test_support_pixels_and_cap_edges(self):
        terrain=r.layer(self.data,'terrain');self.assertEqual(terrain.crop((144,1008,2736,1080)).getchannel('A').getextrema(),(255,255))
        for n in ['left','0','1','2','right']:
            im=self.data['assets']['court_cap_'+n];self.assertEqual(im.crop((0,0,144,12)).tobytes(),self.data['assets']['court_cap_0'].crop((0,0,144,12)).tobytes())
    def test_architecture_load_path_anchors(self):
        ps=self.s['placements'];posts=[p for p in ps if p['asset']=='gate_post'];self.assertEqual(len(posts),2)
        for p in posts:self.assertEqual(p['xy_px'][1]+528,1008)
        beam=next(p for p in ps if p['asset']=='gate_beam');self.assertEqual(beam['xy_px'],[936,396])
        roof=[p for p in ps if p['asset'].startswith('gate_roof_')];self.assertEqual(len(roof),7)
        self.assertEqual(min(p['xy_px'][0] for p in roof),864);self.assertEqual(max(p['xy_px'][0]+self.s['asset_catalog'][p['asset']]['size_px'][0] for p in roof),2016)
        for n in ['arena_flag','fence_post','fence_panel','fence_panel_alt','gate_leaf_left','gate_leaf_right']:
            for p in ps:
                if p['asset']==n:self.assertEqual(p['xy_px'][1]+self.s['asset_catalog'][n]['size_px'][1],1008)
    def test_actor_native_root_and_layering_at_multiple_duel_distances(self):
        data=self.data;actor,root=r.shared.read_actor();self.assertEqual(actor.size,(192,192));self.assertEqual(root,[96,164]);self.assertEqual(actor.tobytes(),data['actor'].tobytes())
        for feet in [[[180,1008],[2700,1008]],[[1008,1008],[1872,1008]],[[1368,1008],[1512,1008]]]:
            expected=r.render(data);r.shared.actor_at(expected,actor,root,feet[0]);r.shared.actor_at(expected,ImageOps.mirror(actor),root,feet[1])
            result=r.render(data,r.pair(feet));self.assertEqual(expected.tobytes(),result.tobytes())
            for i,f in enumerate(feet):
                # Every fully opaque actor pixel survives scenery compositing.
                src=actor if i==0 else ImageOps.mirror(actor)
                view=result.crop((f[0]-96,f[1]-164,f[0]+96,f[1]+28));mask=src.getchannel('A').point(lambda v:255 if v==255 else 0)
                diff=ImageChops.difference(view,src).convert('RGB')
                self.assertIsNone(ImageChops.multiply(diff,Image.merge('RGB',(mask,mask,mask))).getbbox())
    def test_references_and_png_rebuild(self):
        candidate=b.data();b.references(candidate);b.validate(candidate)
        self.assertEqual(candidate['layout'],self.d);self.assertEqual(candidate['scene'],self.s)
        modules=draw.assets()
        for n in self.s['local_modules']:self.assertEqual(r.png(modules[n]),(r.PACKAGE/'sprites'/f'{n}.png').read_bytes())
        for path,h in b.input_hashes(candidate).items():self.assertEqual(r.sha((r.ROOT/path).read_bytes()),h)
    def test_all_reviews_dimensions_and_approval(self):
        for n in ['gameplay-west.png','gameplay-center.png','gameplay-east.png','duel-near-native.png','duel-far-west-native.png','duel-far-east-native.png']:
            with Image.open(r.PACKAGE/'review'/n) as im:self.assertEqual(im.size,(1920,1080));self.assertEqual(im.mode,'RGBA')
        self.assertEqual(r.read(r.PACKAGE/'approval.json')['version'],b.VERSION)
        self.assertEqual(r.read(r.PACKAGE/'manifest.json')['status'],'APPROVED_ARTWORK')
    def test_checksum_coverage_and_dependencies(self):
        ledger={}
        for line in (r.PACKAGE/'SHA256SUMS').read_text().splitlines():
            h,p=line.split('  ',1);self.assertNotIn(p,ledger);ledger[p]=h;self.assertEqual(r.sha((r.ROOT/p).read_bytes()),h,p)
        required={str(p.relative_to(r.ROOT)) for folder in [r.PACKAGE,b.SOURCE] for p in folder.rglob('*') if p.is_file() and p.name!='SHA256SUMS'}
        self.assertLessEqual(required,set(ledger))
    def test_approval_guard_precedes_any_write(self):
        # A candidate with altered PNG bytes must fail before the writer is called.
        p=r.PACKAGE/'review/panorama.png'
        with patch.object(b,'generated',return_value={p:b'drift'}),patch.object(b,'write_outputs') as writer:
            with self.assertRaisesRegex(AssertionError,'Approved output set differs'):b.run()
            writer.assert_not_called()
        fake=dict(locked_outputs={str(p.relative_to(r.ROOT)):'0'*64})
        with self.assertRaisesRegex(AssertionError,'Approved output drift'):b.assert_outputs({p:b'drift'},fake)
    def test_checksum_tamper_fails_closed(self):
        with tempfile.TemporaryDirectory() as folder:
            root=Path(folder);package=root/'art/maps/luan-vo-dai';package.mkdir(parents=True)
            (package/'changed.txt').write_bytes(b'changed')
            (package/'SHA256SUMS').write_text('0'*64+'  art/maps/luan-vo-dai/changed.txt\n')
            with self.assertRaisesRegex(AssertionError,'Checksum differs; nothing written'):b.checksum_guard(root)
            self.assertEqual((package/'changed.txt').read_bytes(),b'changed')
    def test_layout_scene_bytes_and_placement_lock(self):
        a=self.data['approval']
        self.assertEqual(r.sha((r.PACKAGE/'layout.json').read_bytes()),a['layout_sha256'])
        self.assertEqual(r.sha((r.PACKAGE/'scene.json').read_bytes()),a['scene_sha256'])
        self.assertEqual(r.sha(b.canonical(self.s['placements'])),a['placement_sha256'])
        self.assertEqual(r.sha(b.canonical(self.d)),a['gameplay_proposal_sha256'])
        self.assertEqual(self.s['version'],'luan-vo-dai-polish02') # frozen recipe metadata
    def test_open_center_low_rail_and_opaque_boundaries(self):
        architecture=r.layer(self.data,'architecture')
        self.assertEqual(architecture.crop((1200,600,1680,780)).getchannel('A').getextrema(),(0,0))
        for n in ['gate_leaf_left','gate_leaf_right']:
            a=self.data['assets'][n].getchannel('A');opaque=sum(v==255 for v in a.getdata())
            self.assertLess(opaque,self.data['assets'][n].width*self.data['assets'][n].height*.3)
        self.assertEqual(self.data['assets']['fence_panel'].height,216)
        self.assertEqual(self.data['assets']['fence_post'].height,288)
        self.assertEqual(self.data['assets']['boundary_wall'].getchannel('A').getextrema(),(255,255))
    def test_official_sources_and_review_inventory(self):
        self.assertEqual({p.name for p in b.SOURCE.iterdir()},b.SOURCE_NAMES)
        self.assertEqual(len(list((r.PACKAGE/'review').glob('*.png'))),19)
        pending=b.generated(self.data);b.approved(self.data,pending)
        self.assertEqual(set(self.data['approval']['locked_outputs']),{str(p.relative_to(r.ROOT)) for p in pending})
        for name,size in [('architecture',(1440,1080)),('foundation',(1920,576)),('balustrade',(960,576))]:
            with Image.open(r.PACKAGE/'review'/f'closeup-{name}.png') as im:self.assertEqual(im.size,size)

if __name__=='__main__':unittest.main()
