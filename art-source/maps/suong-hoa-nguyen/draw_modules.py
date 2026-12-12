"""Original meadow modules on the approved Forest 3px cluster grid. No reference pixels."""
import importlib.util
from pathlib import Path
from PIL import Image, ImageDraw, ImageChops, ImageFilter
ROOT=Path(__file__).resolve().parents[3]
spec=importlib.util.spec_from_file_location('meadow_forest_pixel',ROOT/'art-source/maps/van-khe-thon/draw.py')
base=importlib.util.module_from_spec(spec);spec.loader.exec_module(base)
Pixel=base.Pixel;P=base.P
SOURCE_INPUTS=['art-source/maps/van-khe-thon/draw.py']+[f'art/maps/van-khe-thon/sprites/terrain/lower_cap_{i}.png' for i in range(3)]


def small_tree():
    w,h=600,648;q=Pixel(w,h);W,H=w//3,h//3;cx=W//2
    q.poly([(cx-24,H-1),(cx-14,H-17),(cx-10,H-46),(cx-11,H-90),(cx-22,H-126),(cx-52,H-150),(cx-49,H-155),(cx-16,H-137),(cx-1,H-119),(cx+10,H-151),(cx+39,H-175),(cx+43,H-170),(cx+19,H-145),(cx+9,H-111),(cx+8,H-55),(cx+14,H-18),(cx+30,H-1)],'timber_deep')
    q.poly([(cx-17,H-2),(cx-8,H-23),(cx-4,H-63),(cx-6,H-106),(cx+1,H-118),(cx+5,H-81),(cx+3,H-40),(cx+10,H-13),(cx+21,H-2)],'wood_core')
    q.poly([(cx-12,H-4),(cx-3,H-28),(cx,H-73),(cx+2,H-64),(cx,H-23),(cx+4,H-4)],'timber')
    for pts in [[(cx-10,H-12),(cx-6,H-37),(cx-7,H-66)],[(cx+9,H-14),(cx+5,H-42),(cx+7,H-71)],[(cx-4,H-96),(cx-16,H-125),(cx-38,H-145)]]:q.line(pts,'timber_light')
    clusters=[(5,47,56,43),(28,20,58,47),(73,6,62,49),(119,29,66,44),(136,66,60,47),(83,74,64,48),(32,74,65,46),(55,43,62,46)]
    canopy(q,clusters,'small')
    # Roots join the ground without creating a horizontal standable ledge.
    q.poly([(cx-27,H-1),(cx-16,H-8),(cx-10,H-5),(cx+6,H-8),(cx+32,H-1)],'leaf_deep')
    return q.export()



def white_flowers():
    q=Pixel(216,72)
    for i,(x,y) in enumerate([(5,12),(19,5),(34,13),(52,8),(64,15)]):
        q.line([(x+1,23),(x,y)],'leaf_dark');q.poly([(x,19),(x-4,16),(x-6,15),(x-3,20)],'leaf')
        color='#e4dfca'
        q.rect((x-2,y-1,x+2,y+1),color);q.rect((x-1,y-2,x+1,y+2),color);q.rect((x,y,x,y),'linen_dark')
    return q.export()

