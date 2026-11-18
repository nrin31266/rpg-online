# Vân Khê Thôn — layout review 02

**CHƯA DUYỆT.** Tiếp tục cùng bộ layout, giữ 7 khu, 5 NPC, 3 cửa, vùng an toàn và
21 module Forest Kit 01 nguyên byte. Chỉ sửa dữ liệu/review trong thư mục này.
Không thay logic Q1/Q2, vẽ nhà, import Unity, chỉnh artwork, commit hoặc push.

## Đọc bản mới

- [Toàn cảnh native](review/van-khe-thon-native.png), [bản có nhãn](review/van-khe-thon-labeled.png).
- [Sơ đồ đường đi](review/van-khe-thon-routes.png), [H01/P00 native](review/van-khe-thon-character-scale.png).
- Cận cảnh: [Lâm Bá](review/van-khe-thon-center.png), [Mộc An](review/van-khe-thon-warehouse.png),
  [Bách Luyện](review/van-khe-thon-forge.png), [Hạo Vũ](review/van-khe-thon-arena.png),
  [Yên Thảo](review/van-khe-thon-pharmacy.png).
- [So sánh trước/sau](review/van-khe-thon-before-after.png): cả hai bố cục dựng từ
  JSON và tile gốc; chỉ bảng so sánh thu 1/3 bằng nearest-neighbor. Không giữ ảnh
  tổng hợp cũ làm đầu vào hoặc tô đè lên terrain để che lỗi.

```sh
python3 -B art/maps/van-khe-thon-layout/source/build.py
python3 -B art/maps/van-khe-thon-layout/source/build.py --verify
python3 -B -m unittest discover -s art/maps/van-khe-thon-layout/source -p 'test_*.py' -v
```

Python 3/Pillow/DejaVu Sans hiện có. Builder chỉ ghi trong thư mục này; verify chỉ
dựng trong bộ nhớ và so từng byte output/metadata. Không gọi builder kit/NSO/Unity.

## Điều chỉnh sau review

| Nội dung | Bản 01 | Bản 02 |
| --- | --- | --- |
| Sân Lâm Bá | Cầu dài trên lòng trũng | Sân đất dài 1080 px, có footprint đa 288×432 và bảng chỉ dẫn |
| Kho Mộc An | Tầng gỗ cao, chuỗi nhảy | Nhà sát đường; khu Bắc thể hiện bằng mặt tiền/hậu cảnh, không depth movement |
| Hạo Vũ | Sân thấp thật dưới cầu | Sân Nam cùng Y với đường chính, cạnh thềm/khe thấp theo lựa chọn người dùng |
| Sàn gỗ | 64 ô | 4 ô cầu ngắn qua khe (288 px), không còn chuỗi platform |
| Đi qua dịch vụ | Bậc/nhảy bắt buộc | Cùng mặt đi Y=1152, tuyến đi bộ hai chiều không có cạnh nhảy |
| Kiểm chứng | Graph và điểm đứng | Thêm quét dải đứng dọc toàn tuyến trên tile grid; Unity vẫn pending |

**Hạo Vũ:** người dùng chọn giữ sân Nam cùng cao độ đường chính để dung hòa yêu cầu
đi bộ hai chiều, không DropThrough bắt buộc và không thêm slope/ladder/cơ chế mới.
Không còn tuyên bố sân này nằm dưới cầu theo nghĩa playable Y. Khe/thềm thấp cạnh
sân chỉ tạo cảnh quan; không đặt NPC, đồ, spawn hoặc lối ra ở đáy khe.

**Cầu:** bốn PNG gỗ giữ nguyên. Collision đề xuất là **solid structure** theo cơ chế
SolidGround hiện có: mặt sàn kín dày 26 px, chặn cả hai phía, không PlatformEffector.
Điều này tránh DropThrough ngoài ý muốn vào khe cảnh quan kín. Đây là semantic data
đề xuất cho cầu này, không đổi quy ước/PNG Forest Kit hay chốt collider production.
Phải kiểm trong Unity trước khi dùng thật; không suy collider từ màu/ảnh gỗ.

## Kích thước và các khu

Giữ **84×24 ô**, ô 72 px, ảnh native **6048×1728 px**; tham chiếu 96 px/u = 63×18 u.
Khoảng 3,15 màn hình rộng 1920 px ở ortho 5,625 / 16:9. Đây là thước đo probe
Bamboo/Majo, chưa khóa tuning camera. Với moveSpeed 4,5 u/s, 63 u ngang tương đương
14 giây lý tưởng (không tăng tốc/đối thoại); debug multiplier 1,5 tương đương 9,33 giây.
Không tuyên bố thời gian Q1 hoặc cảm giác chơi đã đạt.

| Khu | Chân NPC (x,y) PNG | Lối tiếp cận |
| --- | --- | --- |
| Cổng Tây | — | EdgeExit, đi bộ vào ranh → Thanh Trúc Viện |
| Lò rèn Tây — Bách Luyện | 1152,1152 | Đất, sân cạnh nhà/vách đá placeholder |
| Kho/nghỉ Bắc — Mộc An | 1944,1152 | Đất, cửa quay ra đường chính, không leo tầng |
| Sân trung tâm — Lâm Bá | 2520,1152 | Đất, sân rộng cạnh đa/bảng chỉ dẫn |
| Sân Nam — Hạo Vũ | 3888,1152 | Cùng mặt đi, SpecialGate gần bên |
| Nhà thuốc Đông — Yên Thảo | 4608,1152 | Đất, sân riêng trước nhà thuốc |
| Cổng Đông | — | EdgeExit, đi bộ vào ranh → Sương Hoa Nguyên |

