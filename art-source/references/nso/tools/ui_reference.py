"""Build the eight NSO UI study boards from tracked assets, without a client or UnityPy."""
import argparse
from functools import cache
import hashlib
import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

UI = Path(__file__).resolve().parents[1] / 'ui'
S = 3
BG = '#151c27'
PALETTE = {'panel': 6562304, 'selected': 9581056, 'inner': 3937280, 'gold': 15224576}
FONT_PATH = '/usr/share/fonts/dejavu-sans-fonts/DejaVuSans.ttf'
GROUPS = [
    ('01-hud', 'HUD trong trận', 'Thanh HP/MP/EXP, mục tiêu, năm ô chiêu, hồi chiêu, trạng thái và thông báo.'),
    ('02-inventory-equipment', 'Hành trang và trang bị', 'Lưới sáu cột, số lượng, ô đang chọn; trang bị bố trí quanh hình nhân vật.'),
    ('03-npc-quests', 'NPC và nhiệm vụ', 'Lời thoại gắn nhân vật; lựa chọn dạng thẻ; chính tuyến liệt kê tiến độ từng bước.'),
    ('04-shop-storage', 'Cửa hàng và rương đồ', 'Cùng bộ lưới, đổi tab sang hành trang để bán hoặc chuyển đồ.'),
    ('05-skills-attributes', 'Kỹ năng và tiềm năng', 'Dải icon phía trên, mô tả phía dưới; tiềm năng có danh sách và điểm còn lại.'),
    ('06-enhancement', 'Nâng cấp trang bị', 'Món hiện tại → dự kiến, đá bên dưới; chi phí và xác suất trước khi xác nhận.'),
    ('07-map-destinations', 'Bản đồ và chọn nơi đến', 'Ảnh thế giới có điểm chọn; bản đồ khu dùng hình địa hình và ký hiệu đối tượng.'),
    ('08-login-characters', 'Đăng nhập và chọn nhân vật', 'Hai ô nhập dùng chung mảnh tf; chọn nhân vật có ba vị trí và preview ghép part.'),
]


def sha(b):
    return hashlib.sha256(b).hexdigest()


@cache
def manifest():
    return json.loads((UI / 'manifest.json').read_text())


@cache
def asset(key):
    row = manifest()['assets'][key]
    p = (UI / row['file']).resolve()
    assert p.is_relative_to(UI.parent.resolve()), row['file']
    assert sha(p.read_bytes()) == row['sha256'], key
    im = Image.open(p).convert('RGBA')
    assert list(im.size) == row['size'], key
    return im


def rgb(n):
    return f'#{n:06x}' if isinstance(n, int) else n


