# Nhân vật NSO gốc — đối chiếu Idle

Ngày2026-11-12; Codex import bằng Unity Editor API, reviewer: nhóm trưởng. Chỉ là reference `borrowed-demo`, không phải player asset Huyền Lộ hoặc artwork tự vẽ. Quyền phát hành chưa xác minh; nguồn/quyền đầy đủ theo `art-source/references/nso/SOURCE.md`.

| PNG import nguyên byte | Source fragment | SHA256 |
| --- | --- | --- |
| `Upper_Default.png` | `art-source/references/nso/assets/fragments/5.png` | `7eb285aaab0d76f48c8ec1fffb7d23e67281978412f785118e4815932c7164d9` |
| `Lower_Default.png` | `art-source/references/nso/assets/fragments/23.png` | `f2eff351cb3318f659276352db4f501474af374cf5b638893c34712333e67fca` |
| `Head23_Idle.png` | `art-source/references/nso/assets/fragments/426.png` | `0df1fb9c6679c8e642f9b378b64402be06970e3a45221a17664855596081ec8c` |

Bộ trắng nguồn upper1/lower0/head23, pose0/1, weapon12/14. Kiếm262 và cung283 reuse sprite refs trong atlas vũ khí đã import; không copy PNG lần hai. PPU96, Point, Full Rect, Bottom-Center, Uncompressed, no mipmaps/Read-Write; không scale, đổi palette, sửa pixel hay correction để khớp Võ Phục.

Offset lấy trực tiếp từ `art-source/references/nso/manifest.json` (poses/parts), theo compositor hiện hành `tools/build.py:actor`: `x=originX+(dx+part.dx)*3`, `y=originY+(-dy+part.dy)*3`, root nguồn(480,600). Thứ tự reference đã duyệt: weapon-back/lower/upper/head. Chỉ mirror VisualRoot; root actor scale1.

Một clip/actor, cùng nhịp review P00=500ms/P01=1000ms với Huyền Lộ để so cạnh nhau. Đây không phải phép đo tick NSO chạy thật. Source P01 nâng upper/head/carry3px, lower đứng yên; Huyền Lộ hạ head/carry1px theo mẫu đã chọn. Pixel NSO dưới cùng nằm3px dưới root nguồn; giữ độ lệch đó để đối chiếu, không tự kéo chân lên bằng bbox. Khác biệt này không phải finding gameplay.

Trạng thái: imported để so hình, tám render Idle kiếm/cung/hai hướng đã đối chiếu RGBA với compositor nguồn. Chưa kiểm pose chạy/đánh, timing gameplay hoặc full reference rig.
