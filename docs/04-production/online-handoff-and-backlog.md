# Huyền Lộ Online — Tài Liệu Bàn Giao Kỹ Thuật & Lộ Trình 10 PR Triển Khai Multiplayer

> **Stack đã chốt cho MVP Online (`LOCKED`):** **Unity 6 (`6000.5.9f1`) Client & Headless Dedicated Server** + **FishNet `4.7.5` (`com.firstgeargames.fishnet`, Tugboat UDP)** + **ASP.NET Core 8 Minimal API (`.NET 8` + Dapper + Npgsql)** + **PostgreSQL 16 (`infra/docker/docker-compose.yml`)**. Giữ nguyên bảng đánh giá bên dưới làm căn cứ kiến trúc. Các gói `ONL-01..10` sẽ được triển khai tăng tiến và kiểm chứng đủ gate trước khi merge vào `main`.
>
> **Quy tắc vàng khi triển khai:** Lấy đúng 1 mã gói việc (`ONL-01` → `ONL-10`) tương ứng tối đa 1 PR → **tự đọc code thật + kiểm tra mạch liên kết chéo + bắt buộc AI Agent lập Plan chi tiết để phản biện và duyệt trước khi code**. Tuyệt đối không quăng task mù kiểu *"làm giúp tôi ONL-05"*.

Tài liệu liên quan: [Bản đồ tài liệu (docs/README.md)](../README.md) · [Kế hoạch triển khai](roadmap.md) · [Online & Persistence](../02-technical/online-and-persistence.md) · [Gameplay Runtime](../02-technical/gameplay-runtime.md) · [Mẫu gameplay chuẩn Unity](gameplay-template.md) · [Kiểm thử và cân bằng](playtest-and-balance.md) · [Quy trình phát triển](../00-development/workflow.md) · [Hợp đồng làm việc (AGENTS.md)](../../AGENTS.md)

---

<a id="backlog-10-pr"></a>

<a id="online-progress"></a>

## Tiến độ theo mã nguồn ngày 18/12/2026

