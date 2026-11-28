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
 const roofOf=type=>{const body=blender.slice(blender.indexOf(`def ${type}(level=1):`));return body.slice(0,body.indexOf('\ndef ',5)).match(/roof\('h?roof', [^)]*?m\['(\w+)'\]/)[1];};
 const roofs={smelter:roofOf('smelter'),warehouse:roofOf('warehouse')};
 assert.notEqual(roofs.smelter,roofs.warehouse,'smelter and warehouse roofs differ');
 const drillFn=blender.slice(blender.indexOf('def drill(level=1):'),blender.indexOf('def warehouse(level=1):'));
 assert.match(drillFn,/m\['mineyellow'\]/,'the drill is a mining-yellow machine');
 assert.doesNotMatch(drillFn,/headframe|sheave/i,'no headframe tower (owner, 25 Nov 2026)');
 for(const type of ['smelter','drill','warehouse']){
  const body=blender.slice(blender.indexOf(`def ${type}(level=1):`));const fn=body.slice(0,body.indexOf('\ndef ',5));
  assert.match(fn,/level_marks\(|for k in range\(level\)/,`${type} paints its level`);
  assert.match(fn,/if level >= 2:|level - 1/,`${type} grows at level 2`);assert.match(fn,/level >= 3/,`${type} changes at level 3`);
  assert.match(fn,new RegExp(`export\\(f'${type}-\\{level\\}'\\)`));
 }
 assert.match(blender,/for k in range\(level\):/,'one painted band per level');
 assert.match(blender,/for level in \(1, 2, 3\): builder\(level\)/);
 // The slice places the exported level models from its factory layout (godot/scripts/FactoryLayout.cs).
 const slice=await readFile('godot/scripts/HarbourSlice.cs','utf8'),layout=await readFile('godot/scripts/FactoryLayout.cs','utf8');
 assert.match(slice,/Model\(\$"\{m\.Kind\}-\{m\.Level\}"/,'models come from the layout by kind and level');
 for(const kind of ['drill','smelter','warehouse'])assert.match(layout,new RegExp(`new\\("${kind}", `),kind);
 assert.match(layout,/1 \+ lv % 3/,'drill levels 1–3 side by side');assert.match(layout,/new\("warehouse", 3,/);
});
