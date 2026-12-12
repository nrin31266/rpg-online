"""Approved Thanh Truc modules. One current generator; shared Forest helpers read-only."""
import importlib.util
from pathlib import Path
from PIL import Image, ImageDraw
ROOT=Path(__file__).resolve().parents[3]
spec=importlib.util.spec_from_file_location('academy_forest_pixel',ROOT/'art-source/maps/van-khe-thon/draw.py')
base=importlib.util.module_from_spec(spec);spec.loader.exec_module(base)
P=base.P
Pixel=base.Pixel
SOURCE_INPUTS=['art-source/maps/van-khe-thon/draw.py'] + [f'art/maps/van-khe-thon/sprites/terrain/lower_cap_{suffix}.png' for suffix in ['left','0','1','2','right']]


def plaque(w,h,lines):return base.plaque(w,h,lines)

def wall():
    q=Pixel(72,144);q.rect((0,0,23,47),'timber_deep');q.rect((2,2,21,44),'wood_faded')
    for x in range(3,22,3):
        q.rect((x,3,x+1,43),'timber_light');q.rect((x+1,3,x+1,43),'timber')
        for y in [14,30]:q.line([(x,y),(x+1,y-1)],'wood_core')
    for y in [0,44]:q.rect((0,y,23,y+2),'timber_dark');q.line([(0,y),(23,y)],'timber_tip')
    return q.export()

def window():
    q=Pixel(144,108);q.rect((0,0,47,35),'timber_deep');q.rect((2,3,45,32),'linen_dark');q.rect((3,4,44,30),'linen')
    for x in range(5,45,5):q.rect((x,4,x+1,30),'timber');q.line([(x,4),(x,30)],'timber_tip')
    for y in [12,22]:q.rect((3,y,44,y+1),'timber_dark');q.line([(3,y),(44,y)],'timber_light')
    q.rect((0,0,47,2),'timber');q.line([(1,0),(46,0)],'timber_tip');q.rect((0,33,47,35),'wood_core')
    return q.export()

def door():
    q=Pixel(144,192);q.rect((0,0,47,63),'timber_deep');q.rect((3,3,44,63),'leaf_ink');q.rect((5,4,42,62),'wood_core')
    for x in [7,15,24,33,41]:q.line([(x,5),(x,61)],'timber_deep')
    for x in [4,42]:q.rect((x,2,x+2,62),'timber');q.line([(x,3),(x,61)],'timber_light')
    for y in [5,36,58]:q.rect((5,y,42,y+1),'timber_light')
    for x in [8,27]:
        for xx in range(x,x+12,3):q.rect((xx,8,xx+1,25),'linen_dark')
    q.rect((21,39,22,42),'iron');q.rect((26,39,27,42),'iron');q.rect((0,60,47,63),'stone_dark');q.line([(0,60),(47,60)],'stone_light')
    return q.export()

def crossbeam():
    q=Pixel(288,60);q.poly([(0,0),(95,0),(93,8),(84,17),(12,17),(3,8)],'timber_deep')
    q.rect((3,1,92,7),'timber');q.line([(3,1),(92,1)],'timber_tip');q.rect((11,8,84,13),'timber_light')
    for x in [16,36,56,76]:q.poly([(x,7),(x+2,7),(x+2,12),(x+7,15),(x+9,15),(x+9,17),(x+5,17),(x,13)],'wood_core')
    return q.export()

def banner():
    q=Pixel(72,216);q.rect((10,6,12,71),'timber_dark');q.line([(10,6),(10,69)],'timber_tip');q.rect((1,8,22,10),'timber')
    q.poly([(3,10),(20,10),(20,51),(12,56),(3,51)],'leaf_ink');q.poly([(4,11),(19,11),(19,49),(12,53),(4,49)],'herb');q.rect((6,12,7,48),'herb_light')
    q.rect((10,16,11,42),'linen');q.rect((14,21,15,36),'linen_dark');q.poly([(11,22),(16,18),(18,17),(16,23),(11,26)],'linen_light')
    q.poly([(10,29),(5,25),(4,23),(8,24),(11,27)],'linen_light');q.rect((5,68,18,71),'stone_dark')
    return q.export()

