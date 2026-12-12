"""Draw Forest Kit 01 from authored pixel geometry; no AI or NSO raster input.

Run from any directory: python3 -B art/maps/forest-kit-01/source/build.py [--verify]
All writes stay in this kit. Existing approved actor atlases are read only.
"""
import argparse
import hashlib
import json
import math
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

KIT = Path(__file__).resolve().parents[1]
ROOT = KIT.parents[2]
CELL = 72
P = {
    'outline': '#302e29', 'earth_dark': '#594735', 'earth_shade': '#79583f',
    'earth': '#99714e', 'earth_light': '#ad8359', 'clay': '#936b4c',
    'clay_light': '#9f7651', 'root': '#c29a69',
    'green_dark': '#304737', 'green_shade': '#456146', 'green': '#638253',
    'green_light': '#829b61', 'green_tip': '#a4b77a',
    'wood_dark': '#44372e', 'wood_shade': '#624a35', 'wood': '#87633e',
    'wood_light': '#aa8050', 'wood_tip': '#c6a16b', 'rope': '#b59b69',
    'bamboo_dark': '#344b3e', 'bamboo_shade': '#4d6b50',
    'bamboo': '#708966', 'bamboo_light': '#98ab7e',
    'stone_dark': '#55594e', 'stone': '#777a68', 'stone_light': '#a1a38a',
    'stone_tip': '#bdbaa0', 'stone_shade': '#646b5e',
    'soil_band': '#8b6348', 'soil_deep': '#745039', 'soil_lit': '#b08a60',
    'leaf_outline': '#26392b', 'leaf_shade': '#39593d', 'leaf_mid': '#5b7c49',
    'leaf_light': '#87a662', 'leaf_tip': '#b0bd7e',
    'culm_dark': '#293e31', 'culm_shade': '#416347', 'culm': '#73905c',
    'culm_light': '#a3b97f', 'stone_deep': '#3c4439',
}
BG = '#aebbaa'
PANEL = '#202c30'
INK = '#e6e1ca'
MUTED = '#b8c8bc'


def rgba(size=(72, 72)):
    return Image.new('RGBA', size)


def poly(d, points, c):
    d.polygon(points, fill=P.get(c, c))


def line(d, points, c, width=1):
    d.line(points, fill=P.get(c, c), width=width)


def rect(d, box, c):
    d.rectangle(box, fill=P.get(c, c))


def earth_texture():
    """Sparse authored deposits; quiet perimeter preserves all four repeat edges."""
    im = Image.new('RGBA', (72, 72), P['earth'])
    d = ImageDraw.Draw(im)
    for points in [
        [(7, 11), (17, 11), (19, 10), (33, 10), (33, 12), (39, 12),
         (37, 14), (24, 14), (22, 16), (12, 16)],
        [(42, 33), (47, 33), (49, 31), (59, 31), (59, 30), (64, 30),
         (66, 32), (62, 34), (59, 34), (57, 37), (45, 37)],
        [(13, 49), (19, 49), (21, 47), (30, 47), (30, 46), (37, 46),
         (42, 48), (37, 50), (32, 50), (29, 53), (18, 53)],
    ]:
        poly(d, points, 'clay_light')
    for points in [
        [(5, 23), (17, 21), (25, 24), (18, 26), (7, 27)],
        [(39, 55), (56, 53), (64, 56), (57, 59), (44, 59)],
        [(26, 31), (35, 29), (40, 31), (38, 34), (27, 35)],
    ]:
        poly(d, points, 'clay')
    # Small embedded mineral clusters, rather than scattered noise pixels.
    for x, y in [(12, 36), (51, 15), (32, 61)]:
        poly(d, [(x, y+2), (x+3, y), (x+7, y+1), (x+8, y+4),
                 (x+5, y+6), (x+1, y+5)], 'earth_shade')
        poly(d, [(x+1, y+2), (x+3, y+1), (x+6, y+2), (x+5, y+3), (x+1, y+3)], 'earth_light')
    return im


