# Dispatch hub — research and a better design (1 Dec 2026)

Owner, 1 Dec 2026: "Research how to make a better version of the dispatch hub. Either a full redesign of how it is
done, or of how the building works." Not implemented; this feeds Phase C of `BETA_PLAN.md` (and can move earlier if the
phase 0 hand test shows that routing is a pain point). Research is from general knowledge of the games named; verify
details before quoting them in the game or its notes.

## What the old hub was, and what went wrong (SHARED_CONTEXT)

The Electron game's hub had numbered ports **1 input, 2 ahead, 3 left, 4 right** relative to its rotation, quotas,
filters, a buffer and a blocked-output behaviour. The owner found it useful *when clearly explained*; the transfer relay
before it and the words "Machine / Forward / Return" were rejected. Lessons: the function was right, the *presentation*
was not. Abstract numbers and quotas had to be explained; the settings were invisible on the map; the player could not
see why items went where they went.

## How other games route items

- **Factorio.** A *splitter* takes two belts in and two out, splits evenly, and has three settings: input priority
  (left/right), output priority (left/right) and one *item filter*. Settings show on the entity (arrow on the priority
  side, the item icon on the filter). Inserters can filter too. Anything more complex goes to the circuit network (wires
  and combinators), which experts love and newcomers avoid. *Lesson: a few single-purpose rules, shown on the building
  itself.*
- **Satisfactory.** *Splitter* (1 in, 3 out, round robin); *Smart Splitter* (each of the 3 outputs gets one rule:
  an item, Any, Any Undefined, **Overflow**, or None); *Programmable Splitter* (each output takes a list of items).
  *Merger* (3 in, 1 out). The rule picker per output is the whole UI; "Overflow" is instantly understood. *Lesson: one
  rule per output, chosen from a short list with icons; overflow as a rule, not as a hidden mode.*
- **Mindustry.** Tiny single-rule blocks: *Router* (any free side), *Sorter* (the chosen item passes straight, the rest
  go to the sides), *Inverted sorter*, *Overflow gate* (straight until blocked, then sides), *Underflow gate*, bridges.
  No menus beyond picking one item. *Lesson: a family of very small blocks is easy to learn and easy to read on the map.*
- **shapez.** Balancer, splitter, overflow, and filters controlled by wires in the late game; mechanics unlocked in
  steps, each with a short puzzle-like introduction. *Lesson: introduce routing rules one at a time.*
- **Captain of Industry.** A *balancer* with per-port priority and per-port product filters, shown with arrows and icons
  around the building; "prefer this port" is a click on the port. *Lesson: click the port on the building to set it.*
- **Dyson Sphere Program.** Splitters with a priority input/output and an optional filter set on the splitter's top, with
  the item icon drawn on it; sorters (inserters) with filters. *Lesson: the setting is visible from the game camera.*
- **They Are Billions** has no item logistics (resources are global), which is a reminder that routing must earn its
  place: it should solve a real problem the player has, not add chores.

## What the player actually needs in Ironhaven

From the game as it stands (shared storage, machines that take input at their back, belts, bridges, splitters):
1. **Split** one line to several machines evenly (exists: splitter).
2. **Sort** a mixed belt: send copper one way and plates another.
3. **Overflow / priority**: feed the gun turrets' gear line first, send the rest to storage only when they are full —
   and the known case where switchgear starved the component factory of circuits (fixed shares between two consumers).
4. **Merge** several lines into one (belts already merge from the side).
5. **Understand** at a glance what a router does and why a line is empty or full.

## Options

**A. Redesign as a family of small blocks** (Mindustry/Factorio style): keep *Splitter* (even split), add *Sorter*
(one chosen item goes ahead, everything else left/right) and *Overflow gate* (ahead first; left/right only when ahead is
blocked). Each has at most one setting (an item), shown as an icon plate on the model.
Pros: tiny, readable, easy to teach one at a time, easy to simulate and test. Cons: shares between two consumers need
chains of blocks; more pieces on the build bar.

**B. Rework the hub as one "smart router"** (Satisfactory/Captain of Industry style): 1 input, 3 outputs, and **one rule
per output** chosen from a short list: *Any*, *Only …* (one or more items), *Overflow*, *Off*; plus an optional *share*
(1-5) per output for fixed ratios. Set by clicking the port on the building or in the inspector.
Pros: one building covers sorting, priority, overflow and ratios. Cons: needs a good UI to stay clear.

**C. Hybrid (recommended).** Keep the plain **Splitter**, add the small **Sorter** (the most common need, no menu), and
rebuild the hub as the **Dispatch hub = smart router (B)** for players who want more. Teach in that order (Splitter →
Sorter → Hub) through the first-steps guide.

## Recommended design for the Dispatch hub (option C)

**Ports.** One input (back) and three outputs: **Ahead, Left, Right** — the words plus arrows, relative to the hub's own
rotation; keep the numbers 1-4 as small labels for players who learnt them, but never "Machine/Forward/Return". Belts
pointing into any side may also feed it (merge), so the "input" is "whatever comes in".

**One rule per output**, chosen from icons:
- **Any** — takes anything that no "Only" port claims (the default for all three: an even split).
- **Only …** — one or more items (picked from the item icons); those items prefer this port.
- **Overflow** — gets items only when every other eligible port is blocked.
- **Off** — never.
- Optional **share** 1-5 for ports with the same rule (2 : 1 : 1 means two of every four items go ahead). Replaces the
  old quotas, shown as a ratio, not as numbers to tune per minute.

**Routing rule (deterministic, simulation side).** For each item at the hub: candidates = ports whose rule matches the item
(*Only* item first; if none matches, *Any*); among candidates, weighted round robin by share, skipping blocked ports;
if all candidates are blocked, try *Overflow* ports; if those are blocked too, the item **waits** in the hub (buffer of 4,
never discarded). A rule change never deletes items. Same rules in solo, host and tests.

**On the map (readable from the game camera).**
- An icon plate over each output showing its rule (item icon, ∞ for Any, a "spill" icon for Overflow, a bar for Off).
- Short animated arrows on each live output; a port that is blocked shows a red mark, an empty input a grey hub.
- Hover: items per minute through each port in the last minute.
- While placing: ghost arrows show where the outputs will point and which belts/machines they meet.

**In the inspector.** A top-down mini diagram of the hub with the three ports around it; click a port → the rule picker
(4 big icons + item grid for *Only*); share stepper next to it; presets at the top: **Split evenly**, **Sort one item**,
**Priority + overflow**. Live counts per port. Plain sentence under the diagram: "Copper goes ahead. Everything else is
split left and right. Right only gets items when left is full."

**Tools.** Copy settings from one hub to another (Shift+click, as in Factorio) and keep the rules in blueprints (Phase A
copy/paste). Settings saved with the world and carried by Move.

**Tests to write.** Even split over 1000 items is within ±1; *Only copper* takes all copper and nothing else; Overflow
gets nothing until the others block; a 2 : 1 share gives 2/3 and 1/3; a fully blocked hub keeps its 4 items and loses
none; save/load keeps rules and buffered items; the bot uses a hub to give gun-turret gears priority over storage and
a fixed circuit share between the component factory and switchgear (the old starvation case).

**Order of work.** Sorter first (small, high value), then the hub's rules and simulation with tests, then the on-map
plates and inspector, then copy-settings and blueprints. Introduce each through the first-steps guide.
