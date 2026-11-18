**Hiện hành 2026-11-15:** thông số bên dưới giữ nguồn/pose nền gốc; owner bổ sung `hit_override` cho [biểu cảm mới đã chọn](../../../mobs/hit-reactions/source.md), hạ pixel3, Hit/Die chung PNG cuối. [Owner/preview](../../../../art/mods/178/README.md).

# Sương Lang 178-hl — nguồn và cách dựng

**Lưu trữ hiện hành — 2026-11-12:** artwork chỉ còn bản chính ở `art/mods/178/sprites/`, `study/`, `source/`. Metadata và ghi chép tại thư mục này được giữ để bảo toàn provenance/cấu hình. Bản ảnh trùng cũ đã được đối chiếu SHA-256 trước khi xóa. Script remake đọc/ghi vị trí mới; script và manifest NSO gốc không thay đổi trong đợt dọn này. Các kết quả build phía dưới là lịch sử kiểm ở thời điểm tạo artwork.

**Draft, chờ chủ dự án duyệt; chưa import Unity.** Cùng pipeline review với53_hl/131_hl/134_hl, không thay roster hoặc artworkNSO gốc.

## Provenance

- Chủ dự án cung cấp sheet AI remake tham khảo Sương Lang NSO178 ngày2026-11-11: “Ảnh ChatGPT 23_04_08 11 thg 11, 2026.png”. Model/job cụ thể chưa xác minh; không ghi là spriteNSO nguyên bản hoặc hoàn toàn vẽ tay.
- `art/mods/178/source/source.png` là bản sao nguyên byte của ảnh đính kèm, **2048 ×682, RGBA**; hash được pin trong `manifest.json` cùng thư mục.
- Codex xử lý bằng Python/Pillow, **không dùng AI generation/PixelLab**, không mua/cài công cụ mới. Reviewer là chủ dự án, chưa duyệt. Hiện dùng làm PNG/review riêng, chưa gắn scene/prefab/MobDefinition.
- NSO reference và artwork mục tiêu, g99, impact có quyền bên thứ ba chưa xác minh; giữ trạng thái nghiên cứu/`borrowed-demo`. Không đổi quyền nguồn khi phối preview.

## Tách pose và chuẩn hóa

- Phân tích alpha≥128 thấy đúng5thành phần liên thông chính, từ trái sang phải. Halo/rác alpha thấp gây viền xám trong preview nguồn được loại; không blur, erosion hoặc anti-alias. Giữ silhouette có thật, không vẽ thêm chi/đuôi hoặc copy phản ứngNSO sang bản mới.
- Vùng nguồn: `(0,0,392,682)`, `(392,0,798,682)`, `(798,0,1228,682)`, `(1228,0,1645,682)`, `(1645,0,2048,682)`. Metadata pin bbox và số pixel từng hình, chặn cắt/dịch đuôi khi sửa vùng tách.
- Root đất chung sourceY **457**; X author dưới vùng thân lần lượt global **200,620,1040,1460,1880**. Không dùng tâm bbox hoặc tâm bàn chân đang bước để căn thân.
- Crop có cùng kích thước và tọa độ tương đối root `(-245,-215,190,0)` cho cả5pose. Vùng crop vượt cell được đệm trong suốt sau khi tách hình, tránh lấy đuôi của pose kế bên. Không cắt mất lông/tai/chi/đuôi.
- Scale chung **0.38**, nearest-neighbor; crop435 ×215 thành165 ×82. Sai lệch aspect do làm tròn khoảng **0.55%**, không kéo/xoay chân hoặc thay tỷ lệ riêng từng pose.
- Canvas chung **200 ×96**, pivot **(0.5,0)**, root đất **(100,93)**, cùng vị trí paste **(7,11)**. Đệm tối thiểu3px. Hình hữu hình lần lượt **139 ×78,146 ×78,156 ×72,151 ×75,145 ×75**, gần nguồnNSO có hình đứng146 ×70 và các pha chạy150 ×75–76. CanvasPNG rộng hơn do padding chung, không phải phóng đại con sói.
- Pose0/1/3/4 kết thúc ở Y93 (hàng cuối có hìnhY92). **Pose2 vươn dài giữ pha chân rời đất6px** như nguồn; root đất vẫn cố định. Không hạ riêng pose2 để biến pha bay thành trượt chân.
- Palette chung32màu trong metadata: lông lam đậm, bờm bạc, dấu xanh ngọc, mắt/nanh vàng và tai hồng nhạt. Không dithering; alpha0/255, RGB trong suốt bằng0. Gradient cực nhỏ được gộp về palette, mắt và các mảng lông còn đọc được ở1×.

