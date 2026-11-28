# Ironhaven art bible v1.1 (Godot) — APPROVED by the owner 28 Nov 2026, with changes

Written 28 Nov 2026 by Claude Code under the owner's triple-A brief (see SHARED_CONTEXT, 28 Nov). Owner-facing version (Danish, with swatches and frames): https://claude.ai/artifact/HRMkG6RzT7wDFqsnNF82Wg (private to the owner). The owner approved the bible on 28 Nov 2026 with three changes, which are folded in below: scale is free (larger maps; Factorio and They Are Billions are the main inspirations), levels must cover all the upgrades (11 levels for buildings, not 3), and every screenshot shown must be exactly what the player sees in game, from the game camera, with the UI.

Thesis: working coastal industry, 1905–1950, seen from a crane. Heavy machinery, wet weather, wear and smoke. Type and level read from silhouette, size and material, never from painted roofs or toy colours.

## Diagnosis of the slice (in-game, RTX 5070, `docs/design/summer/godot-2026-11-28/`)

- Scale: smelters read as cottages with chimneys; levels 1–3 are the same house, with level shown only by painted bands.
- Toy look: mining-yellow rigs on white pads, clean red/white lighthouse. Mining yellow is modern earth-moving equipment, not 1900–1950 industry.
- Values (`factory-values.png`): buildings and ground share one mid value; the brightest objects are the drill pads and beige sand.
- Ground: flat beige, no tracks, mud, puddles or contact; the ore stain is a hard blob.
- Trees: needle cards fail from side views (white sticks in `lighthouse.png`).
- No smoke, glow, sparks or working machines.

## Pillars

Weight (plinths, riveted steel, visible joinery; nothing floats), weather (rain streaks, rust bleed, soot, moss and lichen, salt, wet ground), work (smoke, furnace glow, tapping sparks, pistons, belts in step with the simulation, ore and coal spill).

## References

