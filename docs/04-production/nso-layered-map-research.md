# Nghiên cứu địa hình nhiều lớp của NSO

Cách dựng này có thể gọi là **tilemap 2D nhiều lớp với mặt đứng chồng tầng** (*layered tilemap with stacked walkable surfaces*). Mỗi đoạn có tọa độ X và cao độ Y riêng. Một cột X có thể chứa mặt mái, vài thềm và đáy suối. Mô hình *heightfield* chỉ giữ một độ cao mỗi X sẽ làm mất các tuyến dưới. Trong Arena, X56,5u có ba mặt đứng ở Y2,25u, 3,75u và 6u, đều kiểm được bằng ray hướng xuống theo từng cao độ.

## Đọc map gốc

| Map | Chi tiết nên lấy làm mẫu |
| --- | --- |
| [005 Rừng Trúc Utra](../../art-source/references/nso/maps/originals/005-rung-truc-utra.png) | Lớp trúc ở nền, thềm đất riêng và hốc lệch cao độ. |
| [027 Trường Haruna](../../art-source/references/nso/maps/originals/027-truong-haruna.png) | Cụm thác, rừng, kiến trúc và viền đá chung. Tạo khoảng trống để đọc rõ phần chuyển giữa các cụm. |
| [030 Suối Akagi](../../art-source/references/nso/maps/originals/030-suoi-akagi.png) | Ván mỏng treo bằng dây nối lên phía trên. Thành phần nhìn được dưới sàn giúp đọc đường đi. |
| [032 Làng Chài](../../art-source/references/nso/maps/originals/032-lang-chai.png) | Trụ kéo từ sàn xuống nước, đường trên/dưới và các mặt cầu song song. |
| [058 Sân Sau Đền Orochi](../../art-source/references/nso/maps/originals/058-san-sau-den-orochi.png) | Mái nhà, thềm và nền nước lồng nhau theo Y. Hàng quái trong bảng map của server có cùng X156 ở Y96 và Y264. |
| [135 Rừng Majo](../../art-source/references/nso/maps/originals/135-rung-majo.png) | Ô nước có thể cần tiếp nối trụ hoặc đất phía sau. Probe cũ đã sửa bốn ô trụ qua nước bằng atlas2 tile55. |

Server `TileMap.loadMap` đọc cờ theo atlas và ô. `T_TOP` đánh dấu mặt đứng. `T_LEFT` và `T_RIGHT` đánh dấu cạnh có thể chặn. `T_SOLIDGROUND` được dùng khi xác định vật liệu tiếp nối qua ô nước. Client `nameDQ` xử lý ô nước ở hai lượt vẽ. Nếu phía trên là đất, atlas1 vẽ đệm đất tile22 trước khi phủ sóng. Atlas2 giữ thân trụ tile55 và xử lý riêng vài đầu trụ ở mép nước. Có thể đọc lại các ca này và source map 058 bằng hai công cụ trong repo. [Bộ giải mã và vẽ map](../../art-source/references/nso/tools/map_reference.py) · [Lịch sử sửa chân cột ở Majo](../../art-source/maps/majo-probe/source.md) · [Dữ liệu ô 058](../../art-source/probes/combat-arena/map058.json)

## Dựng trong Unity

