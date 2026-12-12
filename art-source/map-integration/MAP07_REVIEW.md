# Map07 — Height V2 dungeon review hiện hành

**APPROVED_ARTWORK — Người dùng đã duyệt chính xác Height V2 ngày11/12/2026. Gameplay: GAMEPLAY_REVIEW_PENDING.**

Hồ sơ hiện hành: [Map07 Height V2](previews/map07-height-v2/README.md), [so sánh ba phiên bản](previews/map07-height-v2/review/three-versions.png), [surface graph](previews/map07-height-v2/review/surface-graph.png), [route graph](previews/map07-height-v2/review/route-graph.png).

V2 đã có source approved21/21, regression10/10, EditMode2/2, PlayMode8/8PASS, bổ sung Boss1/1 sau kiểm rebuild; native parity0pixel. Ba tuyến đi/về liên tục đều0doublejump.

Height V2 đã được promote chính xác thành `co-an-cam-dia-approved-v2` và tích hợp vào CombatArena. Trạng thái và bằng chứng gameplay hiện hành thuộc [MAP07_GAMEPLAY.md](MAP07_GAMEPLAY.md). Giữ nguyên approved-v1, toàn bộ source/evidence Height V1, Map01–06, Map08, Sandbox và gameplay. Không stage/commit/push Map07; checkpoint Map06 vẫn9084fe4.

Phần dưới là hồ sơ Height V1 được giữ để đối chiếu lịch sử, không phải bản thiết kế được duyệt hoặc evidence thay cho V2.

---

# Map07 — Cổ Ấn Cấm Địa: artwork, physics và Height V1

Trạng thái: **REVIEW_PENDING** — chờ người dùng duyệt artwork, địa hình, physics và bố cục sân Boss. Ngày 11/12/2026, macOS ARM64, Unity 6000.5.9f1 / MCP 10.0.0, Python 3.12.3 / Pillow 10.2.0 + Raqm qua `artifacts/macos-dev/python`. Không cài dependency, không đổi Editor/packages, không dùng PixelLab hoặc sinh artwork mới.

## Checkpoint Map06 đã hoàn tất trước Map07

