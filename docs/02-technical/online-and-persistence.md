# Huyền Lộ — Online & Persistence

**Reading guide:** [authority](#network-authority) → [sessions and recovery](#profile-authority) → [persistence](#persistence) → [Potion durability](#potion-durability) → [personal quest recovery](#personal-quest-recovery). Integration gates apply separately to each workflow.

BASELINE/TUNABLE values require validation. **Realtime Potion use never waits for DB ACK.** Other durable operations use transactions/receipts. Exact Potion handoff/crash recovery remains OPEN and blocks G-D/G-T until its invariants are proven; a RAM queue is not crash-safe.

## Ownership

This document owns auth/tickets/leases, reconnect, checkpoints, transaction receipts, Potion durability, escrow and crash/outage handling. [Design owners](../README.md) govern gameplay; [Playtest](../04-production/playtest-and-balance.md) owns evidence and [Roadmap](../04-production/roadmap.md) / [Online Backlog](../04-production/online-handoff-and-backlog.md) own delivery order. Stack locked for Online MVP: Unity `6000.5.9f1` Dedicated Server + FishNet `4.7.5` over Tugboat UDP + ASP.NET Core 8 Minimal API + PostgreSQL 16. See [implementation status](../04-production/online-handoff-and-backlog.md#online-progress) for the current scope. V001 establishes the persistence schema. V002 adds combat death receipts on the ONL-05 branch.

<a id="network-authority"></a>

## Network authority

| Client intent | Game Server authority | Durable backend work |
| --- | --- | --- |
| Move/Jump/Drop, requested SkillId/target hint, facing/aim | Physics/target/range/MP/CD/hit/damage/status; broadcast state/results | No call every tick/hit |
| Pickup/equip/sell/shop/upgrade/transfer | MapId/NPC/range/mode/bag ownership; definition-based roll/preview | Atomic Inventory/Gold/equipment; IDs/receipts/revisions; canonical snapshot |
| Quest/class/attributes/manual | Event/NPC/step/level/entitlement; mentor/ClassChosenLevel/outcome | Counters/reward/unlock/class/ClassChosenLevel/learned/points in one transaction |
| Map transition/chat/PvP | Map/state/rate/match; realtime outcome/Journey entitlement | Escrow before MatchId; MatchId payout/fee/refund/Journey/receipt |

PlayerRegistry is keyed by characterId with connection binding/MapId. Threat/contribution/recipient collections support N players. ConnectionId is temporary; sender identity comes from transport, not payload playerId. Direct Client APIs cover account/list/ticket only, never internal mutations. Combat contacts backend for durable mutations such as rewards/items/quests, not every hit.

Clients may anticipate visuals, not damage. Dead actors still receive valid world/target snapshots; alive-only observer filters cannot hide their HUD.

**ONL-09 snapshots.** Keep motor simulation at 50 Hz and full owner reconciliation at 25 Hz. Sample remote players and mob movement at 20 Hz by alternating two and three ticks. Positions are signed integers in hundredths of a world unit. Send pose changes and periodic refreshes to observers in the same physics world. Reliable mob state and unreliable motion use independent tick checks so movement cannot suppress an earlier death or respawn. Keep the simulation clock running across empty zones and suppress network output without recipients.

**PvP admission:** Server owns the two-participant invite/MatchId, Countdown/Active, HP/MP/Food/CD/Potion quota and realtime outcome. Stake belongs to the design set; acceptance must match it exactly. Authoritative Backend locks both character rows in stable ID order, validates funds/leases, holds each stake and writes both pre-Arena checkpoints in **one inviteId transaction**. Failure rolls back both and creates no MatchId.

Only HELD ACK permits creating/binding MatchId/countdown; ACTIVE must ACK before combat/**120 s** clock. Settlement never debits stakes again.

<a id="online-duels"></a>
**ONL-08 transport and recovery.** The Dedicated reserves one of two preloaded Luận Võ Đài scene handles with independent PhysicsScene2D worlds before holding funds. A busy pool rejects admission. The owning server calls these internal POST routes under `/internal/v1/pvp/` with its serverInstanceId.

| Route | Identity and effect |
| --- | --- |
| `hold` | inviteId, stakeEach, both IDs, generations, revisions and village snapshots. Reject a changed payload for an existing inviteId. |
| `bind` | Attach a unique matchId once to the held inviteId. Start a 10 s countdown after both scene admissions. Allow standard movement and jumps in Prepare and Opening. Combat, potions and surrender require Active. |
| `active`, `pulse` | Verify both IDs and leases. The ACTIVE acknowledgement unlocks movement and combat. Pulse refreshes the heartbeat every 5 s or returns the existing terminal receipt. |
| `settle`, `abort` | Settle by matchId and outcome, including winnerCharacterId only for WIN or FORFEIT. Abort by inviteId. The row lock serializes settlement with orphan refunds. |

V005 stores a request hash, heartbeat, fee, terminal receipt and per-match Potion counts. Debit uses the ONL-06 journal with matchId and per-character HP/MP limits. No arena checkpoint replaces the pre-match snapshot. Ordinary saves and conflicting mutations wait for settlement. The server restores village vitals on return, manually or after 60 s. Unbound holds older than 60 s and bound matches with no heartbeat for 90 s are eligible for refund. Read the receipt before retrying any conflicting outcome.

**Outcomes:** Server sends WIN/DRAW/FORFEIT/SYSTEM_ABORT + MatchId. The loser is implicit in WIN or FORFEIT. HP0 decides combat victory. Disconnect after ACTIVE forfeits immediately, with no in-match reconnect grace; pre-ACTIVE cancels/refunds100%. Simultaneous disconnect in the same tick, unprovable order or server/backend failure affecting both means SYSTEM_ABORT. Clients continuously send motor frames while idle. At disconnect or timeout, if both streams have been silent for more than 2 s, the server treats the order as unknown.

At **120 s**, surviving participants DRAW without comparing HP.

Authoritative Backend computes pot/fee/refund and commits Gold/Journey/settlement receipt atomically, without replaying combat. WIN/FORFEIT pays winner **90% pot**; DRAW pays each **90% stake**; pre-active cancel/SYSTEM_ABORT refunds **100%**. Same MatchId retry returns its receipt. Backend failure leaves refund pending until recovery.

Orphan reconciliation refunds100% only if unsettled; lost ACK after settlement cannot refund again. PvE receipts are not PvP receipts.

Both arena instances use the authored A entry and its reflection across the center of the court bounds, facing inward. The recovery anchor is not a duel spawn. The Client and Dedicated discard movement and jump inputs until ACTIVE while continuing to acknowledge fresh ticks. The initial cameras center on the court. The four-player check compares both pairs against the approved [match spawns](../../art-source/map-integration/exports/luan-vo-dai/spatial.json).

**Arena:** Food ticks/expires in real time. Actual Potion counts, separate HP/MP CDs and quotas follow design. Quota increments with realtime consume/CD/effect, not DB ACK; rejected use consumes nothing; Hồi Sinh Phù is forbidden. Entry restores full HP/MP. RAM keeps pre-match state so living-session players return to Vân Khê Thôn with old HP/MP clamped; Food time/Potions are not refunded.

Lost sessions load pre-Arena checkpoints, never Arena coordinates. Q9 credits real WIN/LOSE/DRAW only, not FORFEIT/abort; a forfeit winner still earns owner-defined Journey.

P0 is local/LAN. Bind backend/server to configured reachable addresses; localhost works only on the same machine. Internal API is Game Server-only over HTTPS or isolated credentialed LAN. Credentials stay out of Client/public builds. This is not an Internet-readiness or commercial anti-cheat claim.

### Configured worlds and diagnostics (ONL-11)

The [operator workflow](../00-development/setup.md#lan-world) provisions one independent stack per world. A packaged Client reads `huyenlo-server.json` beside the executable on Linux and Windows or beside the entire `HuyenLo.app` bundle on macOS. The file contains `world`, `apiUrl` and `gamePort`, plus the SHA-256 leaf pin for a private LAN. The ticket endpoint must match the API host and configured UDP port. A deployed world expects protocol 12. Dedicated sends authenticated heartbeats every three seconds after zone admission and economy recovery are ready. The API rejects tickets after twelve seconds without a matching pulse. Development stacks without a configured world retain the CLI route.

Protocol 12 adds a run mode to each redundant movement frame. Modes 0/1/2 select motor multipliers 1.5/2/3. Prediction and replay preserve changes across adjacent ticks. Dedicated rejects other values and keeps standard speed during duels. All players may request a DEV transfer by map ID and current epoch. This bypasses regular exit, level and quest prerequisites but never supplies a coordinate or grants progress. Dedicated resolves a non-arena safe anchor and uses the existing checkpoint and scene transfer path. Normal exits keep their original rules. Automatic cycling sends the same request.

The demo exposes two persistent F12 actions to all accounts outside duels. QuestOp appends AllocateMany, DevLevel and DevGold without changing the QuestIntent layout. Dedicated applies the usual epoch, request sequence, alive, lease and busy checks. DevLevel grants the remaining EXP to exactly one level (cap 20) with normal attribute rules. DevGold grants 10,000 gold. Neither trusts a client delta. AllocateMany reads the count from the item field, validates it against unspent points before narrowing, then spends the whole count on one attribute in one progression commit. Allocate still spends one. Existing saves keep their levels and objective versions.

Online storage, enhancement and transfer use the Offline widgets with read-only snapshots. Confirmation binds to the inventory revision and instance IDs. Dedicated validates each economy operation at the appropriate NPC. The public DEV menu does not expose operator credentials or the QA command file.

Dedicated accepts at most one input per simulation tick. Above five queued commands it may coalesce one adjacent equivalent hold, preserving presses, releases, drop and direction transitions. The replay window is capped at 25 ticks. During packet gaps Dedicated repeats directional input for at most five ticks. It preserves an already held jump for up to fourteen ticks to cover the second beat, without generating a new press or acknowledging missing input. An explicit release ends the hold. Owner error is measured after replay to the same input tick. The last confirmed server pose is older than the current predicted pose during normal network transit.

The owner snapshot carries the supporting surface from the motor step and the contact observed after Physics2D simulation as separate map-local indices. A landing may change the latter while the motor is still marked airborne. Replay consumes this contact once, then uses the simulated contacts again. Keep Client and Dedicated on the same build. Network jump timers use relative time so that an input remains buffered for the intended six ticks at 50 Hz.

A rewind can put the owner inside a one-way platform during ascent. Reconstruct passage from below for the overlapping collider pairs until the feet clear the top or leave the platform. Release those overrides on the next restore, reset or disable. Other actors keep their own support. Verify the replayed height against the uninterrupted jump and check that the owner lands on the bridge.

If the server advances more simulation steps than input acknowledgements, the owner can count an uninterrupted prefix of identical holds as already simulated. Catch-up acknowledgements reduce that overlap. Replay preserves the last five inputs and stops trimming at a press, release, drop or change of direction, jump hold or descent. This optimization applies only within the 25-tick window. It never advances the actual acknowledgement, refreshes the connection timer or frees unacknowledged history. Reusing a predicted pose still requires an exact match of the full motor state at the replay boundary. Speed changes and respawn invalidate earlier predictions.

The owner renders between the last two completed motor steps. Small corrections decay over render frames with a limit along the current step to prevent visible reversal during a steady run. A hunt warp or a correction of at least 0.8 m resets interpolation immediately. Collision, input replay and pickup distance use simulation positions.

Run `tools/check_online_jump.py` with `--midair --double --bridge --bridge-network --bridge-stalls` against the isolated QA deployment. Compare the owner and a second Client, including repeated taps while descending from the Vân Khê terrace. The stationary trials require a single continuous airborne interval in predicted, displayed and peer samples. Bridge trials check both landing surfaces and the hard correction counter across crossings and return walks. The stall trials pause the local UDP relay in both directions for 160–220 ms at six points in the crossing while both Clients and Dedicated keep running.

The Online bag follows the [item selection contract](gameplay-runtime.md#shared-item-ui). After a sort, an absorbed stack can follow a unique compatible survivor in the acknowledged snapshot. Ambiguous or missing selections clear the details and pending confirmation. The equipment column compares item contributions for the same slot using `EquipmentStatEvaluator`. Unlocked Tinh Hoa bonuses already contribute to those values. The breakdown is for display only.

Online preferences are scoped to one login. The Client retains them across map admissions and session recovery. Automatic HP, MP and food requests are opt-in. At most one category is requested per supply check, in that order. Wait for a matching inventory response and for pending writes to finish. Ignore stale epochs, unavailable bag entries and level-locked items. Suspend automatic use for dead characters, all duel phases and the Arena. Dedicated uses the existing consumable validator, item selection and debit path. There is no automatic resource grant or new save field. The optional ring displays the same 3.5 m search radius as Offline, centered on the Online actor.

Online and Offline use the same world sprite, drop arc, rarity glow and flight towards the picker. Normal and Linh Biến drops land below the source. Only Boss drops scatter horizontally. Separating overlapping icons does not move the pickup coordinates. A landed, unlocked item can take proximity focus. Clicking it or cycling targets pins it for manual pickup.

Online G continues during ordinary HUD navigation, including shop, inventory and chat. UI input stays with the active menu. Manual movement or target takeover, explicit stop, death, duel, leaving the world and diagnostic actions can interrupt hunting. A low MP balance delays the next attempt.

In PvE, pressing E or Enter queues at most one strike against a specific spawn, life and skill. A ready strike can approach for up to 1.6 seconds on continuous ground within 4.5 horizontal units beyond reach. Stop after 0.35 seconds without progress. The short readiness buffer is 0.18 seconds. Movement, a modal, a different focus or a lost target cancels the approach. The Client sends ordinary movement and waits for both predicted and confirmed reach before sending one cast intent. Dedicated still validates the cast. Duel input, T and G use their own controls.

The HUD uses the shared quest tracker above map details, reserves a right column when fitting windows, and keeps the command row above the scrolling notification banner. The Q2 rack and all three Q11 seal pillars use the authored world sprites. Clicking a live prop and pressing E use the same validated quest intent. Dedicated chooses the fire or ice bar per spawn. In the mob effects byte bits 0–3 describe statuses, bit 4 selects ice and bits 5–7 carry the last landed skill index plus one (zero for damage over time). Mob impact playback requires a same-life HP decrease. For duel damage only (slot -1), the unused mob life field of DamagePopupRpc carries the landed skill index plus one. A zero means no clip. Both peers render the impact on the victim for positive damage in the current arena epoch. An empty skill clip falls back to the standard hit sprites. Cast playback alone cannot trigger a hit. Body order is mob, remote player, local player. Rear casting effects sit behind the players, front effects and impact sprites above them.

During auto-hunt, Dedicated marks each ground item as owned or foreign for each observer. This flag is a presentation hint. Public availability never implies ownership. The Client waits for an owned drop to land. Within the search radius it can approach over continuous ground using normal movement input. A player jump or movement cancels that walk. Both predicted and acknowledged positions must be within pickup range before sending the usual pickup intent. Automatic pickup is attempted once per visual handle and the next hunt step waits for an inventory acknowledgement. Manual pickup remains available after rejection. Dedicated rechecks range (1.5 m), lease, epoch, rights and bag capacity. Pickup cannot teleport the actor or bypass a map exit. Client and Dedicated must be rebuilt together for the updated `GroundItem` message.

<a id="client-sound"></a>

The Client reuses the authored feedback frames with a per-zone visual pool. Its audio presenter copies the local clip bank once per login and fills missing cues from the [shared Client sound set and credits](../../art-source/audio/demo/source.md). Dedicated never loads or plays the bank. Movement, weapon, impact, inventory and notification sounds each have one voice. A recorded cue alone does not prove playback. Each sword and bow skill has a distinct sound. Entering water triggers a single splash. Rapid pickups and hits are coalesced. Level and quest cues are distinct but share a cooldown so simultaneous rewards play only one chime. The duel bell sounds once when the server opens combat and twice on the settled result, excluding a system abort.

Positive damage addressed to a player spawn triggers a short hit pose and tint on the owner or visible peer for both mob and duel hits. An active skill retains its release timing. Death clears the flash. Only the two safe zones play a separate fading ambient loop. Offline listens to zone changes and Online switches on admission. The [audio credits](../../apps/game-unity/Assets/StreamingAssets/HuyenLo-audio.txt) ship in StreamingAssets.

Each predicted jump beat is presented at most once in an airborne interval. Historical ticks in reconciliation do not emit cues. Level and quest feedback use transitions after the first owner snapshot. Hit feedback is limited to the player who dealt or received the damage. A private inventory message carries a one-time HP or MP cue when Dedicated publishes the debit, before the Backend confirms the new revision. Subsequent snapshots, rejected requests and re-entry do not carry that cue.

The Client waits for grounded movement with no buffered jump or drop before requesting an auto-hunt step. Dedicated filters by the chosen species before ranking eligible Linh Biến ahead of ordinary targets. It rejects airborne steps and selects a destination on the authored lane, preferring the approach side if it fits. Each successful placement advances a byte sequence repeated in owner and peer snapshots. Receivers compare new snapshots against the last accepted sequence, including across byte wrap. Peers discard interpolation history on change. The owner still reconciles its inputs and counts large corrections. Both views show the mist effect at departure and arrival. Rejoining the same spawn preserves its sequence and seeds the owner's baseline in `WorldAdmission`. Deploy matching Client and Dedicated builds for these wire changes.

Use `tools/check_online_supplies.py` with a disposable loopback backend, Linux QA Client and Dedicated. One character starts empty. A separate test fixture starts with low HP, low MP and five of each supply. Drop replies through the first use and check the resumed and fresh-login inventories and gold. Use `tools/check_online_hunt_loot.py` for overlapping public drops, a full bag, private quest progression and relogin. Run `tools/check_online_combat.py` with `--jump-hunt` to start hunting on the second jump beat and check landing, observer motion, feedback and reconnect. Repeat with `--network` for UDP delay and loss.

The dedicated demo environment requires separate observer and GM credentials on the local HTTPS operator port, the Demo environment, the enable flag and the isolated `huyenlo_demo` database. The only accepted support action is `safe`, returning a stuck player outside the village to Vân Khê Thôn. It preserves HP/MP, inventory, currency and progression. Both the API and Dedicated reject grants, healing, class changes and quest skips. Previous requests remain available for audit. A request binds UUID, character, generation, revision, zone, epoch, action and reason. Dedicated rechecks eligibility, including pending duels and writes, then commits through the normal progression path. `demo_requests` records intent and the prior snapshot. The mutation receipt for that UUID and character determines the committed result. The shared demo GM credential identifies one operator role. An unprocessed request expires after 15 seconds.

A marker carries an opaque report ID. Dedicated adds the authoritative character, session generation, zone, epoch, server tick and acknowledged input. Local notes stay on the Client. On demo worlds only, Dedicated samples the actor’s motor every five ticks into a bounded queue of 100 entries, reset on admission including reconnect. On receipt of the marker it copies that history to the internal report. The demo Backend holds the latest 100 reports in memory. `GET /ops/world` omits movement history. Authenticated `GET /ops/reports/{id}` returns all matches for an explicit marker ID. A marker grants no permissions and cannot select a GM target. Verify character, generation and zone before using any report. See the [demo workflow](../00-development/setup.md#lan-world).

<a id="profile-authority"></a>

## Accounts, characters and sessions

**Demo & self-service accounts:** Start Menu supports Register (`POST /api/v1/auth/register`), Login, Character Create (`characterName`, fixed `headIndex` chosen at creation) and Character Select (`a-z0-9`, min 4 chars for credentials), plus seeded test accounts (`demo1..demo4`) and an offline `-offline` flag for local automated tests. Passwords use BCrypt/Argon2 hashes through pinned packages; no plaintext passwords in Git/logs. Character Select supports multiple characters/account.

`demo_new`, `demo_class`, `demo_mid`, `demo_end_sword`, `demo_end_bow` are fixture labels, not save authority.

Flow: Boot/Main Menu → Login → Character Select → connecting overlay → World at checkpoint; new characters start Vân Khê Thôn. No email/OAuth/password recovery/server browser/separate Loading Scene. Backend API returns a short-lived API session token. Character Select reads account-owned `characterId, name, level, class, headIndex`; Client inventory/Gold is untrusted.

Character selection requests a **one-time game ticket, TTL60 s**, bound to accountId/characterId/sessionId/expiry/nonce. Client submits it during connection approval; Game Server exchanges it with service credentials. Backend checks login/ownership/expiry/nonce, unconsumed ticket and no active lease. **Consume ticket + allocate lease atomically.** Reject expiry/replay; Client characterId alone proves no ownership.

Tokens never enter chat/logs; use TLS or isolated LAN.

**One writer per character.** A lease binds the character, Dedicated instance and session generation. Heartbeat every 30 seconds. Expiry occurs after 90 seconds without renewal. Reject old-generation mutations and checkpoints. A new ticket cannot bypass an active lease.

**ONL-09 session handoff.** After admission the server issues a random one-use proof bound to the character and generation. Keep it in Client memory only. Session pulses continue every 400 ms even while dead. Within the active epoch, a newly accepted movement tick beyond the previous high tick also counts as a pulse on Dedicated. The Client counts an advancing, validated movement acknowledgement. A duplicate input, an out-of-order gap fill or a server tick with a stalled acknowledgement cannot refresh that timer.

Outside PvP, treat three seconds of silence as a broken connection. Allow up to 15 seconds from the last valid pulse on the Dedicated clock, including detection. Preserve spawn ID, position, HP, MP, Food, cooldowns and status. Stop input but continue physics, AI, damage and timers. A disconnected character can die and is ineligible for new shared kill credit.

Only retry socket establishment while the transport is starting. Once authenticated, wait for scene admission under the server’s separate 15-second loading deadline. A successful handoff consumes the old proof. Disconnecting during the subsequent scene load requires a fresh session. On expiry or explicit logout, finish pending writes, save the final checkpoint if possible, despawn and release the lease. In PvP use the [duel rules](#online-duels) for cancellation, forfeiture or system abort.

The internal `POST /internal/v1/leases/resume` increments a live matching generation once, retaining the ordered potion sequence. Drain accepted mutations and checkpoint writes first. Rotate the proof and input epoch, then send full authoritative state including remaining cooldowns, current drops and personal rights with their original deadlines. A previous connection cannot issue commands for the replacement. A server restart loses the proof. The lease row remains as a fencing counter after expiry.

**Exhaustion outside PvP.** Record a critical HP=0 checkpoint and expose observation and revival choices. Dedicated validates the sender, epoch, death checkpoint sequence and selected action. The internal `POST /internal/v1/revive` commits the new checkpoint, revision, and any bag scroll debit under a single receipt. Require a matching exhausted checkpoint and a live lease. Concurrent choices can commit only once. A [revival scroll](../01-design/items-and-economy.md) restores half HP/MP at the current location. Returning to Vân Khê Thôn is free and restores full HP/MP. Protection lasts two seconds on the simulation clock. Both internal routes use the existing mutation receipt table.

**New-session recovery:** load canonical progression/checkpoint, derive MaxHP/MaxMP and clamp saved HP/MP. Farm/combat restores to checkpoint-map SafeAnchor. Vân Khê Thôn/Thanh Trúc Viện may restore exact checkpoint coordinates only if walkable/in bounds/outside exit-gate triggers; otherwise use that map's SafeAnchor. Arena is not a recovery map; use pre-Arena Vân Khê Thôn/pre-match state.

HP=0 remains dead at SafeAnchor with village/scroll choices; reconnect is not free revival. A new character without a checkpoint starts Vân Khê Thôn full HP/MP. Invalidated content MapId falls back to Vân Khê Thôn while preserving clamped HP/MP.

Session loss clears status, cooldowns, pending actions, threat and focus. Short resume retains live runtime. The Client remembers only the last successful online username as a local sign-in hint. The hint never grants a session.

**Food expiry (V006).** A meal debit and the character’s food template and UTC expiry commit together through the economy or quest endpoint. PostgreSQL starts a 30-minute interval. The receipt returns the original deadline on a retry. A fresh lease restores only an unexpired meal. Dedicated resumes one-second ticks with the remaining duration and grants no healing for time spent logged out. Old saves start without a meal. No timer can be reconstructed for a meal eaten before this migration. In-session death is different: valid observer focus remains under [input contract](gameplay-runtime.md#input-contract). Runtime PlayerId maps to characterId, not FishNet connection clientId.

Maintain `spent + unspent = 5 × (L−1)`. The novice reset occurs once; late class admission does not reset total points to20. Commit actual `ClassChosenLevel` with class and preserve through leveling/reset/reload. [Combat evaluator](../01-design/combat-and-character.md#class-combat) prevents HP loss on late Bow admission. Class fixtures must supply this datum.

Existing class data missing it needs a source-verified migration/import, never current-level guesses or silent base-HP changes. Demo import targets separate test accounts/characters only.

<a id="persistence"></a>

## Authoritative Backend and PostgreSQL persistence

Durable character state: level/EXP/class/`ClassChosenLevel`/attributes/points/reset flag; Gold/Journey; inventory/storage/equipment instances; learned SkillIds; per-QuestId progress/entitlements; `MpPotionTutorialArmed`/`MpPotionTutorialCompleted`; story/unlock/summary flags; receipts; checkpoint `(MapId,HP,MP,safePosition for safe areas,checkpointSeq,sessionGeneration,updatedAt)`.

**Na Di Phù — planned P1:** persist the purchased validity/activation record and its server UTC expiry with the inventory/purchase receipt once [start-of-validity policy](../01-design/items-and-economy.md#timed-fast-travel) is chosen. Validity continues through logout and server restart; reconnect never grants a fresh duration, and Client wall-clock changes cannot extend it. Repeated purchase/activation commands return their receipt rather than creating another pass/window. Travel reuses checkpoint transaction ordering and does not decrement charges; exact encoding/renewal remains OPEN, with no schema implemented.

ClassChosenLevel is nullable only before class admission; commit it atomically with class. Persist enough supply binding/selectedInstanceId/mentor-route data to retry the same instance/mentor, not arbitrary Client choices.

**MP onboarding, approved gameplay / G-D encoding:** per-character flags/receipt are independent of quest_progress; no extra QuestId/table/service is required. Q6 admission arms it with class/mentor; reserved Potion still has its own step-appropriate grant receipt. While Armed/not Completed, accepted MP use contributes Complete in the same ordered consume command. HP use/reject/full MP cannot complete.

Consume + Complete + receipt commit atomically. Runtime may retain accepted/pending Complete to prevent repeated hints/use, without claiming durability. Q6 turn-in/unlock ignores this flag. Reload uses committed flags and POT-01 reconciliation; no inference from Q6Completed/missing Potion, and no death/map/session reset/regrant. Versioned encoding/import policy needs G-D validation.

Checkpoints exclude exact farm/combat positions, Arena, Food ticks, CDs, pending casts, status, projectiles, threat/contribution and AI/Boss HP. isDead derives from HP=0. Stat changes clamp without auto-heal. PostgreSQL owns committed state; Game Server RAM owns session realtime state.

**Candidate schema — PROPOSAL/OPEN:** no SQL/backend implementation exists; G-D chooses encoding/constraints/migrations after integration. Candidate relations:

- `accounts(id,username UNIQUE,password_hash,enabled)`;
- `characters(id,account_id FK,name,level,exp,class_id,class_chosen_level nullable,gold,journey,reset_used,revision,lease_generation,...)`;
- `character_attributes(character_id PK/FK,str,vit,int,agi,unspent)`;
- `item_instances(id PK,character_id FK,location/slot,template_id,rarity,enhancement,quantity,binding)`;
- `character_skills(character_id,profile_id PK pair)`;
- `quest_progress(character_id,quest_id PK pair,state,active_group,typed counters/Q4 tutorialOrdinal/RNG outcomes/placed flags,entitlement_state)`;
- `character_unlocks(character_id,flag_id PK pair)`;
- `recovery_checkpoints(character_id PK/FK,map_id,hp,mp,safe_x nullable,safe_y nullable,checkpoint_seq,session_generation,updated_at)`;
- `mutation_receipts(command_id PK,result,created_at)`;
- `combat_deaths(death_id PK,map_id,mob_id,slot,life,linh_bien,payload_hash,committed_at)` and `combat_credits(death_id,character_id,quest_id,active_group,linh_bien,actual_hp_lost)`;
- `world_loot(item_instance_id PK,death_id,map_id,payload,ownership_snapshot,deadlines,claimed_by nullable)`;
- `game_tickets` / `character_leases`;
- `pvp_escrows(invite_id PK,two_character_ids,stake_each,match_id UNIQUE nullable,phase,server_instance_id,active_at,outcome,settled_at)` plus unique MatchId settlement receipts.

Quest counters may be versioned JSONB. No file-save authority or duplicated static Item/Mob/SkillDefinitions.

**Checkpoint cadence — BASELINE:** every **30 s** outside Arena, not every hit/Food tick. Critical checkpoints: map transition (destination commit first), orderly logout, reconnect-grace expiry, death, revive/village return and before/after PvP. Potion persistence uses the ordered stream below, never consume/checkpoint ACK before realtime heal.

Arena persists recovery-needed consume/receipt/quota, not live Arena HP/MP over pre-Arena checkpoint. Both pre-Arena checkpoints commit with escrow; result/abort returns active sessions to Vân Khê Thôn with pre-match clamped HP/MP.

`sessionGeneration + checkpointSeq` is monotonic; reject late pre-transition/death/escrow packets. Only Game Server supplies state. Retry failed periodic writes with the same ID. A crash may lose roughly one checkpoint cycle except critical boundaries, not already committed inventory/progression. Logout waits for critical ACK; prolonged outage closes with notice and next join uses last durable state.

**Transaction boundary:** Server computes once from definitions/snapshots: deathID, contribution/quest eligibility, rolls/enhance RNG and inventory preview. Backend API never reruns combat/drop formulas. Internal service validates credential/lease/generation/commandId/expected revisions/IDs/capacity/ownership, then commits deltas/canonical result.

Receipt lookup precedes revision checking; new commands require current lease/revision.

One death atomically commits N recipients' rewards/quest credit/shared pile/death receipt, or rolls back all, locking character rows by stable ID. Terminal-pending receives no new hits, respawn or reward publication until ACK/finalize. Ground→Inventory claim and receipt share one transaction, one winner.

Turn-in simulates consuming remaining bound inputs then reward merges/net capacity; placed Q11 fragments only revalidate flags. Consume/reward/Completed/unlock/rights cleanup commit together. Failed enhancement still commits its cost/receipt; transfer consumes source/cost and updates target atomically.

Q6 verifies both discovery Talk receipts then commits class/ClassChosenLevel/mentor/grant/active group/MpPotionTutorialArmed together. Its later core-objective turn-in validates the same mentor with a separate receipt, never waiting for MpPotionTutorialCompleted.

**Retries/outages:** durable reward/claim/turn-in/gear/escrow publish success after ACK. Potion is the realtime exception: simulation admission/consume/effect is final for its tick; ACK confirms durability without replaying heal or undoing combat. Logout resolves pending commands/checkpoints/escrow before releasing lease. Unknown commit retains immutable payload/commandId and retries with backoff.

Backend/DB failure pauses mutations/reward-generating actions/PvP and reports interruption. PvP cannot continue without settlement capability: SYSTEM_ABORT and eventual refund. Lease expiry closes/fences the writer. Lost ACK returns the committed receipt without reroll/regrant. Definite reject reconciles instead of infinite retries. No Kafka/event sourcing/distributed transactions.

**Escrow recovery:** inviteId precedes MatchId. HELD locks both rows, validates stake/funds, debits each W and writes pre-Arena checkpoints; same-invite retry cannot debit again. HELD ACK permits MatchId bind/countdown; ACTIVE ACK precedes combat. Unaccepted invite expiry never debits. HELD/BIND failure, pre-ACTIVE disconnect or Server crash refunds100% idempotently.

Server WIN/FORFEIT identifies the actual two participants. Backend API pays winner `2W ×0.90`; DRAW each `W ×0.90`; SYSTEM_ABORT each W. Fee and winner **Journey +200** share the two-row settlement transaction/receipt. Receipt precedes revision; committed terminal outcome blocks conflicting settlement.

Reconcile unbound HELD after **60 s**, or orphaned matches after **90 s** without server heartbeat, **only without settlement receipt**. Locks/unique state serialize result/refund races. During outage refund remains pending, never displayed as returned before ACK. Valid Potion consumption is not refunded. No separate payout service is needed.

**World recovery:** restore committed, unexpired world_loot with original UTC deadlines; cleanup is idempotent, never rerolls. Normal slot generation/variant and Boss HP/phase/threat/respawn deadline are RAM-only. Restart creates new normal lives and **one full-HP Alive Boss**, without old encounter credit/loot.

Boss may appear earlier after restart: avoid deliberate restarts during demonstration and test this P0 limitation; add persisted deadlines only if exploit evidence requires it. Crash PvP refunds100% on backend recovery without Journey; settled matches keep their receipts, never convert to abort. DB corruption/migration failure blocks gameplay startup, not a silently empty world.

<a id="timers"></a>

## Timers and empty maps

| Timer/state | Authority | Empty map/restart |
| --- | --- | --- |
| Normal/Linh slot deadline and cap occupancy | Global SpawnManager/Server RAM | AI may pause; resolve each due slot once on re-entry; restart creates/rolls a new life |
| Ground-loot deadline/claim | Server windows; Backend API/PostgreSQL pile/claim | UTC continues; restore only unexpired piles |
| Boss spawn/death/HP/phase | Server RAM | Countdown continues without players; restart one full-HP Alive Boss, discard old encounter/threat/contribution |
| Skill/Food/Potion/status/exact HP/MP/position | Server session clock/RAM | Short resume retains runtime. Fresh sessions restore the checkpoint and unexpired meal, clear cooldowns and status under [recovery policy](#profile-authority) |

One Server combat clock, no trusted Client timestamps. Expired timers process idempotently, without catch-up spawning multiple Bosses/piles. WorldBossManager tracks actual direct/DoT loss and clears on wipe; owner governs scheduler/Slow/Cuồng Mạch. Commit Boss shared pile/per-recipient credit before broadcast; Q12 cannot spawn Boss. P0 cannot restore mid-fight. MapId correctness is independent of hide/show.

<a id="potion-durability"></a>

## Realtime Potions and durability

**LOCKED invariant:** at the simulation tick validate generation/commandId/available inventory/level/alive/missing HP-MP/CD/PvP quota. Acceptance atomically consumes one authoritative RAM Potion, increments quota/CD, applies healing and emits one accepted result. No DB wait to save the player; duplicates return the original result.

**Minimum direction:** one writer per character and an ordered mutation stream with commandId/generation/sequence/immutable inventory delta/result receipt. Pending-debited items cannot be sold/stored/used again. Durable consume and qualifying progress/onboarding share the action transaction; MP tutorial writes MpPotionTutorialCompleted, not a Q6-blocking UsedMpPotion objective. ACK never reapplies effects.

Ordered checkpoints cannot overwrite later damage/Food/death with button-time HP snapshots.

Live resume uses the same RAM/pending IDs, not reloaded old inventory. A new session cannot start while an old writer/pending reconciliation still has write rights. Fencing, receipt-before-revision and atomic debit remain required. UI may distinguish gameplay accepted/durability pending; durable rewards/quest completion still wait for commit.

**ONL-06 process recovery.** One Dedicated writer owns a persistent directory per server instance. Before healing, write command UUID, server instance, character, generation, sequence, item ID and template to a temporary file, flush the managed buffer to the OS, close the file, then rename to `.debit`. Publication accepts exactly one unit. A worker requests a device flush before sending the API debit, keeping variable device latency off the simulation thread. A device flush failure is logged and still requires an authoritative database debit. The asynchronous `POST /internal/v1/economy/potion` applies the debit, MP tutorial transition when armed, generation-scoped sequence and receipt together. Delete the file after a matching receipt. The API checks a previous receipt before sequence and revision. Replaying a different debit with that UUID conflicts.

On restart, resolve published entries in generation and sequence order **before** admitting clients. Recovery can finish the same unreleased generation even after lease expiry. A new generation, wrong server or released lease fences it. A missing predecessor may have committed, so recovery checks the locked stack and sequence instead of assuming the last known revision. Failure to reconcile blocks admission. Recovery never heals. This covers process failure with the same disk and one server. Machine or disk loss and distributed failover remain outside this guarantee.

**Writer ordering.** Death grants, item changes, pickup and Potion debits share each character's mutation queue. Death batches join every recipient queue in one order. Other inventory writes wait for a new intent when busy. An accepted Potion has already reduced available quantity. For the next admission the queue must contain fewer than eight mutations, no debit older than seven seconds, no inventory rewrite or loot claim, and the lease renewal must be less than 75 s old (90 s lease). Three failed debit attempts isolate the writer. Logout waits for the queue. Transfer requires an idle writer. Checkpoints have a separate monotonic sequence and never carry inventory.

**V003 inventory.** Apply diffs under the character lock. A zero ID requests allocation, a surviving ID must belong to this character and retain template, rarity and binding. Defer slot uniqueness only during the swap transaction and return canonical rows. A loot merge adds the stored drop quantity to a matching stack, validates the resulting total and marks the drop claimed atomically. Load active drops by UUID cursor with original UTC deadlines. Dedicated validates zone, distance and ownership against the pre-reward levels when available.

ACK timeout cannot reset quota. [POT-01](../04-production/playtest-and-balance.md#potion-acceptance) must cover process crash before persistence, not only lost ACK after commit.

<a id="a13"></a>

## A13 — Character Select preview

TECH-01/ART-01: default/class preview with name/level/class needs no extra data; exact gear can reuse the rig but requires an approved read-only canonical visual summary. Final preview choice/dependency remains OPEN. Login/Select is TARGET P0, deferred from the first local slice. Validate P11/P12 without redesigning accounts.

<a id="a15"></a>

## A15 — terminal-pending death

TECH-01/SAVE-01/ART-01: showing death only after ACK is consistent but delayed; immediate Server-terminal presentation needs distinct event/state handling. Present Server terminal state, never a Client death guess. Durable success/reward/respawn waits for commit; deathUtc/deadlines do not shift with animation/ACK. Pre-ACK presentation event and exact deathUtc t0/cap ordering remain OPEN for P06/P12.

<a id="personal-quest-recovery"></a>

## Personal quest entitlement and recovery · ONL-07

The [Online P0 route](../01-design/quests-and-narrative.md#online-p0) uses one non-repeatable run per character and quest. The Dedicated reconstructs the journal from `quest_progress` and versioned `state_json`. Private `QuestView` and `GroundItem` messages go only to the owning connection. A visual handle is valid for one appearance, map epoch and player. It never enters shared loot.

The owner-only journal carries all twelve states in a 64-bit field, four bits per one-based catalog order, alongside the active objective and recovery markers. Dedicated derives it from the same quest machine that authorizes turn-in. Q9 stays independent of the main route. A legacy save at Q12 without Q11 shows Q11 as skipped, never completed. The Client reads local definitions for names and reward previews, respects the old Q4 armor route and the tier III entitlement, and never writes progression by selecting a list entry. Update Client and Dedicated together when this message layout changes.

Offline and Dedicated use `QuestCatalog.JourneyForTurnIn` for the same Journey award. A successful turn-in grants 150 points plus 300 for Q7, Q11 or Q12 in the same operation. The [chapter recap](../01-design/game-design.md#chuong-truyen) also checks level. Viewing it, reaching the level later or loading an existing save never grants points. Existing balances and quest Gold are unchanged.

The Online J panel shows the saved Journey balance and a separate, session-only breakdown. Dedicated counts credited normal, Linh Biến and Boss kills, quest turn-ins, chapter bonuses and duel wins after the corresponding write succeeds. A chapter turn-in counts as one quest and one bonus. Only the owner receives the reliable `JourneySession` snapshot on admission and when points change. Resume and map changes retain these counters on the same player. A new login starts at zero session points while the saved balance is preserved. No award is computed from these counters.

Migration V004 records the grant ID, owner, quest, source, map, coordinates and template in `quest_rights`. The unique source key survives pickup. The source is a death UUID or the authored Q2 rack. Combat grants commit with the death receipt, including `combat_credits.outcome` for misses. New sessions load only unclaimed rights. Claim binds the command to the right and verifies owner, source map and a bag quantity increment of one in the same transaction. The character revision serializes quest and economy changes. No periodic rewrite of pending rights is needed.

The Dedicated sends `/internal/v1/quests/commit` with a checkpoint on quest actions. The existing `/internal/v1/checkpoints` endpoint acknowledges exact retries of the current checkpoint and rejects a different payload at the same sequence. The 30 s timer runs separately from lease renewal and waits for pending writes. Pre-Arena checkpointing stays with the escrow transaction in ONL-08.

**Ordering:** source/death transaction persists eligible active group, RNG success **and failure**, entitlement before ground exposure; rollback creates no grant. Payload is immutable. Pickup atomically adds Inventory/marks Claimed/writes receipt+revisions; uncertain ACK queries receipt, never regrants. Merge records survivor mapping/delta; split cannot duplicate the incoming ID.

Turn-in atomically consumes/rewards/completes/marks Consumed/cleans rights. Backend API validates credential/lease/ownership/revisions/constraints and commits Server results, not a second realtime combat/quest engine.

**Bounds:** objective-needed quantities only, with bag+outstanding rights serialized by revision; cap-reaching kills add no rights. Visual TTL is **60 s**. One active representation per right/current writer/session; epoch/generation rejects old pickup.

Cosmetic TTL/offset/phase need not write durable rows on every reoffer if restoration/fencing is proven. TTL/map exit does not expire Pending rights. Clean up after committed consume/completion/cancel, with G-D receipt retention against replay. No permanent ground or unbounded pending from kill spam.

**Recovery UX:** alive owner returns to **sourceMap**; reoffer at the old valid/reachable source or a nearby authored anchor in the same map after content/death-position invalidation. Tracker shows uncollected item/recovery region. No teleport-to-bag/random-current-map/village/new NPC service. Source/marker PrimaryAction or a recovery zone may expose ground; exact trigger/anchor/glyph PROBE.

Server authoring/physics validates reachability/ground/bounds and regular/personal offsets, not trusted Client placement. Other players cannot see/claim. Multiple owner items need separation/deterministic selection, not solid-hidden/out-of-map/click-blocked placement.

| Lifecycle/failure | Required result |
| --- | --- |
| Full bag/revision conflict | No add/claim/collection credit; retain Pending. Conflict resolves receipt/reload/new request, never changed payload under an old ID |
| TTL/map change | Retire visual, retain right; sourceMap reoffer without reroll/re-kill |
| Death/revive | No quest-bound loss; Pending retained; dead cannot pick up; shadow does not deliver items |
| Resume≤grace | Same session/ground until TTL; no duplicate actor/representation |
| New session/restart | Load committed aggregate; Claimed only in bag, Pending gets new sourceMap generation. Reject old lease/RPC; Client cannot infer uncommitted death grants |
| Duplicate/concurrent pickup | Same command returns receipt; different commands on one right serialize, one winner with atomic revisions/ownership |
| Completed | Atomic consume/cleanup; no future-step reoffer/grant; old callbacks reject epoch/state |
| Abandon | Not P0; future support needs atomic epoch/items/rights cancel against infinite reaccept/vendor grants |
| Outage/unknown commit | Pause durable mutation; query/retry receipt; no success before ACK or RAM fallback unlock/progress |

G-D acceptance: crash before/after source/death/claim/turn-in commit, lost ACK, two writers/old generation, TTL/resume/death/map/content-anchor changes, **60/60 with/without compatible stack**, N eligible/outsiders, Completed/future-abandon replay. RAM proves transitions only. Potion crash windows and A15 clock/cap ordering remain separate OPEN problems.

<a id="identity-death-receipts"></a>

## MobIdentity credit and source provenance — TARGET

Death result pins `deathId/mobIdentityRef/variant/life/MapId` and each recipient's active QuestId/objectiveGroup **before reward/step transitions**. [Quest](../01-design/quests-and-narrative.md#mob-identity-credit) defines standard eligibility, without SpawnGroup whitelists/quest-map gates; markers/variants/Boss use typed predicates.

**ONL-05 boundary.** Dedicated sends one immutable `POST /internal/v1/combat/death-commit` for a death with grants or drops. The transaction reserves the death UUID before validating each writer's lease generation and expected revision in character ID order. An identical retry returns the receipt even after logout. A changed payload or stale recipient rejects the entire write. Dedicated publishes progression after acknowledgement. Movement checkpoints remain separate. The receipt covers retries of a submitted result. A process crash before submission can still lose an in-memory result.

The server indexes the exported slot within a map and increments its life on respawn or boss reset. Network epoch fences map transitions. The ledger uses character IDs and caps credited damage at remaining HP. On a qualifying active objective, the combat credit stores the group and damage for subsequent quest processing. Item pickup and quest counter progression remain ONL-06 and ONL-07 respectively.

Backend API validates trusted result/lease/definition revision/constraints, never queries mobs or computes damage.

Group/slot/sourceMap/death position is provenance/recovery, not credit whitelist. Q8/Q10/Q11 material retains actual deathMap/anchor, including Q10 Bạch Vân Nhai, with same-map fallback. RNG outcome pins `(deathId,characterId,questEpoch,objectiveGroup,objectiveId,definitionRevision)` + eligible snapshot + success/failure + immutable payload/right refs.

Commit/dedup failures as well as successes; replay/full bag cannot reroll/change outcomes. NPC source identity is `(characterId,QuestId,questEpoch,grantId)` with npc/map provenance, not mandatory qualifyingOrdinal/deathId. Q4 tutorial **#5** independently grants one armor/one sample.

Bound Pending rights by bag + unconsumed outstanding rights, serializing concurrent deaths without double-counting claim quantities. No rights after N; TTL/consume cannot reset RNG budgets. G-D bounds outcome/failure retention by quest epoch/death-receipt retention, not unlimited rows per post-cap kill.

Q11 batch grant pins three distinct fragment payloads. Full bags/partial claims/reconnect retain only unclaimed rights without duplicating a batch. Exact delivery encoding is an engineering spike and cannot decide the OPEN material-consume boundary. Placement atomically consumes the correct bound fragment + placed flag + receipt/revision; replay returns its original result and consumed items do not erase flags.

Access reads committed flags + approved completion policy, not UI/missing fragments. [Quest](../01-design/quests-and-narrative.md#q11-restoration) owns OPEN endpoint/order/level. Q12 retains specific Boss/life/**10%**/corpse/reset predicates.

**OPEN crash boundary:** immutable RAM results are not durable. Publish no ground/reward/collection success before ACK. Replay committed success/failure, never backend rerolls. TECH-01 must prove pre-handoff/commit process-crash policy: preserve the original lethal/death result or abort an uncommitted event as approved. A RAM queue cannot promise persisted death, nor may restored actors reroll the same deathId.

This also covers regular outcomes.

**P0 G-D candidate, not selected:** commit-before-reward; after crash reconcile receipts to distinguish committed/lost-ACK from truly uncommitted. Missing receipt/query timeout is not enough to abort: fence/reconcile old-writer in-flight requests and retain unknown-commit policy.

Only once confirmed unable to commit late may an uncommitted death be aborted and normal lives recreated per recovery, never replaying/rerolling that deathId. Committed events restore the same receipt/result/original pile deadline without another grant. This avoids a separate uncommitted-RNG journal but may lose a just-observed pre-crash death reward.

Prove before/after commit/ACK, N-recipient atomicity and A15 clock/cap ordering at G-D.

Implementation must version definitions; there are no current production saves/SQL migrations. Fixtures cannot turn counters/group whitelists/virtual collection into rewards. Reset or approve a one-time import preserving committed receipts/rights, without retroactive pre-step credit/duplicated ordinary rewards. Exact encoding/unique constraints remain G-D.

Test wrong identity/same rig, same identity/other group-or-quest-map, player/mob differentMap, repeated slot/new life, future step, lost ACK/full bag/TTL/restart and atomic N-recipient rollback.

Split/Sort-Merge/Discard atomically commit quantity/location + receipt/revision. Split creates a new stack ID, not source receipt copies; merge maps survivor; Discard creates no world_loot. Same ID/different payload rejects; resolve uncertain ACK before dependent mutation. Map Info is runtime population replication, not checkpoint authority or Client-incremented durable counts.

Q11 NPC grant/material consume preflights the approved boundary: if at Bách, use net capacity after consume; if at Lâm, receipt/epoch links to Bách without a second consume. Claimed fragments never regrant, each placement uses its bound identity. Full-batch vs partial delivery remains OPEN; creating Pending rights is not restoration completion.
