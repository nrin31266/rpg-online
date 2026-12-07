# Map02 — Thanh Trúc Viện approved-v2 integration

Artwork: `thanh-truc-vien-approved-v2`, promoted from the user's accepted
`map02-height-v1` on 2026-12-07. Gameplay acceptance: **USER_APPROVED** on2026-12-07, per the explicit Map02 checkpoint request.
Canvas 6912×2016, PPU96, world 72×21u. No new artwork or terrain changes.

## Sources and history

- `art/maps/thanh-truc-vien/`: current approved package and SHA256SUMS.
- `art-source/maps/thanh-truc-vien/approvals/`: exact prior approval/layout/scene
  and the accepted height-change record. The shared renderer and all 58 local
  PNG modules retain their previous bytes.
- `exports/thanh-truc-vien/`: resolved reference/environment modules, physics,
  height audit and spatial bindings. Frozen dummy studies exist only in the
  reference image; the environment contains zero baked actors.
- `zone-sources.json`: Map01 and Map02 use approved modules. Sandbox and Map03–08
  retain their existing source selection.

The exporter traces the existing renderer. Unity assembles Tilemaps and
SpriteRenderers; no panorama is imported as a single scene sprite.
`GameplayMapAuthoring` keeps the same zone/root, real actor instances, definitions,
portal IDs and eligibility. The original arena builder calls the same bindings.
No review player, camera, UI rig or input repair is added to CombatArena.

## Existing gameplay actor placement

Coordinates are feet in approved native pixels (top-left origin), followed by
Unity local coordinates (bottom-left origin, PPU96).

| Actor/anchor | Native px | Unity u | Design role |
| --- | --- | --- | --- |
| Phong Du | 4788,1152 | 49.875,9 | Original sword mentor |
| Diệp Lam | 5508,1152 | 57.375,9 | Original bow mentor |
| Dummy01 | 2772,1440 | 28.875,6 | Main court, slot0 |
| Dummy02 | 3312,1440 | 34.5,6 | Main court, slot1 |
| Dummy03 | 3852,1440 | 40.125,6 | Main court, slot2 |
| Dummy04 | 2124,1368 | 22.125,6.75 | Auxiliary, slot3 |
| Dummy05 | 4536,1440 | 47.25,6 | Auxiliary, slot4; accepted +36pxX |
| HV_Q2_SupplyRack | 1188,1224 | 12.375,8.25 | Original QuestProp/Q2 policy |
| SafeAnchor | 6660,1224 | 69.375,8.25 | anchor_ttv |
| HV_EntrySpawn | 6588,1224 | 68.625,8.25 | Safe arrival from Map01 |
| East EdgeExit | 6876,1224 | 71.625,8.25 | exit_ttv_to_vk |

The five `arena-0` level1 instances retain their original definition, animation,
HP, AI, hit/damage/death/respawn, rewards and legacy spawnGroup identity. The 3+2
placement hierarchy is presentation/authoring organization, not a new combat
spawn system. Home and same-height walk spans are source-bound. Original NPC
sprites, idle clocks, scale, dialogue and quest services are reused.

Q2 uses the original rack interaction, then the original personal ground drop
at rack minus0.6uX, then manual pickup through `GroundLootSession`. The decorative
source marker does not override the existing drop algorithm.

## Physics and terrain audit

Seven solid regions, twelve thin one-way overlap edges, one optional wooden
surface, two exterior boundaries and one camera-bounds trigger: 20 Collider2D,
10 PlatformEffector2D. The13 authored one-way edges are retained in source;
touching coplanar edges compile to10 continuous strips with exactly the same
union. This avoids losing platform support on internal BoxCollider2D side seams
at the existing CombatArena DEV speed1.5. Map01 keeps its prior compilation. Two overlap bodies remain fully drawn and do not produce
closed body colliders. Existing Jump/Fall is unchanged; DropThrough is not added.

`height-audit.json` is locked alongside source geometry. It records route roles,
measured jump envelopes and actor clearance. Static clearance is not runtime
traversal evidence. Approved course and hall sample gaps are288px (3u); the
optional wooden upper route needs the original two-beat jump, while source Q2
and training approaches use their authored end approaches.

## Reproduction

```sh
python3 -B art-source/maps/thanh-truc-vien/build.py
python3 -B art-source/maps/thanh-truc-vien/build.py --verify
python3 -B art-source/map-integration/export_map02.py
python3 -B -m unittest discover -s art-source/map-integration -p 'test_*.py'
```

With a clean owned CombatArena in Edit mode, use **Huyen Lo → Map Artwork →
Integrate approved Map02 into CombatArena**. Full arena rebuilding is destructive
by design; acceptance verification runs it only in an isolated copy. Never run
the full builder over another person's unsaved scene.

## Evidence interpretation

`Map02GameplayIntegrationTests` use real sessions/actors with motor/service
intents, not OS keyboard events. Q1→Q2 is executed in quest order without
DevJump: NPC menu services, real rack, real landed personal drop, pickup and
return/turn-in. NPC approach setup uses fixture placements; the Map02 Q2 route
uses the real motor continuously. Q3 kill-credit duplicate-life checks use
explicit direct-damage fixtures. Sword/Bow damage and respawn use the original
skills with explicitly labeled class/equipment presets; these do not prove a
manual Q1→Q6 class journey. Player revive simulates death because dummies do not
attack. Native keyboard/focus acceptance remains a separate check.

Temporary JSON/logs, native Unity captures, parity comparisons and the isolated
rebuild evidence live under `/tmp/huyen-lo-map02-integration/`, outside Git.


## Validation recorded before final gameplay acceptance

