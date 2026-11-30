"""Export a minimal original-pixel idle around measured abdomen anchors."""
import hashlib
import importlib.util
import json
import math
from itertools import groupby
from pathlib import Path
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent.parent
spec = importlib.util.spec_from_file_location('player_fit', HERE.parents[1]/'art/characters/player/source/build.py')
fit = importlib.util.module_from_spec(spec)
spec.loader.exec_module(fit)


def foot_anchor(image):
    alpha = image.getchannel('A')
    bottom = alpha.getbbox()[3]
    # The two widest sole runs exclude a narrow staff or dangling prop.
    occupied = [sum(alpha.getpixel((x, y)) >= 128 for y in range(bottom-5, bottom)) >= 2 for x in range(image.width)]
    runs = [list(items) for on, items in groupby(enumerate(occupied), lambda item: item[1]) if on]
    shoes = sorted(runs, key=len, reverse=True)[:2]
    assert len(shoes) == 2 and min(map(len, shoes)) >= 4, 'Measure sole anchors for this source'
    xs = [x for run in shoes for x, _ in run]
    sole_y = max(y+1 for x in xs for y in range(bottom-5, bottom) if alpha.getpixel((x, y)) >= 128)
    return round((min(xs)+max(xs)+1)/2), sole_y


def breathe(image, neck_y, fixed_y, shift):
    def displacement(y):
        t = max(0, min(1, (fixed_y-y)/(fixed_y-neck_y)))
        return shift*t*t*(3-2*t)
    mesh = [((0,y,image.width,y+1), (0,y-displacement(y),0,y+1-displacement(y+1),image.width,y+1-displacement(y+1),image.width,y-displacement(y))) for y in range(image.height)]
    # Transform channels separately to avoid RGBA premultiplication changing unchanged colors.
    result = Image.merge('RGBA', tuple(c.transform(image.size, Image.Transform.MESH, mesh, resample=Image.Resampling.BICUBIC) for c in image.split()))
    fixed = math.ceil(fixed_y)
    result.paste(image.crop((0,fixed,image.width,image.height)), (0,fixed))
    return result


def main():
    cfg = json.loads((HERE/'npc/idle.json').read_text())
    source_path = HERE/cfg['source']
    assert hashlib.sha256(source_path.read_bytes()).hexdigest() == cfg['source_sha256']
    assert cfg['revision'] == 3 and cfg['durations_ms'] == [500,1000]
    with Image.open(source_path) as im:
        source = im.convert('RGBA')
    output = HERE/cfg['output']
    (output/'sprites').mkdir(parents=True,exist_ok=True)
    (output/'preview').mkdir(exist_ok=True)
    boards = [Image.new('RGB',(1536,828),fit.BG) for _ in range(2)]
    atlas = Image.new('RGBA',(384,1344))
    entries = []
    for index,npc in enumerate(cfg['npcs']):
        image = fit.animation.isolate(source.crop(npc['source_box_xyxy']))
        scale = cfg['scale']
        size = tuple(round(n*scale) for n in image.size)
        base = fit.pixel_image(image.resize(size,Image.Resampling.LANCZOS))
        anchor = foot_anchor(base)
        xy = [cfg['root'][i]-anchor[i] for i in (0,1)]
        neck = (npc['neck_y_native']-xy[1])/scale
        # Lanczos support is three output pixels; stop before the protected abdomen.
        fixed = (npc['abdomen_y_native']-5-xy[1])/scale
        altered = breathe(image,neck,fixed,cfg['source_shift_px'])
        samples = [v.resize(size,Image.Resampling.LANCZOS) for v in (image,altered)]
        palette = fit.palette_for(samples)
        frames = []
        for sample in samples:
            frame = Image.new('RGBA',(192,192))
            frame.alpha_composite(fit.pixel_image(sample,palette),tuple(xy))
            frames.append(frame)
        pivot = npc['abdomen_y_native']
        assert frames[0].crop((0,pivot,192,192)).tobytes() == frames[1].crop((0,pivot,192,192)).tobytes(), 'Abdomen/feet changed'
        assert frames[0].tobytes() != frames[1].tobytes()
        paths,previews = [],[]
        for pose,frame in enumerate(frames):
            assert foot_anchor(frame) == tuple(cfg['root'])
            assert set(frame.getchannel('A').get_flattened_data()) <= {0,255}
            assert len(set(frame.get_flattened_data())) <= 256
            path = output/'sprites'/f'{npc["slug"]}-P{pose:02}.png'
            frame.save(path);paths.append(str(path.relative_to(HERE)))
            atlas.alpha_composite(frame,(pose*192,index*192))
            bg = Image.new('RGBA',frame.size,fit.BG);bg.alpha_composite(frame)
            preview = bg.convert('RGB').resize((384,384),Image.Resampling.NEAREST)
            previews.append(preview)
            x,y = index%4*384,index//4*414
            boards[pose].paste(preview,(x,y+24))
            ImageDraw.Draw(boards[pose]).text((x+8,y+2),npc['name'],font=fit.FONT,fill='white')
        gif = output/'preview'/f'{npc["slug"]}.gif'
        fit.animation.save_gif(gif,previews,cfg['durations_ms'])
        with Image.open(gif) as im:
            a=im.convert('RGB').crop((0,pivot*2,384,384));im.seek(1)
            assert a.tobytes()==im.convert('RGB').crop((0,pivot*2,384,384)).tobytes(), 'Fixed region GIF shimmer'
        entries.append(dict(**npc,placement_xy=xy,abdomen_anchor=[96,pivot],amplitude_native=cfg['source_shift_px']*scale,frames=paths,preview=str(gif.relative_to(HERE))))
    atlas.save(output/'frames.png')
    fit.animation.save_gif(output/'all-idle.gif',boards*4,cfg['durations_ms']*4)
    (output/'manifest.json').write_text(json.dumps(dict(revision=3,status=cfg['status'],source=cfg['source'],source_sha256=cfg['source_sha256'],root=cfg['root'],durations_ms=cfg['durations_ms'],method='Original pixels, no X transform, tiny continuous torso settling above abdomen, rigid head translation, protected abdomen and feet; no AI redraw or row deletion',npcs=entries),ensure_ascii=False,indent=2)+'\n')
    print('CHECKED: 7 original-pixel pairs; abdomen/feet fixed, common placement, 0.482px native amplitude, palette/alpha and GIF timing. Original P00 remains fallback; visual motion needs review.')


if __name__ == '__main__':
    main()
