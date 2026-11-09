# Tài nguyên player — H01/H04/H05

**Revision 9 — 2026-11-09:** người dùng giữ H01/H04/H05, bỏ H03/H06 và tạm ngừng H02. Bộ hiện hành có 9 PNG trong `heads/`, ba biểu cảm Idle/Action/Hit mỗi kiểu; cắt bỏ padding trong suốt 1–2 px từ revision 8 và bù neo cổ, không sinh/vẽ lại hoặc đổi mã đầu. Kiểm hình ghép trước/sau cắt ở cùng neo cổ cho RGBA trùng từng pixel, giữ nguyên tóc/mặt/màu.

- [Sheet chín đầu](active-heads-sheet.png): 1152×768, 3 cột biểu cảm × 3 hàng H01/H04/H05, zoom native 2× nearest-neighbor.
- [head-anchors.json](head-anchors.json): revision 9, kích thước và `neck_top_left_px` của chín mảnh. Record lưu bbox cắt từ revision 8 và hash PNG trước/sau. Các offset NSO còn trong record chỉ là lịch sử, không áp cho outfit mới.
- H02/H03/H06 chỉ còn [một ảnh tham chiếu](../../../art-source/characters/player/references/inactive-h02-h03-h06-reference.png); các PNG riêng và sheet 18 đầu đã bỏ theo yêu cầu. Source thiết kế cũ trong references giữ lịch sử, không là roster hoạt động.
- [Sheet trang phục mới đã chốt](../../../art-source/characters/player/references/approved-outfit-26-poses.png) và [animation ghép kiếm/cung/đòn cơ bản](../../../art-source/characters/player/outfit-v1/README.md) dùng neo riêng từng pose. Các thư mục thử cũ người dùng đã dọn không được khôi phục.
- [Nguồn concept](../../../art-source/characters/player/references/README.md), [provenance preview](../../../art-source/characters/player/outfit-v1/source.md). Nguồn đầu qua ChatGPT Plus do người dùng tạo/duyệt; model/job/seed không cung cấp. Codex chuyển pixel bằng Python/Pillow, không tuyên bố giữ từng RGB nguồn sau lượng tử màu hoặc tự vẽ toàn bộ.
- Vũ khí/VFX/bù nhìn preview là [NSO borrowed-demo](../../../art-source/references/nso/SOURCE.md), quyền phân phối chưa xác minh. PNG đầu riêng không chứa vũ khí/giáp NSO. Chưa import hoặc nghiệm thu Unity.
