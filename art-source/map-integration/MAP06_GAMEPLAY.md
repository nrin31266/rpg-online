# Map06 Xích Nham Cốc — approved Height V1 và tích hợp gameplay

**Artwork/height/physics: USER_APPROVED ngày2026-12-11.**
**Gameplay: GAMEPLAY_APPROVED — người dùng trực tiếp nghiệm thu ngày2026-12-11.**
Cho phép checkpoint, commit và push riêng Map06 lên Son-world-maps; xem
[checkpoint](MAP06_CHECKPOINT.md). Người dùng đã cho phép promote chính xác
Height V1 thành approved-v2, tích hợp và lưu CombatArena trong lượt trước.
Đây là thay artwork/địa hình mock và giữ gameplay hiện hành, không triển khai
roadmap production, online progression hoặc artwork Map07/08.

Nhánh `Son-world-maps`, nền Map05 `f5050d06c2fb0d0bfa5f1dd1ddad333c6de981d9`.
macOS ARM64, Unity6000.5.9f1/MCP10.0.0, Python3.12.3/Pillow10.2.0/Raqm và
wrapper `artifacts/macos-dev/python` hiện có. Không thêm environment/dependency.
Git SSH giữ nguyên; checkpoint Map05 CI đã xác minh hai OS PASS qua gh CLI.

## Promote chính xác bản đã duyệt

Package riêng [xich-nham-coc-approved-v2](../../art/maps/xich-nham-coc-approved-v2/README.md),
[approval](../../art/maps/xich-nham-coc-approved-v2/approval.json),
[manifest](../../art/maps/xich-nham-coc-approved-v2/manifest.json),
[SHA256SUMS](../../art/maps/xich-nham-coc-approved-v2/SHA256SUMS).
Layout và scene copy nguyên byte từ Height V1; commands/assets/operations,
RGBA hash và physics recipe giữ nguyên. Approval mới sở hữu trạng thái hiện tại;
các nhãn REVIEW_PENDING trong bản source copy là lịch sử, không sửa lại chúng.
Approved-v1, source renderer/helper và toàn bộ Height V1 giữ byte/hash đầu lượt.

[Promotion script](promote_map06_v2.py) xác minh dependency/history/checksum và
reconstruct module graph; không chạy delta height lần nữa, không thiết kế Height V2.
Panorama chỉ là evidence, không làm gameplay sprite. PNG terrain fields/props
vẫn lấy từ graph được duyệt, PPU96, native proportions và layer order.

[Source selection](zone-sources.json) chọn ApprovedModules cho Map01–06;
default NsoMatrix cho sandbox/Luận Võ Đài/Map07. Map07 giữ NSO097.
Map06 zone thật `mock_xichnhamcoc`, source cũ NSO096. Root, ZoneEntry,
WorldInteractables và actor objects được tái sử dụng. Không QA actor, review
rig, camera review hoặc input repair trong CombatArena.

## Artwork, collider và di chuyển

Canvas18432×3744px, PPU96,192×39u,3 overlap, sa thạch đỏ, Huyền Môn và các
landmark đúng Height V1. Physics giữ bản sửa seam:27 source solid spans gộp
thành11 collider liên tục cùng cao độ, không đổi hợp vùng;48 source one-way
spans được builder chung merge thành26 collider, cộng2 boundary và1 confiner:
**40 collider** trong root. Raw75 surface/72 unique audit. Không alpha collider,
không solid body tầng trên, không drop-through mới, không nước/lava/hazard.
Actor tầng dưới đứng độc lập và render trước thân đá kín, không tạo hang rỗng.

Motor, shared camera, input, ortho5.625 và camera behavior giữ nguyên;
confiner Map06 theo canvas192×39u. Hình môi trường gameplay được chụp native5
strips, so toàn bộ RGBA với approved-v2 và Height V1: **0 pixel khác**,
hash `f8c954c05e3bd9965bf53c0e1f7e0ad7dbebfcc11bb10672941fecb7af0ae9c8`.
Capture tạm loại actor/UI/interactable khỏi role environment, rồi mở lại scene
đã lưu; không lưu camera capture hoặc renderer flags.

