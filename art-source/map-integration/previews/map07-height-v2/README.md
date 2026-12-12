# Map07 Height V2 — Cổ Ấn Cấm Địa nhiều tầng

**REVIEW_PENDING — chưa được người dùng duyệt.** Preview độc lập ngày11/12/2026; không promote, không thay NSO097 trong CombatArena, không tích hợp mob/Boss/quest vào production. Unity6000.5.9f1, MCP10.0.0, macOS ARM64; Python3.12.3/Pillow10.2.0+Raqm qua môi trường hiện hành. Không cài dependency hoặc đổi rendering pipeline.

## Bố cục và mục đích từng khu

V2 là một di tích có tuyến hành hương ở tầng giữa, đường nền móng thấp và nhánh thư khố–cầu cao. Người chơi chọn đường từ tiền môn, đi qua các sân song song rồi gặp lại trước Cấm Điện; không phải chuỗi đồi leo lên rồi nhảy xuống. Approved-v1 và Height V1 vẫn giữ nguyên toàn bộ bytes/evidence.

| Khu | Nhận diện và topology thật | Mục đích di chuyển / combat |
|---|---|---|
| Tiền môn 0–24u | Cổng gãy bất đối xứng, trụ thấp/đổ; arrival/spawn trên nền18u | Dễ vào, dải8u không mob; tách nhánh bằng bậc lên thật, không che lối thấp |
| Ngoại vi 24–55,5u | Viaduct18u; đường nền15,75u và hành lang22,5u | Giới thiệu lựa chọn trên/dưới, bãi guard tầng giữa, quay về được |
| Cánh tả 55,5–88,5u | Nền13,5u / thềm21u / thư khố28,5u; cột và tường gãy khác chiều | Ba tầng có patrol đề xuất riêng, loop nhánh cao, thềm rộng21–30u |
| Trung sảnh 88,5–121,5u | Tầng10,5 /18 /25,5u; colonnade ba nhịp, phù điêu Mạch Ấn; cầu cao18u | Ba tuyến chiến đấu khác cao độ, hành lang giữa chuyển tiếp về đông, không collider trên mọi cột/vòm |
| Cánh hữu 121,5–145,5u | Gian hành lang có trụ ấn, tuyến giữa21u nhập dần về nền15,75u | Hai tầng và đoạn nghỉ trước Boss; không gate/checkpoint mới |
| Cấm Điện 145,5–189u | Hậu điện bậc lớn34×24u, trụ buộc ấn18u, đại môn tròn bát giác, vòng ấn vỡ và sân khắc dấu | Cao trào thị giác; sân43,5u phẳng; không có platform đứng đánh Boss hoặc collider trên hậu điện |

Ba lớp phế tích xa và màu đá chuyển từ sage sáng ở cửa vào sang ink-blue/charcoal ở Cấm Điện. Jade/đồng cổ dùng ở lip mặt đứng và ấn, không bloom hoặc thay shared lighting. Kiến trúc mới dùng thân đá xây kín thay địa chất núi của Map05/06. Cấm Điện có khối hậu điện riêng và seal drum bát giác, không phóng to cổng vòm thường.

- [Ba phiên bản cùng tỷ lệ](review/three-versions.png)
- [Panorama V2 native](review/environment.png)
- [Approved-v1](../../../../art/maps/co-an-cam-dia/review/panorama.png) · [Height V1](../map07-height-v1/review/environment.png)

![Ba phiên bản](review/three-versions.png)

## Khảo sát NSO mock gốc — dữ liệu thật và bài học

[Audit NSO](nso-baseline-audit.json), [sơ đồ mặt đứng/mob gốc](review/nso-floor-audit.png), source `art-source/maps/co_an_cam_dia.json` và `NsoMapMatrixBuilder` xác nhận `mock_coancamdia` dùng **NSO#097 Thiên Vương Động**, atlas3, matrix30×31 ô, cell0,75u, 22,5×23,25u. Ảnh reference2160×2160 không phải bản byte-copy của canonical matrix30×31.

