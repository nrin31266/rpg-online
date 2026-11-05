# Công cụ và sản xuất asset

Owner của lựa chọn công cụ, đường đi file và cách team kiểm mẫu. [Art](../03-art/art-and-visual-production.md) giữ visual contracts; [Playtest](../04-production/playtest-and-balance.md) giữ ca nghiệm thu, không chép lại catalog ở đây.

<a id="bo-cong-cu"></a>

## Bộ công cụ

| Việc | Dùng ngay | Khi nào thêm |
| --- | --- | --- |
| Pixel character, quái, gear, icon | Aseprite đang có; Pixelorama là lựa chọn miễn phí | Chọn một editor nguồn cho từng asset, tránh hai file “master” |
| Concept và sửa tranh | Krita; reference/palette dùng chung | Không cài thêm GIMP/Blender nếu chưa có task cần |
| Generation/sửa có AI | PixelLab web, Aseprite extension và MCP/API | Kết nối theo setup; task có trần credits, không auto-generate lúc build |
| Animation nhẹ | Timeline/tags/onion-skin trong Aseprite; Unity Sprite Editor/Animation preview | Rig/socket/tool export riêng chỉ sau mẫu chứng minh cần |
| Map | Unity Grid/Tile Palette/Tilemap; Extras đã có | RuleTile/custom brush sau room cơ bản; chưa thêm Tiled/LDtk hoặc Map Editor riêng |
| VFX | Unity Particle System và Shader Graph trong URP | Không mua Spine, thêm shader stack hoặc đổi kỹ thuật rig khi A02 còn OPEN |
| UI, font, icon | Unity UI đang có; Krita/Aseprite, Figma khi cần bố cục | Giữ text tiếng Việt đọc được và font/license đi cùng; không chọn UI framework mới vì công cụ thiết kế |
| SFX/music | FFmpeg để inspect/convert, Unity AudioMixer để kiểm mix | Audacity miễn phí khi bắt đầu sửa/thu audio; không mặc định cần FMOD/Wwise |
| QA/profiling | Unity Test Framework, Profiler, Frame Debugger | Memory Profiler/Recorder khi có ca đo/capture cần; không tự cài cả bộ |
| Online | Dedicated + nhiều Client standalone | NGO/Unity Transport, Multiplayer Tools/Simulator tại G-N; backend/DB tại G-D |
| Team asset | Git LFS + `.meta`, Force Text, prefab theo phạm vi | Dùng UnityYAMLMerge đi kèm Editor khi phải resolve, rồi kiểm trong Unity; không coi binary là merge được |

Máy khảo sát ngày 2026-11-05 đã có Unity Hub/6000.5.9f1, Unity CLI, Aseprite build local, Krita, FFmpeg và ImageMagick. Đây là inventory của một máy, không là bảo đảm cho cả team; [setup](setup.md) kiểm từng checkout. Giữ packages đã pin, kể cả nhóm AI/Visual Scripting/Collab hiện có; không gỡ hàng loạt trong task docs/tooling.