def rack(kind):
    q=Pixel(144,144);q.rect((3,42,44,46),'timber_deep');q.rect((5,42,42,43),'timber_light')
    for x in [6,40]:q.rect((x,13,x+2,43),'wood_core');q.line([(x,14),(x,42)],'timber_light')
    for y in [18,34]:q.rect((4,y,43,y+2),'timber');q.line([(4,y),(43,y)],'timber_tip')
    if kind=='sword':
        for x in [13,24,35]:
            q.poly([(x,4),(x-2,8),(x-1,29),(x,32),(x+1,29),(x+2,8)],'iron_dark');q.line([(x,6),(x,28)],'iron_light')
            q.rect((x-4,30,x+4,31),'timber_tip');q.rect((x-1,32,x+1,39),'timber_dark');q.rect((x-1,39,x+1,40),'iron')
    else:
        for x in [13,25,36]:
            q.line([(x,5),(x-4,10),(x-6,18),(x-4,28),(x,36)],'timber_tip',2)
            q.line([(x,5),(x+1,20),(x,36)],'linen');q.rect((x-6,16,x-4,22),'wood_core')
    return q.export()

def supply():
    q=Pixel(180,144)
    for x in [3,52]:q.rect((x,4,x+3,45),'timber_deep');q.line([(x+1,4),(x+1,44)],'timber_light')
    for y in [5,24,43]:q.rect((2,y,57,y+3),'timber');q.line([(2,y),(57,y)],'timber_tip')
    for x in [9,26,42]:
        q.rect((x,13,x+12,23),'linen_dark');q.rect((x+1,11,x+11,20),'linen');q.line([(x+2,11),(x+10,11)],'linen_light');q.rect((x+5,12,x+6,21),'wood_warm')
        q.rect((x+2,33,x+11,42),'herb');q.line([(x+2,33),(x+10,33)],'herb_light')
    return q.export()

def drum():
    q=Pixel(108,108);q.poly([(8,4),(27,4),(32,10),(32,26),(27,31),(8,31),(3,26),(3,10)],'timber_deep')
    q.rect((7,9,28,27),'wood_warm');q.rect((7,11,28,13),'timber_light');q.rect((7,22,28,24),'timber_light')
    q.poly([(7,4),(28,4),(31,8),(27,12),(8,12),(4,8)],'linen');q.line([(8,5),(27,5)],'linen_light')
    q.rect((5,30,9,35),'wood_core');q.rect((26,30,30,35),'wood_core');q.line([(27,9),(32,1)],'timber_tip',2)
    return q.export()

def crest():
    q=Pixel(216,108);q.poly([(0,32),(36,0),(71,32)],'timber_deep');q.poly([(6,29),(36,4),(65,29)],'timber_light')
    q.rect((30,13,32,30),'herb');q.rect((38,11,40,29),'herb');q.poly([(32,18),(24,13),(21,12),(26,20),(32,22)],'herb_light');q.poly([(40,16),(48,10),(52,8),(48,17),(40,22)],'herb_light')
    return q.export()

def fence():
    q=Pixel(216,108)
    for x in [3,13,23,33,43,53,63]:
        q.poly([(x,34),(x+3,34),(x+3,5),(x+1,2),(x,5)],'leaf_ink');q.rect((x+1,6,x+2,32),'leaf');q.line([(x,15),(x+3,15)],'leaf_tip')
    for y in [13,25]:q.rect((0,y,71,y+2),'leaf_deep');q.line([(0,y),(71,y)],'leaf')
    return q.export()

