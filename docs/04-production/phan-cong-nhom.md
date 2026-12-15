# Huyền Lộ — Phân công lần 1, tối đa 3 ngày

File này chia thành 6 phần: mở đầu gửi chung, 4 phần gửi riêng từng người và phần kết gửi chung. Nhóm trưởng là người 1; thay “bạn 2/3/4” bằng tên trước khi gửi. **Đợt 1 tối đa 3 ngày kể từ lúc giao việc, hết hạn gửi lại để nhóm trưởng gộp.** Thứ tự triển khai và hiện trạng vẫn theo [roadmap](roadmap.md).

## Mở đầu — gửi chung

Game mình làm là **Huyền Lộ**, RPG 2D nhìn ngang trên PC, theo hướng kiếm hiệp kết hợp tiên hiệp. Người chơi bắt đầu là Tân Lữ, chọn Kiếm hoặc Cung, làm nhiệm vụ, săn quái, kiếm đồ và lên cấp. Mục tiêu đầy đủ vẫn là Lv 1–20, Q1–Q12, Boss, tỷ thí, chat và chơi online có lưu tiến trình.

Mình đã ráp [bộ mẫu NSO](../../art-source/references/nso/README.md) để cả nhóm có cùng hình dung về nhân vật, chuyển động, skill, quái, map và UI. Mình sẽ vẽ lại nhân vật; nhóm vẽ lại vài quái đầu, HUD/UI và cảnh quan theo chất kiếm–tiên hiệp. Skill/VFX, một số quái và những phần phù hợp sẽ tận dụng nguồn đã chọn, giữ thông tin nguồn đi kèm.

**Đây là phân công lần 1, thời gian tối đa 3 ngày.** Mình giao luôn phần việc rộng để mọi người đẩy hết mức, làm theo thứ tự đầu ra bên dưới. Làm được tới đâu gửi tới đó, kể cả phần còn dở; cần có file/code/scene thực tế, ghi rõ cái nào chạy được và cái nào còn lỗi để mình gộp tiếp. Đừng đợi hoàn hảo mới gửi.

**Game và hình làm song song.** Dùng hình nguồn để code ngay, có hình mới thì thay dần. Cài đặt hoặc đầu vào bị kẹt thì báo trong ngày, chuyển qua phần làm độc lập được. Ai cũng tự kiểm phần mình và hỗ trợ nhau khi cần.

## Phần 1 — Nhóm trưởng: nhân vật, hình giao diện và ghép chung

**Mình nhận phần vẽ lại nhân vật và giữ hướng hình chung cho game.** Mình cũng theo dõi việc ghép các phần để mọi người không làm lệch nhau.

- Vẽ mặt, tóc, trang phục mặc định và các phần trang bị nhìn thấy. Dựa trên bộ pose/lớp ghép đã có để giữ tỷ lệ, mốc chân và vị trí cầm kiếm/cung; làm một bộ dùng được trước rồi mới thêm đồ.
- Thiết kế lại HUD và bộ khung giao diện: thanh máu/MP, ô skill, khung cửa sổ, nút, ô đồ và chữ. Làm phần cần cho đoạn chơi đầu trước; các màn sau dùng lại bộ này.
- Chuẩn bị và ghép phần hiển thị UI trong Unity. Bạn 2 nối dữ liệu combat; bạn 3 nối NPC/quest; bạn 4 nối đồ, cửa hàng và tài khoản. Chia rõ prefab/file trước khi cùng làm.
- Chốt việc tiếp theo, review hình và bản ghép; tổ chức cả nhóm chơi thử. Mình theo dõi lỗi và chia người sửa, không nhận sửa thay toàn bộ hệ của các bạn.

**Đầu ra đợt 1 — tối đa 3 ngày, đẩy theo thứ tự:**

1. Một player/default outfit vẽ lại, tách lớp theo mẫu; có đứng, chạy, nhảy/rơi, rồi tới động tác Kiếm/Cung. Có động tác nào gửi bạn 2 thử động tác đó ngay.
2. HUD máu/MP/skill và bộ khung/nút/ô đồ đầu tiên; có PNG và bản bố trí để các bạn nối dữ liệu. Đủ phần chính thì ghép thử UI trong Unity.
3. Bản ghép từ đầu ra cả nhóm; danh sách lỗi và việc còn thiếu để giao lần 2. Thêm trang bị/pose khi phần trên đã có đầu ra.

