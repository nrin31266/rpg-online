# Map artwork → Unity — approved module integration

**USER APPROVED:** Map01 `van-khe-thon-approved-v2` / Height V1 in CombatArena,
including physics, the five original NPC bindings, existing gameplay/UI and the
shared camera refinement. The user played the main scene and approved this scope
on 2026-12-07. This is local Unity integration approval, not online/production
completion. Map02 Height V1 is now `thanh-truc-vien-approved-v2` and is integrated
into CombatArena and was explicitly user-approved on2026-12-07. Map03 Height V1 is now `suong-hoa-nguyen-approved-v2` and its 25 original
gameplay actors are approved in CombatArena. Map04 `truc-anh-lam-approved-v2`,
its24 original actors and Q11 prop were user-approved on2026-12-09. For Map05, the user approved exact Height V2 on
2026-12-10. `bach-van-nhai-approved-v2` is selected for Map05 in CombatArena,
with all25 existing actors and real spatial policies; gameplay was explicitly
user-approved on 2026-12-10: **GAMEPLAY_APPROVED**. Final full-suite validation passed116/116 (all115 previous cases plus the
evasion case); local Map05 integration is complete. See [Map05 gameplay integration](MAP05_GAMEPLAY.md).
[Height V1](MAP05_REVIEW.md) and [Height V2 review evidence](previews/map05-height-v2/README.md)
remain unchanged historical records. Map06 Height V1 artwork/height/physics was user-approved on2026-12-11 and promoted exactly to `xich-nham-coc-approved-v2`; CombatArena gameplay was directly user-approved on2026-12-11: **GAMEPLAY_APPROVED**. See [Map06 gameplay](MAP06_GAMEPLAY.md) and [checkpoint](MAP06_CHECKPOINT.md). Map07 Height V2 was explicitly user-approved on2026-12-11 and promoted exactly to `co-an-cam-dia-approved-v2`; real gameplay integration was directly user-approved on2026-12-11: **GAMEPLAY_APPROVED**. See [Map07 gameplay](MAP07_GAMEPLAY.md) and [checkpoint](MAP07_CHECKPOINT.md). Map08 now selects unchanged `luan-vo-dai-approved-v1`; local environment/motor/spatial integration was directly user-approved: **GAMEPLAY_APPROVED**. Existing PvP has no opponent or match lifecycle; see [Map08 gameplay](MAP08_GAMEPLAY.md), [checkpoint](MAP08_CHECKPOINT.md), [eight-map inventory](MAPS_INTEGRATION_STATUS.md) and [handover](HANDOVER.md).

The phase sections below preserve workflow history. Their review-only scenes
and export provenance are not additional production maps. Current production
selection is owned by `zone-sources.json` and `GameplayMapAuthoring`; historical
Phase02C export status labels describe the review data's origin.

The shared camera keeps the original movement, input, orthographic size5.625,
vertical composition and confiner ownership. Its reviewed horizontal values are
dead-zone half-width0.65u, Cinemachine X damping0.28, look-ahead0.75u,
look-ahead smoothing0.40s and physics-tick direction confirmation0.16s.
Camera reset regression covers teleport, respawn and zone changes.

The checkpoint's paired baseline/Map01 control is recorded in
[known baseline issues](KNOWN_ISSUES.md). Full PlayMode suites passed 40/40 on
the baseline and 58/58 on Map01. The unchanged inventory preview testcase also
reproduced a phase-sensitive standalone failure on both; the user-approved
exception does not modify or suppress tests.

The active Unity tree is `apps/game-unity`. The Editor reads `zone-sources.json` and verifies every spatial dependency by repository path and SHA-256. After moving a dependency, check the exporter and any downstream zone that locks its output. Run `python3 -m unittest discover -s tools/tests -p test_map_sources.py` with Git LFS assets present. Preserve approved layouts, archived file lists, checksums and review reports as evidence for their original revision.

This tooling is separate from the locked approved packages. Map01–08 are selected in the production `zones` list; Sandbox retains the original default. The Map01 adapter executes the
existing `van-khe-thon/build.render()` in
memory and traces the actual Pillow operation graph. It does not maintain a
second layout or read a panorama as an image source.

