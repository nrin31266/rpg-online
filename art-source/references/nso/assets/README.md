# Mảnh ảnh NSO đã chọn — dùng không cần research

- `fragments/`: **191 PNG** đầu/thân/chân/vũ khí/tên/VFX đã dùng trong bộ mẫu; tên file là image ID, không phải skill ID. Giữ ảnh mức 3, không ghép nền và không crop lại pivot.
- `mobs/`: **10 PNG** thực dùng của Bù nhìn 0, Nấm độc 53, Sói xanh 178, Huyền nhãn phong 134; tên `<mob-id>_<frame-index>.png`. Chỉ là frame nguồn, không tự gọi từng ảnh là Hit/Death.

[Manifest](../manifest.json) sở hữu mapping và dữ liệu để ghép:

| Cần tìm | Trường dữ liệu |
| --- | --- |
| PNG theo ID, kích thước, SHA256, nguồn gốc | `assets.fragments`, `assets.mobs` |
| Head/Upper/Lower/Weapon theo part và pose | `parts`, `poses`; sheet tiện đọc ở [poses](../character/poses.png)/[layers](../character/layers.png) |
| Pose và channel VFX theo chiêu Stand/Fly | `actions.<paint-id>.stand/fly`; `tag`/`preview` dẫn đến tên mẫu |
| Chuỗi ảnh và sample offset VFX | `effects.<effect-id>`; `id` tra trong `assets.fragments` |
| Ảnh tên, hướng/transform và timing | `arrows`, `actions.*.projectile_samples`; thuật toán trong [builder](../tools/build.py) |
| Nhịp quái | `mob_selection.*.review_cycle`; bottom-center, không Hit/Death giả |

Các offset trong `poses`/`parts`/`effects`/entry skill là đơn vị logic, nhân **3 một lần** như builder; tọa độ preview và PNG đã ở mức 3. Không nhân toàn bộ manifest×3. Body part đặt top-left; source VFX đặt center; mob/impact neo bottom-center. Per-frame draws trong master đã giữ lớp; xem [quy tắc ghép và review overrides](../SOURCE.md).

Bảy fragment 222/247/248/250/301/878/1038 đã bake bản sửa alpha từ nguồn mức 1 khớp Big atlas, nearest×3; không cần JAR để dùng/dựng lại. `alpha_exceptions` và hash nguồn giữ bằng chứng, không cần chép ảnh lỗi hoặc atlas gốc vào pack.

Artwork gốc thuộc NSO, quyền phân phối chưa xác minh. Đây là nguồn mượn/tham khảo cho đồ án theo [demo policy](../../../../docs/00-development/tooling-and-assets.md#demo-art-policy), không tự nhận là art Huyền Lộ. Dữ liệu chỉ phục vụ presentation; không nhập SQL/JAR/custom skills hoặc dùng timing/offset này làm luật combat.

Clone Git kèm LFS có đủ các PNG, metadata và master. Rebuild ở root repo bằng `python art-source/references/nso/tools/build.py`; kiểm bằng `python art-source/references/nso/tools/verify.py`. Không cần `research/`; vẫn cần Python/Pillow, font DejaVu Sans theo builder và Aseprite CLI.
