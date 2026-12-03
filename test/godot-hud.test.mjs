// Godot game camera and HUD (owner, 28 Nov 2026: screenshots must be exactly what the player sees, from the game
// camera with the UI). Source checks only, no browser. Camera maths is tested in godot/tests/IslandMath.cs.
import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFile,readdir,stat} from 'node:fs/promises';
import {iconPaths,svg,FONTS,OUT} from '../scripts/export-godot-ui.mjs';

const read=p=>readFile(p,'utf8');

test('every 0.22 pictogram, the material atlas and the OFL fonts with their licences are in the Godot project',async()=>{
 const paths=iconPaths(await read('public/icons.js'));
 assert.ok(Object.keys(paths).length>=30);
 // Line endings may be CRLF on a Windows checkout.
 for(const name of Object.keys(paths))assert.equal((await read(`${OUT}/icons/${name}.svg`)).replace(/\r\n/g,'\n'),svg(paths[name]),name);
 assert.ok((await stat(`${OUT}/material-icons.webp`)).size>10000);
 const fonts=await readdir(`${OUT}/fonts`);
 for(const f of FONTS)assert.ok(fonts.includes(f),f);
 assert.ok(FONTS.some(f=>f.startsWith('OFL-')),'licence texts ship with the fonts');
});

test('the HUD uses the approved 0.22 theme colours',async()=>{
 const css=await read('public/ui-theme.css'),hud=await read('godot/scripts/Hud.cs');
 const token=name=>css.match(new RegExp(`--ih-${name}:(#[0-9a-f]{6})`))[1];
 const pairs={Ink:'ink',Muted:'muted',Dim:'dim',Plate:'plate',PlateHi:'plate-hi',PlateLo:'plate-lo',Well:'well',Edge:'edge',Brass:'brass',BrassHi:'brass-hi',Signal:'signal',Sea:'sea',Danger:'danger',Power:'power'};
 for(const [field,name] of Object.entries(pairs))assert.match(hud,new RegExp(`${field} = new\\("${token(name)}"\\)`),field);
 for(const font of ['BigShouldersDisplay','IBMPlexSansCondensed','IBMPlexMono'])assert.match(hud,new RegExp(font));
});

test('the HUD has the approved 0.22 layout and reads only the colony view',async()=>{
 const hud=await read('godot/scripts/Hud.cs');
 for(const part of ['BuildTopBar','BuildWarning','BuildSwarms','BuildInspector','BuildMap','BuildLightTools','BuildToolbar','UpdateBadges'])assert.match(hud,new RegExp(`void ${part}\\(`),part);
 // The inspector's old "SELECTED BUILDING" header was replaced by the redesign's medallion and name (owner, 28 Nov 2026).
 for(const label of ['POWER · GEN / LOAD','STORAGE · FULLEST ITEM','SWARMS','Call swarm','Aim light (L)','Quit to desktop'])assert.ok(hud.includes(label),label);
 assert.match(hud,/levels = Camera\.Zoom < BadgeLevelZoom/,'level numbers at play zoom, as in 0.22');assert.match(hud,/BadgeLevelZoom = 45/);
 assert.doesNotMatch(hud,/HarbourSlice|SliceColony/,'the HUD does not reach into the scene');
 const view=await read('godot/scripts/ColonyView.cs');
 for(const tab of ['"N", "Industry"','"J", "Fabrication"','"Z", "Production"','"X", "Defense"','"C", "Power"','"V", "Logistics"'])assert.ok(view.includes(tab),tab);
});

