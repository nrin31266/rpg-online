"""Canonical artwork ownership after deduplication; NSO guards remain unchanged."""
import copy
import json
import unittest
from pathlib import Path
from unittest.mock import patch
from types import SimpleNamespace

import build
import mob_study
import mob_53_hl
import mob_131_hl
import mob_134_hl
import mob_178_hl

MODULES=(mob_53_hl,mob_131_hl,mob_134_hl,mob_178_hl)
ROOT=build.HERE.parents[2]


def current_metadata(module):
    manifest = module.ARTWORK/'manifest.json'
    if manifest.is_file():
        return json.loads(manifest.read_text()),module.ARTWORK
    return module.load(),build.HERE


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

    def test_declared_canonical_assets_exist_and_old_duplicates_are_absent(self):
        ledger=(ROOT/'art/mods/SHA256SUMS').read_text().splitlines()
        self.assertTrue(ledger)
        actual={p.resolve() for p in (ROOT/'art/mods').rglob('*') if p.suffix in ('.png','.gif')}
        declared=set()
        for line in ledger:
            digest,name=line.split('  ',1);path=ROOT/name
            self.assertNotIn(path.resolve(),declared,'Duplicate checksum entry')
            self.assertTrue(path.resolve().is_relative_to((ROOT/'art/mods').resolve()))
            declared.add(path.resolve())
            self.assertEqual(build.sha(path.read_bytes()),digest)
            mid=path.parts[-3]
            if path.parent.name=='sprites':old=build.HERE/'assets/mobs'/path.name
            elif path.parent.name=='study':old=mob_study.FOLDER/path.name
            else:old=ROOT/f'art-source/work/mobs/{mid}_hl/source.png'
            self.assertFalse(old.exists(),str(old))
        # Ledger scope is the original four mobs; local manifests also declare
        # approved additions such as dummy0. Do not invent a fixed total or ignore
        # an undeclared PNG/GIF merely because a new directory has appeared.
        for manifest in (ROOT/'art/mods').glob('*/manifest.json'):
            meta=json.loads(manifest.read_text())
            entries=[meta['source'],*meta.get('assets',{}).values(),*meta['outputs'].values()]
            if 'death_source' in meta:entries.append(meta['death_source'])
            for entry in entries:
                path=(manifest.parent/entry['file']).resolve()
                self.assertTrue(path.is_relative_to(manifest.parent.resolve()))
                self.assertEqual(build.sha(path.read_bytes()),entry['sha256'])
                declared.add(path)
        self.assertEqual(actual,declared)

    def test_frozen_registry_and_metadata_references_resolve(self):
        data=json.loads((mob_study.FOLDER/'manifest.json').read_text())
        self.assertEqual(set(data['outputs']),mob_study.reference_outputs(data))
        for module in MODULES:
            self.assertEqual((build.HERE/data['artwork_variants'][module.KEY]['manifest']).resolve(),module.META)
            # Registry still records the frozen provenance adapter; the local
            # owner carries current Death reviews, hashes and action mapping.
            meta,base=current_metadata(module)
            entries=[meta['source'],*meta['assets'].values(),*meta['outputs'].values()]
            if 'death_source' in meta:entries.append(meta['death_source'])
            for entry in entries:
                path=(base/entry['file']).resolve()
                self.assertTrue(path.is_file(),str(path))
                self.assertEqual(build.sha(path.read_bytes()),entry['sha256'])

    def test_legacy_render_routes_to_current_owner_without_extracting_or_writing(self):
        for module,mid in ((mob_53_hl,'53'),(mob_131_hl,'131'),(mob_134_hl,'134'),(mob_178_hl,'178')):
            current=SimpleNamespace(render=lambda:None)
            with patch.object(mob_53_hl,'active_review',return_value=current) as owner, \
                 patch.object(module,'extract',side_effect=AssertionError('stale extractor used')), \
                 patch.object(current,'render') as render:
                module.render(module.load())
                owner.assert_called_once_with(mid)
                render.assert_called_once_with()

    def test_legacy_verify_routes_to_current_owner_and_keeps_nso_inventory_empty(self):
        for module,mid in ((mob_53_hl,'53'),(mob_131_hl,'131'),(mob_134_hl,'134'),(mob_178_hl,'178')):
            meta,_=current_metadata(module)
            current=SimpleNamespace(verify=lambda:None,load=lambda:meta)
            with patch.object(mob_53_hl,'active_review',return_value=current) as owner, \
                 patch.object(module,'extract',side_effect=AssertionError('stale extractor used')), \
                 patch.object(current,'verify') as verify:
                result=module.verify()
                owner.assert_called_once_with(mid);verify.assert_called_once_with()
                self.assertEqual(result,{'assets':{},'outputs':{},'artwork':meta})


if __name__=='__main__':unittest.main()
