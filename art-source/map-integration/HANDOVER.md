# Bàn giao tích hợp tám bản đồ Huyền Lộ

Ngày 2026-12-11, người dùng nghiệm thu **8/8 map integration** trên nhánh `Son-world-maps`. Nhiệm vụ thay tám NSO mock environment bằng artwork Huyền Lộ đã duyệt, hoàn thiện terrain/physics/spatial và bảo toàn gameplay hiện hành của trưởng nhóm. Sandbox giữ nguồn gốc. Đây là bàn giao nhiệm vụ bản đồ; production gameplay, PvP và online chưa được tuyên bố hoàn thành.

## Phần đã triển khai

[Kiểm kê tám map](MAPS_INTEGRATION_STATUS.md) và [JSON chi tiết](exports/luan-vo-dai/eight-maps.json) ghi source/version, NSO ID cũ, package, canvas, world/PPU, module/surface/collider/overlap/cầu, actor IDs, spawn/anchor/portal/quest, checkpoint và CI từng map. [Selection](zone-sources.json) sở hữu nguồn environment hiện hành:8approved modules; Sandbox fallback `NsoMatrix`.

- Import module theo content hash/GUID; dựng lại geometry và collision tường minh, không lấy panorama làm nền thay module hoặc collider từ alpha. Giữ source editable, package được duyệt và checksum/dependency locks.
- Tích hợp surface/route graph, overlap, cầu và tuyến tầng theo từng layout đã duyệt. Player spawn, NPC/prop/mob placement, patrol/respawn bounds, anchor/exit/quest points được gắn với mặt đứng phù hợp; không đổi AI, damage, quest/progression hoặc definition để ép map tương thích.
- Giữ roster thật:5NPC Map01;2NPC+5dummy Map02;25/24/25/22 mob Map03–06;22guard+1Boss Map07; Map08 không actor mới. Giữ NPC interaction, combat/drop/quest, portal policies và các liên kết hiện hành theo evidence của từng checkpoint.
- Map07 gắn Boss và Q12 vào spatial thực, kiểm local Boss lifecycle; Map08 có mặt sân/collider/camera/A/B được duyệt, giữ legacy SafeAnchor. Không thêm trận đấu hoặc đối thủ PvP.

## Kiểm thử và mức chứng minh

| Kiểm tra | Kết quả / giới hạn |
| --- | --- |
| Full PlayMode cuối | 168/168 PASS,0fail/skip; gồm161baseline Map07 +7Map08; không BASELINE-UI-001 |
| Môi trường Unity thực chạy | MacBook M1 Pro, macOS ARM64, Editor6000.5.9f1, MCP10.0.0 |
| EditMode / Python | Map08 EditMode6/6; Python integration94/94; source21/21 PASS trước checkpoint |
| Rebuild production | 9/9zone khớp geometry/collider/tile/roster/spatial; giữ Sandbox |
| Pixel parity | Map08 native0pixel; từng map có parity0pixel tại checkpoint tương ứng, không suy từ ảnh thu nhỏ |
| Checkpoint integrity | Hash Unity/C#/scene/tests giữ đúng Full; exporter chỉ đổi status/locks, graph behavior exact |
| Repository gate | Canonical checksums/manifest/locks, staged snapshot, GUID/meta, refs, links, tooling, LFS và guards; kết quả trong checkpoint validation |
| GitHub Actions | Matrix Ubuntu/Windows chạy links/tooling/Unity structure/file guard/whitespace với LFS checkout; **không chạy Unity Editor/PlayMode** |

[Map08 checkpoint](MAP08_CHECKPOINT.md), [verification](exports/luan-vo-dai/verification.json), [checkpoint integrity](exports/luan-vo-dai/checkpoint-integrity.json), [gate cuối](exports/luan-vo-dai/checkpoint-validation.json). Full hiện có được tái sử dụng vì behavior không đổi; không lặp Full/traversal/Boss chỉ để bàn giao. SHA và CI run của checkpoint cuối được gửi trong thông báo bàn giao sau push; có thể tra bằng `gh run list --branch Son-world-maps --commit <SHA>`.

