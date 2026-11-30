# Bù Nhìn Rơm — 0_hl

Bộ ba pose từ [source hiện hành theo characters](source/source.md), dựng lại ngày **2026-11-15**. Giữ bùa trên trán và một bia lớn giữa ngực; đổi nét nguồn từ mảng/viền kiểu icon sang cụm sáng–tối nhỏ theo reference nhân vật. Hit gập giữa thân; Death có bia nứt, bùa rách, te tua và bật cả cọc theo hướng chéo. Đây là artwork/review cần thẩm hình, chưa import Unity hoặc đổi gameplay.

## File để xem

- [0-hl-frames.png](study/0-hl-frames.png): ba pose Idle / Hit / Death cùng tỉ lệ 1×.
- [0-hl-actions.gif](study/0-hl-actions.gif): lưới NSO hai cột × ba hàng: Idle / Move; Attack A / Attack B; Hit / Death. Bù nhìn không có Move/Attack, các ô đó ghi đúng trạng thái thiếu động tác.
- [0-hl-combat.gif](study/0-hl-combat.gif): hai phía đánh gần/xa vào bù nhìn; đòn đầu dùng Hit rồi hồi, đòn cuối chuyển thẳng sang Death và bay khỏi khung.

## Source và chuẩn hóa mức 3

- Master: `source/source.png`, **2172 × 724 RGB**, SHA-256 `afee07ce677a4c80fe33d33b0ae2dabf7faa7083baa3d3e769b4d06f63363992`. Sao nguyên byte từ output imagegen `exec-5740bb29-f388-4ea3-b31e-dd67382a24b6.png`; artwork AI do Codex tạo theo feedback chủ dự án, không ghi là tranh vẽ tay. [Prompt/provenance](source/source.md) nằm cạnh master hiện hành; các bản concept trùng đã xóa.
- Cắt theo khoảng trắng X **0–620 / 620–1240 / 1240–2172**. Flood-fill nền gần trắng từ mép; giữ trắng khép kín, gỡ matte ở viền, alpha nhị phân 0/255 và RGB trong suốt bằng 0.
- Bỏ speck nguồn 1–15 px, gồm một vệt1 px cao/13 px diện tích ngoài thân ở pose Death của source hiện hành; giữ toàn bộ **1 / 4 / 5** thành phần rơm thật, kể cả rơm rời. Kiểm từng thành phần còn pixel sau chuẩn hóa và ngưỡng alpha.
- Cả ba pose dùng **một scale 141/724 ≈ 0,19475**, cùng pha toàn master **2172×724 → 423×141 bằng Lanczos**, không fit từng bbox, không xoay hoặc scale riêng Death. Neo cọc được đổi tọa độ sau khi hạ master, trước đặt lên canvas chung. Scale được căn lại theo source vẽ mới để giữ chiều cao Idle124 px; không thu nhỏ hình để tạo cảm giác giảm đồ họa.
- Dùng trực tiếp `palette_for` và `pixel_image` của [builder nhân vật](../../characters/player/source/build.py): bảng màu chung tối đa256 màu kể cả viền, không dithering, alpha cutoff128 thành0/255, viền tối bên trong1 px màu(20,20,26). RGB trong suốt được trả về0. Master lớn giữ nét/mảng đơn giản; sprite native mới là mức pixel xuất. Preview phóng dùng nearest, không blur hoặc lượng tử lặp lên output cũ.
- **Density 3 / PPU 96** là quy ước nguồn/world scale. Không ép chiều cao hình mới bằng 93 px của bù nhìn NSO; lượt thử như vậy đã làm hình quá nhỏ và được sửa lại theo feedback.

Phong cách nguồn được đối chiếu trực tiếp với [preview chất pixel characters](../../characters/player/vo-phuc/demo/pixel-quality.png). Kiểm kỹ thuật không thay việc thẩm nét ở native1×; các bản thử và ảnh so sánh tạm không giữ trong repository.

| PNG | Pose | Canvas RGBA | Bbox hữu hình | Neo cọc nguồn | Offset visual |
| --- | --- | --- | --- | --- | --- |
| `sprites/0_hl_0.png` | Idle | 200 × 132 | 86 × 124 px | (313,688) | (0,0) |
| `sprites/0_hl_1.png` | Hit gập thân | 200 × 132 | 103 × 119 px | (961,688) | (0,0) |
| `sprites/0_hl_2.png` | Death bật chéo | 200 × 132 | 128 × 114 px | (1519,665) | (-24,-5) |

