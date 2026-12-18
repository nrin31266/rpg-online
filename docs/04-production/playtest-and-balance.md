# Huyền Lộ — Playtest & Balance

## Kiểm thử demo offline

- Từ Lv1, thử Kiếm có Q9 và Cung bỏ Q9. Theo [luồng hiện hành](../01-design/quests-and-narrative.md), thử mua MP trước HP, kiểm đòn kết liễu Q6, Q8 chưa có Linh Biến, 2 + 2 vật chứng, sáu thứ tự đặt ấn, kiệt sức giữa Q12 và nhận thưởng đúng một lần.
- `MapJourneyTests` đặt nhân vật vào vị trí thử, dùng các dịch vụ game cho giao chiến, nhận đồ, điều kiện cổng và thưởng. Thời gian mô phỏng không đại diện cho thời gian đi bộ hoặc cảm giác điều khiển.
- Qua đủ 12 hướng, thử giữ di chuyển và tương tác sau chuyển. Kiểm camera ở bậc cao, đáy thung lũng, khi rơi, khi chuyển vị trí và tại hai đầu bản đồ với 16:9, 16:10 và 21:9.
- Kiểm Auto theo loài, tất cả, đồ chưa chạm đất, đồ người khác, đầy túi, thiếu MP, đổi bản đồ, kiệt sức và hủy bằng tay. Kiểm riêng các ngưỡng bình, hết thức ăn, vào đài, các dấu trên bản đồ thế giới và bản đồ nhỏ. Ghi hiệu năng với góc nhìn có nhiều quái nhất.

Các số gắn BASELINE/TUNABLE là mốc thử, cần kiểm và hiệu chỉnh khi chơi thật.

**Trạng thái:** các mốc gameplay, art và online chưa nghiệm thu. Mỗi kết quả cần ghi phiên bản, môi trường và cách chạy lại; phép tính trên giấy chưa chứng minh trải nghiệm chơi thật. [Kế hoạch triển khai](roadmap.md) quản lý tiến độ triển khai.

**Phạm vi:** Ca kiểm, số liệu thử, cách chạy hành trình từ đầu và bằng chứng nghiệm thu. Luật chơi thuộc tài liệu thiết kế.

