# Sân thử hình bảy đòn

[Bảng nguồn](catalog.json) · [Atlas mảnh](fragments.png) · [Exporter](../../tools/export_skill_probe.py).

Chọn đúng paint0/1/46/64/17/61/67 từ [mapping đã duyệt](../README.md). Nguồn [NSO borrowed-demo](../../../../art-source/references/nso/SOURCE.md); mảnh có hash/rect trong catalog, không sinh tranh mới. Giữ atlas riêng cho 74 mảnh thực sự được dùng, không nhập cả reference dump.

`BambooProbeSkillPreview` ráp trên thân/đầu hiện hành, dùng pose và grip/socket riêng của bốn bộ, cùng root(96,164)/PPU96. Không scale riêng nhân vật hoặc VFX; mirror toàn visual root đúng một lần. Atlas chỉ chứa vũ khí/VFX/projectile/impact/bù nhìn; không bake thân/đầu vào hiệu ứng. Các mảnh vũ khí có khe cầm đã sửa tiếp tục dùng nguồn sửa hiện hành.

Đây là **visual rehearsal**: 100ms/sample khớp các GIF NSO đã chọn; CD lấy rank tối đa của SQL local (0,30–0,50s), bù nhìn và đường tên là fixture đọc hình; không mô phỏng MP/damage/status/targeting của skill. R không gọi session damage, không tăng số cast/hit, không sinh collider. E giữ combat cơ bản hiện hành. S2/S3 không có Fly trong nguồn sẽ bị chặn trên không; không tự bịa pose hoặc coi đây là quyết định gameplay production.

Trong Play Mode của sân Bamboo/Majo: chọn một trong bảy icon dưới màn hình → R hoặc nút **Thử hình**. Quay trái/phải và đổi đầu/bộ qua DEV để soi grip/cổ, quỹ đạo, impact. Thả focus/F5/chuyển map hoặc chết sẽ dừng thử hình. Lựa chọn mới không thay sequence đang phát. Bù nhìn mẫu đứng theo khoảng nguồn, không đại diện quái thật hoặc tầm skill.

Dựng lại: `python -B art/non-map/tools/export_skill_probe.py`, rồi Unity menu `Huyen Lo/Probes/Import selected skill visuals`. Importer giữ `.meta`, chỉ cấu hình prefab player và texture được chọn. Component chỉ nằm trong sân thử, không là production skill system.

Kiểm2026-11-30 trên Unity6000.5.9f1: PlayMode1/1 qua (mapping, mọi frame/bộ, selection snapshot, không tăng cast/hit/HP, dừng focus loss và Fly/no-Fly); chạy thêm1440 lần sample Stand trên4 bộ×3 đầu không lỗi. Export lại catalog/atlas giữ byte; GUID/meta0 lỗi. Đã xem render của7 đòn trong map; feel/readability khi chơi thật còn cần chủ dự án review.

**Rà ngược mã nguồn:** [audit NSO](nso-audit.md), [hash class/server đã đọc](audit-source-hashes.json). Giữ nhịp100ms của GIF review, pose/VFX tail, neo world và CD NSO local riêng từng icon. Mốc40ms của JAR mod không được coi là timing client live. Xem [nguồn timing/CD](timing-source.json). Hết CD được ra đòn mới, kể cả khi pose/effect cũ chưa hết. Cung ngắm giữa thân bù nhìn, kiểm đường bay không đổi silhouette hoặc cong khỏi trục ngắm. F5 reset cả CD rehearsal. Đổi CD này chỉ phục vụ thử hình, chưa là SkillDefinition/authority production.
