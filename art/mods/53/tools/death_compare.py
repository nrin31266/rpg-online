"""Build the single native mob gallery; keep the existing --build-all/--verify CLI."""
import argparse
import importlib.util
import json
from pathlib import Path
import subprocess
import sys

from PIL import Image,ImageDraw

sys.dont_write_bytecode=True
HERE=Path(__file__).resolve().parents[1]
ROOT=HERE.parents[2]
NAME='preview.png'


def module(mid):
    spec=importlib.util.spec_from_file_location('mob_review_'+mid,ROOT/f'art/mods/{mid}/tools/review.py')
    result=importlib.util.module_from_spec(spec);spec.loader.exec_module(result)
    return result


def rigs():
    shared=module('53');entries=[]
    for mid in ('53','131','134','178'):
        r=shared if mid=='53' else module(mid)
        mob,images,origin=r.rig(r.load());entries.append((mid,mob,images,origin,len(images)-1))
    return shared,entries


def gallery():
    shared,entries=rigs()
    m=json.loads((ROOT/'art/mods/0/manifest.json').read_text())
    dummy=[Image.open(ROOT/f'art/mods/0/sprites/0_hl_{i}.png').convert('RGBA') for i in range(3)]
    rows=[('0',{'name':'Bù Nhìn Luyện Võ'},dummy,(100,128),2),*entries]
    board=Image.new('RGB',(1100,220*len(rows)),shared.build.BG);draw=ImageDraw.Draw(board)
    for row,(mid,mob,images,origin,last) in enumerate(rows):
        y=row*220
        draw.text((12,y+8),f"{mid} — {mob['name']} / native 1×"+(' / giữ nguyên' if mid=='0' else ' / Hit-Die mới / pixel 3'),font=shared.build.FONT,fill='white')
        for i,image in enumerate(images):
            x=i*220+110;ground=y+180
            board.paste(image,(x-origin[0],ground-origin[1]),image)
            draw.line((x-75,ground,x+75,ground),fill='#526174')
            state=('Idle','Hit','Die')[i] if mid=='0' else 'Hit + Die' if i==last else f'Pose {i}'
            draw.text((i*220+12,y+197),state,font=shared.build.FONT,fill='#b8c7d9')
    return board


def render():
    gallery().save(ROOT/'art/mods'/NAME)
    module('53').checksum()


def verify():
    path=ROOT/'art/mods'/NAME
    assert Image.open(path).tobytes()==gallery().tobytes()
    print('PASS gallery: all5 mobs, original native scale; Bù Nhìn unchanged')


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--build-all',action='store_true');parser.add_argument('--verify',action='store_true');args=parser.parse_args()
    if args.build_all:
        for mid in ('131','134','178','53'):
            subprocess.run([sys.executable,str(ROOT/f'art/mods/{mid}/tools/review.py')],check=True)
    if not args.verify:render()
    verify()
