"""Exporter acceptance tests; never writes approved inputs or Unity assets."""
import copy
import json
import unittest
from PIL import Image
import export_map as e


class ExportTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.doc = json.loads((e.OUTPUT / 'assembly.json').read_text())

    def test_reference_reconstruction_exact_rgba_and_png(self):
        actual = e.reconstruct(self.doc)
        path = e.PACKAGE / 'review/panorama.png'
        with Image.open(path) as expected:
            self.assertEqual(actual.size, expected.size)
            self.assertEqual(actual.mode, 'RGBA')
            self.assertEqual(actual.tobytes(), expected.convert('RGBA').tobytes())
        self.assertEqual(e.png(actual), path.read_bytes())

    def test_coordinate_origin_axis_and_root_translation(self):
        self.assertEqual(e.pixel_to_world(0, 0, 1728), (0, 18))
        self.assertEqual(e.pixel_to_world(6048, 1728, 1728), (63, 0))
        self.assertEqual(e.pixel_to_world(2214, 936, 1728, root=(300, 7)), (323.0625, 15.25))

    def test_crop_mirror_preserves_anchor_and_pixel_sequence(self):
        im = Image.new('RGBA', (4, 1))
        for x in range(4):
            im.putpixel((x, 0), (x * 60, 0, 0, 255))
        cropped, anchor, pivot = e.transformed_sprite(im, (3, 1), (1, 0, 4, 1), True)
        self.assertEqual([p[0] for p in cropped.getdata()], [180, 120, 60])
        self.assertEqual(anchor, (1, 1))
        self.assertEqual(pivot, (1/3, 0))

    def test_draw_order_is_not_commutative(self):
        expected = e.reconstruct(self.doc)
        altered = copy.deepcopy(self.doc)
        altered['commands'][0], altered['commands'][-1] = altered['commands'][-1], altered['commands'][0]
        self.assertNotEqual(e.reconstruct(altered).tobytes(), expected.tobytes())

    def test_dependency_corruption_fails_closed(self):
        altered = copy.deepcopy(self.doc)
        altered['assets'][0]['sha256'] = '0' * 64
        with self.assertRaises(AssertionError):
            e.reconstruct(altered)

    def test_water_has_four_exact_phases_and_static_geometry(self):
        animated = [c for c in self.doc['commands'] if c['frameAssets']]
        self.assertEqual(len(animated), 1)
        self.assertEqual(len(set(animated[0]['frameAssets'])), 4)
        self.assertEqual(self.doc['frameSeconds'], .24)
        images = [e.reconstruct(self.doc, i) for i in range(4)]
        self.assertEqual(len({e.sha(im.tobytes()) for im in images}), 4)
        # Only the declared water group's rectangle may change between phases.
        c = animated[0]
        from PIL import ImageChops
        for im in images[1:]:
            box = ImageChops.difference(images[0], im).convert('RGB').getbbox()
            self.assertIsNotNone(box)
            self.assertGreaterEqual(box[0], c['x'])
            self.assertGreaterEqual(box[1], c['y'])
            self.assertLessEqual(box[2], c['x'] + c['width'])
            self.assertLessEqual(box[3], c['y'] + c['height'])

    def test_no_panorama_or_actor_is_a_source(self):
        for a in self.doc['assets']:
            self.assertNotIn('/review/', a['path'])
            self.assertNotIn('/approved-inputs/', a['path'])
            self.assertLess(a['width'] * a['height'], 6048 * 1728)
            self.assertTrue(a['sourcePaths'] or a['derivations'])
        self.assertTrue(self.doc['referenceEqualsEnvironment'])
        self.assertEqual(self.doc['referenceActors'], [])

    def test_native_source_and_derived_hashes(self):
        for a in self.doc['assets']:
            raw = (e.ROOT / a['path']).read_bytes()
            self.assertEqual(e.sha(raw), a['sha256'])
            with Image.open(e.ROOT / a['path']) as im:
                self.assertEqual(im.size, (a['width'], a['height']))

    def test_approval_and_all_dependencies_unchanged(self):
        self.assertEqual(e.approval_guard(), self.doc['sourceLocks'])

    def test_resolved_tape_deterministic(self):
        self.assertEqual(e.png(e.reconstruct(self.doc)), e.png(e.reconstruct(self.doc)))
        self.assertEqual([c['order'] for c in self.doc['commands']], list(range(len(self.doc['commands']))))


if __name__ == '__main__':
    unittest.main()