def bamboo(kind='tall',depth='near'):
    w,h=(540,864) if kind in ('tall','lean') else (540,576) if kind=='dense' else (432,432)
    q=Pixel(w,h);H=h//3;W=w//3
    colors=(['far_ink','grove_dark','grove','grove_light'] if depth=='far' else
            ['leaf_ink','leaf_deep','leaf','leaf_light'] if depth=='mid' else
            ['leaf_ink','leaf_dark','leaf_light','leaf_tip'])
    stems={'tall':[(22,260,2),(49,212,-3),(80,271,4),(108,239,-4),(143,253,2)],
           'lean':[(28,223,12),(60,262,16),(101,243,11),(145,207,7)],
           'dense':[(17,147,-2),(37,174,3),(61,154,-4),(84,180,4),(105,143,0),(132,168,-3),(157,148,4)],
           'low':[(16,102,-4),(45,126,3),(74,100,-5),(108,120,2)]}[kind]
    for i,(base,height,lean) in enumerate(stems):
        top=H-3-height
        def stemx(y):return base+round(lean*(H-3-y)/height)
        q.poly([(base-2,H-1),(base+3,H-1),(base+lean+2,top),(base+lean-1,top)],colors[0])
        q.poly([(base,H-2),(base+1,H-2),(base+lean+1,top+2),(base+lean,top+2)],colors[2])
        for j,y in enumerate(range(top+10,H-12,27)):
            x=stemx(y);q.line([(x-2,y),(x+3,y)],colors[3]);q.line([(x-1,y+2),(x+3,y+2)],colors[1])
            if y>H-45:continue
            # Unequal paired sprays; leaf blades retain bamboo's long narrow silhouette.
            for side in [-1,1]:
                if (i+j)%3==0 and side==-1:continue
                reach=14+((i*2+j+(side==1))%4)*3
                end=(max(2,min(W-4,x+side*reach)),y-8-(j%3)*2)
                q.line([(x,y),(x+side*7,y-5),end],colors[1],2)
                for k in range(1,4):
                    a=x+side*(4+k*3);b=y-3-k*2
                    q.poly([(a,b),(a+side*3,b-9),(a+side*7,b-17),(a+side*6,b-7),(a+side*2,b+1)],colors[0])
                    q.poly([(a+side,b-1),(a+side*4,b-10),(a+side*6,b-14),(a+side*4,b-4)],colors[2])
                    if depth!='far' and k==2:q.line([(a+side*2,b-3),(a+side*4,b-8)],colors[3])
                    if k%2==0:
                        q.poly([(a,b),(a+side*9,b+2),(a+side*15,b+9),(a+side*8,b+7)],colors[1])
                        q.line([(a+side*3,b+2),(a+side*11,b+6)],colors[2])
        if depth!='far':
            q.poly([(base-5,H-1),(base-3,H-7),(base,H-4),(base+3,H-8),(base+7,H-1)],colors[1])
    return q.export()

def ridge(kind):
    q=Pixel(2016,648);W=672;H=216
    profiles=[[(0,140),(32,128),(55,110),(86,113),(119,74),(143,81),(177,39),(202,60),(225,56),(252,98),(283,109),(312,95),(339,73),(366,86),(398,42),(426,50),(451,83),(482,97),(508,92),(547,129),(578,132),(611,114),(642,136),(671,141)],
              [(0,152),(36,117),(71,120),(105,90),(133,101),(163,68),(188,72),(212,101),(245,113),(273,96),(300,108),(329,137),(362,123),(395,113),(428,118),(462,89),(485,87),(513,122),(544,133),(572,115),(607,127),(642,143),(671,152)]]
    points=profiles[kind];q.poly(points+[(671,H-1),(0,H-1)],'far_light' if kind==0 else 'far')
    for a,b,c in [(119,177,225),(339,398,451),(36,105,163)] if kind==0 else [(105,163,212),(428,485,544)]:
        q.poly([(a,150),(b,points[min(range(len(points)),key=lambda i:abs(points[i][0]-b))][1]),(b+12,136),(c,173)],'far' if kind==0 else 'far_dark')
    # Long quiet foothill bands, not high-frequency texture.
    q.poly([(0,175),(94,162),(163,177),(250,151),(347,175),(440,158),(556,181),(671,168),(671,215),(0,215)],'far' if kind==0 else 'far_ink')
    return q.export()

def notice():
    q=Pixel(216,216)
    for x in [9,58]:q.rect((x,21,x+4,71),'timber_deep');q.line([(x+1,22),(x+1,69)],'timber_light')
    q.poly([(0,20),(9,6),(62,6),(71,20)],'roof_ink');q.poly([(5,17),(11,8),(60,8),(66,17)],'roof_dark');q.line([(4,18),(67,18)],'roof_light')
    q.rect((7,22,64,55),'timber_dark');q.rect((10,25,61,51),'wood_core')
    for x in [14,36]:
        q.poly([(x,28),(x+18,28),(x+17,47),(x,46)],'linen');q.rect((x+2,30,x+13,31),'linen_dark')
        for y in [35,39,43]:q.line([(x+3,y),(x+12-(y%3),y)],'wood_faded')
    q.line([(8,22),(63,22)],'timber_tip');return q.export()

