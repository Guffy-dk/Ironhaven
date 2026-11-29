# Ironhaven 0.22 — game reference for the Godot port

Owner request (28 Nov 2026): read the whole 0.22 code before building more in Godot, because many small changes to buildings and behaviour have accumulated across the versions. This document records what the code actually does, so the Godot game reproduces it and the art matches it. Source read: branch `ccr-6dd57fd4-9a8hab` at `1cf4980` = v0.22.0 (`cfbe3ef`) plus 28 commits. **[proto]** marks behaviour that exists only on this branch (multi-tile footprints, larger map, playtest fixes), not in the released 0.22.0. Code is authoritative; where this summary and the code disagree, the code wins.

## 1. Release history in one view (`public/shared/releases.js`)

0.1 first factory-survival alpha (mining, belts, smelting, gears, sawmills, generator power, walls, turrets, 8 waves, LAN co-op). 0.2 English; north-up camera; WASD; smart Shift routes; belt bends; inventory on dismantle; cyan IN / gold OUT ports; health bars; turret Mk II/III. 0.3 box select and Move (M); ten upgrades for every building; warehouses; copper, steel, circuits, components; draggable panels. 0.4 production diagnostics (I, B); difficulty presets; co-op +10% enemies per guest, 480 cap; checkpoints; 5 s protection after a hit. 0.5 Transfer relays and Dispatch hubs (programmable). 0.6 single attack side per swarm with arrow; one smelter for iron and copper. 0.6.1 starter iron deposit; trees slow hostiles to 45%; R rotates blueprint. 0.6.2 conveyor drag building. 0.7 round bonuses. 0.8 in-world field training; packed starter inventory. 0.9 camera follow; port arrows; copy/paste (Ctrl+C/V); U group upgrade; 5-item output buffers; Send/Receive sharing; barricade auto-connect; drag rows. 0.9.1 colour per upgrade tier (later replaced). 0.10 win at 25 swarms; Core Hunters; mutations; WASD camera; category hotkeys Z/X/C/V + number; coal and coal generators; mortar and pulse. 0.11 procedural 181×181 map; sawmills unpowered; 180 power reserve; sentry vs gun turret split; Space pauses; F dismantle. 0.12 forest openings; tree harvesting; 80% refunds; corner attacks; power HUD. 0.12.1 cheaper upgrades. 0.12.2 four items per belt tile; warehouse output. 0.12.3 local warehouse stock. 0.13 Quarry visuals (timber/brick workshops). 0.13.3 no building limit. 0.14 coastal lighthouse in fog; five coastal species; manual aiming (L); lit range +20%. 0.15 island beacon: 257×257 grid, lighthouse centred, 128-tile 72° beam auto-tracking, landings from 8 sides, separate mineral seams. 0.16 harbor lamps; Shore runners slow (not flee). 0.17 grouped Escape menu, camera speed settings, warehouse deliveries global, conveyor chevrons. 0.18 drill/smelter +25% per level; one shared storage capacity; distinct workshop rooflines; Roman plates; belt trims; mineral labels removed, exact mining tiles on placement; Q/Delete dismantle; Transfer relays removed; hub ports 1–4; 20 belt upgrades; 30 turret levels; Pause/Resume production; lamp shader prewarm, NaN guard. 0.19 mesh packing, workshop batching, shadow reuse, spatial indexes; pulse buff. 0.20 rounded navy UI; per-workshop roof and facade; trade symbols; Show building types; cream 0.16 arrows restored. 0.20.1 Arabic UI level numbers (Roman only on building signs). 0.20.2 ore pressing, coal fining, bearings, marine generator; Lua mods. 0.21.1 eleven harbor machines and eleven materials; harbor projects; breakwater, signal mast, coast watch. 0.21.2 studio intro; material icons on costs; compact HUD. 0.21.3 faster dispatch hubs (2-item FIFO); component warehouse recipe feed; +20% per level for circuit and component; sawmill outlet; Find turret. 0.22.0 Linux; internet co-op (STUN); steel-and-brass UI; animation (walk without sliding, lunge, recoil, fall; cargo eases in and out; UI glides); easier pacing.

## 2. Simulation core (`public/shared/sim.js`)

Deterministic, authoritative, `STEP` 0.05 s (20 ticks/s). Host runs it; guests send commands. Rendering must only read state.

