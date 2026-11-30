**Hiện hành 2026-11-15:** thông số bên dưới giữ nguồn/pose nền gốc; owner bổ sung `hit_override` cho [biểu cảm mới đã chọn](../../../mobs/hit-reactions/source.md), hạ pixel3, Hit/Die chung PNG cuối. [Owner/preview](../../../../art/mods/134/README.md).

# Huyền Nhãn Phong 134-hl — nguồn và cách dựng

**Lưu trữ hiện hành — 2026-11-12:** artwork chỉ còn bản chính ở `art/mods/134/sprites/`, `study/`, `source/`. Metadata và ghi chép tại thư mục này được giữ để bảo toàn provenance/cấu hình. Bản ảnh trùng cũ đã được đối chiếu SHA-256 trước khi xóa. Script remake đọc/ghi vị trí mới; script và manifest NSO gốc không thay đổi trong đợt dọn này. Các kết quả build phía dưới là lịch sử kiểm ở thời điểm tạo artwork.

**Draft, chờ chủ dự án duyệt; chưa import Unity.** Bộ review riêng dùng đúng pipeline53_hl/131_hl, không thay roster hoặc artworkNSO gốc.

## Provenance

- Chủ dự án cung cấp sheet AI remake tham khảo Huyền Nhãn Phong NSO134 ngày2026-11-11, tên “Ảnh ChatGPT 22_43_53 11 thg 11, 2026.png”. Model/job cụ thể chưa xác minh; không nhận là NSO nguyên bản hoặc hoàn toàn vẽ tay.
- `art/mods/134/source/source.png` là bản sao nguyên byte của ảnh đính kèm, kích thước thực **2048 ×703, RGBA**. Hash nguồn được pin trong `manifest.json` cùng thư mục.
- Codex hậu kỳ bằng Python3/Pillow; **không dùng AI generation/PixelLab**, không cài công cụ mới. Reviewer là chủ dự án, chưa duyệt. Hiện chỉ dùng làm PNG/review, chưa có binding Unity/MobDefinition/scene.
- ReferenceNSO và phần nhân vật mục tiêu, g99, impact có quyền bên thứ ba chưa xác minh; giữ trạng thái nghiên cứu/`borrowed-demo`. Không đổi quyền nguồn khi phối preview.

## Tách pose và chuẩn hóa

- Không chia ảnh thành bốn ô bằng nhau: cánh pose1 trải ngang vượt ranh giới một phần tư sheet. Phân tích thành phần liên thông ở alpha≥128 xác định bốn hình chính và **ba chấm tím phản ứng** của pose3. Bỏ halo alpha thấp; giữ outline/cánh/râu/chân/thân, không blur/erosion/AA.
- Vùng nguồn: `(0,0,440,703)`, `(440,0,1050,703)`, `(1080,0,1550,703)`, `(1600,0,2048,703)`. Bounding box và số pixel của mỗi hình nguồn được pin trong metadata để chặn crop cắt hoặc dịch cánh. Ba vùng chấm tím được whitelist riêng; không coi chúng là rác, không tạo chấm mới.
- Một hệ số **0.18** cho cả bốn pose, nearest-neighbor, không xoay hoặc kéo riêng cánh. Hình hữu hình lần lượt **69 ×98, 99 ×68, 66 ×76, 70 ×97 px**. NguồnNSO là92 ×92,95 ×70,74 ×86,92 ×92; hình remake có cánh dài/mảnh hơn. Chọn scale gần envelope cánh dọc/ngang cũ, không dùng area-match làm phóng lớn thân/cánh mảnh.
- Canvas chung **144 ×130**, pivot file `(0.5,0)`, thân neo **(72,102)**, không ép chạm đất. Root nguồn author theo vùng thân/bụng tại tọa độ global `(237,460)`, `(815,449)`, `(1280,488)`, `(1828,460)`. Tọa độ local từng cell nằm trong metadata. Pose bay thấp chủ ý ngả thân/đưa đầu tới trước, không lấy đáy cánh hoặc đáy bbox làm root.
- Kích thước resize làm tròn pixel có sai lệch aspect dưới0.9%; không có biến dạng chủ ý. Đệm PNG ít nhất3px, alpha chỉ0/255 và RGB trong suốt bằng0. Đây là raster density3, **không nhân3 thêm lần nữa**.
- Palette chung32màu: cánh tím/gân xanh bạc, giáp nâu đồng, mắt/mỏ/râu vàng, mắt phản ứng trắng ngà. Không dithering; giữ chi tiết mặt ở1×. Gradient/nét cực nhỏ của sheet lớn được gộp về palette, không tự thêm chi hoặc pose mới.

## Pose → action

| Action | Raster/chuỗi | Trạng thái và giới hạn |
| --- | --- | --- |
| Idle |1,1,0,0|Hai pose cánh thật trong sheet, cùng cycle với mẫu134; giữ hover, không bước chân.|
| Move |1,1,0,0|Reuse cycle cánh; không có raster bay trung gian mới.|
| Attack A |2|**Reuse/proposal** từ pose bay thấp; chưa có raster chích riêng hoặc windup/release mới. Không kế thừa nhãn “gesture chích” của artworkNSO sang ảnh mới.|
| Attack B |—|**Missing**, ô GIF ghi không có động tác riêng.|
| Hit |3 khi Idle/Move; flash current attack khi đang đánh|Pose giật mình thật và3chấm nguồn; presentation proposal, không reset clock/damage/stun.|
| Death |3 + pop/rơi/nảy/văng của template quái bay|Reuse reaction; chưa có strip chết riêng, không mô phỏng physics/gameplay.|

