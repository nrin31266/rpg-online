"""Focused regressions for layout invariants; no Unity execution claims."""
import copy
import unittest

import build


class LayoutRegression(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.layout, cls.tiles = build.load()

    def changed(self):
        return copy.deepcopy(self.layout)

    def test_complete_safe_connected_layout(self):
        result = build.validate(self.layout, self.tiles)
        self.assertEqual(result['module_count'], 21)
        self.assertEqual(result['npc_markers'], 5)
        self.assertEqual(result['exits'], 3)

    def test_missing_ground_cell_is_rejected(self):
        d = self.changed()
        d['layers']['solid_ground'].pop(150)
        with self.assertRaises(AssertionError):
            build.validate(d, self.tiles)

    def test_warehouse_disconnected_is_rejected(self):
        d = self.changed()
        d['route_edges'] = []
        with self.assertRaisesRegex(AssertionError,'unreachable'):
            build.validate(d, self.tiles)

    def test_npc_inside_solid_is_rejected(self):
        d = self.changed()
        npc = next(n for n in d['npc_markers'] if n['id']=='hao_vu')
        npc['feet_px'][1] += 72
        with self.assertRaises(AssertionError):
            build.validate(d, self.tiles)

    def test_marker_under_low_one_way_is_rejected(self):
        d = self.changed()
        self.add_low_platform(d,14)
        with self.assertRaisesRegex(AssertionError,'marker headroom'):
            build.validate(d, self.tiles)

    def add_low_platform(self,d,x):
        floor={'id':'bad_low_floor','kind':'one_way','x_span_px':[x*72,(x+4)*72],'y_px':1008}
        d['surfaces'].append(floor)
        d['collision_proposal']['one_way_surfaces'].append(floor)
        d['route_edges'].append({'a':'west_earth','b':'bad_low_floor','mode':'jump','bidirectional':True})
        for i in range(4):
            tile='wood_floor_'+('left' if i==0 else 'right' if i==3 else 'middle')
            d['layers']['one_way_boards'].append({'tile':tile,'cell':[x+i,14],'offset_px':[0,0]})

    def test_low_platform_between_markers_blocks_walk_corridor(self):
        d=self.changed();self.add_low_platform(d,6)
        with self.assertRaisesRegex(AssertionError,'low platform crosses walk clearance'):
            build.validate(d,self.tiles)

    def test_a_connected_graph_cannot_hide_required_jump(self):
        d=self.changed();d['route_edges'][0]['mode']='jump'
        with self.assertRaisesRegex(AssertionError,'NPC requires non-walk traversal'):
            build.validate(d,self.tiles)

    def test_main_walk_route_cannot_step_up(self):
        d=self.changed();d['main_walk_route']['feet_polyline_px'][1][1]-=72
        with self.assertRaisesRegex(AssertionError,'non-horizontal'):
            build.validate(d,self.tiles)

    def test_placeholder_cannot_cover_npc_standing_area(self):
        d=self.changed()
        item=next(p for p in d['architecture_placeholders'] if p['id']=='banyan')
        item['rect_px']=[2450,900,288,252]
        with self.assertRaisesRegex(AssertionError,'placeholder covers standing space'):
            build.validate(d,self.tiles)

    def test_spawn_cannot_be_inside_a_house(self):
        d=self.changed();d['spawns'][0]['feet_px'][0]=1600
        with self.assertRaisesRegex(AssertionError,'placeholder covers standing space'):
            build.validate(d,self.tiles)

    def test_edge_exit_cannot_be_buried_in_earth(self):
        d=self.changed();d['exits'][0]['trigger_rect_px'][1]=1200
        with self.assertRaisesRegex(AssertionError,'exit trigger is not reachable'):
            build.validate(d,self.tiles)

    def test_duplicate_board_cell_is_rejected(self):
        d = self.changed()
        d['layers']['solid_bridge'].append(d['layers']['solid_bridge'][0].copy())
        with self.assertRaises(AssertionError):
            build.validate(d, self.tiles)

    def test_bridge_cannot_allow_drop_into_sealed_scenic_pocket(self):
        d=self.changed()
        bridge=next(s for s in d['surfaces'] if s['id']=='short_bridge')
        bridge['kind']='one_way'
        d['collision_proposal']['solid_structures']=[]
        d['collision_proposal']['one_way_surfaces']=[bridge]
        d['layers']['one_way_boards']=d['layers']['solid_bridge']
        d['layers']['solid_bridge']=[]
        with self.assertRaisesRegex(AssertionError,'DropThrough trap'):
            build.validate(d,self.tiles)

    def test_quest_order_and_service_identity_stay_unchanged(self):
        old=build.json.loads((build.LAYOUT/'source/before-layout.json').read_text())
        self.assertEqual(old['quest_route_notes'],self.layout['quest_route_notes'])
        self.assertEqual({n['id']:n['name'] for n in old['npc_markers']},
                         {n['id']:n['name'] for n in self.layout['npc_markers']})
        self.assertEqual({z['id'] for z in old['zones']},{z['id'] for z in self.layout['zones']})

    def test_safe_village_cannot_gain_mobs(self):
        d = self.changed();d['mobs'] = ['not-authorized']
        with self.assertRaises(AssertionError):
            build.validate(d, self.tiles)

    def test_native_actor_pixels_are_preserved(self):
        actor,root = build.read_actor()
        image=build.Image.new('RGBA',(400,400),build.BG)
        feet=(200,260);build.actor_at(image,actor,root,feet)
        for y in range(actor.height):
            for x in range(actor.width):
                pixel=actor.getpixel((x,y))
                if pixel[3]==255:
                    self.assertEqual(pixel,image.getpixel((feet[0]-root[0]+x,feet[1]-root[1]+y)))


if __name__=='__main__':
    unittest.main()
