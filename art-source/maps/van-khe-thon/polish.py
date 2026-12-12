"""Review02 material/shape pass over the existing original modular architecture.

Coordinates below are authored pixel clusters, not sampled NSO pixels or noise.
The original recipes/roots remain in scene.json; baseline_draw owns Review01.
"""
from PIL import Image, ImageChops, ImageDraw
from draw import Pixel, P

P.update({
    'roof_mid':'#526966','roof_glaze':'#85998b','roof_worn':'#64776a',
    'wood_shadow':'#514332','wood_honey':'#b69462','wall_lit':'#a48153',
    'stone_warm':'#92816a','forge_glow':'#aa7045','iron_edge':'#d0c8a8',
    'earth_base':'#99714e','earth_shade':'#916a4b','earth_band':'#a27a54',
    'earth_light':'#ac845b','earth_dark':'#805e44','earth_rock':'#968371',
    'earth_rock_dark':'#7b6b5b','earth_rock_light':'#ad9980',
    'ridge_far':'#afc0b0','ridge_shadow':'#a0b4a7','ridge_lit':'#becbbb',
    'forest_far':'#a5b79e','forest_shadow':'#97ad98',
    'bamboo_back':'#688469','bamboo_back_dark':'#59755f','bamboo_back_light':'#8da17b',
})


