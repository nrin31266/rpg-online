# Đối chiếu nhịp, impact và đường nối NSO

Đọc2026-11-30 từ`research/NSO_Local_148_TB2.jar` bằng`javap -c -p nameDK nameCT nameAH`, cộng dump`nameBK/nameCS` và CFR0.152 cho`nameBK/nameDK/nameCT/nameDN/nameBS/nameGF/nameCL/nameGM/nameCP`. [Hash class](nso-source-hashes.json) giữ đúng nguồn; dump/decompile dài ở`artifacts/nso-arena-revision/` và`artifacts/nso-status-audit/`, `artifacts/nso-combat-revision4/` ngoài Git. Đây là JAR local sửa, không xác nhận client live Teamobi.

| Nguồn | Quan sát | Thích nghi vào demo |
| --- | --- | --- |
| `nameBK` dispatch nhiều target → `nameAH[]` | Mỗi target có impact/index riêng; không chỉ target đầu | Session gửi landed result vào presenter từng target. Evade không có impact; target chết do hit vẫn phát impact. Các indexAAA vẫn3 logical results, một clip/unique target cho readability |
| `nameBK` offsets1254–1502 trong nhánh đã dump | Khi có nhiều impact, lấy target đầu làm anchor, thu targets còn lại và gọi`nameCT.a` | Có đường nối primary→các actual landed targets; không query mục tiêu bằng đường vẽ |
| `nameCT` constructor, `a(nameBU,nameCP,int)`, `a()` | Không có PNG tia lan: nguồn vẽ các đoạn nguyên pixel, lõi`0xfcfcfd`, viền mặc định`0xaab7fc`, caller đổi theo phái (Kiếm`0xff0000`, Cung`0x0080ff`), hai bên±1px, bước10–24px, jitter−5…+4độ, nhánh ngắn5–14px | Một mesh tái dùng, đường pixel ở32px gốc/u; đổi hình mỗi80ms, hết400ms và bỏ đoạn đầu sau300ms. Gate hình absDX<100/absDY<50px; không gate damage. RNG cosmetic riêng, không tiêu Unity Random. Dùng nguyên bảng sin1024/angle nguyên nameDN và điểm trung gian đầu tiên tại/vượt distance−20, tránh bỏ kink ở đoạn ngắn. Hiện dần7segment/bước trình diễn60Hz. Không tuyên bố bit-exact RNG/render tick live |
| `nameDK.f` | Dummy nhánh giữframe0; Move gắn tick/state; idle không phải một vòng run thu nhỏ hay bob mọi con | Dummy đứng yên. Sói/Nấm/Trúc giữ idle một pose đã chọn. Atlas nhiều idle pose giữ500ms/sample; Ong160ms/sample. Đây là tuning theo feedback, không tuyên bố nguồn quy định500ms |
| `nameBK` pose/effect channels + `nameAH` impact clock | Pose, channel và impact có tuổi riêng; effect tail không phải action lock | Bỏ việc ép10–14 pose S3 vào0,4s. KiếmS3/CungS2/S3 lấy80ms/sample; chiêu khác40ms/sample. Impact mỗi target40ms/sample, bottom-center tại chân và fit0,6–1,15× theo thân; idle của actor nhả khi người chơi di chuyển sau lock |
| `nameBK.w()` và`void_l()` | AUTO giữ explicit còn hợp lệ, so khoảng cách bằng max(absDX,absDY); cycle theo vector cục bộ ổn định, không nearest-sort mỗi frame. NSO trộn NPC/item/enemy | Dùng metric max-axis trong envelope thực thi/approach đã có; giữ sticky và đời quái. Tab combat-only12u, nhóm cùng đường đi → cùng tầng → có sight → còn lại, group/slot ổn định. Click theo silhouette idle×scale+0,1u đệm, không lấy kích thước sprite làm hit range |

## Bỏng và Đóng Băng

