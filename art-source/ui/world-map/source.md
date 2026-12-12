# World Map Artwork Provenance

- Asset IDs / trạng thái: `ui_world_map` (`HuyenLoWorldMap.png`), imported, AI-generated
- Tác giả / reviewer / ngày: Generated via Gemini image generation subagent / reviewed 2026-12-12
- Công cụ, model hoặc phiên bản: Antigravity `image-generator` (`generate_image`), post-processed & quantized to 448x252 pixel-art PNG (64 colors, no dither) with PIL
- Source file + PNG export + revision:
  - Source: `art-source/ui/world-map/world-map-master.png` (`1344x756`)
  - Unity import: `apps/client-unity/Assets/GameArt/UI/WorldMap/HuyenLoWorldMap.png` (`448x252`, Point filter)
- Reference URL/asset, tác giả/nguồn, quyền sử dụng: Project-generated artwork for Huyền Lộ (`Sơn hà Huyền Lộ`), no third-party map assets or NSO assets
- Phạm vi demo/release, nơi dùng: `ArenaUiTheme.worldMapSprite` → `ArenaTravelChart` (`UtilityPopoverKind.Atlas`), offline demo & world atlas UI
- Đã sửa tay / coverage đã kiểm / phần còn thiếu: Verified zero baked-in text/UI; calibrated normalized landmark coordinates for all 8 regions against Unity UI `[0..1]` overlay grid.
