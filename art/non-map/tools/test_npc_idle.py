"""Regression checks for sole registration, not animation feel."""
import json
import hashlib
from pathlib import Path
import unittest
from PIL import Image, ImageDraw
from build_npc_idle import breathe, foot_anchor

HERE = Path(__file__).resolve().parent.parent


class IdleExportTests(unittest.TestCase):
    def test_staff_does_not_pull_foot_center(self):
        image = Image.new('RGBA', (192, 192))
        draw = ImageDraw.Draw(image)
        draw.rectangle((64, 150, 79, 163), fill='white')
        draw.rectangle((104, 150, 119, 163), fill='white')
        draw.rectangle((155, 40, 157, 163), fill='white')
        self.assertEqual(foot_anchor(image), (92, 164))

    def test_settling_preserves_abdomen_and_rigid_head(self):
        image = Image.new('RGBA', (16, 24))
        draw = ImageDraw.Draw(image)
        draw.rectangle((3, 1, 12, 22), fill=(120, 80, 40, 255))
        draw.rectangle((6, 4, 7, 5), fill=(220, 160, 80, 255))
        altered = breathe(image, neck_y=8, fixed_y=18, shift=2)
        self.assertEqual(image.crop((0,18,16,24)).tobytes(), altered.crop((0,18,16,24)).tobytes())
        self.assertEqual(image.crop((0,0,16,6)).tobytes(), altered.crop((0,2,16,8)).tobytes())

    def test_each_authored_pair_keeps_abdomen_pixels_and_timing(self):
        manifest = json.loads((HERE/'npc/idle/manifest.json').read_text())
        self.assertEqual(manifest['revision'], 3)
        self.assertEqual(hashlib.sha256((HERE/manifest['source']).read_bytes()).hexdigest(), manifest['source_sha256'])
        self.assertEqual(len(manifest['npcs']), 7)
        for npc in manifest['npcs']:
            with self.subTest(npc=npc['slug']):
                frames = [Image.open(HERE/path).convert('RGBA') for path in npc['frames']]
                fixed = npc['abdomen_y_native']
                self.assertEqual(frames[0].crop((0,fixed,192,192)).tobytes(), frames[1].crop((0,fixed,192,192)).tobytes())
                self.assertNotEqual(frames[0].crop((0,0,192,fixed)).tobytes(), frames[1].crop((0,0,192,fixed)).tobytes())
                for frame in frames:
                    self.assertEqual(foot_anchor(frame), (96, 164))
                with Image.open(HERE/npc['preview']) as gif:
                    self.assertEqual([gif.seek(i) or gif.info['duration'] for i in range(gif.n_frames)], [500,1000])


if __name__ == '__main__':
    unittest.main()
