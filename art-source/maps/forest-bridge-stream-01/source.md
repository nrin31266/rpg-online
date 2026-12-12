# Nguồn Forest Bridge & Stream Kit 01

**APPROVED_ARTWORK — forest-bridge-stream-01-approved-v1**, reviewer: người dùng.
Artwork/master `draw.py` và toàn bộ 21 PNG giữ nguyên byte qua cleanup.
Python/Pillow + JSON, không AI/PixelLab. Source master dùng palette Forest, pixel3px.

`recipe.json` sở hữu module/anchor và placement cầu–suối; `approval.json` khóa
hash 21 module dùng chung; manifest/checksum được builder map dựng lại.
Toàn cảnh/layout/review hiện hành: `art/maps/van-khe-thon/README.md`.
Ảnh before/after và board nghiên cứu cũ đã bỏ; ảnh NSO gốc không thay đổi.

## Research trực tiếp và ý tưởng

Đã mở originals032 Làng Chài,025 Kokoro,008 Watamaro,162 Shiiba,005 Utra,135 Majo;
mở atlas1/2, water tiles và object6. Sáu map có object placement arrays trống trong
manifest: nhà/cột/cầu ở các ví dụ này chủ yếu ghép bằng tile trong ma trận, không
phải một full-scene sprite. Đọc `map_reference.py`, đối chiếu layout/crop/atlas:

- **032**: sàn54, đầu/cổ cột101, thân55, nước19. Ô(c7,r18) là19, ô trên là55;
  `base_tile()` vẫn trả55 rồi lớp sóng phủ sau. Đây là mẫu chính cho cột đi xuyên
  mặt nước, không kết thúc ngay tại waterline. Crop ô[5,15,14,6].
- **135**: sàn54 chạy c80–94/r10, có nhịp cột, diềm, bờ cỏ hai đầu; crop
  [79,9,21,6]. Một số cột nguồn dừng trước mặt nước. Huyền Lộ chủ động có shaft,
  đoạn ngập và chân đá liên tục tới đáy; không lấy lỗi đó làm chuẩn.
- **025**: cầu nhỏ giữa hai vách/cap đất, nước19/đất22 và góc bờ; crop
  [70,8,12,6]. Học đầu cầu nối địa hình, không chép map hoặc màu nguồn.
- **008**: mặt nước có đường biên rõ, nhưng lòng nước rộng/phẳng; không dùng
  tỷ lệ toàn con sông cho chiếc suối làng nhỏ. **162** học đá/cỏ/đại thụ sát nước.
  **005** phân biệt cầu và bậc đất trong rừng trúc, không mang sàn treo sang suối.
- Renderer: địa hình/lớp đỡ dưới nước → object giữa → nước/foreground → front.
  Các map032/135 không có object riêng tại cầu; cột được ghép theo ID atlas.
  Đây là phân tích visual, không suy collider từ atlas hay PNG.

Quyết định triển khai: nhịp ván ngang rộng432px thay nhịp216px cũ; diềm dày, dầm
dọc, hai cột với bốn chống xiên **gắn vào cột thật**, có phần chân dưới nước. Suối
nông hơn, mặt nước rõ và dịu; bờ đá/cỏ có đường biên lệch nhịp, tiếp vào khối đất.
Mọi chi tiết được vẽ mới bằng polygon pixel3px theo palette gỗ/đất Forest, không
copy/recolor pixel NSO. Bản so sánh là nơi duy nhất chứa crop NSO.


## Dựng và kiểm

```bash
python3 -B art-source/maps/forest-bridge-stream-01/build.py --verify
sha256sum -c art-source/maps/forest-bridge-stream-01/SHA256SUMS
```

Entry kit gọi builder Map01, không gọi builder lịch sử. Tests ở source Map01.
GIF cuối ở `art/maps/van-khe-thon/review/stream-flow.gif`: 4×240ms, loop0/disposal2.
Deck solid x3600–4032/y1152/dày42; nước y1296, đáy1368; chân cột đi liên tục
tới đáy. Không đổi module/palette/alpha/anchor/timing. Chưa import Unity, chưa
kiểm movement/contact nước/camera. Không commit/push.
