# Source master — Trúc Ảnh Lâm

Revision: **truc-anh-lam-approved-v2**, **APPROVED_ARTWORK**. Người duyệt: người dùng.
Ngày duyệt Height V1: 2026-12-08. Lịch sử approved-v1 (2026-11-28) ở `approvals/`. Tác giả/chỉnh: Codex theo yêu cầu người dùng.
Công cụ: Python3.12.3 / Pillow10.2.0; polygon/line và compositing module Huyền Lộ.
Không AI/PixelLab, random noise, resample blur hoặc pixel NSO trong cảnh.

## Pipeline duy nhất

`draw_modules.py` → 37 PNG `art/maps/truc-anh-lam/sprites/`;
`renderer.py` đọc module + recipe JSON → 31 review (không đọc panorama để dựng cảnh);
`build.py` → kiểm approval/checksum, sinh manifest/ledger, so byte; `test_map.py` → regression.
Không cần fixture cũ, `/tmp`, Git LFS object database hoặc generator phiên bản cũ.

`rock-mass/` giữ đúng năm PNG source master khối đá góc cạnh của Polish02:
`cliff_wall`, `cliff_bands`, `rock_face`, `moss_rocks`, `moss_outcrop`.
Đây là nguồn authoring cần thiết, không phải artwork bị loại bỏ hoặc archive.
Nguồn được phục hồi trước lượt correction từ local Git LFS theo hash catalog gốc;
ở lượt cleanup chỉ đổi vị trí/tên nguồn, **không đổi byte**. Approval ghi path/hash
và provenance từng master. Không giữ baseline `slate_scree`: generator `scree()`
tạo đúng đá vụn đã duyệt mà không cần fixture raster.

Generator phân vùng mặt màu liên thông trên grid3px gốc, vẽ mặt sáng/tối, khe đá và
rêu có chủ đích, clip vào mặt cũ; giữ alpha/hình khối nguồn. Phân biệt vách đứng,
lớp đá ngang/nghiêng, đá khối và đá vụn. Logic correction hợp nhất trực tiếp trong
`draw_modules.py`; đã xóa generator đá tròn và compositor lịch sử. Renderer giữ
material-mask erode9px/bảo vệ47px sát mặt đứng, contact gỗ và thứ tự compositing.
Trong lần chốt v1, năm metadata ảnh đá cuối chuyển từ sidecar vào `approval.json`; scene/layout v1 không
đổi byte. Bản v2 dùng cao độ Height V1 đã duyệt; bản recipe v1 được giữ trong `approvals/`. Chỉ hash/bbox năm record khác catalog lịch sử; path/size/anchor/collision giữ nguyên.

Toàn bộ PNG/GIF chính thức giữ nguyên byte trước/sau cleanup; panorama kiểm thêm
hash RGBA. Một số nhãn review cũ có chữ REVIEW_PENDING được giữ để không đổi pixel;
approval/manifest sở hữu trạng thái hiện hành, không phải các nhãn lịch sử.
Con số pixel trong QA đá là audit của lượt correction đã duyệt, không phải so lại
với rejects đã xóa. Ba crop accepted giữ hash RGBA trong approval thay vì fixture PNG.

## Dependency và giới hạn

Dùng trực tiếp PNG/helper đã duyệt của Forest Kit01, Bridge Stream01, Map01/02/03,
H01/P00 và mob178/131/134; manifest/ledger liệt kê từng file. Không copy artwork dùng chung.
Tham khảo bằng mắt: NSO005/135/072/025/023/069/162/013/071/050/070/018/074 và atlas
rừng/núi tương ứng. Chỉ học liên kết khối/vách/mặt cỏ và kết cấu; NSO ở nguyên thư
viện, provenance/quyền theo SOURCE của thư viện; không lấy/recolor sprite.
Art artwork được duyệt, **không chứng minh Unity/runtime**. Collision overlap vẫn
ngoại lệ one-sided edge PROPOSAL; jump/fall/camera/AI/LoS/quest/respawn PENDING.

## Module chính thức (37)

`bamboo_tall`, `bamboo_lean`, `bamboo_thin`, `bamboo_young`, `bamboo_low`, `bamboo_ancient`, `forest_far`, `forest_mid`, `forest_ridge`, `leaf_litter`, `fern`, `moss_rocks`, `rock_face`, `root_fan`, `fallen_bamboo`, `broken_seal`, `timber_brace`, `sign_meadow`, `sign_cliff`, `bamboo_tangled`, `bamboo_wind`, `forest_canopy`, `forest_cliffs`, `cliff_wall`, `moss_outcrop`, `slate_scree`, `root_mantle`, `seal_rubble`, `overlap_shade_0`, `overlap_shade_1`, `cliff_bands`, `root_mantle_c`, `root_mantle_b`, `root_fan_b`, `overlap_lip_0`, `overlap_lip_1`, `overlap_lip_2`.

