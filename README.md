# Huyền Lộ

RPG 2D online nhìn ngang trên PC: khám phá, chọn Kiếm/Cung, làm nhiệm vụ, farm và nâng trang bị.

## Tải game và vào chơi

Bản mới tạm dừng Windows. Bản Windows cũ có thể không kết nối được sau khi đổi giao thức. Mở [GitHub Releases](https://github.com/nrin31266/rpg-online/releases/latest) → **Assets**. Chọn đúng gói theo máy trong bảng dưới. Hai mục **Source code** dành cho người đọc mã nguồn. Bạn chỉ cần bản game, không cần Unity Hub, Docker hay PostgreSQL.

| Máy chơi | Tệp tải | Cách mở |
| --- | --- | --- |
| Windows x64 (chỉ bản cũ) | `HuyenLo-Windows-x64.zip` | Chuột phải → **Extract All**. Mở thư mục `HuyenLo`, chạy `HuyenLo.exe`. Giữ nguyên DLL, `MonoBleedingEdge` và `HuyenLo_Data`. |
| Linux x86-64 | `HuyenLo-Linux-x64.tar.gz` | Trong thư mục tải, chạy `tar -xzf HuyenLo-Linux-x64.tar.gz` rồi `./HuyenLo/HuyenLo.x86_64`. Nếu thiếu quyền chạy, dùng `chmod +x HuyenLo/HuyenLo.x86_64`. |
| macOS Apple Silicon (M1 trở lên) | `HuyenLo-macOS-arm64.tar.gz` | Giải nén bằng Archive Utility. Trong thư mục `HuyenLo`, mở `HuyenLo.app` bằng Finder. Bản này chưa được Apple công chứng. Nếu bị chặn, xem [hướng dẫn của Apple](https://support.apple.com/guide/mac-help/open-a-mac-app-from-an-unknown-developer-mh40616/mac) sau khi kiểm tra nguồn và mã băm. |

1. Đối chiếu tệp với `SHA256SUMS` của cùng bản phát hành. Trên Windows dùng PowerShell `Get-FileHash .\HuyenLo-Windows-x64.zip`, Linux dùng `sha256sum HuyenLo-Linux-x64.tar.gz`, Mac dùng `shasum -a 256 HuyenLo-macOS-arm64.tar.gz`.
2. Giữ `huyenlo-server.json` cạnh tệp chạy hoặc cạnh gói `.app`. Mọi máy kết nối cùng thế giới **vankhe**. Mỗi người đăng ký tài khoản riêng, chọn **Online**, đăng nhập, tạo nhân vật rồi gặp nhau ở Vân Khê Thôn. Dùng mật khẩu riêng cho buổi demo.
3. Nhấn **Q** xem nhiệm vụ, **O** xem phím tắt và cài đặt, **F11** đổi chế độ cửa sổ, **F12 → DEV** xem collider, tầm đánh và chuyển map. Menu này mở cho tất cả. Thao tác Online ghi vào dữ liệu chung. [Chi tiết menu DEV](docs/00-development/setup.md#menu-dev-công-khai-onl-12).
4. Khi có bản mới, giải nén vào thư mục mới và dùng tài khoản cũ. Nếu báo sai phiên bản, tải lại bản mới nhất. Nếu đăng nhập được nhưng kẹt khi vào map, kiểm tra mạng có cho phép UDP 7770. Lỗi kết nối API cần kiểm tra cấu hình đi kèm, đồng hồ máy và TCP 8443. Không tắt xác thực TLS.

**Dành cho nhóm phát triển** · Push và PR tự chạy CI. Để phát hành, chọn **Actions → Huyen Lo delivery → Run workflow → main → publish**. [Cách build Client Linux và macOS, deploy Azure, backup, rollback và câu hỏi khi bảo vệ](docs/00-development/deploy-and-release.md).

## Cài môi trường phát triển

1. Đọc [setup](docs/00-development/setup.md), cài Git LFS và Unity đúng phiên bản.
2. Chạy `python tools/setup_dev.py`, rồi `python tools/setup_dev.py --check`.
3. Mở `apps/game-unity` bằng Unity Hub; mở `Assets/Gameplay/Scenes/CombatArena.unity` để chơi.
4. Nhận một task có đầu ra và tiêu chí đạt theo [workflow](docs/00-development/workflow.md); tra [docs map](docs/README.md) theo phần việc.

Linux có thể dùng `python3` thay `python`. Mọi lệnh bên dưới chạy từ root repo.

## Hiện trạng

Client và Dedicated Server dùng chung Unity **6000.5.9f1**. Client có thể chơi Offline độc lập. Online dùng FishNet **4.7.5** qua Tugboat UDP, ASP.NET Core 8 Minimal API và PostgreSQL 16.

Xem [báo cáo ONL-01 đến ONL-10](docs/04-production/online-01-10-report.md) và [hướng dẫn demo bốn cửa sổ](docs/00-development/setup.md#demo-compose).

```text
apps/game-unity/   Unity Client và Dedicated Server
apps/backend/      API, SQL migrations và integration tests
infra/docker/      PostgreSQL, API và Unity Dedicated Server
docs/              thiết kế, kỹ thuật, art, setup và nghiệm thu
tools/             setup và kiểm tra repo
.agents/skills/    bộ skills dùng chung, có nguồn và revision
```

## Build Linux từ thư mục gốc

```sh
make unity-server
make unity-client
make demo
```

Đóng Editor và build lần lượt. Dùng `make unity-client-macos` cho bản demo Apple Silicon (M1 Pro). Xem [cấu hình Online, bản QA và cách kiểm tra](docs/00-development/setup.md#unity-build).

## Kiểm tra trước bàn giao

```sh
python tools/check_doc_links.py
python -m unittest discover -s tools/tests -v
python .agents/skills/unity-csharp-scripting/scripts/check_unity_project.py apps/game-unity
git diff --check
```

Unity import/compile và kiểm chơi theo [workflow](docs/00-development/workflow.md#kiem-chung) là bước riêng. Các lệnh trên không chứng minh game đã chạy hoặc cân bằng.

## Đường đọc

- [Setup](docs/00-development/setup.md): clone, phần mềm, hooks, Claude/Codex và MCP.
- [Workflow](docs/00-development/workflow.md): task, code, art, review và bàn giao.
- [Công cụ và asset](docs/00-development/tooling-and-assets.md): PixelLab, preview nhân vật/quái, pipeline và quản lý nguồn.
- [Docs map](docs/README.md): owner của luật game, kiến trúc và acceptance.
- [AGENTS.md](AGENTS.md): working contract cho coding agents.

- [Ghi chú nghiên cứu](research/README.md): cơ sở tham khảo ngắn, chỉ đọc khi task cần.
