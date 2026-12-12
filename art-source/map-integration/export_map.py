"""Resolve approved artwork into a versioned render tape, not a second layout.

Only Map01 is registered. Its adapter executes the existing approved renderer
while tracing Pillow operations; no coordinates or terrain rules are reauthored.
Run with -B. Outputs and Unity imports are derived, never approval inputs.
"""
import argparse
import hashlib
import importlib.util
import io
import json
import sys
from pathlib import Path
from PIL import Image, ImageChops

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'art-source/maps/van-khe-thon'
PACKAGE = ROOT / 'art/maps/van-khe-thon'
OUTPUT = Path(__file__).resolve().parent / 'exports/van-khe-thon'
sys.setrecursionlimit(12000)


def sha(raw):
    return hashlib.sha256(raw).hexdigest()


def png(im):
    out = io.BytesIO()
    im.save(out, format='PNG')
    return out.getvalue()


def write_if_changed(path, raw):
    path.parent.mkdir(parents=True, exist_ok=True)
    if not path.exists() or path.read_bytes() != raw:
        path.write_bytes(raw)


def approved_builder():
    # These modules have no import-time writers. Never call build.run here.
    sys.path.insert(0, str(SOURCE))
    spec = importlib.util.spec_from_file_location('approved_map01_build', SOURCE / 'build.py')
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def approval_guard():
    records = {}
    for line in (PACKAGE / 'SHA256SUMS').read_text().splitlines():
        digest, name = line.split('  ', 1)
        if sha((ROOT / name).read_bytes()) != digest:
            raise ValueError('Approved dependency differs: ' + name)
        records[name] = digest
    a = json.loads((PACKAGE / 'approval.json').read_text())
    assert a['status'] == 'APPROVED_ARTWORK'
    assert a['panorama_sha256'] == sha((PACKAGE / 'review/panorama.png').read_bytes())
    return records


def intersection(a, b):
    r = max(a[0], b[0]), max(a[1], b[1]), min(a[2], b[2]), min(a[3], b[3])
    return r if r[0] < r[2] and r[1] < r[3] else None


def pixel_to_world(x, y, height, ppu=96, root=(0, 0)):
    return root[0] + x / ppu, root[1] + (height - y) / ppu


def transformed_sprite(im, anchor, crop=None, mirror=False):
    """Anchor convention for future adapters; Map01 itself has no mirrors."""
    ax, ay = anchor
    if crop:
        im = im.crop(tuple(crop))
        ax -= crop[0]
        ay -= crop[1]
    if mirror:
        im = im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        ax = im.width - ax
    return im, (ax, ay), (ax / im.width, 1 - ay / im.height)


