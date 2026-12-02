# Huyền Lộ — Mẫu Gameplay Chuẩn Unity

Mở [CombatArena.unity](../../apps/client-unity/Assets/Gameplay/Scenes/CombatArena.unity) rồi Play. Đây là **mẫu gameplay chuẩn** duy nhất trong `EditorBuildSettings` làm nền triển khai gameplay production trên client Unity trước khi ghép Dedicated/Spring/PostgreSQL. [Nguồn artwork arena](../../art-source/probes/combat-arena/source.md) · [đối chiếu NSO](../../art-source/probes/combat-arena/nso-audit.md) · [NSO Revive VFX](../../art-source/vfx/nso-revive/source.md).

## Cấu trúc thư mục `Assets/Gameplay/`

- `Scenes/`: [CombatArena.unity](../../apps/client-unity/Assets/Gameplay/Scenes/CombatArena.unity).
- `Runtime/HuyenLo.Gameplay.asmdef`: mã runtime chia theo 4 miền:
  - `Movement/`: `BambooProbeMotor`, `BambooProbeCamera`, `BambooProbeSurface`, `BambooProbeWaterTile`.
  - `Combat/`: `BambooProbeArena`, `BambooProbeCombatSession`, `BambooProbeSkills`, `BambooProbeInput`, `BambooProbeVisual`, `BambooProbeMobPreview`, `BambooProbeCombatText`, `BambooProbeHitSplash`, `BambooProbeNsoChain`, `BambooProbeSkillPreview`, `BambooProbeDebugTools`, definitions.
  - `Economy/`: `ArenaEconomySession`, `ArenaItemCatalog`, `ArenaItemTypes`, `InventoryContainer`, `EnhancementRules`, `EquipmentStatEvaluator`, `ShopRules`.
  - `UI/`: `ArenaUiRouter`, `ArenaHudView`, `ArenaWorldHudOverlay`, `ArenaInventoryWindow`, `ArenaEnhanceWindow`, `ArenaShopWindow`, `ArenaStorageWindow`, `ArenaTransferWindow`, `ArenaNpcDialogueWindow`, `ArenaDeathModalWindow`, `ArenaDevPanelView`, `ArenaUtilityPopovers`, `ItemSlotView`, `ItemDetailsPanel`, `ItemEnhanceEffect`.
- `Data/`, `Prefabs/`, `Animations/`, `Editor/`, `Tests/PlayMode/` (`HuyenLo.Gameplay.Tests.asmdef`).

## Điều khiển PC đã chốt

| Phím | Hành động | Hành vi chuẩn |
| --- | --- | --- |
| `←` / `→` (`A` / `D`) | Di chuyển | Chạy ngang; trên mặt nước giữ nguyên tốc chạy, lún nhẹ dưới đáy chỉ giảm tốc khi đang tiếp đất |
| `↑` / `W` / `Space` | Nhảy 2 nhịp | Nhấn ngắn bật nhịp 1; giữ tiếp qua ngưỡng hoặc bấm lại trên không để nối nhịp 2 theo kiểu NSO |
| `↓` / `S` | Lặn nhanh xuống đáy nước | Khi đang chạy trên mặt nước bấm xuống sẽ chìm nhanh xuống đáy; đứng yên `0.18 s` cũng tự chìm |
| `E` / `Enter` | Tương tác / Tấn công | Trong world ưu tiên tương tác NPC đang focus (chỉ mở/đóng menu tại NPC, không lỡ tay submit lựa chọn); nếu focus quái thì đánh skill đang chọn |
| `1` | Xác nhận / Menu nhanh | Khi có modal: xác nhận action chính; khi ngoài world: bật Quick Menu gọn (`Nhiệm vụ [Q]`, `Hành trình [J]`, `Khu vực [M]`, Cài đặt) |
| `2` / `Esc` | Lùi / Đóng tất cả | `2` đóng một tầng modal / popup; `Esc` đóng hết mọi modal đang mở |
| `3` / `4` / `5` | Chọn & tung chiêu | Skill 1 / Skill 2 / Skill 3 của phái hiện tại |
| `6` / `7` / `R` | Tiêu hao nhanh | Hồi Nguyên Dịch (HP), Tụ Linh Dịch (MP), Thức ăn (`food_*`) |
| `F` / `B` | Hành trang & Nhân vật | Bật/tắt cửa sổ Trang bị – Hành trang – Thuộc tính – Kỹ năng (`Trang bị` cố định bên trái, các tab nội dung nằm giữa) |
| `T` / `Shift+T` | Đổi mục tiêu | Chuyển focus quái / NPC kế tiếp hoặc trước đó |

