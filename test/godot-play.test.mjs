// Godot game, step 1 of "playable in Windows" (owner, 29 Nov 2026): the factory loop runs on the new C# simulation.
// Source checks only (no browser); the simulation itself is tested headless in godot/tests/SimChecks.cs.
import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';

const read=async p=>(await readFile(p,'utf8')).replace(/\r\n/g,'\n');

test('the scene and HUD run on ColonySim, not slice data',async()=>{
 const slice=await read('godot/scripts/HarbourSlice.cs'),view=await read('godot/scripts/SimView.cs'),sim=await read('godot/scripts/ColonySim.cs');
 assert.match(sim,/public const int TicksPerSecond = 60;/,'60 ticks per second (owner, 29 Nov 2026)');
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

test('building models share one material library instead of embedding textures (6.6 GB of imports before)',async()=>{
 const blender=await read('scripts/blender/build_summer_harbour.py'),lib=await read('godot/scripts/SurfaceLibrary.cs'),slice=await read('godot/scripts/HarbourSlice.cs');
 assert.match(blender,/export_format='GLB', export_apply=True, export_image_format='NONE'\)/,'building GLBs carry no images');
 assert.match(blender,/json\.dump\(known, open\(path, 'w'\)/,'materials.json is written beside the models');
 assert.match(lib,/res:\/\/assets\/models\/materials\.json/);assert.match(lib,/res:\/\/shaders\/surface\.gdshader/);
 assert.match(slice,/SurfaceLibrary\.Apply\(node\)/);
 assert.match(await read('godot/export_presets.cfg'),/include_filter="assets\/models\/materials\.json"/,'the library ships with the export'); assert.match(await read('godot/export_presets.cfg'),/exclude_filter="tests\/\*, export\/\*, assets\/models\/nature-coast_land_rocks_02\*/,'unused scans stay out of the download');
});

test('belts move their surface at the speed the simulation moves cargo (owner: smooth belts)',async()=>{
 const shader=await read('godot/shaders/belt.gdshader'),view=await read('godot/scripts/SimView.cs');
 assert.match(shader,/instance uniform float speed/);assert.match(shader,/belt_time \* speed/);
 assert.match(view,/SetInstanceShaderParameter\("speed", ColonySim\.BeltTilesPerSecond\(b\.Level\)\)/);
 assert.match(view,/GlobalShaderParameterSet\("belt_time", simTime \+ alpha \* ColonySim\.Step\)/,'the ribs follow simulated time, so pause and speed match');
 assert.match(await read('godot/project.godot'),/\[shader_globals\][\s\S]*belt_time=/);
});

test('every building type, deposit and swarm is in the game, and a scripted player proves it',async()=>{
 const sim=await read('godot/scripts/ColonySim.cs'),play=await read('godot/scripts/Playthrough.cs'),view=await read('godot/scripts/SimView.cs'),catalog=await read('godot/scripts/ColonyView.cs');
 for(const k of ['drill','copperDrill','coalMine','sawmill','smelter','assembler','foundry','circuitLab','componentFactory','warehouse','splitter','generator','coalGenerator','lamp','turret','gunTurret','mortar','pulseTurret','wall','belt'])
  {assert.match(sim,new RegExp(`\\["${k}"\\] = new\\("${k}"`),k);assert.match(catalog,new RegExp(`K\\("${k}"\\)`),`${k} has a build card`);}
 assert.match(sim,/if \(Shortage\(cost\) != null\) return false;/,'spending checks first, so stock never goes negative');
 assert.match(play,/public static List<Step> Plan\(/);assert.match(view,/autoplay\?\.Tick\(\)/,'--autoplay runs the same scripted player in real time');
 assert.match(view,/Model\(\$"creature-\{h\.Species\}"/,'hostiles are drawn from the simulation');
});

test('the preview release builds on a tag push, ships a patcher and points the patcher at it',async()=>{
 const wf=await read('.github/workflows/release-preview.yml'),notes=await read('godot/PREVIEW_NOTES.md');
 assert.match(wf,/tags: \['preview-v\*'\]/);assert.match(wf,/does not match preview-version\.json/);
 assert.match(wf,/gh release upload "preview-v\$version" release\\Ironhaven-Patcher\.exe/,'the patcher with the preview channel is attached');
 assert.match(wf,/git push origin channel:main/,'previews\/channel.json on main is updated after verification');
 assert.match(wf,/--notes-file godot\/PREVIEW_NOTES\.md/);assert.match(notes,/Godot preview/);
 assert.match(await read('godot/preview-version.json'),/"version":"0\.2\.\d+"/);
 assert.match(wf,/mkdir -p previews/,'the pointer file is created on main if it is missing');assert.match(wf,/if: \$\{\{ !cancelled\(\) \}\}/);
 const patcher=await read('.github/workflows/release-preview-patcher.yml');assert.match(patcher,/tags: \['preview-patcher-v\*'\]/);assert.match(patcher,/gh release upload "preview-v\$version" release\\Ironhaven-Patcher\.exe --clobber/);
});
test('the max goal is tested: one building of every type to its top level (owner, 29 Nov 2026)',async()=>{
 const play=await read('godot/scripts/Playthrough.cs'),checks=await read('godot/tests/SimChecks.cs'),view=await read('godot/scripts/SimView.cs');
 assert.match(play,/public bool MaxGoal;/);assert.match(play,/if \(n > Sim\.Capacity\) \{ MoreStorage\(\); return; \}/,'builds storage when a price exceeds capacity');
 assert.match(checks,/foreach \(var kind in ColonySim\.Kinds\.Keys\) check\(tp\.Maxed\.Contains\(kind\)/,'every type must reach max');
 assert.match(view,/new Playthrough\(sim\) \{ MaxGoal = true \}/,'--autoplay pursues the same goal');
 assert.match(play,/public static readonly Line\[\] Expansion =/,'extra production lines before the climb');assert.match(play,/bool full = Sim\.Stock\[made\] > Stockpile;/,'overstocked machines are paused');
 assert.match(checks,/top\.Time < 120 \* 60/,'every type at max within two hours of play');
});
test('every menu and HUD button works (owner, 29 Nov 2026), checked by --uitest through the real GUI',async()=>{
 const hud=await read('godot/scripts/Hud.cs'),view=await read('godot/scripts/SimView.cs'),slice=await read('godot/scripts/HarbourSlice.cs'),sim=await read('godot/scripts/ColonySim.cs');
 for(const a of ['resume','save','load','restart','settings','fullscreen','vsync','quality','help','quit'])assert.match(hud,new RegExp(`MenuButton\\("[^"]*", "${a}"`),`menu: ${a}`);
 for(const a of ['autoLight','aimLight','help','menu','callSwarm','pauseGame','speed'])assert.match(hud,new RegExp(`OnAction\\?\\.Invoke\\("${a}"\\)`),`HUD: ${a}`);
 assert.doesNotMatch(hud,/Btn\("♪"/,'no dead sound button');assert.doesNotMatch(hud,/COLONY DETAILS|Details & settings|"–   ×"/,'no dead labels dressed as buttons');
 assert.match(hud,/static void Centre\(Control c\)/,'menus are centred by explicit anchors (the preset left them half off screen)');
 assert.match(view,/case "save":[\s\S]*sim\.Save\(\)/);assert.match(view,/case "load":[\s\S]*ReloadCurrentScene/);assert.match(view,/cfg\.Save\(SettingsPath\)/,'settings are remembered');
 assert.match(sim,/public string Save\(\)/);assert.match(sim,/public void Load\(string json\)/);assert.match(sim,/public void AimBeam\(float x, float z\)/);
 assert.match(slice,/Key\.F1/);assert.match(slice,/cmd\.Keycode == Key\.L/);assert.match(view,/async System\.Threading\.Tasks\.Task UiTestSteps\(\)/,'--uitest clicks every button');
});