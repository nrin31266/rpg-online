# Map03 — historical Height V1 review (accepted)

**Lịch sử review:** Height V1 đã được người dùng duyệt ngày 2026-12-08 và
promote thành approved-v2. Báo cáo giai đoạn tích hợp hiện hành nằm tại
[MAP03_INTEGRATION.md](MAP03_INTEGRATION.md). Các số liệu và giới hạn bên dưới
ghi lại trạng thái trước promotion. Unity 6000.5.9f1, MCP for Unity 10.0.0, nhánh
`Son-world-maps`. Scene `Map03HeightPreview` đang chạy Play Mode. Người dùng
xác nhận “Hoạt động tốt” khi thử bàn phím, camera, F5 và chuyển focus sau rebuild,
script reload và restart. Đây chưa phải duyệt địa hình Height V1 hoặc số lượng mob.

## Checkpoint Map02

Đã commit và push `b9258f934b404e6a383d1df2ed8dfc6b40bb878c`:

`feat(world): integrate Thanh Truc Vien and reusable mob placement pipeline`

366 file (331 thêm, 35 sửa); local HEAD khớp remote `origin/Son-world-maps` sau
push. Đã tải đủ 47/47 object LFS, 6,4 MB; dry-run không còn object cần push.
Không push nhánh khác. Full PlayMode chạy lại trước checkpoint đạt **68/68 PASS**,
0 failed, 0 skipped, 584,292 giây.

Kết quả còn hợp lệ được tái sử dụng theo yêu cầu: EditMode 51/51, Python 149 test
artwork +30 test integration, 949 checksum và rebuild arena trong môi trường an
toàn. Không chạy lại đối chứng UI baseline. Năm font SDF, packages-lock.json và
mọi build-report.json không được stage.

## Pipeline Map03

- `export_map03.py`: adapter cho renderer Sương Hoa, dùng TapeTrace/AssetTable và
  Unity module builder hiện có. Bốn frame suối, 240 ms/frame. Role reference chứa
  18 actor QA để đối chiếu nguồn; environment không chứa actor. Không dùng
  panorama làm input hoặc một sprite lớn.
- `map03_height.py`: biến đổi bản sao dữ liệu. Hạ bảy mặt đứng 72/144 px, giữ các
  sân thấp và collider solid; ghép lại cột đất trên bằng tile hiện có, dịch nguyên
  cây/props/marker theo anchor. Không scale, recolor hoặc sửa module PNG.
- `plan_map03_mobs.py`: hai phương án dữ liệu/QA, chưa tạo binding production.
- `Map03ReviewBuilder.cs`: wrapper dùng HuyenLoMapPhysicsBuilder, H01 prefab,
  camera và ReviewInputActionRepair hiện hành. Không sửa core builder/runtime.
- `mock_suonghoa` chưa chọn `ApprovedModules`: NSO004/CombatArena giữ nguyên.

Chi tiết cao độ và phương án mob: [README Height V1](previews/map03-height-v1/README.md),
[bảng vị trí CSV](previews/map03-height-v1/mob-placement-options.csv),
[Terrain Height Audit](previews/map03-height-v1/exports/height-audit.json).

## Kiểm chứng thực tế

| Kiểm tra | Kết quả |
| --- | --- |
| Export approved + Height V1, hai role × bốn frame | PASS; reconstruct đúng hash RGBA |
| Unity native pixel parity | 16/16 frame, 0 pixel sai; 13248×2016 |
| Python Map03 | 7/7 PASS; kiểm lock sau cập nhật provenance 1/1 PASS |
| EditMode Map03 | 3/3 PASS, 2,111 giây |
| PlayMode Map03 | 3/3 PASS, 154,848 giây |
| Tuyến đi/về và hai nhánh săn | Bốn route liên tục, 0 teleport sau start, không dùng nhịp hai |
| Hai overlap | Bốn vị trí trên/dưới có grounded; actor nhìn thấy, thân đất kín |
| Nhảy ngắn/hai nhịp | Khoảng 181,84 /276,18 px, giữ nguyên motor |
| Camera/reset | Zoom 5,625; bounds hai đầu và reset về start PASS |
| Input sau rebuild/reload/restart/focus | Move/Jump/F5 đúng runtime map, enabled; người dùng xác nhận tốt |
| Compile/Console | Không lỗi compile; 0 Console error tại lượt kiểm cuối |
| GUID/meta | 2813 file, 0 error, 0 warning |
| Checksum approved Map03 | 94/94 PASS |
| Bảo toàn | 2323 file không đổi, gồm CombatArena, Map01/02, artwork, NSO và runtime |
| LFS fsck / git diff --check | PASS |