def weights():
    q=Pixel(144,84)
    for x,y in [(2,17),(25,20)]:
        q.poly([(x,y),(x+3,y-8),(x+15,y-8),(x+19,y),(x+18,26),(x,26)],'stone_ink')
        q.poly([(x+2,y),(x+5,y-6),(x+13,y-6),(x+16,y),(x+15,24),(x+2,24)],'stone')
        q.line([(x+4,y-1),(x+6,y-5),(x+12,y-5)],'stone_light')
        q.rect((x+6,y-9,x+11,y-7),'iron_dark');q.line([(x+7,y-9),(x+10,y-9)],'iron')
    q.line([(10,9),(35,12)],'timber_dark',3);q.line([(10,8),(35,11)],'timber_light');return q.export()

def arrows():
    q=Pixel(108,144)
    q.poly([(4,24),(31,24),(28,46),(8,46)],'timber_deep');q.poly([(6,25),(29,25),(26,44),(10,44)],'wood_warm')
    for x,y in [(9,2),(14,6),(19,1),(23,5),(27,3)]:
        q.line([(x,y+3),(x-2,34)],'timber_tip');q.poly([(x,y),(x+2,y+5),(x+1,y+11),(x-1,y+8),(x-2,y+3)],'linen_dark')
    for y in [29,40]:q.line([(7,y),(28,y)],'iron_dark');q.line([(8,y-1),(27,y-1)],'iron')
    return q.export()

def litter():
    q=Pixel(216,54)
    for x,y,d in [(3,10,1),(16,5,-1),(24,12,1),(40,7,1),(55,12,-1),(64,4,1)]:
        q.poly([(x,y),(x+5,y-3),(x+10,y-3+d),(x+6,y),(x+2,y+1)],'leaf_deep')
        q.line([(x+2,y-1),(x+7,y-2)],'leaf_dark' if y%2 else 'wood_faded')
    return q.export()

def junction():
    q=Pixel(216,180)
    for points in [[(26,0),(28,0),(26,15),(31,26),(27,41),(29,57),(26,52),(25,39),(28,26),(23,15)],[(27,18),(20,23),(18,34),(11,39),(15,33),(17,21),(24,16)],[(29,31),(35,37),(40,39),(43,49),(37,42),(33,39),(27,36)]]:q.poly(points,'wood_core')
    q.line([(26,1),(24,13),(28,25)],'clay_light')
    for x,y in [(8,44),(39,52),(52,35)]:
        q.poly([(x,y),(x+5,y-3),(x+12,y-1),(x+14,y+5),(x+9,y+9),(x+1,y+7)],'stone_dark');q.poly([(x+1,y),(x+6,y-2),(x+11,y),(x+8,y+3),(x+2,y+4)],'stone')
    return q.export()

def lower_cap(original,style,index):
    q=Pixel(72,72);q.im=original.resize((24,24),Image.Resampling.NEAREST);q.d=ImageDraw.Draw(q.im)
    # Preserve contact row, all alpha and seam columns. Body depth differs by area.
    mask=q.im.getchannel('A').copy()
    if style=='course':
        q.poly([(3,6),(8,7),(12,6),(20,7),(20,10),(14,12),(8,10),(3,11)],'clay_dark')
        q.poly([(3,12),(8,11),(13,13),(20,12),(20,15),(12,16),(3,14)],'clay')
        x=11+index*2;q.poly([(x,13),(x+5,11),(x+8,14),(x+7,19),(x+1,20)],'stone_dark');q.line([(x+1,13),(x+5,12),(x+7,14)],'stone')
    else:
        q.poly([(3,6),(20,6),(20,9),(18,11),(4,11)],'stone_ink');q.rect((4,6,19,7),'stone');q.line([(4,6),(19,6)],'stone_light')
        q.line([(8+index*3,8),(8+index*3,10)],'stone_ink');q.rect((4,12,19,14),'clay_dark');q.line([(5,15),(18,15)],'clay_light')
    q.im.putalpha(mask)
    source=original.resize((24,24),Image.Resampling.NEAREST)
    for rect in [(0,0,24,1),(0,0,1,24),(23,0,24,24)]:q.im.paste(source.crop(rect),rect[:2])
    return q.export()

