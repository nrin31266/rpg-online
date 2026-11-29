"""Build the three selected armor sets with the reviewed VoPhuc compositor."""
import hashlib
from PIL import Image, ImageDraw
import build as fit

SETS={'hac-giap':'HacGiap','xich-diem':'XichDiem','kim-long':'KimLong'}


def load_sets():
    _,heads,_,_,_,_,_=fit.load()
    return {slug:fit.load(fit.ROOT/'art/characters/player'/slug/'source/alignment.json',heads) for slug in SETS}


def overview(sets):
    target=fit.ROOT/'art/characters/player/comparison';target.mkdir(exist_ok=True)
    board=Image.new('RGB',(1536,820),fit.BG);draw=ImageDraw.Draw(board)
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
    frames=[]
    run_report=dict(poses=list(range(2,7)),sample_ms=fit.animation.RUN_POSE_MS,source_default_tick_ms=fit.animation.NSO_TICK_MS,ground_y=164,
                    nso_reference_ground_y=603,nso_reference_lower_bottom_y=[],outfits={})
    _,_,_,_,nso,ref,_=base
    for pose in range(2,7):
        lower=next(d for d in nso.actor(pose,*ref[:2],weapon=12)['draws'] if d['role']=='lower')
        run_report['nso_reference_lower_bottom_y'].append(lower['y']+nso.image_for(lower).getbbox()[3])
    for slug,(_,heads,bodies,*_) in all_sets.items():
        run_report['outfits'][slug]=dict(clearance_px=[164-bodies[p]['layer'].getbbox()[3] for p in range(2,7)],
            heads={f'h{hid:02}':[fit.neck_metrics(bodies[p],hid,heads) for p in range(2,7)] for hid in fit.HEADS})
    fit.write_json(target/'run-measurements.json',run_report)
    sheet=Image.new('RGB',(1920,1640),fit.BG);sd=ImageDraw.Draw(sheet)
    for pose in range(2,7):
        board=Image.new('RGB',(1536,820),fit.BG);draw=ImageDraw.Draw(board)
        for col,(slug,(_,heads,bodies,_,nso,ref,_)) in enumerate(all_sets.items()):
            for row,weapon in enumerate((12,14)):
                frame=nso.actor(pose,*ref[:2],weapon=weapon)
                image,_=fit.render_pose(bodies[pose],1,heads,frame,nso)
                bg=Image.new('RGBA',image.size,fit.BG);bg.alpha_composite(image)
                tile=bg.crop((64,30,256,222)).resize((384,384),Image.Resampling.NEAREST).convert('RGB')
                ImageDraw.Draw(tile).line((0,328,383,328),fill='#8291a5')
                board.paste(tile,(col*384,row*410+24))
                gap=run_report['outfits'][slug]['clearance_px'][pose-2]
                draw.text((col*384+5,row*410),f'{slug} P{pose:02} gap{gap}px '+('sword' if row==0 else 'bow'),font=fit.FONT,fill='white')
                if row==0:
                    sheet.paste(tile,((pose-2)*384,col*410+24))
                    sd.text(((pose-2)*384+5,col*410),f'{slug} P{pose:02} gap{gap}px',font=fit.FONT,fill='white')
        frames.append(board)
    sheet.save(target/'four-outfits-running.png')
    fit.animation.save_gif(target/'four-outfits-running.gif',frames,fit.animation.RUN_POSE_MS)
    for hid in fit.HEADS:
        sheet=Image.new('RGB',(1536,len(fit.animation.POSES)*410),fit.BG);draw=ImageDraw.Draw(sheet)
        for col,(slug,(_,heads,bodies,*_)) in enumerate(all_sets.items()):
            for row,pose in enumerate(fit.animation.POSES):
                image,_=fit.actor(bodies[pose],hid,heads)
                tile=Image.new('RGBA',(192,192),fit.BG);tile.alpha_composite(image)
                ImageDraw.Draw(tile).line((0,164,191,164),fill='#8291a5')
                sheet.paste(tile.convert('RGB').resize((384,384),Image.Resampling.NEAREST),(col*384,row*410+24))
                draw.text((col*384+5,row*410),f'{slug} H{hid:02} P{pose:02}',font=fit.FONT,fill='white')
        sheet.save(target/f'h{hid:02}-all-poses.png')
    # Reuse reviewed demos and enforce the same phase clock for the four outfits.
    for kind in ('movement','sword-basic','bow-basic'):
        columns=[];clock=None
        for slug in all_sets:
            frames=[];durations=[]
            with Image.open(target.parent/slug/'demo'/f'{kind}.gif') as gif:
                for index in range(gif.n_frames):
                    gif.seek(index);durations.append(gif.info['duration'])
                    image=gif.convert('RGB')
                    if kind=='movement':image=image.crop((0,0,320,430))
                    else:image=image.resize((480,260),Image.Resampling.NEAREST)
                    tile=Image.new('RGB',(image.width,image.height+28),fit.BG);tile.paste(image,(0,28))
                    ImageDraw.Draw(tile).text((5,3),slug,font=fit.FONT,fill='white');frames.append(tile)
            if clock is None:clock=durations
            else:assert durations==clock,('Outfit phase mismatch',kind,slug)
            columns.append(frames)
        panels=[]
        for index in range(len(clock)):
            w,h=columns[0][index].size;panel=Image.new('RGB',(w*4,h),fit.BG)
            for col,frames in enumerate(columns):panel.paste(frames[index],(col*w,0))
            panels.append(panel)
        fit.animation.save_gif(target/f'four-outfits-{kind}.gif',panels,clock)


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
            originals='art/characters/player/source/provenance.json',heads='art/characters/player/head-anchors.json',
            builder='art/characters/player/source/build_armors.py',weapon_atlas='../vo-phuc/weapon-atlas.png',
            weapon_policy='NSO locked; use repaired grips and original effects; no new weapon generation',
            coverage='26 poses x H06/H01/H04; both directions locomotion; sword/bow stand/fly; source hit/death fixture',
            tools='Python/Pillow; no AI generation',native_scale=114/229))
        print(f'Built {slug}:26 poses x3 heads, shared NSO sword/bow',flush=True)
    overview(sets)


if __name__=='__main__':main()