def low(im):
    q=Pixel(*im.size);q.im=im.resize((im.width//3,im.height//3),Image.Resampling.NEAREST)
    q.d=ImageDraw.Draw(q.im);return q


def roof(im,kind):
    q=low(im);mask=q.im.getchannel('A');q.rect((0,0,23,31),'roof_ink')
    q.rect((0,2,23,26),'roof_mid')
    # Three overlapping pantile courses: raised left barrel, recessed seam,
    # irregular glaze highlights and a dark lip under each exposed course.
    for row,y in enumerate([4,11,18]):
        q.rect((0,y,23,y+6),'roof_dark')
        for i,x in enumerate(range(-3+(row%2)*2,26,4)):
            q.poly([(x,y+1),(x+1,y),(x+3,y),(x+3,y+4),(x+2,y+5),(x,y+5)],'roof')
            q.line([(x+1,y+1),(x+1,y+3)],'roof_light')
            q.line([(x+3,y+1),(x+3,y+5)],'roof_deep')
            q.rect((x,y+5,x+2,y+5),'roof_ink')
            if (i+row)%4==1:q.rect((x+1,y+1,x+2,y+1),'roof_glaze')
            if (i*2+row)%5==2:q.line([(x+1,y+3),(x+2,y+4)],'roof_worn')
        q.line([(0,y+6),(23,y+6)],'roof_deep')
    q.rect((0,25,23,26),'roof_light');q.line([(0,25),(23,25)],'roof_glaze')
    q.rect((0,27,23,28),'roof_deep');q.rect((0,29,23,30),'wood_shadow')
    q.line([(0,31),(23,31)],'roof_ink')
    if kind=='middle':
        q.rect((0,0,23,3),'roof_deep');q.line([(0,1),(23,1)],'roof_light')
        for x in [1,9,17]:
            q.rect((x,0,x+3,2),'roof');q.line([(x,0),(x+2,0)],'roof_glaze')
    elif kind=='left':
        q.line([(0,24),(3,24),(8,19),(12,13),(18,5),(22,2),(23,2)],'roof_ink',2)
        q.line([(2,24),(6,22),(11,16),(18,6),(22,4)],'roof_light')
        q.line([(3,28),(7,28),(12,27)],'roof_deep')
    else:
        q.line([(0,2),(2,2),(7,5),(12,13),(16,19),(21,24),(23,24)],'roof_ink',2)
        q.line([(1,4),(5,6),(11,17),(17,24),(21,25)],'roof')
    q.im.putalpha(mask);return q.export()


def wall(im):
    q=low(im)
    # Shaded top and sill, offset panels and restrained knots; still the same
    # 72px reusable panel. No need to enlarge the buildings or player.
    q.rect((0,0,23,6),'wood_shadow');q.rect((0,7,23,9),'timber_dark')
    for x in [1,7,13,19]:
        q.rect((x,11,x+3,47),'wall_lit' if x in [1,13] else 'wood_warm')
        q.line([(x,12),(x,44)],'timber_light')
        q.line([(x+3,13),(x+3,46)],'wood_core')
    q.rect((0,48,23,55),'timber_dark');q.line([(0,48),(23,48)],'wood_honey')
    q.line([(0,53),(23,53)],'wood_shadow')
    for x,y in [(4,20),(15,34)]:
        q.line([(x,y),(x+1,y-2),(x+2,y),(x+1,y+2),(x,y)],'wood_core')
    q.rect((0,9,23,10),'timber_deep');q.line([(1,9),(22,9)],'wood_honey')
    return q.export()


def eave():
    q=Pixel(72,30);q.rect((0,0,23,9),'timber_deep')
    q.rect((0,1,23,2),'timber_light');q.rect((0,4,23,5),'wood_core')
    for x in [2,10,18]:
        q.poly([(x,2),(x+3,2),(x+3,7),(x+1,9),(x,8)],'timber_dark')
        q.line([(x,3),(x,7),(x+1,7)],'timber_light')
    return q.export()


def bracket():
    q=Pixel(72,60)
    q.poly([(1,0),(22,0),(21,3),(18,3),(14,6),(11,10),(7,11),(6,19),(1,19)],'timber_deep')
    q.poly([(2,2),(19,2),(15,4),(11,8),(5,10),(4,17),(2,17)],'timber')
    q.line([(3,3),(14,3),(9,7),(4,8)],'wood_honey')
    q.rect((1,1,4,4),'timber_light');q.rect((2,2,3,3),'iron_dark')
    return q.export()


def window(im):
    q=low(im);q.rect((0,0,23,23),'wood_shadow');q.rect((3,3,20,20),'timber_deep')
    for y in [4,10,16]:
        for x in [4,10,16]:
            q.rect((x,y,x+3,y+3),'linen_dark' if y==4 else 'linen')
            q.line([(x,y+3),(x+3,y+3)],'linen_light')
    q.rect((0,0,23,1),'timber_tip');q.rect((0,2,1,22),'wood_honey')
    q.rect((1,21,23,23),'timber_dark');q.line([(1,21),(22,21)],'timber_light')
    return q.export()


def door(im):
    q=low(im);q.rect((0,0,23,47),'wood_shadow');q.rect((3,4,20,44),'timber_deep')
    q.rect((5,5,18,44),'black');q.rect((1,1,22,3),'timber');q.line([(1,1),(22,1)],'timber_tip')
    q.rect((1,4,2,43),'wood_honey');q.rect((21,4,22,43),'timber_dark')
    # Rolled cloth at lintel + pulled side curtains instead of a flat cutout.
    q.rect((4,4,19,7),'linen_dark');q.line([(4,5),(18,5)],'linen')
    q.poly([(4,8),(8,8),(8,20),(6,29),(4,32)],'linen')
    q.line([(5,9),(6,19),(5,27)],'linen_light')
    q.poly([(16,8),(19,8),(19,31),(16,27),(15,18)],'linen_dark')
    q.line([(17,9),(16,19),(17,26)],'linen')
    for x in [5,17]:q.line([(x-1,24),(x+1,24)],'timber_dark')
    q.rect((1,44,22,47),'stone_dark');q.line([(1,44),(21,44)],'stone_tip')
    q.rect((4,45,19,46),'stone');return q.export()


def forge_frame(im):
    q=low(im)
    q.rect((12,5,106,48),'wood_shadow')
    for x in range(14,106,8):
        q.rect((x,7,x+5,45),'timber_dark');q.line([(x+1,11),(x+1,36)],'wood_core')
    q.rect((12,5,106,12),'timber_deep')
    # Masonry hearth backing carries soot above the furnace, warm facing below.
    q.poly([(15,47),(15,31),(20,25),(25,15),(37,15),(43,27),(47,35),(47,47)],'coal')
    q.rect((12,47,107,58),'stone_ink')
    for row,y in enumerate([48,54]):
        for x in range(13+(row%2)*6,105,15):
            q.rect((x,y,min(x+12,105),y+3),'stone_dark');q.line([(x,y),(min(x+10,105),y)],'stone_warm')
    for x in [8,106]:
        q.rect((x,4,x+5,58),'timber_deep');q.rect((x+1,5,x+3,56),'timber')
        q.line([(x+1,7),(x+1,53)],'wood_honey')
        q.rect((x-1,12,x+6,15),'wood_shadow');q.line([(x,12),(x+5,12)],'timber_light')
        q.rect((x-2,58,x+8,63),'stone_ink');q.rect((x-1,59,x+7,61),'stone_dark')
        q.line([(x-1,59),(x+7,59)],'stone_light')
    q.rect((8,0,111,4),'timber_deep');q.line([(9,1),(109,1)],'timber_light')
    for x,dx in [(14,1),(104,-1)]:
        q.poly([(x,5),(x+13*dx,5),(x,18)],'timber_deep')
        q.line([(x+dx,6),(x+8*dx,6),(x+dx,13)],'timber_light')
    return q.export()


def furnace(im):
    q=low(im)
    # Existing stone silhouette and fire are retained; articulated voussoirs
    # and reflected ember light identify hot stone rather than a green oval.
    for x,y,w in [(8,5,4),(15,3,4),(22,8,3),(4,15,3),(24,19,2)]:
        q.line([(x,y),(x+w,y+1)],'stone_tip')
        q.line([(x,y+2),(x+w-1,y+3)],'stone_dark')
    q.line([(7,18),(7,27)],'forge_glow');q.line([(24,19),(24,27)],'fire_dark')
    q.rect((9,29,22,30),'forge_glow');q.line([(11,29),(18,29)],'fire_light')
    q.poly([(11,26),(12,22),(14,25),(16,18),(18,24),(21,22),(20,27)],'fire')
    q.poly([(13,27),(15,23),(17,25),(18,27)],'fire_light');q.rect((15,25,16,27),'fire_tip')
    return q.export()


def anvil(im):
    q=low(im)
    q.line([(2,3),(9,1),(27,1)],'iron_edge');q.line([(9,4),(23,4)],'iron')
    q.line([(12,6),(12,8),(22,8)],'iron_dark');q.line([(14,5),(20,5)],'iron_light')
    q.line([(3,4),(7,4)],'forge_glow')
    for x in [11,16,21]:q.line([(x,13),(x-1,18)],'wood_core')
    q.rect((8,18,23,19),'iron_dark');q.line([(9,18),(21,18)],'iron')
    return q.export()


def tub():
    q=Pixel(66,60)
    q.poly([(1,4),(4,1),(17,1),(20,4),(19,17),(16,19),(5,19),(2,16)],'timber_deep')
    q.poly([(3,6),(18,6),(17,16),(15,17),(6,17),(4,15)],'timber')
    for x in [5,9,13,17]:q.line([(x,7),(x-1,16)],'wood_core')
    q.oval((2,1,19,7),'iron_dark');q.oval((4,2,17,5),'jar_dark')
    q.line([(5,3),(11,3)],'jar_light');q.rect((3,11,18,12),'iron_dark')
    q.line([(4,11),(17,11)],'iron');q.line([(5,16),(15,17)],'timber_light')
    return q.export()


def firewood():
    q=Pixel(78,54)
    for x,y,w in [(2,12,18),(7,7,17),(2,3,17)]:
        q.poly([(x,y),(x+w,y-1),(x+w+2,y+2),(x+w,y+5),(x,y+5)],'timber_deep')
        q.line([(x+3,y+1),(x+w,y)],'timber_light')
        q.oval((x,y,x+5,y+5),'wood_honey');q.line([(x+2,y+1),(x+3,y+3),(x+2,y+4)],'wood_core')
    q.line([(9,2),(10,16)],'linen_dark');return q.export()


def shelf():
    q=Pixel(90,108);q.rect((1,1,28,35),'timber_deep');q.rect((3,3,26,32),'wood_shadow')
    for x in [2,26]:q.rect((x,3,x+1,34),'timber_light')
    for y in [14,28]:
        for i,x in enumerate([5,13,21]):
            q.poly([(x,y-7),(x+4,y-7),(x+5,y-5),(x+5,y-1),(x-1,y-1),(x-1,y-5)],'clay_dark' if i%2 else 'jar_dark')
            q.rect((x,y-6,x+3,y-2),'clay' if i%2 else 'jar')
            q.rect((x,y-8,x+3,y-7),'linen_dark');q.rect((x+1,y-4,x+2,y-3),'linen')
        q.rect((2,y,27,y+2),'timber');q.line([(3,y),(26,y)],'wood_honey')
    q.rect((1,0,28,2),'timber');q.line([(2,0),(27,0)],'timber_tip')
    return q.export()


def herb_bundle():
    q=Pixel(90,60);q.line([(2,1),(27,1)],'wood_faded')
    for i,(x,y) in enumerate([(5,5),(14,8),(24,4)]):
        q.line([(x,1),(x,y+3)],'linen_dark')
        for dx,dy in [(-3,6),(2,9),(-1,12),(4,5)]:
            q.line([(x,y),(x+dx,y+dy)],'leaf_dark')
            q.poly([(x+dx,y+dy-4),(x+dx+2,y+dy-2),(x+dx+1,y+dy+2),(x+dx-1,y+dy)],'herb' if i!=1 else 'linen_dark')
        q.line([(x-1,y+1),(x+1,y+1)],'linen')
    return q.export()


def awning():
    q=Pixel(144,60)
    q.poly([(3,0),(43,0),(47,12),(45,15),(1,15),(0,12)],'wood_shadow')
    q.poly([(4,1),(42,1),(45,11),(2,11)],'linen_dark')
    for x in range(4,43,6):
        q.poly([(x,2),(x+2,2),(x+4,11),(x+1,11)],'linen')
    q.rect((1,12,46,14),'timber_dark');q.line([(2,12),(45,12)],'wood_honey')
    for x,dx in [(4,1),(42,-1)]:q.line([(x,15),(x,19),(x+5*dx,15)],'timber_deep',2)
    return q.export()


def lamp():
    q=Pixel(36,72);q.line([(5,0),(5,6)],'iron_dark')
    q.poly([(2,7),(4,5),(8,5),(10,7),(9,18),(3,18)],'timber_deep')
    q.rect((4,8,7,16),'linen_dark');q.rect((4,10,6,15),'fire_light')
    q.rect((5,11,6,14),'fire_tip');q.rect((2,7,10,8),'timber_light')
    q.rect((2,18,10,19),'timber_light');q.line([(5,20),(5,23)],'timber_dark')
    return q.export()


def bench():
    q=Pixel(126,66)
    for x in [4,34]:
        q.rect((x,13,x+3,21),'timber_deep');q.rect((x+1,15,x+2,20),'timber')
    q.rect((1,9,40,14),'timber_deep');q.rect((2,9,39,11),'timber')
    q.line([(3,9),(38,9)],'wood_honey');q.line([(5,11),(17,11),(19,10),(31,10)],'wood_core')
    q.line([(6,18),(35,18)],'timber_dark');return q.export()


def carrying_baskets():
    q=Pixel(132,96);q.line([(1,3),(12,1),(26,2),(42,5)],'timber_deep',2)
    q.line([(3,2),(12,0),(26,1),(39,4)],'wood_honey')
    for x in [7,33]:
        q.line([(x,4),(x-4,20),(x+5,20),(x+1,4)],'linen_dark')
        q.poly([(x-6,18),(x+7,18),(x+5,30),(x-4,30)],'timber_deep')
        q.poly([(x-4,20),(x+5,20),(x+3,28),(x-3,28)],'timber')
        for y in [22,25,28]:q.line([(x-3,y),(x+3,y)],'timber_light')
        for dx in [-2,1,4]:q.line([(x+dx,20),(x+dx-1,28)],'wood_core')
    return q.export()


def bamboo(which):
    q=Pixel(288,288)
    stems=([(18,11,21,95),(34,0,31,95),(55,17,59,95),(72,6,69,95)] if which==0 else
           [(22,24,26,95),(49,7,46,95),(62,0,66,95)])
    for i,(x,y,xx,yy) in enumerate(stems):
        q.line([(x,y),(xx,yy)],'bamboo_back_dark',3);q.line([(x-1,y+1),(xx-1,yy)],'bamboo_back',1)
        for j,by in enumerate(range(y+5,94,13)):
            bx=round(x+(xx-x)*(by-y)/(yy-y))
            q.line([(bx-2,by),(bx+1,by)],'bamboo_back_light')
            if j%2==0:
                direction=1 if (j+i+which)%2 else -1
                endx=bx+direction*(12+(j%3)*3);endy=by-9
                q.line([(bx,by+1),(endx,endy)],'bamboo_back_dark')
                for t in [4,9,14]:
                    lx=bx+direction*t;ly=by-t//2
                    q.poly([(lx,ly),(lx+direction*5,ly-7),(lx+direction*4,ly-2),(lx,ly+2)],'bamboo_back')
                    q.poly([(lx+direction,ly),(lx+direction*7,ly+1),(lx+direction*3,ly+3)],'bamboo_back_light')
    return q.export()


def strata(which):
    q=Pixel(720,288)
    shapes=[[(0,26),(18,22),(39,25),(61,19),(88,21),(114,14),(142,17),(160,13),(189,18),(214,15),(239,20),(218,30),(185,29),(156,34),(125,29),(99,35),(65,31),(41,36),(19,32)],
            [(0,45),(24,39),(44,41),(63,35),(90,39),(109,31),(132,33),(155,29),(178,33),(202,25),(239,30),(223,36),(191,37),(173,43),(142,40),(115,47),(89,43),(61,49),(36,46),(16,50)],
            [(0,67),(30,61),(50,64),(77,57),(104,59),(128,51),(154,54),(183,49),(210,53),(239,48),(225,58),(201,59),(178,65),(145,61),(118,68),(91,64),(66,70),(36,68),(18,73)]]
    for i,shape in enumerate(shapes):
        offset=[0,9,-6][which]
        q.poly([(x,y+offset) for x,y in shape],'earth_shade' if i!=1 else 'earth_band')
        # Broken, long sediment seams: clustered and directional, never dots.
        for x,y,w in [(23,28+i*20,22),(96,27+i*17,37),(166,24+i*18,31)]:
            y+=offset
            q.line([(x,y),(x+w//3,y-2),(x+w,y-1)],'earth_light' if i==1 else 'earth_band')
    for x,y,w in [(44,52,12),(159,36,17),(190,73,10)]:
        y+=[0,5,-4][which]
        q.poly([(x,y),(x+4,y-2),(x+w,y-1),(x+w+3,y+2),(x+3,y+3)],'earth_dark')
        q.line([(x+3,y),(x+w,y)],'earth_band')
    return q.export()


def embedded_stones():
    q=Pixel(216,144)
    for x,y,w,h in [(4,22,19,9),(27,11,25,14),(48,28,21,10),(18,37,13,6)]:
        q.poly([(x,y),(x+4,y-h),(x+w-6,y-h-2),(x+w,y-4),(x+w-2,y+2),(x+4,y+3)],'earth_dark')
        q.poly([(x+2,y-2),(x+5,y-h+1),(x+w-7,y-h),(x+w-3,y-4),(x+w-5,y),(x+5,y+1)],'earth_rock')
        q.line([(x+5,y-h+1),(x+w-8,y-h)],'earth_rock_light')
        q.poly([(x+w-9,y-h+2),(x+w-3,y-4),(x+w-5,y),(x+7,y+1)],'earth_rock_dark')
        q.line([(x-1,y+4),(x+8,y+5),(x+w+4,y+3)],'earth_band')
    return q.export()


def roots():
    q=Pixel(360,216)
    paths=[[(62,0),(59,12),(64,23),(58,35),(47,43),(46,54),(34,65)],
           [(61,12),(77,21),(82,34),(96,42),(98,55)],
           [(59,34),(69,40),(73,53),(82,61)],
           [(48,44),(34,43),(27,54),(17,57)]]
    for i,pts in enumerate(paths):
        q.line(pts,'earth_dark',3 if i==0 else 2)
        q.line([(x-1,y) for x,y in pts],'earth_band')
    return q.export()


def contact_shadow():
    q=Pixel(144,24)
    q.poly([(0,2),(10,0),(29,1),(47,0),(47,3),(39,4),(33,7),(24,5),(13,6),(5,4),(0,5)],'earth_dark')
    q.line([(2,4),(12,5),(19,4)],'earth_shade');return q.export()


def mountain(which):
    q=Pixel(1152,648)
    paths=[[(0,154),(25,149),(48,129),(60,125),(69,100),(77,97),(84,100),(92,82),(104,80),(116,86),(129,113),(150,124),(168,125),(182,113),(197,108),(207,77),(213,73),(219,74),(223,57),(231,54),(240,57),(252,84),(263,91),(279,121),(301,134),(328,139),(353,149),(383,154)],
           [(0,154),(27,148),(49,140),(67,125),(79,123),(88,109),(103,104),(118,111),(131,123),(151,128),(172,118),(186,93),(197,89),(206,94),(215,107),(226,103),(234,80),(240,76),(249,78),(257,71),(264,74),(275,104),(286,113),(302,131),(325,136),(348,148),(383,154)],
           [(0,154),(28,147),(51,125),(72,119),(84,97),(91,94),(96,95),(101,65),(110,60),(122,63),(132,80),(141,85),(146,105),(165,123),(182,127),(201,120),(217,104),(232,98),(245,101),(258,121),(281,125),(299,142),(328,144),(351,149),(383,154)],
           [(0,154),(24,146),(43,141),(62,134),(78,116),(93,111),(108,117),(123,135),(147,139),(163,123),(175,117),(186,98),(199,95),(212,105),(226,126),(244,130),(264,116),(277,99),(286,95),(298,100),(312,127),(333,142),(354,148),(383,154)]]
    pts=paths[which];q.poly(pts+[(383,215),(0,215)],'far')
    for i in range(6,len(pts)-4,5):
        x,y=pts[i]
        q.poly([(x,y+3),(x+5,y+10),(x+7,y+30),(x+18,y+49),(x+10,y+56),(x+2,y+39),(x-3,y+22)],'far_dark')
        q.line([(x-2,y+6),(x-1,y+17),(x-3,y+26)],'far_light')
        q.line([(x+3,y+27),(x+6,y+33),(x+5,y+39)],'far')
    q.poly([(0,185),(31,181),(60,183),(95,176),(130,183),(165,178),(202,188),(239,180),(277,186),(313,178),(350,183),(383,185),(383,215),(0,215)],'far_light')
    return q.export()


def grove(which):
    q=Pixel(864,432)
    # Broadleaf crowns have unequal mass and branching gaps, rather than a
    # repeating row of circles. Edges share a quiet low saddle for tiling.
    groups=[[(33,64,23,22),(62,60,21,19),(109,45,34,27),(153,59,25,24),(210,35,33,29),(248,58,26,23)],
            [(25,69,18,21),(69,39,30,27),(108,51,25,22),(166,66,30,22),(212,54,24,23),(251,43,25,25)],
            [(33,47,24,24),(79,60,24,22),(132,63,32,25),(175,36,29,28),(222,49,26,24),(263,71,17,19)]][which]
    q.poly([(0,100),(12,96),(30,96),(60,86),(91,91),(118,83),(153,92),(182,88),(218,93),(255,92),(275,96),(287,100),(287,143),(0,143)],'grove')
    for i,(x,y,w,h) in enumerate(groups):
        pts=[(x-w,y+12),(x-w+3,y+5),(x-w//2,y+3),(x-6,y-3),(x+6,y-1),(x+12,y+4),(x+w-4,y+7),(x+w,y+16),(x+w-5,y+h),(x+5,y+h+4),(x-9,y+h),(x-w+4,y+h-1)]
        q.poly(pts,'grove_dark')
        q.poly([(a,b-4) for a,b in pts[:-3]]+[(x+6,y+h-1),(x-10,y+h-4),(x-w+5,y+h-5)],'grove')
        q.line([(x-8,y+10),(x-14,y+15),(x-23,y+16)],'grove_light')
        q.poly([(x+6,y+18),(x+17,y+15),(x+24,y+21),(x+20,y+29),(x+5,y+31),(x-3,y+26)],'grove_dark')
        q.line([(x,y+h+1),(x-2,y+h+13),(x+1,y+59)],'grove_dark',2)
    q.poly([(0,128),(28,122),(61,128),(98,119),(131,128),(165,122),(207,130),(249,123),(287,128),(287,143),(0,143)],'grove_light')
    # A shared quiet saddle at each join; leaf highlights must not spill over
    # this edge when a smaller crown sits near the end of a variant.
    for x in [0,287]:
        q.rect((x,0,x,143),(0,0,0,0));q.rect((x,100,x,127),'grove');q.rect((x,128,x,143),'grove_light')
    return q.export()


def ridge_far():
    q=Pixel(1152,648)
    pts=[(0,150),(21,143),(40,125),(62,119),(83,102),(109,98),(130,81),(145,78),(162,87),(184,107),(207,110),(232,122),(258,110),(276,93),(292,90),(307,101),(325,126),(350,140),(383,150)]
    q.poly(pts+[(383,215),(0,215)],'ridge_far')
    for x,y in [(135,84),(281,98),(70,122)]:
        q.poly([(x,y),(x+12,y+14),(x+16,y+38),(x+32,y+53),(x+16,y+48),(x+3,y+32)],'ridge_shadow')
    q.poly([(0,187),(47,176),(96,181),(144,171),(193,185),(239,175),(287,185),(336,176),(383,187),(383,215),(0,215)],'ridge_lit')
    return q.export()


def canopy(im):
    q=low(im);mask=q.im.getchannel('A');q.rect((0,0,143,89),'leaf_ink')
    # Connected, overlapping leaf shelves follow branch direction. Bright
    # patches vary in size; no identical illuminated circles or salt-and-pepper.
    shelves=[(5,43,26,19),(19,27,32,24),(36,13,36,27),(60,5,30,25),
             (85,14,33,28),(109,27,29,26),(99,47,34,27),(72,48,32,29),
             (42,44,33,28),(18,54,30,23),(48,66,26,19),(80,67,29,18),
             (47,28,41,29),(79,33,35,26)]
    for i,(x,y,w,h) in enumerate(shelves):
        q.poly([(x,y+9),(x+5,y+3),(x+12,y),(x+w-8,y+2),(x+w,y+11),
                (x+w-4,y+h-4),(x+w-13,y+h),(x+10,y+h-3),(x+3,y+h-7)],'leaf_deep')
        q.poly([(x+2,y+8),(x+7,y+4),(x+14,y+3),(x+w-9,y+5),(x+w-3,y+11),
                (x+w-8,y+h-8),(x+17,y+h-6),(x+8,y+h-9)],'leaf_dark')
        q.poly([(x+4,y+8),(x+10,y+4),(x+17,y+5),(x+20,y+8),(x+w-9,y+7),
                (x+w-5,y+11),(x+17,y+13),(x+11,y+11),(x+6,y+13)],'leaf')
        for j,(dx,dy) in enumerate([(8,6),(15,8),(5,12),(21,12),(13,16)]):
            if dx>w-5 or dy>h-3:continue
            q.poly([(x+dx-2,y+dy+1),(x+dx,y+dy-2),(x+dx+4,y+dy-1),
                    (x+dx+2,y+dy+1),(x+dx+5,y+dy+3),(x+dx,y+dy+2)],'leaf_light' if j<2 else 'leaf')
            if (i+j)%4==0:q.line([(x+dx,y+dy-1),(x+dx+2,y+dy-1)],'leaf_tip')
        q.line([(x+8,y+h-7),(x+12,y+h-8),(x+15,y+h-6)],'leaf_dark')
    q.im.putalpha(mask);return q.export()


def refine(assets):
    for kind in ['left','middle','right']:assets['roof_'+kind]=roof(assets['roof_'+kind],kind)
    for name,fn in [('wall_panel',wall),('lattice_window',window),('door_curtain',door),
                    ('forge_frame',forge_frame),('furnace',furnace),('anvil',anvil)]:assets[name]=fn(assets[name])
    assets['banyan_canopy']=canopy(assets['banyan_canopy'])
    assets.update({'eave_shadow':eave(),'porch_bracket':bracket(),'quench_tub':tub(),
                   'firewood':firewood(),'medicine_shelf':shelf(),'hanging_herbs':herb_bundle(),
                   'linen_awning':awning(),'oil_lamp':lamp(),'rest_bench':bench(),
                   'carrying_baskets':carrying_baskets(),'embedded_stones':embedded_stones(),
                   'earth_roots':roots(),'earth_contact':contact_shadow(),'ridge_far':ridge_far()})
    for i in range(2):assets[f'bamboo_back_{i}']=bamboo(i)
    for i in range(3):assets[f'earth_strata_{i}']=strata(i);assets[f'grove_{i}']=grove(i)
    for i in range(4):assets[f'mountain_{i}']=mountain(i)
    return assets
