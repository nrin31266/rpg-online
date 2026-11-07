"""Rebuild the NSO UI and supporting-art study from tracked, verified source assets."""
import argparse
from functools import cache
import hashlib
import json
import math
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
    def __init__(self, width=640, height=360):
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

    @staticmethod
    def text_width(text, family='tahoma_7'):
        font=manifest()['fonts'][family]
        return sum(font['rects'][font['characters'].index(c) if c in font['characters'] else 0][2]+font['spacing'] for c in text)

    def text(self, text, x, y, color='white', bold=False, anchor='left', title=False, number=False):
        family = 'number' if number else ('tahoma_8b' if title else ('tahoma_7b' if bold else 'tahoma_7'))
        atlas = family if title or color=='black' else family+'_'+color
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
            ImageDraw.Draw(self.im).rounded_rectangle(((x+w/2-tw//2-12)*S,(y+4)*S,
                (x+w/2-tw//2+tw+10)*S,(y+28)*S),radius=3*S,outline=rgb(PALETTE['gold']),width=S)
            if tabs:
                self.text('<',x+w/2-tw/2-22,y+10,'yellow')
                self.text('>',x+w/2+tw/2+16,y+10,'yellow')

    def item(self,x,y,icon,enhancement=0,tick=208,locked=False,padding=0):
        from ui_motion import enhancement_background
        enhancement_background(self,x,y,enhancement,tick,locked,padding)
        im=asset('icon/'+str(icon))
        self.paste(im,x+14-im.width//S//2,y+14-im.height//S//2)

    def cell(self, x,y,icon=None,count=None,selected=False,size=28,enhancement=0,tick=208,locked=False,selection_glow=True):
        self.rect(x,y,size,size,0)
        self.rect(x,y,size,size,outline=0xbb6611)
        if icon is not None:
            assert size==28
            self.item(x,y,icon,enhancement,tick,locked)
        else:
            empty=asset('icon/154');self.paste(empty,x+size//2-empty.width//S//2,y+size//2-empty.height//S//2)
        if selected:
            self.rect(x,y,size,size,outline=0xffffff)
            if size<=28 and selection_glow:self.java('u-select',x-5,y-5)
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

    def npc(self, npc_id, x, y, pose=0, facing=1):
        row=next(r for r in manifest()['npcs'] if int(r['id'])==npc_id)
        if row['special_icon'] is not None:
            im=asset('icon/'+str(row['special_icon']))
            self.paste(im,x-im.width/S/2,y-im.height/S)
            return
        # EH paints Head, Lower, Upper in this order; NPC order differs from player review.
        for channel,role in [(0,'head'),(1,'leg'),(2,'body')]:
            index,dx,dy=manifest()['npc_poses'][pose][channel]
            piece=manifest()['npc_parts'][row[role]][1][index]
            im=asset('icon/'+str(piece['id']))
            px=x+dx+piece['dx'];py=y-dy+piece['dy']
            if facing<0:
                px=x-dx-piece['dx']-im.width/S
                im=im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            self.paste(im,px,py)

    def field(self,x,y,width,text,focused=False):
        assert width>=58, 'Input needs two end caps'
        src=asset('java/hd-tf');sy=81 if focused else 0
        parts=[src.crop((0,sy+i*27,29,sy+(i+1)*27)) for i in range(3)]
        strip=Image.new('RGBA',(width,27))
        strip.alpha_composite(parts[0],(0,0))
        strip.alpha_composite(parts[2],(width-29,0))
        strip.alpha_composite(parts[1],(width-58,0))
        for i in range((width-58)//29):strip.alpha_composite(parts[1],(29+i*29,0))
        self.paste(strip.resize((width*S,27*S),Image.Resampling.NEAREST),x,y)
        self.text(text,x+5,y+7)


def label(draw, xy, text, size=20, fill='#d5dce6'):
    draw.text(xy,text,font=ImageFont.truetype(FONT_PATH,size),fill=fill)


def make_board(title,frames,notes):
    bottom=112+max(im.height for im in frames)
    assert len(frames)==1, 'One PC view per board'
    width=max(1540,frames[0].width+80)
    out=Image.new('RGB',(width,bottom+115+len(notes)*42),BG);d=ImageDraw.Draw(out)
    label(d,(40,20),title,32,'#f3d6a2')
    label(d,(40,69),'Viewport 1920×1080 • nhánh vẽ Java local ×3 / Small3; chưa phải capture client PC 2.1.9',18)
    y=112
    out.paste(frames[0],((width-frames[0].width)//2,y),frames[0])
    for k,note in enumerate(notes):
        label(d,(40,bottom+30+k*42),f'{k+1}. '+note,18)
    label(d,(40,out.height-40),'SOURCE STUDY  |  README + manifest giữ nhánh nguồn, fixture, sai khác và phần chưa kiểm.',17,'#8f9eaf')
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
    from ui_pc import render as pc_render
    outputs=pc_render()
    outputs['parts-pc3.png']=parts_board()
    featured=[(g[0]+'.png',g[1]) for g in GROUPS]+[
        ('09-menu-settings.png','Menu thẻ ngang'),('10-modals.png','Số lượng / xác nhận'),
        ('11-chat-zones.png','Chat / khu vực'),('12-death-loot.png','Hồi sinh / đồ rơi'),
        ('catalog/npcs-01.png','NPC dịch vụ / ba trường'),('13-weather-feedback.png','Mảnh chuyển động / phản hồi nhỏ')]
    overview=Image.new('RGB',(1540,130+math.ceil(len(featured)/2)*285),BG);d=ImageDraw.Draw(overview)
    label(d,(35,20),'NSO — khảo sát UI từ nhánh nguồn',32,'#f3d6a2')
    label(d,(35,70),'Viewport rộng; giữ tỷ lệ của mã nguồn. Panel 175/310 px không được tự kéo thành toàn màn.',20)
    for i,(key,title) in enumerate(featured):
        src=outputs[key];thumb=src.resize((710,round(src.height*710/src.width)),Image.Resampling.NEAREST)
        thumb=thumb.crop((0,0,710,245));x=35+(i%2)*755;y=130+(i//2)*285
        overview.paste(thumb,(x,y));label(d,(x,y+245),title,19)
    outputs['overview.png']=overview
    return outputs


def verify_assets():
    m=manifest()
    assert len(GROUPS)==8 and len(m['evidence'])>=20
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
    from ui_motion import animations, save_gif, verify_gif
    verify_assets();outputs=render();clips=animations()
    if args.verify:
        assert set(outputs)|set(clips)==set(manifest()['outputs'])
        for name,im in outputs.items():
            p=UI/name;row=manifest()['outputs'][name]
            assert sha(p.read_bytes())==row['sha256'],name
            actual=Image.open(p).convert('RGB')
            assert actual.size==im.size and actual.tobytes()==im.tobytes(),name
        for name,(frames,duration) in clips.items():verify_gif(UI/name,frames(),duration,manifest()['outputs'][name])
        print(f'PASS: {len(manifest()["assets"])} assets, {len(manifest()["evidence"])} source records, {len(outputs)} PNG + {len(clips)} GIF; exact rebuild')
    else:
        m=manifest();m['outputs']={}
        for name,im in outputs.items():
            p=UI/name;p.parent.mkdir(parents=True,exist_ok=True);im.save(p);m['outputs'][name]={'size':list(im.size),'sha256':sha(p.read_bytes())}
        for name,(frames,duration) in clips.items():
            p=UI/name;p.parent.mkdir(parents=True,exist_ok=True);m['outputs'][name]=save_gif(p,frames(),duration)
        (UI/'manifest.json').write_text(json.dumps(m,ensure_ascii=False,indent=2)+'\n')
        print(f'Built {len(outputs)} PNG + {len(clips)} GIF; assets verified first.')


if __name__=='__main__': main()