Server`CMD.NPC_IS_FIRE=89/NPC_IS_ICE=90`, gửi ID+boolean qua`MapService`; client dispatch tới`nameDK.c/d`. `nameDK` vẽ băng bằng **Small290**, anchor33 (bottom-center) ở chân; Bỏng dùng **Small1013–1016**, anchor3 (center). Không dùng blue-lock1082/1084 hoặc stars998–1000 thay thế.

[Manifest status](status/manifest.json) giữ hash và đường dẫn đúng`Data/Img/Small/3/`; năm PNG import nguyên bản tại PPU96/Point, không mip/compression. Ảnh nguồn giữ nguyên pixel; game fit băng0,8–2,4× theo width95%/height80% thân và lửa1–1,8× theo height35%/maxframe36px. Lửa chạy40ms/frame theo16tick: bốn frame lần lượt ở trái3/4thân, phảiđỉnh, tráichân, phải1/4thân. Width/height silhouette idle trong`status/bounds.json` là fitting theo bộ artwork đang dùng, không tự nhận chính là metadata body NSO. Freeze giữ pose thân hiện tại, thaw/death/reset/Return xóa theo timer session. Boss chỉ Slow nên không vẽ đóng băng. Không thêm lửa/băng giả bằng tint.

Flags đồ họa NSO không quyết định chance/duration/damage Huyền Lộ. [Combat owner](../../../docs/01-design/combat-and-character.md) vẫn quyết định Bỏng/Freeze/Slow và immunity. Client chỉ đọc status đã nhận; authoritative cast/HitMoment/MP/CD không nằm trong animation/VFX.

Idle combat: hết pose skill trở lại locomotion/idle; không rơi vào nhánh basic sword attack trong phần lock còn dư của skill Cung. Chọn icon khác phái và MP vô hạn là DEV demo, không phải luật production chuyển phái hoặc hồi MP.

HitMoment/CD/MP/action lock vẫn do [Combat owner](../../../docs/01-design/combat-and-character.md) quyết định. Vì vậy gameplay có thể resolve trước visual tail, không trì hoãn damage chờ hình và không nói đây là NSO tick parity. Ba trail Tam Tinh dùng target snapshots riêng, một lần nhả dây; không ba cast liên tiếp.

Lớp vẽ demo: background−100 → ground/bridge0 → landmarks10 → Linh aura60 → NPC70 → mob80 → source channel0 tại90/splash95 → player group100 (weapon/body/head/front giữ thứ tự nội bộ) → source channels1/2 tại180 → projectile/impact200 → link210 → rope foreground300 → HUD. World effect của player có SortingGroup thoát groupactor, tránh effect bị kẹp sau quái do số order chỉ có ý nghĩa trong group.

Địa hình dùng đúng tile Grass_Left/Right và Earth_Left/Right khi biên cột cao hơn cột bên cạnh. Sàn one-way duy nhất là cầu có Bridge_Deck và Bridge_Railing giữa hai bờ; không rải deck thành bậc lơ lửng.

## Chế độ tự đánh và sửa thao tác2026-11-30

`nameCP.H/I` là nhãn Tự đánh/Đứng yên; `nameBK` vẽ nhãn theo `nameBS.var_boolean_m`. Nhánh `nameBS`1960–1987 hủy standing khi có phím hướng và cho bật/tắt bằng nút đánh; `nameGM/nameCL` lưu map/zone/anchor và chạy vòng auto qua `nameGF`. Đây là hai nhánh quan sát riêng trong JAR sửa, không khẳng định mọi client NSO có cùng menu hoặc timing.

Arena thêm opt-in Tại chỗ/Tiếp cận ở input adapter, lặp intent qua session cũ, không copy bot đổi khu/nhặt đồ/dùng bình/tự hồi sinh/path đa tầng của JAR. MP/CD/lock/range/LoS và life validation giữ nguyên; timeout/move/focus loss/reset dừng. Mặc định đánh tay và giữE không repeat. [Combat](../../../docs/01-design/combat-and-character.md) sở hữu semantics và tăng chance Freeze, không lấy chance NSO thay balance game.

