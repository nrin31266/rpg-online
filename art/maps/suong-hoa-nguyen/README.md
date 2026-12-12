# Map03 — Sương Hoa Nguyên

**APPROVED_ARTWORK — `suong-hoa-nguyen-approved-v2`**, promote từ Height V1 do người dùng duyệt
2026-12-08. Tích hợp CombatArena đang chờ nghiệm thu gameplay.

Panorama **13248×2016 px**, 184×28 ô 72 px, PPU96 →138×21u. Giữ sáu khu chức năng,
dải vào an toàn8u, hai đồi Sói có hình khác nhau và hai vùng đất chồng hình.
Artwork giữ 10 nhóm DS1–DS10 /18 marker QA để đối chiếu nguồn. Gameplay dùng
25 actor thật:14 Nấm Yêu Lv2 +11 Sương Lang Lv4, giữ identity và thông số gốc;
spatial binding thuộc package tích hợp, không lấy actor QA làm quái gameplay.
SafeAnchor, Q4/Q5, cửa Tây về Vân Khê và cửa Đông Q6Completed+Lv5 giữ nguyên.
Không thêm NPC, item quest cố định hoặc logic thưởng.

## Package chính thức

- `sprites/`: **28 PNG thực sự được dùng**, giữ nguyên byte, canvas, alpha và anchor.
- `review/`: **18 output** (17 PNG +1 GIF), không còn bảng so phiên bản hoặc ảnh NSO.
- `layout.json`: ô tile/layer, surface/collision proposal, spawn, quest và cửa.
- `scene.json`: recipe hiện hành, catalog hash/anchor, camera và placement trang trí.
- `approval.json`: khóa byte PNG, pixel RGBA panorama, recipe, lớp overlap và input.
- `manifest.json` / `SHA256SUMS`: dependency, source và output của bản duy nhất này.
- Source master: [art-source/maps/suong-hoa-nguyen](../../../art-source/maps/suong-hoa-nguyen/source.md).

`approval.json` sở hữu trạng thái duyệt. Caption Polish03/REVIEW_PENDING có sẵn trong
một số ảnh QA được giữ nguyên pixel từ lần review; không biểu thị trạng thái hiện tại.
Height V1 hạ bảy mặt đứng 72–144px; panorama khớp tuyệt đối preview đã duyệt.
28 module PNG giữ nguyên byte. Lịch sử v1 và delta nằm trong source `approvals/`.

## Review

- [Panorama](review/panorama.png) · [terrain-only](review/terrain-only.png) · [overview](review/overview.png).
- Gameplay H01 native1920×1080: [Tây](review/gameplay-west.png), [Giữa](review/gameplay-center.png), [Đông](review/gameplay-east.png).
- Cận: [dải an toàn](review/closeup-safe-entry.png), [đồng Nấm](review/closeup-mushroom-pocket.png), [sân Sói Tây thấp](review/closeup-wolf-pocket.png), [sân Sói Tây cao](review/closeup-wolf-west.png), [đồi Sói Đông](review/closeup-wolf-east.png), [cổ thụ](review/closeup-landmark-middle.png), [cửa Trúc Ảnh](review/closeup-truc-anh-exit.png).
- [H01 trên/dưới cả hai overlap](review/overlap-h01.png), [QA surface/collision/route](review/qa-surfaces-collision-routes.png), [QA spawn](review/qa-mob-spawns.png), [module](review/modules-sheet.png), [suối4×240ms](review/stream-flow.gif).

## Module được giữ

Cây: `flower_tree_small`, `flower_tree_wide`, `flower_tree_leaning`,
`flower_tree_branches`, `flower_tree_bloom`, `flower_tree_ancient`.
Hoa/cỏ: `flowers_white`, `flower_carpet_white`, `flower_carpet_pink`,
`flower_carpet_lilac`, `short_meadow_grass`, `tall_meadow_reeds`, `decor_mushrooms`.
Địa hình: `creek_bank`, `meadow_lip_0/1`, `meadow_lower_cap_0/1/2`,
`meadow_cliff_0/1`, `root_curtain`, `rock_flower_outcrop`.
Cảnh xa: `meadow_ridge_far`, `mist_valley`, `distant_flower_grove`.
Biển: `sign_village`, `sign_bamboo`.

## Tái dựng và kiểm

Chạy từ root repository:

```sh
python3 -B art-source/maps/suong-hoa-nguyen/build.py
python3 -B art-source/maps/suong-hoa-nguyen/build.py --verify
python3 -B -m unittest discover -s art-source/maps/suong-hoa-nguyen -p 'test_map.py' -v
sha256sum -c art/maps/suong-hoa-nguyen/SHA256SUMS
```

Builder kiểm tất cả khóa **trước khi ghi bất kỳ output nào**. Không có initializer
recipe cũ hoặc chế độ tự duyệt lại. `--verify` chỉ đọc và so byte. Panorama được ghép
từ module/tile/layer, không được mở làm đầu vào. Không tạo archive hay bản map thứ hai.

## Dependency và giới hạn

Tham chiếu nguyên trạng ForestKit01; cap/body/strata và helper Map01; trúc và renderer
Map02; nước ForestBridgeStream01; H01/P00; mob53/178. NSO chỉ là nghiên cứu ghi tại
source.md, không có pixel NSO trong map và không cần screenshot NSO để build.

Upper soil vẫn opaque, lower floor độc lập, actor/mob vẽ phía trước; không khoét hang.
Surface/collision là **PROPOSAL**, không tự biến đất thành one-way production.
Unity Jump/Fall, camera, LoS, AI, combat, quest/drop/pickup, respawn và contention
**PENDING_NOT_IMPORTED**. Slug MapId hiện chỉ dùng preview; chưa thêm enum runtime.
