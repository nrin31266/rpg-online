# Map05 Bạch Vân Nhai — approved Height V2 và tích hợp gameplay

**Artwork và gameplay đã được người dùng trực tiếp chơi thử, phê duyệt ngày 2026-12-10. Gameplay: GAMEPLAY_APPROVED.**

**Hoàn tất tích hợp local Map05 trong CombatArena.** Full PlayMode cuối
116/116 PASS (gồm đủ115 ca trước và ca né đòn bổ sung), không skip.
Người dùng cho phép checkpoint, commit và push riêng Map05 lên Son-world-maps;
không merge main. Xem [checkpoint Map05](MAP05_CHECKPOINT.md).
Nhánh Son-world-maps, nền3439d4fd7a45445360895627aee558cb20cd8005. Unity6000.5.9f1 ARM64, MCP10.0.0, Python3.12.3/Pillow10.2.0
Raqm hiện có; không cài/nâng cấp dependency.

## Phiên bản được promote

Package được chọn là [bach-van-nhai-approved-v2](../../art/maps/bach-van-nhai-approved-v2/README.md),
[approval](../../art/maps/bach-van-nhai-approved-v2/approval.json),
[manifest](../../art/maps/bach-van-nhai-approved-v2/manifest.json),
[SHA256SUMS](../../art/maps/bach-van-nhai-approved-v2/SHA256SUMS).

Dùng package versioned riêng để approved-v1, Height V1 và Height V2 giữ nguyên
byte/hash, kể cả source renderer và tape cũ. Schema approval/manifest/checksum và
builder giống pipeline đã dùng; source selection mới trỏ package approved-v2.
Không promote bằng cách ghi lại recipe hoặc chạy delta height lần nữa.
Layout và scene được copy nguyên byte từ Height V2 đã duyệt. ID/status REVIEW_PENDING
nằm trong source copy là provenance lịch sử; approval.json sở hữu trạng thái hiện tại.
Package cũ `art/maps/bach-van-nhai/` tiếp tục tái dựng approved-v1, không bị đổi.

[Source selection](zone-sources.json) chọn ApprovedModules cho Map01–05, giữ
NsoMatrix làm default cho sandbox/Luận Võ Đài/Map06–08. Không sửa helper renderer
Map04 đang được Map06–07 dùng. Không xóa dữ liệu NSO059.

[Assembly approved-v2](exports/bach-van-nhai-approved-v2/assembly.json) giữ nguyên
commands/assets/operations và hash bốn pha của Height V2. Gameplay dùng180×42u,
PPU96,49 surface; không suy collider từ hình alpha. Collider thực lấy từ
[physics recipe](exports/bach-van-nhai-approved-v2/physics.json), cùng geometry
Height V2; số component thực và phạm vi tính được ghi trong verification.json.
Không đưa review rig, player QA, camera review hoặc input repair vào CombatArena.

Pixel parity đã so actual gameplay root với approved-v2 và Height V2: bốn pha
**0 pixel RGBA khác** ở native17280×4032, t=0/180/360/540ms, cùng role environment.
Capture tạm ẩn actor/UI/world-interactable khi so environment rồi trả trạng thái;
không coi ảnh gameplay có mob/UI là cùng role với artwork sạch. Mỗi frame ghép
năm strip native để tránh giới hạn RenderTexture; URP SingleCameraRequest, không
đổi render settings hoặc tự sửa cảnh báo capture Metal.

## 25 actor hiện hành

[Bảng placement](exports/bach-van-nhai-approved-v2/mob-placement.csv) và
[spatial source](exports/bach-van-nhai-approved-v2/spatial.json) bind đúng25 slot:
13 `arena-134` Huyền Nhãn Phong Lv10,12 `arena-222` Đoạt Mạch Tặc Lv13.
Root/ZoneEntry/actor/definition/spawn-group/fixedAppearance/Linh Biến giữ nguyên.
Không dùng20 slot artwork hoặc marker MISSING ART thay roster thật. Respawn vẫn25s;
không đổi HP/damage/EXP/loot/AI/progression để phục vụ test.

