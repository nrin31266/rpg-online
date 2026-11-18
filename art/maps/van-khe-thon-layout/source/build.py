"""Read-only source tiles -> reproducible Vân Khê layout review (not a Unity importer).

python3 -B art/maps/van-khe-thon-layout/source/build.py [--verify]
Only this layout directory can be written. All artwork inputs are read unchanged.
"""
import argparse
import hashlib
import io
import json
import math
from collections import Counter, deque
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

LAYOUT = Path(__file__).resolve().parents[1]
ROOT = LAYOUT.parents[2]
BG = '#aebbaa'
INK = '#eee8d3'
DARK = '#26372f'
GOLD = '#e7bd77'
TEAL = '#90d3bf'


def sha(data):
    return hashlib.sha256(data).hexdigest()


def font(size):
    return ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', size)


def label(draw, xy, text, size=24, fill=INK, bg=DARK):
    f = font(size)
    box = draw.textbbox(xy, text, font=f)
    if bg:
        draw.rectangle((box[0]-7, box[1]-5, box[2]+7, box[3]+5), fill=bg)
    draw.text(xy, text, font=f, fill=fill)


def read_actor():
    folder = ROOT/'art/characters/player/vo-phuc'
    meta = json.loads((folder/'atlas.json').read_text())
    p = meta['poses'][0]
    x, y, w, h = p['body_rect']
    with Image.open(folder/meta['body_atlas']) as src:
        actor = src.convert('RGBA').crop((x, y, x+w, y+h))
    with Image.open(ROOT/'art/characters/player/heads/h01-idle.png') as src:
        actor.alpha_composite(src.convert('RGBA'), tuple(p['heads']['h01']['xy']))
    if p['front_rect']:
        x, y, w, h = p['front_rect']
        with Image.open(folder/meta['front_atlas']) as src:
            actor.alpha_composite(src.convert('RGBA').crop((x, y, x+w, y+h)))
    return actor, meta['root']


def load():
    d = json.loads((LAYOUT/'layout.json').read_text())
    tiles = {}
    for key, info in d['tile_catalog'].items():
        path = ROOT/info['path']
        assert sha(path.read_bytes()) == info['sha256'], f'changed approved tile: {key}'
        with Image.open(path) as src:
            assert src.mode == 'RGBA' and list(src.size) == info['size_px']
            tiles[key] = src.copy()
    return d, tiles


def position(p, cell):
    return tuple(a*cell+b for a, b in zip(p['cell'], p['offset_px']))