def terrain_base(horizontal, vertical):
    im = earth_texture()
    d = ImageDraw.Draw(im)
    if horizontal == 'left':
        rect(d, (0, 0, 1, 71), 'outline')
        rect(d, (2, 0, 4, 71), 'earth_dark')
        rect(d, (5, 0, 7, 71), 'earth_shade')
        line(d, [(8, 3), (8, 18), (10, 22), (10, 35), (8, 38), (8, 58), (10, 63)], 'earth_light')
    elif horizontal == 'right':
        rect(d, (70, 0, 71, 71), 'outline')
        rect(d, (67, 0, 69, 71), 'earth_dark')
        rect(d, (63, 0, 66, 71), 'earth_shade')
        line(d, [(62, 3), (62, 18), (60, 23), (60, 34), (62, 39), (62, 59), (60, 63)], 'clay')
    if vertical == 'bottom':
        rect(d, (0, 70, 71, 71), 'outline')
        rect(d, (0, 67, 71, 69), 'earth_dark')
        rect(d, (0, 64, 71, 66), 'earth_shade')
        for x in [11, 33, 54]:
            poly(d, [(x, 63), (x+8, 60), (x+13, 62), (x+11, 64), (x, 65)], 'clay')
    if vertical == 'top':
        # A short fibrous turf mat, rather than pendant leaves from the NSO cap.
        rect(d, (0, 0, 71, 1), 'green_light')
        rect(d, (0, 2, 71, 5), 'green')
        rect(d, (0, 6, 71, 9), 'green_shade')
        rect(d, (0, 10, 71, 13), 'green_dark')
        line(d, [(0, 14), (71, 14)], 'earth_dark', 2)
        for x, depth in [(6, 18), (19, 17), (30, 20), (44, 18), (59, 19)]:
            poly(d, [(x-3, 11), (x+6, 11), (x+6, 14), (x+2, 14),
                     (x+2, depth), (x, depth), (x, 15), (x-3, 15)], 'earth_shade')
            line(d, [(x, 15), (x+1, 21), (x+4, 24)], 'earth_shade')
            line(d, [(x+1, 20), (x+5, 19)], 'root')
            # Interleaved narrow grass blades at different angles/heights.
            poly(d, [(x-4, 8), (x-3, 3), (x-5, 0), (x-1, 3), (x-1, 8)], 'green_light')
            poly(d, [(x-1, 9), (x+2, 4), (x+6, 2), (x+3, 6), (x+2, 10)], 'green')
            poly(d, [(x+3, 11), (x+5, 6), (x+8, 5), (x+6, 9), (x+6, 12)], 'green_light')
        for x in [10, 34, 52]:
            line(d, [(x, 2), (x+3, 2), (x+5, 1)], 'green_tip')
        # Cap returns down exposed sides; never outline internal tile joins.
        if horizontal == 'left':
            rect(d, (0, 0, 1, 17), 'green_dark')
            rect(d, (2, 2, 3, 10), 'green_tip')
            poly(d, [(3, 11), (9, 12), (6, 22), (3, 19)], 'green_shade')
        elif horizontal == 'right':
            rect(d, (70, 0, 71, 17), 'green_dark')
            poly(d, [(64, 10), (69, 8), (69, 20), (66, 23)], 'green_shade')
    # Tight 2 px clipped outer corners; no resampling or loose transparent fringe.
    if horizontal != 'middle' and vertical != 'middle':
        x = 0 if horizontal == 'left' else 71
        y = 0 if vertical == 'top' else 71
        im.putpixel((x, y), (0, 0, 0, 0))
    return im


def refined_soil(variant):
    """Three deliberately authored sediment arrangements, no RNG or noise."""
    im = Image.new('RGBA', (72, 72), P['earth']); d = ImageDraw.Draw(im)
    lenses = [
        [[(7,25),(19,22),(40,22),(46,25),(39,28),(24,28),(18,30),(7,29)],
         [(26,49),(39,45),(58,45),(66,48),(60,51),(46,51),(38,54),(27,53)]],
        [[(10,17),(22,14),(40,15),(44,18),(36,21),(18,21),(11,23)],
         [(8,51),(23,47),(36,48),(42,51),(35,54),(18,55),(9,54)],
         [(43,32),(54,30),(64,32),(61,35),(48,36)]],
        [[(7,35),(17,31),(32,31),(39,34),(58,34),(65,37),(56,40),
          (38,39),(30,36),(16,37),(9,39)],
         [(31,59),(42,55),(56,56),(62,59),(53,62),(37,62)]],
    ][variant]
    for pts in lenses:
        poly(d,pts,'clay_light')
        # A narrow, broken lower boundary, not a polygon-wide black outline.
        low=max(y for x,y in pts);left=min(x for x,y in pts)
        line(d,[(left+2,low+1),(left+10,low+1),(left+15,low-1)],'soil_band')
    strata = [
        [[(8,39),(18,38),(29,40),(37,39)],[(40,12),(51,11),(60,13)]],
        [[(9,34),(18,34),(22,31),(32,32)],[(40,61),(50,59),(63,59)]],
        [[(12,15),(22,14),(29,16)],[(44,47),(54,45),(64,46)]],
    ][variant]
    for points in strata:
        line(d,points,'soil_band')
        line(d,[(x,y-1) for x,y in points[1:]],'clay_light')
    minerals=[[(44,35,13),(17,58,7)],[(18,27,12),(53,49,8)],[(11,50,10),(49,19,7)]][variant]
    for x,y,w in minerals:
        poly(d,[(x,y+3),(x+3,y),(x+w-3,y),(x+w,y+3),(x+w-1,y+6),
                (x+4,y+7),(x,y+5)],'earth_shade')
        poly(d,[(x+1,y+3),(x+4,y+1),(x+w-4,y+1),(x+w-2,y+3),
                (x+w-5,y+4),(x+2,y+4)],'soil_lit')
        line(d,[(x+3,y+5),(x+w-2,y+4)],'soil_band')
    return im