### World and constants
- `SIZE = MAP_SIZE` (from woodland.js), `BUILD_EDGE` (192 **[proto]**; 128 in 0.22.0, the 257×257 grid), `FINAL_WAVE = 25`, `MAX_PLAYERS = 4`.
- `DIRS = [[1,0],[0,1],[-1,0],[0,-1]]`: dir 0 = +x (east), 1 = +z (south on screen), 2 = −x, 3 = −z (north). The 0.22 camera looks from +z toward −z, so +z is screen-down.
- Swarm sides: West, North, East, South, NE, SE, SW, NW (index 0–7).
- Difficulties: relaxed (count .72, hp .85, dmg .75, production ×1.15, prep 160 s, interval 135 s; start 195 wood / 210 plate / 28 gear), standard (1/1/1/1, prep 120, interval 110; start 165 wood / 180 plate / 20 gear), veteran (count 1.15, hp 1.08, dmg 1.1, prep 120, interval 110).
- Resources (stored, shared): wood, plate, gear, copper, steel, circuit, module (shown as "components"), coal, plus mod/catalog items marked stored. Transport-only items: ore, copperOre. Power reserve `resources.power` up to `POWER_CAPACITY` 180.

### Buildings (`TYPES`; hp, power at L1, cost)
| id | name | hp | power | cost | notes |
| --- | --- | --- | --- | --- | --- |
| hq | Lighthouse | 2400 | 0 (supplies 18 +3/level) | — | main store and power, beam |
| belt | Conveyor | 65 | 0 | 1 wood | 4 items/tile, 21 levels |
| drill | Iron drill | 200 | 3 | 15 wood, 10 plate | must touch an ore cell |
| copperDrill | Copper drill | 220 | 3 | 15 wood, 18 plate | copper cell |
| coalMine | Coal mine | 240 | 4 | 36 plate, 6 steel, 6 gear | coal cell |
| smelter | Smelter | 250 | 3 | 12 wood, 12 plate | ore→plate 1.6 s; copperOre→copper 2 s; one smelter does both in arrival order |
| assembler | Assembler | 220 | 4 | 15 wood, 25 plate | 2 plate→gear 2.4 s |
| foundry | Steel foundry | 300 | 4 | 30 plate, 5 gear | 3 plate→steel 3.5 s |
| circuitLab | Circuit assembler | 240 | 4 | 25 plate, 5 gear | 2 copper + 1 plate→circuit 4 s |
| componentFactory | Component factory | 320 | 6 | 35 plate, 10 steel, 8 circuit | 2 steel + 2 circuit + 1 gear→module 5 s |
| sawmill | Sawmill | 180 | 0 | 12 plate | trees within radius 5; 3 wood per 3 s × sqrt(trees/6) × speed; rotatable outlet |
| generator | Generator | 300 | — | 25 wood, 20 plate | 1 wood / 12 s → 18 power |
| coalGenerator | Coal generator | 340 | — | 55 plate, 12 steel, 8 gear | 1 coal / 16 s → 36 power |
| storage | Warehouse | 600 | 0 | 25 wood, 30 plate | local stock, export, recipe feed |
| splitter | Dispatch hub | 160 | 0 | 2 wood, 6 plate, 2 gear | ports 1 in, 2 ahead, 3 left, 4 right; quotas |
| lamp | Harbor lamp | 75 | 3 | 12 wood, 35 plate, 3 gear | fixed level, 6-tile light |
| turret | Sentry turret | 350 | 0 | 12 wood, 16 plate | unlimited ammo |
| gunTurret | Gun turret | 350 | 2 | 15 wood, 22 plate, 3 gear | gears as ammo, 16 shots/gear |
| mortar | Mortar turret | 315 | 6 | 40 plate, 18 steel, 6 circuit, 8 gear | splash r 2.25, 4 shells/gear |
| pulseTurret | Pulse turret | 360 | 9 | 45 plate, 20 steel, 15 circuit, 4 module | splash r 1.6, short range |
| wall | Barricade | 700 | 0 | 5 wood, 2 plate | drag rows, auto-connect |
| basaltBreakwater | Reinforced breakwater | 1150 | 0 | 5 firebrick, 3 hull, 2 resin | barrier |
| signalMast | Coastal signal mast | 125 | 7 | 4 cable, 3 switchgear, 3 alloy | fixed level, 10-tile light |
| coastWatch | Coast watch turret | 300 | 5 | 8 alloy, 4 hull, 4 switchgear, 2 bearing | long range, piercing |
Plus catalog/mod machines from `industry-catalog.json` (ore press, coal finery, precision workshop, marine generator, harbor machines; see section 3).

### Footprints **[proto]**
`FOOTPRINTS`: hq, drill, copperDrill, coalMine, smelter, assembler, foundry, circuitLab, sawmill, generator, coalGenerator = 3×3; storage, componentFactory = 5×5; any other recipe machine or generator = 3×3; belts, hubs, walls, lamps, turrets = 1×1. Anchored on the centre tile. `footprintOutput`: 3×3 = ×4 work rate, 5×5 = ×9; power output of generators also ×footprintOutput. `FOOTPRINT_COST` 3→3×, 5→6× (construction). `edgeTile(b,d)` = the tile just outside the middle of side d: output goes there, and belts feed in along the sides. Placement checks every cell: dry land, free, no trees or rocks; extractors need at least one deposit cell under them; sawmill needs trees within 5.

