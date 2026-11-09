# Trang phục đã chốt + H01/H04/H05 — preview animation

Người dùng chốt [sheet 26 thân](../references/approved-outfit-26-poses.png) ngày 2026-11-09. Revision 5 dời kiếm vào khoảng chừa tay, bỏ chuyển động phản ứng tự thêm, giữ độ nhấc chân nguồn và thêm đối chiếu NSO cho chạy/nhảy/rơi/trúng đòn/chết. Pixel đầu/thân giữ nguyên; một số offset toàn thân thay đổi. Thiết kế nguồn đã duyệt; bản ghép revision5 được người dùng chốt ngày2026-11-09, dùng tạm vũ khí NSO; chưa nghiệm thu Unity. Không khôi phục các thư mục thử người dùng đã xóa.

## Xem ngay

- [26 thân đã căn chỉnh, không đầu/vũ khí](preview/body-26-aligned.png): dùng làm mẫu authoring trang phục kế tiếp; zoom2× nearest, giữ offset từng pose.
- [Bảng đo và đường nền chung](preview/calibration.png): đầu trang là ba kiểu đầu đứng cùng bù nhìn; dưới là 26 pose có điểm ráp.
- [Kiếm cơ bản — ba đầu, Stand/Fly](preview/sword-basic-three-heads.gif) · [Cung cơ bản — ba đầu, Stand/Fly](preview/bow-basic-three-heads.gif).
- Bản gọn H01: [Kiếm](preview/h01-sword-basic.gif) · [Cung](preview/h01-bow-basic.gif).
- [NSO cạnh H01 — chạy/nhảy/rơi/trúng đòn/chết](preview/movement-source-comparison.gif), cùng đầu vào và số tick. [Bảng chạy P02–P06](preview/run-source-comparison.png).
- [Đủ ba đầu — chuyển động và chết](preview/movement-three-heads.gif): ba hàng H01/H04/H05; trái Kiếm, phải Cung.
- [Cận tay trong khoảng kiếm](preview/sword-grip-review.png): Stand và Fly.
- [Ba kiểu đầu](preview/selected-heads.png) · [Cận cảnh cổ/tay](preview/head-fit-closeup.png) · [Keyframes combat](preview/combat-keyframes.png).
- Đủ 26 pose từng đầu: [H01](preview/h01-poses.png), [H04](preview/h04-poses.png), [H05](preview/h05-poses.png).

## Mốc đo và cách ráp

[alignment.json](alignment.json) là master: tọa độ cell nguồn 300×300, cổ, pelvis, hai bàn tay và correction riêng từng pose. Thứ tự P00–P07/P12–P29, bỏ P08–P11. Các điểm giải phẫu được đánh dấu thủ công trên hình; vùng bị tay/tóc che ghi `neck_visibility=estimated-occluded`. Đó là ước lượng authoring, không số đo rig gốc.

Thân thu đồng loạt **60%** bằng LANCZOS → palette chung 255 màu không dithering → alpha 0/255 → viền ngoài tối 1 px che fringe. Sau đó cắt sát alpha và bù tọa độ. Mọi pose giữ canvas ráp **192×192**, root **(96,164)**; không co riêng từng pose. Atlas lưu vùng cắt kèm offset, không thay cell/pivot dùng khi ráp.

Lỗi lượt trước: root Y=164 nhưng mép dưới giày dao động Y=163–191; riêng P00 là179, khiến đứng thấp hơn nền bù nhìn. Revision 3 lấy **mép dưới độc quyền của hàng pixel giày cuối =164** cho cả 26 thân. Revision 5 bỏ ép đế theo từng frame chạy: đo chênh lệch alpha Lower nguồn so với P00, lưu `root_offset_y` cho P02–P07 lần lượt **0, −1, 0, −6, 0, −6 px**. Dịch cả thân, đầu, tay và neo cùng nhau; không vẽ lại hoặc co riêng hình. Đế ở `164 + root_offset_y`; X pelvis giữ guide từng pose. Độ nâng quỹ đạo áp sau offset pose.

Đầu dùng **H01/H04/H05 × Idle/Action/Hit =9 PNG**. Revision 9 của [metadata đầu](../../../../art/characters/player/head-anchors.json) chỉ bỏ padding trong suốt 1–2 px và bù neo cổ; kiểm đối chiếu bản trước cắt cho hình ghép RGBA giống hệt, giữ màu tóc/mặt. Không đổi mã H04/H05. H02 tạm ngừng, H03/H06 bỏ; chỉ còn [ảnh tham chiếu chung](../references/inactive-h02-h03-h06-reference.png).

Công thức: `headXY = socket của pose − neck_top_left_px của đầu`. Socket là cổ thân cộng correction riêng cho dáng cúi, nghiêng, xoay hoặc tay cao; không áp offset NSO lịch sử. Thứ tự lớp: thân → đầu → tay trước đầu (P12/P19/P21/P28) → vũ khí action → VFX. Tay của thân hiện qua khoảng trong suốt được vẽ sẵn trong vũ khí NSO; không tô tay đè lại lên kiếm/cung. Các mask grip cũ còn trong atlas để tham chiếu, không nằm trong thứ tự ráp mặc định hoặc preview hiện hành.

