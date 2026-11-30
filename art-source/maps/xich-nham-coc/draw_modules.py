"""Approved Map06 artwork recipes, authored on a native 3px grid.

Only the accepted material/shape recipes remain. No reference pixels, trial
stages, random texture or panorama inputs. Visual geometry is not collision.
"""
import bisect,math,importlib.util
from pathlib import Path
from PIL import Image,ImageDraw,ImageChops,ImageFilter,ImageColor
ROOT=Path(__file__).resolve().parents[3]
spec=importlib.util.spec_from_file_location('map06_pixel',ROOT/'art-source/maps/van-khe-thon/draw.py')
_pixel=importlib.util.module_from_spec(spec);spec.loader.exec_module(_pixel)
Pixel=_pixel.Pixel

SAMPLES = {
    'outer': dict(label='Ngoại vi đào trộm', rect=[3792,1776,1920,1080],
                  feet=[4752,2736], upper=[4752,1872], overlap='OV_A'),
    'deep': dict(label='Mạch sâu / overlap B', rect=[9264,1848,1920,1080],
                 feet=[10368,2808], upper=[10368,1944], overlap='OV_B'),
    'gate': dict(label='Thềm tiếp cận Huyền Môn', rect=[14952,1728,1920,1080],
                 feet=[15912,2088], upper=[15912,2088], lower=[15912,2520],overlap='OV_C'),
}

JOINTS = {
 'outer': [
   [(-60,-40),(-35,33),(14,89),(-5,141),(31,204),(5,268),(42,400)],
   [(137,-40),(118,29),(154,77),(122,136),(139,184),(109,242),(129,310),(103,400)],
   [(353,-40),(328,39),(339,98),(299,146),(321,208),(287,257),(301,325),(272,400)],
   [(515,-40),(499,45),(527,91),(489,159),(511,219),(470,292),(487,400)],
   [(731,-40),(695,60),(716,128),(678,188),(697,271),(662,400)]],
 'deep': [
   [(-82,-40),(-50,33),(-69,111),(-31,184),(-47,246),(-8,400)],
   [(88,-40),(115,39),(91,94),(131,151),(106,219),(145,281),(124,400)],
   [(291,-40),(259,43),(280,103),(241,183),(259,238),(230,312),(248,400)],
   [(490,-40),(461,29),(484,94),(442,141),(461,212),(430,278),(451,400)],
   [(715,-40),(689,39),(711,116),(668,186),(685,254),(651,400)]],
 'gate': [
   [(-53,-40),(-25,39),(-41,116),(3,198),(-15,280),(19,400)],
   [(184,-40),(171,49),(195,110),(162,174),(181,258),(148,400)],
   [(362,-40),(339,39),(360,108),(318,177),(343,226),(312,293),(329,400)],
   [(563,-40),(535,40),(554,99),(524,170),(547,244),(518,311),(540,400)],
   [(758,-40),(726,53),(748,123),(702,198),(731,281),(699,400)]],
}

BRANCHES = {
 'outer': [[(154,77),(204,91),(244,73)],[(321,208),(368,191),(392,202)],
           [(489,159),(445,143),(414,149)],[(109,242),(66,226),(32,239)]],
 'deep': [[(131,151),(173,132),(205,139)],[(280,103),(331,121),(366,111)],
          [(430,278),(392,255),(357,264)],[(461,212),(503,229),(544,221)]],
 'gate': [[(195,110),(238,89),(272,97)],[(318,177),(277,161),(243,171)],
          [(547,244),(597,227),(626,237)],[(148,337),(96,310),(55,319)]],
}

PAL={'body':'#b17a58','light':'#cb9669','tip':'#ddaf7b','mid':'#a16951',
     'shade':'#805047','deep':'#604345','core':'#42363b','dust':'#aa7a5d'}

class View:
    """Logical3 canvas with a halo so independent strip relief has no seams."""
    def __init__(self,rect):
        x,y,w,h=rect;self.halo=6;self.ox=x//3-6;self.oy=y//3-6
        self.q=Pixel(w+36,h+36)
    def pts(self,ps):return [(round(x-self.ox),round(y-self.oy)) for x,y in ps]
    def poly(self,ps,c):self.q.poly(self.pts(ps),PAL.get(c,c))
    def line(self,ps,c,w=1):self.q.line(self.pts(ps),PAL.get(c,c),w)
    def export(self,rect):
        w,h=rect[2:];return self.q.export().crop((18,18,w+18,h+18))

FLOWS={
 'outer':[(131,47,-1,1.25),(143,174,-1,.9),(119,271,1,1.1),
          (331,94,-1,1.4),(309,218,1,1.15),(502,135,-1,1.1),(485,300,1,.8)],
 'deep':[(103,74,1,1.2),(122,206,1,1.05),(270,112,-1,1.35),
         (251,261,-1,1.1),(470,65,1,1.2),(448,191,1,1.45),(445,304,-1,.8)],
 'gate':[(185,156,-1,1.2),(173,281,1,1.1),(345,186,-1,1.3),
         (329,309,1,.9),(539,142,1,1.1),(535,264,-1,1.25)]}

def relief(v,sites,small=False):
    """Nested eroded planes with a recessed lower edge and broken lit lip."""
    for index,(x,y,direction,scale) in enumerate(sites):
        if small:scale*=.5
        def ps(points):return [(x+direction*a*scale,y+b*scale) for a,b in points]
        # The wide end meets its parent fissure. Width, child count and tilt
        # differ; a weathered grain bed never becomes an outlined pebble.
        shapes=[[(0,0),(15,5),(22,15),(39,17),(51,30),(62,32),(73,47),(59,45),(49,35),(33,33),(22,23),(8,19)],
                [(0,0),(12,9),(28,11),(35,25),(50,23),(65,36),(70,49),(58,43),(45,39),(31,41),(17,27),(6,23)],
                [(0,0),(21,5),(28,18),(43,16),(48,30),(65,38),(58,48),(44,39),(27,36),(18,23),(5,18)]]
        v.poly(ps(shapes[index%3]),'mid')
        v.poly(ps([(1,1),(15,8),(21,18),(34,21),(46,33),(60,37),(52,39),(39,31),(27,30),(17,23),(5,19)]),'#be8a61')
        v.line(ps([(3,5),(12,10),(18,19),(29,23)]),'tip')
        v.poly(ps([(18,25),(28,30),(40,30),(49,38),(61,41),(58,47),(43,42),(32,43),(21,33)]),'shade')
        v.line(ps([(29,35),(38,34),(47,42),(56,44)]),'deep')
        for j,(dx,dy) in enumerate([(16,38),(35,58),(58,76)] if index%2 else [(27,46),(45,69)]):
            v.poly(ps([(dx,dy),(dx+8,dy+1),(dx+14,dy+8),(dx+24,dy+7),
                       (dx+29,dy+14),(dx+19,dy+18),(dx+10,dy+13),(dx+3,dy+12)]),'mid')
            v.line(ps([(dx+2,dy+2),(dx+8,dy+3),(dx+13,dy+10),(dx+22,dy+9)]),'#c08a61')
            if j==0:v.line(ps([(dx+10,dy+15),(dx+19,dy+20),(dx+27,dy+15)]),'shade')

