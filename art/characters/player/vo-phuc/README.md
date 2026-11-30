# Võ Phục — bộ nhân vật chốt và mẫu căn ráp

**Revision9 của thân — 2026-11-12; đầu revision12 cập nhật2026-11-30.** Bộ dùng tiếp của Huyền Lộ:26 pose Võ Phục × H06/H01/H04, kiếm/cung và VFX NSO dùng tạm cho demo. Lượt review Unity phát hiện đầu Võ Phục giật ngang khi chạy: sửa correction X P02–P06 của ba đầu, biên độ toàn vòng còn≤2 px thay5–6 px; giữ Y/contact cổ và nguyên PNG thân/đầu/vũ khí. Atlas metadata, demo, comparison và catalog sân thử Unity dùng cùng correction. Đây là full-body set, chưa đổi contract Armor/Pants hoặc chứng minh phối Upper/Lower; feel ở màn hình thật vẫn cần review.

**Sửa Idle — 2026-11-11:** hạ đầu2 px ở P00/P01 đồng đều cả bốn bộ. Cùng đầu dùng cùng XY và chiều cao; thân/chân nguồn giữ nguyên. Đã kiểm không còn lỗ alpha kín giữa cằm/cổ áo, không chỉ đếm pixel chạm. P01 vẫn theo cổ+1Y.

## File dùng tiếp

| File | Nội dung |
| --- | --- |
| [body-atlas.png](body-atlas.png) | 1152×960,26 thân đầy đủ trong ô192×192, sáu cột |
| [front-atlas.png](front-atlas.png) | 1920×192, bốn ô tay trước đầu và sáu ô bàn tay trước vũ khí |
| [weapon-atlas.png](weapon-atlas.png) | 800×256,10 raster kiếm/cung NSO;244/267/268/269 đã nối khe tay, các raster khác giữ nguyên |
| [atlas.json](atlas.json) | Rect, root, vị trí đầu/cổ/tay/hông/đế theo pose, correction và provenance vũ khí |
| [Đầu hiện hành](../head-anchors.json) | Chín PNG H06/H01/H04 × Idle/Action/Hit, anchor revision12; dùng lại, không chép thêm atlas đầu |
| [Nguồn/script/số đo](source/README.md) | Master PNG gốc, hash, alignment, builder và regression |

## GIF và sheet demo

- **[Idle đứng yên riêng, lặp liên tục](demo/idle.gif)**: hai Idle v5, ba đầu H06/H01/H04; hàng trên kiếm, hàng dưới cung, bốn chu kỳ1,5 giây. Đầu và vũ khí hạ1 px theo cổ, chân cố định. [Idle cả bốn bộ](../comparison/four-outfits-idle.gif) dùng cùng chất pixel.
- [So chất pixel với NSO mức3](demo/pixel-quality.png): cùng native192×192, bảng xem phóng nearest4×, không là bản downsample1× rồi phóng3×.
- [Đứng → chạy → dừng](demo/idle-run-stop.gif): ba đầu, hai vũ khí, hai hướng; [chạy/nhảy/rơi/trúng đòn/chết](demo/movement.gif).
- [Kiếm cơ bản](demo/sword-basic.gif), [cung cơ bản](demo/bow-basic.gif): H01, Stand/Fly, bù nhìn cùng nền, VFX/tên/impact nguồn.
- [Sửa khe cầm kiếm/cung trước→sau](demo/weapon-repair.png): cùng XY và đầu, thêm vật liệu vào khe nguồn, bàn tay thật đè trước vũ khí; xem zoom10× bên phải. [Nguồn chỉnh và mask tay](../source/weapon-repairs/README.md).
- Trải từng frame GIF: [kiếm](demo/sword-frames.png), [cung](demo/bow-frames.png), đọc trái→phải rồi xuống hàng; giữ nguyên ảnh2×, ghi thời điểm và thời gian giữ frame. Frame lặp liền nhau trong GIF được gộp theo duration.
- Đủ26 pose: [H01](demo/full-26-poses.png), [H04](demo/h04-26-poses.png), [H06](demo/h06-26-poses.png); [bảng đánh dấu điểm native](demo/calibration.png).
- [placements.json](demo/placements.json), [motion.json](demo/motion.json) lưu các vị trí và sample thực của demo; không là timeline damage gameplay.
- So cổ/đầu trước→sau, đủ26 pose mỗi kiểu: [H01](demo/head-fit-h01.png), [H04](demo/head-fit-h04.png), [H06](demo/head-fit-h06.png). Vàng là cổ thân, cyan là neo đầu; mỗi ô ghi contact và số pixel thân lộ trong ROI cố định. [Kiếm](demo/weapon-grip-sword.png), [cung](demo/weapon-grip-bow.png): cũ / mới / đánh dấu tay–socket; [fit-review.json](demo/fit-review.json) giữ toàn bộ số đo.

