# Map06 — Xích Nham Cốc: artwork, physics và Height V1

**REVIEW_PENDING — chưa promote, chưa tích hợp CombatArena.**
Ngày kiểm: 2026-12-11, macOS ARM64, Unity6000.5.9f1/MCP10.0.0,
Python3.12.3/Pillow10.2.0 có Raqm qua `artifacts/macos-dev/python` hiện có.
Không cài dependency, đổi phiên bản hoặc triển khai roadmap production.

## Checkpoint trước khi bắt đầu

Map05 đã hoàn tất và push riêng trên `Son-world-maps`:
[`f5050d06`](https://github.com/nrin31266/rpg-online/commit/f5050d06c2fb0d0bfa5f1dd1ddad333c6de981d9).
[CI48599177127](https://github.com/nrin31266/rpg-online/actions/runs/48599177127)
PASS cả Ubuntu/Windows, đúng SHA; Map04
[CI48118861610](https://github.com/nrin31266/rpg-online/actions/runs/48118861610)
cũng PASS hai OS. Xác minh bằng `gh auth status`, `gh repo view`,
`gh run view` và `gh run watch --exit-status`. Account VanSonNek có WRITE;
Git vẫn SSH. Full PlayMode checkpoint Map05116/116, EditMode8/8,
Python13/13; xem [checkpoint](MAP05_CHECKPOINT.md).

Chỉ sau CI PASS mới bắt đầu phần Map06. Không stage/commit/push Map06.

## Khảo sát và đối chiếu gameplay gốc

Nguồn: [approved-v1](../../art/maps/xich-nham-coc/approval.json),
manifest/layout/scene/SHA256SUMS, renderer/build/dependency locks, zone catalog,
`ArenaMockZoneManager`, `QuestSession`, `WorldInteractableSession` và scene
CombatArena đã lưu sạch. [Baseline trước thay map](inputs/map06-existing-gameplay.json)
ghi actor GlobalObjectId, definition path, slot, group, level, home/walk/patrol,
flags, sáu interactable liên quan và chữ ký các zone khác.

| Thành phần hiện hành | Kết quả khảo sát và phương án bảo toàn |
| --- | --- |
| Zone | `mock_xichnhamcoc`, NSO096, root `MapRoot_MockXichNhamCoc`; vẫn là nguồn gameplay hiện hành |
| Roster | 22 actor:9 `arena-222` Lv13 +13 `arena-203` Lv16;7 spawn-group; respawn25s; đều mặt đất;0 NPC |
| Vào từ Map05 | `exit_bvn_to_xnc`, EdgeExit Lv8/Q8; điều kiện giữ nguyên, chỉ đề xuất arrival Map06 mới |
| Về Map05 | `exit_xnc_to_bvn`, Lv1/không quest; arrival Map05(178.5,9) giữ nguyên |
| SafeAnchor | `anchor_xnc`, heal/range2/policy hồi sinh hiện hành; đề xuất feet(6,8.25) |
| Q10 | Collector từ mob222 và NPC nhận/trả nhiệm vụ hiện hành; không thêm NPC Map06 |
| Q11 | Material mob203, thợ rèn, shard inventory và `SealPlacement_3` Lv15/Q11; dùng đúng session hiện hành |
| Sang Map07 | `exit_xnc_to_coan`, **EdgeExit Lv15/Q11**, destination Map07(1.8,19.5) giữ nguyên |
| Về từ Map07 | `exit_coan_to_xnc`; đề xuất arrival Map06(178.5,11.25), không đổi portal/địa hình Map07 trong lượt review |

Ba trụ XN4/XN5/XN6 trong artwork là landmark trang trí; chỉ có một QuestProp
thực tế ở Map06. Số27 trong source art là QA candidate placeholders, không phải
roster. Không import chúng, actor QA hoặc chữ MISSING ART vào môi trường Unity.

Metadata artwork đề xuất entry Lv12/Q8 và Huyền Môn SpecialGate. Gameplay thật
đang Lv8/Q8 và EdgeExit Lv15/Q11. Phương án giữ nguyên luật/kind thực tế;
**cần người dùng quyết định cách biểu đạt Huyền Môn trước bước tích hợp**, không
tự viết lại quest/progression hoặc tạo gate logic mới.

## Thiết kế trước preview

Panorama gốc có ba đỉnh bậc gần đối xứng, nhiều bước72px liên tiếp, tuyến thấp
biến thiên19.5u. Cụm tây và cụm giữa lặp silhouette leo lên/xuống; bãi luyện bị
chia nhỏ, Huyền Môn đã là landmark tốt. Vì vậy Height V1 giữ palette sa thạch,
cây khô, khe sâu, trụ ấn và cổng native; hạ cụm tây, làm vách giữa bất đối xứng,
nối thềm đông thành đoạn ngang tới cổng. Không scale Y của bitmap.

| Chỉ số hình học tuyến thấp | Approved-v1 | Height V1 |
| --- | --- | --- |
| Canvas/PPU/world | 18432×3744 /96 /192×39u | Giữ nguyên |
| Tổng biến thiên cao độ | 19.5u | 9u |
| Chuyển tiếp lên: đi/về | 12/14 | 6/4 |
| Chênh mỗi chuyển tiếp tuyến thấp | 72px | 72–144px |
| Mặt phẳng chính dài | Phân mảnh bởi bậc | 21u,36u,24u,43.5u,24u,28.5u |
| Overlap | 3 | 3; thân đá kín, hai mặt đứng độc lập |
| Mặt đứng raw/unique audit | 75/73 | 75/72; một số mặt đứng trùng tọa độ được deduplicate |

Counts hình học không phải số lần bấm nhảy. Main-route guidance có bước đối
chiếu sàn one-way thực tế, ghi trong [compiled-route audit](previews/map06-height-v1/compiled-route-audit.json).
Khi one-way liên tục vẫn đỡ chân, route đi tới mép/đi theo tầng đỡ hợp lệ;
không giả định rơi xuyên sàn. Tests đi toàn tuyến và quay lại từ điểm kết thúc,
không teleport giữa các waypoint. Các phép đặt chân cô lập chỉ dùng đo support,
camera/envelope và hành lang thấp, không thay bằng chứng tuyến liên tục.

Lối Huyền Môn bắt đầu đoạn an toàn X165.75u, điểm cổng X174u:8.25u đi bộ,
không mob/patrol lấn vào. Không nước, lava, hazard nhiệt hay animation môi trường.

## Artwork và physics

[Adapter nguồn](export_map06.py) chạy compositor đã khóa chỉ đọc; resolved
operation graph tái dựng đúng RGBA từ35 module local và module shared. Không
đọc panorama làm sprite; PPU96, order/crop/mask/native kích thước giữ nguyên.
Approved-v1 export72 placements/45 assets; Height V1 export69/42.

[Height exporter](export_map06_height.py) chỉ viết preview riêng:6 terrain field
được dựng từ đúng geology/caps renderer gốc với mask/profile mới, các bitmap
props khác giữ nguyên và chỉ tịnh tiến theo support. Background không bị sửa;
backwall Huyền Môn đi cùng chân cổng. Approved source/helper/font không đổi.

Physics dùng builder chung: solid dưới, thin one-way6px phía trên, body trên kín
về hình nhưng không thành solid collider. Không drop-through mới. Review gồm
motor/input Võ Phục hiện hành, shared camera ortho5.625 và confiner192×39u;
không CombatSession, NPC, quái hoặc runtime quest fixture.

**Lỗi đã phát hiện và sửa trong Height V1:** các đoạn solid đồng mức đứng sát
nhau khiến thân player bị chặn ở seam x37.5u. Adapter gộp27 source solid spans
thành11 collider liên tiếp cùng Y, giữ nguyên hợp vùng và mapping
`sourceSurfaceIds`; one-way đã dùng merge hiện hành. Không đổi hình, mặt sàn,
motor hoặc physics builder chung. Test hành lang thấp yêu cầu đi/về không nhảy
được giữ nguyên để xác minh sửa đúng lỗi.

Một phép đo jump mới dùng `Time.time` tại thời gian scene dài đã giữ nhầm3
physics ticks thay vì2 vì sai số float, ghi181.84px. Harness đổi sang đúng2
ticks40ms, giữ nguyên expected179.35px/tolerance2px và motor; không tăng tolerance.
Lượt đang chạy bị domain reload khi chỉnh script đã loại khỏi kết quả nghiệm thu;
lượt cuối chạy lại toàn bộ lớp Map06 từ đầu sau import/rebuild sạch.

## Roster và spatial proposal

[Placement22 actor](previews/map06-height-v1/mob-placement.json) /
[CSV](previews/map06-height-v1/mob-placement.csv) giữ exact slot/identity/definition,
level/group/flags/respawn; đề xuất home, feet, same-Y walk và patrol trong7 bãi.
Có surface ID, mapped spans, headroom, body/status proxy, khoảng cách tới cổng,
SafeAnchor và QuestProp. Status bounds bảo thủ207×186px cho222,156×147px cho203;
native visualScale0.8 không bị đổi. Patrol nằm trong walk region và mọi bãi có
spacing lớn hơn thân actor. Group ID `XNC_LucSiUpperMid2` giữ nguyên nhưng đề
xuất chuyển tới thềm tây rộng; đây là thay đổi vị trí chờ duyệt.

Art Huyền Lộ mới cho cả hai mob còn thiếu. Definition/sprite NSO hiện hành đã
được đối chiếu bằng contact sheet; không thay identity hoặc tạo placeholder.
Tích hợp sau sẽ dùng `Mob_222.asset`/`nso-222-poses.png` và
`Mob_203.asset`/`mob-203.png` hiện hành. Bảng placement là đề xuất tĩnh;
AI/chase/attack, hitbox/HP bar, density, death/respawn/drop và quest/portal cần
smoke test với actor thật ở checkpoint gameplay sau khi người dùng duyệt art.

[Spatial proposal](previews/map06-height-v1/spatial-proposal.json) giữ mọi field
policy của6 anchor gốc, thêm riêng proposedPosition/proposedArrival, không áp
dụng vào scene. SealPlacement_3 đề xuất(113.25,6) ở thềm thấp vùng ấn; ba trụ
trang trí không nhận logic nhiệm vụ. Không tạo local save, loot hoặc hệ thống mới.

## Kết quả và bằng chứng cuối

**TECHNICAL PASS / REVIEW_PENDING** — các số/job cuối nằm ở
[verification](previews/map06-height-v1/verification.json).

Lượt cuối sau sửa seam: PlayMode **7/7 PASS**,0 FAIL/0 SKIP,244.832s,
job095400b0f6124980a0b66153258ffa36. EditMode **7/7 PASS**,4.644s,
jobfb3c183b20f84b7ebf0af0cfc8425bf7; gồm bảo toàn Map05 và input lifecycle.
Python review **7/7 PASS**, GUID/meta3421 file:0 lỗi/0 cảnh báo;764 local
links:0 broken anchor/0 missing file. Console native bàn giao:0 lỗi/0 cảnh báo.

| Tuyến liên tục | Nhảy đi | Nhảy về | Air jump |
| --- | --- | --- | --- |
| Main | 5 | 4 | 0 |
| Nhánh A | 3 | 4 | 0 |
| Nhánh B | 6 | 6 | 0 |
| Nhánh C/Huyền Môn | 4 | 0 | 0 |

Ba hành lang thấp dưới tầng đá đi/về không cần nhảy. Jump envelope40ms và
giữ nhịp hai đo179.3548/276.1843px; không retune. Camera bounds, reset,
independent overlap floors và visibility đều PASS.

Nguồn approved dựng lại byte-exact trong snapshot tách biệt trên cùng macOS:
`build.py --verify`, Python20/20. Review Python7/7. Native Unity capture5 strips
ghép đúng18432×3744 cho mỗi bản: approved-v1 và Height V1 đều0 pixel RGBA khác
renderer tương ứng. Đây là hai bản khác nhau có chủ đích; không tuyên bố Height
V1 giống approved-v1. So sánh đủ cả R/G/B/A, không dùng alpha-only bbox.

Các lệnh liên quan đã chạy:

```sh
artifacts/macos-dev/python art-source/maps/xich-nham-coc/build.py --verify
artifacts/macos-dev/python art-source/maps/xich-nham-coc/test_map.py
artifacts/macos-dev/python art-source/map-integration/export_map06.py
artifacts/macos-dev/python art-source/map-integration/export_map06_height.py
artifacts/macos-dev/python art-source/map-integration/plan_map06_mobs.py
artifacts/macos-dev/python art-source/map-integration/test_map06_review.py
artifacts/macos-dev/python .agents/skills/unity-csharp-scripting/scripts/check_unity_project.py apps/client-unity --strict --json
artifacts/macos-dev/python tools/check_doc_links.py
artifacts/macos-dev/python .githooks/check_staged_files.py --all
git diff --check
git diff --cached --check
```

Hai lệnh source đầu chạy tại snapshot clean với wrapper Python tuyệt đối hiện
có. Log/XML/trace/raw capture giữ ở `/tmp/huyen-lo-map06-review`, không vào Git.
Các lượt Unity test chạy qua MCP, đúng Editor/project, không batch Editor thứ hai.

Snapshot bảo toàn6556 file ngay sau checkpoint Map05; so SHA256 toàn bộ, chỉ
Map06 draft và exact allowlist2 scene được phép thay. Map01–05 package/source/
scene/export, code runtime/movement/camera/input, NSO assets,5 SDF và lockfile
đã dirty giữ nguyên byte. Không restore chúng. Xem verification và
[danh sách file mới](previews/map06-height-v1/new-files.txt).

Hai scene review >500KB được allowlist đúng path; PNG theo Git LFS sẵn có.
Không sửa validator, threshold, workflow hoặc LFS policy. Index rỗng, HEAD vẫn
f5050d06; không có commit Map06. CombatArena vẫn dùng NSO096 cho Map06.

## Bàn giao để người dùng duyệt

- [Panorama approved-v1](../../art/maps/xich-nham-coc/review/panorama.png).
- [Panorama Height V1](previews/map06-height-v1/review/environment.png).
- [Before/After](previews/map06-height-v1/review/before-after.png).
- [Height audit/CSV](previews/map06-height-v1/exports/height-audit.json),
  [height table](previews/map06-height-v1/height-table.json),
  [collider overlay](previews/map06-height-v1/review/collider-overlay.png).
- [Mob placement overlay](previews/map06-height-v1/review/mob-placement.png).
- [Spatial/Q10/Q11 mapping](previews/map06-height-v1/spatial-proposal.json).

Scene chơi thử: `Map06HeightPreviewV1`, player motor/input/camera gốc, F5 reset,
←/→ đi và ↑ nhảy/giữ theo input hiện hành. Chỉ duyệt artwork/height/physics ở
checkpoint này. Chưa promote, chưa bind actor/quest/portal vào CombatArena;
chờ người dùng chơi thử và phê duyệt. Không làm Map07/08 hoặc roadmap production.

Trạng thái bàn giao thực tế: Play=true, Pause=false, timeScale1, overlay=false,
input component enabled, action cache thuộc đúng map, player grounded;0 Console
error/warning. Unity đang mất OS focus nên action map tự tắt theo chính sách
gốc. Công cụ native đưa app lên trước timeout; người dùng cần chọn Unity và
click Game View để nhận phím. Không giả focus hoặc ép enable input. Người dùng đã xác nhận **“Đã click, di chuyển/nhảy được”**. Kiểm tra phím vật lý
đã đạt; phê duyệt artwork/height/physics và cảm giác chơi vẫn REVIEW_PENDING.
[Ảnh Game View](previews/map06-height-v1/review/game-view-handoff.png).
