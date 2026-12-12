# Map02 Height V1 — accepted historical preview

Preview riêng dựa trên `thanh-truc-vien-approved-v1`, 6912×2016px / PPU96.
Đây là hồ sơ preview đã được duyệt và promote thành `thanh-truc-vien-approved-v2`.
CombatArena hiện dùng bản chính thức với NPC và Bù Nhìn thật. Các số liệu và
caption bên dưới giữ ngữ cảnh của giai đoạn preview; trạng thái hiện hành xem
[handoff chính thức](../../MAP02_INTEGRATION.md). `build-report.json` là artifact
cục bộ, không đưa vào checkpoint hoặc ledger tái dựng.

```sh
python3 -B art-source/map-integration/build_map02_height_preview.py
python3 -B art-source/map-integration/build_map02_height_preview.py --verify
python3 -B -m unittest discover -s art-source/map-integration -p 'test_*.py' -v
```

Unity: **Huyen Lo → Map Artwork → Build Map02 Height Preview**, rồi **Open Map02
Height Preview**. Scene riêng `Assets/Gameplay/Scenes/Review/Map02HeightPreview.unity`,
origin(300,0), original H01/P00, motor, input, focus repair và camera Map01.
Arrows/Up/F5 giữ nguyên. Sau khi đổi focus, nhấp Game View trước khi chơi.

## Thay đổi đề xuất

| Cụm | Cao độ/độ chênh cũ → mới | Mục đích |
| --- | --- | --- |
| Đỉnh nhà nhỏ Tây | Y1080→1224; hạ144px /1,5u | Giảm chiều cao đỉnh; giữ nguyên công trình |
| Tuyến thấp Tây | Y1584→1512; nâng72px /0,75u | Khoảng đỉnh–tuyến thấp504→288px (5,25→3u) |
| Các bậc Tây | Dịch chọn lọc0/72/144px | Q2 tới:8→5 liên kết đi lên trong dữ liệu; Q2 về:6→5 |
| Đỉnh Điện | Y1008→1152; hạ144px /1,5u | Khoảng Điện–sân dưới432→288px (4,5→3u) |
| Bậc lên Điện Tây | 144/144/144→144/72/72px | Giữ lối dưới, các bậc dễ lên hơn |
| Lối tắt Đông | 216→144px (2,25→1,5u) | Mục tiêu một nhịp, kiểm riêng cả khoảng ngang |
| Cổng/đường vào Đông | Y1152→1224; hạ72px /0,75u | Đồng bộ bước cuối72px, cây/cổng/spawn/exit theo mặt đất |
| Sân luyện giữa và sân dưới Điện | Y1440 giữ nguyên | Giữ không gian luyện tập và bố cục trung tâm |
| Sàn gỗ tùy chọn | Y936→1080; hạ144px | Giữ gap216px trên mặt đất tương ứng; chủ đích nhánh hai nhịp |

Chi tiết toàn bộ19 surface: `height-table.json`. Mọi thay đổi nằm trong `layout.json`,
`scene.json`, `proposal.json`; đất được ghép lại bằng module gốc, đáy canvas cố định.
Không scale ảnh, không tạo texture mới, không vẽ đè panorama. Nhà/cổng và cây trúc
bám đất dịch nguyên module; núi và các cụm trúc nền xa giữ nguyên placement/hash.
Lõi panorama sân giữa x2520–4176 giữ nguyên RGBA; dải72px ở biên Tây nhận mép decal
đất và tán trúc dịch từ cụm kế bên. Cao độ, công trình và props sân giữa không đổi.

Hai mặt overlap vẫn riêng; thân đất kín và không sinh collider kín. Gap nhỏ nhất
ở đoạn nối đi bộ là144px:129,6px player body +6px upper edge còn8,4px khoảng hở.
Đây không phải kích thước phòng combat mới. Các vị trí chiến đấu/NPC được kiểm
riêng: hai mentor trên sân Điện không có trần; Bù Nhìn phụ dưới Điện có210px đến
đáy edge, silhouette114px +36px headroom còn60px. Native Bù Nhìn có canvas200×132,
opaque bbox[59,14,139,128], anchor[100,128], không resize. Marker phụ05 dịch X36px
(4500→4536) để toàn silhouette tránh phần bậc thấp; identity/count/group giữ nguyên.
NPC dùng conservative profile192×192+24px headroom; runtime art binding vẫn pending.

## Dữ liệu và kiểm chứng

- `exports/reference.json`: có năm minh họa Bù Nhìn đã duyệt để đối chiếu source.
- `exports/assembly.json`: environment không actor, dùng cho Play review.
- `exports/physics.json`:7 solid,13 one-way, boundary/camera, routes/samples đồng bộ.
- `exports/spatial.json`: hai mentor/năm Bù Nhìn, SafeAnchor, arrival/EdgeExit mới;
  dữ liệu đề xuất, chưa áp dụng vào WorldInteractableSession.
- `audit-before/after.json` và CSV: toàn bộ surfaces, route roles, rise/dx,
  candidates chồngX/tiếp giáp và headroom. Không phải runtime proof.
- `review/`: panorama cũ/mới/environment, Before/After, terrain-only, marker,
  vị trí đã đổi và audit overlay. Tất cả từ cùng dữ liệu nguồn.
- `SHA256SUMS`: khóa output preview và code generator/audit liên quan.

[Tiêu chuẩn kiểm cao độ chung](../../TERRAIN_HEIGHT_STANDARD.md) bắt buộc trước
bàn giao Map03–08. Công cụ không tự chỉnh artwork hay tạo route từ cặp surface.
Raw Unity captures, logs, test jobs và preservation proof ở
`/tmp/huyen-lo-map02-height-v1/`, ngoài Git. Trạng thái PASS chỉ được ghi khi có
kết quả Unity tương ứng; cảm giác di chuyển vẫn cần người dùng chơi và duyệt.
