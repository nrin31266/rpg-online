# Nấm Yêu — Death chỉ dùng một sprite pose 3 (2026-11-12)

Chủ dự án duyệt ảnh “Ảnh ChatGPT 13_31_42 12 thg 11, 2026.png” làm pose chết.
`source/death.png` và `sprites/53_hl_3.png` là **hai bản sao nguyên byte** ảnh gửi:
**1312×1199 RGBA**, SHA-256
`514f98390dc6db685cabc5d473097fcf577048c0ab2797940ba4ccf98fef1ea6`.
Không crop, thêm padding, đổi RGB/palette/alpha/outline hoặc tạo lại hình. Giữ cả ba hạt vuông
phía trên và alpha rất thấp ở vùng ngoài. Nguồn người dùng cung cấp từ ChatGPT; model/job và
quyền reference chưa xác minh. Chủ dự án là reviewer; chưa import Unity.

`source/source.png` cũ và ba PNG `53_hl_0..2.png` **không đổi**. Ba pose cũ có canvas 102×78;
không ép ảnh death lớn thành canvas này vì sẽ sửa file đã duyệt hoặc cắt pixel. Kích thước PNG
death lớn không có nghĩa quái chết được phóng lớn trong review.

## Review và mapping

- Nguồn pose 3 được giữ nguyên độ phân giải. **Chỉ view trong review** dùng cùng scale tham khảo
  `0.1311787072243346` (nearest affine, hệ số X/Y bằng nhau), không blur/quantize/recolor ảnh sprite.
  Neo body nguồn `(628,931)`, contact offset `(0,-3)` để khớp baseline hình hữu hình của ba PNG cũ.
  Toàn bộ canvas nguồn được đưa qua view transform, không lọc alpha hoặc bỏ thành phần rời.
  Metadata lưu riêng transform này; không import raw pose 3 cùng tỷ lệ pixel với pose cũ khi chưa xử lý binding.
- Review dùng một canvas ghép chung có padding để chứa toàn bộ view death, kể cả các alpha mờ ngoài
  body. Ba pose cũ giữ scale hiển thị **1×** và cùng root, không sửa pixel hay ghi lại các PNG đó.
- `study/53-hl-frames.png`: bốn ô liên tiếp pose 0/1/2/3, nhãn pose 3 thêm `death`;
  giữ nền `#202633`, font, panel, caption `AI remake / density 3 / draft` giống study trước.
- Idle/Move/Attack/Hit lấy trực tiếp mapping và sampler của **NSO đúng ID 53**; không thêm pose thở,
  recoil hoặc anticipation không có trong nguồn. Pose chết không nằm trong locomotion/attack.
  **Toàn bộ Death chỉ dùng pose 3**, từ sample0 đến47. Dùng chung `death_timeline()` và
  `death_layer()` cho cả hai GIF và montage. Không ghép pose0/1/2, không tint/flash/rotate/warp.
  X, kích thước và hướng sprite giữ nguyên, kể cả khi các ô khác đổi hướng; chỉ Y thay đổi.
- `53-hl-actions.gif`: bố cục sáu ô cũ, **96 samples ×100 ms =9.6 s**, nửa sau mirror;
  Death chạy một lần mỗi lượt, không dùng Idle ở đầu hoặc sample24. Giữ corpse đến sample47;
  reset khi chuyển hướng/vòng xem mới không phải hồi sinh gameplay.
- `53-hl-combat.gif`: giữ cycle gần/xa gốc **40 samples mỗi phía**, nối **10 samples chuẩn bị phản đòn**
  và **48 samples chung Death**. Tổng **196 samples ×100 ms =19.6 s**. Normal scene/nhân vật đổi hướng
  như trước, nhưng Death giữ nguyên hướng pose3, không lật hình quái; chữ không bị mirror.
  Fatal event và sample0 của Death tại **sample50 / 5.0s** mỗi phía (lượt mirror: **14.8s**), một lần/panel.
  Mọi hình sống trong đoạn chuẩn bị nằm **ngoài timeline Death**. Cận chiến dùng player paint0:
  bước2 chạm silhouette trước khi đổi sang Death. Xa dùng player paint16,
  phóng arrow1 tại sample44; đường đạn `build.arrow_path` gồm6samples44–49, trúng ở50.
  Đây là đoạn demo được thêm sau combat gốc vì mẫu không có lethal event; **không HP, sát thương,
  kỹ năng mới hoặc logic respawn gameplay**. Không gọi renderer đánh của mob trong đoạn Death,
  không đặt impact/tint lên sprite chết; Hit pose2 vẫn chỉ thuộc action Hit/đòn thường.
  Nhân vật mục tiêu/đạn/impact vẫn là NSO borrowed-demo, quyền bên thứ ba chưa xác minh.
