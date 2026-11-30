# Đầu vào đóng băng cho tám map đã approved

Bốn file được sao chép nguyên byte từ milestone `73e5a8f`, chỉ để tái dựng
review map `approved-v1`. Main `2c1d4fe` đổi H01/atlas/Bù Nhìn; tài nguyên
mới của main vẫn ở đường dẫn hiện hành, không bị ghi đè hoặc rollback.

Đây là dependency nguồn bắt buộc của tám map, không phải archive prototype,
không phải nhân vật/quái hiện hành và không import bundle này vào Unity.
Map scene chỉ đổi đường dẫn input; placement, surface, collision, spawn và
pixel PNG/GIF đã approved phải giữ nguyên. `manifest.json` ghi path nguồn,
commit, SHA-256/RGBA; checksum map khóa từng file thật, không nới guard.

```sh
python3 -B art-source/maps/approved-inputs/test_inputs.py
sha256sum -c art-source/maps/approved-inputs/SHA256SUMS
```
