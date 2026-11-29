# So sánh bốn bộ nhân vật

Thứ tự từ trái sang phải: **Võ Phục · Hắc Giáp · Xích Diệm · Kim Long**. Sheet chạy dùng mỗi hàng một bộ. Cùng đầu, scale114/229, canvas192×192 và mốc chânY164; ảnh phóng bằng nearest-neighbor để nhìn pixel. Atlas và số đo riêng vẫn thuộc từng bộ; đây là bảng đối chiếu, không nhập Unity.

| Xem gì | Tệp |
| --- | --- |
| Tổng quan Idle và cầm cung | [four-outfits.png](four-outfits.png) |
| Thở tại chỗ, chân cố định | [four-outfits-idle.gif](four-outfits-idle.gif) |
| Chạy với kiếm/cung đeo | [four-outfits-running.gif](four-outfits-running.gif) · [sheet năm pose](four-outfits-running.png) · [số đo](run-measurements.json) |
| Đủ26 pose, cùng đầu để so trang phục | [H01](h01-all-poses.png) · [H04](h04-all-poses.png) · [H06](h06-all-poses.png) |
| Đứng→chạy→đứng, nhảy/rơi, trúng đòn và chết | [four-outfits-movement.gif](four-outfits-movement.gif) |
| Kiếm cơ bản, đứng và trên không | [four-outfits-sword-basic.gif](four-outfits-sword-basic.gif) |
| Cung cơ bản, đứng và trên không | [four-outfits-bow-basic.gif](four-outfits-bow-basic.gif) |

## Nhịp xem

- **Chạy:** P02→P03→P04→P05→P06, **80 ms/pose**, một vòng400 ms. Source NSO local `NSO_Local_148_TB2.jar` có `nameGM.g=40`, vòng `nameBA.run()` ngủ theo độ trễ đó; nhánh chạy thường trạng thái2 của `nameBK.e()` tăng counter modulo10 và chọn pose bằng `(counter >> 1)+2`. Mỗi pose giữ hai tick. “Độ Trễ” cấu hình trong NSO có thể thay mặc định; đây là nhịp danh nghĩa từ bytecode, chưa đo FPS game chạy thật. SHA256 JAR: `66bfb95c3a6670c6336868c35a51ad7fed97a211683b9bf5cb78b58b28db470b`.
- **Idle:** P00 giữ500 ms, P01 giữ1000 ms theo bản thở được chọn. Không đổi sang nhịp chạy.
- **Các đoạn chuyển động khác:** sample100 ms để rà hình; đường nhảy/chết là fixture theo source, không mô phỏng collision Huyền Lộ.
- **Kiếm/cung đánh:** sample140 ms để soi tay, socket, VFX và transition. Thứ tự pose/raster theo source; nhịp review này không phải attack speed runtime.

GIF cả bốn bộ dùng cùng timeline, có kiểm duration sau khi Pillow gộp frame giống nhau. Các sheet đủ26 pose xếp từ P00–P07 rồi P12–P29; P08–P11 xoay gộp thân của NSO không nằm trong bộ này. [Builder chung](../source/README.md) dựng lại toàn bộ folder.

## Căn chỉnh và giới hạn

Đầu H06/H01/H04 giữ nguyên chín PNG/màu/kích thước/anchor đã chọn. Correction XY riêng cho từng bộ/pose; không lấy một offset cho mọi hình. Rà312 tổ hợp: da tiếp xúc thân, độ sâu cằm, khe kín dưới cằm, mask tay trước mặt và atlas ghép lại đúng pixel. Lần rà này sửa29 vị trí đầu, trong đó năm frame H04/Xích Diệm được giải cùng vòng để khép cổ và giữ bước XY≤2 px; không vẽ lại cơ thể.

Độ hở chân chạy lần lượt **0,1,0,6,0 px**, khớp nhấc chân của tham khảo NSO; P05 có pha bay. Giữ pixel giày/đế/viền gốc. Kiếm đeo lúc chạy dùng đường XY nguồn; bỏ cộng thêm độ nhấc hông lần nữa. Idle vẫn theo socket cổ, cung đeo theo cổ; vũ khí action theo grip/string, tay trước được đè lại sau vũ khí khi cần. [Công thức ráp và lớp](../vo-phuc/README.md#công-thức-ráp) là hướng dẫn cho bộ sau.

Đây là bộ full-body và kiểm PNG/GIF local. Chưa chứng minh phối Upper/Lower, camera/import/sorting/transition trong Unity hoặc cảm giác điều khiển thật. Vũ khí/VFX NSO chỉ mượn cho demo; quyền phát hành chưa xác minh.
