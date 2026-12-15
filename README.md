# Huyền Lộ

RPG 2D online nhìn ngang trên PC: khám phá, chọn Kiếm/Cung, làm nhiệm vụ, farm và nâng trang bị.

## Bắt đầu

1. Đọc [setup](docs/00-development/setup.md), cài Git LFS và Unity đúng phiên bản.
2. Chạy `python tools/setup_dev.py`, rồi `python tools/setup_dev.py --check`.
3. Mở `apps/game-unity` bằng Unity Hub; mở `Assets/Gameplay/Scenes/CombatArena.unity` để chơi.
4. Nhận một task có đầu ra và tiêu chí đạt theo [workflow](docs/00-development/workflow.md); tra [docs map](docs/README.md) theo phần việc.

Linux có thể dùng `python3` thay `python`. Mọi lệnh bên dưới chạy từ root repo.

## Hiện trạng

Client và Dedicated Server dùng chung Unity **6000.5.9f1**. Client có thể chơi Offline độc lập. Online dùng FishNet **4.7.5** qua Tugboat UDP, ASP.NET Core 8 Minimal API và PostgreSQL 16.

`main` đã có đăng nhập, vé vào game, tám vùng và đồng bộ người chơi cùng chiến đấu và thưởng khi quái chết (ONL-01–05). ONL-06 bổ sung nhặt đồ, túi, kho, trang bị, giao dịch NPC và bình hồi phục. Xem [tiến độ và giới hạn](docs/04-production/online-handoff-and-backlog.md#online-progress).

```text
apps/game-unity/   Unity Client và Dedicated Server
apps/backend/      API, SQL migrations và integration tests
infra/docker/      PostgreSQL và API cho máy phát triển
docs/              thiết kế, kỹ thuật, art, setup và nghiệm thu
tools/             setup và kiểm tra repo
.agents/skills/    bộ skills dùng chung, có nguồn và revision
```

## Build Linux từ thư mục gốc

```sh
make unity-server
make unity-client
```

Hai lệnh dùng cùng project, chạy lần lượt sau khi đóng Editor. Xem [cấu hình Online, bản QA và cách kiểm tra](docs/00-development/setup.md#unity-build).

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
