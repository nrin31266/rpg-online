# Mảnh ảnh NSO đã chọn — dùng không cần research

- `fragments/`: **245 PNG** đầu/thân/chân/vũ khí/tên/VFX đã dùng trong bộ mẫu; tên file là image ID, không phải skill ID. Giữ ảnh mức 3, không ghép nền và không crop lại pivot.
- `mobs/`: **22 PNG**: 10 đã dùng trong pack bốn quái +12 bổ sung cho [khảo sát đủ roster](../mobs/study/README.md). Đủ image slots của 0/53/178/131/134, thêm atlas 141/203/204/218/222; slot `0_1` trỏ lại `0_0` vì cùng hình, không giữ file trùng. Tên `<mob-id>_<image-index>.png`; boss một ảnh là atlas nhiều pose, không phải một animation frame. Không copy trùng ảnh đã có.

[Manifest](../manifest.json) sở hữu mapping và dữ liệu để ghép:

| Cần tìm | Trường dữ liệu |
| --- | --- |
| PNG theo ID, kích thước, SHA256, nguồn gốc | `assets.fragments`, `assets.mobs` |
| Head/Upper/Lower/Weapon theo part và pose | `base_outfits`, `outfits` (gốc:1/0, A1:7/8, A7:197/198 và sáu phối chéo), `parts`, `poses`; sheet tiện đọc ở [bảng pose/layers riêng từng bộ](../README.md#nhân-vật) |
| Pose và channel VFX theo chiêu Stand/Fly | `actions.<paint-id>.stand/fly`; `tag`/`preview` dẫn đến tên mẫu |
| Chuỗi ảnh và sample offset VFX | `effects.<effect-id>`; `id` tra trong `assets.fragments` |
| Ảnh tên, hướng/transform và timing | `arrows`, `actions.*.projectile_samples`; thuật toán trong [builder](../tools/build.py) |
| Nhịp quái | `mob_selection.*.review_cycle`; bottom-center, không Hit/Death giả |

[Manifest mob study](../mobs/study/manifest.json) sở hữu mapping/hash/size/nguồn cho **12 PNG bổ sung**, `selection` giữ region atlas, pose ghép, chuỗi source/review; 10 PNG cũ vẫn thuộc manifest pack. Toàn bộ file nằm chung `assets/mobs/`. Sheet đủ frame/GIF sáu ô động tác ở `mobs/study/`, dựng bằng `tools/mob_study.py`, không cần research. Cleanup viền atlas chỉ áp crop review có hash/mask trong manifest; PNG gốc giữ nguyên. Bảng gap phân biệt frame phản ứng/chết với move, state reuse và phần chưa vẽ; không lấy tên file làm state.

Bộ trắng gốc được giữ nguyên; A1/A7 được thêm, không thay hay xóa đồ gốc. `outfit_review` ghi phân công chiêu và ngoại lệ: bộ gốc giữ ảnh lộn8–11; bộ bổ sung/phối chéo giữ dáng nhảy7 vì Head nguồn gộp cả thân mặc đồ gốc. Sáu phối dùng chung PNG đã có, không tạo thêm bản ảnh mảnh trùng.

Các offset trong `poses`/`parts`/`effects`/entry skill là đơn vị logic, nhân **3 một lần** như builder; tọa độ preview và PNG đã ở mức 3. Không nhân toàn bộ manifest×3. Body part đặt top-left; source VFX đặt center; mob/impact neo bottom-center. Per-frame draws trong master đã giữ lớp; xem [quy tắc ghép và review overrides](../SOURCE.md).

Bảy fragment 222/247/248/250/301/878/1038 đã bake bản sửa alpha từ nguồn mức 1 khớp Big atlas, nearest×3; không cần JAR để dùng/dựng lại. `alpha_exceptions` và hash nguồn giữ bằng chứng, không cần chép ảnh lỗi hoặc atlas gốc vào pack.

Artwork gốc thuộc NSO, quyền phân phối chưa xác minh. Đây là nguồn mượn/tham khảo cho đồ án theo [demo policy](../../../../docs/00-development/tooling-and-assets.md#demo-art-policy), không tự nhận là art Huyền Lộ. Dữ liệu chỉ phục vụ presentation; không nhập SQL/JAR/custom skills hoặc dùng timing/offset này làm luật combat.

Clone Git kèm LFS có đủ các PNG, metadata và master. Rebuild ở root repo bằng `python art-source/references/nso/tools/build.py`; kiểm bằng `python art-source/references/nso/tools/verify.py`. Không cần `research/`; vẫn cần Python/Pillow, font DejaVu Sans theo builder và Aseprite CLI.

`ranged/`: chỉ giữ **g99.png native1**, bốn frame14×14; đầu vàng dùng frame0, dư ảnh ở vị trí cũ dùng1→2→3. Scale nearest×2/×3 tùy con, không đầu trắng g132. [Study manifest](../mobs/study/manifest.json) sở hữu `ranged_assets`/`combat_probes.bindings`; `source_ranged_mapping` giữ nguồn trace. Chín combat GIF reuse body/impact50 đã có, không giữ ảnh trùng. Kho tổng268 PNG chọn lọc, dựng không cần research. Đây là borrowed-demo như các ảnh khác; xem [bộ combat và trace](../mobs/study/README.md#ranged-mapping).
