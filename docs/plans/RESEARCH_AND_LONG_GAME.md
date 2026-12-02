# Research and the long game — design proposal (2 Dec 2026)

**Status: APPROVED by the owner on 2 Dec 2026 ("Godkend alle": decisions D1–D6 as proposed), with one addition: "Jeg
tænker hver ny 'era' skal være låst bag en Research som skal have en højere pris" — each new era is its own, dearer
research (section 3.6, which replaces the Workshop practice nodes). Not implemented yet.** Written at the owner's
request ("Ja, skriv designet") after two owner questions on 2 Dec 2026:

- "Skal vi sætte nogle af tingene til at blive unlocked baseret på progress … I factorio er progress jo locked bag
  science. Kan vi lave noget lignende her?"
- "Husk at vi gerne skulle have content til mange timers gameplay - så måske der skulle være længere mellem swarms
  eller helt fjerne målet med at survive 25 swarms men fokusere på endless gameplay?"

It replaces idea 34 ("Research office with tiers") in [CONTENT_IDEAS.md](CONTENT_IDEAS.md) with a full design and
proposes a new campaign shape. The decisions the owner must make are listed at the end.

## 1. What is wrong today

- **A game lasts about 75–90 minutes on Standard.** 4 minutes to prepare, then 25 swarms about 2 minutes apart, and the
  victory screen. That is far from "many hours".
- **Everything is available at once.** The Phase 0 soft lock only hides cards whose materials the colony has never
  had. Once steel exists, every steel building is open. There is nothing to work towards except the swarm counter.
- **The calm has too little to do** (owner, 1 Dec 2026). The 35 content ideas add buildings, but nothing paces them out.
- **A fixed swarm count is the wrong goal for a long game.** Swarm 25 is either too early (the factory is half-built)
  or the swarms must grow so fast that a long build is impossible.

## 2. Proposal in one paragraph

The factory makes **research** from the goods it already produces, in a new **Research office**. Research unlocks new
buildings, higher upgrade levels and colony bonuses over four tiers. The campaign goal becomes a **final harbour
project, the Great Beacon**, not swarm 25. Building it takes the whole tree and a large factory: about **6–10 hours on
Standard**. Swarms come **less often (about 5 minutes apart) but larger**, and they grow with time *and* with research,
as Factorio's biters grow with time and pollution. After the Beacon the colony continues endlessly; a player can also
start in **Endless** from the beginning.

## 3. Research

### 3.1 Research points come from the existing production chain

Each tier has its own kind of research, made in the Research office from materials the factory already makes. There
are no new item types to haul and store; the office is a machine with one recipe per tier:

| Tier | Research (name in the UI) | Made from, per point | Time per point (level 1) | Needs the chain for |
|---|---|---|---|---|
| I | **Survey notes** | 2 plates + 1 gear | 8 s | iron, smelting, gears |
| II | **Engineering drawings** | 1 steel + 1 circuit | 12 s | steel and copper/circuits |
| III | **Harbour charts** | 1 component + 2 steel | 18 s | the component factory |
| IV | **Admiralty charts** | 2 components + 1 lens (idea 14) | 25 s | the late content chains |

Every tier needs a new part of the factory to run steadily. That is the Factorio lesson worth taking: research is
not a menu purchase, it is a production line.