Kiếm C1 đã loại con thứ3 cách2,5u khi đánh mép cụm; sân dùng C2 đã có trong owner (3×2,2u), cap/power giữ. Mỗi landed secondary còn sống roll status riêng. Cung S2/S3 thiếu Fly trong paint61/67 nên trước đây bị từ chối; gameplay nay cho bắn trên không theo yêu cầu, dùng pose Fly paint17 đã fit, VFX/projectile61/67 giữ đúng nguồn. Không tạo hoặc nhận vơ có Fly61/67 gốc. Tên phát tại tâm bow fit, aim vào giữa silhouette và bỏ độ cong thêm của demo; logical center/range không đổi.

Bù Nhìn chết theo motion normal là sửa có chủ ý của chủ dự án, khác nhánh Dummy giữframe của NSO: Hit raster + bounce/fall, không pose nằm riêng; HP/respawn/identity/Linh rule giữ nguyên.

Đã đọc lại `nameAH` và `nameBK`2210–2239: impact vẽ Small tại chân bằng anchor33, tăng frame mỗi lượt vẽ. Bản80ms/center-offset cũ làm impact sống lâu che tia. Demo nay40ms/frame, bottom-center và fit có giới hạn0,6–1,15×, giữ PNG và source clip đúng skill. Skill pose/tail vẫn có clock riêng; không đổi HitMoment để chờ hình.

## Revision5 — ảnh nguồn, khóa action và sân mở rộng

Nguồn trong`research/`: client`NSO_Local_148_TB2.jar`, server`SRC NSOACE FIX/src/main/java/com/nsoz/model/Char.java` và`map/zones/Zone.java`, ảnh`Data/Img/Small`/`Map`. `nameBS`2633 chặn nhánh input khi`var_nameEV_a` đang chạy; `nameBK.b/r` giữ pose-channel state rồi nhả khi hết sequence, khác cooldown ở`nameER`. Server`Char.attackMonster` kiểm cooldown/MP/mục tiêu/secondary; `Zone.move` kiểm trạng thái isDontMove và dịch chuyển, không có bằng chứng duration action-lock riêng bằng số của Huyền Lộ. Không copy lỗi stampCD trước validation của source hoặc ngưỡng chống teleport lỏng làm hợp đồng online. Sân dùng common action clock của game, authority vẫn sở hữu hit/cost.

**Bỏng alpha đã xác nhận sai ở bộ density3:** Small1013/1014 có nền kem đục,1015 có nền hồng đục. Cùng ID density1 khớp RGBA (chuẩn hóa RGB ở alpha0) với crop chính xác trong JAR`x1/img/Big2.png`:1013(75,36),1014(75,25),1015(179,110),1016(131,137). Export density1 lên3× nearest, không xóa màu sáng theo heuristic. [Manifest](status/manifest.json) giữ source/output hashes, density/scale, tọa độatlas và hash bản density3 bị loại. Small290 và ornament1082/1084 vẫn dùng density3 nguyên bản. Freeze fit nay width70%/height50%, clamp0,6–1,6× để nhỏ hơn bản trước. Lửa giữ chu kỳ/corners nguồn và scale đọc hình của game.

Đường nguồn nameCT±5độ quá ít bend khi các slot sân chỉ cách1,25u; revision5 dùng bước10–15px và lệch vuông góc xen kẽ4–7px, giữ native pixel/lõi/viền/nhánh/reveal/lifetime. Đây là tuning readability có chủ ý theo feedback, không tuyên bố geometry y hệt NSO live.

CungS2 từng vẽ cùng sprite nổ ở source channel1 trên đầu bow và target impact: lọc các source-channel fragments trùng clip impact của skill khỏi caster cho cả sáu skill. Caster giữ charge/aura riêng; actual landed targets sở hữu nổ. Các source channel còn lại dùng accepted world origin/facing, không bám/mirror theo locomotion sau lock. Không đổi hit clock theo arrival.

Linh có HPbar140×11 thay100×8, thêm ornament1082/1084 ở chân, scale0,35/alpha0,4 với vòng aura cũ; chỉ cosmetic trên validLinh, không áp lên Dummy/Boss, không biến blue-lock NSO thành status mới của game.

