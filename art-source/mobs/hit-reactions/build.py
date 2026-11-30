"""Normalize the selected four-mob reaction board; never repaint the living poses."""
from collections import deque
from functools import lru_cache
import hashlib
import importlib.util
from pathlib import Path

from PIL import Image

HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
SOURCE_SHA='c853acae3361ba9145ffc8ee7e37fbd8fae376b6eb57eeac13e4aaa3ce03232f'
SCALE=1/3
CELLS={'53':(160,100,500,470),'131':(800,100,1260,480),
       '134':(150,680,520,1080),'178':(700,680,1270,1070)}


@lru_cache(None)
def rules():
    spec=importlib.util.spec_from_file_location('hl_hit_components',ROOT/'art/mods/0/tools/build.py')
    module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)
    return module,module.pixel_reference()


@lru_cache(None)
def source():
    path=HERE/'source.png'
    assert hashlib.sha256(path.read_bytes()).hexdigest()==SOURCE_SHA,'Selected reaction source changed'
    return Image.open(path).convert('RGB')


@lru_cache(None)
def isolate(mid):
    parts,_=rules();crop=source().crop(CELLS[mid]);w,h=crop.size
    data=list(crop.get_flattened_data());background=[]
    for y in range(h):
        samples=[data[y*w+x] for x in (*range(12),*range(w-12,w))]
        background.append(tuple(sorted(c[k] for c in samples)[len(samples)//2] for k in range(3)))
    removed=bytearray(w*h);queue=deque()
    def push(i):
        if not removed[i] and max(abs(data[i][k]-background[i//w][k]) for k in range(3))<=9:
            removed[i]=1;queue.append(i)
    for x in range(w):push(x);push((h-1)*w+x)
    for y in range(h):push(y*w);push(y*w+w-1)
    while queue:
        i=queue.popleft();x,y=i%w,i//w
        for j,valid in ((i-1,x>0),(i+1,x+1<w),(i-w,y>0),(i+w,y+1<h)):
            if valid:push(j)
    mask=Image.frombytes('L',(w,h),bytes(0 if v else 255 for v in removed))
    groups=[g for g in parts.components(mask) if len(g)>=24]
    assert groups and len(groups[0])>10000,'Missing reaction body'
    masks=[];alpha=bytearray(w*h)
    for group in groups:
        values=bytearray(w*h)
        for i in group:values[i]=alpha[i]=255
        masks.append(Image.frombytes('L',(w,h),bytes(values)))
    crop=crop.convert('RGBA');crop.putalpha(Image.frombytes('L',(w,h),bytes(alpha)))
    return crop,masks


def project(image,cell,mode):
    atlas=Image.new(mode,source().size)
    atlas.paste(image,tuple(cell[:2]))
    return atlas.resize(tuple(round(n*SCALE) for n in atlas.size),Image.Resampling.LANCZOS)


def normalize(mid,originals):
    parts,pixels=rules();mid=str(mid);cell=CELLS[mid]
    crop,masks=isolate(mid);old=originals[-1]
    oldgroups=parts.components(old.getchannel('A'))
    oldbox=parts.box_for(oldgroups[0],old.width)
    whole=project(crop,cell,'RGBA')
    native_masks=[project(mask,cell,'L').point(lambda a:255 if a>=128 else 0) for mask in masks]
    promoted=[]
    # Preserve a subpixel source fleck at its mapped peak, without enlarging the body or FX.
    for i,mask in enumerate(native_masks):
        if mask.getbbox():continue
        filtered=project(masks[i],cell,'L');values=list(filtered.get_flattened_data())
        peak=max(range(len(values)),key=values.__getitem__)
        assert values[peak]>0,'Reaction fleck vanished during filtering'
        mask.putpixel((peak%mask.width,peak//mask.width),255);promoted.append(i)
    bodybox=native_masks[0].getbbox();assert bodybox
    root_ratio=(old.width//2-oldbox[0])/(oldbox[2]-oldbox[0])
    shift=[old.width//2-round(bodybox[0]+root_ratio*(bodybox[2]-bodybox[0])),oldbox[3]-bodybox[3]]
    boxes=[mask.getbbox() for mask in native_masks]
    left=min(b[0]+shift[0] for b in boxes);right=max(b[2]+shift[0] for b in boxes)
    top=min(b[1]+shift[1] for b in boxes)
    extra_x=max(0,3-left,right+3-old.width)
    extra_top=max(0,3-top)
    size=(old.width+2*extra_x,old.height+extra_top)
    shift=[shift[0]+extra_x,shift[1]+extra_top]
    placed=Image.new('RGBA',size);placed.alpha_composite(whole,tuple(shift))
    output_masks=[]
    for mask in native_masks:
        out=Image.new('L',size);out.paste(mask,tuple(shift));output_masks.append(out)
    all_alpha=Image.new('L',size)
    for mask in output_masks:all_alpha.paste(255,(0,0),mask)
    placed.putalpha(all_alpha)
    # Keep the old common body palette; add white/gray tears and a few faded material colors.
    colors=sorted({c[:3] for image in originals for c in image.get_flattened_data() if c[3]})
    colors+= [(248,248,244),(224,224,221),(196,196,195),(20,20,26)]
    flecks=[]
    for mask in output_masks[1:]:
        flecks.extend(c[:3] for c,a in zip(placed.get_flattened_data(),mask.get_flattened_data()) if a)
    if flecks:
        swatch=Image.new('RGB',(len(flecks),1));swatch.putdata(flecks)
        reduced=swatch.quantize(colors=min(12,len(set(flecks))),dither=Image.Dither.NONE)
        colors+=list(zip(*[iter(reduced.getpalette()[:len(reduced.getcolors())*3])]*3))
    colors=list(dict.fromkeys(colors));assert len(colors)<=256
    palette=Image.new('P',(1,1));palette.putpalette([v for c in colors for v in c]+list(colors[0])*(256-len(colors)))
    result=pixels.pixel_image(placed,palette,outline=False)
    body=placed.copy();body.putalpha(output_masks[0])
    body=pixels.pixel_image(body,palette,outline=True)
    result.paste(body,(0,0),output_masks[0])
    result.paste((0,0,0,0),(0,0),all_alpha.point(lambda a:0 if a else 255))
    box=result.getbbox();assert min(box[:2])>=3 and size[0]-box[2]>=3 and size[1]-box[3]>=3
    counts=[sum(bool(a) for a in mask.get_flattened_data()) for mask in output_masks]
    assert all(counts),'An authored reaction component was lost'
    body_out=output_masks[0].getbbox()
    assert abs((body_out[3]-body_out[1])-(oldbox[3]-oldbox[1]))<=2,'Reaction body shrunk or grew'
    assert body_out[3]-size[1]==oldbox[3]-old.height,'Ground/body root moved'
    return result,dict(source_cell=list(cell),master_size=list(source().size),native_master_size=[round(n*SCALE) for n in source().size],
        uniform_scale=SCALE,resampling='Lanczos / common master phase',alpha_cutoff=128,
        palette_hex=[bytes(c).hex() for c in colors],palette_scope='original shared body colors + white/gray tears + faded material flecks',
        outline='character pixel_image / native 1px on body only; retain colored flecks',
        root_px=[size[0]//2,size[1]],reference_root_px=[old.width//2,old.height],
        reference_body_bbox=oldbox,body_bbox=list(body_out),content_bbox=list(box),paste_px=shift,
        source_components=len(masks),native_component_pixels=counts,promoted_subpixel_flecks=promoted,
        background='edge-connected row-median charcoal / tolerance9; discard source specks <24px')
