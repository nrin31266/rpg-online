# Map07 — Cổ Ấn Cấm Địa: tích hợp Height V2 và gameplay gốc

**APPROVED_ARTWORK / GAMEPLAY_APPROVED.** Người dùng duyệt chính xác Height V2 và cho phép tích hợp ngày11/12/2026. Báo cáo này sở hữu trạng thái gameplay; [review V1/V2](MAP07_REVIEW.md) giữ lịch sử thiết kế, không thay cho nghiệm thu gameplay.

Baseline `Son-world-maps`, commit `9084fe432f0636c949896afba5bbc97d9db46daa`; Full Map06 134/134 và CI Ubuntu/Windows đã PASS. Môi trường hiện hành: macOS ARM64/M1 Pro, Unity6000.5.9f1, MCP10.0.0, Python3.12.3/Pillow10.2.0 có Raqm qua `artifacts/macos-dev/python`. Không nâng cấp, cài dependency hoặc sinh sprite mới. Không stage/commit/push/merge.

## Approved-v2 và nguồn độc lập

[Approval](../../art/maps/co-an-cam-dia-approved-v2/approval.json), [manifest](../../art/maps/co-an-cam-dia-approved-v2/manifest.json), [canonical build](../maps/co-an-cam-dia-approved-v2/build.py), [assembly](exports/co-an-cam-dia-approved-v2/assembly.json), [physics](exports/co-an-cam-dia-approved-v2/physics.json), [spatial](exports/co-an-cam-dia-approved-v2/spatial.json), [SHA256SUMS](../../art/maps/co-an-cam-dia-approved-v2/SHA256SUMS).

- Promote exact `previews/map07-height-v2`; canonical layout/geometry/route graph và bitmap không đổi. Giữ approved-v1, Height V1 và V2 byte/hash.
- Canvas18144×4032px, PPU96,189×42u,40 module/70 placement. Native module source và PNG riêng; không dùng panorama làm sprite, không input preview/cache trong canonical assembly locks.
- Environment tĩnh một pha. RGBA SHA-256 `35523b8fc56200ad3b148d1bb1f9e508607839c7021e3dddb64aeb24bea9e97c`.
- Canonical `build.py --verify` đã PASS trong thư mục tách biệt chỉ có dependency đã khóa và ledger, không có `previews/` hoặc Unity cache. Các helper approved-v1 là dependency đọc, không sửa chúng để hợp thức hóa checksum.
- Kết quả parity Unity production và kiểm chứng cuối được ghi tại [verification](exports/co-an-cam-dia-approved-v2/verification.json).

## Geometry và physics

37 surface IDs,36 source collision entries:16 solid,20 one-way; alias/coplanar merge thành35 collider mặt đứng. Thêm2 world boundary và1 camera confiner, tổng38 collider ở map root. Không body collider kín thân overlap, không DropThrough, không alpha collider hoặc collider ẩn sửa placement.

Ba tuyến thấp/giữa/cao có sáu route đi/về. Bốn overlap `OV_OUTER`, `OV_LEFT`, `OV_HALL`, `OV_RIGHT` gồm10 cao độ; LEFT/HALL có ba tầng. Hai cầu ở ngoại vi và trung sảnh, bậc72–144px. Giữ Ancient architecture, opaque foundation, background/foreground và Cấm Điện. Motor/gravity/jump/input/shared sorting/camera không đổi.

Traversal production chỉ đặt player một lần ở đầu mỗi tuyến độc lập; chạy motor thật qua mọi waypoint và quay về, không teleport giữa đoạn hoặc double jump. Đầu tây kiểm đến2u để không kích hoạt EdgeExit thật ở0,8u; việc đi qua EdgeExit được kiểm riêng bằng transition thật. Review V2 lịch sử kiểm toàn canvas. Số nhảy production đi/về: thấp7/8, giữa5/7, cao7/9; mọi tuyến airJump0. Log thực tế nằm trong verification.

## Roster và placement

Source production có **23 actor**, không dùng roster artwork proposal:22 `arena-218` Cổ Ấn Đao Vệ Lv20 và1 `arena-141` Huyền Nham Cự Thú Lv20. Không có203/Xích Nham Lực Sĩ hoặc NPC. Giữ object identity, definition/prefab/animation/visualScale, level, original spawn group, fixedAppearance/LinhBiến và gameplay policy.

