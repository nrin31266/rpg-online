"""Original authored raster geometry. No reference image is opened by this module.

All material shapes are drawn on a 3px cluster grid, then expanded with nearest.
Small Vietnamese signs are binary-alpha native lettering, never antialiased art.
"""
from PIL import Image, ImageChops, ImageDraw, ImageFont

P = {
    'ink':'#30372f','timber_deep':'#44382e','timber_dark':'#604a35',
    'timber':'#87633e','timber_light':'#aa8050','timber_tip':'#c6a16b',
    'wood_warm':'#977248','wood_faded':'#a58b60','wood_core':'#715339',
    'roof_ink':'#2d3d3e','roof_deep':'#354c4e','roof_dark':'#456060',
    'roof':'#5c7773','roof_light':'#78918a','roof_tip':'#9caaa0',
    'stone_ink':'#454b41','stone_dark':'#62695b','stone':'#818775',
    'stone_light':'#a0a38b','stone_tip':'#bcbba2',
    'leaf_ink':'#293f31','leaf_deep':'#354f39','leaf_dark':'#456347',
    'leaf':'#638253','leaf_light':'#829b61','leaf_tip':'#a4b77a',
    'leaf_cool':'#52745b','herb':'#739679','herb_light':'#a1b998',
    'linen_dark':'#91866c','linen':'#c5bc94','linen_light':'#ded5ae',
    'black':'#34392f','coal':'#343733','iron_dark':'#434d49',
    'iron':'#6b7972','iron_light':'#a7b3a6','fire_dark':'#8e4831',
    'fire':'#c27539','fire_light':'#e7ad58','fire_tip':'#f0d28b',
    'jar_dark':'#4e6760','jar':'#729083','jar_light':'#a0b09a',
    'clay_dark':'#735944','clay':'#aa7b51','clay_light':'#c59c6b',
    'far_ink':'#899f97','far_dark':'#96aaa0','far':'#a6b9ad',
    'far_light':'#b6c5b5','grove_dark':'#7e9986','grove':'#90a88e',
    'grove_light':'#b0bfa6','sky':'#c0ccbb',
}


