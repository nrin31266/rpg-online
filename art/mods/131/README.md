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
Năm action còn lại giữ sampler NSO 131; Death giữ nguyên kích thước, X và hướng trong
cả hai lượt nhìn. Review có thể dùng palette GIF toàn cục theo writer cũ; PNG giữ màu nguồn.

## Timeline Death dùng chung

48 sample × 100 ms = 4,8 giây, dùng cùng `death_timeline()` và compositor cho actions,
combat và montage. Không có pose sống/Hit hoặc hình trung gian bên trong Death.

| Sample | Diễn tiến |
| --- | --- |
| 0 | Pose 3 tại đất, phát một fatal event |
| 1–4 | Bật lên; đỉnh −32 px tại 4 |
| 5–8 | Rơi; tiếp đất tại 8 |
| 9–11 | Nảy thấp; đỉnh −12 px tại 11 |
| 12–14 | Rơi; tiếp đất lần cuối tại 14 |
| 15–47 | Giữ pose 3 bất động ở đất |

Lấy 2/3 đường Y của `mob_study.death_offset(frame+2)` đến sample 14. Không lấy X,
rotation, stretch hoặc đoạn rơi xuyên nền. Guide tiếp đất theo cạnh dưới vùng opaque,
không theo 3 px padding của PNG. Hướng pose chết được giữ cố định ngay cả khi scene lật.

## Output review

- `study/131-hl-frames.png`: bốn ô, 1640×220; ba ô đầu giữ trình bày cũ.
- `study/131-hl-actions.gif`: sáu ô, 820×1188; 96 sample logic / 9,6 giây.
- `study/131-hl-combat.gif`: gần/xa, 2000×620; 196 sample logic / 19,6 giây.
- `study/131-hl-death-compare.png`: 1750×280; chỉ cùng pose 3 tại các vị trí Y chính.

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
Một lệnh dựng lại sprite 3, review, metadata/checksum và tự verify:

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
hai panel/hai hướng; kiểm alpha/màu/hạt/mắt/lưỡi, bounds/ground, hai đỉnh nảy và hold,
normal sampler, aim/contact phản đòn, GIF giải mã/phase probes và toàn bộ ledger.
Đã dựng hai lần để đối chiếu hash và xem sheet/montage/frame va chạm. Đây là kiểm
preview, chưa kiểm Unity, runtime socket, combat hoặc feel trong game.
