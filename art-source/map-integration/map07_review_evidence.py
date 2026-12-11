"""Review diagrams from native module composition and measured existing actor rectangles."""
import json,sys
from pathlib import Path
from PIL import Image,ImageDraw
import export_map07 as base
from export_map07_height import PREVIEW
ROOT=base.ROOT

def diagrams(metrics_path):
    metrics=base.read(metrics_path);boss=next(q for q in metrics if q['id']=='arena-141');p=boss['poses'][0]
    environment=Image.open(PREVIEW/'review/environment.png').convert('RGBA')
    with Image.open(ROOT/'apps/client-unity/Assets/GameArt/Probes/CombatArena/mob-141.png') as sheet:
        x,y,w,h=p['rect'];pose=sheet.crop((int(x),int(sheet.height-y-h),int(x+w),int(sheet.height-y)))
    scale=boss['visualScale'];pose=pose.resize((round(w*scale),round(h*scale)),Image.Resampling.NEAREST)
    bx,by=16056,2520;px,py=p['pivot'];view=environment.copy();view.alpha_composite(pose,(round(bx-px*scale),round(by-(h-py)*scale)))
    dr=ImageDraw.Draw(view)
    for a,b,offset,color in [(13968,18144,0,'#efd589'),(14616,17496,-110,'#8ad8cd'),(15576,16536,-220,'#f99b7d'),(15432,16680,-330,'#e7b6ff'),(15528,16584,-440,'#bce09a')]:
        dr.line((a,by+offset,b,by+offset),fill=color,width=7)
    # Full native sprite canvas (including transparent effect margins) and analytical status box.
    dr.rectangle((bx-px*scale,by-(h-py)*scale,bx+(w-px)*scale,by+py*scale),outline='#ffffff',width=4)
    sw,sh=[v*scale*96 for v in boss['statusSize']];dr.rectangle((bx-sw/2,by-sh,bx+sw/2,by),outline='#f9c87f',width=4)
    board=Image.new('RGB',(1900,1120),'#202e35');dr=ImageDraw.Draw(board)
    labels=['BOSS COURT / STATIC NATIVE VISUAL ONLY / NOT AI OR COMBAT ACCEPTANCE',
      'Gold: flat court 145.5..189u = 43.5u | Teal: combat disk X152.25..182.25u (radius15)',
      'Red: original +/-5u walk/leash translated to162.25..172.25 | Purple: aggro +/-6.5u | Green: DiaChan +/-5.5u',
      'Boss141 scale1.15 unchanged | visual canvas4.75573x3.01875u | status3.01875x2.25208u | no body Collider2D',
      'Feet pivot198,36px at PPU96: native sprite extends0.43125u below feet. White=canvas; orange=analytical status.',
      'Court extends6.75u beyond each edge of the15u disk. Rock zones +/-1.6u around actual targets; no new clamp.',
      'Camera test checks full static canvas at both melee sides; distant15u edge cannot show player+Boss together at5.625 ortho.',
      'Normal walk+max Linh Bien status stay west of145.5u. Boss retains60s local respawn; original proposal900s is not applied.']
    for i,t in enumerate(labels):dr.text((18,14+i*26),t,fill='white')
    board.paste(view.crop((13968,1200,18144,3048)).resize((1872,828),Image.Resampling.NEAREST),(14,246))
    base.shared.write_if_changed(PREVIEW/'review/boss-court-audit.png',base.shared.png(board))
    # Same-X actor at both independent standing floors; opaque support body stays intact.
    r=base.renderer();data=r.load();data['layout']=base.read(PREVIEW/'layout.json')
    board=Image.new('RGBA',(2304,1960),'#263840');dr=ImageDraw.Draw(board)
    dr.text((18,15),'TWO OVERLAPS / native H01 on each floor / opaque earth, no body collider, no dropthrough',fill='white')
    for row,q in enumerate(data['layout']['overlap_regions']):
        x=q['sample_x'];lower=q['lower_y_px'];upper=q['upper_y_px'];rect=(x-576,lower-744,x+576,lower+192)
        for col,feet_y in enumerate([upper,lower]):
            crop=environment.crop(rect);r.shared.actor_at(crop,data['actor'],data['anchor'],[576,feet_y-rect[1]])
            c=ImageDraw.Draw(crop);c.line((0,upper-rect[1],1151,upper-rect[1]),fill='#6ce1c7',width=4);c.line((0,lower-rect[1],1151,lower-rect[1]),fill='#efbe7f',width=4)
            c.text((14,14),q['id']+(' UPPER' if col==0 else ' LOWER')+f' / floor gap{(lower-upper)/96:.2f}u',fill='white')
            board.alpha_composite(crop,(col*1152,72+row*936))
    base.shared.write_if_changed(PREVIEW/'review/two-overlap-audit.png',base.shared.png(board))
    audit=dict(status='REVIEW_PENDING_STATIC_SPACE_ONLY',definition='arena-141',scale=scale,bodyCollider2DCount=0,
      feetPivotPx=p['pivot'],ppu=p['ppu'],visualCanvasU=[w*scale/96,h*scale/96],visualAboveFeetU=(h-py)*scale/96,visualBelowFeetU=py*scale/96,
      statusSizeU=[v*scale for v in boss['statusSize']],hitGeometrySource='BambooProbeCombatSession.cs:811-852',
      skills=[dict(id='Basic',telegraph=.3,cooldown=1.8,power=1,dx=2.1,facingBackAllowance=.45,dy=1.35),dict(id='NhamTrao',telegraph=.5,cooldown=2.5,power=1.2,forward=[-.35,2.95],dy=1.45),dict(id='DiaChan',telegraph=1,cooldown=6,power=1.5,dx=5.5,jumpSafeAbove=.55),dict(id='NhamThachRoi',telegraph=1.2,cooldown=8,power=1.8,targets=3,dx=1.6,dy=1.6,minCenterSeparation=2)],
      court=dict(x=[145.5,189],y=15.75,width=43.5,home=[167.25,15.75],walk=[162.25,172.25],combatRadius=15,edgeMarginBeyondDisk=6.75),
      implementation='Existing pure BossEncounterState and local BambooProbeCombatSession; no online authoritative World Boss proof',
      questCredit='Current Q12 Boss step and arena-141 ID + IsBoss; QuestSession receives OnMobDied. Contribution ledger exists in domain but current local quest callback does not apply an online threat/contribution threshold.',
      respawn=dict(localSeconds=60,artworkProposalSeconds=900,action='Preserve current code'),
      limitations=['Static proxy uses only native first idle sprite and definition scale; no AI, collider, damage, HP, telegraph, or reward fixture added.','Camera world width depends on aspect; full15u disk not simultaneously visible with unchanged5.625u ortho. Close combat canvas validated separately.','Multiplayer rock-zone placement and realtime combat/crowding remain gameplay-review work.'])
    base.write(PREVIEW/'boss-audit.json',audit)
if __name__=='__main__':diagrams(Path(sys.argv[1]))
