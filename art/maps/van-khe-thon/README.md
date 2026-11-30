# Map 01 — Vân Khê Thôn

**APPROVED_ARTWORK — `van-khe-thon-approved-v1`.** Người dùng duyệt toàn cảnh,
kiến trúc, địa hình nhiều cao độ, hai overlap Mộc An/Yên Thảo và cụm cầu–suối
`forest-bridge-stream-01-approved-v1`. Chỉ chuẩn hóa/dọn dữ liệu; không đổi pixel,
placement, màu, kích thước hoặc nhịp nước. Chưa import và kiểm runtime Unity.

- [Toàn cảnh chính thức 6048×1728](review/panorama.png).
- [Terrain-only](review/terrain-only.png), [QA](review/qa.png).
- H01/P00 native, crop 1920×1080: [Tây](review/gameplay-west.png),
  [Trung tâm](review/gameplay-center.png), [Đông](review/gameplay-east.png).
- [Toàn bộ module](review/modules-sheet.png).
- Cầu–suối: [native](review/bridge-stream.png), [H01](review/bridge-h01.png),
  [module](review/bridge-modules.png), [layer](review/bridge-layers.png),
  [collision proposal](review/bridge-collision.png), [flow GIF](review/stream-flow.gif).
- [Layout](layout.json): visual layers, mask decal, surface/solid đề xuất, hai
  overlap, 5 NPC, 3 cửa, spawn, route và ghi chú Q1/Q2. Hệ tọa độ native Y xuống,
  cell 72px, khung 84×24. `decal_mask_tiles` chỉ phục vụ clip decal, không là map khác.
- [Scene](scene.json): assembly, placement kiến trúc/cảnh quan, catalog/neo, material
  finish và camera. [Manifest](manifest.json), [approval](approval.json), [checksum](SHA256SUMS).
- [Nguồn và cách kiểm](../../../art-source/maps/van-khe-thon/source.md).

## Dựng lại từ root repository

```bash
python3 -B art-source/maps/van-khe-thon/build.py
python3 -B art-source/maps/van-khe-thon/build.py --verify
python3 -B -m unittest discover -s art-source/maps/van-khe-thon -p 'test_*.py' -v
sha256sum -c art/maps/van-khe-thon/SHA256SUMS
```

Builder không gọi các builder lịch sử, không cần ảnh review cũ hoặc NSO để render.
Dựng trong bộ nhớ và kiểm khóa approved trước khi ghi; file khớp byte không ghi lại.
Panorama và các ảnh cầu được giữ nguyên byte; QA/module/gameplay là các góc review
hiện hành dựng từ cùng dữ liệu. Hai board QA cầu được tái dựng đúng byte approved;
QA toàn map dùng cùng dữ liệu hiện hành.

## Visual và collision tách riêng

Hai khối upper vẫn nguyên thân đất, không khoét hang; lower actor render phía
trước đất. `overlap_surfaces` dùng cạnh ngang một phía khi rơi xuống, cho qua từ
bên dưới, không DropThrough. Thân đất không tự sinh collider; `solid_regions`
là khối chặn riêng. Không thay thành cầu treo hoặc một surface duy nhất theo X.
`surfaces` giữ tên logical cũ; `overlap_surfaces` sở hữu hỗ trợ vật lý tại vùng
chồng hình. `local_traversal_links` ghi override endpoint cầu; đồ thị cũ không phải
bằng chứng runtime. Jump/Fall, tiếp xúc nước và camera vẫn PENDING.

Shared Forest Kit/cầu chỉ có một bản ở package riêng. Kiến trúc và module terrain
riêng giữ ở `sprites/`; hình vẽ nguồn còn đầy đủ trong source master. Không có
Unity scene/prefab hoặc code gameplay trong package này.
