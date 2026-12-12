# Thanh Trúc Viện — artwork + physics review

Status: **REVIEW_PENDING**. Production `mock_thanhtrucvien` still uses NSO028.
No NPC/combat/quest/portal replacement has been applied. All coordinates below
are local to the map; the review scene adds origin (300,0).

Approved artwork: 6912×2016px, PPU96, world72×21u. The approved package, camera,
player movement settings and Map01 geometry are not edited.

## Height survey

| Location | Source feet / change | Height | Assessment |
| --- | --- | --- | --- |
| Most Q2 approach steps | 72px | 0.75u | Candidate single beat; verify with motor route |
| Course east entry | (2412,1512)→(2340,1368) | 144px / 1.5u | Main Q2 approach, single beat candidate |
| Hall west approach | 1440→1296→1152→1008 Y | 3×144px / 1.5u | Three separate authored steps; no direct leap to roof |
| Course overlap middle | x1224, lower1584 / upper1080 | 504px / 5.25u | Not a direct jump; use end approaches |
| Hall overlap middle | x5400, lower1440 / upper1008 | 432px / 4.5u | Not a direct jump; use west steps |
| East lower-ground shortcut | x5904, Y1440→1224 | 216px / 2.25u | Above expected short single beat; optional two-beat shortcut |
| Narrowest overlap entry clearance | 144px minus129.6px body and6px edge | 8.4px residual | Requires actual collision traversal, not image-only PASS |

Measured in this review with the unchanged motor: short single beat1.868279u
(179.3548px), held two-beat jump2.876920u (276.1843px). The 216px eastern
shortcut is above the short single-beat envelope. No artwork height adjustment
is applied before user review. Central overlap gaps are deliberately not treated as traversable jumps.
Optional proposal only, not applied: if the eastern shortcut should also be a
single-beat approach, lower its72px-wide middle ground top fromY1224 toY1296.
This changes the216px rise into144px and the following72px rise into144px;
its dependent art placements would need corresponding source edits and separate
approval. Current approved geometry remains playable with the existing two-beat
jump, while the Q2 route already passes with single beats.

The lower hall branch returns through its west entrance; no new DropThrough or
tunnel is introduced. The optional wood surface requests DropThrough in approved
proposal data, but the existing review movement provides Jump/Fall and edge exit.
This limitation is explicit in `physics.json` and does not change approved data.

## Prepared actor / transition bindings

| Identity | Proposed feet px | Local world | Source group |
| --- | --- | --- | --- |
| Phong Du | 4788,1008 | 49.875,10.5 | Hall / Kiếm mentor |
| Diệp Lam | 5508,1008 | 57.375,10.5 | Hall / Cung mentor |
| Bù Nhìn01 | 2772,1440 | 28.875,6 | Main yard |
| Bù Nhìn02 | 3312,1440 | 34.5,6 | Main yard |
| Bù Nhìn03 | 3852,1440 | 40.125,6 | Main yard |
| Bù Nhìn04 | 2124,1296 | 22.125,7.5 | Auxiliary course |
| Bù Nhìn05 | 4500,1440 | 46.875,6 | Auxiliary lower hall |
| SafeAnchor `anchor_ttv` | 6660,1152 | 69.375,9 | East safe approach |
| Arrival `HV_EntrySpawn` | 6588,1152 | 68.625,9 | East safe approach |
| `exit_ttv_to_vk` trigger feet | 6876,1152 | 71.625,9 | East EdgeExit |

The existing canonical gameplay map has one five-slot pocket
`HV_TrainingEastYard`, template0. The approved artwork splits these same five
positions into three main and two auxiliary markers. `spatial.json` preserves
legacy slot indices, original IDs and old coordinates for later binding review;
it does not create new identities or alter combat/respawn/AI. Existing Map01→TTV
arrival remains unchanged until the next approved integration phase.

Q2 retains rack interaction, personal ground item and manual pickup. Q3 retains
four valid-life kills, not four distinct slots. Both Q6 mentors remain equal
class choices. Eligibility and quest logic are not implemented in this fixture.

## Reproduction and evidence

Build using `export_map02.py`, then Unity menu **Build Map02 Artwork + Physics
Review** and **Open Map02 Physics Review**. See the parent README for commands.
Saved scene: `Assets/Gameplay/Scenes/Review/Map02PhysicsReview.unity`.

Raw images, route measurements, test job responses, parity and preservation
results are outside Git under `/tmp/huyen-lo-map02-review/`. Reference panorama
contains five approved static dummy illustrations; playable environment removes
only those illustrations so the next phase can bind real actors. Pixel parity
is checked against the appropriate source output for each role.


## Verification on Unity6000.5.9f1

- Python adapter/source contracts:6/6; existing Map01 exporter regressions:17/17.
- MapArtwork EditMode:16/16, including input lifecycle and generic physics.
- Existing MapArtwork PlayMode cases:14/14 passed unchanged.
- Map02 PlayMode:3/3; shared camera regression:4/4 (final job7/7).
- Continuous Q2 outward/return and lower-hall route:3 routes, no teleports after
  the initial spawn, zero second-beat jumps. Original motor and camera only.
- The first route attempt stopped0.1u early next to a narrow adjacent upper
  edge. The fixture now decelerates to the authored waypoint within0.015u;
  collider/artwork/motor were not altered to make that test pass.
- Native Unity reference and actor-free environment captures:0 differing RGBA
  pixels each against their corresponding source outputs; frameCount1.
- Map02 approved builder verify:130 checksum entries. Map01 verify:177 entries.
- Export rebuilt twice:30 exported files byte-identical.
- GUID/meta checker:0 errors,0 warnings. Git LFS fsck and diff check passed.
- Saved review rebuilt, Play hot reload requested, then Play stopped/restarted:
  original input enabled, runtime map enabled, Move/Jump/F5 caches matched their
  map actions. Real keyboard/focus acceptance is recorded separately.

Unity evidence: `unity-map02-reference-0.png` (approved illustrations included),
`unity-map02-environment-0.png`, `collider-panorama-0.png`, `gameplay-contact.png`,
`course-upper/lower.png`, `hall-upper/lower.png`, `gameplay-center/east.png`.
Actual collider count is23 in the physics root; environment artwork has three
Tilemaps and452 SpriteRenderers, with no baked actor sprites. Review captures
and logs remain under `/tmp/huyen-lo-map02-review/`, not in the approved package.

User approval, actual NPC/dummy interaction, combat, quest pickup and portal
activation are pending the next phase. This review intentionally has no gameplay
actor/session bindings and does not replace NSO028 in CombatArena.


Manual keyboard/focus check after rebuild, hot reload and fresh Play restart:
the user confirmed “Hoạt động bình thường” for arrows, short/held jump, F5 then
movement, and Codex↔Game View focus recovery. This is manual user evidence,
separate from deterministic motor-intent tests. A temporary read-only logger
used the wrong Move value type and was removed; its failed trace is not input
proof and no such diagnostic callback or script is stored in the repository.

Final preservation check:2756 existing protected files unchanged by SHA-256,
including all approved art/source, NSO, existing Map01 imports/exports/review
scenes, shared camera source and CombatArena. No approved checksum/approval is
rewritten. Unity Test Runner briefly persisted only the main-camera edit-time
position; that exact task-generated delta was reversed and the complete starting
CombatArena hash verified before leaving the isolated review open.
