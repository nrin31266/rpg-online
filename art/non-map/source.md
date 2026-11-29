# Bộ nguồn art ngoài map — 2026-11-29

**Bổ sung icon 2026-11-30:** [3 áo giáp nửa thân +3 giày +3 thắt lưng](items/clothing/README.md) theo Hắc Giáp/Xích Diệm/Kim Long: sheet sáu áo/giày giữ nguyên, ba đai vẽ lại trên sheet riêng. Chỉ icon inventory, chưa gán catalog hoặc thêm slot/stat. Phạm vi hoãn bên dưới là mốc trước bổ sung này.

**Cập nhật 2026-11-30:** giữ thiết kế bảy NPC gốc; bản thở hiện hành sửa nhẹ từ pixel nguồn, neo bụng/chân, được chủ dự án chốt cho đợt art này. Đã dọn hai lần thử idle bị loại và các bảng/prompt lỗi theo yêu cầu. Các bảng bên dưới là artwork đã chọn, giữ master để cắt/export, chưa nhập Unity hoặc nghiệm thu gameplay.

Reviewer: chủ dự án Huyền Lộ. Phần icon trang phục bổ sung có nguồn/hash/crop riêng trong [manifest](items/clothing/manifest.json), catalog đã đăng ký sáu áo/giày và ba đai; số lượt/crop bên dưới là đợt nền trước bổ sung. Có **22 lượt imagegen** trong cả đợt; giữ **10 prompt nguyên văn** của các bảng hiện hành. Công cụ không cung cấp model/job/seed; không dùng PixelLab hoặc key dự án. [Catalog](catalog.json) ghi SHA256, kích thước, thứ tự đọc và provenance. Prompt lịch sử không thay thế design owner.

[Mục lục bàn giao](README.md) · [Tên/mã và PNG rời](items/README.md) · [Skill đã chọn](skills/README.md)

## Xem hình

| Nhóm | Nguồn hiện hành | Thứ tự / phạm vi |
| --- | --- | --- |
| Bảy NPC | [Lineup gốc](source/npc-lineup.png) · [GIF thở](npc/idle/all-idle.gif) · [14 frame](npc/idle/frames.png) | Lâm Bá, Yên Thảo, Bách Luyện, Mộc An, Phong Du, Diệp Lam, Hạo Vũ |
| 13 icon trang bị cũ | [Bảng icon](source/equipment.png) | 4×4, ô8/9/10 trống: 7 vũ khí +3 nhẫn +3 dây chuyền |
| 6 icon hai slot mới | [Ngọc bội / Pháp ấn](source/jade-seal.png) | 3×2: hàng trên Ngọc bội I/II/III, dưới Pháp ấn I/II/III |
| 28 vật phẩm khác | [Bảng vật phẩm](source/supplies.png) | 7×4: Food, bình HP/MP, phù P0, đá, nguyên liệu, Kim Nguyên Bảo, bí kíp, Vải Bọc Chuôi Q2 |
| 6 quest visual studies | [Hình thử quest](source/quest.png) | 3×2; Q8/Q10 và bốn hình Q11, không tự chốt tên/ID/placement Q11 |
| Skill/nội tại/status/tiền | [15 icon](source/skill-icons.png) | 5×3: basic1, active6, passive4, status3, Vàng1 |
| UI | [Kit hiện hành](ui/kit.png) | Khung/nút/ô/thanh/tab/glyph; năm glyph trang bị, không Áo/Quần/Giày |
| Đạo cụ NPC | [12 hình](props/sheet.png) | 4×3; rương đóng/mở là hai hình của cùng đạo cụ |
| Phản hồi | [8 primitives](effects/sheet.png) | HP, MP, hồi sinh, cường hóa thành công/thất bại, chuyển giao, loot, aura Linh; chưa là animation hoàn chỉnh |
| Phù P1 | [2 hình thử](source/travel.png) | Hồi Thành Phù / Na Di Phù, không tính vào P0 |