## 22 actor và artwork hiện hành

Đã khảo sát scene sạch trước sửa và đối chiếu [baseline](inputs/map06-existing-gameplay.json):
**9 `arena-222` Lv13 +13 `arena-203` Lv16**,7 spawn-group, respawn25s,0 NPC.
Actor GlobalObjectId, definition, slot, level, group, fixedAppearance/LinhBiến
giữ nguyên. Không dùng27 QA candidate của artwork thay roster thật.

[Spatial thực dùng](exports/xich-nham-coc-approved-v2/spatial.json) và
[placement CSV](exports/xich-nham-coc-approved-v2/mob-placement.csv) bind đúng
home/feet/surface/tầng, same-Y walk region và patrol. Các span patrol cũ0.25–0.5u
sau inset sprite/body gần như đứng yên; chỉ author patrol1.5u quanh home trong
walk region đã duyệt, cùng cách Map05. Giữ reviewPatrolLocal để đối chiếu;
không đổi thuật toán AI, HP/damage/EXP/loot/drop, definition hay animation.

Mọi22 mob đã thực sự dịch chuyển trong8s, có sprite gốc hợp lệ, nằm trong walk
bounds và có support dưới chân. Hai loài đã thử native chase/attack/damage/return;
native weapon kill ở Lv13/Lv16 cho EXP/gold và hồi sinh sau25s, không nhân đôi actor.
Các bảng review giữ clearance/spacing và khoảng cách portal/SafeAnchor/QuestProp;
không suy static clearance thành nghiệm thu combat tự nhiên.

Art Huyền Lộ mới cho222/203 còn thiếu. Tái sử dụng đúng
`Mob_222.asset` + `nso-222-poses.png` (15 pose) và `Mob_203.asset` + `mob-203.png`
(10 pose), idle/move/attack/reaction/FX hiện hành. Không thay identity, tạo
placeholder hoặc import marker MISSING ART. Đây là artwork NSO gameplay đang có.

## Q10/Q11 và Huyền Môn

Đọc trực tiếp QuestCatalog, QuestSession, WorldInteractableSession và zone/binding
gốc. Không thay logic, điều kiện, reward, NPC hoặc progression của trưởng nhóm.

| Thành phần | Contract thực tế được giữ |
| --- | --- |
| Q10 | Hạo Vũ, Lv13 +Q8 completed; thu6 `q_vat_chung_doat_mach` từ222 tại Map05/06; drop30%; trả Hạo Vũ; EXP480, catch-up15,3 Huyền Tinh Thạch |
| Q11 | Bách Luyện, Lv15 +Q10 completed; thu3 `q_nguyen_lieu_co_an` từ203; drop28%; trình Lâm Bá, rèn tại Bách Luyện |
| Ba mảnh | `q_manh_tran_an_1/2/3`, đặt lần lượt SealPlacement_1 Map04, _2 Map05, _3 Map06; consume từng mảnh và bitmask chống lặp |
| Hoàn thành Q11 | Trả Bách Luyện; EXP670/catch-up17/trang bị-võ học theo class; mở CoAnCamDia theo catalog hiện hành |
| Map06 QuestProp | Chỉ **SealPlacement_3**, Lv15/Q11 active, range2; local(113.25,6) |
| Huyền Môn | Landmark art ứng với **exit_xnc_to_coan, EdgeExit Lv15/Q11 completed**; không tạo SpecialGate mới |

Ba trụ trang trí trong artwork không trở thành ba interactable Map06. Hai điểm
ấn Map04/05 và NPC nhận/trả nhiệm vụ giữ nguyên binding. Q10 có targetMapId
BachVanNhai trong catalog nhưng handler credit theo vật phẩm từ222 ở cả05/06;
kiểm thử pickup thực tại06 xác nhận quest credit, không sửa catalog để che khác biệt.

