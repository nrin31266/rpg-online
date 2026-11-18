**Hiện hành 2026-11-15:** thông số bên dưới giữ nguồn/pose nền gốc; owner bổ sung `hit_override` cho [biểu cảm mới đã chọn](../../../mobs/hit-reactions/source.md), hạ pixel3, Hit/Die chung PNG cuối. [Owner/preview](../../../../art/mods/53/README.md).

# Nấm Yêu 53-hl — nguồn và cách dựng

**Lưu trữ hiện hành — 2026-11-12:** artwork chỉ còn bản chính ở `art/mods/53/sprites/`, `study/`, `source/`. Metadata và ghi chép tại thư mục này được giữ để bảo toàn provenance/cấu hình. Bản ảnh trùng cũ đã được đối chiếu SHA-256 trước khi xóa. Script remake đọc/ghi vị trí mới; script và manifest NSO gốc không thay đổi trong đợt dọn này. Các kết quả build phía dưới là lịch sử kiểm ở thời điểm tạo artwork.

**Draft, chờ chủ dự án duyệt; chưa import Unity.** Ba pose mới thay hình trong review riêng, không thay roster hoặc nguồn NSO.

## Provenance

- Artwork: sprite sheet AI remake tham khảo Nấm NSO 53, do chủ dự án cung cấp ngày 2026-11-11. Tác giả/công cụ/model/job sinh ảnh chưa được cung cấp; không ghi là NSO nguyên bản hoặc tranh tự vẽ hoàn toàn.
- `art/mods/53/source/source.png`: bản sao nguyên byte của ảnh đính kèm “Bộ ba nấm yêu pixel xianxia.png”; kích thước thực **2172 × 724**, RGBA, khác kích thước trong brief. SHA-256 nằm trong `manifest.json` tại cùng thư mục.
- Codex xử lý hậu kỳ và dựng preview bằng Python/Pillow; **không gọi AI generation hoặc PixelLab**. Reviewer: chủ dự án, chưa duyệt.
- Tham khảo NSO có quyền bên thứ ba chưa xác minh, dùng theo trạng thái nghiên cứu/`borrowed-demo` của dự án. Phần đạn g99, mục tiêu và impact vẫn là artwork tham khảo NSO; không đổi quyền khi ghép preview. Chưa dùng trong scene/definition hoặc bản phát hành.

## Tách ảnh và chuẩn hóa

1. Chia sheet thành ba vùng nguồn 724 × 724; tìm hình bằng alpha ≥128 và giữ thành phần liên thông lớn nhất trong từng vùng. Alpha thấp quanh viền được loại; không blur, không bào mòn hoặc cắt mất outline chính.
2. Đo chân bằng trung bình X của vùng đỡ ở ba hàng cuối của thân nguồn. Đặt chân vào cùng X **51**, đáy hình cùng Y **75** (tọa độ biên dưới, hàng cuối có hình là74). Không dùng tâm nón/crop để căn thân.
3. Tất cả dùng chung hệ số **69/526 ≈ 0.131179**, nearest-neighbor; làm tròn kích thước pixel gây sai lệch aspect dưới0.6%. Không kéo riêng chiều ngang/dọc hoặc xoay sprite. Hình hữu hình lần lượt **75 × 69, 74 × 69, 65 × 72 px**.
4. Cùng canvas **102 × 78**, pivot **(0.5,0)**, đệm ít nhất3px. Chân nằm cao hơn đáy canvas3px ở cả ba pose; đây là khoảng đệm đồng nhất, không phải nhảy anchor. Canvas rộng hơn nguồn NSO để giữ cap nghiêng khi thân neo chân; kích thước hình nấm gần nguồn78 ×69. Đây là raster ở kích thước density3, **không nhân3 thêm lần nữa**.
5. Dùng palette chung32màu chọn theo artwork, gồm tím nón, xanh bạc hà, kem thân và các màu xanh mắt được giữ riêng. Không dithering/AA; alpha output chỉ0/255, RGB trong suốt bằng0. Thu nhỏ làm mất một số vân/gradient rất nhỏ; mắt, lông mày, dấu nón và outline vẫn đọc được ở1×.
6. `extraction` trong manifest ghi cell/bbox nguồn, chân, pixel rác loại, kích thước và vị trí paste từng pose; script có thể dựng lại từ source gốc được lưu trong repo.

## Mapping pose → action

| Action | Raster/chuỗi | Trạng thái và giới hạn |
| --- | --- | --- |
| Idle |0|Ảnh đứng; giữ pose, không có raster thở mới.|
| Move |1,1,0,0|Reuse hai dáng cúi/đứng; không có chân hoặc in-between mới.|
| Attack A |0|Reuse; chưa có windup/release vẽ riêng.|
| Attack B |—|**Missing**; ô GIF ghi không có động tác riêng.|
| Hit |2 khi Idle/Move; flash trên current attack khi đang đánh|Presentation proposal, giữ pha nền; không gây stun/damage.|
| Death |2 + bật/nảy/văng theo template|Reuse reaction; quỹ đạo review, không phải strip chết mới hoặc physics/gameplay.|