Các grid chỉ để đọc hình, chưa là sprite rect/pivot runtime. Tổng đang vẽ là **47 icon vật phẩm**: 19 trang bị +28 món khác. Chín icon Áo/Quần/Giày hoãn; sáu quest studies và hai phù P1 tính riêng. [Items owner](../../docs/01-design/items-and-economy.md#gear-economy) sở hữu catalog và tuning, [Quest owner](../../docs/01-design/quests-and-narrative.md#q11-restoration) sở hữu Q11. Không tạo thêm bitmap cho từng rarity/+n.

## Các quyết định đã chốt

- Giữ player, quái và hình chiêu hiện tại. Không vẽ Boss còn thiếu, map, Áo/Quần/Giày hoặc trang phục mới. Bốn bộ player là full-body; không tách áo/quần từ đó. Các vũ khí mới chỉ là icon trong túi, không thay kiếm/cung trên tay hoặc lưng.
- Duyệt thêm **JadeCharm / Ngọc bội** thiên HP/DEF và **SpiritSeal / Pháp ấn** thiên MP/ACC, chỉ stat/icon. Target có tám slot kể cả ba slot trang phục giữ cho đợt sau; số/giá/Tinh Hoa mới OPEN. Chưa có production ItemDefinitions/evaluator trong Unity.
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

[Art owner](../../docs/03-art/art-and-visual-production.md#common-ui-kit-và-các-view) có **21 chức năng primitive**. Đối chiếu kit hiện hành:

| Chức năng | Hình hiện có / cách ráp |
| --- | --- |
| 1 Panel | Khung lớn; cần cắt nine-slice |
| 2 Button | Bốn nút normal/hover/pressed/disabled |
| 3 Item slot | Ô nền, viền chọn, gạch unavailable và hourglass pending |
| 4 Equipment slot | Ô dùng chung +5 glyph Vũ khí/Ngọc bội/Pháp ấn/Nhẫn/Dây chuyền; glyph trang phục hoãn |
| 5 Skill slot | Ô skill +icon từ bảng skill, viền chọn và mask cooldown |
| 6 Tabs | Tab sáng/tối; trạng thái còn lại reuse nút |
| 7 Tooltip | Khung giấy +text/icon, không thêm tranh |
| 8 List row | Nền nút/panel +text/icon; selected reuse viền |
| 9 Scrollbar | Track dọc +thumb |
| 10 Divider | Thanh hoa văn ngang |
| 11 Input | Viền nút/panel; text/caret/focus/error do UI dựng |
| 12 Modal | Panel +button +focus blocker do UI dựng |
| 13 Toast/banner | Khung ngang +result glyph/text |
| 14 Lock | Khóa đóng/mở |
| 15 Selection | Viền xanh, không che icon |
| 16 Rarity | Bốn viền trắng/xanh lá/xanh dương/tím |
| 17 Progress | Track +fill đỏ/xanh/vàng cho HP/MP/EXP; label cần triển khai |
| 18 Cost row | Vàng/Huyền Tinh Thạch có ở bảng icon +amount/text |
| 19 Icon button | Close/back/arrows +button |
| 20 Cooldown/pending | Mask tròn/gạch/hourglass; deadline và request pending là hai trạng thái riêng |
| 21 Result/state | Check/cross/!/?, thêm chữ giải thích |

Không còn nhóm bitmap dùng chung nào cần vẽ riêng để lấp các màn Inventory/Shop/Storage/Skills/Quest/Journey/Dialogue/Enhance/Transfer/PvP/Login/Summary. Các màn này vẫn cần layout, binding và states, không phải đã có UI chạy. Chưa chốt slicing/rect, typography tiếng Việt, nine-slice, readability32/48px, contrast/focus hoặc nghiệm thu PC.

## Nguồn và phần còn lại

Các bảng là **AI-generated masters đã chọn**, trừ frame/GIF NPC là dẫn xuất chỉnh từ lineup gốc. Tham khảo tỉ lệ [player hiện hành](../../art/characters/player/vo-phuc/README.md) và [sheet đầu](../../art/characters/player/active-heads-sheet.png); giữ provenance của [NSO](../../art-source/references/nso/SOURCE.md). Không PNG nào đã được nhập vào Assets.

Hướng nhẹ không khí tu luyện/dược liệu/hỏa văn theo yêu cầu Đấu Phá Thương Khung; năm loại trang bị là lựa chọn cho Huyền Lộ, không khẳng định là hệ thống năm slot của phim. Không dùng khung phim làm input hoặc sao chép nhân vật/costume/logo.

Đã cắt47 item và các icon đại diện; còn cắt/cleanup UI, chuẩn alpha/pixel source, review chuyển động NPC tại camera thật, căn đạo cụ/rương đóng-mở, motion/lifetime cho primitives và tích hợp. NPC hướng trái/work/gesture chưa sản xuất; work/gesture không bắt buộc trong đợt idle này. Nội dung Q11 và tuning hai slot mới vẫn theo owner. Áo/Quần/Giày, player/quái hiện tại, Boss và map tiếp tục ngoài đợt vẽ.

Theo [pipeline](../../docs/00-development/tooling-and-assets.md#duong-di-asset) và [Art integration](../../docs/03-art/art-and-visual-production.md#art-integration), chỉ import output được chọn sau cleanup/review. Không suy kết quả Unity, cảm giác chơi hoặc completion production từ bộ nguồn này.

**Chuẩn ô item 2026-11-30:** 79 PNG rời (70 icon nền +9 trang phục) đã fit về256×256, hình tối đa224px, căn giữa theo alpha và giữ tỉ lệ. Mọi lần dựng đọc master, không resize lặp output. Xem [preview trong ô](items/slot-preview.png), `slot_layout` trong hai manifest và `tools/normalize_icons.py`. Các mô tả lossless/raw crop ở trên là trạng thái lịch sử trước bước này.
