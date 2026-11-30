# Map Huyền Lộ — tám package artwork chính thức

**Artwork map: 8/8 APPROVED_ARTWORK.** **Cleanup: 8/8 đã hoàn thành và kiểm chứng.**
**Unity integration: PENDING. Gameplay runtime: PENDING.** Chỉ artwork được duyệt; không đánh dấu toàn bộ dự án Huyền Lộ hoàn thành.

Nguồn phiên bản/trạng thái: approval.json từng package. Kiểm kê read-only ngày2026-11-30; không sao chép panorama hoặc sửa artwork Maps01–07.

| Map | Phiên bản approved | Trạng thái | Entry point |
| --- | --- | --- | --- |
| 01 — Vân Khê Thôn | `van-khe-thon-approved-v1` | APPROVED_ARTWORK | [Package](van-khe-thon/README.md) · [Panorama](van-khe-thon/review/panorama.png) · [Approval](van-khe-thon/approval.json) |
| 02 — Thanh Trúc Viện | `thanh-truc-vien-approved-v1` | APPROVED_ARTWORK | [Package](thanh-truc-vien/README.md) · [Panorama](thanh-truc-vien/review/panorama.png) · [Approval](thanh-truc-vien/approval.json) |
| 03 — Sương Hoa Nguyên | `suong-hoa-nguyen-approved-v1` | APPROVED_ARTWORK | [Package](suong-hoa-nguyen/README.md) · [Panorama](suong-hoa-nguyen/review/panorama.png) · [Approval](suong-hoa-nguyen/approval.json) |
| 04 — Trúc Ảnh Lâm | `truc-anh-lam-approved-v1` | APPROVED_ARTWORK | [Package](truc-anh-lam/README.md) · [Panorama](truc-anh-lam/review/panorama.png) · [Approval](truc-anh-lam/approval.json) |
| 05 — Bạch Vân Nhai | `bach-van-nhai-approved-v1` | APPROVED_ARTWORK | [Package](bach-van-nhai/README.md) · [Panorama](bach-van-nhai/review/panorama.png) · [Approval](bach-van-nhai/approval.json) |
| 06 — Xích Nham Cốc | `xich-nham-coc-approved-v1` | APPROVED_ARTWORK | [Package](xich-nham-coc/README.md) · [Panorama](xich-nham-coc/review/panorama.png) · [Approval](xich-nham-coc/approval.json) |
| 07 — Cổ Ấn Cấm Địa | `co-an-cam-dia-approved-v1` | APPROVED_ARTWORK | [Package](co-an-cam-dia/README.md) · [Panorama](co-an-cam-dia/review/panorama.png) · [Approval](co-an-cam-dia/approval.json) |
| 08 — Luận Võ Đài | `luan-vo-dai-approved-v1` | APPROVED_ARTWORK | [Package](luan-vo-dai/README.md) · [Panorama](luan-vo-dai/review/panorama.png) · [Approval](luan-vo-dai/approval.json) |

## Kiểm kê kích thước và dung lượng

PPU96 là tỷ lệ artwork/review, không khóa geometry/camera production. Số module tính toàn bộ PNG riêng (kể cả sprites/terrain) được manifest khóa và đối chiếu file/hash thực tế, không theo catalog/local_modules lịch sử đã bị loader approved thay thế. Dung lượng là byte trên filesystem, không phải dung lượng Unity build.

| Map | Panorama px | PPU / family | Module riêng | Review PNG+GIF | Package: file / byte | Source: file / byte |
| --- | --- | --- | --- | --- | --- | --- |
| 01 | 6048×1728 | 96 / Forest | 91 | 12+1 | 110 / 2,826,938 | 9 / 176,641 |
| 02 | 6912×2016 | 96 / Forest | 58 | 14+0 | 78 / 4,148,698 | 5 / 62,431 |
| 03 | 13248×2016 | 96 / Forest | 28 | 17+1 | 52 / 7,003,264 | 5 / 61,024 |
| 04 | 20160×2592 | 96 / Forest | 37 | 30+1 | 74 / 20,113,367 | 10 / 108,531 |
| 05 | 17280×4032 | 96 / Mountain | 77 | 26+1 | 110 / 15,581,525 | 5 / 81,605 |
| 06 | 18432×3744 | 96 / Mountain | 35 | 31+0 | 72 / 11,264,469 | 5 / 80,195 |
| 07 | 18144×4032 | 96 / Ancient | 55 | 32+0 | 93 / 11,898,491 | 5 / 88,475 |
| 08 | 2880×1440 | 96 / Forest | 40 | 19+0 | 65 / 2,000,837 | 5 / 57,777 |

