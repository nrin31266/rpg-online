# Nguồn dựng Võ Phục revision6

Bản dùng tiếp, atlas, sheet/GIF và hướng dẫn căn nằm ở **[art/characters/player/vo-phuc](../README.md)**. [Tám Idle hiện hành](../../idle/README.md) đã thay hai pose cũ của cả bốn bộ bằng v5.

- [alignment.json](alignment.json):26 biên crop, cổ/hông/tay/đế, correction riêng đầu/pose và baseline revision4 để so trước/sau; Idle v5 dùng cùng pha/translation, socket kiếm/cung theo cổ.
- [build.py](build.py), [animation.py](animation.py): cắt/chuẩn hóa pixel/ráp bằng Pillow và dựng timeline NSO tham khảo. Export lại chín đầu từ native revision9, không lượng tử lặp output.
- [weapon-repairs](weapon-repairs/README.md): bốn PNG nối khe tay kiếm/cung; sáu mask bàn tay xuất cùng front atlas, nguồn NSO giữ nguyên.
- [selected/outfits](selected/outfits/README.md): bốn master dùng tiếp. P00/P01 là v5; toàn bộ phần còn lại nguyên pixel bộ người dùng chọn. Không dùng hai Idle cũ từ master giao ban đầu.
- [build_armors.py](build_armors.py): dựng Hắc Giáp/Xích Diệm/Kim Long đủ26 pose, giữ nguyên đầu đã duyệt và dùng chung weapon atlas NSO; mỗi bộ có alignment/crop/tay/đế riêng. [tests/test_armors.py](tests/test_armors.py) kiểm234 tổ hợp mới, atlas, Idle/run và grip.
- [tests/test_fit.py](tests/test_fit.py): regression source/crop, lớp đè, cổ/chân, palette chung đầu/thân/Idle, atlas, grip và nhịp nguồn.
- [provenance.json](provenance.json), [source.md](source.md), `originals/`:45 file từ ba ZIP giao gốc nguyên byte:38 file trang phục/vũ khí ban đầu và7 file Idle v5; `edit-brief.txt` là brief sửa Idle đã gửi trước đó. Giữ bản gốc để truy nguồn, không là artwork hiện hành.

```sh
python art/characters/player/vo-phuc/source/build.py
python art/characters/player/vo-phuc/source/build_armors.py
python -m unittest discover -s art/characters/player/vo-phuc/source/tests -v
```

Builder ghi chín đầu và metadata vào `art/characters/player/`, atlas/demo Võ Phục vào `vo-phuc/`, tám Idle so palette chung vào `idle/`. Builder giáp ghi atlas/demo/source riêng ba bộ và overview cả bốn; palette mỗi bộ giữ nguyên màu đầu và dành phần còn lại cho thân. Atlas từng bộ là output hiện hành, không lấy fixture tám Idle ghi đè thân giáp. Chẩn đoán source/crop/layer/carry ghi trong `artifacts/character-concepts/vo-phuc/`. Các gói sửa Idle, test A/B và bản v1 đã dọn; character NSO giữ nguyên trong references. Không import vào Unity trong bước này.
