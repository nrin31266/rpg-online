# Provenance và giới hạn

- Trạng thái: artwork NSO theo yêu cầu người dùng, ngày 2026-11-06; đã duyệt làm chuẩn hình/cách ghép cho game chính tại [Art owner](../../../docs/03-art/art-and-visual-production.md#approved-art-direction), chưa nghiệm thu Unity.
- Artwork/tên gốc: NSO; quyền phân phối chưa xác minh, không gán giấy phép Huyền Lộ. Codex ghép; chủ dự án duyệt thẩm mỹ.
- Không gọi AI, không vẽ lại, không sửa/import Unity. Nguồn gốc local được giữ nguyên.
- Nguồn: `research/SRC NSOACE FIX/nsoz.sql`, `Data/Img/Small/3`, `Data/Img/Mob/3`.
- Các mảnh thực dùng đã tách vào [assets](assets/README.md): 245 fragment +22 PNG quái +g99 native1 cho đầu vàng/dư ảnh đã chọn. `manifest.assets` giữ 10 ảnh quái dùng trong pack ban đầu; [mob study](mobs/study/manifest.json) giữ 12 PNG bổ sung, metadata atlas/pose/chuỗi và nguồn. Offset/pose/effect/action metadata đã chọn nằm trong manifest, không cần SQL/JAR để dựng lại; hash nguồn gốc chỉ là provenance.
- Painter: `research/NSO_Local_148_TB2.jar`, Java 1.4.8; paint tải từ server, không nằm trong JAR. SQL local chưa được xác minh là paint Teamobi nguyên bản; parity PC 2.1.9 chưa kiểm.
- `tools/pose-table.json` chắt lọc từ `nameBK.a`; manifest giữ hash nguồn, các part/effect/skill được chọn.
- Công cụ dựng: Python 3/Pillow, Aseprite CLI; phiên bản thực chạy ghi trong manifest.

## Ghép và ngoại lệ

- Mức ảnh **3**, offset logic ×3; không resize các mảnh mức 3. g99 giữ native1, bốn slice14×14: frame0 đầu vàng và1–3 dư ảnh tại vị trí cũ, nearest×2/×3 tùy normal; chưa khóa scale Unity. Đầu trắng g132 đã bỏ khỏi kho chọn. Các ảnh phụ chỉ dùng cho chín mẫu ranged cũ đã loại. Khung pose 192×192, gốc chân cố định.
- Part: top-left tại `origin + 3×(poseDX+partDX, -poseDY+partDY)`.
- Source VFX: center tại `origin + 3×(effectDX+sampleDX, effectDY+sampleDY)`; giữ riêng channel **0→1→2**.
- Body review: Weapon Back → Lower → Upper → Head theo yêu cầu để tay không che mặt; client gốc Head trước Upper. Sau body là action weapon/source VFX/projectile/impact; quái ở dưới.
- Action có vũ khí ở tay thì bỏ carry trên lưng, kể cả đuôi kiếm effect 6 của Jizokuzan; Head 23 thay cả mặt. Channel 0 có ảnh gộp kiếm/VFX, giữ nguyên pixel nguồn.
- Image **222/247/248/250/301/878/1038** mức 3 đối chiếu riêng với crop Big atlas theo `nj_image`.
  247/248/250/301/878 có nền lỗi; 222/1038 sai alpha/shape. Dùng Small/1 khớp alpha và RGB với atlas,
  phóng nearest ×3. Manifest giữ hash và atlas region; không mang các override mức 4 khác sang.
- Bộ quái đã duyệt:0/53/178/131/134/222/203/218/141/204, xem [sheet/GIF từng động tác, finding và gaps](mobs/study/README.md).141/204 là hai phương án hình cùng vai trò Boss, không thêm encounter.
- `nameDK.f`: Bù nhìn giữ0;53/134 dùng `tick%4>1 ? 0 : 1`;178 dùng bảng nguồn0→1→2→3→4 nhưng4 cũng dùng cho phản ứng/chết. Mọi review/encounter/master nay dùng0→1→2→3; không xem chuỗi này là sửa nguồn chính thức. Neo bottom-center (`nameDP.d=33`).
- Atlas mob giữ ordered pieces tại `(dx×3,(dy−1)×3)`, gồm lửa sau/trước thân; cleanup viền chỉ áp vào crop review có hash/mask bằng chứng, không đổi PNG nguồn.203 loại pose phản ứng khỏi đuôi Attack B;204 tách corpse khỏi slot8 và báo thiếu slot9. Không dựng frame fallback hoặc che giới hạn source.
- Giữ nguyên bộ trắng gốc Upper1/Lower0; bổ sung ngày2026-11-07 A1 Upper7/Lower8 và A7 Upper197/Lower198. Mỗi bộ có đủ bảng pose/head/facing/layers/carry và master riêng `character-default`/`character-A1`/`character-A7` (106 frame/bộ). Giữ Head23 mặc định, dùng được cả Kiếm/Cung. Action xen kẽ ba bộ theo cấp mở trong từng class, giữ outfit suốt Stand/Fly/tail/recovery; sáu encounter dùng sáu phối chéo, mob combat xen kẽ ba bộ theo thứ tự bảng. PNG cả ba bộ nằm trong assets, không cần research; không loại part/fragment của bộ gốc.
- Sáu phối chéo giữ nguyên raster/offset từng channel: Upper trắng + Lower A1/A7, Upper A1 + Lower trắng/A7, Upper A7 + Lower trắng/A1. Sheet `character/mix.png` xem đứng và hai action; master `character-mix` riêng giữ0/4/7/15/18 cho mỗi phối. Không recolor/scale riêng mảnh hoặc xem phối reference như gear gameplay mới.
- **Ngoại lệ outfit:** source pose8–11 dùng Head index4–7 (image1–4), là bốn ảnh lộn gộp cả thân cam; Upper/Lower index0 phần lớn rỗng. Bộ gốc giữ đầy đủ pose nguồn. A1/A7/phối chéo giữ requested pose ID nhưng render pose7 để không lộ thân mặc đồ gốc. Cần tự vẽ lộn cho từng bộ nếu muốn chuyển động đó, không coi bốn ô reuse là bốn raster mới. Không paint nào trong24 mẫu dùng8–11.
- Chuyển động player giữ nhóm client: idle0/1 (tỷ lệ pha5/10), run2–6, ascent7 với nhánh8–11 (override ở bộ bổ sung như đã nêu), fall12, phản ứng21. GIF nối mẫu nhảy/rơi để xem pose; không tái tạo điều kiện physics của nhánh.
- Fly nâng người/VFX/tên 72 px; kiếm đặt Bù nhìn trên bục guide GIF (không vào master), cung bắn chéo xuống quái dưới đất. Chưa thấy source tự nâng quái; không mô phỏng physics.
- Master tách ba bộ character + phối chéo/sword/bow/mobs và các lớp theo vai trò; cảnh rồng/tên lớn đặt quái xa hơn để khớp đường bay và dispatch nguồn. Kage chung preview vẫn giữ hai timeline gốc.
- Tên review ngắm silhouette (offset px: 0=(0,−45), 53=(−12,−21), 178=(−36,−36), 134=(−9,−36)); thêm mẫu chạm tâm. Client gốc ngắm `chân − j/4` (Bù nhìn −21 px). Impact giữ **bottom-center** ở chân, bỏ sample offset.
- 24 paint đến Lv100; 64/67 thêm theo yêu cầu, không đổi nhãn cấp. Custom120 (70/73) dùng lại Stand/Fly của64/67 nhưng khác impact: bỏ. Kage52/55 dùng chung GIF, giữ timing/weapon riêng.
- 18 Fly có nguồn, 6 rỗng (52/55/58/61/64/67) không fallback; type 2/3 chỉ preview nguồn. Đuôi giữ pose cuối; Jizokuzan Fly thiếu pose nối bằng Stand 17–20 → Fly 26–29 rồi giữ29, hồi rơi12 sau VFX. Đây là bổ sung review.

## Những gì đã kiểm và chưa chứng minh

- **Map nguồn bổ sung 2026-11-07:** [thư viện](maps/README.md) giữ 160 ảnh và ma trận của đủ 177 ID 0–176 trong SQL/server local; JAR client có sẵn 160 ma trận 0–159. [Mục lục toàn bộ](maps/CATALOG.md) có ảnh theo ID, kể cả các biến thể lặp. SQL có 21 dòng `tileId=0`: khôi phục atlas cho 118→98/131 (atlas 2), 119→104/132 (3), 129→110/133 (1), 149→111 (2) vì ma trận giải mã trùng hoàn toàn; giữ `source_tile_id=0` và `atlas_matches` để phân biệt với 156 atlas nguồn. 17 dòng còn lại chỉ giữ dữ liệu. `Map` chỉ khởi tạo khu khi `tileId>0`; client chỉ có atlas 1–4, bốn ảnh phục dựng không chứng minh map hoạt động trong server. Bốn atlas mức 3, năm ảnh nước/thác và 18 Object, cùng layer/offset và SHA-256 nằm trong [manifest riêng](maps/manifest.json); mở lại không cần `research/`. Ảnh tên `ID-ten-map.png`; [Tổng quan](maps/overview/README.md) chia đủ 160 ảnh thành 11 nhóm/25 trang, mỗi ID xuất hiện một lần. Recommend có 24 map nguồn cho tám vùng Huyền Lộ và chín mẫu bổ sung về nham cảnh/cấm vực/kiến trúc. Loại mê cung khỏi lựa chọn; giữ crop và phần nên lấy/không lấy trong manifest. Đọc ma trận theo `TileMap.loadMapFromResource`; ô dương là chỉ số 1-based trên atlas dọc 72 px. Object neo bottom-center tại `(x×24+12, y×24+27)×3`.
- **Nước và foreground:** trace `nameDQ.void_a(int)`, `a(nameGE)`, `c(nameGE)` và thứ tự paint trong `nameBS`. Dựng lại lớp đất/đá/cột ở mặt nước theo ô phía trên và luật từng atlas; dùng frame 0 của `wtf/twtf/wts/wts1`, đặt sóng và các ô foreground sau `betwen`, trước `front`. Không sửa ma trận hoặc PNG nguồn. [Regression](tools/test_map_reference.py) có chân cột thật ở Làng Chài. Source local có nhánh `uwt` dùng tọa độ ô thay pixel, xuất hiện ở map 26/38; renderer giữ tọa độ literal `(column×3, row×3)` thay vì tự sửa thành tọa độ ô 72 px, và gắn ghi chú tại hai map. Cờ ô 78 của atlas 4 nằm trong điều kiện không tới được. Các nghi vấn chưa chứng minh bằng client chạy thật; 33 crop đề xuất không dùng nhánh `uwt`.
- **Coverage map:** đủ toàn ma trận và placement cảnh của 156 map có atlas, thêm bốn ảnh khôi phục atlas từ ma trận trùng; chưa dựng nền xa/parallax, animation, NPC/quái, collision/gameplay hoặc phần mở rộng dưới viewport. 17 map thiếu atlas chỉ giữ dữ liệu. [Trang map](maps/README.md#đã-đủ-đến-đâu) phân biệt khung map với hình client đầy đủ. Đây là trích cảnh NSO để học cách ghép, chưa là bộ tám map Huyền Lộ hoặc nghiệm thu Unity. Artwork `borrowed-demo`, quyền phân phối chưa xác minh.

- Builder kiểm 30 pose ×3 outfit ×4 Head ×2 facing và mirror mọi action; 18 Fly dùng đúng nhánh `nameBK.a()` (aU≠0), sáu Fly rỗng không fallback.
- Verifier export lại mọi frame master, so alpha và mọi RGB nhìn thấy **chính xác**, layer/tags/duration.
  Bỏ RGB ở alpha=0; blend dùng phép chia nguyên của Aseprite, không tolerance (Pillow làm tròn khác ở bán trong suốt).
- Nhịp 100 ms để xem; không-tên resolve `length-length/3`; có-tên giữ homing nguyên/timeout10, đổi tâm ngắm và thêm mẫu chạm. Hihebun Fly mở33 khác Stand3: giữ và báo khác biệt chưa xác minh. Maajizangeki Fly94 có offset0,0 khác Stand25,−2: sửa review thành25,−2, vẫn là VFX theo người, không giả impact.
  Một projectile chính (lần phóng mới thay cái cũ) rồi impact; numEff bị client bỏ qua. Bỏ đường nối random `nameCT`.
- Encounter không số damage/Hit/Death giả; ô không mục tiêu tiếp tục tên minh hoạ. Mob study có Hit pose theo ngữ cảnh và normal Death bật/nảy/văng đề xuất, Boss chỉ có candidate; xem [finding nguồn](mobs/study/README.md#source-hit-death), không là gameplay. Không chứng minh Unity/FPS/network.
- Clone có LFS dùng PNG rời, sửa master và rebuild không cần research; giữ nguồn SQL/JAR local để điều tra thêm khi cần, không là dependency của bộ mẫu.

Đánh xa mob đã trace `Mob.attack → Service/MapService → nameBE → nameDK → nameBM/nameBX`; [bảng nhánh và gap](mobs/study/README.md#ranged-mapping) phân biệt mapping NSO với binding game. Chín GIF combat mới so gần/xa/hai hướng: bốn normal gốc có gesture rồi phóng đầu vàng + dư ảnh theo quỹ đạo tự lái; năm atlas dùng motion gốc, xa tách riêng các mảnh attack FX tới mục tiêu, giữ thân/tay/vũ khí/aura tại caster.204 pose chỉ có FX giữ body5 để không biến mất.141/204 vẫn là hai phương án hình của một Boss. Hit21/impact50 chỉ presentation review; không làm emulator hoặc suy damage authority từ animation.

Mẫu218 được chỉnh khả năng đọc mặt theo yêu cầu ngày2026-11-07: tư thế6/7/8 bổ sung mảnh đầu10 lên thân14. `frame_overrides` giữ phần chỉnh riêng, `frames` và atlas nguồn không đổi. Đầu thuộc lớp thân trong cả gần/xa và hai hướng; FX17/18/19 vẫn tách tới mục tiêu. Đây là chỉnh bản tham khảo, chưa xác nhận hành vi client NSO gốc.

## Giao diện bổ sung 2026-11-08

[Bộ UI](ui/README.md) hiện có 127 asset records: 38 PNG Java, 19 texture PC mức 3, một marker PC native1, 64 Small/3 và năm tham chiếu dùng lại nhân vật/map. Giữ nguyên 65 record cũ; phần thêm chỉ phục vụ các demo hiện có. [Manifest riêng](ui/manifest.json) giữ 70 record bằng chứng, glyph metrics, binding, hash và lựa chọn nguồn.

Các view dựng trên viewport 1920×1080, theo nhánh mở/vẽ Java đã đọc; không tự kéo khung/ô hoặc ép mọi màn có panel phải. Giữ HUD trên/skill ngang, khung 175/310, thẻ menu ngang và ngoại lệ thông tin trang bị. Số liệu/rig/camera mẫu được ghi riêng. Đây chưa là screenshot PC2.1.9, chưa xác minh IL2CPP/parity với JAR local (manifest1.4.8, login literal1.8.0), chưa là UI Huyền Lộ được duyệt.

Có ba điểm cần tra trước khi dùng: item39 trỏ icon198 hình quyền trượng; đường mở thẳng Hành trang giữ M175 nhưng aG tính width M−179 âm; Small/3 marker988 có góc vuông, mẫu thay bằng biến thể PC cùng tên path9003 có alpha đúng, phóng nguyên ×3. Giữ nguồn/hash, báo bất nhất thay vì tự sửa cho giống một client đã hoạt động. Chưa xác minh các lỗi này trên dịch vụ NSO chính thức.

Bốn cảnh thời tiết chọn đúng dispatch `DQ → CN`: lá map22/33, tuyết map39/43. Frame/anchor từ nguồn, vị trí/pha dùng seed; ảnh chưa là kiểm chuyển động runtime. “Chuyển đến” của bản local theo route nhiều bước, không quyết định UI Na Di Phù. Chi tiết và giới hạn ở trang bộ UI; artwork/font vẫn `borrowed-demo`.
