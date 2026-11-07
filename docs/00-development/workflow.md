<a id="workflow-phát-triển"></a>

# Quy trình phát triển

Quy trình chung để nhận việc, sửa, kiểm và bàn giao. [Kế hoạch triển khai](../04-production/roadmap.md) ghi thứ tự triển khai; [Playtest](../04-production/playtest-and-balance.md) ghi các ca nghiệm thu.

## Một task đủ để bắt đầu

Dùng brief ngắn sau, không cần tạo một file cho từng task nhỏ:

```text
Mục tiêu / hành vi người chơi:
Owner docs + section:
Đầu ra và phạm vi file/scene/asset:
Tiêu chí đạt / cách kiểm:
Người làm / người review:
Ràng buộc, phụ thuộc hoặc câu hỏi còn mở:
```

Task art thêm reference, asset ID, canvas/PPU và phạm vi pose; task PixelLab thêm trần credits/lượt và người duyệt. Task khó có thể có plan ngắn trong PR; không copy toàn bộ design vào brief. Hiện trạng, quyết định mới và kết quả đã kiểm phải phân biệt rõ.

Việc có thể bắt đầu ngay: [Inventory slice đầu](../04-production/roadmap.md#first-coding-slice), review G-B/boundaries, và brief mẫu player/mob/map theo [Art first probe](../03-art/art-and-visual-production.md#first-art-probe). Q11 còn OPEN không chặn các task độc lập này; không tự chốt nội dung Q11 để hoàn tất task khác.

## Branch và phối hợp

- Tạo nhánh ngắn từ base đã thống nhất, ví dụ `git switch -c codex/inventory-domain` hoặc `feat/player-art-sample`. Một task có một người chịu trách nhiệm đầu ra và người review rõ.
- Trước sửa xem `git status`, đọc owner và consumers. Giữ thay đổi chưa commit của người khác; không reset/clean/rebase hoặc ghi đè để làm workspace sạch.
- Đăng ký phạm vi scene/prefab/source art trước khi sửa. Một người ghi một scene tại một thời điểm; dùng prefab/asset riêng cho phần độc lập. Không resolve xung đột Unity YAML bằng chọn cả “ours/theirs” rồi bỏ kiểm refs.
- Khi nhánh base thay đổi, tích hợp theo workflow của team, kiểm lại phần conflict và ca bị ảnh hưởng. Không force-push lịch sử chung.
- Commit/push task đã được giao; mở PR có vấn đề/hành vi mới, docs impact và checks. Không tự merge thay người review hoặc push thẳng main.

## Vòng code

1. Từ brief tìm owner, callers, definitions và tests liên quan. Nêu giả định quan trọng trước sửa; hỏi nếu nghĩa sản phẩm mơ hồ.
2. Sửa nhỏ nhất giải quyết trọn hành vi. Tái dùng patterns hiện có, giữ trust-boundary validation và error handling. Không mở rộng sang hệ tiếp theo vì tiện.
3. Logic có nhánh/loop/parser/state transition cần một regression có ý nghĩa. Resolver/rules có thể kiểm bằng EditMode khi không cần scene; physics/lifecycle/integration cần PlayMode hoặc run phù hợp.
4. Import/compile rồi kiểm đúng mức ở bảng dưới. Review diff, sửa owner nếu contract đổi và bàn giao ngắn.

AI dùng cùng brief và tiêu chí như người làm tay. AI tạo bản sửa, người phụ trách review diff và output thật; không coi lời kể của agent là evidence. Một agent mặc định; khi có yêu cầu delegation phải tách scope file, tránh nhiều bên sửa scene/chạy cùng integration check.

## Vòng art, map và dữ liệu

- **Art:** brief/reference → generation hoặc vẽ → sửa source → preview → export PNG → Unity import → QA ở scale thật → reviewer chọn. [Pipeline](tooling-and-assets.md#duong-di-asset) giữ đường dẫn/source/provenance.
- **Animation nhân vật/quái:** kiểm loop/pivot/two-facing trong editor vẽ trước; socket, phối trang bị, VFX và timing phải xem lại trong Unity. Khi chưa có runtime chỉ ghi mức preview/import đã kiểm, chưa gọi pass animation gameplay.
- **Map:** blockout và semantic layers/markers → validate collider/tuyến đi → thêm art/decor → kiểm geometry/readability → same-source Dedicated ở G-N. Unity Tile Palette là authoring chính; không tạo map thứ hai cho server.
- **Balance/data:** owner design chốt nghĩa; definitions giữ stable IDs/revision. Spreadsheet có thể tính/thử số, không trở thành nguồn gameplay thứ hai. Đổi balance cần ghi profile và evidence tại Playtest.

<a id="kiem-chung"></a>

## Kiểm chứng

| Thay đổi | Mức kiểm tối thiểu |
| --- | --- |
| Docs/link/copy | Link checker, diff; không viết test cho câu chữ |
| Script setup/validator/hooks | Regression tooling và chạy CLI thật với trường hợp thành công/thất bại liên quan |
| C#/definitions | Compile, targeted EditMode/rules test; PlayMode nếu phụ thuộc Unity lifecycle |
| Sprite/prefab/scene/map | `.meta`/GUID check, Unity import/Console, preview hoặc PlayMode đúng ca acceptance |
| Authority/network/persistence | Integration theo G-N/G-D, standalone ≥2 clients khi gate yêu cầu; mock/RAM không thay DB thật |
| Hiệu năng | Profiler/build trên máy đích và tình huống đại diện; không công bố FPS từ Editor |

Kiểm nền repo từ root:

```sh
python tools/check_doc_links.py
python -m unittest discover -s tools/tests -v
python .agents/skills/unity-csharp-scripting/scripts/check_unity_project.py apps/client-unity
git diff --check
```

Pre-commit kiểm nội dung staged; CI kiểm tracked blobs bằng `python .githooks/check_staged_files.py --all` cùng các kiểm nền. Checker Unity cảnh báo package refs chưa resolve ở clone sạch khi chưa restore/import; CI không được diễn giải cảnh báo đó thành Unity runtime pass.

Với Editor đã đóng, có thể kiểm import/compile bằng batch mode; thay đường dẫn Editor theo máy:

```sh
"/path/to/Unity" -batchmode -nographics -quit -projectPath "$PWD/apps/client-unity" -logFile "$PWD/artifacts/unity-import.log"
```

Windows PowerShell dùng `& "C:\path\Unity.exe"` và đường dẫn tuyệt đối tương ứng. Tạo `artifacts/` trước. Không mở batch cùng project đang mở; dùng process/instance hiện có qua tool hỗ trợ hoặc đợi người giữ Editor đóng an toàn. Exit 0/import sạch chỉ chứng minh nền compile được. Scene template chưa có gameplay tests nên không báo “gameplay tests pass”.

Khi có test assemblies, chạy Unity Test Runner EditMode/PlayMode theo phạm vi; giữ kết quả XML/log ngoài Git. Chỉ chạy lại check sau đổi liên quan hoặc failure; cuối lượt gom một lần thay vì full suite sau mỗi edit.

## Bàn giao và PR

```text
Đã đổi: vấn đề và hành vi/đầu ra mới.
Đã kiểm: lệnh hoặc ca, revision/môi trường, kết quả.
Chưa kiểm / blocker: ghi đúng giới hạn.
Tiếp theo: một bước cụ thể hoặc điểm cần người review quyết.
```

Task ngắn giữ phần này trong PR; task dài cập nhật một checkpoint gọn về trạng thái mới nhất trong PR/plan đang dùng. Không tích lũy transcript, logs dài hoặc nhiều nhật ký trùng roadmap. Evidence để nghiệm thu giữ revision, cấu hình và ca tương ứng. Bỏ evidence không còn đúng khỏi tài liệu hiện hành. Không yêu cầu docs edit cho refactor nội bộ không đổi contract.
