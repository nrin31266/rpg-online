# Huyền Lộ — Hướng dẫn đọc tài liệu

Bắt đầu từ [tổng quan game](01-design/game-design.md) để hiểu trò chơi, hoặc [cài đặt dự án](00-development/setup.md) để làm việc. [Kế hoạch triển khai](04-production/roadmap.md) ghi hiện trạng và bước tiếp theo; tài liệu thiết kế mô tả game đích, không chứng minh tính năng đã chạy.

<a id="documentation-map"></a>

## Tìm đúng tài liệu

| Bạn cần biết | Tài liệu |
| --- | --- |
| Bối cảnh, trải nghiệm, phạm vi và ba chương | [Tổng quan thiết kế](01-design/game-design.md) |
| Thuộc tính, Kiếm/Cung, kỹ năng và luật chiến đấu | [Nhân vật và chiến đấu](01-design/combat-and-character.md) |
| Các vùng chơi, quái, Linh Biến và Boss | [Thế giới và quái](01-design/world-and-content.md) |
| NPC, hội thoại, Q1–Q12 và phần thưởng | [Nhiệm vụ và cốt truyện](01-design/quests-and-narrative.md) |
| Trang bị, đồ dùng, mua bán, đồ rơi và tiền tệ | [Trang bị và kinh tế](01-design/items-and-economy.md) |
| Cách triển khai gameplay, vật lý, input và UI trong Unity | [Gameplay Runtime — tiếng Anh](02-technical/gameplay-runtime.md) |
| Đăng nhập, mạng, lưu dữ liệu và khôi phục phiên | [Online & Persistence — tiếng Anh](02-technical/online-and-persistence.md) |
| Nghiên cứu tilemap NSO, mặt đứng chồng tầng và nước | [Địa hình nhiều lớp của NSO](04-production/nso-layered-map-research.md) |
| Mẫu gameplay chuẩn Unity (`Assets/Gameplay/`, điều khiển, chiến đấu, VFX, hiệu năng) | [Mẫu gameplay chuẩn Unity](04-production/gameplay-template.md) |
| Phong cách, nhân vật, animation, cảnh quan và giao diện | [Mỹ thuật và sản xuất hình ảnh](03-art/art-and-visual-production.md) |
| Bộ NPC/item/UI đã chốt, icon có tên/mã và skill đã chọn | [Art ngoài map](../art/non-map/README.md) |
| Việc đang làm, thứ tự triển khai, điều kiện chuyển bước | [Kế hoạch triển khai](04-production/roadmap.md) |
| Bàn giao kỹ thuật & lộ trình 10 PR triển khai Online MVP | [Bàn giao & Lộ trình 10 PR Online](04-production/online-handoff-and-backlog.md) |
| Ca kiểm, số liệu cân bằng và bằng chứng nghiệm thu | [Kiểm thử và cân bằng](04-production/playtest-and-balance.md) |
| Build Client, GitHub Releases, Azure, DBeaver qua SSH và kiểm tra demo | [Triển khai và phát hành](00-development/deploy-and-release.md) · [Đo thời gian và cache GameCI](00-development/gameci-baseline.md) |
| Cài phần mềm, clone repo và kết nối công cụ | [Setup](00-development/setup.md) |
| Nhận việc, sửa, kiểm và bàn giao | [Quy trình phát triển](00-development/workflow.md) |
| Công cụ vẽ, nguồn asset, xuất/import và PixelLab | [Công cụ và asset](00-development/tooling-and-assets.md) |

## Ngôn ngữ và cách viết

Tài liệu thiết kế, mỹ thuật và hướng dẫn nhóm dùng tiếng Việt. Hai đặc tả kỹ thuật, `AGENTS.md` và danh mục skills dùng tiếng Anh. Tên hiển thị, ID và số liệu phải được giữ đúng khi biên tập.