class TapeTrace:
    """Functional operation DAG attached to Pillow images only during render.

    Binary masks distribute over source-over, so masked terrain is emitted as
    bounded source fragments, never a flattened terrain canvas. Intermediate
    translucent groups retain their original rounding (the small water group).
    """
    def __init__(self):
        self.nodes = []
        self.original = {}

    def node(self, kind, **kw):
        n = dict(id=len(self.nodes), kind=kind, **kw)
        self.nodes.append(n)
        return n

    def context(self):
        result = []
        frame = sys._getframe(2)
        while frame:
            path = Path(frame.f_code.co_filename)
            if path.parent == SOURCE:
                rec = dict(file=str(path.relative_to(ROOT)), method=frame.f_code.co_name,
                           line=frame.f_lineno)
                for name in ['group', 'phase', 'include_canopy']:
                    value = frame.f_locals.get(name)
                    if isinstance(value, (str, int, bool)):
                        rec[name] = value
                for name in ['p', 'layer', 'placement']:
                    value = frame.f_locals.get(name)
                    if isinstance(value, dict):
                        rec[name] = {k: value[k] for k in ['id', 'asset', 'module', 'tile', 'layer', 'assembly', 'xy_px', 'root_px', 'anchor_px'] if k in value}
                result.append(rec)
            frame = frame.f_back
        return result

    def register(self, im, path, alias):
        raw = (ROOT / path).read_bytes()
        im._hl_node = self.node('source', path=path, source_sha256=sha(raw), alias=alias,
                                size=list(im.size), partial=bool(sum(im.getchannel('A').histogram()[1:255])))

    def get(self, im):
        if not hasattr(im, '_hl_node'):
            raise ValueError('Untraced visual operation: ' + str(im.size))
        return im._hl_node

    def __enter__(self):
        self.original = dict(new=Image.new, alpha=Image.Image.alpha_composite,
                             crop=Image.Image.crop, copy=Image.Image.copy, putalpha=Image.Image.putalpha)
        trace = self

        def new(mode, size, color=0):
            im = trace.original['new'](mode, size, color)
            if mode == 'RGBA':
                im._hl_node = trace.node('clear', size=list(size), color=list(im.getpixel((0, 0))), partial=False)
            return im

        def copy(im):
            out = trace.original['copy'](im)
            if hasattr(im, '_hl_node'):
                out._hl_node = im._hl_node
            return out

        def crop(im, box=None):
            out = trace.original['crop'](im, box)
            if hasattr(im, '_hl_node'):
                b = list(box or [0, 0, im.width, im.height])
                out._hl_node = trace.node('crop', parent=im._hl_node, box=b,
                                          size=list(out.size), partial=im._hl_node['partial'])
            return out

        def alpha(im, source, dest=(0, 0), source_rect=(0, 0)):
            parent = trace.get(im)
            child = trace.get(source)
            # Preserve source-over rounding for translucent intermediate groups.
            translucent_group = child['kind'] not in ['source', 'crop', 'baked'] and child['partial']
            bbox = source.getbbox() if translucent_group else None
            context = trace.context()
            trace.original['alpha'](im, source, dest, source_rect)
            if bbox:
                # Resolve this LOCAL alpha island with its exact module-built
                # underlay. Linear GPU blending otherwise differs from Pillow.
                # This is never a crop/read of the approved panorama: both DAG
                # parents below are the live source operations at this pass.
                dx, dy = dest
                sx, sy = source_rect[:2]
                underlay_box = tuple(v + (dx-sx if i % 2 == 0 else dy-sy) for i, v in enumerate(bbox))
                pixels = trace.original['crop'](im, underlay_box)
                if pixels.getchannel('A').getextrema() == (255, 255):
                    child = trace.node('baked', parent=child, underlay=parent['id'], bbox=list(bbox), pixels=pixels,
                                       size=list(source.size), partial=False,
                                       reason='local source-over island on opaque module underlay; Linear-safe')
                else:
                    child = trace.node('baked', parent=child, bbox=list(bbox), pixels=trace.original['crop'](source, bbox),
                                       size=list(source.size), partial=True, reason='intermediate source-over alpha rounding')
            im._hl_node = trace.node('over', parent=parent, child=child, dest=list(dest),
                                     source=list(source_rect), size=list(im.size), context=context,
                                     partial=parent['partial'] or child['partial'])

        def putalpha(im, alpha):
            parent = trace.get(im) if hasattr(im, '_hl_node') else None
            before = im.getchannel('A') if parent else None
            trace.original['putalpha'](im, alpha)
            if parent:
                after = im.getchannel('A')
                mask = after.point(lambda v: 255 if v else 0)
                if ImageChops.multiply(before, mask).tobytes() != after.tobytes():
                    raise ValueError('Non-binary group mask needs a dedicated adapter operation')
                im._hl_node = trace.node('clip', parent=parent, mask=mask, size=list(im.size),
                                         mask_sha256=sha(mask.tobytes()), context=trace.context(), partial=parent['partial'])

        Image.new = new
        Image.Image.copy = copy
        Image.Image.crop = crop
        Image.Image.alpha_composite = alpha
        Image.Image.putalpha = putalpha
        return self

    def __exit__(self, *args):
        Image.new = self.original['new']
        for name, method in [('alpha_composite', 'alpha'), ('crop', 'crop'), ('copy', 'copy'), ('putalpha', 'putalpha')]:
            setattr(Image.Image, name, self.original[method])

    def records(self):
        return [{k: (v['id'] if k in ['parent', 'child'] else v)
                 for k, v in n.items() if k not in ['pixels', 'mask']} for n in self.nodes]


class AssetTable:
    def __init__(self, output):
        self.output = output
        self.items = {}

    def add(self, im, source=None, provenance=None):
        raw = (ROOT / source).read_bytes() if source else png(im)
        digest = sha(raw)
        key = 'a_' + digest
        if key not in self.items:
            path = source or str((self.output / 'derived' / (digest + '.png')).relative_to(ROOT))
            if not source:
                write_if_changed(ROOT / path, raw)
            self.items[key] = dict(id=key, path=path, sha256=digest, width=im.width, height=im.height,
                                   sourcePaths=[], derivations=[])
        rec = self.items[key]
        if source and source not in rec['sourcePaths']:
            rec['sourcePaths'].append(source)
        if provenance and provenance not in rec['derivations']:
            rec['derivations'].append(provenance)
        return key


