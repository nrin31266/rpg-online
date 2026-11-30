# Map08 — Luận Võ Đài

**luan-vo-dai-approved-v1 · APPROVED_ARTWORK · Forest · 2880×1440 px · PPU96.**
Người dùng duyệt Polish02 hiện hành. Approval chỉ chốt artwork; Unity integration và gameplay runtime
vẫn **PENDING**, chưa chứng nhận camera, collision, movement hoặc cân bằng PvP.

## Phiên bản được khóa

Panorama, 40 module local, hai giá vũ khí shared, palette, 97 placement, layout và scene giữ nguyên byte
so với Polish02. Không Polish03, không redesign. `approval.json` sở hữu trạng thái hiện hành;
scene/layout và nhãn QA cũ giữ nguyên byte, nên các chữ `REVIEW_PENDING`/Polish02 trong recipe/overview
là provenance trước duyệt, không thay trạng thái APPROVED_ARTWORK.

- Sân đá phẳng X144..2736 (27u), Y1008; hai biên solid [0,0,144,1440] và [2736,0,144,1440].
- Match spawn A (1008,1008) nhìn phải; B (1872,1008) nhìn trái: cách9u, cùng cao độ,
  mỗi phía cách biên của mình9u. Tọa độ/kích thước vẫn là **PROPOSAL**.
- Một surface solid và nền [144,1008,2592,432]; route Tây–Đông WALK liên tục.
  Không bậc, overlap, one-way, vật cản, hazard hoặc surface trên mái/lan can.
- Tất cả placement PNG là visual-only. Collision/surface độc lập, không suy collider từ alpha.
- H01/P00 native192×192/root(96,164); chỉ mirror trong RAM để review hướng đối diện.
- Không NPC, quái, SafeAnchor, safe lobby hoặc khán đài; không tạo gameplay/portal mới.
- SpecialGate từ Vân Khê Thôn sau accepted wager; return theo lifecycle, không EdgeExit bỏ trận,
  không kết nối Map07. Khung mái thoáng là landmark, không Interact trigger.
- Luật PvP1v1, chênh cấp≤5, stake1000–10000 bước1000, HELD→countdown→ACTIVE,
  timeout120s đều sống DRAW không so HP theo owner. Q9 Lv12 tùy chọn, không tự tạo min-level gate.

Còn OPEN/PENDING: spawn/kích thước production, countdown, physical hosting MatchId, camera/clamp/jump,
LoS/đạn, truy đuổi Kiếm/Cung, corner pressure và balance. Native1920×1080 chỉ bao20×11.25u;
pair đứng hai cực cần crop owner riêng, không tự thêm shared-camera/autozoom. Proxy±30×139px chỉ kiểm tĩnh.

## Module và nguồn dùng chung

40 module riêng trong sprites/: 5court_field,5court_cap,footing_trim,boundary_wall,
16 cấu kiện khung mái/lan can/cờ/đèn,12 background far/mid/foliage/precinct.
Giữ cả 21 module Review01 còn được dùng; không còn module cửa kín/rào nhọn/vách cũ riêng để xóa.
ID gate_leaf_left/right hiện là hai hồi vách hẹp đã duyệt, **không phải cửa kín lỗi thời**.
Kích thước/anchor/layer/join/hash chính xác ở scene.asset_catalog và approval.locked_outputs.

Dependency bắt buộc, read-only:

- Map02: art/maps/thanh-truc-vien/sprites/sword_rack.png và bow_rack.png.
- Map01: art-source/maps/van-khe-thon/draw.py (Pixel) và renderer.py (actor/font helpers).
- Nhân vật: art/characters/player/vo-phuc/atlas.json, body-atlas.png,
  art/characters/player/heads/h01-idle.png.
- DejaVuSans hệ thống; version/font hash ghi trong manifest.

Không copy asset shared. Không dùng NSO, panorama cũ hoặc ảnh so sánh làm nguồn build.
Art nguồn vẽ Python/Pillow cụm3px nearest; chữ plaque native1px alpha nhị phân là ngoại lệ đã có.
Ánh sáng overhead, gỗ trầm/đá xám/mái xanh xám/đỏ tiết chế. Không animation mới/GIF.

## Review chính thức

19 PNG trong review/:

- panorama.png; terrain-only.png; overview.png.
- gameplay-west.png, gameplay-center.png, gameplay-east.png: native1920×1080, pair tại spawn.
- duel-near-native.png; duel-far-west-native.png; duel-far-east-native.png:
  pair gần/hai cực và cận hai trụ biên ở native.
- closeup-architecture.png (1440×1080); closeup-foundation.png (1920×576);
  closeup-balustrade.png (960×576). Hai ảnh đầu đổi tên từ sample, byte giữ nguyên;
  ảnh lan can là crop native từ cùng scene đã duyệt, không artwork mới.
- modules-terrain.png; modules-architecture.png; modules-background.png.
- qa-spawn-lifecycle.png; qa-approach.png; qa-surface-collision-route.png;
  qa-seam-anchor-layers.png. Spawn QA gồm đối xứng9u/9u/9u; geometry QA giữ đủ surface/solid/route.

Đã xóa8 review không cần: comparison-nso.png, comparison-huyen-lo.png,
polish02-sample-architecture.png, polish02-sample-rail-boundary.png, polish02-sample-gameplay.png,
review01-vs-polish02.png, background-before-after.png, sample-03-gameplay-native.png.
Đã xóa source/review01-comparison.png và toàn bộ logic comparison/sample-only; không archive.
Không xóa module đang dùng; giữ 40/40 PNG cùng hai giá shared.

## Build và verify

Tại ROOT repository:
```bash
python3 -B art-source/maps/luan-vo-dai/build.py
python3 -B art-source/maps/luan-vo-dai/build.py --verify
python3 -B art-source/maps/luan-vo-dai/test_map.py
sha256sum -c art/maps/luan-vo-dai/SHA256SUMS
```

Builder kiểm toàn bộ ledger, approval, shared inputs, layout/scene/placement trước ghi;
dựng toàn bộ output trong RAM rồi so mọi hash approved và pixel RGBA panorama.
Nếu bất kỳ lock sai/thiếu, dừng trước writer; không tự sửa ledger/approval hoặc ghi đè artwork khác.
`--verify` không ghi. Không còn --samples hoặc recipe/fixture trung gian.
Chỉ approval/manifest/README ghi trạng thái approved; không chỉnh scene/layout đã khóa.

Tổng hợp tám map, dependencies, dung lượng, SHA và các artwork còn thiếu: art/maps/README.md.
