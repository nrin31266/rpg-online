# NSO — thư viện map nguồn

**160 ảnh toàn ma trận, dữ liệu đủ 177 ID trong nguồn local.** Tên và ID giữ theo NSO để tra cứu. Đây là thư viện nghiên cứu cách ghép cảnh; chưa dựng hoặc duyệt tám map Huyền Lộ.

- [Tổng quan và recommend theo tám vùng game](overview/README.md): thư viện 11 nhóm/25 trang giữ đủ 160 map; phần recommend có 24 map nguồn trong tám bảng cắt gần, mỗi bảng phục vụ một bối cảnh Huyền Lộ; thêm ba bảng/chín mẫu nham cảnh, cấm vực u ám và kiến trúc độc đáo. Không chọn mê cung.
- [Mục lục đủ ID 000–176](CATALOG.md): tên, atlas, kích thước, nhóm cảnh và ảnh hoặc lý do chưa dựng.
- [Ảnh đầy đủ](originals/): tên `ID-ten-map.png`, giữ toàn chiều rộng/cao ma trận ở mức 3, ô 72×72 px. Overview chỉ thu nhỏ; tọa độ crop đề xuất giữ trong [manifest](manifest.json).

## Chọn mẫu và đọc cách ghép

[Bảng đề xuất](overview/README.md) đi theo hành trình: làng sơn cước → võ viện/sân tỷ thí → đồi hoa → rừng trúc → vách thác → hẻm phong ấn → phế tích tu luyện. Mỗi vùng có ba nguồn với vai trò rõ: điểm xuất phát, cảnh bổ trợ và cấu kiện cần học. Không lấy một map đẹp để áp cho mọi vùng; các giới hạn như sân PvP phẳng, Xích Nham không tuyết/dung nham và khoảng trống Boss vẫn theo thiết kế game.

- **Mặt trên:** đọc dải sáng/cỏ/tuyết và đầu mút cùng bộ. Mảnh giữa có thể lặp; kết thúc và đổi cao độ cần xem các ô lân cận.
- **Vách và ruột:** vách có viền riêng; ruột là texture nối kín. Không lát góc có cỏ vào ruột đá hoặc kéo thân cột thành tường.
- **Mặt dưới:** phân biệt đáy phẳng, đáy vát, mũi đá và góc lõm; tránh dùng texture ruột làm đường cắt đáy.
- **Công trình:** mái, diềm, thân nhà, hiên/sàn, cột và chân nền có vai trò riêng. Cầu cần xem cả sàn, dây/lan can và đáy.
- **Lớp cảnh:** `behind → địa hình/lớp đỡ dưới nước → betwen → mặt nước + ô foreground → front`. ID ô chỉ có nghĩa trong đúng atlas. Bậc kiến trúc NSO chưa xác định cách nhân vật di chuyển trong Unity.

Ví dụ trong atlas 2: **Vách Ichidai 23** dùng 109 ở mép cỏ, 111 ở ruột đá, 112/113 tại chỗ đổi cao độ; **Hang Aka 29** dùng 105 làm thân cột, 104 làm chân cột, 127 cho khối gạch. Trong atlas 4 của **Quỷ Sơn 139**, 1 là mặt cỏ, 7/8 là vách, 23/24 là góc đáy vát. Đây là đối chiếu hình, không phải bảng collider.

## Nước và thứ tự lớp

Client gốc vẽ địa hình và nước ở hai lượt. Ở mặt nước, client kiểm ô phía trên để tiếp tục đất/đá/cột phía sau; sau lớp cảnh giữa mới vẽ sóng đè lên. Renderer dùng luật từng atlas, ảnh nước/thác gốc mức 3 ở frame 0, rồi vẽ foreground đúng lượt trước `front`. Ma trận và PNG nguồn không đổi.

Các trường hợp đã đối chiếu: **Làng Chài 32** giữ thân cột 55 qua nước 19; **Chân Thác 20** giữ ruột đất 22; **Vách Ainodake 69** giữ đá 111. Không tự đổ đất vào nước trống hoặc kéo trụ qua mọi độ sâu.