Map01 dùng thêm21 tile Forest Kit và21 module Forest Bridge & Stream; 91 module riêng gồm59 kiến trúc/scenery và32 PNG trong sprites/terrain. Map06 scene giữ catalog/local_modules lịch sử42, nhưng pipeline approved dùng effective_asset_catalog với35 PNG riêng; các path lịch sử không còn được loader đọc. Các tham chiếu shared vẫn giữ nguyên. Không sửa scene chỉ để chuẩn hóa số kiểm kê.

## Dependency dùng chung

Mỗi manifest/SHA256SUMS giữ path và hash cụ thể. Bảng sau liệt kê scope, gồm PNG, nhân vật/quái và helper source read-only; không phải yêu cầu copy các file sang map.

Sau khi hợp nhất main `2c1d4fe`, bốn đầu vào review cũ (H01 Idle, atlas JSON,
body atlas và Bù Nhìn Idle) được giữ nguyên byte trong
[bundle nguồn approved](../../art-source/maps/approved-inputs/README.md).
Tám map trỏ tới bundle để tái dựng đúng review đã duyệt; tài nguyên nhân vật/mob
mới của main vẫn là bộ hiện hành. Chỉ đường dẫn dependency trong scene và hash
metadata đổi; layout, placement/gameplay proposal và PNG/GIF map không đổi.
Bundle không phải archive prototype, không dùng để ghi đè art hiện hành hoặc import Unity.

| Map | Scope dependency ngoài package |
| --- | --- |
| 01 | `art-source/maps/approved-inputs`; `art/maps/forest-bridge-stream-01`; `art/maps/forest-kit-01` |
| 02 | `art-source/maps/van-khe-thon`; `art-source/maps/approved-inputs`; `art/maps/forest-kit-01`; `art/maps/van-khe-thon` |
| 03 | `art-source/maps/thanh-truc-vien`; `art-source/maps/van-khe-thon`; `art-source/maps/approved-inputs`; `art/maps/forest-bridge-stream-01`; `art/maps/forest-kit-01`; `art/maps/thanh-truc-vien`; `art/maps/van-khe-thon`; `art/mods/178`; `art/mods/53` |
| 04 | `art-source/maps/thanh-truc-vien`; `art-source/maps/van-khe-thon`; `art-source/maps/approved-inputs`; `art/maps/forest-bridge-stream-01`; `art/maps/forest-kit-01`; `art/maps/suong-hoa-nguyen`; `art/maps/van-khe-thon`; `art/mods/131`; `art/mods/134`; `art/mods/178` |
| 05 | `art-source/maps/thanh-truc-vien`; `art-source/maps/truc-anh-lam`; `art-source/maps/van-khe-thon`; `art-source/maps/approved-inputs`; `art/maps/forest-kit-01`; `art/maps/truc-anh-lam`; `art/maps/van-khe-thon`; `art/mods/134` |
| 06 | `art-source/maps/bach-van-nhai`; `art-source/maps/thanh-truc-vien`; `art-source/maps/truc-anh-lam`; `art-source/maps/van-khe-thon`; `art-source/maps/approved-inputs`; `art/maps/bach-van-nhai` |
| 07 | `art-source/maps/bach-van-nhai`; `art-source/maps/thanh-truc-vien`; `art-source/maps/truc-anh-lam`; `art-source/maps/van-khe-thon`; `art-source/maps/xich-nham-coc`; `art-source/maps/approved-inputs` |
| 08 | `art-source/maps/van-khe-thon`; `art-source/maps/approved-inputs`; `art/maps/thanh-truc-vien` |

Dependency Map08 chính xác: Map01 draw.py/renderer.py; Map02 sword_rack.png và bow_rack.png; H01/P00 atlas.json, body-atlas.png và heads/h01-idle.png trong bundle nguồn approved. Không còn dependency NSO/panorama so sánh/fixture cũ để build Map08.

- [Forest Kit 01](forest-kit-01/):21 tile đất/cỏ/gỗ/trúc/đá, nguồn dùng chung giữ nguyên.
- [Forest Bridge & Stream Kit 01](forest-bridge-stream-01/README.md):21 module, bốn frame flow; placement riêng theo map.

## SHA-256 panorama chính thức

