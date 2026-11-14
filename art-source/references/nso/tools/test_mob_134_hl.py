"""Flying remake regressions: wing bounds, body roots, intentional Hit dots and release socket."""
import copy
import json
import tempfile
import unittest
from collections import deque
from pathlib import Path
from unittest.mock import patch

from PIL import Image
import mob_study
import mob_ranged
import mob_53_hl
import mob_131_hl
import mob_134_hl


class Remake134Checks(unittest.TestCase):
    def test_changed_source_is_rejected(self):
        meta=copy.deepcopy(mob_134_hl.load());meta['source']['sha256']='0'*64
        with self.assertRaisesRegex(AssertionError,'Source changed'):mob_134_hl.extract(meta)

    def test_cell_cannot_trim_the_horizontal_wing(self):
        meta=copy.deepcopy(mob_134_hl.load());meta['normalization']['source_cells'][1][0]=500
        with self.assertRaisesRegex(AssertionError,'trims or shifts'):mob_134_hl.extract(meta)

    def test_body_root_is_common_even_when_wing_bounds_and_body_bottom_change(self):
        meta=mob_134_hl.load();images,records=mob_134_hl.extract(meta)
        roots=[[r['paste_px'][k]+r['local_body_root_px'][k] for k in (0,1)] for r in records]
        self.assertTrue(all(root==[72,102] for root in roots))
        self.assertGreater(len({im.getbbox()[3] for im in images}),1)
        self.assertGreater(images[1].getbbox()[2]-images[1].getbbox()[0],images[0].getbbox()[2]-images[0].getbbox()[0]+20)

    def test_bobbing_is_only_vertical_and_never_clips_wings(self):
        meta=mob_134_hl.load();images,_=mob_134_hl.extract(meta)
        for tick in (0,4,12):
            dy=meta['presentation_bob_px'][(tick//2)%8]
            self.assertLessEqual(abs(dy),2)
            for old,new in zip(images,mob_134_hl.bobbed(images,tick,meta)):
                a=old.getbbox();b=new.getbbox()
                self.assertEqual(b,(a[0],a[1]+dy,a[2],a[3]+dy))
                self.assertEqual(sum(bool(c) for c in old.getchannel('A').getdata()),sum(bool(c) for c in new.getchannel('A').getdata()))

    def test_only_three_authored_hit_particles_remain_detached(self):
        meta=mob_134_hl.load();images,_=mob_134_hl.extract(meta);image=images[3]
        main,_=mob_53_hl.largest_component(image)
        remaining={(x,y) for y in range(image.height) for x in range(image.width)
                   if image.getpixel((x,y))[3] and not main.getpixel((x,y))[3]}
        count=0
        while remaining:
            count+=1;queue=deque([remaining.pop()])
            while queue:
                x,y=queue.popleft()
                for p in ((x-1,y),(x+1,y),(x,y-1),(x,y+1)):
                    if p in remaining:remaining.remove(p);queue.append(p)
        self.assertEqual(count,3)

    def test_particle_whitelist_preserves_fx_but_removes_unrelated_noise(self):
        image=Image.new('RGBA',(20,14))
        for x in range(3,10):
            for y in range(3,10):image.putpixel((x,y),(120,80,150,253))
        for x in range(14,17):
            for y in range(4,7):image.putpixel((x,y),(130,100,160,253))
        image.putpixel((19,13),(255,0,0,255));image.putpixel((2,4),(120,80,150,4))
        cleaned,removed=mob_134_hl.clean_pose(image,[[14,4,17,7]])
        self.assertEqual(removed,1)
        self.assertEqual(cleaned.getpixel((15,5))[3],255)
        self.assertEqual(cleaned.getpixel((19,13)),(0,0,0,0))
        self.assertEqual(cleaned.getpixel((2,4)),(0,0,0,0))

    def test_attack_reuses_low_flight_and_socket_is_on_that_beak(self):
        meta=mob_134_hl.load();images,_=mob_134_hl.extract(meta);mob=meta['mob'];binding=meta['binding']
        self.assertEqual(mob_ranged.sample(mob,binding,mob_ranged.RELEASE,True)['pose'],2)
        self.assertTrue(mob_134_hl.amber(images[2].getpixel(tuple(meta['release_socket_px']))))
        self.assertEqual(mob['actions']['hit']['reaction_pose'],3)
        self.assertEqual(mob['actions']['attack-b']['mode'],'none')
        self.assertEqual(binding['hover'],-60)
        self.assertEqual(binding['lean'],0)
        self.assertNotIn(3,mob['actions']['move']['poses'])
        self.assertNotIn('source_poses',mob['actions']['attack-a'])
        self.assertIn('proposal',mob['actions']['attack-a']['note'])

    def test_reference_recorder_excludes_all_three_remake_sets(self):
        data=json.loads((mob_study.FOLDER/'manifest.json').read_text());expected=mob_study.reference_outputs(data)
        remake_names=set(mob_53_hl.NAMES)|set(mob_131_hl.NAMES)|set(mob_134_hl.NAMES)
        with tempfile.TemporaryDirectory() as temp:
            folder=Path(temp)
            for name in expected|remake_names:Image.new('RGB',(2,2),'white').save(folder/name)
            with patch.object(mob_study,'FOLDER',folder):mob_study.record_outputs(data)
            self.assertEqual(set(data['outputs']),expected)
            self.assertTrue(remake_names.isdisjoint(data['outputs']))
            self.assertTrue(all((folder/name).exists() for name in remake_names))
        self.assertNotIn('134-hl',data['selection'])


if __name__=='__main__':unittest.main()
