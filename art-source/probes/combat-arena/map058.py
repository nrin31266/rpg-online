"""Selected map58 fixture: retain source cells and per-row standable runs, never a heightfield."""
import hashlib
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
SOURCE = ROOT / 'art-source/references/nso/maps/layouts/058.bin'
TOP = {1,2,3,4,5,6,7,36,37,54,61,73,74,91,92,93,94,97,98,116,117,118,120}

def payload():
    data = SOURCE.read_bytes()
    signed = [x if x < 128 else x-256 for x in data[:2]]
    offset,key = (2,signed[0]) if sum(signed)==0 else (0,0)
    width,height = data[offset]-key,data[offset+1]-key
    cells = [x-key for x in data[offset+2:]]
    assert (width,height,len(cells)) == (63,14,882)
    tops=[]
    for row in range(height):
        start=None
        for col in range(1,width):
            supported=col<width-1 and cells[row*width+col] in TOP
            if supported and start is None:start=col
            if not supported and start is not None:
                tops.append(dict(x=start,y=row,width=col-start));start=None
    return dict(width=width,height=height,cells=cells,tops=tops,sourceSha256=hashlib.sha256(data).hexdigest(),
                source='NSO map58; TileMap.loadMap tileId1 T_TOP/T_LEFT/T_RIGHT; strip boundary columns for joining Arena',
                borrowedDemo=True)

if __name__=='__main__':
    import sys
    result=payload();path=HERE/'map058.json'
    if '--verify' in sys.argv:assert json.loads(path.read_text())==result
    else:path.write_text(json.dumps(result,separators=(',',':'),ensure_ascii=False)+'\n')
    print('PASS: 63x14 source58 cells/hash and independent standable rows; no heightfield conversion')
