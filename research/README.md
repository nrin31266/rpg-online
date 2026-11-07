# Reference notes for Huyền Lộ

Keep these implementation insights from the NSO reference investigation. The [documentation map](../docs/README.md) routes to current game requirements; this note does not add mechanics or establish production budgets. The approved visual/production direction is owned by [Art](../docs/03-art/art-and-visual-production.md#approved-art-direction).

## Useful findings

| Reference observation | Application to Huyền Lộ | Current owner |
| --- | --- | --- |
| Modular characters resolve pose-indexed head, upper, lower and weapon fragments with offsets; equipment is not a full costume painted over a complete body. | Test compatible Visual Sets against one pose schema, including crossed outfits, facing, grip/back sockets and actual hand alignment. Count unique raster work and reuse separately. | [Character art](../docs/03-art/art-and-visual-production.md#master-pose) |
| Sword transformations and bow draw/release require different visible shapes. | Validate Sword and Bow early; a rotated weapon alone cannot prove a readable attack or correct bow/string/nock. Keep eight states/26 logical samples; raster mapping remains an art probe. | [Art probe](../docs/03-art/art-and-visual-production.md#first-art-probe) |
| Target selection, approach and attack execution are separate decisions; a visual projectile can travel after the result has been resolved. | Keep ActiveFocus, typed intents, authoritative eligibility/results and cosmetic playback separate. Do not use sprite overlap, VFX collision or AnimationEvent as damage authority. | [Runtime](../docs/02-technical/gameplay-runtime.md#active-focus) |
| Fixed spawn positions and terrain arrangement produce farm pockets, travel loops and access constraints together. | Author route geometry, spawn regions, reachable loot and visual telegraphs in one map workflow; validate the loop with both classes. Do not copy reference spawn counts, ranges or respawn timings. | [World](../docs/01-design/world-and-content.md) |
| Map, mob and effect assets use different metadata and slicing layouts; an atlas is not its own gameplay definition. | Use Unity authoring/definitions and stable IDs; inspect real frame bounds, anchors and timing rather than assuming one grid or state count for all assets. | [Art/runtime integration](../docs/02-technical/gameplay-runtime.md#art-contract) |
| Reference clients use hardware-specific rendering and simulation shortcuts. | Keep Dedicated authority and one source for Client/Server maps. Use one world-art source resolution and validate camera/output scaling rather than creating four parallel resolution sets. | [Architecture](../docs/02-technical/gameplay-runtime.md#architecture-discipline) |

## Shared NSO visual study

The [shared study](../art-source/references/nso/README.md) contains density-3 previews and four editable Aseprite masters: all 30 poses, four Head parts (23 default), 24 sword/bow paints through source level 100 (64/67 explicitly added; custom120 excluded), 18 nonempty Fly branches and six miss/hit comparisons. Bù nhìn 0 plus user-selected Nấm độc 53, Sói xanh 178 and Huyền nhãn phong 134 are visual references; they do not replace Huyền Lộ's canonical mobs. The [selected source assets](../art-source/references/nso/assets/README.md) include 191 fragments and 10 mob frames with mapping/provenance in the manifest. PNG/GIF/master files use LFS; using and rebuilding the study need no local research, SQL or JAR.

The [source note](../art-source/references/nso/SOURCE.md) owns composition rules, verified alpha exceptions and user-directed review overrides for head order, silhouette aim, sword Fly platforms, diagonal bow shots, the local Maajizangeki Fly offset inconsistency and Jizokuzan's tail. The [manifest](../art-source/references/nso/manifest.json) records mappings, source hashes and coverage. The user approved this pack as the style and raster/offset authoring reference for the main game on 2026-11-06; [Art](../docs/03-art/art-and-visual-production.md#approved-art-direction) owns the production density/PPU and original-art/demo plan. Review timing/geometry do not prove combat behavior or pass P01/P02/P03. Original Teamobi paint data, PC 2.1.9 parity and artwork redistribution rights remain unverified; research sources remain local.

## Questions resolved by project owners

Consult the owners for movement/air-cast permissions, action cancellation, target bounds/LoS, mob Return/Hybrid behavior, loot ownership and durable recovery. Reference behavior is evidence to inspect, not a default that closes an OPEN decision. Shader-based water, minimaps, extra archetypes and networking shortcuts require an actual project requirement before implementation.

## Using the reference material

The observations above summarize the existing source/asset investigation; they were not re-measured during team setup. Reference source/data are local, optional and excluded from Git. They are not dependencies of build, tests or onboarding. Third-party code is not approved for integration by this art decision. Artwork temporarily borrowed for the noncommercial graduation demo follows the approved [demo/provenance policy](../docs/00-development/tooling-and-assets.md#demo-art-policy); rights status and replacement work stay explicit. Noncommercial use does not itself establish permission for public redistribution.
