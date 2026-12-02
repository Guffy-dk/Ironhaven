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
| Build bar | Z production · X defence · C power · V logistics · 1–9 and 0 pick a card |
| Research | T opens research: build a Research office (Z → 0) with its back on the lighthouse or a warehouse, then click a research to queue it |
| Build | click; belts and barricades are dragged into a route (R during the drag swaps the corner) |
| Rotate | R (while placing, or with a building selected) |
| Cancel | Esc or right click |
| Select | click a building; Shift-click or drag a box for a group (the box shows how many it takes) |
| Act on the selection | U upgrade · P pause · Q dismantle · M move |
| Copy and paste | Ctrl+C, then Ctrl+V; R turns the blueprint, a click places all of it at level 1 |
| Undo | Ctrl+Z takes back the last build (full refund while it is still level 1) |
| Move | M, then click; Shift+click packs what cannot stand there, and its build card places it again for free |
| Light | Auto light follows the swarm; L aims the beam at the mouse |
| Camera | WASD or arrows · mouse wheel zooms · middle mouse drags |
| Time | Space pauses · 1× changes the speed · Call swarm brings the next swarm early |
| Menu, help | Esc · F1 |

## Saves

- Esc → **Save game** makes a new save. **Load game** opens the save list. You can load, overwrite or delete a save;
  overwrite and delete ask for a second click.
- The game also saves by itself: an **autosave** every 5 minutes of play, and a **checkpoint** shortly before each swarm
  (the newest three are kept). If the lighthouse falls, **Retry from before swarm N** loads that checkpoint.
- Saves are kept in `%APPDATA%\Godot\app_userdata\Ironhaven\saves`.

## Known issues and unfinished parts

- Music, shore ambience and effects are free CC0 recordings chosen for the beta; volumes for effects, music and ambience
  are in Settings.
- Settings are a short list in the menu; key rebinding, resolution and UI scale come later (B2).
- The paste and move previews show coloured footprints, not see-through buildings.
- Belt corners use straight belt pieces; there is no curved corner model yet.
- A packed building comes back at level 1.
- The Research office still borrows the circuit assembler's model; its own three-era model comes later.
- The Great Beacon borrows the component factory's model; its own model comes later.
- Swarm types, elites and the new content-wave buildings (with their research) are still to come.
- Hostiles walk through trees (route-around is planned, B7).

## Reporting a problem

1. Press F1. The bottom line shows the **build** (for example `0.2.2 PREVIEW · 1A2B3C4`) and the **logs folder**.
2. Write down what you did, what you expected, and what happened instead. A screenshot helps a lot.
3. Attach the newest `godot*.log` from the logs folder (`%APPDATA%\Godot\app_userdata\Ironhaven\logs`) and any
   `crash-*.txt` beside it. If the problem is in a particular colony, attach the save too (see Saves above).
4. Send it to the owner the way you were invited (no public posts while the beta is internal).

The first line of each log names the build, the Godot version, the system and the graphics card.