22 guard:6 thấp,10 giữa,6 cao. Mỗi actor gắn surface/feet/walk/patrol từ Height V2. 10 patrol đề xuất hẹp dưới0,7u được nới spatial quanh home thành±0,75u trong walk bounds theo cùng chính sách tích hợp Map06; `reviewPatrolLocal` giữ số đo gốc để đối chiếu. Không sửa AI hoặc thêm khả năng leo tầng. Guard không lấn sân Boss. Normal respawn25s giữ cùng tầng.

Sprite Huyền Lộ mới của203/218/141 chưa có; tái sử dụng sprite/prefab/animation NSO gameplay hiện hành hợp lệ, guard scale0,8 và Boss1,15. Không có MISSING ART marker, proxy tĩnh, review rig hoặc input repair trong production.

## World Boss hiện hành

Boss141 thật dùng local `BambooProbeCombatSession`/`BossEncounterState`, home(167,25;15,75), walk/patrol X162,25–172,25. Sân X145,5–189/Y15,75 chứa combat disk15u, dư6,75u ở hai đầu; không có upper platform trên sân. Normal guard không vào sân. Giữ nguyên scale1,15; actor không có bodyCollider, hurt/select theo hình học phân tích hiện hành. Canvas sprite4,75573×3,01875u; không thu nhỏ Boss để vừa địa hình.

