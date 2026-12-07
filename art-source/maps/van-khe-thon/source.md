# Nguồn Map 01 — Vân Khê Thôn

Trạng thái: APPROVED_ARTWORK, `van-khe-thon-approved-v2`; reviewer: người dùng.
Tác giả artwork/module: Codex, Python/Pillow + JSON; không AI/PixelLab trong bộ map.
Nguồn hình khối tham khảo: thư viện NSO nội bộ (Tone022, Haruna027, Chakumi038,
Oshin048 và các map làng/cầu). Chỉ học cấu trúc; không dùng raster NSO trong map.
Công cụ kiểm cleanup: Python 3.12/Pillow 10.2. Artwork đã duyệt không vẽ lại.

Entry duy nhất: `art/maps/van-khe-thon/README.md`. Layout/scene là dữ liệu hiện hành;
không cần layout hoặc review lịch sử. Renderer gom chính các thuật toán đã tạo
panorama approved, giữ thứ tự compositing, clipping mask, palette và tọa độ.

## Source master và export

- `draw.py` + `polish.py`: 59 sprite kiến trúc/cảnh vật → `sprites/*.png`.
  Giữ nguyên byte hai file master; polish là một phần của công thức cuối, không
  giữ thêm renderer hoặc ảnh của phiên bản cũ.
- `draw_terrain.py`: 21 module lower cap/body, junction, rễ và ridge →
  `sprites/terrain/`, catalog/anchor ở scene.
- `draw_edges.py`: các edge/corner đất và decor nước đang dùng →
  `sprites/terrain/`; chỉ lấy palette/tile Forest Kit hiện hành, không dùng layout cũ.
- `renderer.py`: assembly sprite, lớp đất/material, actor H01/P00 chỉ đọc và
  primitive support/clearance để review. Không phải physics engine.
- `build.py`: render một map approved, khóa hash trước ghi, manifest/checksum.
- `test_map.py`: regression hình ảnh, primitive overlap, marker, cầu/nước và source.
- `cleanup-report.json`: kiểm kê trước/sau, danh sách file xóa và mapping di chuyển;
  chỉ metadata kiểm chứng, không chứa bản sao artwork/review lịch sử.

Shared: 21 module Forest Kit giữ nguyên ở `art/maps/forest-kit-01/`; 21 module
cầu–suối ở `art/maps/forest-bridge-stream-01/`, source/recipe ở package tương ứng.
Asset riêng không sao chép sang shared kit. Sheet module chỉ là bảng tham chiếu;
không import đồng thời sheet và các PNG riêng vào Unity.

## Bảo toàn / kiểm

`approval.json` khóa hash của panorama và asset đã duyệt, cùng bốn hash raw RGBA
của hai upper/lower. Map 6048×1728, neo H01 giữ nguyên. Cầu deck solid y1152,
nước y1296, đáy y1368; cột/chân liên tục và flow 4×240ms không đổi.

```bash
python3 -B art-source/maps/van-khe-thon/build.py
python3 -B art-source/maps/van-khe-thon/build.py --verify
python3 -B -m unittest discover -s art-source/maps/van-khe-thon -p 'test_*.py' -v
sha256sum -c art/maps/van-khe-thon/SHA256SUMS
```

Các kiểm Python xác nhận dữ liệu/static render. Phase02B đã kiểm Jump/Fall,
overlap, camera và trigger/đáy nước trong scene Unity review; lối vào/ra nước
vẫn bị deck/bờ kín. Phase02C review vị trí NPC/spawn/arrival, chưa chứng minh
hội thoại, quest hoặc chuyển vùng trong CombatArena. Không commit/push.


Height V1 đã được promote chính xác từ preview người dùng duyệt. Approval v1
nguyên byte và delta số liệu nằm ở `approvals/`; approval mới khóa layout/scene,
renderer/builder và crop source trước mọi ghi output. `height_modules.py` tái tạo
ba crop root đã duyệt từ module gốc. Không dùng PNG panorama làm nguồn.
Pipeline Unity adapter tại `art-source/map-integration/`; Phase02C chỉ review NPC
và chuẩn bị dữ liệu không gian. Gameplay trong CombatArena chưa được thay map.