Trong CombatArena thật: **159 BoxCollider2D +1 camera trigger**, **21 NsoTop segments**, không one-way; các collider wall/bottom/top bốn mặt và bedrock tạo hình học thật. Không có `bridges`, `suspendedDecks`, roofWalkables hoặc waterZones khai báo riêng. Hình tham khảo có dung nham không được suy thành một hazard mới. Mob nằm tại tám cao độ19,5 /16,5 /15 /12,75 /12 /10,5 /8,25 /2,25u; Boss ở tầng đáy2,25u. Không coi 21 top segment là bằng chứng tất cả route NSO đã được chạy lại trong lượt này.

Bài học được dùng: phân bố pocket theo cao độ; dùng tầng chồng để mở nhiều lựa chọn; chuyển tầng ở các đầu rõ ràng và giữ tuyến quay về. V2 **không copy** bitmap, tile matrix, tọa độ platform, kiến trúc hoặc layout NSO. V2 rộng189u, Boss ở sân15,75u sau các gian nền thấp, khác bố cục hang dọc và Boss đáy của NSO.

Height V1 đã giảm nhảy nhưng chỉ còn hai nhánh thấp và nhiều cổng trang trí; không tận dụng chiều cao42u. V2 đổi topology thật và cho kiến trúc mang các hành lang đi được, đồng thời giữ nền thấp cho người thích tuyến nhẹ hơn.

## Artwork và nguồn tái dựng

[Source/provenance](source.md), [manifest](manifest.json), [SHA256SUMS](SHA256SUMS). Authoring native theo cụm3px, PPU96, không dùng panorama làm input và không cắt panorama thành module giả. Module môi trường mới được dựng từ recipe riêng, không dùng NSO bitmap hoặc hình Internet. Không gọi PixelLab/AI hoặc dùng credit.

Catalog40 module: 20 module approved-v1 đọc nguyên bytes/dimensions, 20 output mới gồm6 backdrop,6 foundation fields world-anchored và8 structural modules. Có70 placement,70 environment SpriteRenderer; 18 trong20 module kit cũ có placement, hai module không đặt không tạo mặt đứng. Không tạo hàng chục cổng lặp lại. Mỗi PNG chọn được import theo content hash; không import rejected draft hoặc cache. Các terrain field là module recipe geometry-native, không phải panorama crop.

Source riêng V2:

- `map07_v2_layout.py`: stable surface IDs, geometry/overlap/route authoring.
- `map07_v2_art.py`: module masonry/viaduct/colonnade/seal/pylon/rear sanctum, palette và placements.
- `export_map07_v2.py`: canonical compositor → render graph → shared Unity builder/physics schema.
- `plan_map07_v2.py`: actual roster → placement/spatial proposal, không consumer production.

Rebuild: `artifacts/macos-dev/python art-source/map-integration/export_map07_v2.py`; thêm `--verify` để so đầu ra read-only. Checksum được tính từ nội dung thật; không đổi hash approved để che khác biệt. Exporter chỉ publish physics V2 cuối một lần, tránh so nhầm intermediate proposal khi verify.

## Hình học, surface graph và physics

[Sơ đồ surface](review/surface-graph.png), [route graph](review/route-graph.png), [connectivity JSON](surface-connectivity.json), [collider overlay](review/collider-overlay.png), [height audit](exports/height-audit.json). `terrain_height_audit.py` kiểm toàn bộ surface, source solid tops, one-way edges, headroom và route roles. Candidate warnings không được gọi là route PASS.

| Chỉ số hình học | Approved-v1 | Height V1 | Height V2 |
|---|---:|---:|---:|
| Surface ID authored | 54 |28 |37 |
| Tầng đồng thời lớn nhất |2 |2 |3 |
| Vùng overlap được author |2 |2 |4 |
| Khu hai tầng / ba tầng |2 /0 |2 /0 |2 /2 |
| Cầu nối có chức năng traversal |0 |0 |2 |
| Route alternatives + chiều về |3 +3 |3 +3 |3 +3 end-to-end |
| Khoảng cao độ mặt đứng |13,5–22,5u |13,5–19,5u |10,5–28,5u |
| Biến thiên tuyến chính |9u |9u |12,75u |
| Bậc lớn nhất tuyến chính |72px |72px |144px |
| Sân Boss |43,5u |43,5u |43,5u |

V2 có37 surface IDs, trong đó một ID đầu nhánh high là alias đúng phần nền middle cùng cao độ, không collider trùng. Physics export có16 solid +20 upper edge; builder dùng merge coplanar nên số collider runtime có thể nhỏ hơn số entry nguồn. Bằng chứng runtime ghi riêng số sau merge, không đánh đồng ID với collider.