| Phạm vi | Trạng thái | Có thể kiểm tra |
| --- | --- | --- |
| ONL-01–02 | Đã merge vào `main` | API, PostgreSQL, tài khoản, nhân vật, vé vào game và menu Online/Offline |
| ONL-03–04 | Đã merge vào `main` đến `7cbdbdf` | Dedicated, tám vùng có Physics2D riêng, chuyển vùng, dự đoán di chuyển và đồng bộ người cùng vùng |
| ONL-05 | Đã merge vào `main` qua [PR #16](https://github.com/nrin31266/rpg-online/pull/16) | Quái và Boss dùng chung, kiểm tra chiêu, đóng góp, thưởng và ghi nhận vật phẩm rơi theo lần chết qua V002 |
| ONL-06 | Đã merge vào `main` qua [PR #17](https://github.com/nrin31266/rpg-online/pull/17) | Nhặt đồ, túi 60 ô, kho 40 ô, NPC, cường hóa, chuyển giao, ngoại hình và bình hồi phục qua V003. Xem [phạm vi khôi phục](../02-technical/online-and-persistence.md#potion-durability) |
| ONL-07 | Đã merge vào `main` qua [PR #18](https://github.com/nrin31266/rpg-online/pull/18) | [Nhiệm vụ Online P0](../01-design/quests-and-narrative.md#online-p0), quyền nhận riêng, nhập phái, học chiêu, thuộc tính và checkpoint qua V004 |
| ONL-08 | Đã merge vào `main` qua [PR #19](https://github.com/nrin31266/rpg-online/pull/19) | Chat theo vùng, hai đài riêng, tỷ thí 1v1, [giữ cược và trả thưởng qua V005](../02-technical/online-and-persistence.md#online-duels), trả Q9 riêng |
| ONL-09 | Đã merge vào `main` qua [PR #20](https://github.com/nrin31266/rpg-online/pull/20) | [Nối lại phiên và kiệt sức](../02-technical/online-and-persistence.md#profile-authority), chống ghi trùng, kiểm tra hoàn cược và giảm lưu lượng |
| ONL-10 | Đã merge qua [PR #21](https://github.com/nrin31266/rpg-online/pull/21) | [Build và Compose](../00-development/setup.md#demo-compose) · [Báo cáo](online-01-10-report.md) |
| ONL-11 | Đã merge qua PR #22, chưa nghiệm thu hai máy LAN | [Máy chủ độc lập, đăng nhập và DEV](../00-development/setup.md#lan-world) · [Tiến trình](../01-design/quests-and-narrative.md#online-p0) |
| ONL-12 | Menu DEV trên Client phát hành, giao thức 12 | [F12, tốc độ, vùng đánh, chuyển bản đồ](../00-development/setup.md#menu-dev-công-khai-onl-12) |
| ONL-13 | [GitHub đã phát hành ba Client](https://github.com/nrin31266/rpg-online/releases/tag/game-38f4cc07e-1797610198) và deploy Azure với Server Mono. Linux đã tới màn hình đăng nhập. Còn thử Windows, macOS và xác minh bản Server IL2CPP | [CD, tải game và khôi phục](../00-development/deploy-and-release.md) |

Bảng dưới mô tả mục tiêu từng gói. Tên gói tin, tần suất dự kiến và ví dụ API trong kế hoạch có thể khác bản chạy hiện tại. Xem [cách chạy và kiểm thử](../00-development/setup.md#unity-build) và [ranh giới runtime](../02-technical/gameplay-runtime.md#runtime). Kết quả loopback chưa xác nhận các gate LAN, tải và phục hồi.

## 1. Bảng Danh Mục Công Việc (10 Gói Việc = Tối Đa 10 PR — Thứ Tự DAG Sạch)

> **Quy ước vận hành:**
> - **Mục tiêu 10 PR gọn, dứt điểm:** Chia thành **5 Đợt theo DAG sạch** (mỗi gói `ONL-xx` = **1 PR sạch vào `main`** có test + kiểm chứng rõ ràng, giữ khả năng demo tăng tiến sau từng đợt).
> - **Ưu tiên:** `P0` (Bắt buộc để demo 3–4 người chơi trọn vẹn từ Đăng nhập → Đánh quái/Boss/Quest → Giao dịch/Cường hóa → PvP), `P1` (Hoàn thiện độ bền reconnect/anti-cheat nhẹ/tối ưu băng thông cho buổi demo không sập giữa chừng).
> - **Cỡ tham khảo:** `S` (0.5–1 ngày), `M` (1–2 ngày), `L` (2–3 ngày), `XL` (3–5 ngày).
> - **Đường dẫn API:** Tiền tố Public REST dùng `/api/v1/...`, đường dẫn nội bộ chỉ dành cho Dedicated Server dùng `/internal/v1/...` (chi tiết hợp đồng ở **Mục 6**).

| Mã PR | Đợt | Ưu tiên | Nhóm | Tên gói việc (1 PR độc lập) | Cỡ | Phụ thuộc | Liên quan | Tóm tắt tính năng chính & Trọng tâm kỹ thuật | Hợp đồng / API / Mạng chính |
|---|---|---|---|---|---|---|---|---|---|
| **ONL-01** | Đợt 1 | P0 | Kiến trúc & Backend | **Chốt Stack Online, Dựng Backend Bền Vững + PostgreSQL + Docker + Auth/Ticket/Lease API** | L | - | ONL-02..10 | Chốt dứt điểm Stack ở Mục 2.3 (cập nhật đồng bộ `AGENTS.md`, `online-and-persistence.md`, `roadmap.md`). Dựng `apps/backend/` + `packages/huyenlo-contracts/` + schema `V001__...sql` (11 bảng cốt lõi) + Docker PostgreSQL. Triển khai hash mật khẩu (BCrypt/Argon2), JWT phiên ngắn hạn, **One-Time Game Ticket (TTL 60s)**, **Single-Writer Character Lease (heartbeat 30s / expiry 90s)**, API tạo/lấy danh sách nhân vật. Có Admin CLI/seed sẵn 4 tài khoản demo. | `POST /api/v1/auth/{login,register,refresh}`, `GET/POST /api/v1/characters`, `POST /api/v1/characters/{id}/ticket`, `POST /internal/v1/leases/{claim,heartbeat,release}` |
| **ONL-02** | Đợt 1 | P0 | Client Auth & Entry | **Nối Start Menu Unity vào Auth Online, Tạo/Chọn Nhân Vật & Cấu hình Server LAN/WAN** | M | ONL-01 | ONL-03, ONL-04 | Thay thế `OfflineProfileStore` ở luồng Start Menu (`ArenaStartMenuWindow.cs`) bằng `OnlineBackendClient`: đăng nhập/đăng ký (nhận `username`/`password` ≥ 4 ký tự `a-z0-9`), chọn hoặc tạo nhân vật (`characterName`, `headIndex`, giữ kiểu tóc cố định khi vào game), xin **One-Time Ticket (60s)**, truyền `gameServerEndpoint` + `ticket` tới bước kết nối. Giữ cờ `-offline` / Dev Toggle để vẫn chạy bộ test offline cũ không đứt mạch. | `POST /api/v1/auth/*`, `GET/POST /api/v1/characters`, `POST /api/v1/characters/{id}/ticket` |
| **ONL-03** | Đợt 1 | P0 | Mạng & Hạ tầng | **Tích hợp FishNet 4.7.5 (Tugboat UDP), Dedicated Headless Server & Tách 8 Zone `PhysicsScene2D`** | XL | ONL-01, ONL-02 | ONL-04..10 | Cài SDK mạng vào `apps/game-unity` (`Packages/manifest.json` + `.lock`). Xử lý **bẫy số 1 của repo**: tách 8 Zone trong `CombatArena.unity` (hiện đều chồng tọa độ `0,0,0`) thành **8 sub-scene chạy `LocalPhysicsMode.Physics2D`** trên Dedicated Server thông qua Scene Stacking; chuyển toàn bộ `Physics2D.*` tĩnh trong `BambooProbeSkills.cs` về `gameObject.scene.GetPhysicsScene2D()`. Server nhận `ticket` khi kết nối, gọi `claim` từ Backend, spawn nhân vật đúng Zone/SafeAnchor và hỗ trợ chuyển Zone qua `EdgeExit` (lưu `MapId` đích + cập nhật observer). | FishNet Auth + SceneManager (`LocalPhysicsMode.Physics2D`), `POST /internal/v1/leases/claim`, `ZoneTransferIntent` |
| **ONL-04** | Đợt 2 | P0 | Người chơi & Di chuyển | **Đồng bộ N Người Chơi Thật (`PlayerActorRig`), Prediction/Reconciliation 2D, Interest & Inspect** | XL | ONL-03 | ONL-05, ONL-08, ONL-09 | Thay `ArenaAmbientPlayersSession` bằng người chơi thật kết nối chung Zone: tạo `NetworkPlayerAvatar` dùng chung 100% `PlayerActorRig`, `PlayerVisualCore` và `PlayerProfileCardView` (cấm tạo prefab rời khác tỉ lệ). Thêm **Client-Side Prediction & Server Reconciliation** cho `BambooProbeMotor` (tích phân vận tốc ngang, **nhảy 2 nhịp**, **rơi sàn One-Way từng người không ảnh hưởng người khác**, **nước nông**). Đồng bộ Overhead HUD (tên trắng, thanh máu theo phái khi có target/PvP), Focus + Menu tương tác `Xem thông tin` (đọc snapshot thật từ server). | `MoveInputPayload` (tick, moveAxis, jumpHeld/Pressed, dropPressed), `AuthoritativeMotorState`, `NetworkPlayerSnapshot`, `InspectQueryRpc` |
| **ONL-05** | Đợt 2 | P0 | Chiến đấu & Thế giới | **Chiến đấu & Thế giới Server-Authoritative: Co-Farm N Người, Linh Biến, Boss & Auto Intent** | XL | ONL-03, ONL-04 | ONL-06, ONL-07, ONL-09 | Server độc quyền mô phỏng toàn bộ `BambooProbeCombatSession`, `BambooProbeSkills` & `BossPhaseRules` (Client chỉ gửi Intent `CastSkillIntent` + gửi vị trí gợi ý focus, không bao giờ gửi damage): chuẩn Kiếm/Cung đánh lan, hiệu ứng Bỏng/Đóng Băng/Làm Chậm, `Threat/Contribution` N người (**Boss ngưỡng 10% damage** theo `BossPhaseRules`), Boss telegraph `Cuồng Mạch` không đơ khi 1 người chạy khỏi tầm. Đồng bộ sinh/hồi sinh quái, **Linh Biến 1–3 con/loài/map (max 6)**. Giữ nguyên luật **Auto Hunt (`Thiên Biến Lệnh`)**: không auto Boss, tùy chọn tách Linh Biến (bật ưu tiên tele / tắt bỏ qua kể cả map 1 loài), Client gửi input/Intent giống người thật để Server kiểm chứng tốc độ/tầm. | `SelectFocusIntent`, `CastSkillIntent`, `AutoHuntStepIntent`, `MobDeltaSnapshot` (HP/State/Status/LinhBien), `BossPatternEvent`, `DamagePopupRpc` |
| **ONL-06** | Đợt 3 | P0 | Kinh tế & Độ bền | **Đồ Rơi (`world_loot`), Túi 60/Kho 40, Trang bị, Shop, Cường hóa (+4/+8), Chuyển hóa & Thuốc (`POT-01`)** | XL | ONL-05 | ONL-07, ONL-08 | Toàn bộ tài sản chạy qua Backend ACID với `commandId` (receipt-before-revision) + `expectedRevision`: nhặt `world_loot` chung/cá nhân có **row-lock `SELECT ... FOR UPDATE`** chống 2 người nhặt 1 món; Túi 60 / Kho 40 (`Split`/`SortAndMerge`/`Discard`); Mặc/tháo trang bị cập nhật `EquipmentStatEvaluator` ở Server **và** broadcast ngoại hình sang `PlayerActorRig` của các client xung quanh; Shop Yên Thảo/Bách Luyện/Mộc Ấn; Cường hóa +1..+8 (thuộc tính ẩn +4/+8); Chuyển hóa. **Bình HP/MP (`POT-01`)**: Server trừ RAM và hồi máu **ngay tại tick** rồi đẩy lệnh durable bất đồng bộ theo `commandId + sequence` xuống Backend; Food hồi theo server clock. | `PickupLootIntent`, `EconomyActionIntent` (`Buy`/`Sell`/`Equip`/`Enhance`/`Transfer`/`Split`/`Merge`/`Discard`), `UseConsumableIntent`, `POST /internal/v1/economy/commit`, `POST /internal/v1/loot/claim` |
| **ONL-07** | Đợt 3 | P0 | Nhiệm vụ & Tiến trình | **Lưu Bền Vững Nhiệm Vụ Q1–Q12, Vật Phẩm Riêng, Nhập Phái Q6, Thuộc Tính, Bí Kíp & Checkpoint** | L | ONL-05, ONL-06 | ONL-08, ONL-09 | Nối `QuestSession` & `QuestStateMachine` với Backend: nhận/nói chuyện/trả Q1–Q12 có `MobIdentity` provenance + **Personal Quest Entitlement** (đồ Q ẩn hoàn toàn với người chơi khác, mất TTL khi đổi map vẫn giữ quyền khôi phục ở map nguồn, đầy túi không mất). **Nhập phái Q6** ghi atomically `class_id + class_chosen_level` (bảo toàn HP tối đa khi vào Cung muộn), reset điểm Lv 5 một lần duy nhất, học bí kíp S1/S2/S3, cộng STR/VIT/INT/AGI, Điểm Hành Trình. Lưu **Periodic Checkpoint mỗi 30s** + **Critical Checkpoint** khi đổi Zone / chết / nhận-trả Quest / trước PvP. | `NpcDialogueIntent`, `QuestTurnInIntent`, `ClassAdmissionIntent`, `AllocateAttrIntent`, `POST /internal/v1/quests/commit`, `POST /internal/v1/checkpoints` |
| **ONL-08** | Đợt 4 | P0 | Tương tác & PvP | **Map Chat Realtime & PvP 1v1 Thật tại Luận Võ Đài (`pvp_escrows` ACID, 10s Prep, 120s Fight)** | L | ONL-04, ONL-06, ONL-07 | ONL-09, ONL-10 | **Map Chat**: gửi tin qua Dedicated Server phát đúng trong Zone hiện tại, hiện bubble trên đầu `PlayerActorRig` + log `[H]`, rate-limit chống spam. **PvP 1v1 thật**: nút `Thách đấu` ngay trong menu tương tác người chơi hoặc qua NPC Hạo Vũ (hỗ trợ Q9), 10 mốc cược Vàng. Backend khóa **2 dòng `characters` theo thứ tự `character_id ASC`** để `HELD` escrow + ghi pre-Arena checkpoint trong 1 transaction. Vào **Luận Võ Đài** riêng cặp đấu: hồi đầy HP/MP, **10s chuẩn bị đi tự do**, **120s đánh thật**; xử lý đủ `WIN`/`LOSE`/`DRAW` (90% pot / 90% stake) & `FORFEIT`/`SYSTEM_ABORT`, cộng `Journey +200`, khôi phục về Vân Khê Thôn với HP/MP trước trận hoặc tự thoát sau 60s. | `MapChatIntent`, `PvpInviteIntent`, `PvpAcceptIntent`, `POST /internal/v1/pvp/{hold,bind,active,pulse,settle,abort}` |
| **ONL-09** | Đợt 4 | P1 | Ổn định & Tối ưu | **Reconnect Grace 15s, Orphan Reconciler, Kiệt Sức Online, Tối ưu Băng Thông & Anti-Cheat Demo** | L | ONL-06..08 | ONL-10 | **Reconnect Grace 15s**: giữ nhân vật 15s khi rớt mạng tạm thời, dùng `resumeToken` 1 lần + fencing `sessionGeneration` để nối lại đúng tọa độ/HP/MP/CD (trừ PvP đang `ACTIVE` xử thua ngay). **Backend Reconciler**: job nền dọn `HELD` quá 60s hoặc `ACTIVE` mồ côi quá 90s không có receipt hoàn trả Vàng 100%. **Kiệt sức online (`HP=0`)**: reconnect không tự hồi máu, khóa hành động tới khi dùng `Hồi Sinh Phù` hoặc `Về nơi an toàn`. Tối ưu băng thông (Quantized snapshot 20Hz, chỉ sync Zone đang có người, strip UI/VFX/Audio ở `UNITY_SERVER`) + kiểm tra tốc độ/tầm/CD phía Server + UI Connecting/Reconnecting. | `ReconnectTicket` (`resumeToken`, `sessionGeneration`), `OrphanReconcilerWorker`, `DeathReviveIntent` |
| **ONL-10** | Đợt 5 | P0 | Đóng gói & Demo | **Docker Compose 1 Lệnh, Build Client/Server Độc Lập & Kiểm Thử E2E Demo 4 Người Chơi Thật** | M | ONL-01..09 | Toàn hệ thống | Tạo pipeline build Headless Linux Dedicated Server + Client Windows/Linux; `docker-compose.yml` khởi chạy 1 lệnh gồm **PostgreSQL + Backend API + Unity Headless Server**. Chạy bộ test tự động 2+ client thật với Backend/DB thật + **bộ kịch bản Demo thực địa 4 máy/4 cửa sổ đồng thời** (4 người đăng nhập, tách map độc lập, co-farm Boss `Cuồng Mạch`, tranh nhặt loot, cường hóa đổi ngoại hình, Q1–Q12 lưu qua restart, PvP cược Vàng, rút cáp reconnect 15s). Chốt tài liệu bàn giao vận hành Demo. | `docker compose up`, CLI Server/Client args (`--server --port`, `--api-url`, `--offline`) |

```mermaid
flowchart LR
  W1A["ONL-01: Stack + Backend + DB + Ticket/Lease"] --> W1B["ONL-02: Start Menu Auth + Select"]
  W1A --> W1C["ONL-03: FishNet + 8 PhysicsScene2D + Ticket Spawn"]
  W1B --> W1C
  W1C --> W2A["ONL-04: PlayerActorRig Sync + Prediction 2D + Inspect"]
  W2A --> W2B["ONL-05: Server Combat + Linh Bien + Boss + Auto"]
  W2B --> W3A["ONL-06: Loot + Inventory/Gear + Enhance + POT-01"]
  W2B --> W3B["ONL-07: Quests Q1-Q12 + Class Q6 + Checkpoint 30s"]
  W2A --> W4A["ONL-08: Map Chat + PvP 1v1 Escrow"]
  W3A --> W4A
  W3B --> W4A
  W3A --> W4B["ONL-09: Reconnect 15s + Reconciler + Optimize"]
  W3B --> W4B
  W4A --> W4B
  W4B --> W5["ONL-10: Docker 1-Command + Builds + Demo E2E 4 Nguoi"]
```

---

<a id="process-and-tech-choice"></a>

## 2. Quy Trình Làm Việc Bắt Buộc, Quyền Sửa Xuyên Tầng & Nghiên Cứu Công Nghệ

### 2.1 Quy trình 5 bước bắt buộc (Self-Research + Plan-First + Phản biện)

> [!CAUTION]
> **CẤM TUYỆT ĐỐI** đưa cộc lốc mã gói việc (kiểu *"làm ONL-05 đi"*) cho AI Agent tự viết code và commit mù quáng! Làm vậy gần như chắc chắn sẽ đụng phải: dùng nhầm `Physics2D.Raycast` mặc định thay vì `GetPhysicsScene2D()`, làm gãy tọa độ chồng `(0,0)` giữa 8 Zone, cho Client tự gửi damage, đứt fencing `sessionGeneration`, hoặc nhầm khóa dòng `characters` gây deadlock PostgreSQL khi PvP/nhặt đồ đồng thời.

Mỗi PR (`ONL-01` → `ONL-10`) bắt buộc đi qua **5 bước**:
1. **Đọc đặc tả & file sở hữu:** Đối chiếu [Online & Persistence](../02-technical/online-and-persistence.md), [Gameplay Runtime](../02-technical/gameplay-runtime.md) và các mục **3, 4, 5, 6, 7** trong tài liệu này.
2. **Mở code hiện có trong `apps/game-unity/`:** Kiểm tra đúng các class offline đang chạy (xem danh sách chính xác ở từng `ONL-xx` ở **Mục 7**) để tách ranh giới Client Presentation / Server Simulation / Backend Persistence mà không đập đi viết lại UI/Domain đã chạy tốt.
3. **Bắt Agent lập Kế hoạch chi tiết (chưa sửa file):** Dùng mẫu Prompt ở **Mục 8.1**, buộc Agent nêu rõ file chạm tới, sơ đồ message/API, cách khóa DB/chống race, ảnh hưởng tới 8 mạch liên kết chéo và bài test chứng minh.
4. **Phản biện Plan trước khi code:** Soi ngược Plan với 4 ranh giới ở **Mục 2.2** — đặc biệt giữ nguyên bộ test offline hiện hữu không bị vỡ trong giai đoạn chuyển tiếp.
5. **Kiểm chứng trước khi mở PR vào `main`:** Chạy `tools/check_doc_links.py`, `check_unity_project.py`, EditMode/PlayMode test liên quan, test Backend/DB thật (từ `ONL-01`), và chạy **≥ 2 Client kết nối Dedicated Server** (từ `ONL-03` trở đi).

### 2.2 Quyền sửa xuyên tầng & 4 ranh giới bắt buộc giữ vững

Team có toàn quyền tinh chỉnh cấu trúc file nội bộ, tạo thêm DTO/endpoint hoặc gộp cấu hình khởi động giữa Client/Server/Backend cho mượt trải nghiệm người chơi, **miễn giữ vững 4 ranh giới cốt lõi của [AGENTS.md](../../AGENTS.md)**:
1. **Một nguồn Gameplay & Định nghĩa duy nhất:** Client và Dedicated Server build từ cùng project `apps/game-unity` (dùng `#if UNITY_SERVER` / `#if !UNITY_SERVER` để tách phần chạy đầu máy và phần hiển thị). Không viết lại một engine combat/vật lý thứ hai bằng Java/C#/Go ở Backend Web API.
2. **Client tạo Intent — Dedicated Server quyết định Realtime — Backend giữ ACID:** Client không bao giờ gửi damage, XP, rơi đồ hay trạng thái hoàn thành quest. Dedicated Server không truy vấn SQL trực tiếp; Backend giữ PostgreSQL, khóa dòng và biên nhận (`commandId`).
3. **Không đưa bí mật vào Client Build:** Client chỉ giữ JWT phiên người chơi & địa chỉ cấu hình Server/API. Khóa bí mật dịch vụ nội bộ (`X-Server-Secret`) chỉ nằm trong biến môi trường của Dedicated Server và Backend Web API.
4. **Giữ sạch Asset & Metadata Unity:** Luôn giữ Force Text + Visible Meta Files; di chuyển/tạo mới file `.cs`/Scene/Prefab luôn giữ đủ `.meta` và kiểm tra bằng `check_unity_project.py`. Không để thư mục `_Recovery/` lọt vào Git.

<a id="tech-comparison"></a>

### 2.3 Công nghệ đang dùng

- Unity `6000.5.9f1` tạo hai bản Linux từ cùng project. [Manifest](../../apps/game-unity/Packages/manifest.json) pin FishNet `4.7.5`. NetworkManager dùng Tugboat UDP mặc định, cổng game 7770.
- [Backend](../../apps/backend/HuyenLo.Backend/HuyenLo.Backend.csproj) dùng ASP.NET Core 8 Minimal API, Dapper và Npgsql. [Compose](../../infra/docker/docker-compose.yml) chạy PostgreSQL 16 và API. API xử lý giao dịch, Dedicated mô phỏng thế giới.
- Luật gameplay dùng chung nằm trong Unity. Backend kiểm tra phiên, revision và tính hợp lệ của giao dịch theo [hợp đồng lưu trữ](../02-technical/online-and-persistence.md).

---

<a id="current-code-snapshot"></a>

## 3. Ảnh Chụp Kỹ Thuật Hiện Trạng `apps/game-unity/` (Code-Verified Trước `ONL-01`)

### 3.1 Thành phần ĐÃ CHẠY TỐT, giữ nguyên & tái sử dụng trực tiếp (~75–80%)

1. **Lớp Domain thuần C# (`apps/game-unity/Assets/Gameplay/Runtime/Domain/HuyenLo.Gameplay.Domain.asmdef`):**
   - Không phụ thuộc `UnityEngine` nặng về render, đóng gói sẵn `ProgressionCurve.cs` (EXP/cấp Lv 1–20), `BossPhaseRules.cs` (ngưỡng 10% damage credit & phase `Cuồng Mạch`), `GroundLootDomain.cs`, `QuestCatalog.cs` & `QuestStateMachine.cs` (đủ Q1–Q12), `WorldInteractableDomain.cs`, `ZoneMapMatrixData.cs`. Dedicated Server và Client dùng chung trực tiếp.
2. **8 Khu vực Gameplay thật trong `CombatArena.unity`:**
   - 2 khu an toàn: `mock_vankhe` (Vân Khê Thôn), `mock_thanhtrucvien` (Thanh Trúc Viện).
   - 5 map farm + Boss: `mock_suonghoa` (Sương Hoa Nguyên), `mock_trucanhlam` (Trúc Ảnh Lâm), `mock_bachvannhai` (Bạch Vân Nhai), `mock_xichnhamcoc` (Xích Nham Cốc), `mock_coancamdia` (Cổ Ấn Cấm Địa).
   - 1 đấu trường: `mock_luanvodai` (Luận Võ Đài).
   - Toàn bộ artwork, parallax, one-way colliders, nước nông và spawners đều đã được duyệt nghiệm thu cục bộ.
3. **Bộ Visual & Rig dùng chung (`PlayerActorRig.cs`, `PlayerVisualCore.cs`, `PlayerProfileCardView.cs`):**
   - Đã thống nhất hoàn toàn 1 khuôn hiển thị thân/đầu/kiểu tóc/vũ khí/áo/hiệu ứng chém-bắn và bảng 6 ô trang bị `Xem thông tin` cho cả người chơi chính, người chơi khác (`RemotePlayerActor`) và đấu thủ võ đài (chốt xong trong PR #8 và PR #9).
4. **Hệ thống HUD & Menu hoàn chỉnh (`ArenaStartMenuWindow.cs`, `ArenaHudView.cs`, `ArenaTravelChart.cs`, `ArenaUiRouter.cs`, `ArenaUtilityPopovers.cs`):**
   - Start Menu có Đăng nhập / Đăng ký / Tạo nhân vật chọn kiểu tóc / Chọn nhân vật sẵn UI nền nghệ thuật + điều hướng bàn phím đầy đủ.
   - HUD đã tối ưu nested `Canvas` riêng cho `LocalMap`, `AutoLootRange` và `QuestTrackerCard`; modal Kiệt sức giữ đáy stack an toàn khi mở Cài đặt; `Thiên Biến Lệnh` đã tách riêng Săn Linh Biến kể cả trên map 1 loại quái.
5. **Hệ thống Economy & Equipment Rules (`InventoryContainer.cs`, `EquipmentStatEvaluator.cs`, `EnhancementRules.cs`, `ShopRules.cs`, `ArenaItemCatalog.cs`):**
   - Đã có sẵn cấu trúc 60 ô túi / 40 ô kho, tách/gộp/sắp xếp, cường hóa +1..+8 (ẩn +4/+8), chuyển hóa, 50 vật phẩm 4 phẩm chất và quy tắc Vendor từng NPC.

### 3.2 6 Bẫy Offline Bắt Buộc Phải Gỡ Khi Lên Online

| # | Bẫy phát hiện từ mã nguồn hiện tại | Tác hại nếu giữ nguyên khi chạy Online | Cách tháo bẫy dứt điểm (PR xử lý) |
|---|---|---|---|
| **1** | **Tất cả 8 Zone trong `CombatArena.unity` nằm chồng tại `m_LocalPosition = (0, 0, 0)`** (`defaultEntryPos` đều nằm trong dải `x: 3..69`, `y: 2.3..18`, và `ArenaMockZoneManager.SwitchZone` dùng `SetActive(true/false)` trên `mapRoot`) | Trên Dedicated Server chỉ có 1 người/nhiều người trên 1 máy chủ: không thể `SetActive(false)` map A khi vẫn có người đang đứng ở map A; nếu bật cả 8 `mapRoot` tại `(0,0,0)` thì **collider, quái và người chơi của 8 map đâm sầm vào nhau!** | **`ONL-03`:** Tách 8 `MockZone_*` ra **8 sub-scene riêng**, nạp trên Dedicated Server với `LoadSceneParameters(LoadSceneMode.Additive, LocalPhysicsMode.Physics2D)`. Mỗi Zone có **1 `PhysicsScene2D` biệt lập hoàn toàn**, Client vẫn chỉ tải 1 Zone scene mà nhân vật đang đứng. |
| **2** | **`BambooProbeSkills.cs` gọi `Physics2D.Raycast` / `OverlapPoint` tĩnh toàn cục** (dòng 249, 263, `HasSight`), khác với `BambooProbeMotor.cs` vốn đã dùng `gameObject.scene.GetPhysicsScene2D()` | Khi Server nạp nhiều scene `LocalPhysicsMode.Physics2D`, hàm tĩnh `Physics2D.*` chỉ bắn tia vào Scene đầu tiên (Default Scene), làm **mất tầm nhìn (LoS) / trượt ground check sai map** cho mọi người chơi ở Zone 2..8! | **`ONL-03`:** Sửa toàn bộ truy vấn 2D trong `BambooProbeSkills.cs`, `BambooProbeCombatSession.cs`, `GroundLootSession.cs`, `WorldInteractableSession.cs` sang `gameObject.scene.GetPhysicsScene2D().Raycast(...)` / `OverlapPoint(...)`. |
| **3** | **`BambooProbeCombatSession.cs` & `ArenaEconomySession.cs` giả định chỉ có 1 `motor` (1 player duy nhất)** | Server chạy nhiều người cùng lúc sẽ bị ghi đè `PlayerHP`, `PlayerLevel`, `Focus`, `Buffs`, không tách được threat hay nhặt đồ N người. | **`ONL-04` / `ONL-05`:** Giữ nguyên công thức `StatsAtLevel`/`Skills`/`Mob AI`, nhưng tách trạng thái từng người chơi vào `ServerPlayerEntity` được quản lý qua `PlayerRegistry` keyed by `characterId` (không dùng FishNet `ClientId` làm khóa bền vững). |
| **4** | **`OfflineProfileStore.cs` lưu tài khoản + SHA256 không salt vào `PlayerPrefs`** | Không chia sẻ tài khoản giữa nhiều máy, dễ sửa file local, lộ định danh nếu chạy online. | **`ONL-01` / `ONL-02`:** Tài khoản online chuyển toàn bộ sang PostgreSQL (BCrypt/Argon2 + JWT + Ticket 60s). `OfflineProfileStore` chỉ chạy khi bật cờ `-offline`. |
| **5** | **`ArenaAmbientPlayersSession` & `BambooProbePracticeDuel` là AI giả lập cục bộ** | Nếu không tắt/thay thế, mỗi Client sẽ thấy AI giả chạy trùng và PvP đánh với bot thay vì người thật. | **`ONL-04` / `ONL-08`:** Tắt AI giả ở Online Mode, thay bằng `NetworkPlayerAvatar` đồng bộ từ Server; Q9 PvP nối thẳng vào hệ thống Thách đấu Escrow thật tại Luận Võ Đài. |
| **6** | **Render UI, FX burst (`ArenaFeedbackFxPresenter`), Damage Text (`BambooProbeCombatText`), Audio chạy chung vòng Update** | Server Headless Linux chạy 8 sub-scene + 4+ người mà không cắt UI/Audio/Particle sẽ ngốn CPU/RAM vô ích hoặc gây `NullReferenceException` trên batchmode. | **`ONL-03` / `ONL-09`:** Tách assembly/guard `#if !UNITY_SERVER` và kiểm tra `!Application.isBatchMode` ở toàn bộ lớp `Presentation/` và `UI/` khi chạy Server. |

### 3.3 Sơ đồ Kiến trúc Đích & Bố cục Thư mục Repo

```mermaid
flowchart LR
  C1["Unity Client 1..4<br/>(Render/Input/Prediction/UI)"] -->|"1. HTTP(S) Login/Select -> Ticket 60s"| BE["Backend Service<br/>(ASP.NET Core 8 Minimal API)"]
  BE <-->|"SQL ACID + Row Lock"| PG["PostgreSQL 16<br/>(V001 + V002)"]
  C1 <-->|"2. FishNet / Tugboat UDP"| GS["Unity 6 Dedicated Server (Headless Linux)<br/>8 Additive Scenes (LocalPhysicsMode.Physics2D)"]
  GS -->|"3. HTTPS Internal + X-Server-Secret<br/>Claim Ticket / Lease / Commit / Checkpoint"| BE
```

Bố cục đang dùng từ ONL-05

- `apps/game-unity/Assets/Gameplay/Runtime/Domain/` chứa luật dùng chung. `Runtime/Online/` chứa cấu hình, HTTP client và interface kết nối menu với runtime.
- `Runtime/Network/` giữ một assembly FishNet. `Client/` xử lý hiển thị và prediction, `Server/` xác nhận vé, mô phỏng và ghi thưởng, `Shared/` chứa bootstrap, thông điệp và dữ liệu dùng hai phía.
- `apps/game-unity/Assets/Gameplay/Scenes/` có CombatArena, DedicatedServer và tám scene xuất trong `Zones/`.
- `apps/backend/HuyenLo.Backend/` có API, Contracts và Sql. `infra/docker/` có cấu hình DB và API. Dedicated chạy riêng.

### 3.4 Luật Kiểm Định & CI Bắt Buộc

Theo `.github/workflows/validate.yml`, mọi PR vào `main` cần giữ xanh:
1. `python tools/check_doc_links.py` (không vỡ link/anchor Markdown).
2. `python -m unittest discover -s tools/tests -v`.
3. `python .agents/skills/unity-csharp-scripting/scripts/check_unity_project.py apps/game-unity` (0 lỗi `.meta`/GUID).
4. `python .githooks/check_staged_files.py --all` & `git diff --check`.
5. Chạy EditMode và PlayMode liên quan. Khi thay đổi hợp đồng Online, kiểm tra thêm Backend và nhiều Client thật.

---

<a id="technical-handbook"></a>

## 4. Cẩm Nang Kỹ Thuật Thực Chiến (Unity Client ↔ Dedicated Server ↔ Backend)

### 4.1 Multi-Zone `LocalPhysicsMode.Physics2D`, Chuyển Map & Interest Management
- **Quy tắc Vàng:** Trong `ONL-03`, Dedicated Server giữ sẵn 8 additive Zone scene (`LoadSceneParameters(LoadSceneMode.Additive, LocalPhysicsMode.Physics2D)`) — tốn rất ít RAM vì Server không tải sprite/audio ở `-batchmode -nographics`, và có thể tạm dừng Mob AI ở Zone vắng người.
- **Bẫy bắt buộc #1 — `LocalPhysicsMode.Physics2D` KHÔNG tự mô phỏng:** Theo tài liệu chính thức FishNet *Scene Stacking*, mọi `PhysicsScene2D` phụ được tạo bằng `LocalPhysicsMode.Physics2D` **không tự step cùng Default Physics Scene**; Dedicated Server bắt buộc gọi `physicsScene2D.Simulate(dt)` (và `Physics2D.SyncTransforms()` khi thay đổi Transform ngoài step) trong tick simulation của từng Zone.
- **Bẫy bắt buộc #2 — Thứ tự tham số `PhysicsScene2D.Raycast` & Helper không tĩnh:** Trên `PhysicsScene2D`, tham số `float distance` đứng **TRƯỚC** `ContactFilter2D` (`physicsScene.Raycast(origin, dir, distance, filter, results)` — ngược với `Physics2D.Raycast` toàn cục!). Toàn bộ hàm kiểm tra tầm nhìn/địa hình (`HasSight`, `FlyTo`, `CanPropagate`, ground/edge checks) phải là method gắn thực thể/nhận `PhysicsScene2D` tường minh từ `gameObject.scene.GetPhysicsScene2D()`.
- **FishNet `4.7.5` (`Tugboat` UDP) API đã kiểm chứng:**
  - `ServerManager.RegisterBroadcast<T>(Action<NetworkConnection, T, Channel>, bool requireAuthentication = true)` và `ServerManager.Broadcast<T>(NetworkConnection | HashSet<NetworkConnection>, T, bool requireAuthenticated = true, Channel = Channel.Reliable)`.
  - `ClientManager.RegisterBroadcast<T>(Action<T, Channel>)` và `ClientManager.Broadcast<T>(T, Channel = Channel.Reliable)`.
  - Luôn gán `NetworkObject` / scene observer theo Zone hiện tại (`SceneManager`) để Client không nhận snapshot quái/đạn/chat của map khác.
- **Chuyển Zone không rớt kết nối (`EdgeExit`):**
  1. Client chạm/kích hoạt `EdgeExit` gửi `ZoneTransferIntent(exitId)`.
  2. Server kiểm tra `actor.HP > 0`, đúng vị trí, đạt điều kiện quest/cổng (`QuestUnlock`), ghi Critical Checkpoint sang Backend với `map_id` mới.
  3. Server chuyển GameObject của người chơi sang sub-scene đích (FishNet `SceneManager.AddConnectionToScene` + gỡ khỏi scene cũ) và cập nhật `Observer` để Client lập tức dừng nhận Mob/Player của map cũ, tải Additive Zone mới ở Client, giữ nguyên kết nối UDP & phiên đăng nhập.

### 4.2 Client-Side Prediction & Reconciliation Cho Di Chuyển 2D NSO-Style
- `BambooProbeMotor.cs` đã tách rất sạch hàm `SubmitIntent(...)` và `Step(float deltaTime)` (chạy cùng vòng lặp vật lý `FixedUpdate` 50Hz / hoặc đồng bộ theo TickRate 30–50Hz của FishNet).
- **Cách đồng bộ chuẩn cho di chuyển 2D mượt mà trên Ping 20–120ms:**
  - Client gửi gói `MoveInputPayload` gọn gồm `{ uint tick, sbyte moveAxis, bool jumpPressed, bool jumpHeld, bool jumpReleased, bool sinkPressed }`.
  - **Cả Client lẫn Server** cùng gọi `BambooProbeMotor.Step(tickDelta)` trên `PhysicsScene2D` của đúng Zone hiện tại.
  - **Nhảy 2 nhịp (`Stage-1` / `Stage-2`) & Rơi sàn One-Way (`sinkPressed`):** giữ nguyên biến đếm trạng thái nhảy và cặp collider đang bỏ qua **cho riêng từng cặp `(playerCollider, platformCollider)`** (`Physics2D.IgnoreCollision`), không bao giờ tắt `Collider2D.enabled` toàn cục của nền!
  - Server gửi `AuthoritativeMotorState` (`tick, pos, vel, grounded, submerged, jumpStage`) về cho chủ sở hữu: nếu sai lệch `> 0.08 u` thì rewind & replay các input buffer còn lại; các người chơi khác nhìn thấy qua bộ nội suy trễ ~80–100ms (`NetworkPlayerInterpolator`), chuyển động mượt không giật.

### 4.3 Tách Realtime RAM vs Durable ACID (`commandId`, `expectedRevision`, Row-Lock) & Luật PostgreSQL/Dapper
- **Không gọi DB ở mỗi khung hình hay mỗi nhát chém:** Sát thương, hồi chiêu, trạng thái Bỏng/Băng, Food tick chạy 100% trên RAM của Dedicated Server.
- **Mọi giao dịch tài sản (`Buy`, `Sell`, `Equip`, `Enhance`, `Transfer`, `Split`, `Merge`, `Discard`, `LootClaim`, `QuestTurnIn`, `ClassAdmit`, `PvpEscrow`) phải qua Backend ACID:**
  1. Dedicated Server tạo `commandId` (UUID v4) cho mỗi ý định hành động. Nếu retry do timeout mạng phải **giữ nguyên `commandId` cũ**.
  2. Backend tra `mutation_receipts(command_id)` **TRƯỚC KHI** kiểm tra `expected_revision` (xem [Online & Persistence](../02-technical/online-and-persistence.md#persistence)):
     - Nếu `commandId` đã tồn tại với **cùng payload hash** → trả lại đúng `result` đã commit (không trừ tiền/cộng đồ lần 2!).
     - Nếu `commandId` tồn tại với **khác payload** → trả `409 IDEMPOTENCY_CONFLICT`.
     - Nếu chưa tồn tại → kiểm tra `lease_generation` hiện hành + `expected_revision`, khóa dòng bằng `SELECT ... FOR UPDATE`, cập nhật dữ liệu, tăng `revision + 1`, lưu receipt và `COMMIT` trong **1 Transaction duy nhất**.
  3. **Chống deadlock 2 người (PvP / Nhặt đồ):** Bất kỳ lệnh nào khóa nhiều dòng `characters` phải luôn sắp xếp khóa theo thứ tự **`character_id ASC`**.
  4. **Quy tắc PostgreSQL 16 + Dapper/Npgsql đã kiểm chứng thực tế:**
     - Cột `SMALLINT` trả `Int16` trong Npgsql: luôn cast `::int` trong SQL khi bind vào DTO/record dùng `int` (`class_id::int`, `head_index::int`, `location::int`).
     - Cột `TIMESTAMPTZ` trả UTC `DateTime` (không dùng `DateTimeOffset` trong Dapper tuple query để tránh lỗi `InvalidCastException`).
     - **Tuyệt đối không `DELETE` dòng `character_leases` khi `/internal/v1/leases/release`**: phải soft-expire (`UPDATE character_leases SET expires_at = '1970-01-01T00:00:00Z'::timestamptz`) để `session_generation` luôn tăng đơn điệu nghiêm ngặt, không bao giờ reset về `1`.
     - **Invariants cứng ở Backend & DB:** `CHECK` constraints (`gold >= 0`, `exp >= 0`, `hp >= 0`, `mp >= 0`, `stake_each >= 0`, `char_a_id < char_b_id`); kiểm tra `str + vit + intl + agi + unspent == 5 * (level - 1)`; cờ một chiều `reset_used` và `mp_tutorial_completed` chỉ đi từ `false → true`; `class_chosen_level` bất biến sau khi nhập phái lần đầu.

### 4.4 Bình HP/MP Realtime (`POT-01`), Food & Reconnect Grace 15s
- **Quy tắc `POT-01` (bắt buộc):** Khi người chơi bấm `[6]` / `[7]`:
  - Dedicated kiểm tra phiên, còn sống, cấp, lượng thiếu, hồi chiêu và tồn kho. Trước khi hồi, ghi bền lệnh tiêu một bình trên ổ đĩa của Server. Backend ghi giao dịch và cờ hướng dẫn MP bất đồng bộ theo [quy trình POT-01](../02-technical/online-and-persistence.md#potion-durability).
- **Reconnect Grace 15s & Fencing (ONL-09):**
  - Ngoài trận PvP, Dedicated giữ nhân vật tối đa 15 giây kể từ tín hiệu hợp lệ cuối. Phát hiện im lặng sau 3 giây. Nhân vật vẫn chịu sát thương. Client đang chạy dùng mã trong RAM để nối lại một lần, đổi thế hệ phiên và nhận trạng thái đầy đủ. Trong trận dùng [luật PvP](../02-technical/online-and-persistence.md#online-duels).
  - Hết hạn hoặc chủ động thoát thì lưu và trả lease. Đăng nhập mới dùng vé mới. Vùng farm dùng điểm an toàn. Nhân vật 0 HP vẫn kiệt sức. Nếu Dedicated sập, khôi phục từ dữ liệu đã ghi bền sau khi lease hết hạn. Xem [hợp đồng phiên](../02-technical/online-and-persistence.md#profile-authority).

### 4.5 Bảo Mật Phiên, One-Time Ticket (60s), Lease & Vệ sinh Secret
- **Vệ sinh Secret Client (`AGENTS.md`):** Không bao giờ nhúng `X-Server-Secret` hoặc giá trị mặc định nhạy cảm vào code biên dịch cho Client build! Getter `InternalServerSecret` bắt buộc bọc `#if UNITY_SERVER` (chỉ đọc từ `--internal-secret` / biến môi trường `HUYENLO_INTERNAL_SECRET` trên Server; không compile fallback secret vào bản Client).
- Chuỗi bắt tay chuẩn chống hack/đăng nhập trùng 2 máy:
  1. `Client` đăng nhập Backend nhận `accessToken` (JWT 15 phút) + `refreshToken`.
  2. Chọn nhân vật → `Client` gọi `POST /api/v1/characters/{id}/ticket` → nhận `ticketId` (TTL 60s, dùng 1 lần). Backend từ chối `409 LEASE_ACTIVE` nếu nhân vật đang online trên Server khác (ngoài cửa sổ grace).
  3. `Client` kết nối FishNet Dedicated Server gửi `{ ticketId, characterId }`.
  4. `Dedicated Server` gọi nội bộ `POST /internal/v1/leases/claim` (kèm header `X-Server-Secret`) để **đổi `ticketId` lấy `lease(characterId, serverId, sessionGeneration, expiresAt)` nguyên tử trong 1 transaction**.
  5. `Dedicated Server` ping `heartbeat` mỗi **30s**; nếu Dedicated Server sập, Lease tự hết hạn sau **90s** giúp người chơi đăng nhập lại được mà không kẹt acc vĩnh viễn.

### 4.6 Tối Ưu Băng Thông & Headless Stripping Cho Demo 3–4+ Người
- **Đồng bộ chuyển động.** Dedicated mô phỏng 50 Hz, gửi hiệu chỉnh cho chủ nhân 25 Hz. Lấy mẫu người khác và quái 20 Hz, tọa độ dùng số nguyên có dấu theo bước 0,01. Gửi thay đổi và cập nhật định kỳ trong cùng vùng. Xem [hợp đồng mạng](../02-technical/online-and-persistence.md#network-authority).
- **Cắt sạch gánh nặng đồ họa ở Server (`UNITY_SERVER`):** Không bật `Canvas`, `TMP_Text`, `AudioSource`, `ArenaFeedbackFxPresenter`, `BambooProbeCombatText`, `ParticleSystem`, `Cinemachine` trên Dedicated Server. Chỉ giữ Physics2D colliders, Motor, Combat AI, Spawn/Loot Logic và Network Adapter.

---

<a id="cross-cutting-matrix"></a>

## 5. Ma Trận 8 Mạch Liên Kết Chéo Toàn Hệ Thống Online (Coi Chừng Đứt Mạch)

| # | Mạch liên kết | Nơi phát sinh (Producer) | Hệ thống & Màn hình chịu tác động | Bẫy bắt buộc phải xử lý |
|---|---|---|---|---|
| **1** | **Auth → Ticket → Lease → Disconnect** | `ONL-01/02/03` (Backend + StartMenu) | Kết nối UDP, Kẹt acc, Reconnect 15s | Ticket 60s dùng 1 lần + atomic claim Lease; nếu rớt mạng khi ĐÃ mở PvP `ACTIVE` thì xử **FORFEIT** ngay, tuyệt đối không giữ grace 15s trong đấu trường. |
| **2** | **Đổi Map (`EdgeExit` / SafeAnchor)** | `ONL-03` (`ZoneTransferIntent`) | `PhysicsScene2D`, Observer lọc người/quái, `LocalMap`, Checkpoint DB | Chuyển cả Physics scene lẫn Network scene observer đồng bộ; ghi `destinationMapId` xuống `recovery_checkpoints` TRƯỚC khi thả spawn; xóa sạch state nhảy/nền one-way khi sang map mới. |
| **3** | **Trang bị / Cường hóa → Chỉ số & Ngoại hình** | `ONL-06` (`Equip` / `Enhance +4/+8`) | `EquipmentStatEvaluator`, MaxHP/MaxMP Server, `PlayerActorRig`, `Inspect` | Mọi client cùng Zone phải nhận cập nhật `EquipmentVisualSummary` (`outfitId`, `weaponId`, `armorTier`, `enhanceTier`) để nhìn thấy người bạn mặc đồ mới + khung `Xem thông tin` đúng số thật. Đổi đồ làm tụt MaxHP chỉ clamp HP hiện tại, **không hồi đầy máu miễn phí**. |
| **4** | **Co-Farm Death (Quái / Linh Biến / Boss 10%)** | `ONL-05` (`BambooProbeCombatSession`) | EXP, Vàng, Điểm Hành Trình, `world_loot`, Quest credit N người | Chốt `threatTable` & danh sách người đủ điều kiện **trước** khi đổi trạng thái chết của Mob/Boss; Boss yêu cầu tổng sát thương >= **10% MaxHP** (`BossPhaseRules`). Một cái chết gom tất cả phần thưởng + entitlement của N người gửi Backend xử lý atomically (không lặp công thức rơi đồ ở Backend). |
| **5** | **Nhặt Đồ (`world_loot`: FFA vs Quyền Riêng)** | `ONL-05/06` (`GroundLootSession`) | `world_loot` DB, Túi 60 ô, Broadcast biến mất | Đồ thường hết hạn bảo vệ 30s thành nhặt tự do — dùng row-lock `claimed_by IS NULL` ở PostgreSQL để **2 người đứng cùng vị trí bấm nhặt cùng mili-giây chỉ 1 người trúng**; người thua nhận thông báo *"Đã có người nhặt"* và không kẹt UI. |
| **6** | **Bình HP/MP Realtime (`POT-01`) + Nhiệm vụ Q6** | `ONL-06/07` (`UseConsumableIntent`) | HP/MP tức thì, Cờ `mp_potion_tutorial_completed`, Túi | Server hồi máu ở RAM ngay, không đợi HTTP ACK mới cứu người chơi; gộp `mp_potion_tutorial_armed` / `completed` chung luồng giao dịch bình MP (không cho bán/dùng lặp stack đang chờ commit). |
| **7** | **Nhiệm vụ Q1–Q12 + Vật phẩm riêng + Nhập phái** | `ONL-07` (`QuestSession`) | `quest_progress`, Túi/Kho, Cổng mở bản đồ (`EdgeExit`), Q6 `ClassChosenLevel` | Vật phẩm Quest cá nhân (ví dụ Bàn Giao Mảnh / Ấn) **ẩn với người chơi khác**; nếu túi 60/60 khi đánh quái vẫn lưu `Pending Entitlement` trong DB để về sau nhặt lại tại map nguồn, không bắt cày lại từ đầu. |
| **8** | **PvP 1v1 Thật tại Luận Võ Đài (`pvp_escrows`)** | `ONL-08` (`PvpInvite/Accept`) | Túi Vàng 2 người, Điểm Hành Trình (+200), Pre-Arena Checkpoint, Reconciler | Khóa 2 dòng `characters` theo `character_id ASC` khi giữ cược `HELD` và lưu HP/MP/Vị trí trước trận. Trong võ đài **cấm Hồi Sinh Phù**, Food chạy theo giờ thật; hết trận hoàn HP/MP pre-Arena về Vân Khê Thôn (không đè checkpoint lỗi tọa độ võ đài). |

---

<a id="api-and-schema"></a>

## 6. Đặc Tả Hợp Đồng API, Giao Thức Realtime & Lược Đồ PostgreSQL Chuẩn

> Ghi chú: Toàn bộ hợp đồng dưới đây phản ánh trực tiếp luật từ [Online & Persistence](../02-technical/online-and-persistence.md) và cấu trúc dữ liệu trong `apps/game-unity/Assets/Gameplay/Runtime/`. Team có quyền mở rộng thêm trường khi làm từng PR nhưng **không được bỏ các trường bảo vệ an toàn (`commandId`, `expectedRevision`, `sessionGeneration`)**.

### 6.1 Public REST API (Unity Client ↔ Backend Web API)

| Nhóm | Method & Path | Payload / Tham số chính | Kết quả & Mã lỗi bắt buộc xử lý | PR sở hữu |
|---|---|---|---|---|
| **Auth** | `POST /api/v1/auth/register` | `{ username, password }` (`a-z0-9`, `4..20` ký tự) | `201 { accountId, accessToken, refreshToken }` · `409 USERNAME_EXISTS`, `400 VALIDATION_FAILED` | `ONL-01/02` |
| **Auth** | `POST /api/v1/auth/login` | `{ username, password }` | `200 { accountId, accessToken, refreshToken, characters[] }` · `401 INVALID_CREDENTIALS`, `403 ACCOUNT_DISABLED` | `ONL-01/02` |
| **Auth** | `POST /api/v1/auth/refresh` | `{ refreshToken }` | `200 { accessToken, refreshToken }` · `401 TOKEN_REVOKED` (single-flight refresh phía Client) | `ONL-01/02` |
| **Nhân vật** | `GET /api/v1/characters` | Bearer JWT | `200 [ { characterId, name, level, classId, headIndex, outfitId, weaponId, lastMapId } ]` | `ONL-01/02` |
| **Nhân vật** | `POST /api/v1/characters` | `{ name, headIndex }` | `201 { characterId, name, headIndex, level: 1, lastMapId: "mock_vankhe" }` · `409 NAME_TAKEN` | `ONL-01/02` |
| **Vào game** | `POST /api/v1/characters/{id}/ticket` | Bearer JWT | `200 { ticketId, expiresAtUtc, gameServerHost, gameServerPort }` · `409 LEASE_ACTIVE` (đang online ở phiên khác) | `ONL-01/02` |

### 6.2 Internal REST API (Unity Dedicated Server ↔ Backend Web API — Header `X-Server-Secret`)

| Method & Path | Mục đích | Cơ chế nguyên tử & Chống trùng lặp | PR sở hữu |
|---|---|---|---|
| `POST /internal/v1/leases/claim` | Đổi `ticketId` lấy Lease + tải toàn bộ Aggregate nhân vật để spawn | Kiểm tra chưa hết hạn 60s, chưa có Lease còn sống; **đốt `ticketId` + ghi `character_leases` + trả snapshot (`stats`, `bag`, `storage`, `equipped`, `skills`, `quests`, `unlocks`, `checkpoint`) trong 1 transaction**. | `ONL-01/03` |
| `POST /internal/v1/leases/heartbeat` | Gia hạn Lease mỗi 30s cho danh sách `characterIds` đang giữ | Cập nhật `expires_at = NOW() + 90s` nếu khớp `session_generation` + `server_instance_id`. | `ONL-01/09` |
| `POST /internal/v1/leases/release` | Nhả Lease khi thoát game hoặc hết Grace 15s (kèm Critical Checkpoint cuối) | Ghi `recovery_checkpoints`, xóa/hết hạn Lease nếu đúng `session_generation`. | `ONL-01/09` |
| `POST /internal/v1/leases/resume` | Chuyển quyền ghi trên cùng Dedicated | Tăng đúng một thế hệ trên lease còn hạn, giữ thứ tự trừ bình và lưu biên nhận theo mã lệnh. | `ONL-09` |
| `POST /internal/v1/revive` | Hồi sinh ngoài trận PvP | Khớp thế hệ, phiên bản và checkpoint 0 HP. Ghi checkpoint mới và trừ phù nếu dùng trong cùng giao dịch. | `ONL-09` |
| `POST /internal/v1/checkpoints` | Ghi Periodic Checkpoint 30s & Critical Checkpoint đổi map/chết | Kiểm tra `session_generation` và `checkpoint_seq` đơn điệu tăng; gói cũ hơn bị từ chối sạch. | `ONL-07/09` |
| `POST /internal/v1/economy/commit` | Commit `Buy`, `Sell`, `Equip`, `Enhance`, `Transfer`, `Split`, `Merge`, `Discard`, `PotionConsume`, `AttrReset`, `SkillLearn` | **Tra `mutation_receipts(commandId)` trước** → kiểm tra `expected_revision` & `session_generation` → thực thi delta Vàng / Bag / Storage / Equipped → tăng `revision + 1` → trả Canonical Delta Snapshot. | `ONL-06` |
| `POST /internal/v1/loot/spawn-batch` & `/loot/claim` | Publish đồ rơi từ Server (`MobDeath`) & xác nhận nhặt đồ `world_loot` | `claim` dùng `SELECT ... FROM world_loot WHERE item_instance_id = @id AND claimed_by IS NULL FOR UPDATE` + thêm vào `item_instances` + nhận `commandId` trong 1 transaction. | `ONL-05/06` |
| `POST /internal/v1/quests/commit` | Ghi tiến trình `Quest`, `Personal Entitlement`, `Q6 Class Admission`, `Reward` | Validate `QuestId`, bước hợp lệ, `ClassChosenLevel` (nếu Q6), thu hồi đúng item nhiệm vụ bound, tăng EXP/Level/Vàng/Unlock & đánh dấu `Consumed` trong 1 transaction. | `ONL-07` |
| `POST /internal/v1/pvp/{hold,active,settle,abort}` | Vòng đời tiền cược PvP 1v1 (`inviteId` → `matchId`) | `hold`: khóa 2 dòng `characters` theo `id ASC`, kiểm tra Vàng >= `stake`, trừ cược, ghi 2 `pre_arena_checkpoint` & trạng thái `HELD`. `settle`: trả 90% pot (`WIN`/`FORFEIT`) hoặc 90% stake (`DRAW`) + `Journey +200` + receipt idempotent. `abort`: hoàn 100%. | `ONL-08/09` |

### 6.3 Giao Thức Realtime Client ↔ Dedicated Server (Intents vs Authoritative Snapshots)

| Hướng truyền | Tên gói tin / RPC | Tần suất / Độ tin cậy | Dữ liệu truyền đi |
|---|---|---|---|
| **Client → Server** | `MoveInputPayload` | Mỗi tick (30–50Hz) · Unreliable Sequenced | `tick`, `moveAxis` (`-1..1`), bitmask `jumpPressed / jumpHeld / jumpReleased / sinkPressed` |
| **Client → Server** | `CombatIntentRpc` | Theo thao tác · Reliable Ordered | `skillSlot`, `suggestedTargetNetId` (chỉ là gợi ý, Server kiểm chứng lại hoàn toàn), `facing` |
| **Client → Server** | `WorldInteractIntentRpc` | Theo thao tác · Reliable Ordered | `kind` (`Npc`/`Drop`/`EdgeExit`/`RemotePlayer`), `targetId`, `actionId` |
| **Client → Server** | `EconomyOrUiIntentRpc` | Theo thao tác · Reliable Ordered | `commandId` (UUID), `actionKind`, `slotA`, `slotB`, `templateId`, `quantity` |
| **Client → Server** | `MapChatIntentRpc` / `PvpInviteRpc` | Theo thao tác · Reliable Ordered | Nội dung text (giới hạn 160 ký tự) / `targetCharacterId`, `stakeAmount` |
| **Server → Client** | `ActorMotorState` | 20–30Hz · Unreliable | `netId`, quantized `(posX, posY)`, `velX/velY`, `facing`, `animPose`, `jumpStage`, `submerged` |
| **Server → Client** | `MobZoneDeltaPacket` | 20Hz (chỉ gửi mob đổi trạng thái) | `mobIndex`, `quantizedPos`, `hp`, `state`, `statusMask` (Burn/Freeze/Slow), `isLinhBien`, `targetActorId` |
| **Server → Client** | `CombatEventRpc` | Ngay khi hit/pattern · Reliable | `casterNetId`, `skillId`, `hitTargets[]`, `damages[]`, `critMask`, `evadeMask`, `bossPatternCue` |
| **Server → Client** | `PrivateSnapshotSyncRpc` | Ngay sau mỗi giao dịch · Reliable | `revision`, `gold`, `exp`, `level`, `bagDelta`, `equipped`, `questDelta`, `unlockFlags` |

### 6.4 Lược Đồ PostgreSQL Khởi Đầu (`V001__initial_online_schema.sql` — `PROPOSAL`)

11 bảng nền tảng bám sát mục `Candidate schema` của [Online & Persistence](../02-technical/online-and-persistence.md#persistence) (đã mở rộng thêm `head_index` cho tính năng chọn kiểu tóc hiện hành của game):

1. `accounts (id BIGINT PK, username TEXT UNIQUE, password_hash TEXT, enabled BOOLEAN, created_at TIMESTAMPTZ)`
2. `characters (id BIGINT PK, account_id BIGINT FK, name TEXT UNIQUE, level INT, exp BIGINT, class_id SMALLINT, class_chosen_level SMALLINT NULL, head_index SMALLINT, outfit_id INT, gold BIGINT, journey INT, reset_used BOOLEAN, revision BIGINT, created_at TIMESTAMPTZ)`
3. `character_attributes (character_id BIGINT PK FK, str INT, vit INT, intl INT, agi INT, unspent INT)`
4. `item_instances (id BIGINT PK, character_id BIGINT FK, location SMALLINT, slot INT, template_id TEXT, rarity SMALLINT, enhancement SMALLINT, quantity INT, binding SMALLINT)` *(hỗ trợ đủ 60 ô Túi, 40 ô Kho và 6 ô Trang bị)*
5. `character_skills (character_id BIGINT, skill_id INT, unlocked_at TIMESTAMPTZ, PK(character_id, skill_id))`
6. `quest_progress (character_id BIGINT, quest_id TEXT, state SMALLINT, active_group INT, state_json JSONB, updated_at TIMESTAMPTZ, PK(character_id, quest_id))` *(lưu tiến độ từng bước, Q4 tutorialOrdinal, kết quả RNG bất biến và Personal Entitlements)*
7. `character_unlocks (character_id BIGINT, unlock_flag TEXT, unlocked_at TIMESTAMPTZ, PK(character_id, unlock_flag))`
8. `recovery_checkpoints (character_id BIGINT PK FK, map_id TEXT, hp INT, mp INT, safe_x REAL NULL, safe_y REAL NULL, checkpoint_seq BIGINT, session_generation BIGINT, updated_at TIMESTAMPTZ)`
9. `mutation_receipts (command_id UUID PK, character_id BIGINT, payload_hash TEXT, status_code SMALLINT, result_json JSONB, created_at TIMESTAMPTZ)` *(có index `created_at` để dọn log cũ quá 7 ngày nếu cần)*
10. `world_loot (item_instance_id UUID PK, death_id UUID, map_id TEXT, payload_json JSONB, owner_character_id BIGINT NULL, protect_until TIMESTAMPTZ, expires_at TIMESTAMPTZ, claimed_by BIGINT NULL, claimed_at TIMESTAMPTZ NULL)`
11. `game_tickets_leases_pvp`: tách gọn thành 3 bảng trạng thái:
    - `game_tickets (ticket_id UUID PK, account_id BIGINT, character_id BIGINT, server_id TEXT NULL, nonce TEXT, expires_at TIMESTAMPTZ, consumed_at TIMESTAMPTZ NULL)`
    - `character_leases (character_id BIGINT PK FK, server_instance_id TEXT, session_generation BIGINT, expires_at TIMESTAMPTZ)`
    - `pvp_escrows (invite_id UUID PK, char_a_id BIGINT, char_b_id BIGINT, stake_each BIGINT, match_id UUID UNIQUE NULL, phase TEXT, pre_arena_json JSONB, server_instance_id TEXT, active_at TIMESTAMPTZ NULL, outcome TEXT NULL, settled_at TIMESTAMPTZ NULL)`

---

<a id="pr-breakdown"></a>

## 7. Chi Tiết Từng PR (`ONL-01` → `ONL-10`): File Đọc/Sửa, Tiêu Chí Xong & Kịch Bản Demo

- **`ONL-01` (Backend + PostgreSQL + Ticket/Lease Core):**
  - *Đọc trước:* `docs/02-technical/online-and-persistence.md`, `apps/game-unity/Assets/Gameplay/Runtime/Profile/OfflineProfileStore.cs`, `apps/game-unity/Assets/Gameplay/Runtime/Domain/`.
  - *Tạo mới:* `apps/backend/` (API + `V001__initial_online_schema.sql` + Dapper/Npgsql repositories + `MutationIdempotencyService`), `infra/docker/docker-compose.yml` (Postgres 16), seed sẵn 4 tài khoản demo (`demo1`..`demo4` mỗi acc Lv/tên sạch hoặc 1 acc mới + 3 acc sẵn sàng test).
  - *Xong khi:* Test integration chạy trên PostgreSQL thật pass 100%: Login → Create Character (`headIndex`) → Xin Ticket 60s → `claim` atomic thành công lần 1 & từ chối replay lần 2; xin Ticket khi đang có Lease sống trả `409 LEASE_ACTIVE`; `mutation_receipts` cùng `commandId` không trừ tiền/cộng đồ 2 lần.

- **`ONL-02` (Unity Client Start Menu → Auth Online & Select/Create):**
  - *Đọc/Sửa:* `ArenaStartMenuWindow.cs`, `ArenaUiRouter.cs`, `OfflineProfileStore.cs`, tạo `OnlineApiClient.cs` (sử dụng `UnityWebRequest` async wrapper sạch, không block main thread, tự gắn Bearer + parse lỗi HTTP tiếng Việt).
  - *Xong khi:* Khởi động game (khi không bật `-offline`) đăng nhập / đăng ký thật vào Backend; tạo mới nhân vật nhập tên + chọn 1 trong 3 kiểu tóc (`headIndex`); vào màn `CHỌN NHÂN VẬT` bấm `Vào game` lấy được Ticket 60s; vẫn giữ nút/cờ `-offline` giúp bộ `MapJourneyTests` offline cũ không gãy.

- **`ONL-03` (Tích hợp FishNet + Dedicated Server Headless + 8 Sub-Scenes `PhysicsScene2D`):**
  - *Đọc/Sửa:* `Packages/manifest.json`, `ArenaMockZoneManager.cs`, `BambooProbeMotor.cs`, `BambooProbeSkills.cs`, `GroundLootSession.cs`, `WorldInteractableSession.cs`, tạo script Editor tự động export/tách 8 Zone trong `CombatArena.unity` sang 8 Scene độc lập trong `Assets/Gameplay/Scenes/Zones/` giữ nguyên tọa độ gốc.
  - *Xong khi:* Dedicated Server build chạy Headless Linux (`-batchmode -nographics`) bật 8 sub-scene `LocalPhysicsMode.Physics2D`. **Kiểm chứng 2 Client thật đồng thời**: Client A đứng Vân Khê Thôn, Client B đi sang Sương Hoa Nguyên qua `EdgeExit` — tia Physics2D / di chuyển / collider của A và B hoàn toàn không cắt nhau; Client nhận được đúng snapshot Zone đang đứng; UI/VFX/Audio bị bỏ qua sạch trên Server (0 NRE trong Console).

- **`ONL-04` (Đồng bộ N Player Thật + Prediction 2D + Overhead & Inspect):**
  - *Đọc/Sửa:* `PlayerActorRig.cs`, `PlayerVisualCore.cs`, `PlayerProfileCardView.cs`, `ArenaPlayerInspectWindow.cs`, `ArenaWorldHudOverlay.cs`, `ArenaAmbientPlayersSession.cs`, `BambooProbeMotor.cs`.
  - *Xong khi:* **2–4 Client mở cùng lúc tại Vân Khê Thôn** đều thấy nhân vật của nhau chạy/nhảy 2 nhịp/rơi sàn one-way/lội nước nông cực mượt (Client tự chạy Prediction + Server Reconcile); 1 người rơi qua sàn one-way **không làm người đứng cạnh rơi theo**; trên đầu người khác hiện tên trắng + thanh máu; click vào người chơi khác hiện Focus giữa-trên và bấm `Xem thông tin` mở `ArenaPlayerInspectWindow` thấy đúng cấp độ, phái, 6 ô đồ và chỉ số thật từ Server.

- **`ONL-05` (Combat, Co-Farm N Người, Linh Biến, Boss `Cuồng Mạch` & Auto Intent):**
  - *Đọc/Sửa:* `BambooProbeCombatSession.cs`, `BambooProbeSkills.cs`, `BambooProbeHunt.cs`, `BambooProbeInput.cs`, `BossPhaseRules.cs`, `BambooProbeMobPreview.cs`.
  - *Xong khi:* 2–4 người cùng vào Sương Hoa Nguyên / Trúc Ảnh Lâm / Cổ Ấn Cấm Địa đánh quái chung: sát thương, đánh lan Kiếm/Cung, Bỏng/Đóng Băng đồng bộ chuẩn lên mọi Client; Server quản lý `threat` & chia EXP/Credit cho đủ N người (Boss ngưỡng ≥ 10% MaxHP); Boss ra chiêu `Cuồng Mạch` khi người A bỏ chạy ra ngoài vẫn tiếp tục nhắm người B hoặc reset đúng luật không treo cứng; Linh Biến đúng cap 1–3/loài (tối đa 6); **Auto (`Thiên Biến Lệnh`)** ở Client A khi tắt Săn Linh Biến sẽ bỏ qua hoàn toàn con Linh Biến để người B (bật Săn Linh Biến) nhảy vào đánh.

- **`ONL-06` (Loot, Bag/Storage, Equip, Shop, Cường hóa +4/+8, Chuyển hóa & Thuốc `POT-01`):**
  - *Đọc/Sửa:* `GroundLootSession.cs`, `ArenaEconomySession.cs`, `ArenaInventoryWindow.cs`, `ArenaShopWindow.cs`, `ArenaEnhanceWindow.cs`, `ArenaTransferWindow.cs`, `ArenaStorageWindow.cs`.
  - *Xong khi:* Hai Client cùng đứng đè lên 1 món đồ rơi FFA và bấm nhặt gần như cùng lúc → **Backend row-lock đảm bảo chỉ 1 người nhận được món đó**, người còn lại không lỗi, đồ biến mất trên màn hình cả hai. Mặc vũ khí/áo/đổi trang bị từ Shop → Server tính lại `EquipmentStatEvaluator` và **mọi Client xung quanh lập tức thấy nhân vật đó thay đổi ngoại hình**. Cường hóa lên +4/+8 mở chỉ số ẩn lưu bền vững DB; tắt Server bật lại, toàn bộ Vàng, túi 60 ô, kho 40 ô và cấp cường hóa vẫn còn nguyên. Bấm bình HP `[6]` lúc sắp chết có hiệu lực hồi máu ngay tick đó và cập nhật số lượng bền vững DB.

- **`ONL-07` (Nhiệm vụ Q1–Q12, Đồ Quest Riêng, Nhập Phái Q6 & Checkpoint 30s):**
  - *Đọc/Sửa:* `QuestSession.cs`, `QuestStateMachine.cs`, `QuestCatalog.cs`, `ArenaNpcDialogueWindow.cs`, `ArenaMockZoneManager.cs`.
  - *Xong khi:* Người A làm Q2/Q8 nhặt vật phẩm nhiệm vụ — người B đứng cùng map **không nhìn thấy và không nhặt được** đồ Q riêng của A; nếu túi A đầy 60/60 hoặc A chạy qua map khác rồi quay lại map cũ vẫn nhặt lại được từ entitlement trong DB (chống cày lại vô hạn). Nộp Q6 chọn Kiếm hoặc Cung lưu atomically `class_id + class_chosen_level`, reset điểm Lv 5 đúng 1 lần, tắt client vào lại giữ nguyên Quest đang dở, Bí kíp đã học, Điểm Hành Trình và Checkpoint 30s.

- **`ONL-08` (Map Chat Realtime & PvP 1v1 Thật tại Luận Võ Đài):**
  - *Đọc/Sửa:* `Network/Client/{MapChatHud,DuelHud,QuestHud}.cs`, `Network/Server/{ServerSocial,ServerDuels,ServerDuelCombat}.cs`, `PvpEscrows.cs`.
  - *Xong khi:* Gõ chat ở Vân Khê Thôn hiện bóng thoại trên đầu + bảng `[H]` chỉ cho những người đang đứng tại Vân Khê Thôn (không lọt sang người ở Sương Hoa Nguyên). Gửi `Thách đấu` 1v1 giữa Client A và Client B với mức cược 1.000 Vàng: Backend khóa Vàng của cả 2 (`HELD`) → cả 2 vào Luận Võ Đài (người C ở ngoài không bị ảnh hưởng), có 10s chuẩn bị đi tự do → 120s đánh thật; thử đủ ca **Thắng (`90% pot`), Hòa 120s (`90% stake`), Đầu hàng/Đứt mạng giữa trận (`FORFEIT`)**, tự rời võ đài sau 60s, Q9 ghi nhận trận đấu và Điểm Hành Trình (+200 cho người thắng).

- **`ONL-09` (Reconnect 15s, Orphan Reconciler, Kiệt sức Online, Băng thông & Anti-Cheat Demo):**
  - *Đọc/Sửa:* `ArenaUiRouter.cs` (overlay Mất kết nối/Đang nối lại), `ArenaDeathModalWindow.cs`, `NetworkPlayerAvatar`, `Apps/Backend` Reconciler HostedService.
  - *Xong khi:* Rút mạng / tắt socket Client A trong 5s rồi kết nối lại → vào lại đúng trận/map trước đó (Grace 15s) bằng `resumeToken`; giả lập ngắt kết nối quá 20s hoặc Server PvP sập giữa chừng → Worker nền dọn Lease mồ côi & hoàn Vàng `HELD` 100%; người chơi chết (`HP=0`) thoát game vào lại vẫn giữ trạng thái Kiệt sức ở SafeAnchor (không free-revive); Server từ chối intent tốc độ chạy vượt giới hạn/sai tầm/sai Zone; kiểm chứng CPU & băng thông Dedicated Server khi 4 người đánh lan cùng lúc.

- **`ONL-10` (Đóng gói Build Client/Server, Docker Compose 1 Lệnh & Nghiệm Thu Demo 4 Người):**
  - *Tạo/Cập nhật:* Build scripts Unity CLI (`BuildDedicatedLinuxServer`, `BuildDesktopClient`), `infra/docker/docker-compose.yml`, tài liệu hướng dẫn chạy Demo 4 người.
  - *Xong khi:* Chạy **1 lệnh `docker compose up -d`** lên đủ Postgres + Backend + Unity Dedicated Server Linux Headless, mở **4 cửa sổ Client** chơi liền mạch toàn bộ **Kịch bản Demo 4 Người Chơi (10 phút)** dưới đây với **0 lỗi crash, 0 deadlock, 0 dupe đồ**.

<a id="demo-four"></a>

#### Kịch Bản Kiểm Thử & Chạy Demo Thực Địa 4 Người Chơi (Chuẩn Nghiệm Thu `ONL-10`)
1. **Phút 0–2 (Auth & Gặp mặt tại Làng):** 4 Client đăng nhập 4 tài khoản (`demo1..4`), tạo 1 nhân vật mới chọn kiểu tóc, vào Vân Khê Thôn → cả 4 thấy nhau di chuyển, nhảy 2 tầng mái nhà/rơi cầu One-Way độc lập, bấm `Xem thông tin` lẫn nhau, gõ Map Chat thấy bóng thoại + `[H]`.
2. **Phút 2–4 (Độc lập Map & Combat Co-Farm):** Client 1 & 2 giữ nguyên ở Vân Khê / Thanh Trúc Viện, Client 3 & 4 sang Sương Hoa Nguyên → xác nhận Collider 2 map không ảnh hưởng nhau. Cả nhóm vào Cổ Ấn Cấm Địa đánh quái thường + bật/tắt tùy chọn săn **Linh Biến** trên Auto, cùng đánh **Boss `Cuồng Mạch`** (>10% damage chia thưởng công bằng cho cả 4).
3. **Phút 4–6 (Tranh Loot, Kinh tế & Ngoại hình):** Bấm nhặt cùng 1 món đồ rơi FFA giữa 2 Client (1 người nhận, 0 dupe); mua đồ ở Shop, cường hóa vũ khí lên `+4` → đổi chỉ số thật + người bên cạnh nhìn thấy thay đổi ngoại hình ngay.
4. **Phút 6–8 (Quest, Nhập phái & Bền vững DB):** Hoàn thành bước Q/Nhập phái Q6 giữ đúng `ClassChosenLevel`; thử đóng 1 Client rồi mở đăng nhập lại ngay (test Lease/SafeAnchor) và ngắt tạm kết nối < 15s (test Reconnect Grace).
5. **Phút 8–10 (Đỉnh cao PvP 1v1):** Client 1 thách đấu Client 2 cược Vàng tại Luận Võ Đài (Client 3 & 4 tiếp tục farm ngoài map bình thường); chạy hết 10s chuẩn bị → chiến đấu thật → phân thắng bại trả 90% pot + Journey +200 → tự hồi về Vân Khê Thôn với HP/MP nguyên vẹn trước trận.

---

<a id="agent-prompt-and-open-decisions"></a>

## 8. Mẫu Prompt Giao Việc Chuẩn Cho AI Agent & 5 Quyết Định Cần Chốt Trước `ONL-01`

### 8.1 Mẫu Prompt Bắt Buộc (Self-Research + Plan-First + Phản Biện)

```text
Tôi cần triển khai gói việc [MÃ_PR — VD: ONL-03] trong repo rpg-online theo docs/04-production/online-handoff-and-backlog.md.

NGỮ CẢNH TÔI ĐÃ ĐỌC TRƯỚC:
- Mục kỹ thuật liên quan (Mục 4), Ma trận liên kết chéo (Mục 5) & Chi tiết PR (Mục 7): [tóm tắt ngắn phạm vi ONL-xx]
- Đặc tả thiết kế/kỹ thuật gốc liên quan: docs/02-technical/online-and-persistence.md, docs/02-technical/gameplay-runtime.md
- Các file mã nguồn tôi vừa kiểm tra trong Unity/Backend: [liệt kê đường dẫn thực tế]

QUY TRÌNH BẮT BUỘC — KHÔNG ĐƯỢC CODE NGAY:
1. Tuân thủ nghiêm AGENTS.md (Unity 6000.5.9f1; giữ Force Text + Visible Meta Files; không phá test offline hiện hữu cho tới khi PR quy định thay thế; không đưa secret vào Client; không đặt hai engine combat ở Java/ASP.NET).
2. Mở đọc mã nguồn thật của toàn bộ file bị ảnh hưởng và các consumer của chúng (không đoán tên field/endpoint/class).
3. Kiểm tra tác động tới 8 Mạch Liên Kết Chéo ở Mục 5 (đặc biệt: LocalPhysicsMode.Physics2D khi đổi Physics2D.Raycast sang GetPhysicsScene2D(), khóa dòng character_id ASC, Receipt-before-Revision, SessionGeneration fencing).
4. Gửi tôi BẢN KẾ HOẠCH TRIỂN KHAI CHI TIẾT để phản biện trước:
   - Các file tạo mới / chỉnh sửa ở Client, Dedicated Server, Backend & Migration SQL (nếu có).
   - Chi tiết Packet / RPC / REST Endpoint / Transaction ACID / Locking & xử lý lỗi (401/403/409/timeout/replay).
   - Danh sách kịch bản kiểm thử (Unit/EditMode + PlayMode + Multi-Client / Integration Backend thật).
5. DỪNG LẠI CHỜ TÔI PHẢN BIỆN VÀ DUYỆT PLAN RỒI MỚI ĐƯỢC CODE.
6. Sau khi code xong, chạy đủ kiểm chứng thực tế trên phần vừa sửa:
   - `python3 tools/check_doc_links.py`
   - `python3 .agents/skills/unity-csharp-scripting/scripts/check_unity_project.py apps/game-unity`
   - `python3 .githooks/check_staged_files.py --all && git diff --check`
   - EditMode / PlayMode / Backend IT tests liên quan + test thực tế Multi-Client trên máy.
```

<a id="demo-scope"></a>

### 8.2 5 Quyết Định Kiến Trúc & Phạm Vi Đã Chốt (`LOCKED`)

1. **Thư viện Mạng Unity 6:** **ĐÃ CHỐT (`LOCKED`):** **FishNet `4.7.5`** (`com.firstgeargames.fishnet`) + transport **Tugboat UDP** (Dedicated Headless `UNITY_SERVER` + Client-Side Prediction + Scene Stacking `LocalPhysicsMode.Physics2D`).
2. **Backend Bền Vững & DB:** **ĐÃ CHỐT (`LOCKED`):** **ASP.NET Core 8 Minimal API + Dapper + Npgsql + PostgreSQL 16** (đồng bộ C# với `HuyenLo.Gameplay.Domain`, nhẹ RAM, ACID `FOR UPDATE`).
3. **Đăng ký tài khoản & Tạo nhân vật trong Demo:** **ĐÃ CHỐT (`LOCKED`):** Cho phép bấm **Đăng ký** trực tiếp trên Start Menu (`POST /api/v1/auth/register`) và **Tạo nhân vật** (chọn `name` + `headIndex` cố định khi tạo), đồng thời seed sẵn 4 tài khoản test `demo1..demo4` và giữ cờ `--offline` cho bộ test tự động cũ.
4. **Môi trường chạy Demo 3–4 người:** **ĐÃ CHỐT (`LOCKED`):** **Docker Compose 1 lệnh** (PostgreSQL + Backend + Unity Dedicated Server Linux) dùng chung cho LAN / Radmin / Tailscale / VPS `2 vCPU / 4 GB RAM` qua CLI/ENV `--api-url`, `--server-host`, `--server-port`.
5. **Phạm vi Q11 & Na Di Phù trong đợt 10 PR:** **ĐÃ CHỐT (`LOCKED`):** Giữ Q11 & Na Di Phù (`TRAVEL-01`) ở **P1 sau Demo P0**; bộ 10 PR `ONL-01..10` ưu tiên hoàn thiện mượt 100% P0 (`Q1–Q10`, `Q12`, Co-farm Boss, Kinh tế +4/+8, Map Chat, PvP Escrow, Reconnect 15s).
