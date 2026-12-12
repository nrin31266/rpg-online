# Map 02 — Thanh Trúc Viện

**APPROVED_ARTWORK — `thanh-truc-vien-approved-v2`.** Người dùng duyệt
`map02-height-v1` ngày2026-12-07. Panorama khớp tuyệt đối preview đã duyệt;
6912×2016,PPU96,12 surface mới và toàn bộ marker đồng bộ. Giữ nguyên58 module,
kiến trúc/background, hai overlap, sân giữa; không scale artwork/movement/camera.
Unity CombatArena tích hợp cục bộ ở trạng thái REVIEW_PENDING, chưa chứng minh online.

Approvalv1 và recipe cũ giữ tại `art-source/maps/thanh-truc-vien/approvals/`.
Approval.json sở hữu phiên bản hiện hành; bảng kiểm kê chung là snapshot lịch sử.
Renderer.py được giữ nguyên byte vì các map khác dùng chung helper này.

- [Toàn cảnh chính thức](review/panorama.png), [terrain](review/terrain-only.png).
- [Overview](review/overview.png), [QA surface/collision](review/qa.png),
  [H01 trên/dưới hai overlap](review/overlap-qa.png).
- Gameplay H01/P00 native1920×1080: [Tây](review/gameplay-west.png),
  [giữa](review/gameplay-center.png), [Đông](review/gameplay-east.png).
- Cận cảnh: [cổng](review/closeup-gate.png), [thân pháp](review/closeup-movement.png),
  [Q2](review/closeup-q2.png), [sân Bù Nhìn](review/closeup-dummy-yard.png),
  [Điện](review/closeup-class-hall.png). [Module hiện hành](review/modules-sheet.png).
- [Layout](layout.json), [scene](scene.json), [manifest](manifest.json),
  [approval](approval.json), [checksum](SHA256SUMS).
- [Nguồn, dependency và nhật ký cleanup](../../../art-source/maps/thanh-truc-vien/source.md).

## Nguồn chính thức và dependency

`layout.json`/`scene.json` là source bố cục hiện hành; một generator `draw_modules.py`
dựng58 PNG cục bộ đang dùng trong `sprites/`. Không gọi lại pipeline polish lịch sử,
không cần JSON/ảnh trước-sau hoặc NSO để render. Hai board overview/QA chỉ cập nhật
nhãn duyệt; bảng module bỏ4 module không dùng. Artwork trong map giữ nguyên.
`training_plaque` vẫn giữ vì bỏ nó làm thay đổi pixel panorama, dù biển mới phủ
phần lớn biển cũ. Mọi dependency còn lại được kiểm bằng reference và SHA256.

- **Forest Kit 01:** tham chiếu trực tiếp21 tile nền/cỏ/gỗ, grass/rock. Không copy PNG.
- **Vân Khê Thôn:** tham chiếu cấu kiện mái/gỗ/hiên, module thân đất/material; dùng
  helper render/Pixel read-only. Năm cap nguồn Map01 chỉ là đầu vào generator cho
  cap riêng của hai tuyến thấp. Các PNG nguồn vẫn ở Map01, không xóa/chuyển chúng.
- **H01/P00:** atlas/body/head ở `art/characters/`, native192×192, neo(96,164).
- **Bù Nhìn:** nguyên `art/mods/0/sprites/0_hl_0.png`, native200×132, neo(100,128).
- **Forest Bridge Stream 01:** được giữ nguyên; Map02 không cần cầu/nước/GIF nên
  không có dependency render trực tiếp vào kit này.
- **NSO:** chỉ nghiên cứu cấu trúc; tham chiếu trong source.md, không có pixel NSO
  trong artwork hoặc dependency build chính thức.

`manifest.shared_dependencies` và `generator_inputs` ghi đường dẫn/hash chính xác.
Không đưa panorama vào Unity như một sprite duy nhất; giữ layer và dữ liệu riêng.

## Dựng lại từ root repository

```bash
python3 -B art-source/maps/thanh-truc-vien/build.py
python3 -B art-source/maps/thanh-truc-vien/build.py --verify
python3 -B -m unittest discover -s art-source/maps/thanh-truc-vien -p 'test_*.py' -v
sha256sum -c art/maps/thanh-truc-vien/SHA256SUMS
```

Builder dựng trong bộ nhớ, kiểm khóa approved trước khi ghi. PNG khớp byte không
được ghi lại. Approval khóa panorama bằng cả SHA256 PNG và raster RGBA, geometry,
scene, layer overlap,58 PNG và11 review artwork, cùng các đầu vào dùng chung.
Overview/QA/module sheet là presentation hiện hành dựng từ cùng nguồn đã duyệt.

## Phạm vi duyệt

Giữ năm Bù Nhìn(3 chính+2 phụ), hai mentor Kiếm/Cung ngang hàng, Q2/Q3/Q6 và một
EdgeExit Đông về Vân Khê. Không thêm NPC hoặc quyền thưởng. Mentor chỉ có marker;
chưa có sprite mentor được duyệt. Upper overlap giữ đầy đất, lower có nền riêng,
actor/biển đường vẽ phía trước thân đất; không khoét hang. Collision từ solid/edge
riêng, không từ alpha. Biển là decor không collider/trigger hoặc cơ chế di chuyển.

**PENDING_NOT_IMPORTED:** Jump/Fall, camera, Physics2D, combat/range/LoS, Q2 manual
Pickup, quest, online và handoff chưa kiểm trong Unity. Artwork approved không
đồng nghĩa gameplay đã hoàn thành. Không sửa Unity, runtime, commit/push hoặc Map03.
