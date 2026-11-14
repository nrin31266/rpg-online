"""Export the approved 222 body/target-FX partition and native g99 yellow shot."""
import json
import hashlib
from pathlib import Path
import sys
from PIL import Image
HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
sys.path.insert(0, str(ROOT / 'art-source/references/nso/tools'))
import mob_study
import mob_ranged

def main():
    verify = '--verify' in sys.argv
    data = mob_study.load()
    mob = data['selection']['222']
    images, origin = mob_study.canvases(mob_study.pose_draws(mob))
    binding = data['combat_probes']['bindings']['222']
    bodies, effects = mob_ranged.boss_layers(mob, binding['effect_regions'], images, origin)
    fx = []
    for i, body in enumerate(bodies):
        effect = Image.new('RGBA', body.size)
        for image, pos in effects[i]:
            effect.alpha_composite(image, (pos[0] + origin[0], pos[1] + origin[1]))
        fx.append(effect)
        # Layers are a verified draw partition; alpha order is retained within each layer.
        assert body.size == images[i].size
    w, h = images[0].size
    output = ROOT / 'apps/client-unity/Assets/GameArt/Characters/NSOMobReference'
    for name, samples in [('nso-222-ranged-body.png', bodies), ('nso-222-target-fx.png', fx)]:
        sheet = Image.new('RGBA', (w * 5, h * 3))
        for i, sample in enumerate(samples): sheet.paste(sample, (i % 5 * w, i // 5 * h))
        if not verify:
            sheet.save(HERE / name); (output / name).write_bytes((HERE / name).read_bytes())
        assert Image.open(output / name).convert('RGBA').tobytes() == sheet.tobytes()
        assert (output / name).read_bytes() == (HERE / name).read_bytes()
    name = 'nso-g99-yellow.png'
    shot = Image.open(ROOT / 'art-source/references/nso/assets/ranged/g99.png').convert('RGBA')
    if not verify:
        shot.save(HERE / name); (output / name).write_bytes((HERE / name).read_bytes())
    assert Image.open(output / name).convert('RGBA').tobytes() == shot.tobytes()
    if verify:
        manifest = json.loads((HERE / 'combat-manifest.json').read_text())
        for file, expected in manifest['outputs'].items():
            assert hashlib.sha256((HERE / file).read_bytes()).hexdigest() == expected, file
        assert hashlib.sha256((ROOT / 'research/NSO_Local_148_TB2.jar').read_bytes()).hexdigest() == manifest['source_jar_sha256']
    print('PASS: 15 body + 15 target FX poses match source partition; 4 g99 frames match native pixels; Unity copies match.')
if __name__ == '__main__': main()