## Review bay và combat

- Dùng `mob_study.canvases`, `panel`, `action_grid`; sheet4panel theo thứ tự0–3. Actions giữ sáu ô2cột ×3hàng, nửa sau mirror cả assembly.
- Actions thêm bobbing pixel Y `[0,-1,-2,-1,0,1,2,1]`, mỗi mức giữ2sample; biên độ±2px, không scale/rotate hoặc thay chân. Bob áp vào raster presentation, kể cả nền chuyển động của Death trước quỹ đạo thoát. Kiểm bảo toàn alpha xác nhận bob không làm mất cánh/chấm. Tổng96sample ×100ms = **9.6giây**; AttackB trống và Death ra khỏi khung là có chủ ý.
- Combat dùng nguyên `mob_ranged.scene` của134: nhân vật mục tiêu **default**, khoảng cách gần100, **hover-60**, lean0; bob/lấy đà/hạ xuống đánh gần và hồi thế theo template, không thêm bước chân.
- Socket mới ở **mỏ vàng pose2**, tọa độ PNG **(97,110)**, offset theo pivot **(25,-20)**; không dùng lại NSO`(38,-44)` hoặc đo trên pose đứng. Tại release, cộng root offset/hover của chính sample release; thân vẫn hiện. Mirror cả scene mang theo socket đúng một lần.
- Đánh xa dùng g99 vàng + dư ảnh scale2, impact50 và mục tiêu từ templateNSO; không thêm skill hay logic damage. Tổng80sample ×100ms = **8giây**, nửa sau lật. Lấy đà/ra đòn/hồi thế dùng pose reuse + offset, không phải raster vẽ mới.
- GIF dùng chung helper palette toàn timeline của53_hl. Không nhảy màu theo frame; Hit flash là hiệu ứng có chủ ý. Đây là review, chưa là animation runtimeUnity.

## File và chạy lại

- PNG: `art/mods/134/sprites/134_hl_0.png` đến `134_hl_3.png`.
- Review: `art/mods/134/study/134-hl-frames.png`, `134-hl-actions.gif`, `134-hl-combat.gif`.
- Builder: `art-source/references/nso/tools/mob_134_hl.py`; regression: `test_mob_134_hl.py`.
- Metadata riêng: `manifest.json` ở đây sở hữu source/normalization/palette/actions/socket/hashes. Manifest study chỉ đăng ký `artwork_variants/134-hl`; không đổi selection/roster hoặc record31mediaNSO.
- File chung thay đổi tối thiểu: manifeststudy, `mob_study.py` và `verify.py` để nhận variant mới/4PNG riêng. Không sửa artwork hoặc metadata/script53_hl/131_hl, không sửa `SOURCE.md`/tài liệu thiết kế.

Từ root repository với Python3/Pillow và DejaVuSans:

```sh
PYTHONDONTWRITEBYTECODE=1 python3 art-source/references/nso/tools/mob_134_hl.py
PYTHONDONTWRITEBYTECODE=1 python3 art-source/references/nso/tools/mob_study.py --verify
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s art-source/references/nso/tools -p 'test_*.py'
PYTHONDONTWRITEBYTECODE=1 python3 art-source/references/nso/tools/verify.py
```

Lệnh đầu chỉ dựng134-hl và tự kiểm; thêm `--verify` để chỉ kiểm. Full study build cũng biết variant mới, recorder không thu nhầm vào provenanceNSO. Full verifier còn yêu cầu executable `aseprite` cho round-trip các master cũ; Pillow đủ dựng bộ này. Không commit/push tự động.

## Kết quả kiểm ngày 2026-11-11

- Python 3.12.3 / Pillow 10.2.0, nền repository revision `f519a6e`. Giữ nguyên công việc 53_hl/131_hl đang có trong working tree.
- Builder và verifier riêng pass. Rebuild lần hai cho 4 PNG, 3 review và manifest có SHA-256 giống từng byte.
- `mob_study.py --verify`: pass cho 10 rigs/81 pose/31 media NSO và 3 bộ remake riêng với 9 media. Không đổi roster, selection hoặc record output NSO.
- Unittest discovery: **90 tests pass**, gồm 8 regression mới về chặn cắt cánh, neo thân, bobbing không cắt alpha, giữ đúng 3 chấm phản ứng, loại rác, hash nguồn, mapping/socket và recorder.
- Full `verify.py`: pass review/provenance/inventory **278 PNG**; dừng ở round-trip master cũ do thiếu executable `aseprite`. Không báo round-trip master hoặc Unity import đã pass.
- Snapshot trước/sau: **774 PNG/GIF/Aseprite có sẵn giữ nguyên hash**. Tất cả file của 53_hl/131_hl, kể cả source/metadata/script, giữ nguyên byte. Source download và bản lưu trong repo có SHA-256 giống nhau.
- Phạm vi task: 12 file mới cho 134_hl, chỉ 3 file chung thay đổi: manifest study, `mob_study.py`, `verify.py`; mọi file art-source có sẵn khác giữ nguyên.
- Link checker: 659 local links, không thiếu file/hỏng anchor; `git diff --check` pass.
- Đã xem PNG ở 1×/2×, sheet4pose, frameHit và frameRelease gần/xa. Tự kiểm giải mã toàn bộ GIF, palette chung, caster còn hiện ở cả hai hướng/panel, root/alpha/padding/wing bounds và particles. Actions GIF88 frame mã hóa/9600ms; combat GIF62 frame mã hóa/8000ms, hold giống được gộp mà không đổi timeline.
- Chưa kiểm camera, AI, movement/combat hoặc scene thực tế trong Unity. Không commit/push.
