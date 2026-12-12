"""Original wild-bamboo modules; approved Forest palette and 3px pixel clusters."""
import importlib.util, hashlib
from pathlib import Path
from PIL import Image,ImageDraw,ImageChops
ROOT=Path(__file__).resolve().parents[3]
spec=importlib.util.spec_from_file_location('map04_forest_palette',ROOT/'art-source/maps/van-khe-thon/draw.py')
base=importlib.util.module_from_spec(spec);spec.loader.exec_module(base)
Pixel=base.Pixel;P=base.P
SOURCE_INPUTS=['art-source/maps/van-khe-thon/draw.py']+[f'art/maps/suong-hoa-nguyen/sprites/meadow_lower_cap_{i}.png' for i in range(3)]+[f'art-source/maps/truc-anh-lam/rock-mass/{n}.png' for n in ['cliff_wall','cliff_bands','rock_face','moss_rocks','moss_outcrop']]

def spray(q,x,y,dx=30,dy=-9,far=False):
    dark,body,light=('#718f82','#809e8c','#99ad96') if far else ('#2d4937','#63834e','#a0b771')
    sign=1 if dx>0 else -1
    q.line([(x,y),(x+dx//2,y+dy//2-2),(x+dx,y+dy)],dark,2)
    # A fan of long lanceolate blades, with differently directed tips rather
    # than a regular fishbone. Each blade has a dark rim and a broad lit face.
    for i,(t,lx,ly) in enumerate([(1,6,-17),(3,13,19),(4,16,-18),(6,25,14),(8,23,-9),(9,28,7)]):
        ax=x+dx*t//10;ay=y+dy*t//10;vx=lx*sign;vy=ly
        px=round(-vy*.16);py=round(vx*.16)
        cx=ax+round(vx*.42);cy=ay+round(vy*.42)
        q.poly([(ax,ay),(cx+px,cy+py),(ax+vx,ay+vy),(cx-px,cy-py)],dark)
        q.poly([(ax+sign,ay),(cx+round(px*.65),cy+round(py*.65)),(ax+vx,ay+vy),(cx-round(px*.6),cy-round(py*.6))],body)
        if i%3!=1:q.poly([(ax+sign,ay-1),(cx,cy-1),(ax+round(vx*.76),ay+round(vy*.76)),(cx-round(px*.5),cy-round(py*.5))],light)

def culm(q,path,width=6,leaf_nodes=(),far=False):
    ink,dark,body,lit,node=('#7f998c','#87a28f','#94ab96','#adc0a6','#a5b99f') if far else ('#2d4536','#3e5c42','#648254','#92a66e','#acb58a')
    # Segmented natural bend; nodes and highlight follow each local stalk section.
    for i,((x,y),(xx,yy)) in enumerate(zip(path,path[1:])):
        r=max(1,width//2-(len(path)-2-i)//4)
        q.poly([(x-r,y),(x+r,y),(xx+r,yy),(xx-r,yy)],ink)
        q.poly([(x-r+1,y),(x+r-1,y),(xx+r-1,yy),(xx-r+1,yy)],dark)
        q.line([(x-1,y),(xx-1,yy)],body,max(1,width//2))
        q.line([(x-r+1,y),(xx-r+1,yy)],lit)
        q.line([(x-r-1,y+1),(x+r+1,y+1)],ink,2)
        q.line([(x-r,y),(x+r,y)],node)
        if not far:
            q.line([(x-r,y+2),(x+r-1,y+2)],'#526844')
            q.line([(x+1,y+7),(x+1,min(y+17,yy-3))],'#74885a')
        if i in leaf_nodes:
            side=-1 if i%2 else 1
            spray(q,x,y,side*(28+i%3*5),-9,far)
            spray(q,x+side*13,y-5,side*23,-15,far)
    x,y=path[-1];q.line([(x-width//2,y),(x+width//2,y)],dark)

def bamboo(kind):
    sizes={'tall':(864,1296),'lean':(1008,1152),'thin':(648,1200),'young':(288,432),'low':(576,504),'ancient':(1152,1584)}
    w,h=sizes[kind];q=Pixel(w,h);W,H=w//3,h//3;cx=W//2
    recipes={
      'tall':[(cx-54,22,-17,7),(cx-17,3,12,9),(cx+18,47,-11,6),(cx+57,33,19,7)],
      'lean':[(cx-54,18,-61,7),(cx-17,40,-20,8),(cx+16,3,69,7),(cx+55,76,35,5)],
      'thin':[(cx-53,42,-13,4),(cx-23,3,19,4),(cx+11,63,-10,5),(cx+42,25,22,4)],
      'young':[(cx-24,33,-15,4),(cx,9,12,5),(cx+21,41,14,3)],
      'low':[(cx-53,45,-26,5),(cx-21,8,-9,5),(cx+13,27,15,5),(cx+45,51,22,4)],
      'ancient':[(cx-66,19,-34,12),(cx-20,3,17,14),(cx+31,46,35,11),(cx+75,83,-3,9)]}
    for k,(bx,top,lean,width) in enumerate(recipes[kind]):
        count=5 if H<200 else 11
        path=[]
        for i in range(count+1):
            t=i/count;y=round(top+(H-1-top)*t)
            x=round(bx+lean*(1-t)**2+(2 if i%3==1 else 0))
            path.append((x,y))
        culm(q,path,width,range(1,count-1,2))
    # Root/rhizome feet remain compact; no foliage wall at actor height.
    radius=min(83,cx-2)
    q.poly([(cx-radius,H-1),(cx-radius*3//4,H-8),(cx-radius//3,H-5),(cx-14,H-11),(cx+9,H-6),(cx+radius//2,H-9),(cx+radius-5,H-1)],'leaf_deep')
    for x in [cx-58,cx-19,cx+29,cx+55]:
        q.line([(x-13,H-2),(x,H-5),(x+11,H-2)],'leaf')
    return q.export()

def forest(which):
    w,h=2592,2160 if which==0 else 1944;q=Pixel(w,h);H=h//3
    # Unequal groves, open gaps and crossing culms; different silhouettes per depth.
    groups=[(25,8),(135,6),(310,9),(507,6),(708,8)] if which==0 else [(31,5),(229,7),(470,5),(684,6)]
    for group,(x,count) in enumerate(groups):
        for j in range(count):
            bx=x+j*(12 if which==0 else 18);top=45+((j*37+group*61)%151)
            bend=[-19,7,25,-10,4][(j+group)%5];basey=H-1
            path=[(bx+bend,top),(bx+bend*3//4,top+72),(bx+bend//2,(top+basey)//2),(bx,basey)]
            if which==0:
                q.line(path,'#91ab9c',3)
                for y in range(top+30,H-20,61):
                    xx=bx+bend*(H-y)//(H-top);spray(q,xx,y,23 if j%2 else -25,-9,True)
            else:
                culm(q,path,4,[0,1,2],True)
    # Mist is a quiet opaque colour band behind gameplay, never over actors.
    return q.export()

def ridge():
    q=Pixel(2592,2160)
    q.poly([(0,193),(48,172),(86,164),(117,136),(149,129),(181,145),
        (212,152),(247,131),(279,93),(303,80),(328,98),(351,133),(391,158),
        (429,144),(458,124),(489,118),(522,139),(553,148),(584,125),
        (617,99),(642,112),(677,151),(715,163),(753,154),(792,180),(863,193),
        (863,719),(0,719)],'#9bb1a6')
    q.poly([(0,303),(78,286),(155,291),(239,261),(315,270),(395,289),
        (477,264),(555,279),(639,254),(718,273),(791,289),(863,303),
        (863,719),(0,719)],'#829e92')
    return q.export()

def leaf_litter():
    q=Pixel(432,42)
    for i,(x,y) in enumerate([(5,11),(12,9),(21,12),(33,7),(42,10),(49,12),(67,11),(90,9),(98,12),(113,8),(130,12)]):
        q.poly([(x-4,y),(x,y-2),(x+6,y+1),(x+2,y+3)],'#5e6545')
        q.line([(x-2,y),(x+4,y+1)],'#a39863' if i%3 else '#b2a578')
    q.line([(4,13),(36,12),(54,13),(69,12)],'leaf_dark')
    return q.export()

def fern():
    q=Pixel(288,144)
    for dx,dy in [(-35,-20),(-23,-32),(-8,-41),(12,-37),(31,-25),(40,-13)]:
        q.line([(47,47),(47+dx//2,47+dy*3//4),(47+dx,47+dy)],'leaf_deep',2)
        for i in range(2,9):
            x=47+dx*i//10;y=47+dy*i//10
            q.poly([(x,y),(x-8,y-4),(x-10,y-8),(x-2,y-4),(x+4,y-10),(x+5,y-4)],'leaf_dark')
            q.line([(x-7,y-6),(x-1,y-2),(x+3,y-7)],'leaf_light')
    q.line([(35,47),(45,45),(57,47)],'leaf_deep',2)
    return q.export()




def tapered_root(q,path,width=3):
    # Rounded bends and narrowing twigs; colours stay close to warm earth.
    for i,(a,b) in enumerate(zip(path,path[1:])):
        w=max(1,round(width*(1-i/len(path))))
        q.line([a,b],'#876447',w+1)
        q.line([(a[0]-1,a[1]),(b[0]-1,b[1])],'#a17a52',w)
        if i<2:q.line([(a[0]-1,a[1]),(b[0]-1,b[1])],'#ad8358')

def root_field(w,h,kind):
    q=Pixel(w,h)
    # Distinct authored branching systems, no repeated large lightning cracks.
    recipes=([[(23,0),(25,10),(31,24),(34,37),(33,49),(37,62),(43,73),(48,90),(51,105)],[(111,4),(106,19),(105,34),(111,46),(115,61),(113,76),(118,94)],[(229,0),(225,15),(216,29),(213,45),(216,58),(212,72),(215,87)]] if kind==0 else
       [[(18,0),(20,13),(27,31),(30,49),(27,66),(30,85),(39,105),(44,127),(43,151),(49,177)],[(88,2),(82,18),(80,35),(85,52),(91,66),(93,85),(88,105),(92,128),(98,146)],[(156,0),(153,13),(146,29),(144,47),(149,64),(146,83),(149,99),(158,119)]] if kind==1 else
       [[(35,0),(33,17),(39,34),(47,44),(51,61),(47,78),(51,91),(60,112),(61,135),(70,156)],[(115,0),(119,12),(116,29),(109,48),(110,66),(118,85),(124,110),(124,132)],[(166,2),(162,21),(165,40),(159,58),(161,76),(156,96),(160,117)]])
    if kind==3:recipes=[[(14,0),(22,16),(24,37),(18,54),(21,70),(30,89),(31,110),(28,133),(35,159)],[(100,1),(95,14),(98,30),(106,47),(109,68),(105,82),(107,105),(117,128)],[(177,2),(172,21),(174,45),(168,67),(170,88),(166,103),(170,124)]]
    if kind==2 and h==432:recipes=[[(round(x*1.4),round(y*.65)) for x,y in path] for path in recipes]
    for j,path in enumerate(recipes):
        tapered_root(q,path,3 if j==0 else 2)
        for k in [2,5]:
            if k>=len(path):continue
            x,y=path[k];dx=-1 if (j+k)%2 else 1
            tapered_root(q,[(x,y),(x+dx*8,y+6),(x+dx*12,y+17),(x+dx*13,y+25)],1)
    return q.export()

def roots():return root_field(864,432,0)

def fallen():
    q=Pixel(648,144)
    # Lying partly buried, deliberately slanted: decor, never a horizontal platform.
    culm(q,[(15,17),(51,22),(88,26),(126,31),(168,37),(204,43)],8,[])
    for x,y in [(47,34),(122,42),(186,47)]:q.poly([(x-13,y),(x-5,y-6),(x+2,y-3),(x+10,y)],'leaf_deep')
    return q.export()

def seal():
    q=Pixel(324,504)
    q.poly([(19,167),(16,152),(25,142),(26,39),(22,30),(31,19),(71,19),(84,31),(77,43),(78,141),(89,152),(87,167)],'stone_ink')
    q.poly([(26,145),(32,40),(70,40),(72,146),(82,155),(79,164),(25,164)],'stone_dark')
    q.poly([(33,42),(44,42),(42,145),(33,151),(29,159),(42,157),(46,164),(25,163)],'stone')
    q.poly([(26,30),(34,23),(66,23),(78,31),(70,37),(32,37)],'stone_light')
    # Chipped cap, lit split lip and deliberate chisel cuts: damaged scenery,
    # not a shrine, interact altar or magical effect.
    q.poly([(63,19),(71,19),(84,31),(76,34),(68,27)],'stone_ink')
    q.poly([(34,25),(41,24),(38,29),(30,31)],'stone')
    q.line([(67,48),(72,63),(67,76)],'stone_light')
    q.line([(34,114),(42,111),(40,120)],'stone_ink',2)
    q.line([(35,127),(42,123)],'stone_light')
    q.poly([(33,43),(43,43),(41,61),(44,69),(41,86),(44,99),(40,114),(42,128),(38,143),(34,147)],'#91947c')
    q.poly([(35,45),(40,44),(38,58),(35,62)],'#a5a58a')
    q.poly([(62,76),(68,74),(67,91),(70,98),(68,121),(64,126),(66,105),(62,96)],'#6e7564')
    for x,y in [(36,75),(35,101),(62,135)]:
        q.line([(x,y),(x+4,y-1),(x+7,y+1)],'#626a5a')
        q.line([(x+1,y+2),(x+4,y+2)],'#989a80')
    q.poly([(28,147),(32,140),(37,142),(41,152),(35,157),(29,155)],'#536a46')
    q.line([(30,146),(33,145),(36,149)],'#7c8c55')
    # Faded carving and a physical split, no aura or interactive quest glyph.
    q.line([(47,55),(61,55),(60,65),(49,65),(49,84),(63,84)],'stone_ink',2)
    q.line([(53,48),(53,94),(45,106),(54,119)],'stone_light')
    q.line([(68,22),(57,42),(64,66),(52,87),(59,108),(47,134),(49,163)],'stone_ink',3)
    q.line([(59,109),(54,124),(49,132)],'#75617c')
    q.poly([(20,163),(28,156),(36,160),(44,155),(58,160),(77,155),(90,163),(88,167),(20,167)],'leaf_deep')
    return q.export()

def brace():
    q=Pixel(216,216)
    q.poly([(0,0),(9,0),(71,62),(71,71),(62,71),(0,9)],'timber_deep')
    q.poly([(3,2),(8,2),(69,64),(68,68),(63,68),(3,8)],'timber')
    q.line([(5,3),(68,65)],'timber_light')
    q.line([(11,13),(29,31)],'wood_core')
    q.line([(41,43),(57,59)],'timber_dark')
    q.rect((4,4,6,6),'iron_dark');q.rect((63,63,65,65),'iron_dark')
    return q.export()

# Polish02: original silhouette modules, deliberately not scaled copies.
def wild_bamboo(which):
    q=Pixel(1152,1296 if which==0 else 1008);W,H=q.im.size
    recipes=([(70,24,-20,9),(88,6,-9,11),(111,47,28,8),(127,18,63,7),(145,82,81,6)] if which==0 else [(71,125,-54,7),(87,64,-40,8),(123,23,56,8),(150,61,49,6)])
    for j,(bx,top,lean,width) in enumerate(recipes):
        path=[(round(bx+lean*(1-i/9)**1.7),round(top+(H-1-top)*i/9)) for i in range(10)]
        culm(q,path,width,[0,1,2,4,6] if which==0 else [0,1,3,5])
        # An irregular upper crown; the lower actor-height band stays open.
        for i in [1,2,3]:
            x,y=path[i];spray(q,x,y,(-1 if (i+j)%2 else 1)*(39+j*3),-17)
    q.poly([(48,H-1),(61,H-9),(83,H-7),(95,H-14),(111,H-8),(147,H-11),(171,H-1)],'leaf_deep')
    q.line([(61,H-3),(90,H-6),(122,H-3),(149,H-5),(163,H-2)],'leaf')
    return q.export()



def scree():
    q=Pixel(432,126)
    for x,y,w,h in [(4,34,20,7),(32,22,29,19),(67,31,18,9),(92,27,32,14),(129,34,10,7)]:
        q.poly([(x,y+h),(x+3,y+1),(x+w-7,y-2),(x+w,y+h-2)],'stone_dark')
        q.poly([(x+3,y+1),(x+w-7,y-2),(x+w-2,y+6),(x+6,y+8)],'stone')
        q.line([(x+4,y+1),(x+w-8,y-1)],'stone_light')
    return q.export()

def root_mantle():return root_field(576,648,1)

def canopy_depth():
    q=Pixel(2592,1728)
    for cx,cy,w,h in [(31,70,110,77),(128,98,145,81),(248,56,162,105),(390,112,112,71),(509,68,151,106),(638,99,129,97),(788,58,153,111)]:
        cy+=110
        pts=[(cx-w//2,cy+13),(cx-w//3,cy-h//3),(cx-9,cy-h//2),(cx+15,cy-h//2+9),(cx+w//3,cy-h//3),(cx+w//2,cy),(cx+w//2-16,cy+28),(cx+w//4,cy+h//2),(cx-13,cy+h//2-8),(cx-w//3,cy+30)]
        q.poly(pts,'#6c8879')
        for dx,dy in [(-w//4,-14),(0,-22),(w//4,-3),(-w//6,17),(w//5,26)]:
            spray(q,cx+dx,cy+dy,27 if dx>=0 else -31,-8,True)
        q.line([(cx,cy+20),(cx-17,cy+87),(cx-10,575)],'#607a6a',5)
    return q.export()

def distant_cliffs():
    q=Pixel(2592,1944)
    for pts,c in [([(0,217),(74,175),(128,168),(159,103),(217,76),(247,121),(282,134),(333,114),(391,53),(426,42),(454,98),(481,108),(525,88),(575,135),(629,111),(674,150),(724,133),(793,203),(863,189),(863,647),(0,647)],'#9eafa4'),([(0,321),(59,285),(102,302),(155,221),(201,209),(247,244),(282,286),(347,239),(397,180),(449,184),(475,262),(539,247),(595,295),(657,237),(689,250),(739,317),(803,286),(863,331),(863,647),(0,647)],'#879c8f')]:q.poly(pts,c)
    for path in [[(218,91),(201,167),(209,233)],[(426,57),(413,128),(426,199),(408,249)],[(679,159),(657,210),(662,267)],[(150,248),(137,289),(142,343)]]:
        for i,(a,b) in enumerate(zip(path,path[1:])):q.line([a,b],'#8b9f93',max(1,4-i))
    # Quiet broken shelves in the distant cliffs; value contrast stays below
    # the near stone and does not draw cracks over the gameplay foreground.
    for x,y,w in [(177,182,33),(388,181,30),(630,241,28),(98,320,31)]:
        q.poly([(x,y),(x+w//3,y-3),(x+w,y-2),(x+w-4,y+2),(x+w//2,y+3),(x+3,y+2)],'#93a69a')
    for x,y,w in [(39,380,113),(299,338,151),(577,373,123)]:
        q.poly([(x,y+4),(x+17,y),(x+w//2,y+2),(x+w-13,y-1),(x+w,y+4),(x+w-8,y+8),(x+9,y+8)],'#9bafa2')
    return q.export()

def seal_rubble():
    q=Pixel(648,108)
    for x,y,w in [(6,27,33),(51,17,24),(119,21,37),(176,29,31)]:
        q.poly([(x,y+8),(x+3,y-5),(x+w-11,y-7),(x+w,y+6),(x+w-4,35),(x+2,35)],'stone_dark')
        q.poly([(x+4,y-4),(x+w-12,y-5),(x+w-3,y+5),(x+7,y+5)],'stone')
        q.line([(x+8,y-3),(x+w-13,y-4)],'stone_light')
    return q.export()

def edge_shade(which):
    q=Pixel(72,72)
    q.poly([(0,9),(5,11),(10,9),(16,12),(23,10),(23,15),(18,14),(13,16),(7,14),(0,15)],'clay_dark')
    q.line([(0,16),(7,16),(12,18),(19,17),(23,18)],'clay')
    if which==1:tapered_root(q,[(6,12),(7,15),(6,18),(5,21)],1)
    return q.export()



def lip_finish(which):
    path=ROOT/f'art/maps/suong-hoa-nguyen/sprites/meadow_lower_cap_{which}.png'
    with Image.open(path) as im:src=im.convert('RGBA')
    q=Pixel(72,72);q.im=src.resize((24,24),Image.Resampling.NEAREST);q.d=ImageDraw.Draw(q.im)
    q.poly([(3,13),(7,15),(12,16),(17,14),(20,15),(20,18),(16,17),(12,19),(7,17),(3,16)],'#846347')
    q.line([(4,10),(6,12),(9,10),(12,13),(16,10),(19,11)],'#71814e')
    q.poly([(7,15),(9,16),(10,18),(9,21),(8,19)],'#977047')
    q.poly([(15,16),(18,15),(20,17),(18,19),(16,18)],'#93917b')
    return q.export()


def faces(src):
    """Connected original paint regions, not new rock outlines or round stones."""
    w,h=src.size;px=src.load();visited=set();result=[]
    for y in range(h):
        for x in range(w):
            if (x,y) in visited:continue
            color=px[x,y];red,green,blue,alpha=color
            if not (alpha and red>=85 and green>=90 and abs(red-green)<25 and green-blue<42):continue
            todo=[(x,y)];visited.add((x,y));points=[]
            while todo:
                a,b=todo.pop();points.append((a,b))
                for aa,bb in [(a-1,b),(a+1,b),(a,b-1),(a,b+1)]:
                    if 0<=aa<w and 0<=bb<h and (aa,bb) not in visited and px[aa,bb]==color:
                        visited.add((aa,bb));todo.append((aa,bb))
            if len(points)<110:continue
            left=min(a for a,b in points);right=max(a for a,b in points)+1;top=min(b for a,b in points);bottom=max(b for a,b in points)+1
            mask=Image.new('L',src.size);mp=mask.load()
            for a,b in points:mp[a,b]=255
            result.append((color,(left,top,right,bottom),mask))
    return sorted(result,key=lambda q:(q[1][0],q[1][1]))

def tone(color,delta):return tuple(max(0,min(255,c+delta)) for c in color[:3])+(255,)
def face_marks(src,region,kind,index):
    color,(x,y,xx,yy),mask=region;w=xx-x;h=yy-y
    mark=Image.new('RGBA',src.size);q=ImageDraw.Draw(mark)
    def pts(coords):return [(x+round(a*w/100),y+round(b*h/100)) for a,b in coords]
    def poly(coords,delta):q.polygon(pts(coords),fill=tone(color,delta))
    def line(coords,delta,width=1):q.line(pts(coords),fill=tone(color,delta),width=width)
    if kind=='wall':
        # Connected wall: broad vertical fracture planes, small ledges. The
        # original tall slab boundaries and linked dark contact joints survive.
        poly([(5,13),(22,8),(30,15),(27,28),(37,35),(28,43),(32,55),(24,61),(21,45),(10,37)],10)
        poly([(67,51),(75,43),(90,49),(96,65),(84,72),(87,81),(74,94),(63,88),(69,76),(64,65)],-12)
        line([(12,31),(25,30),(31,33),(43,31)],16)
        line([(24,34),(37,35),(46,32)],-9)
        line([(40,69),(48,67),(53,69),(65,66)],-11)
        if h>35 and w>14:
            k=5*(index%3)
            line([(61-k,17),(59-k,25),(63-k,31),(58-k,38),(60-k,49),(55-k,58)],-22)
            line([(57-k,39),(49-k,42),(45-k,49)],-19)
            line([(63-k,20),(61-k,26)],13)
            line([(59-k,50),(55-k,57)],10)
        poly([(10,80),(16,77),(24,79),(23,84),(15,87),(10,85)],6)
    elif kind=='bed':
        # Oblique geological beds: flat broken shelves and overlapping long
        # planes rather than a row of closed oval pebbles.
        poly([(9,23),(28,19),(35,22),(51,16),(68,19),(61,27),(44,30),(29,27),(20,33),(9,32)],10)
        poly([(39,65),(53,61),(62,65),(78,57),(90,62),(80,76),(68,82),(56,77),(47,85),(38,79)],-13)
        line([(12,41),(24,43),(33,40),(49,43),(58,39)],-13)
        line([(15,39),(25,41),(34,39)],13)
        line([(45,54),(57,51),(64,54),(73,50)],8)
        if w>18:line([(76,21),(71,34),(73,42),(67,55),(68,68)],-21)
        poly([(12,61),(19,58),(24,62),(19,68),(12,68)],7)
    else:
        # Low/large boulders retain the source's angular broken top planes;
        # shorter chip clusters and one contact shadow, no wall recipe here.
        poly([(10,22),(23,13),(35,15),(41,24),(33,31),(23,30),(17,35)],12)
        poly([(49,58),(62,52),(71,57),(88,47),(92,64),(80,74),(66,72),(60,84),(49,80)],-12)
        line([(18,40),(30,38),(38,42),(48,39)],10)
        line([(23,44),(34,44),(40,47)],-12)
        if w>24 and h>18:
            line([(68,22),(65,34),(69,41),(63,54)],-21)
            line([(67,24),(67,31)],12)
        poly([(13,70),(24,65),(34,68),(30,74),(19,77)],6)
    mark.putalpha(ImageChops.multiply(mark.getchannel('A'),mask));src.alpha_composite(mark)

def polish(name,original):
    if name=='slate_scree':return original.copy() # Small chips are a different, retained category.
    # These sources were authored on this exact 3px cluster grid. Working on
    # that grid does not quantize an imported illustration or blur any pixel.
    low=original.resize((original.width//3,original.height//3),Image.Resampling.NEAREST)
    regions=faces(low)
    for i,region in enumerate(regions):face_marks(low,region,'wall' if name=='cliff_wall' else 'bed' if name=='cliff_bands' else 'boulder',i)
    # Break the large dark-green moss cap into a few smaller shelves, clipped
    # inside existing moss paint. Alpha and the outer angular silhouette stay exact.
    mask=Image.new('L',low.size);mp=mask.load();lp=low.load()
    for y in range(low.height):
        for x in range(low.width):
            rr,gg,bb,aa=lp[x,y]
            if aa and gg-rr>=16 and rr<90:mp[x,y]=255
    mark=Image.new('RGBA',low.size);q=ImageDraw.Draw(mark)
    for x,y,length in {'cliff_wall':[(39,30,14),(129,20,18),(179,47,11),(103,137,17)],
                        'cliff_bands':[(33,26,18),(158,22,13),(244,43,15)],
                        'rock_face':[(35,29,11),(127,18,17),(202,51,13)],
                        'moss_rocks':[(33,30,12),(98,20,15),(151,55,11)],
                        'moss_outcrop':[(68,32,16),(143,45,13)]}[name]:
        q.polygon([(x,y),(x+length//2,y-2),(x+length,y),(x+length-3,y+3),(x+length//2,y+2),(x+2,y+4)],fill='#5a754b')
        q.line([(x+3,y),(x+length//2,y-1),(x+length-4,y)],fill='#78905a',width=1)
    mark.putalpha(ImageChops.multiply(mark.getchannel('A'),mask));low.alpha_composite(mark)
    result=low.resize(original.size,Image.Resampling.NEAREST)
    assert result.getchannel('A').tobytes()==original.getchannel('A').tobytes(),name
    return result

def accepted_assets():
    """Angular mass masters + accepted clipped face marks, never a full-map raster."""
    out={}
    for name in ['cliff_wall','cliff_bands','rock_face','moss_rocks','moss_outcrop']:
        with Image.open(ROOT/f'art-source/maps/truc-anh-lam/rock-mass/{name}.png') as src:
            out[name]=polish(name,src.convert('RGBA'))
    return out

def assets():
    # One official path: angular source mass, then accepted surface detail.
    corrected=accepted_assets()
    out={f'bamboo_{k}':bamboo(k) for k in ['tall','lean','thin','young','low','ancient']}
    out.update(forest_far=forest(0),forest_mid=forest(1),forest_ridge=ridge(),leaf_litter=leaf_litter(),fern=fern(),moss_rocks=corrected['moss_rocks'],rock_face=corrected['rock_face'],root_fan=roots(),fallen_bamboo=fallen(),broken_seal=seal(),timber_brace=brace())
    out['sign_meadow']=base.plaque(288,72,['SƯƠNG HOA NGUYÊN','←'])
    out['sign_cliff']=base.plaque(288,72,['BẠCH VÂN NHAI','→'])
    out.update(bamboo_tangled=wild_bamboo(0),bamboo_wind=wild_bamboo(1),forest_canopy=canopy_depth(),forest_cliffs=distant_cliffs(),cliff_wall=corrected['cliff_wall'],moss_outcrop=corrected['moss_outcrop'],slate_scree=scree(),root_mantle=root_mantle(),seal_rubble=seal_rubble(),overlap_shade_0=edge_shade(0),overlap_shade_1=edge_shade(1),cliff_bands=corrected['cliff_bands'])
    out.update(root_mantle_c=root_field(576,648,3),root_mantle_b=root_field(576,648,2),root_fan_b=root_field(864,432,2),**{f'overlap_lip_{i}':lip_finish(i) for i in range(3)})
    return out
