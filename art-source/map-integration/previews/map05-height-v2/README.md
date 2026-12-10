# Bạch Vân Nhai — Terrain Height V2

**REVIEW_PENDING · 2026-12-10 · Son-world-maps · nền3439d4fd7a45445360895627aee558cb20cd8005.**

V2 là bố cục độc lập, chưa được duyệt hoặc tích hợp gameplay. Approved-v1 và
Height V1 giữ nguyên byte/hash để đối chiếu. Canvas17280×4032px, PPU96,180×42u;
không đổi palette, pixel scale, background, shared motor/camera/input hoặc
renderer helper đang được Map06–07 sử dụng.

## Ba panorama cùng tỷ lệ

[Approved-v1](review/approved-v1.png) · [Height V1](review/height-v1.png) ·
[Height V2](review/environment.png): đều là environment không actor, native17280×4032.
Ảnh so sánh dưới đây dùng cùng tỷ lệ1:6 cho cả ba hàng.

![Approved-v1 / Height V1 / Height V2](review/comparison.png)

![Profile tuyến thấp vàng và silhouette terrain xanh, cùng trục](review/terrain-profiles.png)

## Ý đồ bố cục và nhịp di chuyển

Mở đầu có thềm thấp và đường ngang dài. Cụm Tây thành mỏm đá thấp, vai rộng,
chuyển sang sườn thác qua thềm nối thay vì lặp một đỉnh núi cao khác. Thác giữ
nguyên vị trí và là cao trào: cụm terrain dưới thác cao nhất, tán tùng lớn phía
Đông cũng thấp hơn đầu thác. Đường thấp là tuyến nhiệm vụ dễ đi; tuyến trên dẫn
lên đỉnh thác vẫn là nhánh khám phá/chiến đấu, không ép người chơi leo đỉnh ở mỗi
lượt qua map.

Sau thác, thung rộng có27u mặt bằng liên tục; sau chân sườn thác còn khoảng19.5u
không bị cụm trên phủ silhouette. Mái che ở thung là điểm nghỉ giữa hai nhịp
leo. Cụm tùng chuyển sang phía Đông, hạ thấp và trở thành mỏm nhìn biển mây trên
vai đèo. Đèo cuối bất đối xứng: lên hai bậc ở phía Tây, vai dài rồi hạ nhẹ về
portal. Mái che thứ ba trên đỉnh Đông được bỏ; crate/firewood chuyển sang vai
đèo, tránh lặp cả motif đỉnh phẳng + trại + xuống bậc của hai cụm trước.

| Chỉ số hình học tuyến chính | Approved-v1 | Height V1 | Height V2 |
| --- | ---: | ---: | ---: |
| Surface base |39|39|16|
| Lần đổi cao độ base |38|38|15|
| Tổng biến thiên cao độ tuyến chính |2736px /28.5u|2736px /28.5u|1296px /13.5u|
| Bậc lên hướng Tây→Đông |23|20|11|
| Bậc lên hướng Đông→Tây |15|15|4|
| Chuyển tiếp tuyến chính vượt nhịp ngắn đo được |0|0|0|
| Đoạn base dài ít nhất12u |5|5|6|
| Tổng chiều dài các đoạn trên |95.25u|95.25u|117u|
| Chiều dài mặt bằng base trung vị |2.25u|2.25u|6.75u|
| Thềm base dài ít nhất9u, ứng viên chiến đấu |6|6|7|
| Foreground props |39|39|25|

Bậc lên là số chuyển tiếp cần lấy cao độ theo graph, không phải số lần người
chơi thực bấm phím. V1 có support reconciliation khác profile base nên số bậc
lên20 không bằng23 proposal gốc. [Layout comparison](layout-comparison.json)
định nghĩa metric; số jump thực của bộ điều khiển traversal ghi riêng trong
[verification.json](verification.json). Không gọi thềm ứng viên là arena đã
kiểm combat với25 actor.

| Độ cao terrain trên đáy canvas | Approved-v1 | Height V1 | Height V2 |
| --- | ---: | ---: | ---: |
| Cụm Tây / OV_A |19.5u|19.5u|12u|
| Cụm thác / OV_B |22.5u|22.5u|22.5u|
| Vai đèo Đông / OV_C |23.25u|21u|13.5u|
| Mỏm tùng tùy chọn |24u|24u|16.5u|

Đầu thác vẫn ở native Y1152, tức30u trên đáy canvas. Chân tùng lớn chuyển từ
(13248,1728) sang(15408,2448); đỉnh sprite từY720 xuốngY1440, thấp hơn đầu thác288px.
Cây tùng, hai mái che, bụi cây và props được đặt có chủ đích theo mặt đứng mới;
không rải random. [Design audit](design-audit.json) ghi peak, thềm và landmark.

## Topology, collider và ba overlap

