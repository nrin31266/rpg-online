"""Regressions for gait anchors, full tail/horns, eye colors and remake isolation."""
import copy
import json
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from PIL import Image
import build
import mob_131_hl
import mob_53_hl
import mob_study


class Remake131Checks(unittest.TestCase):
    def test_shared_transform_keeps_gait_without_following_the_moving_foot(self):
        meta=mob_131_hl.load();images,records=mob_131_hl.extract(meta)
        self.assertEqual(len({tuple(r['paste_px']) for r in records}),1)
        self.assertEqual(len({tuple(r['resized_crop_size']) for r in records}),1)
        self.assertEqual(len({tuple(r['common_crop_in_cell']) for r in records}),1)
        # The lowest support moves during a step. It must NOT cause a root recenter.
        support=[]
        for image in images:
            self.assertEqual(image.getbbox()[3],meta['normalization']['contact_px'][1])
            xs=[x for x in range(image.width) if image.getpixel((x,92))[3]]
            support.append((min(xs)+max(xs))/2)
        self.assertGreater(abs(support[0]-support[1]),8)
        self.assertLess(abs(images[0].getbbox()[0]-images[1].getbbox()[0]),4)

    def test_all_poses_keep_amber_eye_and_reaction_keeps_open_red_mouth(self):
        meta=mob_131_hl.load();images,_=mob_131_hl.extract(meta)
        for image in images:
            self.assertGreaterEqual(sum(mob_131_hl.amber(c) for c in image.getdata()),3)
        reds=lambda im:sum(c[3] and c[0]>c[1]*2 and c[0]>c[2]*2 for c in im.getdata())
        self.assertGreater(reds(images[2]),20)
        self.assertLess(reds(images[0]),5)

    def test_common_crop_cannot_trim_a_horn_or_tail(self):
        meta=copy.deepcopy(mob_131_hl.load());meta['normalization']['common_crop_in_cell'][0]=100
        with self.assertRaises(AssertionError):mob_131_hl.extract(meta)

    def test_modified_source_is_rejected(self):
        meta=copy.deepcopy(mob_131_hl.load());meta['source']['sha256']='0'*64
        with self.assertRaisesRegex(AssertionError,'Source changed'):mob_131_hl.extract(meta)

    def test_recorder_leaves_both_remakes_out_of_nso_provenance(self):
        data=json.loads((mob_study.FOLDER/'manifest.json').read_text())
        expected=mob_study.reference_outputs(data)
        remakes=set(mob_131_hl.NAMES)|set(mob_53_hl.NAMES)
        with tempfile.TemporaryDirectory() as temp:
            folder=Path(temp)
            for name in expected|remakes:Image.new('RGB',(2,2),'white').save(folder/name)
            with patch.object(mob_study,'FOLDER',folder):mob_study.record_outputs(data)
            self.assertEqual(set(data['outputs']),expected)
            self.assertTrue(remakes.isdisjoint(data['outputs']))
            self.assertTrue(all((folder/name).exists() for name in remakes))

    def test_binding_and_scale_preserve_reference_role_without_overwriting_it(self):
        data=mob_study.load();meta=mob_131_hl.load()
        self.assertNotIn('131-hl',data['selection'])
        self.assertEqual(meta['target_outfit'],data['combat_probes']['target_outfits']['131'])
        self.assertEqual(meta['mob']['actions']['attack-b']['mode'],'none')
        self.assertEqual(meta['binding']['lean'],0)
        self.assertNotEqual(meta['binding']['muzzle'],data['combat_probes']['bindings']['131']['muzzle'])
        images,_=mob_131_hl.extract(meta)
        for i,image in enumerate(images):
            original=build.asset_image('mobs',f'131_{i}')
            ratio=sum(bool(a) for a in image.getchannel('A').getdata())/sum(bool(a) for a in original.getchannel('A').getdata())
            self.assertGreater(ratio,.9)
            self.assertLess(ratio,1.1)
        self.assertEqual(meta['origin'],'user-supplied-ai-remake-referencing-nso')


if __name__=='__main__':unittest.main()
