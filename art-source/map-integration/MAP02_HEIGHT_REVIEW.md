# Map02 Height V1 — báo cáo review

Trạng thái **REVIEW_PENDING**. Branch `Son-world-maps`, checkpoint
`3b9d03c3b1a31227cac8ea22b3adad4cc3c6bc55` giữ nguyên. Preview không promote
`thanh-truc-vien-approved-v1`, không đổi CombatArena/NSO028, chưa bind NPC/Bù Nhìn.

## Cao độ và sự thuận tiện

- Canvas6912×2016 / PPU96 /72×21u; sân giữa và sân dưới Điện giữY1440.
- Khoảng đỉnh Tây–đường về504→288px (5,25→3u), kết hợp hạ đỉnh144 và nâng đường72.
- Khoảng Điện–sân dưới432→288px (4,5→3u), hạ Điện144px; bậc Tây144/144/144→144/72/72.
- Lối tắt Đông216→144px; bậc kế tiếp72px. Cổng, cây/props, spawn và exit theo nền mới.
- Q2 tới:8→5 liên kết đi lên; Q2 về:6→5. Đây là số đoạn cao độ trong dữ liệu,
  không phải đo số lần bấm phím của người chơi. Cảm giác di chuyển chờ người dùng duyệt.
- Sàn gỗ tùy chọn còn cần hai nhịp: đã thử một nhịp không tới, giữ nhịp hai tới và tiếp đất.
  Lối lên trái giữgap216px; nửa phải giảm288→216px sau khi mặt đất được đồng bộ.
- Không resize/scaleY hay vẽ lại sprite. Núi/trúc nền xa giữplacement; cây bám mặt đất,
  nhà, biển, hàng rào dịch nguyên module.12 surface và30 placement chính thay đổi.
- Đã sửa lỗi retile: hàng mở rộng khi nâng nền phải dùng body tile, không đưa bottom cap
  vào giữa thân đất. Regression kiểm bottom cap chỉ ở hàng cuốiY1944.

| Surface | Y cũ→mới px | Cao độ world cũ→mới u |
| --- | --- | --- |
| HV_GROUND_00 | 1440→1440 | 6→6 |
| HV_GROUND_01 | 1512→1512 | 5.25→5.25 |
| HV_GROUND_02 | 1584→1512 | 4.5→5.25 |
| HV_GROUND_03 | 1512→1512 | 5.25→5.25 |
| HV_GROUND_04 | 1440→1440 | 6→6 |
| HV_GROUND_05 | 1224→1296 | 8.25→7.5 |
| HV_GROUND_06 | 1152→1224 | 9→8.25 |
| HV_COURSE_OVERLAP_TOP_0 | 1296→1296 | 7.5→7.5 |
| HV_COURSE_OVERLAP_TOP_1 | 1224→1296 | 8.25→7.5 |
| HV_COURSE_OVERLAP_TOP_2 | 1080→1224 | 9.75→8.25 |
| HV_COURSE_OVERLAP_TOP_3 | 1152→1296 | 9→7.5 |
| HV_COURSE_OVERLAP_TOP_4 | 1224→1296 | 8.25→7.5 |
| HV_COURSE_OVERLAP_TOP_5 | 1296→1368 | 7.5→6.75 |
| HV_COURSE_OVERLAP_TOP_6 | 1368→1368 | 6.75→6.75 |
| HV_HALL_OVERLAP_TOP_0 | 1296→1296 | 7.5→7.5 |
| HV_HALL_OVERLAP_TOP_1 | 1152→1224 | 9→8.25 |
| HV_HALL_OVERLAP_TOP_2 | 1008→1152 | 10.5→9 |
| HV_HALL_OVERLAP_TOP_3 | 1080→1224 | 9.75→8.25 |
| HV_HALL_OVERLAP_TOP_4 | 1152→1296 | 9→7.5 |

Hai vùng overlap giữ kín sprite thân đất; upper edge và lower solid độc lập.
Đoạn đi qua thấp nhất144px trừ6px edge và129,6px player body còn8,4px clearance;
đây là bậc nối, không phải chỗ đặt combat. Ở đỉnh mỗi cụm gap mới288px.
Bù Nhìn phụ dưới Điện có210px đến edge: silhouette114px +36px headroom còn60px.
Mentor trên sân cao có khoảng trời mở; conservative profile192×192+24px.
Hitbox/combat thật của NPC/Bù Nhìn chưa được bind và vẫn cần kiểm trong bước tiếp.

## Marker đề xuất

| ID | Feet px mới | World local u |
| --- | --- | --- |
| PhongDu | 4788,1152 | 49.875,9 |
| DiepLam | 5508,1152 | 57.375,9 |
| HV_Dummy_01 | 2772,1440 | 28.875,6 |
| HV_Dummy_02 | 3312,1440 | 34.5,6 |
| HV_Dummy_03 | 3852,1440 | 40.125,6 |
| HV_Dummy_04 | 2124,1368 | 22.125,6.75 |
| HV_Dummy_05 | 4536,1440 | 47.25,6 |
| SafeAnchor | 6660,1224 | 69.375,8.25 |
| HV_EntrySpawn | 6588,1224 | 68.625,8.25 |

