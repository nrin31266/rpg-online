# Âm thanh demo Huyền Lộ

Bộ `borrowed-demo` đã chỉnh sửa và nhập vào [HuyenLoSfx](../../../apps/game-unity/Assets/GameArt/Audio/Resources/HuyenLoSfx/). Codex chọn và xử lý ngày 18/12/2026. Chủ dự án duyệt lại độ lớn khi nghe trên loa và tai nghe. Giữ hiệu ứng ngắn của nhân vật mình điều khiển và tiếng báo trận đấu. Không lặp tiếng bước chân hoặc phát âm đánh của người đứng xem.

## Hai đoạn nhạc vùng an toàn

[Birdsong morning 01](https://commons.wikimedia.org/wiki/File:Birdsong_morning_01.ogg) của Martin Thurnherr (Matutinho), thu ngày 15/05/2022. Bản gốc và hai bản phối **VanKhe.ogg** và **ThanhTruc.ogg** dùng giấy phép [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). [Thông tin ghi công](../../../apps/game-unity/Assets/StreamingAssets/HuyenLo-audio.txt) đi kèm game. Các hiệu ứng CC0 được liệt kê riêng bên dưới.

Dùng Python 3 và FFmpeg chạy `python3 art-source/audio/demo/ambience.py "Birdsong morning 01.ogg" /tmp/hl-audio`. [Mã phối](ambience.py) kiểm tra SHA-256, lấy hai đoạn từ giây 8 và 274, lọc tiếng trầm và cao gắt, ghép vòng bằng hai giây chồng âm và thêm hai giai điệu ngũ cung tự soạn. Mỗi đoạn dài 48 giây, mono 32 kHz. Độ lớn tích hợp trước khi qua Unity lần lượt là −43,6 và −44,2 LUFS. Chỉ phát nền ở Vân Khê Thôn và Thanh Trúc Viện. Nhạc tắt dần khi rời hai vùng này.

## Tác giả và nguồn

Các bộ dưới đây được ghi nhận theo [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). Cảm ơn Kenney Vleugels, artisticdude và Ogrebane. Có thể dùng dòng ghi công này trong báo cáo hoặc màn hình giới thiệu demo.

| Mã | Tác giả và trang gốc | Bằng chứng đối chiếu |
| --- | --- | --- |
| K1 | Kenney Vleugels · [RPG Audio](https://kenney.nl/assets/rpg-audio) | [Bản lưu giấy phép](https://github.com/euuuuuuan/moonshard-warden-public/blob/897d26af64aab4003b057b3910a7118279b927d8/LICENSES/Kenney-RPG-Audio-1.0-LICENSE.txt) |
| K2 | Kenney Vleugels · [Impact Sounds](https://kenney.nl/assets/impact-sounds) | [Bản lưu giấy phép](https://github.com/euuuuuuan/moonshard-warden-public/blob/897d26af64aab4003b057b3910a7118279b927d8/LICENSES/Kenney-Impact-Sounds-1.0-LICENSE.txt) |
| K3 | Kenney Vleugels · [Music Jingles](https://kenney.nl/assets/music-jingles) | [Bản lưu giấy phép](https://github.com/euuuuuuan/moonshard-warden-public/blob/897d26af64aab4003b057b3910a7118279b927d8/LICENSES/Kenney-Music-Jingles-1.0-LICENSE.txt) |
| A | artisticdude · [RPG Sound Pack](https://opengameart.org/content/rpg-sound-pack) | [Nguồn và mã băm của gói gốc](https://github.com/blackopsrepl/grim-delver/blob/78ab95372bb9cdae2fda9ed56e92c6cfc0270420/ASSETS.md) |
| B | Ogrebane · [Battle Sound Effects](https://opengameart.org/content/battle-sound-effects) | [Ghi công riêng cho bộ cung và kiếm](https://tclash.com/credits) |

Các tệp đầu vào lấy từ [Open Game SFX Index tại 34bbe8b](https://github.com/Mcamento8/open-game-sfx-index/tree/34bbe8b525b5ceff3804915ea745532af11f6055/audio). Đã đối chiếu tên, giấy phép và SHA-256 từng tệp với [danh mục cố định](https://github.com/Mcamento8/open-game-sfx-index/blob/34bbe8b525b5ceff3804915ea745532af11f6055/index.json) cùng [ghi chú nguồn](https://github.com/Mcamento8/open-game-sfx-index/blob/34bbe8b525b5ceff3804915ea745532af11f6055/ATTRIBUTION.md). Dùng bản lưu vì máy thực hiện không truy cập được trang gốc. Không nhập cả gói hoặc các tệp thử vào dự án.

## Chọn và xử lý

FFmpeg 9.0.2, NumPy 2.5.5 và SoundFile 0.14.0. Rút ngắn khoảng im lặng đầu âm, lọc dải trầm dưới 65 Hz và bớt âm cao, trộn lớp, vuốt hai đầu rồi xuất PCM WAV 16 bit, mono, 44.100 Hz. Mỗi ID dưới đây là tên tệp `.wav` và tên tài nguyên. Thay bản thu thì giữ ID và tệp `.meta`.

| ID | Tệp nguồn | Dài | Dùng trong game |
| --- | --- | ---: | --- |
| Jump | K1 `cloth2.ogg` + A `battle/swing2.wav` | 200 ms | Vạt áo lướt nhanh khi rời đất và nhảy lần hai |
| Land | K2 `footstep_concrete_002.ogg` + `impactSoft_medium_002.ogg` | 123 ms | Chạm đất nhẹ, phân biệt với tiếng trúng đòn |
| Sword | B `swish_4.wav` + A `battle/sword-unsheathe2.wav` | 245 ms | Tiếng xé gió pha kim loại khi vung kiếm |
| Bow | B `Bow.wav` | 260 ms | Dây cung bật ở thời điểm ra chiêu |
| Strike | K2 `impactPunch_medium_001.ogg` + `impactMetal_medium_003.ogg` | 180 ms | Đòn của mình gây sát thương |
| Hurt | K2 `impactPunch_heavy_001.ogg` | 264 ms | Âm trầm hơn khi mình mất máu |
| Potion | A `inventory/bubble2.wav` | 315 ms | Dùng bình HP hoặc MP |
| Loot | K1 `handleCoins2.ogg` | 280 ms | Nhặt vật phẩm, giảm bớt tiếng chói |
| Progress | K3 `jingles_PIZZI10.ogg` | 710 ms | Chuỗi nốt đi lên khi trả nhiệm vụ hoặc lên cấp |
| DuelStart | K2 `impactBell_heavy_000.ogg` | 1.000 ms | Một tiếng chuông cao khi được phép đánh |
| DuelEnd | K2 `impactBell_heavy_002.ogg` + `impactBell_heavy_000.ogg` | 1.190 ms | Hai tiếng chuông trầm cách nhau 190 ms khi có kết quả, dùng chung cho thắng, thua và hòa |

Đã nghe lại 11 hiệu ứng và cân mức của 9 tệp, giảm tiếng báo tiến độ và giữ tiếng nhảy, tiếp đất nhẹ hơn đòn đánh. Theo phép đo FFmpeg EBU R128 trên cùng cửa sổ có đệm im lặng, các hiệu ứng nằm trong khoảng −37,2 đến −34,4 LUFS, đỉnh −22 đến −12,5 dBTP. Đây là phép đo tệp nguồn. Chất lượng bản trộn sau Unity import cần nghe trên thiết bị đích. Xem [cách Client phát âm](../../../docs/02-technical/online-and-persistence.md#client-sound).