def decor_mushrooms():
    q=Pixel(144,54)
    for x,y,w in [(3,7,8),(19,2,11),(36,8,8)]:
        q.rect((x+w//2-1,y+3,x+w//2+1,17),'wood_faded');q.poly([(x,y+4),(x+2,y),(x+w-3,y),(x+w,y+4),(x+w-1,y+7),(x+1,y+7)],'timber_dark')
        q.line([(x+2,y+1),(x+w-3,y+1)],'wood_faded')
    return q.export()

def far_ridge():
    q=Pixel(2592,1800);bottom=599
    points=[(0,183),(49,151),(90,145),(128,122),(178,135),(218,89),(260,78),(295,104),(342,112),(390,80),(422,86),(461,118),(503,128),(551,94),(595,117),(642,128),(685,107),(735,141),(787,153),(826,162),(863,183)]
    q.poly(points+[(863,bottom),(0,bottom)],'far_light')
    q.poly([(0,216),(93,203),(174,218),(276,194),(363,212),(451,199),(548,218),(632,202),(735,214),(863,220),(863,bottom),(0,bottom)],'far')
    return q.export()

def creek_bank():
    # An irregular paired shore: the shared animated water sits behind its open
    # middle. The lower bank meets the field; no rectangular water poster.
    q=Pixel(1152,216)
    upper=[(0,71),(16,59),(35,40),(63,18),(105,10),(157,14),(211,6),(269,12),(324,10),(352,28),(383,71),(355,51),(332,34),(285,29),(230,32),(173,27),(113,34),(59,30),(35,49),(15,65)]
    lower=[(0,71),(24,65),(52,46),(90,43),(113,40),(173,45),(230,42),(285,46),(332,43),(360,56),(383,71),(0,71)]
    q.poly(upper,'stone_dark');q.poly(lower,'clay')
    q.line([(0,71),(16,59),(35,40),(63,18),(105,10),(157,14),(211,6),(269,12),(324,10),(352,28),(383,71)],'leaf_deep',2)
    q.line([(0,71),(17,59),(36,40),(63,19),(105,11),(157,15),(211,7),(269,13),(324,11),(351,28),(383,71)],'leaf_light')
    q.line(lower[:-1],'stone_ink',2)
    for x,y in [(46,42),(77,26),(103,22),(142,25),(191,18),(224,20),(270,22),(310,23),(349,45),(62,58),(115,52),(164,60),(218,55),(261,59),(319,55),(365,66)]:
        q.poly([(x,y),(x+7,y-2),(x+12,y+1),(x+11,y+7),(x+3,y+9),(x-2,y+5)],'stone_ink')
        q.poly([(x,y),(x+7,y-1),(x+10,y+2),(x+8,y+5),(x+1,y+6)],'stone')
        q.line([(x,y),(x+6,y-1),(x+9,y+1)],'stone_light')
    q.line([(0,71),(41,69),(94,70),(153,68),(211,70),(267,67),(333,69),(383,71)],'leaf_deep',2)
    return q.export()

def lip(kind):
    q=Pixel(432,108)
    # Follows the existing top: nothing here creates a new horizontal support.
    q.poly([(0,6),(21,7),(34,5),(51,8),(77,6),(96,9),(120,6),(143,7),(143,10),(122,13),(102,11),(80,14),(63,10),(42,13),(20,10),(0,12)],'leaf_deep')
    q.line([(0,6),(21,7),(34,5),(51,8),(77,6),(96,9),(120,6),(143,7)],'leaf_light')
    for x,y in ([(12,17),(69,15),(115,19)] if kind==0 else [(32,18),(83,17),(128,15)]):
        q.poly([(x,y),(x+8,y-2),(x+14,y+2),(x+12,y+8),(x+2,y+9)],'clay_dark');q.line([(x+2,y),(x+8,y-1),(x+11,y+1)],'clay_light')
    return q.export()


def blossom(q,x,y,tone=0):
    colors=[('#796575','#af8c9f','#d6b9c5','#eee0d8'),('#817b70','#bdb9a5','#e0dfcd','#f0ebda'),('#71647e','#a195b3','#c8bfd6','#e6dddf')][tone]
    q.poly([(x-3,y-1),(x-2,y-4),(x,y-5),(x+3,y-3),(x+4,y),(x+2,y+3),(x-1,y+4),(x-4,y+1)],colors[0])
    q.rect((x-2,y-3,x,y-1),colors[2]);q.rect((x+1,y-2,x+3,y),colors[1]);q.rect((x-2,y+1,x+1,y+2),colors[2]);q.rect((x-1,y-4,x+1,y-3),colors[3]);q.rect((x,y,x+1,y+1),'linen_dark')

def foliage_outline(x,y,w,h):
    # Hand-articulated leaf tips, not smooth ellipses or faceted rock cushions.
    return [(x,y+h//2),(x+3,y+h//3),(x+9,y+h//3+1),
        (x+7,y+h//5),(x+w//5,y+h//7),(x+w//5+3,y+h//9),
        (x+w//3,y+h//10),(x+w//3-1,y+2),(x+w//2,y+4),
        (x+w*3//5,y),(x+w*3//5+5,y+4),(x+w*3//4,y+3),
        (x+w*3//4+2,y+h//6),(x+w-10,y+h//5),(x+w-9,y+h//3),
        (x+w-3,y+h//3-1),(x+w-4,y+h//2),(x+w,y+h//2+4),
        (x+w-4,y+h*2//3),(x+w-1,y+h*2//3+2),
        (x+w-13,y+h*4//5),(x+w-12,y+h-4),(x+w*3//4,y+h-2),
        (x+w*3//4-3,y+h-6),(x+w*3//5,y+h),(x+w//2,y+h-5),
        (x+w*2//5,y+h-3),(x+w//3,y+h-7),(x+w//4,y+h-2),
        (x+w//7,y+h-7),(x+5,y+h-5),(x+7,y+h*3//4),(x+1,y+h*3//4-2)]

def leaf_spray(q,x,y,light=True):
    # Tapered broad leaves, each with a lit shoulder and dark hanging tip.
    q.line([(x-7,y-6),(x,y),(x+3,y+9)],'leaf_deep')
    for a,b,dx,dy in [(-5,-4,-7,1),(-2,-3,-2,-8),(1,-1,7,-5),
                       (-1,2,-7,5),(3,3,7,2),(2,6,-3,8),(4,7,4,8)]:
        xx=x+a;yy=y+b
        q.poly([(xx-1,yy-2),(xx+dx//2-3,yy+dy//2-2),(xx+dx,yy+dy),
                (xx+dx//2+3,yy+dy//2+2),(xx+2,yy+2)],'leaf_deep')
        q.poly([(xx-1,yy-1),(xx+dx//2-2,yy+dy//2-1),(xx+dx,yy+dy),
                (xx+dx//2+1,yy+dy//2+1),(xx+1,yy+1)],'leaf_light' if light else 'leaf')
        if light:q.line([(xx-1,yy-1),(xx+dx//2-1,yy+dy//2-1)],'leaf_tip')

def hull(points):
    points=sorted(set(points))
    def cross(a,b,c):return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
    lower=[];upper=[]
    for p in points:
        while len(lower)>1 and cross(lower[-2],lower[-1],p)<=0:lower.pop()
        lower.append(p)
    for p in reversed(points):
        while len(upper)>1 and cross(upper[-2],upper[-1],p)<=0:upper.pop()
        upper.append(p)
    return lower[:-1]+upper[:-1]

def canopy(q,clusters,kind):
    # One connected shadow mass with an outline ONLY around its exterior.
    # Neighbouring crowns interlock; interior edges are colour planes, not ink rings.
    mask=Image.new('L',q.im.size);md=ImageDraw.Draw(mask)
    centers=[(x+w//2,y+h//2) for x,y,w,h in clusters]
    md.polygon(hull(centers),fill=255)
    for i,(x,y,w,h) in enumerate(clusters):
        md.polygon(foliage_outline(x,y,w,h),fill=255)
        # Bridge each crown to its nearest crown. This follows the authored spread,
        # retaining the leaning / spreading / tall silhouettes rather than a disk.
        near=min((j for j in range(len(centers)) if j!=i),key=lambda j:sum((a-b)**2 for a,b in zip(centers[i],centers[j])))
        md.line([centers[i],centers[near]],fill=255,width=max(8,h//2))
    leaf=Pixel(q.im.width*3,q.im.height*3)
    leaf.im.paste(P['leaf_ink'],(0,0,*q.im.size),mask)
    inset=mask.filter(ImageFilter.MinFilter(3))
    leaf.im.paste(P['leaf_deep'],(0,0,*q.im.size),inset)
    leaf.poly(hull(centers),'leaf_dark')
    # Interior connectors carry foliage and shading too, never an empty dark well.
    for i,((ax,ay),(bx,by)) in enumerate(zip(centers,centers[1:])):
        mx=(ax+bx)//2;my=(ay+by)//2
        leaf.poly([(mx-15,my+2),(mx-8,my-10),(mx+4,my-12),(mx+17,my-3),(mx+12,my+7),(mx-5,my+9)],'leaf')
        leaf_spray(leaf,mx,my,i%2==0)
    for i,(x,y,w,h) in enumerate(clusters):
        # Off-centre light planes follow upper-left light, with drooping leaf edges.
        leaf.poly([(x+5,y+h//2),(x+w//5,y+h//6),(x+w//2,y+4),
            (x+w*3//4,y+h//7),(x+w-7,y+h//3),(x+w-4,y+h*2//3),
            (x+w*3//4,y+h*4//5),(x+w//2,y+h*2//3),(x+w//4,y+h*4//5)],'leaf_dark')
        leaf.poly([(x+8,y+h//3),(x+w//4,y+4),(x+w//2,y+5),
            (x+w*3//4,y+h//6),(x+w-13,y+h//3),(x+w*3//4,y+h//2),
            (x+w//2,y+h//3+5),(x+w//3,y+h//2),(x+10,y+h//2)],'leaf')
        # Sprays cross the light/shadow borders so no lobe reads as a separate rock.
        fans=[(w//5,h//3),(w*2//5,h//5),(w*2//3,h//4),
              (w*4//5,h//2),(w//3,h*3//5),(w*3//5,h*2//3)]
        for j,(dx,dy) in enumerate(fans):leaf_spray(leaf,x+dx,y+dy,j<3)
        # Flowers grow on selected sunward and hanging branches, leaving leaf space.
        flowering=(kind in ['ancient','bloom'] and i%3!=1)
        locations=([(w//4,h//3),(w//3,h//3+4),(w//2,h//4),
                    (w*3//5,h//4+3),(w*3//4,h*2//3),(w*3//4-6,h*2//3+4)]
                   if flowering else [(w//3,h//3),(w*2//3,h*2//3)] if i%3==0 else [])
        for j,(dx,dy) in enumerate(locations):blossom(leaf,x+dx,y+dy,0 if flowering else 1)
    interiors={'leaning':[(104,66),(128,83),(91,91)],
        'wide':[(146,63),(189,70),(236,86)],
        'branches':[(132,76),(168,86),(112,111)],
        'bloom':[(123,68),(158,80),(130,106)],
        'ancient':[(210,92),(260,107),(177,133),(308,105),(222,146)],
        'small':[(90,65),(110,76)]}
    for i,(x,y) in enumerate(interiors[kind]):
        leaf.poly([(x-16,y),(x-8,y-10),(x+1,y-8),(x+8,y-11),(x+17,y-3),
            (x+12,y+5),(x+3,y+3),(x-2,y+8),(x-11,y+5)],'leaf')
        leaf_spray(leaf,x-4,y-2,True);leaf_spray(leaf,x+8,y+7,False)
    # Hard masks only; no resampling, transparency gradients or random noise.
    leaf.im.putalpha(ImageChops.multiply(leaf.im.getchannel('A'),mask))
    q.im.alpha_composite(leaf.im)

def woody_path(q,path,width):
    # Tapered limbs with nonuniform bend widths, not constant-width pipes.
    count=len(path)-1
    for i,((x,y),(xx,yy)) in enumerate(zip(path,path[1:])):
        r=max(2,round(width*(1-.72*i/count)/2));t=max(1,round(width*(1-.72*(i+1)/count)/2))
        q.poly([(x-r,y+1),(x-r-1,y-3),(xx-t,yy-2),(xx+t,yy+2),(x+r,y+3)],'timber_deep')
        q.poly([(x-r+2,y),(xx-t+1,yy),(xx+t-2,yy+1),(x+r-2,y+1)],'timber_dark')
        q.line([(x-r+3,y-1),(xx-t+2,yy-1)],'wood_core',max(1,r//2))
        if i<count-1:q.oval((xx-t+1,yy-3,xx+t-1,yy+3),'timber_dark')

def branching_tree(kind):
    sizes={'wide':(1080,792),'leaning':(648,672),'branches':(864,936),'bloom':(864,720),'ancient':(1440,1152)}
    w,h=sizes[kind];q=Pixel(w,h);W,H=w//3,h//3;cx=W//2
    if kind=='wide':
        paths=[[(cx,H-1),(cx-4,H-48),(cx-18,H-98),(cx-61,H-146),(cx-119,H-156)],[(cx-13,H-90),(cx+33,H-135),(cx+110,H-161)],[(cx-23,H-112),(cx-1,H-179)]]
        clusters=[(4,68,79,48),(33,27,85,55),(97,7,79,52),(160,23,92,52),(235,43,98,55),(271,85,83,51),(196,98,104,48),(111,89,99,59),(39,105,96,50)]
    elif kind=='leaning':
        paths=[[(cx,H-1),(cx+3,H-38),(cx+25,H-77),(cx+35,H-122),(cx+58,H-164)],[(cx+24,H-76),(cx-10,H-119),(cx-47,H-139)],[(cx+32,H-112),(cx+79,H-136)]]
        clusters=[(8,65,65,49),(42,38,67,50),(92,8,77,54),(145,32,63,52),(114,77,85,50),(53,93,79,47)]
    elif kind=='branches':
        paths=[[(cx,H-1),(cx-10,H-63),(cx-1,H-115),(cx-42,H-170),(cx-100,H-220)],[(cx-2,H-105),(cx+40,H-164),(cx+93,H-238)],[(cx+4,H-126),(cx-3,H-242)]]
        clusters=[(9,79,77,58),(34,33,83,59),(100,5,77,55),(173,23,81,55),(209,68,73,53),(145,96,88,57),(54,113,93,55),(113,56,76,51)]
    elif kind=='bloom':
        paths=[[(cx,H-1),(cx+4,H-56),(cx-7,H-109),(cx-40,H-152),(cx-87,H-164)],[(cx-3,H-94),(cx+43,H-135),(cx+93,H-158)],[(cx-14,H-125),(cx-5,H-202)]]
        clusters=[(5,65,77,55),(30,24,83,55),(96,4,85,56),(165,24,86,60),(210,71,71,53),(151,100,90,51),(76,96,94,57),(34,78,72,52)]
    else:
        paths=[[(cx,H-1),(cx-15,H-53),(cx-6,H-118),(cx-39,H-178),(cx-107,H-221),(cx-170,H-253)],[(cx-12,H-116),(cx+29,H-175),(cx+90,H-216),(cx+160,H-238)],[(cx-39,H-175),(cx-31,H-259),(cx-65,H-307)],[(cx+51,H-188),(cx+63,H-292)]]
        clusters=[(5,93,105,65),(38,44,111,64),(110,12,108,70),(201,29,114,70),(296,10,106,66),(368,58,104,71),(330,119,125,69),(223,123,127,70),(120,112,127,73),(28,145,121,66),(129,58,113,69),(253,69,115,68)]
    # Layered branch widths retain a coherent woody structure under every crown.
    for i,path in enumerate(paths):
        width=(20 if kind=='ancient' else 11) if i==0 else (10 if kind=='ancient' else 6)
        woody_path(q,path,width+8 if kind=='ancient' else width+3)
    root=43 if kind=='ancient' else 37 if kind=='wide' else 22 if kind=='leaning' else 30
    bend=18 if kind=='leaning' else -3
    q.poly([(cx-root,H-1),(cx-13,H-15),(cx+bend-6,H-47),(cx+bend+6,H-47),(cx+12,H-16),(cx+root,H-1)],'timber_deep')
    q.poly([(cx-root+8,H-1),(cx-7,H-17),(cx+bend-4,H-44),(cx+bend,H-44),(cx+3,H-17),(cx+root-6,H-1)],'wood_core')
    for dx,yy in [(-6,12),(2,25)]:q.line([(cx+dx,H-yy),(cx+dx+bend//3,H-yy-10),(cx+dx+bend//2,H-yy-17)],'timber_light')
    if kind=='ancient':
        q.oval((cx-13,H-110,cx+5,H-86),'timber_deep');q.oval((cx-10,H-107,cx+1,H-90),'timber_dark');q.line([(cx-5,H-105),(cx-8,H-98),(cx-5,H-93)],'wood_core')
        q.poly([(cx+3,H-68),(cx+14,H-76),(cx+17,H-69),(cx+6,H-59)],'leaf_deep')
    if kind=='ancient':
        # Flared buttresses and a sinuous lit face keep weight beneath the spread.
        q.poly([(cx-43,H-1),(cx-23,H-25),(cx-27,H-61),(cx-21,H-101),
            (cx-33,H-139),(cx-48,H-178),(cx-27,H-178),(cx+7,H-112),
            (cx+9,H-64),(cx+20,H-24),(cx+43,H-1)],'timber_deep')
        q.poly([(cx-31,H-1),(cx-15,H-24),(cx-17,H-67),(cx-12,H-110),
            (cx-29,H-142),(cx-38,H-171),(cx-6,H-126),(cx,H-84),
            (cx-3,H-39),(cx+11,H-11),(cx+28,H-1)],'wood_core')
        for dx,yy in [(-17,25),(-13,64),(-19,110),(-10,133)]:
            q.line([(cx+dx,H-yy),(cx+dx+2,H-yy-15),(cx+dx-1,H-yy-27)],'timber_light',2)
        q.oval((cx-10,H-117,cx+7,H-92),'timber_deep')
        q.line([(cx-3,H-112),(cx+1,H-105),(cx-3,H-99)],'timber')
        for dx in [-32,-14,12,31]:
            q.line([(cx+dx,H-2),(cx+dx//2,H-15),(cx+dx//3,H-30)],'timber',2)
    canopy(q,clusters,kind)
    return q.export()

def flower_carpet(tone=0):
    q=Pixel(360,54)
    # Unequal low drifts: a dense head, broken middle and isolated trailing blooms.
    for x,y,w in [(1,14,24),(31,12,36),(79,15,22),(105,16,12)]:
        q.poly([(x,y+3),(x+2,y),(x+5,y+1),(x+8,y-3),(x+13,y-1),
            (x+w-5,y-2),(x+w,y+1),(x+w-2,17),(x+1,17)],'leaf_deep')
        q.line([(x+4,y),(x+8,y-2),(x+11,y),(x+15,y-1)],'leaf')
    colors=[('#9a9d87','#d0d2b9','#e7e5ce'),('#9e7d8f','#c8a4b5','#e1c6d0'),('#8b819c','#b6a9c6','#d2c7d8')][tone]
    for i,(x,y) in enumerate([(5,12),(13,8),(23,13),(36,9),(44,6),(50,11),
                             (57,5),(64,10),(83,13),(95,11),(109,14)]):
        q.line([(x,17),(x,y+1)],'leaf_dark')
        q.poly([(x-3,y),(x-1,y-2),(x+1,y-2),(x+3,y),(x+1,y+2),(x-1,y+2)],colors[0])
        q.rect((x-1,y-2,x,y-1),colors[2]);q.rect((x-2,y,x-1,y+1),colors[1]);q.rect((x+1,y,x+2,y+1),colors[1]);q.rect((x,y,x,y),'linen_dark')
    return q.export()

def short_grass():
    q=Pixel(216,42)
    for x,y,w in [(1,13,17),(23,12,22),(49,13,20)]:
        q.poly([(x,y),(x+2,y-6),(x+5,y-3),(x+8,y-10),(x+10,y-3),(x+14,y-6),(x+w,y),(x+1,y)],'leaf_deep')
        q.line([(x+3,y-1),(x+6,y-4),(x+8,y-7)],'leaf_light')
    return q.export()

def reeds():
    q=Pixel(216,144)
    for x,y in [(5,11),(15,4),(22,14),(38,7),(53,3),(62,15)]:
        q.line([(x-2,47),(x,27),(x+2,y)],'leaf_deep',2);q.line([(x-1,46),(x+1,27),(x+3,y)],'leaf_light')
        q.poly([(x,34),(x-6,28),(x-11,23),(x-5,32)],'leaf')
        q.poly([(x+1,31),(x+7,22),(x+10,19),(x+6,28)],'leaf_dark')
        q.rect((x,y-2,x+3,y+2),'linen_dark');q.line([(x+1,y-2),(x+1,y+1)],'linen')
    return q.export()

def stone_flower_cluster():
    q=Pixel(432,216)
    # Weathered shoulder; asymmetric buried feet instead of four outlined bricks.
    for x,y,w,h in [(6,43,38,26),(29,28,51,41),(67,37,40,32),(103,52,32,17)]:
        c=[(x,y+h-3),(x+2,y+h//2),(x+w//4,y+4),(x+w*2//3,y),
           (x+w-3,y+h//3),(x+w,y+h-6),(x+w-9,y+h),(x+7,y+h-1)]
        q.poly(c,'stone_ink')
        q.poly([(x+4,y+h//2),(x+w//4,y+5),(x+w*2//3,y+3),
            (x+w-6,y+h//3),(x+w-3,y+h-8),(x+w//2,y+h-6),(x+5,y+h-5)],'#747a61')
        q.poly([(x+5,y+h//2),(x+w//4,y+7),(x+w//2,y+5),
            (x+w*2//3,y+5),(x+w//2+2,y+h//2),(x+w//3,y+h//2+3)],'#979b7c')
        q.line([(x+w//2,y+8),(x+w//2-4,y+h//2),(x+w//2+2,y+h-7)],'stone_dark')
        q.poly([(x,y+h-4),(x+10,y+h-7),(x+14,y+h-4),(x+w-8,y+h-5),
            (x+w,y+h-2),(x+w-5,y+h),(x+7,y+h)],'leaf_deep')
    for x,y in [(17,57),(59,53),(94,60),(124,65)]:
        q.line([(x-5,70),(x,y),(x+7,y+5)],'leaf_dark');blossom(q,x,y,1)
    q.line([(4,71),(31,70),(66,71),(96,70),(139,71)],'leaf_dark')
    return q.export()

def cliff(kind=0):
    q=Pixel(648,288)
    # Broken earth-coloured mineral exposures. Their ragged, partly buried contours
    # have no outlined horizontal cap and do not suggest a standable step.
    fragments=([[(13,24),(27,15),(37,19),(41,32),(48,39),(41,56),
                 (29,53),(24,43),(15,41),(19,33)],
                [(58,40),(69,33),(84,37),(88,49),(100,57),(92,70),
                 (81,72),(74,63),(64,61),(64,49)],
                [(121,14),(136,10),(147,20),(144,29),(155,42),
                 (146,57),(134,52),(130,39),(121,33)],
                [(165,56),(176,46),(186,47),(196,57),(192,64),
                 (202,75),(188,82),(175,73),(167,73)]] if kind==0 else
               [[(10,53),(22,44),(34,50),(30,60),(41,69),(34,81),(20,76),(19,65),(11,65)],
                [(66,13),(80,6),(95,13),(103,26),(97,34),(105,43),
                 (94,56),(79,52),(74,40),(63,32)],
                [(123,57),(136,46),(145,53),(141,64),(152,72),
                 (140,84),(126,76),(119,67)],
                [(169,25),(181,17),(196,23),(201,39),(195,49),
                 (201,58),(187,68),(178,57),(180,45),(168,37)]])
    for i,points in enumerate(fragments):
        q.poly(points,'#927956')
        x,y=points[0];xx,yy=points[1];zx,zy=points[2]
        # Short light faces on the exposed left shoulder, never a bright flat top.
        q.poly([(x+2,y),(xx,yy+3),(zx-2,zy+3),(xx+1,yy+13),(x+4,y+9)],'#a68c64')
        mid=points[len(points)//2]
        q.line([points[3],(mid[0]-4,mid[1]-1),points[-3]],'#786449',2)
        q.line([points[-3],points[-2]],'#806447')
        # Earth intrudes into the vein rather than outlining the entire pebble.
        q.poly([points[-1],(x+8,y+10),(x+4,y+15),points[-2]],'#9e754e')
        for dx,dy in [(5,5),(13,15)]:
            q.poly([(x+dx,y+dy),(x+dx+4,y+dy-1),(x+dx+7,y+dy+2),
                (x+dx+3,y+dy+3)],'#a67c52')
    return q.export()

def roots():
    q=Pixel(288,216)
    for pts in [[(9,0),(12,12),(23,25),(21,37),(34,49),(38,68)],
                [(46,2),(42,16),(50,30),(58,34),(66,47)],
                [(78,1),(72,14),(76,24),(69,39),(76,54)]]:
        q.line(pts,'clay_dark',2);q.line([(x-1,y) for x,y in pts],'#a17a50')
        x,y=pts[2];q.line([(x,y),(x-8,y+7),(x-11,y+16)],'clay_dark')
    return q.export()

def lower_cap(which):
    # Original cap is a read-only source; additions leave the 9px seam margins intact.
    src=base.Image.open(ROOT/f'art/maps/van-khe-thon/sprites/terrain/lower_cap_{which}.png').convert('RGBA')
    q=Pixel(72,72);q.im=src.resize((24,24),Image.Resampling.NEAREST);q.d=base.ImageDraw.Draw(q.im)
    q.poly([(3,8),(7,9),(11,8),(15,10),(20,8),(20,13),(16,12),(12,15),(7,12),(3,13)],'leaf_deep')
    q.line([(4,8),(8,9),(12,8),(16,10),(20,8)],'leaf_light')
    q.poly([(3,12),(7,14),(12,15),(17,13),(20,14),(20,17),(16,16),(12,18),(7,16),(3,15)],'clay_dark')
    q.line([(4,10),(6,12),(8,10),(11,12),(14,10),(17,12),(20,10)],'leaf')
    if which!=1:q.line([(8,12),(9,17),(12,20)],'timber_dark')
    else:q.poly([(12,15),(16,14),(19,17),(17,20),(13,20)],'stone_dark')
    return q.export()

def flower_grove():
    q=Pixel(2592,1440)
    # Trees have varied branching bases and low irregular leaf sprays; the long
    # identical vertical sticks and detached polygon disks of Polish02 are gone.
    trees=[(78,432,91,173,-13),(208,472,129,223,18),(396,440,99,149,-21),
           (582,479,147,238,9),(778,454,115,183,-15)]
    for i,(cx,ground,w,height,lean) in enumerate(trees):
        top=ground-height;fork=ground-height//2
        q.poly([(cx-9,ground),(cx-4,fork),(cx+lean-7,top+45),
            (cx+lean-2,top+43),(cx+3,fork-7),(cx+9,ground)],'#8ca599')
        for dx,yy in [(-w//3,top+height//4),(w//3,top+height//3)]:
            q.line([(cx,fork+9),(cx+dx//2,yy+22),(cx+dx,yy)],'#8ca599',5)
        lobes=[(cx-w//2,top+18,w*2//3,55),(cx-w//3+lean,top,w*2//3,65),
               (cx+w//12,top+35,w//2,62),(cx-w//3,top+65,w*3//4,49)]
        for x,y,a,b in lobes:q.poly(foliage_outline(x,y,a,b),'#91aa97')
        for j,(x,y,a,b) in enumerate(lobes):
            q.poly([(x+7,y+b//3),(x+a//4,y+8),(x+a//3,y+11),
                (x+a//2,y+5),(x+a*3//4,y+12),(x+a-10,y+b//3),
                (x+a-13,y+b//2),(x+a*2//3,y+b//2+2),
                (x+a//2,y+b*2//3),(x+a//3,y+b//2),(x+10,y+b//2+4)],'#9eb29c')
            for dx,dy in [(a//3,b//3),(a*2//3,b//2)]:
                xx=x+dx;yy=y+dy
                q.poly([(xx-8,yy),(xx-4,yy-5),(xx,yy-2),(xx+5,yy-4),
                    (xx+10,yy+1),(xx+3,yy+3),(xx,yy+6),(xx-3,yy+3)],'#a9b8a3')
            if (i+j)%3==0:q.poly([(x+a//3,y+b//3),(x+a//3+5,y+b//3-3),
                (x+a//3+13,y+b//3+1),(x+a//3+8,y+b//3+7)],'#b7bcab')
    # A broken distant shrub line hides trunk bases, retaining open meadow gaps.
    for x,y,w,h in [(0,428,117,39),(192,449,91,31),(345,420,144,48),(610,444,121,35),(775,430,87,38)]:
        q.poly(foliage_outline(x,y,w,h),'#9ab09e')
    return q.export()

def valley():
    q=Pixel(2592,1296)
    # Unequal mountain shoulders, rounded hill runs and broad mist gaps.
    far=[(0,172),(39,163),(61,146),(91,142),(117,151),(147,136),
        (178,111),(199,107),(221,118),(253,130),(288,125),(313,105),
        (335,101),(361,119),(398,135),(429,134),(462,117),(489,92),
        (508,87),(530,102),(552,119),(579,123),(606,111),(634,108),
        (660,129),(697,138),(728,135),(753,146),(789,152),(819,165),(863,172)]
    q.poly(far+[(863,431),(0,431)],'#a9bbab')
    q.poly([(0,247),(37,238),(73,225),(105,222),(146,231),(181,228),
        (214,214),(251,201),(280,203),(316,216),(355,223),(391,220),
        (431,204),(465,198),(499,205),(536,223),(576,229),(616,218),
        (648,205),(678,209),(709,220),(747,224),(789,235),(831,242),
        (863,247),(863,431),(0,431)],'#97ae9c')
    q.poly([(0,298),(75,289),(141,291),(213,282),(281,280),(356,290),
        (435,280),(503,288),(568,293),(642,279),(712,283),(783,290),
        (863,294),(863,310),(781,304),(701,299),(620,300),(536,309),
        (458,301),(371,306),(294,299),(207,301),(109,308),(0,311)],'#b4c3b7')
    return q.export()

def assets():
    """Only the 28 modules used by the one approved composition, in sheet order."""
    out=dict(flower_tree_small=small_tree(),flowers_white=white_flowers(),
        decor_mushrooms=decor_mushrooms(),meadow_ridge_far=far_ridge(),
        creek_bank=creek_bank(),meadow_lip_0=lip(0),meadow_lip_1=lip(1),
        sign_village=base.plaque(216,72,['VÂN KHÊ THÔN','←']),
        sign_bamboo=base.plaque(216,72,['TRÚC ẢNH LÂM','→']))
    out.update({f'flower_tree_{k}':branching_tree(k) for k in ['wide','leaning','branches','bloom','ancient']})
    out.update({f'flower_carpet_{k}':flower_carpet(i) for i,k in enumerate(['white','pink','lilac'])})
    out.update(short_meadow_grass=short_grass(),tall_meadow_reeds=reeds(),rock_flower_outcrop=stone_flower_cluster(),meadow_cliff_0=cliff(),meadow_cliff_1=cliff(1),root_curtain=roots(),distant_flower_grove=flower_grove(),mist_valley=valley())
    out.update({f'meadow_lower_cap_{i}':lower_cap(i) for i in range(3)})
    return out