```sh
python3 -B art-source/map-integration/export_map.py --evidence /tmp/huyen-lo-map01-phase02a
python3 -B -m unittest discover -s art-source/map-integration -p 'test_*.py' -v
python3 -B art-source/maps/van-khe-thon/build.py --verify
```

`exports/van-khe-thon/assembly.json` contains resolved pixel placements, source
hashes, crop/mask/assembly operation provenance, ordered passes and four water
phases. The operation DAG records the actual approved source functions/lines.
Binary group masks become bounded, reproducible source fragments. Translucent
intermediate compositing is retained as a bounded derived group. The stream's
432×72 alpha island is composed with its module-built opaque underlay at that
exact render pass, preserving Pillow rounding in Linear Unity. The DAG records
both parents. It is not sampled from a panorama or used to flatten terrain.
`derived/` holds only those selected output fragments and the explicit canvas
colour primitive. They are regenerated by the exporter, never edited manually.

Reference and environment are explicitly separate output roles. Map01's clean
panorama contains no actor, so the two roles have identical pixels. Frozen H01
review inputs and QA/NPC/mob markers are not imported.

The schema is versioned. A future map adapter must resolve its own approved
pipeline (including effective approval overrides), then pass exact offline
reconstruction before using the same Unity builder. The Map02 adapter follows this same contract.

## Unity verification

### Repository and CI gate for map checkpoints

Unity tests and pixel parity do not replace repository validation. Before each
map milestone commit, stage only its reviewed files, then run the same checks as
`.github/workflows/validate.yml` from the repository root:

```sh
python tools/check_doc_links.py
python -m unittest discover -s tools/tests -v
python .agents/skills/unity-csharp-scripting/scripts/check_unity_project.py apps/game-unity
python .githooks/check_staged_files.py --all
git diff --cached --check
git lfs status
git lfs fsck
```

The tracked-file guard reads index blobs, including LFS pointers, rather than
large smudged artwork in the working tree. Keep `.gitattributes` unchanged unless
a policy change is explicitly approved. Intentional resolved JSON tapes and
saved review scenes can exceed 500000 bytes; inspect their purpose and add only
their exact paths to `.githooks/large-file-allowlist.txt`, as for Map01/Map02.
Do not exempt an entire map directory, raise the limit or allow forbidden media.
Run the guard again after staging; never include pending Map03–08 work merely to
make an unrelated checkpoint complete.

Verify required modules, exporters, source locks, `.meta` files and checksums in
a clean checkout/worktree with LFS objects present. Rebuild from module/source
inputs there using the map's documented commands; do not rely on untracked local
dependencies or use a panorama as input. Use repository-relative forward-slash
paths, UTF-8 and portable temporary paths. Run the checks on Python 3.12; GitHub's
Ubuntu/Windows matrix is the cross-platform evidence, not a Linux-only local run.

After committing, run `git show --format= --check HEAD`. After pushing, use
`gh run list --branch Son-world-maps --commit <full-sha>` and
`gh run view <run-id> --log-failed` to inspect the actual workflow. A checkpoint
is CI-verified only when both matrix jobs succeed. Preserve pending review work
and the unrelated font/lockfile changes while investigating any failure.

Map02 checkpoint `b9258f9` passed local Unity tests but failed both hosted jobs:
the tracked-file guard rejected four Map02 module tapes and two review scenes
whose exact paths were missing from the existing size allowlist. The correction
adds those six source paths; it changes neither the validator/limit nor artwork,
approval, gameplay, Unity source or LFS policy.

Use **Huyen Lo → Map Artwork → Build Map01 Artwork Review**. The builder imports
selected PNGs once by content hash under
`Assets/GameArt/Environment/HuyenLo/Textures/`, using PPU96, Point, Full Rect,
uncompressed, no mipmaps and a normalized top-left pivot. The target is an owned
additive temporary scene `Map01ArtworkReview_Phase02A`, at world offset (300,0).
It is not in Build Settings and has no physics or gameplay bindings. It does not
replace `MapRoot_MockVanKhe` in CombatArena. Tile placements are grouped into
ordered Tilemaps, not one GameObject per soil cell. Larger modules use sprites.

