# Map04 — Trúc Ảnh Lâm / Unity Height V1

REVIEW_PENDING — chỉ scene review, chưa thay NSO135 hoặc gắn actor/quest vào CombatArena.
Map03 checkpoint `e5171707fe89013561d0df2a86b685338e8a4831`,254 file;
45/45 LFS object upload, local=remote. [CI Ubuntu và Windows đều PASS](https://github.com/nrin31266/rpg-online/actions/runs/48010008897).
Full PlayMode Map03:73/76 PASS ở lượt đầu;3/3 PASS sau reload và cập nhật2 consumer
NSO004 cũ. Small290 test giữ nguyên, UI timing baseline PASS; không dùng ngoại lệ.

## Nguồn và pipeline

Approved `truc-anh-lam-approved-v1`,20160×2592px, PPU96,210×27u. Giữ37 module,
layout/scene/approval/checksum gốc. `export_map04.py` đọc renderer với effective
catalog của rock correction; dùng TapeTrace/AssetTable/HuyenLoMapBuilder chung.
Không import panorama làm sprite. Reference có22 actor QA; environment có0.
Bốn phase nước×240ms; creek chỉ decorative, không tự tạo gameplay nước.

`Map04ReviewBuilder` gọi HuyenLoMapPhysicsBuilder; dùng prefab H01, movement,
camera và ReviewInputActionRepair đã duyệt. Map04 chưa được đăng ký vào
zone-sources; không tạo production game song song. MapArtworkStripCapture chụp
native theo dải4032px để không yêu cầu render target20160px.

## Cao độ và collision

[Height table](previews/map04-height-v1/height-table.json),
[audit](previews/map04-height-v1/exports/height-audit.json),
[before/after](previews/map04-height-v1/review/before-after.png).
Hạ chọn lọc4 mặt overlapA72–144px; nâng đáy GROUND_18 một grid72px; hạ cầuA72px
và hai mặt đầu cầuB72px. Không đổi chiều rộng, scale, palette, hình khối module,
map gốc hoặc movement/camera. Hình thân đất vẫn kín, actor dưới đứng trên mặt
riêng; upper body không có solid collider kín.31 solid source,55 one-way source,
2boundary và camera trigger; các strip coplanar hợp nhất khi build.

Tuyến review phân loại quest/main, combat access và optional bridge. Main đi/về
qua mặt đỡ trung gian OV_B_top_11 trước đáy trũng; không giả định rơi xuyên nền
ở cùngX. Điểm teleport của fixture dùng SnapAfterTeleport của camera gốc.
Ba cầu source ghi allow_dropthrough nhưng review pipeline chưa hỗ trợ: export
giữ sourceRequestedDropThrough=true, allowDropThrough=false; lối quay về qua
mép/sân, không âm thầm thêm cơ chế. Kiểm nhảy ngắn/giữ và hai nhịp độc lập.

Audit tĩnh vẫn giữ2 cảnh báo generic mob138px+18 dưới cầuA (available138px).
Các actor QA tại đó là Sói sprite visible78px, còn GiápThú proposal là84px; profile
chung cố ý bảo thủ, không bỏ warning hoặc dùng nó để kết luận AI/HPbar đã đạt.
Actual actor, HPbar và chase chỉ xác nhận khi gắn mob ở bước sau.

## Spatial proposal

[24 slot CSV](previews/map04-height-v1/mob-placement.csv),
[proposal JSON](previews/map04-height-v1/mob-placement.json),
[sơ đồ](previews/map04-height-v1/review/mob-placement.png).
Giữ4 SóiLv4,10 GiápThúLv8,10 HuyềnNhãnPhongLv10 từ snapshot scene thật;
identity/catalog/spawnGroup/patrol offset và gameplay không đổi.
Ground lanes chỉ chọn support liên tục cùngY; airborne giữ khả năng fly/hover/
dive/return gốc. Không dùng đường nhảy player để chứng minh AI đi được qua tầng.

QuestSession dùng GiápThú cho drop Q8, không đổi RNG/credit. Vật thể gameplay
thật `SealPlacement_1` yêu cầu Lv15/Q11; đề xuất(105,9.75)u ở OV_B_top_4.
`TA4_BrokenSeal` trong artwork là decor/Q8, không tự biến thành quest objective.
Chưa áp dụng spatial vào production. SafeAnchor đề xuất(3,3.75)u; cửa Đông
vẫnLv8/Q8, phía TâyLv1; arrival tương lai phải bind hai chiều ở bước tích hợp.

## Trạng thái kiểm chứng

Kết quả runtime/parity/counter cuối được bổ sung sau runner. Evidence thô ngoài
Git tại `/tmp/huyen-lo-map04-integration/`; không đưa screenshot/log vào commit.
Chưa commit/push Map04, chưa triển khai Map05. Không thay Map01–03/camera/runtime.

## Counter Editor (không phải FPS production)

Preview6717 placement dùng92 raster asset;380 SpriteRenderer +111 Tilemap trong
root art (492 GameObject). Physics ở root riêng, không tính0 collider của root art
thành tổng collider map. Raw texture214.676.356byte≈204,73MiB; Editor Profiler
428.660.530byte≈408,80MiB. Nhiều placement tái dùng texture; không import mỗi ô
một PNG. Còn bộ nhớ player/camera/Editor ngoài số này.
Ba mẫu counter Render trong motor fixture: CPU main6,50–9,33ms, render8,52–16,29ms,
total11,63–16,29ms. Một mẫu76 StandardDrawCalls và30 DynamicBatches. Counter
generic DrawCalls/Batches không hợp lệ, GPU FrameTime trả0 nên không kết luận
GPU. Đây là vài mẫu Editor, có Scene/Game View và test runner; chưa là benchmark,
FPS player hoặc bằng chứng cần streaming mới. Không giảm chất lượng/đổi renderer.

## Kiểm chứng đã có

Python5/5 PASS (117,343s), kiểm4 render tape×4 phase, không panorama input,
guard approved, geometry/surface/height và roster24. GUID/meta2965file,0 lỗi/
0 cảnh báo ở lượt đọc hiện tại. Motor nhảy ngắn179,3549px và hai nhịp276,1841px,
khớp baseline; không retune. Sáu mặt đỡ overlap/camera PASS. Bài gộp route đầu
vượt180s được tách theo tuyến; không tăng thời gian chờ/assertion để che lỗi.
Lượt đi cầuB/C phát hiện waypoint giữa nhịp khiến jump intent đến muộn; bổ sung
waypoint ở hai mép từng span, giữ nguyên artwork/collision.

Kết quả PlayMode cuối:9 testcase đều có PASS qua các lượt đích. Lượt9 đầu:
6PASS/3FAIL do waypoint cầu/nhánhB; sau bổ sung hai mép span,3/3PASS(101,687s).
Không thay terrain/movement/collider để xử lý fixture. Bảy tuyến (main,3overlap,
3cầu) đã đi liên tục hai chiều; chỉ teleport để đặt điểm đầu độc lập của mỗi
route, không teleport giữa tuyến. Các trường hợp overlap camera và short/two-beat
được kiểm riêng. Không dùng kết quả này để khẳng định AI24actor hoặc combat.

EditMode2/2 PASS(7,301s); rebuild/open owned review đã chạy lại sau khi dữ liệu
route chốt, production CombatArena không thay byte. JSON null water có thể
deserialize thành object rỗng trong JsonUtility; verifier kiểm rect==null giống
builder, không tạo water collider. Tổng scene review89collider gồm player.

Unity parity cuối16/16 native frame0pixel sai: approved/HeightV1 × reference/
environment ×4phase. Mỗi frame20160×2592 được chụp5dải4032px rồi ghép đúng tọa
độ; source frame dựng từ module renderer, không dùng panorama làm input. Scene
parity additive tạm đã đóng không lưu. Raw images/log chỉ ở/tmp và UnityTemp.

## Bàn giao

Người dùng xác nhận “Hoạt động tốt” sau rebuild, script reload, restart Play,
nhảy ngắn/giữ, F5 và đổi focus. Log repair đúng13 cache action; Move/Jump/F5
khớp map gốc; không đổi focus policy. Giữ Map04HeightPreview Play Mode.
Trạng thái REVIEW_PENDING, chưa duyệt chính thức terrain/approval-v2.

Checksum953/953 map chính thức; ledger preview riêng kèm verification.json.
Hash1983file được bảo vệ không đổi, bao gồm CombatArena và Map01–03. LFS fsck,
git diff --check, GUID/meta và quét file mới/large-file PASS. Bổ sung đúng6path
Map04 cần thiết vào allowlist, chưa stage/commit/push Map04. Năm font SDF và
packages-lock có sẵn được giữ ngoài checkpoint; không restore.

File chính:export_map04.py, map04_height.py, plan_map04_mobs.py, review_map04.py,
test_map04.py; inputs/map04-existing-roster.json; exports/truc-anh-lam/;
previews/map04-height-v1/; Map04ReviewBuilder/MapArtworkStripCapture;
Map04ReviewTests/Map04HeightPlayTests, Map04HeightPreview và Unity PNG/tile/meta.
