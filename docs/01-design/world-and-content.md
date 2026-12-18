# Huyền Lộ — World & Content

Các số gắn BASELINE/TUNABLE là mốc thử, cần kiểm và hiệu chỉnh khi chơi thật.

## Bản đồ demo offline

Bản demo dùng tám bản đồ Huyền Lộ. Thanh Trúc Viện ở phía tây Vân Khê Thôn. Phía đông đi qua Sương Hoa Nguyên, Trúc Ảnh Lâm, Bạch Vân Nhai, Xích Nham Cốc rồi Cổ Ấn Cấm Địa. Luận Võ Đài là nhánh qua Hạo Vũ. Sân thử nằm ngoài hành trình. Xem [nhiệm vụ](quests-and-narrative.md) để biết các điều kiện mở đường.

| Bản đồ | Phân bố trong demo |
| --- | --- |
| Vân Khê Thôn | Không có quái |
| Thanh Trúc Viện | 5 Bù Nhìn |
| Sương Hoa Nguyên | 22 Nấm Yêu, 18 Sương Lang |
| Trúc Ảnh Lâm | 8 Sương Lang, 44 Trúc Giáp Thú, 26 ong |
| Bạch Vân Nhai | 77 Đoạt Mạch Tặc, 22 ong |
| Xích Nham Cốc | 36 Đoạt Mạch Tặc, 76 Xích Nham Lực Sĩ |
| Cổ Ấn Cấm Địa | 111 Cổ Ấn Đao Vệ, một Huyền Nham Cự Thú |
| Luận Võ Đài | Chỉ tạo một đối thủ trong trận tập |

Các map đầu trước khi có chiêu đánh lan (Sương Hoa Nguyên và các bãi `178`/`131` ở Trúc Ảnh Lâm) bố trí đàn thưa **1–2 con/đàn**; các map sau (Bạch Vân Nhai, Xích Nham Cốc, Cổ Ấn Cấm Địa) mật độ dày hơn (**3–5 con** tụ gần để dễ trúng đánh lan trên các sàn rộng và **1–2 con** ở các bệ nhỏ). Nền dài cho phép nhiều đàn, **không pha trộn hai loài trên cùng một sàn hoặc xen kẽ cạnh nhau**. Biên đi của đàn nằm trên một mặt đỡ. Khu vực Boss tách khỏi quái thường. Vị trí và giới hạn tuần tra lấy từ `GameplayEncounters` khi dựng scene, không sửa bản xuất artwork. Quy tắc thế giới chung bên dưới dành cho thiết kế sản xuất.

Nút **Bản đồ [M]** ở góc trên phải mở thẳng **Toàn bản đồ** trên nền tranh vẽ pixel-art Huyền Lộ (`HuyenLoWorldMap`), kèm một nút **Hiện/Ẩn bản đồ nhỏ** ngay trong bảng này (không qua menu trung gian); bản đồ nhỏ đóng khung nổi rõ ranh giới sàn, lối chuyển khu và màu hệ quái để đọc nhanh. Hình thoi vàng đánh dấu bạn. Chấm xanh lục chỉ NPC. Ô vuông đỏ chỉ hệ Hỏa, xanh lam chỉ hệ Băng. Màu giữ nguyên khi quái mất HP. Ô lớn viền sáng chỉ thủ lĩnh. Vị trí trên sơ đồ thế giới cố định, sơ đồ khu vực dùng biên và tọa độ đang chơi. Thẻ thông tin khu vực bật riêng tại Cài đặt [O].


