# Map01 — preview giảm chênh cao, chờ duyệt

Chỉ là **REVIEW_PENDING**. Không thay Map01 APPROVED_ARTWORK, approval/checksum,
scene Phase02B, CombatArena hoặc bảy map khác.

Độ cao `h` đo từ đáy map; pixel `Y` đo từ mép trên: `h=(1728−Y)/96`.
Dấu +/− ở cột thay đổi là hướng trong world space.

| Vị trí | Hiện tại h / Y | Đề xuất h / Y | Thay đổi h | Lý do và ảnh hưởng |
|---|---|---|---|---|
| Sân kho Mộc An | 8,25u /936px | 7,5u /1008px | −0,75u /−72px | Bớt một lần lên bậc từ phía lò rèn; nhà kho, ghế, giỏ và trúc dịch xuống nguyên khối. |
| Bậc cuối thềm kho | 6,75u /1080px | 6u /1152px | −0,75u /−72px | Làm bậc trung gian cho lối quay lên từ nền thấp; giữ nguyên chiều rộng. |
| Nền thấp Mộc An | 3,75u /1368px | 4,5u /1296px | +0,75u /+72px | Bớt sâu; cây/cỏ/hàng rào thấp đi lên cùng nền. Lối vào về sân trung tâm giảm144→72px. |
| Sân nhà thuốc | 7,5u /1008px | 6,75u /1080px | −0,75u /−72px | Nhà thuốc và đồ đạc/trúc dịch xuống; bậc trái giảm144→72px. |
| Sân Hạo Vũ | 4,5u /1296px | 5,25u /1224px | +0,75u /+72px | Giữ tuyến thấp đi bộ nối nhà thuốc; cổng và marker đi theo nền, không thêm logic portal. |
| Nền thấp nhà thuốc | 4,5u /1296px | 5,25u /1224px | +0,75u /+72px | Giảm khoảng cách tới tầng trên, đồng bộ với sân Hạo Vũ; cỏ/trúc thấp dịch lên. |

## Chênh lệch có ảnh hưởng tới nhảy

| Liên kết | Trước | Sau | Kiểm chứng |
|---|---:|---:|---|
| Nền thấp Mộc An → bậc cuối kho |288px /3u|144px /1,5u|Nhảy một nhịp tiếp đất được trong preview.|
| Bậc cuối → sân kho |144px /1,5u|144px /1,5u|Giữ bậc trung gian; đi qua trong tuyến liên tục bằng nhảy ngắn.|
| Hai mặt đứng chính Mộc An |432px /4,5u|288px /3u|Vẫn cần dùng bậc trung gian; không tuyên bố nhảy thẳng được.|
| Nền thấp → sân nhà thuốc |288px /3u|144px /1,5u|Nhảy một nhịp xuyên lên one-way rồi tiếp đất được.|
| Nền thấp nhà thuốc → cổng Đông |144px /1,5u|72px /0,75u|Giảm chênh ở lối trở ra.|

Đã khảo sát toàn bộ các surface/route-edge từ layout và collider thực trong Unity;
`survey.json`, `height-table.json` giữ số liệu từng liên kết. Bậc72px phía Tây,
lò rèn, sân Lâm Bá, cầu/suối và cổng Tây/Đông giữ nguyên cao độ.

## Bằng chứng thực tế

- Prefab/motor gốc, `dt=0,02s`, không sửa lực nhảy/tốc độ: tap2 tick đạt khoảng
  **178,87px /1,863u**; giữ để bật nhịp hai đạt **275,70px /2,872u**.
- Trong các probe PlayMode, link288px của bản hiện tại không lên bằng nhảy một
  nhịp. Link144px của preview đã tiếp đất đúng mặt trên, `AirJumpCount=0`.
- Tuyến19 checkpoint chạy liên tục qua các khu và hai overlap/cầu hai chiều:
  không teleport sau điểm xuất phát, không dùng nhịp hai. Đây là driver tự động
  gửi intent vào motor gốc; kiểm bàn phím riêng dùng Input System hiện hành.
-8/8 PlayMode (gồm5 ca Phase02B cũ),9/9 EditMode,16/16 Python đạt.
- Renderer Unity và nguồn:0 pixel RGBA sai khác cả4 frame nước của preview.
-16 mặt solid +5 upper edges khớp source trong0,01px;25 collider tổng cộng.
- Build lại byte-identical; GUID/meta và git diff --check đạt.

Nhà/cây không scale, không recolor; module gốc không sửa. Đất được ghép lại theo
cột72px, đáy giữ vị trí cũ. Thân đất overlap vẫn kín, nhân vật thấp hiển thị phía
trước; không hang, không DropThrough mới. H01 tham chiếu cao132px phía trên chân,
body collider129,6px; khoảng144px tại nhà thuốc vẫn đủ chứa cả hai.

Dải cầu–suối x3456..4176 giữ nguyên pixel ở cả4 frame. Nước vẫn có hạn chế
vào/ra do deck solid và bờ kín như bản trước; không được tính là đã khắc phục.

Mở `Map01HeightPreview.unity` bằng menu trong README để chơi thử. Bản cũ vẫn mở
được từ `Map01PhysicsReview.unity`. Chỉ sau khi được duyệt mới cập nhật chính thức.
