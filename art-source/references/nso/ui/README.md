# NSO — khảo sát giao diện và hiệu ứng nhỏ

Bộ tham khảo này giữ cách ghép và bố cục đọc được từ nguồn NSO local. **Đợt khảo sát đã kết thúc; giao diện Huyền Lộ chưa được duyệt bằng các ảnh này.** Bản phối tự nới cửa sổ, tăng ô đồ và đặt panel phải cho mọi màn đã bỏ.

Các màn dùng viewport **1920×1080**, tương ứng 640×360 pixel logic phóng nearest ×3. Cửa sổ bên trong giữ kích thước của nhánh nguồn: thường 175×200 hoặc 310×200; không kéo thành toàn màn. HUD giữ HP/MP phía trên và skill ngang theo phản hồi. Mỗi trạng thái có ảnh riêng, không ghép nhiều màn nhỏ trong một sheet.

Đây là bản dựng có giới hạn từ mã Java, **không phải ảnh chụp client PC 2.1.9 chạy thật**. Mảnh PC dùng riêng để đối chiếu. Vị trí actor, camera, tiền, số lượng và tiến độ là dữ liệu mẫu; không có thao tác hoặc giao dịch thật.

![Tổng quan](overview.png)

## Xem từng phần

| Phần | Ảnh | Phạm vi đã dựng |
| --- | --- | --- |
| HUD | [Trong trận](01-hud.png) | HP/MP/EXP, minimap, năm ô skill ngang và phần che hồi chiêu; không dựng pad di chuyển |
| Đồ | [Hành trang](02-inventory-equipment.png) · [Trang bị](02-equipped.png) | Ô 28 px, stack/selection; trang bị giữ ngoại lệ thông tin ở giữa. Hành trang có bất nhất nguồn bên dưới |
| NPC / quest | [Menu Tajima](03-npc-quests.png) · [Chính tuyến](03-quest-log.png) | NPC ghép đúng part SQL; thẻ ngang và danh sách tiến độ. Không ghép bubble với menu khi nguồn đã đóng bubble |
| Shop / rương | [Shop](04-shop-storage.png) · [Rương](04-storage.png) | Lưới trái và vùng thông tin phải của nhánh rộng |
| Thông tin món khác | [Bình MP](10-item-tooltip.png) · [Cơm nắm](10-food-details.png) | Đổi lựa chọn trong cùng shop; tên và mô tả SQL đổi theo template. Không bịa option instance |
| Kỹ năng / thuộc tính | [Kỹ năng](05-skills-attributes.png) · [Tiềm năng](05-attributes.png) | Mô tả skill bên dưới dải icon, danh sách điểm tiềm năng; không chuyển thành panel phải |
| Nâng cấp | [GIF](06-enhancement.gif) · [Hiện tại](06-enhancement.png) · [Xem trước](06-preview.png) | Viền hai ô, sao, thông tin món, 18 ô đá, chi phí và tỷ lệ theo bảng nguồn |
| Bản đồ | [Thế giới](07-map-destinations.png) · [Trong khu](07-local-map.png) | `wm` Java và ma trận 22 ghép `mini_2`; marker là mẫu. [Artwork PC nguyên ảnh](assets/pc3/wm.png) để đối chiếu riêng |
| Đăng nhập | [Ô nhập](08-login-characters.png) · [Ba card](08-character-select.png) | Input ghép `tf`; card 74×110, gap 25 của nhánh rộng; dùng chung rig mẫu |
| Menu / modal | [Thẻ menu](09-menu-settings.png) · [Số lượng](10-modals.png) · [Xác nhận](10-confirm.png) | Thẻ cuộn ngang; hộp/input theo công thức chiều rộng viewport. Lệnh auto trong ảnh thuộc bản mod |
| Chat / kiệt sức / loot | [Chat input](11-chat-zones.png) · [Menu kiệt sức](12-death-loot.png) · [Đồ rơi](12-ground-items.png) | Input dùng chung, ba lựa chọn kiệt sức; icon đồ neo giữa–đáy và mũi tên nền trong suốt |
| Mảnh để tra | [Kit PC mức 3](parts-pc3.png) · [8 NPC](catalog/npcs-01.png) · [25 item](catalog/items-01.png) · [5 trạng thái](catalog/statuses-01.png) · [Frame hiệu ứng nhỏ](13-weather-feedback.png) | Chỉ giữ mẫu đang dùng trong đợt này; tên catalog giữ nguyên nguồn để tra ID |

