# Map05 — Bạch Vân Nhai

**bach-van-nhai-approved-v1 / APPROVED_ARTWORK**. Người dùng duyệt artwork môi
trường và bản đồ Polish03 refined: 9 module đá tại 29 placement. Chưa Unity/runtime.
[Panorama](review/panorama.png): **17280×4032 px**, 240×56 ô72px, PPU96 →180×42u.
H01/P00 native192×192, root(96,164). Không đổi pixel trong lượt chốt/cleanup.

77 module PNG riêng trong `sprites/`; 27 ảnh/GIF review. Năm source Python/Markdown
trong `art-source/maps/bach-van-nhai/`. Map luôn ghép module + layout/scene;
không lấy panorama làm input, không giữ fixture map cũ hoặc pipeline so phiên bản.

## Phạm vi duyệt và phần còn thiếu

Giữ nguyên byte layout/scene: sáu khu, tuyến thấp, ba vòng trên, mỏm cụt quay lại,
ba overlap thân đá đặc + hai mặt đứng riêng, 88 surface và98 route link. Visual
không sinh collider. Surface/collision/Jump/Fall/LoS và gameplay đều **PROPOSAL**,
chưa chứng minh runtime Unity. SafeAnchor, dải an toàn8u, quest và EdgeExit không đổi.
Q10 vẫn RNG/manual pickup theo MobIdentity; Q11 OPEN; không thêm NPC/nhiệm vụ.

8 nhóm và20 vị trí quái **đề xuất**, không phải dữ liệu production được khóa duyệt:
6 Huyền Nhãn Phong Lv10 dùng artwork HL đã có; **14 Đoạt Mạch Tặc Lv13 vẫn PENDING /
MISSING ART**, tham chiếu loài NSO222. Overview/QA có marker MISSING ART; panorama
sạch không có debug marker hoặc sprite Đoạt Mạch Tặc. Không dùng sprite NSO, không
vẽ mob mới. APPROVED_ARTWORK không duyệt phần mob thiếu hay movement/combat/AI/quest.

## Source, catalog và khóa bảo toàn

`approval.json` sở hữu version/status, hash panorama PNG và pixel RGBA, input/output,
recipe và catalog9 module đá hiện hành. `manifest.json` cung cấp effective catalog
đầy đủ. `scene.json` giữ nguyên byte nên catalog đá và các annotation lịch sử bên
trong vẫn là record cũ. Loader chỉ overlay9 record từ approval trong bộ nhớ;
`polish02`, `polish03_sample_review`, `research_polish02` là annotation lịch sử bất
hoạt, không còn dependency tới các fixture/script đã xóa. Nhãn REVIEW_PENDING đóng
sẵn trong vài ảnh được giữ để bảo toàn pixel; trạng thái hiện hành ở approval.

Source hợp nhất giữ recipe mặt lớn, face relief, fissure và mask hiện hành. Helper
contact riêng của tảng lớn bắt buộc giữ để tái tạo đúng alpha/viền đã duyệt;
không có lựa chọn style cũ hoặc generator vật liệu sọc ngang. 77 module còn lại đều
được dùng; không giữ module thử. Thác4phase,180ms/phase,loop0,disposal2 giữ nguyên.

Dùng trực tiếp helper chỉ đọc Map01/02/04; Forest Kit01 và các PNG props/trúc/rễ/đá
Map01/04, H01 và HL134 được tham chiếu theo path/hash trong manifest, không copy
hoặc sửa asset chung. NSO chỉ là nguồn nghiên cứu hình khối/chất liệu trước đó;
không có ảnh/atlas NSO trong dependency dựng map đã duyệt.

## Review chính thức

- `review/panorama.png`, `terrain-only.png`, `overview.png`.
- Sáu khu native1920×1080, không giữ bản PNG trùng:

| Khu | File trong review/ |
| --- | --- |
| Lối rừng lên đèo | gameplay-zone-entry.png |
| Thềm thác Tây | gameplay-west.png |
| Đỉnh thác / vách mây | gameplay-center.png |
| Thềm khai thác | gameplay-zone-quarry.png |
| Mỏm tùng / biển mây | gameplay-east.png |
| Đèo chuyển Xích Nham | gameplay-zone-exit.png |

- `closeup-*.png`: thác/đầu nguồn/bồn nước, vách, trại Tây, khai thác, mỏm tùng,
  nhánh quay lại và chuyển tiếp hai đầu.
- `overlap-h01.png`: H01 trên/dưới cả3 vùng; `qa-seams.png`: tile và field nối native.
- `qa-surfaces-collision-routes.png`, `qa-mob-spawns.png`: dữ liệu đề xuất, MISSING ART.
- `modules-sheet.png`, `rock-modules.png`; `waterfall-flow.gif`.

## Dựng lại và kiểm tra

Từ root repository, Python3.12/Pillow10.2:

```bash
python3 -B art-source/maps/bach-van-nhai/build.py
python3 -B art-source/maps/bach-van-nhai/build.py --verify
python3 -B art-source/maps/bach-van-nhai/test_map.py
sha256sum -c art/maps/bach-van-nhai/SHA256SUMS
```

Builder kiểm toàn ledger trước khi tạo output; mọi input, approval, recipe,
module/review phát sinh phải khớp khóa trước thao tác ghi đầu tiên. File bị sửa,
thiếu hoặc thêm ngoài ledger đều bị từ chối; không tự sửa artwork đã duyệt.
Mọi thay đổi source có chủ đích cần cập nhật ledger qua quy trình review.
Chưa tích hợp Unity, chưa kiểm runtime; không commit/push hoặc bắt đầu Map06.