## Chân và pha chạy

- Chân giữ nguyên raster nguồn, chỉ đổi palette và resize bằng cùng phép biến đổi; không warp, xoay từng chân, thêm chi hoặc nối bằng nét mới.
- Pose0 có4dải chân riêng ở lát cắt kiểm. Các pose chạy có chân xa bị che/khuất theo artwork gốc; không khẳng định mỗi frame có4silhouette chân tách rời.
- Regression pin khe trống giữa chân của ba pha: pose1 co chân, pose2 vươn dài có khoảng trống thân–đất lớn, pose3 thu chân trước. Kiểm ba raster khác nhau và đúng thứ tự1→2→3; kiểm này không chứng minh footplant, tốc độ chạy hoặc cảm giác trong Unity.

## Pose → action

| Action | Raster/chuỗi | Trạng thái và giới hạn |
| --- | --- | --- |
| Idle |0|Pose đứng thật; giữ ảnh, chưa có raster thở mới.|
| Move |1,2,3|Ba pha chạy thật,100ms/sample; không dùng idle0 hoặc reaction4 để lấp cycle.|
| Attack A |1,1,0,0|Reuse như binding178 gốc; chưa có raster cắn/windup/release riêng.|
| Attack B |—|**Missing**, ô review ghi không có động tác riêng.|
| Hit |4 khi Idle/Move; flash current attack khi đang đánh|Pose mắt giật mình thật; giữ clock nền, presentation proposal, không thêm hitstun/damage.|
| Death |4 + pop/nảy/văng template|Reuse phản ứng, chưa có raster chết riêng; không mô phỏng physics/gameplay.|

## Review và combat

- Dùng `mob_study.canvases`, `panel`, `action_grid`; sheet theo đúng bố cục178gốc,4cột/hàng rồi pose4ở hàng2, không nhét5pose thành một format khác.
- Actions: sáu ô2cột ×3hàng, nửa sau mirror cả assembly; tổng96sample ×100ms = **9.6giây**. AttackB trống và Death thoát khung là có chủ ý. Move không thêm bước chân/bounce hoặc offset riêng làm sai pha chân.
- Combat dùng nguyên `mob_ranged.scene`, nhân vật mục tiêu **A1**, impact50 và g99 vàng + dư ảnh **scale3** như template178, có hai panel gần/xa và mirror nửa sau. Hover0, tắt lean xoay cả thân để giữ anatomy/điểm chân.
- Điểm phát tại miệng **pose1** ở sample release: tọa độPNG **(156,60)**, offset theo pivot **(56,-36)**, thay offsetNSO `(65,-57)`. Cộng root/release offset của template; thân vẫn hiện khi bắn.
- Khoảng cách gần trong **review** chỉnh140→110 để mõm mới chạm vùng người khi lao; không đổi tầm đánh gameplay, collider hoặc authority. Đánh xa giữ phong cách g99/impact hiện có, không tạo skill mới.
- Lấy đà/ra đòn/hồi thế dùng pose reuse + offset, không được tính là raster mới. Tổng combat80sample ×100ms = **8giây**. GIF dùng helper palette chung toàn timeline của53_hl; Hit flash là đổi màu có chủ ý, không phải nhảy palette.

## File và chạy lại

