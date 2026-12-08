# Map03 — Sương Hoa Nguyên / CombatArena

**USER_ACCEPTED_LOCAL** — người dùng đã duyệt artwork và tích hợp gameplay Map03 ngày2026-12-08.
Nhánh `Son-world-maps`, HEAD checkpoint CI `4d18578f193e6663e5a3fbce67f7d120a59b7009`.
Người dùng cho phép checkpoint Map03 trên Son-world-maps; Map04 thuộc lượt review riêng.

## Artwork và nguồn

Chính thức `suong-hoa-nguyen-approved-v2`, 13248×2016px, PPU96, 138×21u.
Bảy mặt đứng hạ 72–144px đúng preview; giữ hai overlap, tuyến thấp, các module
PNG và tỷ lệ H01. Panorama SHA-256:
`1c010e529bc3111e9b8de87f56fe09822231f27e0f8d87a3d6ea53b76fb6da94`.
Panorama giữ nguyên byte preview đã duyệt. Tám frame reference/environment
trong Unity khớp tám frame renderer và cả tám hash phase của preview được duyệt:
không có pixel sai. Module PNG:28/28 giữ nguyên byte.

Lịch sử approval/layout/scene v1 và height delta tại
`art-source/maps/suong-hoa-nguyen/approvals/`. `approval.json` là nguồn trạng thái
artwork; các caption cũ trong ảnh QA là lịch sử, không phải trạng thái gameplay.
18 actor QA của panorama chỉ thuộc reference; production dùng 25 actor thật.

## Spatial binding

`zone-sources.json` chọn Huyền Lộ cho Maps01–03; Maps04–08 và Sandbox giữ nguồn cũ.
Dùng builder/exporter/physics/camera/input hiện hành. `Map03IntegrationBuilder`
là wrapper gọi `GameplayMapAuthoring.ReplaceConfiguredZone`; không có runtime mới.
Root và ZoneEntry `mock_suonghoa`, 25 view/definition/slot/level và 11 spawn-group
identity cũ được giữ. Hai NPC mentor Map02 và năm NPC Map01 không đổi.

Bảng đủ25 vị trí feet, WalkRegion và patrol:
[CSV](exports/suong-hoa-nguyen/mob-placement.csv),
[spatial.json](exports/suong-hoa-nguyen/spatial.json).
Nhóm Nấm:14 Lv2; nhóm Sói:11 Lv4. Dữ liệu source roster là snapshot trước tích hợp,
không thay thế catalog hoặc tự áp HP/ATK/EXP/drop/AI mới.

- Spawn/SafeAnchor tại(3,4.5)u; cửa Tây tại(0.375,4.5)u, landing Tây(3,4.5)u.
- Cửa Đông tại(137.625,7.5)u; landing Đông(136.5,7.5)u.
- Giữ điều kiện cửa Đông Lv5 + questID `Q6`; không đổi thành tên flag artwork.
- Chỉ cập nhật arrival quay về từ hai map lân cận; không đổi hình học/trigger của chúng.
- Source creek là visual-only; không thêm cơ chế nước hoặc collider bơi.

Các mép tuần tra nằm trên support cùng Y. Body upper overlap kín, collider chỉ
là mặt đứng một phía; không dùng sprite thân đất làm solid. AI gốc giữ quy tắc
passive proximity, engage/return và WalkRegion; số6u trong proposal cũ không
được diễn giải thành bán kính auto-aggro của mọi mob. Drop vật lý thường là RNG,
không phải mỗi death đều có item. Quest stepProgress reset khi bước hoàn thành.

## Kiểm chứng

Unity 6000.5.9f1, Python3.12.3, ngày2026-12-08. Bằng chứng thô ngoài Git
ở `/tmp/huyen-lo-map03-production/`.