## Feedback đã xử lý

| Feedback | Xử lý/kiểm hiện hành |
| --- | --- |
| Cắt mất tay/thịt ở mép ô | Crop theo biên hình +4 px, không theo lưới229. Khôi phục85 pixel core P27 và425 pixel P28 vượt lên ô trên; kiểm đủ core của26 hình |
| Mảnh cắt đè vẫn cụt tay, dải tóc xuyên tay | Cắt đủ ngón/cổ tay/cẳng tay P12/P19/P21/P28; không còn mẩu vạt áo/đai lạc vào mask. Atlas thân vẫn nguyên, tay trước nằm atlas riêng |
| Đầu chìm/hở cổ hoặc dùng cùng XY | Correction riêng26 pose × ba đầu; kiểm da mặt–thân và xem sheet phóng nearest. Dáng quay lưng/cúi không dùng cùng X với Idle |
| Chân đứng cao thấp hoặc trượt khi Idle | Hai đế được kiểm riêng ở Y164; P00/P01 v5 giữ nguyên vùng chân nguồn Y180–228; dùng cùng pha pixel khi thu nên chân không trượt. P15 chỉ hạ vùng giày/lower calf trái ảnh1 px và nối hàng đầu |
| Chạy khác NSO, tự chế động tác kiếm | Giữ P02→P03→P04→P05→P06, độ nhấc chân `[0,-1,0,-6,0]`, P07−6; giữ sample/VFX/đòn nguồn, không thêm lấy kiếm hoặc xoay raster |
| Lỗ cầm rộng, chuôi/thân cung rời tay | Nối vật liệu trong244/267/268/269, giữ toàn bộ pixel nguồn; đè pixel bàn tay thân bằng sáu mask riêng P14/P17/P18/P23/P26/P27. Không đổi XY/socket hoặc VFX |
| Cầm vào chuôi, cung lệch hoặc đeo cao | Đo socket cố định trong khoảng trong suốt chừa tay, bỏ correction244/267 cũ. Kiếm P14/P23 dịch(+3,−1); cung ready hạ3 px, drawn căn hai nắm tay, release P17/P26 dịch(+2,+1). Carry giữ socket cổ/lưng |
| Idle đầu/cung/kiếm giật | Thay cả hai Idle bằng v5, cổ native(97,98)→(97,99); đầu giữ nguyên hình và theo1 px Y. Carry kiếm/cung theo cùng socket cổ, bỏ offset NSO cũ làm kiếm giật3 px |
| Đầu và thân khác chất pixel | Chín đầu,26 thân Võ Phục và8 Idle dùng chung một palette≤256 màu, alpha0/255, viền trong1 px; cùng canvas/PPU, không scale lại đầu. Nguồn đầu revision9 được giữ riêng để không lượng tử lặp khi build |
| Chạy lắc đầu quá mạnh | Revision9 giảm biên độ X cả vòng P02–P06 xuống≤2 px cho ba đầu; Y giữ nguyên biên độ≤2 px. Đo lại contact/khe cổ, không dùng smoothing riêng layer đầu hoặc sửa pixel thân |
| GIF đầu nhấp nháy màu | Một palette chung cho từng GIF, no dithering; pixel đầu tương ứng giữa hai Idle được kiểm RGB giống nhau sau dịch1 px |
| Dọn bản cũ | Xóa v1, brief vũ khí cũ, master thân cũ và preview tạm; gộp nguồn/script/số đo vào `source/`, nguồn đầu tại `art/characters/head-references/`. Giữ nguyên `nso/character` và các master NSO |

Bốn master hiện hành trong `selected/outfits/` đã thay đúng hai Idle bằng v5. Các24 pose còn lại giữ nguyên từng pixel từ bộ người dùng chọn; Võ Phục đã ráp đủ26 pose. [Hắc Giáp](../hac-giap/README.md), [Xích Diệm](../xich-diem/README.md), [Kim Long](../kim-long/README.md) cũng đã ráp đủ26 pose, đo riêng theo cùng công thức và dùng chung weapon atlas này. Tám PNG giao gốc outfit/Idle giữ nguyên để truy nguồn; gói20 vũ khí mới bị loại đã dọn; hai Idle cũ không còn trong master/atlas đang dùng. Bản này dùng vũ khí NSO theo lựa chọn của người dùng.

