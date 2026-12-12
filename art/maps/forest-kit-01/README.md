# Forest Kit 01 — Vân Khê Thôn

**Refinement02 — preview chưa duyệt, 2026-11-16.** Tiếp tục chỉnh bộ01 bằng Python/Pillow,
chưa import Unity. Giữ bộ khung3×3 và nguyên byte cả năm module gỗ.
Mẫu ô72×72 / PPU96 / Grid0,75u dùng để so với probe hiện hành, không khóa kích thước
production. Không có collider, scene, NPC, quest hoặc gameplay mới.

## Xem hình

- [Bảng 21 module](review/forest-kit-01-sheet.png):1296×1200, đất/gỗ hiển thị2× nearest,
  trúc/cỏ/đá hiển thị1×; các ô checker chỉ là nền review.
- [Đoạn địa hình](review/forest-kit-01-map-preview.png):1296×648, môi trường và nhân vật1×.
- [Kiểm ghép](review/forest-kit-01-seams.png):1296×900, khối12×5 và4×3, sàn12 ô,
  cột nối dọc; ba vùng soi mép3× nearest, không grid che seam.
- [Tỷ lệ nhân vật](review/forest-kit-01-character-scale.png):1152×1040; phần trên crop576×360
  của chính đoạn địa hình phóng2× nearest; phần dưới so cùng trúc/cỏ/đá và H01/P00 ở
  native1× trên nền sáng/tối. Không scale riêng nhân vật.
- [Trước/sau](review/forest-kit-01-before-after.png):1360×1464, cùng camera, layout và
  nhân vật1×; ghi rõ thay đổi turf/đất, biến thể và silhouette trúc/cỏ/đá.

## File và cách ghép

Mỗi tên sau tương ứng một PNG trong `tiles/`, RGBA và alpha0/255.

| Nhóm | Tên file không gồm `.png` | Canvas |
| --- | --- | --- |
| Hàng trên | `earth_top_left`, `earth_top_middle`, `earth_top_right` |72×72|
| Hàng giữa | `earth_middle_left`, `earth_middle_middle`, `earth_middle_right` |72×72|
| Hàng dưới | `earth_bottom_left`, `earth_bottom_middle`, `earth_bottom_right` |72×72|
| Biến thể mặt cỏ | `earth_top_middle_v2`, `earth_top_middle_v3` |72×72|
| Biến thể ruột đất | `earth_middle_middle_v2`, `earth_middle_middle_v3` |72×72|
| Sàn gỗ | `wood_floor_left`, `wood_floor_middle`, `wood_floor_right` |72×72|
| Cột gỗ | `wood_post_head`, `wood_post_repeat` |72×72|
| Trúc | `bamboo_cluster` |144×216|
| Cỏ | `grass_clump` |72×48|
| Đá | `small_rock` |72×72|

Khối đất dùng chín mảnh như khung3×3: kéo dài cạnh trên/dưới và fill bằng mảnh middle,
không đặt cạnh trái/phải vào giữa khối. Preview có nền dày3 ô và thềm cao hơn2 ô
(144px /1,5u theo tỷ lệ probe). Chỗ tiếp giáp bậc dùng fill tiếp với vách; kit này
chưa có góc lõm hoặc isolated block. Không suy collision từ alpha.

Mỗi tile middle của top/fill có ba lựa chọn kể cả bản cơ bản. Bốn tile mới giữ nguyên
toàn bộ dải mép2px của bản01 nên nối được với bộ cũ, không phải thay topology.
Preview phối bằng hai chuỗi placement do người làm chỉ định trong builder/metadata,
không noise/RNG, không lật/xoay/scale tile để giả biến thể. Chỉ thay hình bên trong module.

Sàn khép bằng left/right, kéo dài với middle. Mặt sàn ở row0, dầm kết thúc row25;
46 hàng trong suốt còn lại giữ ô72. Đầu cột đặt thấp hơn sàn18px, thân nối tiếp mỗi72px.
Cột trong preview xuyên nhẹ vào đất và được nền đất che tự nhiên; không vẽ đè để vá seam.
Khoảng dưới sàn để trống cho đường đi. Trúc đặt sau nhân vật, cỏ/đá tránh chỗ đứng của actor.