def terrain(horizontal, vertical, variant=0):
    # Keep the old interface literally intact. All sculpting happens inside it.
    old=terrain_base(horizontal,vertical)
    im=refined_soil(variant); d=ImageDraw.Draw(im)
    if vertical=='top':
        # Dense turf / moist root band / warm exposed soil are three readable layers.
        rect(d,(0,0,71,3),'green_light')
        rect(d,(0,4,71,8),'green')
        rect(d,(0,9,71,12),'green_shade')
        rect(d,(0,13,71,13),'green_dark')
        line(d,[(0,14),(71,14)],'earth_dark',2)
        # Root pockets taper into the original narrow seam bed. A straight deep
        # band would expose the preserved 2 px border as regular vertical bars.
        poly(d,[(3,16),(9,16),(12,18),(23,17),(28,20),(40,18),(46,21),
                (56,18),(64,17),(68,16),(63,21),(54,23),(43,22),(32,24),
                (21,21),(12,22),(7,19)],'soil_deep')
        poly(d,[(6,21),(13,21),(22,23),(31,22),(38,25),(50,23),(62,22),
                (67,20),(64,25),(55,27),(44,26),(30,28),(17,25),(9,24)],'soil_band')
        tufts=[[(7,3),(19,0),(31,2),(46,0),(59,3)],
               [(5,1),(17,4),(28,0),(42,3),(56,1),(66,3)],
               [(9,4),(23,1),(36,3),(49,0),(63,2)]][variant]
        for x,shift in tufts:
            # Broad 2–5 px clusters broken by narrow upright blades.
            poly(d,[(x-4,12),(x-3,7),(x-4,3+shift),(x-1,6),
                    (x+1,11),(x+4,8),(x+7,6+shift),(x+5,12),
                    (x+3,15),(x-2,15)],'leaf_outline')
            poly(d,[(x-3,8),(x-3,5+shift),(x-1,8),(x+1,13),
                    (x+3,11),(x+5,9),(x+3,13),(x-1,13)],'leaf_mid')
            line(d,[(x-2,6+shift),(x-1,9)],'leaf_light')
            line(d,[(x+3,11),(x+5,9)],'green_tip')
            poly(d,[(x-2,15),(x+4,15),(x+3,18),(x,19),(x-2,17)],'green_dark')
            line(d,[(x+1,20),(x+1,25),(x+4,28),(x+4,31)],'earth_shade')
            line(d,[(x+2,26),(x+6,25)],'root')
        for x in [13+variant,38-variant,58]:
            line(d,[(x,3),(x+4,2),(x+6,3)],'leaf_tip')
            rect(d,(x+1,5,x+3,6),'leaf_light')
    # Retain the existing outer wall / bottom silhouette, including its anchor.
    if horizontal=='left': im.paste(old.crop((0,0,8,72)),(0,0))
    if horizontal=='right':im.paste(old.crop((63,0,72,72)),(63,0))
    if vertical=='bottom':im.paste(old.crop((0,64,72,72)),(0,64))
    for box in [(0,0,2,72),(70,0,72,72),(0,0,72,2),(0,70,72,72)]:
        im.paste(old.crop(box),box[:2])
    return im


def floor(which):
    im = rgba(); d = ImageDraw.Draw(im)
    rect(d, (0, 0, 71, 1), 'wood_tip')
    rect(d, (0, 2, 71, 7), 'wood_light')
    rect(d, (0, 8, 71, 10), 'wood_dark')
    rect(d, (0, 11, 71, 20), 'wood')
    rect(d, (0, 21, 71, 23), 'wood_shade')
    rect(d, (0, 24, 71, 25), 'outline')
    for x in [12, 38, 62]:
        line(d, [(x, 2), (x-1, 5), (x, 7)], 'wood_shade')
        line(d, [(x+2, 3), (x+2, 6)], 'wood_tip')
        rect(d, (x+2, 13, x+4, 14), 'wood_light')
    line(d, [(5, 16), (17, 15), (26, 17), (31, 16)], 'wood_shade')
    line(d, [(44, 18), (52, 16), (62, 17), (66, 16)], 'wood_light')
    if which != 'middle':
        x = 0 if which == 'left' else 69
        rect(d, (x, 0, x+2, 25), 'outline')
        rect(d, (x+1, 2, x+1, 21), 'wood_shade')
        x = 7 if which == 'left' else 61
        # Two narrow lashings, avoiding ornate NSO carved cornice motifs.
        for xx in [x, x+4]:
            rect(d, (xx, 3, xx+1, 22), 'rope')
            rect(d, (xx, 23, xx+1, 24), 'wood_shade')
    return im


def post(head=False):
    im = rgba(); d = ImageDraw.Draw(im)
    rect(d, (26, 0, 45, 71), 'outline')
    rect(d, (28, 0, 43, 71), 'wood_shade')
    rect(d, (29, 0, 33, 71), 'wood_light')
    rect(d, (34, 0, 39, 71), 'wood')
    line(d, [(31, 9), (30, 15), (31, 24), (31, 32)], 'wood_tip')
    line(d, [(38, 39), (36, 45), (36, 51), (38, 56), (39, 64)], 'wood_dark')
    line(d, [(33, 42), (32, 50), (34, 57)], 'wood_light')
    if head:
        poly(d, [(4, 4), (11, 2), (34, 30), (31, 40), (6, 14)], 'outline')
        poly(d, [(8, 5), (11, 5), (31, 30), (30, 34), (9, 12)], 'wood')
        line(d, [(10, 6), (29, 29)], 'wood_light', 2)
        poly(d, [(60, 2), (67, 4), (65, 14), (40, 40), (37, 30)], 'outline')
        poly(d, [(60, 5), (63, 6), (61, 12), (41, 34), (40, 29)], 'wood_shade')
        line(d, [(60, 6), (41, 28)], 'wood', 2)
        rect(d, (3, 0, 68, 8), 'outline')
        rect(d, (5, 0, 66, 2), 'wood_light')
        rect(d, (5, 3, 66, 6), 'wood')
        rect(d, (23, 9, 48, 12), 'wood_dark')
        rect(d, (24, 13, 47, 15), 'rope')
        line(d, [(25, 15), (45, 15)], 'wood_tip')
    return im


