# Tổng kiểm kê tám bản đồ Huyền Lộ

**8/8 map integration đã được người dùng nghiệm thu.** Nhánh `Son-world-maps`. [Source selection](zone-sources.json) là owner lựa chọn environment; [dữ liệu kiểm kê đầy đủ](exports/luan-vo-dai/eight-maps.json) giữ tọa độ/ID/CI và dẫn tới từng graph/spatial source. Sandbox giữ `NsoMatrix`, không thuộc tám environment thay thế.

## Artwork và địa hình

Tất cả dùng PPU96. Module là inventory native, không phải số texture entries hoặc render commands. Map08 có40 module local +2shared; Map01 dùng catalog59. Surface là source ID; collider là số ở map root gồm bounds/camera trigger, không tính player. Cầu là nhóm bridge/deck được author, không đếm các thềm one-way như một cầu.

| Map / zone ID | NSO mock trước thay | Approved source / package | Canvas px / world u | Module | Surface / collider / overlap / cầu |
| --- | --- | --- | --- | ---: | --- |
| 01 Vân Khê Thôn / `mock_vankhe` | #017 | `van-khe-thon-approved-v2` / [van-khe-thon](../../art/maps/van-khe-thon/approval.json) | 6048×1728 / 63×18 | 59 | 20 / 25 / 2 / 1 |
| 02 Thanh Trúc Viện / `mock_thanhtrucvien` | #028 | `thanh-truc-vien-approved-v2` / [thanh-truc-vien](../../art/maps/thanh-truc-vien/approval.json) | 6912×2016 / 72×21 | 58 | 19 / 20 / 2 / 0 |
| 03 Sương Hoa Nguyên / `mock_suonghoa` | #004 | `suong-hoa-nguyen-approved-v2` / [suong-hoa-nguyen](../../art/maps/suong-hoa-nguyen/approval.json) | 13248×2016 / 138×21 | 28 | 27 / 28 / 2 / 0 |
| 04 Trúc Ảnh Lâm / `mock_trucanhlam` | #135 | `truc-anh-lam-approved-v2` / [truc-anh-lam](../../art/maps/truc-anh-lam/approval.json) | 20160×2592 / 210×27 | 37 | 86 / 88 / 3 / 3 |
| 05 Bạch Vân Nhai / `mock_bachvannhai` | #059 | `bach-van-nhai-approved-v2` / [bach-van-nhai-approved-v2](../../art/maps/bach-van-nhai-approved-v2/approval.json) | 17280×4032 / 180×42 | 77 | 49 / 51 / 3 / 0 |
| 06 Xích Nham Cốc / `mock_xichnhamcoc` | #096 | `xich-nham-coc-approved-v2` / [xich-nham-coc-approved-v2](../../art/maps/xich-nham-coc-approved-v2/approval.json) | 18432×3744 / 192×39 | 42 | 75 / 40 / 3 / 0 |
| 07 Cổ Ấn Cấm Địa / `mock_coancamdia` | #097 | `co-an-cam-dia-approved-v2` / [co-an-cam-dia-approved-v2](../../art/maps/co-an-cam-dia-approved-v2/approval.json) | 18144×4032 / 189×42 | 40 | 37 / 38 / 4 / 2 |
| 08 Luận Võ Đài / `mock_luanvodai` | #110 | `luan-vo-dai-approved-v1` / [luan-vo-dai](../../art/maps/luan-vo-dai/approval.json) | 2880×1440 / 30×15 | 40 | 1 / 6 / 0 / 0 |

## Actor và spawn

Roster lấy từ spatial production, không lấy artwork proposal. Normal mob không bao gồm Boss. NPC/mob/Boss giữ definition, animation và gameplay gốc; đời sống mutable ở runtime.

| Map | NPC / normal mob / World Boss | Player spawn feet (u) | SafeAnchor feet (u) |
| --- | --- | --- | --- |
| 01 Vân Khê Thôn | 5 / 0 / 0 | (32.25;6.75) | `anchor_vankhe` (32.25;6.75) |
| 02 Thanh Trúc Viện | 2 / 5 / 0 | (68.625;8.25) | `anchor_ttv` (69.375;8.25) |
| 03 Sương Hoa Nguyên | 0 / 25 / 0 | (3;4.5) | `anchor_shn` (3;4.5) |
| 04 Trúc Ảnh Lâm | 0 / 24 / 0 | (3;3.75) | `anchor_tal` (3;3.75) |
| 05 Bạch Vân Nhai | 0 / 25 / 0 | (3;6) | `anchor_bvn` (3;6) |
| 06 Xích Nham Cốc | 0 / 22 / 0 | (6;8.25) | `anchor_xnc` (6;8.25) |
| 07 Cổ Ấn Cấm Địa | 0 / 22 / 1 | (4;18) | `anchor_coan` (4;18) |
| 08 Luận Võ Đài | 0 / 0 / 0 | (10.5;4.5); B(19,5;4,5), facing trái, gap9u | `anchor_lvd` (3.5;4.5) |

## Portal, quest và checkpoint

Portal ID, destination, level/quest policy và vị trí đầy đủ thuộc spatial JSON của mỗi map. Không thêm portal07→08.