**Đọc nhanh:** [phạm vi nghiệm thu](#acceptance-routing) · [các mốc kỹ thuật](#technical-gates) · [cân bằng](#current-balance-probe) · [mỹ thuật](#art-validation) · [hồi quy chiến đấu](#recovery-combat-acceptance).

Chọn ca theo phần vừa thay đổi. Mỗi lần chạy ghi phiên bản, môi trường, kết quả và bằng chứng; chưa chạy thì giữ nguyên nhãn đó.

Luật liên quan tra ở [mục lục tài liệu](../README.md); kết quả kiểm ở [Kiểm thử và cân bằng](../04-production/playtest-and-balance.md), kế hoạch ở [Kế hoạch triển khai](../04-production/roadmap.md).

<a id="acceptance-routing"></a>

## Nghiệm thu và hướng dẫn tra cứu

**Dev Mode chỉ là tooling:** cho test nhanh bằng preset/lệnh dev không thay canonical Q1–Q12, không tạo tiến trình hợp lệ trong production. Fresh-run acceptance phải chạy route thật từ đầu; [Technical](../02-technical/gameplay-runtime.md#dev-mode) giữ cách cô lập tooling, [protocol](#dev-speed-acceptance) phân biệt DEV SPEED và ACCEPTANCE EVIDENCE.

G-L/G-N/G-D cần evidence đúng revision và môi trường. Không ký hoàn thành P0 khi chỉ Kiếm/offline chạy được.

**Chưa nghiệm thu**: cần playable build / evidence hai Client kết nối Dedicated Game Server (tối thiểu 2 concurrent players), không thay bằng simulation hoặc diễn giải thành capacity tối đa.

| Nhóm | Tiêu chuẩn |
| --- | --- |
| Player | Movement ←/→, Jump ↑; Lv 1–20; reset 20 điểm Lv 5; hai class; 95 điểm Lv 20; Tẩy Mạch không mất dữ liệu |
| Combat | Basic Tân Lữ trước class; ba active tích lũy + hai nội tại / class, manual Lv 5 / 10 / 17, CD riêng/common lock; 1–3 chỉ select, PrimaryAction (combat branch) tạo one-shot approach/cast, giữ không RepeatOnHold; chết giữ valid focus/HUD; primary eligibility / propagation / maxTargets / falloff; snapshot / proximity / explosion không double-hit; Evade / Crit; Bỏng / Băng Hàn đúng target branch, post-thaw protection target-wide |
| World | Năm farm maps, ba support zones; SpawnGroup độc lập, HomeRegion/WalkRegion/Return/respawn; mật độ re-author, solid trực giao/one-way cấu trúc, không slope/climb; đúng bảy fixed-level identities / bảy rigs, natural Linh shared cap/rate theo World owner; Map Info authoritative, một Boss với telegraph / target / reset / Cuồng Mạch |
| Story | Q1–Q12 có setup / objectives / turn-in; thiếu level không auto-chain; READY_TO_TURN_IN không auto trả; Q9 không chặn Q10; Q11 complete mới mở vùng; Q12 per character / Main Story Complete; vòng chơi tiếp tục |
| RPG / art | Food / Potion / Death; túi / kho / shop; 6 ô / 18 dòng / 21 mẫu thường / phẩm chất / giới hạn I+4, II+6, III+8 / chuyển giao cùng bậc hoặc lên bậc kế; modular theo [canvas/PPU Art](../03-art/art-and-visual-production.md#art-integration) / 26 Logical Timeline Samples |
| Online | N-player collections; P0 acceptance tối thiểu 2 concurrent players qua LAN; combat / MapExit/SpecialGate / chat / loot MapId validation; co-op; PvP cược 1v1, escrow trước trận, timeout 120 s hòa; Boss contribution 10% và shared pile 90 s |
| Reliability | Login/character binding qua ASP.NET Core 8; PostgreSQL lưu tiến trình, recovery checkpoint và escrow/settlement receipt; reconnect ngắn resume phiên còn sống, phiên mới theo checkpoint policy gồm farm SafeAnchor/safe-map coordinate/pre-Arena; hai Client + Game Server + backend + database, demo fixtures và script/build/video fallback |

Mọi thay đổi tiến trình lưu ngay qua backend, **enhance fail cũng lưu chi phí**; checkpoint MapId/HP/MP theo chu kỳ và chuyển trạng thái quan trọng, không save từng hit hay toàn world. Persistence contract, demo fixtures và acceptance đầy đủ tại Technical.

> **Implementation:** [Technical — demo / QA](#qa)

<a id="roadmap"></a>
<a id="technical-gates"></a>

## Gate kỹ thuật và nghiệm thu

Các gate và thứ tự triển khai do [Kế hoạch triển khai](roadmap.md#phase-gates) sở hữu. Evidence phải có revision, cấu hình và ca kiểm tương ứng.

**G-L — local production slice:** sau base review, revision mới chạy liên tục Q1–Q6/Tân Lữ→Kiếm trên ba map. Kiểm di chuyển chỉ bằng mũi tên; chọn 1/2/3 không cast, approach hoặc tốn MP/CD; Execute riêng; nhả phím giữ one-shot và giữ phím không repeat. Đổi selection lúc pending chỉ đổi UX; Execute mới thay intent chờ, action đang chạy giữ snapshot. Kiểm cancel thủ công/buffer/arrival validation.

Nhịp S2 và MP từ design owner hiện hành được thử bằng fixture hẹp riêng nếu chưa mở trong route Q1–Q6; fixture không mở rộng story scope G-L hoặc ký pass fresh route. AUTO sticky, EXPLICIT không swap, Tab dùng local set ổn định; thử target trên không/sau lưng/khác tầng, no-target/no-cost và dead-owner focus HUD. PrimaryAction physical binding và non-combat focus đi qua usability probe, chưa khóa.

G-L còn kiểm terrain trực giao, không climb, natural solid và one-way có support; movement ở tốc độ thường; khu chức năng NPC, Q3 tại Bách Luyện và Q6 mentor route. Glyph phải theo context. EdgeExit/SpecialGate/MapId/checkpoint ordering, supply/full bag/death/retry đi cùng revision. Cần video rig/pivot/socket và giờ art/editor/QA/rework thật. RAM adapter không chứng minh persistence.

RAM fixtures chỉ chứng minh luồng local.

Q2 cần kiểm tuyến đi lấy vật dụng trong game. Q6 phải hoàn thành và mở Trúc Ảnh Lâm dù người chơi chưa cần dùng bình Linh lực; nếu Food đã hồi đầy thì hướng dẫn dùng bình chờ lần thiếu Linh lực tiếp theo. Chi tiết ở các ca [Q-F02 và Q-F06](#quest-regression--q-f0112-toàn-bộ-chưa-chạy). Các ca này chưa được kiểm trong runtime.

**G-N — Dedicated spike sớm:** Dedicated headless + hai standalone Clients cùng content revision, slice đã đủ ổn. Profile/admission RAM dev và receipt fixtures có thể đo authority/physics/recipients, chưa là final login/save. Không đưa service credential giả vào client. Kiểm sender binding, replay/forged sequence/duplicate connection, map transition, shared kill/quest credit và hai claims tranh một item.

Packet action/status cũ không gắn vào respawn life, UI không nhân effect/result. Owner chết vẫn nhận current/max HP của focus từ hit của người khác. Collections/AI/crowd/loot xử lý N người, không fixed pair. Thử delay/loss, ghi latency/correction; thêm 3–4 Clients để tìm assumptions, chưa claim capacity. Sửa boundary/headless physics trước mở rộng content.

**G-D — backend thật:** PostgreSQL + ASP.NET Core 8 login/character/ticket + Dedicated + hai Clients. Kiểm ticket một lần, lease/duplicate connection, SafeAnchor/checkpoint/resume/map transition và một death với N recipients/claim idempotent. Q6 commit class/`ClassChosenLevel`/mentor binding chung; chọn Cung muộn rồi reload không giảm HP nền.

Retry/outage/crash trước–sau commit/ACK theo các mục liên quan; đo backend latency, sửa ticket/transaction/clock/checkpoint/headless physics trước integration done. MPPM phục vụ iterate; acceptance dùng standalone. G-N RAM pass không thay G-D.

**Setup đích:** Docker PostgreSQL với volume test riêng → Backend API migrations/admin-created accounts/characters → Dedicated build lấy backend URL/service credential từ environment/world config → hai Client builds login/chọn character riêng → logs cả bốn tiến trình. Restart server kiểm checkpoint MapId/HP/MP/SafeAnchor, Boss reset/loot receipts và PvP orphan refund100%; tắt Backend API/DB để kiểm pause/retry.

Không commit password thật hoặc service credential vào client.

Headless target là artifact riêng, cùng content revision/gameplay assembly; chỉ server chạy authority.

G-C/F/P/T mở rộng progression/gear/quest/Linh/Boss/co-op/recovery/PvP/chat/regression/package theo các mục liên quan, gồm **full fresh Q1–Q12**, late class và optional Q9 song song Q10. G-L slice Q1–Q6 không thay toàn journey. Các gate TARGET vẫn CHƯA CHẠY; ghi revision/build/packages/machine/log/video/time/result.

Mục tiêu quản lý hai tháng/bốn người ở Roadmap chỉ được ước lượng lại từ giờ integration/art/editor/QA thật.

<a id="risks"></a>

## Rủi ro kỹ thuật

| Rủi ro | Mức | Evidence/gate và xử lý |
| --- | --- | --- |
| Sustain MP, S2 farm thường xuyên, INT/Potion | CRITICAL | Nhịp/MP/power và HP/MP gear mới thay mô hình cũ. Dùng [current balance probe](#current-balance-probe), đo rotation/Food/Potion/zero-INT |
| Cung chọn phái muộn | HIGH | Persist `ClassChosenLevel` cùng class; thử chọn tại Lv5/Lv6+/cấp cao, reload/equip/reset/clamp, không mất HP nền hoặc cộng passive hai lần |
| Contribution và tranh loot | HIGH | Snapshot level trước reward, không chia lại phần bị loại hoặc fallback TopDamage; N-recipient transaction/claim/crash theo COOP-01 |
| Ticket/lease/DB/outage | CRITICAL | TECH-01/SAVE-01: replay, một writer, schema/startup, terminal-pending, ACK mất và definite reject |
| Escrow settle hai lần hoặc mồ côi | CRITICAL | inviteId/MatchId receipt, khóa hai rows, reconciler; crash HELD/BIND/ACTIVE/SETTLED và đủ mười stakes |
| Checkpoint cũ hoặc heal đè HP mới | HIGH | Generation/sequence/critical ACK/SafeAnchor/HP0; Potion–hit–Food race và pre-Arena boundary |
| Input/focus/latency khó đọc | HIGH | Select-only/Execute keys OPEN, immutable pending, manual cancel/dead observer; AUTO/EXPLICIT/Tab/vertical thresholds TUNABLE. Review tốc độ thường với Dedicated delay/loss |
| Terrain/crowd/Return | HIGH | Natural solid/one-way hiếm/no-climb; occupied≠blocked, authored home/walk, không fallback chống Cung. Full HP tại home; grace/speed/regen/invulnerability/targetability của Return còn OPEN |
| Hybrid và mật độ hiện hành | HIGH | Bảy normal có ranged đã chốt; exact range/vertical/timing/LoS còn probe. Đo 2/3/4-player contention và áp lực bắn đồng thời; toy model không quyết gameplay |
| Boss restart/fairness/TTK | MEDIUM/HIGH | RAM restart có thể tạo Boss sớm. Ghi hạn chế P0 và đo nhịp/telegraph/target/status/reset với balance mới, không kế thừa TTK cũ |
| Dedicated lệch content/headless | HIGH | Pin revision, reject mismatch; kiểm Physics2D/network/N-player trước mở rộng |
| Art/import/editor/QA effort | HIGH | Phong cách/raster pose-offset đã duyệt; A01/A02/A17 còn integration/mapping/effort. Import một family, kiểm socket/phase/nhiều actor và đo giờ thật trước nhân families |
| Quest supply/routing hoặc Dev Mode rò vào release | HIGH | [Quest NPC/Q11 endpoint owner](../01-design/quests-and-narrative.md#npc-service-review); active-step action credit/physical collection/personal entitlement/full bag/replay. Fixtures không thay fresh journey; quyền/storage dev tách release |
| Observer/network cost | MEDIUM | Đo dead observer đúng MapId/N-player trước optimize P1; chưa công bố capacity |
| Scope P1 tăng ngoài gate | HIGH | Proposal/research không là DoD; chọn sau P0 gate, không framework hóa prototype |

<a id="pending-ordering-probes"></a>

<a id="probe-pendingclock--tech-01-save-01-a15"></a>

## Kiểm lệnh chờ và đồng hồ — TECH-01, SAVE-01, A15

Commit/retry invariants đã có; barrier/serialization/time anchoring/definite-reject recovery còn **OPEN, chưa runtime evidence**. G-D ghi quyết định và test trước reliability done. Bảng là probe thuộc gate, không schema mới đã khóa.

| Chuỗi phải thử | Kết quả cần chứng minh / quyết định còn mở |
| --- | --- |
| Replay/correlation trùng, packet life cũ | Authority giữ action/result IDs; life mới không nhận result/status cũ, recipient không đổi chéo; ghi network/delay/loss/seed |
| Hai claims, một ACK trễ | Một inventory nhận item, loser AlreadyClaimed, retry receipt cũ; RAM G-N không chứng minh crash durability |
| LethalHP0 → terminal-pending → ACK sau respawn deadline | Chưa finalize không reward/respawn; chốt `deathUtc`, release cap/due ordering. Nếu neo t0HP0 thì giữ t0, không đặt lại từ ACK/corpse. Art t0 chỉ giả định A15 |
| Potion ordering | Realtime acceptance không đợi ACK; replay/crash/outage theo [POT-01](#potion-acceptance) |
| Timeout unknown / commit mất ACK / definite reject | Unknown retry cùng immutable payload/key; receipt trả committed result. Reject không reroll/regrant/retry vô hạn; chốt canonical reconcile/close/pending recovery theo lease và thông báo |
| Periodic đến sau transition/death; restart/clock jump | Sequence/generation chặn stale; chốt session↔UTC anchor. Loot giữ UTC gốc; normal/Boss restart semantics các mục liên quan; UI countdown không authority |

Ghi state/IDs/revisions trước–sau/expected outcome; latency/correction kèm cảm giác chơi là số đo, chưa có ngưỡng performance/capacity approved. G-N correctness với fixtures; G-D PostgreSQL thật/lỗi trước–sau commit. TECH-01/SAVE-01/A15 ở [Online & Persistence](../02-technical/online-and-persistence.md) giữ OPEN cho đến evidence, không pass vì có checklist.

<a id="qa"></a>

<a id="demo-qa-và-acceptance"></a>

## Chuẩn bị demo và nghiệm thu

P0 cần ít nhất hai concurrent Unity Clients trên một Dedicated Game Server, Backend API/PostgreSQL phục vụ cả hai. Fixtures không giới hạn registry/spawn. QA với 3–4+ players ghi machine/build/packages/CPU/frame time/bytes/messages/latency trước capacity claim; không cần Party/Channel.

EditMode kiểm EXP/points/evaluator/`ClassChosenLevel`, reward/quest result construction, PvP quota và checkpoint ordering. PlayMode kiểm nền đỡ nhiều actor, terrain/transition/camera/MapId/SafeAnchor, action timeline và pool reuse. Backend API integration dùng PostgreSQL thật để kiểm ticket/lease/migrations/item/quest/death/claim/class/escrow, replay/outage/settlement/reconciler.

Escrow hai người cùng thành công hoặc cùng rollback.

Multiplayer iterate bằng MPPM; acceptance là standalone Dedicated + Clients. Evidence thủ công về feel/input/rig/UI ở tốc độ thường vẫn cần.

**Mọi TARGET Dedicated/backend dưới đây CHƯA CHẠY.** Prototype evidence chỉ có giá trị theo revision trong prototype README; fixture local không ký pass target. design owner sở hữu số balance/catalog/quest; Technical kiểm invariant và source mapping, luôn dùng current definitions khi retune.

| Fixture | State đã author | Dùng để kiểm |
| --- | --- | --- |
| demo_new | Lv1 Tân Lữ; kiếm chỉ grant tại Q3 | Movement/Q1–Q4; fresh run phải tiếp tục đủ Q1–Q12 trên character mới |
| demo_class | Lv5, Q5 Completed/Q6 Available, 20 unspent; chưa class/`ClassChosenLevel` | Chọn class/mentor, turn-in, reset/equip/manual/passive; thêm biến thể chọn muộn Lv6+ |
| demo_mid | Lv10, chọn class tại C=5, Family I +0, Q1–Q8 Completed; có S2 manual chưa learned | Học S2 giữ S1/CD; group/gear/Food/Linh; Band II giữ trong bag trước Lv11, không equip |
| demo_end_sword | Lv20 Kiếm C=5, đủ active manuals; Rare III Weapon+6, Kim Long Common III+0, bốn ô còn lại II+0; test Gold12000 và ≥3 bình mỗi loại | Boss/PvP Client A, không giả định full+8 |
| demo_end_bow | Lv20 Cung C=5, cùng gear/learned setup, characterId riêng | Boss/PvP Client B; thêm fixture chọn Cung muộn với C được author rõ |

DebugExpMultiplier mặc định1; ×10 chỉ opt-in dev có label, không pacing acceptance. BossHP×0,40/respawn60s là **demo override**, Boss có sẵn; label/revert rõ, không dùng làm release defaults. Contribution threshold derive từ MaxHP override cùng evaluator (ví dụ fixture12.800→1.280), không chỉ đổi UI. Quay class selection bằng demo_class, không fixture đã class. Preset feature không thay fresh journey.

| Bộ nghiệm thu | Ca bắt buộc | Evidence |
| --- | --- | --- |
| Input/focus | Arrows-only; chọn1/2/3 chỉ selection, Execute riêng/one-shot/không repeat. Selection pending chỉ UX, Execute mới thay intent; manual cancel/arrival validation/buffer0,18s TUNABLE. AUTO ưu tiên executable rồi reachable và sticky; EXPLICIT không swap, Tab local order ổn định. Thử trên không/sau lưng/khác tầng, no-target/no-cost. Owner chết giữ marker/current-max HP theo hit của Client B nhưng bị chặn combat | Local/Dedicated input/action/life/focus logs, video tốc độ thường và glyph usability |
| Progression/stats | EXP carry/catch-up, cumulative53100/95points; reset một lần. Q6 chọn muộn giữ total points/Khuyết Nhận Kiếm/reserved MP. Cung chọn tại C=5/6+/cấp cao dùng C thật, HP nền không giảm tại choose, gain chậm chỉ sau C, VIT như Kiếm. Reload/level/equip/reset derive một lần, clamp không heal; passive source/target range đúng | Canonical state trước–sau, evaluator và reload |
| Skill/status | Nhịp/MP/power S1/S2/S3 hiện hành từ design owner; probe farm S2 thường xuyên, CD từng SkillId/common lock, học S2 giữ S1 và CD cũ, không Normal Attack sau class. Spread ABC/ABA/AAA cùng resolve/stable indices, invalid mất hit/không reacquire; Kiếm primary/proximity và Hàn radius đúng profile owner. Roll mỗi unique target kể cả fail; Bỏng refresh source/expiry giữ nextTick; Freeze protectedUntil; Boss remaining wait không reset action; PvP Slow chỉ movement. Một/hai/bốn Cung không nhân debuff | Một clock, action/target/generation/status logs; không AnimationEvent |
| Mob/AI/crowd | Capability tái sử dụng, cả bảy normal có đánh xa; home/walk/edge không Jump/Drop. Hostile hit wake ngoài passive aggro, group alert không lan cả map, sticky threat. Một/hai/bốn melee thử occupied≠blocked, contact/staging/recovery, tường/mép/N-player/AoE. Cung kite theo range/nhịp; rear mob được bắn nếu hợp lệ. Khác tầng còn ranged hợp lệ không Return chỉ vì thiếu walk path; không còn approach/attack hoặc vượt leash mới xét Return sau grace, clear ledger/status/action và full HP tại home, phase parameters OPEN; Ong vẫn melee-accessible | Authored region/path/phase/threat/action logs và video |
| World/terrain/timers | Playable surfaces trực giao, không slope/climb; natural solid mass, shallow water và one-way nhân tạo có support. Nhảy lên và đi qua mép để xuống theo route đã author. Hai/ba/bốn players farm, local groups dày nhưng độc lập, safe exit strip, không chain whole-map. Current totals OPEN; root occupancy/deadlines/map rỗng/re-entry/respawn idempotent đúng MapId | Layout audit, clock/MapId/run-back/contention logs |
| Boss | Boot/restart đúng một Alive Boss. Stats/nhịp/respawn từ design owner, demo override tách; Q12 không spawn. Một action, ba vùng đá không double-hit; Cuồng Mạch chỉ future cadence, Slow phần chờ còn lại. Threshold10% derive MaxHP, corpse eligibility, một pile, không direct EXP/Vàng; loot windows12–30–90s | Lifecycle/clock/credit/claim logs với hai/bốn players |
| Reward/loot | Phần contribution mỗi người floor, không chia lại; snapshot trước reward/level-up. Level suppression không gây quest softlock. TopDamage whole-life không đủ level thì không regular set/fallback. Shared windows8–20–60s; claim race/full bag/late join/level sau kill, một item chỉ một claim và crash receipt | N-recipient payload/revision/transaction/deadline logs |
| Catalog/equip/upgrade | 21 template thường và Khuyết Nhận Kiếm theo design owner. Mọi món có HP và MP; kiểm rarity/enhance/flat/Tinh Hoa theo đúng thứ tự. ACC/EVA gốc chịu rarity theo bảng, Crit/tốc chạy gốc giữ nguyên. Transfer cùng/next band, cùng slot/class/equip level; no-gain reject, source consumed/target ID giữ; receipt replay/race source, failure cost/cap | Definitions/preview/runtime/reload tại+0/+4/+8, ownership và DB failure |
| Linh/Q8 | Natural shared spawn/respawn; không quest-specific promotion/guarantee; đúng identity+variant credit≥20%, Map Info0→1→0 không tiết lộ vị trí; đo scarcity/outsider/contention | Q8-01 logs; CHƯA CHẠY |
| Quest Q1–Q12 | Q3=4/5placements; Q4=5/tutorial#5; Q5=8; Q8 CollectDấu→Kill1Linh, Q10 CollectVậtChứng, Q11 materialRNG→Lâm→Bách/gate/grant→3placements nhiều map OPEN; Q12=10+Boss10%. Same identity/sameMap/active snapshots; personal rights/bag/consume/placement flags; Q6 bothTalk/Q9optional giữ | Q-F01..12, outcomes/grant/placement/turn-in receipts, full-journey video; CHƯA CHẠY |
| PvP/chat | Mười stakes, accept exact, hai participants, escrow cả hai hoặc không ai/pre-Arena checkpoint. Countdown/ACTIVE ACK;120s DRAW không so HP;HP0 WIN/disconnect ACTIVE FORFEIT/pre-ACTIVE cancel/hai disconnect cùng tick SYSTEM_ABORT. Food real clock, quota theo design tăng tại realtime acceptance, item durability riêng và Hồi Sinh Phù reject; PvP scale/Slow/chat80charMapId/rate từ design owner | W1000:WIN1800/fee200,DRAW900 mỗi người,abort1000 mỗi người;Journey200 một lần,Q9 không FORFEIT/abort; match/receipt hai Clients |
| Potion ordering | Realtime acceptance không đợi ACK; replay/crash/outage theo [POT-01](#potion-acceptance) | G-D/G-T: chưa chạy |
| Art/UI/Dev Mode | Art import theo contract 26 Logical Timeline Samples/rig/pivot/phase/socket/flip/foreground/FX overlays, không Climb. Glyph semantic select/Execute/NPC focus/dead-target HP. Dev permission/test storage/labels/reset fresh/clear callbacks life cũ; release không dev, preset không thay fresh journey | Import audit, video tốc độ thường, build config và reset logs |

Đóng gói hướng dẫn PostgreSQL → Backend API → Dedicated → hai Clients, seed/reset test có chủ đích và video fallback. Build/packages/content revision, kết quả từng ca và vấn đề OPEN phải rõ. Video fallback không thay acceptance.

<a id="balance-baselines"></a>

## Phương pháp, đối chiếu và giới hạn

Các phép tính dưới đây dùng baseline tại design owner; không thay runtime acceptance. **TÍNH TỪ LUẬT** là phép tính xác định; **MÔ PHỎNG** phụ thuộc giả định; **ĐỀ XUẤT** chưa là luật. Profile đã thay đổi phải tính/chạy lại trước dùng làm evidence.

**Nguồn đầu vào:** [nhân vật](../01-design/combat-and-character.md#character-power), [kỹ năng/trạng thái](../01-design/combat-and-character.md#class-combat), [quái và bãi](../01-design/world-and-content.md#world-farm), [trang bị/thưởng](../01-design/items-and-economy.md#gear-economy), [Food/Bình](../01-design/items-and-economy.md#consumables-death). Playtest & Balance không giữ catalog thứ hai.

<a id="character-evidence"></a>
<a id="combat-analysis"></a>
<a id="current-balance-probe"></a>

<a id="protocol-cân-bằng-nhân-vật-và-combat"></a>

## Kiểm cân bằng nhân vật và chiến đấu

Mỗi profile ghi revision definitions, level/class/ClassChosenLevel, phân điểm, gear/rarity/enhancement/Tinh Hoa, skill đã học, Food/Potion, target identity/DEF/EVA, geometry/propagation, seed và elapsed combat time. Thiếu input thì chưa so sánh kết quả giữa hai runs.

| Cần đo | Kiểm và ghi nhận |
| --- | --- |
| HP/MP và class admission | Đúng evaluator từ owner; chọn Cung sớm/muộn, giữ nền HP đã có; level/reset/equip/reload không cộng passive hai lần hoặc tự heal |
| S1/S2/S3 | Power/MP, power/CD, action occupancy; TTK đơn/cụm theo actual targets và hit indices, không chỉ nhịp hình. Kiểm S2 farm thường xuyên và rotation cả ba |
| MP sustain | Có/không Food, zero-INT và các build; MP/s, thời gian cạn, số bình/tier có thể dùng, net Gold sau consumables. Không mặc định đủ Vàng để spam rotation |
| Kiếm/Cung | Cùng level/profile tương đương; range, approach, miss/invalid, AoE, kite và nhiều tầng. Sự khác class cần kiểm trong map thật |
| Trạng thái/passive | Direct hit/DoT khác nhau; unique target/proc fail cache, Freeze protection, Slow Boss wait; actual-source snapshot và target DEF/distance ở đúng thời điểm |

Kết quả DERIVED dùng công thức owner và giữ số lẻ tới điểm rounding. SIMULATION cần script/profile có version và input/output chạy lại được. Runtime cần normal-speed playtest, timestamp và ca acceptance; không điều chỉnh stats/NeedEXP/drop để hợp kết quả dự kiến.

<a id="farm-progression"></a>
<a id="world-economy-analysis"></a>

<a id="protocol-đường-farm-và-tranh-chấp-bãi"></a>

## Kiểm đường săn quái và tranh chấp bãi

Author tuyến theo [World](../01-design/world-and-content.md#world-farm) và [Quest](../01-design/quests-and-narrative.md#quests-story). Chạy fresh route từng phái, ghi combat/travel/run-back/turn-in và downtime riêng, level/quest unlock, mật độ/respawn, số người và contention. Test late class và optional Q9 song song main route.

Mục tiêu hành trình do [Tổng quan thiết kế](../01-design/game-design.md#vision) sở hữu, không suy duration từ một toy scheduler.

Kiểm nhiều người cùng bãi: phần EXP/Gold bị loại không chia lại; actual HP loss và level-at-death; TopDamage bị level suppression không fallback regular loot. AFK/outsider/wrongMap/out-of-range/dead/stale contribution kiểm từng recipient. Quest/Boss predicates riêng; FFA chỉ quyền nhặt, không thêm credit. Tính throughput từ scene thật, không nhân ngân sách world theo số người.

<a id="economy-analysis"></a>
<a id="loot-consumable-analysis"></a>
<a id="gear-upgrade-values"></a>

<a id="protocol-trang-bị-và-kinh-tế"></a>

## Kiểm trang bị và kinh tế

[Trang bị và kinh tế](../01-design/items-and-economy.md#gear-economy) là nguồn catalog/formula/price duy nhất. Evaluator regression cần bao phủ mọi template thường và Khuyết Nhận Kiếm, rarity, cap enhancement từng band, level-derived Tinh Hoa, sáu ô và cả class weapons. Kiểm HP/MP trên mọi món, fixed bonuses, fractional rounding và equip/transfer admission; UI preview và commit dùng cùng evaluator.

Mô hình economy đo units/stack outcomes, sell income, usable consumables, chi phí Food/Potion, enhancement/transfer, net Gold và bag/storage occupancy. Regular one-outcome model theo [loot protocol](#loot-model-transition); Boss channels riêng theo owner. Phân biệt loot rơi, loot nhặt, bán và đã dùng, không đồng thời tính một item vào bán lẫn hồi phục.

<a id="quest-progression"></a>
<a id="boss-availability"></a>

<a id="protocol-nhiệm-vụ-và-boss"></a>

## Kiểm nhiệm vụ và Boss

Fresh Q1–Q12 từng phái, late admission và Q9 optional; ghi trạng thái/nextLevel/gate, actual successful action, bag/entitlement và retry/reconnect. Q6 onboarding không chặn turn-in; Q11 content OPEN cần chốt trước authoring; Q12 không tự spawn Boss. Kiểm availability/wait/contested credit, không dùng preset cấp/gear hoặc dev Force làm evidence hành trình.

<a id="review-decisions"></a>
<a id="open-decisions"></a>

## Quyết định đã chốt và cổng kiểm khi triển khai

Decision classification theo [README index](../README.md#open-decision-index) và design/technical owners; bảng dưới giữ câu hỏi đo, evidence và điều kiện review. Không lấy baseline lặp tại Playtest để khóa gameplay.

### BAL-01 — PLAYTEST

- **Điều cần đo hoặc làm:** Giá trị bốn thuộc tính và build cực đoan
- **Baseline hiện tại:** [Combat stats](../01-design/combat-and-character.md#character-power)
- **Điều kiện xem lại:** Một build làm Q10/Q11 không thể qua dù dùng cơ chế bình thường, hoặc PvP có kết quả lệch quá xa

### BAL-02 — PLAYTEST

- **Điều cần đo hoặc làm:** Hồi phục và chi phí Food/Bình
- **Baseline hiện tại:** [Items consumables](../01-design/items-and-economy.md#consumables-death)
- **Điều kiện xem lại:** Trận farm phải đứng chờ Linh lực liên tục hoặc Vàng âm sau route hợp lệ

### PHY-01 — PLAYTEST

- **Điều cần đo hoặc làm:** Collider, platform, nhiều người
- **Baseline hiện tại:** Bounds theo design owner, sàn one-way cho nhảy lên và xuống qua mép
- **Điều kiện xem lại:** Trúng đòn/đi xuyên sàn sai hoặc rời mép sai tầng

### CC-01 — PLAYTEST

- **Điều cần đo hoặc làm:** Đóng Băng/Làm Chậm/Bỏng khi nhiều người
- **Baseline hiện tại:** [Combat status](../01-design/combat-and-character.md#combat-status)
- **Điều kiện xem lại:** Boss mất khả năng ra đòn, người chơi không đọc được hiệu ứng, hoặc overlap gây unfair hit

### SCOPE-01 — STRONG DIRECTION / TUNABLE

- **Điều cần đo hoặc làm:** Re-author nhiều pocket độc lập, đường nhánh/cao độ và contention
- **Baseline hiện tại:** [World spawn/population](../01-design/world-and-content.md#world-farm), [natural Q8](../01-design/world-and-content.md#q8-bounded-path)
- **Điều kiện xem lại:** 2 người thiếu quái rõ hoặc 3–4 người chờ nhiều; benchmark trước claim capacity

### GEAR-01 — LOCKED SEMANTICS / TUNABLE STATS

- **Sáu ô, mỗi món có HP/MP:** đo lại TTK, Food/Potion sustain và thu nhập sau đổi catalog. Kiểm bỏ/mặc Giáp cập nhật tốc chạy với AGI, giữ độ cao nhảy và không tự hồi HP/MP. Kiểm đủ hai mốc Tinh Hoa ở mọi ô; giá Ngọc bội/Pháp ấn còn OPEN.

- **Điều cần đo hoặc làm:** Chạy lại TTK, hit/crit, di chuyển giữa cụm, hành trình và Boss với Chí mạng Kiếm / Chính xác Cung / tốc chạy Giáp; đo cảm giác +4/+6/+8 và preview
- **Baseline hiện tại:** owner design tương ứng, bảng kinh tế các mục liên quan, hai Client + Dedicated Server playtest
- **Điều kiện xem lại:** Gear II/III, sức mạnh hai phái hoặc Tinh Hoa làm Boss/PvP/kinh tế lệch khi chơi thật

### CONS-01 — BASELINE ĐÃ CHỐT

- **Điều cần đo hoặc làm:** Thử nhầm phím/bình/refresh Food
- **Baseline hiện tại:** HP và MP hồi chiêu riêng; tier đủ bù nhỏ nhất, Food thay cũ
- **Điều kiện xem lại:** Người chơi thường xuyên phí bình hoặc tutorial Q6 kẹt

### TRAVEL-01 — Na Di Phù, P1 / CHƯA CHẠY

Theo [Items](../01-design/items-and-economy.md#timed-fast-travel) và [World](../01-design/world-and-content.md#fast-travel), cần kiểm nhiều chuyến khi còn hạn mà không trừ phù/lượt; hết hạn trước acceptance bị từ chối, chuyến đã accepted chỉ hoàn tất một lần. Kiểm vùng khóa/PvP/chết/đích không hợp lệ, hủy chọn, hai yêu cầu đồng thời, lỗi checkpoint và replay. Logout/restart/đổi giờ Client không làm mới hạn. Chạy sau khi chốt thời lượng/mốc kích hoạt và điều kiện giao chiến; chưa có kết quả runtime.

Đo thời gian chạy lại/chi phí hành trình có và không có phù, giữ cùng route/quest gates; tiện ích không thay bằng chứng fresh-run hoặc ép người chơi phải mua mới hoàn thành truyện.

### Potion ordering

- **Điều cần đo hoặc làm:** Realtime acceptance không đợi ACK; replay/crash/outage theo [POT-01](#potion-acceptance)
- **Baseline hiện tại:** G-D/G-T: chưa chạy
- **Điều kiện xem lại:** G-D/G-T: chưa chạy

### PVP-01 — ĐÃ CHỐT

- **Điều cần đo hoặc làm:** Escrow hai người trước MatchId; 10 mức cược; Food tick/Bình quota; outcome và payout idempotent
- **Baseline hiện tại:** owner design tương ứng, owner kỹ thuật tương ứng, bảng arithmetic ở trên
- **Điều kiện xem lại:** HELD/ACTIVE mắc kẹt tiền; hết 120 s vẫn so HP; FORFEIT sai thời điểm; result retry trả Vàng hai lần

### BOSS-02 — BASELINE ĐÃ CHỐT

- **Điều cần đo hoặc làm:** Độ rộng vùng/nhịp báo trước đòn
- **Baseline hiện tại:** [World Boss](../01-design/world-and-content.md#world-boss)
- **Điều kiện xem lại:** Không thể né bằng kỹ năng di chuyển thường, overlap khó đọc, thời gian 2 người lệch xa 90–150 s

### ART-01 — PLAYTEST

- **Điều cần đo hoặc làm:** Đường đạn, aim, thời điểm hit, hình nhân vật
- **Baseline hiện tại:** design owner/Technical art contract
- **Điều kiện xem lại:** Collider/hình lệch hoặc cảm giác chém/bắn khó đọc

### LOOT-01 — PLAYTEST

- **Điều cần đo hoặc làm:** Đá/trang bị sinh ra so lượng nhặt và sink
- **Baseline hiện tại:** [Items current one-outcome model](../01-design/items-and-economy.md#regular-loot-outcome), [EV transition](#loot-model-transition)
- **Điều kiện xem lại:** Người chơi hợp level không đủ nguồn cho +4, hoặc +8 quá dễ trước story

### QUEST-03 — PLAYTEST

- **Điều cần đo hoặc làm:** Full Q1–Q12, NPC mới, hồi phục và Dev Mode cách ly acceptance
- **Baseline hiện tại:** Mục tiêu 150–240 phút chưa nghiệm thu
- **Điều kiện xem lại:** Playable journey vẫn quá nhanh/chậm sau tính đi lại, chết, UI và multiplayer

### TECH-01 — SPIKE

- **Điều cần đo hoặc làm:** Login → Character Select → one-time ticket → dedicated join; lease/duplicate session, internal service credential và backend outage
- **Baseline hiện tại:** owner kỹ thuật tương ứng: Backend API xác minh account/character; Game Server xác minh ticket, một writer/character
- **Điều kiện xem lại:** Spike hai Client + backend/DB thật, thử duplicate join, consumed ticket, timeout trước/sau commit và server crash

### INPUT-01 — LUẬT ĐÃ DUYỆT / FEEL CÒN MỞ

- **Điều cần đo hoặc làm:** Input/focus/pending được chủ dự án duyệt; [Nhân vật và chiến đấu](../01-design/combat-and-character.md#focus-input) là owner
- **Baseline hiện tại:** Contract [Technical — input](../02-technical/gameplay-runtime.md#input-contract); kiểm hành vi một luồng, không flags/A/B
- **Điều kiện xem lại:** Rollover bàn phím thật, cảm giác ở tốc độ thường và envelope còn cần review

### CMB-01 — STRONG DIRECTION / TUNABLE

- **Điều cần đo hoặc làm:** Basic Tân Lữ giữ; S1/S2 nhanh, S3 signature theo probe mới
- **Baseline hiện tại:** [Onboarding evidence](#novice-onboarding-evidence), cần fresh route
- **Điều kiện xem lại:** TTK Q3–Q5 và feel còn giới hạn; không tune EXP/HP để ép số

### MOBAI-01 — NGUYÊN TẮC ĐÃ DUYỆT

- **Điều cần đo hoặc làm:** [World & Content — melee crowd](../01-design/world-and-content.md#melee-crowd)
- **Baseline hiện tại:** [Balance finding](#novice-onboarding-evidence); không formation/token/shoving hoặc range/speed/interval/HP mới
- **Điều kiện xem lại:** Readability/deadband/offset cần xem bằng người thật; không chỉnh damage để khớp một ngưỡng metric

<a id="input-combat-mob-proposals"></a>
<a id="novice-onboarding-evidence"></a>

## Kiểm chứng onboarding và rủi ro cân bằng

Kiểm onboarding trên nhịp Tân Lữ và route hiện hành; đo input/action occupancy, thời gian Q3–Q5 và damage pressure theo profile đã ghi.

Q3–Q5 dùng route chức năng hiện hành; reward/count đọc [Nhiệm vụ và cốt truyện](../01-design/quests-and-narrative.md#quests-story).

**Rủi ro cần đo:** áp lực nhiều quái và MP sustain phải kiểm trên profile hiện hành với target/life/RNG được ghi. Không đổi HP/range/speed/interval hoặc thêm safe window chỉ để ép kết quả qua gate.

**Các câu hỏi thật còn mở:**

- A07 / SCOPE-01: xác nhận wording và authoring của Dummy training actor ngoài “bảy identity/bảy rig”; không tự cộng một combat identity hay rig mới.
- A07 / SAVE-01: Thanh Trúc Viện là khu an toàn nhưng có sân Dummy không gây damage; cần định nghĩa nhất quán safe-zone/checkpoint với training yard trước production.
- QUEST-03 / BAL-02: đo chi phí chạy về làng/turn-in/mua đồ trên route đi bộ; đối chiếu [Na Di Phù P1](#travel-01--na-di-phù-p1--chưa-chạy) khi tiện ích này được triển khai. Chưa suy thời lượng hành trình hoặc nhu cầu mua phù từ ước lượng.
- INPUT-01: latest buffer giữ 0,18 s BASELINE/TUNABLE; readiness phải nằm trong cửa sổ đang dùng. Tick/latency, duration và giới hạn approach phải kiểm trước production, không tự gọi 0,18 là exact lock.
- Feel/rollover thực trên desktop/laptop, mũi tên + Select/Execute và đề xuất phím dùng đồ chưa được người thật nghiệm thu. Functional route/test không thay kết luận này.

Cấu trúc input theo design owner; physical PrimaryAction/items/menu, shell, envelopes và baseline cadence vẫn OPEN/TUNABLE.

TECH-01/SAVE-01 và A15 còn cần chốt thứ tự Potion–hit–checkpoint, definite reject khác timeout, deathUtc/cap release ở terminal-pending và neo clock phiên↔UTC. [Các chuỗi probe cụ thể](#pending-ordering-probes) bổ sung acceptance của spike, chưa bằng chứng runtime hoặc approval schema. Các gap này không chặn local Kiếm bằng RAM fixture, nhưng phải giải trước G-D/reliability.

**Rủi ro kiến trúc :** auth/ticket/lease, checkpoint ordering/validation, reconnect grace, escrow orphan recovery, transaction N recipients, backend downtime và dedicated build/headless physics cần integration tests. Spike đầu đo integration/latency để ước lượng công thực.

Quest rewards/nguồn, EXP, giá/drop và Boss giữ; HP/MP trang bị/cadence/HP Cung dùng probe mới, world density chưa chốt totals; các luật PvP/recovery trên là user lock, không Open Decision.

[Review Art](../03-art/art-and-visual-production.md#art-review) tách nguyên tắc đủ dùng và con số chưa duyệt; thứ tự probe/mở production được quản lý tại [Kế hoạch triển khai](roadmap.md#phase-gates).

Các dòng đã có baseline không chặn việc bắt đầu code; ca PLAYTEST/SPIKE ghi rõ phải đo gì. Không tăng NeedEXP, HP quái hoặc tạo hệ thống mới từ mô hình thiếu cảnh thật.

### Quyết định còn OPEN / TUNABLE

| Owner gate | Trạng thái và việc phải chốt |
| --- | --- |
| INPUT-01 | PrimaryAction/QuickHP/QuickMP/Food/menu physical keys và RPG shell còn OPEN; E/4/5/R/I chỉ proposal. Search/retention/vertical/cycle ordering/approach budget và buffer duration TUNABLE. |
| CMB-01 / BAL-02 | CD0,60/0,90/6, MP2/3/16, power S2 Cung và animation timing là PROBE BASELINE/TUNABLE; test S2 repeated và manual weave, MP thiếu/no Food/gear-lag. |
| BAL-01 / GEAR-01 | Cung+8 sau ClassChosenLevel, exact HP/MP trang bị còn TUNABLE; VIT chung/6slot đã giữ. Kiểm late class/evaluator/rarity/+4/+8/PvP/Boss. |
| MOBAI-01 / SCOPE-01 | Bảy normal có đánh xa LOCKED; range/vertical/timing/LoS, grace/Return regen/invuln/speed/targetability, crowd offsets và Home/Walk bounds còn TUNABLE/OPEN. Không AI riêng để chống Cung hoặc tăng range/DPS vì crowd. |
| SCOPE-01 / PHY-01 | Population/pocket totals từng map còn OPEN; validate nhiều tầng/nhiều group độc lập và quest anchors. Solid trực giao/no natural one-way/no ladder đã LOCKED. |
| ART-01 / QUEST-03 | 26 Logical Timeline Samples giữ LOCKED; NPC tọa độ, camera/tile/module/VFX counts và exact raster mapping còn OPEN; roster bảy NPC/quest ownership mới đã xác định. Dev Mode không thay fresh-run Q1–Q12 hai phái. |

<a id="keyboard-prototype-review"></a>

<a id="keyboard-ux-và-giới-hạn-art-validation"></a>

## Kiểm bàn phím và phạm vi kiểm hình ảnh

[Mỹ thuật](../03-art/art-and-visual-production.md) sở hữu First Art Probe, file lifecycle, pose/socket minimum schema, asset DoD, phong cách đã duyệt và provenance. Kiểm integration của raster/pose-offset theo owner, không mở lại chọn style hoặc thay 26 Logical Timeline Samples. Accounting tham khảo không thay evidence.

<a id="prototype-feedback-review"></a>

<a id="onboarding-control-và-giới-hạn-kiểm-chứng"></a>

## Kiểm hướng dẫn nhập môn và điều khiển

26 Logical Timeline Samples LOCKED; raster/pose-offset đã duyệt, exact mapping/Unity integration/camera/file count cần probe; Roster đánh xa đã chốt; LoS/range/vertical/Return/airborneS2-S3 còn probe. Input/NPC/terrain/cadence/HP-MP đọc theo design owner; bảng lịch sử giữ số và nhãn để truy vết, không nghiệm thu runtime.

<a id="art-validation"></a>

<a id="prototypevalidation-trước-production-hàng-loạt"></a>

## Kiểm mẫu trước khi sản xuất nhiều asset

Đây là **ma trận kiểm hình ảnh**, thứ tự làm ở Roadmap, cách thử mẫu ở các mục liên quan. Mọi ca **CHƯA CHẠY**; tài liệu không nghiệm thu Unity/art. Dùng placeholder/fixture có nhãn trong slice phù hợp. Các dấu hiệu đủ giúp quyết option đang thử; P12 chỉ thử anticipation A11 nếu chọn, không khóa pose xuất hiện ngay. G-N cần result/life/phase đúng, không buộc thêm projectile tạm hoặc rollback.

**Ưu tiên kiểm:**

- Trước base: P01 minimal player 3/4 Idle Left/Right/side/carry/shadow và swap visual sets nhỏ; P02 Kiếm/default/I với S1/S2 A/B và P03 minimal Cung S1/S2/socket/draw-release ngang ưu tiên, P05 Nấm/Sói, P06 ground, P07 solo Q3/Q6, P08 room, P09 geometry nhỏ, P11 kit và P15 công thực tế. P04 primary-proximity/S3/Spread/Hàn dùng fixture hẹp trong C0 trước credit quest thật/full VFX.
- Sau base và G-L mới: P07 contention, P12 Dedicated. RAM pass không thay backend ACK/terminal-pending ở P06/P12.
- Sau core gate: full Bow bands/profile/P03, Boss/P14, thác/full gear và stress full content. Bảng dưới giữ toàn TARGET, không buộc chạy hết trước slice.

**Asset Definition of Done — áp cho Visual Sets/Pose Fragments và assets nhập vào probe:**

- [ ] Canvas/PPU/pivot/mốc chân đúng; alpha/palette sạch, không crop lệch cell hoặc bleed.
- [ ] Master Pose Schema revision và sample→PoseKey→Pose Fragment/raster mapping có manifest, duration thuộc timeline; Head/Body/Weapon khớp cổ, tay nắm và thứ tự che khuất ở hai hướng.
- [ ] Hai hướng đúng grip/socket/front-back; không mirror text/physics hoặc mirror hai lần.
- [ ] Import/slice/platform/atlas refs đúng; gear swap runtime giữ phase, Run không trượt chân.
- [ ] Camera thực đọc silhouette/cue/UI; AnimationEvent/visual collision không gây damage.
- [ ] Source/export/meta/revision/provenance đầy đủ; ghi pass/fail, công sửa và output bị loại.
- [ ] So cạnh reference đã duyệt ở cùng scale: tỷ lệ, chất nét, lớp đầu/tay/vũ khí và độ đọc đúng phong cách. Tự vẽ/modified/borrowed-demo phân biệt rõ; phần mượn có nguồn, nơi dùng, credit và phần cần thay, không tự nhận là art gốc.

<a id="modular-character-acceptance"></a>

**P01/P02/P03 — nghiệm thu modular composition đầy đủ CHƯA CHẠY:** setup/authoring theo [Art owner](../03-art/art-and-visual-production.md#first-art-probe); validation không tự đổi phong cách/raster pose-offset đã duyệt hoặc chọn raster budget từ số ảnh tham khảo.

<a id="bamboo-task1-evidence"></a>

**Subset Task1 — kiểm hình Unity ngày2026-11-12:** [mẫu gameplay chuẩn](gameplay-template.md) (trước là sân thử rừng trúc) có Võ Phục/H01 full-body Idle kiếm/cung hai hướng. Môi trường Unity6000.5.9f1, Linux Editor, source nền5949a96 cùng thay đổi Task1 trong working tree; package/settings người dùng cập nhật trước task được giữ nguyên, phiên bản theo manifest/lockfile. Kết quả này chỉ bổ sung bằng chứng hẹp bên dưới, chưa pass P01/P02/P03.

- Import giữ nguyên kích thước bốn texture;31 sprite refs, đúng PPU96/Bottom-Center/Point/Full Rect, không nén/mipmap/Read-Write.
- Tám ảnh Unity render192×192: P00/P01 × kiếm/cung × trái/phải khớp từng pixel RGBA với composition từ atlas/metadata đã duyệt. Tilemap24×16 ô render1728×1152 khớp từng pixel RGB với crop nguồn Rừng trúc Utra.
- 20 lần lấy mẫu clip tại0 /0,49 /0,5 /1,49 /1,5 giây kiểm đổi pose, đầu/carry hạ1px cùng phase, chân và root scale giữ nguyên. Một Animator/clip điều khiển các phần trên mỗi actor; kiểm bốn Animator tiến clock thực trong Play Mode, Console lúc kiểm có0 warning/error.
- Raycast sàn tạiY≈2,25 và mặt cầuY8,25; xác nhận PlatformEffector2D bật one-way. Chưa có actor physics để kiểm nhảy/drop.
- `python3 .agents/skills/unity-csharp-scripting/scripts/check_unity_project.py apps/game-unity`:0 errors/0 warnings trên126 file. `python3 tools/check_doc_links.py` không có link/anchor hỏng. `git diff --check` toàn working tree báo trailing whitespace trong `ProjectSettings.asset` từ thay đổi reload có trước task; chưa sửa phần đó.

Ảnh/report nằm ngoài Git tại `artifacts/character-bamboo/verification.json` và PNG cùng folder. Chưa kiểm movement/camera follow, action/quái/combat, các đầu/bộ thân khác, đổi Giáp hoặc online; độ đọc/tỷ lệ/cảm giác vẫn chờ người dùng tự kiểm. Task1 không có script gameplay mới để suy thành production base.

**Bổ sung reference NSO cùng ngày:** thêm bộ trắng upper1/lower0/head23 cạnh bốn mẫu HVL, cùng PPU96/root world/camera và nhịp review500/1000ms. Giữ nguyên pixel/offset nguồn, gồm P01 nâng upper/head/carry3px và đáy raster thấp hơn source root3px. Tám render NSO P00/P01 × kiếm/cung × hai hướng khớp từng pixel RGBA với `build.actor/compose` nguồn; report ngoài Git tại `artifacts/character-bamboo/nso-verification.json`. Đây là comparison fixture, chưa chứng minh tỷ lệ hoặc movement HVL đã nghiệm thu.

Khi kiểm hai bộ cùng chạy, phát hiện clip HVL dài1,6s vì PPtr sprite key tại1,5s được Unity giữ thêm một frame10fps. Đã bỏ key sprite kết thừa, giữ hai key P00/P01 và giới hạn loop1,5s; không đổi artwork/offset. Bốn clip hiện đều dài1,5s; tám Animator được kiểm cùng pha qua nhiều vòng. Regression28 lần lấy mẫu Animator tại0 /0,49 /0,5 /1,49 /1,5 /3 /30,51s kiểm cả biên loop và sau20 vòng, đúng sprite/head/lower theo từng bộ. Đây là bổ sung kiểm timing cho record Task1 ban đầu; riêng SampleAnimation ở clip endpoint không đủ chứng minh chu kỳ thực.

<a id="bamboo-task2-evidence"></a>

**Subset Task2 — full map/movement/DEV ngày2026-11-12:** cùng Editor6000.5.9f1/Linux, nền5949a96 cộng working tree Task1–2; Input System1.20.0, Cinemachine3.1.7, URP17.6.0 theo manifest/lockfile đang cài. [Mẫu gameplay chuẩn](gameplay-template.md), [ngoại lệ collision được nhóm trưởng duyệt](../02-technical/gameplay-runtime.md#bamboo-nso-reference-collision).

- Native Tilemaps giữ đủ80×16 ô/60×12u. Full render5760×1152 khớp pixel ngoài bốn ô hồ;1924 pixel trong vùng alpha nước khác phép blend GPU/Pillow, PNG/ma trận/placement không thay. Chưa animation nước/nền xa/parallax.
**Rà art 2026-11-30:** H06 thay H05 và làm mặc định theo [nguồn đầu hiện hành](../../art/characters/player/source.md). Các số432 render/33 PlayMode bên dưới là bằng chứng lịch sử với roster cũ, không là kết quả chạy lại cho H06. Đợt H06 dùng regression art/căn cổ, kiểm vị trí render trong sân thử và Console; icon inventory chưa gắn UI.

-432 native render192×192:4 bộ×H01/H04/H05×9 pose(P00–P07/P12)×kiếm/cung×hai hướng khớp RGBA với source. Một presenter và một clock ghép đầu, bộ thân và vũ khí. Phần action/death nằm ngoài lượt render này.
- Unity Test Runner **PlayMode33/33 pass** sau lượt sửa đầu/mép/jump, assembly `HuyenLo.BambooProbe.Tests`: tap/0,26s short hold; hold/relaxed second press/shared one-shot; apex/fall/closed-window/ceiling; coyote/landing buffer; Drop priority/restore/multiple actors and platforms; directional wall exit; natural-top upward passage và bridge-only Drop; tốc3× không đổi apex. Regression gồm đổi hướng/nhả phím trên không, gravity đều qua apex, viewport rộng, lia theo facing không snap, giữ/nhấn hai lần sớm–muộn, bấm dồn và chạy rồi dừng sát mép hai phía. Ba kiểm mới đầu tiên đã fail trên bản cũ trước khi sửa. Tất cả dùng Physics2D; không fake grounded bằng ảnh.
- Scene checks gồm raycasts đối chiếu top/left/right/water của toàn1.280 ô với layout và bảng flags atlas1, keyboard Input System arrows-only/focus loss, DEV capture/reset/checkpoint, real bridge ascent/Drop và camera. Cú lên cầu từY5,25 đạt apex8,389584u với một extension rồi đứng8,25; Drop về5,25. Camera mới rộng20u tại16:9, short-hop drift0,019823u trong fixture; high ascent reveal trước landing, long fall theo xuống trước landing và giữ actor trong view. Khi quay đầu, bước camera lớn nhất0,897564u/render frame ở lượt kiểm này; không là giới hạn FPS hay cam kết ở mọi tải máy. Các số chỉ mô tả numerical fixture, chưa chứng minh feel/pixel stability ở mọi màn hình.
- Đã sửa false ceiling: Physics2D effector có thể trả contact khi actor xuyên lên; đóng window theo resolved vy thay vì chỉ thấy normal dưới mặt one-way. Extension hiện thêm khoảng1,2u độ cao qua cùng một energy increment, không cộng cố định6u/s: trong fixture giữ đạt3,142960u, nhấn lần hai ở các tick2/5/8/12/16 đạt3,142960–3,171454u. Trước sửa, nhấn sớm đạt4,937711u còn giữ3,257710u. Bấm dồn không stack; press lúc ascent không queue thêm Stage1. Collider đáy phẳng thay capsule; fixture đứng/chạy rồi nhả sát hai mép giữ độ cao trong±0,03u, bản capsule trước tụt0,092356u. Không dịch collider map cho vừa jump.
- Regression Art chạy lại29/29 pass, gồm giới hạn X đầu Võ Phục≤2 px trong vòng chạy; catalog Unity khớp108 head offsets từ atlas nguồn,24 carry offsets Idle/Fall từ placements, PPU96 và pivot thân. Võ Phục revision9 sửa correction X chín head/pose entries ở P02–P04 để vòng P02–P06 bớt giật; PNG thân/đầu/vũ khí nguyên byte. Rerender432 composition so với source revision9/shared approved heads. GUID/meta checker225 file sau test cleanup:0 errors/0 warnings. Source packages/settings/Roslyn của người dùng giữ nguyên. Captures/reports ngoài Git: `artifacts/character-bamboo/task2/verification.json`, `playmode-results.json` (bản đầu), `camera-movement-revision-results.json` (lượt camera), `head-edge-jump-revision-results.json` (33 checks mới), `r9-composition-verification.json`, full-map và432 PNG.

**Chưa nghiệm thu:** người dùng review phím thật/feel ở tốc thường, full traversal không teleport,12 tổ hợp khi chạy/nhảy tại representative resolution,30/60/120 render FPS, shimmer và exact NSO live-client parity; mob/combat, đổi bộ thân theo ô Giáp, nhiều client/Dedicated/backend. JUMP/CAM/PHY gates tổng thể vẫn chưa pass. DEV là công cụ probe, không production UI kit, không lưu progression.

<a id="bamboo-task3-evidence"></a>

**Record Task3 — hai mẫu quái NSO178/222,2026-11-12**

Unity6000.5.9f1/Linux, cùng scene movement Task2, baseline HEAD5949a96 và thay đổi local chưa commit. Hai prefab reference ở khu Chân bậc; DEV chọn mẫu/mode, đảo hướng, bước pose, dịch player tới vị trí đứng cạnh mẫu và reset. Bảng DEV tiếp tục cho world input; mất focus vẫn xóa input.

- `python -B art-source/mobs/nso-probe/export.py --verify`: hai PNG,20 pose có RGBA khớp compositor Art, origin/canvas và source/output hashes; bản Unity cùng byte với export. Đây là so asset, không phải20 screenshot render GPU.
- Assembly `HuyenLo.BambooProbe.Tests`:35/35 PlayMode checks pass, gồm hai ca mới cho definition/sequence/pivot PPU96,20 pose, hướng/patrol, reset, root không bị presentation di chuyển và không collider/Rigidbody trên mẫu. Sau chỉnh nút dịch chuyển để player không chồng222, chạy lại hai ca mob:2/2 pass, gồm đứng đất tạiX36,75. Report local `artifacts/character-bamboo/task3/playmode-results.json` và `mob-focused-results.json`.
- GUID/meta checker244 file:0 errors/0 warnings. Compile không có lỗi C#. Console có thông báo `NoSubscription` của Unity AI Generators, không từ presenter/task này; không dùng generation. Đã xem Game View cả hai mẫu và player ở tỷ lệ thật; screenshot local tại `artifacts/character-bamboo/task3/`.

**Giới hạn:**100ms/sample là review timing, patrol±1u là trình diễn visual trên đoạn phẳng, không AI/physics NSO. Mode phản ứng giữ pose để soi, chưa có Hit/Death lifecycle; chưa target impact/projectile/damage/loot/Dedicated/backend. Tỷ lệ222 giữ nguyên nguồn lớn hơn player, chưa chốt scale normal Huyền Lộ. Chưa kiểm feel30/60/120FPS, client NSO chạy thật hoặc nghiệm thu artwork/P05/P06 production.

| Nhóm kiểm | Coverage tối thiểu / kết quả cần ghi |
| --- | --- |
| Alignment | Võ Phục và Hắc Giáp dùng chung Head/Weapon theo [Art probe](../03-art/art-and-visual-production.md#first-art-probe). Kiểm hai hướng, cổ, tay nắm, vạt áo, chân và overlap; mở rộng sang Xích Diệm/Kim Long ở phase rộng |
| Transition | Idle→Run, Run→Jump, Jump→Fall, Idle/Run→Attack và repeated S2; parts/anchors/order cùng sample, không trượt gear/nhảy pivot/reset phase. Air policy đúng configuration đang probe, không mở S2/S3 air |
| Weapon / facing | Sword và Bow dùng cùng Master Pose Schema và proportions; một Weapon Visual Set chuyển Stowed/Back→Active/Grip→Stowed/Back, grip/nock và correction ở Left/Right. Không double weapon/đảo sai tay/bao; asymmetry được kê trong manifest |
| Asset roles / reuse | UI icons không là actor fragments; tắt skill VFX vẫn ghép equipment đúng. Manifest phân biệt 26 Logical Timeline Samples coverage với unique/reused raster, sample→PoseKey→Pose Fragment mapping, offsets/socket-only, corrections/Render Slices; thiếu required mapping có diagnostic/fallback đã kiểm |
| Swap / revision / lifecycle | Mặc Giáp đổi cả Body Visual Set và tháo về Võ Phục tại phase gameplay cho phép. Current timeline sample/PoseKeys/action không restart hoặc đổi do equip; channels không liên quan không reset. Refs/sockets/order không lẫn revisions. Load A trễ sau equip B/unequip, death/map/reset/pool reuse hoặc preview mới không ghi đè state mới. Action weapon snapshot giữ; local fixture không thay P12 network validation |
| Sorting / import | Đúng source density/canvas/PPU và đổi pixel→world một lần; world geometry không phóng×3. Head trên Body, Back/Hand chỉ một representation. Hai actor overlap, wide sleeves, long robe edge, hair overlap và bow front hand/weapon grip, telegraph/foreground; import/crop/atlas không đổi pivot/anchors hoặc bleed. Ghi chosen method, renderer setup và profile/clock/visual revision, không hứa fixed draw calls |
| Cast / travel / target | Từng skill ở Ground và air khi gameplay cho phép: source FX bám pose/caster, projectile xuất đúng nock/grip rồi hướng tới display anchor theo silhouette, impact/status gắn actual target/life theo result clock. Cung bắn chéo tới quái dưới đất, không nâng quái/dựng bục giả hoặc dùng ring theo người làm target impact. Giữ đuôi động tác/recovery, không idle/thu tay sớm; đổi/ẩn visual không đổi outcomes. Asset mượn phải retime/reanchor đúng profile Huyền Lộ, không mang offset lỗi/empty Fly hoặc tick NSO thành luật |

P15 chỉ chốt measured raster/reuse/effort sau coverage trên; ghi pose/combination chưa thử, asset pass/fail và giờ QA/rework, không gọi một outfit vừa khít là mọi tổ hợp PASS.

DoD là chất lượng asset probe. “Có PNG” hoặc “build chạy” chưa nghiệm thu art/UX toàn game.

| Ca | Nội dung phải thử | Dấu hiệu đủ để ra quyết định |
| --- | --- | --- |
| P01 Modular player | Early subset theo [Art probe](../03-art/art-and-visual-production.md#first-art-probe): 3/4 Idle Left/Right/side Run/Jump/Fall, action/recovery, carry, player shadow, Võ Phục ↔ Hắc Giáp để kiểm swap/unequip. Thêm Xích Diệm/Kim Long ở phase rộng | Không hở thân/grip sai/nhảy pivot/jitter; thử stop ngay/delay, focus-only/repeated S2; shadow hide gear và reset đúng life. Manifest unique/reuse/socket/VFX/optional, kiểm 26 Logical Timeline Samples và unique raster mapping và delta 3/4-facing/class/airborne |
| P02 Hai Sword cùng action | Mộc và Huyền Ấn dùng cùng track Attack; hai Kiếm class khác band dùng cùng Skill; thử swap giữa action hợp lệ | Đúng cây ở cả Back/Hand/release, không duplicate/ghost hoặc sprite Common baked; socket/góc raster đủ; visual snapshot không morph sai; không cấp skill class cho Tân Lữ chỉ để test Mộc |
| P03 Bow | Ít nhất hai band rest/draw/release/Skill, S1 và triple | Back silhouette/canvas đọc được, tay/string/arrow nock khớp; spawn đúng timeline, ba tên một cast; quyết có partial-draw thêm và logical hit/visual timing contract |
| P04 Multi-target | Primary-proximity Kiếm3/5, Huyền Băng Tiễn 1+4, spreadA/B/C–A/B/A–A/A/A, no-target/invalid; C1/C2/LoS A/B | Impact cùng phase resolve của profile, spread ba tên một cast, không chain giả; không double status/impact/projectile |
| P05 Hit không stun | Early Nấm + Sói low-raster presentation theo protocol dưới; full mỗi rig Idle/Move/Windup/Attack/Ranged sau gates; Freeze trước/sau release, lethal | Idle/Move có Hit pose ngắn và trở lại đúng current phase; active action giữ pose/clock, không restart/hit trễ vì Hit; anticipation/facing/impact đọc đúng clock, không gameplay state phụ thuộc clip; CC server cancel unresolved đúng life, resolved result bất biến, Death thắng stale Hit |
| P05R Ranged mỗi rig | Reference đã nhân từ Nấm53/Lực Sĩ203 sang bảy normal và hai PA Boss: gần/xa/hai hướng, gesture→release→impact. Kiểm đầu vàng đúng cỡ + dư ảnh đứng tại vị trí cũ/tan hết; tay/chân/vũ khí/aura không chuyển sang target; FX-only pose không làm mất body; đòn vung không bị crop/nhầm layer. Chạy Unity cùng sàn/chéo tầng; 1/2/4 quái có cả hàng sau bắn; Kiếm/Cung, LoS A/B, ngoài tầm/vertical/leash, Freeze/death/Return trước-sau resolve và callback cũ | Một interval/action, không damage từ projectile collider/AnimationEvent; không Return chỉ vì thiếu walk path khi còn ranged hợp lệ; không đổi target/life do hình, không phát FX trúng quanh caster. Đo áp lực/DPS thực trước chốt range/cadence. GIF reference chưa là runtime pass |
| P06 Death/corpse | Early Nấm + Sói, rồi Ground/Ong/Boss theo gates; chết ở ledge, late viewer, ACK chậm/retry, normal respawn 25 s | Normal bật/nảy/văng/rơi ra khung, không fade tại chỗ; thử hai facing và quái bay; Dummy Break/Boss bespoke khác normal; corpse không target/collider/AI, loot đứng được, timer từ death không từ clip/ACK, đời mới không nhận effect cũ |
| P07 Dummy online | Q3 bốn kills/năm placements3+2, repeated respawned slot; Q6 S1→Food refill/full-MP reject nhưng vẫn turn-in, không spam; contextual thiếu MP/use riêng; hai Lv3, Lv3+20, 3–4 requesters | Không mandatory wait/unique slots, HP60/timer25s/credit≥20% đúng life; một Dummy identity; onboarding không block Q6, đo contention trước đổi timer |
| P08 Terrain room | Editor/Tile Palette representative room → Client/Local → Dedicated tại G-N theo protocol dưới; bốn grammar/decor đúng role | MapId/revision/surfaces/anchors không lệch; người chưa biết collider đoán đúng; cosmetic replacement không đổi geometry, không slope/climb/natural one-way/floating bars; hai actor đi qua mép độc lập |
| P09 Công trình | Cùng source P08: surfaces/routes, SpawnSlots/HomeRegion/WalkRegion, NPC/exits/required landmarks; Ong/chase/leash/Return/Kiếm/Cung, cả bảy ranged bindings, bắt đầu fixture Nấm/Sói | Round-trip regions/markers đúng, validator tìm lỗi seed; ground không stuck/spawn trên không/jump/drop/perch spam; flying ở vùng hợp lệ, kite hợp lệ; LoS A/B còn probe |
| P10 Nước | Puddle base/front, thác seam, actor dưới nước/đi trên cầu, cả facing | Front chỉ che chân, không telegraph; bridge không splash, không thay physics; quyết sprite/particle reuse |
| P11 UI kit | PC rộng: chọn A/B trong túi/rương/shop, chọn ô đang đeo, chọn current/target/preview của Enhance/Transfer; panel phải liền khung đổi đúng món/vai trò, chữ dài cuộn được. Inventory/Storage/Shop cùng kit, sáu RPG views, text Việt; Select→Execute, pending đổi selection, Q1 khu NPC/Q3 Bách/Q6 mentor | Chọn/xem không tự dùng/đeo/bán/nâng cấp; snapshot đổi không hiện món ở vị trí cũ. Select không cast/cost/approach, S2 selected/execution cue rõ; modal không lọt input, glyph không khóa proposal key; rarity/band/+level và error khác RNG fail |
| P12 Online presentation | Hai Client Dedicated tối thiểu; thêm 4+, RTT 0/100/200 ms/jitter/loss; player chết khi người khác đánh target; presentation-independence fixture dưới | Thử anticipation A11 nếu chọn; một effect/result, HP focus hợp lệ tiếp tục cập nhật, same-slot respawn xóa life cũ, map/reconnect không replay reward; disable/replace visual không đổi authority outcome |
| P13 Combat/balance | Intervals/timing control; Lv 5/10/17, MP zero-INT/cân bằng, TTK solo/cụm và PvP Food/quota | Ghi số Novice/S1/S2/S3 casts, thời gian chờ MP, proc/TTK/visual travel; đổi một nhóm số mỗi lượt, chạy lại model sau khi timeline thay |
| P14 Boss/camera | Telegraph 0,5/1,0/1,2 s, ba landing zones, Cuồng dưới 30%, Slow, nhiều VFX/người | Telegraph không bị che/cắt hoặc time-stretch, đọc/né bằng movement hiện có; camera/zoom đọc được range |
| P15 Chi phí slice | Một outfit family, Kiếm/Cung, mob theo capability được chọn và room/UI nhập hoàn chỉnh | Kê ảnh tự vẽ/modified/borrowed-demo, mới/reuse/variant/setup và giờ thật; danh sách nguồn/nơi dùng/phần cần thay. Không nhân frame count chưa kiểm hoặc tính art mượn là art tự vẽ |

<a id="map-mob-vfx-validation"></a>

**P08/P09 map authoring round-trip — CHƯA CHẠY:** dựng một representative farm room bằng [Editor source/markers](../02-technical/gameplay-runtime.md#map-authoring-pipeline), Tile Palette Ground + structural OneWay + simple background/decor, SafeAnchor, exits, SpawnSlots/Home/WalkRegions và approved landmarks/NPC markers cần thiết.

Validate, refresh derived data nếu dùng bake; so source → Client/Local runtime → Dedicated runtime: same MapId/revision, solid/one-way surfaces/collision, SafeAnchor, exits/destinations, slots, regions, required landmarks. Local evidence ở Pha R/G-B/G-L; Dedicated + ≥2 client mới chứng minh phần G-N, không gọi round-trip hoàn thành từ local-only. Arena dùng Match spawn theo owner, không áp farm SafeAnchor.

Thay visual tile/decor cùng logical contract và tắt background/ambient: geometry/markers/route không đổi ngoài semantic edit chủ động. Seed từng lỗi validator theo Runtime rồi lưu diagnostic tới object/ID: duplicates, invalid ground/flying slot/group/region/MobDefinition, unsafe anchor, missing exit/NPC/approved quest landmark, unwanted collider, natural OneWay/structural cue, Boss exclusion, stale bake.

Cue/readability cần người xem camera, không chỉ auto-validator pass. Q2 item/source/route đã duyệt, geometry/bindings phải validate; Q11 targets/maps/order/endpoint chưa duyệt ghi unresolved, không tự chọn để test xanh. Scenario farm room không chứng minh toàn tám map hoặc quest route.

**P05/P06 low-raster mob — CHƯA CHẠY:** Nấm Yêu + Sói dùng minimal [Mob Visual Definitions](../02-technical/gameplay-runtime.md#mob-visual-definition), body-raster target khởi điểm ở [Art](../03-art/art-and-visual-production.md#mob-visual). Kiểm Idle rõ, Move không quá trượt/cứng, anticipation/attack dễ nhận, hit feedback/impact đúng clock, Death khác bug despawn, facing đúng và no gameplay state phụ thuộc clip.

Thử Linh overlay bằng Trúc Giáp Thú Lv8 fixture body131 riêng, giữ gameplay modifier hiện hành; Nấm Lv2/Sương Lang Lv4 không được natural Linh. Kê unique/reused rasters và giờ QA; acceptance **không phải ≤8 PNG**. Thiếu readability thì ghi đúng pose/feedback cần thêm, không tăng mọi state theo template cố định. Ong/Boss/full roster tiếp tục phase sau, Boss không áp normal budget.

**P04/P12 presentation independence — CHƯA CHẠY, architecture acceptance riêng art quality:** replay cùng canonical gameplay/definition revision, seed/RNG stream và accepted intent/clock fixture; lần lượt disable rồi replace projectile sprite, main/impact/status/ambient VFX.

So authoritative target set/IDs/lives/hit indices, damage/status results, range eligibility/CD, death và loot payload/receipts: phải tương đương; không lấy UUID/time khởi chạy ngẫu nhiên làm outcome difference. Seed/harness/setup phải kiểm soát randomness và scheduling, không so hai lượt farm tự do. Local kiểm boundary trước; Dedicated P12 ở G-N kiểm authority artifact/network lifecycle.

Visual disabled pass không chứng minh art readable; cùng casts cần review hình/clock riêng khi bật lại.

Ghi build/Editor/packages, camera scale, máy và seed/fixture; một ca chạy mượt chưa chứng minh capacity. Pose khó đọc thì sửa art/timing hình ảnh; đổi hit/spawn/CD/collider/loot position/timer phải đi đúng owner và kiểm lại ca phụ thuộc. Các phép thử không tự khóa số đề xuất trong file.

Dev Mode phục vụ test nhanh, không là UI production hoặc evidence fresh-run; route canonical Q1–Q12 vẫn thật theo design owner/Technical/Roadmap.

<a id="revision-validation"></a>

## Các phép kiểm bắt buộc

Đây là những dependency để đóng gate triển khai, không phải sổ quyết định mới. Kết quả cũ chỉ chứng minh revision cũ; tất cả dòng dưới **chưa có bằng chứng runtime theo revision mới**. Các số TUNABLE và phần OPEN phải được ghi cùng setup để người review biết đang thử giả định nào.

| Nội dung cần kiểm | Kết quả đủ để review | Gate phụ thuộc |
| --- | --- | --- |
| Controls và PrimaryAction (combat branch) | Phím mũi tên điều khiển movement. 1/2/3 chỉ chọn, không tiếp cận/cast/tiêu MP/đặt CD. Execute riêng tạo lệnh một lần; đổi slot không sửa snapshot đã có. Kiểm giữ phím, pending/buffer, hủy lệnh và lúc tới tầm; log/video ghi bindings cùng review bàn phím/chuột. Đề xuất E PrimaryAction/4–5 Potion/R Food/I menu còn TUNABLE, exact keys OPEN | G-B/G-L; G-N kiểm intent qua mạng |
| Focus khi chết và HP observer | Người chơi chết hủy lệnh combat nhưng giữ focus hợp lệ, marker và HP hiện tại/tối đa; HP vẫn cập nhật khi người khác đánh target. Target chết, despawn, sai life/map hoặc hết điều kiện giữ phải xóa focus đúng. Respawn cùng slot không kế thừa focus đời cũ | G-L; G-N với ≥2 client |
| Tự đánh opt-in / Cung trên không | Mặc định tay/giữ Execute không repeat; Tại chỗ không tự đi; Tiếp cận cùng nền qua cùng validation/MP/CD/lock. Move/Esc/Execute/UI/focus loss/death/reset/thiếuMP và approach timeout dừng; không retry/auto skill rotation. Cung S2/S3 bắn khi nhảy/rơi, đúng pose Fly dự phòng, origin/range/status và gravity; secondary status roll riêng, AAA cache fail | G-L Arena; G-N cần kiểm nhiều client/latency, không suy online từ local |
| Cadence và vai trò S1/S2/S3 | Baseline TUNABLE: S1 0,60 s/2 MP, S2 0,90 s/3 MP, S3 6 s/16 MP; Cung S2 0,70/0,60/0,50 power. Kiểm S2 dùng thường xuyên để farm, thời gian khóa hành động, lúc resolve, đánh nhóm/trạng thái, mức tiêu và hồi MP, TTK. Không thêm đòn thường 0 MP sau chọn phái | G-L cho phần Kiếm đã có; G-C/F cho skill và hai phái đầy đủ |
| HP và gear mới | So hai phái ở cùng cấp/trang bị/điểm, chọn phái đúng Lv5 và chọn muộn. Cung tăng +8 HP/level sau ClassChosenLevel thực là baseline TUNABLE; HP không tụt khi chọn phái, VIT vẫn +8. Hướng ba slot HP/ba slot MP cần tính lại qua rarity/enhance/chuyển giao với các giá trị TUNABLE. Kết quả sustain/Boss cũ không pass giá trị mới | G-B/D kiểm dữ liệu và transaction; G-C/F kiểm balance |
| Density / topology | Author theo [World candidate manifest](../01-design/world-and-content.md); giữ quest anchors và Boss exclusion. Đo nhiều tầng, independent aggro/crowd/Return và contention trước capacity claim | G-L/G-N/G-C; chưa chạy |
| Địa hình và kiểm thử 8 map | Đất/đá tự nhiên là khối solid dày, mặt đi ngang/mặt đứng trực giao; không mặt đi dốc/ramp/tam giác, đất one-way hay cơ chế leo. One-way hiếm chỉ ở kết cấu mỏng nhân tạo có chống đỡ rõ ràng. Kiểm thử nhảy/rơi qua mép/EdgeExit chống giật lặp chuyển cảnh (anti-pingpong transition); kiểm thử nước nông làm chậm nhẹ khi chân tiếp xúc và không làm chậm khi đi trên cầu gỗ/trên không; kiểm tra 8 MapRoots không chồng lấn collider; kiểm tra BossCombatArea cấm tuyệt đối quái thường; GroundMelee không rơi/nhảy/drop giữa tầng | G-L trước G-N; G-C kiểm phần map mở thêm |
| NPC và tuyến chọn phái | Bảy NPC ở khu chức năng (Lâm Bá, Yên Thảo, Bách Luyện, Mộc An, Phong Du, Diệp Lam, Hạo Vũ). Q3 tại Bách Luyện; Q6 Lâm Bá giới thiệu, talk cả hai mentor rồi nhập phái và trả tại mentor phái đã chọn; Q10–Q12 Lâm Bá, Tẩy Mạch tại Mộc An. Người chơi tự tháo/mặc/học/dùng đồ; kiểm từ chối, retry và túi đầy, không dùng preset để bỏ bước | G-B review định nghĩa; G-L Q1–Q6; G-C/G-T hai route |
| Full quest definitions và fresh-run | Đủ Q1–Q12 definitions và tuyến production thật; giữ IDs/anchors/nguồn credit ổn định. Q9 tùy chọn có ca online riêng. Mỗi phái có route fresh hợp lệ với hành động, thưởng và mở khóa thật; không chỉ đặt tracker hoặc dùng dev tool hoàn thành prerequisite | G-B về schema/definition; G-C/G-T về tuyến đầy đủ |
| Rig/UI và độ đọc theo luật mới | Slot được chọn đọc rõ và độc lập hành động đang chạy; S2 có feedback đủ đọc ở nhịp mới; HUD vẫn hiện focus khi chết. Kiểm pose/socket/terrain/crowd trong room thật; chưa giải A01/A02/A12/A14 thì chưa nhân family dựa trên giả định | G-L với mẫu nhỏ; G-C/F trước mở rộng hình ảnh |

<a id="dev-speed-acceptance"></a>

<a id="dev-speed-và-acceptance-evidence"></a>

## Phân biệt chạy nhanh để phát triển và chạy nghiệm thu

[Dev Mode trong Technical](../02-technical/gameplay-runtime.md#dev-mode) là tooling dev-only để rút thời gian thử: đặt level/quest/class, hoàn thành prerequisite, cấp item/skill, teleport tới marker đã author, reset encounter/group/Boss hoặc force Linh Biến. Nó không thuộc UI production cho người chơi, không lưu như tiến trình hợp lệ và không bypass authority release. Kết quả có preset phải ghi là fixture/probe.

**DEV SPEED** cho phép đi thẳng tới tình huống để tìm lỗi và so phương án. **ACCEPTANCE EVIDENCE** chứng minh người chơi thực hiện được hành trình bằng các hành động hợp lệ. Ca dùng preset có thể pass kiểm kỹ thuật hẹp, nhưng không pass fresh-run route.

G-L cần fresh-run Q1–Q6 của Kiếm từ trạng thái đầu hợp lệ. G-C/G-T cần fresh-run **toàn Q1–Q12 cho từng phái Kiếm và Cung**, từ tạo/chọn nhân vật tới chọn phái, nhận/trả quest, gear/skill/supply và Boss/credit đúng tuyến. Q9 optional không chặn truyện chính; phải có ca PvP/Q9 riêng để nghiệm thu hệ đó. Không dùng SetQuestState/GiveItem/CompletePrerequisite/teleport dev để thay bước trong bằng chứng route.

Kiểm retry/recovery có setup riêng và phải phân biệt với video hành trình fresh.

Mỗi hồ sơ cần ghi revision/build, phái, trạng thái khởi đầu, bindings/setup, log kết quả authority và video/phần review ở tốc độ thường. Ghi rõ bước nào đã quan sát và gate nào còn thiếu. Automation bổ trợ kiểm logic; cảm giác điều khiển, layout và usability vẫn cần review của người chơi.

<a id="early-two-class-probe"></a>

<a id="early-minimal-kiếm-và-cung--trước-production-rộng"></a>

## Kiểm mẫu Kiếm và Cung tối thiểu

**Chưa chạy.** Minimal player 3/4 Idle Left/Right/side/carry/shadow và swap pose-indexed visual sets theo [Art owner](../03-art/art-and-visual-production.md#first-art-probe), trước khi vẽ đủ ba bands; P01 local fixture không thay P12 duplicate/late/stale/reconnect/death authority evidence mạng. Dùng cùng scene scale/movement/collider và fixture revision cho hai phái.

Kiếm: movement/select/Execute/S1 + **S2 A/B ngang ưu tiên Cung S2**, primary-proximity3, S3 fixture và socket/timing. Cung: movement/select/Execute/S1 + S2 Spread hiện hành, range/focus/kite và bow socket/draw-release.

Đo acceleration/deceleration, jump/coyote/buffer, air policy, target switch và pending, animation khớp action clock, MP sustain/Food. Chạy 1/3/4 targets, có damage **gây và nhận**, no-Food/expiry/gear-lag và quay đầu/đổi tầng/Return. S2/S3 air permission giữ OPEN, ghi rõ thử policy nào. Capture build/revision, bindings, fixture, logs và video tốc độ thường; người thật review rollover/feel/usability.

Automation không pass cảm giác tay.

<a id="potion-acceptance"></a>

## POT-01 — realtime, durability và outage acceptance

Inject backend latency khi một hit sắp lethal: heal timing phải theo server acceptance, không theo ACK. Log command/tick/effect/HP-before-after/consume/quota/checkpoint sequences. Cùng-tick hit/Potion cần deterministic ordering được review.

Replay/lost ACK, double input, Food tick xen giữa, death sau heal, periodic checkpoint đến trễ, logout/transition, resume và stale generation: chỉ một consume/effect/quota/Used credit. Arena không ghi combat HP vào pre-Arena checkpoint.

Process crash **sau accepted heal trước durable handoff**, restart/rejoin lặp lại và timeout trước/sau commit là ca bắt buộc. Nếu debit mất/hoàn bình lặp vô hạn thì fail G-D/G-T; queue RAM không đủ. Thử pending budget/lease expiry/definite reject, đảm bảo fail-closed admission mới và không rollback tick đã accepted.

Giới hạn khôi phục khi tiến trình dừng và thứ tự ghi được mô tả tại [hợp đồng Online](../02-technical/online-and-persistence.md#potion-durability).

## Q8-01 — natural hunt / contribution / population, CHƯA CHẠY

Kiểm tra mốc khởi tạo mỗi loài đủ điều kiện và tỉ lệ 2% mỗi lần sinh ngẫu nhiên từ cấp 8 theo [quy tắc quái](../01-design/world-and-content.md#world-farm). Normal slot/Return/rootwake/reconnect cùng life không reroll. Online không dành riêng quái cho Q8. Kiểm tra riêng hỗ trợ Q8 Offline sau 8 lần hạ đúng loài. TA4 chỉ normal pocket. Giữ Ong Linh sống để đo thiếu Trúc Giáp Thú Linh Biến, không kỳ vọng quest admission guarantee hoặc demote. Dev Force fixture riêng không pass natural availability.

Q8 CollectDấu RNG trong group trước, owned đủ mới mở Kill1TrúcGiápYêuLinh; wrongidentity/normalvariant/prestep damage không credit, một death snapshot không credit stage vừa activate. N=1/2/3/4/>5 và gear-lag/outsider: đo qualifying eligible deaths, encounter/wait/credit distributions/tail, không giảm20% để demo pass. Một shared mob, regular loot≤1+Gold budget, personal right mỗi eligible recipient riêng.

Map Info ordinary/Linh subset chính xác0→1→0, không coords/pocket. Snapshot/mapchange/reconnect/late delta kiểm tại MI cases.

Record life/deathId, identity/variant/map, cap occupancy/due times, active group/ActualHpLost, RNG outcome success/failure, entitlement and receipts; lostACK/TTL/fullbag/rejoin/restart giữ committed result. Không queue age/quest retry spawn hoặc extra reward budget. Nếu natural hunt pacing không đạt, report OPEN rate/density/lifetime/progression dependency và evidence; không tự chọn fix gameplay.

<a id="balance-harness--yêu-cầu-tương-lai-chưa-triển-khai"></a>

## Yêu cầu bộ công cụ kiểm cân bằng — chưa triển khai

Harness phải có deterministic seeds, version/build/definition revision, command/setup/fixtures và artifact output lưu bền trong repo khi được phép triển khai sau. Dùng shared gameplay formulas hoặc parity test với runtime, không thêm formula authority thứ hai. Tách DERIVED, SIMULATION và runtime observations. Chỉ dùng kết quả đúng revision hiện hành.

Ma trận: Sword/Bow, balanced/extreme/no-INT/no-VIT/gear-lag/late class và rarity/enhancement; 1/3/4 mobs, Linh, Boss và PvP khi phù hợp. Báo TTK, damage dealt/received, MP used/remaining, Food/Potion sustain, EXP/hr, Gold/hr, wait/contention và death/run-back. Ghi positioning, hitbox-validity, travel/reaction/latency, uptime và pool-start assumptions.

Chưa có AI phản công thì không suy survivability; chưa có geometry thì không gọi TTK là actual gameplay.

Seed hoặc script tạm trong /tmp không phải reproducible evidence dài hạn. Phép tính chưa tái lập được không dùng để nghiệm thu.

<a id="consolidation-acceptance"></a>

<a id="consolidation-acceptance--production-gates-chưa-nghiệm-thu"></a>

## Đối chiếu các mốc chưa nghiệm thu

[Slice plan](roadmap.md#consolidation-slices) chọn checks theo phase. Stable counts Q3/Q4/Q5/Q12 và MobIdentity theo design owner; collection dùng RNG outcomes và bound rights. Q2 content/Q6 non-blocking onboarding đã được duyệt; Q2 geometry/schema/TTL/26-sample→PoseKey/raster mapping và bounds/LoS cần kiểm tại gate tương ứng.

| Probe | Setup/kết quả phải quan sát | Gate |
| --- | --- | --- |
| Inventory 60/stack | Reject món distinct thứ 61; full bag compatible merge; wrong binding/unique gear; numeric bound/checked cost/tampered quantity/split IDs; không reserve quest | G-B/L; G-D API/DB parity |
| Shared Shop UI | Catalog Buy/toàn bag Sell, disabled bound+reason, quantity/total, keyboard/mouse cùng command; viewport/focus 60 ô, Q4 sample Sell đúng Bách/step | P11/G-L; G-N snapshots |
| Two-Stage Jump / Fall / Camera | [JUMP-01..07/CAM-01..05](#movement-camera-acceptance); coyote/buffer chỉ Stage1, shared one-shot/no air jump; nhảy lên từ dưới, đứng yên hoặc đi qua mép; không natural one-way | PHY-01/G-L/N; local numerical probe không thay manual/network |
| Physical collection | Q8/Q10/Q11 material/restored grants Pending không possession; owner-only visual/RPC ACL; finite TTL/sourceMap re-offer không kill lại; compatible merge nhưng Q11 ba identities riêng | G-L fixture; G-C route/G-D durability |
| Full bag/net turn-in | Compatible claim vẫn fit ở 60/60; nếu không fit giữ Pending. Consume tạo chỗ cho reward; thiếu net capacity giữ toàn inputs/state, không partial | G-L/D |
| Reconnect/crash/replay | Crash trước/sau death/claim/turn-in commit; lost ACK/receipt query; old lease/generation, map/death/TTL/new session, N eligible/outsider; không duplicate grant/pile | G-N network; G-D real DB |
| Approved counts / identity credit | Matrix Q-F01..12; farm đúng identity ở group khác/map-of-quest khác khi player-mob sameMap. Wrong identity/reused rig/variant/special fail đúng predicate. Không whitelist DS/TA/XN/HT cho standard kill. Counts4/5/8/10+Boss giữ; Q8 Collect→Kill1Linh/Q10Collect/Q11restoration direction. Novice sustain và 2/3/4/>5 requesters contention/20%/ground readability | C0/G-L rồi QUEST-03/G-C/T; fixtures không pass route |
| Q2 journey | Vải Bọc Chuôi tại HV_Q2_SupplyRack đã duyệt; reason/destination/return rõ, Stage-1/optional Stage-2 traversal; full bag/TTL retry/consume thật; nối Q3/Q6 | G-B binding/blockout, G-L route |
| Q6/NPC context | Both-talk mọi thứ tự, class/mentor/grant/Arm atomic; selected/unselected mentor biết class sau Q6, không off-class manual. Turn-in không đợi MP use; Armed/Completed riêng, accepted MP consume+Complete một receipt; Tẩy Mạch ở Mộc An | G-L Sword/onboarding, G-C Cung/G-D receipts |
| Facing/26 samples/shadow | Stop giữ Left/Right, Idle 3/4 đọc mặt/áo; Run side, Jump/Fall riêng, dáng action theo phái; socket/mirror/asymmetry; 26 samples giữ/mapping PoseKey/raster OPEN; current player death, mob death giữ | P01/P03/G-L/N; A01/A02/A12 |

G-T cần fresh Q1–Q12 từng phái và ≥2 clients/backend thật; numerical fixtures không nghiệm thu production route.

<a id="movement-camera-acceptance"></a>

<a id="two-stage-jump--camera-acceptance--phy-01"></a>

## Kiểm nhảy hai giai đoạn và camera — PHY-01

Semantic owner: [Movement](../01-design/combat-and-character.md#movement-direction) và [Camera](../01-design/combat-and-character.md#movement-camera); integration/lifecycle theo [Runtime](../02-technical/gameplay-runtime.md#movement-feel). Record revision/Editor/packages/input profile, press/held/release times, current jump instance/consumed count, vy/apex/camera Y và exact tuning values.

Không gọi PASS chỉ vì compile. Numerical fixture không thay keyboard/feel, real staircase destination readability, animated-art pixel QA hoặc network authority acceptance.

Toàn bộ ca dưới **CHƯA CHẠY**; cột kiểm chứng mô tả phép đo cần triển khai.

| Case | Thao tác và acceptance | Kiểm chứng cần có |
| --- | --- | --- |
| JUMP-01 — Single tap | Tap ↑ nhanh: chỉ Stage1; apex baseline reproducible trong cùng setup/no ceiling; giữ sau landing không auto jump | Resolver + Physics2D fixture; manual keyboard/feel pending |
| JUMP-02 — Hold extension | Giữ có chủ ý liên tục qua threshold dài hơn, không frame đầu hoặc một lần giữ hơi lâu: một modest extension; apex cao hơn Stage1, không full second jump | Đếm extension và đo boost/apex; timings là probe |
| JUMP-03 — Relaxed second press | Tap/release rồi nhấn lần hai khi còn ascent margin, khi cửa sổ Stage2 còn mở: cùng policy với hold, không cộng hai lần | So ở cùng trigger tick; thời điểm boost khác có thể tạo apex hơi khác, không yêu cầu mọi hold/tap timing cùng apex |
| JUMP-04 — Near-apex second press | Second press khi đã sát apex/window đóng: không Stage2; press chậm nhưng còn đi lên rõ vẫn được Stage2 | Physics fixture so với Stage1 baseline; thêm boundary cases ở production |
| JUMP-05 — Press while falling | ↑ lúc falling: không air jump hoặc extension, không reset vy/jump life | Physics fixture kiểm vy trước/sau press |
| JUMP-06 — Hold + second tap | Hold đã consume Stage2, release/second tap khi còn ascent margin: không boost lần ba | Count một extension và so hold-only apex |
| JUMP-07 — Landing reset | Landing rồi jump mới: extension một lần lại hợp lệ; holding không tự tạo start | Hai jumps/hai landings/hai consumed transitions |
| JUMP-08 — Short hold | Giữ ↑ khoảng0.25s rồi thả: chỉ Stage1, không extension vô ý | So với single-tap baseline; physical keyboard/feel pending |
| JUMP-09 — Closed window stays closed | Sát apex đóng window; sau đó velocity dương lại do bounce/external force vẫn không mở lại extension | Resolver boundary/latched-window fixture |
| CAM-01 — Normal short jump | Short Stage1 hop: Y gần ổn định, không bob khó chịu; X follow liên tục | Numerical Y drift; motion/feel review pending |
| CAM-02 — High ascent | Stage2 tiến lên tầng cao: camera reveal/move up BEFORE landing, destination/platform đọc được | Numerical reveal khi còn ascending; real higher-platform destination/manual pending |
| CAM-03 — Long fall | Bắt đầu follow xuống trước landing và trước khi player mất khỏi safe view; không follow từng pixel ngay lúc rơi | Real Physics2D long-drop fixture; view margin invariant |
| CAM-04 — Multi-level staircase | Thấp → giữa → cao và ngược lại; vertical transition bắt đầu khi airborne, không đợi landing | Synthetic four-leg trajectory dùng real camera; collision/staircase route/feel manual pending |
| CAM-05 — Pixel stability | Representative resolution và [PPU Art](../03-art/art-and-visual-production.md#art-integration), chạy/nhảy với sprite/tile thật: không obvious shimmer/jitter do subpixel camera | Optional quantization grid invariant chỉ numerical; animated visual acceptance **CHƯA CHẠY**, snapping mặc định off |

**Coverage:** production cần kiểm coyote/buffer chỉ Stage1, đáp sàn một chiều và xuống qua mép, extension identity/stale/replay tại G-N; ceiling, render30/60/120 FPS, phím thật, Pixel Perfect shimmer, map staircase và ≥2 clients/backend trước nghiệm thu tương ứng. Preview/import/compile nền không thay các ca này.

<a id="recovery-combat-acceptance"></a>

<a id="recovery-combat-acceptance--15-ca-toàn-bộ-chưa-chạy"></a>

## Kiểm hồi quy chiến đấu — 15 ca chưa chạy

L = direction/values hiện hành; B = executor recommendation; O = policy/numeric OPEN. C0 trước real quest death credit; rerun G-N/G-D/G-C theo dependency. Ghi origin/primary/target lives, start/resolve set, index/power, profile/bounds/LoS, Evade/Crit/proc-cache, damage clock và VFX event IDs; không dùng screenshot effect làm bằng chứng target-set.

| ID / ca | Expected outcome và điểm còn mở | Gate / trạng thái |
| --- | --- | --- |
| C01 Một target | L S1 single; Kiếm S2/S3 một primary, Hàn không double primary, Bow S2 AAA ba indices một unique status roll | C0/G-C — CHƯA CHẠY |
| C02 Nhiều target quanh primary | L caps3/5/3indices/1+4, không thêm damage. B Kiếm/Huyền Băng Tiễn primary-first rồi near-primary/ID; C1/C2 biên và caster envelope phải log | C0/P04 — CHƯA CHẠY |
| C03 Sau lưng primary | L eligible secondary có thể hit dù ngoài slash. B query near-primary, impact đúng actual result | C0/P04 — CHƯA CHẠY |
| C04 Sau lưng player | O khuyến nghị no secondary front-filter C1/C2; test trong/ngoài bounds, ghi profile. Chưa kết luận policy cuối | C0/feel — CHƯA CHẠY |
| C05 Khác tầng | L không PlatformID gate; O trong/ngoài vertical1/1,3/3 và C1/C2; same surface ID không tự cho hit | C0/PHY-01 — CHƯA CHẠY |
| C06 Qua SolidWall | O A control vs B khuyến nghị chặn origin→primary/primary→secondary; Spread origin→each. One-way không chặn B; không collider VFX | C0/PHY-01 — CHƯA CHẠY |
| C07 Cùng identity khác group | L group không chặn damage; valid death có credit khi quest active/predicate/threshold, không giới hạn map-of-quest | C0→Slice5/6/G-N — CHƯA CHẠY |
| C08 Primary chết trước HitMoment | B Kiếm/S1 mất hit, Kiếm không lan; L Huyền Băng Tiễn không nổ; L Spread A indices mất, B/C hợp lệ vẫn hit; không refund/reacquire | C0/G-N — CHƯA CHẠY |
| C09 Secondary chết/đổi life | Không stale hit/status, không refill index/cap; respawned life không thay snapshot. B query Kiếm resolve chỉ lấy live eligible set trước apply | C0/G-N — CHƯA CHẠY |
| C10 Primary Evade | B Kiếm vẫn lan; L Huyền Băng Tiễn vẫn nổ, Spread mỗi hit roll; primary NÉ không wound/status, cache fail status trên AAA | C0/P04/G-C — CHƯA CHẠY |
| C11 Đổi focus/slot/gear | L pending focus change cancel; select-only không sửa intent đã chụp; accepted action giữ primary/SkillId/source/visual và timing | C0/G-L/N — CHƯA CHẠY |
| C12 Chạy tiếp khi pending | L suppress held-axis cũ, new movement/Jump cancel; arrival revalidate trước cost. No-target/out-of-range không credit/cost giả | C0/G-L/N — CHƯA CHẠY |
| C13 Nhiều player cùng hit | L server serializes life/death, mỗi ledger/receipt đúng recipient; ≥20% normal/≥10% Boss. No fixed-pair, >5 Q8 cohunters contribution/scarcity còn probe | C0 fixture→G-N/D — CHƯA CHẠY |
| C14 Boss sprite lớn và eligibility | O authored logical center metric/profiles; đổi sprite bounds không tăng reach; actual hurtbox data khác phải explicit. Boss telegraph/mob dodge geometry giữ | C0/P14/G-F — CHƯA CHẠY |
| C15 VFX tan sau damage | L damage/result clock không đợi fade/arrival callback; một main/action, impacts actual, status thật, retire/reconnect không replay | C0 minimal/P04/P12 — CHƯA CHẠY |

### Quest regression — Q-F01..12, toàn bộ CHƯA CHẠY

| Ca | Setup / expected theo matrix quest owner |
| --- | --- |
| Q-F01 | Q1 ba NPC khu dược/rèn/kho theo thứ tự; Intro/Accept/return/action receipt, replay không thưởng hai lần |
| Q-F02 | Q2 canonical Vải Bọc Chuôi/item_q2_grip_wrap tại HV_Q2_SupplyRack → personal ground/Pickup → Lâm Bá consume1/reward atomic; purpose/return rõ, Two-Stage Jump và đường về qua mép. Full bag/TTL/re-offer/fall/reconnect/replay không duplicate; content approved, geometry/route CHƯA CHẠY |
| Q-F03 | Q3 bốn qualifying life kills, năm slots3+2; kill lại respawned slot tính, không chờ bắt buộc/unique ID. Lv3+20 contribution, no loot/EXP; nhận Khuyết Nhận Kiếm một lần ở đầu Q3, turn-in mở Q4 |
| Q-F04 | Nấm5 từ bãi bất kỳ, gồm DS1/DS7/DS8; áo+sample entitlement một lần #5 baseline; wrong identity/step no credit, full bag/TTL/reconnect giữ payload; equip áo rồi Sell sample đúng Bách atomic |
| Q-F05 | Food/supply receipt một lần, SóiSương8 cả bãi Trúc khi sameMap; HP full reject không consume, không bắt potion vào lúc đầy |
| Q-F06 | Both-talk hai thứ tự, Sword/Bow, manual unequip/class/C/mentor/Arm commit; weapon/points/learn/S1 core và reserved supply một lần, unselected mentor Talk/đúng manual. Food đầy MP sau cast: full-MP use reject giữ thuốc, onboarding chưa Complete nhưng vẫn Ready/turn-in/Trúc Ảnh Lâm. Không spam/pause Food/fake consume; contextual thiếu MP thật→accepted MP use Complete riêng, kể cả sau Q6Completed |
| Q-F07 | Ring0→1 hoặc owned≥1; thiếu mới grant, equip binding/preview/cost/RNG+receipt; full bag/reconnect không duplicate |
| Q-F08 | Collect Dấu RNG: success/fail/no eligible không tạo sai right; baselineN2 TUNABLE, không normalKillquota; owned đủ → riêng Kill1TrúcGiápYêuLinh≥20%. Natural shared, no private/force; BrokenSeal lore, no filler. One death không credit future group. Fullbag/TTL/reconnect/durable outcome; Q8-01 contention |
| Q-F09 | Q9 optional khi Q10 active; genuine WIN/LOSE/DRAW tính, FORFEIT/ABORT không; escrow/outage/replay đúng policy |
| Q-F10 | Collect VậtChứng RNG baselineN3 TUNABLE từ ĐoạtMạch đúng identity kể cả BV/XN sameMap; khôngKillquota/groupwhitelist, ChiselMarks/SealScar lore. Outcome success/fail dedup; physical pickup→turn-in consume/reward atomic, sourceMap/fullbag/TTL/reconnect |
| Q-F11 | MaterialRNG LựcSĩ→Lâm→Bách; gate before deterministic3fragment grant theo OPEN fixture labels; fullbag/batch retry no duplicate. Three distinct placements trên nhiều map accessible trướcQ11; consume corresponding fragment+durableflag atomic, replay/reconnect; gate reads flags, no mobfragment/oldquota/bag3. Completion/level/maps/order còn OPEN, fixture không author production hoặc pass content |
| Q-F12 | Guard10 bất kỳ bãi same identity; specific Boss một life≥10%, corpse trong area tính/return-disconnect fail; shared15min/no quest spawn/no normal trong BossArea; một death receipt và một turn-in reward |

**MP Potion onboarding bổ sung Q-F06 — CHƯA CHẠY:** Armed/chưa Completed không phụ thuộc active QuestId/group, không ảnh hưởng turn-in hoặc map unlock.

Ca cần giữ: Food refill trước use rồi thiếu MP lần sau; bất kỳ MP Potion hợp lệ accepted đều Complete, HP Potion/full/dead/CD/quota reject không Complete; accepted/replay/lost ACK không heal/consume/Complete hai lần; Complete cùng consume transaction, rollback/reconciliation không sinh trạng thái Complete bền giả.

Q6 completion/map/death/resume/new session giữ flags và reserved grant receipt, không regrant hay reset hint đã Complete; hai character có state riêng. G-L/G-N kiểm transitions/ownership, G-D mới chứng minh crash/reload durability theo POT-01. Không dùng thấp MP preset để thay fresh Q6 video.

### NPC/Shop regression — CHƯA CHẠY

Yên chỉ Food/HP/MP và healing thường; Bách gear/stone/GeneralSell/Enhance/Transfer/Q4 sample; Mộc Storage40/Rest/HồiSinh1000/TẩyMạch1200. So catalog/prices/effects trước-sau, utility không còn ở Yên, không duplicate Hoán Chuyển/Crafting/seasonal/bag expansion.

NPC root service riêng; Shop Buy/Sell top, grid trái/detail phải, full bag Sell có disabled reasons/quantity; wrong vendor/step/quantity/Gold/range/map/stale revision reject, UI reuse không thay business handler. Runtime/DB evidence theo Slice4/G-N/D, chưa có PASS.

<a id="loot-model-transition"></a>

<a id="protocol-one-outcome-loot--derived-chưa-runtime"></a>

## Kiểm mô hình một kết quả đồ rơi thường

Đếm stack/outcome riêng item units. Với variant v: E(outcomes)=q_v≤1; E(quantity category c)=q_v×w_vc×E(Q_vc), Σw=1 conditional success; E(sell value)=q_v×Σ(w_vc×E(Q_vc×unitValue_vc)). Gear rarity conditional riêng. q_L>q_N và rarity tốt hơn chưa tự chứng minh Linh total-value premium; phải đo category/quantity/quality cùng nhau. Gold/EXP, quest/tutorial và Boss tách khỏi regular pool.

`loot-v0-probe` là profile đề nghị, chưa là production data: có thể thử q_N≈0,40 và q_L≈0,85–1,00, giữ cap một regular outcome và premium qua quantity/rarity/quality. Khi triển khai phải pin bộ số cụ thể, weights/quantity/rarity/source rules, seed và revision; logs tách profile khỏi defaults. Rates/weights/quantities còn TUNABLE.

So material units/hr, usable Potion tier/hr, stone/hr và enhance/transfer sinks, gear/rarity frequency, sell income/netFoodPotionGold, distinct bag/storage occupancy và Linh/Normal premium. Density/life throughput/level eligibility/claim expiry phải cùng profile. Giá shop/costs theo Items owner; affordability và pacing cần đo, không suy từ EV của mô hình khác.

Collect iid eligible deaths: E(kills)=N/p, Var=N(1−p)/p². Player eligibility/world supply/competition làm wall-clock khác; N/rate phải theo profile được duyệt. QUEST-03 fresh-route từng phái, không auto retune NeedEXP/reward/top-up.

<a id="primary-action-acceptance"></a>

## PrimaryAction / Inventory / Map Info — toàn bộ CHƯA CHẠY

| ID | Setup / expected | Gate |
| --- | --- | --- |
| F01 | AUTO/EXPLICIT enemy sticky, closer item/NPC không steal;1/2/3 select-only; onePress→onecombatintent, hold không repeat | C0/G-L/N |
| F02 | Enemy invalid/dead → next valid combat ngay, no auto cast; no combat → eligible item/NPC soft/landmark. Respawn same slot newlife không inherit | C0/5/8 |
| F03 | Clickitem khi enemy/pending/buffer tồn tại → single item marker, pending cancel; PrimaryAction exact item/gen only, RunningAction accepted snapshot không bị sửa | C0/5/N |
| F04 | Item expired/claimed/rights/range/gen fail → reason/invalidate/resolver, **không samepress cast/fallback**; capacityfail validfocus giữ |5/N/D|
| F05 | Successpickup→candidate next, không pickupchain/holdrepeat; Tab fromitem/NPC chỉ combat, no candidate giữvalid focus |5/8/G-L|
| F06 | NPC PrimaryAction rootmenu/quest preselected; no NpcTalked/grant/turnin onopen, Talk option explicit; modal openingpress consumed, no worldleak |8/G-L/N|
| F07 | Death giữvalidcombatobserver+HPupdates, actionslocked; invalid clears; newdeadacquisitionOPEN fixturelabel. Mapchange/oldgeneration/sessionclear không stale cast |C0/G-N|
| L01 | Normal/Linh0..1regular weightedoutcome; gold/EXP riêng, qL>qN/quality profile fixture; questRNG optionalcoexist, Q4two stagedsupply exception, Bosschannels unchanged |5/6/G-D|
| R01 | Eligible death fail/success persists once; replay/lostACK/restart không reroll; concurrentdeaths+fullbag capbag+pending≤N; stopsafterrightscomplete |6/G-D|
| R02 | Nrecipient ownrights no shared claim; sourceMap BV recovery, TTL không loss, oneactivegen; kill trướcgroup/noeligible nooutcomegrant; placement/grantQ11 durable flags |6/7/G-N/D|
| I01 | Buy/Sellquantity/total/partialstack/serverprice/overflow/revision/capacityreject atomic;60/60compatiblepickupworks |1/4/G-D|
| I02 | Splitk1..Q−1 emptyslot/newstackID/quantityconserved/noclonesourceR; compatiblemergeonly; replay/conflict toànstate |1/3/G-D|
| I03 | Manual Sort/Merge noautopickupsort; uniquegearstate khôngmerge, selectedID map survivor khôngmóndifferent |1/3/G-L|
| I04 | Discardconfirm destroy/noGround; protected/quest/tutorial/manual/equipped rejects+reason; ordinary canDiscard defaultOPEN không infer từpalette |1/3/G-L/D|
| MI01 | Spawn/terminaldeath/despawn/Linh0→1→0 counts, ordinaryincludesLinhsubset, dormantincluded/Bossseparate, no rendercount |5/world/G-N|
| MI02 | Initial/dueadmission/reconnect snapshot; late/duplicate/gap/outoforder revision; mapchange clearsoldpanel, oldmapgenerationignore; unknownpendingcue/no coords |5/8/G-N|

Logs phải có focus type/id/gen/press/typed command/reject/maprevision, server state trước-sau và receipt; video usability không thay DB evidence, automation không pass cảm giác. Art cue/quest overlay/compact requirements và mapping PoseKey/raster cần manual review; 26 Logical Timeline Samples giữ LOCKED, exact mapping vẫn OPEN.


<a id="bamboo-task4-evidence"></a>

**Record Task4 — combat local hai phía,2026-11-12**

Unity6000.5.9f1/Linux, HEAD5949a9624d242425ce2ea9655cf15b9beb4df41b và local changes chưa commit. [Mẫu gameplay chuẩn](gameplay-template.md) giữ cấu hình scene, không nâng trạng thái gameplay production/backend.

- Đối chiếu local JAR: `javap -classpath research/NSO_Local_148_TB2.jar -c -p nameDK/nameBK/nameBS`; `nameBS.a(nameGE)` gọi painter mob trước player. Đối chiếu server `Mob.attack/update`, compositor Art và binding ranged hiện hành; không port boss stats/tick100ms/Java collision engine.
- Render GPU288 composition:4 bộ ×3 đầu ×2 nhánh stand/fly ×6 mẫu ×2 hướng, so với `render_pose` của Art dùng đúng shared approved heads/palette. Không có pixel khác ngoài dung sai RGB2/alpha1; giữ front/grip244 và nét chém245/246, mirror/root. Report local `artifacts/character-bamboo/task4/compositions.json`. Đây là kiểm hình tĩnh theo sample; không chứng minh motion feel/FPS.
- PlayMode assembly `HuyenLo.BambooProbe.Tests`: **49/49 pass** (31,29s), kết quả cuối trong `artifacts/character-bamboo/task4/playmode-results.json`. Ca combat kiểm hit-once/CD/latest buffer, origin/life/reset, focus/AUTO/death, pending bounded/focus loss/không hủy jump hold, evade/damage rounding, cận hụt và xa cùng cadence, Return/home heal/bounds, presentation không damage, actor/FX ordering và giữ E không auto-repeat. Giữ các ca movement/camera/map/DEV cũ. Harness tạm IgnoreFocus cho bàn phím giả khi Editor mất focus, khôi phục sau test; adapter gameplay vẫn clear input/cancel pending khi mất focus. Lượt đầu bắt lỗi float ở ranh giới buffer0,18s; đã sửa so clock có dung sai0,1ms và regression giữ lại.
- `export.py --verify`:20 RGBA pose gốc/copies/hash vẫn khớp. `combat.py --verify`:15 body +15 target-FX pose khớp partition nguồn và4 g99 frame khớp nativeRGBA; Unity copies cùng byte. GUID/meta checker260 file:0 errors/0 warnings sau import. Compile không có error CS; Console ngoài scope có thông báo Unity AI `NoSubscription` như các task trước.

**Chưa nghiệm thu:** feel qua phím thật và mọi FPS/resolution, chính xác NSO live-client, cân bằng/TTK, nhiều người/crowd/threat/loot/EXP, Cung playable/sáu skill, Dedicated/backend/persistence, P05/P06 toàn roster. Damage xa quyết tại release; đường đạn chỉ presentation. Record gốc Task4 chưa có player shadow và giữ222 lớn theo nguồn; bản refinement bên dưới thay hai giới hạn này. Bản thử dùng normal stats và player fixture; không coi là Boss hay production asset. Full `git diff --check` còn whitespace có sẵn trong ProjectSettings ngoài phạm vi; phần task được kiểm riêng.


<a id="bamboo-refinement-evidence"></a>

**Refinement nhảy/AI/hit/HUD/DEV — 2026-11-12**

Cùng Unity6000.5.9f1/Linux, HEAD5949a9624d242425ce2ea9655cf15b9beb4df41b + local changes chưa commit. [Mẫu gameplay chuẩn](gameplay-template.md). Không chạy lại full suite.

- Named PlayMode run job `57170556e83b4b47bdd233bbb38a1eff`: **16/16 PASS**,8,66s. Report local `artifacts/character-bamboo/refinement/playmode-results.json`. Gồm nhận nền dưới one-way/không rearm jump, coyote+buffer, xuyên lên/drop cầu, hai hướng mép; tuần xa/mục tiêu khác tầng; Return giữ damage tới home; cú lùi không bị chase nuốt/không restart action/clamp bounds/Evade; splash3frames/lifetime/PPU/layer; player death→shadow/reset/focus; cadence cận/xa, reset old-life FX, presentation không damage; DEV nonmodal/reset và preview222scale0,80.
- Red→green: ca nhảy dưới top2,2u từng báo Grounded tại feetY1,99; sau sửa không nhận contact trên chân. Ca tuần xa trước sửa không dịch vị trí. Ca recoil khi chase từng đi tớiX19,9475 thay vì lùi khỏiX20; đã ưu tiên displacement lùi0,10s nhưng giữ clock/action.
- `javap -c -p` các lớp nameBK/nameDK/nameBS/nameBE của JAR local: xác định splash là `/e/sp0..2`, không effect49. `hit.py --verify` kiểm sheet/copy/hash. Nguồn chính xác và path IDs tại [source record](../../art-source/mobs/nso-probe/source.md).
- Game View **1920×1080**: quan sát các nhóm DEV mở/gập, checkpoint và speed controls; focus tên/cấp/HP/bar ở góc, miniHP không chữ/số trên quái; body222 nhỏ hơn và home xa hơn. Chụp sample hit với clock cố định thấy reaction+splash đỏ; chụp playerHP0 thấy shadow/eyes và focus222 còn cập nhật. Đây là kiểm hình tại state mẫu, không đo feel/FPS. Captures local `artifacts/character-bamboo/refinement/{hud-dev,native-hit,player-shadow}.png`.
- GUID/meta checker:264 files,0 errors/0 warnings; doc links721,0 missing/broken sau cập nhật evidence. Compile không error CS. Console chỉ thấy lỗi Unity AI `NoSubscription` đã có ngoài scope. Whitespace C# và docs trong phạm vi sạch.

Chưa nghiệm thu cảm giác qua phím thật, mọi tỉ lệ màn hình/FPS, cân bằng/TTK hay exact live NSO parity; chưa online/Dedicated/backend. Shadow trong capture là hình probe cũ; nhóm trưởng đã yêu cầu thay binding bằng pose21 hold tạm ở lượt Majo bên dưới. Quyết định recoil mới đã cập nhật Design/Art/Runtime; chưa coi fixture là production combat.


<a id="majo-combat-evidence"></a>

**Majo / sửa Hit–Death — 2026-11-12**

Unity6000.5.9f1/Linux, HEAD5949a96 + local changes chưa commit. [Mẫu gameplay chuẩn](gameplay-template.md). Không chạy full suite.

- Named run `4a255169236a448da933a256c36ee6f7`:11/13 pass trong10,62s;2 ca preview fail ở TearDown vì vẫn giữ scene handle rừng trúc đã unload. Phần assert preview pass; đã sửa scene handle và chạy lại. Report local `artifacts/character-bamboo/refinement/majo-first-results.json`.
- Followup `0be566309a9642f0b62544e26f1652da`: **7/7 PASS**,7,03s; report `majo-followup-results.json`. Gồm12 tổ hợp đầu Hit/P21, không carry lạc, đường nảy/settle; player terminal hold/alpha/reset/focus; hit giữa locomotion/action; presentation không damage; hai cổng load roundtrip giữ ngoại hình/tốc, reset HP/focus/action và13 quái; prefab poses/anchors và preview13 con.
- Các ca còn lại ở run đầu pass: accepted facing khi caster đổi bên (đã red trước sửa), recoil6px/clamp/không reset action/Evade, source splash frame/lifetime/layer không tint đỏ, báo động chỉ trong SpawnGroup và cụm1/2/3/4, cặp sàn treo giữ WalkRegion/Y khi player ở dưới, AI unreachable grace/Return heal và cận/xa cadence. Không coi hai lượt này là một full-suite pass.
- Followup refinement trước Majo job `635386120e22417db1eaf921cdcf5805`:5/5 PASS trong3,24s (`followup-results.json`), giữ Chase khi bước dịch tạm bằng0 do recoil; ghi lại để phân biệt với run16/16 trước đó.
- Trace nguồn `javap -c -p nameBK/nameDK`: P21 cần đúng head Hit; state5 có7 tick bật lên rồi hội tụ1/4 về đích, state14 vẽ Small1040. Art `animation.motion_samples()` và từng `atlas.json` đã có hình/anchors. Unity thiếu3 head-hit bindings và vẽ weapon không placement ởXY0; đã sửa root cause. Không port destination death do server NSO gửi hoặc thêm stun/cancel action.
- Static import: GUID/meta checker389 files,0 errors/0 warnings. Compile không error CS. Atlas Majo/3 head-hit copy nguyên byte; source/hash và layer map tại [provenance](../../art-source/maps/majo-probe/source.md). Link/whitespace và Game View được kiểm lại sau khi ghi record.

**Bổ sung màu HP / impact Kiếm / nhịp nghỉ, cùng revision và Editor:**

- Checkpoint job `942af3d3c9304a20b0d3223a2847c927`:1/1 PASS,2,96s; cả7 điểm test chạm đúng ground/bridge/hanging surface. Report `majo-checkpoints-results.json` trong thư mục refinement local.
- Named run `a150e83c3ada427eb891ac773e6dcda5`:5/7 pass,4,79s. Impact997→288/anchor/layer/PPU/lifetime/Evade/lethal/reset/respawn, tuần xa/khác tầng, Return, recoil/action và nhóm/sàn treo pass. Hai lỗi ở test mới: đợi0,12s rồi đòi mob không Idle dù đang cooldown; `SendMessage("Awake")` gọi cả CombatSession.Awake trên cùng object, gây reset authority RNG. Đã sửa fixture thành kiểm ngay tick đầu/cooldown sẵn sàng và gọi đúng method DEV bằng reflection; không đổi runtime để che lỗi.
- Followup `d8576f7fa4374ded94518f316525c75f`: **5/5 PASS**,3,46s. Kiểm nghỉ2–3,5s/waypoint/timer lệch/aggro và hit ngắt nghỉ/reset respawn,3màu ổn định/RNG presentation riêng, accepted damage một lần/buffer, reset old-life cosmetics, source splash frame/layer/không tint. Reports `majo-impact-{first,followup}-results.json`.
- Ca accepted Execute bổ sung assert impact chưa phát khi windup và phát khi resolve, job `3a4e0fd41fee42b8aa2191ca5ffdc916`: **1/1 PASS**,0,86s; report `majo-accepted-impact-results.json`. Không tính các lượt này là full suite hoặc bằng chứng balance/online.
- Kiểm lại impact sau import FullRect, job `cf771d3af5064b239da3bfd95bd46b02`:1/1 PASS,0,78s; report `majo-impact-import-results.json`. Console cuối không error/warning; Editor về Edit mode, scene Majo clean.
- Game View1500×844: cụm4con có màu hồng/cyan/vàng, thanh góc focus khớp miniHP, impact trắng riêng tại chân mục tiêu và splash đỏ; sample clock được giữ để kiểm hình, không đo cảm giác80ms bằng capture. Capture local `artifacts/character-bamboo/majo/majo-impact-bars.png`. Mẫu10s advance authority20ms khi player xa ghi95tick Patrol/405tick Idle, có hai lượt đi→nghỉ, toàn bộ13con giữ X bounds/Y home; không phải đo FPS.
- Import hai PNG impact trùng SHA/byte fragment nguồn; GUID/meta393files,0 errors/0 warnings; doc links733,0missing/0broken. [Mẫu gameplay chuẩn](gameplay-template.md), [trace nguồn](../../art-source/mobs/nso-probe/source.md). Không sửa artwork gốc hay thêm dependency.


**Bổ sung kiểm di chuyển, nước và AI — 2026-11-12–13, cùng HEAD5949a96 + local changes/Unity6000.5.9f1/Linux:**

- Ground/travel/jump job `5d1ec7b3c99f4df89b28b06992eaf82f`: **8/8 PASS**; `entry-grounding-results.json`. Hai lượt trước (`74cb7f70a61d4302af97dbc79614fc54`,12/14 và `247fe42f1d68493db90fae9e79634fce`,4/6) chỉ ra threshold float/expected floor và lỗi contact warmup đầu scene; đã sửa grounded support giữ có điều kiện, không cho proximity một chiều cấp lại lượt nhảy. Bằng chứng giữ trong `behavior-{first,grounding-first}-results.json`.
- Nước/pier red `166412507612467e955c27b900226181`:0/1 trước author scene. `681bd28f42384cb5b7526510835ba31b`:7/10, ba lỗi fixture đặt player trước khi Start/arrival xong; thêm một frame setup. `6f15f9647f4c49ddb29b8f18ce55211d`:6/7, ca nước lộ prefab222 vẫn100% dù scene override80%; sửa prefab80%. `b0aa153370be4a0389d3569d57e871d2`: **3/3 PASS**,6,489s: animation nước hai room/RNG/depth/slowdown/air+bridge/pier continuity, poses/anchors và hai cổng roundtrip. Reports `water-{red,first,followup-first,final}-results.json`. Một job initialization0test do chưa import script Tile mới không tính là ca đã chạy; đã import đúng và compile trước lượt sau.
- Feedback đạn/áp sát red `78bd5be0cbba4f43b83df38b816d0b2f`:0/2, chứng minh giữ chỗ khi cooldown và đầu đạn scale2/3 cũ. Followup `04e03453959a490ca9aad0e6fdde01e1`:5/6; đạn to hơn25%, bay0,36s tới resolve0,40s; HP/Hit21/splash/text khớp, patrol1,2–2s, crowd, hanging bandit và passive gate pass. Ca cadence cũ bắt buộc phải mất HP dù roll có thể né; sửa assert kiểm resolve phát kết quả, còn ca đạn riêng seed landed path trước resolve. Reports `ai-projectile-{red,first}-results.json`.
- Đọc thêm bắt lỗi melee thiếu LoS. Red `6692cc6dc40d4d0b8efe6c9c4deff150`:1/1 fail vì cắn xuyên vách; sau sửa sight ở selection+resolve đã pass. Report `melee-wall-red-results.json`.
- Chạy class Combat + hai ca Room, job `83a64af1e6af4947bfd1210601b427e8`: **31/37 PASS**,31,27s, `combat-water-followup-results.json`. Sáu lỗi gồm: death tests còn chờ40/45s khi interval đã3s (đổi thành tiến clock tới chết với trần210s); input test gửi edge ngay lúc enable (đợi enable/device settle); dead visibility assert đúng biên float1,10s (quan sát1,12s); runtime Chase bị đổi Idle khi dt=0 trong recoil (giữ state theo target, không theo độ dịch tick); bandit prefab thiếu body SortingGroup (sửa prefab group90, giữ effects200). Followup `fc1b6017088b46ce99656c222191a21b`: **succeeded, completed6/6, failures0**; `combat-six-followup-results.json` giữ compact job record, tool không còn trả detailed result sau reload. Không gọi các lượt này là một full-suite green.
- Game View phát hiện thêm quái trùng đúng anchor player không tự chỉnh chỗ vì canMove theo deltaX=0. Sửa cooldown approach vẫn cho lùi tới khoảng contact hợp lệ. Regression cả vị trí khởi đầu dồn một bên và đúng home chồng player; job `ff7f789aac3341f2b1ef01037489c49c`: **7/7 PASS**,4,818s, `crowd-final-results.json`. Kèm recoil giữ action/cooldown, không xuyên vách, sàn treo qua patrol/recoil/Return/death/respawn, group alert/floor, cận/xa cadence và unreachable grace. Bốn con giữ khoảng quanh player, vẫn đánh độc lập; chưa coi staging nhẹ này là full melee crowd production.
- Kiểm cuối đường lùi staging: target giãn cụm cũng phải có sight tới vị trí mới, tránh hàng sau ép quái lùi xuyên vách. Job `ee2aec8e8323427fa55a49f81aa9c2f3` timeout initialization0test, không tính đã chạy; rời init scene về Majo sạch rồi chạy lại `114055f93d084229ac638a4589c08417`: **2/2 PASS**,1,683s. Report `crowd-terrain-final-results.json`; hai ca kiểm lại sight cắn/chỉnh bước lùi và crowd/recoil/cancel khi Return.
- Visual sampling1920×1080 với authority bước20ms, camera cố định và timeScale0: `majo-ranged-retuned.png` thấy rõ g99 cong/dư ảnh; `majo-player-hit-retuned.png` ghi HP250→239,−11/P21; `majo-player-blood-retuned-1.png` thấy splash ở age0,12s. `majo-crowd-spacing-final.png` có bốn Sói X63,05/64,15/65,85/66,95 quanh player65; `majo-hanging-bandit-80.png` thân80%, group90 trên cầuY7,5; hai `majo-piers-water-phase{0,1}.png` xác nhận chân cột tiếp nước/phần chân player chìm và sóng đổi phase. Ảnh/report đều ở `artifacts/character-bamboo/refinement/` local; không dùng ảnh tĩnh để kết luận tốc độ/feel.
- Python `test_map_reference.py`:10/10 pass (synthetic nhiều ô nước + bốn pier thật). `export.py --verify` của mob:2sheet/20pose RGBA/hash/copy đúng. GUID/meta strict401files,0errors/0warnings; doc links737,0missing/0broken. Whitespace kiểm phạm vi task sạch; `git diff --check` toàn repo còn trailing spaces trong ProjectSettings.asset từ thay đổi ngoài task, giữ nguyên. Compile không error CS. Đã khôi phục timeScale1, rời Play, scene Majo sạch; input/motor/combat/camera brain enabled. Console còn lịch sử assertion cũ, không gọi toàn bộ log sạch. [Mẫu gameplay chuẩn](gameplay-template.md) thay thế số quái13/nhịp nghỉ2–3,5s/đạn cũ trong các evidence lịch sử bên trên.

Giới hạn: fixture một player; chưa kiểm NSO client chạy thật, FPS/feel bàn phím hoặc mọi resolution; chưa online spawn/respawn deadline/MapId handoff/threat/loot. Majo nhiều cụm là sân quan sát, chưa nghiệm thu balance. Bóng đen chờ nhóm trưởng vẽ; pose hold là phương án tạm được chốt.


<a id="majo-combat-review"></a>

### Rà combat/DEV và checkpoint — 2026-11-13

Môi trường Unity6000.5.9f1/Linux, MCP `game-unity@55e9c5b2`, base5949a96; nhánh `codex/majo-combat-review`. Checkpoint trước sửa gồm f2d175e (Võ Phục), d7eb394 (nguồn map/quái), 8e70849 (Unity probe), c5cf6cf (docs). Package/settings ngoài phạm vi giữ unstaged; index chỉ thêm Cinemachine3.1.7 và dependencies Splines2.9.0/Settings Manager2.1.1 cần cho camera.

- Counterexample: player X65→65,6, bốn quái X63,05/64,15/65,85/66,95, không hit, bước20ms trong1s. Bản cũ đưa cả bốn sang63,65/64,75/66,45/67,55. Separation tính target lùi theo hàng xóm/player, không phải physics/body collision. Sau sửa chỉ giới hạn bước tiến:63,65/64,75/65,85/66,95; hai con bên phải không tự lùi. Recoil vẫn chỉ6/32u trên con trúng, giữ action/interval.
- Red job `d85e940c8660444487e6e12661a54b02`:0/6, bắt lỗi contact ép tách, chain push và immortal thiếu damage timestamp. Sau sửa, class Combat job `ecfdb95862ce46449b2b1ae892bb2990`:40/40 PASS,30,476s. Bốn ca DEV kiểm cận/xa × trúng/né, thường→bất tử→thường, cùng seed/RNG, HP/text/Hit21/splash/cadence; có kiểm không đẩy neighbor không giao chiến, chồng anchor, crossing, recoil/Return.
- Rà thêm thấy tắt AI hủy damage nhưng vẫn vẽ viên cũ. Red `e952e0702d8f4af5aac506edb5e61284`:0/1, còn sprite g99 sau hủy. Presenter chỉ vẽ đường đạn khi action còn Attack/Recovery; regression kiểm tắt/bật AI không hồi sinh đạn cũ.
- Toàn assembly `HuyenLo.BambooProbe.Tests`, job `15ab151a35d3413f925f2ba5e2f22485`:79/80 PASS,56,989s. Ca Room `MobPreviewPatrolFacingAndActionsStayPresentationOnly` gọi teleport trước arrival Start nên X78,5 thay27; sửa fixture đợi một rendered frame sau load trước thao tác DEV. Followup `6cdc6a131e9f477e9bcaae4fdd2e5799`:2/2 PASS,2,321s (ca Room và cancel projectile). Không trình bày79/80+followup thành một lượt full-suite80/80.
- Game View1920×1080, authority bước20ms và camera/timeScale cố định để chụp: `majo-immortal-hit-review.png` ghi HP250/250,−11/P21; presenter có splash sprite. `majo-crowd-no-chain-review.png` ghi bốn tọa độ sau sửa ở trên, không đổi HP. Camera/input/interpolation chỉ chỉnh trong Play để lấy mẫu, rời Play không lưu scene; ảnh tĩnh không chứng minh feel/FPS.
- CLI thực chạy:29 Python art tests PASS;10 map-reference tests PASS; strict Unity GUID/meta401files,0errors/0warnings;738 local links,0broken/0missing; `git lfs fsck --objects HEAD` OK; scoped diff check C#/docs không lỗi. YAML/meta do Unity xuất có trailing spaces; không chuẩn hóa hàng loạt. Global ProjectSettings có whitespace ngoài phạm vi. Console không có `error CS`; vẫn có log NoSubscription của Unity AI và test failure lịch sử, không tuyên bố Console sạch toàn bộ.

Đối chiếu thêm server `Mob.update/attack`, packet `Service.npcAttackMe`, client `nameDK.e/f`: clock riêng3000ms; target đã đăng ký khác vùng passive; Idle178 một pose; recoil riêng từng mob; ground giữY. Fork nguồn gửi damage rồi giảm80% trước trừ HP server và có vòng `randomChar()` rủi ro không kết thúc với toàn target quá xa; không port hai điểm này. [Provenance/giới hạn nguồn](../../art-source/mobs/nso-probe/source.md) ghi chi tiết. Huyền Lộ vẫn giữ threat/Return/LoS/authority theo owner.

Nhóm trưởng chọn giữ Linh Đạn bám target; đây là hướng phù hợp kết quả do authority quyết và client trình bày, chưa kiểm latency/online. Bước tự test: F1 bật bất tử, vào bãi4, di chuyển qua hai phía/đi xuyên cụm, E từng con để phân biệt chase và recoil; xem cận/xa/NÉ; tắt AI lúc đạn bay rồi bật lại; tắt bất tử để kiểm HP thực giảm. Feel phím thật, FPS, nhiều player, Dedicated/backend và NSO live-client chưa nghiệm thu.


<a id="bamboo-terrain-fx-water-evidence"></a>

### Vách hai phía, bãi đạo tặc và lún nước — 2026-11-13

Môi trường Unity6000.5.9f1/LinuxEditor, MCP `game-unity@55e9c5b2`, nhánh `codex/majo-combat-review`, code checkpoint `9635c37` trên base `a986a21`; các lượt dưới chạy trên working tree trước commit. Sau lượt85/85 chỉ thêm guard Editor yêu cầu một scene sạch khi author lại hai room, đã compile không error CS. Quyết định/bố trí hiện hành tại [mẫu gameplay chuẩn](gameplay-template.md), nguồn tại [source record](../../art-source/mobs/nso-probe/source.md). Đây là local probe, không thay trạng thái delivery production.

- Reproduce bãi cũ: home(47;2,25), WalkX45,5–48,35 cắt vách `Left_63_3` tạiX47,25. Player46,3, quái47,18 bị đánh: tới0,08s quái vượt vách tới47,36749; tới0,98s Return về47 và hồi694→704. Sửa sweep terrain/support chung cho patrol/chase/recoil/Return, giữ vách đúng cờ nguồn, bỏ bãi cũ. Kiếm player trước đó thiếu sight; thêm kiểm start/approach/resolve theo chốt chặn hai phía.
- Prefab222 thiếu cả15 body/15 target-FX và combatDefinition; các instance thêm sau dùng pose đầy đủ nên lửa ở caster, thiếu splash/impact. Sửa prefab178/222 và scene bindings, giữ nguyên PNG. FX mục tiêu tiếp tục theo actor qua Recovery mà không resolve lại; reset hủy cả Attack/Recovery.
- Red `e709bddb3aea43a5b1abba1005ce3616`:0/4; followup `c5f72a7bd0a045e9bfc1627f63c6996b`:2/4 (còn FX sau reset và test nước chỉ đợi0,3s trong khi hồi đủ cần0,5s). Sau sửa reset/test, `e6248aa4f87447c1a42163942c5e1c1d`:4/5; ca mới quét route bắt vách `Right_70_7` trong vùng tuần tra sàn cao. Thu vùng đi về bên phải vách; các route6 quái đều có support, không cắt terrain ở cao độ chân/thân.
- Assembly `HuyenLo.BambooProbe.Tests`, job `ca0329d2fc42477d860eabf4c92b9fe3`:84/85,66,189s. Ca recoil cũ tự đặt quái tại(20;20) giữa trời, không còn hợp lệ với guard support; sửa fixture giữ nền đã author. Followup `44cb904b4f1e4e60bb0aaa8d7549610a`:1/1,0,884s. Không nới guard để vượt kiểm thử.
- Kiểm Game View bắt thêm WaterAnimated trúc vẫn sorting−15 dù docs quy định foreground160. Red `58f4417e2d3945bd9317bf87e9d63fc0`:0/1, ghi đúng−15≠160. Sửa scene qua Editor và cả đường author/update nước, thêm regression cả hai room.
- **Lượt cuối toàn assembly `03e1bd4034c74f9487537f270a27dcd4`:85/85 PASS,66,383s,0skipped.** Bao gồm5 ca mới: chặn recoil/patrol và false heal; chặn start/approach/accepted player hit; target flame follow/no double damage/reset; idle sink giới hạn/recover/jump/reset;4pockets/6bandits đủ bindings/scale/support/wall-free routes. Các ca cũ kiểm crowd/immortal/LoS/respawn/map roundtrip/jump/input vẫn pass trong cùng lượt.
- Sampling Game View1920×1080, authority bước20ms/timeScale0: `bamboo-bandit-target-fire-75.png` có casterX15,31, playerX19, aim(19;3,85), target-FX P11 ở offset nguồn,−31 hiển thị/HP250 khi bất tử; không có lửa embedded tại caster. `bamboo-bandit-high-bridge-75.png` ghi cặp trên cầu và đơn sàn cao/body75%. `bamboo-water-idle-limited-final.png` có logical feetY2,63/sink0,25/grounded, lớp nước che chân; `bamboo-water-recovered-final.png` có sink0 sau intent di chuyển. Sampling tĩnh không đo feel/tốc độ bằng phím thật.
- `combat.py --verify`:15body+15FX đúng partition nguồn,4g99 đúng pixel native và Unity copies match. GUID/meta strict401files:0errors/0warnings; doc links742:0missing/0broken. Compile không error CS. Whitespace source/docs sạch; diff scene còn10 dòng giá trị rỗng có dấu cách cuối do Unity serializer, giữ output Editor thay vì sửa YAML tay. Báo cáo `terrain-fx-water-{red,first,focused,final}-results.json` và ảnh nằm trong `artifacts/character-bamboo/refinement/` local, không commit log/ảnh test.

Tự test: Play → F1 → Map/collider/điểm test → bốn checkpoint **Đạo tặc**; đứng/rời range, chém sát vách, chạy khi lửa đã chạm, reset ngay giữa đòn, thử đơn/đôi/cầu/sàn cao. Xuống hồ đứng yên rồi đi/nhảy thoát. Sau sampling đã trả timeScale1, Edit mode, scene trúc sạch; thay đổi package/ProjectSettings/Plugins ngoài task được giữ nguyên. Chưa đo FPS/feel bàn phím, Dedicated/nhiều client/latency hoặc đối chiếu NSO live-client; nước dùng offset hình/chest có giới hạn, không đổi collider thành mô phỏng chìm sâu.


<a id="bamboo-water-ai-dev-source-evidence"></a>

### Đáy nước thật, AI áp sát, DEV tabs và Linh Đạn nguồn — 2026-11-13

Unity6000.5.9f1/LinuxEditor, MCP `game-unity@55e9c5b2`, nhánh `codex/majo-combat-review`, base `361b3ac`, code checkpoint `f47e16e`; chạy trên working tree trước commit (sau test chỉ dọn whitespace). [Mẫu gameplay chuẩn](gameplay-template.md), [nguồn đối chiếu](../../art-source/mobs/nso-probe/source.md). Record này thay hành vi lún hình/75%/hồiHP về home/flight cố định của lượt trước; không sửa kết quả lịch sử85/85.

- Thêm ca physical water cả Trúc/Majo: idle rơi qua plane xuống đáy, đi dưới giữ độ chìm/slowdown, chạy mặt nước không rơi tới lúc dừng, nhảy lên khôi phục collision, reset; camera long-fall vẫn theo trước khi chạm đáy. Kiểm default6,75u/s =4,5×1,5, không đổi thông số nhảy.
- Quái không auto-heal ở Return/home hoặc sau60s idle; chỉ respawn/DEV reset đầy HP. Cùng ground session ưu tiên melee khi có đường, rear bị staging chặn vẫn ranged. Đạo tặc sàn treo giữ nền qua patrol/recoil/chase/Return/death/respawn;4pockets Trúc vẫn có support/LoS guard. Đóng góp cả đời là contract đã duyệt, chưa có multiplayer ledger trong fixture.
- Kiểm DEV respawn-here giữ HP quái, hủy đòn player cũ; đi/về cả hai map giữ outfit/head/bow/speed/immortal/AI/combat/collider/tab/open. Bất tử vẫn cùng RNG/damage/né/hit/splash, chỉ không trừ HP.
- Flight port nameBM kiểm checkpoint native sau6tick=(42;−4)px cho target(160;0), split timestep cho cùng vị trí, gần2u tới18tick/xa5u tới14tick do điều kiện quay nguồn. Có counter expiry, target moving, wall xuất hiện sau cast, resolve đúng một lần, AI/reset/Return cancel, no damage do presentation. Recoil không làm dừng/restart flight đã nhận.
- Lượt assembly đầu `5e94ed622f214c239984652471e67644`:83/88;5 fixture còn dùng HP/full-home, scale75%, checkpoint mặt nước và thời gian landing cũ. Sửa expectations theo chốt, không bỏ kiểm terrain. Focused projectile `820cdd69cd8b43a08250eb3ae18833fd`:7/8; ca còn lại giả định xa luôn tới chậm hơn gần, trái điều kiện quay nguồn, thay bằng native checkpoints. Assembly `c75333effdc44bb3941cf7793b68dec4`:90/90,69,533s. Rà diff bắt thêm recoil đang zero dt của flight; tách dt action khỏi translation và thêm regression.
- **Assembly cuối `6f79220a4bf04e2ab19f762f255c02bc`:91/91 PASS,70,460s,0skipped.** Không error CS sau compile. Console còn lỗi NoSubscription của Unity AI generator; không phải lỗi probe và không thay package/settings để xử lý ngoài scope.
- Sampling Game View1920×1080: `water-bottom-dev-tabs-80.png` có feet(21,5;2,27), Grounded, VisualRoot offset0, đủ5tab/nút hồi sinh tại chỗ/tốc1,5. `bandit-body-and-target-fx-80.png`: thân/FX đều0,8, aim(19;3,85), anchorFX(17,8;3,05), −33 khi HP250 bất tử; lửa nằm ở mục tiêu. Chuyển Majo giữ tốc1,5/bất tử; `majo-source-homing-240ms.png` ghi age0,240s, đầu(29,64;3,72), aim(31,5;4,55),7history, HP250 trước arrival. Sampling dùng session20ms/timeScale0, không đo feel bàn phím.
- `check_doc_links.py`:744links,0missing/0broken; GUID/meta strict401files:0errors/0warnings; `combat.py --verify`:15body+15target-FX/four g99/native pixels/Unity copies match; diff whitespace C#/docs sạch. Kết quả XML/ảnh ở `artifacts/character-bamboo/refinement/` local, không commit ảnh/log.

Tự test: F1 → Chung (bất tử/tốc1,5/hồi sinh tại chỗ), Map (nước/đạo tặc/collider/đổi room). Ở hồ: chạy trên mặt, dừng, đi dưới đáy rồi nhảy lên; ở bãi: đánh một con, rút ra và quay lại xem HP còn mất, so con trước melee/con sau ranged. Majo so1/2/3/4 Sói và đạo tặc sàn treo. Chưa kiểm N clients/Dedicated/latency hoặc client NSO live; không đổi delivery roadmap.

**Arena revision5 — focused acceptance:** kiểm cả6skill giữ vị trí/hướng trên đất trong common lock rồi trả phím đang giữ; trên không giữ momentum/gravity, không steer bằng input mới trong lock. Kiểm source-channel target burst không còn ở bow, worldVFX không mirror sau khi caster chạy; FastCD không reset deadline. Assist được vào bãi từ ngoài WalkRegion khi có đất liên tục, thiếu support/gap/vách/timeout thì không cast/cost/retry. Mái/sàn/hồ/cầu/3bậc có support và routesJump/Drop thực, đáy nước chậm/cầu giữspeed; Linh overlay chỉ validlivingLinh, Boss141 duy nhất ởcuốimap. Kết quả và giới hạn hiện hành do [mẫu gameplay chuẩn](gameplay-template.md) sở hữu; không dùng mẫu local để pass online/latency/capacity.

**Arena revision6 — bổ sung hồi quy map/reload:** chạy từ bờ trái qua hết cầu sang bờ phải rồi quay lại, không nhảy/hụt chân/đổi cao độ; support mỗi WalkRegion phải có normal lên và đúngY, không tính ray bắt đầu bên trong vách là mặt đứng. Mô phỏng mất nonserialized stats/renderer arrays/impact clips rồi enable lại: effects hiển thị trở lại, không tăng số renderer con. Kiểm thêm script reload thực trong Play và Play re-entry theo [mẫu gameplay chuẩn](gameplay-template.md); không đổi Editor reload settings.
