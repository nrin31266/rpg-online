# Tài nguyên nhân vật Huyền Lộ

Nguồn, số đo và output nhân vật cùng nằm tại đây; không còn cây nguồn nhân vật riêng trong `art-source/`.

- [Võ Phục](player/vo-phuc/README.md): bộ hiện hành26 pose, atlas và GIF kiếm/cung/chuyển động; công thức ráp cho các bộ tiếp theo.
- [Hắc Giáp](player/hac-giap/README.md), [Xích Diệm](player/xich-diem/README.md), [Kim Long](player/kim-long/README.md): mỗi bộ26 pose × H01/H04/H05, cùng công thức ráp, đo riêng cổ/tay/đế và mask; dùng chung vũ khí NSO. [So bốn bộ](player/comparison/four-outfits.png), [Idle hiện hành](player/comparison/four-outfits-idle.gif), [chạy kiếm/cung](player/comparison/four-outfits-running.gif), [sheet chạy](player/comparison/four-outfits-running.png) và [số đo](player/comparison/run-measurements.json).
- [Nguồn dùng chung](player/source/README.md): bốn master được chọn, ảnh giao gốc, provenance, builder chung và regression; mỗi bộ sở hữu alignment riêng. Đã dọn vũ khí mới bị loại, preview/brief trùng và fixture tám Idle cũ.
- [Đầu hiện hành](player/source.md): H01/H04/H05 × Idle/Action/Hit; [nguồn đầu và concept](head-references/README.md) giữ bản native trước chuẩn hóa để dựng lại ổn định.

[Folder sheet/GIF so sánh](player/comparison/README.md) gom cả bốn bộ, đủ26 pose với từng H01/H04/H05 và timeline chuyển động/kiếm/cung.

Dựng lại từ thư mục gốc dự án:

```sh
python -B art/characters/player/source/build.py
python -B art/characters/player/source/build_armors.py
python -B -m unittest discover -s art/characters/player/source/tests -v
```

[NSO tham khảo](../../art-source/references/nso/README.md) giữ nguyên tại references. Chỉ đưa PNG output được chọn vào Unity theo [pipeline](../../docs/00-development/tooling-and-assets.md#duong-di-asset); không import cả thư mục nguồn, concept hoặc demo.
