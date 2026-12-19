# Huyền Lộ — Gameplay Runtime

## Offline demo overrides

`GameplayMapAuthoring.ApplyGameplayRoutes` builds encounter groups and paired arrivals from the approved terrain. Use the clean CombatArena authoring menu after editing placement data. `ArenaMockZoneManager` owns transitions and camera framing. The camera uses positive screen Y to place feet lower and keeps authored sandbox framing. `ArenaTravelChart` stores the route layout and projects live bounds, floor colliders and combat state into the local view.

`BambooProbeInput` schedules local hunt and supply intents. The motor places the player on an authored support without resetting combat. A hunt filters by species and verifies ownership before asking `GroundLootSession` to pick up a landed drop at normal range. Zone changes and exhaustion cancel the hunt. Never accept teleport coordinates from an online client. `BambooProbeCombatSession` owns practice movement, hit checks and the result. `QuestSession` accepts a finished match only. The offline catalog and quest steps own the drop map, item, probability and counters. Production server and persistence requirements below remain separate.

**Reading guide:** [architecture](#runtime) → [maps](#map-authoring-pipeline) → [input and focus](#active-focus) → [combat timelines](#death-loot-spawning-and-action-timelines) → [art integration](#art-contract). Read the design owner for player-facing rules; use this document for data flow, validation and execution order.

BASELINE/TUNABLE values require runtime validation. These are implementation contracts; see [implementation status](../04-production/online-handoff-and-backlog.md#online-progress) for the delivered subset.

## Ownership and navigation

This document owns authority/dependencies, Local → Dedicated, clocks, input, combat/quest integration, physics, maps, UI and presentation. Design owners govern gameplay/balance; [Online](online-and-persistence.md) governs durability/recovery. [Playtest](../04-production/playtest-and-balance.md) owns evidence; [Roadmap](../04-production/roadmap.md) owns delivery order. See the [docs map](../README.md) for other owners.

[Architecture](#runtime) · [Local → Dedicated](#architecture-discipline) · [Responsibilities](#responsibility-matrix) · [Maps/physics](#maps) · [Combat data](#combat-data) · [ActiveFocus/input](#active-focus) · [Map Info](#map-info-runtime) · [Presentation](#presentation-data) · [UI](#ui-notes) · [Command flows](#item-transaction-flows).

<a id="runtime"></a>

## Runtime architecture

P0 has **one headless Unity Dedicated Game Server**, **one ASP.NET Core 8 Minimal API**, **one PostgreSQL 16 database** and N Unity 2D Clients. Two Clients are the minimum acceptance setup, not `MaxPlayers = 2`. No player-host, Party service, shard, cloud orchestration or backend combat engine.

| Component | Owns | Does not own |
| --- | --- | --- |
| Unity Client | Input, camera, UI, animation, VFX, audio, interpolation; backend login/character list/ticket requests; gameplay intents to Game Server | Damage, target HP, EXP/Gold, loot, quest/enhance/Boss/PvP results; client character state is untrusted |
| Unity Dedicated Game Server | Physics2D, movement/map validation, action timelines, combat/status, session HP/MP, mobs/Boss/PvP, contribution/threat, gameplay rolls/results; character-bound intent validation | Accounts/passwords, SQL or long-term saves |
| ASP.NET Core 8 API | Registration, seeded accounts, login, character list, session/ticket, character aggregate; durable/idempotent progression, inventory, quest, loot, Gold and Journey transactions | Physics/combat ticks, AI, targeting or rerolling gameplay results |
| PostgreSQL | Accounts/password hashes, progression, recovery checkpoints, PvP escrow/settlement receipts and active ground loot | Static ScriptableObject definitions, projectiles/AI/threat or exact live combat state |

**Connections:** Client ↔ Backend API for login/character selection/game ticket; Client ↔ Game Server over FishNet 4.7.5 with Tugboat UDP; Game Server ↔ Backend API over credentialed internal HTTP; Backend API ↔ PostgreSQL. Clients cannot award rewards or complete quests through backend calls. The backend is outside the per-frame/per-hit path. Durable changes are reported successful only after commit.

**One rules source:** Skill/Mob/Item/Quest/Map ScriptableObject definitions have stable IDs and a shared build revision. Clients receive display data. Backend API retains identifiers, definition revision and minimal data/transaction constraints; it does not duplicate damage/drop/enhance rules. Backend API does calculate PvP escrow/payout/fee/refund according to the design owner.

Game Server computes results from definitions. Backend commands require service credentials, valid sessions/IDs, expected character revision, idempotency key and a valid atomic transaction shape. Reject joins/mutations on mismatched definition revisions until synchronized. PostgreSQL migrations own schema; JSON is for config/fixtures/dev import-export, never save authority.

The current Dedicated simulation ticks at **50 Hz**. Player motor snapshots are sent every second tick (**25 Hz**). The **20 Hz** network and **60 FPS** render targets below remain tunable. FishNet message handlers validate sender/binding then call domain functions. No custom transport adapter, DI/service bus or distributed messaging. Admission capacity is configurable and separate from gameplay; characterId/playerId collections support N players. PvP MatchId has exactly two participants because it is 1v1.

Client/Dedicated share gameplay assemblies/definitions; build boundaries strip camera/UI/audio from headless Server. In `apps/game-unity/Assets/Gameplay/`, `Runtime/Domain/HuyenLo.Gameplay.Domain.asmdef` isolates pure C# rules and deterministic `IRandomSource` state (`ProgressionCurve`, `BossPhaseRules`, `GroundLootDomain`, `QuestCatalog`, `QuestStateMachine`, `WorldInteractableRegistry`) with zero `UnityEngine.UI`, `InputSystem`, `Cinemachine`, `TMPro`, or `Physics2D` references so Client and Dedicated Server share one pure domain core.

### Runtime dependencies

Under `Assets/Gameplay/Runtime`, `HuyenLo.Gameplay` references Domain and owns the offline session, UI and `Online/` interfaces, HTTP client and configuration. Neither assembly references FishNet. `HuyenLo.Gameplay.Network` depends on both and FishNet. Preserve this direction when adding a feature.

| Folder inside Network | Responsibility |
| --- | --- |
| `Client/` | Bridge implementation, prediction, remote avatars and combat HUD |
| `Server/` | Authentication, input queue, zone simulation, combat and internal API calls |
| `Shared/` | Network bootstrap, zone component, message types and public profile projection |

Folders group responsibilities within the existing assembly. Build defines control compilation. Client starts in CombatArena. Dedicated starts in DedicatedServer and loads the exported zones. See [build steps](../00-development/setup.md#unity-build).

**Tooling:** ProjectVersion/manifest/lock pin the installed Editor/packages. Client uses Input System; FishNet 4.7.5 uses Tugboat UDP. The standalone probes exercise real clients with configurable delay and packet loss. Unity Test Framework covers Editor and Play Mode tests. ObjectPool is presentation-only; Cinemachine 3 is the Client camera direction. Multiplayer Play Mode is optional on supported platforms and does not replace standalone acceptance.

See [tooling](../00-development/tooling-and-assets.md#bo-cong-cu). Add no DOTS/ECS, Addressables, Relay, prediction/rollback or cloud framework without a demonstrated slice need.

<a id="architecture-discipline"></a>

## Architecture discipline and Local → Dedicated

Input/UI creates intent → session authority validates binding/state → rules/resolver returns result/state changes → presentation renders state. Only one session owns gameplay mutation in a run. UI/PlayerScript cannot directly mutate mob HP, inventory, quests or EXP.

```text
Input/UI → Intent → Session authority → Rules/Resolver
                                           ↓
                                   Result/State → Presentation
Local: in-process session call.
Dedicated: RPC validates sender/character/session before the same domain path.
```

Keep one intent entry, gameplay clock, versioned definition source and progression/receipt commit seam. These are responsibilities, not mandatory class/interface names or a framework. Local/Dedicated share combat/stat/quest/reward code. Authority hosts the physics adapter. A MonoBehaviour may integrate physics, but UI/animation cannot own rules.

A resolver consumes state/definitions/clock; calculating damage does not require Text/Button/Animator/RPC/SQL.

| Boundary | Local slice/dev fixture | Dedicated + backend TARGET |
| --- | --- | --- |
| Intent reception | In-process session with explicit fixture actor binding | Validated sender/character/session RPC into the same domain path; N-player collections |
| Simulation | Local Session ticks physics/AI/timelines and mutates state | Headless Dedicated ticks; Client reads/interpolates, without a second authority |
| Definitions/results | Stable IDs/revision; stat/quest/loot resolver; action/life IDs | Same semantics; serialization is an adapter, not another formula implementation |
| Progression commit | RAM adapter with receipts/revisions and injected pending/reject/retry; lost on exit | Backend API/PostgreSQL; durable ACK required before persistent success |
| Admission/recovery | Explicit dev profile/reset; does not prove login/save/reconnect | Login/Select/ticket/lease/checkpoint/escrow and outage handling |

Use [UI](#ui-notes), [shared item controllers](#shared-item-ui) and [NPC/class admission](../01-design/quests-and-narrative.md#npc-service-review) for their contracts.

**Stable IDs:** Skill/Item/Quest/Map/group/slot IDs belong to definitions, independent of Inspector/list order or display name. Runtime instanceID/actionID/generation distinguish instances, lives and actions. GameObject instance IDs/sprite frames are not business identity. Reject callbacks from old lives. Client sequence/correlation does not replace authoritative result identity.

**One gameplay clock:** hits/spawns, CD/action lock, status ticks, AI and due slots share a timebase. Animator/UI cannot run independent gameplay timers; actor parts share state/phase. Map persistent UTC deadlines explicitly to session time; backend transaction/reconciler timestamps remain separate. AnimationEvents are cosmetic: skipped/duplicated frames cannot create, lose or repeat damage.

VFX collisions, sockets and render bounds are not authoritative hitboxes. Hitstop/crit shake/material audio are DEFERRED and cannot stop the authority clock.

**Dedicated transition:** replace intent, physics host/replication, admission and commit adapters while retaining rules/result semantics. G-N requires at least two Clients before content/art expansion. RAM fixtures do not prove durability; G-D requires real backend/DB. Feature tasks identify owner section/revision, CURRENT/TARGET, input/result and gate.

Gameplay/timer/Armor movement/26-sample changes or OPEN decisions require evidence and owner updates. Do not add movement locks/states/features merely to pass art/count/tests. Test rules/retries/lives/physics meaningfully; minor visual changes do not require implementation-mirroring tests.

<a id="responsibility-matrix"></a>

## Responsibility matrix

Proposed boundaries below are not existing classes. Reuse validation/transaction primitives while keeping admission and atomic deltas explicit.

| Component | Responsibility / authority | State and inputs | Boundary and idempotency |
| --- | --- | --- | --- |
| Client Inventory UI | Bag actions/pending; display/intent only | Bag snapshot/policy reasons → selection/commands | No SQL/trusted mutations; stale/reject handling and command correlation; no double activation |
| Client ItemGrid | Cells/navigation/scroll widget | Entry viewmodel → local focus | Reuse in Bag/Buy/Sell/Storage/picker; no NPC/quest rules; stable selection across missing entries/layout |
| Client ItemDetails | Stats/quantity/requirements/reason formatter | Selected entry/allowed actions → local view | Reuse across item contexts; no damage/drop/price authority; latest snapshot revision |
| Client Shop UI | Catalog/tabs/quantity/request controller | Catalog/bag/results → Buy/Sell intent | No inventory mutation/trusted Gold; timeout stays pending; retry same command ID |
| Client NPC UI | Talk/quest/service/breadcrumb controller | NPC/quest/class result → interaction intent | No dialogue grants/UI credit; wrong NPC/range rejects; no grant replay |
| Client Ground visual | Owner-filtered icon/pick presenter | Rep ID/generation/map/owner → cosmetic/pick intent | No ACL/claim logic; deduplicate/retire stale, late or wrong-map representations |
| Client Quest tracker | Action/possession presenter | Committed progress/bag/rights → pin/local cue | No text-based completion/event credit; latest revision; distinguish pending/committed |
| Client Character presentation | Pose/parts/carry/shadow | Facing/action/life/gear → VisualRoot | Preview/world reuse; no physics damage/Inventory; shared clock and stale action/life cleanup |
| Client Movement input | Axis/press semantic adapter | Bindings/UI capture → input sequence | No trusted positions/hold height; modal/stale-press cleanup; one accepted press/jump |
| Server Player Inventory | Add/remove/merge/capacity planner | Persistent stack/location/quantity; definitions/bag/revision → delta | Reuse for Buy/Sell/Pickup/TurnIn/Storage; no UI/RPC/SQL; capacity/overflow/stale reject; atomic receipt |
| Server Item ownership | Binding/location policy validator | Instance/session/quest policy → validation | No visibility-based authority; wrong ownership/quest rejects without mutation |
| Server Equipment | Equip/unequip/stat evaluator | Slot/instance state; bag/class/level → equip/bag delta | No art pose/DB formulas; capacity/off-class rejects; atomic swap receipt |
| Server Loot eligibility | Recipient/window predicates | Life ledger, level-at-death/source → immutable eligibility snapshot | No visibility/last-hit shortcuts; validate identity/special predicate/life; once per death |
| Server Ground loot | Valid position/lifetime/representation | Regular pile/deadline or personal right; map/surfaces/entitlement → generation/position/retire | No trusted Client raycast; TTL/unreachable/stale handling; one active rep per personal right |
| Server Personal quest entitlement | Bounded right/payload; durable via Backend API | Pending/Claimed/Consumed/epoch/receipt; active group/source/outcome → delta | Separate regular ownership/expiry; recover rollback/restart; dedup death/recipient/objective/epoch or staged grant, including failures |
| Server Pickup validation | Alive/map/range/ACL/capacity | Claim receipt; ground/right/bag/revision → add+claim delta | No Client-claimed state; race/full-bag/stale handling; add+claim atomic |
| Server Quest progress | History and possession-derived evaluator | Per-Quest state/RNG/tutorial ordinal/receipts/placed flags; definitions/committed inventory/events → Ready/progress | No second collection counter; wrong group/missing item rejects; event ID/source epoch dedup |
| Server Shop transaction | Catalog/price/quantity/Gold plan | Gold/bag/receipts; catalog/NPC/bag → purchase/sale delta | No Client price/quest-grant engine; overflow/vendor/timeout handling; immutable command payload |
| Server NPC interaction | Context/admission/NPC handler | Q6 Talk/class/mentor receipts; NPC/quest/class → Talk/choice/result | No animation/ambient grants; range/off-class checks; Talk gate/class receipt |
| Server MP Potion onboarding | Arm at Q6 admission; hint/Complete from accepted MP use | Armed/Completed + consume receipt; class/MP/result → onboarding delta | Independent of active quest/Q6 turn-in; reject/full MP/stale/replay safe; arm with admission, Complete with consume, no regrant |
| Server Combat/mob credit | HpLost/active ledger/death snapshot | Realtime mob identity/variant/life/contribution/active quest → immutable death result | Durable reward/progress receipts; no Backend API damage engine/VFX; terminal-pending/stale life safe; death/recipient dedup |
| Backend API Durable profile | Committed aggregate/durable authority | Profile/bag/quest/class/checkpoint; auth/DB/definitions → validated delta | No physics/targets/RNG reroll; revision/lease/credential checks; receipt lookup before revision |
| Backend API Transaction/revision | Atomic shared-result commit | Receipts/revisions/claims; immutable plan/current rows → related rows | Buy/Sell/claim/turn-in/N-recipient death reuse; no trusted Client result; rollback/unknown commit; unique ID/payload and stable lock order |
| Backend API Recovery/lease | Restore/one writer/fencing | Lease/generation/receipt/checkpoint → ticket/lease/reconcile | Rejoin/restart/escrow; no Client RAM save; duplicate/outage handling; one-time tickets and reject old writers |
| PostgreSQL | Durable ACID storage/constraints | Backend transactions → committed rows/indexes/constraints | No Unity tick/UI; startup/migration failures; unique IDs and atomic constraints |

Reuse inventory planners, item-policy validators, commit seam, UI widgets/formatters and valid-ground resolution. Keep Buy/Sell/Equip/Storage/Pickup/TurnIn handlers separate because admission/atomic deltas differ. Regular piles and personal rights have different ownership, expiry and recovery even when sharing visual widgets. Collection reads Inventory; action receipts retain history without an item-counter event bus.

NPCs need a data table/contextual handler, not a service per noun. Shared views consume explicit viewmodels; business rules do not live in a giant screen.

<a id="primary-action-responsibilities"></a>

## PrimaryAction, RNG and population boundaries

Client samples input and owns one ActiveFocus/resolver/marker, concrete intents and NPC/Map Info/HUD rendering. Menu opening cannot credit quests or validate targets/RNG/counts/prices.

Game Server validates ExecuteSkill/PickupItem/OpenNpcContext/NpcAction/LandmarkInteract, eligibility, death RNG, one regular non-boss outcome, staged grants/placements and population revisions; it does not accept opaque network PrimaryAction or trust selection as ownership.

Backend commits trusted results under lease/fencing/revisions and constraints, with atomic inventory/outcomes/entitlements/placed flags/unlocks/recovery; no rerolls, realtime combat or Client-derived population.

Runtime owns [universal ActiveFocus](#active-focus); Combat owns combat range/timelines. Q11 completion/material consumption/level/maps remain OPEN at Quest owner; default schema cannot lock them. Buy/Sell/Split/Merge/Discard/claim reuse planners but retain admission handlers.

Population observation attaches to SpawnManager lifecycle and session/map replication, not a persistent renderer-count subsystem. [Online](online-and-persistence.md#identity-death-receipts) owns durability.

**Map Chat:** Online H opens chat. Enter submits composed text while chat owns focus. G opens the hunt menu or stops an active hunt. The client clears the seven-line session buffer on world admission and renders player text literally. Dedicated normalizes NFC and rejects controls. Limit of maximum **80 characters**, **1 message / 2 s per playerId**, enforced by Game Server. Bubbles are scoped to the same loaded zone instance and recipient epoch, including private arenas. Duration and layout are at most **two lines**, **4 s** then **0.5 s** fade. No large P0 history. Server banners announce Boss T−60/spawn/death and chapter completion; small history is P1.

<a id="maps"></a>

## Unity scenes and maps

The local slice enters World with a dev profile and three roots within the [local slice scope](../04-production/roadmap.md#local-slice). Session MapId/transition checks still apply. Early combat validation does not require login. Online TARGET flow: Boot/Main Menu → Login → CharacterSelect → connecting overlay → WorldOnline at the recovery map/SafeAnchor.

A world scene has **8 logical map roots**: Village, Academy, Arena and five farm maps. Derive origins from actual bounds and separation margin; ~**200 u** is only a spike baseline, not fixed spacing/width. Validate non-overlapping bounds/colliders after dimension changes. Each farm/combat map has a fixed SafeAnchor; Vân Khê Thôn/Thanh Trúc Viện use their SafeAnchor when checkpoint coordinates are invalid.

Arena uses MatchId spawns and is not a recovery map.

`MapDefinition` owns MapId/bounds/spawn point/exit links/environment family/SpawnGroups/unlock data. The world graph connects maps; internal layout has branches, loops, high/low routes, pockets/ledges and jump/drop paths. Author exits on appropriate branches, not automatically at the far right. An existing root/asset does not grant access.

| Contract | P0 | Later optimization |
| --- | --- | --- |
| Identity | Server MapId validates combat/chat/loot/transitions | Scene visibility never replaces identity |
| Presentation | Camera/render only the current root | Streaming only if profiling justifies it |
| Observers | Other maps may still replicate; Client does not render them | NetworkHide/NetworkShow after correctness |
| Transition | Manual EdgeExit overlap or separately validated SpecialGate; authority checks source/state/unlocks before position/MapId changes | Loading polish |
| Empty root | AI may pause; global timers continue | Interest optimization |

### MapRoot, terrain and collision

Each `MapRoot` prefab/GameObject contains logical-map Tilemaps, structural visuals, physics surfaces, SpawnPoints, SafeAnchor, MapExits/SpecialGates, shallow-water regions and NPC anchors. Visual sprites cannot silently generate new collision geometry.

| Component | Layer/role | Collision and presentation |
| --- | --- | --- |
| GroundTilemap | `SolidGround`: natural earth/rock and solid structures | TilemapCollider2D + CompositeCollider2D + Static Rigidbody2D; Unity 6 Composite Operation = Merge. Horizontal tops/vertical walls only; blocks both ways |
| PlatformTilemap | `OneWayPlatform`: thin boards, scaffolds, balconies | TilemapCollider2D + PlatformEffector2D, Use One Way, surface angle 0°. With Composite, its UsedByEffector controls the behavior. Jump from below, land from above, leave at an edge |
| WaterRegion | `Water`: shallow water | BoxCollider2D trigger; WaterSlowdownTrigger checks feet/GroundCheck contact. Mild TUNABLE run slowdown on valid contact, not while airborne or on a bridge |
| BackgroundTilemap | Background/MidBackground | No collider; lower contrast/saturation than playable layers |
| ForegroundTilemap | Foreground | No collider; do not obscure nameplates, target markers, mob HP, telegraphs or loot |

**LOCKED terrain:** walkable surfaces are horizontal, with orthogonal walls/blocks/steps. No playable slopes/ramps/triangles/rotated or diagonal standable colliders. Natural earth/rock is a continuous solid mass with thickness, tops, sides and closed edges; hills use contiguous steps, not thin floating soil strips.

<a id="bamboo-nso-reference-collision"></a>

**Promoted Production Gameplay Template (`Assets/Gameplay/`):** the former Bamboo/Arena prototype has been promoted into `apps/game-unity/Assets/Gameplay/` (`HuyenLo.Gameplay.Domain` + `HuyenLo.Gameplay` + `HuyenLo.Gameplay.Domain.Tests` EditMode + `HuyenLo.Gameplay.Tests` PlayMode) with [CombatArena.unity](../../apps/game-unity/Assets/Gameplay/Scenes/CombatArena.unity) as the sole active scene template; see [Gameplay Template](../04-production/gameplay-template.md) and [verification history](../04-production/playtest-and-balance.md).

**4-Layer Template Architecture (`Assets/Gameplay/`):**
- **`Runtime/Domain/` (`HuyenLo.Gameplay.Domain.asmdef`):** pure C# rules and state (`IRandomSource`, `ProgressionCurve` Lv 1–20 / `53,100` EXP / Lv 5 reset / manual learning, `BossPhaseRules` `BossEncounterState`, `GroundLootDomain` `GroundLootContainer` / `GroundLootTable`, `QuestDomain` / `QuestCatalog` / `QuestStateMachine` Q1–Q12, `WorldInteractableDomain` `WorldInteractableRegistry`) with zero UI/Input/Cinemachine/Physics2D dependencies.
- **`Runtime/Simulation/` (`HuyenLo.Gameplay`):** scene authority adapters bridging `Physics2D` and session clocks (`GroundLootSession` with `Physics2D.Raycast` floor snap, 100-drop zone cap, bag-full keep-on-ground + unified toast routing; `QuestSession` subscribing to mob deaths/items/props/economy/skills and cross-zone navigation resolution; `WorldInteractableSession` for zone-filtered `SafeAnchor`, `QuestProp`, `Chest`, `SpecialGate` blocker toggle, and walk-in `EdgeExit` with bounce-back; `ArenaMockZoneManager` switching between the PR #4 Sandbox Arena and 5 layered mock maps plus F3 Mock Gameplay Lv 1 mode while preserving player stats/inventory/quests; `BambooProbeCombatSession` wiring `MobDeathInfo`, `SkillUnlockedMask`, `SetActiveZoneMobs`, and full `BossEncounterState` pattern execution/jump-dodge/Cuồng Mạch).
- **`Runtime/Presentation/` & `UI/`:** `GroundLootPresenter` (NSO `ItemMap` 3-state `PopIn -> Resting -> FlyToPicker` anchored at scene world root `GroundLootVisuals` with stationary grounded `Resting`—no idle bobbing—using catalog item icons and procedural coin/pouch fallbacks), `InteractablePresenter` (world-root `InteractableVisuals` with zone-filtered procedural interactables—no portal rings on `EdgeExit`—and 100% code-based procedural `Boss141` telegraphs, falling boulders, claw slash arcs, shockwaves, and `Cuồng Mạch` aura/roar FX), `ArenaFeedbackFxPresenter` (world-root pooled procedural ring + sparkle VFX on level-up, potion use, safe heal, quest ready, and zone transition), `ArenaAudioPresenter` (event-driven client `AudioClip` cue bank with null-safe fallback), `BambooProbeCamera` (vertical Y look-ahead from `owner.Grounded`/`Velocity.y` + `TriggerShake`), `ArenaWorldHudOverlay` (`ShowPlayerSpeech` overhead bubble, unified overhead focus arrow for Mob/NPC/`FocusedDropId`/`FocusedInteractableId`, NPC `!`/`?` markers, `Dư Ảnh Huyền Nham` post-Q12 boss label, live `QuestSession.TryResolveQuestTarget` guide arrows, and zone-aware `leftExitArrow`/`rightExitArrow`), `ArenaHudView` (Target Frame `[E] Nhặt` / `[E] Tương tác`, permanent top-right clickable `UtilDev [F12]` button (with `F1–F8` / `Alt+1–8` switching directly to Maps 1..8 and `F9`/`F10`/`Alt+0` returning to Sandbox), and live `Nhiệm vụ [Q]` tracker), `ArenaUiRouter` (FIFO bottom notification queue routing loot pickups, gold, rewards, quest/bag notices), `ArenaNpcDialogueWindow` (clean `"Nhận nhiệm vụ"` / `"Trả nhiệm vụ"` buttons + Q6 class choice hooks), `ArenaDevPanelView` (Sandbox vs Mock Gameplay Lv 1 switcher, 6-zone switcher, `Mở khóa lối/cổng (DEV)`, and `Boss 30% (Cuồng Mạch)` test button), and `ArenaInventoryWindow` (`SortBagBtn`, `UseManualBtn`, `SplitBtn`, `DiscardBtn`).
- **`Editor/` & `CombatArena.unity` (PR #4 `0..126 u` Sandbox + 5 Layered Mock Maps):** `BambooProbeArenaAuthoring.Build()` preserves Zone 0 (`MapRoot_CombatArena`, `0..126 u`, 32 mob slots, 7 NPCs, `map058`, bridge/shallow water, 15 checkpoints `0..14`, `Boss141` as sole canonical Boss) cleanly without interactable clutter, and builds 5 inactive layered mock maps using the same `LayeredMapBuilder` tilemap/water/bridge/suspended-deck pipeline: `MapRoot_MockVanKhe` (5 Village NPCs), `MapRoot_MockThanhTrucVien` (Phong Du & Diệp Lam, stepped Q2 course, 5 Dummies), `MapRoot_MockSuongHoa` (Nấm Yêu Lv 2 + Sương Lang Lv 4 + shallow stream/bridge), `MapRoot_MockTrucAnhLam` (waterfall, bridge, suspended decks, Trúc Giáp Thú + Linh Biến + Huyền Nhãn Phong), and `MapRoot_MockCoAnCamDia` (Cổ Ấn Đao Vệ Lv 20, `SpecialGate`, isolated `Boss141`).
- **Interact fallback priority (`ArenaUiRouter`):** unified `FocusedDropId` / `FocusedInteractableId` focus arrow & `[E]` Target Frame with `Tab`/click cycle `NPC (<= 2.0 u) -> GroundItem (<= 1.5 u) -> WorldInteractable (<= 2.0 u) -> Attack`.

**Owner-requested Arena map58 comparison layout:** reuses the 63×14 source cell matrix at X30–77.25u, retaining independent per-row T_TOP surfaces, roof/bottom lanes and T_LEFT/T_RIGHT wall faces. These source-style tops permit upward passage; player descent from platforms is via edges. Boundary columns are opened and joined to existing ground/river banks. See the [layered terrain study](../04-production/nso-layered-map-research.md) for visual underlay, foreground water, independently authored surfaces and shallow earth beds.

The template also includes DEV cross-class testing, 4-tier rarity rendering across all 50 catalog items (`ArenaItemCatalog`), sticky airborne focus retention with `KeepTargetInPack` enabled by default, non-blocking player hit flash, and NSO-sourced revive + 2s invulnerability VFX (`nso-revive-ring` + `nso-revive-sparkles`).

**Runtime & Performance Architecture (`Assets/Gameplay/`):** single-player client simulation runs in `BambooProbeCombatSession` + `ArenaEconomySession` with immutable ScriptableObject definitions and intent-based input (`BambooProbeMotor`, `BambooProbeInput`). Key client runtime safeguards:
- **Zero-alloc Physics2D & cached surface lookups:** non-allocating `Linecast` / `OverlapPoint` reusable hit buffers, pre-cached `ContactFilter2D` masks, and `Dictionary<Collider2D, bool>` surface caching replace per-frame `*All` allocations and `GetComponent` calls.
- **Pooled UGUI floating combat text & Canvas isolation:** per-entity `OnGUI()` combat labels are removed in favor of an event-driven 24-slot UGUI `FloatingTextLayer` pool inside `ArenaWorldHudOverlay`; `ArenaWorldHudOverlay` and `ArenaInventoryWindow` each own isolated nested `Canvas` components so world bars, damage popups, and inventory updates never dirty the entire root HUD canvas.
- **Idle-path gating & UI throttling:** `ItemEnhanceOrbitGraphic` throttles orbit comet redraws (~24 Hz); inactive `BambooProbeNsoChain` components self-disable `LateUpdate`; IMGUI debug helpers disable `useGUILayout` when hidden; `ArenaDevPanelView` caches scene references instead of calling `FindAnyObjectByType` inside UI updates.
- Water surface traversal keeps surface feet just beneath foreground tiles without speed penalty, transitions cleanly to bottom dive after `0.18 s` idle or `Down/S`, and only re-arms surface walking upon jumping back into water. See [Gameplay Template](../04-production/gameplay-template.md) for controls and layout details.

BossCombatArea is a Cổ Ấn Cấm Địa region, not a separate scene/root/portal or Lv20 gate. Bounds and normal-spawn exclusion follow World. Water flow/ripples are cosmetic; slowdown/depth are TUNABLE, without swimming/drowning/fluid simulation.

**Camera:** follow only the owner character. While dead, follow its authority death anchor, not pop/fall VisualRoot offsets. On transition update the root confiner and snap/cancel offset damping; invalidate caches after shape/lens changes. Do not follow a remote player.

The shared [BambooProbeCamera](../../apps/game-unity/Assets/Gameplay/Runtime/Movement/BambooProbeCamera.cs) uses a world-unit horizontal dead zone and bounded look-ahead. Direction confirmation samples consecutive physics ticks; horizontal offset smoothing and composer settings update in LateUpdate before the Cinemachine Brain, which remains the sole output-transform writer. Idle relaxes the directional offset to neutral. Teleport/respawn cuts clear confirmation, smoothing velocity and shake; confiner and zoom ownership stay unchanged. Inspector values remain **TUNABLE**; the current Map01 profile was user-reviewed in CombatArena (see the [integration checkpoint](../../art-source/map-integration/README.md)). These are not new locked movement rules. Rigidbody interpolation, input and authority positions are not changed for camera smoothing.

**Authoring gate:** first validate one representative farm room. Preserve quest anchors `DS2`, `DS3–DS6`, `TA4`, `TA6`, `XN1–XN6`, `HT4–HT5`, `HT_BossLandmark`, stable authored IDs such as `TA5`/`BV1–BV5`, SafeAnchors, a **6–8 u** safe entry strip, village retreat routes and reachable loot.

Population follows the [World authoring plan](../01-design/world-and-content.md#world-farm), not a second runtime catalog. Spread independent SpawnGroups across terraces/branches; avoid one **8–10-mob** blob. A representative view may show **5–8+ mobs** across **2–3 levels**, with independent AI/aggro and no chain alarms. No normal spawn/patrol in Huyền Nham Cự Thú's BossCombatArea.

New `DS7+`, `TA7+`, `BV6+`, `XN7+`, `HT6+` groups use stable authored IDs; cached `SpawnSlot.level` equals `MobDefinition.fixedLevel`, never randomized within an identity. Final population/group totals remain OPEN/TUNABLE: measure traversal, run-back, contention, CPU and bandwidth. Separate patrol/aggro using WalkRegion and actual geometry; do not impose one center-distance rule everywhere.

Linh visual scale does not scale hurtbox/aggro/leash; definitions and PHY-01 govern physics.

MapDefinition access checks include `requiredLevel`, `unlockFlag` and required quest IDs in **Completed**, not ReadyToTurnIn/counters. Locked exits explain the reason. Each player has its own MapId; Server root activity uses the whole player collection, never one Client's local map. Render filtering cannot disable another player's simulation/NetworkObject.

**Transition/anti-pingpong:**

- EdgeExit stores authored `targetMap`, `targetExit`, `spawnAnchor`. Validate alive state, source MapId/generation, manual movement into the exit and destination level/unlock/Completed quests. Never accept arbitrary Client coordinates/destinations.
- SpecialGate has owner-specific activation: Huyền Môn validates committed restoration/access under Q11 (final interaction OPEN); Luận Võ Đài requires an accepted challenge. Not every passage is a generic Interact.
- Place destination spawn outside the return trigger, **2.5–3 u** inside as the safe-inner-offset baseline. Keep `isTransitioning`; re-arm after leaving the safe region or the configured grace, as defined by the transition contract.
- One pending transition per actor; dedup triggers/requests. Locked rejection reports once; leave/re-enter the exit to retry. Commit destination checkpoint before sending the Client snapshot; failed commit keeps source state/position. Clear old-map targets, threat, pending actions and visuals.

<a id="timed-fast-travel"></a>

**Na Di Phù — planned P1:** a separate explicit travel intent uses the same transition validation/commit path, without pretending that the actor overlapped an EdgeExit. The Client submits a destination MapId, never coordinates or a trusted expiry. Authority validates the [World access/state rules](../01-design/world-and-content.md#fast-travel), server-owned validity window and authored safe destination; one request remains pending until the checkpoint commits. Reject/cancel before acceptance preserves source state; replay returns the existing result. Do not consume one item/charge per trip or restart the validity window on travel/reconnect. An already accepted trip resolves once even if expiry passes while commit is pending. UI entry, activation/start-of-validity and combat/cast interruption policy remain OPEN in the design owner; no runtime implementation is claimed.

<a id="map-authoring-pipeline"></a>

### Unity Editor → one map source → Client/Dedicated

[OnlineBuild](../../apps/game-unity/Assets/Gameplay/Editor/OnlineBuild.cs) keeps Vân Khê Thôn in the Client startup scene. [ClientMapArtwork](../../apps/game-unity/Assets/Gameplay/Editor/ClientMapArtwork.cs) moves references to large static background sprites of the other Offline regions into temporary per-region Resources. It verifies renderer order before clearing those references on the build copy of `CombatArena`. [ZoneLayerBinding](../../apps/game-unity/Assets/Gameplay/Runtime/Presentation/ZoneLayerBinding.cs) loads the sprites when the region becomes active and releases its references on exit. Animated water, collision, authored scenes and the exported Online regions keep their own references.

The build removes `Assets/HuyenLoBuildLayers` on exit. If interrupted, inspect any leftover folder and its meta file in the build workspace before retrying. Both Client and Dedicated builds reject an occupied path to keep temporary Resources out of Dedicated.

**STRONG DIRECTION; representation/build mechanism OPEN.** Unity Editor is the main authoring interface: paint Ground/Solid and Platform/OneWay in their layers; place background/foreground, water and markers in Scene View/Inspector. Import terrain into Tile assets/Tile Palette; select/paint/erase/replace and review through the game camera. Palette selection is not authority.

Cosmetic replacement retains surfaces/collision unless explicitly editing semantics. Hand-entered matrices/coordinates or `.unity` YAML are not the production authoring workflow. [Art](../03-art/art-and-visual-production.md#map-editor-workflow) owns visual import/readability.

MapRoot markers include SpawnGroup/SpawnSlot, HomeRegion/WalkRegion, applicable SafeAnchor, NPC anchor, EdgeExit/SpecialGate, Landmark and BossCombatArea. Names/hierarchy are conceptual; do not add a second graph/spawn catalog. Tile geometry must remain authored grid/orthogonal surfaces after artwork replacement.

Validate [Tile.ColliderType](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Tilemaps.Tile.ColliderType.html) and imported physics shapes at P08/P09; no separate collision engine.

Client and authority share MapId/revision, logical surfaces/collision, regions and stable anchors. MapDefinition remains owner. Shared Scene/Prefab with presentation stripping, Editor-baked logical data (conceptually MapRuntimeData), or a hybrid are still OPEN at G-B/G-N. Derived data cannot be edited independently; validate/refresh baked revisions before running/building.

No class/schema/serialization/custom-binary-format lock is implied.

| Representation | Shared-source data | Boundary |
| --- | --- | --- |
| Client | Sprites/textures, layers, ambience, mob/projectile/VFX/UI/audio and required view data | Reads authority state/results; does not infer geometry/range from sprites/sockets |
| Local/Dedicated authority | MapId/revision, surfaces/collision, positions, spawn/regions, AI/stats/actions/results/status/access | Gameplay does not require texture/sprite dimensions; removing visuals retains geometry/markers/timers |

Strip/exclude presentation where practical while retaining needed Physics2D/gameplay data. Headless alone does not prove dependency stripping; validate actual assembly/build/bake artifacts. [Dedicated optimizations](https://docs.unity3d.com/6000.3/Documentation/Manual/dedicated-server-optimizations.html) inform, not replace, acceptance.

Editor tooling is not implemented. Prefer small Scene handles/Inspector helpers: Add Spawn Group/Slot, NPC Anchor, Exit, Landmark, Validate and optional Bake/Refresh Runtime Data; diagnostics identify object/error and stable IDs. Map authors use GUI. Do not lock window/classes or build a large map editor/YAML generator before the room probe.

**Validator contract, not implemented:** validate authoring and exported representation against approved World/Quest definitions, without invented thresholds:

- Duplicate MapId or anchor/group/slot IDs in the defined scope; missing MobDefinition or cached level/fixedLevel mismatch.
- Invalid slot group/region/surface; ground mobs need valid support, flying Ong need valid bounded flight/engage lanes, not ground slots. Reject out-of-bounds Home/WalkRegion and normal slots/WalkRegions inside BossCombatArea.
- Unsafe/unsupported SafeAnchor; Arena checks match spawns rather than recovery anchors. Missing/wrong-map NPC; missing exit destination/spawn anchor; invalid re-arm. Reciprocal links only where the transition contract requires them.
- Nonsemantic colliders on background/decor/foreground, natural one-way terrain or missing structural/support cues. Data validation cannot prove readability; P08/P09 still needs human review.
- Missing approved quest anchors/landmarks/gates and stale baked revisions. Report unresolved Q11 map/position/order/endpoint bindings; do not turn scenery seals into restoration targets or decide placements/access. Markers do not define standard MobIdentity credit whitelists.

Round-trip/cosmetic replacement use [P08/P09 and G-N Dedicated](../04-production/playtest-and-balance.md#map-mob-vfx-validation). Tooling polish/RuleTile follow [room micro-slices](../04-production/roadmap.md#art-workflow).

<a id="combat-data"></a>

## Combat definitions and state

| Definition/state | Required data | Validation |
| --- | --- | --- |
| SkillDefinition/profile | Stable SkillId, class, UnlockLevel/ManualRequirement, slotIndex; power/MP/CD/primaryEligibility/propagationPolicy/maxTargets/timeline/status/presentationProfileRef | SinglePrimary/PrimaryProximity/SnapshotSpread/PrimaryExplosion; no skill-name branches, SkillRank or generic graph editor |
| SkillAcquisitionState/PassiveDefinition | LearnedSkillIds; four passive IDs with class/unlockLevel/icon/tooltip/effect parameters | Manuals unlock active skills; class+level derive passives; no rank/points/duplicate flags; small effect enum |
| CombatRequest | Character binding, correlation/sequence, requested SkillId, target identity/life/MapId, facing/aim intent | Authority validates binding/alive/map/capability/MP/CD/lock/range/target; Client cannot choose a trusted result actionId |
| HitResult | Authority actionId, targetId/life generation, hitIndex, evade/crit/damage/remainingHP | Cosmetic playback only; exact wire/time fields remain proposals below |
| MobDefinition | mobIdentityId/fixedLevel/baseRigId/paletteRef; stats curve, capability/profile, movement/range/timeline/hit shape/projectile presentation, loot/sourceProfileRef, linhBienEligible | Seven fixed-level identities/seven body rigs; reuse AI profiles independently of body rigs; curves evaluate fixedLevel only |
| LinhBienModifier | Stat/reward modifiers, visual preset, variant tag | Apply once to base runtime; no duplicate base identity/rig |
| SpawnGroup/SpawnSlot | mapId/groupId/slotId, mobIdentityRef/cached level/spawnPosition; HomeRegion/HomeSpan/WalkRegion/SurfaceId/AggroRange/LeashRegion; deadline/generation/natural variantState/cap occupancy | Authored regions own routes/aggro; cached level equals fixedLevel; respawn preserves identity |
| ItemDefinition/Instance | templateID/instanceID/GearSlot/rarity/enhancement/count, stat lists; optional buyPrice, explicit sellValue, policy/stack-key/binding refs | No UI-position stats or fake buyPrice for drop-only items; tutorial/vendor instances remain distinct |
| QuestDefinition | prerequisiteQuestIds/requiredLevel; ordered typed objectiveGroups/MobIdentityRefs/special actor-or-variant predicates/markerIds/counts/collectionRngPolicyRefs/stagedGrantRefs/restorationTargetRefs; giver/turn-in/rewards/unlockFlags | [Quest owner](../01-design/quests-and-narrative.md#quests-story) governs content; exact Q11 fields OPEN; no second quest catalog |
| QuestProgress per QuestId | State/activeObjectiveGroup/typed counters/optional Q4 tutorialOrdinal/RNG receipts/entitlements; restoration/claimed/staged flags, selected mentor/ring where needed | Per-character/per-QuestId state; backend revision/receipt commit |

Author all **12 QuestDefinitions Q1–Q12 and the actual full route** from the start; G-L executes Q1–Q6 but does not reduce definitions/runtime to six quests. This table describes domain needs, not a locked wire schema. Authority creates/binds actionId after validation; client correlation/sequence is not result/action/life identity. Local uses RAM commit; a local ACK is not durable.

## Quests, items and derived stats

**Quest runtime:** proposed `Dictionary<QuestId, QuestProgress>` with committed state in PostgreSQL. Q9 and Q10 may both be Available/InProgress; a single `currentQuestId` cannot be the only source. UI may pin the main route while retaining optional progress. Only the active objectiveGroup accepts events.

Standard kills validate MobIdentity and player/mob sameMap at death; landmarks/placed/Boss/variants use typed predicates, not generic sourceIds/group whitelists. Q6 admission activates equip/learn/confirm before the next action. Q7 checks the owned ring instance at ≥+1 without forcing re-equip when already worn.

QuestState: Locked → Available → InProgress → ReadyToTurnIn → Completed. EligibilityService checks **all prerequisite IDs and requiredLevel** from the graph, not implicit Qn−1. Missing level returns Locked/reason/nextLevel to NPC/HUD without an Available marker.

QuestService receives successful Server actions with eventID/characterId/MapId/targetId and needed payload: `NpcTalked`, `RegionVisited`, `ItemPickedUp`, `ItemEquipped`, `ItemSold`, `ConsumableUsed`, `MobKilled`, `AttributeAllocated`, `ManualLearned`, `SkillUsed`, `EnhancementSucceeded`, `PvPCompleted`, `BossEligibilityAchieved`. Validate QuestId/active group/target and replay before progress.

Failed pickup/equip/sell/use/enhance emits no success event; full-resource Potion use emits no Used. An action's inventory/character change and qualifying progress commit in one transaction with immutable commandId/payload; publish durable success after ACK.

Potion accepted gameplay/ConsumableUsed follows the Server timeline, with durable consume/onboarding/progress in one receipt under [Potion durability](online-and-persistence.md#potion-durability). MP onboarding reads the accepted result separately, not Q6's active-group Used objective. Keydown/click/UI claims grant no credit; no large event bus is needed.

**NPC resolution/admission:** use [NPC/service definitions](../01-design/quests-and-narrative.md#npc-service-review); Server resolves mentor from class/quest state, not Client turnInNpcId. Commit class/`ClassChosenLevel`/mentor/grant/active group/onboarding Armed together. Replay cannot change mentor or regrant. Display/ownership changes preserve stable IDs.

TurnInRequest validates connection/character binding, ReadyToTurnIn, resolved NPC, sameMap/range/claimedFlag. Atomically consume exact collection items/bindings, reward, complete, update story/unlock/summary eligibility and clean entitlements. Preflight net bag capacity **after consume and compatible reward merges**, computing actual extra X slots.

Insufficient capacity keeps Ready and returns reason+X; no partial reward/early cleanup/unlock. Retry returns the receipt. Objectives only make Ready, not teleport/auto-turn-in. Q12 completes Main Story/Chapter III while play continues.

**Staged grants:** `(characterId,QuestId,grantId)` receipts grant once and retain pending rights on full bags. Q4 armor/sample are real supply; expiry/reconnect recreates an unclaimed right with the same instanceId, not another reward. Armor stays bound until equip, sample until sale. Q6 supplies weapon/manual before learn/cast; spent≥1 accepts previously allocated points, including pool0.

Reserved MP Potion I has guaranteed step-appropriate supply/receipt. QuickMP prioritizes it while Armed/not Completed per Items; accepted MP use completes onboarding separately, without blocking Q6 or requiring use at full MP. Hints/reconnect cannot regrant.

Q7 grants a ring only if missing, retaining selectedInstanceId/binding against sell/drop until confirmation; reserved stone/Gold only for needed +0→+1, not when already ≥+1. Entitlements track pending/spawned/claimed/consumed; creation only at the valid step. Retry is not a new grant. Q12 Boss credit and turn-in have separate receipts; NPC notification creates no second pile.

**Manual learning:** six manuals map to six class SkillIds. Validate class/level/S1 prerequisite for S2/S3/boundCharacterId per owner, ownership/alive/idle/no pending action/not learned. Book consumption + learned SkillId commit together. S2 retains S1; S3 does not require S2. CDs are keyed by SkillId; learning/switching slots never resets deadlines, and RunningAction retains its profile snapshot.

Passives derive from class+level. SelectedSlot is UX, not cast authority or a DB subsystem. Manuals have no cooldown; grant/learn receipts prevent duplicates, skills own CDs.

**Tutorial supply:** validate QuestId/InProgress/active step/source/generation/receipt before creating grants/ground/entitlements. Outside the step only regular loot may appear; no future-step rights. Valid retries retain itemInstanceId without rerolls/retroactive kill credit. Khuyết Nhận Kiếm Q3, Q6 Potion, Q7 ring/resources and Q12 rewards must remain safe across full bags/reconnect/replay.

**Collection/credit:** required possession derives from committed bag per [Quest owner](../01-design/quests-and-narrative.md#quest-collection), not a second counter. Pending rights are not possession. Pickup validates/commits on Server. Check active QuestId/group, typed MobIdentity/special predicate and remaining need.

Record activeQuestId/objectiveGroup/targetGeneration with ActualHpLost in a quest-qualified ledger; pre-accept/wrong-step damage cannot become retroactive credit. Whole-life reward/threat ledgers remain separate.

At death snapshot active groups **before transitions**. Kill counters Q3/Q4/Q5/Q12, Q4 tutorial ordinal, collection RNG success/failure and bounded personal rights are typed paths, not a generic guaranteed ordinal. Roll once per death/recipient/objective/epoch; persist the immutable outcome with receipt/revision. Level penalty does not block quests. Serial caps include bag + outstanding rights.

N players have separate progress; Talk/Equip/Use/Enhance/Region/PvP do not share or use last-hit credit.

Q11 follows material Collect RNG → Lâm → Bách/gate/restored grant → three placements under [Quest direction/OPEN decisions](../01-design/quests-and-narrative.md#q11-restoration). Grant receipts pin the three fragment identities/bindings and pending rights on full bags. Encoding/delivery needs a spike, not fake direct-add pickup.

Placement validates target/fragment/quest epoch/map/range/active policy and atomically consumes the matching fragment + durable flag + receipt. Access/completion evaluates committed flags and approved policy, not possession of consumed fragments. Runtime defaults cannot choose endpoint/order/level.

**Inventory additions:** fill compatible stacks first, then new stacks up to capacity. Commit all quantity or retain unchanged ground/pending. Compatibility includes template/binding/instance flags; tutorial/manual-bound never merges with unbound. Explicit Sort-Merge/Split/Discard follow Items/Roadmap; auto-stack does not depend on Sort UI.

**Equipment evaluator:** ItemDefinition retains `GearSlot`, `rarityPrimaryStatIds`, `enhanceStatRules`, `fixedSlotBonusDefinition`, `equipLevel` under [Items](../01-design/items-and-economy.md#gear-economy). Each equipped item contributes both MaxHP and MaxMP. Read the six slots, stat families, and bonuses from the item rules. Base ACC/EVA in a rarity family scale with rarity only. Apply flat per-level gains and Tinh Hoa after scaling. Base crit and the movement bonus from Armor stay fixed.

Six class weapon templates remain distinct, not wearer-dependent stats. Drop/buy eligibility differs from equip; class/equipLevel checks run at equip/transfer preview and commit, not inferred from MapId/source. Respect enhancement caps, level-derived Tinh Hoa and locked/unlocked tooltips; HP/MP tuning does not change prices/sources.

**Character evaluator:** use the design owner, not copied formula tables. Commit actual admission level as `ClassChosenLevel` with class; retain through level-up/reset/reload, absent for Tân Lữ. Bow's slower HP growth starts after admission level; late admission cannot remove existing base HP and VIT stays equally effective.

Sum base/attributes/items after rarity/enhance/flat/Tinh Hoa, then foundation passive exactly once. Keep fractions until damage/UI rounding; never incrementally add stats on equip/load. Level-up/class/equip/transfer/reset share an evaluator. After ACK preserve then clamp currentHP/MP, without ratio-heal/revive. New sessions restore checkpoint HP/MP then clamp; Food/status/CD survive only same-session resume.

Mastery affects direct skill hits at valid distance, not novice basic/Bỏng/proc chance; source snapshots at cast, target/distance resolves at hit.

**UpgradeTransferCommand:** sourceInstanceId/targetInstanceId/commandId/expectedRevision. Validate sender, bag ownership, different IDs, slot/band/class/equipLevel/tutorial binding. Same band or exactly next band only, never I→III. Preview/commit share the evaluator; reject no-gain before mutation; no RNG.

One plan consumes source/cost and updates enhancement on the **same target instance**, committed in one receipt; never consume then spawn a copy. Retry returns original target/result even after source disappearance; one winner for concurrent source claims. Failure preserves committed state without respawning the source. Equip is separate, no auto-equip or new slot required.

## Death, loot, spawning and action timelines

**Death/reward:** instanceID is a UUID unique across restarts, not GameObject.GetInstanceID or authored slotId. deathID=(instanceID,generation). Before quest/EXP changes, snapshot RuntimeMaxHP/ActualHpLost ledger, contributor MapId/position/alive/connected/lastDamageAt and **pre-reward level**; sort by stable characterId. DoT credits its real source, not last hitter.

Reward/quest/Boss eligibility have different owner predicates, not one shared recipient list. Excluded shares are not redistributed. TopDamage uses the whole-life ledger without fallback around level suppression. Commit immutable roll/recipients/receipts before publication; same-death retries never reroll.

**Shared loot:** Normal/Linh has at most one optional regular outcome per death from the Items weighted category pool; Boss retains independent channels/exclusive gear. LootRecord carries itemInstanceId/deathId/MapId/deathUtc/ownerId, contributorSnapshot with playerId/levelAtDeath, and deadlines. One OwnershipPhase(deadlines,now) plus mode-specific pickup predicates.

TopDamage eligibility100/0 decides the regular set **before** rolling; no level RNG gate/fallback. Fixed mob identity/level chooses band/slot pool; MapId only chooses material where Items specifies it. Death-ledger contributors use captured level for pickup; later arrivals use current level. Recheck map/alive/distance/capacity/window; leveling from this kill does not remove existing rights.

Capacity rejection preserves ground. [Online](online-and-persistence.md#persistence) owns transaction/durability shapes; Runtime produces immutable death/claim payloads and finalizes durable rewards only after adapter success.

**Spawn arbitration:** Server cap occupancy/MapId records slotId/life/generation. Serialize due slots by stable slotId on the simulation writer. Spawn reads identity/fixedLevel/position/group, evaluates its curve and applies the natural Linh modifier once under [World](../01-design/world-and-content.md#linh-bien); Lv1–7 do not roll. Initial population uses the same path.

Return/root wake/reconnect do not reroll an existing life. No waiting set, Q8 reservation/forced promotion or quest retry machinery. Death respawn deadline **25 s** is BASELINE/TUNABLE. Terminal-pending cannot release cap admission/respawn before finalize. Exact deathUtc/cap-release/due ordering requires [A15/TECH-01](../04-production/playtest-and-balance.md#pending-ordering-probes).

Map Info living count decreases at Server terminal state, independently of cap timing; count0 cannot grant a new random Linh slot before finalize. Both views read the same lifecycle record.

Boss stats/schedule/shapes belong to [World](../01-design/world-and-content.md#world-farm). One action at a time; three rock regions do not double-hit. Geometry/dodging/cadence need PlayMode. Q12 does not spawn Boss; death credit, loot and turn-in have separate receipts.

**Combat execution:** [Combat](../01-design/combat-and-character.md#target-propagation) separates acquisition/propagation/presentation. Action primary identity is immutable. Player damage validates profile eligibility/range, not slash geometry. Per the2026-11-13 wall decision, terrain walls reject both player and mob attacks at start and resolve; novice basic approach cannot bypass the wall check. Primary-to-secondary propagation/one-way geometry still needs the profile probes. Sword proximity queries around primary at resolve; Spread start batches and Hàn valid-primary explosion are distinct policies.

Mob melee/Boss geometry keeps its own positional-dodge contract.

ActionTimeline validates requested SkillId/class/learned/level/weapon/MP/per-skill CD/common lock/primary eligibility/range. Accepted start creates actionId/life/startClock and snapshots SkillId/profile/source stats/passive/origin/facing, committing MP/CD **once**. RunningAction never reads mutable selectedSlot.

One timeline serves novice basic and PrimaryAction combat intents; class characters have no zero-MP Normal Attack or RepeatOnHold. Design owns TUNABLE S1/S2/S3 cadence/MP; S2 can be frequent farm use, so S1 is not hard-coded as default attack. [Pending/buffer](../01-design/combat-and-character.md#pending-cast) owns readiness semantics.

The owner-approved2026-11-30 opt-in auto modes are an input intent source: Stationary repeats the selected skill when ready without approach; Approach may request the existing bounded same-floor assist. Each attempt uses the same session validation/MP/CD/action timeline. The Client does not apply damage or waive validation. Manual hold still creates no repeated intent. Movement, explicit stop, modal/DEV, focus loss, death/reset/map lifecycle or insufficient MP stops auto; failed assist stops instead of retrying. The current Arena controller is local only; transport/reconnect lifecycle and multi-client validation remain unimplemented.

**Arena action/assist correction2026-11-30:** the shared local session action clock gates the motor: ground casts zero horizontal velocity and ignore new Move/Jump until common lock expires; air casts retain existing horizontal momentum/gravity while ignoring steering/jump. Presentation anchors source channels to the accepted origin/facing, so later locomotion cannot mirror an emitted effect. Dedicated validation is still required before this local fixture becomes online gameplay. Assist no longer requires the player inside the mob WalkRegion; it checks continuous same-height support to an executable origin, LoS and a4u extra-range/1.6s budget, aborting after0.35s without0.05u progress. Terrain gaps/walls and level changes reject; this does not add auto-jump or multilevel pathfinding. DEV fast CDs are explicit Arena overrides (S2 0.6s, S3 0.9s), leaving canonical definitions and committed deadlines intact.

Arena uses the [skill table and shared propagation bounds](../01-design/combat-and-character.md#target-propagation). Bow eligibility uses the full radius symmetrically above and below. Thin one-way surfaces allow sight and solid walls occlude it. The debug overlay reads the same primary and secondary predicates, and draws the secondary area as the intersection of the target ellipse and caster reach.

The Arena snapshots Bow contact time from release delay plus distance-based flight ticks at cast acceptance. The session resolves on that clock and validates target life, range and sight. The renderer reads the same timing and eases the single arrow towards the primary. Spread ABC/ABA/AAA snapshots at start; three hits share the profile resolve moment with stable hitIndex. Invalid indices lose hits, never reacquire. Sword queries secondaries once at HitMoment using primary-first policy, then freezes set/indices before application.

Hàn invalid primary produces no explosion; primary Evade still explodes, secondaries roll separately, no primary double-hit. Dedup `(actionId,hitIndex,targetId,generation)`; revalidate life/MapId/profile eligibility and DEF/EVA at resolve. Death/map/hard CC cancels unresolved action without refund; resolved results are immutable. Dropped frames/AnimationEvents/late packets cannot repeat damage.

**StatusController:** cache `(actionId,actualTargetId,effectId)` including failed rolls. A/A/A applies at most once per unique landed target/cast; miss/invalid never rolls. Select category before RNG: Normal/Linh Freeze; Boss/PvP Slow under design rules. Frozen/protected targets (`protectedUntil=thawAt+protectionDuration`) skip and cache, not deferred proc.

Freeze cancels unresolved action; existing visuals cannot cause post-cancel gameplay.

Bỏng keeps sourceCharacterId/ATK snapshot/generation/expiry/nextTickAt. Owner controls chance/duration/tick. Reapply replaces source/snapshot/expiry=`now+burnDuration` but **retains nextTickAt**; a tick exactly at expiry runs before removal. One tick per target, not N×damage; source death does not remove Bỏng; PvP is immune. Evaluate target DEF per tick; no Crit/random/INT/mastery increase to ticks or chance.

Freeze uses target-wide frozenUntil/protectedUntil without refresh. Slow uses one category slowUntil=`now+duration`, without magnitude stacking. PvP Slow affects only MoveSpeed, not interval/CD/animation/current casts. Boss Slow scales reposition speed; next-action clock retains `remainingActionWait`, decreasing by `deltaTime×currentClockRate` then returning to rate1 after expiry.

Do not reset full CD or reschedule started telegraph/hit/projectile. Cuồng Mạch selects future base cadence first; Slow affects waiting only. N Bow players share one debuff; generation rejects stale extension callbacks. Death/Return/Boss reset clears status. Client only presents resolved status.

**Passive hits:** Kiếm Ý/Xuyên Dương measure immutable actionOrigin → actual target hurtbox center at resolve, separately for secondaries. Apply direct-skill bonus once before DEF, never to novice basic/Bỏng/chance/range. Snapshot source capability at cast; targets do not collision-swap/reacquire. Kiếm Cốt/Linh Mục belong to the final stat evaluator, not per-hit proc caches.

## Mob capabilities, regions and crowd

MobDefinition configures reusable GroundMelee, GroundRanged/Hybrid, FlyingRanged and Boss capabilities. Movement/range/timeline/hit shape/projectile/loot/rig/palette/Linh eligibility are data. Add code for genuinely new reusable capability, not one AI class per species. All seven combat normal identities have ranged capability: six ground Hybrid and one FlyingRanged, per World. Dummy never attacks.

Ground actors first approach melee on the same authored floor when the target is inside WalkRegion and a supported path allows progress, even within ranged reach. A rear actor stopped by staging may use ranged; different-floor/out-of-walk targets use ranged when eligible. Choose melee when its predicate passes; share one action interval, preserving origin/facing/type throughout windup. Flying and identity-specific numbers remain data/tunable.

Ground logical positions stay on authored WalkRegion/SurfaceId and home bounds/HomeSpan. At unsupported edges, turn rather than fall/jump/pathfind across levels. Ground routes connect terraces only through continuous orthogonal paths, not player jump/drop routes. Flying mobs use bounded2D engage bands; Ong remains Sword-melee-accessible. Client interpolates; no full dynamic Rigidbody/nav graph/DropLink.

Passive aggro prefers local context with a valid approach or ranged attack; a hostile hit outside AggroRange still wakes/adds threat. Group alert stays inside SpawnGroup, neither copying threat nor recursively waking adjacent groups. Design owns threat/contribution/stickiness. Melee snapshots origin/facing at windup and revalidates front/vertical/MapId/alive at HitMoment; dodging can miss.

In the local probe, DEV invulnerability preserves hit/evade rolls, RNG consumption, result text and Hit/splash timing; only HP subtraction is suppressed. It is not production immunity or a death simulation. Cancelling mob AI also hides the cancelled cosmetic projectile.

<a id="ranged-mob-authority"></a>

In Arena, ranged mob attacks resolve on the authored hit tick. The same range, vertical and solid-wall LoS checks apply to Linh Đạn and direct impact profiles. Build the cosmetic nameBM trail path in native steps, then fit it to the approved release-to-hit window in presentation. The attack pose, projectile and target impact share the session clock. Return, death or Freeze can cancel an unresolved action. Mobs do not Crit in P0.

**Dedicated baseline:** capture attacker, target life/session, MapId, origin, facing and attack definition at windup. At the hit tick, revalidate identities and target position, then publish one result keyed by action and target life. Clients align the trail and impact with release and result timestamps. Cover misses behind terrain, stale life, duplicate delivery and two concurrent players at G-N.

HomeRegion is the home activity area; WalkRegion is traversable geometry; AggroRange controls passive acquisition; LeashRegion/bounds remain home-anchored, not target-following. A missing walk path alone does not require Return while ranged eligibility remains valid, including targets on another surface. Before Return after neither valid approach nor attack/outside-leash grace, consider other eligible threat.

Approved2026-11-13: Return clears target/threat/status/unresolved action but preserves current HP and damage contribution for that mob life. Normal mobs never auto-heal at Return entry, home arrival or after an idle timeout. A new respawn restores full HP and starts a fresh contribution ledger; local DEV reset is explicit tooling. Return creates no loot/reroll/new life. Grace/speed/invulnerability/targetability remain OPEN/TUNABLE. The probe has no multiplayer contribution ledger implementation; this is the production contract.

CombatFocus may retain Returning targets; execution follows the eventual targetability policy, not unconditional immunity/TargetReturning.

Bow kiting uses range/cadence/mobility against the approved ranged roster; melee range alone no longer implies safety. Keep walk bounds and validate ranged/vertical/LoS independently of path reachability. Authoring/Return handles positions with neither a valid approach nor attack; no teleport/jump or class-specific fallback.

**Melee crowd:** `Approach → Contact or Staging → Attack → Recovery/Reposition`. Staging waits near attack range. **Occupied != blocked:** actors are not terrain walls. Disable Player–Mob/Mob–Mob body collision while retaining hurtbox queries. Front mobs may yield contact during recovery; rear mobs advance/reposition legally.

Rear actors may use their existing ranged capability without contact or a group token when eligible. No hard formation/four-slot/token/teleport; crowd never grants range or a second cadence. Occupied visual space does not change threat targets; evaluate each mob/target and support N players.

After a ground mob's ranged action lock ends in Arena, it can advance as soon as a path opens. A supported step that brings it into melee range can bypass the 0.08u check against its firing position. If it still cannot advance, it can backstep up to 0.45u during the existing interval. It keeps facing its target and eases from 65% toward 35% walk speed near the end of the step. The step uses the same terrain sweep and crowd spacing and keeps a valid ranged angle. Re-evaluate the path each tick so a rear mob can take over melee contact before its next attack is ready.

Flying 134 climbs back after a bite, then holds position through its 0.65s recovery and a short 10–19 tick pause. Its wings animate while holding. After that pause, it resumes its bounded flight lane before the next attack. Chase, patrol and Return still use flight movement.

Soft separation is PROBE/TUNABLE: same-WalkRegion desired X, small clamped/damped/deadband repulsion and stable IDs against jitter/flipping. Project into home/walk bounds; separation may cap forward progress but must not demand retreat from contact or propagate recoil to neighbors. Never repel through walls/levels or use Rigidbody.AddForce. The local probe routes patrol/chase/recoil/Return through the same terrain sweep and support check; authored WalkRegions must not cross walls or support gaps. A visual grass lip does not invalidate a source directional wall. Windup/hit preserves origin/facing; steer only in approach/staging/recovery.

Reposition during existing recovery/interval without silently increasing wait or changing DPS; blocked terrain abandons the adjustment rather than retrying forever. Stable per-life phase offsets cannot shorten definition intervals. PHY-01 covers **1/2/4 melee**, walls/edges, stationary/moving/jumping players, **2–4-target AoE** and N players; ground offsets do not apply to flying Ong.

Separate body/hurtbox/solid/one-way masks. Player eligibility/propagation and mob/Boss geometry are independent of sprite/VFX colliders. Wall blocking is approved for both attack directions; remaining LoS geometry/propagation and Sword S3 airborne permission remain PHY-01/ART-01 gates. Bow S2/S3 air casts are approved2026-11-30: preserve gravity/momentum and snapshot the actual air origin. Missing dedicated Fly samples use the existing Bow air pose with the selected skill's effects, never a gameplay rejection based on missing art.

<a id="mob-visual-definition"></a>

### Mob visual integration

MobDefinition retains identity/fixedLevel/HP/ATK, movement/AI/capability/range/timeline/rewards. Mob Visual Definition binds identity to VisualId, facing/mirror, Idle/Move/Attack/Death and optional Hit pose, Ground/Center/Head/world-UI anchors, projectile source/target-impact bindings and Linh presentation. Shared ranged body poses may reuse Attack with readable anticipation/release/recovery. Bind split caster-body and target-impact sheets in both reusable prefabs and scene instances; otherwise a new instance can render embedded fire at the caster. Target impacts follow the current recipient anchor through the remaining action/recovery without re-resolving damage; reset/cancellation hides them.

Original normal-mob visuals bind a source anchor, shared projectile/trail and target impact; former NSO Boss visuals may retain their attack motion with target impact and no flying projectile. Both present the same authority result, not separate combat logic.

The approved reference direction has expanded from53/203 to the selected roster: a yellow head with afterimages at previous world positions, or verified separate attack FX at the target. Keep caster body/weapon/aura and a valid held body for FX-only source poses; clear projectile/trail/target FX on cancellation or life changes. The reference GIFs do not pass Unity/runtime validation.

Presentation never chooses the target or causes damage. Reuse existing rig/palette/presentation refs, not an independent duplicate visual config. Shared bodies/palettes/names do not replace MobIdentity or quest credit.

Presenter reads authority state/action phase/life/MapId and resets on cancel/death/map/pool reuse. Brief Hit poses can replace Idle/Move while their underlying phase continues; active windup/release/recovery keeps its pose and clock with impact/flash only.

Normal death uses visual pop/bounce/fling/fall-out per [Art](../03-art/art-and-visual-production.md#mob-visual); Dummy Break, bespoke Boss Death and player shadow are separate bindings. Death offsets never move the authority root, camera anchor, hurtbox or loot; late viewers sample the current terminal phase, not replay the full motion. Visual anchors/scale cannot mutate hurtbox/origin/range/AI.

Missing art yields a checked fallback/dev diagnostic; gameplay never waits for clips/loads. [Linh](../03-art/art-and-visual-production.md#mob-visual) reuses normal visuals plus overlays; Boss has separate budget/probes.

AnimationClip/Animator, a small SpriteSequence or simple data-driven player are OPEN candidates by complexity; no universal atlas/frame engine or forced controller for every rig. [P05/P06](../04-production/playtest-and-balance.md#map-mob-vfx-validation) verifies quality/clock independence before roster expansion.

<a id="shared-combat-input"></a>
<a id="input-contract"></a>
<a id="active-focus"></a>

## PrimaryAction and universal ActiveFocus

**USER-APPROVED direction:** one actionable ActiveFocus: Enemy/PvP/GroundItem/NPC/Landmark/None. Enemy/PvP uses CombatFocus NONE/AUTO/EXPLICIT with search/retention/execution/life handling. Noncombat selection replaces combat selection; no active enemy marker plus selected item. Candidate caches/internal memory are not a second active authority.

| Event/state | Resolver/dispatch |
| --- | --- |
| Valid combat focus | Explicit combat focus stays selected. An owned, landed drop within pickup range takes priority over a farther automatic enemy while idle. |
| Invalid/dead combat focus while actor alive | Resolve another enemy or a closer owned, landed drop. Without an enemy, resolve nearby eligible GroundItem → supported NPC soft-focus → contextual landmark → None. No automatic cast or pickup. Dead observer acquisition remains OPEN. |
| GroundItem active | Small marker; PrimaryAction snapshots the exact item instance/generation into one PickupItem, never ExecuteSkill or a substituted nearest item |
| Item expired/claimed/no rights/out of range/despawn/wrong generation | Invalidate and resolve next selection; an already-admitted item press cannot fallback-cast or pick another item |
| Capacity failure | Retain valid item and missing-slot reason; 60/60 can succeed with a compatible stack. Full bag is not lost rights |
| Pickup success | Commit, clear claimed focus, resolve next candidate; no pickup chain per press. Combat-first resolution where applicable; automatic next-item order remains TUNABLE without stealing valid explicit focus |
| World Tab/Shift+Tab | Local combat set only; may switch item/NPC/landmark focus to combat when a candidate exists. Never cycles loot/NPC; no candidate retains valid focus without action |
| NPC PrimaryAction | OpenNpcContext selects an eligible quest/service/Talk root action; opening alone emits no NpcTalked/credit/grant/turn-in |
| Landmark PrimaryAction | One typed target/range/quest/state interaction; scenery is not automatically an objective |
| None + press | Resolve once and snapshot one typed intent, or NoTarget. Validation failure reports reason without rerouting the press |
| Death/map/session | Death retains a valid combat observer/HUD but locks actions/cancels pending. New dead acquisition OPEN; recommendation retain until invalid then None. Transition/session loss clears stale focus/generation; same-session resume revalidates |

Client resolves concrete `ExecuteSkill(SkillId,target life)`, `PickupItem(itemId,generation)`, `OpenNpcContext(npcId)`, `NpcAction(actionId,npcId,...)`, `LandmarkInteract(targetId,...)`. Server validates each domain command; no opaque network `PrimaryAction()`. 1/2/3 selects only, with no cost/CD/approach. PrimaryAction physical binding remains OPEN; E is a TUNABLE test default, not a permanent F Interact requirement.

Modal/chat consumes its opening press without same-frame Confirm or leaked cast. Talk is an explicit option; only successful Talk emits NpcTalked. UI open/close/map/reset clears pending/capture; held keys do not create new presses. NPC action commit revalidates NPC/range/state, and current result provides disabled/capacity reasons.

An explicit item or enemy selection remains sticky. Auto-selection checks owned loot using the same eligibility and range as pickup. Shared or contributor-window loot remains eligible when there is no competing enemy. Measure the position of the automatically selected enemy and the drop from the same player position.

The Online Client reuses the Offline HUD, character tabs, merchant, death dialog, main menu and hunt views. The shared navigation cursor handles selection, scrolling and confirmation. Numeric input, chat and modal actions consume their keys before movement or combat. Inventory and shop views read a snapshot and submit intents by item ID. Dedicated still resolves purchases, equipment, quantities, point allocation (+1 per request) and revival. Storage, forge, quest, chat and duel actions retain their Online handlers. The top target panel and world marker follow the same target. Gate indicators follow actual exits independently of quest guidance.

The [desktop controls](../01-design/combat-and-character.md#ux-art) own gameplay bindings. Offline and Online read `Move`, `Jump` and `Descend` from the same `BambooProbe` map in [InputSystem_Actions](../../apps/game-unity/Assets/Settings/InputSystem_Actions.inputactions). A/D share the negative and positive parts of the arrow axis. W, Up and Space share one button, so pressing another bound key while holding Jump does not trigger a second jump. S and Down sink while held in water. Neither key drops through platforms. Protocol 12 retains the legacy drop fields but ignores them. A only moves left. E and Enter execute the primary action when gameplay owns focus.

[Combat](../01-design/combat-and-character.md#focus-input) owns acquisition/Tab/death observer/pending gameplay. Runtime uses `CombatFocus(mode,targetId,life,generation,MapId)`, separating search, retention and execution. Universal noncombat resolution is defined above.

PendingCast stores requested SkillId/target identity/life/generation/MapId/intentId/expiry/start/progress position/heldMovementMaskAtPress, without source stats/action snapshot or cost commit. BufferedIntent holds only the latest execution intent with authority-clock readiness/expiry. Accepted RunningAction has its own snapshot. Select only changes UX; it does not mutate/cancel these states.

New Execute may replace pending/buffer, never a running action.

| Step | Integration contract |
| --- | --- |
| Execute press | Snapshot selected SkillId/target life/MapId and each held horizontal binding; validate capability before pending/buffer |
| Input arbitration | Ignore the old held mask during pending/buffer, including opposite direction. New horizontal KeyDown/Jump/focus/UI/chat/Esc/death/map/invalid target cancels. Terminal restores still-held axis control |
| Buffered readiness | `max(remaining skill CD, remaining common lock)` must become ready inside **0.18 s BASELINE/TUNABLE**. No pre-ready approach, FIFO or long-CD queue; expiry clears/reasons |
| Approach | Grounded, same reachable lane, wall/edge/progress checks and swept segment against exits. Crossing EdgeExit is Blocked before movement/cost; AssistAxis cannot trigger a manual exit |
| Arrival | Validate target life/generation/MapId/alive, actor alive/no hard CC, learned/class/weapon/level/MP/CD/lock and primary eligibility/range at actual origin. Return policy remains OPEN. Only success creates actionId/snapshot and MP/CD once |
| Cancel/reject | Blocked/no progress/timeout/invalid/lifecycle/user cancel clears without implicit retry/target switch. Execute release does not cancel; holding creates no new intent |
| Esc | Consume one [context layer](../01-design/combat-and-character.md#escape-priority); closing UI/chat cannot also cancel/clear world focus |

Reject enums: PlayerDead/HardCc/NotLearned/WeaponRequired/InsufficientMp/Cooldown/ActionLocked/NoTarget/TargetMissing/TargetDead/TargetGeneration/TargetReturning/WrongMap/OutOfRange/Blocked/BufferExpired/UserCancelled. Localize reasons for display, never text-driven control flow.

Approach budget covers the distance still outside that profile's execution range, not one Sword/Bow distance. Horizontal normal-speed movement on a valid lane only; exact progress/timeout/budget TUNABLE. No auto jump/dash/multilevel path/far-pocket chaining/target changes.

Validate primary eligibility at a reachable expected origin before assist, and actual origin before commit; never approach a secondary to rescue a cast. RunningAction keeps its immutable primary/batch even if focus changes; focus changes cancel pending. Invalid/range-rejected resolve does not retarget/refund. Gravity/momentum continues; novice/S1 air casts need probing and S2/S3 air permissions are OPEN.

**UI input boundary:** keyboard/mouse share action list/validator/commands. Modals retain selected action IDs; renderer displays focus/disabled reason and dispatches, never mutating progression. New NPC context prioritizes quest actions and consumes the opening press. On list updates retain selected ID; merged stacks map to survivor ID.

Removed entries clear/reselect with a cue, never clamp index onto another item or call stale item/session callbacks. Open/close/transition/reset clears pending/capture, without held-key Execute. Enter confirms in a modal, chats in world. Tab/Shift+Tab navigates UI or cycles world combat, never both. Bag filters use GearSlot; Equipment/Attributes/Derived Stats remain distinct views sharing the evaluator.

Preview/world share Art pose/socket mapping. NPC text reflects committed results.

<a id="map-info-runtime"></a>

### Map Info replication — ENGINEERING RECOMMENDATION

[World](../01-design/world-and-content.md#map-population-info) owns counts. Server emits current MapId + map/session generation + population revision + ordinary/Linh/NPC/Boss counts/alive state. Admission/reconnect sends a snapshot; spawn/new life/terminal death/despawn/NPC presence updates revision/delta. Ignore stale/duplicate revisions; request snapshot after gaps/out-of-order, with no double decrement/underflow.

Clear old-map panel on transition; late packets cannot overwrite it. Loading/disconnect shows pending/unknown rather than stale truth.

Client never counts renderers/interest sets. Dormant mobs remain in authoritative living totals; unspawned due slots do not count. Cap admission and living counts differ per spawn contract. Exact schema/transport remains G-D work. No entity IDs/positions/pockets for Linh-ping UI; combat snapshot/visibility contracts remain.

This requires SpawnManager/population observation and session/map replication, not just an Art widget.

<a id="movement-feel"></a>

## Two-stage Jump integration

[Movement design](../01-design/combat-and-character.md#movement-direction) owns semantics. Preserve press edges, held continuity and release so the resolver distinguishes base start from extension requests. Authority uses fixed ticks, not render FPS; exact input/message representation remains PROBE. Grounded derives from feet/support/movement direction, not sprite bounds. Accepted map entry/respawn placement must validate an authored support and place feet on it before the first visible frame; do not spawn above the floor and let gravity complete entry. The local probe uses a downward query in its own PhysicsScene2D and keeps the validated under-foot support during contact warmup; it never uses this arrival snap during ordinary airborne movement. Production session authority owns destination MapId/SurfaceId/SafeAnchor and must validate placement; the probe ray query is not online implementation.

AGI/Armor/Slow/water MoveSpeed does not determine jump height.

Each accepted Stage-1 start creates a jump instance/start clock/extension-consumed flag, scoped to actor/life/generation/MapId/jump instance. Coyote time starts at last support and only permits Stage 1. Bounded buffer consumes once to queue Stage 1 before landing, never Stage 2 after its window/falling.

Hold threshold starts at accepted Stage 1 and requires continuous holding, preventing buffered/held input from extending immediately. Second press has **no short double-tap timeout**: authority checks upward velocity/ascent margin; the window closes permanently near apex and cannot reopen on a bounce. Landing resets extension. Death/map/session/UI/Freeze clears state without stale held/pressed air resets.

Exact coyote/buffer durations remain OPEN. The current room hold threshold is 0.20s (previously 0.32s); a consumed extension contributes its fixed energy over 60ms rather than one velocity impulse. Press/hold still share one extension and the same modest added height; no continuous held-force or extra jump life. Native NSO input resets a small vertical velocity once late in ascent; that source observation does not supersede the approved Huyền Lộ ascent-window contract. Room tuning/evidence is linked from the probe section above.

Extension may add a modest velocity contribution, never reset Y to full launch. Falling/ceiling collision is independent of input route; presentation cannot set gravity/restart physics when reusing Jump poses. Client sends needed intent/edge/held state; Dedicated validates phase/window/one-shot on authority clock/identity and rejects stale/replayed boost/apex claims.

G-N must validate schema/latency; local physics does not prove cross-machine lockstep. Production movement/coyote/buffer are not implemented yet.

Fall-speed tuning cannot alter pose clock. Durations/forces are not locked; Stage 2 may reuse Jump presentation without another state/logical sample.

Probe tap/hold, early/late edge input, walls/ceilings/landing, multiple platforms, air casts, AGI/Slow and render **30/60/120 FPS**. Human normal-speed review establishes feel; automation checks invariants. Physics2D owns collision, grounded contacts and triggers, separately from combat geometry.

No slopes/climbing or movement locks to hide art problems.

<a id="camera-vertical-probe"></a>

### Vertical camera — OPEN / CAMERA PROBE

Follow [camera acceptance](../01-design/combat-and-character.md#movement-camera) using the local authority root/current player Y/vertical velocity, not visual jump/death offsets. Upper/lower soft zones and modest look-ahead update target Y while airborne; landing settles. Preserve Client Cinemachine ownership, map confiners/transitions and death anchors. Exact smoothing/zones/look-ahead/technique need evidence.

Test Pixel Perfect smoothing/interpolation at representative resolution and the [Art PPU](../03-art/art-and-visual-production.md#art-integration). Optional final-camera world-pixel quantization is only an A/B remedy for shimmer/jitter, never physics/Server snapping. [JUMP/CAM](../04-production/playtest-and-balance.md#movement-camera-acceptance) separates numerical invariants from manual feel/pixel acceptance.

<a id="presentation-data"></a>

## Presentation messages — PROPOSAL

These are state/message needs, **not locked schema/transport**. [A11/A15](../03-art/art-and-visual-production.md#art-open-decisions) track validation. Local and Dedicated publish equivalent result/state semantics; Client has no result authority.

Candidate fields: actionId/request correlation, actor/life generation, MapId/profileId/startClock/timeline revision; cast-time visualId/equipment revision; visual index/origin/aim/travel duration; logical hitIndex/resolveClock; actualTarget/life/evade/crit/damage/remainingHP; status kind/source/expiry; terminal/cancel/lifecycle phase. Target HUD needs identity/generation/currentHP/maxHP even when its owner is dead.

Client echoes are untrusted; exact timestamps/generations for late packets/pooling need a spike.

Network **20 Hz ≈50 ms/snapshot**, physics **50 Hz =20 ms/tick**, render **60 FPS ≈16.7 ms/frame** are baselines. Do not stream sprite frames; choose poses from shared clock/phase/profile with action/state/result corrections. Tick differences do not turn one batch into A→B→C propagation. Remote interpolation/local cosmetic anticipation retain gameplay meaning; measure latency.

Late packets catch up to the active phase without replaying damage.

<a id="projectile-visual"></a>

### Projectile visuals

Presentation may bind Grip/Muzzle/Nock socket, facing, sprite sequence/prefab, travel phase, target display point, impact and lifetime. Authority action/results retain targeting, range/eligibility, hit/damage/status and cancellation. Arrival/collision/AnimationEvent cannot apply gameplay. Socket is not attack origin; the display point is not acquisition/homing authority.

Use action/life/MapId/start/resolve clocks to join the remaining travel phase. Resolved results never wait for arrival. After expiry do not replay old trails/impacts. Cancel/stale callbacks validate generation; pooling resets bindings/timers/scale/tint/parent. Exact wire/late-impact display policy remains A11/A15 PROBE. No network projectile entity is required.

Disabling/replacing VFX retains the same outcome under [presentation-independence acceptance](../04-production/playtest-and-balance.md#map-mob-vfx-validation).

<a id="art-contract"></a>

## Art and animation integration

[Art](../03-art/art-and-visual-production.md#art-integration) owns import/pose/socket, [facing/carry](../03-art/art-and-visual-production.md#player-facing), [shadow death](../03-art/art-and-visual-production.md#player-shadow-death) and [terminology](../03-art/art-and-visual-production.md#character-art-terminology). Runtime has no second sample/PoseKey/fragment/sorting catalog.

Adapt the [Master Pose Schema](../03-art/art-and-visual-production.md#master-pose), timeline/profile mapping and selected Visual Sets from the manifest. Pose Template Sheet is an artist reference, not a runtime sprite.

The [approved direction](../03-art/art-and-visual-production.md#approved-art-direction) uses authored raster fragments and per-pose offsets/weapon shapes, adapted to Unity rather than porting the NSO renderer or server skill tables. Source-density conversion occurs once; sprite import cannot change world positions, ranges or colliders.

One state/phase controller per actor drives every modular part. Physics root/hurtbox is separate from VisualRoot; swap/flip/scale/carry cannot alter colliders. Collider baseline **0.60–0.65 u ×1.45 u** is TUNABLE, not the full canvas. Authority data defines attack origin, not sockets/bounds. Atomic weapon representation/order switching prevents double rendering; cosmetic carry timers cannot delay Execute/MP/CD.

Accepted facing snapshots persist through release.

**Composition:** gameplay state/shared phase/profile → Logical Timeline Sample → PoseKeys → selected Visual Set lookup → Pose Fragments → render. Head/Body/Weapon are Visual Channels, not Equipment Slots. Channel PoseKeys may differ but share one resolved composition/schema revision; apply raster refs/offsets/anchors/facing/corrections/carry/occlusion consistently.

Authoring pose data owns offsets; Transform/socket previews derive from it rather than maintaining a second editable truth. Use the Art head-above-upper order and atomic Back/Hand visibility. No independent channel clip clocks or runtime body renderer. Items owns gameplay slots; Art owns sample/pose/raster authoring.

**ENGINEERING RECOMMENDATION, implementation OPEN:** cached sprite/pose refs and child SpriteRenderers under one visual root are a small Unity 2D direction; ScriptableObjects or equivalent assets can hold visual definitions. Use SortingGroup where appropriate; transient VFX/projectile pools remain separate; atlas only after profiling.

Class/hierarchy/renderer-count/schema/order/atlas/draw-call/zero-GC guarantees are not locked.

**Equipment revision/swap:** only confirmed equipment changes world presentation. Armor selects one full-body Body Visual Set; unequip selects the default Võ Phục set. Preserve the current timeline sample, shared clock, action, and Head/Weapon channels when changing Body. Resolve current composition refs/transforms/order before atomic apply.

Accepted action retains its weapon/profile visual snapshot, not the latest item. Mid-action Body swap timing, preload/fallback and swap boundaries remain PROBE; do not prohibit equip during casts or delay gameplay ACK by default. Missing/mismatched bundles yield diagnostics and checked compatible fallback, never inventory/stat/receipt writes.

Late async loads validate actor/life/MapId/requested visual revision; old loads cannot overwrite newer equip/unequip.

Facing applies consistently to parts/sockets/anchors on the visual branch; physics root/origin and text/worldUI remain separate. Reused preview/world instances reset visual revision, pending loads, part visibility, offsets/rotation/mirror/order/material/carry; no cross-instance/life leaks. Dedicated resolution never reads sprite/socket/VFX collisions or streams raster frames.

Terminal clock/state + actor/life/generation/MapId selects the current presentation phase without extra gameplay death states/physics knockback. Duplicates/stale events cannot replay; late join catches current phase. Revive/map/new life resets offsets/visibility/timers and parts. Camera/death anchor/HUD binds authority root, not visual pop/fall. [Event/schema](#presentation-data) remains PROPOSAL.

Renderer feedback cannot cause damage/stun/pause simulation. Pool reuse resets tint/timer/parent/owner/action/life; release cancels listeners/timers; callbacks validate IDs/generation rather than GameObject reference identity. Sorting adapters read Art order.

Follow [Maps](#maps), [Art sample](../03-art/art-and-visual-production.md#first-art-probe) and [production gates](../04-production/roadmap.md#production-release) without duplicating catalogs.

<a id="ui-notes"></a>

## UI contract

One router/modal stack covers NPC/inventory/character/quest/PvP. InputActionAsset separates Gameplay/UI contexts; chat/modal blocks gameplay and clears buffered movement/execution. Only local owner binds input/camera/HUD; online World needs no PlayerInputManager couch join. [Combat](../01-design/combat-and-character.md#ux-art) owns semantic actions/interaction.

**Shared button feedback:** Action buttons created by `ArenaUiStyle.CreateButton` use the theme hover sprite for both pointer hover and keyboard selection. Pressed and disabled sprites remain separate; keyboard focus must stay visible after submit finishes. `CreateTabButton` uses uGUI Color Tint for hover, press, focus and disabled feedback while `SetTabActive` owns the persistent active/idle sprite and label. This applies to the shared inventory/shop tabs and Online option buttons; it does not change their click callbacks or availability rules. See the [manual check](../00-development/setup.md#kiem-tra-trang-thai-nut).

**Local audio preference:** Offline and Online settings share `AudioPreferences`. The master volume is stored in PlayerPrefs under `huyenlo_audio_master_volume_v1`, defaults to 100% when absent, and is applied through `AudioListener.volume` before the first Client scene. Explicit selections save immediately; reopening a panel, changing mode or leaving Online reads the same saved value. A separate mute flag (`huyenlo_audio_master_volume_v1_muted`, default off) silences the listener without overwriting the chosen level. Unmuting restores that level, including a deliberately chosen 0%; selecting a volume explicitly clears mute. Both settings panels expose the same mute state. Their audio-only reset deletes these two preference keys, immediately restores unmuted 100% volume, and leaves unrelated preferences and character data intact. Per-source gains remain in `ArenaAudioPresenter` so the master choice is not multiplied twice. The setting belongs to the device, not the account or authoritative character save; Dedicated startup does not load it. See the [manual check](../00-development/setup.md#kiem-tra-ghi-nho-am-luong).

Glyphs read actual bindings; no candidate E/F/4–5/R/I or obsolete aliases hard-coded into objectives/tooltips.

**QuickConsumableAction:** Server checks inventory/level/count/CD/state, selects per Items and consumes once. MatchId also enforces quota and forbids Hồi Sinh Phù; increment quota atomically with realtime consume/cooldown/heal, not after DB ACK. Reject consumes nothing.

QuickMP prioritizes valid reserved Potion I while Armed/not Completed under [Items](../01-design/items-and-economy.md#quick-items), independent of Q6 step. Display rejection reasons.

<a id="mp-potion-onboarding"></a>

**MP onboarding — LOCKED gameplay / TARGET implementation:** [Quest](../01-design/quests-and-narrative.md#mp-potion-onboarding) separates it from Q6 completion. Admission arms per-character onboarding; evaluator reads authority currentMP/MaxMP and Armed/Completed, not active quest groups. Show actual-binding QuickMP glyph only when usable and MP is missing.

Food filling MP removes the immediate request; hint again on later deficit, without asking for cast spam/Food pause. Any accepted valid MP Potion completes once; reject/HP Potion does not. Q6 Ready/turn-in/unlock keeps core predicates without waiting for onboarding.

Ordered Potion consume and qualifying onboarding delta share one command, with no second hint/ACK grant/effect handler. Profile snapshots retain flags separately from quest progress. Same-session resume retains runtime/pending; a new session restores committed flags/reconciles under [Online](online-and-persistence.md#persistence). Q6Completed cannot complete/reset onboarding or regrant supply.

Exact encoding is G-B/G-D; RAM fixtures prove transitions only.

Quest HUD reads authority states, not Client Available/Ready transitions. QuestDefinition holds semantic event/region/NPC/instance requirements; only successful results credit. Q3 has **five Dummy placements (3+2)** sharing World pool/lifecycle, without changing farm respawn to fix tutorial waits. NPC focus serves context; combat execution is separate.

| View | Required checks |
| --- | --- |
| HUD | HP/MP/EXP, selected/locked/learned/CD/MP skill states, Execution affordance, Food/Potion/quest/Boss timer; S2 frequent farming, not S1 as default attack |
| Inventory/shop | Design capacity/stack rules; authoritative transaction before refresh |
| Upgrade/transfer | Same evaluator for preview; source consume/target before-after/cost/Tinh Hoa/locks clear; show defined consumed costs on upgrade failure |
| Skills | Three cumulative actives/separate CDs/manual requirements; two passives per class at Lv5/13 with final stats; no skill points/ranks/select-to-cast |
| Quest/chapter | Server state/nextLevel/resolved turnInNpcId; Ready still permits play; class-correct Q6 mentor; Q10/Q12 Lâm Bá; Q11 Lâm→Bách/endpoint OPEN; Q12 Main Story Complete |
| WorldUI | Recipient-correct HitResult/status; focus marker/current-max HP/text/bar; dead owner sees other players' damage on valid target; per-character loot/quest/chat/Boss cues |
| Death/PvP | Distinct death choices/PvPDefeated; stake/escrow pending/confirmed/fee/refund/quota, no uncommitted mutation confirmation |

Split/Sort-Merge/Discard shipment priority follows [Roadmap OPEN scope](../04-production/roadmap.md#map-info-work-package); expanded protection/quest arrows/history remain P1. Tooltips may round but evaluator retains fractions. Player flows do not expose RPC/saveAPI/microservices.

<a id="dev-mode"></a>

## Development tools

P0 Dev Mode belongs to development builds, separate from player/release UX. It is not a balance fix or production-route substitute. Durable dev mutations still pass authority/evaluator/receipts; Client cannot edit canonical snapshots. Dedicated needs separate development authorization and test accounts/storage; no credentials/privileges/dev UI in release Clients.

| Area | Commands and constraints |
| --- | --- |
| Progression/class | SetLevel/EXP/attributes; Set/ClearClass with valid ClassChosenLevel; learn/unlearn; inspect derived stats/points/CD. Invalidate pending and re-evaluate rather than add stats or guess admission level |
| Quest/inventory | SetQuestState/active step/prerequisites; give/remove item/Gold/manual; intentional entitlement/counter/receipt inspection/reset. Stable IDs/bindings; distinguish grants/fixtures from earned rewards |
| World/combat | Teleport to authored marker/SafeAnchor; spawn/reset group/life; force Linh only for probes; reset encounter/Boss/status; inspect focus/action/generation/clock/threat/contribution/loot deadlines. Dev Force is not quest spawning/fresh-run evidence |
| Lifecycle | ResetFreshCharacter/test profile, reload/checkpoint/reconnect with before-after logs. Reset selected test data only; never wipe real DB/characters. Clear/change generation against stale callbacks |

Every override has a label/log/route back to defaults. Lv20/fullgear/weak-Boss presets help feature tests, not Q1–Q12 pacing. Acceptance needs a fresh character **for each Sword/Bow class**, no skips, **EXP multiplier1/current defaults**, all steps plus optional Q9. Reset cannot leak items/rights/receipts/focus/actions/stats.

Exact UI/transport/authorization implementation remains PROPOSAL for base/G-D; dev/release separation is required.

<a id="potion-ordering"></a>

## Potion, damage and Food ordering

Server orders semantic commands/combat events on one timeline; ACK arrival never inserts a heal. Accepted Potion consume/quota/CD/effect is atomic in its authority tick; later hit/Food/death reads the new HP/MP. Dead-before-admission rejects; accepted-before-lethal uses healed HP for the hit. Client does not predict gameplay healing. Same-ID retries cannot emit Used/heal twice.

Persistence ACK/reject/timeout does not rerun ticks/actions; old life/generation/VFX callbacks cannot affect new sessions. At each Dedicated tick, movement and physics precede queued Potion acceptance, then periodic recovery, then new combat damage. HP applies 35% of its total immediately. HP and MP have independent 3 s effects at 0.5 s intervals and 0.5 s post-cooldowns. Food uses 1 s ticks. [Online](online-and-persistence.md#potion-durability) owns persistence ordering/crash quarantine, not Renderer/QuestService.

<a id="a11"></a>

## A11 — cosmetic anticipation

TECH-01/ART-01: presentation reads authority. Immediate local pose/audio and exact schema are OPEN probes. Temporary visual projectiles need ghost/dedup handling; tentative **gameplay** projectiles, combat/physics prediction and rollback are DROP P0. P12/G-N validate latency and authority independence before presentation expansion.

**Close behavior:** successful quest accept/turn-in, class admission and Rest close conversation, retaining confirmation on NPC/tracker. Errors retain view/reason. Buy/Sell/Store/Take stays open for repeated operations. Esc pops one submenu or closes the root.

Equip/Unequip/Learn returns to the containing item/slot view; tab switch opens the destination without stale submenu. [Esc priority](../01-design/combat-and-character.md#escape-priority) applies. Show narrative intro before acceptance; auto-close cannot remove narrative.

<a id="item-transaction-flows"></a>

## Item/quest command flows A–G — TARGET

Handlers below are proposed responsibilities. Authority validates sender→character/session/lease/life/MapId. UI sends IDs/quantity/revision/correlation, never trusted price/reward/ownership. Separate Buy/Sell/Pickup/TurnIn admission uses shared Inventory planner/commit seam, not a generic ItemService/event bus. RAM receipts/revisions test pending/reject only.

Look up committed receipt **before** expected-revision checks; reject same commandId with another payload. Resolve unknown outcomes by query/retry with the same ID before dependent commands, never editing its payload.

### A Buy

- **Admission/calculation:** Catalog→details/quantity/request; alive/NPC/range/map/catalog revision/template/class/level/quantity/currency; checked price×quantity and merge/capacity simulation
- **Atomic commit/publication:** Gold debit + bag add + revisions + qualifying progress + receipt; publish result/snapshot after ACK
- **Failure/retry:** Capacity/Gold/off-class failure never debits. Timeout retains pending immutable plan; retry never purchases twice. Changed catalog requires reconcile/new request

### B Sell

- **Admission/calculation:** All-bag grid→instance/quantity; ownership/location/count/vendor/policy; bound rejection reason; Q4 exact sample/binding/step/Bách
- **Atomic commit/publication:** Quantity removal + Gold credit + ItemSold receipt/progress + revisions
- **Failure/retry:** Equipped/bound/stale rejection; dedup double-click; concurrent Use/Sell serialize writer/revision, one winner

### C Regular pickup

- **Admission/calculation:** Owner/contributor/level-at-death/windows under Items; alive/map/range/original deadline/unclaimed; simulate whole payload
- **Atomic commit/publication:** Ground claim + bag add + receipt/revisions; retire visual after ACK
- **Failure/retry:** Keep 8/20/60 and 12/30/90 windows. One claimant; full bag leaves pile until original deadline. Regular expiry creates no recovery entitlement

### D Personal quest

- **Admission/calculation:** Lethal snapshots active-group ledger/threshold, one RNG result/recipient/objective or Q4 ordinal, bounded right; ground after death-finalize ACK. Pickup validates right/epoch/generation/lease/map/range/alive/quantity/capacity
- **Atomic commit/publication:** Death atomically commits typed progress/Q4 ordinal + RNG success/failure + rights + optional regular result/rewards + receipt. Separate pickup atomically adds bag/marks Claim/revisions/receipt; possession/publish after ACK
- **Failure/retry:** No Claimed before add commit. Reject wrong owner even if visible, and stale generation. Claimed retry returns receipt/reconcile; pre-accept kills never retro-credit

### E Full bag

- **Admission/calculation:** Compatible-merge preflight; explain X missing slots; player clears space
- **Atomic commit/publication:** No add/claim/collection credit; durable Pending right, finite-TTL representation
- **Failure/retry:** TTL retires visual, not right. Recovery reoffers ground; no reservation/auto-add/permanent pile

### F Reconnect

- **Admission/calculation:** Grace resumes session; new session loads bag/progress/onboarding/receipts/rights, validates sourceMap/anchor; receipt lookup before reoffer
- **Atomic commit/publication:** Claimed item in bag cannot respawn; one new Pending representation generation at sourceMap; committed onboarding flags, separate Potion reconciliation
- **Failure/retry:** No regrant/old-writer mutation; RAM/visual state does not prove commit or onboarding completion from Q6Completed

### G Turn-in

- **Admission/calculation:** Active/Ready cache plus resolved NPC/map/range/alive; revalidate history/bound inputs; simulate consumption then reward merges/net capacity
- **Atomic commit/publication:** Remaining required inputs (no second consume of placed Q11 fragments) + reward/Gold/EXP + approved completion + unlock/chapter/Journey + entitlement cleanup + receipt/revisions
- **Failure/retry:** Failure preserves inputs/Ready; no partial consume/reward/unlock. Timeout cannot report Completed/cleanup; receipt resolves lost ACK exactly once

No production DB/code migration exists yet. Version definitions for Collect RNG/restoration targets; fixture counters do not prove pickup. Reset fixtures or explicitly map source outcomes/receipts to recoverable Pending rights once (Q4 ordinal remains separate), without re-crediting kills/rewards. Action history differs from possession; Online schema is OPEN.

<a id="shared-item-ui"></a>

## Shared item UI/controllers — STRONG DIRECTION

Shop has **Buy/Sell tabs above, ItemGrid left, SelectedItemDetails right**. Buy uses only NPC catalog with icon/name/type/description/requirements/stats/comparison, unit price/quantity/total/Buy. Sell preserves bag order and shows unsellable items with disabled reasons; SellableOnly is optional and does not require Sort. Pending/reject cannot fake currency/removal before ACK.

Columns/dimensions remain OPEN; 60 slots need responsive scroll/page with visible selection.

The PC item-inspection direction is owned by [Art/UI](../03-art/art-and-visual-production.md#common-ui-kit-và-các-view). Bag, Storage, Shop, equipped slots and Enhance/Transfer selection bind the adjacent details view to the selected context, stable instance/catalog key, snapshot revision and slot role (current/target/preview). Selecting inspects; mutation needs its own command. Clear or refresh details when that entry disappears or changes; never resolve a stale selection by its old list position.

Reuse layout/navigation/slot/icon/quantity/rarity/binding glyphs, stable selection and detail/stat formatters. Buy uses catalog entry IDs; Sell/Bag/Storage use instance/stack IDs, not list indices. Controllers retain their own source/actions/pending; shared viewmodels are display data + allowed actions/reasons. Quantity prevalidation checks integer/available/currency, followed by Server validation.

Mouse/keyboard share semantics; no same-frame modal Confirm; Esc/breadcrumb retains valid selection. Shop has no Learn/Use/Equip; Inventory cannot decide trusted vendor prices.

NPC receiver validates definition/map/range/alive/quest/service predicates. Q6 discovery comes only from successful Talk with the correct mentor/group. Admission requires talking to both, an empty weapon slot and prerequisites. Unequip is a separate capacity-checked action. Class/grant/mentor commit together. Replies use committed class/quest/learned state; markers/dialogue do not credit.

The unselected mentor can still Talk; off-class manuals are absent/disabled with reason. No relationship meter/cinematic/auto-face.

<a id="combat-boundary-review"></a>
<a id="combat-runtime-boundaries"></a>

## Small combat foundation and presentation profiles — TARGET

Sword S2/S3 share primary-centered query/order helpers with distinct profiles/caps/powers. Bow S2 keeps a batch executor where needed, without forced unification. Typed MobIdentity QuestDefinitions are reviewed at G-B before Q3–Q12 authoring. [C0](../04-production/roadmap.md#combat-micro-slice) precedes real combat credit/full VFX.

One receiver/clock and a few pure policies are sufficient; no nine-service/interface requirement. Focus/acquisition cannot decide damage. Eligibility shares helpers across start/arrival/resolve with explicit phase/profile revisions. Secondary selection queries Server state, never a trusted Client target list.

| Responsibility | Inputs/results | Reuse/boundary |
| --- | --- | --- |
| Focus/acquisition | Mode/retention/local set → primary key/pending | Shared skills; SpawnGroup only navigation priority |
| Eligibility | Actor capability/target life/map/range/vertical/LoS → accept/reject | Shared checks with explicit phase/profile exceptions, including Bow batches |
| Secondary selection | Action snapshot + Server positions → ordered unique targets/indices | Small PrimaryProximity/SnapshotSpread/PrimaryExplosion policies sharing bounded queries/ties |
| Damage | Immutable source/targets + target stats → HitResult/ActualHpLost per index | One formula/resolver, no VFX/SQL |
| Status | Landed results/category/cache → changes | Shared failed-roll cache/unique applications, not one controller per arrow |
| Publication | Action/life/map/resolve clock/hit indices/status/terminal → results | Dedup/sequence; emitting VFX never duplicates damage |
| Client presentation | Profile/action phase/socket/weapon snapshot → pose + one main execution VFX | Data per SkillId; visual/suppress-default policy, not another skill system |
| Impact/status visual | Actual landed target/hitIndex/status expiry → feedback | Shared pool/unique keys; miss/invalid has no wound/status; snapshots do not replay entry |

Presentation profile fields are PROPOSAL: pose profileRef, mainVfxRef, defaultWeaponVfx Allow/Replace, Grip/Tip/Muzzle binding, release/retire duration, impactRef/status references, local/remote LOD. Server owns timeline/target sets; visual duration cannot extend lock. One main VFX may contain three Spread trails as one composite execution, not three draws.

Keys use actionId/visualIndex and targetId/generation/hitIndex; pool reset covers socket parent/tint/time/IDs/listeners. Reconnect/late join reconstructs current phase/status without damage/old impacts. Art owns sorting; skill VFX has no gameplay colliders.

**Typed objectives at G-B:** proposed discriminated data: Kill(MobIdentityRef,requiredCount), VariantKill(MobIdentityRef,variantPredicate), BossCredit(BossId/life/area), Talk/Visit/Interact(marker/NPC), ItemRequirement(binding/count), SuccessfulAction(type). One evaluator per kind, no generic workflow engine.

Provenance distinguishes mob deathId/identity/variant/sourceMap/position/group/slot/active group/RNG result from staged grantId/npcId. Q4 tutorialOrdinal is optional, not a generic required field; group/slot is audit/recovery data, not a standard credit whitelist. Snapshot active groups before updates; newly activated groups cannot receive that death.

CollectRng(MobIdentityRef,policyRef), StagedGrant(grantRef), RestorationPlacement(targetRef,fragmentBinding,flagRef) support Q11 material→NPC gate/grant→committed placement flags; Quest owns OPEN maps/order/level/endpoint.

Inventory policy belongs to [Items](../01-design/items-and-economy.md#inventory-ux-policy), controller/selection to [shared UI](#shared-item-ui), visuals to [Art](../03-art/art-and-visual-production.md#icons-ui).
