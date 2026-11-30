# Map06 — Xích Nham Cốc

`xich-nham-coc-approved-v1` · **APPROVED_ARTWORK**.
Người dùng duyệt Final Polish03, giữ nguyên mọi pixel và byte PNG đang dùng.
Giữ chất đá refined; giảm lặp có chọn lọc và hoàn thiện cảnh quan, trụ ấn, Huyền Môn.
Artwork và layout review; chưa import hoặc kiểm runtime Unity.

## Nội dung chính thức và đề xuất

Owner: `docs/01-design/world-and-content.md` (World, Xích Nham Cốc, bãi farm),
`docs/01-design/quests-and-narrative.md` (Q10, Q11 restoration),
`docs/03-art/art-and-visual-production.md` (Mountain, Xích Nham Cốc),
`docs/02-technical/gameplay-runtime.md` (terrain, AI, SafeAnchor).

- World: Bạch Vân Nhai ↔ Xích Nham Cốc ↔ Cổ Ấn Cấm Địa. Tây là EdgeExit;
  Huyền Môn là SpecialGate, access Q11Completed. Vào Xích Nham cần Q8Completed + Lv12.
- Q10: Lv15/Q8, vật chứng RNG từ Đoạt Mạch Tặc đúng identity tại BV/XN; nhặt và
  báo Lâm Bá. Không thêm kill quota hoặc đồ nhiệm vụ đặt trên nền.
- Ba trụ `XN4_SealA`, `XN5_SealB`, `XN6_SealC` là scenery cũ. **Không** biến thành
  ba điểm đặt mảnh Q11. Ba placement phải trên nhiều map; vị trí, level gate,
  endpoint và interaction cuối còn OPEN. Không thêm gate Lv17 hoặc boss/NPC/quest.
- Family **Mountain**: sa thạch đỏ khô, mạch sâu và phong ấn. Không dung nham,
  lửa, hazard, sát thương nhiệt, hồ nước hoặc cơ chế leo mới.

Kích thước **18432×3744 px**, 256×52 ô72, PPU96 → 192×39u là **PROPOSAL**.
Sáu khu: cửa đèo chuyển xám–đỏ; ngoại vi đào trộm; ngã khe; mạch sâu/trấn ấn;
hẻm hội tụ; hành lang Huyền Môn. Tuyến thấp có các bãi rộng và cao độ khác nhau;
nhánh trên tách/nhập lại bằng Jump/Fall, không slope/ladder. Ba vùng overlap
giữ thân đá kín, hai mặt đứng riêng, H01 hiển thị sau terrain. Upper one-sided
edges là collision **proposal**, kế thừa visual đã duyệt, chưa đổi production.

## Quái và phần artwork thiếu

Đề xuất **9 cụm × 3 = 27 slot**, nằm trong mốc World 9–11 cụm, 24–32 quái.
`XN1–XN3`, `XN7`: **12 Đoạt Mạch Tặc Lv13 / NSO reference222**.
`XN4–XN6`, `XN8–XN9`: **15 Xích Nham Lực Sĩ Lv16 / NSO reference203**.
Cả hai chưa có artwork Huyền Lộ trong `art/mods/` khi khảo sát 2026-11-29.
Overview/QA/gameplay review dùng marker **MISSING ART**; panorama sạch không có
marker và không dùng sprite NSO. Không tạo mob mới. Group/home/walk/leash riêng;
spawn/AI, Kiếm/Cung, LoS, Return, jump và camera đều cần kiểm Unity.

SafeAnchor cố định ở cửa Tây, dải vào an toàn8u; hành lang Huyền Môn có **8,25u
đi bộ liên tục trước cả điểm tiếp cận lẫn trigger cổng**, không spawn/patrol.
XN6 nằm trước hành lang này. Các thông số authoring không trở thành population production đã khóa.
Motor probe hiện có default4.5u/s, launch10, gravity24 chỉ để tham chiếu;
192u/4.5≈42.7s không dừng, không phải thời gian traversal đã đo.

## Artwork, source và dựng lại

Module mới vẽ bằng Python3.12/Pillow10.2, logical pixel ×3 nearest-neighbor,
binary alpha. Khối sa thạch, khe chéo/dọc, ổ phong hóa và background hẻm riêng;
không recolor Map05 hoặc dùng ảnh NSO làm terrain. Hướng sáng trên-trái, bóng
nâu tím/lam bụi, mặt thềm ochre, thực vật xanh xám tiết chế. Mạch ấn đồng rỉ mờ;
không animation môi trường vì không có nước hoặc nguồn chuyển động bắt buộc.

Tái sử dụng read-only: Pixel và H01/P00 từ Map01, các helper decode/compositing
Map01/02/04/05, module `mountain_scree` Map05 tại cửa vào. Không copy
module chung và không thay byte năm map đã duyệt. Dependency path/hash ở manifest.
Source master ở `art-source/maps/xich-nham-coc/`: builder/recipe, renderer,
draw_modules, regression và source.md. Không dùng panorama làm nguồn thay tile.

```bash
python3 -B art-source/maps/xich-nham-coc/build.py
python3 -B art-source/maps/xich-nham-coc/build.py --verify
python3 -B art-source/maps/xich-nham-coc/test_map.py
sha256sum -c art/maps/xich-nham-coc/SHA256SUMS
```

Panorama: `review/panorama.png`. Có terrain-only, overview, native1920×1080
Tây/Giữa/Đông và sáu khu, closeups, overlap H01 trên/dưới, module boards và QA.
Artwork đã duyệt; gameplay/quest/population vẫn PROPOSAL. Chưa import hoặc kiểm runtime Unity.

## Khóa phiên bản và nguồn chính thức

`approval.json` sở hữu catalog 35 module: 6 field terrain, 12 background,
3 cây khô, 3 trụ ấn cảnh quan, 3 cỏ, 3 bụi thưa, Huyền Môn, vách bao và
3 đá tiền cảnh refined. `mountain_scree` dùng chung Map05, không sao chép.
`manifest.json` ghi catalog hiệu lực, dependency path/hash và output; `SHA256SUMS`
khóa package, source và input. Builder kiểm checksum trước generation và kiểm
mọi PNG/byte/pixel approval trước bất kỳ write nào; không có chế độ bỏ khóa.

`layout.json` và `scene.json` được giữ nguyên byte để bảo toàn proposal đã review.
Catalog/tên module lịch sử nằm trong JSON đóng băng không còn là đường nạp art:
catalog hiệu lực, field/prop/background override và 6 decor thuộc `approval.json`.
Các ô72 vẫn định nghĩa coverage opaque; renderer tạo mask từ chính từng ô,
đối chiếu alpha/origin đã khóa. Không cần giữ tile Review01 đã bị phủ hoàn toàn.
Không sinh collision từ mask hoặc PNG. Các contour mask đá tiền cảnh/vách bao
được giữ bằng recipe, không lấy panorama hoặc fixture cũ làm nguồn.

31 ảnh review chính thức: panorama, terrain-only, overview, 3 gameplay và 6 khu,
10 closeup, overlap H01, QA surface/route/spawn, three-seals, modules,
modules-scenery, QA safe gate, QA seam và anchor. Các nhãn Final Polish03 hoặc
REVIEW_PENDING trên ảnh review được giữ nguyên byte từ lượt duyệt; trạng thái
chính thức được sở hữu bởi approval/manifest này, không suy từ chữ trên ảnh.
Không còn comparison, mẫu thử hoặc archive. Các nhánh runtime đều PENDING.
