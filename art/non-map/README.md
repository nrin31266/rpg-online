# Bộ art ngoài map đã chốt

[Icon Giáp](items/clothing/README.md) gồm Hắc Giáp, Xích Diệm và Kim Long. Mỗi món đổi cả bộ thân khi mặc. Bộ nguồn còn chờ nghiệm thu trong Unity.

| Nhóm | Xem / tra cứu |
| --- | --- |
| Item | [47 icon nền](items/README.md) · [3 icon Giáp](items/clothing/README.md) · [Toàn bộ 73 ô preview](items/slot-preview.png) |
| Skill | [Basic +6 active,4 nội tại và hình đã chọn](skills/README.md) |
| NPC | [7 NPC idle](npc/idle/all-idle.gif) · [14 frame](npc/idle/frames.png) · [Config](npc/idle.json) |
| UI | [Khung HD](ui/frames-hd.png) · [Ô và viền HD](ui/slots-hd.png) · [Glyph HD](ui/glyphs-hd.png) · [Preview pixel](ui/preview.png) · [59 sprite rời](ui/manifest.json) · [Cách ghép kit](source.md#rà-bộ-ui) |
| Đạo cụ / hiệu ứng | [12 hình đạo cụ](props/sheet.png) · [8 primitives](effects/sheet.png) |
| Nguồn / mã | [Provenance và phần còn lại](source.md) · [Master catalog](catalog.json) · [70 crop/source rect](icons.json) |

`source/` giữ prompt và các sheet item/NPC/skill; UI/props/effects master nằm ngay nhóm chức năng. `tools/` chỉ giữ hai exporter và regression NPC. Đã bỏ bảng tổng quan năm loại và các bản lựa chọn cũ.

Mã trên PNG là mã artwork ổn định trong bộ này, không tự cấp ID gameplay. Tên không đốt vào sprite; bảng xem nhanh có tên/mã. Quest studies và travel P1 tách riêng trong index.

Tái xuất từ repo root:

```sh
python -B art/non-map/tools/export_icons.py
python -B art/non-map/tools/export_ui_kit.py
python -B art/non-map/tools/build_npc_idle.py
python -B -m unittest discover -s art/non-map/tools -p test_npc_idle.py -v
```

Kit đã cắt và xuất cho bản thử. Cần kiểm độ đọc, font tiếng Việt và cách ghép trong Unity.