test('building inspector redesign (owner, 28 Nov 2026: buttons, costs and text were tedious to read)',async()=>{
 const hud=await read('godot/scripts/Hud.cs');
 const fill=hud.slice(hud.indexOf('void FillInspector('),hud.indexOf('void BuildMap('));
 // Identity first: medallion, name, level chip, state pill.
 assert.match(fill,/Pill\(\$"Level \{b\.Level\} \/ \{b\.MaxLevel\}"/);assert.match(fill,/Describe\(b\.Condition\)/);
 // The recipe as item stacks with held counts and a live cycle bar; the rate per minute.
 assert.match(fill,/Stack\(b\.Inputs\[i\]\.Item, b\.Inputs\[i\]\.Count, b\.Inputs\[i\]\.Held\)/);assert.match(fill,/b\.PerMinute/);assert.match(fill,/cycleMeter = Meter/);
 // Costs as rows: icon, name, amount needed, and either what you have or how many more you need, in red when short.
 assert.match(fill,/ItemNames\.GetValueOrDefault\(item, item\)/);assert.match(fill,/need \{need - have\} more/);assert.match(fill,/of \{have\}/);assert.match(fill,/short_ \? Danger/);
 // One primary button that says why it is unavailable; secondary actions name their keys; Dismantle is marked as dangerous.
 assert.match(fill,/Disabled = !affordable/);assert.match(fill,/NOT ENOUGH MATERIALS/);
 // Move comes with a later step; the buttons act through OnAction (ColonySim commands).
 for(const [label,key] of [['Rotate','R'],['Dismantle','Q']])assert.match(fill,new RegExp(`ActionButton\\("${label}", "${key}"`));
 assert.match(fill,/buy\.Pressed \+= \(\) => OnAction\?\.Invoke\("upgrade"\)/);
 assert.match(fill,/ActionButton\("Dismantle", "Q", true\)/);
 assert.doesNotMatch(fill,/L\([^)]*mono[^)]*\)/,'prose and numbers use the proportional face; mono is only for key caps');
 // The cycle bar updates without rebuilding the panel every frame.
 assert.match(hud,/cycleMeter\.Value = sel\.Cycle/);
 // English text everywhere: decimal points whatever the player's locale.
 const slice=await read('godot/scripts/HarbourSlice.cs');
 for(const src of [hud,slice])assert.match(src,/CultureInfo\.CurrentCulture = System\.Globalization\.CultureInfo\.InvariantCulture/);
});

test('performance: chunked scatter, far-zoom simplification and a GPU benchmark (owner: ≥ 60 fps at 1080p on an RTX 5070)',async()=>{
 const slice=await read('godot/scripts/HarbourSlice.cs'),hud=await read('godot/scripts/Hud.cs');
 assert.match(slice,/const float CellSize = 32f, FarZoom = 30f;/,'scatter is split into 32-tile cells so Godot can cull them');
 assert.match(slice,/var cells = new Dictionary<\(int, int\), List<Transform3D>>\(\)/);
 assert.match(slice,/Mesh far = tree && cardsMesh \? ThinCards\(mi\.Mesh, 2\) : null;/,'only needle-card meshes are thinned');
 assert.match(slice,/hiddenFar = tree && !cardsMesh && meshName\.Contains\("LOD0_"\)/,'branch scans under the crown are off at far zoom');
 assert.match(slice,/Scatter\("nature-fir_sapling", saplings, detail: true\)/,'undergrowth is off at far zoom');
 assert.match(slice,/camera\.Zoom > FarZoom \* \.9f : camera\.Zoom > FarZoom/,'hysteresis at the threshold');
 for(const flag of ['--benchmark','--bench-zoom=','--perf-off='])assert.ok(slice.includes(flag),flag);
 assert.match(slice,/DisplayServer\.VSyncMode\.Disabled/,'the benchmark measures the GPU, not the monitor refresh');
 assert.match(hud,/resourceLabels\[i\]/,'the top bar updates labels in place instead of rebuilding');
});