def grain(v,name):
    """Sparse open flakes inset into existing planes, Map05 mask technique.

    Exact-colour masks preserve the macro planes. Shade steps remain discrete;
    unequal authored clusters provide roughness, not a global texture layer.
    """
    marks=Image.new('L',v.q.im.size);d=ImageDraw.Draw(marks)
    sites={
      'outer':[(48,61,1.1),(72,147,.8),(47,250,1.2),(181,102,1.3),(209,213,.9),
               (180,305,1),(374,49,1.2),(403,171,1.1),(365,286,.8),(549,99,.9),(551,227,1.3)],
      'deep':[(19,112,1.2),(30,272,.9),(156,55,1.3),(170,174,.9),(171,285,1.1),
              (310,81,.9),(315,200,1.2),(343,298,.8),(513,62,1.1),(513,188,1.3),(563,287,.9)],
      'gate':[(29,180,1.1),(50,286,.9),(224,159,1.3),(219,276,1.1),
              (380,174,.9),(390,288,1.3),(576,151,1.1),(573,276,.9)]}[name]
    return weather(v,sites)

def weather(v,sites):
    """Five-step nested fracture relief, with large and small connected groups."""
    marks=Image.new('L',v.q.im.size);d=ImageDraw.Draw(marks)
    for index,(x,y,scale) in enumerate(sites):
        paths=[[(0,2),(9,0),(17,7),(29,5),(39,15),(47,14),(54,22),(42,25),(29,17),(19,20),(10,11),(3,12)],
               [(0,9),(7,3),(18,5),(25,0),(37,5),(32,12),(47,17),(39,23),(25,19),(17,24),(7,19)],
               [(0,1),(12,4),(19,1),(30,9),(40,8),(49,17),(36,21),(25,17),(17,21),(6,12)]]
        def ps(points,dx=0,dy=0):return v.pts([(x+(a+dx)*scale,y+(b+dy)*scale) for a,b in points])
        d.polygon(ps(paths[index%3]),fill=2)
        d.line(ps([(3,8),(10,4),(19,8),(27,6),(35,12)]),fill=3,width=2)
        d.line(ps([(14,16),(21,19),(30,17),(38,22)]),fill=1,width=2)
        for dx,dy in [(22,24),(9,41),(39,51)][:2 if index%3 else 3]:
            d.polygon(ps([(dx,dy),(dx+7,dy-3),(dx+16,dy+3),(dx+12,dy+9),(dx+5,dy+6)]),fill=2)
            d.line(ps([(dx+1,dy),(dx+7,dy-2),(dx+13,dy+3)]),fill=3,width=1)
        if index%3==0:d.line(ps([(42,9),(40,18),(46,29),(42,38)]),fill=4,width=1)
        # A broader worn plane below the lip, with uneven nested shade. This
        # carries volume through the face instead of leaving a flat polygon
        # sprinkled with isolated chips. Groups are uneven in scale/density.
        def poly(points,c):d.polygon(ps(points),fill=c)
        poly([(2,27),(13,20),(22,23),(36,16),(45,22),(60,19),(72,30),(65,46),
              (53,51),(45,65),(30,61),(22,74),(11,64),(5,66),(9,45)],2)
        poly([(8,31),(19,26),(27,31),(39,24),(51,28),(61,24),(65,32),
              (54,38),(43,35),(34,48),(22,43),(16,55),(8,49)],3)
        poly([(15,30),(22,26),(28,30),(35,27),(33,33),(23,37),(18,43),(12,40)],5)
        poly([(17,56),(29,48),(39,54),(49,43),(61,41),(64,48),(51,57),
              (44,70),(32,65),(23,79),(14,70)],1)
        d.line(ps([(26,65),(34,60),(43,64),(51,55),(58,53)]),fill=4,width=1)
        # A handful of short vertical spalls remain attached to the parent.
        if index%3!=1:
            poly([(58,31),(61,38),(57,48),(61,57),(56,70),(51,77),
                  (53,65),(50,57),(54,46),(53,39)],4)
            d.line(ps([(63,39),(60,48),(63,57),(59,68)]),fill=3,width=1)
    src=v.q.im.copy();channels=src.split()
    # Only the principal broad planes receive fine relief; crevice cores stay
    # quiet and continuous. This deliberately leaves quieter fighting zones.
    for color in ['#b17a58','#b7815d','#a66e54','#ad7455','#cb9669','#a16951',
                  '#805047','#ba835d','#be8a61']:
        rgb=ImageColor.getrgb(color);mask=src.getchannel('A')
        for c,n in zip(channels[:3],rgb):mask=ImageChops.multiply(mask,c.point(lambda a,k=n:255 if a==k else 0))
        mask=mask.filter(ImageFilter.MinFilter(3))
        for step,delta in [(1,(-20,-15,-11)),(2,(7,5,2)),(3,(23,18,11)),(4,(-39,-27,-20)),(5,(32,27,18))]:
            m=ImageChops.multiply(mask,marks.point(lambda a,k=step:255 if a==k else 0))
            v.q.im.paste(tuple(max(0,min(255,c+n)) for c,n in zip(rgb,delta))+(255,),(0,0),m)

