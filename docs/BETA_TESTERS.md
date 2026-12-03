# Ironhaven beta: notes for testers

Thank you for testing. This page covers how to play, what is known to be unfinished, and how to report a problem.
Beta builds are internal; please do not share them until the owner says otherwise.

## The game in one paragraph

You build a factory on a coastal island and keep its lighthouse standing while swarms land every few minutes. Drills mine ore, smelters
and assemblers turn it into plates, gears and circuits, and turrets use them to hold the shore. Light from the
lighthouse and street lamps slows hostiles. Research offices (T) open new buildings and each new era of upgrades.
Win the campaign by researching the tree and raising the five stages of the **Great Beacon** (a long game: hours);
the swarms grow with time and with research. Then you can **Continue endlessly**, or start in **Endless** mode from
the New game page.

## Controls

| What | How |
| --- | --- |
| Build bar | Z production · J fabrication · X defence · C power · V logistics · 1–9 and 0 pick a card |
| Research | T (or a click on a Research office) opens research: build a Research office (Z → 0) anywhere, then click a research to queue it. Research is paid from storage, never by belt |
| Belts | Belts work like in other factory games: a belt fed only from one side turns into a curve, a belt that ends on the side of another drops its items in the middle (side-loading), and a belt may end on any side of a machine except its outlet |
| Out of materials | If wood or plates fall below 45, the lighthouse keepers salvage driftwood and scrap (one of each every 2 s) until there is enough to rebuild a sawmill, an iron drill and a smelter. Generators leave those last 45 wood alone. Click the lighthouse to see it |
| Build | click; belts and barricades are dragged into a route (R during the drag swaps the corner) |
| Rotate | R (while placing, or with a building selected) |
| Fix a belt | with nothing selected, R turns and Q removes the belt under the mouse |
| Placing help | a machine that draws from storage snaps and turns its back to the lighthouse or a warehouse; a building dropped on a neighbour slides beside it; building over trees fells them for wood |
| Cancel | Esc or right click |
| Select | click a building; Shift-click or drag a box for a group (the box shows how many it takes) |
| Act on the selection | U upgrade · P pause · Q dismantle · M move · F changes a sorter's item |
| Copy and paste | Ctrl+C, then Ctrl+V; R turns the blueprint, a click places all of it at level 1 |
| Undo | Ctrl+Z takes back the last build (full refund while it is still level 1) |
| Move | M, then click; Shift+click packs what cannot stand there, and its build card places it again for free |
| Light | Auto light follows the swarm; L aims the beam at the mouse |
| Camera | WASD or arrows · mouse wheel zooms · middle mouse drags · edge scrolling and speeds in Settings → Controls |
| Time | Space pauses · 1× changes the speed · Call swarm brings the next swarm early |
| Menu, help | Esc · F1 |

## Saves

- Esc → **Save game** makes a new save. **Load game** opens the save list. You can load, overwrite or delete a save;
  overwrite and delete ask for a second click.
- The game also saves by itself: an **autosave** every 5 minutes of play (3, 5, 10 or off in Settings → Gameplay), and a **checkpoint** shortly before each swarm
  (the newest three are kept). If the lighthouse falls, **Retry from before swarm N** loads that checkpoint.
- A loaded game opens paused where you left the camera; Space resumes.
- Saves are kept in `%APPDATA%\Godot\app_userdata\Ironhaven\saves`.

## What is new in this test build

- **Fabrication (J):** charcoal kiln (wood → charcoal, which wood generators burn first and tar traps need), ore crusher
  (ore → crushed ore; a smelter makes 3 plates from 2), rivet press (plate → rivets) and shell works (steel + charcoal
  → mortar shells, 10 shots each).
- **Logistics:** sorter (its item straight on, the rest to the sides; it learns the first item it sees, F or the Sort
  button changes it) and overflow gate (straight on while it can, to a side when blocked).
- **Defence:** gate (a barricade that belts run through), spike pit and tar trap (walked over, used up, rebuilt in
  the calm). **Power:** searchlight (a long cone that follows the nearest hostile) and accumulator (stores spare power;
  the top bar shows its charge after the power figures).
- **Swarms** now have types (Raid, Siege, Flood, Night, Boss), announced ahead; from threat 6 some hostiles are elites
  (armoured, swift, regenerating, splitting) with a coloured glow; the **Fog Spitter** spits at turrets from beyond
  their sight until it gives itself away or light finds it. The swarm panel lists what is coming by species, and the
  minimap shows where the lighthouse beam points.
- **Settings** now have four pages: Display (window, VSync, graphics, UI scale, frame counter), Audio, Controls (camera
  and zoom speed, edge scrolling, key list) and Gameplay (autosave, tutorial, pause in the background).
- **Tutorial on Relaxed:** rings on the ground show where the first sawmill, drill and smelter go, and the first swarm
  waits until a drill and a smelter stand.

## Known issues and unfinished parts

- Music, shore ambience and effects are free CC0 recordings chosen for the beta; volumes for effects, music and ambience
  are in Settings.
- Keys cannot be rebound yet; the Controls page lists them.
- The paste and move previews show coloured footprints, not see-through buildings.
- Belts carry one lane of items (no left and right lanes).
- A packed building comes back at level 1.
- The Research office still borrows the circuit assembler's model; its own three-era model comes later.
- The Great Beacon borrows the component factory's model; its own model comes later.
- The new fabrication and logistics buildings borrow models from older ones (kiln, crusher, rivet press, shell works,
  accumulator, sorter, overflow gate); the Fog Spitter borrows the Shell Guard's body. Their own models come later.
- Campaign length is not tuned for people yet: the scripted player lights the Beacon in about 1.6 h on Relaxed and
  4 h on Standard and Veteran. Please note roughly how long your sessions take and where you got stuck.
- Hostiles walk through trees (route-around is planned, B7).

## Reporting a problem

1. Press F1. The bottom line shows the **build** (for example `0.2.2 PREVIEW · 1A2B3C4`) and the **logs folder**.
2. Write down what you did, what you expected, and what happened instead. A screenshot helps a lot.
3. Attach the newest `godot*.log` from the logs folder (`%APPDATA%\Godot\app_userdata\Ironhaven\logs`) and any
   `crash-*.txt` beside it. If the problem is in a particular colony, attach the save too (see Saves above).
4. Send it to the owner the way you were invited (no public posts while the beta is internal).

The first line of each log names the build, the Godot version, the system and the graphics card.
