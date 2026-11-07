# NSO — tham khảo giao diện

Bộ này để xem NSO dùng mảnh nào và bố trí từng nhóm màn hình ra sao. Có đủ **tám nhóm**, một bảng tổng quan và một bảng mảnh PC mức 3. Mỗi bảng lớn tách riêng để đọc rõ.

**Ảnh màn hình là bản dựng minh họa cấu trúc đọc từ mã Java local, chưa phải ảnh chụp client chạy thật.** Khung/font Java phóng nearest ×3, icon dùng Small/3 của server local; bố cục có điều chỉnh để đọc rõ, không cam kết khớp từng pixel client. Mảnh PC 2.1.9 được giữ riêng để so nét và hoa văn; chưa xác minh hai phiên bản có cùng bố cục. Bộ này chưa chốt giao diện Huyền Lộ và chưa nhập Unity.

![Tám nhóm giao diện](overview.png)

## Mở từng nhóm

| Nhóm | Xem ảnh | Điểm nên quan sát |
| --- | --- | --- |
| 1. HUD | [Trong trận](01-hud.png) | Khung HP/MP/EXP, mục tiêu, ô chiêu đang chọn, phần che hồi chiêu, thời gian trạng thái và thông báo nhận đồ |
| 2. Hành trang / trang bị | [Hai cửa sổ](02-inventory-equipment.png) | Lưới sáu cột, stack, viền chọn, thông tin món đồ và các slot quanh nhân vật |
| 3. NPC / nhiệm vụ | [Thoại, lựa chọn, chính tuyến](03-npc-quests.png) | Thoại gắn nhân vật; thẻ lựa chọn; bước nhiệm vụ đã xong/đang làm/chưa tới |
| 4. Cửa hàng / rương | [Mua đồ và lấy đồ](04-shop-storage.png) | Cùng lưới vật phẩm, đổi tab hành trang để bán/gửi; số lượng và giá trước khi mua |
| 5. Kỹ năng / tiềm năng | [Hai cửa sổ](05-skills-attributes.png) | Dải icon, thông tin chiêu, cấp yêu cầu, điểm còn lại và dòng thuộc tính đang chọn |
| 6. Nâng cấp | [Chuẩn bị, xác nhận, kết quả](06-enhancement.png) | Món hiện tại → mức dự kiến, ô đá, chi phí/xác suất và lời nhắc kết quả |
| 7. Bản đồ / nơi đến | [Bản đồ thế giới](07-map-destinations.png) | Điểm chọn trên bản đồ và nút “Chuyển đến”; xem giới hạn bên dưới trước khi áp vào Na Di Phù |
| 8. Đăng nhập / nhân vật | [Ô nhập và ba vị trí nhân vật](08-login-characters.png) | Focus ô nhập, mật khẩu, vị trí được chọn, vị trí trống và preview |

[**Mảnh PC mức 3 ở kích thước gốc**](parts-pc3.png) · [Bản đồ thế giới PC nguyên ảnh](assets/pc3/wm.png) · [Mapping, hash và trích đoạn mã](manifest.json).

## Những gì đọc được từ nguồn

**Khung dùng chung.** Phần lớn cửa sổ không có một ảnh nền hoàn chỉnh riêng. `nameEJ` vẽ nền, đường viền và ghép góc; ô vật phẩm cũng được vẽ bằng mã. `tf` gồm sáu slice: trái/giữa/phải thường và trái/giữa/phải focus. `btnl/btnlf` là nút thường/được chọn; `btnlBig0/1` dùng cho các thẻ menu. Vì vậy nên học cách ghép và tái dùng kit, thay vì vẽ tám màn thành tám bitmap.

**HUD.** Client Java có năm ô chiêu. `nameER.a` đặt icon rồi phủ hình chữ nhật xám 18×18, thu phần che theo thời gian; không phải mặt nạ xoay tròn. Trạng thái có icon và thời gian còn lại. Tên mục tiêu, con số, trạng thái và thông báo trong bảng 01 là mẫu tĩnh; chưa tái hiện toàn bộ nhánh focus, hiệu ứng nhấp nháy hoặc cơ chế xếp hàng thông báo.

**Hành trang và trang bị.** Lưới dùng sáu cột, ô chuẩn 28 px logic; vật phẩm có stack lớn hơn một mới in số lượng. Viền trắng và ảnh `select` thể hiện ô chọn. Trang bị NSO bố trí mười vị trí ở hai bên và sáu vị trí bên dưới. Tooltip trong bảng 02 đã dời để dễ đọc, nội dung rút gọn; chưa phải bản port đầy đủ các option của món đồ. Hình nhân vật dùng lại rig mẫu đã có. Hai bên xếp đúng chỉ số nguồn: trái nón/áo/găng/quần/giày, phải vũ khí/vòng cổ/nhẫn/bội/bùa.