def leaf(d, x, y, ex, ey, shade='green', width=4):
    dx, dy = ex-x, ey-y
    length = math.hypot(dx, dy)
    nx, ny = -dy/length*width, dx/length*width
    pts = [(x, y), (round(x+dx*.32+nx*.8), round(y+dy*.32+ny*.8)),
           (round(x+dx*.64+nx*.85), round(y+dy*.64+ny*.85)), (ex, ey),
           (round(x+dx*.57-nx*.7), round(y+dy*.57-ny*.7)),
           (round(x+dx*.3-nx*.5), round(y+dy*.3-ny*.5))]
    poly(d, pts, 'leaf_outline')
    pts = [(x+round(dx*.17), y+round(dy*.17)),
           (round(x+dx*.40+nx*.55), round(y+dy*.40+ny*.55)),
           (round(x+dx*.66+nx*.55), round(y+dy*.66+ny*.55)),
           (ex, ey), (round(x+dx*.52-nx*.35), round(y+dy*.52-ny*.35))]
    shade={'green':'leaf_mid','green_shade':'leaf_shade','bamboo_shade':'leaf_shade'}.get(shade,shade)
    poly(d, pts, shade)
    line(d, [(round(x+dx*.28), round(y+dy*.28)),
             (round(x+dx*.62), round(y+dy*.62))], 'leaf_light')


def bamboo():
    im = rgba((144, 216));d=ImageDraw.Draw(im)
    # Three culms, narrow stepped silhouettes; nodes and branches are drawn explicitly.
    for x, top, w in [(91, 57, 10), (47, 24, 11), (68, 5, 12)]:
        poly(d, [(x, 212), (x-3, top+5), (x-1, top), (x+w-3, top), (x+w, 212)], 'culm_dark')
        poly(d, [(x+2, 211), (x-1, top+5), (x+1, top+2), (x+w-5, top+2), (x+w-2, 211)], 'culm')
        line(d, [(x+1, top+7), (x+4, 210)], 'culm_light', 2)
        line(d, [(x+w-4, top+9), (x+w-2, 210)], 'culm_shade', 2)
        for y in range(top+24, 202, 30):
            rect(d, (x-1, y, x+w, y+3), 'culm_dark')
            rect(d, (x, y-1, x+w-2, y), 'culm_light')
            line(d, [(x+2, y+4), (x+4, y+10)], 'culm_shade')
    fans = [(65, 33, -1), (71, 62, 1), (46, 89, -1), (69, 115, 1),
            (91, 143, 1), (49, 159, -1), (72, 187, 1),
            (93, 83, 1), (48, 119, -1)]
    for x,y,side in fans:
        line(d, [(x,y+7),(x+side*13,y-3),(x+side*29,y-7)], 'culm_dark', 2)
        for k,(base,dx,dy) in enumerate([(5,8,-23),(13,23,-24),(23,39,-12),
                                        (24,39,6),(14,26,17),(6,10,18),
                                        (17,33,-3),(11,19,9)]):
            leaf(d,x+side*base,y-round(base/4),x+side*dx,y+dy,
                 'green' if k%3 else 'green_shade',5)
    # Compact base sheath; keep the route clear, no magical ornamentation.
    for x,ex in [(46,33),(58,48),(77,88),(91,105)]:
        leaf(d,x,213,ex,194,'bamboo_shade',3)
    return im


def grass():
    im=rgba((72,48));d=ImageDraw.Draw(im)
    for x,ex,y in [(14,4,22),(23,15,12),(27,29,4),(33,45,8),(42,57,17),
                   (49,67,26),(22,8,31),(37,37,16),(43,53,29)]:
        leaf(d,x,45,ex,y,'green' if ex%2 else 'green_shade',4)
    for x,ex,y in [(21,6,30),(29,17,19),(39,49,16),(46,64,31)]:
        leaf(d,x,45,ex,y,'leaf_light',3)
    for x in [16,28,42,53]:
        poly(d,[(x-4,43),(x,39),(x+5,43),(x+6,45),(x-3,45)],'leaf_outline')
        line(d,[(x-2,42),(x+2,42)],'leaf_mid')
    return im


