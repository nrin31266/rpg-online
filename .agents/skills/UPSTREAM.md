# Repository skills

This inventory owns skill sources, revisions and intended use. [AGENTS](../../AGENTS.md) owns project rules;
[setup](../../docs/00-development/setup.md) owns onboarding. Upstream instructions/resources are retained;
generic examples do not become project requirements.

## Choose by task

| Skill | Use for | Project constraints |
| --- | --- | --- |
| `unity-mcp-orchestrator` | Inspect/edit Unity through MCP | Correct project and v10.0.0 schemas; check compile/Console; preserve dirty scenes |
| `unity-csharp-scripting` | C# lifecycle/serialization | Use Physics2D; reuse its bundled read-only meta/GUID checker |
| `unity-input-system` | Input actions and UI/gameplay input | Follow intent ownership; do not add gamepad/rebinding or change approved bindings |
| `unity-tilemap-2d` | Tile Palette, Tilemap and collider integration | Manifest pins Extras 8.0.3; do not downgrade to the example version; follow World/Runtime layers |
| `game-ui-ux` | HUD/menu, focus, scaling and usability | PC scope and current UI contracts; no new UI framework or mobile scope |
| `audio-design` | SFX/music, mixing and feedback | Presentation only; audio does not own hits or pause the authority clock |
| `performance-optimization` | Profile and investigate hotspots | Measure target builds; no speculative FPS claims, ECS or pooling framework |

Generic Unity skills target 6.3 LTS; this project pins 6000.5.9f1 and its package lock. Check installed-version
APIs before applying examples. Read only relevant resources, not the entire inventory for every edit.

## Pinned sources

| Installed skills | Source | Revision | License |
| --- | --- | --- | --- |
| `unity-mcp-orchestrator` | [CoplayDev/unity-mcp, unity-mcp-skill](https://github.com/CoplayDev/unity-mcp/tree/d49ae2953580f3481beb1e084a1da2682f0b5610/unity-mcp-skill) | `d49ae2953580f3481beb1e084a1da2682f0b5610` (v10.0.0) | [MIT](LICENSE-UNITY-MCP.txt) |
| Other six skills | [gamedev-skills/awesome-gamedev-agent-skills](https://github.com/gamedev-skills/awesome-gamedev-agent-skills/tree/19d93f97c9c1ea0f8b306e77aa81e0d3e352d3e9/skills) | `19d93f97c9c1ea0f8b306e77aa81e0d3e352d3e9` | [Apache-2.0](LICENSE-GAMEDEV.txt) |

Installed on 2026-11-05 with Codex's skill-installer using explicit repository/revision/path/destination.
The three generic Unity skills originate in `skills/unity/`; UI/audio/performance in `skills/disciplines/`.
Keep each bundle's references/scripts with its `SKILL.md`. One trailing-space-only line in the MCP skill
was normalized for the repository whitespace check; its instructions are unchanged.

Routers, other engines, genre packs, 3D physics/humanoid animation, local saves and service-hosting skills
are excluded. No custom skill is needed to duplicate AGENTS or maintain a second checklist.

## Maintenance and personal globals

Updates select a specific upstream revision, inspect changed instructions/resources/scripts and licenses,
then reconcile with package versions/project contracts. Replace only that bundle, review the diff and update
this table. Do not auto-update a whole pack. Review new checker code before executing it.

Bootstrap links `.claude/skills` to this inventory. Do not maintain copied Claude versions. Personal globals
are optional and not committed. The maintainer's `systematic-debugging` and `verification-before-completion`
come from [obra/superpowers](https://github.com/obra/superpowers/tree/22f0b463e7a5e579904dd6211a520321035526f7/skills),
revision `22f0b463e7a5e579904dd6211a520321035526f7`, MIT, in `~/.agents/skills`; Claude's global path links there.
Other existing globals were preserved. Verification uses relevant fresh evidence, not a full-suite rerun
before every response. [Codex discovery](https://learn.chatgpt.com/docs/build-skills), [Claude discovery](https://code.claude.com/docs/en/skills).
