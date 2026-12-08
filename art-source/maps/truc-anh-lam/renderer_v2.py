"""Approved Height V1 adapter; retain renderer.py bytes for Map05–07 consumers."""
import importlib.util
from pathlib import Path
_spec=importlib.util.spec_from_file_location('map04_height_v2_helpers',Path(__file__).with_name('renderer.py'))
_recipe=importlib.util.module_from_spec(_spec);_spec.loader.exec_module(_recipe)
def _approved_records(scene):
    a=_recipe.read(_recipe.PACKAGE/'approval.json')
    assert a['status']=='APPROVED_ARTWORK' and a['version']=='truc-anh-lam-approved-v2'
    for name in ['layout','scene']:
        assert _recipe.hashlib.sha256((_recipe.PACKAGE/(name+'.json')).read_bytes()).hexdigest()==a[name+'_sha256'],name
    for path,h in a['history_sha256'].items():assert _recipe.hashlib.sha256((_recipe.ROOT/path).read_bytes()).hexdigest()==h,path
    records=a['artwork_records'];assert set(records)=={'cliff_wall','cliff_bands','rock_face','moss_rocks','moss_outcrop'}
    for name,record in records.items():
        assert set(record)==set(scene['asset_catalog'][name]),name
        for key,value in scene['asset_catalog'][name].items():
            if key not in ['sha256','bbox_px']:assert record[key]==value,(name,key)
    return records
# The private module owns its globals; consumers importing the frozen original are unaffected.
_recipe.approved_records=_approved_records
for _name in dir(_recipe):
    if not _name.startswith('_'):globals()[_name]=getattr(_recipe,_name)
