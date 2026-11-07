"""Regress source layout boundaries, slicing, selection and portable asset validation."""
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from PIL import Image

import ui_reference as u
import ui_pc as pc
import ui_supplement as supplement


class UiStudyChecks(unittest.TestCase):
    def test_window_width_depends_on_source_open_path(self):
        self.assertEqual(pc.window('Shop').window,(165,80,310,200))
        self.assertEqual(pc.window('Bag',175).window,(233,80,175,200))
        # P/W/h keeps Bag narrow: aG's default width would be negative.
        self.assertEqual(175-179,-4)
        with patch.object(pc,'details',side_effect=AssertionError('Fabricated working Bag detail')):
            self.assertEqual(pc.bag().size,(1920,1080))

    def test_item_details_change_with_selected_template(self):
        hp=pc.item_text(13);mp=pc.item_text(18);food=pc.item_text(23)
        self.assertEqual(hp[0],'Bình HP cực tiểu')
        self.assertEqual(mp[0],'Bình MP cực tiểu')
        self.assertEqual(food[0],'Cơm nắm')
        self.assertIn('25 HP', ' '.join(hp))
        self.assertNotEqual(pc.shop().tobytes(),pc.shop(selected=1).tobytes())
        self.assertEqual(pc.item_text(94),['Bạch Hạc Kiếm','Cấp yêu cầu: 10'])

    def test_hud_rejects_passive_and_other_class_bindings(self):
        rows=u.manifest()['hud_skills']
        self.assertEqual([int(r['id']) for r in rows],[1,3,5,7,9])
        for field,value in [('type','0'),('class','0')]:
            altered=dict(u.manifest());altered['hud_skills']=[dict(r) for r in rows]
            altered['hud_skills'][0][field]=value
            with patch.object(pc,'manifest',return_value=altered):
                with self.assertRaises(AssertionError):pc.hud()

    def test_input_middle_tile_fills_non_multiple_width(self):
        atlas=Image.new('RGBA',(29,162))
        for i in range(6):atlas.paste((i*40,0,0,255),(0,i*27,29,(i+1)*27))
        for width in [58,59,155,540]:
            for focused in [False,True]:
                a=u.Study()
                with patch.object(u,'asset',return_value=atlas):a.field(0,0,width,'',focused)
                row=[a.im.getpixel((x*u.S,13*u.S)) for x in range(width)]
                self.assertTrue(all(p[3]==255 and p[1:3]==(0,0) for p in row))
                self.assertEqual(row[-1][0],(5 if focused else 2)*40)
        with self.assertRaises(AssertionError):u.Study().field(0,0,57,'')

    def test_local_map_uses_matrix_and_two_pixel_tiles(self):
        row=u.manifest()['local_map'];out=supplement.local_terrain();src=u.asset('java/t-mini_2')
        self.assertEqual(out.size,(row['width']*6,row['height']*6))
        zero=next(i for i,t in enumerate(row['tiles']) if t==0)
        self.assertEqual(out.getpixel((zero%row['width']*6,zero//row['width']*6)),(0,0,0,255))
        index=next(i for i,t in enumerate(row['tiles']) if t>0)
        self.assertEqual(out.getpixel((index%row['width']*6,index//row['width']*6)),src.getpixel((0,(row['tiles'][index]-1)*2)))

    def test_boards_preserve_the_full_pc_view_and_new_assets_are_used(self):
        used=set();original=u.asset
        def trace(key):used.add(key);return original(key)
        with patch.object(u,'asset',side_effect=trace),patch.object(pc,'asset',side_effect=trace),patch.object(supplement,'asset',side_effect=trace):
            outputs=u.render()
        self.assertTrue(set(u.manifest()['phase_asset_scope']['new_keys'])<=used)
        for key in ['01-hud','02-inventory-equipment','02-equipped','06-enhancement','08-login-characters','10-modals']:
            board=outputs[key+'.png']
            self.assertEqual(board.width,2000)
            self.assertEqual(board.crop((40,112,1960,1192)).size,(1920,1080))
        frame=pc.shop();board=u.make_board('Test',[frame],[])
        self.assertEqual(board.crop((40,112,1960,1192)).tobytes(),frame.convert('RGB').tobytes())

    def test_loot_marker_does_not_fill_lower_corners(self):
        im=u.asset('pc1/loot-focus')
        self.assertEqual(im.size,(9,6))
        for x,y in [(0,2),(8,2),(0,5),(8,5)]:self.assertEqual(im.getpixel((x,y))[3],0)
        self.assertGreater(im.getchannel('A').getextrema()[1],0)

    def test_weather_uses_source_map_assignments_and_rebuilds(self):
        rows=u.manifest()['weather_examples']
        self.assertEqual({r['map_id']:r['kind'] for r in rows},{22:1,33:1,39:3,43:3})
        first=supplement.weather_maps();second=supplement.weather_maps()
        self.assertEqual(len(first),4)
        for key,im in first.items():
            self.assertEqual(im.width,2000)
            self.assertEqual(im.tobytes(),second[key].tobytes())

    def test_hud_keeps_top_bars_and_horizontal_source_skills(self):
        calls=[];original=u.Study.java
        def trace(a,name,x,y):calls.append((name,x,y));return original(a,name,x,y)
        with patch.object(u.Study,'java',new=trace):pc.hud()
        self.assertIn(('hd-topbar',0,3),calls)
        self.assertEqual([(x,y) for name,x,y in calls if name=='hd-skill'],[(257+i*30,329) for i in range(5)])

    def test_asset_changes_and_path_escape_are_rejected(self):
        u.asset.cache_clear()
        try:
            with tempfile.TemporaryDirectory() as temp:
                root=Path(temp);ui=root/'ui';ui.mkdir();file=ui/'sample.png'
                Image.new('RGBA',(3,4),'red').save(file)
                row={'file':'sample.png','sha256':u.sha(file.read_bytes()),'size':[3,4]}
                with patch.object(u,'UI',ui),patch.object(u,'manifest',return_value={'assets':{'test':row}}):
                    self.assertEqual(u.asset('test').size,(3,4));u.asset.cache_clear()
                    Image.new('RGBA',(3,4),'blue').save(file)
                    with self.assertRaises(AssertionError):u.asset('test')
                    row['file']='../../outside.png'
                    with self.assertRaises(AssertionError):u.asset('test')
        finally:u.asset.cache_clear()


if __name__=='__main__':unittest.main()
