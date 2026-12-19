# Huyền Lộ — Combat & Character

**Demo offline.** Nút **Auto** đặt ở góc phải dưới ngay phía trên nút **Đánh [E]** để đồng bộ cụm thao tác chiến đấu; khi chưa bật sẽ mở Thiên Biến Lệnh, khi đang chạy sẽ chuyển sang nút **Dừng**. Chọn loài hoặc đánh tất cả mục tiêu thường trong bản đồ bằng chiêu đang chọn — **Auto không bao giờ nhắm vào Thủ lĩnh (Boss)** ngay cả khi chọn đánh tất cả hoặc đang đứng ở Cổ Ấn Cấm Địa. Nhân vật chuyển tới mặt đỡ cạnh mục tiêu, đánh, chờ đồ chạm đất và nhặt đồ của mình trong vòng 3,5 m trước khi đi tiếp (nhấn di chuyển/nhảy bằng tay sẽ nhường tạm thời rồi Auto chạy tiếp khi thả). Bật vòng kiểm tra trong Thiên Biến Lệnh. Mọi thao tác UI khác (mở túi, bảng đồ, đổi chiêu, bấm Đánh/Esc/số, v.v.) vẫn dùng bình thường và **không** cắt Auto; Auto chỉ dừng khi bấm nút Dừng, đổi bản đồ, kiệt sức hoặc vào Luận Võ Đài Q9 ([luật riêng](quests-and-narrative.md#q9-chi-tiet)). [T] vẫn là tự đánh áp sát thông thường.

Các số gắn BASELINE/TUNABLE là mốc thử, cần kiểm và hiệu chỉnh khi chơi thật.

**Cách chơi:** chọn kỹ năng rồi bấm thực hiện để ra một đòn. Sau nhập phái, chiến đấu bằng kỹ năng có tiêu hao Linh lực. [Trang bị và kinh tế](items-and-economy.md) giải thích thức ăn/bình hồi phục; [Thế giới](world-and-content.md) giải thích quái, Boss và địa hình.

**Phạm vi:** Thuộc tính, phái, kỹ năng, chọn mục tiêu, sát thương, trạng thái và luật PvP.

**Đọc nhanh:** [thuộc tính](#character-power) · [phái và kỹ năng](#class-combat) · [chọn mục tiêu](#focus-input) · [đánh lan](#target-propagation) · [di chuyển](#movement-direction).

Hiểu cách chơi từ các mục đầu; phần chọn mục tiêu và xử lý đòn dành cho thiết kế chi tiết/lập trình.

Luật liên quan tra ở [mục lục tài liệu](../README.md); kết quả kiểm ở [Kiểm thử và cân bằng](../04-production/playtest-and-balance.md), kế hoạch ở [Kế hoạch triển khai](../04-production/roadmap.md).

<a id="character-power"></a>

## Sức mạnh nhân vật và tiến trình

Nhân vật đạt tối đa **Lv 20**, nhận 5 điểm mỗi lần lên cấp, tổng cộng **95 điểm**.

- Lv 1 chưa có điểm phân bổ. Lv 2–4 tự cộng mỗi cấp +2 STR, +2 VIT, +1 INT, tổng 15 điểm.
- Khi lên Lv 5, nhận thêm 5 điểm và hoàn lại 15 điểm đã tự cộng: có **20 điểm chưa phân bổ**. Việc hoàn điểm chỉ xảy ra một lần.
- Nếu nhập phái muộn từ Lv 6+, vẫn giữ mọi điểm nhận thêm. Tổng điểm đã cộng và chưa cộng luôn bằng `5 × (L−1)`, không đặt lại thành 20.

Lv 1–2 học nói chuyện và di chuyển. Q3 trao Khuyết Nhận Kiếm để tập chiến đấu. Trước khi hoàn thành nhập phái ở Q6, kể cả đã qua Lv 5, nhân vật vẫn dùng đòn cơ bản Tân Lữ và chưa dùng vũ khí/kỹ năng của phái.

| Lv | EXP lên cấp | Tích lũy | Lv | EXP lên cấp | Tích lũy |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 100 | 0 | 11 | 2.200 | 6.900 |
| 2 | 150 | 100 | 12 | 2.700 | 9.100 |
| 3 | 220 | 250 | 13 | 3.300 | 11.800 |
| 4 | 320 | 470 | 14 | 4.000 | 15.100 |
| 5 | 450 | 790 | 15 | 4.800 | 19.100 |
| 6 | 620 | 1.240 | 16 | 5.700 | 23.900 |
| 7 | 830 | 1.860 | 17 | 6.700 | 29.600 |
| 8 | 1.080 | 2.690 | 18 | 7.800 | 36.300 |
| 9 | 1.380 | 3.770 | 19 | 9.000 | 44.100 |
| 10 | 1.750 | 5.150 | 20 | MAX | **53.100** |

Sau phần hướng dẫn, săn quái là nguồn EXP, Vàng, đá, trang bị và nguyên liệu chính. Nhiệm vụ dẫn đường, dạy cách chơi, kể chuyện và mở nội dung. EXP cơ bản theo cấp quái L là `round(10 + 2,5 × L + 0,12 × L²)`. Từ cấp nhân vật 7, nhân 4 EXP săn quái. Linh Biến nhân thêm 3. Nhân với tỉ lệ đóng góp rồi làm tròn xuống. Lệch trên 3 cấp, nhân vật đã cấp 20, Bù Nhìn và Boss cho 0 EXP từ công thức này. Vàng giữ nguyên. Xem [Nhiệm vụ](quests-and-narrative.md) để tra thưởng theo từng mốc.

Ở Lv 20, `CurrentEXP = 0`; không tích EXP ẩn hoặc lên Lv 21, nhưng vẫn nhận phần thưởng khác. Hồ sơ dựng sẵn dùng để trình diễn; `DebugExpMultiplier = 10` chỉ dành cho công cụ phát triển và phải về 1 trong bản phát hành/demo.

## Công thức chỉ số nhân vật — BASELINE / TUNABLE

`Nền theo level + Thuộc tính + Trang bị → stat trước nội tại → stat cuối`; không hệ số class ẩn. **HP nền Tân Lữ/Kiếm = 120 + 10 × (L−1); MP nền mọi phái = 60 + 4 × (L−1).** Với Cung, ghi `ClassChosenLevel = C` tại giao dịch nhập phái: **HP nền = 120 + 10 × (C−1) + 8 × (L−C)**, L ≥ C ≥ 5. Đây là BASELINE/TUNABLE, không khóa hệ số 8.

Cung tăng HP chậm hơn sau nhập phái, không mất HP nền ngay lúc chọn phái, kể cả nhập phái muộn; VIT vẫn +8 HP/điểm cho cả hai phái.

Khi C=5, HP nền Cung tại Lv 5/10/17/20 là 160/200/256/280. Công thức này hiển thị công khai trong bảng chỉ số, không phải hệ số ẩn. VIT/INT và gear tiếp tục tăng MaxHP/MaxMP. Rarity/enhance tính ở các mục liên quan trước khi cộng; nội tại nền tảng Lv 5 nhân stat sau tổng này đúng một lần (các mục liên quan). Giữ fractional values, UI mới làm tròn.

| Stat | Nền | Mỗi điểm thuộc tính |
| --- | --- | --- |
| HP | Tân Lữ/Kiếm: +10 mỗi cấp; Cung: +8 mỗi cấp từ `ClassChosenLevel` theo công thức trên (BASELINE/TUNABLE) | VIT +8 cho mọi phái |
| MP | 60 + 4 × (L−1) | INT +5 |
| ATK | 12 + 1,2 × (L−1) | STR +0,70 |
| DEF | 5 + 0,6 × (L−1) | VIT +0,10 |
| ACC | 60 + 4 × (L−1) | AGI +6 |
| EVA | 20 + 2 × (L−1) | AGI +6 |
| SkillDamageBonus | 1 | INT +0,35%, chỉ direct skill, không basic Tân Lữ / DoT |
| MoveSpeedMultiplier | 1 | AGI +0,05%; cộng thêm tốc chạy cố định từ Giáp (các mục liên quan) |

Bốn thuộc tính hiển thị: **Công Lực (STR), Sinh Lực (VIT), Linh Lực (INT), Thân Pháp (AGI)**. STR tăng sát thương trực tiếp; VIT tăng khả năng sống sót; INT tăng MP và sát thương kỹ năng; AGI tăng chính xác/né tránh, kèm một phần tốc chạy. CritChance nền **5% cho mọi class/Tân Lữ + gear**, CritMultiplier 1,5; nội tại không cộng Crit ngầm.

`EvadeChance = 0.02 + 0.43*EVADefender/(EVADefender+2.5*ACCAttacker)`, tiệm cận 45%. All-in không bị khóa progression, không cam kết DPS ngang nhau hoặc đứng chịu ba quái. Chưa cộng điểm tại Lv 5 vẫn làm được Q5 bằng Khuyết Nhận Kiếm; sau chọn class học S1; không còn class Normal Attack. Các mốc: nội tại nền tảng ở 5 → tiến cảnh ở 10 → nội tại tinh thông ở 13 → đại chiêu ở 17.

Bảng gear và ATK quái đã đối chiếu lại với HP/MP theo cấp; playable test vẫn quyết định balance.

**Khi MaxHP/MaxMP thay đổi** do gear/cộng hoặc tẩy điểm: giữ HP/MP hiện có rồi clamp không vượt Max mới; không tự hồi theo tỷ lệ, không revive qua equip/reset. Hồi đầy vẫn qua nghỉ/hồi sinh đã quy định.

Tẩy Mạch Phù mua tại Mộc An theo [giá/stock Items owner](items-and-economy.md#gear-economy); hoàn điểm về unspent, giữ class / level / gear / quest / learned skills. Ở Lv 2–4, hệ thống tự cộng `+2 STR / +2 VIT / +1 INT` mỗi cấp (từ Lv 5+ cấp `+5` điểm tự do mỗi cấp); **reset thuộc tính miễn phí một lần tại Lv 5** kích hoạt tự động đúng thời điểm xác nhận nhập phái (hoàn lại trọn `20` điểm tự do tại Lv 5 hoặc `5 × (L − 1)` nếu nhập phái muộn ở Lv 6+). Evidence profiles và sustain ở [Kiểm thử và cân bằng](../04-production/playtest-and-balance.md#character-evidence).

---

<a id="class-combat"></a>
<a id="combat-status"></a>

## Phái, kỹ năng và chiến đấu

| Giai đoạn | Combat action | Identity |
| --- | --- | --- |
| Tân Lữ, chưa chuyển class | Basic Khuyết Nhận Kiếm 1,00 × / CD 0,70 s / cận chiến 1,2 u; MP 0 | Onboarding Q3–Q5; giữ được ở Lv 5+ trước Q6 |
| Kiếm, sau chuyển class | S1 single → thêm S2 primary + lan → thêm S3 primary + lan/falloff; ba slot tích lũy | Áp sát, Bỏng; không Normal Attack thứ tư |
| Cung, sau chuyển class | S1 single → thêm S2 spread → thêm S3 primary/explosion | Tầm xa, Băng Hàn; không Normal Attack thứ tư |

**Nhập phái:** Phong Du hướng dẫn Kiếm, Diệp Lam hướng dẫn Cung tại Thanh Trúc Viện. Người chơi tự tháo Khuyết Nhận Kiếm vào túi trước khi xác nhận Q6; nếu túi đầy thì dọn chỗ hoặc cất kho.

Máy chủ kiểm nhân vật còn sống, đang rảnh, đúng bước/NPC/tầm tương tác, ô vũ khí trống và đủ chỗ nhận đồ. Chỉ sau đó mới ghi nhận phái và cấp vật phẩm cùng một giao dịch. Yêu cầu bị từ chối giữ nguyên phái, đồ và biên nhận; hệ thống không tự tháo, tiêu hủy hay thay kiếm.

Sau nhập phái, đòn cơ bản Tân Lữ được thay bằng kỹ năng của phái. Người chơi học S1 và mặc vũ khí theo Q6; chưa học thì chưa có đòn thay thế miễn MP. S1 được chọn mặc định khi học xong; học S2/S3 không tự thi triển hoặc đổi kỹ năng đang chọn.

Hướng nhịp chiến đấu: S1 nhanh, S2 gọn để dùng thường xuyên khi săn quái, S3 là đòn mạnh đặc trưng. Thời gian và chi phí MP trong bảng là **BASELINE/TUNABLE**, cần kiểm khi chơi thật.

Chọn S2 rồi bấm Execute nhiều lần là cách chơi hợp lệ; không mặc định S1 là Attack duy nhất. [Kiểm thử và cân bằng](../04-production/playtest-and-balance.md#current-balance-probe) giữ giả định, phép tính và mô phỏng mới.

Hỏa của Kiếm và Băng của Cung là phong vị kỹ năng qua VFX / Bỏng / Băng Hàn; không có hệ khắc nguyên tố hay bảng kháng riêng.

**Mỗi phái có ba kỹ năng chủ động và hai nội tại.** Học S2/S3 vẫn giữ các chiêu đã học; mỗi chiêu có SkillId và hồi chiêu riêng. Hai phái dùng tổng cộng sáu SkillId chủ động, sáu bí kíp và bốn ID nội tại; đòn Tân Lữ là một định nghĩa riêng.

Kỹ năng chủ động cần đủ cấp và đã học đúng bí kíp. Nội tại tự mở theo phái/cấp, kể cả nhập phái muộn; không cần sách, phím hoặc cờ lưu riêng. Bảng kỹ năng hiển thị tên, biểu tượng, mô tả và trạng thái khóa/mở. Không có Skill Rank hoặc điểm kỹ năng.

| Class / mốc | Nội tại và tooltip — BASELINE / TUNABLE | Cách thể hiện |
| --- | --- | --- |
| Kiếm / Lv 5 | **Kiếm Cốt:** sau cộng nền, điểm và trang bị, MaxHP ×1,10 và DEF ×1,08. | Icon khiên/kiếm; tooltip nêu rõ +10% Máu tối đa, +8% Phòng thủ |
| Kiếm / Lv 13 | **Kiếm Ý:** kỹ năng Kiếm gây **+12% sát thương trực tiếp** lên mục tiêu có tâm vùng trúng đòn cách vị trí ra đòn đã chụp ≤1,2 u. | Icon kiếm áp sát; từng mục tiêu xét riêng, không tăng đánh thường/Bỏng |
| Cung / Lv 5 | **Linh Mục:** sau cộng nền, điểm và trang bị, MaxMP ×1,10 và ACC ×1,08. **Không tăng tầm bắn.** | Icon mắt/tên; tooltip nêu rõ +10% Linh lực tối đa, +8% Chính xác |
| Cung / Lv 13 | **Xuyên Dương:** kỹ năng Cung gây **+12% sát thương trực tiếp** lên mục tiêu có tâm vùng trúng đòn cách điểm phóng đã chụp ≥4 u tại lúc trúng. | Icon tên xa; từng mục tiêu nổ xét riêng, không tăng đánh thường |

Nội tại hiện tên, icon, tooltip, trạng thái khóa/mở trong bảng kỹ năng; tự mở theo class + level, không sách/phím/rank/điểm. Kiếm Cốt/Linh Mục là bonus stat **hiển thị**, không class multiplier ẩn; tính lại sau equip/reset/level rồi clamp HP/MP hiện có theo các mục liên quan. Kiếm Ý/Xuyên Dương mirror cự ly gần/xa; chỉ áp trên hit trực tiếp của kỹ năng, một lần mỗi target, không thêm proc/combo/resource.

Bốn icon tái dùng motif của phái.

**Chiến Ý / Thiên Nhãn** vẫn là buff đề xuất P1, chưa khóa phím, xem [Game Design — candidates](game-design.md#research-ideas).

## Bí kíp — nhận và học

| Milestone | Kiếm / Cung | Cách nhận và học |
| --- | --- | --- |
| Q6 / Lv 5 | Thanh Phong Kiếm Phổ / Linh Vũ Cung Phổ | Staged grant sau class choice, trước cast objective; use unlock active nhập môn |
| Q8 reward | Phần Viêm Kiếm Phổ / Tam Tinh Cung Phổ | Completion reward Lv 8; use cần Lv 10 + đã học nhập môn, unlock S2 độc lập, giữ S1 |
| Q11 reward / Lv 17 | Thiên Cương Kiếm Quyết / Huyền Băng Tiễn Quyết | Completion reward + Rare weapon; use cần Lv 17 + nhập môn, unlock đại chiêu; không bắt buộc đã học tiến cảnh |

Bí kíp được cấp một lần theo đúng phái, mỗi chồng 1 cuốn và gắn với nhiệm vụ. Có thể cất trong rương của cùng nhân vật; muốn học phải đưa vào túi. Không bán, rơi hoặc giao dịch bí kíp.

Chỉ học khi còn sống (`!isDead`), đang rảnh và không có lệnh thi triển chờ. Máy chủ/session kiểm đủ 4 điều kiện trước khi tiêu sách: (1) đúng phái (`PlayerClass`), (2) đủ cấp yêu cầu của kỹ năng, (3) đã học chiêu nhập môn S1 nếu học S2 hoặc S3 (S3 không bắt buộc đã học S2), và (4) chưa mở khóa trước đó trong bitmask `SkillUnlockedMask`. Chỉ khi tất cả hợp lệ mới tiêu 1 cuốn bí kíp và ghi đã học theo `SkillId` trong cùng giao dịch. Yêu cầu gửi lại hoặc học chiêu đã biết bị từ chối mà không tiêu sách. **Bí kíp không có hồi chiêu**; cờ đã học và biên nhận cấp/học ngăn xử lý trùng.

Hồi chiêu thuộc kỹ năng, không thuộc cuốn sách hay vị trí ô chọn. Học chiêu mới hoặc đổi ô không đặt lại hồi chiêu cũ; đòn đang thực hiện giữ dữ liệu đã chụp lúc bắt đầu.

Chưa đủ Lv 10 thì giữ sách, hiển thị “Cần Lv 10” và không tiêu sách. Bí kíp được cấp theo nhiệm vụ, không phải vật phẩm săn rơi ngẫu nhiên. Túi đầy phải được kiểm trước khi cấp thưởng; Q6 có thể chờ nhận đồ nhưng không bị kẹt vĩnh viễn. Nội tại Lv 5/Lv 13 tự mở. Người chơi dùng sách trong túi, không cần thêm dịch vụ học ở NPC; giao diện ghi rõ điều kiện cấp, bí kíp và nhiệm vụ còn thiếu.

Lv 10 có book chưa học vẫn nhập môn, tiến cảnh feedback ngắn khi use. Manual là power item thật; collection chính tuyến cũng là item Inventory thật theo [Quest owner](quests-and-narrative.md#quest-collection).

## Bộ kỹ năng — BASELINE / TUNABLE

Tên hiển thị dưới đây dùng chung cho bảng kỹ năng, tooltip và VFX binding. Thanh Phong/Linh Vũ là S1 nhập môn, Phần Viêm/Tam Tinh là S2 tiến cảnh, Thiên Cương/Huyền Băng là S3 đại chiêu; giữ SkillId và toàn bộ cơ chế. Tên bí kíp theo danh mục phía trên; Phần Viêm Kiếm Phổ mở Phần Viêm Trảm. Tam Tinh là ba hit logic trong một lần nhả dây: chỉ một tên bay tới primary rồi hiện tia lan từ primary tới các mục tiêu nhận hit, không chia ba tên bay riêng; tên võ học không thêm hiệu ứng hoặc thực thể triệu hồi.

| Class / profile | Lv / manual | Primary / propagation | Power | Max | MP / CD | Status |
| --- | --- | --- | --- | ---: | --- | --- |
| Thanh Phong Trảm | 5 / Q6 | Cận chiến, một mục tiêu, 1,55 u | 1,20 × | 1 | 2 / 0,60 s | Không |
| Phần Viêm Trảm | 10 / Q8 | Primary cận chiến 1,7 u + secondary gần primary; bounds ở contract dưới | 1,35 × / mục tiêu | 3 | 3 / 0,60 s | Bỏng 4% |
| Thiên Cương Kiếm Khí | 17 / Q11 | Cận chiến: primary 1,85 u + secondary gần primary; primary-first falloff | 2,80 / 2,60 / 2,40 / 2,20 / 2,00 × | 5 | 16 / 0,90 s | Bỏng 70% |
| Linh Vũ Tiễn | 5 / Q6 | Một mục tiêu logic, 5,70 u; một tên hình ảnh | 1,15 × | 1 | 2 / 0,60 s | Không |
| Tam Tinh Tiễn | 10 / Q8 | Spread logic 5,40 u, ba hit | 0,70 / 0,60 / 0,50 × / tên | 3 hit indices; tối đa 3 target, cho phép trùng target | 3 / 0,60 s | Băng Hàn: 5% Normal / 3% Linh; 2% Boss / PvP |
| Huyền Băng Tiễn | 17 / Q11 | Mục tiêu chính 5,60 u + nổ quanh đích chính theo vùng lan của Arena | 2,80 × chính; 1,60 × phụ | 1 + 4 | 16 / 0,90 s | Băng Hàn: 55% Normal / 40% Linh; 100% Boss / PvP |

Tầm đánh trong skill profiles là tầm thực, không cộng thêm nội tại. Chốt2026-11-30: cả ba kỹ năng Kiếm đều áp sát; S3 không có primary range xa5,5u. Các kỹ năng lan theo vùng chung ở [quy tắc lan](#target-propagation). Cung dùng bán kính theo từng chiêu trong bảng, đối xứng lên/xuống, không thêm trần độ cao3u; vẫn bị tường solid chặn. Mặt nền one-way mỏng không chặn đường ngắm hai phía. Phần Viêm Trảm có cùng Bỏng 4% ở mọi level từ Lv 10; Thiên Cương Kiếm Khí dùng cùng effect với 70% chance. Nội tại Lv 13 chỉ nhân sát thương trực tiếp khi đúng cự ly. **Đã chốt tốc độ & hồi chiêu skill chính thức:** Tân Lữ `0,70 s`, S1 `0,60 s`, S2 `0,60 s`, S3 `0,90 s` (`SkillCooldown(0..6) = {0.7, 0.6, 0.6, 0.9, 0.6, 0.6, 0.9}`), dùng làm thông số thực thống nhất ở cả Sân Test lẫn Gameplay Mock/Offline.

<a id="focus-input"></a>

<a id="combatfocus-chọn-kỹ-năng-và-thực-thi"></a>

## Chọn mục tiêu và ra đòn

`CombatFocus` là mục tiêu chiến đấu đang theo dõi, có ba chế độ `NONE / AUTO / EXPLICIT`, độc lập với kỹ năng đang chọn. Tách ba vùng: `search envelope` (vùng tìm mục tiêu), `retention range` (vùng giữ mục tiêu) và `execution range` (tầm thực thi kỹ năng). Rời tầm thực thi không tự xóa focus còn hợp lệ trong vùng giữ. Bán kính, giới hạn dọc và chi tiết thứ tự là TUNABLE.

| Thao tác / trạng thái | Luật chọn và giữ mục tiêu |
| --- | --- |
| NONE + `PrimaryAction` (combat branch) | Xét kỹ năng đang chọn; ưu tiên mục tiêu cục bộ đánh được ngay, rồi mục tiêu tới được bằng tiếp cận ngang có giới hạn. Không quét toàn map hoặc chọn melee khác tầng không tới được. |
| AUTO | Giữ mục tiêu còn đánh hoặc tiếp cận được. Khi đích cũ rời vùng tìm của chiêu và có ứng viên khác, resolver chuyển AUTO lúc rảnh. Quái gần hơn không tự chiếm một đích còn dùng được. |
| Click quái | Ghim EXPLICIT đúng ID/đời quái đã chọn. Click lần nữa lên con đang ghim trả nó về AUTO. Click chỉ chọn mục tiêu. Xa, khác tầng hoặc bị địa hình chắn vẫn giữ focus trong retention range; Execute có thể từ chối nhưng không đổi đích. |
| Tab / Shift+Tab ngoài UI | Đổi EXPLICIT trong tập mục tiêu chiến đấu cục bộ (`local combat set`), không cycle toàn map. Nếu có đích khác đánh hoặc tiếp cận được, cycle trong tập dùng được. Khi không có, vẫn cho duyệt các đích cục bộ. Ưu tiên cùng mặt/vùng đi được và giữ thứ tự liên tiếp trong mỗi SpawnGroup. Thứ tự ổn định theo nhóm/mặt và ID, không sort lại theo nearest mỗi frame; chi tiết còn TUNABLE. |
| RETAIN | Giữ đúng ID, life/generation (đời instance) và MapId; range reject không đổi target để cứu cast. Returning target có thể còn focus; Execute có thể từ chối `TargetReturning` nếu policy bản thử không cho đánh trong Return. Quyền đánh chính xác còn OPEN/TUNABLE. |
| Player chết | **Không tự clear CombatFocus.** Hủy lệnh chờ, buffer và tiếp cận; khóa combat input. Nếu target còn sống, đúng đời/MapId và trong retention range, marker/HUD vẫn hiện current/max HP và cập nhật khi người khác đánh. |
| Target chết/despawn/đổi đời, MapId không hợp lệ, vượt retention, Esc clear hoặc chọn đích khác | Xóa hoặc thay focus theo thao tác. Quái hồi sinh tại cùng SpawnSlot không kế thừa focus đời cũ. Rời/chuyển map làm MapId cũ không hợp lệ. |

Trong Arena, mất đích EXPLICIT dừng tự đánh và bỏ ghim. Nếu nguyên nhân là ra quá 12u, chọn ngay ứng viên cục bộ dưới chế độ AUTO nếu có, kể cả ứng viên đã được dò trước đó. Việc chuyển focus không tạo đòn mới. Tự đánh tại chỗ lấy mục tiêu đang thực thi được, tự đánh tiếp cận cũng có thể xét đường ngang hợp lệ. Cả hai giữ đích EXPLICIT cho tới khi người chơi bỏ/chuyển ghim hoặc đích mất hợp lệ. Ghim không đi theo đời respawn.

**LOCKED cấu trúc input:** `1 / 2 / 3` chỉ chọn S1/S2/S3 đã mở; không cast, không tiếp cận, không tiêu MP, không bắt đầu CD. Tân Lữ chọn basic Khuyết Nhận Kiếm ở slot 1, slot 2/3 khóa. `PrimaryAction` là semantic action theo ActiveFocus; phím vật lý OPEN. Combat execution dùng skill đã chọn. Ví dụ `2 → Execute → Execute → Execute` là ba lần chủ động dùng S2.

Giữ Execute không RepeatOnHold; mỗi lần bấm vật lý tạo tối đa một execution intent. Chọn slot đã khóa không đổi selection hay action đã nhận.

**Chốt2026-11-30 — tự đánh bật riêng:** mặc định đánh tay như trên. Người chơi bật **Tại chỗ** để lặp kỹ năng đang chọn khi đủ điều kiện, không tự đi; **Tiếp cận** thêm tiếp cận ngang hữu hạn cùng nền. Mỗi lần là một intent mới qua cùng kiểm sống/đời/phái/cấp/MP/CD/lock/range/LoS, commit một lần. Không tự đổi skill để néCD, nhảy hay đổi tầng, chuyển map, nhặt đồ hoặc dùng bình. Đích EXPLICIT còn hợp lệ nhưng ngoài tầm thì chờ. Đích AUTO có thể chuyển sang ứng viên dùng được cho chế độ hiện tại.

Execute/Esc dừng tự đánh trước combat tiếp theo. Move/Jump, UI modal/DEV, mất focus ứng dụng, chết/reset/chuyển map hoặc thiếu MP dừng chế độ. Tiếp cận thất bại/timeout thì dừng, không retry vô hạn. Đổi skill áp cho lần tự đánh sau; running action giữ snapshot. Phím`T` và thanh ba chế độ là binding demo, chưa khóa physical keys production.

Chọn slot hợp lệ khác không sửa SkillId trong pending/buffer/action đang chạy; phải bấm Execute mới để thay intent chờ.

Execute chụp `SkillId` đang chọn và identity/life/MapId của target. Nếu không có primary hợp lệ thì không action, MP, CD hay movement. Kiểm primary từ vị trí tiếp cận dự kiến và origin thực trước commit; không thay focus bằng một victim tình cờ nằm dưới nét chém. Secondary không cứu một cast có primary invalid. RunningAction giữ snapshot riêng, không đọc selection thay đổi sau đó.

Ngoài tầm nhưng còn trong khoảng hỗ trợ và có đường ngang liên tục cùng cao độ: một lần Execute có thể tạo **PendingCast + bounded approach** (lệnh chờ và tự tiếp cận trong khoảng giới hạn). Đến tầm phải kiểm lại, thành công mới bắt đầu action/MP/CD và cast đúng một lần. Không bắt player đứng trong WalkRegion riêng của quái; phải kiểm đất đỡ trên toàn đoạn tới vị trí đủ tầm, LoS và chặn khe/vách/EdgeExit. Không tự nhảy, dash, tìm đường nhiều tầng, chạy qua bãi xa hoặc đổi đích. Chốt probe hiện hành: tối đa4u ngoài range của skill, timeout1,6s và hủy nếu0,35s không tiến triển0,05u; các số này TUNABLE, không là pathfinding đa tầng. Thiếu MP, skill khóa hoặc CD còn lâu bị từ chối trước tiếp cận; không chờ vô hạn để tự đánh.

<a id="pending-cast"></a>

| Điều kiện | Lệnh chờ / buffer / thực thi |
| --- | --- |
| Execute khi đang giữ phím ngang | Chụp các binding ngang đang giữ. Trong pending/buffer tạm bỏ trục cũ, kể cả ngược hướng; khi intent kết thúc trả quyền cho trục hiện còn giữ. |
| Thả hoặc giữ Execute | Thả không hủy pending một lần; giữ không sinh intent thứ hai. |
| KeyDown di chuyển mới, Jump, đổi/clear focus, mở UI/chat, Esc, chết hoặc chuyển map | Hủy pending/buffer/approach; không thay action đã bắt đầu. Action chưa resolve bị hủy bởi death/map/hard CC theo luật timeline. |
| Action lock hoặc CD sắp sẵn | Chỉ một `BufferedIntent` mới nhất; cửa sổ **0,18 s BASELINE/TUNABLE**. Cả lock và CD phải sẵn trong cửa sổ mới nhận; không tiếp cận khi lock chưa hết. Không FIFO hay hàng đợi dài. |
| Execute mới | Thay pending/buffer cũ bằng snapshot kỹ năng/target tại lần bấm mới; không chồng nhiều đường chạy. Select-only không tạo intent mới. |
| Blocked/không tiến triển/timeout/quá xa/đường cắt EdgeExit/target invalid | Hủy + lý do; không MP/CD, không retry vô hạn. Approach không kích hoạt EdgeExit. |
| Đến tầm | Kiểm target còn sống/đúng đời/cùng MapId và đáp ứng policy Return đang thử; player sống/không CC; skill đã học, vũ khí hợp lệ, đủ MP, CD sẵn, hết lock và primary range/eligibility ở vị trí thực. Fail trả reason, không cost. |
| Bắt đầu cast hợp lệ | Chụp stat nguồn/vị trí ra đòn/facing và commit MP/CD đúng một lần. Approach không miễn sát thương hoặc bảo đảm hit. Đổi slot không reset CD. |

<a id="escape-priority"></a>

Esc clear giữ None tới candidate event/press tiếp theo, không resolver chọn lại trong cùng Esc. Focus không persist trong checkpoint; resume cùng phiên revalidate identity/life/MapId/retention, mất phiên clear theo [Online](../02-technical/online-and-persistence.md#profile-authority).

**Esc, mỗi lần chỉ xử lý một tầng:** đóng/lùi modal hoặc chat → nếu đang tự đánh thì dừng → nếu đang pending/buffer thì hủy → nếu có focus thì clear → nếu không có gì thì no-op. Không rơi tiếp xuống thao tác gameplay trong cùng lần bấm.

**Chốt2026-11-30 về action lock:** đứng đất, từ accepted cast start tới hết common action lock khóa dịch ngang tức thì và giữ facing đã chụp; Move/Jump mới không đổi hoặc hủy action, không buffer Jump qua cuối lock. Hết lock trả lại trục đang giữ. Khóa này độc lập CD và độ dài pose/VFX. Trên không giữ quán tính ngang và trọng lực đang có, không nhận đổi hướng hoặc nhảy trong lock; không đóng băng actor trên trời. VFX dùng origin/facing của action, không mirror theo chạy sau đó. **Chốt2026-11-30:** Cung S2/S3 được bắn khi nhảy/rơi với cùng MP/CD/quy tắc tính HitMoment/lock và range/LoS từ action origin trên không; không chờ landing. Thiếu Fly riêng không được chặn Cung: dùng pose bắn trên không đã có, ghép VFX/projectile đúng skill. Arena cho thử cả ba chiêu Kiếm trên không. Kiếm S2 dùng Fly paint46 và kiếm gắn vào khớp tay. Kiếm S3 ghép động tác vung trên không từ Kiếm S1 vào hai nhịp vung S3 vì paint64 thiếu Fly. Sát thương thường phản hồi bằng flash/chữ/impact và Hit pose ngắn khi không đang action; không tạo gameplay Hurt/stun hoặc ngắt/reset action. **Quyết định nhóm trưởng2026-11-12:** quái thường nhận landed hit có cú lùi nhỏ theo hướng đánh như NSO, do authority xử lý và chặn trong WalkRegion; không áp đẩy lùi này lên player, Boss hoặc Huyền Nhãn Phong đang bay. Baseline sân thử là6px gốc=18px density3=0,1875u trong0,10s, ưu tiên dịch lùi thay bước tuần/đuổi trong cửa ngắn đó; AI vẫn xét đòn, clock windup/hit/recovery/interval giữ nguyên. Không stack quãng lùi qua nhiều hit: mỗi landed hit chỉ refresh một cú hữu hạn; Evade không giật/văng máu. [Art hit](../03-art/art-and-visual-production.md#mob-nhận-damage-khi-đang-action) giữ hình/pose; exact force/timing tiếp tục playtest. Thứ tự ưu tiên là trạng thái kết thúc/tử vong → khống chế cứng đúng loại mục tiêu → action chưa giải quyết. P0 không cho nhảy/dash để hủy đoạn hồi động tác.

Player chỉ có **một ActiveFocus actionable**. Khi focus là Enemy/PvP, CombatFocus cung cấp machinery trên; non-combat selection thay combat selection và hủy pending/buffer/approach, không sửa RunningAction đã accepted. PrimaryAction chỉ dispatch một typed intent theo snapshot; item thất bại không cast fallback cùng press.

Universal resolver/item/NPC/modal semantics do [Runtime](../02-technical/gameplay-runtime.md#active-focus) sở hữu; combat owner giữ range, PendingCast và target propagation.

**Ba hit Cung:** snapshot A/B/C, A/B/A hoặc A/A/A tại start; resolve cả ba cùng clock +0,12 s, giữ power theo index. Invalid target làm mất index đó, không chuyển target/chia power. Mỗi logical hit có Evade/Crit roll, status tối đa một application/unique landed target/cast kể cả proc fail cache. Huyền Băng Tiễn primary hợp lệ tại resolve tạo tâm nổ ở primary position kể cả primary Evade; invalid primary không nổ; secondary roll riêng, primary không nhận explosion lần hai.

Primary/secondary ordering và eligibility theo contract propagation dưới đây; hình chém không chọn victim.

<a id="target-propagation"></a>

<a id="target-based-combat-acquisition-propagation-và-presentation"></a>

<a id="target-based-chiến-đấu-acquisition-propagation-và-presentation"></a>

## Chọn mục tiêu chính, đánh lan và hiển thị

**LOCKED direction theo chỉ đạo recovery hiện tại:** player chọn primary, Game Server validate và giải quyết kết quả theo clock; skill có thể lan tới secondary gần primary. Secondary sau primary hoặc khác cao độ được xét nếu đáp ứng bounds; không cần nằm dưới nét chém. Không collider vũ khí/VFX, PlatformID hoặc SpawnGroup gate damage.

Ba việc tách nhau: **A acquisition** giữ CombatFocus/PendingCast; **B propagation** chọn actual targets bằng policy của skill; **C presentation** vẽ pose/main VFX/impact/status theo kết quả. Target-based không đồng nghĩa chỉ single-target.

Primary phải sống, attackable, đúng ID/life/generation và cùng action MapId ở start. Tại resolve, kiểm lại identity, range từ immutable action origin và eligibility; chuyển động caster không kéo dài range. Auto-face hướng primary tại accepted start là **engineering recommendation BASELINE**, không focus-only auto-face, không xoay action giữa release.

Primary front/vertical và occlusion policy chính xác còn OPEN: thử profiles dưới; không ép player canh collider của nét chém. Author combat origin và hurtbox center riêng khỏi sprite bounds; originY+0,8 u và passive distances đang dùng giữ nguyên để đối chiếu, không scale range theo Linh/Boss/VFX.

**Kiếm S2/S3 — engineering recommendation BASELINE cho executor:** pin primary identity lúc start; tại HitMoment primary còn eligible thì chụp tập secondary một lần quanh **vị trí primary tại resolve**, loại primary, dùng target IDs/lives duy nhất, sameMap/alive/attackable/bounds/occlusion. Không lọc loại mob, group hoặc tầng.

Primary index0; secondary sort theo khoảng cách bình phương tới primary rồi stable instanceId/generation. S3 power giảm theo indices 0..4 trong bảng skill; primary Evade vẫn giữ index0, secondary roll riêng và không dồn power lên index khác. S2 mọi target dùng cùng power. Resolve set trước khi apply damage, không refill cap sau một hit giết target.

Primary chết/despawn/đổi life/map hoặc ra khỏi eligibility trước HitMoment: S1 mất hit; Kiếm S2/S3 không lan; Hàn không nổ. Không retarget, không refund MP/CD đã commit. Primary **Evade vẫn là target hợp lệ**, Kiếm S2/S3 vẫn lan, Hàn vẫn nổ; status chỉ roll ở landed targets. Secondary invalid không nhận hit/status, không replacement giữa lượt resolve.

Đây là lựa chọn executor đề nghị mới cho Kiếm, không claim Git chứng minh đã duyệt trước đây.

**Cung S2 giữ batch policy riêng:** start snapshot A=primary; chọn tối đa hai secondary trong vùng lan chung, ưu tiên gần A rồi stable ID. Arena kiểm vùng lan và LoS A→B/C lúc chọn và lúc resolve. Có ≥3 targets → ABC; hai → ABA; một → AAA. Ba indices giữ power và resolve cùng HitMoment. Mỗi index kiểm lại identity/life/MapId và tầm của vai trò primary hoặc secondary tại resolve. Đường lan dùng tâm A hoặc tọa độ chụp lúc cast nếu A đã mất life. Invalid chỉ mất index đó, không reacquire/redivide power.

A chết không tự hủy B/C hợp lệ; các indices tham chiếu A bị bỏ. Status cache cả fail trên unique landed target, không reroll A/A/A. Tia chỉ biểu diễn các hit đã giải quyết.

**Huyền Băng Tiễn giữ primary/explosion:** primary valid tại HitMoment xác định tâm nổ ở primary position, kể cả primary Evade; primary không nhận secondary hit lần hai. Dùng vùng lan chung của Arena tại HitMoment, tối đa bốn secondary duy nhất, ưu tiên khoảng cách tới primary rồi stable ID. Không snapshot secondary trước tâm nổ; mỗi target có Evade/Crit/status riêng.

Target chết sau một kết quả đã resolve không làm kết quả ấy biến mất.

<a id="propagation-probes"></a>

<a id="bounds-và-policy-còn-openprobe--có-cấu-hình-thử-cụ-thể"></a>

### Giới hạn chọn mục tiêu còn cần thử

Các range primary trong bảng skill **giữ nguyên**. Bảng này chỉ là cấu hình thử cần log revision; chưa số gameplay đã LOCKED. Không dựng AoE toàn map hoặc nhập nhằng primary range với splash extent. Chưa có bằng chứng runtime để chọn mức dọc/rộng cuối; canonical cho phép coding micro-slice với profiles test, chưa cho nghiệm thu balance.

#### Primary range/vertical

- **Trạng thái hiện hành:** Current primary ranges giữ; vertical tolerance chưa khóa, cần probe độc lập
- **Cách thử đề xuất:** Đo từ tâm logic lúc tung chiêu tới tâm logic mục tiêu. Kiếm giới hạn chênh cao 1u. Cung dùng bán kính của từng chiêu trong bảng.
- **Điều kiện lựa chọn:** Biên range/vertical, cùng vị trí đổi sprite size, target trên tầng; không hidden target-size buff. Nếu closest hurtbox-point tốt hơn center, trình riêng thay vì silently đổi metric

#### Vùng lan Kiếm và Cung

Arena thử chung ellipse theo tâm logic của đích chính cho Kiếm S2/S3 và Cung S2/S3. Bán trục ngang **3,35u** và dọc **1,35u**. Secondary cần nằm trong ellipse, trong tầm chiêu gốc cộng **2,15u** tính từ vị trí tung chiêu và có LoS từ đích chính. Sàn one-way mỏng vẫn cho phép đường ngắm. Bốn chiêu giữ cách chụp ứng viên, số hit, cap và power riêng như trên. Các kích thước này là thông số sân thử.

#### Behind-player secondary

- **Trạng thái hiện hành:** Behind-player secondary chưa duyệt; kiểm front-filter với vùng lan chung
- **Cách thử đề xuất:** Arena thử cho lan ra sau nếu đích phụ đủ điều kiện. Primary quyết định facing khi bắt đầu. Query bị giới hạn proximity + caster envelope
- **Điều kiện lựa chọn:** Đặt secondary trước/sau player sát biên; đo readability/aggro. Quyết policy cuối sau probe, không giả đã khóa 360°

#### SolidWall/one-way

- **Chốt2026-11-13:** tường địa hình chặn đòn cả player lẫn quái ở start và resolve; không dùng đòn xuyên vách để bù đường đi sai. Probe Kiếm Tân Lữ và quái áp chung kiểm tường. Geometry chi tiết cho one-way và lan truyền S2/S3 còn PROTOTYPE; lựa chọn A/B dưới đây chỉ áp phần chưa chốt đó.
- **Cách thử đề xuất:** Recommendation B: SolidWall cản origin→primary và primary→secondary; Spread kiểm origin→từng batch target. A bỏ LoS là control. One-way mỏng không chặn B; full geometry LoS DROP P0
- **Điều kiện lựa chọn:** Cùng centers, cùng skill qua tường dày/sàn mỏng/hốc; record mode. Không tự dùng SurfaceId để thay ray/query

#### Ordering/ties

- **Trạng thái hiện hành:** Ordering/ties chưa được khóa
- **Cách thử đề xuất:** Primary index0; distance-to-primary/ID cho Kiếm/Huyền Băng Tiễn; Bow snapshot order giữ immutable. Metric/ties deterministic trong session
- **Điều kiện lựa chọn:** Focus giữa cụm, targets đổi vị trí trước resolve, ties/invalid/Evade; peer clients thấy cùng powers/indices

Bounds là logical eligibility, không collider damage chạy theo animation. Melee **của mob** và telegraph đất **của Boss** vẫn kiểm front/vùng nhận đòn/vị trí tại HitMoment để player né; correction player target propagation không biến các đòn đó thành guaranteed hit. Ranged mob visual-only giữ nguyên. Return targetability và nghiệm thu Kiếm S3 trên không cho production còn OPEN tại owners, không mặc định thêm immune hoặc movement lock.

## Sát thương, nhịp đòn và trạng thái

Chụp ATK, bonus kỹ năng từ INT, ACC, Crit và nội tại của nguồn tại lúc bắt đầu cast; xét DEF/EVA và vị trí/vùng nhận đòn của mục tiêu tại lúc trúng. Đổi đồ hoặc lên cấp giữa action không sửa sát thương của action đã phát.

Basic Tân Lữ raw = FinalATK × power; skill raw = FinalATK × power × SkillDamageBonus và bonus nội tại có điều kiện. Trong match PvP, nhân raw theo các mục liên quan trước DEF/Crit/random; PvE không dùng hệ số đó. Game Server validate → Evade → Crit → DEF / random → HP: `Damage=max(1,round(Raw*100/(100+TargetDEF)*Random(0.95,1.05)*CritMultiplier))`; miss 0 / NÉ. `round(x)=floor(x+0.5)` cho x ≥ 0.

ActualHpLost = min(calculatedDamage, remainingHP) vào threat / contribution, không overkill.

Một action lock chung; CD / MP commit tại cast start, basic Tân Lữ cũng có CD riêng. Các mốc tính từ cast start — BASELINE / TUNABLE:

| Action | Logical resolve | Action lock |
| --- | --- | --- |
| Basic Tân Lữ | +0,10 s | 0,32 s |
| Thanh Phong Trảm | +0,12 s | 0,30 s |
| Linh Vũ Tiễn | +0,04 s + bay 3–7 tick | 0,30 s |
| Phần Viêm Trảm | +0,14 s | 0,30 s |
| Tam Tinh Tiễn | Ba hit cùng +0,04 s + bay 3–7 tick | 0,34 s |
| Thiên Cương Kiếm Khí | +0,16 s | 0,40 s |
| Huyền Băng Tiễn | +0,12 s + bay 3–8 tick | 0,40 s |

Nhịp Cung hiện hành trong Arena lấy khoảng cách từ origin đến primary khi chấp nhận cast. Một tick là1/30s. Session chụp thời điểm trúng, giữ trong common action lock và kiểm đích theo hợp đồng resolve. VFX dùng cùng mốc hit để hiện mũi tên chậm dần gần đích.

Chỉ số/nội tại nguồn và điểm ra đòn được chụp lúc bắt đầu; DEF/EVA/vị trí mục tiêu kiểm tại resolve. Người ra đòn di chuyển sau đó không dời gốc hoặc kéo dài tầm. Chết, chuyển map hoặc khống chế cứng đúng loại hủy action chưa resolve, không hoàn chi phí; kết quả đã resolve không bị hình ảnh sửa. AnimationEvent chỉ trình diễn, không lên lịch sát thương.

ART-01 kiểm visual timing; các mô hình rotation cũ cần chạy lại theo [Nhân vật và chiến đấu](#design-lock-rationale).

**Status application:** Bỏng và Băng Hàn mỗi loại có tối đa một roll theo `(actionId,actualTargetId,effectId)` tại landed hit đầu tiên; cache cả fail, không reroll trên A/A/A. **Băng Hàn là một application**, chọn kết quả theo loại target trước roll; không roll Làm Chậm và Đóng Băng độc lập.

Primary và mọi secondary landed còn sống đều roll riêng cùng chance theo category; không chỉ primary. Evade không roll, hit giết target không gắn status lên xác. Chốt2026-11-30 tăng nhẹ chance Đóng Băng của normal/Linh trong bảng kỹ năng; chance Slow Boss/PvP, duration và miễn băng sau thaw giữ nguyên.

| Effect / target | Lifecycle — BASELINE / TUNABLE |
| --- | --- |
| Bỏng / quái thường, Linh Biến, Boss | 6 s, tick mỗi 1 s; raw/tick = 0,06 × ATK nguồn đã chụp, qua DEF hiện tại; không Crit / random / INT. Một Bỏng/target. Proc lại thay source/ATK snapshot, refresh **về đủ 6 s từ lúc proc**, giữ nhịp tick hiện có; không cộng dồn sát thương hoặc kéo duration bằng phép cộng. PvP immune. |
| Băng Hàn / quái thường | Chỉ **Đóng Băng 1,5 s**: Tam Tinh Tiễn 5%, Huyền Băng Tiễn 55%. Không Làm Chậm. |
| Băng Hàn / Linh Biến | Chỉ **Đóng Băng 1,5 s**: Tam Tinh Tiễn 3%, Huyền Băng Tiễn 40%. Khác quái thường ở chance, không ở duration. |
| Băng Hàn / Boss | Chỉ **Làm Chậm 3 s**: tốc chạy khi đổi vị trí ×0,85; **đồng hồ chờ action kế tiếp chạy ở 75% tốc độ**. Tam Tinh Tiễn 2%, Huyền Băng Tiễn 100%. Không Đóng Băng. |
| Băng Hàn / người chơi PvP | Chỉ **Làm Chậm 1,5 s**: MoveSpeed ×0,75. Tam Tinh Tiễn 2%, Huyền Băng Tiễn 100%; không ảnh hưởng tốc đánh, hồi chiêu, animation hoặc action đang cast. Không Đóng Băng. |

Đang Đóng Băng không roll/apply Băng Hàn; tan băng được miễn Đóng Băng **3 s trên cùng target**, N Cung cùng dùng một deadline, không chain-freeze. Đóng Băng khóa di chuyển/AI đánh và hủy windup/hit/spawn chưa giải quyết; visual đã phát không sinh hit sau cancel, target không nhận thêm damage. Boss/người chơi không Đóng Băng. Làm Chậm chỉ refresh deadline về `now + duration`, không stack magnitude.

Boss còn 1,5 s chờ action thì debuff **không reset về full CD**: chỉ giảm tốc đếm phần thời gian còn lại; hết debuff đếm lại 100%. Action/telegraph/projectile **đã bắt đầu** giữ nguyên mốc và tốc độ. Cuồng Mạch đổi future base cadence, Băng Hàn chỉ tác động đồng hồ chờ sau khi đã chọn cadence đó; nhiều Cung không nhân nhiều lớp slow. Một target chỉ dùng đúng effect của category.

Nhiều Kiếm cùng đánh chỉ refresh một Bỏng trên target: tick đầu không bị đẩy lùi mãi, source/ATK snapshot/expiry thay khi proc, tick đúng expiry trước remove. Đòn trực tiếp của Kiếm Ý chỉ nhận +12% nếu đúng khoảng cách từ action origin; Xuyên Dương dùng immutable action origin và actual target position tại logical resolve. Hai nội tại tinh thông không đổi status chance/magnitude.

DoT credit source thực; source chết không xóa Bỏng đã áp. Eligibility tại death theo các mục liên quan; không active Buff P0.

Player–Monster không gây sát thương khi chạm hoặc chặn thân; Monster–Monster không xô đẩy. Chỉ dùng điều chỉnh tách nhẹ để hình dễ đọc khi cần, không đội hình runtime hoặc stun. Cú lùi do landed hit lên quái thường theo quyết định ở trên là cơ chế riêng, không body collision. Gốc đòn cận chiến ở originY + 0,8 u; vùng trúng theo chiều dọc kiểm tại PHY-01.

---

HP ≤ 0: khóa movement, attack, skill, pickup; camera / death anchor tại MapId, không auto-respawn. [Player pop/fall → shadow](../03-art/art-and-visual-production.md#player-shadow-death) chỉ là presentation theo authority, không knockback gameplay; mob death giữ nguyên. Về Vân Khê Thôn miễn phí full HP / MP hoặc tiêu phù hồi tại chỗ. Consequence phù / run-back; không EXP debt / mất gear / Vàng. Relog không được hồi sinh miễn phí; checkpoint/recovery thuộc [Online & Persistence](../02-technical/online-and-persistence.md#profile-authority).

Corpse eligibility/loot thuộc [Trang bị và kinh tế](items-and-economy.md#farm-rewards); khôi phục mất phiên, Food/status/CD và SafeAnchor thuộc [Online & Persistence](../02-technical/online-and-persistence.md#profile-authority). Death không tự hủy focus còn hợp lệ.

> **Đọc sâu:** [Playtest & Balance — Food / MP sustain](../04-production/playtest-and-balance.md#combat-analysis)

Trong 10 giây chuẩn bị ở Luận Võ Đài, hai người được chạy và nhảy tự do. Thanh máu đối thủ hiện trên đầu và trong khung mục tiêu. Chưa thể đánh, dùng bình hay đầu hàng.

**Trong trận:** Bắt đầu Active sau khi đếm ngược hoàn tất; đồng hồ **120 s** tính từ đó. Vào Luận Võ Đài đầy HP/MP; Food đang có hiệu lực **tiếp tục tick và hết hạn bình thường**, không tạm dừng. HP Potion và MP Potion dùng được theo đúng cooldown riêng hiện hành và phải có bình thật trong túi; mỗi người tối đa **3 lần HP + 3 lần MP / MatchId**. Dùng quá quota hoặc không đủ điều kiện bị từ chối **không tiêu item**. Mỗi lần hợp lệ tiêu đúng một bình. **Cấm Hồi Sinh Phù**. `PvPDamageMultiplier = 0,20` BASELINE/TUNABLE áp lên raw trước DEF/Crit/random, không tác động PvE; Bỏng miễn nhiễm, Băng Hàn chỉ Làm Chậm. HP = 0 là PvPDefeated, không phải chết PvE; không mất gear/EXP ngoài tiền cược đã tạm giữ.

<a id="ux-art"></a>

## Trải nghiệm, điều khiển và hình ảnh

Luồng màn hình P0: Boot/Main Menu → Login tài khoản được cấp → chọn nhân vật → overlay kết nối → map/điểm khôi phục hợp lệ. Nhân vật mới bắt đầu ở Vân Khê Thôn. Không có Register cho player; không cần Loading Scene riêng.

**LOCKED (Desktop / Template chuẩn 2026-12):** Trên PC (`Assets/Gameplay/`), Move dùng `←/→` hoặc `A/D`, Jump 2 nhịp dùng `↑/W/Space`, lặn nhanh đáy nước dùng `↓/S`. `F/B` mở nhanh Hành trang – Nhân vật. Phím kỹ năng là `3/4/5`, hồi phục/thức ăn là `6/7/R`, đổi mục tiêu là `T`/`Shift+T`. Text input/modal giữ focus, không để movement/combat lọt qua.

Toàn bộ vòng chơi/menu P0 dùng được bằng bàn phím, chuột là cách bổ sung.

| Binding / trạng thái | Semantic action | Hành vi |
| --- | --- | --- |
| `← / →` (`A / D`) | Move | Đi ngang thủ công; mặt nước giữ nguyên tốc, đáy nước giảm tốc theo mặt đứng |
| `↑ / W / Space` | Jump | Nhảy 2 nhịp theo trạng thái; nhấn ngắn nhảy 1, giữ hoặc bấm lại để nối nhịp 2 |
| `↓ / S` | WaterSink | Khi đang đi trên mặt nước cho phép chìm nhanh xuống đáy |
| `3 / 4 / 5` | SelectSkillSlot1 / 2 / 3 | Chọn và kích hoạt kỹ năng theo phái; không lẫn phím UI |
| `E / Enter` | PrimaryAction | Trong world ưu tiên tương tác NPC đang focus; nếu focus quái thì đánh skill đang chọn. Bên trong modal `E` không lỡ tay submit |
| `1` | Confirm / QuickMenu | Trong modal xác nhận hành động chính; ngoài world bật/tắt Quick Menu gọn |
| `2 / Esc` | Back / CloseAll | `2` lùi hoặc đóng modal trên cùng; `Esc` đóng toàn bộ modal đang mở |
| `T / Shift+T` | CycleTarget | World đổi target cục bộ; nhảy nhẹ trên không giữ focus, mặc định bật ghim bầy (`KeepTargetInPack`) |
| `6 / 7 / R` | QuickHP / QuickMP / Food | Gọi validator dùng consumables; không đổi selected skill |
| `F / B` | Inventory / Character | Mở/đóng nhanh bảng Trang bị – Hành trang – Thuộc tính – Kỹ năng |

**Menu bằng bàn phím:** PrimaryAction trên NPC mở root context với action phù hợp được chọn sẵn (nhận/trả quest trước, rồi service). Trong modal: Navigate chọn ô/action, Tab/Shift+Tab đổi lựa chọn/view; `1` xác nhận; `2` đóng một tầng, `Esc` đóng hết. Move/Jump/SelectSkillSlot/PrimaryAction không lọt thành gameplay khi UI giữ focus. `Enter` tương tác/đánh theo focus ở world và submit khi đang gõ Chat; ở world `T/Shift+T` hoặc `Tab` đổi mục tiêu. Đời sống focus theo [các mục liên quan](#focus-input); bị đánh trúng trên đường chạy hoặc đang ra chiêu chỉ nháy hit flash, không làm khựng/đơ động tác người chơi; chi tiết phím/mẫu xem [Mẫu gameplay chuẩn Unity](../04-production/gameplay-template.md).

**Gate cảm giác di chuyển:** kiểm Stage 1 tap ngắn và Stage 2 extension theo [semantic owner](#movement-direction), coyote chỉ cho start Stage 1, buffer Stage 1 trước landing, tăng/giảm tốc ground/air và tốc rơi. Exact timings/forces là PROBE/TUNABLE trước collider/tỷ lệ/map/mẫu art và playtest.

[Runtime](../02-technical/gameplay-runtime.md#movement-feel) sở hữu triển khai/lifecycle; không thêm double jump/dash.

Target HUD tối giản: marker + mini HP trong world; tên/level/current-max HP/bar trên màn hình, bind đúng focus ID/generation/MapId. Player chết vẫn quan sát HP target hợp lệ, kể cả HP đổi do người khác đánh; death không tự ẩn/xóa focus. Không thêm portrait/element/rarity/generic buff panel.

<a id="design-lock-rationale"></a>

<a id="combat-rationale-delta-và-gates"></a>

<a id="chiến-đấu-rationale-delta-và-gates"></a>

## Lý do thiết kế và những điểm cần thử

Luật progression/input hiện hành đọc [Nhân vật và chiến đấu](#focus-input); presentation theo [Art — Master Pose Schema](../03-art/art-and-visual-production.md#master-pose), không đổi gameplay authority. Basic Tân Lữ trước class tránh hard cutoff làm Q5 Lv 5 kẹt.

Ba active tích lũy giữ lựa chọn skill/MP/CD riêng, thay vì thêm class Normal miễn MP; một PrimaryAction dispatch theo ActiveFocus; explicit loot selection thay combat selection, không auto steal. Logical ranged result bỏ flight damage/interception; player primary/propagation kiểm eligibility, còn mob melee/Boss telegraph giữ positional dodge. Movement/momentum không bị normal damage interrupt.

| Cần xác minh | Gate / evidence |
| --- | --- |
| Eligibility/propagation, action/life và status dedup | C0 rồi G-L/G-N; đúng target/profile và visual clock |
| Focus/pending, buffer/cancel và controls | Usability tốc độ thường, latency và lifecycle; select không cast, hold không repeat |
| Mob capability/Return/LoS và mật độ | PHY-01 và world authoring; bảy normal có ranged đã chốt, range/vertical/LoS/Return còn probe |
| Rig, Sword/Bow và online/persistence | Art sample, P12/G-N/G-D; timing/pose/receipt không suy từ hình đẹp hoặc fixture RAM |

**Balance:** power/MP, power/CD, occupancy, TTK đơn/cụm và rủi ro rotation Cung theo [protocol](../04-production/playtest-and-balance.md#current-balance-probe). Independent cooldown và chọn/Execute thủ công giữ quyền luân phiên skill; không hold-repeat/auto-combat hoặc class Normal miễn MP.

Performance/capacity chỉ kết luận từ profiling trên build hiện hành; bounds/LoS/air policy chỉ chốt qua probe đúng revision. Không thêm navigation/DropLink/Auto/rich UI/rollback trong correction presentation này. Capability đánh xa đã duyệt và điều kiện chọn đòn đọc tại World; không để presentation tự tạo fallback.

<a id="a05"></a>

<a id="a05--quyết-định-liên-quan"></a>

## A05 — Tầm đánh và chọn mục tiêu

**A05 Multi-target Cung** — Lịch sử flight/spawn lệch được thay; mất projectile dodge sau resolve · APPROVED logical Spread batch +0,12 s ABC/ABA/AAA; Hàn +0,18 s, visual không damage · P04/P12/P13; Bow AAA role/sustain và visual timing cần đo

**A05** — ART-01 / PHY-01 / BAL-01 · APPROVED logical target resolution/batch, fallback/status dedup; OPEN presentation travel/vertical bounds/Bow AAA balance. Class Normal executor gap đã superseded.

<a id="a06"></a>

<a id="a06--quyết-định-liên-quan"></a>

## A06 — Nhịp ra đòn và chi phí Linh lực

**A06 Normal/timing/CD/proc** — Lịch sử 0,80/0,90 s class Normal không còn; action/CD khác pose duration · Dùng power/MP/CD probe mới sáu skills TUNABLE; CD độc lập/common lock, Novice basic trước class · P03/P13; rerun rotation/resource, không dùng legacy occupancy

**A06** — ART-01 / BAL-02 / GEAR-01 · PROBE BASELINE mới giữ hit/lock/proc, retune CD/MP/powerS2Cung theo design owner; exact số vẫn TUNABLE. Timing pose bám clock đã được chấp nhận, retune gameplay cần evidence.

<a id="a14"></a>

<a id="a14--quyết-định-liên-quan"></a>

## A14 — Di chuyển khi thi triển

**Weapon carry/facing:** Idle 3/4 Left/Right và Back↔Hand thuộc [Art probe](../03-art/art-and-visual-production.md#weapon-carry), không đổi CombatFocus/PendingCast, MP/CD, input hoặc action clock; rút/cất không trì hoãn combat execution.

**A14 Action khi nhảy/chạy** — Thử dùng full-body attack pose hiện có trên không; thêm pose riêng nếu dáng chân hoặc tay không đọc được · Không thêm movement lock để cứu art; thử hành vi được cho phép, thêm đúng pose/track thiếu · P01/P03/P09; khóa movement/jump là gameplay proposal

**A14** — ART-01 / PHY-01 / BAL-01 · APPROVED giữ gravity/momentum khi cast; Cung S2/S3 được bắn trên không theo chốt2026-11-30. Kiếm S3 đã mở thử trong Arena; mapping pose full-body khi đánh trên không cho production còn OPEN; không lock movement để cứu art.

Build không branch cap; không Skill Rank. Movement semantics giữ no ladder/climb, no playable slope và shallow-water effect theo [World terrain](world-and-content.md#terrain-rules).

<a id="movement-direction"></a>

<a id="movement-direction-đã-xác-nhận"></a>

<a id="di-chuyển-direction-đã-xác-nhận"></a>

## Di chuyển, nhảy và camera

**USER-APPROVED supersession 2026-10-12 — Two-stage jump / Jump extension:** một grounded jump có optional Stage-2 extension một lần. Theo feedback feel tiếp theo của chủ dự án, Stage 2 được kích hoạt bằng giữ có chủ ý qua threshold dài hơn hoặc nhấn ↑ lần hai khi vẫn đi lên rõ, chưa sát apex; không yêu cầu double tap nhanh; đây là extension của CÙNG cú nhảy, không phải second airborne jump.

Quyết định này thay contract jump trước; exact timing/force vẫn PROBE/TUNABLE.

Conceptual state: `Grounded → Stage1Ascending → optional Stage2ExtendedAscending → Falling → Grounded`; bỏ qua Stage 2 nếu không có trigger hợp lệ.

- **Stage 1:** accepted UpPressed khi grounded bắt đầu base jump; một tap ngắn luôn đủ. Coyote có thể cho phép START Stage 1 sau support cuối; buffer có thể queue Stage 1 trước landing. Hai concept giữ nguyên, duration TUNABLE.
- **Trigger A — Hold:** giữ ↑ liên tục từ accepted Stage-1 start qua một minimum hold threshold đủ dài để một lần giữ hơi lâu vẫn dễ tạo jump thấp; exact duration PROBE. Không extend frame đầu chỉ vì key held. Release sớm loại hold route; nếu không có second tap hợp lệ thì chỉ Stage 1, không release-cutoff apex.
- **Trigger B — Second press during ascent:** tap/release rồi UpPressed lần hai trong đúng current jump instance, khi actor vẫn đi lên rõ và chưa sát apex. Không có double-tap timeout ngắn; press chậm hơn vẫn hợp lệ nếu còn ascent margin.
- **Shared one-shot:** cả hai route consume CÙNG Stage-2 extension. Hold đã trigger thì second tap không cộng thêm; second tap đã trigger thì giữ tiếp không cộng thêm. Stage 2 thêm một đoạn cao vừa phải, không reset Y velocity thành full base jump, không restart jump life.
- **Validity:** chỉ còn ascent margin, chưa vào vùng sát apex. Extension window đóng khi upward velocity xuống ngưỡng gần apex và không mở lại trong cùng jump life. Falling, window đã đóng, ceiling chặn ascent hoặc coyote/buffer của jump khác không mở Stage 2; không air jump/air reset. Landing reset consumed state cho jump tiếp theo. Không auto jump, infinite hold scaling hoặc continuous variable-force curve.
- **Tuning gate:** Stage 1 đủ normal small traversal; Stage 2 cho thêm một khúc rõ nhưng modest để lên platform cao hơn một chút. Launch/extension velocity, hold threshold/ascent margin, gravity/fall/terminal speed, coyote/buffer và landing feel đều TUNABLE. Trần/tường có thể chặn quỹ đạo; chưa hứa mọi jump đạt apex qua collider. Không double jump/charged jump/dash. [Runtime](../02-technical/gameplay-runtime.md#movement-feel) sở hữu implementation và authority lifecycle.

<a id="movement-camera"></a>

<a id="camera-vertical-direction--acceptance-exact-implementation-open"></a>

### Camera theo chiều dọc — hướng đã chốt, cách làm cần thử

X follow liên tục theo baseline. Normal short Stage-1 hop giữ Y phần lớn ổn định để không bob. Khi actor ascending rõ và vượt upper soft zone hoặc trajectory cần reveal tầng cao, camera bắt đầu dịch lên **trước landing**; Stage 2 có thể reveal sớm hơn khi actor thật sự vào không gian cao hơn.

Khi falling/downward traversal, dùng lower soft zone/asymmetric threshold để không theo từng pixel ngay từ lúc rơi; long fall phải theo xuống trước landing và trước khi actor mất khỏi safe view. Landing chỉ settle/recenter, không phải trigger đầu tiên của vertical transition.

Target Y dùng player position + vertical velocity + upper/lower soft zones + modest look-ahead. Upward reveal tương đối sớm; downward follow chậm hơn một chút, có safety catch cho long/fast fall. Không dùng giant symmetric dead zone tới gần mép màn hình. SmoothDamp, thresholds/look-ahead/damping, safe-view margin và exact technique đều **OPEN / CAMERA PROBE**, không canonicalize constants.

**Pixel Perfect compatibility là acceptance concern:** dùng canvas/PPU đã chốt ở [Art contract](../03-art/art-and-visual-production.md#art-integration); nếu smoothing gây shimmer/jitter thì thử world-pixel quantization hoặc final positioning tương thích Pixel Perfect, kiểm bằng motion ở representative resolution trước khi chọn. Không snap physics/authority positions hoặc lock một snapping hack từ prompt này.

Physics stages không đổi [Jump/Fall logical timeline samples](../03-art/art-and-visual-production.md#player-facing).

Player có **hai logical facing Left/Right**; dừng sau movement giữ hướng vừa đi. Idle 3/4 nhẹ, Run nghiêng side hơn, Jump/Fall có silhouette side khác nhau, action gần full side với upper pose đúng Kiếm/Cung. Action facing đã snapshot không bị input mới sửa giữa release. [Art](../03-art/art-and-visual-production.md#player-facing) sở hữu mapping/raster; không thêm bốn hướng hoặc camera depth.

Default Right deterministic khi chưa có saved-facing requirement là BASELINE, không thêm field DB.

Q2 dùng bậc nhảy và lối đi qua mép sàn để trở về. Sàn kết cấu one-way vẫn cho nhảy lên và đáp từ trên.

<a id="combat-completeness"></a>

<a id="six-skill-completeness--authority-và-mức-sẵn-sàng"></a>

## Đối chiếu đầy đủ sáu kỹ năng

**L**=LOCKED direction/invariant; **B**=BASELINE/TUNABLE đang dùng; **O**=OPEN/PROBE, chưa production acceptance. Số skill/unlocks/caps giữ theo yêu cầu hiện tại; số power/MP/CD/timing/status đã có vẫn B, không được sửa trong correction này. “Primary” dùng A; “secondary” dùng B; visual dùng C ở contract trên. Mỗi cell tham chiếu luật trong owner này hoặc Art, không tạo implementation khác.

### Kiếm S1

- **Chọn mục tiêu chính:** L: Focus + eligible primary
- **Chọn mục tiêu phụ:** L: không
- **Giới hạn mục tiêu:** L:1
- **Thời điểm trúng:** B:+0,12/lock0,30
- **Tầm đánh:** B:primary 1,55u với chênh cao tối đa 1u trong Arena
- **Power / MP / CD:** B:bảng skill
- **Trạng thái:** L:không
- **VFX:** [Art contract](../03-art/art-and-visual-production.md#six-skill-visual): S1/default
- **Hiệu ứng tại mục tiêu:** L:landed result, NÉ riêng
- **Multiplayer:** L:server/target life; N ledger
- **Failure/cancellation:** L:invalid primary mất hit; death/map/CC cancel unresolved, không refund

### Kiếm S2

- **Chọn mục tiêu chính:** L:primary; auto-face B
- **Chọn mục tiêu phụ:** B:query quanh primary tại resolve; bounds O
- **Giới hạn mục tiêu:** L:1+2
- **Thời điểm trúng:** B:+0,14/0,30
- **Tầm đánh:** B:primary 1,70u với chênh cao tối đa 1u, lan theo vùng chung
- **Power / MP / CD:** B:bảng skill
- **Trạng thái:** B:Bỏng4%, cache unique
- **VFX:** Art:S2 hot-qi; concept PROBE
- **Hiệu ứng tại mục tiêu:** L:mỗi landed target; không default double
- **Multiplayer:** L:distinct lives/actual loss
- **Failure/cancellation:** B:invalid primary không lan, Evade vẫn lan; cancel như trên

### Kiếm S3

- **Chọn mục tiêu chính:** L:primary; order B
- **Chọn mục tiêu phụ:** B:primary index0 + gần-primary; bounds O
- **Giới hạn mục tiêu:** L:1+4
- **Thời điểm trúng:** B:+0,16/0,40
- **Tầm đánh:** B:primary 1,85u với chênh cao tối đa 1u, lan theo vùng chung
- **Power / MP / CD:** B:bảng skill, index0..4
- **Trạng thái:** B:Bỏng70%, cache unique
- **VFX:** Art:signature qi-wave PROBE
- **Hiệu ứng tại mục tiêu:** L:actual targets kể cả ngoài nét wave
- **Multiplayer:** L:immutable resolve set/indices
- **Failure/cancellation:** B:invalid không lan, no retarget/refill; Evade không đổi indices

### Cung S1

- **Chọn mục tiêu chính:** L:Focus + eligible primary
- **Chọn mục tiêu phụ:** L:không
- **Giới hạn mục tiêu:** L:1
- **Thời điểm trúng:** B:+0,12/0,30
- **Tầm đánh:** B:5,70u theo bán kính
- **Power / MP / CD:** B:bảng skill
- **Trạng thái:** L:không
- **VFX:** Art:single spirit arrow
- **Hiệu ứng tại mục tiêu:** L:landed chỉ một, visual-only travel
- **Multiplayer:** L:server result/MapId/life
- **Failure/cancellation:** L:invalid primary mất hit; timeline cancel

### Cung S2

- **Chọn mục tiêu chính:** L:A primary snapshot start
- **Chọn mục tiêu phụ:** L:ABC/ABA/AAA; order B; vertical/LoS O
- **Giới hạn mục tiêu:** L:3 indices,≤3 unique
- **Thời điểm trúng:** B:batch tại HitMoment theo khoảng cách / lock0,34
- **Tầm đánh:** B:5,40u cho đích chính
- **Power / MP / CD:** B:bảng skill theo index
- **Trạng thái:** L:unique target/fail cache; B:category chances
- **VFX:** Art:một tên tới primary. Sau resolve, từng tia nối từ điểm chạm tới secondary thực nhận hit, kể cả khi A Evade.
- **Hiệu ứng tại mục tiêu:** L:mỗi landed index; scale clutter cosmetic
- **Multiplayer:** L:per-index rolls/N ledger
- **Failure/cancellation:** L:invalid index drop, không reacquire, A invalid không xóa B/C

### Cung S3

- **Chọn mục tiêu chính:** L:primary snapshot
- **Chọn mục tiêu phụ:** L:vùng lan chung quanh primary hợp lệ, theo thứ tự gần trước và có LoS
- **Giới hạn mục tiêu:** L:1+4
- **Thời điểm trúng:** B:HitMoment theo khoảng cách / lock0,40
- **Tầm đánh:** B:primary 5,60u, secondary theo vùng lan chung
- **Power / MP / CD:** B:bảng skill
- **Trạng thái:** L:category branch; B:chances/durations
- **VFX:** Art:nổ băng ở tâm chạm, từng tia tới secondary thực nhận hit
- **Hiệu ứng tại mục tiêu:** L:primary không double-hit; secondary riêng
- **Multiplayer:** L:server/unique target/status
- **Failure/cancellation:** L:invalid primary không nổ, Evade vẫn nổ; timeline cancel

Tất cả event/transport/presentation fields còn proposal ở Runtime. Six-skill definition đủ ngữ nghĩa để dựng C0; bounds/LoS/air còn gate trước production combat/content acceptance, không blocker Inventory domain độc lập.