def resolve(trace, root, assets):
    commands = []

    def emit(im, xy, bounds, masks, context, operation, source=None, crop=None, fill=False):
        x, y = xy
        target = intersection(bounds, (x, y, x + im.width, y + im.height))
        if not target:
            return
        box = (target[0] - x, target[1] - y, target[2] - x, target[3] - y)
        piece = im.crop(box)
        for mask, mx, my in masks:
            a = mask.crop((target[0] - mx, target[1] - my, target[2] - mx, target[3] - my))
            piece.putalpha(ImageChops.multiply(piece.getchannel('A'), a))
        bbox = piece.getbbox()
        if not bbox:
            return
        original = box == (0, 0, im.width, im.height) and piece.tobytes() == im.tobytes()
        provenance = dict(operation=operation, crop=list(box), masks=[sha(m.tobytes()) for m, _, _ in masks])
        key = assets.add(piece, source if original else None, provenance)
        # Every actual placement is resolved; anchor is normalized to top-left.
        commands.append(dict(order=len(commands), asset=key, x=target[0], y=target[1],
                             width=piece.width, height=piece.height, anchorPx=[0, 0], pivot=[0, 1],
                             scale=[1, 1], mirrorX=False, crop=list(box), operation=operation,
                             context=context, passName=(context[0].get('group') or context[0].get('method')) if context else 'canvas',
                             frameAssets=[]))

    def walk(n, x, y, bounds, masks=(), context=()):
        bounds = intersection(bounds, (x, y, x + n['size'][0], y + n['size'][1]))
        if not bounds:
            return
        kind = n['kind']
        if kind == 'clear':
            if n['color'][3]:
                im = Image.new('RGBA', (1, 1), tuple(n['color']))
                key = assets.add(im, provenance=dict(operation=n['id'], kind='Image.new fill'))
                commands.append(dict(order=len(commands), asset=key, x=bounds[0], y=bounds[1],
                                     width=bounds[2]-bounds[0], height=bounds[3]-bounds[1],
                                     anchorPx=[0, 0], pivot=[0, 1], scale=[bounds[2]-bounds[0], bounds[3]-bounds[1]],
                                     mirrorX=False, crop=[0, 0, 1, 1], operation=n['id'], context=[], passName='canvas_fill', frameAssets=[]))
        elif kind == 'source':
            with Image.open(ROOT / n['path']) as f:
                emit(f.convert('RGBA'), (x, y), bounds, masks, context, n['id'], n['path'])
        elif kind == 'crop':
            walk(n['parent'], x-n['box'][0], y-n['box'][1], bounds, masks, context)
        elif kind == 'clip':
            walk(n['parent'], x, y, bounds, (*masks, (n['mask'], x, y)), context)
        elif kind == 'baked':
            bx, by, _, _ = n['bbox']
            emit(n['pixels'], (x+bx, y+by), bounds, masks, context, n['id'])
        elif kind == 'over':
            walk(n['parent'], x, y, bounds, masks, context)
            sx, sy = n['source'][:2]
            dx, dy = n['dest']
            child_bounds = bounds
            if len(n['source']) == 4:
                child_bounds = intersection(bounds, (x+dx, y+dy, x+dx+n['source'][2]-sx, y+dy+n['source'][3]-sy))
            if child_bounds:
                walk(n['child'], x+dx-sx, y+dy-sy, child_bounds, masks, (*n['context'], *context))
        else:
            raise ValueError(kind)

    walk(root, 0, 0, (0, 0, *root['size']))
    return commands


def reconstruct(document, phase=0):
    by_id = {a['id']: a for a in document['assets']}
    im = Image.new('RGBA', (document['width'], document['height']))
    for c in document['commands']:
        key = c['frameAssets'][phase] if c['frameAssets'] else c['asset']
        rec = by_id[key]
        raw = (ROOT / rec['path']).read_bytes()
        assert sha(raw) == rec['sha256'], rec['path']
        with Image.open(io.BytesIO(raw)) as f:
            src = f.convert('RGBA')
        if c['mirrorX']:
            src = src.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        if src.size != (c['width'], c['height']):
            assert c['passName'] == 'canvas_fill'
            src = src.resize((c['width'], c['height']), Image.Resampling.NEAREST)
        im.alpha_composite(src, (c['x'], c['y']))
    return im


