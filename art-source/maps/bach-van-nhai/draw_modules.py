"""Mountain family: authored angular limestone, stepped fractures, pine and cloud clusters.
No NSO bitmap input, random texture, blur or full-map raster. Native 3px clusters.
"""
import importlib.util
from pathlib import Path
from PIL import Image,ImageDraw,ImageChops
ROOT=Path(__file__).resolve().parents[3]
spec=importlib.util.spec_from_file_location('map05_pixel',ROOT/'art-source/maps/van-khe-thon/draw.py')
base=importlib.util.module_from_spec(spec);spec.loader.exec_module(base)
Pixel=base.Pixel
SOURCE_INPUTS=['art-source/maps/van-khe-thon/draw.py']
PAL=dict(ink='#414f4c',deep='#53625e',shadow='#62716b',body='#7f8b81',light='#9da596',tip='#b8bcaa',moss='#566b4d',mosslit='#81916a',earth='#8c7660')

def _boulder_contact_plane(q,x,y,w,h,kind=0):
    """A large connected fracture face; ledges/veins are clipped to its paint."""
    shapes=[[(0,12),(18,3),(43,6),(64,0),(89,4),(100,14),(96,36),(100,62),(93,89),(68,96),(44,93),(19,100),(2,88),(4,55),(0,37)],
            [(0,8),(22,0),(51,6),(76,1),(96,13),(100,34),(94,54),(97,83),(71,96),(42,92),(20,100),(0,89),(4,62),(0,39)],
            [(0,19),(19,0),(45,5),(73,1),(98,13),(100,50),(94,88),(77,94),(48,89),(19,100),(2,89),(5,55)]]
    ps=[(x+round(a*w/100),y+round(b*h/100)) for a,b in shapes[kind%3]]
    layer=Image.new('RGBA',q.im.size);dr=ImageDraw.Draw(layer)
    dr.polygon(ps,fill=PAL['body']);dr.line(ps+[ps[0]],fill=PAL['ink'],width=1)
    mask=layer.getchannel('A');mark=Image.new('RGBA',q.im.size);d=ImageDraw.Draw(mark)
    def pts(v):return [(x+round(a*w/100),y+round(b*h/100)) for a,b in v]
    def poly(v,c):d.polygon(pts(v),fill=PAL.get(c,c))
    def line(v,c,width=1):d.line(pts(v),fill=PAL.get(c,c),width=width)
    poly([(4,18),(20,8),(40,5),(55,11),(75,5),(91,16),(81,22),(58,20),(40,25),(24,20),(10,30)],'light')
    poly([(71,20),(86,19),(96,14),(94,45),(98,59),(84,80),(61,91),(56,80),(66,63),(62,49)],'shadow')
    poly([(14,66),(29,60),(37,66),(52,62),(60,70),(47,76),(28,73),(18,82)],'#8b9689')
    line([(9,39),(27,36),(34,39),(49,34),(62,36)],'light')
    line([(10,42),(26,40),(35,43),(51,38),(62,40)],'deep')
    line([(20,53),(32,50),(44,52),(51,49)],'shadow')
    if kind%3==0:line([(41,12),(39,25),(45,34),(41,47),(47,59),(43,77),(36,89)],'deep')
    elif kind%3==1:line([(68,13),(61,28),(66,37),(54,52),(57,67),(43,82)],'deep')
    else:line([(9,58),(28,54),(41,60),(58,54),(72,61),(92,57)],'deep')
    line([(45,36),(54,41),(60,42)],'deep')
    line([(41,49),(45,60),(41,75)],'light')
    line([(62,70),(75,66),(86,68)],'deep')
    line([(13,83),(23,81),(29,84)],'light')
    # Small selected chips rather than stipple/noise.
    for a,b,c in [(18,27,9),(61,24,8),(25,62,11),(53,83,9)]:
        poly([(a,b),(a+c,b-2),(a+c+3,b),(a+c,b+2),(a,b+2)],'tip' if b<40 else 'shadow')
    from PIL import ImageChops
    mark.putalpha(ImageChops.multiply(mark.getchannel('A'),mask));layer.alpha_composite(mark);q.im.alpha_composite(layer)

def rock_tile(role,variant=0):
    q=Pixel(72,72);q.rect((0,0,23,23),PAL['body'])
    # Repeat modules keep identical outer pixels, so variants share exact seams.
    if role=='body':
        lines=[[(4,8),(10,8),(14,6),(19,7)],[(3,17),(8,15),(13,16),(20,13)],[(4,13),(9,14),(15,11),(20,12)]][variant%3]
        q.line(lines,'#849084');q.line([(x,y+1) for x,y in lines],'#748277')
    elif role.startswith('top'):
        q.rect((0,0,23,1),'#58684f');q.rect((0,2,23,4),'#a6ad96');q.rect((0,5,23,8),PAL['deep'])
        q.poly([(0,9),(5,8),(10,10),(16,8),(20,10),(23,9),(23,12),(16,11),(9,13),(3,11),(0,12)],PAL['shadow'])
        for x,y,w in [[(3,2,4),(13,1,5),(20,3,2)],[(2,3,3),(9,1,6),(18,2,3)],[(4,1,6),(15,3,5)]][variant%3]:q.line([(x,y),(x+w,y)],'#c0c2ab')
        for x in [4,16]:q.line([(x,1),(x+2,0),(x+5,1)],'#788965')
        if role=='top_left':q.rect((0,1,1,23),PAL['ink']);q.line([(2,8),(2,23)],PAL['shadow'])
        if role=='top_right':q.rect((22,1,23,23),PAL['ink']);q.line([(21,8),(21,23)],PAL['light'])
    elif role=='left':q.rect((0,0,1,23),PAL['ink']);q.rect((2,0,4,23),PAL['shadow'])
    elif role=='right':q.rect((22,0,23,23),PAL['ink']);q.rect((19,0,21,23),PAL['deep'])
    elif role.startswith('bottom'):
        q.rect((0,20,23,23),PAL['ink']);q.line([(0,18),(8,19),(15,17),(23,18)],PAL['shadow'])
    return q.export()

def _boulder_contact_master():
    q=Pixel(648,360);q.poly([(7,90),(20,84),(55,90),(100,94),(138,86),(181,94),(208,88),(213,119),(9,119)],PAL['deep']);_boulder_contact_plane(q,3,22,106,90,2);_boulder_contact_plane(q,96,4,113,107,0)
    q.line([(5,119),(40,119),(71,119),(109,119),(157,119),(208,119)],'#4e614a',2);return q.export()

