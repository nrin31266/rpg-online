# Start Menu Backdrop — Provenance Record

- Asset IDs: `UI-STARTMENU-BG-001` (`StartMenuBackdrop.png`)
- Status: `reviewed`, `imported`
- Origin: AI-generated key art via built-in `image-generator` (`generate_image`), then pixelized cleanly (`1344x756` -> `480x270`, 96-color quantize without dithering) for Huyền Lộ's Point-filtered UI canvas.
- Author / Reviewer / Date: Assistant (`image-generator` subagent + PIL pixelization), 2026-12-12
- Editable sources:
  - Raw key art: `art-source/ui/start-menu/start-menu-bg-raw.png` (`1344x756`)
  - Pixelized master: `art-source/ui/start-menu/start-menu-bg-480x270.png` (`480x270`)
- Unity imported asset:
  - `apps/client-unity/Assets/GameArt/UI/StartMenu/StartMenuBackdrop.png` (`Sprite`, Single, `96 PPU`, `FilterMode.Point`, `Uncompressed`, `mipmapEnabled = false`)
  - Theme wiring: `ArenaUiTheme.startMenuBackdrop` (`apps/client-unity/Assets/Gameplay/Data/ArenaUiTheme.asset`)
- Brief / Scope: Full-screen title/auth/character-setup backdrop for `ArenaStartMenuWindow` (no characters, no baked text, no UI chrome).