def rock():
    im=rgba();d=ImageDraw.Draw(im)
    poly(d,[(8,60),(5,54),(9,41),(19,31),(38,28),(54,34),(65,48),(64,59),(52,64),(20,65)],'outline')
    poly(d,[(8,52),(12,42),(22,33),(38,31),(53,36),(60,48),(49,54),(22,58)],'stone')
    poly(d,[(12,42),(22,33),(37,31),(43,36),(29,43),(13,47)],'stone_light')
    poly(d,[(24,34),(37,32),(40,34),(29,38),(19,40)],'stone_tip')
    poly(d,[(43,36),(54,38),(62,49),(60,58),(48,61),(49,52)],'stone_dark')
    poly(d,[(8,54),(22,58),(49,54),(48,61),(21,62),(10,59)],'stone_shade')
    poly(d,[(10,59),(24,61),(46,60),(59,57),(59,61),(51,63),(21,64),(12,62)],'stone_deep')
    poly(d,[(14,43),(24,35),(35,34),(31,37),(25,39),(20,43)],'stone_tip')
    line(d,[(41,35),(36,43),(39,48),(36,53)],'stone_dark')
    line(d,[(28,48),(20,50),(17,54)],'stone_light')
    # Small moss patches integrate the stone with the Forest family.
    poly(d,[(11,58),(16,56),(22,58),(20,61),(12,61)],'leaf_shade')
    line(d,[(12,57),(16,57)],'leaf_light')
    poly(d,[(42,57),(45,55),(49,56),(50,59),(44,60)],'leaf_shade')
    return im


def make_tiles():
    out={}
    for y,v in enumerate(['top','middle','bottom']):
        for x,h in enumerate(['left','middle','right']):
            out[f'earth_{v}_{h}']=terrain(h,v)
    out.update({f'wood_floor_{p}':floor(p) for p in ['left','middle','right']})
    out.update(wood_post_head=post(True),wood_post_repeat=post(),bamboo_cluster=bamboo(),grass_clump=grass(),small_rock=rock())
    for role in ['top','middle']:
        for variant in [1,2]:
            out[f'earth_{role}_middle_v{variant+1}']=terrain('middle',role,variant)
    return out


# Authored sequences, rather than randomized texture placement.
TOP_SEQUENCE=(0,2,1,0,1,2,2,0,1,2,0,1,1,0,2,1,0,2)
FILL_SEQUENCE=(1,0,2,0,1,2,2,1,0,2,1,0,0,1,2,0,2,1,2,0,1,1,2)


def earth_name(v,h,x,y):
    base=f'earth_{v}_{h}'
    if h!='middle' or v=='bottom':return base
    seq=TOP_SEQUENCE if v=='top' else FILL_SEQUENCE
    n=seq[(x if v=='top' else x+7*y)%len(seq)]
    return base+(f'_v{n+1}' if n else '')


def read_actor():
    """Recompose approved H01/P00 from its atlas metadata; no edits or scaling."""
    folder=ROOT/'art/characters/player/vo-phuc'
    meta=json.loads((folder/'atlas.json').read_text())
    pose=meta['poses'][0]
    x,y,w,h=pose['body_rect']
    with Image.open(folder/meta['body_atlas']) as src:
        im=src.convert('RGBA').crop((x,y,x+w,y+h))
    head_file=ROOT/'art/characters/player/heads/h01-idle.png'
    with Image.open(head_file) as head:
        im.alpha_composite(head.convert('RGBA'),tuple(pose['heads']['h01']['xy']))
    if pose['front_rect']:
        x,y,w,h=pose['front_rect']
        with Image.open(folder/meta['front_atlas']) as src:
            im.alpha_composite(src.convert('RGBA').crop((x,y,x+w,y+h)))
    return im,meta['root']


def compose(tiles):
    im=Image.new('RGBA',(1296,648),BG)
    # All environment geometry below is integer translation of exported modules.
    def put(name,x,y): im.alpha_composite(tiles[name],(x,y))
    put('bamboo_cluster',94,220)
    put('bamboo_cluster',1100,76)
    for x in [5*72,12*72]:
        put('wood_post_head',x,216+18)
        put('wood_post_repeat',x,306)
        put('wood_post_repeat',x,378)
    for x in range(5,13):
        put('wood_floor_'+('left' if x==5 else 'right' if x==12 else 'middle'),x*72,216)
    # Two solid terraces. At the concave step junction, quiet fill meets the wall;
    # dedicated inner-corner modules remain outside this nine-piece brief.
    for y in range(6,9):
        for x in range(18):
            v='top' if y==6 and x<15 else 'bottom' if y==8 else 'middle'
            h='left' if x==0 else 'right' if x==17 else 'middle'
            put(earth_name(v,h,x,y),x*72,y*72)
    for y in range(4,6):
        for x in range(15,18):
            v='top' if y==4 else 'middle';h='left' if x==15 else 'right' if x==17 else 'middle'
            put(earth_name(v,h,x,y),x*72,y*72)
    for x,y in [(245,388),(370,388),(965,388),(1160,244)]:put('grass_clump',x,y)
    put('small_rock',1000,370)
    actor,anchor=read_actor()
    im.alpha_composite(actor,(752-anchor[0],435-anchor[1]))
    return im,actor


def font(size):
    for path in ['/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf','/usr/share/fonts/dejavu-sans-fonts/DejaVuSans.ttf']:
        if Path(path).exists():return ImageFont.truetype(path,size)
    return ImageFont.truetype('DejaVuSans.ttf',size)


