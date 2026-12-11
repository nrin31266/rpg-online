# Map08 — Luận Võ Đài: tích hợp approved-v1

**GAMEPLAY_APPROVED.** Người dùng trực tiếp nghiệm thu và duyệt artwork, geometry, collider, mặt sân, spawn, camera và spatial binding hiện hành. Tích hợp artwork và địa hình theo quyền người dùng đã cấp; không tạo Height Preview hoặc approved-v2 vì không cần redesign. Checkpoint cuối được cho phép commit/push riêng trên `Son-world-maps`. Đây là nhiệm vụ thay map, không phải triển khai PvP production.

## Checkpoint Map07 đã hoàn tất

Người dùng đã trực tiếp nghiệm thu Map07 và cho phép commit/push. Commit [31792f9c64c583f82c8bf872fad0cb34b75717ec](https://github.com/nrin31266/rpg-online/commit/31792f9c64c583f82c8bf872fad0cb34b75717ec) trên `Son-world-maps`: 457 file đúng phạm vi, SSH push và LFS **59/59 object** hoàn tất. [GitHub Actions 48737207261](https://github.com/nrin31266/rpg-online/actions/runs/48737207261) của đúng SHA: Ubuntu và Windows đều **SUCCESS**, kiểm bằng `gh`. Chỉ sau đó mới bắt đầu Map08. Local/remote HEAD khớp, ahead/behind 0/0; main và Son-world-mobs không đổi.

Full Map07 **161/161 PASS**, đủ 134 ca baseline, được tái sử dụng cho checkpoint vì C#, scene, assets và geometry khớp hash đã kiểm. Checkpoint chỉ đổi approval/status, dependency locks và tài liệu. Staged snapshot độc lập rebuild canonical và chạy Python 23/23 PASS, không phụ thuộc untracked/local tooling. Xem [checkpoint](MAP07_CHECKPOINT.md).

Q12 yêu cầu **Lv17 + Q11Completed**, vì vậy player Lv19/Q12 active hợp lệ về điều kiện. Kit/level/prerequisite đã được chuẩn bị bằng DEV runtime để review, không chứng minh hành trình từ Lv1. Không sửa quest requirement; fixture không lưu vào scene hoặc default save.

## Nguồn artwork và tái dựng

Nguồn duy nhất: [luan-vo-dai-approved-v1](../../art/maps/luan-vo-dai/approval.json), Current Polish02, Forest family. Approval gốc duyệt environment; tọa độ, physics và PvP proposal được kiểm trong lượt tích hợp này, không coi chúng là gameplay implementation.

| Thuộc tính | Kết quả |
| --- | --- |
| Canvas / PPU / world | 2880×1440px / 96 / 30×15u |
| Module native | 40 local + 2 giá Kiếm/Cung dùng chung |
| Placement artwork | 97 |
| Graph Unity | 43 texture entries, 98 commands, gồm một primitive màu canvas 1px |
| Animation / overlap | Một pha tĩnh / không overlap |
| Sân đấu | X1,5–28,5u, Y4,5u; rộng 27u |

Không dùng panorama làm sprite, bake actor hoặc thay pixel scale. Giữ nguyên kiến trúc võ đài, rào thấp, cờ, background/foreground và thứ tự lớp. [Panorama approved](../../art/maps/luan-vo-dai/review/panorama.png).

Canonical `build.py --verify` chạy bằng Python 3.12.3/Pillow 10.2.0 + Raqm hiện có trong dependency-only checkout **78 file**: PASS; source tests **21/21 PASS**, 9,883s. Không sửa renderer dependency hoặc checksum gốc, không cài thêm công cụ. [Adapter](export_map08.py) tái sử dụng AssetTable, HuyenLoMapBuilder, HuyenLoMapPhysicsBuilder và GameplayMapAuthoring.

[Assembly](exports/luan-vo-dai/assembly.json), [physics](exports/luan-vo-dai/physics.json), [spatial](exports/luan-vo-dai/spatial.json) khóa source/dependency. Reconstruction và native Unity production khớp **0 pixel khác** trên 2880×1440; RGBA SHA-256 `19ef6fb9b47f744241d44f47b5d2ba07ca4520049a12bbd0151a76c8197634c9`.

## Khảo sát gameplay gốc

Zone `mock_luanvodai`, NSO #110 widened 31×15 tile. Scene trước thay có **9 Collider2D, 0 mob, 0 NPC**, default entry (11,6;3). `anchor_lvd` là SafeAnchor Lv1 tại (3,5;3). Không có EdgeExit tới/về arena. [Dữ liệu trước thay](inputs/map08-existing-gameplay.json).

Đã đối chiếu ArenaMockZoneManager, BambooProbeArenaAuthoring, QuestSession/QuestCatalog/QuestStateMachine, ArenaNpcDialogueWindow, ArenaDevPanelView, ArenaEconomySession và combat runtime:

- Hạo Vũ tại Vân Khê có “Thách đấu Lôi Đài”, nhưng action chỉ thông báo tính năng Online sắp mở và giữ người chơi ở làng. Không có admission, teleport hoặc trận từ action này.
- Nút Dev “Luận Võ Đài” gọi `SwitchZone` để xem map; đây là lối vào prototype hiện hành. Nút Dev về Vân Khê là lối thoát kiểm thử, không phải match-return lifecycle.
- Q9 Lv12 + Q8 là nhiệm vụ tùy chọn. “Tỷ thí luyện tập” gọi `CompleteQ9PracticeDuel` → `OnActionTriggered(CompletePvpMatch)`, tiến quest mà không có đối thủ/trận. Q9 turn-in ghi JourneyPvPWin là hành vi prototype; không chứng minh thắng PvP. Không biến Lv12 thành điều kiện vào arena.
- Chưa có local/online opponent, team assignment, MatchId, countdown, matchmaking, combat giữa hai player, win/loss, settlement hoặc return checkpoint implementation.

Luật PvP mục tiêu trong design vẫn thuộc phạm vi gameplay/networking trưởng nhóm. Không triển khai hệ thống mới hoặc tạo dummy/mob/actor giả để tuyên bố PvP PASS. Không thêm NPC Hạo Vũ vào arena, không thêm portal Map07→08.

## Geometry, spawn và camera

Một standing surface `court`, mặt sân phẳng 27u. Ba solid regions đúng layout: foundation và hai pier bên X0–1,5 / 28,5–30u. Shared builder giữ hai outer boundary ngoài canvas và một camera trigger: **6 collider** trong map root. Pier chặn player trước outer boundary; không có collider mới cản giữa sân, ceiling, one-way, hố, trap hoặc hazard. Rào, mái và giá vũ khí chỉ là visual, không collider theo alpha.

Hai spawn spatial:

| Điểm | Feet world | Facing | Khoảng cách |
| --- | --- | --- | --- |
| A | (10,5;4,5) | Phải | 9u tới pier trái |
| B | (19,5;4,5) | Trái | 9u tới pier phải |

A/B cách nhau 9u. Đã đặt **một player thật** lần lượt tại mỗi điểm để kiểm support/facing/camera; không tạo team assignment hoặc đối thủ. Default entry đổi từ (11,6;3) sang A; B được giữ trong spatial metadata, chưa có match runtime consumer.

Artwork proposal không có SafeAnchor nhưng gameplay gốc có `anchor_lvd`. Giữ identity/kind/policy, chỉ Y3→4,5, giữ X3,5 để đứng trên sàn. Không tự xóa anchor hoặc phát triển Arena recovery. Death UI gốc về Vân Khê; F5/reset dùng default entry.

Camera bounds riêng Map08 là **30×15u**, camera gốc orthographic size **5,625**, viewport cao 11,25u. Hai spawn cùng nằm trong viewport khi player ở mỗi điểm; không hứa hai người ở tận hai biên vẫn cùng khung hình. Không autozoom hoặc đổi camera/motor/gravity/jump/input. Cinemachine Edit preview từng thay Main Camera.x lúc save; đã trả đúng transform đầu lượt bằng Editor và đối chiếu serialized data toàn camera khớp.

## Kết quả targeted tests

Bảy ca Map08 đạt PASS; MockGameplay hệ thống cũng PASS trong lượt `e4c7fda4a5d143d3810b053f723c65dd`. Ca MultiTier cũ kỳ vọng mọi map cao ít nhất 18u đã fail trên canvas arena approved 15u. Sửa riêng nhánh Map08 để kiểm exact bounds 30×15 và chứa đủ viewport 11,25u; giữ các assertion seam/support và các map khác. Retest **1/1 PASS**, 10,820s, job `0994decdc829418a922f5255d4a347d2`.

| Phạm vi | Bằng chứng thực tế |
| --- | --- |
| Traversal | Motor đi liên tục X2→28→2, không warp giữa đoạn, không jump/fall; sweep support mỗi 0,25u không seam |
| Biên sân | Đi thực tới hai pier bị chặn đối xứng, giữ grounded |
| Spawn/camera | A/B support, facing đối nhau, gap 9u; camera gốc nhìn thấy hai điểm |
| Jump/reset | Single 40ms apex 1,853281u; two-beat 2,861919u; tiếp đất và reset về A, không retune |
| Combat | Sword/Bow Execute từ chối khi target set rỗng; không có live hit/damage PvP để kiểm |
| Projectile/VFX | Rehearsal gốc chạy presentation; không giả damage hoặc đối thủ |
| Vào/ra | UI Hạo Vũ chỉ thông báo; nút Dev gốc vào/ra, giữ input component, HP/MP/gold/bag |
| Quest/death | Q9 action thật tiến quest sau DEV prerequisite; native death-return về làng |

Test dùng SubmitIntent hoặc button invocation, không chứng minh phím vật lý/feel. Fixture level/kit/class/Q8 và vị trí đo chỉ ở runtime; không lưu scene/default save. RunInBackground test được trả, input gốc được khôi phục. Không skip, làm yếu assertion hoặc áp BASELINE-UI-001.

## Regression và bảo toàn

EditMode **6/6 PASS**, 41,199s, gồm thay Map08 lặp hai lần, Map07 preservation và source selection đủ tám map. Python toàn bộ map regression **94/94 PASS**, 176,708s; adapter `--verify` PASS.

Native parity **0 pixel**; rebuild thật **9/9 zone** khớp bounds/collider/tile/roster/spatial. Root Map08 giữ GlobalObjectId. Tám zone ngoài Map08 và toàn camera giữ serialized data; anchor thay duy nhất là Y của `anchor_lvd`. Năm SDF và lockfile giữ hash đầu lượt. Runtime source, ProjectSettings, approved Map08 source/package không đổi byte.

Rebuild kiểm tra xong trả đúng byte saved scene để giữ fileID, cùng sáu output atlas/palette do chính rebuild phát sinh từ backup memory. Không xóa NSO assets. Cả tám target map chọn ApprovedModules; Sandbox giữ NsoMatrix. Mob/NPC/UI NSO còn dùng hợp lệ không đồng nghĩa environment mock vẫn được chọn.

**Full PlayMode cuối 168/168 PASS, 0 fail/skip, 3600,595s**; đối chiếu đủ **161/161 tên ca baseline** đều có mặt và Passed. Job `8c773b07da0d40e98e78e18a463e1a4e`. Chỉ chạy Full một lần trên bản cuối; C#/scene/assets không đổi sau đó. [Verification](exports/luan-vo-dai/verification.json) giữ job và kết quả cuối. Không chạy Full nhiều lần khi source/scene/assets không đổi.

## Hiệu năng và nghiệm thu

Environment có **98 SpriteRenderer, 0 Tilemap, 6 Collider2D**, 43 texture entries. PNG được import 157.820 byte; raw RGBA 76.465.156 byte; Editor Profiler texture allocation liên quan 147.263.682 byte. Không coi raw/compressed size là GPU residency. Batches, SetPass và CPU/GPU frame time N/A khi không có counter hợp lệ; không suy FPS production từ Editor, không thêm streaming hoặc đổi rendering pipeline.

[Parity](exports/luan-vo-dai/native-parity.json), [bảo toàn](exports/luan-vo-dai/preservation.json), [rebuild](exports/luan-vo-dai/rebuild.json), [tổng kiểm kê tám map](MAPS_INTEGRATION_STATUS.md). [Collider overlay native](exports/luan-vo-dai/collider-overlay.png) đã chụp từ geometry production, không lưu overlay/camera tạm vào scene. Sau kiểm chứng cuối mở CombatArena tại A, Play không Pause, input gốc, không modal/overlay. Arena không có đối thủ vì implementation hiện hành chưa có; không tạo actor giả. Dừng **GAMEPLAY_REVIEW_PENDING** để người dùng nghiệm thu environment và gameplay prototype hiện có.


## Trạng thái bàn giao đã quan sát

CombatArena / `mock_luanvodai`, Play=true, Pause=false, timeScale=1. Player tại A (10,5;4,515), facing phải, grounded, Lv12, HP814/MP362. Kit Lv12 là DEV runtime để review, không yêu cầu admission PvP. Quest mặc định không bị nhảy sang Q9 trong fixture cuối. Có 0 mob, 0 NPC và không có đối thủ giả. Modal=None, entry prompt/dev panel/collider overlay đều tắt. Invulnerability, unlimited MP và gate bypass đều false.

Console native: **0 error**, hai warning Metal “Ignoring depth surface load/store action as it is memoryless” sau capture; warning Account API timeout 30s đã xuất hiện ở cuối Full. Không clear hoặc suppress chúng, không coi là lỗi input/gameplay.

Component input gốc enabled; application focus=false nên action map bị disable đúng `OnApplicationFocus` hiện hành. Native click tool báo `noWindowsAvailable`: người dùng chọn Unity rồi click Game View để chơi. Không fake focus, ép Enable hoặc đổi runInBackground. Phím vật lý/feel vẫn là phần nghiệm thu trực tiếp.

[Ảnh Game View thực tế](exports/luan-vo-dai/gameplay-review.png), [panorama](../../art/maps/luan-vo-dai/review/panorama.png), [collider overlay](exports/luan-vo-dai/collider-overlay.png), [handoff state](exports/luan-vo-dai/handoff.json), [161-case coverage](exports/luan-vo-dai/baseline-coverage.json), [168-case results](exports/luan-vo-dai/playmode-cases.json), [file thay đổi](exports/luan-vo-dai/changed-files.txt).

GUID/meta cuối: 3723 file, 0 error/0 warning (trước TestRunner cleanup:3725 cũng0/0). Links repository766 hợp lệ; Git LFS fsck, index guard và kiểm riêng working-tree/untracked đều PASS. Diff --check PASS; staged index rỗng. Scene asset khớp byte snapshot bắt đầu Full sau mọi capture/fixture; năm font SDF/lockfile giữ hash đầu lượt. Không có fixture/camera capture/overlay được lưu. Không có thay đổi source/scene/assets ảnh hưởng behavior sau Full.

Trạng thái cuối **GAMEPLAY_REVIEW_PENDING**. Map08 chưa stage/commit/push. Tám environment map đã được chọn đúng artwork Huyền Lộ; nghiệm thu Map08 và phần PvP chưa triển khai là hai việc riêng.


## Phê duyệt và checkpoint cuối

Người dùng xác nhận nghiệm thu cả 8/8 bản đồ và cho phép chốt Map08. Trạng thái hiện hành **GAMEPLAY_APPROVED**; các đoạn REVIEW_PENDING ở trên là evidence bàn giao trước nghiệm thu. [Approval tích hợp](approvals/map08-gameplay.json) sở hữu trạng thái mới, giữ nguyên approved artwork package/version. [Checkpoint Map08](MAP08_CHECKPOINT.md) và [HANDOVER](HANDOVER.md) sở hữu kết quả chốt và hướng dẫn tiếp nhận. Không đổi gameplay, không chạy lại Full168/traversal/Boss lifecycle vì code/scene/assets/tests khớp hash đã PASS.
