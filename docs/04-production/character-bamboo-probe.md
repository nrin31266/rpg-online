# Sân thử nhân vật — rừng trúc

**Sân combat mới2026-11-30:** [Combat Arena](combat-arena-probe.md) là map demo duy nhất: skill gameplay qua E, normal1–4, Dummy3+2, Linh Biến hợp lệLv8+, một Boss141 cố định và đủ7 NPC. Bamboo/Majo và các ca kiểm phụ thuộc đã xóa theo yêu cầu; các mục bên dưới chỉ là record lịch sử, không phải hướng dẫn chạy hiện hành.

**Thử hình skill — 2026-11-30:** bảy mẫu đã chọn có bảng icon dưới màn hình trong cả Bamboo/Majo: chọn đòn rồi **R / Thử hình**. Đổi hướng/đầu/bộ bằng điều khiển sẵn có; giữ input di chuyển/nhảy để soi trong world. Đây là rehearsal100ms/sample khớp GIF NSO đã chọn và bù nhìn mẫu, không gây damage/MP/status; CD thử lấy rank tối đa của SQL NSO local (0,30–0,50s), cho phép ra lại khi CD sẵn sàng; **E** vẫn chỉ combat cơ bản. Chỉ paint0/1/46/17 có Fly nguồn; các mẫu còn lại yêu cầu đứng đất. [Nguồn, cách import và giới hạn](../../art/non-map/skills/probe/README.md). Không thay delivery state của hệ skill production.

Task 1–4 và sân quái Majo, ngày 2026-11-12.

