"""Export selected borrowed-demo fragments for the local visual rehearsal only."""
import hashlib
import importlib.util
import json
import math
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT/'art/non-map/skills/probe'
SELECTED = [(0,'Tân Lữ — chém thường'),(1,'Thanh Phong Trảm'),(46,'Phần Viêm Trảm'),(64,'Thiên Cương Kiếm Khí'),(17,'Linh Vũ Tiễn'),(61,'Tam Tinh Tiễn'),(67,'Huyền Băng Tiễn')]


def main():
    timing_source=json.loads((OUT/'timing-source.json').read_text())
    spec = importlib.util.spec_from_file_location('player_fit',ROOT/'art/characters/player/source/build.py')
    fit = importlib.util.module_from_spec(spec); spec.loader.exec_module(fit)
    data, heads, bodies, weapons, nso, reference, _ = fit.load()
    extra_sources=[]
    original_fragment=nso.fragment
    def source_fragment(image_id):
        if str(image_id) in nso.ASSETS['fragments']:return original_fragment(image_id)
        stored=OUT/'source-fragments'/f'{image_id}.png'
        if not stored.exists():
            local=ROOT/f'research/SRC NSOACE FIX/Data/Img/Small/3/Small{image_id}.png'
            assert local.exists(),f'Missing original arrow direction fragment {image_id}'
            stored.parent.mkdir(parents=True,exist_ok=True);stored.write_bytes(local.read_bytes())
        record=dict(id=image_id,file=str(stored.relative_to(ROOT)),sha256=hashlib.sha256(stored.read_bytes()).hexdigest(),origin=f'research/SRC NSOACE FIX/Data/Img/Small/3/Small{image_id}.png')
        if record not in extra_sources:extra_sources.append(record)
        return Image.open(stored).convert('RGBA')
    nso.fragment=source_fragment
    # User-approved rehearsal aim is the target's center, independent of nameCS's lower-quarter aim.
    nso.AIM_OFFSETS[0]=(0,-nso.mob_image(0,0).height//2)
    OUT.mkdir(parents=True,exist_ok=True)
    sprites, images, profiles = [], [], []
    def sprite(image):
        digest = hashlib.sha256(image.tobytes()+str(image.size).encode()).hexdigest()
        for i, entry in enumerate(sprites):
            if entry['hash']==digest:return i
        i=len(sprites);sprites.append(dict(name=f'fragment_{i}',hash=digest));images.append(image);return i
    outfit_maps={slug:json.loads((ROOT/f'art/characters/player/{slug}/atlas.json').read_text()) for slug in ('vo-phuc','hac-giap','xich-diem','kim-long')}
    for index,(paint,label) in enumerate(SELECTED):
        with Image.open(nso.HERE/'combat'/f'{nso.PAINTS[paint]}.gif') as clip:
            for sample in range(clip.n_frames):
                clip.seek(sample);assert clip.info['duration']==100
        cooldown=next(s for s in timing_source['skills'] if s['paint']==paint)
        profile=dict(paint=paint,label=label,bow=index>=4,cooldown=cooldown['cooldownMs']/1000,iconFile=next(str(p.relative_to(ROOT)) for p in (ROOT/'art/non-map/skills/icons').glob(f'SKILL-{index+1:03d}_*.png')),stand=[],fly=[])
        for branch in ('stand','fly'):
            if not reference[4][paint][branch]:continue
            _,frames,timing=nso.encounter(paint,0,1,*reference[:5],branch)
            origin=timing['source_origin']
            pose_count=len(reference[4][paint][branch])
            for step,frame in enumerate(frames):
                pose=frame['render_pose'];assert pose in bodies
                has_pose=step<pose_count
                draws=[];outfits=[]
                for draw in frame['draws']:
                    if not (draw['role'].startswith('source-vfx') or draw['role'] in ('projectile','target-impact','mob')):continue
                    # nameBK.r clears attached channels after the pose sequence; impact has its own lifetime.
                    if not has_pose and draw['role'].startswith('source-vfx'):continue
                    image=nso.image_for(draw)
                    order={'mob':-1,'projectile':244,'target-impact':245}.get(draw['role'],240+int(draw['role'].rsplit('-',1)[1]) if draw['role'].startswith('source-vfx') else 240)
                    draws.append(dict(sprite=sprite(image),x=draw['x']-origin[0]+96,y=draw['y']-origin[1]+164,order=order,world=draw['role'] in ('mob','projectile','target-impact'),role=draw['role']))
                for slug,atlas in outfit_maps.items():
                    rec=next(p for p in atlas['poses'] if p['pose']==pose)
                    body=dict(bodies[pose],hands=rec['hands'],neck=rec['neck'],hip=rec['hip'],weapon_back_offset=atlas['weapon_fit']['weapon_back_offset'],weapon_action_offset=atlas['weapon_fit']['weapon_action_offset'])
                    _,places=fit.render_pose(body,1,heads,frame,nso,branch)
                    draws_for_outfit=[]
                    for place in places if has_pose else []:
                        image=fit.animation.weapon_image(place['image'],nso)
                        draws_for_outfit.append(dict(sprite=sprite(image),x=place['xy'][0],y=place['xy'][1],order=230 if place['role']=='weapon-action' else -1))
                    hand=has_pose and any(p['image'] in fit.animation.REPAIRED_WEAPONS and p['role']=='weapon-action' for p in places)
                    if paint==46 and has_pose and not draws_for_outfit:
                        # Paint 46 supplies the flame blades but lacks a held sword. Reuse the fitted hilt.
                        grip=fit.animation.WEAPON_HAND_SLOTS[244]
                        x,y=(joint-offset for joint,offset in zip(rec['hands']['b'],grip))
                        draws_for_outfit.append(dict(sprite=sprite(fit.animation.weapon_image(244,nso)),x=x,y=y,order=230))
                        hand=bool(rec.get('weapon_hand_front_rect'))
                    outfits.append(dict(id=slug,draws=draws_for_outfit,hand=hand))
                profile[branch].append(dict(pose=pose,hasPose=has_pose,draws=draws,outfits=outfits))
            impacts=[i for i,f in enumerate(profile[branch]) if any(d['role']=='target-impact' for d in f['draws'])]
            assert impacts and min(impacts)==min(timing['impact_steps'])
            assert sum(f['hasPose'] for f in profile[branch])==pose_count
            assert len(profile[branch])>0
            for flight in timing['projectile_samples'].values():
                target_x,target_foot=timing['target_feet'][0]
                target=(target_x,target_foot-nso.mob_image(0,0).height/2)
                centers=[(d['x']+nso.image_for(d).width/2,d['y']+nso.image_for(d).height/2) for d in flight]
                start=centers[0];dx,dy=target[0]-start[0],target[1]-start[1]
                assert math.dist(centers[-1],target)<=2,'Arrow must reach target center'
                assert max(abs(dx*(y-start[1])-dy*(x-start[0]))/math.hypot(dx,dy) for x,y in centers)<=4,'Arrow must not bend away from center aim'
                assert len({(d['image'],d['transform']) for d in flight})==1,'Stable arrow silhouette on fixed-target flight'
        assert profile['stand'] and profile['paint']==SELECTED[index][0]
        profiles.append(profile)
    # Variable-size rows avoid wasting a large fixed cell for tiny projectile fragments.
    x=y=row=0
    for entry,image in zip(sprites,images):
        assert image.width+4<=2048
        if x+image.width+4>2048:x=0;y+=row;row=0
        entry['rect']=[x+2,y+2,image.width,image.height];x+=image.width+4;row=max(row,image.height+4)
    atlas=Image.new('RGBA',(2048,y+row))
    for entry,image in zip(sprites,images):atlas.paste(image,tuple(entry['rect'][:2]))
    atlas.save(OUT/'fragments.png')
    for entry,image in zip(sprites,images):
        x,y,w,h=entry['rect'];assert atlas.crop((x,y,x+w,y+h)).tobytes()==image.tobytes()
    payload=dict(status='Local visual rehearsal: selected GIF cadence and local NSO maximum-rank cooldown; no damage/MP/status authority',sampleSeconds=.1,timingSource=timing_source,source='art-source/references/nso/manifest.json',sourceHash=hashlib.sha256((nso.HERE/'manifest.json').read_bytes()).hexdigest(),extraSources=extra_sources,sprites=sprites,profiles=profiles)
    (OUT/'catalog.json').write_text(json.dumps(payload,ensure_ascii=False,indent=2)+'\n')
    print(f'PASS: seven selected paints, {len(sprites)} unique fragments, source poses and lossless atlas verified.')


if __name__=='__main__':main()