def boulder(original,kind):
    """Same alpha/contact and size; new interior uses the wall material."""
    q=Pixel(*original.size);w,h=q.im.size
    def ps(points):return [(round(a*w/192),round(b*h/120)) for a,b in points]
    q.rect((0,0,w-1,h-1),PAL['deep'])
    q.poly(ps([(0,20),(48,5),(101,18),(124,49),(100,103),(15,112)]),PAL['body'])
    q.poly(ps([(76,5),(164,0),(191,20),(181,102),(123,115),(100,86),(110,45)]),'#b7815d')
    q.poly(ps([(6,33),(49,10),(85,20),(108,41),(83,49),(48,35),(18,48)]),PAL['light'])
    q.poly(ps([(114,16),(160,6),(186,19),(166,35),(135,28),(117,40)]),PAL['light'])
    q.poly(ps([(153,39),(190,28),(181,94),(156,110),(120,102),(137,81),(131,63)]),PAL['shade'])
    q.poly(ps([(172,49),(183,41),(177,86),(154,102),(143,96),(156,78)]),PAL['deep'])
    q.line(ps([(108,39),(103,57),(112,70),(104,94)]),PAL['core'],2)
    q.line(ps([(111,40),(107,57),(115,69)]),PAL['tip'])
    # Same connected erosion method at native cluster scale, not wall resizing.
    class Prop:
        def __init__(self):self.q=q;self.ox=0;self.oy=0
        def pts(self,points):return [(round(x),round(y)) for x,y in points]
        def poly(self,pts,c):q.poly(pts,PAL.get(c,c))
        def line(self,pts,c,ww=1):q.line(pts,PAL.get(c,c),ww)
    prop=Prop()
    relief(prop,[(17,43,1,.43),(48,77,1,.38),(112,34,1,.5),(138,70,1,.42),(89,97,-1,.32)])
    weather(prop,[(14+kind*3,37,.5),(44,67-kind*3,.57),(109+kind*2,27,.58),
                  (132,62+kind*2,.45),(77,89,.38)])
    out=q.export();out.putalpha(original.getchannel('A'))
    # Ground contact rim stays within the exact same silhouette and anchor.
    return out

SIZE=(18432,3744)

PANELS=[(i*3072,0,3072,3744) for i in range(6)]

class Shift:
    def __init__(self,v,x,y):self.v=v;self.x=x;self.y=y;self.q=v.q
    def pts(self,ps):return self.v.pts([(x+self.x,y+self.y) for x,y in ps])
    def poly(self,ps,c):self.v.poly([(x+self.x,y+self.y) for x,y in ps],c)
    def line(self,ps,c,w=1):self.v.line([(x+self.x,y+self.y) for x,y in ps],c,w)

def boundaries():
    """Approved macro faces stay at their world anchors, extended above/below."""
    entries=[]
    for name,q in SAMPLES.items():
        dx,dy=q['rect'][0]//3,q['rect'][1]//3
        for i,points in enumerate(JOINTS[name]):
            world=[(x+dx,y+dy) for x,y in points]
            world=[(world[0][0]-21,0)]+world+[(world[-1][0]+18,1248)]
            entries.append(dict(points=world,style=min(i,3),anchor=name,rank=i))
    extra=[(-180,0),(90,1),(330,3),(575,2),(820,4),(1030,1),
           (2220,2),(2490,0),(2730,4),(4025,3),(4290,1),(4520,4),(4720,2),(5960,1),(6260,3)]
    contours=[[(0,-18),(211,9),(396,-23),(601,11),(789,-17),(1031,13),(1248,28)],
              [(0,19),(187,-9),(421,13),(624,-31),(862,-11),(1056,-37),(1248,-16)],
              [(0,-11),(256,7),(403,31),(657,12),(817,37),(997,13),(1248,29)],
              [(0,24),(164,-12),(371,-7),(588,23),(761,4),(1042,-20),(1248,-3)],
              [(0,-27),(231,-11),(459,18),(632,-9),(899,15),(1103,29),(1248,6)]]
    for i,(x,kind) in enumerate(extra):
        entries.append(dict(points=[(x+offset,y) for y,offset in contours[kind]],style=(i*3)%4,anchor=None,rank=i))
    return sorted(entries,key=lambda e:sum(x for x,y in e['points'])/len(e['points']))

def at(points,y):
    i=max(0,min(len(points)-2,bisect.bisect_right([b for a,b in points],y)-1))
    a,b=points[i],points[i+1]
    return a[0]+(b[0]-a[0])*(y-a[1])/(b[1]-a[1])

