"""Focused artwork/layer regressions. No claims about Unity runtime behavior."""
import copy
import unittest

from PIL import ImageChops, ImageDraw
import build


class ArchitectureRegression(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.scene,cls.layout,cls.tiles=build.load()
        cls.assets=build.art.all_assets()

    def check(self,scene=None,assets=None):
        return build.validate(scene or self.scene,self.layout,self.tiles,assets or self.assets)

    def test_current_preview_and_character_pixels(self):
        checks=self.check()
        self.assertTrue(checks['terrain_edges_and_surface_unchanged'])
        self.assertTrue(checks['terrain_RGB_changes_only_in_declared_decals'])
        self.assertGreater(checks['terrain_decal_pixels'],0)
        self.assertEqual(checks['foreground_body_overlaps'],0)
        self.assertEqual(checks['runtime'].split()[0],'PENDING')

    def test_partial_alpha_is_rejected(self):
        assets=self.assets.copy();assets['roof_middle']=assets['roof_middle'].copy()
        assets['roof_middle'].putpixel((12,12),(*build.ImageColor.getrgb(build.art.P['roof']),127))
        with self.assertRaisesRegex(AssertionError,'roof_middle'):self.check(assets=assets)

    def test_undeclared_palette_color_is_rejected(self):
        assets=self.assets.copy();assets['crate']=assets['crate'].copy()
        assets['crate'].putpixel((15,15),(255,0,255,255))
        with self.assertRaisesRegex(AssertionError,'crate'):self.check(assets=assets)

    def test_tree_foreground_cannot_cover_the_character(self):
        assets=self.assets.copy();assets['banyan_canopy']=assets['banyan_canopy'].copy()
        ImageDraw.Draw(assets['banyan_canopy']).rectangle((0,348,60,470),fill=build.art.P['leaf'])
        with self.assertRaisesRegex(AssertionError,'foreground occludes'):self.check(assets=assets)

    def test_layout_bound_architecture_cannot_move(self):
        scene=copy.deepcopy(self.scene)
        next(p for p in scene['placements'] if p['id']=='pharmacy')['root_px'][0]+=72
        with self.assertRaisesRegex(AssertionError,'pharmacy'):self.check(scene=scene)

    def test_recipe_cannot_clip_a_module(self):
        scene=copy.deepcopy(self.scene)
        scene['assemblies']['warehouse']['parts'][0]['xy_px'][0]=288
        with self.assertRaises(AssertionError):self.check(scene=scene)

    def test_background_repeat_must_join(self):
        assets=self.assets.copy();assets['mountain_0']=assets['mountain_0'].copy()
        assets['mountain_0'].putpixel((0,550),(*build.ImageColor.getrgb(build.art.P['fire']),255))
        with self.assertRaisesRegex(AssertionError,'mountain'):self.check(assets=assets)

    def test_back_buildings_cannot_occupy_npc_or_spawn_space(self):
        scene=copy.deepcopy(self.scene)
        next(p for p in scene['placements'] if p['id']=='cliff')['root_px'][0]=2880
        with self.assertRaisesRegex(AssertionError,'building in standing space'):self.check(scene=scene)

    def test_decals_cannot_paint_the_road_or_bridge_void(self):
        scene=copy.deepcopy(self.scene)
        scene['placements']=[{'id':'test_strata','asset':'earth_strata_0',
                              'root_px':[3200,1100],'anchor_px':[0,0],'layer':'terrain_decals'}]
        ground,safe,overlay=build.terrain_overlay(scene,self.layout,self.tiles,self.assets)
        alpha=overlay.getchannel('A')
        self.assertIsNone(alpha.crop((0,0,6048,1176)).getbbox())
        self.assertIsNone(alpha.crop((3390,1152,3666,1368)).getbbox())
        self.assertIsNone(ImageChops.subtract(alpha,ground.getchannel('A')).getbbox())
        self.assertTrue(alpha.getbbox())

    def test_decal_without_earth_contact_is_rejected(self):
        scene=copy.deepcopy(self.scene)
        p=next(p for p in scene['placements'] if p['layer']=='terrain_decals')
        p['root_px']=[100,300]
        with self.assertRaisesRegex(AssertionError,'no earth interior'):self.check(scene=scene)

    def test_before_after_is_rebuilt_from_preserved_sources(self):
        before=build.baseline(self.layout,self.tiles)
        after=build.environment(self.scene,self.layout,self.tiles,self.assets,actors=True)
        self.assertEqual(before.size,after.size)
        self.assertIsNotNone(ImageChops.difference(before.convert('RGB'),after.convert('RGB')).getbbox())
        self.assertEqual(before.crop((0,1152,3384,1176)).tobytes(),after.crop((0,1152,3384,1176)).tobytes())

    def test_destination_boards_are_not_hidden_by_bamboo(self):
        final=build.environment(self.scene,self.layout,self.tiles,self.assets)
        for p in self.scene['placements']:
            if p['layer']!='signage_back':continue
            src=(build.assemble(self.scene['assemblies'][p['assembly']],self.assets)
                 if 'assembly' in p else self.assets[p['asset']])
            x,y=build.xy(p,self.scene);region=final.crop((x,y,x+src.width,y+src.height))
            for a,b in zip(src.getdata(),region.getdata()):
                if a[3]:self.assertEqual(a,b)


if __name__=='__main__':unittest.main()
