# Map08 — Luận Võ Đài, nguồn chính thức

`luan-vo-dai-approved-v1` · **APPROVED_ARTWORK**, người dùng duyệt Polish02.
Scope chỉ environment artwork. Layout/scene/97 placement nguyên byte; mọi gameplay proposal và
Unity/runtime còn PENDING. Không commit/push hoặc chuyển trạng thái toàn dự án thành hoàn thành.

## Nguồn và pipeline

Python3.12.3/Pillow10.2.0, cụm3px nearest-neighbor, alpha nhị phân; plaque lettering native1px
là ngoại lệ theo workflow bảng hiệu hiện có. Font DejaVuSans được khóa hash trong manifest.
Tác giả/chỉnh sửa: Codex theo brief và các vòng review của người dùng; không AI generation,
PixelLab, tải ảnh ngoài, sao chép hoặc recolor pixel NSO.

- draw_modules.py là source duy nhất tạo40 module đã duyệt. Móng đá chế tác hand-set theo
  world-space, mạch lệch/bo vát nông, phong hóa tiết chế; không random noise hoặc texture vách núi.
- Khung giữa thoáng, hai hồi vách hẹp; mái ngói so le, vai trụ/mộng gỗ, lan can ngang thấp,
  trụ biên kín và cờ vải tĩnh. ID gate_leaf giữ nguyên theo scene nhưng không là cửa đóng kín cũ.
- 12 background chunks từ bốn hàm/lớp far/mid/foliage/precinct; mái xa vẽ riêng,
  không scale nhà tiền cảnh, không khán đài hoặc quần thể lớn.
- renderer.py đọc layout/scene/catalog đã khóa, composite far→mid→precinct→foliage→enclosure→
  architecture→terrain→boundary→H01. Actor native/root/facing trong RAM, không sửa source nhân vật.
- build.py kiểm ledger/approval/dependency rồi tái dựng module/review vào RAM;
  assert_outputs xác nhận toàn bộ candidate trước writer. Panorama khóa cả PNG và RGBA,
  modules khóa PNG, layout/scene và canonical placement/gameplay khóa riêng, alpha layers khóa riêng.
- test_map.py kiểm preservation, alpha/palette/pixel grid, seam world-space, load-path/anchor,
  visual separation/collision, 27u/9u, route/proxy clearance, actor layering, hashes và fail-before-write.

Dependency chính xác ở approval.input_sha256/manifest.shared_dependencies:
Map01 Pixel/renderer helper,3 file H01/P00,2 PNG giá Kiếm/Cung Map02. Không còn dependency ảnh
panorama Map02, NSO hay fixture Review01. Không dùng panorama thay cho sprite/tile.

## Tài liệu và tham khảo đã nghiên cứu

AGENTS; Art (mục pixel/H01, Forest và Luận Võ Đài); tooling-and-assets/workflow;
World Arena/world graph; questQ9; Items/Economy PvP; Combat Kiếm/Cung/movement;
Gameplay Runtime và Online/Persistence (MatchId, surface/collision, authority và recovery).

Luật nguồn: sân đá phẳng/kín hai biên, không vật cản/bậc/one-way/khán đài; Forest, gỗ trầm,
đá xám, đỏ/vàng mờ, overhead daylight, background rào gỗ/núi. PvP1v1 theo giao kèo Village,
không Map07 gate, NPC hay recovery SafeAnchor. Q9Lv12 không là min-level Arena chung.
Kích thước/spawn/camera/hosting/countdown/balance chưa là production acceptance.

Đã trực tiếp xem NSO111/160 (Lôi đài),157(Tam Nhân Quan1),000/056/073(nhà thi đấu),
129/110 (Lôi đài/khu báo danh, ma trận trùng được ghi theo catalog), native crops,
atlas1/2/3, object17/19, overview võ đài, catalog/layout và map_reference.py.
Học cấu kiện mái/cột/mép sân/móng và khoảng mở, không lấy layout/artwork hoặc cao độ trái luật.
Atlas2 54cap/55pier/76eave/78–79roof/86masonry/94spikes/103border được đối chiếu;
spikes94 không dùng làm hướng lan can cuối. Tile72px, ID1-based, offsetY=(ID−1)×72.
Research chỉ được ghi ở tài liệu này, không là input bitmap của pipeline chính thức.

Đã trực tiếp đối chiếu panorama/native/module/source/layout/scene của bảy map approved:
Map01 anchor/gỗ/hiên; Map02 võ viện/đạo cụ; Map03 actor readability; Map04–06 vật liệu/mép/bóng;
Map07 nền trận rộng. Không dùng các prototype bị từ chối. Map08 giữ bản sắc riêng bằng khung
luận võ thoáng, sân đá một cao độ, lan can ngang và nền núi mới, không đổi tên Thanh Trúc Viện.

## Approval và cleanup

Khóa từ panorama Polish02 PNG SHA256:
`713cc2286958d03c014c69ab18be9fbb33014df44908c978b5572e5e71fbfe3b`.
Layout `71b00736f3d36a8286a84a59b989405c82a81b9984d9b991aa0d689f43f72671`;
scene `bb58545da9a030de2ef3625d8642baaa0cb070abc046b7c3607a3438a3d188bd`.
Các file này, 40 module và hai giá shared không thay byte/pixel trong cleanup.
21 module từ Review01 vẫn được dùng, không xóa hoặc tạo lại khác nội dung.

Xóa8 ảnh comparison/sample lỗi thời và1 fixture PNG nguồn. Đổi tên sample court/gate thành
closeup-foundation/architecture, byte giữ nguyên. Thêm một crop lan can từ scene để review,
không artwork mới. Giữ19 PNG có giá trị; không lưu archive/renderer version cũ.
Gỡ logic sinh recipe data (scene/layout là nguồn chính thức), comparison, before/after,
sample-only builder và test fixture cũ. Giữ generator hiện hành đủ tái dựng approved PNG.

approval.json sở hữu trạng thái APPROVED_ARTWORK. Recipe scene vẫn ghi Polish02/REVIEW_PENDING,
layout còn mô tả hình cổng đóng của Review01 và overview có nhãn REVIEW_PENDING lịch sử;
chúng được giữ byte theo yêu cầu, không phải trạng thái phê duyệt hiện tại hoặc trigger/collider.
Không âm thầm sửa lời mô tả gameplay để khớp artwork. Khung thoáng hiện tại xem scene.landmark.

## Chưa kiểm runtime

PPU96; court27u; hai spawn9u và cùng độ cao. Body proxy±30×139px chỉ để kiểm tĩnh.
4.5u/s là probe ở debug1, bỏ gia tốc/jump; tầm primaryKiếm1.7u/Cung6.5u chỉ là phân tích tiếp cận.
Crop1920×1080 =20×11.25u; pair ở hai cực không vừa một khung, không tự thêm shared-camera/zoom.
Unity import/compile/collision, jump, camera/clamp, projectile/LoS, authority/lifecycle, networking,
corner pressure, movement feel và cân bằng PvP còn PENDING; screenshot/test tĩnh không chứng minh chúng.