def column():
    q=Pixel(36,168);q.rect((1,0,10,55),'timber_deep');q.rect((2,3,9,49),'wood_core')
    q.rect((2,3,5,49),'timber');q.line([(3,4),(3,48)],'timber_light')
    for y in [0,49]:
        q.rect((0,y,11,y+3),'timber_dark');q.line([(1,y),(10,y)],'timber_tip')
        q.rect((4,y+1,7,y+2),'timber_light')
    q.rect((0,53,11,55),'stone_dark');q.line([(0,53),(11,53)],'stone_light')
    q.line([(7,9),(6,20),(8,31),(7,42)],'timber_dark');return q.export()

def stone_base():
    q=Pixel(72,36);q.rect((0,0,23,11),'stone_ink');q.rect((0,1,23,3),'stone_light')
    q.line([(0,0),(23,0)],'stone_tip');q.rect((1,4,22,8),'stone_dark')
    q.poly([(2,4),(10,4),(9,7),(2,7)],'stone');q.poly([(13,4),(22,4),(21,7),(13,8)],'stone')
    q.line([(11,4),(11,9)],'stone_ink');q.line([(0,10),(23,10)],'timber_deep');return q.export()

def pier():
    q=Pixel(96,252)
    q.rect((1,75,30,83),'stone_ink');q.rect((3,68,28,76),'stone_dark');q.rect((5,65,26,69),'stone')
    q.line([(2,75),(29,75)],'stone_light');q.line([(5,65),(26,65)],'stone_tip')
    q.rect((5,5,26,65),'timber_deep');q.rect((7,6,24,64),'wood_core');q.rect((8,7,13,63),'timber')
    q.line([(9,8),(9,62)],'timber_light');q.rect((23,6,24,63),'timber_dark')
    for y in [9,56]:
        q.rect((4,y,27,y+4),'timber_dark');q.line([(5,y),(26,y)],'timber_tip')
        for x in [9,21]:q.rect((x,y+2,x+1,y+3),'iron')
    q.rect((12,17,21,46),'leaf_deep');q.line([(12,17),(20,17)],'herb_light')
    q.rect((16,20,17,42),'herb');q.poly([(17,26),(22,22),(24,21),(22,27),(17,30)],'herb_light')
    q.poly([(16,32),(11,28),(9,27),(11,33),(16,36)],'herb_light')
    q.poly([(1,7),(7,0),(24,0),(30,7),(30,11),(1,11)],'timber_dark');q.line([(6,2),(25,2)],'timber_tip')
    return q.export()

def bay():
    q=Pixel(216,180);q.rect((0,0,71,59),'timber_deep');q.rect((3,3,68,55),'wood_core')
    q.rect((4,4,67,10),'timber_dark');q.rect((5,11,66,52),'timber_dark')
    for y in [24,43]:q.rect((7,y,64,y+2),'timber');q.line([(8,y),(63,y)],'timber_light')
    # Wooden practice blades and bundled staff — storage, never extra targets.
    for x in [16,29,42,55]:
        q.poly([(x,8),(x-2,13),(x-1,38),(x+1,38),(x+2,13)],'wood_faded')
        q.line([(x,10),(x,36)],'timber_tip');q.rect((x-3,39,x+3,40),'timber_light')
        q.rect((x-1,41,x+1,49),'timber_deep')
    for x in [1,68]:q.rect((x,1,x+2,57),'timber');q.line([(x,2),(x,56)],'timber_light')
    q.rect((1,56,70,59),'timber_dark');q.line([(2,56),(69,56)],'timber_tip');return q.export()