Rebuilding replaces only the owned review root/camera. Imports retain GUIDs;
different existing bytes fail closed. Closing the temporary review or entering
Play closes that scene without saving CombatArena. The original game remains
the active gameplay implementation.

`HuyenLoMapBuilder.CaptureReview(outputDirectory, frame)` renders the real Unity
camera at 6048×1728 to an external PNG. It disables post-processing/MSAA on the
owned camera, preserves the project's Linear colour space and existing material,
and restores the water animation state after capture. Review water uses its
exported 240ms cadence; no NSO water cadence or global setting is modified.

Run only `HuyenLo.MapArtwork.Editor.Tests` for this phase. Evidence, comparisons,
diff images, performance figures and test logs belong under Temp or `/tmp`, not
in the approved packages. CPU pixel parity and GPU/Linear blending results must
be reported separately. Editor measurements are not production FPS evidence.

Not implemented in Phase02A: colliders/surfaces, NPC/mob placement, SafeAnchor, portals,
quests, CombatArena replacement, the other seven map adapters, streaming.

## Phase02B: physics review only

`python3 -B art-source/map-integration/export_physics.py` resolves the existing
layout solid rectangles, overlap edges and bridge/water recipe into
`exports/van-khe-thon/physics.json`. Source hashes are checked before construction.
Visuals retain the Phase02A tape. No alpha-derived collision or NSO matrix is used.

**Build Map01 Physics Review (Phase02B)** creates the owned
`Assets/Gameplay/Scenes/Review/Map01PhysicsReview.unity` verification scene. Unity's
play-mode loader requires an asset scene; this review is not in Build Settings and
is not a production zone. It uses the existing movement prefab and copies the
existing CombatArena camera configuration. Only this review scene is saved.
Open it alone before Play: no original NPC, mob, quest, zone manager or inventory
is run alongside the movement fixture. Do not save unrelated dirty scenes.

Runtime movement is exclusively BambooProbeMotor/Input/Visual. Automated physics
routes inject public intents into that same motor; actual keyboard input is a
separate MCP/manual check. Checkpoint starts prove only isolated behavior. A
continuous route log may claim traversal only with no teleports after its start.

The approved source encloses the stream with a solid deck and full-height banks.
Trigger/bed tests are isolated; they must not be reported as continuous water
entry/exit PASS. Changing that collision proposal requires a separate decision.

The review has 16 source solid boxes (including deck/bed), 5 thin one-way edges,
one water trigger, two exterior boundary walls and one camera-bounds trigger:
25 Collider2D in the physics root. Upper overlap soil has no full-body collider.
The character uses the original prefab with unmodified movement values, input,
visuals and camera components. The two camera objects activate in Play only.
Arrows move, Up jumps/holds the second beat and F5 resets using the existing input.
The arena-only `BambooProbeDebugTools` component is removed from this review
instance, not from its source prefab. Its DEV callbacks require the combat
session and camera bindings supplied by CombatArena. The original input uses
its existing motor reset fallback when that component is absent. No arena
services are added to the movement-only fixture. Game View must have focus;
the original input deliberately disables its action map when focus is lost.

Unity test assemblies: `HuyenLo.MapArtwork.Editor.Tests` (9 tests) and
`HuyenLo.MapArtwork.PlayMode.Tests` (5 tests). The latter loads the saved review
asset, checks one continuous route through all five service points, both overlap
levels and both bridge directions, plus jumping, boundaries/camera and isolated
water behavior. It disables keyboard input only in its deterministic intent
fixture; keyboard events through the enabled original input are verified
separately. No tests or source approval claim that closed water is reachable.
Evidence and the current verification report are external under
`/tmp/huyen-lo-map01-phase02b/`; the review is not yet a production zone.

## Height V1 promotion and Phase02C

Map01 now owns `van-khe-thon-approved-v2` / `map01-height-v1`. The predecessor
approval remains byte-identical at `art-source/maps/van-khe-thon/approvals/` with
its SHA and six-surface change record. Official rendering has no preview-path
inputs and matches the approved preview in all four water phases. The original
height proposal is retained only as review provenance; running its preview
builder after promotion checks the official panorama, never reapplies the delta.

