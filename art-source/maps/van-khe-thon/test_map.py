"""Approved map regression; static review evidence, never Unity acceptance."""
import hashlib
import io
import json
import tempfile
import unittest
from pathlib import Path
from PIL import Image, ImageChops
import build

class Map01Tests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.data=build.load();cls.panorama=build.render(cls.data)

    def test_approved_panorama_and_static_map_contract(self):
        checks=build.validate(self.data,self.panorama)
        self.assertEqual(checks['overlap_regions'],2)
        self.assertIn('COMBATARENA_PENDING',checks['runtime'])
        with Image.open(build.PACKAGE/'review/panorama.png') as im:
            self.assertEqual(im.convert('RGBA').tobytes(),self.panorama.tobytes())

    def test_overlap_cannot_be_replaced_by_a_solid_fill(self):
        layout,scene,bridge,tiles,assets,modules,bm,actor,anchor=self.data
        for region in layout['overlap_regions']:
            bounds=build.r.body_rect(actor,anchor,[region['sample_x'],region['lower']['y_px']])
            surface=next(s for s in layout['overlap_surfaces'] if s['visual_layer_id']==region['id']+'_upper')
            self.assertFalse(build.r.blocked_body(surface,bounds))
            fake=dict(surface,collision=dict(kind='solid_rect',rect_px=region['bounds_px']))
            self.assertTrue(build.r.blocked_body(fake,bounds))

    def test_source_art_recreates_approved_sprites_without_writing(self):
        import draw,draw_terrain,draw_edges
        catalogs=[(draw.all_assets(),self.data[1]['asset_catalog']),
                  (draw_terrain.assets(),self.data[1]['terrain_modules']),
                  (draw_edges.modules(),self.data[0]['tile_catalog'])]
        bridge_art=build.imported('bridge_source_readonly',build.KIT/'draw.py')
        bridge=bridge_art.assets()
        for name,im in bridge.items():
            self.assertEqual(im.tobytes(),self.data[6][name].tobytes(),name)
        for rendered,catalog in catalogs:
            for name,im in rendered.items():
                raw=(build.ROOT/catalog[name]['path']).read_bytes()
                self.assertEqual(build.digest(build.r.png(im)),build.digest(raw),name)

    def test_approved_input_hash_rejects_altered_png(self):
        with tempfile.TemporaryDirectory() as folder:
            path=Path(folder)/'bad.png';path.write_bytes(b'not approved raster')
            with self.assertRaisesRegex(AssertionError,'asset changed'):
                build.images({'test':dict(path=str(path),sha256='0'*64)})

    def test_gif_only_changes_water_and_retains_clock(self):
        frames=[]
        with Image.open(build.PACKAGE/'review/stream-flow.gif') as gif:
            self.assertEqual(gif.n_frames,4);self.assertEqual(gif.info['loop'],0)
            for i in range(gif.n_frames):
                gif.seek(i);gif.load();frames.append(gif.convert('RGB'))
                self.assertEqual(gif.info['duration'],240);self.assertEqual(gif.disposal_method,2)
        bridge=self.data[2];cx,cy,_,_=bridge['crop_px'];allowed=(3600-cx,1296-cy,4032-cx,1368-cy)
        for frame in frames[1:]:
            rect=ImageChops.difference(frames[0],frame).getbbox();self.assertIsNotNone(rect)
            self.assertTrue(allowed[0]<=rect[0]<rect[2]<=allowed[2] and allowed[1]<=rect[1]<rect[3]<=allowed[3])

    def test_no_floating_pier_and_clear_bridge_deck(self):
        layout,scene,bridge,tiles,assets,modules,bm,actor,anchor=self.data
        groups=build.r.bridge_layers(bridge,bm,0)
        for x in [3726,3942]:
            self.assertTrue(all(groups['supports'].getpixel((x,y))[3]==255 for y in range(1200,1368)))
        bad=dict(bm,pier_foot=Image.new('RGBA',bm['pier_foot'].size))
        bad_support=build.r.bridge_layers(bridge,bad,0)['supports']
        self.assertFalse(all(bad_support.getpixel((3726,y))[3]==255 for y in range(1200,1368)))
        self.assertEqual(next(p['rect_px'] for p in layout['solid_regions'] if p['id']=='bridge_deck'),[3600,1152,432,42])
        self.assertFalse(bridge['traversal']['dropthrough']);self.assertTrue(bridge['traversal']['no_slope'])

    def test_approved_asset_hashes_and_anchors(self):
        approval=build.read(build.PACKAGE/'approval.json')
        for path,h in approval['locked_outputs'].items():
            self.assertEqual(build.digest((build.ROOT/path).read_bytes()),h,path)
        scene=self.data[1]
        self.assertEqual(scene['actor']['root_px'],[96,164])
        for info in list(scene['terrain_modules'].values())+list(self.data[2]['modules'].values()):
            self.assertEqual(len(info['anchor_px']),2)
            self.assertTrue(all(isinstance(v,int) for v in info['anchor_px']))

    def test_height_v1_and_predecessor_approval_are_locked(self):
        a=build.approval_guard();self.assertEqual(a['version'],'van-khe-thon-approved-v2')
        previous=a['previous_approval'];self.assertEqual(build.digest((build.ROOT/previous['path']).read_bytes()),previous['sha256'])
        surfaces={s['id']:s['y_px'] for s in self.data[0]['surfaces']}
        for sid,y in {'warehouse':1008,'shelf_step':1152,'west_cove':1296,'pharmacy':1080,'arena':1224}.items():self.assertEqual(surfaces[sid],y)
        self.assertEqual(next(q['lower']['y_px'] for q in self.data[0]['overlap_regions'] if q['id']=='OV_PHARMACY'),1224)
        import height_modules
        for name,im in height_modules.assets().items():
            self.assertEqual(build.r.png(im),(build.ROOT/self.data[1]['terrain_modules'][name]['path']).read_bytes())

if __name__=='__main__':unittest.main()