### Upgrades and levels
- `MAX_UPGRADES` 10 → ordinary buildings level 1–11; belts 20 upgrades (level 1–21); turrets 29 (level 1–30); lamp and signal mast fixed.
- Unlock by swarm: ordinary `UPGRADE_SWARMS=[0,0,1,3,5,7,10,13,16,20,23]` (level n+1 needs swarm UPGRADE_SWARMS[n]); turrets ceil((level−1)·24/28); belts level−1.
- Cost: ordinary `base × 0.7·1.45^(level−1)` per resource (rounded, ≥1), +(level−1) plate, gear ceil(level^1.4) from L2, steel ceil((level−2)^1.7) from L3, circuit ceil((level−3)^1.6) from L4, module ceil((level−5)^1.5) from L6. Turrets use `.55+.15L+.025L²` scaling, module from L15; gun turret uses `TURRET_LEVELS` cost (plate 12+7n, gear 2+2n). Generators and hq: `n·0.65·1.45^level` + plate 5·L^1.35, gear L^1.25, steel and circuit from L3. Belts: L1 1 wood; then wood 1.25L, plate .8L, gear L/3 from L5, steel L−9 and circuit from L11.
- Effects: max HP ×(1+0.25·(L−1)) for non-turrets; power use ×(1+0.1·(L−1)) (turrets ×0.2 except coast watch); production speed +25%/level for extractors and smelter, +20% for circuitLab and componentFactory, +10% for others; generator burn rate ×(1+.12(L−1)) and power ×(1+.3(L−1)); warehouse capacity 200+30(L−1); hq power 18+3(L−1), storage +30/level; belt travel ticks `4·2^(−(L−1)/10)` (0.20 s/tile at L1 to 0.05 s at L21).
- Turret stats (`TURRET_LEVELS`, n = level−1): hp 350+55n, damage 28+3n, range 10+0.1n, interval .38/(1+.025n). Sentry: hp 350·(1+.14n), damage 14·(1+.065n), range 7.5+.1n, interval .64/(1+.02n). Mortar: damage ×1.6, range +2, interval ×3, radius 2.25. Pulse: damage ×1.1, range −3, interval ×1.05, radius 1.6. Coast watch: damage 48+3.2n, range 14+.06n, interval .9/(1+.016n), piercing.
- Group upgrade (U) upgrades a selection of one type in one transaction. Dismantle refunds 80% of construction plus upgrades, with fractional remainders carried.

### Logistics
- Belt: `BELT_CAPACITY` 4 items, spacing 1/4; cargo keeps `itemProgress`, the unspent fraction carries to the next belt. Inputs from any side whose neighbour points at it; output at `edgeTile(dir)`.
- Dispatch hub: capacity 2 (FIFO); program `{machine, forward, return}` quotas 0–100, bypass, filter (auto = what the machine on port 3 uses, any, or an item), buffer 1/2/4 recipe cycles. Ports: input = behind (dir+2), machine = left (dir+3), forward = ahead (dir), return = right (dir+1). Player-facing numbering 1 input, 2 ahead, 3 left, 4 right.
- Machines buffer up to `OUTPUT_CAPACITY` 5 outputs; hand over one item per tick to the edge tile. Send/Receive sharing between adjacent same-type machines facing the same way.
- Warehouses: deliveries count immediately in shared `resources`; `stock` records the local subset. Export one material (or `recipe` feed for the machine it faces) every 8 ticks from local stock above `exportReserve` (0–199). Accept finished goods from any side, but not from another warehouse. Shared capacity: 500 + 300·depot tier + 30·(hq level−1) + Σ warehouse capacities.
- Sawmill outlet: to a belt, warehouse, hq, a recipe that takes wood, a hub facing the same way, or a sharing sawmill; otherwise wood goes to shared storage.
- Machine inputs hold up to 4 recipe cycles of each ingredient (`cycles`).

### Power
Total = hq output + generators with fuel in shared storage + 24·grid tier + round bonus power. Buildings are powered in list order until the budget runs out; the reserve (≤180) covers shortfalls and refills from surplus. `disabled` (Pause production) uses no power.

