# Sân thử địa hình và chiến đấu

Mở [CharacterCombatArena.unity](../../apps/client-unity/Assets/Probes/CharacterBamboo/CharacterCombatArena.unity) rồi Play. Đây là **map demo duy nhất** trong Build Settings. Bamboo/Majo, code travel/authoring và test riêng của chúng đã xóa theo yêu cầu; không còn chạy kiểm hai map đó. [Nguồn artwork](../../art-source/probes/combat-arena/source.md) · [đối chiếu code NSO](../../art-source/probes/combat-arena/nso-audit.md).

## Khu vực và quái

Map dài126u,32 slot và 15 điểm thử. Khu giữa ghép ma trận 63×14 của map058 với nhà, thác và các mặt đứng chồng cùng X. Nhà dùng cột gỗ cùng tông vách và hai đèn tròn. Khu nhà có cụm trúc riêng, phần thềm giữ các hàng thân và tán nhiều lớp từ 058. Ba sàn treo nằm ở bờ đông sau cầu, dây leo đi lên tới mép trên của map. Có thể nhảy lên từng tầng và đi qua mép để xuống. Một hàng viền đá hiện khi bật Toàn cảnh map. [Nghiên cứu địa hình nhiều lớp](nso-layered-map-research.md)

Phần058 dùng các dảiT_TOP theo từng hàng và wall faces của source, không nén thành một cột đất đầy từ đáy. Đây là **ngoại lệ so sánh NSO được chủ dự án yêu cầu**, không thay production solid-earth contract. Các T_TOP của058, mái gốc, cầu và sàn treo cho nhảy lên từ dưới và xuống bằng mép. Nước nông chỉ làm chậm khi chân ở trong rãnh. Hai thác058 đổ vào cùng một dải nông có đáy đất. Cầu X78–94,5u nối hai bờ đất cùng cao độ Y3,75u. Rãnh nông dưới cầu có đáy Y2,25u và điểm thử riêng, có thể nhảy từ đáy lên mặt cầu. Quái vẫn nằm đúng từng WalkRegion/cao độ. Ví dụX56,5u có mặt đứng2,25/3,75/6u.

| Khu | Số con | WalkRegionX | TầngY |
| --- | ---: | --- | ---: |
| NPC | 7 | 3,5–15,5 | 2,25 |
| Bù Nhìn chính/phụ | 3+2 | 16,5–20,5 /21,5–23,5 | 2,25 |
| Regular_1 | 1 | 25–29,5 | 3 |
| Regular_2 · nền nhà | 2 | 34–41 | 2,25 |
| Regular_3 · thềm058 | 3 | 53–57,5 | 6 |
| Regular_4 · thềm058 | 4 | 60–66,25 | 3,75 |
| LinhBien | 1 | 70–74 | 3 |
| Boss141 | 1 | 111,5–125,5 | 3 |
| Roof | 3 | 34–42,5 | 7,5 |
| Suspended | 2 | 97,5–104,5 | 5,25 |
| ShallowWest / ShallowEast | 2+2 | 55,75–59,25 /62–65,75 | 0,75 |
| WaterBridge | 1 | 82,5–90,5 | 3,75 |
| GroveFloor | 2 | 99–104 | 3 |
| TerraceLow / Mid / Top | 1+1+1 | 55,75–58,75 /54,25–57,5 /59–60,5 | 2,25 /3,75 /6 |

134 là quái bay: các cột trên ghi nền/home, vị trí bay khởi đầu ởhomeY+0,9u. Bay tuần ngang/dọc quanh gốc trong giới hạn, idle nghỉ rồi tiếp tục bay; không dùng ray chân hoặc bước tuần mặt đất. Return di chuyển cảX/Y về điểm neo, Freeze dừng chuyển động thật. Khi giao tranh, nó hạ/đổi độ cao để vào vùng đánh được, không treo mãi ngoài tầm Kiếm.

Quái thường trong bảng:53 NấmYêu/Lv2,131 TrúcGiápThú/Lv8,134 HuyềnNhãnPhong/Lv10,178 SươngLang/Lv4,222 ĐoạtMạchTặc/Lv13,203 XíchNhamLựcSĩ/Lv16,218 CổẤnĐaoVệ/Lv20.203/218 là normal như222; **chỉ141 là Boss**. Bù Nhìn và Boss không nằm trong bảng đổi quái thường.

HP/ATK/DEF/ACC/EVA của normal dùng curve cấp trong [World](../01-design/world-and-content.md), không theo sprite. Bù Nhìn dùng baselineHP60/respawn25s và bố trí3+2 theo A07; không tự tăng HP của normal cấp thấp để che fixture playerATK45. Boss giữ local stat/AI fixture; chưa là bộ chiêu World Boss production.

Linh Biến trong sân là **DEV force fixture đúng một slot**, không phải natural spawn5% đã triển khai: chỉ normalLv8+, HP×5, ATK×1,3, body×1,25, ornament/tên; DEF/ACC/EVA/speed giữ base. Khi bảng chọn normalLv8+ thì vùng Linh dùng cùng hình/cấp; nếu chọn quái cấp thấp, vùng này giữ TrúcGiápThúLv8. Không nâng cấp ngầm Nấm/Sói thấp cấp, không bao giờ tạo Dummy/BossLinh. Dữ liệu modifier vẫn do [World](../01-design/world-and-content.md) sở hữu.

## Điều khiển

