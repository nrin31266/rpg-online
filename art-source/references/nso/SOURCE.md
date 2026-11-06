# Provenance và giới hạn

- Trạng thái: nghiên cứu artwork NSO theo yêu cầu người dùng, ngày 2026-11-06; chưa nghiệm thu production.
- Artwork/tên gốc: NSO; quyền phân phối chưa xác minh, không gán giấy phép Huyền Lộ. Codex ghép; chủ dự án duyệt thẩm mỹ.
- Không gọi AI, không vẽ lại, không sửa/import Unity. Nguồn gốc local được giữ nguyên.
- Nguồn: `research/SRC NSOACE FIX/nsoz.sql`, `Data/Img/Small/3`, `Data/Img/Mob/3`.
- Pose/painter: `research/NSO_Local_148_TB2.jar`, client Java 1.4.8; PC 2.1.9 chưa đối chiếu parity.
- `tools/pose-table.json` chắt lọc từ `nameBK.a`; manifest giữ hash nguồn, các part/effect/skill được chọn.
- Công cụ dựng: Python 3/Pillow, Aseprite CLI; phiên bản thực chạy ghi trong manifest.

## Ghép và ngoại lệ

- Mức ảnh **3**, offset logic ×3; không resize các mảnh mức 3. Khung pose 192×192, gốc chân cố định.
- Part: top-left tại `origin + 3×(poseDX+partDX, -poseDY+partDY)`.
- Source VFX: center tại `origin + 3×(effectDX+sampleDX, effectDY+sampleDY)`; giữ riêng channel **0→1→2**.
- Body review: Weapon Back → Lower → Upper → Head theo yêu cầu để tay không che mặt; client gốc Head trước Upper. Sau body là action weapon/source VFX/projectile/impact; quái ở dưới.
- Action có vũ khí ở tay thì bỏ carry trên lưng, kể cả đuôi kiếm effect 6 của Jizokuzan; Head 23 thay cả mặt. Channel 0 có ảnh gộp kiếm/VFX, giữ nguyên pixel nguồn.
- Image **222/247/248/250/301/878/1038** mức 3 đối chiếu riêng với crop Big atlas theo `nj_image`.
  247/248/250/301/878 có nền lỗi; 222/1038 sai alpha/shape. Dùng Small/1 khớp alpha và RGB với atlas,
  phóng nearest ×3. Manifest giữ hash và atlas region; không mang các override mức 4 khác sang.
- Quái chọn lại theo yêu cầu bớt cute: Bù nhìn 0; người dùng chọn Nấm độc 53, Sói xanh 178, Huyền nhãn phong 134.
- `nameDK.f`: Bù nhìn giữ 0; 53/134 dùng `tick%4>1 ? 0 : 1`; 178 dùng bảng `_cinitclone.a[10]` = 0→1→2→3→4.
  `nameDK.a(nameGE)` neo bottom-center (`nameDP.d=33`); ảnh 2 không được tự gọi là Hit/Death.
- Chuyển động player giữ nhóm client: idle 0/1 (tỷ lệ pha 5/10), run 2–6, ascent 7 với nhánh 8–11,
  fall 12, phản ứng 21. GIF nối mẫu nhảy/rơi để xem pose; không tái tạo điều kiện physics của nhánh.
- Fly nâng người/VFX/tên và Bù nhìn 72 px; bục chỉ là guide GIF, không nằm trong master. Server kiểm x/y mục tiêu, chưa thấy tự nâng quái; không mô phỏng physics.
- Master tách character/sword/bow/mobs; lớp body, vũ khí, main VFX, projectile, mob và target impact riêng.
- Tên review ngắm silhouette (offset px: 0=(0,−45), 53=(−12,−21), 178=(−36,−36), 134=(−9,−36)); thêm mẫu chạm tâm. Client gốc ngắm `chân − j/4` (Bù nhìn −21 px). Impact giữ **bottom-center** ở chân, bỏ sample offset.
- 22 paint đến cấp mở 90 (`min(skill.level)` theo template); bỏ paint 64/67/70/73 cấp 100/120.
- 18 Fly có nguồn, 4 rỗng không fallback; type 2/3 chỉ preview nguồn. Đuôi giữ pose cuối; Jizokuzan Fly thiếu pose nối bằng Stand 17–20 → Fly 26–29 rồi giữ29, hồi rơi12 sau VFX. Đây là bổ sung review.

## Những gì đã kiểm và chưa chứng minh

- Builder kiểm 30 pose ×4 Head ×2 facing và mirror mọi action; 18 Fly dùng đúng nhánh `nameBK.a()` (aU≠0), bốn Fly rỗng không fallback.
- Verifier export lại mọi frame master, so alpha và mọi RGB nhìn thấy **chính xác**, layer/tags/duration.
  Bỏ RGB ở alpha=0; blend dùng phép chia nguyên của Aseprite, không tolerance (Pillow làm tròn khác ở bán trong suốt).
- Nhịp 100 ms để xem; không-tên resolve `length-length/3`; có-tên giữ homing nguyên/timeout10, đổi tâm ngắm và thêm mẫu chạm. Hihebun Fly mở effect33 khác Stand3; Maajizangeki Fly effect94 tại người đúng nguồn, không chuyển sang quái.
  Một projectile chính (lần phóng mới thay cái cũ) rồi impact; numEff bị client bỏ qua. Bỏ đường nối random `nameCT`.
- Không số damage/Hit/Death giả; ô không mục tiêu tiếp tục tên minh hoạ. Không chứng minh Unity/FPS/network.
- Clone có LFS xem được PNG/GIF và sửa master không cần research; rebuild cần SQL/PNG/JAR local.
