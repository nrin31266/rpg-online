# Map05 Bạch Vân Nhai — artwork, physics và Height V1

**REVIEW_PENDING · 2026-12-10 · Son-world-maps · nền 3439d4fd7a45445360895627aee558cb20cd8005.**

Đã dựng độc lập `Map05PhysicsReview` từ approved-v1 và `Map05HeightPreview` từ
preview chọn lọc. NSO059 trong CombatArena, `zone-sources.json`, GameplayMapAuthoring,
roster và mọi binding production giữ nguyên. Không promote package, stage, commit,
push hoặc merge. Unity6000.5.9f1 ARM64 / MCP10.0.0 trên Apple M1 Pro, Metal;
Python3.12.3 ARM64 / Pillow10.2.0 Raqm qua interpreter macos-dev hiện có.

## Artwork và thác

Package thực tế: 17280×4032px, PPU96, 180×42u, 77 module nguồn, 88 surface,
98 route proposal, ba overlap, family Mountain. Adapter Map05 dùng renderer gốc
và operation tape hiện hành; không dùng panorama làm sprite, không cắt panorama,
không scale hoặc đổi màu. Helper Map04 khóa bởi Map05–07 không sửa.

Approved-v1 có 9764 placement; preview có 9684. Mỗi bản dùng119 sprite environment
chọn lọc, bốn Tilemap và116 SpriteRenderer. Texture nhập theo content hash, dùng
lại phần trùng với các map trước. Actor và QA marker không nằm trong environment.
Ảnh tham chiếu nguồn thực render sáu ong;20 slot artwork không phải roster gameplay.

Native Unity capture tại đúng PPU96: **8/8 frame khớp RGBA,0 pixel khác** — hai
variant × bốn pha. Nguồn so sánh là render lại module/source; capture Unity được
ghép từ strip4032px để không vượt kích thước RenderTexture. Hash từng frame nằm
trong [verification.json](previews/map05-height-v1/verification.json).

Thác `main_falls`: x8208, top1152, bottom3672, rộng288px; bốn pha180ms, vòng720ms.
Source, thân, chân, mask, alpha và layer giữ nguyên ở preview.12 sequence runtime
đã chuyển qua đủ bốn sprite trong Play Update; test xác nhận wrap về frame0.
Actor sorting0/10/20 ở trước artwork (sorting lớn nhất−6317), kể cả tầng dưới.
Không có water hazard/collider/drop-through. Capture qua URP SingleCameraRequest
không gây cảnh báo memoryless đã gặp ở công cụ capture khác; không đổi render settings.

- [Panorama environment](previews/map05-height-v1/review/environment.png)
- [Before / After](previews/map05-height-v1/review/before-after.png)
- [Terrain audit overlay](previews/map05-height-v1/review/height-audit.png)
- [Collider overlay](previews/map05-height-v1/review/collider-overlay.png)
- [Bốn pha native](previews/map05-height-v1/review/waterfall-phases.png)
- [Game View checkpoint](previews/map05-height-v1/review/game-view-checkpoints.png)

## Physics và Terrain Height Audit

Geometry khai báo39 solid-top và49 one-way surface. Builder coalesce các one-way
đồng phẳng:87 collider map +1 player =88 collider scene. Thân đá giữ kín về artwork,
không đóng hộp collider quanh thân đá tầng trên. Sáu checkpoint upper/lower của
OV_A/B/C đều có support độc lập, player trong viewport và camera ortho5.625.
Camera bounds lấy từ canvas; shared camera và motor không đổi.

Audit bao phủ88 surface và98 link nguồn, cộng95 chiều ngược =193 bản ghi có hướng.
Điểm trung tâm plateau trong proposal không đủ làm waypoint runtime: mép overlap
có thể bắt chân lên tầng khác. Recipe review vì vậy ghi rõ waypoint sát mép với
footprint motor, support theo hướng đi và tuyến quay lại riêng. Audit tuyến thực
đi có354 link /10 tuyến có hướng, rise tối đa144px; khoảng X lớn trong bảng là
đoạn đi trên support liên tục, không mặc định là khoảng nhảy qua vực.