Bù Nhìn05 dịch riêngX4500→4536 (+36px) để toàn silhouette tránh mép bậc thấp;
không đổi identity/count/group. Ba slot sân chính, hai slot phụ. Source quest contract,
logic Q2/Q3/Q6, portal eligibility và các thông số gameplay không thay đổi.

## Kết quả thực tế

- Compile thành công trên Unity6000.5.9f1, đúngproject `apps/client-unity`.
- Python integration regression30/30 PASS (gồm7 Height V1/audit cases).
- MapArtwork EditMode18/18 PASS, gồm kiểm từng collider khớp data và lifecycle input.
- PlayMode bản cũ3/3 PASS; Height V1 cuối3/3 PASS. Không sửa assertion để bỏ lỗi.
- Height V1 đi liên tục5 route: Q2 tới/về, nhánh dưới Điện, shortcut Đông và training
  access đủ5slot; zero teleport sau spawn, zero second-beat jump trên các route này.
- Bốn điểm đứng trên/dưới overlap, nhảy1/2 nhịp, sàn gỗ tùy chọn, reset và camera hai
  biên PASS. Checkpoint đặt riêng chỉ chứng minh support; route proof ở test liên tục.
- Lượt đầu phát hiện route quay về từ Bù Nhìn phụ kết thúc dưới cùng một mặt đỡ còn
  liên tục. Đã sửa data để đi hết mép tới sân giữa rồi rơi xuống; audit cảnh báo loại
  lỗi này. Không khoét đất hoặc dùng DropThrough.
- Native Unity panorama so renderer Height V1:0 RGBA pixel sai khác cho environment
  và reference,6912×2016,frameCount1. Reference có5 minh họa Bù Nhìn; Play scene không
  chứa chúng hoặc NPC/combat actors ngoài player.
- Capture đã sửa lỗi hai review additive chungorigin/layer gây ảnh chồng: tạm dùng
  render-only suppression cho scene khác và khôi phục `finally`; không đổi camera,
  enabled state, gameplay hay serialized data của map khác.
- Motor giữ nguyên hash; fixture tap hiện đo181,8432px, hai nhịp276,1843px. Audit dùng
  mốc179,3548px thận trọng; short-tap theo frame có sai biệt vài pixel. Mục tiêu144px
  trên tuyến chính có margin so cả hai lượt đo, không tăng khả năng nhảy.

Evidence ngoài Git: `/tmp/huyen-lo-map02-height-v1/` gồm full native panorama,
collider overlay,6 Game camera1920×1080, job results, TSV route/envelope và SHA proof.
Bộ PNG preview nguồn nằm trong `previews/map02-height-v1/review/`.
Input sau rebuild/hot reload: cache Move/Jump/F5 đúng, input gốc enabled; mất focus
thì action map tắt theo bảo vệ cũ, quay lại Game View thì bật lại.
Người dùng đã xác nhận native keyboard/focus: “Hoạt động bình thường” sau khi
thử arrows, nhảy ngắn/giữ, F5 rồi di chuyển và Codex↔Unity.

## Pipeline và phạm vi

Nguồn chính: `build_map02_height_preview.py`, `previews/map02-height-v1/`,
`export_map02.py` (thêm tham số data/output cho tái sử dụng, giữ default cũ),
`terrain_height_audit.py`, `TERRAIN_HEIGHT_STANDARD.md` và các Height review/tests.
Common Unity capture được cô lập scene; không sửa controller/motor/physics semantics.

[Terrain Height Standard](TERRAIN_HEIGHT_STANDARD.md) là gate bắt buộc cho Map03–08:
quét toàn bộ surface, phân loại route, kiểm dx/headroom/overlap/comfort, rồi kiểm
bằng motor/camera thật. Tool chỉ đọc; không tự chỉnh artwork approved. Mob ground
patrol, boss/telegraph và PvP court phải có kiểm riêng, không suy từ player jump.

Không stage/restore font SDF, packages-lock hoặc build-report ngoài checkpoint.
Không commit/push. Approval/checksum Map02 chính thức và bảy map còn lại không đổi.


Chốt kiểm chứng cuối:52 file preview dựng lại byte-identical;53 mục checksum
preview và130 dependency approved nguồn PASS; GUID/meta0 lỗi/0 cảnh báo,
Git LFS fsck và git diff --check PASS.3.005 file được bảo vệ không đổi SHA-256,
bao gồm các map approved, NSO, imported assets/review cũ, CombatArena, motor và camera.
Console cuối chỉ có Unity AI Account timeout warning có sẵn; không có error/exception.

Danh sách đầy đủ78 file liên quan của lượt này ở
`/tmp/huyen-lo-map02-height-v1/changed-files.txt`; Git status/diff và raw jobs cũng ở
cùng thư mục. Source chuẩn và kết quả cũ giữ nguyên; không stage, commit hoặc push.
