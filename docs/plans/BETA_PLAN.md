# Ironhaven Godot — plan to a beta test (written 1 Dec 2026, execution starts Wed 2 Dec 2026 06:05)

Owner, 1 Dec 2026: "Keep track of all things and ideas, and first start to execute them on Wednesday at 6:05 AM.
Make the game ready for a beta test, not just a preview. Still only log your process, so it can be done on Wednesday."
The owner was at 88 % of the usage limit; nothing below is implemented yet unless marked done. Work log at the end.

## State at hand-off (branch `ccr-6dd57fd4-9a8hab`, last commit 944bdcc)

Done and verified (SHARED_CONTEXT entries 29 Nov – 1 Dec): title screen (Continue / New game / Settings / Quit),
difficulty Easy/Normal/Hard, new game from nothing (lighthouse + stock + sentries), end screens (Try again / Main menu),
box + Shift selection with group panel (upgrade/pause/repair/dismantle all, U/P/Q), first-steps guide (8 goals),
belt bridges, connected barricades, 3 s repair rule, rigged animated hostiles, damage numbers and health bars, survival
bot (wins Easy and Normal from nothing, Hard to swarm 13), fps fix for big swarms, sharper rendering, detailed turrets,
Godot-only patcher that reads preview tags correctly. Tests: SimChecks 206/0, node 42/42, in-game `--uitest` 27/27.
Preview 0.2.2 is on GitHub as a prerelease; **nobody is invited; no release or patcher promotion without the owner's
explicit word.**

## Beta exit criteria (what "ready for a beta test" means here)

1. A new player can start, learn and finish a Standard game without outside help (title → difficulty → field guide →
   25 swarms → victory screen, or a clear defeat screen with retry).
2. No dead buttons, no soft-locks, no crash in a 3-hour session; every menu page works (in-game click test).
3. Sound and music with volume settings; display, resolution, UI scale and key settings remembered.
4. Saves: several slots, autosave, a checkpoint before each swarm, retry from it.
5. Building is pleasant: belt route preview with corners, copy/paste, move, undo, group upgrade, clear refusals.
6. 60 fps at 1080p on the owner's RTX 5070 with 200+ hostiles; benchmark recorded.
7. Balance: about 35 automated runs over difficulties, strategies and seeds (report on GitHub); Relaxed and Standard
   winnable by the bot, Veteran hard but not hopeless; a weak single-turret control loses.
8. An internal build with commit id, build id, test artefacts and a short beta-tester guide (controls, known issues,
   how to report bugs). The owner decides when and to whom it goes.

## Phase 0 — playable and fun FIRST (owner, 1 Dec 2026, last words before the pause: "the game's current state is
## literally unplayable and unfun")

Nothing in phases A–C matters until a person enjoys the first 30 minutes. Start Wednesday here:
0.1 **Play it by hand** on the owner's PC (computer use; real mouse and keyboard, a plain launch through the title,
    Standard) for 30–45 minutes. Write every moment of confusion, waiting, fiddliness or boredom into the work log with
    the time it happened. Also play Relaxed for 15 minutes as a first-time player would.
0.2 **Diagnose against known fun factors** of the genre and fix the worst first. Likely suspects to check, not assume:
    - Pacing: is there anything to do in the first 4 minutes? Factorio and They Are Billions give the player a working
      loop within the first minute (hand-mining / a starting command centre producing). Consider a free starter iron
      drill + smelter pair at the ore field on Relaxed/Standard, or much faster level-1 machines early.
    - Costs vs income: can the player afford their second and third machines quickly enough to feel growth?
    - Building friction: placement precision, belt laying, rotation, finding which side is input/output, readable arrows;
      the build bar's 9 production cards at once may overwhelm — unlock/reveal progressively.
    - Feedback: does each action visibly do something (sound is missing entirely — that alone makes a game feel dead;
      bring B1 sound forward into phase 0 if the hand test agrees), numbers rising, smoke, items moving.
    - Combat: can the player see the swarm coming and understand why buildings die; are turrets satisfying (sound,
      muzzle flash, impact); is defence too automatic or too punishing.
    - Clarity: what to do next (first-steps guide), why a machine stops, where the swarm lands.
    - Camera: start position (it opens at -16,2, not on the lighthouse), zoom range, edge pan.
