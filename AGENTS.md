# Huyền Lộ — working contract

The shared Unity project is `apps/game-unity`. ProjectVersion, manifest and lockfile own versions.
Client and Dedicated share that project and revision. FishNet `4.7.5` with Tugboat UDP lives in
`Assets/Gameplay/Runtime/Network/{Client,Server,Shared}`. The ASP.NET Core 8 Minimal API in `apps/backend`
owns PostgreSQL 16 persistence. See [Online Backlog](docs/04-production/online-handoff-and-backlog.md#online-progress)
for implementation status and [Roadmap](docs/04-production/roadmap.md) for acceptance gates.
Designs and fixtures do not prove completion.

## Read for the task

| Change | Read and verify |
| --- | --- |
| Copy, links or an isolated edit | Affected files, callers when relevant and diff; no documentation sweep |
| Feature logic, unclear bug or several files | [Docs map](docs/README.md), relevant design/technical owners and consumers; brief plan and regression checks |
| Art, animation, maps or visual UI | [Art](docs/03-art/art-and-visual-production.md), [asset workflow](docs/00-development/tooling-and-assets.md) and relevant acceptance cases |
| Auth, persistence, networking, schema, CI or major dependencies | Contracts, consumers, current official docs for the installed version and integration checks |

Use targeted `rg` and bounded section reads. Load only relevant skills/references; keep logs out of context.
English is used for this contract, technical specs and the skill inventory. Design, art and team guides use
Vietnamese. Preserve localized display names, stable IDs, numbers and meaning when editing either language.
OPEN/PROPOSAL is not an approved requirement. Code describes current behavior; accepted requirements define
the target. Investigate disagreements rather than rewriting docs to hide bugs. Each fact has one owner:
intentional contract changes update that owner and its consumers; other documents link to it.

## Preserve the boundaries

- Client and Dedicated builds use one Unity gameplay/definition source and revision. Input/UI creates intents;
  session authority validates and decides outcomes. Presentation and AnimationEvents do not cause damage.
- Dedicated owns simulation/combat. Backend API (`apps/backend`, ASP.NET Core 8 Minimal API) owns durable transactions; PostgreSQL stores progression. Do not put
  a second combat engine in the Backend, SQL in the Client or authoritative saves in local JSON.
- ScriptableObjects are definitions with stable IDs; mutable runtime state is separate. Reuse project patterns;
  add no speculative DI, event bus, ECS, engine, transport or framework.
- Generic skills do not change the game contract. Rigidbody 3D, humanoid rigs, local saves, gamepads and other
  engines in examples are not requirements. Use Physics2D and current input/visual contracts.
- Keep the pinned Editor/packages. Do not upgrade SDKs, switch LTS or remove packages as incidental cleanup.
  Check version-sensitive APIs against official docs; state concrete fallbacks when a tool is unavailable.
- Use Context7 only when the task needs library/API documentation, not on every task. Select the official
  library and pinned version; if coverage is missing or ambiguous, read version-matched official docs directly.
  Keep queries narrow and public: no repository source, private design, credentials or logs. Context7 snippets
  do not override project contracts or prove runtime behavior.

## Work with Unity and assets

- Keep Force Text and Visible Meta Files. Move/rename/delete assets with their `.meta`; preserve GUIDs and refs.
  Prefer Editor/CLI/MCP operations for scenes, prefabs, Inspector values and import; do not guess Unity YAML.
- Before Editor writes, inspect project identity, scene and dirty state. Do not save/close another person's
  working scene. After script/asset changes, check compilation, Console and the affected behavior.
- One writer per scene/prefab/editable artwork at a time; separate independent work through prefabs and file
  scopes. Do not overwrite artwork, reimport everything or regenerate a catalog outside the task.
- Editable sources go in `art-source/`; import each selected PNG once into Unity. Keep provenance per
  [pipeline](docs/00-development/tooling-and-assets.md#duong-di-asset); exclude rejects, caches and verbose output.
- Multi-file image inspection: when browsing or picking sprites/effects/objects/mobs from directories containing many PNGs (such as `research/SRC NSOACE FIX/Data/Img/` or `art-source/`), never read individual PNGs one by one. First generate a labeled contact-sheet PNG grid (filename + dimensions per cell) into scratch/temp using Python/PIL, then inspect only the contact sheet(s).
- PixelLab supports web/Aseprite and MCP/API workflows. Generation tasks need a reference, output, reviewer and
  assigned credit/call ceiling. No assigned ceiling means no generation. Do not buy plans, retry indefinitely
  or generate when inspection is sufficient. Keep keys in local config/environment, never Git, Client or logs.

## Skills and collaboration

[Inventory](.agents/skills/UPSTREAM.md) owns installed sources and revisions. Select by task, not file extension.
Project contracts govern generic advice. Do not install a router/full pack or alter machine-wide model settings.
Claude imports this file through `CLAUDE.md`; bootstrap links the same repo skills. Global skills are optional.
Use one agent unless the user requests delegation. Preserve unrelated work/history. Only commit/push the
authorized scope; do not merge or force-push automatically. Decide reversible details within the contract.
Ask about ambiguous product semantics, conflicting contracts, data loss or out-of-scope actions; continue
independent work while waiting.

## Finish with evidence

Use the [verification workflow](docs/00-development/workflow.md#kiem-chung). Run only the checks directly related
to the changed behavior and its affected consumers. Run the full project suite only when the user asks for it.
Text-only edits do not need new tests.
After Unity asset edits run the bundled GUID/meta checker and import/compile; static checks do not prove runtime.
Review final diff/status and documentation impact. Report commands actually run, revision/environment, results
and limitations. Never infer FPS, feel, online correctness or completion from mocks, screenshots or compilation.
