# Huyền Lộ — World & Content

Các số BASELINE/TUNABLE chưa phải nghiệm thu runtime.

**CURRENT:** topology/candidate density có, final placements TUNABLE. [Linh Biến](#linh-bien) là natural shared variant; không quest-specific spawn. [Q8 hunt](#q8-bounded-path) không có guaranteed waiting bound; [Map Info](#map-population-info) hỗ trợ nhận biết population.

## Document owns

Map/gate/topology, terrain intent, mob/AI gameplay, density/SpawnGroup, Linh Biến và Boss.

## Document does not own

Luật ngoài domain thuộc owner trong [documentation map](../README.md); evidence thuộc [Playtest & Balance](../04-production/playtest-and-balance.md), thứ tự triển khai thuộc [Roadmap](../04-production/roadmap.md).

<a id="world-farm"></a>


## Thế giới và bãi farm

**World route:** Vân Khê ↔ Đồng Sương ↔ Trúc Ảnh ↔ Bạch Vân ↔ Xích Nham ↔ Huyền Tích. Vân Khê nối Học Viện và Lôi Đài. Q11 mở Huyền Môn từ Xích Nham. Không fast travel ra bãi; Bùa Hồi Thành P1 chỉ đưa về làng.

Mỗi map farm/combat có **một SafeAnchor cố định** để khôi phục khi phiên chơi đã mất; người chơi không xuất hiện lại giữa bãi quái. Vân Khê và Học Viện là khu an toàn: có thể khôi phục tọa độ đã lưu nếu còn hợp lệ, nếu không thì dùng SafeAnchor. Lôi Đài không có điểm khôi phục phiên; trận PvP theo lifecycle riêng (các mục liên quan).

| Vùng | Hình thái và mục đích |
| --- | --- |
| Vân Khê | Hub yên bình: NPC, mua thuốc, rèn đồ, rương và nghỉ; đường về đọc được từ mũi tên mép map. |
| Học Viện | Khu nhập môn với ledge / drop-through và bãi Bù Nhìn; thao tác lớp học dùng NPC / terrain hiện có. |
| Lôi Đài | Không gian tỷ thí 1v1, tách khỏi farm world bằng match membership. |
| Đồng Sương | Đồng thoáng, 1–2 tầng; thấy quái và lối thoát sớm, chưa ép gom đông. |
| Trúc Ảnh | Rừng trúc, cầu và 2–3 tuyến cao độ; tập xoay bãi, nhảy / kite, lần theo vết ấn dưới cầu. |
| Bạch Vân | Các bậc địa hình bên thác, tuyến vòng; nhóm ba bắt đầu làm tiến cảnh có giá trị. Ba bậc là ví dụ bố cục, không khóa số tầng. |
| Xích Nham | Hẻm núi rộng nhất, nhánh tách rồi nhập lại; ngoại vi luyện công rồi đi sâu tới ba Mạch Ấn/Huyền Môn. Hai nhánh là ví dụ bố cục, không khóa tổng nhánh. |
| Huyền Tích | Ngoại vi phế tích dẫn tới landmark Cự Thú; khoảng trống Boss tách normal spawn để đọc telegraph. |

## Mở bản đồ, mật độ và cụm quái cố định — TEST / TUNABLE

Mỗi điểm sinh quái chọn một **mob identity có level cố định**, vị trí và cụm. Level thuộc identity, `SpawnSlot.level` chỉ cache/validation bằng level đó; không author cùng loài lên nhiều level. Respawn giữ nguyên identity/level. Linh Biến chỉ thêm modifier; cụm là bố trí bãi, không formation hoặc tổ đội runtime.

| Map / gate | Ý đồ bãi và topology nội bộ — STRONG DIRECTION | Traversal tham khảo — TUNABLE |
| --- | --- | --- |
| Đồng Sương / onboarding | Đồi bậc thấp và tuyến dưới; cụm hai quái vẫn phù hợp, thêm các bãi độc lập thay vì một blob lớn | 25–35 s |
| Trúc Ảnh / Q6 Completed + Lv 5 | Nhánh trên cầu/nhánh dưới trấn ấn và vòng về; TA4 là normal farm pocket | 35–55 s |
| Bạch Vân / Q8 Completed + Lv 8 | Các terrace solid quanh thác, tuyến vòng và mỏm cụt; cụm trên/dưới cùng xuất hiện trên camera | 35–55 s |
| Xích Nham / Q8 Completed + Lv 12 | Ngoại vi tách nhánh sâu, hốc/khe đá và ba khu trấn ấn; lối Huyền Môn ở nhánh phù hợp | 35–55 s |
| Huyền Tích / Q11 Completed | Cấu trúc phế tích có tuyến cao/thấp và ngách, khoảng Boss tách normal spawn | 45–60 s |

**STRONG DIRECTION mật độ:** Tăng số lượng bãi/cụm độc lập trên các tuyến và độ cao để thế giới trực tuyến đông đúc, khắc nghiệt và có nhịp độ hợp lý hơn; tuyệt đối **không tăng quy mô một cụm thành khối dồn cục (blob) 8–10 quái**.

Mục tiêu là trong một khung hình camera (khung nhìn tiêu chuẩn), người chơi có thể quan sát thấy nhiều cụm nằm ở các thềm đá/tầng cao/tuyến nhánh khác nhau (khoảng 5–8+ quái cùng xuất hiện trong tầm mắt), nhưng mỗi cụm là một `SpawnGroup` độc lập với vùng đi lại (`WalkRegion`) và giới hạn đuổi (`LeashRegion`) riêng biệt. Khi chiến đấu, người chơi chỉ kích hoạt từng nhóm nhỏ, không gây báo động dây chuyền sang các cụm lân cận.

### Đặc tả thiết kế không gian và topology nội bộ 8 bản đồ logic

Đồ thị thế giới (`World Graph`) quyết định cách các bản đồ liên kết với nhau, trong khi đồ thị nội bộ (`Internal Map Graph`) định hình trải nghiệm điều khiển, tầm nhìn và nhịp độ chiến đấu. **Tuyệt đối không thiết kế các bản đồ theo kiểu hành lang phẳng một chiều đơn điệu (vào bên trái → chạy thẳng một mạch → thoát bên phải)**.

Mỗi bản đồ phải sở hữu nhận diện không gian riêng biệt thông qua sự kết hợp của: các nhánh rẽ (branches), đường vòng lặp quay về (loops), thềm đá cao thấp (terraces), gờ nhảy (ledges), hốc hang khoét sâu (hollows), đoạn rơi xuyên sàn (drops) và các ngõ cụt đặt bãi tài nguyên/quái tinh anh (dead-ends).

Thế giới gồm **8 logical map roots** (Vân Khê, Học Viện, Lôi Đài và 5 map farm dã ngoại):


#### Làng Vân Khê — Hub bình yên & Điểm tựa sơn cước
- **Vai trò:** Khu vực an toàn tuyệt đối, không có quái vật. Nơi tập trung toàn bộ dịch vụ cốt lõi, tiếp nhận nhiệm vụ và là điểm trở về sau các chuyến thám hiểm.
- **Phân khu chức năng không gian (Spatial Layout):**
  + *Khu trung tâm công cộng:* Nơi già làng Lâm Bá đứng bên gốc đa cổ thụ và bảng chỉ dẫn, đón tiếp người chơi mới (Q1/Q2), dẫn dắt cốt truyện chính và phong ấn Huyền Môn (Q8, Q10–Q12).
  + *Khu Dược thảo (phía Đông):* Nhà thuốc mộc mạc của Yên Thảo, bày các sọt thảo mộc phơi khô, phục vụ Food/bình Máu/Linh lực và lời khuyên phục hồi thông thường; utility thuộc khu Mộc An.
  + *Khu Lò rèn (phía Tây tựa vách đá):* Xưởng rèn rực lửa than của Bách Luyện với đe thép và bễ thổi, phụ trách rèn trang bị, cường hóa, chuyển giao và nhiệm vụ Mộc Kiếm (Q3/Q4/Q7).
  + *Khu Kho lương & Nhà nghỉ (phía Bắc):* Gian nhà gỗ yên tĩnh của Mộc An, cung cấp dịch vụ cất giữ đồ đạc (`Storage`) và nghỉ ngơi hồi phục toàn bộ sinh lực/linh lực cùng Utility Shop Hồi Sinh Phù/Tẩy Mạch theo Items owner.
  + *Các lối thông map:* Nhánh Tây nối sang Học Viện (`EdgeExit`); Nhánh Đông nối sang Đồng Sương (`EdgeExit`); Nhánh Nam dẫn xuống Lôi Đài của Hạo Vũ (`SpecialGate`).
- **Triết lý Onboarding Q1:** Người chơi không đứng một chỗ bấm hội thoại menu mà phải thực sự di chuyển bộ qua từng khu vực chức năng, nhận diện vị trí các NPC để hình thành bản đồ nhận thức không gian (mental map) vững chắc.


#### Học Viện — Huấn luyện nhập môn & Điện Nhập Phái
- **Vai trò:** Khu vực bán an toàn dành riêng cho tập luyện kỹ năng cơ bản, thử nghiệm di chuyển và nghi thức chọn phái (Q2, Q3, Q6).
- **Phân khu 3 khu vực cốt lõi:**
  + *Tuyến Q2 (`HV_ObstacleCourse`):* Giữ stable `HV_Entrance`, `HV_JumpLedge`, `HV_DropLanding`; [Quest owner](quests-and-narrative.md#q2-journey) đã duyệt lấy Vải Bọc Chuôi tại `HV_Q2_SupplyRack`, tự nhặt rồi trả Lâm Bá. Route dùng bậc solid và [Stage-1/optional Stage-2 jump](combat-and-character.md#movement-direction), return rõ; one-way kết cấu là optional route, không bắt Q2 DropThrough. Exact coordinates/traversal count còn geometry PROBE; content approval không thay blockout/camera/pickup acceptance.
  + *Sân tập Bù Nhìn (`HV_DummyYard`):* Bãi đất bằng phẳng bố trí các cọc Bù Nhìn rơm độc lập theo [Q3 owner](quests-and-narrative.md#quests-story). **Năm placements đã duyệt: 3 sân chính + 2 khu phụ/ven tuyến đi**, cùng một Bù Nhìn/pool/lifecycle. Số placements giảm contention, không bảo đảm mọi N người có credit; không bắt Q3 chờ hồi sinh hoặc hạ bốn slot khác nhau.
  + *Khu vực Nhập Phái (`HV_ClassHall` / Điện Nhập Phái):* Khu vực riêng biệt cho hai phái với functional zoning rõ ràng; vị trí tả/hữu/Tây là đề xuất blockout tham khảo (tọa độ chính xác OPEN). Mentor Phong Du (Kiếm) và Mentor Diệp Lam (Cung) được bố trí bình đẳng, dễ thấy như nhau, khẳng định không đặt Kiếm Sĩ làm lựa chọn mặc định trước Cung Thủ.


#### Lôi Đài — Đấu trường 1v1 PvP
- **Vai trò:** Không gian thi đấu đối kháng trực tiếp giữa hai người chơi theo giao kèo cược (Q9 và hệ thống PvP tự do).
- **Thiết kế không gian:** Sàn đấu đá tảng nguyên khối hoàn toàn phẳng, sạch chướng ngại vật, không có bậc địa hình nhấp nhô hay sàn one-way để đảm bảo tính công bằng. Bao quanh là rào/tường kín; tuyệt đối không dựng khán đài hay công trình phức tạp. Chi tiết trang trí (rào, cờ, background) do [Art](../03-art/art-and-visual-production.md) quyết định.


#### Đồng Sương (Lv 1–5) — Đồi nương bậc thấp & Bờ suối sương mai
- **Ý đồ không gian & Topology:** Môi trường mở, chuỗi bậc thấp tạo cảm giác địa hình thoải khi nhìn tổng thể, thoáng đãng với đồi cỏ và nương rẫy ven suối cạn. Giúp người chơi làm quen với nhịp độ chiến đấu, di chuyển vượt bậc nhỏ và gom nhặt chiến lợi phẩm.
- **Phân bố 2 tuyến đường:**
  + *Tuyến dưới (Lower Lane):* Men theo bờ suối cạn nước nông và vạt nương thấp, nền đất bằng phẳng, bố trí các bãi Nấm Linh Lv 2 di chuyển chậm (cụm `DS1`, `DS2` cho Q4, cùng `DS7`, `DS8` mở rộng).
  + *Tuyến đồi giữa và trên (Middle/Upper Terrace):* Các thềm đồi cỏ bậc solid vững chãi, liên kết nhau bằng các bước nhảy ngắn (cao độ 1–1,5 u), nơi bầy Sói Sương Lv 4 nhanh nhẹn tuần tra (cụm `DS3–DS6` cho Q5, cùng `DS9`, `DS10` mở rộng).
- **Ranh giới an toàn & Lối thoát:** Dải vào an toàn 6–8 u tại cửa ngõ phía Tây giáp Vân Khê; lối thoát sang Trúc Ảnh (`EdgeExit`) nằm ở thềm đồi phía Đông.


#### Trúc Ảnh (Lv 5–10) — Rừng trúc u tịch & Cầu gỗ đa tầng
- **Ý đồ không gian & Topology:** Chênh lệch cao độ bắt đầu rõ rệt với rừng trúc dày đặc, vách đá phủ rêu và hệ thống cầu giàn ván bắc qua đèo. Đây là nơi kiểm tra khả năng phối hợp kỹ năng mới nhận sau khi nhập phái (Lv 5+).
- **Phân bố 3 tuyến đường & Vòng lặp (Loops):**
  + *Tuyến cầu trên cao (Upper Bridge Route):* Kết cấu giàn ván mỏng (sàn one-way) vắt ngang giữa hai mỏm đá, nơi Huyền Nhãn Phong Lv 10 bay lơ lửng, tạo áp lực tấn công tầm cao (cụm `TA5`, `TA9`, `TA10`).
  + *Tuyến rừng trúc trung tâm (Mid Bamboo Forest):* Thềm đất ẩm ướt dưới tán trúc quanh trụ Trấn Ấn cổ bị nứt (`TA4_BrokenSeal`), nơi bầy Trúc Giáp Yêu Lv 8 hung hãn mai phục (cụm `TA4` normal slots, cụm `TA6`, `TA7`, `TA8`).
  + *Tuyến ven suối trũng (Lower Stream Trail):* Ranh giới phía Tây còn sót lại các cụm Sói Sương Lv 4 (`TA1–TA3`).
- **Vòng lặp cơ động:** Người chơi có thể đứng trên cầu gỗ bấm `↓` để nhảy xuyên sàn rơi xuống bãi trúc dưới chân, hoặc đi vòng qua bậc đá trực giao phía sau để leo ngược lên cầu, tạo nhịp cơ động tự nhiên khi thả diều quái.


#### Bạch Vân (Lv 8–13) — Vách đá thác nước & Đèo mây nhiều bậc cao độ
- **Ý đồ không gian & Topology:** Bản đồ thẳng đứng và hiểm trở nhất; bố cục blockout tham khảo dùng khoảng **3 tầng thềm đá vững chắc (terrace solid, TUNABLE, không khóa số tầng)** ôm quanh ngọn thác nước đổ xuống vực.
- **Phân bố cao độ & Lợi thế class:**
  + *Thềm trên cao quanh đỉnh thác (Upper Falls Terrace):* Không gian mở trên vách đá, nơi Huyền Nhãn Phong Lv 10 bay lượn trên cao (cụm `BV1`, `BV2`, `BV6`).
  + *Tuyến terrace bậc giữa và hốc hang (Middle Cliff Terraces):* Các thềm đá bậc nối tiếp và các hốc đá khoét sâu vào lòng vách núi, nơi các toán Đoạt Mạch Đạo Tặc Lv 13 đóng trại khai thác khoáng (cụm `BV3–BV5` farm/progression Đoạt Mạch Lv 13, cùng `BV7`, `BV8`).
  + *Mỏm đá cụt nhìn ra vực (Dead-end Overlook):* Điểm ngắm cảnh mây mù và bãi farm phụ với góc nhìn bao quát toàn bộ thác nước.
- **Tương tác chiến đấu:** Cung thủ tận dụng tầm bắn xa 6,5 u đứng từ thềm trên tỉa xuống các toán đạo tặc bên dưới; Kiếm Sĩ tận dụng góc hang hẹp của hốc đá để gom cụm 3 quái tung Phong Trảm tiến cảnh diện rộng.


#### Xích Nham (Lv 12–17) — Hẻm đá phân nhánh & Mạch ngầm phong ấn
- **Ý đồ không gian & Topology:** Bản đồ có diện tích rộng, đặc trưng bởi hệ thống khe nứt địa chất và các thềm đá bậc cao độ; bố cục blockout tham khảo dùng khoảng **2 nhánh lớn hội tụ (Two Branches Merge, TUNABLE, không khóa tổng nhánh)**. Chi tiết chất liệu đá, ánh sáng sa thạch do [Art](../03-art/art-and-visual-production.md) sở hữu.
- **Phân bố 2 nhánh chiến lược:**
  + *Nhánh hẻm núi ngoại vi (Canyon Branch):* Tuyến đèo đá đỏ nhiều bậc cao độ dẫn từ Bạch Vân vào, nơi các toán Đoạt Mạch Đạo Tặc Lv 13 rải rác đào trộm cổ vật (cụm `XN1–XN3` cho Q10, cụm `XN7`).
  + *Nhánh khe nứt khoáng mạch ngầm (Deep Rift Branch):* Tuyến đường ăn sâu vào lòng núi, nơi bố trí **3 trụ phong ấn cổ xưa** (`XN4_SealA`, `XN5_SealB`, `XN6_SealC`) do Xích Nham Lực Sĩ Lv 16 canh gác (cụm `XN4–XN6` farm material Q11, cùng `XN8`, `XN9`; trụ cũ giữ scenery, không mapping ba placements mới).
- **Điểm kết nối tối thượng:** Cuối nhánh sâu là đại môn Huyền Môn (`XN_HuyenMon_Outer`) tựa vào vách núi — một `SpecialGate` phong tỏa lối vào cấm địa, restoration đọc ba flags placement đã commit theo [Q11 owner](quests-and-narrative.md#q11-restoration); access Q11 Completed giữ. Exact completion endpoint và gate interaction OPEN; không kiểm possession mảnh đã consume hoặc tự mở từ kill count/trade material.


#### Huyền Tích (Lv 17–20) — Phế tích cấm địa & World Boss Huyền Nham Cự Thú
- **Ý đồ không gian & Topology:** Phế tích đá cổ đại khép kín với các bậc thang lớn và cấu trúc phòng sảnh phân cấp. Chi tiết mỹ thuật (rêu phong, hoa văn ấn mờ, ánh sáng tím) do [Art](../03-art/art-and-visual-production.md) sở hữu; design owner định nghĩa functional topology, encounter zones và ranh giới Boss.
- **Phân khu chức năng nghiêm ngặt:**
  + *Tiền môn và hành lang ngoài (Outer Gate & Corridors):* Các thềm đá bậc dẫn vào phế tích, do Xích Nham Lực Sĩ Lv 16 trấn giữ lối vào (cụm `HT1`, `HT6`).
  + *Trung sảnh và hai cánh tả/hữu (Great Hall & Wings):* Dãy hành lang đá với các bậc thang cao kết nối các phòng phụ, nơi Cổ Môn Đao Vệ Lv 20 đứng gác (cụm `HT2–HT5`, cùng `HT7`, `HT8`). Mọi Cổ Môn Đao Vệ đúng identity đều được xét Q12 theo [Quest owner](quests-and-narrative.md#mob-identity-credit); groups là placement/route, không whitelist.
  + *Khu vực cấm điện trung tâm — BossCombatArea:* Đại sàn đấu phẳng, sạch chướng ngại vật; **tách biệt tuyệt đối khỏi quái thường (normal-spawn exclusion)**. Đây là đấu trường dành riêng cho World Boss Huyền Nham Cự Thú trong Q12, đảm bảo telegraph đòn đánh của Boss luôn rõ ràng, không bị quái thường quấy nhiễu hay gây nhiễu loạn mục tiêu.

---

### Quy chuẩn địa hình trực giao và cơ chế di chuyển thế giới

Để đảm bảo tính nhất quán tuyệt đối giữa mỹ thuật, vật lý và trí tuệ nhân tạo (AI), toàn bộ thế giới tuân thủ các quy tắc bất biến sau:

1. **Khối đặc tự nhiên (Natural Terrain = SOLID MASS):** Đất, đá, gờ núi, thềm đồi tự nhiên luôn là khối chắn đặc có độ dày thực tế: mặt trên nằm ngang, khối vật liệu lấp kín bên trong, vách đứng thẳng góc, đáy và bóng đổ khép kín. Tuyệt đối không vẽ các dải đất tự nhiên mỏng manh lơ lửng giả làm đồi núi.
2. **Không dốc chơi được (`no playable slope/ramp/triangle`):** Toàn bộ bề mặt di chuyển trong gameplay đều là mặt phẳng ngang hoặc vách đứng trực giao. Mái nhà, cành cây, núi xa ở phông nền có thể vẽ chéo cho mềm mại thẩm mỹ, nhưng mặt va chạm gameplay tiếp xúc với chân nhân vật vẫn phải là các bậc ngang/đứng.
3. **Đất đá tự nhiên không bao giờ là sàn xuyên thấu (`no natural one-way`):** Nền đất đá tự nhiên luôn cản trở hai chiều.
4. **Sàn One-way là kết cấu mỏng nhân tạo đặc biệt:** Chỉ các cấu trúc mỏng nhẹ hợp lý như ván gỗ, giàn tre/catwalk, ban công, sàn treo tựa vách có dầm đỡ/dây treo rõ ràng mới được dùng làm sàn one-way. Khi đứng trên sàn one-way, người chơi có thể bấm `↓` để rơi xuyên sàn (`DropThrough`). Một lần bấm chỉ xuyên qua một tầng sàn, không xuyên liên tiếp nhiều tầng khi giữ nút.
5. **Tuyệt đối không có cơ chế leo trèo (`no ladder/rope/vine/climb`):** Không có thang dây, dây leo, cột đu hay bám tường leo trèo; toàn bộ di chuyển dọc dựa vào Nhảy (`Jump` - `↑`), Rơi tự do (`Fall`) và Xuyên sàn (`DropThrough` - `↓`). Mọi cầu thang trong game đều là khối bậc trực giao hoặc chi tiết trang trí.
6. **Vùng nước nông (Shallow Water):** Lòng nước nông có đáy đất thật, người chơi lội qua thì chân tiếp xúc mặt nước sẽ giảm nhẹ tốc độ chạy (hệ số TUNABLE); khi đi trên cầu gỗ hoặc nhảy trên không qua mặt nước thì không bị giảm tốc. Tuyệt đối không có cơ chế bơi lội, chết đuối hay vật lý thủy động lực học.
7. **Cơ chế chuyển tiếp bản đồ:**
   - `EdgeExit`: Vùng mép bản đồ thông thường có mũi tên chỉ hướng và tên vùng đích; nhân vật đi chạm vào vùng này bằng di chuyển thủ công sẽ tự động chuyển map, không cần bấm phím tương tác và không dựng vòm cổng dịch chuyển. Điểm xuất hiện ở map đích luôn nằm phía trong mép, bên ngoài vùng trigger trả về để chống hiện tượng giật chuyển map liên tục (ping-pong transition).
   - `SpecialGate`: admission/state validation riêng (Huyền Môn đọc committed restoration flags và Q11Completed access; cần PrimaryAction cuối hay tự phản ứng OPEN; Lôi Đài cần giao kèo thách đấu).
   - `SafeAnchor`: Farm/combat map có một tọa độ khôi phục cố định; Vân Khê/Học Viện có anchor fallback an toàn. Short-resume còn trong reconnect grace giữ actor và vị trí runtime, không teleport về anchor. Khi tạo phiên mới, khôi phục theo [Online & Persistence](../02-technical/online-and-persistence.md#profile-authority): farm/combat dùng SafeAnchor của checkpoint MapId; Vân Khê/Học Viện có thể dùng exact checkpoint coordinate hợp lệ, sai thì fallback anchor. Lôi Đài không là recovery map, dùng checkpoint pre-Arena; MapId invalid fallback Vân Khê theo owner, không hồi HP/MP miễn phí.

---

**Fixed monster ladder — canonical:** 7 identities, 7 body rigs; AI dùng chung profile/capability khi phù hợp, không cần bảy implementation riêng. Sói Sương Lv4 giữ mẫu178; Trúc Giáp Yêu Lv8 dùng mẫu131 Giao long tướng (`boss=0`), thay loài sói thứ hai. Huyền Nhãn Phong Lv10 dùng134, Xích Nham Lực Sĩ Lv16 dùng203, Cổ Môn Đao Vệ Lv20 dùng218; xem [bộ hình và gap](../../art-source/references/nso/mobs/study/README.md). Cấp/stat NSO không nhập vào game. Giữ stable internal IDs và toàn bộ số/cụm/loot/quest rules; đổi binding body và display name. Linh dùng aura tím/ấn sáng chung, không dùng màu thân làm dấu Linh.

| Mob identity | Lv | HP | ATK | EXP | Gold | Visual / AI reuse |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| Nấm Linh | 2 | 48 | 9 | 15 | 7–12 | Base rig |
| Sói Sương | 4 | 107 | 13 | 22 | 11–18 | Base rig |
| Trúc Giáp Yêu | 8 | 339 | 22 | 38 | 19–30 | Rig yêu thú giáp riêng; reuse GroundMelee profile |
| Huyền Nhãn Phong | 10 | 473 | 27 | 47 | 23–36 | Base rig |
| Đoạt Mạch Đạo Tặc | 13 | 704 | 36 | 63 | 29–45 | Base rig |
| Xích Nham Lực Sĩ | 16 | 974 | 45 | 81 | 35–54 | Base rig |
| Cổ Môn Đao Vệ | 20 | 1393 | 60 | 108 | 43–66 | Base rig |

Level là nhận diện nội dung; không tạo thêm variant chỉ để mỗi level có một quái. Số bảng derive từ formula dưới; `MobDefinition.fixedLevel` và manifest phải khớp.

### Kế hoạch mật độ và phân bổ bãi quái hiện hành — CURRENT / TUNABLE AUTHORING PLAN

Dưới đây là kế hoạch phân bổ bãi quái (pockets) cho 5 bản đồ farm nhằm phục vụ việc authoring màn chơi (level design blockout) và kiểm thử hiệu năng. Các mốc số là **PROBE BASELINE / TUNABLE RANGE**, không phải trần cố định.

| Map farm | Ý đồ bãi và phân bố không gian | Số cụm dự kiến (Pockets) | Số quái hoạt động (Active Mob Budget) | Quy mô mỗi cụm (Group Size) | Phân bố tầng / nhánh | Stable authored IDs / Quest anchors cần bảo toàn | Điểm an toàn & Ranh giới cách ly |
| --- | --- | ---: | ---: | ---: | --- | --- | --- |
| **Đồng Sương** (Lv 1–5) | Onboarding, đồi thấp, nương bậc và bìa rừng. Nhiều bãi nhỏ, không gian mở, tránh áp lực dồn dập. | 8–10 cụm | 14–20 quái | 1–2 quái / cụm | Tuyến dưới/ven suối: Nấm Linh (Lv 2). Đồi bậc giữa và thềm đông: Sói Sương (Lv 4). | `DS1` (Nấm Lv2), `DS2` (Q4 Nấm Linh), `DS3–DS6` (Q5 Sói Sương) | Dải vào an toàn 6–8 u từ Vân Khê; các bãi Sói cách biệt đường về làng. |
| **Trúc Ảnh** (Lv 5–10) | Rừng trúc rậm rạp, cầu gỗ, thềm đá cao thấp, kiểm tra di chuyển bậc và đánh quái theo nhóm. | 9–11 cụm | 20–28 quái | 2–3 quái / cụm | Tuyến dưới ven suối: Sói Sương (Lv 4). Bãi trúc trung tâm & quanh ấn: Trúc Giáp Yêu (Lv 8). Tuyến cầu trên cao & vách đá: Huyền Nhãn Phong (Lv 10). | `TA1–TA3` (Sói Sương), `TA4` (normal slots), `TA5` (Huyền Nhãn Phong), `TA6` (Trúc Giáp Yêu) | Vùng an toàn 6–8 u tại cửa Đồng Sương và cầu nối sang Bạch Vân. |
| **Bạch Vân** (Lv 8–13) | Vách đá dựng đứng, thác nước, thềm đá bậc liên tục, mỏm cụt và đường vòng. Cung phát huy tầm xa, Kiếm gom góc hẹp. | 8–10 cụm | 20–28 quái | 2–3 quái / cụm | Thềm trên cao quanh thác: Huyền Nhãn Phong (Lv 10). Các terrace đá bậc giữa, hốc hang và lối đèo: Đoạt Mạch Đạo Tặc (Lv 13). | `BV1`, `BV2` (Huyền Nhãn Phong Lv 10), `BV3–BV5` (farm/progression Đoạt Mạch Đạo Tặc Lv 13) | Thềm nghỉ an toàn 6–8 u đầu đèo và trước cửa sang Xích Nham. |
| **Xích Nham** (Lv 12–17) | Mỏ khoáng cằn cỗi, đất đá đỏ, khe nứt sâu và ba khu vực trấn ấn. Quái trâu, áp lực chiến đấu tăng cao. | 9–11 cụm | 24–32 quái | 2–4 quái / cụm | Vành đai ngoại vi và lối vào: Đạo Tặc (Lv 13). Hốc nứt mạch sâu và 3 khu trấn ấn: Xích Nham Lực Sĩ (Lv 16). | `XN1–XN3` (Q10 Đạo Tặc Lv 13), `XN4–XN6` (Q11 Xích Nham Lực Sĩ Lv 16 tại 3 phong ấn) | Vùng an toàn 8 u cửa ngõ vào và hành lang dẫn đến cổng Huyền Môn. |
| **Huyền Tích** (Lv 17–20) | Phế tích cổ, đền thờ phong ấn, hành lang đá nguyên khối. Tách bạch hoàn toàn quái thường và khu vực Boss. | 8–10 cụm thường + 1 Boss | 20–26 quái thường + 1 Boss | 2–3 quái / cụm | Tiền môn / ngoài cổng: Xích Nham Lực Sĩ (Lv 16). Hành lang / nội điện: Cổ Môn Đao Vệ (Lv 20). Trung điện (BossCombatArea): Boss độc lập. | `HT1` (Lực Sĩ), `HT2`, `HT3` (Đao Vệ), `HT4`, `HT5` (Q12 Cổ Môn Đao Vệ Lv 20), `HT_BossLandmark` (Q12 Boss) | **Boss Exclusion:** Tuyệt đối cấm quái thường trong BossCombatArea. Vùng vào Huyền Môn an toàn 8 u. |

**Bảng danh mục bãi quái hiện hành (Candidate Manifest — PROBE / TUNABLE):**
Các ID cụm mới (`DS7+`, `TA7+`, `BV6+`, `XN7+`, `HT6+`) là các mã định danh authoring ổn định, không dùng chỉ số thực thể sống (live instance index). Level cố định theo loài quái vật (`fixedLevel`), không ngẫu nhiên hóa cấp độ trong cùng loài.

| Nhóm cụm / Map | Cụm ID | Mob identity | Level | Slots dự kiến | Vai trò / Ghi chú bố cục |
| --- | --- | --- | ---: | ---: | --- |
| **Đồng Sương** | `DS1` | Nấm Linh | 2 | 1 | Stable seed: Nấm khởi đầu ven đường |
| | `DS2` | Nấm Linh | 2 | 1 | Quest anchor: Q4 Nấm Sương tutorial |
| | `DS3`–`DS6` | Sói Sương | 4 | 2 mỗi cụm (8) | Quest anchors: Q5 Sói Sương (4 cụm đồi cỏ bậc giữa) |
| | `DS7`, `DS8` | Nấm Linh | 2 | 2 mỗi cụm (4) | Bổ sung: Dải nương thấp và bờ suối phía nam |
| | `DS9`, `DS10` | Sói Sương | 4 | 2 mỗi cụm (4) | Bổ sung: Gờ đồi phía đông và lối rẽ lên Trúc Ảnh |
| **Trúc Ảnh** | `TA1`–`TA3` | Sói Sương | 4 | 2 mỗi cụm (6) | Stable seeds: Bìa rừng trúc giáp ranh Đồng Sương |
| | `TA4` | Trúc Giáp Yêu | 8 | 2 | Normal farm slots; không quest authority |
| | `TA5` | Huyền Nhãn Phong | 10 | 3 | Stable seed: Nhịp cầu gỗ trên cao |
| | `TA6` | Trúc Giáp Yêu | 8 | 2 | Quest anchor: Bãi trúc quanh trụ trấn ấn nứt |
| | `TA7`, `TA8` | Trúc Giáp Yêu | 8 | 2 mỗi cụm (4) | Bổ sung: Tuyến rừng trúc trũng và khe đá phụ |
| | `TA9`, `TA10` | Huyền Nhãn Phong | 10 | 2–3 mỗi cụm (5) | Bổ sung: Mỏm đá cao nhìn ra vực và giàn ván bắc qua đèo |
| **Bạch Vân** | `BV1`, `BV2` | Huyền Nhãn Phong | 10 | 2 mỗi cụm (4) | Stable seeds: Vùng trời thềm thác nước phía tây |
| | `BV3`–`BV5` | Đoạt Mạch Đạo Tặc | 13 | 3 mỗi cụm (9) | Stable seeds: Ba thềm đá bậc giữa đường đèo (farm/progression; standard Q10 MobIdentity credit hợp lệ dù narrative landmarks ở Xích Nham) |
| | `BV6` | Huyền Nhãn Phong | 10 | 2 | Bổ sung: Thềm đá gần đỉnh thác đổ |
| | `BV7`, `BV8` | Đoạt Mạch Đạo Tặc | 13 | 2–3 mỗi cụm (5) | Bổ sung: Hốc đá cụt phía bắc và đường vòng chân vách |
| **Xích Nham** | `XN1`–`XN3` | Đoạt Mạch Đạo Tặc | 13 | 2/3/2 (7) | Quest anchors: Q10 Vật Chứng (khu mỏ ngoại vi) |
| | `XN4`–`XN6` | Xích Nham Lực Sĩ | 16 | 10 total; candidate split giữ 3, 3, 4 chỉ mật độ | Farm material Q11/scenery; không quota hay ba restored-fragment sources |
| | `XN7` | Đoạt Mạch Đạo Tặc | 13 | 2 | Bổ sung: Ngách đá hẹp phía tây |
| | `XN8`, `XN9` | Xích Nham Lực Sĩ | 16 | 3 mỗi cụm (6) | Bổ sung: Thềm đá nứt mạch ngầm và lối bậc đá dẫn vào phế tích |
| **Huyền Tích** | `HT1` | Xích Nham Lực Sĩ | 16 | 2 | Stable seed: Tiền môn phế tích |
| | `HT2`, `HT3` | Cổ Môn Đao Vệ | 20 | 3/2 (5) | Stable seeds: Hành lang ngoài và cầu thang đá dẫn vào cấm điện |
| | `HT4`, `HT5` | Cổ Môn Đao Vệ | 20 | 3 mỗi cụm (6) | Quest anchors: Q12 Đao Vệ trước cửa Boss |
| | `HT6` | Xích Nham Lực Sĩ | 16 | 2 | Bổ sung: Ngách phế tích phía đông |
| | `HT7`, `HT8` | Cổ Môn Đao Vệ | 20 | 2–3 mỗi cụm (5) | Bổ sung: Cánh tả và cánh hữu sảnh tế lễ |
| | `HT_Boss` | Huyền Nham Cự Thú | 20 | 1 | Khu vực Boss độc lập (`BossCombatArea`), cấm quái thường |

> Candidate manifest trên là **initial blockout candidate**, không phải danh sách đóng kín. Có thể thêm `BV9+`, `XN10+`, `HT9+` nếu playtest cần đạt phần trên của range (ví dụ 10 cụm thay vì 8). Tổng số cụm cuối cùng vẫn OPEN/TUNABLE; capability đánh xa của bảy quái thường đã chốt ở phần chiến đấu bên dưới.

---


<a id="terrain-rules"></a>

**LOCKED địa hình:** đất/đá tự nhiên là **khối solid có độ dày**, fill, mặt trên ngang, mặt đứng, đáy/bóng và góc khép. Đồi/núi xây bằng khối bậc/terrace liên tục; có thể có hốc, hang, khe dọc và mỏm nhưng không giả núi bằng dải tự nhiên mỏng nổi. Mặt chơi chỉ ngang hoặc đứng: không slope/ramp/triangle, collider đứng được xoay hay mặt chéo. Mái/cành/núi nền có thể vẽ chéo; collision chơi vẫn trực giao.

**One-way hiếm, chỉ cho cấu trúc hợp lý:** ván mỏng, giàn/catwalk, ban công nhẹ, sàn tạm hoặc sàn treo/tựa vách, có dây/dầm/cột/bracket đỡ rõ. Đất/đá tự nhiên không one-way. Solid phải dày/khép; one-way mỏng/có khoảng trống dưới; background/decor tương phản thấp và không giả mặt đứng được. Vật trông như cầu thang/sàn phải chơi được đúng hình hoặc đổi hình đủ rõ. DropThrough chỉ qua one-way đang đứng, không xuyên solid và không chain sàn khi giữ nút.

Kit công trình tái dùng cột, dầm, sàn, cầu, ban công, tường, mái, vòm/cổng và block step; landmark chỉ cần vài mặt collision sạch. Không procedural building, không polygon collider bám toàn silhouette. Mái làm route phải có mặt ngang/bậc riêng. **Không ladder, rope/vine/pole/wall climb, Climb action/state/animation.** Di chuyển vẫn Move/Jump/Fall/DropThrough; cầu thang là khối bậc trực giao hoặc decor rõ.

**HomeRegion / WalkRegion:** HomeRegion là vùng hoạt động gốc của cụm; WalkRegion/SurfaceId là địa hình quái được phép đi, có HomeSpan khi cần. Ground mob tuần tra trong vùng đã author, gặp mép không có nền nối thì quay đầu, không tự rơi/nhảy/drop hoặc tìm đường nhiều tầng. Hai bậc chỉ nối được với AI nếu có đường đất trực giao liên tục thật; route player phải jump/drop không tự là route quái. Passive aggro ưu tiên mục tiêu local có đường tiếp cận hoặc nằm trong vùng đánh xa hợp lệ.

Bị đánh ngoài passive aggro vẫn tạo threat/wake; báo động chỉ cùng SpawnGroup, không lan recursively sang group bên cạnh.

**Return:** mục tiêu ra khỏi leash, hoặc không còn đường tiếp cận lẫn đòn đánh xa hợp lệ sau grace thì quái về home; xét threat hợp lệ khác trước. Mục tiêu khác tầng nhưng còn trong tầm/vertical band/LoS được chọn vẫn có thể bị bắn; thiếu đường đi không tự kích hoạt Return. Cung kite bằng range, nhịp đánh và cơ động; mọi quái thường có đánh xa nên không hứa no-hit chỉ nhờ đứng ngoài tầm cận chiến. Geometry vẫn phải tránh safe perch vô hạn, không thêm teleport/jump tầng.

Exact grace, tốc Return, regen/invulnerability/targetability còn OPEN/TUNABLE; không miễn damage tức thì chỉ vì player nhảy. Focus có thể giữ Returning target để quan sát. Return/reset không loot, reroll hay tạo life mới; clear ledger/status theo policy encounter hiện hành, chưa khóa cách hồi HP theo thời gian.

**Nước nông:** lòng nước nông có đáy đất thật, người chơi vẫn đi được và giảm nhẹ tốc chạy khi chân chạm nước. Qua cầu hoặc ở trên không không nhận giảm tốc nước. Nước rộng có cầu và đường đi hợp lệ; không thêm swimming, drowning hoặc fluid physics P0. Hình nước/thác không tự quyết collision hay sát thương. Hệ số/depth cần playtest trước production.


Farm bãi gần cấp trong khoảng thưởng các mục liên quan; quái cao cấp hơn vẫn có thưởng nếu trong khoảng, nhưng không bảo đảm an toàn. Identity/cấp quái quyết định bậc đồ rơi; map quyết định nguyên liệu và sắc thái. **[Farm Matrix Lv 1–20](../04-production/playtest-and-balance.md#farm-progression)** giữ derived HP / EXP / Gold, không copy stats table vào design owner. Measure solo / 2 / 3 / 4 players, wait / crowd / CPU / network và run-back trước capacity claim; low-level pockets ít slot có thể cần rotate, không thêm Party / Channel.

## Chiến đấu và vòng đời quái

| Normal archetype | AI | Move u / s | Melee / ranged u | Interval | Visual đánh xa |
| --- | --- | ---: | --- | ---: | --- |
| Nấm Linh | GroundMelee + Ranged | 1,2 | 0,8 / 5 | 1,8 s | Linh Đạn chung, speed 5 u / s |
| Sói Sương | GroundMelee + Ranged; chase nhanh | 2,4 | 1,0 / 5 | 1,3 s | Linh Đạn chung, speed 5 u / s |
| Trúc Giáp Yêu | GroundMelee + Ranged; reuse profile | 2,4 | 1,0 / 5 | 1,3 s | Linh Đạn chung, speed 5 u / s |
| Huyền Nhãn Phong | Ranged / Flying | 2,0 | — / 5 | 1,6 s | Visual generic, speed 5,5 u / s |
| Đoạt Mạch Đạo Tặc | GroundMelee + Ranged | 2,2 | 1,2 / 5 | 1,5 s | Động tác + impact mục tiêu; speed visual 5 u / s nếu có đạn |
| Xích Nham Lực Sĩ | GroundMelee + Ranged | 1,4 | 1,1 / 4,5 | 2,0 s | Động tác + impact mục tiêu; speed visual 4 u / s nếu có đạn |
| Cổ Môn Đao Vệ | GroundMelee + Ranged | 1,8 | 1,4 / 6 | 1,6 s | Động tác + impact mục tiêu; speed visual 6 u / s nếu có đạn |

**LOCKED 2026-11-07: cả bảy quái chiến đấu thường đều đánh xa được; Bù Nhìn không tấn công.** Sáu quái đất dùng chung GroundMelee + Ranged/Hybrid, Ong dùng FlyingRanged; không AI riêng theo tên loài. Khi mục tiêu trong tầm cận chiến và vertical band hợp lệ, chọn melee; ngoài vùng đó nhưng trong ranged range/vertical band/LoS hợp lệ thì aim và bắn, kể cả khác tầng không có đường đi. Nếu chưa có đòn hợp lệ thì tiếp cận trong WalkRegion/bounds, sau đó áp Return ở trên. Cận/xa dùng chung action interval, chỉ một action đang chạy; không cộng hai nhịp DPS, không đổi đòn giữa windup. Tầm xa 5u và speed5u/s mới của Nấm/Sói/Trúc Giáp Yêu là BASELINE/TUNABLE; các con còn lại giữ tham số trong bảng. Vertical band, windup/release/recovery và LoS A/B vẫn phải probe. Boss giữ bộ chiêu riêng, 141/204 chỉ là hai phương án hình của một Boss.

FlyingBox của Ong ~6 × 3 u là phạm vi bay, không phải độ cao lơ lửng cố định. Ong phải tiếp cận vào vùng cận chiến theo chiều dọc khi giao tranh, không treo mãi ngoài tầm Kiếm; thời gian bay/tiếp cận thử tại PHY-01/ART-01. Quái thường gốc dùng động tác ra đòn rồi phóng Linh Đạn dùng chung, chốt màu vàng, cấu hình scale/speed/trail; không đứng im phát đạn. Các mẫu lấy từ Boss NSO làm quái thường (Đạo Tặc/Lực Sĩ/Đao Vệ) ưu tiên giữ động tác gốc và đặt impact tại người bị đánh, không bắt chèn projectile bay. Đây là hai cách trình bày cùng capability ranged, không hai resolver. Pose có thể reuse Attack cận chiến nếu anticipation→release→recovery rõ. Sau thẩm Nấm53/Lực Sĩ203, đã chọn đạn vàng có dư ảnh tại vị trí cũ và duyệt reference gần/xa đủ roster ngày2026-11-07; Sói dùng đầu đạn lớn hơn Nấm/Trúc/Ong. Đạo Tặc/Lực Sĩ/Đao Vệ giữ thân tại chỗ, chuyển riêng mảnh attack VFX tới mục tiêu. Hai phương án hình Boss có reference riêng, không đổi bộ chiêu Boss. Mẫu đạn trắng/xanh cũ đã loại; reference không thay nghiệm thu Unity. Tốc visual trong bảng chỉ có tác dụng khi visual có đường bay, không đặt thời điểm damage.

Stat normal tại level L (`round(x) = floor(x + 0.5)` cho x ≥ 0, kể cả EXP / final Damage): `HP = round(40 + 1.04*L*L*L)` khi L ≤ 5; L>5 đặt `x = L - 5`, `HP = round(170 + 50*x + 2.1*x*x)`; `DEF = round(2 + 0.8*L)`; `ATK = round(6 + 1.5*L + 0.06*L*L)`; `ACC = 60 + 4*L`; `EVA = 20 + 2*L`; `NormalEXP = round(10 + 2.5*L + 0.12*L*L)`; `GoldMin = 3 + 2*L`; `GoldMax = 6 + 3*L` (integer uniform inclusive). ATK mid/late tăng để bù một phần HP player tăng theo cấp;

HP mob giữ theo TTK probe. Một curve chung, chỉ evaluate ở bảy identity-levels đã author; hp / atk multipliers mặc định 1.0, chỉ tune có evidence sau playtest. Normal / variant slot respawn **25 s BASELINE / TUNABLE**, test 20 / 25 / 30 s, tính từ death; không timer variant riêng. Mục tiêu vòng bãi: clear A → nhặt → B / C / D → quay lại, không đứng nguyên một pocket đợi respawn.

TTK target cùng level + Common + 0: early 2–4 s, mid 3–6 s, late 4–8 s TEST, không guarantee mọi build. Đánh Thạch Lv 16 khi player15 trước đại chiêu còn là probe chậm; giữ HP curve, không tăng mọi HP chỉ để kéo giờ chơi. Các phép thử solo, 2–4 mục tiêu, Q8 Linh và đồ chậm hơn mốc cấp được quản lý tại Playtest & Balance.

**Mob attack contract:** đi qua aggro radius vẫn bị acquire / chase, body overlap không gây damage. Melee: Acquire → Chase → attack range → Face → Windup / lock facing → HitMoment / front hitbox → Recovery / reposition ngắn khi có chỗ hợp lệ → tiếp cận lại. Target chạy xuyên ra sau / nhảy ra khỏi vertical range / rời hitbox trước HitMoment thì MISS; không guaranteed damage vì animation đã start, không quay 180° giữa swing.

Ranged / Hybrid: Acquire → Aim / Windup → resolveMoment → authority logical target resolve → result → trình bày động tác/impact (projectile khi có); AnimationEvent chỉ visual. Mob normal attack power 1.0, CritChance 0 P0; formula Damage chung, exact hitbox / windup tại PHY-01 / ART-01.

<a id="melee-crowd"></a>

**Melee crowd — flow tái sử dụng:** `Approach → Contact hoặc Staging → Attack → Recovery/Reposition`. `Staging` là vị trí chờ gần tầm đánh: quái sau phải chờ/chỉnh bước có lý do đọc được, không trông như bị đồng đội chắn tường. **Occupied != blocked:** chỗ đã có quái không đồng nghĩa terrain wall. Không body blocking Player–Mob/Mob–Mob; chỉ separation nhẹ cho hình dễ đọc.

- Quái trước có thể nhường điểm tiếp xúc trong recovery; quái sau tiến/chỉnh vị trí hợp lệ. Quái phía sau được bắn bằng capability vốn có khi trong tầm hợp lệ, không phải chờ contact/token; không teleport hoặc tăng range vì đông quái.
- Ưu tiên chỗ trái/phải trên WalkRegion, hòa dùng ID ổn định; deadband và thời gian hạn chế đổi phía 1,5 s là BASELINE/TUNABLE. Không đảo phía liên tục sau mỗi hit.
- Không formation cứng, bốn slot cố định, vòng tròn hoặc group attack token. Recovery/reposition dùng interval hiện có, không thêm cửa miễn đòn hoặc tăng HP/range/tốc độ để ép metric.
- Origin/facing lúc windup/hit không bị steering thay đổi; phase lệch nhau theo life. N-player probe phải kiểm nhiều target và cụm trong cùng camera.

**Mob / Linh Biến threat:** một `Threat[playerId]` và `Contribution[playerId]` riêng mỗi mob. Initial acquire nearest valid player hoặc attacker đầu tiên; direct / DoT cộng ActualHpLost (cap overkill, dedup), không raw damage. Sticky target: challenger có threat>0 và ≥ 1,25 × current mới đổi; current invalid / dead / disconnect / khác MapId / out-of-leash thì chọn highest valid threat, tie playerId; nếu không có threat chọn nearest valid trong aggro.

Báo động cụm chỉ wake, từng mob tự acquire / resolve. Return kết thúc encounter cũ, clear threat/contribution/status và hủy action chưa resolve; không giữ damage từ lượt kéo trước. Đích reset là HP đầy ở home; exact cách hồi/regen, grace và invulnerability khi về còn OPEN/TUNABLE, không coi “đầy ở home” là khóa hồi tức thì lúc bắt đầu Return. Linh Biến dùng cùng resolver, không nearest-only sau acquire.

<a id="linh-bien"></a>

**Linh Biến P0 — natural shared-world modifier trên normal slot:** dynamic roll `LinhBienChance = 0.05` (**5% TEST / TUNABLE**) chỉ tại spawn / respawn của mob **Lv 8+**, cap `MaxRandomActiveLinhBienPerMapId = 1`. Lv 1–7 không roll, không tiêu RNG rồi upgrade level; initial population dùng cùng arbitration. Return / root hide / reconnect không reroll. Khi chết, slot dùng deadline 25 s như normal; lần spawn sau mới xét variant.

| Modifier | BASELINE / TUNABLE |
| --- | --- |
| Stat | HP × 5; ATK × 1,3; DEF / ACC / EVA / MoveSpeed giữ base |
| Reward | EXP × 3; Gold × 3; physical loot theo Linh Biến profile các mục liên quan, không nhân EXP / Gold × 5 |
| Visual / count | Same sprite / animation / AI / projectile / threat; scale ~1,20–1,30, aura / name / HP bar; chiếm một normal slot, không thêm mob identity / rig |

<a id="q8-bounded-path"></a>

**Q8 natural hunt — USER-APPROVED direction:** không reserved slot, private/per-player spawn, waiting requester, quest force promotion hoặc retry encounter. TA4 vẫn hai normal slots trong seed; `TA4.slot1` nếu authoring dùng chỉ là normal identifier, không authority Q8. Mọi new life roll theo Linh policy trên; đang sống giữ life/variant, không demote/reset để làm quest. Dev Force chỉ test.

Q8 dạy tìm Trúc Giáp Yêu Linh Biến trên các farm pockets, không ping tọa độ. Credit ≥20% theo [Quest owner](quests-and-narrative.md#q8-credit-review), không gắn SpawnGroup. **OPEN availability/pacing:** cap1/map có thể bị species khác chiếm; shared population không bảo đảm đúng Trúc Giáp Yêu hoặc tất cả người săn đủ contribution. Không hứa bounded no-starvation từ rate5% hoặc counts panel. Rate/density tune chỉ sau Q8-01, không thêm quest scheduler.

<a id="map-population-info"></a>

**Map Info — CURRENT DIRECTION:** panel nhỏ chỉ MapId hiện tại, counts server-owned: living ordinary mobs (bao gồm Linh), Linh subset, NPC hiện diện, Boss count/alive khi phù hợp. Không double-count Linh vào tổng, không cộng Boss vào ordinary count. **ENGINEERING RECOMMENDATION:** count living nonterminal entities đã admit kể cả dormant/outside camera; dead/corpse/terminal-pending không living, slot chờ respawn không count. Exact labels/visual OPEN, dùng định nghĩa chung cho snapshot và delta; không suy từ rendered objects hoặc số authored slots.

Không tọa độ/pocket/minimap ping/arrow Linh, không identity disclosure thêm vào panel khi chưa duyệt. Counts tổng Linh không đồng nghĩa Trúc Giáp Yêu Linh Biến tồn tại. Map admission xử lý due lifecycle hợp lệ trước population snapshot; wake không reroll life đã tồn tại. Snapshot/revision/map generation, late packet và reconnect thuộc [Runtime](../02-technical/gameplay-runtime.md#map-info-runtime). Boss banner hiện hành giữ, panel không thay global announcement.

<a id="world-boss"></a>

**Một World Boss chung:** Lv 20 Huyền Nham Cự Thú, HP **32.000**, ATK **160**, DEF **25**, ACC **140**, EVA **60** — BASELINE. Ngay trong Huyền Tích, không scene / story instance / cổng arena / gate Lv 20 riêng. Q11 hoàn thành mở toàn map; người đi ngang thấy trận đánh. Landmark có khoảng trống đọc vùng báo trước đòn, BossCombatArea radius 15 u TEST; không đặt quái thường trong vùng đánh Boss.

World mới Boss có sẵn; sống thì không spawn thêm; chết đặt nextSpawn = deathUtc + 15 phút; tới deadline chỉ spawn nếu không có entity. Reset khi wipe không coi là death, không roll loot / đổi deadline. Demo Boss có sẵn, respawn 60 s override rõ; release target 90–150 s trong benchmark đầu với hai endgame players, không auto-scale HP theo số người hoặc giới hạn world ở hai người.

| Pattern | Power | Telegraph | CD / interval | Shape |
| --- | ---: | ---: | ---: | --- |
| Basic | 1,00 × | — | 1,8 s | Melee |
| Nham Trảo | 1,20 × | 0,5 s | 2,5 s | Frontal cone |
| Địa Chấn | 1,50 × | 1,0 s | 6 s | Ground AoE, nhảy né |
| Nham Thạch Rơi | 1,80 × | 1,2 s | 8 s | Ba vùng đất, đặt quanh tối đa ba vị trí người chơi hợp lệ; mỗi người chỉ chịu tối đa một vùng trong một lần tung |

Boss chỉ bắt đầu **một action tại một thời điểm**: chọn kỹ năng đã hết hồi chiêu theo thứ tự Địa Chấn → Nham Thạch Rơi → Nham Trảo, nếu chưa có thì đánh thường. Hồi chiêu tính từ lúc bắt đầu action; vùng báo đòn đã phát không bị action mới chen vào. Ba vùng Nham Thạch Rơi không chồng hitbox gây double-hit; khi chỉ có một/hai mục tiêu, vẫn ba vùng tách nhau theo anchor quanh vị trí hợp lệ, không nhắm một người ba lần. Cuồng Mạch đổi nhịp action **sau** action hiện tại;

Băng Hàn chỉ giảm tốc đồng hồ chờ action tiếp theo. Độ rộng vùng, khoảng cách né và nhịp telegraph cần kiểm trên scene thật, không đổi quy tắc này khi chưa có evidence.

Boss threat = ActualHpLost, highest alive valid trong BossCombatArea; retarget invalid hoặc khoảng 1 s, không dùng sticky normal multiplier. Không ai alive trong area liên tục 10 s → reset HP / position / threat / contribution / status / phase. Corpse không ngăn reset. **Cuồng Mạch P0** một lần khi HP ≤ 30%: tint / glow / roar / local shake, future cadence × 0,8 TEST (CD / interval giảm 20%), không tăng ATK / cắt telegraph / reschedule action đang chạy. Linh Giáp / Vỡ Thế P1.

Boss eligibility / corpse / EXP / Gold / pile / Journey theo **các mục liên quan reward contract**; Q12 dùng active-step damage (các mục liên quan), không personal set. Damage clear khi reset. Sau chính tuyến: Huyền Tích / Linh → Rare / Epic → enhance → shared Boss / Dư Ảnh → build / PvP; không daily / dungeon mới.

> **Implementation:** [Technical — timer và Boss lifecycle](../02-technical/online-and-persistence.md#timers)

---


### Dependency thiết kế: input, density, terrain và quest

Tách chọn/thực thi cho phép chọn S2 trước rồi Execute theo ý định rõ, một intent mỗi lần bấm; không bắt chọn lại S2 mỗi đòn. Bỏ letter keys khỏi movement để thử Execute/Interact/dùng đồ/menu RPG; **phím chính xác vẫn OPEN**. AUTO tìm cục bộ theo kỹ năng/khả năng tới đích, click ghim đích, Tab đổi cục bộ theo thứ tự ổn định; vùng tìm/giữ/thực thi tách nhau. Chết hủy lệnh chờ nhưng giữ focus hợp lệ để xem trận cùng farm và HP thay đổi; focus đời cũ không tự gắn quái respawn.

**Phân tích mật độ — Tăng số pocket thay vì gom blob:**
- *Gameplay & Combat flow:* Tăng số bãi nhỏ độc lập (1–3 quái/cụm) trên các tuyến/thềm địa hình thay vì gom 8–10 quái thành một khối dồn cục (`blob`). Gom blob sẽ phá vỡ cơ chế xếp hàng tiếp cận (`crowd staging`), khiến quái chồng lấn khó đọc, đồng thời tạo ra lượng sát thương dồn tức thời quá lớn khiến người chơi không thể phản ứng. Bố trí nhiều cụm nhỏ giúp duy trì nhịp độ ra đòn nhanh của S1/S2 và tạo điều kiện cho Kiếm tận dụng propagation gần primary tối đa3 mục tiêu hoặc Cung tận dụng tầm xa/Spread để xử lý nhiều mục tiêu.
- *Online co-farm & Contention:* Trong môi trường trực tuyến N-người chơi, nhiều cụm độc lập (ví dụ Đồng Sương 8–10 cụm, Trúc Ảnh 9–11 cụm, Bạch Vân 8–10 cụm, Xích Nham 9–11 cụm, Huyền Tích 8–10 cụm) cho phép các nhóm người chơi chia nhau các khu vực farm mà không bị nghẽn (bottleneck). Đồng thời giảm nguy cơ quái bị hạ gục quá nhanh trước khi người chơi kịp đạt ngưỡng đóng góp 20% máu để nhận tín chỉ nhiệm vụ.
- *Thị giác camera tiêu chuẩn:* Bố trí theo tầng (dưới 1–2 quái, giữa 1–3 quái, trên 1–2 quái, nhánh phụ 1–2 quái) giúp một khung hình camera có thể bao quát 5–8+ quái cùng lúc, tạo cảm giác thế giới hoang sơ, nguy hiểm và đông đúc, nhưng aggro vẫn được giữ độc lập nhờ ranh giới `HomeRegion` và `WalkRegion` riêng biệt.
- *Tải CPU / Physics / Network:* Phân tán quái theo các `SpawnGroup` nhỏ độc lập giúp AI server dễ dàng đưa các cụm không có người chơi vào trạng thái ngủ (dormant). Do địa hình hoàn toàn trực giao, không có dốc (`no slope`) và không có leo trèo (`no climb/ladder`), quái chỉ tuần tra trên mặt phẳng ngang của vùng đi lại được chỉ định, tránh requirement tìm đường nhiều tầng; chi phí AI/physics/network vẫn phải benchmark, không suy bằng0.
- *Boss Exclusion Rule:* Tại Huyền Tích, việc loại trừ tuyệt đối quái thường khỏi `BossCombatArea` bảo vệ tính toàn vẹn của cuộc chiến với Boss Huyền Nham Cự Thú, ngăn chặn các trường hợp quái thường quấy rối telegraph hoặc bị lợi dụng để farm hồi phục/tích nộ ngoài ý muốn.
- *Dữ liệu lịch sử vs Kế hoạch hiện hành:* Mốc 28 cụm / 66 slots và khoảng cách tâm 18–20 u là seed lịch sử để đối chiếu prototype; kế hoạch authoring hiện hành đưa ra các khoảng ngân sách mục tiêu (14–20 ở Đồng Sương, 20–28 ở Trúc Ảnh/Bạch Vân, 24–32 ở Xích Nham, 20–26 ở Huyền Tích). Các mã authored ID mới (`DS7+`, `TA7+`, `BV6+`, `XN7+`, `HT6+`) mở rộng số cụm mà không làm xáo trộn các Quest Anchor IDs gốc (`DS2`, `DS3–DS6`, `TA4`, `TA6`, `XN1–XN6`, `HT4–HT5`, `HT_BossLandmark`) cũng như các stable authored seed IDs (`TA5`, `BV1–BV5`, v.v.).

**Phân tích thiết kế địa hình trực giao (Orthogonal Terrain Rationale):**
- *Gameplay positions và terrain:* mặt trực giao giúp grounded/drop/WalkRegion/LoS queries dễ author và kiểm. Player damage theo [primary/propagation contract](combat-and-character.md#target-propagation), không Arc/Line VFX collider. Terrain không tự chứng minh deterministic networking; cùng definitions/clock/authority và probes mới chứng minh kết quả. Mob melee/Boss telegraph vẫn có vùng vị trí để né.
- *Bảo vệ tính toàn vẹn của AI quái vật:* Quái vật mặt đất (Sói, Nấm, Trúc Giáp Yêu, Đạo Tặc, Lực Sĩ, Đao Vệ) không có logic leo trèo phức tạp. Nếu map có thang dây hay cơ chế leo (`ladder/climb`), người chơi chỉ cần đu trên thang hoặc đứng trên vách hẹp bắn tỉa quái bên dưới mà quái không thể phản ứng, biến toàn bộ bãi quái thành bia tập bắn vô dụng. Việc triệt tiêu thang leo và thay bằng các khối bậc nhảy trực giao (`stepped blocks`) giúp author các phép kiểm tra tiếp cận (`reachability evaluation`) rõ ràng; geometry thật vẫn phải kiểm để loại perch.
- *Quy tắc sàn One-way khắt khe:* Đất đá tự nhiên không bao giờ là one-way platform để tránh cảm giác phi lý (đất đá không thể nhảy xuyên từ dưới lên). Sàn one-way chỉ dành cho kết cấu mỏng nhân tạo có trụ/dầm/dây treo (ván gỗ, giàn catwalk, ban công, sàn treo). Người chơi bấm `↓` (`DropThrough`) chỉ xuyên qua một tầng sàn, không xâu chuỗi nhiều sàn khi giữ nút.
- *Vùng nước nông (Shallow Water):* Lòng suối cạn có đáy đất thật, người chơi lội qua bị giảm tốc nhẹ khi chân chạm nước, nhưng khi đi trên cầu gỗ hoặc nhảy trên không thì giữ nguyên tốc độ. Không bổ sung cơ chế bơi lội hay đuối nước để tránh phình to phạm vi animation, trạng thái và vật lý.

**Kiting hợp lệ vs Lỗi góc chết (Legitimate Kiting vs Safe Perch Exploit):**
- *Bản sắc class của Cung thủ:* Cung thủ sở hữu tầm đánh xa 6,5 u và độ cơ động cao. Việc liên tục di chuyển lùi bước, vừa chạy vừa bắn và nhảy qua lại giữa các thềm đá trên cùng một tuyến đường đi lại được (`reachable path`) để giữ khoảng cách, né đòn cận chiến và tìm nhịp ngoài tầm đánh xa của quái là kỹ năng hợp lệ. Quái có đánh xa nên không bảo đảm luôn no-hit; tầm và nhịp phản công cần kiểm với Kiếm/Cung.
- *Xử lý lỗi góc chết bằng cơ chế Return đơn giản:* Nếu mục tiêu không còn đường tiếp cận lẫn đòn đánh xa hợp lệ, hoặc chạy vượt giới hạn truy đuổi (`LeashRegion`), quái vật sẽ kích hoạt trạng thái `Return` rút về vị trí xuất phát (`HomeRegion`), đích reset tại home là full HP (cách hồi trong Return còn OPEN), kết thúc giao tranh. Exact Return targetability/regen/grace còn cần probe; đánh xa là capability sẵn của roster, không bỏ range/vertical/LoS/leash để khắc chế Cung.

<a id="a07"></a>

## A07 — quyết định liên quan

**A07 Dummy** — HP60/respawn25s giữ BASELINE/TUNABLE; **5 placements3+2** đã duyệt, cùng identity/pool. DEF/EVA và contention cần probe, không đổi timer sang3–5s để chữa tutorial hoặc thêm adaptive HP/DPS Meter.

**A07** — ART-01/QUEST-03/SCOPE-01: placements không còn OPEN về số; exact tọa độ/clearance là authoring PROBE, timer tuning chỉ sau evidence. Respawn life mới vẫn tính standard kill theo Quest owner.

<a id="a10"></a>

## A10 — quyết định liên quan

**A10 Tầng/AI/projectile mask** — LOCKED bảy normal có đánh xa, sáu ground Hybrid + một FlyingRanged; Dummy không đánh. Vùng đi được/bounds logic giữ nguyên. LoS A không lọc vs B SolidWall vẫn PROTOTYPE tại P09; không navigation nhiều tầng/full geometry LoS.

**A10** — PHY-01 / ART-01 · APPROVED logical lane/flying bounds; PROTOTYPE LoS A/B; Roster đánh xa đã LOCKED; exact range/vertical/timing và Return/grace/regen/invuln/speed/targetability OPEN/TUNABLE. Không tự khóa immune hoặc navigation; terrain/no-slope/no-climb đã LOCKED, không nằm trong options này.


Các hướng Đông/Tây/Bắc/Nam trong ý đồ blockout là nhãn quy hoạch/nhánh, không chỉ định nghiêng camera hoặc thêm depth traversal. Projection luôn theo [pure side-view Art lock](../03-art/art-and-visual-production.md#visual-perspective).

<a id="quest-farm-placement"></a>

## Placement/route và quest credit là hai trách nhiệm

Candidate manifests ở trên giữ stable groups/slots và budgets, **không phải quest eligibility whitelist**. Các nhãn “quest anchor” ở DS2/DS3–6/TA4/TA6/XN1–6/HT4–5 là bãi/đường dẫn gợi ý, không giới hạn standard kills; Quest owner kiểm MobIdentity. `sourceMap/sourceAnchor` của entitlement là nơi event thực xảy ra, kể cả Q10 ở Bạch Vân. SpawnGroup phục vụ placement/AI/home/leash/respawn và navigation ưu tiên, không ngăn propagation/quest credit qua group khác.

| Tutorial placement | Authoring contract | Kiểm cần làm |
| --- | --- | --- |
| Ba Bù Nhìn sân chính | Một loại training actor, ba điểm trên mặt sân HV_DummyYard | Nằm ngoài NPC/exit/path; đủ gap body/HP/impact và route nhặt nếu applicable |
| Hai Bù Nhìn khu phụ | Cùng loại, hai điểm ven tuyến Học Viện hợp lý, tìm được từ yard | Waypoint nhìn được, two-stage Jump tới được cho Q3/Q6 theo movement owner, không khóa class/cửa chưa mở |

Học Viện an toàn với player: Bù Nhìn không attack/reward, không tạo combat hazard; safe checkpoint vẫn theo Online. Tuyến Q3 đi qua yard rồi mở thêm khu phụ giúp solo có≥4 targets ban đầu, không yêu cầu chờ timer. Contention nhiều người vẫn đo wait/credit; không chỉ suy5 placements là fairness proof.

Candidate farm inventory cho các routes đủ làm probe: Đồng6 Nấm/12 Sói; Trúc8 Trúc Giáp Yêu và6 Sói Sương; Bạch14 Đoạt Mạch; Xích9 Đoạt Mạch/16 Lực Sĩ; Huyền4 Lực Sĩ/16 Đao Vệ. Đây là phép cộng candidate rows, không population đã chạy. Counts quest theo owner; requiredCount có thể vượt một pocket hoặc một lần clear và hoàn qua revisit/respawn/bãi khác. Không tăng slots/HP/drop tự động để vừa bảng counts. Waypoints kể chuyện dẫn tới seals/Boss nhưng tracker không nói “chỉ kills tại bãi này”.

**Q8 availability vs eligibility:** natural population và per-character credit tách nhau; đúng identity+variant ở mọi bãi hợp lệ tính theo active stage. Xem [hunt review](quests-and-narrative.md#q8-credit-review); không force economic budget hoặc guaranteed encounter path.


XN4/XN5/XN6 slot counts là candidate density hiện có, không Q11 quota hoặc nơi cấp ba restored fragments. Ba restoration targets trên nhiều map còn OPEN và phải accessible trước Huyền Tích unlock; không lấy trụ scenery cũ làm graph mới mặc định.