## Thông tin món và nâng cấp

Đồ đã cường hóa giữ viền chạy khi nằm trong [Hành trang](02-inventory-equipment.gif), [Rương](04-storage.gif) và [đang đeo](02-equipped.gif). Ba GIF dùng cùng fixture kiếm +2 đã khóa; cấp và trạng thái khóa gắn với từng instance, không suy từ icon. Source dùng chung hàm vẽ nền → viền → icon ở cả ba nơi; ô đang đeo chỉ thu nền vào một pixel, đường chạy vẫn cạnh 26 pixel logic. Đồ +0 không có vệt. Đây là hiệu ứng trên ô item; chưa mô phỏng aura quanh nhân vật.

[GIF nâng cấp](06-enhancement.gif) đổi lựa chọn giữa món **+2** và ô xem trước **+3**. Viền cường hóa chạy ngay trên cả hai ô. Mũi tên dùng texture `Small942` native1 **6×7** có alpha đúng, phóng nguyên ×3 và neo giữa theo phép chia nguyên của nguồn; bản có nền vuông được giữ lại làm dấu vết nguồn.

Panel phải có tên, sao cường hóa, khóa/chưa khóa, cấp yêu cầu, thuộc tính, chỉ số và mục **Kích ẩn**. [Cuộn món hiện tại](06-attributes.png) và [cuộn bản xem trước](06-preview-attributes.png) cho thấy phần dưới trong đúng vùng clip. Trang bị đang đeo dùng cùng nội dung, nhưng nguồn đặt panel dưới hình nhân vật: [đầu nội dung](02-equipped.png) / [cuộn xuống](02-equipped-scroll.png). Shop/bình thuốc/thức ăn cũng có trạng thái khóa, yêu cầu cấp và mô tả thay vì chỉ một tên món.

Tên template và chuỗi option lấy từ SQL; số option là **dữ liệu minh họa**, không phải món đồ thật đọc từ tài khoản. Preview áp dụng công thức clone của `AO`: từ +2 lên +3, option 8 tăng 10, option 10 tăng 5, option 21 tăng 150; option 0 giữ nguyên. Dòng tên có hậu tố ID của bản mod local. Chưa dựng toàn bộ nhóm option, giá shop, thời hạn hoặc nhánh dịch vụ khi không có fixture tương ứng.

| Đặt đá / số dư mẫu | Ảnh | Kết quả hiển thị theo nhánh thường của nguồn |
| --- | --- | --- |
| Chưa đặt đá | [0%](06-empty.png) | Tỷ lệ 0%; chi phí vẫn hiện theo cấp món |
| Ba đá cấp 1 | [2%](06-enhancement.png) | Tổng lực đá 3; `3 × 100 / 132` chia nguyên được 2% |
| Sáu đá cấp 3 | [Chạm trần](06-capped.png) | Tổng lực 96 → 72%, giới hạn tại 70% cho lần +2 → +3 |
| Cùng sáu đá, chỉ có 100 tiền | [Thiếu tiền](06-insufficient.png) | Dòng cần 3.960 yên chuyển đỏ; tỷ lệ vẫn 70% |

Bảng nâng cấp đi từ `GameData → Server → BE → BS`; mẫu dùng bảng cơ sở, không bật điều chỉnh tỷ lệ của cấu hình server hay chế độ tăng cường bằng lượng. Dòng 3.960 yên và 0 lượng giữ nhãn nguồn; client so chi phí với tổng xu+yên. Không diễn thử tiêu đá, RNG hoặc phản hồi máy chủ. Đây không phải luật nâng cấp của Huyền Lộ.

