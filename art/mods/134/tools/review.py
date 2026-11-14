"""Whole-sheet 134 owner; shared Hit/Die, correct NSO sampler, existing combat."""
import argparse
import json
from pathlib import Path
import sys
from types import SimpleNamespace
from PIL import Image
HERE=Path(__file__).resolve().parents[1]
ROOT=HERE.parents[2]
sys.path.insert(0,str(ROOT/'art-source/references/nso/tools'))
import mob_53_hl
import mob_134_hl as legacy
shared=mob_53_hl.active_review('53')
build,mob_study,mob_ranged=shared.build,shared.mob_study,shared.mob_ranged
pipeline,sha=shared.pipeline,shared.sha
NAMES=legacy.NAMES
SAMPLE_MS,DEATH_SAMPLES=100,48


def load():
    return json.loads((HERE/'manifest.json').read_text())


def rig(meta):
    return pipeline.rig(meta)


def death_timeline(mirrored=False):
    return shared.reference_timeline(3,airborne=True,mirrored=mirrored)


def death_layer(images,origin,sample,size,root):
    return shared.reference_layer(images[sample['pose']],origin,sample,size,root)


def death_cell(images,origin,tick,mirror=False):
    return shared.reference_cell(images,origin,tick,mirror,pose=3,airborne=True)


def actions_frame(meta,mob,images,origin,tick,mirror):
    frame=legacy.action_grid(meta,mob,images,origin,tick,mirror)
    # Preserve living bob; Death follows the airborne source path without bob.
    cell=death_cell(images,origin,tick,mirror)
    frame.paste(cell,(cell.width,2*cell.height))
    return frame


def sheet(images,origin):
    return pipeline.sheet(load(),images,origin,mob_study,build)


def combat_frames(meta,mob,images,origin):
    mob_study.load()
    yield from legacy.combat_frames(meta,mob,images,origin)


def record(path):
    return pipeline.record(path,HERE)


def render():
    pipeline.render(SimpleNamespace(**globals()))


def verify():
    pipeline.verify(SimpleNamespace(**globals()))


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--verify',action='store_true');args=parser.parse_args()
    if not args.verify:render()
    verify()