Real places: [Sydvaranger, Kirkenes](https://en.wikipedia.org/wiki/Sydvaranger) (iron ore mined from 1910, crushing/separation/briquetting by a harbour, ore railway and quay; main reference for ore and drill); [Engelsberg ironworks](https://en.wikipedia.org/wiki/Engelsberg_Ironworks) (charcoal blast furnace 1778, rebuilt in brick and raised in the 1870s, ore crusher, charcoal store, 1848 roasting kiln; smelter L1–2); [Røros copper works](https://verdensarvenroros.no/en/the-smelters) (smelting house on the river 1646–1953, black slag heaps; slag as spill, copper green); [Odda smelteverk](https://snl.no/Odda_Smelteverk) (carbide furnaces from 1908 in concrete and steel halls on hydro power; smelter L3).

Games: Anno 1800 (buildings made for a high camera, type readable at once; avoid its polished postcard look), Frostpunk (restrained palette, smoke and lamplight, weight; avoid brass steampunk and snow), The Riftbreaker (factory and hordes from one camera, base failures readable, clear particles; avoid neon and effect overload), They Are Billions (hordes readable as mass and individuals; not its painted 2D).

## Camera and scale

- **1 tile = 3 m** (owner, 28 Nov: scale is free, Godot can carry larger areas). 3×3 = 9×9 m, 5×5 = 15×15 m: real period works buildings. The island and map may grow toward Factorio and They Are Billions: many tiles, many buildings, large hordes.
- **The game camera is the player's camera, as in 0.22** (`public/render.js`): orthographic, looking down at 45° from the south (offset 0, 27, 27), zoom given as half the visible height in tiles (default 14, so 28 tiles tall). Every screenshot is taken through it.
- Three zoom levels: overview (outermost): type from silhouette and mass; default (28 tiles): level and equipment; close (innermost): materials, wear, animation.
- Detail in three tiers: primary form readable at about 40 px width, secondary equipment at 120 px, tertiary wear only close up. Detail must not add noise to the overview. No depth-of-field or tilt-shift.

## Readability system

Each type owns one dominant line visible without colour: **drill = diagonal** (inclined conveyor gallery), **smelter = vertical** (stack), **warehouse = horizontal** (long gable).

**Level = era + count.** Ordinary buildings have 11 levels (`MAX_UPGRADES` 10 in `public/shared/sim.js`), belts 21, turrets 30, so three models are not enough. Each building passes through three eras (timber and tar → brick and riveted iron → concrete and steel, extending the owner-accepted 25 Nov direction), and within an era the player counts the type's dominant element. The era reads from a distance, the count at default zoom, and the exact number on the game's level badge. Painted roof bands are retired.

| Levels | Era and material | Drill: drill heads | Smelter: stacks | Warehouse: doors and lanterns |
| --- | --- | --- | --- | --- |
| 1–4 | c. 1905: tarred timber, fieldstone, corrugated iron. Low and small | Timber frame with 1–4 pneumatic drills, timber chute into ore wagons | Stone and brick furnace house, timber charging bridge, 1–4 short brick stacks (~15 m) | Tarred log barn on a stone plinth, 1–4 sliding doors, timber ramp |
| 5–8 | c. 1925: machine brick, riveted steel, zinc. Taller and wider | Steel carriage with 1–4 drills, jaw crusher, inclined conveyor gallery to an ore bin | Brick with steel bands, steel skip hoist, slag heap, 1–4 stacks (~22 m) | Falu-red timber hall with 1–4 roof lanterns, concrete loading ramp |
| 9–11 | c. 1945: concrete, steel frame, fibre cement, glazing bands. Largest and tallest | Concrete pad, enclosed crusher house, long covered conveyor gallery (Sydvaranger) with 1–3 drills | Concrete hall with glazing band, pipe bridge, transformer, 1–3 tall stacks (~30 m) | Concrete store with 1–3 rail cranes and covered loading |

UI levels stay ordinary numbers. Belts (21 levels) and turrets (30 levels) get the same era-plus-count principle later; they are not part of the hero test.

## Ore

- Iron: banded iron as at Sydvaranger: dark grey-black rock with thin red-brown jasper and rust layers, breaking through the turf as glacially polished bedrock with striations, under a rusty weathered cap (gossan).
- Copper: dark schist with green malachite in cracks, blue-green staining in the soil. Coal: black seams in pale sandstone, black glossy soil.
- The deposit's edge follows the bedrock's shape: irregular but clear. A drill opens a shallow benched cut with drill holes, loose blocks and spill. The current stain and `iron_rock` shader are technical precursors.

## Palette (sRGB, before lighting)

No surface above about 45 % saturation except light and glow; no pure white (the lighthouse white is yellowed). Ground sits in the mid values; roofs and machinery at least 15 L* away from it, darker (tar, slate, machine paint) or lighter (weathered zinc, concrete).

- Terrain: summer turf `#5E6A3C`, heather `#6E5F52`, granite `#7A7770`, wet granite `#4A4945`, peat and mud `#3A3128`, gravel `#8A8378`.
- Ore: gossan soil `#3A2519`, ironstone `#4D4A4D`, jasper band `#7A2E1F`, fresh rust `#A3471A`, malachite `#4E7A68`, coal `#1E1D1C`.
- Buildings: tarred timber `#2A2622`, silvered pine `#8B867E`, machine brick `#7A3B2C`, faded Falu red `#7A2C20`, weathered zinc `#8C908E`, rusted sheet `#6B4632`, 1940 concrete `#9A968C`, slate `#3F4246`.
- Machines and light: grey-green machine paint `#4E594F`, red-lead primer `#7A3322`, black iron `#2E2E2F`, furnace glow (emissive) `#FF6A1F`, 2700 K incandescent `#FFB46B`, sea `#1F3A42`.

## Materials and wear

Three layers per surface: base (CC0 scan or baked from high poly), weather (rain streaks, soot, rust bleed, moss, salt) and contact (dirt band 0.3–0.6 m at the ground, spill, puddles). Edge wear from baked curvature exposes primer or iron. High-to-low baking in Blender (normal, AO, curvature). Shared trim sheets for windows, doors, railings, rivets, gutters and signs; decals for soot, rust runs, oil, period Norwegian and Swedish stencils. Texel density about 256 px/m for buildings and 512 px/m for hero machines.

## Light and atmosphere

Day: low Nordic sun 25–35°, warm ~5200 K, long shadows, cool sky fill, AgX, SDFGI, strong contact shadows, low morning mist over the sea and hollows. Swarm: dusk, sun toward 5°, thicker blue-grey fog, lamps and furnaces take over, lighthouse beam visible in the fog. Night: only 2700 K lamps, furnace mouths, sparks and the lighthouse; monsters as silhouettes, lit inside the beam.

## Animation (presentation only)

Presentation reads simulation state and never writes back; rates come from the simulation. Drill: bit rotation and percussion, piston crank kinematics, crusher shake, ore falling down the conveyor in step with production, dust. Smelter: skip hoist on ore arrival, pulsing furnace mouth glow, sunlit smoke column, sparks and a white-hot stream when tapping, heat shimmer. Belts: rollers and belt in step; cargo interpolated between simulation steps, gliding into and out of machines. Monsters: rigged in Blender with real skeletons; walk synced to distance covered, attack, hit, death. Near the camera they run as skeletal animation; in large swarms the same actions are baked to vertex animation textures so 300+ animals hold 60 fps.

## Technical budget (60 fps, 1080p, RTX 5070)

Buildings 15–40 k triangles by level with three LODs; hero machines up to 60 k close up; monsters 12–20 k with LODs. MultiMesh for nature, rock and spill; instancing of buildings by type and level. Frame budget 16.6 ms; SDFGI plus volumetric fog under about 5 ms together; GPU particles; cascades fitted to the camera. A fixed benchmark scene with a full factory and a swarm, timed by completed frames on the owner's card.

## Sources and licences

CC0 from Poly Haven and ambientCG, each file recorded in `assets/manifest.json` and `docs/LICENSING.md`. Buildings, machines, rigs and animation authored in Blender from scripts, so they are reproducible. No Megascans or Unreal-only licences. Paid packs or AI 3D are only proposed in step 4, with price and licence, and only if clearly better.

## Hero test (step 2, after approval)

The smelter across the three eras (levels 1, 4, 5, 9 and 11, so both era and count can be judged), the drill, one iron deposit and one monster (Shore Runner), at full quality in the slice. **Screenshots are exactly what the player sees: the game camera and angle with the full HUD** (top bar, swarms, inspector, build bar, map), 1920×1080, Godot on the owner's RTX 5070. Blender renders and free camera angles are not evidence. Matched before/after shots (overview, default and close zoom; day and swarm dusk), a grayscale check and a 400 px overview, a short clip (Godot movie writer) of drill, smelter, belt and the monster's walk, attack, hit and death, and measured frame times. State plainly what is still not good enough and wait for approval.

## Owner decisions, 28 Nov 2026

1. Level as era plus count across all 11 levels, instead of painted roof bands (owner: there are many more upgrades than 3).
2. The drill as a low, diagonal plant with an inclined conveyor gallery, not a tower and not mining yellow. Approved.
3. Ore as real bedrock (banded iron, malachite, coal seams), with a cut around drills. Approved.
4. Scale 1 tile = 3 m and a larger map in the spirit of Factorio and They Are Billions (owner: scale is free).
5. The palette above, with no pure white and no toy colours. Approved.
6. Evidence is always a screenshot from the game camera with the full UI (owner).
