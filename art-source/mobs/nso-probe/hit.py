"""Export the three native density-3 hit splashes selected by NSO nameBS.m()."""
from pathlib import Path
import hashlib
import json
import sys
from PIL import Image
ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
# Original native density-3 Texture2D path IDs in the local PC resources.assets.
IDS = [2677, 7811, 3351]

def main():
    verify = '--verify' in sys.argv
    manifest = json.loads((HERE / 'hit-manifest.json').read_text()) if verify else {}
    output = ROOT / 'apps/client-unity/Assets/GameArt/Characters/NSOMobReference/nso-hit-splash.png'
    if verify:
        assert hashlib.sha256(output.read_bytes()).hexdigest() == manifest['sheet_sha256']
        assert output.read_bytes() == (HERE / output.name).read_bytes()
        print('PASS: hit sheet and Unity copy match recorded native density-3 export')
        return
    import UnityPy
    source = ROOT / 'research/Nso219Pc/Ninja School 2.1.9_Data/resources.assets'
    env = UnityPy.load(str(source))
    sheet = Image.new('RGBA', (96 * 3, 96))
    records = []
    for i, path_id in enumerate(IDS):
        texture = env.objects[path_id].read() if isinstance(env.objects, dict) else next(o for o in env.objects if o.path_id == path_id).read()
        image = texture.image.convert('RGBA')
        assert texture.m_Name == f'sp{i}'
        sheet.alpha_composite(image, ((i * 96) + (96 - image.width) // 2, (96 - image.height) // 2))
        records.append({'name': texture.m_Name, 'path_id': path_id, 'size': list(image.size), 'rgba_sha256': hashlib.sha256(image.tobytes()).hexdigest()})
    sheet.save(HERE / output.name)
    output.write_bytes((HERE / output.name).read_bytes())
    manifest = {'status': 'borrowed-demo', 'source': str(source.relative_to(ROOT)), 'source_sha256': hashlib.sha256(source.read_bytes()).hexdigest(), 'density': 3, 'textures': records, 'sheet_sha256': hashlib.sha256(output.read_bytes()).hexdigest(), 'source_binding': 'nameBK.a(nameGE) target contact -> nameBS.a(x,y,attackerFacing); nameBS.m loads /e/sp0..2; six ticks, frame=tick>>1, dx=facing*4/tick, dy=-1/tick; painted after mobs, before local player'}
    (HERE / 'hit-manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n')

if __name__ == '__main__': main()
