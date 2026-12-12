# Terrain Height Audit — integration acceptance gate

Áp dụng từ Map02 Height V1 và bắt buộc trước bàn giao review tích hợp Map03–08.
Đây là quy trình kiểm chứng, không tự sửa artwork APPROVED_ARTWORK, movement,
camera hoặc biến các mục tiêu tham khảo thành giới hạn physics cứng.

## Dữ liệu và mục tiêu

PPU96: grid72px =0,75u. Dùng measurement của đúng motor/prefab/revision đang
chạy, ghi rõ ngắn/giữ/nhịp hai, chiều ngang và kiểu input. Bản đo Map02 hiện hành:
nhịp ngắn≈179px, hai nhịp≈276px; không dùng các số này như hợp đồng bất biến.

| Loại tuyến | Mục tiêu thuận tiện | Điều phải kiểm |
| --- | --- | --- |
| Tuyến chính / nhiệm vụ | Bậc72–144px, tránh sát giới hạn nhảy | Đi/về liên tục, số nhịp liên tiếp, chỗ dừng và tiếp đất |
| Nhánh phụ / thử thách | Có thể dùng hai nhịp nếu có chủ đích | Ghi lý do, lối quay về, bằng chứng chơi thực tế |
| NPC / mob / bãi luyện | Mặt bằng đủ rộng, có khoảng chiến đấu | Body, sprite, headroom, HP bar, né đòn và tầm tiếp cận |
| Overlap | Hai mặt đứng độc lập, thân đất kín | Surface/collision/visual riêng; actor dưới không bị che hoặc kẹt |
| World Boss | Audit riêng kích thước boss và arena | Vùng né, telegraph, camera, spawn loại trừ; không suy từ player |
| Luận Võ Đài | Giữ mặt bằng PvP đã duyệt | Chỉ audit; không tự biến sân PvP thành địa hình nhiều tầng |

Không đánh giá thoải mái chỉ từ test PASS hoặc nhảy tối đa. Mob mặt đất cần
continuous same-height support theo gameplay owner; route Jump/Fall của player
không chứng minh mob tuần tra/truy đuổi được qua tầng.

## Gate trước bàn giao

1. Exporter đọc toàn bộ surface, solid-top, structural và one-way data; không suy
   collider từ alpha hoặc ảnh panorama. Khai báo vai trò tuyến chính, quest,
   nhánh luyện tập, optional/challenge trong adapter/sidecar.
2. Chạy audit trước build review. Báo đầy đủ cả mặt đứng không nằm trong route,
   liên kết lên/xuống, khoảng ngang, các cặp chồngX, clearance actor/marker và
   những tuyến chưa phân loại. Không bỏ cảnh báo bằng cách đổi assertion.
3. Ghi bảng cũ→mới nếu cần preview. Mọi thay đổi chỉ ở nguồn preview; nhà/cây/props,
   marker/spawn/portal, surface và collider đi cùng hệ tọa độ. Không scale Y.
4. Dựng module-only bằng exporter/Unity builder chung. Pixel parity so với renderer
   của chính bản đang review; approved gốc giữ checksum riêng, không ghi đè.
5. Motor/camera gốc: đi/về tuyến chính và quest không teleport giữa tuyến; kiểm
   một/hai nhịp, tiếp đất, combat access, overlap trên/dưới, biên/camera, input sau
   reload/rebuild/focus. Điểm start cô lập không phải bằng chứng route liên tục.
6. Đánh giá số lần nhảy liên tiếp, khoảng dừng, thao tác lặp khi làm nhiệm vụ,
   chiến đấu và camera. Những đoạn vượt144px trên tuyến bắt buộc phải có giải
   trình và runtime evidence; chưa có bằng chứng thì ghi PENDING/BLOCKED.
7. Người dùng duyệt trải nghiệm rồi mới promote art/approval/checksum và bind
   gameplay. Không tự động dịch chuyển các map đã approved.

## Công cụ dùng chung

`terrain_height_audit.py` là công cụ chỉ đọc, hỗ trợ schema surface của Map02–08.
Nó xuất JSON/CSV và overlay tùy chọn, không có lệnh ghi layout hoặc đổi artwork.
Map02 Height V1 gọi trực tiếp trước exporter; report, layout và tool được khóa
trong dependency SHA của physics/art exports. Các adapter Map03–08 phải gọi cùng
hàm/gate này ngay giai đoạn artwork+physics, kèm role/profile đúng cho map đó.
Map01 pipeline đã duyệt không bị thay đổi hồi tố.

```sh
python3 -B art-source/map-integration/terrain_height_audit.py \
  --layout art/maps/truc-anh-lam/layout.json \
  --output /tmp/map04-height-audit.json
# Có thể thêm --roles /tmp/route-roles.json --panorama /path/to/panorama.png
```

Không có role thì công cụ ghi `UNCLASSIFIED`, không tự suy ngữ nghĩa từ tên route.
`touching_ends`/`nearby_gap` chỉ là ứng viên hình học; không tạo route. Cặp chồngX
không mặc định là đường nhảy hoặc trần solid. Audit cảnh báo điểm đích xuống vẫn
nằm dưới cùng một mặt đỡ liên tục: phải đi qua mép hoặc có cơ chế đã được duyệt,
không giả định nhân vật tự rơi xuyên nền. Chênh cao so với envelope chỉ là
cảnh báo; khoảng ngang, timing, đầu/đáy collider, collision mask và camera còn cần
Unity. Các profile vắng dữ liệu boss/mob phải được bổ sung trước khi duyệt combat;
không lấy player thay cho boss.

Map02 preview và evidence: [README](previews/map02-height-v1/README.md).