Tuyến chính dùng bậc72–144px, các nhánh cao cũng không cần vượt144px. Các plateau combat chính rộng21/24/27/30u; hai cầu dài18u. Tầng cao nhất28,5u vẫn trong canvas42u, không cần tăng world height. Main route không phải vách cao liên tiếp; phần leo sâu nhất là lựa chọn thư khố, có loop về hành lang giữa.

Bốn overlap:

| Vùng / X sample | Các mặt đứng world Y | Chức năng |
|---|---|---|
| OV_OUTER /39u |15,75 /22,5u | Viaduct trên đường nền, lựa chọn đầu tiên |
| OV_LEFT /72u |13,5 /21 /28,5u | Ba tầng có combat pocket và loop thư khố |
| OV_HALL /99u |10,5 /18 /25,5u | Ba tầng quanh đại sảnh/cầu cao |
| OV_RIGHT /132u |15,75 /21u | Nhánh giữa quay về nền trước sân Boss |

Thân foundation kín/opaque; không khoét hang rỗng, không platform đá nổi, không collider body kín làm mất tuyến dưới. Actor/effects dùng sorting gốc trước environment; không đổi shared sorting. Chỉ mép top được author mới là mặt đứng; cột, rear hall và các relief panel là scenery, không tự thêm collider.

Vấn đề thật bắt được khi chạy motor: lip đầu nhánh ban đầu cùng Y với đường vào giữ player trên one-way, làm tuyến thấp không rơi xuống đúng điểm. Đã nâng bậc mở nhánh lên19,5u và giữ lối thấp17,25u bên dưới, thay geometry thay vì bật DropThrough hoặc làm yếu assertion. Nhánh phải kết thúc đúng X145,5u, không lấn vào sân Boss. Một typo fixture dùng east courtY18 được sửa về floor thật15,75u. Các test đều được chạy lại sau sửa.

## Bằng chứng runtime và camera

Xem [verification](verification/verification.json), [traversal thực tế](verification/continuous-traversal.tsv), [jump envelope](verification/jump-envelope.tsv) và contact sheets/captures trong `review/`. Unity dùng prefab/motor/input/camera gốc, ortho5,625; không chỉnh force, gravity hoặc action binding. Mỗi route đặt player một lần tại đầu vào, sau đó đi hết189u và quay về liên tục, không teleport giữa tuyến. Fixture support/presentation đặt riêng từng tầng được ghi riêng, không thay thế end-to-end proof.

Các ca kiểm: cả ba route +return; bốn hành lang thấp; bốn overlap/10 floor samples; hai cầu trong route trên; sân Boss đi42,4u mỗi chiều không nhảy; viewport/bounds/reset; jump envelope; mob218 native và projectile/VFX rehearsal gốc ở từng tầng. Visual rehearsal không có damage, loot, quest credit hoặc AI; không gọi là combat integration.

Ảnh camera gameplay chụp bằng chính output camera/pose/culling của scene sau motor traversal, không dùng panorama giả viewport. Ảnh các tầng riêng có ghi phạm vi fixture; chỉ dùng để đánh giá support/sorting/clearance. Ảnh đã chọn: [sáu khu + Trung sảnh và Boss](review/six-region-game-view.png), [10 tầng overlap với presentation gốc](review/overlap-native-contact.png), [sân Boss và clearance](review/boss-court-diagram.png). Ảnh native riêng trong [game-view](review/game-view/). Contact sheet có nhãn filename/dimensions; không dùng ảnh source thay Game View.

| Tuyến liên tục từ đầu map → Cấm Điện → đầu map | Nhảy đi | Nhảy về | Double jump |
|---|---:|---:|---:|
| Tuyến thấp/chính |7 |8 |0 |
| Tuyến giữa |5 |7 |0 |
| Tuyến cao thư khố/cầu |7 |9 |0 |

Các ca PlayMode V2 **8/8 PASS**,0fail/skip,382,444s; EditMode cuối **2/2 PASS**,1,027s. Sau sửa builder chống lặp proxy, hai lần rebuild liên tiếp chỉ có1Boss; ca Boss liên quan chạy lại **1/1 PASS**,26,749s. Geometry/routes không đổi ở sửa builder này. Source approved21/21 (56,632s), Python V2/exporter10/10; canonical rebuild `--verify` PASS; render Unity full18144×4032,5strips,**0pixel khác**, RGBA SHA256 `35523b8fc56200ad3b148d1bb1f9e508607839c7021e3dddb64aeb24bea9e97c`.

