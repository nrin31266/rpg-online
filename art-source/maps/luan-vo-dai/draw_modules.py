"""Original Forest arena modules; 3px authored clusters, overhead light.

Only the accepted Pixel utility is imported. No reference bitmap, panorama,
noise sampler, tinting or generation service is used to construct these assets.
"""
import importlib.util
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
ROOT=Path(__file__).resolve().parents[3]
spec=importlib.util.spec_from_file_location('arena_pixel',ROOT/'art-source/maps/van-khe-thon/draw.py')
base=importlib.util.module_from_spec(spec);spec.loader.exec_module(base)
Pixel=base.Pixel
P=dict(ink='#344546',stone_deep='#495d5e',stone_shade='#657673',stone='#84918a',stone_half='#778781',stone_light='#a8b09e',stone_tip='#c0c3ac',joint='#5b6b67',
 wood_ink='#3e352d',wood_deep='#594331',wood='#87633e',wood_light='#ac8150',wood_tip='#c8a16a',wood_worn='#927653',
 red_deep='#593b37',red='#7d4b42',red_light='#a86d56',bronze='#b0a077',bronze_shade='#7d7051',
 roof_ink='#2f4648',roof_deep='#3c5859',roof='#527172',roof_light='#7c9590',roof_tip='#a0afa2',green='#4b6650')
def poly(q,ps,c):q.poly(ps,P.get(c,c))
def line(q,ps,c,w=1):q.line(ps,P.get(c,c),w)
def rect(q,b,c):q.rect(b,P.get(c,c))

class View:
    def __init__(self,rect):
        x,y,w,h=rect;self.ox=x//3-8;self.oy=y//3-8;self.q=Pixel(w+48,h+48)
    def points(self,ps):return [(round(x-self.ox),round(y-self.oy)) for x,y in ps]
    def poly(self,ps,c):poly(self.q,self.points(ps),c)
    def line(self,ps,c,w=1):line(self.q,self.points(ps),c,w)
    def export(self,rect):return self.q.export().crop((24,24,rect[2]+24,rect[3]+24))

def stone_face(q,box,k):
    x,y,xx,yy=box
    poly(q,[(x,y+1),(x+3,y),(xx-4,y),(xx,y+2),(xx-1,yy-1),(x+1,yy)],'joint')
    poly(q,[(x+1,y+3),(x+4,y+1),(xx-4,y+1),(xx-2,yy-2),(x+2,yy-1)],['stone','stone_half','stone','stone_shade'][k%4])
    line(q,[(x+3,yy-4),(x+3,y+3),(xx-5,y+3)],'stone_light')
    poly(q,[(x+4,yy-2),(xx-2,yy-2),(xx-1,y+4),(xx-4,y+6),(xx-5,yy-5),(x+7,yy-5)],'stone_shade')
    if xx-x>45 and yy-y>16 and k%4!=2:
        a=x+11+(k%3)*8;b=y+9
        poly(q,[(a,b),(a+13,b-3),(a+25,b+1),(a+41,b-1),(a+35,b+6),(a+19,b+4),(a+8,b+8)],'stone_half')
        line(q,[(a+1,b),(a+13,b-2),(a+24,b+2)],'stone_light')
    if k%7==1:
        line(q,[(xx-17,y+2),(xx-23,y+8),(xx-20,y+16)],'joint')
        line(q,[(xx-16,y+2),(xx-21,y+8)],'stone_light')