[GIF nền khóa / viền +0…+16](06-enhancement-tiers.gif) so hai trạng thái ở cùng kích thước ô. Ở +0…+3, nền chưa khóa là `#002f33`, nền khóa `#001919`; từ +4, màu nền theo cấp cường hóa đè lên cả hai. Màu, số vệt và sáu chấm trong mỗi vệt theo `BS`, không phải cấp yêu cầu của item. Bảng dùng lại một icon để so màu; từng món vẫn có giới hạn nâng cấp riêng — Bạch Hạc Kiếm cấp 10 trong nguồn chỉ tới +4.

## Thời tiết trên map

Chọn bốn map đại diện cho làng, rừng, sông băng và kiến trúc phủ tuyết. `nameDQ` gán đúng hiệu ứng cho các ID này; không đoán theo tên map.

| Map | Xem ảnh | Nhánh nguồn |
| --- | --- | --- |
| 22 — Làng Tone | [GIF lá bay](weather/022-leaves.gif) · [PNG](weather/022-leaves.png) | CN type 1, 10 lá; sheet 16×10, bốn frame |
| 33 — Rừng Moshio | [GIF lá trên rừng/cầu nước](weather/033-leaves.gif) · [PNG](weather/033-leaves.png) | Cùng type 1, xem độ rõ trên cây và nền nước |
| 39 — Sông băng Yamato | [GIF tuyết ngoài trời](weather/039-snow.gif) · [PNG](weather/039-snow.png) | CN type 3, nguồn khởi tạo 150–200 hạt; mẫu dùng 175 |
| 43 — Làng Echigo | [GIF tuyết trước mái nhà/cây lớn](weather/043-snow.gif) · [PNG](weather/043-snow.png) | Type 3; độ sâu chọn frame và ảnh hưởng chuyển động |

GIF dùng bước cập nhật `nameCN`: lá đổi frame và trôi/rơi; tuyết chọn frame theo độ sâu, rơi/trôi và tái sinh khi qua biên. Hạt tuyết độ sâu 0 không được vẽ. RNG có seed để dựng lại, không tái tạo lịch sử ngẫu nhiên của Java. Camera thế giới và cuộn AY cố định 0 trên crop nền mẫu; không kết luận về parallax khi camera di chuyển.

Nhịp mặc định trong local là 40 ms/tick, có thể đổi trong menu mod. GIF map lấy mỗi hai tick, dài 4,8 giây rồi phát lại đoạn; điểm nối không phải vòng lặp hạt tự nhiên. Mỗi GIF dùng palette 256 màu cố định để nền không nhấp nháy; PNG giữ đủ màu. Nền xa, nước động và runtime client chưa phục dựng. Không thêm mưa/sương tự chế.

### Những mảnh còn lại không phải thời tiết

[GIF đủ tám mẫu](13-weather-feedback.gif) đi cùng [strip nguyên frame](13-weather-feedback.png). Vòng nghỉ của CH chỉ để dễ quan sát một lần phát.

| Mảnh | Chỗ dùng trong nguồn | Cách chạy trong mẫu |
| --- | --- | --- |
| CN1 — lá | `DQ → CN`, map | Bốn frame; chu kỳ phụ thuộc hạt, cảnh map có cả chuyển động |
| CN3 — tuyết | `DQ → CN`, map | Ba hình là độ sâu, không chạy thành flipbook 0→1→2; xem chuyển động trong GIF map |
| CH0 — đốm sáng | `BK`, vệt theo trang bị/di chuyển | Caller cập nhật trước khi vẽ: thấy frame 1…5; một tick/hình |
| CH1 — lửa | `BK`, vệt theo trang bị/di chuyển | Frame 0…5, đổi mỗi hai tick, neo giữa–đáy |
| CH2/3/4/5 — g9/g10/g6/g99 | `BM`, đuôi đạn | Bốn frame, đổi mỗi hai tick; tạo ở vị trí đạn cũ với offset `(20,4)`, bỏ khi frame >3 |

Các CH trong GIF là mẫu sprite tách riêng, chưa ghép chuyển động actor hoặc đường đạn. Nhóm này không được đặt lên map rồi gọi là thời tiết.

## Những chỗ nguồn chưa khớp

