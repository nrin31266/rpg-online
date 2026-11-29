"""Extract source cells, then fit square icons; filenames carry stable art IDs."""
import hashlib
import json
from pathlib import Path
import unicodedata
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
GROUPS = {
    'equipment': ('items/equipment', 'ITM-EQ'),
    'jade_seal_tiers': ('items/equipment', 'ITM-JS'),
    'supplies': ('items/supplies', 'ITM-SUP'),
    'quest_studies': ('items/quest-studies', 'QUEST'),
    'travel_icons': ('travel', 'TRAVEL'),
    'skill_icons': ('skills/icons', 'SKILL'),
}


def slug(name):
    text = unicodedata.normalize('NFKD', name.replace('Đ', 'D').replace('đ', 'd'))
    return '-'.join(''.join(c.lower() if c.isalnum() else ' ' for c in text if not unicodedata.combining(c)).split())


def main():
    catalog = json.loads((ROOT/'catalog.json').read_text())
    records = []
    for source in catalog['sources']:
        if source['group'] not in GROUPS:
            continue
        folder, prefix = GROUPS[source['group']]
        (ROOT/folder).mkdir(parents=True, exist_ok=True)
        cols, rows = (source['review_grid'][k] for k in ('columns', 'rows'))
        with Image.open(ROOT/source['file']) as original:
            image = original.convert('RGBA')
        for entry in source['entries']:
            pos = entry['position']-1
            x, y = pos%cols, pos//cols
            rect = [round(x*image.width/cols), round(y*image.height/rows), round((x+1)*image.width/cols), round((y+1)*image.height/rows)]
            # The generated rows are uneven; measured gaps keep neighboring pendants out.
            if source['group']=='equipment' and pos in (10,11):
                rect[1:4:2] = [640,890]
            if source['group']=='equipment' and pos>=12:
                rect[1:4:2] = [895,1240]
            if source['group']=='supplies' and pos==24:
                rect = [710,711,925,928]
            if source['group']=='supplies' and pos==25:
                rect = [947,711,1160,928]
            crop = image.crop(tuple(rect))
            assert crop.getchannel('A').getbbox(), entry['display_name']
            art_id = f'{prefix}-{pos+1:03}'
            output = f"{folder}/{art_id}_{slug(entry['display_name'])}.png"
            crop.save(ROOT/output)
            with Image.open(ROOT/output) as check:
                assert check.tobytes() == crop.tobytes(), output
            record = dict(art_id=art_id, display_name=entry['display_name'], group=source['group'], file=output, source=source['file'], source_rect_xyxy=rect, sha256=hashlib.sha256((ROOT/output).read_bytes()).hexdigest(), runtime_id='item_q2_grip_wrap' if source['group']=='supplies' and pos==27 else None)
            if source['group']=='skill_icons' and pos<7:
                record['selected_nso_paint']=[0,1,46,64,17,61,67][pos]
            records.append(record)
    assert len(records)==70 and len({r['art_id'] for r in records})==70
    items=[r for r in records if r['group'] in ('equipment','jade_seal_tiers','supplies')]
    assert len(items)==47
    payload={'status':'Selected artwork, lossless cell crops; margins retained; not Unity-native size/PPU/slicing acceptance', 'id_policy':'art_id is an artwork key; runtime_id null means unassigned, not a new gameplay ID', 'entries':records}
    (ROOT/'icons.json').write_text(json.dumps(payload, ensure_ascii=False, indent=2)+'\n')
    import normalize_icons
    normalize_icons.main()
    font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',14)
    board=Image.new('RGB',(7*220,7*200),(30,33,38))
    draw=ImageDraw.Draw(board)
    lines=['# Danh mục icon đã cắt','', 'Mã dưới đây là **mã art**, không tự thay ItemDefinitionId/SkillId. PNG chuẩn256×256, hình giữ tỉ lệ trong vùng224px và căn giữa theo alpha; chưa import Unity. `icons.json` lưu source rect/hash; tên hiển thị không đốt vào PNG để dùng trong game.', '', '| Mã art | Tên | PNG |','| --- | --- | --- |']
    for i,r in enumerate(records):
        lines.append(f"| `{r['art_id']}` | {r['display_name']} | [Ảnh](../{r['file']}) |")
        if r not in items:continue
        n=items.index(r);x=n%7*220;y=n//7*200
        with Image.open(ROOT/r['file']) as im:
            thumb=im.convert('RGBA');thumb.thumbnail((154,145),Image.Resampling.NEAREST)
        board.paste(thumb,(x+(220-thumb.width)//2,y),thumb)
        draw.text((x+8,y+147),r['art_id'],font=font,fill='#e6c88c')
        name=r['display_name']
        while draw.textlength(name,font=font)>204:name=name[:-2]+'…'
        draw.text((x+8,y+170),name,font=font,fill='white')
    board.save(ROOT/'items/overview.png')
    lines += ['', '[9 icon áo/giày/thắt lưng](clothing/README.md) · [79 icon trong ô vuông](slot-preview.png).', '', 'Dựng lại bằng `python -B art/non-map/tools/export_icons.py`; luôn đọc master, không resize lặp output.']
    (ROOT/'items/README.md').write_text('\n'.join(lines)+'\n')
    print('PASS: 70 source cell extractions; 47 current items + 6 quest studies + 2 P1 travel + 15 skill/status/currency icons. Unique art IDs and read-back pixels verified.')


if __name__ == '__main__':
    main()