def foundation(rectangle):
    """Dressed architectural masonry, hand-composed world courses, no texture reset."""
    v=View(rectangle);v.poly([(0,336),(960,336),(960,480),(0,480)],'stone_shade')
    # Each course has its own unequal joints; no periodic width/crack recipe.
    courses=[(336,360,[-22,84,251,379,562,684,831,987]),
             (360,390,[-65,132,309,426,607,773,936,1040]),
             (390,421,[-11,97,264,462,591,747,884,1040]),
             (421,454,[-43,161,283,401,582,711,909,1040]),
             (454,480,[-88,71,227,411,537,719,859,1020])]
    # Large faces stay quiet, highlights describe dressed edges rather than cliffs.
    colors=['#82908a','#7b8b85','#87958d','#7e8c87','#89958e','#7d8c86']
    for row,(y,yy,joints) in enumerate(courses):
        for j,(x,xx) in enumerate(zip(joints,joints[1:])):
            bevel=2 if (row+j)%3 else 3
            ps=[(x+bevel,y),(xx-3,y),(xx,y+2),(xx-1,yy-2),(xx-4,yy),(x+2,yy),(x,yy-3),(x,y+3)]
            v.poly(ps,'joint')
            v.poly([(x+2,y+3),(xx-3,y+2),(xx-3,yy-3),(x+3,yy-2)],colors[(row*3+j)%6])
            v.line([(x+3,yy-4),(x+3,y+3),(xx-5,y+3)],'#a0ac9b')
            v.line([(x+4,yy-2),(xx-2,yy-2),(xx-1,y+4)],'#637670')
            if (row,j) in [(0,3),(1,2),(2,5),(3,1),(4,6)]:
                v.line([(x+11,y+5),(x+17,y+6),(x+21,y+4)],'#b0b7a5')
    # Sparse, different abrasion marks placed on specific individual blocks.
    for ps,c,w in [([(38,375),(54,373),(65,377)],'#899991',1),
                   ([(355,369),(367,367),(373,370),(388,370)],'#9aa89b',1),
                   ([(692,381),(704,380),(710,377)],'#73847d',1),
                   ([(189,400),(204,399),(212,402),(227,402)],'#95a398',1),
                   ([(782,402),(792,406),(804,405)],'#9ba89b',1),
                   ([(478,435),(493,432),(509,434)],'#8c9b90',1),
                   ([(332,463),(341,467),(353,466)],'#73847d',1)]:v.line(ps,c,w)
    # Two restrained repaired joints, at different angles/lengths; no repeating wave.
    for ps in [[(128,360),(125,366),(126,371)],[(591,411),(587,417),(588,421)]]:
        v.line(ps,'joint');v.line([(x+1,y) for x,y in ps],'#a0ac9b')
    return v.export(rectangle)

def court_cap(kind):
    q=Pixel(144,72)
    rect(q,(0,0,47,23),'stone_shade');rect(q,(0,0,47,3),'stone_light')
    rect(q,(0,4,47,7),'stone');rect(q,(0,8,47,11),'stone_deep')
    rect(q,(0,12,47,20),'stone_half');line(q,[(0,12),(47,12)],'stone_light');rect(q,(0,21,47,23),'stone_deep')
    # Breaks are confined to the fascia; support Y and joining edges are fixed.
    if kind in [0,1,2]:
        for x,length in [[(9,14),(31,8)],[(17,20)],[(5,9),(28,14)]][kind]:
            line(q,[(x,15),(x+length,15)],'stone_shade');line(q,[(x+2,16),(x+length-3,16)],'stone_light')
    else:
        x=1 if kind=='left' else 45
        rect(q,(x,4,x+1,20),'stone_deep');line(q,[(x-1,5),(x-1,18)],'stone_tip')
    return q.export()

def footing_trim():
    q=Pixel(144,48);rect(q,(0,0,47,15),'stone_deep');rect(q,(0,1,47,5),'stone_half');line(q,[(0,1),(47,1)],'stone_light');rect(q,(0,8,47,13),'stone_shade');return q.export()

def boundary():
    """Full-height enclosing architectural pier, same 144px collision footprint."""
    q=Pixel(144,1440)
    rect(q,(0,0,47,479),'stone_deep');rect(q,(3,0,44,479),'stone_half')
    # One continuous carved shaft with recessed panels, not stacked brick tiles.
    rect(q,(6,0,40,312),'stone');rect(q,(7,0,10,311),'stone_light');rect(q,(36,0,42,311),'stone_shade')
    for y,yy in [(24,108),(126,216),(234,306)]:
        poly(q,[(14,y),(31,y),(34,y+3),(34,yy-4),(30,yy),(14,yy),(12,yy-3),(12,y+3)],'stone_shade')
        line(q,[(14,yy-3),(14,y+2),(30,y+2)],'stone_light')
        line(q,[(17,y+5),(28,y+5),(29,y+8)],'stone_half')
        if y==126:
            line(q,[(19,y+15),(19,yy-16)],'stone_half');line(q,[(26,y+23),(26,yy-11)],'stone_half')
    # Capital/bonding moulding and heavy footing meet the court edge at Y1008.
    for y,h,w in [(4,8,47),(14,9,43),(112,8,45),(219,9,45),(307,8,45),(316,10,47),(329,8,47),(337,14,47),(352,20,45)]:
        x=(48-w)//2;rect(q,(x,y,x+w-1,y+h),'stone_deep');rect(q,(x+1,y+1,x+w-2,y+4),'stone_light');rect(q,(x+2,y+5,x+w-2,y+h-2),'stone_half')
    for y,yy in [(374,423),(425,479)]:stone_face(q,(2,y,45,yy),2)
    # Warm timber binding relates the pier to the rear rail/canopy without glow.
    for y in [21,313,333]:
        rect(q,(2,y,45,y+3),'wood_deep');line(q,[(3,y),(44,y)],'wood_worn')
        for x in [7,39]:rect(q,(x,y+1,x+1,y+2),'bronze_shade')
    return q.export()