| Map | SHA-256 PNG |
| --- | --- |
| 01 | `2e27ae006c5dad3bfa8ab2791faba50bc7f3d141a5a0a3d79e00dbfaa30fd8bc` |
| 02 | `5f1be8eb06de38cdfdfb608acbdb395477dfdfb37cc65832514d30729a4c5b1d` |
| 03 | `eddd788fcf27eb8a696f5f62d512da815d1aaa70e6e18eacdae022079b862953` |
| 04 | `692e8770ddacddd43e5778c66222cc2aece97bb266f52aaead46b96ff70c75a0` |
| 05 | `eba3ae28c69d8e36e7994aba040c530b38c316b806bfd7e8eafa89373fb9909f` |
| 06 | `49d2a16652995bd2599b29d4763358448fd86ea69d032b001f7c0125ef92fe68` |
| 07 | `07089b1cea786c80dd353b38c96cd5f7307d3c490fe5138d8cf610d72ffa0eb3` |
| 08 | `713cc2286958d03c014c69ab18be9fbb33014df44908c978b5572e5e71fbfe3b` |

## Build, verify và regression

Lượt chốt Map08: **build + verify + regression của cả tám map PASS**. Kiểm checksum toàn bộ tám ledger, dependency/reference, alpha, seam, anchor/layer/surface/spawn, LFS fsck và git diff --check được báo cùng bàn giao. Static PASS không thay kiểm Unity/PvP.

Mỗi hàng dùng các lệnh từ ROOT (thay `<map-id>` bằng ID ở bảng trên):

```bash
python3 -B art-source/maps/<map-id>/build.py
python3 -B art-source/maps/<map-id>/build.py --verify
python3 -B art-source/maps/<map-id>/test_map.py
sha256sum -c art/maps/<map-id>/SHA256SUMS
```

Map08 builder khóa approval/checksum trước writer, so candidate toàn bộ PNG + pixel RGBA panorama. Bảy map trước dùng builder approved hiện hành, không đổi source hoặc artwork. Root README đổi chỉ kéo theo dòng hash tương ứng trong ledger các map.

## Artwork còn thiếu và phần chưa được duyệt runtime

- Map01: năm NPC Lâm Bá, Yên Thảo, Bách Luyện, Mộc An, Hạo Vũ mới là marker trong package, chưa gắn sprite NPC approved.
- Map02: Phong Du/Diệp Lam mới là marker. Bù Nhìn dùng artwork đã có; không đồng nghĩa training runtime đã hoàn thành.
- Map03–04: mob53/178 và131/134 có artwork review được tham chiếu; placement/level/AI/pool vẫn PROPOSAL, chưa acceptance runtime.
- Map05:14 slot Đoạt Mạch Tặc Lv13/NSO-reference222 **MISSING ART**.
- Map06:12 Đoạt Mạch Tặc Lv13 và15 Xích Nham Lực Sĩ Lv16/203 **MISSING ART**.
- Map07:4 Xích Nham Lực Sĩ Lv16/203,16 Cổ Ấn Đao Vệ Lv20/218 và Huyền Nham Cự Thú Lv20 **MISSING ART**. Rig141/204, scale/collider/telegraph Boss còn OPEN.
- Map08: không NPC/mob cần thêm. 1v1 theo giao kèo từ Vân Khê, court27u, spawn9u và surface/collision/route vẫn đề xuất. Không recovery SafeAnchor, hazard, one-way, overlap, khán đài hoặc cửa Map07.

Chưa import tám map vào Unity hoặc kiểm movement/camera/jump/collider/LoS/path thực. Chưa kiểm mob spawn/AI/leash, quest pickup/gate và World Boss authority/telegraph, networking hoặc PvP escrow/countdown/MatchId/result/disconnect/corner/balance. Q11 placement/interaction/gate chi tiết còn OPEN theo owner; không chốt bằng artwork.

Approved chỉ là môi trường và cấu kiện được chọn. Các artwork quái/NPC còn thiếu, gameplay proposal và runtime PENDING không được đổi thành hoàn thành. Không có Map09 trong scope này.


## Kết quả từng map trong lượt chốt

| Map | Build | Verify | Regression |
| --- | --- | --- | --- |
| 01 | PASS | PASS | 7 PASS |
| 02 | PASS | PASS | 13 PASS |
| 03 | PASS | PASS | 18 PASS |
| 04 | PASS | PASS | 27 PASS |
| 05 | PASS | PASS | 21 PASS |
| 06 | PASS | PASS | 20 PASS |
| 07 | PASS | PASS | 21 PASS |
| 08 | PASS | PASS | 21 PASS |
