# Map08 — checkpoint Luận Võ Đài và nghiệm thu tám map

**GAMEPLAY_APPROVED.** Người dùng trực tiếp nghiệm thu artwork, geometry, collider, mặt sân, spawn, camera và spatial binding Map08 ngày 2026-12-11; xác nhận cả tám map đã nghiệm thu và cho phép checkpoint, commit/push `origin/Son-world-maps`, hoàn thiện bàn giao. [Approval tích hợp](approvals/map08-gameplay.json) ghi nhận quyết định này. Không promotion artwork mới, redesign hoặc phát triển PvP.

## Phạm vi đã duyệt

| Thuộc tính | Giá trị xác minh |
| --- | --- |
| Zone / nguồn | `mock_luanvodai` / `luan-vo-dai-approved-v1` |
| NSO environment trước thay | #110 Khu báo danh; không xóa NSO gameplay assets |
| Package | [art/maps/luan-vo-dai](../../art/maps/luan-vo-dai/approval.json), approved-v1 nguyên byte |
| Canvas / PPU / world | 2880×1440 px / 96 / 30×15 u |
| Module / render | 40 local +2 shared racks; 43 texture entries gồm canvas primitive, 98 commands |
| Mặt sân | Một surface `court`, X1,5–28,5, Y4,5; rộng27u, không one-way/overlap/cầu |
| Collider root | 3 solid source +2 world boundaries +1 camera trigger =6; không auto-collider từ alpha |
| Spawn | A(10,5;4,5) hướng phải, B(19,5;4,5) hướng trái; cách9u; A là default entry |
| SafeAnchor | Giữ `anchor_lvd`, X3,5; Y3→4,5 để đứng đúng sân; policy cũ |
| Camera | Bounds30×15u; shared ortho5,625/viewport11,25u; không đổi camera/motor |
| Actor / portal | 0NPC,0mob,0Boss; không thêm opponent hoặc portal07→08 |

A/B là spatial points; B chưa có consumer gán team/trận. Hạo Vũ chỉ thông báo “sắp Online”; Q9 practice dùng quest action `CompletePvpMatch`, không chứng minh có trận PvP. Không có opponent, MatchId, countdown, combat hai player, win/loss, settlement, matchmaking hoặc networking đã hoàn thiện. Death/scroll/F5 giữ hành vi gốc. Xem [gameplay và kiểm kê logic trước/sau](MAP08_GAMEPLAY.md).

## Evidence nghiệm thu

- Full PlayMode **168/168 PASS, 0fail/0skip**, 3600,595s, job `8c773b07da0d40e98e78e18a463e1a4e`. Đủ161 tên/kết quả baseline Map07 +7caMap08; không áp dụng BASELINE-UI-001. [Kết quả từng ca](exports/luan-vo-dai/playmode-cases.json), [đối chiếu baseline](exports/luan-vo-dai/baseline-coverage.json).
- Native Unity parity **0pixel khác**, RGBA SHA256 `19ef6fb9b47f744241d44f47b5d2ba07ca4520049a12bbd0151a76c8197634c9`. [Parity](exports/luan-vo-dai/native-parity.json).
- Rebuild thật **9/9 zone** khớp geometry/collider/tile/roster/spatial. Map01–07 và Sandbox giữ nguyên; root identity, các actor/definition/animation/policy và camera được bảo toàn. [Rebuild](exports/luan-vo-dai/rebuild.json), [preservation](exports/luan-vo-dai/preservation.json).
- EditMode6/6, Python regression94/94 và source21/21 PASS ở lượt tích hợp. Hai assertion consumer cũ đã sửa theo bounds Map08 được duyệt trước Full; không đổi logic hoặc làm yếu assertion. [Verification gốc](exports/luan-vo-dai/verification.json).

Full/scene/artifact hashes được xác minh đầu checkpoint. Checkpoint không chạy lại Full, traversal tám map, Boss60s hoặc Height Review. Toàn bộ file Unity, C#, scene, assets và test giữ hash đầu checkpoint; scene khớp byte với snapshot Full PASS. Exporter chỉ đọc approval mới, cập nhật status/locks; exporter cũ được tái lập đúng SHA tại Full, tái lập đúng ba graph hash gốc, rồi đối chiếu graph mới bỏ metadata: commands/assets/physics/spatial values giữ nguyên. [Checkpoint integrity](exports/luan-vo-dai/checkpoint-integrity.json) ghi bằng chứng này và hash bảo toàn; verification gốc giữ hash lịch sử, không ghi đè để giả là graph metadata mới đã chạy Full.

Unity đã thoát Play an toàn về CombatArena Edit Mode sạch; không save fixture/runtime thành scene. Không bật input bằng code, không giả focus. Nhập phím cần Unity/Game View có focus theo input gốc.

## Phạm vi commit và kiểm tra repository

Checkpoint gồm scene tích hợp Map08; 41 texture PNG/meta được scene tham chiếu; Map08 builder và hai bộ Unity tests/meta; cập nhật assertion consumer và Python selection consumers; selection đủ8map +Sandbox fallback; exporter/graph/physics/spatial/input baseline; evidence ngắn, approval tích hợp và tài liệu bàn giao. [Danh sách candidate](exports/luan-vo-dai/checkpoint-files.txt) là phạm vi chính xác. Không sửa runtime C#, settings, artwork source/package, validator, workflow, threshold hoặc LFS policy trong Map08.

Năm SDF dirty và packages-lock.json giữ hash trước/sau, không stage/restore. LiberationSans cũng được kiểm bảo toàn. [Hash lịch sử](exports/luan-vo-dai/protected-files.json) và checkpoint integrity chứng minh byte, không dựa riêng `git status`. Không stage môi trường Python, cache, logs, credential, Library, snapshot tạm hoặc panorama đầu vào.

Gate cuối chạy canonical `build.py --verify`, exporter `--verify`, checksum/manifest/locks, GUID/meta, references, links, tooling, index guard `--all`, kiểm file mới/staged và ngưỡng500000byte, LFS fsck, whitespace. Một snapshot xuất từ staged index độc lập, có LFS payload, phải tự verify được bằng dependency đã stage; không dựa file untracked bên ngoài. [Kết quả gate](exports/luan-vo-dai/checkpoint-validation.json) ghi số liệu thực chạy. Tái sử dụng rebuild9/9, không làm lại cảnh đã duyệt chỉ để tạo evidence.

Commit message: `feat(world): integrate Luan Vo Dai and finalize eight-map world handover`. SHA/CI của chính commit này được báo sau commit/push, không tự tham chiếu trong nội dung commit. Chỉ hoàn tất gate CI khi quan sát đúng SHA và cả Ubuntu/Windows SUCCESS qua gh CLI. Đây là repository validation, không phải Unity PlayMode trên hai OS. Main/Son-world-mobs không bị cập nhật; không PR, merge/rebase, force-push, tag/release hoặc tự gửi thông báo.

[Tổng kiểm kê](MAPS_INTEGRATION_STATUS.md), [phạm vi toàn nhánh](BRANCH_REVIEW.md), [bàn giao trưởng nhóm](HANDOVER.md). Hoàn thành tám map không có nghĩa production gameplay/online đã hoàn thành.
