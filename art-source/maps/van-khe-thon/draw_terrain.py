"""Authored Forest-family pixel clusters. No NSO raster input, no randomness.

All geometry below uses a 3px working grid. Exports are nearest-only.
The source kit/artwork is never edited; these are separate review variants.
"""
from PIL import Image, ImageDraw

P = {
    'earth':'#99714e', 'clay':'#936b4c', 'clay_light':'#9f7651',
    'earth_light':'#ad8359', 'soil_lit':'#b08a60', 'soil_band':'#8b6348',
    'soil_deep':'#745039', 'earth_shade':'#79583f', 'earth_dark':'#594735',
    'green_dark':'#304737', 'green_shade':'#456146', 'green':'#638253',
    'green_light':'#829b61', 'green_tip':'#a4b77a', 'root':'#c29a69',
    'stone_deep':'#3c4439', 'stone_dark':'#55594e', 'stone':'#777a68',
    'stone_light':'#a1a38a', 'stone_tip':'#bdbaa0', 'stone_shade':'#646b5e',
    'rock_warm':'#968371', 'rock_warm_dark':'#7b6b5b', 'rock_warm_light':'#ad9980',
    'ridge_far':'#afc0b0', 'ridge_shadow':'#a0b4a7', 'ridge_lit':'#becbbb',
    'far':'#a6b9ad', 'far_dark':'#96aaa0', 'far_light':'#b6c5b5',
}