[Bảng đo](preview/calibration.png) dùng N xanh lơ = cổ thân, S hồng = socket đầu, H cam = tay, P xanh lá = pelvis, R trắng = root/mép đế giày. Số sau mã pose là socket S. [placements.json](preview/placements.json) lưu đủ 78 cách đặt đầu và các điểm thân.

## Bộ mảnh đã cắt

Chỉ có **hai PNG + một JSON** tại [slices](slices/atlas.json):

- [body-atlas.png](slices/body-atlas.png): 1152×2496, 78 cell 192×192, 6 cột. 26 thân, 26 lớp tay trước đầu, 26 lớp grip; lớp rỗng có record `null`.
- [head-atlas.png](slices/head-atlas.png): 384×384, chín đầu ở cell 128×128, thứ tự H01/H04/H05 × Idle/Action/Hit.
- [atlas.json](slices/atlas.json): rect `[x,y,width,height]`, offset trên canvas ráp, crop nguồn, neo cổ/socket/pelvis/tay/đế, variant và SHA. Tọa độ tính pixel native từ góc trên trái, Y đi xuống; rect dùng mép phải/dưới độc quyền.

Cắt PNG theo rect; đặt thân/tay theo offset; đặt đầu theo công thức trên. Test tái ráp từ chính hai atlas đối chiếu **78/78 hình RGBA trùng từng pixel** với builder, kể cả lớp tay trước đầu. Đây là bộ full-outfit fixture, chưa tách Upper/Lower phối đồ production hoặc quyết định số renderer/equipment slots.

## Nền, vũ khí và animation

Combat đứng chung nền **Y=260**; GIF action dùng 140 ms/sample để soi. Idle theo nhánh source: P01 sáu tick rồi P00 năm tick. Study Stand/Fly giữ nguyên chuỗi action; Fly giữ cao độ36 px, không còn chèn đường nhảy/rơi thủ công vào trước/sau action. Chuyển từ Idle sang Fly ở đây là ranh giới study, không phải animation cất cánh.

Study chuyển động có nền **Y=360**, thêm khoảng trống trên đầu để chứa quỹ đạo nhảy. Hai cột NSO/H01 dùng cùng sample và đầu vào. Tốc độ100 ms/sample là tốc độ GIF để review, chưa đo cadence client. Carry/đầu/thân dùng nguyên PNG, chỉ đổi vị trí. NSO được dịch nền−3 px cố định để mép giày P00 trùng nền H01; không ép riêng từng frame NSO.

- **Chạy:** P02→P03→P04→P05→P06, lặp bốn vòng; `nameBK.e()` có `S = nameCX.e % 5 + 2` và nhánh f10 cũng dùng counter0..4 +2. P05 có nhịp nhấc chân6 px; không kéo chân xuống đất. Dáng chân/tay trên sheet AI vẫn khác raster NSO; dịch XY không đổi được góc khớp hay độ dài bước.
- **Nhảy/rơi:** nhánh không lộn, không đánh; đầu vào vận tốc−10 từ nhánh source, `Y += d; d++` khi lên. Khi d đạt0 chuyển f4, d=1; `u()` dùng pose12, `Y += d`, tăng d tối đa20, về pose0 ở nền phẳng. Đỉnh fixture165 px. Không dựng collision/tilemap, tường/trần, nhảy đôi hoặc input game; tọa độ nền là fixture. Bốn raster lộn P08–P11 chưa có trong thân đã chốt, không giả xoay thân thay thế.
- **Trúng đòn:** `a(int,int,boolean,int)` khi damage>0 đặt byte `e=4`; `e()` giữ S21 và giảm timer, không thêm dịch chuyển. Bỏ nhịp bật30/15 px do preview cũ tự thêm.
- **Chết:** `nameBE` dispatch−11/0 nhận tọa độ server và gọi `nameBK.a(short,short)`; cuối update chuyển qua `b(short,short)`, f5. Mỗi tick `X += (aw−X)/4` (chia số nguyên Java); bảy tick đầu `Y += counter−10`, sau đó `Y += (ax−Y)/4`. Khi |ΔX|<4 và |ΔY|<10, snap đích, f14; cả quá trình giữ S21. Fixture chọn đích lệch trái12 px native, cùng nền, không phải knockback cố định trong game. Đỉnh126 px ở mật độ3; giữ chết12 sample. GIF quay lại đầu là ranh giới xem lặp, không phải animation hồi sinh. VFX gọi qua `c(60)` chưa dựng trong study này.

[Danh sách sample và nguồn nhánh](preview/motion-reference.json). Study này đối chiếu các nhánh trên, không phải port đầy đủ state machine NSO.

