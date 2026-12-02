// Godot slice: iron deposit blended into the terrain, ironstone rock with rust streaks, AgX and a
// lower sun (owner, 25 Nov 2026: ore looked dull and the slice still read as a cartoon).
// Source checks only: no browser is involved (owner, 28 Nov 2026). The stain maths itself is tested
// in godot/tests/IslandMath.cs.
import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';

const read=p=>readFile(p,'utf8');

test('the iron deposit is stained into the terrain mesh, not painted on rocks',async()=>{
 const slice=await read('godot/scripts/HarbourSlice.cs'),shape=await read('godot/scripts/IslandShape.cs'),terrain=await read('godot/shaders/terrain.gdshader');
 assert.match(shape,/public static float OreStain\(float x, float z\)/);
 assert.match(slice,/uv2\[v\] = new Vector2\(IslandShape\.OreStain\(x, z\), IslandShape\.CopperStain\(x, z\) - IslandShape\.CoalStain\(x, z\)\)/,'every terrain vertex carries the iron, copper and coal stains');
 assert.match(slice,/Mesh\.ArrayType\.TexUV2\] = uv2/,'the stain reaches the mesh as UV2');
 assert.match(terrain,/UV2\.x/,'the terrain shader reads the stain');
 assert.match(terrain,/uniform sampler2D rust_albedo/);
 assert.match(slice,/SetShaderParameter\("rust_albedo"/);
 const samplers=(terrain.match(/uniform sampler2D/g)??[]).length;
 assert.ok(samplers<=16,`terrain uses ${samplers} samplers`);
 assert.match(slice,/rng\.Randf\(\) > stain/,'outcrops are scattered by stain density, thinning toward the rim');
});