def post():
    q=Pixel(120,528)
    stone_face(q,(0,162,39,175),2);stone_face(q,(3,155,36,162),0)
    poly(q,[(8,4),(31,4),(33,151),(29,156),(9,156),(6,149)],'wood_ink')
    rect(q,(9,5,29,151),'red');rect(q,(10,5,13,150),'red_light');rect(q,(26,6,31,149),'red_deep')
    line(q,[(15,28),(14,62),(16,77)],'#8e5c48');line(q,[(22,92),(21,120),(22,141)],'red_deep')
    line(q,[(14,102),(14,123)],'wood_worn')
    # Mortise head and shoulder have mass and a dark undercut.
    for y in [4,20,145]:
        rect(q,(5,y,34,y+6),'wood_ink');rect(q,(6,y+1,33,y+4),'wood_deep');line(q,[(6,y+1),(33,y+1)],'wood_light')
        for x in [10,28]:rect(q,(x,y+2,x+1,y+3),'bronze_shade')
    poly(q,[(3,7),(36,7),(34,16),(31,20),(8,20),(5,16)],'wood_deep')
    line(q,[(4,8),(35,8),(33,13)],'wood_tip');line(q,[(9,17),(30,17)],'wood_light')
    rect(q,(17,9,22,14),'bronze_shade');rect(q,(18,10,20,12),'wood_worn')
    return q.export()

def beam():
    q=Pixel(1008,144)
    poly(q,[(0,0),(335,0),(333,22),(318,33),(17,33),(2,22)],'wood_ink')
    rect(q,(3,2,332,12),'wood');line(q,[(4,2),(330,2)],'wood_tip')
    rect(q,(11,14,324,22),'red_deep');line(q,[(12,14),(323,14)],'wood_light')
    rect(q,(20,25,315,32),'wood_deep')
    for x in [28,89,244,305]:
        line(q,[(x,15),(x+9,15),(x+9,21),(x+17,21),(x+17,25)],'wood_worn')
    return q.export()

def corbel():
    q=Pixel(144,144)
    poly(q,[(0,0),(47,0),(47,8),(41,8),(41,17),(31,17),(31,27),(20,27),(20,39),(8,47),(3,42),(11,33),(11,19),(0,12)],'wood_ink')
    poly(q,[(2,1),(46,1),(46,5),(37,5),(37,14),(27,14),(27,24),(16,24),(16,37),(9,43),(7,40),(14,30),(14,16),(3,10)],'wood')
    line(q,[(2,1),(45,1),(45,4),(36,4),(36,13),(26,13),(26,23),(15,23)],'wood_tip')
    line(q,[(8,10),(19,14),(19,27)],'wood_light');return q.export()