Nhân vật thước đo là **Võ Phục H01/P00**: đọc body atlas và đầu Idle hiện hành theo
`atlas.json`, canvas192×192, root(96,164), không sửa pixel, không thêm vũ khí hoặc
scale riêng. Silhouette đo được132px (~1,375u tại PPU96), tương đương1,83 ô.

## Ngôn ngữ hình đang đề xuất

- Nền kiếm–tiên hiệp Việt Nam/sơn cước theo tài liệu: đất ấm, xanh trúc, gỗ mộc;
  đoạn thử chưa có nhà/cổng/linh văn hoặc hiệu ứng phép.
- Mảng màu gọn, outline bên ngoài chủ yếu1–2px ở native, cạnh tối gộp shadow khi cần;
  cụm nhỏ2–6px, khối vật liệu lớn hơn. Chi tiết1px chỉ dùng cho gân/vân và mép sáng.
- Ánh sáng trên trái dịu là lựa chọn cho **mẫu này**; không ban hành chuẩn ánh sáng toàn game.
- Đất có lớp turf ngắn, rễ nhỏ, lớp trầm tích tương phản thấp và hạt đá nhúng; không
  dùng nón lá cỏ rũ kiểu NSO. Gỗ là xà mộc có vân, dây buộc và chống xiên trong mặt bên;
  không lấy diềm chạm khắc NSO. Trúc có ba thân/đốt và lá mọc phân nhánh.
- Refinement02 tăng lớp bóng rễ dưới turf và các cụm trầm tích/đá có vị trí riêng cho
  ba lựa chọn; giảm nhịp lặp bằng module thực. Bóng sát biên được thu dần để không
  tạo vạch đứng tại các dải mép bảo toàn. Trúc giữ canvas144×216 và chân cũ, tăng thân
  từ7/8/10px lên10/11/12px, chín nhánh lá thay bảy nhánh; tăng phân tách viền–thân–lá.
  Cỏ dày chân hơn, đá rõ mặt sáng/bóng tiếp đất; canvas và mốc chân không đổi.
- Các polygon được raster trực tiếp ở kích thước cuối. Không blur, gradient, dithering,
  noise/RNG, isometric hoặc resample tile. Chỉ review phóng nguyên lần bằng nearest.

## Dựng và kiểm

Từ root repository:

```sh
python3 -B art/maps/forest-kit-01/source/build.py
python3 -B art/maps/forest-kit-01/source/build.py --verify
```

Builder chỉ ghi vào kit này. `--verify` không ghi: dựng lại trong bộ nhớ, giải mã mọi PNG,
đối chiếu từng pixel, kích thước/mode, SHA-256 và metadata. Kiểm21 module, alpha nhị phân,
từng màu thuộc palette khai báo,65 cặp mép bằng nhau chính xác (mọi tổ hợp biến thể),
52 dải mép2px trùng bản01, năm PNG gỗ giữ nguyên hash và khối solid trộn biến thể không
có lỗ alpha bên trong. Kiểm repeat cột/sàn, khoảng hở đầu nhân vật dưới sàn và từng pixel
opaque của actor trong cảnh so với PNG gốc đã ráp và preview trước. Hash output/input ở
[metadata](source/metadata.json); nguồn/hướng art ở [source.md](source/source.md).

**Giới hạn:** phép kiểm mép không chứng minh cảm giác chơi hoặc thẩm mỹ. Ba lựa chọn
top/fill giảm lặp nhưng không loại hết pattern trên mảng rất dài; không sinh texture ngẫu nhiên.
Chưa có góc lõm chuyên biệt/nước/nhà, chưa thử camera, jump hay collider Unity.
Sáu tiêu chí style/tỷ lệ/vật liệu/seam/khác NSO/ngữ cảnh đã được xem trên preview;
phê duyệt mỹ thuật cuối cùng thuộc người dùng.

`source/before-refinement.png` là đúng một ảnh map cũ giữ nguyên byte để dựng so sánh;
`source/baseline.json` giữ hash ảnh đó, hash17 tile cũ và hash các dải mép. Đây là dữ liệu
đối chứng, không phải source master thứ hai hoặc một bộ tile cũ trùng lặp.