Why points made inside the office instead of separate science items (Factorio's flasks):

- It needs no new item types, storage slots, belt colours or report rows.
- The office uses the existing machine rules: inputs by belt into its back, or its back set against a warehouse or the
  lighthouse; B6 diagnostics ("Waiting for steel …") work without changes.
- Separate items remain possible later if the tree outgrows this (see decision D2).

### 3.2 The Research office

- 3×3 building with three era models (ART_BIBLE): a drafting room with a lamp-lit window, then a brick office with a
  chart table, then a concrete institute with a radio mast.
- Available from the start (cost 40 wood + 60 plates). Power 4.
- Upgrades like any machine: more speed per level. Several offices work on the same research together, so a bigger
  factory researches faster (the natural way to scale).
- An office only makes the kind of points the current research needs. With no research chosen it stands idle, and its
  marker and Why say so ("No research chosen: T opens research").

### 3.3 The research screen (key T)

- Four columns, one per tier; each node shows its name, cost, what it unlocks and a progress bar.
- One active research plus a queue of up to five. When a node finishes, the chime plays (the `goal` sound), a notice
  names the unlock, and the queue moves on.
- A node is selectable when the nodes it needs are done. Locked build cards name the research that opens them
  ("Steel foundry: research Steelmaking (I) at a Research office, T").
- The production report (I) gets a research line: points per minute and the time left on the current node.

### 3.4 What is free from the start

Everything needed to stand up a first factory and hold the first swarms:

> Lighthouse, Conveyor, Splitter, Iron drill, Copper drill, Sawmill, Smelter, Assembler, Warehouse, Generator,
> Sentry turret, Gun turret, Barricade, **Research office**. Upgrade levels 1–4 (era I; belts 1–7).

The Phase 0 soft lock stays for materials never seen; research is a second, stated reason.

### 3.5 The tree

Costs are first guesses in research points, to be tuned with the balance bot (section 6). "×n" is the number of
points; the time column assumes one level-1 office.

**Tier I: Survey notes** (target: the first hour)

| Node | Needs | Cost | One office | Unlocks |
|---|---|---|---|---|
| Steelmaking | — | 20 | 2.7 min | Steel foundry |
| Electrics | — | 20 | 2.7 min | Circuit assembler, Harbor lamp |
| Belt bridges | — | 15 | 2 min | Belt bridge |
| Sorting | Belt bridges | 25 | 3.3 min | Sorter, Overflow gate (ideas 16, 17) |
| Field works | — | 25 | 3.3 min | Spike pit, tar trap, Gate (ideas 29, 30) |
| Charcoal | — | 20 | 2.7 min | Charcoal kiln (idea 1) |
| Ore crushing | Steelmaking | 35 | 4.7 min | Ore crusher (idea 2) |

**Tier II: Engineering drawings** (needs Steelmaking and Electrics; target: hours 1–3)

| Node | Needs | Cost | Unlocks |
|---|---|---|---|
| Coal power | — | 40 | Coal mine, Coal generator |
| Artillery | Coal power | 50 | Mortar turret, Shells (idea 15) |
| Searchlights | Electrics | 40 | Searchlight tower (idea 28) |
| Storage | — | 30 | Warehouse and shared storage +50 % |
| Components | Coal power | 60 | Component factory |
| Accumulators | Coal power | 50 | Accumulator (idea 22) |
| Riveting | — | 40 | Rivets (idea 10) |
| **Era II: Brick and riveted iron** | Steelmaking, Riveting | **200** | Upgrade levels 5–8 (section 3.6) |
| Gunnery I | Artillery | 60 | Turret range +10 % |

**Tier III: Harbour charts** (needs Components; target: hours 3–6)

| Node | Needs | Cost | Unlocks |
|---|---|---|---|
| Pulse weapons | — | 80 | Pulse turret |
| Steam | — | 80 | Steam engine house, Coke oven (ideas 21, 4) |
| Wire and arcs | — | 90 | Copper wire mill, Tesla coil (ideas 5, 27) |
| Rail | Steam | 100 | Narrow-gauge rail (idea 19) |
| Repair | — | 70 | Field hospital / repair crane (idea 33) |
| Lighthouse lens I | — | 90 | Beam reach +15 %, beam slow stronger |
| **Era III: Concrete and steel** | Era II, Steam | **400** | Upgrade levels 9–11 (section 3.6) |
| Harbour works | Rail | 120 | Breakwater, Signal mast (idea 35) |

**Tier IV: Admiralty charts** (needs Harbour works; target: hours 6–10)

| Node | Needs | Cost | Unlocks |
|---|---|---|---|
| Coastal gun | — | 160 | Coastal gun (idea 26) |
| Blast furnace | — | 150 | Blast furnace (idea 3) |
| Concrete | — | 140 | Concrete mixer, era-III walls (ideas 7, 13) |
| The Great Beacon | all of tier IV | 300 | The final harbour project (section 4.1) |

**Endless research** (after the Beacon, or at once in Endless mode): repeatable nodes with rising cost, e.g. "Gunnery
n" (+5 % turret damage), "Lens n" (+5 % beam), "Logistics n" (+5 % belt speed). They give a long tail for players who
keep going, as Factorio's infinite research does.

### 3.6 Eras are research (owner, 2 Dec 2026)

Each building passes through three eras by level (ART_BIBLE: levels 1–4 c. 1905 timber and tar, 5–8 c. 1925 brick and
riveted iron, 9–11 c. 1945 concrete and steel). The owner decided that **each new era is locked behind its own research,
priced clearly above the other nodes of its tier**:

| Era | Levels (buildings / belts) | Research | Tier | Cost | One office (level 1) |
|---|---|---|---|---|---|
| I, c. 1905 | 1–4 / 1–7 | free | — | — | — |
| II, c. 1925 | 5–8 / 8–14 | Era II: Brick and riveted iron | II, Engineering drawings | 200 (about 3–5× a normal tier II node) | 40 min |
| III, c. 1945 | 9–11 / 15–21 | Era III: Concrete and steel | III, Harbour charts | 400 (about 3–5× a normal tier III node) | 2 h |

- The era is the moment the whole colony's look changes, so it should feel like a milestone: a full-screen notice
  ("The colony enters the brick age"), the chime, and the build bar's upgrade prices showing the new levels.
- Until the era is researched, U on a building at the era's last level says so: "Level 4 is the top of the timber era:
  research Era II at a Research office (T)". Group upgrades skip those buildings and say how many were skipped.
- The single-office times are deliberately long; a colony with three or four upgraded offices does Era II in about
  10–15 minutes and Era III in about 30–40. The balance bot tunes these numbers (section 6).
- Era III also needs concrete for its upgrades once idea 7/13 exists; until then the upgrade price stays as today.

This replaces the earlier "Workshop practice" nodes (caps 3/6/9/11) from the first draft.

## 4. The long game

### 4.1 A goal you build, not a count you survive

The campaign is won by building **the Great Beacon**: a large harbour project at the quay (idea 35), built in stages
that each need hundreds of components, charts and late materials. While it is built, the swarms that reach it attack it
first, so the last hour is a real siege, not a timer.

- It gives the whole game one direction, which every research node serves.
- A skilled player can finish sooner. A careful one can take longer. Neither is waiting for a counter.
- The victory screen keeps the B4 shape: hours played, swarms held, the colony's size, then **Continue endlessly**.

### 4.2 Two ways to start

The New game page gets a mode choice next to difficulty:

- **Campaign** (default): the Beacon is the goal; the tree as above.
- **Endless**: no goal; swarms grow without end; the score is the swarms held and the hours survived. This is the mode
  for players who want to build for its own sake.

The 25-swarm rule goes away. `FinalWave` remains only for old saves (section 7).

### 4.3 Swarm rhythm and growth

- **Longer calm:** about 5 minutes between swarms on Standard (Relaxed 7, Veteran 4), up from 2 minutes. The first swarm
  still comes after about 4 minutes, so the early game keeps its pressure.
- **Larger, mixed swarms** with types, elites and a boss every tenth (CONTENT_IDEAS "The new swarm rhythm").
- **Threat grows with time and with research**, the way Factorio's biters evolve with time and pollution:
  `threat = time part + research part`. The time part keeps a slow player from waiting out the game. The research part
  means every tier you reach brings tougher swarms, so research is a decision, not a free win. Elites appear from
  threat 6; a swarm type is announced 60 s ahead.
- **Over 8 hours** that is about 90 swarms on Standard, each with a calm long enough to build, research and repair.

### 4.4 The calm must stay busy

Each tier must give the calm work: new chains to lay out, offices to feed, upgrades to buy, walls and traps to rebuild,
Beacon stages to supply. The balance target from CONTENT_IDEAS stays: an engaged player is almost never idle in the
calm, and every third swarm threatens something real.

## 5. Tutorial

Research is familiar from many games, so the tutorial gets no research step (owner, 2 Dec: only what is unique to
Ironhaven is taught). A single coach line appears the first time a card is locked by research, and the Research office
card's tooltip explains T. The Beacon gets one goal line in the objectives panel.

## 6. Balance and tests

- **The bot** builds an office early, follows a fixed research order and builds the Beacon. SimChecks must prove a won
  campaign on all three difficulties, and that the bot does not run out of anything along the way.
- **Pacing targets** are checked by the bot's clock: tier II around hour 1, tier III around hour 3, the Beacon in 6–10
  hours on Standard. A faster bot is fine as long as a hand test agrees with the feel.
- **SimChecks:** locked cards refuse to build and name their research; a node finishes after its points and unlocks
  its cards; several offices share a research; the queue advances; an unresearched era stops U at levels 4 and 8 (belts 7 and 14) with its reason; save and load keep research;
  an old save loads with what it had (section 7).
- **Node tests:** the tree has no orphans or cycles, every unlock names a real kind, every Kind is free or unlocked by a
  node exactly once.
- **Hand test:** a 2-hour session on Standard by computer use, with frames reviewed for pacing and clarity.

## 7. Saves

- `SaveVersion` 3 adds `Researched`, `Queue`, `Progress` and `Mode` (Campaign or Endless).
- **Old saves (version 1–2):** every node whose unlock is already built, or whose upgrade cap is already exceeded, is
  marked done, and so is everything it needs. The colony loses nothing it has. Its goal becomes the Beacon; a colony
  already past swarm 25 keeps its victory and continues as Endless.

## 8. Size and order of the work

1. The research system without new content: the office, the tree for existing buildings, the T screen, save v3, bot
   and tests. About as large as Phase A.
2. The campaign change: the swarm rhythm, threat by time and research, the Endless start, the Beacon (first as one
   stage with a stand-in model).
3. Each content-wave building then lands with its research node already in place.

This changes the content-wave order the owner approved on 2 Dec ("Your suggested order"): the research office moves to
the front, because every later building needs its node.

## 9. Decisions for the owner — all approved 2 Dec 2026 ("Godkend alle"), D4 changed as noted

- **D1. The goal.** Proposed: replace "survive 25 swarms" with the Great Beacon, and add an Endless start.
  Alternatives: keep 25 swarms with 5-minute gaps (about 2.5 hours), or Endless only with no goal.
- **D2. Research as points in the office** (proposed) **or as separate science items** that are made, belted and stored
  like Factorio's flasks. Separate items give more logistics play but add four items, storage and report rows.
- **D3. Which existing buildings to lock.** Proposed: steel, circuits, lamps, bridges, coal, mortar, components and pulse
  behind research; gun turret free. Is that too much for the first hour?
- **D4. Upgrade caps by research** (proposed: levels 1–3 free, then 6, 9, 11). **Changed by the owner:** the caps
  follow the eras, each era its own dearer research (section 3.6).
- **D5. Threat from research.** Proposed: yes, each tier makes swarms tougher. Some players dislike being punished for
  progress; the alternative is threat from time only.
- **D6. Target length.** Proposed: 6–10 hours on Standard for the campaign.

## Rejected ideas

- **Unlocks by swarm number** (e.g. mortar at swarm 8): passive, and a fast player waits for a counter instead of
  playing. Rejected in favour of research.
- **Unlocks by time played:** the same problem.
- **Research bought in a menu with stock materials:** no production line to build, so it does not fill the calm.
