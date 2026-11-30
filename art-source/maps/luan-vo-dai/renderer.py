"""Approved Map08 raster composition; no historical image or game simulation.

Scene/layout and retained review labels are frozen. approval.json owns approval.
"""
import hashlib,importlib.util,io,json
from pathlib import Path
from PIL import Image,ImageDraw,ImageOps
ROOT=Path(__file__).resolve().parents[3];PACKAGE=ROOT/'art/maps/luan-vo-dai'
spec=importlib.util.spec_from_file_location('arena_shared_raster',ROOT/'art-source/maps/van-khe-thon/renderer.py')
shared=importlib.util.module_from_spec(spec);spec.loader.exec_module(shared)
W,H=2880,1440

def sha(raw):return hashlib.sha256(raw).hexdigest()
def png(im):
    buf=io.BytesIO();im.save(buf,format='PNG');return buf.getvalue()
def read(p):return json.loads(p.read_text())
def text(im,xy,s,size=24,color='#f4ecd7'):shared.label(ImageDraw.Draw(im),xy,s,size,color)
def load():
    d=read(PACKAGE/'layout.json');s=read(PACKAGE/'scene.json');assets={}
    for n,q in s['asset_catalog'].items():
        raw=(ROOT/q['path']).read_bytes();assert sha(raw)==q['sha256'],n
        assets[n]=Image.open(io.BytesIO(raw)).convert('RGBA')
    for p,h in s['actor']['inputs'].items():assert sha((ROOT/p).read_bytes())==h,p
    actor,anchor=shared.read_actor();return dict(layout=d,scene=s,assets=assets,actor=actor,anchor=anchor)
def layer(data,name):
    im=Image.new('RGBA',(W,H))
    for p in data['scene']['placements']:
        if p['layer']!=name:continue
        src=data['assets'][p['asset']]
        if p.get('mirror'):src=ImageOps.mirror(src)
        im.alpha_composite(src,tuple(p['xy_px']))
    return im
def actor_at(im,data,feet,facing='right'):
    src=data['actor'] if facing=='right' else ImageOps.mirror(data['actor'])
    shared.actor_at(im,src,data['anchor'],feet)
def render(data,actors=(),terrain=False):
    im=Image.new('RGBA',(W,H),'#d1d6c7' if terrain else '#c1cbbb')
    groups=['terrain','boundary'] if terrain else data['scene']['layer_order']
    for name in groups:im.alpha_composite(layer(data,name))
    for feet,facing in actors:actor_at(im,data,feet,facing)
    return im

def crop(im,box):
    x,y,w,h=box;return im.crop((x,y,x+w,y+h))
def pair(positions):return [(list(p),'right' if i==0 else 'left') for i,p in enumerate(positions)]
def closeups(data,clean):
    return {'closeup-foundation.png':crop(clean,[432,864,1920,576]),
            'closeup-architecture.png':crop(clean,[720,144,1440,1080]),
            'closeup-balustrade.png':crop(clean,[144,576,960,576])}

def overview(data,clean):
    im=clean.copy();dr=ImageDraw.Draw(im)
    for z in data['layout']['zones']:
        x,y,w,h=z['bounds_px'];dr.rectangle((x,y,x+w-1,y+h-1),outline='#b3b178',width=3);text(im,(x+15,y+18),z['name'],27)
    for s in data['layout']['match_spawns']:
        x,y=s['feet_px'];dr.line((x,y-192,x,y),fill='#f4df89',width=4);text(im,(x-120,y-235),s['id']+' / '+s['facing'],24)
    text(im,(180,1200),'Forest · REVIEW_PENDING · 30×15u · PPU96 · không phải runtime',28)
    return im

def geometry_qa(data):
    im=render(data,terrain=True);dr=ImageDraw.Draw(im,'RGBA')
    for q in data['layout']['solid_regions']:
        x,y,w,h=q['rect_px'];dr.rectangle((x,y,x+w-1,y+h-1),fill=(211,91,75,85),outline='#b14b3d',width=4);text(im,(max(150,x+12),max(30,y+20)),q['id'],22)
    dr.line((144,1008,2736,1008),fill='#27a29a',width=7)
    dr.line((180,996,2700,996),fill='#e8c855',width=3)
    for s in data['layout']['match_spawns']:
        x,y=s['feet_px'];dr.rectangle((x-30,y-139,x+29,y-1),outline='#4c7fa3',width=3);actor_at(im,data,[x,y],s['facing'])
    for i,line in enumerate(['SOLID: nền + hai biên; SURFACE: một mặt Y1008',
                              'WALK: Tây ↔ Đông cùng cao độ · không bước, one-way hoặc overlap',
                              'A/B là MatchId spawn · không recovery SafeAnchor / NPC / quái',
                              'Gate/rào/mái/giá vũ khí: visual-only; không suy collider từ alpha',
                              'Body proxy ±30×139px chỉ để kiểm tĩnh; Unity collision còn PENDING']):text(im,(180,120+i*45),line,26)
    return im

