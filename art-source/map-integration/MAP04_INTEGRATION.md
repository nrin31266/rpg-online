# Map04 — Trúc Ảnh Lâm: tích hợp CombatArena

Trạng thái: **USER_APPROVED_LOCAL_INTEGRATION** (2026-12-09). Artwork là
**truc-anh-lam-approved-v2**, promote đúng `map04-height-v1` đã được người dùng duyệt.
Checkpoint Map03 vẫn là `e5171707fe89013561d0df2a86b685338e8a4831`;
Checkpoint Map04 được cho phép commit/push ngày2026-12-09; xem
[checkpoint](MAP04_CHECKPOINT.md) cho kết quả cuối milestone.

## Source và tái dựng

Canvas 20160×2592, PPU96, 210×27u. Giữ nguyên 37 PNG module, ba overlap,
ba tuyến cầu, movement và camera. Panorama PNG/RGBA khớp bản preview đã duyệt;
hai bộ tape reference/environment có bốn hash RGBA theo pha nước khớp preview.
Panorama chỉ là output, không phải đầu vào Unity. 22 actor minh họa trong artwork
không được đưa vào assembly production; roster gameplay có 24 actor gốc.

`renderer.py` giữ nguyên byte vì Map05–07 khóa file này như helper.
`renderer_v2.py` dùng recipe trên module riêng và kiểm approval-v2/history;
không thay helper mà các map khác đang dùng. Lịch sử v1 ở
`art-source/maps/truc-anh-lam/approvals/`. Source approval kiểm khóa trước ghi.
Marker `support_px` của actor minh họa được đồng bộ với cầu mới; không đổi vị trí
hay pixel actor đã duyệt. Route link thêm chiều ngược; không đổi waypoint.

```sh
python3 -B art-source/maps/truc-anh-lam/build.py
python3 -B art-source/maps/truc-anh-lam/build.py --verify
python3 -B art-source/map-integration/export_map04.py
python3 -B art-source/map-integration/export_map04_spatial.py
python3 -B -m unittest discover -s art-source/map-integration -p test_map04.py -v
```

Sau promote, không chạy lại `--height-preview` để cộng delta lần hai.
`--refresh-routes` chỉ cập nhật khóa/audit metadata, giữ nguyên tape đã duyệt.

Unity menu: **Huyen Lo → Map Artwork → Integrate approved Map04 into CombatArena**.
Phải mở CombatArena sạch trong Edit mode. Builder dùng chung giữ root/identity,
thay NSO135, nối binding và lưu scene. Source selection: Map01–04 ApprovedModules,
Map05–08/Sandbox NSO. Review rig/camera/actor QA không có trong production.

## Spatial và gameplay

Bảng đầy đủ: `exports/truc-anh-lam/mob-placement.csv`, `spatial.json`.
Giữ 4 Sương Lang Lv4, 10 Trúc Giáp Thú Lv8, 10 Huyền Nhãn Phong Lv10;
slot, definition, spawnGroup, fixedAppearance, Linh Biến và offset patrol gốc.
Không sửa AI, stats, EXP, drop, input hoặc UI.

SafeAnchor/entry (3,3.75)u; arrival Đông (208.5,10.5)u.
Hai EdgeExit giữ identity/level/quest/policy. Chỉ đổi tọa độ/return arrival cần
thiết ở kết nối Sương Hoa Nguyên và Bạch Vân Nhai, không đổi geometry lân cận.
`SealPlacement_1` thật ở (105,9.75)u, QuestProp Lv15/Q11. Trấn ấn nứt TA4/Q8
trong artwork vẫn là cảnh vật, không sinh quest object mới.

31 solid, 55 span one-way nguồn; merge coplanar cho 88 collider map gồm bounds/
tường. DropThrough tắt như bản đã duyệt. Suối là cảnh vật, không thêm water trigger.
Hai mặt đứng overlap độc lập; thân đất trên kín, actor dưới vẽ phía trước.

## Bằng chứng và giới hạn

Raw ảnh/log/job ở `/tmp/huyen-lo-map04-production/` (không vào Git).
`previews/map04-height-v1/verification.json` giữ kết quả giai đoạn review:
9 bài motor/route có PASS qua các lượt đích, bảy tuyến đi/về, 16 frame Unity parity
0 pixel khác. Kết quả này được tái sử dụng khi physics/route/tape không đổi.
Phiên tích hợp kiểm lại source render và so hash tám pha với preview.

Hai Giáp Thú slot 0/1 dưới BR_A được kiểm patrol với actor thật: 302 mẫu,
khoảng hở sprite đến đáy cầu **40px**. Kiểm tấn công native trên cùng tầng đã PASS;
không nới collider, hạ terrain hay xóa cảnh báo proxy 138px+18px bảo thủ.

Fixture production kiểm 24 actor patrol, ba loài tấn công gây sát thương/quay về,
weapon kill cấp 4/8/10, EXP/gold và respawn native. Một potion rơi tự nhiên tại
(53.75,9.75)u đã được nhặt trên tầng overlap. AI được tạm dừng chỉ trong fixture
weapon/loot; test AI riêng bật AI gốc. Không dùng HurtMob để giả weapon kill.
Lần fixture đầu dùng kit Lv20 rồi hạ cấp không hợp lệ; retry dùng kit/skill đúng
cấp, giữ nguyên assertion, gameplay và thời gian chờ.

