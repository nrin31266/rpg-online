# NSO 178/222 — nguồn ráp cho sân thử Task 3

Hai mẫu reference được nhóm trưởng yêu cầu đưa vào map ngày2026-11-12: **178 Sói xanh** và **222 Đầu lĩnh đạo tặc**. Số178/222 là ID, không phải số frame. Đây chưa là artwork tự vẽ Sương Lang/Đoạt Mạch Tặc hoặc gameplay production.

`export.py` dùng compositor hiện có tại [mob_study.py](../../references/nso/tools/mob_study.py), [manifest nguồn](../../references/nso/mobs/study/manifest.json) và PNG density3. Không render chữ/grid của sheet review vào game. Mỗi pose giữ cùng canvas/origin; không trim, resize hoặc chỉnh màu. Sói5 pose, đạo tặc15 pose, gồm VFX nội tại ở đúng thứ tự ghép. Alpha cleanup của222 theo manifest Art đã có; PNG gốc không sửa.

```sh
python -B art-source/mobs/nso-probe/export.py
python -B art-source/mobs/nso-probe/export.py --verify
```

Export chỉ hai PNG transparent và manifest này; sao chép mỗi sheet đúng một lần vào `Assets/GameArt/Characters/NSOMobReference`. `manifest.json` ghi cell, origin, chuỗi pose và SHA256 nguồn/output. Unity dùng PPU96, Point, Full Rect, no compression/mipmaps, pivot ở origin nguồn; root scale1, mirror toàn hình; Task4 refinement giảm body222 còn0,80 để dùng làm quái thường. Cả hai cùng đơn vị world với player.

Sói Move0–3 theo **corrected-review**, không trộn reaction4;222 Move giữ36 samples và Attack12 samples, B trùng A.100ms/sample là clock review của bộ Art, chưa phải tốc tick/FPS client NSO. Idle222 được nhận diện qua hình. Mode Phản ứng chỉ giữ pose4/10 để soi; chưa triển khai Hit/Death lifecycle, target impact, projectile hoặc damage. Xem [giới hạn nguồn](../../references/nso/mobs/study/README.md).


## Task4 — đạn và FX tách lớp

`combat.py` tái dùng `mob_ranged.boss_layers` và binding đã duyệt: chỉ vùng222 số25/26/27/29/30/31 chuyển tới target, offset root(−144,0) native px; thứ tự mảnh trong từng lớp giữ nguyên. Xuất thêm `nso-222-ranged-body.png`/`nso-222-target-fx.png` cùng canvas/pivot306px cao/origin(294,264), không sửa sheet Task3. `nso-g99-yellow.png` giữ nguyên RGBA14×56 của nguồn, bốn frame14px; PPU32 tái hiện cỡ Sói×3 ở density3/PPU96, không upscale PNG. Manifest/hash bổ sung tại [combat-manifest.json](combat-manifest.json). Mỗi output chỉ có một bản Unity import.

```sh
python -B art-source/mobs/nso-probe/combat.py --verify
```

Trạng thái **borrowed-demo**, nguồn Teamobi/pack local theo manifest gốc; Codex chỉ export/ráp, nhóm trưởng review feel/hình. Chưa xác minh quyền phân phối; chỉ sân thử phi thương mại, cần thay hoặc kiểm quyền trước phát hành. Không generation/credits. Timer release/combat do session quyết; source Java chỉ đối chiếu painter/động tác. Source `nameBS.a(nameGE)` vẽ mobs trước local player; FX/impact ở trên mục tiêu. [Task4](../../../docs/04-production/character-bamboo-probe.md#bamboo-task4) giữ phạm vi dùng và các giới hạn.

Hit splash và shared shadow bổ sung theo [source.md](source.md); [hit-manifest.json](hit-manifest.json) giữ texture density3 và hash. Các giới hạn chưa có lifecycle ở đoạn Task3 chỉ mô tả bản preview ban đầu; runtime hiện hành xem [probe](../../../docs/04-production/character-bamboo-probe.md#bamboo-hit-ai-refinement).
