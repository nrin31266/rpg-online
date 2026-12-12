"""Forest Bridge & Stream: original 3px pixel clusters, no reference raster input."""
from PIL import Image, ImageDraw

P={
    'ink':'#44382e','wood_dark':'#604a35','wood':'#87633e',
    'wood_light':'#aa8050','wood_tip':'#c6a16b','wood_shade':'#715339',
    'rope':'#b59b69','iron':'#434d49','earth':'#99714e',
    'clay':'#936b4c','soil_band':'#8b6348','soil_lit':'#b08a60',
    'earth_dark':'#594735','root':'#c29a69','grass_dark':'#304737',
    'grass':'#638253','grass_light':'#829b61','grass_tip':'#a4b77a',
    'rock_dark':'#7b6b5b','rock':'#968371','rock_light':'#ad9980',
    'water_dark':'#537d79','water':'#719a93','water_light':'#9ab8aa',
    'foam':'#c0cdb5','wet_wood':'#5d6451',
}


class Pixel:
    def __init__(self,w,h,fill=None):
        self.im=Image.new('RGBA',(w//3,h//3),P.get(fill,fill));self.d=ImageDraw.Draw(self.im)
    def poly(self,points,c):self.d.polygon(points,fill=P.get(c,c))
    def line(self,points,c,width=1):self.d.line(points,fill=P.get(c,c),width=width)
    def rect(self,b,c):self.d.rectangle(b,fill=P.get(c,c))
    def out(self):return self.im.resize((self.im.width*3,self.im.height*3),Image.Resampling.NEAREST)


def deck(end=None):
    q=Pixel(72,60)
    q.rect((0,0,23,13),'ink');q.rect((0,1,23,4),'wood_light')
    q.line([(0,0),(23,0)],'wood_tip')
    # Planks have separate end grain / pegs, not a single brown line.
    for x in [0,6,12,18]:
        q.line([(x,1),(x,4)],'wood_dark')
        q.line([(x+2,1),(x+4,1)],'wood_tip')
        q.rect((x+2,3,x+2,3),'iron')
    q.line([(23,1),(23,4)],'wood_dark')
    q.rect((0,5,23,6),'wood_dark');q.rect((0,7,23,10),'wood')
    q.line([(0,7),(23,7)],'wood_light');q.line([(0,11),(23,11)],'wood_dark')
    for x in [3,15]:
        q.line([(x,8),(x+3,8),(x+4,9)],'wood_shade')
        q.rect((x+2,9,x+2,9),'iron')
    if end:
        x=0 if end=='left' else 20
        q.rect((x,0,x+3,14),'wood_dark');q.line([(x+1,1),(x+1,12)],'wood_tip')
        for y in [4,9]:q.rect((x+1,y,x+2,y+1),'iron')
    return q.out()


def beam():
    q=Pixel(144,24)
    q.rect((0,0,47,5),'ink');q.rect((0,1,47,3),'wood_dark')
    q.line([(0,1),(47,1)],'wood_light')
    return q.out()


def knee(side):
    q=Pixel(72,72)
    q.poly([(0,0),(5,0),(23,16),(23,22),(20,22)],'ink')
    q.poly([(3,2),(5,2),(22,17),(22,20),(20,19)],'wood')
    q.line([(3,2),(21,18)],'wood_light')
    im=q.out()
    return im if side=='left' else im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)


def post(height=72):
    q=Pixel(36,height);h=height//3
    q.rect((1,0,10,h-1),'ink');q.rect((2,0,9,h-1),'wood')
    q.rect((3,0,4,h-1),'wood_light');q.rect((8,0,9,h-1),'wood_dark')
    for y in range(6,h,14):
        q.line([(6,y),(5,y+3),(6,y+6)],'wood_shade')
    return q.out()


def foot():
    q=Pixel(72,72)
    q.rect((6,0,17,17),'ink');q.rect((7,0,16,17),'wet_wood')
    q.line([(9,0),(9,15)],'wood_light');q.line([(14,0),(14,16)],'wood_dark')
    q.poly([(1,19),(4,17),(19,17),(23,20),(21,23),(2,23)],'earth_dark')
    q.poly([(3,19),(6,18),(18,18),(21,20),(19,22),(4,22)],'rock')
    q.line([(5,18),(17,18),(20,20)],'rock_light')
    return q.out()


def railing():
    q=Pixel(72,72)
    for x in [2,21]:
        q.rect((x,2,x+2,23),'ink');q.rect((x,3,x+1,22),'wood')
        q.line([(x,3),(x,20)],'wood_light')
    q.rect((0,6,23,8),'ink');q.line([(0,6),(23,6)],'wood_tip');q.line([(0,7),(23,7)],'wood')
    q.line([(4,13),(19,13)],'wood_dark',2)
    q.line([(5,15),(19,20)],'wood_shade')
    for x in [2,21]:q.rect((x,7,x+2,9),'rope')
    return q.out()


def stone(q,x,y,w,h):
    q.poly([(x,y),(x+3,y-h),(x+w-5,y-h-1),(x+w,y-3),(x+w-3,y+2),(x+3,y+3)],'earth_dark')
    q.poly([(x+2,y-2),(x+5,y-h+1),(x+w-6,y-h),(x+w-2,y-4),(x+w-5,y),(x+4,y+1)],'rock_dark')
    q.poly([(x+5,y-h+1),(x+w-6,y-h),(x+w-3,y-5),(x+8,y-4)],'rock')
    q.line([(x+5,y-h+1),(x+w-7,y-h)],'rock_light')


def bank(side):
    q=Pixel(144,216)
    # Irregular soil/stone profile overlaps the orthogonal authored shoreline.
    # It never cuts alpha out of an approved terrain sprite.
    q.poly([(0,8),(28,8),(31,12),(30,15),(34,21),(32,29),(36,36),(35,43),(40,48),(42,55),(46,60),(43,67),(0,71)],'earth')
    q.line([(29,4),(31,10),(29,15),(33,22),(31,30),(35,37),(34,42),(38,48)],'soil_band',2)
    q.line([(27,12),(26,18),(29,23),(28,31),(32,37)],'root')
    for x,y,w,h in [(25,31,13,9),(29,45,13,11),(30,58,17,10),(16,64,19,8)]:stone(q,x,y,w,h)
    q.line([(4,53),(12,51),(20,54)],'soil_lit')
    im=q.out()
    return im if side=='left' else im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)


