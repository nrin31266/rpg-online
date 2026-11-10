# Bốn master dùng tiếp

`VoPhuc.png`, `HacGiap.png`, `XichDiem.png`, `KimLong.png` là sheet1374×1145, lưới6×5 ô229×229, gồm26 pose P00–P07/P12–P29. Builder ghép nguyên strip hai Idle từ `originals/idles-v5/` vào hai ô đầu của master được người dùng chọn. Mọi pixel ngoài hai ô đó giữ nguyên từ ZIP `Sprite_4Bo_DungAnhBanChon.zip`.

Hai Idle cũ không còn dùng để cắt/export. `originals/` chỉ giữ file giao ban đầu cùng hash để truy nguồn; không sửa/xóa pixel trong file lưu nguồn. [Nguồn và công thức](../../README.md) sở hữu provenance, tọa độ và cách xuất. Đừng lấy rect/neo hai Idle cũ áp vào v5: hai hình mới có cùng local cổ(114,87)/(114,88) và cùng điểm chân.

Chạy builder dựng lại các master này trước khi xuất asset. Cả bốn bộ đã cắt/ráp đủ26 pose × H01/H04/H05. Ba bộ giáp dùng `build_armors.py`, alignment/crop/neo riêng tại từng `player/<set>/source/`; không lấy nguyên offset Võ Phục áp sang. [Mục lục output](../../../../../README.md).
