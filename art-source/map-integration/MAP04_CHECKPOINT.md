# Map04 checkpoint — Trúc Ảnh Lâm

Người dùng chính thức duyệt tích hợp Map04 trong CombatArena ngày2026-12-09.
Artwork `truc-anh-lam-approved-v2` và Height V1 được giữ nguyên; phạm vi checkpoint
chỉ lưu pipeline/artwork/module/scene/spatial binding/regression/tài liệu đã duyệt.
Parent: `e5171707fe89013561d0df2a86b685338e8a4831` trên `Son-world-maps`.

## Tiếp tục công việc sau checkpoint

- Source selection chính thức là `zone-sources.json`: Map01–04 ApprovedModules,
  Map05–08/Sandbox NSO. Không chạy lại delta Height V1 đã promote.
- Map04 dùng `renderer_v2.py`; giữ nguyên `renderer.py` vì Map05–07 khóa helper
  gốc. Không sửa map05–08 để xử lý checksum của Map04.
- Reuse `HuyenLoMapBuilder`, `HuyenLoMapPhysicsBuilder`, `GameplayMapAuthoring`
  và spatial schema. Không viết lại movement, camera, input, AI, combat hoặc UI.
- Map04:31 solid/55 source one-way spans,88 collider; ba cầu/ba overlap,
  DropThrough vẫn tắt, suối decorative.24 slot gốc (4 Sói/10 Giáp Thú/10 Phong).
- `SealPlacement_1` Lv15/Q11 ở(105,9.75)u là gameplay object thật; artwork
  TA4_BrokenSeal chỉ là decor. Các điều kiện Q11 OPEN vẫn không được tự chốt.
- Handoff chi tiết, parity, clearance40px và fixture/natural journey boundaries
  được ghi trong [Map04 integration](MAP04_INTEGRATION.md).
- Trước công việc kế tiếp đọc package/source approved và gameplay catalog hiện
  hành, tạo adapter nếu schema khác; chạy source/export/physics/native parity
  trước khi thay zone. Mỗi milestone kiểm full suite và repository CI.

**Chưa triển khai Map05, chưa tạo preview Map05; phải chờ yêu cầu mới.**

## Kiểm chứng checkpoint

Full PlayMode cuối milestone trên Unity6000.5.9f1: **90/90 PASS,0 FAIL,0 SKIP**,
1324,305 giây; job `67213bcb91c24e2aaef26ac6d8ca378d`. Test UI baseline cũng PASS,
không dùng ngoại lệ và không sửa testcase/UI để ép kết quả. Đây là một lượt full
suite hoàn chỉnh, khác các lượt targeted được ghi ở giai đoạn tích hợp.
Không dùng kết quả này để suy luận online correctness hoặc FPS production.

### Repository validation trong checkout tách biệt

Snapshot index trước commit được xuất thành checkout riêng, hydrate LFS bằng
nội dung Git/LFS đã khóa. Tree tái tạo khớp tuyệt đối; 5.995 file tracked không
cần dependency untracked từ working tree chính. Validator/workflow/LFS policy
không thay đổi. Chỉ bảy path source/review cần thiết được thêm vào size allowlist.

- Documentation links và tooling7/7 PASS.
- File guard toàn index/tập staged và diff whitespace PASS.
- Checksum canonical tám map957/957; ledger provenance Map04 PASS.
- GUID/meta project đã resolve package:0 lỗi/0 cảnh báo. Checkout chưa mở Editor:
  0 lỗi,88 cảnh báo reference package chưa resolve do thiếu Library/PackageCache;
  đây là giới hạn kiểm tra package của static checker, không phải GUID asset mất.
- Map04 source build/verify PASS,27 artwork +5 exporter regression PASS.
- Exporter/spatial dựng lại từ module trong checkout sạch:42 file đầu ra giữ
  nguyên byte, gồm reference/environment bốn pha; không dùng panorama làm input.
- LFS fsck PASS; tất cả PNG staged được LFS quản lý. JSON/scene lớn được rà soát
  từng path, không nâng ngưỡng500.000 hoặc mở rộng glob để qua CI.
- 182 dependency artwork/spatial đều có trong tập tracked/index.65 PNG import mới
  được tham chiếu bởi tape chính thức. Hai texture parity cũ không còn reference
  cùng meta được giữ ngoài commit, không xóa file làm việc.

Font SDF(năm file), `packages-lock.json`, hai `build-report.json` và hai texture
parity/meta nêu trên được giữ ngoài commit. Không restore/stash/reset hoặc xóa
công việc của người khác. Artwork/surface/collider/movement/camera không chỉnh
trong checkpoint. Không merge main và không bắt đầu công việc Map05.

### Trạng thái checkpoint

Tập commit gồm301 file:266 thêm,35 sửa,0 xóa. Message:
`feat(world): integrate Truc Anh Lam with bridges and quest placement`.
Nhánh duy nhất được push: `origin/Son-world-maps`; không merge, rebase, amend
hoặc force-push. Checkpoint tiếp tục công việc là commit mang message trên sau
parent Map03. Hash và run CI cụ thể được bàn giao trong chat.

[Repository checks trên Son-world-maps](https://github.com/nrin31266/rpg-online/actions?query=branch%3ASon-world-maps)
phải có cả Ubuntu và Windows xanh ở đúng commit trước khi báo checkpoint an toàn.
Hosted CI kiểm repository/LFS/metadata; Full PlayMode được chạy tại Editor local,
không phải Unity runtime suite trên Windows.

Raw XML/JSON test, ảnh Game View và log giữ ngoài Git tại
`/tmp/huyen-lo-map04-checkpoint/` và `/tmp/huyen-lo-map04-production/`.
Sau kiểm thử dừng Play Mode, giữ CombatArena đã lưu; không lưu scene thay đổi
tự sinh từ Test Runner. Chưa tích hợp hay tạo preview Map05.
