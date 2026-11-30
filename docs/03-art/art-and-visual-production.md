# Huyền Lộ — Mỹ thuật và sản xuất hình ảnh

Các số gắn BASELINE/TUNABLE là mốc thử, cần kiểm và hiệu chỉnh khi chơi thật.

<a id="visual-perspective"></a>

**Góc nhìn đã chốt:** 2D nhìn ngang trực giao. Nhân vật đi trái/phải, nhảy và rơi; không di chuyển theo chiều sâu. Công trình được nhìn từ mặt bên, các mặt đứng được phải ngang và liền khối. Mái, cành cây và núi nền có thể chéo, nhưng mặt va chạm không chéo.

Chiều sâu đến từ mép sáng, mặt đứng tối, bóng tiếp xúc, hình khối và lớp trước/sau; có thể dùng nền dịch chuyển khác tốc độ (parallax). Không dùng góc isometric, mặt đất xiên hoặc camera nghiêng. [Hai hướng nhìn của nhân vật](#player-facing) được thử riêng, không đổi góc camera hoặc bộ tư thế quái.

**APPROVED — bản sắc:** [kiếm hiệp và tiên hiệp là hai trụ ngang hàng](../01-design/game-design.md#vision), trên nền cổ phong Á Đông và cảm hứng cảnh quan/văn hóa Việt Nam. Trang phục, vũ khí, võ đường và cổ đạo thể hiện võ học; linh văn, pháp ấn, linh thú, sơn môn và phế tích Mạch Ấn thể hiện thế giới tu luyện. Cả hai phải hiện diện trong silhouette, vật liệu, cảnh quan và VFX, không chỉ thêm vài hạt sáng trang trí.

Giữ ba environment families cùng map/lore hiện hành; triển khai bản sắc này bằng kit và nội dung đã có.

<a id="approved-art-direction"></a>

## Chuẩn art đã chốt — 2026-11-06

**Cập nhật player 2026-11-30:** [H06 mặc định, H01/H04](../../art/characters/player/source.md); H05 chuyển lưu trữ. Ba biểu cảm H06 dùng neo riêng, hai Idle chốt top-left(52,38)/(52,39) trên bốn bộ; cùng pha cổ+1Y. Đã đồng bộ sân thử Unity6000.5.9f1, kiểm neo render/Console; chưa nghiệm thu production hoặc mix Upper/Lower. Các mốc ngày cũ bên dưới là lịch sử của roster trước thay đổi này. [Icon inventory](../../art/non-map/items/README.md) đã chuẩn79 PNG ô256×256, hình tối đa224px; chưa tích hợp UI.

**APPROVED cho game chính:** dùng [bộ mức 3 đã duyệt](../../art-source/references/nso/README.md) làm chuẩn hình và cách ghép, chuyển sang Unity bằng raster theo pose + offset. Player đầu lớn/thân gọn, mặt đọc rõ, tóc/áo/vũ khí có silhouette sắc, viền tối và các mảng sáng/tối gọn như [bộ Võ Phục đã căn](../../art/characters/player/vo-phuc/README.md). Head23 NSO là mốc tham khảo lịch sử; bộ dùng tiếp có H06/H01/H04.

Giữ chất pixel có chi tiết của mức 3 và hình vẽ theo từng tư thế. Vẽ lại mặt/tóc/trang phục, hoa văn và palette theo bản sắc Huyền Lộ trên cùng template; mục tiêu là nét riêng nhất quán với mẫu, không tự nhận artwork NSO là tranh tự vẽ.

**Võ Phục chốt — 2026-11-11:** [bộ hiện hành](../../art/characters/player/vo-phuc/README.md) revision8 giữ26 pose × H01/H04/H05, atlas thân/tay/vũ khí, sheet/GIF và hướng dẫn căn cho các bộ sau. Thay cả hai Idle bằng v5; [Idle của bốn bộ](../../art/characters/player/comparison/four-outfits-idle.gif) dùng chung pha/translation, chân đứng yên, đầu/kiếm/cung theo cổ1 px. Chín đầu và thân dùng chung palette/alpha/viền ở mật độ3, không tự pixelate ảnh về1/3. Crop/mask giữ đủ tay vượt ô và correction đầu/grip riêng theo pose. Đã có kiểm local, chưa nghiệm thu Unity hoặc phối Upper/Lower.

**Ba bộ giáp ráp đủ — 2026-11-10:** [Hắc Giáp](../../art/characters/player/hac-giap/README.md), [Xích Diệm](../../art/characters/player/xich-diem/README.md), [Kim Long](../../art/characters/player/kim-long/README.md) mỗi bộ26 pose × H01/H04/H05; crop/neo đầu/tay/đế/mask đo riêng, cùng scale114/229 và canvas192. Giữ nguyên pixel/màu/anchor đầu hiện hành, palette đầu+thân mỗi bộ≤256 màu, chân Idle cố định và attachment theo cổ1 px. [Overview và Idle hiện hành](../../art/characters/README.md) liên kết atlas/sheet/GIF/số đo; fixture tám Idle cũ đã dọn, atlas từng bộ là output hiện hành. **Chốt dùng kiếm/cung NSO đã chỉnh khe cầm của Võ Phục, không tiếp tục vẽ vũ khí mới**; VFX nguồn giữ nguyên. Đây là kiểm local, chưa nghiệm thu Unity hoặc phối Upper/Lower.

**Sửa nối cổ Idle — 2026-11-11:** hạ đầu2 px đồng đều P00/P01 cả bốn bộ, cùng đầu có cùng XY/chiều cao. Giữ nguyên thân/chân v5 và pha thở+1Y; kiểm lỗ alpha dưới cằm để bắt khe nhỏ mà phép đếm contact bỏ sót. Võ Phục revision7, ba bộ giáp revision2.

**Giữ màu và dọn nguồn — 2026-11-11:** nguồn/script chung ở `art/characters/player/source/`, số đo riêng ở từng `<set>/source/`. Giữ tám PNG gốc outfit/Idle và bốn master dùng tiếp; bỏ vũ khí mới bị loại cùng preview/brief trùng. Palette giáp giữ nguyên93 màu đầu và tối đa8 màu ngọc/mắt xanh nhỏ để sắc vàng không nuốt mất; GIF giữ nhóm màu này trước khi thu mẫu palette.

**Căn chạy bốn bộ — 2026-11-11:** ba bộ giáp revision4; Xích Diệm thay năm pose chạy bằng sheet đỏ mới, Kim Long thay P06 bằng ảnh vàng mới. Đối chiếu đế với pha NSO và đo/căn đầu riêng từng bộ, không scale/xoay đầu hoặc sửa pixel giày. [Số đo](../../art/characters/player/comparison/run-measurements.json), [sheet](../../art/characters/player/comparison/four-outfits-running.png) và [GIF kiếm/cung](../../art/characters/player/comparison/four-outfits-running.gif) giữ bằng chứng local; Võ Phục giữ artwork đã duyệt. [Folder so sánh](../../art/characters/player/comparison/README.md) gom đủ26 pose của ba đầu và GIF cả bốn bộ cùng clock. Lần rà này khép khe cằm/cổ bằng correction XY riêng và bỏ cộng trùng nhấc hông của kiếm đeo khi chạy; đầu/thân/giày không vẽ lại. Chạy80 ms/pose theo default source NSO, các nhịp review khác ghi rõ trong folder so sánh; chưa thay cadence runtime của game.

**Nguồn và cleanup:** [nguồn/script chung](../../art/characters/player/source/README.md) giữ master mới nguyên byte. Toàn bộ nguồn nhân vật đã gộp vào [art/characters](../../art/characters/README.md), cạnh output; v1 và master thân/brief thử cũ đã dọn. Thư mục character NSO cùng các master vẫn giữ nguyên để tham khảo. Nguồn mảnh/timeline NSO còn dùng cho combat được giữ riêng với provenance, không là player asset hiện hành. Bảng feedback và kiểm chứng của bộ sở hữu chi tiết fitting; không copy offset cũ vào mọi outfit.

**Player — concept duyệt 2026-11-09:** concept toàn thân H01–H06 từng chốt tỷ lệ minh họa đầu/thân và bộ võ phục xanh chàm có viền/hoa văn; ảnh lịch sử đã được người dùng dọn. [Sheet 18 đầu duyệt sau đó](../../art/characters/head-references/approved-head-designs-level3-source.png) giữ thiết kế nguồn sáu kiểu H01–H06; roster dùng tiếp đã rút còn H01/H04/H05 theo roster hiện hành phía dưới. Nguồn chốt màu tóc đen than, mặt/phụ kiện và ba hình Idle / Action / Hit Reaction; thay màu tóc nâu đen trong sheet toàn thân. Hit Reaction có mắt trắng phóng đại, bóng tối lạnh trên mặt và tóc bật dựng theo tinh thần NSO. NSO tiếp tục làm tham chiếu chất pixel, góc pose và cách ghép. Các sheet là concept AI được người dùng duyệt, chưa là sprite production hoặc nghiệm thu chiều cao/anchor/animation trong Unity; [nguồn và phạm vi](../../art/characters/player/source.md).

**Bộ đầu pixel mức 3 — revision10, 2026-11-10:** giữ **H01/H04/H05**, chín PNG Idle/Action/Hit; [sheet hiện hành](../../art/characters/player/active-heads-sheet.png) và [metadata/nguồn](../../art/characters/player/source.md). H03/H06 bỏ, H02 tạm ngừng; không renumber IDs. Native revision9 ban đầu thu52% từ sheet thiết kế đã duyệt, revision10 giữ alpha/kích thước/neo và chuẩn lại màu/viền cùng thân/Idle, một palette≤256 màu, không dithering. Nguồn native revision9 được giữ riêng để export ổn định. X/Y đầu đo riêng từng pose, không áp offset NSO chung lên mọi body. Kiếm/cung và đòn cơ bản NSO đã chốt cho đợt art/demo hiện hành, chưa nghiệm thu Unity/gameplay.

- **Player/trang bị:** mẫu trắng/A1/A7 và sáu phối NSO giữ nguyên trong [bộ character tham khảo](../../art-source/references/nso/README.md#nhân-vật) và các GIF combat. Bộ [Võ Phục](../../art/characters/player/vo-phuc/README.md) là mốc authoring hiện hành; ngoại lệ raster lộn8–11 theo [SOURCE](../../art-source/references/nso/SOURCE.md).
- **Ráp player:** dùng guide/atlas trong bộ Võ Phục, đầu thay cả mặt theo biểu cảm, một vũ khí Back hoặc Hand; có mảnh tay trước đầu khi pose cần. Dáng Kiếm/Cung có tay và hình vũ khí theo pose, không chỉ xoay cây trên thân Idle. Thử full-body này không tự thay contract Armor/Pants.
- **Mảnh nguồn để dùng/sửa:** [assets đã tách](../../art-source/references/nso/assets/README.md) có đủ PNG nhân vật/vũ khí/VFX/quái thực dùng, mapping/offset/chuỗi frame trong manifest. Clone có LFS không cần thư mục `research/` để ghép hoặc dựng lại; chỉ import các PNG được chọn vào Unity theo pipeline.
- **Quái:** [bộ quái đã duyệt](../../art-source/references/nso/mobs/study/README.md) làm chuẩn silhouette và động tác cho roster Huyền Lộ; ưu tiên dáng có lực, bớt cute. Vẽ roster theo [World](../01-design/world-and-content.md), không nhập monster IDs/tên/chỉ số NSO thành catalog game mình.
- **Combat:** [mẫu Kiếm/Cung, mỗi class hai trang](../../art-source/references/nso/README.md#kiếmcung-đến-cấp-100--24-mẫu-có-paint) chốt chất nét, độ chi tiết, nhịp chuẩn bị–phát–trúng–tan và cách tách lớp. Chỉ triển khai sáu skill của Huyền Lộ theo [binding](#six-skill-visual); không mang 24 skill/cấp mở, nhịp 100 ms hay geometry preview sang luật game.
- **Ưu tiên thời gian đồ án:** tự vẽ player/default outfit, trang bị nhìn thấy và quái/địa hình của slice trước; giữ pose, grip, cue phát/trúng và telegraph. Khi thiếu thời gian, cho phép mượn tạm artwork/VFX phù hợp để demo đồ án phi thương mại, ghi `borrowed-demo`, nguồn và phần cần thay theo [pipeline](../00-development/tooling-and-assets.md#demo-art-policy). Giảm biến thể trang trí trước; không bắt vẽ đủ catalog hay đủ mọi hình tham khảo để được demo.

Đây là phê duyệt hướng art và cách sản xuất, chưa là nghiệm thu Unity hoặc xác minh quyền phân phối của asset mượn. [SOURCE](../../art-source/references/nso/SOURCE.md) giữ provenance và sai lệch source local; nguồn NSO không phải dependency runtime/build. Trước phát hành công khai hoặc thương mại, thay phần mượn hoặc kiểm quyền đúng phạm vi đó.

**Phạm vi:** Phong cách, tư thế và ghép nhân vật, vũ khí/VFX/quái, cảnh quan, giao diện, chuẩn nhập Unity và khối lượng sản xuất.

**Đọc nhanh:** [chuẩn hình](#approved-art-direction) · [nhân vật](#master-pose) · [sáu kỹ năng](#six-skill-visual) · [quái](#mob-visual) · [map](#map-editor-workflow) · [nhập Unity](#art-integration) · [mẫu đầu](#first-art-probe).

Artist bắt đầu từ chuẩn hình rồi chọn đúng nhóm đang làm; phần kỹ thuật dùng khi xuất/import và kiểm trong Unity.

Luật liên quan tra ở [mục lục tài liệu](../README.md); kết quả kiểm ở [Kiểm thử và cân bằng](../04-production/playtest-and-balance.md), kế hoạch ở [Kế hoạch triển khai](../04-production/roadmap.md).

**Hướng UX đề xuất — PROPOSAL:** hợp nhất các view RPG trong một giao diện chung mở bằng một action menu; cấu trúc giao diện/phím I/C/Q còn OPEN. Inventory, Equipment, Attributes, Derived Stats/Thông số, Skills và Quest vẫn đủ chức năng. Menu action, Navigate/Confirm/Back tách khỏi gameplay, không cần key riêng cho từng view.

**View inventory/NPC:** NPC hiện hội thoại ngắn và marker `!` khi Available, `?` khi Ready; chọn chức năng rồi mở submenu riêng (mua, bán, gửi/lấy rương), không trải mọi item/action trên một menu NPC. Hành trang 60 ô dùng lưới icon + stack count, một bảng chi tiết cho ô đang chọn; Confirm mở thao tác của đúng instance. Trang bị nằm ở view Nhân vật với hình người và tám slot quanh hình, tách khỏi bag grid.

Navigate/Tab navigation, mouse click, Confirm và Esc/back dùng cùng commands; không bắt click. Chi tiết bố cục ở [Art — map/UI blockout](#icons-ui).

HUD: HP / MP / EXP / level, skill CD, Food / Potion, quest, Boss timer. Trong PvP hiện cược/pot, đồng hồ 120 s và số lần dùng HP/MP Potion còn lại (ban đầu 3/3). Bảng skill hiện ba active tích lũy, selected/locked/CD/MP riêng và hai nội tại/class: icon, tooltip, level/điều kiện khóa, auto-open Lv 5/Lv 13; không thêm hotkey nội tại. Bag-full rõ; tooltip enhance trước / sau.

MapExit arrow + tên vùng đích, NPC marker cơ bản P0; SpecialGate có cue riêng.

Quest navigation arrow xuyên map vẫn P1. Route automation không chứng minh inventory/shop/quest dễ dùng; cần manual usability review ở tốc độ thường, xem Art/Roadmap.

<a id="art-open-decisions"></a>

<a id="sổ-quyết-định-art-và-các-dependency--alias-a01a17"></a>

## Các quyết định mỹ thuật và phần còn cần kiểm

Các quyết định visual dưới đây do Art sở hữu; quyết định gameplay/online/runtime đã chuyển về domain tương ứng theo [Open Decision Index](../README.md#open-decision-index). Axx gắn vào gate sẵn có dưới đây; không tạo một hệ luật cạnh tranh với BAL/ART/PHY/TECH.

P01–P15 là **ca thử** trong [Kiểm thử và cân bằng](../04-production/playtest-and-balance.md#art-validation), không decision ID hay phase roadmap. Toàn bộ ca gameplay/art vẫn CHƯA CHẠY.

| ID / gate | Quyết định hiện hành | Phần còn cần kiểm |
| --- | --- | --- |
| A01 / ART-01 | Tám state/26 Logical Timeline Samples giữ LOCKED; 30 pose tham khảo là thư viện hình, không 30 mốc gameplay | Sample→PoseKey→raster/offset/reuse và công thật tại P01/P03/P15 |
| A02 / ART-01 | APPROVED raster modular theo pose + offset, vũ khí có hình theo góc/draw; [chuẩn art](#approved-art-direction) | Grip/Back, mirror, Render Slices, schema adapter và import Unity tại P01–P03; không mở lại cuộc chọn skeletal/hybrid |
| A04 / ART-01 / CC-01 | APPROVED chất hình theo mẫu, cast/main/impact/status tách vai trò; sáu skill bindings giữ nguyên | Concept từng chiêu, motif Mạch Ấn/linh ảnh và số raster tại P03/P04/P14; không thêm entity/hitbox |
| A08 / ART-01 / PHY-01 / LOOT-01 | Corpse tách terminal/respawn; player shadow chung | Ground hold/fade, Ong rơi visual hoặc tan, hình shadow và reachable loot theo server tại P01/P06/P09 |
| A09 / ART-01 / PHY-01 | Solid/one-way/prop phải đọc khác nhau; kit theo room, một độ phân giải nguồn | Cell/module/variant thực tại P08/P09/P15; không ép đủ bảng estimate cho mọi family |
| A12 / ART-01 / PHY-01 | Mức 3 và [canvas/PPU](#art-integration) đã chốt; camera side-view | Reference resolution/zoom/UI scale/snapping và font/icon readability tại P01/P08/P11/P14 |
| A16 / BOSS-02 / CC-01 / ART-01 | Giữ Boss/telegraph/Cuồng theo design; art prototype DEFERRED | Canvas/pose/roar và readability tại P14/P15 |
| A17 / ART-01 / SCOPE-01 / TECH-01 | Tự vẽ trong thời gian đồ án; asset mượn demo có provenance và danh sách thay | Manifest raster mới/reuse/borrowed, giờ author/import/QA thực tại P15; không chốt tổng bằng phép nhân giả định |

Phê duyệt phong cách/cách ghép không thay progression, controls, authority hoặc gate runtime. Minimal Kiếm/Cung CURRENT; full catalog/Boss theo Roadmap. Không sản xuất hàng loạt trước gate, dùng AnimationEvent/VFX sinh damage hoặc gọi reference preview là Unity acceptance.

<a id="art-review"></a>

## Phạm vi art và ưu tiên

[Chuẩn đã chốt](#approved-art-direction) sở hữu thẩm mỹ; [sổ quyết định](#art-open-decisions) giữ phần còn OPEN. Phần gameplay đọc owner trong [docs map](../README.md), thứ tự triển khai đọc [Kế hoạch triển khai](../04-production/roadmap.md). Minimal Kiếm/Cung cùng là CURRENT; full Cung/Boss/online load hoãn theo gate, vẫn thuộc TARGET.

Ưu tiên dáng trang bị, tư thế Kiếm/Cung, mốc phát/trúng đòn, telegraph và trạng thái. S2 dùng farm thường xuyên phải đọc tốt cùng S1/S3. Giảm hạt thừa, idle phụ, biến thể trang trí và tranh tổng kết trước các thông tin này. Default/unequip, tám equipment slots, mob death/loot, UI Việt và presentation authority tiếp tục theo các mục tương ứng; không tạo luật riêng để vừa artwork.

[Bộ nguồn ngoài map 2026-11-29](../../art/non-map/source.md) có concept bảy NPC, 47 icon vật phẩm đang làm (19 trang bị +28 món khác), sáu quest visual studies riêng, icon chiêu/nội tại/trạng thái, UI kit, đạo cụ NPC, tám primitives phản hồi và hai phù P1 dạng concept. Idle hiện hành sửa rất ít từ lineup gốc, neo bụng/chân bất động; chủ dự án đã chốt artwork, có P00 đứng làm fallback; còn kiểm camera/Unity. Hai bản idle lỗi đã dọn theo yêu cầu. Chủ dự án tạm dừng **Áo/Quần/Giày** và giữ bốn bộ player full-body hiện tại; không tách áo/quần để vẽ đợt này. Ngọc bội và Pháp ấn đã duyệt thành hai gameplay slot mới theo [Items owner](../01-design/items-and-economy.md#gear-economy), tổng tám slot; số/giá/Tinh Hoa mới còn OPEN. Bộ chưa nghiệm thu Unity; không thay player/quái hiện tại và không gồm Boss/map.

P01–P15 vẫn là ca kiểm Unity **CHƯA CHẠY**, không là quyết định thẩm mỹ chưa chốt. PNG/GIF/master được duyệt làm mẫu không tự chứng minh reuse mọi outfit, feel, performance hoặc online.

<a id="player-visual"></a>

<a id="kiến-trúc-hình-ảnh-player"></a>

## Ghép hình nhân vật theo tư thế

**Đọc từ:** owner design tương ứng, owner kỹ thuật tương ứng. Dùng canvas/PPU theo [Technical Art Contract](#art-integration), tỷ lệ [mẫu đã duyệt](#approved-art-direction) và một cơ thể nam; không tạo rig đầy đủ cho từng bộ đồ.

<a id="master-pose"></a>

### Master Pose Schema

**Master Pose Schema** là contract dữ liệu/authoring dùng chung để chọn và căn visual theo `PoseKey`. Schema không phải sprite hoặc runtime body layer. Các hình tham chiếu cho artist nằm trong **Pose Template Sheet**, một output dựa trên schema, không phải tên khác của schema. Production ghép Head, Upper, Lower và Weapon Visual Sets; phần da lộ được author trong Pose Fragment tương ứng.

| Ngữ nghĩa Master Pose Schema | Quy ước dùng chung |
| --- | --- |
| PoseKey | ID tư thế visual; timeline sample/profile resolve các PoseKey cần cho composition từ cùng shared phase, không tự chạy clip riêng |
| Root/origin và feet/ground | Chung gốc character, mốc chân, scale/PPU và tỷ lệ; pose offset không dời physics root |
| Head anchor | Điểm ghép đầu/cổ, cùng góc nhìn và quy ước offset |
| Upper-body anchor | Vị trí thân trên/vai, căn torso và tay theo pose class/action |
| Hip/lower-body anchor | Điểm ghép eo/hông và chân; tiếp xúc upper/lower được kiểm ở locomotion và action |
| Hand/grip và back sockets | Điểm nắm, rút/cất; vũ khí bám current pose + weapon state |
| Optional VFX/socket anchors | Tip/Muzzle/nock hoặc điểm FX khi presentation cần; không là gameplay origin/hitbox |
| Per-part local transform | Offset từng part; rotation/flip/correction metadata khi cần, cùng convention và revision |

Exact field/component names và data-asset schema còn là lựa chọn implementation. Tỷ lệ cụ thể được review trên sample; sau khi chọn template, mọi artist/AI và visual set phải dùng chung tỷ lệ/root/anchor convention đó, không tự đổi pivot hay proportion cho từng món.

<a id="pose-template-sheet"></a>

### Pose Template Sheet

Reference sheet artist/AI dùng khi vẽ, được tạo theo **Master Pose Schema**. Sheet chỉ rõ đầu/cổ, vai, tay/grip, eo/hip, ground line, sockets và silhouette constraints tại các PoseKey cần author. Schema là luật/reference data; sheet là hướng dẫn visual để vẽ theo luật đó. Sheet không được export thành naked/full-body sprite nằm dưới Áo/Quần; default outfit cũng là visual hoàn chỉnh có trang phục.

**Guide keypoint cũ:** thư mục thử đã được người dùng dọn. Không là source production hiện hành; [bộ Võ Phục hiện hành](../../art/characters/player/vo-phuc/README.md) giữ 26 neo cổ/pelvis/tay theo sheet đã chốt. Tâm khớp, phân lớp chi và grip vẫn là annotation để review; không chuyển thẳng tọa độ/padding của guide thành pivot Unity hoặc thay contract Armor/Pants/timeline.

Unity 2D có thể tổ chức một GameObject visual root và child SpriteRenderer, với SortingGroup khi phù hợp. Cấu trúc dưới đây chỉ minh họa trách nhiệm, không khóa tên GameObject, số renderer hoặc hierarchy:

```text
Player VisualRoot
├── Shadow
├── Lower Visual Channel
├── Upper Visual Channel
├── Head Visual Channel
├── Weapon Visual Channel
└── VFX / presentation layers

Master Pose Schema → Head Visual Set + Upper Visual Set + Lower Visual Set + Weapon Visual Set
```

<a id="character-visual-binding"></a>

### Gameplay Equipment → Visual binding → Character Visual Set

**Tám Equipment Slots đã duyệt:** Weapon / Vũ khí, Armor / Áo giáp, Pants / Quần, Boots / Giày, Ring / Nhẫn, Necklace / Dây chuyền, JadeCharm / Ngọc bội và SpiritSeal / Pháp ấn. ItemDefinition mô tả món đồ gameplay; **Visual Channel** chỉ vùng composition của presentation: Head, Upper, Lower, Weapon. Gameplay slot và visual channel không cùng loại khái niệm và không đổi tên cho nhau.

| Visual Set / channel | Sở hữu hình gì | Visual binding và cách resolve |
| --- | --- | --- |
| Head Visual Set / Head | Đầu, mặt, tóc và visual phần đầu hiện hành | Không Helmet equipment slot; một semantic set không bắt buộc một renderer hoặc hai renderer đầu/tóc. Reuse khi góc phù hợp, căn theo head anchor |
| Upper Visual Set / Upper | Silhouette thân trên hoàn chỉnh: torso, áo, tay áo, arms/hands, da cổ/tay lộ; belt/upper decoration khi thuộc thiết kế | Armor item bind tới set này. Equip Áo khác thay Upper Visual Set; Pose Fragment theo PoseKey, không PNG áo tĩnh phủ body khác |
| Lower Visual Set / Lower | Quần, legs, da lộ, xà cạp và footwear silhouette theo art direction | Pants item bind tới set này. Equip Quần khác thay Lower Visual Set; căn root/hip/ground theo schema, không PNG quần tĩnh phủ chân base |
| Weapon Visual Set / Weapon | Representation của một Weapon item, gồm carry/action và authored variants khi cần | Resolve theo PoseKey và carry state; dùng Back Socket hoặc Grip Socket. Icon không phải actor sprite; đổi cây không tạo Upper/Lower set mới |
| Shadow / presentation layers | Ground shadow hoặc death shadow/eyes, flash, trail và status/FX theo vai trò | Tách khỏi equipment; đọc phase/result, không damage/hitbox hoặc gear slot mới |

Ví dụ binding: **Thanh Phong Y**, gameplay slot **Armor** → `ThanhMocUpperSet`; **Lăng Vân Khố**, gameplay slot **Pants** → `VanNhamLowerSet`. Tên item/band/requirements đọc [Trang bị và kinh tế](../01-design/items-and-economy.md#gear-economy); set IDs ở đây là ví dụ authoring, không thay catalog.

**Default outfit bắt buộc:** **Default Upper Set** và **Default Lower Set** là áo/quần võ sinh hoàn chỉnh khi không có Armor/Pants visual override, gồm trường hợp slot trống. Đây là fallback visual, không item/stat mới, không Band I và không cơ thể trần. Equip một món vẫn ghép với default của phần còn lại. Q3 Thanh Phong Khố, Q4 Thanh Phong Y phải khác biệt nhìn thấy.

Boots/Ring/Necklace/JadeCharm/SpiritSeal là năm gameplay slots riêng, chỉ đổi stat/icon; footwear world thuộc Lower Visual Set, không bind theo Boots. Không equip weapon thì hai tay trung tính; điều kiện attack vẫn thuộc gameplay hiện hành. Missing-resource handling không tự unequip hoặc đổi inventory.

**Visual Set → Pose Fragment → Render Slice:** Visual Set chứa toàn appearance trên một channel, ví dụ `ThanhMocUpperSet`. Set resolve một **Pose Fragment** cho một `PoseKey`, ví dụ `ThanhMocUpper_SwordSlashB`. Fragment là representation visual của set ở tư thế đó; có thể dùng raster đã reuse và local corrections.

**Render Slice** chỉ phần trước/sau tùy chọn khi một fragment cần split để xử lý overlap, ví dụ `ThanhMocUpper_BowDraw_BackArm`, `_Main`, `_FrontHand`; chúng vẫn thuộc một semantic fragment, không equipment slots mới. Fragment không bắt buộc một PNG mới hoặc một renderer. Khi mô tả character art, dùng các tầng này thay cho từ `module` chung chung.

Composition dùng chung root, scale, proportions, anchors, schema revision và phase; spriteRef có thể reuse, local offset/order/correction theo PoseKey. Một mapping đã kiểm có thể ghép Upper A + Lower B + Weapon C + Head D. Cùng Armor/Pants dùng ở nhiều class hợp lệ vẫn bind tới một set; set có common fragments và Sword-/Bow-relevant PoseKeys khi cần.

Class/action chọn PoseKey, không mặc định nhân đôi cùng item thành set riêng cho mỗi class. Không author full-character sprite theo `Class × Armor × Pants × Weapon × Timeline Sample`.

Inventory/UI representation dùng trong Inventory, Shop, Equipment panel và Loot UI; character visual representation dùng ghép actor trong world. ItemDefinition có thể tham chiếu hai asset roles riêng; icon có thể được dựng/crop từ art rồi clean cho UI, nhưng không dùng trực tiếp làm fragment trên actor.

<a id="artist-visual-example"></a>

### Ví dụ artist — từ món đồ tới hình ghép actor

**Minh họa conceptual**, không author exact PoseKey list/schema mới. Fixture dùng class/cấp/equip requirements hợp lệ trong catalog; không tạo combo gameplay mới:

```text
Gameplay equipment:
  Armor = Thanh Phong Y      → ThanhMocUpperSet
  Pants = Lăng Vân Khố     → VanNhamLowerSet
  Weapon = Huyền Diễm Kiếm    → HuyenAnSwordSet

Current Logical Timeline Sample: Sword Attack — Sample 2
Resolved composition, cùng shared phase/schema revision:
  Head   = PoseKey phù hợp góc đầu hiện tại
  Upper  = SwordSlash_B
  Lower  = CombatStance_A
  Weapon = SwordSlash_B, carry state Active / Grip Socket

Visual Set lookup:
  ThanhMocUpperSet + SwordSlash_B       → ThanhMocUpper_SwordSlashB
  VanNhamLowerSet + CombatStance_A      → VanNhamLower_CombatStanceA
  HuyenAnSwordSet + SwordSlash_B/Active → active/grip Pose Fragment

Pose Fragments → raster refs / optional Render Slices → Unity composes actor
```

Item không phải sprite; Visual Set không phải timeline; PoseKey là ID tư thế, không ảnh pixel. Pose Fragment là phần hình để render và có thể reuse raster. Các PoseKey khác nhau của Upper/Lower trong ví dụ thuộc cùng composition đã resolve, không cho phép hai clock độc lập hoặc đổi pose vì equip món mới.

<a id="player-facing"></a>

<a id="two-logical-facings-idle-34-nhẹ--direction-đã-xác-nhận"></a>

### Hai hướng nhìn và tư thế đứng 3/4

Player chỉ có **Left/Right**. Idle là 3/4 nhẹ theo facing hiện tại để thấy mặt/thân áo/gear; Run nghiêng side hơn, Jump/Fall có silhouette riêng. Attack/Skill gần full side với upper pose Kiếm/Cung đúng swing/draw. Không đổi camera, thêm depth movement/bốn hướng hoặc xoay toàn actor 90°.

Chạy Right rồi dừng → Idle Right; Left → Idle Left. Focus-only không ép quay theo target/thêm combat mode. Action giữ facing/origin snapshot, input mới không sửa giữa release; recovery trở về facing hợp lệ. Execute S2 liên tiếp không chèn Idle. Back/Hand cosmetic, settle/hold duration TUNABLE, không reset về front/random.

Default Right deterministic khi spawn/reconnect là BASELINE nếu chưa saved-facing requirement; không thêm DB field.

| Mapping probe | Vì sao cần | Điều còn OPEN |
| --- | --- | --- |
| Idle 4: giả thuyết timeline một facing và mirror | Nhịp thở 3/4, giữ logical count | Bốn samples dùng 1–2 raster hay 4; asymmetry/corrections Left |
| Run 6 side hơn Idle | Tay/vai/chân/trọng lượng đổi thật | Pose transition/sockets, không mặc định thêm turning strip |
| Jump 2/Fall 2 distinct | Rising/apex/falling đọc khác nhau | Raster reuse/hold/landing, không tăng counts |
| Attack 3/Skill 4 Kiếm/Cung | Thấy swing/draw, không chỉ xoay weapon trên Idle torso | Shared 26 Logical Timeline Samples; exact upper raster/socket reuse OPEN |

Tách movement direction khỏi action facing; lower locomotion ghép đúng hip/neck/shoulder với upper kể cả chạy ngược hướng action, không đổi momentum/air policy để cứu hình. **PROBE:** author Right rồi mirror VisualRoot/socket đúng một lần; tóc/vạt áo/chuôi/linh văn bất đối xứng chỉ correction Left khi sample cần. Physics root/text không mirror.

Upper Visual Set resolve Pose Fragments theo Master Pose Schema và class/action profile; Lower Visual Set reuse raster khi stance/foot contact hợp, không nhân theo weapon variant/outfit combinations. [Accounting](#player-s0) là ví dụ công, không lock raster mới.

NPC facing **authored độc lập** front-ish/3/4 Left/3/4 Right/side theo composition: shopkeeper hướng ra player space, mentor về yard. Không last-movement rule hoặc auto-face khi Talk; không hệ NPC aim/turning mới.

<a id="weapon-carry"></a>

<a id="back--hand--strong-direction-cơ-chế-openprobe"></a>

### Vũ khí ở lưng và trên tay — hướng ghép và phần cần thử

Một Weapon item bind tới **một Weapon Visual Set**. **Carry State** mô tả Stowed (cất, Back Socket) hoặc Active (đang cầm/action hoặc cosmetic hold, Grip Socket); `CarryState.Stowed/Active` chỉ là ví dụ tên conceptual, không khóa enum runtime. Back/Hand nói vị trí/socket, không hai weapons.

Nếu implementation dùng `WeaponBack/WeaponFront` renderer, đó là chi tiết presentation; Render Slices chỉ dùng khi fragment cần chia trước/sau.

Chỉ Sword/Bow, Khuyết Nhận Kiếm dùng Sword track. **PROPOSAL tối thiểu:** hai anchor Back và Hand/Grip; Tip/Muzzle/nock hiện có derive từ pose track khi cần, chưa khóa rig/socket phức tạp. Ngoài action ưu tiên Back; action bắt đầu chuyển Hand đúng phase, không chờ draw clip để PrimaryAction (combat branch).

Hold ngắn sau recovery rồi cất là cosmetic timer, không đọc MP/CD để rút/cất, không nút/skill mới và không đổi CombatFocus/PendingCast. Khi chạy/nhảy/rơi: Back nếu đã cất, Hand nếu action/hold còn hiệu lực; gear trống không hiện cây giả.

Một cây equip có **một representation nhìn thấy tại mỗi phase**: đổi Back ↔ Hand và render order cùng lúc, không hai bản sao/ghost weapon. Probe ưu tiên carry silhouette gộp bao/chuôi với Sword, ẩn representation đó khi Hand hiện. Bao kiếm rỗng riêng có thể đẹp hơn nhưng thêm prop, sorting và tối đa một hình/visual Sword; optional, chưa cộng mặc định.

Back có thể reuse canonical bằng offset/góc nếu đọc tốt, nếu không thêm đúng hình carry cần sửa.

Idle 3/4 theo facing cần chuôi/lưỡi hoặc cánh cung lộ trên vai/bên thân, không bị áo che hết; không mở rộng collider. Cung đeo chéo có thể vượt cell 192 × 192 qua weapon renderer riêng; kiểm silhouette/crop/camera bounds ở scale thật, không scale character silhouette để nhét.

Bow draw/release đổi rest/bent/recoil shape, dây/nock/arrow và hai tay cùng pose phase; tên nocked có thể reuse projectile art, không là vũ khí equip thứ hai. Cùng family dùng chuẩn grip chung, từng visual vẫn phải kiểm chiều dài/guard/cánh cung và occlusion; đổi item không phát sinh áo/quần mới.

### Contract 26 Logical Timeline Samples thực sự đếm gì

Tám state và phép cộng `4+6+2+2+3+4+2+3=26` giữ nguyên. **26 Logical Timeline Samples LOCKED** = 26 mốc diễn hoạt logic, không phải 26 unique poses hoặc PNG cho mỗi Armor/Pants. Sample được chọn từ shared state/phase/profile rồi resolve PoseKey cho composition. A01 còn OPEN về exact sample→PoseKey→fragment/raster/socket mapping và asset accounting, không về sample count.

Timeline bám clock gameplay, không buộc các samples có duration bằng nhau.

```text
Gameplay state / shared phase / profile
        ↓
Logical Timeline Sample
        ↓
PoseKey (cho các visual channels trong cùng composition)
        ↓ lookup trong Visual Set đang chọn
Pose Fragment
        ↓
Sprite Raster refs / optional Render Slices → render
```

Nhiều Logical Timeline Samples có thể trỏ cùng PoseKey; nhiều PoseKey có thể reuse raster nếu hình thực sự giống và chỉ khác timing/offset/correction đã kiểm. `Idle_A`, `Run_A`, `SwordSlash_B`, `BowDraw` là ví dụ visual pose IDs, không exact list được duyệt. Timeline sample, PoseKey, fragment và raster là các đơn vị khác nhau; mapping cần probe, không ép một-một.

| State / số timeline samples / preview FPS | Lý do đủ cho baseline | Ít hơn mất gì / nhiều hơn được gì |
| --- | --- | --- |
| Idle 4 / 6 FPS | Nhịp thở có thể chỉ cần 1–2 hình; Idle 3/4 Left/Right là direction; raster/timeline mapping đang PROBE, không tự nhân đôi bốn ô | Hai hình vẫn dùng được nhưng thở dễ giật; thêm hình ít lợi ích ở camera game |
| Run 6 / 10 FPS | Hai chân × contact/passing/lift là hướng mapping sáu samples để đọc cadence; PoseKey/raster reuse cần probe | Bốn hình bớt chuyển trọng lượng; tám hình mượt hơn nhưng tăng chân/áo QA. Đo trượt chân theo MoveSpeed, không đổi tốc gameplay để khớp sprite |
| Jump 2 / 8 FPS | Rời đất và tư thế đi lên; hold hình thứ hai khi còn đi lên | Một hình mất dấu takeoff; thêm landing không được tự thêm action lock mới |
| Fall 2 / 8 FPS | Chuyển từ apex sang tư thế rơi; hold, không loop rung chân vô hạn | Một hình có thể đủ nhưng mất chuyển apex; landing riêng chỉ thêm nếu tiếp đất khó đọc |
| Attack 3 / 12 FPS | Kiếm: chuẩn bị → quét/hit → trả thế; Cung: kéo → release → trả thế | Hai hình làm hit/release khó đọc; bốn–sáu hình cho draw dài/arc đẹp hơn, cần kiểm timing trước tăng cost |
| Skill 4 / 12 FPS | Chuẩn bị → tụ lực → phát → trả thế; reuse cho nhập môn/tiến cảnh/đại chiêu bằng hold/VFX | Ba hình mất nhịp tụ; hơn bốn chỉ đáng làm nếu Lv 17 vẫn không đọc signature sau đổi VFX |
| Hit 2 / 10 FPS | Recoil → hồi pose khi rảnh; còn flash/impact cho lúc đang action | Một hình vẫn đủ overlay; hơn hai dễ tạo cảm giác bị khóa lâu. Không mặc định Hit interrupt |
| Death 3 / 8 FPS | Player: pop → fall → shadow chung; có thể reuse Hit/Jump/Fall, không outfit corpse | Ba ô giữ nguyên; FPS là preview baseline, không khóa pop/fall/hold duration. Blink là cosmetic, không thêm state gameplay |

Giữ 26 mốc và tám state; 30 pose NSO là reference authoring để chọn/reuse hình phù hợp, không thay timeline bằng chỉ số nguồn. IdleLeft/IdleRight dùng cùng Idle state, Land reuse Jump/Run nếu hợp, shadow/blink là visual chung. Manifest phải chỉ rõ timeline sample→PoseKey→Pose Fragment→spriteRef, ảnh mới/reuse và variant. Probe phải chứng minh mapping/reuse thực, không suy ra 26 ảnh đủ mọi outfit/class/facing.

<a id="art-technique-rationale"></a>

### Raster theo pose + offset — cách làm đã chọn

Author các mảnh Head/Upper/Lower/Weapon và VFX riêng trong Aseprite như master đã duyệt; export PNG một lần, runtime chọn raster và offset/anchor từ cùng phase. Weapon dùng hình vẽ theo góc/foreshortening, cung có rest/draw/release thật; reuse raster khi góc/hình khớp, không xoay/deform toàn thân để thay mọi pose. Socket là điểm đặt hình/FX, không yêu cầu skeletal rig.

Exact Unity data/renderer adapter và số ảnh chỉ chốt sau import/ghép thử; không xây lại engine frame/atlas của NSO.

**A14 — ra đòn khi chạy/nhảy/rơi:** giữ gravity và đà ngang; CURRENT thử Tân Lữ/S1, quyền dùng S2/S3 trên không còn OPEN. Ghép phần thân trên ra đòn với chân chạy/nhảy phải cùng phase/root/socket; không khóa movement hoặc nhân Visual Set theo class để cứu sample/raster accounting. Flash khi bị đánh không bắt đầu lại action; pose đọc SkillId đã chụp của action được nhận, không selection mới.

### Pivot, flip và overlap

Canvas căn mốc chân `(96,0)` theo [contract](#art-integration). Margin trong suốt và offset chân phải dùng chung, không crop tự động làm đổi điểm chân. Điểm đầu/tay/nắm (`grip`) được author bằng tọa độ pixel **theo pose**, không theo khung bao ảnh. Kiểm grip ở đúng scale xuất; không nhân offset mức 3 thêm lần nữa.

Cần giữ các part cùng actor được sort nhất quán để hai player không chen mảnh; SortingGroup là hướng Unity phù hợp để probe, không khóa số component/hierarchy. Unity xác nhận SortingGroup phù hợp nhân vật gồm nhiều SpriteRenderer chồng lấp. [Nguồn Unity — SortingGroup](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Rendering.SortingGroup.html).

Thứ tự mặc định: shadow → weapon Back → Lower → Upper → Head → weapon action → source VFX → projectile; impact/status neo theo target. Head trên Upper để tay không che mặt như mẫu đã duyệt. Chỉ dùng per-pose Render Slice/order correction khi grip/che khuất thực sự cần; không hạ cả đầu xuống để sửa một bàn tay. Exact SortingOrder numbers và renderer count còn OPEN; không có Body layer nằm dưới Armor.

Tay cầm cung phải có phần trước cây cung; tóc/vai/vạt áo cần mask/split đúng pose. Split trước/sau là Render Slice của một Pose Fragment, không một món gear mới. Ưu tiên cutout đã author; chỉ thêm HandFront nếu kiểm grip chứng minh cần, tính thêm việc slice/QA.

**Flip có bẫy kỹ thuật:** `SpriteRenderer.flipX` chỉ đổi render, không tự mirror child socket. Preferred production direction / ART PROBE: author một canonical facing khi phù hợp, mirror VisualRoot chứa parts/anchors/sockets cùng actor đúng một lần, giữ physics root và text/worldUI ngoài nó. Asymmetry của tóc, áo, bao/phụ kiện hoặc weapon có correction sprite/pose khi cần.

Exact mirror/correction policy TUNABLE; phương án flipX riêng chỉ dùng nếu adapter chứng minh socket/rotation đồng bộ, không mirror lần hai. Gameplay origin do server/data riêng. [Nguồn Unity — flipX](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/SpriteRenderer-flipX.html).

<a id="modular-compatibility-probes"></a>

### Compatibility và occlusion — ENGINEERING RECOMMENDATIONS / ART PROBE

- Author neck/waist/hip seam ownership rõ: Upper sở hữu da cổ/tay, Lower sở hữu legs/da lộ; tránh thiếu da, hai cặp tay hoặc đường viền kép khi mix. Test wide sleeves/hem/hair với Sword grip và Bow nock; foreground hand Render Slice nếu cần thuộc Upper Pose Fragment, không hand/body base hoặc equipment slot mới.
- Action upper + locomotion lower cần một resolved composition/sample chung cho head/hip/hand/feet. Probe chạy ngược action facing, Run→Jump/Fall khi action đang chạy và chuyển 3/4→side; không thêm full sprites theo mọi cặp pose hoặc khóa movement/air policy để cứu seam. Metadata/correction cần thật được kê sau probe, không tăng tám state/26 Logical Timeline Samples.
- Cùng pixel-coordinate convention, PPU, pivot và schema revision qua source→export→slice→atlas. Trim/crop, top-left↔bottom-left Y và parent scale/rotation không được đổi anchor âm thầm. Kiểm alpha edge/padding ở neckline/waist, camera snapping và interpolation; local rotation/mirror phải được áp đúng một lần cho socket và grip offset.
- Sort actor parts thành cùng nhóm khi phù hợp; thử occlusion hand/weapon/head/hem theo pose ở hai actor chồng nhau. Render slices trước/sau có thể cần nhiều renderer cho một semantic Pose Fragment; exact counts/orders OPEN. Ground shadow, death shadow và telegraph có vai trò/lifetime khác nhau; group membership được probe để không che telegraph/worldUI.
- Test equipment swap giữ phase, cả callback/load sprite refs đến trễ và unequip một phần; required pose coverage có diagnostics. Swap/sorting/carry và part refs phải nhất quán trong cùng presentation sample, không một frame Upper cũ/anchors mới. Missing art không đổi item/class/stats hoặc combat result. Runtime giữ revision/lifecycle contract tại [art integration](../02-technical/gameplay-runtime.md#art-contract).

<a id="character-art-terminology"></a>

### Thuật ngữ character art

| Thuật ngữ | Nghĩa |
| --- | --- |
| Equipment Slot | Gameplay slot: Weapon, Armor, Pants, Boots, Ring, Necklace, JadeCharm, SpiritSeal |
| ItemDefinition | Định nghĩa món đồ gameplay; stats/requirements/slot theo Items owner |
| Visual Channel | Vùng composition Head, Upper, Lower, Weapon của presentation |
| Visual Set | Toàn appearance của một item/default trên channel; Head Visual Set gồm đầu/mặt/tóc |
| Default Upper Set / Default Lower Set | Trang phục võ sinh mặc định khi không có Armor/Pants visual override; không naked fallback |
| Logical Timeline Sample | Một mốc diễn hoạt logic trong contract 26; không unique raster hoặc pose count |
| PoseKey | ID tư thế visual được resolve từ timeline/profile cho composition |
| Pose Fragment | Representation visual của một set tại một PoseKey; có thể reuse raster |
| Render Slice | Phần trước/sau tùy chọn của một Pose Fragment để xử lý overlap/sorting |
| Socket | Anchor gắn weapon/VFX; không gameplay hit origin |
| Master Pose Schema | Contract pose/root/ground/anchors/sockets/local corrections dùng chung; không sprite |
| Pose Template Sheet | Reference sheet artist vẽ theo Master Pose Schema; không runtime body layer |
| Item Icon | Representation trong Inventory/Shop/Equipment/Loot UI; không actor fragment |

Đây là glossary semantic, không bắt buộc tên class, fields, folder layout hoặc số renderers. Gameplay slots không đổi tên thành Visual Channels; Render Slices không tạo slot mới.

<a id="weapon-visual"></a>

## Tiến trình hình ảnh vũ khí

**Đọc từ:** owner design tương ứng. Có **bảy weapon visual**: Khuyết Nhận Kiếm + ba Kiếm + ba Cung. Rarity/enhancement không nhân số bộ animation.

**APPROVED authoring:** vẽ/reuse các góc Kiếm và các hình Cung rest/draw/release theo pose track đã duyệt. Số ảnh thực lấy từ manifest sau kiểm grip/carry/foreshortening, không áp quota cố định cho từng cây.

[Bộ Võ Phục](../../art/characters/player/vo-phuc/README.md) dùng vũ khí NSO tạm, có atlas và correction grip/carry. Brief thử cũ đã dọn; gói vũ khí mới bị người dùng loại đã dọn khỏi source; dùng kiếm/cung NSO đã chốt.

| Visual | Khác biệt nên thấy ở camera chơi | Phần reuse |
| --- | --- | --- |
| Khuyết Nhận Kiếm | Lưỡi sắt cũ, cùn và mẻ nhẹ; chuôi quấn vải, ánh thép xỉn, không sáng linh khí | Cùng grip/đường swing Kiếm, khác ảnh cây kiếm |
| Bạch Hạc Kiếm / Linh Vũ Cung | Đường nét gọn; Kiếm sắt/thép, Cung gỗ; chuôi/dây quấn vải, lục nhạt | Motif Band I, pose class chung |
| Trấn Ma Kiếm / Phá Vân Cung | Guard/limb chắc, accent đá/đồng, silhouette khác I | Cùng socket, pose, effect class |
| Huyền Diễm Kiếm / Tru Tà Cung | Dấu cổ văn, hình lưỡi/đầu cung có đặc trưng; sáng tiết chế | Cùng hit timing, pool VFX; không làm dài hitbox vì ảnh lớn |

Chỉ đổi palette giảm công nhưng progression dễ khó thấy. Khuyến nghị mỗi band đổi **ít nhất một dấu dáng bao** ở chuôi/lưỡi kiếm hoặc đầu cánh cung và một accent. Common/Rare/Epic cùng template giữ cùng hình; phẩm chất đọc qua UI. Các món cùng band không đồng nghĩa cùng stat/rarity/item: `ItemDefinition → visualId`, instance giữ chỉ số riêng.

Mỗi Weapon Visual Set cần representation Back và các hình action thực sự khác; reuse hình cùng góc nếu grip/silhouette đúng. Cung phải đổi độ cong/dây/nock trong draw→release→recoil; mũi tên có silhouette chung, trail/tip theo skill, không nhân projectile theo bảy weapon visuals. Không giữ phép tính số ảnh từ các phương án xoay socket đã bỏ.

Kiểm **mỗi weapon visual trên Attack và các Skill hợp lệ**, không chỉ Idle; không cấp skill class cho Tân Lữ để test Khuyết Nhận Kiếm.

Action giữ visualId vũ khí, profile/pose/timeline đã chụp lúc bắt đầu; đổi equip giữa action không làm cây vũ khí đang đánh đổi hình. Đề xuất áp hình gear mới ở biên pose/action hợp lệ, damage action cũ giữ snapshot. Có chặn equip khi cast hay không vẫn **OPEN**. Remote cần visual snapshot/revision để diễn đúng cây, không đoán từ damage hay gear mới nhất.

Skill VFX là sức mạnh phái, không baked vào ảnh cây kiếm/cung. Anchor ở grip/tip do pose track; nhập môn/tiến cảnh/đại chiêu đổi preset theo skill profile, dùng được với mọi visual hợp lệ. Vũ khí mạnh hơn vẫn đọc bằng silhouette khi effect sáng lên.

<a id="trang-bị-gameplay-và-upperlower-visual-sets"></a>

## Trang bị và bộ hình thân trên/thân dưới

**Đọc từ:** owner design tương ứng. World visual, inventory icon và gameplay item là ba lớp riêng: một áo Rare +4 vẫn dùng visual band của template; icon thêm rarity/+4 ở UI; stat evaluator xử lý sức mạnh.

### Armor — Thanh Phong Y / Lăng Vân Bào / Huyền Ấn Pháp Y

- **World:** Bind tới Upper Visual Set — Band I/II/III tương ứng, gồm tay/da lộ; author Pose Fragments khi silhouette cần
- **Icon / gameplay:** Ba template icons, rarity và enhance ngoài ảnh
- **Recommendation:** Vải → viền/miếng giáp → cổ văn; tránh áo dài che chân và bow grip

### Pants — Thanh Phong Khố / Lăng Vân Khố / Huyền Ấn Khố

- **World:** Bind tới Lower Visual Set — Band I/II/III tương ứng, **kèm legs/footwear mỹ thuật**
- **Icon / gameplay:** Ba item Quần và UI icons riêng, không thêm slot footwear
- **Recommendation:** Đổi viền/gối/cạp và footwear theo band; chân chạy/nhảy phải theo pose

### Ring / Necklace

- **World:** Không world sprite
- **Icon / gameplay:** Sáu template icons, stat và tooltip
- **Recommendation:** Giữ stat-only; vẽ trên final character silhouette khoảng 44–48 px khó đọc, ít lợi ích so cost

### Boots

- **World:** Không sprite trong world; footwear do Lower Visual Set trình bày
- **Icon / gameplay:** Ba icon; HP/DEF/EVA/tốc chạy và enhance/Tinh Hoa đọc [Trang bị và kinh tế](../01-design/items-and-economy.md#gear-economy)
- **Recommendation:** **Giữ ô chỉ số P0**, tooltip không hứa hình footwear đổi theo item Boots

Upper Visual Sets của các Áo có thể giữ cùng silhouette gốc nhưng cần accent band đủ nhìn; Lower Visual Sets của các Quần phải khác ở vùng không bị áo che. Đổi outfit không thay collider, shadow footprint hay range. Không sản xuất full sprites theo tổ hợp outfit/class/weapon, không sản xuất hình cho mỗi mức +.

### Giữ Boots và tra đề xuất cũ

Hiện hành tám ô; Boots chỉ đổi chỉ số/icon, footwear hình ảnh thuộc Lower Visual Set. Armor/Pants/Boots/JadeCharm là nhóm HP; Weapon/Ring/Necklace/SpiritSeal là nhóm MP theo design owner, không suy chỉ số từ vị trí slot trên UI. Thêm layer footwear chưa được duyệt P0.

<a id="combat-visual"></a>

<a id="ngôn-ngữ-hình-ảnh-combat--core"></a>

## Cách thể hiện đòn đánh và kỹ năng

**Đọc từ:** owner design tương ứng. Người chơi cần biết ai ra đòn, cây gì, phạm vi nào, lúc nào trúng, có trạng thái gì. VFX đẹp mà sai thông tin này là lỗi core.

| Lớp presentation | Sở hữu | Điều không được suy ra từ lớp này |
| --- | --- | --- |
| Actor/cast animation | Anticipation, tụ lực, release, recovery; tư thế class | Không tự sinh hit/damage bằng AnimationEvent |
| Weapon visual | Item đang dùng, grip, draw/swing | Silhouette dài không tăng range |
| Novice basic presentation | Khuyết Nhận Kiếm swing onboarding trước class | Không class Normal thứ tư; Attack pose có thể reuse cho S1 |
| Main skill VFX | Motif/phạm vi/nhịp/mốc progression của cast | Không quyết định tập target |
| Projectile/wave/slash/linh ảnh/object | Hình chuyển động có nhiệm vụ đọc executor | Linh ảnh trang trí không là pet/entity đánh thêm |
| Per-target impact | Điểm landed hit, gọn và đúng timestamp | Không biểu diễn mục tiêu chỉ vì nằm dưới sprite effect |
| Target reaction | Flash/recoil/CC/death theo state | Damage không tự stun/knockback |
| Damage/Crit/NÉ | Kết quả server và nguồn đọc ưu tiên local | Không số damage dự đoán |
| Status | Bỏng/Đóng Băng/Làm Chậm theo lifetime thực | Màu lạnh lúc cast không chứng minh đã proc Freeze |
| Beneficial | Heal/MP/Food/miễn thương hồi sinh được xác nhận | Hạt hồi máu không thêm regen ngoài luật |

**Skill Presentation roles:** Actor Pose required; Main Execution Cue là baseline đọc một cast. Weapon Cue, Projectile/Travel Cue, Impact Cue, Status Cue và Residual Cosmetic Cue là optional theo skill/result; không skill nào phải có đủ tất cả. Giữ one-main-action-per-cast và one-main-VFX baseline; per-target impacts/status không biến thành nhiều main actions.

Residual là cosmetic sau cue chính, không kéo action lock hoặc thêm hit. Các bảng sáu skill bên dưới tiếp tục là binding owner, không thêm framework nhiều tier.

Kiếm sáng ưu tiên attached VFX ở Grip/Tip; nếu probe cần đổi silhouette ở một phase thì dùng authored variant trong Weapon Visual Set hiện hành. Không thêm WeaponActionOverrideSystem. Projectile/travel đọc [Runtime visual binding](../02-technical/gameplay-runtime.md#projectile-visual), không chọn victim hoặc quyết damage.

### Framework Lv 1 → Lv 20

**PROPOSAL concept:** linh mạch/Mạch Ấn làm liên kết; có thể thử Kiếm nét ấm, Cung linh khí lạnh hoặc motif khác hợp skill. Long/Giao Long, Lân/Kỳ Lân, Phượng, Hổ/Bạch Hổ, sư tử/linh thú Á Đông có thể làm họa tiết kiến trúc/giáp/vũ khí, aura/telegraph hoặc linh ảnh VFX. Hình cụ thể chưa khóa; giữ silhouette đòn, số target/logical eligibility/timing, không thêm pet/summon/mount/mob/Boss/class/damage type.

Nguồn cảm hứng cho tên skill/item về sau, không đổi tên/cơ chế SkillId hay catalog hiện hành. Dùng motif/crop trên kit sẵn có, không mỗi linh vật một asset family bắt buộc.

| Mốc / action | Hình tối thiểu và progression | Gameplay-critical / phần có thể cắt |
| --- | --- | --- |
| Lv 1–2 | Movement/outfit mặc định; không fake skill trước Q6 | Đọc player/NPC/platform; bụi chân phụ có thể bỏ |
| Q3/Tân Lữ normal | Khuyết Nhận Kiếm thật, swing qua ba Logical Timeline Samples, một dấu quét ngắn và impact tại target | Hit moment/weapon là core; trail dài/sparks là polish |
| Kiếm S1 sau class | Single Thanh Phong Trảm giữ cue riêng, reuse Attack/Skill pose hợp lệ | Không dựng class Normal executor hoặc zero-MP fallback |
| Cung S1 sau class | Draw/release + logical single/visual arrow | Không gap normal Cung executor: action class là S1; visual không damage |
| Lv 5 Thanh Phong Trảm | Cùng cây kiếm, dấu linh ấm ở release; nét chém rõ hơn normal nhưng chỉ một target 1,7 u | Một nhịp cast/shape riêng; không vẽ quét rộng ám chỉ ba con đều nhận damage |
| Lv 5 Linh Vũ Tiễn | Cùng cây cung draw/release; tên có tip/trail linh khí mảnh, khác tên thường | Logical single result; một visual arrow, không nhiều bóng tên giả |
| Lv 10 Phần Viêm Trảm | Một nhịp kiếm khí nóng theo nguồn Maajizangeki46 đã chọn; tối đa ba actual landed impacts quanh primary | Không cone 120° chọn victim; hai vệt hình không thêm cast hoặc hit |
| Lv 10 Tam Tinh Tiễn | Một draw/release, ba spirit arrow trails có glyph ngắn tùy chọn; cùng logical resolve +0,12 s | ABC/ABA/AAA cho phép hội tụ; không bắt fan, ba cast hoặc ba chim riêng. Status một roll/unique target |
| Lv 13 nội tại | Icon/tooltip mở, hit đủ điều kiện có accent nhỏ tùy chọn | Không thêm aura liên tục hay skill slot; không làm accent thành proc gameplay mới |
| Lv 17 Thiên Cương Kiếm Khí | Chuẩn bị/tụ rõ hơn, một đường kiếm khí mạnh hướng primary; tối đa năm actual impacts quanh primary | Primary range 5,5 u không là rectangle collider; secondary ngoài nét khí vẫn có impact nếu authority cho hit |
| Lv 17 Huyền Băng Tiễn | Một tên mạnh, arrival rõ, nổ lạnh radius 2 u; primary tâm và secondary cùng nhịp nổ | Logical primary + explosion authority; flash tâm ngắn, vành nổ gọn. Không thêm tên phụ gây damage |
| Lv 18–20 | Gear III và signature giữ nhận diện, status theo loại target | Không tự thêm evolution Lv 20 hoặc tăng effect vô hạn theo enhancement |

Lv 5 khác basic bằng tư thế tụ ngắn, dấu phát đòn, đầu tên/nét chém và impact cùng motif. Lv 10 tăng độ rộng/số nhánh để đọc đánh lan. Lv 17 tạo cảm giác mạnh bằng **chuẩn bị rõ → hình đòn lớn có khoảng trống → kết thúc sạch**. Không kéo action lock để thêm thời gian diễn.

**STRONG DIRECTION — S2 thường xuyên:** S1 và S2 đều phản hồi nhanh; S2 có thể là kỹ năng player chọn để farm qua nhiều lần Execute. Ưu tiên thế chuẩn bị gọn, nét quét/ba nhánh rõ, impact thỏa mãn và kết thúc sạch khi lặp liên tục. Không để S3 là đòn duy nhất có art tốt. Thử S2 trên camera đông nhiều bãi và nhiều player: tái dùng strip/preset, giảm trail/hạt thừa, giữ silhouette actor và telegraph.

Exact frame/VFX count vẫn OPEN; không kéo thời gian khóa hành động để chứa hiệu ứng.

Khởi điểm authoring: slash/wave **4 hình** (mở–active–co–tan), burst **5 hình** (arrival–mở–vành–vỡ–tan), impact **3 hình** (bật–tách–mất). Ít hơn mất hướng/nhịp hoặc thành nhấp nháy; thêm frame chỉ giúp decay mượt, không thêm hit. Dùng lại strip bằng scale/tint/rotation và duration theo profile; không nhân bảy weapon visuals. Đây là dải probe chất lượng, không bộ sprite đã khóa.

<a id="multi-target-cùng-action-đúng-thời-điểm"></a>

## Hiệu ứng đánh nhiều mục tiêu

**Authority:** [Combat — propagation](../01-design/combat-and-character.md#target-propagation) chọn primary/secondary và resolve Evade/Crit/status. VFX chỉ trình diễn tập kết quả; trail không collider, không AnimationEvent/arrival callback sửa HP. Acquisition, propagation và presentation là ba trách nhiệm riêng.

| Trường hợp | Presentation | Mốc result |
| --- | --- | --- |
| Single | Một cast và một impact nếu landed; NÉ không wound | S1 +0,12 s; reject trước start không cost/pose thành công giả |
| Kiếm S2 primary + tối đa 2 | Một main qi slash và impacts tại actual victims quanh primary | +0,14 s; primary pinned, secondary snapshot tại HitMoment; không chạy chuyền |
| Kiếm S3 primary + tối đa 4 | Một main qi wave; impacts đúng IDs, không intersections | +0,16 s; primary index0, secondary order theo Combat; không hứa damage ở mọi điểm dưới nét khí |
| Huyền Băng Tiễn 1+4 | Một tên chính và nổ lạnh đúng radius2; primary không nhận damage lần hai | +0,18 s; invalid primary không nổ, primary Evade vẫn nổ/secondary rolls |
| Spread ABC/ABA/AAA | Một draw/release, ba trail theo index, có thể hội tụ cùng A | +0,12 s; invalid index mất hit, no refill/reacquire; một status roll/unique target |

Source/weapon visual/SkillId và action profile snapshot cố định suốt action; đổi selectedSlot/Weapon item không morph action đang chạy. Armor/Pants visual binding đổi theo [Runtime swap contract](../02-technical/gameplay-runtime.md#art-contract), giữ timeline/PoseKeys/action và channels không liên quan; boundary apply còn PROBE. Travel/streak phải ăn result clock, không trì hoãn HP cho tên bay hoặc VFX tan.

Primary chết/invalid xử lý theo từng executor, không âm thầm retarget. Secondary sau lưng primary/cùng identity khác SpawnGroup vẫn cần impact nếu actual eligible; khác tầng/qua SolidWall theo profile probe, không suy từ overlay.

<a id="six-skill-visual"></a>

### Sáu skill — hình đã chọn và visual contract

[Bảng tra icon/mã và GIF từng skill](../../art/non-map/skills/README.md); [47 item đã cắt](../../art/non-map/items/README.md).

**APPROVED — chọn hình nguồn 2026-11-29:** giữ player/quái hiện tại; dùng bảy mẫu dưới đây cho đòn Tân Lữ và sáu active. Đây là lựa chọn artwork NSO, không thêm đòn thường cho hai phái hoặc nhập combo/timing/cấp mở của nguồn. Fitting pose/socket và việc lấy các phần VFX phù hợp còn cần kiểm trong Unity; không coi GIF nguồn là nghiệm thu game.

| Đòn Huyền Lộ | Mẫu hình đã chọn — paint ID NSO |
| --- | --- |
| Tân Lữ — chém thường | [0 — Sword basic](../../art-source/references/nso/combat/sword-basic.gif) |
| Kiếm S1 — Thanh Phong Trảm | [1 — Hiyoko](../../art-source/references/nso/combat/hiyoko.gif) |
| Kiếm S2 — Phần Viêm Trảm | [46 — Maajizangeki](../../art-source/references/nso/combat/maajizangeki-46.gif) |
| Kiếm S3 — Thiên Cương Kiếm Khí | [64 — Enko Bakusatsu](../../art-source/references/nso/combat/enko-bakusatsu-64.gif) |
| Cung S1 — Linh Vũ Tiễn | [17 — Kinkinsa](../../art-source/references/nso/combat/kinkinsa-17.gif) |
| Cung S2 — Tam Tinh Tiễn | [61 — Aisu Meiku](../../art-source/references/nso/combat/aisu-meiku-61.gif) |
| Cung S3 — Huyền Băng Tiễn | [67 — Kogoraseru](../../art-source/references/nso/combat/kogoraseru-67.gif) |

Timing là contract Combat hiện hành; một main effect/execution và ưu tiên S2 giữ nguyên. Màu Kiếm ấm/Cung lạnh là direction; tỷ lệ màu/HEX OPEN. Linh thú là nét khí/ornament, không entity. Character Pose + Weapon State + Skill VFX + Target Impact / Projectile Presentation khi cần là các vai trò riêng. Provenance NSO theo [demo policy](../00-development/tooling-and-assets.md#demo-art-policy).

Skill VFX không bake vào Upper hoặc Lower Pose Fragments; giữ one-main-action-per-cast và one-main-VFX baseline, không bắt mọi skill có nhiều VFX layers. Suppress chỉ default main weapon VFX.

#### Kiếm S1 / Thanh Phong Trảm

- **Tư thế nhân vật:** Windup ngắn → swing → recovery
- **Hiệu ứng chính:** Default slash/trail nhỏ + qi accent đủ khác novice
- **Màu và họa tiết:** Ấm, nét Mạch Ấn
- **Hiệu ứng tại mục tiêu:** Spark nhỏ đúng một landed result; NÉ chỉ glyph
- **Hình ảnh trạng thái:** Không status S1; qi ấm chỉ cosmetic
- **Thay hiệu ứng mặc định?:** Không bắt buộc; cho phép default trail làm main
- **Thời điểm:** +0,12 s; không kéo action lock
- **Asset tái sử dụng:** Swing/Grip/Tip, slash4/impact3; remote giảm sparks

<a id="kiếm-s2--liệt-dương-trảm"></a>

#### Kiếm S2 / Phần Viêm Trảm

- **Tư thế nhân vật:** Một windup gọn, swing dứt khoát, pose farm lặp sạch
- **Hiệu ứng chính:** Kiếm khí hai vệt theo nguồn Maajizangeki46, ghép thành một main execution
- **Màu và họa tiết:** Ấm, nét kiếm/ấn theo nguồn46
- **Hiệu ứng tại mục tiêu:** Tối đa3 actual landed impacts cùng phase
- **Hình ảnh trạng thái:** Bỏng thật; không biến motif nóng thành proc mặc định
- **Thay hiệu ứng mặc định?:** Có; main của skill thay default slash
- **Thời điểm:** +0,14 s; release gọn dù CD ngắn
- **Asset tái sử dụng:** Swing/Grip/Tip + qi strip4 + impact3; LOD giản motif

#### Kiếm S3 / Thiên Cương Kiếm Khí

- **Tư thế nhân vật:** Tụ rõ hơn S2 → release → hồi thế
- **Hiệu ứng chính:** Một đường qi lớn hướng primary, không collider rectangle
- **Màu và họa tiết:** Ấm, Mạch Ấn/qi đậm; không thêm summon
- **Hiệu ứng tại mục tiêu:** Tối đa5 actual impacts theo ordered set
- **Hình ảnh trạng thái:** Bỏng thật, không tăng chance
- **Thay hiệu ứng mặc định?:** Có; một main wave, không thêm DefaultSlash
- **Thời điểm:** +0,16 s; tan sau hit được
- **Asset tái sử dụng:** Reuse qi strip/impact bằng profile scale-duration; remote giữ hướng

#### Cung S1 / Linh Vũ Tiễn

- **Tư thế nhân vật:** Một draw → release; nock/muzzle đúng pose
- **Hiệu ứng chính:** Một spirit arrow trail
- **Màu và họa tiết:** Lạnh, tip/glyph nhỏ
- **Hiệu ứng tại mục tiêu:** Một actual landed impact
- **Hình ảnh trạng thái:** Không status S1; trail lạnh chỉ cosmetic
- **Thay hiệu ứng mặc định?:** Có nếu default arrow effect có sẵn; một main arrow
- **Thời điểm:** +0,12 s
- **Asset tái sử dụng:** Bow draw/Muzzle/nock, trail/impact; remote giảm hạt

#### Cung S2 / Tam Tinh Tiễn

- **Tư thế nhân vật:** Một draw/release mạnh hơn, lặp farm gọn
- **Hiệu ứng chính:** Ba spirit trails; rune ngắn/wing accent tùy chọn
- **Màu và họa tiết:** Lạnh; không ba chim/thực thể, không fan bắt buộc
- **Hiệu ứng tại mục tiêu:** Ba indices ABC/ABA/AAA; A trúng lặp vẫn ba results, không ba status
- **Hình ảnh trạng thái:** Một roll/unique landed target; status lifetime thật
- **Thay hiệu ứng mặc định?:** Có; thay default arrow, không cộng thêm ba default arrows
- **Thời điểm:** Cùng +0,12 s; không A→B→C delay
- **Asset tái sử dụng:** Reuse S1 trail + glyph, profile index aim; remote đủ ba nhịp/index cue

#### Cung S3 / Huyền Băng Tiễn

- **Tư thế nhân vật:** Draw tụ → một release → recovery
- **Hiệu ứng chính:** Một tên lạnh + một burst radius2 tại valid primary
- **Màu và họa tiết:** Lạnh, băng/Mạch Ấn; vành nổ đọc đúng2u
- **Hiệu ứng tại mục tiêu:** Primary một lần + tối đa4 secondary; Evade không wound
- **Hình ảnh trạng thái:** Freeze/Slow thật; nổ lạnh không chứng minh mọi target frozen
- **Thay hiệu ứng mặc định?:** Có; arrow/burst thuộc một skill execution, bỏ default arrow
- **Thời điểm:** +0,18 s; invalid primary không burst
- **Asset tái sử dụng:** Trail S1 + burst5 + impact3 + status chung; remote giữ vành/telegraph

**Kiếm S2 — ghép nguồn46:** review một release gọn theo timing Huyền Lộ; hai vệt hình không tạo hai action hoặc thêm hit. Giữ grip/impact/primary-proximity và so readability ở 2/4+ player; đo giờ/reuse/overdraw trước khi coi bản ghép là đạt. Không cộng thêm default slash vào main effect.

**Profile proposal tối thiểu:** SkillId → actor pose/phase mapping, sockets, main pool key, `SuppressDefaultMainWeaponVfx`, impact/status pool keys, tint/motif/scale/duration và local/remote LOD. Không per-skill controller/service mới. Main theo actionId, trail theo hitIndex, impact theo actual resultId/target life, status theo type/revision; dedup và reset pool cả phase/parent/sorting/material/life/map.

Reconnect dựng status/phase còn hiệu lực, không replay cast/impact cũ. Sorting giữ actor/weapon riêng, main FX không che Boss telegraph; một impact nhỏ/landed result, một status/type/target. Cắt remote particles/shake trước hướng đòn/actual impacts.

C0 kiểm targeting độc lập trước full VFX; minimal Kiếm S2 **và** Cung S2 có ưu tiên ngang nhau với S1/S3 tại Pha R. Khởi điểm strip4/burst5/impact3 là dải probe, không tăng 26 Logical Timeline Samples của player hay khóa tổng asset. VFX có thể retire sau damage, không giữ target/action sống để chờ fade.

<a id="mob-visual"></a>

<a id="mob-animation-theo-hành-vi"></a>

## Animation quái theo hành vi

**Đọc từ:** owner design tương ứng; bảy loại quái/bảy body rig theo World; Sương Lang đầu game giữ178, Trúc Giáp Thú Lv8 dùng131, AI profile vẫn reuse. Không ép contract 26 Logical Timeline Samples của player lên mob. Cả bảy normal đã có capability đánh xa theo World; mỗi rig phải có binding aim/release/source anchor và impact ở đích, có thể reuse Attack body.

[Bộ mob NSO đã chọn và checklist vẽ](../../art-source/references/nso/mobs/study/README.md) đối chiếu đủ roster, Bù Nhìn và Boss:0/53/178/131/134;222 cho đạo tặc Lv13,203 Đại Lực Sĩ cho khối thân/đòn nặng Lv16,218 cho đao vệ Lv20;141 Hỏa Kỳ Lân và204 U Minh Khuyển là **hai phương án hình cho cùng vai trò Boss Lv20**, chưa đổi thành hai encounter.

World đã đổi tên Lv16 thành Xích Nham Lực Sĩ, giữ cơ thể lực sĩ nặng với giáp/mạch đá đỏ; không bắt vẽ lại thành thạch linh thuần khối. Chọn hình không thêm capability. Có PNG rời, sheet đủ index, GIF sáu ô động tác và bảng thiếu; các mẫu chưa phải artwork Huyền Lộ được nghiệm thu. Ưu tiên nhiều **pose hữu ích**, không số file: atlas có nhiều pose ghép; sample lặp/offset/VFX không tương đương body raster mới.

Chase/Return có thể chung Move; Hit dùng pose phản ứng ngắn khi Idle/Move, giữ current action khi đang đánh. Review đã tách pose chết khỏi Move Sói178, chỉnh viền atlas, sửa mapping Ong134 và báo mapping sai/thiếu203/204; giữ PNG nguồn và finding riêng, không port nguyên bảng sang Unity.

**Chốt2026-11-30 cho sân thử:** Bù Nhìn dùng cùng motion chết bật lên/nảy một lần/rơi khỏi hình như normal, dùng raster Hit hiện có; bỏ riêng tư thế nằm đứng yên. Motion chỉ đọc death clock, không sửa HP60/respawn25s, identity hoặc quy tắc không có Linh Biến. Bỏng/Đóng Băng vẫn dùng đúng PNG NSO density3; được fit scale có giới hạn theo silhouette artwork Huyền Lộ để đọc rõ, không scale logical range. Tên Cung xuất phát tại giữa bow đã fit và hướng vào giữa thân hình thật, kể cả quái thấp; center trình diễn độc lập logical combat center. Cung S2/S3 dùng pose Fly Cung nhập môn khi thiếu Fly riêng, giữ projectile/VFX đúng skill; xem [audit và fitting sân](../../art-source/probes/combat-arena/nso-audit.md).

**Normal mob production direction — ART PROBE/TUNABLE:** bắt đầu bằng khoảng **5–8 unique BODY rasters** cho một visual rig đại diện, ưu tiên readability/timing/feedback. Đây không budget lock hoặc acceptance cap, không tổng cộng máy móc từng state: Idle/Move/Recovery/Death có thể reuse cùng raster. Pose cần đọc khác có thể dùng hold/offset/cue; thiếu silhouette hoặc anticipation thì thêm đúng pose thiếu.

Không đánh giá chất lượng bằng số PNG, không áp target này lên Boss.

| Presentation | Baseline để probe | Điều cần đọc |
| --- | --- | --- |
| Idle | ~1–2 unique rasters | Mob sống, facing/silhouette rõ |
| Move | ~2–3 | Nhịp chân/wing và interpolation hợp movement, không trượt quá mức |
| Attack | ~2–3 | Anticipation → release/hit → recovery; timing theo action clock, không theo số hình |
| Hit | Pose phản ứng ngắn khi Idle/Move nếu có; trong action giữ pose + flash/impact | Không stun/reset action hoặc stride; clock nền vẫn chạy |
| Death | ~1–2 hoặc reuse phản ứng + bật/nảy/văng/rơi visual | Đọc là đã chết, khác Hit; không quyết loot/respawn |

**Ít raster vẫn cần feedback tốt:** giữ silhouette và anticipation rõ, facing/mirror đúng, movement interpolation, hold/recovery ngắn hợp phase, hit flash, recoil visual nhẹ, landed impact/VFX/âm thanh và death bật/nảy/văng rõ trước khi tăng nhiều body images. Không làm art unreadable để đạt số; hitstop/crit shake/material-specific audio vẫn DEFERRED theo Runtime.

Environment movement và UI clarity hỗ trợ cảm giác pixel 2D hiện đại, không đổi sang HD/skeletal-heavy hoặc shader showcase.

Một mob mới cần gameplay MobDefinition theo World/Runtime, body rasters/palette và [Mob Visual Definition](../02-technical/gameplay-runtime.md#mob-visual-definition) để bind Idle/Move/Attack/Death, optional Hit, facing, anchors và optional projectile/VFX. NPC giữ full-body/simple animation riêng, không player modularity/26 samples.

Unity implementation chọn AnimationClip/Animator, SpriteSequence nhỏ hoặc visual player đơn giản theo complexity; exact classes OPEN, không custom general-purpose frame/atlas engine.

Linh Biến mặc định reuse normal body/animation + aura/sigil/name; tint hoặc restrained visual scale chỉ sau clearance/pixel/readability probe, không duplicate rig/strip Linh hoặc scale gameplay geometry. Quái thường gốc: reuse Attack với anticipation→release→recovery đọc rõ rồi phóng **đầu vàng g99 + dư ảnh lưu tại vị trí cũ**, kích thước tùy con; không đứng im phát đạn hoặc thu nhỏ đầu theo tuổi trail.

Đã bỏ lựa chọn đầu trắng. Đây là cách phối lại asset trail NSO đã được chọn cho game, không nhận là binding nguyên bản. Mẫu lấy từ Boss NSO làm normal: giữ động tác gốc, đặt mảnh attack VFX/impact tại người ở xa; không ép projectile chung. VFX bake không tách được, tay/chân/vũ khí và aura theo thân; mảnh FX riêng phải kiểm anatomy/anchor/timing/lớp trước khi chuyển.

Pose chỉ có FX phải giữ body hợp lệ ở caster, không để mob biến mất. [Bộ gần/xa đủ roster và bảng mảnh](../../art-source/references/nso/mobs/study/README.md#ranged-mapping) gồm bảy normal và hai PA Boss, giữ finding nguồn và binding game riêng.

Bộ GIF gần/xa và cách phối đạn/VFX đã được người dùng duyệt làm reference ngày2026-11-07; đây chưa là artwork tự vẽ hoặc nghiệm thu runtime; [P05/P06/P05R](../04-production/playtest-and-balance.md#map-mob-vfx-validation) vẫn cần evidence Unity/camera/clock.

### Boss là dependency art bắt buộc ngoài bảng bảy rig

design owner có một Cự Thú, basic + Nham Trảo + Địa Chấn + ba vùng Nham Thạch Rơi + Cuồng Mạch. Không được bỏ Boss khỏi scope chỉ vì checklist nhấn normal mob. Kịch bản **PROBE/OPEN, bespoke theo telegraph/action/readability, không áp normal mob 5–8 raster:** Idle 4 + Move6 + Basic/Claw4 dùng chung motion + Slam4 + Cast4 + Death6 = **28 hình**, thêm Roar4 **tùy chọn** =32.

Move6 chỉ cần nếu reposition có đi; bốn frame death sẽ rẻ hơn nhưng thân lớn sụp dễ thiếu trọng lượng, sáu là probe có lý do. Claw khác basic bằng telegraph/config, chỉ redraw nếu silhouette không phân biệt được.

Canvas Boss **OPEN** theo kích thước world cần đánh/né; giữ PPU theo [contract](#art-integration), thử canvas 384/576 px theo room thay vì phóng to ảnh player để giả Boss. 28 frame Boss không ngang cost 28 frame player: diện tích, cleanup và telegraph QA lớn hơn. Ba telegraph shape: cone, ground AoE, landing zones; vùng đá dùng cùng shape ba lần, không ba asset riêng.

Địa Chấn phải báo vùng nhảy né, landing zones không ám chỉ double-hit overlap.

Cuồng Mạch tint/glow/roar feedback theo ngưỡng server; không chen Roar animation làm ngắt action/telegraph hiện tại hoặc thêm stun/lock. Nếu không có khoảng rảnh để roar, dùng accent/âm thanh và giữ pose chính. Boss Slow giữ telegraph/action đã start nguyên tốc độ; Dư Ảnh chỉ đổi tên per viewer, không rig/entity/phase mới.

<a id="mob-nhận-damage-khi-đang-action"></a>

## Quái nhận sát thương trong lúc hành động

**Đọc từ:** owner design tương ứng; damage không đồng nghĩa stun. Reaction là lớp presentation có ưu tiên: **Death > CC authoritative > action đang chạy > locomotion**, impact/flash có thể chồng lên lớp chính.

| State lúc bị hit | Main animation | Feedback đề xuất | Không được làm |
| --- | --- | --- | --- |
| Idle | Cho phép pose Hit ngắn rồi về đúng current phase | Pose phản ứng + impact/flash; recoil visual nhỏ | Tự thêm cooldown/stun hoặc giữ mặt khóc như mob sống |
| Move/Chase | Clock Move tiếp tục dưới pose Hit ngắn; hết Hit về pha hiện tại | Pose phản ứng + flash/impact; offset sprite nhẹ, nhanh về 0 | Reset stride mỗi hit hoặc tự đẩy root từ presenter |
| Melee windup/Attack | Giữ windup/hit/recovery và facing khóa | Impact + flash; mặc định bỏ recoil nếu làm lệch telegraph | Attack→Hit→Attack restart, trễ hit hoặc bỏ hit vì client đổi animation |
| Ranged aim/release | Giữ aim pose, hand/socket và projectile spawn phase | Flash/impact không dời muzzle | Spawn thêm đạn khi animation quay lại release; tự retarget theo attacker |
| Recovery | Giữ recovery đến mốc authoritative | Recoil visual chỉ nếu không che return pose | Cấp đòn kế sớm vì Hit clip ngắn |
| Frozen thật | Cancel pending action theo server; giữ pose ngắt dưới overlay băng | Freeze entry/tan; hết CC về state mới của server | Resume windup cũ rồi phát pending hit đã bị hủy |
| Boss/PvP Slow | Main action giữ nguyên thời gian | Lam mờ/status icon theo expiry | Dùng Hit/ice-block hoặc giảm animation tốc độ action |
| HP 0/Death | Terminal death pose, clear status theo server | Hit cuối gọn dẫn vào Death, bỏ Hit dài | Cố phát nốt hit/spawn chưa giải quyết hoặc đợi Hit clip xong mới chết |

Hit pose thử 100–200 ms khi Idle/Move, không là stun; không có pose phù hợp thì flash/impact trên current. Flash thử 60–100 ms; giật hình nhẹ 1–2 px/60–120 ms chỉ trên visual khi không sai hướng đòn. Quá ngắn khó thấy, quá dài giống stun và tăng nhấp nháy; số này **TUNABLE**, không dừng clock gameplay. Hitstop/crit shake/âm theo vật liệu DEFERRED.

Packet nhiều hit có thể giảm cường độ flash lặp nhưng giữ từng result; không reset action clock.

**Nhóm trưởng chốt2026-11-12:** landed hit lên quái thường có cú lùi vị trí nhỏ như NSO theo [luật combat](../01-design/combat-and-character.md#focus-input), không còn chỉ flash đứng yên. Authority dịch root trong WalkRegion; presenter theo root và giữ pose/action clock, không tự knockback. Recoil này không áp lên player/Boss. Máu văng dùng bộ nguồn `/e/sp0..2` density3, ba hình/6 tick30Hz (~0,20s), bay4px gốc theo hướng đánh và lên1px/tick từ vị trí chạm; không phát cho Evade. Source vẽ splash sau mobs, trước player local; impact/skill FX vẫn giữ layer riêng. Kiếm basic dùng contact effect50 từ demo Art (Small997→288), bottom-center ở chân mục tiêu, layer trên actor; nhịp/import/provenance theo [source record](../../art-source/mobs/nso-probe/source.md). Effect49/ảnh1013–1016 là effect khác, không thay cho splash đỏ hoặc impact Kiếm. Player trúng thường dùng Hit21 ngắn khi locomotion; đang action giữ đòn. Sân thử không tô đỏ/trắng/đen thân actor: nhánh nguồn local đã kiểm vẽ pose+splash, chưa có bằng chứng tint landed-hit. Hit21 phải bind đầu `hit` cùng anchor Art, không dùng đầu Action; mẫu không có carry placement thì ẩn vũ khí, không vẽ ở tọa độ0. Chết theo ngoại lệ probe hiện hành bên dưới.

<a id="mob-death-lifecycle-và-corpse"></a>

## Hình ảnh quái chết và xác quái

**Đọc từ:** owner design tương ứng, owner kỹ thuật tương ứng. Respawn normal/Linh hiện tính **deathUtc+25 s**, không tính từ lúc corpse tan hoặc DB ACK. Body không gây contact damage/blocking hiện hành; corpse càng không được tạo chướng ngại mới.

**Giả định review A15 cho bảng/ví dụ dưới:** đặt `t0` ở lethal HP 0 và giả định `deathUtc=t0` để thử ACK trễ; chưa khóa API/event/timestamp capture hoặc thời điểm release Linh cap ở terminal-pending.

Invariant đã có là không reward/respawn trước finalize, và corpse không reset deadline. [Technical gate](../04-production/playtest-and-balance.md#pending-ordering-probes) phải kiểm/chốt các chi tiết này trước production lifecycle; presentation terminal trước ACK vẫn là proposal.

| Mốc | Gameplay / persistence | Presentation đề xuất |
| --- | --- | --- |
| Hit cuối/HP 0 tại t0 server | Terminal-pending; loại khỏi target/hurtbox queries, dừng AI/threat action, cancel pending hit/spawn; chụp ledger/deathID/generation | Last impact ngắn dẫn thẳng Death; bỏ Hit clip dài, clear status đang phủ thân. Phải có terminal state server, không client tự đoán chết |
| Chờ commit | Không nhận hit, không reward/loot/quest success và không respawn; payload giữ bất biến | Có thể chạy Death theo terminal state; đây là **đề xuất bổ sung event presentation** cho Technical, không publish reward sớm. Lỗi kéo dài dùng thông báo gián đoạn chung |
| ACK death transaction | Finalize reward/loot/credit một lần; deadlines vẫn từ t0 | Loot hiện ở điểm death hợp lệ, không chờ Death animation. Banner Boss/quest success chỉ sau ACK |
| Normal death visual | Entity gameplay terminal; corpse chỉ là hình có lifetime riêng | Reuse pose phản ứng/chết: bật lên → nảy nền/thềm một lần → văng/rơi ra ngoài vùng nhìn. Giữ alpha khi di chuyển, không đứng tại chỗ rồi mở dần/mờ dần |
| Visual rời khung / cleanup | Không đổi deadline, contribution, pickup ownership | Trả visual pool khi kết thúc đường bay/lifetime có chặn; không cần corpse hold normal. Tham số quỹ đạo/thời gian là PROBE/TUNABLE, không thêm physics gameplay |
| Slot tới hạn | Spawn life mới nếu death đã finalize và map lifecycle cho phép; ID/generation mới | Không reuse corpse như mob sống bằng bật hurtbox trước reset. Old callback không gắn vào life mới |

Normal dùng đường chuyển động có đủ pop/bounce/exit để nhận ra terminal, không khóa giây từ GIF review100 ms/sample.

Offset chỉ trên visual branch, mirror cả hướng văng; lifetime có chặn dù camera/địa hình không thấy được exit. [Finding NSO](../../art-source/references/nso/mobs/study/README.md#source-hit-death) phân biệt nhánh bật–nảy/rơi khỏi map với dynamic-spawn xóa sớm; không port thuật toán/cờ spawn thành rule Huyền Lộ. **Dummy:** Break nứt/gãy/rơm tại chỗ.

**Boss:** bespoke sụp chết, có thể hold2–4 s để thấy kết thúc, OPEN; không dùng mặc định pose10 vì source còn sai/thiếu. Không đổi respawn15 phút/pile90 s hoặc bắt player chờ art.

ACK tới t0+30 s thì deadline 25 s đã qua: chỉ được spawn sau finalize theo rule due-slot, không đặt lại 25 s từ ACK và cũng không spawn trước commit. Nếu loot đã mất phần lifetime khi ACK trễ, không tự reset owner/expiry windows bằng animation; đó là dependency reliability cần QA, không art tự bù. Nếu technical muốn định nghĩa deathUtc khác t0, phải chốt/sync rõ trước implementation.

**Flying normal death:** dùng pose phản ứng/mất wing, bật→rơi→nảy nền/thềm→văng/rơi **visual-only** ra khung như ground. Author floor/ledge phục vụ hình khi có; nếu dưới là hố/khác tầng, dùng đường rơi có lifetime chặn, không tan tại chỗ làm baseline. Không thêm Rigidbody corpse, collision loot hoặc hurtbox rơi qua player.

Vị trí loot do server author/resolve điểm pickup đứng được; nếu hiện chưa có ground projection, ghi **OPEN A08**, không client raycast tự đổi vị trí loot đáng tin. Test Ong chết trên cầu, mép vực, giữa các tầng; loot không nằm ở điểm Kiếm không thể tới.

<a id="player-shadow-death"></a>

<a id="player-death--shared-shadow-form"></a>

## Nhân vật chết và hình bóng dùng chung

**STRONG DIRECTION, chỉ player:** authoritative lethal/dead state → bật/giật nhẹ visual → rơi → bóng đen có đôi mắt → mắt/bóng nhấp nháy → chờ revive/về làng hoặc transition tương ứng. Pop/fall reuse Hit/Jump/Fall hợp lệ; không death sheet riêng Kiếm/Cung, không corpse sprite đủ đồ.

**Ngoại lệ probe do nhóm trưởng chốt2026-11-12:** khi chưa có art bóng đen được vẽ/duyệt, giữ P21 thân+đầu Hit đúng `art/characters/player`, nảy lên rồi rơi về anchor; không dùng bóng đen ellipse tạm. Đến đất giữ pose với alpha0,55–0,75 nhấp nháy nhẹ; ẩn carry/action weapon, không kiếm bay rời actor. Nhịp nguồn state5:7 tick đi lên rồi hội tụ1/4 khoảng cách mỗi tick30Hz; khoảng ngang không được tự bịa từ hướng hit. Phase/offset chỉ presentation; không thay gameplay death/revive. Hướng shared shadow dài hạn dưới đây vẫn chờ art, không coi pose hold tạm là art cuối.

Khi vào shadow, ẩn Head, Upper, Lower và Weapon Visual Sets, chỉ giữ visual chung; một shadow + eyes overlay hoặc composite blink là lựa chọn PROBE. Hình cụ thể, biên độ/thời lượng, blink, thời điểm shadow biến mất và respawn visual đều OPEN/TUNABLE.

**PROPOSAL đồng bộ tối thiểu:** renderer đọc player terminal/dead state có identity/life-generation, MapId, vị trí và mốc clock authority; offset pop/fall chỉ trên VisualRoot, không Rigidbody/knockback/collider hay dịch gameplay root. Giữ death anchor/camera tại vị trí authority theo recovery policy, không follow offset bật lên. Một visual phase track đủ, không thêm gameplay state machine.

Duplicate/stale event không replay pop; late viewer/reconnect đã dead đi thẳng phase hiện tại/shadow. Revive/map/life mới reset offset/visibility/timer và bỏ callback đời cũ. Schema/event cụ thể theo [Runtime presentation spike](../02-technical/gameplay-runtime.md#presentation-data), không tự mở transaction hoặc timer hồi sinh mới.

**Gameplay giữ nguyên:** death anchor/quan sát phải còn tới revive/về làng; không áp auto-fade/despawn normal lên player. Shadow có thể chỉnh visibility nhưng không xóa actor/dead state, HUD hay lựa chọn hồi sinh.

Corpse Boss contributor ≥10% còn trong area vẫn hợp lệ theo design owner, không pickup tới khi sống. [Recovery policy](../02-technical/online-and-persistence.md#profile-authority) quyết vị trí corpse/SafeAnchor; trạng thái corpse art không quyết định quest eligibility. PvPDefeated dùng kết thúc trận, không mở lựa chọn Hồi Sinh Phù/PvE death.

**Player chết vẫn quan sát mục tiêu:** theo [Combat & Character — CombatFocus](../01-design/combat-and-character.md#focus-input), death hủy PendingCast/buffer/approach và khóa combat input, nhưng không tự xóa focus. Marker, mini HP và HUD tên/cấp/current-max HP vẫn cập nhật khi người khác đánh target còn sống, đúng life/generation/MapId và trong retention range.

Target chết/despawn/đổi đời, MapId không hợp lệ, vượt vùng giữ hoặc Esc/chọn đích khác mới xóa/thay focus.

Mob hồi sinh cùng SpawnSlot không kế thừa HUD life cũ. Hiển thị này dùng state authority, không camera corpse tự giữ GameObject đã tái dùng.

## Bù Nhìn dùng chung tutorial và training

**Đọc từ:** [Q3/Q6 owner](../01-design/quests-and-narrative.md#quests-story). Dummy dùng cùng prefab/pool/lifecycle; HP, placements, respawn và credit theo quest owner, không tạo identity tutorial/training riêng. Art kiểm silhouette, impact/death và contention trước thêm pose.

| Nhu cầu | Kiểm baseline | Recommendation / trade-off |
| --- | --- | --- |
| Q3 Lv 3/Khuyết Nhận Kiếm | ATK suy ra: 12+1,2×2+0,7×4+10=27,2; HP 60 khoảng ba landed normal nếu DEF thấp. DEF/EVA dummy chưa ghi đủ | Giữ HP 60 cho probe Q3; author rõ DEF/EVA, không lấy ngầm từ mob bất kỳ. TTK tùy miss/DEF, chưa claim chính xác |
| Q3 bốn kills / năm placements | Ba điểm chính + hai phụ cùng Bù Nhìn; bốn valid life kills đủ, giết lại slot respawned vẫn tính | Không bắt kill bốn IDs khác nhau hoặc chờ respawn; giữ HP60/timer25s baseline, đo online contention trước đề nghị đổi timer |
| Player level cao quay lại | Lv 20 Common III cân bằng ATK 91,6 có thể one-shot60; không đủ test nhiều action/status liên tục | Đủ xem per-hit damage và đúng weapon/cast; không hứa DPS Meter hay test rotation dài P0. Không tự tăng HP làm Q3 dài |
| N player cùng đánh | Một shared HP/life và ledger; one-shot của người mạnh có thể chiếm toàn life; Q3 không dựa last hit | Server serialize damage/death/respawn, credit từng requester ≥20%; HUD không báo đã hạ nếu chỉ nhìn người khác đánh. Nhiều slot/respawn nhanh giảm chờ, không đảm bảo mọi requester credit cùng life |

**Visual tối thiểu:** Idle 1 (dáng tĩnh), Hit2 (cong→bật lại), Break3 (nứt→gãy→đống rơm), dùng frame cuối làm corpse = **6 hình nếu đều khác**. Ít hơn Break dễ giống despawn, hơn hai Hit chỉ làm lắc mượt không dạy mechanic mới. Dummy không Run/Attack; Hit không dừng server action của player. Repeated hit reset/cộng lắc phải clamp, không lắc tới che body/HP bar.

Có HP/name, damage/Crit/NÉ cùng pipeline; Death/Break terminal rồi respawn như life mới, không reward vật phẩm/EXP.

**A07:** năm placements đã là direction hiện hành, không còn quyết định ba hay năm. HP60/respawn25s giữ baseline; DEF/EVA, khoảng cách và contention còn cần đo. Chạy bốn kills không mandatory wait, Q6 S1/Food refill/full-MP reject vẫn turn-in được, contextual Bình MP tutorial riêng và người mạnh cùng yard trước đề nghị đổi timer.

Adaptive HP/personalized Dummy không được thêm P0; rotation test sâu dùng fixture dev có nhãn, không thêm loại Dummy player-facing.

<a id="art-timing"></a>

<a id="timing-presentation-và-vai-trò-skill"></a>

## Nhịp trình diễn và vai trò từng kỹ năng

[Nhân vật và chiến đấu](../01-design/combat-and-character.md#class-combat) sở hữu cadence/MP/CD hiện hành. [Kiểm thử và cân bằng](../04-production/playtest-and-balance.md#current-balance-probe) giữ protocol đánh giá; animation/VFX không quyết nhịp gameplay.

Art author **chuẩn bị → phát/trúng đòn đúng mốc authority → hồi thế**. Tách interval/CD/action lock khỏi thời gian tên hình ảnh bay và VFX tan. Attack3/Skill4 là số Logical Timeline Samples, dùng duration/hold của timeline để resolve PoseKeys khớp clock; không ép gameplay chạy theo FPS sprite đều. VFX có thể tan sau actor về Idle; recovery chuyển ở biên action hợp lệ, bỏ frame không tạo hit thêm.

CURRENT minimal Kiếm/Cung ở Pha R; Cung S1/S2 draw/release/travel phải thử sớm. S3 dùng fixture hẹp ở gate mở rộng.

Role và MP/CD ở [Combat owner](../01-design/combat-and-character.md#class-combat). Art cần làm S1/S2 đọc được khi dùng thường xuyên và S3 có signature; không kéo dài lock để chạy hết clip.

**S2 là ưu tiên hình ảnh tần suất cao (High-Frequency Visual Priority):**
Trong vòng lặp chơi thực tế, chọn S2 rồi bấm Execute liên tục là cách đánh phổ biến nhất để dọn bãi. Do đó, **animation của S2 (Phần Viêm Trảm / Tam Tinh Tiễn) phải được đầu tư tư thế chuẩn bị (windup/draw), thời điểm phát đòn (release) và cảm giác trúng đích (impact) cực kỳ rõ ràng, dứt khoát và sướng mắt**, không được coi S2 là kỹ năng phụ mà dồn hết công sức sang S3. Animation của S2 phải gọn ghẽ, không vẽ động tác giật/khựng dài làm kẹt cảm giác ra đòn.

Art/icon tái dùng motif/pose nhưng ba entry và sáu SkillIds độc lập. Pose Attack/Skill là ngôn ngữ hình ảnh, không đồng nghĩa S1 là Attack mặc định. Status được thử bằng fixture có chủ đích, không đổi chance để dễ thấy. Bow range/kite là lợi thế hợp lệ; thay đổi HP sau nhập phái và chỉ số gear đọc design owner, Art không tự cân HP hoặc giảm VIT của Cung.

<a id="map-visual"></a>

<a id="kiến-trúc-visual-map"></a>

## Hình ảnh thế giới và bộ cảnh quan

**Đọc từ:** owner design tương ứng, owner kỹ thuật tương ứng. Năm farm + ba support roots là **tám bố cục**, không tám tileset mới. Giữ ba họ chất liệu `Forest / Mountain / Ancient` và các ID/folder kỹ thuật ổn định; từng map có dấu mốc và tuyến đi riêng.

**Hướng cảnh quan theo [bản sắc đã duyệt](#visual-perspective):** kiếm hiệp–tiên hiệp ngang hàng, cảm hứng Việt Nam, không khóa triều đại/trang phục lịch sử. Sắc thái **dân dã có võ học và linh khí → hiểm trở → huyền bí**: gỗ/tre, mái ngói cong vừa phải, học viện/võ đường/sơn môn, cầu/cổ đạo, lò rèn, khe/thác, vách núi, cổng/bia/linh văn và trấn ấn.

Vân Khê Thôn vẫn có chất làng bản, không biến toàn game thành thuần nông thôn. Dùng lại địa hình, kit công trình nhỏ, mob rigs, palette quái, male modular rig và motif VFX; không thêm environment family, tileset riêng từng map hoặc hàng chục công trình độc nhất.

| Environment Family | Sắc thái văn hóa và cảnh quan sơn cước | Bản đồ áp dụng & Kế hoạch tái sử dụng |
| --- | --- | --- |
| **Family 1 — Làng / nương / tre / rừng ẩm** | Gỗ mộc, mái lá/ngói giản lược, hàng rào tre, đồi nương đất đỏ pha cỏ xanh, suối mát; gợi không khí làng bản vùng cao Việt Nam. | **Vân Khê Thôn, Sương Hoa Nguyên, Trúc Ảnh Lâm:** Dùng chung structural kit gỗ/tre, chỉ đổi palette và biến thể cây cối. |
| **Family 2 — Núi / vách đá / thác / xích nham** | Vách đá vôi dựng đứng, đèo bậc hiểm trở, thác nước trắng xóa, chuyển tiếp sang các phiến sa thạch đỏ khô cằn. | **Bạch Vân Nhai (đá xám lạnh, thác nước) và Xích Nham Cốc (đá đỏ ấm, khe nứt):** Cùng chung bộ kết cấu đá khối bậc solid, khác biệt về màu sắc và ánh sáng. |
| **Family 3 — Phế tích cổ / trấn ấn / Huyền Môn** | Phế tích đá tảng nguyên khối rêu phong, bia đá mang hoa văn Mạch Ấn cổ xưa, tàn tích cổng phong ấn thâm u. | **Cổ Ấn Cấm Địa và các khu cấm địa phong ấn:** Dùng chung bộ đá cổ (`ancient ruin kit`) và hoa văn ấn khắc; không vẽ riêng mỗi khu vực. |

**Tên và chữ trong hình:** theo [World](../01-design/world-and-content.md#world-names), [Items](../01-design/items-and-economy.md#gear-economy) và [Combat](../01-design/combat-and-character.md), tránh tạo catalog tên thứ hai trong artwork. Hán-Việt của quái/cổ vật/địa danh cổ hợp thế giới; signage dịch vụ dùng lời gần gũi. Không đổi display name tốt thành tên tầm thường hoặc thêm Thiên/Thần/Đế/Tôn để gây vẻ lớn lao.

Nếu sau này đổi display name, giữ stable internal ID; không đổi folder/definition chỉ vì tên hiển thị.

| Nhóm | Nội dung/đơn vị production | Unity/presentation và reuse |
| --- | --- | --- |
| Background | Silhouette xa, trời/núi/rừng/phế tích; mảng nền theo family | Sprite lớn hoặc BackgroundTilemap không collider; giảm contrast, reuse palette/crop. Parallax phụ nếu camera cần, không framework riêng |
| Terrain Kit | Mặt trên/fill/cạnh/góc của khối solid; one-way thuộc kết cấu riêng | Collision solid/platform tách; cấu trúc nối dùng chung, texture ba họ khác |
| Decoration | Cỏ/trúc/đá vụn/cột đổ/biển đường | Sprite/prefab cụm; đặt sparse trong combat lanes, không collider vô cớ |
| Structural/Full Assets | Cầu/mái/cổng/tầng phế tích/lò rèn/ấn | Một visual nhiều mảng nhưng chỉ vài collider surfaces; các mục liên quan |
| Animated Environment | Thác/nước/lửa/khói/lá/bụi | Sprite loop/animated tile/ParticleSystem/static overlay theo các mục liên quan |
| Foreground | Cành, mỏm đá viền camera, lớp nước trước chân | Riêng layer/order và vùng occlusion; không che telegraph/name/loot |

<a id="map-editor-workflow"></a>

### Dựng visual map bằng Unity Editor

**Production direction:** mở Scene View/Inspector trên MapRoot; import terrain thành Unity Tile assets, chọn Tile Palette và active Tilemap đúng role, paint/erase/replace, rồi nhìn camera gameplay để sửa cạnh/contrast/occlusion.

Ground/Solid, Platform/OneWay, Background/Foreground, decor/water và markers dùng [Runtime pipeline/validation](../02-technical/gameplay-runtime.md#map-authoring-pipeline); không author client/server hai lần hoặc nhập tile matrix/YAML làm workflow chính.

Palette không quyết Solid/OneWay: semantic layer/data/collider vẫn theo owner; tile import/collider configuration phải được kiểm. [Unity Tile Palette](https://docs.unity3d.com/6000.3/Documentation/Manual/tilemaps/tile-palettes/tile-palette-editor-reference.html) mô tả thao tác paint/edit Scene View, không thay design contract.

Artist chuẩn bị một kit nhỏ có top/fill/edge/corner và structural one-way cue đủ cho representative room; designer đặt spawn/regions/NPC/exits/landmarks bằng GUI, Validate và Bake/Refresh nếu architecture đã chọn cần bake. Preview và [P08/P09 round-trip](../04-production/playtest-and-balance.md#map-mob-vfx-validation) kiểm cosmetic replacement không đổi gameplay geometry ngoài semantic edit.

Exact names/hierarchy/editor window OPEN; nhân ba family sau evidence và gates ở Roadmap.

**RuleTile / custom brush / auto-tiling = TOOL PROBE/OPEN:** có thể chọn top/fill/edges/corners/cosmetic variants khi paint khối để giảm placement; không âm thầm chọn Solid hay OneWay hoặc thêm semantic collider theo ảnh. Không package dependency bắt buộc; thử sau room cơ bản chạy được, giữ diagnostics/manual readability review.

### Visual Bible chi tiết cho 8 bản đồ logic

Mỗi bản đồ sở hữu một bộ nhận diện hình ảnh (Visual Identity) rõ rệt, gắn liền với nhịp độ gameplay và tiến trình cảm xúc của người chơi từ **gần gũi có võ học → hiểm trở cheo leo → huyền bí cổ xưa**:

[Recommend NSO theo từng vùng](../../art-source/references/nso/maps/overview/README.md) có ba nguồn bổ trợ cho mỗi map và bảng riêng về nham cảnh/cấm vực u ám/kiến trúc độc đáo. Map **111 — Lôi đài** là mẫu chính để nghiên cứu sân tỷ thí; không chọn các dạng mê cung. Đây là bộ tham khảo đang thẩm, chưa là bố cục game đã duyệt. Nham cảnh là phương án so thêm, chưa thay hướng Xích Nham Cốc bên dưới.

#### Vân Khê Thôn — Hub bình yên & Bờ cõi sơn cước

- **Environment Family:** Family 1 — Làng / nương / tre / rừng ẩm (`Forest`).
- **Tone & Mood:** Thanh bình, mộc mạc, gần gũi, khơi gợi cảm giác thân thuộc của một bản làng vùng cao Việt Nam.
- **Palette gợi ý — PROBE:** Gỗ mộc ấm áp (`warm timber`), xanh xám lá xô thơm (`sage green`), đá xám tự nhiên (`gray stone`), vải gai lanh màu ngà (`cream linen`), ngói xám xanh nhạt (`muted teal roofs`).
- **Ánh sáng & Thời gian:** Ban mai hoặc xế chiều ấm áp, nắng xiên nhẹ qua rặng tre và tán cây rừng; không khí trong lành, sương mỏng tan dần.
- **Landmarks & Hình khối:** Nhà gỗ mái lá/ngói mộc, hàng rào tre, bảng gỗ chỉ đường, sọt dược thảo phơi khô của Yên Thảo, lò rèn rực lửa than của Bách Luyện, hòm gỗ nhà kho của Mộc An. Tuyệt đối không vẽ thành kinh thành lộng lẫy hay phố xá đồ sộ.

#### Thanh Trúc Viện — Huấn luyện nhập môn & Điện Nhập Phái
- **Environment Family:** Family 1 — Làng / nương / tre / rừng ẩm (`Forest`).
- **Tone & Mood:** Trang nghiêm, chuẩn mực, khơi dậy tinh thần rèn giũa võ học sơn cước.
- **Palette gợi ý — PROBE:** Gỗ sáng thanh nhã (`pale wood`), đá thanh xám nhạt (`pale stone`), cờ ngọc bích mờ (`muted jade banners`), vải lanh trắng ngà.
- **Ánh sáng & Không khí:** Ánh sáng rọi đều, rõ ràng, không có góc tối mập mờ, tối ưu cho việc quan sát thao tác nhân vật.
- **Landmarks & Hình khối:** Tuyến nhảy gờ đá (`HV_JumpLedge`), giàn ván gỗ mỏng (`one-way platform`), sân tập Bù Nhìn rơm (`HV_DummyYard`), và khu vực Điện Nhập Phái (`HV_ClassHall`) với hai giá vũ khí Kiếm/Cung đại diện cho hai phái được bố trí bình đẳng, dễ thấy (bố cục tả/hữu là đề xuất blockout).

<a id="đài-luận-võ--đấu-trường-1v1-pvp"></a>

#### Luận Võ Đài — Đấu trường 1v1 PvP
- **Environment Family:** Family 1 — Làng / nương / tre / rừng ẩm (`Forest`).
- **Tone & Mood:** Căng thẳng, tập trung cao độ, mang tinh thần thượng võ thuần khiết.
- **Palette gợi ý — PROBE:** Nền đá xanh xám phẳng lặng (`slate gray`), gỗ sẫm màu, cờ hiệu truyền thống đỏ thẫm pha vàng mờ.
- **Ánh sáng:** Nắng rọi trực tiếp vuông góc xuống sàn đấu, tạo bóng đổ ngắn sắc nét, giúp đọc silhouette, mục tiêu, hướng ra đòn và telegraph; ánh sáng không biểu diễn collider damage.
- **Cấu trúc:** Sàn đấu đá tảng trực giao phẳng phiu, sạch bóng chướng ngại vật; phông nền là hàng rào gỗ mộc và rặng núi xa; không có khán đài ồn ào hay màn hình công nghệ.

<a id="sương-điền-lv-15--đồi-nương-bậc-thấp--suối-cạn-sương-mai"></a>

#### Sương Hoa Nguyên (Lv 1–5) — Đồi nương bậc thấp & Suối cạn sương mai
- **Environment Family:** Family 1 — Làng / nương / tre / rừng ẩm (`Forest`).
- **Tone & Mood:** Thoáng đãng, hoang sơ nhẹ nhàng, bước chân mở đầu đầy hiếu kỳ.
- **Palette gợi ý — PROBE:** Cỏ xanh non mát mắt (`cool grass`), đất nương nâu đỏ ấm (`warm dirt`), đá xám viền rêu, sương mù lam nhạt (`fog blue`).
- **Ánh sáng & Không khí:** Sương mai bảng lảng trôi trên mặt suối cạn, ánh mặt trời le lói qua tầng sương.
- **Landmarks & Hình khối:** Đồi đất cỏ với chuỗi bậc thấp tạo cảm giác thoải khi nhìn tổng thể, dòng suối cạn nước nông, vạt nương hoang; bãi Nấm Yêu lúp búp ven bờ suối và bầy Sương Lang xám tro rải rác trên đồi cỏ. Dải vào an toàn 6–8 u tại cửa làng thoáng đãng.

#### Trúc Ảnh Lâm (Lv 5–10) — Rừng trúc u tịch & Cầu gỗ đa tầng
- **Environment Family:** Family 1 — Làng / nương / tre / rừng ẩm (`Forest`).
- **Tone & Mood:** U huyền, tĩnh mịch, bắt đầu cảm nhận rõ mối đe dọa từ tà khí Linh Biến.
- **Palette gợi ý — PROBE:** Rừng trúc xanh ngọc bích sẫm (`jade green`), rêu ẩm xanh đen (`dark moss`), sương rừng lam biếc (`blue mist`), gỗ cầu đẫm nước (`damp timber`).
- **Ánh sáng & Không khí:** Ánh sáng lốm đốm tán xạ qua kẽ lá trúc dày đặc; hơi ẩm bốc lên từ lòng thung lũng rêu phong.
- **Landmarks & Hình khối:** Cầu gỗ giàn ván mỏng vắt ngang vực đá, trụ Trấn Ấn cổ bị nứt rỉ vệt trọc khí tím dưới chân cầu (`TA4_BrokenSeal`), những Trúc Giáp Thú giáp xanh xám ẩn hiện dưới bóng trúc và đàn Huyền Nhãn Phong bay lượn trên cao.

#### Bạch Vân Nhai (Lv 8–13) — Vách đá thác nước & Đèo mây nhiều bậc cao độ
- **Environment Family:** Family 2 — Núi / vách đá / thác / xích nham (`Mountain`).
- **Tone & Mood:** Hùng vĩ, hiểm trở, gió núi lồng lộng, lạnh lẽo và choáng ngợp.
- **Palette gợi ý — PROBE:** Vách đá vôi xám lạnh (`pale gray-blue rocks`), bọt thác nước trắng xóa (`white water foam`), bụi cây lá kim cằn cỗi (`muted green shrubs`), biển mây trắng bồng bềnh.
- **Ánh sáng & Không khí:** Hơi nước mịt mù bắn ra từ chân thác, ánh sáng núi cao trong vắt nhưng lạnh lùng.
- **Landmarks & Hình khối:** Bố cục blockout tham khảo khoảng 3 tầng thềm đá solid (TUNABLE, không khóa số tầng) ôm sát vách núi; thác nước đổ ầm vang ở trung tâm; hốc hang đá nơi Đoạt Mạch Tặc dựng lều trại cướp bóc; mỏm đá cụt nhìn ra biển mây bao la.

#### Xích Nham Cốc (Lv 12–17) — Hẻm sa thạch đỏ & Mạch ngầm phong ấn
- **Environment Family:** Family 2 — Núi / vách đá / thác / xích nham (`Mountain`).
- **Tone & Mood:** Khô cằn, khắc nghiệt, nóng bức, báo hiệu trung tâm của sự biến động mạch đất.
- **Palette gợi ý — PROBE:** Sa thạch đỏ sắt (`iron red`), đất hoàng thổ (`ochre`), đá phiến tối màu (`dark slate`), đồng rỉ mờ (`muted copper`), bóng đổ lam bụi (`dusty cyan shadow`).
- **Ánh sáng & Không khí:** Không khí oi ả, bụi đá đỏ cuốn theo gió rít; khe nứt khoáng mạch ngầm phát ra ánh sáng ấm nóng kỳ dị (tuyệt đối không vẽ dung nham núi lửa).
- **Landmarks & Hình khối:** Hẻm núi sâu với bố cục blockout tham khảo khoảng 2 nhánh lớn hội tụ (TUNABLE, không khóa tổng nhánh); 3 trụ phong ấn đá cổ khắc hoa văn Mạch Ấn (`XN4_SealA`, `XN5_SealB`, `XN6_SealC`); đại môn Huyền Môn (`XN_HuyenMon_Outer`) sừng sững tựa vào vách núi nguyên khối ở cuối hẻm sâu.

<a id="cổ-ấn-di-tích-lv-1720--phế-tích-cấm-địa--world-boss-huyền-nham-cự-thú"></a>

#### Cổ Ấn Cấm Địa (Lv 17–20) — Phế tích cấm địa & World Boss Huyền Nham Cự Thú
- **Environment Family:** Family 3 — Phế tích cổ / trấn ấn / Huyền Môn (`Ancient`).
- **Tone & Mood:** Tối tăm, uy nghiêm, ngột ngạt, bí ẩn cổ sơ, tràn ngập cảm giác trận chiến cuối cùng của Chương III.
- **Palette gợi ý — PROBE:** Đá than đen (`charcoal stone`), xanh mực xám (`ink blue-gray`), ngọc bích cổ rêu phong (`muted jade`), đồng cổ phong hóa (`aged bronze`), tia sáng trọc khí tím ma mị được tiết chế (`restrained violet aura`).
- **Ánh sáng & Không khí:** Ánh sáng u tối, sương lạnh mờ ảo bao phủ các phiến đá nguyên khối; bầu không khí nặng trĩu áp lực tâm linh.
- **Landmarks & Hình khối:** Cổng đá đổ nát, dãy cột gãy khổng lồ phủ rêu, hành lang đá có Cổ Ấn Đao Vệ canh gác; và **đại sảnh cấm điện trung tâm — BossCombatArea:** sàn đấu đá tảng nguyên khối khổng lồ, rộng rãi, phẳng phiu, sạch bóng quái thường, nơi World Boss Huyền Nham Cự Thú thức tỉnh uy dũng.

SafeAnchor và lối vào an toàn theo World owner và đường tới exit phải có mặt đứng/đường đọc được; không đặt quái/props che chỗ hồi phục. Kích thước root theo bố cục thật, không nhân background bằng offset 200 u. World graph giữ kết nối design owner; đường bên trong có nhánh trên/dưới, loop, ngách cụt, ledge/hollow và jump/drop vừa đủ. Exit có thể ở một nhánh, không buộc cuối bên phải.

EdgeExit dùng vùng thoát có hướng/tên đích và reason khóa, không vòm portal/Interact cho mọi lối;

SpecialGate chỉ Huyền Môn/Arena hoặc cửa gameplay đặc biệt. Map asset tồn tại không tự mở quyền vào: gate dùng level/unlock/quest **Completed** theo design owner/Technical.

**Mật độ visual — STRONG DIRECTION:** camera hướng tới **5–8+ quái** ở nhiều thềm/nhánh, không blob **8–10 quái** một group; giữ dải vào an toàn theo World. Mỗi `SpawnGroup` có `HomeRegion`/`WalkRegion` riêng, không chain aggro. [World](../01-design/world-and-content.md) sở hữu candidate ranges và anchors; `BossCombatArea` ở Cổ Ấn Cấm Địa không có normal spawn/patrol.

Kiểm silhouette/telegraph ở camera thật trước tăng số bãi.

- **Stable anchors:** giữ `DS2`, `DS3–DS6`, `TA4`, `TA6`, `XN1–XN6`, `HT4–HT5`, `HT_BossLandmark`, cùng các authored IDs `TA5`, `BV1–BV5` theo World. Tổng quái/cụm là OPEN/TUNABLE và phải đo trên layout thật.

<a id="terrain-readability-và-tile-variants"></a>

## Nhận biết địa hình và biến thể tile

**Luật gameplay ở [World — terrain](../01-design/world-and-content.md#terrain-rules); Art làm rõ hình đọc được:**

- Đất/đá là khối solid có cap, fill, vách, đáy/bóng và góc khép kín; bậc nối thành nền dày, không dải đất lơ lửng hoặc natural OneWay.
- Mặt chơi chỉ ngang/đứng; mái/cành/núi nền được chéo nhưng không tạo playable ramp, triangle hoặc collider nghiêng.
- OneWay chỉ là kết cấu nhẹ: ván/giàn/ban công có khoảng trống và dầm/dây đỡ rõ. Không gợi đường leo bằng ladder/rope/vine/pole/wall; traversal dùng Jump và rơi ở mép sàn.

### Bốn grammar địa hình/cảnh — cách ghép khối và tuyến chơi, có thể trộn trong một map

| Grammar | Hình khối và tuyến chơi | Giới hạn sản xuất/đọc hình |
| --- | --- | --- |
| Đồi tự nhiên có bậc | Khối đất/đá solid nối liền, thềm và jump giữa bậc; nhiều bãi độc lập | Mặt đứng/vật liệu khép; không dải đất mỏng nổi giả đồi |
| Khối đá/hốc/khe dọc | Một khối lớn có hốc/khe/mỏm/ngách; tuyến đi nhìn thấy trong khối | Không tam giác/ramp để giả núi; nền và mặt đứng tách rõ |
| Công trình/cầu | Sàn/cột/dầm/tường/mái tái dùng, tuyến trên/dưới và surface được author | Collision là vài mặt sạch trực giao, không polygon theo mọi chi tiết |
| One-way đặc biệt | Ván/giàn/lối ván cao/ban công nhẹ/sàn tạm treo hoặc tựa vách | Hiếm, mỏng, khoảng trống dưới và dây/dầm/cột/giá đỡ rõ; không đất/đá tự nhiên |

Ảnh AI hoặc concept reference chỉ giúp trao đổi hình, **không là authority** cho collider, route hay grammar. Text spec và design owner quyết định.

| Ngữ nghĩa | Cue khi nhìn hình | Collider / kiểm |
| --- | --- | --- |
| Solid ground | Mặt trên cap liên tục, khối fill có trọng lượng, edge đậm hơn background | Solid, không đổi một tile giống hệt thành pass-through tùy chỗ |
| Cliff/step | Mép/corner khép, mặt đứng tách mặt trên; cao độ theo block rõ | Step thật, không trang trí gờ nhỏ khiến tưởng đứng được |
| One-way/platform | Kết cấu mỏng có khoảng trống dưới và support rõ; khác đất/đá solid | Chỉ structural one-way, có lối nhảy lên và lối xuống ở mép |
| Pass-through prop | Ít contrast/outline khép, chân không nối solid cap; texture nền | Không collider; tránh rock foreground đậm cùng hình rock solid |
| Overpass/cầu | Sàn trên rõ, khoảng đi dưới có chiều cao và route hai đầu; cột không giả blocked tunnel | Có surface trên + đường dưới nếu author; không cần hệ depth lane mới |
| Background | Saturation/contrast thấp, silhouette mềm, không cap standable | Không physics; rìa background không trùng rìa ground |
| Foreground | Crop/occlusion viền, ít chi tiết vùng action; không làm giả platform | Không collider; hở silhouette actor/telegraph/loot |

Một vật liệu có thể xuất hiện ở solid và background **nếu dấu mặt trên/cạnh/contrast và chân nối nền khác rõ**; giảm opacity 5% thường chưa đủ. Vật trông như cầu thang/sàn phải chơi đúng hình hoặc đổi hình đủ rõ để không lừa player. Kiểm grayscale, nền sáng/tối và lúc Freeze/Burn/Linh aura bật; không phân collider bằng màu đơn thuần. Cầu thang dùng block steps trực giao hoặc decor nhìn rõ, không animation leo riêng.

**Kịch bản Terrain Kit khởi điểm, OPEN A09:** ô 96×96 tại PPU96 =1 u; mặt ván có thể chỉ 24–36 px trong ô. Player canvas 192 px không ép tile cùng cỡ. Chốt cell/module sau room test ở scale đã duyệt; không đổi PPU theo family hoặc nhân tọa độ world/collider theo mật độ ảnh.

| Tập module topology | Số hình trong kịch bản | Vì sao cần / nếu cắt |
| --- | ---: | --- |
| Solid3×3: fill 1, edges4, outer corners4 | 9 | Đủ khối chữ nhật liên tục; thiếu corner làm mép không khép |
| Inner corners | 4 | Hốc/routes concave; nếu map không có hốc có thể hoãn, không vẽ rồi không dùng |
| Isolated block | 1 | Block độc lập đọc được; nếu tất cả nền ≥2 ô dày có thể không cần |
| One-way kết cấu left/mid/right | 3 | Hai mép + lặp ván/sàn có support; không ba tile đất one-way. Mirror có thể giảm ảnh |
| Cosmetic alternatives: top 2, fill 2 | 4 | Bớt pattern lặp trên đường dài; không đổi collision meaning |
| **Tổng/họ chất liệu** | **17 semantic +4 cosmetic=21** | Ba family tối đa 63 hình terrain nếu vẽ từng họ; cùng topology/data, chưa cam kết mỗi họ cần đủ variant |

17+4 là kịch bản tối đa của topology và kết cấu được chọn, không yêu cầu mỗi material có đủ ba one-way tiles; chúng có thể dùng mini kit chung. Không gọi đây là autotile47: cầu thang dùng block, slope/climb bị loại, moving platform/hazard ngoài P0. Cột mỏng/mặt trên đặc biệt hoặc asset lớn chỉ thêm module khi room test chứng minh cần; ghi delta công thật. Variant trang trí không tạo ngữ nghĩa collider mới.

<a id="buildingstructural-là-không-gian-gameplay"></a>

## Công trình và kết cấu có thể đi lại

**Đọc từ:** bridge/vertical route Trúc, terraces Bạch, ruin/Boss Huyền, AI hybrid/flying. Công trình đứng được là dependency physics/combat, không chỉ decoration.

| Cách dựng | Dùng khi | Trade-off / recommendation |
| --- | --- | --- |
| Terrain Kit | Bậc đá, nền/ruin tường đơn giản dùng cùng chất liệu | Rẻ và collider nhất quán; motif kiến trúc bị phẳng nếu ép mọi mái/cổng thành tile |
| Mini Building Kit | Cầu/mái/dầm/cột hoặc vòm lặp ở nhiều vị trí | Một bộ nhỏ cap/mid/support theo grid; đủ reuse, không hệ building procedural/placement của player |
| Full Asset | Landmark độc nhất, lò rèn, Huyền Môn, phế tích silhouette lớn | Vẽ đẹp theo layout; vẫn chia back/front và surfaces, không collider theo từng chi tiết ảnh |

Kit tái dùng cột/support, dầm, sàn, cầu, ban công, tường, mái, vòm/cổng và block step; không procedural building hoặc công trình độc nhất cho mọi map. Mái nhà có route chỉ khi đã author mặt ngang/bậc nối bằng jump hiện hành; không mái dốc đứng được. Phần dưới là prop/pass-through có cue.

Phế tích lớn có nhiều sàn/cầu/cổng, spawn và combat cần **bảng mặt đứng (`surface map`)** với ID/cao độ/solid hay one-way/route nối/spawn/HomeRegion/WalkRegion/leash và đường ngắm Cung. Full asset không phải một polygon collider bám toàn cửa sổ/gạch/cây leo.

Collider đề xuất: vài rectangle/edge được làm sạch trên physics root, solid nền + one-way sàn riêng; trang trí khung cửa/cột/vòm sau/trước không collider nếu route không cần. Giữ landing lip khớp mặt pixel, loại khe collider làm chân mắc.

Ground tile tiếp tục Composite Operation Merge; one-way dùng PlatformEffector2D cho nhảy xuyên từ dưới và đáp từ trên. [Nguồn Unity — TilemapCollider2D](https://docs.unity3d.com/6000.3/Documentation/Manual/tilemaps/work-with-tilemaps/tilemap-collider-2d-reference.html), [PlatformEffector2D](https://docs.unity3d.com/6000.3/Documentation/Manual/2d-physics/effectors/platform-effector-2d-reference.html).

Ground mob chỉ đi trong HomeRegion/WalkRegion/SurfaceId đã author. Mép không có nền nối thì quay đầu, không tự rơi/jump/drop; hai terrace chỉ nối AI nếu có đường đất trực giao liên tục thật. Route player phải jump/drop không tự là route mob. Passive aggro ưu tiên ngữ cảnh local có đường tiếp cận hoặc đánh xa hợp lệ; hostile hit ngoài aggro vẫn wake/threat, chỉ báo động cùng SpawnGroup.

Đánh xa là capability đã duyệt, không cho phép đi vượt WalkRegion hoặc bỏ range/vertical/LoS để cứu bố cục. Không navigation graph/DropLink.

Roster đánh xa đã chốt; LoS A/B, exact range/vertical/timing, grace/Return/regen/invulnerability/targetability vẫn OPEN/TUNABLE; Art phải cho người chơi đọc Returning reason, không tự khóa immune.

Mini kit giả định gỗ gồm bridge-floor3 +roof3 +support2 +wall/arch2 =**10 logical modules**, **8 hình** nếu hai cặp cap trái/phải thật sự mirror được. Nếu motif không đối xứng thì 10 hình. Đây là ví dụ derivation, không bắt phải có đủ roof trên mọi map; stone kit có thể dùng terrain hoặc một bộ cap/mid/support riêng sau route test. Landmark độc nhất không ép thành kit mười loại chỉ để “modular”.

Test một công trình: lower lane và upper standable surface, một spawn đúng platform, đường tiếp cận Kiếm, so LoS A/B qua solid roof với cue đọc được, mob Return không mắc cột, lối xuống từ mép sàn. Khoảng trống Boss15 u TEST và telegraph tránh bị mặt sàn foreground che.

<a id="mock-map-ui"></a>

<a id="animated-environment"></a>

## Chuyển động môi trường

**Đọc từ:** Bạch waterfall, map family/foreground và scope không swimming/hazard. Nước P0 là presentation trên mặt đi được khi không có gameplay requirement riêng.

| Thành phần | Cách đề xuất | Frame/primitive khởi điểm và reasoning |
| --- | --- | --- |
| Waterfall top | Sprite loop riêng ở mép nguồn | 4 hình crest đổi hướng/nhịp; hai hình dễ nhấp nháy, hơn bốn chỉ thêm mượt |
| Waterfall fall | Animated tile/strip repeat dọc, phase ổn định | 4 hình flow streak; không vẽ toàn thác cao mỗi frame. Test seam và không làm pattern như climbable ladder |
| Waterfall splash | Sprite loop ở chân + hạt thưa nếu cần | 4 hình mở/đổi/tan/trở lại; reuse ripple motif, không emitter dày che terrain |
| Stream/water | Static base + flow overlay hoặc animated tile 4 | Base giữ palette/mặt nền; loop 4 chỉ cho phần có dòng thấy rõ, puddle tĩnh không cần cùng loop |
| Puddle | **WaterBase + FrontOverlay**, base static 1, front static 1 | Base sau chân, front chỉ che phần chân thấp. Hai lớp không hai vật lý nước; ít hơn một lớp mất cảm giác chân trong nước |
| Actor ripple/splash | Một strip3 hoặc 4 hình spawn theo bước/contact presentation | Một prefab chung; ba hình mở/lan/tan, thêm một cho decay. Có throttle local/remote theo camera, không mọi network transform tick |
| Lá rơi | ParticleSystem với 1–2 leaf sprites | Random vị trí/lifetime, tránh giả từng tile có animation; hai silhouette bớt lặp, nhiều lá không thêm gameplay |
| Khói | ParticleSystem 1 soft/pixel puff, hoặc sprite loop 4 cho nguồn rõ | Forge/fire reuse puff, ít emitter. Không lighting framework |
| Bụi | ParticleSystem 1 puff hoặc ripple/impact strip reuse | Chân/mob nặng/đổ dùng chung texture; cắt ở crowd trước core feedback |
| Lửa/ánh sáng | Sprite flame loop 4 + static emissive-looking accent | Reuse flame với Burn có chỉnh scale/tint; không buộc Dynamic Light/URP2D lighting nếu chưa cần |

Thác ba strip×4 =**12 ô chuyển động** theo kịch bản, không chiều cao thác×12. Top/fall/splash không nhất thiết cùng hình dù dùng cùng clock; fall đặt sau actor nếu route phía trước, không làm lớp nước opaque ngang mặt. Stream 4 và ripple 3–4 chỉ thêm nếu layout có chức năng visual đó. Foreground nước đứng yên vẫn có thể đẹp bằng base/accent, không phải mọi puddle đều loop.

Contact ripple chỉ cosmetic; tốc độ lội nước theo feet contact của design owner, không thêm CC/Burn/HP hazard; pooling reset phase/scale/owner. Actor đi trên cầu phía trên nước không splash vì chỉ chồng hình 2D; cần surface/contact tag presentation đúng lane. P0 không deep-water, breath, buoyancy/swimming. Nếu thác là background, không vẽ ledge giả hoặc trigger tương tác không có luật.

Chọn SpriteSequence/sprite loop, Animated Tile, ParticleSystem hoặc static overlay theo role và complexity; Shader Graph optional, không prerequisite. Parallax khoảng 2–3 visual layers chỉ là option/probe nếu camera cần; không thêm lighting/parallax framework lớn P0 hoặc làm background movement thay collision.

<a id="map--mob--vũ-khí"></a>

## Phối cảnh quan, quái và vũ khí

| Ca gameplay hiện có | Failure mode visual/route | Hợp đồng authoring và validation |
| --- | --- | --- |
| Spawn platform/công trình | Chân ở giữa không khí, slot trên sàn không tới được | Spawn anchor trên surface hợp lệ, clearance đủ body/HP bar, hurtbox không xuyên sàn; identity/level giữ manifest |
| Chase/Return | Mob rơi tầng dưới rồi teleport lên, hoặc mắc dầm/cột | Chân giữ WalkRegion, nền nối thật và home/leash đã author; leash 8 u là TUNABLE. Return đọc được, không dùng đường ảnh giả |
| Melee Kiếm | Cao độ khiến range 1,2/1,7 u không chạm, ngay cả nhìn gần | Kiểm primary eligibility/vertical profile theo Combat, originY+0,8 u giữ baseline; trail không sửa eligibility |
| Cung/ranged hybrid | Visual xuyên roof có thể trái LoS mode của prototype | A không LoS so B SolidWall, one-way không chặn trong B; chưa production lock. Visual chỉ đọc logical result, không collision damage |
| Flying Ong | Hover box6×3 u khiến ở cao ngoài tầm Kiếm vô hạn | Engage approach vào melee-accessible band như design owner; room có route/jump thật, không yêu cầu Kiếm có skill mới để tới |
| Multi-floor | Target distance gần nhưng khác tầng, target lock/hit xuyên đá | Authority MapId/primary/secondary range/vertical profile validation; foreground và platforms đọc được khoảng cách thực |
| Linh scale 1,20–1,30 | Sprite overlap roof, người hiểu hurtbox lớn hơn trong khi physics không scale | Aura/name/HP bar chính, scale vừa phải theo clearance. Nếu scale mờ pixel, thử tint/accent trước đổi physics |
| Nhiều pocket cùng camera | Cầu nối làm báo động lan cả map hoặc leash cắt route | Kiểm SpawnGroup/HomeRegion/WalkRegion độc lập, route cao/thấp và lối an toàn; 18–20 u cũ không là luật mật độ mới |
| Loot sau flying death | Món nằm trên ledge kín hoặc trên không | Server-owned điểm pickup đứng được; collider route/1,5 u pickup test cùng lifecycle các mục liên quan |

Không phải mọi mob đi mọi tầng công trình: author phạm vi và thể hiện bằng chân/spawn/route. Bảy quái thường đều có đánh xa, giữ tầm và vertical band theo World. Mọi encounter bắt buộc quest phải có cách Kiếm/Cung tiếp cận, đánh và nhặt bằng mechanic hiện hành. Cung kite bằng range/nhịp/cơ động; không hứa no-hit chỉ nhờ ngoài tầm melee.

Khác tầng nhưng còn ranged hợp lệ thì quái vẫn bắn; chỉ Return khi vượt leash hoặc không còn cách tiếp cận/đánh sau grace. Không dùng effect đẹp che softlock hoặc thêm body blocking/knockback/hazard/moving platform/navigation framework.

<a id="npc-visual"></a>

## Bảy NPC và các khu chức năng

**Owner quest/service:** [Nhiệm vụ và cốt truyện](../01-design/quests-and-narrative.md#quests-story) và [NPC roster](../01-design/quests-and-narrative.md#npc-roster). Art làm rõ nghề, khu vực và đường tìm NPC; không giữ bảng luật quest thứ hai. Dùng sprite toàn thân NPC với pose template/palette/props chung trong source; NPC không thay outfit thì không cần module gear runtime.

Chức năng phải nhận ra bằng dáng bao, props, biển và text; không xếp NPC thành một hàng như menu.

| NPC / khu đặt — ý đồ, tọa độ OPEN | Idle khởi điểm | Props/gesture và chức năng cần đọc |
| --- | --- | --- |
| Lâm Bá — khu công cộng dễ thấy ở Vân Khê Thôn | 2 hình thở nhẹ | Ghế/gậy hoặc bia/biển nhỏ dùng motif sẵn; hub truyện, giới thiệu Q6 và diễn tiến trấn ấn/Huyền Môn |
| Yên Thảo — khu dược/thảo mộc/thuốc | 2 | Bàn thuốc/giỏ/bình; Food/HP Potion/MP Potion và healing theo luật thường. Gesture đưa/chỉ thuốc +2 hình chỉ nếu giúp đọc tương tác |
| Bách Luyện — lò rèn/đe | 2 | Đe/búa/lò; Q3 vũ khí, Q4 bán đồ, Q7 enhance và gear/transfer. Work loop +4 nâng→đập→hồi→nghỉ là option ưu tiên nếu lò dễ thấy |
| Mộc An — nhà kho/nghỉ | 2 | Rương/ghế/nhà trọ dùng kit chung; Storage40/nghỉ và utility Hồi Sinh Phù/Tẩy Mạch; không sleeping/heal rig riêng |
| Phong Du — khu Kiếm ở Thanh Trúc Viện | 2 | Kiếm/giá binh khí, stance Kiếm; mentor/giao dịch nhập phái và trả Q6 Kiếm, không ôm Q3 |
| Diệp Lam — khu Cung ở Thanh Trúc Viện | 2 | Cung/giá binh khí, stance Cung; mentor/giao dịch nhập phái và trả Q6 Cung, đọc ngang hàng với Phong Du |
| Hạo Vũ — gần biển/lối sang Luận Võ Đài | 2 | Cờ/biển tỷ thí và motif Arena; Q9/PvP, không bộ đánh nhau NPC |

**SUY RA hiện hành có điều kiện:** 7 NPC×2 idle = **14 hình** nếu mỗi silhouette khác; work Bách+4 và gesture Yên+2 tùy chọn → **20**. Đây là kịch bản **14–20**, không 7×26. **Idle theo comparison player:** P00 giữ500 ms, P01 giữ1000 ms; neo gần bụng/hông cố định, chân giữ nguyên pixel, cổ/tay chỉ nhấp rất nhẹ, không đổi mặt/texture hoặc morph silhouette. Neo phải đo riêng theo NPC; nguồn Võ Phục v5 có hip(114,168) bất động, cổ(114,87)→(114,88) trên ô229×229. Không dịch cả actor hoặc cắt/dồn một hàng eo để thay pose. [Idle sửa từ hình gốc và số đo](../../art/non-map/source.md#hai-pose-thở-npc) đã được chủ dự án chốt artwork, còn kiểm tại camera game; check chân/duration không chứng minh cảm giác đúng. Work/gesture vẫn tùy chọn. Props tính riêng theo motif thật; không cần bảy portraits hoặc combat/death rig.

Khi modal enhance đang chờ ACK, work loop không được giả kết quả thành công.

Q1 phải dẫn player qua khu dược → lò rèn → kho/nghỉ và đọc lối ra/về, không chỉ click ba người cạnh nhau. Q2 theo [mini journey đã duyệt](../01-design/quests-and-narrative.md#q2-journey): giá vật dụng/Vải Bọc Chuôi và đường về qua các mép sàn rõ; Q3 nhận Khuyết Nhận Kiếm tại Bách Luyện, tới Dummy Yard rồi trả Bách Luyện. Q6 từ Lâm Bá tới Thanh Trúc Viện, player nói chuyện cả hai mentor, tự tháo Khuyết Nhận Kiếm, chọn một mentor rồi nhận/learn/equip/cast S1 và trả đúng mentor đó; reserved MP Potion/tutorial theo owner, **không yêu cầu dùng bình trước khi trả Q6**. Contextual QuickMP hint dùng UI/glyph hiện có khi thiếu MP thật, không animation/item/NPC mới. Hai khu mentor và yard phải nhìn ra route, không dàn Kiếm như default trước Cung. Q10/Q12 về Lâm Bá; Q11 Lâm Bá→Bách Luyện restoration theo direction, endpoint OPEN; không thêm NPC mới.

Hội thoại nhận 1–3 câu, phản hồi ngắn ở bước giữa và một câu trả; tracker nêu **việc → khu vực/đường đi → NPC tiếp theo**. Text có giọng riêng vừa đủ, giữ fantasy Việt nhưng không lặp “ngươi/bổn tọa/linh căn” mọi câu. Player không thấy QuestId/counter nội bộ hay reward dạng debug. Marker/quest/service menu đọc committed state; UI không tự hoàn quest vì đã phát thoại.

Exact NPC coordinates và số props chốt sau blockout, không bịa pixel tọa độ.

<a id="vfx-ngoài-active-skill"></a>

## Hiệu ứng ngoài kỹ năng chủ động

**Impact** = ngắn tại hit; **Status** = tồn tại theo gameplay state/expiry. Một hit băng không đồng nghĩa target Đóng Băng. Reuse tint không được xóa khác biệt silhouette/lifetime giữa Freeze và Slow.

| Feedback | Presentation tối thiểu | Reuse / giới hạn |
| --- | --- | --- |
| Bỏng | Flame/viền ấm nhỏ dưới thân hoặc cạnh target; tick feedback nhỏ mỗi 1 s | Một instance/target; loop 4 dùng lại flame môi trường khi hợp palette. Refresh không phát lại explosion |
| Freeze normal/Linh | Ice silhouette ôm target, trạng thái đứng yên rõ; crack/thaw khi hết | Probe2 static shapes shell/crack +strip3 thaw; scale theo visual bounds nhưng không collider. Không che aura/name. Shell ít hơn vẫn test được; nhiều shard chủ yếu polish |
| Slow Boss/PvP | Lam mờ/1 cold particle motif, icon/expiry khi cần | Không ice-block; không slow current cast animation; một overlay refresh deadline |
| Linh Biến aura | Vòng/ấn tím bên chân/nameplate, nhẹ và bền | Một sigil sprite +rotation/pulse presentation; cùng mọi rig, khác palette quái. Non-integer scale phải test pixel fidelity |
| Boss Cuồng Mạch | Accent nóng/viền, âm/roar tùy chọn; giữ telegraph | Reuse aura primitive có palette/shape cue phù hợp, không overlay tím làm nhầm Linh |
| Heal | Hạt/nhịp ấm xanh, HP number/bar đổi sau xác nhận | Một puff/spark primitive, không animation cơ thể riêng; Food ticks không emit full burst2 s/lần |
| MP restore | Hạt lạnh/lam, MP feedback riêng | Reuse heal motion/texture, khác glyph/palette/vị trí; chỉ sau server realtime acceptance của Potion |
| Food/buff | Icon item Food đang active +duration; entry feedback ngắn khi use thành công | Không aura liên tục, không thêm buff R P0. Three foods reuse HUD binding |
| Enhance success | Sigil/glint quanh item preview, kết quả cấp/stat rõ | ACK rồi play; cùng mọi item/+level. Một glint primitive, không scene riêng |
| Enhance fail | Crack/dim ngắn trên panel, thông báo giữ cấp và chi phí đã tiêu | Không vỡ item sprite/giảm cấp; network error khác RNG fail, pending không giả kết quả |
| Transfer | Arrow/flow trong UI, success cùng glint sau commit | Không item chuyển giao mới; source mất thể hiện bằng preview/result, không effect tự consume |
| Death/Revive | Player [pop/fall→shadow](#player-shadow-death), mob Death/corpse riêng; hồi sinh tại chỗ nhịp sáng/viền miễn thương2 s đúng server | Shadow/eyes chung player, không áp fade mob; invulnerability cue reuse Hồi Sinh motif, không tự kéo dài. PvPDefeated riêng flow |
| Loot/Gold | Shared item icon/pile +prompt quyền nhặt; Gold coin burst chỉ cho recipient đã ACK | Một glint/beam rỗng tiết chế; không coin vật lý pickup khi Gold auto-credit, không beam giả personal loot |
| Crit | Font weight/scale/glyph khác normal, impact accent nhỏ | Reuse damage renderer; không tăng hit-stop mọi remote crit. Sân Majo dùng chữ lớn/viền đen, màu và glyph khác damage thường/NÉ, cùng renderer player–mob; [tuning hiện hành](../04-production/character-bamboo-probe.md#majo-combat-probe) |
| NÉ | Text/glyph rõ, không wound impact hoặc proc overlay | Có thể vẫn thấy đường đòn đi qua; damage0, không flash target như đã landed |

Ưu tiên khi hình chồng nhau: Boss telegraph/đường đòn nguy hiểm → dáng actor/action → hit/status local → loot/UI → cosmetic remote → môi trường. Hồi phục/status không phủ mảng đặc che Boss marker. Server terminal thì clear Freeze; aura Linh chỉ còn tan cosmetic nếu không làm corpse giống mob sống. Pool reset màu/material/owner/expiry/action/life IDs để Bỏng cũ không gắn vào respawn.

<a id="icons-ui"></a>

<a id="items-và-icons"></a>

## Hình vật phẩm và biểu tượng

**Đọc từ:** catalog/source/manual owner design tương ứng. Đếm **binding/icon outcome**, rồi tách motif vẽ mới; không nhân rarity×enhancement×template.

| Nhóm P0 | Nhu cầu binding / căn cứ | Cách author |
| --- | --- | --- |
| Weapon | 7: Khuyết Nhận Kiếm +3 Kiếm +3 Cung | Bảy silhouette đúng visual world, không dùng icon kiếm Common cho tất cả. Có thể dựng từ crop canonical rồi clean để đọc ở nhỏ |
| Armor / Pants (gameplay item icons) | 3+3 | Ba band mỗi loại, crop/motif +accent; icon pants có footwear ngụ ý, không phải icon Boots |
| Boots/Ring/Necklace | 3+3+3 | Ba motif slot, palette/accent band; Boots đang hoãn authoring cùng Áo/Quần |
| JadeCharm / SpiritSeal | 3+3 | Ngọc bội và Pháp ấn mỗi loại ba bậc; stat/icon-only, không thêm world layer |
| Food | 3 | Bánh/thịt/cơm khác silhouette, không chỉ màu |
| HP/MP Potion | 6=2 loại×3 tier | Hai hình bình/motif, nhãn/tier I/II/III và palette; tránh màu là cue duy nhất |
| Phù P0 | 2: Hồi Sinh, Tẩy Mạch | Hai motif/ấn khác công dụng; Hồi Thành Phù P1 không tính |
| Huyền Tinh Thạch | 1, không tier | Một đá rõ, không ba đá giả tạo vì ba bands |
| Trade materials | 8: Nấm Sương, Sương Lang Nha, Trúc Tâm, Phong Dực, Vân Thạch, Đoạt Mạch Lệnh Bài, Xích Nham Khoáng, Mảnh Cổ Ấn | Tám icon đọc công dụng/name, reuse đá/ấn motif cho nhóm gần nhau; không random thêm loại |
| Kim Nguyên Bảo | 1 | Khác coin currency vì phải pickup+bán, không auto-credit |
| Manuals | 6=2 class×3 milestones | Hai sách motif +ba accent/ordinal, cần output nhận biết nhập môn/tiến cảnh/chân quyết |
| Currency | 1 Vàng | Một coin glyph dùng HUD/shop/cost, không thêm tiền linh lực |
| Active profiles | 6=Kiếm/Cung×Lv 5/10/17 | Hai motif class với độ mở/rune khác theo milestone; Lv 5/10/17 là ba SkillIds/slot riêng, reuse motif icon nếu vẫn phân biệt được |
| Passives | 4 | Kiếm Cốt/Kiếm Ý/Linh Mục/Xuyên Dương cần cue khiên/gần/mắt/xa; derive hai motif class, không thêm tree/rank |
| Status HUD | 4 loại presentation: Burn/Freeze/Slow/Food | Ba glyph status mới; Food dùng lại icon Food đang active. Freeze/Slow không chung một hình ice-block |
| Physical quest collection | Q2 Vải Bọc Chuôi/item_q2_grip_wrap thêm1 binding đã duyệt; Dấu Trọc Khí, Vật Chứng, quest material Q11 tên/ID OPEN, restored fragments1/2/3: thêm candidate6 bindings theo Quest owner | Icon Inventory/ground thật, Q2 dùng motif vải; các mảnh reuse sigil/ấn/glyph+ordinal/binding label. Exact icon mapping/schema PROBE; không virtual feedback thay item |

**Phù di chuyển P1:** [Na Di Phù](../01-design/items-and-economy.md#timed-fast-travel) cần icon riêng dễ phân biệt Hồi Thành/Hồi Sinh; hiển thị còn hạn/hết hạn và điểm đến bị khóa bằng chữ/trạng thái, không chỉ đổi màu. [Hai concept icon phù](../../art/non-map/source/travel.png) đã có để review; chưa khóa cửa sổ bản đồ/chọn điểm đến hoặc triển khai P1, không cộng hai hình thử vào tổng icon P0.

**SUY RA có điều kiện:** base catalog trước quest collection có 55 physical bindings; Gold 1/active 6/passive 4/status 4 cho 70 base bindings, Food status reuse. Q2 đã duyệt thêm1→56 physical/71 bindings; thêm collection candidate6→62/77 nếu giữ sáu identities riêng theo Quest owner. Q2 item/source IDs đã chọn; exact ItemIds của nhóm còn lại/icon mapping/schema vẫn PROPOSAL/PROBE, không khóa tổng bitmap mới.

Tái dùng motif với label/ordinal/binding overlay có thể giảm ảnh vẽ; không dùng 49/64/63 cũ như full current catalog. Rarity/+n không nhân bitmap. Revive/Linh/Boss badges chỉ thêm khi sample cần và ghi delta.

Nguồn icon dự kiến32 × 32 transparent, hiển thị scale nguyên và tooltip lớn khi cần, **OPEN** theo HUD/reference resolution. Không lấy PPU world để quyết pixel UI. Inventory 60/Storage 40 dùng cùng slot primitive; stack count/+level/rarity/locked/quest-bound hiển thị text/glyph, không bake vào từng PNG. Icon màu band không được giống rarity border đến mức nhầm band III=Epic.

<a id="common-ui-kit-và-các-view"></a>

## Bộ giao diện dùng chung và các màn hình

**Đọc từ:** owner design tương ứng, owner kỹ thuật tương ứng. Inventory/Storage/Shop là bố cục và binding dùng chung, không ba bitmap screen. Chọn một style panel/outline/spacing/text; kit không đòi mỗi trạng thái một ảnh mới.

[Tham khảo UI NSO](../../art-source/references/nso/ui/README.md) giữ bố cục và ngoại lệ đọc từ nguồn, có thêm loot, input/modal, NPC/item/trạng thái, GIF lá/tuyết, nền khóa, viền cường hóa trong túi/rương/đang đeo và panel nâng cấp có tỷ lệ/chi phí. Phase khảo sát đã khép lại; bản phối tự kéo khung/ô đã bỏ. Ảnh chưa là UI Huyền Lộ được duyệt hoặc bằng chứng runtime.

**Bản PC:** dùng cửa sổ đủ rộng để đọc và thao tác bằng chuột/bàn phím. Khi chọn món trong Hành trang, Rương, Shop hoặc ô trang bị đang đeo, panel thông tin gắn liền bên phải khung chính; không che lưới/preview. Ở Nâng cấp/Chuyển cường hóa, chọn ô món hiện tại, đích hoặc preview thì panel hiện đúng món và vai trò của ô đó. Chọn chỉ để xem; dùng/đeo/tháo/mua/bán/nâng cấp là thao tác riêng. Chữ dài có cuộn, lựa chọn luôn nhìn thấy và không phụ thuộc hover. Đây là yêu cầu UX; kích thước, tỷ lệ, style cuối cùng còn cần thẩm trên PC, không lấy màn nhỏ kéo giãn làm bản chuẩn. Binding theo [UI dùng chung](../02-technical/gameplay-runtime.md#shared-item-ui); kiểm ở P11. Không sửa bản khảo sát NSO để giả rằng nguồn đã có đủ hành vi này.

| Primitive / số thứ tự để đếm kit | Công dụng | States cần có; reuse |
| --- | --- | --- |
| 1 Panel/frame | HUD/popup/đối thoại | Nine-slice một style nền/frame; kích thước do layout |
| 2 Button | Confirm/use/cancel | Normal/hover/pressed/disabled; tint/border/offset, không bốn ảnh bắt buộc |
| 3 Item slot | Bag/storage/shop | Empty/filled/selected/unavailable/pending; icon +overlays |
| Primitive 04 — Equipment Slot | Character/equip picker | Reuse primitive3 +slot glyph; empty/filled/off-class/level-lock; game giữ tám gameplay slots |
| 5 Skill slot | HUD/panel | Thể hiện rõ: Slot 1/2/3 được chọn (`SelectedSkillSlot`), hồi chiêu (`Cooldown`), chưa học (`ManualMissing`), và phân biệt rõ với thao tác thực thi (`PrimaryAction` (combat branch)) |
| 6 Tabs | Bag categories/NPC menus | Normal/hover/selected/disabled; button derivative |
| 7 Tooltip | Item/skill/reason | Panel1 +title/stat rows/cost/rarity/lock; compare layout reused |
| 8 List row | Quest/Journey/character/opponents | Normal/hover/selected/disabled; text/icon/progress |
| 9 Scrollbar | Lists/storage | Track/thumb/button optional, states drag/disabled |
| 10 Divider | Sections | Một repeatable stroke, không vẽ mỗi panel |
| 11 Input | Login/chat/wager selector khi hợp flow | Normal/focused/disabled/error; caret/text/masking native |
| 12 Modal | Confirm/death/invite | Panel+buttons+focus blocker; pending/success/fail message |
| 13 Toast/banner | Bag full/reject/system | Panel style nhỏ +result glyph; queue/read duration |
| 14 Lock | Skill/level/equip restrictions | Một glyph, reason text; locked khác disabled |
| 15 Selection/highlight | Focus/cursor slot | Một outline/glow nhẹ; không opacity che icon |
| 16 Rarity frame | Common/Uncommon/Rare/Epic | Một border shape +palette/text, không item ảnh mới |
| 17 Progress bar | HP/MP/EXP/quest/timer | Shared track/fill/mask, label; HP/MP khác cả label/palette |
| 18 Cost/currency row | Shop/enhance/transfer/PvP | Gold icon/stone icon +amount, sufficient/insufficient/pending |
| 19 Icon button | Close/interact/page/back | Button2 +glyph, normal/hover/pressed/disabled |
| 20 Cooldown/pending mask | Skill/Potion và mutation chờ | Fill/radial/text dùng lại; cooldown deadline khác request đang chờ |
| 21 State/result badge | Success/fail/error/available/ready | Glyph/text +palette; không chỉ xanh/đỏ |

**21 primitive/chức năng** không bằng21 unique textures: equip/skill/tab/modal/tooltip/toast compose từ panel/button/slot; glyph/typography/layout là workload riêng. Nine-slicing giữ góc khi resize, phù hợp panel reuse; đề xuất viền pixel scale nguyên/tile phần lặp, cần kiểm ở UI pipeline thực chọn. [Nguồn Unity — 9-slicing](https://docs.unity3d.com/6000.3/Documentation/Manual/sprite/9-slice/9-slicing.html).

| View P0 | Visual riêng thực sự cần | Phần compose/reuse |
| --- | --- | --- |
| Character | Tám ô + preview, Thuộc tính và Thông số tách chức năng | Kit/glyph trang bị, dùng rig hiện tại; không portrait bitmap mỗi outfit |
| Enhance | Vùng preview trước/sau, hai mốc Tinh Hoa khóa/mở, success/fail accent | Item icons/cost/result kit; không lò rèn fullscreen |
| Transfer | Hai item/source-consumed/target-before-after và flow arrow | Kit/arrow glyph; không art mới từng pair item |
| Skill | Ba active, hai passive; selected slot/CD riêng và manual/level lock lý do | Mười profile/passive icons các mục liên quan, rows/tooltips; không talent tree |
| Quest | State/group/count/return NPC/level gate; Q9 optional tách pin | Rows/markers; collection đọc item possession/pending ground, không UIcounter giả; không bắt drag-drop để turn-in |
| Journey | Score và category/record tổng hợp đúng hệ thống hiện có | List/progress/title; optional emblem dùng motif Mạch Ấn |
| PvP | Invite/opponent picker, exact wager/pot/fee, pending escrow, countdown/120 s/quota, result/pending settle | Two columns +badges/countdown numbers; không portrait/arena splash bắt buộc |
| Login/Character Select | Logo/title giản dị, list và selected preview, feedback kết nối/lỗi | Kit và rig; dependency các mục liên quan |
| Stage Summary | Ba title/chương, reward/progression/story completion text | Một modal template, ba accent/thumb crop map sẵn; không ba tranh full-screen bắt buộc |
| Inventory/Storage/Shop/Sell | Grid/list, capacity60/40, stack count/ownership, price/stock state | Cùng kit; Storage không item background riêng |
| Class choice/manual use/attributes reset | Hai mentor/choice cues ngang hàng, reason/preview/confirm | Hai motif class/kit; học sách từ bag, Tẩy Mạch tại Mộc An |
| Dialogue/Rest/Death | Text/action NPC, confirm nghỉ/death choices khác PvP | Panel/buttons; icon Hồi Sinh, không bảy portraits bắt buộc |
| HUD/world UI/chat/map exits | Small current-map counts panel theo World; bars, quest tracker, food/bình, focus marker/mini HP + screen name/level/current-max HP, reward tooltip, bubble hai dòng, signpost, Boss timer/banner | Kit/typography/marker glyphs; edge arrow + destination name/NPC marker P0; không HP bars Party hoặc quest navigation xuyên map P0 |

Ba skill entry/class hiện **selected, đã học/chưa học, locked, CD và MP** riêng. Tân Lữ slot 1 Khuyết Nhận Kiếm, 2/3 khóa. `1/2/3` chỉ đổi selection: highlight mới, không pose ra đòn/approach/cost/CD. HUD có cue/glyph `PrimaryAction` (combat branch) riêng và tên kỹ năng sẽ dùng; không giả S1 luôn là Attack. Chọn S2 rồi Execute nhiều lần phải đọc rõ.

Select khi pending/buffer/action đã chạy không đổi SkillId intent cũ; accepted presentation lấy snapshot, không slot highlight mới.

Input/cancel/revalidate theo [Nhân vật và chiến đấu](../01-design/combat-and-character.md#pending-cast); Art hiện “Đang tiếp cận” hoặc lý do blocked/quá xa/chưa sẵn, không giả cast đã nhận trước validation/commit.

**Điều hướng/input/readability:** ←/→ Move, ↑ Jump và 1/2/3 Select đã khóa theo design owner. PrimaryAction/QuickHP/QuickMP/Food/menu dùng semantic actions và glyph binding đang thử. E PrimaryAction,4/5 Potion,R Food,I menu chỉ là **PROPOSAL / TUNABLE DEFAULT**, không khóa phím; C/Q chưa được gán mechanic mới.

EdgeExit thường dùng mũi tên vùng thoát + tên đích, không arch dịch chuyển hay Interact prompt.

Huyền Môn/Arena có SpecialGate cue khác; marker NPC đủ thấy nơi nhận/trả, quest arrow xuyên map vẫn P1. Không bake key vào thoại/quest/ảnh; lời “nhảy/dùng Bình Linh lực” đi với glyph action hiện tại.

**RPG shell — preferred UX direction / PROPOSAL:** có thể hợp nhất Hành trang, Trang bị, Thuộc tính, Thông số, Kỹ năng và Nhiệm vụ trong một shell/menu action. Giữ đủ tám gear slots/preview, grid inventory, attributes/unspent, derived stats và keyboard access; exact shell/layout/menu binding I/C/Q còn OPEN. Navigate/Confirm/Back và Tab/Shift+Tab theo context UI, mouse gọi cùng command.

Modal/chat giữ input: Move/Jump/Select/Execute không lọt gameplay; input mở modal không xác nhận tiếp trong cùng frame.

**UI usability gate P11:** dùng kit panel/button/slot/tooltip/list hiện có để review ở tốc độ thường: tìm món/equip/bán sample không nhầm, nhận/trả quest và next action dễ hiểu, dismiss modal không lọt attack, pending approach có thể hủy rõ, locked skill/exit có reason; thử cả lỗi full bag/đầy HP/sai NPC.

Log do dự/misclick/số bước/giờ sửa và nhận xét người chơi; không khóa ngưỡng thời gian hoặc gọi text-only automation là UX PASS.

**Movement/mob feel presentation:** thử Stage-1 tap và optional one-shot Stage-2 extension bằng deliberate hold/second press khi còn ascent margin theo [movement owner](../01-design/combat-and-character.md#movement-direction); landing/coyote/buffer/drop với rig/camera thật, pose không lái gravity. **Jump 2 và Fall 2 Logical Timeline Samples giữ nguyên**: physics stage khác visual timeline; có thể reuse/hold upward pose, không yêu cầu JumpStage2 animation hoặc thêm samples. Kiểm camera reveal trước landing, short-hop stability và Pixel Perfect/PPU theo [contract](#art-integration) ở representative resolution; nếu subpixel smoothing shimmer thì A/B final-position quantization theo [camera probe](../02-technical/gameplay-runtime.md#camera-vertical-probe), chưa lock hack. Soft separation/reposition vẫn đọc đúng vị trí Sói, không telegraph lệch do visual steering; exact movement/AI thuộc design owner/Technical/PHY-01.
World marker+mini HP và tên/level/current-max HP/bar trên màn hình cùng bind focus life/generation/MapId; không portrait/element/rarity/generic buff panel. Player chết vẫn thấy/cập nhật HP target hợp lệ khi người khác đánh; target đổi đời/xóa hoặc rời retention thì dọn đúng HUD cũ. Một ActiveFocus: item selected có marker/tam giác nhỏ và PrimaryAction glyph pickup, không active enemy marker đồng thời; click item thay combat selection và cancel pending theo Runtime. Pickup fail không cast fallback cùng press. EXPLICIT xa/khác tầng/blocked vẫn có marker trong vùng giữ, Execute hiện reject reason và không tự swap target.

UI đang xử lý là thông tin core online: chặn thao tác lặp cần thiết, giữ dữ liệu đã commit và báo chờ. Timeout/network error khác RNG enhance fail. Preview có thể xem trước hình gear, HUD/world chỉ cập nhật canonical result đúng revision. Enhance success hoặc fail đã tiêu cost chỉ diễn sau ACK; không dùng animation giả làm người chơi tưởng request đã xong.

**Dependency bổ sung:** font có đủ dấu tiếng Việt, số/+/% dễ đọc; test tên dài “Đóng Băng”, “Huyền Nham Cự Thú”, trạng thái thiếu X ô, wager 10.000 và chat 80 ký tự/hai dòng. Text dynamic không bake thành sprite. Chọn world reference resolution/zoom và UI scale **OPEN A12** trước export: so world view rộng khoảng 15/20 u ở mức 3; tại PPU96 tương ứng vùng ảnh 1440×810 hoặc 1920×1080 cho 16:9 trước output scaling.

Kiểm silhouette, Bow6,5 u và telegraph, không downsample tự động về preset 480×270/640×360 cũ. Đây là probe camera, không requirement render resolution đã khóa hay scene mới.

<a id="online-presentation"></a>

<a id="presentation-online-server-authoritative"></a>

## Hiển thị online theo kết quả máy chủ

**Đọc từ:** owner design tương ứng, owner kỹ thuật tương ứng. Local anticipation cosmetic không mở thêm prediction/rollback physics/combat P0. Backend không nằm trên mỗi hit. Reward/enhance/PvP settlement cần durable ACK; Potion đã accepted trình diễn ngay, consume durability xử lý riêng.

Bảng flow dưới là **phương án presentation để thử A11**, không toàn bộ specification đã duyệt. “Ngay frame input” là mục tiêu probe anticipation cosmetic; dùng state/result authoritative là invariant đã chấp nhận. Exact immediate pose/âm anticipation cần đo ở G-N/P12, không điều kiện pass cứng; không thêm tentative projectile branch.

Local slice và Dedicated đều đọc result từ authority; flow server/remote này dành cho TARGET online.

| Bước | Local player | Game Server / remote |
| --- | --- | --- |
| SelectSkillSlot1/2/3 | Chỉ đổi highlight kỹ năng, không chuẩn bị/cast/approach/cost/CD | Selection không là lệnh damage; action đang chạy giữ SkillId snapshot |
| Bấm PrimaryAction (combat branch) | Có thể thử pose/âm chuẩn bị cosmetic khi intent đủ điều kiện; ghi request đang chờ, không giả accepted cast | Intent chụp requested SkillId/target life/MapId; client không gửi trusted targets/damage |
| Validate/start | Giữ UI resource/cooldown canonical, có pending cue nhẹ khi cần; không hiện target impact/HP trừ giả | Server kiểm alive/MapId/class/learned/profile/MP/CD/action lock, chụp source/action origin/weapon visual và startClock, commit cost realtime |
| Accept/reject | Ghép request với actionId, căn phase theo server clock; reject trả pose phù hợp và reason, clear cosmetic anticipation | Remote bắt đầu từ phase còn hiệu lực, không chạy lại windup từ đầu ở packet trễ |
| Release/projectile | Local slash/cast accent có thể anticipate cosmetic; khuyến nghị chờ authoritative spawn để tạo projectile chính trong slice | Authority schedule logical hit; visual event có action/hitIndex/life/origin/aim/travel phase để render |
| Hit/multi-target | Chỉ HitResult mới damage/Crit/NÉ/landed impact; giữ cùng timestamp đối với ordered target sets/spread/nổ | Authority primary/propagation eligibility resolve actual IDs, per-target result/status; remote thấy cùng outcome, không VFX overlap damage |
| CC/Death | Present cancel/freeze/terminal đúng state, bỏ pending hit visual của action bị hủy | Server generation/cancel reason/expiry; unresolved action cancel; visual không gameplay callback |
| Loot/progression | UI pending; pile/reward/durable success theo ACK | Game Server result + backend receipt |
| Potion | HP/MP effect và HUD theo server realtime acceptance, không chờ DB ACK | Persistence pending không replay effect |

Nếu latency làm visual projectile xuất hiện muộn, render ở phase travel hiện tại và nối muzzle trail ngắn để đọc nguồn; không phát một tên thứ hai từ pose release. A11 chỉ probe pose/âm anticipation cosmetic; tentative gameplay projectile và rollback **DROP P0**, không tạo projectile prediction branch.

Cung không cần biến mọi visual arrow thành NetworkObject riêng nếu event/state mô tả travel đủ; cách transport là Technical spike, art không chốt implementation.

**Data/clock proposal** về correlation/action/life/MapId/profile/visual revision, projectile flight, hit resolveTime và status/terminal fields đã chuyển đầy đủ sang [Technical — presentation data](../02-technical/gameplay-runtime.md#presentation-data). Schema vẫn OPEN A11/A15. Art cần state/phase/result để diễn và dedup, không sở hữu message schema hay quyết server tick/transport.

Loại VFX lặp theo actionId/projectileIndex/hitIndex/targetGeneration; cache status theo revision, không phát entry lại ở mọi snapshot. Target death đời cũ thắng Hit/Status đến trễ, respawn không nhận effect cũ. Player death là trạng thái riêng: giữ marker/HUD của target còn hợp lệ, hủy pending và khóa combat.

Join/reconnect dựng status còn hiệu lực, không phát lại damage/reward; map transition dọn hình map cũ và target MapId cũ.

Actor disconnect trong grace15 s vẫn bị đánh; hình ghost không thành invulnerable. Map filter chỉ trình diễn, không disable server root/player khác.

Ở2–4+ player: giữ unique target/arrow/status rules, tránh tốn VFX theo N×mọi khả năng thay vì events thực. WorldUI priority local/selected/Boss, status một instance/target; giảm remote cosmetic ở crowd. Đo frame time/overdraw/allocations/bytes và latency; bốn player là probe, acceptance hiện tối thiểu hai, không capacity claim.

<a id="login-và-character-select-dependency-visual"></a>

## Hình ảnh đăng nhập và chọn nhân vật

**HIỆN HÀNH:** Boot/Main Menu → Login → Character Select → connecting overlay → World. Không Register/forgot password/server browser/Loading Scene riêng/Character Create bắt buộc.

| View/state | Art/UI cần | Dependency cần tránh scope thừa |
| --- | --- | --- |
| Boot/Main Menu | Title/logo chữ, background crop environment, Start/Exit khi flow dùng | Không cinematic hoặc key art bắt buộc; reuse kit |
| Login | Username/password masked, focus/submit/disabled/pending, lỗi dễ hiểu | Admin provisioning/account rules ở design owner/Technical; không UI admin trong file art |
| Character Select | List name/level/class; selected highlight, confirm/back, lỗi list/lease/connect | List hiện chỉ đảm bảo name/level/class. Preview gear **không được giả định backend đã trả equipment** |
| Selected preview | Option rẻ: rig Idle default và class motif; option đủ gear: canonical equipment visual summary read-only | Recommendation default preview +text cho P0 baseline; nếu muốn exact gear, bổ sung dependency read-only summary Technical, không client-state authority |
| Connecting/reconnect | Overlay/progress indeterminate, message và retry/back phù hợp state | Không báo “đã vào World” trước join; không hiện token/ticket/backend thuật ngữ cho player |
| Failure/return | Không có nhân vật/đang trong phiên/không thể kết nối, reason đúng luồng | Không tự thêm nút tạo nhân vật, cấp account hay recovery gameplay mới |

Cụm “Recommendation default preview +text cho P0 baseline” trong bảng trên là **option đề xuất A13**, chưa chọn giữa default và exact gear. Baseline chắc chắn hiện có là list name/level/class; không suy backend đã trả equipment.

Một rig preview reuse Master Pose Schema và Head/Upper/Lower/Weapon Visual Sets, không sprite-sheet riêng màn chọn nhân vật. Không claim cây gear thật nếu chỉ nhận class. Khi data thiếu, default preview có nhãn cấp/phái đủ, tránh placeholder fake Rare III làm người chơi tưởng được cấp đồ. Login dependency là UI states/font/input/focus/background và preview source, không thiết kế lại ticket/lease/account schema.

<a id="art-integration"></a>

<a id="technical-art-contract--baseline-và-phần-cần-kiểm"></a>

## Chuẩn kỹ thuật hình ảnh và nhập Unity

**Owner:** Art sở hữu contract visual/import; owner kỹ thuật tương ứng giữ cách tích hợp runtime/physics. Bảng sau sở hữu canvas/PPU và import target cho [hướng art đã duyệt](#approved-art-direction). Importer/rig production và camera vẫn cần Unity validation.

| Contract | Giữ / đề xuất | Căn cứ và cách kiểm |
| --- | --- | --- |
| Player canvas / character silhouette | APPROVED nguồn mức 3, khung pose 192×192; tỷ lệ đầu/thân và part giữ theo mẫu đã duyệt, author Right + mirror/correction | Weapon/VFX có thể vượt cell; kiểm bounds/silhouette theo mẫu, không resize từng body part để nhét |
| PPU / world scale | 96 cho world art mức 3; 192 px canvas =2 u. 1 logical pixel =3 source px; offset nguồn mức 3 dùng trực tiếp, offset logic chỉ nhân3 một lần | Giữ đơn vị world, tốc độ/range/geometry/collider hiện hành; không nhân physics×3. Fit silhouette với collider bằng probe, không suy hurtbox từ ảnh. Icon/UI có scale riêng |
| Pivot/alignment | GiữBottom-Center(0,5;0); mốc chân/offset chung trên grid pixel | Không crop mỗi pose; Pose Fragments trong cùng resolved composition/PoseKeys, đường chân không nhảy khi equip |
| Padding/transparency | Alpha thật; margin/cell giữ anchor; sheet gutter ngoài cell và atlas padding kiểm riêng ở resolution xuất | Margin/gutter/atlas padding là ba việc khác nhau. Canvas192 không cộng gutter vào sprite rect; không nhân atlas padding theo offset logic |
| Palette | Swatch chung da/outline, ba gear/environment families; skill ấm/lạnh/Linh tím có cue hình riêng | Không hard-lock số màu trước test; outline/contrast và band/rarity phân biệt. Không shader palette system bắt buộc |
| Sheet | Cell xuất cố định theo authoring layout; manifest tách `timeline sample → PoseKey` và `Visual Set + PoseKey → Pose Fragment → spriteRef/socket/order`, duration thuộc timeline mapping | Shared spriteRef hợp lệ; duplicate sheet cells không tính thành hình vẽ mới. Sheet layout không quyết định damage |
| FPS/duration | Giữ preview baseline6/10/8/8/12/12/10/8 theo player state; timeline duration riêng | Attack release/hit đúng design owner; mob loops chọn theo cadence/hành vi, không ép cùng FPS/frame count |
| Naming | Ví dụ `Player_Male_DefaultUpper_SwordSlashB_Main`, `Weapon_Sword_BandII_angle01`, `Mob_Wolf_Move_p03`, `FX_Freeze_Thaw_p01` | Identifier kỹ thuật ASCII/stable, tên display tiếng Việt; PoseKey khác timeline sample index/hitIndex/animation state; tên chỉ minh họa fragment/slice trong cùng set, không set riêng theo class |
| Folders đề xuất | Semantic groups `Characters/{Player,NPC}`, `Mobs`, `Equipment/{Icons,WorldVisuals}`, `Skills/{Icons,Projectiles,MainVFX,Impacts}`, `StatusVFX`, `Environment/{Tiles,Decor,Backgrounds,Foregrounds,AmbientVFX}`, `UI/{Kit,Glyphs}` | Exact physical paths PROPOSAL, chưa tạo/move folder. Giữ player schema/set organization hiện hành; family tags Forest/Mountain/Ancient/Shared giúp reuse, không mỗi rarity/+level một folder. Một source/ref có nhiều role bindings không copy asset giữa Player và Equipment |
| World sorting | Background →back props/terrain →actors →WaterFront/occluding trim →CombatReadable →WorldUI | Full structure chia Back/Front/surfaces; opaque front tránh lanes. Telegraph/critical VFX nằm ngoài actor SortingGroup khi cần phủ world |
| Actor order | Theo [pivot/overlap](#player-visual): Back → Lower → Upper → Head → action weapon → source VFX; per-pose correction khi cần, exact sorting numbers/count OPEN | Probe SortingGroup để tránh chen actor; upper/hand/weapon overlap hai hướng. FX trong group không tự vượt foreground/group khác |
| Anchors/sockets | Root/Feet/Head/Upper/Hip/Grip/Back theo Master Pose Schema; Muzzle/nock/Tip/VFX khi cần; local offsets và mirror nhất quán | Socket visual không gameplay hit origin; shape/hurtbox vẫn server data |
| Timeline/composition sync | Một state/phase clock/actor và class/action profile resolve current Logical Timeline Sample→PoseKeys→Pose Fragments trong selected Visual Sets | Cùng raster refs/transforms/order của composition; swap Armor/Pants chỉ thay set ở channel tương ứng, giữ timeline/PoseKeys/action và các channels khác |
| Flip/scale | Mirror VisualRoot **hoặc** flipX +explicit socket mirror, không cả hai; physics root giữscale1 | Linh scale chỉ visual; non-integer scale/rotation cần test pixel. Không mirror text/worldUI |
| Pooling | Presentation-only pools cho impact/projectile renderer/status/telegraph/feedback/environment thưa | Reset timers/listeners/color/material/phase/parent/action/life/MapId; cancel callbacks cũ; không pool quyết gameplay lifetime |
| Sprite import | Point, Compression None cho nguồn pixel baseline, no mipmaps, alpha, full rect/modular cell cố định; disable read/write nếu không cần | Không max-size downscale sheet; atlas settings/platform overrides phải kiểm riêng, không chỉ texture nguồn |
| Atlas | Khi profiling cho thấy có lợi: thử padding 4 px; UI tắt packing rotation; cân nhắc tight packing theo fragment/slice QA | Packing không đổi pivot/pose semantics; không khóa một atlas, một draw call hoặc hứa zero allocations |
| Camera | Asset PPU96, kiểm output scaling/render snapping ở camera thật | Không snap physics/server positions; test camera/interpolation/Cinemachine và screen ratios trước khóa resolution |

Unity hướng dẫn cùng PPU, Point filter và Compression None cho sprite pixel; atlas có padding mặc định4 và setting rotation/texture riêng.

Đây là cơ sở kiểm import, **không tự pin phiên bản Unity/URP**; spike pin Editor/package thực dùng theo Technical. [Nguồn Unity — chuẩn bị sprite pixel](https://docs.unity.com/en-us/engine/6000.6/manual/unity2d/2d-urp/2d-pixelperfect/prep-sprites), [Sprite Atlas reference](https://docs.unity3d.com/6000.3/Documentation/Manual/sprite/atlas/sprite-atlas-reference.html).

ObjectPool cung cấp cơ chế reuse object, còn reset/dedup/generation ở trên là contract đề xuất của Huyền Lộ, không engine tự bảo đảm. [Nguồn Unity — ObjectPool](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Pool.ObjectPool_1.html). Không thêm lighting stack, Addressables hay package skeletal chỉ để đạt contract này.

**Một độ phân giải nguồn:** production dùng mức 3 đã chốt; không duy trì bộ 1x/2x/3x/4x cho từng output màn hình. Art tự vẽ author trực tiếp mức 3, giữ pixel/alpha và tỷ lệ mảnh. Ngoại lệ sửa alpha của reference chỉ áp theo [SOURCE](../../art-source/references/nso/SOURCE.md); output/camera scaling cần kiểm, không khóa từ GIF preview.

<a id="asset-roles"></a>

### Asset Role — semantic taxonomy để author và bind

Role mô tả asset làm gì, không thêm gameplay system, renderer hay prefab bắt buộc. Stable asset/runtime IDs độc lập filename/folder; dùng tên có role/identity/state mô tả được, không numeric dump làm primary naming. Source/export/imported refs theo lifecycle hiện hành, kê shared refs một lần để tránh double-count.

| Asset Role | Mục đích / binding |
| --- | --- |
| Player Pose Fragment | Representation theo PoseKey trong Visual Set; contract player hiện hành |
| NPC Visual Frame | Full-body idle/work/gesture đơn giản; không player modularity |
| Mob Visual Frame | Body raster reuse qua presentation states; Mob Visual Definition bind |
| Equipment UI Icon | Bag/slot/details; không world gear renderer |
| Equipment World Visual | Ref tới Visual Set/weapon appearance hiện hành; không thêm equipment channel |
| Skill Icon | Skill/HUD/tooltip; không execution cue |
| Projectile Visual | Travel đọc action/result; không hit collider authority |
| Main Skill VFX | Main Execution Cue của một cast; giữ one-main-VFX |
| Impact VFX | Landed result tại actual target/clock |
| Status VFX | Status đã resolve, expiry/category theo authority |
| Telegraph VFX | Cue đòn/vùng/mốc đang báo theo Boss/combat owner |
| Environment Tile | Terrain/structural visual; semantic Tilemap/data giữ collision |
| Environment Decoration | Props/clusters pass-through hoặc surfaces được author rõ |
| Background | Lớp nền contrast thấp, không gameplay collider |
| Foreground | Lớp che viền có kiểm occlusion, không gameplay collider |
| Ambient/Environment VFX | Flow/leaves/smoke/ripple cosmetic, không hazard |
| UI Kit / UI Glyph | Primitives/panels/glyphs theo input binding; không bitmap gameplay screen |

Taxonomy route về sections sẵn có, không bắt một asset một file độc quyền: weapon fragment/gear world visual hoặc texture dùng cho cả impact và ambient được reference/reuse có ghi role, không export bản trùng để đủ cây folder.

<a id="first-art-probe"></a>

### First Art Probe — minimal Kiếm và Cung

**CHƯA CHẠY; đề xuất nghiệm thu, không triển khai trong lượt docs.** Thử cùng camera gameplay scale/movement và rig/canvas/PPU theo [contract](#art-integration) trước cả catalog; chưa đổi 26 Logical Timeline Samples lock.

1. Một Master Pose Schema + Pose Template Sheet sample với Head Visual Set mặc định, Default Upper Set, Default Lower Set, Thanh Phong Y, Thanh Phong Khố, Khuyết Nhận Kiếm và Linh Vũ Cung + arrow. Mẫu Cung đầu tiên dùng Linh Vũ Cung hiện hành trong catalog, không tạo item mới. Khuyết Nhận Kiếm giữ basic Tân Lữ; Linh Vũ Cung dùng profile Cung hợp lệ. Thêm Upper/Lower Visual Set B fixtures nhỏ hoặc placeholder có nhãn để kiểm mix chéo với sets A bind từ Áo/Thanh Phong Khố; không full bands/catalog hoặc class-switch gameplay.
2. Coverage: Idle 3/4 Left/Right, side action/Run, Jump/Fall, Sword S1/S2 (A/B) và S3 fixture, Bow draw/release S1/S2 ABC/ABA/AAA và S3 fixture, Back↔Hand, Hit/reuse và pop/fall→shadow. Land dùng lại trước; turn/draw-sheathe strip và stance chân riêng chỉ nếu thiếu readability. Giữ cùng action clock/hit contract, không AnimationEvent damage.
3. Kiểm raster modular + offset trên cùng mẫu: 3/4 Idle→Run, chạy→Idle cùng facing ngay/delay, focus-only idle, recovery→idle và Execute S2 liên tiếp; quay đầu/chạy ngược action/air theo policy hiện hành. Đổi Sword/Bow, áo/quần, gear swap giữa action nếu gameplay cho phép; ghi delta pose thật chứ không chỉ xem một outfit vừa khít. Tối thiểu kiểm Default Upper Set + Default Lower Set, Upper A + Default Lower Set, Default Upper Set + Lower A, Upper A + Lower A, Upper A + Lower B, Upper B + Lower A và Upper B + Lower B; A/B là Visual Set fixtures, không slot names; thiếu B thì ghi coverage chưa đủ, chưa khóa reuse/budget.
4. Xuất alpha cell cố định; import/slice/pivot và socket theo [pipeline](#art-integration). Kiểm hai hướng và transitions Idle→Run, Run→Jump, Jump→Fall, Idle/Run→Attack: cổ/head, eo/hip, tay/string/nock, vạt/tay áo không gap hoặc trượt. Stowed/Back→Active/Grip→Stowed/Back cùng Master Pose Schema cho Sword/Bow, không đổi character proportions theo weapon. Kiểm carry/canvas, clipping/ghost, mirror/correction không đảo sai tay/bao, pixel jitter/foot pivot và mốc hit/release ở camera thật; equipment vẫn đúng khi tắt skill VFX.
5. Player death: authority→pop/fall→shadow, hide gear, duplicate/late/stale event, revive/map reset; camera/dead state/focus không theo offset visual. Online timing xác minh sau G-N, không local fixture pass thay evidence mạng; P06 mob giữ nguyên.
6. Manifest dự kiến đủ tám state/26 Logical Timeline Samples theo direction hiện hành, ghi cả ô chưa dựng và unique/reused sprite, socket-only/VFX-only/optional pose; subset/placeholder không chứng minh reuse của ô chưa thử. Đo giờ tạo/sửa/export/socket/import/QA/rework và ảnh loại. Kết luận cách tích hợp Unity, reuse, facing/carry, effort/outfit, visual consistency và review mapping/reuse trong 26 Logical Timeline Samples (A01/A02/A12/A17) trước nhân catalog. Chỉ đánh dấu pass khi có asset/runtime evidence.

### File lifecycle và pose/socket data

**Đường đi asset:** editable source theo [pipeline và preview](../00-development/tooling-and-assets.md#duong-di-asset), gồm ngoại lệ nhân vật gộp tại `art/characters/` → PNG được chọn tại `apps/client-unity/Assets/GameArt/` → Unity import tạo sprite refs + `.meta` → definition/prefab theo gate. Pipeline sở hữu thao tác và provenance. PNG export chính là imported asset, không thêm bản PNG “runtime”; Library cache không version.

Đợt setup chưa tạo asset/preview scene mới; import pass không chứng minh art hoặc gameplay acceptance.

Mẫu tiếp theo dùng project hiện có và runtime fixture đúng gate khi đã có production base.

Mỗi export có stable asset ID, source path và revision. Sửa source rồi export đè đúng file; retain `.meta` khi rename/move. Sheet layout đổi thì kiểm lại slice refs, không chỉ tên PNG. Font/license và file gốc của asset ngoài được giữ cùng nguồn.

**Master Pose Schema / visual manifest — presentation only, exact fields OPEN:** `PoseKey` và schema revision; timeline sample/profile→PoseKeys mapping với duration/phase riêng; character root/origin, feet/ground, head, upper-body, hip/lower-body anchors; hand/grip, back weapon socket; Visual Set→Pose Fragment→raster refs/optional Render Slices, local offsets và optional rotation/flip/correction/order metadata.

Muzzle/nock/Tip/VFX anchors thêm khi cần. Artist và runtime dùng cùng convention; nhiều samples dùng cùng PoseKey và nhiều PoseKeys reuse spriteRef đã kiểm là hợp lệ. Không có damage, MP, range, cooldown, gameplay hitbox hoặc quyền đổi hit moment trong manifest.

**Engineering recommendations / ART PROBE:** schema revision và compatibility check của visual set phải chỉ ra missing PoseKey/anchor/fragment. Required grip/back/hip/head mapping cần validation, không âm thầm dùng offset0; optional socket có fallback được khai báo.

Khi thiếu visual resource, dùng fallback đã kiểm đúng pose hoặc giữ hình compatible trước đó kèm diagnostic dev; không che lỗi bằng body layer, tự unequip hay đổi gameplay. UI preview và world dùng cùng mapping contract nhưng instance phase/material riêng.

**Pose/offset source A02:** author tọa độ đầu/hip/Grip/Back và góc/hình weapon trong pose data cùng source master, Unity adapter đọc chúng; không sửa hai bảng data và Transform độc lập. Với canvas gốc trái-dưới và chân `(96,0)`, điểm `(u,v)` đổi local thành `((u−96)/96,v/96)`; exporter gốc trái-trên đổi Y một lần. Part PNG có bounds riêng phải giữ offset vào canvas, không ép pivot từng mảnh về chân riêng của nó.

Mirror cả điểm/hình đúng một lần ở VisualRoot. P01/P02 kiểm tay không trượt, nock/release đọc đúng, equip không restart clock và reset đủ offsets/order khi đổi life/map/preview.

### Visual language — áp dụng mẫu đã duyệt

[Chuẩn art](#approved-art-direction) sở hữu tỷ lệ, chất nét và reference; không mở lại việc chọn style ở mỗi lô. Palette cụ thể/motif mới review trong cùng phong cách, không cần khóa HEX/số màu toàn game.

- Character/gear/mob: so cạnh mẫu ở cùng scale; đầu/mặt đọc rõ, áo/quần ghép sạch, tay nắm/vũ khí không mất dáng khi đổi pose. Quái đủ lực và phù hợp world, không làm cute hơn mẫu đã chọn.
- Environment: cùng độ chi tiết/mảng sáng tối; lane/edge đứng được rõ, nền giảm contrast, foreground không che actor/telegraph. Solid và one-way khác shape, không chỉ màu.
- Combat: Kiếm ấm/Cung lạnh/Linh tím kèm cue hình; cast theo người, projectile theo đường phát, impact/status theo actual target. Cung Fly có thể bắn chéo xuống đất; không tự nâng quái lên, không bê bục minh hoạ vào map. VFX hết sau hit được nhưng đuôi pose không thu tay trước khi kết thúc động tác; không kéo action/damage clock để khớp clip.
- UI: kit/panel nhất quán với world, font Việt đọc được; giữ thông tin focus/disabled/error/rarity, không bake text động vào tranh.

### Provenance tối thiểu

Record nguồn/export/author/license và trạng thái tự vẽ/modified/borrowed-demo theo [Tooling owner](../00-development/tooling-and-assets.md#duong-di-asset); phạm vi demo và phần cần thay theo [demo policy](../00-development/tooling-and-assets.md#demo-art-policy). Art review kiểm record đi cùng đúng asset IDs/revision, không tự gán quyền của cả pack từ một ảnh mẫu.

<a id="production-accounting"></a>

<a id="production-accounting-đếm-công-cần-làm-không-đếm-itemanimation"></a>

## Ước lượng công vẽ và tích hợp

**Đơn vị đếm:** pose key là tư thế cần đọc; frame/ô logical là mẫu trên timeline; sprite outcome là ảnh raster khác được xuất; variant là sửa từ mẫu; module là họ part; preset là cấu hình VFX; placement là instance đặt trong map. Một ảnh dùng ở năm ô vẫn một ảnh, nhưng cả năm chỗ ghép/timing phải kiểm. Recolor xuất PNG khác là ảnh variant, không công vẽ dáng bao mới.

**Cách tính công hiện tại:** tách vẽ pose mới, sửa variant, xuất/cắt ảnh, gắn socket/nhập Unity, đặt map, QA và sửa lại. CURRENT phải đo mẫu player/3/4-side/outfit swap/Sword-Bow/carry/shadow và room/UI nhập chạy được; hiện CHƯA ĐO, tổng ảnh/giờ vẫn OPEN A17.

Tra đầy đủ [pose reuse và estimate player](#player-s0) và [các family/công sản xuất](#family-scenarios) tại [accounting theo family](#derived-production-scenarios). Các bảng giữ toàn bộ giả định/dedup, phép cộng, workload và ma trận QA; số suy ra chưa phải số asset đã sản xuất.

<a id="art-tool-workflow"></a>

### Quy trình sản xuất mẫu art

**Ưu tiên hiện hành:** tự vẽ/sửa tay trong Aseprite theo mẫu đã chốt; Pixelorama là lựa chọn thay thế. PixelLab web/Aseprite/MCP chỉ hỗ trợ khi task cần và có trần credits, không là prerequisite hoặc lý do hoãn art thủ công; [Tooling](../00-development/tooling-and-assets.md#pixellab) giữ account/quyền/ngân sách. Không mua/tạo full catalog từ estimate chưa đo.

Chọn mẫu nhỏ theo [minimal player probe](#first-art-probe): 3/4 Idle/side, outfit swap, Sword/Bow/carry và shadow; một mặt địa hình/icon/impact thử riêng khi cần. Giữ reference/palette/canvas/pivot; xuất ảnh, sửa outline/alpha/màu/tay nắm/căn lớp trong editor pixel (Aseprite hoặc Pixelorama), rồi cắt/nhập Unity ở camera thật.

Kiểm preview/import theo [workflow](../00-development/tooling-and-assets.md#preview-nhan-vat-va-quai-tren-gi); runtime acceptance cần fixture đúng camera/timeline. Công cụ thiếu công đoạn cần kiểm thì ghi thiếu evidence và dùng placeholder có nhãn cho pipeline; không kết luận Unity integration đạt từ preview.

Mỗi output sau QA thuộc đúng một nhóm **dùng trực tiếp / dùng sau sửa / loại bỏ**. `Dùng trực tiếp% = pass không sửa / tổng output`; `dùng sau sửa% = pass đã sửa / tổng output`; `dùng được tổng% = (hai nhóm pass) / tổng output`. Đếm cả output thất bại và cỡ mẫu, giờ sửa/cắt/gắn socket/nhập/QA/làm lại theo loại. Chưa chạy ghi **CHƯA ĐO**, không đoán 70/80/90%.

PNG đẹp nhưng chuỗi pose/tay áo/socket lệch thì animation chưa pass; một frame đạt không chứng minh cả strip đạt.

Dùng số đo và thời hạn đồ án để ưu tiên tự vẽ/sửa tay, giảm polish hoặc dùng tạm asset có nguồn rõ theo demo policy; ghi riêng art tự vẽ, art đã sửa và borrowed-demo. Đánh giá công của **mẫu đã nhập chạy được**, không theo credits/ảnh đẹp nhất. Chi tiền là bước sau evidence; không tự mua gói. Gate/nguồn lực xem [Kế hoạch triển khai](../04-production/roadmap.md#art-workflow).

<a id="tra-cứu-open-decisions"></a>

## Tra cứu quyết định chưa chốt

Options/trade-off visual tại [Art decisions](#art-open-decisions); gameplay/runtime/persistence ở semantic owner theo [index](../README.md#open-decision-index). Ma trận thử thuộc [Kiểm thử và cân bằng](../04-production/playtest-and-balance.md#art-validation).

A01/A02/A14 chi phối pose/modular và công; A03 giữ tám ô và các slot stat/icon-only; A04/A05/A06 liên quan concept/timing/Cung; A07 Dummy; A08/A15 death/corpse/loot; A09/A10 terrain/route/LoS và tham số Return còn probe, roster đánh xa đã chốt; A11/A13 online/Character Select; A12 camera; A16 Boss; A17 accounting. CURRENT/DEFERRED do Roadmap sở hữu.

Phong cách và raster theo pose đã duyệt; chưa probe không biến count/import/camera thành nghiệm thu; mốc gameplay hiện hành đọc design owner.

---

<a id="derived-production-scenarios"></a>

<a id="accounting-tham-khảo-theo-family"></a>

## Khối lượng tham khảo theo nhóm asset

Các giả định, phép cộng và giới hạn dưới đây là kịch bản có thể thay bằng evidence; player đã cập nhật cho hướng 3/4/carry/shadow. Đây là dữ liệu tính thử, chưa phải manifest hoặc budget đã được duyệt. [các mục liên quan](#production-accounting) là điểm vào accounting hiện tại.

<a id="player-s0"></a>

<a id="b1-kịch-bản-player-s0-có-thể-kiểm-lại"></a>

### Player: pose reuse matrix và effort — PROPOSAL

| Nhóm pose / kiểm | Head Visual Set | Upper Visual Set hoặc Default Upper Set | Lower Visual Set hoặc Default Lower Set | Weapon Visual Set |
| --- | --- | --- | --- | --- |
| Idle Left/Right 3/4 | Reuse theo góc + head offset/correction | Silhouette 3/4 đúng neckline/waist | Stance/feet khớp hip | Back/Hand silhouette theo phase |
| Run / Jump / Fall | Reuse khi góc khớp | Tay/vai/torso theo Master Pose Schema, reuse hoặc redraw khi cần | Chân/contact/apex theo cùng sample | Socket/offset theo pose, không ảnh mới cho từng ô |
| Sword / Bow action | Đầu/neck đúng action facing | Swing/draw fragment gồm arms/hands, class profile chung giữa outfits | Reuse locomotion/stance nếu compatible; correction khi probe cần | Hand/Back; angle/shape variant chỉ khi chất lượng cần |
| Hit / recovery | Offset/correction đúng phase | Không restart action khi flash; dùng pose hợp lệ | Giữ locomotion/contact phù hợp | Theo action/weapon snapshot |
| Player death transition / shadow | Reuse transition rồi hide | Reuse transition rồi hide; không outfit corpse | Reuse transition rồi hide | Hide khi vào shared shadow |

**Raster budget OPEN:** sau P01/P02/P03 và effort P15 mới quyết số rasters trong từng Upper/Lower/Head Visual Set và defaults, weapon angle/shape/carry variants và pose nào reuse/mirror/correction. **26 Logical Timeline Samples LOCKED** là coverage timeline; có thể reuse cùng sprite, đổi offset/hold, reuse head/lower qua action hoặc socket transform.

Không suy ra mỗi item cần 26 unique sprites và không đặt count từ theoretical matrix.

**Công =** author Master Pose Schema + Pose Template Sheet + tạo/sửa Pose Fragments từng Visual Set + export/slice + anchors/socket/order/import + integration/QA/rework. Pose Template Sheet không phải một bộ body rasters runtime cần cộng thêm. Manifest kê ảnh thực mới/reuse/render slices và correction; một slice tăng setup/QA dù dùng cùng nguồn.

Đổi Kiếm/Cung band không redraw Upper/Lower; không author `Class × Armor × Pants × Weapon × Timeline Sample` full sprites. Tỷ lệ theo mẫu đã duyệt; raster counts/corrections và effort chốt sau Unity sample, không claim reuse 100% hoặc tiết kiệm một tỷ lệ cố định.

13 gear Visual Set bindings (4 Sword +3 Bow +3 Armor +3 Pants) và hai default outfit sets mô tả catalog binding, không phải thêm gameplay items; Head Visual Set và shared shadow là visual roles riêng, Master Pose Schema là contract dữ liệu và Pose Template Sheet là reference authoring. Những bindings này không là renderer count, atlas count hay unique raster budget.

<a id="family-scenarios"></a>

<a id="b2-tổng-quan-các-family-còn-lại"></a>

### Tổng quan các family còn lại

| Asset family | Unique frame/sprite trong kịch bản | Variants/reuse | Workload chưa thể quy thành số ảnh/giờ |
| --- | --- | --- | --- |
| Normal mobs | 7 rigs/7 identities; initial ~5–8 unique BODY rasters/representative rig là [ART PROBE, không cap](#mob-visual) | Trúc Giáp Thú là body riêng, thêm recolor outcomes chỉ theo manifest thật; Linh reuse normal + overlay | Đánh xa đã chốt; kê Attack rasters reuse hoặc key mới thật cần, source/target anchors, đạn/trail/impact chung và công setup; anticipation/hit/death/camera QA quyết thêm đúng pose thiếu |
| Boss | 1 rig /28 core pose, optional+4 roar — PROBE/OPEN | Claw reuse Basic, Dư Ảnh chỉ tên; Cuồng/Slow overlays | Bespoke telegraph/action/readability; không normal-mob cap hoặc cost/frame player |
| Dummy | 1 prefab visual /6 pose | Một pool dùng Q3/Q6/training, số placement theo validation | Shared HP/life/credit/respawn, không dummy system/DPS Meter |
| NPC | 7 sprite toàn thân /14 idle; optional+6 →20 hình | Props/source templates chung | Setup menu/khu chức năng/anchors/occlusion; không 7×26 hoặc 7 portraits bắt buộc |
| VFX | **10 family chức năng** bên dưới, không 10 PNG | Profile/weapon/target reuse config | Frame count sau chọn sprite/particle/mask; overdraw/pool/reset/online QA |
| Terrain | 3 chất liệu, topology 17 +cosmetic4/họ →tối đa 63 hình các mục liên quan | Collider semantics/template chung, mirror/dedup có thể giảm | Room authoring và edge/route QA, không 8 maps×63 |
| Mini building | Ví dụ gỗ 10 logical modules /8–10 hình các mục liên quan | Cầu/mái/cột lặp; stone có thể dùng terrain | Chưa có layout hoàn tất để chốt stone kit và full-asset dimensions |
| Full structural assets | Danh mục cần review: forge station, broken/quest seals, Huyền Môn, Boss landmark | Ba seal anchors dùng một motif, back/front slice; waterfall ở nhóm riêng | Chốt mỗi landmark sau blockout; không tự áp một asset độc nhất mỗi map |
| Background/decoration | 3 environment families; hub reuse | Palette/crop/clusters, props dùng lại nhiều roots | Số silhouette/prop phải từ blockout+camera; chưa derive được tổng nên không đoán |
| Animated environment | Thác12 ô; nếu dùng: flow4, ripple 3–4; puddle2 static, leaf 1–2, puff 1, flame 4 | Flame Burn dùng chung khi phù hợp; puff/dust dùng lại | Không cộng flame/texture hai lần vào tổng; cần manifest shared refs |
| Items/icons | Base 55 physical trước quest collection +Q2:1 đã duyệt→56; thêm candidate6 collection→62, không final catalog/bitmap count | Food status reuse, rarity/+n overlay; collection icons reuse motif/vải/sigil | Motif mới/clean crop/tier accent phải ghi riêng; không mỗi binding một tranh hoàn toàn mới |
| Common UI | 21 primitives/chức năng các mục liên quan | Panel/button/slot compose; nhiều states tint/mask/text | Layout/bindings/font/focus/pending/error; screen-specific art chỉ phần thật cần |
| Map content placement | 8 roots/5 farm maps; số pocket/slot mới OPEN/TUNABLE | Stable quest/source IDs theo World owner | Re-author nhánh/nhiều tầng/cụm độc lập, colliders/exit/safe strips/Boss exclusion; reuse art vẫn tốn công editor/QA |

Mười VFX family để không giấu scope trong “4 active”: **(1)** sword slash, **(2)** arrow/flight kể cả generic mob config, **(3)** signature line/wave, **(4)** explosion/burst, **(5)** landed impact, **(6)** telegraph cone/ground/landing, **(7)** statuses Burn/Freeze/Slow, **(8)** aura Linh/Cuồng, **(9)** beneficial heal/MP/Food/revive, **(10)** kết quả reward/loot/enhance/death cosmetic.

Family là nhóm reuse/QA, không buộc một prefab đa năng. Status family cần ba ngôn ngữ khác nhau, không gọi cùng một tint là đủ cả ba.

Frame probe slash4/wave4/burst5/impact 3/Freeze shell 2+thaw 3/flame 4 ở các mục liên quan có lý do theo phase. Particle/glint/sigil thường chỉ một primitive; không cộng mỗi lifetime tick thành frame. Main active có sáu SkillId bindings; unique preset/bitmap theo reuse manifest, không ép sáu families; normal/telegraph/status ngoài active được tính độc lập.

Tổng sprite VFX chỉ chốt sau manifest xác định shared textures và technique, tránh double-count flame/aura/arrow.

**Cách ra production cost thực:** đo giờ riêng cho tạo pose template mới, sửa silhouette variant, recolor/cleanup, export/slice, socket/sorting setup, integration, QA và rework. Ước lượng `Σ(số pose mới×giờ/pose mới + số sửa variant×giờ/sửa + công setup/QA)` từ slice đạt chất lượng, không từ credit hoặc phép nhân item count.

Ghi cả lần sửa Bow và Death thất bại; không dùng lần recolor nhanh nhất làm tốc độ vẽ toàn bộ Boss. Chưa có asset/slice nên **không có căn cứ chốt tổng giờ**.

Ma trận QA tối thiểu: mỗi Upper Visual Set bind từ Armor với Sword Attack và Bow draw/Skill; mỗi Lower Visual Set bind từ Pants với Idle 3/4 Left/Right, Run/Jump/Fall và player death reuse→hide; cả 7 weapon với Attack, 6 weapon class với Skill, ở hai hướng; một số mix-band mặc chéo và default/unequip.

Nếu kiểm toàn bộ: 4 Upper Sets (ba Áo + default)×4 Lower Sets (ba Quần + default)×7 Weapon Sets=112 visual combinations trước hướng/pose, nhưng không vẽ 112 rigs. Kiểm theo part/contact và ca mix-band rủi ro, không giả bỏ integration nhờ reuse.

<a id="huyền-lộ--phân-tích-art-hình-ảnh-và-production"></a>
<a id="working-spec-end"></a>

<a id="early-bow-art-minimum"></a>

## Mẫu Cung tối thiểu cần làm sớm

Kiếm kiểm S1 và S2 A/B primary-proximity ngang ưu tiên Cung S2, S3 fixture, weapon grip/socket và timing. Cung kiểm S1 cùng S2 Spread hiện hành, draw → release → recovery, bow/arrow socket, focus/range và kite trên cùng room/movement setup. Placeholder chỉ được dùng nếu có silhouette và timing đủ đọc. Chưa làm full Bow outfit/family/VFX catalog; không thay S2 bằng Xuyên Tiễn hoặc thêm hold-repeat.

Protocol chung ở [early probes](../04-production/playtest-and-balance.md#early-two-class-probe).

Food HUD đọc được icon/state/duration, gần hết/expiry và reason thiếu MP; presentation đọc authority, không auto-consume. Tham số gameplay thuộc [Trang bị và kinh tế](../01-design/items-and-economy.md).

<a id="potion-presentation-boundary"></a>

## Phản hồi hình ảnh khi dùng bình

Accepted Potion result của Game Server cập nhật HP/MP/HUD và heal/MP VFX ngay trên server timeline, không đợi PostgreSQL ACK. Reject không hiện heal. Durable pending chỉ là trạng thái đồng bộ; ACK không phát effect lần hai. Loot/reward/upgrade/escrow success vẫn theo durable receipt. Xem [Potion ordering](../02-technical/gameplay-runtime.md#potion-ordering).

**RPG navigation — chức năng giữ, shell còn PROPOSAL:** Hành trang, Trang bị (tám slot + preview), Thuộc tính (STR/VIT/INT/AGI/unspent), Thông số (HP/MP/ATK/DEF/ACC/EVA/Crit/MoveSpeed/Class/Lv/EXP), Kỹ năng và Nhiệm vụ đều phải dùng được bằng keyboard. Nếu dùng shell chung, Tab/Shift+Tab đổi view; Navigate chọn ô/action, Confirm xác nhận, Back lùi. Mouse gọi cùng commands/validation. Slot weapon trống mở bag lọc Vũ khí; Store/Take chỉ tại kho, Buy/Sell chỉ tại shop. Exact layout và physical menu key còn OPEN, không khóa I/C/Q.

Thuật ngữ character art theo [glossary owner](#character-art-terminology): Logical Timeline Sample là mốc timeline, PoseKey là visual pose ID, Pose Fragment là representation được resolve trong Visual Set, raster là ảnh pixel. Từ `frame` vẫn dùng khi thực sự chỉ render frame, raster animation frame hoặc timing kỹ thuật khác.

<a id="mach-an-motif"></a>

<a id="mạch-ấn-xuyên-world--proposal-mở-rộng-motif-exact-concept-probe"></a>

## Đề xuất họa tiết Mạch Ấn xuyên thế giới

Một motif nhỏ tái dùng: nét nối/đường mạch và dấu ấn đứt/gắn lại, không một asset family lớn. Vân Khê Thôn/Sương Hoa Nguyên chỉ crop nhỏ trên bia/gear/props; Trúc Ảnh Lâm rõ ở BrokenSeal/aura; Xích Nham Cốc dấu đục/mạch bị phá trên ba seal; Cổ Ấn Cấm Địa lớn hơn ở cổng/cột/Boss landmark, vẫn cùng ancient kit/sigil. Skill/VFX có cùng cue nét nhưng khác shape/nhịp theo action, không thêm entity/pet/CC.

Intensity/size/palette cụ thể là PROBE, không thay lore/biome/skill counts.

Readability của Huyền Lộ dùng top rim sáng, mặt đứng tối, mái/tầng có support, biome edge material, props tre sparse, silhouette và hiệu ứng gọn. Dựng bố cục theo geography/collider và motif riêng; provenance/sample QA trước production rộng.

<a id="primary-focus-visual"></a>

<a id="activefocus--map-info--inventory-visual-sync--current-direction"></a>

## Hiển thị mục tiêu, thông tin map và hành trang

[Runtime](../02-technical/gameplay-runtime.md#active-focus) sở hữu input/transitions, Art chỉ presentation. Một marker actionable cho Enemy/PvP/GroundItem/NPC/Landmark; combat miniHP/HUD chỉ combat branch, noncombat đổi cue theo type. Explicit GroundItem marker nhỏ nhìn được giữa piles; không icon tương tác song song active enemy. Quest/service marker !/? là trạng thái khả dụng, không actionable focus thứ hai.

Hover/candidate cue nếu cần phải yếu và khác selected (**OPEN exact styling**).

NPC PrimaryAction mở contextual root, quest option preselected khi hợp lệ; Talk là option. Opening press không Confirm; modal header/breadcrumb/pending/reason đọc kết quả server. BrokenSeal/ChiselMarks/SealScar/trụ Xích cũ tiếp tục environmental lore, không mặc định checkbox; Q11 restored placements reuse Ancient motif trên nhiều maps chưa chọn, không author toàn bộ ba seals ở Xích theo graph cũ.

Map Info panel nhỏ tên map + ordinary total/Linh subset/NPC/Boss hiện hành theo [World](../01-design/world-and-content.md#map-population-info). Exact layout/text/colors OPEN; pending/reconnect/mapchange cue tránh stale truth. Không coordinates/pockets/ping/arrow Linh; ordinary total không cộng Linh hai lần. Reuse text/panel kit, chưa tạo assets hoặc bitmap budget mới.

Inventory60/60, quantity picker và total Buy/Sell; Split quantity+empty-slot, Sort/Merge explicit, Discard confirmation nêu permanent destroy/no-ground. Stable-ID selection/survivor mapping theo Runtime. Quest item subtle background/overlay, unsellable/undiscardable disabled reason; palette OPEN, nền trắng không permission.

Equipment details gọn ReqLv/Class với unmet đỏ nhẹ, stats dễ đọc/modest colors; comparison compact optional, không mặc định delta kép mọi stat.

Composition theo [Master Pose Schema](#master-pose): Head Visual Set + Upper Visual Set + Lower Visual Set + Weapon Visual Set; Q3 Quần/Q4 Áo visible, Boots/Ring/Necklace/JadeCharm/SpiritSeal stat/icon; LeftRight/Idle3/4/RunJumpFallSide/AttackSide, Back/Hand, **26 Logical Timeline Samples LOCKED**. Không đổi one-main-action/VFX, SwordS2 dùng nguồn46 theo [bảng hình đã chọn](#six-skill-visual), BowS2 one release/ABC-ABA-AAA. Updated icon accounting là conditional bindings6, không6 bitmap mới và material Q11 exact vẫn OPEN.

**Arena revision5 —2026-11-30:** Bỏng1013–1016 dùng bản density1 khớp atlasclient rồi upscale3×nearest vì ba ảnh density3 nguồn có nền đục sai alpha; Small290 giữdensity3 và fitting nhỏ hơn. CungS2 chuyển cả channel tinh thể/nổ xuống actual landed targets, caster chỉ giữ bow/charge riêng. SourceVFX giữ accepted origin/facing qua locomotion, không mirror với hướng chạy sau lock. Linh dùng HPbar lớn hơn và ornament1082/1084 nhẹ ở chân; reuse art không thêm status gameplay. Revision6 ghép nhà gỗ/cửa nan/mái ngói mộc bằng kit1, sàn mỏng treo dây leo theo Suối Akagi bằng kit2 và cầu phủ kín hai bờ sông có trụ theo Làng Chài; bậc đất đặc sát bờ. MapArena duy nhất126u,27slot. [Nguồn/audit và thông số](../../art-source/probes/combat-arena/nso-audit.md#revision5--ảnh-nguồn-khóa-action-và-sân-mở-rộng).

**Arena revision7 —2026-11-30:** ghép nguyên ma trận/tỷ lệ nhà của nguồn058, thay phần tự xếp bậc/nhà hộp; đổi tường đỏ/cửa kính/đèn chữ sang gỗ/cửa nan và mở biên nối các tuyến hiện tại. Nhiều mặt đứng gốc cùngX được giữ riêng; ngoại lệ so sánh địa hình theo [Runtime](../02-technical/gameplay-runtime.md#runtime). Thứ tự pose/channel/tên của source được căn theo chuẩn bị→phát→trúng rồi giữ tail40ms (S3:60ms), thay cách làm chậm toàn bộ bằng80ms. Burst đầu haiS3 kết thúc trước80ms; hiệu ứng đầu cung xuất hiện trước tên bay. KiếmS2 giữ mảnh sweep dùng chung sprite với impact; chỉ victimchannels củaCungS2 chuyển tới quái. CungS2 hiện một tên tới primary rồi tia lan. Quái134 bay hai chiều theo type4 với nhịp cánh1,1,0,0 trên30Hz và nghỉpose0; độ cao/box, speed và attack interval là tuning local theo game, không tuyên bố mô phỏngNSO y hệt.
