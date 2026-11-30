# Nguồn sân thử chiến đấu

Phạm vi ngày2026-11-30: map local để xem địa hình NSO, đủ artwork9 quái và7 NPC; reviewer là chủ dự án. Đã import, còn chờ review feel/hình. Không gọi generation, không dùng PixelLab credits.

- Quái0/53/131/134/178 dùng đúng PNG đã chọn tại [art/mods](../../../art/mods/README.md), gồm Hit hiện hành. Exporter chỉ pad trong suốt cùng anchor để đóng atlas, không vẽ lại hoặc scale raster. Hash/mapping nguồn do manifest từng bộ sở hữu.
- Quái222/203/218/141 dùng compositor và manifest [NSO study](../../references/nso/mobs/study/manifest.json). 222 tái dùng PNG đã import tại `NSOMobReference`; ba con còn lại export body/target-FX theo đúng partition đã có. Chỉ141 mang cờ Boss;203/218 là quái thường như222 theo sửa của chủ dự án.
- NPC dùng14 PNG đã chọn và root(96,164) từ [manifest NPC](../../../art/non-map/npc/idle/manifest.json), giữ nhịp500/1000ms, PPU96. Không thêm hội thoại/quest/shop.
- Địa hình tái dùng Tile assets NSO Bamboo đã import, không import bản PNG thứ hai. Bố cục mới do `BambooProbeArenaAuthoring` xếp trong Unity Editor thành Tilemap/collider/SpawnGroups có thể sửa trực tiếp; Bamboo/Majo cùng authoring/travel/tests riêng đã xóa theo yêu cầu; chỉ kiểm map mới và motorPhysics độc lập.
- Bỏng/Đóng Băng/ornament lấy bảy PNG NSO đã kiểm; Bỏng density1→3×nearest để sửa alpha theo atlasclient, băng/ornament density3 nguyên bản. Các ID và fitting do audit sở hữu. Nguồn từ`Data/Img/Small/1/` và`/3/`, giữ hash trong [manifest status](status/manifest.json). `ImportStatuses` import chọn lọc PPU96/Point và gắn vào definition dùng chung. Tia lan`nameCT` là hình vẽ bằng code của nguồn, không có PNG để lấy; demo dùng mesh pixel theo hình học nguồn. [Audit](nso-audit.md) ghi rõ phần thích nghi.

Nguồn NSO là `borrowed-demo`, chỉ trong demo đồ án phi thương mại; quyền phân phối chưa xác minh, theo [policy](../../../docs/00-development/tooling-and-assets.md#demo-art-policy). Artwork remake/NPC giữ provenance tại nguồn tương ứng, không gán tác giả mới cho output đóng atlas. Cần kiểm quyền hoặc thay phần mượn trước bản phát hành; chủ dự án phụ trách review/thay.

`export.py` và `manifest.json` sở hữu output atlas của sân này; PNG được chọn import một lần vào `Assets/GameArt/Probes/CombatArena`. Không ghi source/cache/rejects vào Assets. Kiểm lại bằng `python -B art-source/probes/combat-arena/export.py --verify` từ repo root. Import/bố trí dùng Unity6000.5.9f1, package theo manifest/lockfile của workspace; không nâng package.

Mốc timing skill game lấy từ [Combat](../../../docs/01-design/combat-and-character.md), không dùng CD rank NSO của chế độ R. Combat dùng lại atlas mảnh đã import; bỏ dummy tham khảo, gắn projectile/impact vào actual targets thật, nội suy vị trí đường tên mỗi render. Không sinh thêm hình trung gian hoặc dùng VFX quyết định damage.

Revision nhịp/lớp/địa hình theo feedback: [audit NSO](nso-audit.md). Không sinh bitmap mới; chỉ tăng NPC15% và chỉnh placement/layers. Dummy không Linh Biến; modifier dùng normalLv8+ và đúng một DEV slot trong sân.

Revision6 thu gọn map126u bằng hai atlas đã import: nhà gỗ/mái có quái, sàn ván mỏng treo bằng dây leo map30 và cầu kín hai bờ sông có trụ tham khảo map32, đáy solid và bậc đất sát bờ; [layout source](layout-source.json) giữ các ID và nguồn đối chiếu58. Tile mới chứa Sprite subasset trỏ cùng PNG tiles đã có, không nhân bản texture. [Audit](nso-audit.md#revision5--ảnh-nguồn-khóa-action-và-sân-mở-rộng) ghi chứng cứ alphaBurn, source client/server và giới hạn thích nghi.

Revision7 thay heightfield/nhà tự xếp bằng source ma trận058/tỷ lệ building, chỉnh gỗ/cửa nan và biên nối sân. [Fixture](map058.json) giữ cells/hash/standable rows; script map058.py kiểm portable layout. Import waterfall từ `art-source/references/nso/maps/assets/tiles/wtf.png` sang `Assets/GameArt/Probes/CombatArena/Map058Waterfall.png`, nguyênbyte density3; không generation. [Audit](nso-audit.md#revision7--058-nhiều-mặt-đứng-nhịp-skill-và-bay134) ghi cơ chế physics, skill channels và134.