Đoạt Mạch Tặc tái dùng `Assets/GameArt/Probes/CombatArena/Mob_222.asset`,
sheet `Assets/GameArt/Characters/NSOMobReference/nso-222-poses.png`,15 pose và
idle/move/attack hiện hành. Đây là artwork NSO gameplay sẵn có; Huyền Lộ mới cho
mob222 vẫn thiếu. Thiếu artwork mới không đồng nghĩa actor hiện hành bị blocker.
Bee134 cũng giữ definition/sprite/animation cũ, không bake actor vào environment.


Trong lượt gameplay đầu,8/9 ca đã PASS; lỗi mới là sáu patrol span mặt đất cũ
rộng0.3–0.5u bị inset theo sprite222 làm gần như không còn khoảng tuần tra.
Chỉ các slot1/9/10/11/13/14 của Map05 được khai báo patrol1.5u trong walk region
cũ; home/surface/AI/stats không đổi. Schema spatial có optional `patrolLocal`;
map khác không cung cấp field này nên giữ nguyên đường bind relative cũ.
Retest riêng xác nhận25/25 actor thực sự dịch chuyển, có sprite hợp lệ và actor
mặt đất có support, không phải chỉ thấy actor trong Hierarchy.

## Spatial, nhiệm vụ và chuyển vùng

Không có NPC trong Map05. Chỉ bind đối tượng thật của QuestSession và
WorldInteractableSession; SealScar/ChiselMarks vẫn decor.

| Binding Map05 local | Giá trị |
| --- | --- |
| Player entry / anchor_bvn |(3,6)|
| exit_bvn_to_tal |(0.375,6), Lv1 không quest; destination Map04 giữ(208.5,10.5)|
| Arrival từ Map04 |(3,6); điều kiện vào Map05 giữ Lv8 + Q8|
| exit_bvn_to_xnc |(179.625,9), Lv8 + Q8; destination NSO Map06 giữ(1.8,7.5)|
| Arrival từ Map06 |(178.5,9)|
| SealPlacement_2 |(132.75,7.5), base.v2s11; Q11/Lv15 và shard thứ2 giữ nguyên|

Chỉ return destination về Map05 của hai anchor phía map liền kề đổi theo arrival
mới; không đổi trigger, geometry hoặc artwork của Map04/Map06. Shared camera,
motor/jump/speed và gameplay authority không sửa.

## Kiểm chứng và giới hạn

Kết quả cuối/job IDs/commands/parity/protection/file list ghi ở
[verification.json](exports/bach-van-nhai-approved-v2/verification.json).

| Kiểm chứng | Kết quả |
| --- | --- |
| Python Map05 exporter/geometry/V2 |10/10 PASS; promotion/spatial3/3 PASS |
| EditMode cuối, gồm source selection và thay thế lặp lại |8/8 PASS,36.299s, jobaad7d89f0c4a4fdba5c61b11684125a7 |
| Full PlayMode trước nghiệm thu |115 ca,113 PASS/2 FAIL/0 SKIP,1999.47s; job4700aed5c6564e21b52ac410c57c732d |
| Full PlayMode nghiệm thu cuối |116/116 PASS,0 FAIL/0 SKIP,1976.029s; job5ca20c55ff8749e68e07157275dcbd54; đủ115 ca cũ +1 ca né đòn |
| Retest lịch sử hai assertion đã sửa + né đòn native |3/3 PASS, job6ff3eab4fd6b4b9690ad8f033bcd0f15 |
| Gameplay Map05 |10/10 ca cùng full run cuối PASS, gồm né đòn |
| Native gameplay parity |4/4 pha,0 pixel khác so với approved-v2 và Height V2 |
| GUID/meta/script refs |3303 file,0 lỗi/0 warning |
| Repository |Guard --all,LFS fsck,diff/cached diff và doc links PASS; số liệu cuối trong verification.json; kiểm thêm file mới và link integration |

Không gọi full run ban đầu là115/115 PASS: hai lỗi là wrapper identity Small290
và assertion portal/bounds còn dùng NSO059 cũ. Hai ca đã được sửa đúng contract
và retest PASS. Sau phê duyệt gameplay, đã chạy lại trọn full suite116/116 PASS,
bao gồm đủ115 tên testcase của full run cũ và1 ca né đòn bổ sung. JSON chi tiết
và XML cuối lưu ngoài Git tại `/tmp/huyen-lo-map05-closeout/`; hash, job và coverage
được ghi trong verification.json. Kết quả này thay cho giới hạn chưa rerun full trước đó. Test UI
BASELINE-UI-001 trong full run PASS, không dùng ngoại lệ hoặc skip.