## Nhận nhánh và mở project

Dùng Git SSH và Git LFS. Với clone mới:

```sh
git clone --branch Son-world-maps git@github.com:nrin31266/rpg-online.git
cd rpg-online
git lfs install --local
git lfs pull
git lfs fsck
```

Với repository có sẵn, kiểm working tree trước, `git fetch origin`, rồi `git switch Son-world-maps` nếu local branch đã có; nếu chưa có thì `git switch --track origin/Son-world-maps`. Không reset/overwrite công việc khác hoặc tự merge nhánh gameplay.

Unity Hub mở **`apps/client-unity`**, Editor **6000.5.9f1** theo ProjectVersion; giữ manifest/lockfile pin, Force Text và Visible Meta Files. Cài Editor đúng OS/architecture và build support phù hợp nhu cầu của người nhận; Windows/Ubuntu không cần macOS. Đợi import/compile, kiểm Console và mở `Assets/Gameplay/Scenes/CombatArena.unity`. Không xóa NSO assets còn được gameplay dùng. Play không Pause, click Game View để input có focus; không sửa input vì mất focus.

Trên nhánh bàn giao, năm font SDF và lockfile dirty riêng của máy kiểm thử **không nằm trong checkpoint**. Người nhận dùng bản tracked; cache/Library tự sinh theo máy. Không copy Library/cache/venv hoặc khôi phục font từ máy người khác. Nếu TMP tạo diff tự động, so sánh bytes và phân loại trước khi stage. Một clean snapshot source/LFS đã verify được; hosted CI không chứng minh GUI/font cache trên từng máy.

## Chạy kiểm tra và rebuild khi có thay đổi tiếp theo

Unity: `Window → General → Test Runner`, chọn EditMode hoặc PlayMode, **Run All** cho suite cần chạy sau thay đổi thực tế/merge. Ghi Editor/revision, tên ca, fail/skip, Console và fixture sử dụng. Đối với checkpoint bàn giao hiện tại không cần chạy lặp168ca nếu hash vẫn khớp. Sau hợp nhất thay đổi gameplay/scene của thành viên khác, trưởng nhóm cần chạy regression phù hợp, Full nếu phạm vi hợp nhất yêu cầu.

Repository checks chạy Python3.12 (lệnh `python` cần trỏ Python3), Git/GitLFS:

```sh
python tools/check_doc_links.py
python -m unittest discover -s tools/tests -v
python .agents/skills/unity-csharp-scripting/scripts/check_unity_project.py apps/client-unity
python .githooks/check_staged_files.py --all
git diff --check
git lfs fsck
```

Artwork pipeline cần **Python3.12.3, Pillow10.2.0 có Raqm và font DejaVu đúng SHA manifest**, không tự nâng dependency hoặc sửa approved source. Build Map08 từ native module bằng `python -B art-source/maps/luan-vo-dai/build.py --verify`; kiểm module export bằng `python -B art-source/map-integration/export_map08.py --verify`; regression bằng `python -B -m unittest discover -s art-source/map-integration -p test_map08.py`. Các adapter khác dùng command ở README/checkpoint tương ứng.

Một số approved builder khóa đường dẫn Linux `/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf`. Ubuntu cần font đúng bytes; Windows/macOS cần adapter đường dẫn trong môi trường cục bộ tới cùng font, không sửa source/locks để phù hợp máy. Wrapper `artifacts/macos-dev/python` là tiện ích máy kiểm chứng, không dependency tracked hoặc điều kiện để trưởng nhóm dùng repository. Artwork rebuild đã được chứng minh trên môi trường Mac có adapter; chưa có bằng chứng chạy artwork rebuild trên Windows. Unity dùng PNG đã import không cần chạy Python hay adapter font này. Không xem CI repository PASS là bằng chứng artwork pipeline cross-platform đã chạy.

