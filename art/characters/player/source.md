# Tài nguyên player — H01/H04/H05

**Revision10 — 2026-11-10:** H01/H04/H05, chín PNG Idle/Action/Hit. Export lại bằng cùng palette≤256 màu, alpha nhị phân và viền tối trong1 px với26 thân Võ Phục cùng8 Idle v5; giữ nguyên hình alpha, kích thước, màu tóc đen than và neo cổ từ revision9. Không vẽ/sinh/scale lại đầu. Màu RGB có lượng tử lại để cùng chất pixel, không tuyên bố trùng RGB bản cũ.

- [Sheet chín đầu](active-heads-sheet.png):1152×768, ba cột biểu cảm × ba hàng, phóng nearest2×.
- [head-anchors.json](head-anchors.json): revision10, kích thước/`neck_top_left_px`, hash PNG hiện hành và hash native revision9. Offset NSO trong record chỉ là lịch sử, không áp cho outfit mới.
- [Nguồn native revision9](../head-references/native-r9/head-anchors.json) và chín PNG dùng để build ổn định, không đọc output đã lượng tử rồi lượng tử lại. [Builder Võ Phục](vo-phuc/source/README.md) sở hữu cách export chung.

- H02/H03/H06 chỉ còn [một ảnh tham chiếu](../head-references/inactive-h02-h03-h06-reference.png); các PNG riêng và sheet 18 đầu đã bỏ theo yêu cầu. Source thiết kế cũ trong references giữ lịch sử, không là roster hoạt động.
- **[Võ Phục chốt](vo-phuc/README.md)** giữ26 pose với hai Idle v5, atlas thân/tay/vũ khí, sheet ba đầu, GIF demo và hướng dẫn ráp/căn cho bộ tiếp theo. [Nguồn/script](vo-phuc/source/README.md) đã tách khỏi v1; bản cũ đã dọn; character NSO vẫn giữ để tham khảo.
- [Hắc Giáp](hac-giap/README.md), [Xích Diệm](xich-diem/README.md), [Kim Long](kim-long/README.md): đủ26 pose × ba đầu. Giữ nguyên chín đầu/màu/anchor revision10, đo correction riêng từng bộ/pose; dùng chung vũ khí NSO đã chỉnh khe cầm. [So bốn bộ](four-outfits.png).
- [Nguồn concept](../head-references/README.md), [provenance bộ ráp](vo-phuc/source/source.md). Nguồn đầu qua ChatGPT Plus do người dùng tạo/duyệt; model/job/seed không cung cấp. Codex chuyển pixel bằng Python/Pillow; native revision9 ban đầu thu52% từ sheet đã duyệt, revision10 giữ đúng kích thước đó và chỉ chuẩn hóa palette/alpha/viền cùng thân. Không nhận là tự vẽ toàn bộ.
- Vũ khí/VFX/bù nhìn preview là [NSO borrowed-demo](../../../art-source/references/nso/SOURCE.md), quyền phân phối chưa xác minh. PNG đầu riêng không chứa vũ khí/giáp NSO. Chưa import hoặc nghiệm thu Unity.
