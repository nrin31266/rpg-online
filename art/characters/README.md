# Tài nguyên nhân vật Huyền Lộ

Nguồn, số đo và output nhân vật cùng nằm tại đây; không còn cây nguồn nhân vật riêng trong `art-source/`.

- [Võ Phục](player/vo-phuc/README.md): bộ hiện hành26 pose, atlas và GIF kiếm/cung/chuyển động; công thức ráp cho các bộ tiếp theo.
- [Nguồn Võ Phục](player/vo-phuc/source/README.md): bốn master được chọn, ảnh giao gốc, provenance, alignment, builder và regression. Ba bộ giáp mới xuất hai Idle mỗi bộ.
- [Đầu hiện hành](player/source.md): H01/H04/H05 × Idle/Action/Hit; [nguồn đầu và concept](head-references/README.md) giữ bản native trước chuẩn hóa để dựng lại ổn định.
- [Tám Idle](player/idle/README.md): v5 của cả bốn bộ, chân cố định, cùng chuẩn pixel với đầu/thân Võ Phục.

Dựng lại từ thư mục gốc dự án:

```sh
python art/characters/player/vo-phuc/source/build.py
python -m unittest discover -s art/characters/player/vo-phuc/source/tests -v
```

[NSO tham khảo](../../art-source/references/nso/README.md) giữ nguyên tại references. Chỉ đưa PNG output được chọn vào Unity theo [pipeline](../../docs/00-development/tooling-and-assets.md#duong-di-asset); không import cả thư mục nguồn, concept hoặc demo.