Muốn rebuild Unity sau thay đổi nguồn được duyệt: kiểm project/scene/dirty, thoát Play, mở CombatArena sạch, menu **`Huyen Lo → Probes → Rebuild Combat Arena Layout`**. Builder đọc selection và các graph/locks; không tự đổi source. Thao tác có thể ghi scene/assets; review diff/refs/roster, import/compile/Console và kiểm runtime trước khi save/stage. Không rebuild đè scene đang làm của người khác, không reimport toàn bộ. [Workflow module và từng adapter](README.md) mô tả chi tiết. Rebuild9/9 của bàn giao đã có evidence, không cần chạy lại chỉ để nhận nhánh.

## Phần còn thiếu và giới hạn

NPC, dummy, mob/Boss giữ sprite/definition/animation NSO hợp lệ khi chưa có artwork actor Huyền Lộ chính thức. Đặc biệt Map06 thiếu art222/203; Map07 thiếu218/141. Chưa thay hoặc vẽ lại actor trong nhiệm vụ environment. Map08 không có NPC/mob/Boss/opponent.

Boss Map07 local thật dùng scaled definition HP14859/ATK185/DEF18, respawn60s demo; khác design World Boss32000/160/25 và15phút. Q12 thực tế Lv17+Q11Completed. Fixture review có thiết lập level/gear/prerequisite trong runtime; kiểm Boss/quest tại điểm đó không chứng minh hành trình Lv1 hoặc credit multiplayer. Không điều chỉnh stats/AI/quest trong bàn giao.

Map08 hoàn thành environment/physics/spatial A/B. Hạo Vũ challenge là thông báo; Q9practice là quest action, không có opponent/MatchId/lifecycle/countdown/trận hai player/win-loss/settlement/matchmaking/networking. Thiếu PvP thuộc người phụ trách gameplay. Không mô tả là PvP online PASS. SafeAnchor prototype giữ binding/heal; death/scroll/recovery theo code cũ, không chứng minh recovery online.

[KNOWN_ISSUES](KNOWN_ISSUES.md) giữ BASELINE-UI-001 lịch sử về timing sprite inventory; Full168 cuối PASS không dùng ngoại lệ. Cảnh báo Metal memoryless surface/Unity Account API ở môi trường kiểm được phân biệt với exception game; không đổi render/input để che cảnh báo. Không có benchmark FPS, online soak hoặc Unity hosted OS tests từ evidence này.

## Ranh giới trách nhiệm và review main

Nhiệm vụ đã bàn giao: artwork environment, level design/terrain/physics/collider, spatial/map integration, regression và tài liệu. Networking/Dedicated/Spring/persistence, production progression/combat và PvP chưa hoàn thiện thuộc trưởng nhóm hoặc thành viên phụ trách. [Roadmap](../../docs/04-production/roadmap.md) tiếp tục sở hữu trạng thái production; mock/fixture không chứng minh hoàn thành production.

[Rà soát toàn nhánh](BRANCH_REVIEW.md) ghi base, số commit/file/LFS và shared code cần chú ý. Đề xuất trưởng nhóm nhận nhánh trên checkout sạch, review selection/generated asset provenance và CombatArena, sau đó review shared authoring/camera/test consumers với người phụ trách gameplay. Đối chiếu các nhánh đang phát triển trước khi quyết định merge; scene YAML cần hợp nhất qua Editor và kiểm lại GUID/meta/roster/refs, không chọn cả một phía để làm mất actor.

Main lúc kiểm là ancestor nên chưa có divergence từ main để đánh giá conflict; đây không phải bảo đảm tương lai không conflict. Camera Map01 là thay đổi shared đã nghiệm thu, phải review khi nhánh khác cũng đổi camera. Sau khi trưởng nhóm thực sự tích hợp, import/compile, chạy repository gate và regression theo phần ảnh hưởng, kiểm lại map/actor/quest/portal/Boss; giữ branch khác và lịch sử approval. Lượt bàn giao chỉ push `Son-world-maps`, không tự merge/rebase/force-push, tạo PR/release hoặc gửi tin.