- Palette GIF chung 256 màu là giới hạn của preview; PNG death lưu nguyên byte/palette/alpha nguồn.

## Đối chiếu animation NSO và mapping

Đã giải mã bằng Pillow từng frame, duration, loop, disposal; mẫu là GIF động thật:

| GIF | Frame mã hóa | Duration | Loop / disposal |
| --- | ---: | ---: | --- |
| NSO `53-actions.gif` | 84 | 9600ms | 0 / 2 |
| NSO `53-combat.gif` | 50 | 8000ms | 0 / 2 |
| HL phiên bản ghép pose0/2/3 | 66 / 98 | 9600 / 19200ms | 0 / 2 |
| HL hiện tại chỉ pose3 | **66 / 102** | **9600 / 19600ms** | 0 / 2 |

Tất cả lấy mẫu100ms; frame mã hóa được gộp hold100/200ms hoặc dài hơn, không đồng nghĩa số samples.

| Action | NSO → HL | Motion/timing thực |
| --- | --- | --- |
| Idle | 0 → 0 | Giữ hình; mẫu không có pose thở khác |
| Move | 1,1,0,0 → 1,1,0,0 | 100ms/sample, chu kỳ400ms, không tự thêm bước chân |
| Attack A | reuse0 → reuse0 | `sample`: ra đòn từ phase2; body chưa có raster windup/release riêng |
| Attack B | none → none | Ô missing, không giả nhánh B |
| Hit | reaction2 → reaction2 | `sample`: pose2 tại5/6 khi đi/đứng; flash theo mẫu, giữ clock khi đang đánh |
| Death | Chỉ lấy Y của `death_offset`; **body3 xuyên suốt** | X=0, không đổi hướng/hình; hai lần tiếp đất, giữ corpse |

Combat thường dùng nguyên `mob_ranged.sample/scene`: vào thế4–7, lấy đà8–11, release12,
gần impact12, đạn xa/trail12–19, xa impact20, hồi thế rồi Idle từ28. Giữ g99 scale2,
thuật toán homing và dư ảnh tại vị trí cũ. Chỉ hiệu chỉnh anchor hình HL: gỡ khoảng trống
3px dưới body bằng contact root; socket mắt từ `(20,-24)` thành **(20,-21)** theo root đó.
Giữ `lean=0` của bộ HL để không xoay raster đã duyệt; mẫu NSO dùng lean6 độ. Đây là khác biệt
offset/rotation có khai báo, không đổi nhịp lấy đà, release, đường đạn hoặc va chạm mẫu.

## Timeline Death chung

Giữ biên độ Y mẫu48/18px; chỉ dịch nguyên sprite3, không đổi tỷ lệ trong quá trình nảy.
Không dùng RNG; metadata lưu đủ48record: frame/time/duration/pose/dx/dy/ground impact/terminal.

| Frame | Thời gian | Pose | Pha / quỹ đạo |
| --- | --- | --- | --- |
| 0–2 | 0–300ms | **3** | Death bắt đầu ngay, hình chết nằm tại đất |
| 3–6 | 300–700ms | **3** | Bật lên, đỉnh y=-48 ở frame6 |
| 7–10 | 700–1100ms | **3** | Rơi lần đầu, chạm đất ở frame10 |
| 11–13 | 1100–1400ms | **3** | Nảy nhỏ, đỉnh y=-18 ở frame13 |
| 14–16 | 1400–1700ms | **3** | Rơi cuối, chạm đất ở frame16 |
| 17–47 | 1700–4800ms | **3** | Chết hoàn toàn, giữ đất3100ms, không trở lại Idle |

