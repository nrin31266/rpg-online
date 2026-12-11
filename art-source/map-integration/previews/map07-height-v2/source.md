# Map07 Height V2 — nguồn review độc lập

- Trạng thái: REVIEW_PENDING; người duyệt: chủ dự án Huyền Lộ, 11/12/2026.
- Tác giả sửa: Codex trong workspace của chủ dự án. Công cụ: Python3.12.3/Pillow10.2.0, raster native theo cụm3px, PPU96; không AI/PixelLab, không tải Internet, không mua credit.
- Brief: yêu cầu Map07 Height V2 của người dùng — dungeon Ancient nhiều tầng, bảo toàn gameplay và các bản trước.
- Nguồn geometry: `art-source/map-integration/map07_v2_layout.py`.
- Nguồn artwork/module: `art-source/map-integration/map07_v2_art.py`; exporter/verify: `export_map07_v2.py`.
- Reuse: 20 module trong catalog approved-v1 Final Polish03, native bytes/dimensions/PPU; SHA và provenance nằm trong manifest. Trong đó 18 module có placement; hai module kit không được placement không phải mặt đứng mới.
- Module mới: sáu backdrop, sáu foundation field world-anchored và tám structural assets (pier ngắn/gãy, hai cầu, hall vault, seal drum, Boss pylon, sanctum rear). Các PNG là output riêng từ recipe, không phải lát cắt panorama.
- `manifest.json` ghi module ID, native dimensions, hash, nguồn, dependency. `SHA256SUMS` khóa source/geometry/assembly/physics/canonical output. Không sửa renderer dependency của Map01–06.
- Tái dựng: `artifacts/macos-dev/python art-source/map-integration/export_map07_v2.py`; verify read-only: thêm `--verify`. Planner riêng: `plan_map07_v2.py`, chỉ tạo proposal, không bind production.
- NSO097 được đọc để khảo sát nguyên lý nhiều tầng. Không dùng bitmap NSO làm environment, không copy tile matrix hoặc layout vào V2. Sprite NSO218/141 và visual skill gốc chỉ dùng theo gameplay/presentation hiện hành trong fixture có nhãn, không artwork môi trường.
- Gameplay acceptance chưa diễn ra. Source verify, pixel parity và test không thay người dùng duyệt thẩm mỹ/trải nghiệm.
