// Scanned CC0 models replace hand-made primitives (owner, 25 Nov 2026: "no toy art").
import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFile as fsRead} from 'node:fs/promises';
import {manifestEntry,addEntries} from '../scripts/add-polyhaven-models.mjs';
// Line endings depend on the checkout (CRLF on Windows); patterns below are written with \n.
const readFile=async(p,e)=>(await fsRead(p,e)).replace(/\r\n/g,'\n');

const api={gltf:{'2k':{gltf:{url:'https://dl.polyhaven.org/x_2k.gltf',size:10,md5:'a'.repeat(32),include:{'x.bin':{url:'https://dl.polyhaven.org/x.bin',size:20,md5:'b'.repeat(32)}}}}}};

test('a Poly Haven model becomes a pinned CC0 manifest entry with every included file',()=>{
 const entry=manifestEntry('x','2k',api);
 assert.equal(entry.license,'CC0-1.0');assert.equal(entry.kind,'model');assert.equal(entry.source,'https://polyhaven.com/a/x');
 assert.deepEqual(Object.keys(entry.files),['x.gltf','x.bin']);assert.equal(entry.files['x.bin'].size,20);
 assert.throws(()=>manifestEntry('x','8k',api),/no 8k glTF/);
});

test('adding models never duplicates an id',()=>{
 const manifest={assets:[{id:'x'}]};
 assert.equal(addEntries(manifest,[{id:'x'},{id:'y'}]).assets.length,2);
});