| Kiểm tra | Kết quả |
| --- | --- |
| Python artwork Map03 |18/18 PASS|
| Python integration Maps01–03 |38/38 PASS|
| EditMode Map03 review/integration |5/5 PASS|
| EditMode world/quest/authoring |8/8 PASS|
| PlayMode production Map03 |5 testcase đã PASS qua các lượt chạy đích|
| PlayMode camera/combat/Map02 transition |7/7 PASS|
| Pixel parity |8 Unity frame đối chiếu8 source frame,0 pixel khác;8 hash phase khớp preview|
| Canonical build/verify |PASS,98 checksum|
| GUID/meta |2819 file ở lượt cuối,0 lỗi/0 cảnh báo|
| Git LFS fsck |PASS|

Bốn route production đi/về và hai nhánh trên được đi liên tục bằng motor;
fixture tạm tắt AI để tách hình học. Bốn mặt đỡ overlap được kiểm tra độc lập.
AI25 actor đã kiểm patrol/support, chase/attack/damage/return. Kiếm tân thủ gây
kill thật, nhận EXP/Gold và respawn tự nhiên25s; item vật lý là RNG. Kỹ năng
kiếm/cung dùng target thật; kiếm không đánh xuyên tầng overlap. Fixture Q4 dùng
DEV context, damage trực tiếp và nhặt quest drop RNG thật; Q5 ghi nhận8 Sói.
Chuyển vùng hai chiều giữ HP/MP, Gold/EXP, bag và quest state; hồi sinh dùng
SafeAnchor đúng vị trí. Đây không phải hành trình nhiệm vụ fresh-run.

Các thất bại ban đầu nằm trong fixture mới: giả định item luôn rơi, đọc tiến độ
quest sau khi reset bước, đứng ngoài vùng passive-aggro gốc và đọc Transform
trước frame nội suy Rigidbody. Đã sửa fixture theo hợp đồng thực tế rồi chạy lại;
không đổi AI, RNG, timing/assertion hoặc UI test của trưởng nhóm. Một job MCP
báo timeout khởi tạo được chạy lại với init_timeout120000; không coi là lỗi game.
Cảnh báo Account API timeout xuất hiện trong log của test đã PASS; không chứng
minh backend/online hoạt động. Không cần dùng ngoại lệ UI baseline cho tập test này.

Rebuild toàn arena chạy trong bản sao riêng, so sánh logical tile/sprite data,
collider, slot và NPC của cả chín zone; dữ liệu sprite được đọc từ Tile.sprite
thay vì cache Tilemap.GetSprite ngay sau ghi tile. Kết quả:9/9 zone không đổi,
camera không đổi, Map03 vẫn approved-v2 với25 actor. Không chép scene rebuild
của bản sao về working tree chính.

## Giới hạn

Các preset DEV, direct life damage và teleport trong fixture phục vụ kiểm từng
hợp đồng; không chứng minh fresh-run quest, xác suất drop thống kê hoặc online.
Không sửa camera/movement, AI/combat/quest/UI, Map01/02, Maps04–08 hoặc NSO.
Mục lục `art/maps/README.md` là snapshot kiểm kê ngày2026-11-30; approval từng
package và zone-sources hiện hành sở hữu phiên bản tích hợp. Không đổi snapshot
chung để tránh làm thay checksum của các package ngoài phạm vi.

## Output và lệnh tái dựng

- [Panorama chính thức](../../art/maps/suong-hoa-nguyen/review/panorama.png).
- [Phân bố25 slot](review/map03/mob-distribution.png).
- [Surface/collider](review/map03/collider-surface-plan.png).
- 2178 placement,136 SpriteRenderer +3 Tilemap,67 texture tổng trong operation tape (có4 phase nước); counter runtime Map03
  tại phase hiện tại dùng64 texture,28 map collider. Raw RGBA100,14MiB;
  counter Editor texture200,10MiB (gồm bản đọc CPU).
  Không suy FPS hoặc hiệu năng production từ bộ đếm này.

```bash
python3 -B art-source/maps/suong-hoa-nguyen/build.py --verify
python3 -B art-source/map-integration/export_map03.py
python3 -B art-source/map-integration/export_map03_spatial.py
python3 -B art-source/map-integration/review_map03.py
python3 -B -m unittest discover -s art-source/map-integration -p 'test_*.py'
```

