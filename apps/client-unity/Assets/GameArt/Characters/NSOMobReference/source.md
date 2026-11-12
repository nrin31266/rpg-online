# NSO mob reference — Task 3

Nguồn/recipe/hash: [manifest](../../../../../../art-source/mobs/nso-probe/manifest.json) và [quy trình ráp](../../../../../../art-source/mobs/nso-probe/README.md).

Task3 import `nso-178-poses.png` (5 pose) và `nso-222-poses.png` (15 pose). Đây là PNG pose đã ghép từ fragment NSO, không phải sheet có chữ của study. Giữ PPU96, Point, Full Rect, alpha, no mipmaps/compression và pivot origin chung mỗi bộ; root scale1. Không import thêm raw atlas trùng với output này.

Chỉ dùng trong `Assets/Probes/CharacterBamboo`; không coi reference là artwork production hay tái tạo gameplay NSO.

Lượt Majo bổ sung `impact50-997.png` và `impact50-288.png`, copy nguyên byte từ fragment Art tham chiếu NSO đã có, không thêm atlas trùng; PPU96/Point/FullRect/no compression/no mipmaps, bottom-center. Đây là contact impact Kiếm basic riêng với splash đỏ. Hash/nguồn/reviewer/giới hạn quyền và cách phát tại [source record](../../../../../../art-source/mobs/nso-probe/source.md).


Task4 bổ sung ba output theo [combat manifest](../../../../../../art-source/mobs/nso-probe/combat-manifest.json):222 ranged-body/target-fx và g99-yellow. Hai sheet222 giữ15 pose/PPU96/pivot(294,42) từ đáy; g99 bốn frame14×14/PPU32/cỡ nguồn×3. Tất cả Point/no compression/mipmaps, nguồn borrowed-demo chưa xác minh quyền phát hành; reviewer nhóm trưởng. Body, weapon và aura giữ ở caster, chỉ mảnh FX đã duyệt chuyển tới target; không PNG chữ/grid, không generation. Recipe/verify và nơi dùng ở README nguồn được liên kết bên trên.


Lượt sửa2026-11-13 giữ nguyên PNG, bổ sung binding15 body/15 target-FX vào prefab222 và các scene instance để bãi mới không dùng pose chứa lửa tại caster. Thân thử80%, skill target-FX cùng scale80% và offset theo scale; root/range, player sword impact và splash giữ riêng; target impact bám actor qua recovery, không phát damage. [Tuning và bãi hiện hành](../../../../../../docs/04-production/character-bamboo-probe.md#bamboo-bandit-pockets).
