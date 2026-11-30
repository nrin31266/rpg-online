**Hiện hành 2026-11-15:** thông số bên dưới giữ nguồn/pose nền gốc; owner bổ sung `hit_override` cho [biểu cảm mới đã chọn](../../../mobs/hit-reactions/source.md), hạ pixel3, Hit/Die chung PNG cuối. [Owner/preview](../../../../art/mods/131/README.md).

# Trúc Giáp Thú 131-hl — nguồn và cách dựng

**Lưu trữ hiện hành — 2026-11-12:** artwork chỉ còn bản chính ở `art/mods/131/sprites/`, `study/`, `source/`. Metadata và ghi chép tại thư mục này được giữ để bảo toàn provenance/cấu hình. Bản ảnh trùng cũ đã được đối chiếu SHA-256 trước khi xóa. Script remake đọc/ghi vị trí mới; script và manifest NSO gốc không thay đổi trong đợt dọn này. Các kết quả build phía dưới là lịch sử kiểm ở thời điểm tạo artwork.

**Draft, chờ chủ dự án duyệt; chưa import Unity.** Cùng pipeline review với Nấm Yêu `53_hl`; không thay roster hoặc artwork NSO gốc.

## Provenance

- Chủ dự án cung cấp sheet AI remake tham khảo mob NSO 131 ngày 2026-11-11: “Ảnh ChatGPT 22_27_17 11 thg 11, 2026.png”. Công cụ/model/job sinh ảnh cụ thể chưa xác minh; không nhận là NSO nguyên bản hoặc tranh hoàn toàn vẽ tay.
- `art/mods/131/source/source.png` là bản sao nguyên byte, **2048 × 682, RGBA**. SHA-256 nguồn nằm trong `manifest.json` bên cạnh tài liệu này. Codex hậu kỳ bằng Python/Pillow, không dùng AI generation/PixelLab.
- Reviewer: chủ dự án, chưa duyệt. Nơi dùng hiện tại: ba PNG và các review riêng, chưa gắn MobDefinition/scene/prefab.
- NSO reference và các artwork dùng lại cho nhân vật mục tiêu, g99, impact có quyền bên thứ ba chưa xác minh; giữ trạng thái nghiên cứu/`borrowed-demo`. Không đổi quyền nguồn khi ghép preview.

## Tách pose và chuẩn hóa

- Ba vùng nguồn từ trái sang phải: `(0,0,683,682)`, `(683,0,1366,682)`, `(1366,0,2048,682)`. Alpha ≥128, giữ thành phần liên thông chính bằng đúng helper đã dùng ở `53_hl`; bỏ alpha mờ/rác ngoài hình. Không blur, erosion hoặc anti-alias.
- Crop chung trong tọa độ mỗi vùng: `(38,129,634,566)`. Crop này bao đủ ba pose; kiểm assert sẽ chặn nếu cắt sừng/đuôi/thân. Cả ba dùng **cùng một phép biến đổi**, không trim/căn lại riêng từng pose.
- Scale chung **0.19151725234682407**, lấy căn bậc hai tỷ lệ tổng số pixel hữu hình của ba PNG 131 gốc / ba hình đã làm sạch. Cách này giữ khối lượng hình tương đương mẫu cũ mà không bóp ngắn đuôi.
- Resize crop chung bằng nearest-neighbor thành **114 × 84**, sai lệch tỷ lệ do làm tròn khoảng **0.49%**. Canvas chung **132 × 96**, pivot **(0.5,0)**, chân kết thúc ở Y93 (hàng cuối có hình Y92), đệm đáy3px. Đây là kích thước raster density3; **không nhân3 thêm lần nữa**.
- Root nguồn chung `(324,566)`, X lấy từ phần đỡ ở pose đứng. Cùng tọa độ đặt PNG `(11,9)`, root chung `(66,93)`. Pose bước chỉ thay hình bàn chân; không lấy chân trước đang bước làm pivot mới.
- Hình hữu hình lần lượt **110 × 84, 114 × 82, 113 × 82**; bản cũ là95 ×88,90 ×88,96 ×88. Bản mới rộng hơn vì đuôi/thân ngang, diện tích alpha vẫn trong ±10% bản cũ. Không kéo giãn để ép hai thiết kế về cùng tỷ lệ ngang/dọc.
- Palette chung32màu trong metadata: giáp xanh trúc, sọc bạc hà, bụng/chân kem, mắt hổ phách và miệng đỏ. Không dithering; alpha0/255, RGB pixel trong suốt bằng0. Sau thu nhỏ có mất gradient nhỏ trong ảnh lớn; mắt, miệng, gai, sọc giáp và đuôi vẫn đọc được ở1×. Không tự thêm chi hoặc pose.

## Pose → action

| Action | Pose/chuỗi | Trạng thái |
| --- | --- | --- |
| Idle |0|Pose đứng thật trong sheet; giữ ảnh, không có raster thở mới.|
| Move |1,1,0,0|Hai pose bước/đứng thật, hold/reuse; không có in-between mới.|
| Attack A |0|Reuse như mapping131 gốc; thiếu raster windup/release riêng.|
| Attack B |—|**Missing**, ô review ghi không có động tác riêng.|
| Hit |2 khi Idle/Move; flash current attack khi đang đánh|Pose phản ứng thật, presentation proposal; không reset clock/damage/stun.|
| Death |2 + bật/nảy/văng template|Reuse phản ứng; chưa có raster chết riêng, quỹ đạo chỉ presentation.|

