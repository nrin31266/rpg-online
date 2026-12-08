# Map03 — Sương Hoa Nguyên / Height V1

**ACCEPTED HEIGHT V1** — người dùng duyệt ngày 2026-12-08. Bản chính thức
hiện tại là `suong-hoa-nguyen-approved-v2`; đây là dữ liệu preview lịch sử để đối chiếu.
Exporter không áp lại delta sau promotion; menu review dùng export chính thức.
Approval/layout/scene v1 được giữ nguyên trong `art-source/maps/suong-hoa-nguyen/approvals/`.
`art/maps/suong-hoa-nguyen/` sở hữu approved-v2; dữ liệu binding 25 mob thuộc export chính thức.

13248×2016px, PPU96, 138×21u; 27 mặt đứng, 13 khối solid, 14 mặt
one-way nguồn (hợp nhất thành12 collider đồng phẳng), 2 tường và camera bounds:
28 collider tổng cộng. Suối nguồn là cảnh nền, không có water trigger/gameplay.
Hai overlap giữ thân đất kín và hai mặt đứng độc lập; không cắt hang.

## Cao độ

Giữ nguyên toàn bộ tuyến đất thấp, chiều ngang, module PNG và camera/motor.
Chỉ đổi bảy cao độ trong dữ liệu preview; retile cột đất trên bằng tile đã có,
dịch nguyên cây/props/marker theo anchor, không scale/recolor.

| Surface | Y cũ→mới px (tính từ trên) | Hạ px/u |
| --- | --- | --- |
| OV_A_top_1 |1296→1368|72 /0,75|
| OV_A_top_2 |1224→1296|72 /0,75|
| OV_A_top_3 |1152→1224|72 /0,75|
| OV_A_top_4 |1080→1224|144 /1,5|
| OV_A_top_5 |1224→1296|72 /0,75|
| OV_B_top_1 |1368→1440|72 /0,75|
| OV_B_top_3 |1224→1296|72 /0,75|

Đỉnh overlap A cách tầng thấp432→288px; B tối đa360→288px. Các bậc tuyến
chính≤144px; nhánh A≤72px, B≤144px. Audit tĩnh không thay cho chơi thử.
`height-table.json` chứa đủ27 mặt đứng; `placement-changes.json` ghi các module
surface_props đã dịch. `exports/height-audit.json` bao gồm route roles, clearance
và cảnh báo hình học, không tự suy khả năng di chuyển từ đồ thị.

## Hai phương án mob — lịch sử trước tích hợp

`gameplay-roster.json` là snapshot25 slot thực đọc từ CombatArena tại checkpoint
Map02 b9258f934b404e6a383d1df2ed8dfc6b40bb878c. Runtime/catalog vẫn là nguồn
chân lý. `mob-placement-options.json`/CSV so sánh:

- Giữ gameplay:14 Nấm Lv2 +11 Sói Lv4, nguyên identity và11 nhóm nguồn; vị trí
  đã được chọn cho approved-v2, binding hiện hành tại export chính thức. Tuần tra giới hạn trên mặt bằng cùng Y, tránh mép tầng.
- Proposal artwork:6 Nấm +12 Sói, nguyên18 marker/10 nhóm đã duyệt, chỉ dịch Y
  cùng terrain preview. DS10 gần cửa Đông: cuối patrol cách trigger2,25u, cần
  người dùng quyết định trước tích hợp. Phương án25slot chừa9,75u.

Giữ AI, stats, drop, quest; combat definition hiện hành:respawn25s,detect6u,
leash12u (metadata artwork lịch sử đề xuất8u không được dùng để ghi đè runtime).
Q4 RNG35% Nấm Sương×5; Q5 Sói×8 không đổi. Nấm ở tuyến thấp, Sói ở các sân cao
và hai khoảng săn rộng; lane đủ body+36px headroom theo kiểm hình học. Patrol,
chase, respawn và mật độ chiến đấu thực tế **chưa kiểm thử bằng actor runtime**;
không có mob, NPC hoặc binding production mới trong scene review.

## Dựng và kiểm chứng

Từ repository root:

```sh
python3 -B art-source/map-integration/export_map03.py
python3 -B art-source/map-integration/export_map03.py --height-preview
python3 -B art-source/map-integration/plan_map03_mobs.py
python3 -B -m unittest discover -s art-source/map-integration -p test_map03.py
sha256sum -c art-source/map-integration/previews/map03-height-v1/SHA256SUMS
```

Exporter tái sử dụng operation tape/renderer gốc chỉ đọc. `reference.json` giữ
18 QA actor để so nguồn, `assembly.json` loại actor khỏi môi trường. Mỗi role có
4 frame nước240ms. Không đưa panorama vào input sprite. Approval/checksum gốc
được kiểm trước export; checksum preview là ledger riêng, không phải approval.

Unity menu: **Huyen Lo / Map Artwork / Build Map03 Height Preview**, sau đó
**Open Map03 Height Preview**. Scene:
`Assets/Gameplay/Scenes/Review/Map03HeightPreview.unity`.
Builder dùng H01 prefab, camera, physics và ReviewInputActionRepair hiện hành.
F5 trong review reset motor; không đổi chức năng F5 của CombatArena.

Kết quả thực tế và giới hạn: xem `../../MAP03_REVIEW.md`. Chỉ commit/push Map02;
Map03 chưa commit/push. Production approved-v2 hiện đã tích hợp để nghiệm thu; xem `../../MAP03_INTEGRATION.md`.
