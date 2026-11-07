"""The exercised BS.M item-detail rows and normal weapon-upgrade calculation."""
from copy import deepcopy
from PIL import Image

from ui_reference import Study, asset, manifest, S


def preview_item():
    row=deepcopy(manifest()['item_detail_fixture']);row['enhancement']+=1
    for option in row['options']:
        option['value']+={0:0,8:10,10:5,21:150}[option['id']]
    return row


def wrap(text,width,bold=False):
    lines=[];line=''
    for word in text.split():
        candidate=(line+' '+word).strip()
        if line and Study.text_width(candidate,'tahoma_7b' if bold else 'tahoma_7')>width:
            lines.append(line);line=word
        else:line=candidate
    if line:lines.append(line)
    return lines


def detail_rows(template,width,instance=None):
    row=next(r for r in manifest()['items'] if int(r['id'])==template)
    instance=instance or {};level=instance.get('enhancement',0);result=[]
    # AU appends the ID in this mod; keep it when examining the full equipment detail.
    name=row['name']+(f'({template})' if instance else '')+(f' +{level}' if level else '')
    color='blue' if 0<level<4 else 'white'
    result.extend(('text',s,color,True) for s in wrap(name,width-20,True))
    if instance:result.append(('stars',level,None,False))
    result.append(('text','Đã khóa' if instance.get('locked',False) else 'Không khóa','white',False))
    if int(row['type'])<=15 and int(row['level'])>=10 and level==0:
        result.append(('text','Chưa nâng cấp','white',False))
    if row.get('gender') in ('0','1'):
        result.append(('text','Nữ' if row['gender']=='0' else 'Nam','white',False))
    text='Yêu cầu: trình độ cấp '+row['level']
    result.extend(('text',s,'red' if int(row['level'])>instance.get('player_level',90) else 'white',False) for s in wrap(text,width-20))
    if row['description']:
        result.extend(('text',s,'white',False) for s in wrap(row['description'],width-20))
    if instance.get('system'):
        result.append(('text','Thuộc tính: '+['','Hỏa','Thủy','Phong'][instance['system']],'blue1',False))
    hidden=False
    for option in instance.get('options',[]):
        if option['type']==2 and not hidden:
            hidden=True
            text='Kích ẩn: Vũ khí('+['','Hỏa','Thủy','Phong'][instance['system']]+')'
            result.extend(('text',s,'white',False) for s in wrap(text,width-20))
        color='blue1' if option['type']==0 else 'green'
        text=option['text'].replace('#',str(option['value']))
        result.extend(('text',s,color,False) for s in wrap(text,width-20))
    return result


def paint_details(a,x,y,w,h,template,instance=None,scroll=0):
    rows=detail_rows(template,w,instance);pane=Study(w,h)
    # Clip the content using the actual right-pane bounds; AY scroll is a fixture offset.
    pane.rect(0,0,w,h,6562304)
    for i,(kind,text,color,bold) in enumerate(rows):
        py=3+i*12-scroll
        if kind=='stars':
            assert text in (2,3), 'Only the two source star branches used by this specimen'
            for n in range(text//2+1):
                im=asset('pc1/star-full').resize((21,21),Image.Resampling.NEAREST)
                pane.paste(im,12+n*10-im.width//S//2,py+5-im.height//S//2)
            if text==3:
                im=asset('pc1/star-half').resize((21,21),Image.Resampling.NEAREST)
                pane.paste(im,12+(text//2+1)*10-im.width//S//2,py+5-im.height//S//2)
        else:pane.text(text,8,py,color,bold=bold)
    a.paste(pane.im,x,y)
    return rows


def upgrade_quote(stones,level=2):
    assert 0<=level<16 and len(stones)<=18
    tables=manifest()['enhancement_tables']
    assert all(isinstance(i,int) and 0<=i<len(tables['UP_CRYSTAL']) for i in stones)
    power=sum(tables['UP_CRYSTAL'][i] for i in stones)
    return min(power*100//tables['UP_WEAPON'][level],tables['MAX_PERCENT'][level]),tables['COIN_UP_WEAPON'][level]