Actions dùng nguyên hàm `action_grid` sáu ô (2cột ×3hàng) và lật cả assembly ở nửa sau. Chu kỳ **9.6giây**,100ms/sample; các sample giống có thể gộp hold trong GIF. Death ra khỏi khung và Attack B trống là có chủ ý, các state còn lại luôn có thân.

Combat dùng nguyên `mob_ranged.scene`: hai ô gần/xa, cùng nhân vật mục tiêu bộ trắng, impact và g99 vàng + dư ảnh scale2 của binding53. Nửa sau lật cả cảnh, tổng **8giây**. Lấy đà/release/hồi thế là **reuse/offset**, không có raster đánh mới. Tắt lean xoay toàn sprite; giữ nón đúng hình. Socket đo từ mắt xanh pose0, tọa độ PNG **(71,54)**, tương đối pivot **(20,-24)**; tại release cộng root offset của template. Không dùng lại muzzleNSO(34,-33). Thân vẫn hiện khi phóng; không thêm đòn gameplay. Mỗi GIF dùng palette chung cho tất cả frame, tránh đổi màu theo frame; flash Hit là hiệu ứng có chủ ý.

## Output và tích hợp

- PNG: `art/mods/53/sprites/53_hl_0.png`, `53_hl_1.png`, `53_hl_2.png`.
- Review: `art/mods/53/study/53-hl-frames.png`, `53-hl-actions.gif`, `53-hl-combat.gif`.
- Builder: `art-source/references/nso/tools/mob_53_hl.py`; regression: `test_mob_53_hl.py`.
- Metadata: `manifest.json` bên cạnh tài liệu này sở hữu provenance/PNG/action/socket/review hashes. Manifest study chỉ đăng ký `artwork_variants`; không gắn remake vào `selection`, `assets` hoặc31output NSO. Verifier kiểm31reference NSO và kiểm3review remake riêng tại art/mods; inventory NSO không nhận artwork remake. Recorder chỉ ghi media reference được khai báo, tránh thu nhầm remake thành NSO.
- `build.py` thêm fallback cùng font DejaVuSans theo đường dẫn Debian/Ubuntu khi đường dẫn cũ không có; không đổi cỡ font/layout.

Chạy từ root repository với Python3/Pillow và DejaVuSans:

```sh
PYTHONDONTWRITEBYTECODE=1 python3 art-source/references/nso/tools/mob_53_hl.py
PYTHONDONTWRITEBYTECODE=1 python3 art-source/references/nso/tools/mob_study.py --verify
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s art-source/references/nso/tools -p 'test_*.py'
PYTHONDONTWRITEBYTECODE=1 python3 art-source/references/nso/tools/verify.py
```

Lệnh đầu dựng lại riêng53-hl và tự kiểm; không ghi đè quái cũ. Build study đầy đủ cũng gọi builder53-hl khi thấy đăng ký variant; record nguồn NSO vẫn tách riêng. Full verifier còn yêu cầu Aseprite CLI cho vòng xuất/nhập các master cũ; thiếu CLI không phải bằng chứng roundtrip đã pass. Không commit/push tự động.

## Kết quả kiểm ngày 2026-11-11

- Python 3.12.3 / Pillow 10.2.0, repository revision `f519a6e` trước thay đổi này.
- Builder và `--verify`: pass. Rebuild lần hai cho 3 PNG, 3 review và manifest có SHA-256 giống từng byte.
- `mob_study.py --verify`: pass cho 10 rigs, 81 pose, 31 media NSO và 3 media remake riêng. Không đổi roster.
- Unittest discovery: **76 tests pass**, gồm 5 regression mới cho remake.
- `verify.py`: pass review, provenance và inventory **271 PNG**; dừng ở Aseprite round-trip do không có executable `aseprite` trên PATH. Không coi vòng round-trip hoặc import Unity đã pass.
- Đối chiếu trước/sau: **760 PNG/GIF/Aseprite cũ giữ nguyên SHA-256**; các thay đổi file cũ chỉ là đăng ký variant và 3 file Python builder/verifier đã liệt kê. Source download và source lưu trong repo có cùng hash.
- Link checker: 659 local links, không hỏng anchor hoặc thiếu file; `git diff --check` pass.
- Đã xem preview 1×/3×, sheet, frame Hit và frame release gần/xa; bộ tự kiểm giải mã tất cả GIF frame, giữ thân caster ở cả hai hướng, alpha/đệm/neo và mắt xanh của cả ba PNG. Chưa kiểm scene, movement/combat hoặc camera thực tế trong Unity.
