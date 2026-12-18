# Huyền Lộ · Triển khai và phát hành

Dành cho người trực demo. Người chơi dùng [hướng dẫn tải game](../../README.md). Mọi máy chơi cùng thế giới `vankhe`. Một VM Azure Ubuntu 24.04 x64 chạy đúng ba container. Chỉ PostgreSQL và thư mục nhật ký giao dịch lưu dữ liệu lâu dài. Không chạy thêm thế giới demo trên VPS.

## Trình bày trong hai phút

1. Mở **GitHub → Actions → Huyen Lo delivery**. Cho xem commit trên `main`, cách chọn nền tảng và kết quả kiểm tra. **plan** chọn phần thay đổi, **unity** build lần lượt trên runner GitHub, **publish** cập nhật Azure và đưa bản tải lên [Releases](https://github.com/nrin31266/rpg-online/releases).
2. Mở hai bản game trên hai máy, đăng nhập hai tài khoản và cho hai nhân vật gặp nhau ở Vân Khê Thôn. Mở F12 xem ping và số người cùng vùng. Cho một nhân vật chạy, chuyển map bằng DEV, kiểm tra người còn lại không thấy nhân vật đó. Quay về làng và thử chat.
3. Mở terminal VPS, chạy `sudo docker ps`, `sudo docker stats --no-stream`, `free -h`. Nêu rõ số người đang thử. Đăng xuất rồi đăng nhập lại để đối chiếu vị trí và túi. Đừng dùng kết quả hai người để suy ra sức chứa tối đa.

## Máy nào cần cài gì?

| Máy | Chuẩn bị |
| --- | --- |
| Người chơi | Chọn Windows x64, Linux x64 hoặc macOS ARM64 trên Releases. Xem README. |
| GitHub Actions | Runner Linux do GitHub cấp. Build theo [workflow](../../.github/workflows/delivery.yml) với GameCI, Unity 6000.5.9f1 và các module theo nền tảng. Máy cá nhân có thể tắt. |
| VPS | Ubuntu 24.04 x64, Docker Engine và Compose hỗ trợ `!reset`, `!override`, `--wait`, Bash, OpenSSL, Python 3, curl. Xem [cài Docker](https://docs.docker.com/engine/install/ubuntu/). Không cần Editor. |
| Máy phát triển nếu build dự phòng | Git LFS, Python 3.11+, Editor đúng phiên bản, Linux Dedicated Server, Linux Standalone Mono, Windows Mono và Mac Mono. Xem [setup](setup.md#unity-build). |

## Vận hành thường ngày

**Lần đầu** · Đợi workflow có trên `main`, kiểm tra quyền dùng Unity, đóng Editor nếu dùng cùng seat. Chạy `all` từ Actions. Chỉ xác nhận hoàn tất sau khi **publish** đạt, cả ba tệp có trong Releases và đã thử tải, giải nén, đăng nhập, vào map. Luôn thử trên từng hệ điều hành. Trạng thái xanh khi chỉ chạy **plan** chưa chứng minh đã phát hành.

**Tự động** · Mỗi push lên `main` so sánh với tag `hl-delivered`. Chỉ `auto` và `all` phát hành thành công mới cập nhật tag. Khi nhiều commit tới cùng lúc, workflow kiểm tra lại HEAD trước khi publish. Nếu chỉ cần Backend sau lần triển khai đầu, không sử dụng Unity. Khi cần Unity, mặc định chờ người trực chạy `auto` thủ công để tránh trùng phiên với Editor cá nhân. Chỉ đặt biến repo `HL_UNITY_AUTO=true` nếu đã bảo đảm seat dành cho build được phép hoạt động tự động và không dùng đồng thời trên máy khác. Xóa biến hoặc đặt `false` để trở lại chế độ thủ công.

**Theo yêu cầu** · Actions → **Huyen Lo delivery** → **Run workflow** → nhánh **main**. Sau khi workflow đã có trên nhánh mặc định, cũng có thể dùng `gh workflow run delivery.yml --ref main -f target=clients`.

| Chọn | Kết quả |
| --- | --- |
| `auto` | So sánh từ lần tự động thành công. Lần đầu chạy như `all`. Chỉ thay đổi tài liệu thì không build lại. |
| `all` | Build Dedicated và ba Client, cập nhật VM và phát hành cả ba gói. |
| `backend` | Build image API, kiểm tra DB và chạy migration khi API khởi động. |
| `server` | Build Unity Dedicated Linux, thay bản chạy trên VM. Người đang chơi cần kết nối lại. |
| `compose` | Áp dụng cấu hình trên VM đã có release, giữ hai image API và Dedicated hiện tại. Không chạy Unity hay tạo bản tải. Compose có thể tạo lại container thay đổi cấu hình. |
| `clients` | Build ba bản, đưa cùng một release lên đầu danh sách. |
| `linux`, `windows`, `macos` | Phát hành riêng hệ điều hành được chọn. Xem danh sách tất cả Releases. Giữ nguyên bản Latest đủ ba nền tảng. |

Khi đã có tag `hl-delivered`, thay đổi riêng `infra/release/images.yml` hoặc `infra/release/deploy.sh` chỉ yêu cầu `compose`. Các thay đổi khác trong `infra/docker/` và `infra/release/` có thể yêu cầu cả hai dịch vụ. Sửa riêng workflow hoặc bộ chọn `tools/deliver.py` không tự phát hành. Khi đó chọn đích thủ công nếu cần chạy lại.

Các tệp Network/Client và UI chỉ yêu cầu Client. Network/Server chỉ yêu cầu Dedicated. Thay đổi chung trong Unity build lại cả hai. Nếu đổi định dạng gói tin, cập nhật `OnlineConfig.Protocol` và `WorldReadiness.Protocol` cùng commit rồi chọn `all`. Không dùng `clients` để phát hành giao thức chưa triển khai. Bộ chọn nằm ở [deliver.py](../../tools/deliver.py). Kiểm tra trước bằng `python3 tools/deliver.py auto --previous <SHA> --plan`.

## Cấu hình một lần

1. Trong **Settings → Environments** tạo hai môi trường `unity-build` và `azure`. Mỗi môi trường chỉ cho nhánh `main` triển khai. Kiểm tra cả workflow, script Editor, Dockerfile và mã deploy trước khi merge. Chỉ job phát hành có quyền ghi Contents. Dùng token tự cấp của Actions để tạo Release.
2. **unity-build → Environment secrets** lưu `UNITY_EMAIL` và `UNITY_PASSWORD` của Unity ID. Không dùng mật khẩu Google, XML, ULF hay serial. [Unity Builder v6](https://github.com/game-ci/unity-builder/releases/tag/v6.0.1) gọi CLI v0.1.83. [Chế độ Personal](https://github.com/game-ci/cli/blob/v0.1.83/dist/platforms/ubuntu/steps/licensing_method.sh) xin quyền dùng trên runner rồi thực hiện bước trả khi kết thúc. Mỗi lần chỉ chạy một job Unity. Không dùng cùng seat trên nhiều máy đồng thời theo [điều 2.8 của Unity](https://unity.com/legal/editor-terms-of-service/software). Nếu gặp MFA, xác minh thiết bị, hết seat hoặc lỗi trả license, dừng thử lại và kiểm tra Unity ID. Giữ nguyên bảo mật và license trên máy đang dùng.
3. **azure → Environment secrets** lưu `HL_DEPLOY_KEY` là private key Ed25519 riêng cho CD và `HL_KNOWN_HOSTS` là dòng known_hosts của VM đã đối chiếu fingerprint qua Azure. Không đưa PEM quản trị lên GitHub. Cài [receive.sh](../../infra/release/receive.sh) trên VM tại `/usr/local/sbin/hl-receive` do root sở hữu, quyền 755. Trong `~azureuser/.ssh/authorized_keys`, thêm tiền tố `restrict,command="/usr/local/sbin/hl-receive"` trước public key CD trên cùng dòng. Tài khoản cần `sudo -n`. Khóa này cho phép triển khai script chạy với quyền root, phải bảo vệ như quyền quản trị VM. Khi cập nhật receiver, cài lại bằng kênh quản trị.
4. **Settings → Secrets and variables → Actions → Variables** đặt `HL_SSH_HOST` là IP VM, `HL_WORLD_HOST` là DNS công khai, `HL_API_PORT=8443`, `HL_GAME_PORT=7770`. VM dùng DNS theo IP của sslip.io. Khi đổi địa chỉ phải kiểm tra DNS, cấu hình thế giới, chứng thư và phát hành lại cả ba gói.
5. Trong NSG cho phép 8443/TCP và 7770/UDP. SSH cần truy cập từ máy quản trị và runner triển khai. Không tạo rule inbound cho 5080, 5432 hay cổng quản trị. PostgreSQL chỉ publish trên loopback của VM cho [DBeaver qua SSH](#dbeaver-ssh). Kiểm tra tên biến và secret bằng các lệnh sau.

```bash
gh variable list --json name
gh secret list --env unity-build --json name
gh secret list --env azure --json name
python3 tools/deliver.py all --matrix
```

## Khi GitHub không kích hoạt được Unity

[Unity Build Automation](https://docs.unity.com/en-us/build-automation/basic-build-configuration/overview) là phương án cloud dự phòng. Trong Unity Dashboard kiểm tra gói Free, hạn mức còn lại và Editor đúng phiên bản trước khi nối GitHub. Chọn `main`, thư mục `apps/game-unity`, ba nền tảng Client và [Dedicated Linux](https://docs.unity.com/en-us/build-automation/advanced-build-configuration/configure-dedicated-server-build-target). Cần tích hợp và kiểm thử riêng bước tạo tám vùng, tách artwork, kiến trúc ARM64, đầu ra của [OnlineBuild](../../apps/game-unity/Assets/Gameplay/Editor/OnlineBuild.cs) và chuyển artifact về GitHub. Chưa cấu hình dịch vụ này. Xem [hạn mức](https://unity.com/products) và [xử lý khi hết gói miễn phí](https://docs.unity.com/en-us/devops/pricing/free-plan).

**Dự phòng Fedora** · Chạy từ checkout sạch khi đã đóng Editor, lần lượt trên cùng commit. Ví dụ sau ghim cả cây tiến trình vào hai CPU logic. Dùng `lscpu -e` để chọn hai CPU khả dụng. Chỉ chạy khi cần, tránh build trên VM đang phục vụ người chơi.

```bash
for target in server client client-windows client-macos; do
    taskset -c 0,1 nice -n 19 python3 tools/build_unity.py "$target" || break
done
```

Đầu ra ở `apps/game-unity/Builds/{Server,Client,ClientWindows,ClientMac}`. Để đóng gói tại máy với thế giới đã hoạt động, export bốn biến kết nối như trên và `HL_SSH_KEY` trỏ tới khóa SSH bên ngoài repo, kiểm tra known_hosts trước. Dùng thư mục đầu ra mới.

```bash
PYTHONPATH=tools python3 - <<'PYTHON'
from deliver import CLIENTS, ROOT, package
print(package(ROOT / "apps/game-unity/Builds", CLIENTS, ROOT / "artifacts/local"))
PYTHON
```

Tên release chứa mã commit và thời điểm phát hành. Linux và macOS dùng tar.gz để giữ quyền thực thi. Windows dùng zip. Phát hành ba gói cùng `SHA256SUMS`. Không phát hành thư mục QA, log hay toàn bộ Builds.

## Trên VPS

Quy trình chuyển binary Dedicated cùng mã nguồn Backend và tệp Compose đã theo dõi qua SSH. Docker build image trên VM, dùng cache và chỉ build dịch vụ được chọn. `/opt/huyenlo/current` trỏ tới lần deploy khỏe gần nhất. Compose dùng tên cố định `hl-world-vankhe` để giữ volume. Không dùng `down -v`.

- Lần đầu, script sinh mật khẩu DB, JWT, khóa nội bộ tại `/opt/huyenlo/state/world.env` và khóa TLS trong `state/tls`, chỉ root đọc. Giữ bản sao an toàn ngoài VM trước khi đổi máy. Không in các tệp này ra màn hình demo.
- Client nhận `huyenlo-server.json` gồm tên thế giới, URL, cổng game và SHA-256 chứng thư. Chứng thư tự ký 365 ngày được ghim trong gói. Trình duyệt thông thường không tự tin cậy chứng thư này. Dùng lệnh kiểm tra bên dưới. Khi thay chứng thư phải phát hành lại cấu hình cho cả ba hệ điều hành.
- Kiểm tra Docker, API, DB, nhịp báo sẵn sàng của Dedicated và dung lượng. API trả `worldReady=true` chưa đủ chứng minh đường UDP. Luôn thử vào map bằng Client ngoài VPS.

```bash
sudo docker ps --format 'table {{.Names}}\t{{.Status}}\t{{.Ports}}'
sudo docker logs --tail 40 hl-world-vankhe-dedicated-1
sudo docker stats --no-stream
free -h
swapon --show
sysctl vm.swappiness
df -h /
host=$(sudo sed -n 's/^HUYENLO_PUBLIC_GAME_HOST=//p' /opt/huyenlo/state/world.env)
sudo curl --cacert /opt/huyenlo/state/tls/leaf.pem --resolve "$host:8443:127.0.0.1" "https://$host:8443/health"
sudo openssl x509 -in /opt/huyenlo/state/tls/leaf.pem -noout -enddate
```

<a id="dbeaver-ssh"></a>

## DBeaver qua SSH trên Azure

Dùng kết nối **PostgreSQL** trong DBeaver. Đây là dữ liệu của thế giới đang chạy. Nên bật chế độ chỉ đọc trong DBeaver khi xem dữ liệu để tránh vô tình sửa tiến trình người chơi. Không đưa mật khẩu hoặc khóa riêng vào tài liệu, ảnh chụp hay log.

| Thẻ | Trường | Giá trị |
| --- | --- | --- |
| Main | Connect by | Host |
| Main | Host và Port | `127.0.0.1` và `5432` trên VM |
| Main | Database và Username | `huyenlo` cho cả hai trường |
| Main | Password | Giá trị `HUYENLO_PG_PASSWORD` hiện có trong `/opt/huyenlo/state/world.env`. Quản trị viên tự lấy qua SSH trong phiên riêng. |
| SSH | Use SSH Tunnel | Bật |
| SSH | Host/IP và Port | IP công khai của VM trong biến GitHub `HL_SSH_HOST` và cổng `22` |
| SSH | User Name | `azureuser` |
| SSH | Authentication | Public Key. Chọn tệp PEM quản trị trên máy cá nhân. Khóa CD bị giới hạn lệnh và không cho chuyển tiếp cổng. |

Trong [cấu hình SSH của DBeaver](https://dbeaver.com/docs/dbeaver/SSH-Configuration/), kiểm tra fingerprint máy chủ rồi chọn **Test tunnel configuration**, sau đó **Test Connection** và lưu kết nối. Để DBeaver tự chọn cổng tạm trên máy cá nhân. Kiểm tra bằng truy vấn chỉ đọc sau.

```sql
SELECT current_database(), current_user, inet_server_port();
```

Kết quả mong đợi là `huyenlo`, `huyenlo`, `5432`. Khi triển khai tạo lại container, kết nối hiện có có thể ngắt trong chốc lát. Đợi health check đạt rồi kết nối lại.

**Phạm vi cấu hình** · [Lớp Compose Azure](../../infra/release/images.yml) đặt `127.0.0.1:5432:5432`. PostgreSQL tiếp tục dùng volume `hl-world-vankhe_huyenlo_pgdata`. API trong mạng Docker vẫn dùng `postgres:5432`. Máy phát triển dùng [cổng mặc định 5433](setup.md). Cấu hình Online không kèm lớp Azure vẫn ẩn cổng DB trên host. Không cần mở 5432 trên NSG hay tường lửa.

**Kiểm tra khi triển khai** · Trên VM, đối chiếu listener với port của container trước khi đổi cấu hình. Nếu cổng bị dịch vụ khác chiếm, dừng triển khai để xử lý xung đột. Không dừng dịch vụ lạ. Sau khi sao lưu và áp dụng, lệnh `docker port` phải chỉ trả về `127.0.0.1:5432`. Đối chiếu tên volume trước và sau, chờ `pg_isready`, kiểm tra API và thử đường hầm.

```bash
sudo ss -H -lnt 'sport = :5432'
sudo docker port hl-world-vankhe-postgres-1 5432/tcp
sudo docker inspect hl-world-vankhe-postgres-1 --format '{{range .Mounts}}{{.Name}} {{.Destination}}{{end}}'
sudo docker exec hl-world-vankhe-postgres-1 pg_isready -U huyenlo -d huyenlo
```

## Backup và quay lui

Trước mỗi lần cập nhật đã có thế giới, script chạy `pg_dump -Fc` và đọc danh mục bằng `pg_restore -l` trong container. Tệp ở `/opt/huyenlo/backups`. Đây là bản sao cùng ổ đĩa. Cần sao lưu ra ngoài VM để chịu được mất đĩa. Dọn bản cũ có kiểm soát, giữ các bản đang dùng và dự phòng. Nếu compose hoặc kiểm tra readiness thất bại, script thử khởi động lại bản trước. Dữ liệu không tự bị ghi đè.

Quay lại dịch vụ cũ bằng cách chọn đúng thư mục đã có `images.env`. Chỉ thực hiện nếu schema còn tương thích với ứng dụng cũ. Chuyển cả Client về release tương ứng khi đổi giao thức. Quay về bản trước khi bổ sung cổng DB sẽ gỡ ánh xạ loopback. Sau rollback, kiểm tra lại cổng trước khi dùng DBeaver.

```bash
sudo readlink -f /opt/huyenlo/current
sudo ls -lt /opt/huyenlo/releases
sudo ls -lt /opt/huyenlo/backups
# Thay <mã-bản-cũ> và dùng biến host từ bước kiểm tra.
old_release="thay-bang-ma-ban-cu"
sudo bash "/opt/huyenlo/releases/$old_release/infra/release/deploy.sh" "$host" rollback
```

Migration phá tương thích cần ngừng ghi và kiểm tra khôi phục dump vào DB tách biệt trước khi quyết định thay dữ liệu. Không tự động restore DB vì có thể mất tiến trình mới. Mã triển khai nằm ở [deploy.sh](../../infra/release/deploy.sh).

## Câu hỏi thường gặp khi bảo vệ

- **Tắt máy build thì sao?** Người chơi vẫn vào Azure. GitHub cấp runner riêng cho từng job, không cần máy cá nhân bật.
- **Vì sao có ba thành phần?** Dedicated quyết định mô phỏng, va chạm và kết quả đánh. API xử lý tài khoản, vé, giao dịch và lưu tiến trình. PostgreSQL lưu dữ liệu. Client chỉ gửi thao tác và hiển thị kết quả.
- **Tại sao UDP và HTTPS?** HTTPS dùng cho đăng nhập và vé, UDP qua FishNet/Tugboat truyền trạng thái thời gian thực. TLS của API không tự mã hóa luồng UDP.
- **DEV làm thay đổi dữ liệu không?** Lớp debug chỉ vẽ trên máy. Tốc chạy và chuyển vùng do Dedicated thực hiện cho mọi người. Điểm đến lưu trên cùng DB. Menu không cấp tiền, vật phẩm hay quyền quản trị.
- **Vì sao cần swap?** VM có 4 GiB RAM, thêm 4 GiB swap dự phòng, swappiness 10. Theo dõi RAM, CPU và độ trễ khi có tải. Swap hoạt động liên tục có thể làm chậm game.
- **Có đảm bảo không gián đoạn không?** Một VM và một Dedicated có thể gián đoạn khi cập nhật hoặc khi máy gặp sự cố. Chuẩn bị bản chạy đã thử và backup trước buổi demo.
