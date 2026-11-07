# Provenance và giới hạn

- Trạng thái: artwork NSO theo yêu cầu người dùng, ngày 2026-11-06; đã duyệt làm chuẩn hình/cách ghép cho game chính tại [Art owner](../../../docs/03-art/art-and-visual-production.md#approved-art-direction), chưa nghiệm thu Unity.
- Artwork/tên gốc: NSO; quyền phân phối chưa xác minh, không gán giấy phép Huyền Lộ. Codex ghép; chủ dự án duyệt thẩm mỹ.
- Không gọi AI, không vẽ lại, không sửa/import Unity. Nguồn gốc local được giữ nguyên.
- Nguồn: `research/SRC NSOACE FIX/nsoz.sql`, `Data/Img/Small/3`, `Data/Img/Mob/3`.
- Các mảnh thực dùng đã tách vào [assets](assets/README.md): 191 fragment +10 frame quái, hash/kích thước/nguồn tại `manifest.assets`. Offset/pose/effect/action metadata đã chọn nằm trong manifest, không cần SQL/JAR để dựng lại; hash nguồn gốc chỉ là provenance.
- Painter: `research/NSO_Local_148_TB2.jar`, Java 1.4.8; paint tải từ server, không nằm trong JAR. SQL local chưa được xác minh là paint Teamobi nguyên bản; parity PC 2.1.9 chưa kiểm.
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
- Fly nâng người/VFX/tên 72 px; kiếm đặt Bù nhìn trên bục guide GIF (không vào master), cung bắn chéo xuống quái dưới đất. Chưa thấy source tự nâng quái; không mô phỏng physics.
- Master tách character/sword/bow/mobs và các lớp theo vai trò; cảnh rồng/tên lớn đặt quái xa hơn để khớp đường bay và dispatch nguồn. Kage chung preview vẫn giữ hai timeline gốc.
- Tên review ngắm silhouette (offset px: 0=(0,−45), 53=(−12,−21), 178=(−36,−36), 134=(−9,−36)); thêm mẫu chạm tâm. Client gốc ngắm `chân − j/4` (Bù nhìn −21 px). Impact giữ **bottom-center** ở chân, bỏ sample offset.
- 24 paint đến Lv100; 64/67 thêm theo yêu cầu, không đổi nhãn cấp. Custom120 (70/73) dùng lại Stand/Fly của64/67 nhưng khác impact: bỏ. Kage52/55 dùng chung GIF, giữ timing/weapon riêng.
- 18 Fly có nguồn, 6 rỗng (52/55/58/61/64/67) không fallback; type 2/3 chỉ preview nguồn. Đuôi giữ pose cuối; Jizokuzan Fly thiếu pose nối bằng Stand 17–20 → Fly 26–29 rồi giữ29, hồi rơi12 sau VFX. Đây là bổ sung review.

## Những gì đã kiểm và chưa chứng minh

- Builder kiểm 30 pose ×4 Head ×2 facing và mirror mọi action; 18 Fly dùng đúng nhánh `nameBK.a()` (aU≠0), sáu Fly rỗng không fallback.
- Verifier export lại mọi frame master, so alpha và mọi RGB nhìn thấy **chính xác**, layer/tags/duration.
  Bỏ RGB ở alpha=0; blend dùng phép chia nguyên của Aseprite, không tolerance (Pillow làm tròn khác ở bán trong suốt).
- Nhịp 100 ms để xem; không-tên resolve `length-length/3`; có-tên giữ homing nguyên/timeout10, đổi tâm ngắm và thêm mẫu chạm. Hihebun Fly mở33 khác Stand3: giữ và báo khác biệt chưa xác minh. Maajizangeki Fly94 có offset0,0 khác Stand25,−2: sửa review thành25,−2, vẫn là VFX theo người, không giả impact.
  Một projectile chính (lần phóng mới thay cái cũ) rồi impact; numEff bị client bỏ qua. Bỏ đường nối random `nameCT`.
- Không số damage/Hit/Death giả; ô không mục tiêu tiếp tục tên minh hoạ. Không chứng minh Unity/FPS/network.
- Clone có LFS dùng PNG rời, sửa master và rebuild không cần research; giữ nguồn SQL/JAR local để điều tra thêm khi cần, không là dependency của bộ mẫu.
