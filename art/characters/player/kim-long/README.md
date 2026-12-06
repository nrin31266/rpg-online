# Kim Long — bộ ráp đủ26 pose

**Revision4 của thân — 2026-11-11; đầu revision12 cập nhật2026-11-30.** Trang phục người dùng chọn, ráp với H06/H01/H04 ở mật độ pixel3; dùng chung kiếm/cung NSO đã sửa khe cầm và VFX nguồn với [Võ Phục](../vo-phuc/README.md). Không dùng các mẫu vũ khí mới. Đây là bộ thân hoàn chỉnh gắn với ô Giáp theo [quy ước trang bị](../../../../docs/03-art/art-and-visual-production.md#character-visual-binding). Chưa nghiệm thu swap Giáp trong Unity.

**Căn chạy — 2026-11-11:** Thay P06 bằng pose vàng mới người dùng gửi, đo lại crop/cổ/hông/hai tay; căn P03 theo pha nhấc chân NSO và neo đầu chạy riêng. [Bảng đo bốn bộ](../comparison/run-measurements.json), [sheet](../comparison/four-outfits-running.png) và [GIF kiếm/cung](../comparison/four-outfits-running.gif). Không chấm/sửa pixel giày.

**Sửa Idle — 2026-11-11:** hạ đầu2 px ở P00/P01 đồng đều cả bốn bộ. Cùng đầu dùng cùng XY và chiều cao; thân/chân nguồn giữ nguyên. Đã kiểm không còn lỗ alpha kín giữa cằm/cổ áo, không chỉ đếm pixel chạm. P01 vẫn theo cổ+1Y.

- [body-atlas.png](body-atlas.png):26 thân,1152×960, ô192×192; [front-atlas.png](front-atlas.png): bốn lớp tay trước đầu + sáu mask bàn tay trước vũ khí.
- [atlas.json](atlas.json): rect, root(96,164), cổ/hông/tay, XY riêng cho ba đầu và đường dẫn tới [atlas vũ khí chung](../vo-phuc/weapon-atlas.png). Dùng [đầu hiện hành](../head-anchors.json) nguyên pixel/màu/anchor, không copy atlas đầu hoặc vũ khí.
- Đủ26 pose: [H01](demo/full-26-poses.png), [H04](demo/h04-26-poses.png), [H06](demo/h06-26-poses.png); [đánh dấu số đo](demo/calibration.png), [so pixel NSO](demo/pixel-quality.png).
- GIF: [Idle riêng](demo/idle.gif), [đứng/chạy/dừng hai hướng](demo/idle-run-stop.gif), [chạy/nhảy/rơi/trúng/chết](demo/movement.gif), [kiếm](demo/sword-basic.gif), [cung](demo/bow-basic.gif).
- Trải frame: [kiếm](demo/sword-frames.png), [cung](demo/bow-frames.png); số đo/correction: [đầu và grip](demo/fit-review.json), [placements](demo/placements.json), [motion](demo/motion.json).
- [Nguồn và cách dựng](source/README.md); [so cả bốn bộ](../comparison/four-outfits.png), [Idle cả bốn](../comparison/four-outfits-idle.gif).

Đo riêng toàn bộ26 hình, lấy đủ4099 pixel core vượt ô cũ. Một scale114/229 cho cả bộ; không scale từng pose. Hai Idle v5 đứng cùng đếY164; đầu/carry hạ1 px theo cổ. Căn đầu theo cổ/tư thế từng kiểu, đủ78 tổ hợp, giữ tiếp xúc da–thân≥6 pixel và hàng tiếp xúc≥3 pixel; đầu chạy căn riêng theo cổ và kiểm bước XY giữa các frame, kể cả vòng P06→P02. P12/P19/P21/P28 chỉ đưa phần chi cần thiết trước đầu, không đưa cả áo đè lên mặt.

P17 bổ sung hai pixel đế bằng pixel hàng kề để chân có ba pixel chạm đất. P27 dùng điểm tiếp xúc ngón trong cho grip/string; mask vẫn giữ tâm và đủ bàn tay gốc.

Palette mỗi bộ≤256 màu, giữ nguyên93 màu đầu đã duyệt, alpha0/255 và viền trong1 px; cùng mật độ/canvas với Võ Phục. Palette chỉ lấy thân của chính bộ, giữ tối đa8 màu ngọc/mắt xanh nhỏ; atlas bộ này là output hiện hành. Fixture tám Idle cũ đã bỏ.

Kiếm/cung dùng socket/mask và thứ tự lớp theo [công thức Võ Phục](../vo-phuc/README.md#công-thức-ráp); cung kéo cân bằng hai tay với sai số≤3 px mỗi chiều trong bàn tay. Giữ nguyên thứ tự pose và sample nguồn NSO; chỉ căn vị trí theo thân mới. Đường nhảy/rơi/hit/death và nhịp GIF là fixture xem art, không chứng minh feel hoặc simulation game.

Đã kiểm crop, nối cổ, đế, atlas ráp lại, alpha/palette, lớp tay/grip và duration GIF bằng regression chung. Nguồn giao gốc/character NSO giữ nguyên; artwork nguồn qua ChatGPT do người dùng cung cấp, Codex căn/sửa bằng Python/Pillow, không generation mới. [Provenance](source/provenance.json) và [NSO borrowed-demo](../../../../art-source/references/nso/SOURCE.md) giữ nguồn/quyền. Chưa nhập Unity; quyền phân phối phần mượn chưa xác minh.

Rà đủ26 pose với ba đầu, đo khe kín dưới cằm/cổ và giữ nhịp chạy80 ms/pose. [Folder so sánh bốn bộ](../comparison/README.md) giữ sheet toàn bộ pose và GIF chuyển động/kiếm/cung cùng clock. Pixel đầu, thân và giày giữ nguyên; chỉ căn XY khi có khe hoặc lệch socket.
