# Map04 — Trúc Ảnh Lâm

**truc-anh-lam-approved-v2 · APPROVED_ARTWORK** — người dùng duyệt bản cuối
`CORRECTION / P02 mass + face detail`, năm module đá tại 16 placement.
Height V1 đã duyệt được tích hợp vào CombatArena; nghiệm thu gameplay đang REVIEW_PENDING. Không polish/redesign.

[Toàn cảnh chính thức](review/panorama.png): **20160×2592px**, 280×36 ô 72px,
**PPU96**, 210×27u. H01/P00 native 192×192, root (96,164); không scale actor/mob.

## Bố cục review

| Khu | Phạm vi X native | Vai trò |
| --- | --- | --- |
| Bìa đồng hoa | 0–1440 | Chuyển từ Sương Hoa Nguyên; 8u đầu an toàn, SafeAnchor duy nhất |
| Đường suối / Sói | 1440–4320 | Đường thấp, suối nền sau đường khô; TA1–TA2 |
| Trúc tây / cầu thấp | 4320–7776 | TA3/TA4/TA5 trên ba cao độ; overlap A, cầu gỗ riêng |
| Trấn ấn / rừng sâu | 7776–13248 | TA6/TA7/TA9; overlap B, trấn ấn nứt, sân thấp rộng |
| Vách rêu / trúc cổ | 13248–18720 | TA8/TA10, overlap C, cụm trúc cổ, đá/rễ |
| Cầu ra Bạch Vân | 18720–20160 | Đá và cao độ tăng dần; 8u cuối an toàn, EdgeExit |

Các vùng là tổ chức cảnh quan đề xuất, không phải cơ chế hay nhiệm vụ mới. Ba nhánh cầu gỗ rời có trụ/thanh chống; tuyến đất thấp vẫn có đường riêng. Không có nhà, NPC hoặc boss mới.

## Nội dung theo World và Quest

- Seed TA1–TA10: **6 Sương Lang Lv4** (TA1–3, mỗi nhóm 2); **8 Trúc Giáp Thú Lv8** (TA4/6/7/8, mỗi nhóm 2); **8 Huyền Nhãn Phong Lv10** (TA5/9/10 = 3/2/3).
- 22 slot là seed authoring đề xuất, không phải bằng chứng có 22 quái hoạt động runtime. Ground WalkRegion giới hạn cùng mặt đứng, không cho AI tự nhảy/chuyển tầng; flying có vùng bay và root riêng.
- Cửa Tây về Sương Hoa Nguyên; điều kiện vào Trúc Ảnh theo Q6Completed + Lv5. Cửa Đông sang Bạch Vân Nhai theo Q8Completed, không tự thêm level gate.
- Q8: sau Q7Completed + Lv8, Lâm Bá giao/trả; nhặt tay 2 Dấu Trọc Khí RNG từ đúng Trúc Giáp Thú khi quest active, sau đó hạ 1 Trúc Giáp Linh Biến có đóng góp ≥20%. Không tạo vật phẩm cố định, quái riêng, Linh bắt buộc hoặc ping vị trí.
- `TA4_BrokenSeal` là cảnh quan cốt truyện, **không phải điểm Interact/triệu hồi**. Q7 vẫn làm ở Bách Luyện; Q11 OPEN không được chốt thêm trong package này.

Nguồn yêu cầu: [World](../../../docs/01-design/world-and-content.md), [Quest](../../../docs/01-design/quests-and-narrative.md), [Art](../../../docs/03-art/art-and-visual-production.md), [Runtime](../../../docs/02-technical/gameplay-runtime.md).

## Đất chồng hình và giới hạn

Ba vùng `OV_A/B/C` có profile, chiều dài và nhịp cao thấp khác nhau. Hình thân đất tầng trên **kín/opaque**, actor tầng dưới vẽ phía trước hình đất, không khoét hang. Lower cap/body tái sử dụng Map01/03 trực tiếp.

`visual_layers` không tự tạo collider. `solid_regions` chỉ là khối nền thấp; `overlap_surfaces` là **PROPOSAL ngoại lệ one-sided edge** cho mặt đất trên: đỡ khi rơi từ trên, đi lên xuyên cạnh, không DropThrough. Đây chưa phải thay đổi hợp đồng solid production. Cầu gỗ dùng proposal one-way riêng có DropThrough. Không slope/ladder/climb. `routes` chỉ là liên kết Jump/Fall và quay lại dự kiến; kiểm tĩnh không chứng minh nhảy qua được.

