# Thanh Trúc Viện — source master đã duyệt

**APPROVED_ARTWORK / thanh-truc-vien-approved-v1 / từ Polish03.** Người dùng duyệt
2026-11-28; Codex chuẩn hóa bằng Python3.12/Pillow10.2.0. Không AI/PixelLab, không
đổi pixel, scene Unity hoặc runtime. Gói duy nhất: art/maps/thanh-truc-vien/.

## Nguồn và tái dựng

`layout.json`/`scene.json` trong package là source bố cục/layer/marker hiện hành.
`draw_modules.py` là generator58 PNG đang dùng, gộp đúng công thức vẽ cần thiết;
không chạy lại các bước thử nghiệm hoặc dựng các phiên bản lịch sử. `renderer.py`
ghép dữ liệu và dùng helper/Pixel Map01 read-only. `build.py` kiểm approval trong
bộ nhớ trước khi ghi, xuất14 review/manifest/checksum. `test_map.py` kiểm regression
artwork/dữ liệu. Lệnh build/verify ở README của package.

Approval khóa PNG panorama và raster RGBA,58 PNG cục bộ,11 review artwork, layout,
scene, layer overlap và shared inputs. Geometry/route/content chỉ thay status duyệt.
Overview/QA cập nhật nhãn APPROVED_ARTWORK; bảng module chỉ loại module dư, không
chỉnh ảnh từng module. Không lưu panorama cũ trùng hoặc tạo archive/package phiên bản.

## Dependency dùng chung

- Forest Kit01:21 tile nền/cỏ/gỗ, grass/rock; dùng đường dẫn nguồn, không copy.
- Map01: mái/gỗ/hiên/material/body; helper renderer.py và draw.py. Năm cap Map01
  là đầu vào generator cho10 cap riêng của viện, không là artwork cũ để xóa.
- Nhân vật H01/P00: atlas/body/head hiện hành,192×192, neo(96,164).
- Bù Nhìn0_hl_0: nguyên PNG200×132, neo(100,128), không sửa sprite hoặc placement.
- Forest Bridge Stream01 giữ nguyên; Map02 không cần nước/cầu và không build kit đó.

`manifest.shared_dependencies` / `generator_inputs` ghi đầy đủ đường dẫn và hash;
`approval.shared_input_sha256` khóa các đầu vào. Không xóa bất kỳ dependency dùng
chung nào chỉ vì nó không nằm trong package này.

## Nghiên cứu hình ảnh / phạm vi duyệt

Đã quan sát trực tiếp NSO originals001/027/072/022/025/032/004/008, bổ trợ005/135;
recommended Thanh Trúc Viện/Vân Khê, groups sơn môn/rừng; giải mã layout và đối chiếu
atlas1/2/object. Học nhịp sân/cổng/chân công trình, mép bậc và cụm cây, không dùng
pixel/collision NSO trong map HL. Không còn phụ thuộc ảnh nghiên cứu để build.
Thư viện NSO giữ nguyên; quyền NSO không được gán thành artwork HL.

Giữ96×28 ô72px,6912×2016; hai mentor ngang hàng,5 Bù Nhìn cùng identity, hai overlap
đầy thân đất, route/marker và Q2/Q3/Q6. Q2 giá→Interact→ground cá nhân→manual Pickup;
Q3 nhận/trả Bách Luyện,4 valid life kills; Q6 gặp hai mentor rồi chọn/trả mentor.
Không thêm NPC, quái, reward, cổng, slope/ladder hoặc obstacle course. Biển tuyến
thấp là decor: Q2 đi về Đông, dưới Điện quay lại Tây, không cổng xuyên vách.

Artwork được duyệt; collision/surface vẫn là proposal kiểm tĩnh. Jump/Fall, camera,
Physics2D, combat/LoS, quest, online/handoff chưa nghiệm thu Unity. Chưa commit/push,
không bắt đầu Map03.

## Cleanup lần chốt duyệt

Trước cleanup: package83 file/6.468.654 byte; source13 file/876.986 byte.
Đã kiểm dependency rồi xóa chính xác14 file sau, không archive:

- `art/maps/thanh-truc-vien/sprites/bamboo_lean.png`
- `art/maps/thanh-truc-vien/sprites/yard_wear.png`
- `art/maps/thanh-truc-vien/sprites/stone_court_wear.png`
- `art/maps/thanh-truc-vien/sprites/porch_foot.png`
- `art/maps/thanh-truc-vien/review/before-after.png`
- `art/maps/thanh-truc-vien/review/nso-comparison.png`
- `art-source/maps/thanh-truc-vien/author_scene.py`
- `art-source/maps/thanh-truc-vien/polish_scene.py`
- `art-source/maps/thanh-truc-vien/polish03_scene.py`
- `art-source/maps/thanh-truc-vien/polish_modules.py`
- `art-source/maps/thanh-truc-vien/polish03_modules.py`
- `art-source/maps/thanh-truc-vien/review_boards.py`
- `art-source/maps/thanh-truc-vien/before.json`
- `art-source/maps/thanh-truc-vien/before-polish03.json`

Bốn PNG không có reference; hai ảnh nghiên cứu/trước-sau không là review hiện hành.
Tám file source/recipe cũ được thay bằng generator hợp nhất + JSON hiện hành.
`training_plaque` phải giữ: thử bỏ nó làm panorama khác pixel, dù biển mới phủ phần
lớn. Không suy module chết từ tên cũ hoặc nhìn ảnh thu nhỏ.

Ngoài Map02, chỉ cập nhật mục lục chung art/maps/README.md và đúng dòng hash của
mục lục trong ledger Map01 để hai package cùng verify. Không thay artwork, source,
manifest hay approval Map01, Forest/Bridge, NSO, character hoặc mob.

### Module cục bộ được giữ

`woven_wall`, `hall_window`, `academy_door`, `stone_plinth`, `gate_pier`, `gate_crossbeam`, `gate_plaque`, `class_plaque`, `training_plaque`, `supply_plaque`, `sword_plaque`, `bow_plaque`, `return_sign`, `jade_banner`, `sword_rack`, `bow_rack`, `supply_rack`, `practice_drum`, `bamboo_thicket`, `bamboo_back_thicket`, `hall_crest`, `academy_fence`, `bamboo_low`, `bamboo_dense`, `bamboo_mid`, `bamboo_far`, `academy_ridge_far`, `academy_ridge_mid`, `yard_notice`, `training_weights`, `arrow_bundle`, `bamboo_litter`, `ledge_junction`, `course_cap_left`, `course_cap_0`, `course_cap_1`, `course_cap_2`, `course_cap_right`, `hall_cap_left`, `hall_cap_0`, `hall_cap_1`, `hall_cap_2`, `hall_cap_right`, `academy_column`, `practice_bay`, `equipment_shelf`, `academy_pennant`, `practice_court`, `court_flagstone`, `step_cheek_left`, `step_cheek_right`, `earth_shelf_0`, `earth_shelf_1`, `bamboo_open`, `movement_sign`, `lower_return_sign`, `hall_return_sign`, `yard_identity_plaque`.


Height V1 promoted exactly as user-approved on2026-12-07. Approvalv1/layout/scene
preimages and delta are retained in approvals/. Official rendering reads only
the current package, never the historical preview or a flattened panorama.
Shared renderer.py and58 generated module PNGs remain byte-identical.
