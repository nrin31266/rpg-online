# Vân Khê Thôn — architecture review 02

**Artwork chờ duyệt; Layout02 đã duyệt, giữ nguyên byte.** Đây là bước hoàn thiện
bộ kiến trúc Review01 đang có, không thay bố cục, không tích hợp Unity. Không có
AI image generation, PixelLab, raster NSO được sao chép/recolor, blur hay random noise.

## Ảnh review

- [Toàn cảnh native 6048×1728](review/van-khe-thon-art-native.png).
- [Toàn cảnh có nhãn / NPC / cửa](review/van-khe-thon-art-annotated.png).
- [Trước/sau toàn cảnh](review/before-after-panorama.png): hai bản cùng tỷ lệ1/3 nearest.
- [Trước/sau chi tiết](review/before-after-detail.png): lò rèn / đa / nhà thuốc, native1:1.
- [Bảng kiến trúc](review/architecture-sheet.png), [module nhỏ](review/modules-sheet.png),
  [module cảnh quan / decal](review/landscape-modules.png). Cảnh quan lớn thu1/3 có
  ghi tỷ lệ, decal và vật dụng trình bày native; dùng chính PNG ráp map.
- Gameplay crop **1920×1080, native1:1**, H01/P00 không đổi pixel:
  [Tây](review/gameplay-west.png), [Trung tâm](review/gameplay-center.png),
  [Đông](review/gameplay-east.png); [khung đối tỷ lệ cũ](review/character-scale.png).
- Cận cảnh1512×1008: [Bách Luyện](review/forge.png), [Mộc An](review/warehouse.png),
  [Lâm Bá](review/center.png), [Hạo Vũ](review/arena.png), [Yên Thảo](review/pharmacy.png).
- [Kiểm lớp tán / nhân vật](review/layer-review.png),
  [đường đi / NPC / spawn / cửa / foreground](review/route-layer-qa.png).
- [Placeholder Layout02 / artwork hiện tại](review/placeholder-to-art.png), giữ
  để truy vết bước kiến trúc đầu, không nhầm với so sánh Review01/02.

Ảnh sạch chỉ là môi trường. Năm NPC vẫn là marker trong bản chú thích; H01 trong
ảnh tỷ lệ không phải artwork NPC chính thức. Kiểm ảnh/static không chứng minh
movement, camera, collider, transition hoặc gameplay Unity đã chạy.

## Những phần được hoàn thiện

| Phần | Thay đổi Review02 |
| --- | --- |
| Cấu kiện chung | Ngói có sống/rãnh/lip và mảng men mòn; diềm mái nhiều lớp bóng, mộng/xà/bracket; tường chia sáng/tối, khung cửa sâu và rèm cuốn; không đổi footprint |
| Bách Luyện | Xưởng mở, nền lò ám than, đá bắt sáng than đỏ, đe ánh kim, bễ, củi bó và thùng nước làm nguội; ưu tiên chất liệu đá/gỗ/kim loại |
| Yên Thảo | Hiên có bracket, một cửa sổ nan/vải, kệ chum thuốc bên kia, dược liệu treo/phơi, giỏ thuốc, đèn dầu; đọc khác xưởng rèn |
| Mộc An | Mái bạt nhỏ, đèn, thùng/bao hàng, quang gánh và ghế nghỉ cạnh nhà; giản dị, thứ yếu |
| Sân Lâm Bá | Tán đa chia mảng lá chồng, thân/rễ cũ giữ neo; ghế nghỉ; biển chỉ đường đọc rõ trước trúc |
| Cảnh nền | Thêm lớp núi xa nhạt,4 silhouette núi và3 rừng lá rộng;2 cụm trúc nền, đặt không đều, chừa khoảng thoáng |
| Đất |3 decal tầng trầm tích, đá chìm, rễ và bóng sát lớp mặt; không đổi Forest Kit, không tạo hang/đường đứng mới |

Giữ hướng sáng trên trái, gỗ ấm/ngói xanh xám/vải ngà/đá xám và màu thiên nhiên
tiết chế theo Visual Bible. Cụm hình chính3px với chữ biển native threshold128;
không anti-alias artwork. Bảng màu cụ thể là lựa chọn của bản review, chưa thành
chuẩn màu chính thức toàn game. Phía Tây lò than, giữa đa và phía Đông dược thảo
là ba điểm nhớ; Mộc An và lối Luận Võ ít màu nhấn hơn.