Điểm neo chung trên canvas là **(100,128)**, pivot Unity dự kiến Bottom-Center (0,5;0), offset hình từ đáy canvas (0,-4) px. Idle/Hit cùng đáy cọc; Death giữ raster source nghiêng và offset presentation, không dựng collider từ bbox. Idle cao **1,2917 u ở PPU96**, chưa chứng minh camera/collider phù hợp trong Unity. Impact trúng tâm đỏ của bia tại **(100,65)** trong PNG Idle.

## Nhịp GIF và phần tham khảo NSO

Builder gọi trực tiếp `mob_study.action_grid` và `mob_study.sample` của pipeline NSO. Hit giữ nhịp reaction/flash và hai ngữ cảnh của reference bù nhìn0; chỉ thay reaction raster2 của NSO bằng **Hit raster1** mới. Các ô trống giữ nguyên ý nghĩa bù nhìn cố định, không tự thêm kỹ năng/chạy/đánh.

Theo lựa chọn Death văng chéo của chủ dự án, preview dùng trực tiếp **`mob_study.death_offset` cùng đường bật → nảy → văng/rơi như NSO53**; hình terminal là pose2 riêng. Đây là thay đổi presentation được chọn cho review, không phải tuyên bố NSO bù nhìn0 gốc có đường chết này. Gốc gameplay của review giữ nguyên, chỉ hình được dịch; raster/quỹ đạo mirror cùng phía đúng một lần.

- Actions: **100 ms/sample, 48 sample/phía**, hai phía, **9600 ms**. Nhánh Death lặp chu kỳ preview24 sample như sampler nguồn; không phải hồi sinh gameplay.
- Combat: **60 sample/phía, 12000 ms**. Hai panel cùng fatal tại sample36, còn đủ24 sample cho toàn đường Death. Kiếm phải chạm silhouette; đạn release trước impact. Sau fatal không phát đòn mới. Đổi phía/reset cuối GIF chỉ là reset lượt xem.
- Kết quả hiện hành mã hóa **76 frame actions / 92 frame combat**. GIF gộp hold trùng nhau bằng duration; số frame mã hóa không phải số raster gốc hoặc FPS gameplay.

Player **NSO A1/Head23**, sword12/paint0, bow14/paint16, arrow1 (264/265/266), impact50 (997/288) là borrowed-demo đọc từ pipeline hiện có. Quyền nguồn chưa xác minh cho release. Không ghi là artwork Huyền Lộ tự vẽ hoặc dùng GIF làm bằng chứng damage/skill/online.

## Dựng và kiểm

Từ root repository, dùng Python/Pillow hiện có; builder chỉ ghi PNG/GIF/metadata bộ0, không gọi writer NSO hoặc bộ mob khác:

```sh
PYTHONDONTWRITEBYTECODE=1 python3 art/mods/0/tools/build.py
PYTHONDONTWRITEBYTECODE=1 python3 art/mods/0/tools/build.py --verify
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s art/mods/0/tools -p 'test_*.py' -v
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s art-source/references/nso/tools -p 'test_mob_remake_storage.py' -v
```

Đợt này trên HEAD **2b6fb05 + local changes**, Linux, Python **3.14.8**, Pillow **12.3.0**. Verifier và **13/13 regression riêng pass**: giữ rơm/alpha/neo, chiều cao/palette, viền native đúng quy tắc nhân vật, tâm impact đỏ, Hit khác Death, nhịp reaction nguồn, Death dịch hình giữ root, fatal dùng đúng pose, kiếm chạm/đạn tới trước reset và media hashes/durations. Đã giải mã GIF theo thời gian thật và xem các pha flash, bật, nảy, rơi của hai panel. Không tính frame index thành sample100 ms vì GIF gộp hold.

Kiểm storage **9/9 pass**, checksum ledger của các mob khác **41/41 OK**. Dựng lần hai giữ nguyên SHA-256 cả sáu media. Link checker **744 link, 0 thiếu/0 anchor hỏng**; diff whitespace trong phạm vi sửa sạch. NSO và các bộ53/131/134/178 không có diff trong lượt này.

Chưa import/kiểm camera, timing/collider hoặc gameplay Unity. Chỉ có ba raster đã chọn, chưa đủ coverage production sáu hình của direction Art; không dùng preview thay nghiệm thu runtime. Không commit/push.
