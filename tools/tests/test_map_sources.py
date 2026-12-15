"""Check the same input paths and byte hashes as GameplayMapAuthoring.LoadSpatial."""

import hashlib
import json
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[2]


class MapSourceTests(unittest.TestCase):
    def test_spatial_dependencies_match_exported_zones(self):
        manifest = ROOT / "art-source/map-integration/zone-sources.json"
        zones = json.loads(manifest.read_text(encoding="utf-8"))["zones"]
        self.assertTrue(zones)
        for zone in zones:
            spatial = ROOT / zone["spatial"]
            data = json.loads(spatial.read_text(encoding="utf-8"))
            self.assertEqual(zone["zoneId"], data["mapId"])
            self.assertTrue(data["sourceLocks"])
            for relative, expected in data["sourceLocks"].items():
                with self.subTest(zone=zone["zoneId"], source=relative):
                    path = (ROOT / relative).resolve()
                    self.assertTrue(path.is_relative_to(ROOT))
                    self.assertTrue(path.is_file(), relative)
                    self.assertEqual(hashlib.sha256(path.read_bytes()).hexdigest(), expected)
