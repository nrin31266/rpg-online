"""Approved Ancient raster recipes, consolidated without changing drawing order.

Retains the structural primitives/finishing used by Final Polish03, its exact
23 authored geological masses, 16 faults, three background layers and six decor
modules. One logical pixel expands to 3px nearest-neighbour. Frozen layout masks
own coverage; visuals never create collision. No NSO bitmap, panorama input,
random noise or rejected Terrain Correction recipe is used.
"""
import importlib.util, math
from pathlib import Path
from PIL import Image, ImageDraw, ImageChops
ROOT=Path(__file__).resolve().parents[3]
spec=importlib.util.spec_from_file_location('map07_pixel',ROOT/'art-source/maps/van-khe-thon/draw.py')
base=importlib.util.module_from_spec(spec);spec.loader.exec_module(base)
Pixel=base.Pixel


# Shared native drawing and support lips

BASE_PALETTE = dict(ink='#303f45', deep='#3c5056', shade='#50666b', body='#697d7b', light='#9ca88f', tip='#c1bda1', worn='#7d8c86', moss='#526b56', mosslit='#7a8b64', soil='#796f60', copper='#8f896b', jade='#5f7e73')

def base_poly(q, points, c):
    q.poly(points, BASE_PALETTE.get(c, c))

def base_line(q, points, c, w=1):
    q.line(points, BASE_PALETTE.get(c, c), w)

def base_motif(q, x, y, scale=1):
    path = [(0, 6), (10, 0), (23, 0), (31, 7), (31, 20), (22, 28), (11, 28), (5, 22), (5, 12), (11, 7), (22, 7), (25, 12), (25, 19), (20, 22), (14, 22), (11, 18)]
    ps = [(round(x + a * scale), round(y + b * scale)) for a, b in path]
    base_line(q, [(a + 1, b + 1) for a, b in ps], 'light', 2)
    base_line(q, ps, 'deep', 2)
    base_line(q, ps[3:8], 'jade', 1)

def base_foliage(kind):
    q = Pixel(288, 144)
    for j, (x, y) in enumerate([(8, 43), (23, 46), (41, 44), (60, 45), (79, 46)]):
        h = [10, 19, 14, 23, 12][(j + kind) % 5]
        base_poly(q, [(x - 5, y), (x - 2, y - h), (x + 3, y - h + 4), (x + 5, y), (x + 11, y - 7), (x + 7, y + 1)], 'moss')
        base_line(q, [(x - 1, y - 1), (x, y - h + 3)], 'mosslit')
    return q.export()

class WorldView:

    def __init__(self, rect):
        x, y, w, h = rect
        self.ox = x // 3 - 8
        self.oy = y // 3 - 8
        self.q = Pixel(w + 48, h + 48)

    def ps(self, p):
        return [(round(x - self.ox), round(y - self.oy)) for x, y in p]

    def poly(self, p, c):
        base_poly(self.q, self.ps(p), c)

    def line(self, p, c, w=1):
        base_line(self.q, self.ps(p), c, w)

    def export(self, rect):
        return self.q.export().crop((24, 24, rect[2] + 24, rect[3] + 24))

