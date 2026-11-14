# Bù Nhìn Rơm — 0_hl

Artwork Bù Nhìn luyện võ ID 0 được chủ dự án chọn ngày **2026-11-12**. Bản chuẩn hóa/GIF
ở đây cần thẩm hình; chưa import Unity, không thay gameplay, HP, thưởng hoặc respawn.
Mọi file của bộ này ở `art/mods/0/`; builder chỉ đọc pipeline NSO để phối nhân vật/VFX.

## Nguồn và xử lý

- `source/source.png`: sheet người dùng cung cấp, giữ nguyên byte, **2048 × 683 RGB**.
  Tên ảnh gửi: “Ảnh ChatGPT 09_25_14 12 thg 11, 2026.png”. Nguồn ChatGPT do người dùng cung cấp;
  model/job/tác giả cụ thể và quyền nguồn chưa xác minh, không ghi là artwork vẽ tay.
  SHA-256: `80218e6d667d7d98a1c9fc2c8b3ec05b86ed9268e65ae1d56cc41b89db2bf815`.
- Python/Pillow tách ba vùng theo khoảng trắng thật: X **0–600**, **600–1250**, **1250–2048**;
  không lấy một thành phần liên thông lớn rồi bỏ rơm bay.
- Flood-fill nền gần trắng **từ mép**; vùng trắng khép kín bên trong artwork được giữ.
  Gỡ matte trắng trong dải viền 2 px bằng ước lượng alpha, ngưỡng 0.5, xuất alpha **0/255**;
  RGB của pixel trong suốt bằng 0. Không blur, dithering, palette recolor hoặc vẽ chi tiết mới.
- Các speck rời 1–8 px nguồn được ghi số lượng riêng. Mảnh rơm thật nhỏ nhất 245 px nguồn;
  giữ toàn bộ **1 / 4 / 11** thành phần có nghĩa, kể cả 3 mảnh ở Hit và 10 mảnh ở Break.
  Kiểm từng thành phần còn pixel sau thu nhỏ; mảnh nhỏ nhất còn 4 pixel ở PNG.
- Cả ba pose dùng affine **scale 0.18** đồng nhất, nearest-neighbor; không xoay, bóp hình hoặc
  scale từng pose riêng. Giữ màu nội thất; chỉ hiệu chỉnh pixel viền bị pha nền trắng.

## Kích thước và neo

| PNG | Pose | Canvas RGBA | Khung hình hữu hình | Neo cọc nguồn (sheet) | Offset visual |
| --- | --- | --- | --- | --- | --- |
| `sprites/0_hl_0.png` | Idle nguyên vẹn | 200 × 132 | 80 × 114 | (278,655) | (0,0) |
| `sprites/0_hl_1.png` | Hit nghiêng | 200 × 132 | 86 × 110, gồm rơm | (896,646) | (0,0) |
| `sprites/0_hl_2.png` | Break bung gãy | 200 × 132 | 120 × 110, gồm rơm | (1413,628) | (-24,-5) |

PPU **96**, density **3**, pivot Unity dự kiến **Bottom-Center (0.5,0)**. Điểm neo cọc trên
canvas top-left là **(100,128)**; offset hình từ đáy canvas **(0,-4) px**. Idle/Hit cùng đáy cọc,
không recenter theo tâm bbox. Break giữ root thế giới nhưng đầu cọc gãy lệch trái 24 px, lên 5 px
như offset presentation; metadata lưu cả anchor nguồn và offset. Không dùng bbox làm collider.

Ở PPU96, Idle cao hữu hình **1.1875 u**. Đối chiếu các bộ đã có: Nấm 75×69 px, Trúc Giáp Thú
110×84 px, Ong 69×98 px, Sói 139×78 px (pose 0). NSO dummy gốc là 78×93 px; remake đứng cao hơn
khoảng 23%, hẹp hơn ngang, giữ thẻ bùa và dây rõ ở 1×. Canvas chung rộng để chứa mảnh rơm/offset,
không phải phóng to toàn bộ hình lên 200 px. Camera/collider/feel vẫn cần kiểm Unity riêng.

## Mapping và review

| Trạng thái | Pose / chuỗi | Cách dùng |
| --- | --- | --- |
| Idle | 0 | Nguồn thật, giữ đứng yên |
| Hit | 0 → 1 → 0 | Reuse ba pha; hồi bằng Idle, chưa có raster recoil riêng |
| Break | 0 → 1 → 2 | Reuse nguồn, pose 2 giữ đến hết lượt |
| Broken | 2 | Giữ hình bung gãy; **chưa phải đống rơm tan hoàn toàn** |
| Move, Attack | N/A | Mục tiêu cố định, không tự chạy/ra đòn |