1. Giữ ma trận theo hàng/cột và gốc tọa độ. Với 058, ô gốc 24px và density3 thành cell0,75u ở PPU96. Đổi Y từ hướng xuống của NSO sang hướng lên của Unity. Nhóm các span `T_TOP` liền nhau theo **từng hàng**.
2. Bố trí nền cây hoặc đất phía xa, đất đỡ dưới nước, mặt đất/nhà/cầu, nhân vật và quái, rồi lớp sóng và vật che trước. Tách bụi trúc khỏi tán cây lớn theo cụm. Vẽ mỗi cây bằng chân, thân và một tán khép kín. Dùng một hàng đá viền ở chế độ toàn cảnh để thấy biên chung của các vùng. Camera chơi chỉ hiện nền đất.
3. Gắn mặt đứng và vách theo hợp đồng vật lý. Ở vùng thử 058, mặt đứng cho nhảy từ dưới lên và đáp từ trên, trong khi cạnh đất đã đặt giữ va chạm ngang. Vách của probe dùng collider mỏng chặn cả hai hướng tại mép được chọn. NSO gốc lọc hướng theo cờ. Cầu và sàn treo có thể thả xuống theo input riêng. Hình đất phía sau thềm có thể đi qua. Dùng màu, mép cỏ và bóng để người chơi phân biệt hình nền, mặt đứng và vách.
4. Vẽ **nước nông** sáng, phủ sóng trên đất tiếp nối. Đáy là mặt đứng thật, thể tích nước chỉ làm chậm. Thiết kế sông theo rãnh nông cùng tông đất bờ. Trong Arena, hai thác 058 đổ vào rãnh nông nguồn. Rãnh dưới cầu dùng lại sóng ấy, có đáy đất thật, trụ gỗ xuống đáy và hai bờ bằng mặt cầu.
5. Ghi từng bãi bằng tầng Y và khoảng đi X. Kiểm support cả ở hai đầu bãi. Xếp quái theo cùng tuyến để nhìn ra nhóm và cho thiên hướng lan chiêu, rồi thêm nhóm phụ ở thềm khác. Chạy thử nhảy lên, đáp xuống, chạm thành, đi xuống qua mép sàn, đi dưới cầu qua điểm thử và bắn qua một thềm.

## Quy tắc ghép nước nông, thác nước và hậu cảnh

1. **Thứ tự `sortingOrder` chuẩn của các lớp địa hình, NSO Objects & nhân vật (`NsoMapMatrixBuilder`, đồng bộ với Sân Test):**
   `SkyFill` (`-240`) → `DistantBackdrop` (`-220`) → `SkyMoon` (`-195`) → `BackgroundBamboo` (`-100`, trúc nền, `T_OUTSIDE`, thác `wtf`/`twtf`) → `ObjectsBehind` (`-40`) → `VillageWoodHouse` (`-20`, dây treo `53`) → `SubmergedGround` (`-5`, đáy sông/chân thác dưới nước) → `GroundWithCliffEdges` (`0`, nền đất/vách đá/mái nhà/cầu) → `ObjectsBetween` (`15`) → `NPC` (`70`) → Quái (`80`) → Nhân vật / HitSplash (`90..180`) → `ShallowWater` (`190`, mặt sóng nước nông bán trong suốt) → `BridgeRopeForeground` (`300`) → `ObjectsFront` (`320`). Nhờ `BackgroundBamboo = -100 < Mobs = 80 < Player = 90`, quái và nhân vật luôn nổi rõ trên toàn bộ cụm cảnh trúc/cột nền sau.
2. **Hậu cảnh trên mặt nước (`DistantBackdrop` + `SkyFill`):** `SkyFill` tô kín toàn vùng trời theo từng sinh cảnh để triệt tiêu dải đen trống; sprite đồi núi nền giữ đúng tỉ lệ (`targetH = 7,5–10,5 u`, `scale <= 2,8`, neo `baseY = 0.25u`).
3. **Thác nước đổ xuống suối & lọc ô nước (`ComputeBaseTiles` + `ExtractWaterSpans`):**
   - `NsoTileFlags.ComputeBaseTiles` sinh gạch đệm nền (`SubmergedGround = -5`, gồm cả đất đệm `22/111` hoặc cỏ ngấm nước `133` phía sau ô `134` ở `#135`) cho mọi ô `WaterFlow` (`19/134/25`) và `UnderWater` (`35/34`) giống `nameDQ` của NSO.
   - `ZoneMatrixTopology.ExtractWaterSpans` xuất `WaterVolume` (`BambooProbeSurface.water = true`) cho **tất cả** ô `T_WATERFLOW` có đáy `T_TOP`/`T_SOLIDGROUND`, đồng thời `ExtractColliders` tự sinh mặt đáy `WaterBed` một chiều tại `riverBedRowFromBottom * 0.75f` nếu lớp gạch bên dưới thiếu `T_TOP` (như hai hào nước `#028`) để khi lặn (`S`) nhân vật luôn đứng gọn ở đáy hồ `1,50 u` thay vì rơi xuyên xuống bedrock `0,75 u`.