| Map | Binding hiện hành | Checkpoint / CI |
| --- | --- | --- |
| 01 Vân Khê Thôn | EdgeExit về02/03;5NPC gốc và menu quest giữ nguyên | [`3b9d03c`](https://github.com/nrin31266/rpg-online/commit/3b9d03c3b1a31227cac8ea22b3adad4cc3c6bc55) · [Ubuntu/Windows SUCCESS](https://github.com/nrin31266/rpg-online/actions/runs/47802214475) |
| 02 Thanh Trúc Viện | EdgeExit về01;Phong Du/Diệp Lam,Q2SupplyRack,Q3Dummy/class binding | [`4d18578`](https://github.com/nrin31266/rpg-online/commit/4d18578f193e6663e5a3fbce67f7d120a59b7009) · [Ubuntu/Windows SUCCESS](https://github.com/nrin31266/rpg-online/actions/runs/47868059294); artwork checkpoint b9258f9 có CI fail, sửa tại4d18578 |
| 03 Sương Hoa Nguyên | EdgeExit01↔03↔04;drop/killquest gốc | [`e517170`](https://github.com/nrin31266/rpg-online/commit/e5171707fe89013561d0df2a86b685338e8a4831) · [Ubuntu/Windows SUCCESS](https://github.com/nrin31266/rpg-online/actions/runs/48010008897) |
| 04 Trúc Ảnh Lâm | EdgeExit03↔04↔05;SealPlacement_1/Q11 | [`3439d4f`](https://github.com/nrin31266/rpg-online/commit/3439d4fd7a45445360895627aee558cb20cd8005) · [Ubuntu/Windows SUCCESS](https://github.com/nrin31266/rpg-online/actions/runs/48118861610) |
| 05 Bạch Vân Nhai | EdgeExit04↔05↔06;SealPlacement_2/Q11 | [`f5050d0`](https://github.com/nrin31266/rpg-online/commit/f5050d06c2fb0d0bfa5f1dd1ddad333c6de981d9) · [Ubuntu/Windows SUCCESS](https://github.com/nrin31266/rpg-online/actions/runs/48599177127) |
| 06 Xích Nham Cốc | EdgeExit05↔06↔07;SealPlacement_3/Q11;Huyền Môn Lv15/Q11Completed | [`9084fe4`](https://github.com/nrin31266/rpg-online/commit/9084fe432f0636c949896afba5bbc97d9db46daa) · [Ubuntu/Windows SUCCESS](https://github.com/nrin31266/rpg-online/actions/runs/48696696616) |
| 07 Cổ Ấn Cấm Địa | EdgeExit về06 Lv1/noquest;Q12enter/10guard218/Boss141;không portal08 | [`31792f9`](https://github.com/nrin31266/rpg-online/commit/31792f9c64c583f82c8bf872fad0cb34b75717ec) · [Ubuntu/Windows SUCCESS](https://github.com/nrin31266/rpg-online/actions/runs/48737207261) |
| 08 Luận Võ Đài | Không EdgeExit/admission trận;Dev zone access và Q9quest action. A/B là spatial points,không team-assignment runtime | Checkpoint cuối chứa tài liệu này; SHA/CI thực tế báo sau commit, không tự tham chiếu |

## Kiểm thử và giới hạn

Full PlayMode cuối trên MacBook M1 Pro/macOS ARM64, Unity6000.5.9f1: **168/168 PASS,0fail/skip,3600,595s**; đủ **161/161 baseline** Map07, thêm7caMap08. Không BASELINE-UI-001. Rebuild thật9/9zone khớp; parity từng checkpoint0pixel theo báo cáo/evidence tương ứng. Checkpoint cuối chỉ kiểm hash/locks/repository/clean snapshot, không chạy lại traversal/Boss/Full nếu behavior không đổi. [Map08 gameplay](MAP08_GAMEPLAY.md), [verification](exports/luan-vo-dai/verification.json), [checkpoint](MAP08_CHECKPOINT.md).

Map01/02 NPC dùng sprite gốc; Dummy Map02 và mob Map03–07 dùng NSO definition/prefab/animation hợp lệ khi chưa có art Huyền Lộ mới. Từng definition ID được liệt kê trong JSON kiểm kê. Map06 còn thiếu art222/203; Map07 còn thiếu218/141;203 không có trong roster07. Không thay Boss bằng mob/marker. Map08 không có NPC/mob/Boss. Sprite NSO còn dùng không đồng nghĩa environment mock vẫn được chọn; không xóa asset.

Map07 có Boss local thật, nhưng scaled asset HP14859/ATK185/DEF18 và respawn60s demo khác World baseline32000/160/25,15phút. Q12 sourceLv17+Q11Completed; prerequisite/kit runtime dùng để kiểm, không chứng minh hành trình từLv1 hoặc multiplayer credit. Không sửa AI/stats/quest để thay map.

Map08 hoàn tất environment, mặt sân, collider, camera và spatial A/B được người dùng duyệt. Không có PvP opponent/MatchId/countdown/combat hai player/win-loss/settlement/matchmaking/networking. Hạo Vũ challenge chỉ thông báo và Q9practice là quest action. Không tuyên bố PvP hoàn chỉnh/onlinePASS. Arena legacyanchor_lvd được giữ policy và đặt Y4,5 dù artwork proposal không có anchor; online recovery chưa được chứng minh.

SafeAnchor prototype là binding/heal; death UI vềVânKhê hoặc scroll tại chỗ theo code gốc, không tự suy online recovery. Networking/Dedicated/Spring/persistence/production gameplay vẫn thuộc trưởng nhóm hoặc thành viên phụ trách. Tám map hoàn thành không đồng nghĩa toàn bộ game hoàn thành.

[HANDOVER](HANDOVER.md) hướng dẫn nhận nhánh, kiểm tra/rebuild và review trước tích hợp main. Không merge main/rebase/force-push hoặc cleanup phá hủy trong checkpoint này.