## Công thức ráp

Native **192×192**, root **(96,164)**, PPU96; mức3 không nhân tọa độ thêm3. Một scale cho cả outfit, không scale từng pose theo bbox. Võ Phục dùng114/229≈0,4978; pose P02–P29 giữ pha toàn sheet, P00/P01 v5 dùng chung pha cục bộ229→114 và cùng translation(40,55). Palette chung đầu/thân/Idle≤256 màu, alpha0/255, không dithering, viền tối trong1 px. Preview phóng nearest; atlas giữ native.

`alignment.json` phân biệt tọa độ nguồn và native:

- `cell` là ô danh nghĩa; `neck/hip/hands/front_polygons/neck_cut` tương đối ô, có thể âm khi tay vượt ô. `source_rect/source_core_bounds` tuyệt đối trong master nguồn.
- Căn X theo hông; căn Y theo đế và `root_offset_y`. P02–P29 tính điểm native từ vị trí **toàn sheet** × scale rồi mới round. Hai Idle v5 tính local chung `native=(40,55)+round(sourceLocal×114/229)`, không lấy lệch nửa pha của cột thứ hai trong master. Hai chân luôn cùng gốc, không tự center/scale từng frame.
- `headXY = nativeNeck + headFit[headId] − headAnchor`. Head anchors nằm ở file đầu hiện hành; correction được lưu riêng từng kiểu/pose, không scale/biến dạng đầu. PNG đầu được export lại màu/viền từ native revision9, alpha/kích thước/neo giữ nguyên.
- P00/P01 dùng cùng biểu cảm Idle; cổ nguồn(114,87)→(114,88), native(97,98)→(97,99). Nhịp review nguồn P00×5 rồi P01×10 tại sample100 ms. Không nén cơ học thêm lên artwork v5.
- Carry cung: `bowXY = nativeNeck + (−52,−42)`. Kiếm Idle: `swordXY = nativeNeck + (−40,+3)`; P02–P06 giữ source XY, không cộng nhấc hông hai lần; các pose còn lại giữ correction Y hông. Không theo hair bbox hoặc raw offset thế giới của thân NSO cũ.
- Action giữ canvas/góc/socket nguồn;244/267/268/269 dùng PNG nối khe tay trong `source/weapon-repairs/`; `hands a/b` theo semantics nguồn, không theo trái/phải ảnh. P15/P16/P24/P25 dùng tay trước `a` cho đường chém. Socket cố định trong PNG:244(38,10),267(60,70),268(60,72),269(34,79); điểm kéo dây268(5,71). Cung268 cân bằng hai nắm tay bằng phép dịch, sai số mỗi chiều≤3 px trong vùng bàn tay ở sample cơ bản; các socket còn lại trùng điểm tay. Chẩn đoán dùng socket gốc cố định, không trừ correction khỏi socket để tự triệt sai số.

Thứ tự lớp: **carry → body → head → front → action weapon → bàn tay trước vũ khí đã sửa → VFX/tên/impact**. Chỉ dùng `weapon_hand_front_rect` khi vũ khí có `hand_front_after_weapon=true`; không đè lên VFX kiếm245/246. Bốn PNG244/267/268/269 hiện liền vật liệu, socket là điểm đo tay và không còn yêu cầu alpha0. Bốn ô front đầu giữ nguyên vị trí; sáu ô tay vũ khí nối tiếp trong cùng atlas. P19/P28 cho cẳng tay giơ cao trước mặt; P12/P21 cho bàn tay/cẳng tay trước tóc. Các pose khác `front_rect=null`. Mirror toàn composition đúng một lần, gồm cả socket/weapon/VFX, không mirror chữ hoặc root physics. Bốn raster lộn P08–P11 NSO gộp thân cam không thuộc bộ26 pose này.

## Làm bộ tiếp theo theo mẫu này

