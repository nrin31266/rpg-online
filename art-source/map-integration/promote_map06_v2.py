"""Promote the exact user-accepted Map06 Height V1 graph without reauthoring it."""
import argparse,copy,hashlib
from pathlib import Path
from PIL import Image
import export_map06 as base
ROOT=base.ROOT;PREVIEW=ROOT/'art-source/map-integration/previews/map06-height-v1';PACKAGE=ROOT/'art/maps/xich-nham-coc-approved-v2';OUTPUT=ROOT/'art-source/map-integration/exports/xich-nham-coc-approved-v2';VERSION='xich-nham-coc-approved-v2'
read=base.read;write=base.write
def sha(raw):return hashlib.sha256(raw).hexdigest()
def guard():
    base.guard();doc=read(PREVIEW/'exports/assembly.json')
    for lock in doc['locks']:assert sha((ROOT/lock['path']).read_bytes())==lock['sha256'],lock['path']
    assert read(PREVIEW/'verification.json')['technicalValidation']=='PASS'
    return doc
def promote():
    doc=guard();PACKAGE.mkdir(parents=True,exist_ok=True);OUTPUT.mkdir(parents=True,exist_ok=True)
    previous=read(PACKAGE/'approval.json') if (PACKAGE/'approval.json').exists() else {}
    gameplay=previous.get('gameplay_approval') if previous.get('runtime')=='GAMEPLAY_APPROVED' else None
    runtime='GAMEPLAY_APPROVED' if gameplay else 'GAMEPLAY_REVIEW_PENDING'
    for name in ['layout.json','scene.json']:
        raw=(PREVIEW/name).read_bytes();path=PACKAGE/name;assert not path.exists() or path.read_bytes()==raw,path;base.shared.write_if_changed(path,raw)
    image=base.shared.reconstruct(doc);assert sha(image.tobytes())==doc['phaseRgbaSha256'][0]
    with Image.open(PREVIEW/'review/environment.png') as im:assert im.convert('RGBA').tobytes()==image.tobytes()
    panorama=PACKAGE/'review/panorama.png';base.shared.write_if_changed(panorama,base.shared.png(image))
    history={str(p.relative_to(ROOT)):sha(p.read_bytes()) for folder in [base.PACKAGE,PREVIEW] for p in folder.rglob('*') if p.is_file()}
    inputs=dict(doc['sourceLocks']);inputs.update({a['path']:sha((ROOT/a['path']).read_bytes()) for a in doc['assets']})
    inputs['art-source/map-integration/MAP06_REVIEW.md']=sha((ROOT/'art-source/map-integration/MAP06_REVIEW.md').read_bytes())
    outputs={str(panorama.relative_to(ROOT)):sha(panorama.read_bytes())}
    approval=dict(version=VERSION,status='APPROVED_ARTWORK',reviewer='Người dùng',approved_date='2026-12-11',approved_from='map06-height-v1',approval_scope='Exact Height V1 artwork, layout, height and physics explicitly approved; CombatArena gameplay integration authorized; '+('gameplay explicitly user-approved.' if gameplay else 'gameplay review pending.'),dimensions_px=[18432,3744],ppu=96,layout_sha256=sha((PACKAGE/'layout.json').read_bytes()),scene_sha256=sha((PACKAGE/'scene.json').read_bytes()),phase_rgba_sha256=doc['phaseRgbaSha256'],frame_seconds=.18,frame_count=1,history_sha256=history,input_sha256=inputs,locked_outputs=outputs,runtime=runtime,source_package='art/maps/xich-nham-coc; approved-v1 preserved')
    if gameplay:approval['gameplay_approval']=gameplay
    write(PACKAGE/'approval.json',approval)
    write(PACKAGE/'manifest.json',dict(id='xich-nham-coc',version=VERSION,status='APPROVED_ARTWORK',approved_from='map06-height-v1',dimensions=read(PACKAGE/'layout.json')['dimensions'],approval_sha256=sha((PACKAGE/'approval.json').read_bytes()),outputs=outputs,input_sha256=inputs,source_sha256={str(Path(__file__).relative_to(ROOT)):sha(Path(__file__).read_bytes())},runtime=runtime,module_only=True,gameplay_roster='9 arena-222 Lv13 +13 arena-203 Lv16; existing actors/definitions/animations'))
    (PACKAGE/'README.md').write_text('# Xích Nham Cốc — approved-v2\n\nNgười dùng duyệt chính xác Height V1 ngày2026-12-11. Approved-v1 và preview giữ nguyên byte.\nCanvas18432×3744,PPU96,192×39u;3 overlap,11 merged lower solids,48 source one-way spans; không nước/lava/hazard.\nModule-only; layout/scene và operation graph giữ nguyên bản đã duyệt.\n\nGameplay: RUNTIME_STATUS. Xem [báo cáo](../../../art-source/map-integration/MAP06_GAMEPLAY.md).\n\nVerify: `artifacts/macos-dev/python art-source/map-integration/promote_map06_v2.py --verify`.\n'.replace('RUNTIME_STATUS',runtime))
    accepted=copy.deepcopy(doc);accepted.update(artworkVersion=VERSION,approvalPath=str((PACKAGE/'approval.json').relative_to(ROOT)))
    accepted['sourceLocks'].update({str((PACKAGE/n).relative_to(ROOT)):sha((PACKAGE/n).read_bytes()) for n in ['approval.json','layout.json','scene.json']});accepted['locks']=[dict(path=p,sha256=h) for p,h in accepted['sourceLocks'].items()];write(OUTPUT/'assembly.json',accepted)
    physics=read(PREVIEW/'exports/physics.json');physics.update(layoutPath=str((PACKAGE/'layout.json').relative_to(ROOT)),layoutHash=approval['layout_sha256'],runtimeStatus=runtime,locks=accepted['locks']);write(OUTPUT/'physics.json',physics)
    ledger=dict(inputs);ledger.update({str(p.relative_to(ROOT)):sha(p.read_bytes()) for p in PACKAGE.rglob('*') if p.is_file() and p.name!='SHA256SUMS'});ledger[str(Path(__file__).relative_to(ROOT))]=sha(Path(__file__).read_bytes());(PACKAGE/'SHA256SUMS').write_text(''.join(h+'  '+p+'\n' for p,h in sorted(ledger.items())))
    verify()
