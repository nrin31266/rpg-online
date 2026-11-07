# NSO — nguồn, cách ghép và giới hạn

Bộ này dùng artwork NSO để tham khảo cho Huyền Lộ. Phong cách và cách ghép đã được chủ dự án chọn từ ngày 2026-11-06; các đợt sau bổ sung outfit, quái, map và UI. [Art owner](../../../docs/03-art/art-and-visual-production.md#approved-art-direction) giữ quyết định áp dụng cho game chính; ảnh tham khảo không chứng minh đã tích hợp Unity.

Codex trích, ghép và sửa bản review bằng Python/Pillow và Aseprite CLI; chủ dự án duyệt thẩm mỹ. Không dùng AI generation trong bộ này, không thay nguồn local hoặc import vào Unity. Phiên bản công cụ và hash nguồn được ghi trong các manifest.

Artwork, font và tên gốc thuộc nguồn NSO, trạng thái **`borrowed-demo`**, quyền phân phối chưa xác minh. Không áp giấy phép Huyền Lộ hoặc ghi là art tự vẽ. Việc dùng tạm và thay dần theo [quy trình asset demo](../../../docs/00-development/tooling-and-assets.md#demo-art-policy).

## Nguồn và nơi tra dữ liệu

| Phần | Nguồn local đã đọc | Dữ liệu giữ trong repo |
| --- | --- | --- |
| Nhân vật, vũ khí, skill | `research/SRC NSOACE FIX/nsoz.sql`, `Data/Img/Small/3`; painter trong `research/NSO_Local_148_TB2.jar` | [Manifest chung](manifest.json): part, pose, action, effect, tên bay, offset, hash và timing; [pose table](tools/pose-table.json) từ `nameBK.a` |
| Quái | SQL, `Data/Img/Mob/3`, mã server và các nhánh vẽ/cập nhật trong JAR | [Manifest khảo sát quái](mobs/study/manifest.json): atlas region, ordered pieces, source/review sequences, frame overrides và trace đánh xa |
| Map | SQL, server `Data/Map`, `TileMap.loadMapFromResource`; JAR `nameDQ/nameCB/nameBS` | [Manifest map](maps/manifest.json), 177 ma trận trong [layouts](maps/layouts/), atlas, Object và ảnh nước/thác |
| UI và hiệu ứng nhỏ | JAR local, chuỗi SQL và texture PC 2.1.9 | [Manifest UI](ui/manifest.json): bằng chứng mã, glyph metrics, item bindings, fixture, hash asset và đầu ra |

JAR local ghi MIDlet **1.4.8**, màn đăng nhập còn literal **1.8.0**. Paint skill tải từ server, không nằm trong JAR; SQL local chưa được xác minh là dữ liệu Teamobi nguyên bản. PC ghi **2.1.9 / Unity 2022.3.12f1**: mới giải mã texture, chưa xác minh logic IL2CPP hoặc đối chiếu hành vi với Java. Không gộp các nguồn này thành một client đã kiểm.

Các mảnh đang dùng đã tách khỏi `research/`: **245 fragment**, **22 PNG quái** và **g99 native1** trong [assets](assets/README.md). Manifest chung sở hữu 10 PNG quái ban đầu; manifest mob study sở hữu 12 PNG bổ sung. Map và UI có kho asset riêng; một số record dùng lại ảnh có sẵn. Clone có Git LFS dùng và dựng lại được bằng các manifest đã lưu, không cần JAR/SQL; giữ nguồn local để điều tra thêm khi cần.

## Quy tắc ghép chung

Các công thức dưới đây là cách dựng **bản tham khảo**, không là luật combat hoặc physics của Huyền Lộ.

| Thành phần | Cách đặt |
| --- | --- |
| Density | Ảnh mức **3**, offset logic nhân **3 đúng một lần**; không resize riêng các mảnh mức 3 |
| Khung nhân vật | 192×192 px, gốc chân cố định |
| Part nhân vật | Top-left tại `origin + 3×(poseDX+partDX, -poseDY+partDY)` |
| VFX nguồn | Center tại `origin + 3×(effectDX+sampleDX, effectDY+sampleDY)`; giữ riêng channel **0→1→2** |
| Quái / impact | Bottom-center; atlas ghép ordered pieces tại `(dx×3, (dy−1)×3)` |
| Thứ tự lớp review | Quái → Weapon Back → Lower → Upper → Head → vũ khí action → VFX 0→1→2 → tên bay → impact |

**Thứ tự Head là chỉnh theo yêu cầu:** review đặt đầu sau Upper để mặt không bị tay che; client gốc vẽ Head trước Upper. Action đã có vũ khí trong tay thì bỏ carry trên lưng, kể cả đuôi kiếm effect 6 của Jizokuzan. Head 23 thay cả mặt. Channel 0 có ảnh gộp kiếm/VFX thì giữ pixel nguồn, không giả đã tách được chúng.

**Sửa alpha có đối chiếu:** image **222/247/248/250/301/878/1038** mức 3 đã so với crop Big atlas theo `nj_image`. Nhóm 247/248/250/301/878 có nền lỗi; 222/1038 sai alpha hoặc shape. Bản dùng trong pack lấy Small/1 khớp alpha/RGB với atlas rồi nearest ×3. `alpha_exceptions` giữ hash và atlas region; không áp các override mức 4 khác sang bộ này.

## Nhân vật và outfit

Giữ bộ trắng gốc **Upper1/Lower0**; thêm **A1 Upper7/Lower8** và **A7 Upper197/Lower198** ngày 2026-11-07. Mỗi bộ có pose, Head, hai hướng, lớp, carry và master riêng **106 frame**; Head mặc định 23, dùng được cho Kiếm và Cung. [Bảng xem từng bộ](README.md#nhân-vật) dẫn tới các sheet nhỏ và master.

Action xen kẽ ba bộ theo cấp mở trong từng class, giữ cùng outfit suốt Stand/Fly/tail/recovery. Sáu encounter dùng sáu phối chéo; combat quái lần lượt dùng ba bộ. Đây là phân công hình để review, không gán trang phục vào class hoặc cấp nhân vật.

Sáu phối áo/quần giữ nguyên raster/offset: Upper trắng + Lower A1/A7; Upper A1 + Lower trắng/A7; Upper A7 + Lower trắng/A1. `character-mix` giữ pose **0/4/7/15/18** cho mỗi phối. Không recolor, scale riêng mảnh hoặc coi sáu phối là sáu món gear gameplay mới.

**Ngoại lệ lộn người:** pose **8–11** dùng Head index 4–7 (image 1–4), gộp cả thân cam; Upper/Lower index 0 phần lớn rỗng. Bộ gốc giữ đủ bốn ảnh này. A1/A7 và phối chéo giữ requested pose ID nhưng render pose **7**, tránh lộ thân mặc bộ gốc. Muốn dùng động tác lộn với bộ mới phải tự vẽ thêm; bốn ô reuse không phải bốn raster mới. Không paint nào trong 24 mẫu dùng pose 8–11.

Chuyển động preview giữ nhóm client: idle **0/1** (pha 5/10), run **2–6**, ascent **7** cùng nhánh **8–11**, fall **12**, phản ứng **21**. GIF nối mẫu nhảy/rơi để xem hình; không tái tạo điều kiện physics. Master tách ba bộ, phối chéo, sword, bow và mobs; VFX giữ layer theo vai trò.

## Skill, Fly, tên bay và impact

Bộ chọn **24 paint đến Lv100**. Hai mẫu **64/67** được thêm theo yêu cầu, giữ đúng nhãn Lv100 của nguồn. Custom Lv120 **70/73** dùng lại Stand/Fly 64/67 nhưng khác impact đã loại. Kage **52/55** dùng chung GIF để so hai class, vẫn giữ timeline, timing và vũ khí riêng trong master. Năm nội tại không có paint riêng chỉ ghi metadata, không tạo animation giả; xem [bảng chiêu](README.md#kiếmcung-đến-cấp-100--24-mẫu-có-paint).

Có **18 Fly có nguồn**, dùng nhánh `nameBK.a()` khi `aU≠0`. Sáu paint **52/55/58/61/64/67** có Fly rỗng: ghi thiếu, không fallback sang Stand. Type 2/3 chỉ trình diễn pose/effect nguồn, không gán impact lên quái.

Fly nâng người, VFX và tên bay **72 px**. Kiếm có Bù nhìn trên bục guide trong GIF; cung bắn chéo xuống quái dưới đất. Bục không vào master; chưa thấy source tự nâng quái và không mô phỏng nhảy/va chạm. Các cảnh rồng/tên lớn đặt quái xa hơn theo đường bay và dispatch của nguồn.

| Trường hợp | Điều chỉnh / phần giữ nguyên |
| --- | --- |
| Jizokuzan Fly | Nối đuôi thiếu pose từ Stand 17–20 thành Fly 26–29, giữ 29 tới hết VFX rồi hồi rơi 12. Đây là bổ sung review |
| Hihebun Fly | Giữ opening 33 khác Stand 3, báo sai khác chưa xác minh |
| Maajizangeki Fly | Offset source 0,0 khác Stand 25,−2; review sửa thành 25,−2. VFX vẫn theo người, không đổi thành impact |
| Tâm ngắm tên bay | Review ngắm silhouette theo bảng dưới và thêm mẫu chạm tâm; nguồn ngắm `chân − j/4` |
| Impact | Giữ bottom-center ở chân, bỏ sample offset; không kéo về tâm ngắm của tên |

Offset tâm ngắm review theo pixel: Bù nhìn **0=(0,−45)**, Nấm **53=(−12,−21)**, Sói **178=(−36,−36)**, Huyền nhãn phong **134=(−9,−36)**. Nguồn ngắm Bù nhìn ở chân −21 px.

Nhịp **100 ms** để quan sát. Không có tên bay thì resolve tại `length−length/3`; có tên bay giữ homing chia nguyên và timeout 10. Client chỉ giữ một projectile chính, lần phóng mới thay cái cũ; `numEff` bị bỏ qua. Bản review bỏ đường nối random `nameCT`. Encounter không tạo số damage, Hit hoặc Death giả; ô không mục tiêu tiếp tục tên minh họa. Những thời điểm này không quyết định damage authority của game mình.

## Quái: động tác, đánh gần và đánh xa

Roster tham khảo: **0/53/178/131/134/222/203/218/141/204**. **141/204** là hai phương án hình cho cùng một Boss, không thêm encounter. [Mob study](mobs/study/README.md) sở hữu sheet/GIF từng động tác, binding và phần còn phải vẽ; không lấy số file làm số state.

| Mẫu / nhánh | Dữ liệu và chỉnh sửa review |
| --- | --- |
| Bù nhìn 0 | `nameDK.f` giữ frame 0 |
| Nấm 53 / Ong 134 | Move theo `tick%4>1 ? 0 : 1`; Ong dùng Attack 2, Hit–Death 3 theo hình và báo bất nhất mapping JAR |
| Sói 178 | Source move 0→1→2→3→4, nhưng 4 dùng cả phản ứng/chết; review/encounter/master bỏ 4 khỏi move |
| Atlas | Giữ thứ tự mảnh, gồm lửa sau/trước thân. Cleanup viền chỉ áp crop review có hash/mask, không sửa PNG atlas nguồn |
| Đại Lực Sĩ 203 | Loại pose phản ứng khỏi đuôi Attack B |
| U Minh Khuyển 204 | Tách corpse khỏi slot 8, báo thiếu slot 9; pose chỉ có FX giữ body 5 để thân không biến mất |
| Tướng giặc 218 | Pose 6/7/8 thêm mảnh đầu 10 lên thân 14 theo yêu cầu ngày 2026-11-07; `frame_overrides` giữ riêng, `frames` và atlas nguồn không đổi |

Đầu của 218 đi cùng lớp thân trong gần/xa và hai hướng; FX 17/18/19 vẫn tách tới mục tiêu. Đây là sửa bản tham khảo để đọc rõ mặt, chưa xác nhận hình client NSO gốc.

Đã trace đánh xa qua `Mob.attack → Service/MapService → nameBE → nameDK → nameBM/nameBX`. [Bảng nhánh và gap](mobs/study/README.md#ranged-mapping) phân biệt mapping NSO với binding review:

- **Bốn normal gốc:** làm động tác rồi phóng **g99**. Frame 0 là đầu vàng, 1→2→3 là dư ảnh ở vị trí cũ; tự lái theo quỹ đạo nguồn, không cho cả hai đầu đạn cùng lúc. g99 native1 có bốn slice 14×14, nearest ×2/×3 tùy con; scale Unity chưa khóa. Đầu trắng g132 và asset chỉ dùng trong bản ranged cũ đã loại.
- **Năm atlas:** giữ motion gốc, thân/tay/vũ khí/aura tại caster; đánh xa chuyển riêng các mảnh attack FX tới người bị đánh. Chín GIF combat so gần/xa và hai hướng, không giả quái đứng im bắn.

Hit pose tùy ngữ cảnh; normal Death có preview bật/nảy/văng thay fade tại chỗ. Boss còn candidate, chưa chốt cùng cơ chế normal. [Trace Hit/Death](mobs/study/README.md#source-hit-death) giữ phân biệt nguồn và đề xuất. Hit 21 / impact 50 trong mẫu đánh người chỉ phục vụ presentation, không làm emulator hoặc suy damage từ animation.

## Map: atlas, nước và phần còn thiếu

[Thư viện map](maps/README.md) có ma trận **177 ID 0–176** trong SQL/server local; JAR chứa sẵn **160 ma trận 0–159**, đã đối chiếu dữ liệu giải mã. Có **156 map mang atlas nguồn hợp lệ**, thêm **bốn ảnh khôi phục atlas từ ma trận trùng hoàn toàn**, tổng **160 ảnh**. **17 map còn thiếu atlas** chỉ giữ dữ liệu; chưa tự gán atlas.

SQL có 21 dòng `tileId=0`. Bốn đối chiếu khôi phục là **118→98/131 (atlas 2)**, **119→104/132 (3)**, **129→110/133 (1)** và **149→111 (2)**. Giữ `source_tile_id=0` và `atlas_matches`; server chỉ khởi tạo khu khi `tileId>0`, client chỉ tải atlas 1–4. Ảnh khôi phục không chứng minh map chạy được trên server.

Kho nguồn có **bốn atlas mức 3, năm ảnh nước/thác và 18 Object**, kèm layer/offset/hash. Ô dương là chỉ số 1-based trên atlas dọc 72 px; Object neo bottom-center tại `(x×24+12, y×24+27)×3`. Ảnh đặt tên `ID-ten-map.png` và giữ đủ ma trận, kể cả biến thể lặp.

Thứ tự cảnh theo `nameDQ.void_a(int)/a/c`, `nameCB.a` và `nameBS`: **behind → địa hình/lớp đỡ dưới nước → betwen → mặt nước + ô foreground → front**. Đất/đá/cột ở mặt nước tiếp tục theo ô phía trên và luật từng atlas; sóng đè lên sau. Dùng frame 0 của `wtf/twtf/wts/wts1`; không sửa ma trận hoặc PNG nguồn. Regression có chân cột thật ở Làng Chài.

Hai nghi vấn source được giữ và gắn nhãn:

- Map **26/38**: nhánh `uwt` truyền tọa độ ô như pixel. Renderer giữ literal `(column×3, row×3)`, không tự sửa thành ô 72 px; các crop recommend không dùng nhánh này.
- Atlas 4: cờ ô **78** nằm trong điều kiện chỉ nhận 76/77 nên không tới được.

[Mục lục](maps/CATALOG.md) ghi đủ ID và trạng thái. [Tổng quan](maps/overview/README.md) chia 160 ảnh vào 11 nhóm/25 trang, mỗi ID một lần; recommend gồm 24 map cho tám bối cảnh Huyền Lộ và chín mẫu nham cảnh/cấm vực/kiến trúc, không chọn mê cung. Crop và ý đồ ở manifest map.

Đã dựng toàn ma trận và placement cảnh của những map có atlas. Chưa có nền xa/parallax, animation nước, NPC/quái, collision, gameplay hoặc phần mở rộng dưới viewport; chưa xác nhận các nghi vấn trên client chạy thật. Đây là cảnh NSO để học cách ghép; **tám map Huyền Lộ chưa có bản ráp được duyệt**.

## UI, cường hóa và thời tiết

[Bộ UI](ui/README.md) có **39 PNG + 10 GIF**, dùng viewport **1920×1080** (640×360 logic ×3). Giữ nhánh mở/vẽ Java: HUD trên, năm skill ngang, cửa sổ 175/310, thẻ menu ngang và ngoại lệ thông tin trang bị dưới nhân vật. Những chiêu nội tại không được bind lên thanh đánh. Rig, camera, tiền, tiến độ và option instance là fixture; không có giao dịch/tài khoản thật.

[Manifest UI](ui/manifest.json) có **133 asset records**: 40 PNG Java, 19 texture PC mức 3, bốn texture PC native1 (hai mũi tên, hai sao), 65 Small/3 và năm tham chiếu dùng lại nhân vật/map. Giữ 65 record cũ; phần thêm chỉ phục vụ demo đang có. **92 record bằng chứng** giữ class/hash, dòng decompile, trích đoạn, glyph metrics, binding và lựa chọn nguồn.

**Viền item:** túi, rương, trang bị đang đeo và màn nâng cấp dùng chung hàm vẽ `BS`: nền → viền chạy → icon. Cấp/khóa thuộc instance; icon giống nhau không tự chia sẻ cấp. Túi/rương padding 0; trang bị padding 1 chỉ thu nền, đường chạy vẫn cạnh 26 px logic. `source-equipment-layout` giữ cả caller ô có đồ (dòng 5137–5186). Có ba GIF đồ +2 ở túi/rương/đang đeo, bảng nền khóa/viền +0…+16 và màn nâng cấp đổi chọn +2/+3. Đây là viền ô item, chưa dựng aura quanh người.

**Thông tin món:** giữ sao, khóa, cấp yêu cầu, option/kích ẩn và clip cuộn; preview tính từ instance mẫu theo `AO`. Các ca đổi đá, trần tỷ lệ và thiếu tiền theo bảng server cơ sở; option là dữ liệu minh họa. Không diễn thử tiêu đá, RNG hoặc kết quả máy chủ, không dùng thông số NSO làm luật nâng cấp Huyền Lộ.

| Điểm cần lưu ý | Cách xử lý trong pack |
| --- | --- |
| Item 39 “Giầy cấp 1 nam” trỏ icon 198 hình quyền trượng | So Small/1, Small/3 và Big4 đều cùng hình; giữ nguồn và để trống ô giày, không đoán icon khác |
| Mở thẳng Hành trang giữ M175 nhưng `aG` tính width `M−179` âm | Báo bất nhất; không dựng panel phải giả hoạt động |
| Marker đồ rơi 988 Small/3 có góc vuông | Dùng PC native1 cùng tên, path 9003, alpha đúng, nearest ×3 |
| Mũi tên nâng cấp 942 có nền vuông | Dùng PC native1 path 12960, nearest ×3, neo giữa; giữ bản nguồn cũ |
| Sao cường hóa | Dùng hai biến thể PC native1 có alpha đúng, giữ silhouette |
| “Chuyển đến” bản local | `DH → DQ → DR` tìm route nhiều bước; không chứng minh teleport và không quyết định UX Na Di Phù |

**Thời tiết:** bốn GIF đúng dispatch `DQ → CN`: lá ở map **22/33**, tuyết ở **39/43**. Cập nhật, frame, anchor và tái sinh theo nguồn; RNG dùng seed Python và camera 0, không tái tạo lịch sử random/camera Java. Snow paint đọc `AY.var_int_a` (scroll UI), update đọc `BS.var_int_h` (camera world); mẫu giữ cả hai 0 và báo khác biệt chưa kiểm runtime. GIF dùng palette cố định 256 màu; PNG giữ đủ màu.

`CH0/1` là vệt trang bị, `CH2…5` là đuôi đạn, có GIF vòng đời riêng; không gọi chúng là hiệu ứng map. Bộ UI ghi rõ phần đã có ảnh, phần mới đọc mã và mục không port vào game mình. Chưa là capture PC 2.1.9 hoặc thiết kế UI Huyền Lộ cuối cùng; yêu cầu panel PC liền bên phải theo [Art/UI](../../../docs/03-art/art-and-visual-production.md#common-ui-kit-và-các-view).

## Kiểm chứng và giới hạn áp dụng

Các lệnh ở [README — Dựng và kiểm](README.md#dựng-và-kiểm) kiểm lại bộ đang lưu; chạy builder của phần liên quan khi sửa nguồn/công thức. Builder không cần `research/`, nhưng vẫn cần Pillow/font và Aseprite CLI cho master.

| Kiểm | Bằng chứng đạt được |
| --- | --- |
| Nhân vật / combat | Ghép 30 pose ×3 outfit ×4 Head ×2 facing và mirror action; phân biệt 18 Fly có nguồn / sáu Fly trống |
| Master Aseprite | Export từng frame rồi so alpha và RGB nhìn thấy chính xác, layer, tag và duration. Bỏ RGB ở alpha 0; blend theo chia nguyên Aseprite, không tolerance |
| Mob / map | Hash/size, mapping, crop/chuỗi đã chọn, coverage đầu ra và regression các nhánh có lỗi; không coi PNG atlas là một frame |
| UI | Hash, glyph, pixel PNG, từng frame/thời lượng GIF, binding/selection/clip, cấp item theo instance và công thức trình bày; dựng lại từ mảnh đã commit |

Các kiểm này chứng minh tooling và bản tham khảo nhất quán với dữ liệu/cách sửa đã lưu. **Chưa chứng minh** hình NSO client chạy thật, Unity import/animation/physics, damage authority, giao dịch online, FPS hoặc cảm giác điều khiển. Timing, offset và số liệu mẫu không thay gameplay contract; tiến độ production theo [Roadmap](../../../docs/04-production/roadmap.md).