Nhảy thực đo, không retune: nhịp ngắn179.3548px, hai nhịp276.1843px. Tuyến bắt buộc
và các nhánh review đều PASS hai chiều với AirJumpCount0; không dùng giới hạn nhịp
hai để biện minh cho terrain. Chỉ sáu surface sau thay đổi; Y native tăng là hạ xuống.

| Surface | Y nguồn | Delta | Y preview |
| --- | ---: | ---: | ---: |
| OV_C_upper.s11 | 1944 | +72 | 2016 |
| OV_C_upper.s12 | 1800 | +216 | 2016 |
| OV_C_upper.s13 | 1944 | +216 | 2160 |
| OV_C_upper.s14 | 2160 | +144 | 2304 |
| OV_C_upper.s15 | 2376 | +72 | 2448 |
| OV_C_upper.s17 | 2808 | −72 | 2736 |

Props/marker/camera samples bám support dịch đồng bộ. Không đổi cụm thác, các tầng
khác hoặc nền núi/biển mây. [Bảng88 surface](previews/map05-height-v1/height-table.json)
và [placement changes](previews/map05-height-v1/placement-changes.json) ghi toàn bộ delta.

| Tuyến | Vai trò / kiểm tra | Kết quả Play |
| --- | --- | --- |
| lower_pass / return | Tuyến chính, thấp, kết nối Tây–Đông | Liên tục hai chiều, PASS |
| upper_loop_A / return | Thềm Tây, overlap A, tiếp cận chiến đấu | Liên tục hai chiều, PASS |
| upper_loop_B / return | Thác, đỉnh thác, overlap B | Liên tục hai chiều, PASS |
| upper_loop_C / return | Thềm khai thác, đèo Đông, overlap C | Liên tục hai chiều, PASS |
| overlook_spur / return | Mỏm tùng, nhánh khám phá cụt, quay lại phía Tây | Liên tục hai chiều, PASS |
| return_drop_0/1/2 | Proposal rơi thẳng dưới one-way liên tục | Không chấp nhận; dùng đường mép/quay lại ở trên |

Ba proposal rơi thẳng vẫn được giữ trong audit như hạn chế, không âm thầm thêm
drop-through hoặc khoét collider. Mỗi test tuyến chỉ đặt chân tại điểm bắt đầu;
sau đó dùng intent của motor đi toàn tuyến và quay lại, không teleport đoạn khó.

- [Audit approved](exports/bach-van-nhai/height-audit.csv)
- [Audit98 proposal + chiều ngược của preview](previews/map05-height-v1/exports/height-audit.csv)
- [354 link runtime review](previews/map05-height-v1/compiled-route-audit.csv)

## 25 mob và spatial binding dự kiến

Đã đọc roster/session hiện hành:13 `arena-134` Huyền Nhãn Phong Lv10 và12
`arena-222` Đoạt Mạch Tặc Lv13, respawn25s. Giữ slot, definition, spawn-group,
fixedAppearance và Linh biến của cả25; không lấy20 vị trí artwork thay roster.
[CSV25 mob](previews/map05-height-v1/mob-placement.csv) ghi feet/surface/tầng,
home/walk/patrol, clearance sau proxy body/hover/margin, spacing, khoảng cách portal
và SafeAnchor. [JSON](previews/map05-height-v1/mob-placement.json) ghi policy và giới hạn;
[overlay](previews/map05-height-v1/review/mob-placement.png) là proposal, không actor runtime.

Ground lane chỉ dùng support đồng Y liên tục, chừa mép; flying lane giữ bounded
hover/dive/return. Đây là kiểm tĩnh cho bố trí: chưa chứng minh AI pursuit, combat,
death/respawn hay mật độ25 actor trong runtime mới. Kích thước pose/hurtbox phải
kiểm khi được phép binding; không thay AI, HP, sát thương, EXP, loot hoặc quest.

Đoạt Mạch Tặc có actor hiện hành: `Assets/GameArt/Probes/CombatArena/Mob_222.asset`
trỏ `Assets/GameArt/Characters/NSOMobReference/nso-222-poses.png` (15 pose).
Artwork Huyền Lộ mới cho222 vẫn **MISSING_ART**. Không tạo sprite mới, thay identity
hoặc dùng marker missing-art làm gameplay. Review chuyển động không instantiate mob.