Native weapon kill+physical pickup xác minh drop Q10/Q11 thật, không ép vật
phẩm hoặc tăng chance. Random seed31 chỉ làm test tái hiện, RNG state được trả
lại. Chuỗi gate dùng DEV eligibility và material fixture riêng, sau đó gọi thật
smithing, ba original seal interactions, consume/bitmask và turn-in. Gate chặn
Q11 inactive/incomplete và Lv14 kể cả Q11 đã xong; đủ Lv15+Q11 mới chuyển vùng.
Không `DevUnlockAllExits` hoặc `devForceUnlocked` để hợp thức hóa kết quả.

## Spawn, SafeAnchor, portal và respawn

| Binding | Local/đích thực tế |
| --- | --- |
| Map06 defaultEntry / anchor_xnc |(6,8.25), policy heal/respawn hiện hành |
| exit_xnc_to_bvn |(.8,8.25), Lv1/không quest; Map05 arrival(178.5,9) giữ nguyên |
| Arrival từ exit_bvn_to_xnc |(1.8,8.25); trigger Map05(179.625,9), Lv8/Q8 giữ nguyên |
| exit_xnc_to_coan |(174,11.25), Lv15/Q11; Map07 arrival(1.8,19.5) giữ nguyên |
| Arrival từ exit_coan_to_xnc |(178.5,11.25); trigger Map07(.8,19.5) giữ nguyên |

Lối an toàn Huyền Môn8.25u bắt đầu X165.75u; mob/patrol không lấn vào.
Chỉ cập nhật hai return destinations về Map06 của hàng xóm; không đổi geometry,
trigger, actor hoặc policy Map05/07. Hai chiều05↔06↔07 giữ HP/MP/EXP/gold,
bag/quest machine, không ping-pong. SafeAnchor và revive gốc đã thử trên geometry
mới. Không tạo local save hoặc lưu DEV state.

## Kiểm thử, lỗi fixture và regression

**Full PlayMode134/134 PASS,0 FAIL/0 SKIP,2472.701s (41 phút13 giây).**
Jobc590107166a4406ba50243e7d347d926; gồm đủ116 ca checkpoint Map05 cũ,
18 ca Map06 bổ sung, không thiếu/skip ca baseline.11/11 ca gameplay Map06
đều PASS trong chính lượt full sau sửa harness.

| Tuyến gameplay liên tục | Nhảy đi | Nhảy về | Air jump |
| --- | --- | --- | --- |
| Main |5|4|0|
| A |3|4|0|
| B |6|6|0|
| C/Huyền Môn |4|0|0|

Đối chiếu scene sạch cuối:22 actor và root giữ GlobalObjectId;8 zone khác
exact serialized component/spawn data; chỉ4 vị trí Map06 và2 return destination
được thay.0 missing script/reference,0 review rig, scene không dirty.
Năm SDF/lockfile và tất cả approved-v1/Height V1 giữ byte/hash đầu lượt. Kết quả cuối, jobIDs và hash evidence được cập nhật tại
[verification](exports/xich-nham-coc-approved-v2/verification.json).

- Promotion/dependency/history: PASS, exact Height V1.
- Native gameplay pixel parity:0 RGBA pixel khác ở18432×3744.
- Python Map05/06 regression:23/23 PASS,102.009s.
- EditMode liên quan:11/11 PASS,9.509s, job34db22ac34524641b55b403b5f1d97f4.
- Rebuild thật9/9 zone khớp bounds, polygon points, collider, tile và mob spatial.
- GUID/meta cuối3425 file:0 lỗi/0 cảnh báo; Git LFS fsck OK.
- Approved artwork:10 ledger/1268 hash entries PASS; source Map06 build --verify và20/20 Python PASS.
- Không skip test, tăng tolerance, sửa gameplay để ép PASS hoặc áp BASELINE-UI-001.

Lượt gameplay đầu9/11 PASS; hai lỗi harness được điều tra:

1. `At()` mặc định reset combat khi đặt chân lần thứ hai, cắt state chase/attack.
   Fixture đổi `resetCombat:false`, giữ assertions chase/damage/return; retest
   hai loài1/1 PASS9.486s. Không đổi gameplay; trace ghi zone/feet/state/HP/damage.