Không giữ88 surface cũ bằng mọi giá. V2 có49 surface:16 base,4 OV_A,19 OV_B,
7 OV_C và3 mỏm tùng. IDs có hậu tố `.v2s`; source/layout/scene, route, collider và
spatial proposal cùng đọc topology mới.49 surface được audit toàn bộ;10 tuyến
có hướng có200 liên kết thực đi.98 proposal gốc và audit193 chiều của V1 giữ
trong artifact cũ, không được xem như graph runtime V2.

OV_A/B dùng chung thềm nối ở sườn Tây thác; đường quay lại ghi rõ support này,
không yêu cầu rơi xuyên một one-way còn liên tục. OV_C vẫn có tầng thấp và tầng
trên độc lập, cộng nhánh mỏm tùng quay lại phía Tây. Thân đá đặc về hình ảnh;
chỉ mặt đứng trên là one-way, không bọc collider kín thân đá hoặc khoét hang.
Không thêm drop-through. Bậc mới dùng72/144px; tuyến chính không yêu cầu double jump.

- [Layout nguồn V2](layout.json), [scene nguồn V2](scene.json).
- [Audit49 surface /200 link](exports/height-audit.json), [CSV tuyến](exports/height-audit.csv).
- [Collider recipe](exports/physics.json), [overlay](review/collider-overlay.png).
- [Terrain audit overlay](review/height-audit.png).

Các cặp X chồng nhau trong audit vẫn giữ clearance, kể cả đoạn tiếp cận hẹp;
không xóa cảnh báo candidate để hợp thức hóa bãi mob. Bãi mob chọn vùng rộng
khác, có kiểm body/hover/headroom và buffer mép theo bảng25 slot.

## Artwork và thác

Tái dùng adapter operation tape, compositor Map05 và builder Unity hiện có.
Profile mới ghép bằng module72px gốc, giữ pixel native, không dùng panorama làm
input, không scale texture hoặc cắt panorama thành sprite giả. Background
placements và các geology field giữ nguyên; material pieces bám tier mới, lips
được dựng theo support mới. Không sinh artwork hoặc cài dependency.

Thác giữ x8208, top1152, bottom3672, rộng288px, bốn pha180ms, vòng720ms. Nguồn,
thân, chân và clipping vẫn qua renderer gốc; foam tại chỗ giao thềm theo source
V2. Parity của V2 so với source V2 ở từng pha, không so toàn map với approved-v1.
Thác chỉ trang trí; không collider, water trigger hoặc hazard.

## 25 mob và spatial proposal

[Bảng25 mob](mob-placement.csv), [JSON chi tiết](mob-placement.json),
[overlay](review/mob-placement.png), [spatial binding dự kiến](spatial-proposal.json).
Giữ13 Huyền Nhãn Phong / `arena-134` Lv10 và12 Đoạt Mạch Tặc / `arena-222` Lv13,
slot/definition/spawn-group/fixedAppearance/Linh Biến/respawn25s hiện hành.
Feet, surface, walk/patrol, khoảng cách mob/portal/SafeAnchor và clearance được
cập nhật cho V2. Ground lane dùng support đồng Y liên tục; không suy player
nhảy được thành mob có thể truy đuổi qua tầng.

Spawn/SafeAnchor vẫn(3,6); portal Tây(0.375,6). Portal Đông và return arrival hạ
xuống(179.625,9) và(178.5,9). Đích trong Map04/Map06 không thay. Q11 prop thực
`SealPlacement_2` dự kiến(132.75,7.5), base.v2s11; SealScar/ChiselMarks chỉ decor.
Giữ điều kiện production Lv8 + Q8; không lấy gate Lv12 trong artwork proposal.
Không có NPC, không tạo nhiệm vụ hoặc đổi progression.

Artwork Huyền Lộ mới cho Đoạt Mạch Tặc vẫn MISSING_ART; actor/sheet NSO222 hiện
hành được ghi nhận trong JSON, không vẽ thay hoặc đổi identity.25 mob chưa được
instantiate trong movement review. AI, combat, loot, stats, death/respawn runtime
và mật độ bãi luyện cần kiểm ở bước binding sau khi người dùng duyệt bố cục.

## Kiểm chứng và tái dựng

Các kết quả cụ thể, job IDs, jump counts, parity, trạng thái Editor, hash bảo toàn
và dung lượng artifact nằm ở [verification.json](verification.json). Scene review
là `Assets/Gameplay/Scenes/Review/Map05HeightPreviewV2.unity`.

| Kiểm chứng V2 | Kết quả |
| --- | --- |
| Python geometry/pacing/roster/module tape |4/4 PASS; sau sửa lane mob kiểm lại riêng roster PASS |
| Unity EditMode |2/2 PASS, job207fc51b8dd746af9ac0b29edc892e3e |
| Unity PlayMode |8/8 PASS trong một lượt224.99s, jobaa9e1738352245178a7f7928b57540a7 |
| Native Unity PPU96 so với source V2 |4/4 pha, sai khác0 pixel RGBA |
| Reload khi Play |13 cache action đúng,0 detached; input/map enabled |
| Input System gốc |Phím RightArrow tổng hợp500ms dịch chuyển2.0299u; chưa thay thế phím vật lý |
| GUID/meta và script refs |3293 file,0 lỗi/0 warning |
| Repository |Tracked-file guard --all, LFS fsck, doc links763 và diff checks PASS; kiểm riêng file mới và link V2 |

