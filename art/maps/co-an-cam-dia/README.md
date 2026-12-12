# Map07 — Cổ Ấn Cấm Địa

`co-an-cam-dia-approved-v1` · **APPROVED_ARTWORK** · Family **Ancient**.
Người dùng duyệt **Final Polish03 hiện hành**; không dùng Final Terrain Correction
bị loại. Panorama **18144×4032 px**, PPU96, H01/P00 native.

[Toàn cảnh chính thức](review/panorama.png) · [Nguồn và cleanup](../../../art-source/maps/co-an-cam-dia/source.md).

## Phạm vi phê duyệt

Chỉ duyệt artwork môi trường: thân đá Final Polish03, kiến trúc Refined, cột/vòm,
Cấm Điện và hậu điện, ba lớp background, tường nối, dầm đổ, landmark khắc chìm,
chi tiết Mạch Ấn và cảnh vật. 55 module và 112 placement giữ nguyên; không polish.
Panorama, mọi module đang dùng, layout và scene giữ nguyên byte sau cleanup.

`approval.json` sở hữu trạng thái và khóa phiên bản hiện hành. `scene.json` cùng
`layout.json` được giữ nguyên byte nên còn nhãn version/status lịch sử; các nhãn
đó không thay thế approval. Prefix `rf_` / `p03_` là ID ổn định của module chính thức,
không biểu thị package cũ. Không còn package hoặc recipe dựng các phiên bản cũ.

## Gameplay vẫn là proposal

Sáu khu: tiền môn, ngoại vi, cánh tả, trung sảnh, cánh hữu, cấm điện. Giữ tuyến thấp,
hai vòng overlap và đường quay về, surface/collision/route proposal, SafeAnchor
576,2520, dải an toàn đầu vào 8u và cửa SpecialGate về Xích Nham Cốc.

Giữ 8 nhóm HT1–HT8, **20 slot thường** (4 Xích Nham Lực Sĩ Lv16 +16 Đao Vệ Lv20)
và **một Huyền Nham Cự Thú Lv20** đề xuất. Boss là World Boss chung; sân phẳng
x13968–18144/y2520. Normal spawn và patrol không lấn sân Boss/vùng15u TEST.
Không arena instance, gate Lv20 riêng, NPC hoặc ba placement Q11 sau Huyền Môn.
Q11Completed mở map; Q12 yêu cầu Lv20 + Q11Completed. Các quyết định Q11 còn OPEN.

Hai overlap OV_A/OV_B có thân nền kín, hai mặt đứng độc lập cùng X, H01 vẽ trước
thân đất ở tầng dưới; không hang/khoảng trắng/platform nổi. Visual không tự tạo
collider. Upper one-sided edge/allows-upward/no-dropthrough vẫn chỉ là proposal.

**MISSING ART:** Xích Nham Lực Sĩ reference203, Đao Vệ reference218 và Boss
reference141/204. Overview/gameplay/QA dùng marker; panorama sạch không debug.
Không dùng sprite NSO hoặc tự thêm mob. Artwork mob/Boss, rig/scale/collider/
telegraph Boss vẫn OPEN/PENDING; chưa chốt dữ liệu production.

APPROVED_ARTWORK không nghiệm thu gameplay. Chưa import Unity hoặc kiểm movement,
Jump/Fall, camera, LoS, AI, combat, World Boss, respawn, quest và contention runtime.

## Package và dependency

- `sprites/`: 55 PNG module chính thức, alpha nhị phân, cụm3px native.
- `review/`: 32 PNG: panorama, terrain-only, overview, 9 gameplay native, 9 closeup,
  overlap H01 trên/dưới, 3 bảng module, sân Boss/H01 và 6 QA seam/anchor/layer/
  surface-route-collision/spawn/Boss. Không còn ảnh so sánh hoặc fixture cũ.
- `layout.json`, `scene.json`: dữ liệu gốc giữ nguyên byte; geometry/gameplay proposal.
- `manifest.json`, `approval.json`, `SHA256SUMS`: dependency, output và approval locks.

Source chính thức ở `art-source/maps/co-an-cam-dia/`: builder, renderer,
`draw_modules.py` đã hợp nhất, regression và provenance. Dựng từ hình học/module PNG,
không lấy panorama hay ảnh review làm nguồn. NSO chỉ nghiên cứu hình khối, không là
bitmap input hay dependency build; không sao chép/recolor sprite NSO.

Dùng read-only `Pixel` Map01 (`draw.py`), chuỗi helper renderer Map01/02/04/05/06
và ba input H01/P00: head H01, atlas.json/body-atlas.png Võ Phục. Manifest ghi path
và hash chính xác. Không sửa package đã duyệt hoặc tài nguyên dùng chung.
Môi trường kiểm: Python3.12.3, Pillow10.2.0, DejaVuSans hệ thống cho nhãn QA.

## Build và verify

```bash
python3 -B art-source/maps/co-an-cam-dia/build.py
python3 -B art-source/maps/co-an-cam-dia/build.py --verify
python3 -B art-source/maps/co-an-cam-dia/test_map.py
sha256sum -c art/maps/co-an-cam-dia/SHA256SUMS
```

Builder kiểm checksum/approval/dependency trước mọi thao tác ghi, dựng toàn bộ
output vào bộ nhớ, đối chiếu hash PNG và pixel panorama với approval rồi mới cho
phép ghi. File nguồn/asset bị thay đổi hoặc output không khớp sẽ làm build dừng;
không tự cập nhật approval hoặc sửa checksum để hợp thức hóa thay đổi.

Chưa Unity/runtime. Không commit/push, không bắt đầu Map08.
