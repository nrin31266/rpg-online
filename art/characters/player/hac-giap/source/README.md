# Nguồn dựng Hắc Giáp

[alignment.json](alignment.json) sở hữu26 crop, cổ/hông/hai tay, correction78 đầu và polygon tay trước; không dùng cùng XY cho mọi pose/bộ. [provenance.json](provenance.json) ghi hash master và nguồn dùng chung.

Master [HacGiap.png](../../vo-phuc/source/selected/outfits/HacGiap.png) dùng hai Idle v5; ảnh giao gốc và hash giữ một lần tại [nguồn Võ Phục](../../vo-phuc/source/README.md). Đường dẫn `source`/`idle_source` trong alignment được resolve tương đối thư mục builder Võ Phục, không theo thư mục JSON này.

Dùng [builder chung](../../vo-phuc/source/build_armors.py) và [compositor](../../vo-phuc/source/build.py), giữ nguyên đầu/màu đã duyệt. Công thức scale/phase/anchor/lớp/grip ở [Võ Phục](../../vo-phuc/README.md#công-thức-ráp), kết quả riêng ở [bộ này](../README.md). Không sửa pixel thân; chỉ crop, chuẩn pixel và căn vị trí.

```sh
python art/characters/player/vo-phuc/source/build.py
python art/characters/player/vo-phuc/source/build_armors.py
python -m unittest discover -s art/characters/player/vo-phuc/source/tests -v
python -m unittest discover -s art-source/references/nso/tools -p test_build.py -v
```

Lệnh đầu dựng Võ Phục/đầu/shared weapon, lệnh sau dựng cả ba bộ giáp và overview. Không tạo bản sao weapon/head atlas. Chẩn đoán crop/layer/carry vào `artifacts/character-concepts/hac-giap/`; không nhập thư mục source/demo vào Unity. Đây là output local đã kiểm, chưa nghiệm thu runtime.
