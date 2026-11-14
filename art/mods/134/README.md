# Huyền Nhãn Phong 134 — năm pose Huyền Lộ

Death preview do người dùng duyệt ngày **2026-11-14**, tích hợp thành pose **4**.
Pipeline hiện hành: [manifest.json](manifest.json), [tools/review.py](tools/review.py),
[regression](tools/test_review.py). Bộ review chưa là animation gameplay Unity.

## Artwork và nguồn

- `source/source.png`: sheet AI remake cũ do người dùng cung cấp, giữ nguyên byte.
- `source/death.png` và `sprites/134_hl_4.png`: hai bản sao **nguyên byte** PNG preview
  đã duyệt, 144×130 RGBA; SHA-256
  `c12cc3be2d22e65586cf46d9364d2388ac22355005383af658efe2f92bcc7821`.
- Death được ghép/chỉnh pixel bằng Pillow từ cánh HL pose0 và đầu/thân/chân/râu HL pose3;
  không tạo bằng AI trong bước vẽ preview hoặc tích hợp. Giữ nguyên thiết kế đã duyệt,
  không resize, recolor, sửa mắt, outline, alpha, thêm hiệu ứng hoặc vẽ lại.
- `sprites/134_hl_0..3.png` giữ nguyên byte. Cả năm PNG cùng canvas 144×130, density3,
  palette32 và body root author (72,102). Death có bbox (18,90,119,127), vùng hữu hình
  101×37, alpha0/255 và một silhouette nối liền; không còn chấm Hit rời trong pose chết.

Corpse thấp hơn theo dáng đã duyệt, không scale nhỏ thân. Ground contact của Death là
(72,127), tách khỏi body root và 3px padding dưới canvas. Renderer giữ common origin và guide theo178, không ép contact này tiếp đất hoặc giữ corpse;
không sửa vị trí pixel trong PNG. PPU96 vẫn là target art, chưa import Unity.

Nguồn cũ, quyền NSO và model/job của sheet ban đầu giữ theo provenance trong
`art-source/work/mobs/134_hl/source.md`. Actor/đạn/trail/impact trong combat vẫn là NSO
`borrowed-demo`, quyền bên thứ ba chưa xác minh. Không đổi quyền sử dụng khi tích hợp.

## Mapping

| Action | Pose | Mapping/coverage |
| --- | --- | --- |
| Idle | 1,1,0,0 | Cycle cánh nguồn, 100ms/sample |
| Move | 1,1,0,0 | Reuse cycle cánh; không thêm raster |
| Attack A | 2 | Reuse/proposal pose bay thấp; không có raster chích riêng mới |
| Attack B | — | Missing, giữ ô trống có nhãn |
| Hit | 3 / current action | Pose3 khi đi/đứng; flash trong Attack giữ clock nguồn |
| Death | **4 duy nhất** | Không dùng Idle/Hit, không vỗ cánh, bob, đổi hướng hoặc hình |

Sampler năm action sống dùng NSO **đúng ID134**; giữ HL bob ±2px đã có trong năm ô đó.
Death không kế thừa bob. Tất cả raster giữ scale1. Nửa sau Actions mirror các ô sống;
Death mirror theo facing như178, không rotation hoặc biến dạng.

## Death hiện hành — cùng sampler178, nhánh quái bay có sẵn (2026-11-14)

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

134 chỉ dùng sprite4; truyền **`airborne=True`**, tham số có sẵn trong chính hàm nguồn,
không đặt quỹ đạo riêng. Nhánh này có `landing=12, floor=96`; nhánh178 ground dùng8/0.
Vì vậy nhịp chạm thềm khác ground; không giả rằng bốn con có các giá trị Y giống hệt nhau.
Guide đất và tọa độ panel vẫn lấy đúng renderer nguồn; bỏ dịch panel lên36px của bản cũ.

| Phase trong chu kỳ | Quỹ đạo nhánh airborne nguồn |
| --- | --- |
| 0–2 | X0/Y0; cao96px so với guide thềm, đã dùng pose4 |
| 3–7 | Bật; đỉnh (X45,Y−65) ở7 |
| 8–14 | Rơi; thềm (X108,Y96) ở14 |
| 15–17 | Nảy nhỏ; đỉnh (X135,Y78) ở17 |
| 18–20 | Rơi; qua thềm (X162,Y96) ở20 |
| 21–23 | Văng/rơi: (171,132), (180,240), (189,420); ra khung |
| 24 | Reset (0,0), vẫn pose4; không Idle/Hit hoặc corpse hold |

Dấu X đảo khi nhìn trái. Không bob/vỗ cánh trong Death.
So sánh động: [bốn mob chung mốc đất và clock](../53/study/death-motion-178-53-131-134.gif).

## Combat và output

Combat NSO134 **không có Death**, nên không chèn đoạn phản đòn/chí mạng hoặc pose4.
Giữ nguyên 40 sample mỗi hướng: outfit `default`, hover−60, lean0, gần100px, socket mỏ
pose2 (97,110), muzzle(25,−20), release12, impact gần12/xa20, g99 vàng/trail scale2,
impact50 và hồi thế như trước. Combat được dựng/verify lại và giữ nguyên SHA-256 so
với bản trước tích hợp; không có Death bị lẫn vào Hit.

- `study/134-hl-frames.png`: năm ô liên tiếp, **2050×254**, bốn ô đầu giữ nguyên.
- `study/134-hl-actions.gif`: sáu ô **820×1290**, 96 sample logic, **9600ms**.
- `study/134-hl-combat.gif`: gần/xa **2000×620**, 80 sample logic, **8000ms**.
- `study/134-hl-death-compare.png`: **1640×860**; tám sample source motion, chỉ pose4, không giữ corpse.

GIF loop0/disposal2, gộp hold giống nhau; số frame mã hóa thực và hash ở manifest.
PNG/GIF theo `.gitattributes` Git LFS hiện hành; builder không stage, commit hoặc push.

## Dựng và kiểm

Từ root repository với Python3/Pillow:

```sh
PYTHONDONTWRITEBYTECODE=1 python3 art/mods/134/tools/review.py
PYTHONDONTWRITEBYTECODE=1 python3 art/mods/134/tools/review.py --verify
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s art/mods/134/tools -p 'test_*.py' -v
sha256sum -c art/mods/SHA256SUMS
```

Builder chỉ đọc năm PNG, dựng review/metadata và cập nhật **các entry134** trong ledger.
Không gọi extractor cũ, không tạo lại sprite. Entry point `mob_134_hl.py` mặc định chuyển
sang builder/verifier này. Metadata bốn pose trong art-source giữ nguyên để truy vết và
kiểm extraction khi được truyền rõ; không dùng hash review cũ để kiểm bộ năm pose.

Kiểm thử vô hiệu hóa pose0..3 trong Death và pose4 trong combat; đối chiếu từng sample,
96 sample Death giải mã, mapping/clock, pixel bob cũ, X/Y/exit/reset và palette/alpha.
Builder được kiểm tính tái lập bằng SHA-256 hai lần; regression53/131/NSO kiểm riêng.
Các preview tạm chỉ được dọn sau khi source/death và sprite4 đã khớp byte và verify đạt.
Chưa kiểm import/compile, camera hoặc PlayMode Unity trong lượt artwork này.
