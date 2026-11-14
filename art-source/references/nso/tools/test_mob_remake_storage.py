"""Canonical artwork ownership after deduplication; NSO guards remain unchanged."""
import copy
import json
import unittest
from pathlib import Path
from unittest.mock import patch

import build
import mob_study
import mob_53_hl
import mob_131_hl
import mob_134_hl
import mob_178_hl

MODULES=(mob_53_hl,mob_131_hl,mob_134_hl,mob_178_hl)
ROOT=build.HERE.parents[2]


class CanonicalRemakeStorageChecks(unittest.TestCase):
    def test_all_remake_read_write_destinations_are_canonical(self):
        for module in MODULES:
            mid=module.KEY.split('-')[0];folder=ROOT/'art/mods'/mid
            self.assertEqual(module.SPRITES,folder/'sprites')
            self.assertEqual(module.FOLDER,folder/'study')
            meta=module.load()
            self.assertEqual((build.HERE/meta['source']['file']).resolve(),folder/'source/source.png')
            for entry in meta['assets'].values():
                self.assertEqual((build.HERE/entry['file']).resolve().parent,folder/'sprites')
            for entry in meta['outputs'].values():
                self.assertEqual((build.HERE/entry['file']).resolve().parent,folder/'study')

    def test_direct_reader_does_not_register_remakes_as_nso_assets(self):
        mob_study.load();before=copy.deepcopy(build.ASSETS['mobs'])
        for module in MODULES:
            meta=module.load();mob,images,origin=module.rig(meta)
            self.assertEqual(len(images),len(meta['assets']))
            self.assertTrue(all(image.getbbox() for image in images))
        self.assertEqual(build.ASSETS['mobs'],before)

    def test_original_nso_path_guard_still_rejects_art_mods(self):
        mob_study.load();entry=mob_53_hl.load()['assets']['53_hl_0']
        with patch.dict(build.ASSETS['mobs'],{'53_hl_0':entry}):
            with self.assertRaises(AssertionError):build.asset_image('mobs','53_hl_0')

    def test_legacy_inventory_separates_ownership_without_erasing_artwork_records(self):
        for module in MODULES:
            meta=module.load();before=copy.deepcopy(meta)
            inventory=mob_53_hl.nso_inventory(meta)
            self.assertEqual(inventory['assets'],{})
            self.assertEqual(inventory['outputs'],{})
            self.assertIs(inventory['artwork'],meta)
            self.assertEqual(meta,before)
            self.assertGreater(len(inventory['artwork']['assets']),0)
            self.assertEqual(len(inventory['artwork']['outputs']),3)

    def test_bad_artwork_hash_fails_before_legacy_inventory_is_returned(self):
        meta=copy.deepcopy(mob_53_hl.load());meta['assets']['53_hl_0']['sha256']='0'*64
        with self.assertRaises(AssertionError):mob_53_hl.verify(meta)

    def test_all_31_canonical_assets_exist_and_old_duplicates_are_absent(self):
        ledger=(ROOT/'art/mods/SHA256SUMS').read_text().splitlines()
        self.assertEqual(len(ledger),31)
        actual={p.resolve() for p in (ROOT/'art/mods').rglob('*') if p.suffix in ('.png','.gif')}
        declared=set()
        for line in ledger:
            digest,name=line.split('  ',1);path=ROOT/name;declared.add(path.resolve())
            self.assertEqual(build.sha(path.read_bytes()),digest)
            mid=path.parts[-3]
            if path.parent.name=='sprites':old=build.HERE/'assets/mobs'/path.name
            elif path.parent.name=='study':old=mob_study.FOLDER/path.name
            else:old=ROOT/f'art-source/work/mobs/{mid}_hl/source.png'
            self.assertFalse(old.exists(),str(old))
        self.assertEqual(actual,declared)

    def test_frozen_registry_and_metadata_references_resolve(self):
        data=json.loads((mob_study.FOLDER/'manifest.json').read_text())
        self.assertEqual(set(data['outputs']),mob_study.reference_outputs(data))
        for module in MODULES:
            self.assertEqual((build.HERE/data['artwork_variants'][module.KEY]['manifest']).resolve(),module.META)
            meta=module.load()
            for entry in [meta['source'],*meta['assets'].values(),*meta['outputs'].values()]:
                path=(build.HERE/entry['file']).resolve()
                self.assertTrue(path.is_file(),str(path))
                self.assertEqual(build.sha(path.read_bytes()),entry['sha256'])


if __name__=='__main__':unittest.main()
