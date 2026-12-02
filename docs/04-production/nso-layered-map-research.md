# Nghiên cứu địa hình nhiều lớp của NSO

Cách dựng này có thể gọi là **tilemap 2D nhiều lớp với mặt đứng chồng tầng** (*layered tilemap with stacked walkable surfaces*). Mỗi đoạn có tọa độ X và cao độ Y riêng. Một cột X có thể chứa mặt mái, vài thềm và đáy suối. Mô hình *heightfield* chỉ giữ một độ cao mỗi X sẽ làm mất các tuyến dưới. Trong Arena, X56,5u có ba mặt đứng ở Y2,25u, 3,75u và 6u, đều kiểm được bằng ray hướng xuống theo từng cao độ.

## Đọc map gốc

| Map | Chi tiết nên lấy làm mẫu |
| --- | --- |
| [005 Rừng Trúc Utra](../../art-source/references/nso/maps/originals/005-rung-truc-utra.png) | Lớp trúc ở nền, thềm đất riêng và hốc lệch cao độ. |
| [027 Trường Haruna](../../art-source/references/nso/maps/originals/027-truong-haruna.png) | Cụm thác, rừng, kiến trúc và viền đá chung. Tạo khoảng trống để đọc rõ phần chuyển giữa các cụm. |
| [030 Suối Akagi](../../art-source/references/nso/maps/originals/030-suoi-akagi.png) | Ván mỏng treo bằng dây nối lên phía trên. Thành phần nhìn được dưới sàn giúp đọc đường đi. |
| [032 Làng Chài](../../art-source/references/nso/maps/originals/032-lang-chai.png) | Trụ kéo từ sàn xuống nước, đường trên/dưới và các mặt cầu song song. |
| [058 Sân Sau Đền Orochi](../../art-source/references/nso/maps/originals/058-san-sau-den-orochi.png) | Mái nhà, thềm và nền nước lồng nhau theo Y. Hàng quái trong bảng map của server có cùng X156 ở Y96 và Y264. |
| [135 Rừng Majo](../../art-source/references/nso/maps/originals/135-rung-majo.png) | Ô nước có thể cần tiếp nối trụ hoặc đất phía sau. Probe cũ đã sửa bốn ô trụ qua nước bằng atlas2 tile55. |

Server `TileMap.loadMap` đọc cờ theo atlas và ô. `T_TOP` đánh dấu mặt đứng. `T_LEFT` và `T_RIGHT` đánh dấu cạnh có thể chặn. `T_SOLIDGROUND` được dùng khi xác định vật liệu tiếp nối qua ô nước. Client `nameDQ` xử lý ô nước ở hai lượt vẽ. Nếu phía trên là đất, atlas1 vẽ đệm đất tile22 trước khi phủ sóng. Atlas2 giữ thân trụ tile55 và xử lý riêng vài đầu trụ ở mép nước. Có thể đọc lại các ca này và source map 058 bằng hai công cụ trong repo. [Bộ giải mã và vẽ map](../../art-source/references/nso/tools/map_reference.py) · [Lịch sử sửa chân cột ở Majo](../../art-source/maps/majo-probe/source.md) · [Dữ liệu ô 058](../../art-source/probes/combat-arena/map058.json)

## Dựng trong Unity

1. Giữ ma trận theo hàng/cột và gốc tọa độ. Với 058, ô gốc 24px và density3 thành cell0,75u ở PPU96. Đổi Y từ hướng xuống của NSO sang hướng lên của Unity. Nhóm các span `T_TOP` liền nhau theo **từng hàng**.
2. Bố trí nền cây hoặc đất phía xa, đất đỡ dưới nước, mặt đất/nhà/cầu, nhân vật và quái, rồi lớp sóng và vật che trước. Tách bụi trúc khỏi tán cây lớn theo cụm. Vẽ mỗi cây bằng chân, thân và một tán khép kín. Dùng một hàng đá viền ở chế độ toàn cảnh để thấy biên chung của các vùng. Camera chơi chỉ hiện nền đất.
3. Gắn mặt đứng và vách theo hợp đồng vật lý. Ở vùng thử 058, mặt đứng cho nhảy từ dưới lên và đáp từ trên, trong khi cạnh đất đã đặt giữ va chạm ngang. Vách của probe dùng collider mỏng chặn cả hai hướng tại mép được chọn. NSO gốc lọc hướng theo cờ. Cầu và sàn treo có thể thả xuống theo input riêng. Hình đất phía sau thềm có thể đi qua. Dùng màu, mép cỏ và bóng để người chơi phân biệt hình nền, mặt đứng và vách.
4. Vẽ **nước nông** sáng, phủ sóng trên đất tiếp nối. Đáy là mặt đứng thật, thể tích nước chỉ làm chậm. Thiết kế sông theo rãnh nông cùng tông đất bờ. Trong Arena, hai thác 058 đổ vào rãnh nông nguồn. Rãnh dưới cầu dùng lại sóng ấy, có đáy đất thật, trụ gỗ xuống đáy và hai bờ bằng mặt cầu.
5. Ghi từng bãi bằng tầng Y và khoảng đi X. Kiểm support cả ở hai đầu bãi. Xếp quái theo cùng tuyến để nhìn ra nhóm và cho thiên hướng lan chiêu, rồi thêm nhóm phụ ở thềm khác. Chạy thử nhảy lên, đáp xuống, chạm thành, đi xuống qua mép sàn, đi dưới cầu qua điểm thử và bắn qua một thềm.

Các lựa chọn trên mô tả vùng so sánh 058 trong Arena. Terrain production và tiêu chí đọc hình có tài liệu riêng. [Gameplay Runtime](../02-technical/gameplay-runtime.md#runtime) · [Terrain và biến thể tile](../03-art/art-and-visual-production.md#terrain-readability-và-tile-variants) · [Mẫu gameplay chuẩn](gameplay-template.md)
