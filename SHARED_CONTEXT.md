# Ironhaven — shared project brain

**Read this first. Keep it current.** This is the common durable memory for the owner, Codex, Claude Code and future contributors. It records decisions, verified implementation, unresolved problems and handoffs. It is not an automatically synchronized chat transcript.

Last reconciled: **24 November 2026**, Europe/Copenhagen. Harbor expansion and Lua modding are on `main` via [PR #28](https://github.com/Guffy-dk/Ironhaven/pull/28). Final gameplay tuning was checked at `ad4e6cb`. The owner chose **0.21.1** and authorized its patcher release, using the unchanged three-part patcher format. The latest public release is [v0.21.3](https://github.com/Guffy-dk/Ironhaven/releases/tag/v0.21.3) from `4542f55`. See the November 24 entry for verification.

Repository: **[Guffy-dk/Ironhaven](https://github.com/Guffy-dk/Ironhaven)**. Owner: Guffy. Stealth is the owner's experienced factory-game playtester; his usability and balance reports are important player evidence. The owner generally communicates in Danish. The game's player-facing language is English.

## 1. Shared-memory contract

Both agents must follow this routine; neither agent needs access to the other's private chats.

1. Before work, read this file, `AGENTS.md` or `CLAUDE.md`, relevant code and the newest linked reports. Check the current date, branch, commit, `git status`, remote changes and ongoing work. Fetch/pull or otherwise reconcile safely; never overwrite someone else's local work.
2. Treat the owner's latest explicit instruction as authoritative. Record new decisions here with their origin and status. Distinguish **owner decision**, **implemented**, **verified**, **proposal**, **rejected**, **historical** and **blocked**. Do not silently promote a suggestion into an agreed feature.
3. Before overlapping changes, leave a dated work entry with branch, scope and status. An entry is coordination information, not a technical lock; verify the actual repository/PR state.
4. After meaningful work, update the relevant current-state sections and add a concise decision/work-log entry: author/tool, reason, files/branch, commit when known, tests actually run, results/limitations and next step. Link detailed reports instead of dumping raw logs here. Do not claim a test, screenshot, push or release that did not happen.
5. Include shared-memory updates in the same commit/PR as the associated change. Push to GitHub so other checkouts can see them. Local uncommitted edits are not automatically visible to another agent; a branch commit is not on `main` until merged. If blocked from pushing, state that explicitly.
6. When another agent resumes, reconcile the latest GitHub version, preserve other contributions and correct obsolete summaries. Do not replace this file with a shortened handoff that loses standing decisions. Keep superseded decisions identified rather than silently forgetting why they changed.
7. Never put credentials, tokens, private keys, personal account data, raw player saves or unrelated automation contents here. Reference secret variable names or authorized settings only. This document records project knowledge, not private reasoning traces.

### Claude → Codex handoffs

The owner approved an event trigger for [`claude-input`](claude-input) on `main`. Claude appends instructions with unique IDs beginning with `IH-`. Include the desired outcome, relevant context and acceptance checks. Codex uses this file and the repository's existing history to reconcile earlier decisions. The workflow checks [`codex-output`](codex-output) before calling Codex and records claims and results there. Proposed code is published to a review branch. A finished or interrupted claim consumes its ID, so submit a new ID if an instruction needs to be retried. The owner requested keyless authentication. This workflow uses a short-lived GitHub OIDC token and a ChatGPT workspace federation rule. See [handoff setup](docs/CODEX_HANDOFF.md) for the account-side requirement and exact claims. The existing release authority still applies.

Codex independently reviewed Claude’s difficulty candidate `8ccd033` as `IH-20261125-difficulty-review`. The branch passed 215/215 tests. The compatibility review and follow-up tests are recorded in [`codex-output`](codex-output).

### Standing owner rule: tests, log, push (25 Nov 2026)

Every change needs automated tests covering it, an entry in this log (decisions, implementation, test evidence, open issues), and a push to GitHub. This applies to visual and presentation work too. Test what the player sees (render objects, DOM, animation state), not just simulation numbers. A change is not done until all three are in place.

### Precedence and contradictory historical notes

Newest owner instructions take precedence over this document; this document records the current reconciliation; code establishes what is implemented, not necessarily what the owner wants. Older handoffs are historical references. In particular, `docs/PROJECT_HANDOFF.md` describes browser releases, old version rules, evacuation and transfer relays that are no longer the current direction. Do not implement those merely because they appear there. Some older art/playtest notes describe Roman UI levels; current UI levels use ordinary numbers.

## 2. Current stop conditions and release authority

- **Implementation pause expired:** the requested deadline was **23 November 2026, 19:45 Europe/Copenhagen (18:45 UTC)**. The clock was checked at 18:46 UTC before work resumed. A later owner pause would still override this authorization.
- **No patcher release without an explicit release request.** Earlier broad release permission was superseded in the current balance-agent mandate. The owner authorized the 0.21.1 release specifically. Subsequent public tags, published releases, latest promotion and public patcher-manifest changes still require an explicit owner request. Updating documentation in GitHub is authorized and is not a game release.
- **Version policy.** The owner chose public 0.21.1, superseding the earlier 0.20 ceiling, and kept the existing patcher. Public versions and npm versions have three components. Internal iteration IDs may be recorded separately in reports and artifacts. Follow the latest owner instruction for subsequent version changes.
- Outside the pause, the owner has authorized autonomous routine improvements to storage, resource flow, light slow, movement, scaling, upgrades, progression and map size; previous numeric choices are not permanently locked. Validate changes and preserve compatibility. Do not repeatedly request permission for choices already authorized.
- Paid external generation is separate: do not spend on provider jobs without an authorized invocation and budget. Never ask for a secret in chat.

## 3. Product identity and accepted direction

**Ironhaven is factory building with enemies, not tower defence.** Build the factory, automate physical production/logistics, expand the colony and develop technology. Enemies put pressure on the industry and its expansion. Defense consumes and protects industrial capacity; it must not become the entire progression loop.

The five named inspirations are **Factorio, Desynced, They Are Billions, Conan Unconquered and Colony Survival**. Use them to understand the audience and research relevant player feedback. Borrow suitable ideas, not an unrelated collection of mechanics or third-party assets. Keep Ironhaven's coastal island, industrial colony and lighthouse identity.

Accepted priorities:

- Clear production chains, usable physical logistics and meaningful automation.
- Meaningful choices, new uses for advanced materials, expansion and later-game goals; avoid maxing everything early and simply waiting.
- Several viable industrial/defense strategies. One fully upgraded turret must not trivialize the game or one-shot every late enemy.
- A normal **25-swarm campaign** on all difficulties, with a victory screen and an **explicit optional Continue endlessly** choice. Only after that choice does the same colony continue without a fixed final swarm. Preserve victory/rewards and existing worlds. An earlier local candidate called `0.20.2.1` removed the victory stop; that behavior was rejected and is not the accepted baseline.
- Long-term content matters more than a fixed number of hours. The older wish for 20+ hour sessions is **not a mandatory survival/playtime target** under the latest recorded mandate. Long horizons can still be stress tests.
- **Windows x64 and Linux x64 for players (owner, 25 Nov 2026).** No macOS and no browser release. No separate Node/server installation required for normal players. Steam is future distribution.
- **No browser at all (owner, 28 Nov 2026, supersedes "Playwright/Chromium tests remain internal tooling").** The game must not work in, be built for, be tested in or be available in a browser. The owner is tired of work repeatedly being built and tested in a browser and sees the browser-based foundation as the source of many limits on artwork. Do not add new browser tests, Playwright/Chromium captures, standalone-HTML builds or browser-served pages. New visual and gameplay work goes into the native Godot project (`godot/`). **Owner follow-up (28 Nov 2026): leave the existing browser-related code and tooling as it is for now, but build nothing further on it.** Do not delete Playwright, render scripts, HTML packaging or the Three.js game yet; do not extend them either.
- Future Steam release, Steam Cloud preferences/saves and Steam-friend co-op are desired, **not implemented integrations**.

Rejected or superseded:

- XP, permanent benefits, unlock points or metaprogression between maps: explicitly proposed and then rejected. Do not revive it as an accepted feature.
- Tower-defense-led progression or defense-only feature expansion.
- Old transfer relays and confusing Machine/Forward/Return programming terminology as the player-facing solution.
- Automatic endless continuation that skips the victory choice.
- Browser distribution, obsolete evacuation/launchpad direction, old 0.2–0.5 version policy.
- Pixel/minimalist art and presenting polished concept illustrations as actual game graphics.

## 4. Visual direction and unresolved quality gap

The owner repeatedly reports that the game does not match the quality of its concepts and that the current appearance is not attractive enough for a paid game. **This remains unresolved.** More detail, labels, colored roofs or passing tests do not establish that it is fixed.

Target: detailed believable coastal industry, brick/steel architecture, distinct functional machinery, wet ground, conifers, mist, restrained warm light and detailed anatomical coastal enemies. The lighthouse must belong to the island/coast setting. Current new worlds put it centrally on a large island, with enemies arriving from the water around the island.

References and sources:

- [Art direction](docs/design/ART_DIRECTION.md).
- [Approved industrial concept](docs/design/approved-industrial-direction.png): generated reference, **not a gameplay screenshot**.
- [Creature reference](docs/design/coastal-creatures.png): Shore Runner, Drowned, Shell Guard, Fog Spitter, Abyss Walker; also a concept sheet.
- [Ironhaven art-direction skill](.agents/skills/ironhaven-art-direction/SKILL.md): apply to visual work.
- Editable Blender sources: `docs/design/coastal-creatures.blend`, `coastal-workshops.blend`; authoring scripts in `scripts/blender/`.
- Runtime mesh bundles: `public/art/coastal-meshes.json` and `coastal-buildings.json`. Provenance/licenses in [third-party asset notes](docs/design/THIRD_PARTY_ASSETS.txt) and `third-party-assets.json`.

Important visual requirements:

- Building types must be identifiable by silhouette, equipment layout, material and restrained accents, at ordinary playing zoom. Drills, smelters and different factories must be distinguishable.
- Building levels use **ordinary Arabic UI numbers**. Roman numerals are acceptable only if physically integrated into a building texture/sign. Upgrades also benefit from structural changes, not just recolored roofs.
- Terrain and structures currently blend together because textures/material values are too similar. The owner anticipates a larger texture redesign later. Quieter ground, material scale and value separation should support it; outlines are an optional experiment, not an instruction to outline everything.
- Conveyor direction must be readable during placement and after construction. The owner requested the **v0.16-style arrows** after both overly large white arrows and tiny arrows proved unsatisfactory. Preserve visible tier differences and cargo readability.
- Ore visibility means the **usable mining footprint/grid**, not simply adding ore-name labels. Make valid miner placement boundaries clear.
- Modern rounded UI, grouped Escape-menu pages, clean layout and practical settings. Avoid a retro presentation.
- Compare a coherent actual ingame sample before extending an art pass to everything. Check normal/overview zoom, lighting and dense production/defense scenes. Do not claim 1:1 reference parity without evidence.

Blender MCP was connected in the owner's local client in an earlier discussion; that does not establish access from a cloud task. A local Blender executable has been available here. Discover actual capabilities in each environment. Game Asset Production/Vendoring/Visual Debugging skills may be available in some agent hosts; do not assume their CLI or providers are installed.

## 5. Implemented game and architecture snapshot

These facts describe the inspected baseline, not immutable balance requirements. Reinspect code after another agent changes it.

| Area | Current baseline |
| --- | --- |
| Runtime | JavaScript ES modules, Three.js `0.180.0`, Node.js >=22 for development; Electron `45.3.3` Windows packaging |
| Simulation | `public/shared/sim.js`: deterministic authoritative commands and 0.05-second steps; same rules for solo, host and automated tests |
| Players | Up to four: one host plus three guests; current networking is direct WebRTC/LAN, not Steam networking |
| World | 257×257 coastal island, lighthouse core, landings from eight directions; forests constrain enemy paths |
| Difficulties | Relaxed, Standard, Veteran |
| Campaign | 25 swarms, victory stop, normal host `continueAfterVictory` command for voluntary endless |
| Resources | Original eight stored resources plus iron concentrate and precision bearings in the internal candidate; ore/copper ore also exist in transport |
| Production | Existing industry plus optional ore pressing/coal fining, precision bearing machining and marine power in the internal candidate |
| Logistics | Physical belts, buffers, warehouse local outputs and programmable Dispatch hub |
| Defense | Sentry, gun, mortar, pulse, walls, repairs and harbor lamps |
| Levels | 30 turret levels; belts have 20 upgrades / 21 total levels; other ordinary buildings generally ten upgrades; lamps fixed level |
| Save schema | 11, with supported legacy migration; candidate adds a content signature to bind saves to built-in content/mod files |

Production baseline: one plate per ore; drill/smelter upgrades add 25% of base speed, other ordinary production adds 10%. Steel uses three plates; circuits two copper and one plate; components two steel, two circuits and one gear. Late turret upgrades use components and progression gates. Do not assume components should remain primarily a weapon resource; more industrial uses are a current content idea.

Storage is important and easy to break:

- Warehouse deliveries immediately become globally available for construction, repair, upgrades, ammunition and fuel; no delivery to the lighthouse is required.
- `state.resources` is the shared total. `warehouse.stock` is the physical subset belonging to that warehouse, **not additional goods**.
- Physical machine exports use only that warehouse's own stock. Global affordability must not teleport physical cargo between warehouses.
- Shared capacity spans all items: lighthouse 500 +30 per upgrade; warehouse receiving capacity 200 +30 per upgrade. Do not show each resource as if it owns the whole shared capacity.
- Construction/fuel/ammo spending routes through `spendResource`; migrations must neither duplicate nor delete stock. Existing over-cap saves keep goods and wait for space before new receipts.
- Detailed invariants/tests: [Shared storage](docs/SHARED_STORAGE.md).

Dispatch hub: player-facing ports are numbered **1 input, 2 ahead, 3 left, 4 right**, relative to rotation. Quotas, filtering and blocked-output behavior exist. Internal legacy role identifiers may remain in code; that is not a reason to reintroduce confusing player-facing directional words. The owner found the hub useful when clearly explained; do not remove it just because the earlier relay was rejected.

Harbor lamps currently cost 12 wood /35 plates /3 gears, use 3 power, have 75 HP and a six-tile radius, and can be attacked by enemies. Illuminated Shore Runners currently have a bounded 15% slowdown response; other species have their own exposure/targeting interactions; the owner wanted an effect without enemies scattering and forcing walls on every flank from wave one. These numbers can be reconsidered with evidence after the pause.

Additional player requests to preserve when auditing controls: Q should dismantle selected buildings or a box-selected group, rather than clear selection; trees must block enemies; production and transport warnings must explain bottlenecks. Verify current implementation before declaring these requests fully resolved.

### Code map

| Path | Responsibility |
| --- | --- |
| `public/shared/sim.js` | Rules, commands, resources, production, storage, enemies, upgrades, migration |
| `public/shared/coast.js`, `woodland.js` | Island geometry, land placement, trees and routing |
| `public/shared/hostiles.js`, `lighthouse.js`, `lamps.js` | Enemy kinds, beam/exposure and light fields |
| `public/shared/saves.js`, `tutorial.js`, `releases.js` | Save validation, tutorial and in-game release history |
| `public/app.js` | Solo/host orchestration, controls, toolbar, inspector, saves and UI |
| `public/network.js` | Current co-op session transport |
| `public/render.js`, `coastal-hostiles.js`, `coastal-buildings.js` | Three.js scene, authored creatures/workshops |
| `public/structure-instances.js`, `motion.js` | Rendering instances and presentation motion |
| `public/conveyor-surface.js`, `mineral-markers.js`, `building-levels.js` | Belt, mineral footprint and level presentation |
| `public/shared/building-identity.js`, `industrial-paint.js` | Building type identity and paint/material treatment |
| `public/preferences.js`, `colony-menu.js`, `windows.js`, `style.css` | Portable settings, grouped menu, layout and styling |
| `desktop/game.cjs` | Sandboxed Windows Electron host, custom scheme/CSP, smoke capture |
| `desktop/patcher/` | C# patcher, update integrity and installation tests |
| `server.mjs` | Optional development/test server; not the player's normal product |
| `scripts/build.mjs`, `package-html.mjs` | Embedded Electron resource; validate exact inline JavaScript |
| `scripts/build-windows.ps1` | Windows runtime, package, patcher, native smoke and screenshots |

Do not disable Electron sandbox/context isolation to make a feature convenient. The standalone HTML is an embedded Windows resource, not a promised browser product. Preserve callback-based replacements in HTML packaging; replacement-string `$` expansion previously corrupted generated bundles.

## 6. Settings, Steam and multiplayer future

The owner plans to distribute Ironhaven on Steam and asked whether it needs an engine rewrite. The current Electron and Three.js Windows package can use a Windows Steam launch option targeting `Ironhaven.exe`. SteamPipe can install and update the game files in a Windows depot. A Steam depot, app configuration and distribution test are still pending. [Valve's SteamPipe and launch option guide](https://partner.steamgames.com/doc/sdk/uploading).

Implemented settings: pan and zoom speed (25–250%), master volume/mute and test sound, Standard/Performance graphics, interface labels/levels/types, panel/layout options and remembered training/confirmation preferences. Only expose controls that work. Sounds are currently synthesized; separate music/ambience buses are not established content.

Portable preferences use a versioned schema and storage adapter. Keep device-specific graphics/display/window layout separate from account-portable controls/audio/interface preferences. Future Steam Cloud should sync dedicated account-scoped settings/save files with migration, backups and conflict handling; **not the entire Chromium profile**. Cloud preferences must not overwrite the host world.

Steam identity, lobbies and Steam relay are future platform work. Since 25 Nov 2026 co-op uses WebRTC with public STUN (Google, Cloudflare) and the existing copy-and-paste invitation codes. Friends connect over the internet without port forwarding; game traffic is direct between players. No TURN relay is shipped, so very strict NATs (some mobile, company or CGNAT networks) can still fail until Steam networking or a hosted relay exists. Preserve host authority, command ownership, version negotiation and local guest settings. Validate internet co-op across separate accounts and networks. [Valve's Cloud guide](https://partner.steamgames.com/doc/features/cloud) · [Valve's multiplayer guide](https://partner.steamgames.com/doc/features/multiplayer).

Follow-up settings include rebinding, edge/middle-button camera movement, audio buses when available, display modes/render scale/FPS cap/VSync, individual graphical effects, UI scale/accessibility and autosave options. See [Settings and Steam](docs/SETTINGS_AND_STEAM.md).

## 7. Playtesting, performance and balance evidence

The owner requested about **35 genuinely different automated playthroughs per scheduled iteration**, running independent simulations in parallel rather than serially, with strategies/seeds/difficulties varied. Never inject resources, HP, levels or kills and call that normal play. Synthetic stress/render fixtures are useful but must be labeled separately.

**Main already has the expanded driver.** Do not rely on older chat statements saying it only has 15 cases. Existing policies: `industry`, `single`, `pulse`, `no_artillery`, `early_defense`, `mortars`, `logistics`; the candidate adds an explicit `refining` policy. Default matrix remains 35 scenarios, including three endurance scenarios. Special matrices compare combat load shedding and generation reserve. Default workers=2, supported range 1–8; adjust to actual resources. Policies still share much scripted layout, so results are not representative of every human strategy.

Tests record seed, strategy, horizon, difficulty, milestones, resources, losses, repairs, upgrades and power/ammunition-related telemetry. Resume reports only with matching scenario **and verified matching source**; metadata matching alone does not establish code identity. Save raw results and detailed reports in the established locations. Treat bot recovery logic as a possible confounder.

Latest difficulty change: [25 Nov difficulty pass](docs/playtests/balance-2026-11-25-difficulty.md) (supersedes the unchanged values below). Most recent checked report before that: [20 Nov 12:27](docs/playtests/balance-2026-11-20-122727.md), source `0242bf6`, driver `d096d45`, committed summary `2b9d151`:

- 46 completed automated runs: 35 scenarios plus 11 reserve retests; two workers.
- 26 ordinary campaigns: 4 victories, 21 defeats, 1 horizon limit.
- Nine endurance runs allowed up to 72,000 simulated seconds; longest actual run **7,049 seconds**, reaching swarm 34. A 20-hour limit is not a completed 20-hour test.
- Reserve vs control: 3 better, 1 worse, 7 ties; holdout groups: 0 better, 0 worse, 3 ties. No basis for proclaiming universal improvement.
- Gameplay values were retained. Next isolated test: fuel reserve during recovery, holding layout/generator count fixed. Earlier reserve trials changed multiple factors.
- Read [balance agent log](docs/playtests/balance-agent-log.md), [06:27 report](docs/playtests/balance-2026-11-20-062727.md), [09:27 report](docs/playtests/balance-2026-11-20-092727.md) and raw linked JSON before balancing.

Earlier [0.19 results](docs/playtests/0.19.md) describe 15 runs, single-gun defeat at swarm 7, and strategy/difficulty differences. They are historical context, not current comprehensive results. [0.20 visual checks](docs/playtests/0.20.md) record 192 passing tests at that time; no full game suite was rerun for this documentation-only handoff.

Performance invariants and known traps:

- The owner reported large black rectangles when enemies spawn at wide zoom or very high counts, and multi-second freezes when placing lamps. Regressions must be checked in the renderer; a past fix does not establish that every hardware case is resolved.
- Floating-point framebuffer tests cover non-finite output under varied zoom/counts. Lamps use prewarmed shaders/light slots; workshop instancing also needs warmup.
- Local `gl.finish()` did not reliably drain deferred raster work. Completed-frame timing uses a one-pixel `readPixels` readback after drawing. CPU-submission time is **not GPU FPS**.
- [0.19 measurements](docs/playtests/0.19.md): geometry buffers 18.75→11.10 MB, large-fixture draw calls 12,219→1,124, median CPU tick 4.743→1.882 ms with equal full-state hash. Completed software-renderer frames were still seconds, not playable-hardware FPS promises.
- Preserve mesh positions/UV/topology and editable sources; normalized attribute packing, static workshop chunk instancing and distant shadow reuse improve cost. WeakMap simulation/spatial caches must remain transient, deterministic and invalidated by edits/loading.

### 2026-12-03 16:25 CET — Claude Code — machine snaps onto a neighbour's outlet; release assessment

- Owner: "Gør spillet klar til release :)", then asked whether gamers would enjoy it and whether it could go to Steam Early Access now. Read as an assessment request; it is **not** permission to publish (gate unchanged).
- **Found by hand play, fixed (implemented, verified by hand):** in a new Standard game a smelter dropped beside an iron drill stood two tiles off the drill's outlet arrow; the ghost said "fits", the drill said "Output blocked" and the smelter waited for ore. A machine aimed up to two tiles short of a neighbour's outlet now snaps onto it (`BuildTools.OutletSnap`, used by `SimFit`), and the ghost says "Fed straight from the iron drill". Checked on the PC: drill, snapped smelter, belt round a sentry into the lighthouse, +67 plates/min.
- **Tests:** quick SimChecks 0 FAIL (new check: a smelter dropped short of a drill's outlet snaps against it), node 55/0, --uitest 52/0.
- **Assessment given to the owner (opinion, not a decision):** playable for factory-game fans as an internal/closed beta; not yet ready for a paid Steam Early Access launch (stand-in models for several buildings, no people have played the full campaign, no Steam integration/store page, key rebinding missing, hostiles walk through trees).

### 2026-12-03 13:40 CET — Claude Code — steel stall fixed, recovery from empty storage (implemented, verified)

Owner (3 Dec 2026): "Yes, fix steel stall. You should always be able to recover from resource-situations in the game. Test everything and hurry to make it releaseable state."

- **Recovery from empty storage (implemented, verified by sim check and by hand):** while wood or plates are below `ColonySim.SalvageFloor` (45), the lighthouse keepers salvage one wood and one plate every 2 s. 45 is enough for a sawmill, an iron drill and a smelter, which ended the deadlock where an empty store and a wrecked iron line could only be escaped by dismantling. Wood generators leave those last 45 wood alone, so salvage is not free power. The diagnosis says "Only N wood in storage: generators leave the last 45 for rebuilding". Clicking the lighthouse explains the salvage (checked in game with a copied save at 5 wood and 3 plates; the copy is out of the save folder again). New sim check: an empty colony with only the lighthouse rebuilds a sawmill, a drill and a smelter in turn.
- **Prices above capacity (implemented):** a price larger than storage can hold now says "Needs N …, more than storage holds (C): build a warehouse" instead of a "Need X more" that can never be met.
- **Bot steel stall (fixed, verified):** the scripted player now keeps what the next Beacon stage needs before calm-time spending: turret, line and office upgrades, and mortars (`Playthrough.SparesBeacon`). Before, Normal reached stage 4 at 91 min and waited hours for 640 steel. Full run, Beacon stage 5 reached at about 94 min:
  - Easy 1.6 h
  - Normal 1.6 h (was 9.2 h)
  - Hard 1.6 h
  - Bot pacing is not human pacing; the 6–10 h human target is unaffected by this measurement.
- **Test fix:** the plan run watched belts once per simulated second, so a component on a one-tile belt (0.2 s) was missed depending on timing. It now looks every tick.
- **Tests:**
  - full SimChecks: 0 FAIL
  - quick SimChecks: 0 FAIL
  - node: 55/0
  - --uitest: 52/0

### 2026-12-03 02:30 CET — Claude Code — research from storage, Factorio-style belts, square lighthouse (implemented, verified)

Owner requests (3 Dec 2026): "items skal ikke køre ind i research office ... en menu ... globale resources"; "Implementer factorio logic på båndene"; "tårnets bund er skævt ... Fix det".

- **Research is paid from storage (implemented, verified by tests):** a Research office takes its inputs straight from storage while storage holds more than `ColonySim.ResearchReserve` (50); it no longer accepts belt items and needs no back against storage. It can stand anywhere. Clicking an office opens the research menu; each research button shows its total cost ("Costs …"). Texts updated in the objectives, help, research panel and diagnosis.
- **Factorio-style belts (implemented, verified by sim checks and by hand):**
  - A plain belt with nothing feeding its back and exactly one belt feeding one side becomes a curve (`Building.CurveFrom`, recomputed on build/remove/rotate/move/load). Cargo follows a quarter circle, and the curve is drawn as two half belts with the frame closed round the outer corner.
  - A belt or machine output arriving on a belt's side side-loads into the middle of the tile (pos .5) when there is a gap.
  - The planner lets a belt end on any side of a machine except its outlet.
  - Machines pull from belts along their whole back side.
  - Still one lane per belt: two lanes were not built (a large rework of cargo, rendering, saves and the bot planner).
- **Paused research texts (implemented, verified by hand):** after a load while paused, the research header said "the offices are waiting for components and steel" and the office said "Waiting for components … more than 50 (now 575)". It now says "paused" (or "measuring the pace"), and the office only reports waiting when storage really is at or under 50.
- **Lighthouse square to the grid (implemented, verified by hand):** the model was placed at a 20° yaw from the first slice, so its square stone base sat askew among the buildings. It is now at 0°.
- **Tests:**
  - node 55/0.
  - --uitest 52/0.
  - Quick SimChecks: 0 failed (new: curve, ride round a curve, straighten when fed from behind, side-load into the middle).
  - Full run, all ok: Easy 1.6 h; Normal 9.2 h (was 4.0 h); Hard 3.2 h.
- **Balance finding (observed, not fixed):** on Normal the bot reaches Beacon stage 4 at about 91 min, then waits hours for steel; storage hovers at 20–450 while stage 5 needs about 640. A Normal run with the old belt rules (temporary flag, not committed) followed the same path minute by minute and also stalled; it finished at 4.5 h. So the stall comes from the bot's steel economy before stage 5, not from the belt change. Next: look at what spends steel after research is done, or lower the stage 5 steel cost.

### 2026-12-03 01:50 CET — Claude Code — release-readiness hand play, batch 3 (implemented, verified)

- **Clicks on HUD panels (implemented, verified by hand):** research buttons, build cards and the swarm and ammunition banners only reacted on their border, because the text container inside took the click (research "needed several clicks"). Everything inside such a panel now lets the click through (`Hud.PassClicks`). A research queues and a card's text picks the card on the first click.
- **Research panel:** the status and rate lines wrap instead of running past the panel.
- **Mid-game snapshot for hand testing (tooling):** `IRONHAVEN_SNAPSHOT=<path> IRONHAVEN_HOURS=<h> dotnet run` in godot/tests saves the scripted player's Normal game after h hours; copied into the save folder it loads in the game. Used for 1.2 h (swarm 11, 513 buildings, 12 researches): load, research screen, swarm 12 (Siege, 46 hostiles, elites) fought at the bot's barricades at 54–90 fps.
- **Verified:** node 55/0, --uitest 52/0, quick SimChecks 134 ok / 0 failed.
- **Observed, not changed (balance information):** at swarm 12 the bot's eastern line broke and Abyss Walkers razed the copper warehouses and three new gun turrets; the bot still wins the full campaign in the test run.

### 2026-12-03 01:40 CET — Claude Code — release-readiness hand play, batch 2 (implemented, verified)

- Owner (2 Dec, late): "Markering af bygninger er helt skævt" and then "Fix alle små irriterende issues som spillere vil opgave. Gennemspil uden tutorial på min pc. Du har min accept til at lave alt uden at spørge mig. Gør spillet klar til release, så ALLE bugs skal fixes!" Read as: fix everything found by hand play, without asking. It is **not** permission to publish a release or the patcher; that gate is unchanged.
- **Selection and placement (implemented, verified by hand):** clicks pick the building whose model the ray hits (ray against each footprint box up to the model's real height; `Selection.PickAt`), and the ground under the cursor comes from the real terrain height (`GameCamera.TerrainAt`), so a turret's top or a drill on a slope is picked where it is drawn. Hover over a model hides the ore readout.
- **Snapping (implemented, verified by hand):** a storage-drawing machine slides up to one tile onto a spot with its back on the lighthouse or a warehouse and, until the player presses R, turns itself to face away from it. Any other building dropped onto a neighbour slides beside it within three tiles, preferring the side where the neighbour feeds it (a smelter dropped on a drill lands on the drill's outlet: "Fed straight from the iron drill"). The click builds where the ghost shows.
- **Belts (implemented, verified by hand):** a drag pressed on a machine's model, or begun up to two tiles off its output arrow, starts on the outlet; the release builds the route the preview showed (the hover tile); routes try the other corner or turn the last tile into an adjacent taker; summaries say "1 belt", not "1 belts". Plates were invisible on belts (a dark textured plate on black rubber): plates are now bright rolled steel, gears and steel lighter, circuits a clearer green.
- **Trees (implemented, verified by hand and SimChecks):** building over trees fells them (+2 wood each, the ghost shows red discs and "Fells N trees"); felled tiles are saved; saplings count for sawmills. A saved sawmill no longer vanishes on load (Load builds in restore mode before the trees are known).
- **Machines (implemented):** a storage-fed machine rests when its stored product is at half the capacity or more ("Resting: storage holds plenty of gears"); blocked placement names the building in the way; notices fade in real time (a paused game kept "Game loaded" up).
- **Saves (implemented, verified by hand):** the camera position and zoom are saved and restored; a loaded game opens paused ("Space resumes"). Save stays version 4 (new fields default).
- **Sea (implemented, verified by hand):** square blocks on the far sea came from a sin() hash losing precision on the GPU; replaced by a sin-free hash, depth read at level 0, ripples fade with distance. Probably the owner's old "black rectangles" at wide zoom.
- **Hover and tests (implemented, verified by hand):** the ghost, ore readout and belt route follow the ground under a still mouse while the camera pans. The --uitest now saves in user://uitest-saves (its save had become the player's newest and Continue opened it; the stray test save was moved out of the owner's save folder).
- **HUD:** the storage cell is labelled "STORAGE · FULLEST ITEM" (capacity is per item; "ALL ITEMS" read as a shared total).
- **Verified:** full SimChecks 413/0 (Easy 1.6 h, Normal 4.0 h, Hard 3.8 h, all won); quick SimChecks 134 ok, 0 failed (incl. new belt-start, felling, sawmill-on-load checks); node godot-* 55/0; --uitest 52/0. Hand play on the owner's PC, tutorial off: sawmill over trees, save/load with felled trees and camera, drill → smelter snap, belt from the smelter roof to the lighthouse, plates visible, assembler auto-turn, warehouse slide, first swarm held with two gun turrets.
- **Open:** keep playing past swarm 1 (power, research, copper, steel). The 200-plate reserve keeps a new assembler idle early (it says so). Machines-only model stand-ins as before.

### 2026-12-02 19:50 CET — Claude Code — beta-test fixes from hand play (implemented, verified)

- Owner: "det føles bare elendigt at spille, som om ease of use er helt i bund ish" — ease of use now comes before new content.
- Found in my own hand play and fixed: the Relaxed tutorial's smelter ring now sits in line with the drill's outlet (the belt used to miss the one-tile input); a machine whose front belt is full now says "the belt at its front is full. Follow it: its last tile must point into a machine, a warehouse or the lighthouse" instead of blaming the machine; with nothing selected, R turns and Q removes the belt under the mouse (a wrong belt could not be fixed before); the gate is clickable again (it has a belt role and was skipped).
- Verified: node 55/0, --uitest 52/0, SimChecks content run 0 failures. Help text (F1) and BETA_TESTERS controls mention belt R/Q.
- Open (proposal, not done): whole-side machine ports, L-routes that orient their last leg into the target, drag-over rerouting, building selection precision (owner: "Markering af bygninger er helt skævt"), wood cap.

### 2026-12-02 19:05 CET — Claude Code — content wave 1 and Phase B for game testing (implemented, verified)

Owner: "Tilføj allerede godkendte ting til spillet og gør spillet klar til gametesting inden release." Approved content only (docs/plans/CONTENT_IDEAS.md wave 1 order, BETA_PLAN B2/B5/B7/B8). No release, no patcher.

- **Implemented, content wave 1 (ColonySim):** new role `Trap`; kinds sorter and overflow gate (Splitter; the sorter learns its first item, F / Sort button cycles it), gate (a belt tile hostiles must break, 900 HP), searchlight (Lamp, a 12° cone reaching 22+ tiles that turns to the nearest hostile; needs power), spike pit and tar trap (walked over, charges by level, spent traps vanish), charcoal kiln (wood 3 → charcoal; wood generators burn charcoal first, 3.75× as long), ore crusher (ore → crushed ore; smelter 2 crushed → 3 plates), rivet press (plate → 3 rivets), shell works (steel + 2 charcoal → 2 shells; a mortar loads a shell = 10 shots before gears), accumulator (charges from spare power, carries the load). Eight researches (tier I: sorting, field works, charcoal, rivets, crushing, searchlights; tier II: shells, accumulators). Swarm types Mixed/Raid/Siege/Flood/Night/Boss announced ahead; elites from threat 6 (armoured, swift, regenerating, splitting); Boss walker; **Fog Spitter** (spits at turrets from 8 tiles; unlit it is seen only within 5, but each spit reveals it for 2 s). Save version stays 4 (new fields default).
- **Fix found by the campaign run:** before the reveal rule two unlit spitters stood out of every gun's sight for 11 hours on Easy (the swarm never ended). The bot's expansion lines also took the planned workshop row (z = 24); lines now start at z = 30. Shell stock for the bot capped at 120 (shells eat steel the Beacon needs).
- **Implemented, Phase B:** B2 settings in four pages (Display: window, VSync, graphics, UI scale 85–130 %, frame counter; Audio; Controls: camera and zoom speed, edge scrolling, key list; Gameplay: autosave 3/5/10/off, tutorial, pause when the window loses focus), one panel for title and Esc menu, saved in settings.cfg. B5 field training: rings on the ground (and the camera) for the first drill and smelter as for sawmill/assembler/guns; with the tutorial on Relaxed the first swarm waits until a drill and a smelter stand ("WAITS FOR A DRILL AND A SMELTER"). B7: swarm panel line "Coming:/Ashore:" by species (`SwarmPreview` matches `Spawn`), accumulator charge % after the power figures, lighthouse beam wedge on the minimap. B8: research screen scrolls (nine tier-I entries ran under the build bar); top bar fits narrow windows (below 1850 px the brand text goes, below 1700 px the small names, kept as tooltips; at 1600 px storage fell off the edge); elite/boss glow is now a fresnel rim (the flat overlay made the Boss a red mannequin); searchlight brighter and tilted so its cone shows; --capture adds a content-wave-1 frame.
- **Verified:** SimChecks 407/0 (all campaigns). Bot from a new game: Easy 1.6 h (swarm 10), Normal 4.1 h (swarm 38), Hard 4.4 h (swarm 49), all won, plan 128/128, lighthouse untouched. Node godot-* 55/0, --uitest 52/0 (settings pages, UI scale, camera speed, edge scrolling, autosave, Esc back to menu). Benchmark 1600×900 RTX 5070: 89 fps calm, 87 fps with 40 hostiles. By hand (computer use): title Settings pages and UI scale; Relaxed with tutorial: sawmill ring, camera to the drill ring, smelter ring, the first swarm's clock held until both stood, then ran; Fabrication tab locked cards; research screen; "Coming: 10 Shore Runners" / "Ashore: …"; minimap beam. Captures reviewed (day and dusk content frame).
- **Not verified / open:** pacing spread (Easy 1.6 h vs Standard 4.1 h for the bot; a pause of shell works for Beacon steel made Normal slower, 4.4 h, and was reverted); steel is the late-game limit. New buildings and the spitter use stand-in models (art gate). Key rebinding not done (listed as a known issue). Pause-on-focus-loss was not exercised by hand. No person has played the new content.
- **Docs:** docs/BETA_TESTERS.md (what is new, J and F keys, settings, known issues), BETA_PLAN work log.

### 2026-12-02 18:11 CET — Claude Code — research, stage 2: the Great Beacon, Endless start, swarm rhythm, threat (implemented, verified)

Owner-approved design docs/plans/RESEARCH_AND_LONG_GAME.md §4 (D1, D5, D6). Continued without asking per the owner's standing rule.

- **Implemented (ColonySim):** new role `Project` and kind `beacon` "Great Beacon" (5×5, 9000 HP, 400 plates / 200 steel / 120 circuits / 60 components), unlocked by the research "The Great Beacon" (tier III, 300 points, needs Era III and Pulse weapons). Stage n→n+1 costs 300n plates, 160n steel, 100n circuits, 50n components; raising stage 5 sets Won and Victory (not in Endless). The fixed 25-swarm victory is gone: swarms keep coming until the Beacon is lit. Swarms target the Beacon before the lighthouse. Intervals: Standard 300 s, Relaxed 420 s, Veteran 240 s (prep unchanged). **Threat** = 1 + minutes played / 25 + research threat (each era +2, each other tier II/III research +0.5); a swarm's size, health, damage, mix and speed use floor(threat) where they used the swarm number. `StartNew(level, endless)`. Save version 4; a pre-4 save that had won the 25 swarms loads as Endless with its victory kept.
- **Implemented (game):** New game page has a Mode button (Campaign / Endless). The swarm panel reads "SWARM n · THREAT x [· ENDLESS] · SIDE". Victory banner "THE GREAT BEACON IS LIT"; end summaries give the threat and h:mm:ss. The Beacon card sits in Power (locked "RESEARCH THE GREAT BEACON"); its inspector names the stage. The last first-steps goal is "Light the Great Beacon". Save slots no longer show "/25". Help, title subtitle, tutorial and BETA_TESTERS updated. **The Beacon borrows the component factory's model (stand-in)**; its own model needs the art hero-test gate.
- **Bot (Playthrough):** up to four research offices (only where an office's back touches storage), office upgrades in the calm after Era II, `RaiseBeacon` (build, repair, raise stages in the calm, more storage when a stage costs more than storage holds), overstock cap lifted to the next stage's needs once the Beacon is researched (without that, steel stalled at 600 and the Beacon never passed stage 4), guards by threat instead of swarm number, half-hourly status lines. `IRONHAVEN_CAMPAIGN=Normal` env var runs the campaign for one level only.
- **Verified:** SimChecks 344/0. Bot from a new game: Easy 2.5 h (swarm 17, threat 14.1), Normal 2.5 h (swarm 23, threat 13.9), Hard 2.7 h (swarm 29, threat 14.4), all won, lighthouse untouched; all eleven researches done at about 103–114 min. With 15 min per threat level (first try) threat reached 36–56 and the bot lost on Normal/Hard, hence 25. Node godot-* 55/0 (one assertion updated: every kind but the Beacon reaches max). --uitest 41/0. Hand check by computer use: New game Mode toggle (Campaign ↔ Endless), Endless Standard start shows "SWARM 1 · THREAT 1 · ENDLESS · NORTH", Power tab Beacon card locked, T screen lists The Great Beacon in tier III.
- **Not verified / open:** pacing for a person (target 6–10 h on Standard) is unknown; the bot knows the whole plan, so a person is probably 2–3× slower, but only a real playthrough can tell. Beacon stage costs and threat rate are the knobs. Nobody has played a long game by hand yet.
- **Housekeeping:** commit 16e7ebd accidentally included about 82 MB of local-only files (docs/design/hero/runner-showcase.avi, docs/design/models/2026-11-30/, turrets-2026-11-30/); e34a8a8 untracked them again (they stay local). They remain in git history; rewriting history (force push) was not done and would need the owner's word.
- **Next (approved):** the content wave with its research nodes (Sorter, Overflow gate, Searchlight, traps, Gate, Charcoal kiln, Ore crusher, Rivets, Shells, Accumulator, swarm types and elites, Fog Spitter), then remaining Phase B items (B2, B5, B7, B8).

### 2026-12-02 18:30 CET — Claude Code — research, stage 1: office, tree, eras, T screen (implemented, verified)

Owner: "Godkend alle" (D1–D6) plus eras as dearer research; then "Ja, kør på" and "Undgå at bede om tilladelse til at køre videre med allerede godkendte opgaver" (do not ask before continuing approved work).

- **Implemented (ColonySim):** `Techs` (10 researches for the existing buildings: Steelmaking, Electrics, Belt bridges; Coal power, Storage +50 %, Artillery, Components, Era II (200); Pulse weapons, Era III (400)), `Research(id)` queue of 5 with needs (taking one off also takes off what needed it), `ResearchRules` (on for new games, off for the hero-test colony and bare sims), Build refuses research-locked kinds, Upgrade stops at the era cap (levels 4/8, belts 7/14) with the reason. New kind `researchOffice` (3×3 machine, 40 wood + 60 plates, power 4): one recipe per tier (2 plates + 1 gear → a point in 8 s; steel + circuit 12 s; component + 2 steel 18 s at level 1), only the current research's tier is drawn, points go to the head of the queue. Save version 3; an older save gets research rules with what it built and the eras its levels reached granted, and goal indices ≥ 9 shift for the new "Start research" goal.
- **Implemented (game):** card 10 in Production (key 0; locked cards read "RESEARCH STEELMAKING"), T research screen (three tier columns, click to queue/unqueue, progress, points per minute and time left, what the offices wait for), notice + chime when a research finishes (horn and a sentence for a new era), office inspector shows survey notes etc., help and BETA_TESTERS lines. The office borrows the circuit assembler's model (stand-in; its own three-era model is still to make). Bot: builds an office beside the lighthouse once gears flow, queues what a blocked step needs or the next in a fixed order, waits for research instead of skipping, upgrades only to the era cap.
- **Tests:** SimChecks 336/0 incl. new ResearchChecks (tree integrity, era ≥ 3× tier cost, locks, queue rules, one office does Steelmaking in about 160 s, idle office says T, era caps 4/8 and belts 14, save/load, old-save grant and goal shift) and the bot still **wins all 25 swarms on Easy, Normal and Hard with research rules**; node godot-* 55/0 (new test/godot-research.test.mjs; four old source assertions updated: key 0, research card label, save version 3); --uitest 41/0 (T opens research with every research, a click queues Steelmaking, T closes). Hand check by computer use: research screen, locked cards, office placed and its inspector ("Waiting for iron plates and gears", survey notes per minute).
- **Next (approved, stage 2):** the Great Beacon goal and Endless start, about 5 minutes between swarms, threat growing with time and research, more content-wave nodes as those buildings land.

### 2026-12-02 17:35 CET — Claude Code — beta plan B1: recorded CC0 sound, music and ambience (implemented, verified by tests)

- **Owner approval:** "Yes, download CC0" (2 Dec 2026). Downloaded about 20 MB: ten OpenGameArt CC0 sources (music: CleytonKauffman exploration theme, isaiah658 Heavenly Loop, Wolfgang_ Battle, cynicmusic Battle Theme A; ambience: qubodup/jasinski waves, Rango Mango seagulls; effects: kurt gunshots, Thimras cannon fire and hit, StumpyStrust horn) and two Kenney CC0 packs (impact and interface sounds, about 0.8 MB each, of which 19 small clips are committed in godot/audio/kenney with their licence files).
- **Implemented:** assets/audio-manifest.json (12 sources, 30 files, pinned by URL/size/MD5; written by scripts/make-audio-manifest.mjs); scripts/fetch-assets.mjs fetches it into assets-cache/audio and lists audio in ASSET-LICENSES.txt; the build copies it to godot/assets/audio. Sound.cs: buses Effects, UI, Music, Ambience; recorded variants per effect with the synthesised sound as fallback; gun turret has its own shot; calm music alternates two tracks and crossfades (3 s) to a looping swarm track while hostiles are ashore; waves loop, gulls every 18–45 s while calm. Settings: Effects / Music (33 %) / Ambience (66 %) in both menus, saved in settings.cfg. Title settings rows now sit under Settings, Quit last. docs/LICENSING.md lists the audio.
- **Tests:** --uitest 38/0 (recorded effects loaded 14, calm music and waves playing, Music volume cycles on its own bus, swarm music takes over when hostiles land, log line "Music: swarm track"), SimChecks 316/0, node godot-* 52/0 (new test/godot-audio.test.mjs: CC0, bundled MD5, every Sound.cs path in the manifest, buses and settings). test/licensing.test.mjs needs the old Electron node_modules and was not run.
- **Not verified:** nobody has listened to the mix yet (computer use cannot hear); the owner should judge levels and track choice. The hand run was interrupted twice by owner messages.

### 2026-12-02 17:25 CET — Claude Code — OWNER DECISION: research and the long game approved, eras by research

- **Owner decision (2 Dec 2026):** "Godkend alle" — D1–D6 of [docs/plans/RESEARCH_AND_LONG_GAME.md](docs/plans/RESEARCH_AND_LONG_GAME.md) approved as proposed: the Great Beacon replaces "survive 25 swarms" as the campaign goal, with an Endless start; research as points made in the Research office; steel, circuits, lamps, bridges, coal, mortar, components and pulse locked behind research (gun turret free); swarms about 5 minutes apart and tougher with time and research tier; 6–10 h target on Standard.
- **Owner addition:** "Jeg tænker hver ny 'era' skal være låst bag en Research som skal have en højere pris". Recorded as design section 3.6: era I (levels 1–4, belts 1–7) free; Era II research (tier II, 200 points, levels 5–8) and Era III research (tier III, 400 points, levels 9–11), each about 3–5× a normal node of its tier, with a milestone notice. Replaces the draft's Workshop practice caps (D4 changed).
- **Consequence:** the Research office moves to the front of the approved content-wave order; every later building lands with its node. Not implemented yet.

### 2026-12-02 17:10 CET — Claude Code — PROPOSAL: research and the long game (approved 17:25, see above)

Owner, 2 Dec 2026, asked whether things should unlock by progress like Factorio's science, then: "Husk at vi gerne skulle have content til mange timers gameplay - så måske der skulle være længere mellem swarms eller helt fjerne målet med at survive 25 swarms men fokusere på endless gameplay?" Owner then said "Ja, skriv designet".

- **Written:** [docs/plans/RESEARCH_AND_LONG_GAME.md](docs/plans/RESEARCH_AND_LONG_GAME.md). Research points made in a new Research office from existing goods (I plates+gears, II steel+circuits, III components, IV components+lenses), a four-tier tree with about 30 nodes, T screen, upgrade caps 3/6/9/11 by research, endless repeatable research. The campaign goal changes from swarm 25 to building the Great Beacon (target 6–10 h on Standard), with an Endless start option; swarms about 5 min apart, larger, threat growing with time and research tier. Old saves keep everything they built.
- **Status:** proposal only. Six owner decisions are listed in the document (D1 goal, D2 points vs. science items, D3 which buildings lock, D4 upgrade caps, D5 threat from research, D6 length). If approved it moves the Research office to the front of the approved content-wave order.
- **Unrelated, still uncommitted at this time:** beta plan B1 sound and music (recorded CC0 effects, music crossfade, ambience, volume settings); --uitest 38/0, SimChecks 316/0, node 52/0; hand test was interrupted. To be committed separately.

### 2026-12-02 16:25 CET — Claude Code — beta plan B6: diagnostics

- **`ColonySim.Diagnose(b)`** (pure, tested) gives one plain sentence on why a building is not doing its job, or null:
  - paused;
  - out of ammunition (gun turrets and mortars load gears from storage);
  - no fuel;
  - power short, with made, used and percentage;
  - sawmill with no trees, or drill off its deposit ("move it (M)…");
  - output full, naming what stands at the front;
  - waiting for the named inputs and how to feed them. A storage-fed machine instead explains the 200 reserve ("storage has 150, and machines leave 200 for building").
- **Inspector:** the sentence sits under the state chip. Gun turrets out of ammunition now read "Waiting" instead of "Running".
- **I (production report):** stock and capacity, made, used and net per item, over the last minute. Before a full minute it shows the real amounts over the seconds so far, with the span in the header.
  - Found by hand: scaling 20 s up to a minute turned one assembler build into "−104 wood / min".
- **B (bottleneck markers):** a short tag over every building that is not working: NO INPUT, OUTPUT FULL, LOW POWER, NO AMMO, NO FUEL, MISPLACED, PAUSED (muted).
- **Ammo banner:** "N turrets are out of ammunition · FIND TURRET", under the swarm banner. A click moves the camera to the turret and selects it.
- Help lists I and B. The next-upgrade gain was already in the inspector.
- **By hand on the PC:**
  - An unfed assembler showed the full sentence.
  - B showed NO INPUT on it and OUTPUT FULL on a drill with nothing at its front.
  - I showed the report: after the fix, "last 22 s", wood −45 and plates −75, matching the assembler's price.
- **Not checked by hand:** the ammo banner and Find turret (covered by source and logic checks).
- **Tests:** SimChecks 316/0, three runs. A flaky checkpoint ordering (same-instant files) was fixed with a swarm-number tie-break. Node godot-* 48/0.
### 2026-12-02 16:10 CET — Claude Code — beta plan B9: build id, crash files, tester notes

- **Build id:**
  - `scripts/build-godot-preview.sh` writes `godot/build-id.json` (commit, UTC build time). It is git-ignored and in both export presets' `include_filter`.
  - The title corner shows "0.2.2 PREVIEW · <7-char commit>", or "· DEV" from the editor.
  - The first log line is `Ironhaven <version> · build <commit> <time> · Godot … · <OS> · <GPU>`.
- **Crash files:** unhandled .NET exceptions write `user://logs/crash-yyyyMMdd-HHmmss.txt` (build line, time, exception) beside Godot's own logs.
- **Help (F1):**
  - Names the build and the logs folder.
  - Now lists the Phase A tools: route dragging, group select, M move and pack, Ctrl+C/V, Ctrl+Z.
- **`docs/BETA_TESTERS.md`:** controls, saves, known issues, and how to report a problem (build from F1, newest log, crash files, the save). It is internal; no public posts.
- **By hand:** the corner reads "0.2.2 PREVIEW · DEV" and Help shows the new lines and the logs path.
  - **Correction (16:15):** the first check of the log found only Godot's header. File logging is buffered, so a forced kill (or a crash) lost every later line.
  - `application/run/flush_stdout_on_print=true` now flushes each print to the log. After a forced kill, the log kept the line `Ironhaven 0.2.2 PREVIEW · DEV · build dev · Godot 4.4.1-stable (official) · Windows · <GPU>`.
- **Not exercised:** a real crash file (nothing crashed). The CI build id is only checked by a source test until the next preview build, and no build was started (release gate).
- **Tests:** node godot-* 47/0. SimChecks unchanged at 308/0.
### 2026-12-02 16:00 CET — Claude Code — beta plan B3 saves and B4 Continue endlessly

- **Owner:** "Yes, Phase B" (2 Dec). Order chosen: B3/B4 first, as the parts a tester feels first.
- **`SaveSlots`** (new, pure C#, tested headless) works over `user://saves`:
  - Manual slots are named `save-yyyyMMdd-HHmmss`, with a suffix when two land in the same second.
  - One `autosave`, written every 5 minutes of unpaused play.
  - `checkpoint-NNN` before each swarm, the newest 3 kept (by time).
  - Writes go to a temp file and are moved over the slot, so a crash never leaves half a save.
  - The list reads difficulty, swarm, endless, victory, colony and version from each file.
  - The old single `user://save.json` is adopted as a manual slot on first start.
- **Save schema:** `ColonySim.SaveVersion = 2` (adds endless, victory and a colony id). Older saves load with defaults; a newer save is refused and shown as "Made by a newer version".
- **Checkpoints:** taken when the countdown passes 30 s with the field clear (`CheckpointWanted`), or just before "Call swarm".
  - Each colony gets an id (`Colony`). The defeat screen's "Retry from before swarm N" only offers that colony's own checkpoints. A hand test found the cross-colony case before it shipped.
- **B4:** the 25th swarm sets `Victory` (kept in saves). The victory screen offers **Continue endlessly**: same colony, no final swarm, swarm sizes follow the same formulas. The panel reads "SWARM 26 · ENDLESS". An endless defeat summary says how far past the victory it got. The "Hold all 25 swarms" goal now reads `Victory`.
- **UI:**
  - Pause menu: Save game makes a new slot. Load game opens a **SAVE & LOAD** page listing every slot (title, difficulty, swarm, time).
  - Manual slots can be loaded, overwritten or deleted. Overwrite and delete each ask with a second click ("Replace it?" / "Delete it?").
  - The autosave and checkpoints can only be loaded. Esc closes the page.
  - With more than 30 s unsaved, Restart, Main menu and Quit first turn into "…? Unsaved progress is lost".
  - Title Continue loads the newest slot.
- **By hand on the PC:**
  - The page listed the checkpoint from Call swarm and the adopted old save. Load buttons were aligned after a fix.
  - A crafted swarm-25 save showed the victory with Continue endlessly. It continued to "SWARM 26 · ENDLESS · NORTH" with a 2:00 countdown.
  - The Main menu confirm appeared.
  - A crafted defeat save showed the retry button, which loaded the checkpoint.
  - The crafted saves were removed afterwards.
- **Tests:** SimChecks 308/0 (slots, autosave, rolling checkpoints, newer version refused, adoption, colony-scoped retry, checkpoint signal, victory → endless → swarm 26 → never wins again → save/load). Node godot-* 46/0. The UI test now loads through the save list.
- **Not done:** autosave is not configurable yet (B2 settings). The retry itself after a real loss in endless was not played by hand.
### 2026-12-02 13:50 CET — Claude Code — Phase A acceptance test (verified)

- **SimCheck `PhaseAAcceptance`:** for each of Relaxed, Standard and Veteran (`Easy`, `Normal` and `Hard` in code), one colony goes through every tool, then is saved and reloaded:
  - build a small factory and copy it;
  - paste it legally, then over a blocked spot (refused);
  - move the pasted copy across its own old place;
  - move a drill off its ore (refused), then Shift-pack it;
  - group-upgrade the copy and group-dismantle the original;
  - paste with no stock (refused, nothing placed).

  After reload, the difficulty, building count, packed inventory and the upgraded pieces (by position, kind and facing) are all intact. 3/3 ok.
  - Building ids are renumbered on load. That is harmless: loading reloads the scene, so the undo log, the blueprint and a move in hand all start empty.
- **By hand on the PC:**
  - With the game menu open, X, 1, Ctrl+V and M did nothing.
  - Saved a colony with one drill placed and one packed. Load game restored both: "PACKED ×1 · FREE" on the card and stock 160/160.
  - During a called swarm ("Swarm attacking 14"), X and 1 opened the defence bar and picked the sentry, with its range rings.
- **Covered by SimChecks, not repeated by hand:** a building under attack cannot be moved (A4); paste with too few materials (A3).
- **Not done:** the "in-game capture mode for each tool" in the acceptance text. The tools were reviewed from live frames instead.
- **Tests:** SimChecks 293/0. Node godot-* 45/0.
- **Phase A is complete.** Next per BETA_PLAN: Phase B (saves/slots/autosave, Continue endlessly, diagnostics, settings pages, music, beta build doc).
### 2026-12-02 13:40 CET — Claude Code — beta plan A9: selection polish

- The box and its live count share one rule (`InBox`). While dragging, "N buildings" stands beside the cursor; the group panel keeps "N BUILDINGS SELECTED".
- Picking a build card drops a half-drawn box (before, a stale box start could survive a card picked by key mid-drag).
- Conflicts already handled and confirmed in code:
  - the box only runs with no tool active;
  - belt and wall drags use their own route;
  - a move or a blueprint in hand takes the click before the box;
  - a press on a HUD panel never reaches the world;
  - title, menu and help block world input.
- **By hand on the PC:**
  - A box over the lighthouse area read "2 buildings" live and selected the 2 sentries (never the lighthouse).
  - A drag starting on the build bar picked the card and drew no box.
- **Not checked by hand:** middle-mouse pan while dragging (the tool cannot hold the middle button).
- **Tests:** SimChecks 290/0. Node godot-* 45/0.
### 2026-12-02 13:30 CET — Claude Code — beta plan A4: move a group, pack what cannot stand

- `ColonySim.Move(moves, pack, dryRun, unfit)` lifts the pieces, sets them down in order, and puts everything back unless it commits. A move costs nothing and keeps id, level, stock and pause state.
  - Refusals: the lighthouse ("cannot be moved"), and a piece under attack ("under attack: wait a moment").
  - A piece that cannot stand at the new spot (a drill off its ore, say) blocks the move. With Shift it goes to the new `Packed` inventory instead.
  - `Packed` is saved and loaded. Building that kind takes a packed one first, for free. Undo (Ctrl+Z) of such a building packs it again with no refund; this closes the free-refund hole noted under A3/A6.
- `BuildTools.Lift`, `Turn(lifted)` and `Moves` reuse the blueprint offsets (from the group's centre tile).
- **In game:** M with a selection or group lifts it. Footprints show green or red from a dry run of the move, with a tip like "MOVE · IRON DRILL — No iron ore under it · Shift+click packs it · R turns · Esc cancels". A click moves; Shift+click packs what cannot stand; R turns; Esc, right-click or a build card cancels. A build card with packed pieces shows "PACKED ×N · FREE".
- **By hand on the PC:**
  - A drill moved off the ore was refused. Shift+click packed it, and the card showed PACKED ×1.
  - It was placed again free (wood 205, plates 190 unchanged).
  - A legal move within the ore worked.
  - A two-drill group was turned with R and set down stacked north–south, at no cost.
  - Fixed during the test: the tip repeated "Shift+click packs" and said "1 of 1"; the ore deposit tip showed beneath the move tip.
- **Tests:** SimChecks 290/0 (moving across its own old place, free, R turn, lighthouse never lifted, a drill off its ore refused then packed, Packed through save/load, free unpack, undo re-packs, under-attack refusal). Node godot-* 44/0.
- **Not done:** a packed building comes back at level 1. Footprints only, no see-through models.
### 2026-12-02 13:20 CET — Claude Code — beta plan A3: copy and paste blueprints

- `BuildTools.Copy` turns the group (or the one selected building) into pieces: kind, offset from the centre tile, direction and pause state. The lighthouse is never included; stock, cargo, ammunition and levels are never copied.
- `Turn` rotates offsets and facings a quarter turn. `PlanPaste` checks every piece (blocker, locked card) and the total price. `Paste` places all of them or none, and the paste is one undo step.
- **In game:**
  - Ctrl+C copies the selection ("Copied 7 · Ctrl+V pastes them (at level 1)"). Ctrl+V takes the blueprint in hand.
  - Each piece shows as a translucent footprint, green or red, with an arrow for its facing.
  - The tip reads "BLUEPRINT · 7 — 42 wood · 28 plate · level 1 · Click places all · R turns · Esc cancels", or how many pieces cannot stand there and why, or the shortfall.
  - A click places all of it and keeps the blueprint in hand for the next copy. Esc, right-click or picking a build card puts it away.
- **By hand on the PC:** box-selected a 6-barricade row plus a sentry, copied, pasted elsewhere. All 7 were placed at level 1; wood 208 → 166 and plates 192 → 164, matching the tip.
- **Tests:** SimChecks 278/0 (copy content without the lighthouse, quarter turn, paste over the original refused whole, legal paste at level 1 with pause kept, shortage refused). Node godot-* 43/0.
- **Not done:** the preview shows footprints, not see-through building models.
### 2026-12-02 13:15 CET — Claude Code — beta plan A8: barricades in rows

- `BuildTools.PlanWall` uses the belt route's L shape (R flips the corner). Existing barricades on the row are kept, so a row can run through a wall. Any other obstacle, or a price the stock cannot cover, rejects the whole row ("Need 7 more plate for 5 barricades"). It shares the all-or-nothing `BuildBelt` builder and the undo step with belt routes.
- The barricade card now drags like the conveyor, with the same preview and tip: "13 barricades · 65 wood · 26 plate · R puts the other leg first".
- **By hand on the PC:** a 13-tile L row was previewed, built and joined into one wall; wood 250 → 185 and plates 220 → 194, matching the tip.
- **Tests:** SimChecks 272/0 (row shape and price, whole build, through an existing wall, turret refusal, plate shortage). Node godot-* 42/0.
### 2026-12-02 13:10 CET — Claude Code — beta plan A7: placement overlays

- `BuildTools.ReachOf` gives each building's overlay:
  - turret: range, plus 1.2× on lit hostiles, with level bonus;
  - sawmill: 5-tile cut;
  - lamp: light radius;
  - bridge: the partner it would join ahead or behind, or "No partner within N tiles".
- `Overlays.cs` draws it on top of the terrain: an amber range ring, a fainter blue lit-range ring, and a green line to the bridge partner. It follows the placement ghost, or the selected building at its level.
- The placement tip says it in words, e.g. "Range 10 tiles · 12 on lit hostiles" or "Lights 6 tiles: hostiles in it slow down".
- **By hand on the PC:** gun turret and harbour lamp rings and tips seen while placing. Bridge pairing was not checked by hand; a SimCheck covers it.
- **Tests:** SimChecks 267/0 (ranges, level, sawmill, lamp, no overlay for a drill, lone bridge, off-ramp behind, out of reach, on-ramp ahead). Node godot-* 41/0.
### 2026-12-02 13:05 CET — Claude Code — tutorial trimmed to what is unique to Ironhaven

- **Owner (2 Dec):** "tutorial should not take forever and common stuff should be excluded. Just stuff that is totally unique to ironhaven should be shown."
- `Objectives.Goal` has a new `Coach` flag. Only four first steps get a card:
  - Cut wood: a sawmill cuts the trees within 5 tiles into storage, no belt.
  - Make gears: a machine with its back on storage draws its input and stores its product.
  - Arm the approach: swarms land on the named coast; guns fire gears from storage.
  - Hold the first swarm: the beam slows what it lights; Auto light, L.
  Card texts are one or two sentences, numbered "TUTORIAL · 1 OF 4".
- The drill, smelter, belt and plates-home steps show no card, no pause and no camera move. The First steps panel hint and the highlighted build card carry them. Their rings and camera moves were removed.
- The welcome card is short and says the lighthouse is the storage (500 of each item). The closing card is gone; the tutorial ends after the first swarm with a one-line notice.
- **Hand-test finding, fixed:** a card answered by building (not "Got it") left the game paused with nothing on screen. A card that closes itself now resumes the game.
- **By hand on the PC:** the welcome card, "Cut wood 1 of 4" with the grove ring, the sawmill placed, then no card for the drill step and the game running (timer counting, wood +100/min).
- **Tests:** SimChecks 258/0, node godot-* 40/0 (assertions updated to the short tutorial).
- **Kept for other uses:** `DrillSpot`, the smelter outlet mark code and the storage inlet arrows.
### 2026-12-02 12:50 CET — Claude Code — beta plan A5 group upgrade as one transaction, A6 undo

- **A5:**
  - `BuildTools.UpgradeGroup` prices raising every member below its top level by one. It upgrades all of them, or none with the exact shortfall, e.g. "Need 1 more plate to upgrade all 4".
  - Before, it upgraded as many as stock allowed. The group panel already showed the total price.
- **A6:**
  - `BuildTools.UndoLog` remembers each build action (one building, or a whole belt route) as its ids, last 30 actions.
  - Ctrl+Z takes the last one back with a full refund (`ColonySim.Demolish(id, undo: true)`), only while the pieces are at level 1. Upgraded pieces say "Upgraded since: dismantle it instead".
  - Ctrl with C/V no longer opens the build tabs; those keys are kept for A3.
- **By hand:** a 25-belt route, then Ctrl+Z: "Undone: 25 pieces refunded in full", wood 225 → 250.
- **Tests:** SimChecks 258/0 (group short by one item upgrades none and names it; with exactly enough, all are upgraded; undo of building, then route, full refund; nothing to undo; upgraded piece kept). Node godot-* 40/0.
- **Owner question (2 Dec, Danish):** should the lighthouse simply give 500 storage of each item? Answered: it already does (500 per item, plus 200 per warehouse). The hand-test finding was about belts reaching the lighthouse's 3×3 tower, which stands on a wider stone base.
### 2026-12-02 12:45 CET — Claude Code — beta plan A2: belt route preview (L-shaped, all or nothing)

- New pure `godot/scripts/BuildTools.cs`:
  - `Route` builds the L: x leg first, or z first after R mid-drag. Each tile faces the next; the corner faces the second leg.
  - `PlanBelt` skips tiles under the building or belt the drag starts on. It ends where it joins a belt, splitter, storage or a machine's input side, its last tile pointing in. Any other obstacle rejects the whole route and marks that tile. It also checks the total wood.
  - `BuildBelt` builds the whole plan or nothing. No existing belt is turned.
- **In game:**
  - While dragging, every route tile is a green arrow with a tile frame; amber if the route is refused, with the blocking tile red.
  - The tip reads "25 belts · 25 wood · R puts the other leg first", or the reason the route is refused.
  - Esc drops the drag.
  - The old straight `BuildBeltRow` stays for scripted captures only.
- **By hand on the PC:**
  - One drag from open ground onto the lighthouse built 25 belts east, then north into the tower's inlet, exactly as previewed.
  - A drag through a sentry showed it red, said "Blocked by the sentry turret" and built nothing (wood unchanged).
  - R mid-drag could not be pressed by the test tool while the mouse button is held; a SimCheck covers it instead.
- **Tests:** SimChecks 252/0 (route shape, R flip, single tile, ends at the lighthouse pointing in, joins a belt without turning it, turret refusal with the marked tile, sea refusal, wood shortage). Node godot-* 39/0.
- **Not done:** corner tiles still render as straight belts with chevrons (direction reads, but there is no curved model).
### 2026-12-02 12:30 CET — Claude Code — hand-test rounds 2-3: the whole tutorial played by hand on the PC

- **Owner (2 Dec):** "Fix all the stuff planned and test the game by hand on my pc." Played Standard with the tutorial by computer use (paused with Space while building), from a new game through the first swarm and into the harbour goals. Each finding was fixed, rebuilt and replayed.
- **Round 2 (commit `062905d`):** the tutorial stepped back a goal when "ore in the smelter" flickered off between cycles. Met goals now latch (`ColonySim.GoalsMet`, saved). A plates belt began one tile off the smelter outlet: yard props hid the arrow. Port arrows now draw over props with a tile frame; with a conveyor or bridge in hand every machine's ports show. Step 4 rings the smelter outlet.
- **Round 3 (this commit), found by playing:**
  1. The plates belt ran past the lighthouse and stopped. The tower is 3×3 on a wider stone base. With a conveyor in hand, blue inlet arrows now ring every warehouse and the lighthouse; step 4's text says so.
  2. Step 5 assembler: it took five tries to touch the 3×3 tower. `ColonySim.StorageSpot` gives a free spot with its back on the lighthouse; step 5 rings it and pre-turns the ghost. The placement tip says "Back on storage: draws its input from storage" or "feed it by belt".
  3. **Gameplay rule:** a storage-fed assembler had nowhere to put its gears ("Output blocked", 0 gears). Now a machine with its back on storage and nothing at its outlet puts its product into storage, like the sawmill.
  4. Step 6 said the swarm panel shows where the swarm lands; it did not until the last 40 s. The panel now always reads e.g. "SWARM 1/25 · NORTH". `ColonySim.GunSpot` rings a free gun spot toward the landing.
  5. **Balance:** `FeedReserve` 100 → 200. At 100 the gears assembler pinned plates at 100, below the warehouse's 180, so the first harbour goal could not be paid for while it ran.
  6. The step-4 label hid under the smelter's level badge, then over the outlet arrow; small marks now put their label low and south of the tile. The closing tutorial card no longer offers "Skip tutorial".
- **Validation:** dotnet build OK. SimChecks 243/0; new checks cover the assembler spot touching the lighthouse, gears reaching storage (30 → 79 in 30 s), and the gun spot toward the landing. `node --test test/godot-play.test.mjs` 22/0. By hand in the rebuilt game: all 7 tutorial steps passed; the first swarm (14, north) was held with 2 sentries + 2 guns; "Finish tutorial" showed "Harbour goals 0/8 · Raise storage".
- **Not verified by hand:** the FeedReserve 200 and skip-button changes (built and tested, not replayed). Sounds were not heard. Sessions beyond swarm 1 are not covered.
- **Next:** play on into the harbour goals (warehouse, upgrade, copper). Then Phase A from A2, the L-shaped belt route preview: every belt into storage needed two drags today. Internal only, no release.
### 2026-12-02 06:40 CET — Claude Code — beta plan Phase 0: five fixes from frames and a novice probe (scheduled run)

- **Scheduled task `ironhaven-beta-start`** (owner, 1 Dec 2026). **Hand play was blocked:** in a scheduled run computer-use access to "Ironhaven Dev" "can't be approved during a scheduled run". **Owner action needed:** add the app to the scheduled task's allowed apps or approve it once in a live message; Phase 0's 30-minute hand session is still owed.
- **Substitute evidence** (details in `docs/plans/BETA_PLAN.md` work log): real frames from `--start-shot` and `--autoplay --autoplay-shots`, and a headless novice probe (scratch only, not committed) that follows the tutorial at human pace on Standard. The probe never waited for materials; wood hit the 500 cap at 90 s and plates/gears from about 5-6 min, so after the opening nothing directed the player. The fight frames showed damage numbers over a fence but no visible hostiles; the minimap never changed after load; the game was silent.
- **Implemented and pushed** (commits 2beee60…653f2e3 on `ccr-6dd57fd4-9a8hab`):
  1. **Live minimap** (`MinimapOverlay.cs`, pure `MapMath.cs`): buildings, hostiles, a pulsing landing ring for the current/next swarm, the camera's view frame; click/drag moves the camera; the whole island now fits.
  2. **Readable swarm:** a red chevron over every hostile, drawn through trees and fences, scaled with zoom (one multimesh); the swarm banner reads "CLICK TO VIEW" and jumps the camera to the fight or the landing.
  3. **Sound:** 13 effects synthesised in pure C# (`SoundSynth.cs`, no downloads or licences): build, belt, upgrade, refuse, click, shot, mortar, hit, death, struck, fell, lighthouse horn, goal chime. `Sound.cs` plays them on an Effects bus with voice caps and camera-distance falloff. Settings: Sound 33/66/100 %/Off, saved. **Nobody has listened to them yet.**
  4. **Harbour goals** after the 7 first steps (tutorial ends after the first swarm): Raise storage, Upgrade a machine, Mine copper, Make circuits, Make steel, Light the approach, Hold ten swarms, Hold all 25 swarms.
  5. **Locked build cards** for materials never seen ("NEEDS STEEL"; click says "Make steel first (Steel foundry, Z → 7)"). Build rules unchanged.
- **Validation:** dotnet build OK; SimChecks 239/0 (bot still wins Relaxed, Standard and Veteran from a new game and meets all 15 goals); node (play, hud, polyhaven, ore-light) 49/49; in-game `--uitest` 31/31 (new: sound cycle mutes the bus, the horn plays when a swarm lands). Re-run real-time autoplay: fight frames mark every hostile; the minimap shows the north-coast fight; fps unchanged (≈25 at a swarm landing at 4×, 40-53 calm).
- **Known gaps:** production totals are not saved, so after a reload goals counted from production restart and a card can lock again (pre-existing; B3). The fix-4 commit briefly left one node check naming the old last goal; corrected in 653f2e3.
- **Not done:** the 30-minute hand play and a before/after comparison by a person; Phase A not started (Phase 0's own gate: a person must find the 30-minute loop clear and enjoyable). Internal only, no release.

### 2026-12-02 00:55 CET — Claude Code — tutorial for new players (skippable)

- Owner: "Add a tutorial for new players, that you can skip if you don't want it. The fact you need sawmill first and drill is not written anywhere or made obvious from the start."
- Done in 80a9382 (`Tutorial.cs`, `Objectives.cs`, `HudTitle.cs`, `Hud.cs`, `HudGoals.cs`, `SimView.cs`, `ColonySim.cs`):
  - The difficulty screen has "Tutorial for new players: ON/OFF" (on by default, remembered in settings.cfg).
  - With it on, a new game opens with a welcome card. It says that everything is paid in wood and iron plates, and gives the order: sawmill → iron drill → smelter fed by a belt → belt home → gears → guns.
  - Then one coach card per first-steps goal says why the step comes now and which key to press. The goals gained `Why`/`Tab`/`Card` fields. The card's build card is highlighted ("NEXT", blue border) and its tab opens.
  - Every card pauses the game (building works while paused). "Got it" lets it run; "Skip tutorial" ends it at any step.
  - For the first three builds, the camera moves to a marked spot ("Sawmill here", "Iron drill here", "Smelter here"). New sim helpers find the spots: `SawmillSpot` (4+ trees, free) and `DrillSpot` (ore under all 9 tiles). The smelter spot is in line with the player's drill. The ring hides once the step is done or something is built on it.
  - The small First steps panel hides while a card is open. The tool in hand is put away when a step completes.
  - Starting a game now shows "Loading the harbour…": the scene takes over 3 s to load, and the start click looked lost.
- Verified by hand (computer use): welcome card, then steps 1–3 with camera, ring and highlight; the belt joined drill and smelter first time; step 4 opened. Steps 4–7 and the end card were not hand-played yet.
- Validation: dotnet build OK; SimChecks 214/0 (new: tutorial texts, sawmill first then drill, sawmill and drill spots); godot-play.test.mjs 21/0. Correction to the round-1 entry below: its node count was 20/0, not 21/0.
- Pushed on `ccr-6dd57fd4-9a8hab`; internal only, no release.
### 2026-12-02 00:35 CET — Claude Code — hand-test round 1: fixes found by playing on the PC

- Owner: carry on the hand test with pause. Played a new Standard game by computer use (pause → place → resume). Fixed what got in the way:
  - Space now pauses in `_Input`. In `_UnhandledInput`, a HUD button with keyboard focus (a clicked build tab) took the Space press, so the game kept running.
  - Machines had no outlet marker, although the guide says "drag a belt from the drill's outlet (the arrow)". The first belt was laid one row off, and the drill showed "Output blocked". New `Ports.cs`: an amber arrow on the outlet tile and a blue arrow on a machine's input tile, on the placement ghost and on the selected building.
  - Z X C V now open the build tabs their labels name (they did nothing). Number keys no longer pick a building while a menu is open.
  - A hotkey shows the ghost at once (before, nothing appeared until the mouse moved).
  - The placement box is as wide as its longest line ("… Esc cancels" was cut off).
  - The sawmill preview shows "Trees in reach: N · about X wood / min". The inspector rate now includes the tree yield (it showed the full 240/min for a sawmill with 1 tree).
  - A click on a roof or the lighthouse tower selects that building. Before, it hit the tiles behind it and showed the ore readout.
  - Long inspector lines wrap: the lighthouse line ran off screen and pushed its upgrade costs out of view.
- Logged, not fixed: belt drags lay only straight rows (Phase A route preview). The start area has few trees (forest is sparse; 1 tree still gives ~98 wood/min). A double click zoomed the camera far in. Early plates are tight: the warehouse costs 180 plates.
- Validation: dotnet build OK; SimChecks 209/0; `godot-play.test.mjs` 21/0 including a new hand-test check. The full `node --test test/` run gives 158 pass / 63 fail; the same 63 failures exist at HEAD without these changes (old JS-game tests). Each fix was checked by eye in the running game.
- Pushed on `ccr-6dd57fd4-9a8hab`; internal only, no release.
### 2026-12-02 00:30 CET — Claude Code — hand-test finding: Space pauses the game

- Owner, during Claude's computer-use hand test: the swarm timer is fine, but Claude moves too slowly in computer-use mode (the first swarm arrived before a building was placed). Decision: keep the swarm timer unchanged; a short-lived 'clock waits for the first building' change was reverted before commit.
- Done: Space toggles game pause (`HarbourSlice.cs`; ignored while the title, menu or help is open). The Ⅱ button got a tooltip and no longer takes keyboard focus. Building still works while paused, so computer-use hand tests pause, place, then resume.
- The hand-test game window closed with a clean log (no crash). The likely cause is that it was started from the agent's shell, which ended when the conversation was compacted. Start hand-test runs detached, or from the Start-menu shortcut `Ironhaven Dev`.
- Validation: dotnet build OK; SimChecks 209/0. Pushed on branch `ccr-6dd57fd4-9a8hab`; internal only, no release.

### 2026-11-24 — Codex — earned marine-power baseline

- Source `021b2b6`, measuring driver `3d7e854`. 35 earned-resource simulations on two workers, including 15 paired tests of a physical bearing line and marine generator. 14 trials powered the generator. Campaign rank versus the controls: 4 bedre, 3 dårligere og 8 lige.
- Harbor PR #28 is separate. These measurements preserve the base gameplay and public patcher. Next compare marine investment with an equally costly coal-power expansion before tuning recipes. [Report](docs/playtests/balance-2026-11-24-marine.md).

## 8. Commands and validation

From repository root, with Node.js >=22:

```sh
npm ci
npm test
npm run build
node scripts/play-campaign.mjs 417 industry standard
CAMPAIGN_WORKERS=2 node scripts/play-campaign-matrix.mjs
CAMPAIGN_MATRIX=power-reserve CAMPAIGN_WORKERS=2 node scripts/play-campaign-matrix.mjs
# Explicit endurance selection through ordinary victory continuation:
node scripts/play-campaign.mjs 417 industry relaxed 72000 endless
```

For Linux graphical regression tooling:

```sh
npx playwright install --with-deps chromium
npm run build
npm run test:render
# If deliberately using a system Chromium instead:
CHROME_BIN=/usr/bin/chromium npm run test:render
```

Playwright/Chromium is internal graphics automation. Electron also embeds Chromium; using it does not make Ironhaven a browser product. Software rendering is not a native Windows or hardware performance test.

On Windows:

```powershell
npm ci
npm test
./scripts/build-windows.ps1
```

The Windows script exercises real packaged startup/controls and captures ingame, creatures, island, settings, menu and ports. Its QA colony is a reproducible fixture, not an earned campaign. Smoke timeout is 300 seconds for software-rendered CI. CI on `main`/PRs performs Linux tests/build plus Windows preview packaging. Do not confuse an internal preview artifact with publication to the patcher.

Other measurement scripts: `benchmark-simulation.mjs`, `benchmark-renderer.mjs`, `benchmark-assets.mjs`, `check-balance.mjs`, optional `check-rtc.mjs`. Reports explain baselines and limitations. Ignored `work/`, `release/` and `public/vendor/` are ephemeral; preserve essential evidence in versioned reports or downloadable artifacts. Do not assume another cloud task has them.

## 9. Releases and save safety

When, and only when, the owner explicitly requests publication:

1. Reconcile package/lock/release metadata and in-game history (`public/shared/releases.js`); validate and test the intended source.
2. Use the existing tag-driven [release workflow](.github/workflows/release.yml). Do not reuse or rewrite tags.
3. Windows build uploads ZIP, patcher EXE, SHA manifest and genuine native screenshots, initially with `--latest=false`.
4. Published exact-version installation must pass before promotion to latest; a build alone does not authorize promotion.

Latest public version checked: v0.21.1. The current patcher installs it through Install latest. Verify live GitHub state rather than assuming this statement remains current.

Save keys: `ironhaven.save.v1`, `ironhaven.checkpoints.v1`, `ironhaven.windows.v1`, `ironhaven.skipTutorial`; preferences `ironhaven.preferences.v1`. In the Windows app these are in the app's Chromium storage. JSON export/import supports backups. No Steam Cloud sync exists yet. Preserve old terrain/deposits and stock accounting during migration; reject damaged/unsupported saves clearly.

## 10. Modding request and saved content ideas

**Owner request, first implementation in internal candidate 0.20.2.3:** support community mods in a Factorio-familiar style and add suitable original industry content. The pause expired before implementation. See [the modding guide](docs/MODDING.md) for the exact API and Windows installation flow. This is a data-stage foundation, not full Factorio mod compatibility or a finished mod platform.

Implemented candidate content: ore press (2 ore →1 concentrate /4s, 5 power), coal finery (1 concentrate +1 coal →3 plates /5s, 7 power), precision workshop (2 steel +1 copper →1 bearing /6s, 6 power), marine generator (54 power, 1 coal /16s; construction consumes bearings and components). The regular smelter route remains available. These are original implementations inspired by processing/intermediate/logistics patterns; no third-party mod code or art is included. All inputs/outputs use existing physical transport, local warehouse stock and shared affordability. Batch output waits for enough space before consuming inputs.

Implementation paths: original Lua at `content/industry/data.lua`, generated checked-in `public/shared/industry-catalog.json`, shared content/validation in `public/shared/content.js` and `mod-catalog.js`, Lua compiler `sdk/lua-mods.mjs`, shipped-base snapshot adapter `sdk/catalog-seed.mjs`, bounded compiler worker `sdk/mod-worker.mjs`, Windows folder loader `desktop/mod-loader.cjs`. Fengari 0.1.5 (MIT, Lua 5.3 semantics) is bundled with dependency notices. Do not edit the generated catalog by hand; rebuild from Lua.

The Windows app loads only explicitly enabled ordinary folders from its user-data `mods` directory using `mod-list.json`. Three dependency-ordered Lua data stages, local cached `require`, `table.deepcopy`, `data:extend` and `data.raw` are available for validated items, fixed-recipe machines and fuel generators. The worker has instruction/time/heap budgets; no Node/Electron/system API is provided to Lua. Invalid content aborts startup rather than partially modifying the base game. The example `examples/mods/harbor-machining` adds bronze fittings and an alternative bearing chain. `node scripts/check-mods.mjs MODS_DIRECTORY` validates against the actual bundled worker after building.

Save signatures include a generated built-in catalog hash and enabled mod IDs, versions and source/manifest hashes; LAN codes reject different content. Legacy unmodded worlds can migrate with zero new resources. Loading with missing/changed mods is rejected before building migration. Custom machines appear under Industry (N), in resource/production reports and the inspector; field guide/tutorial explain the built-in routes. Models reuse authored workshop templates with distinct equipment silhouettes; this is **not** the deferred comprehensive texture overhaul.

Explicitly not implemented: runtime `control.lua` events/state, settings stages, locale files, migrations, arbitrary graphics/audio imports, fluids, multiple recipe results, selectable machine recipes, ZIP loading, in-game mod management, automatic downloads or Steam Workshop. Unsupported entry points/prototype fields are rejected. Documentation must not imply these capabilities exist.

Saved research: [Modding research and ideas](docs/design/MODDING_RESEARCH_AND_IDEAS.md).

Primary references: [Factorio mod structure](https://lua-api.factorio.com/latest/auxiliary/mod-structure.html), [data lifecycle](https://lua-api.factorio.com/latest/auxiliary/data-lifecycle.html), [most-downloaded catalog](https://mods.factorio.com/browse/downloaded), [Krastorio 2](https://mods.factorio.com/mod/Krastorio2), [Angel's Refining](https://mods.factorio.com/mod/angelsrefining), [Space Exploration](https://mods.factorio.com/mod/space-exploration). This is an established shortlist, not a complete current popularity ranking. Bob's and further logistics mods still need deeper investigation.

Factorio's familiar pattern is `info.json`, dependency-aware loading, Lua prototypes via `data:extend`/`data.raw`, `data.lua` → `data-updates.lua` → `data-final-fixes.lua`, separate `control.lua` runtime and settings stages. Ironhaven should aim for a recognizable workflow, with clear supported API documentation and a working example. **Do not promise binary/API compatibility or unmodified Factorio mods.** JSON renamed to Lua is not Lua support.

Remaining design work: runtime events/state and save migrations, localized content, custom assets, mod management/distribution and broader prototype coverage. Validate new capabilities explicitly and preserve deterministic host authority. Do not weaken Electron isolation or expose arbitrary system access.

Proposals requiring evaluation after the pause:

- Optional ore preparation/refining with power/space/throughput tradeoffs, not mandatory busywork or uncontrolled resource inflation.
- Recycling with net loss and meaningful costs; no infinite gain/refund loops.
- Advanced components with more industrial uses and alternative technology paths.
- Coastal outposts, harbor restoration and remote resource logistics as long-term industrial goals.
- Clear production bottlenecks, demand/throughput feedback and useful automation tools.

Ore preparation and an industrial component sink now have a bounded first implementation, not a finished end-game overhaul. Recycling, technologies, coastal outposts/harbors and broader progression remain proposals. Use original code/art. Angel's Refining lists CC BY-NC-ND 4.0; Space Exploration and AAI Containers list Limited Distribution Only Licence; Bob's Metals lists redistribution/no editing. Popularity and available source do not grant commercial reuse rights. Inspect provenance for any actual third-party reuse.

## 11. Roadmap discussion status

The owner asked to develop a roadmap together. The suggested sequence was visual identity → strong first hour → meaningful industrial choices → varied campaign/endless → Steam/co-op. A polished 45–60 minute representative experience was suggested as a possible future demo foundation. **This was an assistant proposal, not a locked owner-approved milestone plan.** Do not treat a demo duration or the suggested ordering as an overriding requirement.

Useful candidates: purposeful expansion, larger industrial construction projects, distinct defense roles, meaningful enemy composition/telegraphing, readable logistics and lighthouse functions integrated with the factory. Prioritize factory depth over adding near-identical turrets or endless percentage upgrades. Technical co-op compatibility should be considered throughout, even if Steam integration comes later.

## 12. Automation and environment state

State reconciled 23 November 2026; this is a snapshot, not a scheduler configuration file:

- **Ironhaven balanceagent:** the scheduler reported the recurring three-hour task active on 23 November 2026 at 22:23 Europe/Copenhagen. An earlier snapshot recorded a pause. The repository does not control the scheduler.
- **Ironhaven indhold og mods:** one-time task triggered on **23 November 2026 at 19:45:15 Europe/Copenhagen**; its implementation is recorded in the November 23 work log below. This was not a reactivation of the recurring balance agent. Service-side completion bookkeeping occurs after the automation turn; later owner steering still takes precedence.
- These schedules are service-side automations, not cron jobs in the repository. Reading or editing this file does not itself reschedule them.
- Cloud workspaces are separate checkouts/machines and may be ephemeral. Current conversation has used `/workspace/ironhaven`; another environment must discover its actual checkout. A local client MCP connection does not imply cloud access.
- The owner has instructions for a reusable Codex Cloud environment: Node 22, npm dependencies, Git/GitHub CLI, Playwright Chromium/system dependencies; Linux simulation/render checks and Windows CI. A published reusable environment and its selection must be verified, not assumed from a chat promise.

## 13. Durable decision register

| Decision | Origin/status | Consequence |
| --- | --- | --- |
| Factory building with enemies | Owner, current | Industrial progression drives the design |
| No cross-map XP/benefit system | Owner, explicitly rejected | Do not implement proposed metaprogression |
| Detailed realistic coastal art | Owner, repeated | No pixel/minimalist fallback; inspect actual runtime |
| Windows x64 + Linux x64 desktop product, no macOS | Owner, 25 Nov 2026 (supersedes Windows-only) | Browser tooling stays internal; Steam later |
| Internet co-op without port forwarding | Owner, 25 Nov 2026 | STUN now; TURN/Steam relay for strict NATs later |
| Patcher for Windows and Linux | Owner, 25 Nov 2026 | Steam replaces it later |
| Normal UI level numbers | Owner, current; implemented 0.20.1 | Roman numerals only if integrated physically into textures |
| Global affordability, local warehouse exports | Owner direction; implemented schema 11 | Preserve physical ownership/conservation |
| 25-swarm victory, voluntary endless | Latest recorded agent mandate | Do not skip victory or force continued play |
| Autonomous internal tuning | Owner mandate | Numeric balance is adjustable with evidence |
| Public 0.21.1 with existing patcher | Owner, 24 November 2026 | Three-part public version. New releases still require explicit permission. |
| Factorio-style mod authoring | Owner request; internal data-stage implementation | Familiar Lua/data workflow, not full API compatibility |
| Wait before implementation | Owner; expired before clock-verified resumption | Later owner pauses still take precedence |
| Shared Markdown brain | Owner, current request | Both agents maintain this file through GitHub |
| No browser: not built, tested or available in one | Owner, 28 Nov 2026 | Existing browser code/tooling left in place for now; nothing new built on it; new work in native Godot |

## 14. Shared work and decision log

### 2026-11-28 — Claude Code — owner: no browser; Godot iron deposit, ironstone rock, AgX, lower sun

- **Owner decision (28 Nov 2026, Danish, paraphrased):** browser testing and building must be removed entirely. The game must not be used, built or available in a browser. It was never meant to work in one, it is irritating that work keeps being built and tested there, and the browser base probably causes many limits on artwork. Recorded in section 3 and the decision register. Claude's answer: 0.22 is Three.js, so even inside Electron it is a web page in Chromium (WebGL2 limits, texture-unit budget, no real GI). Native Godot is the way out. Owner follow-up the same day: leave existing browser-related things as they are for now, but build nothing further on them. Earlier retirement proposal (**on hold**, steps 2–4 not authorised): (1) stop all new work and browser tests on the Three.js game now; (2) remove Playwright, `check-render-regression.mjs`, browser benchmarks and the standalone HTML output, and make the Electron build refuse to run outside the app; (3) port the simulation and gameplay to Godot; (4) retire Electron once Godot plays a full campaign.
- **Art (branch `ccr-6dd57fd4-9a8hab`), the next step named in the 25 Nov Godot entry:**
  - `IslandShape.OreStain`: the iron field has a solid core under the drills and a ragged, noise-broken edge. It is written into every terrain vertex as UV2.x.
  - `terrain.gdshader`: the stain blends into dark ironstone grit with rust mottles and wet, glossier hollows. The texture grain breaks the edge so turf survives in tufts at the rim. 9 samplers.
  - New `shaders/iron_rock.gdshader` for the outcrops: near-black triplanar ironstone (granite scan grain), rust streaks running down steep faces, caked rust in hollows, bare stone glossier than the matte crust, non-metallic. This replaces the flat orange `Surface("rust")` tint. Outcrops and pebbles are scattered by stain density: large slabs in the core, broken pieces toward the rim.
  - Lighting: ACES → **AgX** tone mapping (exposure 1.15 by day, 0.8 at dusk). The day sun drops from 48° to 30°, slightly warmer, so shadows run longer and grazing light picks out rooflines, rock and the wet ground.
- Tests, no browser: `godot/tests/IslandMath.cs` adds 5 stain checks (full core, every drill on ore, lighthouse, warehouses and smelters off the stain, fading edge, ragged edge); 10/10 pass. `test/godot-ore-light.test.mjs` (3 source checks) and `test/polyhaven-models.test.mjs` pass, 9/9. `dotnet build godot/Ironhaven.csproj` succeeds against Godot.NET.Sdk 4.4.1.
- **First real GPU frames (owner's Windows PC, RTX 5070, Godot 4.4.1 .NET Vulkan Forward+; models from Blender 5.3):** `docs/design/summer/godot-2026-11-28/` (day and dusk: overview, factory, lighthouse). Render 1 showed a near-black, burnt-looking patch with a hard edge, and the dark ironstone outcrops vanished into it. Fix: the ground becomes rust-brown earth (`iron_ground` 0.21/0.135/0.095), ironstone becomes lighter blue-grey (0.30/0.29/0.30) with brighter rust streaks, the slabs are bigger, and a faint uneven 0.35 halo bleeds into the turf. A test now requires the stone to be at least 1.5× the ground's luminance. Render 2: the outcrops read and the colour is right. **Still not good enough:** from the overview the deposit is one hard-edged blob, and the slice as a whole was rejected by the owner the same day (see the next entry).
- Windows tooling fixes: `scripts/fetch-assets.mjs` never ran its main block on Windows (hand-built `file://` URL; now `pathToFileURL`). `build_summer_harbour.py` makes its paths absolute, because Blender on Windows did not find relative texture paths. Blender 5.3 builds all 43 models with only `Material.use_nodes` deprecation warnings. Installed on the owner's PC: Git, Node LTS, .NET 8 SDK, Godot 4.4.1 .NET (portable, `%LOCALAPPDATA%\Programs\Godot-4.4.1-mono`). A full first-time setup (1 GB fetch, Blender build, Godot import) took tens of minutes; a re-render of six frames takes about 50 s.

### 2026-12-01 — Claude Code — plan item A1 done early (owner: "use the rest of the quota")

- Difficulties are shown as **Relaxed / Standard / Veteran**; the enum keeps Easy/Normal/Hard for save compatibility.
- Veteran prep is 240 s (= Standard), per the owner backlog.
- The next swarm's countdown runs only while no hostiles are on the island, so a long fight no longer eats rebuild time.
- The first Abyss Walkers have 60 % health before swarm 10.
- SimChecks 209/0, node 43/43.
- **Balance consequence:** the bot now also wins Veteran, so Veteran needs more pressure. This is noted in `BETA_PLAN.md` for after the hand test.
- **Phase 0 hand play could not start today.** The computer-use app resolver did not find the Godot window, even after adding a user Start-menu shortcut "Ironhaven Dev"; details are in the BETA_PLAN work log.

### 2026-12-01 — Claude Code — beta plan; execution scheduled for Wed 2 Dec 06:05

- **Owner, at 88 % of the usage limit:** "keep track of all things and ideas, and first start to execute them on Wednesday at 6:05 AM ... make the game ready for a beta test, not just a preview ... still only log your process."
- **Then:** "the game's current state is literally unplayable and unfun."
- `docs/plans/BETA_PLAN.md` holds:
  - the beta exit criteria;
  - **Phase 0: playable and fun first.** Play by hand on the PC and log every pain point. Diagnose pacing, costs, building friction, feedback/sound, combat, clarity and camera. Fix the top 5, then replay.
  - Phase A: difficulty rename, belt route preview, copy/paste, move with packing, one-transaction group upgrade, undo, overlays, barricade rows. Acceptance test included.
  - Phase B: sound/music, settings pages, save slots/autosave/checkpoints, Continue endlessly, field training, diagnostics, defence/light items, quality pass, internal beta build and tester guide.
  - Phase C: storage ownership, dispatch hub, industrial depth, harbour projects, co-op, modding, Steam.
  - Research notes on Factorio and They Are Billions, and a work log.
- A one-time local scheduled task (`ironhaven-beta-start`) starts a Claude session on the owner's PC at 2026-12-02 06:05. It runs when the Claude app is open, or at the next launch if it is closed.
- Nothing of phases 0/A/B is implemented yet.

### 2026-12-01 — Owner backlog from a ChatGPT summary (owner: "take only the relevant parts not already discussed")

- Source: the owner pasted a ChatGPT brief built from SHARED_CONTEXT @4fa0057, releases.js and the old docs. Only items **new relative to this session's decisions** are kept here. Already decided or done items are not repeated: title screen, difficulty selector, new colony from nothing, box/Shift selection, group pause/repair/dismantle, belt bridges, connected barricades, 3 s repair rule, animated hostiles, sound later.
- **Standing rules restated by the owner:**
  - No public release or patcher promotion without the owner's explicit word.
  - Internal builds carry the source commit, a build id and test artefacts.
  - Godot preview keeps its own version track; preview 0.2.x and the old public 0.22.x are different tracks.
  - Re-create from scratch: no copying or translating old JavaScript/Three.js/Electron code, CSS, shaders or assets.
  - Report in Danish.
  - Platform: the latest documented desktop decision is Windows x64 + Linux x64 (it superseded Windows-only for the old game; CLAUDE.md still says Windows-only; the preview already ships both).
- **First delivery (building tools and difficulty), new specifics:**
  - Difficulties named **Relaxed / Standard / Veteran**, data-driven and saved with the world.
    - Veteran has **at least Standard's prep time**. The current Hard has less (180 s vs 240 s) and must change.
    - Old Standard reference: 120 s to the first swarm, and **110 s counted from the end of a fight** to the next swarm.
    - The **first Abyss Walker is milder**; later walkers are tested separately.
  - Selection: no conflict with belt drag, placement, pan or UI panels; show how many are selected.
  - **Copy/paste (Ctrl+C / Ctrl+V):**
    - keeps relative positions, types, directions and machine settings (pause, dispatch);
    - never copies materials, ammunition or buffers;
    - shows the **total price and what is missing**, marks invalid tiles;
    - places **all or nothing**: a rejection leaves world and stock intact.
  - **Move group (M / Move):**
    - a move preview; buildings keep identity, level, state and settings;
    - validates terrain, deposits, bounds and other buildings, also where the old and new areas overlap; an invalid plan is rejected;
    - **Shift-confirm packs the invalid ones into an inventory** (e.g. a miner moved off its deposit), with no duplication;
    - **recently attacked buildings cannot be moved or dismantled**, and the lighthouse cannot be moved under attack.
  - **Group upgrade:** U upgrades one building or a group of the same type in **one transaction with the total price**, and says exactly why a refusal happened.
  - **Belts:**
    - a full route preview before building;
    - **R / Shift+R turn the route while dragging**;
    - a rejected route places nothing and turns no existing belt;
    - ends join, and corners and merges show direction.
  - Barricades can be placed in rows.
  - **Turret range and sawmill work area** are shown while placing.
  - **Acceptance test:**
    - one colony per difficulty, saved and reloaded;
    - copy a mixed factory and paste it legally, then with too few materials, then over a blocked spot;
    - move an area across its own old place; move a miner off its deposit and use the Shift flow;
    - upgrade and dismantle a group;
    - try the build and selection keys during an attack and with a dialog open.
- **Later deliveries** (not discussed before; order as the brief gives it):
  - **Factory, storage and logistics:**
    - Sawmill with a rotatable output that can ship wood on belts.
    - Output blocking never discards goods.
    - Machines' Send/Receive settings let compatible neighbours share output.
    - **Shared storage with physical ownership**: a warehouse's physical stock is a subset of the colony stock, its output draws only its own goods (with an export reserve), and the UI shows one shared capacity plus local fill. A forward-facing warehouse output can feed one item or a neighbour's recipe.
    - **Dispatch hub**: in 1, straight 2, left 3, right 4 relative to its rotation; quotas, 0 = off, even split, filters, buffer, clear blocked behaviour. Shown connections. Not the old transfer relay or the "Machine/Forward/Return" wording.
    - **Diagnostics**:
      - I opens a report (stock, measured production, possible demand, net per minute) and B shows bottlenecks;
      - the inspector explains missing input, full output, no power, ammunition and the next upgrade gain;
      - previews show illustrated materials and exact shortfalls;
      - **Find turret** on an ammo warning.
    - **Industrial depth**: ore press, coal finery, precision bearings, marine generator; harbour chain crusher → aggregate → refractory bricks; coal → coke; concentrate/coke/copper → marine alloy; wood/coal → resin → cables / hull panels; hydraulics → freight frames; switchgear; Harbor Equipment. Watch switchgear starving the component factory: measure with fixed dispatch, not automatic storage rotation.
    - **Harbour projects** at the lighthouse: Harbor Grid (fuel-free power), Dock Depot (storage), Resupply Shipment (repeatable coal/copper import after unlock), data-driven and saved. Also reinforced breakwaters, signal masts and Coast Watch towers. Projects can be finished after the victory.
  - **Campaign:**
    - After swarm 25, a victory screen with an active **Continue endlessly** choice: the same colony, keeping the victory, with no final swarm number, and meaningful endless goals.
    - Hostiles **route around trees**.
    - Industry threats are told apart from Core Hunters.
    - The incoming-attack panel shows direction, time, hostiles and current/next round bonuses.
    - Species roster includes **Fog Spitter** (missing in Godot).
  - **Light:**
    - beam direction on the minimap and a clear **Resume auto light**;
    - light can slow, reveal armour and help turrets acquire targets, per species;
    - lamps keep power use, vulnerability and enemy reactions;
    - light must not pin a swarm forever or scatter it so every flank needs defence from wave 1.
  - **Defence:**
    - Pulse needs power and ammunition.
    - Show generation, load and reserve separately.
    - Levels and milestones must matter, so one maxed turret cannot carry the campaign (historic 30 turret / 21 belt levels are a reference, not locked numbers).
    - Measure the threat curve before tuning.
  - **Presentation:**
    - Readability wins over material realism.
    - Mineable tiles visible while placing.
    - Plain numbers in the UI (Roman numerals only on physical signs).
    - Movable, minimisable, closable, restorable panels (inspector, map, colony) with layout reset.
    - **Grouped Escape pages**: Save & load, Settings, Multiplayer, Colony tools, Help.
    - Reducible UI motion.
    - A skippable **Loeth Studios intro** (needs a Godot-native version).
  - **Saves:**
    - versioned schema;
    - separate **autosaves**, **rolling pre-swarm checkpoints**, retry with prep time;
    - native **backup import/export**;
    - save training step, dispatch programs, projects, difficulty and victory/endless state.
    - Old Electron worlds only by a separate validated migration, if the owner asks.
  - **Field Training**: a skippable in-world tutorial building working iron and gear lines, defence, light and transport, with a countdown that leaves room to learn. Separate device settings (graphics, window) from portable preferences.
  - **Co-op up to 4** (host-authoritative, invitation without port forwarding, validated across networks). **Modding**: a bounded Godot-native data stage with a documented API and an example mod, only if prioritised; no Factorio-compatibility or Workshop promises. Steam features only when verified.
  - **Testing practice:**
    - about 35 parallel automated runs over strategies, difficulties and seeds, with holdouts;
    - include a win at 25, a voluntary continuation, and a weak single-turret control;
    - use earned resources and normal commands; mark fixtures;
    - store raw data, comparison and a short report on GitHub; report defeats and time limits;
    - visual changes come with in-game captures from the relevant build; GPU times measure finished frames.

### 2026-12-01 — Claude Code — a real game: title screen, difficulty, a new colony from nothing, multi-select

- **Owner, after seeing the patcher:**
  - "No no no. I can't put anyone on this. The game is completely broken. Why do you start with a whole area built and upgraded? Why is there no start menu before you play? Why is there no difficulty selector? Make the game practically almost releasable on Steam."
  - Then: "You also can't mark things and multitask."
  - **Decision:** nobody is sent to the patcher until the game holds up.
  - The patcher fixes stay pushed: Godot only, preview tags read correctly. The interrupted `preview-patcher-v0.2.2b` run attached the fixed patcher to preview-v0.2.2; no one was pointed at it.
- **Difficulty and new game (`ColonySim`):**
  - `Difficulty` Easy / Normal / Hard (`Rules`: starting wood / plates / gears, prep time, swarm interval, swarm health / count / damage, starting sentries).
    - Easy: 320/300/40, 300 s, 150 s, ×.7/.75/.7, 4 sentries.
    - Normal: 250/220/30, 240 s, 120 s, ×1, 2 sentries.
    - Hard: 210/190/25, 180 s, 105 s, ×1.2/1.1/1.15, 1 sentry.
  - `StartNew(level)` builds the lighthouse and the difficulty's sentries; nothing else. The difficulty is saved.
  - `SeedFromLayout` (the hero-test factory) remains for review captures, the benchmark and some tests only.
- **Scripted player from nothing:** `Playthrough.Opening()`:
  - sawmill;
  - a drill → belt → smelter → belt into the lighthouse, and a second drill with its own smelter;
  - an assembler backed onto the lighthouse, sending gears round a belt home.
  - Then the plan. The bot now always pauses overstocked machines (cap min(600, capacity/5); the max test keeps 1500), and grows production lines while it waits over 60 s for materials.
  - A second, looser pause rule inside Economy undid the first every second; removed.
  - **Headless results from a new game:** Easy won, Normal won (both with the lighthouse untouched), Hard lost at swarm 13. The tests require Easy and Normal to be won; Hard is reported only.
- **Title screen (`HudTitle.cs`):**
  - On a plain launch, the title stands over a fresh colony (clock stopped, camera drifting): Continue (when a save exists), New game → Easy / Normal / Hard cards saying what changes, Settings, Quit. Version in the corner.
  - Start reloads the scene into `StartNew(level)`. The Esc menu gains Main menu, and Restart starts a new game at the same difficulty.
  - End of game: a panel under the banner with difficulty, swarms and time, plus Try again / Main menu / Quit.
  - Tooling flags (`--autoplay`, `--uitest`, shots; `--difficulty=`) start a new game directly, without the title.
- **Multi-select (`Selection.cs`, `HudGroup.cs`):**
  - A left drag draws a box and selects every building whose middle lies inside it (belts and bridges too). Shift-click adds or removes one. Rings mark every member.
  - The group panel lists members by type (paused and damaged counts) and the total price of one upgrade each.
  - Group actions: Upgrade all (cheapest first, as far as stock allows), Pause/resume all, Repair all, Dismantle all, Clear. U / P / Q / Esc act on the group.
- **Small faults fixed by eye:** confirmation messages showed in red like errors; now only errors are red. The title's Back button was full width.
- **Evidence:**
  - SimChecks 203 ok / 0 failed (new: per-difficulty start contents, difficulty saved, Easy/Normal new-game wins).
  - Node 42/42.
  - In-game `--uitest` 27/27.
  - Game captures: `--title-shot` (title and difficulty pages), `--start-shot` (first view of a new game), `--select-shot` (box, group panel, Upgrade all → 22 upgraded).
- **Steam-readiness checklist** (proposal, ordered; done items marked):
  - Done:
    - title screen;
    - difficulty;
    - new game from nothing;
    - win/lose screens with retry;
    - multi-select;
    - save/load (one slot);
    - settings (display, vsync, quality);
    - help page;
    - pause and speed.
  - Missing for a first public playtest:
    1. ~~Onboarding~~ **done (1 Dec 2026):**
       - `Objectives.cs`: 8 goals read from the colony (Cut wood, Mine iron ore, Belt the ore to a smelter, Bring plates home, Make gears, Arm the approach, Hold the first swarm, Grow the harbour), each with the key and card to use.
       - `HudGoals.cs` shows a FIRST STEPS panel under the swarm panel, with Hide. It appears in player games only.
       - Tests: a new game starts at goal 1; the bot's opening meets 7 within 8 minutes; a won game meets all 8. SimChecks 206/0.
       - Still missing: on-map highlights (arrows to the ore field and trees).
    2. **Sound and music:** none at all today. CC0 effects for buildings, belts, guns and hostiles, plus ambient sea/wind and a calm/swarm music pair.
    3. **Settings:** audio volumes, resolution / window, UI scale, key rebinding, camera edge-pan and speed.
    4. **Save slots and autosave;** a confirmation before overwriting or quitting.
    5. **Build tools:** copy/paste of buildings, undo of the last build, belt drag with automatic corners, ghost of the bridge span while placing.
    6. **Balance:** a human playtest of Easy, Normal and Hard; Hard must be beatable by a good player.
    7. **Performance at 300+ hostiles** (vertex-animation fallback per the art bible).
    8. **Steam integration** (Steamworks: achievements, cloud saves, overlay), store page art (capsule images, screenshots, trailer), credits / licence screen, crash log.
  - **Owner approval needed** for Steamworks, any paid assets and the store page.

### 2026-11-30 — Claude Code — preview 0.2.2 released to the patcher (owner: "Yes, release 0.2.2")

- The owner approved the release in chat. godot/preview-version.json 0.2.2. PREVIEW_NOTES.md lists the new content: animated monsters, damage numbers and health bars, belt bridges, connected barricades, detailed turrets, sharper rendering, swarm performance, and the 3 s repair rule.
- Tag preview-v0.2.2 on branch ccr-6dd57fd4-9a8hab, built by elease-preview.yml (Linux CI with Blender 4.3.2; first CI build of the rigged creatures, turret details and texture-import step).
- **Verified 30 Nov 2026:**
  - Run 46457135528 succeeded: preview and patcher jobs both green.
  - Release Ironhaven Godot preview 0.2.2 (playtest) (prerelease) carries the Windows zip (844 MB), the Linux tar (836 MB), both manifests and Ironhaven-Patcher.exe (24 KB, same as 0.2.1).
  - previews/channel.json on main = preview-v0.2.2.
  - Direct link: https://github.com/Guffy-dk/Ironhaven/releases/download/preview-v0.2.2/Ironhaven-Patcher.exe
  - Not yet installed and played through the patcher on the owner's PC.
- **1 Dec 2026, owner: "patcher is still old game only?" / "there is no button"** (screenshot of the just-downloaded patcher).
  - Cause: the 446 px title label is added first, so it sits on top and covered the Godot preview › button. This was true since the button was added; 0.2.1's patcher had the same bug.
  - Fix: the title is now 290 px wide and the button is brought to front. A node test guards it.
  - Verified on the PC from a local build's window render: the button shows top right.
  - Republished by tag preview-patcher-v0.2.2 (elease-preview-patcher.yml, attaches with --clobber to preview-v0.2.2).
  - **Owner, same night: "old should be hidden and only new godot".** The patcher now offers only the Godot game: preview channel from the start, no channel switch. The old Electron installs stay on disk untouched, and the Game channel code remains in Updates.cs unused by the GUI.
  - **Second bug found while testing on the PC:** both GUIs (Windows Program.cs and LinuxPatcher.cs) parsed the release metadata with the Game channel (FromJson(json)). Every preview-v tag was rejected as missing valid download verification metadata, so the Windows patcher could never have installed a Godot preview, button or not. The CI check (linux/tests --preview) passes the channel itself and never caught it.
  - Fix: GameUpdates.Latest() parses with the channel, and both GUIs use it. A node test guards this.
  - Verified on the PC: a local build of the patcher window shows Version 0.2.2 is ready to install (844 MB). Patcher unit tests pass.
  - Republished by tag preview-patcher-v0.2.2b.

### 2026-11-29 — Claude Code — combat you can see, a bot that plays to win, and fps under big swarms

- **Owner, watching the bot play preview 0.2.1 on the PC:**
  - "No attack animations from any of the monsters. No damage numbers or anything combat related. One monster seems to fly and no mobs have animations."
  - "Why is no proper production built to get more defence?"
  - The real-time run with the old max-goal bot was lost at swarm 14 after 1621 s.
- Then, during the session: "Buildings must not be repaired while being damaged; no damage taken within 3 seconds". Then "the damage text is far too big". Then "run the game, notice lots of small faults and fix them; such small annoying changes you must find yourself, look with human eyes". That last one is saved in the auto-memory as a working rule.
- **Cause of the missing animations (verified):** `build_summer_harbour.py creatures()` exported only the body mesh of all four species. The preview therefore had no skeleton at all, not even the runner's. The Drowned and Walker are authored as parts (body + leg + arm placed at 0.22 sockets), so their GLBs were a legless torso hanging 0.75 m / 0.46 m in the air.
- **Rigs and animations:**
  - `rig_shore_runner.py` now takes `runner|guard`.
  - New `rig_assembled_hostile.py` assembles the Drowned and the Walker from their parts at the 0.22 sockets. It builds root/body/upper/lower bones per limb, skins each part rigidly, and keyframes walk/attack/hit/death about world axes. It decimates to a 9k-face budget (walker 59.5k → 9.5k vertices).
  - `creatures()` runs the rig scripts, so CI builds rigged models.
  - Verified in Blender pose renders and in game frames.
- **Combat presentation (`CombatView.cs`, `shaders/healthbar.gdshader`):**
  - `ColonySim` emits combat events (HostileHit, BuildingHit, HostileDied, BuildingFell; capped at 2000 when nobody takes them).
  - Damage numbers are Label3D, fixed screen size and small after owner feedback. They are summed per target per 0.25 s and stagger instead of covering each other: pale gold on hostiles, red on buildings.
  - Billboard health bars over wounded hostiles and damaged buildings.
  - A hit hostile flinches ("hit"). A dying one plays "death", lies a moment and sinks (max 40 corpses).
  - Drowned scale 2.2 → 1.5 now that the model is whole.
- **Repair waits for calm:** `ColonySim.RepairCalm = 3`. `Building.LastHit` is set by every blow, and `Repair` returns "Under attack: repair 3 s after the last hit" without charging.
- **Bot that plays to win (`Playthrough.Survive`, now the default for `--autoplay`; `--autoplay-goal=max` keeps the max-level test).** Each check, in priority order:
  1. Power: wood generators whenever load > 85 % of supply. In the real run power sat at 276/581, so every turret fired at half rate.
  2. Core ring of guns around the lighthouse that grows with the swarms. In the earlier run the starting sentries were gone by swarm 23.
  3. Cover: a gun beside any building under attack that no gun reaches. Two runners had chewed a far warehouse from swarm 6 to swarm 11.
  4. Front battery: guns on the next swarm's approach just outside the outermost buildings, sized to the swarm's health/28 s, with a barricade line and a lamp.
  5. Economy: timber, gear, iron, steel, copper and circuit lines, upgraded to level 9.
  6. Reinforce: the approach after next, then turret upgrades from surplus.
- **Performance, root cause (verified):**
  - `Lit()` looped every building for every hostile each step and again inside every turret's target search. `Find(id)` was a linear search per hostile per step.
  - At swarm 12+ the 4× game fell to 1–6 fps.
  - Now a lamp list is rebuilt with the power each step, `Hostile.IsLit` is computed once per step, and buildings are indexed by id.
  - The full 47-minute headless campaign went from about 4 min to 5 s of CPU, with an identical outcome.
  - Only the first 30 hostiles cast shadows.
- **Small faults found by looking at frames:**
  - The top bar said "0.1 PREVIEW" on 0.2.1; it now reads `preview-version.json`, which is shipped in the export.
  - Barricade rows carried a yellow level badge each; walls have none now.
  - The autoplay camera now follows the fight at zoom 9 instead of the first hostile at zoom 16.
- **Evidence:**
  - Headless campaign with groves (`SimChecks`): **won all 25 swarms**, lighthouse at 5000 HP, 279 turrets, 17 lines, power 1500/1214.
  - New checks: combat events, a building blow event, repair refused under attack / refused at 2 s / allowed after 3 s, and the campaign won with ≥ 20 turrets and ≥ 6 lines.
  - Node source tests 35/35 at that point; 37/37 with the checks below.
  - Real-time run on the PC (4×, new build): fps held 79–108 through swarm 10 with up to 45 hostiles. Previously it was 9 at the same point. It was stopped at swarm 10 to test the next changes; a full real-time campaign with all fixes has not been run.
- **30 Nov 2026, same session, owner requests:**
  - **"Walls look hideous and do not look connected."** New `Walls.cs`: each barricade is a post plus a run toward every neighbouring barricade, diagonals included unless a straight neighbour closes the corner. Neighbours rebuild on add and remove. Eras follow the level: weathered-pine palisade with tarred rails on a stone footing (1–4), granite with a brick cap (5–8), cast concrete (9–11). Verified in a game frame (level 1).
  - **"Everything looks blurry, make it much sharper."** Causes found and fixed:
    - FXAA was on (`screen_space_aa=1` → 0; MSAA 4× stays).
    - Anisotropic filtering was 4× (now 16×).
    - The scanned material textures were imported without mipmaps or VRAM compression, because they are loaded from code and Godot never detects them as 3D. New `scripts/texture-imports.mjs` writes BPTC high-quality + mipmaps (normal maps as normal maps); `build-godot-preview.sh` runs it before import.
    - Mesh LOD threshold is now 0.25 px.
    - Day fog 0.004 → 0.0015, day glow 0.35 → 0.2, contrast 1.04 → 1.08, sun shadow blur 1.2 → 0.6.
    - Not yet judged side by side by the owner.
  - **Belt bridges, implemented (30 Nov 2026, after the owner approved the turret pass with "Good, carry on"):**
    - New kind ridge (Role.Belt, 1×1, Logistics bar, icon ui/icons/bridge.svg). ColonySim.LinkBridges pairs each bridge with the first bridge in line ahead facing the same way within BridgeReach = 4 + (level − 1) / 4 tiles (4 → 9). An off-ramp is never also an on-ramp.
    - A paired on-ramp's belt runs across the whole span (pos 0..1 over Span tiles, speed and spacing scaled) and hands its cargo to the off-ramp. Anything may stand on the tiles between. An unpaired bridge is an ordinary belt. Pairs are relinked on build, remove, rotate and upgrade, and come back after save/load.
    - View (Bridges.cs): ramp up, deck at 1.25 on trestle legs with braces, ramp down; cargo follows the ramps and deck. Unpaired, it is drawn as a belt with a stub. Placing one says whether it paired and how far.
    - The scripted player now carries its timber over a bridge pair (warehouse first: wood on a bridge with no end would wait) and upgrades and maxes the bridge too.
    - Tests: 7 new sim checks (pairing, crossing over a barricade and a belt, the belt beneath keeps its cargo, reach, upgrade reach, unpairing, save/load). SimChecks 197/0; node 39/39.
    - Captured in game with --bridge-shot=DIR (default and close zoom, HUD on). Not yet tried by the owner with the mouse.
  - **Belt layout ("very hard to make large builds"):**
    - Owner: overground is a new concept and less taken from Factorio; underground is probably best for gameplay.
    - **Decision (Claude, within the owner's delegation):** overground belt bridges with underground-belt rules (an on-ramp and an off-ramp a few tiles apart, anything may stand beneath), raised and open so what lies below stays readable.
    - **Not started.**
  - **Model detail pass:**
    - Owner: "sharper and add many small details on every model"; then "a high-res image of each model separately", "transparent", "only turrets", "close-up", "wasn't it easier from the Blender model?".
    - New `scripts/blender/render_model_sheet.py` renders a game GLB in Cycles at any size, transparent, with a shadow catcher, the game's library materials (materials.json over assets-cache textures) and a three-quarter view from above.
    - The 12 turret renders (4 types × levels 1/5/9, 2048 px) are in `docs/design/models/turrets-blender/`.
    - Owner plan: ChatGPT paints detail over each render into `docs/design/models/turrets-detailed/` (same file names, same form and camera, matching the art bible). Claude then adds those small details to the Blender turret models without changing their overall form.
    - Also added: `--model-sheet=DIR` and `--model-shots=DIR` in-game capture modes (HUD-less, transparent) used on the way. The Blender path replaced them for references.
    - Seen in the renders: the pulse turret's dish floats loose beside its column, and the turret head is identical across eras (only the base ring changes). Both are for the detail pass.
  - **Turret detail pass done (30 Nov 2026):**
    - The owner brought back ChatGPT's 12 detail paintings, a 13-page guide (PDF) and a CSV of 135 details (position, relative size, palette colour, count). They are stored in `docs/design/models/turrets-detailed/`.
    - Modelled in `build_summer_harbour.py` for all 11 levels of all four turrets: `turret_details` → `ring_wear` per era (straps, spike heads, zinc repair straps, repair plates with bolts, casting recesses, lifting loops, lichen, salt runs, tar/mud bands) plus `sentry_details` / `gun_details` / `mortar_details` / `pulse_details` (lids, hinges, pulls, lap straps and rivets, collars, inspection doors, shield rivets, pedestal bands, deck bolts, oil pool, shell caps and keeper strap, flange).
    - The mortar tube is bored hollow with soot inside; its soot disc had read as a lid.
    - The pulse turret's dish now hangs on a yoke and brace with a pivot, a flex lead to a gland, ribs and a rim, and a zinc emitter sleeve.
    - Material changes: wear colours are flat materials from the guide's hex codes; era III parapets use a new library `weathered-concrete` (darker); shells are dark cased timber; copper is less orange.
    - Renders of the result are in `docs/design/models/turrets-modelled/`. Checked in game frames: the details read at close zoom and stay quiet at play zoom.
    - Also fixed: `render_model_sheet.py` used the wrong Mix-node sockets in Blender 5, so library tints were missing from the reference renders. This was render-only; the game applies tints in its shader.
    - New `turrets` build step for quick turret iterations. Node tests 38/38.
    - Open: the owner has not reviewed the modelled result yet.

### 2026-11-29 — Claude Code — iron ore plain to see, and named (owner feedback on the hero test)

- **Owner:** "It is still a little hard to see with the naked eye that there is ore, and what kind." Diagnosis from the in-game shots: the field read as rust-red mud, and the outcrops shared its hue. Nothing said "loose ore" or "iron", and the belt ore (orange balls) did not match the field.
- **Loose ore (verified in captures):** `Bedrock.OreLump` builds an angular, flat-faceted lump in 4 instanced variants. `ScatterOreLumps` lays about 900 lumps in drifts, dense and coarse in the core and sparse toward the rim, clear of machines and belts. The new `shaders/iron_ore.gdshader` gives blue-grey metallic magnetite/hematite with glittering specular-hematite flakes (per-cell tilted normals and low roughness) and only slight red powder. Pass 1 used heavy powder on the upper faces and read as red confetti from the game camera; pass 2 uses bare steel-grey lumps. The ore belts now carry the same lumps in the same material, so what the drills hand over is visibly what lies in the field.
- **Naming the ore (verified in captures):**
  - New pure `Deposits.At(x, z)` reports the ore, its rock and its richness (Rich/Medium/Thin from the stain), and which machine mines it.
  - Hovering open ore ground shows a riveted readout beside the cursor: IRON ORE · banded ironstone · RICH DEPOSIT · Mine with Iron drill. It does not show over buildings.
  - The minimap paints the deposit rust-orange (`Hud.OreMap`), and its legend gains "● IRON ORE".
  - Amounts wait for the simulation.
- Evidence: `docs/design/hero/ore-final/` (deposit-hover, drills, close, etc.; 1080p through the game camera with the HUD). Tests: `godot/tests` 50/50 (3 new readout checks); Node Godot tests 19/19 (1 new). Benchmark (RTX 5070, 200 runners): default zoom 80 fps mean / 72 fps 1%-low; zoom 48: 82 / 55, unchanged.
- Open: the deposit is still small on the island-wide minimap. **Proposal:** a Factorio-style resource overlay while placing a drill, for the simulation.

### 2026-11-29 — Claude Code — preview 0.2.1: every menu and HUD button works

- **Owner (29 Nov 2026):** "Do all menu buttons, settings etc. work?"
  - Claude's answer: no. ☰, ?, ♪, Auto light, Aim light, SOLO, Details, Colony details and the panels' –/× did nothing; there was no menu, no settings and no way to quit except Alt+F4; Save said "later".
  - The owner replied "fix it asap and release to the patcher", then "don't spend so much time on failing things if testing directly on the PC is more efficient". That is saved as a working rule in the auto-memory. The owner was away from the PC and could not approve computer-use dialogs, so the checks ran through an automated in-game click test.
- **Implemented:**
  - **Esc / ☰ menu**, which pauses the game: Resume, Save game, Load game (disabled without a save), Restart, Settings, Help, Quit to desktop.
  - **Settings**, remembered in `user://settings.cfg`: Display full screen or window, VSync on or off, Graphics High, Medium (no SDFGI) or Low (no SDFGI, volumetric fog or SSAO, sharp shadows, 77 % 3D scale).
  - **Save and load**, one slot `user://save.json`: `ColonySim.Save()/Load()` restores buildings with level, health, held inputs, outputs, belt cargo and fuel, plus stock, swarm state and hostiles. Load rebuilds the scene from the save.
  - **Help** (?, F1): controls and goal.
  - **Light:** Auto light toggles the beam following the swarm; L or Aim light points it at the cursor (`ColonySim.AimBeam`).
  - Removed buttons that did nothing (♪ until there is sound, SOLO until multiplayer, Details, Colony details, the panels' –/×).
- **Bugs found by the click test and fixed:**
  1. The menu (and the victory banner and notice) sat around the screen's top-left corner, half off screen, because `SetAnchorsPreset(Center)` did not centre them. They now use explicit centre anchors.
  2. "Load" was disabled after a load, because save detection only ran with the player settings. It now runs always.
- **Verified:**
  - `--uitest`: 27/27, clicking every menu, settings, help, light, pause, speed, Call swarm and tab button through the real GUI. Save then load restores swarm 1, 115 buildings and 14 hostiles, and Quit to desktop closes the game (exit 0). No errors in the log.
  - `--uitest-display`: the Display button switches to full screen and back.
  - Note: after a full-screen switch Godot ignores synthetic clicks until the real cursor enters the window, so that switch is tested on its own.
  - `godot/tests` 180/180 (new: save/load round trip including belt cargo, beam aim and auto); Node 33/33.
- Released as `preview-v0.2.1` (tag push; see the release entry).

### 2026-11-29 — Claude Code — the max test plays like a player: more production lines, from 227 to 84 minutes

- **Owner (29 Nov 2026):** "The test is to make sure it is possible to make all components and that everything works. Build more factories and production lines in the scripted gameplay if it takes 12 hours to run. That is excessive."
- **Scripted player** (`Playthrough.cs`, test only; the game rules are unchanged). Timings are simulated minutes to max every type, each change verified by the test:
  1. **Expansion:** before the climb it lays out 15 extra lines as plain rows, each part touching the next, no belts. Mine lines: drill → smelter → warehouse, five on iron and two on copper. Shop lines: warehouse → machine → warehouse, the machine drawing from the warehouse at its back; six steel, two circuit and one gear line. It finds room itself: mine lines on at least 5 deposit tiles, shop lines on free ground south of the colony, all under the player's placement rules. One iron line found no room on the field. **227 → 148 min.**
  2. **Line upgrades:** every line machine goes to level 6 (2.25× for mines and smelters, before components are needed). **148 → 119 min.**
  3. **Stock management:** machines whose product has more than 1500 in storage are paused, and resumed when it drops (smelters always run). Before this, steel, gears and components filled to 8000 while plates ran dry. **119 → 84 min.**
- **Verified:** all 21 types at max in **84 simulated minutes**, no resource below zero. New checks: at least 12 lines built (15 were), and max within two hours of play. `godot/tests` 174/174 (the whole run about 1 minute), Node 32/32.

### 2026-11-29 — Claude Code — test: one building of every type to max level

- **Owner (29 Nov 2026):** "The goal is to reach max level on at least one building of each type, since that takes the late-game components." The owner clarified this is a goal for the test.
- **Cost overview** (`godot/tests/MaxCost.cs`, printed by the test run): taking one building of each of the 21 types to its top level costs about 27,800 wood, 84,600 plates, 8,400 gears, 12,000 steel, 5,900 circuits and 820 components. The largest single price is 4,174 plates (component factory to 11), more than the starting per-resource capacity.
- **Scripted player, max phase** (`Playthrough.MaxGoal`):
  - After the plan, it climbs one type at a time to max, production first, using the highest-level building of each type.
  - It builds an extra warehouse whenever a price exceeds capacity.
  - It first maxes the copper street's smelter: in the first attempt copper held at 2 per second and the component factory took nine simulated hours; pulse turret and barricade never got there in 12 h.
  - `--autoplay` now pursues the same goal.
- **Verified (headless test, peaceful):**
  - All 21 types reach max (belts 21, the rest 11) in 227 simulated minutes, with no resource below zero. The test takes about 80 s.
  - Order reached: production at 15–28 min, component factory at 143 min, coal and power at 165–188 min, defence by 227 min.
  - At the end steel is the bottleneck: one foundry feeds a component factory that wants about 11 steel per second.
- Tests: `godot/tests` 172/172 (22 new: one check per type plus the stock check); Node 32/32. The game code is unchanged, so `preview-v0.2.0` stays the playtest build.
- **Not tested:** the max climb with swarms on, or by a person; whether 3¾ hours to max everything is the right pace (a balance question for the owner and playtesters).

### 2026-11-29 — Claude Code — the whole game playable in Godot, tested by a scripted player, released to the patcher

- **Owner request (29 Nov 2026, Danish, summarised):**
  - The game runs at 60 ticks per second. Multiplayer can wait.
  - Everything is uploaded to GitHub and released to a patcher so friends can playtest.
  - Claude runs the game three times itself and checks it is playable, good to look at and free of errors, with full control of the owner's PC for real-time tests. Gameplay tests must show that every part of the game is possible.
  - Every building type has at least one full upgrade. Every material can run on belts. Every resource can be obtained and used. Resources never go negative. Belt speed and animation match, so belts look smooth. Nothing over-complicated.
- **Owner decision recorded:** this request is the explicit release request for the **Godot preview channel** (pre-release `preview-v0.2.0`, never "latest"). The Electron game's releases and version are untouched.
- **Simulation (`godot/scripts/ColonySim.cs`, rewritten; verified by tests):**
  - 60 ticks per second. Every 0.22 building in the build bar works: iron drill, copper drill, coal mine, sawmill, smelter (iron and copper), assembler, steel foundry, circuit assembler, component factory, warehouse, belt (21 levels), splitter, generator (wood), coal generator, lamp, sentry, gun turret (gears as ammo, 16 shots per gear), mortar (splash), pulse turret, barricade. Repair and dismantle work too.
  - New deposits: copper (malachite schist, north-east) and coal (south), in `IslandShape`. The terrain, the placement grid, loose lumps and the hover readout show them.
  - Power: the lighthouse plus generators burning from storage. A shortfall slows everything that uses power.
  - Swarms (0.22 sizes and health): 120 s to prepare, then a swarm every 110 s, each from another side. Hostiles land on the shore, go for the nearest industry or the lighthouse and attack what stands in their way. Light from the beam and from lamps slows them. Clearing swarm 25 wins; losing the lighthouse loses the colony.
  - **Rule changes, found by the scripted player:**
    1. Storage capacity is **per resource**: plates and gears filled one shared total and locked copper and steel out.
    2. A machine whose back touches a warehouse or the lighthouse draws its inputs from shared storage (0.22 recipe feed), always **leaving 100 of each resource** for building. A component factory otherwise ate every gear and steel.
    3. After real-time run 1 the colony fell at swarm 2. The **lighthouse now gives 60 power and has 5000 HP** (it was 18 and 2400), and the start has **eight sentries**, four of them around the lighthouse.
  - Every spend checks first, so stock never goes negative.
- **Scripted player (`godot/scripts/Playthrough.cs`):**
  - From the starting colony it plays like a person through ordinary commands:
    1. A timber yard at a real grove, then the copper street (copper drill → smelter → splitter → warehouse → circuit assembler → warehouse → steel foundry → warehouse → component factory → warehouse).
    2. The coal yard with a coal generator, and defence of every type.
    3. One upgrade of every building type, repairs, a sentry at each new area, then more gun turrets on rings around the lighthouse.
  - The headless tests run it. `--autoplay=SECONDS --speed=N --autoplay-shots=DIR` runs it in the real game in real time.
- **Presentation (`SimView.cs` and others):**
  - Hostiles (the rigged Shore Runner walks and attacks) and turrets that turn to their target and fire tracers.
  - The beam follows the swarm side.
  - Belt ribs move at the simulated speed of each belt's level (`belt.gdshader`, global `belt_time`, so pause and speed match). Cargo is drawn for every item.
  - HUD: real power, swarm countdown and contact, Call swarm, pause and 1×/2×/4×, a victory or defeat banner. The build cards are generated from the simulation's content.
  - New models in all 11 levels (era + count): copper drill, coal mine, steel foundry (converters), circuit assembler (lit clerestory, cable drums), component factory (5×5, gantry, ventilators), generator and coal generator (boilers), splitter, four turrets and the barricade. The lamp uses the scanned street lamp.
- **Size fix:** building models no longer embed textures. Blender writes `materials.json` and Godot builds shared materials (`SurfaceLibrary.cs`, `surface.gdshader`). Building GLBs went from about 1.8 GB to 34 MB, and the Windows export is 979 MB (`Ironhaven.exe` plus pack). Unused scanned models are excluded from the export. `godot/Ironhaven.sln` is added, because the export of C# needs it.
- **Release (`.github/workflows/release-preview.yml`):**
  - Pushing tag `preview-v0.2.0` (it must match `godot/preview-version.json`) builds on Linux, publishes the pre-release, verifies the install through the patcher's tests, then updates `previews/channel.json` on main.
  - A Windows job builds and tests `Ironhaven-Patcher.exe` with the Godot preview button and attaches it. Released patchers up to v0.21.3 do not have that channel.
  - Notes: `godot/PREVIEW_NOTES.md`.
- **Real-time runs on the owner's PC** (RTX 5070, 1920×1080, the scripted player with real swarms; logs and chosen shots in `docs/design/play/runs/`):
  1. Run 1, editor build, 2×: **lost at swarm 2**. Power fell to 18 when a swarm destroyed the generator, and nothing guarded the lighthouse. Fixed (see the rule changes above).
  2. Run 2, exported `Ironhaven.exe`, 2×: swarm 12, not lost; 41/41 built, 20/21 types upgraded (the warehouse upgrade was still unaffordable); 67–85 fps.
  3. Run 3, exported, 4×, 1618 s simulated: no errors; lost at swarm 14. Fps dipped to 13 when a swarm landed (all models created in one frame). Now at most 8 per frame.
  4. Run 4, exported with all fixes, 1× (as a player plays): no errors, swarm 5 held, every chain running, average 77 fps. The 40 fps lows followed the overview zoom, the known gap from the hero test.
  - Every run had zero script errors. "Leaked at exit" messages (static caches, orphan label, images) were fixed before run 3. The only remaining log line is the headless editor import's dummy-renderer `Parameter "t" is null`, which is not in the game.
- **Tests:** `godot/tests` 150/150; Node Godot tests 31/31.
  - The scripted player builds all 41 steps, upgrades all 21 types, sees all 10 items on belts, produces and spends all 8 resources, and never goes below zero (headless, 430 s).
  - With swarms it survives 10.
  - Reported (not a pass condition): with its simple strategy the full campaign ends at **swarm 16 of 25**.
- **Release (verified, 29 Nov 2026):**
  - The `preview-v0.2.0` tag push ran "Release Godot preview" (run 46267055302). It built on Linux CI with Blender 4.3.2, published the pre-release https://github.com/Guffy-dk/Ironhaven/releases/tag/preview-v0.2.0 (Windows zip 885 MB, Linux tar.gz 877 MB, manifests), and the patcher install test passed.
  - The last step failed: `previews/channel.json` had never existed on main (only on this branch). Claude Code added it on main pointing at `preview-v0.2.0` (commit `f2dc572`, one file). The workflow now creates the file when missing, and its patcher job runs even if the pointer step fails.
  - The skipped patcher job is replaced by `release-preview-patcher.yml`, started by tag `preview-patcher-v0.2.0`. It builds and tests `Ironhaven-Patcher.exe` (with the Godot preview button) and attaches it to the release.
- **Not done / not verified:**
  - Played by a person in a window: no. All runs are the scripted player.
  - Saving, multiplayer (owner: later), the tutorial and moving buildings are missing.
  - Balance in late swarms is untested by humans.
  - The overview zoom dips toward 40 fps.
  - Download size: about 980 MB unpacked.
  - The CI build uses Blender 4.3.2 (local: 5.3); the release run will show whether it differs.

### 2026-11-29 — Claude Code — playable on Windows, step 1: the factory loop on a new C# simulation

- **Owner request (29 Nov 2026):** "Can we now optimise the gameplay so it is playable in Windows?"
  - Until now the Godot game was a showcase: nothing was built on click, and the HUD numbers were invented.
  - Plan given to the owner (proposal, in steps):
    1. the factory loop (this entry);
    2. swarms, defence, light slowing enemies, win and lose;
    3. upgrade unlocks, save and load, the tutorial;
    4. a stand-alone Windows `.exe`.
- **Implemented and verified:**
  - **`godot/scripts/ColonySim.cs`**, the game simulation written from scratch. It is pure C# with no Godot types.
    - Fixed 0.05 s steps (20 per second, as 0.22), deterministic. It takes commands: Build, Demolish (80 % refund; never the lighthouse), Rotate, TogglePause, Upgrade (the 0.22 price formula).
    - Content (0.22 values, footprint-scaled costs):
      - lighthouse (shared store);
      - belt (4 items per tile; 0.20 s per tile at level 1 down to 0.05 s at level 21);
      - iron drill (needs at least one ore tile; one per-tile rule shared with the grid);
      - smelter (ore → plate, 1.6 s);
      - assembler (2 plates → gear, 2.4 s);
      - warehouse (+200 + 30·(level − 1) capacity);
      - sawmill: 3 wood per 3 s × sqrt(trees within 5 tiles / 6). With nothing at its outlet the wood goes to shared storage. The trees come from the scene's groves, and nothing may be built on a tree tile (as 0.22).
    - A 3×3 building works ×4. Machines take input from a belt passing their back, or from a belt pointing in, and hand output to the tile outside the middle of their front. Ore travels on belts only.
    - The starting colony is built from `FactoryLayout`. Its belts are level 11 (40 items/s): at level 1 (20/s) the collector could not carry the six drills (35 ore/s), and the smelters starved in the first in-game run.
    - Layout changes:
      - the assemblers now hand their gears onto a belt that runs into the south warehouse;
      - the steel foundry was removed from the content until it has a model, so it reports "Not in this build yet".
  - **`godot/scripts/SimView.cs`**, the bridge to the scene. It does not write to the simulation except through commands.
    - Models, belt tiles (with v0.16-style direction arrows) and cargo follow the simulation's events. Cargo glides between steps (interpolated) and is drawn as MultiMesh: ore lumps, plates, gears, logs.
    - The HUD's `ColonyView` is filled from the simulation every frame: stock, per-minute delivery rates, storage and capacity, every building's state (Running, Waiting for input, Output blocked, Paused), held inputs, cycle bar, health and upgrade price.
    - The invented slice numbers are gone. Power and swarms are still fixed placeholders until step 2.
  - **Playing:**
    - Pick a card (click or 1–9), then click to build. The card stays active. Belts are dragged into rows facing the drag. R turns the building being placed, or the selected one.
    - U upgrades, P pauses, Q dismantles; the inspector buttons do the same. The Dismantle card removes what is clicked.
    - A refused command shows why under the top bar, e.g. "Need 26 more wood", "Trees in the way" or "No trees within 5 tiles".
    - The placement readout uses the simulation's rules and the price.
  - **Sawmill model** (`sawmill(level)`, all 11 levels): an open saw shed over a carriage and circular saw. The count is the number of log piles on the deck in front, with eras in tar, Falu red or concrete. Blender step `shops` builds assemblers and sawmills.
  - **Windows:** `scripts/play.cmd` (double-click) runs `play-godot.ps1`, which builds the C#, imports and opens the game maximised (`-Fullscreen` optional).
    - The Windows export preset exists, but Godot's export templates are not installed (a one-time download of about 1 GB from Godot's GitHub). **Blocked on the owner's go-ahead for that download.**
- **Evidence** (`docs/design/play/final/`, 1080p, game camera, HUD on, RTX 5070):
  - `factory` (after 45 s simulated: +377 plates and +362 gears per minute);
  - `play-built` (a drill and a belt row into the collector; ore flows);
  - `play-click` (real mouse events through Godot's input built a smelter and a 7-tile belt row facing east);
  - `play-sawmill` (wood 70 → 199 in 30 s);
  - inspectors with live state.
  - A normal (non-capture) run of 900 frames has no script errors.
- **Tests:**
  - `godot/tests` 97/97, of which 34 are new `SimChecks`:
    - the factory stores plates and gears by itself; determinism;
    - placement, cost, shortage and tree rules; a player-built drill → belt → smelter → warehouse chain;
    - a new drill joins the collector;
    - belt capacity: a level 1 belt out-carries a level 11 drill, and the starting collector carries the field;
    - sawmill, upgrade, refund, the lighthouse kept, rotate and pause.
  - Node 27/27: the new `test/godot-play.test.mjs`; five source checks moved with the code.
- **Benchmark** (default zoom, 200 runners): 81 fps mean / 75 fps 1%-low.
- **Not done / not verified:**
  - Played by hand in an open window? No: the mouse path was driven by injected events, not a person.
  - Not yet in the game: swarms and combat, power, steel and the other catalog machines, upgrade unlocks by swarm, save and load, the tutorial, Move, dispatch hubs.
  - Visual gaps:
    - the decorative ore lumps and outcrops of the starting layout are not cleared under newly placed buildings;
    - tree crowns overhang buildings at grove edges;
    - the belt has one look at every level.

### 2026-11-29 — Owner approves the hero test; Claude Code extends the art (warehouse, lighthouse, assembler) and makes types readable without clicking

- **Owner decision (29 Nov 2026):** "Kør på" ("go ahead"), replying to the question whether the grid fit and whether the hero test was approved so the art could be extended to the other buildings. The hero-test gate is lifted; the art pass proceeds building by building under ART_BIBLE v1.1.
- **Owner requirement (29 Nov 2026, same session):** "We must also easily tell whether it is miners, smelters, warehouses or assemblers without having to click the machine."
- **Implemented and verified in in-game captures (1080p, game camera, HUD on; `docs/design/hero/buildings-final/`, before: `buildings-pass1/`):**
  - **Warehouse, all 11 levels** (`warehouse(level)`, era + count). The dominant line is horizontal: a long gable along x with its eaves to the camera.
    - Era I (1–4): tarred log store on fieldstone under rusted corrugated iron, with 1–4 silvered-pine sliding doors and ramps.
    - Era II (5–8): Falu-red board-and-batten hall under weathered zinc, with 1–4 roof lanterns on the ridge and a concrete ramp.
    - Era III (9–11): cast-concrete store with pilasters, a lit glazing band, fibre-cement roof, shutters, and 1–3 red-lead travelling cranes on runways over the yard.
    - Each era has a plate intake on the −x wall, where the plate belts end. The painted roof bands are gone.
    - The slice shows levels 4, 7 and 10. The new level-10 store stands at (2, 10). Warehouses now always face the camera.
  - **Lighthouse:** the candy-striped red and white tower is replaced.
    - Tower: a tapered tower in yellowed lime render on a granite footing, with stone string courses and one red-lead day mark under the gallery.
    - Top: a granite gallery on corbels with a black iron rail, a red-lead lantern base, a glazed lantern around the beam height (7.07), and a verdigris copper roof.
    - Keeper's house: rendered, with a slate roof and a small brick oil store.
  - **Assembler (new in Godot, all 11 levels):** a machine shop under a north-light sawtooth roof. No other type has this silhouette.
    - The count is the number of roof bays (1–4, 1–4, 1–3). Era I is tarred boards, era II brick, era III concrete.
    - Details: a plate intake from the belt, a line-shaft flywheel, and crates of gears.
    - In the slice: levels 2, 7 and 11 on the south side of the south plate belt, taking plates from it.
    - First placed north of the smelters, the stacks hid them in the capture. Moved south, nearest the camera.
    - First pass lit the glazing as cream panels, which read as paper. It is now dark glass.
    - The two yard lamps there moved into the gaps between the assemblers.
    - Inspector data: 2 plates → 1 gear in 2.4 s, +10 % speed per level (0.22 content).
  - **Type badges:** every building, level 1 included, carries a brass badge with its type pictogram (the same icon as its build card and inspector) and its level number at play zoom (< 45). Out to overview zoom (< 90) only the pictogram shows; at island zoom the minimap takes over.
  - With these, the four types read apart at default zoom by silhouette and on the badge:
    - drill: diagonal gallery on the ore;
    - smelter: vertical stacks with furnace glow;
    - assembler: sawtooth roof;
    - warehouse: long low gable.
  - Removed the superseded `smelter_v1`, `drill_v1`, `level_marks` and the unused mining-yellow and level-paint materials.
- **Tooling fix:** `scripts/godot-review.ps1` deletes the unpacked textures and the `.import` of every GLB rebuilt in a run.
  - The problem: Godot unpacks a GLB's textures once and never refreshes them, so passes 2–3 showed stale (baked, tinted) textures.
  - Deleting only the images left the `.import` pointing at missing UIDs and crashed the slice.
  - Iteration step `shops` builds only the assemblers.
- **Tests:**
  - Node 24/24: the warehouse era and count, lighthouse palette and beam height, the review-script texture refresh, and the assembler sawtooth and type badges are new. The obsolete "drill is mining yellow" and warehouse level-mark checks were replaced.
  - `godot/tests` 60/60: 2 new assembler checks (takes plates from the belt; shows all three eras).
- **Benchmark** (RTX 5070, 1080p, 200 runners, default zoom): 81 fps mean / 73 fps 1%-low. Unchanged.
- **Not good enough / not done:**
  - The roof-lantern caps read as small brick boxes.
  - Era III concrete is still speckled.
  - No baked wear, AO or trim sheets yet (as for the hero buildings).
  - The flywheel does not turn.
  - The other catalog buildings (copper drill, coal mine, sawmill, steel foundry, circuit assembler, component factory, power, defence, belts) have no Godot models yet.
  - Badges were checked in captures only, not live.

### 2026-11-29 — Claude Code — placement grid that shows exactly how far the ore goes

- **Owner:** "It is hard to see exactly how far it goes. Can there be a grid when placing buildings that fits the area?"
- **One ore rule for everything (verified):** `Deposits.IsOreTile` says a tile is ore when the stain at the tile centre is at least 0.42. Tiles are centred on whole coordinates, as the machines are. The hover readout, the placement grid, the drill check and the loose ore all use this rule.
  - The first threshold, 0.2, marked ore up to six tiles out into plain turf (pass 1 capture). 0.42 matches the visibly iron ground, and loose ore now lies only on ore tiles.
  - The field is 464 tiles. Richness bands are Rich > 0.85 and Medium > 0.62.
- **Placement preview (verified in capture; presentation only, nothing is built until the simulation exists):**
  - Picking a build card (click, or number keys 1–9 of the open tab) starts placement. Esc or right click cancels.
  - The terrain shader draws a tile grid around the cursor that fades with distance.
  - Ore tiles are washed amber, and a bold amber line marks every edge where ore meets non-ore, at any distance. It is baked per tile from `IsOreTile` into an R8 texture read with `texelFetch`, so the line follows exact tiles.
  - The snapped footprint is tinted green or red, and a see-through, lit ghost of the level-1 model stands on it.
  - A readout beside it shows the building and footprint, "Iron ore under it: n / 9 tiles", and the fit or the blocker: building, belt, sea, no ore, or no copper or coal here.
- Evidence: `docs/design/hero/place-final/place-drill-edge.png` (drill at the west edge, 6/9 ore tiles). Tests: `godot/tests` 58/58 (8 new placement and grid checks); Node Godot tests 20/20. Benchmark at default zoom with 200 runners: 80 fps mean / 71 fps 1%-low, unchanged. **Not verified:** live mouse use in a window (captures drive the same code path); clicking to place does nothing yet.

### 2026-11-29 — Owner — light slows enemies (requirement for the Godot game)

- **Owner:** "Remember that light must slow enemies. Light from the lighthouse and street lamps. The game is inspired by Factorio and They Are Billions." Recorded in the reference (section 5): every hostile moves slower while lit by the beam or a lamp; 0.22's species responses (armour exposure, drowned attraction, spitter mist) remain. Starting value is a proposal: 65% speed while lit, eased over about 0.3 s. The slice shows it on its walking creatures (presentation only until the simulation exists): `godot/scripts/LightRules.cs` (pure, tested: cone and reach of the beam, six-tile lamps, eased speed) drives the walkers; the turning beam and the street lamps slow them, and the rigged walk cycle slows with them so feet do not slide. Tests: `godot/tests` 47/47 (5 new), Node Godot tests 18/18; benchmark unchanged (79 fps mean, 69 fps 1%-low at default zoom with 200 runners).

### 2026-11-29 — Claude Code — hero test follow-up: dusk, bedrock deposit, overview performance

- Fixed the test pushed failing in `bbcfced` (layout assertion still expected drill levels 1–3); restored the dusk captures deleted by mistake.
- **Swarm dusk** was too dark to read (exposure 0.8, sky 0.35, fog 0.022): now exposure 1.2, sky 0.75, sun 1.0, thinner dark blue-grey fog, 2700 K light from the street lamps and work lamps over each drill's discharge. `docs/design/hero/final-dusk/`.
- **Deposit:** `godot/scripts/Bedrock.cs` builds ice-scoured whalebacks (smooth stoss side, steep plucked lee, jointed facets, partly buried; six instanced variants aligned with the ice flow) replacing squashed boulder scans; the iron formation dips steeply so jasper layers stripe the tops; magnetite dominates (caked rust 0.35, jasper strength 0.65). Pass 3 read as uniform red loaves; pass 4 (`docs/design/hero/deposit-pass4/drills.png`) reads as dark banded bedrock. Still somewhat uniform in shape.
- **Performance** (owner's RTX 5070, 1920×1080, vsync off, 200 rigged runners): each spruce is ~20k faces of scanned trunk and branch meshes plus 5.2k faces of needle cards. The earlier "far trees" change thinned the wrong mesh (chosen by size); now by name: at zoom > 30 the cards are halved, the branch scans under the crown are hidden, and undergrowth (saplings, ferns, shrubs, small rocks, stumps, crates) is hidden. Results: default zoom 79 fps mean / 70 fps 1%-low; overview zoom 48: 84 / 55; whole island: 82 / 60. **The overview 1%-low (55) is still just under 60.** Tests: Node Godot tests 17/17.

### 2026-11-29 — Claude Code — hero test, steps 2–4 (drill, deposit, Shore Runner, performance); awaiting owner review

- **Drill** (`build_summer_harbour.py` `drill(level)`, all 11 levels): era + head count (tripod rock drills, steel-carriage masts, concrete crusher house with a covered gallery); the diagonal gallery rises to a bin and chute over the belt; a benched ironstone cut. Godot animates drill steels (turn and hammer) and ore dust at the discharge. Layout drills at levels 1, 5, 9 (west) and 4, 8, 11 (east). Counts read in the close view (`docs/design/hero/final/drills.png`).
- **Deposit:** `iron_rock.gdshader` adds banded-iron layers (magnetite, jasper, chert); outcrops flattened into low slabs. Pass 1 read as orange blotches and was toned down. **Not good enough:** bands are not visible at play zoom and the squashed boulder scan reads as plates; real bedrock geometry is needed.
- **Shore Runner:** `scripts/blender/rig_shore_runner.py` builds a real skeleton from the scan (8 detected legs, 2-bone chains, distance skinning, 15.7k vertices) with walk, attack, hit and death actions; Godot plays the walk synced to distance covered; `--showcase` runs the sequence close up. Evidence: `docs/design/hero/runner-actions.png` (frames from the movie writer); an 11 s AVI was recorded locally (`docs/design/hero/runner-showcase.avi`, 38 MB, not committed). The creature is small on screen.
- **Performance (owner's RTX 5070, 1920×1080, vsync off, `--benchmark=N --bench-zoom=Z`, 200 rigged runners):** first measurement 18 fps; one island-wide MultiMesh per tree variant cost ~44 ms. Scatter is now chunked into 32-tile MultiMesh cells and far trees swap to every fourth needle card above zoom 30; the HUD updates top-bar labels in place. Now: default zoom 71 fps mean / 63 fps 1%-low (meets ≥ 60); overview zoom 48: 51 / 35; whole island: 35 / 25. **Overview zoom is below 60:** scatter still costs ~11 ms there; next is tree impostors.
- Evidence: `docs/design/hero/final/` and `final-dusk/` (1080p, game camera, HUD on). Tests: polyhaven test updated for the era drill. The hero test is not finished to the brief's standard (deposit geometry, wear and baking, overview performance) and awaits the owner's review.

### 2026-11-28 — Claude Code — hero test, step 1: era smelter with stack count (in progress)

- Owner: "approve small things yourself; contact me only for bigger needs" (saved as a working rule; the hero-test approval gate stays).
- `build_summer_harbour.py` `smelter(level)` rebuilt for all 11 levels under ART_BIBLE v1.1: `era_of` (1–4 timber and stone, 5–8 brick and riveted steel, 9–11 concrete and steel); stack count = level within the era (1–4, 1–4, 1–3), stacks taller per era (4.6 / 6.8 / 9.4 tiles ≈ 14 / 20 / 28 m) with iron bands, ladders (era II+), a service deck (era III) and a soot crown. Era I: fieldstone plinth, rubble-stone and brick walls, quoins, rusted corrugated roof, timber charging bridge with a barrow, coal heap. Era II: machine brick with pilasters and iron ties, zinc roof with a vent lantern, riveted steel skip hoist, slag heap. Era III: grey cast concrete with formwork lifts, glazing band, electrode furnace on the roof, pipe bridge and transformer. Hopper over −x (ore belt), plate chute on +x (plate belt), a dark furnace throat with a small hot core. Named empties `smoke-*` and `furnace-glow` drive GPU smoke particles and a breathing furnace light in Godot (presentation only). Painted roof bands are gone for smelters.
- Iteration (in game, 1080p, HUD on; `docs/design/hero/smelter-pass1` vs `smelter-pass3`): pass 1 had rust-stained "concrete", a flat white furnace "screen", over-dense smoke and stacks that hid each other. Fixed: `texture_material(..., saturation=)` strips a scan's colour cast (grey cast concrete), a darker throat with a small emissive core, lighter smoke, and stacks in a row along local y so the turned smelters show them side by side on screen. Pass 3: counts read (level 8 shows four stacks, level 11 three tall concrete stacks); the back row is partly hidden by the front row's stacks at this camera angle.
- Layout: smelters at levels 1, 4, 5 (north) and 8, 9, 11 (south) to show every era and low and high counts.
- `scripts/godot-review.ps1`: one art iteration on the owner's PC (Blender steps, C# build, Godot import, 1080p captures). Tests: Node Godot 15/15 (new smelter era test; drill and warehouse keep their old checks until their pass), `godot/tests` 42/42.
- **Not good enough yet:** the buildings are still simple masses with scan textures (no baked wear, AO or trim sheets); era I at level 1 is small and plain; smoke is a generic particle. Next: drill eras over the belt, the banded-iron deposit, the Shore Runner rig and animations, then the hero-test evidence set.

### 2026-11-28 — Claude Code — building inspector redesign (Godot HUD)

- **Owner feedback:** the UI when clicking a building is "really tedious to look at"; redesign it, especially buttons, costs and text. The hero test was paused for this (both touch the same Godot files) and resumes next.
- `godot/scripts/Hud.cs` `FillInspector`: a clear reading order. (1) Identity: round brass medallion with the pictogram, name in the display face, a Level n / 11 chip, a coloured state pill (Running, Waiting for input, Output blocked, No power, Paused) and the era line. (2) Production: rate per minute in large type; the recipe as inventory-style item stacks with count badges and "n held" under inputs (red border when short); cycle time, speed and a live cycle bar (updated per frame without rebuilding the panel). (3) Health bar with numbers. (4) Upgrade to level n+1: the benefit spelled out (e.g. "Speed 5.00× → 6.00× · 188 → 225 plates / min"), cost rows with icon, material name, amount needed and either "of <have>" or "need N more" in red, and one large amber primary button with its key, which reads "NOT ENOUGH MATERIALS" when disabled. (5) Secondary actions as labelled buttons with key caps (Rotate R, Pause P, Move M, Dismantle Q in red). Proportional type for prose and numbers; mono only in key caps.
- `ColonyView.Building` gained state, era, inputs with held counts, output, cycle seconds, speed, cycle progress and benefit. The slice fills them with the 0.22 upgrade-cost formula and 0.22 speed rules (content carried over). Text uses the invariant culture, so numbers show a decimal point on a Danish system.
- Evidence: `docs/design/summer/godot-2026-11-28-inspector/` (`inspector-smelter`, `inspector-drill`, and `inspector-shortage`, whose plate and steel stock was lowered for that shot only to show the shortage state). Tests: `test/godot-hud.test.mjs` adds the inspector checks (Node Godot tests 14/14); `godot/tests` 42/42. **Not done:** the buttons do not act yet (no simulation), Details & settings does not open, tooltips are minimal.

### 2026-11-28 — Claude Code — slice factory against the belts, island ×10 area, playtester requirements for Godot

- **Owner feedback:** "buildings and drills must look like they deliver material onto the belts, not stand 40 km away from them"; "the island is VERY small for building space"; asked whether 10× meant area or diameter, the owner chose **10× area**.
- `godot/scripts/FactoryLayout.cs` (pure, tested) holds the slice factory as data: drills in two rows either side of the ore collector with their chutes over the belt tile; the ore belt turns past two rows of smelters whose hoppers sit over it; plates leave on the far side onto belts that run straight into two warehouses. The rule matches the game: a machine hands over at the tile just outside the middle of its output side. 25 new checks: every outlet tile is a belt tile, every smelter input is on the ore belt, every belt ends in a receiver or turns into the next belt, no belt tile under a building, no overlapping buildings, every drill on ore.
- Island radius 64 → 202 tiles (9.4× the land, measured by the test; about 400 tiles or 1.2 km across at 3 m per tile). The terrain is built from raw arrays with height-field normals (≈255k vertices); scatter, coast rock, harbour, sea, camera bounds and minimap scale with the radius; max zoom 230 shows the whole island. Rock clusters thinned after they repeated as a pattern. Hostiles in the slice start 58 tiles out so they are seen near the colony.
- Playtester (Saxen, 27 Nov) points are now Godot requirements in the reference, section 5: conveyor drag without snapping angles, no black flicker on zoom-out during swarms, WASD acceleration (done in Godot), a short logical tutorial with drag and drop, a searching lighthouse beam. The 0.22 branch already had fixes for all of them; Godot must reproduce them in its new placement, tutorial and rendering code.
- Evidence: `docs/design/summer/godot-2026-11-28-layout/` (island, overview, standard, close; 1920×1080, RTX 5070, HUD on). Tests: `godot/tests` 42/42. Correction: commit `ab4d24d` was pushed with two failing Node source checks (they looked for code that commit rewrote); `c3d7723` updated them to the array-built terrain and layout-driven models, and the Node Godot tests pass 13/13. **Still not good enough:** the vegetation over the larger island is blotchy and repetitive, the buildings are the rejected slice art, and the slice has no placement or simulation yet.

### 2026-11-28 — Claude Code — Godot game camera and HUD (screenshots as the player sees them)

- Owner requirement: images shown must be exactly as seen in game, at the correct camera angle and with the UI. The Godot slice now has the player's camera and the HUD; every capture goes through them at 1920×1080.
- `godot/scripts/CameraMath.cs` (pure, tested) + `GameCamera.cs`: perspective 30° lens (real depth, little distortion), looking north from the south; zoom = half the visible height in tiles (default 14 = 28 tiles, as in 0.22); tilt eases from 38° close up to 56° far out (44.5° at default, about 0.22's 45°); WASD or arrows with 0.22's held-key ramp (1× → 3× over 1.1 s, Shift 1.8×, scaled by zoom); multiplicative wheel zoom toward the cursor (3–120); middle-mouse drag. New code, not a port.
- `godot/scripts/Hud.cs` + `ColonyView.cs`: the approved 0.22 "harbour steel and brass" HUD rebuilt in Godot controls: riveted gradient plates, theme colours from `public/ui-theme.css`, the OFL fonts and material icon atlas, pictograms exported as SVG by `scripts/export-godot-ui.mjs` into `godot/ui/` (licences included). Top bar with resources, net rates, power and shared storage; swarm warning; Swarms panel; inspector with recipe and upgrade price; map; lighthouse controls; build bar with Z/X/C/V tabs and priced cards; level badges over buildings at play zoom. The HUD renders a `ColonyView` and never touches game state, so it can be wired to the new simulation unchanged. Click selects a building (gold footprint ring); Esc clears.
- **Honest limits:** the HUD shows plausible slice data, not a simulation (stated on the evidence); the buildings are still the rejected slice art; the minimap scale is approximate; the sea shows blocky tiling at overview zoom; menus, tooltips and the details disclosure are not interactive yet.
- Evidence: `docs/design/summer/godot-2026-11-28-hud/` (overview, standard, close; Godot 4.4.1 Vulkan, RTX 5070, 1920×1080).
- Tests: `godot/tests` 18/18 (8 new camera checks); `test/godot-hud.test.mjs` (4: exported icons, atlas, fonts and licences; theme colours match the CSS; layout parts and labels; captures go through the game camera with the HUD) plus the ore and model tests, 13/13. `dotnet build` with no warnings.
- Next: the hero test under ART_BIBLE v1.1 (smelter eras, drill, ore deposit, Shore Runner), shot through this camera and HUD.

### 2026-11-28 — Owner — triple-A art brief (current mandate for visual work)

- **Owner brief (28 Nov 2026), summarised; the owner's words take precedence:** art and animation at triple-A level (realism, weight, detail). The current Godot art is rejected as "kindergarten scribbles" and is only a technical foundation. Absolute requirements: factory type and level 1–3 readable at a glance from the game camera through silhouette, size and material, not toy colours; ores clearly visible as real deposits in the ground; realistic smooth animation (working machines with pistons, belts, drills, smoke, sparks and heat glow; monsters with real skeletal walk, attack, hit and death; cargo moving smoothly in and out of machines), visual only and never changing the simulation; Windows and Linux; every asset licensed for commercial sale on Steam (CC0 or a commercial licence that allows Godot, **not** Megascans or Unreal-only licences), recorded in `assets/manifest.json` and `docs/LICENSING.md`.
- Rejected before, do not repeat: primitive box or cone models, bright toy colours and clean white trim, cone trees, spheres or orange confetti as ore, headframe towers as drills, tilt-shift or depth-of-field miniature look, grass tufts as black dots, mockups instead of real in-game screenshots.
- Method: (1) an art bible with references (Nordic harbour and mining industry 1900–1950, AAA games with a similar camera) covering palette, materials, wear, scale and lighting, **shown to the owner before building**; (2) a hero test (smelter levels 1–3, drill, one ore deposit, one monster) at full quality in the slice, with before/after shots from the game camera and close up plus a short animation clip, **then wait for approval**; (3) a fast model–render–assess loop with Blender (modelling, UVs, high-to-low baking of normal, AO and curvature, edge wear, dirt, trim sheets, decals, rigging, animation) and Godot (SDFGI, volumetric fog, particles, shaders, LODs); (4) propose specific asset packs or AI 3D with price and licence where clearly better; the owner decides purchases.
- Acceptance: in-game 1080p screenshots as evidence; at least 60 fps on the owner's RTX 5070 at 1080p with a full factory and a swarm; tests, a SHARED_CONTEXT entry and a push for every change; honesty about what is not good enough; nothing is finished until the owner approves it from screenshots. Use the GPU (real Godot renders, Blender Cycles or EEVEE on GPU), not software rendering.
- Status: **art bible v1 drafted, awaiting owner approval** (Claude Code, 28 Nov 2026): [docs/design/ART_BIBLE.md](docs/design/ART_BIBLE.md), plus a Danish owner-facing page with swatches and frames (private claude.ai artifact). Proposals in it, none yet approved: level = construction era + mass (timber → brick and riveted steel → concrete), retiring painted roof bands; dominant line per type (drill diagonal, smelter vertical, warehouse horizontal); the drill as a low plant with an inclined conveyor gallery (Sydvaranger) in period grey-green paint, not mining yellow; ore as real bedrock (banded iron, malachite, coal seams); 1 tile = 2 m; a palette with no pure white. Diagnosis of the current slice and a grayscale value check are in `docs/design/summer/godot-2026-11-28/`. **Owner approval (28 Nov 2026), with changes:** "you can freely change the scale in the game: tiles, island size etc." (Godot can carry larger areas; Factorio and They Are Billions are the main inspirations); eras are fine for upgrades, but there are many upgrades, not 3; the images shown must be exactly as seen in game, at the correct camera angle and with the UI; "I approve the rest". Folded into ART_BIBLE v1.1: 1 tile = 3 m; level = era plus count over all 11 levels (count of drill heads, stacks, doors or lanterns); evidence is always a screenshot from the game camera (orthographic, 45°, from the south, default 28 tiles tall, as in 0.22 `render.js`) with the full HUD. Next: Godot game camera and HUD matching the approved 0.22 layout, then the hero test.
- **Owner request (28 Nov 2026):** "read through the whole code for the 0.22 version"; many small changes to buildings and behaviour accumulated across versions. Done by Claude Code: the simulation, shared rules, catalog, renderer, HUD, input and animation were read, and [docs/godot/GAME_0.22_REFERENCE.md](docs/godot/GAME_0.22_REFERENCE.md) records what the code does (release history; every building's stats, costs, recipes, levels and upgrade formulas; footprints; logistics, power and combat rules; hostiles and light responses; lighthouse; island and deposits; tutorial; harbor projects; the 15 catalog machines; camera, keys, HUD layout, overlays and presentation conventions), marking branch-only prototype behaviour. Its main consequence: Godot screenshots "exactly as in game" require the game camera, input and HUD in Godot.
- **Owner decision (28 Nov 2026), supersedes "port 0.22":** "The game should not just be a 100% copy in Godot, that is what I am trying to avoid. It should be a much prettier, better optimised and more scalable game with expansions and modding, more advanced recipes and ways of building, and a 'wow' effect in visual art." The 0.22 reference is source material, not a specification. **Owner clarification the same day:** earlier ideas still count as things to implement: all buildings, recipes and decisions about buildings and building logic carry forward; "not a copy" is about presentation, architecture, scale and balance. Balance for human play must feel smooth; belts and dispatch hubs must never be the visible bottleneck ("some belts and hubs are slow and catch the eye, when it is not the belt buildings that slow the process"). Logistics tiers must out-carry their feeding machines, verified by throughput tests and human play (details in the reference, section 5). **And (owner, same day):** "these things should not be copied 1:1 in code either; the code must be written and optimised from scratch so it actually works as intended." Content and decisions carry over; the Godot/C# code is new, designed for scale (no line-by-line port of the JavaScript). Keep the core loop and what players rely on; redesign the simulation architecture, content and building systems for scale, data-driven content and mods. Next (Claude Code): the Godot game camera and HUD as the new game's own (keeping 0.22's approved framing and theme as the starting point), then the hero test.

### 2026-11-25 19:29 Europe/Copenhagen — Codex — reserve-based production restart

- 35 campaigns on `f8f78a3`, driver `71d1067`. Reserve-based restart reduced measured defense outage episodes from 20 to 18 but increased deficit time from 2,436 to 3,122 seconds. Fourteen pairs tied on victory and highest swarm and one worsened.
- No gameplay or release changes. End-of-combat restoration remains the experimental control. Next measure harbor progression after swarm 25. [Report](docs/playtests/balance-2026-11-25-reserve-restart.md).

### 2026-11-25 16:28 Europe/Copenhagen — Codex — capped power response duration

- 35 campaigns on `30d76c9`, driver `85cfe01`. Holding the same two-machine limit until the end of combat reduced outages from 25 to 20 against a 30-second timeout. Outcomes ranked two better, one worse and 12 tied. The endurance holdout lost a swarm with the later restart.
- Gameplay and release unchanged. Next evaluate restoration when the reserve can sustain resumed loads. [Report](docs/playtests/balance-2026-11-25-capped-response.md).

### 2026-11-25 14:01 Europe/Copenhagen — Codex — short production shedding

- 35 campaigns on `139a43e`, driver `ef8755b`. Limiting the response to two machines per swarm for 30 seconds cut production pauses from 167 to 72 and increased recorded defense outages from 15 to 21. One pair ranked better, three worse and 11 tied.
- Gameplay and release unchanged. Next isolate the machine cap from the timeout and measure restoration when combat ends or reserve recovers. [Report](docs/playtests/balance-2026-11-25-short-response.md).

### 2026-11-25 10:27 Europe/Copenhagen — Codex — response to combat power warning

- 35 earned-resource runs on `4c2d22d`, driver `43c9da6`. Reacting after five seconds by pausing optional production reduced measured outage time from 9,480 to 4,712 simulated seconds across 15 matched pairs. Outcomes ranked three better, three worse and nine tied.
- No gameplay or release changes. Next measure shorter selective shedding against whole-combat shedding and compare resource costs. [Report](docs/playtests/balance-2026-11-25-warning-response.md).

### 2026-11-25 07:27 Europe/Copenhagen — Codex — combat-aware power warnings

- 35 campaigns on `51cd987`, driver `8652d18`. The combat filter reduced warning windows without a measured defense outage from 224 to 134 and retained advance warning for all 33 outages with a 20-second median lead. Requiring threatened turrets reduced lead to seven seconds and missed two outages.
- Next validate a quiet combat-filtered warning in human play. Gameplay and release metadata are unchanged in this run. [Report](docs/playtests/balance-2026-11-25-combat-lead.md).

### 2026-11-25 04:27 Europe/Copenhagen — Codex — power reserve lead time

- 35 earned-resource campaigns on `da4f9e6`, driver `7fad7a7`. The merged difficulty pass improved matched ordinary victories from 1/13 to 8/13. Reserve telemetry preceded all 35 measured combat defense outages with a median lead of 20 simulated seconds. In 217 warning periods a defense outage did not occur before the shortage cleared.
- Gameplay and release metadata unchanged in this run. Test whether a combat-aware display retains useful lead time with fewer interruptions. [Report](docs/playtests/balance-2026-11-25-reserve-lead.md).

### 2026-11-25 01:27 Europe/Copenhagen — Codex — outage onset and rebuild priority

- 35 earned-resource simulations on `c7efa80` with driver `7cee0bd`. At 29 of 30 recorded defense outages in controls, load already exceeded production at the preceding sample. Rebuild priority changed none of six outcome metrics in 15 pairs. It executed three builds in one pair, with identical observed shortage time.
- No gameplay or release changes. Next measure when the power reserve starts falling, before defenses stop. [Report](docs/playtests/balance-2026-11-25-power-origin.md).

### 2026-11-24 22:27 Europe/Copenhagen — Codex — power recovery telemetry

- 35 earned-resource simulations on `8cf1b9f`, driver `af38083`. The optional meter recorded 59 defense outages and 35 recoveries, with distinct observations for empty fuel and unaffordable reinstatement on former generator sites.
- Game and release code unchanged. Next distinguish lost generation capacity from rising demand and measure targeted rebuilding. [Report](docs/playtests/balance-2026-11-24-power-recovery.md).

### 2026-11-24 19:27 Europe/Copenhagen — Codex — outage-scoped repair reserve

- Simulation `6380255`, measuring driver `fb03be5`. 35 earned-resource scenarios. The optional reserve deferred non-lighthouse repairs after 60 seconds of observed combat power shortage to leave the cost of one sentry, while other construction remained possible. Paired outcome: 0 bedre, 1 dårligere og 14 lige.
- No balance numbers or release metadata changed. Next measure time to power recovery and separate fuel shortages from missing rebuild materials. [Report](docs/playtests/balance-2026-11-24-outage-reserve.md).

### 2026-11-28 — Claude Code — playtester feedback (Saxen) on 0.22

Feedback (Discord, 27 Nov 2026), relayed by the owner with "take these into account":
- Conveyors have snapping angles that should be fixed for QoL.
- A wild black box flickers when zooming out.
- WASD camera speed should increase, or follow an acceleration curve.
- The lighthouse "stopped rotating".
- The tutorial is very long. Eleven steps should not be needed, many simple things were illogical or overcomplicated, and he asked for drag and drop.

Implemented on `ccr-6dd57fd4-9a8hab` in commits that can be cherry-picked to `main`:
- **Camera** (`public/camera-pan.js`): pan speed is now measured in screen heights per second, so it is the same at every zoom. The base speed is higher (about 14 tiles/s at the default zoom, up from 10). Holding a direction ramps smoothly to 3× over 1.1 s. Shift is 1.8×. The pan-speed setting still applies.
- **Black box** (`public/hdr-guard.js`): not reproducible in the software renderer. The likely cause is NaN or Inf pixels that the UnrealBloom mip chain spreads into a flickering black block on some GPUs. A guard pass now zeroes non-finite pixels and caps HDR at 48 before bloom, and the beam shader no longer takes `pow()` of a value that can be negative. Saxen should confirm on his machine.
- **Conveyors** (`public/belt-drag.js`): a drag follows the cursor. The first leg takes the drag direction. A corner is placed when the cursor leaves the line by a full tile. Dragging back over the previous leg removes the corner. R still forces a turn. If the drawn path is blocked, for example by crossing another conveyor, the drag falls back to the automatic Shift-route around the obstacle. The five-task training test found this case.
- **Lighthouse:** auto-light deliberately aims at the next swarm's side and then holds, which read as frozen. Between swarms the rendered beam now sweeps ±0.42 rad around that aim and eases out during a swarm. This is presentation only; the simulated beam is unchanged.
- **Tutorial** (`public/shared/tutorial.js`, `TUTORIAL_VERSION=2`): five tasks (iron to the lighthouse, gears, power and defence, light the enemy, take command), down from eleven. Camera, aiming, armour and range are no longer separate lessons. On a marked tile a build tool snaps to the marked direction, so R is never needed. Route markers appear once the task's buildings stand. Old saves map through `LEGACY_STEP`.
- **Training panel hidden (found during verification):** in the themed UI the training panel sat behind the Swarms card, so only "Skip training" was visible. This probably explains part of "illogical". It now sits in the free top-left corner.
- **Drag and drop:** a build card can be dragged from the build bar and released on the map to place it. Clicking a card works as before.
- Tests: `test/playtest-feedback.test.mjs` (camera curve and zoom scaling, drag steering and backtracking, idle sweep as presentation only, the guard placed before bloom, the beam clamp). Verification: on a copy of `main` with these commits the full suite passes, 224/224. A browser check of the built game with Playwright and SwiftShader shows "Field training 1 / 5" readable top left, and dragging the Iron drill card onto its marker places it facing the marked direction, so the task moves on to the conveyor and smelter. Updated interface and lighthouse tests cover the WASD curve, the cursor-following drag, the five-task training with real deliveries and no R presses, drag-and-drop placement, the legacy-save mapping and the light lesson.

### 2026-11-25 — Claude Code — Godot slice: scanned art instead of toy shapes

- **Owner feedback (25 Nov 2026):** the Godot slice "looks like a cartoon for one-year-olds". Rejected: primitive box-and-cone buildings, sphere ore, cone trees, and the far depth-of-field blur, which turns a high camera into a tilt-shift miniature.
- **Buildings** (`scripts/blender/build_summer_harbour.py`): a detail kit with bevelled edges, board-and-batten cladding, dressed granite plinth blocks, framed windows with glazing bars and sills, roofs with ridge caps, bargeboards, fascia, gutters and downpipes, gable ends in the wall finish, and corbelled chimneys. Smelter (brick, furnace mouth, ore hopper), drill (braced timber headframe, spoked sheave, cable, winding house, ore bin), warehouse (Falu-red store, Z-braced doors, loft hoist, loading dock) and lighthouse (rendered bands, gallery rail, glazed lantern, verdigris cap, keeper's cottage) are rebuilt. White trim and render are flat paint, because the painted-wood scan went muddy. The slate is darkened. A Cycles review render confirmed the change.
- **Scenery:** 24 more CC0 Poly Haven scans are pinned in `assets/manifest.json` via the new `scripts/add-polyhaven-models.mjs`. They include full-size spruce and pine (three variants each), coast rock and coastline, a wooden pier, a pinnace and a Dutch ship, a sea marker, a buoy, grass tufts, street lamps and industrial props. All are decimated to per-model budgets in Blender. The slice places them with MultiMesh (`Scatter` can pick one variant and re-centre it). Ore is scanned rock with a rust-iron surface. Belt cargo is ore lumps and steel plates. The camera has no depth-of-field, a 38° lens and neutral saturation.
- The raw scans are about 1.6 GB of Blender input. `scripts/build.mjs` keeps them out of the Electron package.
- **Trees:** the scanned spruce needles are millions of real triangles, and decimation erased them (the result looked like dead trees). `conifer()` now bakes a real needle spray from the scan to an alpha card (emission bake of the albedo, because lit renders came out black). It grows about 2,600 cards per tree on the scanned twig surface and keeps the scanned trunk and bark. The 950 MB pine scan ran out of memory on a 16 GB machine and was dropped, so the forest is spruce.
- **Owner rule (25 Nov 2026):** "lots of detail is welcome, but every factory must be distinguishable at a quick glance over your base, both its level and its type." Implemented in Blender:
  - **Type:** each type has its own silhouette and its own roof colour, which is what dominates from above. Smelter: charcoal slate roof, tall brick stack, glowing furnace. Drill: headframe with sheave, blue tin roof. Warehouse: long Falu-red barn under a green tin roof.
  - **Level:** white bands are painted across both roof slopes, one band per level and narrower on small roofs. The drill also has bands round the head of its frame.
  - **Physical growth:** smelter level 2 adds a furnace annex and level 3 a second stack and an ore gantry. Drill level 2 has a bigger ore bin and a second sheave; level 3 has a taller steel headframe. Warehouse level 2 adds a lean-to shed and level 3 a second shed and a jib crane.
  - Models are exported as `smelter-1..3`, `drill-1..3` and `warehouse-1..3`. The slice shows mixed levels side by side.
  - A Cycles review from the gameplay angle confirmed that types and levels can be told apart.
  - Test: `factory type and level read at a glance` checks three distinct roof materials, painted level marks, growth at levels 2 and 3, the exports, and their use in the slice.
- **First in-game Godot frames (lavapipe) after the rework:** buildings and levels read clearly, and the scanned spruce forest, pier and ships are in place. Fixed after review:
  - The ore pebbles looked like orange confetti. Now there are fewer, deeper rust-brown stones from the boulder scan.
  - Grass tufts rendered as black dots, so they were removed along with the grass scan.
  - Coast rocks were huge and inland, and the coastline scan left square shallows. Now small coast_rocks_01 pieces sit at the waterline, found along each bearing, and the coastline scan was removed.
  - The spruce cards were pale. The baked needle albedo is now darkened (×0.62) and saturated (×1.35).
  - A Godot/.NET crash at exit sometimes costs the last capture. This is not a scene error.
- **Owner feedback (25 Nov 2026):** "towers as miners/drills look completely wrong, the ore looks dull, and it still looks very much like a cartoon rather than realism." The drill is now a low, heavy ore drill rig: concrete pad, steel skid and tread-plate deck with handrails, a mining-yellow drill housing with flanges and bolts, a gearbox, a finned motor, a drill rod into the ground, a hydraulic ram, an operator cab, and an ore hopper with a chute to the belt. Level 2 adds a second motor and a dust duct; level 3 a dust-collector silo with level bands. Level bands on the cab roof are worn paint. The palette is duller and weathered (trim on a grimy paint scan, oxidised green and blue tin). Painted tin is non-metallic, because the corrugated-iron scan is fully metallic. Reviewed in Cycles; the in-game render is still pending. Next: an ore deposit blended into the terrain, a rock shader with rust streaks on dark iron rock, and AgX tone mapping with a lower sun.
- Tests: `test/polyhaven-models.test.mjs` covers the manifest entries, no duplicates, budgets for each scan, the slice using scans with no tilt-shift and no sphere ore, at least 12 detailed parts per building, and the Electron exclusion.

### 2026-11-25 — Claude Code — Godot preview channel and CC0 scenery

- **Owner answer:** publish the Godot slice as a **preview beside the game**. The playable 0.22 stays latest.
- Patcher (both platforms): `ReleaseChannel` covers the game (`v*` tags, `Ironhaven-*` assets, `versions/`) and the preview (`preview-v*` tags, `Ironhaven-Preview-*` assets, `previews/`). The current preview tag is read from `previews/channel.json` on `main`, which says `none` until a preview verifies. The UI has a "Godot preview ›" switch with its own install and play buttons, and switching never touches the other install. Old patchers do not know the preview, so the new patcher needs a normal game release (proposed 0.22.1 with the same game). Tests (Linux run, Windows compile against .NET Framework 4.8) cover tag separation, the asset and URL naming, the separate folder, and that a preview install leaves the game install alone. Live verification supports `--preview`.
- Preview release: `scripts/build-godot-preview.sh` (fetch assets, Blender models, C# tests, Godot import and export for Linux and Windows, a headless start check of the Linux export, packages and manifests) and `.github/workflows/release-preview.yml` (dispatch only). The workflow publishes a GitHub **pre-release** `preview-vX.Y.Z` (never latest, from `godot/preview-version.json`) and verifies the published install. `godot/export_presets.cfg` covers both platforms.
- Scenery: the manifest gained 9 CC0 Poly Haven models (fir and pine saplings, mossy rocks, fern, shrub, boulder, stump, crate, barrels; about 69 MB). The Blender script decimates them to game budgets, and the slice instances them with MultiMesh, replacing the placeholder cone trees. The water is clearer, with a tighter shore foam.

### 2026-11-25 — Claude Code — Godot 4 (C#) vertical slice started

- **Owner decision (25 Nov 2026):** rewriting the engine is allowed if it improves the graphics. The game should be a visual "wow" to open and play. Claude recommended Godot 4 with C# (SDFGI global illumination, volumetric fog, native performance, direct Blender/glTF import, GodotSteam, MIT licence, text scene files that agents can edit) over Unreal or Unity, with a vertical slice first. The owner said: start the slice in Godot **and publish to the patcher**. Open question to the owner: publishing as "latest" would replace the playable game, so a side-by-side preview is proposed.
- Pipeline:
  - `scripts/blender/build_summer_harbour.py` (Blender 4.3) builds the smelter (brick, chimney, slate roof, lamplit windows), drill headframe with engine house, falu-red warehouse, and red/white lighthouse with keeper's house at game footprint scale, with CC0 PBR materials, and exports GLB to `godot/assets/models`. It also exports the four high-detail creature bases from Codex's `docs/design/coastal-creatures.blend`.
  - `godot/` holds the C# project: `scripts/HarbourSlice.cs` (island height field with blended terrain shader, sea shader with waves, depth tint and foam, the factory with moving belt cargo, spruce groves, hostiles walking ashore, a rotating lighthouse beam in volumetric fog, day and `--dusk` modes, `--capture=<dir>` review frames) and `scripts/IslandShape.cs` (pure island maths).
  - Generated assets (`godot/assets`, `.godot`) are git-ignored and rebuilt from the scripts and `assets-cache`.
- Tests: `godot/tests` (5 checks on island maths: land at the lighthouse, sea beyond the shore, a level colony floor, no cliffs, determinism).
- Headless rendering works here via the lavapipe Vulkan driver (Forward+, SDFGI, volumetric fog). It is slow and is not a GPU performance measurement. The first capture found the terrain triangles wound the wrong way for Godot (clockwise front faces); this is fixed.

### 2026-11-25 — Claude Code — licence compliance for a Steam sale

- **Owner request:** the game will probably be sold on Steam, so it must be licence compliant. The register is `docs/LICENSING.md`, which lists each shipped component, its licence and how the obligation is met, plus rules for new content and the owner's Steam actions (AI content disclosure text, a name/trademark check, Steamworks SDK handling, repository visibility).
- Fixes:
  - Both builds replace Electron's default media library with Electron's pinned open-source ffmpeg build. It has no patent-encumbered H.264/AAC decoders and is LGPL, as a replaceable shared library. Verified on Linux: the new `libffmpeg.so` has no `h264_decoder` (2.8 MB, down from 4.5 MB), and the WebM studio intro still plays to the end.
  - `scripts/write-notices.mjs` generates `THIRD-PARTY-NOTICES.txt` (Electron/Chromium, ffmpeg, three.js, Fengari and its dependencies, OFL fonts, Poly Haven CC0, Grab3D CC0 with the AI disclosure). It ships in both packages, and the build refuses runtime npm dependencies without notices.
  - The Linux patcher: `licenses/` holds the MIT and notice texts for .NET, Avalonia, SkiaSharp/HarfBuzz, MicroCom and Tmds.DBus, which are combined into `Ironhaven-Patcher-Linux-NOTICES.txt`. The bundled Inter font was dropped (system fonts are used), and Avalonia build telemetry is turned off.
- Tests: `test/licensing.test.mjs` (7) checks permissive licences for runtime dependencies and their dependencies, CC0 or recorded provenance for art, AI disclosure, notice coverage, the ffmpeg swap with hash checks, no MP4 video, patcher notices without bundled fonts, and that the register contains the Steam disclosure.
- Owner actions still open: the Steam AI content survey, the name check, and repository visibility.
- On the prototype branch the Linux package smoke tests still fail, because `scripts/windows-smoke-world.mjs` and the mod smoke use one-tile layouts (part of the legacy test rewrite).

### 2026-11-25 — Claude Code — Nordic summer harbour, phase A: asset pipeline and daylight

- **Owner decisions (25 Nov 2026):** the game may be several GB. The minimal-size, code-drawn art is a browser-era leftover and must go. Theme: **Nordic summer harbour** (bright daylight, painted timber, darkness arrives with the swarms). Art is made with Blender. Codex notes that the editable creature models are on `main` (`docs/design/coastal-creatures.blend`) and that changes must be exported with `scripts/blender/build_coastal_assets.py` to `public/art/coastal-meshes.json` before they show in game. The owner says the monsters need some love.
- Implemented (prototype branch):
  - `assets/manifest.json` pins 14 CC0 Poly Haven PBR surfaces (2K colour, normal and ARM maps) and a summer HDRI by size and MD5, with source and licence.
  - `scripts/fetch-assets.mjs` downloads and verifies them into `assets-cache/` (git-ignored, about 122 MB) and writes `ASSET-LICENSES.txt`. `npm run build` copies them to `release/assets`, and both platform packages ship them at `resources/app/assets`. The Electron `ironhaven://game/assets/` handler serves only files inside that folder.
  - `public/summer-world.js` adds daylight (warm high sun, a light sky, thin haze, a toned-down grade, the HDRI as environment light) and a ground shader blending five CC0 surfaces (grass, meadow, sand on the shore, granite, gravel around the colony). It uses seven samplers so it stays within the 16 WebGL texture units alongside shadows; the first version broke shader linking.
- Tests: `test/summer-assets.test.mjs` (5) covers the manifest (licences and checksums), the shipped files, the path-safe asset handler, the ground shader's sampler budget and fallback path, and daylight values. The full suite has 180 passing; the 61 legacy one-tile tests still fail on this branch.
- Evidence: `docs/design/summer/phase-a-daylight.jpg` (Linux SwiftShader). Next: phase B, the monsters in Blender (Codex's `.blend`), then summer-painted buildings at the new sizes.

### 2026-11-25 — Claude Code — test coverage for recent work

- `test/footprints.test.mjs` (10 tests): footprint sizes; every cell maps to its building for lookups and commands; whole-area placement; drills need a deposit cell under them; output at the edge-tile; work rate and cost scale with size; a minimal drill → smelter → warehouse chain delivers; island and starter deposits fit rows of 3×3 drills; the review factory places with no errors and stocks its warehouses; the rebuilt starter chains deliver plates and gears.
- `test/presentation.test.mjs` (7 tests): removed hostiles fall and then vanish; a mass removal spawns no bodies; a hit recoils, flashes and settles (this exposed a weak first-frame flash, now a linear fade); the walk cycle follows distance covered; coastal mist layer; the colour grade's strength mix; roof trade signs on factories only.
- `test/interface.test.mjs` (+3 tests): net rate per minute in the resource bar; recipes and upgrade prices with material icons; the theme is active and co-op is offered without port forwarding.
- The legacy tests that assume one-tile buildings still fail on the prototype branch and are being rewritten next.

### 2026-11-25 — Claude Code — multi-tile buildings and a larger map (prototype on branch)

- **Owner decisions (25 Nov 2026):** make the map much larger and let buildings differ in size. **Old saves do not need to stay compatible.** The owner asked to build it and show the result.
- Prototype on `ccr-6dd57fd4-9a8hab` (**not on `main`**: 61 of 216 tests assume one-tile buildings and exact old rates and must be rewritten first):
  - `FOOTPRINTS` in `public/shared/sim.js`: square, odd sizes, anchored on the centre tile. Belts, hubs, walls, lamps and turrets stay 1×1. Drills, smelters, assemblers, foundries, circuit assemblers, sawmills, generators, the lighthouse and all recipe and harbour machines are 3×3. Warehouses and component factories are 5×5.
  - `buildingGrid` maps every footprint cell. Placement checks the whole area: it must be on land, free and clear of trees and rocks, and drills need at least one deposit cell under them. Machines hand over output at `edgeTile` (just outside the middle of the output side) and accept belt input along their sides. Belts and dispatch hubs work as before.
  - Work rate and power scale with `footprintOutput` (3×3 = 4×, 5×5 = 9×) and construction cost with size (3×3 = 3×, 5×5 = 6×), so one large machine replaces several small ones.
  - The build area is 385 tiles across (`BUILD_EDGE` 192), the island is 1.5× larger, and the lighthouse reach is scaled to match. Owner follow-up: deposits must be larger for 3×3 drills. Seams are now irregular blobs of radius 9–12, and the four starter fields are about 195 tiles each (room for 12–16 drills; previously about 30 tiles). The starter chains are rebuilt for 3×3 machines.
  - Rendering scales models to their footprint (height ~ f^0.62) and keeps signs and port arrows at a readable size. Selection, placement cursor and ghost preview show the full footprint. Picking and commands find a building from any of its cells.
- Evidence: `scripts/footprint-demo-world.mjs` builds a factory like the owner's screenshot. It has six 3×3 drills on an iron field, a dispatch column feeding eight 3×3 smelters and two 5×5 warehouses. It places with 0 errors and delivered about 400 plates in its first 45 s. Captures are in `docs/design/footprints/` (Linux SwiftShader).
- Next, before `main`: rewrite the failing tests around the new layouts, then the tutorial targets, balance re-measurement, copy/move tooling checks and real per-size building art.

### 2026-11-25 — Claude Code — readability over realism (playtest feedback)

- Owner reminder: playtesters found the factories hard to tell apart by appearance during play, and ore deposits hard to locate and outline. **Readability takes precedence over realism** in the visual overhaul.
- Deposits now sit on mineral-stained ground: rounded, mottled, merging patches (`depositStain` in `public/render.js`) in rust (iron), verdigris (copper) and coal black under the outcrops. This gives a clear location and outline at play zoom while staying natural; the outcrops regained some colour.
- Factories carry a painted trade sign on the roof (`tradeSign` in `public/building-levels.js`) with the building's own pictogram and accent from `BUILDING_IDENTITIES` (shared via `iconPath` in `public/icons.js`). It is lit like the roof and readable at default zoom. Harbour and Lua-mod buildings without `ROOF_HEIGHTS` entries have no sign yet.
- An earlier step in this overhaul hid the HTML type tags at default zoom. The roof signs now carry that recognition in the world itself.

### 2026-11-25 — Claude Code — owner-authorised visual overhaul (in progress)

- **Owner decision (25 Nov 2026):** Claude has full authority to change the look of the whole game and must fix what makes it tiresome to look at: the uniform ground, toy-like boxes without scale, saturated mineral blobs, badge and arrow noise, flat lighting and no wetness, mist or warm window light. The recommended direction is North Atlantic harbour industry, 1890–1940: timber and tar, then brick and riveted iron, then concrete and steel, used as visual progression. Releases still need an explicit owner request.
- First pass:
  - Deposits are weathered, half-buried outcrops with restrained mineral casts: rust for iron, verdigris for copper, black seams for coal.
  - The ground has wet mud and peat variation under a less beige wash.
  - Port arrows are smaller painted-metal plates.
  - Building type tags show only when zoomed in closer than the default (zoom < 12) or for the hovered or selected building. Two interface tests now zoom in first.
  - A display-space colour grade (`public/color-grade.js`, after `OutputPass`) adds slight desaturation, cool shadows and warm highlights, a soft curve, a vignette and fine grain.
- Next: building scale and era materials, sea mist, wet sheen and warm window light. Each step gets before/after captures.

### 2026-11-25 — Claude Code — 0.22.0 release request

- **Owner decision (25 Nov 2026):** merge the HUD layout, animation and transition work to `main` and **publish to the patcher**. This is an explicit release request. Claude chose public version `0.22.0`, a three-part version for the patcher, because the release adds Linux, internet co-op, the new UI, animation and the difficulty pass.
- It is the first release with Linux assets (`Ironhaven-Linux-x64.tar.gz`, its manifest and `Ironhaven-Patcher-Linux`). The Windows patcher is rebuilt from the platform-neutral sources and keeps the same manifest format, so existing Windows patchers keep updating. The release workflow verifies the published installation on both platforms before promoting it to latest. **Published:** [v0.22.0](https://github.com/Guffy-dk/Ironhaven/releases/tag/v0.22.0) from `cfbe3ef` (game code identical to the CI-verified `b67548d`, plus the release workflow and context). [Release run 45666047691](https://github.com/Guffy-dk/Ironhaven/actions/runs/45666047691): tag, Linux build, Windows build and publish, published-install verification on Windows and Linux, and promotion to latest all succeeded.
- The cloud session's git proxy refuses tag pushes (HTTP 403). With owner approval ("Nr 3"), the release workflow gained `workflow_dispatch` inputs `tag` and `commit`. A first job checks that the commit is on `main`, that `package.json` matches the tag and that the tag does not exist yet. It then creates the tag through the refs API (a git push and the API are both refused for a commit whose workflow files differ from `main`; release the current `main` head), and the unchanged build, verification and promotion jobs run on that exact commit. Tag pushes still work as before.

### 2026-11-25 — Claude Code — presentation-only animation (approved for 0.22.0)

- Owner request: more life in monsters and in belt cargo entering and leaving machines, with no gameplay change. The owner approved it together with the HUD layout for 0.22.0.
- `public/coastal-hostiles.js`: body bob, lean and sway synced to the stride; an attack lunge from the existing cooldown; a 0.22 s hit flinch with a flash when HP drops; and a 1.1 s topple, curl and sink for hostiles that disappear. Batches of more than 40 removed at once are skipped, which covers loads and resets. The shadow-update trigger still follows living hostiles only.
- `public/render.js`: cargo grows out of a machine outlet onto the belt, shrinks as it nears a machine it feeds, and a short ghost slides into the machine after the simulation hands it over. Nothing reads back into the simulation, and the simulation files are unchanged.
- Review material: `scripts/animation-demo-world.mjs` builds a running review fixture (two long ore lines and sturdier hostiles; fixture only). The 20 fps clips in `docs/design/animation/` are Linux SwiftShader renders, not Windows captures. Capture lesson: Playwright's `clock.install()` keeps running in real time, so call `clock.pauseAt()` or the game simulates roughly 20 times too fast between screenshots.
- Checks: 216/216 tests, build, and render regression with no errors.
- Follow-up after owner feedback ("more realistic, smoother"): the hostile gait follows the distance actually covered, eases between standing and walking, recoils with a damped spring and falls on an eased curve. Cargo faces its direction, rides the rollers and eases into and out of machines. The UI gained CSS transitions: panels, dialogs and alerts fade or glide in, controls respond on hover and press, and `prefers-reduced-motion` disables all of it. Entrance animations deliberately have no backwards fill, so the HUD stays visible if animations are throttled. The dock now fits at 1280 px width. `docs/design/animation/ui-transitions.mp4` was filmed by stepping the Web Animations API.

### 2026-11-25 — Claude Code — UI redesign theme in the real game (approved and merged)

- After the rejected drawn mockup, the owner approved prototyping in the actual game, with approval based on real screenshots.
- `public/ui-theme.css` layers over `style.css` (body class `ih-theme`). It uses weathered steel plates with rivets, brass nameplate headers, recessed wells, an amber primary action, and embedded OFL fonts (Big Shoulders Display, IBM Plex Sans Condensed, IBM Plex Mono; licenses in `release/FONT-LICENSES.txt`; CSP gains `font-src data:`). The top bar now shows a net rate per minute next to every resource. Material icons stay on every cost. No element ids changed; 216/216 tests pass.
- **Owner feedback (25 Nov 2026): "Det er meget bedre"** (much better). The visual direction is accepted, and the owner approved merging the theme to `main` on 25 Nov 2026. Next: layout restructure and the remaining screens, shown with before/after evidence.
- Evidence: Linux Chromium renders of the built game (not Windows captures), before and after, in `docs/design/ui-redesign/compare-*.jpg`. The layout is mostly unchanged so far. Moving and restructuring panels is the next step if the owner approves this visual direction.

### 2026-11-25 — Claude Code — UI redesign mockup rejected

- The owner asked for a complete UI redesign, with a mockup to approve first, because the current UI looks quickly AI-made. Claude's first mockup, "Harbour Instruments" (slate panels, amber actions, a swarm clock, an inspector panel and a pause menu with saves and co-op; a private claude.ai design canvas), was **rejected by the owner as poor**. Do not implement it. A new attempt needs a clearly different and more detailed direction, approved before any implementation.

### 2026-11-25 — Claude Code — Windows and Linux desktop, internet co-op, two-platform patcher

- **Owner decisions:** build for Windows and Linux, not macOS. Co-op must work without NAT/port configuration. Make a patcher for Windows and Linux now; Steam comes later. Remove browser-era leftovers.
- **Implemented and merged to `main` with owner approval (25 Nov 2026):**
  - Linux package: `scripts/build-linux.sh` produces `Ironhaven-Linux-x64.tar.gz` and its manifest. The launcher `desktop/linux/ironhaven.sh` disables Chromium's OS sandbox only when the system blocks both unprivileged user namespaces and a root-owned setuid helper, or when running as root. The page keeps context isolation, CSP and no Node access.
  - Co-op: `public/network.js` uses public STUN servers. The invitation and answer codes are unchanged. `scripts/check-coop-stun.mjs` checks for a public address in CI (`continue-on-error`).
  - Patcher: the shared logic in `desktop/patcher/Updates.cs` is platform-neutral. `PlatformWindows.cs` keeps the published ZIP/.NET Framework behaviour. `PlatformLinux.cs` (.NET 8) installs tar.gz, keeps execute bits and strips setuid, and rejects links and paths outside the game folder. The Linux UI is Avalonia (`desktop/patcher/linux`), built by `scripts/build-linux-patcher.sh` as `Ironhaven-Patcher-Linux`.
  - CI has a Linux job. The release workflow builds Linux, publishes both platforms in one release, verifies the published install on both, and only then promotes to latest. The release gate is unchanged: tags require an explicit owner request.
  - Removed the browser HTTP/WebSocket server (`server.mjs`), its test, `npm start`/`dev` and the `ws` dependency. Updated texts in README, UI, mod guide and package metadata.
- **Verified locally (Linux container, software rendering):** 216/216 tests, both packaged Linux smoke tests (`--smoke-test`, `--mod-smoke-test`) with captures, Linux patcher tests, installation of the real Linux package through the patcher code and a started smoke test of that installation, and an Avalonia patcher window capture. The Windows patcher sources compile against .NET Framework 4.8 reference assemblies with C# 7.3. They were not run on Windows here, and Windows CI must confirm. STUN could not be verified here because the container blocks UDP; see the CI step.
- **Codex review IH-20261125-difficulty-review:** no conflicts. Its suggested regression for the next swarm timer and the walker HP at swarms 5 and 10 was added. Still open from it: a fully upgraded single-turret probe, a human Standard session, a matrix rerun on main, and a test that loads a pre-change save mid-attack.
- **Still browser-era / next steps:** saves still live in Chromium `localStorage` inside Electron (move to files under the user-data folder, with migration; needed for Steam Cloud). Save export uses a download link (use a native save dialog). The game is still served as one inlined HTML bundle. The Linux patcher needs a desktop menu entry. No TURN relay.

### 2026-11-25 — Claude Code — difficulty pass for enjoyment

- **Owner request:** balance the game so it is not too hard to be enjoyable; Windows-only, no browser product. This supersedes the earlier balance runs' practice of always keeping game values unchanged.
- **Implemented and merged to `main` with explicit owner approval on 25 Nov 2026:** Standard preparation 120 s and 110 s between swarms. Relaxed 160/135 s. Veteran keeps Standard timing and changes to 1.15×/1.08×/1.10×. The count exponent is now 1.45 (was 1.55), HP grows 3%/swarm (was 3.5%) and the late damage multiplier is `1.05+0.01·(w−8)`. The first Abyss walker (swarms 5–9) has 60% HP.
- **Verified (scripted bots, not humans):** default matrix with 4 victories in 27 ordinary Standard/Veteran campaigns before the change. After it, all full Standard strategies win 21/21 and Veteran wins 3/4. Holdouts 3301/5557 won 14/14 full strategies. Single gun and no_artillery still lose. 215/215 tests, build and render checks passed. [Report](docs/playtests/balance-2026-11-25-difficulty.md).
- **Unresolved:** human playtest of Standard. If it is too easy, adjust the count exponent first. No Windows build or patcher release was requested. Codex review was requested as `IH-20261125-difficulty-review`, but the GitHub workflow stopped because the `OPENAI_API_KEY` secret is missing. The owner approved the merge without waiting for it. The balance agent's 25 Nov 01:27 run measured the old values; later runs measure the new ones and are not comparable to earlier controls.

### 2026-11-24 — Codex — 0.21.3 patcher release

- The owner authorized a patcher release of the verified logistics and electronics changes. Public version `0.21.3` includes faster Dispatch hubs, Component factory warehouse feed, electronics upgrade gains, physical timber output and Find turret in ammunition warnings. The release uses the existing `0.21.2` patcher binary and verifies the exact published Windows installation before latest promotion.
- [Release run 45440539360](https://github.com/Guffy-dk/Ironhaven/actions/runs/45440539360) passed automated tests, Windows startup and installation of the published ZIP, then promoted [v0.21.3](https://github.com/Guffy-dk/Ironhaven/releases/tag/v0.21.3) to latest. Source `4542f55`. The Windows ZIP is 198,738,876 bytes with SHA-256 `8828edbf039afa4d03ab6f84ff6ae4cf080229893d49c921daad097c2e452d64`. The downloaded patcher matched `v0.21.2` byte for byte.

### 2026-11-24 — Codex — electronics upgrades and timber transport

- Stealth requested stronger upgrade gains for circuits and components and reported that wood never reached the Resin kettle on belts. Internal candidate `0.21.2.3` adds 20% of base speed per upgrade to Circuit assembler and Component factory. This gives 2× base speed at level 6 and 3× at level 11. Mines and smelters gain 25% per upgrade and ordinary workshops gain 10%.
- The Sawmill now has a rotatable gold outlet. A compatible attachment receives buffered timber. Without a connected receiver or room in the output buffer for a batch, new wood enters shared stock. Existing unconnected sawmills can still fuel generators. A regression test rotates a Sawmill and proves timber travels over a real belt into a Resin kettle with physical coal input and shared resin output.
- With full ingredient supply for 60 simulated seconds, level-11 Circuit assembler deliveries increased from 29 to 44 and Component factory deliveries from 23 to 35. All 215 automated tests, renderer checks and the Windows startup checks passed. The change is on main via [PR #33](https://github.com/Guffy-dk/Ironhaven/pull/33). [Internal Windows build 0.21.2.3](https://github.com/Guffy-dk/Ironhaven/actions/runs/45439218381/artifacts/14942483667) · [Windows captures](https://github.com/Guffy-dk/Ironhaven/actions/runs/45439218381/artifacts/14943625204).

### 2026-11-24 — Codex — Dispatch throughput and component warehouse feed

- Stealth reported slow Dispatch hubs and difficult three-material routing into Component factories. An otherwise open level-one or level-21 belt delivered 20 items per simulated second. One hub or a chain of eight reduced that to 4. Internal candidate `0.21.2.2` uses a two-item FIFO and forwards one existing item per tick. A chain of eight reaches 20 items per second in either building iteration order. Quotas and blocked-output behavior are exercised by the logistics tests, including reopening a save with a blocked hub.
- Matched one-minute steel fixture (seed 417, 16 level-three drills and smelters, eight hubs, 16 foundries and warehouses, 306 supply for 208 load) delivered 68 steel in `0.21.2` and 261 with the candidate. Eight warehouses received steel before and all sixteen after. The fixture uses prepared power and an exact repeated factory layout.
- At a Component factory, point an adjacent Warehouse outlet at the machine and use **Enable warehouse recipe feed**. Feed the Warehouse steel, circuits and gears on up to three separate belts. It supplies the `2 steel + 2 circuits + 1 gear` recipe from its physical stock above the configured reserve. A test verifies physical delivery on three belts and exact local stock accounting.
- The owner considered multiple belt lanes and showed two Component factories flanking one Warehouse. With one fixed outlet, the matched level-one fixture produced 0 and 8 components over 60 seconds. Alternating the existing Warehouse direction at each export opportunity as a test proxy produced 6 at each factory. An optional mode feeding multiple adjacent recipes from one Warehouse is a design proposal.
- At level 11 with level-21 belts, a prepared factory using one collector and eight hubs delivered 334 steel in 60 seconds. Dividing the same 16 production lines across two separate collectors and eight total hubs delivered 518. Both tests had 486 power available and 320 load. Collector arrangements differ in path length and routing as well as capacity.
- [PR #32](https://github.com/Guffy-dk/Ironhaven/pull/32) merged after all 213 automated tests and the Windows checks passed. [Internal Windows build 0.21.2.2](https://github.com/Guffy-dk/Ironhaven/actions/runs/45434071285/artifacts/14941510525) · [Windows captures](https://github.com/Guffy-dk/Ironhaven/actions/runs/45434071285/artifacts/14940930814).

### 2026-11-24 — Codex — Stealth's steel warehouse report

- The owner clarified that Stealth's report concerns shared steel availability. The screenshot shows a multi-foundry steel line feeding warehouses. The top stock counter is outside the crop.
- Reproduced direct Steel foundry delivery using the `0.21.2` simulation. Six foundries sent 18 steel to three warehouses. Each held six, and the shared counter showed 18. A distant Mortar turret consumed those 18 through an ordinary build command. An empty fourth warehouse could not send any of that shared steel to its adjacent conveyor. All 17 targeted storage and logistics tests passed.
- For physical export in `0.21.2`, open **Details & settings** → **Warehouse output**. Select a material such as **Steel** for a belt. **Adjacent machine recipe** serves a directly connected recipe machine. The outlet uses the warehouse's local stock above its configured reserve.

### 2026-11-24 16:27 Europe/Copenhagen — Codex — repair reserve experiment

- Simulation `3a54467`, measuring driver `0505827`. 35 earned-resource scenarios. The optional reserve deferred non-lighthouse repairs during combat to leave the cost of one sentry, while other construction remained possible. Paired outcome: 3 bedre, 7 dårligere og 5 lige.
- No balance numbers or release metadata changed. Next isolate persistent power failure and recovery. [Report](docs/playtests/balance-2026-11-24-repair-reserve.md).

### 2026-11-24 13:27 Europe/Copenhagen — Codex — ammo warning navigation

- UI commit `3354fd0`, merged in [PR #31](https://github.com/Guffy-dk/Ironhaven/pull/31) at `2818265`. Internal build `0.21.2.1`. Find turret in the existing ammunition alert focuses and selects the affected turret through the building inspector. The simulation stays at `7dfc892`. 35 earned-resource scenarios on two workers. [Report](docs/playtests/balance-2026-11-24-ammo-shortcut.md).
- The public patcher remains on 0.21.2. Local suite passed 210 tests and [Windows CI](https://github.com/Guffy-dk/Ironhaven/actions/runs/45394771250) captured the selected mortar. Next gather human playtest evidence for the alert in live combat.

### 2026-11-24 10:27 Europe/Copenhagen — Codex — sentry fallback and fuel window

- Baseline `96fe517`, driver `90f2033`. 35 ordinary-command runs on two workers. The optional sentry fallback was exercised in 1 of 15 pairs. Generator comparison reports the first 600 seconds of operation where both measurements covered the window.
- No gameplay or release metadata changes. Next assess whether the existing player-facing ammo warning can point to the affected flank and keep the fallback as a separate test strategy. [Report](docs/playtests/balance-2026-11-24-sentry-fallback.md).

### 2026-11-24 07:27 Europe/Copenhagen — Codex — coal versus marine

- On released source `fbe2f6f` (0.21.2), 35 earned-resource campaigns compared the physical bearing line to ordinary coal power. Coal versus marine campaign rank: 5 bedre, 2 dårligere og 8 lige. The two options differ in build and upgrade availability. Game balance and release metadata kept as checked out.
- Seed 6197 stalled with one spitter and no turret ammo. A normally built sentry cleared the enemy in 22.8 simulated seconds from the saved endpoint. Next test local fallback defense and compare matched fuel, replacement spending and delivered power over a fixed window. [Report](docs/playtests/balance-2026-11-24-coal-vs-marine.md).

### 2026-11-24 — Codex — Loeth Studios launch intro

- Owner requested a short startup film and reusable Loeth Studios branding with detailed reflections, shadow and animation. The internal Windows build `0.21.1.1104` starts with a three-second studio animation. It uses indigo glass, pearl lettering and a moving light strip. Escape skips the animation.
- The Windows shell shows the studio screen while it reads the packaged game and loads enabled mod prototypes. All video and poster data are embedded locally. The original branding and animation sources are in [studio/loeth-studios](studio/loeth-studios/README.md).
- The studio mark is designed for reuse across games. The PSD has four named raster layers, and the SVG contains editable outlines. The Blender project packs its lettering and includes a separate edit timeline. The standalone MP4 is 960 × 540 at 24 fps. Local checks verified the media duration, complete playback, Escape skip and the editable files. [PR #30](https://github.com/Guffy-dk/Ironhaven/pull/30).
- The owner authorized a patcher release with the intro. Public version `0.21.2` combines the intro, compact HUD and material art. The release reuses the `0.21.1` patcher executable and verifies installation of the exact published package before making it the latest version.
- [Release run 45307446818](https://github.com/Guffy-dk/Ironhaven/actions/runs/45307446818) passed automated tests, both Windows startup checks, and installation of the published ZIP, then promoted [v0.21.2](https://github.com/Guffy-dk/Ironhaven/releases/tag/v0.21.2) to latest. The game was built from `fbe2f6f`. The Windows ZIP is 198,737,493 bytes with SHA-256 `2a7be6b17f9c4b8f37f0643fc2ce303fcfe1bdcbeee9a85d63cf8bf19969c25e`. The patcher matches `v0.21.1` byte for byte. [Studio intro captured at Windows launch](https://github.com/Guffy-dk/Ironhaven/releases/download/v0.21.2/Ironhaven-studio.png) · [Harbor Works prices captured in game](https://github.com/Guffy-dk/Ironhaven/releases/download/v0.21.2/Ironhaven-build-costs.png).

### 2026-11-24 — Codex — material icon and build price preview

- Owner approved the material-icon mockup and requested in-game evidence. Internal build `0.21.1.1103` adds the approved illustrated material shapes to the stock bar, build cards, blueprint prices, placement flow and production report. A build price shows each icon with its quantity and highlights the quantity of any missing material. The material name is available on hover.
- The original art and atlas mapping cover 23 existing raw and manufactured materials, with a fallback cargo crate and reuse of known item icons for Lua mods. The offline Windows bundle embeds one 84 KB atlas. [Art source and derivation](docs/design/MATERIAL_ICONS.md).
- The compact HUD and prices were merged after 209 automated tests and the exact Windows build passed. The native game capture shows Harbor Works with a missing iron-plate quantity in red. [PR #29](https://github.com/Guffy-dk/Ironhaven/pull/29) · [Windows captures](https://github.com/Guffy-dk/Ironhaven/actions/runs/45304344267/artifacts/14879788946).

### 2026-11-24 — Codex — compact colony UI preview

- Owner requested less text and fewer windows. Internal build `0.21.1.1102` keeps the inspector out of the way until a building or tool is selected, while retaining an explicit pin. The default view shows small swarm and map panels.
- Colony objectives, team and round bonuses open from Colony details. Building summaries retain price, recipe, status and immediate actions. Details & settings holds description, advanced stats, warehouse exports and other settings. Harbor projects have their own disclosure within the lighthouse inspector. The top bar shows current figures, with flow and reserve available on hover and detailed production in the existing report.
- On-map building markers retain type icons and numeric levels, with names available on hover and selection. The inspector fits its contents and scrolls when expanded. The Escape menu uses short category names.
- Maintains the existing placement, construction, pause, program, tutorial and settings actions. The public `v0.21.1` release is the previously authorized gameplay update. This UI preview uses the internal Windows CI build.

### 2026-11-24 — Codex — harbor industry 0.21.1

- Owner requested at least 14 buildings with new materials, endgame uses and balance tests. The update adds 11 recipe machines, 11 materials, reinforced breakwaters, signal masts and Coast Watch turrets. [PR #28](https://github.com/Guffy-dk/Ironhaven/pull/28).
- Materials run through Industry (N) and Fabrication (J) to Harbor Equipment. The host commissions two grid/depot tiers and repeat coal/copper shipments at the lighthouse. Export reserves protect local warehouse stock needed to fund projects. Existing 0.20.2 saves with the same mods migrate to the additive catalog.
- Owner asked whether calling a swarm early should award a bonus. The current proposed design keeps the shorter wait as the benefit, with preparation time as the tradeoff. The 0.21.1 rules add no early-call reward.
- The owner explicitly authorized patcher release of this build once verified. This authorization applies to 0.21.1. The owner briefly proposed 0.21.1.1101, then explicitly chose 0.21.1 so the existing patcher can install it. The earlier 0.20 version ceiling is superseded for this release. Use the existing tag, published-installation and latest-promotion workflow.
- [Release job](https://github.com/Guffy-dk/Ironhaven/actions/runs/45300955207) completed and promoted [v0.21.1](https://github.com/Guffy-dk/Ironhaven/releases/tag/v0.21.1) after installing the exact public ZIP on Windows. The patcher binary is byte-identical to v0.20.1. SHA-256 `698b7654bf7c82259f78293c476bee93d67b45a6e0e935fcad76c20c54fcf385`. Windows smoke and 209 automated tests passed. [Native harbor QA capture](https://github.com/Guffy-dk/Ironhaven/releases/download/v0.21.1/Ironhaven-harbor.png).
- The full factory connected every new recipe using belts and finite fixture raw materials. With reserves it delivered 170 kits and completed eight commissions within 950 simulated seconds. Low power blocked the chain. The repeatable late-wave pair prompted the Coast Watch power tune, reducing demand from 721 to 601 on a 642 supply. Both variants stayed operational through the horizon with 227 kills in swarm 26.
- The existing 35-case campaign matrix ran with three independent workers, plus two new earned-resource cases. The earned crusher/kiln branch delivered 204 and 207 firebricks without changing the matched campaign outcomes. The entire harbor chain was tested in the prepared factory, while earned progression coverage was limited to the crusher/kiln branch. [Balance report](docs/playtests/harbor-endgame-0.21.1.md).

### 2026-11-23 22:23 Europe/Copenhagen — Codex — industrial fuel comparison

- Current source baseline `6cbfb84`, measurement commit `d4020cc`. 35 ordinary-command campaigns on two workers. Higher coal reserve against the same refining layout yielded 0 bedre, 0 dårligere og 10 lige. Repaired a coal-belt overlap with a planned sawmill in the test layout and reran affected cases. No game code or public release changes.
- Next: commission the complete bearings-to-marine-generator chain using earned materials, record the ongoing trade-off between fuel, bearings and defense, and compare against the matched baselines before tuning recipes. [Balance report](docs/playtests/balance-2026-11-23-industry-fuel.md).

### 2026-11-23 20:25 Europe/Copenhagen — Codex — industrial/modding implementation merged

- [PR #27](https://github.com/Guffy-dk/Ironhaven/pull/27) merged to main at `6cc6863`. Implementation `4596cc3` / internal 0.20.2.2; compact-cost/native-capture polish `4c8fced` / final internal **0.20.2.3**; internal CI artifact retention `3b2fff5`. No simulation/catalog/compiler/campaign changes between the pinned gameplay tests and final UI build.
- [Final CI](https://github.com/Guffy-dk/Ironhaven/actions/runs/45248228613) passed Linux tests/build and native Windows packaging, ordinary smoke/captures and the enabled-example-mod placement/signed-save smoke. Full suite: **203 passed**. The renderer had no page errors/non-finite values at tested zoom/counts through 420 enemies; absolute SwiftShader timings are not hardware FPS.
- **Six final source-pinned earned-resource campaigns**, two parallel workers: 3 victories/3 defeats. Refining produced concentrate in both cases (9 on Relaxed seed 417, 57 on Standard seed 2026); matched outcomes remained victory at 25 and defeat at 24 respectively. Ten earlier exploratory runs included invalid pilot layouts and are not pooled into that final sample. No claim of broad or complete balance. Bearing/marine-power chains have physical accounting tests, not a separately tuned earned-resource campaign policy yet.
- [Detailed report](docs/playtests/industry-2026-11-23.md), [raw six-run results](docs/playtests/industry-2026-11-23-results.json), [Windows log excerpt](docs/playtests/industry-2026-11-23-windows.log), [native industry capture](docs/playtests/images/0.20.2.3-industry-windows.png), [native enabled-mod capture](docs/playtests/images/0.20.2.3-modding-windows.png).
- [Internal Windows ZIP/manifest](https://github.com/Guffy-dk/Ironhaven/actions/runs/45248228613/artifacts/14853689568) retained 14 days; it includes the Modding guide/example. Manual install only; the patcher still points to public **v0.20.1**, rechecked after merge. No release tag/promotion. The recurring balance agent remains paused; this work was the scheduled one-time resumption after the waiting period.
- Next priorities: more holdouts/fuel/power/commissioning evidence and an earned bearing/power policy; then deliberately scoped runtime/mod-management/custom-asset API extensions. Texture redesign, technologies, recycling and harbor expansion remain unfinished/proposed. No claim that the full visual quality gap or end-game depth is solved.

### 2026-11-23 19:46 Europe/Copenhagen — Codex — content/modding work resumed

- The waiting deadline has passed (clock checked: 18:46 UTC). Fetched `origin/main`; baseline remains `27a6062`, with no later Claude changes or local edits observed.
- Branch: `feature/lua-modding-industry`. Scope: a documented Lua data-stage mod API, deterministic content registry, original industrial processing content, installed-Windows loading, save/co-op compatibility checks and integration tests.
- Research refreshed against Factorio's primary documentation and Bob's Metals/Chemicals/Intermediates, Angel's Refining and AAI Containers pages. No third-party mod code/assets will be transplanted.
- Status: in progress, no implementation/results claimed yet. Public patcher unchanged; the six-hour agent remains paused.

#### Implementation checkpoint — internal build 0.20.2.2

- Implemented four original industrial machines/two stored intermediates, Lua data stages, example mod, installed folder/worker loading, signature checks for saves and LAN, documentation and integration tests. Details/limitations in section 10 and [validation report](docs/playtests/industry-2026-11-23.md).
- Local checks: full suite 203/203 passed; focused SDK/industry tests retested after validator hardening (10/10); build and packaged-worker example check passed. Render regression: no page errors/non-finite output across 80/160/420 enemies and zoom 14/44; lamp-placement bounds passed using completed frames. These are Linux/SwiftShader checks, not native Windows evidence.
- Exploratory pilots exposed premature replacement of a working chain and a test-layout collision with a sentry. Corrected the pilot to commission an extra line after earning all required materials and explicitly reject plan collisions. Do not interpret invalid pilots as balance evidence. Final source-pinned playthroughs and native Windows CI are pending at this checkpoint and will be recorded separately.
- No patcher release, public tag, latest promotion or restart of the paused recurring agent.

Add new entries above old ones. Suggested entry fields: date/time/timezone, contributor/tool, branch/commit, request/decision and reason, scope/files, validation actually run, remaining issues/blockers, next step. Link detailed data elsewhere. State whether pushed/merged and distinguish internal build from public version.

### 2026-11-21 — Codex — establish common memory

- Requested by owner: a GitHub Markdown file holding project context so Claude Code and Codex share decisions and work through one file. Owner clarified that private chat access is unnecessary if the file is the shared brain.
- Reconciled conversation decisions, code at `2b9d151`, current automation prompts/status and public release metadata. Preserved latest GitHub balance reports/AGENTS guidance rather than replacing them with the older local checkout.
- Scope: this shared document, agent entry points, saved art-direction skill, research notes and historical-handoff notices. Documentation only; gameplay, assets, dependencies, versions and release channel unchanged.
- Validation: documentation link targets and Git whitespace/diff checks; no new claim of running gameplay tests or Windows captures. The final handoff reports the actual GitHub publication result.
- Next: both agents read/update this file. Preserve the implementation pause; after it expires, reconcile actual branches and scope before starting the deferred content/modding work.