class Canvas:
    def __init__(self, w, h, fill=None):
        assert w % 3 == h % 3 == 0
        self.im = Image.new('RGBA', (w//3, h//3), P.get(fill, fill))
        self.d = ImageDraw.Draw(self.im)

    def poly(self, points, color): self.d.polygon(points, fill=P.get(color, color))
    def line(self, points, color, width=1): self.d.line(points, fill=P.get(color, color), width=width)
    def rect(self, bounds, color): self.d.rectangle(bounds, fill=P.get(color, color))
    def export(self): return self.im.resize((self.im.width*3, self.im.height*3), Image.Resampling.NEAREST)


def quiet_soil(which):
    q = Canvas(72,72,'earth')
    shapes = [
        [[(3,6),(9,5),(13,6),(18,5),(20,7),(14,9),(7,9)], [(7,17),(13,15),(20,17),(18,19),(10,20)]],
        [[(2,10),(7,8),(13,9),(15,11),(10,13),(5,13)], [(13,18),(18,16),(21,17),(20,19),(15,20)]],
        [[(4,3),(9,2),(12,4),(18,4),(16,6),(6,7)], [(3,15),(10,13),(17,14),(19,16),(13,17),(7,17)]],
    ][which]
    q.poly(shapes[0], 'clay_light'); q.poly(shapes[1], 'clay')
    x,y = [(7,12),(17,5),(12,19)][which]
    q.line([(x,y),(x+3,y-1),(x+5,y)],'earth_light')
    q.line([(x+1,y+1),(x+4,y+1)],'soil_band')
    return q.export()


def lower_cap(which, end=None):
    q = Canvas(72,72,'earth')
    # Continuous support at y0, followed by an uneven rooted turf mat. The
    # compacted fascia below it gives the lower bench visible mass, not a line.
    q.rect((0,0,23,1),'green_light')
    q.rect((0,2,23,5),'green')
    q.poly([(0,5),(3,5),(4,7),(7,6),(9,8),(12,6),(15,7),(18,6),(20,8),(23,6),(23,10),(0,10)],'green_dark')
    q.poly([(0,9),(4,9),(7,11),(10,10),(13,12),(17,10),(20,11),(23,10),(23,14),(18,15),(13,14),(8,16),(3,14),(0,14)],'earth_shade')
    q.poly([(0,12),(5,13),(9,15),(13,13),(17,14),(21,13),(23,13),(23,17),(16,18),(11,17),(5,18),(0,16)],'soil_band')
    q.line([(0,16),(4,17),(8,18),(12,17),(18,18),(23,16)],'clay_light')
    starts = [[1,7,14,21],[3,10,17,22],[0,5,13,20]][which]
    for i,x in enumerate(starts):
        q.poly([(x-2,5),(x-1,2),(x+2,1),(x+1,4),(x+3,3),(x+2,6),(x,8)],'green_shade')
        q.line([(x-1,3),(x,2),(x+2,2)],'green_tip')
        q.line([(x+1,6),(x+3,5),(x+4,7)],'green_light')
        if i % 2 == which % 2:
            q.line([(x,11),(x-1,14),(x+1,17),(x,20)],'soil_deep')
            q.line([(x,12),(x,14),(x+2,16)],'root')
    for x,y in [(5,20),(17,21)]:
        q.poly([(x,y),(x+3,y-1),(x+5,y+1),(x+1,y+2)],'clay_light')
    # End return is drawn into the soil, without erasing alpha or changing
    # physical support. Counterpart corner modules connect this return to walls.
    if end == 'left':
        q.poly([(0,0),(2,0),(3,5),(2,8),(4,11),(3,15),(5,18),(4,20),(1,17),(0,12)],'earth_shade')
        q.line([(1,2),(2,6),(1,9),(3,12),(3,15)],'root')
        q.poly([(0,0),(3,0),(4,2),(2,3),(1,5),(0,5)],'green')
    if end == 'right':
        q.poly([(23,0),(21,0),(20,5),(21,8),(19,11),(20,15),(18,18),(19,20),(22,17),(23,12)],'earth_shade')
        q.line([(22,2),(21,6),(22,9),(20,12),(20,15)],'root')
        q.poly([(23,0),(20,0),(19,2),(21,3),(22,5),(23,5)],'green')
    return q.export()


def corner(side, inner):
    q = Canvas(72,144)
    # Local wall return and tuft flare; geometry is not a playable slope.
    if inner:
        q.poly([(0,0),(4,0),(5,12),(4,22),(7,27),(12,29),(23,29),(23,35),(9,34),(3,30),(0,24)],'soil_band')
        q.line([(2,2),(3,13),(2,21),(5,27),(10,31),(22,32)],'earth_shade',2)
        q.line([(4,4),(5,13),(4,20),(7,25),(12,28)],'soil_lit')
        q.poly([(1,22),(3,23),(5,22),(8,24),(13,24),(13,26),(8,27),(5,25),(2,26),(0,24)],'green_dark')
        q.line([(2,23),(4,24),(7,23),(9,25)],'green_light')
    else:
        # Leave the approved turf visible. Only the attached side return and
        # branching roots are new; no square dark slab over the old cap.
        q.poly([(0,7),(3,7),(5,12),(4,18),(7,23),(6,31),(9,36),(8,39),(4,35),(2,27),(3,18),(0,14)],'soil_band')
        q.line([(2,9),(4,14),(3,20),(6,25),(5,31),(8,36)],'soil_lit')
        q.line([(5,12),(9,16),(10,21),(14,24),(17,25)],'soil_deep',2)
        q.line([(5,12),(9,16),(10,20),(14,23)],'root')
        q.line([(10,20),(8,25),(10,28)],'soil_lit')
    im = q.export()
    if side == 'right':
        # This is a dedicated authored symmetric corner, never a transformed
        # approved source sprite. Its output is a separate named module.
        im = im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    return im


def wall_roots(side):
    q=Canvas(72,216)
    q.poly([(0,0),(5,0),(5,15),(4,24),(7,31),(6,44),(3,52),(5,61),(4,70),(0,71)],'soil_band')
    q.line([(2,2),(3,12),(2,23),(5,30),(4,39),(2,47),(3,57),(2,69)],'earth_shade')
    for y in [9,29,52]:
        q.line([(3,y),(9,y+4),(13,y+3),(18,y+8),(21,y+8)],'soil_deep',2)
        q.line([(4,y),(10,y+3),(14,y+2),(18,y+6)],'root')
        q.line([(10,y+3),(9,y+8),(12,y+11)],'soil_lit')
    im=q.export()
    return im if side=='left' else im.transpose(Image.Transpose.FLIP_LEFT_RIGHT)


def strata(which):
    q=Canvas(648,180)
    contours=[[(0,18),(19,16),(32,18),(57,12),(86,13),(108,8),(126,10),(153,7),(177,12),(199,10),(215,13)],
              [(0,15),(15,16),(38,10),(62,13),(81,9),(105,12),(134,7),(158,8),(179,13),(201,9),(215,11)]][which]
    q.poly(contours+[(215,25),(192,23),(168,27),(139,24),(114,29),(89,25),(65,29),(42,25),(19,29),(0,25)],'clay_light')
    q.poly([(0,31),(23,33),(44,30),(67,34),(89,29),(115,32),(142,28),(168,32),(191,27),(215,30),(215,36),(190,34),(167,38),(141,35),(117,39),(90,36),(66,40),(42,36),(21,39),(0,36)],'clay')
    for x,y,w in [(17,24,21),(69,20,32),(131,18,27),(183,20,19)]:
        q.line([(x,y),(x+w//3,y-2),(x+w,y-1)],'soil_lit')
        q.line([(x+4,y+18),(x+10,y+16),(x+25,y+17)],'soil_band')
    return q.export()


def rock_footing():
    q=Canvas(216,144)
    # Low, broad embedded stones rather than freestanding pointed crystals.
    q.poly([(1,32),(13,29),(29,31),(47,30),(69,34),(65,39),(41,40),(20,38),(4,37)],'clay_light')
    for x,y,w,h in [(4,30,24,9),(23,24,29,10),(47,32,20,8)]:
        q.poly([(x,y),(x+3,y-h),(x+w-5,y-h-2),(x+w,y-3),(x+w-4,y+3),(x+4,y+4)],'soil_deep')
        q.poly([(x+2,y-2),(x+5,y-h+1),(x+w-6,y-h),(x+w-2,y-4),(x+w-6,y),(x+5,y+1)],'rock_warm_dark')
        q.poly([(x+5,y-h+1),(x+w-6,y-h),(x+w-3,y-5),(x+9,y-4)],'rock_warm')
        q.line([(x+5,y-h+1),(x+10,y-h-1),(x+w-7,y-h)],'rock_warm_light')
        q.line([(x+7,y+5),(x+w,y+4)],'clay_light')
    return q.export()


def scree():
    q=Canvas(288,108)
    for x,y in [(6,17),(23,22),(43,16),(65,21),(83,12)]:
        q.poly([(x,y),(x+3,y-3),(x+8,y-2),(x+10,y+1),(x+5,y+4),(x+1,y+3)],'soil_band')
        q.poly([(x+1,y),(x+4,y-2),(x+7,y-1),(x+6,y+1),(x+2,y+1)],'earth_light')
    q.line([(10,31),(28,30),(43,32),(64,29),(89,30)],'clay_light')
    return q.export()


def ridge(which):
    q=Canvas(2016,648)
    paths=[[(0,139),(35,131),(60,112),(92,104),(121,61),(139,58),(157,77),(185,96),(221,109),(255,101),(281,88),(307,91),(345,121),(381,129),(418,112),(451,73),(466,69),(482,84),(506,99),(547,110),(583,120),(620,127),(652,135),(671,139)],
           [(0,139),(38,132),(77,109),(106,94),(129,99),(162,121),(198,126),(228,102),(253,79),(275,74),(288,45),(301,42),(315,49),(328,73),(346,85),(379,105),(412,111),(439,100),(470,104),(505,118),(541,123),(573,113),(604,116),(643,133),(671,139)],
           [(0,139),(39,129),(64,108),(95,102),(127,115),(158,122),(190,114),(212,90),(231,66),(248,61),(266,73),(285,94),(314,109),(343,114),(377,105),(400,81),(427,76),(449,85),(470,107),(503,117),(538,112),(569,123),(605,126),(642,137),(671,139)]]
    pts=paths[which]
    # Back silhouette is quieter, taller and distinct per segment.
    q.poly([(x,max(10,y-22)) for x,y in pts]+[(671,215),(0,215)],'ridge_far')
    for x,y in pts[4:-4:7]:
        q.poly([(x,y-18),(x+7,y-8),(x+12,y+13),(x+31,y+33),(x+12,y+25),(x+2,y+4)],'ridge_shadow')
    q.poly(pts+[(671,215),(0,215)],'far')
    for x,y in pts[5:-4:6]:
        q.poly([(x,y+3),(x+6,y+12),(x+10,y+34),(x+27,y+48),(x+17,y+51),(x+3,y+32),(x-3,y+17)],'far_dark')
        q.line([(x-1,y+6),(x+1,y+18),(x-2,y+28)],'far_light')
    q.poly([(0,181),(46,176),(88,179),(130,174),(179,184),(224,177),(272,181),(318,175),(363,185),(409,178),(455,183),(501,174),(549,182),(598,177),(639,181),(671,181),(671,215),(0,215)],'far_light')
    return q.export()


def assets():
    result={f'lower_body_{i}':quiet_soil(i) for i in range(3)}
    result.update({f'lower_cap_{i}':lower_cap(i) for i in range(3)})
    for side in ['left','right']:
        result['lower_cap_'+side]=lower_cap(1,side)
        result['corner_inner_'+side]=corner(side,True)
        result['corner_outer_'+side]=corner(side,False)
        result['wall_roots_'+side]=wall_roots(side)
    for i in range(2):result[f'strata_wide_{i}']=strata(i)
    result['rock_footing']=rock_footing();result['soil_scree']=scree()
    for i in range(3):result[f'ridge_wide_{i}']=ridge(i)
    return result