Rebuild the approved package, then run `export_map.py`, `export_physics.py` and
`export_spatial.py`. The last writes `exports/van-khe-thon/spatial.json` with
MapId `mock_vankhe`, the five existing NpcIds, Height V1 feet, spawn/SafeAnchor,
and prepared EdgeExit/arrival records. All source dependencies are hashed.

Unity: **Huyen Lo → Map Artwork → Build Map01 NPC Review (Phase02C)** then
**Open Map01 NPC Review (Phase02C)**. This saves only the owned
`Assets/Gameplay/Scenes/Review/Map01NpcReview.unity`. It clones the five existing
NPC SpriteRenderer objects and original two-frame references/native scale from
CombatArena. The small review presenter uses BambooProbeArena's original idle
clock constants without instantiating Arena's combat/DEV dependencies.

`Spatial_Map01` holds existing `WorldInteractableAnchor` spatial records for
`anchor_vankhe`, `exit_vk_to_ttv`, `exit_vk_to_shn`, plus the existing neighboring
return-exit IDs and new Map01 arrival coordinates. Neighbor destination/trigger
coordinates and eligibility stay unchanged. Records use map-local world units;
the review Transform origin is (300,0). There is deliberately no active
WorldInteractableSession, ArenaMockZoneManager, dialogue/quest or replacement
NPC interaction implementation in this review. Range evidence reuses the exact
`ArenaEconomySession.NpcInteractRange`2u. Domain SafeAnchor evaluation is tested
through the existing registry; this does not prove a live revive or transition
in CombatArena. NPC position approval and main-scene integration are pending.

Raw Unity/Python evidence, actual NPC panorama, five Game View captures, portal
and arrival diagram, spatial table and preservation report are external under
`/tmp/huyen-lo-map01-phase02c/`. No comparison/preview image or review Unity scene
is added to the official art package. CombatArena and the other seven maps stay
untouched. Bridge/water entry remains the same closed-deck source limitation.

### Review input after Editor script reload

Unity hot reload serializes private serializable fields inline. In the observed
review failure, BambooProbeInput's `map` was enabled and received native keys,
but its cached Move/Jump/F5/action fields and skill slots had been restored as
independent disabled InputAction copies. Focus recovery alone could not fix that.

`ReviewInputActionRepair` is Editor-only and limited to a MapPhysicsReviewRig in
an owned review scene. After assembly reload and entering Play, it reconnects
those13 cached references to the actions in the existing runtime map. It never
changes bindings, activates/disables maps or devices, fakes focus, injects input
or changes motor tuning. The original input retains OnApplicationFocus and
OnEnable/OnDisable ownership. The shared review builder validates the original
enabled input and actions asset, with no second PlayerInput lifecycle.

Regressions cover detached deserialized actions, activation/focus preservation,
idempotency and rejection of an unowned player. Real focus/native-key traces and
restart/rebuild evidence are external under `/tmp/huyen-lo-map01-focus-lifecycle/`.

Validation: 12/12 MapArtwork EditMode tests, 11/11 MapArtwork PlayMode tests,
16/16 exporter tests and 177 Map01 checksum entries passed. Native-key logs
confirmed left/right, single/two-beat jumps, F5 reset and movement after reset
on the rebuilt review after restarting Play. Real focus loss disabled the
original action map; returning to Game View enabled it again. Rebuild kept
collider geometry, five NPC placements and serialized motor settings unchanged.

## Phase02D: Map01 in CombatArena — user approved

`zone-sources.json` selects approved module exports for `mock_vankhe`; unlisted
zones retain the existing NSO matrix builder. Sandbox and the seven other maps
are unchanged. No replacement NSO matrix is synthesized. Legacy canonical JSON
remains the owner of existing eligibility/content metadata, while Map01 visual,
physics and spatial exports own its approved geometry and placements.

In a clean CombatArena in Edit mode, run **Huyen Lo → Map Artwork → Integrate
approved Map01 into CombatArena (Phase02D)**. This replaces only the children of
the existing MapRoot_MockVanKhe, retaining its GameObject/ZoneEntry identity and
WorldInteractables. It reuses the real NPC objects, original UI/session services,
spawn/SafeAnchor and both return-arrival bindings. It saves only CombatArena;
it never copies a review rig, camera, input adapter or NPC clone into gameplay.
The normal Arena authoring rebuild reads the same per-zone selection and applies
the same bindings. Do not run a full arena rebuild merely to update Map01.

