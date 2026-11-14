"""Wolf regressions: stride anatomy, airborne phase, alpha halos and remake isolation."""
import copy
import json
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from PIL import Image
import build
import mob_study
import mob_ranged
import mob_53_hl
import mob_131_hl
import mob_134_hl
import mob_178_hl


def row_runs(image,y):
    runs=[];start=None
    for x in range(image.width+1):
        opaque=x<image.width and image.getpixel((x,y))[3]>0
        if opaque and start is None:start=x
        if not opaque and start is not None:runs.append((start,x-1));start=None
    return runs


class Remake178Checks(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.meta=mob_178_hl.load();cls.images,cls.records=mob_178_hl.extract(cls.meta)

    def test_changed_source_is_rejected(self):
        meta=copy.deepcopy(self.meta);meta['source']['sha256']='0'*64
        with self.assertRaisesRegex(AssertionError,'Source changed'):mob_178_hl.extract(meta)

    def test_source_cell_cannot_clip_extended_tail(self):
        meta=copy.deepcopy(self.meta);meta['normalization']['source_cells'][2][0]=830
        with self.assertRaisesRegex(AssertionError,'trims or shifts'):mob_178_hl.extract(meta)

    def test_transform_and_ground_are_shared_but_extended_stride_is_airborne(self):
        self.assertEqual(len({tuple(r['paste_px']) for r in self.records}),1)
        self.assertEqual(len({tuple(r['resized_crop_size']) for r in self.records}),1)
        for record in self.records:
            self.assertEqual([record['paste_px'][k]+record['local_ground_root_px'][k] for k in (0,1)],[100,93])
        self.assertTrue(all(self.images[i].getbbox()[3]==93 for i in (0,1,3,4)))
        self.assertEqual(self.images[2].getbbox()[3],87)

    def test_known_leg_spaces_remain_open_without_welding_or_warping(self):
        # Four visible legs in standing slice; folded/occluded far legs retain source silhouettes.
        self.assertEqual(len(row_runs(self.images[0],87)),4)
        phase1=row_runs(self.images[1],78);phase2=row_runs(self.images[2],72);phase3=row_runs(self.images[3],78)
        self.assertEqual([len(phase1),len(phase2),len(phase3)],[2,2,3])
        self.assertGreater(phase2[1][0]-phase2[0][1],60)
        self.assertEqual(len({build.pixel_hash(self.images[i]) for i in (1,2,3)}),3)

    def test_move_orders_three_phases_and_never_uses_reaction(self):
        mob=self.meta['mob'];idle=mob['actions']['idle']['poses']
        move=mob['actions']['move']
        self.assertEqual([mob_study.sample(move,t,idle)[0] for t in range(6)],[1,2,3,1,2,3])
        self.assertEqual(mob['actions']['hit']['reaction_pose'],4)
        self.assertEqual(mob['actions']['death']['poses'],[4])
        self.assertNotIn(4,mob['actions']['attack-a']['poses'])
        self.assertEqual(mob['actions']['attack-b']['mode'],'none')

    def test_muzzle_uses_release_pose_and_target_retains_a1_template(self):
        meta=self.meta;mob=meta['mob'];binding=meta['binding']
        self.assertEqual(mob_ranged.sample(mob,binding,mob_ranged.RELEASE,True)['pose'],1)
        self.assertEqual(self.images[1].getpixel(tuple(meta['release_socket_px']))[3],255)
        self.assertEqual(binding['lean'],0)
        self.assertEqual(meta['target_outfit'],'A1')
        self.assertNotEqual(binding['muzzle'],[65,-57])
        self.assertEqual(mob['actions']['attack-a']['poses'],[1,1,0,0])

    def test_alpha_has_no_halo_and_eye_colors_survive_palette(self):
        for image in self.images:
            self.assertEqual(set(image.getchannel('A').getdata()),{0,255})
            self.assertTrue(all(c==(0,0,0,0) for c in image.getdata() if not c[3]))
            self.assertGreater(sum(mob_178_hl.amber(c) for c in image.getdata()),3)
        background=Image.new('RGB',(160,150),build.BG)
        self.assertEqual(mob_178_hl.wolf_pixels(background),0)
        background.paste(self.images[0],(-10,0),self.images[0])
        self.assertGreater(mob_178_hl.wolf_pixels(background),300)

    def test_recorder_does_not_adopt_any_remake_as_nso(self):
        data=json.loads((mob_study.FOLDER/'manifest.json').read_text());expected=mob_study.reference_outputs(data)
        remakes=set().union(*(set(module.NAMES) for module in (mob_53_hl,mob_131_hl,mob_134_hl,mob_178_hl)))
        with tempfile.TemporaryDirectory() as temp:
            folder=Path(temp)
            for name in expected|remakes:Image.new('RGB',(2,2),'white').save(folder/name)
            with patch.object(mob_study,'FOLDER',folder):mob_study.record_outputs(data)
            self.assertEqual(set(data['outputs']),expected)
            self.assertTrue(remakes.isdisjoint(data['outputs']))
            self.assertTrue(all((folder/name).exists() for name in remakes))
        self.assertNotIn('178-hl',data['selection'])


if __name__=='__main__':unittest.main()