Phần đầu mỗi tài liệu giải thích mục đích và việc người chơi làm. Luật ảnh hưởng trải nghiệm — điều kiện, thứ tự bắt buộc, chỉ số và phần thưởng — cần nói rõ. Chi tiết dữ liệu và xử lý lỗi nằm ở phần triển khai; ca kiểm và kết quả nằm ở Playtest. Không chèn tên biến hoặc lịch sử phê duyệt vào câu mô tả nhiệm vụ.

Nội dung đã chọn không tự khóa kích thước, tọa độ hay cách dựng cảnh. Bảng dùng để so sánh; quy trình dùng các bước; đoạn văn dài được chia theo ý. Một luật được viết đầy đủ ở một nơi, các tài liệu khác dẫn tới nơi đó.

<a id="authority"></a>

## Tài liệu nào quyết định điều gì?

- **Thiết kế:** trò chơi vận hành thế nào và người chơi được làm gì.
- **Kỹ thuật:** cách triển khai các luật đó trong Unity, mạng và lưu trữ.
- **Mỹ thuật:** hình ảnh, tư thế, hiệu ứng và cách sản xuất asset.
- **Kế hoạch triển khai:** thứ tự làm, phạm vi từng giai đoạn và điều kiện chuyển bước.
- **Playtest:** cách kiểm, kết quả đo và phần chưa có bằng chứng.

Nếu kết quả kiểm khác thiết kế, ghi nhận vấn đề để quyết định ở tài liệu phụ trách; không tự sửa luật cho khớp bản thử. Ảnh tham khảo, mô phỏng hoặc bản dựng thử chưa phải nghiệm thu game.

| Nhãn | Cách hiểu |
| --- | --- |
| LOCKED / APPROVED | Quyết định đã duyệt |
| STRONG DIRECTION | Hướng đã rõ, cách làm còn cần kiểm |
| BASELINE / TUNABLE | Mốc thử, có thể hiệu chỉnh sau khi đo |
| OPEN | Chưa chốt |
| PROPOSAL | Đề xuất, chưa là yêu cầu bắt buộc |
| P0 / P1 / P2 | Phạm vi ưu tiên, không phải trạng thái hoàn thành |