At the Map01 Git checkpoint, the full Arena builder was executed in an isolated
copy of the project. Map01's module geometry,25 colliders,5 NPC placements and
empty safe-zone mob roster survived; the reviewed camera/composer were retained.
The seven NSO zones and Sandbox retained their authored content. Tilemap parity
compared each cell's resolved tile/sprite/colour/matrix rather than internal
cache indices; automatic renderer culling bounds were separated from authored
geometry for the headless comparison. No rebuilt scene was copied back over
the user-approved CombatArena.

The spatial export locks approved inputs and unchanged gameplay policy owners,
not CombatArena, which is a consumer of that export. This avoids a scene/export
dependency cycle. Main-scene input remains the original implementation; the
Editor-only hot-reload repair stays restricted to review scenes. Finish script
compilation before starting main gameplay to avoid the previously diagnosed
original InputAction hot-reload cache issue.

Evidence and preflight backups live outside Git under
`/tmp/huyen-lo-map01-phase02d/`. Checkpoint/service tests are labeled fixtures;
physical keyboard and a natural quest journey require separate observation.
No online/production completion claim follows from this local scene integration.


## Map02: Thanh Trúc Viện — accepted Height V1

Artwork `thanh-truc-vien-approved-v2` is byte-identical to the accepted Height V1
preview, at6912×2016px / PPU96 (72×21u). CombatArena now selects its approved
modules; gameplay integration has been user-approved. V1 approval/layout/scene
and the accepted height record are preserved under the canonical source's
`approvals/` directory. Earlier review reports remain historical measurements.

```sh
python3 -B art-source/map-integration/export_map02.py --evidence /tmp/huyen-lo-map02-integration/parity
python3 -B -m unittest discover -s art-source/map-integration -p 'test_map02.py' -v
python3 -B art-source/maps/thanh-truc-vien/build.py --verify
```

The adapter reuses the Map01 operation tape, resolver, hash imports and Unity
Tilemap/SpriteRenderer compiler. `reference.json` includes the five static dummy
reference visuals from the approved panorama; `assembly.json` excludes them.
Only the real five existing gameplay actors are used in CombatArena. Reference
and actor-free environment parity are measured separately; no panorama is
imported as a map sprite.

`physics.json` preserves seven solid regions, twelve upper-overlap source edges,
one optional wood source surface, exterior boundaries and camera bounds.
Touching coplanar edges compile to ten one-way strips with identical geometric
union:20 Collider2D,10 PlatformEffector2D. No collider is generated from the closed
upper-soil body visual. DropThrough is not added; use existing Jump/Fall and
leave the optional wood edge. Map01 keeps its prior compiler policy unchanged.

`spatial.json` binds two original mentor IDs, five original dummy slots in3+2
placement groups, the Q2 rack, SafeAnchor and existing bidirectional EdgeExit.
No NPC/mob definition, quest policy, combat stat or reward is generated here.
Use **Huyen Lo → Map Artwork → Integrate approved Map02 into CombatArena** with a
clean owned scene. Review-builder menus remain available for isolated study;
their cloned player/input rig is never added to CombatArena.

## Terrain height audits

Height V1 has been promoted. The preview and its source/proposal remain for
provenance; new builds use the official approved-v2 inputs. Both overlap sample
gaps are288px (3u); Q2 and training approaches use the accepted end routes and
144px maximum upward route links. The optional wood upper route uses the
original two-beat jump. See [height evidence](MAP02_HEIGHT_REVIEW.md).

[Terrain Height Standard](TERRAIN_HEIGHT_STANDARD.md) is mandatory for Map03–08:
audit all surfaces, explicit route roles, horizontal distance, actor clearance,
overlap and traversal comfort before review. `terrain_height_audit.py` is read-only
and its current official report is locked into Map02's export. Static analysis
does not replace real motor traversal or native keyboard/user review.

Native capture temporarily excludes renderers in other loaded scenes with a
render-only flag, restored in `finally`; GameObjects, renderer enable state and
serialized scene data are preserved. See [Unity6000.5 API](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/renderer/forcerenderingoff).

## Map02 approved-v2 — CombatArena integration