def ridge(kind):
    """Ten different authored mountain profiles, five for each depth."""
    q=Pixel(3456,2592);W,H=q.im.size;index=kind%5;far=kind<5
    profiles=[[(0,300),(81,283),(129,214),(174,229),(235,113),(270,97),(311,147),(355,129),(402,211),(493,268),(570,227),(621,179),(661,197),(725,115),(752,126),(803,209),(841,230),(917,252),(1028,273),(1151,300)],
      [(0,300),(90,271),(168,284),(236,254),(299,190),(342,171),(381,117),(418,74),(448,103),(483,189),(512,204),(548,182),(602,236),(694,268),(797,245),(845,210),(891,239),(985,259),(1080,276),(1151,300)],
      [(0,300),(99,279),(167,244),(211,173),(243,151),(268,179),(310,145),(347,218),(399,247),(487,275),(575,258),(622,225),(661,171),(687,166),(713,198),(744,185),(792,240),(856,255),(969,272),(1081,284),(1151,300)],
      [(0,300),(101,272),(196,243),(256,179),(284,166),(319,192),(363,165),(412,218),(480,248),(569,268),(650,250),(706,191),(747,160),(780,96),(806,81),(841,128),(865,183),(920,206),(1003,268),(1090,277),(1151,300)],
      [(0,300),(84,279),(146,248),(210,268),(288,229),(350,151),(390,131),(423,168),(471,134),(519,203),(558,222),(618,209),(697,256),(754,230),(809,191),(852,204),(917,257),(1010,275),(1103,286),(1151,300)]]
    ps=profiles[index]
    if not far:ps=[(x,300-round((300-y)*[.82,.92,.74,.87,.81][index])) for x,y in ps]
    cols=('#a9bcb9','#bbc9c1','#98b0ac','#a0b5af') if far else ('#829e96','#9eb3a4','#728d86','#8fa79a')
    q.poly(ps+[(W-1,H-1),(0,H-1)],cols[0])
    for j in range(2,len(ps)-2):
        x,y=ps[j];left=ps[j-1];right=ps[j+1]
        if y>=left[1] or y>right[1]:continue
        extent=78+(j%3)*21
        q.poly([(x,y),(x+12,y+27),(x+28,y+35),(x+39,y+extent//2),(x+71,y+extent),(x+31,y+extent-17),(x+17,y+extent-31),(x+7,y+51)],cols[1])
        q.poly([(x,y),(x-17,y+29),(x-23,y+67),(x-42,y+extent),(x-26,y+extent-9),(x-10,y+69),(x+1,y+48)],cols[2])
        q.line([(x+19,y+37),(x+24,y+55),(x+43,y+76)],cols[3],2)
    # Broken foothill folds vary per module; identical end profiles permit joins.
    ys=[463,441,459,434,451,467,442,461,450,440,462]
    line=[(0,480)]+[(100*j,ys[(j+index)%len(ys)]) for j in range(1,12)]+[(1151,480)]
    q.poly(line+[(W-1,H-1),(0,H-1)],cols[2])
    return q.export()


def cloud(kind):
    w=2016 if kind%2==0 else 1728;q=Pixel(w,432);W=q.im.width
    # Broad continuous mist shelves with broken upper curls, not isolated white puffs.
    shape=[(0,103),(W//10,91),(W//5,94),(W*3//10,76),(W*4//10,70),(W//2,79),(W*6//10,57+kind*3),(W*7//10,63),(W*8//10,83),(W*9//10,87),(W-1,102)]
    q.poly(shape+[(W-1,103),(W-W//12,121),(W*3//4,134),(W//2,136),(W//4,132),(W//12,121),(0,103)],'#adbfba')
    silhouette=q.im.getchannel('A').copy()
    q.poly([(x,y+8) for x,y in shape]+[(W-1,127),(W*3//4,131),(W//2,125),(W//4,132),(0,127)],'#c0cdc5')
    for j,(x,y) in enumerate(shape[1:-1]):
        if j%3==kind%3:continue
        q.poly([(x-29,y+13),(x-10,y+6),(x+14,y+8),(x+32,y+16),(x+53,y+18),(x+44,y+22),(x-4,y+19)],'#d3dbcf')
        q.line([(x-18,y+14),(x+3,y+11),(x+17,y+13)],'#dde1d4')
    q.poly([(0,131),(W//4,135),(W//2,130),(W*3//4,137),(W-1,133),(W-1,143),(0,143)],'#b6c6be')
    q.im.putalpha(ImageChops.multiply(q.im.getchannel('A'),silhouette))
    return q.export()


def pine(kind):
    q=Pixel(864 if kind==2 else 648,1008 if kind==2 else 720);W,H=q.im.size;cx=W//2
    paths=[[(cx,H-1),(cx-9,H-30),(cx+5,H-67),(cx-3,H-108),(cx+15,69),(cx+9,27)],
           [(cx,H-1),(cx+4,H-31),(cx-14,H-67),(cx-31,H-106),(cx-40,87),(cx-25,33)],
           [(cx,H-1),(cx-16,H-36),(cx-3,H-85),(cx+23,H-129),(cx+32,H-182),(cx+9,99),(cx+24,41)]]
    path=paths[kind];q.line(path,'#343f34',11 if kind==2 else 9)
    q.line([(x-1,y) for x,y in path],'#655f49',6);q.line([(x-3,y) for x,y in path],'#9c8c68',2)
    for i,(x,y) in enumerate(path[1:-1]):
        q.line([(x+2,y-2),(x+5,y-12),(x+2,y-21)],'#444b39',2)
    shelves=[[(cx+3,29,66),(cx-32,63,95),(cx+42,99,83),(cx-36,131,108),(cx+35,165,80)],
             [(cx-22,34,84),(cx-62,78,103),(cx+7,115,111),(cx-38,153,99)],
             [(cx+23,38,80),(cx-29,81,113),(cx+59,123,111),(cx-37,167,137),(cx+56,211,108),(cx-22,259,149)]][kind]
    for i,(x,y,w) in enumerate(shelves):
        attach=min(path,key=lambda p:abs(p[1]-(y+39)));q.line([attach,(x-6,y+26),(x+w//3,y+19)],'#384636',5)
        q.line([(attach[0]-1,attach[1]),(x-6,y+23),(x+w//3,y+17)],'#8b8060',1)
        ps=[(x-w//2-3,y+20),(x-w//2+4,y+11),(x-w//3,y+13),(x-w//4,y+3),(x-12,y+7),(x+1,y-3),(x+17,y+1),(x+26,y-1),(x+w//2-7,y+8),(x+w//2+9,y+18),(x+w//2-1,y+24),(x+27,y+22),(x+13,y+29),(x-2,y+24),(x-21,y+28),(x-w//3,y+22)]
        q.poly(ps,'#2d4838');q.poly(ps[:10]+[(x+w//3,y+18),(x+9,y+17),(x-13,y+21),(x-w//3,y+18)],'#4d7050')
        for j,(xx,yy) in enumerate([(x-w//3,y+11),(x-w//5,y+7),(x+4,y+5),(x+25,y+6),(x+w//3,y+13)]):
            q.poly([(xx-5,yy+3),(xx,yy-2),(xx+6,yy),(xx+12,yy+5),(xx+4,yy+6)],'#708958')
            q.line([(xx-2,yy+1),(xx+2,yy-1),(xx+6,yy+2)],'#91a170')
        for xx,yy in [(x-18,y+23),(x+9,y+23),(x+31,y+19)]:q.line([(xx,yy),(xx+8,yy-2)],'#38563d')
    # Compact roots grip the support. Exactly the original foot span is retained.
    q.poly([(cx-15,H-1),(cx-7,H-13),(cx+8,H-9),(cx+19,H-1)],'#56674d')
    q.line([(cx-12,H-2),(cx,H-7),(cx+14,H-2)],'#9b9d73')
    return q.export()

def grass(kind):
    q=Pixel(216,72)
    for x,h,dx in [[(5,9,-2),(15,17,4),(25,12,-4),(34,20,6),(47,15,4),(59,10,-4)],[(8,17,-5),(19,10,3),(30,21,-2),(39,13,6),(53,16,3),(64,9,2)]][kind]:
        q.poly([(x-3,23),(x,23-h),(x+1,20),(x+dx,15),(x+4,23)],'#3f5546');q.line([(x,22),(x+1,23-h+4)],'#8b9b70')
    return q.export()

def shrub():
    q=Pixel(360,144)
    q.poly([(3,47),(8,32),(17,25),(19,16),(30,12),(35,7),(47,9),(58,1),(68,8),(77,11),(82,20),(95,18),(108,30),(116,47)],'#3e5948')
    for ps in [[(12,33),(22,22),(34,19),(38,12),(48,15),(51,27),(39,33),(26,31)],[(43,32),(51,17),(58,8),(68,15),(72,28),(62,34)],[(75,37),(82,26),(94,24),(105,35),(96,40),(87,37)]]:
        q.poly(ps,'#68845d');q.line(ps[:3],'#93a076')
    q.line([(19,42),(39,38),(53,41),(70,37),(92,43)],'#516e4f',2)
    return q.export()

def scree():
    q=Pixel(216,72)
    for x,y,w in [(2,16,13),(21,12,19),(48,17,17)]:
        q.poly([(x,y+7),(x+3,y),(x+w-4,y-2),(x+w,y+6)],PAL['deep']);q.line([(x+4,y),(x+w-5,y-1)],PAL['light'])
    return q.export()

def clue(kind):
    q=Pixel(288,216 if kind==0 else 360)
    if kind==0:
        for x,y in [(10,17),(29,12),(54,28),(70,18)]:
            q.line([(x,y),(x+7,y+17),(x+5,y+22)],PAL['ink'],2);q.line([(x+3,y+1),(x+9,y+16)],PAL['light'])
    else:
        q.poly([(24,14),(55,7),(75,24),(69,78),(46,112),(18,89),(14,44)],PAL['deep']);q.line([(28,25),(55,18),(65,31),(59,71),(43,94),(29,79),(25,43),(46,32),(53,45),(43,63)],'#91a08b',2)
        q.line([(51,10),(45,35),(51,59),(39,84),(45,105)],'#3f4b47',3)
    return q.export()

def canopy_camp():
    q=Pixel(432,288)
    q.line([(14,95),(14,33),(119,18),(127,95)],'#554a38',3)
    q.poly([(8,35),(43,3),(93,8),(135,23),(120,49),(82,43),(48,48)],'#595e49')
    q.poly([(13,34),(44,9),(92,14),(129,26),(117,34),(78,29),(47,34)],'#8a8a69')
    q.line([(44,9),(47,34),(47,44)],'#b0a480');q.line([(92,14),(83,29),(82,41)],'#6f7055')
    q.line([(10,36),(0,90)],'#a69777');q.line([(132,25),(143,90)],'#a69777');return q.export()

def falls(part,phase,segment=0):
    sizes={'top':(288,144),'body':(288,288),'foot':(576,216),'impact':(432,144)};w,h=sizes[part];q=Pixel(w,h);W=w//3;H=h//3
    dark,blue,body,lit,foam='#4f7a7c','#689c9f','#91bebc','#bdd8cd','#e0e7d8'
    if part=='body':
        left=[(7,0),(5,15),(8+segment,33),(3+segment,54),(8,73),(6,95)];right=[(89,0),(91,18),(87-segment,37),(93-segment,58),(88,79),(89,95)]
        q.poly(left+list(reversed(right)),dark)
        q.poly([(x+3,y) for x,y in left]+[(x-3,y) for x,y in reversed(right)],blue)
        q.poly([(19,0),(23,24),(18,49),(25,74),(21,95),(78,95),(73,71),(80,42),(74,21),(78,0)],body)
        for i,x in enumerate([13,28,42,58,73,84]):
            y=(i*19+phase*13+segment*7)%96;end=min(95,y+17+i%3*4)
            q.poly([(x,y),(x+3,y+2),(x+2,end),(x-1,min(95,end+5))],lit if i%2 else blue)
            if y>15:q.line([(x+1,y-10),(x+1,y-4)],foam)
        for x,y in [(9,20),(83,57),(15,78)]:q.line([(x,y),(x+1,y+9)],'#a9cdbf')
    elif part=='top':
        # A shallow source pool held by dark rock shoulders; water tips over a lip.
        q.poly([(0,14),(10,7),(34,11),(60,6),(85,10),(95,18),(91,32),(83,34),(86,47),(10,47),(12,33),(3,29)],'#4b6964')
        q.poly([(8,16),(23,12),(49,15),(70,11),(89,18),(86,30),(9,30)],blue)
        q.poly([(13,18),(34,16),(56,18),(78,15),(87,21),(78,25),(43,23),(16,26)],lit)
        q.poly([(6,28),(17,26),(36,28),(58,26),(78,28),(89,26),(89,47),(7,47)],body)
        q.line([(8,29),(25,28),(43,30),(59,28),(78,30),(87,29)],foam,2)
        for x in [13,29,55,75]:q.line([(x+phase,34),(x+phase,47)],lit,2)
        for x,y in [(2,18),(90,22)]:q.line([(x,y),(x+3,y+3)],'#93a58c',2)
    elif part=='impact':
        for k,(x,y,ww) in enumerate([(17,31,27),(51,27,44),(96,33,29)]):
            yy=y+(phase+k)%3*2
            q.poly([(x,yy),(x+9,yy-4),(x+ww,yy-2),(x+ww+8,yy+2),(x+ww-5,yy+5),(x+13,yy+3)],lit)
            q.line([(x+6,yy),(x+ww-2,yy-1)],foam)
        for x,y in [(27,18),(103,16),(68,10)]:q.rect((x+phase,y,x+phase+1,y+2),lit)
    else:
        # The incoming sheet reaches the basin: no transparent padding gap.
        q.poly([(55,0),(137,0),(138,14),(131,30),(119,42),(93,47),(70,38),(56,19)],blue)
        q.poly([(68,0),(124,0),(123,21),(110,35),(89,39),(73,27)],body)
        for xx in [77,102,119]:q.line([(xx,phase),(xx-2,17),(xx+3,29)],lit,2)
        # Irregular receiving basin and a narrow right-hand spill, visual only.
        q.poly([(4,52),(23,39),(48,37),(68,24),(100,22),(127,32),(148,36),(170,48),(190,52),(191,67),(178,71),(146,67),(120,71),(79,69),(49,71),(17,66),(0,60)],'#4b6968')
        q.poly([(8,52),(31,44),(56,44),(76,30),(99,29),(119,37),(142,42),(163,50),(187,55),(181,64),(151,60),(123,65),(97,62),(63,65),(35,61)],blue)
        for j,(x,y,ww) in enumerate([(25,52,48),(69,42,56),(112,53,51)]):
            yy=y+(phase+j)%4-2;q.poly([(x,yy),(x+13,yy-5),(x+ww,yy-1),(x+ww-10,yy+4),(x+24,yy+2),(x+6,yy+6)],lit)
            q.line([(x+9,yy),(x+ww-9,yy-1)],foam)
        q.line([(153,60),(173,61),(189,58)],'#b1d1c5',2)
    return q.export()


def wet_cliff():
    q=Pixel(576,288)
    for x,ww in [(8,19),(146,33)]:
        q.poly([(x,0),(x+ww,0),(x+ww-4,20),(x+ww+2,45),(x+ww-7,69),(x+ww-2,95),(x+3,95),(x,71),(x+4,43)],'#5e7c71')
        q.line([(x+3,7),(x+6,29),(x+3,47),(x+7,66)],'#789181',2)
        q.poly([(x+4,74),(x+12,67),(x+ww-3,71),(x+ww-7,80),(x+9,86)],'#506d56')
    return q.export()

def main_assets():
    out={}
    for n in ['top_left','top_middle','top_right','left','right','bottom_middle']:
        out['rock_'+n]=rock_tile(n)
    out.update({f'rock_body_{i}':rock_tile('body',i) for i in range(3)})
    out.update({f'rock_top_v{i}':rock_tile('top_middle',i) for i in [1,2]})
    out.update({f'cliff_mass_{i}':mass_fracture_accents(i) for i in range(3)})
    out['large_boulder']=refined_boulder();out['mountain_scree']=scree();out['wet_cliff']=wet_cliff()
    out.update({f'ridge_{i}':ridge(i) for i in range(10)})
    out.update({f'cloud_bank_{i}':cloud(i) for i in range(5)})
    out.update({f'cliff_pine_{i}':pine(i) for i in range(3)})
    out.update({f'mountain_grass_{i}':grass(i) for i in range(2)})
    out['low_juniper']=shrub();out['chisel_marks']=clue(0);out['seal_scar']=clue(1);out['camp_awning']=canopy_camp()
    for p in ['top','body','foot','impact']:
        for i in range(4):out[f'falls_{p}_{i}']=falls(p,i)
    for segment in [1,2]:
        for i in range(4):out[f'falls_body_s{segment}_{i}']=falls('body',i,segment)
    return out

# Additional connectors for the approved opaque-overlap grammar. These are
# drawing-only lower lips; their support comes exclusively from layout surfaces.
def lower_cap(variant):
    q=Pixel(72,72)
    q.rect((0,0,23,1),PAL['ink']);q.rect((0,2,23,3),PAL['light'])
    q.poly([(0,4),(6,4),(10,6),(17,4),(23,4),(23,13),(18,13),(15,16),(8,14),(4,17),(0,14)],'#566d60')
    q.poly([(0,5),(5,5),(9,7),(15,5),(23,5),(23,9),(16,10),(10,9),(4,12),(0,10)],'#7e8f7c')
    for x,y in [[(3,2),(15,1)],[(6,1),(18,2)],[(2,1),(12,2)]][variant]:
        q.line([(x,y),(x+3,y-1),(x+5,y)],PAL['mosslit'])
        q.line([(x+2,10),(x+3,14),(x+1,20)],'#657e69')
    return q.export()

def fall_headwall():
    q=Pixel(1296,2592)
    ps=[(0,180),(35,169),(70,147),(99,153),(110,104),(144,96),(180,90),(196,110),(240,100),(278,132),(300,157),(348,152),(383,177),(431,185),(431,863),(0,863)]
    q.poly(ps,'#80938e')
    q.poly([(111,108),(145,101),(179,97),(193,116),(235,107),(248,135),(220,151),(197,136),(178,145),(160,119),(142,126)],'#9baaa0')
    q.poly([(35,184),(72,158),(94,166),(110,146),(111,276),(91,303),(103,357),(87,414),(53,459),(42,397)],'#738a83')
    q.poly([(241,133),(279,143),(299,170),(333,167),(349,190),(338,421),(309,493),(285,466),(280,321),(258,290)],'#718781')
    for y in [207,284,361,493,634,748]:
        q.line([(34,y+12),(89,y),(128,y+9),(183,y-7),(226,y+2),(291,y-8),(346,y+11),(401,y)],'#6c827b',2)
        q.line([(89,y-3),(129,y+6),(183,y-10)],'#98a79b')
    for x,y in [(104,171),(214,198),(328,256),(155,488)]:q.line([(x,y),(x-5,y+51),(x+3,y+80),(x-6,y+112)],'#607a73',2)
    return q.export()

def assets():
    out=main_assets();out.update(mass_geology_fields());out.update({f'rock_lower_cap_{i}':lower_cap(i) for i in range(3)});out['fall_headwall']=fall_headwall();out['ochre_seams']=ochre_seams();out['forest_rock_transition']=forest_rock_transition();out['cloud_sea']=cloud_sea();return out


def ochre_seams():
    q=Pixel(864,576)
    for x,y,w in [(4,21,96),(76,75,139),(128,127,143)]:
        q.poly([(x,y+11),(x+25,y),(x+w,y+8),(x+w-19,y+29),(x+51,y+23),(x+28,y+34)],'#887b68')
        q.line([(x+14,y+11),(x+41,y+6),(x+w-11,y+12)],'#af9c7e',2)
        q.line([(x+23,y+29),(x+49,y+20),(x+72,y+23)],'#625e52',2)
        q.line([(x+67,y+13),(x+63,y+23),(x+70,y+32),(x+61,y+40)],'#a18665')
    return q.export()


def forest_rock_transition():
    q=Pixel(1728,720)
    # Warm earth interlocks with bedrock in large tapering seams, not an abrupt tint.
    for ps in [[(0,0),(121,3),(173,19),(236,16),(299,36),(362,39),(410,65),(385,91),(314,77),(257,91),(189,69),(112,83),(47,65),(0,71)],[(0,82),(76,91),(125,116),(212,102),(273,127),(322,154),(299,177),(219,163),(165,183),(81,166),(0,172)],[(0,183),(66,170),(125,193),(171,188),(239,216),(210,239),(0,239)]]:
        q.poly(ps,'#8c7960');q.line(ps[1:6],'#ab9675',2)
    for x,y in [(37,49),(136,96),(244,51),(86,174),(196,139),(320,79)]:
        q.poly([(x,y),(x+17,y-9),(x+39,y-7),(x+54,y+7),(x+37,y+17),(x+10,y+12)],'#647b6b')
        q.line([(x+4,y),(x+18,y-6),(x+36,y-4)],'#a0a78f',2)
        q.line([(x+35,y-3),(x+31,y+4),(x+36,y+9)],'#53685c')
    for x,y in [(47,15),(171,38),(283,61)]:
        q.line([(x,y),(x+5,y+14),(x-2,y+29),(x+9,y+40)],'#5e644a',2)
        q.line([(x+1,y),(x+7,y+14),(x,y+29)],'#a59c73')
    return q.export()


def cloud_sea():
    q=Pixel(5184,1008);W,H=q.im.size
    shelves=[([(0,177),(119,165),(209,170),(298,143),(379,147),(472,112),(555,101),(654,112),(751,87),(846,96),(928,69),(1023,84),(1118,65),(1210,87),(1309,80),(1403,112),(1511,125),(1615,151),(1727,159)],'#b1c5bd'),
             ([(0,223),(119,214),(239,220),(348,201),(452,203),(558,181),(658,186),(778,159),(885,167),(990,145),(1098,159),(1191,144),(1307,171),(1409,164),(1513,191),(1622,188),(1727,215)],'#c4d1c5'),
             ([(0,291),(151,274),(299,283),(442,259),(586,270),(727,243),(880,252),(1018,227),(1177,241),(1338,232),(1479,261),(1601,254),(1727,277)],'#a6bdb2')]
    for path,col in shelves:
        bottom=[(1727,314),(1612,308),(1499,327),(1381,321),(1260,330),(1147,314),(1001,322),(882,310),(751,329),(603,317),(482,326),(359,315),(242,324),(117,313),(0,326)]
        q.poly(path+bottom,col)
        for j,(x,y) in enumerate(path[1:-1]):
            if j%3==2:continue
            q.poly([(x-26,y+12),(x-7,y+5),(x+18,y+8),(x+31,y+14),(x+68,y+17),(x+83,y+22),(x+67,y+27),(x+22,y+23),(x-15,y+24)],'#d1dacb' if col!='#a6bdb2' else '#bdcdbf')
            q.line([(x-10,y+12),(x+13,y+10),(x+33,y+15)],'#dde1d1' if col!='#a6bdb2' else '#c9d4c4')
    mask=Image.new('L',q.im.size);ImageDraw.Draw(mask).polygon([(0,244),(50,209),(130,178),(200,153),(W-1,0),(W-1,H-1),(200,H-1),(110,308),(49,282)],fill=255)
    q.im.putalpha(ImageChops.multiply(q.im.getchannel('A'),mask))
    return q.export()


# Approved mountain material: inherited angular mass plus authored face relief.
def mass_geology_fields():
    """Connected wall faces, cut into five modules from shared coordinates.

    Faces cross the tile grid and overlap without closed stone outlines. Bedding
    is local and discontinuous; vertical/oblique joints carry the main structure.
    No image input, stochastic texture, repeated stone rows or global stripe loop.
    """
    recipes=[(-130,-104,370,1090,24,0),(95,89,260,718,-27,1),(310,-52,410,1052,36,2),
      (523,155,305,783,-38,1),(791,-141,385,1150,26,0),(1009,96,296,861,-19,2),
      (1261,-73,421,1066,39,1),(1498,173,329,747,-31,0),(1743,-126,378,1121,22,2),
      (2004,107,307,884,-35,1),(2236,-61,416,1107,30,0),(2481,184,333,819,-21,2),
      (2739,-119,403,1139,38,1),(2987,92,314,934,-32,0),(3224,-48,421,1059,18,2),
      (3485,146,349,862,-25,1),(3732,-97,406,1127,33,0),(3994,65,306,891,-41,2),
      (4225,-137,428,1163,23,1),(4482,167,341,818,-31,0),(4723,-76,414,1081,36,2),
      (4979,107,320,935,-26,1),(5208,-123,443,1170,20,0),(5471,139,335,897,-34,2),(5689,-53,351,1091,32,1)]
    result={}
    for panel in range(5):
        q=Pixel(3456,3024);q.rect((0,0,1151,1007),'#728278');ox=panel*1152
        def poly(ps,col):q.poly([(round(x-ox),round(y)) for x,y in ps],col)
        def line(ps,col,width=1):q.line([(round(x-ox),round(y)) for x,y in ps],col,width)
        def face(x,y,w,h,lean,kind):
            def pts(ps):return [(x+a*w/100+lean*b/100,y+b*h/100) for a,b in ps]
            def p(ps,c):poly(pts(ps),c)
            def l(ps,c,ww=1):line(pts(ps),c,ww)
            outlines=[[(0,13),(14,3),(38,6),(58,0),(82,5),(100,16),(94,36),(100,57),(91,78),(96,94),(62,100),(34,95),(7,100),(-4,86),(3,62),(-3,39)],
                      [(0,23),(19,8),(39,12),(65,0),(91,10),(100,28),(88,47),(97,68),(83,91),(57,100),(30,91),(5,96),(-4,72),(7,52)],
                      [(0,11),(26,0),(47,7),(71,4),(97,18),(90,43),(100,63),(86,91),(66,96),(39,90),(13,100),(0,84),(6,59),(-3,37)]]
            p(outlines[kind],['#829083','#7c8b80','#879386'][kind])
            # Broad stepped volume with a weathered lit shoulder and dark recess.
            p([(5,19),(18,10),(38,12),(57,6),(76,11),(85,19),(68,27),(57,24),(42,34),(29,29),(18,40),(7,38)],'#a0a995')
            p([(8,38),(19,31),(31,35),(37,29),(45,36),(39,48),(43,59),(35,76),(20,80),(9,71),(13,56)],'#919f8b')
            p([(76,17),(91,13),(96,28),(86,48),(93,69),(79,87),(61,96),(52,88),(62,74),(58,58),(67,43),(63,31)],'#61766b')
            p([(83,29),(89,24),(86,44),(89,61),(79,80),(67,85),(71,70),(68,55),(77,43)],'#566d63')
            p([(17,80),(34,74),(50,81),(57,75),(70,86),(59,95),(38,89),(21,96),(8,92)],'#6a7e70')
            # Smaller facets are clipped by design to the face, never outlined pebbles.
            for k,(a,b,ll) in enumerate([(19,23,17),(39,48,22),(17,66,19),(50,71,13)]):
                if (kind+k)%3==0:continue
                p([(a,b),(a+ll//2,b-2),(a+ll,b+1),(a+ll-5,b+3),(a+5,b+2),(a+2,b+5)],'#a4ad99' if k<2 else '#8e9d89')
                l([(a+2,b),(a+ll//2,b-2),(a+ll-3,b+1)],'#b1b7a1' if k==0 else '#96a48e')
            # Weathered relief on each large face: stepped nested tonal chips
            # and diagonal clefts, not smooth polygon fills or scattered noise.
            for k,(a,b,ll,dd) in enumerate([(13,35,21,5),(35,19,27,4),(23,57,19,6),(45,66,23,4),(14,85,26,5),(50,38,16,7)]):
                if (k+kind)%4==1:continue
                p([(a,b+2),(a+ll//3,b),(a+ll*2//3,b+1),(a+ll,b-1),(a+ll-4,b+dd),(a+ll//2,b+dd-1),(a+5,b+dd+2)],'#899985')
                p([(a+2,b+1),(a+ll//3,b-1),(a+ll*2//3,b),(a+ll-2,b-2),(a+ll-7,b+1),(a+ll//2,b+2)],'#a6af99')
                l([(a+4,b+dd+2),(a+ll//2,b+dd),(a+ll-5,b+dd+1)],'#6c8171')
            l([(18,43),(28,39),(36,41),(43,37)],'#637b6a')
            l([(19,42),(28,38),(36,40),(43,36)],'#9eaa92')
            l([(24,72),(32,69),(39,72)],'#536f60')
            # Native-sized chips follow fracture shoulders. Their sizes stay
            # 3–54px rather than stretching with the giant face: clustered face
            # weathering, not random speckle or another large flat polygon.
            for k,(aa,bb) in enumerate([(16,21),(23,24),(37,29),(44,32),(21,47),(28,49),(42,56),(48,60),(17,68),(24,71),(35,84),(42,87)]):
                if (kind+k)%5==2:continue
                xx,yy=pts([(aa,bb)])[0];ll=[11,16,9,18,13][(k+kind)%5]
                poly([(xx,yy),(xx+4,yy-3),(xx+ll,yy-2),(xx+ll+4,yy),(xx+ll-1,yy+3),(xx+6,yy+2),(xx+2,yy+5)],'#8e9e89')
                line([(xx+2,yy-1),(xx+5,yy-4),(xx+ll-2,yy-3)],'#acb39c')
                line([(xx+4,yy+5),(xx+ll,yy+3)],'#687e6d')
                if k%3==0:line([(xx+ll-1,yy+1),(xx+ll-5,yy+8),(xx+ll-2,yy+12)],'#5d7467')
            # Fissure forks change direction at broad planes; no frame-like rim.
            paths=[[(56,10),(51,28),(58,43),(49,62),(55,78),(45,95)],
                   [(64,8),(57,23),(62,37),(49,53),(52,70),(38,91)],
                   [(36,14),(42,30),(35,49),(43,63),(37,81),(46,94)]]
            path=paths[kind];l([(a+1,b) for a,b in path],'#a0aa97',2);l(path,'#4e665d',2)
            a,b=path[2];l([(a,b),(a-12,b+4),(a-23,b+2)],'#5c7266')
            a,b=path[3];l([(a,b),(a+9,b-1),(a+16,b+3)],'#5b7064')
            # A short ledge/contact pocket on only selected faces.
            if kind!=1:
                p([(12,54),(29,51),(43,54),(40,57),(24,56),(15,59)],'#526b5c')
                l([(13,53),(29,50),(41,53)],'#a5ad94')
                p([(16,55),(24,55),(28,58),(20,60)],'#566d4e')
        for rec in recipes:
            x,y,w,h,lean,kind=rec
            if x+w+abs(lean)>ox and x-abs(lean)<ox+1152:face(*rec)
        # Nested buttress faces have unequal sizes and diagonally staggered
        # contacts. They break the tall planes without becoming a row of stones.
        shoulders=[(-71,317,278,369,31,2),(173,511,367,341,-47,0),(481,243,259,413,53,1),
          (731,651,421,337,-37,2),(1061,361,281,398,49,0),(1337,577,391,351,-63,1),
          (1653,289,303,437,57,2),(1927,693,443,328,-39,0),(2291,381,289,399,61,1),
          (2561,601,379,349,-47,2),(2881,271,311,421,53,0),(3161,563,427,367,-51,1),
          (3503,329,279,403,63,2),(3779,677,413,318,-47,0),(4123,397,297,389,51,1),
          (4391,617,389,337,-59,2),(4721,283,307,447,43,0),(5003,549,439,359,-55,1),(5371,337,329,409,61,2)]
        for rec in shoulders:
            x,y,w,h,lean,kind=rec
            if x+w+abs(lean)>ox and x-abs(lean)<ox+1152:face(*rec)
        # Unequal foot-wall buttresses interrupt long vertical repeats, not rows.
        buttresses=[(191,688,547,403,-41,1),(1103,773,625,338,19,2),(2221,621,523,479,-33,0),(3303,747,611,411,29,1),(4349,669,579,443,-31,2),(5291,791,536,354,17,0)]
        for rec in buttresses:
            x,y,w,h,lean,kind=rec
            if x+w+abs(lean)>ox and x-abs(lean)<ox+1152:face(*rec)
        # A few discontinuous bedding seams. No horizon spans a whole module.
        for x,y,ll,dy in [(91,439,179,-15),(721,711,132,9),(1419,283,218,-21),(1943,835,143,17),(2549,529,181,-12),(3181,347,159,18),(3899,706,203,-17),(4603,361,137,13),(5191,611,189,-19),(5557,881,123,8)]:
            if x+ll<ox or x>ox+1152:continue
            path=[(x,y),(x+ll//3,y-5),(x+ll*2//3,y+dy),(x+ll,y+dy-4)]
            line([(a,b-2) for a,b in path],'#9ba58e');line(path,'#5b7163',2)
            poly([(x+13,y+4),(x+ll//3,y),(x+ll//2,y+dy+7),(x+ll//3,y+9)],'#6e8068')
        result[f'geology_field_{panel}']=q.export()
    return refine_fields(result,recipes+shoulders+buttresses)


def mass_fracture_accents(kind):
    """Open fracture accents: no closed boulder outline around a terrain module."""
    w,h=[(1296,1296),(1008,1728),(1728,1008)][kind];q=Pixel(w,h);W=w//3;H=h//3
    paths=[[(19,22),(35,55),(31,94),(52,131),(44,179),(63,221),(58,275),(73,319)],
           [(23,9),(41,53),(34,97),(59,137),(52,176),(69,211),(62,260)],
           [(9,17),(38,42),(29,78),(53,106),(46,154),(70,189),(63,235)]]
    for j in range(2 if kind==1 else 3):
        dx=j*(W//3)+9;dy=(j*37+kind*23)%90
        path=[(min(W-4,x+dx),min(H-4,y+dy)) for x,y in paths[kind]]
        q.line([(x+2,y) for x,y in path],'#96a294',2);q.line(path,'#53665f',2)
        for k,(x,y) in enumerate(path[2::3]):
            q.line([(x,y),(x-17,y+9),(x-38,y+5)],'#63756b')
            q.poly([(x,y),(x+10,y+8),(x+5,y+22),(x+1,y+13)],'#697b71')
    # Broken oblique contact traces, subordinate to actual floor caps.
    for x,y,ww in [(13,69+kind*8,W//4),(W//2,163,W//4-9),(W//4,H-61,W//3)]:
        q.line([(x,y),(x+ww//3,y-11),(x+ww*2//3,y-5),(x+ww,y-23)],'#657d6c')
        q.line([(x+3,y-2),(x+ww//3,y-13),(x+ww*2//3,y-7)],'#91a08b')
    return q.export()



def weather_marks(size,anchors,origin=(0,0)):
    """Authored clustered relief, indexed shade steps; no noise or global stripes.

    Anchor groups follow existing faces. The six asymmetric patch profiles are
    open chipped facets, not closed stones. Sparse pits belong to those groups.
    All coordinates are logical 3px pixels, shared across exported field joins.
    """
    marks=Image.new('L',size);d=ImageDraw.Draw(marks);ox,oy=origin
    profiles=[[(0,5),(9,3),(13,0),(29,2),(35,0),(47,6),(39,10),(32,9),(25,14),(12,12),(7,15)],
      [(0,0),(14,3),(21,1),(33,7),(41,5),(50,11),(42,18),(30,15),(22,19),(10,12),(3,14)],
      [(0,10),(6,4),(18,6),(25,0),(39,3),(35,9),(44,12),(29,19),(18,17),(10,22),(3,18)],
      [(0,1),(13,0),(23,6),(32,4),(45,11),(38,15),(26,12),(20,17),(7,13),(4,7)],
      [(0,8),(12,4),(20,0),(31,2),(38,9),(48,12),(40,20),(29,16),(19,21),(9,17)],
      [(0,4),(8,0),(19,5),(27,3),(35,10),(31,18),(21,16),(14,22),(5,15)]]
    for index,(xx,yy,scale,kind) in enumerate(anchors):
        x=round(xx-ox);y=round(yy-oy)
        if x+100<0 or x>size[0] or y+100<0 or y>size[1]:continue
        def ps(v):return [(x+round(a*scale),y+round(b*scale)) for a,b in v]
        shape=profiles[kind%6]
        # Uneven shoulder, recessed undercut and broken lit chips, 5 shade steps.
        d.polygon(ps(shape),fill=2)
        d.polygon(ps([(3,8),(13,5),(21,8),(30,7),(40,12),(31,16),(20,14),(13,17),(6,13)]),fill=1)
        d.polygon(ps([(2,5),(10,3),(14,1),(23,4),(20,7),(12,6),(8,9)]),fill=4)
        d.polygon(ps([(25,6),(33,4),(40,8),(35,11),(28,10)]),fill=3)
        d.line(ps([(7,14),(15,16),(24,14),(31,17)]),fill=5,width=1)
        # Secondary facets descend diagonally from a parent scar, unequal gaps.
        if kind%3!=1:
            d.polygon(ps([(24,26),(29,22),(37,25),(41,23),(49,29),(40,32),(34,30),(29,34)]),fill=2)
            d.line(ps([(27,25),(30,23),(36,26),(40,24)]),fill=3,width=1)
            d.polygon(ps([(10,31),(14,28),(20,32),(18,37),(12,36)]),fill=1)
            d.line(ps([(11,30),(14,29),(18,32)]),fill=3,width=1)
        # Selective wedge fissure: variable width, inner wall and light on one lip.
        if kind%2==0:
            d.polygon(ps([(39,8),(42,13),(39,20),(42,29),(39,39),(36,47),(38,35),(36,28),(38,18)]),fill=5)
            d.line(ps([(42,13),(40,20),(43,29),(40,39)]),fill=1,width=2)
            d.line(ps([(43,13),(42,20),(45,29),(42,38)]),fill=3,width=1)
        # Small mineral chips only beside the larger weathered face.
        for a,b in [(2,24),(6,21),(48,4)][:2 if kind%2 else 3]:
            d.polygon(ps([(a,b),(a+3,b-1),(a+5,b+1),(a+2,b+3)]),fill=3)
    return marks


def broad_relief(marks,recipes,origin):
    """A few eroded ledge faces per mass, with broken planar steps and inset shade."""
    d=ImageDraw.Draw(marks);ox,oy=origin
    for index,(x,y,w,h,lean,kind) in enumerate(recipes):
        for j,(a,b,scale) in enumerate([(17,27,1.1),(39,58,.8),(62,74,.65)]):
            if (index+j)%4==1:continue
            xx=x+a*w/100+lean*b/100-ox;yy=y+b*h/100-oy
            if xx+160<0 or xx>marks.width or yy+120<0 or yy>marks.height:continue
            def p(points,c):d.polygon([(round(xx+u*scale),round(yy+v*scale)) for u,v in points],fill=c)
            p([(0,17),(18,10),(25,2),(42,5),(51,0),(68,7),(74,4),(91,14),(81,29),(68,33),(57,49),(42,47),(31,58),(18,49),(9,53),(12,34)],2)
            p([(9,24),(24,20),(35,11),(47,15),(57,9),(76,17),(66,26),(55,28),(44,41),(31,38),(20,47),(12,41)],3)
            p([(15,22),(25,17),(35,10),(43,13),(37,18),(28,21),(23,29),(15,31)],4)
            p([(22,46),(33,39),(44,43),(56,32),(68,31),(79,23),(75,37),(63,42),(55,56),(43,52),(32,64),(22,59)],1)
            p([(34,60),(43,51),(54,54),(62,44),(65,43),(59,57),(48,60),(42,70),(35,68)],5)
            # Sheltered moss at a few shaded contact pockets only.
            if (index+j)%6==0:
                p([(40,62),(48,58),(56,59),(54,64),(47,63),(43,68)],1)
    return marks


def finish_material(image,marks):
    """Paint within original uniform faces; preserve their perimeter and alpha.

    Eroded exact-colour masks retain all existing large boundaries. Shade deltas
    are six discrete RGB steps, never blur/interpolation or stochastic texture.
    """
    from PIL import ImageFilter
    logical=image.resize((image.width//3,image.height//3),Image.Resampling.NEAREST)
    out=logical.copy()
    # Only the principal plane colours get material; existing seams stay intact.
    bases=['#829083','#7c8b80','#879386','#a0a995','#919f8b','#61766b','#566d63','#6a7e70',
           '#728278','#7f8b81','#9da596','#62716b','#8b9689']
    from PIL import ImageColor
    for color in bases:
        rgb=ImageColor.getrgb(color)
        mask=Image.new('L',logical.size)
        mask.putdata([255 if p[:3]==rgb and p[3] else 0 for p in logical.getdata()])
        mask=mask.filter(ImageFilter.MinFilter(3))
        if not mask.getbbox():continue
        for step,delta in [(1,(-9,-7,-5)),(2,(5,5,3)),(3,(16,15,11)),(4,(24,22,16)),(5,(-23,-19,-15))]:
            m=ImageChops.multiply(mask,marks.point(lambda v,s=step:255 if v==s else 0))
            out.paste(tuple(max(0,min(255,a+b)) for a,b in zip(rgb,delta))+(255,),(0,0),m)
    out.putalpha(logical.getchannel('A'))
    return out.resize(image.size,Image.Resampling.NEAREST)


def refine_fields(fields,recipes):
    # Face-local groups, deliberately unequal density, size and orientation.
    sites=[(10,16,.85),(28,13,1.1),(46,21,.72),(15,32,1.15),(35,37,.9),
      (59,29,.8),(12,49,.82),(30,55,1.25),(50,49,.95),(67,57,.7),
      (14,68,1.1),(36,73,.8),(53,68,1.2),(23,84,.85),(60,83,.75),
      (75,38,.7),(78,70,.9),(42,90,.65)]
    anchors=[]
    for index,(x,y,w,h,lean,kind) in enumerate(recipes):
        for j,(a,b,scale) in enumerate(sites):
            if (j+kind)%7==3:continue
            anchors.append((x+a*w/100+lean*b/100,y+b*h/100,scale,(index+2*j+kind)%6))
    result={}
    for i,(name,im) in enumerate(fields.items()):
        marks=broad_relief(Image.new('L',(1152,1008)),recipes,(i*1152,0))
        small=weather_marks((1152,1008),anchors,(i*1152,0))
        marks.paste(small,(0,0),small.point(lambda v:255 if v else 0))
        result[name]=finish_material(im,marks)
    return result


def refined_boulder():
    """Same angular prop footprint, with wall-family relief instead of old bands."""
    original=_boulder_contact_master();q=Pixel(648,360);q.rect((0,0,215,119),'#61766b')
    q.poly([(3,35),(39,20),(72,26),(97,35),(107,50),(100,98),(64,111),(10,105)],'#829083')
    q.poly([(94,13),(139,4),(183,10),(210,6),(204,93),(182,110),(134,106),(105,91)],'#879386')
    q.poly([(8,36),(39,24),(72,29),(96,38),(77,43),(45,39),(25,48)],'#a0a995')
    q.poly([(105,24),(139,9),(180,14),(204,10),(199,24),(172,29),(144,22),(120,32)],'#a0a995')
    q.poly([(80,47),(102,41),(98,89),(75,103),(62,95),(69,77)],'#61766b')
    q.poly([(174,34),(204,24),(198,87),(175,102),(150,98),(162,77),(157,60)],'#61766b')
    q.line([(106,30),(102,52),(109,73),(103,94)],'#4e665d',2)
    q.line([(108,31),(105,52),(112,73)],'#a0aa97')
    q.line([(137,20),(134,39),(141,51),(137,69),(129,82)],'#566d63')
    im=q.export();im.putalpha(original.getchannel('A'))
    anchors=[(18,47,.55,0),(45,67,.7,3),(28,88,.5,4),(118,35,.7,2),(144,63,.65,1),(126,89,.55,5),(172,39,.5,4)]
    im=finish_material(im,weather_marks((216,120),anchors))
    # Keep the original outer contact line so footprint/anchor never changes.
    from PIL import ImageFilter
    inner=original.getchannel('A').filter(ImageFilter.MinFilter(7))
    return Image.composite(im,original,inner)