1. Giữ PNG gốc và provenance trong `art/characters/player/<set>/source/`; đối chiếu26 pose và tỷ lệ Võ Phục, không dùng lại các sheet cũ đã xóa. Chọn **một scale chung** dựa thân đứng Võ Phục v5 cao khoảng70 px native, kiểm chiều cao ráp tổng với cùng kiểu đầu.
2. Đo đầy đủ biên từng hình trước khi crop, kể cả tay/vạt vượt ô. Đánh dấu cổ, hông, hai tay, đế từng chân; ghi rõ tọa độ nguồn/native. Có ảnh nguồn mới thì đo lại, không copy nguyên XY của bộ này.
3. Căn P00/P01 trước: so vùng cổ/vai thực, thân nào nhún/ngiêng thì đầu và carry đi cùng mức đó. Giữ đế Y164. Xuất Idle riêng để soi lâu trước khi chạy cả bộ.
4. Căn chuỗi chạy liên tục, rồi nhảy/rơi/hit/death, đứng đánh và đánh trên không. Giữ độ nhấc chân/phases nguồn; không kéo mọi pose về cùng chiều cao. Kiểm cổ và X/Y cho từng H06/H01/H04.
5. Cắt riêng phần chi cần trước đầu, giữ cả đường viền/ngón tay và chỉ lấy phần tay cần thiết. Ráp body→head→front ở zoom4×; không khoét body hoặc đưa nguyên áo đè lên đầu.
6. Đặt carry trên thân mới, rồi đo grip/string/nock cho action. Nếu dùng lại raster NSO, căn XY; khe tay quá rộng thì sửa PNG và đè phần bàn tay thật sau vũ khí theo revision6, không ép artwork sai góc bằng xoay/méo. Kiểm switch carry↔action và hồi Idle cùng chuỗi nguồn.
7. Chạy regression + sheet/GIF; kiểm palette chung để đầu không đổi màu giữa frame. Xuất bộ được chọn vào `art/characters/player/<set>/`, giữ nguồn/script trong `source/` cạnh output; cập nhật guide/provenance rồi dọn thử trùng. Import Unity chỉ một PNG mỗi output, giữ `.meta`/GUID khi đổi bản đã nhập.

Đợt rà bốn bộ ngày2026-11-11 bổ sung phép đo khe kín cằm/cổ cho đủ312 tổ hợp; sửa XY riêng ở15 tổ hợp Võ Phục, giữ nguyên pixel đầu/thân/giày. Nhịp chạy80 ms/pose theo mặc định source NSO; Idle và combat giữ nhịp review riêng. [Folder so sánh chung](../comparison/README.md) tập hợp sheet và GIF cùng clock.

## Dựng và phạm vi kiểm

```sh
python -B art/characters/player/source/build.py
python -B art/characters/player/source/build_armors.py
python -B -m unittest discover -s art/characters/player/source/tests -v
python tools/check_doc_links.py
```

Python3.14.8/Pillow12.3.0; đợt rà bốn bộ dựng trên nền429578d. Bộ regression chung kiểm312 tổ hợp đầu, đủ pixel nguồn/chi trước, từng đế, palette/alpha, atlas ráp lại trùng pixel, weapon atlas khớp nguồn chỉnh, pixel gốc không bị sửa, sample nguồn, khoảng tay/string, Idle/carry liên tục và màu GIF. Builder đọc lại tổng duration GIF. Chỉ PNG/metadata/demo local; chưa import hoặc kiểm camera/feel/physics trong Unity. Pha Fly cao36 px và đường nhảy/chết là fixture theo source, không là simulation game.

Rà soát đầu revision5, nối khe vũ khí revision6 ngày2026-11-10 theo feedback: đo lại đủ78 tổ hợp, đổi69 vị trí;64 tổ hợp lộ thêm thân/cổ trong cùng ROI. Chạy đưa đầu về trước1–2 px; P16/P19/P20/P25/P28/P29 nâng2–3 px, giữ contact da–thân≥4 pixel và hàng tiếp xúc rộng≥2 pixel. Các thế ít cổ dự trữ giữ mức dịch nhỏ hoặc vị trí cũ sau so sánh; không nâng đồng loạt để tạo khoảng hở. Sheet trước/sau và số đo bên dưới ghi cả những thế giữ nguyên.15 regression fitting đạt; nguồn giao gốc vẫn kiểm hash nguyên byte khi build; references NSO không thay đổi.

Nguồn/quyền: [source.md của bộ](../source/source.md), [đầu](../source.md), [NSO borrowed-demo](../../../../art-source/references/nso/SOURCE.md). Quyền phát hành asset mượn chưa được xác minh.