**NPC và nhiệm vụ.** Gói phản hồi NPC tách lời thoại và danh sách lựa chọn. Lời thoại gắn actor; lựa chọn được chuyển vào menu dùng chung. Chính tuyến nhận tên, mô tả, bước hiện tại và số đếm từ server, rồi đổi màu từng bước trong cửa sổ có cuộn. Nhận nhiệm vụ, báo cáo và nhận thưởng đi qua nội dung/menu NPC cùng các phản hồi nhiệm vụ; không thấy một cửa sổ “nhận thưởng” cố định áp cho tất cả quest trong nhánh đã đọc. Bảng 03 dùng lời thoại, tiến độ và rig NPC minh họa; không gán rig đó cho Tajima gốc.

**Cửa hàng và rương.** Dùng lại lưới hành trang; shop/rương và hành trang là các tab. Shop mở hành trang để bán, rương mở hành trang để gửi đồ. Nguồn có nhập số lượng và thao tác xác nhận; popup ở bảng 04 rút gọn để xem luồng, chưa khớp tọa độ popup client. Giá, số lượng, tiền đang gửi là số mẫu. Chưa mô phỏng request mua/bán, đổi tiền hoặc dịch chuyển vật phẩm thật.

**Kỹ năng và tiềm năng.** Kỹ năng có dải icon cuộn ngang, điểm còn lại và khung mô tả bên dưới. Nhánh chưa học lấy dữ liệu cấp đầu để hiện yêu cầu; nhánh đã học có cấp hiện tại/cấp kế tiếp. Tiềm năng dùng danh sách bốn thuộc tính và dòng giải thích theo phái. Bảng 05 chỉ chọn một chiêu/thuộc tính để nhìn bố cục; cấp, MP và thời gian hồi là mẫu, không là dữ liệu cân bằng.

**Nâng cấp.** Nhánh đã đọc có món hiện tại, preview mức kế tiếp, lưới 18 ô đá, chi phí và xác suất. Client đổi màu yêu cầu khi thiếu tiền. Chuỗi nguồn có thông báo thành công/thất bại, kể cả trở về cấp thấp hơn. Khung xác nhận và kết quả ở bảng 06 là minh họa bằng lời nhắc nguồn, không chạy nâng cấp hay chứng minh giao dịch. Không port luật rớt cấp hoặc số ô đá vào Huyền Lộ.

**Bản đồ.** `nameDH` có hai chế độ: thế giới bằng ảnh `wm`, và bản đồ khu dùng hình địa hình cùng ký hiệu quái/NPC/người chơi/lối ra. Bảng 07 chỉ dựng cửa sổ thế giới đang pan; [ảnh PC nguyên vẹn](assets/pc3/wm.png) giữ toàn bộ artwork. Điểm Làng Tone dùng map ID 22, tọa độ nguồn **(59,79)**; nút và vị trí nhãn đã bố trí để dễ xem. Bản đồ khu đã trace mã, chưa có ảnh phục dựng trong bộ này.

Nút **“Chuyển đến” trong bản local không đủ để kết luận là teleport tức thời**: nó gọi `nameDH.a(14004) → nameDQ.c → nameDR.run → nameDQ.e`. Nhánh sau tìm tuyến rồi lần lượt xử lý lối ra, NPC và một số vật phẩm đặc biệt. Đây còn là client đã chỉnh sửa; không suy hành vi đó là NSO chính thức.

**Đăng nhập và chọn nhân vật.** Login ghép ô nhập từ `tf`; chọn nhân vật có ba vị trí, viền/fill khác cho vị trí được chọn và ghép hình từ các part. Bảng 08 dùng nhánh ba card không cảm ứng; hai card có dữ liệu mẫu và một card trống. Rig hai card được dùng lại để so bố cục, không là gear của hai tài khoản. Nguồn có nhánh tạo nhân vật từ ô trống, nhưng Huyền Lộ hiện không yêu cầu luồng đó.

## Áp vào Huyền Lộ đến đâu

