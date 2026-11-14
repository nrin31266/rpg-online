# Nguồn dựng Kim Long

[alignment.json](alignment.json) sở hữu26 crop, cổ/hông/hai tay, correction78 đầu và polygon tay trước; không dùng cùng XY cho mọi pose/bộ. [provenance.json](provenance.json) ghi hash master và nguồn dùng chung.

Master [KimLong.png](../../source/selected/outfits/KimLong.png) dùng hai Idle v5 và các thay thế chạy được ghi trong [run-patches.json](../../source/run-patches.json); ảnh giao gốc và hash giữ một lần tại [nguồn dùng chung](../../source/README.md). Đường dẫn `source`/`idle_source` trong alignment được resolve tương đối `player/source/`, không theo thư mục JSON này.

Dùng [builder chung](../../source/build_armors.py) và [compositor](../../source/build.py), giữ nguyên đầu/màu đã duyệt. Công thức scale/phase/anchor/lớp/grip ở [Võ Phục](../../vo-phuc/README.md#công-thức-ráp), kết quả riêng ở [bộ này](../README.md). P17 bổ sung hai pixel đế bằng pixel hàng kề để chân có ba pixel chạm đất. P27 dùng điểm tiếp xúc ngón trong cho grip/string; mask vẫn giữ tâm và đủ bàn tay gốc.

```sh
python -B art/characters/player/source/build.py
python -B art/characters/player/source/build_armors.py
python -B -m unittest discover -s art/characters/player/source/tests -v
python -m unittest discover -s art-source/references/nso/tools -p test_build.py -v
```

Lệnh đầu dựng Võ Phục/đầu/shared weapon, lệnh sau dựng cả ba bộ giáp và overview. Không tạo bản sao weapon/head atlas. Chẩn đoán crop/layer/carry vào `artifacts/character-concepts/kim-long/`; không nhập thư mục source/demo vào Unity. Đây là output local đã kiểm, chưa nghiệm thu runtime.