Nhóm file thay đổi: canonical Map03 và lịch sử approval; exporter/height/spatial/
review/test/documentation; Map03 Editor wrapper và Edit/PlayMode fixtures;
CombatArena, module texture/tile/meta và review scene. Thêm đúng5 đường dẫn
text asset lớn vào allowlist, không đổi ngưỡng hoặc validator. Không thêm runtime.
Năm font SDF, packages-lock và các build-report ngoài phạm vi không được stage
hoặc restore. Editor đã tự cập nhật glyph trong ba font BeVietnamPro khi chạy test.

Kết quả kiểm tra cuối:953/953 checksum của tám map, preview ledger hợp lệ,
check_staged_files --all PASS;228 file untracked được quét riêng,13 file lớn đều
đúng LFS/allowlist,0 vi phạm. Doc links763,0 hỏng; git diff --check PASS.
Map01/02 cùng các nguồn/art/runtime ngoài phạm vi không đổi hash. Chưa chạy CI
Windows cho working tree chưa commit; không suy cross-platform PASS từ static scan.
Ảnh Game View dùng HUD thật; các ảnh overlap B được chụp với Invulnerable runtime
để giữ nhân vật sống khi xếp góc, sau đó restart Play xóa fixture trước bàn giao.

MCP rendering/stats trả về0 draw calls/batches ở lượt đọc nên counter đó không
hợp lệ để đánh giá tải render hoặc FPS. Chỉ báo các counter inventory/memory
đọc trực tiếp từ texture/component; chưa đo profiler gameplay hay build player.

## Chơi thử trực tiếp

Ngày2026-12-08, người dùng xác nhận “hoạt động tốt” trong CombatArena tại
Sương Hoa Nguyên:←/→,↑ ngắn/giữ, đổi focus Codex↔Unity và combat theo lượt
kiểm tra bàn giao. Move/Jump enabled, Time.timeScale1, không pause; Console0 lỗi
ở lượt đọc cuối. Giữ Play Mode để nghiệm thu, không bật Invulnerable lúc bàn giao.
F5 vẫn giữ chức năng chuyển nhanh sang Trúc Ảnh Lâm của scene chính.
Lượt tích hợp trước kết thúc REVIEW_PENDING, không stage/commit/push. Người dùng
đã nghiệm thu sau đó và cho phép checkpoint trong lượt ngày2026-12-08.

## Checkpoint Map03 — kiểm tra Full PlayMode

Lượt đầu chạy đủ76 testcase:73 PASS,3 FAIL,0 skipped (927,889s). UI baseline
đã PASS nên không dùng ngoại lệ. Hai consumer vẫn yêu cầu NSO004/DistantBackdrop,
hồ nước và tầng3,75u được cập nhật sang module approved-v2, mặt đứng overlap5,25/
8,25u, roster25 và canvas138×21u. Không thay thời gian chờ/UI/gameplay. Lỗi còn
lại là sprite identity Small290 tại BambooProbeArenaTests:706; kiểm độc lập sau
reload trước quyết định checkpoint. Không chấp nhận lỗi này theo BASELINE-UI-001.

Kết quả chạy lại3 testcase:3/3 PASS,0 skipped,20,068s. Small290 không đổi code,
đã PASS sau domain reload; không thêm ngoại lệ và không đổi combat/art asset.
Hai testcase topology đã thay đúng consumer NSO004 bằng approved-v2. Kết hợp
lượt Full76 với lượt đích sau sửa consumer,76 testcase đều đã có kết quả PASS;
không diễn đạt đây là một job76/76 PASS. UI baseline PASS trong lượt đầy đủ.
Checkout riêng từ index đạt38/38 integration,7 tooling,763 link và canonical
verify98checksum. GUID check ở checkout chưa có PackageCache báo83 warning
package GUID chưa xác nhận,0 lỗi; project Editor có cache báo0 lỗi/0 cảnh báo.
126 LFS object đã stage được kiểm size và SHA-256; Git LFS fsck PASS. Các nguồn
art/runtime được khóa1009file ở đầu checkpoint,0 thay đổi ngoài phạm vi consumer
và báo cáo. Người dùng đã duyệt loot level-gap là gameplay gốc; không sửa loot.