Tài liệu hiện đủ làm đầu vào cho các phần triển khai nhỏ. Những quyết định còn mở và điều kiện nghiệm thu xem [Kế hoạch triển khai](04-production/roadmap.md#docs-phase-readiness).

<a id="reading-by-role"></a>

## Đọc theo công việc

| Vai trò | Thứ tự phù hợp |
| --- | --- |
| Lập trình gameplay | Thiết kế phần đang làm → Gameplay Runtime → ca kiểm liên quan |
| Backend/mạng | Gameplay Runtime → Online & Persistence → luật thiết kế và ca tích hợp |
| Thiết kế màn chơi | Thế giới → Nhiệm vụ → Mỹ thuật |
| Artist | Chuẩn mỹ thuật → phần nhân vật/quái/cảnh quan đang làm → luật ảnh hưởng hình ảnh |
| QA | Roadmap → ca kiểm → tài liệu thiết kế/kỹ thuật của ca đó |

<a id="coding-agent-reading-protocol"></a>

## Quy trình tra cứu cho coding agent

1. Theo [AGENTS](../AGENTS.md) để chọn phạm vi; việc nhỏ chỉ đọc file liên quan.
2. Tìm tài liệu phụ trách luật cần sửa. Khi viết code, đọc thêm đặc tả kỹ thuật và nơi sử dụng luật đó.
3. Đọc ca kiểm tương ứng; việc hình ảnh cần thêm chuẩn Art và pipeline asset.
4. Giữ nguyên trạng thái OPEN/TUNABLE/PROPOSAL. Mâu thuẫn chưa giải quyết phải được nêu rõ, không tự đặt luật mới.
5. Mỗi thay đổi cập nhật nơi định nghĩa chính và các chỗ tham chiếu bị ảnh hưởng.

<a id="quick-routing"></a>

## Tra nhanh theo vấn đề

| Cần tra | Owner |
| --- | --- |
| Architecture/authority/Local → Dedicated | [Runtime architecture](02-technical/gameplay-runtime.md#runtime), [discipline](02-technical/gameplay-runtime.md#architecture-discipline) |
| Code responsibilities / reuse / failure boundaries | [Runtime matrix](02-technical/gameplay-runtime.md#responsibility-matrix) |
| Tên map/quái, tên trang bị/đồ dùng | [World names](01-design/world-and-content.md#world-names), [Items catalog](01-design/items-and-economy.md#gear-economy) |
| PrimaryAction / universal ActiveFocus / NPC menu | [Runtime](02-technical/gameplay-runtime.md#active-focus) |
| Quest RNG / physical collection | [Quest](01-design/quests-and-narrative.md#quest-collection) |
| Q11 restoration / level and endpoint OPEN | [Quest](01-design/quests-and-narrative.md#q11-restoration) |
| One regular physical outcome | [Items](01-design/items-and-economy.md#regular-loot-outcome) |
| Inventory Split/Sort-Merge/Discard policy | [Items](01-design/items-and-economy.md#inventory-ux-policy) |
| Map Info population / replication | [World](01-design/world-and-content.md#map-population-info), [Runtime](02-technical/gameplay-runtime.md#map-info-runtime) |
| Skill/MP/CD, combat target/range/pending | [Combat](01-design/combat-and-character.md) |
| Density/Hybrid/Linh/Boss (WHAT) | [World](01-design/world-and-content.md) |
| Return gameplay policy (WHAT) | [World](01-design/world-and-content.md#melee-crowd) |
| Return runtime/state machine (HOW) | [Runtime](02-technical/gameplay-runtime.md#mob-capabilities-regions-and-crowd) |
| Q8 natural hunt/spawn availability (WHAT) | [World](01-design/world-and-content.md#q8-bounded-path) |
| Q8 quest credit (WHAT) | [Quests](01-design/quests-and-narrative.md#q8-credit-review) |
| Natural Linh runtime lifecycle (HOW) | [Runtime](02-technical/gameplay-runtime.md#death-loot-spawning-and-action-timelines) |
| Q8 entitlement/reconnect/durable receipt (HOW) | [Online](02-technical/online-and-persistence.md#persistence) |
| Objectives/NPC/evidence/credit | [Quests](01-design/quests-and-narrative.md) |
| Food/loot/gear/Gold (WHAT) | [Items](01-design/items-and-economy.md) |
| Potion gameplay/resource rule (WHAT) | [Items](01-design/items-and-economy.md#consumables-death) |
| Potion realtime application ordering (HOW) | [Runtime](02-technical/gameplay-runtime.md#potion-ordering) |
| Potion durability/crash/reconnect (HOW) | [Online](02-technical/online-and-persistence.md#potion-durability) |
| Master Pose Schema / Visual Sets / 26 timeline samples / socket / accounting | [Art schema](03-art/art-and-visual-production.md#master-pose), [terminology](03-art/art-and-visual-production.md#character-art-terminology), [runtime integration](02-technical/gameplay-runtime.md#art-contract), [probe acceptance](04-production/playtest-and-balance.md#modular-character-acceptance) |
| Unity map authoring / Client–Dedicated source / validation | [Runtime pipeline](02-technical/gameplay-runtime.md#map-authoring-pipeline), [Art Editor workflow](03-art/art-and-visual-production.md#map-editor-workflow), [round-trip probes](04-production/playtest-and-balance.md#map-mob-vfx-validation) |
| Mob Visual Definition / low-raster art / Asset Roles / Projectile Visual | [Runtime mob binding](02-technical/gameplay-runtime.md#mob-visual-definition), [mob Art](03-art/art-and-visual-production.md#mob-visual), [asset taxonomy](03-art/art-and-visual-production.md#asset-roles), [projectile boundary](02-technical/gameplay-runtime.md#projectile-visual) |
| Early Kiếm/Cung và production readiness | [Kế hoạch triển khai](04-production/roadmap.md), [protocol](04-production/playtest-and-balance.md#early-two-class-probe) |
| Phong cách art đã duyệt / raster pose-offset / tự vẽ và mượn tạm cho demo | [Chuẩn art](03-art/art-and-visual-production.md#approved-art-direction), [canvas/PPU](03-art/art-and-visual-production.md#art-integration), [demo policy](00-development/tooling-and-assets.md#demo-art-policy) |

<a id="glossary"></a>

## Thuật ngữ dùng trong tài liệu

| Thuật ngữ | Nghĩa dùng trong docs |
| --- | --- |
| S1 / S2 / S3 | Ba ô kỹ năng: nhập môn, tiến cảnh và đại chiêu; học chiêu mới vẫn giữ chiêu cũ |
| Primary / Secondary | Mục tiêu chính / mục tiêu phụ của một đòn |
| Cast / Windup / HitMoment / Recovery | Thi triển / lấy đà / thời điểm xét trúng / hồi thế |
| Food / Potion | Thức ăn hồi theo thời gian / bình hồi phục dùng tức thì |
| Target-based / propagation | Chọn mục tiêu theo luật của kỹ năng / cách xác định các mục tiêu bị lan |
| Gate / probe / fixture | Mốc kiểm để chuyển bước / phép thử / tình huống và dữ liệu dựng sẵn để kiểm |
| Sprite / pose / offset / raster | Ảnh nhân vật hoặc mảnh ảnh / tư thế / độ lệch vị trí / hình điểm ảnh |
| Rig / socket / VFX | Bộ khung hoặc quy ước ghép hình / điểm gắn như tay cầm / hiệu ứng hình ảnh |
| Spawn / respawn / despawn | Sinh quái / hồi sinh / loại khỏi thế giới đang chạy |
| Loot / entitlement / receipt | Đồ rơi / quyền nhận đã được cấp / biên nhận để xử lý yêu cầu lặp an toàn |
| Authority | Thành phần có quyền quyết định một loại state/result |
| Master Pose Schema | Contract pose/anchors dữ liệu dùng chung, không sprite; [Art owner](03-art/art-and-visual-production.md#master-pose) |
| Pose Template Sheet | Reference sheet artist dùng khi vẽ theo schema; không runtime body layer |
| Equipment Slot / Visual Channel | Gameplay Weapon/Armor/Ring/Necklace/JadeCharm/SpiritSeal / presentation Head/Body/Weapon; hai loại khái niệm riêng |
| Visual Set / Pose Fragment / Render Slice | Appearance trên channel / representation theo PoseKey / phần trước-sau tùy chọn; [glossary owner](03-art/art-and-visual-production.md#character-art-terminology) |
| Logical Timeline Sample / PoseKey / raster | Mốc timeline / visual pose ID / ảnh pixel; 26 samples LOCKED không khóa số PoseKeys/raster |
| UI icon / character visual | Hai asset roles riêng: biểu diễn item trong UI / fragments ghép actor trong world |
| Snapshot | Bản chụp bất biến của data tại một thời điểm |
| Commit / rollback | Ghi thành công toàn transaction / hoàn tác transaction thất bại |
| Idempotent | Retry cùng ID không tạo effect/reward/consume lần nữa |
| Generation | Phiên/đời dùng để loại callback hoặc write cũ |
| PrimaryAction | Một player-facing action dispatch theo ActiveFocus thành concrete server command |
| ActiveFocus | Một object/type actionable; combat branch có CombatFocus machinery, không double selected marker |
| Quest RNG outcome | Success/failure immutable theo eligible death/recipient/objective/epoch; recovery không reroll |
| Restoration flag | Action history đã commit sau consume đúng fragment, không possession counter |
| CombatFocus | Target quan sát/ý định combat; không tự là một cast |
| Execution range | Tầm có thể thực thi skill tại validation/resolve |
| Retention range | Vùng còn giữ focus; khác tầm thực thi |
| PendingCast | Intent chờ tiếp cận/readiness, chưa là RunningAction |
| SpawnGroup / SpawnSlot | Cụm author độc lập / điểm spawn có identity ổn định |
| HomeRegion / WalkRegion | Vùng gốc của mob / địa hình mob được đi |
| Leash | Giới hạn truy đuổi neo vào home |
| One-way / solid terrain | Sàn cấu trúc có thể xuyên đúng thao tác / khối đặc không xuyên |
| Hitbox / hurtbox | Hình truy vấn đòn / vùng có thể nhận đòn |
| Action lock | Cửa đang chạy action, khác cooldown và độ dài VFX |
| Receipt / ACK | Kết quả durable để retry / xác nhận đã nhận hoặc commit theo contract |
| Entitlement | Quyền nhận item theo event/grant hợp lệ, giữ qua retry; không quest force-spawn |
| Fresh-run | Hành trình từ trạng thái đầu hợp lệ, không dùng preset bỏ bước |

<a id="open-decision-index"></a>

## Các quyết định còn mở

Index chỉ dẫn nơi quyết định; không giữ options hoặc gameplay values.

| ID | Status | Question | Owner | Resolve at |
| --- | --- | --- | --- | --- |
| INPUT-01 | OPEN/TUNABLE feel | Physical keys, shell, envelopes và approach/buffer feel? | [Combat](01-design/combat-and-character.md), [Runtime](02-technical/gameplay-runtime.md#active-focus) | Pha R, G-L/G-N |
| CMB-01 / BAL-01 | TUNABLE | Cadence, class growth/build và gear-lag có hợp lý? | [Combat](01-design/combat-and-character.md) | Early probes, G-C/F |
| BAL-02 / GEAR-01 / LOOT-01 | TUNABLE | Food sustain, gear power và economic sinks? | [Items](01-design/items-and-economy.md) | Playtest/G-C/F |
| MOBAI-01 / SCOPE-01 | OPEN/TUNABLE | Roster ranged đã chốt; range/vertical/LoS, Return và final population authoring? | [World](01-design/world-and-content.md) | PHY-01/G-C/F |
| Q8-01 | CURRENT natural / TUNABLE pacing | Rare identity availability, shared cap và contribution contention? | [World](01-design/world-and-content.md#q8-bounded-path), [Quest](01-design/quests-and-narrative.md#q8-credit-review) | G-C/QUEST-03 |
| QUEST-03 | PLAYTEST | Fresh route, narrative/usability và duration có đạt? | [Quest](01-design/quests-and-narrative.md), [evidence](04-production/playtest-and-balance.md) | G-L/C/T |
| POT-01 | LOCKED realtime / OPEN durability | Accepted Potion survive crash/outage thế nào? | [Online](02-technical/online-and-persistence.md#potion-durability) | G-D/G-T bắt buộc |
| TECH-01 / SAVE-01 | SPIKE | Auth/lease/checkpoint/reconnect/recovery có nhất quán? | [Online](02-technical/online-and-persistence.md) | G-D |
| A01 / A02 / A17 | APPROVED raster pose-offset / OPEN integration | Mapping trong 26 Logical Timeline Samples, Unity adapter và công thực theo phong cách đã duyệt? | [Art](03-art/art-and-visual-production.md#art-open-decisions) | Early probes/P15 |
| A03 | BASELINE | Stat-only visual binding? | [Items](01-design/items-and-economy.md#a03) | Gear/UI integration |
| A04 / A08 / A09 / A12 / A16 | OPEN visual details | Motif/corpse/kit/camera/Boss pose? | [Art](03-art/art-and-visual-production.md#art-open-decisions) | Pha R/P01–P15 |
| A05 / A06 / A14 | OPEN/TUNABLE details | Ranged timing, role và air policy? | [Combat](01-design/combat-and-character.md#a05) | Pha R/G-C |
| A07 / A10 | OPEN details | Dummy/content/LoS/Return authoring? | [World](01-design/world-and-content.md#a07) | PHY-01/G-C |
| A11 | OPEN presentation | Cosmetic anticipation/schema? | [Runtime](02-technical/gameplay-runtime.md#a11) | G-N |
| A13 / A15 | OPEN details | Select preview và terminal/persistence ordering? | [Online](02-technical/online-and-persistence.md#a13) | G-D/P12 |
| FOCUS-02 | OPEN | Auto non-combat sticky/priority và dead new acquisition? | [Runtime](02-technical/gameplay-runtime.md#active-focus) | C0/G-L/N |
| QUEST-RNG | TUNABLE / OPEN | Collection quantities/rates và natural-hunt pacing? | [Quest](01-design/quests-and-narrative.md#quest-collection), [Q8 probe](04-production/playtest-and-balance.md#q8-01--natural-hunt--contribution--population-chưa-chạy) | QUEST-03/G-C/T |
| Q11 | CURRENT direction / NEEDS USER LOCK | Start/gate, material/consume, level, maps/positions/order, endpoint/final gate action? | [Quest](01-design/quests-and-narrative.md#q11-restoration) | G-B/content review trước authoring |
| LOOT-02 | TUNABLE / OPEN | One-outcome weights/income và Linh Gold rounding? | [Items](01-design/items-and-economy.md#regular-loot-outcome), [EV](04-production/playtest-and-balance.md#loot-model-transition) | G-C/F |
| INV-UX | RESOLVED (Template implemented) | Đã chốt & cài đặt `SortAndMerge` hai bước chuẩn NSO, `Tách ô` và `Hủy bỏ` (chặn quest-bound/manual, xác nhận Hiếm/Quý hiếm hoặc ≥ +1); khóa trang bị mở rộng giữ ở P1. | [Items](01-design/items-and-economy.md#inventory-ux-policy), [Kế hoạch triển khai](04-production/roadmap.md#map-info-work-package) | Đã chốt trên `Assets/Gameplay/` |
| TRAVEL-01 | P1 / tạm chốt dùng không giới hạn trong hạn | Giá/thời lượng/mốc bắt đầu hạn, UI chọn đích và điều kiện dùng khi giao chiến? | [Items](01-design/items-and-economy.md#timed-fast-travel), [World](01-design/world-and-content.md#fast-travel) | Trước triển khai P1; [ca kiểm](04-production/playtest-and-balance.md#travel-01--na-di-phù-p1--chưa-chạy) chưa chạy |
| MAP-INFO | CURRENT direction / ENGINEERING recommendation / OPEN visual | Count encoding/lifecycle/replication và labels/layout? | [World](01-design/world-and-content.md#map-population-info), [Runtime](02-technical/gameplay-runtime.md#map-info-runtime), [Art](03-art/art-and-visual-production.md#activefocus--map-info--inventory-visual-sync--current-direction) | Slice5/8/G-N |
| RNG-DURABILITY | OPEN engineering spike | Schema/retention/TTL, pre-handoff crash và staged batch delivery? | [Online](02-technical/online-and-persistence.md#identity-death-receipts) | G-D |

**Đã duyệt 2026-10-11:** [Q2 Vải Bọc Chuôi journey](01-design/quests-and-narrative.md#q2-journey) là canonical content; [Q6 MP Potion onboarding](01-design/quests-and-narrative.md#mp-potion-onboarding) không chặn quest completion/map unlock. Geometry, implementation và runtime acceptance tiếp tục theo gates; hai mục này không còn chờ approval design.

**Đồng bộ bản mẫu `Assets/Gameplay/`:** [INV-UX](01-design/items-and-economy.md#inventory-ux-policy) (`SortAndMerge`, `Tách ô`, `Hủy bỏ`), [Linh Biến `ATK × 1,45` & đối tượng tương tác](01-design/world-and-content.md#linh-bien), [EXP NSO / reset Lv 5 / kiểm bí kíp](01-design/combat-and-character.md), và [NSO `-1` mentor / `!` `?` / thứ tự menu NPC](01-design/quests-and-narrative.md) đã được đồng bộ với hành vi runtime đã kiểm chứng.