Bố cục revision5 cũ225u/27slots/14checkpoints dùng lại atlasmap1 đã import, các Tile mới là sprite subassets trỏ cùng texture, không nhập PNG trùng. [Layout source](layout-source.json) ghi kit và map58 đối chiếu. Võ đường ghép lại mái/cột/diềm/cửa,2quái trên mái;2sàn cao có kết cấu;2đáyhồ và1trêncầu;3bậcđất đặc (4,5/6/7,5u); Boss141 duy nhất ở208–223u. Không sinh ảnhAI, không sao nguyên ma trận58 thành map mới, không dùng nhiều tầng làm lý do cho autojump.

So sánh6skill bằng GameView đã bắt thêm channel2 tinh thể của TamTinh: chuyển toàn bộ sequence crystal(50/51/52/53 trong catalog fragment) làm prefix impact trên actual landed target, tiếp theo explosion của nguồn; caster không còn cụm băng lớn ở đầu bow. Không tạo hit/status từ sequence này. Mỗi lần capture reset encounter để Bỏng từKiếm không lẫn vào ảnhCung.

## Revision6 — map gọn, cầu kín sông và dây treo

Theo feedback mới, thay bố cục225u bằng126u, giữ27slot/14checkpoints; nhà gỗ mộc dùng kit1(63/66/68/69/93–99), bỏ toàn bộ tường đỏ/cửa kính màu/đèn chữ. Nhà/mái dùng chung chiều ngang bãi2, sàn treo ở trên bãi3. Đất đặc tạo ba thềm sát bờ sông, không làm dải đất nổi one-way. Boss141 một con ở111,5–125,5u, ngoài dốc đất và không đổi hình.

Đã mở map30 Suối Akagi: atlas2 tile7 là ván mỏng,24 lan can,53 dây leo thành cặp treo lên trên (layout source row8 deck18–27, row7 railing, vines19/20/25/26). Map32 Làng Chài dùng55 làm trụ gỗ,58 vách ván. Sân chỉ mượn7/24/53/55, tái dùng atlas2 của Majo đã import; không phục hồi map demo Majo. Cầu sông sân chạy hết78–93u, cùng cao độ3,75u ở hai bờ, nước2,625u và đáy1,5u. Dây53 crop theo alpha bounds20px/inset1px trên dưới, fit chiều cao72px để tránh sampling vệt tile54 ở đường nối; PNG nguồn giữ nguyên.

Regression tăng cường support phải có normal hướng lên và đúngY, phát hiện mépBoss lấn dốc và vùng thường lấn cầu thang; đã dời WalkRegion. Ca chạy thực qua cầu hai chiều kiểm cao độ liên tục, không dùng ảnh thay kiểm collision. Script reload có cache recovery/rebind, không sinh trùng effect children; trạng thái session probe reset khi mất NonSerialized stats.

## Revision7 —058 nhiều mặt đứng, nhịp skill và bay134

Đọc `TileMap.loadMap` tileId1: T_TOP theo tileIDs, T_LEFT37/38/61, T_RIGHT36/39/61; không suy mặt đất bằng maxHeight của mỗi cột. SQL map58 có60spawn, ví dụX156 vớiY96 và264 (mái/nền nhà), X972 vớiY144/312, nên cùngX phải có nhiều mặt đứng độc lập. `map058.py` giữ source63×14/hash, Editor ghépX30–77,25u, bỏ biên đóng map và mở/nối lối trái/phải. House geometry theo nguồn; sửa màu/vật liệu gỗ/cửa nan theo chỉ đạo trước. Một PNGwaterfall từ portable archive được import một lần; tile atlas1/2 tiếp tục reuse texture đã nhập. Ngoại lệ top-through của source chỉ áp section058 local theo yêu cầu, không sửa production terrain target.

