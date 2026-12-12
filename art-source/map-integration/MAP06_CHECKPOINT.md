# Map06 — checkpoint Xích Nham Cốc

**GAMEPLAY_APPROVED — người dùng trực tiếp nghiệm thu, phê duyệt ngày2026-12-11.**
Cho phép checkpoint riêng Map06 trên `Son-world-maps`; không sửa artwork,
geometry hoặc gameplay đã duyệt. Không đưa Map07 vào commit này.

## Phạm vi đã chốt

- `xich-nham-coc-approved-v2`, chính xác Height V1;18432×3744px/PPU96/192×39u.
- Ba overlap, thân đá kín và mặt đứng độc lập;27 solid spans gộp11 collider
  để sửa seam,48 one-way spans merge thành26, tổng40 collider kể cả bounds.
- Module-only, palette/layer/Huyền Môn giữ nguyên;0 RGBA pixel khác giữa native
  gameplay environment, approved-v2 và Height V1. Không panorama làm sprite.
-22 actor gốc:9 Đoạt Mạch Tặc Lv13 và13 Xích Nham Lực Sĩ Lv16, giữ identity,
  definition/animation, spawn-group, AI/stats/EXP/loot/drop và respawn25s.
- Q10/Q11, một SealPlacement_3, Huyền Môn EdgeExit Lv15/Q11 completed,
  portal05↔06↔07, SafeAnchor và native revive đã đạt. Hai điểm ấn Map04/05
  và NPC quest không thay binding. Map07 vẫn NSO097; không thêm SpecialGate.
- Hai loại mob tiếp tục dùng artwork NSO hiện hành hợp lệ; art Huyền Lộ mới
  còn thiếu, không marker/placeholder hoặc đổi identity.

Chi tiết: [gameplay](MAP06_GAMEPLAY.md), [approval](../../art/maps/xich-nham-coc-approved-v2/approval.json),
[verification](exports/xich-nham-coc-approved-v2/verification.json).

## Kết quả kiểm thử được tái sử dụng

Full PlayMode134/134 PASS,0 FAIL/0 SKIP,2472.701s,
jobc590107166a4406ba50243e7d347d926; gồm đủ116 ca checkpoint Map05 cũ.
EditMode11/11 PASS; Python Map05/06 regression23/23 PASS, source20/20 PASS.
Rebuild thật9/9 zone khớp bounds/collider/polygon/tile/roster/spatial.22 actor
giữ GlobalObjectId;8 zone ngoài06 giữ serialized component/spawn data; chỉ4 vị
trí06 và2 return destinations thay.0 missing script/reference/review rig.

Scene đầu checkpoint byte-exact với saved snapshot dùng trước lượt Full PASS;
không Unity source hoặc asset nào có modification time sau lúc bắt đầu full run.
Checkpoint chỉ đổi approval/status, dependency/source hashes đi kèm, test metadata
Python và documentation; không đổi C#, geometry, commands, pixel hoặc gameplay
binding. Vì vậy không chạy lại134 ca chỉ để tạo commit. Chạy lại kiểm tra liên
quan metadata/locks và repository gate; không yếu assertion/tolerance/skip.

Các lỗi harness trước full đã sửa trong lượt gameplay và full đã bao phủ:
fixture đặt chân giữ combat state thay vì reset; traversal dừng trước EdgeExit
thật, còn gate/portal được kiểm với eligibility thật. Không thay gameplay.

## Bảo toàn và tính tái dựng

Approved-v1, toàn Height V1, source/helper locked giữ byte/hash. Map01–05,
Map07/08, Sandbox, shared camera/movement/input bảo toàn ngoài hai destination
nối về06. Năm font SDF và packages-lock.json đã dirty giữ nguyên byte đầu lượt,
không restore/stage. DEV Lv16/Q11/kit chỉ trong runtime; đã thoát Play an toàn,
scene Edit mode sạch, không lưu fixture.

Rebuild kiểm tra dùng builder thật, rồi trả đúng saved scene bytes để giữ fileIDs
và sáu output atlas/palette do chính rebuild phát sinh từ backup memory; không
đụng cache hoặc dữ liệu người dùng. Kiểm checkout/index tách biệt phải có đủ
module, source dependencies và LFS payload, không dựa vào artifacts/macos-dev
hoặc file Map07 chưa commit. Python dùng wrapper macOS hiện có từ bên ngoài
snapshot; không tạo environment mới hoặc cài dependency.

Chạy repository checks đúng workflow: links, tooling tests, GUID/meta, file guard,
whitespace và LFS. Kiểm riêng untracked/staged JSON/scene >500KB; chỉ hai scene
review Map06 được exact-path allowlist, PNG theo LFS sẵn có. Không đổi threshold,
validator, workflow hoặc LFS policy. Raw log/capture/XML/cache không vào commit;
chỉ giữ evidence/provenance đã chọn và bị khóa trong pipeline.

## Commit và CI

Commit đề xuất: `feat(world): integrate Xich Nham Coc with quest and gate bindings`.
Chỉ Map06 và consumer/pipeline/test/docs cần thiết; main/Son-world-mobs không đổi.
Git SSH giữ nguyên. `gh auth status` xác nhận VanSonNek; repository WRITE.
Sau push, dùng `gh run list/view/watch` kiểm đúng SHA, cả Ubuntu/Windows PASS,
local/remote HEAD khớp, ahead/behind0/0 và LFS upload đầy đủ. Không force push,
merge hoặc tạo nhánh mới. CI là bước sau commit; không suy PASS từ checks local.

Chỉ khi checkpoint và CI đều PASS mới triển khai review độc lập Map07. Scope
tiếp theo là artwork/physics/height và audit sân Boss; chưa promote Map07 hoặc
thay NSO mock/roster/binding Map07 trong CombatArena, không triển khai Map08.

Kiểm chứng checkpoint mới: EditMode11/11 PASS13.715s; Python23/23 PASS93.819s;
rebuild9/9 PASS; native parity0 pixel; checksum10 ledger/1268 mục PASS.
GUID/meta imported3425 file0 lỗi/0 cảnh báo; native Console0 error,1 warning
Unity AI Account API timeout ngoài gameplay. Snapshot staged6735 file,3340
LFS payload,1,187,145,074 byte; tooling7/7 và Python23/23 PASS, guard/links/
promotion verify/source verify được kiểm trong checkout này. Snapshot chưa import
có0 lỗi/113 cảnh báo package-reference; không coi đó là runtime failure.
Tập stage chính xác206 file;6 file font/lock được loại. CI vẫn xác minh sau push.
