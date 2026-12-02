# Nguồn dùng chung — bốn bộ nhân vật

`source/` chỉ giữ đầu vào và công cụ dùng chung. Mỗi `player/<set>/source/alignment.json` sở hữu crop/neo/correction của bộ đó; atlas và demo nằm ngay trong `<set>/`, không lẫn vào nguồn.

- [originals/outfits](originals/outfits): bốn sheet giao gốc, nguyên byte để truy nguồn; chứa hai Idle cũ chỉ vì là bản giao gốc, không dùng các ô đó khi export.
- [originals/idles-v5](originals/idles-v5): đúng bốn strip Idle được duyệt, thay cả hai ô Idle cũ. Combined sheet, preview GIF, brief và notes trùng đã dọn.
- [selected/outfits](selected/outfits/README.md): bốn master dùng tiếp, ghép thân giao gốc + hai Idle v5; Xích Diệm thay P02–P06, Kim Long thay P06 từ [hai ảnh giao bổ sung](originals/run-patches). Crop/scale/cổ đích ở [run-patches.json](run-patches.json); hash trong [provenance.json](provenance.json).
- [build.py](build.py), [animation.py](animation.py), [build_armors.py](build_armors.py), [tests](tests): compositor và kiểm chứng dùng chung. [Nguồn/quyền](source.md); [sửa khe tay vũ khí NSO](weapon-repairs/README.md).
- [Nguồn đầu](../../head-references/README.md) giữ native để export ổn định; [đầu hiện hành](../head-anchors.json) giữ chín PNG dùng tiếp.

Chốt dùng vũ khí NSO; gói vũ khí mới bị loại đã xóa khỏi dự án, chỉ giữ hash ZIP trong provenance. Fixture tám Idle palette cũ đã bỏ; atlas từng bộ và [overview Idle](../comparison/four-outfits-idle.gif) là output hiện hành. `__pycache__` và chẩn đoán trong `artifacts/` không là tài nguyên chốt.

```sh
python -B art/characters/player/source/build.py
python -B art/characters/player/source/build_armors.py
python -B -m unittest discover -s art/characters/player/source/tests -v
python -m unittest discover -s art-source/references/nso/tools -p test_build.py -v
```

Scale xuất master114/229 chung cho cả bộ; ảnh chạy giao bổ sung chuẩn về ô229 theo `run-patches.json` trước khi xuất. alpha0/255, viền trong1 px, palette≤256 màu mỗi bộ gồm nguyên93 màu đầu. Các bộ giáp chỉ lấy màu từ thân của chính bộ đó; dành tối đa8 màu cho ngọc/mắt xanh nhỏ để màu vàng không nuốt mất. GIF cũng giữ nhóm màu này từ frame đầy đủ trước khi thu mẫu palette. Không đổi anatomy hoặc sinh AI.

Quy tắc Idle H01/H04 từ2026-11-11: hạ đầu2 px đồng đều cả bốn bộ để kín dưới cằm; cùng đầu có cùng XY/chiều cao. Thân/chân gốc không thay đổi; P01 vẫn theo cổ+1Y. [Võ Phục](../vo-phuc/README.md) giữ công thức ghép chi tiết. Đây là kiểm local, chưa import Unity.

**Căn chạy — 2026-11-11:** đo đế/cổ/hông/đầu từng bộ, giữ thứ tự P02→P06 và pha nhấc chân NSO. [Bảng đo](../comparison/run-measurements.json), [sheet](../comparison/four-outfits-running.png), [GIF kiếm/cung](../comparison/four-outfits-running.gif) là đầu ra dựng lại được. Ba bộ giáp giữ bước XY đầu giữa frame≤2 px, có kiểm cả điểm nối vòng; Hắc Giáp/H04 cần biên độY3 px để kín cổ. Võ Phục giữ artwork đã duyệt; fitting có dịch nhẹ để khép khe cằm trong lần rà cuối. Không scale/xoay đầu, không chấm lại giày; toàn bộ thử sửa giày đã bỏ.

[Folder so sánh](../comparison/README.md) gom các overview trước đây, ba sheet312 tổ hợp và GIF chuyển động/kiếm/cung bốn bộ. Nhịp chạy80 ms/pose từ default tick40 ms của source NSO; Idle giữ sample100 ms, combat140 ms để rà hình. Đợt rà cuối thêm phép đo khe kín cằm/cổ và29 correction XY, không thay artwork hoặc pixel giày.

**Tách mảnh 2026-11-30:** đầu ở `heads/h06`, `heads/h01`, `heads/h04`; mỗi outfit có `fragments/body`, `fragments/front`, `fragments/hand`; vũ khí chung tại `vo-phuc/fragments/weapon`. Mảnh pose giữ canvas192×192 để không đổi neo, không crop sát bbox. H06 mặc định; H05 chỉ còn trong lưu trữ.

**Import kiểm tra 2026-11-30:** các PNG dùng trong sân thử Unity đã đồng bộ; roster H06 mặc định, H01/H04. Kiểm render/neo và Console trong Play Mode; chưa nghiệm thu đổi bộ thân theo ô Giáp trong production. Chi tiết neo hiện hành theo [nguồn đầu](../source.md).
