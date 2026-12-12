# Rà soát phạm vi nhánh Son-world-maps

Rà soát chỉ đọc ngày 2026-12-11 để trưởng nhóm review trước khi hợp nhất. Main được đọc trực tiếp từ remote bằng fetch refspec không cập nhật branch refs; không checkout/pull/merge/rebase main.

Main hiện hành và merge-base đều là `caf10fed54490d912fbe035853a4f5329a7c48b3`. HEAD trước checkpoint cuối là `31792f9c64c583f82c8bf872fad0cb34b75717ec`, có12commit sau base; checkpoint Map08 thêm1, thành13. Main có0commit riêng so với merge-base, là ancestor của nhánh. Không thực hiện merge thử; không bảo đảm nhánh khác hoặc main tương lai không conflict.

[Số liệu phạm vi](exports/luan-vo-dai/branch-review.json) được lấy từ staged tree so với merge-base, không chứa SHA tự tham chiếu của chính checkpoint. [Danh sách đường dẫn](exports/luan-vo-dai/branch-files.txt) liệt kê toàn bộ phạm vi sau checkpoint; đây là file list phục vụ review, không phải logs/caches. Các nhóm thống kê có thể giao nhau: một C# test cũng thuộc scripts; không cộng các nhóm để suy tổng. LFS thống kê unique object và payload bytes của các file thay đổi trong tree hiện hành, không phải dung lượng toàn lịch sử hoặc số object cần upload.

| Phạm vi sau checkpoint | Số lượng |
| --- | ---: |
| Commit sau merge-base | 13 |
| Đường dẫn thay đổi | 3392 |
| Artwork sources/packages | 865 |
| Generated Unity environment paths | 1458 |
| Unity scenes | 16 |
| C# scripts | 77 |
| Test paths, gồm meta | 110 |
| Markdown | 64 |
| Unique LFS objects / payload bytes | 985 / 135225773 |

Riêng checkpoint Map08 và bàn giao có139file, gồm130file mới và9file tracked thay đổi; không stage font/lockfile. Hầu hết texture Map08 có payload đã tồn tại ở source/package, nên số đường dẫn PNG mới không bằng số LFS object mới.

## Những phần shared cần xem kỹ

- `CombatArena.unity`: thay tám root environment/geometry/spatial giữ actor/gameplay, cùng root Sandbox hiện hành. Review scene bằng Editor và source selection; không chọn toàn bộ scene từ một branch nếu làm mất actor của branch khác.
- Shared authoring/builders và selection consumers/tests: pipeline module mới, per-zone source selection, geometry/collider/spatial generation, các assertion từ NSO mock sang approved layout. Review hướng dữ liệu và GUID/meta khi nhánh gameplay cũng đổi authoring.
- `BambooProbeCamera.cs`: thay đổi shared camera đã được nghiệm thu ở Map01 (horizontal dead-zone/damping/look-ahead/direction confirmation); phải đối chiếu nếu branch khác sửa camera. Map08 không sửa camera/motor.
- `MapArtworkWaterSequence.cs`, `MapNpcSpatialReview.cs`, `MapPhysicsReviewRig.cs`: các runtime presentation/review additions của toàn nhánh. Phân biệt chúng với simulation authority; không có combat engine hoặc durable persistence mới từ nhiệm vụ map.
- Scene review, test assemblies, art-source/packages và generated textures: các review scene/Height source lịch sử là dependency của kiểm thử hoặc approval, không phải production zone thêm. Giữ GUID và locks khi review; chưa xóa/thu gọn lịch sử.

Danh sách chính xác scripts/scenes/docs lấy bằng `git diff --name-status caf10fed54490d912fbe035853a4f5329a7c48b3..Son-world-maps`; xem lịch sử bằng `git log --oneline caf10fed54490d912fbe035853a4f5329a7c48b3..Son-world-maps`. Danh sách này bao trùm các checkpoint trước, không chỉ diff Map08. Năm font SDF dirty và packages-lock.json của máy kiểm không được tính vào checkpoint tree; chúng giữ nguyên bytes và nằm ngoài commit.

## Đề nghị review

Trưởng nhóm nhận nhánh sạch có LFS, xem inventory và evidence, review shared scene/authoring/camera với người phụ trách gameplay, đối chiếu các nhánh khác rồi quyết định quy trình hợp nhất. Các điểm có thể conflict là CombatArena, shared authoring, selection/test consumers, camera và asset GUID nếu cùng chỉnh. Chưa quan sát divergence main nên không bịa danh sách conflict thực tế. Sau hợp nhất thật, import/compile, repository checks và regression phù hợp với phần kết hợp mới; Full nếu phạm vi hợp nhất yêu cầu. Không merge hoặc rebase trong lượt bàn giao này.

[HANDOVER](HANDOVER.md) ghi ranh giới PvP/networking/Boss/art thiếu. Toàn bộ game chưa hoàn thành chỉ vì8/8map được nghiệm thu. Main và Son-world-mobs phải giữ remote SHA trước/sau push checkpoint; kết quả đối chiếu cuối được báo sau push.