**Nghi vấn nguồn local:** map **26 — Cánh đồng Fuki** và **38 — Làng Chakumi** dùng nhánh `uwt` truyền tọa độ ô như pixel. Ảnh giữ tọa độ literal của client `(column×3, row×3)`, khiến lớp đó xuất hiện gần góc trên trái thay vì ô nước. Hai map được đánh dấu `uwt*` trong overview; không dùng chi tiết này làm mẫu nước chuẩn. Cờ ô 78 của atlas 4 nằm trong nhánh chỉ nhận 76/77 nên không tới được. Chưa xác nhận các điểm này bằng client chạy thật.

<a id="đã-đủ-đến-đâu"></a>

## Đã đủ đến đâu

SQL và `Data/Map` của server local đều có **177 ID (0–176)**; JAR client chứa sẵn 160 ma trận (0–159), đã đối chiếu ma trận giải mã với server. Đây là toàn bộ nguồn local hiện có, không khẳng định bao phủ mọi phiên bản NSO.

Có **156 map mang atlas hợp lệ** và **21 map có `tileId=0`** trong SQL. Server chỉ khởi tạo khu khi `tileId>0`, client chỉ tải atlas 1–4. Bốn map atlas 0 có ma trận giải mã trùng hoàn toàn với map có atlas nên dựng thêm được bốn ảnh:

| Map atlas 0 | Ma trận trùng hoàn toàn | Atlas khôi phục |
| --- | --- | --- |
| 118 — Báo danh gia tộc | 98 — Căn cứ địa; 131 — Kẹo trắng | 2 |
| 119 — Báo danh gia tộc | 104 — Cắn cứ địa; 132 — Kẹo đen | 3 |
| 129 — Lôi đài | 110 — Khu báo danh; 133 — Phòng chờ | 1 |
| 149 — Lôi đài | 111 — Lôi đài | 2 |

Các bản này giữ `source_tile_id=0` và `atlas_matches`, được ghi nhãn riêng; ảnh phục dựng chưa chứng minh map chạy được trên server. **17 map còn lại** giữ nguyên dữ liệu trong [layouts](layouts/), có trạng thái rõ trong [mục lục](CATALOG.md); chưa gán atlas khi thiếu bằng chứng.

160 ảnh giữ toàn ma trận và placement `behind/betwen/front` trong metadata, kể cả biến thể cùng kiểu. Chưa tái hiện nền xa/parallax cần camera, animation nước/thác, NPC/quái, hiệu ứng hoặc gameplay; ảnh dùng nền phẳng. Chưa kiểm collision, tuyến đi Unity hoặc phần mở rộng dưới viewport.

## Nguồn và kiểm lại

[Manifest](manifest.json) giữ danh sách map, nhóm/đề xuất, crop, kích thước, background ID, layer/offset và SHA-256 nguồn. [Assets](assets/) có bốn atlas, năm ảnh nước/thác và 18 Object; [layouts](layouts/) giữ 177 ma trận nguyên bản. Clone tải Git LFS có thể dựng lại không cần `research/`. Dùng Python 3, Pillow và font DejaVu Sans cho nhãn overview:

```sh
python art-source/references/nso/tools/map_reference.py
python art-source/references/nso/tools/map_reference.py --verify
python -m unittest discover -s art-source/references/nso/tools -p 'test_map_reference.py'
```

Đã trace `TileMap.loadMapFromResource` ở server và `nameDQ.void_a/a/c`, `nameCB.a`, thứ tự paint `nameBS` trong JAR local. Verifier kiểm hash, kích thước, pixel dựng lại, coverage nhóm và danh sách ảnh đầu ra; regression có ô cột/nước thật của Làng Chài. Kiểm tĩnh chưa chứng minh hình client đang chạy.

Artwork/tên thuộc NSO, trạng thái `borrowed-demo`, quyền phân phối chưa xác minh; không áp giấy phép Huyền Lộ. Codex trích/ghép theo dữ liệu nguồn, không generation hoặc vẽ lại. Xem [SOURCE](../SOURCE.md) và [asset workflow](../../../../docs/00-development/tooling-and-assets.md#demo-art-policy).
