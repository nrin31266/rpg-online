# Huyền Lộ — Nhiệm vụ và cốt truyện

Các số gắn BASELINE/TUNABLE là mốc thử, cần kiểm và hiệu chỉnh khi chơi thật.

Hành trình Q1–Q12 ghi mục tiêu, phần thưởng, điểm nhiệm vụ và NPC giao/nhận. Q8 săn [Linh Biến tự nhiên trong thế giới chung](world-and-content.md#q8-bounded-path). Q8/Q10 yêu cầu thu thập vật phẩm rơi theo xác suất, không kèm chỉ tiêu hạ cùng loại quái. Q11 mới có hướng thiết kế; điều kiện cấp và vị trí chặn tiến trình vẫn cần chốt.

**Phạm vi:** Bối cảnh, NPC, hành trình Q1–Q12, điều kiện hoàn thành, phần thưởng và quy tắc ghi nhận nhiệm vụ.

**Đọc nhanh:** [hành trình Q1–Q12](#q1q12-và-nhiệm-vụ) · [điều kiện ghi nhận](#quest-rules) · [vật phẩm nhiệm vụ](#quest-collection) · [Q11 chưa chốt](#q11-restoration).

Đọc hành trình trước. Chỉ cần phần dữ liệu và xử lý lỗi khi thiết kế bước nhiệm vụ hoặc triển khai.

Luật liên quan tra ở [mục lục tài liệu](../README.md); kết quả kiểm ở [Kiểm thử và cân bằng](../04-production/playtest-and-balance.md), kế hoạch ở [Kế hoạch triển khai](../04-production/roadmap.md).

<a id="quests-story"></a>

## Cốt truyện và nhiệm vụ

**STRONG DIRECTION bối cảnh:** vùng sơn cước Việt Nam tiền hiện đại giả tưởng, không khóa triều đại/năm lịch sử hoặc tái dựng lịch sử. Theo [bản sắc kiếm hiệp–tiên hiệp ngang hàng](game-design.md#vision), võ học và chuyện giang hồ gắn với tu luyện, linh mạch, trọc khí và sinh linh thủ hộ ngay từ Vân Khê Thôn. Sắc thái đi từ dân dã có linh khí → hiểm trở → huyền bí.

Làng gỗ, mái ngói giản lược, tre, cầu gỗ, dược thảo, đèo đá và bia/trấn ấn dùng ba nhóm cảnh quan hiện có. Phần bối cảnh này không yêu cầu thêm cơ chế hoặc nhóm asset.

Vân Khê Thôn nằm trên những Mạch Ấn ngầm, nơi linh khí nuôi rừng núi và giữ phế tích yên giấc. Gần đây, gió núi mang mùi tanh, nấm mọc khác thường, sói bỏ bãi cũ. Tân Lữ là người dự tuyển, lần theo những dấu nhỏ ấy trong lúc học cách tự giữ mình; không có lời tiên tri hay danh phận cứu thế.

Bái Sư Nhập Môn tại Lv 5 gắn lựa chọn kiếm / cung với việc chính thức bước vào đường tu luyện, bằng lời NPC và thao tác Q6, không cinematic hay quest mới.

| Trụ cột thế giới | Điều được hé lộ |
| --- | --- |
| Mạch Ấn và linh khí | Mạch Ấn bị can thiệp làm dòng linh khí lệch hướng, sinh trọc khí khiến sinh vật hung dữ. Ghi chú quest, tên vật phẩm và mô tả quái nối từng dấu vết. |
| Đoạt Mạch Tặc | Chúng đục phá Mạch Ấn để lấy linh thạch: lợi trước mắt của con người làm rối trật tự tự nhiên. Biết có đạo tặc chưa đủ kết luận nguồn gây nhiễu. |
| Cự Thú và Dư Ảnh | Huyền Nham Cự Thú là sinh linh thủ hộ cổ xưa bị trọc khí ăn mòn. Hạ nó giúp giải thoát Thủ Vệ; Dư Ảnh là tàn niệm linh lực còn đọng nơi cấm địa. |

Lời NPC ngắn, mộc mạc; không diễn giải hết bí ẩn. Lâm Bá kiệm lời, ấm áp, nhắc đường về; Bách Luyện cộc nhưng trọng người bền chí; Yên Thảo nghiêm về khí huyết và giữ mạng; Mộc An điềm đạm, nhắc nghỉ và giữ đồ; Phong Du gọn lời về thế kiếm, Diệp Lam rõ ràng về khoảng cách; Hạo Vũ sảng khoái, lấy tỷ thí làm lời chào. Những sắc thái này dùng text và nội dung hiện có, không thêm quest/NPC/asset chỉ để kể chuyện.

Mốc tổng kết chương và hoàn thành chính tuyến nằm ở [Tổng quan thiết kế](game-design.md#chương-và-completion). Thứ tự hé lộ cốt truyện và mục tiêu từng nhiệm vụ nằm bên dưới.

Tên Boss đổi theo tiến độ Q12 của **từng nhân vật**: chưa hoàn thành thấy **Huyền Nham Cự Thú**, đã hoàn thành thấy **Dư Ảnh Huyền Nham**, kể cả trên bảng theo dõi và thông báo. Đây vẫn là cùng một thực thể, hình ảnh, AI và bảng đồ rơi; tiến độ cá nhân không đổi trạng thái cốt truyện của cả thế giới.

> **Đọc sâu:** [Playtest & Balance — review narrative](../04-production/playtest-and-balance.md#review-decisions)

## Q1–Q12 và nhiệm vụ

Bản demo offline dùng chuỗi dưới đây. Lời nhận và trả nhiệm vụ nằm trong `QuestSession`, mục tiêu và thưởng trong `QuestCatalog`. Các quy tắc thế giới chung, giao dịch và khôi phục qua kết nối ở phần sau dành cho online.

<a id="q1--người-mới-đến-vân-khê-thôn--1"></a>

### Q1 — Sơ Nhập Vân Khê / 1

Lâm Bá nói “Sáng nay ta chẳng nghe tiếng chim bên bến. Con ghé thăm Yên Thảo, Bách Luyện và Mộc An, xem họ có thấy gì lạ không.”

Gặp Yên Thảo, Bách Luyện và Mộc An theo thứ tự bất kỳ. Mỗi người tính một lần. Trở lại gặp Lâm Bá.

**Thưởng:** Bù EXP tới Lv 2 + 60 Vàng. **Mở tiếp:** Q2 sau Q1 + Lv 2.

<a id="q2--bước-chân-đầu-tiên--2"></a>

### Q2 — Sơ Luyện Thân Pháp / 2

Mộc An nói “Bách Luyện cần vải bọc chuôi kiếm. Qua lối tây, nhảy lên bậc đá ở Thanh Trúc Viện. Cuộn vải còn trong hòm binh khí đấy.”

Qua lối tây sang Thanh Trúc Viện. Nhảy lên bậc, mở Hòm Binh Khí, nhặt Vải Bọc Chuôi (`q_vai_boc_chuoi`) rồi trở về gặp Mộc An.

**Thưởng:** Bù EXP tới Lv 3 + 90 Vàng. **Mở tiếp:** Q3 sau Q2 + Lv 3.

<a id="q3--vũ-khí-trong-tay--3"></a>

### Q3 — Sơ Thức Kiếm Phong / 3

Bách Luyện nói “Ta vừa bọc lại chuôi cho vừa tay con. Trang bị kiếm, sang Thanh Trúc Viện phá bốn bù nhìn. Nhớ bước vào tầm rồi mới vung kiếm.”

**Thứ tự thực hiện:** Nhận và mặc Khuyết Nhận Kiếm, hạ 3 Bù Nhìn ở sân tập rồi báo Bách Luyện. Có thể đánh lại cùng một bù nhìn sau khi nó hồi sinh. [Điều kiện ghi nhận](#q3-chi-tiet).

**Thưởng:** Khuyết Nhận Kiếm cấp một lần ở đầu nhiệm vụ. Khi trả, xác nhận hoàn thành với 0 EXP. **Mở tiếp:** Q4 sau Q3 + Lv 3.

<a id="q4--chiến-lợi-phẩm-đầu-tiên--3"></a>

### Q4 — Trừ Yêu Luyện Kiếm / 3

Yên Thảo nói “Bụng rỗng mà vào rừng sao? Ăn Mạch Hương Bính để hồi sức dần. Ta cần năm Nấm Sương từ đám Nấm Yêu ngoài cửa đông.”

Mua Mạch Hương Bính ở tiệm Yên Thảo và ăn trước chuyến săn đầu tiên. Sang Sương Hoa Nguyên, thu 3 Nấm Sương từ Nấm Yêu rồi trả Yên Thảo. [Điều kiện ghi nhận](#q4-chi-tiet).

**Thưởng:** `Hắc Giáp` (`arm_1_hac_giap`) + trả nhiệm vụ bù EXP tới Lv 4 + 50 Vàng. **Mở tiếp:** Q5 sau Q4 + Lv 4.

<a id="q5--sinh-tồn-ngoài-làng--4"></a>

### Q5 — Hành Trang Xuất Sơn / 4

Yên Thảo nói “Sương Lang đã kéo xuống ven thôn. Mặc Hắc Giáp, lấy 320 Vàng này mua hai bình hồi máu và hai bình hồi linh lực. Hãy đẩy lùi tám con.”

Mặc Hắc Giáp. Yên Thảo ứng 320 Vàng khi nhận nhiệm vụ để mua 2 Hồi Nguyên Dịch I và 2 Tụ Linh Dịch I. Hạ 6 Sương Lang ở Sương Hoa Nguyên rồi báo Yên Thảo. [Điều kiện ghi nhận](#q5-chi-tiet).

**Thưởng:** Trả nhiệm vụ bù EXP tới Lv 5 + 80 Vàng. **Mở tiếp:** Q6 sau Q5 + Lv 5.

<a id="q6--lễ-nhập-lộ--5"></a>

### Q6 — Bái Sư Nhập Môn / 5

Phong Du nói “Người cầm kiếm bước tới nơi cung thủ thường lùi. Hãy nghe cả ta và Diệp Lam trước khi chọn đường của mình.”

Nhận từ Phong Du rồi thỉnh giáo cả Phong Du và Diệp Lam ở Thanh Trúc Viện. Tháo Khuyết Nhận Kiếm, chọn phái, mặc vũ khí I, học bí kíp nhập môn và cộng ít nhất một điểm thuộc tính. Dùng chiêu nhập môn kết liễu 2 Bù Nhìn tại sân tập rồi 4 Sương Lang ở Sương Hoa Nguyên. Đòn hụt và sát thương không kết liễu đều không tăng bộ đếm. Báo người hướng dẫn phái đã chọn.

Không cần uống bình để hoàn thành nhiệm vụ hoặc mở Trúc Ảnh Lâm; [hướng dẫn dùng bình xuất hiện khi cần](#mp-potion-onboarding).

**Thưởng:** Nhập phái, vũ khí/bí kíp theo bước và Tụ Linh Dịch I và bù tới Lv 7. **Mở tiếp:** Q7 sau Q6 + Lv 7; mở Trúc Ảnh Lâm.

<a id="q7--tinh-thạch-đầu-tiên--7"></a>

### Q7 — Tinh Luyện Sơ Thành / 7

Bách Luyện nói “Thấy vết rạn trên mặt nhẫn chứ? Con thử dùng Huyền Tinh Thạch cường hóa Thanh Phong Giới lên +1 rồi đeo vào xem.”

**Thứ tự thực hiện:** Chọn nhẫn bậc I, xem trước và nâng lên +1, mặc nhẫn rồi báo Bách Luyện. Nếu thiếu vàng rèn, Bách Luyện cấp bù tối thiểu đủ 100 Vàng khi nhận nhiệm vụ; nếu đã có nhẫn phù hợp từ +1 trở lên thì xác nhận món đang có. [Điều kiện ghi nhận](#q7-chi-tiet).

**Thưởng:** Nhẫn I nếu thiếu; 1 Huyền Tinh Thạch + bù tối thiểu 100 Vàng; trả nhiệm vụ 500 EXP, thêm 6 bình HP I và 3 bình MP I. **Mở tiếp:** Q8 sau Q7 + Lv 8; hết Chương I.

<a id="q8--dấu-lạ-trong-trúc-ảnh-lâm--8"></a>

### Q8 — Trúc Lâm Dị Biến / 8

Diệp Lam nói “Trúc Giáp Thú vừa húc đổ cả bụi trúc già. Tìm ba Dấu Trọc Khí trên giáp chúng rồi lần theo dấu con Linh Biến.”

Thu 3 Dấu Trọc Khí từ Trúc Giáp Thú ở Trúc Ảnh Lâm. Sau đó hạ một Trúc Giáp Thú Linh Biến và trở lại gặp người hướng dẫn phái đã chọn (Phong Du hoặc Diệp Lam).

**Thưởng:** 1.000 EXP, kèm bí kíp tiến cảnh (cấp 10), vũ khí II đúng phái và Xích Diệm Giáp (cấp 11), 2 đá, 6 bình HP II và 4 bình MP II. **Mở tiếp:** Mở Bạch Vân Nhai và Xích Nham Cốc; Q9 tùy chọn Lv 12 / Q10 Lv 13 cần Q8.

<a id="q9--khảo-chiến-đồng-môn--12"></a>

### Q9 — Luận Võ Đồng Môn / 12

Hạo Vũ nói “Đánh yêu vật đã quen rồi, giờ thử sức với đồng môn nhé? Trên đài, chỉ cần sơ hở một nhịp là đổi thế ngay.”

Chọn **Tỷ thí luyện tập**, xác nhận **Lên đài**. Một đồng môn AI khác phái sẽ giao đấu ở Luận Võ Đài. Sau kết quả, chọn đấu lại hoặc về thôn báo Hạo Vũ. Có thể đi thẳng Q10 khi đủ điều kiện.

**Thưởng:** 1.350 EXP + 200 Vàng. **Mở tiếp:** Tùy chọn; không chặn Q10, bỏ qua không thưởng.

<a id="q10--dấu-chân-xích-nham-cốc--15"></a>

### Q10 — Xích Nham Tặc Ảnh / 13

Hạo Vũ nói “Ba đoàn hàng bị chặn mà Vàng vẫn còn nguyên. Chỉ mất bản đồ mạch đá. Tìm ba vật chứng ở Bạch Vân Nhai rồi lần sang Xích Nham Cốc.”

Săn Đoạt Mạch Tặc, nhặt 2 Vật Chứng tại Bạch Vân Nhai rồi 2 tại Xích Nham Cốc. Trở về gặp Hạo Vũ. [Điều kiện ghi nhận](#q10-chi-tiet).

**Thưởng:** 2.000 EXP, kèm 3 đá, 4 bình HP II và 2 bình MP II. **Mở tiếp:** Q11 (Lv 15) sau Q10.

<a id="q11--mở-lối-huyền-môn--gate-open"></a>

### Q11 — Tái Lập Trấn Ấn / 15

Bách Luyện nói “Bọn Lực Sĩ đang vác đá khắc ấn ra khỏi cốc. Lấy lại sáu phần Nguyên Liệu Cổ Ấn, mang cho Lâm Bá xem trước khi ta nhóm lò.”

Thu 4 Nguyên Liệu Cổ Ấn từ Xích Nham Lực Sĩ tại Xích Nham Cốc. Trình Lâm Bá, nhờ Bách Luyện rèn 3 mảnh, đặt tại Trúc Ảnh Lâm, Bạch Vân Nhai và Xích Nham Cốc theo thứ tự bất kỳ. Trở về báo Bách Luyện.

**Thưởng:** 3.000 EXP, kèm vũ khí bậc III, bí kíp đại chiêu đúng phái, 6 bình HP III và 4 bình MP III. **Mở tiếp:** Mở Cổ Ấn Cấm Địa & Q12 (Lv 17).

<a id="q12--tiếng-gọi-từ-cổ-ấn-di-tích--20"></a>

### Q12 — Cổ Ấn Trấn Hồn / 17

Lâm Bá nói “Đất vẫn rung. Hãy mang vũ khí mới, học đại chiêu và chuẩn bị thuốc. Qua mười Đao Vệ là đến chỗ Cự Thú. Ta đợi con ở bến.”

**Thứ tự thực hiện:** Nhận từ Lâm Bá. Đi tới vùng phế tích, hạ 6 Cổ Ấn Đao Vệ, tìm Huyền Nham Cự Thú và tham gia đánh bại nó rồi trở về báo Lâm Bá. [Điều kiện ghi nhận](#q12-chi-tiet).

**Thưởng:** 1.000 Vàng một lần; 0 EXP, không thêm Boss pile. **Mở tiếp:** Hoàn tất Q12, mở Dư Ảnh và farm tiếp. Điều kiện hoàn tất Chương III theo [tổng quan game](game-design.md).

<a id="quest-rules"></a>

## Quy tắc nhiệm vụ và điều kiện ghi nhận

Khi nhiệm vụ cần cấp nhiều món hoặc đổi nguyên liệu, kiểm đủ ô túi cho tất cả vật phẩm trước khi chuyển bước. Đếm cả ô sẽ được giải phóng bởi nguyên liệu. Nếu thiếu chỗ, người chơi giữ nguyên tiến độ và có thể quay lại thao tác với NPC sau khi dọn túi.

Q1 catch-up Lv 2, Q2 Lv 3, Q3 không EXP (giữ Lv 3), Q4 Nấm/loot catch-up Lv 4, Q5 Sói catch-up Lv 5, `CatchUp = max(0, TargetCumulativeEXP - CharacterTotalEXP)`; BaseEXP = 0 khi đã qua mốc. Q6 bù tới Lv 7. Q7–Q11 thưởng EXP cố định như trên, Q12 không thưởng EXP. Nếu thiếu cấp sau Q7, luyện tại Trúc Ảnh Lâm. Sau Q8 có thể luyện tại Bạch Vân Nhai và từ cấp 12 tại Xích Nham Cốc. Trả Q8 ở cấp 8 với 0 EXP sẽ có 1.000/1.080 EXP, còn thiếu 80 EXP để lên cấp 9. **Giữ 12 QuestId**: các bước ngắn đầu game phục vụ onboarding/recovery, Q9 là nhánh tùy chọn và không chặn Q10.

Trong demo, tỉ lệ rơi lần lượt là 40%, 35%, 40%, 35% cho Q4, Q8, Q10, Q11. Sau bốn lần đủ điều kiện liên tiếp hụt, lần kế tiếp chắc chắn rơi. Chỉ nhặt thành công mới tăng tiến độ.

**State chung (Q11 endpoint mới là ngoại lệ OPEN, không tự ép NPC cuối):** LOCKED → AVAILABLE khi đủ prerequisite + level của graph đã duyệt (Q11 graph mới còn OPEN) → nhận → IN_PROGRESS → đủ active objectives → READY_TO_TURN_IN → đúng NPC/range → COMPLETED + reward/unlock. Ready không auto-turn-in/chuyển map; thiếu cấp thì NPC/HUD chỉ rõ mốc và bãi phù hợp. Lối cũ vẫn quay lại được.

**Objective theo hành động:** quest data lưu semantic actions như Talk/Visit/Interact/Pickup/Equip/UseFood/UseHpPotion/UseMpPotion, không lưu phím. Nhảy và rơi ở mép phục vụ traversal; Q2 không đếm input/action checklist làm objective. Tutorial/HUD lấy glyph từ binding hiện hành; key press đơn thuần không credit action thất bại.

**Marker/vùng nhiệm vụ và giao tiếp NPC (NSO `initMenu`):** mỗi ID dưới là khóa của trigger hoặc điểm tương tác trên map/NPC hiện có; Game Server kiểm MapId/vị trí. Visit radius 1,5 u TEST, Interact trong 2 u TEST (binding tại các mục liên quan). Huyền Môn có điểm đứng phía ngoài Xích Nham Cốc; có cần interaction cuối Q11 hay tự phản ứng vẫn OPEN. Dấu `+` trong objectives chỉ các mục tiêu cùng active group, không phải thêm QuestId.

- **Phân giải người hướng dẫn theo phái (sentinel `-1`):** các bước/điểm trả nhiệm vụ gắn mã sentinel `-1` (`ClassMentorNpcId`, ví dụ trả Q6) tự động phân giải sang `PhongDu` (Phái Kiếm) hoặc `DiepLam` (Phái Cung) theo phái nhân vật đã chọn.
- **Biểu tượng `!` / `?` trên đầu NPC:** suy diễn tự động từ trạng thái nhiệm vụ theo thứ tự ưu tiên: `?` (`TurnInQuestion`) khi NPC có nhiệm vụ `READY_TO_TURN_IN` → `!` (`AvailableExclamation`) khi NPC có nhiệm vụ `AVAILABLE` → `!` (`ActiveStepExclamation`) khi NPC là mục tiêu bước đang thực hiện.
- **Thứ tự menu NPC & đối thoại chuẩn NSO:** khi đối thoại với NPC, chỉ chèn các nút gọn **`Nhận nhiệm vụ`** và **`Trả nhiệm vụ`** (không nhồi tiền tố ký hiệu hay tên chi tiết nhiệm vụ/NPC vào nhãn nút) lên trước các dịch vụ cố định của NPC (Shop / Cường hóa / Kho / Nghỉ / Tỷ thí / Trò chuyện). Sau khi bấm **Nhận nhiệm vụ** hoặc **Trả nhiệm vụ**, khung thoại NPC **tự đóng gọn** và bật bong bóng thoại trên đầu NPC gợi ý bước kế tiếp. Các bước nhiệm vụ dạng nói chuyện (`Talk`) tích hợp trực tiếp vào hành động **`Trò chuyện`** thường của NPC (không tạo thêm nút riêng), đồng thời bật thoại nhiệm vụ và tiến bước ngay khi nói chuyện.
- **Theo dõi & chỉ đường trực tiếp (`Nhiệm vụ [Q]`):** thẻ **`Nhiệm vụ [Q]`** góc trên phải HUD đồng bộ tự động theo `QuestStateMachine` (`Nhận NV` / bước đang làm kèm tiến độ / `Trả NV`). Mũi tên chỉ đường hai mép màn hình (`← NV · XXm` / `NV · XXm →`, hoặc `Nhiệm vụ` chỉ xuống khi mục tiêu ở gần) cùng bảng chi tiết **`[Q]`** (mục tiêu chính, bước kế tiếp, hướng đi, phần thưởng và tiến độ Q1–Q12) đều đọc trực tiếp từ `QuestSession.TryResolveQuestTarget` và hỗ trợ chỉ qua cổng chuyển khu vực khi mục tiêu nằm ở mock map NSO khác.

<a id="q3-chi-tiet"></a>

### Q3 — Điều kiện ghi nhận

Nhận/mặc Khuyết Nhận Kiếm → `HV_DummyYard` → hạ **3 Bù Nhìn**, mỗi life đóng góp ≥20% → báo Bách Luyện. Thanh Trúc Viện có **5 placements cùng loại: 3 sân chính + 2 khu phụ**, không yêu cầu bốn SpawnSlot khác nhau hoặc chờ hồi sinh; HP 60, không đánh/trả thưởng; hồi sinh 25 s TEST.

<a id="q4-chi-tiet"></a>

### Q4 — Điều kiện ghi nhận

Đã có Mạch Hương Bính thì chuyển sang bước ăn. Đã có hiệu lực thì đi săn ngay. Nấm Sương (`q_nam_suong`) là đồ nhiệm vụ. Hắc Giáp được trao khi trả nhiệm vụ.

<a id="q5-chi-tiet"></a>

### Q5 — Điều kiện ghi nhận

Mua HP và MP theo thứ tự bất kỳ, tính theo số lượng mua sau khi nhận nhiệm vụ. Nếu đã tiêu lộ phí, Yên Thảo bù tại quầy cho đúng số lượng còn thiếu của bước mua Q4 hoặc Q5. Không yêu cầu uống khi đầy. HUD nhắc [6] khi HP dưới 60%, [7] khi MP dưới 50% và [R] khi thức ăn còn tối đa một phút.

<a id="q7-chi-tiet"></a>

### Q7 — Điều kiện ghi nhận

Chọn nhẫn I đang sở hữu (thiếu mới cấp) → xem trước → nâng +0→+1 hoặc xác nhận nhẫn đã ≥+1 → mặc/xác nhận đúng nhẫn → báo Bách Luyện.

<a id="q8-chi-tiet"></a>

### Q8 — Điều kiện ghi nhận

Trong demo, sau khi đủ dấu, nếu đã hạ thêm 8 Trúc Giáp Thú mà vẫn chưa gặp Linh Biến, dành lượt hồi sinh hợp lệ cho Linh Biến. Giữ nguyên quái đang giao chiến.

<a id="q9-chi-tiet"></a>

### Q9 — Điều kiện ghi nhận

Đếm ngược 3 giây, giao đấu tối đa 90 giây. Thắng, thua hoặc hòa tính một trận. Rời sớm không tính. Không cược, rơi đồ hay nhận EXP từ đối thủ. Quy tắc mời đấu online thuộc PVP-01.

<a id="q10-chi-tiet"></a>

### Q10 — Điều kiện ghi nhận

Mỗi chặng chỉ tính đúng bản đồ, giữ cả 4 vật chứng trong túi tới lúc giao. Chặng đầu không thể hoàn thành thay cho chặng sau.

<a id="q11-chi-tiet"></a>

### Q11 — Điều kiện ghi nhận

Rèn tiêu 4 nguyên liệu một lần. Mỗi vị trí tiêu đúng mảnh tương ứng một lần. [Phần còn mở cho online](#q11-restoration).

<a id="q12-chi-tiet"></a>

### Q12 — Điều kiện ghi nhận

Theo gợi ý `HT4_GuardRoute`, hạ **6 Cổ Ấn Đao Vệ Lv 20** đúng MobIdentity ở mọi bãi hợp lệ → tới `HT_BossLandmark` → đóng góp ≥10% HP trong **một life Boss** ở death khi đúng step → báo Lâm Bá.

<a id="online-p0"></a>

### ONL-11 · Tiến trình nhân vật chơi bình thường

Nhân vật mới vào Vân Khê Thôn ở cấp 1 với 0 Vàng, tay không và túi trống. Dùng mức thưởng và vật tư trong tuyến Q1–Q12 ở trên. Q3 cấp kiếm tập nếu thiếu. Q4 thu 3 Nấm Sương rồi nhận Hắc Giáp và 50 Vàng. Q5 ứng 320 Vàng một lần khi nhận, thưởng 80 khi trả. Q4 và Q7 bù phần thiếu cho bước hướng dẫn theo luật Offline. Hỗ trợ GM thuộc [thế giới demo riêng](../00-development/setup.md#lan-world).

Từ phiên bản nhiệm vụ 3, các nhiệm vụ mới dùng cùng số lượng với Offline. Q4 thu 3 Nấm Sương, Q8 thu 3 dấu, Q10 thu 2 vật chứng ở mỗi vùng. Q11 rèn 3 mảnh từ 4 nguyên liệu tại Bách Luyện và đặt ấn ở 3 vùng theo thứ tự tùy chọn. Các nhiệm vụ thu thập đã nhận giữ nguyên điều kiện rơi, nhặt và giao của phiên bản cũ. Phiên bản 2 lần lượt cần 5, 5, 3 + 3 và 6 vật phẩm. Bộ phái III chuyển sang lúc trả Q11. Giữ tài sản cũ và điều kiện cũ cho Q4, Q8, Q10 đã nhận từ bản P0. Nhân vật đã nhận hoặc hoàn tất Q12 trước đó tiếp tục được chơi, không nhận lại bộ III qua Q11. Bảng P0 bên dưới ghi lại tuyến cũ.

### Tuyến Online P0 đã duyệt ngày 15/12/2026

Bảng này mô tả các mục tiêu cũ từ ONL-07. Giữ số lượng theo phiên bản khi đang làm dở. Nhiệm vụ nhận mới dùng số lượng hiện hành trong tuyến demo ở trên.

| Nhiệm vụ | Luật Online P0 |
| --- | --- |
| Q2 | Mộc An giao và nhận Vải Bọc Chuôi, thưởng 90 Vàng. Dùng giá `HV_Q2_SupplyRack` ở Thanh Trúc Viện. Tên thiết kế `item_q2_grip_wrap` chỉ cùng vật phẩm `q_vai_boc_chuoi` trong catalog. |
| Q4 | Sau khi mua và ăn Mạch Hương Bính, lần hạ Nấm Yêu hợp lệ thứ 5 cấp một Hắc Giáp và một mẫu `mat_nam_suong`. Nhặt cả hai, mặc áo rồi bán mẫu cho Bách Luyện. Trả nhiệm vụ không cấp áo lần hai. |
| Q8 | Nhặt 2 Dấu Trọc Khí, xác suất 35% mỗi lần đủ điều kiện. Sau đó hạ một Trúc Giáp Thú Linh Biến tự nhiên. |
| Q9 | Nhận riêng từ Hạo Vũ khi đủ điều kiện. Có thể tiếp tục Q10. Khi trận kết thúc bằng hạ gục hoặc hòa, cả hai người đang làm Q9 đều được về báo Hạo Vũ. Đầu hàng, mất kết nối hoặc hủy trận không tính. Áp dụng [cược Online](items-and-economy.md#pvp-online) kể cả khi làm Q9. |
| Q10 | Nhặt tổng cộng 3 Vật Chứng từ Đoạt Mạch Tặc, xác suất 40% mỗi lần đủ điều kiện. Cộng chung các bãi hợp lệ. |
| Q12 | Sau Q10 Completed và Lv 17, có thể qua Huyền Môn và nhận Q12 từ Lâm Bá. Lúc nhận Q12 cấp một lần vũ khí III và bí kíp S3 đúng phái. Giữ biên nhận `class_gear_III` khi bổ sung Q11 ở P1 để tránh cấp trùng. Không đánh dấu Q11 đã xong. |

### Ràng buộc cho thế giới chung và khôi phục online

Các quy định bên dưới về sample, quyền nhận lại, Linh Biến tự nhiên, đấu người thật và thời gian hồi Boss chỉ áp dụng cho thiết kế online. Demo dùng điều kiện Q1–Q12 ở trên.

**Đồ tutorial chỉ cấp ở bước đang làm:** kill/grant chỉ tạo đồ hướng dẫn/ràng buộc nhiệm vụ và quyền nhận khi đúng QuestId, InProgress, bước đang active và eligibility theo loại objective dưới đây. Ngoài bước đó, quái chỉ roll đồ thường; không sinh áo/sample tutorial hoặc quyền nhận cho nhiệm vụ tương lai.

Quyền đã tạo hợp lệ giữ cùng instance để thử nhận lại khi đồ trên đất hết hạn hoặc túi đầy; không dùng recovery này để hồi tố kill cũ.

**Recovery chung:** talk/visit/kill chỉ credit sau Game Server event hợp lệ; lưu step/counter sau commit, death/reconnect không xóa. Ngã ở Q2 thì thử lại, không giả credit chỉ vì bấm phím. Khuyết Nhận Kiếm Q3 không bán/vứt, grant pending nếu túi đầy. Q5 không cấp lại 120 Vàng khi replay; dùng bình lúc đầy HP bị từ chối mà không tiêu thuốc.

Hắc Giáp Q4 giữ binding tới lúc mặc, sample chỉ bán đúng step; hết hạn ground/full bag/reconnect giữ entitlement chưa claim với cùng itemInstanceId. Quest reward chỉ trao tại đúng NPC sau capacity preflight xét net Inventory sau consume yêu cầu và merge rewards.

| Quest cần xử lý riêng | Contract không lặp lại trong bảng objectives |
| --- | --- |
| Q6 | Reset Lv 5 đúng một lần kể cả chọn class muộn; giữ điểm lên cấp sau đó. Equip/learn/xác nhận điểm cùng active group; đã cộng ≥1 điểm chấp nhận, không ép cộng mới khi pool 0. Manual grant/learn và thuốc dự trữ có receipt một lần. Nhập phái arm onboarding Bình MP; thiếu MP thật thì hiện QuickMP hint, Food hồi đầy thì đợi lần thiếu tiếp theo. Tutorial chưa Completed không chặn Q6/Trúc Ảnh Lâm/Q7; reject không consume hoặc credit, không spam S1. |
| Q7 | Selected ring instance được giữ binding không bán/vứt tới khi xác nhận đã mặc; đang mặc +1 không phải tháo/mặc lại. Chỉ cấp đá/Vàng nếu thật cần +0→+1, không duplicate resource sau reconnect. |
| Q8 | Natural shared Linh, không quest spawn/reservation/retry budget. Có Dấu trong bag mới chuyển sang Linh group. Một death dùng snapshot group trước transition, không đồng thời credit Linh group vừa mở. Đủ quyền nhưng chưa nhặt vẫn thiếu possession. |
| Q9 | Không có đối thủ thì giữ optional và đi Q10; không bot/skip reward. Disconnect/abort không tự hoàn thành, kết quả theo PVP-01. |
| Q10 | Một RNG outcome/eligible death/recipient/active objective/epoch; cả success/failure dedup. SameMap là player và mob cùng map tại death, không whitelist quest map/group. Full bag/TTL phục hồi quyền đã tạo, không roll lại. |
| Q11 | Material mob RNG; ba restored fragments là deterministic staged/NPC grant sau gate, mỗi mảnh binding riêng. Mỗi placement consume đúng mảnh + commit restoration flag cùng receipt. Gate đọc ba flags đã commit, không đòi ba mảnh vẫn nằm trong bag. Consume material ở Lâm hay Bách và completion endpoint OPEN. |
| Q12 | Boss sống thì đánh, dead thì chờ shared deadline 15 phút; nhận quest không spawn Boss. Damage trước active step/reset không hồi tố; corpse còn trong BossCombatArea có thể credit, về làng/disconnect trước death thì không. Boss death credit và quest turn-in tách receipt; một shared pile. |

<a id="quest-collection"></a>

**Vật phẩm thu thập nhiệm vụ là đồ thật trong túi:** Q8 dùng Dấu Trọc Khí, Q10 dùng Vật Chứng, Q11 dùng nguyên liệu rơi từ quái. Khi đủ điều kiện và lần rơi ngẫu nhiên thành công, người chơi nhận quyền nhặt riêng, tự nhặt món dưới đất vào túi rồi giao hoặc dùng đúng bước.

Ba mảnh ấn đã phục hồi ở Q11 được NPC cấp theo bước, không rơi từ quái. Tiến độ thu thập lấy từ đồ thực có trong túi; các mục tiêu hạ quái, nói chuyện, mặc đồ, sử dụng, cường hóa, PvP và Boss vẫn ghi nhận theo hành động.

**Mỗi bước chỉ có một mục tiêu chính với cùng nguồn quái:** hoặc đếm số quái hạ, hoặc thu thập vật phẩm rơi ngẫu nhiên. Q8 thu thập rồi săn Linh Biến, Q12 hạ Đao Vệ rồi đánh Boss là các bước khác nhau. Q4 săn Nấm Yêu thu thập 5 `Nấm Sương` (`q_nam_suong`, rơi ngẫu nhiên ~35% ở bản offline) rồi trả Bách Luyện để nhận thưởng bộ `Hắc Giáp` dùng ở Q5.

Chỉ `QuestId + InProgress + active objectiveGroup + typed eligibility + quantity còn thiếu` mới cho roll. Một eligible death/recipient/objective/quest epoch chỉ một outcome success/failure, không ordinal guaranteed. Không pity; thêm pity là **OPEN nếu có đề xuất/approval sau**, không bật trong current direction. Q8 và Q10 dùng [mốc Online P0](#online-p0). Số lượng và tỉ lệ Q11 còn mở.

RNG không dùng regular level penalty/TopDamage/last-hit làm gate.

**Giới hạn quyền nhận vật phẩm:** số còn thiếu bằng số yêu cầu trừ đồ đã có trong túi và quyền nhận chưa sử dụng của cùng nhiệm vụ/bước. Đồ đã nhặt chỉ được trừ một lần; quyền đang chờ chưa được tính là đã sở hữu.

Máy chủ xử lý các lần chết đồng thời theo phiên bản dữ liệu nhân vật, giữ chỗ trước khi công bố quyền nhận. Lưu cả lần rơi thành công và thất bại cùng điều kiện tại thời điểm đó; gửi lại yêu cầu hoặc khôi phục không quay lại kết quả. Mỗi lần chết chỉ xét bước đang hoạt động trước khi chuyển bước. Đủ quyền nhận thì dừng quay vật phẩm nhưng người chơi vẫn phải nhặt. Quyền đã tiêu/nhận không được xuất hiện lại.

Chi tiết lưu và khôi phục ở [Online](../02-technical/online-and-persistence.md#personal-quest-recovery).

Q8/Q10 consume tại turn-in; Q11 material consumption boundary OPEN, restored fragment consume tại placement. Ba fragments có identities/bindings riêng, không merge thành “3 mảnh bất kỳ”; không nhầm trade material Mảnh Cổ Ấn. Committed placed flags là action history, không collection possession counter.

Normal/Linh credit giữ **≥20% RuntimeMobMaxHP ActualHpLost khi objective active**, connected/alive/sameMap/AssistRadius 8 u/participation≤10s tại death. Boss Q12 giữ 10% và corpse exception. Level penalty không chặn quest credit/supply; regular EXP/Gold/loot độc lập. N players có entitlement/counter riêng; cùng full-health life tối đa 5 người đạt 20%, không hứa tất cả N cùng được item.

Không hứa availability/credit cho tất cả N trên cùng life; review natural hunt ở dưới không đổi threshold. Talk/Equip/Use/Enhance/Region/PvP không share tự động.

**Nguồn tiến độ thu thập:** dùng vật phẩm trong túi đã được ghi nhận, đúng nhân vật/nhiệm vụ/bước. Đồ đang mặc, trong kho hoặc quyền chưa nhận không tính. Không lưu một bộ đếm thu thập độc lập làm nguồn quyết định thứ hai.

Kết quả rơi và biên nhận hành động được lưu riêng để ngăn tích trước nhiệm vụ hoặc nhận lại. `ItemPickedUp` chỉ yêu cầu tính lại tiến độ. Trạng thái sẵn sàng trả là bộ nhớ đệm; trước khi giao vật phẩm hoặc tương tác quan trọng phải kiểm lại đồ và biên nhận.

Mảnh Q11 đã đặt được kiểm bằng cờ hoàn thành vị trí, không đòi vật phẩm đã tiêu. Học bí kíp dùng giao dịch tiêu sách + ghi đã học. Cách triển khai và xử lý yêu cầu lặp xem [Runtime](../02-technical/gameplay-runtime.md).

**Failure chung:** 60 slots không reserve quest. Full bag báo thiếu ô, không claim/credit giả; dọn túi rồi nhặt. Ground hữu hạn; quyền nhận chưa claim bền vững và bounded theo required quantity/source outcome. [Recovery owner](../02-technical/online-and-persistence.md#personal-quest-recovery) giữ reconnect/death/map/restart/TTL/replay.

Quest-bound (`q_vai_boc_chuoi`, `q_nam_suong`, `q_dau_troc_khi`, `q_vat_chung_doat_mach`, `q_nguyen_lieu_co_an`, `q_manh_tran_an_1..3`) không Sell/Trade/manual Drop/death loss/wrong Quest, consume đúng quest atomic. Q2 đã chọn item/source IDs tại [definition](#q2-journey); không đổi Q1–Q12 IDs.

Turn-in preflight **net inventory** sau consume required collection + merge reward; full bag có thể vẫn turn-in nếu consumption tạo đủ chỗ. Thiếu capacity giữ Ready và tất cả inputs/rewards/state; không partial consume/reward/cleanup/unlock.

Commit remaining required consume+reward+Completed theo approved endpoint+receipt+unlock/cleanup cùng transaction; Q11 placements đã consume được kiểm bằng flags, không trừ lại fragment. Death/reconnect giữ action history đã commit; không cấp lại staged reward ở turn-in. Cơ chế abandon chưa có P0: không thêm nút; nếu sau này có, cancel epoch/entitlement/bound items cùng mutation và không hoàn grant vô hạn.

Điểm Journey theo các mục liên quan; đủ điều kiện chương/truyện không tự hoàn thành nhiệm vụ khi Boss chết.

> **Đọc sâu:** [Playtest & Balance — progression và quyết định](../04-production/playtest-and-balance.md#quest-progression)

---

| Tracker state | Người chơi thấy |
| --- | --- |
| IN_PROGRESS | “Dấu Trọc Khí: owned / N” rồi “Trúc Giáp Thú Linh Biến: 0 / 1”; pending có cue riêng, không giả owned |
| READY_TO_TURN_IN | “Quay về gặp Lâm Bá để báo cáo” |
| LEVEL GATE | “Tu luyện đến Lv.12”; NPC giải thích vùng phù hợp |
| AVAILABLE | NPC / quest panel cho nhận, chưa có progress trước khi nhận |
| OPTIONAL Q9 | Nhãn “Tùy chọn — Tỷ thí”, tách quest được pin; không chặn chính tuyến |

**Bảy NPC hiện hành.** Lâm Bá giữ truyện/Huyền Môn, Mộc An giữ Tẩy Mạch; Phong Du/Diệp Lam giữ nhập phái và Q6. Thanh Trúc Viện có hai khu mentor và Dummy Yard dễ tìm; không đặt Kiếm như lựa chọn mặc định trước Cung. Exact tọa độ còn OPEN cho blockout. Q1 phải dẫn qua các khu chức năng thật, giữ đường ra/về làng; dialogue/tracker nêu việc → khu vực/đường đi → NPC tiếp theo.

> **Implementation:** [Technical — UI](../02-technical/gameplay-runtime.md#ui-notes)

**Hội thoại Q6 theo tình huống:** người chơi phải gặp cả Phong Du và Diệp Lam trước khi chọn phái; thứ tự tùy ý. Người hướng dẫn được chọn nhận việc nhập phái và trả Q6. Sau nhiệm vụ vẫn nói chuyện được với cả hai; người còn lại biết phái hiện tại, không bán hoặc cấp bí kíp trái phái. Hội thoại thường không cấp lại sách hay tài nguyên nhiệm vụ.

Đề xuất triển khai tối thiểu là bảng chọn lời thoại/hành động theo `(npcId, questState/group, classId, learnedSkillIds)`, ưu tiên nhiệm vụ → hướng dẫn phái → dịch vụ → trò chuyện thường. Máy chủ ghi hai biên nhận `NpcTalked` trong bước tìm hiểu và kiểm đủ điều kiện nhập phái, gồm ô vũ khí trống. Chưa cần hệ hội thoại hoặc danh vọng riêng.

**Thoại hướng dẫn:** Q1–Q6 dùng 1–3 câu khi nhận nhiệm vụ, phản hồi của NPC trung gian và một câu khi trả; tracker nêu việc → khu vực/đường đi → NPC tiếp theo. Không thêm QuestId, số kill, EXP hay reward từ việc mở rộng hội thoại. Q4 tutorial supply vẫn chỉ đúng active step; Q6 giữ gate tự tháo Khuyết Nhận Kiếm trước nhập phái.

Q3 chuyển Bách Luyện để vũ khí tutorial không khiến người chơi hiểu Phong Du là lựa chọn class mặc định. Phong Du mở Q6 tại Thanh Trúc Viện. Người hướng dẫn được chọn phụ trách nhập phái, cấp vật phẩm và nhận trả Q6, Q8. Trong bản mẫu, Lâm Bá giữ Q1 và Q12, Mộc An nhận Q2, Yên Thảo phụ trách Q4–Q5, Phong Du/Diệp Lam nhận Q6 & Q8 theo phái, Hạo Vũ nhận Q9–Q10 và Bách Luyện giữ Q3, Q7, Q11. Bảy NPC ở khu chức năng giúp Q1 vẫn là tìm đường thật. Dev Mode cho test nhanh nhưng không cắt Q1–Q12 hay thay fresh-run evidence.

### Tên hiển thị và giọng kể

| Nhóm | Quy ước / owner |
| --- | --- |
| Map, quái và Boss | Tên hiện hành tại [World](world-and-content.md#world-names); giữ MapId, MobIdentity và toàn bộ group/slot IDs |
| Trang bị, đồ dùng, tài nguyên | [Catalog Items](items-and-economy.md#gear-economy); Khuyết Nhận Kiếm là kiếm sắt cùn mẻ cấp đầu Q3. Q4 cấp Hắc Giáp, bộ đầu trong ba bậc Giáp Hắc Giáp/Xích Diệm/Kim Long |
| NPC | Giữ Lâm Bá, Yên Thảo, Bách Luyện, Mộc An, Phong Du, Diệp Lam, Hạo Vũ; vai trò/giọng ở đầu tài liệu và bảng dịch vụ |
| Võ học | Tên kỹ năng, nội tại và bí kíp theo [Combat](combat-and-character.md); nhập môn/tiến cảnh/đại chiêu là mốc học, không skill rank hoặc hệ tu luyện mới |
| Linh mạch và trạng thái | Giữ Linh Biến, Mạch Ấn/Trấn Ấn, Huyền Môn/Dư Ảnh và các status đã có; đổi tên không sinh cơ chế mới |

Tên map nói rõ địa hình (Thôn/Viện/Nguyên/Lâm/Nhai/Cốc/Cấm Địa); tên quái nói dáng hoặc vai trò, không gắn Thiên/Thần/Đế/Tôn vô cớ. Huyền Lộ vẫn là tên game. Đồ phổ thông dễ gọi; Hán–Việt dành cho võ học, địa danh và cổ vật khi hợp ngữ cảnh.

Thoại ngắn, mộc mạc, 1–3 câu; không nhồi “ngươi/bổn tọa/linh căn”. Bối cảnh tiền hiện đại giả tưởng, cảm hứng Việt Nam, không khóa triều đại/trang phục lịch sử. Reveal order giữ: trấn ấn nứt → mạch đất bất thường → Linh Biến → dấu người can thiệp → Huyền Môn/phế tích; không thêm danh phận cứu thế hoặc mechanic.

---

Giữ **Q1–Q12**, Q9 tùy chọn; Q3/Q4/Q5/Q12 giữ counts đã duyệt; Q8/Q10 dùng collection RNG; Q11 theo restoration direction và các OPEN hiện hành. Q11 reward Rare III/đại chiêu chỉ sau completion, không tính chúng để chứng minh độ khó các bước Q11.

<a id="mob-identity-credit"></a>

<a id="kill-credit-theo-mobidentity--direction-đã-duyệt"></a>

## Ghi nhận hạ quái theo loại quái

Standard KillObjective dùng stable `MobIdentityRef`, không so display name, prefab/rig, level gần nhau hoặc SpawnGroup. Sương Lang và Trúc Giáp Thú là hai loài/rig riêng, **khác identity** dù reuse AI profile; Lực Sĩ và Đao Vệ không thay nhau. Normal/Linh cùng base identity được tính cho standard identity objective nếu đủ predicates; variant requirement riêng chỉ khi objective ghi rõ.

SameMap nghĩa **player và mob cùng MapId tại death**, không phải quest chỉ được làm ở map gợi ý. Q5 Sương Lang ở Trúc Ảnh Lâm, Q10 Đoạt Mạch ở Bạch Vân Nhai, Q11 material từ Lực Sĩ ở các bãi hợp lệ và Q12 Guards ở mọi hành lang đều tính; map gates vẫn kiểm quyền vào.

Giữ threshold/active-step ledger/connected/alive/AssistRadius/recency/life theo collection contract; không lấy regular EXP/loot eligibility để chặn quest muộn. Kills trước accept hoặc trước active step không hồi tố. Stable deathId dedup mỗi recipient/objective; cùng SpawnSlot hồi life mới thì qualifying kill mới hợp lệ. Không đếm unique slots, không đòi concurrent slots≥requiredCount.

Revisit là farm tự nhiên; tutorial không bắt chờ respawn như một objective.

**Special predicates:** Talk/Visit/Interact đúng NPC/landmark/range/MapId; Q8 Linh đúng Trúc Giáp Thú + variant trong stage riêng; Q11 placement đúng restored fragment + authored restoration target; Q12 đúng Boss/life/area/10%. Availability, eligibility, entitlement không chung source whitelist. Standard MobIdentity cũng dùng cho mob Collect RNG, không xét display/rig hoặc bãi gợi ý.

**Tutorial supply:** Q4 qualifying #5 của mỗi recipient giữ một Hắc Giáp + một mẫu Nấm Sương; immutable source/death payload và recovery tại sourceMap thực. Full bag không fake Pickup; receipt dedup, không cấp ở cả năm deaths. Ordinal này là tutorial exception, không authority generic cho Q8/Q10/Q11.

<a id="q8-credit-review"></a>

<a id="q8-natural-hunt--threshold-giữ-pacing-open"></a>

## Q8 — Tìm Linh Biến và thời gian chờ

Ngưỡng đóng góp vẫn là ≥20% với quái thường/Linh và ≥10% với Boss. Săn Linh Biến trong thế giới chung không bảo đảm thời gian hoàn thành: hạn mức Linh có thể đang do Ong chiếm, hoặc người chơi gặp đúng quái nhưng không đủ đóng góp.

Thông tin map chỉ cho biết tổng Linh đang có, không xác nhận đúng loài hay quyền nhận thưởng. Cần đo thời gian chờ, số lần gặp mà thiếu ghi nhận, ảnh hưởng của người khác/trang bị và những trường hợp chờ rất lâu. Trước khi đổi tỉ lệ hoặc mật độ, giải thích rõ đây là mục tiêu hiếm; không tự giảm ngưỡng, tạo quái riêng, hàng chờ hoặc cơ chế bảo đảm sau nhiều lần hụt.

BrokenSeal/ChiselMarks/SealScar vẫn là dấu vết cảnh quan. Thêm tối đa một bước điều tra ở Q8 hoặc Q10 chỉ là PROPOSAL, chưa thêm mục tiêu bắt buộc.

<a id="q11-restoration"></a>

<a id="q11-phục-hồi-ấn--current-direction-level-gate-needs-user-lock"></a>

<a id="q11-phục-hồi-ấn--current-direction-điều-kiện-cấp-needs-user-lock"></a>

## Q11 — Phục hồi ấn và những phần chưa chốt

Flow: nhận sau Q10 → farm Xích Nham Lực Sĩ lấy **một loại quest material RNG** → mang về Lâm Bá (ông cho biết mảnh ấn cũ đã giao Bách Luyện phục hồi) → tới Bách Luyện → thoại và kiểm gate trước phục hồi/cấp mảnh → nhận ba restored fragments deterministic → đặt đúng ba trấn ấn trên nhiều map → Huyền Môn/Cổ Ấn Cấm Địa. Không thêm QuestId.

Bắt đầu Q11 ngay sau Q10 và chuyển gate sang Bách là **STRONG DIRECTION / NEEDS USER LOCK**; Lv17 là reference cũ, chưa chọn level mới hoặc giả graph production đã khóa.

| Trường | Status / nội dung còn phải quyết |
| --- | --- |
| Material | OPEN tên/ItemDefinitionId, quantity N, drop rate; chỉ một loại từ Xích Nham Lực Sĩ, khác farm material |
| Material consume | OPEN tại Lâm hoặc Bách; recommendation Bách consume cùng restoration grant để không trừ hai lần; trade-off bag giữ lâu hơn |
| Level gate | OPEN exact level/điểm kiểm; direction trước cấp ba mảnh tại Bách, không ẩn gate khi accept |
| Restored grant | Deterministic staged/NPC entitlement; ba identities riêng, receipt một lần; full bag giữ bounded quyền chưa nhận, không partial progress giả |
| Placements | OPEN ba map/positions, ordered hay free; phải là nhiều map và **đều reachable trước Q11 Completed**; không cả ba bắt buộc Xích Nham Cốc hoặc Cổ Ấn Cấm Địa sau chính gate đó |
| Placement mutation | Consume fragment tương ứng + durable restoration flag atomic/idempotent; repeat trả receipt, không consume lần hai; kiểm quest epoch/binding/target/range |
| Endpoint | OPEN hoàn ở last seal, Huyền Môn hay báo Lâm; gate tự phản ứng hay cần PrimaryAction cuối cũng OPEN, không mặc định thêm interaction thứ tư |
| Gate / reward | Gate đọc ba flags committed + completion/access policy, không đọc possession ba mảnh đã consume. Đây là hướng P1, cổng P0 theo [tuyến Online](#online-p0). NPC/commit action gắn Completed phải được duyệt cùng endpoint. Thưởng theo Q11 ở trên, S3 dùng Lv17 không đổi |

Personal restoration/access không globally mở gate cho character khác. Exact shared visual cho trấn ấn khi mỗi character có state khác nhau **OPEN presentation**, recommendation overlay cá nhân reuse prop, trade-off cần view theo quest.

Chương II reference Q11Completed+Lv17 tại GDD giữ riêng, không dùng nó khóa ngầm gate Bách; Q11 có thể kết thúc dưới17 nếu gate được chọn thấp hơn, lúc đó RareIII/S3 requirement vẫn giữ. QUEST-03 cần đo lại Lv15–20/farm gaps, chưa retune EXP/quest reward. Production Q11 content/fixtures phải ghi các placeholder chưa duyệt.

**Review package đề nghị 2026-10-11 — PROPOSAL cho lượt chốt Q11 riêng:** quest-bound material riêng, N=3/p=50% chỉ probe baseline; Bách consume material cùng restoration/grant ba rights. Ba seals ở Trúc Ảnh Lâm/Bạch Vân Nhai/Xích Nham Cốc, free order nhưng mỗi fragment bind đúng seal; placement thứ ba Complete Q11/reward atomically, không quay Lâm chỉ để báo.

Candidate level mới cho phép phục hồi trước Lv17 và kiểm `Q11Completed + Lv≥17` tại admission Huyền Môn; khác recommendation gate tại Bách ở direction trước, **chưa duyệt và chưa đổi current access Q11Completed-only**. Exact material/positions và gate traversal interaction cần lượt review đó; không tự thêm gate17 vào World/GDD hoặc author graph này làm production trước approval.

<a id="q2-journey"></a>

<a id="q2-mini-journey--user-approved-canonical-content"></a>

<a id="q2-mini-journey--user-approved-chuẩn-nội-dung"></a>

## Q2 — Dữ liệu và tuyến hướng dẫn

**USER-APPROVED 2026-10-11:** Lâm Bá nhờ lấy **Vải Bọc Chuôi** ở giá vật dụng Thanh Trúc Viện rồi mang về, để Bách Luyện quấn lại chuôi thanh kiếm sắt cũ, cùn mẻ cho Q3. Người dự tuyển biết lối tới sân và mang vật liệu chuẩn bị về trước khi nhận vũ khí. Vật phẩm chỉ quest delivery, không crafting recipe hoặc gear component system.

Bản mẫu hiện hành giữ Q2, bù tới Lv 3 và mở Q3. Mộc An phụ trách nhận và trả nhiệm vụ với 90 Vàng.

**Route đã duyệt:** Vân Khê Thôn → EdgeExit tây → `HV_Entrance` → tuyến bậc solid nhìn được tới giá gần `HV_JumpLedge` → Interact `HV_Q2_SupplyRack` → ground cá nhân ở mặt đứng cạnh giá → tự Pickup → đường vòng thấp qua `HV_DropLanding`/exit → trả Mộc An và tiêu vải khi nhận thưởng. Thấy sân tập/hai khu mentor trên tuyến để nối Q3/Q6.

Khởi điểm 2–4 bước nhảy rộng vẫn là geometry PROPOSAL; optional one-way return có đường thường, không checklist Jump hoặc precision landing. Fall chỉ thử lại, không nhận credit từ input.

**Definition-ready content:** `ItemDefinitionId = item_q2_grip_wrap`, display Vải Bọc Chuôi; `placed-objectId = HV_Q2_SupplyRack` ở Thanh Trúc Viện; binding `(character,Q2,delivery)`, quantity 1, quest-bound theo Items owner. IDs là tên nội bộ được chọn cho implementation, không yêu cầu user lock riêng; không tuyên bố asset/scene đã tồn tại. Giữ `HV_Entrance`, `HV_JumpLedge`, `HV_DropLanding` stable.

Ordered groups `Visit/Interact(HV_Q2_SupplyRack)` → `ItemRequirement(character,Q2,delivery,quantity1)` → `TurnIn(Mộc An,consume delivery1)`. Validator alive/sameMap/range/active group tạo tối đa một right/quest epoch; repeat re-offer Pending, không direct bag. Full bag/TTL/reconnect giữ right cùng payload; possession từ Inventory committed và net turn-in atomic.

G-B kiểm binding/definition; blockout Stage-1/optional Stage-2 Jump/camera/ground pickup/return phải thử trước nhân geometry production. Nội dung đã duyệt không tự chứng minh G-L pass.

<a id="q6-mp-tutorial--recovery-hiện-hành-và-proposal-dời-thời-điểm"></a>
<a id="mp-potion-onboarding"></a>

### Q6 MP tutorial — LOCKED onboarding không chặn progression

**USER-APPROVED 2026-10-11:** Q6 core completion giữ Talk cả hai mentor → tự tháo Khuyết Nhận Kiếm → nhập đúng một phái → nhận/mặc weapon, học manual và xác nhận điểm → cast S1 thành công → báo mentor đã chọn. MP Potion I dự trữ vẫn cấp một lần theo bước/receipt hiện có; **UseMpPotion/UsedMpPotion không còn là objective blocking Q6**, không ảnh hưởng Ready/turn-in/Trúc Ảnh Lâm/Q7. Unselected mentor vẫn Talk.

Không QuestId, reward hoặc unlock mới.

Hai trạng thái per-character **`MpPotionTutorialArmed` / `MpPotionTutorialCompleted` thuộc onboarding**, độc lập quest objective groups (đã cài đặt trong `QuestStateMachine` mà không chặn điều kiện `READY_TO_TURN_IN` của Q6); Q6 chỉ là nguồn arm tutorial khi admission nhập phái thành công. Khi Armed và chưa Completed, lần thiếu MP thật (`currentMP < MaxMP`) sau nhập phái hiện hint QuickMP bằng glyph binding thực.

Có thể xảy ra ngay sau S1 hoặc khi farm Lv5–7 và về sau; không timeout bắt buộc, không thêm chuyến quay mentor chỉ để uống bình.

Accepted use của **bất kỳ Bình MP hợp lệ** hoàn tutorial một lần; không chỉ một reserved instance. Full MP/dead/CD/quota/thiếu bình reject thì không consume và không Complete. Nếu Food hồi đầy trước khi uống, hint thôi yêu cầu dùng ở lúc đầy và đợi lần thiếu MP tiếp theo; Food tiếp tục tick. Không fake consume, pause Food hoặc yêu cầu spam skill để rút MP.

Q6 Completed không xóa Armed hoặc suy Completed; onboarding tiếp tục qua quest/map/death/reconnect và không regrant thuốc. Retry/reload sau tutorial Complete không hiện lại hint hoặc áp effect lần hai.

Arm/Complete được lưu theo [Online owner](../02-technical/online-and-persistence.md#persistence), accepted-vs-durable theo Potion contract. [Runtime](../02-technical/gameplay-runtime.md#mp-potion-onboarding) tách evaluator này khỏi active quest groups; encoding/schema và durability vẫn phải kiểm tại G-D.

G-L cần ca fresh Q6 turn-in khi tutorial chưa Complete, Food refill và contextual use về sau; fixture MP thấp không thay bằng chứng route.

<a id="quest-gameplay-review"></a>

<a id="quest-readiness-và-pacing-review"></a>

<a id="nhiệm-vụ-mức-sẵn-sàng-và-pacing-rà-soát"></a>

## Những điểm cần kiểm về tiến trình nhiệm vụ

[Q1–Q12 objectives/rewards](#q1q12-và-nhiệm-vụ), [collection/eligibility](#quest-collection), [Q11 direction/OPEN](#q11-restoration) và [regression Q-F01..12](../04-production/playtest-and-balance.md#quest-regression--q-f0112-toàn-bộ-chưa-chạy) là các owner sections; không duy trì thêm bảng catalog completeness. Recovery/idempotency tại [Online](../02-technical/online-and-persistence.md#personal-quest-recovery).

**Pacing review chưa chạy:** candidate World totals không cần bằng requiredCount. Đo clear/travel/revisit/loot/UI/25s respawn cho solo và2/3/4/>5 người, cả Kiếm/Cung; no-Food/gear-lag/novice pressure riêng. Nhiều placements giảm contention nhưng không bảo đảm N người đạt20% cùng life. RNG Collect thay số kills kỳ vọng/tail; loại quota không loại EXP/Gold thường từ kills.

Gate Q11 mới thay farm gap và reward timing; QUEST-03 phải đo level trước/turn-in/farm gap, không tự retune NeedEXP hoặc rewards. Tutorial có route đủ targets để không bắt chờ; online wait/steal/fairness vẫn gate thực.

<a id="npc-roster"></a>
<a id="npc-service-review"></a>

<a id="npc-servicepost-quest-review"></a>

<a id="npc-servicepost-quest-rà-soát"></a>

## Vai trò NPC và hội thoại sau nhiệm vụ

### Lâm Bá

- **Vai trò trong truyện:** Người dẫn truyện làng/mạch đất
- **Dịch vụ:** Talk/quest/route guidance
- **Danh mục phụ trách:** Không shop mới
- **Nhận mua đồ từ người chơi:** Không shop Sell
- **Vai trò nhiệm vụ:** Q1/Q2; giới thiệu Q6; Q8/Q10–12
- **Post-quest interaction:** Theo chương/quest, nhắc đường phù hợp
- **Why this NPC owns this service:** Giữ đầu mối truyện, không thêm vendor

### Yên Thảo

- **Vai trò trong truyện:** Dược/thảo mộc, giữ sức
- **Dịch vụ:** Food/HP/MP Potion, phục hồi thông thường
- **Danh mục phụ trách:** Food I–III/HP I–III/MP I–III theo Items
- **Nhận mua đồ từ người chơi:** Sell tab chỉ catalog được phép; General Sell/Q4 ở Bách
- **Vai trò nhiệm vụ:** Q5/Q1 visit
- **Post-quest interaction:** Chuẩn bị Food/thuốc và lời khuyên
- **Why this NPC owns this service:** Chuyên thuốc; Hồi Sinh/Tẩy Mạch đã chuyển sang Mộc theo chỉ đạo mới

### Bách Luyện

- **Vai trò trong truyện:** Thợ rèn/trang bị
- **Dịch vụ:** Buy/Sell, Enhance, Transfer
- **Danh mục phụ trách:** Common I/II, class-gated weapon, Huyền Tinh Thạch; không Crafting mới
- **Nhận mua đồ từ người chơi:** Bag sellable theo policy; quest-bound disabled; Q4 sample đúng step
- **Vai trò nhiệm vụ:** Q3/Q4/Q7/Q1 visit; Q11 restoration direction
- **Post-quest interaction:** Gear/service/preview, không grant lại supplies
- **Why this NPC owns this service:** Đồ/đá/chuyển cấp cùng nghề và recovery sample

### Mộc An — nhà kho/nghỉ

- **Vai trò trong truyện:** Kho/nghỉ, người giữ đồ và bùa tiện ích
- **Dịch vụ:** Storage40/Rest full/Utility Shop/Tẩy Mạch
- **Danh mục phụ trách:** Hồi Sinh Phù1000/Tẩy Mạch Phù1200, giữ effect/stock theo Items
- **Nhận mua đồ từ người chơi:** Sell tab cho utility theo policy; General Sell vẫn Bách
- **Vai trò nhiệm vụ:** Q1 visit
- **Post-quest interaction:** Store/Take/Rest/Buy utility/reset advice
- **Why this NPC owns this service:** Cùng điểm phục hồi/giữ đồ; không Crafting/seasonal hoặc utility mới

### Phong Du — khu Kiếm Thanh Trúc Viện

- **Vai trò trong truyện:** Mentor Kiếm
- **Dịch vụ:** Guidance/class admission/quest manual đúng class
- **Danh mục phụ trách:** Guaranteed manual theo quest; không off-class skill shop
- **Nhận mua đồ từ người chơi:** Không general Sell
- **Vai trò nhiệm vụ:** Q6 talk cả hai mentor, chọn Kiếm/turn-in
- **Post-quest interaction:** Kiếm: next skill; Cung: nhận biết phái/ambient
- **Why this NPC owns this service:** Chuyên môn Kiếm, không bias Q3 hoặc đổi phái

### Diệp Lam — khu Cung Thanh Trúc Viện

- **Vai trò trong truyện:** Mentor Cung
- **Dịch vụ:** Guidance/class admission/quest manual đúng class
- **Danh mục phụ trách:** Guaranteed manual theo quest; không off-class skill shop
- **Nhận mua đồ từ người chơi:** Không general Sell
- **Vai trò nhiệm vụ:** Q6 talk cả hai mentor, chọn Cung/turn-in
- **Post-quest interaction:** Cung: next skill; Kiếm: nhận biết phái/ambient
- **Why this NPC owns this service:** Chuyên môn Cung, ngang hàng trước chọn

### Hạo Vũ

- **Vai trò trong truyện:** Thượng võ/tỷ thí
- **Dịch vụ:** PvP Challenge/result
- **Danh mục phụ trách:** Không item shop mới
- **Nhận mua đồ từ người chơi:** Không
- **Vai trò nhiệm vụ:** Q9 optional
- **Post-quest interaction:** Invite/context Arena vẫn dùng
- **Why this NPC owns this service:** Một đầu mối PvP, không NPC combat mới

**Binding tên:** Bù Nhìn vẫn là một training identity, không thêm variant. Tên hiển thị theo owner ở trên; MapId/QuestId/itemId/group/slot/marker/file/folder giữ ổn định. Q2 dùng Vải Bọc Chuôi để quấn lại chuôi kiếm sắt cũ; không thêm recipe hoặc gear component system.

**NPC menu ownership:** multi-service NPC root hiện Talk/Quest/Shop/Storage/Rest/Enhance/Transfer phù hợp definitions; Shop chỉ Buy/Sell. Một visual Shop/widget kit dùng lại với catalog/controller theo NPC; Storage/Rest/reset/enhance không biến thành Shop tabs. Items sở hữu catalog/sell policy, Runtime sở hữu commands/UI.

Mở NPC context bằng PrimaryAction chỉ mở menu, không tự NpcTalked/grant/turn-in; Talk là option. Input/menu owner: [Runtime](../02-technical/gameplay-runtime.md#active-focus).