0.3 Fix the top 5 issues from 0.1/0.2, then play again and compare. Repeat until a 30-minute session has a clear loop:
    build → see production grow → prepare for the swarm → fight it → expand. Log before/after in the work log.

## Content and swarm rhythm (owner, 1 Dec 2026)

"There is too little to do in the game. Swarms must come with longer between them, but also be harder." See
**docs/plans/CONTENT_IDEAS.md**: 35 ideas (production, components, logistics, power, defences, support/harbour) and the
new rhythm (about 4–5 min between swarms on Standard, larger, mixed, typed swarms with elites and a boss every fifth).
(2 Dec 2026: a full proposal for research and a longer campaign is in **docs/plans/RESEARCH_AND_LONG_GAME.md**, **approved by the owner 2 Dec 2026** with eras as dearer research; the Research office now comes first in the content wave.) Fold the rhythm into phase 0 balance; pick the first content wave (Sorter, Overflow gate, Searchlight, traps, Gate,
Research office with tiers, Charcoal kiln, Ore crusher, Rivets, Shells, Accumulator, swarm types, Fog Spitter) after
the hand test. **Owner approved this order on 2 Dec 2026 ("Your suggested order")**: build the first wave in the
order listed in CONTENT_IDEAS.md after phase 0's fixes, each with a model in three eras, a card, tests and a place in
the bot's plan.

## Phase A — difficulty and building tools (owner's first delivery; acceptance test below)

A1. **Difficulties renamed Relaxed / Standard / Veteran** (data-driven `ColonySim.Difficulties`, saved). Veteran prep
    must be ≥ Standard prep (today Hard has 180 s vs 240 s — fix). The next-swarm timer counts from the end of a fight
    (old Standard reference: 120 s to the first swarm, 110 s after a fight ends). First Abyss Walker milder; later
    walkers tested separately. Keep enum values backward compatible with existing saves (map old names).
A2. **Belt route preview**: while dragging a belt, ghost every tile of the L-shaped route with direction arrows; R / Shift+R
    flips which leg comes first (and turns the route); the whole route is checked first and built all-or-nothing; no
    existing belt is turned by a rejected route; ends join existing belts; corners and merges show direction.
A3. **Copy/paste**: Ctrl+C copies the selection (group or single, belts included) as a blueprint: relative positions,
    kinds, directions, pause state (later: dispatch settings). Never copies materials, ammo, buffers or levels (pastes at
    level 1 — note this in the UI). Ctrl+V shows translucent ghosts of every piece following the cursor, R rotates the
    blueprint, invalid tiles red, the panel shows total price and what is missing; one click places all or nothing.
A4. **Move group** (M or a Move button in the group panel/inspector): ghosts of the group follow the cursor; buildings
    keep id, level, hp, state and cargo where sensible; validation counts the group's own old tiles as free; invalid plan
    is refused; **Shift-confirm packs the buildings that cannot stand there into an inventory** (shown in the build bar
    as placeable "packed" cards, placed free of charge, no duplication). Recently attacked buildings (LastHit < 3 s)
    cannot be moved or dismantled; the lighthouse cannot be moved under attack (decide: lighthouse not movable at all).
A5. **Group upgrade as one transaction**: price of upgrading every member one level shown; if stock covers all, all are
    upgraded, else none, with the exact shortfall ("Need 120 more plate"). (Today it upgrades as many as affordable.)
A6. **Undo** (Ctrl+Z) of the last build action (single, belt route, paste) with full refund while level 1.
A7. **Placement overlays**: turret range circle (with lit range), sawmill 5-tile work area with tree count, lamp radius,
    bridge pairing line to the partner it would join (or "no partner within N").
