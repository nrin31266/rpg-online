# Huyền Lộ — Tổng quan thiết kế

Huyền Lộ là RPG 2D online trên PC, phát triển bằng Unity. Người chơi bắt đầu với vai trò Tân Lữ, học Kiếm hoặc Cung, khám phá linh mạch, săn quái, nâng trang bị và tỷ thí cùng người chơi khác.

**Phạm vi:** bản sắc, trải nghiệm, nội dung của game đích và diễn tiến ba chương. [Kế hoạch triển khai](../04-production/roadmap.md) ghi phần đã làm và thứ tự triển khai; [Nhiệm vụ](quests-and-narrative.md) ghi chi tiết hành trình.

**Đọc nhanh:** [bản sắc](#vision) · [phạm vi](#phạm-vi-p0--p1--p2) · [ba chương](#chuong-truyen) · [chơi cùng nhau](#online-social) · [đề xuất về sau](#research-ideas).

<a id="vision"></a>

## Bản sắc và trải nghiệm

**Kiếm hiệp và tiên hiệp là hai trụ ngang hàng.** Thế giới cổ phong Á Đông lấy cảm hứng từ cảnh quan và văn hóa Việt Nam. Võ học và chuyện giang hồ gắn với tu luyện, linh mạch, linh thú và pháp ấn; bối cảnh không thuộc một triều đại lịch sử cụ thể.

Camera nhìn ngang trực giao 2D đã chốt. Hình ảnh dùng phong cách pixel mức 3, ghép các mảnh theo tư thế và vị trí tương đối; tỷ lệ nhân vật, cách vẽ và hướng nhìn xem [chuẩn mỹ thuật](../03-art/art-and-visual-production.md#approved-art-direction) và [góc nhìn](../03-art/art-and-visual-production.md#visual-perspective).

| Trụ cột | Trải nghiệm mong muốn |
| --- | --- |
| Chiến đấu có nhịp | Chọn mục tiêu rồi đánh đơn hoặc đánh lan. Lv 5 học chiêu đơn; Lv 10 có chiêu tiến cảnh tối đa 3 mục tiêu; Lv 17 mở đại chiêu. Cách chọn mục tiêu phụ theo [luật chiến đấu](combat-and-character.md#target-propagation). |
| Tự xây nhân vật | Tự phân bốn thuộc tính; có thể dồn điểm vào một thuộc tính mà không bị khóa tiến trình. Tẩy Mạch cho phép thử lại cách phân điểm. |
| Trang bị thể hiện tiến bộ | Đồ mới tăng chỉ số; vũ khí và bộ Giáp còn đổi hình nhân vật theo [quy tắc trang bị](../03-art/art-and-visual-production.md#character-visual-binding). |
| Hai phái có cách chơi riêng | Kiếm áp sát, Cung giữ khoảng cách; khác nhau về tầm đánh, cách đánh lan và khống chế. |
| Chơi online có ý nghĩa | Cùng săn quái/Boss, trò chuyện và thách đấu bằng các nhân vật thật trong cùng thế giới. |
| Hành trình có điểm kết | Lv 1 → 20, ba chương và chính tuyến hoàn chỉnh; sau đó tiếp tục săn đồ, luyện nhân vật và tỷ thí. |

**Vòng chơi:** nhận nhiệm vụ → chuẩn bị thức ăn và bình hồi phục → tới vùng đã mở → chiến đấu → nhặt đồ, nhận EXP → phân điểm và nâng trang bị → quay về NPC. Linh Biến, Boss và PvP xen giữa các chặng; thức ăn và túi đồ tạo lý do trở về làng.

Mục tiêu thời lượng tới Lv 20 là **2,5–4 giờ**, tính cả di chuyển, nhiệm vụ, mua bán và trở lại sau khi chết. Đây là mục tiêu cần kiểm bằng người chơi thật.

<a id="phạm-vi-p0--p1--p2"></a>

## Phạm vi phát triển

P0 là game đích đầy đủ. P1 chỉ xét sau khi phần cốt lõi ổn định; P2 là phần trau chuốt về sau.

| Hệ thống | P0 | P1 | P2 |
| --- | --- | --- | --- |
| Nhân vật và chiến đấu | Tân Lữ; Kiếm/Cung; bốn thuộc tính và Tẩy Mạch; mỗi phái 3 kỹ năng chủ động + 2 nội tại; bí kíp; đánh lan, Bỏng, Băng Hàn | Buff Chiến Ý/Thiên Nhãn chưa chốt phím; bảng đo DPS | Trau chuốt hình ảnh |
| Thế giới | Năm vùng săn quái; bảy loại quái/bảy bộ tư thế; biến thể Linh Biến; Boss có đòn cơ bản, ba kiểu tấn công và Cuồng Mạch | Linh Giáp/Vỡ Thế | Nguy hiểm môi trường, trau chuốt Boss |
| Trang bị và kinh tế | 18 dòng trang bị, 6 ô, 3 bậc; phẩm chất; giới hạn I +4 / II +6 / III +8; mua bán, đồ rơi, túi/kho; thức ăn, tử vong, chuyển giao cường hóa | Khóa đồ, Hồi Thành Phù; [Na Di Phù có thời hạn](items-and-economy.md#timed-fast-travel), còn hạn dùng không giới hạn; ưu tiên giao diện túi còn chờ chốt | Mua lại đồ, mở rộng túi |
| Truyện và giao diện | Q1–Q12, Q9 tùy chọn; ba bản tổng kết chương; điểm Hành Trình; điều khiển và HUD | Mũi tên dẫn nhiệm vụ, lịch sử chat | Trang trí bổ sung |
| Online và dữ liệu | Unity Dedicated + FishNet 4.7.5 (Tugboat UDP) + ASP.NET Core 8 + PostgreSQL 16; săn chung không cần tổ đội; chat/thông báo; quyền nhặt đồ chung; lưu tiến trình | Ẩn/hiện người quan sát; triển khai Internet công khai | Tối ưu thêm hiệu năng |

**Ngoài phạm vi:** bang hội, giao dịch giữa người chơi, thú nuôi, thú cưỡi, chế tạo, đấu giá, PK tự do; nhiều tiền tệ; cấp kỹ năng (Skill Rank); cường hóa quá trần từng bậc; Channel/Zone; chat toàn thế giới và hạ tầng MMO nhiều cụm máy chủ; nợ EXP; hút HP/MP; Decoy; ghép đá; Hương EXP; hệ kháng/yếu nguyên tố. Không có thuộc tính hay hiệu ứng ngẫu nhiên ngoài luật đã nêu.

Bản thử có thể làm từng phần, nhưng sản phẩm P0 vẫn phải có cả Kiếm/Cung và hệ online hoàn chỉnh. Phạm vi từng bản thử, phần hoãn và mốc kiểm nằm ở [kế hoạch triển khai](../04-production/roadmap.md#target-current-deferred). [Nguồn lực và lịch quản lý](../04-production/roadmap.md#management-window) do Roadmap quản lý.

<a id="chương-và-completion"></a>
<a id="chuong-truyen"></a>

## Ba chương và hoàn thành chính tuyến

| Chương | Dải cấp | Diễn tiến | Điều kiện tổng kết |
| --- | --- | --- | --- |
| I — Dấu Nứt Vân Khê | 1–7 | Học sinh tồn, cầm kiếm, dùng thuốc và rèn món đồ đầu tiên; nhận ra những dấu hiệu bất thường. | Q7 hoàn thành và Lv ≥ 7 |
| II — Theo Dấu Huyền Lộ | 8–17 | Lần theo trọc khí; Lv 12 luyện ở ngoại vi Xích Nham Cốc, Lv 15 điều tra sâu; phục hồi Huyền Môn. Chi tiết Q11 còn chờ chốt. | Q11 hoàn thành và Lv ≥ 17 |
| III — Cổ Ấn Thức Tỉnh | 18–20 khuyến nghị | Vào phế tích, giải thoát Thủ Vệ bị cuồng hóa và ổn định phong ấn. | Q12 hoàn thành và Lv 20 |

Khi hoàn thành Q12, hiển thị **CHƯƠNG III HOÀN THÀNH / CHÍNH TUYẾN ĐÃ HOÀN THÀNH**. Lâm Bá nói: “Tai ương tạm lắng. Đường phía trước còn dài.”

Người chơi tiếp tục săn Rare/Epic tại Cổ Ấn Cấm Địa, nâng đồ III lên +8, săn Linh Biến/Dư Ảnh, tỷ thí và thử cách phân điểm khác. Nội dung P1 chỉ xuất hiện sau khi được triển khai.

<a id="online-social"></a>

## Chơi cùng nhau và tỷ thí

Săn quái và Boss diễn ra trong thế giới chung cho nhiều người; PvP là trận 1v1 riêng. Nghiệm thu P0 cần **ít nhất hai Client đồng thời** kết nối cùng Dedicated và backend thật qua LAN. Đây là mức kiểm tối thiểu; số người máy chủ phục vụ được phải đo trước khi công bố, gồm thử 3–4+ người.

P0 chưa có hệ tổ đội: không tạo/mời nhóm, trưởng nhóm, kênh chat/thanh HP nhóm, thưởng EXP nhóm hoặc chia riêng đồ/nhiệm vụ theo thành viên. Mỗi nhân vật được xét đóng góp, độ đe dọa, tiến độ nhiệm vụ và quyền nhặt đồ riêng. “Cụm quái” chỉ mô tả bố trí bãi quái.

Đọc [kiến trúc máy chủ](../02-technical/gameplay-runtime.md#runtime), [phiên chơi và khôi phục](../02-technical/online-and-persistence.md#profile-authority), [phần thưởng săn quái](items-and-economy.md#farm-rewards) và [ghi nhận nhiệm vụ](quests-and-narrative.md#mob-identity-credit) khi cần triển khai.

<a id="research-ideas"></a>

## Đề xuất để xem xét sau P0

Các mục dưới là **P1 / PROPOSAL**, chưa duyệt triển khai và chưa tính vào cân bằng P0. Chúng không chặn việc làm phần cốt lõi.

| ID | Đề xuất | Thông số và việc còn cần chốt |
| --- | --- | --- |
| SCOPE-03 | Chiến Ý — Kiếm / Thiên Nhãn — Cung | Buff Lv 10, kéo dài 10 s, hồi chiêu 40 s, MP 15; phím còn OPEN. Chiến Ý tăng 15% ATK và 5% tốc chạy. Thiên Nhãn tăng 10 điểm % chí mạng và 15% tầm đánh; khác nội tại Linh Mục Lv 5. Cách nhận, cộng dồn và thông số cuối cần chốt nếu chọn P1. |
| SCOPE-04 | Linh Giáp / Vỡ Thế | Đề xuất lá chắn 1.000 và trạng thái choáng thế (Groggy). Chưa có luật phá khiên/khống chế P0; cần kiểm lại Boss, khối lượng công việc và cơ chế trước khi dùng. |

<a id="hệ-quả-phase-primaryaction--collection--restoration"></a>

## Những phần đang hoàn thiện thiết kế

- Điều khiển dùng [PrimaryAction và ActiveFocus](../02-technical/gameplay-runtime.md#active-focus): một thao tác chính theo đối tượng đang chọn; phím 1/2/3 chỉ chọn kỹ năng.
- Quái có [biến thể Linh tự nhiên và thông tin dân số map](world-and-content.md#linh-bien). Mỗi quái thường/Linh khi chết tạo [tối đa một kết quả đồ rơi thường](items-and-economy.md#regular-loot-outcome); vật phẩm nhiệm vụ cá nhân được xét riêng.
- [Q8/Q10](quests-and-narrative.md#quest-collection) yêu cầu thu thập vật phẩm, không đồng thời bắt đếm số quái hạ. [Q11](quests-and-narrative.md#q11-restoration) đi từ nguyên liệu → NPC phục hồi → đặt mảnh ở nhiều map; cấp mở, thứ tự, vị trí và điểm kết thúc còn OPEN. Mốc tổng kết Chương II Q11Completed + Lv 17 hiện vẫn giữ; không tự thêm điều kiện cấp để vào Cổ Ấn Cấm Địa.
- Đường EXP và phần thưởng hiện giữ nguyên để kiểm lại nhịp hành trình. Chia chồng, sắp xếp/gộp và hủy đồ đã có thiết kế, nhưng [thứ tự giao tính năng](../04-production/roadmap.md#map-info-work-package) còn chờ chốt.