The user approved Height V1 on 2026-12-07. The official package is now
`thanh-truc-vien-approved-v2`; approval history and the old layout/scene live in
`art-source/maps/thanh-truc-vien/approvals/`. The historical review notes above
describe the earlier stages, not the current source selection.

`export_map02.py` exports the exact approved reference, the actor-free environment,
source physics and a locked terrain-height audit. `export_map02_spatial.py` binds
the two existing mentors, five existing dummy slots in 3+2 design groups, Q2 rack,
SafeAnchor and the existing bidirectional EdgeExit. No actor definition, combat,
quest policy or reward is generated here. `zone-sources.json` selects approved
modules for Map01 and Map02 only; the remaining zones retain NSO sources.

`GameplayMapAuthoring.ReplaceConfiguredZone` replaces one map's art/physics while
retaining its root, real actor instances and world-interactable identities.
`ApplyConfiguredBindings` is also called by the existing full arena authoring
pipeline. Adjacent approved zones resolve arrivals from each other's source
bindings, so build order does not restore legacy coordinates.

See [Map02 integration handoff](MAP02_INTEGRATION.md) for the current validation,
actor placements and remaining acceptance work. The native keyboard check and
the service-driven quest/combat fixtures are separate forms of evidence.


## Map03: Sương Hoa Nguyên — approved Height V1, gameplay review pending

`suong-hoa-nguyen-approved-v2` exactly matches accepted `map03-height-v1`.
The package keeps 28 original module PNGs, two overlaps, all lower terrain and
four water phases. Approval/layout/scene v1 and the seven-surface height delta
are preserved under the canonical source `approvals/` directory. The promotion
does not reapply the height delta when the accepted preview command is run again.

`export_map03.py` resolves the source renderer using the shared operation tape;
`reference.json` keeps the 18 historical artwork QA markers while `assembly.json`
contains only environment modules. `export_map03_spatial.py` selects the accepted
25-slot proposal (14 mushrooms +11 wolves), retaining the original actor slots,
definitions, levels, legacy spawn-group identity and relative patrol envelopes.
The snapshot in `inputs/map03-existing-roster.json` records the original scene
roster; runtime definitions and scene actors remain the gameplay owners.

The shared `GameplayMapAuthoring` builder replaces only NSO004's geometry/art
under the existing `mock_suonghoa` root, then binds the existing actors and
portal/spawn/SafeAnchor data. No review rig, frozen actor, new AI or duplicate
combat implementation is introduced. Map01/02 and the NSO geometry of Maps04–08
and Sandbox stay unchanged; neighbor return destinations are spatial bindings.

```sh
python3 -B art-source/maps/suong-hoa-nguyen/build.py --verify
python3 -B art-source/map-integration/export_map03.py
python3 -B art-source/map-integration/export_map03_spatial.py
python3 -B -m unittest discover -s art-source/map-integration -p test_map03.py -v
```

Unity menu: **Huyen Lo → Map Artwork → Integrate approved Map03 into CombatArena**,
with clean CombatArena in Edit Mode. The existing full arena rebuild reads the
same three-zone source selection. Run full rebuild validation in an isolated
project copy, never over the user's scene merely to gather evidence.

See [Map03 integration](MAP03_INTEGRATION.md) for actual gameplay tests, actor
coordinates, renderer/memory counters and remaining acceptance limits. Native
keyboard, service/motor fixtures and natural quest progression are distinct
evidence. Map03 remains REVIEW_PENDING for gameplay acceptance; no commit/push
is authorized in this phase. The CI preflight above applies to all new resolved
tapes and review scenes, including files not yet tracked by Git.

## Map04 approved Height V1

Map04 now selects `truc-anh-lam-approved-v2` under `mock_trucanhlam`; Maps01–04
use approved modules, Maps05–08/Sandbox retain NSO. The existing shared builder
and spatial binder retain 24 original actors and the real Q11 SealPlacement_1.
See [Map04 integration](MAP04_INTEGRATION.md) for commands, approval history,
clearance evidence, fixture boundaries and remaining gameplay acceptance.
The frozen Map04 helper remains byte-identical for Map05–07 consumers; its
approval-v2 adapter is separate. Do not reapply the accepted Height V1 delta.