2. Route review bắt đầu x0.5u chạm EdgeExit thật x0.8u nên chuyển sang Map05;
   đây là portal đang hoạt động. Traversal gameplay giới hạn giữa x1.5 và172.5u,
   trước các threshold thật; đi liên tục cả hai chiều, không teleport giữa tuyến.
   Đi vượt gate là transition, được kiểm bằng ca gate/portal eligibility riêng.
   Review đã kiểm toàn canvas192u; không bypass gate để chạy ra ngoài zone.

Các DEV fixture chỉ ở Play: đặt level/kit/quest prerequisites, AI off cho đo
traversal/native kills, invulnerability khi không đo incoming damage và isolated
material grant cho test chuỗi gate. Native drop test không grant quest items.
Không gọi fixture vào scene authoring, không sửa default progression. Test input
dùng SubmitIntent/disabled input để tái hiện; không suy ra phím vật lý hoặc hành
trình quest tự nhiên, không tuyên bố online correctness từ local PlayMode.

## Bảo toàn và bàn giao

Snapshot6709 file đầu lượt, gồm toàn Height V1 và năm SDF/lockfile đã dirty.
Không restore/stage chúng. Rebuild thử xong trả chính byte scene tích hợp đã lưu
để giữ fileIDs, và trả6 output atlas/palette do lần rebuild tự phát sinh từ backup
trong memory; không hoàn tác file người dùng. Full source/runtime/camera/motor/input
và approved Map01–05 giữ nguyên, ngoài hai destination nối về06 cần thiết.

Hai test hệ thống cũ được cập nhật từ backdrop/Atlas3/sentinel/portal7.5/3u của
NSO096 sang đúng module roster9+13/collider40/canvas192×39/portal8.25/11.25u;
tolerance0.05u và các assertion support/bounds/zone khác vẫn giữ. Source-selection
consumer kiểm6 map approved, Map07/default NSO thay vì kỳ vọng5 map. Không làm
yếu kiểm tra artwork/phần gameplay không đổi.

File thay đổi và kiểm tra cuối nằm trong verification. Không stage, commit, push,
merge hoặc triển khai Map07/08. Báo cáo review cũ/Height V1 là hồ sơ lịch sử bất
biến; báo cáo này sở hữu trạng thái tích hợp mới.

Sau mọi kiểm tra, mở CombatArena tại06 bằng player thật/Lv16 với DEV review
fixture chỉ ở memory, Play unpaused, input gốc và không modal/overlay. Lượt tích hợp trước dừng ở
GAMEPLAY_REVIEW_PENDING; nay người dùng đã trực tiếp chơi và chính thức duyệt.

Trạng thái bàn giao đã quan sát: CombatArena/Map06,Play=true,Pause=false,
timeScale1,Lv16,Q11 active,input enabled/focused/action map enabled/cache đúng,
grounded,0 Console error/warning,0 blocking modal/overlay. Gate bypass=false,
invulnerable=false,AI bật. DEV kit/earlier quest state chỉ trong memory; không
grant material hoặc lưu fixture. Người dùng chơi và duyệt gameplay tại checkpoint.

[Ảnh camera gameplay](exports/xich-nham-coc-approved-v2/gameplay-review.png),
[Game View HUD](exports/xich-nham-coc-approved-v2/gameplay-hud-review.png),
[danh sách file thay đổi](exports/xich-nham-coc-approved-v2/changed-files.txt).

Checkpoint ngày2026-12-11: không đổi behavior sau Full134/134; scene/assets/C#
khớp phiên bản đã kiểm. Approval/runtime chuyển GAMEPLAY_APPROVED, dependency
locks và metadata đồng bộ. Không sửa/polish gameplay đã duyệt. CI được xác minh
riêng sau push trước khi bắt đầu Map07.

Checkpoint mới: fresh EditMode11/11, Python23/23, rebuild9/9, native parity0 pixel
và canonical checksum10 ledger đều PASS. Toàn Unity code/scene/asset/settings
không đổi so với bản Full134 đã PASS; chỉ metadata phê duyệt/locks và docs đổi.
Xem MAP06_CHECKPOINT.md và trường checkpoint của verification.