**Chiều rộng thông tin Hành trang.** Phải đọc cả lệnh mở cửa sổ, cờ trạng thái và hàm vẽ. Mở thẳng Hành trang qua `P → W → b` đặt `g=true, t=3`; điều kiện `h()` giữ khung **175**. Sau đó `aG` tính vùng thông tin mặc định bằng `M−179`, tức **−4**. Điều kiện đã đối chiếu cả CFR và bytecode `javap`; chưa chạy client để biết biểu hiện thực tế. Vì vậy ảnh Hành trang không giả lập một panel phải hoạt động. Shop/rương/nâng cấp có đường mở rộng 310 để minh họa vùng phải. Trang bị `t=4` ghi đè sang vùng giữa rộng `M−67`, không cùng cách với shop. Đây là bất nhất của bản local, chưa kết luận NSO chính thức bị lỗi.

**Skill trên HUD.** Mẫu Lv90 dùng năm chiêu tấn công cùng phái Kiếm: Hiyoko/Jizokuzan/X Zangeki/Hihebun/Choukouhirenzo, template 1/3/5/7/9, đều type 1. Bộ icon trước bị trộn icon 601 (Amagedon, nội tại type 0) và 318 (Chiêu cơ bản phái 0). Đã bỏ cả hai khỏi thanh này. Màn Kỹ năng vẫn có thể liệt kê nội tại; danh sách học khác thanh chiêu được gán. `BS.a(ER)` loại type 0 khi gán nhanh.

**Mũi tên loot 988.** Small/3 và một số texture PC cùng tên có phần đỏ/vàng vuông ở góc. Biến thể PC `Small988`, path ID **9003**, kích thước **9×6**, có alpha trong suốt đúng hình mũi tên. Mẫu dùng biến thể này phóng nguyên ×3; không tẩy hoặc vẽ đè mảnh gốc. Hash bản lỗi và binding bản chọn nằm trong `manifest.findings`.

**Tuyết khi cuộn camera.** `CN` vẽ tuyết dựa trên `AY.var_int_a` (biến cuộn UI), nhưng bước wrap dùng `BS.var_int_h` (camera thế giới). Hai biến cố định 0 trong mẫu. Đây là bất nhất đọc từ Java local; chưa kiểm hành vi client hoặc bản PC.

**Sao cường hóa 625/635.** Các bản phóng lớn có nền xanh vuông. Mẫu dùng texture PC native1 path6287/12086, đều 7×7 có alpha đúng, phóng nearest ×3.

**Giày trỏ hình quyền trượng.** Item 39 “Giầy cấp 1 nam” trỏ icon 198; Small/1, Small/3 và JAR Big4 đều cho hình quyền trượng. Giữ asset cũ để tra, để trống ô giày; không đoán icon thay thế.