def base_caps(data, rect):
    x, y, w, h = rect
    out = Image.new('RGBA', (w, h))
    d = ImageDraw.Draw(out)
    for i, s in enumerate(data['layout']['surfaces']):
        a, b = s['x_span_px']
        yy = s['y_px']
        a -= x
        b -= x
        yy -= y
        if b < 0 or a >= w:
            continue
        d.rectangle((a, yy, b - 1, yy + 5), fill=BASE_PALETTE['ink'])
        d.rectangle((a, yy + 6, b - 1, yy + 17), fill=BASE_PALETTE['light'])
        d.rectangle((a, yy + 18, b - 1, yy + 32), fill=BASE_PALETTE['shade'])
        d.rectangle((a, yy + 33, b - 1, yy + 44), fill=BASE_PALETTE['deep'])
        for wx in range((x + a) // 357 * 357, x + b, 357):
            xx = wx - x
            yy2 = yy + 6
            if xx >= a + 6 and xx + 111 < b - 6:
                d.rectangle((xx, yy2, xx + 84 + i % 3 * 12 - 1, yy2 + 2), fill=BASE_PALETTE['tip'])
    return out


# Load-bearing stone primitives

STONE_PALETTE = dict(BASE_PALETTE, face='#7e8d87', half='#627774', bevel='#a6ae98', dark='#465c60', recess='#263b43', joint='#536a6b', bronze='#948e70')

def stone_poly(q, p, c):
    q.poly(p, STONE_PALETTE.get(c, c))

def stone_line(q, p, c, w=1):
    q.line(p, STONE_PALETTE.get(c, c), w)

def stone_rect(q, b, c):
    q.rect(b, STONE_PALETTE.get(c, c))

def stone_slab(q, b, k=0):
    """Large dressed face: narrow mortar, uneven bevel, no black button outline."""
    x, y, xx, yy = b
    stone_poly(q, [(x, y + 2), (x + 3, y), (xx - 2, y), (xx, y + 3), (xx - 1, yy - 1), (x + 1, yy)], 'joint')
    stone_poly(q, [(x + 1, y + 3), (x + 4, y + 1), (xx - 3, y + 1), (xx - 2, yy - 3), (x + 2, yy - 2)], ['face', 'body', 'worn', 'half'][k % 4])
    stone_poly(q, [(x + 1, y + 3), (x + 4, y + 1), (xx - 3, y + 1), (xx - 6, y + 3), (x + 6, y + 4), (x + 2, yy - 5)], 'light')
    stone_poly(q, [(xx - 3, y + 3), (xx - 1, y + 4), (xx - 1, yy - 1), (x + 2, yy), (x + 6, yy - 3), (xx - 4, yy - 4)], 'shade')
    if k % 5 == 1 and xx - x > 27:
        stone_poly(q, [(x + 8, y + 9), (x + 20, y + 6), (x + 29, y + 11), (xx - 10, y + 9), (xx - 8, y + 14), (x + 19, y + 14)], 'worn')
        stone_line(q, [(x + 9, y + 8), (x + 20, y + 6), (x + 28, y + 9)], 'light')
    if k % 7 == 3:
        stone_line(q, [(xx - 11, y + 2), (xx - 15, y + 10), (xx - 12, y + 15), (xx - 19, y + 23)], 'deep')
        stone_line(q, [(xx - 10, y + 2), (xx - 14, y + 10), (xx - 11, y + 15)], 'worn')

def stone_shaft(kind):
    """ONE continuous structural shaft, not stacked decorated drum modules."""
    q = Pixel(288, 1104)
    w, h = (96, 368)
    for b, k in [((0, 350, 95, 367), 1), ((6, 336, 89, 350), 0), ((14, 319, 81, 336), 2), ((19, 303, 76, 320), 0)]:
        stone_slab(q, b, k)
    top = 35 if kind != 'broken' else 144
    outline = [(24, top), (69, top), (73, top + 5), (76, 297), (70, 307), (21, 307), (18, 298), (21, top + 9)]
    if kind == 'broken':
        outline = [(24, 151), (33, 138), (44, 148), (54, 133), (68, 144), (73, 165), (76, 297), (70, 307), (21, 307), (18, 298), (21, 167)]
    stone_poly(q, outline, 'ink')
    stone_poly(q, [(24, top + 8), (64, top + 7), (68, 300), (24, 303), (21, 295)], 'body')
    stone_poly(q, [(24, top + 8), (33, top + 8), (31, 286), (26, 301), (22, 294)], 'light')
    stone_poly(q, [(34, top + 8), (52, top + 8), (55, 296), (33, 300)], 'face')
    stone_poly(q, [(57, top + 8), (66, top + 7), (70, 295), (63, 301), (55, 299)], 'half')
    stone_poly(q, [(67, top + 6), (71, top + 5), (74, 297), (70, 303), (66, 302)], 'deep')
    for x, y, yy in [(36, top + 25, 265), (55, top + 17, 281)]:
        stone_line(q, [(x, y), (x - 1, yy - 12), (x + 1, yy)], 'shade')
        stone_line(q, [(x + 2, y + 2), (x + 1, yy - 15)], 'worn')
    for x, y, ww, hh in [(30, 89, 8, 19), (44, 189, 13, 6), (58, 253, 6, 14)]:
        if y < top + 15:
            continue
        stone_poly(q, [(x, y), (x + ww, y - 2), (x + ww - 2, y + hh), (x + 2, y + hh + 3)], 'worn')
        stone_line(q, [(x, y), (x + ww - 1, y - 2)], 'light')
        stone_line(q, [(x + 2, y + hh + 3), (x + ww - 3, y + hh)], 'shade')
    if kind in ['weathered', 'cracked']:
        stone_line(q, [(24, 205), (39, 207), (48, 206)], 'shade')
        stone_line(q, [(26, 209), (39, 210)], 'worn')
        stone_poly(q, [(67, 112), (70, 105), (72, 126), (70, 146), (67, 138)], 'ink')
    if kind in ['weathered', 'cracked', 'broken']:
        stone_poly(q, [(24, top + 31), (30, top + 28), (28, top + 87), (24, top + 98), (21, top + 89)], 'shade')
        stone_poly(q, [(57, 236), (62, 224), (67, 232), (67, 270), (61, 283), (56, 279)], 'worn')
        stone_line(q, [(58, 237), (63, 228), (65, 232)], 'light')
        stone_poly(q, [(26, 297), (35, 289), (42, 295), (56, 292), (65, 302), (69, 304), (24, 304)], 'moss')
    if kind in ['cracked', 'special']:
        stone_line(q, [(61, 73), (50, 92), (55, 110), (42, 128), (47, 146)], 'deep', 2)
        stone_line(q, [(62, 74), (52, 92), (57, 111)], 'worn')
        stone_line(q, [(50, 92), (39, 97), (34, 109)], 'shade')
    if kind == 'special':
        stone_slab(q, (19, 61, 76, 82), 2)
        base_motif(q, 32, 64, 0.7)
    if kind != 'broken':
        for b, k in [((17, 36, 78, 49), 1), ((11, 23, 84, 36), 0), ((3, 8, 92, 23), 2), ((0, 0, 95, 9), 0)]:
            stone_slab(q, b, k)
        stone_poly(q, [(9, 35), (22, 35), (26, 44), (20, 49), (16, 43)], 'shade')
        stone_poly(q, [(73, 35), (85, 35), (80, 43), (74, 49), (69, 45)], 'deep')
    else:
        stone_line(q, outline[:6], 'light', 2)
        stone_poly(q, [(33, 147), (42, 150), (49, 143), (63, 147), (66, 153), (39, 155)], 'worn')
    return q.export()

def stone_wall(kind=0):
    q = Pixel(720, 864)
    stone_poly(q, [(0, 0), (239, 0), (239, 287), (0, 287)], 'half')
    rows = [0, 24, 61, 91, 135, 158, 200, 230, 266, 288]
    widths = [[69, 44, 83, 62], [47, 96, 56, 72], [88, 51, 64, 92], [59, 76, 103, 41]]
    for row, (y, yy) in enumerate(zip(rows, rows[1:])):
        x = -[17, 39, 6, 28][(row + kind) % 4]
        j = 0
        while x < 240:
            w = widths[(row + kind) % 4][j % 4]
            stone_slab(q, (x, y, x + w, yy - 1), row * 3 + j + kind)
            x += w
            j += 1
    if kind:
        stone_poly(q, [(0, 0), (45, 0), (39, 13), (29, 10), (21, 26), (10, 20), (0, 32)], 'deep')
        stone_line(q, [(0, 33), (11, 22), (21, 28), (31, 13), (40, 15)], 'light')
        for x, y in [(20, 95), (156, 206)]:
            stone_poly(q, [(x, y), (x + 16, y - 5), (x + 31, y - 1), (x + 24, y + 5), (x + 5, y + 8)], 'moss')
    if kind == 2:
        stone_line(q, [(133, 35), (125, 51), (132, 66), (117, 91), (120, 109)], 'deep', 2)
        stone_poly(q, [(183, 145), (202, 141), (221, 149), (214, 157), (193, 156)], 'shade')
    return q.export()

def stone_ruined_wall():
    im = stone_wall(2)
    q = Pixel(720, 864)
    outline = [(0, 287), (0, 178), (15, 170), (20, 124), (46, 126), (52, 73), (91, 75), (103, 34), (133, 40), (147, 9), (178, 14), (188, 0), (224, 5), (239, 17), (239, 287)]
    stone_poly(q, outline, 'ink')
    mask = q.export().getchannel('A')
    im.putalpha(mask)
    z = Pixel(720, 864)
    stone_line(z, outline[1:-1], 'shade', 3)
    stone_line(z, [(x + 2, y + 3) for x, y in outline[1:-1]], 'light')
    edge = z.export()
    edge.putalpha(ImageChops.darker(edge.getchannel('A'), mask))
    im.alpha_composite(edge)
    return im

def stone_arch(kind=0):
    """Blind architectural recess: voussoirs, deep reveal, jambs and sill.
    No portal and no traversable hole: entirely background architecture.
    """
    q = Pixel(576, 816)
    cx, cy = (96, 91)
    outer, inner = (86, 61)
    arc = [(cx + round(inner * math.cos(math.pi - i * math.pi / 36)), cy - round(inner * math.sin(math.pi - i * math.pi / 36))) for i in range(37)]
    stone_poly(q, arc + [(157, 263), (35, 263)], 'recess')
    stone_poly(q, [(37, 94), (52, 106), (52, 251), (39, 263)], 'shade')
    stone_poly(q, [(52, 107), (63, 98), (136, 98), (145, 108), (145, 251), (52, 251)], '#30464c')
    for x in [63, 103]:
        stone_poly(q, [(x, 125), (x + 29, 125), (x + 29, 248), (x, 248)], '#3d5358')
        stone_line(q, [(x + 2, 129), (x + 2, 242)], '#566c6b')
        stone_line(q, [(x + 28, 133), (x + 28, 248)], '#263b43')
    stone_line(q, [(98, 116), (98, 252)], '#1f333c', 3)
    for i in range(11):
        a = math.pi - i * math.pi / 11
        b = math.pi - (i + 1) * math.pi / 11

        def pt(rad, t):
            return (cx + round(rad * math.cos(t)), cy - round(rad * math.sin(t)))
        ia, ib = (pt(inner, a), pt(inner, b))
        stone_poly(q, [ia, ib, (ib[0] + 10, ib[1] + 12), (ia[0] + 10, ia[1] + 12)], 'deep' if i > 4 else 'shade')
        aa = a - 0.012
        bb = b + 0.012
        ps = [pt(outer, aa), pt(outer, bb), pt(inner, bb), pt(inner, aa)]
        stone_poly(q, ps, 'joint')
        inset = [pt(outer - 2, aa - 0.01), pt(outer - 2, bb + 0.01), pt(inner + 2, bb + 0.01), pt(inner + 2, aa - 0.01)]
        stone_poly(q, inset, ['light', 'face', 'body', 'face'][i % 4])
        stone_line(q, [pt(outer - 2, aa - 0.01), pt(outer - 2, bb + 0.01)], 'bevel', 2)
        stone_line(q, [pt(inner + 1, bb), pt(inner + 1, aa)], 'shade', 2)
        if i in [2, 8]:
            a1 = pt(outer - 6, (aa + bb) / 2)
            a2 = pt(inner + 10, (aa + bb) / 2 + 0.035)
            stone_line(q, [a1, (a1[0] - 2, a1[1] + 8), a2], 'shade')
    for side, x in enumerate([9, 157]):
        for j, (y, yy) in enumerate([(91, 142), (142, 206), (206, 263)]):
            stone_slab(q, (x, y, x + 25, yy), j + side * 2 + kind)
        if side == 0:
            stone_line(q, [(35, 96), (35, 260)], 'bevel')
        else:
            stone_rect(q, (156, 94, 160, 262), 'deep')
    stone_slab(q, (85, 1, 106, 24), 2)
    for x in [1, 155]:
        stone_slab(q, (x, 84, x + 35, 96), 0)
    stone_slab(q, (0, 261, 191, 271), 0)
    stone_line(q, [(4, 263), (183, 263)], 'tip')
    if kind:
        stone_line(q, [(21, 162), (28, 176), (21, 190)], 'deep')
        stone_poly(q, [(49, 44), (57, 35), (62, 39), (57, 48)], 'shade')
        stone_poly(q, [(161, 220), (173, 214), (181, 225), (176, 240), (163, 235)], 'worn')
        stone_line(q, [(163, 220), (173, 216), (178, 225)], 'light')
    return q.export()

def stone_cornice(broken=False):
    q = Pixel(720, 168)
    for b, k in [((0, 0, 239, 10), 0), ((7, 10, 234, 24), 2), ((13, 24, 228, 40), 1), ((19, 40, 222, 55), 0)]:
        stone_slab(q, b, k)
    for x in [27, 78, 150, 202]:
        stone_poly(q, [(x, 37), (x + 12, 37), (x + 9, 50), (x + 3, 52)], 'shade')
        stone_line(q, [(x, 37), (x + 11, 37)], 'light')
    if broken:
        stone_poly(q, [(177, 0), (239, 0), (239, 27), (228, 19), (217, 23), (210, 10), (196, 17)], (0, 0, 0, 0))
        stone_line(q, [(177, 0), (196, 17), (210, 10), (217, 23), (228, 19), (239, 27)], 'shade', 2)
    return q.export()

def stone_plinth():
    q = Pixel(720, 144)
    for b, k in [((0, 0, 239, 11), 2), ((4, 12, 235, 30), 1), ((0, 31, 239, 47), 0)]:
        stone_slab(q, b, k)
    stone_line(q, [(7, 13), (227, 13)], 'light')
    stone_line(q, [(122, 32), (115, 38), (119, 46)], 'shade')
    return q.export()

def stone_relief(worn=False):
    q = Pixel(576, 720)
    for b, k in [((0, 226, 191, 239), 0), ((10, 212, 181, 226), 2), ((22, 10, 169, 212), 1)]:
        stone_slab(q, b, k)
    stone_poly(q, [(35, 26), (153, 26), (156, 196), (35, 196)], 'deep')
    stone_poly(q, [(40, 31), (148, 31), (148, 190), (40, 190)], 'half')
    stone_line(q, [(39, 190), (39, 30), (148, 30)], 'worn', 2)
    base_motif(q, 57, 63, 2.3)
    stone_line(q, [(48, 176), (48, 40), (139, 40), (139, 176)], 'bronze')
    if worn:
        stone_poly(q, [(71, 59), (86, 56), (92, 64), (83, 70), (70, 67)], 'half')
        stone_poly(q, [(130, 156), (147, 149), (148, 162), (136, 167)], 'shade')
    stone_line(q, [(167, 14), (157, 36), (160, 55), (151, 72)], 'deep', 2)
    stone_line(q, [(168, 14), (160, 36), (163, 55)], 'light')
    stone_poly(q, [(24, 209), (47, 202), (64, 210), (83, 206), (100, 213), (173, 213), (178, 220), (19, 219)], 'moss')
    return q.export()

class StoneView(WorldView):

    def poly(self, p, c):
        stone_poly(self.q, self.ps(p), c)

    def line(self, p, c, w=1):
        stone_line(self.q, self.ps(p), c, w)


# Approved architectural finish and scenery

def structure_edit(im):
    q = Pixel(*im.size)
    q.im = im.resize((im.width // 3, im.height // 3), Image.Resampling.NEAREST)
    q.d = ImageDraw.Draw(q.im)
    return q

def structure_column(kind):
    q = structure_edit(stone_shaft(kind))
    mask = q.im.getchannel('A').copy()
    for x, y, ww, hh in [(25, 117, 7, 25), (43, 154, 9, 6), (57, 221, 8, 19), (35, 272, 12, 5)]:
        if kind == 'broken' and y < 168:
            continue
        stone_poly(q, [(x, y + 2), (x + ww - 2, y), (x + ww, y + hh - 2), (x + 2, y + hh)], '#71847e')
        stone_line(q, [(x, y + 2), (x + ww - 2, y)], '#b1b49c')
        stone_line(q, [(x + 2, y + hh), (x + ww, y + hh - 2)], '#4a6265')
    stone_line(q, [(64, 171), (66, 199), (64, 224), (67, 258), (65, 286)], '#3a535b', 2)
    stone_line(q, [(62, 173), (64, 198), (62, 222)], '#8e9b8a')
    if kind != 'broken':
        for x, sign in [(7, 1), (88, -1)]:
            stone_line(q, [(x, 15), (x + sign * 12, 15), (x + sign * 12, 25), (x + sign * 21, 25), (x + sign * 21, 31)], 'deep', 2)
            stone_line(q, [(x, 13), (x + sign * 14, 13), (x + sign * 14, 23), (x + sign * 23, 23)], 'light')
        stone_rect(q, (20, 46, 75, 49), 'deep')
        stone_line(q, [(24, 50), (68, 50)], 'worn')
        if kind in ['special', 'cracked']:
            stone_line(q, [(31, 92), (31, 105), (40, 105), (40, 112)], 'shade', 2)
            stone_line(q, [(33, 92), (33, 103), (42, 103)], 'light')
    for x, y in [(19, 326), (66, 347)]:
        stone_poly(q, [(x, y), (x + 8, y - 2), (x + 12, y + 3), (x + 5, y + 6)], 'moss')
    q.im.putalpha(mask)
    return q.export()

def structure_door(kind):
    q = structure_edit(stone_arch(int(kind != 'plain')))
    mask = q.im.getchannel('A').copy()
    stone_poly(q, [(37, 96), (47, 104), (47, 249), (38, 258)], '#687d76')
    stone_line(q, [(157, 99), (157, 259)], '#1e333d', 3)
    stone_line(q, [(51, 116), (51, 252), (145, 252)], '#1e333d', 2)
    for leaf, (a, b) in enumerate([(57, 95), (101, 141)]):
        stone_poly(q, [(a, 113), (b, 113), (b, 250), (a, 250)], '#40575a' if leaf == 0 else '#354d54')
        stone_line(q, [(a + 1, 247), (a + 1, 115), (b - 2, 115)], '#7b8c7e', 2)
        stone_line(q, [(b - 1, 117), (b - 1, 249), (a + 3, 249)], '#213943', 2)
        for top, bot in [(125, 175), (185, 236)]:
            pts = [(a + 6, top + 6), (a + 11, top), (b - 7, top), (b - 4, top + 5), (b - 4, bot - 5), (b - 10, bot), (a + 6, bot)]
            stone_poly(q, pts, 'deep')
            stone_line(q, pts[:5], 'worn')
            stone_line(q, [(a + 10, top + 9), (a + 10, bot - 6), (b - 10, bot - 6)], '#2d474e')
        for y in [140, 214]:
            stone_rect(q, (a + 2, y, a + 5, y + 8), 'bronze')
            stone_line(q, [(a + 2, y), (a + 5, y)], 'tip')
    stone_line(q, [(97, 116), (97, 253)], '#172e39', 2)
    for x in [84, 105]:
        stone_slab(q, (x, 172, x + 10, 184), 1)
        stone_rect(q, (x + 2, 175, x + 7, 180), 'bronze')
        stone_line(q, [(x + 3, 182), (x + 3, 189), (x + 7, 189), (x + 7, 182)], '#2d444b')
    if kind == 'sealed':
        stone_slab(q, (43, 194, 151, 211), 1)
        stone_line(q, [(46, 196), (143, 196)], 'bronze', 2)
        base_motif(q, 85, 191, 0.62)
    elif kind == 'broken':
        stone_poly(q, [(107, 117), (139, 117), (139, 163), (128, 158), (119, 171), (107, 167)], '#203943')
        stone_line(q, [(108, 169), (120, 174), (129, 162), (141, 166)], 'worn')
        for x, y, xx, yy in [(109, 247, 131, 260), (134, 251, 154, 264), (72, 254, 92, 262)]:
            stone_slab(q, (x, y, xx, yy), int(x % 3))
    elif kind == 'worn':
        stone_line(q, [(71, 139), (75, 151), (69, 169)], '#253d46', 2)
        stone_poly(q, [(114, 223), (125, 219), (132, 226), (127, 232), (115, 230)], 'shade')
    for x, y in [(39, 54), (128, 31)]:
        stone_line(q, [(x, y), (x + 5, y - 4), (x + 11, y), (x + 10, y + 6)], 'deep')
        stone_line(q, [(x + 1, y + 1), (x + 6, y - 2), (x + 9, y)], 'worn')
    stone_rect(q, (9, 268, 181, 270), 'deep')
    stone_line(q, [(6, 262), (180, 262)], 'tip')
    q.im.putalpha(mask)
    return q.export()

def structure_wall(kind):
    q = structure_edit(stone_wall(kind))
    mask = q.im.getchannel('A').copy()
    for x, y, ww in [(23 + kind * 11, 49, 31), (151, 117 + kind * 8, 38), (76, 219, 27)]:
        stone_poly(q, [(x, y), (x + 13, y - 4), (x + ww, y + 1), (x + ww - 4, y + 7), (x + 9, y + 9)], '#778b80')
        stone_line(q, [(x + 2, y), (x + 13, y - 3), (x + ww - 4, y + 1)], '#a8af97')
        stone_line(q, [(x + 10, y + 10), (x + ww - 7, y + 7)], '#4d6668')
    stone_poly(q, [(0, 274), (31, 269), (54, 278), (79, 274), (99, 283), (151, 275), (193, 281), (239, 270), (239, 287), (0, 287)], '#526954')
    stone_line(q, [(19, 274), (30, 272), (47, 278)], '#80916b')
    q.im.putalpha(mask)
    return q.export()

def structure_cornice(kind=0):
    q = structure_edit(stone_cornice(kind == 2))
    mask = q.im.getchannel('A').copy()
    stone_rect(q, (15, 25, 225, 38), 'deep')
    stone_line(q, [(17, 26), (221, 26)], 'bronze')
    for x in [27, 153] if kind == 1 else [72]:
        stone_line(q, [(x, 36), (x, 29), (x + 18, 29), (x + 18, 33), (x + 29, 33), (x + 29, 29), (x + 39, 29)], 'worn')
    stone_line(q, [(12, 11), (226, 11)], '#b0b39a')
    stone_poly(q, [(34, 14), (59, 13), (64, 18), (48, 19), (38, 18)], 'shade')
    if kind == 2:
        stone_line(q, [(126, 0), (121, 8), (130, 19), (124, 25)], 'deep', 2)
    q.im.putalpha(mask)
    return q.export()

def structure_crown():
    q = Pixel(864, 324)
    for b, k in [((0, 83, 287, 107), 1), ((13, 60, 274, 83), 0), ((41, 36, 246, 60), 2), ((79, 12, 211, 36), 0)]:
        stone_slab(q, b, k)
    stone_rect(q, (49, 44, 236, 53), 'deep')
    stone_line(q, [(54, 45), (230, 45)], 'bronze')
    base_motif(q, 132, 13, 0.6)
    stone_poly(q, [(217, 34), (227, 23), (242, 31), (250, 48), (237, 57), (227, 48)], 'shade')
    stone_line(q, [(218, 33), (228, 25), (239, 32)], 'light')
    stone_line(q, [(95, 14), (93, 27), (101, 36)], 'deep')
    return q.export()

def structure_relief():
    q = structure_edit(stone_relief(True))
    mask = q.im.getchannel('A').copy()
    path = [(0, 6), (10, 0), (23, 0), (31, 7), (31, 20), (22, 28), (11, 28), (5, 22), (5, 12), (11, 7), (22, 7), (25, 12), (25, 19), (20, 22), (14, 22), (11, 18)]
    ps = [(round(57 + a * 2.3), round(63 + b * 2.3)) for a, b in path]
    stone_line(q, ps, 'ink', 3)
    base_motif(q, 57, 63, 2.3)
    for x, y in [(47, 47), (125, 164)]:
        stone_poly(q, [(x, y), (x + 12, y - 5), (x + 21, y), (x + 17, y + 7), (x + 3, y + 8)], '#71847d')
        stone_line(q, [(x + 1, y), (x + 12, y - 4), (x + 19, y)], 'light')
    stone_line(q, [(39, 32), (148, 32)], '#b2b69c')
    stone_line(q, [(149, 35), (149, 194)], 'ink', 2)
    q.im.putalpha(mask)
    return q.export()

def structure_debris(kind=0):
    q = Pixel(576, 216)
    shapes = [[(3, 69), (9, 49), (39, 42), (55, 51), (60, 70)], [(52, 70), (66, 31), (101, 28), (126, 52), (130, 70)], [(116, 70), (128, 51), (165, 39), (181, 56), (189, 70)]]
    for j, ps in enumerate(shapes):
        stone_poly(q, ps, 'deep')
        stone_poly(q, [(x + 2, y - 2) if i not in [0, len(ps) - 1] else (x, y) for i, (x, y) in enumerate(ps)], ['body', 'face', 'half'][(j + kind) % 3])
        stone_line(q, ps[1:-1], 'light', 2)
        stone_line(q, [(ps[1][0] + 4, ps[1][1] + 9), (ps[2][0] - 3, ps[2][1] + 10)], 'shade')
    stone_poly(q, [(13, 68), (43, 65), (73, 69), (99, 65), (127, 70), (187, 68), (189, 71), (3, 71)], 'moss')
    if kind:
        stone_line(q, [(81, 30), (86, 42), (81, 53)], 'deep')
    return q.export()

def structure_roots():
    q = Pixel(360, 216)
    for ps in [[(52, 5), (55, 24), (43, 41), (42, 52), (12, 67), (9, 70)], [(55, 24), (70, 32), (81, 57), (109, 67)], [(49, 35), (65, 51), (62, 71)], [(52, 9), (41, 20), (26, 29), (22, 51)]]:
        stone_line(q, ps, 'ink', 5)
        stone_line(q, [(x - 1, y) for x, y in ps], 'soil', 3)
        stone_line(q, [(x - 2, y) for x, y in ps], 'worn')
    return q.export()

def structural_modules():
    out = {f'rf_column_{k}': structure_column(k) for k in ['intact', 'weathered', 'cracked', 'broken', 'special']}
    out.update({f'rf_door_{k}': structure_door(k) for k in ['plain', 'worn', 'sealed', 'broken']})
    out.update({f'rf_wall_{k}': structure_wall(k) for k in range(3)})
    out.update({f'rf_cornice_{k}': structure_cornice(k) for k in range(3)})
    out.update(rf_wall_ruin=stone_ruined_wall(), rf_plinth=stone_plinth(), rf_crown=structure_crown(), rf_relief=structure_relief(), rf_debris_0=structure_debris(), rf_debris_1=structure_debris(1), rf_roots=structure_roots(), rf_grass_0=base_foliage(0), rf_grass_1=base_foliage(1))
    out['rf_wall_half'] = out['rf_wall_1'].crop((0, 0, 288, 864))
    return out

def caps(data, rectangle):
    out = base_caps(data, rectangle)
    dr = ImageDraw.Draw(out)
    x, y, w, h = rectangle
    for s in data['layout']['surfaces']:
        a, b = s['x_span_px']
        yy = s['y_px'] - y
        if yy < -48 or yy >= h or b <= x or (a >= x + w):
            continue
        dr.rectangle((max(0, a - x), yy + 33, min(w, b - x) - 1, yy + 44), fill='#304a52')
        for xx in range(a + 54, b - 48, 213):
            dr.rectangle((xx - x, yy + 12, min(xx + 57, b - 12) - x - 1, yy + 14), fill='#b3b79c')
    return out


# Approved Final Polish03 world material and decoration

MASSES = [(-130, 763, 540, 236, 0), (275, 1011, 501, 315, 2), (512, 841, 399, 216, 1), (876, 895, 572, 303, 3), (1138, 1190, 484, 193, 0), (1469, 701, 465, 292, 2), (1782, 1015, 618, 318, 1), (2077, 807, 351, 207, 3), (2361, 1108, 543, 281, 0), (2663, 900, 487, 231, 2), (2953, 1151, 366, 234, 3), (3209, 790, 629, 344, 1), (3614, 1073, 439, 271, 0), (3957, 867, 481, 283, 3), (4286, 1175, 516, 199, 2), (4561, 830, 394, 213, 0), (4854, 1017, 676, 327, 1), (5381, 813, 542, 244, 2), (5744, 1131, 434, 248, 3), (1941, 635, 413, 267, 2), (2243, 761, 407, 229, 0), (3571, 719, 419, 251, 1), (5143, 853, 383, 211, 2)]

FAULTS = [[(71, 844), (109, 881), (101, 926), (148, 957), (193, 949)], [(378, 1089), (423, 1068), (476, 1084), (512, 1053), (568, 1060)], [(795, 932), (839, 961), (828, 1008), (864, 1031)], [(1014, 1179), (1072, 1155), (1107, 1172), (1141, 1216), (1194, 1223)], [(1551, 770), (1589, 817), (1644, 827), (1681, 865), (1741, 857)], [(1873, 1133), (1911, 1094), (1964, 1105), (2007, 1077)], [(2256, 918), (2281, 954), (2269, 1003), (2315, 1044)], [(2569, 1221), (2618, 1197), (2653, 1213), (2709, 1170), (2768, 1180)], [(3001, 1015), (3058, 1034), (3081, 1077), (3129, 1090)], [(3417, 859), (3461, 901), (3523, 887), (3562, 913), (3580, 958)], [(3801, 1214), (3849, 1171), (3904, 1175), (3931, 1149)], [(4121, 975), (4160, 1001), (4197, 993), (4251, 1038), (4298, 1032)], [(4637, 893), (4683, 929), (4721, 917), (4768, 943)], [(5014, 1196), (5067, 1168), (5133, 1181), (5179, 1138), (5224, 1146)], [(5549, 921), (5597, 953), (5638, 943), (5663, 989)], [(5841, 1226), (5888, 1174), (5943, 1186), (5992, 1161)]]

def weather(v, x, y, w, h, kind):
    """Irregular spalling and sheltered undersides, not flat polygon fill."""
    paths = [[(0, 25), (12, 14), (21, 17), (29, 4), (47, 8), (58, 0), (71, 13), (89, 11), (100, 29), (91, 47), (80, 50), (74, 67), (58, 62), (44, 82), (25, 73), (16, 55), (6, 56)], [(0, 39), (11, 21), (28, 26), (37, 10), (54, 16), (64, 2), (81, 15), (86, 32), (100, 36), (92, 58), (78, 63), (62, 82), (43, 75), (28, 91), (17, 74), (20, 57)], [(0, 17), (17, 8), (32, 15), (43, 0), (57, 7), (68, 3), (85, 23), (100, 22), (93, 44), (81, 45), (73, 62), (54, 57), (40, 79), (21, 67), (9, 71), (12, 48)]]
    path = paths[kind % 3]

    def points(ps):
        return [(x + a * w / 100, y + b * h / 100) for a, b in ps]
    v.poly(points(path), '#768b86')
    inset = [(a * 0.79 + 8, b * 0.66 + 8) for a, b in path]
    v.poly(points(inset), '#81938b')
    v.line(points(path[2:5]), '#97a592', 1)
    tail = path[8:15]
    v.poly(points(tail + [(37, 93), (58, 91), (79, 75)]), '#526e74')
    v.line(points([(13, 38), (27, 30), (40, 34), (52, 22), (64, 29)]), '#a2af99')
    v.line(points([(28, 56), (42, 59), (54, 48), (66, 51), (77, 41)]), '#617b7d', 2)
    for shift in [0, 17]:
        v.poly(points([(16 + shift, 42), (25 + shift, 35), (32 + shift, 38), (38 + shift, 30), (47 + shift, 33), (41 + shift, 40), (34 + shift, 41), (27 + shift, 49), (18 + shift, 53)]), '#8f9e91')
        v.line(points([(21 + shift, 47), (30 + shift, 40), (37 + shift, 42)]), '#a2ab97')
    if kind % 2:
        v.line(points([(67, 16), (61, 31), (64, 42), (55, 61)]), '#354e59', 2)
        v.line(points([(69, 17), (64, 31), (67, 41)]), '#a4ae9b')

def geology(rectangle):
    v = StoneView(rectangle)
    v.poly([(-200, -100), (6300, -100), (6300, 1500), (-200, 1500)], '#617779')
    for x, y, w, h, k in MASSES:
        profiles = [[(-4, 54), (2, 19), (13, 22), (19, 8), (31, 13), (43, 0), (51, 11), (67, 5), (78, 19), (91, 17), (98, 31), (101, 53), (94, 63), (96, 78), (83, 83), (76, 96), (61, 91), (48, 103), (37, 96), (24, 107), (11, 89), (5, 71)], [(-3, 67), (4, 31), (17, 23), (21, 7), (37, 14), (49, 4), (62, 0), (69, 13), (84, 10), (91, 29), (99, 35), (101, 61), (89, 72), (90, 89), (73, 93), (61, 105), (47, 99), (39, 109), (24, 94), (11, 98), (6, 78)], [(-2, 47), (7, 21), (19, 27), (31, 10), (43, 16), (53, 0), (67, 8), (76, 3), (87, 22), (97, 29), (103, 51), (95, 67), (98, 83), (82, 87), (71, 101), (54, 95), (43, 107), (30, 99), (20, 106), (10, 87), (6, 63)], [(-5, 61), (3, 33), (16, 30), (22, 13), (37, 19), (46, 6), (59, 0), (71, 16), (83, 13), (89, 31), (99, 38), (101, 58), (91, 74), (94, 89), (79, 94), (67, 107), (53, 98), (41, 104), (30, 95), (19, 100), (8, 82), (4, 69)]]
        pts = [(x + a * w / 100, y + b * h / 100) for a, b in profiles[k]]
        v.poly(pts, ['#728784', '#697f7e', '#7a8b86', '#596f75'][k])
        foot = pts[12:]
        v.poly(foot + [(xx + 3, yy - 14 - j % 3 * 4) for j, (xx, yy) in reversed(list(enumerate(foot)))], '#4d666e')
        v.line([(xx + 2, yy - 16) for xx, yy in foot[2:6]], '#789087')
        v.line(pts[2:5], '#8f9e91', 2)
        v.line([(x + 14, y + 36), (x + w * 0.18, y + 49), (x + w * 0.29, y + 12)], '#b0b5a0')
        sites = {0: [(0.17, 0.2, 0.36, 0.36), (0.62, 0.53, 0.28, 0.29)], 1: [(0.12, 0.34, 0.43, 0.39), (0.61, 0.17, 0.25, 0.32), (0.43, 0.75, 0.22, 0.24)], 2: [(0.35, 0.3, 0.42, 0.46)], 3: [(0.15, 0.18, 0.24, 0.3), (0.57, 0.55, 0.31, 0.28)]}[k]
        for j, (a, b, c, d) in enumerate(sites):
            weather(v, x + a * w, y + b * h, c * w, d * h, k + j)
        for j, (a, b, ww, hh) in enumerate({0: [(0.08, 0.44, 0.64, 0.17), (0.37, 0.76, 0.42, 0.14)], 1: [(0.19, 0.27, 0.61, 0.23), (0.07, 0.68, 0.55, 0.19), (0.58, 0.84, 0.24, 0.12)], 2: [(0.06, 0.56, 0.72, 0.21), (0.48, 0.17, 0.33, 0.14)], 3: [(0.26, 0.38, 0.51, 0.19)]}[k]):
            xx = x + a * w
            yy = y + b * h
            rw = ww * w
            rh = hh * h

            def pp(path):
                return [(xx + u * rw / 100, yy + z * rh / 100) for u, z in path]
            shape = [(0, 33), (13, 19), (25, 27), (39, 8), (53, 18), (64, 0), (79, 13), (100, 8), (94, 33), (79, 41), (72, 69), (56, 61), (43, 93), (28, 78), (15, 87), (19, 57)]
            v.poly(pp(shape), '#6c8380')
            v.poly(pp([(6, 34), (19, 25), (27, 34), (43, 15), (54, 27), (67, 11), (82, 24), (93, 20), (85, 37), (72, 43), (65, 61), (52, 54), (39, 78), (28, 67), (17, 74), (23, 50)]), '#81928a')
            v.poly(pp([(29, 78), (43, 93), (56, 61), (72, 69), (79, 41), (94, 33), (87, 58), (76, 66), (69, 89), (56, 79), (45, 108), (28, 96)]), '#4d6870')
            v.line(pp([(7, 33), (18, 25), (28, 31), (41, 17)]), '#a0aa96')
            v.line(pp([(51, 25), (64, 11), (77, 23), (88, 20)]), '#92a18f')
            v.line(pp([(32, 82), (43, 92), (55, 66), (67, 72)]), '#354f5b')
            if j == 0:
                v.line(pp([(65, 60), (71, 78), (69, 102), (79, 127)]), '#47626b')
    for i, path in enumerate(FAULTS):
        v.poly(path + [(x + 2 + (5 if j == 1 else 0), y + 4) for j, (x, y) in reversed(list(enumerate(path)))], '#304a56')
        v.line([(x - 2, y - 3) for x, y in path[:3]], '#98a596')
        if i % 3 != 1:
            a, b = path[1:3]
            v.line([a, (a[0] + 20, a[1] - 31), (a[0] + 47, a[1] - 39)], '#47616a')
    sites = [(87, 973, 93, 51, 0), (239, 872, 121, 42, 1), (451, 1197, 137, 67, 2), (647, 1004, 97, 49, 1), (902, 1051, 149, 58, 2), (1217, 982, 112, 47, 0), (1533, 887, 131, 56, 1), (1708, 1201, 102, 63, 0), (1873, 934, 147, 39, 2), (2027, 718, 102, 58, 1), (2149, 842, 137, 43, 0), (2291, 965, 91, 68, 2), (2431, 1151, 142, 57, 0), (2693, 1009, 117, 71, 1), (2911, 1271, 143, 47, 2), (3167, 1058, 89, 67, 0), (3379, 947, 151, 43, 1), (3559, 1193, 107, 57, 2), (3703, 809, 119, 62, 0), (3899, 1128, 147, 45, 2), (4141, 1039, 117, 61, 1), (4409, 1231, 93, 47, 0), (4631, 1017, 151, 69, 2), (4877, 918, 117, 53, 1), (5113, 1283, 151, 39, 0), (5317, 949, 97, 49, 1), (5519, 1123, 139, 67, 2), (5831, 1021, 127, 47, 0)]
    for x, y, w, h, k in sites:
        weather(v, x, y, w, h, k)
    for x, y in [(323, 1258), (1287, 1121), (1889, 1218), (2854, 1175), (3663, 1307), (4315, 1239), (5498, 1191)]:
        v.poly([(x, y), (x + 18, y - 6), (x + 31, y - 2), (x + 39, y - 7), (x + 52, y + 1), (x + 38, y + 7), (x + 17, y + 5)], '#516d60')
        v.line([(x + 7, y), (x + 19, y - 3), (x + 28, y)], '#879978')
    return v.export(rectangle)

def material(data, r, rectangle):
    x, y, w, h = rectangle
    out = Image.new('RGBA', (w, h))
    union = Image.new('L', (w, h))
    for layer in data['layout']['visual_layers']:
        im = geology(rectangle)
        v = StoneView(rectangle)
        if layer['id'] != 'lower_ruins':
            for i, s in enumerate(data['layout']['surfaces']):
                if not s['id'].startswith(layer['id'] + '.'):
                    continue
                a, b = s['x_span_px']
                a /= 3
                b /= 3
                yy = s['y_px'] / 3
                v.poly([(a, yy), (b, yy), (b, yy + 32), (b - 9, yy + 42), (a + 13, yy + 49), (a, yy + 37)], '#334f59')
                xx = a
                idx = 0
                while xx < b:
                    z = min(b, xx + [43, 71, 98, 57, 119][(i + idx) % 5])
                    bottom = yy + [27, 38, 30, 44][(i + idx) % 4]
                    stone_slab(v.q, (round(xx - v.ox), round(yy - v.oy), round(z - v.ox), round(bottom - v.oy)), i + idx)
                    v.poly([(xx, bottom), (z, bottom), (z - 8, bottom + 7), (xx + 12, bottom + 3)], '#3b555c')
                    xx = z
                    idx += 1
                if b - a > 120:
                    weather(v, a + 7, yy + 38, min(73, b - a - 12), 36, i)
        im.alpha_composite(v.export(rectangle))
        mask = r.layer_crop(data, layer['id'], (x, y, x + w, y + h)).getchannel('A')
        im.putalpha(mask)
        out.alpha_composite(im)
        union = ImageChops.lighter(union, mask)
    out.alpha_composite(caps(data, rectangle))
    out.putalpha(union)
    return Image.composite(out, Image.new('RGBA', out.size), union)

COMPOUNDS = [(92, 481, 431, 370, 0), (813, 616, 334, 295, 2), (1481, 306, 611, 521, 1), (2437, 408, 657, 493, 0), (3433, 378, 397, 541, 2), (3923, 514, 548, 366, 1), (4747, 220, 1121, 671, 3)]

def compound(v, x, y, w, h, k, near=False):
    body, side, lit, deep = ('#7f978e', '#6c8780', '#a1b09b', '#617c77') if near else ('#91a59a', '#7f998f', '#b0bca9', '#748f88')
    if k == 2:
        shape = [(0, h), (0, 89), (29, 83), (37, 34), (72, 46), (89, 0), (124, 18), (132, 74), (w * 0.56, 74), (w * 0.56, 109), (w - 29, 99), (w, 133), (w, h)]
    else:
        shape = [(0, h), (0, 94), (31, 94), (31, 61), (w * 0.22, 61), (w * 0.22, 30), (w * 0.37, 30), (w * 0.37, 0), (w * 0.68, 0), (w * 0.68, 36), (w * 0.83, 36), (w * 0.83, 70), (w - 24, 70), (w - 24, 111), (w, 111), (w, h)]
        if k == 1:
            shape = [(0, h), (0, 127), (34, 130), (34, 76), (63, 90), (79, 39), (114, 61), (139, 17), (169, 32), (191, 0), (w * 0.61, 13), (w * 0.61, 62), (w - 13, 62), (w - 13, 111), (w, 111), (w, h)]
    points = [(x + a, y + b) for a, b in shape]
    v.poly(points, side)
    v.line(points[1:-1], lit, 2)
    v.poly([(x + 11, y + 131), (x + w - 27, y + 131), (x + w - 27, y + h - 22), (x + 11, y + h - 22)], body)
    v.poly([(x + w - 27, y + 132), (x + w - 10, y + 144), (x + w - 10, y + h), (x + w - 27, y + h - 22)], side)
    spans = [(0.12, 0.22), (0.39, 0.53), (0.73, 0.86)] if k != 2 else [(0.1, 0.22), (0.6, 0.81)]
    for i, (a, b) in enumerate(spans):
        aa = x + a * w
        bb = x + b * w
        top = y + 161 + i % 2 * 29
        bot = y + h - 53
        v.poly([(aa, top + 9), (aa + 9, top), (bb - 8, top), (bb, top + 8), (bb, bot), (aa, bot)], deep)
        v.line([(aa + 3, bot - 3), (aa + 3, top + 12), (aa + 11, top + 3), (bb - 9, top + 3)], lit)
        v.poly([(aa + 13, top + 17), (bb - 7, top + 17), (bb - 7, bot - 9), (aa + 13, bot - 9)], side)
        if i == 1 and k != 2:
            v.line([(aa + 20, top + 43), (bb - 15, top + 43), (bb - 15, bot - 24)], body, 3)
    for a in [0.055, 0.315, 0.645, 0.92]:
        xx = x + w * a
        yy = y + 123
        v.poly([(xx, yy), (xx + 11, yy), (xx + 11, y + h - 26), (xx, y + h - 26)], side)
        v.line([(xx, yy + 2), (xx, y + h - 29)], lit, 2)
        v.line([(xx - 4, yy), (xx + 17, yy)], lit, 3)
        v.line([(xx + 3, yy + 19), (xx + 3, yy + 73), (xx + 6, yy + 81)], body)
        v.poly([(xx + 2, y + h - 79), (xx + 7, y + h - 82), (xx + 10, y + h - 75), (xx + 8, y + h - 59), (xx + 2, y + h - 53)], body)
    for dy in [113, h - 34]:
        v.line([(x + 7, y + dy), (x + w - 21, y + dy)], deep, 5)
        v.line([(x + 7, y + dy - 4), (x + w - 21, y + dy - 4)], lit, 2)
    for row, dy in enumerate([h * 0.39, h * 0.58, h * 0.77]):
        xx = x + 17
        for length in [61, 97, 43, 83, 121, 69, 112, 59, 101, 73, 111, 98, 83]:
            if xx >= x + w - 24:
                break
            end = min(x + w - 24, xx + length)
            v.line([(xx, y + dy), (end, y + dy)], side)
            v.line([(end, y + dy), (end, y + dy + 11)], side)
            if row == 1:
                v.line([(xx + 9, y + dy + 2), (min(end - 6, xx + 31), y + dy + 2)], lit)
            xx = end + 2
    for xx, yy in [(x + w * 0.27, y + h * 0.38), (x + w * 0.65, y + h * 0.78)]:
        v.poly([(xx, yy), (xx + 13, yy - 4), (xx + 21, yy + 2), (xx + 37, yy - 1), (xx + 31, yy + 9), (xx + 17, yy + 8)], side)
        v.line([(xx + 2, yy), (xx + 13, yy - 2), (xx + 20, yy + 4)], lit)
    if k in [1, 2]:
        v.line([(x + w * 0.57, y + 41), (x + w * 0.55, y + 86), (x + w * 0.6, y + 112), (x + w * 0.58, y + 151)], deep)

def background(rectangle, layer):
    v = StoneView(rectangle)
    if layer == 'far':
        v.poly([(-200, -100), (6300, -100), (6300, 1500), (-200, 1500)], '#b8c2bb')
        peaks = [(-100, 642), (88, 551), (213, 575), (391, 447), (519, 481), (701, 385), (883, 471), (1079, 566), (1288, 478), (1491, 374), (1638, 409), (1813, 321), (2029, 427), (2241, 519), (2437, 461), (2651, 338), (2837, 413), (3031, 514), (3239, 417), (3418, 359), (3613, 445), (3801, 317), (4031, 441), (4251, 510), (4441, 423), (4611, 449), (4811, 352), (5023, 396), (5231, 275), (5417, 329), (5613, 433), (5851, 502), (6200, 409)]
        v.poly(peaks + [(6300, 1500), (-200, 1500)], '#a8b6af')
        for i in [2, 5, 8, 11, 14, 17, 20, 23, 26, 29]:
            x, y = peaks[i]
            xx, yy = peaks[i + 1]
            v.poly([(x, y), (xx, yy), (xx + 119, yy + 207), (x + 61, y + 139), (x - 47, y + 191)], '#9fafa7')
            v.line([(x + 4, y + 17), (x + 21, y + 71), (x + 9, y + 99)], '#b4bfb2')
        v.poly([(x + 39, y + 196) for x, y in peaks] + [(6300, 1500), (-200, 1500)], '#9eafa4')
    elif layer == 'ruins':
        for q in COMPOUNDS:
            compound(v, *q)
    else:
        for q in [(251, 703, 249, 321, 2), (1197, 790, 371, 270, 1), (2033, 512, 243, 394, 2), (2837, 607, 428, 447, 1), (3743, 738, 267, 341, 2), (4411, 682, 311, 371, 1), (5821, 631, 341, 421, 2)]:
            compound(v, *q, near=True)
        for a, b, y in [(526, 791, 891), (1649, 1851, 849), (3131, 3378, 938), (4023, 4263, 1017)]:
            v.poly([(a, y + 13), (a + 19, y), (b - 31, y + 9), (b, y - 4), (b, y + 23), (a, y + 38)], '#7d968a')
            v.line([(a + 4, y + 12), (a + 21, y + 3), (b - 33, y + 12), (b - 3, y)], '#a0af9b', 2)
    return v.export(rectangle)

def boss_back():
    """New rear structural depth; existing Refined foreground frame is intact."""
    q = Pixel(3456, 2016)
    v = StoneView((0, 0, 3456, 2016))
    v.q = q
    compound(v, 4, 0, 1136, 669, 3, near=True)
    for box, k in [((281, 115, 861, 176), 1), ((333, 78, 812, 115), 0), ((403, 42, 741, 78), 2)]:
        stone_slab(q, box, k)
    for a, b, top in [(190, 252, 207), (889, 952, 183)]:
        stone_slab(q, (a, top, b, 667), 1)
        stone_rect(q, (a + 13, top + 28, b - 13, 641), 'deep')
        stone_line(q, [(a + 15, top + 33), (a + 15, 637)], 'worn', 2)
        for yy in [top, top + 43, 622]:
            stone_slab(q, (a - 11, yy, b + 13, yy + 14), 2)
    for yy in [195, 307, 417]:
        stone_rect(q, (407, yy, 737, yy + 62), 'deep')
        stone_line(q, [(413, yy + 55), (413, yy + 6), (731, yy + 6)], 'worn', 2)
        stone_line(q, [(425, yy + 49), (718, yy + 49)], 'jade')
    for a, b, y in [(86, 274, 252), (874, 1063, 229), (358, 793, 136)]:
        stone_rect(q, (a, y, b, y + 16), 'shade')
        stone_line(q, [(a + 3, y + 2), (b - 3, y + 2)], 'light', 2)
        for xx in range(a + 17, b - 37, 79):
            stone_line(q, [(xx, y + 12), (xx, y + 6), (xx + 17, y + 6), (xx + 17, y + 10), (xx + 29, y + 10)], 'copper')
    for x, y in [(121, 177), (317, 281), (769, 391), (986, 321)]:
        stone_poly(q, [(x, y), (x + 11, y - 3), (x + 21, y + 3), (x + 38, y), (x + 29, y + 11), (x + 14, y + 9)], 'body')
        stone_line(q, [(x + 2, y), (x + 11, y - 1), (x + 20, y + 5)], 'worn')
    return q.export()

def connection(kind):
    q = Pixel(1152, 432)
    profiles = [[(0, 143), (0, 83), (31, 79), (45, 47), (79, 51), (91, 69), (154, 63), (169, 27), (202, 39), (217, 12), (257, 23), (271, 68), (333, 57), (351, 91), (383, 87), (383, 143)], [(0, 143), (0, 112), (41, 97), (52, 69), (91, 76), (107, 36), (143, 44), (167, 18), (201, 32), (229, 80), (272, 72), (293, 101), (349, 96), (383, 113), (383, 143)], [(0, 143), (0, 92), (27, 78), (57, 87), (71, 53), (108, 62), (139, 25), (171, 30), (187, 0), (225, 12), (238, 58), (281, 51), (301, 77), (358, 64), (383, 89), (383, 143)]]
    stone_poly(q, profiles[kind], 'ink')
    mask = q.export().getchannel('A')
    for row, (y, h) in enumerate([(38, 37), (75, 31), (106, 37)]):
        x = -[17, 57, 9][row]
        for j, ww in enumerate([83, 119, 61, 97, 111, 79]):
            stone_slab(q, (x, y, x + ww, y + h), j + row + kind)
            x += ww
    stone_line(q, profiles[kind][1:-1], 'light', 2)
    stone_poly(q, [(0, 139), (47, 134), (89, 138), (133, 130), (169, 137), (201, 132), (261, 137), (302, 129), (351, 137), (383, 132), (383, 143), (0, 143)], 'moss')
    im = q.export()
    im.putalpha(mask)
    return im

def fallen():
    q = Pixel(864, 216)
    for b, k in [((4, 55, 58, 70), 1), ((49, 41, 119, 67), 0), ((118, 47, 182, 71), 2), ((186, 31, 263, 61), 1)]:
        stone_slab(q, b, k)
    stone_line(q, [(54, 45), (72, 51), (81, 65)], 'deep', 2)
    stone_poly(q, [(269, 48), (283, 54), (285, 70), (269, 71), (260, 63)], 'shade')
    stone_poly(q, [(9, 69), (49, 66), (99, 70), (151, 67), (183, 71), (273, 67), (285, 71), (6, 71)], 'moss')
    return q.export()

def vine():
    q = Pixel(216, 432)
    for ps in [[(30, 0), (27, 31), (35, 64), (27, 87), (32, 115), (23, 141)], [(31, 33), (47, 49), (51, 79)], [(30, 83), (14, 96), (11, 118)]]:
        stone_line(q, ps, 'ink', 3)
        stone_line(q, [(x - 1, y) for x, y in ps], 'soil')
    for x, y in [(26, 29), (37, 60), (25, 86), (47, 48), (13, 98), (29, 118)]:
        stone_poly(q, [(x, y), (x - 9, y - 4), (x - 11, y + 2), (x - 3, y + 7)], 'moss')
        stone_line(q, [(x - 8, y), (x - 3, y + 4)], 'mosslit')
    return q.export()

def assets(data, r):
    out = structural_modules()
    out.update(p03_boss_back=boss_back(), p03_fallen=fallen(), p03_vine=vine())
    out.update({f'p03_connection_{i}': connection(i) for i in range(3)})
    for i in range(6):
        rr = (i * 3072, 0, min(3072, 18144 - i * 3072), 4032)
        out[f'rf_field_{i}'] = material(data, r, rr)
        for n in ['far', 'ruins', 'mid']:
            out[f'rf_{n}_{i}'] = background(rr, n)
    return out
