"""Promote exactly the accepted Height V2 to a separately locked versioned package."""
import argparse,json,hashlib,copy
from pathlib import Path
from PIL import Image
import export_map05 as original
ROOT=original.ROOT;PREVIEW=original.PREVIEW.with_name('map05-height-v2');PACKAGE=ROOT/'art/maps/bach-van-nhai-approved-v2';OUTPUT=ROOT/'art-source/map-integration/exports/bach-van-nhai-approved-v2';VERSION='bach-van-nhai-approved-v2'
def sha(raw):return hashlib.sha256(raw).hexdigest()
def write(p,d):original.write(p,d)
def read(p):return original.read(p)
def lock_guard():
    original.guard();doc=read(PREVIEW/'exports/assembly.json')
    for p in doc['locks']:assert sha((ROOT/p['path']).read_bytes())==p['sha256'],p['path']
    assert read(PREVIEW/'verification.json')['status']=='REVIEW_PENDING'
    return doc

def promote():
    doc=lock_guard();PACKAGE.mkdir(parents=True,exist_ok=True);OUTPUT.mkdir(parents=True,exist_ok=True)
    previous=read(PACKAGE/'approval.json') if (PACKAGE/'approval.json').exists() else {}
    accepted=previous.get('gameplay_approval') if previous.get('runtime')=='GAMEPLAY_APPROVED' else None
    runtime='GAMEPLAY_APPROVED' if accepted else 'GAMEPLAY_REVIEW_PENDING'
    for name in ['layout.json','scene.json']:
        raw=(PREVIEW/name).read_bytes();p=PACKAGE/name
        assert not p.exists() or p.read_bytes()==raw,p;p.write_bytes(raw)
    # New approval metadata owns current state; accepted source IDs/status are provenance, not rewritten.
    history={str(p.relative_to(ROOT)):sha(p.read_bytes()) for base in [original.PACKAGE,PREVIEW,original.PREVIEW] for p in base.rglob('*') if p.is_file()}
    inputs=dict(doc['sourceLocks']);inputs.update({a['path']:sha((ROOT/a['path']).read_bytes()) for a in doc['assets']})
    outputs={};r=original.renderer();data=r.load();data.update(layout=read(PACKAGE/'layout.json'),scene=read(PACKAGE/'scene.json'),layers=None);data['layers']=r.layers(data)
    for phase in range(4):
        im=r.render(data,water_frame=phase,show_mobs=False);assert sha(im.tobytes())==doc['phaseRgbaSha256'][phase],phase
        p=PACKAGE/'review'/('panorama.png' if phase==0 else 'environment-phase-'+str(phase)+'.png');p.parent.mkdir(exist_ok=True);raw=original.shared.png(im);assert not p.exists() or p.read_bytes()==raw,p;p.write_bytes(raw);outputs[str(p.relative_to(ROOT))]=sha(raw)
    scope='User approved exact Height V2 artwork, geometry and movement; CombatArena integration authorized; '+('gameplay explicitly user-approved.' if accepted else 'gameplay acceptance remains pending.')
    approval=dict(version=VERSION,status='APPROVED_ARTWORK',reviewer='Người dùng',approved_date='2026-12-10',approved_from='map05-height-v2',approval_scope=scope,dimensions_px=[17280,4032],ppu=96,layout_sha256=sha((PACKAGE/'layout.json').read_bytes()),scene_sha256=sha((PACKAGE/'scene.json').read_bytes()),phase_rgba_sha256=doc['phaseRgbaSha256'],frame_seconds=.18,frame_count=4,history_sha256=history,input_sha256=inputs,locked_outputs=outputs,runtime=runtime,source_package='art/maps/bach-van-nhai (approved-v1 preserved byte-for-byte)')
    if accepted:approval['gameplay_approval']=accepted
    write(PACKAGE/'approval.json',approval)
    manifest=dict(id='bach-van-nhai',version=VERSION,status='APPROVED_ARTWORK',approved_from='map05-height-v2',dimensions=read(PACKAGE/'layout.json')['dimensions'],approval_sha256=sha((PACKAGE/'approval.json').read_bytes()),outputs=outputs,input_sha256=inputs,source_sha256={str(Path(__file__).relative_to(ROOT)):sha(Path(__file__).read_bytes())},runtime=runtime,module_only=True,gameplay_roster='13 arena-134 +12 arena-222; existing definitions, not baked into environment')
    write(PACKAGE/'manifest.json',manifest)
    (PACKAGE/'README.md').write_text('# Bạch Vân Nhai — approved-v2\n\nNgười dùng duyệt chính xác Height V2 ngày2026-12-10. Package versioned giữ approved-v1 và các preview cũ bất biến.\n\nLayout/scene giữ nguyên byte của Height V2. Bốn pha environment khớp RGBA của bản đã duyệt; module-only, PPU96, không actor/QA.\n\nGameplay: RUNTIME_STATUS. Xem `art-source/map-integration/MAP05_GAMEPLAY.md`.\n\nRebuild/verify: `artifacts/macos-dev/python art-source/map-integration/promote_map05_v2.py --verify`.\n'.replace('RUNTIME_STATUS',runtime),encoding='utf-8')
    # Copy the exact resolved operation graph; change only selection/provenance metadata.
    d=copy.deepcopy(doc);d['artworkVersion']=VERSION;d['role']='environment';d['approvalPath']=str((PACKAGE/'approval.json').relative_to(ROOT));d['sourceLocks'].update({str((PACKAGE/n).relative_to(ROOT)):sha((PACKAGE/n).read_bytes()) for n in ['approval.json','layout.json','scene.json']});d['locks']=[dict(path=p,sha256=h) for p,h in d['sourceLocks'].items()];write(OUTPUT/'assembly.json',d)
    p=read(PREVIEW/'exports/physics.json');p['layoutPath']=str((PACKAGE/'layout.json').relative_to(ROOT));p['layoutHash']=approval['layout_sha256'];p['runtimeStatus']=runtime;p['locks']=d['locks'];write(OUTPUT/'physics.json',p)
    ledger=dict(inputs);ledger.update({str(p.relative_to(ROOT)):sha(p.read_bytes()) for p in PACKAGE.rglob('*') if p.is_file() and p.name!='SHA256SUMS'});ledger[str(Path(__file__).relative_to(ROOT))]=sha(Path(__file__).read_bytes());(PACKAGE/'SHA256SUMS').write_text(''.join(h+'  '+p+'\n' for p,h in sorted(ledger.items())))
    verify();print('PASS promoted exact Height V2; approved-v1 and previews untouched')
