# Nguồn Map06 — Xích Nham Cốc

- Asset ID: `xich-nham-coc-approved-v1`; `APPROVED_ARTWORK` bởi người dùng.
- Source master: thư mục này; export duy nhất `art/maps/xich-nham-coc/`.
- Tác giả thực hiện: Codex hỗ trợ procedural artwork trong dự án Huyền Lộ;
  Python 3.12.3, Pillow 10.2.0, pixel logical ×3 nearest-neighbor. Không PixelLab.
- Nguồn được chốt: Final Polish03 cùng chất đá Polish02 Refined đã duyệt.
  Các recipe cần thiết đã hợp nhất; không phụ thuộc mẫu thử hay panorama cũ.
- `draw_modules.py`: primitive Pixel read-only Map01, contour, mặt/khe sa thạch,
  weathering có chủ đích, cap world-space, boulder mask, background, cây, cỏ,
  bụi, trụ cảnh quan, Huyền Môn và vách bao. Sinh lại 35 module nguyên byte.
- `renderer.py`: đọc ô72 để dựng alpha geometry, catalog/override approval,
  ghép PNG riêng theo scene; bảo vệ mặt đứng dưới props; H01 native; 31 review.
- `build.py`: kiểm checksum trước generation; đối chiếu locked output byte,
  panorama RGBA, layout/scene và alpha/origin trước write. Verify không ghi file.
- `test_map.py`: regression tĩnh cho overlap, đường, spawn/safety, quest OPEN,
  primitive collision proposal, native H01, seam độc lập, inventory và khóa write.
- `source.md`: provenance và export mapping. Không cần nguồn trung gian khác.

Tham khảo cấu trúc read-only NSO 139 Quỷ Sơn, 140 Sơn Hải Vực, 145 Hoang Trấn,
090 Cửa Bùa Chú và thư viện Mountain; không lấy pixel/atlas, recolor hoặc copy layout.
Nguồn NSO chỉ là nghiên cứu, quyền nguồn tham khảo không được suy thành quyền
phân phối. Artwork sinh bằng primitive của HL, không nhúng NSO vào module.
Dependency runtime của source: helper Map01/02/04/05, H01/P00 và mountain_scree
Map05. Mọi input thực tế có path/hash trong approval và manifest, không copy.

Approval chỉ khóa artwork. Giữ nguyên 27 vị trí/9 nhóm PROPOSAL; 12 Đoạt Mạch Tặc
Lv13 và 15 Xích Nham Lực Sĩ Lv16 còn MISSING ART. Q10 RNG, Q11 OPEN và
Q11Completed Huyền Môn theo design owner; ba trụ chỉ scenery. Chưa Unity/runtime.