class Pixel:
    def __init__(self,w,h):
        assert w%3==h%3==0
        self.im=Image.new('RGBA',(w//3,h//3));self.d=ImageDraw.Draw(self.im)

    def poly(self,points,c):self.d.polygon(points,fill=P.get(c,c))
    def rect(self,box,c):self.d.rectangle(box,fill=P.get(c,c))
    def line(self,points,c,width=1):self.d.line(points,fill=P.get(c,c),width=width)
    def oval(self,box,c):self.d.ellipse(box,fill=P.get(c,c))
    def export(self):return self.im.resize((self.im.width*3,self.im.height*3),Image.Resampling.NEAREST)


def plaque(w,h,lines,arrow=None):
    q=Pixel(w,h);W=w//3;H=h//3
    shape=[(1,2),(W-4,1),(W-2,3),(W-1,H-3),(W-4,H-1),(2,H-2),(0,H-5)]
    if arrow=='left':shape=[(0,H//2),(5,1),(W-2,1),(W-1,H-2),(5,H-2)]
    if arrow=='right':shape=[(1,1),(W-6,1),(W-1,H//2),(W-6,H-2),(1,H-2)]
    q.poly(shape,'timber_deep')
    q.poly([(3,4),(W-5,3),(W-4,H-5),(4,H-5)],'timber')
    q.line([(5,3),(W-6,3)],'timber_tip');q.line([(4,H-4),(W-5,H-4)],'timber_dark')
    for x in [5,W-6]:q.rect((x,4,x+1,5),'iron_dark')
    im=q.export();dr=ImageDraw.Draw(im)
    fs=18 if h>=36 else 15
    while fs>9:
        f=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',fs)
        if max(dr.textlength(s,font=f) for s in lines)<=w-25:break
        fs-=1
    # All alpha is thresholded before compositing; lettering adds exactly one RGB.
    mask=Image.new('L',im.size);md=ImageDraw.Draw(mask)
    lh=fs+3;start=(h-lh*len(lines))//2-2
    for i,s in enumerate(lines):
        width=md.textlength(s,font=f)
        md.text(((w-width)//2,start+i*lh),s,font=f,fill=255)
    mask=mask.point(lambda a:255 if a>=128 else 0)
    im.paste(P['linen_light'],(0,0,w,h),mask)
    return im


def roof_piece(kind):
    q=Pixel(72,96)
    if kind=='left':
        shape=[(0,24),(3,24),(8,19),(12,13),(18,5),(22,2),(23,2),(23,30),(4,31),(0,28)]
    elif kind=='right':
        shape=[(0,2),(2,2),(7,5),(12,13),(16,19),(21,24),(23,24),(23,28),(20,31),(0,30)]
    else:shape=[(0,2),(23,2),(23,30),(0,30)]
    q.poly(shape,'roof_ink')
    inside=Image.new('RGBA',q.im.size);z=ImageDraw.Draw(inside)
    z.rectangle((0,3,23,28),fill=P['roof_dark'])
    for row,y in enumerate([6,13,20]):
        z.rectangle((0,y,23,y+1),fill=P['roof_light'])
        z.rectangle((0,y+5,23,y+6),fill=P['roof_deep'])
        for x in range(-4+(row%2)*3,24,6):
            z.line([(x,y+2),(x-1,y+5),(x,y+5)],fill=P['roof_ink'])
            z.line([(x+1,y+2),(x+1,y+4)],fill=P['roof'])
            if (x+row)%3==0:z.point((x+2,y+2),fill=P['roof_tip'])
    z.rectangle((0,27,23,28),fill=P['roof_light'])
    z.rectangle((0,29,23,30),fill=P['roof_deep'])
    inside.putalpha(ImageChops.multiply(inside.getchannel('A'),q.im.getchannel('A')))
    q.im=Image.alpha_composite(q.im,inside)
    q.d=ImageDraw.Draw(q.im)
    # Keep the cap's stepped silhouette, including its upturned exposed edge.
    if kind=='middle':q.line([(0,30),(23,30)],'roof_ink')
    elif kind=='left':
        q.line(shape[:7],'roof_ink');q.line([(23,30),(4,31),(0,28),(0,24)],'roof_ink')
    else:
        q.line(shape[:7],'roof_ink');q.line([(23,24),(23,28),(20,31),(0,30)],'roof_ink')
    if kind=='middle':
        q.rect((0,1,23,3),'roof_deep');q.line([(0,1),(23,1)],'roof_tip')
        for x in [1,9,17]:q.rect((x,0,x+3,2),'roof_dark');q.rect((x,0,x+3,0),'roof_light')
    elif kind=='left':q.line([(2,25),(6,24),(12,17),(19,6),(22,4)],'roof_light')
    else:q.line([(1,4),(5,6),(11,17),(17,24),(21,25)],'roof')
    return q.export()


def wall():
    q=Pixel(72,168);q.rect((0,0,23,55),'timber_dark')
    for i,x in enumerate(range(0,24,6)):
        q.rect((x+1,0,x+5,55),'timber' if i%2 else 'wood_warm')
        q.line([(x+1,2),(x+1,53)],'timber_light')
        q.line([(x+4,8),(x+3,16),(x+4,28),(x+4,45)],'wood_core')
        q.line([(x+3,22),(x+4,24),(x+3,27)],'timber_dark')
        q.line([(x+2,42),(x+3,40),(x+4,42)],'timber_light')
    return q.export()


def pillar():
    q=Pixel(18,168);q.rect((0,0,5,55),'timber_deep');q.rect((1,0,4,55),'timber')
    q.rect((1,0,1,53),'timber_tip');q.rect((4,0,4,55),'timber_dark')
    q.line([(3,5),(2,16),(3,29),(2,41),(3,51)],'wood_core')
    for y in [4,47]:q.rect((0,y,5,y+2),'timber_dark');q.rect((1,y,4,y),'timber_light')
    return q.export()


def beam():
    q=Pixel(72,18);q.rect((0,0,23,5),'timber_deep');q.rect((0,1,23,3),'timber')
    q.line([(0,1),(23,1)],'timber_tip');q.line([(3,3),(10,3),(12,2),(19,2)],'wood_core')
    return q.export()


def foundation():
    q=Pixel(72,24);q.rect((0,0,23,7),'stone_ink');q.rect((0,1,23,5),'stone')
    q.line([(0,1),(23,1)],'stone_tip');q.line([(0,6),(23,6)],'stone_dark')
    for x in [7,19]:q.line([(x,1),(x-1,6)],'stone_dark')
    return q.export()


def window():
    q=Pixel(72,72);q.rect((0,0,23,23),'timber_deep');q.rect((2,2,21,21),'linen_dark')
    for y in [3,9,15]:
        for x in [3,9,15]:
            q.rect((x,y,x+4,y+4),'linen');q.line([(x,y),(x+4,y)],'linen_light')
    q.rect((1,22,22,23),'timber_light');q.rect((1,1,22,1),'timber_tip')
    return q.export()


def door():
    q=Pixel(72,144)
    q.poly([(0,0),(23,0),(23,47),(0,47)],'timber_deep')
    q.rect((3,3,20,45),'black');q.rect((2,1,3,45),'timber_light');q.rect((21,2,22,45),'timber_dark')
    q.poly([(4,4),(9,4),(10,14),(8,24),(5,34),(4,34)],'linen')
    q.line([(6,5),(7,14),(6,25)],'linen_light')
    q.poly([(15,4),(19,4),(19,34),(16,27),(14,14)],'linen_dark')
    q.line([(17,5),(16,14),(17,24)],'linen')
    q.rect((1,45,22,47),'stone_dark');q.line([(2,45),(21,45)],'stone_light')
    return q.export()


def forge_frame():
    q=Pixel(360,192)
    q.rect((10,0,109,55),'timber_deep');q.rect((12,3,107,55),'wood_core')
    for x in range(14,106,7):q.line([(x,6),(x,53)],'timber_dark')
    q.rect((12,38,107,57),'stone_dark')
    for row,y in enumerate([39,46,53]):
        for x in range(12-(row%2)*8,108,16):
            q.rect((max(x,12),y,min(x+14,107),min(y+5,57)),'stone')
            q.line([(max(x+1,12),y),(min(x+13,107),y)],'stone_light')
    for x in [8,106]:
        q.rect((x,0,x+5,60),'timber_deep');q.rect((x+1,0,x+3,58),'timber')
        q.line([(x+1,2),(x+1,56)],'timber_tip')
        q.rect((x-2,58,x+8,63),'stone_ink');q.rect((x-1,59,x+7,61),'stone')
    q.rect((8,0,111,5),'timber_deep');q.rect((9,1,110,3),'timber_light')
    q.poly([(14,5),(24,5),(14,16)],'timber_dark');q.line([(15,6),(15,12),(21,6)],'timber_light')
    q.poly([(104,5),(94,5),(104,16)],'timber_dark')
    return q.export()


def chimney():
    q=Pixel(72,144);q.rect((4,2,20,47),'stone_ink');q.rect((6,3,18,47),'stone_dark')
    for row,y in enumerate(range(5,47,7)):
        for x in [5,13]:
            xx=x+(row%2)*2;q.rect((xx,y,min(xx+6,19),y+4),'stone')
            q.line([(xx,y),(min(xx+5,19),y)],'stone_light')
    q.rect((2,0,22,4),'stone_ink');q.rect((3,1,21,2),'stone_light')
    return q.export()


def furnace():
    q=Pixel(90,96)
    q.poly([(2,30),(2,10),(6,3),(12,0),(20,0),(26,6),(28,13),(28,31)],'stone_ink')
    q.poly([(4,29),(4,10),(8,5),(13,3),(20,3),(24,8),(26,14),(26,29)],'stone')
    q.poly([(8,29),(8,16),(12,11),(18,11),(23,16),(23,29)],'coal')
    for x,y in [(5,11),(7,6),(13,3),(21,7),(24,15),(4,23)]:q.rect((x,y,x+3,y+2),'stone_light')
    q.poly([(9,27),(10,21),(12,24),(14,16),(17,23),(20,19),(22,27)],'fire_dark')
    q.poly([(10,27),(12,23),(14,25),(15,20),(18,26),(21,25),(20,28)],'fire')
    q.poly([(13,27),(15,24),(18,27)],'fire_light');q.rect((15,26,16,27),'fire_tip')
    q.rect((1,30,29,31),'stone_dark')
    return q.export()


def anvil():
    q=Pixel(90,66);q.poly([(8,17),(10,10),(22,10),(25,17),(25,21),(6,21)],'timber_deep')
    q.poly([(9,17),(12,12),(21,12),(23,19),(8,19)],'timber')
    q.line([(12,13),(12,18),(19,18)],'timber_light')
    q.poly([(0,3),(5,2),(8,0),(28,0),(29,3),(24,6),(23,10),(11,10),(10,6),(4,6)],'iron_dark')
    q.poly([(2,3),(9,2),(27,2),(23,4),(8,4)],'iron_light')
    q.rect((13,5,21,9),'iron');q.rect((11,10,25,11),'iron_dark')
    return q.export()


def bellows():
    q=Pixel(84,54);q.poly([(1,6),(6,2),(24,2),(27,5),(27,13),(22,16),(6,14),(1,10)],'timber_deep')
    q.poly([(4,6),(7,4),(23,4),(25,6),(24,12),(21,13),(6,11)],'linen_dark')
    for x in range(7,24,4):q.line([(x,5),(x-1,11)],'timber_dark');q.line([(x+1,5),(x,11)],'linen')
    q.rect((0,6,5,9),'iron_dark');q.line([(6,3),(22,3)],'timber_tip')
    q.rect((7,14,10,17),'timber_deep');q.rect((22,14,25,17),'timber_deep')
    return q.export()


def tools():
    q=Pixel(90,90);q.rect((1,2,28,5),'timber_deep');q.rect((2,2,27,3),'timber_light')
    for x in [5,14,23]:
        q.rect((x,5,x+1,26),'timber');q.rect((x,7,x,22),'timber_tip')
    q.poly([(2,7),(3,5),(9,5),(10,8),(7,10),(2,10)],'iron_dark')
    q.line([(3,6),(8,6)],'iron_light');q.rect((12,5,17,8),'iron')
    q.poly([(22,6),(24,6),(26,12),(24,18),(22,18),(21,12)],'iron_dark')
    q.line([(22,7),(23,12),(22,16)],'iron_light')
    return q.export()


def crate():
    q=Pixel(72,60);q.rect((0,0,23,19),'timber_deep');q.rect((2,2,21,17),'timber')
    for y in [4,9,14]:q.line([(3,y),(20,y)],'timber_light');q.line([(3,y+2),(20,y+2)],'timber_dark')
    for x in [1,20]:q.rect((x,1,x+2,18),'wood_warm');q.line([(x,1),(x,17)],'timber_tip')
    q.rect((2,1,21,2),'timber_tip');q.rect((2,17,21,18),'timber_dark')
    for x in [2,21]:
        for y in [2,17]:q.rect((x,y,x+1,y+1),'iron_dark')
    return q.export()


def sack():
    q=Pixel(66,72)
    q.poly([(6,0),(16,0),(14,5),(18,9),(21,17),(20,22),(17,23),(3,23),(0,21),(1,13),(5,5)],'timber_deep')
    q.poly([(6,2),(14,2),(12,6),(16,11),(19,18),(18,21),(4,21),(2,19),(3,12),(7,6)],'linen_dark')
    q.poly([(7,7),(11,7),(13,13),(12,20),(5,20),(4,17),(5,12)],'linen')
    q.line([(7,9),(6,16)],'linen_light');q.line([(5,5),(15,5)],'timber_dark')
    q.line([(13,10),(16,18)],'linen_dark')
    return q.export()


def jar():
    q=Pixel(48,66);q.poly([(4,0),(12,0),(12,4),(15,7),(15,18),(12,21),(4,21),(1,18),(1,8),(4,4)],'ink')
    q.poly([(5,2),(10,2),(10,5),(13,9),(13,17),(11,19),(5,19),(3,17),(3,9),(5,5)],'jar')
    q.poly([(5,7),(7,6),(7,17),(5,17),(4,14)],'jar_light')
    q.line([(10,8),(11,11),(11,17)],'jar_dark');q.rect((4,1,12,3),'linen_dark')
    return q.export()


def basket():
    q=Pixel(66,66)
    # Stalks/leaves authored as small groups, never random green texture.
    for x,y in [(5,1),(12,4),(17,0),(8,5),(18,6)]:
        q.line([(10,16),(x,y)],'leaf_dark')
        q.poly([(x,y+4),(x-2,y+2),(x-2,y),(x+1,y+1),(x+2,y+3)],'herb')
        q.line([(x-1,y+1),(x,y+3)],'herb_light')
    q.poly([(1,11),(20,11),(18,21),(4,21)],'timber_deep')
    q.poly([(3,13),(18,13),(16,19),(5,19)],'timber')
    for y in [14,17]:q.line([(4,y),(17,y)],'timber_tip')
    for x in [5,9,13,17]:q.line([(x,13),(x-1,19)],'timber_dark')
    q.rect((1,11,20,12),'wood_faded')
    return q.export()


def drying_rack():
    q=Pixel(108,90)
    for x in [2,31]:q.rect((x,0,x+2,29),'timber_deep');q.rect((x,1,x,28),'timber_tip')
    for y in [3,16]:q.rect((1,y,34,y+2),'timber');q.line([(2,y),(33,y)],'timber_light')
    for x in [8,17,26]:
        q.line([(x,5),(x,9)],'linen_dark')
        q.poly([(x-1,8),(x+1,8),(x+4,14),(x,13),(x-4,15)],'leaf_dark')
        q.poly([(x,9),(x+2,12),(x+1,14),(x-2,12)],'herb')
    q.rect((5,20,30,21),'timber_dark')
    for x in range(6,30,3):q.poly([(x,19),(x+1,18),(x+2,20)],'herb_light')
    return q.export()


def fence():
    q=Pixel(144,72)
    for x in [1,13,25,37,45]:
        q.poly([(x,1),(x+1,0),(x+3,2),(x+3,23),(x,23)],'leaf_ink')
        q.rect((x+1,3,x+2,22),'leaf');q.line([(x+1,3),(x+1,20)],'leaf_light')
        for y in [5,15]:q.rect((x,y,x+3,y),'leaf_dark')
    for y in [7,16]:q.rect((0,y,47,y+2),'leaf_dark');q.line([(0,y),(47,y)],'leaf_light')
    for x in [1,13,25,37,45]:
        for y in [7,16]:q.line([(x,y),(x+3,y+2)],'linen_dark')
    return q.export()


def shrub():
    q=Pixel(144,72)
    q.poly([(1,22),(0,15),(5,12),(5,8),(11,5),(15,8),(19,2),(24,1),(28,6),(34,5),(39,10),(44,11),(47,17),(45,23)],'leaf_ink')
    clusters=[(3,13,14,20),(10,8,22,18),(20,4,32,17),(29,10,43,22),(17,14,31,23)]
    for i,(x,y,xx,yy) in enumerate(clusters):
        q.poly([(x,y+4),(x+4,y),(xx-3,y),(xx,y+4),(xx-2,yy),(x+2,yy)],'leaf_dark')
        q.poly([(x+2,y+4),(x+5,y+1),(xx-4,y+1),(xx-2,y+4),(xx-4,y+6),(x+3,y+6)],'leaf')
        q.line([(x+4,y+3),(x+6,y+1),(x+9,y+2)],'leaf_light')
    return q.export()


def cliff():
    q=Pixel(288,360)
    outline=[(8,119),(4,106),(9,91),(7,76),(16,67),(13,51),(23,43),(27,29),(39,24),(45,12),(59,9),(67,1),(76,3),(80,18),(87,31),(84,48),(92,63),(88,77),(95,89),(93,119)]
    q.poly(outline,'stone_ink')
    facets=[('stone_dark',[(9,116),(12,88),(22,72),(18,53),(29,46),(37,28),(49,24),(59,13),(72,7),(77,23),(82,37),(76,61),(86,79),(84,116)]),
            ('stone',[(17,104),(20,86),(31,75),(25,61),(33,48),(44,43),(48,29),(62,24),(67,13),(75,24),(77,39),(68,58),(73,73),(65,84),(69,110)]),
            ('stone_light',[(34,45),(42,29),(54,26),(60,16),(67,12),(64,24),(52,32),(48,43)]),
            ('stone_dark',[(40,46),(55,37),(72,35),(65,52),(52,59),(58,72),(47,87),(34,93),(38,73),(31,65)]),
            ('stone',[(14,114),(21,103),(35,101),(43,91),(54,91),(60,104),(57,117)]),
            ('stone_dark',[(68,79),(82,72),(88,86),(86,108),(75,116),(78,99)])]
    for c,pts in facets:q.poly(pts,c)
    for pts in [[(26,72),(34,67),(40,68)],[(51,28),(57,31),(55,38)],[(62,85),(67,77),(65,71)],[(22,104),(27,108),(26,116)]]:q.line(pts,'stone_ink')
    for x,y in [(37,26),(64,8),(16,75),(71,57),(42,96)]:
        q.poly([(x,y+4),(x+5,y+1),(x+10,y+2),(x+7,y+5),(x+1,y+6)],'leaf_dark')
        q.line([(x+2,y+3),(x+6,y+2)],'leaf')
    # Short irregular shelves and fracture planes describe weathered stone,
    # rather than a few large vector-like triangles.
    shelves=[(29,49,12),(47,31,12),(62,16,7),(67,42,9),(35,62,13),
             (19,86,10),(44,78,12),(57,62,10),(73,90,11),(33,108,14),
             (15,110,8),(56,101,7),(80,66,7),(62,113,10)]
    for i,(x,y,w) in enumerate(shelves):
        q.poly([(x,y+2),(x+3,y),(x+w-2,y),(x+w,y+2),(x+w-4,y+4),(x+1,y+4)],'stone' if i%2 else 'stone_light')
        q.line([(x+1,y+5),(x+6,y+5),(x+8,y+3)],'stone_dark')
    for pts in [[(23,48),(27,51),(25,57),(28,60)],[(69,22),(72,28),(70,34)],
                [(53,81),(48,86),(49,92)],[(78,98),(73,103),(75,108)]]:q.line(pts,'stone_dark')
    return q.export()


def banyan():
    trunk=Pixel(432,480)
    trunk.poly([(51,159),(55,146),(60,137),(62,116),(60,97),(55,80),(44,69),(32,65),(29,59),(42,61),(57,68),(68,84),(70,63),(66,47),(72,43),(78,61),(77,83),(84,70),(98,63),(105,52),(109,55),(103,69),(89,81),(81,99),(81,123),(85,140),(96,156),(99,159)],'timber_deep')
    trunk.poly([(56,158),(63,143),(66,122),(65,102),(61,88),(64,83),(70,95),(74,86),(78,97),(77,119),(80,140),(91,157)],'wood_core')
    trunk.poly([(59,155),(67,139),(69,116),(68,103),(72,99),(73,123),(70,143),(68,155)],'timber')
    trunk.poly([(72,111),(75,105),(74,126),(76,141),(83,155),(77,153),(72,138)],'timber_light')
    for pts in [[(63,149),(66,133),(65,116)],[(78,144),(76,128),(78,113)],[(57,155),(63,149),(65,144)],[(84,154),(82,146)],[(69,99),(65,87),(57,76),(45,69)],[(80,92),(88,79),(100,71)]]:trunk.line(pts,'timber_deep')
    for x,y in [(64,112),(72,134),(68,89)]:
        trunk.line([(x,y),(x+3,y-2),(x+5,y+1),(x+3,y+4),(x,y+2),(x+2,y+1)],'timber_dark')
    for pts in [[(62,139),(64,130),(63,123),(64,119)],[(68,130),(69,122),(68,115),(69,108)],
                [(75,102),(76,110),(75,117)],[(72,146),(73,140),(72,136)],
                [(79,151),(77,142),(78,136)],[(62,99),(65,105),(65,111)],
                [(62,78),(68,85),(71,94)],[(84,83),(86,79),(94,75)]]:
        trunk.line(pts,'timber_light')
    for x,y in [(61,145),(80,151),(67,132),(75,113)]:
        trunk.line([(x,y),(x+2,y-3),(x+3,y-1),(x+1,y+3)],'timber_dark')
    # Short aerial roots stop above player head height; no climbable vine cue.
    for x,top,bot in [(24,64,89),(37,69,96),(103,61,91),(116,60,81)]:
        trunk.line([(x,top),(x-1,bot-6),(x,bot)],'timber_dark')
        trunk.line([(x+1,top),(x,bot-5)],'wood_warm')
    canopy=Pixel(432,480)
    contour=[(0,51),(3,39),(10,36),(8,28),(17,20),(25,21),(27,12),(39,7),(47,10),(53,2),(68,0),(77,6),(89,2),(101,10),(115,9),(120,19),(132,20),(139,31),(136,41),(143,47),(141,60),(132,64),(129,75),(117,79),(106,75),(97,82),(84,80),(75,86),(62,82),(53,85),(40,79),(28,81),(20,73),(11,74),(8,64),(2,62)]
    canopy.poly(contour,'leaf_ink');canopy_alpha=canopy.im.getchannel('A')
    cushions=[(4,38,29,61),(15,22,42,48),(31,11,59,39),(53,4,81,32),(76,12,103,41),(100,13,126,41),(119,29,139,55),(106,43,136,70),(83,48,112,77),(58,51,87,81),(34,47,65,77),(15,48,39,73),(43,29,73,59),(71,29,99,60),
              (27,65,50,81),(49,66,72,84),(72,65,97,83),(96,61,119,78),(4,48,22,68)]
    for i,(x,y,xx,yy) in enumerate(cushions):
        canopy.poly([(x,y+10),(x+3,y+4),(x+10,y),(xx-7,y+1),(xx,y+9),(xx-1,yy-6),(xx-8,yy),(x+5,yy-2)],'leaf_deep' if i%3==0 else 'leaf_dark')
        canopy.poly([(x+2,y+9),(x+8,y+3),(xx-8,y+3),(xx-3,y+9),(xx-6,y+18),(x+6,y+17)],'leaf')
        canopy.poly([(x+5,y+7),(x+10,y+3),(xx-9,y+4),(xx-4,y+9),(xx-7,y+12),(x+10,y+11)],'leaf_light')
        # Sparse leaf fans along each illuminated cushion, not per-pixel noise.
        for j,(dx,dy) in enumerate([(7,6),(13,9),(5,14),(16,15)]):
            direction=1 if (i+j)%2 else -1
            canopy.poly([(x+dx,y+dy+2),(x+dx-2*direction,y+dy),(x+dx-direction,y+dy-2),(x+dx+2*direction,y+dy),(x+dx+3*direction,y+dy+3)],'leaf_light')
            canopy.line([(x+dx-direction,y+dy-1),(x+dx+direction,y+dy+1)],'leaf_tip' if j<2 else 'leaf')
        canopy.line([(x+4,yy-3),(x+8,yy-4),(x+11,yy-2)],'leaf_deep')
    canopy.im.putalpha(canopy_alpha)
    return trunk.export(),canopy.export()


def arena_gate():
    q=Pixel(216,216)
    # Broad opening, timber lintel and stone feet; no aura or magic portal fill.
    for x in [6,57]:
        q.rect((x-3,62,x+9,71),'stone_ink');q.rect((x-2,63,x+8,68),'stone')
        q.line([(x-1,63),(x+7,63)],'stone_tip')
        q.rect((x,14,x+6,63),'timber_deep');q.rect((x+1,16,x+4,62),'timber')
        q.line([(x+1,17),(x+1,59)],'timber_light')
    q.poly([(1,13),(7,12),(12,6),(59,6),(65,12),(70,13),(69,20),(2,20)],'roof_ink')
    q.poly([(4,13),(11,11),(14,8),(57,8),(61,12),(67,13),(66,16),(5,16)],'roof')
    q.line([(10,10),(15,7),(56,7),(61,11)],'roof_light')
    q.rect((5,21,66,26),'timber_deep');q.line([(7,21),(64,21)],'timber_light')
    q.poly([(13,26),(23,26),(13,35)],'timber_dark');q.poly([(57,26),(47,26),(57,35)],'timber_dark')
    q.line([(31,2),(39,10)],'linen');q.line([(40,2),(32,10)],'linen')
    im=q.export();im.alpha_composite(plaque(132,36,['LUẬN VÕ']),(42,39))
    return im


def direction_sign(kind):
    if kind=='center':
        q=Pixel(144,144);q.rect((22,12,26,47),'timber_deep');q.rect((23,12,24,47),'timber_light')
        im=q.export()
        for y,line,arrow in [(0,'VÕ VIỆN','left'),(39,'HOA NGUYÊN','right'),(78,'LUẬN VÕ','right')]:
            im.alpha_composite(plaque(144,36,[line],arrow),(0,y))
        return im
    q=Pixel(144,180);q.rect((21,34,26,59),'timber_deep');q.rect((22,35,24,58),'timber')
    q.rect((19,57,28,59),'stone_dark');im=q.export()
    lines=['THANH TRÚC','VIỆN'] if kind=='west' else ['SƯƠNG HOA','NGUYÊN']
    im.alpha_composite(plaque(144,84,lines,'left' if kind=='west' else 'right'),(0,18))
    return im


def mountain(which):
    q=Pixel(1152,648)
    paths=[[(0,154),(15,151),(29,139),(40,125),(47,124),(51,109),(58,105),(63,106),(68,90),(76,85),(84,87),(92,76),(99,77),(104,81),(108,63),(114,60),(122,63),(128,60),(135,63),(140,79),(147,83),(153,102),(161,103),(171,121),(186,128),(200,125),(208,113),(215,112),(224,97),(230,95),(235,74),(242,69),(248,70),(254,64),(264,65),(270,78),(273,97),(282,109),(289,114),(300,130),(315,133),(328,146),(345,145),(364,152),(383,154)],
           [(0,154),(17,150),(29,144),(38,129),(47,126),(53,113),(62,115),(69,99),(78,97),(83,83),(91,81),(97,83),(101,75),(108,74),(116,83),(121,99),(128,104),(137,123),(151,128),(165,126),(177,111),(186,109),(194,89),(200,84),(207,85),(212,68),(220,63),(227,66),(236,62),(243,65),(248,82),(255,86),(263,106),(271,112),(279,129),(296,134),(311,145),(328,141),(345,145),(365,151),(383,154)]]
    pts=paths[which];q.poly(pts+[(383,215),(0,215)],'far')
    # Faceted, low-contrast atmospheric shapes, no blur or smooth gradient.
    for i in range(6,len(pts)-6,7):
        x,y=pts[i]
        q.poly([(x+2,y+6),(x+5,y+3),(x+10,y+11),(x+10,y+28),(x+16,y+36),(x+12,y+52),(x+5,y+48),(x+1,y+35)],'far_dark')
        q.line([(x+3,y+8),(x+4,y+18),(x+2,y+26)],'far_light')
        q.line([(x-3,y+37),(x+3,y+34),(x+7,y+36)],'far_dark')
    q.poly([(0,184),(43,172),(91,182),(143,166),(190,181),(238,170),(293,184),(338,175),(383,184),(383,215),(0,215)],'far_light')
    return q.export()


def grove(which):
    q=Pixel(864,432)
    tops=[(0,88),(12,84),(18,67),(27,61),(31,43),(40,50),(44,65),(54,72),(62,54),(69,38),(77,44),(83,60),(92,71),(99,61),(108,69),(118,43),(127,36),(139,50),(147,72),(158,64),(169,43),(180,53),(186,73),(199,82),(209,61),(216,48),(226,63),(231,78),(246,62),(254,36),(263,49),(271,72),(281,83),(287,88)]
    if which:tops=[(x,max(25,y+([0,5,-3,7,-4][i%5])) if 0<i<len(tops)-1 else y) for i,(x,y) in enumerate(tops)]
    # Rounded broadleaf crowns, not an alpine row of identical conifer triangles.
    crowns=[(14,78,20,18),(38,65,28,19),(66,56,27,20),(95,73,25,18),
            (124,53,29,21),(154,71,27,20),(178,63,25,19),(207,73,28,21),
            (233,66,25,19),(260,56,27,21),(276,83,18,17)]
    outline=[(0,99),(0,88)]
    for i,(x,y,w,h) in enumerate(crowns):
        y+=([0,5,-3,4][i%4] if which else 0)
        outline.extend([(max(0,x-w//2),y+8),(max(0,x-w//2+2),y+3),(x-4,y),(x+5,y+1),(min(287,x+w//2-2),y+5),(min(287,x+w//2),y+12)])
    outline.extend([(287,88),(287,143),(0,143)])
    q.poly(outline,'grove')
    for i,(x,y,w,h) in enumerate(crowns[1:-1]):
        y+=([0,5,-3,4][(i+1)%4] if which else 0)
        q.poly([(x-12,y+18),(x-8,y+12),(x+2,y+10),(x+10,y+14),(x+14,y+20),
                (x+11,y+31),(x+4,y+35),(x-7,y+30)],'grove_dark')
        q.poly([(x-5,y+28),(x+3,y+26),(x+8,y+31),(x+11,y+48),(x-8,y+48)],'grove')
    q.poly([(0,122),(31,113),(62,121),(91,111),(132,125),(165,116),(205,126),(246,114),(287,122),(287,143),(0,143)],'grove_light')
    return q.export()


def all_assets():
    assets={f'roof_{k}':roof_piece(k) for k in ['left','middle','right']}
    assets.update({'wall_panel':wall(),'timber_pillar':pillar(),'timber_beam':beam(),
                   'stone_foundation':foundation(),'lattice_window':window(),'door_curtain':door(),
                   'forge_frame':forge_frame(),'chimney':chimney(),'furnace':furnace(),
                   'anvil':anvil(),'bellows':bellows(),'tool_rack':tools(),
                   'crate':crate(),'grain_sack':sack(),'glazed_jar':jar(),
                   'herb_basket':basket(),'drying_rack':drying_rack(),
                   'bamboo_fence':fence(),'shrub':shrub(),'cliff_back':cliff(),
                   'arena_gate':arena_gate(),'sign_west':direction_sign('west'),
                   'sign_east':direction_sign('east'),'direction_board':direction_sign('center'),
                   'pharmacy_plaque':plaque(144,36,['YÊN THẢO']),
                   'forge_plaque':plaque(156,36,['BÁCH LUYỆN']),
                   'warehouse_plaque':plaque(144,54,['MỘC AN','KHO • NGHỈ']),
                   'duel_board':duel_sign()})
    assets['banyan_trunk'],assets['banyan_canopy']=banyan()
    for i in range(2):assets[f'mountain_{i}']=mountain(i);assets[f'grove_{i}']=grove(i)
    from polish import refine
    return refine(assets)


def duel_sign():
    q=Pixel(72,96);q.rect((10,16,14,31),'timber_deep');q.rect((11,17,12,31),'timber_light')
    im=q.export();im.alpha_composite(plaque(72,72,['THÁCH','ĐẤU']),(0,0))
    return im
