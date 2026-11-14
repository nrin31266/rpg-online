# Trúc Giáp Thú 131 — review Huyền Lộ

Pipeline hiện hành của bộ bốn pose nằm tại [manifest.json](manifest.json) và
[tools/review.py](tools/review.py). Artwork Death do người dùng duyệt ngày 2026-11-12;
animation mới vẫn chờ thẩm, chưa tích hợp Unity hoặc xác nhận gameplay.
Metadata/builder ba pose trong `art-source/` là bản cũ được giữ nguyên, không dùng
chúng để ghi đè bộ review này.

## Nguồn và chuẩn hóa

- `source/source.png`: sheet remake cũ do người dùng cung cấp; không ghi đè.
- `source/death.png`: bản nguyên byte ảnh **Trúc Giáp Thú gục ngã.png** đính kèm,
  1427×1102 RGBA. SHA-256: `9b1579a036d43332e03725ff61e6ac0e6747a6dfc61dcb619f814259031fe6e4`.
- `sprites/131_hl_0..2.png`: giữ nguyên byte, 132×96, contact (66,93).
- `sprites/131_hl_3.png`: 168×96, contact (84,93); vùng hữu hình 127×88 tại
  bbox (37,5,164,93). Canvas rộng hơn để chứa đầu/hạt, không phóng lớn thân.

Death dùng alpha ngưỡng 128, giữ thân và đủ ba hạt; bỏ alpha rác thấp ngoài chúng.
Scale đồng nhất `sqrt(5351/203878) = 0.1620064453870666`, nearest-neighbor, mốc nguồn
(623,793). Giữ RGB tại pixel nguồn được chọn, alpha 0/255, RGB nền trong suốt bằng 0.
Không vẽ lại, recolor, sửa outline, quantize palette PNG hoặc tạo ảnh bằng AI trong task này.
Sau chuẩn hóa còn 5343 pixel thân và 16/8/10 pixel của ba hạt. Mắt và lưỡi còn rõ.

Nguồn artwork do người dùng cung cấp, tham khảo NSO; model/job chưa biết. Actor A7,
đạn g99/trail, kiếm/cung và hiệu ứng trong review là tài nguyên tham khảo NSO.
Quyền bên thứ ba chưa xác minh; không thay đổi provenance hoặc quyền sử dụng khi dựng review.

## Mapping pose → action

| Action | Pose | Trạng thái / cách dùng |
| --- | --- | --- |
| Idle | 0 | Reuse; một raster đứng |
| Move | 1,1,0,0 | Reuse; sampler NSO 131, 100 ms/sample |
| Attack A | 0 | Reuse; chưa có raster windup/release riêng |
| Attack B | — | Missing; ô review để trống có nhãn |
| Hit | 2 / action đang chạy | Reaction pose 2 khi đi/đứng; flash trong đòn giữ clock gốc |
| Death | **3 duy nhất** | Artwork đã duyệt; timeline review mới, chỉ offset Y |

Không dùng mapping ID 53. Chỉ tái sử dụng helper compositing/actor đọc dữ liệu của bộ 53.
Năm action còn lại giữ sampler NSO131; Death giữ kích thước nhưng mirror ảnh và hướng văng
theo178 trong hai lượt nhìn. Review có thể dùng palette GIF toàn cục theo writer cũ; PNG giữ màu nguồn.

## Death hiện hành — thuật toán178 nguyên bản (2026-11-14)

Dùng trực tiếp **`mob_study.death_offset(tick, airborne, mirrored)`**, chính hàm mà
`mob_178_hl.render → mob_study.action_grid` dùng. Không copy công thức sang thuật toán mới,
không nhân biên độ, dịch clock, khóa X, clamp Y, nền phụ hoặc corpse hold.

Nguyên nhân bản trước sai: đã thay đường X/Y bằng Y đơn lẻ, giảm biên độ, bỏ hai sample đầu,
cắt phần rơi cuối và buộc dừng trên nền thấp hơn. Toàn bộ các override đó đã được bỏ.

Giữ 100ms/sample, `phase=tick%24`, `t=max(0,phase−2)`; `dx=±9t`. Facing đảo cả ảnh và
hướng văng như178, không rotate/stretch/tint. Alpha PNG không đổi. Hai chu kỳ24 sample
trong mỗi lượt48 sample; reset tại sample24, đổi hướng sau48. Reset là vòng preview,
không phải hồi sinh gameplay. Cuối chu kỳ sprite đi khỏi viewport do tọa độ, không fade/xóa sớm.