## Review và combat

- Dùng nguyên `mob_study.canvases`, `panel`, `action_grid`; cùng sáu ô, nhãn và nửa đầu hướng gốc/nửa sau lật như53_hl. Actions:96 sample ×100ms = **9.6giây**; GIF có thể gộp hold giống nhau. Attack B trống và Death ra khỏi khung là có chủ ý.
- Combat dùng nguyên `mob_ranged.scene`, binding131 kiểu projectile và khoảng cách gần110, scale g99 bằng2, nhân vật mục tiêu **A7** như131 gốc. Impact50 và đường bay/g99 vàng + dư ảnh dùng lại template. Không thay logic gameplay.
- Socket nguồn mới ở mõm pose0, tọa độ PNG **(119,44)**, offset theo pivot **(53,-52)**; khác offsetNSO `(44,-42)`. Cộng root/release offset của template khi phát; thân vẫn hiện. Hai hướng mirror cả assembly và socket cùng nhau. Tắt lean xoay toàn sprite, giữ chân/giáp đúng hình.
- Lấy đà, ra đòn và hồi thế trong combat là **reuse + offset**, không được tính là các raster đánh mới. Combat:80 sample ×100ms = **8giây**. Hai GIF dùng chung helper `save_gif` của53_hl, cùng palette GIF cho mọi frame; Hit flash là thay màu có chủ ý.

## File và chạy lại

- PNG: `art/mods/131/sprites/131_hl_0.png` đến `131_hl_2.png`.
- Review: `art/mods/131/study/131-hl-frames.png`, `131-hl-actions.gif`, `131-hl-combat.gif`.
- Builder: `art-source/references/nso/tools/mob_131_hl.py`; regression: `test_mob_131_hl.py`.
- Metadata artwork: `manifest.json` ở đây sở hữu source, palette, normalization, actions, socket và output hashes. Manifest study chỉ thêm `artwork_variants/131-hl`; không sửa selection/roster/asset nguồnNSO hoặc metadata53-hl.
- Các file chung sửa tối thiểu: `mob_study.py` gọi build/verify variant mới, `verify.py` thêm ba PNG vào inventory từ metadata riêng. Giữ31outputNSO, nhận thêm hai bộ remake với6review riêng. Không sửa `SOURCE.md`, tài liệu thiết kế, builder53-hl hoặc artwork cũ.

Từ root repository, cần Python3/Pillow và font DejaVuSans:

```sh
PYTHONDONTWRITEBYTECODE=1 python3 art-source/references/nso/tools/mob_131_hl.py
PYTHONDONTWRITEBYTECODE=1 python3 art-source/references/nso/tools/mob_study.py --verify
PYTHONDONTWRITEBYTECODE=1 python3 -m unittest discover -s art-source/references/nso/tools -p 'test_*.py'
PYTHONDONTWRITEBYTECODE=1 python3 art-source/references/nso/tools/verify.py
```

Lệnh đầu dựng lại riêng131-hl và tự kiểm. Có thể thêm `--verify` để chỉ kiểm. Build study đầy đủ cũng biết variant mới; recorder không nhập nhầm remake vào provenanceNSO. Không commit/push tự động. Full verifier còn cần executable `aseprite` để round-trip các master cũ; đây không phải dependency để dựng bộ131-hl bằng Pillow.

## Kết quả kiểm ngày 2026-11-11

- Python3.12.3 / Pillow10.2.0, nền repository revision `f519a6e`; giữ nguyên công việc53_hl đã có trong working tree.
- Builder131_hl và verifier riêng pass; rebuild lần hai cho3PNG,3review và manifest có SHA-256 giống từng byte.
- `mob_study.py --verify`: pass10rigs/81pose/31reviewNSO + hai bộ remake riêng (6review). Không thay selection/roster hoặc record outputNSO.
- Unittest discovery: **82tests pass**, gồm6regression131_hl về neo bước chân, mắt/miệng, chặn crop cắt sừng/đuôi, hash nguồn, recorder và scale/binding.
- Full `verify.py`: pass review/provenance/inventory **274PNG**; dừng ở vòng round-trip master cũ vì thiếu executable `aseprite`. Không báo round-trip hoặc Unity import đã pass.
- Đối chiếu snapshot trước/sau: **767PNG/GIF/Aseprite có sẵn giữ nguyên hash**, bao gồm bộ53_hl và131gốc. Mọi file53_hl (kể cả metadata/script/source) giữ nguyên byte. Chỉ3file chung thay đổi trong task131_hl: manifeststudy, `mob_study.py`, `verify.py`.
- `check_doc_links.py`:659local links,0missing files/0broken anchors; `git diff --check` pass. Source đính kèm và bản lưu có hash giống nhau.
- Đã xem ảnh chuẩn1×/3×, sheet, frameHit và frameRelease combat. Tự kiểm giải mã toàn bộ GIF, kiểm màu bảng chung, mắt hổ phách, thân caster còn hiện ở cả hai panel/hướng, alpha/padding/neo. ActionsGIF84frame mã hóa,9600ms; combatGIF50frame mã hóa,8000ms. Hold trùng được gộp frame, không thay timeline.
- Đây là review presentation; chưa kiểm movement/camera/combat thực tế trong Unity.
