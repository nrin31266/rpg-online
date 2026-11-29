# Skill và hình đã chọn

**Thử trong Unity:** [bảy hình đòn đã ráp vào sân Bamboo/Majo](probe/README.md): chọn icon dưới màn hình rồi R; chỉ thử hình/pose/VFX, E vẫn là combat cơ bản. Nguồn không có Fly thì thử trên đất. Chưa tích hợp gameplay sáu skill.

Đã chốt: Tân Lữ một chém thường; mỗi phái ba active, hai nội tại. Ảnh icon bên dưới là đại diện UI. Các GIF NSO là hình đòn đã chọn, giữ nguồn tại thư mục reference; không sao chép sang đây tạo thêm phiên bản.

Binding chuẩn tại [Art owner](../../../docs/03-art/art-and-visual-production.md#six-skill-visual); cơ chế, tầm, MP/CD, sát thương và status tại [Combat owner](../../../docs/01-design/combat-and-character.md#class-combat). Chọn hình không lấy timing/combo/cấp mở của NSO làm luật Huyền Lộ.

| Đòn | Mã icon | Icon | Hình đòn đã chọn / paint NSO |
| --- | --- | --- | --- |
| Tân Lữ — chém thường | `SKILL-001` | [Icon](icons/SKILL-001_chem-thuong-tan-lu.png) | [0](../../../art-source/references/nso/combat/sword-basic.gif) |
| Kiếm S1 — Thanh Phong Trảm | `SKILL-002` | [Icon](icons/SKILL-002_thanh-phong-tram.png) | [1](../../../art-source/references/nso/combat/hiyoko.gif) |
| Kiếm S2 — Phần Viêm Trảm | `SKILL-003` | [Icon](icons/SKILL-003_phan-viem-tram.png) | [46](../../../art-source/references/nso/combat/maajizangeki-46.gif) |
| Kiếm S3 — Thiên Cương Kiếm Khí | `SKILL-004` | [Icon](icons/SKILL-004_thien-cuong-kiem-khi.png) | [64](../../../art-source/references/nso/combat/enko-bakusatsu-64.gif) |
| Cung S1 — Linh Vũ Tiễn | `SKILL-005` | [Icon](icons/SKILL-005_linh-vu-tien.png) | [17](../../../art-source/references/nso/combat/kinkinsa-17.gif) |
| Cung S2 — Tam Tinh Tiễn | `SKILL-006` | [Icon](icons/SKILL-006_tam-tinh-tien.png) | [61](../../../art-source/references/nso/combat/aisu-meiku-61.gif) |
| Cung S3 — Huyền Băng Tiễn | `SKILL-007` | [Icon](icons/SKILL-007_huyen-bang-tien.png) | [67](../../../art-source/references/nso/combat/kogoraseru-67.gif) |

| Nội tại | Mã / hình đại diện |
| --- | --- |
| Kiếm Cốt | [SKILL-008](icons/SKILL-008_kiem-cot.png) |
| Kiếm Ý | [SKILL-009](icons/SKILL-009_kiem-y.png) |
| Linh Mục | [SKILL-010](icons/SKILL-010_linh-muc.png) |
| Xuyên Dương | [SKILL-011](icons/SKILL-011_xuyen-duong.png) |

Bỏng, Đóng Băng, Làm Chậm giữ icon `SKILL-012/013/014`; Food reuse icon thức ăn đang dùng. `SKILL-015` là Vàng, không phải kỹ năng. Không thêm skill hoặc vẽ lại đòn chỉ vì cắt ảnh đại diện.

Tất cả mapping vẫn là artwork: cần fit pose/socket/timing trong Unity theo authority, AnimationEvent không gây damage. Nguồn NSO là borrowed-demo; provenance/quyền theo [SOURCE](../../../art-source/references/nso/SOURCE.md).
