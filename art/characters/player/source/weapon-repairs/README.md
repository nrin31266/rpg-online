# Sửa khe tay kiếm/cung — revision6

Bốn PNG này là nguồn chỉnh local bằng Python/Pillow từ raster NSO244/267/268/269. Codex nối chuôi/thân cung và dây bị khuyết bằng các dải pixel có màu theo vật liệu nguồn, không scale, làm mờ hoặc sinh AI. Giữ nguyên canvas, socket và toàn bộ pixel có alpha của nguồn; chỉ bổ sung vào vùng trong suốt. Nguồn NSO trong `art-source/references/nso/` giữ nguyên.

- `244.png`: nối chuôi giữa lưỡi và đuôi kiếm.
- `267.png`: nối hai nhánh cung tại khoảng trống cầm.
- `268.png`: bù phần lõm tay nắm và đoạn dây kéo.
- `269.png`: nối rãnh tay nắm và đoạn dây sau nhả.

Không khoét lỗ cố định trong bốn PNG mới. Builder lấy nguyên pixel bàn tay từ thân trong vùng ellipse bán kính(6,5) quanh điểm tay đã đo, xuất vào sáu ô bổ sung của `front-atlas.png`. Chỉ đè các ô này sau weapon-action244/267/268/269; với268 gồm cả tay kéo dây. Những vũ khí/VFX khác giữ lớp cũ. Kiểm lại mask theo tay khi thay outfit; không bê nguyên vùng tay Võ Phục sang bộ khác.

Metadata: mỗi pose có `weapon_hand_front_rect`, mỗi vũ khí đã sửa có `edited_source` và `hand_front_after_weapon`. Thứ tự: body → head → front → weapon-action → weapon-hand-front → VFX. Mirror cả composition một lần; các sample cơ bản hiện không transform riêng vũ khí. Nếu dùng sample transform khác, builder dừng để đo lại hand mask, không xuất nhầm.

Trạng thái modified borrowed-demo, thử local theo feedback người dùng2026-11-10; chưa nghiệm thu Unity. [Nguồn/quyền và phạm vi](../source.md), [sheet trước/sau](../../vo-phuc/demo/weapon-repair.png). PixelLab/ImageGen:0 lượt.
