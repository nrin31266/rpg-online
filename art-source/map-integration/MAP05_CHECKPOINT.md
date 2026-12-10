# Map05 checkpoint — Bạch Vân Nhai

Người dùng đã trực tiếp chơi và duyệt Map05 ngày 2026-12-10:
**GAMEPLAY_APPROVED**. Sau đó cho phép tạo checkpoint, commit và push riêng Map05
lên `origin/Son-world-maps`. Parent: `3439d4fd7a45445360895627aee558cb20cd8005`.
Không merge/rebase main, force-push hoặc tạo nhánh mới.

## Nội dung checkpoint

- `bach-van-nhai-approved-v2` là đúng Height V2 đã duyệt, không chạy lại delta.
  Canvas17280×4032, PPU96,180×42u; biến thiên cao độ tuyến chính giảm
  từ28,5u xuống13,5u,11 lần nhảy chiều đi/4 chiều về, không air jump bắt buộc.
- Approved-v1, Height V1 và Height V2 giữ nguyên byte/hash. Package approved-v2
  nằm riêng; approval, manifest, checksum và source selection đồng bộ.
- Thác bốn pha180ms/pha, vòng720ms. Native gameplay/environment cùng role và
  cùng pha:4/4 frame,0 pixel RGBA khác artwork approved và Height V2.
- Roster25 actor gốc:13 Huyền Nhãn Phong Lv10 +12 Đoạt Mạch Tặc Lv13.
  Definition/identity/spawn-group/fixedAppearance/Linh Biến và gameplay giữ nguyên.
  Mob222 dùng artwork NSO hiện hành; artwork Huyền Lộ mới vẫn thiếu.
- Spawn/SafeAnchor, SealPlacement_2 và portal hai chiều Map04↔05↔06 bind theo
  địa hình mới, giữ điều kiện nhiệm vụ/cấp độ và đích ngoài Map05. Không có NPC
  trong Map05. Chỉ sáu patrol span Map05 được author rộng hơn trong cùng walk
  region để actor thật có thể tuần tra; không sửa thuật toán AI hoặc chỉ số.
- Reuse builders/shared camera/motor/input; không đưa review rig hoặc fixture
  vào CombatArena. Dữ liệu thử Lv13/Q10 chỉ ở runtime, scene đã thoát Play sạch.

Xem [gameplay integration](MAP05_GAMEPLAY.md),
[Height V2](previews/map05-height-v2/README.md),
[bảng placement](exports/bach-van-nhai-approved-v2/mob-placement.csv) và
[bằng chứng](exports/bach-van-nhai-approved-v2/verification.json).

## Hai sửa assertion

1. `Small290`: Unity có thể trả hai managed wrapper cho cùng native Sprite.
   Thay `AreSame` bằng Unity object equality, vẫn yêu cầu đúng native asset.
   Diagnostic đối chiếu EntityId/path và native equality đã xác minh; không đổi
   sprite, status effect hoặc gameplay. Không bỏ kiểm tra các hiệu ứng còn lại.
2. Test hệ thống còn kỳ vọng NSO059 cũ: backdrop, biên45u, portal6u và camera
   cũ không còn là contract của Map05 Height V2. Test đọc đúng artwork hiện hành,
   roster13+12, canvas180×42u, biên180u và portal9u. Tolerance vẫn0,05u;
   vẫn kiểm grounding, collider overlay, biên và các zone khác.

Không dùng BASELINE-UI-001, không skip/suppress test và không đổi gameplay để
phục vụ test. Full run nghiệm thu trước checkpoint đã đạt116/116 PASS,0 FAIL,
0 SKIP; gồm đủ115 ca cũ và ca né đòn bổ sung. Lượt full checkpoint mới cũng PASS116/116,0 FAIL/0 SKIP,1992,270s,
job04dae0252d524bb3ae99f504ede2c9fb; EditMode8/8 PASS,
job606c091972c449299e5bbdefd536a806. Không thay bằng retest riêng.
Rebuild thật9/9 zone khớp cả polygon points; bốn native frame chụp lại sau rebuild
đều0 pixel khác. Scene và sáu file dirty giữ nguyên byte.

Snapshot index tách biệt6537 file,3256 LFS hydrated, không có dependency Map06
chưa commit. Doc links/tooling7/7/guard/source approved-v1/v2/Python13/13 và
spatial rebuild đều PASS, toàn snapshot giữ nguyên byte sau kiểm. Canonical
SHA256:1155/1155 mục thuộc9 ledger. GUID/meta sau import:0 lỗi/0 cảnh báo;
snapshot chưa mở Editor:0 lỗi/103 cảnh báo package refs chưa resolve, không suy
đó là missing asset hoặc runtime PASS. Whitespace dòng11 exporter spatial đã
sửa và source lock đồng bộ, không thay thuật toán.
Console native0 error; warning Unity AI Account và MCP reconnect ghi riêng,
không sửa package để che log.

## Phạm vi file và bảo toàn

Checkpoint chỉ gồm Map05 source/review/export/package, các PNG/Tiles đã import
từ operation graph của Map05, scene tích hợp và thay đổi pipeline/test/docs cần
thiết. Không lấy file theo toàn bộ working tree. Các bản review thuộc provenance
đã được khóa và là input của checksum/regression, không phải cache hoặc panorama
dùng làm sprite. PNG mới phải theo LFS; JSON/scene lớn dùng exact-path allowlist.
Validator, ngưỡng500.000 byte, workflow và LFS policy không thay đổi.

Năm font SDF và `packages-lock.json` đã dirty được giữ nguyên, không restore hoặc
stage. Python cục bộ `artifacts/macos-dev`, Library/cache/log, credential và cấu
hình cá nhân không vào commit. Map06 đang làm dở giữ ngoài checkpoint, không xóa.
Map01–04, Map06–08 và gameplay runtime giữ nguyên ngoài binding Map05 được duyệt.

## Commit, remote và CI

Message: `feat(world): integrate approved Bach Van Nhai map and gameplay bindings`.
Checkpoint tiếp tục là commit mang message này sau parent nêu trên; hash cụ thể
được bàn giao sau commit. Chỉ push nhánh `Son-world-maps`, không force-push.

[Repository checks trên nhánh](https://github.com/nrin31266/rpg-online/actions?query=branch%3ASon-world-maps)
phải được xác minh Ubuntu và Windows PASS ở đúng commit. Hosted CI kiểm repo/LFS/
metadata; full Unity PlayMode chạy tại Editor local, không suy ra runtime Windows.
Nếu thiếu xác thực thì trạng thái là chưa xác minh, không suy HTTP404 là CI fail.

CI Map04 đã xác minh bằng gh CLI: [run48118861610](https://github.com/nrin31266/rpg-online/actions/runs/48118861610),
cả Ubuntu/Windows success tại parent3439d4fd7a45. GitHub CLI đăng nhập
VanSonNek, quyền WRITE; giữ nguyên Git SSH, không dùng Chrome cho CI.

Chỉ sau checkpoint và CI PASS mới tiếp tục Map06 artwork/physics/Height Review.
Map06 chưa được promote, tích hợp CombatArena hoặc commit trong checkpoint này.
Không triển khai Inventory/G-B/Pha R hoặc production roadmap ngoài nhiệm vụ thay map.
Raw XML/JSON/log và ảnh capture tạm để ngoài Git tại `/tmp/huyen-lo-map05-checkpoint/`.