Khác biệt raster bắt buộc: mẫu178 dùng Idle trong phase0/1, còn remake dùng **duy nhất pose chết**
ngay từ sample0 và mọi lần reset; giữ nguyên offset0 của hai sample đó. Không dùng Idle/Hit
trong timeline Death. Vị trí panel theo common origin/64px của renderer178; một guide thềm
196px đúng hướng mẫu, không thêm nền thứ hai hoặc chữ kỹ thuật trong ô Actions.

| Phase trong chu kỳ | Quỹ đạo nguồn, không sửa |
| --- | --- |
| 0–2 | X0/Y0; đã dùng pose chết |
| 3–6 | Bật; đỉnh (X36,Y−48) ở6 |
| 7–10 | Rơi; thềm (X72,Y0) ở10 |
| 11–13 | Nảy nhỏ; đỉnh (X99,Y−18) ở13 |
| 14–16 | Rơi; qua thềm (X126,Y0) ở16 |
| 17–23 | Văng/rơi: Y36,144,324,576,900,1296,1764; X135..189 |
| 24 | Reset về (0,0), vẫn sprite chết; lặp chu kỳ tiếp |

Dấu X đảo khi nhìn trái. Không đặt điểm tiếp đất cuối hoặc giai đoạn đứng yên.

131 dùng nhánh `airborne=False`, chỉ sprite3. Không giảm biên độ vì tự diễn giải trọng lượng;
không ghi lại PNG hoặc sửa anchor. Actions và fatal demo Combat dùng cùng timeline/compositor.
So sánh động: [bốn mob cùng lúc](../53/study/death-motion-178-53-131-134.gif).

## Output review

- `study/131-hl-frames.png`: bốn ô, 1640×220; ba ô đầu giữ trình bày cũ.
- `study/131-hl-actions.gif`: sáu ô, 820×1188; 96 sample logic / 9,6 giây.
- `study/131-hl-combat.gif`: gần/xa, 2000×620; 196 sample logic / 19,6 giây.
- `study/131-hl-death-compare.png`: 1640×792; tám sample motion178, chỉ pose3; GIF chung mới là đối chiếu động.

Combat mỗi hướng gồm 40 sample thường, 10 chuẩn bị phản đòn, 48 Death. Đoạn thường
giữ outfit A7, g99 scale2/trail, release12 và impact gần12/xa20. Giữ lean0 như HL cũ;
socket (119,44) trừ contact (66,93) thành muzzle (53,−49), sửa khe padding 3 px.

Phản đòn chỉ là minh họa chí mạng: fatal ở sample50 mỗi hướng; chuẩn bị dùng pose sống
nằm **ngoài** Death. Kiếm paint0 chạm thân ở step2; cung paint16/arrow1 phát ở sample44,
đường tên 6 sample dùng thuật toán fixed-point nguồn với aim riêng Idle (90,60),
world (324,402). Không dùng aim của Nấm. Sau fatal không gọi renderer tấn công của quái.
Không thêm quy tắc damage, HP hoặc kỹ năng gameplay.

GIF loop0/disposal2; writer gộp các frame giống nhau nhưng giữ duration. Số frame mã hóa,
hash và kích thước thực tế do builder ghi vào `manifest.json`, không dùng số output cố định.

## Dựng và kiểm

Từ root repository, dùng Python 3 có Pillow đã cài; phiên bản môi trường được ghi trong manifest.
Một lệnh dựng lại review, metadata/checksum và tự verify; không ghi lại sprite3:

```sh
PYTHONDONTWRITEBYTECODE=1 python3 art/mods/131/tools/review.py
```

Chỉ kiểm, không dựng:

```sh
PYTHONDONTWRITEBYTECODE=1 python3 art/mods/131/tools/review.py --verify
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s art/mods/131/tools -p 'test_*.py' -v
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s art/mods/53/tools -p 'test_*.py' -v
sha256sum -c art/mods/SHA256SUMS
git diff --check
```

Kiểm thử vô hiệu hóa raster 0/1/2 trong Death; so từng sample dịch nguyên sprite3,
hai panel/hai hướng; kiểm alpha/màu/hạt/mắt/lưỡi, X/Y hai hướng, nảy/văng/rơi ra khung và reset,
normal sampler, aim/contact phản đòn, GIF giải mã/phase probes và toàn bộ ledger.
Đã dựng hai lần để đối chiếu hash và xem sheet/montage/frame va chạm. Đây là kiểm
preview, chưa kiểm Unity, runtime socket, combat hoặc feel trong game.
