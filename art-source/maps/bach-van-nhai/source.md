# Bạch Vân Nhai — source chính thức

Version `bach-van-nhai-approved-v1`, APPROVED_ARTWORK; reviewer: người dùng,
2026-11-29. Phạm vi duyệt: environment artwork/map presentation; không gameplay
runtime hoặc artwork Đoạt Mạch Tặc. Tác giả/sửa: Codex theo brief người dùng.
Python3.12/Pillow10.2; polygon/line trên lưới3px, nearest-neighbor export và compositing.
Không AI, PixelLab, random noise, blur, gradient hoặc recolor NSO.

## Nguồn và mỹ thuật

Đã nghiên cứu trực quan NSO originals023/069/037/068/072/025/013/071, bổ sung
024/006/020/015, atlas2 và object0/10/17; decode layout và map_reference base_tile/
support_flags để phân biệt mặt thềm, ruột vách, cạnh và nước. Học cluster sáng/tối,
bóng tiếp xúc và mặt gãy, không copy pixels/layout, không suy collider từ cờ NSO.
Đối chiếu Map04 approved mass + face detail và rock_flower_outcrop của Map03.
Nguồn NSO thuộc thư viện reference với provenance/license của thư viện; không là
input của pipeline chính thức và không có pixel NSO trong output HL.

Bản cuối dùng đúng material Polish03 refined đã được duyệt trên3mẫu rồi áp dụng
9module/29placement: mặt lớn lệch cao độ, vai/chân vách, khe dọc/chéo, weathering
có khoảng nghỉ và nhiều kích thước, cạnh vỡ lồng bóng/lit lip. Discrete shade steps,
không gradient/noise. Mọi detail nằm trong mask các mặt cũ, không đổi biên terrain.
Năm field được vẽ theo cùng world coordinates và chia PNG, không lưới tảng lặp.

## Nguồn bắt buộc giữ

- `draw_modules.py`: generator duy nhất của77PNG hiện hành. mass_geology_fields,
  refine_fields, finish_material, weather_marks và broad_relief là một chuỗi tạo
  mặt đá đã duyệt. mass_fracture_accents và refined_boulder cùng hệ chất liệu.
- `_boulder_contact_master` / `_boulder_contact_plane` tái tạo riêng contact/alpha
  và pixel viền gốc mà tảng refined vẫn dùng; bắt buộc giữ để không đổi hash tảng.
  Không là một biến thể vật liệu đầu ra hay generator cũ có thể chọn lại.
- `renderer.py`: module/tile composition, mask mép thềm, water ordering, actor và
  27review/GIF. Helper từ Map01/02/04 chỉ đọc, giữ checksum dependencies.
- `build.py`: checksum-first guard, active reference check, approval input/output
  checks, PNG/RGBA và overlap-layer locks trước thao tác ghi đầu tiên.
- `test_map.py`: geometry/markers/overlap, native H01, alpha/grid, seam/contact,
  water animation, dependency/duplicates và regress chống ghi đè dữ liệu duyệt.

Không còn fixture panorama/crop, generator lựa chọn style cũ, script mẫu, so sánh
phiên bản hoặc archive. Không dựng terrain từ PNG review. `_boulder_contact_*`
là logic cần thiết đã hợp nhất; không cần giữ source bitmap nào ngoài77module PNG.

## Dữ liệu và trạng thái

layout/scene giữ nguyên byte. `approval.json` sở hữu catalog9record đá và trạng thái
hiện hành; renderer overlay record trong bộ nhớ. Metadata lịch sử nhúng trong scene
được bỏ qua, gồm các đường dẫn fixture cũ; đó không là dependency cần tồn tại.
manifest cung cấp effective catalog và mapping6khu→6review native không trùng.
Một số caption raster còn REVIEW_PENDING được giữ vì không được sửa pixel.

MISSING ART cho14slot Đoạt Mạch Tặc Lv13; panorama sạch chỉ có6bee HL134 thực tế.
20slot/8nhóm, FlyRegion/WalkRegion, SafeAnchor, quest/gate và surface/collision vẫn
PROPOSAL. Không khóa placement thành production. Opaque overlap không khoét hang;
actor vẽ trước thân đá, upper/lower floor độc lập. Runtime/import/playtest PENDING.
Nước4phase giữ180ms,loop0,disposal2; upper/lower lip restoration giữ nguyên ordering.

Seam kiểm tương phản cột logic3px ở mối nối so với48px lân cận; seam giả phủ toàn
chiều cao phải bị phát hiện. Static tests không chứng minh Unity Jump/Fall, camera,
LoS, AI, combat hoặc quest. Lệnh build/verify/regression xem README package.