- `F3` có **Bật tất cả lớp debug** cho tầm đánh, AI quái đang chọn và collider. Viền cyan là tầm chính. Viền tím là vùng hình học có thể lan từ mục tiêu chính và các đường tím chỉ ứng viên đủ LoS. Cap, thứ tự, hit roll và thời điểm xét vẫn theo luật chiêu. Dấu xanh/cam và lý do hiện trên mục tiêu chính đang chọn. Lớp AI vẽ WalkRegion màu vàng, vùng chọn đòn cận của quái đất màu cam và điểm dự tính áp sát màu trắng. Bảng ghi trạng thái, thời gian chờ đòn sau và lý do của đòn xa gần nhất. F3 giữ chọn quái/cấp, phái/cấp, AI, bất tử và các điểm dịch chuyển.
- **Damage cố định** nhận số nguyên dương gõ trực tiếp. Ô trống/sai giữ số hợp lệ cuối. Số nhập áp dụng cho từng đòn trực tiếp trúng, giới hạn theo HP còn lại. Evade và tick Bỏng giữ công thức riêng. Tắt ô chọn để trở lại damage tính theo chỉ số.
- `1/2/3` chỉ chọn chiêu; `E` thi triển một lần/press ở chế độ tay; Tab/Shift+Tab hoặc click ghim đích, click lại con đang ghim để trả về tự chọn; Esc hủy pending rồi lần sau clear focus. `F2` Kiếm/Cung. F5 hồi/reset playerHP250/MP200 của fixture.
- Click icon Kiếm/Cung tự chọn phái tương ứng rồi chọn skill, không cần F2 trước; vẫn kiểm cấp và không tự cast/resetCD. Đây là tiện ích DEV của sân thử, không phải chuyển phái production. Đổi phái DEV hủy pending cũ; action đã nhận giữ profile riêng.
- `F3 → DEV · Không giới hạn MP`: bỏ kiểm/trừ MP cho cast, vẫn giữ cấp/CD/action lock/target/range. Tắt trở lại lượng MP thật trước lúc bật; không tự nạp lại MP.
- PlayerLv20 mặc định, fixture coi bí kíp đúng cấp đã học; đổi cấp để thử slot khóa5/10/17. Không có quest/học sách thật. Thiếu MP không cast, không tự hồi MP.
- `F1 → Map`: 15 điểm thử, overview và collider overlay.
- `F` (hoặc `B`) mở Hành trang. Dùng mũi tên để chọn tab hoặc ô, `E` hoặc `Enter` để thao tác, `Esc` để quay lại. Trong Cửa hàng, dùng mũi tên ngang đổi Mua/Bán rồi xuống lưới. `E` hoặc `Enter` ngay trên món mở hai lệnh Một/Nhiều. Chọn Nhiều để gõ số và dùng `Enter` gửi từ ô nhập. Xong giao dịch, focus trở lại món. [Cửa hàng NSO](../../art-source/references/nso/ui/04-shop-storage.png) · [Ô số lượng](../../art-source/references/nso/ui/10-modals.png).
- Lệnh chính nằm sát mép dưới bên trái của khung, Quay lại hoặc Đóng nằm cùng hàng bên phải. `Esc` lùi từng lớp và giữ ô đang chọn. Từ Chuyển giao mở qua Cường hóa, Quay lại trở về Cường hóa.
- Bấm `↓` để chọn NPC gần rồi `E` để tương tác. NPC quay về phía người chơi. Các ô dịch vụ chỉ hiện chữ. Chọn Trò chuyện để đóng menu và hiện lời thoại trên đầu NPC. Bố cục ô chữ theo [menu dịch vụ từ mã Java local](../../art-source/references/nso/ui/03-npc-quests.png).
- Mua nhiều, bán nhiều, gửi/lấy kho và Cộng nhiều mở chung hộp nhập ở đáy. Gõ trực tiếp, nhấn `Enter` để gửi hoặc `Esc` để quay lại ô đang chọn. `H` khi đang chơi mở ô soạn chat dưới lịch sử cục bộ. [Mẫu ô chat từ mã Java local](../../art-source/references/nso/ui/11-chat-zones.png).
- Lưới Hành trang dùng ô 46 px và chừa riêng cột thanh cuộn. Sáu ô Trang bị dùng ô 62 px. Preview nhân vật lấy hai pose idle và nhịp thở đang dùng ngoài map.
- `O` mở cài đặt, `F3` mở DEV. Nhiệm vụ, Hành trình và nút hiện thẻ Khu vực nằm trong `F`. Nhấn `R` để dùng [thức ăn theo bảng hiệu quả](../01-design/items-and-economy.md#consumables-death).
- `T` bật/tắt tự đánh tại chỗ. `Shift+T` bật/tắt tự đánh có tiếp cận. F3 có **Đánh tay / Tại chỗ / Tiếp cận**: dùng skill đang chọn, đủCD/lock mới tạo intent tiếp theo; không cần spamE. Tại chỗ không tự đi, Tiếp cận chỉ cùng nền/hữu hạn. E/Esc, Move/Jump, mởDEV, mất focus, chết/reset hoặc thiếuMP dừng. Tiếp cận timeout dừng thay vì retry; giữ focus ngoài tầm, không tự nhảy, đổi tầng hoặc đổi skill. Đây là chế độ opt-in, giữE ở mode tay vẫn không repeat.
- Nút tới bãi1–4/Bù Nhìn/Linh/Boss đã đặt sát cụm hơn; có thể chọn skill rồi thử ngay thay vì đi từ mép vùng rộng. Bố cục126u đã cập nhật spawn/WalkRegion/checkpoint cùng nhau, có32 slot.

## Dò mục tiêu, di chuyển và hướng đánh

Khi một enemy mới vào vùng tìm hợp lệ hoặc đời quái mới xuất hiện, resolver lấy AUTO nếu chưa có focus; không cast hoặc tiêuMP/CD. Mục tiêu tự chọn giữ ổn định khi còn đánh hoặc tiếp cận được. Khi đích cũ rời vùng tìm và có ứng viên khác thì chuyển lúc rảnh. Đích ghim tay giữ qua việc rời tầm chiêu, đến giới hạn 12u. Ra quá giới hạn thì bỏ ghim, dừng tự đánh và có thể bắt lại ứng viên sẵn có dưới chế độ AUTO. Đích ghim chết hoặc đổi đời thì bỏ ghim và dừng tự đánh. Tự đánh được đổi đích tự chọn sang con phù hợp với mode nếu đích cũ không dùng được. Esc-clear giữNone cho tới candidate entry/life event hoặc press tiếp theo; không chọn lại cùng tập ngay tick đó. Chỉ dò local execution/approach envelope của skill, không quét chọn khắp map hay canh colliderVFX.

Trong Java NSO local, `nameBK` giữ mục tiêu quái nếu còn sống và nằm trong vùng tìm, kể cả chưa đánh. Chỉ khi cần chọn lại thì mới so khoảng cách ứng viên. Arena giữ quy tắc đó và dùng [tam giác tự chọn](../../art/non-map/ui/sprites/focus-auto.png) và [dấu ghim mục tiêu](../../art/non-map/ui/sprites/focus-pinned.png) cho cả quái và NPC.

AUTO ưu tiên đánh được ngay rồi tiếp cận được, mỗi lớp lấy max(absDX,absDY) nhỏ nhất theo`nameBK`; vẫn giữ execution range của game. Tab dùng tập12u cục bộ. Nếu có đích khác đánh hoặc tiếp cận được thì chỉ xoay vòng trong tập dùng được. Trong mỗi tập, ưu tiên đường ngang chứa player → cùng tầng → có sight → còn lại; nhóm/slot liên tiếp ổn định, chỉ xếp lúc bấm, không đảo theo quái tuần gần hơn. Tab ngược đi ngược cùng thứ tự. Click dùng silhouette idle×scale và đệm0,1u, nên click được mép Boss lớn; hình không tăng damage range. Quái tự chọn và NPC đã chọn dùng chung một dấu nhấp nhẹ, phần thông tin đích dùng nội dung theo loại mục tiêu. Chọn NPC tạm ngưng dò quái tự động cho đến khi bỏ chọn hoặc chuyển lại sang quái.

Đang chạy vẫn có thể bấmE. Nếu cần tiếp cận, trục đang giữ bị bỏ tạm cho một intent; giữ/nhảE không sinh lần mới và nhảE không hủy intent. KeyDown ngang mới (kể cả hai phím triệt tiêu trục), Jump, đổi/clear focus hoặc mởUI hủy pending. Hết intent trả quyền cho phím ngang vẫn giữ. Assist nay cho phép từ ngoài WalkRegion quái nếu cả đoạn đất cùng cao độ có support; tối đa4u ngoài range, hủy sau0,35s không tiến0,05u hoặc1,6s tổng. Không đi xuyên khe/vách hoặc tự nhảy giữa tầng.

Khi cast được nhận, motor và visual cùng quay theo primary snapshot, kể cả quái phía sau. Đứng đất khóa dịch ngang trong common lock (0,30/0,34/0,40s theo skill), không khóa suốtCD hay visualtail; trên không giữ velocity ngang/gravity đã có và bỏ input điều hướng trong lock. Motor đọc actionFacing trong toàn bộ common lock; không có đồng hồ quay hướng riêng bị lệch một tick. Hết action, đứng yên giữ hướng mới; đang giữ phím chạy thì hướng di chuyển được trả lại bình thường. Chỉ chọn/cycle focus không tự xoay hoặc tự cast.

## Nhịp và lớp vẽ

MP/CD/HitMoment/action lock, buffer0,18s và tiếp cận ngang hữu hạn1,6s theo [Combat](../01-design/combat-and-character.md). Đổi selection không sửa action/pending đã nhận. Primary đo từ tâm logic Y+0,8 và kiểm LoS. Dùng tầm trong bảng Combat và [vùng lan chung](../01-design/combat-and-character.md#target-propagation). Tam Tinh giữ ABC/ABA/AAA từ lúc cast và kiểm lại vùng lan ở HitMoment. Huyền Băng chọn secondary khi nổ. Cả hai Cung nối tia riêng từ điểm chạm tới từng secondary thực nhận hit. Bỏng/Freeze/Slow là state của session; visual không gây damage. Cung S2/S3 được bắn trên không, ghép Fly CungS1 với VFX đúng skill khi thiếu Fly riêng; KiếmS3 được thử trên không bằng động tác vung Fly của S1 và timing S3.

**Nhịp revision7:** mốc source contact được căn đúngHitMoment; Cung căn release trước hit (S1/S2+0,04s, S3+0,12s). Thời gian bay do session chụp theo khoảng cách, 3–7 tick cho S1/S2 và 3–8 tick cho S3 ở30Hz. Tên giảm quãng bước gần đích, máy vẽ nội suy giữa các tick. S2 vẫn một mũi tới primary rồi mới lan. Do đó burst mở đầuS3 đã qua bốn frame trước80ms, muzzleS3 ởtrước release, không bắn trước rồi mới charge. Sauhit giữ follow-through40ms/sample (S3:60ms), pose giữ có giới hạn trong lock; không dùng một nhịp80ms cho mọi pha. Trình bày không tạo damage hoặc kéo dài gameplay lock. SwordS2 giữ đủ các mảnh kiếm/sweep dùng chung sprite với impact; chỉ source channels1/2 của CungS2 chuyển xuống victim. Mob mặt đất giữ idle riêng;134 dùng nghỉpose0 và nhịp cánh1,1,0,0 khi bay theo30Hz nguồn.

Hết pose skill trở lại idle/locomotion, tránh chớp sang basic sword attack khi Cung vẫn còn common lock. Bỏng dùng Small1013–1016 bảnalpha đã kiểm với atlasclient, density1→3×nearest/16tick ở bốn góc thân; Đóng Băng dùng Small290 bottom-center, giữ pose thân và fit width70%/height50% thân, clamp0,6–1,6×. Lửa fit1–1,8× để đọc được trên thân lớn. Chỉ đọc status timer của session, chết/thaw/reset/Return xóa hiệu ứng; Boss nhận Slow nên không có khối băng.

Primary và từng secondary landed còn sống đều roll Bỏng/Băng Hàn riêng theo [Combat](../01-design/combat-and-character.md); AAA không roll lại cùng target. Tên bay thẳng từ giữa bow đến giữa silhouette, không dùngY+0,8 cố định để nhắm trên đầu quái thấp. Bù Nhìn dùng motion chết như normal: bật/nảy/rơi, không giữ riêng frame nằm; HP/respawn/identity giữ nguyên.

Mỗi unique actual landed target có impact riêng tại vị trí thật, gồm Bù Nhìn. Đánh lan nhiều target có đường qi gấp khúc ngắn theo nhánh `nameCT` đã đọc; đường này chỉ trình bày, không chọn hit hoặc dùng RNG combat. Mỗi Cung chỉ có một projectile tới primary, giữ target/life snapshot; S2 lan bằng tia từ các actual landed targets sauhit, không fan-out tên tới các secondary. Impact40ms/frame neo bottom-center ở chân, fit0,6–1,15× theo thân để không phủ kín đường nối. Impact tiếp tục khi caster trở lại locomotion; Evade không vẽ impact.

Tia lan dùng mesh pixel tái sử dụng thay đường sin: lõi trắng, viền đỏ Kiếm/xanh Cung±1px gốc, bước/nhánh ngắn từ nguồn, bend xen kẽ4–7px và step10–15px để đọc rõ khoảng ngắn; cập nhật80ms và hết400ms. Gate100×50px tính quanh primary chỉ giới hạn hình vẽ, không giới hạn propagation. Không có PNG tia lan trong NSO; lookup sin1024/angle nguyên theo nameDN; có điểm gấp khúc sát đích và hiện dần7segment mỗi bước trình diễn60Hz. RNG/timing render là thích nghi, không cam kết live parity.

Thứ tự: nền → đất/bridge → decor → aura → NPC → mob → sourceVFX0/splash → player (weapon/body/head/front nội bộ) → sourceVFX1/2 → projectile/impact → đường nối → dây cầu foreground → HUD. [Chi tiết và nguồn](../../art-source/probes/combat-arena/nso-audit.md).

## Kiểm chứng

Unity6000.5.9f1/Linux Editor, nền`2c1d4fe` cộng working tree; giữ packages/settings/Plugins có trước task. Evidence102/102 và số đo của bản20slot cũ là lịch sử, không áp cho bố cục17slot mới.

Revision3 trước chỉnh auto/air/impact: **51/51PlayMode** trong assembly`HuyenLo.BambooProbe.Tests` (24ca Arena,27ca Physics2D motor độc lập; job`b4b536c7dc0e4845aeff5027b840cb80`,15,34s). Kiểm candidate-entry/sticky/reacquire, metricAUTO, Tab đảo chiều/thứ tự cụm, click mépBoss, Esc-clear, chạy ngược rồiE tiếp cận/cast một lần, giữE không repeat, hai phím ngược triệt tiêu vẫn hủy pending, quay/giữ hướng sau animation, icon tự đổi phái không resetCD/action, MP vô hạn kể cả pool thiếu và tắt dùng lại pool cũ, Bow hếtpose không chớp basicAttack, status đúngsprite/anchor/thaw/death/Return/reset, chaingate/expiry/RNG độc lập. Không chạy hai map đã xóa.

Đã chạy GUID/meta checker514file (0lỗi/0cảnh báo), link checker774link, exporter`--verify` (hash nguồn/export/import cả năm status PNG) và diff-check phạm vi task. Import/compile qua; Console sau lượt GameView không error/warning. Ảnh1920×1080 ở`artifacts/combat-arena/revision-3/` đã mở xem: hai/ba actual impacts trên Bù Nhìn, lửa trên nhóm222, băng trên nhóm131, iconCung/MP∞. Ảnh nhóm status ép timer chỉ để kiểm composition, không chứng minh tỷ lệ proc/duration. Revision2 vẫn giữ hình cầu dây/mép đất, NPC15%, vùngLinh/Boss riêng.

Đo revision3 trên đúng17slot:794mẫu khi lặp skill ở Bù Nhìn,7cast/17hit, AI tắt, profiler bật, GameView1920×1080: CPUframe median10,03ms/p9511,40ms; GCframe median46.141B/p9551.662B gồm Editor/DEVIMGUI, chưa quy riêng chi phí VFX. File`editor-performance.json` trong revision3 giữ kết quả. GPU timing không khả dụng; đây là phép đo Editor, chưa chứng minh standalone60FPS hoặc tải AI/multiplayer.

Chưa nghiệm thu feel bằng phím thật/toàn tuyến, mọi độ phân giải/outfit, FlyingRanged của Ong, telegraph/bộ chiêu riêng Boss, natural Linh lifecycle5%/cap arbitration, loot/threat nhiều người, Dedicated/backend hoặc progression. Không coi fixture và screenshot là production completion.

Revision4: **59/59PlayMode** (32 Arena +27 motor, job`5a771d620e054c13b144c0089c13bbe2`,19,66s). Thêm kiểm lan3slot từ mép bãi, checkpoint vào tầm ngay, status trên secondary, auto opt-in/CD/cancel/approach timeout, CungS2/S3 air pose/origin và Bù Nhìn bounce/fall/respawn. Impact bottom-center/scale được kiểm trong ca landed effects. Lượt đầu Test Runner bị domain reload và NullReference trong package Test Framework; đã ổn định import và chạy lại cả assembly thành công, không bỏ ca để che lỗi.

Ảnh/GIF revision4 ở`artifacts/combat-arena/revision-4/`: đã xem tia lan sau3actualhits, lửa222/băng131 fit scale, CungS2/S3 trên không và chuỗi chết Bù Nhìn. Ảnh lửa/băng ép timer để kiểm composition; chance dùng regression gameplay. Cung không có Fly61/67 gốc: đây là fitting poseFly17 có chủ ý, không nhận là raster mới của nguồn. Số đo Editor revision3 không áp làm capacity proof của revision4.

Đo đối chiếu revision4, cùng Editor1920×1080/profiler/AI tắt: idle255mẫu CPUframe median10,10ms/p9519,61ms; tự đánh412mẫu median10,07ms/p9520,05ms (7casts/18indices). Main thread p95 tương ứng5,17/5,29ms; render thread6,23/6,18ms. Đuôi frame xuất hiện ở cả baseline đứng yên lẫn tự đánh; chưa đủ dữ liệu quy thành bottleneck VFX hoặc bảo đảm60FPS. `idle-versus-auto.json` giữ kết quả; GPU không khả dụng, chưa đo standalone. Auto capture dùng input adapter tick từ harness tạm; hotkey/cancel thật có regression Input System riêng.

Kiểm cuối revision4: GUID/meta514file0lỗi/0cảnh báo,777local links0lỗi, exporter`--verify` đối chiếu PNG nguồn/export/import qua, scoped`git diff --check` qua. Giữ packages/settings/Plugins có trước task. Scene Arena sạch, dừng Play; không test hai map đã xóa.

Revision5 thêm DEV CD test bật mặc định: S2 hai phái0,6s thay0,9s; S3 tạm0,9s thay6s. F3 tắt override trở về canonical; không reset deadline đã commit, MP/lock/HitMoment/cap giữ. Linh có bar140×11 và ornament1082/1084 nhẹ ở chân, chỉ là fitting cosmetic. Không có thêm Boss/Linh/Dummy trong các lane mới. Tới bãi mới bằng các nút Mái nhà/Sàn treo/Đáy hồ/Cầu hồ/Bậc thấp/Bậc cao.

CungS2: toàn bộ channel tinh thể và nổ được trình bày trên từng actual landed target; bỏ cụm băng lớn ở đầu bow. Caster chỉ giữ bow/charge khác; gốc/hướng VFX đã phát cố định theo action. Bộảnh6skill có framewindup/hit sau reset encounter để không lẫn trạng thái cũ.

## Bằng chứng cũ revision5–6

Unity6000.5.9f1/Linux Editor, nền`2c1d4fe`+working tree: **67/67PlayMode** (40Arena +27motor độc lập), job`fd09fdd2ed6e45288a2b0a4c27d71650`,26,99s. Kiểm6skill khóa đất/hướng và trảheldaxis, air momentum/gravity, VFXtargetkhôngởbow/worldVFXkhôngmirror, FastCDdeadline, assistngoàiWalkRegion/mấtđất/progressabort,14checkpoints và toànWalkRegion cósupport, nước/cầu riêngspeed, Linhornamentđúngloại/living.

Đãimport/compile, GUID/meta560file0lỗi/0cảnhbáo;780locallinks0lỗi; exporter`--verify` đối chiếu hashnguồn/output/import và nearest3 củaBỏng; scoped`git diff --check` qua. Bản map225u cũ và6skill đã mởxem hình ghép thực tế trong`artifacts/combat-arena/revision-5/`, gồm contact sheets, zipzac3target, võđường, khungsàn, hồ/cầu/quáidưới nước, bậcđất và Bosscuối. ẢnhBỏngởLinh ép timer chỉkiểmhình, khôngchứngminhchance.

Đo revision5 (map225u) trên27slots vớiAI bật, profiler bật, MP∞ vàtestdamage1: idle259mẫu CPUmedian10,32ms/p9520,39ms;8cast xoay6skill/17resolvedindices481mẫu median10,61ms/p9520,44ms. Mainthreadp954,77/4,93ms, renderthreadp955,15/5,43ms. File`editor-performance.json` giữkếtquả. Đuôiframe cócảidle, chưa đủquythànhbottleneckVFX; GPU khôngkhảdụng, chưa chứngminhstandalone60FPS hoặc online.

Revision6 thay bố cục cũ theo feedback:126u, nhà gỗ không cửa kính màu/đèn chữ, ván7/lan can24/dây leo53 của map30 Suối Akagi, trụ55 tham khảo map32 Làng Chài. Cầu15u phủ đúng78–93u của sông, có bờ cùng cao độ3,75u; dốc đất ba tầng sát bờ. Reuse hai atlas đã import, không copy thêm PNG. [Layout source](../../art-source/probes/combat-arena/layout-source.json) giữ tọa độ, nguồn và crop dây leo tránh atlas bleed. Ảnh map cũ revision5 chỉ là lịch sử; ảnh hiện hành ở `artifacts/combat-arena/revision-6/`.

Script reload trong Play đã lộ lỗi mất readonly renderer arrays/jagged impact cache và các trường Mob NonSerialized. OnEnable khôi phục cache, rebind con đã có, session local reset khi thiếu runtime stats; không thay tùy chọn DisableDomainReload của Editor. Regression mô phỏng mất cache đã fail trước sửa rồi pass; không gọi việc reset fixture khi reload là khôi phục phiên online.

Revision6: **69/69 PlayMode** (42Arena +27motor), job`243ada2d3ca24c93a98069baee25b434`,34,37s trên Unity6000.5.9f1/Linux Editor, nền`2c1d4fe`+working tree. GUID/meta550file0lỗi/0cảnhbáo;782local links0lỗi; exporter source/alpha/scale PASS. Kiểm script reload thực trong Play: runtime stats khôi phục, sốrenderer con giữ31→31, KiếmS2 resolve/present đủ3target sau reload; không đổi DisableDomainReload. Console reload có5lỗi NoSubscription của package UnityAI, không có lỗi từ gameplay. Các ảnh maprevision6 là camera render ở runtime sau khi settle; không bật status timer giả trong ảnh khu vực.

Play re-entry cuối cùng không có lỗi Console; để lại Arena ở Edit mode, scene sạch, một Build scene, timeScale1/maximumDeltaTime0,33333334 và profiler tắt. Chi tiết lượt kiểm ở `artifacts/combat-arena/revision-6/verification.json`.

## Revision7 — bằng chứng trước khi chỉnh nước và nhịp tên

Source: `research/SRC NSOACE FIX` TileMap.loadMap/isStand, nsoz.sql map58 (60source spawns, gồm cùngX156 tạiY96/264), clientnameBK action channels/arrow lifecycle và nameDK type4. Source cells/hash và standable rows lưu ở [map058 fixture](../../art-source/probes/combat-arena/map058.json), kiểm bằng `python art-source/probes/combat-arena/map058.py --verify`. Giữ một scene Arena; không phục hồi/chạy test Bamboo/Majo.

Bộ regression hiện hành:75/75PlayMode (48Arena +27motor), job`787cf2417279425a847323b2f280f11d`,37,36s trên Unity6000.5.9f1/Linux Editor, nền`2c1d4fe`+working tree. Sau khi nối nền cây/thác cho camera cao hơn,4/4ca map/range/bridge chạy lại qua, job`5656931df0634cad8af348ee98b154e2`. Đã kiểm native source/hash, GUID/meta626file0lỗi/0cảnhbáo và784local links0lỗi. Test MP đặt lại target trong tầm, không teleport player vì ResetProbe vốn hồiMP; không dùng tầm xa cũ để làm test tài nguyên qua.

Chuỗi6cast liên tiếp đã mở xem qua ảnh runtime; phát hiện và sửa FrameIndex cũ làm pose đầu cast sau bị giật một frame. Mỗi mẫu ghi actionAge/sourceFrame/hits trong `artifacts/combat-arena/revision-7/frames/events.csv`; GIF render theo thời gian game để so thứ tự/độ đọc, không phải chứng nhận FPS. Một lượt TestRunner gặpNullReference trong packagePlayModeRunTask (không phải assertion gameplay); mở lại Arena và chạy lại75/75 qua ở job cuối.

Bản render cuối ở `artifacts/combat-arena/revision-7/`: map-and-range.jpg, six-skill-motion.gif, các timelineS2/S3, flying134.gif và verification.json. Ghi nhận134 bay ởY3,17–4,65 quanh homeY3; poseIdle/Patrol0/1. Console lượt Play cuối0lỗi, scene để lạiEdit/sạch, một Build scene, timeScale1/maximumDeltaTime0,33333334, profiler tắt. Vòng debug chỉ hiện chữ của target đang chọn; thay đổi chữ này đã compile và xem ảnh trực tiếp, không đổi querycombat.

## Revision8 — ghim và nhịp tên Cung

Một hàng đá ngoài dùng36px trên của atlas2/127, cao0,375u. Khu058 dùng đất dưới lớp sóng nông, đáy Y0,75u làm support. Lớp nước nông chỉ có trigger giảm tốc, nên nhân vật và quái cùng đứng trên đáy. Thân nước sâu dùng một lớp kín với trigger trả về bờ cho probe. Quái đã chuyển sang hai cụm nông. Cây lớn có một tán ghép, tách khỏi trúc trên nhà. Thác nối tới sóng ở chân, thác đông bắt đầu ở cao độ thềm gần đó.

Đối chiếu `nameCS`: phép tiến theo tick giảm quãng còn lại, có deadline. Với khoảng cách0,8 và6,3u, đo trong session lúc hit lần lượt là0,14 và0,273s cho CungS1/S2, 0,22 và0,387s cho CungS3. S2 giữ3 hit logic. Nếu hit và cast đệm đến hạn cùng tick, giải quyết hit trước khi ghi action mới. Phần tốc tên là tuning theo source, không dùng mẫu Editor để chứng minh độ mượt hay FPS trên máy đích.

**78/78 PlayMode** trên Unity6000.5.9f1/Linux Editor, job`091ab49d22704e93a6cc9aa1e5069b7b` trong38,55s. Các ca kiểm nước nông/nước sâu và qua cầu đã qua. Ca cùng tick tái hiện lỗi trước sửa ở job`59088e04dfce42e78111a4418ab91746`. Sau khi cắt viền, khép tán và nối chân thác, Editor compile và render lại scene để xem. `artifacts/combat-arena/revision-8/arena-map.jpg` và `verification.json` giữ bằng chứng. Console lượt xem cuối chỉ có báo NoSubscription từ UnityAI. Arena sạch ở Edit, một Build scene.


## Revision9 — nước gốc và viền toàn cảnh

Các ô nước của 058 vẽ sóng từ `wts.png` nguyên màu. Nơi có thác ở hàng trên, nối `wtf.png` phía sau mặt sóng. Nơi có đất chạm mặt nước, giữ atlas1/22 phía sau sóng. Nền đất tại Y0–0,75u liền dưới cả hai thác. Nước 058 dùng một thể tích nước nông, giảm tốc trên nền Y0,75u. Hồ cầu dùng sóng cùng asset và thân nước atlas2/35 riêng, đáy đất atlas2/22. Viền đá được điều khiển bằng `F1 → Map → Toàn cảnh map` và ẩn trong camera theo nhân vật.

Kiểm 4/4 ca PlayMode liên quan đến hai thác, mặt đứng, nước sâu và qua cầu trên Unity6000.5.9f1/Linux Editor ở job `d11204247ebe4305b90efed753f5dcf4`. Đã so byte của sóng/thác với nguồn, kiểm GUID/meta và xem ảnh ở chế độ chơi và Toàn cảnh map. Console lượt xem ảnh không có lỗi. Ảnh và thông số ở `artifacts/combat-arena/revision-9/`.

## Revision 10 — rãnh nông, sàn treo và đường lan Cung

Thác tây 058 hạ 1 ô xuống Y5,25u. Thác đông cắt ngang thềm Y3u. Cả hai giữ texture nguồn và đổ vào rãnh đáy Y0,75u. Rãnh dưới cầu có đáy Y2,25u, mặt nước Y2,6875u và lối vào ở bờ đông. Sàn treo Y5,25/6,75/8,25u lệch mép và móc lên cùng dầm gỗ. Bỏ action ↓ xuyên sàn. Xem tọa độ trong [layout nguồn](../../art-source/probes/combat-arena/layout-source.json).

Linh Biến dùng Small1082/1084 ở phần thân dưới với màu gốc, scale theo thân. H06 mặc định là mốc. H01 tăng 12% và nghiêng tới 3°, H04 tăng 6% và nghiêng tới 4° cho Idle/Action. Hit dùng mức tăng 4%/3%. Mỗi đầu xoay quanh socket cổ của từng pose. Cung S2 giữ ba hit logic và một tên. Cả hai chiêu lan của Cung vẽ zíc zắc từ vị trí chạm tên tới mỗi con thực nhận hit. Vùng nổ S3 thử ở 2,75u so với baseline 2u, xem [luật lan](../01-design/combat-and-character.md#target-propagation).

82/82 PlayMode qua trên Unity 6000.5.9f1/Linux Editor, nền `2c1d4fe` cùng thay đổi Arena, job `ac6277d5d43149728f4ac2916f802c65`. Đã kiểm lối vào rãnh từ bờ đông, cầu, ba nấc sàn treo, phím ↓ không làm rơi, ba mục tiêu ở mép bãi và vách chắn lan cho cả Cung S2/S3. Ảnh Unity ở `artifacts/combat-arena/revision-10/` gồm thác, rãnh và cầu, đầu ở ba pose, ornament Linh Biến và tia Cung. Unity import/compile qua, Console không lỗi. GUID/meta, link tài liệu và ma trận map 058 qua. Chưa đo FPS standalone hoặc chơi qua mạng.

## Revision 11 — thác từ trên cao, cầu bằng bờ và đổi mục tiêu

Thác phải giữ hai cột nước 058 và kéo tới trên khung nhìn. Cây ghép nhiều tán theo các hàng 40–52 nguồn. Chỗ ảnh nguồn cắt ngang tán được khép bằng chính ô lá NSO. Hai đầu cầu cùng Y3,75u. Có thể vào rãnh từ điểm thử DEV rồi nhảy ra mặt cầu. Dây của ba sàn treo đi lên ngoài khung theo mẫu Suối Akagi.

Đích AUTO chỉ chuyển khi đích cũ ngoài vùng tìm và có ứng viên dùng được. Ghim tay hết hiệu lực khi cách hơn 12u. Arena dừng tự đánh nếu đang bật và có thể chọn quái khác dưới trạng thái AUTO. Tab ưu tiên tập quái đánh hoặc tiếp cận được. Xem [luật ghim](../01-design/combat-and-character.md#focus-input).

85/85 PlayMode qua trên Unity 6000.5.9f1/Linux Editor, nền `2c1d4fe` cùng thay đổi Arena, job `3717d44e29c4445db78c7aba3c5d4d34`. Kiểm hai chiều qua cầu, nhảy từ rãnh lên cầu, ba sàn treo, AUTO chuyển sang quái đã được dò từ trước, ghim tay giữ tới giới hạn và Tab qua lại giữa đích cùng tầng. Ảnh Unity trong `artifacts/combat-arena/revision-11/`. Console lượt xem cuối không lỗi. Chưa kiểm qua mạng.

## Revision 12 — nhịp cất cung, lan cùng tầng và quái bay

- Cung giữ hình đang cầm tối thiểu 100ms sau hit khi đứng yên. Tiếp đó dùng socket cung cất trong một mẫu trước khi trả về Idle. Nếu di chuyển, hết action lock thì trả locomotion như trước. Nhịp gameplay vẫn theo đồng hồ của session.
- Đo diện tích mặt theo pixel da để cân theo H06. H01 dùng scale Idle/Action/Hit 1,17/1,16/1,00 và H04 dùng 1,03/1,07/1,02. Đầu xoay quanh điểm cổ. Quét dịch lên từng pixel trên 26 pose × bốn bộ, chọn lift Hit 2/1/3px cho H06/H01/H04. Idle/Action giữ chiều cao neo vì một pixel nữa làm thiếu tiếp xúc ở pose xấu nhất.
- Linh Biến dùng bốn frame tím của Effect214 density3, phủ theo kích thước thân quái. Đạo Tặc, Lực Sĩ và Đao Vệ bắn đốm trắng mờ Small1081, sau đó hiện impact với 60% scale cũ. Bãi quái thường cách slot 1,6u và có vùng tuần tra riêng.
- 134 bay tuần tra theo tick 30Hz, cánh 1/1/0/0, ngang theo rangeMove 33px và dọc 7/10 tick. Quái bay giữ vị trí khi trúng đòn. Ở gần, Ong chụp điểm cắn, lao tới rồi kiểm trúng từ vị trí đang bay. Hết cú cắn, Ong bay ngược lên và lượn ít nhất 0,65s trước khi có thể ra đòn nữa. Đòn xa có Linh Đạn khi đáp ứng điều kiện tầm và LoS. Băng Hàn và biên lane vẫn theo luật Arena.
- Kiếm và Cung dùng cùng [vùng lan hẹp theo chiều dọc](../01-design/combat-and-character.md#target-propagation). Tia xuất phát từ đích chính tới từng secondary nhận hit, cùng giới hạn gameplay. Quái đánh xa dùng [tick sát thương do authority xử lý](../02-technical/gameplay-runtime.md#ranged-mob-authority). Trail và impact là hình đọc kết quả.

Kiểm tập trung trên Unity 6000.5.9f1/Linux, nền `2c1d4fe` cùng thay đổi Arena. 16/16 PlayMode qua ở job `ac545469db52473c82b37b46dd797784`, gồm nhịp cất cung, vùng lan có vách và chênh tầng, tuần tra/cú lao cắn của 134, Đao Vệ và hit tick đánh xa. Sau khi đổi sang Effect214, chạy lại đúng ca Linh Biến 1/1 ở job `2b0deed20145450181c32e76016c8eb7` và kiểm bốn frame khớp crop gốc. Ảnh Unity ở `artifacts/combat-arena/revision-12/`. Chưa chạy Dedicated.

## Revision 13 — động tác quái, g9 và Kiếm trên không

- Nấm và Trúc Giáp Thú nhún rồi húc, Sương Lang hạ thế rồi vồ. Quái đất dịch ngắn trong WalkRegion và kiểm trúng ở vị trí thực sau khi lao. Khi xuất đòn xa, đường đạn được dàn vào khoảng giữa lúc nhả và tick trúng. Impact50 hiện ở ngực người chơi nhận hit.
- Đạo Tặc và Đao Vệ dùng scale 0,63 và 0,55 để ngang chiều cao thân của Lực Sĩ (scale 0,80). Ba con dùng bốn frame của g9 trước impact. Gốc `x1/eff/g9.png` khớp bản trong JAR NSO. Atlas Đạo Tặc sắp cả thân và FX theo số pose để khớp nhịp vung.
- Kiếm S2 ghép kiếm 244 vào tay ở cả Stand và Fly, giữ các lưỡi lửa paint46. Khi thi triển trên không, hiệu ứng đi theo người đến lúc vung hoặc nhả tên rồi phát tại vị trí đó. Kiếm S3 thử hai nhịp vung bằng pose Fly của S1 vì paint64 thiếu Fly. Luật trên không này thuộc sân thử.

15/15 ca PlayMode liên quan qua trong Unity 6000.5.9f1/Linux, nền `2c1d4fe` và working tree, job `f22c016f82dc4480a83e83b0529a0a62`. Đã kiểm tiếp xúc thật/né khi nhảy, tick đạn, g9 và thứ tự pose Đạo Tặc, cả sáu chiêu trên không và quyền điều khiển trong action lock. Exporter skill giữ 74 fragment và cùng byte atlas. Import/compile qua và Console lượt render cuối có 0 lỗi. Ảnh các pha tại `artifacts/combat-arena/revision-13/`. Chưa thử Dedicated hoặc đo FPS.


## Revision 14 — tỷ lệ quái, cú húc và debug tầm

Đạo Tặc, Lực Sĩ và Đao Vệ cùng scale 0,8 tính từ sprite gốc. Vung gần và vung xa cùng dùng phần thân tách FX và cùng kích thước impact tại điểm trúng. Đòn xa phát g9 trong khoảng nhả đòn đến hit tick. Nấm, Trúc Giáp Thú và Sương Lang bỏ biến dạng sprite khi lấy đà, chuyển trọng tâm ngang nhẹ và lao tối đa 0,36u theo mặt đứng.

F3 có một nút **Debug tầm đánh · chiêu đang chọn**. Cung S1/S2/S3 có tầm mục tiêu chính lần lượt 5,8/5,6/6u. Kiếm vẽ vùng tầm cận chiến cắt ở chênh cao 1u. Chỉ hiện lý do ngoài tầm hoặc chắn ở quái đang chọn. Màu xanh/cam theo cùng kiểm tra vị trí, cao độ và LoS của chiêu.

14/14 ca PlayMode liên quan qua trong Unity 6000.5.9f1/Linux, nền `2c1d4fe` và thay đổi Arena, job `4f563c4226af4752b248f923304940a1`. Đã kiểm tỷ lệ ba quái, impact gần/xa, húc trúng và né húc bằng nhảy, biên tầm Kiếm/Cung, bắn qua tầng và đệm chiêu cùng tick. Unity import/compile qua, Console cuối có 0 lỗi. GUID/meta, link tài liệu và exporter Arena qua. Chưa đo FPS hoặc thử qua mạng.

## Revision 15–16 — nhịp sau đòn, tầm chiêu và DEV

Quái đất đang đứng sau xét lại đường tiến sau đòn xa. Nếu vẫn bị giữ chỗ, nó dịch lùi ngắn, giảm tốc ở cuối bước và giữ hướng nhìn vào người chơi. Cú dịch dùng nền và đường ngắm thực. Khi mở được lối, quái tiến vào cận chiến trong thời gian hồi hiện có. [Luồng runtime](../02-technical/gameplay-runtime.md#mob-capabilities-regions-and-crowd)

41/41 ca PlayMode liên quan qua bằng Unity `-batchmode -nographics -runTests -testPlatform PlayMode` trên 6000.5.9f1/Linux, nền `4869b9f` và thay đổi Arena. Đã kiểm quái sau ở cả hai phía, nhịp bắn tiếp và đổi sang cận chiến, sáu biên primary, bốn vùng lan, tường và sàn, auto/tiếp cận, đạn và damage nhập số. XML ở `artifacts/combat-arena/revision-16/verified.xml`. Chưa chốt cảm giác bằng chơi tay hoặc thử Dedicated.

## Revision 17 — bước áp sát ngắn và nhịp chờ của Ong

Arena ưu tiên bước ngắn nếu vị trí đích có thể đưa quái đất vào tầm cận. Ong giữ tọa độ khi đã vào vùng cắn, sau cú lao nó leo lên rồi lơ lửng chờ nhịp tiếp theo. Trong đoạn chờ, pose cánh vẫn chạy. F3 đọc điểm áp sát và lý do đánh xa từ quyết định của AI.

Ba ca tái hiện trên nền `bbc8d0d` cho thấy Ong đứng yên giữa các đòn và quái đất lùi thay vì bước 0,06u vào tầm cận ở cả hai phía. Bản sửa qua 18/18 ca PlayMode liên quan trong Unity 6000.5.9f1/Linux batch mode. XML ở `artifacts/combat-arena/revision-17/verified.xml`. Chưa chơi tay để chốt nhịp và đọc overlay.

## Revision 18 — Ong lơ lửng tại chỗ

Ong không vào Patrol khi đang trong recovery hold hoặc còn ở vùng cắn. Nó giữ X/Y và hướng bay, còn renderer chạy chu kỳ cánh. Khi mục tiêu rời vùng cắn, luồng Chase/Patrol/Return cũ vẫn được dùng.

17/17 ca PlayMode liên quan qua trên Unity 6000.5.9f1/Linux batch mode, gồm cắn–leo, giữ tọa độ, đổi pose cánh và nhịp đòn sau. XML ở `artifacts/combat-arena/revision-18/verified.xml`. Chưa đo FPS standalone hoặc thử Dedicated.

## Revision 19 — nghỉ ngắn rồi bay lại

Đối chiếu lại `nameDK` cho thấy type 4 có state bay chạy ngang/dọc, xen state nghỉ ngắn 10–19 tick rồi quay lại bay. Arena giữ Ong tại chỗ trong recovery 0,65s và khoảng nghỉ ngắn này, sau đó trả về lane bay trước đòn kế tiếp. F3 hiển thị thời gian còn lại trước khi bay lại.

Kiểm lại smoke bay và combat sau thay đổi, **3/3 ca PlayMode** qua trên Unity 6000.5.9f1/Linux. XML ở `artifacts/combat-arena/revision-19/smoke.xml`. Chưa đo FPS standalone hoặc thử Dedicated.

## Revision 20 — hướng bay, nhịp NPC và nước

Ong giữ hướng theo lane bay, chỉ quay theo người chơi khi bắt đầu cú cắn hoặc đòn xa. NPC trong sân dùng nhịp thở demo 0,9s với hai frame 0,3/0,6s. Tilemap nước nông và tile thác dùng animation speed 2× để sóng và dòng chảy đọc rõ hơn.

Kiểm chọn mục tiêu gồm **8/8** ca AUTO/EXPLICIT, click, Tab, ghim và metric `max(absDX, absDY)`. Kiểm bay, NPC gallery và nước qua nhóm liên quan. Chưa đo FPS standalone hoặc thử Dedicated.