## Cleanup đã thực hiện

Không archive. Chỉ xóa dependency đã thay thế sau khi pipeline hợp nhất tái tạo
đủ 68 PNG/GIF chính thức byte-identical. Năm nguồn khối đá cần thiết ở trên được giữ.
Các file bị xóa (path tương đối từ root repository):

- `art-source/maps/truc-anh-lam/before-polish02.png`
- `art-source/maps/truc-anh-lam/before-polish03.png`
- `art-source/maps/truc-anh-lam/comparison-polish02.png`
- `art-source/maps/truc-anh-lam/polish02-cliff_bands.png`
- `art-source/maps/truc-anh-lam/polish02-cliff_wall.png`
- `art-source/maps/truc-anh-lam/polish02-moss_outcrop.png`
- `art-source/maps/truc-anh-lam/polish02-moss_rocks.png`
- `art-source/maps/truc-anh-lam/polish02-preserved.json`
- `art-source/maps/truc-anh-lam/polish02-rock_face.png`
- `art-source/maps/truc-anh-lam/polish02-slate_scree.png`
- `art-source/maps/truc-anh-lam/polish03-cliff_bands.png`
- `art-source/maps/truc-anh-lam/polish03-cliff_wall.png`
- `art-source/maps/truc-anh-lam/polish03-moss_outcrop.png`
- `art-source/maps/truc-anh-lam/polish03-moss_rocks.png`
- `art-source/maps/truc-anh-lam/polish03-preserved.json`
- `art-source/maps/truc-anh-lam/polish03-rock_face.png`
- `art-source/maps/truc-anh-lam/polish03-slate_scree.png`
- `art-source/maps/truc-anh-lam/rock-application-lock.json`
- `art-source/maps/truc-anh-lam/rock-baseline-polish02.json`
- `art-source/maps/truc-anh-lam/rock_application.py`
- `art-source/maps/truc-anh-lam/rock_review.py`
- `art-source/maps/truc-anh-lam/rocks-before-polish03.png`
- `art-source/maps/truc-anh-lam/rocks-rejected-polish03.png`
- `art-source/maps/truc-anh-lam/test_rock_application.py`
- `art-source/maps/truc-anh-lam/test_rock_review.py`
- `art/maps/truc-anh-lam/review/before-after-polish02.png`
- `art/maps/truc-anh-lam/review/before-after-polish03.png`
- `art/maps/truc-anh-lam/review/nso-structural-comparison.png`
- `art/maps/truc-anh-lam/review/rock-correction/central-bridge-proposed.png`
- `art/maps/truc-anh-lam/review/rock-correction/central-bridge-three-versions.png`
- `art/maps/truc-anh-lam/review/rock-correction/east-moss-proposed.png`
- `art/maps/truc-anh-lam/review/rock-correction/east-moss-three-versions.png`
- `art/maps/truc-anh-lam/review/rock-correction/h01-native.png`
- `art/maps/truc-anh-lam/review/rock-correction/manifest.json`
- `art/maps/truc-anh-lam/review/rock-correction/modules-three-versions.png`
- `art/maps/truc-anh-lam/review/rock-correction/modules/cliff_bands.png`
- `art/maps/truc-anh-lam/review/rock-correction/modules/cliff_wall.png`
- `art/maps/truc-anh-lam/review/rock-correction/modules/moss_outcrop.png`
- `art/maps/truc-anh-lam/review/rock-correction/modules/moss_rocks.png`
- `art/maps/truc-anh-lam/review/rock-correction/modules/rock_face.png`
- `art/maps/truc-anh-lam/review/rock-correction/modules/slate_scree.png`
- `art/maps/truc-anh-lam/review/rock-correction/rock-in-soil.png`
- `art/maps/truc-anh-lam/review/rock-correction/three-regions-three-versions.png`
- `art/maps/truc-anh-lam/review/rock-correction/west-cliff-proposed.png`
- `art/maps/truc-anh-lam/review/rock-correction/west-cliff-three-versions.png`
- `art/maps/truc-anh-lam/review/rock-modules-final.png`
- `art/maps/truc-anh-lam/review/rock-pixel-audit.json`
- `art/maps/truc-anh-lam/review/rocks-before-after-polish03.png`
- `art/maps/truc-anh-lam/review/rocks-polish02-polish03-final.png`
- `art/maps/truc-anh-lam/rock-application.json`

`renderer.py` giữ nguyên byte vì Map05–07 khóa helper này. `renderer_v2.py` là adapter approval Height V1 hiện hành, dùng lại recipe trên một module riêng; không thay shared helper cho map khác.
