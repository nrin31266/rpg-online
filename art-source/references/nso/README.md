# NSO — bộ tham khảo chất lượng 3

**Đã duyệt làm chuẩn phong cách/cách ghép cho Huyền Lộ (2026-11-06).** [Art owner](../../../docs/03-art/art-and-visual-production.md#approved-art-direction) chốt hướng tự vẽ và dùng tạm asset cho demo; pack này vẫn là artwork NSO, không là art tự vẽ hoặc gameplay đã tích hợp Unity.

Hướng hình kết hợp **kiếm hiệp và tiên hiệp ngang nhau**: nhân vật ghép mảnh theo pose, vũ khí đổi góc theo động tác, VFX tách vai trò phát chiêu và trúng đích. Ưu tiên tự vẽ theo hướng này trong thời gian cho phép; phần mượn để demo phải giữ nguồn theo [quy trình asset](../../../docs/00-development/tooling-and-assets.md#demo-art-policy).

## Tra nhanh

| Cần xem | Bắt đầu ở đâu | Nội dung |
| --- | --- | --- |
| Nhân vật / phối đồ | [Bảng ba bộ](#nhân-vật) · [Sáu phối áo/quần](character/mix.png) | Pose, hai hướng, Head, thứ tự lớp và carry; master tách từng bộ |
| Kiếm / Cung | [Danh sách chiêu](#kiếmcung-đến-cấp-100--24-mẫu-có-paint) | 24 mẫu có paint, Stand/Fly, phát chiêu và trúng đích; có hai mẫu Lv100 đã chọn |
| Quái | [Bộ quái và checklist](mobs/study/README.md) | Sheet frame, GIF từng động tác, đánh gần/xa và các phần phải tự vẽ thêm |
| Map | [Thư viện](maps/README.md) · [Tất cả ID](maps/CATALOG.md) · [Tổng quan / recommend](maps/overview/README.md) | 160 ảnh nguồn; lựa cảnh theo tám vùng Huyền Lộ, chưa là map game mình |
| Giao diện / hiệu ứng nhỏ | [Bộ UI](ui/README.md) · [Tổng quan](ui/overview.png) | 39 PNG + 10 GIF: màn PC, thông tin món, cường hóa, loot, lá và tuyết |
| Mảnh ảnh / nguồn | [Asset rời](assets/README.md) · [Nguồn và sai khác](SOURCE.md) | 245 fragment nhân vật/vũ khí/VFX, 22 PNG quái; map/UI giữ asset và manifest riêng |

Ảnh và master dùng Git LFS; chạy `git lfs pull` sau khi clone. Các builder dùng mảnh đã lưu trong repo, không cần `research/`; yêu cầu công cụ ở [cuối trang](#dựng-và-kiểm). Tên NSO trong các bảng dùng để tra nguồn/ID; tên hiển thị và luật của Huyền Lộ theo [docs game](../../../docs/README.md).

![Bộ quái đã chọn](mobs/study/overview.png)

## Nhân vật

Mỗi bộ có **30 pose** trên sheet 6×5 (1152×1120), bốn Head 2/23/24/25 (mặc định **23**) và master riêng 106 frame. Master phối chéo có 30 frame. Raster, layer và timing được giữ trong các file Aseprite.

| Bộ | Pose | Head | Hai hướng | Lớp | Carry | Master |
| --- | --- | --- | --- | --- | --- | --- |
| Trắng gốc | [30 pose](character/default-poses.png) | [4 Head](character/default-heads.png) | [Facing](character/default-facing.png) | [Layers](character/default-layers.png) | [Kiếm/Cung](character/default-carry.png) | [Aseprite](editable/character-default.aseprite) |
| A1 Lam võ phục | [30 pose](character/A1-poses.png) | [4 Head](character/A1-heads.png) | [Facing](character/A1-facing.png) | [Layers](character/A1-layers.png) | [Kiếm/Cung](character/A1-carry.png) | [Aseprite](editable/character-A1.aseprite) |
| A7 Thái Dương Cốt Ngọc | [30 pose](character/A7-poses.png) | [4 Head](character/A7-heads.png) | [Facing](character/A7-facing.png) | [Layers](character/A7-layers.png) | [Kiếm/Cung](character/A7-carry.png) | [Aseprite](editable/character-A7.aseprite) |

Giữ bộ trắng gốc (Upper1/Lower0), thêm A1 (Upper7/Lower8) và A7 (Upper197/Lower198). Loop đi bộ lần lượt dùng trắng → A1 → A7; `idle.png` vẫn trắng. Các chiêu Kiếm/Cung xen kẽ ba bộ theo cấp mở, giữ cùng bộ xuyên suốt Stand/Fly và hồi thế. Đây là cách trình bày mẫu; không gán outfit vào class hoặc progression.

[**Sáu phối chéo Upper/Lower**](character/mix.png): trắng/A1, trắng/A7, A1/trắng, A1/A7, A7/trắng, A7/A1. Mỗi ô có đứng → chém Kiếm → giương Cung, chung Head23. [Master phối riêng](editable/character-mix.aseprite) giữ năm pose đại diện cho mỗi phối (0/4/7/15/18); các bộ ghép không là sáu item hay outfit gameplay mới.

**Giới hạn nguồn:** pose lộn 8–11 gộp thân cam trong Head, không tách áo/quần. Bộ gốc giữ đúng bốn ảnh lộn nguồn; A1/A7 và phối chéo giữ pose nhảy 7 ở bốn ô đó, không giả đã có bốn tranh lộn mới cho từng bộ. Không skill nào trong 24 mẫu dùng 8–11. Xem [finding](SOURCE.md).

[Nghỉ](character/idle.gif) · [chạy](character/run.gif) · [nhảy/rơi](character/jump-fall.gif) · [phản ứng 21](character/reaction-21.gif).
[PNG alpha bộ trắng](character/idle.png). Các sheet nhỏ theo từng bộ nằm trong bảng trên; không giữ bản gộp trùng.

## Kiếm/Cung đến cấp 100 — 24 mẫu có paint

[Kiếm trang 1](combat/sword-overview-1.png) · [Kiếm trang 2](combat/sword-overview-2.png) · [Cung trang 1](combat/bow-overview-1.png) · [Cung trang 2](combat/bow-overview-2.png). Mỗi trang tối đa sáu mẫu, giữ đủ 24 paint trong master/GIF. Mỗi ô là một GIF riêng có Stand/Fly khi nguồn có; Fly rỗng ghi rõ. Fly nâng người/VFX/tên 72 px; kiếm có Bù nhìn trên bục, cung bắn chéo xuống Bù nhìn dưới đất. Bục/vạch đất chỉ là guide. Cấp là mốc mở chiêu trong `skill.level`, không phải paint ID. Giữ scale/gốc, khung pose 192×192.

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

[Bộ mười mẫu đã chọn và checklist vẽ](mobs/study/README.md): Bù nhìn0, Nấm53, Sói 178, Trúc Giáp Thú131, Huyền nhãn phong134, Đầu lĩnh đạo tặc222, Đại Lực Sĩ203, Tướng giặc218; Hỏa Kỳ Lân141/U Minh Khuyển204 là hai phương án hình cho cùng Boss Lv20. Mỗi mẫu có **sheet đủ frame + GIF sáu ô động tác cùng lúc**, xem hai hướng và nhãn phần thiếu. [Bộ chín mẫu gần/xa](mobs/study/README.md#ranged-mapping) được chốt ngày 2026-11-07: bốn normal gốc dùng đầu vàng + dư ảnh theo vị trí cũ; các atlas giữ body/weapon tại caster và chuyển riêng attack VFX tới người ở xa. [Bảng tổng hợp](mobs/study/combat-overview.png) và GIF từng con có hai hướng. Đầu trắng/xanh và các bản ranged cũ đã loại. Các loop quái cũ đã bỏ để tránh trùng; master mobs chỉ giữ bốn mẫu cho encounter.

Sói 178 đã bỏ pose phản ứng/chết4 khỏi mọi loop chạy/encounter/master review. Ong 134 dùng Attack2/Hit–Death3 theo hình, báo bất nhất JAR local. Hit có hai ngữ cảnh, normal Death bật/nảy/văng thay fade tại chỗ. Bộ mới còn báo mapping sai/thiếu của 203/204 và chỉnh viền atlas trong preview, giữ PNG nguồn nguyên. Roster/tên đã đồng bộ theo World: Sói 178 chỉ Lv4; 131 thay loài sói Lv8; 203/218 là Xích Nham Lực Sĩ/Cổ Ấn Đao Vệ. Stats giữ nguyên, cả bảy normal đã chốt đánh xa; chi tiết và phần cần tự vẽ nằm ở trang bộ quái.

1. [Kiếm cơ bản → Bù nhìn](combat/compare-0-mob-0-x1.gif).
2. [Cung cơ bản → Bù nhìn](combat/compare-16-mob-0-x1.gif).
3. [Kiếm cơ bản → Sói xanh](combat/compare-0-mob-178-x1.gif).
4. [Cung cơ bản → Huyền nhãn phong](combat/compare-16-mob-134-x1.gif).
5. [Ikkakujuu 58 → Nấm độc](combat/compare-58-mob-53-x1.gif).
6. [Chousoukinkinsa 20 → ba Nấm độc](combat/compare-20-mob-53-x3.gif).

Lớp: quái → carry → lower → upper → head → vũ khí action → VFX nguồn 0→1→2 → tên → impact. Đầu trên tay và điểm ngắm theo silhouette là chỉnh theo yêu cầu; Bù nhìn ngắm bia ngực (chân −45 px). Impact vẫn neo chân. Xem [SOURCE](SOURCE.md).
Nhịp 100 ms để xem; giữ chuyển động homing/mốc resolve client, thêm một mẫu tên chạm tâm ngắm. Ba mục tiêu dùng một projectile chính rồi cùng impact; không damage/Hit/Death giả.

## Map nguồn để nghiên cứu cách ghép

[Thư viện map nguồn](maps/README.md) có **160 ảnh toàn ma trận**, tên `ID-ten-map.png`, cùng ma trận của đủ 177 ID local: 156 ảnh dùng atlas nguồn, bốn ảnh khôi phục atlas từ ma trận trùng hoàn toàn. [Mục lục toàn bộ](maps/CATALOG.md) ghi rõ 17 map còn thiếu atlas. [Tổng quan](maps/overview/README.md) giữ đủ 160 ảnh trong 11 nhóm/25 trang; phần **recommend theo tám vùng Huyền Lộ** có 24 map nguồn, ba crop mỗi vùng, kèm ý đồ phối và giới hạn áp dụng; thêm chín mẫu nham cảnh, cấm vực u ám và kiến trúc độc đáo để so hướng. Mê cung không nằm trong recommend. Các biến thể cùng kiểu vẫn giữ. Đất/đá/cột dưới nước và lượt vẽ foreground theo nhánh client gốc; map 26/38 có ghi chú riêng về tọa độ `uwt` đáng nghi. **Tám map Huyền Lộ chưa có bản ráp được duyệt.** Nền xa và các phần động chưa tái hiện; giới hạn nằm ở trang bộ map.

## Giao diện để nghiên cứu

[Bộ UI](ui/README.md) giữ tám nhóm chính, thêm menu, modal, chat, loot và catalog mẫu. Xem [tổng quan](ui/overview.png) để chọn phần, [mảnh PC mức 3](ui/parts-pc3.png) để tra texture. Viewport **1920×1080**; cửa sổ bên trong giữ nhánh và ngoại lệ của mã nguồn.

- **Đồ đã nâng cấp:** viền chạy trong [Hành trang](ui/02-inventory-equipment.gif), [Rương](ui/04-storage.gif) và [trang bị đang đeo](ui/02-equipped.gif). Cấp/khóa thuộc từng instance; cùng icon chưa nâng cấp vẫn không có vệt.
- **Thông tin và nâng cấp:** [món hiện tại / xem trước](ui/06-enhancement.gif), [nền khóa và viền +0…+16](ui/06-enhancement-tiers.gif); [chi tiết các ca](ui/README.md#thông-tin-món-và-nâng-cấp) có sao, option, kích ẩn, cuộn nội dung, đá, chi phí, trần tỷ lệ và thiếu tiền.
- **Thời tiết:** [bốn GIF trên map](ui/README.md#thời-tiết-trên-map) cho lá và tuyết. Vệt trang bị/đuôi đạn được phân loại riêng, không gọi chung là hiệu ứng map.

Đây là bản dựng từ Java local và icon đã lưu, chưa là ảnh chụp client PC 2.1.9 hay UI Huyền Lộ đã duyệt. Trang UI ghi bất nhất nguồn, dữ liệu mẫu và phần mới đọc mã. Yêu cầu game mình mở panel thông tin liền bên phải vẫn theo [Art/UI](../../../docs/03-art/art-and-visual-production.md#common-ui-kit-và-các-view); các ảnh nguồn không thay quyết định đó. Chỉ giữ asset demo của đợt UI, bảo toàn asset các đợt trước.

## Dựng và kiểm

Chạy từ root repo. Cần Python 3, Pillow và DejaVu Sans tại đường dẫn font trong script; kiểm round-trip master hoặc dựng nhân vật/combat cần Aseprite CLI. Map/UI dựng từ asset đã commit, không cần JAR/SQL/UnityPy hay thư mục `research/`.

**Kiểm bộ đang lưu** — không ghi đè ảnh/master:

```sh
python art-source/references/nso/tools/verify.py
python art-source/references/nso/tools/map_reference.py --verify
python art-source/references/nso/tools/ui_reference.py --verify
python -m unittest discover -s art-source/references/nso/tools -p test_ui_reference.py -v
python tools/check_doc_links.py
git diff --check
```

**Dựng lại khi sửa nguồn hoặc công thức ghép** — các lệnh này ghi lại đầu ra; chỉ chạy builder của phần đang sửa:

```sh
python art-source/references/nso/tools/build.py
python art-source/references/nso/tools/mob_study.py
python art-source/references/nso/tools/map_reference.py
python art-source/references/nso/tools/ui_reference.py
```

[Manifest chung](manifest.json) giữ mapping, hash, timing và coverage nhân vật/combat; quái, map và UI có manifest trong thư mục tương ứng. Verifier kiểm asset, cách dựng ảnh và round-trip phù hợp từng phần. Chưa kiểm tích hợp Unity, giao dịch online hoặc gameplay qua những ảnh này; trạng thái triển khai ở [Roadmap](../../../docs/04-production/roadmap.md).

Artwork/font NSO là **`borrowed-demo`**, quyền phân phối chưa xác minh; không áp giấy phép Huyền Lộ cho chúng. [SOURCE](SOURCE.md) giữ nguồn, cách sửa và các lỗi dữ liệu chưa xác minh trên dịch vụ gốc.