class Study:
    """Native x3 specimen; coordinates and bitmap glyph metrics stay in Java logical pixels."""
    def __init__(self, width=240, height=240):
        self.im = Image.new('RGBA', (width*S, height*S), '#16100d')
        self.width, self.height = width, height

    def rect(self, x, y, w, h, fill=None, outline=None):
        assert w > 0 and h > 0
        ImageDraw.Draw(self.im).rectangle((x*S, y*S, (x+w)*S-1, (y+h)*S-1),
                                           fill=rgb(fill) if fill is not None else None,
                                           outline=rgb(outline) if outline is not None else None, width=S)

    def paste(self, im, x, y):
        self.im.alpha_composite(im, (round(x*S), round(y*S)))

    def java(self, name, x, y):
        im = asset('java/'+name)
        self.paste(im.resize((im.width*S, im.height*S), Image.Resampling.NEAREST), x, y)

    def text(self, text, x, y, color='white', bold=False, anchor='left', title=False):
        family = 'tahoma_8b' if title else ('tahoma_7b' if bold else 'tahoma_7')
        # The title and bold source atlases have only white in this small selected kit.
        atlas = family if title or color=='black' else family+'_'+('white' if bold else color)
        font = manifest()['fonts'][family]
        chars, rects, spacing = font['characters'], font['rects'], font['spacing']
        indexes = [chars.index(c) if c in chars else 0 for c in text]
        width = sum(rects[i][2]+spacing for i in indexes)
        if anchor == 'center': x -= width//2
        if anchor == 'right': x -= width
        for i in indexes:
            gx, gy, w, h = rects[i]
            glyph = asset('java/font-'+atlas).crop((gx, gy, gx+w, gy+h))
            self.paste(glyph.resize((w*S,h*S),Image.Resampling.NEAREST), x, y)
            x += w+spacing
        return width

    def lines(self, lines, x, y, color='white', gap=12):
        for i, line in enumerate(lines): self.text(line, x, y+i*gap, color)

    def frame(self, x=32, y=10, w=176, h=198, title='', tabs=False):
        self.rect(x,y,w,h,PALETTE['panel'])
        for k,c in [(-2,0),(-1,0xd4d4d4),(0,5720393)]:
            self.rect(x+k,y+k,w-2*k,h-2*k,outline=c)
        c=asset('java/hd-bd0').resize((24*S,13*S),Image.Resampling.NEAREST)
        self.paste(c,x-4,y-3);self.paste(c.transpose(Image.Transpose.FLIP_LEFT_RIGHT),x+w-20,y-3)
        self.paste(c.transpose(Image.Transpose.FLIP_TOP_BOTTOM),x-4,y+h-10)
        self.paste(c.transpose(Image.Transpose.ROTATE_180),x+w-20,y+h-10)
        dec=asset('java/hd-bd1').resize((56*S,8*S),Image.Resampling.NEAREST)
        self.paste(dec,x+w/2-28,y-4)
        if title:
            tw=self.text(title,x+w/2,y+9,title=True,anchor='center')
            self.rect(x+w/2-tw/2-12,y+4,tw+24,24,outline=PALETTE['gold'])
            if tabs:
                self.text('<',x+w/2-tw/2-22,y+10,'yellow')
                self.text('>',x+w/2+tw/2+16,y+10,'yellow')

    def cell(self, x,y,icon=None,count=None,selected=False,size=28):
        self.rect(x,y,size,size,6425,0xbb6611)
        if icon is not None:
            im=asset('icon/'+str(icon))
            # PC/server icon stays native x3; no fit-to-cell distortion.
            self.paste(im,x+(size-im.width/S)/2,y+(size-im.height/S)/2)
        if selected:
            self.rect(x,y,size,size,outline=0xffffff)
            self.java('u-select',x-5,y-5)
        if count is not None and count>1: self.text(str(count),x+size-2,y+size-11,'yellow',anchor='right')

    def grid(self, x=35,y=44,rows=5,icons=(),selected=0):
        for i in range(rows*6):
            icon,count=icons[i] if i<len(icons) else (None,None)
            self.cell(x+(i%6)*28,y+(i//6)*28,icon,count,i==selected)

    def button(self,text,x,y,active=False):
        self.java('hd-btnlf' if active else 'hd-btnl',x,y)
        self.text(text,x+35,y+6,bold=True,anchor='center')

    def body(self,x,y):
        im=asset('character');box=im.getbbox();im=im.crop(box)
        self.paste(im,x-im.width/S/2,y-im.height/S)

    def field(self,x,y,width,text,focused=False):
        src=asset('java/hd-tf');sy=81 if focused else 0
        parts=[src.crop((0,sy+i*27,29,sy+(i+1)*27)) for i in range(3)]
        strip=Image.new('RGBA',(width,27))
        strip.alpha_composite(parts[0],(0,0))
        for dx in range(29,width-29,29): strip.alpha_composite(parts[1],(dx,0))
        strip.alpha_composite(parts[2],(width-29,0))
        self.paste(strip.resize((width*S,27*S),Image.Resampling.NEAREST),x,y)
        self.text(text,x+5,y+7)


def hud():
    a=Study(480,230)
    # Existing full terrain is a contextual backdrop, not the original client's parallax viewport.
    terrain=asset('map');crop=terrain.crop((0,max(0,terrain.height-690),1440,terrain.height))
    a.im.alpha_composite(crop,(0,0))
    a.rect(0,0,480,46,0x251a10)
    a.java('hd-topbar',0,0)
    a.rect(48,12,75,7,0xce1717);a.rect(48,26,53,5,0x005cb7)
    a.text('20',21,12,bold=True,anchor='center');a.text('46.20%',23,27,'yellow',anchor='center')
    a.text('860',78,12);a.text('240',78,26)
    a.text('Làng Tone',238,5,bold=True,anchor='center')
    a.text('Bù nhìn [1]',238,19,'yellow',anchor='center')
    a.rect(192,33,92,5,0x321010,0xffcc88);a.rect(193,34,67,3,0xbd2920)
    a.java('hd-menu',448,4);a.java('hd-chat',418,4)
    a.body(208,218)
    a.text('Nhiệm vụ: gặp Tajima',6,57,'yellow')
    a.text('Đã nhận Đá cấp 1',6,72)
    for i,icon in enumerate([318,319,601,320,321]):
        x=165+i*30;a.java('hd-skill',x,199)
        im=asset('icon/'+str(icon));a.paste(im,x+(26-im.width/S)/2,199+(26-im.height/S)/2)
        if i==1: a.rect(x+4,203+6,18,12,0x333333)
        if i==3: a.rect(x,199,26,26,outline=0xff0000)
    a.java('hd-hpp',5,199);a.java('hd-mpp',33,199)
    a.paste(asset('icon/953'),6,92);a.text('0:24',5,115,'yellow')
    return [a.im]


def inventory():
    a,b=Study(),Study();a.frame(title='Hành trang',tabs=True)
    a.grid(icons=[(959,15),(958,8),(953,5),(188,3),(155,None),(187,None),(198,None),(494,None)],selected=4)
    a.text('12.500 xu',38,190,'yellow');a.button('Chọn',34,209);a.button('Đóng',136,209)
    # Tooltip is a separate specimen to make selected-item text readable without occluding the grid.
    a.frame(12,145,144,52,'');a.lines(['Bạch Hạc Kiếm','Vũ khí / cấp 10','Chọn: dùng hoặc bán'],20,151,'yellow')
    b.frame(title='Trang bị',tabs=True)
    b.rect(65,44,110,125,outline=13606712);b.body(120,139)
    for i in range(5):
        b.cell(36,45+i*25,187 if i==3 else None,size=24)
        b.cell(180,45+i*25,155 if i==0 else None,size=24)
        if i!=3:
            labels=[['nón'],['áo'],['găng','tay'],['quần'],['giày']][i]
            for j,label in enumerate(labels): b.text(label,48,47+i*25+j*9,anchor='center')
        if i!=0:
            labels=[['vũ','khí'],['vòng','cổ'],['nhẫn'],['bội'],['bùa']][i]
            for j,label in enumerate(labels): b.text(label,192,47+i*25+j*9,anchor='center')
    for i in range(6): b.cell(35+i*28,173,None,size=26)
    b.button('Chọn',34,209);b.button('Đóng',136,209)
    return [a.im,b.im]


def quests():
    a,b=Study(),Study();a.body(120,115)
    # CO.a paints a rounded speech bubble attached to the actor, with a 12 px text rhythm.
    ImageDraw.Draw(a.im).rounded_rectangle((36*S,30*S,205*S,76*S),radius=7*S,fill='white',outline='black',width=S)
    a.paste(asset('icon/941'),117,76)
    a.text('Hãy đến gặp Tajima.',48,43,'black');a.text('Ta sẽ chỉ đường cho ngươi.',48,56,'black')
    a.text('NPC (rig mẫu)',120,119,'yellow',anchor='center')
    for i,t in enumerate(['Nói chuyện','Nhiệm vụ','Cửa hàng']):
        a.java('hd-btnlBig1' if i==1 else 'hd-btnlBig0',29+i*64,151)
        a.text(t,57+i*64,173,'yellow',anchor='center')
    a.button('Đóng',85,209)
    b.frame(title='Chính tuyến',tabs=True)
    b.lines(['Nhiệm vụ chào làng','- Nói chuyện với Kiriko 1/1','- Nói chuyện với Tabemono 1/1'],42,45,'green')
    b.text('- Gặp Tajima báo cáo',42,91,'yellow');b.lines(['Hãy trở về làng để báo cáo.','Nội dung được xuống dòng','và cuộn trong cửa sổ này.'],42,118)
    b.button('Chọn',34,209);b.button('Đóng',136,209)
    return [a.im,b.im]


def shops():
    a,b=Study(),Study();a.frame(title='Dược phẩm',tabs=True)
    a.grid(icons=[(959,None),(958,None),(953,None)],selected=0)
    a.frame(61,105,145,79,'');a.lines(['Bình HP cực tiểu','Số lượng: 5','Giá: 100 xu','5 là số nhập minh họa'],70,116,'yellow')
    a.button('Mua',34,209);a.button('Đóng',136,209)
    b.frame(title='Rương đồ',tabs=True);b.grid(icons=[(155,None),(188,18),(189,4),(198,None),(187,None)],selected=1)
    b.text('Xu đang gửi: 20.000',41,190,'yellow');b.button('Lấy ra',34,209);b.button('Đóng',136,209)
    return [a.im,b.im]


def skills():
    a,b=Study(),Study();a.frame(title='Kỹ năng',tabs=True)
    a.text('Điểm kỹ năng',42,43);a.text('5',197,43,anchor='right')
    for i,icon in enumerate([319,601,320,602,321]): a.cell(37+i*32,61,icon,selected=i==0,size=28)
    a.lines(['Chiêu Hiyoko','Kỹ năng chủ động','Cấp hiện tại: 1/12','Cấp yêu cầu: 10','MP tiêu hao: 10','Thời gian hồi: 1 giây'],43,104)
    a.text('Cấp sau: cần thêm điểm',43,180,'yellow');a.button('Tăng',34,209);a.button('Đóng',136,209)
    b.frame(title='Tiềm năng',tabs=True);b.text('Điểm tiềm năng',42,43);b.text('10',197,43,anchor='right')
    for i,(label,value) in enumerate([('Sức mạnh','25'),('Thân pháp','10'),('Thể lực','20'),('Chakra','10')]):
        b.rect(38,65+i*28,164,24,PALETTE['inner'] if i==0 else PALETTE['panel'],0xffffff if i==0 else PALETTE['gold'])
        b.text(label,43,71+i*28);b.text(value,196,71+i*28,anchor='right')
    b.text('Sức mạnh = Tấn công',42,184,'green');b.button('Tăng',34,209);b.button('Đóng',136,209)
    return [a.im,b.im]


def enhancement():
    a,b=Study(),Study();a.frame(title='Nâng cấp',tabs=True)
    a.cell(77,44,155);a.text('(+2)',72,52,'yellow',anchor='right')
    a.text('>',113,53,'yellow');a.cell(132,44,155);a.text('(+3)',166,53,'yellow')
    for i in range(18): a.cell(35+i%6*28,79+i//6*28,188 if i<3 else None)
    a.lines(['- Cần: 1.000 yên','- Xác suất thành công: 60%'],40,173,'yellow')
    a.button('Nâng cấp',34,209);a.button('Đóng',136,209)
    b.frame(25,22,190,83,'');b.lines(['Bạn có muốn nâng cấp?','Chi phí và đá sẽ được dùng.'],36,35)
    b.button('Đồng ý',29,76,True);b.button('Hủy',137,76)
    b.frame(25,129,190,66,'');b.lines(['Ví dụ thông báo sau kết quả:','Thành công, trang bị lên cấp 3','hoặc: Thất bại, trở về cấp ...'],34,141,'yellow')
    return [a.im,b.im]


def maps():
    # Full original world-map artwork, with an explicitly illustrative chosen point.
    a=Study(480,230);wm=asset('java/wm');wm=wm.resize((327*S,301*S),Image.Resampling.NEAREST)
    a.paste(wm,77,-34);a.java('u-x',77+59-8,79-34-8)
    a.text('Làng Tone',77+59,79-34-22,'yellow',anchor='center')
    a.text('Bản đồ thế giới',10,8,bold=True);a.button('Chuyển đến',8,204);a.button('Đóng',402,204)
    return [a.im]


def login():
    a,b=Study(),Study();a.frame(35,56,170,103,'')
    a.text('Đăng nhập',120,28,title=True,anchor='center')
    a.field(43,70,154,'Tài khoản',True);a.field(43,105,154,'********')
    a.button('Đăng nhập',33,174,True);a.button('Thoát',137,174)
    b.text('Chọn nhân vật',120,24,title=True,anchor='center')
    for i,name in enumerate(['Mẫu Kiếm','Mẫu Cung','']):
        x=34+i*58;b.frame(x,66,48,114,'')
        if i==0: b.rect(x+1,67,46,112,PALETTE['selected'])
        if name:
            b.body(x+24,126);b.text(name,x+24,133,anchor='center')
            b.text('Cấp: 20',x+24,149,anchor='center')
            b.text('Kiếm' if i==0 else 'Cung',x+24,163,anchor='center')
    b.button('Chọn',33,190,True);b.button('Thoát',137,190)
    return [a.im,b.im]


BUILDERS = [hud,inventory,quests,shops,skills,enhancement,maps,login]
NOTES = [
    ['Năm ô là của NSO; Huyền Lộ hiện có ba ô kỹ năng.', 'Hồi chiêu: hình chữ nhật xám thu dần theo chiều dọc.', 'Nền lấy từ thư viện map; vị trí target, số và thông báo là dữ liệu minh họa.'],
    ['Ô có đồ hiển thị icon; stack > 1 mới in số lượng. Viền trắng đánh dấu lựa chọn.', 'Khung thông tin bên trái được dời xuống để đọc rõ; không phải tọa độ tooltip nguyên bản.', 'NSO có nhiều slot hơn sáu slot Huyền Lộ. Không sao chép nguyên hệ trang bị.'],
    ['Thẻ NPC dùng btnlBig0/1; lời thoại và menu là hai lớp khác nhau. Hình NPC dùng rig mẫu.', 'Chính tuyến: bước xong, bước hiện tại và bước chưa tới có màu khác nhau.', 'Nội dung nhiệm vụ ở ảnh chỉ là mẫu; phần thưởng/nhận/trả còn đi qua nội dung và menu server.'],
    ['Shop và rương dùng chung lưới với hành trang. Bán/chuyển đồ đổi sang tab hành trang.', 'Popup số lượng ở ảnh là minh họa flow; chưa tái hiện nguyên vị trí popup client.', 'Xu/yên/lượng là tiền của NSO; Huyền Lộ giữ Vàng theo thiết kế hiện hành.'],
    ['Chọn icon rồi đọc mô tả, loại chiêu, cấp, MP và thời gian hồi bên dưới.', 'Các giá trị trong ảnh là mẫu để thấy bố cục, không là bảng cân bằng NSO.', 'Chakra và cách cộng điểm của NSO chỉ để tham khảo; không thêm vào Huyền Lộ.'],
    ['NSO có preview + hiện tại → + kế tiếp và 18 ô nguyên liệu trong nhánh này.', 'Khung xác nhận/kết quả là trạng thái minh họa từ lời nhắc nguồn, không chạy RNG.', 'Không lấy luật rớt cấp/đá/yên của NSO làm yêu cầu nâng cấp Huyền Lộ.'],
    ['wm là artwork bản đồ thật. Điểm chọn Làng Tone dùng tọa độ 59,79 của nguồn.', '“Chuyển đến” gọi nameDQ.c → nameDR.run → nameDQ.e: nhiều bước chuyển map.', 'Không chứng minh teleport tức thời. UI Na Di Phù vẫn OPEN; xem ghi chú chi tiết trong README.'],
    ['Ô nhập ghép ba slice 29×27 từ tf; mật khẩu ở đây là chuỗi mẫu, không có tài khoản thật.', 'Ba card theo nhánh không cảm ứng của nameBN; ảnh không trộn layout PC 2.1.9.', 'Nền/logo và lỗi mạng không được tái hiện. Không suy preview đã có dữ liệu gear từ backend.'],
]


def label(draw, xy, text, size=20, fill='#d5dce6'):
    draw.text(xy,text,font=ImageFont.truetype(FONT_PATH,size),fill=fill)


def board(i,frames):
    key,title,description=GROUPS[i]
    out=Image.new('RGB',(1540,1100),BG);d=ImageDraw.Draw(out)
    label(d,(40,20),f'{i+1:02d}  {title}',32,'#f3d6a2')
    label(d,(40,69),'NSO local • khung/font Java ×3, icon Small/3 • bố cục và dữ liệu minh họa',19)
    y=112
    if len(frames)==1: out.paste(frames[0],((1540-frames[0].width)//2,y),frames[0])
    else:
        for j,im in enumerate(frames): out.paste(im,(40+j*740,y),im)
    for k,note in enumerate(NOTES[i]):
        label(d,(40,870+k*52),f'{k+1}. '+note,19)
    label(d,(40,1055),'SOURCE STUDY  |  Xem README + manifest để phân biệt dữ liệu nguồn, mẫu dựng và phần chưa kiểm.',17,'#8f9eaf')
    return out


def parts_board():
    # This is an asset contact sheet; PC textures are shown at native density 3.
    out=Image.new('RGB',(1540,1660),BG);d=ImageDraw.Draw(out)
    label(d,(35,20),'Mảnh UI thật — PC 2.1.9 / mức 3',30,'#f3d6a2')
    label(d,(35,66),'Native density 3; tf hiển thị riêng sáu slice. Bản đồ wm xem ở bảng 07.',19)
    keys=[k for k in manifest()['assets'] if k.startswith('pc3/') and k not in ['pc3/wm','pc3/tf']]
    for i,k in enumerate(keys):
        x=35+i%3*500;y=120+i//3*210;im=asset(k)
        label(d,(x,y),k.split('/')[1]+f'   {im.width}×{im.height}',18)
        assert im.width<=465 and im.height<=175, k
        out.paste(im,(x,y+30),im)
    tf=asset('pc3/tf')
    label(d,(35,1500),'tf: 3 slice thường + 3 slice focus (87×81 / slice)',18)
    for i in range(6):
        crop=tf.crop((0,i*81,87,(i+1)*81));out.paste(crop,(35+i*125,1538),crop)
    label(d,(845,1520),'Khung cửa sổ / ô lưới được vẽ bằng mã.',18)
    label(d,(845,1550),'Không có một PNG riêng cho từng màn.',18)
    return out


def render():
    outputs={}
    for i,builder in enumerate(BUILDERS): outputs[GROUPS[i][0]+'.png']=board(i,builder())
    outputs['parts-pc3.png']=parts_board()
    overview=Image.new('RGB',(1540,1300),BG);d=ImageDraw.Draw(overview)
    label(d,(35,20),'NSO — tám nhóm giao diện để thẩm',32,'#f3d6a2')
    label(d,(35,70),'Bảng dựng theo mã Java + mảnh PC mức 3. Không phải ảnh chụp client đang chạy.',20)
    for i,(key,title,_) in enumerate(GROUPS):
        thumb=outputs[key+'.png'].resize((710,493),Image.Resampling.NEAREST)
        # The overview shows a cropped visual strip; full-size split boards retain all notes.
        thumb=thumb.crop((0,0,710,245));x=35+(i%2)*755;y=130+(i//2)*285
        overview.paste(thumb,(x,y));label(d,(x,y+245),f'{i+1:02d}  {title}',19)
    outputs['overview.png']=overview
    return outputs


def verify_assets():
    m=manifest()
    assert len(GROUPS)==len(BUILDERS)==8 and len(m['evidence'])>=20
    assert [g['id'] for g in m['groups']]==[g[0] for g in GROUPS]
    for group in m['groups']:
        assert group['board']==group['id']+'.png' and group['coverage']
        assert all(k in m['evidence'] for k in group['evidence'])
    for k,row in m['assets'].items():
        im=asset(k)
        if 'pixel_sha256' in row: assert sha(im.tobytes())==row['pixel_sha256'],k
    for name,font in m['fonts'].items():
        assert len(font['characters'])==len(font['rects'])
        atlas=asset('java/font-'+(name if name=='tahoma_8b' else name+'_white'))
        for x,y,w,h in font['rects']: assert 0<=x<=x+w<=atlas.width and 0<=y<=y+h<=atlas.height
    for row in m['evidence'].values():
        assert row['class_entry'].endswith('.class') and len(row['class_sha256'])==64
        for excerpt in row['excerpts']:
            start,end=excerpt['lines'];assert len(excerpt['text'].split('\n'))==end-start+1


def main():
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--verify',action='store_true');args=parser.parse_args()
    verify_assets();outputs=render()
    if args.verify:
        assert set(outputs)==set(manifest()['outputs'])
        for name,im in outputs.items():
            p=UI/name;row=manifest()['outputs'][name]
            assert sha(p.read_bytes())==row['sha256'],name
            actual=Image.open(p).convert('RGB')
            assert actual.size==im.size and actual.tobytes()==im.tobytes(),name
        print(f'PASS: {len(manifest()["assets"])} assets, {len(manifest()["evidence"])} source records, 8 groups / {len(outputs)} boards; exact rebuild')
    else:
        m=manifest();m['outputs']={}
        for name,im in outputs.items():
            p=UI/name;im.save(p);m['outputs'][name]={'size':list(im.size),'sha256':sha(p.read_bytes())}
        (UI/'manifest.json').write_text(json.dumps(m,ensure_ascii=False,indent=2)+'\n')
        print(f'Built {len(outputs)} boards for eight groups; assets verified first.')


if __name__=='__main__': main()
