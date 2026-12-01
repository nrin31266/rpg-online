# Bộ nguồn art ngoài map — 2026-11-29

**Giáp — 2026-12-01** — [Hắc Giáp, Xích Diệm, Kim Long](items/clothing/README.md). Icon dùng silhouette giáp thân trên; mỗi món đổi cả bộ thân.

**Cập nhật 2026-11-30:** giữ thiết kế bảy NPC gốc; bản thở hiện hành sửa nhẹ từ pixel nguồn, neo bụng/chân, được chủ dự án chốt cho đợt art này. Đã dọn hai lần thử idle bị loại và các bảng/prompt lỗi theo yêu cầu. Các bảng bên dưới là artwork đã chọn, giữ master để cắt/export, chưa nhập Unity hoặc nghiệm thu gameplay.

Chủ dự án Huyền Lộ chọn artwork. [Catalog](catalog.json) ghi lịch sử công cụ, SHA256 và thứ tự đọc; [manifest Giáp](items/clothing/manifest.json) ghi source và crop của ba icon. Prompt lưu nguyên văn theo provenance của ảnh đã chọn.

[Mục lục bàn giao](README.md) · [Tên/mã và PNG rời](items/README.md) · [Skill đã chọn](skills/README.md)

## Xem hình

| Nhóm | Nguồn hiện hành | Thứ tự / phạm vi |
| --- | --- | --- |
| Bảy NPC | [Lineup gốc](source/npc-lineup.png) · [GIF thở](npc/idle/all-idle.gif) · [14 frame](npc/idle/frames.png) | Lâm Bá, Yên Thảo, Bách Luyện, Mộc An, Phong Du, Diệp Lam, Hạo Vũ |
| 13 icon trang bị cũ | [Bảng icon](source/equipment.png) | 4×4, ô8/9/10 trống: 7 vũ khí +3 nhẫn +3 dây chuyền |
| 6 icon hai slot mới | [Ngọc bội / Pháp ấn](source/jade-seal.png) | 3×2: hàng trên Ngọc bội I/II/III, dưới Pháp ấn I/II/III |
| 3 icon Giáp | [Bảng icon](source/armor-icons.png) | Hắc Giáp / Xích Diệm / Kim Long |
| 28 vật phẩm khác | [Bảng vật phẩm](source/supplies.png) | 7×4: Food, bình HP/MP, phù P0, đá, nguyên liệu, Kim Nguyên Bảo, bí kíp, Vải Bọc Chuôi Q2 |
| 6 quest visual studies | [Hình thử quest](source/quest.png) | 3×2; Q8/Q10 và bốn hình Q11, không tự chốt tên/ID/placement Q11 |
| Skill/nội tại/status/tiền | [15 icon](source/skill-icons.png) | 5×3: basic1, active6, passive4, status3, Vàng1 |
| UI | [Khung HD](ui/frames-hd.png) · [Ô và viền HD](ui/slots-hd.png) · [Glyph HD](ui/glyphs-hd.png) · [Preview pixel](ui/preview.png) · [Manifest](ui/manifest.json) | 59 PNG từ ba sheet HD cùng chất liệu và bảng màu |
| Đạo cụ NPC | [12 hình](props/sheet.png) | 4×3; rương đóng/mở là hai hình của cùng đạo cụ |
| Phản hồi | [8 primitives](effects/sheet.png) | HP, MP, hồi sinh, cường hóa thành công/thất bại, chuyển giao, loot, aura Linh; chưa là animation hoàn chỉnh |
| Phù P1 | [2 hình thử](source/travel.png) | Hồi Thành Phù / Na Di Phù, không tính vào P0 |

