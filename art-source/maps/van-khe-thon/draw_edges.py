"""Authored earth edges retained from the approved map; Forest Kit is read-only."""
import importlib.util,json
from pathlib import Path
from PIL import Image,ImageDraw
ROOT=Path(__file__).resolve().parents[3]
spec=importlib.util.spec_from_file_location('forest_kit_readonly',ROOT/'art/maps/forest-kit-01/source/build.py')
forest=importlib.util.module_from_spec(spec);spec.loader.exec_module(forest)
P=forest.P

def tile(key):
    """NESW exposed edges + absent diagonal bits. Full 72x72 solid, never alpha-derived collision."""
    edges,diagonals=key.split('_');n,e,s,w=map(int,edges)
    im=Image.open(ROOT/'art/maps/forest-kit-01/tiles/earth_middle_middle.png').convert('RGBA')
    d=ImageDraw.Draw(im)
    # Copy only established edge bands. Interior remains original Forest Kit texture.
    for yes,name,rect in [(n,'earth_top_middle',(0,0,72,25)),(w,'earth_middle_left',(0,0,12,72)),
                          (e,'earth_middle_right',(60,0,72,72))]:
        if yes:
            src=Image.open(ROOT/f'art/maps/forest-kit-01/tiles/{name}.png').convert('RGBA')
            im.paste(src.crop(rect),rect[:2])
    d=ImageDraw.Draw(im)
    if s:
        # Authored clustered, weight-bearing lower face, not a thin floor recolour.
        d.rectangle((0,48,71,71),fill=P['earth_shade'])
        d.polygon([(0,48),(18,48),(18,45),(36,45),(36,51),(54,51),(54,48),(71,48),(71,59),(0,59)],fill=P['soil_deep'])
        d.rectangle((0,60,71,68),fill=P['earth_dark']);d.rectangle((0,69,71,71),fill=P['outline'])
        for x,y in [(12,48),(42,51)]:
            d.line([(x,y),(x+6,y+6),(x+15,y+6)],fill=P['root'],width=3)
        for x in [0,69]:
            if (x==0 and w) or (x==69 and e):d.rectangle((x,48,x+2,71),fill=P['outline'])
    # Concave corners are inside solid cells. No paint outside occupied geometry.
    for bit,corner in zip(map(int,diagonals),['nw','ne','se','sw']):
        if not bit:continue
        x=0 if corner.endswith('w') else 71;y=0 if corner.startswith('n') else 71
        sx=1 if x==0 else -1;sy=1 if y==0 else -1
        d.line([(x,y+sy*12),(x+sx*3,y+sy*6),(x+sx*9,y+sy*3),(x+sx*15,y)],fill=P['earth_dark'],width=3)
    return im


def modules():
    layout=json.loads((ROOT/'art/maps/van-khe-thon/layout.json').read_text())
    names=sorted({n for n in layout['tile_catalog'] if n.startswith('earth_join_')})
    out={n:tile(n.removeprefix('earth_join_')) for n in names}
    water=Image.new('RGBA',(72,72));d=ImageDraw.Draw(water)
    d.rectangle((0,48,71,71),fill='#617f7c');d.rectangle((0,48,71,50),fill='#adc3b3')
    d.line([(6,57),(27,57),(30,60),(48,60)],fill='#8fa9a0',width=3)
    out['stream_low_decor']=water
    return out