`nameBK`2064–2205 khởi tạo channel và tăng pose/sample khi paint, tạo một `nameCS` tại arrowId; r()1540–1570 xóa attached channels khi pose kết thúc, impact có lifecycle riêng. Bộ lọc sprite trùng impact trênmọi skill đã xóa nhầm vòng/sweep của SwordS2; nay chỉ chuyển channels1/2 củaBowS2 xuống target. Fit source event order vào game prep→release→hit: S3startup4sample xong trước80ms; bow3muzzle/nativeframe8 trước arrow/nativeframe10, release+0,12s rồihit+0,18s. Sauhit giữ40ms/sample, S3 60ms; không thay authority hit/MP/lock theo animation. BowS2 chỉ một tên tới primary; ba logicalindicesABC/ABA/AAA giữ nguyên, từng unique victim impact/chain sau landed, không thêm fan-out projectile.

134 metadata type4/typeFly0. `nameDK.f`286–319 bay ngang theo hướng, đi dọc ở tick%10>2, đảo khiY vượt home+24 hoặc dưới home-(20+tick%10) nativepx; wingpose tick%4 là1,1,0,0. Trong state 2 của quái type4, cánh vẫn chạy theo tick và client chuyển về state bay sau tối đa ba lần update. Khoảng nghỉ 40 tick có ở state 4 riêng. Return dịch cả X/Y về gốc. Probe dùng logical flight position, neo homeY+0,9u, flutter trong+0,15..+1,65u, tiếp cận trong box cao3u; reuse game movement speed/attack timing. Đây là thích nghi scale/bounds của Huyền Lộ, không copy server NSO hoặc tuyên bố bit-exact.

KiếmS3 range1,7u theo yêu cầu mới, secondarySword≤3,5u từ origin. Cung full6,5u circle hai phía; LoS bỏ qua mặt one-way nhưng giữ solid walls. Debug vùng dùng chính query đó, không có range visualization khác gameplay.

Chuỗi capture thật còn lộ FrameIndex của pose cũ bị giữ tới Sample đầu của cast sau. Sample nay ghi nhận đúng index ngay trước lấy pose/draw; regression phát nhiều skill liên tiếp và kiểm cast mới bắt đầu0. Forest/waterfall phía trên source row0 được nối thêm cho camera Arena cao hơn, bỏ mảnh cây bị tường biên cũ cắt; physics/source top rows giữ nguyên.


## Revision8 — phân lớp nước, ghim quái và nhịp tên

So map005/027/030/032/058/135. `nameDQ` dùng lượt terrain để lấp dưới ô nước nếu ô trên mang `T_SOLIDGROUND`, sau đó phủ sóng ở lượt foreground. Atlas1 dùng22, atlas2 có nhánh nối thân trụ55. Arena tách nền đất chìm, sóng nông trong, thể tích làm chậm và đáy có support. Hồ cầu và hai khe thác dùng thân nước đậm cùng trigger về bờ. Một hàng đá atlas2 tile127 ở mép dưới nối map, nhà giữ tỷ lệ058 với cột gỗ atlas1/55 và đèn tròn atlas2/93. Cụm trúc và tán cây được tách, sàn treo chuyển qua bờ đông. Xem [cách dựng và cờ địa hình](../../../docs/04-production/nso-layered-map-research.md).

`nameCS.a()` dùng delta native px còn lại, accumulator và dịch bit3/4. Mũi tên chậm dần trước khi chạm vùng target, có thời hạn10 tick và chỉ một arrow cho primary. Arena chụp số tick bay từ khoảng cách tại lúc cast, dùng delta tuyệt đối để hướng lên/xuống và trái/phải có cùng luật. Chọn cadence30Hz, 3–7 tick S1/S2 và3–8 S3 để hết trước common lock. Client nội suy mượt theo đường cong giảm tốc. Phần này là tuning theo source, các hệ số và giới hạn được chọn cho Arena. Session kiểm đích, chạy hit tới hạn trước cast đã đệm trong cùng tick.

`nameBK` giữ con đang chọn nếu còn hợp lệ trong vùng và dò con mới theo max(absDX,absDY). `nameGF` dùng state automation riêng, có kiểm tầm trước gửi đánh. Arena giữ ba mode đã có và dùng cùng intent, MP, CD, lock. T là đứng đánh, Shift+T là tiếp cận ngang giới hạn. Click và Tab đặt ghim theo đúng đời quái, click lại trả về tự chọn. Mất đích ghim dừng auto, mục tiêu tự chọn có thể đổi nếu mode hiện tại không dùng được nó. Đây là hành vi Arena dựa trên source và yêu cầu test, toàn bộ luồng automation của JAR rộng hơn.