Có **50 icon vật phẩm** gồm 22 trang bị và 28 món khác. Sáu quest studies và hai phù P1 tính riêng. [Trang bị và kinh tế](../../docs/01-design/items-and-economy.md#gear-economy) sở hữu catalog/tuning, [Nhiệm vụ](../../docs/01-design/quests-and-narrative.md#q11-restoration) sở hữu Q11. Rarity và +n ghép bằng UI.

## Các quyết định đã chốt

- Võ Phục và ba bộ Giáp dùng nguyên bộ thân đã chọn. Các icon vũ khí trong túi dùng riêng với hình cầm/đeo trên nhân vật. Quy tắc sáu ô, HP/MP và Tinh Hoa theo [catalog gameplay](../../docs/01-design/items-and-economy.md#gear-economy).
- Tám tên hiển thị đã duyệt: Tinh Thạch → **Huyền Tinh Thạch**; Hồi Linh Dịch → **Tụ Linh Dịch**; Thái Hư Kiếm → **Huyền Diễm Kiếm**; Liệt Dương Trảm → **Phần Viêm Trảm**; Liệt Dương Kiếm Phổ → **Phần Viêm Kiếm Phổ**; Kim Sang Dược → **Hồi Nguyên Dịch**; Thỏi Vàng → **Kim Nguyên Bảo**; Lang Nha → **Sương Lang Nha**. Chỉ đổi tên, giữ ID/công dụng/số cũ. Hồi Nguyên Dịch là bình HP; Kim Nguyên Bảo nhặt rồi bán, không thêm tiền tệ.
- Giữ bảy hình chiêu NSO đã chọn: Kiếm **0/1/46/64**, Cung **17/61/67**, binding theo [Art owner](../../docs/03-art/art-and-visual-production.md#six-skill-visual). Icon mới chỉ là ảnh đại diện.

<a id="hai-pose-thở-npc"></a>

## Idle NPC hiện hành

Đã đối chiếu [comparison player](../../art/characters/player/comparison/README.md) và [Võ Phục v5](../../art/characters/player/vo-phuc/README.md): bụng nguồn `(114,168)` đứng yên, cổ/tay nhấp1Y, vùng chân giữ pixel; vùng đầu khớp nguyên hình sau dịch1Y. Không lấy tọa độ nguồn đó áp chung lên NPC khác.

[Config](npc/idle.json) dùng lineup gốc có hash bất biến, scale chung và neo bụng đo riêng từng NPC. [Builder](tools/build_npc_idle.py) dùng lại isolate/palette/pixel/GIF helpers của player. Chỉ hạ rất nhẹ phần trên, chuyển tiếp liên tục về0 trước bụng; không kéo ngang hoặc sinh lại nét/texture bằng AI. Vùng chuyển tiếp có resampling, nên không tuyên bố mọi pixel chuyển động giữ nguyên byte. Không cắt/xóa một hàng eo như lần đầu.

Canvas192×192, root `(96,164)`, cùng placement hai pose; chọn hai dải đế giày để gậy/phụ kiện không kéo lệch tâm. P00 giữ500ms, P01 giữ1000ms; biên độ nguồn2px tương đương khoảng0,482px native. Từ neo bụng xuống chân hai PNG và GIF giống hệt pixel. Palette chung mỗi cặp, alpha0/255, tối đa256 giá trị RGBA. Preview nearest2× không tăng biên độ. [Manifest](npc/idle/manifest.json) lưu số đo và file xuất.

**P00 đứng là bản dự phòng**; chủ dự án đã nhận xét bản thở ổn và chốt artwork. Kiểm tự động chỉ chứng minh anchor/pixel/timing, không chứng minh mượt hoặc đúng scale camera game.

```sh
python -B art/non-map/tools/build_npc_idle.py
python -B -m unittest discover -s art/non-map/tools -p test_npc_idle.py -v
```

Builder self-check bảy cặp; regression kiểm gậy không lệch tâm chân, vùng bụng bất động, đầu dịch nguyên hình và nhịp GIF. Hai bộ idle lỗi, bảy master AI redraw, crop tạm, bảng cũ và prompt bị thay đã xóa; không giữ làm bản lựa chọn song song.

## Rà bộ UI

[Art owner](../../docs/03-art/art-and-visual-production.md#common-ui-kit-và-các-view) giữ 21 chức năng UI. [Preview](ui/preview.png) hiển thị các PNG đã cắt và ví dụ ghép HUD/trang bị.

| Chức năng | Hình hiện có / cách ráp |
| --- | --- |
| 1 Panel | PNG panel có inset nine-slice trong manifest |
| 2 Button | Bốn nút normal/hover/pressed/disabled |
| 3 Item slot | Nền ô, viền chọn và các lớp unavailable/pending là PNG rời |
| 4 Equipment slot | Nền ô dùng chung, sáu glyph Vũ khí/Giáp/Nhẫn/Dây chuyền/Ngọc bội/Pháp ấn |
| 5 Skill slot | Ô skill + icon từ bảng skill; ghép viền chọn và mask cooldown độc lập |
| 6 Tabs | Tab sáng/tối; trạng thái còn lại reuse nút |
| 7 Tooltip | Khung giấy +text/icon, không thêm tranh |
| 8 List row | Nền nút/panel +text/icon; selected reuse viền |
| 9 Scrollbar | Track dọc +thumb |
| 10 Divider | Thanh hoa văn ngang |
| 11 Input | Viền nút/panel; text/caret/focus/error do UI dựng |
| 12 Modal | Panel +button +focus blocker do UI dựng |
| 13 Toast/banner | Khung ngang +result glyph/text |
| 14 Lock | Khóa đóng/mở |
| 15 Selection | Viền chọn rời, tâm trong suốt |
| 16 Rarity | Bốn viền trắng/xanh lá/xanh dương/tím với tâm trong suốt |
| 17 Progress | Track +fill đỏ/xanh/vàng cho HP/MP/EXP; label cần triển khai |
| 18 Cost row | Vàng/Huyền Tinh Thạch có ở bảng icon +amount/text |
| 19 Icon button | Close/back/arrows, Menu/Map Info/Chat và nền nút |
| 20 Cooldown/pending | Vòng hồi chiêu, gạch unavailable và hourglass rời; lượng mask do clock trong UI |
| 21 Result/state | Check/cross/!/?, thêm chữ giải thích |

<a id="mảnh-nên-bổ-sung-cho-bản-thử"></a>

### Phạm vi mảnh UI cho lần vẽ lại

Rà theo [Q1–Q6 local](../../docs/04-production/roadmap.md#local-slice), [bộ UI dùng chung](../../docs/03-art/art-and-visual-production.md#common-ui-kit-và-các-view) và [ca P11](../../docs/04-production/playtest-and-balance.md#art-validation). Mỗi mảnh gắn với một trạng thái hoặc thao tác nhìn thấy được trong các luồng sau.

| Luồng | Mảnh nên có | Ghép từ mảnh dùng chung |
| --- | --- | --- |
| Chọn chiêu, thi triển, dùng đồ nhanh | Dấu tự chọn và ghim tay phân biệt bằng dáng; keycap rời; ô kỹ năng và viền chọn | Mini HP dùng track/HP fill mảnh. Hồi chiêu dùng mask theo đồng hồ. Tên chiêu, phím, thiếu MP và lý do khóa là chữ động. Bình và thức ăn dùng icon món thật. |
| Hành trang, shop và rương | Viền focus bàn phím dạng bốn góc tách khỏi viền chọn món; dấu ràng buộc nhiệm vụ tách khỏi khóa đồ | Dùng chung ô, viền hiếm, khóa, giờ cát và khung thông tin bên phải. Số lượng, giá, cộng cấp, điều kiện mặc và lỗi dùng chữ hoặc glyph có sẵn. |
| Hội thoại, nhiệm vụ, nhặt đồ, đổi khu | `!` nhận, `?` trả, dấu ghim tracker, đuôi thoại; một huy hiệu cho cổng đặc biệt | Chọn loot dùng tam giác và icon đồ. Lối thường dùng mũi tên và tên đích. Tracker hiển thị tiến độ đã ghi nhận bằng chữ. Map Info dùng panel nhỏ. |
| Nhận kết quả, đầy túi, chết và hồi sinh | Dấu thành công, thất bại, chờ và khóa | Dùng chung panel xác nhận, banner, lý do và icon Hồi Sinh Phù. Hai mốc Tinh Hoa dùng dấu sao hoặc khóa và số cấp, kể cả khi mở rộng sang cường hóa. |

Ưu tiên đối chiếu trên nền sáng/tối, hai cỡ 32/48 px và trạng thái focus bàn phím trùng lúc đang chọn món. Minimap, màn nhập liệu riêng, chân dung và mũi tên dẫn quest xuyên map chưa cần thêm bitmap cho lát cắt này.

### Sprite đã chuẩn bị cho bản thử

[59 PNG rời và thông số import](ui/manifest.json) · [Preview trên nền sáng/tối](ui/preview.png) · [Script xuất](tools/export_ui_kit.py). Đối chiếu cách tách mảnh từ [NSO PC](../../art-source/references/nso/ui/parts-pc3.png), [HUD](../../art-source/references/nso/ui/01-hud.png) và [loot](../../art-source/references/nso/ui/12-ground-items.png). Sprite dùng artwork Huyền Lộ.

- **Trang bị:** sáu glyph trong suốt đặt trên nền ô chung. Gợi ý 3/3 quanh hình nhân vật: trái Vũ khí/Giáp/Nhẫn, phải Dây chuyền/Ngọc bội/Pháp ấn.
- **Dấu trên mục tiêu:** [focus tự chọn](ui/sprites/focus-auto.png) là tam giác vàng, [ghim tay](ui/sprites/focus-pinned.png) là hình thoi xanh ngọc có mũi chỉ xuống. Cùng canvas 15×13 px và neo giữa đáy. Mỗi mục tiêu hiện một sprite theo mode. Loot có thể dùng tam giác với icon món; NPC nhận/trả dùng !/?.
- **Ghim nhiệm vụ:** nút [ghim đang bật](ui/sprites/tracker-pin-on.png) / [đang tắt](ui/sprites/tracker-pin-off.png) là hình đinh ghim trên tracker, khác dấu combat.
- **Ba mảnh thêm sau khi rà Q1–Q6 và P11:** [viền focus bàn phím](ui/sprites/keyboard-focus.png) có bốn góc rời để ghép với viền chọn món, [dấu món ràng buộc nhiệm vụ](ui/sprites/quest-bound.png) và [huy hiệu cổng đặc biệt](ui/sprites/special-gate.png). Điều kiện và lý do hiển thị bằng chữ.
- **HUD và thao tác:** huy hiệu cấp có lòng trống ghép HP/MP/EXP, glyph Menu/Map Info/Chat, hai trạng thái sao, nền keycap, vòng cooldown và đồng hồ cát. UI đặt chữ/phím động, quyết lượng fill và chọn trạng thái theo dữ liệu.

PNG dùng alpha nhị phân và texture point. Insets trong manifest theo trái/trên/phải/dưới. Viền chọn/hiếm dùng chung canvas 40×40 với ô. Glyph trống dùng canvas 24×24. Kiểm trên ảnh ghép tĩnh ở cỡ ô 32/48 px. Font tiếng Việt, độ tương phản và keyboard focus còn chờ kiểm trong game. Map Info dùng panel chữ theo [Art owner](../../docs/03-art/art-and-visual-production.md#map-population-info).

## Nguồn và phần còn lại

Ba sheet HD được vẽ bằng ImageGen tích hợp từ [khung Huyền Lộ cũ](ui/kit.png) và bản glyph HD của lượt trước. NSO dùng để đối chiếu cách tách và đọc mảnh nhỏ. Codex dọn nhiễu alpha thấp, cắt rồi thu bằng Lanczos và xuất alpha nhị phân. Dấu focus giữ viền tối một pixel. Trần chọn cho đợt vẽ là 4 lượt và đã dùng 3 lượt. Chủ dự án sẽ duyệt kết quả. Model/seed không được trả kèm. [Prompt khung](source/prompts/ui_kit_frames_hd.txt) · [Prompt ô và viền](source/prompts/ui_kit_slots_hd.txt) · [Prompt glyph](source/prompts/ui_kit_glyphs_hd.txt)

Frame/GIF NPC dẫn xuất từ lineup gốc. Tham khảo tỉ lệ [player hiện hành](../../art/characters/player/vo-phuc/README.md) và [sheet đầu](../../art/characters/player/active-heads-sheet.png); giữ provenance của [NSO](../../art-source/references/nso/SOURCE.md).

Còn review kit trong Unity, review camera NPC, căn đạo cụ/rương đóng mở, làm motion/lifetime cho feedback và tích hợp Unity. Q11 và catalog/giá theo tài liệu thiết kế tương ứng.

Theo [pipeline](../../docs/00-development/tooling-and-assets.md#duong-di-asset) và [Art integration](../../docs/03-art/art-and-visual-production.md#art-integration), chỉ import output được chọn sau cleanup/review. Không suy kết quả Unity, cảm giác chơi hoặc completion production từ bộ nguồn này.

**Chuẩn ô item:** 73 PNG rời (70 icon nền + 3 icon Giáp) đã fit về256×256, hình tối đa224px, căn giữa theo alpha và giữ tỉ lệ. Mọi lần dựng đọc master, không resize lặp output. Xem [preview trong ô](items/slot-preview.png), `slot_layout` trong hai manifest và `tools/normalize_icons.py`. Các mô tả lossless/raw crop ở trên là trạng thái lịch sử trước bước này.
