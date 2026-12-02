# Player import — sân thử rừng trúc

Ngày2026-11-12, Task1–2; Codex import/căn bằng Unity Editor API, người duyệt hình tiếp theo: nhóm trưởng.

| Output import | Source master hiện hành | SHA256 |
| --- | --- | --- |
| `VoPhuc/body-atlas.png` | `art/characters/player/vo-phuc/body-atlas.png`, revision8 | `80d31f2a8b4e897ac5023b8bbb4f83f770f553b11754dc7fdae798209379dc13` |
| `Heads/h01-idle.png` | `art/characters/player/heads/h01-idle.png`, head revision10 | `7e3fe24f4077785b5fcd666eb22efd3a09d123ae12bc8450496a8f7f2a375ab4` |
| `Shared/weapon-atlas.png` | `art/characters/player/vo-phuc/weapon-atlas.png` | `22a929c0ad7508edbc10227d5604f208f95578d89ec00e3d83f1697a5c11a034` |

Các bản copy import nguyên byte; một output chỉ import một lần. Task1 expose Idle; Task2 mở thêm P02–P07/P12, front P12 và ba đầu Idle/Action, giữ GUID/fileID sprite cũ. Weapon atlas vẫn chỉ expose hai carry raster262/283, không copy thêm weapon image.

Rect và root(96,164), native top-left offsets lấy từ `art/characters/player/vo-phuc/atlas.json`; H01 từ `art/characters/player/head-anchors.json`. Đổi top-left→Unity một lần, PPU96, Bottom-Center; Body dịchY−28/96 để soleY164 nằm trên root. Head/carry theo correction từng pose; mirror cả VisualRoot một lần. Giữ nhịp Idle500/1000ms đã duyệt cho preview.

Review chạy2026-11-12: Võ Phục metadata revision9 sửa correction X đầu ở P02–P06, biên độ cả vòng≤2 px; catalog Unity đồng bộ từ Art. Các PNG revision8 trong bảng vẫn nguyên byte/hash, không reimport bản sao; Y/Idle/action/carry không đổi.

Trạng thái: imported và kiểm riêng tám composition Idle; chưa nghiệm thu toàn bộ nhân vật. Artwork player có nguồn concept AI đã được duyệt và chỉnh theo provenance gốc tại `art/characters/player/source.md`, `art/characters/player/source/source.md`; task này không generation/vẽ lại. Kiếm/cung là NSO `borrowed-demo`, nguồn/quyền theo `art-source/references/nso/SOURCE.md`; quyền phát hành chưa xác minh. Cần thay hoặc làm rõ quyền trước phát hành; nhóm trưởng theo dõi.


## Task2 — bộ chọn ngoại hình DEV

Bốn bộ Võ Phục/Hắc Giáp/Kim Long/Xích Diệm, ba đầu H01/H04/H05 tại mốc Task2, chỉ import PNG được dùng bởi Idle/Run/Jump/Fall. Catalog `BambooProbeAppearances.asset` giữ sprite refs và top-left offsets từ metadata của `source/build.py`. Quy tắc trang bị và đổi cả bộ thân nằm ở [Art](../../../../../../docs/03-art/art-and-visual-production.md#character-visual-binding). Một clock trong presenter, không nhân clip/controller theo tổ hợp; đổi bộ/đầu/carry không restart phase. 432 render192×192 (4 bộ×3 đầu×9 pose×2 carry×2 hướng) khớp pixel với atlas/metadata nguồn. Không generation hoặc thay pixel.

Các PNG thêm dưới đây giữ nguyên byte; master nằm trong `art/characters/player/`. Body/front còn lại dùng `atlas.json` revision cùng thư mục; anchor đầu revision10. Tình trạng quyền/borrowed-demo và người review theo record trên.

| Import thêm | Source master | SHA256 |
| --- | --- | --- |
| `HacGiap/body-atlas.png` | `hac-giap/body-atlas.png` | `464f2d377e11daa67839a8532318e64ccd0fd2308f1d5483de674bbf74d3db90` |
| `HacGiap/front-atlas.png` | `hac-giap/front-atlas.png` | `435a4a9ce5c011175a669f0d4dac3988de6446c241f54b753333ec6ba344c65b` |
| `Heads/h01-action.png` | `heads/h01-action.png` | `2ad82dfe7ba17e45b84bfe4b2a295cd4a9e37fa22daa53d13cbb2e1823a89715` |
| `Heads/h04-action.png` | `heads/h04-action.png` | `88f3ae7025c57a33ecf10e8d830e8a0ed8949459eb4cff3cef809e2137275b13` |
| `Heads/h04-idle.png` | `heads/h04-idle.png` | `1fedf90df4bd88bd526dffef8cd54a5a806e8dc59e80d788819900f9280e85cf` |
| `Heads/h05-action.png` | `heads/h05-action.png` | `b5e474c5593647c9511f1206b9ab9a54424aa14d5415d1d064fce0a7f7819f54` |
| `Heads/h05-idle.png` | `heads/h05-idle.png` | `d825994e8f8a4138362fcc0c3d5cf25736be160f0b86b844ae1a28c5e07d3cfa` |
| `KimLong/body-atlas.png` | `kim-long/body-atlas.png` | `d2a7ede71f11227f7831f986301c800ec93a17478971461fd45d221ade6ac6bd` |
| `KimLong/front-atlas.png` | `kim-long/front-atlas.png` | `e3d03b1ab0805e6425b402eec9f9d0479912a75e2cc5ca9252daa19a38e49de6` |
| `VoPhuc/front-atlas.png` | `vo-phuc/front-atlas.png` | `c5ddd63a7bf8703fb5dda4a5910a709bdf2ce67bf36ba7a994821477f326c6e8` |
| `XichDiem/body-atlas.png` | `xich-diem/body-atlas.png` | `1baafa04a3faae1a644b657b61023f3064ad2e66c67efa12857b914b739725b3` |
| `XichDiem/front-atlas.png` | `xich-diem/front-atlas.png` | `1d23178a8447a68b00a77bc9adfad3422df26dac2e297498c05e137c57d18348` |


Task4 mở rộng slicing cùng các PNG hiện có tới26 pose/bộ; không import thêm bản PNG trùng. Catalog giữ chín entries movement đầu để tương thích, thêm pose action và sáu mẫu Basic ground/air từ `demo/placements.json` của từng bộ. Action weapon244/252/245/246/301 và hand foreground lấy đúng rect atlas; thứ tự carry/body/head/front/weapon/hand giữ theo Art. Presenter tính offset bằng pivot sprite thực để các slice cũ bottom-center và slice mới không lệch root. Kiểm render288 tổ hợp Task4 được ghi tại [record](../../../../../../docs/04-production/playtest-and-balance.md#bamboo-task4-evidence).

## Bổ sung Hit21 — 2026-11-12

Nhập đúng ba PNG `art/characters/player/heads/h01-hit.png`, `h04-hit.png`, `h05-hit.png` vào Heads, cùng byte/PPU96/Point/uncompressed/no mipmaps. Đây là art có sẵn, không tạo/đổi pixel. Bind `Head.hit` khi pose21; giữ headTopLeft của từng outfit trong atlas.json. P21 không có weapon placement thì ẩn carry, không render ở XY0. Death probe giữ P21/nhấp nháy nhẹ chờ art shadow theo Art owner.

2026-11-30: roster H06 (default), H01, H04. Các số432 render phía trên là bằng chứng Task2 trước thay roster, không phải lượt đo mới. H05 removed from selectable/runtime assets; GUIDs of replaced fragments preserved through Editor move. Head pose coordinates follow current art atlas metadata.
