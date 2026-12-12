"""Approved Map07 static regressions. No claim of Unity/runtime acceptance."""
import ast, json, unittest, hashlib, tempfile
from collections import Counter
from pathlib import Path
from PIL import Image
import build, renderer as r, draw_modules

class AncientApproved(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.data=r.load();cls.d=cls.data['layout'];cls.s=cls.data['scene'];cls.a=cls.data['approval']
    def test_population_and_identity_proposal(self):
        self.assertEqual(build.validate(self.data)['normal_slots'], 20)
        self.assertEqual(Counter(((p['mob_id'], p['level']) for p in self.d['mob_placements'])), {(203, 16): 4, (218, 20): 16})
        self.assertEqual({p['id'] for p in self.d['mob_groups']}, {f'HT{i}' for i in range(1, 9)})
        self.assertFalse(self.s['mobs'])
        self.assertFalse(self.d['npc_markers'])
        self.assertEqual(set(self.s['missing_mob_art']), {'203', '218', 'HT_Boss'})

    def test_world_gate_quest_and_boss_are_not_invented(self):
        self.assertEqual(self.d['entry_gate'], {'quest': 'Q11Completed'})
        self.assertEqual([(e['type'], e['target']) for e in self.d['exits']], [('SpecialGate', 'xich-nham-coc')])
        self.assertIn('Lv20 + Q11Completed',self.d['quest_contract']['Q12'])
        self.assertIn('OPEN',self.d['boss']['art'])
        self.assertIn('OPEN', self.d['quest_contract']['Q11'])
        self.assertNotIn('restored_fragment_targets', self.d)
        self.assertEqual(self.d['boss']['level'], 20)
        self.assertEqual(self.d['boss']['id'], 'HT_Boss')
        self.assertEqual({q['id'] for q in self.d['quest_markers']}, {'HT4_GuardRoute', 'HT_BossLandmark'})
        self.assertTrue((r.PACKAGE / 'approval.json').is_file())

    def test_normal_spawn_and_entire_patrol_excluded_from_boss_and_safe(self):
        b = self.d['boss']['combat_area']
        cx, cy = b['center_px']
        rr = b['radius_px']
        for g in self.d['mob_groups']:
            a, z = g['walk_region_px']
            y = g['feet_y_px']
            self.assertGreater(a, 768)
            self.assertLess(z, 13968)
            for x in range(a, z + 1, 6):
                self.assertGreater((x - cx) ** 2 + (y - cy) ** 2, rr ** 2)
                self.assertTrue(r.supports(self.d, [x, y]) and r.clear(self.d, [x, y]))
        self.assertEqual(self.d['spawns'], [dict(id='SafeAnchor', feet_px=[576, 2520], fixed=True)])

    def test_boss_floor_is_flat_supported_clean_and_not_a_new_instance(self):
        for x in range(13968, 18144, 6):
            self.assertTrue(r.supports(self.d, [x, 2520]) and r.clear(self.d, [x, 2520]))
        self.assertFalse(self.d['structural_surfaces'])
        self.assertNotIn('boss_gate', self.d)
        self.assertEqual(self.d['boss']['combat_area']['radius_world_u'], 15)
        self.assertIn('one shared', self.d['boss']['lifecycle'])
        self.assertNotIn('extra_npc', self.d)

    def test_two_opaque_overlaps_independent_low_floors(self):
        for q in self.d['overlap_regions']:
            x = q['sample_x']
            lo = q['lower_y_px']
            hi = q['upper_y_px']
            self.assertGreater(lo - hi, 139)
            self.assertTrue(r.supports(self.d, [x, lo]) and r.supports(self.d, [x, hi]) and r.clear(self.d, [x, lo]))
            self.assertEqual(r.layer_crop(self.data, q['id'] + '_upper', (x - 30, lo - 139, x + 30, lo)).getchannel('A').getextrema(), (255, 255))
        bad = json.loads(json.dumps(self.d))
        q = self.d['overlap_regions'][0]
        x, y = (q['sample_x'], q['lower_y_px'])
        bad['solid_regions'].append(dict(rect_px=[x - 60, y - 200, 120, 201]))
        self.assertFalse(r.clear(bad, [x, y]))

    def test_visual_does_not_generate_body_collision(self):
        for l in self.d['visual_layers']:
            self.assertFalse(l['auto_generate_collision'])
            self.assertIsNone(l['body_collider'])
        for e in self.d['overlap_surfaces']:
            g = e['geometry']
            x = (g['x_min_px'] + g['x_max_px']) // 2
            y = g['y_px']
            self.assertTrue(r.shared.support_query(e, x, y - 1, y + 1))
            self.assertFalse(r.shared.support_query(e, x, y + 1, y - 1))
            self.assertFalse(r.shared.blocked_body(e, (x - 30, y + 10, x + 30, y + 160)))

    def test_routes_have_supported_returns_with_no_ladder_or_slope(self):
        self.assertEqual(len([q for q in self.d['route_links'] if q['id'].startswith('merge.')]), 4)
        for q in self.d['route_links']:
            self.assertTrue(q['bidirectional'])
            self.assertLessEqual(abs(q['a_px'][1] - q['b_px'][1]), 72)
            for p in [q['a_px'], q['b_px']]:
                self.assertTrue(r.supports(self.d, p) and r.clear(self.d, p), q['id'])
        for l in self.d['visual_layers']:
            coords = [tuple(p['xy_px']) for p in l['tiles']]
            self.assertEqual(len(coords), len(set(coords)))
            for x in {x for x, y in coords}:
                ys = sorted((y for xx, y in coords if xx == x))
                self.assertEqual(ys, list(range(min(ys), 4032, 72)))

    def test_native_alpha_palette_and_cluster_grid(self):
        for n, im in self.data['assets'].items():
            self.assertEqual(im.mode, 'RGBA')
            self.assertLessEqual(set(im.getchannel('A').getdata()), {0, 255})
            self.assertIsNotNone(im.getcolors(256), n)
            out = im.resize((im.width // 3, im.height // 3), Image.Resampling.NEAREST).resize(im.size, Image.Resampling.NEAREST)
            self.assertEqual(im.tobytes(), out.tobytes(), n)

    def test_structural_footings_roots_and_bounds(self):
        for p in self.s['placements']:
            im = self.data['assets'][p['asset']]
            x, y = p['xy_px']
            self.assertTrue(0 <= x <= 18144 - im.width and 0 <= y <= 4032 - im.height, p)
            if p['asset'].startswith(('rf_column_', 'rf_debris_', 'rf_grass_', 'rf_roots', 'p03_fallen', 'p03_boss_back')):
                self.assertTrue(r.supports(self.d, [x + im.width // 2, y + im.height]), p)
        self.assertEqual(len(self.s['assemblies']), 6)

    def test_independent_field_joins_and_failure_control(self):
        for i in range(5):
            rect = ((i + 1) * 3072 - 192, 0, 384, 4032)
            expected = draw_modules.material(self.data, r, rect)
            joined = Image.new('RGBA', (384, 4032))
            joined.alpha_composite(self.data['assets'][f'rf_field_{i}'].crop((2880, 0, 3072, 4032)))
            joined.alpha_composite(self.data['assets'][f'rf_field_{i + 1}'].crop((0, 0, 192, 4032)), (192, 0))
            self.assertEqual(joined.tobytes(), expected.tobytes())
            joined.paste('#ff00ff', (192, 2000, 195, 2300))
            self.assertNotEqual(joined.tobytes(), expected.tobytes())

    def test_native_h01_in_zone_views_and_upper_lower_pairs(self):
        actor = self.data['actor']
        ax, ay = self.data['anchor']
        self.assertEqual(actor.size, (192, 192))
        self.assertEqual([ax, ay], [96, 164])

        def match(im, feet):
            x, y = feet
            patch = im.crop((x - ax, y - ay, x - ax + 192, y - ay + 192))
            mask = actor.getchannel('A').point(lambda a: 255 if a == 255 else 0)
            self.assertEqual(Image.composite(patch, actor, mask).tobytes(), actor.tobytes())
        for n, q in self.s['zone_reviews'].items():
            with Image.open(r.PACKAGE / f'review/gameplay-zone-{n}.png') as im:
                self.assertEqual(im.size, (1920, 1080))
                match(im, [q['actor_feet_px'][0] - q['rect_px'][0], q['actor_feet_px'][1] - q['rect_px'][1]])
        with Image.open(r.PACKAGE / 'review/overlap-h01.png') as im:
            for row, q in enumerate(self.d['overlap_regions']):
                for col, y in enumerate([q['upper_y_px'], q['lower_y_px']]):
                    match(im, [col * 1296 + 648, 108 + row * 1296 + y - (q['lower_y_px'] - 1080)])

    def test_separate_background_planes_reconstruct_independent_join(self):
        for prefix, layer in [('rf_far', 'far'), ('rf_ruins', 'ruins'), ('rf_mid', 'mid')]:
            for i in range(5):
                x = (i + 1) * 3072
                expected = draw_modules.background((x - 96, 0, 192, 4032), layer)
                joined = Image.new('RGBA', (192, 4032))
                joined.alpha_composite(self.data['assets'][f'{prefix}_{i}'].crop((2976, 0, 3072, 4032)))
                joined.alpha_composite(self.data['assets'][f'{prefix}_{i + 1}'].crop((0, 0, 96, 4032)), (96, 0))
                self.assertEqual(joined.tobytes(), expected.tobytes(), (prefix, i))

    def test_current_overlap_pairs_and_boss_area_review_native(self):
        actor = self.data['actor']
        ax, ay = self.data['anchor']
        mask = actor.getchannel('A').point(lambda a: 255 if a == 255 else 0)
        with Image.open(r.PACKAGE / 'review/overlap-h01.png') as im:
            for row, q in enumerate(self.d['overlap_regions']):
                for col, y in enumerate([q['upper_y_px'], q['lower_y_px']]):
                    x = col * 1296 + 648
                    y = 108 + row * 1296 + y - (q['lower_y_px'] - 1080)
                    patch = im.crop((x - ax, y - ay, x - ax + 192, y - ay + 192))
                    self.assertEqual(Image.composite(patch, actor, mask).tobytes(), actor.tobytes())
        for q in self.d['overlap_regions']:
            x = q['sample_x']
            lo = q['lower_y_px']
            v = draw_modules.material(self.data, r, [x - 30, lo - 141, 60, 141])
            self.assertEqual(v.getchannel('A').getextrema(), (255, 255))
        with Image.open(r.PACKAGE / 'review/world-boss-h01.png') as im:
            self.assertEqual(im.size, (1920, 1080))

    def test_final_geometry_mask_and_local_material_nonperiodicity(self):
        for q in self.d['overlap_regions']:
            x, y = (q['sample_x'], q['lower_y_px'])
            rr = [x - 96, y - 192, 192, 192]
            im = draw_modules.material(self.data, r, rr)
            self.assertEqual(im.getchannel('A').getextrema(), (255, 255))
        self.assertGreaterEqual(len(draw_modules.MASSES), 20)
        for path in draw_modules.FAULTS:
            self.assertLess(max((y for x, y in path)) - min((y for x, y in path)), 160)
            self.assertGreater(max((x for x, y in path)) - min((x for x, y in path)), 40)
        im = draw_modules.geology([0, 2808, 18144, 1152])
        patches = [build.sha(im.crop((x, 180, x + 216, 612)).tobytes()) for x in range(0, 18144 - 216, 216)]
        self.assertGreater(len(set(patches)), len(patches) * 0.85)

    def test_approval_and_complete_clean_package_inventory(self):
        a=self.a;m=r.read(r.PACKAGE/'manifest.json')
        self.assertEqual((a['version'],a['status']),('co-an-cam-dia-approved-v1','APPROVED_ARTWORK'))
        self.assertEqual((m['version'],m['status']),(a['version'],a['status']))
        self.assertEqual(m['runtime'],'PENDING_NOT_IMPORTED')
        self.assertEqual(len(self.s['asset_catalog']),55);self.assertEqual(len(self.s['placements']),112)
        self.assertEqual(self.s['artwork_revision'],'final-polish03-fullmap')
        self.assertEqual(set(p.name for p in build.SOURCE.iterdir()),{'build.py','renderer.py','draw_modules.py','test_map.py','source.md'})
        expected={r.ROOT/p for p in a['locked_outputs']}|{r.PACKAGE/n for n in ['layout.json','scene.json','manifest.json','approval.json','SHA256SUMS','README.md']}
        self.assertEqual({p for p in r.PACKAGE.rglob('*') if p.is_file()},expected)
        self.assertEqual(len(list((r.PACKAGE/'review').glob('*.png'))),32)
        for n in ['layout','scene']:self.assertEqual(build.sha((r.PACKAGE/(n+'.json')).read_bytes()),a[n+'_sha256'])
        self.assertEqual(build.sha(build.canonical(self.d)),a['gameplay_proposal_sha256'])
        self.assertEqual(build.sha(build.canonical(self.s['placements'])),a['placement_sha256'])
        self.assertEqual(self.s['environment']['render_groups'],['far','ruins','mid','connections','terrain_fields','architecture','scenery'])
        self.assertEqual([(p['asset'],p['xy_px']) for p in self.s['placements'] if p['asset']=='rf_relief'],[('rf_relief',[15552,1800])])
        self.assertEqual([p['xy_px'] for p in self.s['placements'] if p['asset']=='p03_boss_back'],[[14400,504]])

    def test_references_hashes_and_unique_current_modules(self):
        self.assertEqual(build.references(self.data),set(self.s['asset_catalog']))
        self.assertEqual(build.inputs(self.data),self.a['input_sha256'])
        m=r.read(r.PACKAGE/'manifest.json')
        for path,h in m['source_sha256'].items():self.assertEqual(build.sha((r.ROOT/path).read_bytes()),h,path)
        self.assertEqual(set(m['source_sha256']),{str(p.relative_to(r.ROOT)) for p in build.SOURCE.iterdir() if p.is_file()})
        hashes=[]
        for name,im in self.data['assets'].items():
            self.assertEqual(build.sha(r.png(im)),self.s['asset_catalog'][name]['sha256']);hashes.append(build.sha(im.tobytes()))
        self.assertEqual(len(set(hashes)),55)
        self.assertTrue(all('references/nso' not in p for p in build.inputs(self.data)))

    def test_approved_artwork_rebuilds_without_intermediate_sources(self):
        mods=draw_modules.assets(self.data,r)
        self.assertEqual(list(mods),self.s['local_modules'])
        for n,im in mods.items():self.assertEqual(build.sha(r.png(im)),self.s['asset_catalog'][n]['sha256'],n)
        for p in build.SOURCE.glob('*.py'):
            tree=ast.parse(p.read_text())
            imports={a.name for n in ast.walk(tree) if isinstance(n,ast.Import) for a in n.names}
            imports|={n.module for n in ast.walk(tree) if isinstance(n,ast.ImportFrom)}
            self.assertFalse(imports & {'final_polish','refined','polish02'})

    def test_panorama_and_every_approved_output_locked(self):
        hs=[]
        for path,h in self.a['locked_outputs'].items():
            p=r.ROOT/path;self.assertEqual(build.sha(p.read_bytes()),h,path)
            with Image.open(p) as im:im.load();self.assertEqual(im.mode,'RGBA')
            if '/review/' in path:hs.append(h)
        self.assertEqual(len(hs),len(set(hs)))
        path=r.PACKAGE/'review/panorama.png'
        self.assertEqual(build.sha(path.read_bytes()),'07089b1cea786c80dd353b38c96cd5f7307d3c490fe5138d8cf610d72ffa0eb3')
        with Image.open(path) as im:
            self.assertEqual(im.size,(18144,4032));self.assertEqual(build.sha(im.convert('RGBA').tobytes()),self.a['panorama_rgba_sha256'])
        for n,q in self.a['geometry_masks'].items():
            self.assertEqual(list(self.data['layer_origins'][n]),q['origin'])
            self.assertEqual(list(self.data['layers'][n].size),q['size'])
            self.assertEqual(build.sha(self.data['layers'][n].getchannel('A').tobytes()),q['alpha_sha256'])

    def test_complete_checksum_guard(self):
        build.checksum_guard()

    def test_checksum_guard_refuses_dirty_missing_uncovered_and_duplicate(self):
        with tempfile.TemporaryDirectory() as name:
            root=Path(name);p=root/'art/maps/co-an-cam-dia';source=root/'art-source/maps/co-an-cam-dia';p.mkdir(parents=True);source.mkdir(parents=True)
            f=p/'approval.json';f.write_bytes(b'original');entry=f'{build.sha(f.read_bytes())}  art/maps/co-an-cam-dia/approval.json\n';ledger=p/'SHA256SUMS';ledger.write_text(entry)
            build.checksum_guard(root)
            f.write_bytes(b'tampered')
            with self.assertRaises(AssertionError):build.checksum_guard(root)
            self.assertEqual(f.read_bytes(),b'tampered')
            f.unlink()
            with self.assertRaises(FileNotFoundError):build.checksum_guard(root)
            f.write_bytes(b'original');extra=source/'unlocked.py';extra.write_bytes(b'x')
            with self.assertRaises(AssertionError):build.checksum_guard(root)
            extra.unlink();ledger.write_text(entry+entry)
            with self.assertRaises(AssertionError):build.checksum_guard(root)

    def test_proposed_output_guard_refuses_changes_before_writes(self):
        path=r.PACKAGE/'review/panorama.png';raw=b'locked bytes'
        approval={'locked_outputs':{str(path.relative_to(r.ROOT)):build.sha(raw)}}
        build.assert_outputs({path:raw},approval)
        with self.assertRaises(AssertionError):build.assert_outputs({path:b'wrong'},approval)
        with self.assertRaises(AssertionError):build.assert_outputs({},approval)

if __name__=='__main__':unittest.main()
