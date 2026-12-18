# Âm thanh demo Huyền Lộ

Bộ `borrowed-demo` đã chỉnh sửa và nhập vào [HuyenLoSfx](../../../apps/game-unity/Assets/GameArt/Audio/Resources/HuyenLoSfx/). Codex chọn và xử lý ngày 18–19/12/2026. Chủ dự án duyệt lại độ lớn khi nghe trên loa và tai nghe. Giữ hiệu ứng ngắn của nhân vật mình điều khiển và tiếng báo trận đấu. Không lặp tiếng bước chân hoặc phát âm đánh của người đứng xem.

## Hai đoạn nhạc vùng an toàn

[Birdsong morning 01](https://commons.wikimedia.org/wiki/File:Birdsong_morning_01.ogg) của Martin Thurnherr (Matutinho), thu ngày 15/05/2022. Bản gốc và hai bản phối **VanKhe.ogg** và **ThanhTruc.ogg** dùng giấy phép [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). [Thông tin ghi công](../../../apps/game-unity/Assets/StreamingAssets/HuyenLo-audio.txt) đi kèm game. Các hiệu ứng CC0 được liệt kê riêng bên dưới.

Dùng Python 3 và FFmpeg chạy `python3 art-source/audio/demo/ambience.py "Birdsong morning 01.ogg" /tmp/hl-audio`. [Mã phối](ambience.py) kiểm tra SHA-256, lấy hai đoạn từ giây 8 và 274, lọc tiếng trầm và cao gắt, ghép vòng bằng hai giây chồng âm và thêm hai giai điệu ngũ cung tự soạn. Dịch điểm bắt đầu của vòng Vân Khê thêm 3,38 giây và Thanh Trúc thêm 3,85 giây để nghe chim ngay khi vào vùng. Chuyển phần đầu ra cuối vòng để giữ nguyên độ dài. Mỗi đoạn dài 48 giây, mono 32 kHz. Độ lớn tích hợp trước khi qua Unity lần lượt là −43,6 và −44,2 LUFS. Chỉ phát nền ở Vân Khê Thôn và Thanh Trúc Viện. Nhạc tắt dần khi rời hai vùng này.

## Tác giả và nguồn

Các bộ dưới đây được ghi nhận theo [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). Cảm ơn Kenney Vleugels, artisticdude, Ogrebane và TinyWorlds. Có thể dùng dòng ghi công này trong báo cáo hoặc màn hình giới thiệu demo.

| Mã | Tác giả và trang gốc | Bằng chứng đối chiếu |
| --- | --- | --- |
| K1 | Kenney Vleugels · [RPG Audio](https://kenney.nl/assets/rpg-audio) | [Bản lưu giấy phép](https://github.com/euuuuuuan/moonshard-warden-public/blob/897d26af64aab4003b057b3910a7118279b927d8/LICENSES/Kenney-RPG-Audio-1.0-LICENSE.txt) |
| K2 | Kenney Vleugels · [Impact Sounds](https://kenney.nl/assets/impact-sounds) | [Bản lưu giấy phép](https://github.com/euuuuuuan/moonshard-warden-public/blob/897d26af64aab4003b057b3910a7118279b927d8/LICENSES/Kenney-Impact-Sounds-1.0-LICENSE.txt) |
| K3 | Kenney Vleugels · [Music Jingles](https://kenney.nl/assets/music-jingles) | [Bản lưu giấy phép](https://github.com/euuuuuuan/moonshard-warden-public/blob/897d26af64aab4003b057b3910a7118279b927d8/LICENSES/Kenney-Music-Jingles-1.0-LICENSE.txt) |
| A | artisticdude · [RPG Sound Pack](https://opengameart.org/content/rpg-sound-pack) | [Nguồn và mã băm của gói gốc](https://github.com/blackopsrepl/grim-delver/blob/78ab95372bb9cdae2fda9ed56e92c6cfc0270420/ASSETS.md) |
| B | Ogrebane · [Battle Sound Effects](https://opengameart.org/content/battle-sound-effects) | [Ghi công riêng cho bộ cung và kiếm](https://tclash.com/credits) |
| T | TinyWorlds · [Different Steps](https://opengameart.org/content/different-steps-on-wood-stone-leaves-gravel-and-mud) | [Danh mục nguồn CC0](https://github.com/Mcamento8/open-game-sfx-index/blob/34bbe8b525b5ceff3804915ea745532af11f6055/SOURCES.md) |

Các tệp đầu vào lấy từ [Open Game SFX Index tại 34bbe8b](https://github.com/Mcamento8/open-game-sfx-index/tree/34bbe8b525b5ceff3804915ea745532af11f6055/audio). Đã đối chiếu tên, giấy phép và SHA-256 từng tệp với [danh mục cố định](https://github.com/Mcamento8/open-game-sfx-index/blob/34bbe8b525b5ceff3804915ea745532af11f6055/index.json) cùng [ghi chú nguồn](https://github.com/Mcamento8/open-game-sfx-index/blob/34bbe8b525b5ceff3804915ea745532af11f6055/ATTRIBUTION.md). Dùng bản lưu vì máy thực hiện không truy cập được trang gốc. Không nhập cả gói hoặc các tệp thử vào dự án.

## Chọn và xử lý

FFmpeg 9.0.2, NumPy 2.5.5 và SoundFile 0.14.0. Rút ngắn khoảng im lặng đầu âm, lọc dải trầm dưới 65 Hz và bớt âm cao, trộn lớp, vuốt hai đầu rồi xuất PCM WAV 16 bit, mono, 44.100 Hz. Mỗi ID dưới đây là tên tệp `.wav` và tên tài nguyên. Thay bản thu thì giữ ID và tệp `.meta`.

| ID | Tệp nguồn | Dài | Dùng trong game |
| --- | --- | ---: | --- |
| Jump | B `swish_2.wav` + A `inventory/cloth.wav` + gió tổng hợp | 245 ms | Vạt áo khi nhảy |
| Land | T `wood01.ogg` + `gravel.ogg` + âm trầm | 250 ms | Chạm đất nhẹ, giảm 6 dB |
| Splash | T `mud02.ogg` + A `inventory/bubble3.wav` + gió | 410 ms | Phát một lần khi vào nước |
| Sword | B `swish_2.wav` + K1 `knifeSlice.ogg`, `drawKnife1.ogg` | 290 ms | Đường kiếm ngắn |
| SwordFlame | B `swish_3.wav` + A `battle/sword-unsheathe.wav` + nhiễu lọc | 490 ms | Kiếm lửa |
| SwordWave | Cùng hai mẫu kiếm lửa, hạ cao độ và thêm âm trầm kéo dài | 580 ms | Sóng kiếm |
| Bow | B `Bow.wav` + tiếng bật dây và gió tổng hợp | 320 ms | Bắn đơn |
| BowVolley | Ba tiếng Bow khác cao độ cách lần đầu 0, 88 và 170 ms | 470 ms | Tam Tinh Tiễn |
| BowIce | Bow + gió và chuỗi âm pha lê | 600 ms | Huyền Băng Tiễn |
| Strike | A `inventory/wood-small.wav`, `metal-small1.wav` + âm trầm | 280 ms | Gây sát thương |
| Hurt | K2 `impactPunch_heavy_001.ogg` + tiếng gió lọc và ba âm hạ cao độ | 340 ms | Âm sắc ngắn, tách khỏi tiếng chạm đất khi mất máu |
| Potion | A `inventory/bubble2.wav` | 315 ms | Dùng bình HP hoặc MP |
| Loot | K1 `handleSmallLeather.ogg` + A `inventory/beads.wav`, `coin.wav` | 330 ms | Cất đồ vào túi |
| LevelUp | A `inventory/beads.wav` + chuỗi tiếng chuông tổng hợp | 960 ms | Lên cấp |
| Progress | K3 `jingles_PIZZI10.ogg` | 710 ms | Trả nhiệm vụ |
| DuelStart | K2 `impactBell_heavy_000.ogg` | 1.000 ms | Một tiếng chuông cao khi được phép đánh |
| DuelEnd | K2 `impactBell_heavy_002.ogg` + `impactBell_heavy_000.ogg` | 1.190 ms | Hai tiếng chuông trầm cách nhau 190 ms khi có kết quả, dùng chung cho thắng, thua và hòa |

Bộ 17 hiệu ứng gồm 7 bản phối lại, 6 âm mới và 4 âm giữ nguyên. Theo phép đo FFmpeg EBU R128 trên cùng cửa sổ có đệm im lặng, các hiệu ứng nằm trong khoảng −42,5 đến −34,4 LUFS, đỉnh −22,3 đến −12,0 dBTP. Đây là phép đo tệp nguồn. Chất lượng bản trộn sau Unity import cần nghe trên thiết bị đích. Xem [cách Client phát âm](../../../docs/02-technical/online-and-persistence.md#client-sound).
