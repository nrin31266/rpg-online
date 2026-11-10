"""Build the three selected armor sets with the reviewed VoPhuc compositor."""
import hashlib
from PIL import Image, ImageDraw
import build as fit

SETS={'hac-giap':'HacGiap','xich-diem':'XichDiem','kim-long':'KimLong'}


def load_sets():
    _,heads,_,_,_,_,_=fit.load()
    return {slug:fit.load(fit.ROOT/'art/characters/player'/slug/'source/alignment.json',heads) for slug in SETS}


def overview(sets):
    target=fit.ROOT/'art/characters/player';board=Image.new('RGB',(1536,820),fit.BG);draw=ImageDraw.Draw(board)
    base=fit.load();all_sets={'vo-phuc':base,**sets}
    for col,(slug,(_,heads,bodies,_,nso,ref,_)) in enumerate(all_sets.items()):
        for row,(pose,weapon) in enumerate(((0,12),(14,14))):
            frame=(nso.actor(pose,*ref[:2],weapon=weapon) if pose==0 else
                   next(f for f in nso.action(16,*ref[:3],ref[4]) if f['pose']==pose))
            image,_=fit.render_pose(bodies[pose],1,heads,frame,nso)
            bg=Image.new('RGBA',image.size,fit.BG);bg.alpha_composite(image)
            board.paste(bg.crop((64,40,256,232)).resize((384,384),Image.Resampling.NEAREST).convert('RGB'),(col*384,row*410+24))
            draw.text((col*384+5,row*410),f'{slug} P{pose:02}',font=fit.FONT,fill='white')
    board.save(target/'four-outfits.png')
    frames=[]
    for pose in (0,1):
        board=Image.new('RGB',(1536,420),fit.BG);draw=ImageDraw.Draw(board)
        for col,(slug,(_,heads,bodies,_,nso,ref,_)) in enumerate(all_sets.items()):
            frame=nso.actor(pose,*ref[:2],weapon=12);image,_=fit.render_pose(bodies[pose],1,heads,frame,nso)
            bg=Image.new('RGBA',image.size,fit.BG);bg.alpha_composite(image)
            board.paste(bg.crop((64,40,256,232)).resize((384,384),Image.Resampling.NEAREST).convert('RGB'),(col*384,24))
            draw.text((col*384+5,0),slug,font=fit.FONT,fill='white')
        frames.append(board)
    fit.animation.save_gif(target/'four-outfits-idle.gif',[frames[p] for p in fit.animation.IDLE_POSES]*4,100)


def main():
    sets=load_sets()
    for slug,(data,heads,bodies,weapons,nso,reference,_) in sets.items():
        out=fit.ROOT/'art/characters/player'/slug/'demo';out.mkdir(parents=True,exist_ok=True)
        fit.export(data,heads,bodies,weapons,out)
        fit.quality_audit(bodies,heads,nso,reference,out/'pixel-quality.png')
        fit.fit_review(bodies,heads,nso,reference,out,revision=data['revision'],baseline_revision=0)
        fit.carry_audit(bodies,heads,nso,reference,fit.ROOT/'artifacts/character-concepts'/slug/'carry-fit.png')
        fit.movies(data,heads,bodies,weapons,nso,reference,out)
        # Measurements and provenance stay next to each selected output; source PNGs are shared once.
        fit.write_json(out.parent/'source/provenance.json',dict(outfit=SETS[slug],status='modified user-selected artwork; local review; not imported',
            master=data['source'],master_sha256=hashlib.sha256((fit.HERE/data['source']).read_bytes()).hexdigest(),
            originals='art/characters/player/vo-phuc/source/provenance.json',heads='art/characters/player/head-anchors.json',
            builder='art/characters/player/vo-phuc/source/build_armors.py',weapon_atlas='../vo-phuc/weapon-atlas.png',
            weapon_policy='NSO locked; use repaired grips and original effects; no new weapon generation',
            coverage='26 poses x H01/H04/H05; both directions locomotion; sword/bow stand/fly; source hit/death fixture',
            tools='Python/Pillow; no AI generation',native_scale=114/229))
        print(f'Built {slug}:26 poses x3 heads, shared NSO sword/bow',flush=True)
    overview(sets)


if __name__=='__main__':main()
