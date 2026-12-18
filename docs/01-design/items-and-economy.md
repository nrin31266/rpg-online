# Huyền Lộ — Trang bị và kinh tế

**Demo offline.** Dùng [vật phẩm và thưởng theo nhiệm vụ](quests-and-narrative.md#quest-rules). Nấm Sương của Q4 là `q_nam_suong` giao Yên Thảo. Mẫu bán cho Bách Luyện và quyền nhận bền vững mô tả bên dưới thuộc thiết kế online. Trong Cài đặt [O], chọn riêng ngưỡng HP, MP và tự ăn. Mặc định tắt. Chỉ dùng khi thấp hơn ngưỡng và còn bình hợp cấp, giữ thời gian hồi như dùng tay. Ăn khi hết hiệu lực và có đồ hợp lệ trong túi. Các lựa chọn áp dụng trong phiên và tạm ngưng khi tỷ thí.

Các số gắn BASELINE/TUNABLE là mốc thử, cần kiểm và hiệu chỉnh khi chơi thật.

**Nguyên tắc hồi Linh lực:** thức ăn là nguồn hồi phục chính khi săn quái lâu; người chơi cần mua và dự trữ. Nếu hồi phục chưa đủ, kiểm và hiệu chỉnh thức ăn trước. Không tự thêm hồi MP miễn phí, đòn đánh phái không tốn MP, giảm chi phí S1/S2 hoặc tự dùng thức ăn.

**Phạm vi:** Danh mục vật phẩm, trang bị, cường hóa/chuyển giao, thức ăn và bình hồi phục, túi/kho, mua bán, đồ rơi, Vàng/Hành Trình và tiền cược PvP.

**Đọc nhanh:** [trang bị](#gear-economy) · [thưởng săn quái](#farm-rewards) · [đồ tiêu hao/tử vong](#consumables-death) · [thao tác hành trang](#inventory-ux-policy).

Tra bảng để lấy chỉ số và giá; các phần sau giải thích quyền sở hữu, nhận đồ và xử lý giao dịch.

Luật liên quan tra ở [mục lục tài liệu](../README.md); kết quả kiểm ở [Kiểm thử và cân bằng](../04-production/playtest-and-balance.md), kế hoạch ở [Kế hoạch triển khai](../04-production/roadmap.md).

<a id="gear-economy"></a>

## Trang bị, đồ rơi và kinh tế

<a id="danh-mục--18-dòng-trang-bị-thường"></a>

## Danh mục — 18 dòng trang bị thường

Sáu ô × ba bậc tạo thành **18 dòng**. Mỗi bậc có hai vũ khí theo phái nên có **21 mẫu thường** (15 món ngoài vũ khí + 3 Kiếm + 3 Cung). Tính cả Khuyết Nhận Kiếm Q3, catalog có **22 mẫu trang bị**. Phẩm chất/cường hóa thuộc từng món người chơi sở hữu; ngoài trang bị, toàn bộ vật phẩm còn lại trong catalog (hồi phục, thức ăn, đá cường hóa, nguyên liệu, sách, vật phẩm nhiệm vụ) đều được gán bậc phẩm chất gốc (`defaultRarity` thuộc 4 bậc Thường/Tốt/Hiếm/Quý hiếm) để hiển thị khung phẩm chất thống nhất trên túi đồ và chi tiết.

**Sáu ô:** Weapon / Vũ khí, Armor / Giáp, Ring / Nhẫn, Necklace / Dây chuyền, JadeCharm / Ngọc bội và SpiritSeal / Pháp ấn. Giáp là một món, đổi cả bộ thân [theo Art](../03-art/art-and-visual-production.md#character-visual-binding). Bộ dữ liệu mẫu chạy thực nằm tại `ArenaItemCatalog` trong [Mẫu gameplay chuẩn Unity](../04-production/gameplay-template.md); backend/PostgreSQL production chưa triển khai.

**Khuyết Nhận Kiếm:** thanh kiếm sắt cũ, lưỡi cùn và mẻ nhẹ. Q3 cấp một lần cho Tân Lữ; basic **0,70 s**. Không có durability, gãy vũ khí hoặc debuff. Món này chỉ cấp qua nhiệm vụ, không mua/bán/rơi/vứt/cường hóa/chuyển giao.

| Bậc | Cấp mặc | Nguồn / giới hạn |
| --- | --- | --- |
| I | Non-weapon Lv 1; Kiếm/Cung Lv 5 sau chọn đúng phái | Shop Common + I drop; quest exceptions ở catalog |
| II | Mọi món Lv 11 | Shop Common + II drop; có thể mua/nhặt từ Ong Lv 10 nhưng chưa mặc |
| III | Mọi món Lv 17 | III drop, không bán shop; Q11 bảo đảm Rare weapon đúng class |

Off-class weapon bán được nhưng không equip; weapon shop chỉ mua khi đã chọn đúng phái. Nguồn gear theo mob/content, không suy từ tên map. Hồi Nguyên Dịch hồi Máu, Tụ Linh Dịch hồi Linh lực. Mạch Hương Bính, Ngũ Hương Nhục và Linh Thảo Phạn lần lượt là bánh, thịt và cơm.

**Bảng Common +0 — BASELINE/TUNABLE (2026-12-01):** mọi món trang bị cộng cả **MaxHP và MaxMP**, kể cả Khuyết Nhận Kiếm. Vũ khí thiên sát thương; Giáp thiên Máu/Linh lực, phòng thủ và cơ động; Nhẫn thiên đánh trúng/chí mạng; Dây chuyền thiên Linh lực và né tránh; Ngọc bội thiên Máu; Pháp ấn thiên Linh lực/chính xác. Các số cần kiểm ở [Playtest](../04-production/playtest-and-balance.md#current-balance-probe). Giá Ngọc bội/Pháp ấn còn OPEN; shop chỉ bán Common.

| Bậc / mẫu | Ô | Chỉ số Common +0 | Cấp mặc / phái | Nguồn | Mua / bán Common, Vàng |
| --- | --- | --- | --- | --- | --- |
| Ngoại lệ — Khuyết Nhận Kiếm | Vũ khí nhập môn | HP 4 / MP 3 / ATK 10 | Q3 / Tân Lữ | Q3 cấp một lần; không rơi | Không mua / không bán |
| I — Bạch Hạc Kiếm | Vũ khí Kiếm | HP 8 / MP 10 / ATK 15 / Chí mạng +0,5 điểm % | 5 / Kiếm | Shop + I drop; Q6 nếu chọn Kiếm | 300 / 75 |
| I — Linh Vũ Cung | Vũ khí Cung | HP 8 / MP 10 / ATK 15 / ACC 10 | 5 / Cung | Shop + I drop; Q6 nếu chọn Cung | 300 / 75 |
| I — Hắc Giáp | Giáp | HP 85 / MP 32 / DEF 8 / tốc chạy +2% | 1 / mọi phái | Shop + I drop; Q4 guaranteed | 220 / 55 |
| I — Thanh Phong Giới | Nhẫn | HP 6 / MP 8 / ACC 6 / Crit 1% | 1 / mọi phái | Shop + I drop; Q7 nếu thiếu | 140 / 35 |
| I — Thanh Phong Liên | Dây chuyền | HP 10 / MP 22 / EVA 5 | 1 / mọi phái | Shop + I drop | 160 / 40 |
| II — Trấn Ma Kiếm | Vũ khí Kiếm | HP 18 / MP 18 / ATK 28 / Chí mạng +0,5 điểm % | 11 / Kiếm | Shop + II drop | 650 / 162 |
| II — Phá Vân Cung | Vũ khí Cung | HP 18 / MP 18 / ATK 28 / ACC 18 | 11 / Cung | Shop + II drop | 650 / 162 |
| II — Xích Diệm | Giáp | HP 180 / MP 60 / DEF 16 / tốc chạy +4% | 11 / mọi phái | Shop + II drop | 500 / 125 |
| II — Lăng Vân Giới | Nhẫn | HP 14 / MP 14 / ACC 10 / Crit 1,5% | 11 / mọi phái | Shop + II drop | 330 / 82 |
| II — Lăng Vân Liên | Dây chuyền | HP 22 / MP 40 / EVA 8 | 11 / mọi phái | Shop + II drop | 330 / 82 |
| III — Huyền Diễm Kiếm | Vũ khí Kiếm | HP 28 / MP 26 / ATK 40 / Chí mạng +1,5 điểm % | 17 / Kiếm | III drop / Boss; Q11 Rare nếu chọn Kiếm | Không mua / 450 |
| III — Tru Tà Cung | Vũ khí Cung | HP 28 / MP 26 / ATK 40 / ACC 26 | 17 / Cung | III drop / Boss; Q11 Rare nếu chọn Cung | Không mua / 450 |
| III — Kim Long | Giáp | HP 260 / MP 96 / DEF 24 / tốc chạy +6% | 17 / mọi phái | III drop / Boss | Không mua / 350 |
| III — Huyền Ấn Giới | Nhẫn | HP 22 / MP 22 / ACC 15 / Crit 2% | 17 / mọi phái | III drop / Boss | Không mua / 225 |
| III — Huyền Ấn Liên | Dây chuyền | HP 34 / MP 60 / EVA 12 | 17 / mọi phái | III drop / Boss | Không mua / 225 |
| I — Thanh Phong Ngọc Bội | Ngọc bội / JadeCharm | HP 20 / MP 6 / DEF 2 | 1 / mọi phái | Target Shop + I drop | OPEN |
| II — Lăng Vân Ngọc Bội | Ngọc bội / JadeCharm | HP 45 / MP 12 / DEF 4 | 11 / mọi phái | Target Shop + II drop | OPEN |
| III — Huyền Ấn Ngọc Bội | Ngọc bội / JadeCharm | HP 70 / MP 18 / DEF 6 | 17 / mọi phái | Target III drop | OPEN |
| I — Thanh Phong Pháp Ấn | Pháp ấn / SpiritSeal | HP 8 / MP 14 / ACC 4 | 1 / mọi phái | Target Shop + I drop | OPEN |
| II — Lăng Vân Pháp Ấn | Pháp ấn / SpiritSeal | HP 18 / MP 26 / ACC 8 | 11 / mọi phái | Target Shop + II drop | OPEN |
| III — Huyền Nguyên Pháp Ấn | Pháp ấn / SpiritSeal | HP 28 / MP 38 / ACC 12 | 17 / mọi phái | Target III drop | OPEN |

Bộ đủ mọi ô dùng làm mốc benchmark; người chơi có thể thay từng món. Vũ khí Rare II +6 đã kích Tinh Hoa I có thể vượt Common III +0 về sát thương; có thể giữ món II đã đầu tư trước khi chuyển sang III.

Khi rơi trang bị, chọn đều giữa các ô hợp lệ. Nấm Lv 2 / Sói Lv 4 chỉ có năm ô ngoài Vũ khí; nguồn đủ trang bị có sáu ô. Khi trúng Vũ khí, chia đều Kiếm/Cung.

| Ô trang bị | Chỉ số chịu phẩm chất | Tinh Hoa I tại +4 | Tinh Hoa II tại +8 (chỉ bậc III) |
| --- | --- | --- | --- |
| Vũ khí | HP / MP / ATK; thêm ACC nếu là Cung | +28 Sát thương, +8% Công | +65 Sát thương, +18% Công, +12 điểm % Chí mạng |
| Giáp | HP / MP / DEF | +32 Phòng thủ, +140 Máu | +80 Phòng thủ, +360 Máu, +28 Né tránh |
| Nhẫn | HP / MP / ACC | +10 điểm % Chí mạng, +35 Chính xác | +20 điểm % Chí mạng, +85 Chính xác, +45 Sát thương |
| Dây chuyền | HP / MP / EVA | +90 Linh lực, +36 Né tránh | +220 Linh lực, +95 Né tránh, +8 điểm % Chí mạng |
| Ngọc bội | HP / MP / DEF | +160 Máu, +22 Phòng thủ | +420 Máu, +60 Phòng thủ, +10% Công |
| Pháp ấn | HP / MP / ACC | +45 Chính xác, +55 Linh lực | +110 Chính xác, +140 Linh lực, +14% Công |

Rarity Common 1 / Uncommon 1,08 / Rare 1,16 / Epic 1,25 nhân theo cột chỉ số chịu phẩm chất (với trang bị); cả 57 vật phẩm trong catalog (`ArenaItemCatalog`, gồm đủ 8 vật phẩm nhiệm vụ `q_vai_boc_chuoi`, `q_nam_suong`, `q_dau_troc_khi`, `q_vat_chung_doat_mach`, `q_nguyen_lieu_co_an` và `q_manh_tran_an_1..3` đều đánh dấu `QuestBound` không bán/gửi kho) đều mang một trong 4 bậc này để render đồng bộ `rarityFrame` trong ô túi đồ và bảng chi tiết. Chí mạng gốc của Kiếm/Nhẫn và tốc chạy Giáp giữ nguyên. Weapon và Armor đổi hình nhân vật; bốn ô còn lại chỉ đổi chỉ số và icon.

GEAR-01/LOOT-01 cần đo lại TTK, sustain, thu nhập và tỷ lệ theo ô với bảng sáu ô. Mẫu có giá OPEN chưa lên loot/shop production. Giữ trọng số nhóm loot hiện hành cho tới khi có kết quả đo.

**Một bảng cường hóa chung cho sáu ô.** Bậc I dùng +0..+4, bậc II +0..+6, bậc III +0..+8. Xác suất/chi phí là BASELINE để kiểm trong game. Thất bại giữ cấp và vẫn tiêu Vàng/Huyền Tinh Thạch. Tinh Hoa là phần kích ẩn cố định theo ô, cho xem trước trong tooltip khi còn khóa; hai mốc cộng dồn khi đã mở.

Cùng cấp + dùng cùng hệ số ở mọi bậc; bậc chỉ đổi chỉ số gốc và trần.

| Cấp đạt | Tỉ lệ thành công | Vàng / lần | Huyền Tinh Thạch / lần | Hệ số ATK / HP / MP / DEF | Mốc mở |
| --- | ---: | ---: | ---: | ---: | --- |
| +0 | — | — | — | 1,00 | — |
| +1 | 100% | 100 | 1 | 1,15 | — |
| +2 | 90% | 200 | 1 | 1,32 | — |
| +3 | 80% | 350 | 2 | 1,52 | — |
| +4 | 65% | 550 | 3 | 1,78 | Tinh Hoa I, mọi bậc |
| +5 | 45% | 850 | 5 | 2,06 | Bậc II/III |
| +6 | 35% | 1.300 | 7 | 2,38 | Bậc II/III |
| +7 | 25% | 2.000 | 10 | 2,74 | Chỉ bậc III |
| +8 | 15% | 3.200 | 14 | 3,16 | Tinh Hoa II, chỉ bậc III |

Thứ tự tính từng món: ATK/HP/MP/DEF gốc × hệ số phẩm chất × hệ số cường hóa; ACC/EVA gốc (gồm ACC Cung) thuộc cột chỉ số chịu phẩm chất chỉ × hệ số phẩm chất, **không** × hệ số cường hóa; Chí mạng gốc của Kiếm/Nhẫn và tốc chạy Giáp giữ nguyên. Sau đó cộng riêng theo cấp: Vũ khí +1 điểm % Chí mạng; Nhẫn +4 ACC và +1,5 điểm % Chí mạng; Dây chuyền +6 EVA; Pháp ấn +5 ACC. Vũ khí có ATK% cộng thêm +2,5 điểm % ATK mỗi cấp.

Cộng Tinh Hoa I/II (cụm thuộc tính ẩn +4 / +8) vào chỉ số tương ứng sau phép nhân. Hai mốc cộng dồn cùng các bonus theo cấp. Ở Lv 20 với đủ sáu món III +8, Cung đạt **77%** và Kiếm đạt **78,5% chí mạng** trước buff. Đây là mốc cân bằng của bản mẫu, cần đo TTK và nhịp kiếm đồ khi chơi.

Cộng các món với nền nhân vật và điểm thuộc tính; cuối cùng mới áp nội tại nền tảng Kiếm/Cung một lần. Tốc chạy cộng tuyến tính: `MoveSpeedMultiplier = 1 + 0,0005 × AGI + Giáp%/100`; không nhân lại theo phẩm chất/cường hóa. Giữ số lẻ nội bộ, chỉ làm tròn khi UI/sát thương cần. Tinh Hoa tính từ cấp item, không cộng dồn lại khi mặc hoặc tải save.

Ca kiểm từ +0 tới trần từng bậc nằm tại [Kiểm thử và cân bằng](../04-production/playtest-and-balance.md#gear-upgrade-values).

**Ví dụ kiểm chứng:** Kim Long Rare III +8 có HP = 260 × 1,16 × 3,16 + 140 + 360 = **1.453,056**. MP = 96 × 1,16 × 3,16 = **351,8976**. DEF = 24 × 1,16 × 3,16 + 32 + 80 = **199,9744**, kèm Né tránh +28 từ Tinh Hoa II. Tốc chạy từ Giáp vẫn **+6%**. Cộng vào nền nhân vật trước khi áp Kiếm Cốt. Preview, stat panel và save load dùng cùng evaluator.

## Chuyển giao cường hóa — P0 tại Bách Luyện

Người chơi chọn **đồ nguồn + đồ đích đã sở hữu**, khác instance, cùng ô, đều ở trong túi (tháo món đang mặc trước). Vũ khí phải cùng loại Kiếm/Cung, đúng phái; nhân vật phải đủ cấp mặc đồ đích. Khuyết Nhận Kiếm, bí kíp, vật phẩm nhiệm vụ và đồ đang ràng buộc hướng dẫn không dùng được. Đích giữ nguyên template, phẩm chất và instanceID; nguồn bị tiêu, không sao chép trang bị hay phẩm chất.

| Kiểu chuyển | Điều kiện bậc | Cấp đích sau chuyển | Chi phí |
| --- | --- | --- | --- |
| Đổi món trong cùng bậc, thường để lên phẩm chất | I→I, II→II hoặc III→III | max(cấp đích, cấp nguồn) | 800 Vàng; không Huyền Tinh Thạch |
| Sang bậc kế tiếp | I→II hoặc II→III; không nhảy I→III | max(cấp đích, cấp nguồn) | 500 Vàng + 2 Huyền Tinh Thạch |

Nếu cấp đích không tăng, từ chối trước khi tiêu gì; cấp chuyển không được vượt trần bậc đích. Đường nâng dễ nhớ: **I +4 → II +4 → II +6 → III +6 → III +8**. Không tạo vật phẩm chuyển giao. Preview nêu nguồn sẽ mất, Vàng/đá, chỉ số đích trước/sau và trạng thái hai Tinh Hoa. Tiêu nguồn, trả chi phí, cập nhật đúng instance đích và lưu cùng một giao dịch; replay/reconnect trả kết quả cũ, không trừ hai lần.

Tinh Hoa luôn tính từ cấp đích sau commit, không copy giá trị cộng từ nguồn. Không bán nguồn trong cùng giao dịch. Evidence chi phí tại [Kiểm thử và cân bằng](../04-production/playtest-and-balance.md#economy-analysis).

<a id="regular-loot-outcome"></a>

**Luồng đồ rơi — USER-APPROVED direction (cập nhật 2026-12):** mỗi Normal/Linh non-boss death tạo **0..1 regular physical outcome** trong shared world thuộc nhóm **`Potion / Huyền Tinh Thạch / Gear`** (không rơi rác `Material` thường để người chơi không phải nhặt đồ tạp đi bán). **Gold và EXP cộng thẳng tự động** (`auto-credit`) ngay khi hạ quái hợp lệ kèm chữ nổi `+Vàng` và toast gom tổng. Roll `q` có item hay None; một stack quantity>1 vẫn là một outcome; unique gear quantity 1.

Không dùng fixed-order first-success khiến category cuối bị bias. q/weights/quantities/rarity exact **TUNABLE**, chưa lấy rates cũ làm production weights.

| Channel | Normal | Linh Biến | Boss — giữ một shared pile |
| --- | --- | --- | --- |
| Gold / EXP | Cộng thẳng theo mobL + contribution (`BaseGold` × factor) | Base ×3; luôn có Gold budget cho eligible recipient | **0 direct Gold / 0 EXP** |
| Regular physical | q_N, chọn tối đa một Potion / Huyền Tinh Thạch / Gear hoặc None (không rơi Material tạp) | q_L > q_N, quality/rarity profile tốt hơn; vẫn tối đa một outcome | Không áp non-boss cap |
| Boss Potion | — | — |50%, III2–3; HP/MP50–50 |
| Boss Stone | — | — |Guaranteed5–8 |
| Boss Gear | — | — |Rare40/Epic8/None52%, tối đa1 |
| Hồi Sinh Phù | — | — |30%,1 |
| Kim Nguyên Bảo | — | — |Guaranteed3–5, sell250/thỏi |
| Personal quest RNG | Optional tối đa một món/eligible recipient/active mob-collection objective khi success | Độc lập regular outcome, không shared competition | Q12 credit giữ, không thêm quest loot channel |

Linh Gold guarantee là **reward profile/budget**, không tự minimum1: công thức floor theo contribution/level vẫn có thể cho recipient lượng0. Nếu muốn minimum1 phải review budget riêng (**OPEN**), không đổi rounding. Linh Potion membership là pool direction, exact weight có thể0 hoặc >0 cần tune; không tự suy tier income đã được giữ.

**Boss unchanged:** counts uniform inclusive, channels independent, gear exclusive. Thỏi thành currency sau pickup+Sell, không auto-credit/shop buy. Không normal level penalty; Q12 turn-in Gold riêng một lần, không pile thêm. Source/band/slot pool giữ bảng bên dưới.

<a id="farm-rewards"></a>

**Normal / Linh Biến EXP / Gold — one budget / death:** snapshot Contribution = ActualHpLost / RuntimeMaxHP theo characterId, level trước reward, MapId / position / alive / connected và lastDamageAt. Recipient cần damage>0, sameMap, alive / connected, distance ≤ AssistRadius 8 u và đã gây direct / DoT damage trong 10 s trước death (BASELINE / TUNABLE). Không Party requirement.

`Reward = floor(BaseReward * Contribution * LevelRewardFactor)` cho EXP và Gold riêng;

BaseReward đã có variant multiplier. **Không normalize / redistribute** phần người bị loại; sum reward không vượt budget. Không dùng threshold 20% quest cho EXP / Gold. Gold auto-credit / coin burst local; Boss không dùng pipeline này.

| Chênh lệch tuyệt đối | Hệ số thưởng — TEST / TUNABLE | Regular physical set / Journey |
| --- | ---: | --- |
| `abs(PlayerLevel−MobLevel) ≤ 3` | 1,00 | Đủ điều kiện thưởng; roll profile thường, Journey khi đủ participation |
| `abs(PlayerLevel−MobLevel) ≥ 4` | 0 | EXP / Gold / regular loot / Journey kill = 0 |

Áp riêng từng recipient, snapshot trước level-up, đối xứng cả player quá cao lẫn quá thấp; không có tầng nửa thưởng hay gate RNG theo level. Lv 20 EXP luôn0, Gold/loot/Journey vẫn hợp lệ. Quest/supply/evidence xét riêng các mục liên quan, vẫn làm quest muộn. Reward eligibility hiển thị tooltip/reject feedback khi cần, không spam trên mọi nameplate; level/quest/Linh/Boss cues giữ vai trò riêng.

**Physical loot Normal / Linh Biến:** roll tối đa một shared regular outcome / death, không personal sets. TopDamage là highest ActualHpLost trên entire life ledger, tie characterId; nếu TopDamage factor = 0 thì **không roll regular physical set**, không fallback người thứ hai. TopDamage đủ điều kiện thì roll profile bình thường nguyên quantity; không gate RNG theo level.

TopDamage absent / dead không chuyển priority; owner window có thể không ai nhặt, deadline vẫn chạy. Quest tutorial supply tách khỏi regular set.

| Từ deathUtc | Normal / Linh Biến 60 s | Boss 90 s |
| --- | --- | --- |
| Owner window | 0–8 s TopDamage | 0–12 s TopDamage |
| Contributor window | 8–20 s: snapshot contributors ≥ 5% và farm factor>0 | 12–30 s: snapshot Boss contributors ≥ 10% |
| Shared pickup | 20–60 s eligible-FFA, không cần damage nhưng own level factor>0 | 30–90 s FFA, không normal level penalty |
| Expiry | 60 s despawn | 90 s despawn |

Mọi pickup verify sameMap / alive / distance ≤ 1,5 u, instance / capacity và quyền theo window; normal contributor window còn cần snapshot alive/connected/radius/participation như EXP/Gold. **Level eligibility khi pickup:** người có trong death ledger dùng level đã chụp trước reward cho cả ba windows; người đến sau không có ledger dùng level hiện tại.

Lên cấp từ chính kill không làm mất quyền nhặt món đã roll; các kiểm tra alive/MapId/distance/capacity tại pickup vẫn bắt buộc.

Eligible-FFA cố ý cho người đến sau nhặt đồ level-hợp lệ, không cho họ EXP / Gold / quest credit. Timers không reset khi owner chết / reconnect / rời map. Một item chỉ một claim; bag đầy không consume item (giữ nguyên trên đất và hiện phản hồi “Túi đầy!”). Boss pile / thỏi theo channel table trên.

**Hiển thị đồ rơi (`ItemMap`) và giới hạn vùng:** mỗi map/zone giới hạn tối đa **100** vật phẩm rơi đang tồn tại cùng lúc; vị trí rơi được dò đáp xuống mặt đứng hợp lệ để không lơ lửng ngoài mép sàn. Phía Client hiển thị theo vòng đời 3 pha chuẩn NSO: `PopIn` (nhảy vòng cung xuất hiện) → `Resting` (nhấp nhô tại chỗ) → `FlyToPicker` (bay về phía nhân vật khi nhặt thành công). Khi nhiều mục tiêu chồng vùng bấm/phím tương tác `E`, ưu tiên cố định: **`NPC → GroundItem → Interactable → Mob`**.

**Source table — canonical mob/content → gear/potion/quest sample.** Gear success +0; Linh kế thừa band/slot pool của base identity, nhưng dùng Linh rarity profile. Potion column là tier có thể rơi ở channel Potion; Food là tier chuẩn bị phù hợp, chỉ mua chứ không drop. Use/equip gates vẫn theo item (Potion/Food I 1, II 10, III 15), không theo map mở sớm.

Quái thường/Linh Biến không còn rơi rác `Material` để bán kiếm Vàng; mẫu **Nấm Sương (`mat_nam_suong`)** chỉ rơi duy nhất trong Q4 hướng dẫn bán cho Bách Luyện, còn vật phẩm nhiệm vụ Q8/Q10/Q11 chỉ rơi riêng (`SpawnQuestDrop`, `IsQuestItem = true`) khi đang ở bước nhiệm vụ tương ứng và bị tiêu thụ khi trả/phục hồi ấn.

| Mob / content | Gear band / slot pool | Potion / Food tier | Vật phẩm nhiệm vụ (chỉ rơi khi active quest) | Rarity profile |
| --- | --- | --- | --- | --- |
| Nấm Yêu Lv 2 | I / 5 non-weapon | I | Q4 sample: Nấm Sương (`mat_nam_suong`, chỉ bước Q4) | Normal; không Linh |
| Sương Lang Lv 4 | I / 5 non-weapon | I | — | Normal; không Linh |
| Trúc Giáp Thú Lv 8 | I / 6 slots | I | Q8: Dấu Trọc Khí (`q_dau_troc_khi`) | Normal hoặc Linh |
| Huyền Nhãn Phong Lv 10 | II / 6 slots | II | — | Normal hoặc Linh |
| Đoạt Mạch Tặc Lv 13 | II / 6 slots | II | Q10: Vật Chứng Đoạt Mạch (`q_vat_chung_doat_mach`) | Normal hoặc Linh |
| Xích Nham Lực Sĩ Lv 16 | II / 6 slots | III | Q11: Nguyên Liệu Cổ Ấn (`q_nguyen_lieu_co_an`) | Normal hoặc Linh |
| Cổ Ấn Đao Vệ Lv 20 | III / 6 slots | III | — | Normal hoặc Linh |
| World Boss Lv 20 | III / 6 slots | III | Kim Nguyên Bảo theo channel table (bán lấy Vàng) | Boss |
| Quest source exceptions | Q3/Q4/Q6/Q7 và restored fragments Q11 là staged/tutorial supply | Theo Quest owner | Q2 `q_vai_boc_chuoi` (giá binh khí) + Q8/Q10/Q11 dùng `SpawnQuestDrop` | Mob collection RNG; tutorial/NPC grant deterministic |

Quest evidence không dùng Trade Material đã farm; tooltip material “Vật liệu giao dịch — có thể bán”. Huyền Tinh Thạch không có tier riêng. Source Nấm / Sói Lv 4 loại Weapon ở **mọi map**, không dùng MapId để thay slot pool.

**Vendor economy — BASELINE / TUNABLE:** ItemDefinition buyPrice optional / sellValue explicit. Rarity sell Common 1 / Uncommon 1,5 / Rare 2 / Epic 3 trên Common sell, floor một lần; enhance không tăng sell / hoàn resource. Các supply khác sell = floor(buy × 0,25); drop-only không fake buyPrice. Shop stock vô hạn.

**Boss contributor / quest / Journey:** ≥ 10% RuntimeBossMaxHP (release 3.200; demo 12.800 → 1.280), connected / sameMap / insideBossCombatArea tại death; corpse trong area hợp lệ, về làng / disconnect thì không. Q12 dùng active-step damage, không hồi tố; tối đa 10 recipients có thể đạt threshold trên full-health life. Contributor không tạo personal pile.

Quest credit/predicates theo [Quest owner](quests-and-narrative.md#quests-story), độc lập EXP / Gold>0. Normal contributor pickup 5% theo cùng eligibility. Journey normal 5 / Linh 100 cho regular recipient ≥ 20%, nhân own level factor / floor; Boss 500 / deathID cho qualifying 10%; quest 150 / chapter 300 một lần, PvPwin 200 / matchID. Không claim points bằng pickup.

Inventory ban đầu **60 slots — LOCKED**, Storage giữ 40. Không expansion/VIP/mua ô/nâng túi P0. [Inventory contract](#inventory-contract) sở hữu stack và item classification. Pickup phải fit toàn amount sau merge; thất bại giữ nguyên ground/entitlement. Bag 60/60 vẫn nhận được item vào compatible stack còn trong technical bound.

Ground thường/Linh 60 s, Boss 90 s giữ nguyên; personal quest representation có TTL hữu hạn riêng còn TUNABLE. Unequip cần capacity, không bán equipped.

Turn-in mô phỏng consume đúng collection items rồi merge reward, tính X ô còn thiếu trên net inventory. Thiếu thì báo “Cần X ô trống trong hành trang”, giữ READY_TO_TURN_IN; không consume vật phẩm / trao một phần reward / set Completed. Vàng / EXP / story / Journey không cần slot; retry không nhận lặp.

Yên Thảo bán Food/HP/MP Potion; Bách Luyện bán Common I/II, Huyền Tinh Thạch **800 Vàng**, General Sell/Enhance/Transfer và Q4 sample; Mộc An sở hữu Utility Shop Hồi Sinh Phù/Tẩy Mạch Phù cùng Storage40/Rest. Giá/effect hiện hành giữ nguyên. Q9 không gear-exclusive, skip không mất nâng slot. Một tiền tệ Vàng.

Split/Sort-Merge/Discard đã chốt UX/policy trong [inventory contract](#inventory-ux-policy) và triển khai trên bản mẫu `Assets/Gameplay/`; tính năng khóa bảo vệ trang bị mở rộng vẫn giữ ở P1.

> **Đọc sâu:** [Playtest & Balance — kinh tế và enhance](../04-production/playtest-and-balance.md#economy-analysis)

---

<a id="consumables-death"></a>

## Vật phẩm tiêu hao và tử vong

Nhân vật không tự hồi khi thiếu thức ăn. Thức ăn là nguồn hồi phục chính: mỗi 0,5 giây (nhịp chuẩn NSO/mục tiêu; bản mẫu hiện tại trên `Assets/Gameplay/` tạm dùng nhịp `1,0 s` kèm bảng hồi tương ứng để giữ ổn định bộ test hiện có và sẽ đồng bộ đồng thời catalog + test ở lượt cân bằng kế tiếp) hồi một lượng HP và MP cố định, tối đa tới đầy, kéo dài 30 phút. Chỉ thức ăn bậc/cấp cao hơn mới thay thế món cũ (cập nhật thời hạn 30 phút); khi đang có thức ăn cùng cấp hoặc cao cấp hơn còn hiệu lực, việc ăn thêm thức ăn cùng cấp hoặc cấp thấp hơn bị từ chối rõ lý do và không tiêu hao vật phẩm. Bị đánh vẫn tiếp tục hồi. Bình dùng để cứu nguy. Nghỉ tại Mộc An ở Vân Khê Thôn hồi đầy HP/MP.

| Item | Lv | Hiệu quả | Giá Vàng |
| --- | ---: | --- | ---: |
| Mạch Hương Bính | 1 | Mỗi 1 s +10 HP, +6 MP | 150 |
| Ngũ Hương Nhục | 10 | Mỗi 1 s +20 HP, +12 MP | 400 |
| Linh Thảo Phạn | 15 | Mỗi 1 s +32 HP, +18 MP | 700 |
| Hồi Nguyên Dịch I / II / III | 1 / 10 / 15 | Hồi 55 / 75 / 100% MaxHP (hồi ngay 35% + hồi dần trong 3 s) | 80 / 220 / 480 |
| Tụ Linh Dịch I / II / III | 1 / 10 / 15 | Hồi dần 30 / 45 / 60% MaxMP trong 3 s (mỗi 0,5 s/nhịp) | 80 / 220 / 480 |
| Hồi Sinh Phù | 1 | Tại chỗ 50% HP / MP + 2 s invulnerable | 1.000 |
| Hồi Thành Phù | P1 | Cast 3 s về làng; damage hủy cast | 150 |
| Na Di Phù | P1, hướng tạm chốt | Dịch chuyển nhanh tới vùng đã mở; dùng không giới hạn khi còn hạn | Chưa chốt |

<a id="pvp-online"></a>
**Cược tỷ thí 1v1 Online** — Cả hai phải ở Vân Khê Thôn. Mời từ menu người chơi hoặc đứng gần Hạo Vũ để chọn đối thủ. Mỗi bên cược **1.000–10.000 Vàng**, tăng từng **1.000 Vàng**. Người được mời phải chấp nhận đúng mức đó. Hai người chênh không quá 5 cấp; đấu một hiệp. Lời mời hết hạn sau 20 s.

Trước khi bắt đầu, giao diện ghi rõ cược của mỗi người, tổng quỹ cược, phí và trạng thái tạm giữ. Backend kiểm đủ tiền và tạm giữ cược của cả hai trong cùng một giao dịch. Chỉ khi thành công, Game Server mới tạo MatchId, đếm ngược và mở trận; thất bại không được trừ riêng tiền của một bên. Kết thúc trận, hai người trở về Vân Khê Thôn.

**Kết quả và tiền:** Hạ đối thủ HP = 0 hoặc đối thủ disconnect **sau khi Active** thì thắng; người disconnect trước bị FORFEIT. Nếu cả hai mất kết nối trong cùng một tick mà không xác định được ai trước, hoặc Game Server/backend/system lỗi làm trận bị abort, xử **SYSTEM_ABORT**, hoàn **100%** cho cả hai, không phí và không xử thua. Xử lý đủ các đòn đã đến thời điểm gây sát thương trong tick cuối. Nếu cả hai cùng về 0 HP trong một tick hoặc hết 120 s mà cả hai còn sống thì **Hòa**, không so HP hay %HP. Đầu hàng khi đang giao đấu tính như ngắt kết nối sau Active.

Disconnect trước Active/khi còn đếm ngược, hết lời mời hoặc không thể bắt đầu thì hủy và hoàn **100% cược cho mỗi người**. Trận có người thắng (kể cả FORFEIT): hệ thống giữ **10% tổng pot**, người thắng nhận **90% tổng pot**. Hòa: mỗi người nhận lại **90% cược của chính mình**, mỗi người mất 10%.

Chỉ ASP.NET Core 8 quyết định số Vàng escrow/settlement và commit một lần theo MatchId; Game Server chỉ quyết định kết quả realtime.

Với cược 1.000 mỗi người: pot 2.000; thắng nhận 1.800, phí 200; hòa mỗi người nhận 900; SYSTEM_ABORT mỗi người nhận 1.000.

<a id="quick-items"></a>

**Chọn bình nhanh:** QuickHP/QuickMP dùng bình bậc thấp nhất đang có, đủ cấp dùng và đủ bù lượng HP/MP thiếu. Nếu không bình nào đủ bù, chọn bậc cao nhất hợp lệ. Máy chủ kiểm túi, cấp, số lượng và hồi chiêu; nhân vật đã chết hoặc đã đầy thì từ chối và không tiêu bình.

**Ngoại lệ hướng dẫn Q6:** khi hướng dẫn dùng bình MP đã bắt đầu nhưng chưa hoàn thành, QuickMP ưu tiên Tụ Linh Dịch I dự trữ Q6 nếu còn dùng được. Uống bất kỳ bình MP hợp lệ nào cũng hoàn thành hướng dẫn; sau đó dùng quy tắc chọn bậc chung. Bình dự trữ chỉ được cấp một lần. Hướng dẫn này không chặn trả Q6 hoặc mở map; [chi tiết trạng thái](quests-and-narrative.md#mp-potion-onboarding) dành cho triển khai.

**Dùng thức ăn:** QuickFood ưu tiên bậc cao nhất hợp cấp (và cao hơn thức ăn đang kích hoạt nếu có); nếu đang có thức ăn cùng cấp hoặc bậc cao hơn còn hiệu lực, hệ thống báo không dùng được và không tiêu hao vật phẩm, không cộng dồn. QuickHP/QuickMP chỉ dùng bình, không chọn kỹ năng.

Gợi ý dùng bình xuất hiện khi thực sự thiếu MP và hiển thị đúng phím đang gán. Nếu thức ăn đã hồi đầy, đợi lần thiếu tiếp theo; không dừng thức ăn hoặc tiêu bình giả. Quy tắc một mục tiêu tương tác tại một thời điểm do [Runtime](../02-technical/gameplay-runtime.md#active-focus) quản lý. [Tự tiếp cận mục tiêu không kích hoạt lối chuyển map](combat-and-character.md#pending-cast).

<a id="timed-fast-travel"></a>

## Na Di Phù — dịch chuyển có thời hạn

**Hướng tạm chốt:** vật phẩm mua bằng Vàng để giảm thời gian chạy lại trên các map rộng, dài. **Còn hạn thì dùng không giới hạn; mỗi chuyến không tiêu một lá và không trừ lượt.** Hết hạn thì không bắt đầu chuyến mới. Đây là hạn sử dụng của vật phẩm, không phải giới hạn mua theo ngày.

Mộc An bán trong nhóm vật dụng P1. Thời lượng, giá, mốc tính hạn từ lúc mua hay kích hoạt, và cách mua tiếp/gia hạn còn **OPEN**; không tự đặt gói ngày/tuần hoặc cộng dồn thời gian. Giao diện cũng **OPEN**: dùng phù rồi chọn điểm đến, hoặc chọn trên bản đồ khi có phù còn hạn. Mở giao diện, xem điểm đến hay hủy chọn không trừ thêm phí; thời hạn vẫn trôi theo thời gian thực.

Điểm đến và điều kiện chuyển vùng theo [World](world-and-content.md#fast-travel). Máy chủ kiểm hạn thực và điều kiện chuyển map khi xác nhận; giao diện chỉ hiển thị thời gian còn lại. Chuyến đã được máy chủ chấp nhận xử lý một lần theo transaction chuyển map; hết hạn sau đó không kéo người chơi trở lại hoặc trừ thêm phí. Chưa triển khai hoặc nghiệm thu tính năng này; không phụ thuộc để hoàn thành Q1–Q12.

<a id="food-state-và-potion-feedback"></a>

<a id="thức-ăn-state-và-bình-hồi-phục-phản-hồi"></a>

## Trạng thái thức ăn và phản hồi khi dùng bình

Food icon cho biết active/absent, remaining duration, cảnh báo gần hết và thông báo expiry. Thiếu MP nêu reason rõ và gợi chuẩn bị Food/bình phù hợp; không tự mua hay dùng Food. Warning threshold còn TUNABLE qua usability review. Hồi phục Potion đã accepted do Game Server phát ngay; reject đầy HP/MP/dead/quota/CD không tiêu item.

Persistence chi tiết thuộc [Online & Persistence](../02-technical/online-and-persistence.md#potion-durability).

<a id="natural-linh-budget"></a>

## Ngân sách thưởng của Linh Biến

Mỗi natural Linh life dùng một death budget theo profile; quest không force/retry roll hoặc tạo budget thêm. Quest RNG outcome/entitlement độc lập, recovery không reroll regular loot hay thêm Gold/EXP/Journey. World cap/lifecycle tại [World](world-and-content.md#linh-bien).

<a id="a03"></a>

<a id="a03--quyết-định-liên-quan"></a>

<a id="a03--vai-trò-sáu-ô-trang-bị"></a>

## A03 — Vai trò sáu ô trang bị

**A03** — GEAR-01 / BAL-01 / LOOT-01: kiểm sáu ô, HP/MP trên mọi món và bonus tốc chạy cố định từ Giáp. Nhẫn, Dây chuyền, Ngọc bội và Pháp ấn là các ô chỉ số/icon.

Mọi loại Hồi Nguyên Dịch dùng chung hiệu lực hồi nhanh HP (**3 s**, hồi ngay 35% tổng lượng ở nhịp đầu rồi chia đều các nhịp 0,5 s, hiện icon kèm đồng hồ cạnh Thức ăn); mọi loại Tụ Linh Dịch dùng chung hiệu lực hồi dần MP (**3 s**, mỗi 0,5 s/nhịp, hiện icon cạnh Thức ăn). Sau khi hết hiệu lực 3 s chỉ khóa ngắn **0,5 s** trước lần uống kế tiếp (tổng chu kỳ 3,5 s). Hai nhóm **tách nhau**: dùng HP không khóa MP và ngược lại. Không có hồi chiêu riêng từng bậc bình.

Tẩy Mạch Phù: 1.200 Vàng tại Mộc An, stock vô hạn. Gameplay reset giữ class/level/gear/quest/learned skills theo Combat owner.

Food tạm ngừng hồi HP/MP khi actor đang gục nhưng **giữ nguyên thời hạn còn lại qua lần tử vong** để tiếp tục hồi sau khi hồi sinh. Online giữ hạn dùng thực khi đăng xuất hoặc mất phiên. Thời gian vẫn trôi khi vắng mặt, không cộng bù HP hay MP. Xem [cơ chế lưu](../02-technical/online-and-persistence.md#profile-authority).

<a id="inventory-contract"></a>

<a id="inventory-capacity-stack-và-item-classification"></a>

<a id="inventory-sức-chứa-stack-và-item-classification"></a>

## Túi, kho, chồng vật phẩm và quyền thao tác

**LOCKED:** 60 ô ban đầu, kể cả vật phẩm thu thập nhiệm vụ; không reserve quest slots. **STRONG DIRECTION:** cùng identity và stack-compatible dùng chung ô, không low gameplay cap 20/99/999. Không gọi stack vô hạn. Storage vẫn 40 ô, dùng cùng stack rules; không thay capacity Storage hoặc mở Trade P0.

**Technical bound — BASELINE kỹ thuật đề nghị, cần parity test trước wire/DB schema:** quantity của một stack là integer `1..2_147_483_647` (int32 signed dương); request quantity cũng trong miền này, không float/âm/0. Tính tổng/merge và `unitPrice × quantity` bằng checked int64; reject overflow/currency out-of-bound trước mutation. Chọn wire/DB type cụ thể ở G-D, không tạo SQL schema bằng quyết định này.

Gold bound riêng phải được kiểm ở G-B/G-D, không suy Gold là int32 từ prototype. Tại giới hạn kỹ thuật, phần dư có thể sang stack tương thích mới nếu đủ ô; không fit toàn amount thì reject toàn lệnh. Không silently clamp, wrap hoặc mất phần dư. UI formatter rút gọn có tooltip số chính xác; không áp cap vì text bị dài.

Compatibility key gồm template identity, character/QuestId/objective binding và mọi state có nghĩa gameplay (rarity/options/enhancement nếu applicable). Khác binding không merge. Unique equipment luôn là instance riêng, quantity 1; không thêm durability nếu chưa có.

Stack identity còn sống ổn định; khi merge, receipt ánh xạ entitlement/source tới stack đích + delta quantity, không hứa giữ tất cả incoming instance IDs như nhiều physical instances cùng ô.

### Stackable consumable — Food/Potion/phù

- **Chiếm ô?:** Có
- **Chồng vật phẩm:** Compatible, technical bound
- **Bán:** Theo sellValue/policy
- **Giao dịch:** P0 không có Trade
- **Hủy đồ:** Theo explicit canDiscard, confirmation
- **Tự thả đồ:** Không thêm manual-drop feature P0
- **Mất khi chết:** Theo recovery hiện hành; không thêm loss
- **Persistence:** Quantity/location/binding
- **Server owner:** Inventory mutation; Use handler riêng

<a id="stackable-materialtinh-thạchthỏi"></a>

### Stackable material/Huyền Tinh Thạch/Thỏi

- **Chiếm ô?:** Có
- **Chồng vật phẩm:** Compatible, technical bound
- **Bán:** Catalog hiện hành
- **Giao dịch:** P0 không có Trade
- **Hủy đồ:** Theo explicit canDiscard, confirmation
- **Tự thả đồ:** Chưa có handler production; không tự mở
- **Mất khi chết:** Không thêm loss
- **Persistence:** Stack + quantity
- **Server owner:** Inventory; Sell/Storage riêng

### Quest-bound collection stack

- **Chiếm ô?:** Có, ô thường
- **Chồng vật phẩm:** Cùng quest/objective/identity mới merge
- **Bán:** Cấm, reason nhiệm vụ
- **Giao dịch:** Cấm kể cả khi Trade được thêm
- **Hủy đồ:** Cấm — nhiệm vụ
- **Tự thả đồ:** Cấm
- **Mất khi chết:** Không mất
- **Persistence:** Item/binding + entitlement claim receipt
- **Server owner:** Inventory + Quest validation

### Normal item referenced by quest — Nấm Sương Q4

- **Chiếm ô?:** Có
- **Chồng vật phẩm:** Compatible theo binding của sample; không merge nhầm bản thường trước sell
- **Bán:** **Có** ở đúng Bách Luyện/step; gỡ temporary restriction sau action theo quest
- **Giao dịch:** P0 không có Trade
- **Hủy đồ:** Cấm trong tutorial restriction
- **Tự thả đồ:** Tutorial restriction tới bước hợp lệ; không feature drop mới
- **Mất khi chết:** Không mất quyền tutorial
- **Persistence:** Item và receipt `ItemSold`
- **Server owner:** Sell handler; quest chỉ observe commit

### Unique equipment instance

- **Chiếm ô?:** Có khi bag; equipped nằm ngoài bag
- **Chồng vật phẩm:** Không; enhancement/rarity/options riêng
- **Bán:** Chỉ unequipped và policy cho phép; Khuyết Nhận Kiếm/bound cấm
- **Giao dịch:** P0 không có Trade
- **Hủy đồ:** Unequipped/unprotected mới theo canDiscard; Khuyết Nhận Kiếm/bound cấm
- **Tự thả đồ:** Bound cấm; không tự thêm normal-drop
- **Mất khi chết:** Không đổi item-loss rule
- **Persistence:** Instance/location/slot/state
- **Server owner:** Equipment + Inventory

### Bound manual/power item

- **Chiếm ô?:** Có tới khi học
- **Chồng vật phẩm:** Receipt grant tối đa một/quyền học; giữ quantity 1 mỗi bound learning instance, không phải cap consumable 99
- **Bán:** Cấm
- **Giao dịch:** Cấm
- **Hủy đồ:** Cấm
- **Tự thả đồ:** Cấm
- **Mất khi chết:** Không mất
- **Persistence:** Instance/grant/learn receipt
- **Server owner:** Learn handler consume + learned SkillId atomic

<a id="non-world-ui-only-feedback"></a>

### Phản hồi chỉ xuất hiện trên giao diện

- **Chiếm ô?:** Không
- **Chồng vật phẩm:** Không inventory quantity
- **Bán:** Không
- **Giao dịch:** Không
- **Hủy đồ:** Không applicable
- **Tự thả đồ:** Không
- **Mất khi chết:** Không applicable
- **Persistence:** UI selection không bền; objective action receipts nếu cần
- **Server owner:** UI chỉ đọc; **không dùng nhóm này thay collection item**

### Currency — Vàng

- **Chiếm ô?:** Không
- **Chồng vật phẩm:** Numeric balance bound riêng
- **Bán:** Không item để bán
- **Giao dịch:** Không thêm Trade
- **Hủy đồ:** Không item
- **Tự thả đồ:** Không ground coin item
- **Mất khi chết:** Theo contract hiện hành
- **Persistence:** Balance + transaction receipt
- **Server owner:** Shop/reward mutation; Backend API commit

Personal quest ground drop là **delivery/ownership**, không một ItemKind hay một boolean `questItem` dùng cho tất cả. Tách item policy/binding khỏi entitlement/representation; Q4 sample được bán không mâu thuẫn với collection quest-bound cấm bán. **BASELINE implementation đề nghị:** quest-bound collection nằm trong bag, không gửi Storage P0 để tránh ambiguity về "đang mang"; supply gear/storage theo policy riêng. Pending entitlement không chiếm ô cho tới claim, nhưng cũng không được tính là đã có item. Normal quest-referenced nghĩa item có khả năng giao dịch theo domain; không khôi phục hệ Trade đã DROP P0.

<a id="service-terminology"></a>

<a id="enhancement-chuyển-giao-và-tẩy-mạch"></a>

## Cường hóa, chuyển giao và Tẩy Mạch

Enhancement tăng cấp theo cost/RNG/trần hiện hành. **Chuyển giao (Enhancement Transfer)** tiêu source, giữ target instance/template/phẩm chất và chuyển cấp cùng bậc/đúng một bậc tiếp theo theo contract đã chốt; Bách Luyện sở hữu. **Tẩy Mạch** trả điểm thuộc tính, không đổi phái/ClassChosenLevel; Mộc An giữ ownership và giá 1200 theo chỉ đạo recovery, cùng Hồi Sinh Phù1000/Storage40/Rest; Yên Thảo giữ Food/HP/MP.

Utility P0 chỉ hai phù đã có; nhóm bùa tương lai chỉ thêm nếu có requirement/catalog được duyệt, không seasonal/Crafting hoặc mở rộng túi. **Hoán Chuyển — PROPOSAL bị khuyến nghị bỏ như concept mới:** chưa thấy input/output/use-case khác Transfer; dùng tên Chuyển giao hiện hành, không thêm handler/item/cost mới.

<a id="vendor-catalogs"></a>

<a id="vendor-catalogs-và-sell-policy--ownership-đã-duyệt-engineering-policy-baseline"></a>

<a id="vendor-catalogs-và-bán-policy--ownership-đã-duyệt-engineering-policy-baseline"></a>

## Danh mục mua bán của NPC

Một Shop UI Buy/Sell đọc catalog và capabilities của NPC, không mỗi NPC một layout. Root menu chọn Shop/Storage/Rest/Enhance/Transfer theo [NPC owner](quests-and-narrative.md#npc-service-review); các dịch vụ đó không thành Shop tabs. ItemDefinition giữ giá/effect/explicit sellValue hiện hành; catalog là refs, không copy stats.

| NPC | Buy catalog P0 | Sell capability BASELINE | Other services |
| --- | --- | --- | --- |
| Yên Thảo | Ba Food + HP I/II/III + MP I/II/III; không Hồi Sinh/Tẩy Mạch | Chính các consumables Food/HP/MP sellable theo hiện hành; bag khác vẫn hiện nhưng disabled reason “Bán tại Bách Luyện” | Q5/Talk và tư vấn hồi phục thông thường; không thêm paid heal mới |
| Bách Luyện | Common I/II theo class/equip gates + Huyền Tinh Thạch800; III/Khuyết Nhận Kiếm/manual không shop buy | **General Sell** mọi unequipped bag item sellable theo policy, cả materials/drop-only/consumables; quest-bound cấm. Q4 exact sample/step riêng | Enhance/Transfer/Q3/Q4/Q7; không Hoán Chuyển duplicate |
| Mộc An | **Hồi Sinh Phù1000 + Tẩy Mạch Phù1200**; stock vô hạn/effect/cooldown giữ hiện hành | Chỉ hai utility sellable theo explicit sellValue/current quarter-price rule; mọi item khác disabled reason ở Sell | Storage40/Rest full; dùng Tẩy Mạch vẫn inventory Use handler theo Combat, không hai reset services |
| Lâm Bá/hai mentors/Hạo Vũ | Không item vendor mới; manuals chỉ quest grants | Không General Sell | Theo NPC owner |

Sell subsets ở Yên/Mộc là engineering recommendation để giữ nghề và reuse Buy/Sell tabs; không nerf giá hay đổi item policy. Bách vẫn bán được toàn bộ đồ hợp lệ, không buộc người chơi quay từng vendor. Catalog revisions/vendor capabilities server-owned; wrong vendor/template/step/quantity fail trước mutation. Hồi Sinh/Tẩy Mạch chỉ có một canonical Buy owner Mộc; Boss vẫn có thể drop Hồi Sinh như channel cũ.

**Danh mục P1 của Mộc An:** thêm Hồi Thành Phù và [Na Di Phù](#timed-fast-travel); bảng trên chỉ liệt kê P0. Với Na Di Phù, item identity/compatibility phải giữ thông tin hạn sử dụng; không gộp hai bản khác hạn làm mất hoặc kéo dài thời gian. Exact representation chờ chốt mốc bắt đầu hạn.

Chuyển catalog không regrant/migrate giá hoặc tạo utility item mới.

<a id="inventory-ux-policy"></a>

<a id="inventory-operations--current-direction-policy-server-owned"></a>

## Chia chồng, gộp, sắp xếp và hủy đồ

Buy/Sell chọn quantity dương, preview unit/total server price/value; server revalidate stock/catalog/rights/quantity/currency/capacity/revisions và checked arithmetic. Partial stack sale trừ đúng amount; mutation currency+quantity+receipt atomic, retry không bán/mua hai lần. Uncertain ACK query receipt trước command mới.

Split (**Tách ô**) chọn `k` trong `1..Q−1`, cần ít nhất 1 ô trống trong túi: ô gốc còn `Q−k`, stack mới giữ số lượng `k` ở ô trống đầu tiên với **stack ID mới**, cùng template/binding/state. Tách biệt hoàn toàn với khái niệm tách đá cường hóa (`Tách đá`) trong NSO để tránh nhầm lẫn ngữ nghĩa. Không clone unique gear/manual hoặc source entitlement receipt. Receipt ghi quantity/location mapping; total quantity bảo toàn, overflow/capacity/conflict reject toàn lệnh. Merge lại chỉ theo compatibility key đầy đủ.

Sort/Merge (**Sắp xếp & Gộp**) do người chơi yêu cầu (không auto-sort mỗi lần nhặt), thực hiện thuật toán hai bước chuẩn NSO: Bước 1 gộp các chồng tương thích có cùng `(templateId, binding, rarity, enhanceLevel)` trong giới hạn kỹ thuật; Bước 2 dồn ô trống về cuối và sắp xếp ổn định theo thứ tự nhóm chuẩn (`Vũ khí → Giáp → Trang sức → Thức ăn/Bình hồi phục → Phù tiện ích → Đá cường hóa → Nguyên liệu/Kim Nguyên Bảo → Bí kíp → Vật phẩm nhiệm vụ`). Unique gear khác state không merge vì cùng icon. Selection bám stable ID; nếu selected source stack bị merge away, receipt/view mapping tới surviving stack, không clamp index sang món khác. Invalid selection clear có reason; pending UI callback cũ không dispatch.

Discard (**Hủy bỏ**) là **permanent destruction**, không sinh `GroundItem` ra đất; server/session kiểm `canDiscard`/protection/binding/equipped/revision rồi tiêu hủy nguyên tử. **Quy tắc đã chốt (`INV-UX`):** chặn cứng `QuestItem`, vật phẩm có `binding` nhiệm vụ, Khuyết Nhận Kiếm và bí kíp; các vật phẩm thường không ràng buộc được phép hủy, nhưng bắt buộc mở **hộp xác nhận** nếu là trang bị bậc **Hiếm / Quý hiếm** (`Rare`/`Epic`) hoặc có cấp cường hóa **≥ +1**. White background không là permission. Manual Drop to world là concept khác, chưa mở P0; khóa bảo vệ trang bị mở rộng giữ ở P1.

Inventory60/Storage40 giữ; 60/60 compatible merge vẫn nhận; capacity fail không đổi valid GroundItem focus, còn expired/claimed/rights/range/generation fail thì invalidation theo [Runtime](../02-technical/gameplay-runtime.md#active-focus). UI details thuộc Runtime, visual thuộc Art, scheduling thuộc Roadmap.