Fixture Q11 kiểm inactive quest, Lv14, khoảng cách, smithing thật, tiêu mảnh ấn,
mask và không đếm trùng. DEV chỉ thiết lập eligibility/kit; không tuyên bố đã chơi
trọn hành trình Q11 tự nhiên. Portal hai chiều, chống ping-pong, HP/MP/EXP/gold,
bag/quest identity, SafeAnchor và revive được kiểm riêng.

Regression topology NSO135 được đổi thành canvas/module/collision Map04; không
đổi assertion combat/UI, RNG, timing hoặc baseline UI exception. Phải import file
test trước retry để tránh Test Runner dùng DLL cũ khi Editor mất focus.

Số liệu Editor không chứng minh FPS production. Chưa benchmark Player build,
network, Dedicated hoặc hành trình quest tự nhiên. Không tạo streaming framework.

## Kết quả chốt lượt tích hợp

| Kiểm tra | Kết quả thực tế |
| --- | --- |
| Compile/Console phiên Play bàn giao | Không compile error; Console error 0 |
| EditMode | 28 MapArtwork +5 quest/world =33 PASS |
| PlayMode | 31 regression có sẵn +5 production Map04 có PASS qua các lượt đích; không phải một job36/36 |
| Route Height V1 | Tái sử dụng9 testcase đã PASS vì collider/waypoint/tape giữ nguyên |
| Python | 27 artwork +5 Map04 exporter +6 Map02 consumer +8 Map03 =46 testcase có PASS; tận dụng kết quả tape còn hợp lệ |
| Native Unity parity mới | 8/8 frame reference/environment ×4 pha, 0 pixel khác |
| Build/verify artwork | PASS, 37 PNG module không đổi, panorama giữ byte/RGBA preview |
| Canonical checksum tám map | 957/957 PASS |
| GUID/meta | 2979 file, 0 lỗi, 0 cảnh báo |
| Full arena rebuild riêng | 9/9 zone không đổi; camera không đổi; Map04 approved-v2,24 actor |
| Dependency closure | 179 file cần thiết tồn tại, không thiếu reference; file mới lớn thuộc LFS hoặc allowlist chính xác |
| CI preflight/LFS/diff | `check_staged_files.py --all`, quét untracked, `git lfs fsck`, `git diff --check` PASS |
| Input người dùng | Trả lời **“tốt”** sau ←/→, ↑ ngắn/giữ và đổi focus |

Rebuild kiểm chứng dùng Unity6000.5.9f1 trong bản sao project/source ở `/tmp`,
không chép scene hay asset phát sinh về project chính. Lượt Null graphics không
import được atlas cao; sau graphics import hợp lệ và đối chiếu chi tiết,
9 zone cùng camera khớp. Các lỗi khởi tạo transport/domain reload không được
đếm thành lỗi gameplay. Chưa chạy CI remote/Unity Windows trong lượt không push này.

Production root: **674 GameObject,111 Tilemap,380 SpriteRenderer,88 Collider2D**,
6717 placement,92 sprite input. Texture RGBA quy đổi204,73MiB; Profiler texture
408,80MiB trong Editor. Một mẫu runtime đang cập nhật: main8,15ms, render8,21ms,
total14,39ms;148 StandardDrawCalls,46 DynamicBatches,81 dynamic-batched draw calls.
FrameTiming mẫu khác CPU16,82ms, GPU0 không hữu ích. Mẫu lúc Editor background
không chạy/render trả0 được loại khỏi đánh giá. Đã hoàn trả `runInBackground=false`
sau phép đo; không đổi ProjectSettings/focus guard. Đây không phải FPS production
hoặc benchmark đủ dài để quyết định tối ưu.

1755 file ngoài Map04/scene/font được đối chiếu hash không đổi; thêm37 module
Map04 giữ nguyên byte. Map01–03,05–08, NSO, artwork mob/nhân vật và runtime code
không thay. Năm font SDF đã dirty từ trước vẫn để ngoài phạm vi; ba font nhận thêm
glyph động khi Editor chạy UI. Không stage/restore chúng, lockfile hay build-report
có sẵn. Không sửa runtime/camera/movement/UI/quest hoặc policy LFS.

Panorama SHA-256:
`01bfbb160a75c3c6ab2035bb3877dc37effe6ae0d50fd3596f615649e363cb36`.
Ảnh Game View có HUD: `/tmp/huyen-lo-map04-production/gameviews/` (6 overlap,
3 cầu và cửa Tây). Native panorama Unity:
`/tmp/huyen-lo-map04-production/unity-parity/assembly/native-phase-0.png`.
Bảng kết quả gọn: `/tmp/huyen-lo-map04-production/verification.json`.

Giữ CombatArena Play tại `mock_trucanhlam`, input/AI gốc bật, timeScale1,
không invulnerable fixture. F5 chính vẫn là chuyển nhanh Trúc Ảnh Lâm.
Phần kiểm chứng tích hợp bên trên ghi kết quả trước checkpoint. Người dùng đã
duyệt gameplay; kết quả Full PlayMode và checkpoint nằm trong MAP04_CHECKPOINT.md.
