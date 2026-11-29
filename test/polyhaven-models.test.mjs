// Scanned CC0 models replace hand-made primitives (owner, 25 Nov 2026: "no toy art").
import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';
import {manifestEntry,addEntries} from '../scripts/add-polyhaven-models.mjs';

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
  const body=blender.slice(blender.search(new RegExp(`def ${building}\\((level=1)?\\):`)));const end=body.indexOf('\ndef ',5);
  const calls=(body.slice(0,end).match(/\b(bbox|box|cylinder|window|clad|roof|plinth|chimney)\(/g)??[]).length;
  assert.ok(calls>=12,`${building} has ${calls} detailed parts`);
 }
});

test('the Electron package leaves raw model scans to the Godot build',async()=>{
 assert.match(await readFile('scripts/build.mjs','utf8'),/filter:src=>!src\.startsWith\(`\$\{CACHE\}\/models`\)/);
});

test('factory type and level read at a glance (owner, 25 Nov 2026)',async()=>{
 const blender=await readFile('scripts/blender/build_summer_harbour.py','utf8');
 const fnOf=type=>{const body=blender.slice(blender.indexOf(`def ${type}(level=1):`));return body.slice(0,body.indexOf('\ndef ',5));};
 const drillFn=blender.slice(blender.indexOf('def drill(level=1):'),blender.indexOf('def warehouse(level=1):'));
 assert.match(drillFn,/m\['mineyellow'\]/,'the drill is a mining-yellow machine');
 assert.doesNotMatch(drillFn,/headframe|sheave/i,'no headframe tower (owner, 25 Nov 2026)');
 // Drill and warehouse keep their 25 Nov level marks until their own hero pass.
 // Drills moved to era + head count in the hero test (28 Nov 2026); the warehouse keeps its marks until its pass.
 for(const type of ['warehouse']){
  const fn=fnOf(type);
  assert.match(fn,/level_marks\(|for k in range\(level\)/,`${type} paints its level`);
  assert.match(fn,/if level >= 2:|level - 1/,`${type} grows at level 2`);assert.match(fn,/level >= 3/,`${type} changes at level 3`);
  assert.match(fn,new RegExp(`export\\(f'${type}-\\{level\\}'\\)`));
 }
 assert.match(blender,/for level in range\(1, 12\): smelter\(level\); drill\(level\)/);
});

test('smelter: level = era + stack count over all 11 levels (ART_BIBLE v1.1, owner 28 Nov 2026)',async()=>{
 const blender=await readFile('scripts/blender/build_summer_harbour.py','utf8');
 const fn=blender.slice(blender.indexOf('def smelter(level=1):'),blender.indexOf('def smelter_v1('));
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
 assert.match(slice,/Model\(\$"\{m\.Kind\}-\{m\.Level\}"/,'models come from the layout by kind and level');
 for(const kind of ['drill','smelter','warehouse'])assert.match(layout,new RegExp(`new\\("${kind}", `),kind);
 assert.match(layout,/int\[\] west = \{ 1, 5, 9 \}, east = \{ 4, 8, 11 \}/,'drills across all three eras, low and high head counts');
 assert.match(layout,/int\[\] north = \{ 1, 4, 5 \}, south = \{ 8, 9, 11 \}/,'smelters across all three eras');assert.match(layout,/new\("warehouse", 3,/);
});
