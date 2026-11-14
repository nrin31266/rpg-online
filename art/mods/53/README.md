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
  Kích thước không đổi; X/Y và mirror theo sampler178, không chặn đuôi rơi.
- `53-hl-actions.gif`: bố cục sáu ô cũ, **96 samples ×100 ms =9.6 s**, nửa sau mirror;
  Death lặp mỗi24 sample như178, không dùng Idle ở đầu hoặc sample24;
  reset khi chuyển hướng/vòng xem mới không phải hồi sinh gameplay.
- `53-hl-combat.gif`: giữ cycle gần/xa gốc **40 samples mỗi phía**, nối **10 samples chuẩn bị phản đòn**
  và **48 samples chung Death**. Tổng **196 samples ×100 ms =19.6 s**. Normal scene/nhân vật đổi hướng
  như trước; Death mirror theo facing178, chữ không bị mirror.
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
| HL cũ giữ corpse | 66 / 102 | 9600 / 19600ms | 0 / 2 |
| HL hiện hành | Xem `manifest.json` | 9600 / 19600ms | 0 / 2 |

Tất cả lấy mẫu100ms; frame mã hóa được gộp hold100/200ms hoặc dài hơn, không đồng nghĩa số samples.

| Action | NSO → HL | Motion/timing thực |
| --- | --- | --- |
| Idle | 0 → 0 | Giữ hình; mẫu không có pose thở khác |
| Move | 1,1,0,0 → 1,1,0,0 | 100ms/sample, chu kỳ400ms, không tự thêm bước chân |
| Attack A | reuse0 → reuse0 | `sample`: ra đòn từ phase2; body chưa có raster windup/release riêng |
| Attack B | none → none | Ô missing, không giả nhánh B |
| Hit | reaction2 → reaction2 | `sample`: pose2 tại5/6 khi đi/đứng; flash theo mẫu, giữ clock khi đang đánh |
| Death | Lấy X/Y của `death_offset`; **body3 xuyên suốt** | X/Y/mirror/exit/reset đúng178; không clamp/hold |

Combat thường dùng nguyên `mob_ranged.sample/scene`: vào thế4–7, lấy đà8–11, release12,
gần impact12, đạn xa/trail12–19, xa impact20, hồi thế rồi Idle từ28. Giữ g99 scale2,
thuật toán homing và dư ảnh tại vị trí cũ. Chỉ hiệu chỉnh anchor hình HL: gỡ khoảng trống
3px dưới body bằng contact root; socket mắt từ `(20,-24)` thành **(20,-21)** theo root đó.
Giữ `lean=0` của bộ HL để không xoay raster đã duyệt; mẫu NSO dùng lean6 độ. Đây là khác biệt
offset/rotation có khai báo, không đổi nhịp lấy đà, release, đường đạn hoặc va chạm mẫu.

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

53 dùng nhánh `airborne=False`, chỉ sprite3. View normalization theo source đã duyệt giữ nguyên.
Actions và fatal demo Combat gọi cùng `death_timeline(mirrored)` và compositor.
Montage tĩnh chỉ đọc tám sample của motion hiện tại; so sánh động bốn mob mới là đối chiếu chính:
[death-motion-178-53-131-134.gif](study/death-motion-178-53-131-134.gif), **820×860 / 9600ms**.
Hai cột:178/53 ở hàng đầu,131/134 ở hàng dưới; cùng mốc đấtY230, scale1 và clock/facing.
134 dùng nhánh airborne có sẵn nên bắt đầu cao96px và có nhịp chạm thềm riêng của nhánh này.

Builder53 dựng thêm GIF chung và khai báo nó trong outputs/ledger. Mỗi PNG sprite/source và
frames sheet giữ nguyên byte. Không sửa178, NSO hoặc gameplay. Source actor/đạn trong Combat
vẫn borrowed-demo; không có luật HP/loot/respawn mới.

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

Dựng cả ba bộ và GIF đối chiếu bằng một lệnh từ root:

```sh
PYTHONDONTWRITEBYTECODE=1 python3 art/mods/53/tools/death_compare.py --build-all
```

Regression `tools/test_death_reference.py` đối chiếu đầy đủ96 sample GIF178 thật, từng offset
X/Y hai hướng, raster Death duy nhất, rơi ra viewport/reset, năm ô sống, fatal demo Combat và
96 sample GIF chung. `manifest.json` ghi số frame mã hóa và SHA-256 thực sau mỗi build.

Số đo trực tiếp của reference178: canvas rig225×120, origin(112,108), stage386×296,
root stage(193,172), guideY172. Blit ảnh bắt đầu(81,64); ở phase23 nhánh phải là
(270,1828), nhánh trái là(−108,1828), đã ra khỏi stage. Phase24 quay về(81,64).
Trên GIF Actions, stage nằm tại offset(12,60) của ô Death; không lấy tọa độ cả grid
để kết luận sai rằng sprite đứng yên. Test giải mã đủ96 sample để đối chiếu renderer.
