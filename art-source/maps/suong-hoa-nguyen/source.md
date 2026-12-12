# Sương Hoa Nguyên — source master

**suong-hoa-nguyen-approved-v1 / APPROVED_ARTWORK**, từ Polish03, người dùng duyệt
2026-11-28. Chuẩn hóa package và bỏ phần lịch sử không dùng; không redesign artwork.
Python3.12 / Pillow10.2.0. Source tạo raster bằng Pixel/Pillow trên cụm3px,
không AI/PixelLab, không copy hoặc recolor pixel NSO.

## Pipeline duy nhất

- `draw_modules.py`: sinh đúng28 PNG đang dùng, nguyên byte so với Polish03 đã duyệt.
  Tái sử dụng Pixel/palette/plaque Map01 read-only; ba cap thấp đọc cap nguồn Map01.
- `renderer.py`: ghép tile72px, layer đất, module, actor/mob native theo JSON; dùng
  helper raster Map02 và actor/support Map01 read-only, không gọi builder hai map đó.
- `build.py`: validate dependency/geometry → dựng toàn bộ output trong bộ nhớ →
  so approval → chỉ ghi khi tất cả khóa đạt. `--verify` không ghi. Không re-author JSON.
- `test_map.py`: support/body proxy, routes/WalkRegion, overlap opaque, native pixels,
  cây/prop contact, alpha/seam, PNG/GIF, input/hash và thử âm khóa artwork.
- Layout/scene, approval, manifest và checksum ở package chính thức. Không còn fixture
  panorama cũ, initializer Review01/Polish02 hay generator tạo module không dùng.

Module sheet được dựng lại từ28 module thực dùng. Các ảnh cảnh/QA giữ nguyên byte
và caption từ lần duyệt; trạng thái hiện hành do approval.json sở hữu. Không dùng ảnh
panorama đã duyệt hoặc ảnh lịch sử làm nguồn tái dựng; approval chỉ giữ SHA-256.

## Nghiên cứu và provenance

Đã đọc owner art, asset workflow, world, quests và gameplay-runtime; xem trực tiếp
originals NSO004Sakura /025Kokoro /008Watamaro /162Shiiba /111Luận đài, thêm003Hachi,
026Fuki,030Akagi và135Majo; recommended Sương Hoa, atlas1/2 và objects3/4/8/11/15/19.
Crop chi tiết dùng để học tán/cành, thảm hoa, đá chìm, cap thấp và background; so với
crop native Map01/02 đã duyệt. Giải mã layout read-only, không dùng tọa độ/collider NSO.

Kokoro gợi sân đánh không đều; Sakura gợi cụm cây hoa xen khoảng trống; Watamaro gợi
bờ thấp/cao; Shiiba gợi phân cấp cổ thụ; Majo gợi chuyển rừng thưa→trúc.
Mọi hình/module HL là recipe riêng. NSO không phải input của builder hiện hành;
không copy pixel tham khảo vào panorama. License/quyền của thư viện gốc thuộc
SOURCE.md trong khu references, không được coi là artwork Huyền Lộ.

Cây dùng silhouette và nhánh khác nhau, nối tán bằng khối lá, lá rủ và bóng trên-trái.
Cổ thụ tại(8208,1440) là landmark art, không thêm NPC hay hiệu ứng nhiệm vụ. Hoa thấp
trắng/hồng nhạt/tím chia cụm, không random noise. Đá nâu chìm vào đất, không cue surface.
Cảnh xa giảm contrast; trúc tăng về Đông. Nước hậu cảnh4×240ms dùng PNG dùng chung.

## Dependency, tỷ lệ và khóa

Canvas13248×2016,184×28 ô72px, PPU96=138×21u. H01/P00 nguyên192×192,
anchor(96,164); Nấm102×78 contact(51,75), Sói200×96 contact(100,93). Không scale
actor/mob. Binary alpha0/255 và cụm3px; chữ biển dùng ngoại lệ glyph binary native
đã có của Map01/02, không antialias. Nước shared giữ alpha/timing nguồn.

ForestKit01, module đất/strata Map01, trúc Map02 và nước ForestBridgeStream01 được
tham chiếu đường dẫn, không copy. `input_sha256` khóa cả PNG và helper source đọc
bên ngoài; `source_sha256`/ledger ghi source master. Approval khóa full layout/scene,
content gameplay, recipe hiển thị, từng lớp overlap, từng output và panorama byte/RGBA.
Các trường status/version/art_revision và catalog không dùng được chuẩn hóa khi chốt;
toàn bộ gameplay proposal, tile binding đang dùng và placement hiển thị giữ nguyên.

## Giới hạn chưa nghiệm thu

Hai overlap giữ upper soil kín và lower floor độc lập; collision từ JSON, không
suy từ alpha, không hang. Upper edge một chiều là **proposal exception** như Map01/02,
chưa là quy tắc solid production. Hai vòng player vào/ra bằng Jump/Fall đề xuất,
không DropThrough bắt buộc. Kiểm tĩnh không chứng minh movement Unity.

10 nhóm DS1–DS10,6 NấmLv2/12 SóiLv4 là18 candidate, không phải AI runtime. WalkRegion
mỗi nhóm ở một mặt ngang, HomeSpan1,5u; detect6u/leash8u chỉ baseline probe. Safe8u
cách minWalk7u. Q4/Q5 giữ identity, không khóa qualifying kill vào riêng DS locator,
không đặt item quest sẵn; nhận/trả ở làng. Cửa Đông đòiQ6Completed+Lv5.
MapId slug là preview binding, chưa production enum.

Body proxy0,62×1,45u; sword1,2u/S1 1,7u, bow6,5u là baseline kiểm sơ bộ. Runtime
Jump/Fall, camera, LoS/aim, đứng đánh miễn phí, pursuit/return, combat, respawn,
quest/drop/pickup, online contention **PENDING_NOT_IMPORTED**. Chưa Unity, commit/push.


## Height V1 — approved-v2

Người dùng duyệt Height V1 ngày 2026-12-08. Bảy mặt đứng hạ 72–144px,
retile cột đất trên bằng module cũ; dịch nguyên cây/props/marker theo anchor.
Không scale/recolor, giữ ground, hai overlap và module PNG. Panorama khớp byte
với preview; cả bốn phase của reference/environment khớp hash RGBA đã duyệt.
`approvals/` giữ approval/layout/scene v1 nguyên byte và height change record.

18 marker trong nguồn là actor QA artwork. Runtime dùng 14 Nấm +11 Sói với
spatial binding trong `art-source/map-integration/exports/suong-hoa-nguyen/`;
không thay số lượng hoặc định nghĩa gameplay bằng proposal artwork.