**Gửi lại:** file nguồn, PNG đã chọn, thông tin pose/điểm ghép và ảnh/clip phần đã kiểm. Ghi rõ pose nào còn thiếu, lỗi căn lớp/hướng nhìn nào chưa xử lý.

Đọc chính: [nhân vật và cách ghép hình](../03-art/art-and-visual-production.md#master-pose), [mẫu player cần thử](../03-art/art-and-visual-production.md#first-art-probe).

## Phần 2 — Bạn 2: điều khiển, chiến đấu và kết nối chơi chung

**Bạn giữ phần cảm giác điều khiển và cách nhân vật/quái đánh nhau.** Hình nhân vật mình đưa, skill/VFX dùng nguồn đã chọn để bạn ghép vào.

- Làm di chuyển, nhảy và rơi qua mép đúng thao tác và camera; chọn mục tiêu, chọn skill rồi thực hiện đòn.
- Làm chỉ số, lên cấp/cộng điểm và chiến đấu Tân Lữ → Kiếm/Cung: sát thương, MP, hồi chiêu, nội tại, trạng thái, chết/hồi sinh. Quái dùng chung đường xử lý damage; bạn 3 lo hành vi và bố trí quái.
- Ghép pose, vũ khí, đạn và hiệu ứng theo kết quả gameplay. Mượn hình skill NSO nhưng dùng luật skill của Huyền Lộ; animation/VFX không tự gây sát thương.
- Sau bản local, giữ phần Unity Dedicated và kết nối các client. Phối hợp bạn 4 ở đăng nhập/vào phiên; sau đó hoàn thiện combat Boss, tỷ thí và truyền chat trong map.

**Đầu ra đợt 1 — tối đa 3 ngày, đẩy theo thứ tự:**

1. Scene/prefab kiểm được chạy trái/phải, nhảy/rơi, sàn xuyên và camera bằng player nguồn; gửi cách dùng cho bạn 3 để thử map.
2. Chọn mục tiêu và thực hiện đòn Tân Lữ, rồi mẫu Kiếm/Cung: có HP/MP, hồi chiêu, trúng đòn/chết và hình skill tương ứng. Mẫu phái dùng fixture hợp lệ, không bỏ luật nhập phái của hành trình thật.
3. Nối một quái của bạn 3 và hình player mới của mình. Tiếp tục skill/status còn lại nếu kịp; ghi đầu vào/đầu ra cần cho Dedicated để đợt sau nối sớm.

**Gửi lại:** code, scene/prefab thử, cách mở/chạy, clip thao tác và các ca đã kiểm. Hết ngày 3 gửi cả phần đang dở, chỉ rõ đoạn local nào hoạt động và phần nào chưa nối. Khi chuyển online vẫn giữ một nguồn gameplay cho local/server.

Đọc chính: [nhân vật và chiến đấu](../01-design/combat-and-character.md), [cách tổ chức gameplay](../02-technical/gameplay-runtime.md#runtime).

## Phần 3 — Bạn 3: map, quái, NPC và nhiệm vụ

**Bạn giữ phần thế giới để người chơi có đường đi và việc để làm.** Map lấy cách ghép từ bộ tham khảo, nhưng vẽ và dựng lại theo cảnh quan kiếm–tiên hiệp của Huyền Lộ.

- Dựng đường đi bằng khối đơn giản trước, thử nhảy/chuyển tầng với bạn 2 rồi thêm đất, cây, nhà, cầu và nền. Bắt đầu ở Vân Khê Thôn, Thanh Trúc Viện và Sương Hoa Nguyên; sau mới mở các vùng còn lại.
- Vẽ lại vài quái đầu, trước mắt là Nấm/Sói; các quái nguồn được giữ thì chọn và ghép đúng bộ. Làm hành vi quái, điểm sinh/hồi sinh, vùng di chuyển và Linh Biến; phần thực hiện đòn dùng chung với bạn 2.
- Đặt NPC, hội thoại, nhiệm vụ và lối sang vùng. Chuẩn bị định nghĩa cho tuyến Q1–Q12, chạy Q1–Q6 trước rồi nối tiếp; phần Q11 còn mở thì gom câu hỏi để mình chốt trước khi dựng bản cuối.
- Nối quest với kết quả đánh quái/nhặt đồ/nhận thưởng cùng bạn 2 và 4. Về sau làm khu Boss, hành vi Boss cùng bạn 2 và nội dung Luận Võ Đài.

**Đầu ra đợt 1 — tối đa 3 ngày, đẩy theo thứ tự:**

1. Một room thử có đất/bục/NPC/quái/lối ra; mở rộng blockout ba map đầu bằng hình tạm. Gửi room sớm cho bạn 2 kiểm movement, không chờ đủ tranh.
2. NPC/hội thoại và dữ liệu nhiệm vụ Q1–Q6 để ghép trước; chuẩn bị tiếp định nghĩa Q7–Q12, đánh dấu phần Q11 cần mình chốt. Ghép nhận/làm/trả nhiệm vụ tới đâu ghi rõ tới đó, không tự cấp thưởng ở UI.
3. Nấm/Sói có spawn và hành vi ban đầu; bản vẽ lại quái đầu cùng kit đất/cây/nhà kiếm–tiên hiệp. Có gameplay rồi thì tiếp tục route, quái và kit cảnh, chưa trang trí kín map.

**Gửi lại:** scene/prefab, dữ liệu quest/NPC, code hành vi, source/PNG đã làm và cách thử. Ghi quest nào mới có dữ liệu, quest nào chạy thật; điểm mắc đường đi và phần chưa nối combat/item để mình gộp đúng.

Đọc chính: [thế giới và roster quái](../01-design/world-and-content.md), [nhiệm vụ và cốt truyện](../01-design/quests-and-narrative.md). Khi dựng cảnh, xem thêm [cách làm map](../03-art/art-and-visual-production.md#map-editor-workflow).

## Phần 4 — Bạn 4: vật phẩm, kinh tế và dữ liệu người chơi

**Bạn giữ phần đồ đạc, giao dịch và lưu tiến trình.** Phần giao diện dùng bộ hình mình làm; bạn nối thao tác và dữ liệu của các hệ này.

- Làm túi đồ, stack/số lượng, nhặt đồ, mặc/tháo trang bị và kho. Tiếp theo là mua/bán, thức ăn/bình hồi phục, cường hóa và chuyển giao theo luật đã có.
- Cung cấp cách thêm/trừ/kiểm đồ dùng chung cho shop, loot và quest. Cùng bạn 3 xử lý thưởng/thu vật phẩm; cùng bạn 2 nối chỉ số trang bị và dùng bình. UI không tự cộng đồ hoặc xác nhận thành công trước kết quả xử lý.
- Làm luồng tài khoản, chọn nhân vật, ticket/session và backend ASP.NET Core 8/PostgreSQL cùng bạn 2 ở phía Dedicated. Lưu túi, vàng, quest, trang bị và tiến trình; kiểm đăng nhập lại, mất kết nối và yêu cầu gửi lặp. Không tính combat lần hai ở backend.
- Về sau nối lưu kết quả Boss/quest và giao dịch cược/thanh toán PvP. Phần luật trận đấu thuộc bạn 2, nội dung sân thuộc bạn 3.

**Đầu ra đợt 1 — tối đa 3 ngày, đẩy theo thứ tự:**

1. Sau khi thống nhất nền, làm Inventory 60 ô theo roadmap: thêm/bớt/gộp đồ, kiểm số lượng/túi đầy và lặp lệnh không nhân đôi. Có màn kiểm đơn giản và RAM command/receipt để chạy độc lập; ghi rõ dữ liệu mất khi đóng.
2. Nối pickup, mua/bán, mặc/tháo và dùng bình vào phần chung đã làm; đưa cách gọi cho bạn 2/3 dùng. Dùng UI tạm trước, nhận bộ hình của mình để thay sau.
3. Tiếp tục kho/cường hóa/chuyển giao khi phần trên chạy được. Chuẩn bị luồng tài khoản, session và dữ liệu cần lưu; phần backend triển khai theo thứ tự roadmap, không dựng một hệ save riêng chỉ để kịp nộp.

**Gửi lại:** code, dữ liệu mẫu, màn/scene kiểm, hướng dẫn gọi thêm/trừ đồ và các ca đã thử. Ghi rõ tính năng nào hoạt động, phần nào là RAM/fixture và lỗi còn lại. Chỉ nhận lưu bền vững khi đã kiểm backend/DB thật.

Đọc chính: [trang bị và kinh tế](../01-design/items-and-economy.md), [slice Inventory đầu tiên](roadmap.md#first-coding-slice), [online và lưu dữ liệu](../02-technical/online-and-persistence.md).

## Kết — gửi chung

**Chốt đợt 1: tối đa 3 ngày, đến hạn mọi người gửi lại toàn bộ phần đã làm để mình gộp, không tự kéo thêm ngày.** Ưu tiên có sản phẩm thật: code, scene, prefab, dữ liệu, file vẽ và PNG. Phần chưa xong vẫn gửi, ghi rõ đang dừng ở đâu.

- **Ngày 1:** thống nhất phần nối chung, bắt tay làm ngay và gửi bản đầu có thể xem/chạy; báo sớm nếu thiếu đầu vào hoặc lỗi setup.
- **Ngày 2:** gửi bản để ghép thử, xử lý lệch giữa các phần và tiếp tục đẩy danh sách việc. Không chờ hình mới mới code.
- **Ngày 3:** ưu tiên sửa lỗi cản ghép, tự kiểm và bàn giao. Phần làm thêm chưa chạy ổn phải tách rõ để mình chọn phần gộp được.

Mỗi người gửi kèm vài dòng: **đã làm gì — mở/chạy ở đâu — đã kiểm gì — còn lỗi/thiếu gì**. Code dùng nhánh riêng; file vẽ có source và PNG xuất. Không gửi mỗi ảnh chụp rồi thiếu file để ráp, không commit log/cache hoặc file cấu hình máy.

Đích ghép là đoạn **điều khiển nhân vật → nói chuyện NPC → đánh quái → nhặt đồ → trả nhiệm vụ**. Chỗ nào chưa nối được thì ghi rõ và giữ bản kiểm riêng chạy được. Từ đó mở tuyến Q1–Q6, Dedicated ít nhất hai client, lưu thật và các phần còn lại theo roadmap; đây là đầu ra để chia tiếp lần 2, không coi ba ngày là hoàn thành full game.

- Mỗi người nhận một việc chính đang làm, ghi ngắn: đang làm gì, có gì ghép được, đang kẹt gì. Khi xong một phần nhỏ thì ghép ngay; cố gắng có bản chung để xem mỗi 1–2 ngày làm việc.
- Một người sửa một scene/prefab/file tranh tại một thời điểm. Giữ `.meta`, IDs và điểm ghép đã thống nhất; asset mới bám chuẩn Art hiện có, không tự đổi tỷ lệ hoặc thông số gameplay cho vừa hình.
- Hình làm chưa kịp thì dùng nguồn đã chọn để tiếp tục code. Code đang kẹt thì ưu tiên người hỗ trợ dựng dữ liệu, kiểm lỗi hoặc xuất asset, chưa làm thêm hàng loạt biến thể trang trí.
- Bạn 3 nặng map/quest thì mình hỗ trợ sửa hình, bạn 4 hỗ trợ dữ liệu thưởng. Bạn 4 nặng backend thì mình nhận thêm UI, bạn 2 hỗ trợ luồng kết nối. Đổi người làm task được, người giữ hệ vẫn review phần ghép vào.
- Ai làm phần nào tự kiểm phần đó; cả nhóm cùng chạy bản ghép. Bản online kiểm sai người nhận đồ/quest, gửi lặp, chết/hồi sinh và mất kết nối; phần lưu kiểm bằng DB thật.

Thời gian còn ít nên mọi người đẩy tối đa phần mình, ưu tiên đầu ra có thể ráp và kiểm được. Hết đợt mình gộp, xem phần thực tế rồi giao tiếp; đủ cả Kiếm/Cung, tuyến nhiệm vụ, Boss, PvP/chat và online/lưu thật mới tính full. Cách kiểm và trạng thái hoàn thành vẫn theo [workflow](../00-development/workflow.md#kiem-chung) và [roadmap](roadmap.md), không tính ảnh mẫu hoặc compile sạch là đã xong game.