def checker(size):
    im=Image.new('RGBA',size,'#304047');d=ImageDraw.Draw(im)
    for y in range(0,size[1],12):
        for x in range(0,size[0],12):
            if (x//12+y//12)%2: d.rectangle((x,y,x+11,y+11),fill='#35464b')
    return im


def board(tiles):
    im=Image.new('RGBA',(1296,1200),PANEL);d=ImageDraw.Draw(im)
    d.text((32,20),'HUYỀN LỘ / FOREST KIT 01',font=font(29),fill=INK)
    d.text((32,61),'Vân Khê Thôn · refinement 02 · Pillow · PREVIEW / CHƯA DUYỆT',font=font(17),fill=MUTED)
    d.text((32,101),'ĐẤT CỎ / 9 MODULE · 72×72 native · hiển thị 2× nearest',font=font(18),fill=INK)
    for i,(name,tile) in enumerate(list(tiles.items())[:9]):
        x,y=32+i%3*166,140+i//3*192
        bg=checker((144,144));bg.alpha_composite(tile.resize((144,144),Image.Resampling.NEAREST));im.alpha_composite(bg,(x,y))
        d.text((x,y+150),name.replace('earth_',''),font=font(13),fill=MUTED)
    d.text((565,101),'GỖ MỘC / 5 MODULE · 72×72 native',font=font(18),fill=INK)
    for i,name in enumerate(list(tiles)[9:14]):
        x,y=565+i%3*226,140+i//3*192
        bg=checker((144,144));bg.alpha_composite(tiles[name].resize((144,144),Image.Resampling.NEAREST));im.alpha_composite(bg,(x,y))
        d.text((x,y+150),name.replace('wood_',''),font=font(13),fill=MUTED)
    d.text((565,536),'TRÚC / CỎ / ĐÁ · hiển thị đúng 1× native',font=font(18),fill=INK)
    for name,x,y in [('bamboo_cluster',575,575),('grass_clump',791,714),('small_rock',980,690)]:
        bg=checker(tiles[name].size);bg.alpha_composite(tiles[name]);im.alpha_composite(bg,(x,y))
        d.text((x,y+tiles[name].height+9),name,font=font(14),fill=MUTED)
    d.text((32,755),'BẢNG MÀU / ấm, dịu · sáng trên trái',font=font(18),fill=INK)
    for i,(name,c) in enumerate(P.items()):
        x,y=32+i%14*37,796+i//14*37;d.rectangle((x,y,x+29,y+27),fill=c)
    d.text((32,917),'4 BIẾN THỂ ĐẤT / giữ nguyên mép nối 2 px của bản trước',font=font(19),fill=INK)
    for i,name in enumerate(n for n in tiles if '_v' in n):
        x,y=32+i*300,956
        bg=checker((144,144));bg.alpha_composite(tiles[name].resize((144,144),Image.Resampling.NEAREST))
        im.alpha_composite(bg,(x,y));d.text((x,y+150),name.replace('earth_',''),font=font(16),fill=MUTED)
    d.text((32,1165),'Ô72 / PPU96 / 0,75u là mẫu thử. Gỗ, anchor và hình nhân vật giữ nguyên.',font=font(16),fill=MUTED)
    return im


def seam_board(t):
    im=Image.new('RGBA',(1296,900),PANEL);d=ImageDraw.Draw(im)
    d.text((28,20),'FOREST KIT 01 / KIỂM GHÉP MODULE',font=font(27),fill=INK)
    d.text((28,62),'1× native · không grid che đường nối · chỉ ghép PNG, không vẽ đè sửa seam',font=font(17),fill=MUTED)
    def block(x0,y0,w,h):
        for y in range(h):
            for x in range(w):
                a='left' if x==0 else 'right' if x==w-1 else 'middle'
                b='top' if y==0 else 'bottom' if y==h-1 else 'middle'
                im.alpha_composite(t[earth_name(b,a,x,y)],(x0+x*72,y0+y*72))
    block(28,114,12,5)
    block(928,114,4,3)
    d.text((928,347),'Khối nhỏ 4×3',font=font(17),fill=MUTED)
    d.text((28,496),'Sàn 12 ô / đầu cột + thân cột nối dọc',font=font(18),fill=INK)
    for x in [2,9]:
        im.alpha_composite(t['wood_post_head'],(28+x*72,544))
        for y in [616,688,760]:im.alpha_composite(t['wood_post_repeat'],(28+x*72,y))
    for x in range(12):
        n='left' if x==0 else 'right' if x==11 else 'middle'
        im.alpha_composite(t[f'wood_floor_{n}'],(28+x*72,526))
    d.text((928,500),'CHI TIẾT GHÉP 3×',font=font(17),fill=INK)
    for i,(a,b) in enumerate([('earth_top_middle_v2','earth_top_middle_v3'),('earth_middle_middle_v3','earth_middle_middle'),('wood_floor_middle','wood_floor_middle')]):
        pair=rgba((144,72));pair.alpha_composite(t[a]);pair.alpha_composite(t[b],(72,0))
        crop=pair.crop((56,0,88,64)).resize((96,192),Image.Resampling.NEAREST)
        im.alpha_composite(crop,(928+i*112,548))
    d.text((28,861),'Trộn 3 mặt cỏ + 3 ruột đất theo thứ tự cố định; không noise / vẽ đè / collider.',font=font(16),fill=MUTED)
    return im


def scale_board(scene, tiles, actor):
    im=Image.new('RGBA',(1152,1040),PANEL);d=ImageDraw.Draw(im)
    im.alpha_composite(scene.crop((468,180,1044,540)).resize((1152,720),Image.Resampling.NEAREST))
    d.text((24,731),'Cảnh trên: crop2× nearest. Hai ô dưới: cùng asset / nhân vật ở native1×.',font=font(17),fill=INK)
    for x,bg,label in [(16,'#c6d0bb','NỀN SÁNG / 1×'),(584,'#263238','NỀN TỐI / 1×')]:
        d.rectangle((x,765,x+551,1023),fill=bg)
        d.text((x+12,773),label,font=font(17),fill=PANEL if x==16 else INK)
        im.alpha_composite(tiles['bamboo_cluster'],(x+14,792))
        im.alpha_composite(actor,(x+154,1005-164))
        im.alpha_composite(tiles['grass_clump'],(x+360,1005-45))
        im.alpha_composite(tiles['small_rock'],(x+450,1005-65))
        line(d,[(x+5,1006),(x+546,1006)],'#748475')
    return im


def comparison(scene):
    im=Image.new('RGBA',(1360,1464),PANEL);d=ImageDraw.Draw(im)
    d.text((32,16),'FOREST KIT 01 / TRƯỚC → SAU',font=font(28),fill=INK)
    d.text((32,56),'TRƯỚC / cùng camera, layout và Võ Phục H01/P00 · 1× native',font=font(18),fill=MUTED)
    with Image.open(KIT/'source/before-refinement.png') as before:
        im.alpha_composite(before.convert('RGBA'),(32,88))
    d.text((32,758),'SAU / thêm chiều sâu turf–đất, 4 biến thể; trúc/cỏ/đá rõ khối hơn',font=font(18),fill=INK)
    im.alpha_composite(scene,(32,790))
    return im


def validate(tiles, actor):
    expected_names={f'earth_{v}_{h}' for v in ['top','middle','bottom'] for h in ['left','middle','right']}
    expected_names|={f'wood_floor_{p}' for p in ['left','middle','right']}
    expected_names|={'wood_post_head','wood_post_repeat','bamboo_cluster','grass_clump','small_rock'}
    expected_names|={f'earth_{v}_middle_v{n}' for v in ['top','middle'] for n in [2,3]}
    assert set(tiles)==expected_names
    colors={tuple(bytes.fromhex(c[1:]))+(255,) for c in P.values()}|{(0,0,0,0)}
    for n,im in tiles.items():
        assert im.mode=='RGBA'
        expected=(144,216) if n=='bamboo_cluster' else (72,48) if n=='grass_clump' else (72,72)
        assert im.size==expected,(n,im.size)
        assert set(im.getchannel('A').getdata())<={0,255},n
        assert len(im.getcolors(10000))<=len(P)+1,n
        assert set(im.getdata())<=colors,n
    baseline=json.loads((KIT/'source/baseline.json').read_text())
    assert sha(KIT/'source/before-refinement.png')==baseline['preview_sha256']
    preserved_edges=0
    for n,im in tiles.items():
        if n.startswith('earth_'):
            old=baseline['tiles'][n.split('_v')[0]]
            boxes={'left':(0,0,2,72),'right':(70,0,72,72),'top':(0,0,72,2),'bottom':(0,70,72,72)}
            for side,box in boxes.items():
                assert hashlib.sha256(im.crop(box).tobytes()).hexdigest()==old['edges'][side],(n,side,'old edge changed')
                preserved_edges+=1
        if n.startswith('wood_'):
            # Independent byte-level regression against the reviewed first kit.
            import io
            encoded=io.BytesIO();im.save(encoded,format='PNG')
            assert hashlib.sha256(encoded.getvalue()).hexdigest()==baseline['tiles'][n]['sha256'],n
    def choices(v,h):
        base=f'earth_{v}_{h}'
        return [base,base+'_v2',base+'_v3'] if h=='middle' and v in ['top','middle'] else [base]
    # Exact edge equality on every legal horizontal and vertical tile interface.
    joins=0
    for v in ['top','middle','bottom']:
        for a,b in [('left','middle'),('middle','middle'),('middle','right')]:
            for left in choices(v,a):
                for right in choices(v,b):
                    assert tiles[left].crop((71,0,72,72)).tobytes()==tiles[right].crop((0,0,1,72)).tobytes(),(left,right)
                    joins+=1
    for h in ['left','middle','right']:
        for a,b in [('top','middle'),('middle','middle'),('middle','bottom')]:
            for above in choices(a,h):
                for below in choices(b,h):
                    assert tiles[above].crop((0,71,72,72)).tobytes()==tiles[below].crop((0,0,72,1)).tobytes(),(above,below)
                    joins+=1
    for a,b in [('left','middle'),('middle','middle'),('middle','right')]:
        assert tiles[f'wood_floor_{a}'].crop((71,0,72,72)).tobytes()==tiles[f'wood_floor_{b}'].crop((0,0,1,72)).tobytes()
        joins+=1
    for a,b in [('wood_post_head','wood_post_repeat'),('wood_post_repeat','wood_post_repeat')]:
        assert tiles[a].crop((0,71,72,72)).tobytes()==tiles[b].crop((0,0,72,1)).tobytes()
        joins+=1
    # No gaps in the interior of solid rectangular composites.
    for width,height in [(3,3),(12,5)]:
        block=rgba((width*72,height*72))
        for y in range(height):
            for x in range(width):
                h='left' if x==0 else 'right' if x==width-1 else 'middle'
                v='top' if y==0 else 'bottom' if y==height-1 else 'middle'
                block.alpha_composite(tiles[earth_name(v,h,x,y)],(x*72,y*72))
        assert block.getchannel('A').crop((2,2,block.width-2,block.height-2)).getextrema()==(255,255)
    # Actor remains a native atlas composition; no resize. Fit under floor.
    box=actor.getbbox();assert box and box[3]-box[1]<190
    assert 435-164+box[1]>216+26
    # Variants must actually change artwork while retaining the same entire edge strips.
    for v in ['top','middle']:
        family=[tiles[n].tobytes() for n in choices(v,'middle')]
        assert len(set(family))==3,v
    assert tiles['bamboo_cluster'].getbbox()[3]<=214
    assert tiles['grass_clump'].getbbox()[3]==46
    assert tiles['small_rock'].getbbox()[3]==66
    return {'module_count':len(tiles),'exact_edge_pairs':joins,'baseline_edge_strips_preserved':preserved_edges,
            'wood_png_byte_hashes_preserved':5,'new_variants':4,
            'solid_blocks_without_internal_alpha_holes':[[3,3],[12,5]],
            'alpha':'binary 0/255','raster':'integer Pillow primitives; no blur/resampling in tiles',
            'actor_canvas':list(actor.size),'actor_bbox':list(box),'actor_visible_height_px':box[3]-box[1],
            'native_tile_px':72,'ppu_probe':96,'cell_world_probe':0.75,
            'human_review':'pending; style/readability and traversal require approval / Unity playtest'}


def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--verify',action='store_true');args=parser.parse_args()
    tiles=make_tiles();scene,actor=compose(tiles);checks=validate(tiles,actor)
    # Check actual composited pixels against both the approved native actor and
    # the previous scene, not merely its reported width/anchor.
    actor_pixels=0
    with Image.open(KIT/'source/before-refinement.png') as before:
        before=before.convert('RGBA')
        for y in range(actor.height):
            for x in range(actor.width):
                pixel=actor.getpixel((x,y))
                if pixel[3]==255:
                    point=(752-96+x,435-164+y)
                    assert scene.getpixel(point)==before.getpixel(point)==pixel,('actor',point)
                    actor_pixels+=1
    checks['native_actor_pixels_preserved_in_scene']=actor_pixels
    outputs={f'tiles/{n}.png':im for n,im in tiles.items()}
    outputs.update({'review/forest-kit-01-sheet.png':board(tiles),'review/forest-kit-01-map-preview.png':scene,
                    'review/forest-kit-01-seams.png':seam_board(tiles),
                    'review/forest-kit-01-character-scale.png':scale_board(scene,tiles,actor),
                    'review/forest-kit-01-before-after.png':comparison(scene)})
    for name,im in outputs.items():
        path=KIT/name
        if args.verify:
            with Image.open(path) as saved:
                saved.load();assert saved.mode==im.mode and saved.size==im.size and saved.tobytes()==im.tobytes(),name
        else:
            path.parent.mkdir(exist_ok=True,parents=True);im.save(path)
    inputs=['art/characters/player/vo-phuc/atlas.json','art/characters/player/vo-phuc/body-atlas.png',
            'art/characters/player/heads/h01-idle.png']
    record={'revision':2,'status':'preview-unapproved','authoring':'Original authored pixel polygons and lines in Python/Pillow; no AI; no NSO pixels used',
            'cell':72,'ppu_probe':96,'anchor_notes':{'terrain':'module top at row 0','wood_floor':'surface row 0, underside row 25',
                'wood_post':'head below floor by 18 px; repeat every 72 px','actor':'approved H01/P00, root (96,164), native 1:1'},
            'lighting_proposal':'soft upper-left; this kit only, not a new global art standard',
            'palette':P,'modules':{n:{'file':f'tiles/{n}.png','size':list(im.size)} for n,im in tiles.items()},
            'variant_sequences':{'top':TOP_SEQUENCE,'fill':FILL_SEQUENCE,'policy':'authored deterministic sequences, no RNG'},
            'baseline':{'file':'source/before-refinement.png','sha256':sha(KIT/'source/before-refinement.png'),
                        'contract':'source/baseline.json','contract_sha256':sha(KIT/'source/baseline.json')},
            'reference_inputs_read_only':{p:sha(ROOT/p) for p in inputs},'checks':checks,
            'outputs':{n:{'size':list(im.size),'sha256':sha(KIT/n)} for n,im in outputs.items()}}
    path=KIT/'source/metadata.json';text=json.dumps(record,ensure_ascii=False,indent=2)+'\n'
    if args.verify:assert path.read_text()==text,'metadata'
    else:path.write_text(text)
    print(f"{'PASS' if args.verify else 'BUILT'} {len(tiles)} modules, 5 review PNG; {checks['exact_edge_pairs']} exact joins; actor {checks['actor_visible_height_px']} px; binary alpha")


if __name__=='__main__':main()