Aseprite binary không được phát lại cho cả team: mỗi thành viên dùng quyền hợp lệ hoặc tự build theo EULA; có thể chọn [Pixelorama](https://pixelorama.org/) miễn phí. [Aseprite FAQ](https://www.aseprite.org/faq/), [CLI export](https://www.aseprite.org/docs/cli/), [Krita](https://krita.org/), [Audacity](https://www.audacityteam.org/).

Multiplayer Play Mode là tiện ích tùy chọn trên hệ được package hỗ trợ. [MPPM 2.0](https://docs.unity3d.com/Packages/com.unity.multiplayer.playmode@2.0/manual/index.html) liệt kê Windows/macOS; không dùng làm prerequisite Linux. Standalone nhiều process là đường kiểm chung, và vẫn là nghiệm thu tại G-N/G-D.

<a id="preview-nhan-vat-va-quai-tren-gi"></a>

## Preview nhân vật và quái trên gì

1. **Nhanh nhất, chưa chạy Unity:** Aseprite/Pixelorama xem loop ở tốc độ thật, alpha, chân/pivot quy ước, silhouette, hai hướng và seam giữa các layer. Export contact sheet/GIF vào `artifacts/` để review khi cần. Không cần cài engine khác hay viết web viewer.
2. **Kiểm import:** trong Unity xem sprite slicing, pivot, PPU32, Point filter, compression và scale. `Animation` preview dùng khi clip/rig đã có; không gọi một PNG tĩnh là animation pass. [Importer Aseprite 5.0.3](https://docs.unity.com/en-us/engine/6000.5/manual/packages-list/packages-all/pack-safe/com-unity-2d-aseprite) đã có nhưng pipeline PNG dưới đây là mặc định, tránh import cả source lẫn PNG tạo bản trùng.
3. **Kiểm dùng thật:** sau khi có production base, đặt mẫu vào scene/test fixture dùng đúng camera/timeline, kiểm Left/Right, Sword/Bow, mix Upper/Lower, socket/carry, hit/death và nền đại diện theo P01–P06. Online timing kiểm tiếp tại G-N. Chưa có fixture/runtime thì ghi coverage thiếu.

<a id="duong-di-asset"></a>

## Đường đi asset

```text
brief + reference → PixelLab hoặc vẽ → editable source → preview/sửa
    → PNG được chọn → Unity import + .meta → prefab/definition → acceptance
```

- Editable sources bắt đầu ở `art-source/<nhom>/<asset-id>/` khi task đầu tạo file; Unity PNG ở `apps/client-unity/Assets/GameArt/<nhom>/`. Không tạo cây thư mục rỗng để giả có content.
- Một source master, một PNG được import cho mỗi output; sửa source rồi export đè đúng file. Giữ `.meta` khi rename/move; layout sheet đổi phải kiểm sprite refs. Không export thêm bản “runtime PNG” giống hệt.
- Nguồn pixel giữ cell/pivot theo Art; không trim từng pose hoặc scale lại character để nhét weapon. JSON export từ Aseprite chỉ là metadata presentation, không chứa luật damage/hit authority.
- Tạo `source.md` trong nhóm asset được làm để ghi asset IDs, tác giả/người sửa, công cụ/model nếu biết, source/job ID, references/license và export mapping. Không cần manifest/codegen riêng trước asset đầu.
- Source `.aseprite`/`.kra`/`.psd`, PNG và audio nhị phân theo LFS. Rejects, lượt thử trùng, captures và downloads tạm vào `artifacts/`, không lên repo. Third-party asset chỉ nhập khi đã có nguồn/quyền dùng tương ứng.

Record provenance tối thiểu:

```text
Asset IDs / trạng thái (draft, reviewed, imported):
Tác giả / reviewer / ngày:
Công cụ, model hoặc phiên bản nếu biết:
Source file + PNG export + revision:
Reference URL/asset và quyền sử dụng:
PixelLab job/model/settings/seed nếu tool cung cấp; prompt hoặc brief liên quan:
Đã sửa tay / coverage đã kiểm / phần còn thiếu:
```

Không ghi API key, signed download URL có token hoặc base64 vào record. Artwork AI ghi đúng công cụ/người làm, không gọi là vẽ tay; quyền dùng output không thay việc kiểm reference của bên thứ ba.

## PixelLab

**Quyết định hiện hành:** team dự định mua PixelLab và dùng cả web/Aseprite lẫn MCP/API ngay từ đầu. Tool là nguồn tạo/sửa asset, không quyết định camera, luật game hoặc kỹ thuật modular rig. Account/gói và generation production chưa được nghiệm thu trong đợt setup.

### Chọn gói và quản lý credits

Trước mua, người phụ trách đối chiếu [pricing/account](https://www.pixellab.ai/) và [API models/cost](https://www.pixellab.ai/pixellab-api) với các tác vụ cần: reference consistency, animation, sửa nhiều frame/outfit, kích thước và API/MCP. Giá/quyền theo gói có thể đổi; subscription generations và API credits phải kiểm trong account thực, không suy là một quota chung hoặc mọi endpoint đều có trong gói.

Chỉ mua mức đáp ứng mẫu đầu và quyền API cần dùng; chưa mua năm hoặc sản xuất cả catalog từ ảnh demo. Quyền nhiều người/seat/chia sẻ account phải được vendor xác nhận trước khi dùng chung; không mặc định chia sẻ một password/token là hợp lệ. Một người chịu trách nhiệm ngân sách; credentials không là tài nguyên bàn giao trong Git.

Mỗi task generation ghi trần credits hoặc số lượt, người duyệt và điều kiện dừng. Mặc định **chưa có trần được giao thì không gọi generation**; vẫn inspect tool/job có sẵn được. Chỉ retry trong trần, không gửi lại job chỉ vì timeout/poll chậm. Giữ job ID, kiểm trạng thái job cũ trước khi tạo lại; tải output cần giữ về source/artifacts sớm thay vì coi link vendor là kho lưu trữ lâu dài.

### Mẫu đầu trước sản xuất nhiều

Làm theo [First Art Probe](../03-art/art-and-visual-production.md#first-art-probe): giữ baseline/two-facing/pose contract, mẫu Kiếm và Cung cùng outfit fixtures để kiểm mix; thêm Nấm/Sói, một kit địa hình nhỏ và impact/icon khi đúng task. API có tool mặc định nhiều hướng; đọc schema và chọn output phù hợp side-view, không sinh 4/8 hướng chỉ vì ví dụ vendor. PixelLab tiles/map không tự quyết collision hay topology.

Với mỗi lô, giữ cùng reference/palette/camera/cell/pivot; sửa alpha, anatomy, outline, tay nắm và seam trong Aseprite. Đếm output **dùng trực tiếp / dùng sau sửa / loại**, credits, thời gian sửa/export/import và coverage thiếu. Kết luận từ mẫu đã nhập/kiểm thật; chưa đo thì ghi chưa đo. Một sprite đẹp không chứng minh outfit transfer hoặc cả animation strip đạt.

### Kết nối và quyền sử dụng

[Setup](setup.md#pixellab-web-aseprite-va-mcpapi) chứa cách cài extension và MCP config. MCP/API chỉ gọi endpoint chính thức; tool schemas lấy từ [MCP docs](https://api.pixellab.ai/mcp/docs), không chép ví dụ vendor thành API cố định của dự án. Không đặt key hoặc generation pipeline trong game Client/build.

[Terms cập nhật 2026-10-30](https://www.pixellab.ai/termsofservice) cho phép sử dụng output thương mại theo điều khoản và giữ trách nhiệm đối với nội dung/reference ở người dùng; có giới hạn về training và programmatic access. Đọc terms hiện hành khi mua/dùng, lưu nguồn/ngày kiểm ở provenance. Không gán CC0 chung cho output hoặc cho cả một pack.
