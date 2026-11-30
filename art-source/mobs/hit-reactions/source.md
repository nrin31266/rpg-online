# Hit/Die bốn mob — master đã chọn

Chủ dự án chọn ảnh chung4 con ngày2026-11-15 và yêu cầu hạ pixel mức3 rồi ráp vào bộ đang dùng.
Artwork AI được Codex chỉnh bằng `image_gen.imagegen`; model/seed không được cung cấp.
Output nguồn: `exec-d0ddf4cc-6b73-48ed-b574-b97c05fd8121.png`.

- Master duy nhất: [source.png](source.png),1374×1145 RGB. Hash cố định trong [builder](build.py)
  và `hit_override` của manifest từng mob. Không giữ các ảnh thử trước đó.
- Reference: pose Hit và màu gốc Huyền Lộ ở `art/mods/{id}/source/source.png`,
  các PNG `53_2`, `131_2`, `134_3`, `178_4` trong NSO; đặc biệt biểu cảm Sói178.
  Giữ mắt mở tròn, lệ trắng nhoà và hạt văng theo màu thân. Quyền tham khảo NSO chưa xác minh lại.
- Chỉ thay `53_hl_2`, `131_hl_2`, `134_hl_3`, `178_hl_4`; Hit/Die dùng chung PNG.
  Giữ nguyên byte các pose Idle/Move/Attack, source cơ sở, Bù Nhìn, characters và media NSO.

## Chuẩn hóa

Cắt4 vùng không có nhãn, flood-fill nền charcoal liên thông từ mép theo median từng hàng,
giữ toàn bộ thân và hạt có chủ đích; bỏ mảnh chống răng cưa nguồn <24px. Không dùng
largest-component để bỏ hạt. Resize **toàn master cùng pha**1374×1145→458×382 bằng Lanczos,
scale1/3 chung. Đây là scale của master đã chọn so với sprite native hiện hành, không là luật
thu mọi artwork density3 xuống1/3.

Giữ palette màu thân của bộ gốc, bổ sung trắng/xám cho lệ và một ít màu hạt đã nhạt.
Dùng trực tiếp `pixel_image` của characters cho palette/no-dither/alpha>=128/viền native1px.
Viền áp dụng lên thân; các hạt giữ màu riêng để không bị phủ thành chấm đen. Alpha0/255,
RGB trong suốt bằng0. Assert mọi thành phần còn pixel sau giảm; nếu hạt dưới1px thì giữ đúng
một pixel tại đỉnh lấy mẫu đã ánh xạ, không phóng to thân hoặc hiệu ứng.

Chừa padding phía trên/ngang cho hạt thay vì thu nhỏ thân. Cả mốc root và khoảng cách chân/thân
đến đáy giữ theo PNG Hit cũ; chiều cao thân chênh tối đa2px do lấy mẫu. Hit có thể có canvas
lớn hơn pose nền. `mob_study.canvases` ghép các pose về cùng root; `review_canvas` ghi kết quả.
`normalization`/`extraction` cũ vẫn mô tả nguồn cơ sở; `hit_override.normalization` mô tả pose mới.

[Builder review](../../../art/mods/53/tools/shared_sheet.py) kiểm extraction nguồn cơ sở rồi
thay đúng pose cuối, dựng lại frames/actions/combat và checksum. CLI cũ giữ nguyên.
[Ảnh tổng](../../../art/mods/preview.png) và [mục lục](../../../art/mods/README.md).

Không đổi sampler/clock/quỹ đạo, không tạo Die riêng hoặc gameplay mới. Chưa import Unity;
kiểm kỹ thuật không thay việc thẩm biểu cảm ở native1×. Các file PNG đang dùng chưa phải
bằng chứng nghiệm thu runtime.

Kiểm trên working tree từ main `c8397cd`, Python3.14.8/Pillow12.3.0:
**68 regression PASS**,32 checksum PASS; giải mã toàn bộ sample action/combat theo duration,
hai hướng và sampler NSO tương ứng. GUID/meta:0 lỗi/cảnh báo; link repo và73 link art đều hợp lệ.
Bù Nhìn, characters, NSO và các pose nền nguyên byte; combat Ong/Sói nguyên byte.
Chưa import/compile Unity, commit hoặc push lượt ghép này.
