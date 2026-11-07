"""Additional source specimens and paginated NPC/item catalogs for ui_reference.py."""
from functools import cache
import math
import random
import textwrap

from PIL import Image, ImageDraw

from ui_reference import Study, asset, manifest, label, make_board, BG, S


@cache
def local_terrain():
    row=manifest()['local_map'];src=asset('java/t-mini_2')
    out=Image.new('RGBA',(row['width']*2*S,row['height']*2*S),'black')
    for i,tile in enumerate(row['tiles']):
        if not tile:continue
        y=(tile-1)*2
        assert y+2<=src.height, tile
        im=src.crop((0,y,2,y+2)).resize((2*S,2*S),Image.Resampling.NEAREST)
        out.alpha_composite(im,((i%row['width'])*2*S,(i//row['width'])*2*S))
    return out


def minimap():
    # DQ.b clips the 240x28 logical terrain; actor/target positions are fixture coordinates.
    out=Image.new('RGBA',(60*S,42*S),'black')
    out.alpha_composite(local_terrain().crop((70*S,0,128*S,28*S)),(0,5*S))
    d=ImageDraw.Draw(out)
    for x,y,c in [(25,22,'red'),(46,20,'cyan')]:
        d.rectangle(((x-2)*S,(y-2)*S,(x+3)*S-1,(y+3)*S-1),fill='white')
        d.rectangle(((x-1)*S,(y-1)*S,(x+2)*S-1,(y+2)*S-1),fill=c)
    return out


def npc_catalogs():
    rows=manifest()['npcs'];outputs={}
    for page,start in enumerate(range(0,len(rows),12),1):
        cells=rows[start:start+12];out=Image.new('RGB',(1540,130+math.ceil(len(cells)/4)*345),BG);d=ImageDraw.Draw(out)
        label(d,(35,18),f'NPC NSO — mẫu dịch vụ và ba trường',30,'#f3d6a2')
        label(d,(35,65),'Đúng part SQL + EH; hai hướng, native Small/3. Pose 0, đối chiếu trái / phải; không phải toàn bộ animation.',18)
        for j,row in enumerate(cells):
            x=35+j%4*375;y=115+j//4*345;a=Study(120,88)
            a.npc(int(row['id']),30,80);a.npc(int(row['id']),90,80,facing=-1)
            out.paste(a.im,(x,y),a.im)
            label(d,(x,y+269),f"{row['id']}  {row['name']}",18)
            services=' / '.join(menu[0] for menu in row['menus'][:2] if menu)
            for k,line in enumerate(textwrap.wrap(services,34)[:2]):label(d,(x,y+296+k*20),line,15)
        outputs[f'catalog/npcs-{page:02d}.png']=out
    return outputs


def icon_pages(rows,prefix,title,per_page=80):
    outputs={};unique={}
    for row in rows:
        icon=int(row['icon']);unique.setdefault(icon,{'name':row['name'],'ids':[]})['ids'].append(str(row['id']))
    values=list(unique.items());pages=math.ceil(len(values)/per_page)
    for page,start in enumerate(range(0,len(values),per_page),1):
        group=values[start:start+per_page];h=120+math.ceil(len(group)/8)*160
        out=Image.new('RGB',(1640,h),BG);d=ImageDraw.Draw(out)
        label(d,(25,16),f'{title} — {page}/{pages}',29,'#f3d6a2')
        label(d,(25,62),'Native Small/3; I = icon ID, T = template đầu tiên. Các template dùng chung icon xem manifest.',17)
        for j,(icon,row) in enumerate(group):
            x=25+j%8*202;y=110+j//8*160
            if 'icon/'+str(icon) in manifest()['assets']:
                im=asset('icon/'+str(icon));assert im.width<=190 and im.height<=90,(prefix,icon,im.size)
                out.paste(im,(x+(190-im.width)//2,y+(90-im.height)//2),im)
            else:label(d,(x+18,y+28),'THIẾU PNG',17,'#ffbb88')
            label(d,(x,y+90),f'I{icon}  T{row["ids"][0]}',16,'#f3d6a2')
            for k,line in enumerate(textwrap.wrap(row['name'],22)[:2]):label(d,(x,y+112+k*19),line,15)
        outputs[f'catalog/{prefix}-{page:02d}.png']=out
    return outputs


def strips():
    specs=[('Lá — CN type 1','u-cobay',16,10),('Tuyết — CN type 3','u-tuyet',5,5),
           ('Lửa — CH type 1','hd-lua',20,20),('Spark — CH type 0','hd-mat',3,3),
           ('CH type 2','eff-g9',14,15),('CH type 3','eff-g10',8,8),
           ('CH type 4','eff-g6',8,8),('CH type 5','eff-g99',14,14)]
    out=Image.new('RGB',(1540,1100),BG);d=ImageDraw.Draw(out)
    label(d,(35,16),'13  Lá, tuyết và sprite phản hồi nhỏ',30,'#f3d6a2')
    label(d,(35,64),'Cắt theo kích thước frame trong CN/CH; Java native 1 ×3, không gán ngữ nghĩa theo tên g*.png.',18)
    for i,(title,key,w,h) in enumerate(specs):
        y=125+i*112;src=asset('java/'+key);count=src.height//h
        label(d,(35,y),f'{title} — {count} hình {w}×{h}',19)
        assert src.width==w and src.height%h==0,(key,src.size)
        for j in range(count):
            im=src.crop((0,j*h,w,(j+1)*h)).resize((w*S,h*S),Image.Resampling.NEAREST)
            out.paste(im,(610+j*78,y+5),im)
            label(d,(610+j*78,y+70),str(j),14)
    return {'13-weather-feedback.png':out}



def weather_maps():
    outputs={}
    for row in manifest()['weather_examples']:
        a=Study(640,360);bg=asset(row['asset']).crop(row['crop'])
        a.rect(0,0,640,360,0x60736f);a.im.alpha_composite(bg,(0,a.im.height-bg.height))
        kind=row['kind'];rng=random.Random(row['seed'])
        src=asset('java/u-cobay' if kind==1 else 'java/u-tuyet')
        w,h=(16,10) if kind==1 else (5,5)
        for i in range(row['particle_count']):
            # Positions/phase are a seeded specimen, not a reconstruction of Java RNG/camera history.
            x=-20+rng.randrange(136)*5;y=-20+rng.randrange(72)*5
            depth=rng.randrange(4 if kind==1 else 3)
            if kind==1:
                period=rng.choice([16,20,24]);frame=rng.randrange(period)//(period//4)
            else:
                if depth==0:continue
                frame=depth
            im=src.crop((0,frame*h,w,(frame+1)*h)).resize((w*S,h*S),Image.Resampling.NEAREST)
            if kind==1:x-=w//2;y-=h//2
            else:im=im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            a.paste(im,x,y)
        weather='Lá bay' if kind==1 else 'Tuyết rơi'
        name=f"weather/{row['map_id']:03d}-{'leaves' if kind==1 else 'snow'}.png"
        outputs[name]=make_board(f"{weather} — {row['map_id']} {row['name']}",[a.im],[
            f"DQ gán CN type{kind} cho đúng map này; mảnh/frame/anchor theo CN. Không thêm thời tiết từ tên map.",
            f"{row['particle_count']} hạt khởi tạo; vị trí/pha từ seed{row['seed']}. Crop/nền gốc, chưa có nền xa hoặc capture runtime.",
        ])
    return outputs