def export(output=OUTPUT, evidence=None):
    locks = approval_guard()
    builder = approved_builder()
    data = builder.load()
    assets = AssetTable(output)
    all_commands = []
    records = []
    phase_hashes = []
    for phase in range(4):
        with TapeTrace() as trace:
            layout, scene, bridge, tiles, scenery, terrain, bm, actor, anchor = data
            for images, catalog in [(tiles, layout['tile_catalog']), (scenery, scene['asset_catalog']), (terrain, scene['terrain_modules'])]:
                for name, rec in catalog.items():
                    if name in images:
                        trace.register(images[name], rec['path'], name)
            for name, im in bm.items():
                trace.register(im, 'art/maps/forest-bridge-stream-01/modules/' + bridge['modules'][name]['file'], name)
            result = builder.render(data, phase=phase)
            root = trace.get(result)
        commands = resolve(trace, root, assets)
        all_commands.append(commands)
        records.append(trace.records())
        phase_hashes.append(sha(result.tobytes()))
        if phase == 0:
            with Image.open(PACKAGE / 'review/panorama.png') as approved:
                assert approved.size == result.size and approved.convert('RGBA').tobytes() == result.tobytes()
    commands = all_commands[0]
    for i, c in enumerate(commands):
        versions = [p[i] for p in all_commands]
        assert all(len(p) == len(commands) for p in all_commands)
        for v in versions:
            assert all(v[k] == c[k] for k in ['x', 'y', 'width', 'height', 'scale', 'pivot', 'mirrorX'])
        if len({v['asset'] for v in versions}) > 1:
            c['frameAssets'] = [v['asset'] for v in versions]
    document = dict(schema='huyen-lo-resolved-artwork-v1', adapter='van-khe-thon-v1',
                    exporter=dict(path=str(Path(__file__).relative_to(ROOT)), sha256=sha(Path(__file__).read_bytes())),
                    mapId='mock_vankhe', targetRoot='MapRoot_MockVanKhe', width=6048, height=1728, ppu=96, gridPx=72,
                    coordinateSystem='top-left pixels, +Y down; normalized top-left anchors',
                    artworkVersion=json.loads((PACKAGE/'approval.json').read_text())['version'], sourceLocks=locks,
                    locks=[dict(path=path, sha256=digest) for path, digest in locks.items()],
                    frameSeconds=0.24, frameCount=4, assets=list(assets.items.values()), commands=commands,
                    operations=records, referenceActors=[], gameplayEnvironmentExcludes=['actors', 'NPC', 'mob', 'QA markers'],
                    referenceEqualsEnvironment=True)
    parity = []
    for phase in range(4):
        rebuilt = reconstruct(document, phase)
        assert sha(rebuilt.tobytes()) == phase_hashes[phase], ('export drift', phase)
        parity.append(dict(frame=phase, rgbaSha256=phase_hashes[phase], changedPixels=0))
        if evidence:
            write_if_changed(evidence / f'python-reconstruction-{phase}.png', png(rebuilt))
    write_if_changed(output / 'assembly.json', (json.dumps(document, ensure_ascii=False, indent=2)+'\n').encode())
    # Only retire this exporter's own stale hash-named fragments, never sources.
    selected = {Path(a['path']).name for a in document['assets'] if not a['sourcePaths']}
    for path in (output / 'derived').glob('*.png'):
        if len(path.stem) == 64 and all(ch in '0123456789abcdef' for ch in path.stem) and path.name not in selected:
            path.unlink()
    report = dict(status='PASS', dimensions=[6048, 1728], mode='RGBA', phases=parity,
                  placements=len(commands), importedImages=len(assets.items),
                  animatedPlacements=sum(bool(c['frameAssets']) for c in commands),
                  referenceEqualsEnvironment=True, actorCount=0)
    if evidence:
        write_if_changed(evidence / 'python-parity.json', (json.dumps(report, indent=2)+'\n').encode())
    print(json.dumps(report))
    return document


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--map', choices=['van-khe-thon'], default='van-khe-thon')
    parser.add_argument('--output', type=Path, default=OUTPUT)
    parser.add_argument('--evidence', type=Path)
    args = parser.parse_args()
    export(args.output, args.evidence)
