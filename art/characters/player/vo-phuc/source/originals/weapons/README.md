# Huyền Lộ — 20 weapon bases for review

Đúng 20 representation cơ sở: 4 kiếm × BACK/READY, 3 cung × BACK/RAISE/DRAW/RELEASE. Bảy thiết kế dùng chung cho bốn trang phục. Không kèm nhân vật, inventory icon, mũi tên, trail hay VFX.

## Tệp và ma trận

- `assets/`: 20 PNG RGBA riêng, mỗi canvas 1024×1024, nền và khoảng rỗng trong cung trong suốt thật. Tên đúng S0_back.png…S3_ready.png; B1_back.png…B3_release.png.
- `HuyenLo_Weapons_Base20_Swords.png`: 4 hàng S0/S1/S2/S3 × 2 cột BACK | READY; 2048×4370 px. Nhãn ngoài vùng hình.
- `HuyenLo_Weapons_Base20_Bows.png`: 3 hàng B1/B2/B3 × 4 cột BACK | RAISE | DRAW | RELEASE; 4096×3290 px. Nhãn ngoài vùng hình.
- `assets.json`: source canvas/bounds, content bounds, hash và trạng thái fit của từng ảnh.
- `sources/`: các render gốc native 1774×887. Giữ làm nguồn vẽ; raw còn nhiễu alpha, không dùng thay PNG sạch.
- `references/`: thiết kế và tham chiếu hướng/logic/style đã dùng. Không dùng ảnh có nhãn làm texture game.
- `GENERATION_LOG.json`: prompt và các lượt nguồn được chọn; `validation.json`: kiểm file và kiểm pixel nguồn.

## Kích thước và scale thực tế

Toàn bộ nội dung asset lấy nguyên pixel từ render nguồn, scale đóng gói **1.0**, không resize/upscale/sharpen. Canvas 1024 chỉ thêm padding, không kéo dãn hoặc fit bbox. Những khác biệt bề ngang do hướng/trạng thái được giữ lại. Kích thước nét vẽ thực từng hình:

| File | Thiết kế | Nội dung w×h px | Canvas |
|---|---|---:|---:|
| S0_back.png | Khuyết Nhận Kiếm | 814×473 | 1024×1024 |
| S0_ready.png | Khuyết Nhận Kiếm | 727×610 | 1024×1024 |
| S1_back.png | Bạch Hạc Kiếm | 805×565 | 1024×1024 |
| S1_ready.png | Bạch Hạc Kiếm | 751×669 | 1024×1024 |
| S2_back.png | Trấn Ma Kiếm | 820×538 | 1024×1024 |
| S2_ready.png | Trấn Ma Kiếm | 764×646 | 1024×1024 |
| S3_back.png | Thái Hư Kiếm | 826×621 | 1024×1024 |
| S3_ready.png | Thái Hư Kiếm | 798×700 | 1024×1024 |
| B1_back.png | Linh Vũ Cung | 442×586 | 1024×1024 |
| B1_raise.png | Linh Vũ Cung | 668×706 | 1024×1024 |
| B1_draw.png | Linh Vũ Cung | 373×704 | 1024×1024 |
| B1_release.png | Linh Vũ Cung | 320×706 | 1024×1024 |
| B2_back.png | Phá Vân Cung | 459×540 | 1024×1024 |
| B2_raise.png | Phá Vân Cung | 757×664 | 1024×1024 |
| B2_draw.png | Phá Vân Cung | 350×684 | 1024×1024 |
| B2_release.png | Phá Vân Cung | 278×694 | 1024×1024 |
| B3_back.png | Tru Tà Cung | 465×540 | 1024×1024 |
| B3_raise.png | Tru Tà Cung | 466×562 | 1024×1024 |
| B3_draw.png | Tru Tà Cung | 368×627 | 1024×1024 |
| B3_release.png | Tru Tà Cung | 275×627 | 1024×1024 |

Scale 1.0 ở đây là **pixel render → PNG**, không phải scale game hoặc density3 của NSO. Không nhân thêm 3. Nguồn NSO chỉ định hướng, không quyết định kích thước nhập engine của bộ mới. Chưa đo grip/pivot/nock hoặc runtimeScale trên V4; các trường này để null, không suy từ vị trí sprite trong canvas.

## Logic và phần cần duyệt

Master giữ chuôi/tay nắm liền; phần bị tay che trong sample không thành lỗ. Cung có vùng rỗng tự nhiên giữa cánh/dây. DRAW có hai nhánh dây gặp ở điểm kéo phía trái, tách với grip trên riser. RELEASE có dây gần thẳng. Dây mảnh được khôi phục từ chính pixel render khi bước dọn alpha loại nhầm; không thay bằng một nét vẽ VFX.

Cần duyệt projection/độ rút ngắn của RAISE và mức uốn DRAW khi ráp lên người, cùng tính nhất quán scale vật lý giữa các view. Bản này là asset cơ sở để duyệt, chưa phải xác nhận fitting hay animation/skill hoàn chỉnh. Không áp offset NSO cũ. Hand-front mask là bước authoring riêng sau khi đo từng pose, chưa được triển khai bởi gói ảnh này.

Hiệu ứng cũ giữ riêng. Trước khi chồng kiếm mới, bước tích hợp phải xử lý các frame cũ đã trộn kiếm/VFX để tránh vẽ hai kiếm. Không thêm góc kiếm từ các sample VFX trong lượt này.