def verify():
    a=read(PACKAGE/'approval.json');assert a['version']==VERSION and a['status']=='APPROVED_ARTWORK'
    for p,h in dict(a['input_sha256'],**a['history_sha256']).items():assert sha((ROOT/p).read_bytes())==h,p
    for line in (PACKAGE/'SHA256SUMS').read_text().splitlines():h,p=line.split('  ',1);assert sha((ROOT/p).read_bytes())==h,p
    for name in ['layout.json','scene.json']:assert (PACKAGE/name).read_bytes()==(PREVIEW/name).read_bytes(),name
    old=read(PREVIEW/'exports/assembly.json');new=read(OUTPUT/'assembly.json')
    for key in ['commands','assets','operations','phaseRgbaSha256','frameSeconds','frameCount']:assert old[key]==new[key],key
    image=base.shared.reconstruct(new)
    with Image.open(PACKAGE/'review/panorama.png') as im:assert im.convert('RGBA').tobytes()==image.tobytes()
    assert sha(image.tobytes())==a['phase_rgba_sha256'][0]
    old=read(PREVIEW/'exports/physics.json');new=read(OUTPUT/'physics.json')
    for key in ['solids','oneWays','mergeCoplanarOneWays','water','cameraRect','samples','routes']:assert old[key]==new[key],key
    print('PASS exact accepted Height V1 graph/geometry/PNG, approved-v1/history/dependency locks,0 pixel difference')
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--verify',action='store_true');args=p.parse_args();verify() if args.verify else promote()