def bed(which=0):
    q=Pixel(72,72,'earth')
    q.poly([(0,0),(23,0),(23,5),(18,6),(13,5),(7,7),(0,5)],'soil_band')
    for x,y in ([(3,8),(13,16)] if which==0 else [(11,7),(5,17)]):
        q.poly([(x,y),(x+2,y-1),(x+7,y),(x+6,y+2),(x+1,y+2)],'rock_dark')
        q.line([(x+2,y),(x+5,y)],'rock_light')
    q.line([(0,20),(6,19),(12,21),(19,20),(23,21)],'clay')
    return q.out()


def water_base():
    q=Pixel(72,72)
    color=tuple(bytes.fromhex(P['water'][1:]))+(192,)
    q.rect((0,0,23,23),color)
    q.rect((0,17,23,23),tuple(bytes.fromhex(P['water_dark'][1:]))+(144,))
    return q.out()


def flow(frame):
    q=Pixel(72,72)
    # 12-working-pixel period, translated 3px per phase; four phases wrap
    # without a reverse jump. Only sparse highlights move; the pool stays still.
    for base in [-12,0,12,24]:
        x=base+frame*3
        q.line([(x,2),(x+3,1),(x+6,1),(x+8,2),(x+11,2)],'water_light')
        q.line([(x+3,2),(x+6,2)],'foam')
        q.line([(x+1,10),(x+5,10),(x+7,9)],'water_dark')
        q.line([(x+5,17),(x+9,17)],'water_light')
    return q.out()


def reeds():
    q=Pixel(144,96)
    q.poly([(4,29),(10,26),(19,27),(24,25),(35,27),(41,29),(36,31),(11,31)],'soil_band')
    for x,y in [(10,12),(16,8),(22,14),(29,7),(35,15)]:
        q.line([(x,29),(x-1,y+6),(x+2,y)],'grass_dark',2)
        q.line([(x,28),(x,y+5),(x+2,y+1)],'grass_light')
        q.line([(x-1,y+8),(x-6,y+2),(x-8,y+2)],'grass')
        q.line([(x,y+13),(x+5,y+8),(x+9,y+8)],'grass')
        if x in [16,29]:q.rect((x+1,y-2,x+2,y+2),'rope')
    return q.out()


def shore_rocks():
    q=Pixel(144,72)
    for x,y,w,h in [(1,17,18,8),(16,12,22,9),(30,20,17,7)]:stone(q,x,y,w,h)
    return q.out()


def assets():
    result={'deck_left':deck('left'),'deck_repeat':deck(),'deck_right':deck('right'),
            'beam_repeat':beam(),'knee_left':knee('left'),'knee_right':knee('right'),
            'support_post':post(),'post_neck':post(24),
            'pier_foot':foot(),'rail_repeat':railing(),'bank_left':bank('left'),
            'bank_right':bank('right'),'stream_bed':bed(),'stream_bed_b':bed(1),'water_base':water_base(),
            'bank_reeds':reeds(),'shore_rocks':shore_rocks()}
    result.update({f'water_flow_{i}':flow(i) for i in range(4)})
    return result
