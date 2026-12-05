# Canonical NSO Map Matrices (`art-source/maps/`)

These 8 JSON matrices define the canonical compact NSO tile layouts (`017 Làng Sanzu` [70×15 wood recolor + NPCs left of river / along house / stairs], `028 Ký túc xá Haruna` [pure horizontal flip `4↔5` + 10-col East yard inserted before original c47..49 + 1 bottom earth pad = `60×15`, zero deletions, PhongDu & DiepLam inside hall bays + 5 dummies evenly in East yard], `110 Khu báo danh` [symmetric +1 bottom pad = 31×15 wood/stone recolor, empty PvP duel arena], `004 Rừng đào Sakura` [+3 bottom pad = 120×15, mobs across all tiers + waterfall open pond], `135 Rừng Majo` [110×15, natural West/Mid trees + bamboo groves + paths & canopies], `059 Mũi Hone` [+1 bottom pad = 60×15, top-right East exit at 6.00u + hanging deck & cliff mobs], `096 Hang kỳ đà` [51×15 evenly distributed lava-safe pockets], `097 Thiên Vương Động` [30×31 with bottom +1 bedrock row so bottom lava pit rb=1 is 100% visible + mobs on all descent tiers]), manifest objects, curated `props` (`LandmarksProps`, including `VillageProps`, `NsoProps` from `Object/3/`, and bottom-trimmed `prop_seal_pillar.png`), NSO-exact colliders (`OneWayTop`, `WallLeft`/`WallRight`, `Ceiling` from `T_BOTTOM`, `WaterBed` riverbed floors), water volumes, edge-hugging exits, NPCs, interactables, and unified `PocketTo` mob spawn pockets for every canonical zone in **Huyền Lộ**.

In PlayMode, press `F1–F8` (`Fn + 1–8` on laptops) or `Alt + 1–8` to switch directly between Maps 1..8, `F9`/`F10` or `Alt + 0` for Sandbox Arena, and `F12` or `` ` `` to toggle the DEV panel.

- Generator: [build_canonical_maps.py](file:///home/nguyenvanrin/PersonalProjects/rpg-online/art-source/maps/build_canonical_maps.py)
- Source `.bin` references: `art-source/references/nso/maps/layouts/`
- Runtime pure-C# schema & collider extractor: [ZoneMapMatrixData.cs](file:///home/nguyenvanrin/PersonalProjects/rpg-online/apps/client-unity/Assets/Gameplay/Runtime/Domain/World/ZoneMapMatrixData.cs)
- Unity scene compiler: [NsoMapMatrixBuilder.cs](file:///home/nguyenvanrin/PersonalProjects/rpg-online/apps/client-unity/Assets/Gameplay/Editor/NsoMapMatrixBuilder.cs)
- Unity Tile Palette builder (4 atlases: `NsoAtlas1_BambooPalette`, `NsoAtlas2_MajoPalette`, `NsoAtlas3_VolcanoPalette` non-snow only, `NsoAtlas4_RuinsPalette`): [NsoTilePaletteAuthoring.cs](file:///home/nguyenvanrin/PersonalProjects/rpg-online/apps/client-unity/Assets/Gameplay/Editor/NsoTilePaletteAuthoring.cs)

To regenerate all 8 matrices after updating [build_canonical_maps.py](file:///home/nguyenvanrin/PersonalProjects/rpg-online/art-source/maps/build_canonical_maps.py), run:

```bash
python3 art-source/maps/build_canonical_maps.py
```

Then run menu item `Huyen Lo/Probes/Rebuild Combat Arena Layout` in Unity (which also refreshes the 4 NSO Tile Palettes via `Huyen Lo/Probes/Build NSO Tile Palettes`).
