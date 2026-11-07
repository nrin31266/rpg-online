# NSO — bộ tham khảo chất lượng 3

**Đã duyệt làm chuẩn phong cách/cách ghép cho Huyền Lộ (2026-11-06).** [Art owner](../../../docs/03-art/art-and-visual-production.md#approved-art-direction) chốt hướng tự vẽ và dùng tạm asset cho demo; pack này vẫn là artwork NSO, không là art tự vẽ hoặc gameplay đã tích hợp Unity.

Master nhân vật tách theo bộ ở bảng dưới; [sword](editable/sword.aseprite), [bow](editable/bow.aseprite), [mobs](editable/mobs.aseprite); VFX tách theo channel. [Mảnh ảnh rời](assets/README.md) gồm 245 fragment nhân vật/vũ khí/VFX và 22 PNG quái (gồm atlas), kèm mapping trong các manifest. Xem, sửa và dựng lại đều không cần `research/`; clone phải tải LFS.
![Bộ quái đã chọn](mobs/study/overview.png)

## Nhân vật

Mỗi bộ có **30 pose, sheet 6×5** riêng (1152×1120), bốn Head 2/23/24/25 (thay cả mặt, mặc định **23**). Master tách riêng, không còn file gộp; mỗi bộ 106 frame, phối chéo 30 frame. Giữ nguyên raster, layer và timing.

| Bộ | Pose | Head | Hai hướng | Lớp | Carry | Master |
| --- | --- | --- | --- | --- | --- | --- |
| Trắng gốc | [30 pose](character/default-poses.png) | [4 Head](character/default-heads.png) | [Facing](character/default-facing.png) | [Layers](character/default-layers.png) | [Kiếm/Cung](character/default-carry.png) | [Aseprite](editable/character-default.aseprite) |
| A1 Lam võ phục | [30 pose](character/A1-poses.png) | [4 Head](character/A1-heads.png) | [Facing](character/A1-facing.png) | [Layers](character/A1-layers.png) | [Kiếm/Cung](character/A1-carry.png) | [Aseprite](editable/character-A1.aseprite) |
| A7 Thái Dương Cốt Ngọc | [30 pose](character/A7-poses.png) | [4 Head](character/A7-heads.png) | [Facing](character/A7-facing.png) | [Layers](character/A7-layers.png) | [Kiếm/Cung](character/A7-carry.png) | [Aseprite](editable/character-A7.aseprite) |

**Bổ sung đã chọn 2026-11-07:** giữ nguyên **bộ trắng gốc** (Upper1/Lower0), thêm **A1 Lam võ phục** (Upper7/Lower8) và **A7 Thái Dương Cốt Ngọc** (Upper197/Lower198). Mỗi bộ có bảng pose, hai hướng, bốn Head, tách lớp và carry; các loop đi bộ trắng gốc → A1 → A7 sau từng lượt đầy đủ. `idle.png` vẫn là bộ trắng gốc. Các chiêu Kiếm/Cung xen kẽ ba bộ theo cấp mở trong từng class; Stand/Fly và đuôi hồi thế luôn giữ cùng bộ. Sáu encounter trình diễn sáu phối chéo áo/quần; chín mẫu quái đánh người xen kẽ ba bộ. Đây là mẫu visual, không gán outfit vào class hoặc progression game.

[**Sáu phối chéo Upper/Lower**](character/mix.png): trắng/A1, trắng/A7, A1/trắng, A1/A7, A7/trắng, A7/A1. Mỗi ô có đứng → chém Kiếm → giương Cung, chung Head23. [Master phối riêng](editable/character-mix.aseprite) giữ năm pose đại diện cho mỗi phối (0/4/7/15/18); các bộ ghép không là sáu item hay outfit gameplay mới.

**Giới hạn nguồn:** pose lộn8–11 gộp thân cam trong Head, không tách áo/quần. Bộ gốc giữ đúng bốn ảnh lộn nguồn; A1/A7 và phối chéo giữ pose nhảy7 ở bốn ô đó, không giả đã có bốn tranh lộn mới cho từng bộ. Không skill nào trong24 mẫu dùng8–11. Xem [finding](SOURCE.md).

[Nghỉ](character/idle.gif) · [chạy](character/run.gif) · [nhảy/rơi](character/jump-fall.gif) · [phản ứng 21](character/reaction-21.gif).
[PNG alpha bộ trắng](character/idle.png). Các sheet nhỏ theo từng bộ nằm trong bảng trên; không giữ bản gộp trùng.

## Kiếm/Cung đến cấp 100 — 24 mẫu có paint

[Kiếm trang1](combat/sword-overview-1.png) · [Kiếm trang2](combat/sword-overview-2.png) · [Cung trang1](combat/bow-overview-1.png) · [Cung trang2](combat/bow-overview-2.png). Mỗi trang tối đa sáu mẫu, giữ đủ24 paint trong master/GIF. Mỗi ô là một GIF riêng có Stand/Fly khi nguồn có; Fly rỗng ghi rõ. Fly nâng người/VFX/tên 72 px; kiếm có Bù nhìn trên bục, cung bắn chéo xuống Bù nhìn dưới đất. Bục/vạch đất chỉ là guide. Cấp là mốc mở chiêu trong `skill.level`, không phải paint ID. Giữ scale/gốc, khung pose 192×192.

| Kiếm — cấp mở / paint ID | Cung — cấp mở / paint ID |
| --- | --- |
| [cơ bản — Lv1 / 0](combat/sword-basic.gif) | [Uzusa — Lv10 / 16](combat/bow-basic.gif) |
| [Hiyoko — Lv10 / 1](combat/hiyoko.gif) | [Kinkinsa — Lv20 / 17](combat/kinkinsa-17.gif) |
| [Jizokuzan — Lv20 / 2](combat/jizokuzan-2.gif) | [Sogekihei — Lv25 / 37](combat/sogekihei-37.gif) † |
| [Kakyuu — Lv25 / 35](combat/kakyuu-35.gif) † | [Nikinkinsa — Lv30 / 18](combat/nikinkinsa-18.gif) |
| [X Zangeki — Lv30 / 3](combat/x-zangeki-3.gif) | [Joutenhitomi — Lv35 / 40](combat/joutenhitomi-40.gif) † |
| [Raikou — Lv35 / 38](combat/raikou-38.gif) † | [Kogosa — Lv40 / 19](combat/kogosa-19.gif) |
| [Hihebun — Lv40 / 4](combat/hihebun.gif) | [Chousoukinkinsa — Lv50 / 20](combat/chousoukinkinsa.gif) |
| [Choukouhirenzo — Lv50 / 5](combat/choukouhirenzo-5.gif) | [Totaaigo — Lv60 / 45](combat/totaaigo-45.gif) † |
| [Maajizangeki — Lv70 / 46](combat/maajizangeki-46.gif) | [Furoozunkyuusen — Lv70 / 50](combat/furoozunkyuusen.gif) |
| [Ikkakujuu — Lv80 / 58](combat/ikkakujuu.gif) | [Aisu Meiku — Lv80 / 61](combat/aisu-meiku-61.gif) |
| [Kage Bunshin — Lv90 / 52](combat/kage-bunshin-52.gif) † | [Kage Bunshin — Lv90 / 55](combat/kage-bunshin-52.gif) † |
| [Enko Bakusatsu — Lv100 / 64](combat/enko-bakusatsu-64.gif) | [Kogoraseru — Lv100 / 67](combat/kogoraseru-67.gif) |

64/67 được bổ sung theo yêu cầu, nguồn ghi Lv100; không đổi nhãn thành Lv90. Bỏ custom 120 (70/73); hai bản Kage dùng chung một GIF so Kiếm/Cung. Năm nội tại không có paint riêng: Amagedon (15), Shuurai (45), Pawaraikou (60), Washihitomi (15), Kyshouma (45); ghi trong manifest, không tạo animation giả.

† Mẫu hỗ trợ/nội tại: chỉ xem pose/effect nguồn, không gán impact lên quái hoặc suy ra cơ chế gameplay. Jizokuzan Fly nối pose đuôi; Maajizangeki Fly sửa vòng về phía trước theo Stand vì offset nguồn local lệch. Hihebun Fly mở khác Stand; chưa xác minh dữ liệu Teamobi gốc. Chém cơ bản chỉ effect 16, không trộn Hiyoko.

## Quái và sáu đối chiếu không mục tiêu / trúng mục tiêu

[Bộ mười mẫu đã chọn và checklist vẽ](mobs/study/README.md): Bù nhìn0, Nấm53, Sói178, Trúc Giáp Thú131, Huyền nhãn phong134, Đầu lĩnh đạo tặc222, Đại Lực Sĩ203, Tướng giặc218; Hỏa Kỳ Lân141/U Minh Khuyển204 là hai phương án hình cho cùng Boss Lv20. Mỗi mẫu có **sheet đủ frame + GIF sáu ô động tác cùng lúc**, xem hai hướng và nhãn phần thiếu. [Bộ chín mẫu gần/xa](mobs/study/README.md#ranged-mapping) đã nhân và được người dùng chốt ngày2026-11-07: bốn normal gốc dùng đầu vàng + dư ảnh theo vị trí cũ; các atlas giữ body/weapon tại caster và chuyển riêng attack VFX tới người ở xa. [Bảng tổng hợp](mobs/study/combat-overview.png) và GIF từng con có hai hướng. Đầu trắng/xanh và các bản ranged cũ đã loại. Các loop quái cũ đã bỏ để tránh trùng; master mobs chỉ giữ bốn mẫu cho encounter.

Sói178 đã bỏ pose phản ứng/chết4 khỏi mọi loop chạy/encounter/master review. Ong134 dùng Attack2/Hit–Death3 theo hình, báo bất nhất JAR local. Hit có hai ngữ cảnh, normal Death bật/nảy/văng thay fade tại chỗ. Bộ mới còn báo mapping sai/thiếu của203/204 và chỉnh viền atlas trong preview, giữ PNG nguồn nguyên. Roster/tên đã đồng bộ theo World: Sói178 chỉ Lv4;131 thay loài sói Lv8;203/218 là Xích Nham Lực Sĩ/Cổ Ấn Đao Vệ. Stats giữ nguyên, cả bảy normal đã chốt đánh xa; chi tiết và phần cần tự vẽ nằm ở trang bộ quái.

1. [Kiếm cơ bản → Bù nhìn](combat/compare-0-mob-0-x1.gif).
2. [Cung cơ bản → Bù nhìn](combat/compare-16-mob-0-x1.gif).
3. [Kiếm cơ bản → Sói xanh](combat/compare-0-mob-178-x1.gif).
4. [Cung cơ bản → Huyền nhãn phong](combat/compare-16-mob-134-x1.gif).
5. [Ikkakujuu 58 → Nấm độc](combat/compare-58-mob-53-x1.gif).
6. [Chousoukinkinsa 20 → ba Nấm độc](combat/compare-20-mob-53-x3.gif).

Lớp: quái → carry → lower → upper → head → vũ khí action → source VFX 0→1→2 → tên → impact. Đầu trên tay và điểm ngắm theo silhouette là chỉnh theo yêu cầu; Bù nhìn ngắm bia ngực (chân −45 px). Impact vẫn neo chân. Xem [SOURCE](SOURCE.md).
Nhịp 100 ms để xem; giữ chuyển động homing/mốc resolve client, thêm một mẫu tên chạm tâm ngắm. Ba mục tiêu dùng một projectile chính rồi cùng impact; không damage/Hit/Death giả.

## Map nguồn để nghiên cứu cách ghép

[Thư viện map nguồn](maps/README.md) có **160 ảnh toàn ma trận**, tên `ID-ten-map.png`, cùng ma trận của đủ 177 ID local: 156 ảnh dùng atlas nguồn, bốn ảnh khôi phục atlas từ ma trận trùng hoàn toàn. [Mục lục toàn bộ](maps/CATALOG.md) ghi rõ 17 map còn thiếu atlas. [Tổng quan](maps/overview/README.md) giữ đủ 160 ảnh trong 11 nhóm/25 trang; phần **recommend theo tám vùng Huyền Lộ** có 24 map nguồn, ba crop mỗi vùng, kèm ý đồ phối và giới hạn áp dụng; thêm chín mẫu nham cảnh, cấm vực u ám và kiến trúc độc đáo để so hướng. Mê cung không nằm trong recommend. Các biến thể cùng kiểu vẫn giữ. Đất/đá/cột dưới nước và lượt vẽ foreground theo nhánh client gốc; map 26/38 có ghi chú riêng về tọa độ `uwt` đáng nghi. **Chưa dựng hoặc duyệt tám map Huyền Lộ.** Nền xa và các phần động chưa tái hiện; giới hạn nằm ở trang bộ map.

## Giao diện để nghiên cứu

[Bộ UI và hiệu ứng nhỏ](ui/README.md) có tám nhóm chính, thêm menu/modal/chat/loot, catalog mẫu và [bốn GIF lá/tuyết](ui/README.md#thời-tiết-trên-map). Có [GIF viền đồ/nền khóa và panel nâng cấp](ui/README.md#thông-tin-món-và-nâng-cấp), kèm các ca cuộn thuộc tính, đổi đá/tỷ lệ và thiếu tiền. Viewport 1920×1080 giữ tỷ lệ, nhánh và ngoại lệ của nguồn; bỏ bản phối tự kéo khung/ô. [Tổng quan](ui/overview.png) để lướt, [mảnh PC mức 3](ui/parts-pc3.png) để tra. Asset các phase trước giữ nguyên; phần mới chỉ giữ mẫu demo. Khảo sát đã khép lại, chưa duyệt UI production.

Các màn là bản dựng minh họa từ mã Java local và icon Small/3, chưa phải ảnh chụp runtime hoặc UI Huyền Lộ đã duyệt. Mảnh PC 2.1.9 giữ riêng. Finding item giày trỏ icon quyền trượng, khác biệt phiên bản và giới hạn nút “Chuyển đến” ghi trong trang bộ UI.

## Dựng và kiểm

Từ root repo, cần Python/Pillow và Aseprite CLI; lệnh `verify.py` không cần nguồn local:

```sh
python art-source/references/nso/tools/build.py
python art-source/references/nso/tools/mob_study.py
python art-source/references/nso/tools/verify.py
python art-source/references/nso/tools/map_reference.py --verify
python art-source/references/nso/tools/ui_reference.py --verify
python tools/check_doc_links.py
git diff --check
```
[Manifest](manifest.json): mapping, hash, timing, coverage. Artwork NSO **chưa xác minh quyền phân phối**; không áp giấy phép dự án.