def face(v,left,right,style):
    """Same shade vocabulary and relief hierarchy as the approved refined."""
    # Resample onto the union of Y knots so adjacent faces share exact edges.
    ys=sorted({y for x,y in left+right});left=[(at(left,y),y) for y in ys];right=[(at(right,y),y) for y in ys]
    v.poly(left+list(reversed(right)),['#b17a58','#b7815d','#a66e54','#ad7455'][style])
    widths=[[6,17,11,28,22,7,19,10],[15,27,9,18,32,16,9,21],
            [8,12,30,19,10,26,13,9],[12,28,17,8,21,11,27,15]][style]
    side=[(x+widths[j%8],y) for j,(x,y) in enumerate(left)]
    v.poly(left+list(reversed(side)),'shade')
    light=[(x-[19,31,16,38,22,17,29,21][j%8],y) for j,(x,y) in enumerate(right)]
    v.poly(right+list(reversed(light)),'#b98660')
    # Unequal exposed/recessed intervals, no repeating full-height chevrons.
    n=len(left);lo=max(1,n//4);hi=min(n-1,lo+n//3+(style%2))
    v.poly(right[lo:hi+1]+list(reversed(light[lo:hi+1])),'light')
    for lo,hi in [(n//5,n//2),(max(0,n-4),n-2)][:1 if style==1 else 2]:
        path=left[lo:hi+1]
        if len(path)>1:
            inner=[(x+max(2,widths[(lo+j)%8]//3),y) for j,(x,y) in enumerate(path)]
            v.poly(path+list(reversed(inner)),'deep');v.line(path,'core',1)
    j=min(n-3,max(1,n//2));x,y=left[j];rx,ry=right[j]
    v.poly([(x+25,y+12),(x+68,y+6),(rx-51,ry+27),(rx-31,ry+74),
            (rx-84,ry+103),(x+91,y+91),(x+51,y+59)],'#ba835d')
    v.poly([(x+51,y+59),(x+91,y+91),(rx-84,ry+103),(rx-63,ry+122),(x+79,y+116),(x+39,y+88)],'mid')

def lip_knots():
    # Authored world-space erosion, preserving natural cap depth in the three
    # approved studies. No per-tile tooth, brick joint or random noise.
    xs=[0,147,354,612,837,1104,1392,1707,1998,2307,2631,2934,3276,3540,
        6015,6309,6597,6891,7215,7503,7839,8112,8445,8721,9024,
        11424,11709,12045,12336,12615,12942,13236,13563,13842,14175,14466,14718,
        16968,17265,17553,17874,18135,18432]
    out=[(x,[54,81,63,90,69,78,57,87,72][i%9]) for i,x in enumerate(xs)]
    # Different spacing/height for each approved region, extending its cap.
    recipes={
      'outer':[(0,39),(72,42),(126,57),(180,48),(282,69),(354,51),(459,63),(537,75),(651,57),(762,81),(852,66),(957,84),(1053,63),(1161,75),(1281,60),(1392,84),(1518,69),(1647,87),(1770,66),(1920,75)],
      'deep':[(0,54),(105,72),(201,57),(306,84),(402,63),(513,87),(630,66),(738,54),(849,75),(948,60),(1059,81),(1173,96),(1302,72),(1419,90),(1551,69),(1674,84),(1806,63),(1920,78)],
      'gate':[(0,60),(141,78),(261,57),(378,84),(474,66),(621,87),(735,69),(846,90),(981,75),(1107,57),(1239,81),(1380,63),(1515,87),(1662,69),(1791,84),(1920,63)]}
    for name,points in recipes.items():out.extend((SAMPLES[name]['rect'][0]+x,depth) for x,depth in points)
    return sorted(out)

def caps(data,im,rect):
    ox,oy,w,h=rect;d=ImageDraw.Draw(im);knots=lip_knots();xs=[x for x,y in knots]
    def depth(x):
        i=max(0,min(len(knots)-2,bisect.bisect_right(xs,x)-1));a,b=knots[i:i+2]
        return round((a[1]+(b[1]-a[1])*(x-a[0])/(b[0]-a[0]))/3)*3
    for s in data['layout']['surfaces']:
        a,b=s['x_span_px'];y=s['y_px']
        if b<=ox-120 or a>=ox+w+120 or y>oy+h or y+120<oy:continue
        def ps(points):return [(x-ox,yy-oy) for x,yy in points]
        edge=[(a,y+depth(a))]+[(x,y+dep) for x,dep in knots if a<x<b]+[(b-1,y+depth(b-1))]
        d.polygon(ps([(a,y+15),(b-1,y+15)]+list(reversed(edge))),fill='#95614c');d.line(ps(edge),fill='#684a42',width=6)
        d.rectangle((a-ox,y-oy,b-1-ox,y+2-oy),fill='#493e40')
        d.rectangle((a-ox,y+3-oy,b-1-ox,y+8-oy),fill='#c8a174')
        d.rectangle((a-ox,y+9-oy,b-1-ox,y+17-oy),fill='#aa7c55')
        for i,(x,dep) in enumerate(knots):
            length=[63,114,87,147,99,171,75][i%7]
            if a+12<x<b-length-12:
                d.polygon(ps([(x,y+9),(x+length//3,y+6),(x+length,y+12),(x+length-18,y+24),(x+27,y+18)]),fill='#b68a60')
                d.line(ps([(x+6,y+6),(x+length//3,y+3),(x+length-12,y+9)]),fill='#ddaf7b',width=3)
    return im.resize((w//3,h//3),Image.Resampling.NEAREST).resize((w,h),Image.Resampling.NEAREST)

DEEP=[[(660,843),(1003,1130)],[(762,1031)],[(608,737),(913,1019)],
      [(897,1147)],[(590,684),(824,961)],[(726,903),(1087,1199)],
      [(657,802)],[(939,1176)],[(561,720),(963,1048)],[(788,976)],
      [(627,739),(1038,1162)],[(703,911)],[(864,1009)],[(593,756),(1001,1144)],
      [(746,861),(1101,1228)],[(678,823)],[(907,1181)],[(568,703),(869,983)],
      [(726,861)],[(997,1213)],[(619,771),(911,1027)],[(816,1091)],
      [(690,791)],[(1012,1198)],[(581,727),(893,1046)],[(738,917)],
      [(823,966),(1089,1224)],[(641,799)],[(917,1128)],[(689,846)]]

def ease_crevices(v):
    """Keep the existing planes; let deep clefts terminate into shallow seams."""
    for i,edge in enumerate(boundaries()):
        if edge['anchor']:continue  # accepted large forms in the three studies
        pts=edge['points'];mask=Image.new('L',v.q.im.size);dr=ImageDraw.Draw(mask)
        # A nonuniform corridor follows the actual common boundary.
        left=[(x-32,y) for x,y in pts];right=[(x+42,y) for x,y in pts]
        dr.polygon(v.pts(left+list(reversed(right))),fill=255)
        weights=Image.new('L',mask.size);wd=ImageDraw.Draw(weights)
        for yy in range(mask.height):
            y=yy+v.oy
            distance=min(max(a-y,0,y-b) for a,b in DEEP[i])
            # Three discrete transition bands; no blur or hard rectangular end.
            value=0 if distance==0 else 85 if distance<9 else 170 if distance<21 else 255
            wd.line((0,yy,mask.width,yy),fill=value)
        mask=ImageChops.multiply(mask,weights)
        src=v.q.im.copy();channels=src.split()
        # Discrete shallow shades retain the joint without a dark zipper.
        for old,new in [('#805047','#99674f'),('#604345','#835b4c'),('#42363b','#765248'),
                        ('#cb9669','#bc8962'),('#b98660','#b1815e')]:
            match=mask.copy()
            for ch,n in zip(channels[:3],ImageColor.getrgb(old)):
                match=ImageChops.multiply(match,ch.point(lambda a,k=n:255 if a==k else 0))
            v.q.im.paste(new,(0,0),match)

WEATHER=[(50,756,1.4),(202,976,.8),(365,837,1.15),(592,1082,1.6),(824,783,.7),(940,1180,1),
 (1084,874,1.5),(1198,1105,.85),(1434,1091,1.6),(1745,1177,.8),(1952,1012,1.1),
 (2102,819,.75),(2315,1083,1.55),(2534,728,1.3),(2608,972,.85),(2821,1173,1.6),(2944,916,.7),
 (3194,1114,1.25),(3484,1171,.85),(3776,861,1.55),(3889,1062,1.1),
 (4033,1018,.8),(4211,871,1.6),(4430,1192,1.1),(4568,975,1.4),(4713,1122,.65),(4823,793,1.2),
 (4929,1007,1.4),(5141,1168,.8),(5386,1091,1.55),(5652,907,.9),(5844,1163,1.25),(6041,825,.8)]

RELIEF=[(184,827,1,1.4),(577,1097,-1,.8),(823,874,-1,1.15),
 (1120,1080,1,.9),(2012,835,-1,1.2),(2386,932,1,1.45),(2763,1086,-1,1),
 (3070,1103,1,1.4),(3880,879,-1,.85),(4201,1113,1,1.1),(4588,848,-1,1.4),
 (4819,1044,1,.9),(5757,1068,-1,1.3),(6031,945,1,1)]

def geology(rect):
    v=View(rect);v.poly([(-240,-40),(6340,-40),(6340,1290),(-240,1290)],'body')
    edges=boundaries()
    for a,b in zip(edges,edges[1:]):face(v,a['points'],b['points'],a['style'])
    ease_crevices(v)
    relief(v,RELIEF);weather(v,WEATHER)
    for name,q in SAMPLES.items():
        shifted=Shift(v,q['rect'][0]/3,q['rect'][1]/3)
        relief(shifted,FLOWS[name]);grain(shifted,name)
        for i,path in enumerate(BRANCHES[name]):shifted.line(path,'deep' if i%2 else 'shade',1)
    # Unequal lateral fractures tie adjacent planes; no new walkable lip.
    branches=[[(626,944),(664,928),(701,944),(735,927),(761,929)],
      [(2251,1070),(2301,1036),(2330,1049),(2360,1028)],
      [(2712,836),(2758,861),(2790,846),(2837,870)],
      [(4094,1096),(4143,1068),(4192,1075),(4234,1046)],
      [(4621,932),(4668,910),(4700,921),(4742,899)],
      [(5858,1087),(5900,1046),(5935,1061),(5982,1040)]]
    for line in branches:
        v.line([(x,y-2) for x,y in line],'#c69267',2);v.line(line,'#715044',2)
    return v.export(rect)

def field(data,r,rect):
    x,y,w,h=rect;halo=144;expanded=(x-halo,y,w+halo*2,h)
    im=caps(data,geology(expanded),expanded).crop((halo,0,halo+w,h))
    mask=Image.new('RGBA',(w,h))
    for layer in data['layout']['visual_layers']:mask.alpha_composite(r.layer_crop(data,layer['id'],(x,y,x+w,y+h)))
    im.putalpha(mask.getchannel('A'))
    return Image.composite(im,Image.new('RGBA',im.size),im.getchannel('A'))

HORIZON=[(-80,420),(97,401),(166,347),(289,336),(350,357),(424,350),(521,407),
 (666,429),(756,393),(791,274),(858,248),(1015,251),(1099,301),(1178,313),(1260,421),
 (1456,462),(1599,447),(1694,383),(1739,362),(1949,358),(2039,379),(2118,443),
 (2314,470),(2400,399),(2490,291),(2533,285),(2625,301),(2678,275),(2781,289),(2908,406),
 (3119,435),(3247,416),(3376,371),(3543,369),(3634,397),(3727,461),
 (3893,474),(3997,430),(4120,344),(4167,229),(4247,221),(4325,249),(4394,244),(4464,326),
 (4573,393),(4732,424),(4886,390),(5025,372),(5130,420),(5241,452),
 (5400,418),(5463,321),(5539,270),(5633,272),(5711,298),(5772,286),(5857,347),(5971,383),(6190,419)]

MESAS=[
 [(-110,306),(83,246),(146,130),(218,118),(298,141),(373,120),(454,174),(548,302),(669,363),(704,864),(-110,864)],
 [(704,532),(847,488),(934,407),(1007,396),(1118,419),(1257,404),(1361,478),(1499,524),(1578,864),(704,864)],
 [(1671,356),(1765,272),(1821,121),(1919,95),(2017,119),(2108,110),(2170,178),(2265,362),(2354,412),(2377,864),(1615,864)],
 [(2680,532),(2797,485),(2849,306),(2916,283),(3014,297),(3108,266),(3203,302),(3279,428),(3431,491),(3505,864),(2640,864)],
 [(3708,371),(3784,235),(3866,190),(4014,194),(4111,172),(4200,231),(4260,377),(4410,440),(4480,864),(3669,864)],
 [(4651,480),(4775,418),(4897,369),(4997,367),(5094,407),(5177,499),(5270,540),(5360,864),(4620,864)],
 [(5410,397),(5501,294),(5542,142),(5650,111),(5758,126),(5815,111),(5899,170),(5944,300),(6083,359),(6210,864),(5390,864)]]

def background(rect,near=False):
    canvas=View(rect);v=Shift(canvas,0,240) if near else canvas
    if not near:
        v.poly(HORIZON+[(6230,864),(-100,864)],'#bfb5a0')
        # Substantial distant mesas, with quiet asymmetric facets.
        for line in [HORIZON[7:15],HORIZON[23:31],HORIZON[39:48],HORIZON[55:]]:
            x,y=line[2];end=line[-1][0]
            v.poly([(x,y),(x+72,y+53),(x+119,y+172),(end-40,y+219),(x+37,y+198)],'#b3ab99')
            v.poly([(x,y),(x-18,y+103),(x+34,y+202),(x+72,y+53)],'#c9bea8')
        v.poly([(-100,696),(746,672),(1450,715),(2270,684),(3110,732),(4070,695),(4980,718),(6230,680),(6230,864),(-100,864)],'#c6baa3')
    else:
        for i,shape in enumerate(MESAS):
            v.poly(shape,['#a79a86','#aea08b','#a39784','#ab9b86','#a09583','#ad9d88','#9f9382'][i])
            # Each bluff's authored cap stays broad, not a triangular mountain.
            a=shape[2];x,y=a
            v.poly([(x,y),(x+70,y+4),(x+92,y+97),(x+66,y+161),(x+145,y+282),(x+73,y+263),(x+30,y+131)],'#b6a58c')
            v.poly([(x+70,y+4),(x+123,y+25),(x+156,y+125),(x+135,y+194),(x+193,y+318),(x+145,y+282),(x+66,y+161)],'#958b7c')
            if i in [0,2,4,6]:
                v.line([(x+40,y+72),(x+59,y+134),(x+47,y+193),(x+91,y+238)],'#9e927f',3)
                v.poly([(x+183,y+116),(x+217,y+102),(x+262,y+145),(x+243,y+182),(x+205,y+163)],'#b09f89')
        # Low, broken dust strata are behind all terrain and actors.
        v.poly([(-100,740),(530,717),(1200,742),(1860,729),(2490,750),(3190,721),(3890,745),(4600,732),(5320,752),(6230,735),(6230,864),(-100,864)],'#b9a88f')
    return canvas.export(rect)

WOOD=['#403b35','#67513e','#8e7050','#ae8b60','#c6a474']

def limb(q,points,widths):
    """Tapered curved limb: edge, lit ridge, inset bark; no stroked stick tree."""
    curve=[];radii=[]
    for i in range(len(points)-1):
        a=points[max(0,i-1)];b=points[i];c=points[i+1];d=points[min(len(points)-1,i+2)]
        steps=max(2,round(math.dist(b,c)/3))
        for j in range(steps):
            t=j/steps
            def sample(k):return .5*((2*b[k])+(-a[k]+c[k])*t+(2*a[k]-5*b[k]+4*c[k]-d[k])*t*t+(-a[k]+3*b[k]-3*c[k]+d[k])*t*t*t)
            curve.append((sample(0),sample(1)));radii.append(widths[i]+(widths[i+1]-widths[i])*t)
    curve.append(points[-1]);radii.append(widths[-1])
    normals=[]
    for i,(x,y) in enumerate(curve):
        a=curve[max(0,i-1)];b=curve[min(len(curve)-1,i+1)];dx=b[0]-a[0];dy=b[1]-a[1];length=max(1,math.hypot(dx,dy))
        normals.append((-dy/length,dx/length))
    def ribbon(inner,outer,color):
        def side(amount):return [(round(x+nx*w*amount),round(y+ny*w*amount)) for (x,y),(nx,ny),w in zip(curve,normals,radii)]
        q.poly(side(inner)+list(reversed(side(outer))),color)
    ribbon(-1,1,WOOD[0]);ribbon(-.82,.8,WOOD[1]);ribbon(-.68,.18,WOOD[2]);ribbon(-.62,-.36,WOOD[3])
    if max(widths)>9:ribbon(.42,.62,'#514333')

def tree(kind):
    q=Pixel(648,720)
    recipes=[
      [([(108,231),(102,193),(117,158),(108,121),(129,83),(137,39),(160,10)],[17,15,13,11,8,4,0]),
       ([(114,153),(77,139),(63,110),(26,99),(10,75)],[10,7,5,3,0]),
       ([(112,125),(76,92),(82,62),(63,40)],[8,5,3,0]),
       ([(128,88),(160,73),(179,44),(205,41)],[7,5,3,0]),
       ([(105,190),(141,164),(175,166),(200,147)],[10,6,3,0]),
       ([(63,110),(44,122),(19,113)],[4,2,0]), ([(139,39),(119,20),(114,6)],[4,2,0])],
      [([(106,231),(125,203),(120,172),(97,145),(96,116),(79,85),(89,46),(72,15)],[18,16,12,11,8,6,3,0]),
       ([(111,165),(149,145),(169,112),(198,96)],[11,7,4,0]),
       ([(97,123),(126,101),(133,67),(154,47)],[8,5,3,0]),
       ([(80,87),(52,79),(30,48),(6,45)],[7,5,2,0]),
       ([(125,204),(154,193),(178,201),(206,191)],[8,5,3,0]),
       ([(132,67),(115,52),(113,27)],[3,2,0]), ([(171,112),(182,128),(210,132)],[3,2,0])],
      [([(110,232),(91,211),(94,183),(114,164),(137,144),(143,111),(163,82),(167,52)],[17,15,12,10,8,5,3,0]),
       ([(113,165),(78,150),(58,125),(23,125),(7,111)],[10,7,4,2,0]),
       ([(138,143),(174,150),(201,137)],[7,4,0]),
       ([(94,185),(65,182),(44,166),(15,166)],[9,6,3,0]),
       ([(144,111),(120,87),(119,60),(98,49)],[6,4,2,0]),
       ([(163,82),(191,67),(207,42)],[3,2,0]), ([(59,126),(60,100),(43,82)],[4,2,0])]]
    for ps,ws in recipes[kind]:limb(q,ps,ws)
    # Flared roots join the original contact root x108, y240.
    for ps in [[(108,216),(86,229),(57,236),(47,239)],[(110,220),(135,230),(165,235),(176,239)],[(108,223),(110,235),(128,239)]]:limb(q,ps,[10,6,3,0])
    wood_mask=q.im.getchannel('A').copy()
    for x,y in [(100,194),(115,168),(102,137),(130,92)][:4-kind]:
        q.line([(x,y),(x-3,y+9),(x+1,y+19),(x-2,y+28)],'#473d34',2)
        q.line([(x+3,y+1),(x,y+11),(x+4,y+18)],'#bd9968',1)
        q.poly([(x-7,y+8),(x-4,y+4),(x-1,y+8),(x-3,y+13)],'#514333')
    # A split end, not a glowing rune.
    x,y=recipes[kind][0][0][-2];q.line([(x-2,y+4),(x+1,y-2),(x+4,y+3)],WOOD[4],2)
    q.im.putalpha(wood_mask)
    q.poly([(56,237),(83,233),(112,234),(153,236),(177,239),(51,239)],'#514a3d')
    im=q.export();return Image.composite(im,Image.new('RGBA',im.size),im.getchannel('A'))

def plants(kind,shrub=False):
    q=Pixel(216,108)
    q.poly([(8,34),(26,31),(53,32),(67,35),(6,35)],'#665442')
    if shrub:
        for x,y,w in [[(13,25,11),(31,20,14),(51,25,12)],[(18,25,13),(41,16,15),(57,28,9)],[(12,28,8),(28,22,15),(49,18,13)]][kind]:
            q.poly([(x-w,y+8),(x-w+2,y),(x-3,y-3),(x,y-9),(x+7,y-7),(x+w,y),(x+w-2,y+8)],'#47564b')
            q.poly([(x-w+3,y),(x-2,y-2),(x+1,y-7),(x+6,y-5),(x+w-2,y+1),(x+1,y+5)],'#727c5c')
            q.line([(x-4,y),(x+1,y-4),(x+6,y-2)],'#9ba17b',1)
    else:
        tips=[[(6,28),(13,9),(18,24),(26,6),(32,26),(44,13),(49,27),(62,19)],
              [(6,31),(20,24),(22,9),(32,25),(43,3),(41,29),(57,14),(64,26)],
              [(5,24),(16,28),(18,13),(27,25),(38,11),(41,29),(56,6),(63,25)]][kind]
        for j,(x,y) in enumerate(tips):
            root=(17+j*5,34);q.poly([root,(x-2,y+5),(x,y),(x+1,y+8),(root[0]+2,34)],'#6d6650')
            q.line([root,(x,y+3)],'#b4a278',1)
    return q.export()

STONE=dict(edge='#353e3c',deep='#48524c',shade='#626b5c',body='#858d75',light='#a5aa89',tip='#c5be9a',copper='#8e9475')

def block(q,box,kind=0):
    x,y,xx,yy=box;s=STONE
    q.poly([(x,y+2),(x+3,y),(xx-3,y),(xx,y+3),(xx-1,yy),(x+2,yy)],s['edge'])
    q.poly([(x+3,y+3),(xx-5,y+3),(xx-6,yy-4),(x+3,yy-3)],s['body'])
    q.poly([(x+3,y+3),(xx-5,y+3),(xx-9,y+6),(x+6,y+7),(x+6,yy-8),(x+3,yy-3)],s['light'])
    q.poly([(xx-5,y+3),(xx-1,y+4),(xx-1,yy),(x+2,yy),(x+6,yy-4),(xx-6,yy-4)],s['shade'])
    q.line([(x+5,y+3),(xx-9,y+3)],s['tip'],1)
    if kind%2:q.line([(x+9,y+5),(x+15,y+12),(x+13,y+20),(x+21,y+26)],s['deep'],1)
    else:q.poly([(xx-12,yy-5),(xx-19,yy-9),(xx-22,yy-5),(xx-15,yy-3)],s['deep'])

def seal(kind):
    q=Pixel(288,432);s=STONE
    # Each monument remains at its old anchor, with independent wear/marking.
    q.poly([(7,136),(18,128),(78,128),(90,137),(88,143),(7,143)],s['edge'])
    block(q,(14,129,82,138),kind);block(q,(22,121,75,130),kind+1)
    contour=[[(25,122),(23,40),(29,17),(37,9),(58,5),(70,19),(75,45),(71,122)],
             [(25,122),(23,34),(31,13),(49,5),(64,11),(73,31),(71,122)],
             [(26,122),(24,42),(28,17),(41,6),(62,11),(72,26),(73,120)]][kind]
    q.poly(contour,s['edge']);q.poly([(29,118),(28,40),(34,20),(43,13),(59,17),(66,33),(65,118)],s['body'])
    q.poly([(29,118),(28,40),(34,20),(43,13),(46,18),(38,40),(40,118)],s['light'])
    q.poly([(59,17),(66,33),(65,118),(58,118),(58,40),(53,29)],s['shade'])
    q.line([(34,24),(41,16),(48,17)],s['tip'],2)
    # Recessed, inactive Mạch Ấn; no collectible/objective or light effect.
    paths=[[(39,46),(49,38),(58,45),(57,63),(48,72),(38,64),(39,46),(48,50),(48,64)],
           [(37,48),(44,40),(56,40),(59,49),(55,58),(42,58),(42,70),(54,70)],
           [(38,43),(54,43),(58,52),(50,59),(57,68),(44,77),(37,68),(43,60),(38,43)]][kind]
    q.line([(x+1,y+1) for x,y in paths],s['light'],2);q.line(paths,'#4c635b',2)
    q.line([(44,48),(49,45),(53,48)],s['copper'],1)
    q.line([[(31,88),(40,81),(47,88),(44,98),(52,107)],[(63,79),(53,83),(56,95),(49,106)],[(32,31),(39,38),(36,53)]][kind],s['edge'],2)
    for x,y in [[(34,79),(48,111),(60,94)],[(32,42),(43,103),(60,118)],[(35,85),(53,29),(62,110)]][kind]:
        q.poly([(x,y),(x+5,y-2),(x+9,y+1),(x+6,y+4),(x+1,y+3)],'#737f69');q.line([(x,y),(x+5,y-2),(x+8,y)],'#b1b18d')
    q.poly([(19,138),(29,135),(48,138),(74,136),(85,141),(12,143)],'#555d4b')
    return q.export()

def gate():
    q=Pixel(1152,1296);s=STONE
    # Two piers carry a corbelled lintel, inset jambs and a closed stone leaf.
    # The functional opening/root stays at the old center; all steps are paint.
    q.poly([(9,421),(25,412),(354,412),(377,424),(377,431),(5,431)],s['edge'])
    block(q,(17,416,367,427),1);block(q,(27,407,357,417),0)
    # Deep inner recess and closed twin slabs.
    q.poly([(73,407),(72,160),(101,89),(134,73),(252,73),(284,93),(311,162),(311,407)],'#293735')
    q.poly([(99,406),(98,170),(118,120),(143,102),(242,102),(268,121),(287,171),(286,406)],'#505d51')
    q.poly([(104,402),(103,174),(123,127),(145,112),(188,112),(187,402)],'#66715e')
    q.poly([(196,112),(238,112),(260,130),(280,175),(280,402),(195,402)],'#45554c')
    q.line([(191,111),(190,406)],'#263530',3)
    # Door fields with shallow bronze-gray carved geometry, no sci-fi crystal.
    for x in [116,208]:
        q.poly([(x,178),(x+26,157),(x+51,180),(x+51,326),(x+27,347),(x,325)],'#394c43')
        q.line([(x+2,180),(x+26,161),(x+48,181),(x+48,322),(x+27,342)],'#7c8870',2)
        q.line([(x+14,219),(x+28,208),(x+37,221),(x+37,248),(x+25,259),(x+14,248),(x+14,219)],'#969979',2)
        q.line([(x+25,259),(x+25,298),(x+15,307)],'#6f826d',2)
        q.line([(x+9,283),(x+16,289),(x+12,300)],'#33473c',2)
    # Tall piers are several large architectural stones, not a terrain brick fill.
    for side,x in enumerate([31,295]):
        block(q,(x-5,374,x+62,407),side)
        for j,(y,yy) in enumerate([(295,374),(213,295),(139,213)]):
            block(q,(x,y,x+55,yy),j+side)
            q.poly([(x+10,y+8),(x+34,y+8),(x+34,yy-8),(x+10,yy-8)],s['shade'])
            q.line([(x+11,y+10),(x+30,y+10),(x+30,y+26),(x+20,y+26),(x+20,yy-14)],'#a6ad8b',2)
            q.line([(x+14,yy-22),(x+23,yy-29),(x+31,yy-21)],'#46574e',2)
        block(q,(x-9,120,x+64,140),side+1)
        # Abutment/faceted shoulder under the cornice.
        q.poly([(x,120),(x+5,83),(x+28,58),(x+55,81),(x+55,120)],s['edge'])
        q.poly([(x+6,117),(x+10,86),(x+28,67),(x+32,83),(x+22,117)],s['light'])
        q.poly([(x+32,83),(x+28,67),(x+48,86),(x+50,117),(x+22,117)],s['shade'])
    # Recessed arch springing behind the heavy lintel.
    q.poly([(84,159),(99,120),(122,91),(144,83),(241,83),(267,97),(288,132),(301,159),(283,160),(264,124),(241,109),(145,109),(121,124),(102,160)],s['body'])
    q.line([(91,156),(107,121),(130,99),(145,94),(240,94),(261,106),(279,133),(290,155)],s['tip'],2)
    # Layered crown: broad stone cap and muted incised cloud/flow frieze.
    block(q,(24,62,361,82),0);block(q,(39,37,348,63),1)
    q.poly([(42,37),(70,20),(132,20),(146,12),(238,12),(252,20),(318,20),(345,37)],s['edge'])
    q.poly([(49,34),(74,24),(135,24),(149,17),(235,17),(249,24),(315,24),(338,34)],s['light'])
    q.line([(76,25),(134,25),(148,18),(232,18)],s['tip'],2)
    for x,yy in [(64,45),(102,45),(264,45),(304,45)]:
        q.line([(x,yy+10),(x+9,yy+10),(x+12,yy+4),(x+19,yy+4),(x+24,yy+11),(x+18,yy+16),(x+10,yy+16)],'#4f655a',2)
    block(q,(153,31,231,68),0)
    q.line([(169,40),(181,40),(181,48),(195,48),(195,41),(214,41),(214,54),(201,54),(201,61),(179,61)],'#4c6459',2)
    # Individual chips and structural cracks differ left/right.
    for x,y in [(39,189),(62,322),(303,240),(328,358),(111,46),(279,70),(90,396)]:
        q.poly([(x,y),(x+5,y-3),(x+12,y+1),(x+10,y+6),(x+2,y+5)],s['deep']);q.line([(x,y-1),(x+5,y-4),(x+12,y)],s['tip'])
    q.line([(300,84),(310,101),(306,117),(313,134)],'#333f39',2)
    q.line([(53,370),(61,353),(56,336)],'#b9b793',2)
    # Worn architectural faces: connected chips, recessed erosion and a few
    # broader quiet stains, all authored rather than a noise/grain overlay.
    sites=[(43,157,1),(47,236,.9),(42,312,1.3),(62,346,.7),
           (306,165,.8),(312,257,1.25),(302,331,1),(335,382,.7),
           (74,47,1),(246,46,.9),(122,69,.8),(270,74,1.2),
           (127,143,.7),(249,138,.8),(119,367,1.2),(254,350,.8)]
    for i,(x,y,k) in enumerate(sites):
        def ps(points):return [(round(x+a*k),round(y+b*k)) for a,b in points]
        q.poly(ps([(0,6),(5,1),(12,3),(17,0),(24,6),(19,12),(10,10),(5,15),(0,12)]),'#77836c')
        q.poly(ps([(2,5),(6,2),(12,5),(17,2),(21,6),(15,7),(10,6),(6,10)]),'#a6ac8a')
        q.line(ps([(6,12),(11,13),(15,11),(21,15)]),'#536452')
        if i%3==0:q.line(ps([(19,17),(17,23),(20,29),(15,34)]),'#66745e')
    # Visible joints of the heavy arch stones, radiating into its deep recess.
    for line in [[(111,122),(122,132)],[(132,103),(142,116)],[(164,94),(166,109)],
                 [(217,94),(215,110)],[(251,104),(244,117)],[(274,127),(262,137)]]:
        q.line(line,'#46534b',2);q.line([(x+2,y) for x,y in line],s['light'])
    return q.export()

def backwall(data):
    # Preserve the original canyon attachment contour and its fixed placement.
    old=backwall_mask();rect=(0,0,1728,1728)
    v=View(rect);v.poly([(-10,-10),(600,-10),(600,600),(-10,600)],'body')
    left=[(-20,0),(24,108),(-4,207),(41,360),(29,580)];middle=[(219,0),(183,126),(236,280),(202,395),(249,580)];right=[(570,0),(509,141),(552,307),(510,419),(582,580)]
    face(v,left,middle,1);face(v,middle,right,3)
    relief(v,[(94,147,-1,1.6),(416,235,1,1.5),(159,447,-1,1.1),(453,493,-1,.8)])
    weather(v,[(72,57,1.2),(324,68,1.45),(388,352,1.4),(71,366,.9)])
    im=v.export(rect);im.putalpha(old.getchannel('A'))
    return Image.composite(im,Image.new('RGBA',im.size),im.getchannel('A'))

def reveal_supported_edges(im,data):
    """A lower-root boulder may not hide the independent upper standing lip.

    Restore only 18px of the existing material at an existing surface. No
    geometry, alpha cutout, sprite movement or collision is generated here.
    """
    for p in data['scene']['placements']:
        if not p['asset'].startswith('sand_boulder_'):continue
        x,y=p['xy_px'];src=data['assets'][p['asset']];root=y+src.height
        for s in data['layout']['surfaces']:
            a,b=s['x_span_px'];yy=s['y_px'];a=max(a,x);b=min(b,x+src.width)
            if a>=b or not y<=yy<root:continue
            for place in data['full_material']['fields']:
                fx,fy=place['xy_px'];field=data['full_assets'][place['asset']]
                lo=max(a,fx);hi=min(b,fx+field.width)
                if lo<hi:im.alpha_composite(field.crop((lo-fx,yy-fy,hi-fx,yy-fy+18)),(lo,yy))


def boulder_mask():
    q=Pixel(576,360)
    q.poly([(3,92),(14,33),(48,13),(77,21),(103,4),(158,14),(185,42),(181,97),(166,118),(8,119)],'#ffffff')
    q.line([(9,119),(58,119),(91,117),(137,119),(167,118)],'#ffffff',2)
    return q.export()

def backwall_mask():
    q=Pixel(1728,1728)
    q.poly([(0,150),(28,83),(73,42),(142,26),(170,3),(212,18),(249,5),(310,23),(352,0),(419,40),(470,38),(546,101),(575,171),(563,258),(575,389),(553,546),(543,575),(23,575),(9,491),(17,384),(0,302)],'#ffffff')
    return q.export()

def assets(data,r):
    images={f'p03_field_{i}':field(data,r,rect) for i,rect in enumerate(PANELS)}
    for i in range(6):
        images[f'p03_far_{i}']=background((i*3072,0,3072,2592))
        place=next(p for p in data['scene']['placements'] if p['asset']==f'mid_canyon_{i}')
        images[f'p03_mid_{i}']=background((i*3072,place['xy_px'][1],3072,2592),True)
    for i in range(3):
        images[f'p03_tree_{i}']=tree(i);images[f'p03_seal_{i}']=seal(i)
        images[f'p03_grass_{i}']=plants(i);images[f'p03_shrub_{i}']=plants(i,True)
        images[f'p02r_sand_boulder_{i}']=boulder(boulder_mask(),i)
    images['p03_huyen_mon']=gate();images['p03_gate_backwall']=backwall(data)
    return images