[Spatial proposal](previews/map05-height-v1/spatial-proposal.json) dùng tọa độ local Map05:

| Binding | Tọa độ / quy tắc dự kiến |
| --- | --- |
| Player Spawn / anchor_bvn / hồi sinh | (3,6); giữ session/SafeAnchor policy |
| exit_bvn_to_tal | (0.375,6), Lv1 không quest; đích Map04 (208.5,10.5) giữ nguyên |
| Arrival từ exit_tal_to_bvn | (3,6); điều kiện vào hiện hành Lv8 + Q8 |
| exit_bvn_to_xnc | (179.625,12), Lv8 + Q8; đích Map06 (1.8,7.5) giữ nguyên |
| Arrival từ exit_xnc_to_bvn | (178.5,12) |
| SealPlacement_2 | (137.75,16.5), base.s32; QuestProp Q11 / Lv15 hiện hành |
| NPC | Không có |

SealScar/ChiselMarks chỉ là decor. Artwork đề xuất gate Đông Lv12/Q8Completed
khác production Lv8/Q8; proposal giữ đúng policy production, không đổi progression.
Tất cả tọa độ trên chưa ghi vào binding production hoặc map liền kề.

## Kiểm thử và số liệu Editor

| Check | Bằng chứng |
| --- | --- |
| Source approved-v1 | Tái dùng104/104 output byte/pixel và21/21 regression đã xác minh trên macOS; source/helper không đổi |
| Exporter Map05 | `artifacts/macos-dev/python -m unittest discover -s art-source/map-integration -p test_map05.py -v`:6/6 PASS |
| EditMode Map05 |2/2 PASS, job `ab9c9b645c5049a794d274bbdff10d0e` |
| PlayMode Map05 |7/8 PASS ở job `d3f4b85270a54692b50625d8f53ab250`; sau sửa recipe tuyến chính, targeted main PASS1/1 job `f6a068fec88c4cabad29587c23be5df2` (131.03s). Tám case có PASS, không phải một lượt8/8 |
| Native pixel parity |8/8 frame,0 pixel khác |
| Input reload/rebuild | Scene đã rebuild; reload khi Play: input enabled,13 cache đúng action,0 detached; phím RightArrow tổng hợp qua Input System350ms làm player đi1.5799u, không phải kiểm phím vật lý |

Không áp dụng BASELINE-UI-001. Các lần đầu thất bại do waypoint/support ở mép
overlap và tuyến quay lại; sửa recipe Map05, không sửa motor. Một lượt test không
khởi tạo do file guard mới chưa import đã được xử lý bằng import/compile rồi chạy
lại; không tính0 test như PASS. Các kiểm tra repository cuối và trạng thái bàn giao
được ghi trong verification.json.

Kiểm tra repository đã chạy: `tools/check_doc_links.py` (763 link),
`python -m unittest discover -s tools/tests -v` (7/7),
`.agents/skills/unity-csharp-scripting/scripts/check_unity_project.py apps/client-unity`
(3227 file,0 lỗi/0 warning), `.githooks/check_staged_files.py --all` và bản không
tham số, `git lfs fsck`, `git diff --check`, `git diff --cached --check`.
Các lệnh Python đều dùng `artifacts/macos-dev/python`. Rà riêng372 file mới:
14 file >500000 byte; bảy PNG có filter LFS, bảy JSON/scene có exact allowlist,
không có media/log bị cấm.35 local link của các tài liệu integration/Map05 được
kiểm riêng vì checker repository chỉ quét tập tài liệu quy định.

`git lfs status` không hoàn tất vì lệnh nội bộ `git update-index -q --refresh`
không có quyền ghi index trong sandbox, kể cả GIT_OPTIONAL_LOCKS=0. LFS fsck và
kiểm filter/size ở trên vẫn PASS; không stage hoặc đổi quyền index để lấy status.