- Approved PNG SHA256:
  `90bf9ce71830dc9a617bc8d18b5913f3f79cd786a8b70ab53dc62235d23a6901`.
  Exact bytes match the accepted Height V1 preview. All58 local PNG modules and
  the shared renderer retain their pre-promotion hashes.
- Unity reference and actor-free native environment captures6912×2016 both have
  **0 changed RGBA pixels** against their respective source renderings.
- Eight canonical map packages: all24 build/verify/regression commands passed,
 149 Python art regressions,949 checksum entries. Map02 contributes134 checksums.
- Exporter regression:30 passed. Terrain audit confirms every authored actor
  marker has support and declared clearance, with no route-role warning.
- Full arena rebuild in an isolated copy passed. Semantic before/after comparison
  covers all9 zones, individual Tilemap cell assets/sprites/colors/matrices,
  colliders, NPC/spawn data, camera and composer. Only automatic renderer culling
  caches and internal Tilemap table indices are normalized.
- EditMode:51 passed,0 failed,0 skipped. The coplanar-edge compiler has an explicit
  native-X sweep proving its union matches every original source edge exactly;
  Map01 keeps the previous compiler policy.

The original CombatArena uses DEV run-speed multiplier1.5; the earlier movement
review prefab uses1.0. No multiplier or movement parameter was changed. The
production-only seam failure was reproduced at the existing speed and repaired
in the physics compiler, not hidden by slowing the player. The original dummy
respawn setting is25 seconds; combat fixtures read that value instead of imposing
an unrelated15-second expectation.


Protection evidence covers4824 unchanged snapshot files outside the Map02
promotion (plus the unchanged local modules/shared renderer check above).
This includes Map01/Map03–08 artwork, shared Forest kits, NSO references,
character/mob artwork and original gameplay runtime files. The existing
`MapPhysicsReviewRig` route-data addition belongs to the prior Map02 review
work; the production integration adds no new runtime movement/combat/UI code.
Five font SDF files, `packages-lock.json` and the pre-existing Map01 build-report
remain outside the task's staging/restoration scope. No files are staged,
committed or pushed in this task.


The combat fixture permits the original evasion rolls: a cast is asserted
separately from damage, and actual health loss/death is observed over bounded
normal attacks. It does not require the first attack to hit and does not change
RNG, accuracy, evasion or damage. The scene-consumer sorting assertion compares
native SpriteRenderer/TilemapRenderer art only; ColliderOverlay QA LineRenderers
are intentionally outside that artwork ordering contract.


A separate before-integration comparison also passed against the saved original
CombatArena preimage: Map01, Map03–08 and Sandbox roots/spawn data/ZoneEntry,
shared camera and composer are semantically identical. This is separate from
the subsequent full-builder repeatability comparison. Map01's linked arrival
reference is updated only where the approved Map02 destination requires it;
its geometry and existing NPC placements are unchanged.


## Final automated results

The complete PlayMode run executed68 cases:66 passed and2 failed in the newly
updated Map02 consumer/fixture assertions. The sorting fixture accidentally
included QA LineRenderers; the combat fixture incorrectly demanded damage from
the first hit despite original evasion rolls. Both fixture expectations were
corrected as described above, without gameplay changes. The two affected cases
plus the bow/revive companion case then passed3/3,0 failed,0 skipped. This is
combined coverage of all68 cases; it is not represented as a new68/68 whole-suite
run. The baseline UI sprite timing test passed in that full run; its earlier
failure remains recorded as BASELINE-UI-001, with no UI/test suppression.

Final compilation is clean. GUID/meta checker:2689 files,0 errors,0 warnings.
Git LFS fsck and diff whitespace checks passed. The original25-second dummy
respawn was awaited for every slot; all5 real homes and definitions were retained.
No production FPS claim is made. Native environment capture measured455 artwork
renderers (3 Tilemaps +452 SpriteRenderers),1748 module placements,117 imported
sprites; these are scene/build counts, not a frame-rate benchmark.


## Native user check and handoff

The user confirmed the fresh CombatArena Play session works after movement,
jump, focus changes and the F5 check. F5 correctly switches to Trúc Ảnh Lâm in
the original CombatArena quick-zone controls; F2 selects Thanh Trúc Viện. The
F5 reset fallback described in isolated-review notes does not override main
scene quick-zone input. No binding was changed. The temporary read-only input
observer was removed. Its Editor-update sampling did not capture physical key
state, so the user's direct confirmation, not those raw key columns, is the
native-input evidence.

The Editor is left in CombatArena Play Mode at Thanh Trúc Viện, near both
mentors. State was freshly initialized through the original boot, then the
existing zone-switch service positioned the player for inspection; this setup
is not claimed as a manual quest journey. The seven1125×500 Game View images
and6912×2016 native parity captures are outside Git under
`/tmp/huyen-lo-map02-integration/`. Artwork is approved-v2; gameplay acceptance
was **REVIEW_PENDING** at that handoff. The user subsequently approved it and authorized the Map02 checkpoint.


## Approved Map02 checkpoint

The user explicitly approved Map02 in CombatArena on2026-12-07. A fresh complete
PlayMode run after both fixture corrections passed **68/68**,0 failed,0 skipped
(Unity6000.5.9f1,584.292s). This supersedes the earlier66/68 + targeted3/3
interim run, retained above as history. Existing EditMode51/51, Python149+30,
949 checksums, native pixel parity0 and isolated full-arena rebuild evidence
remain applicable; no artwork or gameplay code was changed for this checkpoint.
The current acceptance record is `approvals/map02-gameplay-approved-v1.json`.
