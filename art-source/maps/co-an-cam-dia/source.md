# Nguồn chính thức — Cổ Ấn Cấm Địa

- ID: `co-an-cam-dia-approved-v1`; trạng thái `APPROVED_ARTWORK` môi trường.
- Người dùng duyệt Final Polish03 hiện hành ngày 2026-11-30; không duyệt Final
  Terrain Correction quá phẳng/low-poly. Không có recipe correction trong package.
- Công cụ: Codex hỗ trợ code Python3.12.3/Pillow10.2.0, người dùng review artwork.
  Hình học/chất liệu tạo bằng code raster, không tự nhận là tranh vẽ tay.
- Source master: `draw_modules.py`; không có panorama/crop/PNG NSO làm input.
- `approval.json` khóa 55 module, panorama, 32 review, layout/scene/placement và
  mask alpha. Mọi gameplay/quest/collision/World Boss proposal vẫn PENDING runtime.

## Pipeline được giữ

`draw_modules.py` hợp nhất đúng thứ tự lệnh raster của các primitive stone,
finishing kiến trúc Refined và terrain/background/decor Final Polish03 đang dùng.
Chỉ giữ 44 định nghĩa cần thiết; bỏ generator scene/layout cũ và mọi recipe dựng
phiên bản bị thay thế. Tên module giữ nguyên catalog trong scene để bảo toàn byte.
23 khối địa chất, 16 khe nứt, palette Ancient và nền móng giữ đúng bản đã duyệt.
Coverage từ layout, cap/surface riêng, visual body không suy thành collider.

`renderer.py` chỉ ghép catalog chính thức, cap và H01 native; ảnh review đều dựng
từ cùng dữ liệu. `build.py` kiểm ledger trước ghi, dựng pending outputs, so hash
và RGBA rồi mới ghi. `test_map.py` kiểm geometry/proposal, mask/layer, seam/anchor,
H01, inventory, dependency và các trường hợp khóa bị sửa/thiếu/trùng.

Dependency bắt buộc (read-only): Pixel tại Map01/draw.py; renderer helpers
Map01→Map02→Map04→Map05→Map06; head H01 + atlas/body-atlas Võ Phục. Manifest có
đủ path/hash. Không phụ thuộc source/PNG Review01/Polish02/Refined lịch sử, NSO,
fixture panorama hoặc package đã xóa. Font nhãn: DejaVuSans hệ thống.

## Tham khảo/provenance

NSO145/147/144/037/068/023/069, atlas2/4 và các map được khảo sát trước đó chỉ làm
tham khảo khối/cách ghép. Map04 correction, Map05 refined và Map06 FinalP03 là
chuẩn chất lượng đã nghiên cứu. Không recolor/copy bitmap NSO; nguồn NSO giữ nguyên,
quyền của tài nguyên bên thứ ba không được chuyển thành quyền của Huyền Lộ.
H01/P00 dùng artwork Huyền Lộ đã duyệt, không scale/vẽ lại. Không vẽ mob/Boss mới.

## Khóa và kết quả cleanup

Panorama SHA-256: `07089b1cea786c80dd353b38c96cd5f7307d3c490fe5138d8cf610d72ffa0eb3`.
RGBA SHA-256: `4c7167399af036fe7826f2a886f80722618233abb154a5c25259655a939b2074`.
Layout SHA-256: `9c40e5e0e6a808cc52fdada1e9fc9cf442d5ebf4348f252813182a9211de5b04`.
Scene SHA-256: `55bc34b2ca8462de9ccadc64bae617a5d5148a83b7db707bfa39778b7fc9bfce`.
Trước cleanup: 201 file art /24,132,907 byte +8 file source /155,845 byte.
Sau cleanup: 55 module, 32 review, 6 file gốc package và5 file source.
Không đổi pixel artwork/module, layout/scene hoặc 112 placement. Những góc review
mới chỉ crop/ghép cùng artwork hiện hành; không phải một vòng polish.

Các file sau đã xóa thật sự khỏi package; không tạo archive. Tên được giữ trong
bản ghi này chỉ để kiểm toán cleanup, không là dependency hoặc file cần khôi phục.

### 61 module không còn dùng

