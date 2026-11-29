// Godot game, step 1 of "playable in Windows" (owner, 29 Nov 2026): the factory loop runs on the new C# simulation.
// Source checks only (no browser); the simulation itself is tested headless in godot/tests/SimChecks.cs.
import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';

const read=async p=>(await readFile(p,'utf8')).replace(/\r\n/g,'\n');

test('the scene and HUD run on ColonySim, not slice data',async()=>{
 const slice=await read('godot/scripts/HarbourSlice.cs'),view=await read('godot/scripts/SimView.cs'),sim=await read('godot/scripts/ColonySim.cs');
 assert.match(sim,/public const float Step = \.05f;/,'fixed 20 steps per second, as 0.22');
 assert.doesNotMatch(sim,/using Godot;/,'the simulation is pure C#, testable headless');
 assert.match(slice,/StepSim\(dt\);/);assert.match(view,/sim\.Advance\(\);/);
 assert.doesNotMatch(slice,/new\("plate", "IRON PLATES", 286, 64\)/,'no invented resource numbers');
 assert.match(view,/colony\.Resources\.Add\(new\(id, StockNames\[id\], sim\.Stock\[id\]/,'the top bar shows simulated stock');
 assert.match(view,/Mathf\.Lerp\(c\.PrevX, c\.X, alpha\)/,'cargo glides between simulation steps');
});

test('the player builds with the mouse and keys',async()=>{
 const slice=await read('godot/scripts/HarbourSlice.cs'),hud=await read('godot/scripts/Hud.cs');
 assert.match(slice,/else if \(click\.Pressed\) TryBuild\(tool, tile\.Item1, tile\.Item2\);/,'a click builds the active card');
 assert.match(slice,/BuildBeltRow\(from, tile\)/,'belts are dragged into rows');
 for(const k of ['R','U','P','Q'])assert.match(slice,new RegExp(`cmd\\.Keycode == Key\\.${k}`),`key ${k}`);
 assert.match(hud,/public System\.Action<string> OnAction;/);assert.match(hud,/void UpdateNotice\(\)/,'a refused command says why');
 // The capture drives real mouse events through Godot's input, so the live path is exercised, not only the commands.
 assert.match(slice,/Input\.ParseInputEvent\(new InputEventMouseButton/);
});

test('Windows: a double-click start script until export templates are installed',async()=>{
 const cmd=await read('scripts/play.cmd'),ps=await read('scripts/play-godot.ps1'),presets=await read('godot/export_presets.cfg');
 assert.match(cmd,/play-godot\.ps1/);assert.match(ps,/--maximized/);assert.match(ps,/dotnet\.exe' build godot\/Ironhaven\.csproj/);
 assert.match(presets,/platform="Windows Desktop"/);assert.match(presets,/export_path="export\/windows\/Ironhaven\/Ironhaven\.exe"/);
});