4. **8 Map Gọn Từ `.bin` NSO (`build_canonical_maps.py`, bám sát layout gốc + tinh chỉnh hợp lí):**
   - `Vân Khê Thôn` (`mock_vankhe`): **#017 Làng Sanzu** (`70×15 = 52,50 u`, Atlas 1, đổi sảnh sơn đỏ sang gỗ/cửa giấy `55/56/58/59/69/119`; NPC rải đều: `Yên Thảo` bên trái sông `7,50 u`, bộ ba `Lâm Bá / Bách Luyện / Mộc An` trải theo dãy nhà `26,50 / 32,00 / 37,50 u`, `Hạo Vũ` khu bậc thang `45,50 u`).
   - `Thanh Trúc Viện` (`mock_thanhtrucvien`): **#028 Ký túc xá Haruna** (`lật ngang nguyên vẹn 4↔5 + chèn 10 cột sân tập trúc phía Đông trước cụm đèn đá/tường cổng gốc c47..49 + đệm 1 hàng đất đáy = 60×15 = 45,00 u`, Atlas 2, **không cắt bỏ địa hình/hào nước**; `Phong Du` `17,65 u` & `Diệp Lam` `27,35 u` đứng cân đối hai bên trong sảnh nhà gỗ, `5` Bù Nhìn rải đều trên sân tập Đông `2,25 u`, Giá Binh Khí Q2 trên đỉnh dốc Tây `9,00 u`).
   - `Luận Võ Đài` (`mock_luanvodai`): **#110 Khu báo danh** (`mở rộng đối xứng 23×14 → 31×15 = 23,25 u`, Atlas 1, tường gỗ ấm & 2 hàng đá xám `26`, đấu trường trống không NPC hay bù nhìn để sẵn sàng ghép trận PvP).
   - `Sương Hoa Nguyên` (`mock_suonghoa`): **#004 Rừng đào Sakura** (`120×12 → đệm 3 hàng đất đáy thành 120×15 = 90,00 u`, Atlas 1, 25 quái rải đều đủ các tầng cao thấp/cầu/thềm thác + ao nước lướt/lặn).
   - `Trúc Ảnh Lâm` (`mock_trucanhlam`): **#135 Rừng Majo** (`110×15 = 82,50 u`, Atlas 2, giữ cụm cây tự nhiên Tây/Giữa + thay các thân khổng lồ bằng bụi trúc dày Atlas 2, 24 quái rải đều cả tuyến dưới, cầu `3,00 u` và tán cây cao `4,50..7,50 u`).
   - `Bạch Vân Nhai` (`mock_bachvannhai`): **#059 Mũi Hone** (`60×14 → đệm 1 hàng đáy thành 60×15 = 45,00 u`, Atlas 2, cổng ra Đông dời lên cửa đá tầng trên `6,00 u`, 25 quái rải đều ở thung lũng, các thềm vách và đủ cả 3 sàn treo dây `5,25 u` / `9,00 u`).
   - `Xích Nham Cốc` (`mock_xichnhamcoc`): **#096 Hang kỳ đà** (`51×15 = 38,25 u`, Atlas 3 Volcanic/Lava không tuyết, 22 quái phân bổ đều sạch dung nham/chông `T_DIE`).
   - `Cổ Ấn Cấm Địa` (`mock_coancamdia`): **#097 Thiên Vương Động** (`30×30 → chèn thêm 1 hàng bedrock #111 ở đáy thành 30×31 = 22,50 u × 23,25 u`, Atlas 3 Volcanic/Lava không tuyết, đẩy toàn bộ hồ dung nham đáy lên hàng `rb=1` (`0,75..1,50 u`) để hiển thị trọn vẹn trong `CameraBounds`, 28 Đao Vệ rải khắp các tầng xuống + 1 Boss Huyền Nham Cự Thú ở cầu đá `2,25 u`).

## Quy chuẩn 4 Bộ Atlas Chống Rách Đường Viền (`tiles_padded.png`) & Tile Palette NSO (Atlas 3 Chỉ Dùng Lava/Hang — Không Tuyết)

