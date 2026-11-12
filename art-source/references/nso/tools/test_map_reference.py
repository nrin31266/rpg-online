"""Regress submerged pillars/terrain and the source's two-pass water composition."""

import unittest

from PIL import Image

import map_reference as maps


class SubmergedTerrainTests(unittest.TestCase):
    def test_recommendations_cover_all_eight_game_contexts_with_distinct_sources(self):
        import json
        data = json.loads((maps.HERE / "manifest.json").read_text())
        self.assertEqual({c["id"] for c in data["recommended"] if not c.get("exploration")}, {
            "van-khe-thon", "thanh-truc-vien", "luan-vo-dai", "suong-hoa-nguyen",
            "truc-anh-lam", "bach-van-nhai", "xich-nham-coc", "co-an-cam-dia"})
        choices = [choice for context in data["recommended"] for choice in context["choices"]]
        self.assertEqual(len(choices), 33)
        self.assertEqual(len({c["id"] for c in choices}), len(choices))
        self.assertTrue({29, 35, 45, 53, 116, 163, 167, 176}.isdisjoint(c["id"] for c in choices))
        entries = {m["id"]: m for m in data["maps"]}
        for choice in choices:
            left, top, right, bottom = choice["crop_tiles"]
            self.assertTrue(0 <= left < right <= entries[choice["id"]]["width"])
            self.assertTrue(0 <= top < bottom <= entries[choice["id"]]["height"])

    def test_group_pages_cover_every_image_once_without_oversized_sheets(self):
        import json
        data = json.loads((maps.HERE / "manifest.json").read_text())
        pages = maps.group_pages(data)
        ids = [entry["id"] for page in pages for entry in page["entries"]]
        self.assertEqual(len(ids), len(set(ids)))
        self.assertEqual(set(ids), {entry["id"] for entry in data["maps"]})
        self.assertTrue(all(1 <= len(page["entries"]) <= 8 for page in pages))
        self.assertEqual(len({page["path"] for page in pages}), len(pages))
        self.assertEqual(len(pages), 25)

    def test_source_underlay_cases(self):
        # Expected IDs are traced from nameDQ.a; different atlases do not share an ID grammar.
        for atlas, column, expected in [
            (1, [22, 19], 22),
            (2, [22, 19], 22),
            (2, [111, 19], 111),
            (2, [55, 19], 55),
            (2, [55, 19, 19], 55),
            (2, [0, 134], 133),
            (3, [12, 25], 12),
            (3, [45, 25], 44),
            (4, [16, 76], 18),
            (4, [6, 77], 8),
            (4, [53, 76], 57),
            (4, [13, 76], 0),
            (4, [24, 77], 0),
            (4, [0, 76], 0),
        ]:
            with self.subTest(atlas=atlas, column=column):
                supports = maps.support_flags(atlas, column, 1)
                self.assertEqual(maps.base_tile(atlas, column, 1, len(column) - 1, supports), expected)

    def test_open_water_does_not_invent_a_support(self):
        cells = [0, 19, 19]
        supports = maps.support_flags(2, cells, 1)
        self.assertEqual(supports, [False, False, False])
        self.assertEqual(maps.base_tile(2, cells, 1, 2, supports), 19)

    def test_lang_chai_pillar_survives_above_the_wave(self):
        import json
        data = json.loads((maps.HERE / "manifest.json").read_text())
        entry = next(m for m in data["maps"] if m["id"] == 32)
        # Real source column (7,17) crosses the surface at (7,18), with no Object covering it.
        with Image.open(maps.HERE / entry["image"]) as actual:
            cell = actual.crop((7 * 72, 18 * 72, 8 * 72, 19 * 72)).convert("RGBA")
        expected = Image.new("RGBA", (72, 72), data["background"])
        expected.alpha_composite(maps.tile(2, 55))
        expected.alpha_composite(maps.water("wts"))
        self.assertEqual(cell.convert("RGB").tobytes(), expected.convert("RGB").tobytes())
        self.assertEqual(cell.getpixel((36, 0)), maps.tile(2, 55).getpixel((36, 0)))

    def test_foreground_is_deferred(self):
        self.assertEqual(maps.base_tile(3, [103], 1, 0, [False]), 0)

    def test_probe_piers_continue_through_water_without_filling_open_water(self):
        cells = [101, 0, 134, 134, 35, 35, 6, 6]
        repaired = maps.probe_base_tiles(2, cells, 2)
        self.assertEqual(repaired, [101, 0, 55, 133, 55, 35, 6, 6])
        self.assertEqual(maps.base_tile(2, cells, 2, 2, maps.support_flags(2, cells, 2)), 133)

    def test_majo_probe_repairs_only_the_four_real_pier_water_cells(self):
        import json
        data = json.loads((maps.HERE / "manifest.json").read_text())
        entry = next(m for m in data["maps"] if m["id"] == 135)
        width, height, cells = maps.decode((maps.HERE / entry["layout"]).read_bytes())
        flags = maps.support_flags(2, cells, width)
        repaired = maps.probe_base_tiles(2, cells, width)
        changed = [i for i,v in enumerate(repaired) if v != maps.base_tile(2, cells, width, i, flags)]
        self.assertEqual([(i % width, i // width) for i in changed], [(83,12),(86,12),(89,12),(92,12)])
        self.assertEqual({repaired[i] for i in changed}, {55})

    def test_full_local_archive_has_no_missing_or_duplicate_ids(self):
        import json
        data = json.loads((maps.HERE / "manifest.json").read_text())
        entries = data["maps"] + data["unrendered_maps"]
        self.assertEqual(len(entries), 177)
        self.assertEqual({entry["id"] for entry in entries}, set(range(177)))
        self.assertEqual(len(data["maps"]), 160)
        recovered = [entry for entry in data["maps"] if entry.get("atlas_matches")]
        self.assertEqual({entry["id"] for entry in recovered}, {118, 119, 129, 149})
        for entry in recovered:
            self.assertEqual(entry["source_tile_id"], 0)
            for mid in entry["atlas_matches"]:
                reference = next(m for m in data["maps"] if m["id"] == mid)
                self.assertEqual(entry["tile_id"], reference["tile_id"])
                self.assertEqual(maps.decode((maps.HERE / entry["layout"]).read_bytes()),
                                 maps.decode((maps.HERE / reference["layout"]).read_bytes()))
        for entry in data["unrendered_maps"]:
            self.assertEqual(entry["tile_id"], 0)
            self.assertNotIn("image", entry)
            self.assertTrue((maps.HERE / entry["layout"]).is_file())

    def test_fuki_body_water_retains_source_tile_and_reports_source_anomaly(self):
        import json
        data = json.loads((maps.HERE / "manifest.json").read_text())
        entry = next(m for m in data["maps"] if m["id"] == 26)
        self.assertTrue(entry["render_notes"])
        image = maps.render(entry, data["background"])
        # Actual Fuki pool body at (83,9); uwt is painted near the origin by the source bug.
        actual = image.crop((83 * 72, 9 * 72, 84 * 72, 10 * 72))
        expected = Image.new("RGBA", (72, 72), data["background"])
        expected.alpha_composite(maps.tile(2, 35))
        self.assertEqual(actual.tobytes(), expected.convert("RGB").tobytes())


if __name__ == "__main__":
    unittest.main()