## Cơ chế cốt lõi đã hoàn thiện

1. **Di chuyển, camera & nước nông:** nhảy 2 nhịp thanh thoát; `BambooProbeCamera` look-ahead mượt theo hướng nhìn và vị trí chết; mặt nước nằm dưới mép tile nhẹ để sóng tiền cảnh đè tự nhiên lên bàn chân, dừng `0.18 s` hoặc nhấn xuống để lặn đáy và chỉ tái kích hoạt bước trên mặt khi nhảy chạm lại mặt nước.
2. **Chiến đấu, AI quái & focus:** `KeepTargetInPack` mặc định **BẬT** để ghim mục tiêu trong bầy khi đánh gần/lan; nhảy nhẹ trên không giữ nguyên `focus` thay vì rơi mục tiêu, và ở chế độ tắt ghim có cooldown `0.35 s` + hysteresis `0.45 u` chống nhảy mục tiêu liên tục. Bị đánh trúng trên đường chạy hoặc đang ra chiêu chỉ phát hit-flash đỏ nhanh, không làm đơ động tác di chuyển hay ngắt chuỗi chiêu.
3. **Chết & Hồi sinh bất tử 2 giây:** Khi HP về 0, nhân vật giật lên rơi xuống đất và giữ tư thế chớp mắt (`death-blink-open/closed`) cùng bảng Hạ Gục gồm `Hồi sinh tại chỗ` / `Về Làng` / `Quan sát` (ẩn modal để quan sát chiến trường và mở lại được từ nút HUD). Khi hồi sinh tại chỗ phát cặp VFX NSO (`nso-revive-ring` 8 frame + `nso-revive-sparkles` 6 frame từ [Assets/GameArt/VFX/Revive](../../apps/client-unity/Assets/GameArt/VFX/Revive/source.md)) cùng shimmer lục lam bất tử trong `2.0 s`.
4. **Kinh tế, 50 vật phẩm & 4 phẩm chất:** Toàn bộ 50 vật phẩm trong `ArenaItemCatalog` (trang bị, hồi phục, thức ăn, huyền tinh thạch, nguyên liệu, sách, vật phẩm nhiệm vụ) đều có `defaultRarity` thuộc 4 bậc (`Thường`, `Tốt`, `Hiếm`, `Quý hiếm`) và hiển thị khung phẩm chất thống nhất ở `ItemSlotView` và `ItemDetailsPanel`. Tab `Thuộc tính` tách rõ phần chỉ số cộng thêm thực tế so với gốc; bảng `Cài đặt` có trạng thái Bật/Tắt rõ ràng.
5. **Kiến trúc hiệu năng không rò rỉ GC / UI:**
   - Truy vấn Physics2D dùng buffer tiền cấp phát (`LineHits`, `PointHits`, cached `ContactFilter2D`) và `Dictionary<Collider2D, bool>` cache loại bề mặt thay vì `All`/`GetComponent` mỗi frame.
   - Bỏ vòng `OnGUI()` rải rác trên từng quái/entity; floating combat text dùng 1 `OnFloatingSpawn` event từ `BambooProbeCombatText` đổ vào pool 24 phần tử UGUI trong `ArenaWorldHudOverlay`.
   - `ArenaWorldHudOverlay` và `ArenaInventoryWindow` tách `Canvas` con riêng để thay đổi HUD/slot không kéo rebuild cả Root Canvas; `ItemEnhanceOrbitGraphic` giới hạn tần số vẽ ~24 Hz; `BambooProbeNsoChain` tự tắt component khi không hoạt động; `ArenaDevPanelView` cache reference thay vì `FindAnyObjectByType` lặp trong UI loop.

## Giới hạn bản mẫu

- Đây là bản mẫu local chạy trên một client trong Unity để kiểm feel, luật chiến đấu, UI và kiểm hồi quy (`CombatArena.unity`); chưa nối Dedicated Server, Spring API hoặc PostgreSQL persistence.
- Các luật nguồn và định hướng thiết kế đích vẫn do [Nhân vật và chiến đấu](../01-design/combat-and-character.md), [Trang bị và kinh tế](../01-design/items-and-economy.md) và [Gameplay Runtime](../02-technical/gameplay-runtime.md) giữ thẩm quyền.