Tham chiếu local: body .62×1.45u; tốc độ 4.5u/s; Kiếm thường 1.2u/S1 1.7u; Cung6.5u; tầm xa quái5u. Chiều ngang / tốc độ ≈46.67s **không gồm nhảy, giao chiến, chờ hoặc quay lại**, không phải thời gian đi map đã đo.

PENDING Unity: collision ngoại lệ, Jump/Fall/DropThrough, camera, LoS, bay/targeting khác tầng, tiếp cận/rút lui, safe perch, aggro/leash, respawn, tranh bãi, combat và quest. Không báo PASS runtime từ ảnh hay unit test.

## Package chính thức và dựng lại

- `sprites/`: 37 module cục bộ, giữ nguyên byte; không sprite thử nghiệm/trùng.
- `review/`: 31 file chính thức — panorama, terrain-only, overview, ba camera và sáu
  khu gameplay native, 12 cận cảnh, ba overlap có H01 trên/dưới, ba tuyến cầu,
  bảng module, QA surface/collision/route/spawn và 16 vị trí đá; GIF nước 4×240ms.
- `layout.json` và `scene.json` giữ đúng Height V1 đã duyệt; 22 slot artwork, surface,
  collision proposal, routes, SafeAnchor, quest, cửa, framing và placement.
- `approval.json` sở hữu trạng thái duyệt, hash recipe/input/output, RGBA panorama,
  ba layer overlap và đúng năm record ảnh đá cuối cùng. `manifest.json` công bố
  catalog qua các input/output hash và dependency; `SHA256SUMS` khóa toàn package/source.
- Các giá trị `status`/`polish_version` trong JSON recipe và một số nhãn review là
  dấu vết vòng review đã đóng băng; không sửa chúng để giữ byte. Trạng thái artwork
  hiện hành thuộc approval/manifest này. Collision và runtime vẫn PROPOSAL/PENDING.
- Source tại `art-source/maps/truc-anh-lam/`: builder, renderer, generator, regression,
  provenance và `rock-mass/` gồm năm **source master góc cạnh bắt buộc**. Chúng là
  nguồn khối Polish02 để vẽ face detail, không phải fixture review hay bản map cũ.
  Không dùng panorama làm input; không giữ renderer/generator đá tròn bị từ chối.

Dependency chỉ đọc, không sao chép/sửa: Forest Kit01, Forest Bridge Stream01,
Map01 (lower soil/strata, palette/compositor H01), Map02 (load/material helper),
Map03 (cap/vách/hoa/bờ/nước), H01/P00 và mob178/131/134. Manifest liệt kê từng path/hash.
NSO chỉ là nghiên cứu; build không còn đọc screenshot NSO hoặc fixture so sánh.

Từ root repository:

```bash
python3 -B art-source/maps/truc-anh-lam/build.py
python3 -B art-source/maps/truc-anh-lam/build.py --verify
python3 -B art-source/maps/truc-anh-lam/test_map.py
sha256sum -c art/maps/truc-anh-lam/SHA256SUMS
```

Builder kiểm checksum hiện có **trước khi render hoặc ghi**; sau đó kiểm approval,
input, toàn bộ byte đầu ra và RGBA panorama trước lần ghi đầu tiên. Sai lock thì
thất bại, không tự duyệt lại hoặc ghi đè artwork. `--verify` không ghi file.
Danh sách cleanup/provenance nằm trong [source.md](../../../art-source/maps/truc-anh-lam/source.md).
Không archive, không Unity/runtime, không commit/push, không bắt đầu Map05.

## Height V1 approved-v2

Người dùng duyệt map04-height-v1 ngày 2026-12-08. Cao độ, tuyến cầu và overlap giữ đúng preview; module PNG giữ nguyên. Lịch sử approved-v1 ở art-source/maps/truc-anh-lam/approvals/. Runtime tích hợp đang REVIEW_PENDING; 22 actor trong panorama là minh họa artwork, 24 actor gameplay dùng spatial.json riêng.
