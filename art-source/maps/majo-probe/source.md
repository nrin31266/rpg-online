# Rừng Majo135 — sân thử quái

Ngày2026-11-12; Codex dựng bằng Unity Editor/MCP, nhóm trưởng duyệt bố trí và review hình/feel tiếp. `borrowed-demo / imported`, không generation hoặc vẽ lại. Mẫu local, không map production Huyền Lộ.

- Nguồn Teamobi NSO: [ma trận135](../../references/nso/maps/layouts/135.bin), [atlas2](../../references/nso/maps/assets/tiles/2.png), [ảnh đối chiếu](../../references/nso/maps/originals/135-rung-majo.png); provenance/quyền theo [nguồn NSO](../../references/nso/SOURCE.md). Chưa xác minh quyền phân phối; demo phi thương mại theo policy, thay/kiểm quyền trước release.
- Layout110×15, density3/cell72px, Unity PPU96/cell0,75u; atlas gốc import một lần `Assets/GameArt/Environment/Majo/tiles.png`, Point/uncompressed/no mipmaps/max16384. 53 source IDs (thêm shaft55 để nối cột) dùng trong map được slice thành Tile assets. Nước dùng lại `Bamboo/wts.png`, không nhập bản sao.
- [export.py](export.py) xuất duy nhất layer/collider của135 vào [layout.json](layout.json), dựa trên `map_reference.py` và cờ atlas2 trong `com.nsoz.map.TileMap.loadMap`/JAR local `nameDQ`.276 segment native Physics2D: top/bridge/water, vách theo hướng. Water support hạ0,375u và tốc0,5×; chỉ bridge cho drop. Chưa so client NSO chạy thật.
- Author bằng [BambooProbeMajoAuthoring](../../../apps/client-unity/Assets/Probes/CharacterBamboo/Editor/BambooProbeMajoAuthoring.cs). Công cụ chỉ dựng khi Majo chưa tồn tại, source scene rừng trúc clean ở Edit mode; không chạy lại để ghi đè scene đã author. Scene/prefab refs lưu bằng Editor, không tự viết YAML. Hiện sửa bãi/checkpoints bằng Inspector.
- Baseline visual layer: terrain0 → mobs90/91 → splash95 → player100 → foliage150 → water160 → skillFX200. Collider overlay5000, không nằm trong geometry/AI.10 Sói /4bãi theo [bố trí owner](../../../docs/04-production/character-bamboo-probe.md#majo-combat-probe); không import catalog khác.

- Layout SHA256 `0262efc7922d2b40e10a81348aa64d9567089ff2cc34da333f534f53dd85e600`.
- Atlas SHA256 `d498c18982e3621a8c8c126eb17bb5ba7b1685b54df834662f96bb0802f3deb0`; Unity copy cùng byte.

- Cập nhật nước/cột2026-11-12: dùng chung hai phase72×72 của `Bamboo/wts.png`,7,5 mẫu/s, không copy PNG hoặc lấy RNG; Editor menu **Update Water and Pier Continuity** chỉ thao tác room clean ở Edit mode. `probe_base_tiles` trong công cụ reference giữ nguyên raw renderer nhưng nối101/55 qua ô nước bằng shaft55; bốn ô sửa Majo là(83/86/89/92;12). Đây là sửa visual được nhóm trưởng yêu cầu, không phải ảnh reference đã khớp pixel sau sửa; collider/ô nước khác giữ nguyên. [Contract và kiểm cỡ quái](../../../docs/04-production/character-bamboo-probe.md#nước--chân-cột--kiểm-cỡ-quái--chốt2026-11-12).