def validate(d, tiles):
    c = d['dimensions']['cell_px']
    w, h = d['dimensions']['native_px']
    wc, hc = d['dimensions']['cells']
    assert [wc*c, hc*c] == [w, h]
    assert d['safe_zone'] and not d['mobs']
    assert len(tiles) == 21
    used, solid, board_cells, boards = Counter(), {}, set(), {}
    for layer in d['layer_order']:
        for p in d['layers'][layer]:
            used[p['tile']] += 1
            x, y = position(p, c)
            tw, th = tiles[p['tile']].size
            assert 0 <= x <= w-tw and 0 <= y <= h-th, (layer, p)
            if layer == 'solid_ground':
                key = tuple(p['cell'])
                assert key not in solid
                assert p['offset_px'] == [0, 0]
                solid[key] = p['tile']
            if layer in ('one_way_boards','solid_bridge'):
                key = tuple(p['cell'])
                assert key not in board_cells
                board_cells.add(key)
                boards[key] = p['tile']
    assert set(used) == set(tiles), 'every one of the 21 modules is exercised'
    assert len(d['terrain_height_cells']) == wc
    for x, top in enumerate(d['terrain_height_cells']):
        assert {(x, y) for y in range(top, hc)} == {p for p in solid if p[0] == x}
    # Render ground alpha alone: every cell is present, only exposed outer corner
    # pixels of the approved module may be transparent. No interior patch/paint.
    mask = Image.new('L', (w, h))
    for (x, y), tile in solid.items():
        mask.paste(tiles[tile].getchannel('A'), (x*c, y*c))
    allowed_corners = 0
    for (x, y), tile in solid.items():
        a = tiles[tile].getchannel('A')
        assert set(a.getdata()) <= {0, 255}
        for py in range(c):
            for px in range(c):
                if a.getpixel((px, py)) == 0:
                    assert px in (0, c-1) and py in (0, c-1)
                    gx, gy = x*c+px, y*c+py
                    neighbors = [(gx-1,gy),(gx+1,gy),(gx,gy-1),(gx,gy+1)]
                    assert any(nx < 0 or nx >= w or ny < 0 or ny >= h or
                               (nx//c, ny//c) not in solid for nx, ny in neighbors)
                    allowed_corners += 1
    # Adjoining cells must use middle material at internal faces, not wall caps.
    internal_seams = 0
    step_joins = 0
    for (x,y), tile in solid.items():
        if (x+1,y) in solid:
            left = tiles[tile]; right = tiles[solid[x+1,y]]
            # Turf end caps at an exposed step are intentionally different art;
            # all non-cap repeat joins are byte-identical at their edge.
            if tile.endswith(('middle','v2','v3')) and solid[x+1,y].endswith(('middle','v2','v3')):
                if tile.split('_')[1] == solid[x+1,y].split('_')[1]:
                    assert left.crop((71,0,72,72)).tobytes() == right.crop((0,0,1,72)).tobytes()
                    internal_seams += 1
                else:
                    # An orthogonal step has turf meeting the taller block's
                    # side; only the soil below the turf band must match.
                    assert left.crop((71,26,72,72)).tobytes() == right.crop((0,26,1,72)).tobytes()
                    step_joins += 1
    surfaces = {s['id']: s for s in d['surfaces']}
    wood_joins = 0
    for (x,y), tile in boards.items():
        if (x+1,y) in boards:
            assert tiles[tile].crop((71,0,72,72)).tobytes() == tiles[boards[x+1,y]].crop((0,0,1,72)).tobytes()
            wood_joins += 1
    assert d['collision_proposal']['one_way_surfaces'] == [s for s in d['surfaces'] if s['kind']=='one_way']
    assert d['collision_proposal']['solid_structures'] == [s for s in d['surfaces'] if s['kind']=='solid_structure']
    for pocket in d['collision_proposal']['non_route_pockets']:
        px,py,pw,ph=pocket['bounds_px']
        assert any(s['x_span_px'][0]<=px and s['x_span_px'][1]>=px+pw and s['y_px']==py
                   for s in d['collision_proposal']['solid_structures']), 'scenic pocket must be closed by a solid deck, not a DropThrough trap'
    for s in surfaces.values():
        a,b = s['x_span_px']; y = s['y_px']
        assert a % c == b % c == y % c == 0
        for x in range(a//c,b//c):
            assert ((x,y//c) in solid if s['kind']=='solid' else (x,y//c) in board_cells)
    graph = {k: set() for k in surfaces}
    walk_graph = {k: set() for k in surfaces}
    max_rise = max_gap = 0
    for e in d['route_edges']:
        a,b = surfaces[e['a']], surfaces[e['b']]
        rise = abs(a['y_px']-b['y_px'])
        gap = max(0, a['x_span_px'][0]-b['x_span_px'][1], b['x_span_px'][0]-a['x_span_px'][1])
        assert rise <= d['metrics']['jump_review_envelope']['max_rise_px'], e
        assert gap <= d['metrics']['jump_review_envelope']['max_horizontal_gap_px'], e
        max_rise, max_gap = max(max_rise,rise), max(max_gap,gap)
        if e['mode']=='walk':
            assert rise == 0 and gap == 0, ('walk edge has step/gap',e)
            walk_graph[e['a']].add(e['b'])
            walk_graph[e['b']].add(e['a'])
        else:
            assert e['mode'] in ('jump','drop'), ('unknown traversal mode',e)
        graph[e['a']].add(e['b'])
        assert e['bidirectional']
        graph[e['b']].add(e['a'])
    start = d['spawns'][0]['surface']; seen = {start}; queue = deque([start])
    while queue:
        for other in graph[queue.popleft()] - seen:
            seen.add(other); queue.append(other)
    assert seen == set(surfaces), 'unreachable design surface'
    actor, root = read_actor(); actor_box = actor.getbbox()
    aw, ah = actor_box[2]-actor_box[0], root[1]-actor_box[1]
    # Static standing footprint, using the actual visible native H01/P00 body.
    # One-way undersides are ignored physically; at NPC/spawn markers we also
    # demand visual headroom. This is not a jump/physics simulation.
    def actor_rect(x,y):
        return (x-root[0]+actor_box[0],y-ah,x-root[0]+actor_box[2],y)

    def intersects(a,b):
        return a[0]<b[2] and a[2]>b[0] and a[1]<b[3] and a[3]>b[1]

    def check_standing(p):
        x,y = p['feet_px']; s = surfaces[p['surface']]
        assert y == s['y_px'] and s['x_span_px'][0]+aw//2 <= x <= s['x_span_px'][1]-aw//2
        rect = actor_rect(x,y)
        assert mask.crop(rect).getbbox() is None, ('standing obstruction',p['id'])
        for floor in d['collision_proposal']['one_way_surfaces']+d['collision_proposal']['solid_structures']:
            a,b=floor['x_span_px']; fy=floor['y_px']
            assert not (rect[0] < b and rect[2] > a and rect[1] < fy+26 and fy < y), ('marker headroom',p['id'],floor['id'])
        for item in d['architecture_placeholders']:
            bx,by,bw,bh=item['rect_px']
            assert not intersects(rect,(bx,by,bx+bw,by+bh)), ('placeholder covers standing space',p['id'],item['id'])

    for p in d['npc_markers']+d['spawns']:
        check_standing(p)
    for i,feet in enumerate(d['review_views']['actor_feet_px']):
        surface=next(s['id'] for s in surfaces.values() if s['y_px']==feet[1] and s['x_span_px'][0]<=feet[0]<s['x_span_px'][1])
        check_standing({'id':f'actor_reference_{i}','feet_px':feet,'surface':surface})

    # A graph edge alone proves nothing about walking. Check the actual tile grid
    # for uninterrupted same-height support, then sweep the native body envelope
    # over every pixel of the corridor. This proves a proposed clear corridor,
    # NOT the behavior of a Unity collider or the runtime motor.
    path=d['main_walk_route']
    assert path['bidirectional'] and not path['required_jump'] and not path['required_drop_through']
    points=path['feet_polyline_px']
    assert points[0][0]==72 and points[-1][0]==w-72
    checked_px=0
    for (ax,ay),(bx,by) in zip(points,points[1:]):
        assert ay==by and ax<bx, 'main walk route has a step/non-horizontal segment'
        assert ay%c==0
        for x in range(ax,bx+1):
            assert (x//c,ay//c) in solid or (x//c,ay//c) in board_cells, ('walk support gap',x,ay)
        swept=(actor_rect(ax,ay)[0],ay-ah,actor_rect(bx,by)[2],ay)
        assert mask.crop(swept).getbbox() is None, 'solid blocks the main walking corridor'
        for floor in d['collision_proposal']['one_way_surfaces']+d['collision_proposal']['solid_structures']:
            a,b=floor['x_span_px'];fy=floor['y_px']
            assert not intersects(swept,(a,fy,b,fy+26)), 'low platform crosses walk clearance'
        checked_px+=bx-ax
    reachable={start}; queue=deque([start])
    while queue:
        for other in walk_graph[queue.popleft()]-reachable:
            reachable.add(other);queue.append(other)
    assert all(p['surface'] in reachable for p in d['npc_markers']), 'NPC requires non-walk traversal'
    assert all(e['node'] in reachable for e in d['exits']), 'exit requires non-walk traversal'
    assert all(p['feet_px'][1]==points[0][1] for p in d['npc_markers']+d['spawns'])
    for e in d['exits']:
        assert e['node'] in seen and e['target_anchor'] is None
        assert e['kind'] in ('EdgeExit','SpecialGate')
        ex,ey,ew,eh=e['trigger_rect_px'];s=surfaces[e['node']]
        assert ey < s['y_px'] <= ey+eh, 'exit trigger is not reachable from ground'
        assert mask.crop((ex,ey,ex+ew,min(ey+eh,s['y_px']))).getbbox() is None, 'exit blocked by earth'
    assert [(e['id'],e['kind']) for e in d['exits']]==[('west_exit','EdgeExit'),('east_exit','EdgeExit'),('arena_exit','SpecialGate')]
    # Return spawns are outside edge triggers, with 252px = 2.625u inset.
    assert d['spawns'][1]['feet_px'][0]-72 >= 240
    assert w-72-d['spawns'][2]['feet_px'][0] >= 240
    return {'module_count':len(used),'placements':sum(used.values()),
            'placements_by_layer':{k:len(v) for k,v in d['layers'].items()},
            'tile_frequency':dict(sorted(used.items())), 'solid_cells':len(solid),
            'one_way_cells':len(d['layers']['one_way_boards']),
            'solid_bridge_cells':len(d['layers']['solid_bridge']),
            'exact_horizontal_repeat_joins':internal_seams,
            'orthogonal_step_core_joins':step_joins,
            'exact_wood_joins':wood_joins,
            'exposed_corner_transparent_pixels':allowed_corners,
            'connected_surfaces':len(seen),'bidirectional_route_edges':len(d['route_edges']),
            'max_review_rise_px':max_rise,'max_review_gap_px':max_gap,
            'actor_visible_height_px':ah,'actor_visible_width_px':aw,
            'npc_markers':len(d['npc_markers']), 'exits':len(d['exits']),
            'main_walk_geometry':{'status':'PASS — tile-grid geometry only','supported_length_px':checked_px,'same_level_y_px':points[0][1],'required_jump':False,'required_drop_through':False,'walk_reachable_npcs':len(d['npc_markers'])},
            'unity_movement_acceptance':'PENDING — no Unity import, collider or motor test performed',
            'limits':'Static support/clearance checks only. This is not a movement PASS. Unity collider seams, motor round trip, camera feel and transitions are untested.'}


def placeholders(im, d, boxes=True):
    draw = ImageDraw.Draw(im)
    for p in d['architecture_placeholders']:
        x,y,w,h = p['rect_px']
        if boxes:
            draw.rectangle((x,y,x+w-1,y+h-1),fill='#657770',outline=GOLD,width=3)
            for k in range(12,w+h,24):
                # Hatch stays within the rectangle; this is diagram art, not a house.
                a=max(0,k-h); b=min(w-1,k)
                draw.line((x+a,y+k-a,x+b,y+k-b),fill='#7a8b7e',width=2)
        size=18 if w<160 else 22
        words=p['label'].split(' • ')
        yy=y+12
        for part in words:
            # Break long captions to fit without scaling or clipping.
            line=''
            for word in part.split():
                trial=(line+' '+word).strip()
                if draw.textlength(trial,font=font(size)) > w-16 and line:
                    label(draw,(x+8,yy),line,size); yy+=size+8;line=word
                else:line=trial
            label(draw,(x+8,yy),line,size); yy+=size+8
        label(draw,(x+8,y+h-32),f'{w}×{h}px',14)


def npc_markers(im,d):
    draw=ImageDraw.Draw(im)
    for p in d['npc_markers']:
        x,y=p['feet_px']
        draw.line((x,y-92,x,y-4),fill=GOLD,width=5)
        draw.ellipse((x-13,y-116,x+13,y-90),fill=DARK,outline=GOLD,width=3)
        draw.polygon([(x-17,y-3),(x,y-13),(x+17,y-3)],fill=GOLD)
        label(draw,(x-45,y-155),p['name'],22)
    for p in d['spawns']:
        x,y=p['feet_px']
        draw.rectangle((x-12,y-25,x+12,y-1),outline=TEAL,width=3)


def compose(d,tiles):
    im=Image.new('RGBA',tuple(d['dimensions']['native_px']),BG)
    # Architecture placeholders are explicitly non-colliding back-layer boxes.
    placeholders(im,d)
    for layer in d['layer_order']:
        for p in d['layers'][layer]:
            im.alpha_composite(tiles[p['tile']],position(p,d['dimensions']['cell_px']))
    # Review captions above structural layers stay legible; no terrain patches.
    placeholders(im,d,boxes=False)
    npc_markers(im,d)
    draw=ImageDraw.Draw(im)
    for e in d['exits']:
        x,y,w,h=e['trigger_rect_px']
        draw.rectangle((x,y,x+w-1,y+h-1),outline=TEAL,width=4)
    revision=d.get('revision',1)
    label(draw,(32,26),f'VÂN KHÊ THÔN • LAYOUT {revision:02d} / CHƯA DUYỆT • 84×24 ô / 6048×1728 px • NATIVE 1:1',32)
    label(draw,(32,80),'21 module Forest Kit 01 • Vùng an toàn / 0 quái • Công trình gạch chéo = PLACEHOLDER',25)
    summary=('Tây → Thanh Trúc Viện | Đông → Sương Hoa Nguyên | Mộc An: cửa ra đường chính | Hạo Vũ: sân Nam cùng cao độ'
             if revision>=2 else 'Bố cục cũ: Mộc An tầng trên / sân Hạo Vũ bên dưới cầu trung tâm')
    label(draw,(32,132),summary,24)
    label(draw,(32,1640),'Bố cục chờ duyệt • Chưa Unity / collider / NPC runtime • Nền phẳng là màu review, chưa có background/parallax',26)
    return im


def actor_at(im,actor,root,feet):
    im.alpha_composite(actor,(feet[0]-root[0],feet[1]-root[1]))


def arrow(draw,points,color,width=4):
    draw.line(points,fill=color,width=width)
    x,y=points[-1];px,py=points[-2];a=math.atan2(y-py,x-px)
    draw.polygon([(x,y),(x-13*math.cos(a-.5),y-13*math.sin(a-.5)),
                  (x-13*math.cos(a+.5),y-13*math.sin(a+.5))],fill=color)


def annotated(native,d):
    im=native.copy();draw=ImageDraw.Draw(im)
    for i,z in enumerate(d['zones']):
        x,y,w,h=z['bounds_px'];draw.rectangle((x,y,x+w-1,y+h-1),outline=GOLD,width=4)
        # Zone titles live in open sky, connected to their actual courtyard.
        hy=198
        label(draw,(x+8,hy),f'{i+1}. {z["name"]}',25)
        draw.line((x+24,hy+42,x+24,y),fill=GOLD,width=2)
        a,b,length=z['yard_px'];draw.line((a,b-5,a+length,b-5),fill=TEAL,width=5)
    for p in d['exits']:
        x,y,w,h=p['trigger_rect_px']
        label(draw,(max(12,min(x,6048-550)),y-60),p['name'],25,TEAL)
    label(draw,(2240,1430),'Tuyến chính: đất → cầu 4 ô → đất • cùng cao độ • không nhảy / không DropThrough',25)
    label(draw,(1480,706),'Kho/nghỉ: mặt tiền Bắc, vào trực tiếp từ đường chính',22)
    label(draw,(3540,1390),'Thềm thấp chỉ cảnh quan; Hạo Vũ đứng trên tuyến chính',22)
    y=d['main_walk_route']['feet_polyline_px'][0][1]
    draw.line((72,y-12,5976,y-12),fill=TEAL,width=3)
    return im


def route_diagram(d):
    im=Image.new('RGBA',(1840,880),DARK);dr=ImageDraw.Draw(im)
    label(dr,(28,18),'VÂN KHÊ THÔN — SƠ ĐỒ TUYẾN / CỬA CHUYỂN VÙNG',28)
    label(dr,(28,62),'PROPOSAL • side-view • tọa độ nguồn theo layout.json • không phải minimap runtime',20)
    sx=1760/6048;sy=540/1728
    def pt(x,y):return (40+int(x*sx),118+int(y*sy))
    surfaces={s['id']:s for s in d['surfaces']}
    for s in surfaces.values():
        a,b=s['x_span_px'];y=s['y_px']
        dr.line([pt(a,y),pt(b,y)],fill=GOLD if s['kind']!='solid' else '#78926b',width=7)
    for e in d['route_edges']:
        a,b=surfaces[e['a']],surfaces[e['b']]
        # Connect nearest endpoints, showing hops/step links, never a slope.
        lo=max(a['x_span_px'][0],b['x_span_px'][0])
        hi=min(a['x_span_px'][1],b['x_span_px'][1])
        if lo<=hi:ax=bx=(lo+hi)/2
        elif a['x_span_px'][1]<b['x_span_px'][0]:ax=a['x_span_px'][1];bx=b['x_span_px'][0]
        else:ax=a['x_span_px'][0];bx=b['x_span_px'][1]
        dr.line([pt(ax,a['y_px']),pt(bx,b['y_px'])],fill='#8caaa3',width=2)
    shifts={'lam_ba':(-50,-80),'yen_thao':(-20,-80),'bach_luyen':(-80,-80),'moc_an':(-50,24),'hao_vu':(-40,24)}
    for n in d['npc_markers']:
        x,y=pt(*n['feet_px']);dx,dy=shifts[n['id']]
        dr.ellipse((x-7,y-7,x+7,y+7),fill=TEAL)
        label(dr,(x+dx,y+dy),n['name'],23,TEAL)
    for e in d['exits']:
        x,y,w,h=e['trigger_rect_px'];p=pt(x+w/2,y+h)
        dx=-34 if e['id']=='west_exit' else 34 if e['id']=='east_exit' else 0
        dy=0 if dx else 28
        arrow(dr,[p,(p[0]+dx,p[1]+dy)],TEAL,4)
    label(dr,(28,665),'← TÂY: Thanh Trúc Viện (EdgeExit)                         ĐÔNG: Sương Hoa Nguyên (EdgeExit) →',23,TEAL)
    label(dr,(28,707),'NAM: SpecialGate → Luận Võ Đài; chỉ chuyển sau khi thách đấu được chấp nhận.',22,TEAL)
    label(dr,(28,750),'Q1: Lâm Bá → Yên Thảo → Bách Luyện → Mộc An → nhận diện lối ra/về → Lâm Bá.',22)
    label(dr,(28,182),'Tuyến đi bộ hai chiều: 5 NPC và 3 cửa cùng cao độ Y=1152. Không dùng cạnh nhảy để chứng minh đi bộ.',21,TEAL)
    label(dr,(28,230),'Mộc An: bỏ dàn leo cao. Hạo Vũ: sân Nam cùng mặt đi, cạnh khe/thềm thấp chỉ để tạo cảnh quan.',20)
    label(dr,(28,792),'Xanh = đất solid | Vàng = cầu gỗ SOLID 4 ô, không DropThrough xuống khe | Unity movement: PENDING.',20)
    label(dr,(28,834),'Q2 đi cửa Tây. Cổng đích / SafeAnchor các map khác còn OPEN. Không có quái trong thôn.',20)
    return im


def outputs(d,tiles):
    native=compose(d,tiles);ann=annotated(native,d)
    actor,root=read_actor();with_actor=native.copy()
    for feet in d['review_views']['actor_feet_px']:
        actor_at(with_actor,actor,root,feet)
    actor_review=with_actor.crop(tuple(d['review_views']['camera_crop_px']))
    dr=ImageDraw.Draw(actor_review)
    label(dr,(22,16),'CAMERA REFERENCE 1920×1080 • H01/P00 native 1:1 • bản đối tỷ lệ',24)
    label(dr,(22,57),'96 px/u / ortho 5.625 ở 16:9 là probe tham khảo, chưa khóa camera map.',22)
    result={'review/van-khe-thon-native.png':native,
            'review/van-khe-thon-labeled.png':ann,
            'review/van-khe-thon-character-scale.png':actor_review,
            'review/van-khe-thon-routes.png':route_diagram(d)}
    crops=d['review_views']['closeup_origins_px']
    cw,ch=d['review_views']['closeup_size_px']
    names={z['id']:z['name'] for z in d['zones']}
    for key,(x,y) in crops.items():
        image=with_actor.crop((x,y,x+cw,y+ch));dr=ImageDraw.Draw(image)
        label(dr,(20,16),names[key]+' • NATIVE 1:1',25)
        label(dr,(20,58),'Công trình / NPC: placeholder. H01/P00: hình đối tỷ lệ, không phải NPC.',19)
        result[f'review/van-khe-thon-{key}.png']=image
    previous=json.loads((LAYOUT/'source/before-layout.json').read_text())
    old=compose(previous,tiles)
    comparison=Image.new('RGBA',(2016,1384),DARK);dr=ImageDraw.Draw(comparison)
    label(dr,(24,12),'VÂN KHÊ THÔN — SO SÁNH BỐ CỤC CŨ / MỚI • CHƯA DUYỆT',27)
    label(dr,(24,58),'CŨ: 64 ô sàn gỗ; kho cao và sân giữa trên dàn cầu. Cả hai cảnh được dựng từ JSON + tile gốc.',20)
    comparison.alpha_composite(old.resize((2016,576),Image.Resampling.NEAREST),(0,96))
    label(dr,(24,690),'MỚI: sân đất / kho sát đường / 4 ô cầu qua khe / Hạo Vũ cùng cao độ • không thêm cơ chế đi lại.',20)
    comparison.alpha_composite(native.resize((2016,576),Image.Resampling.NEAREST),(0,730))
    label(dr,(24,1320),'Ảnh so sánh thu 1/3 bằng nearest-neighbor; các PNG native/cận cảnh vẫn 1:1. Unity movement: PENDING.',20)
    result['review/van-khe-thon-before-after.png']=comparison
    return result


def run(verify=False):
    d,tiles=load();checks=validate(d,tiles);rendered=outputs(d,tiles)
    hashes={};sizes={}
    for rel,im in rendered.items():
        data=io.BytesIO();im.convert('RGB').save(data,format='PNG');data=data.getvalue()
        path=LAYOUT/rel
        if verify:
            assert path.read_bytes()==data, f'rebuild differs: {rel}'
        else:path.write_bytes(data)
        with Image.open(io.BytesIO(data)) as img:img.load();assert img.size==im.size
        hashes[rel]=sha(data);sizes[rel]=list(im.size)
    record={'status':'layout-review PROPOSAL; no Unity integration',
            'layout_sha256':sha((LAYOUT/'layout.json').read_bytes()),'checks':checks,
            'comparison_before_layout_sha256':sha((LAYOUT/'source/before-layout.json').read_bytes()),
            'outputs':{k:{'sha256':v,'size_px':sizes[k]} for k,v in hashes.items()},
            'inputs':{v['path']:v['sha256'] for v in d['tile_catalog'].values()}}
    # Include original character atlas inputs, not an exported duplicate character.
    for rel in ['art/characters/player/vo-phuc/atlas.json','art/characters/player/vo-phuc/body-atlas.png','art/characters/player/heads/h01-idle.png']:
        record['inputs'][rel]=sha((ROOT/rel).read_bytes())
    text=json.dumps(record,ensure_ascii=False,indent=2)+'\n';path=LAYOUT/'source/review-metadata.json'
    if verify:assert path.read_text()==text, 'review metadata differs'
    else:path.write_text(text)
    print(('PASS' if verify else 'BUILT')+f": {len(rendered)} PNG, {checks['placements']} placements / {checks['module_count']} modules; {checks['connected_surfaces']} connected surfaces. STATIC REVIEW ONLY.")


if __name__=='__main__':
    ap=argparse.ArgumentParser();ap.add_argument('--verify',action='store_true')
    run(ap.parse_args().verify)