| Tuyến đi/về liên tục | Nhảy đi | Nhảy về | Double jump |
| --- | ---: | ---: | ---: |
| Tuyến chính lower_pass |11|4|0|
| Nhánh Tây upper_loop_A |3|2|0|
| Đỉnh thác upper_loop_B |9|10|0|
| Đèo Đông upper_loop_C |3|4|0|
| Mỏm tùng overlook_spur |2|0|0|

Đây là JumpCount của motor trong traversal dùng nhịp ngắn, không phải cam kết số
phím tối thiểu cho mọi phong cách chơi. Approved/V1 không có log JumpCount tương
đương nên bảng so sánh trước/sau dùng số chuyển tiếp geometry, không bịa số phím
thực đo cho bản cũ. Mỗi tuyến chỉ đặt chân đầu tuyến, sau đó đi liên tục cả hai
chiều. Checkpoint ảnh dùng đặt chân riêng để kiểm visibility, không thay bằng chứng
traversal. Một lượt test đầu bị ngắt do import/assembly reload đã được ghi nhận
như lượt không hoàn tất, không tính PASS; lượt8/8 bên trên chạy sau compile sạch.

[Bốn pha native](review/waterfall-phases.png) · [Game View tầng thấp qua thác](review/game-view-waterfall.png).
URP SingleCameraRequest không phát sinh cảnh báo memoryless trong capture này.
Console còn warning Account API/network-focus của Editor; không thấy compile hoặc
gameplay error mới ở bước cuối. Không áp dụng ngoại lệ baseline UI.

Editor M1 Pro / Metal:6681 placement,117 imported sprites,107 renderer artwork
(5 TilemapRenderer +102 SpriteRenderer),52 Collider2D toàn scene gồm bounds/player,
12 waterfall sequence. Texture raw758,711,380 byte (~723.6MiB), Profiler object
memory1,517,466,220 byte (~1.41GiB); đây là footprint Editor, không phải số VRAM
hoặc FPS production. Không đo lại frame timing sau khi đã có kiểm chứng chức năng;
không dùng số của V1 để tuyên bố hiệu năng V2.

```sh
artifacts/macos-dev/python art-source/map-integration/export_map05_v2.py --evidence /tmp/huyen-lo-map05-v2/source
artifacts/macos-dev/python art-source/map-integration/plan_map05_v2_mobs.py
artifacts/macos-dev/python art-source/map-integration/review_map05_v2.py
artifacts/macos-dev/python -m unittest discover -s art-source/map-integration -p test_map05_v2.py -v
```

Unity menu **Huyen Lo → Map Artwork → Build Map05 Height Preview V2**, rồi
**Open Map05 Height Preview V2**. Builder dùng player/input/camera gốc; chỉ scene
review riêng có rig và font save guard. Không chỉnh CombatArena, GameplayMapAuthoring,
zone-sources hoặc package approved. Không stage, commit, push hoặc promote.

Các file mới được kê trong [new-files.txt](new-files.txt). Ngoài chúng, chỉ cập
nhật integration README và exact size allowlist. Approved-v1, Height V1,
Map01–04, Map06–08 và sáu file dirty được đối chiếu hash đầu lượt. Cache font
Unity phát sinh được sao lưu ngoài repo trước khi trả đúng snapshot đã được
người dùng cho phép. TestRunner tạm bật runInBackground; cấu hình được trả về
đúng giá trị đầu lượt khi xong kiểm thử. Không đổi render settings để chữa capture.

Snapshot bảo toàn gồm6367 file có sẵn: chỉ integration README và size allowlist
đổi có chủ đích;6365 file còn lại khớp SHA256.137 file mới của V2 khoảng28.7MiB,
gồm source/tape, danh sách file, scene/tests và texture/tile nhập có content hash;
10 file mới vượt500000 byte đã có LFS hoặc exact allowlist (không mở rộng pattern).
Raw evidence ngoài repo khoảng34.5MiB, gồm16MiB cache font backup. Không stage,
commit hoặc push. LFS fsck PASS; không cần thao tác ghi index để lấy LFS status.

Khi bàn giao: scene V2 Play, không Pause, input/map enabled, overlay tắt,
runInBackground=false đúng snapshot. Chọn cửa sổ Unity rồi click Game View để
nhận phím vật lý. Cảm giác điều khiển và chất lượng bố cục chờ người dùng duyệt.

Đây là đề xuất thiết kế đã có bằng chứng kỹ thuật; mức dễ chịu, độ hấp dẫn thị giác
và cảm giác chiến đấu vẫn chờ người dùng chơi thử. Dừng ở REVIEW_PENDING.
