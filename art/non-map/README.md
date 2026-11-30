# Bộ art ngoài map đã chốt

**Bổ sung icon 2026-11-30:** [3 áo giáp nửa thân +3 giày +3 thắt lưng](items/clothing/README.md) theo Hắc Giáp/Xích Diệm/Kim Long: sheet sáu áo/giày giữ nguyên, ba đai vẽ lại trên sheet riêng. Chỉ icon inventory, chưa gán catalog hoặc thêm slot/stat. Phạm vi hoãn bên dưới là mốc trước bổ sung này.

Chủ dự án chọn artwork và vị trí `art/` ngày2026-11-30. Giữ player/quái, không vẽ Boss/map hoặc Áo/Quần/Giày. Chọn hình chưa là nghiệm thu Unity.

| Nhóm | Xem / tra cứu |
| --- | --- |
| Item | [47 item có tên/mã](items/README.md) · [Bảng xem nhanh](items/overview.png) |
| Skill | [Basic +6 active,4 nội tại và hình đã chọn](skills/README.md) |
| NPC | [7 NPC idle](npc/idle/all-idle.gif) · [14 frame](npc/idle/frames.png) · [Config](npc/idle.json) |
| UI | [Kit dùng chung](ui/kit.png) · [Đối chiếu21 chức năng](source.md#rà-bộ-ui) |
| Đạo cụ / hiệu ứng | [12 hình đạo cụ](props/sheet.png) · [8 primitives](effects/sheet.png) |
| Nguồn / mã | [Provenance và phần còn lại](source.md) · [Master catalog](catalog.json) · [70 crop/source rect](icons.json) |

`source/` giữ prompt và các sheet item/NPC/skill; UI/props/effects master nằm ngay nhóm chức năng. `tools/` chỉ giữ hai exporter và regression NPC. Đã bỏ bảng tổng quan năm loại và các bản lựa chọn cũ.

Mã trên PNG là mã artwork ổn định trong bộ này, không tự cấp ID gameplay. Tên không đốt vào sprite; bảng xem nhanh có tên/mã. Quest studies và travel P1 tách riêng trong index.

Tái xuất từ repo root:

```sh
python -B art/non-map/tools/export_icons.py
python -B art/non-map/tools/build_npc_idle.py
python -B -m unittest discover -s art/non-map/tools -p test_npc_idle.py -v
```

Còn lại: cắt UI/nine-slice và chuẩn kích thước native lúc ráp game; layout/font/focus; căn đạo cụ, effect motion/lifetime; nghiệm thu camera/import. Q11 tên/ID/placement và số/giá/Tinh Hoa hai slot mới theo design owner. Chưa cần vẽ thêm nhóm bitmap riêng trong phạm vi đã chốt.