**Hiện trạng thiết kế:** đã có hướng bố trí vùng chơi và mật độ quái; vị trí cụ thể cần thử trong game. [Linh Biến](#linh-bien) xuất hiện tự nhiên trong thế giới chung. [Q8](#q8-bounded-path) không bảo đảm thời gian chờ; [thông tin map](#map-population-info) giúp người chơi biết tình hình bãi quái.

**Phạm vi:** Các vùng chơi, đường nối, địa hình, bãi quái, hành vi quái, Linh Biến và Boss.

**Đọc nhanh:** [vùng chơi](#world-names) · [địa hình](#terrain-rules) · [Linh Biến](#linh-bien) · [thông tin map](#map-population-info).

Bố cục và vị trí cụ thể cần được thử trong game. Các quy tắc địa hình, loại quái và điều kiện mở vùng vẫn áp dụng.

Luật liên quan tra ở [mục lục tài liệu](../README.md); kết quả kiểm ở [Kiểm thử và cân bằng](../04-production/playtest-and-balance.md), kế hoạch ở [Kế hoạch triển khai](../04-production/roadmap.md).

<a id="world-farm"></a>

## Thế giới và bãi farm

**World route:** Vân Khê Thôn ↔ Sương Hoa Nguyên ↔ Trúc Ảnh Lâm ↔ Bạch Vân Nhai ↔ Xích Nham Cốc ↔ Cổ Ấn Cấm Địa. Vân Khê Thôn nối Thanh Trúc Viện và Luận Võ Đài. Q11 mở Huyền Môn từ Xích Nham Cốc. Đi bộ là tuyến khám phá và làm nhiệm vụ; [Na Di Phù P1](#fast-travel) bổ sung đi nhanh giữa các vùng đã mở. Hồi Thành Phù P1 vẫn chỉ đưa về làng.

Mỗi map farm/combat có **một SafeAnchor cố định** để khôi phục khi phiên chơi đã mất; người chơi không xuất hiện lại giữa bãi quái. Vân Khê Thôn và Thanh Trúc Viện là khu an toàn: có thể khôi phục tọa độ đã lưu nếu còn hợp lệ, nếu không thì dùng SafeAnchor. Luận Võ Đài không có điểm khôi phục phiên; trận PvP theo lifecycle riêng (các mục liên quan).

<a id="fast-travel"></a>

### Dịch chuyển nhanh — Na Di Phù, P1

Phù còn hạn cho phép đi nhanh tới Vân Khê Thôn, Thanh Trúc Viện và năm vùng săn **đã mở hợp lệ**. Mỗi vùng dùng điểm đến an toàn được author; map farm dùng SafeAnchor hiện có. Không chọn tọa độ tự do, NPC/nhiệm vụ, quái hoặc tâm sân Boss làm đích. Luận Võ Đài đi theo lời mời/trận đấu riêng, không vào bằng phù.

Vẫn kiểm cấp, nhiệm vụ Completed và cờ mở vùng; Na Di Phù không vượt Q6/Q8/Q11 hoặc thay bước tiếp cận/khám phá trong nhiệm vụ. Chuyển map chỉ khi nhân vật còn sống, không trong trận PvP và không có chuyển vùng khác đang chờ. Thời gian thi triển, việc có được dùng khi đang giao chiến và điều kiện ngắt còn **OPEN**; không mặc định kế thừa cast 3 s của Hồi Thành Phù.

[Items](items-and-economy.md#timed-fast-travel) giữ thời hạn/giá/cách dùng còn mở; [Runtime](../02-technical/gameplay-runtime.md#timed-fast-travel) giữ kiểm tra và transaction. Đây là tiện ích dự kiến cho hành trình dài, chưa có runtime evidence và không gate quest completion.

<a id="world-names"></a>

### Tên map và vùng chơi

**Tên hiển thị cập nhật 2026-11-07:** đổi chữ hiển thị, giữ MapId và các tiền tố marker/group `HV/DS/TA/BV/XN/HT`. Tên đầy đủ dùng trên map/quest/signage; NPC có thể nói “thôn”, “viện”, “rừng trúc” khi rõ ngữ cảnh. Tên quái canonical nằm trong bảng roster dưới đây.

| Vùng | Hình thái và mục đích |
| --- | --- |
| Vân Khê Thôn | Hub yên bình: NPC, mua thuốc, rèn đồ, rương và nghỉ; đường về đọc được từ mũi tên mép map. |
| Thanh Trúc Viện | Khu nhập môn với thềm / lối xuống ở mép và bãi Bù Nhìn; thao tác lớp học dùng NPC / terrain hiện có. |
| Luận Võ Đài | Không gian tỷ thí 1v1, tách khỏi farm world bằng match membership. |
| Sương Hoa Nguyên | Đồng thoáng, 1–2 tầng; thấy quái và lối thoát sớm, chưa ép gom đông. |
| Trúc Ảnh Lâm | Rừng trúc, cầu và 2–3 tuyến cao độ; tập xoay bãi, nhảy / kite, lần theo vết ấn dưới cầu. |
| Bạch Vân Nhai | Các bậc địa hình bên thác, tuyến vòng; nhóm ba bắt đầu làm tiến cảnh có giá trị. Ba bậc là ví dụ bố cục, không khóa số tầng. |
| Xích Nham Cốc | Hẻm núi rộng nhất, nhánh tách rồi nhập lại; ngoại vi luyện công rồi đi sâu tới ba Mạch Ấn/Huyền Môn. Hai nhánh là ví dụ bố cục, không khóa tổng nhánh. |
| Cổ Ấn Cấm Địa | Ngoại vi phế tích dẫn tới landmark Cự Thú; khoảng trống Boss tách normal spawn để đọc telegraph. |

## Mở bản đồ, mật độ và cụm quái cố định — TEST / TUNABLE

Mỗi điểm sinh quái chọn một **mob identity có level cố định**, vị trí và cụm. Level thuộc identity, `SpawnSlot.level` chỉ cache/validation bằng level đó; không author cùng loài lên nhiều level. Respawn giữ nguyên identity/level. Linh Biến chỉ thêm modifier; cụm là bố trí bãi, không formation hoặc tổ đội runtime.

| Map / gate | Ý đồ bãi và topology nội bộ — STRONG DIRECTION | Traversal tham khảo — TUNABLE |
| --- | --- | --- |
| Sương Hoa Nguyên / onboarding | Đồi bậc thấp và tuyến dưới; cụm hai quái vẫn phù hợp, thêm các bãi độc lập thay vì một blob lớn | 25–35 s |
| Trúc Ảnh Lâm / Q6 Completed + Lv 5 | Nhánh trên cầu/nhánh dưới trấn ấn và vòng về; TA4 là normal farm pocket | 35–55 s |
| Bạch Vân Nhai / Q8 Completed + Lv 8 | Các terrace solid quanh thác, tuyến vòng và mỏm cụt; cụm trên/dưới cùng xuất hiện trên camera | 35–55 s |
| Xích Nham Cốc / Q8 Completed + Lv 12 | Ngoại vi tách nhánh sâu, hốc/khe đá và ba khu trấn ấn; lối Huyền Môn ở nhánh phù hợp | 35–55 s |
| Cổ Ấn Cấm Địa / Q11 Completed | Cấu trúc phế tích có tuyến cao/thấp và ngách, khoảng Boss tách normal spawn | 45–60 s |

**Mật độ — STRONG DIRECTION:** tăng số bãi độc lập trên nhiều tuyến/cao độ. Một camera hướng tới khoảng **5–8+ quái** từ nhiều bãi; không dồn thành blob **8–10 quái** một cụm. Mỗi `SpawnGroup` có `WalkRegion`/`LeashRegion` riêng; chỉ kích hoạt nhóm nhỏ đang đánh, không báo động dây chuyền.

### Topology nội bộ tám map

Mỗi map cần nhận diện riêng qua nhánh rẽ, vòng quay về, thềm cao thấp, gờ nhảy, hốc, drop hoặc ngõ cụt đặt tài nguyên/quái tinh anh. Chọn dạng phù hợp, không bắt đủ mọi dạng trong từng map; **không làm hành lang phẳng vào trái → chạy thẳng → thoát phải**. World Graph giữ liên kết giữa map, Internal Map Graph giữ đường đi bên trong.

Thế giới gồm **8 logical map roots** (Vân Khê Thôn, Thanh Trúc Viện, Luận Võ Đài và 5 map farm dã ngoại):

#### Vân Khê Thôn — Hub bình yên & Điểm tựa sơn cước
- **Vai trò:** Khu vực an toàn tuyệt đối, không có quái vật. Nơi tập trung toàn bộ dịch vụ cốt lõi, tiếp nhận nhiệm vụ và là điểm trở về sau các chuyến thám hiểm.
- **Phân khu chức năng không gian (Spatial Layout):**
  + *Khu trung tâm công cộng:* Nơi già làng Lâm Bá đứng bên gốc đa cổ thụ và bảng chỉ dẫn, đón tiếp người chơi mới (Q1/Q2), dẫn dắt cốt truyện chính và phong ấn Huyền Môn (Q8, Q10–Q12).
  + *Khu Dược thảo (phía Đông):* Nhà thuốc mộc mạc của Yên Thảo, bày các sọt thảo mộc phơi khô, phục vụ Food/bình Máu/Linh lực và lời khuyên phục hồi thông thường; utility thuộc khu Mộc An.
  + *Khu Lò rèn (phía Tây tựa vách đá):* Xưởng rèn rực lửa than của Bách Luyện với đe thép và bễ thổi, phụ trách rèn trang bị, cường hóa, chuyển giao và nhiệm vụ Khuyết Nhận Kiếm (Q3/Q4/Q7).
  + *Khu Kho lương & Nhà nghỉ (phía Bắc):* Gian nhà gỗ yên tĩnh của Mộc An, cung cấp dịch vụ cất giữ đồ đạc (`Storage`) và nghỉ ngơi hồi phục toàn bộ sinh lực/linh lực cùng Utility Shop Hồi Sinh Phù/Tẩy Mạch theo Items owner.
  + *Các lối thông map:* Nhánh Tây nối sang Thanh Trúc Viện (`EdgeExit`); Nhánh Đông nối sang Sương Hoa Nguyên (`EdgeExit`); Nhánh Nam dẫn xuống Luận Võ Đài của Hạo Vũ (`SpecialGate`).
- **Triết lý Onboarding Q1:** Người chơi không đứng một chỗ bấm hội thoại menu mà phải thực sự di chuyển bộ qua từng khu vực chức năng, nhận diện vị trí các NPC để hình thành bản đồ nhận thức không gian (mental map) vững chắc.

#### Thanh Trúc Viện — Huấn luyện nhập môn & Điện Nhập Phái
- **Vai trò:** Khu vực bán an toàn dành riêng cho tập luyện kỹ năng cơ bản, thử nghiệm di chuyển và nghi thức chọn phái (Q2, Q3, Q6).
- **Phân khu 3 khu vực cốt lõi:**
  + *Tuyến Q2 (`HV_ObstacleCourse`):* Giữ stable `HV_Entrance`, `HV_JumpLedge`, `HV_DropLanding`; [Quest owner](quests-and-narrative.md#q2-journey) đã duyệt lấy Vải Bọc Chuôi tại `HV_Q2_SupplyRack`, tự nhặt rồi trả Lâm Bá. Route dùng bậc solid và [Stage-1/optional Stage-2 jump](combat-and-character.md#movement-direction), return rõ; one-way kết cấu là optional route. Exact coordinates/traversal count còn geometry PROBE; content approval không thay blockout/camera/pickup acceptance.
  + *Sân tập Bù Nhìn (`HV_DummyYard`):* Bãi đất bằng phẳng bố trí các cọc Bù Nhìn rơm độc lập theo [Q3 owner](quests-and-narrative.md#quests-story). **Năm placements đã duyệt: 3 sân chính + 2 khu phụ/ven tuyến đi**, cùng một Bù Nhìn/pool/lifecycle. Số placements giảm contention, không bảo đảm mọi N người có credit; không bắt Q3 chờ hồi sinh hoặc hạ bốn slot khác nhau.
  + *Khu vực Nhập Phái (`HV_ClassHall` / Điện Nhập Phái):* Khu vực riêng biệt cho hai phái với functional zoning rõ ràng; vị trí tả/hữu/Tây là đề xuất blockout tham khảo (tọa độ chính xác OPEN). Mentor Phong Du (Kiếm) và Mentor Diệp Lam (Cung) được bố trí bình đẳng, dễ thấy như nhau, khẳng định không đặt Kiếm Sĩ làm lựa chọn mặc định trước Cung Thủ.

<a id="đài-luận-võ--đấu-trường-1v1-pvp"></a>

#### Luận Võ Đài — Đấu trường 1v1 PvP
- **Vai trò:** Không gian thi đấu đối kháng trực tiếp giữa hai người chơi theo giao kèo cược (Q9 và hệ thống PvP tự do).
- **Thiết kế không gian:** Sàn đấu đá tảng nguyên khối hoàn toàn phẳng, sạch chướng ngại vật, không có bậc địa hình nhấp nhô hay sàn one-way để đảm bảo tính công bằng. Bao quanh là rào/tường kín; tuyệt đối không dựng khán đài hay công trình phức tạp. Chi tiết trang trí (rào, cờ, background) do [Art](../03-art/art-and-visual-production.md) quyết định.

<a id="sương-điền-lv-15--đồi-nương-bậc-thấp--bờ-suối-sương-mai"></a>

#### Sương Hoa Nguyên (Lv 1–5) — Đồi nương bậc thấp & Bờ suối sương mai
- **Ý đồ không gian & Topology:** Môi trường mở, chuỗi bậc thấp tạo cảm giác địa hình thoải khi nhìn tổng thể, thoáng đãng với đồi cỏ và nương rẫy ven suối cạn. Giúp người chơi làm quen với nhịp độ chiến đấu, di chuyển vượt bậc nhỏ và gom nhặt chiến lợi phẩm.
- **Phân bố 2 tuyến đường:**
  + *Tuyến dưới (Lower Lane):* Men theo bờ suối cạn nước nông và vạt nương thấp, nền đất bằng phẳng, bố trí các bãi Nấm Yêu Lv 2 di chuyển chậm (cụm `DS1`, `DS2` cho Q4, cùng `DS7`, `DS8` mở rộng).
  + *Tuyến đồi giữa và trên (Middle/Upper Terrace):* Các thềm đồi cỏ bậc solid vững chãi, liên kết nhau bằng các bước nhảy ngắn (cao độ 1–1,5 u), nơi bầy Sương Lang Lv 4 nhanh nhẹn tuần tra (cụm `DS3–DS6` cho Q5, cùng `DS9`, `DS10` mở rộng).
- **Ranh giới an toàn & Lối thoát:** Dải vào an toàn 6–8 u tại cửa ngõ phía Tây giáp Vân Khê Thôn; lối thoát sang Trúc Ảnh Lâm (`EdgeExit`) nằm ở thềm đồi phía Đông.

#### Trúc Ảnh Lâm (Lv 5–10) — Rừng trúc u tịch & Cầu gỗ đa tầng
- **Ý đồ không gian & Topology:** Chênh lệch cao độ bắt đầu rõ rệt với rừng trúc dày đặc, vách đá phủ rêu và hệ thống cầu giàn ván bắc qua đèo. Đây là nơi kiểm tra khả năng phối hợp kỹ năng mới nhận sau khi nhập phái (Lv 5+).
- **Phân bố 3 tuyến đường & Vòng lặp (Loops):**
  + *Tuyến cầu trên cao (Upper Bridge Route):* Kết cấu giàn ván mỏng (sàn one-way) vắt ngang giữa hai mỏm đá, nơi Huyền Nhãn Phong Lv 10 bay lơ lửng, tạo áp lực tấn công tầm cao (cụm `TA5`, `TA9`, `TA10`).
  + *Tuyến rừng trúc trung tâm (Mid Bamboo Forest):* Thềm đất ẩm ướt dưới tán trúc quanh trụ Trấn Ấn cổ bị nứt (`TA4_BrokenSeal`), nơi bầy Trúc Giáp Thú Lv 8 hung hãn mai phục (cụm `TA4` normal slots, cụm `TA6`, `TA7`, `TA8`).
  + *Tuyến ven suối trũng (Lower Stream Trail):* Ranh giới phía Tây còn sót lại các cụm Sương Lang Lv 4 (`TA1–TA3`).
- **Vòng lặp cơ động:** Người chơi có thể đi qua mép cầu gỗ để xuống bãi trúc, hoặc đi vòng qua bậc đá trực giao phía sau để leo ngược lên cầu, tạo nhịp cơ động tự nhiên khi thả diều quái.

#### Bạch Vân Nhai (Lv 8–13) — Vách đá thác nước & Đèo mây nhiều bậc cao độ
- **Ý đồ không gian & Topology:** Bản đồ thẳng đứng và hiểm trở nhất; bố cục blockout tham khảo dùng khoảng **3 tầng thềm đá vững chắc (terrace solid, TUNABLE, không khóa số tầng)** ôm quanh ngọn thác nước đổ xuống vực.
- **Phân bố cao độ & Lợi thế class:**
  + *Thềm trên cao quanh đỉnh thác (Upper Falls Terrace):* Không gian mở trên vách đá, nơi Huyền Nhãn Phong Lv 10 bay lượn trên cao (cụm `BV1`, `BV2`, `BV6`).
  + *Tuyến terrace bậc giữa và hốc hang (Middle Cliff Terraces):* Các thềm đá bậc nối tiếp và các hốc đá khoét sâu vào lòng vách núi, nơi các toán Đoạt Mạch Tặc Lv 13 đóng trại khai thác khoáng (cụm `BV3–BV5` farm/progression Đoạt Mạch Lv 13, cùng `BV7`, `BV8`).
  + *Mỏm đá cụt nhìn ra vực (Dead-end Overlook):* Điểm ngắm cảnh mây mù và bãi farm phụ với góc nhìn bao quát toàn bộ thác nước.
- **Tương tác chiến đấu:** Cung thủ tận dụng tầm bắn xa 6,5 u đứng từ thềm trên tỉa xuống các toán đạo tặc bên dưới; Kiếm Sĩ tận dụng góc hang hẹp của hốc đá để gom cụm 3 quái tung Phần Viêm Trảm diện rộng.

#### Xích Nham Cốc (Lv 12–17) — Hẻm đá phân nhánh & Mạch ngầm phong ấn
- **Ý đồ không gian & Topology:** Bản đồ có diện tích rộng, đặc trưng bởi hệ thống khe nứt địa chất và các thềm đá bậc cao độ; bố cục blockout tham khảo dùng khoảng **2 nhánh lớn hội tụ (Two Branches Merge, TUNABLE, không khóa tổng nhánh)**. Chi tiết chất liệu đá, ánh sáng sa thạch do [Art](../03-art/art-and-visual-production.md) sở hữu.
- **Phân bố 2 nhánh chiến lược:**
  + *Nhánh hẻm núi ngoại vi (Canyon Branch):* Tuyến đèo đá đỏ nhiều bậc cao độ dẫn từ Bạch Vân Nhai vào, nơi các toán Đoạt Mạch Tặc Lv 13 rải rác đào trộm cổ vật (cụm `XN1–XN3` cho Q10, cụm `XN7`).
  + *Nhánh khe nứt khoáng mạch ngầm (Deep Rift Branch):* Tuyến đường ăn sâu vào lòng núi, nơi bố trí **3 trụ phong ấn cổ xưa** (`XN4_SealA`, `XN5_SealB`, `XN6_SealC`) do Xích Nham Lực Sĩ Lv 16 canh gác (cụm `XN4–XN6` farm material Q11, cùng `XN8`, `XN9`; trụ cũ giữ scenery, không mapping ba placements mới).
- **Điểm kết nối tối thượng:** Cuối nhánh sâu là đại môn Huyền Môn (`XN_HuyenMon_Outer`) tựa vào vách núi — một `SpecialGate` phong tỏa lối vào cấm địa, restoration đọc ba flags placement đã commit theo [Q11 owner](quests-and-narrative.md#q11-restoration); access Q11 Completed giữ. Exact completion endpoint và gate interaction OPEN; không kiểm possession mảnh đã consume hoặc tự mở từ kill count/trade material.

<a id="cổ-ấn-di-tích-lv-1720--phế-tích-cấm-địa--world-boss-huyền-nham-cự-thú"></a>

#### Cổ Ấn Cấm Địa (Lv 17–20) — Phế tích cấm địa & World Boss Huyền Nham Cự Thú
- **Ý đồ không gian & Topology:** Phế tích đá cổ đại khép kín với các bậc thang lớn và cấu trúc phòng sảnh phân cấp. Chi tiết mỹ thuật (rêu phong, hoa văn ấn mờ, ánh sáng tím) do [Art](../03-art/art-and-visual-production.md) sở hữu; design owner định nghĩa functional topology, encounter zones và ranh giới Boss.
- **Phân khu chức năng nghiêm ngặt:**
  + *Tiền môn và hành lang ngoài (Outer Gate & Corridors):* Các thềm đá bậc dẫn vào phế tích, do Xích Nham Lực Sĩ Lv 16 trấn giữ lối vào (cụm `HT1`, `HT6`).
  + *Trung sảnh và hai cánh tả/hữu (Great Hall & Wings):* Dãy hành lang đá với các bậc thang cao kết nối các phòng phụ, nơi Cổ Ấn Đao Vệ Lv 20 đứng gác (cụm `HT2–HT5`, cùng `HT7`, `HT8`). Mọi Cổ Ấn Đao Vệ đúng identity đều được xét Q12 theo [Quest owner](quests-and-narrative.md#mob-identity-credit); groups là placement/route, không whitelist.
  + *Khu vực cấm điện trung tâm — BossCombatArea:* Đại sàn đấu phẳng, sạch chướng ngại vật; **tách biệt tuyệt đối khỏi quái thường (normal-spawn exclusion)**. Đây là đấu trường dành riêng cho World Boss Huyền Nham Cự Thú trong Q12, đảm bảo telegraph đòn đánh của Boss luôn rõ ràng, không bị quái thường quấy nhiễu hay gây nhiễu loạn mục tiêu.

---

### Quy chuẩn địa hình trực giao và cơ chế di chuyển thế giới

| Thành phần | Luật bắt buộc |
| --- | --- |
| Đất/đá/thềm tự nhiên | Khối **Solid** có độ dày, fill kín, vách/đáy/bóng khép; không dải đất mỏng lơ lửng, không natural OneWay |
| Mặt di chuyển | Chỉ ngang/đứng trực giao; không playable slope/ramp/triangle. Mái/cành/núi hậu cảnh được vẽ chéo nhưng không thay mặt chân/collider |
| Structural OneWay | Chỉ ván/giàn tre/catwalk/ban công/sàn treo có dầm hoặc dây đỡ đọc rõ. Nhảy lên từ dưới, đáp từ trên, xuống bằng mép sàn |
| Di chuyển dọc | Jump (`↑`) và Fall ở mép; không ladder/rope/vine/climb, bám tường hay đu cột. Cầu thang là bậc trực giao hoặc decor |
| Nước nông | Có đáy đất thật; chỉ chạm nước bằng chân khi lội mới giảm nhẹ tốc chạy (TUNABLE). Trên cầu/đang nhảy không chậm; không bơi/chết đuối/thủy động lực học |

**Lối thông map và đối tượng tương tác:**

- `EdgeExit`: đi thủ công chạm vùng mép hoặc kích hoạt tương tác trong phạm vi `≤ 2,0 u` → chuyển map, có mũi tên + tên đích; **không vòm cổng dịch chuyển**. Khi bị khóa theo cấp (`requiredMinLevel`) hoặc nhiệm vụ (`requiredCompletedQuestId`), bật phản hồi chặn (`bounce-back`) kèm lý do cụ thể. Spawn đích nằm bên trong mép, ngoài trigger trả về để tránh ping-pong.
- `SpecialGate`: admission/state riêng kèm vật cản va chạm vật lý khi khóa (chặn đi qua và nhảy vượt) và phản hồi lý do chặn khi chưa đạt điều kiện. Huyền Môn đọc committed restoration flags + `Q11` Completed access; interaction cuối hay tự phản ứng còn OPEN. Luận Võ Đài cần giao kèo thách đấu.
- `SafeAnchor`: farm/combat có một điểm khôi phục cố định (`≤ 2,0 u` khi kích hoạt gắn điểm hồi sinh / hồi phục an toàn trên khu vực hợp lệ); Vân Khê Thôn/Thanh Trúc Viện dùng exact checkpoint hợp lệ hoặc anchor fallback. Short-resume trong grace giữ actor/vị trí runtime. Phiên mới theo [Online recovery](../02-technical/online-and-persistence.md#profile-authority); Arena không là recovery map. MapId invalid fallback Vân Khê Thôn, không hồi HP/MP miễn phí.
- `Chest` & `QuestProp`: phạm vi tương tác `≤ 2,0 u`. `Chest` lưu trạng thái mở một lần (`claimed`) — lần mở đầu trao Vàng/vật phẩm vào hành trang, các lần sau từ chối rõ lý do. `QuestProp` (ví dụ `HV_Q2_SupplyRack`, các điểm ấn `Q11`) chỉ kích hoạt khi nhân vật đang thực hiện đúng nhiệm vụ yêu cầu (`requiredActiveQuestId`).

---

**Fixed monster ladder — canonical:** 7 identities, 7 body rigs; AI dùng chung profile/capability khi phù hợp, không cần bảy implementation riêng. Sương Lang Lv4 giữ mẫu178; Trúc Giáp Thú Lv8 dùng mẫu131 Giao long tướng (`boss=0`), thay loài sói thứ hai. Huyền Nhãn Phong Lv10 dùng134, Xích Nham Lực Sĩ Lv16 dùng203, Cổ Ấn Đao Vệ Lv20 dùng218; xem [bộ hình và gap](../../art-source/references/nso/mobs/study/README.md).

Cấp/stat NSO không nhập vào game. Giữ stable internal IDs và toàn bộ số/cụm/loot/quest rules; đổi binding body và display name. Linh dùng aura tím/ấn sáng chung, không dùng màu thân làm dấu Linh.

| Mob identity | Lv | HP | ATK | EXP | Gold | Visual / AI reuse |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| Nấm Yêu | 2 | 43 | 8 | 15 | 7–12 | Base rig |
| Sương Lang | 4 | 96 | 12 | 22 | 11–18 | Base rig |
| Trúc Giáp Thú | 8 | 305 | 20 | 38 | 19–30 | Rig yêu thú giáp riêng; reuse GroundMelee profile |
| Huyền Nhãn Phong | 10 | 425 | 24 | 47 | 23–36 | Base rig |
| Đoạt Mạch Tặc | 13 | 634 | 32 | 63 | 29–45 | Base rig |
| Xích Nham Lực Sĩ | 16 | 877 | 41 | 81 | 35–54 | Base rig |
| Cổ Ấn Đao Vệ | 20 | 1253 | 54 | 108 | 43–66 | Base rig |

Level là nhận diện nội dung; không tạo thêm variant chỉ để mỗi level có một quái. Số bảng derive từ formula dưới; `MobDefinition.fixedLevel` và manifest phải khớp.

### Kế hoạch mật độ và phân bổ bãi quái hiện hành — CURRENT / TUNABLE AUTHORING PLAN

Dưới đây là kế hoạch phân bổ bãi quái (pockets) cho 5 bản đồ farm nhằm phục vụ việc authoring màn chơi (level design blockout) và kiểm thử hiệu năng. Các mốc số là **PROBE BASELINE / TUNABLE RANGE**, không phải trần cố định.

#### **Sương Hoa Nguyên** (Lv 1–5)

- **Ý đồ bãi và phân bố không gian:** Onboarding, đồi thấp, nương bậc và bìa rừng. Nhiều bãi nhỏ, không gian mở, tránh áp lực dồn dập.
- **Số cụm dự kiến (Pockets):** 8–10 cụm
- **Số quái hoạt động (Active Mob Budget):** 14–20 quái
- **Quy mô mỗi cụm (Group Size):** 1–2 quái / cụm
- **Phân bố tầng / nhánh:** Tuyến dưới/ven suối: Nấm Yêu (Lv 2). Đồi bậc giữa và thềm đông: Sương Lang (Lv 4).
- **Stable authored IDs / Quest anchors cần bảo toàn:** `DS1` (Nấm Lv2), `DS2` (Q4 Nấm Yêu), `DS3–DS6` (Q5 Sương Lang)
- **Điểm an toàn & Ranh giới cách ly:** Dải vào an toàn 6–8 u từ Vân Khê Thôn; các bãi Sói cách biệt đường về làng.

#### **Trúc Ảnh Lâm** (Lv 5–10)

- **Ý đồ bãi và phân bố không gian:** Rừng trúc rậm rạp, cầu gỗ, thềm đá cao thấp, kiểm tra di chuyển bậc và đánh quái theo nhóm.
- **Số cụm dự kiến (Pockets):** 9–11 cụm
- **Số quái hoạt động (Active Mob Budget):** 20–28 quái
- **Quy mô mỗi cụm (Group Size):** 2–3 quái / cụm
- **Phân bố tầng / nhánh:** Tuyến dưới ven suối: Sương Lang (Lv 4). Bãi trúc trung tâm & quanh ấn: Trúc Giáp Thú (Lv 8). Tuyến cầu trên cao & vách đá: Huyền Nhãn Phong (Lv 10).
- **Stable authored IDs / Quest anchors cần bảo toàn:** `TA1–TA3` (Sương Lang), `TA4` (normal slots), `TA5` (Huyền Nhãn Phong), `TA6` (Trúc Giáp Thú)
- **Điểm an toàn & Ranh giới cách ly:** Vùng an toàn 6–8 u tại cửa Sương Hoa Nguyên và cầu nối sang Bạch Vân Nhai.

#### **Bạch Vân Nhai** (Lv 8–13)

- **Ý đồ bãi và phân bố không gian:** Vách đá dựng đứng, thác nước, thềm đá bậc liên tục, mỏm cụt và đường vòng. Cung phát huy tầm xa, Kiếm gom góc hẹp.
- **Số cụm dự kiến (Pockets):** 8–10 cụm
- **Số quái hoạt động (Active Mob Budget):** 20–28 quái
- **Quy mô mỗi cụm (Group Size):** 2–3 quái / cụm
- **Phân bố tầng / nhánh:** Thềm trên cao quanh thác: Huyền Nhãn Phong (Lv 10). Các terrace đá bậc giữa, hốc hang và lối đèo: Đoạt Mạch Tặc (Lv 13).
- **Stable authored IDs / Quest anchors cần bảo toàn:** `BV1`, `BV2` (Huyền Nhãn Phong Lv 10), `BV3–BV5` (farm/progression Đoạt Mạch Tặc Lv 13)
- **Điểm an toàn & Ranh giới cách ly:** Thềm nghỉ an toàn 6–8 u đầu đèo và trước cửa sang Xích Nham Cốc.

#### **Xích Nham Cốc** (Lv 12–17)

- **Ý đồ bãi và phân bố không gian:** Mỏ khoáng cằn cỗi, đất đá đỏ, khe nứt sâu và ba khu vực trấn ấn. Quái trâu, áp lực chiến đấu tăng cao.
- **Số cụm dự kiến (Pockets):** 9–11 cụm
- **Số quái hoạt động (Active Mob Budget):** 24–32 quái
- **Quy mô mỗi cụm (Group Size):** 2–4 quái / cụm
- **Phân bố tầng / nhánh:** Vành đai ngoại vi và lối vào: Đạo Tặc (Lv 13). Hốc nứt mạch sâu và 3 khu trấn ấn: Xích Nham Lực Sĩ (Lv 16).
- **Stable authored IDs / Quest anchors cần bảo toàn:** `XN1–XN3` (Q10 Đạo Tặc Lv 13), `XN4–XN6` (Q11 Xích Nham Lực Sĩ Lv 16 tại 3 phong ấn)
- **Điểm an toàn & Ranh giới cách ly:** Vùng an toàn 8 u cửa ngõ vào và hành lang dẫn đến cổng Huyền Môn.

#### **Cổ Ấn Cấm Địa** (Lv 17–20)

- **Ý đồ bãi và phân bố không gian:** Phế tích cổ, đền thờ phong ấn, hành lang đá nguyên khối. Tách bạch hoàn toàn quái thường và khu vực Boss.
- **Số cụm dự kiến (Pockets):** 8–10 cụm thường + 1 Boss
- **Số quái hoạt động (Active Mob Budget):** 20–26 quái thường + 1 Boss
- **Quy mô mỗi cụm (Group Size):** 2–3 quái / cụm
- **Phân bố tầng / nhánh:** Tiền môn / ngoài cổng: Xích Nham Lực Sĩ (Lv 16). Hành lang / nội điện: Cổ Ấn Đao Vệ (Lv 20). Trung điện (BossCombatArea): Boss độc lập.
- **Stable authored IDs / Quest anchors cần bảo toàn:** `HT1` (Lực Sĩ), `HT2`, `HT3` (Đao Vệ), `HT4`, `HT5` (Q12 Cổ Ấn Đao Vệ Lv 20), `HT_BossLandmark` (Q12 Boss)
- **Điểm an toàn & Ranh giới cách ly:** **Boss Exclusion:** Tuyệt đối cấm quái thường trong BossCombatArea. Vùng vào Huyền Môn an toàn 8 u.

**Bảng danh mục bãi quái hiện hành (Candidate Manifest — PROBE / TUNABLE):**
Các ID cụm mới (`DS7+`, `TA7+`, `BV6+`, `XN7+`, `HT6+`) là các mã định danh authoring ổn định, không dùng chỉ số thực thể sống (live instance index). Level cố định theo loài quái vật (`fixedLevel`), không ngẫu nhiên hóa cấp độ trong cùng loài.

| Nhóm cụm / Map | Cụm ID | Mob identity | Level | Slots dự kiến | Vai trò / Ghi chú bố cục |
| --- | --- | --- | ---: | ---: | --- |
| **Sương Hoa Nguyên** | `DS1` | Nấm Yêu | 2 | 1 | Stable seed: Nấm khởi đầu ven đường |
| | `DS2` | Nấm Yêu | 2 | 1 | Quest anchor: Q4 Nấm Sương tutorial |
| | `DS3`–`DS6` | Sương Lang | 4 | 2 mỗi cụm (8) | Quest anchors: Q5 Sương Lang (4 cụm đồi cỏ bậc giữa) |
| | `DS7`, `DS8` | Nấm Yêu | 2 | 2 mỗi cụm (4) | Bổ sung: Dải nương thấp và bờ suối phía nam |
| | `DS9`, `DS10` | Sương Lang | 4 | 2 mỗi cụm (4) | Bổ sung: Gờ đồi phía đông và lối rẽ lên Trúc Ảnh Lâm |
| **Trúc Ảnh Lâm** | `TA1`–`TA3` | Sương Lang | 4 | 2 mỗi cụm (6) | Stable seeds: Bìa rừng trúc giáp ranh Sương Hoa Nguyên |
| | `TA4` | Trúc Giáp Thú | 8 | 2 | Normal farm slots; không quest authority |
| | `TA5` | Huyền Nhãn Phong | 10 | 3 | Stable seed: Nhịp cầu gỗ trên cao |
| | `TA6` | Trúc Giáp Thú | 8 | 2 | Quest anchor: Bãi trúc quanh trụ trấn ấn nứt |
| | `TA7`, `TA8` | Trúc Giáp Thú | 8 | 2 mỗi cụm (4) | Bổ sung: Tuyến rừng trúc trũng và khe đá phụ |
| | `TA9`, `TA10` | Huyền Nhãn Phong | 10 | 2–3 mỗi cụm (5) | Bổ sung: Mỏm đá cao nhìn ra vực và giàn ván bắc qua đèo |
| **Bạch Vân Nhai** | `BV1`, `BV2` | Huyền Nhãn Phong | 10 | 2 mỗi cụm (4) | Stable seeds: Vùng trời thềm thác nước phía tây |
| | `BV3`–`BV5` | Đoạt Mạch Tặc | 13 | 3 mỗi cụm (9) | Stable seeds: Ba thềm đá bậc giữa đường đèo (farm/progression; standard Q10 MobIdentity credit hợp lệ dù narrative landmarks ở Xích Nham Cốc) |
| | `BV6` | Huyền Nhãn Phong | 10 | 2 | Bổ sung: Thềm đá gần đỉnh thác đổ |
| | `BV7`, `BV8` | Đoạt Mạch Tặc | 13 | 2–3 mỗi cụm (5) | Bổ sung: Hốc đá cụt phía bắc và đường vòng chân vách |
| **Xích Nham Cốc** | `XN1`–`XN3` | Đoạt Mạch Tặc | 13 | 2/3/2 (7) | Quest anchors: Q10 Vật Chứng (khu mỏ ngoại vi) |
| | `XN4`–`XN6` | Xích Nham Lực Sĩ | 16 | 10 total; candidate split giữ 3, 3, 4 chỉ mật độ | Farm material Q11/scenery; không quota hay ba restored-fragment sources |
| | `XN7` | Đoạt Mạch Tặc | 13 | 2 | Bổ sung: Ngách đá hẹp phía tây |
| | `XN8`, `XN9` | Xích Nham Lực Sĩ | 16 | 3 mỗi cụm (6) | Bổ sung: Thềm đá nứt mạch ngầm và lối bậc đá dẫn vào phế tích |
| **Cổ Ấn Cấm Địa** | `HT1` | Xích Nham Lực Sĩ | 16 | 2 | Stable seed: Tiền môn phế tích |
| | `HT2`, `HT3` | Cổ Ấn Đao Vệ | 20 | 3/2 (5) | Stable seeds: Hành lang ngoài và cầu thang đá dẫn vào cấm điện |
| | `HT4`, `HT5` | Cổ Ấn Đao Vệ | 20 | 3 mỗi cụm (6) | Quest anchors: Q12 Đao Vệ trước cửa Boss |
| | `HT6` | Xích Nham Lực Sĩ | 16 | 2 | Bổ sung: Ngách phế tích phía đông |
| | `HT7`, `HT8` | Cổ Ấn Đao Vệ | 20 | 2–3 mỗi cụm (5) | Bổ sung: Cánh tả và cánh hữu sảnh tế lễ |
| | `HT_Boss` | Huyền Nham Cự Thú | 20 | 1 | Khu vực Boss độc lập (`BossCombatArea`), cấm quái thường |

> Candidate manifest trên là **initial blockout candidate**, không phải danh sách đóng kín. Có thể thêm `BV9+`, `XN10+`, `HT9+` nếu playtest cần đạt phần trên của range (ví dụ 10 cụm thay vì 8). Tổng số cụm cuối cùng vẫn OPEN/TUNABLE; capability đánh xa của bảy quái thường đã chốt ở phần chiến đấu bên dưới.

---

<a id="terrain-rules"></a>

**LOCKED địa hình:** đất/đá tự nhiên là **khối solid có độ dày**, fill, mặt trên ngang, mặt đứng, đáy/bóng và góc khép. Đồi/núi xây bằng khối bậc/terrace liên tục; có thể có hốc, hang, khe dọc và mỏm nhưng không giả núi bằng dải tự nhiên mỏng nổi. Mặt chơi chỉ ngang hoặc đứng: không slope/ramp/triangle, collider đứng được xoay hay mặt chéo. Mái/cành/núi nền có thể vẽ chéo; collision chơi vẫn trực giao.

**One-way hiếm, chỉ cho cấu trúc hợp lý:** ván mỏng, giàn/catwalk, ban công nhẹ, sàn tạm hoặc sàn treo/tựa vách, có dây/dầm/cột/bracket đỡ rõ. Đất/đá tự nhiên không one-way. Solid phải dày/khép; one-way mỏng/có khoảng trống dưới; background/decor tương phản thấp và không giả mặt đứng được. Vật trông như cầu thang/sàn phải chơi được đúng hình hoặc đổi hình đủ rõ.

Dòng sông đi được dùng rãnh nước nông trên đất có mặt đỡ. Dùng mố hoặc cột chống nối tới đáy cho cầu. Sàn một chiều cần lối xuống đi được qua mép.

Kit công trình tái dùng cột, dầm, sàn, cầu, ban công, tường, mái, vòm/cổng và block step; landmark chỉ cần vài mặt collision sạch. Không procedural building, không polygon collider bám toàn silhouette. Mái làm route phải có mặt ngang/bậc riêng. **Không ladder, rope/vine/pole/wall climb, Climb action/state/animation.** Di chuyển vẫn Move/Jump/Fall; cầu thang là khối bậc trực giao hoặc decor rõ.

**HomeRegion / WalkRegion:** HomeRegion là vùng hoạt động gốc của cụm; WalkRegion/SurfaceId là địa hình quái được phép đi, có HomeSpan khi cần. Ground mob tuần tra trong vùng đã author, gặp mép không có nền nối thì quay đầu, không tự rơi/nhảy/drop hoặc tìm đường nhiều tầng. Hai bậc chỉ nối được với AI nếu có đường đất trực giao liên tục thật; route player phải jump/drop không tự là route quái.

Passive aggro ưu tiên mục tiêu local có đường tiếp cận hoặc nằm trong vùng đánh xa hợp lệ. **Tuning mẫu gameplay chuẩn:** quái đất ưu tiên giữ cùng tầng/vùng home, đánh theo nhịp ổn định; hostile hit/group wake vẫn cho đánh xa khi hợp lệ. Giá trị/bố trí và giới hạn local theo [Mẫu gameplay chuẩn Unity](../04-production/gameplay-template.md), chưa áp cố định thành balance production cho mọi map về sau.

Bị đánh ngoài passive aggro vẫn tạo threat/wake; báo động chỉ cùng SpawnGroup, không lan recursively sang group bên cạnh.

**Return:** mục tiêu ra khỏi leash, hoặc không còn đường tiếp cận lẫn đòn đánh xa hợp lệ sau grace thì quái về home; xét threat hợp lệ khác trước. Mục tiêu khác tầng nhưng còn trong tầm/vertical band/LoS được chọn vẫn có thể bị bắn; thiếu đường đi không tự kích hoạt Return. Cung kite bằng range, nhịp đánh và cơ động; mọi quái thường có đánh xa nên không hứa no-hit chỉ nhờ đứng ngoài tầm cận chiến.

Geometry vẫn phải tránh safe perch vô hạn, không thêm teleport/jump tầng.

Chốt2026-11-13: quái thường không tự hồi HP, kể cả trong Return hoặc đã về home; chỉ đời mới sau respawn mới đầy HP. Return hủy đòn chưa xử lý, xóa target/threat/status nhưng giữ HP và damage contribution tới hết đời quái. Exact grace, tốc Return, invulnerability/targetability còn OPEN/TUNABLE; không miễn damage tức thì chỉ vì player nhảy. Focus có thể giữ Returning target để quan sát. Return không loot, reroll hoặc tạo life mới.

**Nước nông:** lòng nước có đáy đất thật. Theo chốt2026-11-13, đứng yên trên mặt nước sẽ chìm xuống đáy, sau đó đứng/đi lại bình thường ở dưới; không kéo hình lên mặt khi bắt đầu đi. Nhảy lên khỏi nước rồi di chuyển đủ nhanh mới duy trì đi trên mặt; dừng lại thì chìm tiếp. Chỉ giảm tốc khi chân đứng trong nước, không áp trên cầu/đang nhảy. Không thêm swimming, drowning hoặc fluid physics P0. Hình nước/thác không tự quyết collision hay sát thương. Độ sâu và tốc cần playtest trước production; tuning ngoại lệ NSO theo room owner.

Farm bãi gần cấp trong khoảng thưởng các mục liên quan; quái cao cấp hơn vẫn có thưởng nếu trong khoảng, nhưng không bảo đảm an toàn. Identity/cấp quái quyết định bậc đồ rơi; map quyết định nguyên liệu và sắc thái. **[Farm Matrix Lv 1–20](../04-production/playtest-and-balance.md#farm-progression)** giữ derived HP / EXP / Gold, không copy stats table vào design owner. Measure solo / 2 / 3 / 4 players, wait / crowd / CPU / network và run-back trước capacity claim; low-level pockets ít slot có thể cần rotate, không thêm Party / Channel.

## Chiến đấu và vòng đời quái

| Normal archetype | AI | Move u / s | Melee / ranged u | Interval | Visual đánh xa |
| --- | --- | ---: | --- | ---: | --- |
| Nấm Yêu | GroundMelee + Ranged | 1,2 | 0,8 / 5 | 1,8 s | Linh Đạn chung, speed 5 u / s |
| Sương Lang | GroundMelee + Ranged; chase nhanh | 2,4 | 1,0 / 5 | 1,3 s | Linh Đạn chung, speed 5 u / s |
| Trúc Giáp Thú | GroundMelee + Ranged; reuse profile | 2,4 | 1,0 / 5 | 1,3 s | Linh Đạn chung, speed 5 u / s |
| Huyền Nhãn Phong | Ranged / Flying | 2,0 | — / 5 | 1,6 s | Visual generic, speed 5,5 u / s |
| Đoạt Mạch Tặc | GroundMelee + Ranged | 2,2 | 1,2 / 5 | 1,5 s | Động tác + impact mục tiêu; speed visual 5 u / s nếu có đạn |
| Xích Nham Lực Sĩ | GroundMelee + Ranged | 1,4 | 1,1 / 4,5 | 2,0 s | Động tác + impact mục tiêu; speed visual 4 u / s nếu có đạn |
| Cổ Ấn Đao Vệ | GroundMelee + Ranged | 1,8 | 1,4 / 6 | 1,6 s | Động tác + impact mục tiêu; speed visual 6 u / s nếu có đạn |

**LOCKED 2026-11-07: cả bảy quái chiến đấu thường đều đánh xa được; Bù Nhìn không tấn công.** Sáu quái đất dùng chung GroundMelee + Ranged/Hybrid, Ong dùng FlyingRanged; không AI riêng theo tên loài. Chọn melee/tiếp cận/ranged theo chốt dưới; khác tầng không có đường đi vẫn có thể đánh xa khi đủ range/vertical/LoS.

Chốt2026-11-13: quái đất ưu tiên tiếp cận vào melee khi cùng nền, player trong WalkRegion và còn đường đi hợp lệ, kể cả khi đã đủ range xa. Con phía sau bị staging/cụm chặn bước vẫn được đánh xa; khác tầng/ngoài vùng đi dùng ranged nếu range/vertical/LoS hợp lệ. Nếu chưa có đòn hợp lệ thì tiếp cận trong bounds rồi áp Return ở trên. Cận/xa chung một interval/action, không đổi loại/origin/facing giữa windup. Trong thời gian chờ nhịp tiếp theo vẫn áp sát theo crowd flow. Tham số trong bảng là BASELINE/TUNABLE; Linh Đạn source-style hiện mới áp ở local probe, không thay mọi profile production bằng số tick NSO. Tường chặn đòn cả hai phía, kiểm start/resolve; geometry LoS/propagation còn phải probe.

Boss giữ bộ chiêu riêng, 141/204 chỉ là hai phương án hình của một Boss.

FlyingBox của Ong ~6 × 3 u là phạm vi bay, không phải độ cao lơ lửng cố định. Ong phải tiếp cận vào vùng cận chiến theo chiều dọc khi giao tranh và không nhận đẩy lùi. Arena thử lao cắn từ một khoảng gần, leo lại độ cao rồi lơ lửng vỗ cánh khi đã vào vị trí chờ cú tiếp theo. Thời gian bay và tiếp cận thử tại PHY-01/ART-01. Quái thường gốc dùng động tác ra đòn rồi phóng Linh Đạn dùng chung, chốt màu vàng, cấu hình scale/speed/trail; không đứng im phát đạn.

Các mẫu lấy từ Boss NSO làm quái thường (Đạo Tặc/Lực Sĩ/Đao Vệ) giữ động tác gốc và đặt impact tại người bị đánh. Arena thêm một đốm sáng bay trước hit để báo hướng đòn. Đây là hai cách trình bày cùng capability ranged, không hai resolver. Pose có thể reuse Attack cận chiến nếu anticipation→release→recovery rõ.

Sau thẩm Nấm53/Lực Sĩ203, đã chọn đạn vàng có dư ảnh tại vị trí cũ và duyệt reference gần/xa đủ roster ngày2026-11-07; Sói dùng đầu đạn lớn hơn Nấm/Trúc/Ong. Đạo Tặc/Lực Sĩ/Đao Vệ giữ thân tại chỗ, chuyển riêng mảnh attack VFX tới mục tiêu và bám người bị đánh trong phần hiệu ứng còn lại; không đặt lửa tại caster hoặc gây thêm damage theo hình. Hai phương án hình Boss có reference riêng, không đổi bộ chiêu Boss. Mẫu đạn trắng/xanh cũ đã loại; reference không thay nghiệm thu Unity.

Tốc visual trong bảng chỉ có tác dụng khi visual có đường bay, không đặt thời điểm damage.

Chỉ số quái thường cấp L trong bản demo dùng chung cho Online và Offline. Làm tròn theo `floor(x + 0.5)` sau khi áp dụng hệ số. Bù Nhìn giữ 60 HP và không đánh trả.

- Với L ≤ 5, HP bằng `round(0.9 × (40 + 1.04 × L³))`. Với L > 5, đặt `x = L − 5`, HP bằng `round(0.9 × (170 + 50 × x + 2.1 × x²))`.
- ATK bằng `round(0.9 × (6 + 1.5 × L + 0.06 × L²))`, DEF bằng `round(2 + 0.8 × L)`, ACC bằng `60 + 4 × L`, EVA bằng `20 + 2 × L`.
- Giữ nguyên phần thưởng. `NormalEXP = round(10 + 2.5*L + 0.12*L*L)`; `GoldMin = 3 + 2*L`; `GoldMax = 6 + 3*L` (integer uniform inclusive).

So với bản chơi ở `09075f4e`, quái thường cả 20 cấp đều giảm máu và công. Ví dụ Cổ Ấn Đao Vệ cấp 20 giảm từ 2.713 xuống 1.253 HP, từ 140 xuống 54 ATK. Linh Biến nhận chỉ số cơ bản mới trước khi áp dụng [hệ số riêng đã giảm](#linh-bien).

Quái thường và Linh Biến cùng hồi sinh sau **25 giây** kể từ lúc chết. Khi thử các mốc 20, 25 và 30 giây, kiểm tra xem người chơi có thể dọn bãi A, nhặt đồ, đi qua B, C, D rồi quay lại mà ít phải đứng đợi hay không.

Với trang bị Common +0 và quái cùng cấp, đo lại thời gian hạ quái ở đầu, giữa và cuối game. Các mốc 2–4, 3–6 và 4–8 giây là mục tiêu thử nghiệm. Kiểm tra riêng người chơi cấp 15 chưa có đại chiêu đánh Xích Nham Lực Sĩ cấp 16, nhóm 2–4 quái và Linh Biến của Q8.

**Đòn cận chiến của quái:** đi vào vùng phát hiện vẫn khiến quái nhận diện và đuổi, nhưng chạm thân không gây sát thương. Quái tiếp cận tới tầm, quay mặt, lấy đà và khóa hướng; tại thời điểm trúng mới kiểm vùng đánh phía trước, rồi hồi thế hoặc đổi vị trí ngắn nếu có chỗ hợp lệ.

Người chơi chạy ra sau, nhảy khỏi khoảng cao hoặc rời vùng đánh trước thời điểm trúng thì đòn hụt. Animation đã bắt đầu không bảo đảm gây sát thương; quái không quay 180° giữa cú vung.

**Đòn xa hoặc kết hợp gần/xa:** nhận mục tiêu → ngắm/lấy đà → tới thời điểm xử lý → máy chủ xét kết quả → phát động tác và hiệu ứng trúng, kèm đạn hình ảnh khi cần. AnimationEvent chỉ điều khiển hình ảnh.

Quái thường dùng hệ số đòn 1.0, CritChance 0 trong P0 và công thức Damage chung. Kích thước vùng đánh, khoảng cao và thời gian lấy đà cụ thể phải kiểm tại PHY-01/ART-01.

<a id="melee-crowd"></a>

**Melee crowd — flow tái sử dụng:** `Approach → Contact hoặc Staging → Attack → Recovery/Reposition`. `Staging` là vị trí chờ gần tầm đánh: quái sau phải chờ/chỉnh bước có lý do đọc được, không trông như bị đồng đội chắn tường. **Occupied != blocked:** chỗ đã có quái không đồng nghĩa terrain wall. Không body blocking Player–Mob/Mob–Mob; chỉ separation nhẹ cho hình dễ đọc.

- Quái trước có thể nhường điểm tiếp xúc trong recovery; quái sau tiến/chỉnh vị trí hợp lệ. Quái phía sau được bắn bằng capability vốn có khi trong tầm hợp lệ, không phải chờ contact/token; không teleport hoặc tăng range vì đông quái.
- Ưu tiên chỗ trái/phải trên WalkRegion, hòa dùng ID ổn định; deadband và thời gian hạn chế đổi phía 1,5 s là BASELINE/TUNABLE. Không đảo phía liên tục sau mỗi hit.
- Khi đã chạm tầm hoặc chồng vị trí, không tự lùi chỉ để giữ khoảng cách với player/đồng đội. Separation chỉ hạn chế bước tiến; không đẩy dây chuyền cả đàn. Cú bật lùi do trúng đòn chỉ áp lên quái thực sự bị đánh, không lan sang hàng xóm.
- Không formation cứng, bốn slot cố định, vòng tròn hoặc group attack token. Recovery/reposition dùng interval hiện có, không thêm cửa miễn đòn hoặc tăng HP/range/tốc độ để ép metric.
- Origin/facing lúc windup/hit không bị steering thay đổi; phase lệch nhau theo life. N-player probe phải kiểm nhiều target và cụm trong cùng camera.

**Chọn người để đuổi/đánh:** mỗi quái có bảng `Threat[playerId]` và `Contribution[playerId]` riêng. Ban đầu chọn người hợp lệ gần nhất hoặc người đánh đầu tiên. Sát thương trực tiếp và theo thời gian cộng lượng HP thực mất, có giới hạn sát thương vượt máu và chống ghi trùng.

Quái giữ mục tiêu hiện tại cho tới khi người khác có mức đe dọa lớn hơn 0 và đạt ít nhất 1,25 lần mục tiêu cũ. Nếu mục tiêu cũ chết, mất kết nối, khác MapId, vượt giới hạn đuổi hoặc không còn hợp lệ, chọn người hợp lệ có đe dọa cao nhất; hòa thì theo playerId. Nếu không có mức đe dọa, chọn người hợp lệ gần nhất trong vùng phát hiện.

Báo động trong cụm chỉ đánh thức quái; từng con tự chọn mục tiêu và xử lý đòn. Chốt2026-11-13: Return xóa target/đe dọa/trạng thái và hủy đòn chưa xử lý, nhưng giữ damage contribution tới hết đời quái. Đóng góp của người đánh trước không mất chỉ vì quái quay về home; không ghi lại damage thành một hit mới.

Quái thường không tự hồi HP trong hoặc sau Return. Chỉ respawn đời mới mới đầy HP; DEV reset là công cụ sân thử riêng. Targetability/invulnerability khi Return còn OPEN/TUNABLE. Linh Biến dùng cùng quy tắc chọn mục tiêu, không chỉ đuổi người gần nhất.

<a id="linh-bien"></a>

**Linh Biến trong bãi quái.** Mỗi lần sinh ngẫu nhiên của quái thường từ cấp 8 có xác suất **2%** thành Linh Biến (`LinhBienChance = 0.02`). Tối đa 3 con mỗi loài trên một bản đồ. Online giới hạn thêm 6 con trên cả bản đồ. Khi khởi tạo bãi, mỗi loài đủ điều kiện có ít nhất một con nếu còn chỗ. Sau khi chúng chết, bãi có thể tạm hết Linh Biến. Quay về vị trí gốc, ẩn rồi hiện lại bản đồ hoặc nối lại phiên không làm thay đổi loại quái đang sống.

Giữ các vị trí cố định của sân thử. Riêng Offline, ở bước săn Linh Biến của Q8 tại Trúc Ảnh Lâm, sau 8 lần hạ đúng loài, luật hỗ trợ cho phép Trúc Giáp Thú hồi sinh thành Linh Biến trong giới hạn trên. Online không giữ chỗ riêng cho người làm Q8.

Khi chết, slot dùng deadline 25 s như normal; lần spawn sau mới xét variant.

| Modifier | BASELINE / TUNABLE |
| --- | --- |
| Stat | HP × 4, ATK × 1,25 làm tròn. DEF / ACC / EVA / MoveSpeed giữ base |
| Reward | EXP × 3; Gold × 3; physical loot theo Linh Biến profile các mục liên quan, không nhân EXP / Gold × 5 |
| Visual / count | Same sprite / animation / AI / projectile / threat; scale ~1,20–1,30, aura / name / HP bar; chiếm một normal slot, không thêm mob identity / rig |

<a id="q8-bounded-path"></a>

**Q8 Online** dùng bãi quái chung. Không tạo quái riêng, giữ chỗ hay ép quái chuyển thành Linh Biến theo tiến độ nhiệm vụ. TA4 vẫn hai normal slots trong seed; `TA4.slot1` nếu authoring dùng chỉ là normal identifier, không authority Q8. Mọi new life roll theo Linh policy trên; đang sống giữ life/variant, không demote/reset để làm quest. Dev Force chỉ test.

Q8 dạy tìm Trúc Giáp Thú Linh Biến trên các farm pockets, không ping tọa độ. Credit ≥20% theo [Quest owner](quests-and-narrative.md#q8-credit-review), không gắn SpawnGroup. **OPEN availability/pacing:** các slot dùng chung không bảo đảm đúng Trúc Giáp Thú hoặc tất cả người săn đủ contribution. Không hứa bounded no-starvation từ tỉ lệ 2% hoặc counts panel.

Rate/density tune chỉ sau Q8-01, không thêm quest scheduler.

<a id="map-population-info"></a>

**Map Info — CURRENT DIRECTION:** panel nhỏ chỉ MapId hiện tại, counts server-owned: living ordinary mobs (bao gồm Linh), Linh subset, NPC hiện diện, Boss count/alive khi phù hợp. Không double-count Linh vào tổng, không cộng Boss vào ordinary count.

**ENGINEERING RECOMMENDATION:** count living nonterminal entities đã admit kể cả dormant/outside camera; dead/corpse/terminal-pending không living, slot chờ respawn không count. Exact labels/visual OPEN, dùng định nghĩa chung cho snapshot và delta; không suy từ rendered objects hoặc số authored slots.

Không tọa độ/pocket/minimap ping/arrow Linh, không identity disclosure thêm vào panel khi chưa duyệt. Counts tổng Linh không đồng nghĩa Trúc Giáp Thú Linh Biến tồn tại. Map admission xử lý due lifecycle hợp lệ trước population snapshot; wake không reroll life đã tồn tại. Snapshot/revision/map generation, late packet và reconnect thuộc [Runtime](../02-technical/gameplay-runtime.md#map-info-runtime).

Boss banner hiện hành giữ, panel không thay global announcement.

<a id="world-boss"></a>

**Một World Boss chung:** Lv 20 Huyền Nham Cự Thú, HP **18.000**, ATK **96**, DEF **18**, ACC **140**, EVA **60** trong bản demo. Ngay trong Cổ Ấn Cấm Địa, không scene / story instance / cổng arena / gate Lv 20 riêng. Q11 hoàn thành mở toàn map; người đi ngang thấy trận đánh. Landmark có khoảng trống đọc vùng báo trước đòn, BossCombatArea radius 15 u TEST; không đặt quái thường trong vùng đánh Boss.

World mới Boss có sẵn; sống thì không spawn thêm; chết đặt nextSpawn = deathUtc + 15 phút; tới deadline chỉ spawn nếu không có entity. Reset khi wipe không coi là death, không roll loot / đổi deadline. Demo Boss có sẵn, respawn 60 s override rõ; release target 90–150 s trong benchmark đầu với hai endgame players, không auto-scale HP theo số người hoặc giới hạn world ở hai người.

| Pattern | Power | Telegraph | CD / interval | Shape |
| --- | ---: | ---: | ---: | --- |
| Basic | 1,00 × | — | 1,8 s | Melee |
| Nham Trảo | 1,20 × | 0,5 s | 2,5 s | Frontal cone |
| Địa Chấn | 1,50 × | 1,0 s | 6 s | Ground AoE, nhảy né |
| Nham Thạch Rơi | 1,80 × | 1,2 s | 8 s | Ba vùng đất, đặt quanh tối đa ba vị trí người chơi hợp lệ; mỗi người chỉ chịu tối đa một vùng trong một lần tung |

Boss chỉ bắt đầu **một action tại một thời điểm**: ngoài tầm đánh/aggro Boss giữ nhịp tuần tra (`Idle/Patrol`); khi giao chiến xen kẽ nhịp đòn đánh thường `Basic` (`2` đòn giữa mỗi kỹ năng đặc biệt, TUNABLE) rồi chọn kỹ năng đã hết hồi chiêu theo thứ tự Địa Chấn → Nham Thạch Rơi → Nham Trảo, nếu chưa có thì đánh thường. Hồi chiêu tính từ lúc bắt đầu action; vùng báo đòn đã phát không bị action mới chen vào. Ba vùng Nham Thạch Rơi không chồng hitbox gây double-hit; khi chỉ có một/hai mục tiêu, vẫn ba vùng tách nhau theo anchor quanh vị trí hợp lệ, không nhắm một người ba lần.

Cuồng Mạch đổi nhịp action **sau** action hiện tại;

Băng Hàn chỉ giảm tốc đồng hồ chờ action tiếp theo. Độ rộng vùng, khoảng cách né và nhịp telegraph cần kiểm trên scene thật, không đổi quy tắc này khi chưa có evidence.

Boss threat = ActualHpLost, highest alive valid trong BossCombatArea; retarget invalid hoặc khoảng 1 s, không dùng sticky normal multiplier. Không ai alive trong area liên tục 10 s → reset HP / position / threat / contribution / status / phase. Corpse không ngăn reset.

**Cuồng Mạch P0** một lần khi HP ≤ 30%: tint / glow / roar / local shake, future cadence × 0,8 TEST (CD / interval giảm 20%), không tăng ATK / cắt telegraph / reschedule action đang chạy. Linh Giáp / Vỡ Thế P1.

Boss eligibility / corpse / EXP / Gold / pile / Journey theo **các mục liên quan reward contract**; Q12 dùng active-step damage (các mục liên quan), không personal set. Damage clear khi reset. Sau chính tuyến: Cổ Ấn Cấm Địa / Linh → Rare / Epic → enhance → shared Boss / Dư Ảnh → build / PvP; không daily / dungeon mới.

> **Implementation:** [Technical — timer và Boss lifecycle](../02-technical/online-and-persistence.md#timers)

---

### Dependency thiết kế: input, density, terrain và quest

Tách chọn/thực thi cho phép chọn S2 trước rồi Execute theo ý định rõ, một intent mỗi lần bấm; không bắt chọn lại S2 mỗi đòn. Bỏ letter keys khỏi movement để thử Execute/Interact/dùng đồ/menu RPG; **phím chính xác vẫn OPEN**. AUTO tìm cục bộ theo kỹ năng/khả năng tới đích, click ghim đích, Tab đổi cục bộ theo thứ tự ổn định; vùng tìm/giữ/thực thi tách nhau.

Chết hủy lệnh chờ nhưng giữ focus hợp lệ để xem trận cùng farm và HP thay đổi; focus đời cũ không tự gắn quái respawn.

**Phân tích mật độ — Tăng số pocket thay vì gom blob:**
- *Gameplay & Combat flow:* Tăng số bãi nhỏ độc lập (1–3 quái/cụm) trên các tuyến/thềm địa hình thay vì gom 8–10 quái thành một khối dồn cục (`blob`). Gom blob sẽ phá vỡ cơ chế xếp hàng tiếp cận (`crowd staging`), khiến quái chồng lấn khó đọc, đồng thời tạo ra lượng sát thương dồn tức thời quá lớn khiến người chơi không thể phản ứng. Bố trí nhiều cụm nhỏ giúp duy trì nhịp độ ra đòn nhanh của S1/S2 và tạo điều kiện cho Kiếm tận dụng propagation gần primary tối đa3 mục tiêu hoặc Cung tận dụng tầm xa/Spread để xử lý nhiều mục tiêu.
- *Online co-farm & Contention:* Trong môi trường trực tuyến N-người chơi, nhiều cụm độc lập (ví dụ Sương Hoa Nguyên 8–10 cụm, Trúc Ảnh Lâm 9–11 cụm, Bạch Vân Nhai 8–10 cụm, Xích Nham Cốc 9–11 cụm, Cổ Ấn Cấm Địa 8–10 cụm) cho phép các nhóm người chơi chia nhau các khu vực farm mà không bị nghẽn (bottleneck). Đồng thời giảm nguy cơ quái bị hạ gục quá nhanh trước khi người chơi kịp đạt ngưỡng đóng góp 20% máu để nhận tín chỉ nhiệm vụ.
- *Thị giác camera tiêu chuẩn:* Bố trí theo tầng (dưới 1–2 quái, giữa 1–3 quái, trên 1–2 quái, nhánh phụ 1–2 quái) giúp một khung hình camera có thể bao quát 5–8+ quái cùng lúc, tạo cảm giác thế giới hoang sơ, nguy hiểm và đông đúc, nhưng aggro vẫn được giữ độc lập nhờ ranh giới `HomeRegion` và `WalkRegion` riêng biệt.
- *Tải CPU / Physics / Network:* Phân tán quái theo các `SpawnGroup` nhỏ độc lập giúp AI server dễ dàng đưa các cụm không có người chơi vào trạng thái ngủ (dormant). Do địa hình hoàn toàn trực giao, không có dốc (`no slope`) và không có leo trèo (`no climb/ladder`), quái chỉ tuần tra trên mặt phẳng ngang của vùng đi lại được chỉ định, tránh requirement tìm đường nhiều tầng; chi phí AI/physics/network vẫn phải benchmark, không suy bằng0.
- *Boss Exclusion Rule:* Tại Cổ Ấn Cấm Địa, việc loại trừ tuyệt đối quái thường khỏi `BossCombatArea` bảo vệ tính toàn vẹn của cuộc chiến với Boss Huyền Nham Cự Thú, ngăn chặn các trường hợp quái thường quấy rối telegraph hoặc bị lợi dụng để farm hồi phục/tích nộ ngoài ý muốn.
- *Dữ liệu lịch sử vs Kế hoạch hiện hành:* Mốc 28 cụm / 66 slots và khoảng cách tâm 18–20 u là seed lịch sử để đối chiếu prototype; kế hoạch authoring hiện hành đưa ra các khoảng ngân sách mục tiêu (14–20 ở Sương Hoa Nguyên, 20–28 ở Trúc Ảnh Lâm/Bạch Vân Nhai, 24–32 ở Xích Nham Cốc, 20–26 ở Cổ Ấn Cấm Địa). Các mã authored ID mới (`DS7+`, `TA7+`, `BV6+`, `XN7+`, `HT6+`) mở rộng số cụm mà không làm xáo trộn các Quest Anchor IDs gốc (`DS2`, `DS3–DS6`, `TA4`, `TA6`, `XN1–XN6`, `HT4–HT5`, `HT_BossLandmark`) cũng như các stable authored seed IDs (`TA5`, `BV1–BV5`, v.v.).

**Phân tích thiết kế địa hình trực giao (Orthogonal Terrain Rationale):**
- *Gameplay positions và terrain:* mặt trực giao giúp grounded/WalkRegion/LoS queries dễ author và kiểm. Player damage theo [primary/propagation contract](combat-and-character.md#target-propagation), không Arc/Line VFX collider. Terrain không tự chứng minh deterministic networking; cùng definitions/clock/authority và probes mới chứng minh kết quả. Mob melee/Boss telegraph vẫn có vùng vị trí để né.
- *Bảo vệ tính toàn vẹn của AI quái vật:* Quái vật mặt đất (Sói, Nấm, Trúc Giáp Thú, Đạo Tặc, Lực Sĩ, Đao Vệ) không có logic leo trèo phức tạp. Nếu map có thang dây hay cơ chế leo (`ladder/climb`), người chơi chỉ cần đu trên thang hoặc đứng trên vách hẹp bắn tỉa quái bên dưới mà quái không thể phản ứng, biến toàn bộ bãi quái thành bia tập bắn vô dụng. Việc triệt tiêu thang leo và thay bằng các khối bậc nhảy trực giao (`stepped blocks`) giúp author các phép kiểm tra tiếp cận (`reachability evaluation`) rõ ràng; geometry thật vẫn phải kiểm để loại perch.
- *Quy tắc sàn One-way khắt khe:* Đất đá tự nhiên không bao giờ là one-way platform để tránh cảm giác phi lý (đất đá không thể nhảy xuyên từ dưới lên). Sàn one-way chỉ dành cho kết cấu mỏng nhân tạo có trụ/dầm/dây treo (ván gỗ, giàn catwalk, ban công, sàn treo). Người chơi nhảy từ dưới lên sàn và đi qua mép để xuống tầng thấp.
- *Vùng nước nông (Shallow Water):* Lòng suối cạn có đáy đất thật, người chơi lội qua bị giảm tốc nhẹ khi chân chạm nước, nhưng khi đi trên cầu gỗ hoặc nhảy trên không thì giữ nguyên tốc độ. Không bổ sung cơ chế bơi lội hay đuối nước để tránh phình to phạm vi animation, trạng thái và vật lý.

**Kiting hợp lệ vs Lỗi góc chết (Legitimate Kiting vs Safe Perch Exploit):**
- *Bản sắc class của Cung thủ:* Cung thủ sở hữu tầm đánh xa 6,5 u và độ cơ động cao. Việc liên tục di chuyển lùi bước, vừa chạy vừa bắn và nhảy qua lại giữa các thềm đá trên cùng một tuyến đường đi lại được (`reachable path`) để giữ khoảng cách, né đòn cận chiến và tìm nhịp ngoài tầm đánh xa của quái là kỹ năng hợp lệ. Quái có đánh xa nên không bảo đảm luôn no-hit; tầm và nhịp phản công cần kiểm với Kiếm/Cung.
- *Xử lý lỗi góc chết bằng Return:* Khi không còn tiếp cận/đánh xa hợp lệ sau grace hoặc vượt leash, quái quay về home, hủy đòn chưa xử lý và xóa threat/status. Giữ HP đã mất và contribution đến hết đời, không tự hồi máu; respawn mới đầy HP. Không bỏ range/vertical/LoS/leash để khắc chế Cung; targetability/invulnerability/tốc Return vẫn cần probe.

<a id="a07"></a>

## A07 — quyết định liên quan

**A07 Dummy** — HP60/respawn25s giữ BASELINE/TUNABLE; **5 placements3+2** đã duyệt, cùng identity/pool. DEF/EVA và contention cần probe, không đổi timer sang3–5s để chữa tutorial hoặc thêm adaptive HP/DPS Meter.

**A07** — ART-01/QUEST-03/SCOPE-01: placements không còn OPEN về số; exact tọa độ/clearance là authoring PROBE, timer tuning chỉ sau evidence. Respawn life mới vẫn tính standard kill theo Quest owner.

<a id="a10"></a>

## A10 — quyết định liên quan

**A10 Tầng/AI/projectile mask** — LOCKED bảy normal có đánh xa, sáu ground Hybrid + một FlyingRanged; Dummy không đánh. Vùng đi được/bounds logic giữ nguyên. Tường chặn đòn hai phía đã chốt; A/B cho geometry one-way/propagation còn PROTOTYPE tại P09; không navigation nhiều tầng/full geometry LoS.

**A10** — PHY-01 / ART-01 · APPROVED logical lane/flying bounds và tường chặn đòn hai phía; geometry/propagation LoS còn PROTOTYPE; Roster đánh xa đã LOCKED; exact range/vertical/timing và Return/grace/invuln/speed/targetability OPEN/TUNABLE; quái thường không auto-heal, contribution giữ tới hết đời. Không tự khóa immune hoặc navigation; terrain/no-slope/no-climb đã LOCKED, không nằm trong options này.

Các hướng Đông/Tây/Bắc/Nam trong ý đồ blockout là nhãn quy hoạch/nhánh, không chỉ định nghiêng camera hoặc thêm depth traversal. Projection luôn theo [pure side-view Art lock](../03-art/art-and-visual-production.md#visual-perspective).

<a id="quest-farm-placement"></a>

## Placement/route và quest credit là hai trách nhiệm

Candidate manifests ở trên giữ stable groups/slots và budgets, **không phải quest eligibility whitelist**. Các nhãn “quest anchor” ở DS2/DS3–6/TA4/TA6/XN1–6/HT4–5 là bãi/đường dẫn gợi ý, không giới hạn standard kills; Quest owner kiểm MobIdentity. `sourceMap/sourceAnchor` của entitlement là nơi event thực xảy ra, kể cả Q10 ở Bạch Vân Nhai.

SpawnGroup phục vụ placement/AI/home/leash/respawn và navigation ưu tiên, không ngăn propagation/quest credit qua group khác.

| Tutorial placement | Authoring contract | Kiểm cần làm |
| --- | --- | --- |
| Ba Bù Nhìn sân chính | Một loại training actor, ba điểm trên mặt sân HV_DummyYard | Nằm ngoài NPC/exit/path; đủ gap body/HP/impact và route nhặt nếu applicable |
| Hai Bù Nhìn khu phụ | Cùng loại, hai điểm ven tuyến Thanh Trúc Viện hợp lý, tìm được từ yard | Waypoint nhìn được, two-stage Jump tới được cho Q3/Q6 theo movement owner, không khóa class/cửa chưa mở |

Thanh Trúc Viện an toàn với player: Bù Nhìn không attack/reward, không tạo combat hazard; safe checkpoint vẫn theo Online. Tuyến Q3 đi qua yard rồi mở thêm khu phụ giúp solo có≥4 targets ban đầu, không yêu cầu chờ timer. Contention nhiều người vẫn đo wait/credit; không chỉ suy5 placements là fairness proof.

Candidate farm inventory cho các routes đủ làm probe: Đồng6 Nấm/12 Sói; Trúc8 Trúc Giáp Thú và6 Sương Lang; Bạch14 Đoạt Mạch; Xích9 Đoạt Mạch/16 Lực Sĩ; Huyền4 Lực Sĩ/16 Đao Vệ. Đây là phép cộng candidate rows, không population đã chạy. Counts quest theo owner; requiredCount có thể vượt một pocket hoặc một lần clear và hoàn qua revisit/respawn/bãi khác. Không tăng slots/HP/drop tự động để vừa bảng counts.

Waypoints kể chuyện dẫn tới seals/Boss nhưng tracker không nói “chỉ kills tại bãi này”.

**Q8 availability vs eligibility:** natural population và per-character credit tách nhau; đúng identity+variant ở mọi bãi hợp lệ tính theo active stage. Xem [hunt review](quests-and-narrative.md#q8-credit-review); không force economic budget hoặc guaranteed encounter path.

XN4/XN5/XN6 slot counts là candidate density hiện có, không Q11 quota hoặc nơi cấp ba restored fragments. Ba restoration targets trên nhiều map còn OPEN và phải accessible trước Cổ Ấn Cấm Địa unlock; không lấy trụ scenery cũ làm graph mới mặc định.