- PNG: `art/mods/178/sprites/178_hl_0.png` đến `178_hl_4.png`.
- Review: `art/mods/178/study/178-hl-frames.png`, `178-hl-actions.gif`, `178-hl-combat.gif`.
- Builder: `art-source/references/nso/tools/mob_178_hl.py`; regression: `test_mob_178_hl.py`.
- Metadata artwork riêng: `manifest.json` ở đây sở hữu source, scale/palette/root, action mapping, socket và output hashes. Manifeststudy chỉ thêm đăng ký `artwork_variants/178-hl`; selection/roster/31outputNSO giữ nguyên.
- Ba file chung sửa tối thiểu: manifeststudy, `mob_study.py`, `verify.py`. Giữ nguyên artwork/metadata/script của53_hl/131_hl/134_hl; không sửa `SOURCE.md` hoặc tài liệu thiết kế.

Từ root repository, cần Python3/Pillow và fontDejaVuSans:

```sh
PYTHONDONTWRITEBYTECODE=1 python3 art-source/references/nso/tools/mob_178_hl.py
PYTHONDONTWRITEBYTECODE=1 python3 art-source/references/nso/tools/mob_study.py --verify
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s art-source/references/nso/tools -p 'test_*.py'
PYTHONDONTWRITEBYTECODE=1 python3 art-source/references/nso/tools/verify.py
```

Lệnh đầu chỉ dựng178-hl và tự kiểm; thêm `--verify` để chỉ kiểm. Full study build cũng biết variant mới, recorder chỉ ghi mediaNSO được khai báo. Full verifier cần executable `aseprite` để round-trip các master cũ; Pillow đủ dựng bộ178-hl. Không commit/push tự động.

## Kết quả kiểm ngày 2026-11-11

- Python 3.12.3 / Pillow 10.2.0, nền repository revision `f519a6e`; giữ nguyên các bộ remake có sẵn trong working tree.
- Builder và verifier riêng pass. Rebuild lần hai: 5 PNG, 3 review và manifest có SHA-256 giống từng byte.
- `mob_study.py --verify`: pass cho 10 rigs/81 pose/31 media NSO và 4 bộ remake riêng với 12 media; không đổi selection/roster hoặc record output NSO.
- Unittest discovery: **98 tests pass**, gồm 8 regression mới về hash nguồn, chặn cắt đuôi, root/pha bay, khe chân, chuỗi chạy, socket/target, alpha/eye và recorder. Màu nền review không được tính là thân sói trong kiểm caster.
- Full `verify.py`: pass review/provenance/inventory **283 PNG**; dừng ở round-trip master cũ do thiếu executable `aseprite`. Không coi round-trip hoặc Unity import đã pass.
- Snapshot trước/sau: **782 PNG/GIF/Aseprite có sẵn giữ nguyên hash**, bao gồm 178NSO và ba bộ remake trước. Tất cả source/metadata/script của 53_hl/131_hl/134_hl giữ nguyên byte. Source download và bản lưu có SHA-256 giống nhau.
- Phạm vi task: 13 file mới cho 178_hl, chỉ 3 file chung thay đổi: manifest study, `mob_study.py`, `verify.py`. Mọi file art-source có sẵn khác giữ nguyên.
- Link checker: 659 local links, không thiếu file hoặc hỏng anchor; `git diff --check` pass.
- Đã xem PNG riêng ở 1×/2×, sheet5pose, frameMove và frameRelease gần/xa. Tự kiểm giải mã toàn bộ GIF, palette chung, alpha/padding/root, 3 pha chạy khác nhau, reaction4 không nằm trong locomotion/attack và thân caster hiện ở cả hai panel/hướng. Actions GIF96 frame/9600ms; combat GIF50 frame/8000ms, hold trùng được gộp mà không đổi timeline.
- Chưa kiểm footplant/tốc độ/cảm giác chạy, camera, AI hoặc combat thực tế trong Unity. Không commit/push.