`study/0-hl-frames.png` dùng nền/nhãn/crosshair giống bộ 53, ba pose cùng scale 1×.
`0-hl-actions.gif` có sáu ô Idle/Hit/Break/Broken/Move N/A/Attack N/A.
Các GIF lấy mẫu **100 ms**, 48 samples/phía, tổng **9.6 s**; GIF gộp hold giống nhau nên số frame
mã hóa có thể ít hơn 96. Nửa sau mirror hình, giữ nguyên chữ. Chuyển phía và GIF loop là **reset
lượt so ảnh**, không có logic hồi sinh. Riêng ô Broken luôn pose 2 ở cả hai phía.

`0-hl-combat.gif` là **combat target review**: trái nhân vật mẫu đánh gần, phải bắn xa;
Bù Nhìn chỉ đứng/nhận hit/bung gãy. Root không chạy theo actor. Impact vào thân/thẻ bùa tại
socket idle **(100,62)** trong PNG. Cận chiến kiểm weapon raster chạm silhouette; đạn bay từ
nhân vật tới socket trước phản ứng Hit. Hai lần trúng chỉ là timeline minh họa, không HP/damage.

Nhân vật **NSO A1/Head23**, sword12/paint0, bow14/paint16, arrow1 (264/265/266), impact50
(997/288) là **borrowed-demo** đọc từ pipeline hiện có, quyền bên thứ ba chưa xác minh.
Không coi skill mẫu hoặc timing này là kỹ năng mới đã duyệt. Không ghi đè/copy các nguồn đó.
Coverage còn thiếu so với direction production: raster gãy trung gian/đống rơm hoàn toàn và
recoil recovery riêng. Không tự bổ sung pose để giả đủ coverage.

## Chạy từ root repository

Cần Python 3/Pillow và font DejaVuSans sẵn trong môi trường pipeline. Không dùng AI/PixelLab,
không cần Aseprite. Giữ nguyên các file tham khảo NSO để dựng nhân vật mẫu.

```sh
PYTHONDONTWRITEBYTECODE=1 python3 art/mods/0/tools/build.py
```

Lệnh trên dựng đủ ba PNG, ba review, metadata rồi tự verify; mọi đường dẫn ghi nằm trong bộ 0.
Chỉ kiểm, không tạo ảnh:

```sh
PYTHONDONTWRITEBYTECODE=1 python3 art/mods/0/tools/build.py --verify
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s art/mods/0/tools -p 'test_*.py'
```

`manifest.json` chỉ là metadata artwork/review riêng (hash, mapping, anchor, timings/provenance),
không đăng ký vào manifest NSO hoặc roster gameplay. `tools/build.py` và `tools/test_build.py`
là mã nguồn dựng/kiểm của bộ này. Không cập nhật checksum ledger chung hoặc bộ 53/131/134/178.

## Kết quả kiểm 2026-11-12

- Python **3.12.3**, Pillow **10.2.0**, HEAD `f519a6e`; working tree có thay đổi từ trước.
- Builder tự verify và **9/9 tests riêng pass**: giữ trắng khép kín trong ảnh, tách nền liên thông,
  gỡ viền matte, giữ rơm bay, neo cọc, target đứng yên, terminal Broken, kiếm thực chạm silhouette,
  release trước impact và giải mã PNG/GIF/hash/timeline.
- Dựng hai lần: **6 output media + manifest giống SHA-256 từng byte**. Source lưu nguyên byte ảnh gửi.
- Actions GIF **6 frame mã hóa / 9600 ms**, combat GIF **62 frame / 9600 ms**; giữ hold bằng duration,
  một palette chung mỗi GIF. Đã xem sheet, bản phóng nearest 2×, Hit/Break và combat/mirror.
- Snapshot **1025 file có sẵn trong art-source và art/mods không đổi**; checksum 31 media của bốn bộ cũ
  đều OK. Không ghi vào NSO, Unity, ledger chung hoặc bộ mob khác. Không tạo cache trong repository.
- `git diff --check`: pass. Link checker: **659 local links, 0 missing, 0 broken anchors**.
  `git status --short` vẫn có công việc cũ; phần mới của lượt này chỉ là 11 file trong bộ 0.
- Đã chạy cả suite cũ: **104/105 tests pass**. Bài
  `test_mob_remake_storage.CanonicalRemakeStorageChecks.test_all_31_canonical_assets_exist_and_old_duplicates_are_absent`
  quét toàn bộ art/mods nhưng giả định chỉ có 31 asset theo ledger của bốn bộ cũ, nên fail khi thấy 7 PNG/GIF
  hợp lệ mới của ID 0. Không sửa test hoặc ledger đó vì task chỉ cho ghi trong `art/mods/0/`.
  Đây là giới hạn scope của verifier cũ, không được báo là toàn bộ suite đã pass.
- Chưa kiểm import/collider/camera/clock hoặc gameplay Unity. Không commit/push.