def equipment():
    q=Pixel(216,144)
    for x in [2,65]:q.rect((x,0,x+4,47),'timber_deep');q.line([(x+1,2),(x+1,45)],'timber_light')
    for y in [7,28,44]:q.rect((1,y,70,y+3),'timber');q.line([(2,y),(69,y)],'timber_tip')
    for x in [9,26,43]:
        q.oval((x,11,x+13,25),'linen_dark');q.oval((x+2,12,x+10,18),'linen');q.rect((x+5,12,x+7,24),'wood_core')
    for x in [10,34,54]:
        q.poly([(x,43),(x+2,33),(x+13,32),(x+17,43)],'stone_ink')
        q.poly([(x+3,34),(x+12,33),(x+14,39),(x+4,39)],'stone')
    return q.export()

def pennant():
    q=Pixel(108,180);q.rect((3,1,5,59),'timber_deep');q.line([(3,2),(3,57)],'timber_light')
    q.poly([(6,4),(34,7),(29,14),(34,25),(6,22)],'leaf_ink')
    q.poly([(7,6),(30,9),(26,14),(30,22),(7,20)],'herb')
    q.line([(8,7),(27,9)],'herb_light');q.line([(11,9),(11,17),(22,17)],'linen_dark')
    q.rect((16,9,17,18),'linen');q.poly([(18,12),(24,10),(25,10),(22,14),(18,15)],'linen_light')
    return q.export()

def court():
    q=Pixel(432,144)
    # Firm horizontal top, then compacted clay dissolving into the original earth.
    q.rect((0,3,143,4),'clay_dark');q.poly([(0,5),(143,5),(143,17),(128,20),(111,18),(96,22),(73,20),(51,23),(28,20),(12,22),(0,17)],'clay')
    q.poly([(0,5),(48,5),(57,8),(95,7),(143,5),(143,8),(104,11),(68,10),(37,13),(0,10)],'clay_light')
    for x,y,n in [(7,18,13),(28,14,19),(62,17,12),(91,15,16),(121,18,12)]:q.line([(x,y),(x+n,y-1)],'clay_dark')
    # Short stance marks, not painted magical symbols or new target markers.
    for x in [44,83]:q.rect((x,6,x+10,7),'linen_dark')
    return q.export()

def flagstone():
    q=Pixel(144,108)
    q.rect((0,0,47,1),'stone_tip');q.rect((0,2,47,6),'stone_dark');q.line([(0,7),(47,7)],'stone_ink')
    for x,y,w in [(1,2,23),(27,2,20),(5,10,17),(25,11,19),(1,20,24),(29,20,15)]:
        q.poly([(x,y),(x+w-1,y),(x+w,y+3),(x+w-2,y+6),(x+1,y+6)],'stone_dark')
        q.poly([(x+1,y),(x+w-2,y),(x+w-3,y+3),(x+2,y+4)],'stone');q.line([(x+2,y),(x+w-3,y)],'stone_light')
    return q.export()

def cheek(kind):
    q=Pixel(144,216)
    # One connected weathered face, with vertical fractures; never a ladder of caps.
    shape=[(1,0),(21,0),(25,16),(22,31),(31,42),(33,55),(45,70),(14,71),(8,54),(4,30),(1,18)]
    q.poly(shape,'#936b4c')
    q.poly([(8,3),(17,1),(20,17),(15,33),(24,46),(24,63),(18,67),(12,48),(7,29)],'#8b765b')
    q.poly([(20,20),(23,34),(31,47),(30,58),(39,69),(28,68),(21,52),(18,38)],'#8b765b')
    q.line([(13,8),(14,21),(11,29),(17,39),(18,52),(22,59)],'clay_dark')
    q.line([(16,6),(18,20),(15,29),(20,38)],'wood_faded')
    q.line([(24,39),(27,49),(26,56),(31,63)],'clay_dark')
    q.poly([(6,20),(9,24),(8,34),(10,44),(7,36),(5,28)],'wood_faded')
    im=q.export()
    return im if kind==0 else im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)

