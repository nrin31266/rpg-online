# Bamboo import — sân thử nhân vật

Ngày2026-11-12, Task1; Codex import/dựng Tilemap bằng Unity Editor API, người review tiếp theo: nhóm trưởng. Không generation/vẽ lại.

- Asset ID nhóm: `BambooProbe`; `tiles.png` nguyên byte từ `art-source/references/nso/maps/assets/tiles/1.png`, SHA256 `f023152619afc742520327a06c9787455a5c9145170a9055694cb202dfebe386`.
- Source artwork NSO: `Data/Img/Map/3/tile/1.png`, `borrowed-demo`; provenance/quyền theo `art-source/references/nso/SOURCE.md`, chưa xác minh quyền phát hành. Mẫu demo nội bộ/đồ án; thay hoặc kiểm quyền trước release, nhóm trưởng theo dõi.
- Source bố cục: `art-source/references/nso/maps/layouts/005.bin`, SHA256 `47d2e24814148d6697133487aca3d688b3df78d5dbd29c44e92d8220d5a77a59`; chỉ cột42–65/hàng0–15. Không gắn identity hoặc gameplay Trúc Ảnh Lâm production.
- 26 sprite rect72×72, giữ PPU96, Point, Uncompressed, no mipmaps, Bottom-Center. Tên semantic trong `Tiles/`; số source chỉ dùng để đối chiếu:1,2,3,4,5,7,8,9,10,11,20,21,22,23,24,28,33,34,36,37,38,39,61,112,113,120. Các ô khác không expose/import thành Tile assets.
- Phân lớp sân thử: terrain1–5,20–23,36–39,61,120 là Solid;7 là mặt cầu OneWay; cây/railing/đèn/đá nhỏ còn lại là decor. Đây là quyết định authoring của mẫu, không suy collision từ ID hoặc pixel NSO.
- Grid0,75u; cầu source cột52–63/hàng5 có mặt đứngY8,25u, dày0,125u. Đất dùng grid collider/composite; decor không collider. Palette có các Tile assets trên để sửa bằng GUI.

Trạng thái: imported, map mẫu và raycast mặt đứng đã kiểm. Chưa kiểm actor di chuyển/nhảy/drop, route, nhiều client hoặc nền xa/parallax. Atlas source cao8640px cần max-size16384 trên môi trường hiện có; đóng gói terrain production chưa chốt.


## Task2 — full NSO05 (lịch sử trước cập nhật nước bên dưới)

Nhóm trưởng yêu cầu full map và duyệt tạm collision NSO trong sân thử ngày2026-11-12. `CharacterBambooMovement` dùng đủ80×16 ô,60×12u; scene Task1 giữ crop cũ. Atlas `tiles.png` vẫn là cùng output/import, giữ GUID/sprite IDs đã có, thêm source IDs6,19,26,29,55,58,100. Nước `wts.png` copy nguyên byte từ `art-source/references/nso/maps/assets/tiles/wts.png`, chỉ expose frame0(72×72), chưa animation nước.

Dựng visual theo `map_reference.py`: base tile, cây foreground và water phase0 đúng thứ tự; không dùng ảnh nguyên map làm background phẳng. Lớp collider native riêng đọc cờ atlas1, không dùng Tile collider/alpha outline. Trace local: `com.nsoz.map.TileMap.loadMap` trong server và JAR1.4.8 `nameDQ.a` tạo flags, `nameBK.e` ascent/`nameBK.u` falling kiểm top/side; cờ4096 còn dùng render đất dưới nước. Source JAR SHA và layout theo manifest chung. Không chép mã Java/decompile vào Unity/repo; chưa chạy client NSO thật để xác nhận behavior.

Mapping của map5: `T_TOP` source IDs1,2,3,4,5,6,7,36,37,61,120 có mặt ngang one-way; `T_LEFT`37,38,61; `T_RIGHT`36,39,61; bridge7 mới cho ↓.248 segment gồm horizontal tops/bridge, directional side faces và mặt nước. Water19 giữ chân ởtop−0,25u và tốc ngang0,5× làm probe theo nhánh nước nguồn; không swimming/drowning. Các ID top khác trong bảng atlas1 không xuất hiện ở map này. Contract ngoại lệ và bằng chứng theo docs sân thử, chưa chốt production.

Render full map5760×1152 đã đối chiếu với PNG nguồn: ngoài bốn ô nước khớp pixel;1924 pixel bán trong suốt trong vùng nước khác kết quả blend GPU/Pillow. PNG/matrix/placement không sửa để che sai khác. Atlas8640px/max-size16384 và quyền `borrowed-demo` giữ nguyên giới hạn ở trên.

## Nước chuyển động — cập nhật2026-11-12

PNG `wts.png` giữ nguyên byte/SHA256 `8baf4f620b2e0a04a0fee74a7eb9290424586436657b8cddda645d791ce63188`; giữ GUID/rect frame0, slice thêm frame1 tại(0;3;72;72) trong ảnh72×147. `Bamboo_Water_Surface.asset` dùng hai phase7,5 mẫu/s và không RNG/collider, dùng chung cho hai room; các Tile phase0 cũ vẫn giữ để tránh làm hỏng palette/scene tham chiếu. Chân nước ởtop−0,375u, slow0,5× khi support hợp lệ, bridge/airborne không slow. `nameDQ.c` chọn `(tick%8)>>2`; `nameBK` kiểm64, vào vùng sau8px rồi chốt12px. Không triển khai bơi/chết đuối. [Owner và bằng chứng](../../../../../../docs/04-production/character-bamboo-probe.md).
