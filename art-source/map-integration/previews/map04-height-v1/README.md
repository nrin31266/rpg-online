# Map04 — Trúc Ảnh Lâm / Height V1

REVIEW_PENDING. Source approved-v1 giữ nguyên; không bind production NSO135.
Canvas20160×2592px, PPU96,210×27u, ba overlap và ba tuyến cầu.
Dữ liệu layout/scene ở đây là bản sao preview; module PNG không thay byte.

`height-table.json` ghi cao độ cũ→mới. Giảm bậc216px ở overlapA/cầuB và
nâng đáy trũng GROUND_18 một grid72px. Các bậc đã đạt72–144px giữ nguyên.
Visual/surface/collision cùng hệ; không scale hoặc recolor. Suối decorative.
Wood source yêu cầu DropThrough nhưng review physics hiện hành chưa hỗ trợ;
không bật cơ chế mới, đi về qua mép cầu.

Builder dùng HuyenLoMapPhysicsBuilder, prefab H01, camera và ReviewInputActionRepair
hiện hành. Scene `Assets/Gameplay/Scenes/Review/Map04HeightPreview.unity`.
Menu Huyen Lo / Map Artwork / Build Map04 Height Preview, sau đó Open.
F5 trong review reset motor, không đổi shortcut CombatArena.

```bash
python3 -B art-source/map-integration/export_map04.py --height-preview
python3 -B art-source/map-integration/plan_map04_mobs.py
python3 -B art-source/map-integration/review_map04.py
python3 -B -m unittest discover -s art-source/map-integration -p test_map04.py
```

24 slot proposal giữ4Sói/10GiápThú/10HuyềnNhãnPhong. Catalog, level, group,
AI và số lượng gốc không đổi. Chưa chạy AI thực tế trên layout mới.
SealPlacement_1 là QuestProp Q11 Lv15, không phải decor TA4_BrokenSeal/Q8.
Đây là phương án spatial để duyệt, chưa ghi vào CombatArena.