Chỉ tái dùng **Y** từ `mob_study.death_offset(frame)` tại frame3–16:
`t=max(0,frame−2)`, `dy=3t(t−8)` tới t8, rồi `dy=2k(k−6)` với k=t−8 tới k6.
**X luôn0**; sau landing cuối giữ `(dx,dy)=(0,0)`. Không dùng cú văng ngang126px của bản cũ
hoặc đoạn nguồn `36(t−14)^2` rơi khỏi frame. Không scale/rotate/flip body trong Death.
Không có chuyển Hit→Death bên trong chuỗi: mọi sample đã là pose3, cùng một root.
Mốc đất kiểm theo body alpha≥128; phép kiểm không sửa alpha các pixel nguồn rất mờ ngoài thân.

`study/53-hl-death-compare.png` chỉ có **cùng một pose3** tại frame0,2,6,10,13,16,17,47,
cùng tỷ lệ1×, X và hướng cố định; chỉ Y khác nhau. Đã thay montage cũ chứa NSO/pose2 bằng montage
một hàng mới, không gọi chuỗi ghép pose2/3 là Death. Sprite nguồn và sheet bốn pose không đổi.

**Quy tắc cho mob kế tiếp:** phân tích action/combat của đúng ID, mapping/timing/quỹ đạo/VFX trước;
sau đó thay artwork và chỉnh anchor. Khác biệt bắt buộc phải có lý do và kiểm bounds, không tự dựng
motion khác khi nguồn đã có cách phù hợp.

## Dựng và kiểm

Từ root repository, dùng Python/Pillow và font/pipeline đọc của repository:

```sh
PYTHONDONTWRITEBYTECODE=1 python3 art/mods/53/tools/review.py
PYTHONDONTWRITEBYTECODE=1 python3 art/mods/53/tools/review.py --verify
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s art/mods/53/tools -p 'test_*.py'
sha256sum -c art/mods/SHA256SUMS
```

Builder chỉ ghi hai GIF, montage, `manifest.json` cục bộ và các dòng checksum liên quan bộ53;
không viết sprite/sheet hoặc gọi builder NSO. `manifest.json` ở đây sở hữu mapping/view/output mới.
Metadata và builder cũ ở art-source được giữ nguyên theo phạm vi task; chúng vẫn mô tả ba pose
và hash review trước đây, **không phải verifier cho bản review bốn pose này**. Không chạy builder
cũ để ghi đè bộ mới. Đây chưa là thay đổi pipeline gameplay/Unity.

Verifier kiểm source/sprite death giống byte, hash ba pose cũ, các màu RGBA của view chỉ lấy từ
nguồn (không nội suy), padding/bounds, bốn ô sheet, mapping Death, toàn bộ GIF/frame duration
và checksum ledger. Kiểm probe thực trong GIF ở các pha bật/nảy/landing/corpse hai hướng.
Regressions kiểm sampler nguồn, hai đỉnh nảy giảm dần, body không xuyên đất, không cắt alpha,
counter sword/arrow đúng thời điểm và renderer mob không được gọi sau fatal. Kiểm **từng sample**
Death khi pose0/1/2 bị thay bằng `None`: layer, ô actions và montage vẫn dựng được. Đối chiếu pixel
của cả48 sample ×2 panel ×2 hướng combat với đúng sprite3 dịch tọa độ, không lật/đổi hình.
Nguồn death không được clean alpha theo thuật toán nguồn ba pose cũ. Chưa kiểm Unity/runtime.

Kết quả kiểm ngày2026-11-12: **14/14 focused tests pass**, verifier pass, **34/34 checksum OK**.
Đã xem montage chỉ có pose3 và kiểm tra GIF. Snapshot xác nhận toàn bộ NSO, bốn PNG sprite,
nguồn sheet/death, sheet bốn pose và các mob khác không đổi. `git diff --check` và link checker pass;
Git vẫn có công việc cũ, chỉ bộ53 cùng ledger thay đổi trong lượt này. Không commit/push.
