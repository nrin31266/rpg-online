# Selected skill visual rehearsal

Sources: `art/non-map/skills/probe/catalog.json`, `fragments.png`, and seven selected icon PNGs from `art/non-map/skills/icons/`.

Exporter: `art/non-map/tools/export_skill_probe.py`; Unity authoring: `BambooProbeSkillAuthoring.Import`. The catalog records source manifest SHA256, individual fragment hashes/rects, pose/weapon placement and exact selected paint IDs0/1/46/64/17/61/67. Borrowed NSO assets follow `art-source/references/nso/SOURCE.md`; no new artwork or license is claimed.

Textures imported once for the local Bamboo/Majo player prefab: source density3, PPU96, Point/uncompressed/no mipmaps for fragments; bilinear UI icons. Runtime Sprite.Create reads recorded atlas rects, reuses renderers and destroys created sprite objects on teardown. No effect collider, gameplay hit callback or AnimationEvent damage.

R is an art rehearsal with a synthetic dummy/trajectory and100ms samples matching the selected review GIFs; cooldowns use maximum-rank local NSO SQL records (0.30–0.50s), recorded in art/non-map/skills/probe/timing-source.json. The arrow aims at the target center; the quarter-height source aim is not used. E retains the existing local basic combat. This does not implement class skill MP/CD/status/damage semantics, online authority or progression.
