# Huyền Lộ · Triển khai và phát hành

Dành cho người trực demo. Người chơi dùng [hướng dẫn tải game](../../README.md). Mọi máy chơi cùng thế giới `vankhe`. Một VM Azure Ubuntu 24.04 x64 chạy đúng ba container. Chỉ PostgreSQL và thư mục nhật ký giao dịch lưu dữ liệu lâu dài. Không chạy thêm thế giới demo trên VPS.

## Trình bày trong hai phút

1. Mở **GitHub → Actions → Huyen Lo delivery**. Cho xem commit trên `main`, cách chọn nền tảng và kết quả kiểm tra. **plan** chọn phần thay đổi, **unity** build lần lượt trên runner GitHub, **publish** cập nhật Azure và đưa bản tải lên [Releases](https://github.com/nrin31266/rpg-online/releases).
2. Mở hai bản game trên hai máy, đăng nhập hai tài khoản và cho hai nhân vật gặp nhau ở Vân Khê Thôn. Mở F12 xem ping và số người cùng vùng. Cho một nhân vật chạy, chuyển map bằng DEV, kiểm tra người còn lại không thấy nhân vật đó. Quay về làng và thử chat.
3. Mở terminal VPS, chạy `sudo docker ps`, `sudo docker stats --no-stream`, `free -h`. Nêu rõ số người đang thử. Đăng xuất rồi đăng nhập lại để đối chiếu vị trí và túi. Đừng dùng kết quả hai người để suy ra sức chứa tối đa.

## Máy nào cần cài gì?

| Máy | Chuẩn bị |
| --- | --- |
| Người chơi | Chọn Linux x64 hoặc macOS ARM64 trên Releases. Tạm dừng build Windows. Xem README. |
| GitHub Actions | Runner Linux do GitHub cấp. Build theo [workflow](../../.github/workflows/delivery.yml) với GameCI, Unity 6000.5.9f1 và các module theo nền tảng. Máy cá nhân có thể tắt. |
| VPS | Ubuntu 24.04 x64, Docker Engine và Compose hỗ trợ `!reset`, `!override`, `--wait`, Bash, OpenSSL, Python 3, curl. Xem [cài Docker](https://docs.docker.com/engine/install/ubuntu/). Không cần Editor. |
| Người trực phát hành | Trình duyệt có quyền chạy Actions. Git, Git LFS và GitHub CLI nếu muốn xem diff hoặc điều khiển bằng dòng lệnh. Không cần chạy Editor trên máy cá nhân. |

## Vận hành thường ngày

**CI tự động** · [Repository checks](../../.github/workflows/validate.yml) kiểm tra push và PR trên Ubuntu và Windows. Merge bao nhiêu PR cũng được. CI không build Unity, không vào Azure, không tạo Release và không dịch tag.

**CD thủ công** · Sau khi CI đạt, vào [Huyen Lo delivery](https://github.com/nrin31266/rpg-online/actions/workflows/delivery.yml) → **Run workflow** → **main**. Xem lại SHA. Nếu cần Unity, đóng Editor đang dùng cùng seat. Chỉ chạy một yêu cầu mỗi lần. GitHub có thể thay thế lượt đang chờ cùng nhóm khi gửi thêm yêu cầu.

1. Chọn **target** theo bảng bên dưới.
2. Chọn **mode**. Mặc định `benchmark` chỉ lập kế hoạch, build và kiểm tra các bản Unity được chọn. Có thể ghi cache, không tải player lên, không SSH, không đổi Release hoặc tag. Với Backend và Compose chỉ xem kế hoạch. Chọn **`publish` để triển khai thật**.
3. Giữ **clean** tắt để dùng cache. Bật nếu cần bỏ qua cả đọc và ghi cache Unity cho lượt này.
4. Xem **plan** và **Summary**. Với `publish`, kiểm tra kết quả job **publish**, health, Release và tải thử đúng nền tảng. Khi chạy lần đầu chọn `all`. Thử đăng nhập và vào map trên từng hệ điều hành.

Ví dụ tương đương thao tác trên web, chỉ chạy dòng phù hợp.

```bash
# Đo riêng Linux trên GitHub, không phát hành
gh workflow run delivery.yml --ref main -f target=linux -f mode=benchmark
# Phát hành thật các phần thay đổi tích lũy
gh workflow run delivery.yml --ref main -f target=auto -f mode=publish
# Chỉ phát hành hai Client
gh workflow run delivery.yml --ref main -f target=clients -f mode=publish
```

| Target | Kết quả khi chọn `publish` |
| --- | --- |
| `auto` | So sánh với tag của lần phát hành `auto` hoặc `all` thành công gần nhất. Lần đầu chạy như `all`. Chỉ thay đổi tài liệu thì không build lại. |
| `all` | Build Dedicated và hai Client, cập nhật VM và phát hành cả hai gói. |
| `backend` | Build image API, kiểm tra DB và chạy migration khi API khởi động. |
| `server` | Build Unity Dedicated Linux IL2CPP, thay bản chạy trên VM. Người đang chơi cần kết nối lại. |
| `compose` | Áp dụng cấu hình trên VM đã có release, giữ hai image API và Dedicated hiện tại. Không chạy Unity hay tạo bản tải. Compose có thể tạo lại container thay đổi cấu hình. |
| `clients` | Build Linux và macOS, đưa cùng một release lên đầu danh sách. |
| `linux`, `macos` | Phát hành riêng hệ điều hành được chọn. Xem danh sách tất cả Releases. Giữ nguyên bản Latest đủ hai nền tảng. |

**Mốc phát hành** · `auto` xét chênh lệch toàn cây từ `hl-delivered` tới SHA đã chọn, kể cả file bị xóa và hai phía đổi tên. Thay đổi đã hoàn tác không còn trong diff. Chỉ `publish` thành công có công việc thực sự với `auto` hoặc `all` mới ghi tag. Chạy đích riêng như `compose` giữ nguyên mốc nên lần `auto` kế tiếp có thể áp dụng lại phần đó. Khi thiếu tag, `auto` chọn toàn bộ.

**Chọn thành phần** · [Bộ chọn](../../tools/deliver.py) giữ hai image khi chỉ đổi Compose Azure, Compose Online hoặc script deploy. API riêng chỉ cần Backend. Dockerfile Dedicated và Network/Server cần Server. Network/Client, Runtime/UI và GameArt/UI chỉ cần Client. Thay đổi chung trong project thường cần cả ba bản Unity. Network/Shared, OnlineConfig và thay đổi khai báo hằng Protocol trong WorldReadiness cần thêm Backend. Khi đổi giao thức, sửa cả hai hằng cùng commit và chọn `all`. Chỉnh receiver cần cài lại riêng. Sửa riêng tài liệu, workflow hoặc bộ chọn không tạo bản game.

Để xem trước từ checkout cùng SHA với main, chạy `git fetch origin --tags` rồi `python3 tools/deliver.py auto --previous hl-delivered --plan`. Lệnh này đọc commit, bỏ qua sửa đổi chưa commit.

**Nếu main đổi giữa chừng** · Workflow kiểm tra lại SHA trước khi gửi tới VM, tạo Release và ghi tag. Không bỏ `HL_REQUIRE_MAIN`. Đây là các lần kiểm tra riêng, không thể thu hồi lệnh đã gửi. Nếu VM đã nhận bản mới nhưng phát hành lỗi, đối chiếu `current`, health và Releases rồi chạy lại `auto` trên main mới nhất hoặc rollback nếu cần. Không chuyển artifact cũ sang lượt mới. Chỉ nhận bộ tar đúng target của chính lượt chạy, có SHA commit, digest và quyền thực thi hợp lệ.

## Cấu hình một lần

1. Trong **Settings → Environments** tạo hai môi trường `unity-build` và `azure`. Mỗi môi trường chỉ cho nhánh `main` triển khai. Kiểm tra cả workflow, script Editor, Dockerfile và mã deploy trước khi merge. Chỉ job phát hành có quyền ghi Contents. Dùng token tự cấp của Actions để tạo Release.
2. **unity-build → Environment secrets** lưu `UNITY_EMAIL` và `UNITY_PASSWORD` của Unity ID. Không dùng mật khẩu Google, XML, ULF hay serial. [Unity Builder v6](https://github.com/game-ci/unity-builder/releases/tag/v6.0.1) gọi CLI v0.1.83. [Chế độ Personal](https://github.com/game-ci/cli/blob/v0.1.83/dist/platforms/ubuntu/steps/licensing_method.sh) xin quyền dùng trên runner rồi thực hiện bước trả khi kết thúc. Mỗi lần chỉ chạy một job Unity. Không dùng cùng seat trên nhiều máy đồng thời theo [điều 2.8 của Unity](https://unity.com/legal/editor-terms-of-service/software). Nếu gặp MFA, xác minh thiết bị, hết seat hoặc lỗi trả license, dừng thử lại và kiểm tra Unity ID. Giữ nguyên bảo mật và license trên máy đang dùng.
3. **azure → Environment secrets** lưu `HL_DEPLOY_KEY` là private key Ed25519 riêng cho CD và `HL_KNOWN_HOSTS` là dòng known_hosts của VM đã đối chiếu fingerprint qua Azure. Không đưa PEM quản trị lên GitHub. Cài [receive.sh](../../infra/release/receive.sh) trên VM tại `/usr/local/sbin/hl-receive` do root sở hữu, quyền 755. Trong `~azureuser/.ssh/authorized_keys`, thêm tiền tố `restrict,command="/usr/local/sbin/hl-receive"` trước public key CD trên cùng dòng. Tài khoản cần `sudo -n`. Khóa này cho phép triển khai script chạy với quyền root, phải bảo vệ như quyền quản trị VM. Khi cập nhật receiver, cài lại bằng kênh quản trị.
4. **Settings → Secrets and variables → Actions → Variables** đặt `HL_SSH_HOST` là IP VM, `HL_WORLD_HOST` là DNS công khai, `HL_API_PORT=8443`, `HL_GAME_PORT=7770`. VM dùng DNS theo IP của sslip.io. Khi đổi địa chỉ phải kiểm tra DNS, cấu hình thế giới, chứng thư và phát hành lại cả hai gói.
5. Trong NSG cho phép 8443/TCP và 7770/UDP. SSH cần truy cập từ máy quản trị và runner triển khai. Không tạo rule inbound cho 5080, 5432 hay cổng quản trị. PostgreSQL chỉ publish trên loopback của VM cho [DBeaver qua SSH](#dbeaver-ssh). Kiểm tra tên biến và secret bằng các lệnh sau.

```bash
gh variable list --json name
gh secret list --env unity-build --json name
gh secret list --env azure --json name
python3 tools/deliver.py all --matrix
```

## Cache và lỗi build

Các bản phát hành chỉ build Unity trên GitHub-hosted Ubuntu, tuần tự. Nếu hết seat hoặc kích hoạt lỗi, kiểm tra Unity ID và trạng thái trả license trước khi thử lại. Không chép giấy phép lên repo hoặc chuyển build sang VM.

**Khôi phục nhanh** · Chọn đúng target, `mode=benchmark`, bật `clean` để thử lại. Muốn tạo thế hệ cache mới, tăng biến repo tùy chọn `HL_CACHE_VERSION` từ mặc định `1` lên `2` hoặc giá trị mới, tắt `clean` rồi chạy benchmark. Nếu hết ngân sách, chờ hết hạn hoặc chỉ xóa đúng cache `hl-unity-<target>-` cũ tại Actions → Caches sau khi đối chiếu tên và nhánh. Không xóa cache khác hoặc tăng hạn mức trả phí. Xem [số đo, cách kiểm tra và rollback workflow](gameci-baseline.md).

Tên release chứa mã commit và thời điểm phát hành. Linux và macOS dùng tar.gz để giữ quyền thực thi. Gói zip Windows chỉ còn ở bản cũ. Các gói đã chọn đi cùng `SHA256SUMS`. Không phát hành thư mục QA, log hay toàn bộ Builds.

## Trên VPS

Quy trình chuyển binary Dedicated cùng mã nguồn Backend và tệp Compose đã theo dõi qua SSH. Docker build image trên VM, dùng cache và chỉ build dịch vụ được chọn. `/opt/huyenlo/current` trỏ tới lần deploy khỏe gần nhất. Compose dùng tên cố định `hl-world-vankhe` để giữ volume. Không dùng `down -v`.

- Lần đầu, script sinh mật khẩu DB, JWT, khóa nội bộ tại `/opt/huyenlo/state/world.env` và khóa TLS trong `state/tls`, chỉ root đọc. Giữ bản sao an toàn ngoài VM trước khi đổi máy. Không in các tệp này ra màn hình demo.
- Client nhận `huyenlo-server.json` gồm tên thế giới, URL, cổng game và SHA-256 chứng thư. Chứng thư tự ký 365 ngày được ghim trong gói. Trình duyệt thông thường không tự tin cậy chứng thư này. Dùng lệnh kiểm tra bên dưới. Khi thay chứng thư phải phát hành lại cấu hình cho cả hai hệ điều hành.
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