def spawn_qa(data):
    im=render(data,pair([[1008,1008],[1872,1008]]));dr=ImageDraw.Draw(im)
    y=762
    for x0,x1,label in [(144,1008,'9u'),(1008,1872,'9u spawn gap'),(1872,2736,'9u')]:
        dr.line((x0,y,x1,y),fill='#e2bd6b',width=3)
        for x in [x0,x1]:dr.line((x,y-12,x,y+12),fill='#e2bd6b',width=3)
        text(im,((x0+x1)//2-50,y-45),label,24)
    for i,s in enumerate(['PROPOSAL: A (1008,1008) → / B (1872,1008) ←',
                          '1v1 accepted wager → HELD → countdown → ACTIVE; không khu chờ trong map',
                          'Không mặc định Lv12 là điều kiện vào; Q9 chỉ là nhiệm vụ tùy chọn',
                          'Kết quả/abort → Vân Khê; không EdgeExit hoặc Interact để bỏ trận',
                          'Countdown là khóa trạng thái toàn trận, không phải safe zone theo không gian']):text(im,(180,1140+i*44),s,24)
    return im

def approach_qa(data):
    im=render(data,pair([[1008,1008],[1872,1008]]));dr=ImageDraw.Draw(im)
    for j,(distance,col,name) in enumerate([(163,'#c88872','Kiếm S1/S2: 1.7u'),(528,'#d8ba69','Kiếm cuối: 5.5u'),(624,'#6ca5af','Cung: 6.5u')]):
        y=660+j*72;dr.line((1008,y,1008+distance,y),fill=col,width=6);text(im,(1008,y-42),name,25)
    text(im,(180,1170),'9u spawn: cần khép 7.3u để Kiếm / 2.5u để Cung vào tầm chính.',27)
    text(im,(180,1220),'4.5u/s chỉ là probe tại debug1: một bên ~1.62s / hai bên ~0.81s đến 1.7u.',26)
    text(im,(180,1270),'Ước lượng bỏ gia tốc và jump; không chứng minh balance, LoS, truy đuổi hoặc feel.',26)
    return im

def layer_qa(data):
    im=Image.new('RGBA',(2880,2280),'#202d33')
    specs=[('far','Núi xa / opacity nền'),('mid','Rừng xa / visual'),('precinct','Mái xa + tường vườn / visual'),('foliage','Tán cây + trúc / visual'),('architecture','Khung luận võ thoáng / visual'),('enclosure','Lan can + đạo cụ / visual'),('terrain','Mặt đấu + nền móng'),('boundary','Hai trụ biên solid')]
    for i,(name,label) in enumerate(specs):
        src=layer(data,name);src=src.resize((960,480),Image.Resampling.NEAREST);x=i%3*960;y=i//3*600+60;im.alpha_composite(src,(x,y));text(im,(x+18,y-40),label,24)
    text(im,(36,1920),'Actor composite sau scenery; root H01=(96,164), native, không sửa source.',30)
    text(im,(36,1980),'Anchor top-left; post/flag/rail feet Y1008. Lan can thấp và khung mở chỉ là visual.',28)
    text(im,(36,2040),'Seam: field mỗi576px; far/mid/precinct/foliage mỗi960px; world-space, không reset.',28)
    text(im,(36,2100),'Layout/collision/spawn nguyên byte. Review01 PNG chỉ dùng so sánh, không dựng artwork.',28)
    return im

def module_sheet(data,names,title,width=1920):
    # Native selected regions of large modules; never squeeze pixel art in sheets.
    cards=[]
    for n in names:
        src=data['assets'][n];q=data['scene']['asset_catalog'][n]
        bounds=src.getchannel('A').getbbox();x,y=(bounds[0],bounds[1]) if bounds else (0,0)
        view=src.crop((x,y,min(x+900,src.width),min(y+540,src.height)))
        card=Image.new('RGBA',(960,660),'#26383c');card.alpha_composite(view,(24,72));text(card,(24,12),n+' / '+str(src.width)+'×'+str(src.height),23)
        text(card,(24,570),f'Native crop origin ({x},{y}); full PNG in sprites/catalog',18)
        text(card,(24,615),q['layer']+' · '+q['join_rule'],19)
        cards.append(card)
    im=Image.new('RGBA',(width,84+660*((len(cards)+1)//2)),'#202d33');text(im,(24,20),title+' · vùng module native, không scale',30)
    for i,c in enumerate(cards):im.alpha_composite(c,(i%2*960,84+i//2*660))
    return im

def outputs(data):
    clean=render(data);spawn=render(data,pair([[1008,1008],[1872,1008]]));near=render(data,pair([[1368,1008],[1512,1008]]));far=render(data,pair([[180,1008],[2700,1008]]))
    out={'panorama.png':clean,'terrain-only.png':render(data,terrain=True),'overview.png':overview(data,clean),
         'gameplay-west.png':crop(spawn,[0,216,1920,1080]),'gameplay-center.png':crop(spawn,[480,216,1920,1080]),'gameplay-east.png':crop(spawn,[960,216,1920,1080]),
         'duel-near-native.png':crop(near,[480,216,1920,1080]),'duel-far-west-native.png':crop(far,[0,216,1920,1080]),'duel-far-east-native.png':crop(far,[960,216,1920,1080]),
         'qa-surface-collision-route.png':geometry_qa(data),'qa-spawn-lifecycle.png':spawn_qa(data),'qa-approach.png':approach_qa(data),'qa-seam-anchor-layers.png':layer_qa(data)}
    out.update(closeups(data,clean))
    groups=[('terrain','Nền đá / biên sân',[n for n in data['assets'] if n.startswith(('court_','footing_','boundary_'))]),
            ('architecture','Cổng luận võ / rào / đạo cụ',[n for n in data['assets'] if not n.startswith(('court_','footing_','boundary_','bg_'))]),
            ('background','Núi / rừng Forest mới',[n for n in data['assets'] if n.startswith('bg_')])]
    for name,title,names in groups:out['modules-'+name+'.png']=module_sheet(data,names,title)
    return {name:png(im) for name,im in out.items()}