## Nguồn và khả năng tái dựng

```sh
python3 -B art/maps/van-khe-thon-architecture/source/build.py
python3 -B art/maps/van-khe-thon-architecture/source/build.py --verify
python3 -B -m unittest discover -s art/maps/van-khe-thon-architecture/source -p 'test_*.py' -v
```

Python3/Pillow, DejaVu Sans có sẵn. Builder chỉ ghi trong thư mục kiến trúc này.
59 module PNG RGBA alpha0/255,8 assembly và19 PNG review; không xuất PNG nguyên
căn nhà trùng nguồn. Review/metadata chưa phải asset runtime đã duyệt.

- [source/draw.py](source/draw.py): hình gốc của bộ kiến trúc hiện tại.
- [source/polish.py](source/polish.py): pass vật liệu/hình khối và module bổ sung,
  kế thừa hình/footprint, không mở ảnh tham khảo để lấy pixel.
- [source/scene.json](source/scene.json): recipe ráp,87 placement, layer/anchor,
  ràng buộc SHA Layout02 và ghi chú ngoại lệ.
- `source/baseline_draw.py` + `source/baseline_scene.json`: source Review01 đóng
  băng để tái dựng ảnh trước/sau từ dữ liệu. Không lấy screenshot làm nguồn,
  không phải pipeline runtime thứ hai.
- [manifest.json](manifest.json): palette, kích thước/bbox/anchor, render plan,
  provenance, SHA-256 đầu vào/source/output, kết quả kiểm tự động.
- [source/test_architecture.py](source/test_architecture.py): regression giới hạn
  alpha/palette, recipe, foreground, biển, decal và bố cục bất biến.

## Ranh giới dữ liệu và layer

Layout02 vẫn84×24cell72px,6048×1728, cùng5 NPC /7 khu /3 cửa /spawn /route /
collision dự kiến /Q1-Q2 /safe zone không quái. Mặt đường vẫnY1152, cầu ngắn vẫn
theo layout, không thêm slope/ladder/drop bắt buộc. Tất cả PNG Forest Kit, H01,
mob và NSO chỉ đọc; không sửa hoặc chép lại thành nguồn artwork mới.

Nhà vẫn canvas432×288 /288×360 /360×288 tương ứng nhà thuốc/kho/lò rèn. Đa vẫn
432×480 root2880,1152, anchor216,480; vách sau lò288×360 root720,1152,
anchor264,360. Đây là hai ngoại lệ hình ảnh từ Review01, không mở thêm geometry.

Thứ tự vẽ: trời → núi xa/núi/rừng → trúc nền → kiến trúc → props → tile Layout02
→ decal đất có mask → biển chỉ đường → H01 tùy view → tán đa → nhãn review tùy view.
Biển được vẽ sau trúc gốc và trước nhân vật để không mất chữ; tọa độ không đổi.

**RGB trong đất có thay đổi theo decal đã khai báo.** Mask decal lấy alpha đất
gốc, chừa24px dưới mọi mặt trên và6px ở thành/đáy. Không vẽ lên cỏ, không mở lỗ,
không vẽ qua khe cầu; RGB ngoài mask giữ nguyên. Đây là xử lý presentation,
không thay tile/collision hoặc suy ra collider từ các đường đá/rễ.

## Kiểm chứng và trạng thái

Verify tái dựng từng byte59 sprite/19 review/manifest. Regression kiểm alpha
bẩn, màu ngoài bảng, sai root, module tràn khung, mép nền, nhà che NPC/spawn,
tán che H01, decal không nằm trong đất và biển bị trúc che.25 cặp mép nền
(4² núi +3² rừng),13 điểm đứng và31975 pixel H01 được kiểm; mặt cỏ/thành đất
ngoài decal giữ nguyên. Không dùng PASS kỹ thuật để thay đánh giá mỹ thuật.

Đã đối chiếu Visual Bible, world/services, quest Q1/Q2, runtime/asset workflow,
H01/P00 native, mob HL và bảng/originals Vân Khê022/162/032. Mẫu NSO chỉ dùng học
nhịp cảnh/lớp/kiến trúc; không lấy pixel hay layout. Trạng thái vẫn **CHỜ DUYỆT**.

Pending: duyệt mỹ thuật, artwork NPC riêng, import và mọi kiểm chứng runtime
Unity. Lửa/đèn/dược thảo đều là hình tĩnh. Không commit hoặc push.