Runtime scaled Lv20 thực tế: HP14859,ATK185,DEF18,ACC140,EVA60,speed2,2,attackInterval1,8. [World owner](../../docs/01-design/world-and-content.md#world-boss) nêu baseline32000HP/160ATK/25DEF và world respawn15phút; local asset scaling hiện hành chưa khớp baseline đó, demo override respawn60s. Đây là giới hạn implementation có từ trước, không thay stats hoặc respawn để làm nhiệm vụ thay map. Guard Lv20 HP1651,ATK100,DEF18,ACC140,EVA60,speed2,2,interval2,1. Không thay stats.

Native AI đã quan sát đủ Basic, NhamTrảo, ĐịaChấn, NhamThạchRơi; có telegraph, sát thương thật và reset10s khi player rời sân. Boss death/drop/quest credit/respawn60s và melee/projectile từ hai phía được kiểm bằng test integration. Không tự triển khai Boss mới.

**Giới hạn reward gốc:** `ProgressionCurve.ComputeMobExp` trả0 cho Boss và playerLv20; `ComputeMobGold` trả0 cho Boss. Boss phát pile loot qua `GroundLootTable.RollBossLootPile`; Kim Nguyên Bảo được nhặt vào túi rồi bán250Vàng/thỏi theo [reward owner](../../docs/01-design/items-and-economy.md#regular-loot-outcome), không auto-credit khi chết hoặc khi pickup. Test normal farm dùng Lv19 để kiểm EXP đủ điều kiện. Bảng reward USER-APPROVED hiện hành cũng quy định Boss0directGold/0EXP; không dùng đoạn EXP×6 cũ ở combat guide để sửa pipeline này.

Đây là local runtime có threat/contribution/retarget/cadence, không chứng minh World Boss online/Dedicated, nhiều người chơi hoặc durable reward đã triển khai.

## Q11/Q12 và chuyển vùng

- Map06 → Map07 là `exit_xnc_to_coan` **EdgeExit** gốc, Lv15 + Q11Completed; không biến nó thành SpecialGate mới. Huyền Môn/SealPlacement_3 Map06 giữ nguyên.
- Q12 source thực tế: **Lv17 + Q11Completed**, Lâm Bá nhận/trả; vào Map07, giết10 guard218 rồi1 Boss141; reward1000gold,0questEXP. Proposal cũ Lv20 không sở hữu contract. Không thêm NPC/quest prop, không biến trang trí cổ văn thành interactable.
- Map07 → Map06 là `exit_coan_to_xnc`, Lv1,không quest; vị trí(0,8;18), arrival Map06(178,5;11,25). Forward arrival từ Map06 đổi Y19,5→18 theo sàn Map07 mới, X1,8 giữ nguyên. Đây là binding ngoài Map07 duy nhất cần đổi; trigger/gate policy ngoài07 không đổi.
- Map07 default entry và SafeAnchor `anchor_coan` ở(4;18). Anchor binding/heal dùng service gốc. **Hồi Sinh Phù hồi sinh tại chỗ**; F5/reset dùng spawn hiện hành của zone, trùng vị trí đầu Map07. Nút death UI “về điểm an toàn” đưa về Vân Khê Thôn theo code gốc và [death owner](../../docs/01-design/combat-and-character.md). SafeAnchor dùng cho khôi phục phiên theo World/Online owner; local prototype chưa chứng minh online recovery. `BoundSafePosition` chưa được native reset consumer đọc; không phát triển hệ thống respawn mới hoặc tuyên bố teleport bởi anchor. Không có portal Map07→Map08.

Q11 integration dùng fixture điều kiện/material, sau đó tương tác smithing, ba seal thật, tiêu vật phẩm, turn-in và kiểm gate thật (incomplete/Lv14 bị chặn; Lv16+completed qua được). Q12 chỉ fixture prerequisites, rồi accept/10 native guard kills/native Boss kill/turn-in qua service gốc; không fake kill credit. Đây không phải hành trình tự nhiên từLv1 hoặc thao tác NPC bằng phím vật lý.

## Kiểm thử, bảo toàn và fixture

Kết quả job, từng suite,134 baseline cases, parity, rebuild9zone, hashes và danh sách file nằm tại [verification](exports/co-an-cam-dia-approved-v2/verification.json). Kết quả cuối trên đúng revision/working tree tích hợp:

| Kiểm chứng | Kết quả |
| --- | --- |
| Canonical rebuild làm việc và dependency-only checkout không preview/cache | PASS |
| Python approved source |21/21 PASS,58,015s |
| Python toàn bộ map regression |89/89 PASS,225,084s |
| Tooling regression |7/7 PASS |
| EditMode liên quan |9/9 PASS,9,165s |
| Map07 PlayMode integration |12/12 PASS; strengthened physical-drop case và2 geometry consumers cũng PASS sau đó |
| **Full PlayMode** |**161/161 PASS,0fail,0skip,3578,739s** |
| Baseline Map06 |**134/134 tên ca hiện diện và PASS**, đối chiếu kết quả từng ca |
| Rebuild toàn bộ zone |9/9 geometry/collider/tile/roster/spatial khớp |
| Native production parity |0pixel khác,18144×4032RGBA |
| Approved artwork ledgers |11ledger/1436hash entries PASS |
| GUID/meta |3635file cuối sau TestRunner cleanup,0error/0warning; trước Full3637file cũng0/0 |
| Liên kết tài liệu |766repository links và các link Map07 hợp lệ |
| Git LFS fsck / index guard / working-tree policy / diff --check |PASS; không stage |

Không skip hoặc áp BASELINE-UI-001. Các lần chạy harness đầu được giữ trong raw evidence ở `/tmp/huyen-lo-map07-integration`; lỗi đã xác định gồm: kỳ vọng EXP ởLv20/Boss không đúng reward owner, nhầm scroll revive tại chỗ với reset spawn, gộp ba tuyến dài vượt timeout180s của một ca, và live input ghi đè SetMove ở assertion biên đông cũ. Sửa fixture/assertion theo source gốc; tách ba route độc lập, mỗi route vẫn đi/về liên tục và giữ timeout180s; biên đông phải vừa thực sự di chuyển tới vừa bị chặn. Không thay AI/stats/reward/motor/input production. Các consumer source-selection Python02/05/06 cập nhật danh sách approved từ4/6→7 đúng owner hiện hành.

Bốn probe bổ sung bằng Execute thật giữa các tầng13,5↔21 và21→28,5u, melee/cung đều trả “Ngoài tầm / khác nền / bị vách chắn; giữ mục tiêu”,0cast và HP target không đổi. Đây là kiểm từ chối các khoảng chênh7,5u đã thử; không suy ra mọi skill ở mọi khoảng cách đều không thể xuyên tầng. Sorting actor thật80 giữ nguyên; physics/presentation V2 được kiểm trong Full. Probe chỉ đặt vị trí độc lập, không dùng làm bằng chứng traversal.

Console native sau Full:0error,1warning Unity Account API timeout30s đã có trong môi trường Editor; không clear/suppress. Không coi log TestRunner bị MCP phân loại nhầm là runtime exception.

Test fixture chỉ trong Play memory: level/kit/class, prerequisites, AI off cho traversal/weapon kills, invulnerability/unlimitedMP khi không đo incoming damage; HP refill để quan sát đủ Boss pattern. Normal loot test đặt RNG0,1 qua test seam gốc để mỗi tầng thực sự có physical drop rồi kiểm support/pickup; không grant item hoặc dùng SpawnDebugDrop, không kiểm tỷ lệ rơi tự nhiên bằng ca này. Native damage test bật AI và nhận sát thương thật. Không thay default save hoặc lưu fixture vào scene. Test SubmitIntent tách khỏi phím vật lý; người dùng sẽ nghiệm thu input/camera/feel.

Snapshot đầu lượt7084 file; giữ nguyên năm SDF và lockfile đã dirty. So sánh scene trước/sau theo GlobalObjectId của root/23 actor, serialized component/spawn của8 zone khác, camera và interactable policy. Rebuild9zone chỉ để xác minh rồi trả đúng byte scene tích hợp đã lưu để bảo toàn actor fileIDs; không lấy scene fixture làm dữ liệu chính thức.

Không thay AI/combat/quest/motor/input/camera, không polish Map01–06, không triển khai Map08/Inventory/production roadmap. Chỉ cập nhật các consumer source-selection từ6→7 map approved và assertion của review Map07 theo nguồn đã duyệt; giữ các assertion geometry/policy/identity.

## Kiểm tra hiệu năng

So sánh environment Height V2 và production:70 SpriteRenderer,38 collider không tính player,37surface; texture allocation liên quan989986472byte ở cả hai. Catalog40 PNG,rawRGBA534650112byte,PNG1061492byte. Production thêm23 actor thật thay proxy tĩnh của review. Không suy memory ảnh nén thành GPU residency hoặc FPS. Batches/SetPass và CPU/GPU frame time **N/A** vì chưa có counter so sánh hợp lệ/release profiling; không đổi texture scale/quality, pipeline hoặc thêm streaming. Xem [số đo và giới hạn](exports/co-an-cam-dia-approved-v2/performance.json).

## Bàn giao nghiệm thu

Các kiểm chứng cuối đã hoàn tất. Trạng thái bàn giao được quan sát và ghi trong verification là CombatArena/Map07, Play không Pause, player ở đầu map, kit phù hợp Q12, AI thật/input gốc, không modal/overlay, Boss141 thật ở Cấm Điện. Fixture eligibility chỉ runtime; không đặt thẳng player vào sân Boss. Dừng **GAMEPLAY_REVIEW_PENDING**, chờ người dùng duyệt gameplay.


Trạng thái cuối đã quan sát: CombatArena/Map07,Play=true,Pause=false,timeScale1; player(4;18,015),grounded,Lv19,HP1356/MP608; Q11Completed,Q12active/killguard0/10;23actor,Bossalive,AIon,invulnerability/unlimitedMP/gatebypass=false; modal=None,entryPrompt/devpanel/overlay=false. Console native0error/0warning tại bàn giao. Scene asset khớp byte bản tích hợp trước rebuild/runtime probes; fixture không lưu.

Unity Game View đã hiển thị đúng entry/HUD/Q12 qua native screenshot. Công cụ click native báo `noWindowsAvailable`; OS application focus=false nên action map gốc đang disabled dù component input enabled. Người dùng chọn Unity và click Game View để OnApplicationFocus gốc bật map; không fake focus, ép Enable hoặc đổi runInBackground. Phím vật lý/feel là phần nghiệm thu trực tiếp, chưa tự tuyên bố PASS.

[Handoff state](exports/co-an-cam-dia-approved-v2/handoff.json), [134-case coverage](exports/co-an-cam-dia-approved-v2/baseline-coverage.json), [161-case results](exports/co-an-cam-dia-approved-v2/playmode-cases.json), [changed files](exports/co-an-cam-dia-approved-v2/changed-files.txt). Trạng thái cuối **GAMEPLAY_REVIEW_PENDING**; không stage,commit,push hoặc merge.


## Checkpoint được người dùng phê duyệt

Ngày2026-12-11, người dùng xác nhận đã trực tiếp nghiệm thu và chính thức duyệt gameplay Map07; cho phép commit/push checkpoint riêng trên `origin/Son-world-maps`. Trạng thái hiện hành **GAMEPLAY_APPROVED**. Phần bàn giao pending phía trên là evidence lịch sử; [checkpoint](MAP07_CHECKPOINT.md) sở hữu kết quả chốt/CI. Không thiết kế lại artwork hoặc gameplay.

Q12 trong `QuestCatalog.cs` yêu cầu **Lv17 và Q11Completed**, vì vậy playerLv19/Q12active hợp lệ theo luật nhiệm vụ. Level/kit và Q11Completed đã được dựng bằng DEV runtime để nghiệm thu, không phải hành trình tự nhiên. Không sửa requirement. Checkpoint thoát Play không save, scene asset khớp hash đã Full161PASS và default boot giữ dữ liệu gốc.