A8. **Barricades in rows**: drag like belts.
A9. Selection polish: count shown; no conflict with belt drag, placement, middle-mouse pan, UI panels.
**Acceptance test (record results):** one colony per difficulty, save and reload; select a mixed factory, copy, paste
legally, then with too few materials, then over a blocked spot; move an area across its own old place; move a miner off
its deposit (refused) and use Shift to pack it; upgrade and dismantle a group; try build/select keys during an attack and
with a dialog open. Add SimChecks for blueprint/move/undo logic (pure C# in a new `BuildTools.cs`), node source tests,
and an in-game capture mode for each tool.

## Phase B — what a beta tester needs

B1. **Sound and music** (none exists). CC0 sources only (Kenney.nl audio packs, freesound.org CC0 filter, OpenGameArt
    CC0); record each file in `assets/manifest.json` + `docs/LICENSING.md`. Buses: master, music, effects, ambience, UI.
    Effects: build, belt hum (looped, distance-attenuated), drill/smelter loops, turret shots per type, hostile footsteps/
    attack/hit/death, lighthouse horn on swarm start, UI clicks. Music: calm build theme + swarm theme crossfade. Settings
    sliders, remembered. Keep in Godot-native code (AudioStreamPlayer3D pools, max voices).
B2. **Settings pages**: Esc menu split into pages Save & load, Settings (Display: window/fullscreen, resolution, vsync,
    quality, UI scale; Audio; Controls: key rebinding, camera edge-pan and speed; Gameplay: reduce UI motion), Help.
    Separate device settings (graphics/window) from portable preferences.
B3. **Saves**: versioned schema (`SaveData.Version`), slots (list with date, difficulty, swarm), autosave every N minutes,
    rolling checkpoint before each swarm (keep 3), "Retry from before this swarm" on defeat, confirm before overwrite/quit.
B4. **Campaign end**: victory screen with an active **Continue endlessly** choice (same colony, no final swarm, scaling
    continues; endless goals later). Keep the victory recorded.
B5. **Field training**: extend the first-steps guide into a skippable in-world tutorial with on-map highlights (arrow to
    ore field and nearest grove, ghost suggestion), paused countdown until the first drill+smelter stand on Relaxed.
B6. **Diagnostics**: inspector explains missing input / full output / no power / no ammo / next upgrade gain; I opens a
    production report (stock, made per minute, used per minute, net); B toggles bottleneck markers on machines;
    "Find turret" on the out-of-ammo warning moves the camera to it.
B7. **Defence and light**: Pulse needs power and ammo (decide ammo: circuits?) ; power shown as generation / load /
    reserve; beam direction drawn on the minimap; a clear "Resume auto light" button when aimed manually; light rules per
    species; hostiles route around trees (grid A* or flow field over tree tiles; check performance); add **Fog Spitter**
    (ranged, mist; model from the existing blend parts, rig like the others); incoming-swarm panel shows direction, time,
    count by species.
B8. **Quality**: grouped review of in-game captures at several zooms and dusk; fix what looks off; 60 fps benchmark.
B9. **Beta build**: internal build with commit + build id in the title corner and the log; `docs/BETA_TESTERS.md`
    (controls, known issues, how to report); crash log to `user://logs`. Release only on the owner's word.

## Phase C — depth after the beta starts (keep for later; do not start before A and B pass)

Shared storage with physical ownership per warehouse and export reserve; Dispatch hub — **see
docs/plans/DISPATCH_RESEARCH.md** (recommended: keep Splitter, add a small Sorter, rebuild the hub as a smart router
with one rule per output: Any / Only… / Overflow / Off, optional shares, icon plates on the model, port-click inspector); sawmill rotatable output; Send/Receive between machines; output blocking never discards;
industrial depth (ore press, coal finery, bearings, marine generator; harbour chain crusher → aggregate → refractory
bricks, coke, marine alloy, resin, cables, hull panels, hydraulics, freight frames, switchgear, Harbor Equipment);
harbour projects (Harbor Grid, Dock Depot, Resupply Shipment, breakwaters, signal masts, Coast Watch); movable/minimisable
panels; Loeth Studios intro; co-op up to 4 (host-authoritative, no port forwarding); modding (only if prioritised);
Steamworks (achievements, cloud, overlay) and store page (owner approval).

## Research notes (from general knowledge of the games; verify details when implementing)

- **Factorio — building**: ghosts (translucent placement previews) can be placed without materials and get built later
  by robots; blueprints copy entities with their settings (recipes, filters, direction), never contents; Ctrl+C / Ctrl+V,
  R rotates, F/G flip; invalid tiles red; belt dragging follows the cursor and R while dragging changes direction; a
  "pipette" (Q) picks the hovered entity type; undo (Ctrl+Z) reverts the last placements/removals; underground belts pair
  automatically with the nearest matching one in reach; splitters with priority and filter settings. Takeaway: show the
  plan first, commit it whole, keep the player's intent (direction, settings) and never move items with the plan.
- **Factorio — information**: production statistics window (items produced/consumed over time), alerts with a click to
  jump to the entity (out of ammo, no power, under attack), entity status text ("no input", "output full", "low power"),
  power graph with production/consumption/satisfaction. Takeaway: B6 report + jump-to alerts.
- **They Are Billions — waves and difficulty**: the colony survives a set number of days; difficulty scales by map,
  days and "infected population" multipliers and gives a score multiplier; the final wave is announced with a countdown
  and a direction; waves come from map edges and pathfind around obstacles; walls and gates channel hordes; the game can
  be paused at any time to give orders (a key strength). Takeaway: keep pause-anytime, show the next attack's direction
  and size well ahead, let walls shape paths (requires routing around obstacles, B7), consider a score multiplier per
  difficulty for the victory screen.
- **They Are Billions — economy and buildings**: energy grid with towers; buildings need space and food/workers; upgrades
  of structures unlock in a research tree. Takeaway for us: keep the harbour projects as long-term goals (Phase C).
- **Mindustry / Riftbreaker (art bible references)**: readable bullets and clear base failure feedback; defence shown with
  range circles while placing (A7).

## Working rules for the executing session

Read `CLAUDE.md`, `SHARED_CONTEXT.md` (top entries), this file, and the auto-memory before starting. Owner rules: decide
small things yourself, ask only for big/reserved decisions (releases, purchases, paid assets, Steamworks); never trigger a
UAC prompt; the PC can be used freely for real-time tests; look at real game frames with player eyes and fix small
annoyances; tests + SHARED_CONTEXT entry + push with every change; report to the owner in Danish. Work phase A, then B,
in order; keep each step committed and logged below so a later session can resume.

## Work log

- 2026-12-01: plan written; nothing of phase 0/A/B implemented. Execution scheduled for 2026-12-02 06:05 (local time).
  Owner's last verdict: "literally unplayable and unfun" → phase 0 first.
- 2026-12-01: dispatch hub research written (docs/plans/DISPATCH_RESEARCH.md), not implemented.
- 2026-12-01 (owner: "use the rest of the quota"):
  - **Phase 0.1 hand play could not start.** `request_access` resolves only apps in its cached Start-menu list, and the Godot window (process `Godot_v4.4.1-stable_mono_win64`, title "Ironhaven (DEBUG)") is not in it. A user Start-menu shortcut "Ironhaven Dev" was created (`%APPDATA%\Microsoft\Windows\Start Menu\Programs\Ironhaven Dev.lnk`); the list did not refresh in this session. Wednesday: try `request_access(["Ironhaven Dev"])` again. If that still fails, play through capture modes plus scripted input, or ask the owner to grant the app.
  - **A1 done (commit 7ff01d3):**
    - Difficulties shown as Relaxed / Standard / Veteran; enum names Easy/Normal/Hard kept so saves stay compatible.
    - Veteran prep 240 s (= Standard).
    - The next swarm's clock runs only while no hostiles are on the island.
    - First Abyss Walkers at 60 % health before swarm 10.
    - Tests: SimChecks 209/0, node 43/43.
  - **Balance note:** with prep 240 and the clock waiting, the bot now **wins Veteran too** (lighthouse untouched; Relaxed 5462 s, Standard 5080 s, Veteran 4511 s simulated). Veteran needs more pressure after the hand test.
- **2 Dec 00:30 — hand test (Claude, computer use):** computer use is too slow for real time; the first swarm came before a building was placed. The owner says the timer is fine. Fix: Space pauses the game (build while paused). Hand tests now go pause → place → resume.
- **2 Dec 00:35 — hand test round 1 (Claude):** fixed Space pause vs focused buttons, outlet/input arrows (Ports.cs), Z/X/C/V tabs, hotkey ghost, cut-off placement box, sawmill tree count and true rate, roof/tower clicks, wrapping inspector text. Open: straight-only belt drags (A), sparse start trees, double-click zoom, tight early plates (warehouse 180). Next: continue from goal 3/8 (plates home) through the first swarm.
- **2 Dec 00:55 — tutorial (owner request):** skippable tutorial (difficulty-screen toggle, welcome card with the sawmill → drill → smelter order, coach card per goal that pauses the game, highlighted build card, camera + ring on sawmill/drill/smelter spots), plus 'Loading the harbour…'. Hand-checked to step 4; steps 4–7 still to hand-play.
- **2 Dec 06:05 — scheduled Phase 0 session (Claude), part 1: evidence without hand play.**
  - **Hand play blocked again:** in a scheduled run `request_access(["Ironhaven Dev"])` answers "can't be approved during a
    scheduled run". The app is now in the resolver's list. **Owner action:** add "Ironhaven Dev" to the scheduled task's
    allowed apps, or approve it once in a live message, and the next session can play by hand.
  - **Substitute evidence:** (a) real frames (`--start-shot`, `--autoplay=150 --speed=4 --autoplay-shots`) read with player
    eyes; (b) a headless "novice probe" (scratch, not committed): tutorial order, 20 s thinking per building, 1.5 s per
    belt tile, Standard, forest of 16 trees, repairs below 60 %.
  - Probe, Standard, novice follows the tutorial: sawmill 20 s, drill 40 s, smelter 66 s, second line 152 s, assembler 182 s.
    **Never waited for materials (0 s).** Wood hits the 500 cap at 90 s; plates and gears sit at 500 from about 5-6 min.
    → after the opening nothing limits or directs the player: the "boredom" gap. Without guns: lost at swarm 2 (505 s).
    With 2 gun turrets: lost at swarm 6 (21 min, 9 buildings lost). With 8: alive at 30 min, swarm 8.
  - Frames, as a player:
    1. **The swarm cannot be seen.** In fight frames only damage numbers float over a fence; the hostiles are small and
       hidden under tree crowns and behind barricades. Only an accident of the camera shows a red crab.
    2. **The minimap is dead.** It is drawn once at load: no buildings built later, no swarm (the legend says SWARM), no
       view frame. "Where the swarm lands" cannot be read from it.
    3. **Silence.** No sound at all: building, shots, hits, deaths and the swarm horn give no feedback.
    4. **No direction after the tutorial.** Goal 8 "Grow the harbour" is one vague line while storage overflows.
    5. **The build bar shows 9 production cards at once**, five of them for materials the player has never seen (red
       costs in steel, circuits, components). Overwhelming at minute one.
    - Smaller: fps 41-51 calm and 25 in a 14-hostile fight at 4× speed (B8); "DAY 01" never changes.
  - **Top five to fix (in this order):** live minimap with swarm and view frame; hostiles readable through foliage and a
    click-to-jump swarm banner; procedural sound effects (Godot-native, no downloads); a second chapter of goals after
    the tutorial; build cards for unseen materials locked with a clear reason.
- **2 Dec — Phase 0 fixes 1-2 done (Claude):**
  - **Live minimap** (`MinimapOverlay.cs`, `MapMath.cs`): buildings (lighthouse gold, turrets blue), every hostile as a
    red dot, a pulsing ring on the coast where the current/next swarm lands, the camera's view frame; click or drag moves
    the camera. The map now fits the whole island (the north and south coasts were cut off). Legend BASE colour matches.
  - **Readable swarm:** a red chevron over every hostile, drawn through trees and fences, sized to the zoom (one
    multimesh). The swarm banner says "CLICK TO VIEW" and jumps the camera to the fight, or to the next landing.
  - Verified in real frames (autoplay fight frames: every hostile behind the fence is marked; new-game frame: the map
    shows lighthouse, sentries, landing ring and view frame). SimChecks 218/0, node 46/46, `--uitest` 27/27.
  - Next: fix 3, procedural sound.
- **2 Dec — Phase 0 fix 3 done (Claude): sound.** `SoundSynth.cs` (pure C#) synthesises 13 effects at start: build,
  belt, upgrade, refuse, click, shot, heavy (mortar) shot, hit, death, building struck, building fell, lighthouse horn
  (swarm lands), goal chime. No downloads, no licences. `Sound.cs` plays them on an Effects bus from 16 voices with a
  per-effect gap and voice cap; world sounds fade with distance from the camera focus and are silent beyond 1.5 zooms.
  Settings (menu and title): Sound 33 / 66 / 100 % / Off, remembered in settings.cfg. Checked: SimChecks 232/0 (each
  sound audible, ≤0.9 peak, ends silent; falloff), `--uitest` 31/31 (volume cycle mutes the bus; the horn plays when a
  swarm lands). **Not heard by a person yet** — the owner should judge the sounds. Music is still B1.
- **2 Dec — Phase 0 fix 4 done (Claude): harbour goals.** After the 7 first steps (the tutorial ends after the first
  swarm) the left panel becomes "HARBOUR GOALS · n/8": Raise storage (warehouse), Upgrade a machine, Mine copper,
  Make circuits, Make steel, Light the approach (lamp), Hold ten swarms, Hold all 25 swarms. Each has a concrete hint and
  a why-text; a met goal chimes. SimChecks 236/0 (the bot meets all 15 goals in a won Standard game), `--uitest` 31/31.
- **2 Dec — Phase 0 fix 5 done (Claude): locked build cards.** A card priced in a material the colony has never had is
  dimmed and reads "NEEDS STEEL" (tooltip and click: "Make steel first (Steel foundry, Z → 7)", with the refuse sound)
  instead of a red price; it unlocks for good once the material has been in storage. Build rules are unchanged. On a
  new Standard game this locks Coal mine and Component factory (production), Mortar and Pulse turret (defence) and Coal
  generator (power) — fewer than the "five of nine" first estimated, because the starting 30 gears open the foundry and
  circuit cards. Known gap: production totals are not saved, so after a reload a card can lock again until its material
  reappears, and goals counted from production restart (pre-existing; for B3 saves). SimChecks 239/0, node 49/49 (the fix-4 commit had left one node check naming the old last goal; corrected here),
  `--uitest` 31/31; checked in a new-game frame.
- **2 Dec — Phase 0 replay and compare (Claude, real-time autoplay, not hand play):** before, fight frames showed only
  damage numbers over a fence; now every hostile behind it carries a red chevron, the banner jumps to the fight, and the
  minimap shows the north-coast fight (red dots, grey barricade line, landing ring, view frame). New-game frame: locked
  cards dimmed, panel "FIRST STEPS · 0/7". fps unchanged (≈25 at a swarm landing at 4×, 40-53 calm).
  **Phase 0 is not passed:** its gate is a person finding a 30-minute session clear and enjoyable. **Next session:**
  (1) hand play 30-45 min on Standard + 15 min Relaxed once "Ironhaven Dev" is granted, listening to the sounds and
  following the harbour goals; (2) log and fix what that shows (likely next: belt route preview A2 pulled forward,
  storage overflow feedback, sparse trees near the start); (3) only then Phase A.

- **2 Dec 12:30, hand-test rounds 2-3 (Claude, by hand on the PC):** the whole tutorial played through the first swarm (held, 14 hostiles, north) into the harbour goals. Fixed: goals latch (no step back); ports drawn over props with a tile frame; storage inlet arrows with a conveyor in hand; step 4/5/6 marks (outlet, assembler against the lighthouse, gun spot toward the landing); storage-fed machines with a free outlet store their product (gears were stuck); swarm panel always names the landing side; FeedReserve 100 → 200 so a warehouse (180 plates) is affordable with the gears assembler running. SimChecks 243/0, node play 22/0. Next: play the harbour goals, then A2 belt route preview (every belt into storage took two drags).
- **2 Dec 12:45, A2 done (Claude):** belt routes previewed tile by tile, L-shaped with R flipping the corner, ending where they join storage, belts, splitters or a machine's input, checked whole (blocked tile red, wood total) and built all or nothing. Hand-tested on the PC (route into the lighthouse, refusal at a sentry). SimChecks 252/0, node godot-* 39/0. Open: no curved corner model.
- **2 Dec 12:50, A5 + A6 done (Claude):** group upgrade all-or-none with the exact shortfall; Ctrl+Z undoes the last build action (single or belt route) with a full refund at level 1. Undo hand-tested on the PC. SimChecks 258/0, node godot-* 40/0.
- **2 Dec 13:05, tutorial trimmed (owner: only what is unique to Ironhaven):** 4 cards (sawmill by trees, storage-fed machines, swarm landing + gear ammo, light beam); common steps only in the panel; no closing card; a self-closing card resumes the game. Hand-tested; SimChecks 258/0, node 40/0.
- **2 Dec 13:10, A7 done (Claude):** overlays for turret range + lit range, sawmill area, lamp light, bridge partner line, while placing or for the selection; hand-checked turret and lamp. SimChecks 267/0, node 41/0.
- **2 Dec 13:15, A8 done (Claude):** barricades dragged in L rows with preview, price and all-or-nothing build; hand-tested (13-tile row). SimChecks 272/0, node 42/0.
- **2 Dec 13:20, A3 done (Claude):** Ctrl+C/Ctrl+V blueprints (kinds, offsets, facings, pause; level 1), footprint preview green/red, R turns, all-or-nothing with price/shortfall, one undo step. Hand-tested (7 pieces). SimChecks 278/0, node 43/0. Open: see-through models instead of footprints.
- **2 Dec 13:30, A4 done (Claude):** M moves the selection/group free (keeps level), dry-run preview green/red, R turns, Shift+click packs what cannot stand into a saved packed inventory that build cards place free (PACKED ×N); undo of an unpacked piece re-packs it. Hand-tested (drill pack/unpack, 2-drill turned move). SimChecks 290/0, node 44/0.
- **2 Dec 13:40, A9 done (Claude):** live box count beside the cursor (same rule as the selection), a build card drops a half-drawn box; conflicts with belt drag, move/paste, HUD panels and dialogs checked. Hand-tested (box count, drag from build bar). SimChecks 290/0, node 45/0.
- **2 Dec 13:50, Phase A acceptance passed (Claude):** SimCheck per difficulty (paste legal/blocked/too poor, move across itself, drill refused then packed, group upgrade + dismantle, save/reload) 3/3; by hand: keys inert under the menu, save/load keeps placed + packed, build keys work mid-swarm. Capture mode per tool not built (reviewed from live frames). SimChecks 293/0, node 45/0. **Phase A complete.**
- **2 Dec 16:00, B3 + B4 done (Claude):** save slots page (new/load/overwrite/delete with confirm), autosave 5 min, rolling checkpoints before each swarm (3, per colony) + Retry on defeat, save schema v2 (newer refused), old save adopted, confirm Restart/Main menu/Quit when unsaved; victory kept + Continue endlessly (swarm 26+). Hand-tested; SimChecks 308/0, node 46/0.
- **2 Dec 16:10, B9 done (Claude):** build id (commit + time) from the build script into the title corner and the first log line, crash files in user://logs, Help shows build + logs folder and the Phase A tools, docs/BETA_TESTERS.md. No build or release started. Node 47/0.
- **2 Dec 16:25, B6 done (Claude):** Diagnose sentence in the inspector (paused, no ammo, no fuel, power short with numbers, misplaced, output full, missing inputs/reserve), I production report (real span until a full minute), B bottleneck markers, ammo banner with Find turret. Hand-tested (not the ammo banner). SimChecks 316/0, node 48/0.
- **2 Dec 17:10, research and long-game design written (Claude, PROPOSAL):** docs/plans/RESEARCH_AND_LONG_GAME.md — research office and four-tier tree, the Great Beacon instead of swarm 25, Endless start, 5-minute swarms growing with time and research; six owner decisions open (D1–D6). Nothing implemented.
- **2 Dec 17:25, research and long game APPROVED (owner: "Godkend alle"):** D1–D6 as proposed, plus each era (levels 5–8, 9–11) as its own dearer research (design section 3.6). The Research office goes first in the content wave. Not implemented yet.
- **2 Dec 17:35, B1 done (Claude):** recorded CC0 effects (Kenney + OpenGameArt) with synth fallback, calm/swarm music crossfade, waves and gulls, Effects/Music/Ambience volumes; audio manifest pinned by MD5. --uitest 38/0, SimChecks 316/0, node 52/0. The mix has not been listened to by a person yet.
- **2 Dec 18:30, research stage 1 done (Claude):** Research office (key 0), ten researches for the existing buildings, era caps by research (Era II 200, Era III 400), T screen, save v3 with old saves granted what they built; the bot researches and still wins 25 swarms on all difficulties. SimChecks 336/0, node 55/0, --uitest 41/0. Office model is a stand-in. Next: Great Beacon, Endless start, swarm rhythm.
- **2 Dec 18:11, research stage 2 done (Claude):** the Great Beacon (research 300 after Era III and Pulse weapons; 5×5, five stages, the last wins; swarms make for it first) replaces "hold 25 swarms"; Endless start on the New game page; swarms 5 min apart on Standard (Relaxed 7, Veteran 4); threat = 1 + one level per 25 min + research (era +2, tier II/III research +0.5); save v4 (old won saves continue endlessly). The bot builds up to four offices and lights the Beacon in about 2.5 h on all three difficulties. SimChecks 344/0, node 55/0, --uitest 41/0; hand-checked mode toggle, threat line, locked Beacon card. Beacon model is a stand-in.
- **2 Dec 19:05, content wave 1 + B2/B5/B7/B8 for game testing (Claude):** eleven new buildings and eight researches, swarm types, elites, Boss walker, Fog Spitter (reveals itself when it spits); settings in four pages (UI scale, edge scrolling, camera speed, autosave interval, pause in background); field-training rings and a held first swarm on Relaxed; swarm panel by species, accumulator charge, beam on the minimap; research screen scrolls, top bar fits narrow windows, fresnel elite glow. SimChecks 407/0 (bot wins Easy 1.6 h, Normal 4.1 h, Hard 4.4 h), node 55/0, --uitest 52/0, 87–89 fps at 1600×900. Open: pacing spread, stand-in models, key rebinding.
- **2 Dec 19:50, hand-play fixes (Claude):** tutorial smelter ring in line with the drill outlet, full-belt diagnosis, R/Q on the belt under the mouse, gate clickable. node 55/0, --uitest 52/0, content checks 0 failures.
- **3 Dec 01:40, release-readiness hand play batch 2 (Claude):** picking by model, terrain-true cursor, snapping (storage back with auto-turn, slide beside neighbours, feed side first), belts start on the outlet and build what the preview showed, visible plates on belts, building over trees fells them (saved), sawmill kept on load, resting machines, camera and pause restored on load, sea squares fixed. SimChecks 413/0, node 55/0, --uitest 52/0
- **3 Dec 01:50, batch 3 (Claude):** HUD panels take clicks on their text (research, build cards, banners), research lines wrap, mid-game snapshot tool for hand tests (IRONHAVEN_SNAPSHOT). node 55/0, --uitest 52/0, quick SimChecks 0 failed
- **3 Dec 02:30, research from storage, Factorio-style belts, square lighthouse (Claude):** research offices draw from storage above 50, and a click opens research. Belts curve, side-load into the middle and may end on any side of a machine. The lighthouse sits at 0°. node 55/0, --uitest 52/0, full SimChecks all ok (Normal bot 9.2 h, stalls on steel before Beacon stage 5; the same stall shows with the old belt rules).
- **3 Dec 13:40, recovery and steel stall (Claude):** the lighthouse salvages wood and plates up to 45 while storage is nearly empty (generators leave that wood), and prices above capacity say so. The bot keeps the next Beacon stage's materials. Full SimChecks 0 FAIL (Easy, Normal and Hard bots all 1.6 h), node 55/0, --uitest 52/0.
- **3 Dec 16:25, outlet snap (Claude):** a machine aimed up to two tiles short of a neighbour's outlet snaps onto it (hand play: a smelter stood off the drill's arrow and nothing flowed). Quick SimChecks 0 FAIL, node 55/0, --uitest 52/0.
