"""Bounded source-layout studies on a wide viewport; not a redesign or an emulator."""
from PIL import Image, ImageDraw

from ui_reference import Study, asset, manifest, S, make_board, PALETTE
from ui_supplement import local_terrain, minimap, icon_pages, npc_catalogs, strips, weather_maps

W,H=640,360
L,K,M,N=(W-310)//2,(H-200)//2,310,200
CELL=28


def window(title,width=310):
    a=Study(W,H);a.window=(W//2-width//2,K,width,N)
    a.frame(*a.window,title)
    return a


def softkeys(a,left='Chọn',middle=None,right='Đóng'):
    # EJ.a: pointer branch, no per-command coordinate override.
    for text,x in [(left,1),(middle,W//2-35),(right,W-71)]:
        if text:a.button(text,x,H-26)


def details(a,template,equipped=False,instance=None,scroll=0):
    # BS.aG/N/M: equipment t=4 is an explicit exception to the right pane.
    L,K,M,N=a.window
    x,y,w,h=(L+33,K+87,M-67,75) if equipped else (L+175,K+33,M-179,138)
    a.rect(x-2,y-2,w+5,h+5,0);a.rect(x-1,y-1,w+2,h+2,outline=13606712)
    a.rect(x,y,w,h,PALETTE['panel'])
    from ui_item_details import paint_details
    paint_details(a,x,y,w,h,template,instance,scroll)


def grid(a,icons,selected=0,rows=5,dy=32,instances=None,tick=208):
    L,K,M,N=a.window
    x,y=L+3,K+dy
    a.rect(x-1,y-1,6*CELL+3,rows*CELL+3,6425)
    for i in range(rows*6):
        icon,count=icons[i] if i<len(icons) else (None,None)
        instance=(instances or {}).get(i,{})
        a.cell(x+i%6*CELL,y+i//6*CELL,icon,count,i==selected,size=CELL,
               enhancement=instance.get('enhancement',0),locked=instance.get('locked',False),tick=tick)


def bag(selected=0,tick=208):
    a=window('Hành trang',175);L,K,M,N=a.window
    grid(a,[(155,None),(959,15),(958,8),(953,5),(188,3),(187,None),(494,None)],selected,
         instances={0:manifest()['item_detail_fixture']},tick=tick)
    a.text('Xu: 12.500',L+6,K+N-26);a.text('Yên: 0',L+M-6,K+N-26,anchor='right')
    a.text('Lượng: 0',W//2,K+N-14,'yellow',anchor='center')
    softkeys(a);return a.im


def equipment(scroll=0,tick=208):
    a=window('Trang bị',175);L,K,M,N=a.window;size=CELL-2
    labels=[['nón'],['áo'],['găng','tay'],['quần'],['giày']]
    labels2=[['vũ','khí'],['vòng','cổ'],['nhẫn'],['bội'],['bùa']]
    for side in range(2):
        x=L+5 if side==0 else L+M-size-4
        for i in range(5):
            y=K+36+i*size;a.rect(x,y,size-1,size-1,0)
            icon=155 if side==1 and i==0 else (187 if side==0 and i==3 else None)
            if icon:
                instance=manifest()['item_detail_fixture'] if side==1 and i==0 else {}
                a.item(x-2,y-2,icon,instance.get('enhancement',0),tick,instance.get('locked',False),padding=1)
            else:
                lines=(labels if side==0 else labels2)[i]
                for j,line in enumerate(lines):a.text(line,x+size//2,y+3+j*9,anchor='center')
    for i in range(6):a.rect(L+5+i*28,K+166,25,25,0)
    # Source preview center: e -25 (wide), with the selected-item panel beneath it.
    a.body(W//2,H//2-25)
    details(a,94,True,manifest()['item_detail_fixture'],scroll);a.rect(L+M-size-5,K+35,size,size,outline=0xffffff)
    softkeys(a);return a.im


def quests():
    a=window('Chính tuyến',175);L,K,M,N=a.window
    a.lines(['Nhiệm vụ chào làng','Nói chuyện với Kiriko 1/1','Nói chuyện với Tabemono 1/1'],L+10,K+32,'green')
    a.text('Gặp Tajima báo cáo',L+10,K+68,'yellow')
    a.lines(['Hãy trở về làng để báo cáo.'],L+10,K+92)
    softkeys(a);return a.im


def menu(entries,selected=0,npc_id=None):
    a=Study(W,H)
    if npc_id is not None:
        a.npc(npc_id,W//2,200);a.text('Tajima',W//2,205,'yellow',anchor='center')
    x=max(1,(W-len(entries)*60)//2);y=H-60-25-3
    for i,text in enumerate(entries):
        a.java('hd-btnlBig1' if i==selected else 'hd-btnlBig0',x+i*60+1,y+1)
        words=text.split();lines=[];line=''
        for word in words:
            candidate=(line+' '+word).strip()
            if a.text_width(candidate)>52 and line:lines.append(line);line=word
            else:line=candidate
        lines.append(line)
        for j,line in enumerate(lines):a.text(line,x+i*60+28,y+(60-len(lines)*14)//2+1+j*14,'yellow',anchor='center')
    return a.im


def shop(storage=False,selected=0,tick=208):
    a=window('Rương đồ' if storage else 'Dược phẩm')
    grid(a,[(155,None),(188,18),(189,4),(187,None)] if storage else [(959,None),(958,None),(953,None)],1 if storage else selected,
         instances={0:manifest()['item_detail_fixture']} if storage else None,tick=tick)
    details(a,0 if storage else [13,18,23][selected])
    if storage:a.text('Xu trong rương: 20.000',W//2,K+N-18,anchor='center')
    else:
        a.text('Xu: 12.500',L+6,K+N-26);a.text('Lượng: 0',W//2,K+N-14,'yellow',anchor='center')
    softkeys(a,'Lấy ra' if storage else 'Mua');return a.im


def skills():
    a=window('Kỹ năng',175);L,K,M,N=a.window;a.text('Điểm kỹ năng',L+10,K+32);a.text('5',L+M-10,K+32,anchor='right')
    a.rect(L+4,K+44,M-7,CELL+3,0);a.rect(L+5,K+45,M-10,CELL,outline=0xbb6611)
    for i,icon in enumerate([319,601,320,602,321]):
        im=asset('icon/'+str(icon));a.paste(im,L+5+i*30+14-im.width/S/2,K+45+14-im.height/S/2)
    a.rect(L+7,K+47,24,24,outline=0xffffff)
    a.rect(L+5,K+48+CELL,M-10,N-64-CELL,outline=PALETTE['gold'])
    a.text('Hiyoko',L+18,K+81,'yellow')
    softkeys(a);return a.im


def attributes():
    a=window('Tiềm năng',175);L,K,M,N=a.window;a.text('Điểm tiềm năng',L+10,K+33);a.text('10',L+M-10,K+33,anchor='right')
    step=(N-80)//5
    for i,(t,v) in enumerate([('Sức mạnh','25'),('Thân pháp','10'),('Thể lực','20'),('Chakra','10')]):
        y=K+52+i*(step+4)
        a.rect(L+5,y,M-10,step,PALETTE['inner'] if i==0 else None,0xffffff if i==0 else PALETTE['gold'])
        a.text(t,L+10,y+(step-10)//2);a.text(v,L+M-10,y+(step-10)//2,anchor='right')
    softkeys(a,'Tăng');return a.im


def enhancement(tick=208,stones=(0,0,0),preview=False,scroll=0,balance=12500):
    from ui_item_details import preview_item, upgrade_quote
    a=window('Nâng cấp');y=K+31
    a.cell(L+45,y,155,size=28,selected=not preview,enhancement=2,tick=tick,locked=True,selection_glow=False);a.text('(+2)',L+40,y+9,'yellow',anchor='right')
    a.cell(L+100,y,155,size=28,selected=preview,enhancement=3,tick=tick,locked=True,selection_glow=False);a.text('(+3)',L+138,y+9,'yellow')
    # Same icon 942, native1 variant; DP.g=3 centers the transparent arrow.
    im=asset('pc1/upgrade-arrow').resize((18,21),Image.Resampling.NEAREST);a.paste(im,L+88-im.width//S//2,K+47-im.height//S//2)
    # BS.b material branch: black grid; unlocked stones get fill12083 before the icon.
    grid(a,[],selected=-1,rows=3,dy=62)
    for i,stone in enumerate(stones):
        x=L+3+i%6*28;sy=K+62+i//6*28
        a.rect(x+1,sy+1,27,27,12083)
        item=next(r for r in manifest()['items'] if int(r['id'])==stone and int(r['type'])==26)
        im=asset('icon/'+item['icon']);a.paste(im,x+14-im.width//S//2,sy+14-im.height//S//2)
    percent,cost=upgrade_quote(stones)
    for text,py,color in [(f'- Cần: {cost:,} yên'.replace(',','.'),151,'red' if cost>balance else 'yellow'),
                          ('- Cần: 0 lượng',163,'yellow'),(f'- Xác xuất thành công: {percent}%',175,'yellow')]:
        a.text(text,L+3,K+py,color)
    details(a,94,instance=preview_item() if preview else manifest()['item_detail_fixture'],scroll=scroll)
    softkeys(a,'Nâng cấp');return a.im


def quantity():
    a=Study(W,H);a.frame(40,H-77-26,W-80,69,'')
    a.text('Nhập số lượng',W//2,H-96,title=True,anchor='center')
    a.field(50,H-22-43,W-100,'5',True)
    a.button('Đóng',W//2-160,H-26);a.button('Đồng ý',W//2-35,H-26,True)
    return a.im


def confirm():
    a=Study(W,H);a.frame(30,H-80-38,W-60,80,'')
    a.text('Bạn có muốn mua vật phẩm?',W//2,H-84,title=True,anchor='center')
    a.button('Đồng ý',W//2-80,H-26,True);a.button('Không',W//2+10,H-26)
    return a.im


def area_map():
    a=Study(W,H);im=local_terrain();x=(W-im.width//S)//2;y=(H-20-im.height//S)//2
    a.paste(im,x,y)
    for dx,dy,c in [(25,20,'yellow'),(60,18,'red'),(90,15,'#aaaaaa')]:a.rect(x+dx-1,y+dy-1,3,3,c)
    a.text('Làng Tone',10,H-17);softkeys(a,None,'Đổi');return a.im


def world_map():
    a=Study(W,H);im=asset('java/wm');w,h=im.size
    # DH initializes horizontal extent from wm height in this local JAR (quirk retained).
    x=(W-h)//2+10;y=(H-h)//2+10
    a.paste(im.resize((w*S,h*S),Image.Resampling.NEAREST),x,y);a.java('u-x',x+59-8,y+79-8)
    softkeys(a,None,'Chuyển đến');return a.im


def login(select=False):
    a=Study(W,H)
    if select:
        width,gap,height=74,25,110;x=(W-3*width)//2-20;y=H//2-height//2
        for i,name in enumerate(['Mẫu Kiếm','Mẫu Cung','']):
            a.frame(x+i*(width+gap),y,width,height,'');a.rect(x+i*(width+gap)+1,y+1,width-2,height-2,PALETTE['selected'] if i==0 else PALETTE['panel'])
            if name:
                a.body(x+i*(width+gap)+width//2,y+height//2-5)
                a.text(name,x+i*(width+gap)+width//2,y+height//2+5,title=True,anchor='center')
                a.text('Cấp: 20',x+i*(width+gap)+width//2,y+height//2+22,anchor='center')
                a.text('Kiếm' if i==0 else 'Cung',x+i*(width+gap)+width//2,y+height//2+34,anchor='center')
        a.button('Chọn',W//2-35,H-26,True);a.button('Thoát',W//2+88,H-26)
    else:
        a.frame(W//2-85,H//2-42,170,90,'')
        a.field(W//2-77,H//2-27,155,'Tài khoản',True);a.field(W//2-77,H//2+8,155,'********')
        softkeys(a,'Q.Mật Khẩu','Đăng nhập','Thoát')
    return a.im


def hud():
    a=Study(W,H);a.im.alpha_composite(asset('map').crop((900,0,2820,1008)),(0,0));a.body(280,216)
    # BS.a/al/i: source wide-pointer bars and skill coordinates, without redesigning them.
    a.rect(0,0,W-61,3,-10585344&0xffffff);a.rect(0,0,267,3,-10427136&0xffffff)
    a.rect(0,0,W-61,1,-9756672&0xffffff);a.rect(0,3,W-61,1,-9756672&0xffffff)
    for i in range(10):a.rect(i*(W-61)//10-1,0,1,3,-9756672&0xffffff)
    a.java('hd-transparent',51,10);a.rect(52,10,70,9,0xe50014)
    a.java('hd-transparent',24,23);a.rect(52,26,43,7,0x0055e5);a.java('hd-topbar',0,3)
    a.text('860',63,11,number=True);a.text('240',63,25,number=True)
    a.text('90',25,11,title=True,anchor='center');a.text('46.20%',25,23,anchor='center')
    a.java('hd-menu',W-135,6);a.java('hd-chat',W-97,5)
    a.paste(minimap(),W-60,0);a.java('hd-mapborder',W-61,0)
    a.paste(asset('icon/953'),7,43);a.text('0:24',16,66,anchor='center')
    a.text('Gặp Tajima báo cáo',3,77);a.rect(3,92,5,5,0x00ff00,0)
    a.text('Nấm độc lv20: 180/240',15,89)
    entries=manifest()['hud_skills']
    assert len(entries)==5 and all(int(r['class'])==1 and int(r['type'])==1 for r in entries), 'HUD specimen requires five Sword attacks'
    for i,row in enumerate(entries):
        icon=int(row['icon'])
        x=258+i*30;a.java('hd-skill',x-1,329)
        im=asset('icon/'+str(icon));a.paste(im,x+12-im.width/S/2,342-im.height/S/2)
        if i==1:a.rect(x+3,339,18,12,0x333333)
        if i==3:a.rect(x-1,329,26,26,outline=0xff0000)
    return a.im


def chat():
    a=Study(W,H);a.field(16,H-59,W-32,'Xin chào!',True)
    a.button('Chat',1,H-25,True);a.button('Đóng',W-53,H-25)
    return a.im


def death_loot(loot=False):
    if not loot:return menu(['Đứng nhìn','Quay về','Hồi sinh tại chỗ (1 lượng)'])
    a=Study(W,H);a.body(280,216)
    for x,icon in [(340,188),(380,155)]:
        im=asset('icon/'+str(icon));a.paste(im,x-im.width/S/2,216-im.height/S)
    im=asset('pc1/loot-focus').resize((27,18),Image.Resampling.NEAREST);a.paste(im,340-im.width//S//2,196-im.height//S//2)
    return a.im


def render():
    specs=[
        ('01-hud','01  HUD — thanh trên và kỹ năng ngang',hud,['BS.a/al/i: nhánh pointer rộng; HP/MP góc trên, năm ô skill ngang theo tọa độ nguồn.', 'Năm chiêu tấn công Kiếm type1 (ID1/3/5/7/9), mẫu Lv90; không đưa nội tại vào thanh chiêu.', 'Chỉ dựng lớp HUD, không pad di chuyển. Camera/chỉ số/target/status là fixture; chưa capture PC2.1.9.']),
        ('02-inventory-equipment','02  Hành trang — nhánh nguồn rộng',bag,['P→W→b: Hành trang mở trực tiếp giữ 175×200; grid 6×5 ô 28. Món đầu +2 đã khóa, viền theo instance; tiền/stack là mẫu.', 'Bất nhất bản local: aG tính width âm ở nhánh này. Không bịa panel phải hoạt động; xem README.']),
        ('02-equipped','02b  Trang bị — ngoại lệ trong nguồn',equipment,['BS.j/aG t=4: thông tin nằm giữa, bên dưới preview; không tự chuyển nó sang phải.', 'Vũ khí +2 dùng chung hàm vẽ item, padding1; rig chưa mô phỏng animation/lớp gear.']),
        ('03-npc-quests','03  NPC — menu dịch vụ',lambda:menu([r[0] for r in next(n for n in manifest()['npcs'] if int(n['id'])==12)['menus']],npc_id=12),['EH: part NPC Tajima; DI: thẻ 60×60 ở đáy viewport; nhãn cấp đầu đọc từ SQL.', 'DI.a xóa CO khi mở menu: không ghép bubble và menu thành một trạng thái giả. Vị trí NPC là fixture.']),
        ('03-quest-log','03b  Chính tuyến',quests,['BS.L: các dòng tên/tiến độ trong vùng cuộn; không tự thêm panel nhiệm vụ bên phải.']),
        ('04-shop-storage','04  Cửa hàng',shop,['BS.a(String[],AO[]): grid và khung chung; thông tin món đi qua aG/N/M.', 'Không tự thêm giá, chỉ số hoặc nút xử lý chưa có dữ liệu.']),
        ('04-storage','04b  Rương đồ',lambda:shop(True),['BS.B + item grid; aG dùng lại vùng phải, tiền rương ở gần đáy; món đầu +2 đã khóa có viền chạy.']),
        ('05-skills-attributes','05  Kỹ năng',skills,['BS.n: dải icon trên, vùng mô tả dưới. Không biến mô tả thành panel bên phải.', 'Tên chiêu dùng tên nguồn; không tự điền MP/CD hoặc option nếu chưa bind dữ liệu.']),
        ('05-attributes','05b  Tiềm năng',attributes,['BS.E: hàng cao (N−80)/5, cách bốn pixel; đây là hệ tiềm năng NSO và số mẫu.']),
        ('06-enhancement','06  Nâng cấp — chọn món hiện tại',enhancement,['BS.b/M: +2 → +3; viền đang chạy ở cả hai ô, panel phải đang chọn +2.', 'Ba đá cấp 1: 3×1 / 132 → 2%; cần 3.960 yên và 0 lượng theo nhánh thường.', 'Thông số instance là fixture; bảng nâng cấp gốc server. Chưa mô phỏng giao dịch hoặc RNG.']),
        ('06-preview','06b  Nâng cấp — chọn ô xem trước',lambda:enhancement(preview=True),['Cùng món, chọn ô +3: panel phải đổi tên, sao và option theo AO.nameAO_a.', 'Preview không tiêu đá, khóa đồ hoặc ghi kết quả. Giá trị option mẫu không phải item roll thật.']),
        ('06-attributes','06c  Nâng cấp — cuộn thuộc tính hiện tại',lambda:enhancement(scroll=72),['Cuộn panel phải 72 px để xem thuộc tính Hỏa, tấn công, chính xác và kích ẩn.', 'Giữ vùng clip aG; không tự nới panel hoặc thêm scrollbar không có trong nhánh này.']),
        ('06-preview-attributes','06d  Nâng cấp — thuộc tính xem trước',lambda:enhancement(preview=True,scroll=72),['Option +3 tính từ bản +2: ID8 +10, ID10 +5, ID21 +150; ID0 giữ nguyên theo AO.', 'Mẫu chỉ minh họa cách trình bày của bản local; không là thông số cường hóa Huyền Lộ.']),
        ('06-empty','06e  Nâng cấp — chưa đặt đá',lambda:enhancement(stones=()),['Món vẫn ở ô nâng cấp và vẫn có viền; đá trống → tỷ lệ 0%, chi phí vẫn hiện theo cấp.']),
        ('06-capped','06f  Nâng cấp — đủ đá tới trần tỷ lệ',lambda:enhancement(stones=(2,)*6),['Sáu đá cấp 3: 6×16 / 132 → 72%, chặn tại MAX_PERCENT[2] =70%.', 'Cùng giá 3.960 yên; không tự hiển thị 100% vì đã thêm nhiều đá.']),
        ('06-insufficient','06g  Nâng cấp — thiếu tiền',lambda:enhancement(stones=(2,)*6,balance=100),['Cùng 70%, chỉ có 100 tiền mẫu: dòng cần 3.960 yên chuyển đỏ theo điều kiện nguồn.', 'Không giả kết quả bấm nút hoặc thông báo máy chủ.']),
        ('02-equipped-scroll','02c  Trang bị — cuộn thông tin',lambda:equipment(scroll=72),['Ngoại lệ t4 giữ thông tin dưới hình nhân vật; cuộn để xem option, không chuyển pane sang phải.', 'Fixture dùng chung với nâng cấp; lớp clip giữ nguyên 108×75.']),
        ('07-map-destinations','07  Bản đồ thế giới',world_map,['DH dùng wm Java và điểm Tone (59,79); giữ quirk lấy chiều cao để tính r của bản local.', 'Chưa tái hiện toàn bộ node/route. Không ghép artwork PC2.1.9 vào logic Java.']),
        ('07-local-map','07b  Bản đồ khu',area_map,['DQ/DH: matrix22 + mini_2, world/12; địa hình căn giữa, marker là vị trí mẫu.']),
        ('08-login-characters','08  Đăng nhập',login,['DG: khung 170×90; hai input rộng155; dùng T=22/V=26 của nhánh rộng.', 'Nền/logo bỏ trống khi chưa chọn đủ nguồn. Không tự thêm panel hướng dẫn cạnh phải.']),
        ('08-character-select','08b  Chọn nhân vật',lambda:login(True),['BN: ba card 74×110, gap25; thông tin nằm trong card ở nhánh pointer rộng.', 'Hai card dùng cùng rig/cấp mẫu, ô thứ ba trống. Không có tài khoản thật.']),
        ('09-menu-settings','09  Menu — cơ chế thẻ cuộn',lambda:menu(['Bản thân','MenuAuto','Auto Lật Hình','Tổng hợp']),['DI dùng thẻ60×60 theo hàng, không chia lưới tùy ý. Menu này là một đoạn danh sách local.', 'MenuAuto/Auto Lật Hình thuộc bản mod; không là yêu cầu Huyền Lộ.']),
        ('10-modals','10  Nhập số lượng',quantity,['EB: x40 / width W−80; input x50 / width W−100; nút theo tọa độ command.', 'Giữ input rộng thực tế của nguồn, không đổi thành hộp giữa màn tùy ý.']),
        ('10-confirm','10b  Xác nhận',confirm,['DL: x30 / width W−60, cao80; nút ở đáy theo nhánh hai command. Câu hỏi là fixture.']),
        ('10-item-tooltip','10c  Chọn món khác — Bình MP',lambda:shop(selected=1),['Cùng shop rộng, đổi từ template13 sang18: panel phải đổi nội dung theo món.', 'Đối chiếu nhánh đã đọc được; không che giấu lỗi chiều rộng của hành trang local.']),
        ('10-food-details','10d  Chọn món khác — Cơm nắm',lambda:shop(selected=2),['Template23 và mô tả từ SQL; giữ tên NSO, không đổi Food của Huyền Lộ.']),
        ('11-chat-zones','11  Chat input',chat,['BL/DA: ô nhập x16, rộng W−32; y là state được caller đặt.', 'Chỉ dựng input đã xác minh; chưa dựng lại lịch sử/kênh chat hoặc bảng khu thành panel mới.']),
        ('12-death-loot','12  Menu kiệt sức',death_loot,['DI + chuỗi nguồn: Đứng nhìn / Quay về / Hồi sinh tại chỗ (1 lượng). Không dựng physics chết.']),
        ('12-ground-items','12b  Đồ rơi',lambda:death_loot(True),['BS: icon neo center-bottom (anchor33); marker988 dùng biến thể PC native1 có nền trong suốt.', 'Vị trí actor/đồ là fixture. CH là sprite phản hồi, không phải icon đồ rơi.']),
    ]
    outputs={key+'.png':make_board(title,[builder()],notes) for key,title,builder,notes in specs}
    outputs.update(npc_catalogs());outputs.update(icon_pages(manifest()['items'],'items','Vật phẩm demo — tên gốc SQL'))
    outputs.update(icon_pages(manifest()['statuses'],'statuses','Trạng thái — tên gốc SQL'))
    outputs.update(strips());outputs.update(weather_maps());return outputs