**Chuyển đến không chứng minh teleport.** Trong bản local, `DH → DQ → DR` tìm tuyến và lần lượt qua map/NPC/vật phẩm. Bản đồ thế giới còn dùng chiều cao `wm` để tính vị trí ngang; mẫu giữ quirk đó. Hai điểm này chưa xác minh trên bản PC. UI [Na Di Phù](../../../../docs/01-design/items-and-economy.md#timed-fast-travel) của Huyền Lộ vẫn là thiết kế riêng.

## Đủ đến đâu

Đã khảo sát tám nhóm chính cùng menu/cấu hình, input/xác nhận, chat/chọn khu, kiệt sức/loot, part NPC, item/trạng thái và hiệu ứng môi trường. Có 39 PNG và mười GIF gồm các view, catalog, tổng quan, thời tiết và mẫu cường hóa. Không coi con số này là toàn bộ màn/trạng thái của NSO.

- **Có ảnh:** các mục trong bảng trên. Các hiệu ứng nhỏ có strip frame và GIF; catalog NPC chỉ pose 0 và hai hướng, không phải đủ animation.
- **Mới đọc mã:** một số nhánh cấu hình, bubble, bảng khu/mức đông, thông báo, chờ/lỗi và phản hồi nhận/trả quest. Chưa dựng lại toàn bộ nhánh hoặc vòng đời online.
- **Không port vào game mình:** auto, tự sát, gia tộc, giao dịch, pet/thú cưỡi và các menu sự kiện NSO. Không tách thêm cả kho asset cho những mục này.
- **Thiết kế riêng của Huyền Lộ:** Journey, cược PvP, chuyển cường hóa, Na Di Phù và hợp nhất menu PC. Không bịa màn tương đương từ NSO để coi là đã có mẫu.

Nhân vật, skill, mob và map của các đợt trước vẫn ở [trang tham khảo chung](../README.md). Không xóa asset các đợt đó.

## Dùng cho Huyền Lộ

Yêu cầu bản PC là khung rộng, chọn món trong túi/rương/shop hoặc trang bị đang đeo thì xem panel thông tin liền bên phải; nâng cấp/chuyển cường hóa đổi thông tin theo ô được chọn. Đây là hướng UX của game mình, **không được sửa ảnh nguồn rồi gọi đó là bố cục NSO**. Chưa có bản thiết kế PC cuối cùng được duyệt trong phase này; xem [owner Art/UI](../../../../docs/03-art/art-and-visual-production.md#common-ui-kit-và-các-view).

Huyền Lộ giữ ba ô chiêu, sáu slot trang bị, Hành trang 60 ô/Rương 40 ô và Vàng. Năm skill, 16 slot, xu/yên/lượng, tên/phái/luật nâng cấp NSO trên ảnh là dữ liệu đối chiếu. Chọn/xem không tự dùng, đeo, bán hoặc tiêu đồ; kết quả online phải theo [kỹ thuật UI dùng chung](../../../../docs/02-technical/gameplay-runtime.md#shared-item-ui).

## Nguồn và phạm vi asset

[Manifest](manifest.json) giữ **92 record bằng chứng**: class và hash trong JAR, dòng decompile, đoạn mã ngắn, thông tin SQL/texture, lựa chọn nguồn và hash ảnh. Dựng lại không cần thư mục `research/`.

Bộ hiện có **133 asset records**: 40 PNG Java, 19 texture PC mức 3, bốn texture PC native1 (hai mũi tên, hai sao), 65 Small/3 và năm tham chiếu nhân vật/map đã có. Giữ nguyên **65 record cũ**; 68 record thêm phục vụ view/catalog hiện tại, trong đó ba record dùng lại map chứ không tạo raw mới. Giữ raw icon942 đã thay theo yêu cầu bảo toàn asset đợt trước. Đã khảo sát 43 NPC, 1.085 item và 46 trạng thái nhưng chỉ giữ 8/25/5 mẫu để xem. Không đưa cả thư viện mới vào Git.

JAR local ghi MIDlet 1.4.8, code login còn literal 1.8.0. PC ghi 2.1.9/Unity 2022.3.12f1; mới giải mã texture, chưa xác minh logic IL2CPP hoặc parity với Java. Vì vậy không gộp hai nguồn thành một client đã kiểm.

Artwork/font NSO là `borrowed-demo`, quyền phân phối chưa xác minh, theo [policy](../../../../docs/00-development/tooling-and-assets.md#demo-art-policy). Codex tách/ghép ngày 2026-11-08; chủ dự án review. Không AI generation, không tài khoản thật, không chỉnh nguồn local. Chưa nhập Unity hoặc nghiệm thu runtime.

## Dựng lại và kiểm

Cần Python 3, Pillow và DejaVu Sans tại đường dẫn font trong script. Không cần UnityPy/JAR/SQL/client để dựng lại từ repo:

```sh
python art-source/references/nso/tools/ui_reference.py
python art-source/references/nso/tools/ui_reference.py --verify
python -m unittest discover -s art-source/references/nso/tools -p test_ui_reference.py -v
python tools/check_doc_links.py
git diff --check
```

Verifier kiểm hash, kích thước/pixel, glyph, trích đoạn, dựng lại PNG và từng frame/thời lượng GIF sau lượng tử màu. Regression kiểm nhánh cửa sổ, selection/preview/clip, bảng đá–chi phí–trần tỷ lệ, nền khóa, viền cường hóa trong túi/rương/đang đeo và padding ô trang bị, alpha/neo mũi tên, slicing input, bản đồ con, chuyển động/vòng đời hiệu ứng và asset mới thực sự dùng. Đây là kiểm tooling/reference; chưa chứng minh tương tác PC, font ở độ phân giải đích, giao dịch online hoặc cảm giác thời tiết trong Unity.