Route PlayMode gửi SubmitIntent vào motor gốc, không giả phím hệ điều hành;
phím thật được người dùng kiểm riêng. PlaceOnGround khi đo support, camera,
nhảy và chụp ảnh là kiểm cục bộ, không tính là bằng chứng tuyến liên tục.
Suối nguồn là visual-only; không thêm collider nước hoặc cơ chế bơi.

### Renderer, collider và bộ nhớ

Environment Height V1 có 2178 placement, 67 texture, 136 SpriteRenderer và ba
Tilemap. Physics có 28 collider: 13 solid, 12 edge sau hợp nhất, hai tường và một
camera trigger; không tính collider player. Bộ đếm artwork không gồm rig/player.

Imported PNG: 412375 byte. Bộ nhớ RGBA theo dimensions: 105684772 byte
(khoảng 100,79 MiB). Profiler texture counter: 210850433 byte (khoảng 201,08 MiB)
trong Editor với cấu hình readable/import hiện hành. Đây là số liệu tài nguyên
review, không phải FPS hoặc memory budget production. Chưa đo frame budget trong
player build; không tự đổi atlas, batching hoặc artwork để giảm các số này.

### Hai phương án mob — chưa áp dụng

- **Gameplay hiện hành:** 14 Nấm Lv2 +11 Sói Lv4; giữ đủ 25 identity/catalog slot
  và 11 nhóm nguồn. Vị trí mới là đề xuất.
- **Artwork:** 6 Nấm +12 Sói; giữ đủ 18 marker/10 nhóm, dịch Y cùng terrain preview.
- Kiểm hình học trên toàn WalkRegion: support cùng cao độ, body/sprite, headroom,
  mép tầng và khoảng cách cửa. DS10 của artwork kết thúc patrol cách trigger
  Đông 2,25u; phương án 25 slot chừa 9,75u. Mật độ chạm nhau giữa các lane vẫn
  cần review thực tế khi tích hợp actor.
- AI, chase, respawn và combat trên map mới **NOT TESTED** vì chưa gắn actor.
  Runtime giữ leash 12u, detect 6u và respawn 25 giây. Q4/Q5 không đổi. Không lấy
  route nhảy của player làm bằng chứng mob đi qua được các tầng.

## Ảnh và bằng chứng

Ảnh proposal tái dựng trong package:

- [Panorama](previews/map03-height-v1/review/panorama.png).
- [Before/After](previews/map03-height-v1/review/before-after.png).
- [Terrain Height Audit](previews/map03-height-v1/review/height-audit.png).
- [Hai phương án mob](previews/map03-height-v1/review/mob-options.png).

Ảnh/log native nằm ngoài Git tại `/tmp/huyen-lo-map03-integration/`:

- `unity-parity/{approved,height}/{reference,environment}/unity-[0-3].png`.
- `unity-parity-result.json`, `gameviews/`, `collider/collider-0.png`.
- `edit-job-result.json`, `play-job-result.json`, `continuous-route.tsv`,
  `route-result.json`, `jump-envelope.tsv`, `python-regression.log`.
- `preservation-final.json`, `guid-meta-final.json`, `lfs-fsck-final.log`.

`verification.json` trong preview giữ bản tóm tắt kết quả; không phải approval.
Lệnh build/verify và scene review nằm trong README Height V1.

Map03 chưa commit/push. Không sửa approval/artwork nguồn, Map01/02, Map04–08,
NSO, movement, camera, AI, combat, quest hoặc UI. Chưa thay NSO004 hoặc gắn mob
production. Các thay đổi font/lockfile và build-report ngoài phạm vi giữ nguyên.