Né đòn bổ sung dùng AI thật để vào windup rồi điều khiển RNG seed42 tại release
qua Step gốc: damage0 và feedback tiếng Việt đúng. Đây là fixture kiểm biên
damage/evasion, không phải số liệu tần suất né tự nhiên. Không đổi chỉ số hoặc AI.

Map05 root có6681 placement,117 sprite nhập,107 art renderer (5 TilemapRenderer,
102 SpriteRenderer),51 Collider2D (48 terrain,2 biên,1 confiner),25 actor ngoài
environment. Texture raw758,711,380 byte và Profiler object memory1,517,466,220 byte
là số Editor, không suy VRAM/FPS production.

[Bốn pha từ root gameplay](exports/bach-van-nhai-approved-v2/review/waterfall-phases.png)
và [Game View với HUD, mob hiện hành](exports/bach-van-nhai-approved-v2/review/gameplay-contact.png).
Game View1137×475 đã kiểm chữ Việt bằng ảnh và coverage font/fallback trong test.
ScreenCapture của Game View phát sinh hai log Metal memoryless load/store đã biết;
native parity dùng URP request không có log đó. Không đổi render settings.

Rebuild thật `BambooProbeArenaAuthoring.Build` đã chạy cho9 zone. So trước/sau:
bounds, collider, toàn bộ tile cells, roster/home/walk/patrol đều giống nhau ở9/9.
Sau phép kiểm, trả đúng bytes scene tích hợp đã lưu để giữ fileID/root/actor,
không dùng scene rebuild toàn bộ làm checkpoint. Sáu output palette/atlas NSO
phát sinh ngoài phạm vi được backup và trả đúng hash trước kiểm; không sửa NSO.
Kiểm thay thế isolated hai lần cũng xác nhận actor/root và các map/camera khác
không đổi. Rebuild/replace không tự chứng minh gameplay online hay cảm giác chơi.

Gameplay tests dùng dịch vụ production với fixture được ghi rõ: DEV chuẩn bị
eligibility/class/level/equipment, tắt AI/invulnerable để cô lập kill/traversal,
đặt chân ở đầu tuyến hoặc cạnh mục tiêu. Các tuyến đi/về liên tục không teleport
qua đoạn khó. Weapon cast, damage, kill, native drop/RNG, pickup, EXP và respawn
vẫn chạy code gốc. Fixture không phải hành trình nhiệm vụ tự nhiên hoặc kiểm phím
vật lý. Không ghi fixture vào default progression hoặc scene serialized.

Farm reward có luật gốc chênh cấp tối đa3. Kiểm kill/loot ở Lv10 cho bee và Lv13
cho bandit; không kết luận lỗi loot khi cố farm ngoài khoảng này. Q10 có native
chance30% vật chứng từ mob222; không tăng chance hoặc ép item để lấy PASS.
Q11 kiểm gate, range, shard consumption và dedup bằng eligibility fixture.

Full suite phát hiện assertion `AreSame` ở hiệu ứng Small290. Diagnostic dùng
một SpriteRenderer tạm đã tái hiện: ReferenceEquals=false nhưng Unity equality=true,
cùng EntityId và cùng asset path. Đây là khác biệt wrapper C#; phép kiểm được đổi
sang identity Unity object, vẫn bắt buộc đúng Sprite asset. Theo API pinned
[Unity6000.5 Object equality](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/object/op-equality),
toán tử Unity so sánh hai tham chiếu có trỏ cùng object hay không. Không sửa
runtime status effect hoặc sprite, không skip testcase và không áp dụng ngoại lệ
BASELINE-UI-001. Kết quả đối chứng/retest được ghi riêng trong verification.json.

Full checkpoint mới:116/116 PASS,0 FAIL/0 SKIP,1992,270s,
job04dae0252d524bb3ae99f504ede2c9fb; EditMode8/8 PASS,
job606c091972c449299e5bbdefd536a806. Rebuild9 zone và native parity chụp lại
đạt, nguồn dựng/guard được kiểm thêm trong snapshot index sạch.

## Tái dựng