- `sprites/blind_niche.png`
- `sprites/broken_crown.png`
- `sprites/far_ruins_0.png`
- `sprites/far_ruins_1.png`
- `sprites/far_ruins_2.png`
- `sprites/far_ruins_3.png`
- `sprites/far_ruins_4.png`
- `sprites/far_ruins_5.png`
- `sprites/foliage_0.png`
- `sprites/foliage_1.png`
- `sprites/footing_0.png`
- `sprites/footing_1.png`
- `sprites/footing_2.png`
- `sprites/lintel_0.png`
- `sprites/lintel_1.png`
- `sprites/mach_an_relief.png`
- `sprites/mid_ruins_0.png`
- `sprites/mid_ruins_1.png`
- `sprites/mid_ruins_2.png`
- `sprites/mid_ruins_3.png`
- `sprites/mid_ruins_4.png`
- `sprites/mid_ruins_5.png`
- `sprites/p02_arch.png`
- `sprites/p02_arch_weathered.png`
- `sprites/p02_background_architecture.png`
- `sprites/p02_background_landmark.png`
- `sprites/p02_background_overlap.png`
- `sprites/p02_background_transition.png`
- `sprites/p02_column_broken.png`
- `sprites/p02_column_cracked.png`
- `sprites/p02_column_intact.png`
- `sprites/p02_column_special.png`
- `sprites/p02_column_weathered.png`
- `sprites/p02_cornice_false.png`
- `sprites/p02_cornice_true.png`
- `sprites/p02_plinth.png`
- `sprites/p02_relief_worn.png`
- `sprites/p02_terrain_architecture.png`
- `sprites/p02_terrain_landmark.png`
- `sprites/p02_terrain_overlap.png`
- `sprites/p02_terrain_transition.png`
- `sprites/p02_wall_0.png`
- `sprites/p02_wall_1.png`
- `sprites/p02_wall_2.png`
- `sprites/p02_wall_ruin.png`
- `sprites/pier_base.png`
- `sprites/pier_cap.png`
- `sprites/pier_shaft_0.png`
- `sprites/pier_shaft_1.png`
- `sprites/rubble_0.png`
- `sprites/rubble_1.png`
- `sprites/rubble_2.png`
- `sprites/ruins_field_0.png`
- `sprites/ruins_field_1.png`
- `sprites/ruins_field_2.png`
- `sprites/ruins_field_3.png`
- `sprites/ruins_field_4.png`
- `sprites/ruins_field_5.png`
- `sprites/wall_0.png`
- `sprites/wall_1.png`
- `sprites/wall_2.png`

### 50 review/fixture/so sánh trung gian

- `review/polish02-arch-before-after.png`
- `review/polish02-background.png`
- `review/polish02-column-before-after.png`
- `review/polish02-compare-architecture.png`
- `review/polish02-compare-landmark.png`
- `review/polish02-compare-overlap.png`
- `review/polish02-compare-transition.png`
- `review/polish02-modules-architecture.png`
- `review/polish02-motif-hierarchy.png`
- `review/polish02-overlap-h01.png`
- `review/polish02-qa-seam-anchor.png`
- `review/polish02-reference-nso.png`
- `review/polish02-sample-architecture.png`
- `review/polish02-sample-landmark.png`
- `review/polish02-sample-overlap.png`
- `review/polish02-sample-transition.png`
- `review/polish02-wall-foundation.png`
- `review/polish03-background-before-after.png`
- `review/polish03-background-modules.png`
- `review/polish03-boss-before-after.png`
- `review/polish03-connection-modules.png`
- `review/polish03-material-boss.png`
- `review/polish03-material-compare-boss.png`
- `review/polish03-material-compare-outer.png`
- `review/polish03-material-compare-overlap.png`
- `review/polish03-material-outer.png`
- `review/polish03-material-overlap.png`
- `review/polish03-panorama-before-after.png`
- `review/polish03-qa-world-boss.png`
- `review/polish03-world-boss-h01.png`
- `review/reference-huyen-lo.png`
- `review/reference-nso.png`
- `review/refined-background-before-after.png`
- `review/refined-background-layers.png`
- `review/refined-closeup-column.png`
- `review/refined-closeup-doors.png`
- `review/refined-closeup-landmark.png`
- `review/refined-compare-architecture.png`
- `review/refined-compare-landmark.png`
- `review/refined-compare-overlap.png`
- `review/refined-compare-transition.png`
- `review/refined-qa-world-boss.png`
- `review/refined-sample-architecture.png`
- `review/refined-sample-landmark.png`
- `review/refined-sample-overlap.png`
- `review/refined-sample-transition.png`
- `review/sample-architecture.png`
- `review/sample-landmark.png`
- `review/sample-overlap.png`
- `review/sample-transition.png`

### Metadata và source trung gian

- `polish02.json`
- `polish03.json`
- `refined.json`
- `source/polish02.py`
- `source/refined.py`
- `source/final_polish.py`

## Giới hạn

Chưa Unity, runtime, LoS, movement/AI/combat/quest/World Boss. Missing art203/218/141–204 vẫn là marker. Approval chỉ dành cho môi trường, không khóa rig/scale/collider/telegraph hoặc Q11 còn OPEN. Không commit/push.