def shelf(kind):
    q=Pixel(648,180)
    points=([(0,12),(28,11),(43,8),(71,10),(97,5),(130,9),(165,6),(195,10),(215,7)] if kind==0 else [(0,8),(37,9),(62,5),(86,10),(112,7),(139,11),(167,5),(194,8),(215,7)])
    q.poly(points+[(215,15),(183,18),(160,15),(132,19),(105,17),(73,20),(39,17),(0,20)],'#936b4c')
    q.line([(0,11),(28,10),(43,7),(71,9),(97,4),(130,8),(165,5),(195,9),(215,6)],'#9f7651')
    for x,y in ([(17,34),(96,39),(171,30)] if kind==0 else [(42,32),(128,27),(196,39)]):
        q.poly([(x,y),(x+9,y-3),(x+16,y),(x+14,y+6),(x+2,y+8)],'#936b4c')
        q.line([(x+2,y),(x+9,y-2),(x+13,y)],'#9f7651')
    return q.export()

def bamboo_group():
    q=Pixel(540,756)
    for i,(x,top,lean) in enumerate([(15,55,7),(49,10,12),(96,30,-5),(145,75,-13)]):
        q.poly([(x-2,251),(x+4,251),(x+lean+3,top),(x+lean,top)],'leaf_ink')
        q.line([(x+1,250),(x+lean+1,top+2)],'leaf')
        for j,y in enumerate(range(top+12,230,31)):
            sx=x+round(lean*(251-y)/(251-top));q.line([(sx-2,y),(sx+4,y)],'leaf_light')
            if y>180:continue
            side=-1 if (i+j)%2 else 1
            q.line([(sx,y),(sx+side*9,y-8),(sx+side*25,y-12)],'leaf_deep',2)
            # Three broad, asymmetric sprays instead of a regular lattice of leaves.
            for k in range(3):
                a=sx+side*(6+k*6);b=y-5-k*3
                q.poly([(a,b),(a+side*3,b-11),(a+side*7,b-19),(a+side*7,b-8),(a+side*2,b+2)],'leaf_deep')
                q.poly([(a+side,b),(a+side*5,b-13),(a+side*5,b-7),(a+side*2,b+1)],'leaf')
                q.poly([(a,b),(a+side*9,b+1),(a+side*17,b+7),(a+side*9,b+6)],'leaf_dark')
                if k==1:q.line([(a+side*2,b-3),(a+side*4,b-9)],'leaf_light')
    return q.export()

def soften_far(im):
    # Own artwork only. Collapse the dark outlines into the low-contrast far layer.
    mapping={P['far_ink']:P['far_dark'],P['grove_dark']:P['far_ink'],P['grove']:P['far'],P['grove_light']:P['far_light']}
    colors={tuple(bytes.fromhex(a[1:])):tuple(bytes.fromhex(b[1:])) for a,b in mapping.items()}
    out=im.copy();out.putdata([colors.get(p[:3],p[:3])+(p[3],) for p in im.getdata()]);return out

def sign(lines):
    out=Image.new('RGBA',(180,144));q=Pixel(180,144)
    for x in [26,32]:q.rect((x,15,x+2,47),'timber_deep');q.line([(x,16),(x,46)],'timber_light')
    out=q.export();out.alpha_composite(plaque(180,66,lines),(0,0));return out