```sh
artifacts/macos-dev/python art-source/map-integration/promote_map05_v2.py --verify
artifacts/macos-dev/python art-source/map-integration/export_map05_spatial.py
artifacts/macos-dev/python -m unittest discover -s art-source/map-integration -p 'test_map05*.py' -v
```

Trong Unity: mở CombatArena sạch ở Edit Mode, dùng
**Huyen Lo → Map Artwork → Integrate approved Map05 into CombatArena**.
Build/Rebuild dùng source selection hiện hành. Font-save guard opt-in chỉ bảo vệ
font dirty trong lượt authoring/test; không restore/save/stage font hay đổi runtime
input. Sáu file dirty được so hash đầu lượt; mọi giới hạn còn lại ghi trong evidence.

Lúc bàn giao trước nghiệm thu, CombatArena Play tại Map05, không Pause, không modal/DEV overlay,
nhân vật Kiếm Lv13 đã nhận Q10 bằng fixture; Q8 đủ điều kiện portal. HP/MP đầy,
AI và damage thông thường bật, không invulnerable, không fast cooldown/test damage.
Progression mặc định/scene serialized không thay đổi bởi fixture. Phím RightArrow
tổng hợp sau khi kích hoạt Unity bằng OS đã dịch chuyển player2.688u; action refs
đúng, không ép Enable map hoặc đưa review repair vào gameplay. Action map tự tắt
khi Unity mất focus theo policy gốc và bật lại khi nhận focus. Chơi thử bằng cách
chọn Unity rồi click Game View. Người dùng sau đó xác nhận đã trực tiếp kiểm tra
và phê duyệt gameplay Map05 ngày 2026-12-10.

## Nghiệm thu cuối và bước tiếp theo

Phê duyệt của người dùng đã được ghi vào approval/manifest/spatial/physics,
trạng thái `GAMEPLAY_APPROVED`; checksum và source locks đồng bộ. Exporter giữ
phê duyệt này khi tái tạo metadata. Artwork/geometry và gameplay không sửa lại.
Đã thoát Play không save; hash scene giữ nguyên nên fixture thử Lv13/Q10
không trở thành dữ liệu chính thức. Full PlayMode116/116 và EditMode8/8 PASS.
Bốn pha native được chụp lại từ root gameplay sau full suite:0 pixel RGBA khác.
Scene đang sạch ở Edit Mode,25 mob (13 bee/12 bandit),51 Collider2D,
0 missing script và0 missing reference trên scene/components và hai definition mob.
Tất cả file ngoài danh sách metadata/báo cáo/roadmap được so hash đầu lượt;
scene, các map khác, actor/NSO gameplay,5 font SDF và lockfile giữ nguyên.
Map05 được đánh dấu **hoàn tất tích hợp local — GAMEPLAY_APPROVED**.

Console gốc có0 error và1 warning của Unity AI Toolkit Account API không truy cập
được trong30s; đây là dịch vụ Editor, không phải lỗi compile/gameplay Map05.
MCP phân loại nhầm log TestRunner `Saving results` thành Exception và các log
setup/cleanup thành Warning. Đã đối chiếu bộ đếm native `LogEntries.GetCountsByType`
và ResultsWriter.cs:34 (`LogType.Log`); không sửa package hoặc suppress test.
Các log/counts được lưu riêng ngoài Git. Helper audit in-memory dùng EntityId theo
API Editor hiện cài; không tạo/sửa C# asset để kiểm tham chiếu.

Phạm vi công việc là thay tám map NSO mock bằng artwork Huyền Lộ. Sau checkpoint
Map05 và CI được xác minh PASS, bước tiếp theo là Map06 Xích Nham Cốc ở phạm vi
artwork/physics/Height Review, chuẩn bị mob và spatial binding; chưa thay CombatArena
hoặc promote Map06 trước người dùng duyệt. Không triển khai Inventory/G-B/Pha R
hay production roadmap toàn dự án trong nhiệm vụ thay map này.

Danh sách file mới: [new-files.txt](exports/bach-van-nhai-approved-v2/new-files.txt).
CI Map04 đã được xác minh bằng gh CLI đã xác thực: [run48118861610](https://github.com/nrin31266/rpg-online/actions/runs/48118861610),
commit3439d4fd7a45, Ubuntu và Windows đều success. Trạng thái checkpoint/remote được bàn giao riêng;
sáu file dirty vẫn bị loại khỏi tập stage, không merge main.