test('screenshots go through the player camera with the HUD on',async()=>{
 const slice=await read('godot/scripts/HarbourSlice.cs');
 assert.match(slice,/camera = new GameCamera/);
 assert.match(slice,/hud = new Hud \{ View = colony, Camera = camera/);
 const capture=slice.slice(slice.indexOf('async System.Threading.Tasks.Task Capture'));
 assert.match(capture,/camera\.Snap\(/,'shots use the game camera');
 assert.doesNotMatch(capture,/LookAt|Frame\(/,'no staged free camera');
 assert.doesNotMatch(slice,/DofBlurFarEnabled = true/);
});

test('Phase 0: the minimap is live and the swarm can be found and seen',async()=>{
 const read2=async p=>(await readFile(p,'utf8')).replace(/\r\n/g,'\n');
 const map=await read2('godot/scripts/MinimapOverlay.cs'),hud=await read2('godot/scripts/Hud.cs'),view=await read2('godot/scripts/SimView.cs'),cv=await read2('godot/scripts/ColonyView.cs');
 assert.match(map,/public partial class MinimapOverlay : Control/,'the overlay lives in a file named after its class, so Godot binds its script');
 for(const s of ['View.Buildings','View.Hostiles','View.LandingX','Camera.GroundAt'])assert.ok(map.includes(s),`the minimap draws ${s}`);
 assert.match(map,/Camera\.Snap\(/,'a click on the map moves the camera');
 assert.match(hud,/mapRect\.AddChild\(new MinimapOverlay/,'the overlay sits on the map texture');
 assert.match(cv,/public List<\(float X, float Z\)> Hostiles/);assert.match(view,/MapMath\.Landing\(/);
 assert.match(hud,/OnAction\?\.Invoke\("findSwarm"\)/,'the swarm banner is clickable');assert.match(view,/case "findSwarm":/);
 assert.match(view,/NoDepthTest = true[^\n]*\n[^\n]*AlbedoColor = Hud\.Danger/,'hostile markers show through trees and walls, in the danger colour');
 assert.match(view,/DrawHostileMarkers\(\);/);
});

test('Phase 0: the game makes sound, synthesised in C# with a volume setting',async()=>{
 const read2=async p=>(await readFile(p,'utf8')).replace(/\r\n/g,'\n');
 const synth=await read2('godot/scripts/SoundSynth.cs'),snd=await read2('godot/scripts/Sound.cs'),view=await read2('godot/scripts/SimView.cs'),combat=await read2('godot/scripts/CombatView.cs'),hud=await read2('godot/scripts/Hud.cs'),title=await read2('godot/scripts/HudTitle.cs');
 assert.doesNotMatch(synth,/using Godot;/,'the synthesis is pure C#, tested headless');
 assert.doesNotMatch(snd,/GD\.Load|res:\/\/.*\.(wav|ogg|mp3)/,'no downloaded or loaded sound files');
 assert.match(snd,/new AudioStreamWav/);assert.match(snd,/Bus = "Effects"/);
 assert.match(combat,/CombatSounds\(sim\.Events\);/,'combat events are heard before they are cleared');
 for(const s of ['Sfx("build")','Sfx("refuse")','Sfx("belt")','Sfx("upgrade")','Sfx("goal")'])assert.ok(view.includes(s),`${s} is played`);
 assert.match(view,/cfg\.SetValue\("audio", "effects", colony\.SoundVolume\)/,'the volume is remembered');
 const settings=await read2('godot/scripts/HudSettings.cs');assert.match(settings,/SettingButton\("sound", a\)/,'the volume is on the Audio page');assert.match(title,/titleMain\.Visible = main && !View\.SettingsOpen/,'the title shows the same settings pages');
});

test('Phase 0: build cards for unseen materials are locked and say what to make',async()=>{
 const read2=async p=>(await readFile(p,'utf8')).replace(/\r\n/g,'\n');
 const hud=await read2('godot/scripts/Hud.cs'),slice=await read2('godot/scripts/HarbourSlice.cs'),view=await read2('godot/scripts/SimView.cs');
 assert.match(hud,/View\.Locked\.TryGetValue\(card\.Type, out var why\)/);assert.match(hud,/"NEEDS " \+ why\.Split/);assert.match(hud,/"RESEARCH " \+ ColonySim\.TechFor/);
 assert.match(hud,/View\.LockKey/,'the bar is rebuilt when a card unlocks');
 assert.match(slice,/sim\?\.Locked\(kind\) is string locked\) \{ Say\(locked\); Sfx\("refuse"\); return; \}/,'a locked card or hotkey explains instead of arming a tool');
 assert.match(view,/colony\.Locked\[card\.Type\] = why/);
});