test('the harbour uses scanned trees, coast rock, pier and boats, each decimated to a budget',async()=>{
 const manifest=JSON.parse(await readFile('assets/manifest.json','utf8'));
 const ids=new Set(manifest.assets.map(a=>a.id));
 const blender=await readFile('scripts/blender/build_summer_harbour.py','utf8');
 for(const id of ['coast_rocks_01','modular_wooden_pier','ship_pinnace','dutch_ship_medium']){
  assert.ok(ids.has(id),id);assert.match(blender,new RegExp(`'${id}': \\d+`),`${id} has a polygon budget`);
 }
 assert.ok(ids.has('fir_tree_01'));assert.match(blender,/def fir\(\): conifer\('fir_tree_01'\)/,'spruce needles are baked to cards, not decimated');
 assert.ok(!ids.has('pine_tree_01'),'the 950 MB pine scan does not fit a build machine');
 const slice=await readFile('godot/scripts/HarbourSlice.cs','utf8');
 assert.match(slice,/nature-fir_tree_01/);assert.match(slice,/BuildHarbour\(\)/);
 assert.doesNotMatch(slice,/DofBlurFarEnabled = true/,'no tilt-shift miniature blur');
 assert.doesNotMatch(slice,/new SphereMesh \{ Radius = 0\.5f/,'ore is scanned rock, not spheres');
});

test('buildings are built with trim, bevels and cladding, not bare boxes',async()=>{
 const blender=await readFile('scripts/blender/build_summer_harbour.py','utf8');
 for(const kit of ['def bevel','def clad','def window','def roof','def plinth','def chimney'])assert.ok(blender.includes(kit),kit);
 for(const building of ['smelter','drill','warehouse','lighthouse']){
  const body=blender.slice(blender.search(new RegExp(`def ${building}\\((level=1[^)]*)?\\):`)));const end=body.indexOf('\ndef ',5);
  const calls=(body.slice(0,end).match(/\b(bbox|box|cylinder|window|clad|roof|plinth|chimney)\(/g)??[]).length;
  assert.ok(calls>=12,`${building} has ${calls} detailed parts`);
 }
});

test('the Electron package leaves raw model scans to the Godot build',async()=>{
 assert.match(await readFile('scripts/build.mjs','utf8'),/filter:src=>!src\.startsWith\(`\$\{CACHE\}\/models`\)/);
});

test('factory type and level read at a glance (owner, 25 Nov 2026)',async()=>{
 const blender=await readFile('scripts/blender/build_summer_harbour.py','utf8');
 const fnOf=type=>{const body=blender.slice(blender.indexOf(`def ${type}(level=1`));return body.slice(0,body.indexOf('\ndef ',5));};
 // Owner approved the hero test (29 Nov 2026): the superseded v1 models are gone, and no building paints its level.
 assert.doesNotMatch(blender,/def (smelter|drill)_v1\(/);assert.doesNotMatch(blender,/def level_marks\(/,'painted roof bands are retired');
 const drillFn=fnOf('drill');
 assert.doesNotMatch(drillFn,/mineyellow/,'period grey-green machinery, not mining yellow (ART_BIBLE)');
 assert.doesNotMatch(drillFn,/headframe|sheave/i,'no headframe tower (owner, 25 Nov 2026)');
 assert.match(blender,/for level in range\(1, 12\): smelter\(level\); drill\(level\); warehouse\(level\)/,'every levelled building covers all eleven levels');
});

test('smelter: level = era + stack count over all 11 levels (ART_BIBLE v1.1, owner 28 Nov 2026)',async()=>{
 const blender=await readFile('scripts/blender/build_summer_harbour.py','utf8');
 const fn=blender.slice(blender.indexOf('def smelter(level=1):'),blender.indexOf('def drill_head('));
 const era=blender.slice(blender.indexOf('def era_of(level):'),blender.indexOf('def tapered('));
 assert.match(era,/return \(1, level\) if level <= 4 else \(2, level - 4\) if level <= 8 else \(3, level - 8\)/,'eras 1–4, 5–8, 9–11');
 assert.match(fn,/era, count = era_of\(level\)/);
 assert.match(fn,/for i, y in enumerate\(ys\): smelter_stack/,'one stack per level within the era, in a row along local y so they stand apart on screen');
 assert.match(fn,/height = \{1: 4\.6, 2: 6\.8, 3: 9\.4\}\[era\]/,'stacks grow taller with each era (about 14, 20 and 28 m at 3 m per tile)');
 for(const era of [1,2,3])assert.match(fn,new RegExp(`(if|elif) era == ${era}:|else:`));
 assert.match(fn,/rusttin/);assert.match(fn,/'brick'/);assert.match(fn,/'cast'/,'timber and stone, then brick, then concrete');
 assert.doesNotMatch(fn,/level_marks\(/,'no painted roof bands (retired by the art bible)');
 assert.match(fn,/'hopper', \(\.6, \.6, \.4\), \(-1\.55,/,'ore hopper over the −x side (the ore belt)');assert.match(fn,/'chute-out'.*\(1\.5,/,'plate chute on +x');
 assert.match(blender,/anchor\(f'smoke-\{prefix\}'/);assert.match(fn,/anchor\('furnace-glow'/,'anchors for smoke and glow');
 assert.match(blender,/for level in range\(1, 12\): smelter\(level\)/,'all eleven levels are exported');
 assert.match(blender,/'cast': texture_material\('cast-concrete', 'concrete', .*saturation=\.12\)/,'concrete without the scan’s rust stains');
 const effects=await readFile('godot/scripts/HarbourSlice.cs','utf8');
 assert.match(effects,/FindChildren\("smoke-\*"/);assert.match(effects,/GpuParticles3D Smoke\(\)/);assert.match(effects,/FindChildren\("furnace-glow"/);
 // The slice places the exported level models from its factory layout (godot/scripts/FactoryLayout.cs).
 const slice=await readFile('godot/scripts/HarbourSlice.cs','utf8'),layout=await readFile('godot/scripts/FactoryLayout.cs','utf8');
 const view=await readFile('godot/scripts/SimView.cs','utf8'),simSrc=await readFile('godot/scripts/ColonySim.cs','utf8');
 assert.match(view,/\$"\{b\.Kind\.Id\}-\{Math\.Min\(b\.Level, 11\)\}"/,'models come from the simulation by kind and level');
 assert.match(simSrc,/public void SeedFromLayout\(\)/,'the simulation starts from the layout');
 for(const kind of ['drill','smelter','warehouse'])assert.match(layout,new RegExp(`new\\("${kind}", `),kind);
 assert.match(layout,/int\[\] west = \{ 1, 5, 9 \}, east = \{ 4, 8, 11 \}/,'drills across all three eras, low and high head counts');
 assert.match(layout,/int\[\] north = \{ 1, 4, 5 \}, south = \{ 8, 9, 11 \}/,'smelters across all three eras');for(const lv of [4,7,10])assert.match(layout,new RegExp(`new\\("warehouse", ${lv},`),`warehouse level ${lv}`);
});

test('warehouse: level = era + count over all 11 levels, a long horizontal gable (owner approved the hero test, 29 Nov 2026)',async()=>{
 const blender=await readFile('scripts/blender/build_summer_harbour.py','utf8');
 const fn=blender.slice(blender.indexOf('def warehouse(level=1):'),blender.indexOf('def lighthouse():'));
 assert.match(fn,/era, count = era_of\(level\)/);
 for(const era of [1,2])assert.match(fn,new RegExp(`(if|elif) era == ${era}:`));assert.match(fn,/\n    else:\n/);
 // The counted element per era: sliding doors, roof lanterns on the ridge, travelling rail cranes.
 assert.match(fn,/for i, x in enumerate\(spaced\(count, L\)\):\n\s+sliding_door/,'era I: one sliding door per level');
 assert.match(fn,/for i, x in enumerate\(spaced\(count, L - \.6\)\):\n\s+bbox\(f'lantern\{i\}'/,'era II: one roof lantern per level');
 assert.match(fn,/xs = \{1: \[0\], 2: \[-1\.0, 1\.0\], 3: \[-1\.5, 0, 1\.5\]\}\[count\]/,'era III: one crane per level, spaced across the screen');
 // Materials by era: tarred logs, Falu-red boards, cast concrete; no clean white trim and no painted level bands.
 assert.match(fn,/log_walls\('logs'.*m\['tar'\]\)/);assert.match(fn,/clad\('hall', L, D, z0, wall, m\['red'\], m\['redboard'\]\)/);assert.match(fn,/m\['cast2'\]/);
 assert.doesNotMatch(fn,/m\['white'\]|level_marks/);
 // Horizontal dominant line: the ridge runs along x (eaves to the camera), and the roof texture turns with it.
 assert.match(fn,/along_x\(lambda: roof\(/);assert.match(blender,/d\.uv = \(d\.uv\.y, d\.uv\.x\)/);
 // Plates come in on the −x wall, where the plate belts end; the slice keeps warehouses facing the camera.
 for(const part of ['intake-chute','intake-table','intake-house'])assert.ok(fn.includes(`'${part}'`),part);
 assert.match(fn,/export\(f'warehouse-\{level\}'\)/);
 assert.match(await readFile('godot/scripts/SimView.cs','utf8'),/"warehouse" or "lighthouse" or /,'warehouses face the camera');
});

test('lighthouse: yellowed lime render with one red-lead day mark, not candy stripes (ART_BIBLE palette)',async()=>{
 const blender=await readFile('scripts/blender/build_summer_harbour.py','utf8');
 const fn=blender.slice(blender.indexOf('def lighthouse():'),blender.indexOf('def creatures():'));
 assert.doesNotMatch(fn,/redrender|lighthouse-white/,'the red and white bands are gone');
 assert.match(fn,/o\.name = 'tower'.*m\['lime'\]/s);assert.match(fn,/o\.name = 'daymark'/);
 const lime=blender.match(/'lime': texture_material\('yellowed-lime-render', 'concrete', \(([\d.]+), ([\d.]+), ([\d.]+), 1\)/).slice(1).map(Number);
 assert.ok(lime[2]<lime[0]&&Math.max(...lime)<.85,'no pure white: the render is yellowed');
 // The game hangs its beam at 7.07; the lantern glass must surround it.
 const [,r,h,z]=fn.match(/cylinder\('lantern', ([\d.]+), ([\d.]+), \(0, 0, ([\d.]+)\)/).map(Number);
 assert.ok(Math.abs(z-7.07)<h/2-.1,`lantern ${z}±${h/2} holds the beam at 7.07`);
 assert.match(await readFile('godot/scripts/HarbourSlice.cs','utf8'),/Height\(0, 0\) \+ 7\.07f/);
 assert.match(fn,/corbel/);assert.match(fn,/m\['blackiron'\]/);
});

test('the review script refreshes textures of rebuilt models',async()=>{
 const ps=await readFile('scripts/godot-review.ps1','utf8');
 assert.match(ps,/LastWriteTime -ge \$started/);assert.match(ps,/Remove-Item -Force/);
});
test('types read apart without clicking: assembler sawtooth roof and type badges (owner, 29 Nov 2026)',async()=>{
 const blender=await readFile('scripts/blender/build_summer_harbour.py','utf8');
 const fn=blender.slice(blender.indexOf('def assembler(level=1):'),blender.indexOf('def lighthouse():'));
 // The assembler owns a silhouette no other type has: a north-light sawtooth roof, one bay per level within the era.
 assert.match(blender,/def tooth\(name, length, y0, y1, base, h, cover, glass, ends\):/);
 assert.match(fn,/era, count = era_of\(level\)/);assert.match(fn,/for i in range\(count\): tooth\(/);
 for(const other of ['smelter','drill','warehouse']){const body=blender.slice(blender.indexOf(`def ${other}(level=1):`));assert.doesNotMatch(body.slice(0,body.indexOf('\ndef ',5)),/tooth\(/,`${other} has no sawtooth roof`);}
 assert.doesNotMatch(fn,/smelter_stack|chimney\(/,'no stacks on the assembler, so it never reads as a smelter');
 assert.match(fn,/'intake-hatch'/);assert.match(fn,/export\(f'assembler-\{level\}'\)/);
 assert.match(blender,/warehouse\(level\); assembler\(level\)/,'all eleven assembler levels are built');
 const layout=await readFile('godot/scripts/FactoryLayout.cs','utf8'),slice=await readFile('godot/scripts/HarbourSlice.cs','utf8');
 assert.match(layout,/Machines\.Add\(new\("assembler", shop\[k\]/);assert.match(await readFile('godot/scripts/ColonySim.cs','utf8'),/\["assembler"\] = new\("assembler", "Assembler", "assembler", Role\.Machine, 3,/);
 // Every building carries a badge with its type pictogram (the build card's icon), plus its level when zoomed in.
 const hud=await readFile('godot/scripts/Hud.cs','utf8');
 assert.match(hud,/row\.AddChild\(Pic\(Icon\(b\.Icon\), 16, PlateLo\)\)/);
 assert.doesNotMatch(hud,/b\.Level <= 1\) continue/,'level 1 buildings get a badge too');
 assert.match(hud,/BadgeLevelZoom = 45, BadgeIconZoom = 90/);
});