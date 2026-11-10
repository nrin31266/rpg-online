# Idle v5 — bốn bộ dùng chung chất pixel

Ngày2026-11-10 người dùng chọn Idle v5 thay cả hai Idle cũ cho Võ Phục/Hắc Giáp/Xích Diệm/Kim Long. Đây là fixture tám thân Idle và demo so palette chung trước khi ráp full. [Cả bốn bộ](../../README.md) nay có đủ26 pose; atlas từng bộ sở hữu output hiện hành. Palette thân giáp được lượng tử riêng để giữ chi tiết, màu/anchor đầu vẫn giữ đúng bản duyệt. [Idle hiện hành cả bốn](../four-outfits-idle.gif). Chưa import Unity.

- [body-atlas.png](body-atlas.png):1536×192, tám ô192×192, lần lượt Võ Phục P00/P01 → Hắc Giáp → Xích Diệm → Kim Long.
- [atlas.json](atlas.json): rect, nguồn/crop, cổ, XY ba đầu, canvas/root và cách chuẩn pixel. [Đầu hiện hành](../head-anchors.json) revision10, không copy thêm head atlas.
- [idle.gif](idle.gif): H01 với kiếm ở hàng trên/cung hàng dưới, bốn outfit; sáu giây lặp liên tục, cùng nhịp P00 500ms/P01 1000ms để review.
- [Nguồn/script](../vo-phuc/source/README.md) và [Võ Phục26 pose](../vo-phuc/README.md) sở hữu công thức chung.

Giữ nguyên hai PNG nguồn v5 trong `originals/idles-v5/`; crop local229×229 và thu một lần về114×114, alpha0/255, translation cố định(40,55). Cổ native(97,98)→(97,99). Chân nguồn Y180–228 trùng pixel, output cũng giữ nguyên chân. Đầu giữ nguyên alpha/kích thước/neo, hạ1 px; kiếm/cung theo cùng cổ. Không nén thêm thân, không auto-center/scale mỗi frame, không nội suy ảnh để giả chuyển động.

Chín đầu,26 thân Võ Phục và tám Idle dùng một palette≤256 màu cùng viền trong1 px, không dithering. Đây là nguồn mật độ3/canvas192 theo chuẩn NSO đã chọn, không phải ảnh chia3 rồi nearest×3. Chất nét có giới hạn từ artwork người dùng cung cấp; chưa là nghiệm thu camera/feel trong Unity.

Căn đầu theo Võ Phục revision5: Idle đưa đầu(+1,−1) native so revision4 cho cả ba kiểu, vẫn theo cổ1 px giữa P00/P01; atlas metadata revision2.