def verify():
    a=read(PACKAGE/'approval.json');assert a['version']==VERSION and a['status']=='APPROVED_ARTWORK'
    for p,h in dict(a['input_sha256'],**a['history_sha256']).items():assert sha((ROOT/p).read_bytes())==h,p
    for line in (PACKAGE/'SHA256SUMS').read_text().splitlines():h,p=line.split('  ',1);assert sha((ROOT/p).read_bytes())==h,p
    for name in ['layout.json','scene.json']:assert (PACKAGE/name).read_bytes()==(PREVIEW/name).read_bytes(),name
    old=read(PREVIEW/'exports/assembly.json');new=read(OUTPUT/'assembly.json')
    for key in ['commands','assets','operations','phaseRgbaSha256','frameSeconds','frameCount']:assert old[key]==new[key],key
    r=original.renderer();data=r.load();data.update(layout=read(PACKAGE/'layout.json'),scene=read(PACKAGE/'scene.json'),layers=None);data['layers']=r.layers(data)
    for phase in range(4):
        im=r.render(data,water_frame=phase,show_mobs=False);assert sha(im.tobytes())==a['phase_rgba_sha256'][phase]
        path=PACKAGE/'review'/('panorama.png' if phase==0 else 'environment-phase-'+str(phase)+'.png');assert original.shared.png(im)==path.read_bytes(),path
    print('PASS four approved frames, exact accepted geometry/tapes, history and checksum locks')
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--verify',action='store_true');a=p.parse_args();verify() if a.verify else promote()