| Số liệu trên M1 Pro / Metal | Giá trị và giới hạn |
| --- | --- |
| Renderer artwork |120 =4 TilemapRenderer +116 SpriteRenderer |
| Collider toàn scene |88 =87 map +1 player |
| PNG nhập chọn lọc |2,698,624 byte |
| Texture raw |776,648,020 byte (~740.7MiB) |
| Texture Profiler object memory |1,553,320,910 byte (~1.45GiB); footprint Editor đáng chú ý, không phải VRAM production |
| Thác CPU |12 sequence,2000 lượt gọi warmed ShowAtTime:5.8261ms tổng,2.913µs/lượt cả12; gồm switch sprite, không gồm draw/GPU |
| Render counter |SetPass35 hợp lệ cho toàn Editor; Draw Calls/Batches trả valid=false, không báo0 |
| FrameTimingManager một mẫu |CPU1.3766ms, main0.6403ms, render0.9551ms, GPU1.4126ms; mẫu Editor đơn lẻ, không suy FPS production |

Không giảm chất lượng hoặc thêm streaming framework. Capture Game View dùng
URP request và camera hiện hành1137×475; checkpoint ảnh không phải native pixel parity.
CUA gửi phím vật lý không khả dụng trong phiên; input tổng hợp và cache check không
thay thế nghiệm thu cảm giác điều khiển bằng bàn phím MacBook.
Lệnh đưa Unity ra foreground qua AppleScript cũng không truy cập được ứng dụng
trong sandbox; người dùng chọn cửa sổ Unity và click Game View để chơi thử.

## Tái dựng và bảo toàn

```sh
artifacts/macos-dev/python art-source/map-integration/export_map05.py --evidence /tmp/huyen-lo-map05-review/approved
artifacts/macos-dev/python art-source/map-integration/export_map05.py --height-preview --evidence /tmp/huyen-lo-map05-review/height
artifacts/macos-dev/python art-source/map-integration/plan_map05_mobs.py
artifacts/macos-dev/python art-source/map-integration/review_map05.py
artifacts/macos-dev/python -m unittest discover -s art-source/map-integration -p test_map05.py -v
```

Exporter có variant approved/height và evidence folder; `--refresh-routes` chỉ
cập nhật metadata khi scene, geometry, water, artwork command/assets và hash RGBA
không đổi. Unity: menu **Huyen Lo → Map Artwork → Build Map05 Height Preview**,
sau đó **Open Map05 Height Preview**. Builder dùng physics builder hiện có;
chỉ mở review riêng khi các scene cần đóng sạch, không lưu scene người khác.

[Danh sách file mới](previews/map05-height-v1/new-files.txt) chia rõ adapter/recipe,
export/preview, scene/tests và asset nhập. Tracked change của lượt này chỉ là
README integration và bảy path chính xác trong large-file allowlist. Không sửa
validator, threshold, workflow, .gitattributes hoặc dependency.

Đối chiếu SHA256 toàn bộ5995 tracked file với snapshot đầu lượt: ngoại trừ hai
file cố ý đổi ở trên, mọi file giữ nguyên, bao gồm Map01–04, Map06–08, CombatArena,
helper Map04, shared input/motor/camera và sáu file dirty có sẵn. Năm font từng bị
Unity ghi cache phát sinh trong lượt; bản đó đã backup riêng, rồi khôi phục đúng
byte/hash đầu lượt theo quyền người dùng xác nhận. `packages-lock.json` không đụng.
Guard chỉ chặn lưu font khi build/review Map05 do mình sở hữu, không sửa font hay
lifecycle input dùng chung. CI hosted Map04 chưa xác minh qua API do không có
credential hợp lệ sẵn; HTTP404 không được coi là CI thất bại.

Artifacts mới trong repo khoảng97.1MiB; raw capture, log và backup font nằm ngoài
repo ở `/tmp/huyen-lo-map05-review`, khoảng165.8MiB, gồm73.7MiB font cache backup.
Dung lượng cuối ghi trong verification.json. Không xóa cache hoặc
dữ liệu người dùng. Khi bàn giao, Map05HeightPreview Play, không Pause, overlay tắt;
chờ người dùng chơi thử và duyệt artwork/height, chưa làm production integration.
