# Setup dự án

Hướng dẫn cài phần mềm, clone dự án và kết nối công cụ. Sau khi cài xong, đọc [quy trình làm việc](workflow.md) và [công cụ/đường đi asset](tooling-and-assets.md).

## Phần mềm cần có

| Phần mềm | Dùng cho | Cài đặt |
| --- | --- | --- |
| Git + Git LFS 3.x | Source và art/audio nhị phân | [Git](https://git-scm.com/downloads), [Git LFS](https://git-lfs.com/); Linux có thể dùng package manager |
| Python 3.10+ | Setup, docs và tooling checks; không có pip dependencies | [Python](https://www.python.org/downloads/); Windows bật Python trong PATH |
| Unity Hub + Editor 6000.5.9f1 | Client và Dedicated trong cùng project | [Unity archive](https://unity.com/releases/editor/archive); mở bằng version trong `ProjectVersion.txt` |
| Editor C# | Sửa script | Dùng IDE đang có; VS Code + C# hoặc Rider/Visual Studio theo quyền sử dụng của thành viên |

Art dùng Aseprite/Krita hoặc Pixelorama theo [bảng công cụ](tooling-and-assets.md#bo-cong-cu). Coding agent và PixelLab không bắt buộc để clone, đọc docs hoặc chạy kiểm tra repo. Kiểm tra Unity Offline không cần backend. Để thử Start Menu Online, dùng API .NET 8 và PostgreSQL 16 theo hướng dẫn bên dưới.

Trong Unity Hub chỉ cài module theo build target thực làm. Linux Standalone và Dedicated Server cần tại gate mạng; Windows build do máy/CI có module phù hợp tạo. Không cài Android/WebGL hoặc toolchain ngoài target này chỉ vì template có sẵn.

## Clone và khởi tạo

```sh
git clone git@github.com:nrin31266/rpg-online.git
cd rpg-online
git lfs pull
python tools/setup_dev.py
python tools/setup_dev.py --check
```

Dùng HTTPS clone nếu chưa cấu hình SSH. Nếu nhánh nền chưa merge vào main, thêm `--branch <nhanh-nen>` vào lệnh clone theo nhánh được bàn giao. Linux có thể gọi `python3`; Windows có thể dùng `py -3`.
Bootstrap chỉ cấu hình Git **local repo** và nối Claude skills, không tự cài phần mềm hệ thống hoặc tải SDK.
Chạy lại an toàn; gặp cấu hình/đường dẫn đã tồn tại khác thì báo lỗi, không ghi đè.

`--check` chỉ đọc: kiểm Git/LFS/Python, hooks, Claude link, skills và Unity Editor đúng vị trí dự kiến. Nếu Editor ở nơi khác, truyền `--unity-editor /duong/dan/Unity` (Windows: `Unity.exe`) hoặc đặt `UNITY_EDITOR_PATH`. Việc tìm thấy executable không chứng minh import/build thành công.

Mở Unity Hub → Add project from disk → chọn `apps/game-unity`. Nếu đã mở repo từ trước, trỏ lại Hub và VS Code vào thư mục mới. Đợi Unity import xong, kiểm tra Console và mở `Assets/Gameplay/Scenes/CombatArena.unity`. Dùng **Regenerate project files** trong External Tools nếu IDE vẫn trỏ tới solution cũ. VS Code dùng `game-unity.slnx`. Giữ nguyên Product Name để tránh đổi đường dẫn dữ liệu Offline và PlayerPrefs.

## Chạy Start Menu Online và Offline

1. Để thử Online trên máy phát triển, chạy `make up` từ thư mục gốc với Docker Compose. PostgreSQL mặc định dùng `127.0.0.1:5433` từ máy phát triển và `postgres:5432` trong mạng Docker. Trên VM Azure, xem [kết nối DBeaver qua SSH](deploy-and-release.md#dbeaver-ssh). Kiểm tra `http://127.0.0.1:5080/health` trả về `database` bằng `ok`.
2. Mở `Assets/Gameplay/Scenes/CombatArena.unity` và bấm **Play**. Chọn **Đổi sang Online** nếu lần trước đã dùng Offline. Đăng ký hoặc đăng nhập, tạo nhân vật và chọn một trong ba kiểu tóc. Dùng **Trước**, **Sau** hoặc phím trái/phải để chuyển nhân vật. Kiểu tóc được giữ theo từng nhân vật.
3. Bấm **Vào game** tại màn chọn để xin vé 60 giây. Khi chưa có máy chủ trò chơi xác nhận, menu giữ nguyên màn chọn. Để chơi cục bộ, chọn **Đổi sang Offline**. Dùng `-offline` hoặc `--offline` để ép chạy Offline, `--online` để ép chạy Online.

**Giới hạn bản thử Offline.** Nút **Chơi tiếp** mở lại hồ sơ nhân vật. Màn chọn có thể hiển thị cấp, phái và khu vực của phiên trước. Khi mở lại ứng dụng và vào làng, phiên chơi bắt đầu từ cấp 1 và Q1. Vàng, đồ và tiến độ nhiệm vụ của phiên trước không được khôi phục. Dùng nhân vật Online để kiểm tra lưu tiến độ qua nhiều lần đăng nhập.

**LAN/WAN.** Client ưu tiên `--api-url`, tiếp theo là biến môi trường `HUYENLO_API_URL`, mặc định là `http://127.0.0.1:5080`. Với Editor, đặt biến môi trường trước khi mở Unity. Khi dùng máy khác, trỏ đến API HTTPS và cấu hình `HUYENLO_PUBLIC_GAME_HOST` cùng `HUYENLO_PUBLIC_GAME_PORT` ở [Docker Compose](../../infra/docker/docker-compose.yml) để vé trả về địa chỉ máy chủ trò chơi mà client truy cập được.

Ca PlayMode `OnlineStartMenuTests.RegisterCreateSelectAndRequestTicketWithoutAssumingAdmission` tạo tài khoản thật. Chỉ chọn chạy riêng ca này khi API mặc định dùng DB thử nghiệm tách biệt. Ca này dùng bridge thử nghiệm để kiểm tra dữ liệu bàn giao và vẫn giữ màn chọn sau khi bắt đầu kết nối.

<a id="kiem-tra-ghi-nho-am-luong"></a>

### Kiểm tra ghi nhớ âm lượng

Âm lượng là cài đặt trên máy đang chơi, dùng chung cho Offline và Online. Máy chưa lưu lựa chọn dùng 100%; giao diện có 0%, 40%, 70%, 100% và nút tắt/bật tiếng giữ nguyên mức đã chọn. Cách lưu và áp dụng được mô tả tại [UI contract](../02-technical/gameplay-runtime.md#ui-contract).

1. Mở `CombatArena`, bấm Play, chọn Offline và vào game. Nhấn **O**, chọn **40%**. Đóng rồi mở lại Cài đặt: nút 40% phải được chọn.
2. Dừng Play rồi chạy lại, hoặc thoát hẳn bản game rồi mở lại. Vào Cài đặt: vẫn 40%, âm thanh giữ cùng mức.
3. Khi đang ở 40%, bật **Tắt tiếng (giữ mức âm lượng)** trong Offline, hoặc bấm **Tắt tiếng** trong Online. Đóng/mở Cài đặt và thoát/mở lại game: vẫn im tiếng, mức 40% vẫn được giữ. Tắt tùy chọn này hoặc bấm **Bật tiếng**: trở về 40%. Chọn trực tiếp 70% cũng phải bật tiếng ở mức 70%. Chọn **0%**, tắt rồi bật tiếng: vẫn 0% theo lựa chọn của người chơi.
4. Với máy chủ thử đang hoạt động, vào Online trên cùng máy: mức âm lượng phải theo lựa chọn Offline. Đổi sang 70%, đăng xuất rồi vào lại hoặc quay về Offline: vẫn 70%, không trở về mức lúc mới vào Online.
5. Đổi bản đồ, dùng bình hoặc chơi âm kỹ năng để nghe kiểm tra âm lượng không giảm thêm khi đổi chế độ. Không dùng kết quả này làm bằng chứng chiến đấu/lưu tiến trình Online đã đạt.
6. Đặt 40% và tắt tiếng. Trong Offline, tại **Khôi phục âm thanh**, bấm **Mặc định**; trong Online, bấm **Mặc định** ở hàng Âm lượng. Phải bật tiếng ở 100%, nút 100% được chọn và trạng thái vẫn đúng sau khi mở lại game. Kiểm tra các tùy chọn giao diện đang dùng vẫn giữ nguyên. Nút này chỉ khôi phục âm thanh.

Trong **Window → General → Test Runner**, chạy `AudioPreferencesTests` ở EditMode và `AudioPreferencesPlayModeTests` ở PlayMode. Các ca dùng khóa PlayerPrefs riêng và khôi phục âm lượng sau kiểm thử; không xóa hồ sơ của người chơi. Chưa chạy thủ công thì ghi **chưa kiểm**, không đánh dấu các bước trên đã đạt.

<a id="kiem-tra-trang-thai-nut"></a>

### Kiểm tra trạng thái nút

1. Vào Offline, mở Hành trang và dùng chuột qua các tab **Hành trang / Thuộc tính / Kỹ năng**. Hover đổi sắc nhẹ, giữ chuột trái trên tab phải có trạng thái nhấn; thả ra và chuyển tab phải giữ đúng nền tab đang mở.
2. Dùng phím mũi tên để chọn nút hành động trong bảng, nhấn **Enter** rồi chờ hiệu ứng nhấn kết thúc. Nút còn được chọn phải giữ ảnh đánh dấu như khi hover. Kiểm tra tiếp ở cửa hàng với tab **Mua / Bán**; mỗi lần xác nhận chỉ thực hiện hành động của nút đã chọn.
3. Trong Play mode, chọn một Button tab trong Hierarchy và tạm bỏ **Interactable** ở Inspector. Nút phải mờ, không kích hoạt bằng chuột hoặc Enter và bị bỏ qua khi điều hướng. Bật lại Interactable để kiểm tra dùng lại được; chỉ đổi giá trị trong phiên Play, không lưu lên scene/prefab.
4. Với máy chủ thử, kiểm tra tương tự các nút lựa chọn trong Tùy chọn Online. Đối chiếu ở tỷ lệ UI 90%, 100%, 115% và ít nhất hai kích thước cửa sổ để đánh giá độ rõ của trạng thái.

Các ca PlayMode có sẵn `OnlineWindowsUseKeyboardAndOnlySubmitIntents`, `ShopNavigationBulkInputAndModalLayoutWork` và `UiWindowsFocusMarkerDevAndEnhanceEffectsWork` kiểm hồi quy thao tác giao diện. Kết quả tự động không thay việc quan sát độ tương phản, bố cục hoặc kiểm phiên Online thật; chưa chạy thủ công thì ghi **chưa kiểm**.

<a id="build-và-chạy-onl-03-trên-linux"></a>
<a id="unity-build"></a>

## Build Client Linux, Windows, macOS và Dedicated Server Linux

Cài Linux Standalone và [Linux Dedicated Server Build Support](https://docs.unity3d.com/6000.5/Documentation/Manual/dedicated-server-build.html) cho Editor trong `ProjectVersion.txt`. Tải Git LFS, đóng Editor và chạy lần lượt ở gốc repo từ cùng revision.

```bash
export HUYENLO_BUILD_DIR="$PWD/apps/game-unity/Builds"
make unity-server
make unity-client
make unity-client-windows  # cần module Windows Build Support (Mono) đúng phiên bản
make unity-client-macos  # Mac Build Support (Mono) cho bản demo M1 Pro
make unity-client-qa  # chỉ cần khi kiểm thử tự động
```

| Lệnh Python tương ứng | Subtarget và phương thức OnlineBuild | Đầu ra bên dưới HUYENLO_BUILD_DIR |
| --- | --- | --- |
| `python3 tools/build_unity.py server` | Server · Server | `Server/HuyenLoServer.x86_64` |
| `python3 tools/build_unity.py client` | Player · Client | `Client/HuyenLo.x86_64` |
| `python3 tools/build_unity.py client-windows` | Player · Client | `ClientWindows/HuyenLo.exe` |
| `python3 tools/build_unity.py client-macos` | Player · Client ARM64 | `ClientMac/HuyenLo.app` |
| `python3 tools/build_unity.py client-qa` | Player · Client với `HUYENLO_SMOKE=1` | `QA/Client/HuyenLo.x86_64` |

Script tìm Editor trong Unity Hub như `tools/setup_dev.py`. Đặt `UNITY_EDITOR_PATH` nếu cài nơi khác. Mặc định đầu ra ở `apps/game-unity/Builds`. Log riêng cho từng lệnh nằm cạnh thư mục đầu ra. Chỉ phát hành thư mục `Client/`, `ClientWindows/`, `ClientMac/` hoặc `Server/` tương ứng, gồm cả dữ liệu và thư viện đi kèm.

`CombatArena.unity` là nguồn dựng map và vẫn chạy Offline. Editor tool xuất tám map gameplay vào `Assets/Gameplay/Scenes/Zones/`, giữ GUID scene khi xuất lại và bỏ qua `zone_sandbox`. Không sửa tay bản xuất. Muốn xuất lại sau khi đổi dependency của prefab, chạy lệnh build Client bằng Unity CLI với `-executeMethod HuyenLo.Probes.Editor.OnlineBuild.Export` rồi build cả hai từ cùng revision.

<a id="lan-world"></a>
### ONL-11 · Hai máy Linux trong cùng LAN

**Người chơi** nhận cả thư mục `Client` có `huyenlo-server.json` đặt cạnh `HuyenLo.x86_64`. Mở game, chọn Online nếu lần trước dùng Offline, đăng ký hoặc đăng nhập tài khoản riêng và vào nhân vật. Nhân vật mới gặp nhau ở Vân Khê Thôn. Chọn người chơi bên cạnh để xem và mời tỷ thí. Nhân vật mới bắt đầu với 0 Vàng. Làm nhiệm vụ, trang bị vũ khí và tích lũy ít nhất 1.000 Vàng mỗi người. Hai nhân vật được chênh nhau tối đa 5 cấp. Xem [luật cược và phí](../01-design/items-and-economy.md#pvp-online) trước khi mời. Đóng Client máy A vẫn để server chạy. Tắt máy A sẽ ngắt thế giới.

**Người vận hành** chuẩn bị một lần trên máy A. Dùng cùng mã nguồn để build Client và Server theo bảng trên. Cài Docker Compose hỗ trợ `!override` và `!reset`, Python 3 và OpenSSL. Chọn IP LAN ổn định của máy A và thay địa chỉ ví dụ bên dưới. Chạy từ gốc repo. Cần có sẵn image và dependencies nếu chuẩn bị ở nơi mất Internet.

```bash
python3 tools/online_world.py --name vankhe --bind 192.168.1.20 --build apps/game-unity/Builds --start --package artifacts/HuyenLo-vankhe.tar.gz
```

- Chuyển gói `artifacts/HuyenLo-vankhe.tar.gz` cho hai máy. Giải nén rồi mở `HuyenLo/HuyenLo.x86_64`. Dùng tên gói mới khi cập nhật. Nếu bỏ `--package`, tự đặt `~/.local/share/huyenlo-worlds/vankhe/huyenlo-server.json` cạnh tệp chạy trong bản Client phát hành.
- Cho phép hai máy truy cập TCP 8443 và UDP 7770 trên mạng riêng. Công cụ không sửa firewall. Kiểm tra hai máy cùng mạng và Wi-Fi cho phép thiết bị liên lạc với nhau. Sao chép Client qua kênh tin cậy, giữ quyền chạy tệp Linux. Chỉ phát hành cấu hình công khai vừa sao chép. Giữ thư mục riêng của server, khóa, bản QA và mọi tệp `DoNotShip` trên máy vận hành.
- Dịch vụ chạy với `restart: unless-stopped`. Docker cần chạy sau khi khởi động máy. Giữ nguyên tên thế giới, volume và thư mục khóa nếu dựng lại. Chờ menu báo sẵn sàng. Nếu báo API, kiểm tra IP, chứng thư và TCP. Nếu chưa sẵn sàng, kiểm tra DB, Dedicated, bản build và phục hồi giao dịch. Nếu đăng nhập được nhưng không vào vùng, kiểm tra UDP. Khi đổi IP hoặc cấp lại chứng thư LAN, phân phối lại cấu hình có dấu vân tay đúng. Không bỏ xác minh TLS.
- Máy chủ Internet dùng `--host` với tên DNS chung của API và UDP, `--cert-dir` trỏ thư mục riêng chứa `leaf.pem` và `leaf.key` cho tên đó, `--bind` là IPv4 của listener. Dùng TLS được hệ điều hành tin cậy. Thay cấu hình công khai khi chuyển đích. Dữ liệu và tài khoản thuộc từng môi trường. Chưa nghiệm thu triển khai cloud.

#### Demo với một máy Linux và một Mac M1 Pro

Máy chủ Dedicated vẫn chạy Linux. Dùng bản Client ARM64 cho Apple Silicon. Máy build cần Mac Build Support (Mono) đúng phiên bản Editor. Lệnh `make unity-client-macos` kiểm tra kiến trúc tệp chạy trong bundle. Xem [thiết lập build macOS của Unity](https://docs.unity3d.com/6000.5/Documentation/Manual/macos-building.html).

Sau khi build cả ba mục `unity-server`, `unity-client` và `unity-client-macos` từ cùng mã nguồn, người vận hành chạy lệnh sau trên Linux. Thay IP ví dụ bằng IP LAN thực tế của máy chủ. Nếu thế giới đã chạy, bỏ `--start`. Chọn đường dẫn tệp mới cho mỗi lần đóng gói.

```bash
python3 tools/online_world.py --name vankhe --bind 192.168.1.20 --build apps/game-unity/Builds --start \
  --package artifacts/HuyenLo-linux.tar.gz --package-macos artifacts/HuyenLo-m1.tar.gz
```

Chỉ chuyển gói M1 cho người dùng Mac. Giải nén và giữ `HuyenLo.app` cùng `huyenlo-server.json` trong một thư mục. Mở ứng dụng bằng Finder. Trên macOS 15 trở lên, cho phép game truy cập mạng cục bộ khi được hỏi. Nếu kết nối lần đầu hết hạn trong lúc chờ cấp quyền, đăng nhập lại. [Apple giải thích về quyền mạng cục bộ](https://developer.apple.com/documentation/technotes/tn3179-understanding-local-network-privacy).

Bản demo nội bộ chưa qua công chứng của Apple. Chỉ mở bản đã đối chiếu nguồn và mã băm với người vận hành. Nếu macOS chặn, xem [hướng dẫn của Apple](https://support.apple.com/guide/mac-help/open-a-mac-app-from-an-unknown-developer-mh40616/mac). Không tắt bảo vệ hệ thống. Hai người đăng nhập tài khoản khác nhau, cùng vào Vân Khê Thôn. Chỉ mời đấu khi mỗi nhân vật có đủ tiền cược và chênh lệch tối đa 5 cấp. Không đưa khóa vận hành hay cơ sở dữ liệu vào thư mục game.

#### Tùy chọn trong game Online

**Bàn phím.** Nhấn Esc để mở menu khi chưa ghim mục tiêu. Dùng mũi tên để chọn, Enter hoặc 1 để xác nhận, Esc hoặc 2 để quay lại. Khi nhập số lượng, dùng Enter để gửi và Esc để hủy. Bấm F/B mở hành trang, C mở thuộc tính, K mở kỹ năng. Dùng Tab hoặc Shift+Tab đổi thẻ trong cửa sổ nhân vật. Online cộng từng điểm bằng nút +1. Gặp Mộc An để mở kho và Bách Luyện để cường hóa, chuyển cấp cường hóa hoặc bán mẫu nhiệm vụ.

**Chọn mục tiêu.** Ngoài cửa sổ, Tab hoặc Shift+Tab chuyển giữa các đối tượng gần nhân vật. Xem tên và máu của mục tiêu ở giữa phía trên màn hình. Dùng E hoặc Enter để tương tác, Esc hoặc 2 để bỏ ghim. Mở **O** để bật hoặc tắt mũi tên cổng độc lập với chỉ dẫn nhiệm vụ. Hai mũi tên xuất hiện tại cổng tương ứng khi cổng vào khung nhìn.

**Âm thanh.** Vân Khê Thôn và Thanh Trúc Viện có hai đoạn nhạc nhẹ kèm tiếng chim. Chuyển sang map quái thì nhạc tắt dần. Các hiệu ứng hành động vẫn phát theo mức âm lượng đã chọn.

Nhấn **Q** để xem bước đang làm. Chọn **Danh sách** để xem Q1–Q12, điều kiện mở, nơi nhận và trả, phần thưởng theo phái. Chọn một dòng chỉ mở thông tin. Dùng **Quay lại** để thao tác với nhiệm vụ đang theo dõi. Q9 tùy chọn có thể làm song song với tuyến chính. Hồ sơ cũ đã đến Q12 mà chưa có Q11 sẽ thấy Q11 ghi **Bỏ qua**. Khoản 320 Vàng của Q5 được ứng khi nhận, 80 Vàng được cộng khi trả.

Nhấn **F11** từ menu hoặc trong game để đổi giữa toàn màn hình và cửa sổ. Cũng có thể nhấn **O** hoặc chọn bánh răng, chọn chế độ hiển thị, dùng nút trừ và cộng để đổi độ phân giải. Ở chế độ cửa sổ có thể kéo cạnh để chỉnh kích thước. Game nhớ kích thước từng chế độ trong cùng lần mở ứng dụng, kể cả khi đổi tài khoản.

Sau khi đăng nhập Online thành công, máy nhớ tên tài khoản gần nhất để điền sẵn khi mở lại game hoặc đăng xuất. Ô mật khẩu luôn trống. Trên máy dùng chung, thay tên nếu cần đổi tài khoản.

Mở **F** để đặt con trỏ vào thẻ Hành trang. Bảng nhiệm vụ nằm bên phải cửa sổ, phía trên thông tin khu vực. Dùng **E** hoặc bấm Hòm Binh Khí khi làm Q2, nhặt Vải Bọc Chuôi sau khi mở hòm. Ở Q11, trụ sáng vàng khi đã đặt ấn. Thông báo phía dưới gom đồ nhặt liên tiếp và ưu tiên lỗi như túi đầy.

Các tùy chọn nhân vật được giữ khi đổi vùng và nối lại phiên, đặt lại khi đăng xuất. Có thể chỉnh tỷ lệ giao diện, âm lượng, bản đồ nhỏ, mũi tên nhiệm vụ và vòng nhặt đồ khi tự săn. Chọn **Phím tắt** để xem các phím trong bản đang chạy.

Tự dùng bình HP, MP và thức ăn mặc định **tắt**. Nếu bật, nhân vật chỉ dùng bình khi chỉ số thấp hơn ngưỡng đã chọn và dùng thức ăn khi hiệu lực cũ đã hết. Các món được trừ từ túi sau khi máy chủ chấp nhận. Không dùng đồ trong kho. Tự hồi tạm ngưng khi tỷ thí. Phím 6, 7 và R vẫn dùng đồ thủ công theo luật hiện có.

Khi món đồ chạm đất, nhìn dấu chọn phía trên món và tên ở thanh mục tiêu. Nhấn **E** hoặc **Enter** để nhặt. Giữ E không nhặt liên tiếp. Bấm vào món đồ hoặc dùng **Tab** / **Shift+Tab** để khóa mục tiêu khác. Nếu món đã chọn ở ngoài tầm nhặt, nhân vật thử đi tới khi có đường. Số giây trên món đồ là thời gian bảo vệ còn lại. Máy chủ kiểm tra lại quyền, khoảng cách và sức chứa của túi.

Khi bật **Tự săn [G]**, nhân vật tìm đồ của mình trong bán kính 3,5 m. Nếu có đường đi an toàn, nhân vật tiến đến món đồ rồi chờ máy chủ xác nhận đã vào tầm 1,5 m mới thử nhặt. Mở túi, cửa hàng, trò chuyện hay xem nhiệm vụ vẫn tiếp tục săn. Hết MP thì chờ hồi. Bấm G, di chuyển hoặc nhảy để ngừng tự săn. Khi gục, vào tỷ thí hay dùng công cụ chẩn đoán đặc biệt, hãy kiểm tra lại chế độ săn. Vòng trong Tùy chọn cho biết phạm vi tìm đồ. Tắt vòng chỉ ẩn phần hiển thị. Món của người khác cần nhặt thủ công khi hết bảo vệ. Nếu túi đầy, dọn chỗ rồi dùng E. Với vật phẩm nhiệm vụ ở xa, xem điểm rơi trong nhật ký **Q**.

Nếu bật **Tự săn** khi nhân vật đang rơi, hãy chờ tiếp đất. Khi quái ở ngoài tầm, máy chủ chọn chỗ đứng trên sàn của bãi săn. Người săn và người đứng xem thấy hiệu ứng khói khi đổi vị trí. Bật F12 để đối chiếu số lần đổi điểm săn với số lần hiệu chỉnh mạnh.

#### Menu DEV công khai (ONL-12)

Mọi tài khoản dùng cùng bản phát hành. Trong Online nhấn **F12** hoặc nút DEV trên HUD để xem FPS, ping, vùng, tick, tọa độ, vị trí dự đoán (xanh) và vị trí đã xác nhận (vàng). Chọn quái để xem HP và vị trí. Khi chưa chọn mục tiêu, bảng tìm NPC hoặc đồ rơi gần nhất trong 10 đơn vị.

Bấm **DEV** trong bảng để mở các tùy chọn. **Esc** đóng menu. Game vẫn chạy trong lúc xem.

- Collider địa hình hiện khung bao các mặt đứng. Tầm đánh màu vàng tính theo chiêu đang chọn. Vùng lan màu tím lấy tâm mục tiêu khi chiêu có thể đánh nhiều mục tiêu. Vùng cam cho biết nơi quái thường có thể phát hiện người mới tới. Địa hình chắn, trạng thái quái và mục tiêu hiện tại vẫn ảnh hưởng kết quả.
- Tốc độ chạy lần lượt là ×1,5 (mặc định), ×2 và ×3 so với tốc độ gốc. Lực nhảy giữ nguyên. Đổi map bằng tên để vào điểm an toàn ngay cả khi chưa mở cổng theo nhiệm vụ. Chỉ có bảy map thường. Luận Võ Đài vẫn dùng luồng tỷ thí và tốc độ chuẩn.
- **Tự chuyển bản đồ** chuyển thẳng sau mỗi 10 giây khi đóng menu. Chọn đích thủ công để dừng. Việc vào map không tự hoàn thành nhiệm vụ. Chuyển vùng ghi checkpoint thật, có thể gặp quái ngay khi tới.
- Bản QA chỉ phục vụ tự động hóa cục bộ. Chạy `python3 tools/check_online_dev.py "$qa" "$logs" --game-port 7770 --headless` với thiết lập DB thử và biến môi trường như [demo Compose](#demo-compose), thư mục log mới và hai dịch vụ game đang chạy.

#### Công cụ vận hành trong thế giới thử riêng

Tạo thế giới thử bằng `--demo` với tên khác. Ví dụ dưới dùng cổng riêng để tránh trùng thế giới chính.

```bash
python3 tools/online_world.py --name buoitest --demo --bind 192.168.1.20 --build apps/game-unity/Builds --https 9443 --udp 9770 --start
lab="$HOME/.local/share/huyenlo-worlds/demo/buoitest"
python3 tools/online_demo.py "$lab/observer.json"
```

Dùng `huyenlo-server.json` trong `$lab` cho bản Client thử. Dùng `gm.json` thay `observer.json` chỉ trên máy vận hành khi cần hỗ trợ. Kênh quản trị chỉ lắng nghe trên loopback máy chủ, mặc định TCP 8444. Cả hai tệp đều chứa khóa riêng. Không gửi chúng cho người chơi.

| Vai trò | Thao tác |
| --- | --- |
| Người chơi | F12 xem FPS, độ trễ, vùng, tick và sai lệch. **Giật** tính mọi lần hiệu chỉnh mạnh. **Trùng đổi điểm săn** đếm số lần trong đó bản tin xác nhận cũng ghi nhận server vừa đưa nhân vật đến vị trí săn mới. Khi thử nhảy thủ công, tắt Tự săn và so sánh hai bộ đếm trong cùng một vùng. Mở **Báo lỗi**, ghi thao tác, kỳ vọng và hiện tượng. **Lưu trên máy** ghi tệp vào `Reports` trong thư mục dữ liệu Unity. **Lưu và gửi mã** yêu cầu đánh dấu ở server. Gửi mã cho người vận hành. Mô tả ở lại trên máy. |
| Người chơi | F12 trên mọi bản Client có vạch xanh vị trí dự đoán và vạch vàng ở tick server đã xác nhận, mục tiêu, hồi chiêu và kết quả thao tác. Hai vạch có thể cách nhau khi đang chạy vì độ trễ. |
| Quan sát | Enter cập nhật, `a` xem tất cả. Nhập ID để xem phiên và giao dịch. Dán mã báo lỗi để tra 100 báo cáo gần nhất từ lúc API khởi động. Đối chiếu nhân vật, phiên, vùng và tick nếu trùng mã. |
| GM demo | Chỉ dùng `safe` khi nhân vật kẹt ngoài làng. Kiểm tra ID, tên, phiên, vùng, trạng thái và số dư. Xem trước, nhập lý do và xác nhận lại ID. Khi mất phản hồi, dùng `retry` với đúng mã cũ. Đợi trạng thái `committed` rồi kiểm tra vị trí và tiến trình. |

**Khi bị giật lúc nhảy**, mở F12 và chọn **Báo lỗi → Lưu và gửi mã** ngay sau khi gặp lỗi. Có thể bổ sung mô tả rồi bấm **Lưu trên máy**. Dữ liệu trên máy chủ demo tính tới lúc nhận mã, tối đa 10 giây trong lần vào vùng hiện tại. Bảng tóm tắt các mốc rời đất, nhảy trên không, tiếp đất và đổi điểm săn. Nhấn `d` để xem từng mẫu cách nhau 5 tick (0,1 giây). Xem độ cao Y, vận tốc dọc Vy, tiếp đất, số lần nhảy trên không và lượt đổi điểm săn. Đối chiếu ACK và tick với tệp trên máy người chơi. Chuyển vùng hoặc kết nối lại bắt đầu chuỗi mẫu mới. Khi API đã khởi động lại, log `REPORT id=` còn giúp tìm mốc thời gian nếu log vẫn được lưu.

**Tiến trình demo** dùng luật của game. Người chơi làm nhiệm vụ, kiếm Vàng, nhận trang bị và chọn phái trong game. Nếu cần trình diễn PK, dùng hai nhân vật đã chơi tới điều kiện tỷ thí và có đủ tiền cược. GM không cấp Vàng, vật phẩm, cấp độ, phái hoặc hồi HP/MP. Gỡ kẹt giữ nguyên tiến trình, HP và MP. Người quan sát chỉ có quyền đọc.

<a id="demo-compose"></a>
### Demo Online trong bốn cửa sổ

Dùng Docker Compose v2 trên Linux x86_64. Build Server và Client như trên từ cùng commit. Với Docker Desktop, cho phép chia sẻ thư mục build. Chỉ mount thư mục `Server` ở chế độ đọc. Giữ quyền thực thi của binary và quyền đọc thư viện cho UID 10001.

Từ gốc repo, sau khi build lần đầu, chạy lệnh sau trong `infra/docker`.

```bash
cd infra/docker
docker compose up -d
docker compose ps
```

Chờ **cả ba** dịch vụ `healthy`. PostgreSQL 16 lên trước, API .NET 8 trả thành công ở `/health`, Dedicated nạp tám vùng và phục hồi đồ rơi. Nếu chưa sẵn sàng, dùng `docker compose logs --tail=80 backend dedicated`. Kiểm tra cổng, thư mục mount, khóa nội bộ, `WORLD_READY zones=8` và `ECONOMY_READY`. Nếu thay đổi image, chạy `docker compose up -d --build --wait` (hoặc `make demo` từ gốc). Khi thay binary Unity, dừng Dedicated trước khi build rồi khởi động lại dịch vụ.

Mở terminal khác tại gốc repo. Ví dụ sau chạy bốn Client Linux trên cùng máy. Di chuyển mỗi cửa sổ vào một góc, đăng nhập bằng tài khoản khác nhau và chọn bốn nhân vật riêng. Trên Windows dùng `ClientWindows/HuyenLo.exe` với cùng tham số.

```bash
build="${HUYENLO_BUILD_DIR:-$PWD/apps/game-unity/Builds}"
for i in 1 2 3 4; do
  "$build/Client/HuyenLo.x86_64" --online --api-url http://127.0.0.1:5080 \
    -screen-fullscreen 0 -screen-width 800 -screen-height 450 -logFile "$build/client-$i.log" &
done
```

- Với bốn tài khoản mới, kiểm tra kiểu tóc, di chuyển, chat và tách vùng. Chuẩn bị trước nhân vật đủ cấp, kỹ năng, Vàng, đá, trang bị và mốc nhiệm vụ cho [các chặng sau](../04-production/online-handoff-and-backlog.md#demo-four). Dùng các nhân vật riêng cho Q6 và cuối game. Đừng sửa dữ liệu thật để nhảy tiến trình.
- Mặc định chỉ mở loopback. Cổng host là 5433 TCP cho DB, 5080 TCP cho API và 7770 UDP cho game. Dedicated gọi API qua relay loopback trong container vì Unity giới hạn HTTP. Relay chỉ chuyển tới `backend:5080` trong mạng Compose. Khi đổi cổng game công bố, cổng trong container vẫn là 7770.
- Tùy chỉnh bằng `infra/docker/.env` theo [mẫu](../../infra/docker/.env.example). Giữ `HUYENLO_SERVER_ID` ổn định cho cùng thế giới. Đặt khóa JWT, mật khẩu DB và khóa nội bộ ngẫu nhiên riêng **trước lần tạo DB đầu tiên**. Chỉ dùng giá trị mặc định để thử cục bộ. Với nhiều máy, dùng mạng thử cô lập, đặt `HUYENLO_BIND_ADDRESS` và `HUYENLO_PUBLIC_GAME_HOST` theo IP máy chủ, giới hạn truy cập bằng firewall và cung cấp URL HTTPS qua reverse proxy cho Client. Không đưa bí mật vào Client.
- Thoát Client rồi dùng `docker compose down` để giữ volume DB và nhật ký potion. Tránh `down -v` và `make db-reset` khi cần giữ dữ liệu. Để cô lập QA, chọn tên dự án Compose riêng và ba cổng host còn trống. Đặt `HUYENLO_BUILD_DIR` tuyệt đối nếu đầu ra khác mặc định.
- `make up-db` chỉ bật DB, `make up` bật DB và API. Dùng các lệnh đó khi phát triển với Dedicated chạy ngoài Docker. Tắt Dedicated trong Compose trước để tránh trùng cổng.

### Chạy lại ONL-10 trên Linux

Dùng **DB thử riêng** và bản `make unity-client-qa`. Đặt `HUYENLO_INTERNAL_SECRET` từ cấu hình thử trong shell, đặt `HL_TEST_API_PORT` cùng cổng host API, ví dụ 5080. Công cụ chỉ gọi API trên loopback. Không dùng dữ liệu thật. Bốn cửa sổ cần X11, `xdotool`, màn hình từ 1600×900 và đủ RAM cho bốn tiến trình. Đóng Editor trước khi chạy.

```bash
export HL_TEST_API_PORT=5080
qa="${HUYENLO_BUILD_DIR:-$PWD/apps/game-unity/Builds}/QA/Client/HuyenLo.x86_64"
logs="$(mktemp -d)/demo"
make up
docker compose -f infra/docker/docker-compose.yml stop dedicated
python3 tools/check_online_demo.py "$qa" "$logs" --game-port 7770 --case prepare
make demo
python3 tools/check_online_demo.py "$qa" "$logs" --game-port 7770 --paced
```

`prepare` tạo một vật phẩm hết bảo hộ trước khi Dedicated nạp thế giới. Chạy thử trong 30 phút kể từ lúc chuẩn bị. Đổi `--game-port` nếu thay cổng UDP công bố. Dùng thư mục log mới và thế giới còn Boss cho lượt tiếp theo.

| Chặng | Cách kiểm thử |
| --- | --- |
| `meet` | Bốn nhân vật mới, xem thông tin, chat, giữ ↓ trên cầu, tách 2+2. |
| `boss` | Bốn Cung cấp 20 có trang bị chuẩn bị sẵn, đi từ điểm an toàn tới Boss, đánh chung và kiểm tra điểm Hành Trình. |
| `economy` | Hai người tranh một vật phẩm, mua bình, đổi giáp, nâng kiếm rồi trang bị lại. |
| `school` | Nhân vật đang ở mốc Q6, chọn Kiếm, học kỹ năng, đóng và đăng nhập lại. Một Client khác mất phản hồi UDP 5 giây. |
| `duel` | Một cặp đấu có cược và hai người ở Sương Hoa Nguyên. Kiểm tra kết quả, Vàng, điểm Hành Trình, HP/MP khi tự về làng. |

Mỗi chặng dùng bốn tiến trình Unity mới. Công cụ đăng ký tài khoản thử qua API và chuẩn bị mốc cần thiết qua API nội bộ trước khi đăng nhập. Nó không đo thời gian cày từ cấp 1. `--paced` dành tối thiểu hai phút mỗi chặng. Bỏ cờ để chạy nhanh hoặc chọn `--case` theo bảng. Thêm `--headless` để kiểm tra giao thức, không dùng kết quả đó thay cho kiểm tra hình ảnh.

### So dữ liệu trước và sau khi dựng lại

Dùng cùng dự án Compose thử nghiệm, thoát tất cả Client, chờ hết phiên và trận đấu. Ở gốc repo, chạy bằng Bash. [Truy vấn chỉ đọc](../../tools/online_demo_snapshot.sql) trả số dòng và SHA-256 cho mỗi nhóm dữ liệu. Truy vấn bỏ qua vé, phiên tạm thời và vật phẩm chưa nhặt có thể hết hạn tự nhiên.

```bash
(
  set -eu
  out="$(mktemp -d)"
  compose() { docker compose -f infra/docker/docker-compose.yml "$@"; }
  snapshot() {
    compose exec -T postgres sh -c 'psql -XAtq -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB"' \
      < tools/online_demo_snapshot.sql
  }
  snapshot > "$out/before"
  compose down
  compose up -d --wait
  snapshot > "$out/after"
  diff -u "$out/before" "$out/after"
)
```

Nếu có chênh lệch, giữ lại DB và log để điều tra. Sau đó đăng nhập lại và kiểm tra túi, kho, nhiệm vụ và Vàng trong game.

### Chạy Dedicated ngoài Docker

1. Đặt `HUYENLO_INTERNAL_SECRET` qua môi trường cục bộ cho Backend và Dedicated. Kiểm tra biến cấu hình trong Compose. Chạy `make up` và kiểm tra `/health`. Không đưa secret vào tham số lệnh hay bản Client.
2. Chạy `"$HUYENLO_BUILD_DIR/Server/HuyenLoServer.x86_64" -batchmode -nographics -logFile /tmp/hl-server.log`. Chờ dòng `WORLD_READY zones=8`. Tugboat dùng UDP 7770, đổi bằng `HUYENLO_GAME_PORT` và đặt `HUYENLO_PUBLIC_GAME_PORT` tương ứng trên Backend.
3. Mở hai tiến trình `env -u HUYENLO_INTERNAL_SECRET "$HUYENLO_BUILD_DIR/Client/HuyenLo.x86_64" --online` với hai nhân vật khác nhau. Sau khi máy chủ xác nhận, dùng phím trái/phải, lên hoặc Space để nhảy, xuống để chìm, Esc để thoát phiên. Đi tới mép đông Vân Khê Thôn để chuyển sang Sương Hoa Nguyên. Xác minh người còn lại vẫn ở Vân Khê Thôn. Chạy Client với `-offline` để kiểm chứng đường chơi cũ.
4. Dùng mạng thử nghiệm cô lập. HTTP loopback và Tugboat trong cấu hình thử này chưa phù hợp để truyền vé trên mạng công cộng.

### Chạy kiểm thử hai Client thật

Dùng riêng một Backend cùng PostgreSQL thử nghiệm trống, với địa chỉ game trỏ về Dedicated thử nghiệm. Các lệnh này tạo tài khoản và nhân vật. Đặt `HL_TEST_API_PORT` bằng cổng HTTP loopback của API đó và cấp `HUYENLO_INTERNAL_SECRET` tương ứng cho lệnh kiểm Lease. Dùng `make unity-client-qa` để bật điều khiển tự động.

```bash
python3 tools/check_online_zones.py --leases
python3 tools/check_online_zones.py "$HUYENLO_BUILD_DIR/QA/Client/HuyenLo.x86_64" /tmp/hl-pair
```

Thêm `--headless` sau thư mục log để dùng hai Client Linux tắt đồ họa. Dùng thư mục mới cho mỗi lượt. Hai tiến trình đăng nhập bằng API, xin vé và sử dụng cùng bridge, FishNet và cổng như khi chơi. Sau khi cả hai thoát, trình thử mở lại Client B để kiểm tra vị trí khôi phục tại SafeAnchor. Kiểm tra log `stay.log`, `walk.log`, các dòng `ADMIT`, `RELEASE` của Server và bản đồ đã lưu. Ca này tự gửi input, không thao tác chuột trên Start Menu. Chạy thêm các PlayMode test `ZoneIsolationTests`, `BambooProbeMotorTests`, `MapJourneyTests.OfflineStartMenuValidationCreateSelectAndProfileNameWork`, `MapJourneyTests.FreshSword` và `MapJourneyTests.FreshBow`.

## ONL-04 — Kiểm tra người chơi cùng map

Dùng bản Client và Dedicated cùng revision theo [hướng dẫn build](#unity-build). Với hai tài khoản khác nhau, cho A và B đi về hai phía để tách khỏi điểm xuất hiện chung. Đối chiếu tên, kiểu tóc và chuyển động từ cả hai cửa sổ. Dùng Tab để đổi mục tiêu hoặc nhấn vào người chơi. Khi đã chọn, nhấn E, Enter hoặc **Xem thông tin**. Nhấn 2 hoặc Esc để đóng. Esc khi không chọn ai sẽ ngắt phiên.

- Thử cả Online và Offline. Dùng A/D hoặc ←/→ để đi. A chỉ đi trái. Dùng E hoặc Enter để đánh hay tương tác. Dùng W, ↑ hoặc Space để nhảy. Giữ phím hoặc thả rồi nhấn lại để nhảy nhịp hai. Thử giữ W rồi nhấn Space đồng thời để kiểm tra không phát sinh lần nhấn mới.
- Trên cầu gỗ ở Vân Khê Thôn, nhấn S hoặc ↓ và kiểm tra nhân vật vẫn đứng trên sàn. Ra mặt nước rồi giữ phím để chìm. Kiểm tra người kia vẫn đứng trên cầu. Trong ô chat, gõ WASD và dấu cách rồi đóng bằng Esc. Nhân vật phải đứng yên và không tung chiêu.
- Cho B qua cổng đông khi A đang xem B. Bảng thông tin và mục tiêu trên A phải biến mất. Cho A đi theo và kiểm tra mỗi người chỉ thấy một bản của người kia. Khi quay lại, kiểm tra camera không vượt ra ngoài biên map.
- Dùng bản QA và Backend riêng như phần trên. Lệnh sau tạo ba tài khoản, chạy ba tiến trình Unity, đăng nhập lại một nhân vật và dùng proxy UDP loopback riêng cho từng Client. Thay 17770 bằng cổng Dedicated thực tế. Thư mục log phải chưa tồn tại.

```bash
HL_TEST_API_PORT=15080 python3 tools/check_online_players.py "$HUYENLO_BUILD_DIR/QA/Client/HuyenLo.x86_64" /tmp/hl-players --game-port 17770 --network
```

Thêm `--headless` để tắt đồ họa. Với `--network`, proxy đặt trễ hai chiều tổng cộng 50, 100 và 200 ms, kèm tỷ lệ bỏ gói mỗi chiều 0%, 2% và 5%. Kiểm tra tiến độ di chuyển và sai lệch tọa độ giữa hai máy khi đứng yên. Đây là mô phỏng có kiểm soát trên một máy. Đánh giá cảm giác điều khiển và hình ảnh cần chạy thêm bản có đồ họa.

## ONL-05 — Kiểm tra chiến đấu chung

Build lại cả Dedicated và Client cùng revision. Khởi động Backend để áp dụng migration V002 trước khi chạy Dedicated. Dùng hai nhân vật đã trang bị vũ khí, qua cổng đông Vân Khê Thôn tới Sương Hoa Nguyên và bấm vào cùng một Nấm Yêu. Nhấn **E** hoặc **Enter** một lần để đánh một lần. Nếu thiếu một đoạn ngắn, nhân vật thử bước đến tầm đánh trên cùng nền. Di chuyển tay hoặc nhảy để hủy. Giữ E không lặp đòn khi đánh quái. Phím **3–5** chọn chiêu đã học, **1–2** dùng ngay chiêu tương ứng nếu đã mở khóa. Kiểm tra thanh HP mục tiêu, hồi chiêu, MP và thưởng trên từng cửa sổ.

- **F** mở Hành trang. Từ tab, nhấn ↓ để vào lưới, dùng mũi tên để chọn ô. Nhấn **E**, **Enter** hoặc **1** để thực hiện. Từ ô có đồ, nhấn **Tab** để vào hàng lệnh, ←/→ để chọn Tách hoặc Hủy nếu có, ↑ để về ô. **Tab** trên tiêu đề và **Shift+Tab** chuyển thẻ. Trong cửa hàng, dùng ←/→ trên tiêu đề hoặc Tab để đổi Mua/Bán. Chọn món, xác nhận rồi nhấn → để mua hoặc bán nhiều. Khi nhập số lượng, dùng phím số để nhập, Enter để gửi và Esc để quay lại. Ngoài ô nhập, **2** cũng quay lại.
- G mở Thiên Biến Lệnh hoặc dừng tự săn trong Online. T bật tự đánh và tiếp cận, Shift+T bật tự đánh tại chỗ. Chọn loài, bật ưu tiên Linh Biến hoặc tắt để bỏ qua. Di chuyển tay để ngừng săn. M mở bản đồ. Bật **Thông tin khu vực** trong **O** để xem số quái còn sống. Boss và Bù Nhìn chỉ nhận đòn thủ công.
- Dùng nhân vật thử đã học chiêu Kiếm và Cung để kiểm tra sát thương lan, Bỏng, Đóng Băng và Làm Chậm Boss. Nhân vật mới chỉ có đòn cơ bản. Chọn tài khoản thử riêng vì nhân vật gục vẫn giữ HP bằng 0 khi đăng nhập lại. Luồng hồi sinh thuộc ONL-09.
- Với bộ dịch vụ loopback riêng, khởi động Dedicated mới, dùng Client QA như ONL-04. Chừa bãi quái đầu tiên cho bài kiểm tra. Chọn thư mục log chưa tồn tại. Lệnh sau kiểm tra hai người cùng đánh, người thứ ba vào muộn, hồi sinh và từ chối lệnh thuộc đời quái cũ.

```bash
HL_TEST_API_PORT=15080 python3 tools/check_online_combat.py "$HUYENLO_BUILD_DIR/QA/Client/HuyenLo.x86_64" /tmp/hl-combat --game-port 17770 --headless --network
```

## ONL-06 — Túi, đồ rơi và bình hồi phục

Chạy API để áp dụng V003 trước khi mở Dedicated. Mỗi Dedicated cần một `HUYENLO_SERVER_ID` ổn định và một thư mục `HUYENLO_POTION_DIR` riêng, có quyền ghi, giữ nguyên qua các lần khởi động. Mặc định là `Dedicated/potions` dưới `Application.persistentDataPath`. Với container, gắn ổ lưu bền vào đường dẫn này. Chỉ một tiến trình được ghi. Không xóa file `.debit` khi gặp lỗi. Kiểm tra kết nối tới đúng DB, mã Server và log đối soát. Chờ cả `WORLD_READY` và `ECONOMY_READY` trước khi đăng nhập. Xem [POT-01](../02-technical/online-and-persistence.md#potion-durability).

- Nhấn **B** hoặc **I** để mở túi. Chọn một ô để xem, tách, dùng, mặc hoặc hủy cả ô. Chọn Xếp túi để gộp các ô tương thích.
- Bấm vào tên đồ rơi hoặc nhấn **E** gần món đồ khi không chọn người chơi. Đứng trong 2 m quanh NPC và nhấn **E** để mở cửa hàng. Bán ở tab Túi. Gửi hoặc rút kho tại Mộc An. Cường hóa và chuyển giao tại Bách Luyện. Kiểm tra phí và món nguồn trước khi xác nhận.
- **6** dùng bình HP, **7** dùng bình MP, **8** dùng thức ăn. Máy chủ xử lý hồi phục trước sát thương mới trong tick. Thức ăn có hạn 30 phút tính từ khi dùng. Hạn này vẫn trôi sau khi thoát. Đăng nhập lại trong thời hạn sẽ tiếp tục hồi mỗi giây, không cộng bù thời gian vắng mặt.

### Kiểm tra bằng Client QA Linux

Dùng API và PostgreSQL thử nghiệm riêng trên loopback. Đặt `HUYENLO_INTERNAL_SECRET` cho tiến trình kiểm thử. Công cụ bỏ biến này trước khi mở Client. Thư mục thử nghiệm chứa tài khoản tạm, không đưa vào Git hay bản phát hành.

```bash
export HL_TEST_API_PORT=15080
qa="$HUYENLO_BUILD_DIR/QA/Client/HuyenLo.x86_64"
logs="$(mktemp -d)/economy"
# Dừng Dedicated thử nghiệm trước khi tạo nhân vật và đồ rơi.
python3 tools/check_online_economy.py prepare "$qa" "$logs" --game-port 17770
python3 tools/check_online_hunt_loot.py "$qa" "$logs/hunt" --game-port 17770 prepare
# Mở Dedicated mới, chờ ECONOMY_READY.
python3 tools/check_online_economy.py run "$qa" "$logs" --game-port 17770 --headless
python3 tools/check_online_hunt_loot.py "$qa" "$logs/hunt" --game-port 17770 --headless run
# Khởi động lại API và Dedicated với cùng DB và thư mục đối soát.
python3 tools/check_online_economy.py verify "$qa" "$logs" --game-port 17770 --headless
```

Bỏ `--headless` ở bước `run` để kiểm tra đồ họa. Dữ liệu thử cấp 20 gồm áo +3 và +7. Công cụ kiểm tra phí mỗi lần thử và so sánh toàn bộ ID, vị trí, số lượng, cấp cường hóa, binding, Vàng và revision sau khi đăng nhập lại. Hai món tranh nhặt được tạo trước khi Dedicated khởi động để luôn có cùng điều kiện FFA.

Tại Mộc An, chọn **Nghỉ ngơi** trong hội thoại hoặc trong **Kho đồ**. Bài thử kiểm tra hồi đầy HP và MP hai lần liên tiếp, giữ nguyên Vàng và vật phẩm, từ chối khi đứng ở lò rèn và kiểm tra lại HP và MP sau khi đăng xuất rồi khởi động lại dịch vụ.

## ONL-07 — Nhiệm vụ và thuộc tính

Chạy Backend để áp dụng V004 trước khi bật Dedicated. Dùng Client và Dedicated cùng revision. Xem [tuyến Online P0](../01-design/quests-and-narrative.md#online-p0).

- **Q** hoặc **C** mở sổ nhiệm vụ và bảng cộng điểm. Đến gần NPC để nhận, thỉnh giáo, nhập phái và trả nhiệm vụ. **E** vẫn mở dịch vụ mua bán, kho và rèn.
- **J** xem điểm Hành Trình, tiến độ ba chương và mục tiêu hiện tại. Mục **Phiên này** ghi số lần hạ quái được tính điểm, trả nhiệm vụ, kết chương và thắng tỷ thí. Số trong ngoặc là điểm mỗi lượt. Đổi vùng và nối lại phiên giữ nguyên thống kê. Đăng nhập mới bắt đầu đếm lại và giữ tổng điểm đã lưu. Mở danh sách trong **Q** để xem điểm khi trả từng nhiệm vụ. Điểm Hành Trình được tính riêng với Vàng.
- Học bí kíp từ túi. Khi đủ điều kiện Q6, tháo kiếm cũ rồi đến đúng sư phụ để chọn phái. Bình MP dùng khi thiếu Linh lực.
- Đồ nhiệm vụ chỉ hiện cho chủ nhân. Sau 60 giây, quay lại tọa độ trong sổ và chọn **Hiện lại đồ ở nguồn**. Dọn ô trống trước khi nhặt. Thoát game hoặc đổi vùng vẫn giữ quyền nhận.

Trên cụm thử nghiệm riêng của ONL-06, lệnh đầu tạo hai nhân vật mới, đi từ Q1 đến giá vật dụng Q2 và kiểm quyền nhặt, hết hạn, nhận lại, trả Q2. Lệnh thứ hai dùng API nội bộ để dựng các mốc kiểm riêng từ Q2 đến Q12, cần `HUYENLO_INTERNAL_SECRET` trong môi trường. Dùng thư mục log mới cho mỗi lần chạy. Bỏ `--headless` để xem giao diện.

```bash
HL_TEST_API_PORT=15080 python3 tools/check_online_quests.py "$HUYENLO_BUILD_DIR/QA/Client/HuyenLo.x86_64" /tmp/hl-quests --game-port 17770 --headless
HL_TEST_API_PORT=15080 python3 tools/check_online_quest_saves.py "$HUYENLO_BUILD_DIR/QA/Client/HuyenLo.x86_64" /tmp/hl-saves --game-port 17770 --headless
```

## ONL-08 — Chat bản đồ và tỷ thí

Khởi động Backend để áp dụng V005 trước khi bật Dedicated. Client và Dedicated cần cùng bản build. Quy trình này chỉ áp dụng cho Online.

- **H** mở bảng chat của vùng hiện tại. **Enter** gửi tin khi bảng chat đang mở. **Esc** đóng bảng. Chuyển vùng sẽ xóa các tin gần đây.
- Ở Vân Khê Thôn, bấm tên người chơi hoặc **Tab** rồi chọn **Tỷ thí [V]**. Cũng có thể đến gần Hạo Vũ, mở **Q** rồi chọn đối thủ. Kiểm tra [mức cược và phí](../01-design/items-and-economy.md#pvp-online) trước khi nhận lời.
- Trong đài, hai người đứng đối xứng và quay mặt vào nhau. Trong 10 giây đếm ngược, cả hai đứng yên. Khi bắt đầu giao đấu, di chuyển bằng mũi tên hoặc WASD, nhảy bằng Space. Dùng **3–5** để chọn chiêu đã học rồi giữ **E** để đánh. Phím **6/7** dùng bình HP/MP. Chọn **Về thôn** sau khi có kết quả. Người đã nhận Q9 và đủ điều kiện trả riêng ở Hạo Vũ.
- Cụm thử nghiệm cần database riêng. Dùng cùng biến môi trường và Client QA như ONL-07. Lệnh chat tạo ba nhân vật mới. Hai lượt PvP tạo dữ liệu cấp 17 qua API nội bộ và chạy bốn tiến trình mỗi lượt. Dùng thư mục log mới, dùng `--render-one` thay `--headless` để chụp giao diện trên một Client trong lượt PvP.

```bash
export HL_TEST_API_PORT=15080
qa="$HUYENLO_BUILD_DIR/QA/Client/HuyenLo.x86_64"
python3 tools/check_online_chat.py "$qa" /tmp/hl-chat --game-port 17770 --headless
python3 tools/check_online_pvp.py "$qa" /tmp/hl-duels --game-port 17770 --headless --expiry --disconnect
python3 tools/check_online_pvp.py "$qa" /tmp/hl-draw --game-port 17770 --headless --draw --potions --blackout
```

## ONL-09 — Nối lại phiên và kiệt sức

Dùng Client và Dedicated cùng revision. Gói đồng bộ đã thay đổi. Khởi động Backend mới trước Dedicated, giữ PostgreSQL 16 cùng schema V005. Hai API mới chỉ dành cho Dedicated. Xem [quy tắc phiên và khôi phục](../02-technical/online-and-persistence.md#profile-authority).

- Khi đứt mạng tạm thời ngoài đài, giữ nguyên cửa sổ game để tự nối lại. Thời gian phát hiện nằm trong 15 giây. Nhân vật vẫn chịu sát thương. Bấm Esc nếu muốn quay về chọn nhân vật. Mở game mới phải chờ phiên cũ đóng.
- Nếu tự nối lại khi vẫn đang chơi, đối chiếu dòng `RECONNECT started` ở Client với `GRACE` của nhân vật trên Dedicated. `reason=silence` là Client hết thời gian chờ phản hồi, `reason=transport` là kết nối đã đóng. `silent` ghi số giây từ tín hiệu hợp lệ gần nhất ở mỗi bên, `ack` là mốc lệnh di chuyển server đã xử lý. Các mốc này giúp khoanh vùng, chưa đủ kết luận lỗi đường truyền.
- Khi kiệt sức, dùng ←/→ để chọn hồi phục tại chỗ bằng Hồi Sinh Phù, về thôn hoặc quan sát. Bấm **Enter** hoặc **1** để xác nhận. **Esc** hoặc **2** chuyển sang quan sát, **1** hoặc **R** mở lại lựa chọn. Các lựa chọn này chỉ xuất hiện ngoài trận PvP.
- Chạy bằng tài khoản thử trên database riêng. Dùng các biến môi trường và Client QA như ONL-08. Lệnh đo tải trên Linux đọc CPU và RSS từ PID của tiến trình Dedicated. Đặt `HUYENLO_TICK_STATS=1` trước khi bật Dedicated để kiểm tra thành phần scene và ghi p95, p99 thời gian mô phỏng mỗi 250 tick. Gán `dedicated_pid` bằng PID của tiến trình Unity Server.

```bash
# Tạo một chồng hai bình trên database thử trước khi khởi động Dedicated.
python3 tools/check_online_recovery.py "$qa" /tmp/hl-lost --game-port 17770 --case prepare

# Sau khi Dedicated báo sẵn sàng, dùng lại thư mục vừa tạo cho ca tranh đồ và Q9.
python3 tools/check_online_recovery.py "$qa" /tmp/hl-lost --game-port 17770 --headless --case transactions
python3 tools/check_online_recovery.py "$qa" /tmp/hl-short --game-port 17770 --headless --case short
python3 tools/check_online_recovery.py "$qa" /tmp/hl-recovery --game-port 17770 --headless
python3 tools/check_online_load.py "$qa" /tmp/hl-load --game-port 17770 --headless --pid "$dedicated_pid"
```

## Git LFS và làm việc trên hai hệ điều hành

`.gitattributes` đưa artwork/media nhị phân vào LFS; scene, prefab, C#, `.asset` và `.meta` vẫn là text trong Git. LFS filters được bootstrap cài cục bộ, pre-push upload LFS object trước Git refs; pre-commit vẫn kiểm staged files/size.

```sh
git lfs ls-files
git lfs status
git status --short
```

Nếu thấy nội dung PNG/audio chỉ là pointer hoặc báo missing LFS object, chạy `git lfs pull`; không import pointer như ảnh. Không chạy `git lfs migrate`, rewrite history hoặc đổi global Git config trong setup. Remote LFS có hạn mức riêng của host; người quản lý repo theo dõi khi bắt đầu đưa asset lớn lên.

Build/log/capture và bản local recovery ở `artifacts/` hoặc thư mục output được ignore. Chỉ đưa evidence nhỏ đã chọn vào docs. Không add `Library`, `Temp`, `UserSettings`, research binaries, token hoặc file cấu hình máy cá nhân.

## Codex và Claude Code

Codex đọc `AGENTS.md` và repo skills trong `.agents/skills`. Claude đọc `CLAUDE.md` import cùng AGENTS; bootstrap tạo `.claude/skills` tới cùng inventory. Linux dùng symlink tương đối; Windows dùng junction cục bộ nên không cần Git checkout symlink hoặc bật Developer Mode. Liên kết tạo ra được ignore.

Sau setup, mở phiên mới và kiểm instructions/skill list. Codex/Claude phải nhìn thấy cùng bảy game skills trong [inventory](../../.agents/skills/UPSTREAM.md). Newly installed skills có thể xuất hiện từ lượt tiếp theo; nếu client chưa nhận thì mở lại phiên. Globals là tùy chọn cá nhân, không phải prerequisite của team.

Nguồn discovery: [Codex AGENTS](https://learn.chatgpt.com/docs/agent-configuration/agents-md), [Codex skills](https://learn.chatgpt.com/docs/build-skills), [Claude memory](https://code.claude.com/docs/en/memory), [Claude skills](https://code.claude.com/docs/en/skills).

## Context7 — tra docs khi cần

Context7 là MCP tùy chọn cho coding agent; chỉ dùng khi cần tra API/package, theo quy tắc trong AGENTS. Không cần để build/test game và không tự gọi trong mỗi task.

- Dùng server HTTP `https://mcp.context7.com/mcp`; không cần Node/npm. Thêm riêng block `context7` từ [Codex mẫu](../../.codex/config.toml.example) vào `.codex/config.toml`, hoặc từ [Claude mẫu](../../.mcp.json.example) vào `.mcp.json`. Merge với config đang có; không ghi đè hoặc bật các server khác chỉ để dùng Context7. Các file thật được ignore.
- Chỉ chọn một cách kết nối: nếu đã bật plugin Context7 thì không thêm MCP trùng. Mở phiên mới/trust project theo client rồi kiểm tool discovery; Claude có thể cần duyệt project MCP.
- Endpoint công khai dùng được không key tại thời điểm kiểm; hạn mức anonymous thấp và có thể thay đổi. Khi cần tài khoản, dùng plugin OAuth hoặc endpoint `/mcp/oauth` với chức năng login của client. Nếu dùng API key, Codex đặt `bearer_token_env_var = "CONTEXT7_API_KEY"`; Claude dùng header `Authorization: Bearer ${CONTEXT7_API_KEY}`. Chỉ đặt key trong môi trường local trước khi mở client; không commit hoặc dán key vào task.
- Tra thư viện/source chính thức và version đang pin; không mặc định docs mới nhất khớp Unity/packages của repo. Thiếu version/coverage hoặc hết quota thì đọc docs chính thức trực tiếp. Chỉ gửi câu hỏi API công khai, không gửi source/thiết kế riêng hoặc logs.

Nguồn: [Context7 MCP và xác thực](https://context7.com/docs/resources/all-clients), [Codex](https://context7.com/docs/clients/codex), [Claude](https://context7.com/docs/clients/claude-code).

## Unity CLI và MCP

Xác nhận phiên Editor đang mở `apps/game-unity` trước khi kết nối. Các mẫu `.mcp.json.example` và `.codex/config.toml.example` dùng HTTP tại `http://127.0.0.1:8080/mcp`, độc lập với đường dẫn project.

Làm tay trong Editor là đường hỗ trợ đầy đủ. Automation dùng Unity CLI đang tương thích hoặc MCP for Unity **v10.0.0** đã pin trong manifest; không tự nâng CLI/Unity/package theo ví dụ của một skill.

Trước khi chạy server, cài [uv/uvx](https://docs.astral.sh/uv/getting-started/installation/) và kiểm `uv --version`, `uvx --version`; plugin dùng uv với Python 3.10+ theo [requirements v10.0.0](https://github.com/CoplayDev/unity-mcp/tree/v10.0.0#quickstart). Mở lại Unity nếu vừa đổi PATH; khi plugin không tìm thấy uv, chọn executable trong cấu hình plugin. Không cần uv cho các kiểm tra repo thuần Python.

1. Mở đúng project, đợi compile xong; trong Unity mở **Window → MCP for Unity** và khởi động server HTTP local theo [hướng dẫn vendor](https://github.com/CoplayDev/unity-mcp/tree/v10.0.0).
2. Endpoint ví dụ là `http://127.0.0.1:8080/mcp`; đối chiếu URL thực trong cửa sổ plugin.
3. Copy [Codex config mẫu](../../.codex/config.toml.example) thành `.codex/config.toml`, hoặc [Claude MCP mẫu](../../.mcp.json.example) thành `.mcp.json`; chỉ bật server cần dùng. Các file thật được ignore.
4. Mở lại client/trust project khi client yêu cầu. Inspect project identity/editor state và Console trước khi ghi scene/asset. Không suy kết nối thành công chỉ vì config có tên server.

Chưa có tool/CLI kết nối thì thao tác Editor thủ công và ghi giới hạn của check. Không commit đường dẫn Editor, API key hoặc endpoint của máy khác.

<a id="pixellab-web-aseprite-va-mcpapi"></a>

## PixelLab web, Aseprite và MCP/API

Khi task cần PixelLab, có hai đường: web/Aseprite để artist xem/sửa, MCP/API cho generation có giới hạn. Tự vẽ/sửa tay vẫn là đường mặc định theo [tooling owner](tooling-and-assets.md#pixellab); không bắt setup account/extension để bắt đầu art. Cùng xuất vào pipeline đã chốt, không tạo catalog độc lập theo công cụ.

- Web: đăng nhập tài khoản được team chỉ định; xác minh gói/quyền dùng/credits trước task đầu.
- Aseprite: cần bản đầy đủ **1.3.7+**; tải extension từ account PixelLab, vào **Edit → Preferences → Extensions → Add Extension**, restart và cấp quyền cần thiết. Không lấy extension/token của một người để commit cho cả team. [Hướng dẫn chính thức](https://www.pixellab.ai/docs/installation).
- MCP/API: lấy token trong account; đặt `PIXELLAB_API_KEY` trong môi trường local bằng secret manager hoặc nhập không echo. Không dán giá trị thật vào câu lệnh được lưu/history, ảnh chụp hoặc task.
- Codex template dùng `bearer_token_env_var`; Claude template dùng `${PIXELLAB_API_KEY}` trong HTTP header. Nếu dùng desktop app, environment phải có trong process khởi động app; mở terminal khác sau đó không tự cập nhật môi trường của app.
- Khi account đã có token trong config local, có thể dùng header tĩnh ở file **được ignore**: Codex `.codex/config.toml` đặt `http_headers` trong block PixelLab; Claude `.mcp.json` đặt `headers`. Đây là tùy chọn cấu hình máy cá nhân, không chép token sang template/docs/task. Trên Linux giới hạn quyền file `0600`, kiểm `git check-ignore` cho cả hai; vẫn ưu tiên biến môi trường khi đã có secret manager. Merge riêng PixelLab, giữ các server khác. [OpenAI Docs — MCP](https://learn.chatgpt.com/docs/extend/mcp) mô tả project config và HTTP headers. Mở lại phiên để nạp cấu hình mới; Claude có thể hiện yêu cầu duyệt project MCP lần đầu. Config parse được không chứng minh client đã kết nối.
- Kết nối endpoint chính thức `https://api.pixellab.ai/mcp`; kiểm server/tool discovery bằng thao tác đọc trước. Đọc [MCP schemas hiện hành](https://api.pixellab.ai/mcp/docs) trước generation. Không bật tất cả tool khi chỉ cần inspect.

Config mẫu không chứa token và không tự gọi API. Mua gói, đăng nhập, trần chi tiêu và generation thực cần account/quyền sẵn có; setup không thực hiện thanh toán. Quy trình mua/thử mẫu và các giới hạn ở [PixelLab](tooling-and-assets.md#pixellab).
