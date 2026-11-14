"""Remake regressions: lost eyes, stray alpha, foot drift, reference provenance."""
import copy
import json
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from PIL import Image
import mob_53_hl
import mob_study


class Remake53Checks(unittest.TestCase):
    def test_alpha_cleanup_keeps_main_outline_not_detached_dirt_or_faint_halo(self):
        image=Image.new('RGBA',(12,10))
        for x in range(3,9):
            for y in range(2,8):image.putpixel((x,y),(120,80,120,253))
        image.putpixel((2,4),(70,40,70,128))
        image.putpixel((1,4),(70,40,70,12))
        image.putpixel((11,0),(120,80,120,254))
        result, removed=mob_53_hl.largest_component(image)
        self.assertEqual(removed,1)
        self.assertEqual(result.getbbox(),(2,2,9,8))
        self.assertEqual(result.getpixel((2,4))[3],255)
        self.assertEqual(result.getpixel((1,4)),(0,0,0,0))
        self.assertEqual(result.getpixel((11,0)),(0,0,0,0))

    def test_source_hash_change_is_rejected_before_extraction(self):
        meta=copy.deepcopy(mob_53_hl.load());meta['source']['sha256']='0'*64
        with self.assertRaisesRegex(AssertionError,'Source changed'):mob_53_hl.extract(meta)

    def test_all_poses_keep_green_eye_and_use_foot_anchor_not_cap_center(self):
        meta=mob_53_hl.load();images,records=mob_53_hl.extract(meta)
        for im, record in zip(images,records):
            self.assertGreaterEqual(sum(c[3] and c[1]>c[0]*1.3 and c[1]>c[2]*1.15 for c in im.getdata()),2)
            self.assertEqual(im.getbbox()[3],75)
            bbox=record['source_bbox_in_cell'];w=record['resized_content_size'][0]
            foot=round((record['source_foot_x_in_cell']-bbox[0])*w/(bbox[2]-bbox[0]))
            self.assertEqual(foot+record['paste_px'][0],51)
        self.assertNotEqual(records[0]['paste_px'][0],records[1]['paste_px'][0])

    def test_reference_recorder_never_adopts_artwork_into_nso_outputs(self):
        data=json.loads((mob_study.FOLDER/'manifest.json').read_text())
        expected=mob_study.reference_outputs(data)
        self.assertTrue(set(mob_53_hl.NAMES).isdisjoint(expected))
        self.assertEqual(expected,set(data['outputs']))
        with tempfile.TemporaryDirectory() as temp:
            folder=Path(temp)
            for name in expected|set(mob_53_hl.NAMES):Image.new('RGB',(2,2),'white').save(folder/name)
            with patch.object(mob_study,'FOLDER',folder):mob_study.record_outputs(data)
            self.assertEqual(set(data['outputs']),expected)
            self.assertTrue(all((folder/name).exists() for name in mob_53_hl.NAMES))

    def test_remake_is_not_an_original_asset_or_roster_entry(self):
        data=json.loads((mob_study.FOLDER/'manifest.json').read_text());meta=mob_53_hl.load()
        self.assertNotIn('53-hl',data['selection'])
        self.assertEqual(meta['origin'],'user-supplied-ai-remake-referencing-nso')
        self.assertEqual(meta['mob']['actions']['attack-b']['mode'],'none')
        self.assertEqual(meta['binding']['lean'],0)
        self.assertNotEqual(meta['binding']['muzzle'],data['combat_probes']['bindings']['53']['muzzle'])
        self.assertTrue(set(meta['assets']).isdisjoint(data['assets']))


if __name__=='__main__':unittest.main()