**Hiện hành:** rừng trúc dùng test di chuyển; quái/combat chuyển sang [Majo](#majo-combat-probe). Các mục Task1–4 bên dưới giữ baseline và lịch sử đối chiếu; tọa độ bãi quái cũ không còn là scene hiện hành. Đây là mẫu kiểm hình thuộc Pha R; trạng thái triển khai chung theo [roadmap](roadmap.md#target-current-deferred).

## Mở và tự kiểm

1. Mở [CharacterBamboo.unity](../../apps/client-unity/Assets/Probes/CharacterBamboo/CharacterBamboo.unity), chuyển sang Game View, chọn tỷ lệ 16:9 rồi bấm Play. Scene dùng camera orthographic; kích thước 1728×972 cho phép soi đúng một pixel nguồn trên một pixel render. Game View thu nhỏ cửa sổ vẫn có thể làm hình trông khác bản render native.
2. Xem bốn cặp có nhãn **KIẾM phải / trái, CUNG phải / trái**; trong mỗi cặp **HVL bên trái, NSO bên phải**. Hiện chỉ có Idle: P00 giữ 0,5 giây, P01 giữ 1 giây rồi lặp. Huyền Lộ giữ chân, đầu và vũ khí cùng hạ 1 px theo cổ ở P01; bộ trắng NSO giữ chân nhưng nâng upper/đầu/vũ khí3px. Hai bên dùng cùng clock review để soi chênh lệch, không phải clock combat hay đo tick NSO chạy thật.
3. So cổ, tóc/áo, pixel giày và vũ khí đeo ở cả hai hướng. Dùng Pause/Step trên thanh công cụ Unity để soi frame; có thể chọn actor trong `IdleComparisons` để xem từng renderer trong `VisualRoot`.
4. Muốn soi gần: trong Play Mode chọn `Main Camera`, giảm Orthographic Size từ 5,0625 xuống khoảng 2 và chỉnh Position X/Y tới actor cần xem. Thay đổi khi Play sẽ mất sau Stop. Không scale riêng thân/đầu để sửa cảm giác to nhỏ.
5. Stop rồi Play lại: các mẫu phải trở lại đúng vị trí, hướng và thứ tự lớp. Khi cần phản hồi, ghi rõ kiếm/cung, trái/phải, P00/P01 và gửi ảnh Game View ở tỷ lệ đang dùng.

Phòng này giữ riêng comparison Idle. Sân chạy Task 2 và hai mẫu quái NSO Task 3 ở mục bên dưới.

## Thành phần bàn giao

- [Prefab kiếm](../../apps/client-unity/Assets/Probes/CharacterBamboo/Prefabs/VoPhucH01_SwordIdle.prefab) và [prefab cung](../../apps/client-unity/Assets/Probes/CharacterBamboo/Prefabs/VoPhucH01_BowIdle.prefab), mỗi prefab có một Animator/clip Idle chung cho thân, đầu và vị trí vũ khí. Chưa có script gameplay.
- Root actor giữ scale 1. Chỉ `VisualRoot` mirror X khi nhìn trái; nhãn và phần physics tương lai nằm ngoài nhánh mirror. Thứ tự hiện hành: WeaponBack → Body → Head trong SortingGroup. Hai pose Idle không cần mảnh tay trước; tay/action weapon sẽ được thêm theo metadata khi tới task đánh.
- Body full-body Võ Phục revision8, H01 Idle revision10 và kiếm/cung đeo dùng nguyên PNG đã chọn. Đây chưa phải bộ Upper/Lower tách để thay áo/quần.
- Hai prefab `NSOHead23_SwordIdle` / `NSOHead23_BowIdle` trong cùng folder Prefabs là bộ trắng NSO upper1/lower0/head23, ghép từ mảnh nguồn nguyên pixel. Root/PPU/camera giống HVL; source NSO có đáy hình thấp hơn root3px nên giữ nguyên để bạn đối chiếu, không ép khớp mốc đế bằng bbox. Chênh lệch kích thước hoặc nhịp thở là dữ liệu quan sát, chưa tự kết luận là lỗi.
- `MapRoot_BambooProbe`: Grid 0,75 u/ô; `BackgroundDecor`, `GroundSolid`, `BridgeOneWay`. Terrain là Tile assets sửa được bằng Tile Palette; [BambooPalette](../../apps/client-unity/Assets/GameArt/Environment/Bamboo/BambooPalette.prefab) có các tile đã chọn. Không dùng ảnh chụp toàn map làm sàn.
- Map chỉ lấy cột 42–65, hàng 0–15 của Rừng trúc Utra; không phải layout production Trúc Ảnh Lâm. Đất/bậc dùng composite collider; cầu dây có BoxCollider2D mỏng và PlatformEffector2D một chiều. Cây/đèn/đá nhỏ là decor không collision. Đây là phân lớp tác giả chọn cho sân thử, không nhập luật collision của NSO.
- Tất cả sprite PPU96, Bottom-Center, Point, Compression None, no mipmaps, Full Rect, không Read/Write. Atlas tre cao 8640 px dùng max-size16384 để không bị thu nhỏ; cần thiết bị hỗ trợ texture cao ít nhất8640 px cho mẫu này. Chưa chốt cách đóng gói terrain production.

## Đối chiếu nguồn

Đọc [Võ Phục và công thức ráp](../../art/characters/player/vo-phuc/README.md#công-thức-ráp), [metadata pose](../../art/characters/player/vo-phuc/atlas.json), [head anchors](../../art/characters/player/head-anchors.json) và [nguồn map](../../art-source/references/nso/maps/README.md). Contract đích vẫn theo [Art](../03-art/art-and-visual-production.md#art-integration) và [Runtime](../02-technical/gameplay-runtime.md#art-contract); tick/đòn/collider NSO không trở thành gameplay Huyền Lộ.

Nguồn và hash các PNG import nằm tại [player source](../../apps/client-unity/Assets/GameArt/Characters/Player/source.md), [NSO reference source](../../apps/client-unity/Assets/GameArt/Characters/NSOReference/source.md) và [bamboo source](../../apps/client-unity/Assets/GameArt/Environment/Bamboo/source.md). Giữ `.meta` khi chỉnh/move; không nhập thêm bản sao cùng output để sửa preview.

## Bằng chứng Task 1

Môi trường, kết quả và giới hạn nằm tại [record kiểm Task1](playtest-and-balance.md#bamboo-task1-evidence). Ảnh/log kiểm nằm ngoài Git tại `artifacts/character-bamboo/`. Các ca cần người chơi review tiếp: độ đọc ở cửa sổ thật, cảm nhận tỷ lệ, contrast với tre và lỗi hình mới phát hiện khi tự soi.


## Task 2 — full map, movement và DEV

Mở `CharacterBambooMovement.unity` (đã bỏ khỏi workspace), Game View 16:9 rồi Play. Đây là full map NSO05 **Rừng trúc Utra**,80×16 ô,60×12u; camera có khoảng trống phía trên tới14u để thấy cú nhảy ở tầng cao. Scene Task1/crop vẫn giữ riêng để đối chiếu HVL–NSO Idle.

| Phím | Thao tác sân thử |
| --- | --- |
| ← / → | Tăng/giảm tốc ngang; dừng giữ hướng vừa đi |
| ↑ | Tap: Stage1; giữ qua0,20s hoặc nhấn lần hai khi vẫn lên rõ: một Stage2 extension của cùng cú nhảy |
| ↓ | DropThrough trên cầu; nền đất no-op; Jump+Drop cùng tick trên cầu ưu tiên Drop |
| F1 / nút DEV góc phải | Mở/đóng công cụ; Esc đóng; vẫn điều khiển nhân vật khi bảng mở |
| F2 | Đổi kiếm/cung đeo; không restart phase |
| F5 | Về điểm đầu, reset jump/drop và camera |

**DEV** dùng5 tab ghim phía trên: **Chung** (tốc ngang1/1,5/2/3×, combat/AI/bất tử, hồi sinh tại chỗ, reset), **Ngoại hình** (đầu/bộ/kiếm/cung), **Map** (collider/toàn cảnh/checkpoints), **Quái** (soi pose), **Thông số**. Ngoại hình vẫn là full-body set thử. Hồi sinh tại chỗ đặt player lên support dưới cùng X, hồi HP/hủy action cũ và giữ HP quái. Reset tất cả trả Võ Phục/H01/kiếm/tốc1,5×, combat/AI bật, bất tử/collider/toàn cảnh tắt. Chuyển map giữ đầu/bộ/vũ khí/tốc, bất tử, AI/combat, collider, tab và trạng thái mở DEV; overview không giữ vì bounds khác. Chỉ RAM trong lượt Play, không progression/local save. Checkpoints/nhãn/bounds là scene data. Bảng nonmodal: thao tác world bên ngoài vẫn dùng được, click trong bảng không xuyên xuống world.

**Ngoại lệ tạm do nhóm trưởng duyệt2026-11-12:** collision sân thử này theo NSO: `T_TOP` là mặt ngang cho xuyên lên, `T_LEFT/T_RIGHT` là mặt vách theo hướng, `T_BRIDGE` cho DropThrough. Không đóng collider kín theo alpha hoặc coi toàn bộ hình đất là solid volume. `T_SOLIDGROUND` của nguồn còn phục vụ vẽ đất dưới nước, không đồng nghĩa Unity BoxCollider kín. Lớp collider dùng quy ước debug theo chức năng, độc lập màu nền map: vàng cho nền (kể cả mặt đỡ trong nước), cyan cho cầu, magenta cho vách; nét đục0,0625u, dày gấp4 bản đầu. Hồ có mặt đỡ thấp hơn mặt ô0,375u (12px gốc) và tốc ngang0,5× chỉ khi đứng trong nước; nhảy lên/đứng trên cầu không chậm. Mẫu full map/NSO này là ngoại lệ probe được ghi tại [terrain owner](../02-technical/gameplay-runtime.md#bamboo-nso-reference-collision), không nghiệm thu terrain production.

Map dùng đúng ma trận/atlas gốc, thêm các tile của phần ngoài crop và nước hai phase; nhà/cây/đèn không tự sinh collider.248 segment native BoxCollider2D+PlatformEffector2D tái hiện các cờ mặt, không chép collision engine Java vào Client. Kiểm chứng về tương tác gốc giới hạn ở source local Java1.4.8/server đi kèm; chưa so với client NSO chạy thật hoặc PC2.1.9. Body BoxCollider2D đáy phẳng Unity0,65×1,35u vẫn là tuning probe, không cam kết mô phỏng từng pixel NSO.

**Tuyến tự test:** từ cổng trái đi qua bậc xuống hồ → tới chân bậc dưới cầu → giữ ↑/nhấn lần hai để lên tầng giữa rồi lên cầu → ↓ xuống tầng giữa → sang nhà bên phải. DEV có điểm dịch chuyển để thử lặp một đoạn; không tính teleport thành traversal pass. Thử hai hướng và cả12 tổ hợp đầu/bộ ở cửa sổ Game View thật. Bật collider để phân biệt mái/đồ trang trí và mặt đứng; nhìn cả chân lẫn thân khi xuyên lên.

Baseline tuning nằm trong `BambooProbeMotor` trên player: tốc cơ sở4,5u/s, mặc định DEV1,5× =6,75u/s; ground/air acceleration125 và deceleration150u/s², launch10u/s, gravity24u/s² đều qua đỉnh nhảy, terminal18u/s, hold0,20s, extension thêm khoảng1,2u độ cao với năng lượng chia trong60ms, đóng window khi vy≤1,25u/s, coyote0,10s, buffer0,12s, restore Drop tối đa0,75s. Các số này TUNABLE; chưa chốt feel. Run giữ80ms/pose P02–P06; Idle500/1000ms; Jump P07 và Fall P12 reuse các logical samples, không thêm sample Stage2. Một clock/presenter cho body/head/front/carry; đổi bộ/đầu giữ phase và root/PPU96.

**Sửa feel ngày2026-11-12:** đáy collider phẳng thay capsule để không trườn xuống khi còn phần chân trên mép. Extension dùng `sqrt(vy²+2×gravity×extensionHeight)` một lần, nên nhấn lần hai sớm/muộn và giữ thêm gần cùng độ cao; press lúc ascending không xếp hàng thành một Stage1 khác. Press trước landing khi đang rơi vẫn có buffer. Đầu Võ Phục lấy correction X revision9 ở Art; không làm trễ clock riêng cho đầu.

Camera Cinemachine3.1.7 theo authority root được nội suy, cập nhật LateUpdate; lens5,625u cho vùng nhìn20×11,25u ở16:9, thay vùng12u trước đó theo hướng thử15/20u trong Art. Không scale lại outfit, tile hoặc physics. Confiner60×14u; bỏ lớp hãm sát biên riêng của confiner, composer vẫn damping0,65. TargetOffset Y0,8u, ScreenPosition Y−0,1, vertical dead zone0,26; tắt velocity lookahead. `BambooProbeCamera` đặt target ngang về phía facing bằng1/6 chiều rộng viewport và để composer lia dần; dừng chạy giữ hướng nhìn, không kéo target theo vận tốc vừa đổi dấu. Các tham số vẫn PROBE.

**Đối chiếu NSO cho lượt chỉnh camera/chạy ngày2026-11-12:** `nameBK.e()` đặt target camera từ vị trí actor, `nameBS.c=width/2`, `g=width/6`, `d=2×height/3`; `nameBS.b()` dịch khoảng1/4 sai lệch mỗi update thông thường rồi clamp theo map. Vì vậy dùng facing offset và một lớp damping, không dự đoán vận tốc rồi hãm thêm ở biên. Nhánh Run đặt vận tốc từ input, Jump/Fall cập nhật dọc với bước gravity đều; bản Unity tăng độ đáp ứng ngang và bỏ multiplier rơi1,35 trước đó. Đây là thích nghi cơ chế nguồn với fixed Physics2D/interpolation, không chép tick/số pixel Java hoặc thay luật two-stage Huyền Lộ. Soft-zone Y vẫn giữ hướng camera đã duyệt để cú nhảy thấp không bob. Chưa so NSO client chạy thật.

Thông số ráp lấy từ `art/characters/player/<set>/atlas.json`, `demo/placements.json` và head anchors, theo công thức ở phần đối chiếu nguồn; không lấy từ camera zoom. Input dùng map `BambooProbe` thêm vào asset Input System hiện có; template Player/UI giữ nguyên. Input chỉ gửi intent cho local motor; presentation không điều khiển gravity/collision. Task2 tự nó chưa có combat; phần combat local bổ sung ở [Task4](#bamboo-task4). Chưa có transport/Dedicated hoặc authoritative persistence.

Bằng chứng và giới hạn cập nhật tại [record Task2](playtest-and-balance.md#bamboo-task2-evidence). Sân chạy, catalog và script chỉ nằm trong `Assets/Probes/CharacterBamboo`; không công bố thành production movement từ kết quả này.

## Task 3 — hai mẫu quái NSO trong map

Phần này mô tả baseline visual Task3. Hiện tại scene mặc định bật [combat Task4](#bamboo-task4); tắt chiến đấu trong DEV để soi lại mẫu pose.

Theo yêu cầu nhóm trưởng2026-11-12, lượt Task3 này đổi mẫu dự kiến Nấm Yêu thành **178 Sói xanh** và **222 Đầu lĩnh đạo tặc**. Số178/222 là ID nguồn, tương ứng5/15 pose; không phải178/222 frame. Đây là probe hình trong scene movement, chưa có AI/combat/damage/loot hoặc gameplay MobDefinition.

Hai prefab `NSO178_MobPreview` và `NSO222_MobPreview` nằm gần **Chân bậc**, tại(38;2,25) và(40;2,25). Vào DEV → **QUÁI THAM KHẢO · TASK 3** → **Tới khu xem quái**. Chọn từng mẫu, xem **Đứng / Chạy / Đánh / Phản ứng / Từng pose**, đảo hướng và dùng nút Pose trước/sau. Reset hai mẫu hoặc Reset tất cả đưa về chạy. Vẫn điều khiển nhân vật khi bảng mở.

Hai ScriptableObject có ID `nso-reference-178` / `nso-reference-222`, pose/timeline bất biến; clock/mode/hướng ở component runtime. Chạy chỉ là visual patrol±1u tốc1u/s trên đoạn phẳng đã đặt, không collider hoặc quyết định AI; root đứng yên và không tác động player. Chế độ đánh có idle trước/sau rồi lặp để soi, không AnimationEvent/damage. Phản ứng giữ pose4/10; chưa phải Hit/Death lifecycle. Toàn bộ pose222 gồm VFX nội tại, chưa tách target-impact hoặc projectile.

Ráp theo [recipe/hash nguồn](../../art-source/mobs/nso-probe/README.md): giữ20 pose/pixel, origin/canvas chung từng bộ, density3/PPU96/root scale1. Sói Move0–3 giữ correction Art, không lẫn reaction4.222 giữ36 Move samples và12 Attack samples (B trùng A).100ms/sample là nhịp review Art, chưa chứng minh NSO live-client timing. Tỷ lệ222 nguồn cao hơn player được giữ để nhóm trưởng so trực tiếp; chưa tự scale theo rank/cấp Huyền Lộ. Reference này chưa nghiệm thu artwork Sương Lang/Đoạt Mạch Tặc hoặc P05/P06 production.


<a id="bamboo-task4"></a>

## Task 4 — nhân vật đánh quái và quái phản công

Mở scene movement, Play → F1 → **Tới khu xem quái**. **Tab / Shift+Tab** chọn vòng theo ID ổn định trong vùng giữ; **click quái chỉ chọn**, **E** thực thi Kiếm Tân Lữ. Giữ E không tự đánh. Esc đóng DEV trước; khi bảng đã đóng thì hủy lệnh chờ, rồi lần bấm sau mới clear focus. F5 hồi HP/player về đầu; DEV có reset HP/hồi sinh quái trong room, tắt AI, bất tử và tắt combat để dùng các mode soi pose Task3. Click trong DEV không chọn quái phía sau bảng, keyboard world vẫn dùng được.

Player fixture HP250/ATK45/DEF12/ACC100/EVA30 để soi; đây không là build/cân bằng nhân vật production. Basic giữ range1,2u/CD0,70s/hit+0,10s/lock0,32s/MP0 theo [Combat](../01-design/combat-and-character.md#focus-input). Hơi ngoài tầm trên chính nền author có approach tối đa1,5u trong0,8s; không tự nhảy/drop/tìm đường khác tầng. Buffer chỉ một intent mới nhất, cửa sổ0,18s. Move mới/jump/drop/chọn đích/Esc/reset/focus loss hủy lệnh chờ. Origin/facing/life chụp ở start; di chuyển caster không kéo dài range. Action trên không vẫn chịu gravity và input. F2 Cung hiện chỉ để soi hình; E báo cần Kiếm, không âm thầm dùng đòn Kiếm khi đang đeo Cung.

Hai mẫu dùng stat normal [World](../01-design/world-and-content.md#melee-crowd): Sương Lang Lv4 HP107/ATK13/DEF5/ACC76/EVA28, speed2,4u/s, melee1u/ranged5u/interval3s; Đoạt Mạch Tặc Lv13 HP704/ATK36/DEF12/ACC112/EVA46, speed2,2u/s, melee1,2u/ranged5u/interval3s. Hình vẫn borrowed-demo NSO178/222, không port boss stats NSO. Bố trí Task4 ban đầu đã được thay bằng [các bãi hiện hành](#majo-combat-probe); không dùng lại vùng đi đạo tặc cũ xuyên váchX47,25. Passive acquisition hiện theo chốt Majo bên dưới; leash8u, melee vertical1u/ranged vertical3u, windup0,30s/recovery tới0,80s và raycast LoS là tuning probe. Cận chiến ưu tiên; ngoài tầm cận nhưng còn đòn xa hợp lệ thì bắn; cùng một interval/action. Không có body blocking hoặc damage khi chạm thân.

Quái không xoay hướng giữa đòn cận; lúc hit xét lại vị trí player nên có thể chạy vòng/nhảy né. Damage theo công thức chung, mob không crit. Return vẫn nhận damage và giữ HP đã mất cả khi về home; không auto-heal, không đổi life. Respawn đời mới hoặc DEV reset mới đầy HP. Death dùng pose4/10 bật–nảy–văng/rơi ra khung, không fade; hết HP mất target ngay, đời mới xuất hiện sau25s từ death. Player gục giữ focus còn hợp lệ và khóa combat/move; F5 hồi sinh. Player death hiện dùng P21 thân+đầu Hit, nảy/rơi rồi hold nhấp nháy nhẹ theo [chốt hiện hành](#majo-combat-probe); chưa dùng shadow. F5 khôi phục layers/màu/offset, không dịch root/camera theo offset chết.

`BambooProbeCombatDefinition` giữ tuning/ID, `BambooProbeCombatSession` giữ HP/action/life/AI theo fixed clock; motor xử lý Physics2D, input chỉ tạo intent và presenter chỉ đọc kết quả. Projectile/pose/AnimationEvent không gây damage. Đạn Sói vàng g99 giữ PPU32/scale5/6 (native×2,5), phát ở+0,04s và đọc đường bay do session mô phỏng theo nameBM; không ép về thời gian0,36s. Chi tiết tại mục DEV/Linh Đạn bên dưới. 222 giữ thân tại caster, chuyển riêng vùng25/26/27/29/30/31 sang mục tiêu tại release theo offset nguồn−144px; không chuyển tay/chân/vũ khí/aura sang target.

**Thứ tự lớp đã đối chiếu:** `nameBS.a(nameGE)` vẽ mob trước player local; sân thử dùng terrain → mob group90/91 → splash đỏ group95 → player group100 → effect group200 (`sortAtRoot`). Trong player: carry0 → body10 → head20 → front30 → action weapon40 → corrected weapon hand50; VFX/impact ở trên actor. Mỗi actor là một SortingGroup nguyên khối. Sáu mẫu Basic mỗi nhánh giữ thứ tự Art13/14/15/16/16/13 hoặc22/23/24/25/25/22; hai pose thân lặp vẫn có weapon245 rồi246 riêng. Chỉ vẽ hand foreground cho244; không che nét chém245/246. Offsets/head variant/pivot lấy từ atlas và placements từng bộ, mirror cả hình đúng một lần; physics/text không mirror.

**Tuyến tự test:** chém Sói hai hướng rồi thử khi đang nhảy; giữ E và bấm nhanh quanh hết CD; click/Tab đổi đích, Esc hủy approach; ra khoảng2–5u xem đạn/FX; chạy vòng hoặc nhảy trước hit cận; kéo khỏi leash rồi đuổi theo xem Return; giết và đợi25s; bật bất tử để soi222, tắt AI để kiểm grip ở từng bộ/đầu. Chưa có loot/EXP/skill class, crowd/threat nhiều người, transport/Dedicated/backend; không tính Task4 thành production slice hoặc pass toàn bộ P05/P06. [Evidence](playtest-and-balance.md#bamboo-task4-evidence) ghi kiểm thực tế và giới hạn.


<a id="bamboo-hit-ai-refinement"></a>

## Chỉnh nhảy, AI, hit và DEV — 2026-11-12

Grounded chỉ nhận contact đỡ sát chân, không dùng contact phía trên trong lúc xuyên one-way. Cú nhảy thiếu cao phải rơi, không về Idle hoặc cấp lại jump giữa trời.

Quái chọn điểm ngẫu nhiên trong home±1,5u đã cắt theo WalkRegion, đi ở45% tốc chase rồi nghỉ Idle1,2–2s trước khi chọn điểm mới, kể cả player xa. Mỗi con nghỉ lệch nhịp từ spawn/reset/respawn và sau Return, move/idle có phase offset riêng; thấy player reachable hoặc bị đánh thì phản ứng ngay, không chờ hết nghỉ. Không tìm đường/nhảy tầng; khác tầng vẫn đánh xa nếu range/vertical/LoS hợp lệ. Target không reachable không làm đảo hướng trái/phải mỗi tick; đang giao tranh có grace0,6s rồi Return, tới home giữ HP đã mất và cùng life. Facing theo điểm tuần hoặc deltaX>0,08u khi giao tranh. Đây là tuning local đã chốt với nhóm trưởng2026-11-12, rút từ mốc nguồn2–3,5s theo feedback mới; chưa đo crowd/online.

Landed hit lên quái thường gây cú lùi authority0,1875u trong0,10s trong WalkRegion, không thêm stun/reset đòn. Evade không gây recoil/Hit/splash. Hit pose4/10 hiện0,15s lúc locomotion; action giữ pose/clock, không tint thân tự thêm. Splash đỏ NSO `sp0..2` lấy đúng density3, bay theo hướng nguồn0,20s. Player Hit21 ngắn khi locomotion, đang action giữ phase; terminal death thắng ngay và giữ focus hợp lệ. [Nguồn và export](../../art-source/mobs/nso-probe/source.md).

222 hiện dùng body scale0,75 (root/FX/range không scale), theo [bố trí hiện hành](#bamboo-bandit-pockets). Trên quái chỉ thanh HP, focus có dấu▼; tên/cấp/current–max HP và state ở góc trái bên dưới player HUD, cùng target life. Chưa dùng UI kit production.


<a id="majo-combat-probe"></a>

## Sân quái Rừng Majo — chốt2026-11-12

Mở `CharacterMajoCombat.unity` (đã bỏ khỏi workspace), hoặc từ rừng trúc mở **DEV → Map/collider/điểm test → Chuyển tới Rừng Majo**; đi tới cổng trái rừng trúc cũng tải qua. Majo quay lại qua DEV hoặc vùng cổng phải gần nhà. Chuyển scene bất đồng bộ có bảng loading; không dịch toàn map ra xa trong cùng scene.

Majo135 đủ110×15 ô,82,5×11,25u, camera bounds82,5×14u, cùng tỷ lệ PPU96/cell0,75/lens5,625u. Tilemap layer/collider đọc ma trận+atlas2 nguồn; không dùng ảnh panorama làm sàn. Collider giữ ngoại lệ NSO của probe; màu vàng/cyan/magenta dùng chung quy ước DEV. Nước hai frame nguồn,7,5 mẫu/s; chưa parallax. [Nguồn và công cụ author](../../art-source/maps/majo-probe/source.md).

| Bãi / SpawnGroup | Số | Vị trí home (u) | WalkRegion X / tầng |
| --- | ---: | --- | --- |
| Sói đơn / SoloWolf | 1 | (28;2,25) | 26–31 / Y2,25 |
| Pair | 2 Sói | X35/38;Y2,25 | 33–40,5 |
| Trio | 3 Sói | X51,5/53,5/55,5;Y3,75 | 50,5–58 |
| Four | 4 Sói | X63/65/67/69;Y3,75 | 60,75–70,5 |

Tổng10 Sói, đúng một bãi cho mỗi cỡ1/2/3/4; không trộn đạo tặc vào các bãi Sói. Majo thêm một đạo tặc222 tại(14,25;7,5), WalkRegion X13–15,5 trên cầu X12,75–15,75, SpawnGroup `HangingBandit`; DEV → **Đạo tặc · sàn treo** đưa tới cầu thấp(11;6). Body/skill FX80% như prefab, root/range không scale. Majo tổng11quái,6checkpoints: cổng phải(78,5;3,75), xem Sói đơn(25;1,875) trên nước nông, cụm2(31,5;2,25), cụm3(48,5;3), cụm4(60;3,75), đạo tặc sàn treo(11;6).

<a id="bamboo-bandit-pockets"></a>

### Bãi đạo tặc rừng trúc — chốt2026-11-13

Rừng trúc có6 đạo tặc222, chia đúng4 bãi; bỏ bãi cũX47 có WalkRegion đi xuyên `Left_63_3` tạiX47,25. Body/skill FX80% cho mọi instance222 ở hai room và prefab, range/root giữ cỡ riêng. Idle silhouette sau scale khoảng1,725×1,550u; không dùng canvas có lửa để đo thân.

| SpawnGroup / bãi | Home X / Y (u) | WalkRegion X | Điểm DEV |
| --- | --- | --- | --- |
| BambooBanditSolo / đơn đất thoáng | 15,5 / 3 | 13,5–18,5 | (12,5;3,05) |
| BambooBanditPair / đôi đất thoáng | 26,5 và30 / 3 | 24–32,5 | (24;3,05) |
| BambooBanditHigh / đơn sàn cao | 54 / 5,25 | 53,6–55,2 | (53,7;5,3) |
| BambooBanditBridge / đôi cầu | 41,5 và45 / 8,25 | 40–46,5 | (37,5;8,3) |

DEV → **Tới khu xem quái** tới bãi đơn; bốn checkpoint **Đạo tặc…** chọn từng địa hình. Điểm DEV là chỗ đặt chân hợp lệ để tự test, có thể nằm trong vùng phát hiện; không hứa đứng đó an toàn. Sàn cao cắt bên phải vách `Right_70_7` tạiX53,23, không lấy toàn mặt ngang làm một WalkRegion.

Mọi dịch chuyển quái sống (tuần tra, tiếp cận, recoil, Return) phải dừng trước vách và mép thiếu support trên tầng đã author. Không xóa vách chỉ vì hình có cỏ, không cho recoil đẩy xuyên rồi Return hồi HP do vùng đi sai. Theo chốt mới Return giữ HP, không auto-heal; kiểm terrain/support vẫn bắt buộc, không dùng luật HP để che lỗi địa hình.

Kiếm Tân Lữ và quái kiểm tường cả start/resolve; approach player cũng không đi xuyên vách. Ranged222 bind đủ15 body +15 target-FX đã tách trong cả prefab và hai scene; lửa bám người bị đánh tới hết Attack/Recovery, thân/vũ khí giữ ở caster. Resolve vẫn một lần, không gây damage theo mỗi frame; reset player hủy cả Attack lẫn Recovery và ẩn hiệu ứng cũ. Không thêm Linh Đạn cho222.


**Chốt AI2026-11-12:** tự bắt mục tiêu chỉ khi cùng cao độ home (sai số0,12u), player X trong home±1,5u cắt theo WalkRegion rồi mở thêm0,625u; vẫn phải thỏa reach/LoS và leash8u. Chỉ chọn focus không gây aggro. Bị landed hit/báo động cùng SpawnGroup thì wake, vẫn bắn khác tầng nếu range5u/vertical3u/LoS hợp lệ; không sao chép threat hoặc gọi recursively sang bãi khác. Cận/xa chung interval3s, melee và FX đạo tặc hit+0,30s; Linh Đạn Sói resolve theo flight authority; lock0,80s, respawn25s. Source server có acquire cùng Y và mặc định3s; HomeSpan1,5u là tuning room, không giả là đã đọc đúng template DB NSO. Thử cụm dày để quan sát, chưa chốt mật độ/cân bằng production.

**Dễ đọc cụm quái:** thanh HP trên quái dùng3 màu hồng/cyan/vàng luân phiên theo slot, xáo thứ tự bảng màu khi vào room và giữ ổn định qua hit/reset/respawn. HP chi tiết góc dùng cùng màu con focus; màu chỉ phân biệt cá thể, không biểu thị phe/độ nguy hiểm hoặc đổi theo %HP. RNG màu riêng presentation, không dùng RNG combat.

**Chữ kết quả:** normal lên quái trắng, player bị đánh đỏ hồng, Crit vàng cam kèm “CHÍ MẠNG”, NÉ cyan; bold25px/crit30px tại900px chiều cao, viền đen, bay lên0,85s. Cùng renderer cho hai phía, chỉ đọc damage/crit thực; NÉ không splash/reaction/impact. Player locomotion nhận Hit21+splash ngay ở mốc damage; action đang đánh giữ pose/clock theo luật đã chốt. Mob Death dùng reaction, bật lên và nảy nhỏ một lần rồi rơi nhanh, ngừng vẽ sau1,1s; không đổi death/respawn authority.

**Impact Kiếm:** landed hit phát effect50 của demo Art: Small997→288,40ms/mẫu, bottom-center tại chân actual target, layer effect200 trên actor. Không mirror/scale theo thân222; bám vị trí mục tiêu, kể cả lethal hit. Evade/hụt không phát; reset/respawn không replay. Splash đỏ `sp0..2` vẫn là lớp riêng95. Chỉ đọc accepted hit clock, không phát damage từ hình. [Nguồn](../../art-source/mobs/nso-probe/source.md).

**Vào/đổi map:** player đặt chân lên support hợp lệ ngay từ frame hiển thị đầu; không thả từ marker trên cao. Cổng trái rừng trúc → cổng phải Majo tạiX78,5, mặt trái hướng vào map; cổng phải Majo → cổng trái rừng trúc tạiX2,5, mặt phải. Điểm tới nằm ngoài trigger để không bật qua lại. Reset/DEV checkpoints dùng cùng bước đặt nền, không snap trong lúc nhảy bình thường. **Reset lượt tạm:** reset HP, quái, focus, pending/action và timer respawn của lượt cũ; giữ đầu/bộ/vũ khí/tốc DEV, bất tử, AI/combat, collider, tab và trạng thái mở DEV. Player chết không tự đi cổng, DEV vẫn cho đổi/reset. Không thêm progression/local save hoặc hứa giữ đồng hồ respawn qua map; online map handoff/life/spawn deadline thuộc session authority sau này.

**Sửa hình hit/chết:** cả12 tổ hợp bộ/đầu bind P21 đúng đầu Hit và anchor hiện có trong Art, không lấy Action head. Metadata P21 không có weapon placement: hide carry/action weapon, không render vũ khí ở(0;0). Player nảy lên7 tick rồi hội tụ về anchor theo nhánh NSO state5; khi chạm đất giữ P21 alpha0,55–0,75 nhẹ, chưa thay bằng bóng đen tạm. Nhóm trưởng sẽ vẽ bóng đen sau. Bỏ tint đỏ tự thêm trên actor; giữ splash `sp0..2` và reaction ngắn, action đang đánh không bị restart/stun. Recoil/splash theo facing đã chụp lúc nhận đòn, kể cả caster đổi bên trong windup.

Bằng chứng mới theo [record Majo](playtest-and-balance.md#majo-combat-evidence); chưa coi cảm giác bàn phím, nhiều client hoặc spawn/respawn online đã nghiệm thu.


### Nước / chân cột / kiểm cỡ quái — chốt2026-11-12

Cả hai room dùng chung `BambooProbeWaterTile` trên WaterFront160, giữ đúng hai sprite72×72 của `wts.png` đã import, PPU96/Point, nhịp7,5 mẫu/s (4 tick nguồn30Hz/frame). Tile chỉ cung cấp animation cố định, không lấy RNG combat, không collider. Chân player đi thấp hơn mặt ô0,375u, nước che phần chân nhờ thứ tự lớp; motor dùng slowdown0,5× trên support nước hợp lệ, không áp khi bay hoặc đứng trên cầu. Chốt mới2026-11-13: idle0,08s trên mặt đỡ nước thì motor bỏ collision riêng player–mặt nước đó, gravity đưa xuống đáy đất thật. Đứng/đi tiếp ở đáy, không tự nổi khi chạy; nhảy đưa chân lên trên mặt đỡ mới phục hồi collision để chạy mặt nước, ra khỏi X hồ cũng phục hồi. Reset/disable luôn trả collision. Không offset giả VisualRoot/chest; splash/target-FX theo vị trí root thật. Trúc tạiX21,5: mặt nước đỡY2,625, đáyY2,25, hình mặtY3; Majo tạiX19: mặt đỡY1,875, đáyY1,5, hình mặtY2,25. Độ ngập phụ thuộc đáy nguồn, không xuyên sàn để ép chìm toàn sprite. Không thêm bơi/chết đuối.

Majo có bốn cột tại source cột83/86/89/92, hàng11 là101 nhưng hàng12 là134: nhánh134 của `nameDQ.a` vẽ tile133 rồi `c` phủ sóng, để chân cột hở ngay trong ảnh reference. `probe_base_tiles()` dùng chung cho bước xuất probe nối thân101/55 bằng shaft55 qua các ô nước atlas2, dừng ở đất/ô khác; không thay raw renderer, ảnh reference hoặc tự kéo mọi đồ trang trí xuống đất. `layout.json` ghi các `pillarCells`; Editor chỉ sửa bốn ô này, không thêm collider. Map mới cần dùng đúng atlas/mapping và review, không đoán cột từ alpha.

Kiểm tỷ lệ theo alpha silhouette, không theo canvas chứa VFX: Sói Idle146×70px ởPPU96 =1,521×0,729u, giữ100%; đạo tặc Idle207×186px =2,156×1,938u trước scale, sau0,80 là1,725×1,550u. Canvas222 có vùng VFX lớn nên không lấy cả589×306 làm thân. Hai PNG trùng hash nguồn xuất; chưa chốt cỡ hurtbox/asset production.


### AI khi chờ đòn / đối chiếu Idle — chốt2026-11-12

Theo feedback mới, nghỉ tuần tra1,2–2s thay2–3,5s. Trong lúc đợi cooldown, quái cùng nền có đường tiếp cận sẽ tiến tới điểm cách player85% tầm melee; ưu tiên melee nếu còn tiến được; phía sau bị staging chặn vẫn được bắn khi đủ tầm, không đổi capability Hybrid. Các con cùng nền dùng khoảng mục tiêu1,1u để giới hạn bước tiến theo vị trí trước tick; trùng vị trí hòa theo thứ tự slot ổn định. Chốt sửa2026-11-13: tới contact thì dừng, không tự lùi theo player hoặc để giãn cụm; chồng anchor không ép tách ra. Chỉ quái trúng đòn mới recoil, không đẩy dây chuyền. Đây là staging nhẹ theo docs Huyền Lộ: không collider/body blocking, token tấn công, slot đội hình cố định hoặc tăng range. Quái phía sau vẫn ra đòn xa độc lập. Action/Recovery khóa bước tiếp cận; recoil6px vẫn được dịch riêng mà không reset clock. Tọa độ đòn/facing vẫn là snapshot khi bắt đầu.

Rời leash8u hoặc không còn reach sau grace0,6s thì Return, hủy resolve chưa xảy ra/ẩn đạn; giữ HP cả khi về home, giữ life và bắt đầu nghỉ mới; không auto-heal. Bị đánh lại trong Return không tạo life mới hay kéo dài cooldown. Cả Kiếm player lẫn đòn cận/xa của quái kiểm LoS lúc chọn đòn và resolve, tránh đánh xuyên vách mỏng. Damage/né được quyết định trong session; presenter không gây sát thương.

Manifest tham khảo NSO: Sói178, Nấm53, Trúc131 có Idle[0] (một pose); Ong134 dùng[1,1,0,0] (hai pose có hold). Sói Move[0,1,2,3], Attack[1,1,0,0], Hit4. Đạo tặc222 Idle[0,1] là mapping đã review hình trong bộ study, không phải chứng cứ sequence runtime nguyên bản; không tự thêm thở/bobbing cho Sói. Client `nameDK.f()` cập nhật X theo tốc/template và đảo ở home±span; nhánh ground không dùng gravity như motor player, nên mob sống trên sàn treo giữ Y đã author. Cảnh phải kiểm support dưới toàn WalkRegion; chết mới có đường rơi cosmetic. Server `Mob.update/attack` giữ danh sách mục tiêu và attackDelay3000ms riêng từng con; không dùng khoảng300/600px của mục tiêu đã đăng ký làm vùng tự phát hiện. Chưa thấy group attack token/separation trong các nhánh này; staging1,1u là thích nghi Huyền Lộ, không tuyên bố NSO có cơ chế đó.

Linh Đạn giữ cỡ native×2,5. Chốt mới bỏ flight0,36s/resolve+0,40s và buffer24mẫu: authority cập nhật đường bay nguồn, presenter chỉ đọc đầu/dư ảnh. Cận chiến/đạo tặc vẫn0,30s, interval3s giữ nguyên.

### DEV và Linh Đạn — chốt2026-11-13

Bất tử chỉ giữ HP; vẫn roll trúng/NÉ như bình thường, hiện số damage lẽ ra nhận, Hit21/splash khi trúng và NÉ khi né. Không đổi RNG, AI hay nhịp đánh; đang thực hiện đòn đã nhận thì giữ action theo luật hiện hành. Không mô phỏng chết khi HP không giảm. Tắt AI hủy đòn chưa xử lý và ẩn đường đạn đang bị hủy; bật lại không hồi sinh viên cũ.

Nhóm trưởng chọn giữ đạn bám target như NSO. Trong sân thử, aim cập nhật tới mốc resolve; còn trong range/vertical band/LoS thì chạy ngang không tự tạo hụt, vẫn có roll NÉ. Rời eligibility trước resolve có thể tránh damage. Khi lên online, session authority kiểm target/life tại mốc xử lý và client trình bày đường đạn; đây là hướng triển khai, chưa phải bằng chứng mạng/latency đã đúng.


Chốt Linh Đạn theo NSO: ở30Hz, mỗi tick hai bước fixed-point native32px/u/Y hướng xuống; góc đầu300°/240°, tốc256, tăng1024 khi dưới8192, quay tối đa15° theo điều kiện góc/khoảng cách nguồn. Bắt gần mục tiêu khi abs(dx),abs(dy)<16px hoặc hết counter60 bước; session resolve đúng một lần rồi kiểm lại alive/range5u/vertical3u/LoS. Khoảng cách/di chuyển/góc quay quyết định thời gian, không gắn cứng0,36s hoặc speed8u/s. Đạn gần có thể vòng lâu hơn đạn xa do luật quay nguồn. Trail lưu vị trí cũ, không kéo theo aim mới. Caster giữ action đến lúc resolve nếu quá lock0,80s; Return/death/tắt AI/reset/chuyển map hủy flight. Đây là port cơ chế nguồn dùng atan/trig Unity và tick30Hz của probe, chưa xác minh bit-exact với client live. Server fork xử lý damage packet riêng; không bê callback damage client NSO vào presentation.

### Vùng AI và cụm dùng chung

Sói/đạo tặc dùng cùng session ground Hybrid, khác stat/visual profile. Linh Đạn và impact lửa là hai kiểu trình bày ranged, không hai AI theo loài.

| Phạm vi | Vai trò trong probe |
| --- | --- |
| Home | Điểm gốc, giữ tầngY; Return về đây nhưng giữ HP đã mất |
| WalkRegion | ĐoạnX có nền thật liên tục; mọi patrol/chase/recoil/Return kiểm vách và support |
| Patrol | Điểm ngẫu nhiên trong home±1,5u cắt WalkRegion; đi45% tốc chase, nghỉ1,2–2s riêng từng con |
| Passive acquire | Player cùng tầnghome±0,12u và trong span trên mở thêm0,625u; vẫn kiểm reach/LoS/leash |
| SpawnGroup | Landed hit wake đúng bãi, không lan bãi bên; mỗi con giữ nhịp3s riêng |
| Tiếp cận | Cùng nền/trong WalkRegion/còn bước hợp lệ thì ưu tiên melee; staging1,1u chỉ chặn tiến, không đẩy/lùi dây chuyền |
| Đánh xa | Phía sau bị staging chặn hoặc khác tầng/ngoài vùng đi; vẫn range5u/vertical3u/LoS |
| Leash/Return | Xa home8u hoặc không tiếp cận/đánh được sau0,6s; hủy action/threat/status, giữ HP/life |

Theo quyết định online, damage contribution giữ tới chết/respawn, không xóa ở Return. Probe một người chưa triển khai ledger/threat nhiều player; không coi bảng này là bằng chứng online.
