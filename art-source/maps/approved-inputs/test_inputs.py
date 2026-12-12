"""Regression for map review inputs independent of active main artwork."""
import hashlib
import importlib.util
import json
from pathlib import Path
import unittest
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
MAPS = ('van-khe-thon', 'thanh-truc-vien', 'suong-hoa-nguyen',
        'truc-anh-lam', 'bach-van-nhai', 'xich-nham-coc',
        'co-an-cam-dia', 'luan-vo-dai')


class ApprovedInputTests(unittest.TestCase):
    def test_bundle_keeps_original_bytes_and_rgba(self):
        manifest = json.loads((HERE / 'manifest.json').read_text())
        self.assertEqual(len(manifest['inputs']), 4)
        self.assertEqual(manifest['source_commit'],
                         '73e5a8f8cda986f7acba7a9bbef6801a53f69b80')
        for original, record in manifest['inputs'].items():
            path = ROOT / record['path']
            self.assertNotEqual(str(path.relative_to(ROOT)), original)
            self.assertEqual(hashlib.sha256(path.read_bytes()).hexdigest(),
                             record['sha256'])
            if path.suffix == '.png':
                with Image.open(path) as image:
                    self.assertEqual(list(image.size), record['size'])
                    self.assertEqual(hashlib.sha256(image.convert('RGBA').tobytes()).hexdigest(),
                                     record['rgba_sha256'])

    def test_maps_use_frozen_inputs_and_identical_review_actor(self):
        manifest = json.loads((HERE / 'manifest.json').read_text())
        expected = {r['path']: r['sha256'] for r in manifest['inputs'].values()}
        for name in MAPS:
            scene = json.loads((ROOT / 'art/maps' / name / 'scene.json').read_text())
            self.assertEqual(scene['actor']['inputs'],
                             {p: h for p, h in expected.items() if '/player/' in p})
            if name == 'thanh-truc-vien':
                self.assertEqual(scene['dummy']['sha256'], expected[scene['dummy']['path']])
        spec = importlib.util.spec_from_file_location(
            'approved_input_raster', ROOT / 'art-source/maps/van-khe-thon/renderer.py')
        renderer = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(renderer)
        actor, anchor = renderer.read_actor()
        self.assertEqual(anchor, manifest['actor_root'])
        self.assertEqual(hashlib.sha256(actor.tobytes()).hexdigest(),
                         manifest['actor_rgba_sha256'])


if __name__ == '__main__':
    unittest.main()
