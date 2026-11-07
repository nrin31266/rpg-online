"""Source-tick CN weather, CH lifetimes and BS item borders; bounded review GIFs."""
from functools import partial
import random

from PIL import Image, ImageDraw

from ui_reference import Study, asset, manifest, make_board, label, sha, S

TICK_MS=40  # GM default; the local client can change it in settings.
COLORS=[
    [18687,16869,15052,13235,11161,9344],
    [45824,39168,32768,26112,19712,13056],
    [0xff7f00,15037184,0xcc6600,11753728,10046464,0x804000],
    [13500671,12058853,10682572,9371827,7995545,0x660080],
    [16711705,15007767,13369364,11730962,0x99000f,0x80000d],
]
FILLS=[0,0,0,0,600841,600841,667658,667658,3346944,0x331100,4199680,5052928,0x320033,0x3c0033,4587571,5046280,0x66000a]


def jdiv(n,d):
    return (abs(n)//d)*(-1 if n<0 else 1)


def perimeter(t):
    # Java signed remainder, including the source's startup behavior for negative ticks.
    t-=jdiv(t,104)*104
    rem=t-jdiv(t,26)*26
    if 0<=t<26:return rem,0
    if 26<=t<52:return 26,rem
    if 52<=t<78:return 26-rem,26
    return 0,26-rem


def rays(level):
    assert 0<=level<=16
    if level==0:return []
    palette=0 if level<4 else 1 if level<8 else 2 if level<12 else 3 if level<=14 else 4
    result=[(0,palette)]
    if level in (4,8):result.append((52,palette-1))
    if level not in (1,4,8):result.append((52,palette))
    if level not in (1,4,8,12,2,5,9):result.append((26,palette))
    if level not in (1,4,8,12,2,5,9,13,3,6,10,15):result.append((78,palette))
    return result


def enhancement_background(a,x,y,level,tick,locked=False,padding=0):
    assert 0<=level<=16
    size=(27 if level>=4 else 26)-2*padding
    a.rect(x+1+padding,y+1+padding,size,size,FILLS[level] if level>=4 else 6425 if locked else 12083)
    empty=asset('icon/154');a.paste(empty,x+14-empty.width//S//2,y+14-empty.height//S//2)
    for phase,palette in rays(level):
        for j,color in enumerate(COLORS[palette]):
            dx,dy=perimeter(tick-phase-j*4);size=2 if j==0 else 1
            a.rect(x+1+dx-size//2,y+1+dy-size//2,size,size,color)


class Weather:
    """CN with fixed zero camera/AY scroll; seeded fixture RNG, not Java's random history."""
    def __init__(self,row):
        self.kind=row['kind'];self.rng=random.Random(row['seed']);self.particles=[]
        for _ in range(row['particle_count']):
            p={'a':(-20+self.rng.randrange(136)*5)*10,'b':(-20+self.rng.randrange(72)*5)*10,
               'd':self.rng.randrange(3 if self.kind==3 else 4),'f':16+(self.rng.randrange(3)<<2),
               'c':self.rng.randrange(-1,1)}
            p['e']=self.rng.randrange(p['f']);self.particles.append(p)

    def respawn(self,p):
        p.update(a=(-20+self.rng.randrange(136)*5)*10,b=(-180+self.rng.randrange(72)*5)*10,
                 d=self.rng.randrange(3 if self.kind==3 else 4))

    def step(self):
        for p in self.particles:
            if self.kind==1:
                p['b']+=10;p['a']+=p['c']*10;p['e']=(p['e']+1)%p['f']
                if jdiv(p['b'],10)>360-(3-p['d'])*40 or not -320<=jdiv(p['a'],10)<=960:self.respawn(p)
            else:
                p['b']+=(p['d']+1)*5;p['a']+=(p['d']+1)<<1
                if jdiv(p['b'],10)>360-(3-p['d'])*30:self.respawn(p)
                if jdiv(p['a'],10)<-10:p['a']+=6600
                if jdiv(p['a'],10)>650:p['a']-=6600

    def paint(self,a):
        src=asset('java/u-cobay' if self.kind==1 else 'java/u-tuyet')
        w,h=(16,10) if self.kind==1 else (5,5)
        for p in self.particles:
            if self.kind==3 and p['d']==0:continue
            frame=p['e']//(p['f']//4) if self.kind==1 else p['d']
            im=src.crop((0,frame*h,w,(frame+1)*h)).resize((w*S,h*S),Image.Resampling.NEAREST)
            x,y=jdiv(p['a'],10),jdiv(p['b'],10)
            if self.kind==1:x-=w//2;y-=h//2
            else:im=im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
            a.paste(im,x,y)


def weather_frames(row):
    state=Weather(row);base=Study();base.rect(0,0,640,360,0x60736f)
    bg=asset(row['asset']).crop(row['crop']);base.im.alpha_composite(bg,(0,base.im.height-bg.height))
    kind=row['kind'];weather='Lá bay' if kind==1 else 'Tuyết rơi'
    board=make_board(f"{weather} — {row['map_id']} {row['name']}",[base.im],[
        f"DQ → CN{kind}; {row['particle_count']} hạt khởi tạo. Rơi/trôi, frame, anchor và tái sinh theo nguồn.",
        f"Seed {row['seed']}; camera/AY cố định 0; 40 ms/tick, GIF lấy mỗi 2 tick. Lặp đoạn 4,8 giây, không nối vòng tự nhiên.",
        'Crop nền gốc; chưa dựng nền xa/parallax hoặc chạy client. GIF dùng chung palette 256 màu để nền không nhấp nháy.',
    ])
    for _ in range(60):
        a=Study();a.im=base.im.copy();state.paint(a)
        out=board.copy();out.paste(a.im.convert('RGB'),(40,112));yield out
        state.step();state.step()


def enhancement_frames(tiers=False):
    from ui_pc import enhancement
    title='Nền khóa / không khóa và viền cường hóa +0…+16' if tiers else 'Nâng cấp — viền ô +2 → +3 và mũi tên 942'
    notes=(['BS: nền không khóa #002f33 / khóa #001919 ở +0…+3; từ +4, nền theo cấp cường hóa đè lên cả hai.',
            'Icon vẽ sau vệt; +0 không có vệt. Chu kỳ 104 tick = 4,16 giây. Mỗi item còn có giới hạn cấp riêng.',
            'Bảng màu dùng lại cùng icon để so sánh; không phải khẳng định Bạch Hạc Kiếm có thể lên +16.'] if tiers else
           ['BS.b/M: viền chạy ngay trên hai ô; nửa đầu chọn +2, nửa sau chọn preview +3.',
            'Ba đá cấp 1 → 2%; 3.960 yên, 0 lượng. Mũi tên942 dùng bản native1 trong suốt, neo giữa ×3.',
            'Thông số đồ là fixture; xem PNG cuộn để so option. Không mô phỏng giao dịch, RNG hoặc kết quả nâng cấp.'])
    for tick in range(208,312,2):
        if tiers:
            a=Study()
            for locked in (False,True):
                a.text('Đã khóa' if locked else 'Không khóa',25,170 if locked else 5,'yellow')
                for level in range(17):
                    x=25+(level%9)*68;y=25+(level//9)*75+(165 if locked else 0)
                    a.cell(x,y,155,enhancement=level,tick=tick,locked=locked)
                    a.text('+'+str(level),x+14,y+34,'yellow',anchor='center')
                    a.text(str(len(rays(level)))+' vệt',x+14,y+47,anchor='center')
            frame=a.im
        else:frame=enhancement(tick,preview=tick>=260)
        yield make_board(title,[frame],notes)


def owned_item_frames(view):
    from ui_pc import bag, equipment, shop
    builder={'bag':bag,'equipment':equipment,'storage':partial(shop,True)}[view]
    title={'bag':'Hành trang','equipment':'Trang bị đang đeo','storage':'Rương đồ'}[view]
    for tick in range(208,312,2):
        yield make_board(title+' — món +2 đã khóa',[builder(tick=tick)],[
            'Cùng fixture template94 +2; cấp/khóa gắn với instance ở ô, không suy từ icon155.',
            'BS dùng chung hàm vẽ item: nền → viền chạy → icon. Trang bị có padding1, vệt vẫn chạy cạnh26.',
            'Chu kỳ 104 tick = 4,16 giây; đồ +0 cùng icon không có vệt. Chưa chạy client hoặc giao dịch thật.'])


def ch_frame(kind,age):
    # Callers update the newly spawned effect before painting it; BM removes at >3, BK at >=6.
    frame=age+1 if kind==0 else (age+1)//2
    return frame if frame<(6 if kind in (0,1) else 4) else None


def effect_frames():
    from ui_supplement import strips
    base=strips()['13-weather-feedback.png']
    # CN snow frames are depth variants, not a flipbook. Its motion is in the map GIFs.
    descriptions=['CN1: chu kỳ mẫu 20 tick; chuyển động xem GIF map.',
                  'CN3: frame 1/2 là hai độ sâu, không chạy 0→1→2.',
                  'BK: frame 0…5, đổi mỗi 2 tick; neo giữa–đáy.',
                  'BK: frame 1…5 sau update; 1 tick/hình; neo trên–trái.',
                  'BM: frame 0…3, 2 tick/hình; neo trên–trái.',
                  'BM: frame 0…3, 2 tick/hình; neo trên–trái.',
                  'BM: frame 0…3, 2 tick/hình; neo trên–trái.',
                  'BM: frame 0…3, 2 tick/hình; neo trên–trái.']
    keys=[('u-cobay',16,10),('u-tuyet',5,5),('hd-lua',20,20),('hd-mat',3,3),
          ('eff-g9',14,15),('eff-g10',8,8),('eff-g6',8,8),('eff-g99',14,14)]
    for tick in range(40):
        out=base.copy();d=ImageDraw.Draw(out)
        for i,(key,w,h) in enumerate(keys):
            y=125+i*112;label(d,(35,y+35),descriptions[i],15)
            if i==1:
                frames=[1,2]
            else:
                active=tick//5%4 if i==0 else ch_frame([1,0,2,3,4,5][i-2],tick)
                frames=[] if active is None else [active]
            src=asset('java/'+key)
            for j,frame in enumerate(frames):
                d.rectangle((605+frame*78,y,610+frame*78+w*S+5,y+h*S+10),outline='#f3d6a2',width=2)
                im=src.crop((0,frame*h,w,(frame+1)*h)).resize((w*S,h*S),Image.Resampling.NEAREST)
                out.paste(im,(1330+j*45,y+20),im)
        label(d,(35,1050),'40 ms/tick. CH: một vệt đơn, khoảng nghỉ để xem; không giả lập actor/đường bay. Mọi sprite native ×3.',17)
        yield out


def animations():
    clips={'13-weather-feedback.gif':(effect_frames,TICK_MS),
           '06-enhancement.gif':(enhancement_frames,TICK_MS*2),
           '06-enhancement-tiers.gif':(partial(enhancement_frames,True),TICK_MS*2)}
    for view,name in [('bag','02-inventory-equipment'),('equipment','02-equipped'),('storage','04-storage')]:
        clips[name+'.gif']=(partial(owned_item_frames,view),TICK_MS*2)
    for row in manifest()['weather_examples']:
        name=f"weather/{row['map_id']:03d}-{'leaves' if row['kind']==1 else 'snow'}.gif"
        clips[name]=(partial(weather_frames,row),TICK_MS*2)
    return clips


def gif_frames(frames,duration):
    first=next(frames).convert('RGB');palette=first.quantize(colors=256,method=Image.Quantize.MEDIANCUT)
    result=[palette];durations=[duration];previous=palette.convert('RGB').tobytes()
    for frame in frames:
        im=frame.convert('RGB').quantize(palette=palette,dither=Image.Dither.NONE)
        pixels=im.convert('RGB').tobytes()
        if pixels==previous:durations[-1]+=duration
        else:result.append(im);durations.append(duration);previous=pixels
    return result,durations


def save_gif(path,frames,duration):
    images,durations=gif_frames(frames,duration)
    images[0].save(path,save_all=True,append_images=images[1:],duration=durations,loop=0,disposal=1,optimize=False)
    return {'size':list(images[0].size),'sha256':sha(path.read_bytes()),'frames':len(images),
            'durations_ms':durations,'frame_pixel_sha256':[sha(im.convert('RGB').tobytes()) for im in images]}


def verify_gif(path,frames,duration,row):
    assert sha(path.read_bytes())==row['sha256'],path
    images,durations=gif_frames(frames,duration)
    with Image.open(path) as actual:
        assert list(actual.size)==row['size'] and actual.info['loop']==0,path
        assert actual.n_frames==row['frames']==len(images),path
        assert row['durations_ms']==durations,path
        for i,im in enumerate(images):
            actual.seek(i)
            assert actual.info['duration']==durations[i],(path,i)
            pixels=actual.convert('RGB').tobytes()
            assert pixels==im.convert('RGB').tobytes() and sha(pixels)==row['frame_pixel_sha256'][i],(path,i)