Mặt đất đi bộ x=0..3384 và x=3672..6048, cầu x=3384..3672 cùng Y=1152.
Sàn gỗ chiếm 4/84 ô chiều ngang. Không có tầng cao hay tuyến nhảy khai báo ở bản 02.
Đất dưới cầu xuống Y=1368; là khối solid có mép/đáy kín, không phải đất nổi/one-way.
Không giả vẽ thêm slope hoặc góc lõm vào PNG. Nhân vật đi ở trên cầu, không rơi vào khe
theo collision solid đề xuất; chưa có collider thật để chứng minh hành vi này.

Placeholder là visual phía sau, không sinh collision hoặc cửa nhà runtime. Khoảng
đứng của NPC, các hình H01 tham chiếu và spawn không giao footprint placeholder.
Đi ngang trước mặt tiền không đồng nghĩa vào nhà; preview không tạo cơ chế depth.

Q1 giữ **Lâm Bá → Yên Thảo → Bách Luyện → Mộc An → nhận diện lối ra/về → Lâm Bá**.
Q2 vẫn đi Tây sang Thanh Trúc Viện rồi trả Lâm Bá; không đổi quest/reward hoặc dựng
tuyến Q2 ở đây. SpecialGate chỉ chuyển khi thách đấu được chấp nhận; chưa code logic.

Spawn/SafeAnchor đề xuất (2664,1152); điểm trở về (324,1152)/(5724,1152), cách trigger
biên 252 px theo chân. Đích map/SafeAnchor còn `null`/OPEN. Mọi tọa độ vẫn chờ duyệt.

## Dữ liệu và kiểm tra

[layout.json](layout.json) là nguồn hiện hành: từng placement có tile ID/cell/offset,
layer, collision dự kiến, marker, exit, spawn và view/crop. Gốc PNG trên trái, X phải,
Y xuống; quy đổi local tham khảo `(x/96,(1728-y)/96)`, origin runtime chưa khóa.
Đọc trực tiếp PNG kit và atlas H01/P00, không nhân bản artwork. Actor canvas 192²,
root (96,164), silhouette 79×132 px; chỉ dịch nguyên tọa độ, không sửa/scale actor.

`source/before-layout.json` là snapshot byte-identical dữ liệu bản 01, **chỉ** để dựng
bảng so sánh lịch sử. Không là nguồn runtime thứ hai. Không chạy validator bản 02
để gán nhãn đạt cho bố cục cũ. [Metadata](source/review-metadata.json) giữ hash snapshot,
layout hiện hành, input artwork, output và thống kê kiểm thực tế.

Kiểm tĩnh phân biệt rõ `walk` với `jump/drop`: walk phải cùng cao độ/không gap;
ngoài graph còn kiểm mặt đỡ ở từng X và quét vùng trống 79×132 px trên toàn tuyến.
Kiểm chỗ đứng/spawn/placeholder, ngữ nghĩa exit, khe không biến thành bẫy DropThrough,
ô trùng/thiếu/bounds, alpha và mép nối. Tái dựng PNG/metadata phải giống từng byte.
Regression chủ động thêm bậc, mất ô, sàn thấp giữa NPC, placeholder che điểm đứng,
spawn trong nhà, exit chôn đất và cạnh jump giả làm lối đi để xác nhận bị từ chối.

**Unity movement acceptance: PENDING.** Tile grid cho thấy có hành lang đi bộ phẳng,
không chứng minh motor đã chạy qua. Sau duyệt cần kiểm import/PPU/collider seams,
ground↔bridge hai chiều, tất cả NPC/spawn/exit, camera và transition thật. JSON chỉ là
dữ liệu review/interchange, không thay MapDefinition hoặc workflow Tile Palette/Scene View.

## Phần còn thiếu và nguồn đối chiếu

Chưa có kiến trúc hoàn chỉnh: lò rèn/đe/bễ, kho/nghỉ, nhà thuốc/dược liệu, đa cổ thụ,
vách đá, biển chỉ đường, nhận diện SpecialGate, NPC và background sơn cước. Tất cả
công trình hiện là ô gạch chéo có nhãn. Không đưa nhà NSO hoặc ảnh nền dài vào map.

Đã đối chiếu AGENTS, [World](../../../docs/01-design/world-and-content.md),
[Q1/Q2](../../../docs/01-design/quests-and-narrative.md),
[Art](../../../docs/03-art/art-and-visual-production.md#map-editor-workflow),
[Runtime](../../../docs/02-technical/gameplay-runtime.md),
[asset workflow](../../../docs/00-development/tooling-and-assets.md),
[kit](../forest-kit-01/README.md) và lượt nghiên cứu thư viện NSO trước đó.
Lựa chọn bố cục mới xuất phát từ feedback người dùng; không sửa owner docs để tự chốt
đề xuất này thành thiết kế production. Chưa chỉnh Unity, NSO, nhân vật hoặc mob.