def roof(kind):
    # The middle's 48 logical-pixel period matches the staggered clay courses.
    w=216 if kind!='middle' else 144;q=Pixel(w,216);W=w//3
    if kind=='right':return roof('left').transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    def edge(x):
        if kind=='middle':return 6
        pts=[(0,39),(7,42),(17,40),(29,33),(43,21),(57,12),(71,6)]
        for (a,b),(c,d) in zip(pts,pts[1:]):
            if a<=x<=c:return round(b+(d-b)*(x-a)/(c-a))
        return 6
    top=[(x,edge(x)) for x in range(W)]
    poly(q,top+[(W-1,68),(0,68)],'roof_ink')
    poly(q,[(x,edge(x)+2) for x in range(W)]+[(W-1,60),(0,60)],'roof')
    # Staggered rounded tile lips; each column has lit crown and dark overlap.
    for row,yy in enumerate([7,19,31,43,55]):
        for x in range(-8+(row%2)*4,W,8):
            a=max(0,x);b=min(W-1,x+7)
            if b-a<2:continue
            y=max(yy,edge((a+b)//2)+2)
            if y>yy+7 or y>58:continue
            poly(q,[(a,y+1),(a+1,y),(b-1,y),(b,y+2),(b,yy+9),(b-1,yy+11),(a+1,yy+11),(a,yy+9)],'roof_deep')
            poly(q,[(a+1,y+1),(b-1,y+1),(b-1,yy+8),(a+1,yy+8)],'roof')
            line(q,[(a+2,y+2),(a+2,yy+7)],'roof_light')
            line(q,[(a+1,yy+9),(b-2,yy+9)],'roof_light')
            if (x//8+row)%4==0:line(q,[(a+2,yy+3),(a+4,yy+3)],'roof_tip')
    line(q,[(x,edge(x)) for x in range(W)],'roof_light')
    if kind=='left':line(q,[(0,40),(7,43),(17,41),(30,34)],'roof_tip')
    rect(q,(0,62,W-1,67),'roof_deep');line(q,[(0,62),(W-1,62)],'roof_light')
    rect(q,(0,68,W-1,71),'wood_deep');line(q,[(0,68),(W-1,68)],'wood_light')
    for x in range(1,W,8):
        q.oval((x,63,min(x+5,W-1),67),P['roof_ink']);q.line([(x+1,63),(min(x+4,W-1),63)],P['roof_light'])
        rect(q,(x+2,65,min(x+3,W-1),65),'roof')
    return q.export()

def ridge():
    q=Pixel(144,36);poly(q,[(0,9),(2,3),(46,3),(47,9),(47,11),(0,11)],'roof_deep');line(q,[(2,3),(45,3)],'roof_tip',2)
    for x in range(3,48,8):line(q,[(x,5),(x+3,5),(x+4,9)],'roof_light')
    return q.export()

def gate_leaf(kind):
    """Retained module IDs now represent narrow side screens; central bay is open."""
    q=Pixel(384,432)
    # Only a 90px framed return at either jamb; no closed central door plane.
    poly(q,[(0,0),(29,0),(29,143),(0,143)],'wood_ink')
    rect(q,(3,4,25,139),'red_deep');rect(q,(4,5,7,137),'red')
    for x in [12,21]:
        line(q,[(x,5),(x,137)],'wood');line(q,[(x+1,7),(x+1,130)],'red')
    for y in [3,40,109,138]:
        rect(q,(1,y,28,y+3),'wood_deep');line(q,[(2,y),(27,y)],'wood_worn')
    line(q,[(6,11),(20,11),(20,31),(11,31),(11,21)],'wood_worn')
    line(q,[(6,118),(20,118),(20,131),(8,131)],'wood_worn')
    for y in [41,110]:
        for x in [5,23]:rect(q,(x,y,x+1,y+1),'bronze_shade')
    im=q.export();return im if kind=='left' else im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)

def frieze():
    q=Pixel(768,72);rect(q,(0,0,255,23),'wood_deep');rect(q,(2,3,253,19),'wood_ink')
    for x in range(5,250,12):rect(q,(x,5,x+2,17),'wood_light');line(q,[(x,5),(x+8,5),(x+8,15)],'wood')
    line(q,[(0,1),(255,1)],'wood_tip');line(q,[(0,22),(255,22)],'wood_light');return q.export()

def plaque():
    q=Pixel(432,96);poly(q,[(1,1),(141,1),(143,5),(143,27),(139,31),(3,31),(0,27),(0,5)],'wood_ink')
    rect(q,(3,3,140,28),'wood_deep');line(q,[(4,3),(139,3),(139,27)],'bronze_shade',2);line(q,[(6,5),(137,5)],'wood_tip')
    for x in [5,137]:rect(q,(x,13,x+1,15),'bronze')
    im=q.export();mask=Image.new('L',im.size);d=ImageDraw.Draw(mask);font=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',36)
    title='LUẬN VÕ ĐÀI';box=d.textbbox((0,0),title,font=font);x=(im.width-d.textlength(title,font=font))/2;y=(im.height-(box[3]-box[1]))/2-box[1]
    d.text((round(x),round(y)),title,font=font,fill=255);mask=mask.point(lambda a:255 if a>=128 else 0)
    ink=Image.new('RGBA',im.size,P['bronze']);ink.putalpha(mask);im.alpha_composite(ink);return im

def fence(kind='wide'):
    """Low open balustrade, broad horizontal rails and sparse joined lattice bays."""
    w=288 if kind=='wide' else 144;q=Pixel(w,216);W=w//3
    for y,h in [(13,6),(61,6)]:
        rect(q,(0,y,W-1,y+h),'wood_ink');rect(q,(0,y+1,W-1,y+4),'wood');line(q,[(0,y+1),(W-1,y+1)],'wood_light');line(q,[(0,y+h),(W-1,y+h)],'wood_deep')
    for x in range(6,W-30,40):
        rect(q,(x,20,x+3,60),'wood_deep');line(q,[(x,21),(x,58)],'wood_light')
        rect(q,(x+28,20,min(x+31,W-1),60),'wood_deep');line(q,[(x+28,21),(x+28,58)],'wood_worn')
        line(q,[(x+2,32),(x+29,32),(x+29,48),(x+12,48),(x+12,40),(x+21,40)],'wood_deep',2)
        line(q,[(x+3,31),(x+29,31)],'wood_worn')
    # Low stone shoe and shallow contact shade are below the actors' head band.
    rect(q,(0,68,W-1,71),'stone_shade');line(q,[(0,68),(W-1,68)],'stone_half')
    return q.export()

def fence_post():
    q=Pixel(72,288)
    stone_face(q,(1,84,22,95),2);stone_face(q,(3,79,20,84),0)
    rect(q,(7,20,16,78),'wood_ink');rect(q,(8,21,14,77),'wood');line(q,[(8,23),(8,75)],'wood_light');rect(q,(13,23,15,76),'wood_deep')
    for y in [17,27,75]:rect(q,(5,y,18,y+3),'wood_deep');line(q,[(5,y),(18,y)],'wood_worn')
    poly(q,[(2,17),(5,10),(10,7),(14,7),(19,10),(21,17)],'wood_ink');poly(q,[(4,15),(7,10),(11,9),(15,10),(19,15)],'wood_light')
    line(q,[(3,18),(20,18)],'bronze_shade');return q.export()

def flag():
    q=Pixel(144,432)
    # Cast cap, crossbar joints and weighted cloth; static, same cloth on both sides.
    stone_face(q,(1,136,17,143),2);stone_face(q,(3,132,16,136),0)
    rect(q,(7,5,11,131),'wood_deep');line(q,[(8,7),(8,129)],'wood_light')
    poly(q,[(6,5),(7,2),(9,0),(12,3),(12,5)],'bronze_shade');line(q,[(8,2),(9,1),(11,3)],'bronze')
    rect(q,(5,9,42,12),'wood_ink');line(q,[(6,9),(41,9)],'wood_light')
    for x in [14,37]:line(q,[(x,11),(x,17)],'bronze_shade',2)
    poly(q,[(13,16),(39,16),(39,40),(37,65),(40,90),(37,105),(25,111),(13,106),(15,88),(12,67),(14,43)],'red_deep')
    poly(q,[(15,18),(37,18),(36,44),(34,64),(37,89),(35,102),(26,107),(16,103),(18,86),(15,66),(17,44)],'red')
    poly(q,[(17,19),(22,19),(22,42),(19,63),(22,86),(21,99),(18,100),(19,87),(16,66),(19,42)],'red_light')
    poly(q,[(29,20),(34,20),(32,44),(30,65),(33,87),(31,103),(27,105),(29,85),(26,64)],'#6c433c')
    line(q,[(15,18),(37,18)],'wood_worn');line(q,[(17,102),(26,107),(35,102)],'wood_worn')
    line(q,[(24,25),(29,28),(27,39)],'#9d6652')
    for x,y in [(21,109),(26,112),(32,108)]:line(q,[(x,y),(x,y+4)],'wood_deep')
    return q.export()

def lantern():
    q=Pixel(84,144);line(q,[(13,0),(13,8)],'wood_deep',2)
    poly(q,[(7,7),(20,7),(25,16),(24,31),(18,39),(8,39),(3,31),(2,16)],'red_deep')
    poly(q,[(7,10),(18,10),(21,17),(21,29),(17,35),(8,35),(5,29),(5,18)],'red');line(q,[(8,12),(7,30),(10,34)],'red_light')
    for y in [8,37]:rect(q,(7,y,19,y+2),'bronze_shade')
    line(q,[(13,40),(13,47)],'red',2);return q.export()

def background(rectangle,layer):
    v=View(rectangle)
    if layer=='far':
        v.poly([(-30,-30),(1000,-30),(1000,500),(-30,500)],'#c1cbbb')
        ridge=[(-30,201),(12,168),(29,158),(34,142),(47,153),(60,151),(79,165),(102,134),(117,126),(121,108),(132,97),(146,114),(158,117),(170,142),(193,159),(222,134),(241,131),(257,119),(271,132),(289,139),(304,162),(321,175),(349,155),(371,150),(391,130),(406,154),(425,163),(453,191),(477,151),(496,144),(507,127),(517,116),(537,138),(553,143),(576,151),(609,112),(630,105),(636,87),(649,76),(665,98),(681,104),(698,131),(713,142),(742,128),(760,131),(779,115),(795,132),(814,139),(842,161),(868,131),(892,122),(903,98),(920,120),(938,126),(959,153),(1000,187)]
        v.poly(ridge+[(1000,500),(-30,500)],'#acbba9')
        for x,y in [(132,97),(257,119),(391,130),(517,116),(649,76),(779,115),(903,98)]:
            # Broken ledges and stepped gullies rather than flat triangle facets.
            v.poly([(x,y),(x+7,y+17),(x+13,y+18),(x+19,y+39),(x+37,y+49),(x+32,y+52),(x+20,y+47),(x+14,y+34),(x+8,y+31),(x+4,y+17),(x-5,y+29)],'#b7c3b1')
            v.line([(x-5,y+27),(x-12,y+44),(x-21,y+46),(x-26,y+58)],'#a1b29f',2)
            v.line([(x+22,y+67),(x+36,y+64),(x+44,y+72),(x+61,y+73)],'#a3b4a0',2)
        v.poly([(x+21,y+93) for x,y in ridge]+[(1000,500),(-30,500)],'#9caf9d')
    elif layer=='mid':
        shapes=[(-60,272,151,72),(71,238,129,83),(227,291,143,64),(386,259,107,80),(533,282,139,66),(708,236,119,86),(842,266,174,79)]
        for x,y,w,h in shapes:
            ps=[(0,70),(3,45),(15,39),(15,20),(28,25),(37,8),(49,15),(64,0),(76,14),(88,9),(100,31),(96,49),(106,65),(99,100),(0,100)]
            v.poly([(x+a*w/100,y+b*h/100) for a,b in ps],'#8ea691')
            v.poly([(x+a*w/100+11,y+b*h/100+13) for a,b in ps[:12]]+[(x+w,y+h),(x+9,y+h)],'#839e87')
            for j,(dx,dy) in enumerate([(15,34),(44,19),(69,36),(88,50),(34,62)]):
                xx=x+dx*w/100;yy=y+dy*h/100
                v.poly([(xx-3,yy+9),(xx,yy),(xx+3,yy+3),(xx+4,yy-9),(xx+7,yy-13),(xx+10,yy-3),(xx+12,yy-5),(xx+15,yy+8),(xx+10,yy+10),(xx+8,yy+14),(xx+4,yy+11)],'#91aa93' if j%2 else '#7e9b84')
                v.line([(xx+7,yy+2),(xx+7,yy+20)],'#7c9881')
    else:
        # A few recognisable foliage clusters behind the enclosure; no plants
        # or architecture are allowed to intrude into the playable floor.
        for x,y,w,h in [(-11,211,109,124),(123,251,98,92),(785,241,91,101),(901,188,127,149)]:
            v.poly([(x+w*.45,y+h),(x+w*.44,y+31),(x+w*.5,y+25),(x+w*.55,y+h)],'#7d927d')
            for dx,dy,ww,hh,k in [(0,22,.65,.35,0),(.28,0,.62,.39,1),(.43,.3,.51,.31,2),(.03,.48,.72,.32,1)]:
                xx=x+dx*w;yy=y+dy*h;a=ww*w;b=hh*h
                ps=[(0,42),(9,15),(23,20),(30,0),(49,7),(60,0),(73,15),(89,11),(100,38),(91,62),(97,78),(75,86),(62,100),(42,91),(23,100),(17,78),(3,70)]
                v.poly([(xx+u*a/100,yy+z*b/100) for u,z in ps],['#728c75','#78947c','#6d8972'][k])
                v.line([(xx+a*.2,yy+b*.3),(xx+a*.29,yy+b*.21),(xx+a*.42,yy+b*.27)],'#90a58a',2)
                # Deliberate leaf masses follow each crown, not random speckles.
                for u,z in [(.18,.48),(.39,.23),(.62,.39),(.48,.68),(.79,.58)]:
                    lx=xx+a*u;lz=yy+b*z
                    v.poly([(lx-6,lz),(lx-3,lz-4),(lx+1,lz-2),(lx+5,lz-5),(lx+9,lz-1),(lx+7,lz+4),(lx,lz+5)],'#7f9b80')
                    v.line([(lx-3,lz-1),(lx,lz-3),(lx+3,lz-1)],'#8da487')
        for x,y,h in [(51,254,80),(83,232,104),(868,248,85),(898,263,69)]:
            v.poly([(x,y),(x+2,y),(x+3,y+h),(x,y+h)],'#68866e')
            for dy in [12,34,57,76]:
                if dy>h:continue
                v.line([(x-1,y+dy),(x+3,y+dy)],'#9bae91')
                v.line([(x+1,y+dy),(x-12,y+dy-11),(x-19,y+dy-10)],'#728d72')
                v.poly([(x-11,y+dy-10),(x-22,y+dy-14),(x-16,y+dy-5)],'#6d8a70')
                v.poly([(x+2,y+dy-3),(x+13,y+dy-13),(x+10,y+dy-2)],'#7f9b80')
    return v.export(rectangle)


def background_architecture(rectangle):
    """Two small distant roof edges, garden enclosure; no temple/stands or new floor."""
    v=View(rectangle)
    # Continuous low rear precinct wall, partly hidden by tree belts/rail.
    v.poly([(0,282),(960,282),(960,336),(0,336)],'#95a895')
    v.line([(0,282),(960,282)],'#b0bca7',2);v.line([(0,287),(960,287)],'#859b89',2)
    for x in [18,184,367,596,771,943]:
        v.poly([(x,277),(x+8,277),(x+8,336),(x,336)],'#8a9f8c');v.line([(x+1,277),(x+7,277)],'#a6b6a0',2)
    # Independent, purpose-drawn distant roof silhouettes; never scaled foreground sprites.
    for x,y,w,h in [(57,211,182,62),(751,202,167,71)]:
        v.poly([(x+12,y+22),(x+w-12,y+22),(x+w-12,y+h),(x+12,y+h)],'#99aa98')
        v.poly([(x,y+22),(x+9,y+20),(x+30,y+7),(x+46,y),(x+w-45,y),(x+w-29,y+8),(x+w-9,y+21),(x+w,y+22),(x+w-3,y+27),(x+3,y+27)],'#7f9890')
        v.line([(x+30,y+8),(x+w-30,y+8)],'#a1b3a2')
        v.line([(x+3,y+22),(x+w-3,y+22)],'#9bac9a',2)
        v.line([(x+5,y+28),(x+w-5,y+28)],'#869c8e',2)
        for dx in range(25,w-19,24):
            v.line([(x+dx,y+29),(x+dx,y+h)],'#899f8b',2)
            v.line([(x+dx+3,y+34),(x+dx+15,y+34),(x+dx+15,y+47)],'#a9b6a0')
        for dx in range(26,w-25,16):v.line([(x+dx,y+10),(x+dx-8,y+20)],'#8da59a')
    return v.export(rectangle)

def assets():
    out={f'court_field_{i}':foundation((i*576,1008,576,432)) for i in range(5)}
    out.update({f'court_cap_{k}':court_cap(k) for k in ['left',0,1,2,'right']})
    out.update(footing_trim=footing_trim(),boundary_wall=boundary(),gate_post=post(),gate_beam=beam(),gate_corbel=corbel(),gate_ridge=ridge(),gate_frieze=frieze(),gate_plaque=plaque(),fence_panel=fence(),fence_panel_alt=fence('short'),fence_post=fence_post(),arena_flag=flag(),gate_lantern=lantern())
    out.update({f'gate_roof_{k}':roof(k) for k in ['left','middle','right']});out.update({f'gate_leaf_{k}':gate_leaf(k) for k in ['left','right']})
    for group in ['far','mid','foliage']:
        for i in range(3):out[f'bg_{group}_{i}']=background((i*960,0,960,1440),group)
    for i in range(3):out[f'bg_precinct_{i}']=background_architecture((i*960,0,960,1440))
    return out