def joinery(im, name):
    q = Pixel(*im.size)
    q.im = im.resize((im.width // 3, im.height // 3), Image.Resampling.NEAREST)
    q.d = ImageDraw.Draw(q.im)
    W, H = q.im.size
    if name == 'woven_wall':
        q.rect((2, 3, W - 3, 6), 'wood_core')
        q.rect((2, H - 7, W - 3, H - 4), 'timber_dark')
        q.line([(3, 7), (W - 4, 7)], 'timber')
    elif name == 'hall_window':
        q.rect((2, 3, W - 3, 6), 'timber_dark')
        q.rect((1, H - 5, W - 2, H - 3), 'timber_deep')
        q.line([(2, H - 6), (W - 3, H - 6)], 'timber_tip')
    elif name == 'academy_door':
        for x in [3, 42]:
            q.rect((x, 4, x + 2, H - 5), 'timber_dark')
            q.line([(x, 4), (x, H - 5)], 'timber_tip')
    else:
        for x in [12, 40, 68]:
            q.rect((x, 3, x + 3, 5), 'timber_dark')
            q.rect((x + 1, 3, x + 1, 3), 'iron')
    q.im.putalpha(im.resize(q.im.size, Image.Resampling.NEAREST).getchannel('A'))
    return q.export()

def assets():
    result={
        'woven_wall': joinery(wall(),'woven_wall'),
        'hall_window': joinery(window(),'hall_window'),
        'academy_door': joinery(door(),'academy_door'),
        'stone_plinth': stone_base(),
        'gate_pier': pier(),
        'gate_crossbeam': joinery(crossbeam(),'gate_crossbeam'),
        'gate_plaque': plaque(288,54,['THANH TRÚC VIỆN']),
        'class_plaque': plaque(360,54,['ĐIỆN NHẬP PHÁI']),
        'training_plaque': plaque(288,42,['SÂN LUYỆN VÕ']),
        'supply_plaque': plaque(180,42,['VẢI BỌC CHUÔI']),
        'sword_plaque': plaque(144,36,['KIẾM']),
        'bow_plaque': plaque(144,36,['CUNG']),
        'return_sign': plaque(180,72,['VÂN KHÊ THÔN','→']),
        'jade_banner': banner(),
        'sword_rack': rack('sword'),
        'bow_rack': rack('bow'),
        'supply_rack': supply(),
        'practice_drum': drum(),
        'bamboo_thicket': bamboo('tall'),
        'bamboo_back_thicket': soften_far(bamboo('dense','far')),
        'hall_crest': crest(),
        'academy_fence': fence(),
        'bamboo_low': bamboo('low'),
        'bamboo_dense': bamboo('dense'),
        'bamboo_mid': bamboo('tall','mid'),
        'bamboo_far': soften_far(bamboo('tall','far')),
        'academy_ridge_far': ridge(0),
        'academy_ridge_mid': ridge(1),
        'yard_notice': notice(),
        'training_weights': weights(),
        'arrow_bundle': arrows(),
        'bamboo_litter': litter(),
        'ledge_junction': junction(),
        'academy_column': column(),
        'practice_bay': bay(),
        'equipment_shelf': equipment(),
        'academy_pennant': pennant(),
        'practice_court': court(),
        'court_flagstone': flagstone(),
        'step_cheek_left': cheek(0),
        'step_cheek_right': cheek(1),
        'earth_shelf_0': shelf(0),
        'earth_shelf_1': shelf(1),
        'bamboo_open': bamboo_group(),
        'movement_sign': sign(['THÂN PHÁP','←']),
        'lower_return_sign': sign(['ĐƯỜNG VỀ','→']),
        'hall_return_sign': sign(['QUAY LẠI','←']),
        'yard_identity_plaque': plaque(288,54,['LUYỆN CĂN BẢN']),
    }
    for style in ['course','hall']:
        for suffix in ['left','0','1','2','right']:
            with Image.open(ROOT/f'art/maps/van-khe-thon/sprites/terrain/lower_cap_{suffix}.png') as im:
                result[f'{style}_cap_{suffix}']=lower_cap(im.convert('RGBA'),style,int(suffix) if suffix.isdigit() else 1)
    return {n:result[n] for n in ['woven_wall', 'hall_window', 'academy_door', 'stone_plinth', 'gate_pier', 'gate_crossbeam', 'gate_plaque', 'class_plaque', 'training_plaque', 'supply_plaque', 'sword_plaque', 'bow_plaque', 'return_sign', 'jade_banner', 'sword_rack', 'bow_rack', 'supply_rack', 'practice_drum', 'bamboo_thicket', 'bamboo_back_thicket', 'hall_crest', 'academy_fence', 'bamboo_low', 'bamboo_dense', 'bamboo_mid', 'bamboo_far', 'academy_ridge_far', 'academy_ridge_mid', 'yard_notice', 'training_weights', 'arrow_bundle', 'bamboo_litter', 'ledge_junction', 'course_cap_left', 'course_cap_0', 'course_cap_1', 'course_cap_2', 'course_cap_right', 'hall_cap_left', 'hall_cap_0', 'hall_cap_1', 'hall_cap_2', 'hall_cap_right', 'academy_column', 'practice_bay', 'equipment_shelf', 'academy_pennant', 'practice_court', 'court_flagstone', 'step_cheek_left', 'step_cheek_right', 'earth_shelf_0', 'earth_shelf_1', 'bamboo_open', 'movement_sign', 'lower_return_sign', 'hall_return_sign', 'yard_identity_plaque']}
