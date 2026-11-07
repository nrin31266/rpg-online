"""Regress source layout boundaries, slicing, selection and portable asset validation."""
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from PIL import Image

import ui_reference as u
import ui_pc as pc
import ui_supplement as supplement
import ui_motion as motion
import ui_item_details as item_details


class UiStudyChecks(unittest.TestCase):
    def test_window_width_depends_on_source_open_path(self):
        self.assertEqual(pc.window('Shop').window,(165,80,310,200))
        self.assertEqual(pc.window('Bag',175).window,(233,80,175,200))
        # P/W/h keeps Bag narrow: aG's default width would be negative.
        self.assertEqual(175-179,-4)
        with patch.object(pc,'details',side_effect=AssertionError('Fabricated working Bag detail')):
            self.assertEqual(pc.bag().size,(1920,1080))

    def test_item_details_change_with_selected_template(self):
        texts=lambda template:[r[1] for r in item_details.detail_rows(template,131) if r[0]=='text']
        hp=texts(13);mp=texts(18);food=texts(23)
        self.assertEqual(hp[0],'Bình HP cực tiểu')
        self.assertEqual(mp[0],'Bình MP cực tiểu')
        self.assertEqual(food[0],'Cơm nắm')
        self.assertIn('25 HP', ' '.join(hp))
        self.assertNotEqual(pc.shop().tobytes(),pc.shop(selected=1).tobytes())
        self.assertIn('trình độ cấp 10',' '.join(texts(94)))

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
        with patch.object(u,'asset',side_effect=trace),patch.object(pc,'asset',side_effect=trace),patch.object(supplement,'asset',side_effect=trace),patch.object(motion,'asset',side_effect=trace),patch.object(item_details,'asset',side_effect=trace):
            outputs=u.render()
        scope=u.manifest()['phase_asset_scope']
        self.assertTrue(set(scope['new_keys'])-set(scope.get('retained_replaced_keys',[]))<=used)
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

    def test_upgrade_arrow_uses_transparent_variant_and_center_anchor(self):
        im=u.asset('pc1/upgrade-arrow');self.assertEqual(im.size,(6,7))
        for point in [(0,0),(5,0),(0,6),(5,6)]:self.assertEqual(im.getpixel(point)[3],0)
        self.assertEqual(im.getpixel((3,3))[3],255)
        calls=[];original=u.Study.paste
        def trace(a,im,x,y):
            if im.size==(18,21):calls.append((x,y,im.tobytes()))
            return original(a,im,x,y)
        with patch.object(u.Study,'paste',new=trace):pc.enhancement()
        self.assertIn((250,124,im.resize((18,21),Image.Resampling.NEAREST).tobytes()),calls)

    def test_item_stars_keep_the_transparent_silhouette(self):
        for key in ['pc1/star-full','pc1/star-half']:
            im=u.asset(key);self.assertEqual(im.size,(7,7))
            for point in [(0,0),(6,0),(0,6),(6,6)]:self.assertEqual(im.getpixel(point)[3],0)
        calls=[];original=u.Study.paste
        def trace(a,im,x,y):
            if im.size==(3,3):calls.append((x,y))
            return original(a,im,x,y)
        with patch.object(u,'asset',return_value=Image.new('RGBA',(3,3),'red')),patch.object(motion,'asset',return_value=Image.new('RGBA',(3,3),'red')),patch.object(u.Study,'paste',new=trace):
            u.Study().cell(0,0,155)
        self.assertEqual(calls,[(14,14),(14,14)])

    def test_enhancement_source_tiers_perimeter_and_icon_order(self):
        self.assertEqual([len(motion.rays(n)) for n in range(17)],[0,1,2,3,2,2,3,4,2,2,3,4,2,3,4,3,4])
        self.assertEqual(motion.rays(4),[(0,1),(52,0)])
        self.assertEqual(motion.rays(8),[(0,2),(52,1)])
        self.assertEqual(motion.rays(16),[(0,4),(52,4),(26,4),(78,4)])
        self.assertEqual([motion.perimeter(t) for t in [0,26,52,78,104,-1]],[(0,0),(26,0),(26,26),(0,26),(0,0),(0,27)])
        a=u.Study();solid=Image.new('RGBA',(84,84),'red');empty=Image.new('RGBA',(1,1))
        with patch.object(u,'asset',side_effect=lambda key:solid if key=='icon/155' else empty),patch.object(motion,'asset',return_value=empty):
            a.cell(10,10,155,enhancement=16,tick=208)
        self.assertEqual(a.im.getpixel((11*3,11*3)),(255,0,0,255))
        self.assertNotEqual(pc.enhancement(208).tobytes(),pc.enhancement(210).tobytes())

    def test_equipment_padding_only_insets_background_not_border_path(self):
        for level,edge in [(2,26),(4,27)]:
            calls=[];a=u.Study()
            with patch.object(a,'rect',side_effect=lambda *args:calls.append(args)):
                motion.enhancement_background(a,10,20,level,208,True,padding=1)
            self.assertEqual(calls[0][:4],(12,22,edge-2,edge-2))
            self.assertEqual(calls[1][:4],(10,20,2,2))

    def test_owned_upgraded_items_animate_in_bag_storage_and_equipment(self):
        for builder in [pc.bag,pc.equipment,lambda **kw:pc.shop(True,**kw)]:
            first=builder(tick=208);second=builder(tick=215)
            self.assertNotEqual(first.tobytes(),second.tobytes())
        calls=[];original=u.Study.item
        def trace(a,x,y,icon,enhancement=0,tick=208,locked=False,padding=0):
            calls.append((x,y,icon,enhancement,locked,padding))
            return original(a,x,y,icon,enhancement,tick,locked,padding)
        with patch.object(u.Study,'item',new=trace):
            pc.bag();pc.shop(True);pc.equipment()
        upgraded=[r for r in calls if r[3]>0]
        self.assertEqual(upgraded,[(236,112,155,2,True,0),(168,112,155,2,True,0),(376,114,155,2,True,1)])
        # An icon shared with an upgraded item must not inherit its instance state.
        a=u.Study();b=u.Study();a.cell(0,0,155,tick=208);b.cell(0,0,155,tick=215)
        self.assertEqual(a.im.tobytes(),b.im.tobytes())

    def test_lock_background_is_overridden_by_enhancement_tier(self):
        def background(level,locked):
            a=u.Study()
            with patch.object(motion,'asset',return_value=Image.new('RGBA',(1,1))):
                motion.enhancement_background(a,0,0,level,208,locked)
            return a.im.getpixel((6,6))[:3]
        self.assertEqual(background(0,False),(0,47,51))
        self.assertEqual(background(0,True),(0,25,25))
        self.assertNotEqual(background(3,False),background(3,True))
        self.assertEqual(background(4,False),background(4,True))
        self.assertEqual(background(16,True),(102,0,10))

    def test_weather_source_motion_respawn_and_java_division(self):
        self.assertEqual([motion.jdiv(n,10) for n in [-11,-9,0,11]],[-1,0,0,1])
        state=motion.Weather({'kind':1,'seed':3,'particle_count':1})
        p=state.particles[0];p.update(a=100,b=200,c=-1,d=3,e=19,f=20)
        state.step();self.assertEqual((p['a'],p['b'],p['e']),(90,210,0))
        p['b']=3610;state.step()
        self.assertEqual((p['c'],p['e'],p['f']),(-1,1,20))
        self.assertTrue(-1800<=p['b']<1800)
        snow=motion.Weather({'kind':3,'seed':3,'particle_count':1});p=snow.particles[0]
        p.update(a=6509,b=0,d=2);snow.step()
        self.assertEqual((p['a'],p['b']),(6515-6600,15))
        a=u.Study();p['d']=0
        with patch.object(a,'paste',side_effect=AssertionError('Depth zero must stay invisible')):snow.paint(a)

    def test_ch_uses_update_before_draw_and_caller_lifetime(self):
        self.assertEqual([motion.ch_frame(0,t) for t in range(6)],[1,2,3,4,5,None])
        self.assertEqual([motion.ch_frame(1,t) for t in range(12)],[0,1,1,2,2,3,3,4,4,5,5,None])
        for kind in [2,3,4,5]:
            self.assertEqual([motion.ch_frame(kind,t) for t in range(8)],[0,1,1,2,2,3,3,None])

    def test_gif_rebuild_checks_pixels_duration_and_tampering(self):
        first=Image.new('RGB',(12,8),'red');first.paste('blue',(6,0,12,8));second=first.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        with tempfile.TemporaryDirectory() as temp:
            p=Path(temp)/'sample.gif';frames=lambda:iter([first,first,second])
            row=motion.save_gif(p,frames(),40)
            self.assertEqual(row['frames'],2);self.assertEqual(row['durations_ms'],[80,40])
            motion.verify_gif(p,frames(),40,row)
            with self.assertRaises(AssertionError):motion.verify_gif(p,iter([first,second]),40,row)
            p.write_bytes(p.read_bytes()+b'changed')
            with self.assertRaises(AssertionError):motion.verify_gif(p,frames(),40,row)

    def test_upgrade_quote_uses_stone_power_integer_math_and_cap(self):
        self.assertEqual(item_details.upgrade_quote([]),(0,3960))
        self.assertEqual(item_details.upgrade_quote([0]*3),(2,3960))
        self.assertEqual(item_details.upgrade_quote([2]*6),(70,3960))
        for stones in [[0]*19,[-1],[12]]:
            with self.assertRaises(AssertionError):item_details.upgrade_quote(stones)
        with self.assertRaises(AssertionError):item_details.upgrade_quote([],16)

    def test_detail_preview_options_and_scroll_remain_inside_pane(self):
        current=u.manifest()['item_detail_fixture'];before=str(current)
        preview=item_details.preview_item();self.assertEqual(str(current),before)
        self.assertEqual(preview['enhancement'],3)
        self.assertEqual([o['value'] for o in preview['options']],[75,22,23,190])
        rows=item_details.detail_rows(94,131,current)
        text=' '.join(r[1] for r in rows if r[0]=='text')
        for part in ['Đã khóa','trình độ cấp 10','Thuộc tính: Hỏa','Kích ẩn: Vũ khí(Hỏa)','Tấn công ngoại: +75']:
            self.assertIn(part,text)
        self.assertTrue(all(u.Study.text_width(r[1],'tahoma_7b' if r[3] else 'tahoma_7')<=111 for r in rows if r[0]=='text'))
        a=u.Study();b=u.Study();item_details.paint_details(a,100,100,131,138,94,current)
        item_details.paint_details(b,100,100,131,138,94,current,72)
        self.assertNotEqual(a.im.tobytes(),b.im.tobytes())
        for box in [(0,0,1920,300),(0,714,1920,1080),(0,300,300,714),(693,300,1920,714)]:
            self.assertEqual(a.im.crop(box).tobytes(),u.Study().im.crop(box).tobytes())
        self.assertNotEqual(pc.enhancement().tobytes(),pc.enhancement(preview=True).tobytes())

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