## Revision 11 — cây 058 và chuyển mục tiêu

Ma trận 058 dùng ô 40–52 để ghép chân, thân và nhiều tán liên tiếp theo hàng. Arena vẽ lại các ô gốc ở lớp nền và khép tán bị cắt ở hàng trên bằng ô 49/51/52. Cột nước phía đông đọc đúng cột 50–51 rồi kéo tới mép trên của khung. Sàn 030 Suối Akagi có dây đi lên ngoài khung. Khôi phục kiểu treo đó trên cả ba sàn. Cầu theo trụ gỗ 032 Làng Chài, mặt cầu và hai bờ ở cùng cao độ.

Trong `nameBK` vùng chọn lại quái (decompile gần dòng 6670), client kiểm trạng thái và cửa sổ theo vị trí. Nếu đích còn trong cửa sổ thì giữ. Khi mất đích, lấy khoảng cách max của hai trục để chọn con mới. Arena dùng luật này cho AUTO với vùng tìm của từng chiêu và tiếp cận hợp lệ. EXPLICIT do người chơi chọn có vùng giữ riêng, xem [CombatFocus](../../../docs/01-design/combat-and-character.md#focus-input).

## Revision 12 — cất cung, quái bay 134 và sát thương xa

`nameBK.r` kiểm pose và trạng thái mũi tên trước khi xóa action, sau đó về locomotion. Các paint 17/61/67 dùng pose nhả dây 17 và có số frame theo đà khác nhau. Arena giữ frame còn cầm cung ít nhất 100ms sau hit, rồi dùng socket cung cất trong một mẫu ngắn khi đứng yên. Khi có input chạy, quyền locomotion trở lại theo action lock hiện hành. Visual này không dời mốc hit hay cooldown.

`monster` 134 trong SQL có type4, rangeMove33px, speed2, typeFly0. `nameDK.f` dùng bước ngang mỗi tick và bước dọc khi tick%10>2, với một nhịp cánh 1/1/0/0. Arena đưa các bước patrol về 30Hz, chia lane theo slot và chặn vào vách vật lý. `nameDK` có nhánh xê dịch khi trúng cho một số template. Mẫu 134 của Huyền Lộ ưu tiên giữ đường bay, không nhận recoil. Độ cao home, tiếp cận Kiếm, đóng băng và leash theo luật Huyền Lộ.

`Mob.update` của server mẫu nhận type4 theo khoảng cách 2D và phát đòn theo chu kỳ. `Mob.attack` và `MapService.npcAttackPlayer` giải quyết HP/MP server-side rồi gửi kết quả. Arena dùng một hit tick theo profile cho quái dùng Linh Đạn lẫn quái có impact đích. Khi đến tick, authority kiểm tầm và LoS. Vòng lặp vẽ trail homing không áp damage. [Hướng Dedicated](../../../docs/02-technical/gameplay-runtime.md#ranged-mob-authority).

### Quái đất đổi vị trí sau đòn

Server mẫu `Mob.update` dò quái đất theo cùng Y và khoảng X, lưu người chơi đã bắt được rồi đến `attackDelay` mới gọi `attack()`. `MapService.npcAttackPlayer` gửi ID quái, ID người bị đánh và HP/MP. Phần di chuyển đọc ở client `nameDK.a()` state 3: có nhánh áp sát trong đòn tùy template và cờ, sau đó lùi dần về tọa độ gốc rồi vào state 2. State 2 nghỉ ngắn và chuyển state 5. `nameDK.f()` cho type 1–3 bước ngang và đảo hướng trong đoạn quanh điểm sinh. Arena chuyển nhịp hồi thế và đi tiếp thành bước có kiểm nền, khoảng trống và LoS trong authority. [Luồng AI Arena](../../../docs/02-technical/gameplay-runtime.md#mob-capabilities-regions-and-crowd).
