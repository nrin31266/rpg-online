# Nguồn và phạm vi — Forest Kit 01

- Asset hiện hành refinement02:21 PNG module (17 gốc tiếp tục chỉnh +4 biến thể),
  5 PNG review; trạng thái **draft / preview-unapproved**. Một PNG map trước đợt chỉnh
  được giữ làm đối chứng duy nhất, không copy cả bộ17 PNG cũ.
- Tạo ngày2026-11-16 trên repository revision5aa90a2 theo brief Forest Kit01 của người dùng.
- Người thực hiện: Codex lập trình các cụm pixel/polygon/line bằng Python3/Pillow;
  không gọi AI image generation/PixelLab, không dùng raster NSO làm đầu vào vẽ.
- Source master: [build.py](build.py); bảng màu, kích thước, anchor và hash ở
  [metadata.json](metadata.json). Không có một file Aseprite/master thứ hai.
- Reviewer: người dùng, **đang chờ duyệt**. Chưa chọn để import Unity hoặc phát hành.

## Refinement02 sau feedback

Ngày2026-11-16: giữ nguyên cấu trúc builder/bộ khung3×3, sàn/cột và toàn bộ placement
gameplay tham chiếu. Thêm hai biến thể mặt cỏ và hai biến thể fill; đất có shadow rễ,
trầm tích và đá nhúng theo cụm được chỉ định. Đường biên2px giữ nguyên hash để nối với
tile bản01; toàn bộ năm PNG gỗ giữ nguyên byte. Trúc có thân dày hơn nhưng giữ canvas,
chiều cao/chân; tăng nhịp lá và contrast. Cỏ/đá rõ silhouette và bóng hơn. Không noise,
blur, AI sinh ảnh, sửa actor/mob hoặc thay artwork NSO. Chưa import Unity/commit/push.

Đã xem trực tiếp preview trước, Võ Phục26 pose (H01/P00), frames0/53/131/134/178,
bảng Vân Khê NSO; đối chiếu Art/World/AGENTS và pipeline kit. Đánh giá bằng mắt bản mới
trên nền sáng/tối và scene cùng nhân vật native; ánh sáng trên trái vẫn chỉ là lựa chọn
của mẫu. Sắc thái sơn cước đến từ vật liệu/trúc, chưa có kiến trúc võ học vì ngoài brief;
không thêm linh văn/aura để giả định bản sắc đã hoàn chỉnh.

## Quy định và đối chiếu đã đọc/xem

- [Art](../../../../docs/03-art/art-and-visual-production.md#map-editor-workflow),
  phần Visual Bible Vân Khê, terrain grammar và art-integration.
- [World](../../../../docs/01-design/world-and-content.md),
  [Quest](../../../../docs/01-design/quests-and-narrative.md#q2-journey),
  [Runtime](../../../../docs/02-technical/gameplay-runtime.md#map-authoring-pipeline),
  [asset workflow](../../../../docs/00-development/tooling-and-assets.md#duong-di-asset).
- [Võ Phục](../../../characters/player/vo-phuc/README.md), full26 pose, atlas metadata;
  [bộ mob HL](../../../mods/README.md), frames0/53/131/134/178: viền tối, mảng sáng/tối
  gọn và silhouette rõ. Actor được ráp lại nguyên pixel theo metadata cho review.
- [Vân Khê tham khảo](../../../../art-source/references/nso/maps/overview/recommended/van-khe-thon.png),
  originals022/162/032 và005/135; atlas2, atlas Bamboo/Majo đã nhập Unity:
  chỉ học cách tách module, vật liệu, support và phân lớp. Đợt nghiên cứu trước đã trực tiếp
  xem cả ba originals làng; đợt này đối chiếu lại bảng chọn lọc và hai rừng.
- Artwork mới không crop/mask/recolor/remap palette từ tile NSO. Thuật toán vẽ module
  không mở atlas NSO hoặc ảnh map. Các hình/cụm chi tiết được định nghĩa mới bằng tọa độ.
- Các nguồn đã duyệt chỉ được đọc. Không thay checksum/manifest/pipeline hiện có;
  riêng kit có metadata local phục vụ chạy lại, không tự đưa vào catalog production.

Nhân vật preview vẫn mang provenance riêng của bộ Võ Phục/đầu hiện hành; việc dùng làm
thước đo không thay quyền của các đầu vào đó. Không có ảnh NSO được sao chép vào kit này.