- Người dùng trực tiếp nghiệm thu và duyệt gameplay Map06; trạng thái `GAMEPLAY_APPROVED`.
- Commit [9084fe432f0636c949896afba5bbc97d9db46daa](https://github.com/nrin31266/rpg-online/commit/9084fe432f0636c949896afba5bbc97d9db46daa), chỉ 206 file checkpoint Map06, trên `Son-world-maps`; push SSH + 26 LFS objects hoàn tất, local/remote HEAD khớp, ahead/behind 0/0.
- [GitHub Actions 48696696616](https://github.com/nrin31266/rpg-online/actions/runs/48696696616): Ubuntu **SUCCESS**, Windows **SUCCESS**, đúng commit trên, xác minh bằng `gh`; chỉ sau đó mới bắt đầu Map07. Không dùng Chrome, merge hoặc force-push.
- Full PlayMode **134/134**, 0 fail/skip, được giữ lại vì source/scene/assets ảnh hưởng gameplay khớp snapshot đã kiểm thử. Checkpoint chạy mới EditMode 11/11, Python regression 23/23, rebuild 9/9 zone, native parity 0 pixel, GUID/meta và validation trong checkout sạch. Xem [checkpoint Map06](MAP06_CHECKPOINT.md).
- Main và Son-world-mobs không thay đổi. Không stage/commit/push Map07.

## Nguồn và tái dựng

Nguồn duy nhất: [co-an-cam-dia approved-v1](../../art/maps/co-an-cam-dia/approval.json), **Final Polish03**, giữ kiến trúc Polish02 Refined. Không lấy Final Terrain Correction đã bị loại. Family Ancient; 18144×4032px, PPU96, 189×42u; 55 PNG module nguyên bản, 112 placement, sáu khu: tiền môn, ngoại vi, cánh tả, trung sảnh, cánh hữu, Cấm Điện. Hai overlap OV_A/B; không nước, dung nham hoặc damage môi trường mới.

Tái dựng read-only trong checkout tách biệt của commit Map06 với Python hiện hành: `build.py --verify` PASS, source tests **21/21 PASS** (52,426s). Chuỗi helper Map01/02/04/05/06 và tất cả hash approval được giữ nguyên. Panorama approved RGBA SHA-256: `4c7167399af036fe7826f2a886f80722618233abb154a5c25259655a939b2074`.

[Adapter Map07](export_map07.py) gọi compositor đã duyệt, dùng render tape/AssetTable/Unity builder chung. 55 module + 6 cap overlay từ chính recipe surface + 1 nền màu = 62 texture nguồn phân biệt, 119 lệnh render. Cap là đầu ra native của `draw_modules.caps`, không cắt từ panorama. Không có actor hoặc MISSING ART marker trong environment. Không scale/recolor bitmap; PNG import theo hash, dùng lại module trùng. Một pha môi trường tĩnh; không có bốn pha giả.

- [Panorama approved-v1](../../art/maps/co-an-cam-dia/review/panorama.png)
- [Height V1 native panorama](previews/map07-height-v1/review/environment.png)
- [Before/After cùng tỷ lệ](previews/map07-height-v1/review/before-after.png)

![Before/After](previews/map07-height-v1/review/before-after.png)

## Đánh giá bố cục và Height V1 độc lập

Approved-v1 có silhouette Ancient rõ: cổng đôi, đoạn tường sụp, sân đôi cánh tả, trung sảnh mái bậc, cánh hữu gãy và hậu điện Cấm Điện lớn. Palette, pixel scale, ba lớp background, cột/vòm, tường nối và landmark Mạch Ấn được giữ. Vấn đề thực tế là A có 12 bậc leo liên tiếp, phần lớn thềm chỉ 1,5u; B có 8 bậc leo. Nhịp leo lặp và ít chỗ đánh quái cấp cao.

Height V1 là preview riêng, không ghi đè approved-v1 hoặc promote approved-v2:

| Tuyến | Approved-v1 | Height V1 | Mặt bằng chính |
|---|---|---|---|
| Tuyến thấp / chính | Biến thiên 9u, bậc 72px, 6 lên mỗi chiều | Giữ nguyên 13 surface | 21 / 19,5 / 31,5 / 33 / 60u |
| Cánh tả A | 12 lên + 12 xuống, biến thiên 18u, thềm đỉnh 15u | 4 lên + 4 xuống, bậc 144px, biến thiên 12u | Sân trên 30u, thềm tiếp cận 3u |
| Hành lang B | 8 lên + 5 xuống, biến thiên 9,75u, thềm 12u | 3 lên + 2 xuống, 72–144px, biến thiên 6,75u | Hành lang 18u, phía đông 4,5u |
| Cấm Điện / Boss | X145,5–189u, Y15,75u | Giữ nguyên | Sân phẳng 43,5u |

Giữ nguyên tuyến chính và sân Boss, không san phẳng toàn map. A/B bất đối xứng, đỉnh và nhịp khám phá khác nhau; bản đồ vẫn là hành lang–sân kiến trúc Ancient. Toàn bộ cụm chịu lực cánh tả dịch xuống 288px theo sân mới; cột, vòm, cornice và dây leo gắn cụm không bị tách. Dầm nối rời bám đúng surface riêng; dầm đổ và debris trên tuyến thấp giữ feet gốc. Chỉ sáu module terrain field được dựng lại từ recipe/palette native đã khóa; 49 bitmap còn lại giữ nguyên bytes/dimensions.

[Recipe Height V1](export_map07_height.py), [bảng thay placement](previews/map07-height-v1/placement-changes.json), [design audit định lượng](previews/map07-height-v1/design-audit.json).

## Physics, overlap và traversal

[Height audit JSON](previews/map07-height-v1/exports/height-audit.json) / [CSV](previews/map07-height-v1/exports/height-audit.csv) kiểm kê đủ 28 surface, 13 lower solid, 15 upper one-way, 6 route đi/về. Static candidate warnings không được coi là route hoặc bằng chứng runtime. Collider không sinh từ alpha; không body collider kín ở overlap. Mỗi tuyến có approach/exit thật, waypoint đi/về được biên dịch riêng khi one-way ngăn rơi thẳng. Không teleport giữa tuyến; chỉ đặt player một lần tại đầu mỗi ca độc lập.

OV_A: cùng X67,5u, upper19,5u / lower15,75u, khoảng cách 3,75u. OV_B: X117,75u, upper18u / lower13,5u, khoảng cách 4,5u. Thân đất kín; actor vẽ trước thân. Edge dày6px, DropThrough tắt. Giữ motor, jump force, input và camera gốc. Không thêm movement mechanic.

- [Collider overlay](previews/map07-height-v1/review/collider-overlay.png)
- [Height overlay](previews/map07-height-v1/review/height-audit.png)
- [Hai overlap, actor trên/dưới](previews/map07-height-v1/review/two-overlap-audit.png)
- [Game View lúc bàn giao](previews/map07-height-v1/review/game-view-entry.png)
- [Số đo traversal thực tế](previews/map07-height-v1/verification/continuous-traversal.tsv)

| Kiểm thử liên tục | Đi | Về | Air/double jump |
|---|---:|---:|---:|
| Tuyến chính, đầu tây → hết tuyến đông → đầu tây | 6 nhảy | 6 nhảy | 0 |
| Approach → A → exit → quay về | 4 nhảy | 4 nhảy | 0 |
| Approach → B → exit → quay về | 3 nhảy | 2 nhảy | 0 |
| Hai hành lang thấp dưới overlap | 0 | 0 | 0 |
| Sân Boss X146→188,4→146u | 0 | 0 | 0 |

Jump envelope đo bằng motor gốc: single40ms **179,3549px**, two-beat **276,184px**; không retune. Kiểm camera bounds 189×42u, reset, hai sàn support độc lập và viewport player. Test harness ban đầu timeout12s ở thềm60u khi trace vẫn chạy4,5u/s; sửa deadline thành `8 + distance/3` giây. Giữ nguyên assertion tới đích/grounded/air-jump0; chạy lại toàn bộ 7 ca Map07 và PASS. Không sửa gameplay để ép test.

## Audit Boss thực tế

[Audit JSON](previews/map07-height-v1/boss-audit.json) và [sơ đồ sân Boss](previews/map07-height-v1/review/boss-court-audit.png) dùng definition thật `Mob_141.asset`, không dùng kích thước player để suy Boss.

- Thực tế **arena-141 Lv20**, fixedAppearance; scale **1,15** giữ nguyên. Sprite PPU96, canvas397×252px, pivot198×36px. Canvas world **4,75573×3,01875u**, phần trên feet2,5875u / dưới feet0,43125u. Đây là canvas chứa cả khoảng alpha và pose/FX, không phải collider thân.
- Mob view thật có **0 Collider2D**. Combat/hurt/select dùng hình học phân tích: status **3,01875×2,25208u**, pick rect thêm0,1u mỗi phía. Không tự tạo body collider hoặc đổi scale.
- Có `BossEncounterState` và runtime local `BambooProbeCombatSession`: threat/contribution, retarget1s, combat disk15u, empty10s reset, Cuồng Mạch HP≤30% đổi cadence×0,8. Đây không phải bằng chứng World Boss online/Dedicated đã hoàn tất.
- Boss walk/leash gốc±5u được tịnh tiến nguyên bề rộng thành X162,25–172,25u quanh home167,25u; chase speed tối thiểu3u/s, aggro6,5u, vùng local arena dùng walkX±2,5u / vertical4,5u. Không thêm leash/AI mới.
- Sân X145,5–189u / Y15,75u đủ mặt đứng phẳng cho disk15u, dư6,75u ở mỗi đầu. Giữ vị trí giữa sân; mob thường không có walk/status lấn vào sân hoặc disk. Giữ các skill, HP/damage và camera.

| Pattern | Telegraph | Cooldown | Power multiplier | Hình học hit local đang có |
|---|---:|---:|---:|---|
| Basic | 0,3s | 1,8s | 1,0 | ΔX≤2,1u, phía sau≤0,45u; ΔY center≤1,35u |
| Nham Trảo | 0,5s | 2,5s | 1,2 | Theo hướng nhìn: X−0,35..2,95u; feet ΔY≤1,45u |
| Địa Chấn | 1,0s | 6,0s | 1,5 | X±5,5u; feet cao hơn origin0,55u thì né |
| Nham Thạch Rơi | 1,2s | 8,0s | 1,8 | 3 vùng quanh target, hit X/Y±1,6u, center cách tối thiểu2u |

Các số1,8/2,5/6/8 trong `BossPatternSpec` là **cooldown**, không phải radius. Sơ đồ không nhầm chúng thành khoảng né. Đá rơi theo target thật, không có clamp vào sân mới; giữ nguyên. Kiểm proxy static chỉ chứng minh kích thước và viewport ở hai phía cận chiến, không chứng minh telegraph động, AI, damage, loot hoặc multiplayer.

Shared camera ortho5,625 giữ nguyên. Ở hai phía cận chiến, full canvas Boss vẫn nằm trong viewport. Không thể hứa player và Boss cùng hiển thị ở mọi điểm của disk15u với camera hiện hành; tầm nhìn phụ thuộc aspect, và cả hai không cùng khung ở khoảng cách15u. Không đổi camera để bù bố trí. Gameplay review sau cần đánh giá ranged/telegraph với runtime thật.

**Khác proposal:** local Boss respawn **60s**, proposal artwork ghi900s; giữ60s. Không thay HP/damage/respawn. Proxy trong scene có tên `REVIEW_ONLY_Boss141_StaticVisual_NoAI_NoCombat`, chỉ SpriteRenderer pose idle nguyên bản; không có combat session hoặc AI và không xuất sang production.

## Roster và placement đề xuất

[Baseline khảo sát trước thay map](inputs/map07-existing-gameplay.json) lưu identity actor/definition, level, group, home, walk, patrol, appearance flags, anchor và chữ ký zone khác. Source NSO097 thực tế **22 arena-218 Lv20 + 1 arena-141 Lv20; 0 Lực Sĩ203, 0 NPC**. Proposal4 Lực Sĩ +16 guard +1 Boss không được áp dụng.

[Bảng đủ 23 slot](previews/map07-height-v1/mob-placement.md), [JSON proposal + clearance](previews/map07-height-v1/mob-placement-proposal.json), [planner](plan_map07_review.py). Giữ slot, GlobalObjectId, identity, level, 8 normal groups + HT_Boss, appearance/flying flags, patrol offset hẹp và hành vi respawn. Chỉ vị trí/walk miền review được đề xuất; chưa sửa actor trong CombatArena. Mỗi walk interval có support cùng Y liên tục và margin cho logical status lớn nhất Linh Biến; không yêu cầu mob học nhảy.

Guard218 thực tế scale0,8, status3,25×1,775u, canvas pose6,05833×3u. Linh Biến có thể roll lại theo code gốc, scale visual×1,25: đầu canvas cao3,46875u trên feet. Dưới overlap A, clearance sau edge6px là3,6875u, còn21px trên đầu, chỉ hơn target18px **3px**. Vì vậy đây là vị trí sát ngân sách headroom cho Linh Biến, cần người dùng đánh giá khi gameplay integration; không tự bỏ Linh Biến hoặc giảm scale. Atlas có khoảng alpha/FX rộng, một số canvas có thể chồng hình giữa các pocket dù logical status được giữ trong mặt bằng; chưa tuyên bố crowd-combat PASS.

Đao Vệ và Boss có sprite NSO đang dùng hợp lệ trong gameplay; giữ nguyên definition/poses/scale, không dùng placeholder hoặc vẽ actor mới. Artwork Huyền Lộ thay thế actor vẫn chưa có. Mob thường respawn25s, Boss local60s. Bảng ghi surface, feet, walk/patrol/leash, khoảng SafeAnchor/return exit/Boss court và body clearance.

## Quest, cổng và spatial proposal

[Spatial proposal](previews/map07-height-v1/spatial-proposal.json) chưa được production consumer sử dụng.

| Thành phần | Gameplay hiện hành | Đề xuất vị trí Map07 |
|---|---|---|
| Vào từ Map06 | `exit_xnc_to_coan`, EdgeExit Lv15 + Q11Completed | arrival[1,8;15,75], chỉ thay Y theo floor mới khi được duyệt integration |
| Quay về Map06 | `exit_coan_to_xnc`, EdgeExit Lv1, không quest lock | [0,8;15,75], arrival Map06[178,5;11,25] giữ nguyên |
| Player spawn | defaultEntry[4;19,5] trong mock | [4;15,75] trên lower.s0 |
| `anchor_coan` | SafeAnchor, heal, range2, không quest | marker[4;15,70], đứng floor15,75 |
| Q12 | **Lv17 + Q11Completed**, nhận/trả Lâm Bá | vào CoAnCamDia → hạ10 arena-218 → hạ1 arena-141 |

Metadata proposal gốc (Lv20, ≥10% damage, respawn900s) được giữ riêng dưới `original_artwork_proposal` của preview để truy nguyên; không ghi đè source gốc và không áp dụng những rule này. “SpecialGate” của artwork là hình ảnh/proposal; cổng quay về thật đang là **EdgeExit**, không tự đổi kind hoặc gắn Q11 lần nữa. Cổng Map06 đã duyệt không thay. QuestSession nhận event `OnMobDied`, Q12 yêu cầu identity arena-141 và IsBoss ở đúng step; không thêm contribution threshold mới. Domain có contribution ledger nhưng local callback không phải hệ thống phân chia credit online hoàn chỉnh. Không thêm NPC, QuestProp/trụ ấn, arena instance, gateLv20, nhiệm vụ hoặc portal Map08. Map08 PvP lifecycle riêng, giữ nguyên.

## Kiểm chứng và số liệu

Bằng chứng máy đọc được tại [verification](previews/map07-height-v1/verification/verification.json), gồm revision, kết quả test, hash và preservation. Log dài/native strips nằm scratch `/tmp/huyen-lo-map07-review`, không đưa vào Git.

- Approved source `build.py --verify` PASS, source Python21/21; Python review/exporter7/7.
- Compile PASS; EditMode Map07 **3/3**, 0 skip, kiểm cả hai scene sau reload, missing script/reference0, input actions gốc/camera và không gameplay fixture.
- PlayMode Map07 **7/7**, 0 fail/skip, 218,588s. Sau điều chỉnh thuần visual props, chạy bổ sung kiểm camera Boss và hai overlap **2/2 PASS**; geometry/routes/motor không đổi.
- Native Unity capture5 strips cho mỗi bản, full18144×4032: approved-v1 **0 pixel khác**, Height V1 cuối **0 pixel khác**. [Hash RGBA](previews/map07-height-v1/verification/pixel-parity.json); so cả R/G/B/A, không dùng alpha bbox để che RGB khác.
- 10 canonical checksum ledger /1268 entry PASS; GUID/meta0 error/0 warning. Git LFS fsck, diff whitespace và repository validation PASS; không áp dụng BASELINE-UI-001.
- Native Console count0 error. Khi chạy test từng có warning Unity AI Account API timeout30s; lúc bàn giao có hai warning Metal `Ignoring depth surface load/store action as it is memoryless`, đã xuất hiện từ trước lượt Map07. Không đổi render settings để che warning. MCP đôi khi gán log TestRunner thành error/warning; kiểm bằng native `LogEntries.GetCountsByType`, không xóa Console để che lỗi.
- Full134/134 của Map06 được tái sử dụng cho code production bất biến. Không gọi các ca Map07 riêng là “Full141 PASS”.

Số liệu review, chưa phải ngân sách production:

| Phép đo | Height V1 |
|---|---:|
| Environment SpriteRenderer / tilemap | 119 / 0 |
| Collider2D toàn review | 32 (13 solid +15 one-way +2 biên +1 camera trigger +1 player) |
| Renderer toàn scene / active, overlay tắt | 155 /125 |
| Texture phân biệt / PNG byte đã import | 62 / 2.311.505 byte |
| Dung lượng texture RGBA thô theo dimensions | 1.529.203.972 byte (~1,424GiB) |
| Profiler texture allocation tổng trên texture liên quan | 2.983.202.789 byte (~2,778GiB) |

PNG nén nhỏ không đồng nghĩa RAM nhỏ. Pipeline review giữ full-height background/field/cap modules và CPU-readable texture để parity, nên chi phí bộ nhớ cao. Đây là hạn chế cần ghi nhận, chưa xây streaming framework hoặc thay texture/camera trong lượt duyệt artwork. Batches/draw calls qua MCP trả0 mặc dù scene có renderer, nên **counter không hợp lệ / N/A**, không báo0 như kết quả tối ưu. Không có sample frame-time hợp lệ; **N/A**, không suy FPS production từ Editor/build milliseconds.

## Bảo toàn và bàn giao

Kiểm toàn bộ snapshot đầu Map07: **6734/6735 file baseline giữ nguyên SHA-256**. File baseline duy nhất sửa là `.githooks/large-file-allowlist.txt`, thêm đúng ba đường dẫn scene/layout Map07 lớn hơn500.000byte; không đổi threshold, validator, LFS hoặc CI. Năm font SDF và packages-lock.json giữ đúng bytes dirty đầu lượt, không restore/stage. Map01–06, Map08, Sandbox, CombatArena, selection manifest, motor/input/camera, quest, NPC, loot và mob definitions đều giữ nguyên. [Preservation](previews/map07-height-v1/verification/preservation.json) ghi các owner quan trọng; [file list](previews/map07-height-v1/verification/changed-files.json) liệt kê toàn bộ file mới/đổi. Index rỗng, HEAD vẫn9084fe4; Map07 chưa commit/push.

Mở **Map07HeightPreviewV1** bằng menu `Huyen Lo/Map Artwork/Open Map07 Height Preview V1`; Play, không Pause, overlay mặc định tắt. Dùng input gốc ←/→, ↑ nhảy, F5 reset; click Game View để Unity nhận bàn phím. Khi bàn giao, cửa sổ Unity đang mất focus (`runInBackground=false`), nên action map tạm tắt theo lifecycle gốc; đã quan sát map bật khi focus, nhưng phím vật lý vẫn cần người dùng chơi thử do công cụ native key báo `noWindowsAvailable`. Không fake focus hoặc ép Enable. Điểm bắt đầu review riêng là art SafeAnchor X6u/Y15,75u; spatial proposal cho defaultEntry gameplay giữ X4u trên cùng sàn. Thanh thử VFX legacy được ẩn bằng `HideLegacyBar` chỉ trên instance review, không sửa prefab hoặc input. Không có NPC/modal/UI combat trong scene review. Boss màu cam là **static visual proxy**, không đánh hoặc di chuyển. Chơi theo tuyến qua hai sân trên tới Cấm Điện rồi quay lại; đối chiếu các ảnh trước/sau và sân Boss để quyết định duyệt. Chưa được coi là gameplay integration Map07 hoặc hoàn tất Map07.
