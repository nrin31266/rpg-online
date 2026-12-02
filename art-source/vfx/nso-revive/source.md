# NSO Revive & 2s Invulnerability VFX Provenance

- **Trạng thái bản quyền**: `borrowed-demo` (nguồn Teamobi / pack local NSO dùng cho bản thử phi thương mại; cần thay bằng VFX vẽ riêng trước phát hành thương mại).
- **Đối chiếu mã nguồn NSO**:
  - Client `research/NSO_Local_148_TB2.jar` -> `nameBK.o()` (gọi khi nhận `CMD.ME_LIVE = -10`) gọi `nameBX.a(20, this, 2)`, phát `nameBS.a[20]` = `nj_effect` ID `21` (6 mảnh dấu `+` cyan bay lên: `Small324`, `Small325`, `Small326`, `Small1017`, `Small1018`, `Small1019`).
  - Server `research/SRC NSOACE FIX/nsoz.sql` -> `effect_data` ID `0` (`Effect/3/0.png`), vòng hào quang xoay 8 frame ở density `3×` (`96×339`, tọa độ 1× nhân 3 theo bảng `effect_data`).
- **Tạo & kiểm chứng**: `python3 art-source/vfx/nso-revive/export.py --verify`

| File nguồn / xuất | Kích thước | SHA-256 |
| --- | --- | --- |
| `research/SRC NSOACE FIX/Data/Img/Effect/3/0.png` | `96×339` | `66961dd4aebb23a1941b1df91b67a1a01174fdc51bd434ddf109227e552d9bf3` |
| `research/SRC NSOACE FIX/Data/Img/Small/3/Small324.png` | `24×54` | `4da4f6346dd9523c770f0305dfe5dfad27e2614997108f92a79ef4cbf0836ded` |
| `research/SRC NSOACE FIX/Data/Img/Small/3/Small325.png` | `24×78` | `a426182baeda1b66bd0bd0c68b9ebceae70e941f09a23b605302eda8afeff8d8` |
| `research/SRC NSOACE FIX/Data/Img/Small/3/Small326.png` | `21×90` | `b68fb8973a67000e8599bd272a496087ddb096e83dde05a9e3a147e811b9c0dc` |
| `research/SRC NSOACE FIX/Data/Img/Small/3/Small1017.png` | `24×54` | `791f8103be281196b2a227329bb2be88f7e22b7fa4b473be4feb6588776576b2` |
| `research/SRC NSOACE FIX/Data/Img/Small/3/Small1018.png` | `24×78` | `f17467b91135406d3b10077eb95a3d08593aeba96c483b0580fbcfd2d96973b` |
| `research/SRC NSOACE FIX/Data/Img/Small/3/Small1019.png` | `21×90` | `50173b4b6ae343fa78f6687a21dce94ad4e17f8c19e4074e2e12a1c26ff1f2fd` |
| `apps/client-unity/Assets/GameArt/VFX/Revive/nso-revive-ring.png` | `768×48` (8 ô `96×48`) | `5d7a5fab42faeb70145af473a92a2b867963ecae0d5cac19d2660257e319c03b` |
| `apps/client-unity/Assets/GameArt/VFX/Revive/nso-revive-sparkles.png` | `144×90` (6 ô `24×90`) | `e52fb4cd4d60e82539e57a1dd34b0780be115ee1312ae2e8058fcb7f78bb2768` |
