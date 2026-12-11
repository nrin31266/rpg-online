# Map07 — checkpoint Cổ Ấn Cấm Địa

**GAMEPLAY_APPROVED — người dùng trực tiếp nghiệm thu và phê duyệt ngày2026-12-11.** Cho phép commit/push riêng Map07 lên `origin/Son-world-maps`, giữ main/Son-world-mobs. Không redesign/polish hoặc đổi gameplay đã duyệt. Map08 chỉ bắt đầu sau CI Ubuntu/Windows của checkpoint này PASS.

## Nội dung chốt

`co-an-cam-dia-approved-v2` chính xác Height V2:18144×4032px,PPU96,189×42u,40module/70placement,37surface IDs; ba tuyến thấp/giữa/cao, hai vùng ba tầng, bốn overlap, hai cầu.35 standing colliders sau alias/coplanar merge, thêm2boundary và camera trigger thành38 collider map root. Native production parity0pixel/RGBA35523b8fc56200ad3b148d1bb1f9e508607839c7021e3dddb64aeb24bea9e97c.

23actor thật giữ identity/definitions/animation/scale/gameplay:22guard218Lv20 +Boss141Lv20. Giữ local Boss AI/telegraph/damage/death/loot/60s demo respawn; không tuyên bố online World Boss hoàn tất. Q11/Q12/gate/anchor/portal policy giữ nguyên; chỉ spatial binding và forward arrival Map06→07 cần thiết. Xem [gameplay](MAP07_GAMEPLAY.md), [approval](../../art/maps/co-an-cam-dia-approved-v2/approval.json), [verification](exports/co-an-cam-dia-approved-v2/verification.json).

## Tái sử dụng Full đã PASS

Full PlayMode161/161 PASS,0fail/skip,3578.739s, job9d5ad04e85164ed99a4a7bfd2ce1d8f6; đủ134 baseline Map06, kiểm từng tên và kết quả. Python89/89, source21/21, EditMode9/9, rebuild9/9 và native parity0pixel. Không BASELINE-UI-001 hoặc assertion yếu để ép PASS.

Đầu checkpoint hash tám artifact trọng yếu khớp verification, scene byte-exact với bản đã Full PASS. Toàn bộ C#/scene/Unity asset và source physics/artwork giữ hash đầu checkpoint. Checkpoint chỉ thay approval/runtime metadata, Python exporter đọc trạng thái approval, locks/hashes và documentation; commands/assets/pixel/geometry/spatial values không đổi. Không chạy lại161 ca chỉ để tạo commit; chạy lại Python/metadata, canonical verify và repository checks trên staged snapshot độc lập.

Q12 definition thực tế requiredLevel17,prerequisiteQ11. Lv19/Q12active hợp lệ về điều kiện; level/gear và Q11Completed được thiết lập bằng DEV runtime để review. Không chứng minh hành trình từLv1. Không đổi requirement; thoát Play không save, default scene không mang fixture.

## Source, history và staging

Giữ approved-v1 và toàn lịch sử Height V1/V2 đã khóa. Preview V1/V2 được giữ vì approval history/dependency locks và15 ca review trong Full161 cần chúng, không import chúng làm production source.90 texture PNG/meta ứng viên đều được tham chiếu bởi bốn scene candidate (CombatArena + ba review scenes); không stage texture orphan, cache hoặc raw capture từ `/tmp`. Canonical approved-v2 có source riêng và rebuild không cần preview/cache. Hai mươi module retained được khóa như native inputs; PNG canonical copy giữ source ownership, Unity import theo content hash dùng lại output.

Kiểm rõ từng candidate: source/builders/tests/metadata; approved package; graph/physics/spatial; evidence ngắn cần nghiệm thu. Raw XML/log/render strips/snapshot repo/compat Python/Unity cache/credential không vào Git. Exact-path allowlist hiện hành chỉ các review scene/layout cần thiết; không sửa validator/threshold/workflow/LFS policy.

Năm SDF và packages-lock.json dirty giữ byte/hash đầu checkpoint, không stage hoặc restore. Kiểm staged index và dependency-only checkout đủ LFS payload, không dựa untracked local files. Map01–06/Map08/Sandbox và shared runtime/camera/input/motor giữ nguyên; only Map07 status metadata đổi. Clean scene được kiểm trước mọi Editor write.

## Repository gate và push

Môi trường macOS ARM64/M1 Pro, Unity6000.5.9f1,MCP10.0.0; Python3.12.3/Pillow10.2.0+Raqm qua wrapper có sẵn. Git SSH giữ nguyên. `gh auth status`:VanSonNek/keyring; repository nrin31266/rpg-online WRITE. Sandbox DNS lỗi ở lần kiểm đầu, truy cập qua quyền mạng đã xác minh thành công; không đổi credential hoặc protocol.

Checks: canonical/promotion verify, source locks, Python metadata regression, GUID/meta, documentation links, tooling regression, LFS fsck, `check_staged_files.py --all`, staged diff/check và file-size policy. Kiểm staged snapshot độc lập trước commit.

Commit message: `feat(world): integrate Co An Cam Dia with multi-level terrain and world boss bindings`. Sau push xác minh đúng SHA qua gh Actions matrix Ubuntu/Windows; local/remote HEAD bằng nhau,ahead/behind0/0,LFS đầy đủ,main và Son-world-mobs giữ SHA. CI chỉ được coi PASS sau quan sát run của commit, không suy từ checks local. SHA/CI thực tế được ghi trong báo cáo tổng kiểm kê tám map sau khi gate này hoàn tất. Không force push hoặc merge.


Kiểm chứng checkpoint mới: PythonMap07 23/23PASS3,781s; staged snapshot23/23PASS3,812s; canonical build --verify PASS trong cả working tree và snapshot staged. GUID/meta checkout imported3635file0error/0warning; snapshot chưa import0error với package-reference warnings dự kiến. Links766 hợp lệ ở cả hai. Tooling7/7PASS0,696s; index guard --all và staged whitespace/LFSfsck PASS. Chính xác457file được stage;5SDF/lockfile không stage và giữ hash đầu lượt. Toàn bộ Unity C#/scene/assets khớp đầu checkpoint; graph/physics ngoài status/locks khớp exact bản Full161.90texture PNG/meta đều có scene reference; không stage orphan.