Motor gốc đo lại single40ms **179,3547px**, two-beat **276,1838px**; không đổi lực/gravity. Sân Boss42,4u mỗi chiều không nhảy; full native Boss canvas và vòng ấn gần sân đều nằm trong viewport ở hai phía cận chiến. Các phần thân overlap không tạo trần solid: upward pass là one-way hiện hành, không thêm collider trần hoặc tường vô hình. Wall/boundary và seam được đi qua trong E2E; các vùng support độc lập chỉ là kiểm bổ sung.

Prefab movement-only để trống reference `actionWeapon/weaponHand`. Khi kiểm presentation kỹ năng, fixture đã phát hiện lỗi thật này; V2 chỉ bổ sung renderer binding trên instance review theo cấu hình CombatArena (`ActionWeapon`order40, `WeaponHand`order50), không sửa prefab/script/input gốc. Kiểm skill/projectile không suppress error và đã chạy lạiPASS.

## Boss và Cấm Điện

Boss review vẫn **static SpriteRenderer arena-141**, scale1,15, pose/pivot nguyên bản; không AI. Canvas397×252px/PPU96 →4,75573×3,01875u; pivot198,36px, trên feet2,5875u / dưới0,43125u. Mob view gốc không có body Collider2D; status/hurt/select logic3,01875×2,25208u, không suy từ player.

Sân X145,5–189u, floor15,75u, home167,25u, walk/leash162,25–172,25u giữ bề rộng±5u. Disk15u nằm152,25–182,25u, dư6,75u mỗi phía. Không upper edge sau145,5u. Hậu điện/cột/trụ phía sau chỉ là artwork, không có mặt đứng có thể khai thác tầm đánh Boss. Mob thường nằm ngoài cả sân/disk, bao gồm patrol/status/pose margins.

Runtime local hiện có `BossEncounterState` + `BambooProbeCombatSession`, threat/contribution, retarget1s, empty10s reset và Cuồng Mạch. Giữ nguyên Basic/Nham Trảo/Địa Chấn/Nham Thạch Rơi, power, telegraph, cooldown, HP/damage/respawn60s. Đây không phải bằng chứng World Boss online hoặc combat PASS.

Geometry hit local giữ nguyên: BasicΔX≤2,1u, phía sau0,45u; Nham Trảo hướng nhìn−0,35..2,95u; Địa Chấn±5,5u với jump-safe above0,55u; đá rơi ba vùng X/Y±1,6u theo target, minimum separation2u. Camera cận chiến kiểm cả hai phía; không hứa player và Boss cùng khung ở mọi điểm cách15u. Không sửa camera để bù arena.

Chi tiết vòng ấn gần sân đã được dời trong **module source**, để vòng chính nằm trọn khung gameplay khi player ở hai phía cận chiến. Không scale Boss hoặc chỉnh panorama. Silhouette hậu điện/cột khổng lồ đọc qua các cao độ và panorama; camera mặt đất tập trung Boss, vòng ấn gần và chân kiến trúc, không cố hiển thị toàn bộ công trình24u trong viewport11,25u.

## Mob placement và spatial readiness

[Bảng23 slot](mob-placement.md), [JSON proposal](mob-placement-proposal.json), [spatial proposal](spatial-proposal.json). Giữ toàn bộ GlobalObjectId, identity, level20, definition, group, appearance/flying flags của baseline. **22 arena-218 +1 arena-141; không thêm203 hoặc NPC.** Normal guards:6low /10middle /6high. Bãi rộng, tách pocket, không patrol qua cầu thang hoặc yêu cầu AI chuyển tầng.

Mỗi row có feet/surface, walk/patrol/leash, respawn, headroom theo head visual Linh Biến3,46875u, margin status tới mép, peer spacing và khoảng tới anchor/exit/Boss. Rà soát đã loại các pocket quá gần đoạn cầu thang cao: guard ở giữa vẫn có headroom thật, không giảm scale hoặc tắt Linh Biến. Ground AI hiện hành không được coi là có pathfinding nhiều tầng; mọi patrol đề xuất nằm trên một dải phẳng cùng Y. Combat/chase/aggro/loot cần lượt gameplay integration sau khi được duyệt art/physics.