### Combat
- Spawn: count `min(420, round((10 + 2.8w + w^1.45)·count·(1+.08·guests)))`; hp per hostile `species.health·(35+5w+.09w²)·forecast.health·(armored 1.5)·(first walker before swarm 10: .6)`; forecast health ×(1+.03(w−1)); damage ×(1+.018(w−1))·(w≥8: 1.05+.01(w−8)). Speed (1+.12·(i%4)+.015w)·species.speed, swift ×1.4. From swarm 4: 5% core hunters (as drowned kind) and one wave mutation (armored, frenzied ×1.35 damage, swift) on 22% of others.
- Island landings around the attack bearing ±0.18 rad, 1.5–3.5 tiles offshore.
- Targeting: nearest industry (producers, sawmills, lamps, generators) within 14 tiles, else the lighthouse; core hunters only lamps or the lighthouse. Hostile destination adjusted by species light response. Walk around trees (woodland); at a building cell other than belts/hubs they attack it (barriers take round-bonus reduction). Damage per hit 10 (brute 24, core hunter 28)×damage, cooldown .8 s. Spitters shoot from range, 10×damage every 2.4 s. Hostiles more than 42 tiles from the target and never hit move ×1.85.
- Turrets: nearest enemy within range (×1.2 if lit, ×.82 if mist-obscured by an unlit spitter within 3 tiles); splash at 65%; ammo from gears (`shotsPerGear` 16, or 20 with the bonus, divided by the type's divisor).
- Lighthouse auto-aims at the current or next swarm side; `turnLighthouse` turns it. Lit enemies: in the beam or a lamp's radius.
- Round bonuses rotate per swarm: +15% mining, +25% smelting, 20 shots per gear, barricades −30% damage, +45% sawmill, repairs 1 plate, +50% components, +10% production.
- Repair: 4 wood + 2 plate (1 with bonus) for 300 HP.
- Victory after swarm 25 is cleared (`survived`), then an explicit host `continueAfterVictory`. Defeat when the lighthouse falls.

### Commands (host-validated)
build, buildRow (belt drag `planBeltDrag` or A* `planRoute` for belts and barriers, max 128 tiles), rotate, upgrade, upgradeSelection, demolish, demolishSelection (not within 5 s of a hit; never the lighthouse), repair, moveArea (planMove; Shift packs invalid buildings into inventory), pasteSetup (copySetup keeps dir, programs, warehouse export and sharing), clearTrees (8 wood each), toggleProduction, configureWarehouse, configureOutput, configureLogistics, aimLighthouse, autoLighthouse, harborProject, pause / speed (1×/2×) / wave (call swarm early, host only), finishTutorial, cameraTraining, continueAfterVictory.

### Starter colony
`createGame`: lighthouse at (0,0); two chains **[proto: 3×3]**: drills at (−11,0) and (−11,5) on starter ore, belts, smelters at (−6,0) and (−6,5), the second feeding an assembler; a generator at (4,−3), a sawmill at (8,3), four sentries with 24 ammo, and barricade rings. `createExpedition` packs everything except the lighthouse into the host's inventory, establishes the island and starts training.

Construction cost is scaled once at load by `FOOTPRINT_COST` (3×3 ×3, 5×5 ×6, rounded up) **[proto]**, so the table costs above are the 1×1 base values.

## 3. Shared modules

### Hostiles (`hostiles.js`)
| kind | name | health | speed | damage | range | light response |
| --- | --- | --- | --- | --- | --- | --- |
| runner | Shore runner | 1 | 1.2 | .8 | .85 | when lit: 1.4 s slowed to 85% speed, then 10 s rest |
| drowned | Drowned | 1.2 | .78 | 1.15 | .85 | when lit: 2.8 s drawn toward the light source, 10 s rest |
| guard | Shell guard | 2 | .65 | 2.1 | .95 | armour: takes 50% damage until light exposure ≥ .65 s |
| spitter | Fog spitter | 1.1 | .82 | .8 | 5.5 | ranged; unlit spitters mist enemies within 3 tiles (turret reach ×.82) |
| walker | Abyss walker | 8 | .62 | 3.3 | 1.5 | armour: 75% damage until exposure ≥ 1 s; core hunter |
Composition per index i in a wave of n: last hostile of every fifth swarm (from 5) is a walker; from swarm 4, i%9==5 is a spitter; i%7==0 guard; i%3==1 drowned; otherwise runner. Light exposure grows 1/s while lit (max 4) and decays 2/s.

### Lighthouse (`lighthouse.js`)
Island beacon: reach 192 + 3/level tiles **[proto; 128 in 0.22.0]**, cone half-angle π/5 + level·π/360 (36°+), turn speed 0.7π rad/s + .055/level. `LIT_RANGE_MULTIPLIER` 1.2. Attack bearings per side: W −π/2, N π, E π/2, S 0, NE .75π, SE .25π, SW −.25π, NW −.75π (heading measured as atan2(dx, dz)). Presentation only: between swarms the rendered beam sweeps ±0.42 rad around its aim (`idleSweep`) **[proto]**.

### Lamps (`lamps.js`)
Harbor lamp radius 6, signal mast 10; only powered, living lamps light. Hostiles target lamps.

### Island and coast (`coast.js`)
New worlds: ellipse rx 168, rz 156 **[proto; 1.5× the 0.22.0 island]** with a wobbled edge (`1 + .035 sin 5a + .022 cos 9a`). Land needs coast distance ≥ .35; coast height falls to −.94 below the shoreline. Deposits are irregular blobs: starter ore at (7,14) r6 and (−24,−13) r9, copper (26,−18) r9, coal (−25,24) r9, then three rings of ten deposits at radius 58/98/138 cycling ore/copper/coal, r 9 or 12 **[proto sizes]**. Trees and rocks are kept ≥ 30 tiles from the centre; a tutorial grove at x 14–17, z 1–6; sixteen outer groves near radius 141/132. Landings: binary search for the shore along the bearing, then 1.5–3.5 tiles offshore.

### Woodland (`woodland.js`)
`BUILD_EDGE` 192, `MAP_SIZE` 388, spawn edge 192 **[proto]**. Tree tiles are impassable to hostiles (no diagonal corner cutting); they walk straight where possible, otherwise follow a BFS distance field to the target (8 fields cached). Non-belt buildings also block core hunters' routes.

### Field training (`tutorial.js`, version 2) **[proto: five tasks]**
1. Iron to the lighthouse: drill (4,3) facing north, belt (4,2), smelter (4,1) facing west, then a belt route to the lighthouse; done when a plate is produced. 2. Make gears: drill (2,4), smelter (1,4), assembler (1,3), route to the lighthouse. 3. Power and defence: sawmill (7,6), generator (3,−2), lamp (6,−2), sentry (4,−3), barricades (3,−4) and (4,−4). 4. Light the enemy: press L, click a practice Shell guard at (14,−6) until exposure ≥ .7. 5. Take command. A build tool over a marked tile takes the marked direction. Old 11-step saves map through `LEGACY_STEP`.

### Harbor projects (`harbor-projects.js`)
Grid (limit 2): +24 power per tier, cost 10 harborKit + 8 switchgear (doubled for tier 2). Depot (limit 2): +300 shared storage, 8 harborKit + 10 hull. Resupply shipment: 6 harborKit + 6 firebrick → 48 coal + 14 copper, every 150 s, needs a grid or depot first. Host only, not during training.

### Industry catalog (`industry-catalog.json`, compiled from `content/industry/data.lua`)
Extra items: concentrate, bearing, aggregate, firebrick, coke, alloy, resin, cable, hull, hydraulics, switchgear, freightFrame, harborKit.
| machine | recipe | time | power | template / variant (graphics) |
| --- | --- | --- | --- | --- |
| orePress (Ore press) | 2 ore → concentrate | 4 s | 5 | assembler / press |
| finery (Coal finery) | concentrate + coal → 3 plate | 5 s | 7 | foundry / finery |
| precisionWorkshop | 2 steel + copper → bearing | 6 s | 6 | circuitLab / lathe |
| aggregateCrusher | ore → 2 aggregate | 3 s | 3 | assembler / crusher |
| firebrickKiln | 2 aggregate + coal → 3 firebrick | 4 s | 3 | smelter / kiln |
| cokeOven | 2 coal → 2 coke | 4 s | 3 | foundry / coke |
| alloyFurnace | concentrate + coke + copper → 2 alloy | 6 s | 5 | foundry / alloy |
| resinKettle | 3 wood + coal → 3 resin | 4 s | 3 | smelter / kettle |
| cableWorks | 2 copper + resin → 2 cable | 5 s | 4 | assembler / cable |
| hullYard | 2 alloy + resin → 2 hull | 5 s | 4 | assembler / hull |
| hydraulicWorks | bearing + hull + gear → 2 hydraulics | 6 s | 5 | componentFactory / hydraulic |
| switchgearShop | 2 cable + firebrick + circuit → 2 switchgear | 6 s | 5 | circuitLab / switchgear |
| freightWorks | hydraulics + 3 plate → 2 freightFrame | 8 s | 6 | assembler / freight |
| harborWorks (Harbor Works) | freightFrame + switchgear + module → 2 harborKit | 10 s | 7 | componentFactory / harbor |
| marineGenerator (generator) | 1 coal / 16 s → 54 power | — | — | coalGenerator / turbine |
Costs are in the JSON (`ingredients`). All are 3×3 **[proto]**. The graphics template tells the renderer which workshop body to reuse; in Godot each needs its own model under the art bible.

### Building identity (`building-identity.js`)
Map label, icon, accent and nominal height for each trade (e.g. IRON DRILL, SMELTER, GEARS, STEEL, CIRCUITS, COMPONENTS, WAREHOUSE, TIMBER, POWER, COAL POWER, BREAKWATER, SIGNAL MAST, COAST WATCH). The 0.22 UI uses these labels and icons in the build bar, on hover and on the map.

### Diagnostics (`diagnostics.js`)
Building status labels: Production paused, Running, No trees in range, Waiting for inputs, Output blocked, Buffering output, Storage full, No power, No ammunition, No fuel, Operational, Bypassing / filter. These drive inspector text and the warnings. `stockFlow` = net per-minute flow per resource over the 60 s history (shown next to each resource in the top bar). `productionReport` = stock, capacity, measured output per minute and maximum demand per resource (the I report).

## 4. Client: camera, controls, HUD and presentation

### Camera (`render.js`, `camera-pan.js`, `app.js`)
- `THREE.OrthographicCamera`; `zoom` = half the visible height in tiles (default 14 → 28 tiles tall); width = zoom × aspect. Range 2.5 to SIZE×.58 (≈225 **[proto]**), 0.6 when inspecting a creature.
- Position = centre + offset × max(1, zoom/20); offset `QUARRY_CAMERA` (0, 27, 27) → looks down at 45° from +z (south), north up. Fog density .0032/max(1, zoom/20).
- Pan: WASD or arrows; speed = PAN_BASE .5 screen-heights/s × 2·zoom, ramps over 1.1 s to ×3 while held (smoothstep), Shift ×1.8, setting 25–250% **[proto curve]**. Clamped to ±BUILD_EDGE. Minimap click jumps.
- Zoom: mouse wheel `deltaY·.015·zoomSpeed`; + / − buttons ±2.
- Creature inspection: click a hostile → zoom 1.5 (walker 2.6), orbit camera 9 tiles out at 4.1 high, avoiding occluders; Esc or right-click returns.
- `point()`: mouse ray to the y=0 plane, rounded to the tile. Labels project at a type-specific height (`BUILDING_IDENTITIES.height`, hq 2.8).

### Input
- Left click: with a tool, build (belts and barriers start a drag row); without a tool, select a building or hostile and start a box selection (drag > 5 px). Right click cancels the tool.
- Build-bar cards: click toggles a tool; press, drag onto the map and release to place **[proto drag and drop]**.
- Conveyor drag follows the cursor: the first leg takes the drag direction, a corner is placed when the cursor leaves the line by a full tile, dragging back removes the corner **[proto `belt-drag.js`]**; if the drawn path is blocked it falls back to the automatic route (Shift route). Shift-click or Shift-drag routes around obstacles from the last anchor.
- Keys: Z Production, X Defense, C Power, V Logistics, N Industry, J Fabrication, K Mods; 1–9, 0 pick a card in the category; R rotate blueprint (Shift+R counter-clockwise), or rotate the hovered belt or selected building; during a drag R places a corner. F Dismantle tool (Shift-drag clears trees). Q or Delete dismantles the selection, or opens Dismantle. M moves the selection; U upgrades (group if several); E configures a dispatch hub; L aims the lighthouse; B toggles the machine status overlay; I opens the production report; Space or P pauses (host); ? field guide; Esc cancels tool, selection, aim, paste or move, then opens the menu (one page back at a time); Ctrl+C / Ctrl+V copy and paste a setup.
- Tutorial: on a marked tile, a build tool takes the marked direction.

### HUD layout (approved 0.22 "harbour steel and brass" theme, `index.html` + `ui-theme.css`)
- **Top bar** (full width): brand plate (IH mark, IRONHAVEN, COASTAL FACTORY SURVIVAL, version); resource cells for wood, plate, gear, copper, steel, circuit, module ("components"), coal, each with material icon, amount, net rate per minute (+/−/±, coloured), small caps name; power cell `generated/load` (amber when load exceeds generation); shared storage `used/capacity · STORAGE · ALL ITEMS`; right: connection pill (SOLO / LAN HOST n/4 / LAN n/4), sound, help (?), menu (☰).
- **Swarm warning** banner top centre: "Next swarm from North" / "Swarm attacking from North" with an arrow; urgent (red) in the last 20 s and during attacks.
- **Swarms panel** (left, floating, minimisable): label PREPARE YOUR COLONY / PERIMETER CONTACT / GAME PAUSED, DAY nn (1 + time/180); title Next swarm / Swarm attacking / Paused; countdown mm:ss or remaining hostiles; progress track (gold, red when attacking); SWARM n OF 25 (or ENDLESS); Call swarm button (calls in 3 s). Ammo alert (AMMO EMPTY · n turrets need gears / LOW AMMO RESERVE · n gears, with Find turret), wood alert. "Colony details" disclosure: attack info (n hostiles remaining / expected, beacon hunters, mutation), round bonuses (Active / Next), objectives (10 plates, 5 gears, 25 swarms), team list.
- **Inspector** (right dock, floating): label COLONY STATUS / BLUEPRINT / SELECTED BUILDING / COASTAL HOSTILE; type icon; title; summary (status · Level n · HP, or the build price with material icons, red when short); recipe line (chips with icons, `/ Ns`); component-factory warehouse feed; upgrade button "Upgrade to n / max (U)" with price; Automatic flow / Configure ports (E) for hubs. "Details & settings" disclosure: description, stats rows (Health with bar, Status, Ammo, Turret level, Damage / range, Input buffer, Power used, Production speed, With current bonuses, Nearby trees, Wood / min, Power supplied, Level n / max, Shared storage, Outputs 2/3/4, Position), port key, input stock (held / needed), output buffer with Send / Receive switches, warehouse output (material select incl. Adjacent machine recipe, reserve 0–199, local stock), Pause production, Rotate (R), upgrade impact text; Harbor projects (lighthouse). Creature view shows species, HP, lit/unlit and role text.
- **Map** (bottom right, floating): MAP + cursor coordinates; 180×150 canvas: land/sea, beam cone, trees, deposits (ore blue-grey, copper orange, coal grey-blue), buildings (hq gold 5 px), hostiles red, view rectangle; legend COLONY / SWARM.
- **Lighthouse controls** (bottom left): Auto light: ON / Resume auto light; Aim light (L); zoom + / −.
- **Build bar** (bottom centre): category tabs with key caps (N Industry, J Fabrication, K Mods when present, Z Production, X Defense, C Power, V Logistics); time tools (Save, pause/play, 1×/2×); cards per category with key number, icon, inventory count, name and price (icons, red when short; greyed when unaffordable); a controls hint line.
- Category contents: Production = drill, copperDrill, coalMine, smelter, assembler, sawmill, foundry, circuitLab, componentFactory. Defense = turret, gunTurret, mortar, pulseTurret, wall, repair, demolish, basaltBreakwater, signalMast, coastWatch. Power = generator, coalGenerator, lamp. Logistics = belt, storage, splitter. Industry = orePress, finery, precisionWorkshop, marineGenerator, aggregateCrusher, firebrickKiln, cokeOven, alloyFurnace, resinKettle. Fabrication = cableWorks, hullYard, hydraulicWorks, switchgearShop, freightWorks, harborWorks.
- **Area tools** (above the build bar when a selection or copy exists): "n selected", group upgrade price, Move (M), Copy, Paste, Upgrade all (U), Clear (Esc).
- **Tool hint** (near the cursor): route length, inventory use, cost, "Release to build · R turns · Esc cancels", errors in red; Aim light · Click a tile; move and paste summaries.
- **World labels**: type tag (icon + label, accent) close up (zoom < 12) or for the hovered or selected building, stacking upward to avoid overlap, compact otherwise; level number badge when level > 1 and zoom < 45 (belts and walls only when selected); health bar when damaged (critical < 30%); NO AMMO / LOW AMMO · n; machine status with B. Enemy health bars on a canvas (gold when lit, red below 30%), "ARMOR EXPOSED", "ABYSS WALKER", "PRACTICE · …". Machine I/O card above a production blueprint (inputs → output).
- **Dialogs**: start screen (callsign, threat level, skip tutorial, Start, Resume, Co-op, patch notes); colony menu pages (Save & load with checkpoints and JSON backups; Settings → Controls (pan and zoom speed), Audio (volume, mute, test), Graphics (Standard / Performance), Interface (show building types, show upgrades, window toggles, reset layout, reset move confirmations); Multiplayer; Colony tools (production report I, status overlay B); Help & about); field guide; production report table; patch notes; dispatch plan (3×3 port diagram, presets, quotas, filter, input reserve, wait for exact batches); move confirmation; end screen (victory "Ironhaven endures." with Continue playing, or "The colony has fallen."; retry checkpoint, new expedition, main menu); co-op invitation/answer dialog.
- Panels are draggable, minimisable and closable, with a reset layout. Autosave every 30 s; three rolling checkpoints before swarms.

### World presentation rules (keep in Godot, restyle per the art bible)
- Ports: machines show painted metal arrow plates at their sides: gold OUT on the output side, cyan IN on the three input sides (drills and sawmills only OUT). Dispatch hubs show numbered badges 1 (cyan) and 2, 3, 4 (gold); the active scheduled port is lit. Warehouses show their export side when exporting.
- Belts: lanes curve from each input into the output; rollers; a small cream direction arrow (0.16 style) near the exit; tier trims by level; level plate when > 1. Placement preview: flat deck with a cream arrow; route previews as mint (valid) or red tiles with arrows.
- Placement: mint cursor and ghost (valid) or red; the cursor covers the footprint; turret range or sawmill radius ring; exact mineable deposit tiles highlighted when an extractor tool is active; build grid visible while a tool is active.
- Selection: gold ring scaled to the footprint; range ring for turrets, lamps and sawmills; box selection marks each building with a cyan diamond.
- Cargo: per-item colours (ore blue-grey, copper ore orange, plate light, gear gold, copper orange, steel blue-grey, circuit green, module violet, coal dark, wood brown; catalog items use their colour); interpolated between ticks; eases out of a machine outlet (grows from 30%) and is drawn into the machine it feeds (shrinks and slides in after the hand-over) **[0.22]**; faces its travel direction through corners.
- Turrets: head eases toward its aim and recoils for .22 s per shot; tracers (gold) and splash rings for mortar and pulse; hostile spit tracers green.
- Generators and rotors spin with production speed; dispatch hub capsule/dial animate on transfer; lamp bulbs light when powered; lighthouse lantern turns with the interpolated beam heading.
- Hostiles: authored Blender meshes with articulated appendages; gait driven by distance actually covered (no sliding), eased standing/walking blend; stride lengths runner .34, drowned .42, guard .5, spitter .4, walker 1.05; attack lunge from the cooldown; damped hit recoil and tint flash for .3 s; death: topple, curl and sink over 1.1 s (skipped for mass removals over 40). Brighter when lit.
- Lighting: sun, hemisphere sky, fill light; lighthouse spotlight plus fog beam; lamp pool lights (fixed pool); coastal water, mist, bloom with an HDR guard before it, colour grade (desaturation, cool shadows, warm highlights, vignette, grain) **[proto]**.
- `RenderMotion` interpolates hostiles, belt cargo and the lighthouse heading between the 20 Hz simulation ticks; presentation never writes back.

## 5. Consequences for the Godot game and the art pass

- **Owner decision (28 Nov 2026): the Godot game is not a 100% copy of 0.22.** It must be a much better looking, better optimised and more scalable game, with expansions and modding, more advanced recipes and ways of building, and a visual "wow" effect. Use this document as source material and a checklist of what players already rely on, not as a specification to reproduce number for number. Keep what works (the factory-with-enemies loop, lighthouse and light mechanics, readable logistics, the five species, co-op), and redesign freely where Godot allows better.
- **Owner clarification (28 Nov 2026): earlier ideas still count as things to implement.** Every building, recipe and decision about buildings and building logic in sections 2–4 carries into the new game (it gains more on top: advanced recipes, new ways of building, expansions, mods). "Not a copy" applies to presentation, architecture, scale and balance, not to dropping content. The code is written and optimised from scratch in Godot/C# (owner): use this document for what the game does, never as code to translate line by line.
- **Playtester requirements carried into Godot (Saxen, Discord 27 Nov 2026; owner 28 Nov: "these points must be handled"):** (1) conveyors must not have awkward snapping angles: a drag follows the cursor, the first leg takes the drag direction, a corner appears when the cursor leaves the line by a full tile, dragging back removes it, a blocked drawn path falls back to an automatic route, R is optional; (2) no black flickering box when zooming out, especially during swarms: verify with a zoom sweep over a full swarm and a non-finite pixel check; (3) WASD pan follows an acceleration curve, faster the longer it is held: **done in Godot** (`CameraMath.PanTravel`, tested); (4) the tutorial must be short (five tasks at most) and logical, with drag and drop from the build bar onto the map and marked tiles that set the direction; plus (5) the lighthouse beam must visibly keep searching between swarms, never look frozen.
- **Owner rule (29 Nov 2026): light slows enemies.** Light from the lighthouse beam and from street lamps (harbor lamps, signal masts) slows hostiles in the new game. In 0.22 only Shore runners slowed (15% for 1.4 s, then a 10 s rest) and the other species had other light responses (armour exposure, drowned attraction, spitter mist); those stay, and every species now also moves slower while lit. Inspirations are Factorio and They Are Billions: light becomes a defensive layer the player builds and powers. **Starting value (proposal, tune with play):** lit hostiles move at 65% speed while lit, eased in and out over about 0.3 s, so a wave does not scatter around the light (the owner's 0.22 concern) but is held where turrets reach it.
- **Balance requirement for human play (owner):** everything should feel smooth. Belts and dispatch hubs must never be the visible bottleneck: "some belts and hubs are slow and therefore catch the eye, when it is not the belt buildings that slow the process". In the new game each logistics tier must carry more than the machines that feed it at the matching tier, hubs must pass a full belt, and cargo motion must read as continuous. Verify with throughput tests (machine output vs belt and hub capacity per tier) and with a human playtest, not only bots. Known numbers to start from: a 0.22 level-1 belt moves 20 items/s on a straight run; a dispatch hub forwards one item per tick (20/s) since 0.21.3; a 3×3 L1 smelter makes 2.5 plates/s **[proto]**. Where the eye sees slowness despite these numbers (for example cargo spacing, hand-over pauses at machines and hubs, or queues behind a blocked output), find the cause in play before tuning. Until gameplay exists in Godot, every Godot screenshot shows the slice, not the game; say so on any evidence.
- Art must cover every building type above (24 core plus 15 catalog machines and the marine generator) across 11 levels (belts 21, turrets 30), all port and overlay conventions, the five hostile species with their light responses (armour exposure, drowned attraction, spitter mist), and the cargo item set.
- Readability features players rely on: type tags and level badges, health and ammo markers, status overlay (B), mineable-tile highlight, port arrows and hub numbers, belt arrows, range rings, swarm direction banner and minimap cone.
