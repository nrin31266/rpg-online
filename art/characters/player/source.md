# Tài nguyên player — H06/H01/H04

**Revision12 — 2026-11-30:** H06/H01/H04, chín PNG Idle/Action/Hit. Export lại bằng cùng palette≤256 màu, alpha nhị phân và viền tối trong1 px với26 thân Võ Phục cùng8 Idle v5; giữ nguyên hình alpha, kích thước, màu tóc đen than và neo cổ từ revision9. H01/H04 giữ nguồn cũ; H06 khôi phục từ sheet gốc ở scale0,52. Màu RGB có lượng tử lại để cùng chất pixel, không tuyên bố trùng RGB bản cũ.

- [Sheet chín đầu](active-heads-sheet.png):1152×768, ba cột biểu cảm × ba hàng, phóng nearest2×.
- [head-anchors.json](head-anchors.json): revision12, kích thước/`neck_top_left_px`, hash PNG hiện hành và hash native revision9. Offset NSO trong record chỉ là lịch sử, không áp cho outfit mới.
- [Nguồn native revision9](../head-references/native-r9/head-anchors.json) và chín PNG dùng để build ổn định, không đọc output đã lượng tử rồi lượng tử lại. [Builder chung](source/README.md) sở hữu cách export chung.

- H02/H03 chỉ còn [một ảnh tham chiếu](../head-references/inactive-h02-h03-h06-reference.png); các PNG riêng và sheet 18 đầu đã bỏ theo yêu cầu. Source thiết kế cũ trong references giữ lịch sử, không là roster hoạt động.
- **[Võ Phục chốt](vo-phuc/README.md)** giữ26 pose với hai Idle v5, atlas thân/tay/vũ khí, sheet ba đầu, GIF demo và hướng dẫn ráp/căn cho bộ tiếp theo. [Nguồn/script](vo-phuc/source/README.md) đã tách khỏi v1; bản cũ đã dọn; character NSO vẫn giữ để tham khảo.
- [Hắc Giáp](hac-giap/README.md), [Xích Diệm](xich-diem/README.md), [Kim Long](kim-long/README.md): đủ26 pose × ba đầu. Dùng chung chín đầu/màu/anchor revision12, đo correction riêng từng bộ/pose; dùng chung vũ khí NSO đã chỉnh khe cầm. [So bốn bộ](comparison/four-outfits.png).
- [Nguồn concept](../head-references/README.md), [provenance bộ ráp](source/source.md). Nguồn đầu qua ChatGPT Plus do người dùng tạo/duyệt; model/job/seed không cung cấp. Codex chuyển pixel bằng Python/Pillow; native revision9 ban đầu thu52% từ sheet đã duyệt, revision10 giữ đúng kích thước đó và chỉ chuẩn hóa palette/alpha/viền cùng thân. Không nhận là tự vẽ toàn bộ.
- Vũ khí/VFX/bù nhìn preview là [NSO borrowed-demo](../../../art-source/references/nso/SOURCE.md), quyền phân phối chưa xác minh. PNG đầu riêng không chứa vũ khí/giáp NSO. Đã import vào sân thử Unity; H06 mặc định, kiểm vị trí render và Console. Chưa nghiệm thu production gameplay.

**2026-11-30:** khôi phục H06 từ hàng thứ sáu của sheet nguồn, đủ Idle/Action/Hit; mặc định H06. H05 chỉ lưu trữ, không còn trong roster. PNG mỗi kiểu đầu nằm folder riêng trong `heads/`. Điểm cổ được đo/căn lại trên 26 pose của bốn bộ.

**Sửa H06 revision12:** [số đo hàm/cổ](source/h06-neck-calibration.json) so với H01 theo từng biểu cảm; bỏ cách chọn XY chỉ để che khe alpha. H06 có neo mới Idle(43,60), Action(42,60), Hit(41,63). Cả bốn bộ dùng cùng correction Idle so H01(+5,−1), Run(+0,+1); độ cao hàm lệch tối đa2px so H01; riêng Idle không được thấp hơn1px, đường ngang cho phép khác tối đa6px do silhouette H06, không ép chìm sâu vào áo; các pose khác chỉ hiệu chỉnh trong2px. Có regression kiểm đường hàm, không chỉ pixel chạm cổ.