1. **4 Bộ Atlas Padded (`tiles_padded.png`, 16 cột × `76×76 px` có viền lặp 2 px + 4 Tile Palettes qua `Huyen Lo/Probes/Build NSO Tile Palettes`):**
   - Sinh tự động bởi `BambooProbeArenaAuthoring.EnsurePaddedAtlas` từ `1..4.png` (`Point`, `Clamp`, `Uncompressed`, no mipmaps) kèm micro-overlap `Tile.transform` (`scale 1.0035, offsetY -0.0012`) giúp triệt tiêu hoàn toàn vệt hở sub-pixel khi camera di chuyển trên cả 4 atlas (`Atlas 1 Bamboo = 123 tile`, `Atlas 2 Majo = 144 tile`, `Atlas 3 Volcano không tuyết = 42 tile`, `Atlas 4 Ruins = 106 tile`).
   - Lưu ý điều hướng nhiệm vụ (`QuestSession.TryResolveQuestTarget`): mũi tên hướng dẫn chỉ trỏ tới NPC đang hiện diện trong **cùng map**, không trỏ xuyên map hay trỏ lên đầu quái/cổng sang khu vực khác.
2. **Camera Confiner & Cắt viền Sentinel (`NsoMapMatrixBuilder` + `ArenaMockZoneManager` + `BambooProbeCamera`):**
   - Cắt khung `CameraBounds` vào trong khung sentinel 1 ô của NSO (`[0,75 .. (w - 1) × 0,75]`, chiều cao `>= 9,75 u` khớp khung nhìn camera `9,00 u` ở `orthographicSize = 4,50` cho 8 map Mock; Sân Test giữ `5,625`), ẩn gạch sentinel (`61/127/111`) ở các cạnh có cổng mở, và bật `CinemachineConfiner2D.OversizeWindow.Enabled = true` để các map hẹp như `#110` hay `#097` căn giữa sạch không hở viền đen.
   - `ArenaMockZoneManager` gán đúng `OrthographicSize`, đồng bộ `Physics2D.SyncTransforms()` trước `confiner.InvalidateBoundingShapeCache()` cả trong `Awake()` lẫn `SwitchZone()`, đồng thời gọi `BambooProbeCamera.SnapAfterTeleport(...)` để khử giật/lệch khung camera khi chuyển map.
3. **Collider bám chuẩn `TileMap.java` NSO (`ZoneMatrixTopology.ExtractColliders`):**
   - Luôn sinh `SolidBedrock` (`y = -0,50..0,75 u`) xuyên suốt đáy map tránh rơi lọt, và khớp vách biên (`BoundaryWall_West/East`) đúng mép cắt `[0,75 .. (w - 1) × 0,75]`.
   - Sinh `WallLeft`/`WallRight` theo đúng cờ `T_LEFT`/`T_RIGHT` của từng atlas tại các mặt vách hở (lọc bằng `IsSolidBlockingTile` — `SolidGround | Bottom` — để các ô trần/đá `111` hoặc `127`/`61` liền nhau không đẻ vách giả ở giữa); sinh `Ceiling` cứng theo cờ `T_BOTTOM` cho mặt dưới nhô ra của trần hang `#096`/`#097`; đồng thời không sinh `OneWayTop` chèn bên trong thân cột `111` bị che bởi `T_BOTTOM` ngay phía trên.
   - Khi bật game, `ArenaMockZoneManager` khởi chạy mặc định vào `Vân Khê Thôn` (ẩn overlay debug, dùng hồi chiêu chính thức `0,70 s / 0,60 s / 0,60 s / 0,90 s`). Các `EdgeExit` đặt sát viền (`<= 0,42 u` trước mép màn hình) bám đúng cao độ địa hình NSO (`1,50 u / 2,25 u / 3,00 u / 3,75 u / 7,50 u / 18,75 u`).
3. **Quy tắc vật lý đa tầng cho Quái & Đồ rơi:**
   - Quái đi bộ (`MoveMob`) bỏ qua collider `PlatformEffector2D` khi dò tường ngang để không bị mép tầng `T_TOP` phía trên chặn kẹt dưới chân.
   - Đồ rơi (`GroundLootSession.TryFindGroundY`) ưu tiên mặt đất gần nhất ở `y <= referenceY + 0,25 u`, cấm nhảy vọt lên tầng trên khi quái chết ở tầng dưới.

Các lựa chọn trên mô tả vùng so sánh 058 trong Arena và chuẩn dựng 8 map nguyên bản NSO trong Unity. Terrain production và tiêu chí đọc hình có tài liệu riêng. [Gameplay Runtime](../02-technical/gameplay-runtime.md#runtime) · [Terrain và biến thể tile](../03-art/art-and-visual-production.md#terrain-readability-và-tile-variants) · [Mẫu gameplay chuẩn](gameplay-template.md)