Kiếm/cung carry part12/14; basic paint **0/16**, effect kiếm **16**, cung **10**, projectile và impact **50**, đọc từ [NSO builder](../../../references/nso/tools/build.py). Giữ đúng chuỗi action, effect, projectile, impact và thứ tự channel nguồn. Tên xuất phát từ tay/cung mới, làm tròn grid3 px và tính lại đường tới bù nhìn; chỉ là bố trí preview.

Đã đọc lại bytecode JAR local có hash khớp [manifest NSO](../../../references/nso/manifest.json): `nameBK.a(nameGE)` lấy status vào S, gọi painter thân rồi vẽ các channel effect; private `nameBK.a():nameES[]` chọn Stand/Fly theo aU; `nameBK.r()` xử lý kết thúc action. Kiếm basic Stand là **P13 → P14 → P15 → P16 → P16 → P13**, ảnh action lần lượt **trống → 244 → 252 → 245 → 246 → 301**. Source không có đoạn tự đưa tay lên lưng; P14/244 chính là nhịp lộ kiếm trước vung. Fly dùng các status22–25 tương ứng từ bảng nguồn, không chèn P19 hay quay cây kiếm carry thành động tác mới.

### Khoảng chừa tay trong hình vũ khí

Không căn bàn tay vào mẩu chuôi: native sprite có phần trong suốt để tay của thân lộ ra. Các điểm đã soi trên pixel nguồn, đơn vị native mức3, góc trên trái:

| Image | Mốc khoảng chừa tay | Áp dụng |
| --- | --- | --- |
|244|37,14|P14/P23; đặt theo tay b. So với revision4, kiếm Stand sang phải6 px và lên3 px; P23 sửa điểm tay b từ212,178 sang220,178 trên cell nguồn (cũ nằm sát mép nắm tay), nên Fly dịch phải thêm5 px. Lưỡi sát mép trái nắm tay, mẩu chuôi ở bên kia khoảng trống.|
|267|58,76|Chuẩn bị cung; tay b lấp khoảng giữa hai phần cung.|
|268|57,76|Kéo cung; cân bằng dịch X/Y giữa tay b và mốc tay a tương đối −4,71.|
|269|34,79|Nhả cung; giữ theo tay b, không kéo theo tay a đã thả.|

Cận cảnh Stand/Fly đã xuất riêng để duyệt toàn nắm tay. Cả bốn mốc đều có alpha0 trong PNG nguồn; test kiểm chúng rơi vào pixel có hình của bàn tay/thân mới cho Stand/Fly. Đây là kiểm tiếp xúc, không chứng minh mọi ngón ôm kín. Cung Stand nâng thêm3 px, tên/VFX dịch tương ứng. Carry bù Y theo pelvis. Các hình trail còn lại giữ correction từ tay NSO sang tay mới.

**Vũ khí và VFX giữ nguyên kích thước/RGBA nguồn**, không giãn cung, không thu flash, không xoay/vẽ lại kiếm. Flash giữ offset nguồn theo tay; vì vậy có lúc vẫn che mặt như mẫu NSO. Độ mở hai tay của bộ thân mới khác mẫu: translation cân bằng được chỗ tiếp xúc nhưng chưa chứng minh mọi frame dây/nock kín tuyệt đối. Không sửa các nét này bằng biến dạng vũ khí.

Pose quay lưng vẫn dùng đầu hướng phải đã duyệt; tóc sau vai chưa tách riêng. Các giới hạn này không được gọi là đã khớp production.

## Dựng lại và kiểm

```sh
python art-source/characters/player/outfit-v1/build.py
python -m unittest discover -s art-source/characters/player/outfit-v1/tests -v
python -m unittest discover -s art-source/references/nso/tools -p test_build.py -v
python tools/check_doc_links.py
```

Python 3.14.8/Pillow 12.3.0/DejaVu Sans. Chín test kiểm roster, crop/neo đầu, 78 hình ráp, mép giày chung, tái ráp atlas, source hash, kiếm/cung Stand/Fly, nền bù nhìn, projectile/impact và canvas; đối chiếu chuỗi kiếm nguồn, PNG vũ khí native và khoảng chừa tay. Builder kiểm PNG đọc được và tổng duration GIF. Kiểm tiếp xúc alpha ở cổ chỉ là smoke check, không chứng minh anatomy/mọi seam. [Timing và bố trí preview](preview/timing-reference.json).

Revision5 trên nền Git `f519a6e`: builder dựng được 78 hình ráp, chín test bộ ráp và22 test painter NSO đạt; 667 link nội bộ không thiếu file/anchor. Head atlas giữ nguyên byte; 255 asset NSO khớp hash manifest. Quỹ đạo so sánh có113 sample/11.3 giây. Không suy đúng anatomy hoặc parity toàn bộ client từ test alpha/chuỗi pose.

Chưa kiểm Unity, mirror, mix trang phục/quần khác, nock/ngón tay sát pixel hoặc gameplay. [Nguồn và phạm vi](source.md).
