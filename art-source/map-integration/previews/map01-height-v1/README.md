# Vân Khê — height preview v1

**PROMOTED.** User-approved Height V1 is now `van-khe-thon-approved-v2`. This folder is frozen review provenance, not the current source.
The official package and current Phase02A/B exports now use Height V1. The original approval and change record are retained under `art-source/maps/van-khe-thon/approvals/`.

Rebuild with:

```sh
python3 -B art-source/map-integration/build_height_preview.py
python3 -B -m unittest discover -s art-source/map-integration -p 'test_*.py' -v
```

The only height intent is in `proposal.json`. The generator resolves that delta
against the approved source, writes this folder's `layout.json` and `scene.json`,
then runs the same approved renderer and the existing render-tape compiler.
`exports/assembly.json` and `exports/physics.json` drive the existing Unity
builders. There is no panorama-as-input or manual Unity geometry adjustment.

Unity menu: **Huyen Lo → Map Artwork → Build Map01 Height Preview**, then
**Open Map01 Height Preview**. Scene:
`Assets/Gameplay/Scenes/Review/Map01HeightPreview.unity` (not in Build Settings).
Play with Left/Right arrows, Up (hold for second beat), F5 reset; Game View must
have focus. Uses the original movement prefab/tuning/camera; no arena DEV HUD,
NPC/mob/quest/portal services. Camera ortho5.625, PPU96, canvas6048×1728 unchanged.

Changes are limited to the warehouse upper/shelf/lower and pharmacy upper/lower
plus the adjoining Hạo Vũ lower yard. Each affected surface moves one72px grid
step (0.75u), up or down. Objects bound to it translate without scaling; a few
wall-root decorations use explicitly provenanced crops so they stop at the new
lower cap. Original PNGs remain unchanged. Bottom soil edges stay at map bottom.
Two overlap visual bodies remain opaque; upper one-way and lower solid surfaces
are independent; no tunnel, new DropThrough, ladder or slope.

`height-table.json` lists absolute heights; `survey.json` lists all inherited
route-edge rises before/after. Review images are in `review/`: current/proposed
panoramas, same-scale before/after, adjusted areas and terrain-only. Material
decals are clipped by the renderer, never painted onto review screenshots.

The complete bridge/stream strip and central/western unaffected areas retain
exact source pixels. The East ground/exit stays fixed; pharmacy-bound bamboo
can extend into that view and translates with its host surface. The existing
closed-stream access limitation is unchanged, not claimed resolved here.

Actual Unity jump-envelope, short-tap before/after, continuous traversal,
Game View screenshots, source-preservation and test evidence are external under
`/tmp/huyen-lo-map01-height-preview/`. Static geometry is not proof of runtime.
No approval/checksum of the official package is overwritten.
