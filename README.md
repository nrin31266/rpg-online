# Huyền Lộ

RPG 2D online nhìn ngang trên PC: khám phá, chọn Kiếm/Cung, làm nhiệm vụ, farm và nâng trang bị.

## Bắt đầu

1. Đọc [setup](docs/00-development/setup.md), cài Git LFS và Unity đúng phiên bản.
2. Chạy `python tools/setup_dev.py`, rồi `python tools/setup_dev.py --check`.
3. Mở `apps/client-unity` bằng Unity Hub; `Assets/Scenes/SampleScene.unity` hiện chỉ là scene template.
4. Nhận một task có đầu ra và tiêu chí đạt theo [workflow](docs/00-development/workflow.md); tra [docs map](docs/README.md) theo phần việc.

Linux có thể dùng `python3` thay `python`. Mọi lệnh bên dưới chạy từ root repo.

## Hiện trạng

Unity project đã có tại `apps/client-unity`, pin Editor **6000.5.9f1** trong `ProjectVersion.txt` và packages trong manifest/lockfile. Đây là project dùng chung cho Client và Dedicated builds theo [kiến trúc](docs/02-technical/gameplay-runtime.md#runtime); gameplay production và backend chưa được triển khai.

Mốc thực hiện và việc đầu tiên thuộc [roadmap](docs/04-production/roadmap.md#first-coding-slice).

```text
apps/client-unity/  Unity Assets, Packages, ProjectSettings
docs/              thiết kế, kỹ thuật, art, setup và nghiệm thu
tools/             setup và kiểm tra repo
.agents/skills/    bộ skills dùng chung, có nguồn và revision
```

## Kiểm tra trước bàn giao

```sh
python tools/check_doc_links.py
python -m unittest discover -s tools/tests -v
python .agents/skills/unity-csharp-scripting/scripts/check_unity_project.py apps/client-unity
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
