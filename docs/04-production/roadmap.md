# Huyền Lộ — Kế hoạch triển khai

Các số gắn BASELINE/TUNABLE là mốc thử, cần kiểm và hiệu chỉnh khi chơi thật.

**Việc cần làm trước:** thử mẫu Kiếm và Cung tối thiểu ở Pha R, rồi mới sản xuất nhiều nội dung. Bản chơi chính triển khai Kiếm trước; Cung đầy đủ theo các mốc sau. [Ca thử hai phái](playtest-and-balance.md#early-two-class-probe) hiện chưa có kết quả nghiệm thu.

**Phạm vi:** Hiện trạng, phạm vi từng giai đoạn, điều kiện chuyển bước, phân công và nguồn lực.

**Đọc nhanh:** [hiện trạng](#target-current-deferred) · [bản chơi đầu](#local-slice) · [các mốc](#phase-gates) · [nguồn lực](#management-window) · [việc đầu tiên](#first-coding-slice).

Các bảng chỉ dẫn thứ tự công việc; kết quả đạt/chưa đạt nằm trong tài liệu kiểm thử.

Luật liên quan tra ở [mục lục tài liệu](../README.md); kết quả kiểm ở [Kiểm thử và cân bằng](../04-production/playtest-and-balance.md), kế hoạch ở [Kế hoạch triển khai](../04-production/roadmap.md).

<a id="target-current-deferred"></a>

<a id="target-current-và-deferred"></a>

## Game đích, hiện trạng và phần hoãn

**TARGET** là toàn bộ P0 hiện hành: Tân Lữ, Kiếm và Cung; Lv 1–20 và Q1–Q12, trong đó Q9 tùy chọn; trang bị/kinh tế; năm map farm và ba khu hỗ trợ; Linh Biến, Boss, co-farm, chat và PvP. Kiến trúc đích là Unity Client + Dedicated Game Server + Spring Boot + PostgreSQL, có Login/Character Select, lưu tiến trình và khôi phục phiên.

Nghiệm thu cuối theo [Kiểm thử và cân bằng](playtest-and-balance.md#acceptance-routing) cần tối thiểu hai client đồng thời với backend/DB thật.

World và các danh sách nhận thưởng, nhặt đồ, threat phải an toàn với N người; hai client là mức kiểm tối thiểu, không phải trần người chơi hoặc tuyên bố capacity.

**CURRENT:** nền làm việc team tại Unity project `apps/client-unity`; gameplay production và backend chưa triển khai. [Setup](../00-development/setup.md) và [workflow](../00-development/workflow.md) phục vụ bắt tay vào task. Bước tiếp theo: **xác minh mẫu art/controls và G-B → local production slice → Dedicated với ít nhất hai client sớm → mở rộng production**.

Local-first phục vụ kiểm luật và tương tác; TARGET là game online.

**Mẫu hình Unity 2026-11-12 — Task 1:** [sân thử rừng trúc](character-bamboo-probe.md) đã có Tilemap/sàn/bậc/cầu, camera và Võ Phục/H01 Idle kiếm/cung hai hướng. Import/render riêng tám composition đã đối chiếu pixel; bốn Animator đã kiểm trong Play Mode. Đây là phần kiểm hình nhỏ của Pha R, chưa pass P01–P03 hoặc gate production. Task2 movement/camera và Task3 reference quái được bổ sung bên dưới; combat probe được bổ sung ở Task4 bên dưới; gameplay production/backend vẫn chưa triển khai.

**Sân chạy Unity 2026-11-12 — Task2:** [full map/DEV](character-bamboo-probe.md#task-2--full-map-movement-và-dev) có NSO05 đủ80×16 ô, movement hai-stage/DropThrough và camera Cinemachine; nhóm trưởng duyệt tạm collision theo NSO cho probe. DEV đổi3 đầu×4 full-body outfits/kiếm-cung, tốc chạy, collider/toàn cảnh/checkpoints/reset. Camera mở rộng20u tại16:9 và lia theo facing tham khảo NSO; giảm trượt ngang/giữ gravity đều; sửa chân trườn mép và cân độ cao hai cách kích hoạt extension. [Record](playtest-and-balance.md#bamboo-task2-evidence):33/33 PlayMode checks,29/29 regression Art và432 composition renders revision9; manual feel/pixel motion, traversal toàn tuyến và G-N vẫn chưa nghiệm thu. Không thay trạng thái production/backend CURRENT ở trên.

**Task3 reference quái 2026-11-12:** nhóm trưởng chọn178 Sói xanh và222 Đầu lĩnh đạo tặc thay mẫu Nấm Yêu dự kiến. [Hai prefab trong map/DEV](character-bamboo-probe.md#task-3--hai-mẫu-quái-nso-trong-map) đã có20 pose, patrol visual, đứng/đánh/phản ứng và bước từng pose hai hướng; root/PPU96 giữ tỷ lệ nguồn. [Record](playtest-and-balance.md#bamboo-task3-evidence):35/35 PlayMode checks và kiểm20 pose RGBA nguồn/output. Chỉ kiểm hình reference; AI/combat/Hit–Death lifecycle, artwork tự vẽ và P05/P06 production chưa nghiệm thu.

**Task4 combat local 2026-11-12:** [sân thử hai phía](character-bamboo-probe.md#bamboo-task4) thêm Kiếm Tân Lữ, chọn đích/HP/Death–respawn và hai quái Hybrid/Return; đạn Sói và FX222 tách đúng lớp nguồn. [Evidence](playtest-and-balance.md#bamboo-task4-evidence) giữ các checks. Đây là fixture một player trong `Assets/Probes`, chưa triển khai production combat/Dedicated/backend, loot hoặc Cung playable. Bổ sung [chỉnh nhảy/AI/hit/HUD/DEV](character-bamboo-probe.md#bamboo-hit-ai-refinement): nhận nền thật, tuần ở xa, recoil/splash nguồn, player hit/death và công cụ theo dữ liệu map; kiểm focused, chưa nghiệm thu feel bằng tay.

**REFERENCE APPROVED 2026-11-07:** [bộ quái NSO](../../art-source/references/nso/mobs/study/README.md#ranged-mapping) đã được người dùng chốt gồm bảy normal và hai phương án hình của cùng Boss Lv20, đạn vàng/dư ảnh và attack VFX tại mục tiêu. PNG nguồn chọn lọc nằm ngoài `research/`; sheet/action/combat GIF và builders đã có.

Bộ tham khảo NSO giữ bộ trắng gốc, A1/A7 và sáu biến thể ghép hình NSO để đối chiếu trong [bộ tham khảo đầy đủ](../../art-source/references/nso/README.md); [Art owner](../03-art/art-and-visual-production.md#approved-art-direction) giữ mapping và giới hạn pose lộn nguồn. Huyền Lộ dùng các bộ thân nguyên bộ theo [quy tắc Giáp](../03-art/art-and-visual-production.md#character-visual-binding). Mẫu NSO là tư liệu hình và chưa nghiệm thu Unity import/camera/P05R.

**DEFERRED** là hạng mục vẫn thuộc TARGET nhưng chưa nằm trên đường phụ thuộc đầu tiên. Cung là P0. Giữ toàn bộ skill, projectile, gear, pose/VFX và các phép kiểm Kiếm/Cung. Slice sớm triển khai Kiếm trước; Cung vẫn được giới thiệu trong Q6 và có thể ghi “Chưa mở trong bản thử nghiệm” khi chưa playable. Nhãn giới hạn này không dùng trong sản phẩm cuối.

<a id="docs-phase-readiness"></a>

<a id="readiness-và-các-gate-còn-mở"></a>

### Mức sẵn sàng và các mốc còn mở

**Đủ tài liệu để bắt đầu triển khai từng phần nhỏ.** Nội dung Q2 và hướng dẫn bình MP không chặn Q6 đã được duyệt; quy tắc điểm khôi phục đã thống nhất với tài liệu Online.

Điều này chưa có nghĩa mọi thiết kế đã chốt hoặc các mốc G-B/G-L/G-N/G-D đã đạt. Bảng dưới nêu việc còn cần quyết định, thử nghiệm và đo kiểm.

| Loại việc còn lại | Trạng thái / ảnh hưởng | Việc tiếp theo và gate |
| --- | --- | --- |
| Content decision | Q11 package chưa chốt, chặn final authoring Q11/maps liên quan; Q2 không còn chờ content approval | Một lượt riêng duyệt [Q11 graph](../01-design/quests-and-narrative.md#q11-restoration), không dùng placeholder làm production content. Q2 blockout/definition validation ở G-B/G-L |
| Gameplay profile probes | Combat eligibility/LoS/C1–C2/Return là OPEN có chủ đích, không chặn coding probe hoặc chứng minh balance frozen | Implement switchable profiles + logs trong C0/PHY-01; chơi rồi chọn tại owner, không chốt tiếp bằng suy đoán trên giấy |
| Data tuning | One-outcome loot model đủ implement; rates/weights và quest pacing chưa production lock | Tạo `loot-v0-probe` có version theo [EV/probe owner](playtest-and-balance.md#loot-model-transition), đo income/bag/shop pressure và fresh route tại G-C/F/QUEST-03 |
| Technical durability | Potion durable handoff, death pre-commit policy và A15 clock/cap ordering chưa nghiệm thu; chặn G-D/G-T | Spike process crash/unknown commit/lost ACK/two writers theo [Online candidates](../02-technical/online-and-persistence.md#potion-durability); test rồi chọn, không gọi RAM queue crash-safe |
| Art production | [Phong cách mức 3 và raster pose-offset đã duyệt](../03-art/art-and-visual-production.md#approved-art-direction); Unity integration/camera/effort chưa nghiệm thu | Pha R/P01–P15 rồi G-N trước nhân catalog/families; [workflow](#art-workflow) giữ phạm vi nhỏ |

Các OPEN khác tiếp tục tại [Open Decision Index](../README.md#open-decision-index), gồm inventory shipment/canDiscard và data/schema details. Không biến toàn backlog thành blocker của Slice 1 hoặc bỏ gate tương ứng để gọi TARGET done.

| Nhóm | Trạng thái hiện hành | Điều kiện quay lại / mở rộng |
| --- | --- | --- |
| Tân Lữ → Kiếm, movement, chọn skill và PrimaryAction (combat branch) | CURRENT docs và kế hoạch probe; chưa triển khai revision mới | Review production base, rồi kiểm G-L theo controls mới ở tốc độ thường |
| Vân Khê Thôn, Thanh Trúc Viện, Sương Hoa Nguyên; NPC/Nấm/Sói/Dummy/UI | CURRENT phạm vi blockout và local slice; layout production chưa author | Kiểm tuyến Q1–Q6, năm Dummy3+2/bốn Q3 kills, địa hình mới, mật độ và khu chức năng NPC |
| Kiếm Lv 10/13/17, Q7–Q12 và các map sau Sương Hoa Nguyên | DEFERRED khỏi slice đầu, vẫn P0 | G-N và G-D; fixture hẹp chỉ kiểm kỹ thuật, không thay hành trình thật |
| Cung playable, skill/gear/projectile/pose/balance | DEFERRED IMPLEMENTATION, vẫn P0 | Minimal Cung và so Kiếm/Cung ở Pha R; production Cung sau G-N, trước nhân toàn bộ family; giải OPEN liên quan |
| Dedicated với ≥2 client | Gate sớm sau G-B và G-L revision mới; chưa bắt đầu | G-N trước mở production content/art rộng, trên production base |
| Login/Character Select, Spring/PostgreSQL, ticket/lease/checkpoint/reconnect | DEFERRED khỏi slice local, vẫn P0 | G-D sau gate mạng; adapter RAM không thay DB thật |
| Co-farm/chat/shared claim, Linh Biến và Q8 | DEFERRED khỏi slice đầu | G-N kiểm N recipients/MapId; G-D kiểm commit; G-C mở route/content |
| Boss và tải hình ảnh online đầy đủ | DEFERRED khỏi slice đầu | G-C → G-F; giữ luật Boss và kiểm telegraph/camera/TTK thật |
| PvP/Q9/escrow/settlement | DEFERRED khỏi slice đầu, vẫn P0 | G-D trước G-P; Q9 optional không cho phép bỏ hệ PvP |
| Na Di Phù — đi nhanh giữa các vùng đã mở | P1, tạm chốt vật phẩm có hạn và dùng không giới hạn trong hạn; chưa triển khai | Chốt giá/thời lượng/mốc bắt đầu hạn/UI và chính sách dùng khi giao chiến tại [Items](../01-design/items-and-economy.md#timed-fast-travel), rồi kiểm chuyển map/expiry/replay; không mở rộng slice Q1–Q6 |
| Buff mới, shield/groggy, QoL/P1/P2 khác | Đề xuất chưa duyệt | Tra [Game Design — đề xuất P1](../01-design/game-design.md#research-ideas); phím R trong proposal controls hiện dành cho Food, không suy ra Buff R đã duyệt |

<a id="local-slice"></a>

## Lát cắt local đầu tiên

**BASELINE phạm vi G-L:** Q1–Q6, Tân Lữ → Kiếm, ba map **Vân Khê Thôn / Thanh Trúc Viện / Sương Hoa Nguyên**. Hướng triển khai vẫn Kiếm trước → local trước → gate mạng sớm. Trúc Ảnh Lâm mở trong quest state sau Q6 nhưng nằm ngoài build slice đầu; MapExit phải báo giới hạn bản thử. G-L không thêm Q7/enhance để thay mục tiêu đang kiểm.

Phạm vi có thể được review sau blockout nếu bằng chứng cho thấy cần đổi; khi đó cập nhật mục này, G-L và kế hoạch kiểm liên quan.

**Phạm vi slice không phải phạm vi định nghĩa quest.** Production phải có đầy đủ 12 `QuestDefinition` cho Q1–Q12, điều kiện, bước hành động, thưởng, NPC nhận/trả và mở khóa theo [Nhiệm vụ và cốt truyện](../01-design/quests-and-narrative.md#quests-story). G-B review cách biểu diễn cả tuyến; G-L chỉ chạy đoạn Q1–Q6.

Những quest sau phải nằm trong tuyến production thật ở G-C/G-T, không được thay bằng vài con số tracker hoặc preset debug.

Mẫu art/rig theo [Art](../03-art/art-and-visual-production.md#first-art-probe) và [pipeline](../00-development/tooling-and-assets.md#duong-di-asset). Preview/import kiểm hình ảnh/pipeline; G-L kiểm hành trình trên production base.

G-L chạy onboarding Tân Lữ → Kiếm theo [canonical quest route](../01-design/quests-and-narrative.md#quests-story). Minimal Cung probe Pha R dùng fixture riêng, không thay fresh-run Kiếm hoặc full-route Cung ở G-C/G-T.

Q6 discovery nói chuyện cả Phong Du và Diệp Lam trong cả slice Kiếm và route Cung; mentor đã chọn giữ admission/turn-in, mentor kia vẫn có contextual Talk.

G-L acceptance chi tiết dùng [gate protocol](playtest-and-balance.md#technical-gates) và [QA cases](playtest-and-balance.md#qa); [Runtime discipline](../02-technical/gameplay-runtime.md#architecture-discipline) giữ implementation boundaries, không bảng requirement thứ hai tại Roadmap.

**Chưa bắt buộc cho G-L:** login/backend/DB, network/reconnect, full production Cung, PvP, Boss và các map sau Sương Hoa Nguyên. Local dùng profile/fixture và RAM; phải báo dữ liệu có thể mất khi reset/đóng phiên. JSON chỉ phục vụ config/fixture/import-export dev. Thành công trong RAM chưa chứng minh crash atomicity hay persistence.

Dummy placements/HP/timer theo quest owner; G-L kiểm route và contention, không tự đổi farm respawn. Gravity/momentum giữ; air S2/S3 vẫn OPEN, không khóa movement để giảm công vẽ.

<a id="phase-gates"></a>

## Các phase và gate mở rộng

Gate chỉ pass khi có bằng chứng đúng revision. [Kiểm thử và cân bằng](playtest-and-balance.md#technical-gates) giữ setup và contract kiểm; trạng thái quyết định gameplay nằm ở semantic owner, index tại docs/README.md. G-x dưới đây là gate triển khai. **Hiện chưa có gate production theo revision mới được xác nhận pass.**

| Phase / gate | Điều kiện vào và công việc | Điều kiện ra / cho phép tiếp theo |
| --- | --- | --- |
| Pha R — xác minh mẫu | Minimal Kiếm/Cung controls/UI/art/rig theo contract hiện hành; kiểm mẫu theo production workflow | Có contract hiện hành, danh sách giả định cần đo và mẫu nhỏ đọc được; không biến mock thành production base |
| Pha B / **G-B: production base review** | Review input/intent/pending/clock/IDs/definitions/physics/commit/presentation; review typed ObjectiveGroup/QuestDefinition toàn bộ Q1–Q12 (MobIdentity, special predicates, RNG/staged grants/restoration OPEN, physical bindings, NPC/rewards/unlocks) và class/NPC dependencies rồi dựng base nhỏ; review C0 PrimaryAction/ActiveFocus/acquisition/propagation/presentation trước actual quest credit | Ownership/dependency rõ; kiểm core theo revision mới; room production sơ bộ; quyết phần reuse/rewrite. Không dựng framework chỉ vì đối xứng |
| Pha L / **G-L: local slice revision mới** | G-B và C0 pass cho combat/real kill flow; ghép Q1–Q6/Kiếm từ base, blockout ba map và kit đủ đọc | Route fresh Q1–Q6 cùng log/video, review feel/UX ở tốc độ thường; các phép kiểm áp dụng trong bảng dưới đạt. Art/QA/rework có số đo; mở G-N |
| Pha N / **G-N: Dedicated + ≥2 client sớm** | G-B/G-L mới pass; rules/resolver/timeline chạy headless; adapter RAM ghi rõ fixture dev | Hai client độc lập kiểm movement/MapId/kill/quest/shared claim, stale life/replay/late result, dead-focus và HP người chơi khác; N-safe recipients/claim/threat. Đo correction/latency/headless; mở rộng có chọn lọc |
| Pha D / **G-D: backend/persistence thật** | G-N pass; thay fixtures bằng Spring/PostgreSQL, giữ một writer và domain result chung | Login → Select → one-time ticket → join; lease/duplicate, checkpoint/SafeAnchor/HP0; N recipients, claim/quest commit idempotent; crash/outage/retry trước/sau ACK. ClassChosenLevel và class transaction bền vững |
| Pha C / **G-C: content và hai phái** | G-N trước art rộng; G-D trước nghiệm thu route dài có dữ liệu bền | Kiếm và Cung, skill/passive, gear HP/MP mới; Q7–Q12, bảy mob identities/bảy rigs, các map/Linh/Q8 đúng design owner. Chạy đủ định nghĩa quest trong tuyến thật; kiểm balance/pose trước nhân variants |
| Pha F / **G-F: Boss và tải online** | Content/skill/world đã ổn; schema/lifecycle không đổi lớn | Lịch/telegraph/Slow/Cuồng, corpse/loot/credit/camera đúng; chơi thật ≥2 người và probe 3–4+ để tìm giả định fixed-pair. Ghi máy/build/CPU/bytes/latency, TTK và journey; không suy capacity từ ca pass |
| Pha P / **G-P: PvP/chat và ghép online** | G-D trước escrow; movement/combat/recovery đủ ổn | 10 stakes, escrow hai bên, Food/quota, timeout DRAW/forfeit/abort, settlement/crash retry; Map Chat/reconnect/standalone package. Q9 vẫn optional trong route |
| **G-T: nghiệm thu TARGET** | Hai phái và toàn P0 đã ghép; các gate phụ thuộc có bằng chứng | Đối chiếu owner design tương ứng/owner kỹ thuật tương ứng trên Client + Dedicated + backend/DB thật, ≥2 người đồng thời; full fresh-run Q1–Q12 từng phái theo mục dưới. Không gọi TARGET done khi thiếu Cung, Q12/Boss/PvP/recovery |

G-N dùng phạm vi local đã kiểm lại và diễn ra trước khi làm rộng art/content. Không chờ xong toàn bộ Cung/gear/Boss mới kiểm authority trên Dedicated. Spike không backend chỉ là fixture dev; G-D vẫn bắt buộc trước khi nhận persistence/reliability là hoàn thành.

<a id="management-window"></a>

## Khung quản lý hai tháng, nhóm bốn người

**Hạn nguồn lực thực tế: hai tháng/bốn người.** Dùng khoảng tám tuần quản lý kể từ lúc bắt đầu thực hiện. Chưa có ngày bắt đầu hoặc số giờ khả dụng từng người nên chưa thể suy deadline lịch/tổng person-hours. Bảng dưới là mục tiêu quản lý, không cam kết toàn TARGET chắc chắn hoàn thành trong hai tháng.

| Tuần mục tiêu | Đầu ra để review | Điều kiện / xử lý nếu chưa đạt |
| --- | --- | --- |
| 1 | Minimal Kiếm/Cung controls/UI/art/rig và review base nhỏ | Ghi assumptions, OPEN và công sửa/% dùng được thật |
| 2 | Core production base/local room → G-B; definitions Q1–Q12, input/clock/IDs/physics/AI/kit | Review select-only/PrimaryAction (combat branch), class/NPC dependencies, terrain/mật độ mới; chưa nhân toàn bộ family |
| 3 | Ghép Q1–Q6 Nấm→Sói/Kiếm, blockout ba map, art/UI nhỏ → G-L revision mới | Fresh route, review tốc độ thường và logic retry/death; thiếu UX/art thì gate còn PARTIAL |
| 4 | Dedicated + ≥2 client trên slice → G-N | Checkpoint mạng trước production rộng; nếu boundary/headless/recipients sai, sửa trước mở rộng |
| 5 | Spring/PostgreSQL/auth/ticket/lease/commit/recovery → G-D mục tiêu; tích hợp production Cung sau minimal probe Pha R và nếu G-N pass | Chưa pass DB thật chưa nhận persistence done; Cung vẫn DEFERRED P0 nếu chưa triển khai |
| 6 | Kiếm skill/gear, Q7–Q8/Linh rồi mở tuyến theo G-C; Cung probe và tích hợp | Đo cadence/sustain/HP/gear mới và mật độ; ưu tiên đoạn hành trình liên tục đã kiểm |
| 7 | Boss/recovery/chat; PvP khi G-D và combat đủ ổn; tiếp tục route Cung | Ghi từng hệ đã đạt/chưa đạt, giữ đủ definitions và full-route backlog |
| 8 | Regression, package standalone và evidence fresh-route; G-T chỉ khi đủ P0 | Báo phạm vi thực đã chạy. Thiếu thời gian thì review lịch/phạm vi bản thử với chủ dự án, giữ nguyên TARGET |

Hạng mục độc lập trong G-C/F/P có thể làm song song sau gate phụ thuộc. Schema/fixture và art probe được chuẩn bị sớm, nhưng không tự mở production rộng hoặc chứng minh gate đã pass.

| Vai trò chính trong nhóm bốn người | Trách nhiệm và phối hợp |
| --- | --- |
| 1 — Nhóm trưởng / nhân vật / hình UI | Vẽ player và phần trang bị nhìn thấy; giữ hướng hình, HUD/UI kit và hỗ trợ triển khai UI; điều phối, review và theo dõi bản ghép |
| 2 — Gameplay / Dedicated | Input/movement/camera, combat/stat/timeline/lifecycle, player presentation; Dedicated/replication, combat Boss/PvP và chat, phối hợp người 4 ở session |
| 3 — World / quest / quái / map | Blockout/terrain/MapExit, NPC và definitions Q1–Q12; hành vi/spawn quái, kit map và quái đầu vẽ lại; route slice rồi mở phần sau theo gate |
| 4 — Vật phẩm / kinh tế / backend | Inventory/equipment/shop/loot/consumable/enhance, UI thao tác liên quan; Spring/DB/auth/session/recovery và giao dịch durable, phối hợp người 2 ở Dedicated |

[Phân công lần 1 — tối đa 3 ngày](phan-cong-nhom.md) gồm mở đầu, bốn phần gửi riêng và kết chung; hạn tính từ lúc giao việc, hết đợt bàn giao phần đã làm để nhóm trưởng gộp và chia tiếp. Danh sách việc rộng có thứ tự ưu tiên, không cam kết toàn bộ hoàn thành trong ba ngày. Cả bốn đều code, art còn học; phần vẽ chia theo hệ liên quan, nhiệm vụ hỗ trợ đổi theo tải thực tế. Khung tám tuần ở trên là mốc quản lý ban đầu; nhóm hiện báo còn dưới tám tuần, khoảng 10–20 giờ/người/tuần, chưa có hạn bàn giao cuối cụ thể. Không suy các tuần mục tiêu là lịch cam kết còn áp dụng nguyên vẹn.

Đây là phân trách nhiệm, không giả mọi người cùng chuyên môn hoặc làm full-time. Review bằng giờ khả dụng còn lại và giờ thực đã tiêu cho gameplay/art/editor/backend/integration/QA/rework.

<a id="art-workflow"></a>

## Giao việc cho mẫu art

Pha R phải review [Master Pose Schema / Visual Set probe](../03-art/art-and-visual-production.md#first-art-probe) và [P01/P02/P03 acceptance](playtest-and-balance.md#modular-character-acceptance) trước chốt raster budget; P15 đo công thực, không chỉ review một outfit.

Pha R/P15 dùng [Art workflow và phép đo output/giờ](../03-art/art-and-visual-production.md#art-tool-workflow); task tuân [Runtime discipline](../02-technical/gameplay-runtime.md#architecture-discipline).

Brief và bàn giao theo [workflow](../00-development/workflow.md); team ưu tiên tự vẽ/sửa Aseprite theo [chuẩn đã chốt](../03-art/art-and-visual-production.md#approved-art-direction); PixelLab tùy task theo [tooling](../00-development/tooling-and-assets.md#pixellab).

Khi sát hạn demo đồ án phi thương mại, cho phép asset mượn có nguồn/nhãn/record cần thay theo [demo policy](../00-development/tooling-and-assets.md#demo-art-policy); ưu tiên thay bằng art riêng trong thời gian còn lại, không tính borrowed-demo là art tự vẽ hoặc release-ready. Chỉ mở production theo gate bên dưới.

**Map/mob/VFX micro-slices — PLAN, CHƯA CHẠY:** bổ sung vào Pha R/base/local/Dedicated hiện hành; không gate mới, không thay Slice 1 là coding slice đầu hoặc mở full content sớm. Mỗi mẫu đo authoring/integration/QA/rework, dùng [P05/P06/P08/P09/P04/P12](playtest-and-balance.md#map-mob-vfx-validation).

| Mẫu trước khi nhân production | Đường làm và evidence | Lúc mở rộng |
| --- | --- | --- |
| Map authoring | Một farm room: Tile Palette/MapRoot → Ground + structural OneWay → background/decor → Spawn/NPC/Exit/regions/approved landmark markers cần thiết → Validate/refresh → Client/Local, rồi same-source Dedicated | Pha R thử workflow nhỏ; G-B review representation, G-L kiểm local route; G-N kiểm round-trip ≥2 client trước full families/content. Room không thay blockout ba map G-L. RuleTile/custom brush, batch tooling/advanced Editor UX chỉ đầu tư sau basic room path pass; không xây Map Editor lớn trước |
| Mob visual | Nấm + Sói → minimal Mob Visual Definitions → ít body rasters → move/anticipation/hit/death/facing + ranged source→flight→target-impact clock (cùng sàn/chéo tầng, hai hướng) → eligible Trúc Giáp Thú Lv8 Linh overlay fixture → camera gameplay review | Pha R P05/P06 + P15; xử missing pose/feedback trước, qua G-N mới nhân roster bảy rigs/bảy identities ở G-C. Boss bespoke ở G-F/P14, không normal-raster cap |
| VFX early combat | Sword S1/S2 và Bow S1/S2 → main cue/projectile khi cần/impact/status fixtures → pool reuse/life reset → target-based independence | Pha R minimal hai phái; C0/P04 giữ propagation/clock fixtures, S3 theo current gate/fixture. G-L chỉ route Kiếm; P12/G-N chứng minh Dedicated, full Bow/gear/VFX production sau gates phù hợp. Không kéo full catalog vào early probe |

<a id="production-release"></a>

## Khi nào mở production và điều gì được hoãn

Trước G-N chỉ làm mẫu nhỏ đủ kiểm: room, default/outfit I, Khuyết Nhận Kiếm và minimal Cung S1/S2 + sockets cùng vài mob/kit primitives. G-L vẫn cần blockout chơi liên tục đủ ba map; room art không thay hành trình. Trước nhân mỗi family sau G-N cần evidence pose/socket/readability và xử lý các OPEN liên quan trong phạm vi đó.

G-N không tự duyệt tổng raster/module/camera hoặc công chưa đo; dùng manifest thực, không phép đếm của phương án art cũ.

Cắt P1/P2 và polish trước: giảm cosmetic variations/shake/sound/phần trình bày cầu kỳ, giữ thông tin gameplay/pending/status/telegraph, Storage core và Journey scores. Cung/Boss/backend/PvP hoãn khỏi slice đầu theo thứ tự hiện hành, không xóa khỏi TARGET. Review cuối tuần 2/4 và sau mỗi gate bằng công còn lại. Nếu TARGET vượt hai tháng, trình phạm vi bản thử và lịch tiếp theo cụ thể; không hạ nghĩa final DoD.

<a id="consolidation-slices"></a>

<a id="implementation-readiness--vertical-slices-sau-consolidation-2026-10-09"></a>

## Các phần triển khai nhỏ và điều kiện hoàn thành

**PLAN/PROPOSAL; chưa code hoặc pass gate.** [Responsibility matrix](../02-technical/gameplay-runtime.md#responsibility-matrix) giữ boundaries đề nghị. Unity project đã có tại `apps/client-unity`; gameplay production và `backend/` chưa tồn tại. Module dưới đây là boundary đề xuất, không phải classes/files hiện có; G-B quyết layout nhỏ nhất.

**Thứ tự đề nghị:** Inventory → Two-Stage Jump / Drop; C0 combat contract sau base/movement và trước real combat death credit; shared UI → Shop → regular ground → personal entitlement → collection objectives → Q2/mentor → presentation integration. Two-Stage Jump đi trước Q2 để blockout kiểm riêng base traversal và modest extension theo movement owner.

Minimal Kiếm/Cung art probe vẫn làm sớm ở **Pha R**; Slice 9 chỉ tích hợp vào production. Review schema/data cho đủ 12 QuestDefinitions tại G-B; Q2 content đã duyệt, Q11 cần lượt chốt graph riêng trước final authoring, tuyến Q8+ nghiệm thu ở G-C. Fixture local của Slice 6–7 phục vụ Q2/Q4; durability chỉ hoàn thành sau G-N/G-D.

Dedicated receiver/replication và Spring commit adapter là các PR nhỏ tại gate tương ứng, không gộp vào PR Inventory.

Mỗi slice phải có demo hẹp chạy độc lập, logs và rollback theo definition revision. Chưa có save production để migrate SQL; mục Migration nói cách xử lý fixture/import nếu được tạo. Không đổi lịch TARGET, không dùng preset thay fresh acceptance.

<a id="combat-micro-slice"></a>

### C0 — Combat contract gate / micro-slice trước real quest credit và full VFX

- **Mục đích:** cô lập targeting/propagation và sáu SkillIds trước ghép loot/collection hoặc sản xuất art rộng.
- **Phụ thuộc:** Pha R minimal hai phái/S2 A-B và G-B boundaries/typed QuestDefinitions; Slice2 cần cho pending/arrival/vertical physics thật. Slice1/3/4 có thể đi độc lập bằng command fixtures; C0 không buộc Inventory PR đầu tích hợp combat.
- **Đặc tả cần có:** PrimaryAction/one ActiveFocus/modal→concrete typed intent; combat acquisition/focus/pending; primary validator; SinglePrimary/PrimaryProximity/SnapshotSpread/PrimaryExplosion; immutable action snapshot/result; unique status cache; presentation đọc ordered actual results. Đủ sáu SkillIds bằng data fixture đúng unlock, không cấp skill thật sai level.
- **Phần triển khai tối thiểu:** room disposable/production harness nhỏ, một caster/primary + configurable secondary/solid/one-way/life; C1/C2, vertical và LoS A/B explicit profiles. Minimal SwordS2/BowS2 pose/impact probe, không full assets hoặc quest route.
- **Dữ liệu cũ và bản thử:** dựng/test trên production base; giữ power/MP/CD/range primary/caps/timing/cancel. New stats hoặc kỹ năng không thuộc slice.
- **Server:** pin source/primary/start clock/MP-CD; validate tại start/HitMoment; Kiếm query primary-near set trước apply; Spread immutable indices, Huyền Băng Tiễn valid center; results/lives/status/damage không VFX collision, không SpawnGroup gate.
- **Client:** select-only/PrimaryAction/pending reasons/one ActiveFocus; actor/weapon riêng, một main/action, actual landed impacts/status; late/replay/life mới không effect cũ. Auto-face chỉ accepted start là baseline probe, không focus-only.
- **Lưu dữ liệu:** không DB mới hoặc claim durable; RAM ledger/death fixtures kiểm one terminal event/recipient, actual transactions phải Slice5–7/G-D. Không save từng hit.
- **Dev Mode:** target positions/lives/MapId/identity/group/variant/Evade seed; death trước resolve, movement/focus/slot/replay, ≥2 caster/>5 recipients; log profile/start/resolve/indices/cache/action/result IDs.
- **Kiểm logic:** six-policy target sets/caps/power indices, ties/boundaries/invalid primary-secondary/status fail cache; source snapshot; wrong life/map/identity special predicates; no refill/double primary.
- **Kiểm tích hợp:** [15 acceptance cases](playtest-and-balance.md#recovery-combat-acceptance) cùng timing/MP/CD, Rigidbody pending/arrival/vertical, result trước FX retire; one death không credit group kế. C1/C2/LoS A/B so cùng setup.
- **Kiểm nhiều người:** local multi-actor fixture trước, rerun ≥2 Dedicated Clients ở G-N; one life/death/recipient ledger, delayed/stale/replayed hit/status, player death giữ valid focus HP; RAM không pass network/durability.
- **Kiểm bằng người chơi:** KiếmS2 và CungS2 lặp cùng camera, sau primary/sau player/terrace/tường, AAA readability và 2/4+ clutter; chọn profiles dựa evidence, không tự LOCK số chưa duyệt.
- **Điều kiện hoàn thành:** sáu skills/15 cases có logs expected/actual; direction và executor recommendations rõ, policy OPEN có A/B evidence hoặc explicitly unresolved/no balance pass; không conflict Combat/Runtime/Art. C0 correctness cần đạt trước nối actual MobKilled→normal loot/personal rights/quest credit; G-N/D/C vẫn phải rerun gate thích hợp.
- **Rollback risk:** propagation đổi target distribution/aggro/falloff nên TTK/pacing cần đo lại trên profile; rollback profile revision không sửa nguồn stats hay đã committed quest rights.

### Slice 1 — Inventory 60 và compatible stack

- **Mục đích:** capacity/identity/quantity là nền cho mọi Buy/Pickup/TurnIn; cần chứng minh invariants trước UI/content.
- **Phụ thuộc:** Pha R và G-B boundary review; chưa cần combat, quest hoặc DB chạy thật.
- **Đặc tả cần có:** capacity 60/Storage 40, stack key/explicit canDiscard/protection policy, unique instance IDs, checked quantity, expected character/inventory revision, immutable command payload và receipt; versioned definitions không copy gear stats cũ.
- **Phần triển khai tối thiểu:** Add/Remove/Merge/Split/Discard/Capacity planner trên state copy, một commit function, RAM receipt/revision adapter và room/harness thấy Add/Merge/Reject/Replay; chưa Shop/Quest logic.
- **Identity:** split tại technical bound tạo IDs mới, không dùng một ID cho nhiều stacks.
- **Server:** validate ownership, positive quantity, checked arithmetic và whole-payload capacity trước mutation; local receiver và dedicated adapter sau G-N dùng cùng path.
- **Client:** inspect panel cho occupancy/quantity/pending/reject, đủ demo; chưa full UI kit/art production.
- **Lưu dữ liệu:** RAM fixture ghi rõ mất khi đóng; chuẩn bị result/revision seam cho G-D, không gọi JSON/RAM là authority bền vững. Gold/cost kiểm tại Shop khi cần.
- **Dev Mode:** FillBag60Distinct, GiveCompatible, NearNumericBound, InjectCommitFailure/Replay trong test profile; không release commands.
- **Kiểm logic:** reject món distinct thứ 61; merge khi 60/60; sai binding; 0/âm/overflow; user split k/empty slot/new stackID/no source receipt clone; manual merge/sort selection survivor; protected discard reject; capacity reject không mất quantity; unique gear không merge; duplicate incoming ID reject.
- **Kiểm tích hợp:** receipt lookup trước revision check; cùng ID khác payload reject; failure giữ toàn state; Store/Take nối fixture phải giữ identity/quantity.
- **Kiểm nhiều người:** hai actor states độc lập và competing mutations serialize trong fixture; ghi chưa G-N PASS. Tại G-N chạy wrong sender/two writers/stale revision thật.
- **Kiểm bằng người chơi:** 60/60 vẫn thêm được compatible item; món khác báo thiếu ô; UI hiển thị quantity chính xác, không cần kill/grant để demo.
- **Điều kiện hoàn thành:** invariants, receiver/RAM seam, demo độc lập và test logs đạt; chưa tuyên bố Inventory durable.
- **Rollback risk:** data semantics ảnh hưởng mọi handler; version fixture/definition trước tích hợp Shop/Quest để rollback nhỏ.

### Slice 2 — Two-Stage Jump / Drop và camera vertical probe

- **Mục đích:** Q2/traversal phải được author theo [movement/camera owner](../01-design/combat-and-character.md#movement-direction); kiểm feel trước khi khóa production geometry.
- **Phụ thuộc:** physics/input clock review G-B; không phụ thuộc Shop/entitlement; giữ ordering sau Inventory/base và trước Q2/C0 phụ thuộc movement.
- **Đặc tả cần có:** implementation theo semantic owner; Stage-1 start và shared one-shot extension của đúng jump instance; coyote/buffer chỉ Stage 1; Jump/Drop riêng, lifecycle từng ignored support pair. Camera airborne reveal/long-drop trước landing, normal hop ổn định.
- **Phần triển khai tối thiểu:** room có solid step và one-way gỗ có support; kiểm Stage1/Stage2/Drop/camera trước tám map; không thêm topology/tooling production.
- **Validation:** JUMP-01..07/CAM-01..05; Q2 không bắt Drop. Author ledges theo hai traversal envelopes trước fresh route.
- **Server:** không release cutoff hoặc full second launch; forces/fall/hold threshold/ascent margin TUNABLE. Authority validate start/extension sequence/life/jump clock/one-shot, không trust client boost; latency schema OPEN tại G-N. Drop chỉ current standing support pair, restore crossing/timeout/death/map/disconnect/destroy, không disable platform toàn cục.
- **Client:** ↑/↓ locked actions; Input Handling Both của project template không là implementation New Input System production. Velocity/phase phục vụ visual/camera, presenter không set gravity; Space/S không primary bindings.
- **Lưu dữ liệu:** không lưu jump-instance/extension/buffer/support pairs/facing DB; clear state khi session/map mới. G-N kiểm sequence/life/correction.
- **Dev Mode:** log press/held/release/start tick/current jump/extension count/grounded/vy/apex/camera Y/support pairs; không fake quest credit.
- **Kiểm logic:** hold threshold/ascent-margin boundaries và shared one-shot; coyote/buffer chỉ base start; Jump+Drop trên one-way ưu tiên Drop, trên solid ưu tiên Jump.
- **Kiểm tích hợp:** Rigidbody thật single tap/short hold/deliberate hold/relaxed second press/near-apex press/falling/one-shot/landing reset; ceiling collision, terminal fall, render FPS; camera short hop/high ascent/long drop/staircase/Pixel Perfect. [Acceptance matrix](playtest-and-balance.md#movement-camera-acceptance) ghi exact probe values/evidence, không compile-only PASS.
- **Kiểm nhiều người:** hai actor trên một sàn, một Drop không ảnh hưởng người kia; stale/replay không thêm start/extension; RTT/jitter correction tại G-N.
- **Kiểm bằng người chơi:** Stage1 đủ small traversal, Stage2 modest extension cùng jump; camera reveal trước landing, không bob/shimmer; solid không Drop, giữ phím không chain sàn. Exact forces/timing/camera constants PROBE.
- **Điều kiện hoàn thành:** semantic invariants + physics logs + manual feel/camera/pixel review ở tốc độ chơi bình thường; numerical invariants không thay kiểm cảm giác/online G-L/G-N.
- **Rollback risk:** geometry phụ thuộc hai envelopes; version room trước Q2, không tune mọi map ngầm.

### Slice 3 — Shared ItemGrid/ItemDetails và selection theo context

- **Mục đích:** xây reusable rendering/navigation trước các business handlers.
- **Phụ thuộc:** Slice 1 snapshots/results, Pha R font/scale/UI kit; chưa cần DB.
- **Đặc tả cần có:** stable entry ID, snapshot revision, formatted display data, allowed actions/reasons; widget Grid/Slot/Details/formatter và controllers theo context.
- **Phần triển khai tối thiểu:** Bag và một Storage/picker fixture dùng chung widgets; 60 slots scroll/page responsive, chưa khóa pixel/columns.
- **Lifecycle:** reset callback/view state theo session; layout theo UI owner.
- **Server:** snapshots/reasons dựa canonical state; client prevalidation không trusted; UI callback không mutation trực tiếp.
- **Client:** keyboard/mouse chung command router; selection stableID; merged source map tới survivor, deleted entry clear có cue; quantity Split/Sort-Merge/Discardconfirm+disabled reasons; pending/empty/unsellable details, modal consume opening input.
- **Lưu dữ liệu:** selection/viewport/breadcrumb không DB; chỉ đọc committed snapshot.
- **Dev Mode:** tên tiếng Việt dài, full/empty bag, gear bound/mixed equipment, slow/fail result fixtures.
- **Kiểm logic:** quantity/rarity/+n/binding formatters; entry bị xóa không gửi stale command.
- **Kiểm tích hợp:** cùng action qua keyboard/mouse; focus/breadcrumb/modal capture; selected entry vẫn trong viewport sau snapshot.
- **Kiểm nhiều người:** G-N cập nhật khi view mở không gửi old instance/pending double command; mỗi client có UI state riêng.
- **Kiểm bằng người chơi:** tìm món, đọc detail, action/back ở 60 ô dễ dùng; tooltip exact quantity/font Việt/reason rõ. Automation không chứng minh usability.
- **Điều kiện hoàn thành:** Bag và Storage/picker dùng chung widgets với controllers riêng, không branch Shop business logic trong view.
- **Rollback risk:** version viewmodel; rollback UI không khôi phục mutation state.

### Slice 4 — Shop Buy/Sell local end-to-end

- **Mục đích:** nối currency/bag qua đúng vendor để kiểm transaction boundary.
- **Phụ thuộc:** Slice 1+3; catalog/service/binding review.
- **Đặc tả cần có:** NPC catalog revision/entry/quantity/cost preview, Sell instance+quantity; Buy/Sell handlers riêng dùng planner/receipt seam.
- **Phần triển khai tối thiểu:** một NPC room với tabs Buy/Sell trên, grid trái/details phải; Buy catalog riêng, Sell toàn bag và disabled reasons.
- **Dữ liệu cũ và bản thử:** giữ giá/effects; chuyển utility Hồi Sinh/Tẩy Mạch sang Mộc theo owner, Yên chỉ Food/HP/MP, Bách GeneralSell/gear/stone. Không thêm Crafting/off-class sales; version catalog/service refs. Q4 fixture mapping đúng sample binding, không cho bán mọi item Q4.
- **Server:** catalog/vendor/alive/range/map/class/quantity/Gold/capacity checks; bound/equipped fail, sample Q4 exact instance/step; currency+bag+qualifying event một plan atomic.
- **Client:** quantity picker/pending/result, giữ view sau Buy/Sell; không auto-sort, không bắt filter SellableOnly.
- **Lưu dữ liệu:** RAM receipt ở Local; G-D commit bag+Gold+ItemSold progress/receipt cùng transaction, success sau ACK; client price không trusted.
- **Dev Mode:** thiếu Vàng/full bag/bound/price change/stale revision/commit delay fixtures, chỉ test profile.
- **Kiểm logic:** cost overflow, quantity bounds, compatible buy khi full, noncatalog/off-class/equipped/bound/wrong-step sample rejects.
- **Kiểm tích hợp:** Buy→Bag→Sell đúng quantity/Gold; ItemSold chỉ sau commit; duplicate/lost ACK/definite reject; rerun với backend G-D.
- **Kiểm nhiều người:** G-N hai wallets độc lập/wrong sender; G-D Sell/Use cùng stack chỉ một thắng; không global stock mới.
- **Kiểm bằng người chơi:** keyboard/mouse NPC→Buy/Sell/back; total/reasons rõ, tìm được Q4 sample không cần Sort.
- **Điều kiện hoàn thành:** local demo và logs nhất quán; local done khác durable done.
- **Rollback risk:** price/definition revisions làm request cũ invalid; rollback UI không được hoàn tiền từ snapshot cũ.

### Slice 5 — Regular ground loot foundation

- **Mục đích:** chứng minh shared pile/claim trước personal rights, đo model0..1 regular outcome, Gold/EXPbudget riêng.
- **Phụ thuộc:** Slice1/receiver/valid-ground physics và Slice3 selection widgets; **C0 pass trước actual combat death→loot/quest credit**. Synthetic committed-death fixture có thể kiểm planner sớm, không pass combat.
- **Đặc tả cần có:** death/life IDs, immutable owner/contribution/level snapshot, original deadlines, weighted one-result payload Normal/Linh (weightsTUNABLE), valid-ground resolver, claim command/revision.
- **Phần triển khai tối thiểu:** một normal mob death→pile→pickup demo; chưa toàn Boss content.
- **Identity:** ACL theo recipient/binding; fixtures hỗ trợ N recipients, reset expired pile không reroll.
- **Server:** valid snap/offset/bounds; giữ Normal/Linh 8/20/60, Boss 12/30/90 và top-damage/level/no-fallback; validate alive/range/map/ACL/deadline/whole capacity.
- **Client:** icon/prompt/selection và retirement sau claim commit; loot ActiveFocus thay combat selection; exact item/gen Pickup only, no samepress fallback.
- **Lưu dữ liệu:** G-D atomic death N rewards+pile+receipt và claim+bag+receipt; restore UTC deadline. A15 timestamp/cap release cần spike trước durable acceptance.
- **Dev Mode:** drop trên ledge/trong solid/Ong ở cao, windows owned/contributor/FFA, expired pile và delayed death ACK.
- **Kiểm logic:** threshold/window edges/level snapshot, capacity/ownership/generation, không fixed array 2 người.
- **Kiểm tích hợp:** kill→roll một lần→reachable ground→commit pickup; late ACK/replay, không respawn trước finalize; claim giữ identity.
- **Kiểm nhiều người:** ≥2 clients tranh một pile chỉ một winner; outsider theo window, khác MapId, visibility không bypass ACL.
- **Kiểm bằng người chơi:** icon/pile reachable, không trong tường; footprint/keyboard selection đọc được cùng personal placeholder.
- **Điều kiện hoàn thành:** parity regular rules và demo nhỏ; network/durability chỉ nghiệm thu tại gate tương ứng.
- **Rollback risk:** clocks OPEN không thể đóng bằng visual demo; giữ versioned rolled payload, không reroll khi rollback.

### Slice 6 — Personal quest entitlement và bounded recovery

- **Mục đích:** local placed/mob fixtures mở Q2/Q4 và collection; không cần full Q8 trước.
- **Phụ thuộc:** Slice 1+5; per-Quest state/schema review G-B. Sau local, chạy Dedicated G-N rồi Spring G-D.
- **Đặc tả cần có:** bounded entitlement/epoch/source outcome success+failure/sourceMap/item payload/binding/staged grant/claim receipt; representation generation và TTL tách quyền nhận.
- **Phần triển khai tối thiểu:** một placed source và một mob collection fixture theo [phương án A](../02-technical/online-and-persistence.md#personal-quest-recovery); owner tới ground tự nhặt.
- **Identity:** version ItemIds/binding; fixture không tự thành picked up; quyền Pending và retries không reroll reward.
- **Server:** đúng active objective group + MobIdentity/special predicate + threshold → one RNG outcome/eligible death/recipient/objective; success mới tạo quyền bounded, failure cũng persist; SpawnGroup/sourceMap là provenance/recovery, không standard kill whitelist; expose sau death commit. Pickup owner/lease/generation/map/range/alive/capacity; add+claim atomic; re-offer Pending tại valid sourceMap anchor.
- **Client:** owner-only visual và pickup intent; tracker pending/full-bag reason, không client grant/security bằng hide.
- **Lưu dữ liệu:** local fault fixture rồi PR adapter G-D riêng: transaction source/death→RNG outcome+entitlement và transaction claim→bag. Versioned progress payload/relation còn OPEN, spike chốt atomicity/queries/lease.
- **Dev Mode:** FillBag60, ExpireRepresentation, InspectEntitlement, duplicate/old-generation/ACK loss; DropTransport/Restart chỉ khi test infrastructure có thật.
- **Kiểm logic:** bag+pending bounds/RNG fail-success dedup/Q4 tutorialordinal/wrong step/owner/binding, double claim/capacity reject; TTL không xóa quyền; completed không respawn item.
- **Kiểm tích hợp:** full bag→TTL→dọn→re-offer→pickup; death/map/new session; crash trước/sau source/claim commit với DB ở G-D, không dùng RAM để chứng minh.
- **Kiểm nhiều người:** N eligible có rights độc lập; outsider không read/claim; threshold 20% giới hạn tối đa 5 recipients/normal life; một claim/owner, stale lease/rejoin.
- **Kiểm bằng người chơi:** lấy lại ở sourceMap rõ, không giết lại/NPC mới; regular/personal icons riêng và clickable/keyboard reachable, không auto-add vào bag.
- **Điều kiện hoàn thành:** demo local, G-N ACL và G-D failure logs; chỉ durable done khi cả gate thực sự đạt.
- **Rollback risk:** binding revision phải giữ Pending rights/receipts hoặc quarantine test import; không downgrade sang virtual âm thầm.

### Slice 7 — Inventory-derived objectives và atomic turn-in

- **Mục đích:** nối collection possession vào quest, dùng fixture trước Q2; actual Q8/Q10/Q11 ở G-C.
- **Phụ thuộc:** Slice1+6, C0 cho real MobKilled và typed full QuestDefinition review G-B (đủ stable counts/RNG/staged bindings/restoration OPEN/special predicates, Q9 parallel).
- **Đặc tả cần có:** per-Quest state/groups, ItemRequirement(binding/identity/quantity/consumeAction); action receipts/Q4 tutorial ordinal/RNG outcomes/placed flags riêng, không collectionCounter authority thứ hai.
- **Phần triển khai tối thiểu:** một objective→bag→net-capacity turn-in demo; full 12 definition validation không có nghĩa một mega-PR chạy tất cả content.
- **Identity:** giữ QuestIds/counts/thresholds/rewards từ owner; Q9 parallel state không bị một currentQuestId ghi đè.
- **Server:** evaluate committed bag; death snapshot pin active group trước progress, không future-step credit; single-axis Kill hoặc CollectRNG cùng nguồn; Q8 Collect→Linh; Q10 Collect; Q11 material→Lâm→Bách/gate/grant→ba placements trên nhiều maps (OPEN), consume từng fragment+placed flag atomic; Q4 ItemSold history khác possession; Ready revalidate/resolve đúng NPC.
- **Client:** tracker phân biệt pending/ground/owned/action count; TurnIn pending/missing-item/capacity reasons; internal IDs chỉ debug.
- **Lưu dữ liệu:** consume+reward+Completed+unlocks+entitlement cleanup+receipt atomic; local reject fixture rồi DB fault thật G-D, matched definition revisions.
- **Dev Mode:** SetQuestGroup, GrantBoundItem, RemoveItem, FillNetCapacity, FailTurnIn, InspectReceipt; reset epoch invalidates stale claims.
- **Kiểm logic:** entitlement không là possession; wrong quest/mảnh; rights đủ nhưng chưa item không hoàn; Q4 sold vẫn hoàn; không duplicate collection authority.
- **Kiểm tích hợp:** full bag consume tạo một slot rồi reward fit; reward cần hai slots reject toàn consume; lost ACK hoàn/thưởng một lần; Q11 placement consume+flag durable; gate đọc flags/approved endpoint, không possession ba mảnh; staged grant không duplicate.
- **Kiểm nhiều người:** cofarm vẫn riêng quest state; Pickup/TurnIn serialize revisions; Talk không share; G-D transaction faults thật.
- **Kiểm bằng người chơi:** item thấy trong bag, không Sell/mất khi chết; turn-in thiếu item có reason, Q4 sample vẫn Sell đúng policy.
- **Điều kiện hoàn thành:** fixture end-to-end và full definition validation; Q2 content đã duyệt nhưng binding/geometry phải kiểm; Q11 graph chưa duyệt không author production bằng fixture; Q8+ nghiệm thu G-C/G-T.
- **Rollback risk:** revision migration cao; rollback view không được xóa committed rights/history.

### Slice 8 — Q2 journey và Q6/NPC contextual route

- **Mục đích:** gameplay/content dựa trên physics, UI và recovery đã kiểm; mỗi quest là PR nhỏ.
- **Phụ thuộc:** Slice 2+3+6+7; [Q2 item/source/route](../01-design/quests-and-narrative.md#q2-journey) đã duyệt, cần binding/blockout validation. Q6 both-talk và non-blocking MP onboarding đã duyệt, không hỏi lại.
- **Đặc tả cần có:** Q2 Vải Bọc Chuôi (`item_q2_grip_wrap`) tại `HV_Q2_SupplyRack` → personal ground/pickup → Lâm Bá consume; Q6 two NpcTalked receipts/resolved mentor và contextual data table. MP tutorial Armed/Completed thuộc onboarding riêng, không Used objective blocking Q6; hint thiếu MP thật và accepted MP use theo owner.
- **Phần triển khai tối thiểu:** Q2 route và Q6 admission nối riêng vào fresh journey, không rewrite mọi NPC cùng lúc.
- **Identity:** stable anchors/QuestIds/MapIds; Q6 MP onboarding flags tách quest group, chỉ successful consume receipt hoàn thành; G-L Kiếm không thay final Cung acceptance.
- **Server:** Q2 một placed entitlement, pickup thật/atomic consume, không credit từ Jump/Drop presses. Q6 both-talk→manual unequip→class/grant/mentor/Arm commit; S1 core progress và reserved supply một lần, turn-in không đợi MP use. Accepted MP use Complete onboarding, không trust selected mentor ID/off-class manual.
- **Client:** tracker mục đích/đường về; PrimaryAction NPC mởrootcontext, Talkoption explicit/noopeningcredit/modalconsume; service/context rõ, unselected mentor vẫn Talk và biết class sau Q6; không auto-face/relation meter.
- **Lưu dữ liệu:** discovery/class/mentor/learn/Armed receipts durable G-D; Potion consume+onboarding Completed chung ordered command/receipt, pending reconciliation theo POT-01; ambient readonly. Q2 epoch/claim/turn-in dùng flow chung; flags sống qua Q6 completion/map/death/reload, không regrant.
- **Dev Mode:** FreshQ2/full bag placed item, Q6 one/both talked, Sword/Bow selected/unselected, late class/reserved MP; preset không thay fresh G-L video.
- **Kiểm logic:** chọn class trước both-talk fail, duplicate Talk không thêm resource; Q2 presses không credit; wrong-NPC/replay reject; context selectors.
- **Kiểm tích hợp:** fresh Q1–Q6 Sword bằng Rigidbody/menu commands; Q2 fall/fullbag/TTL/return consume; Q6 learn/cast/turn-in khi onboarding chưa Complete, Food refill/full-MP reject, thiếu MP tự nhiên về sau→accepted consume/Complete/replay; unselected Talk. Cung fixture rồi full route G-C; DB crash/reload ở G-D.
- **Kiểm nhiều người:** một placed source tạo rights độc lập; class choice không share, NPC response đúng từng class; reconnect discovery/claim.
- **Kiểm bằng người chơi:** journey có lý do, không precision platformer; 2–4 jumps là geometry proposal, Drop optional; hai mentor dễ tìm/ngang hàng, không off-class sale.
- **Điều kiện hoàn thành:** approved Q2 definition + fresh G-L logs/video và keyboard/mouse usability; full Cung route G-C/G-T.
- **Rollback risk:** content revision giữ completed Q2/correct mentor receipts; không buộc chọn lại class.

### Slice 9 — Two-facing modular presentation integration

- **Mục đích:** đưa art probe đã làm sớm vào production rig, rồi mới mở rộng families.
- **Phụ thuộc:** Pha R minimal KiếmS2 A/B và CungS2 ngang ưu tiên, Slice2 movement/shared rig + **C0 actual target/result contract trước full VFX**; G-N và A01/A02/A12 trước nhân families.
- **Đặc tả cần có:** Left/Right, Idle3/4, shared clock/timeline samples→PoseKeys→Visual Set lookup theo [Art terminology](../03-art/art-and-visual-production.md#character-art-terminology), sockets/carry; Right default/immutable action facing/life; SkillPresentationProfile main/impact/status/SuppressDefaultMainWeaponVfx/local-remote LOD theo Art, không per-skill system mới.
- **Phần triển khai tối thiểu:** tích hợp Master Pose Schema với Head, Body và Weapon Visual Sets; thử Võ Phục ↔ Hắc Giáp và dùng các fixture nhỏ đã qua [Art probe](../03-art/art-and-visual-production.md#first-art-probe); Kiếm/Cung cùng pose system, không full catalog.
- **Presentation contract:** hướng raster/pose-offset và canvas/PPU theo Art đã duyệt; tám states/26 Logical Timeline Samples giữ nguyên. 30 pose NSO là reference authoring, A01 sample→PoseKey/raster mapping cần Unity probe. Giữ asset IDs và chỉ đổi mapping đã kiểm.
- **Server:** expose authoritative action/facing/terminal phase theo presentation spike; không gameplay damage/AnimationEvent/facing DB mới.
- **Client:** Idle giữ hướng, Run side hơn, Jump/Fall riêng 2+2, swing/draw full-body; Back/Hand một representation, player pop/fall/shadow hide parts; NPC authored độc lập.
- **Lưu dữ liệu:** dùng existing gear/class/terminal/checkpoint contracts; lost session Right baseline khi chưa saved-facing requirement.
- **Dev Mode:** Left/Right stop, air/opposite action, swap/unequip/S2, duplicate death/late viewer/revive/life reset, fixture labels rõ.
- **Kiểm logic:** phase/facing/carry dedup/life-reset/pose mapping invariants; không test chỉ mirror PNG implementation.
- **Kiểm tích hợp:** Unity import/pivot/socket/timing/Visual Set/Pose Fragment mix và visual revision; late/stale shadow đúng, Hit không restart clock; sprite không là damage collision.
- **Kiểm nhiều người:** remote clients, old-life action/late join/MapId/dead focus HP updates; PNG local không chứng minh network truth.
- **Kiểm bằng người chơi:** Idle 3/4/action side dễ đọc; đầu, bộ thân, tay nắm và vũ khí khớp hai hướng, không chỉ xoay weapon; camera/font ở scale thật.
- **Điều kiện hoàn thành:** [modular acceptance](playtest-and-balance.md#modular-character-acceptance) và minimal Kiếm/Cung evidence, manifest, effort hours/% usable; A01 mapping/reuse trong 26 Logical Timeline Samples được kiểm, không fake asset PASS; physics/mob death giữ.
- **Rollback risk:** presentation revision reset callbacks cũ, không rollback Inventory/class.

<a id="first-coding-slice"></a>

<a id="một-coding-slice-nên-làm-đầu-tiên"></a>

## Việc lập trình đầu tiên

**Chọn Slice 1: production Inventory domain nhỏ + RAM command/receipt seam, 60 slots và compatible stack.** Nó mở net capacity/quantity/ownership/revision cho Shop/Pickup/TurnIn và test full bag độc lập, chưa cần chốt Q11 graph/schema/26-sample→PoseKey/raster mapping. G-B boundary review cùng Pha R prerequisites đi trước; deliverable đầu là harness chạy Add/Merge/Reject/Replay với logs/invariants và label RAM fixture.

Two-Stage Jump / Drop tiếp theo trước Q2 authoring; C0 sau movement/base review và trước Slice5–7 actual kills hoặc full VFX. Không để Inventory slice thành chốt ngầm combat bounds. Không gộp UI/DB/quests/network trong PR đầu.

<a id="map-info-work-package"></a>

<a id="map-info-work-package--revised-ux-scope--plan-chưa-code"></a>

## Kế hoạch thông tin map và giao diện hành trang

Gắn **Slice5 + Slice8** và PhaC/world integration, không slice/network framework mới: Slice5 có server population observer gắn SpawnManager/newlife/terminaldeath/despawn/natural cap; session-map snapshot+revision/delta/reconcile nối G-N; Slice8/HUD reuse small panel/unknown/loading state.

Dependencies: C0 input/focus cho hunting UX, world lifecycle/due ordering, map/session generation replication; widget có thể fixture sớm nhưng fixture không pass authoritative count. G-D không persist client counts. DoD MI01/MI02 spawn/death/despawn/reconnect/mapchange/outoforder, no coordinates; giữ dependencies và DoD của các slice liên quan.

Split/Sort-Merge/Discard planners trong Slice1, player UX Slice3, quantities Slice4 là **CURRENT DIRECTION planned integration**, chưa implementation. Exact canDiscard ordinary defaults và P0/P1 shipment priority **OPEN scope confirmation**, không vague “SortP1” rồi bỏ acceptance.

Engineering recommendation kiểm invariants sớm/UX cùng inventory slice để không retrofit receipts; trade-off tăng Slice3 scope, không cắt baseline60/40 hoặc deviate task đầu Inventory domain. MapInfo cũng cần population integration thật, không chỉ Art budget. Q11 exact graph chờ user lock các OPEN ở Quest; không production content author bằng placeholder.

[Acceptance revision](playtest-and-balance.md#primary-action-acceptance) và [lootEV](playtest-and-balance.md#loot-model-transition) không runtime pass; drop weights/rates/quest pacing tune sau evidence. Natural Q8 không reservation task/retry queue, old source/test names trong Actualreference chỉ frozen archaeology.

**Sân quái Majo2026-11-12:** [NSO135 riêng](character-bamboo-probe.md#majo-combat-probe) cho đúng bốn bãi Sói1/2/3/4, thêm một đạo tặc80% tại trúc và một đạo tặc riêng trên sàn treo Majo để soi bounds/recoil/Return; nước hai frame và chân cột đã được sửa trong probe; DEV hoặc cổng trái trúc↔cổng phải Majo có loading, arrival đứng trên nền. Sửa bind đầu Hit/P21 và bỏ kiếm lạc; pose chết hold nhấp nháy tạm chờ art bóng đen. Vẫn local fixture, chưa online/respawn persistence hoặc nghiệm thu feel.

**Sân combat2026-11-30:** [Combat Arena](combat-arena-probe.md) là map demo duy nhất:17 slot gồm normal1–4, Bù Nhìn3+2, một Linh Biến DEV forceLv8+ và một Boss141 cố định;7 NPC idle tăng15%.203/218 là normal như222; bảng chỉ đổi normal, không đổi Boss/Dummy. Có cấp quái/curve stat, chọn phái/cấp và sáu skill qua session clock/MP/CD/action lock, không dùng CD rehearsal làm luật game. Đây là fixture để chủ dự án test feel; chưa hoàn thành hệ production, quest/NPC interaction, bộ chiêu Boss hoặc gate online. Kết quả và giới hạn đo ở [hướng dẫn sân](combat-arena-probe.md).

Bổ sung cùng ngày: icon skill tự chọn phái trong DEV, MP vô hạn vẫn giữCD/lock, Bỏng/Đóng Băng density3 và tia lan vẽ code theo NSO, local target/idle được kiểm hồi quy. Bằng chứng51/51 và số đo Editor của layout hiện hành do hướng dẫn sân ở trên sở hữu; chưa thay thế kiểm standalone/online.

Revision sân2026-11-30 tiếp theo: Kiếm dùng C2 để test lan từ mép cụm; status roll trên secondary; tăng chance Freeze theo Combat owner; Cung S2/S3 bắn trên không; tự đánh opt-in tại chỗ/tiếp cận; Bù Nhìn dùng motion chết normal. Điểm tới bãi sát cụm, dân số/spawn giữ. Bằng chứng hiện hành và giới hạn ở [Combat Arena](combat-arena-probe.md); chưa đóng gate online.

Arena hiện có 32 slot, 126u và 15 điểm thử. Khu 058 có các mặt đứng chồng tầng và hai thác đổ vào rãnh nông có bãi quái. Hai bờ đất bằng mặt cầu. Rãnh nông bên dưới có đáy cùng tông và điểm thử riêng. Ba sàn treo lệch mép ở bờ đông treo dây từ phía trên. Đích tự chọn có thể chuyển khi đích cũ ra khỏi vùng tìm, còn ghim tay giữ trong 12u. Bỏ phím ↓ xuyên sàn. Nhà dùng cột gỗ cùng tông và đèn tròn, viền đá chỉ hiện ở Toàn cảnh map. Một tùy chọn debug tầm Kiếm/Cung, CungS2 một tên rồi lan, Kiếm và Cung thử cùng một vùng lan ưu tiên ngang. Cung nối tia từ điểm chạm. Cung lên/xuống đối xứng, KiếmS3 cận chiến. 134 tuần tra theo tick nguồn và giữ đường bay khi trúng đòn. Sửa alphaBỏng theoatlas, CungS2 targetVFX, actionmovement/facing vàboundedapproach; DEVCD nhanh riêng để test, khôngđổi balancecanonical. Chưa cóproduction combat/network; evidencehiệnhành xem [sânArena](combat-arena-probe.md).