Arrival Map06[1,8;18], player spawn[4;18], SafeAnchor[4;17,95], return exit[0,8;18] là **proposal** trên sàn mới. Map06 gate vẫn Lv15+Q11Completed; return vẫn EdgeExit Lv1 không quest; arrival quay về Map06[178,5;11,25] giữ nguyên. Q12 thật **Lv17+Q11Completed**, nhận/trả Lâm Bá, vào CoAnCamDia →kill10 arena-218 →kill1 arena-141 với IsBoss ở step đang chạy. Không thêm contribution threshold, reward, NPC, QuestProp, gateLv20, portalMap08 hoặc progression mới.

## Kiểm thử, hiệu năng và giới hạn

Kết quả cuối và raw job IDs nằm trong verification; giữ riêng các ca runtime đã kiểm với các đo tĩnh. Full134/134 checkpoint Map06 được tái dùng cho production bất biến; không chạy full suite mới để gọi review này là production completion. Không áp dụng BASELINE-UI-001.

| Tài nguyên review | Height V1 | Height V2 |
|---|---:|---:|
| Catalog texture / environment SpriteRenderer |62 /119 |40 /70 |
| RGBA thô |1.529.203.972 byte |534.650.112 byte |
| Profiler texture allocation liên quan |2.983.202.789 byte |989.986.472 byte |
| PNG được import |2.311.505 byte |1.061.492 byte (giá trị cuối trong metrics) |

Memory giảm nhờ module foundation và ít lớp full-height hơn; không streaming framework, không đổi texture scale/quality hoặc render pipeline. Chi phí physics tăng vì tầng thật: V1 có32Collider2D toàn scene, V2 có39 (16solid +19edge sau merge +2biên +1camera trigger +1player). Renderer toàn scene114/77active ở EditMode;70environment. Một alias high/middle và hai segment middle cùng Y được gộp nên không có collider trùng. Builder đã được kiểm hai lần liên tiếp và chỉ giữ1proxyBoss. MCP rendering counters trả0 dù render hoạt động nên batches/SetPass **N/A**, không coi0 là tối ưu. Không có sample CPU/GPU frame-time hợp lệ; **N/A**, không suy FPS production từ Editor. Cảnh báo Metal memoryless khi capture và Unity AI AccountAPI timeout đã có từ trước; lỗi mới vẫn là blocker.

Map01–06, Map08, Sandbox, CombatArena, shared camera/motor/input, quest/AI/HP/damage/EXP/loot, năm font SDF và lockfile được kiểm SHA theo snapshot đầu V2. Chỉ báo cáo tổng Map07 được cập nhật; source/evidence Height V1 không ghi đè. Kiểm snapshot đầu V2 gồm6957file:6956file giữ nguyênSHA, chỉ `MAP07_REVIEW.md` được thêm phần dẫn V2. File allowlist dirty từ V1 giữ nguyên; V2 không thêm ngoại lệ kích thước. GUID/meta0error/0warning;10canonicalledgers/1268entryPASS; tooling7/7, docs links, LFSfsck, whitespace và fileguardPASS. Chỉ3PNG/meta draft không còn dùng do chính lượt V2 tạo được chuyển về scratch có thể khôi phục; không xóa cache hoặc tài nguyên baseline. Index rỗng; không stage, commit hoặc push.

Mở **Map07HeightPreviewV2**, Play không Pause, legacy VFX bar và collider overlay tắt, player ở đầu map. Click Game View để action map gốc nhận focus; không fake focus/ép Enable hoặc đổi runInBackground policy. Boss màu cam là proxy tĩnh. Chờ người dùng duyệt artwork, các tầng/tuyến, physics và Cấm Điện/sân Boss; chưa tích hợp gameplay production.

Trạng thái bàn giao được lưu tại [final-play-state](verification/final-play-state.json): Play=true, Pause=false, player[4;18], overlay và legacybar tắt, đúng1proxyBoss, original input enabled và cache action cùng map. Công cụ native key báo `noWindowsAvailable`; không có bằng chứng phím OS tự động. Unity mất focus thì action map tạm tắt theo đúng lifecycle gốc; click Game View để thử ←/→,↑ và F5 reset. Không đổi input/focus/background policy để che giới hạn công cụ.