test('ore outcrops are dark ironstone weeping rust, not a flat orange tint',async()=>{
 const slice=await read('godot/scripts/HarbourSlice.cs'),rock=await read('godot/shaders/iron_rock.gdshader');
 assert.doesNotMatch(slice,/Surface\("rust", new Color\(0\.58f/,'the old flat rust tint is gone');
 assert.match(slice,/res:\/\/shaders\/iron_rock\.gdshader/);
 for(const p of ['rock_albedo','rock_normal','rust_albedo'])assert.match(slice,new RegExp(`SetShaderParameter\\("${p}"`),p);
 // Value separation (first Godot render, 28 Nov 2026): near-black rock vanished into the dark iron ground.
 const vec=(src,name)=>src.match(new RegExp(`uniform vec3 ${name} : source_color = vec3\\(([\\d.]+), ([\\d.]+), ([\\d.]+)\\)`)).slice(1).map(Number);
 const lum=([r,g,b])=>0.2126*r+0.7152*g+0.0722*b;
 const stone=vec(rock,'ironstone'),ground=vec(await read('godot/shaders/terrain.gdshader'),'iron_ground');
 assert.ok(lum(stone)>lum(ground)*1.5,`outcrops (${lum(stone).toFixed(3)}) stand out from the iron ground (${lum(ground).toFixed(3)})`);
 assert.ok(Math.max(...stone)<0.4,'ironstone stays a dark stone, not pale granite');
 assert.ok(ground[0]>ground[2]*1.8&&lum(ground)>0.12,'iron ground is rust-brown earth, not black');
 assert.match(rock,/streak/);assert.match(rock,/world_nrm\.y/,'streaks follow face steepness');
 assert.match(rock,/METALLIC = 0\.0/,'rock is not metallic');
 assert.match(rock,/ROUGHNESS = mix\(0\.48, 0\.9, rustiness\)/,'bare stone glossier than rust crust');
});

test('the deposit is ice-scoured banded-iron bedrock (ART_BIBLE v1.1, hero test)',async()=>{
 const rock=await read('godot/shaders/iron_rock.gdshader'),bedrock=await read('godot/scripts/Bedrock.cs'),slice=await read('godot/scripts/HarbourSlice.cs');
 // Whalebacks: smooth stoss side, steep plucked lee side, jointed facets, partly buried; built per variant and instanced.
 assert.match(bedrock,/public static ArrayMesh Whaleback\(int seed/);assert.match(bedrock,/Mathf\.Lerp\(1\.6f, 4\.5f, lee\)/);assert.match(bedrock,/Mathf\.Floor\(/,'joint facets');
 assert.match(slice,/Mesh = Bedrock\.Whaleback\(v\)/);assert.doesNotMatch(slice,/Scatter\("nature-boulder_01", outcrops/,'no squashed boulder scans as bedrock');
 assert.match(slice,/FootprintTaken\(x, z, size \* \.7f\)/,'outcrops stay clear of machines and belts');
 // Banded iron: steeply dipping beds so layers stripe the tops; magnetite dominates, jasper is thin and dark.
 assert.match(rock,/vec3 bedding = normalize\(vec3\(1\.0, 0\.35, 0\.55\)\)/);
 const jasper=rock.match(/jasper_col : source_color = vec3\(([\d.]+), ([\d.]+), ([\d.]+)\)/).slice(1).map(Number);
 assert.ok(Math.max(...jasper)<=.35,'jasper is dark red, not orange confetti');assert.match(rock,/caked \* 0\.35/);
});

test('light slows enemies: the lighthouse beam and street lamps (owner, 29 Nov 2026)',async()=>{
 const rules=await read('godot/scripts/LightRules.cs'),slice=await read('godot/scripts/HarbourSlice.cs'),ref=await read('docs/godot/GAME_0.22_REFERENCE.md');
 assert.match(rules,/public const float LitSpeed = \.65f;/);assert.match(rules,/public const float LampRadius = 6f;/);
 assert.match(slice,/LightRules\.InBeam\(x, z, 0, 0, bx, bz, reach, half\)/,'the turning beam slows what it lights');
 assert.match(slice,/foreach \(var l in lampSpots\) if \(LightRules\.InLamp\(x, z, l\.X, l\.Z\)\)/,'every street lamp slows what it lights');
 assert.match(slice,/float speed = Speed \* LightFactor;/);assert.match(slice,/Rig\.SpeedScale = speed \//,'the walk cycle slows with the body, so feet do not slide');
 assert.match(ref,/Owner rule \(29 Nov 2026\): light slows enemies/);
});

test('iron ore is plain to see and named on hover (owner, 29 Nov 2026)',async()=>{
 const slice=await read('godot/scripts/HarbourSlice.cs'),ore=await read('godot/shaders/iron_ore.gdshader'),bedrock=await read('godot/scripts/Bedrock.cs'),hud=await read('godot/scripts/Hud.cs'),deposits=await read('godot/scripts/Deposits.cs');
 // Loose broken ore litters the field, and the ore belts carry the same lumps in the same material.
 assert.match(bedrock,/public static ArrayMesh OreLump\(int seed\)/);assert.match(bedrock,/SetSmoothGroup\(uint\.MaxValue\)/,'faceted broken rock');
 assert.match(slice,/ScatterOreLumps\(\);/);assert.match(slice,/ScatterLumps\(IslandShape\.OreX, IslandShape\.OreZ, 12, 15, IslandShape\.OreStain, "ore", IronOre\(\), 900\)/);
 assert.match(await read('godot/scripts/SimView.cs'),/cargo\["ore"\] = Make\(OreLumpMesh\(1\), IronOre\(\)\)/,'belt ore (drawn from the simulation) matches field ore');
 // Steel-grey metallic lumps with hematite glitter; red powder stays slight (pass 1 read as red confetti).
 assert.match(ore,/METALLIC = mix\(0\.55, 0\.9, flake\)/);assert.match(ore,/step\(0\.9, hash\(cell\)\)/,'glittering hematite flakes');
 const powder=Number(ore.match(/uniform float powder_amount = ([\d.]+);/)[1]);assert.ok(powder<=.2,`powder ${powder}`);
 const steel=ore.match(/ore_steel : source_color = vec3\(([\d.]+), ([\d.]+), ([\d.]+)\)/).slice(1).map(Number);assert.ok(steel[2]>steel[0],'blue-grey steel, not rust');
 // Hover readout names ore, rock, richness and the machine; the minimap legend names the ore colour.
 assert.match(deposits,/"Iron ore"/);assert.match(deposits,/"Iron drill"/);
 assert.match(slice,/colony\.Hovered = building \? null : Deposits\.At\(x, z\);/);
 assert.match(hud,/tipMined\.Text = "Mine with " \+ d\.MinedBy;/);assert.match(hud,/"● IRON", mono, 9, OreMap/);assert.match(hud,/"● COPPER", mono, 9, CopperMap/);
 assert.match(slice,/Lerp\(Hud\.OreMap,/,'the minimap paints ore in the legend colour');
});

test('placement grid shows exactly how far the ore goes (owner, 29 Nov 2026)',async()=>{
 const slice=await read('godot/scripts/HarbourSlice.cs'),terrain=await read('godot/shaders/terrain.gdshader'),hud=await read('godot/scripts/Hud.cs');
 // The grid reads the same per-tile rule as the drill check: baked from Deposits.IsOreTile, sampled per tile.
 assert.match(slice,/if \(Deposits\.ItemAt\(origin \+ i, origin \+ j\) is string item\) tiles\.SetPixel/);
 assert.match(terrain,/uniform sampler2D ore_tiles : filter_nearest/);assert.match(terrain,/texelFetch\(ore_tiles, t, 0\)/);
 assert.match(terrain,/float boundary = max\(abs\(is_ore - side_x\), abs\(is_ore - side_z\)\);/,'a bold line where ore meets non-ore');
 assert.match(terrain,/if \(placing > 0\.5\)/,'the grid shows only while placing');
 const samplers=(terrain.match(/uniform sampler2D/g)??[]).length;assert.ok(samplers<=16,`terrain uses ${samplers} samplers`);
 // Loose ore lies only on ore tiles, so the grid edge and the visible edge agree.
 assert.match(slice,/if \(Deposits\.ItemAt\(Deposits\.Tile\(x\), Deposits\.Tile\(z\)\) != item \|\| FootprintTaken/);
 // Build cards and number keys start placement; Esc or right click cancels; the readout counts ore tiles.
 assert.match(slice,/OnTool = Place/);assert.match(hud,/OnTool\?\.Invoke/);assert.match(slice,/key\.Keycode is >= Key\.Key1 and <= Key\.Key9 or Key\.Key0/);
 assert.match(hud,/\{f\.Ore\} under it: \{f\.OreTiles\} \/ \{f\.Tiles\} tiles/);
});

test('AgX tone mapping and a lower, warmer daylight sun',async()=>{
 const slice=await read('godot/scripts/HarbourSlice.cs');
 assert.match(slice,/ToneMapper\.Agx/);assert.doesNotMatch(slice,/ToneMapper\.Aces/);
 const day=slice.match(/: new Vector3\((-?\d+), (\d+), 0\),\s*\n\s*\};\s*\n\s*AddChild\(sun\)/);
 assert.ok(day,'daylight sun rotation found');
 const elevation=-Number(day[1]);
 assert.ok(elevation>=25&&elevation<=35,`sun elevation ${elevation}°`);
});