Có thể lấy cách ghép khung, hoa văn nút, ô chọn, lưới đồ, dải kỹ năng và cách làm rõ hành động chính để thẩm. Tên/tỷ lệ/phong cách cuối cùng vẫn cần chọn theo hướng **kiếm hiệp và tiên hiệp ngang hàng**. Các ràng buộc đang có vẫn nằm ở [Art/UI](../../../../docs/03-art/art-and-visual-production.md#common-ui-kit-và-các-view) và owner thiết kế tương ứng.

- Huyền Lộ giữ ba ô chiêu, sáu slot trang bị, Hành trang 60 ô/Rương 40 ô và Vàng theo thiết kế; số ô/tiền/phái NSO trên ảnh chỉ để nghiên cứu.
- UI bàn phím/chuột cần chữ, focus và nút đủ rõ; bố cục softkey/cảm ứng của NSO là tham khảo. Font bitmap nhỏ trong bộ này để thấy chất nguồn, chưa là font production.
- Trạng thái chờ, lỗi và kết quả máy chủ vẫn phải theo [presentation online](../../../../docs/03-art/art-and-visual-production.md#online-presentation); mẫu tĩnh không chứng minh thao tác đã commit.
- [Na Di Phù](../../../../docs/01-design/items-and-economy.md#timed-fast-travel) đã chốt hướng còn hạn thì dùng không giới hạn. Mở từ vật phẩm hay từ bản đồ vẫn chưa chốt; bảng 07 không quyết định thay lựa chọn đó.

## Tra nguồn và dùng lại mảnh

[Manifest](manifest.json) giữ đủ tám nhóm với ảnh đầu ra, mục đã khảo sát và mã bằng chứng. Từng mục `evidence` có class trong JAR, SHA-256 class, dòng sau decompile và trích đoạn ngắn để đọc lại khi không có `research/`.

| Nhóm | Mã bằng chứng | Điểm vào mã nguồn local |
| --- | --- | --- |
| Khung / chữ | `frame`, `bitmap-font` | `nameEJ.a(int,int,int,int,nameGE)`; `nameGA` constructor, glyph draw và bảng ký tự |
| HUD | `hud-bars`, `hud-status-quest`, `hud-skills`, `cooldown` | `nameBS.a/g/i(nameGE)`; `nameER.a(int,int,nameGE)` |
| Hành trang / trang bị | `inventory`, `equipment` | `nameBS.a(nameGE,nameAO[])`; `nameBS.j(nameGE)` |
| NPC / nhiệm vụ | `npc-menu`, `dialogue`, `npc-receive`, `quest-detail` | `nameDI.a`, `nameCO.a`; `nameBE` case 38/39; `nameBS.L(nameGE)` |
| Shop / rương | `shop`, `storage` | `nameBS.a(nameGE,String[],nameAO[])`; `nameBS.B(nameGE)` |
| Kỹ năng / tiềm năng | `skills`, `attributes` | `nameBS.n/E(nameGE)` |
| Nâng cấp | `enhance`, `source-labels` | `nameBS.b(nameGE,String[])`; `nameCP` chuỗi thông báo |
| Bản đồ / route | `world-map`, `map-points`, `map-route` | `nameDH.a`; `nameDQ.e/c`; `nameDR.run` |
| Login / nhân vật | `login`, `characters` | `nameDG.a(nameGE)`; `nameBN` constructor, chọn và paint |

**Nguồn ảnh:** 27 PNG Java ở `assets/java/` giữ nguyên byte JAR; 19 Texture2D PC mức 3 ở `assets/pc3/` được giải mã giữ pixel RGBA; 17 icon/đuôi thoại trong `assets/icons/` giữ nguyên Small/3. Hai ảnh nhân vật/map dùng link về kho đã có, không sao chép. Tổng 65 asset records; ảnh raw thực nằm ngoài thư mục research bị ignore. ID icon và item/skill tương ứng nằm trong manifest; không suy tên ảnh texture là ID item.

**Bất nhất dữ liệu cần lưu ý:** SQL item 39 tên “Giầy cấp 1 nam”, loại giày, nhưng icon 198 là quyền trượng. Small/1, Small/3 và vùng Big4 của JAR đều cho hình quyền trượng; chưa có bằng chứng đây là lỗi bản NSO chính thức. Giữ nguyên mảnh và mapping để tra, để trống ô giày trong bảng trang bị, không tự đoán icon thay thế. `manifest.findings` giữ vùng atlas đối chiếu.

**Phiên bản:** JAR local có manifest `1.4.8`, trong code login còn literal `1.8.0`; không coi đó là bản Teamobi nguyên vẹn. PC ghi 2.1.9, dữ liệu Unity 2022.3.12f1; chỉ giải mã texture, chưa đọc được logic IL2CPP hoặc đối chiếu runtime. Chưa chứng minh layout Java đúng với PC. Mảnh PC có độ nét/hoa văn riêng, không trộn lặng vào các bảng dựng Java ×3.

**Provenance:** artwork và bitmap font NSO, chủ quyền/phạm vi phân phối chưa xác minh; trạng thái `borrowed-demo` theo [policy dự án](../../../../docs/00-development/tooling-and-assets.md#demo-art-policy). Codex tách/ghép ngày 2026-11-08; chủ dự án là reviewer, bộ UI này đang chờ thẩm. Không AI generation, không gọi tài khoản game hoặc lưu thông tin đăng nhập, không chỉnh bản nguồn local. Chi tiết công cụ và hash file nguồn trong manifest. Nếu dùng tạm cho demo, giữ provenance; tự vẽ/thay hoặc kiểm quyền trước phạm vi phát hành khác.

## Dựng lại và kiểm

Từ root repo, cần Python 3, Pillow và DejaVu Sans tại đường dẫn font trong script. Không cần UnityPy, CFR, SQL, JAR, PC client hay `research/` để dựng lại:

```sh
python art-source/references/nso/tools/ui_reference.py
python art-source/references/nso/tools/ui_reference.py --verify
python tools/check_doc_links.py
git diff --check
```

`--verify` kiểm asset hash/kích thước, pixel PC đã giải mã, bounds glyph tiếng Việt, đủ tám nhóm và các trích đoạn, rồi dựng lại so từng pixel với PNG đã lưu. Đây là kiểm bộ tham khảo. Chưa kiểm font/input/responsive/animation bằng client thật hoặc Unity, chưa tái hiện đủ mọi tooltip/nhánh lỗi/menu của NSO.
