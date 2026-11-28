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
 assert.match(slice,/st\.SetUV2\(new Vector2\(IslandShape\.OreStain\(x, z\), 0\)\)/,'every terrain vertex carries the stain');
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
 const base=rock.match(/uniform vec3 ironstone : source_color = vec3\(([\d.]+), ([\d.]+), ([\d.]+)\)/).slice(1).map(Number);
 assert.ok(Math.max(...base)<0.25,'ironstone base is dark');
 assert.match(rock,/streak/);assert.match(rock,/world_nrm\.y/,'streaks follow face steepness');
 assert.match(rock,/METALLIC = 0\.0/,'rock is not metallic');
 assert.match(rock,/ROUGHNESS = mix\(0\.48, 0\.9, rustiness\)/,'bare stone glossier than rust crust');
});

test('AgX tone mapping and a lower, warmer daylight sun',async()=>{
 const slice=await read('godot/scripts/HarbourSlice.cs');
 assert.match(slice,/ToneMapper\.Agx/);assert.doesNotMatch(slice,/ToneMapper\.Aces/);
 const day=slice.match(/: new Vector3\((-?\d+), (\d+), 0\),\s*\n\s*\};\s*\n\s*AddChild\(sun\)/);
 assert.ok(day,'daylight sun rotation found');
 const elevation=-Number(day[1]);
 assert.ok(elevation>=25&&elevation<=35,`sun elevation ${elevation}°`);
});
