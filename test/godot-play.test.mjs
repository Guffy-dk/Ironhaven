// Godot game, step 1 of "playable in Windows" (owner, 29 Nov 2026): the factory loop runs on the new C# simulation.
// Source checks only (no browser); the simulation itself is tested headless in godot/tests/SimChecks.cs.
import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFile,stat} from 'node:fs/promises';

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
 assert.match(slice,/TryBuild\(tool, spot\.Item1, spot\.Item2\)/,'a click builds the active card where the ghost shows it (snapped)');
 assert.match(slice,/BuildBeltRoute\(from, \(Deposits\.Tile\(colony\.HoverX\)/,'belts are dragged into routes');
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
 assert.match(await read('godot/export_presets.cfg'),/include_filter="assets\/models\/materials\.json, preview-version\.json, build-id\.json"/,'the library ships with the export'); assert.match(await read('godot/export_presets.cfg'),/exclude_filter="tests\/\*, export\/\*, assets\/models\/nature-coast_land_rocks_02\*/,'unused scans stay out of the download');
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
 assert.match(view,/Model\(\$"creature-\{CreatureModel\(h\.Species\)\}"/,'hostiles are drawn from the simulation');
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
 assert.match(checks,/foreach \(var kind in ColonySim\.Kinds\.Keys\) if \(kind != "beacon"\) check\(tp\.Maxed\.Contains\(kind\)/,'every type but the Great Beacon (raised in the campaign) must reach max');
 assert.match(view,/new Playthrough\(sim\) \{ MaxGoal = maxGoal, Survive = !maxGoal \}/,'--autoplay-goal=max pursues the same goal');
 assert.match(play,/public static readonly Line\[\] Expansion =/,'extra production lines before the climb');assert.match(play,/int cap = MaxGoal \? Stockpile : Math\.Min\(600, Math\.Max\(100, Sim\.Capacity \/ 5\)\);/,'overstocked machines are paused');
 assert.match(checks,/top\.Time < 120 \* 60/,'every type at max within two hours of play');
});
test('the scripted player plays the campaign to win: defence on each swarm\'s approach and the production behind it (owner, 29 Nov 2026)',async()=>{
 const play=await read('godot/scripts/Playthrough.cs'),checks=await read('godot/tests/SimChecks.cs');
 assert.match(play,/public bool Survive;/);assert.match(play,/public \(int x, int z, float r\) Front\(int side\)/,'fortifies where the next swarm meets the colony');
 assert.match(play,/float need = SwarmHitPoints\(wave\) \/ 28f;/,'firepower grows with the swarm');
 assert.match(play,/new\("timber line", TimberParts, "trees"\)/,'sawmills at groves: wood was the bottleneck');assert.match(play,/new\("gear line", Shop\("assembler"\), null\)/,'gears are the guns\' ammunition');
 assert.match(checks,/check\(win\.Won, /,'the headless campaign must be won');
});
test('combat reads on screen: rigged animated hostiles, damage numbers, health bars, deaths (owner, 29 Nov 2026)',async()=>{
 const sim=await read('godot/scripts/ColonySim.cs'),combat=await read('godot/scripts/CombatView.cs'),view=await read('godot/scripts/SimView.cs'),build=await read('scripts/blender/build_summer_harbour.py');
 for(const k of ['HostileHit','BuildingHit','HostileDied','BuildingFell'])assert.match(sim,new RegExp(`Emit\\(Combat\\.${k}`),k);
 assert.match(view,/sim\.Advance\(\); simClock -= ColonySim\.Step; TakeCombatEvents\(\);/,'events are taken after every step');
 assert.match(combat,/new Label3D/);assert.match(combat,/res:\/\/shaders\/healthbar\.gdshader/);assert.match(combat,/rig\.Play\("death"/);
 assert.match(view,/flinch \? "hit" : "walk"/,'a hit hostile flinches');
 // Every species is exported with its skeleton and four actions; the bare bodies (no legs, no animation) are gone.
 for(const [script,kind] of [['rig_shore_runner.py','runner'],['rig_shore_runner.py','guard'],['rig_assembled_hostile.py','drowned'],['rig_assembled_hostile.py','walker']])assert.ok(build.includes(`('${script}', '${kind}')`),kind);
 assert.doesNotMatch(build,/drowned\.body\.horror-monster/);
 const rig=await read('scripts/blender/rig_assembled_hostile.py');for(const a of ['walk','attack','hit','death'])assert.match(rig,new RegExp(`action\\('${a}'\\)`),a);
});
test('sharp, not blurry (owner, 30 Nov 2026): no FXAA, 16x anisotropy, mipmapped textures, lighter haze',async()=>{
 const proj=await read('godot/project.godot'),build=await read('scripts/build-godot-preview.sh'),slice=await read('godot/scripts/HarbourSlice.cs');
 assert.match(proj,/screen_space_aa=0/);assert.match(proj,/anisotropic_filtering_level=4/);assert.match(proj,/mesh_lod\/lod_change\/threshold_pixels=0\.25/);
 assert.match(build,/node scripts\/texture-imports\.mjs godot\/assets\/textures/,'the build writes the texture import settings');
 const {importFile}=await import('../scripts/texture-imports.mjs');
 assert.match(importFile('a/normal.jpg'),/compress\/normal_map=1/);assert.match(importFile('a/color.jpg'),/mipmaps\/generate=true/);assert.match(importFile('a/color.jpg'),/compress\/mode=2/);
 assert.match(slice,/VolumetricFogDensity = dusk \? 0\.008f : 0\.0015f/);
});
test('turret detail pass follows the owner-approved ChatGPT guide without changing the models (owner, 30 Nov 2026)',async()=>{
 const build=await read('scripts/blender/build_summer_harbour.py'),csv=await read('docs/design/models/turrets-detailed/turrets-detail-list.csv');
 assert.equal(csv.trim().split('\n').length-1,135,'the guide lists 135 details over 12 models');
 assert.match(build,/turret_details\(kind, era, m\)\n    export\(f'\{kind\}-\{level\}'\)/,'every turret level gets the detail pass');
 for(const f of ['sentry_details','gun_details','mortar_details','pulse_details','ring_wear','hollow_tube'])assert.match(build,new RegExp(`def ${f}\\(`),f);
 assert.match(build,/box\('yoke-arm'/,'the pulse dish is mounted (the guide\'s only structural fix)');
 for(const hex of ['#5E6A3C','#8C908E','#2A2622','#3A3128','#4E7A68'])assert.ok(build.includes(hex),`guide colour ${hex}`);
 for(const k of ['turret','gunTurret','mortar','pulseTurret'])for(const l of [1,5,9]){await stat(`docs/design/models/turrets-detailed/${k}-${l}.png`);await stat(`docs/design/models/turrets-blender/${k}-${l}.png`);}
});
test('belt bridges: overground look, underground rules (owner, 30 Nov 2026: large builds were too hard)',async()=>{
 const sim=await read('godot/scripts/ColonySim.cs'),view=await read('godot/scripts/Bridges.cs'),simView=await read('godot/scripts/SimView.cs'),cards=await read('godot/scripts/ColonyView.cs'),checks=await read('godot/tests/SimChecks.cs');
 assert.match(sim,/\["bridge"\] = new\("bridge", "Belt bridge", "bridge", Role\.Belt/);assert.match(sim,/void LinkBridges\(\)/);
 assert.match(sim,/var ahead = b\.Link != 0 \? Find\(b\.Link\) : At\(b\.X \+ dx, b\.Z \+ dz\);/,'a paired bridge hands cargo to its off-ramp, over the tiles between');
 assert.match(sim,/public static int BridgeReach\(Building b\) => 4 \+ \(b\.Level - 1\) \/ 4;/);
 assert.match(cards,/K\("belt"\), K\("bridge"\)/,'on the Logistics bar');assert.match(view,/DeckHeight = 1\.25f/);assert.match(simView,/BridgeLift\(b, c\)/,'cargo rides the ramps and deck');
 for(const t of ['an item crosses the bridge over a wall and a belt','the belt underneath keeps its own cargo','upgrading lengthens the reach','bridge pairs come back after save and load'])assert.ok(checks.includes(t),t);
 await stat('godot/ui/icons/bridge.svg');
});
test('the patcher offers only the Godot game and reads its releases as Godot releases (owner, 1 Dec 2026)',async()=>{
 const p=await read('desktop/patcher/Program.cs'),linux=await read('desktop/patcher/linux/LinuxPatcher.cs'),u=await read('desktop/patcher/Updates.cs');
 // "old should be hidden and only new godot": no channel switch, the preview channel from the start.
 assert.match(p,/updates = new GameUpdates\(Path\.Combine\(installBase, ReleaseChannel\.Preview\.Folder\), http, ReleaseChannel\.Preview\);/);
 assert.doesNotMatch(p,/channelSwitch/,'no way back to the old game in the patcher');
 // Both patchers parse the release with their channel's tag prefix (they used the game's and rejected preview-v tags).
 assert.match(u,/internal async Task<GameRelease> Latest\(\) \{ return GameRelease\.FromJson\(await LatestReleaseJson\(\)\.ConfigureAwait\(false\), channel\); \}/);
 for(const src of [p,linux]){assert.match(src,/release = await updates\.Latest\(\);/);assert.doesNotMatch(src,/GameRelease\.FromJson\(await updates\.LatestReleaseJson\(\)\)/);}
});test('a real start: title screen, difficulty, a new colony from nothing, end screens (owner, 1 Dec 2026)',async()=>{
 const sim=await read('godot/scripts/ColonySim.cs'),view=await read('godot/scripts/SimView.cs'),title=await read('godot/scripts/HudTitle.cs'),cv=await read('godot/scripts/ColonyView.cs'),play=await read('godot/scripts/Playthrough.cs'),checks=await read('godot/tests/SimChecks.cs');
 for(const [d,name] of [['Easy','Relaxed'],['Normal','Standard'],['Hard','Veteran']])assert.match(sim,new RegExp(`\\[Difficulty\\.${d}\\] = new\\("${name}"`),name);
 assert.match(sim,/public void StartNew\(Difficulty level, bool endless = false\)/);assert.match(sim,/Build\("lighthouse", 0, 0, 0, 1, free: true\);/);
 assert.match(sim,/int count = Math\.Max\(1, \(int\)MathF\.Round\(SwarmSize\(lv\) \* Rule\.Count \* countBy\)\);/,'difficulty scales the swarms');
 // A player launch shows the title over a fresh colony; the hero-test colony is only for review captures.
 assert.match(view,/else \{ sim\.StartNew\(ColonySim\.Difficulty\.Normal\); colony\.TitleOpen = true;/);
 assert.match(view,/bool hero = Array\.Exists\(args, a => a\.StartsWith\("--capture"\) \|\| a\.StartsWith\("--benchmark"\) \|\| a == "--showcase"\);/);
 for(const a of ['continue','newGame','settings','quit','titleBack'])assert.ok(title.includes(`"${a}"`),a);
 assert.match(title,/var action = "start:" \+ level;/,'one start button per difficulty');
 for(const a of ['restart','mainMenu','quit'])assert.ok(title.includes(`"${a}"`),'end screen: '+a);
 assert.match(cv,/public bool Blocking => MenuOpen \|\| HelpOpen \|\| TitleOpen;/,'the clock stops behind the title');
 assert.match(play,/public static List<Step> Opening\(\)/,'the scripted player opens from nothing');
 assert.match(checks,/check\(win\.Won, \$"\{level\}: the scripted player wins a new game/,'Easy and Normal are won from a new game in the tests');
});
test('first steps lead a new player through the opening (Steam checklist 1)',async()=>{
 const o=await read('godot/scripts/Objectives.cs'),view=await read('godot/scripts/SimView.cs'),checks=await read('godot/tests/SimChecks.cs');
 for(const g of ['Cut wood','Mine iron ore','Feed the ore to a smelter','Bring plates home','Make gears','Arm the approach','Hold the first swarm','Light the Great Beacon'])assert.ok(o.includes(`new("${g}"`),g);
 assert.match(view,/colony\.ShowGoals = !hero && !tooling;/,'shown in games a player starts');
 assert.match(checks,/every first-steps goal is met in a won game/);
});
test('several buildings at once: box drag, Shift-click, group actions (owner, 1 Dec 2026)',async()=>{
 const sel=await read('godot/scripts/Selection.cs'),slice=await read('godot/scripts/HarbourSlice.cs'),hud=await read('godot/scripts/HudGroup.cs'),view=await read('godot/scripts/SimView.cs');
 assert.match(slice,/if \(from\.DistanceTo\(mb\.Position\) > 10\) BoxSelect\(from, mb\.Position, mb\.ShiftPressed\);/);
 assert.match(sel,/void ClickSelect\(Vector2 screen, bool add\)/);assert.match(sel,/bool GroupAct\(string action\)/);
 for(const a of ['upgrade','pause','repair','dismantle','clearGroup'])assert.ok(hud.includes(`"${a}"`),a);
 assert.match(view,/if \(GroupAct\(action\)\) return;/,'U, P and Q act on the whole group');
});
test('barricades join into one wall in any direction (owner, 29 Nov 2026: "walls look hideous")',async()=>{
 const walls=await read('godot/scripts/Walls.cs'),view=await read('godot/scripts/SimView.cs');
 assert.match(walls,/foreach \(var \(dx, dz\) in WallDiagonal\)/,'diagonal neighbours join too');assert.match(walls,/!IsWall\(b\.X \+ dx, b\.Z\) && !IsWall\(b\.X, b\.Z \+ dz\)/,'unless a straight neighbour closes the corner');
 assert.match(view,/Role\.Wall\) \{ simNodes\[b\.Id\] = WallNode\(b\); RejoinWalls\(b\.X, b\.Z\); return; \}/);
 assert.match(view,/if \(b\.Kind\.Role == ColonySim\.Role\.Wall\) RejoinWalls\(b\.X, b\.Z\);/,'neighbours rejoin when one is removed');
});
test('every menu and HUD button works (owner, 29 Nov 2026), checked by --uitest through the real GUI',async()=>{
 const settings=await read('godot/scripts/HudSettings.cs');for(const a of ['fullscreen','vsync','quality','uiScale','fps','sound','music','ambience','panSpeed','zoomSpeed','edgePan','autosave','tutorialToggle','pauseUnfocused'])assert.match(settings,new RegExp('SettingButton\\("'+a+'"'),'settings: '+a);
 for(const p of ['Display','Audio','Controls','Gameplay'])assert.ok(settings.includes('"'+p+'"'),'settings page '+p);
 const hud=await read('godot/scripts/Hud.cs'),view=await read('godot/scripts/SimView.cs'),slice=await read('godot/scripts/HarbourSlice.cs'),sim=await read('godot/scripts/ColonySim.cs');
 for(const a of ['resume','save','load','restart','settings','help','quit'])assert.match(hud,new RegExp(`MenuButton\\("[^"]*", "${a}"`),`menu: ${a}`);
 for(const a of ['autoLight','aimLight','help','menu','callSwarm','pauseGame','speed'])assert.match(hud,new RegExp(`OnAction\\?\\.Invoke\\("${a}"\\)`),`HUD: ${a}`);
 assert.doesNotMatch(hud,/Btn\("♪"/,'no dead sound button');assert.doesNotMatch(hud,/COLONY DETAILS|Details & settings|"–   ×"/,'no dead labels dressed as buttons');
 assert.match(hud,/static void Centre\(Control c\)/,'menus are centred by explicit anchors (the preset left them half off screen)');
 assert.match(view,/case "save": WriteSlot\(slots\.NewManualName\(DateTime\.Now\)/);assert.match(view,/case "load":[\s\S]*ReloadCurrentScene/);assert.match(view,/cfg\.Save\(SettingsPath\)/,'settings are remembered');
 assert.match(sim,/public string Save\(\)/);assert.match(sim,/public void Load\(string json\)/);assert.match(sim,/public void AimBeam\(float x, float z\)/);
 assert.match(slice,/Key\.F1/);assert.match(slice,/cmd\.Keycode == Key\.L/);assert.match(view,/async System\.Threading\.Tasks\.Task UiTestSteps\(\)/,'--uitest clicks every button');
});test('hand test 2 Dec 2026: pause key, port arrows, tab keys, sawmill trees, roof clicks',async()=>{
 const slice=await read('godot/scripts/HarbourSlice.cs'),ports=await read('godot/scripts/Ports.cs'),hud=await read('godot/scripts/Hud.cs'),sel=await read('godot/scripts/Selection.cs'),view=await read('godot/scripts/SimView.cs');
 assert.match(slice,/public override void _Input\(InputEvent e\)[\s\S]*Key\.Space[\s\S]*Act\("pauseGame"\); GetViewport\(\)\.SetInputAsHandled\(\)/,'Space pauses before a focused HUD button can take it');
 assert.match(slice,/Key\.Key0\) && !colony\.Blocking/,'number keys do nothing while a menu is open');
 assert.match(slice,/Key\.Z => "production", Key\.J => "fabrication", Key\.X => "defense", Key\.C => "power", _ => "logistics"/,'Z X C V open the tabs their labels name');
 assert.match(slice,/if \(kind != null\) UpdatePlacement\(colony\.HoverX, colony\.HoverZ\);/,'a hotkey shows the ghost at once');
 assert.match(ports,/PlacePort\(NextPort\(true\), x, z, k\.Size, dir, dir\);/,'an amber arrow marks the outlet');assert.match(ports,/PlacePort\(NextPort\(false\), x, z, k\.Size, inDir, \(inDir \+ 2\) % 4\)/,'a blue arrow marks a machine\'s input');assert.match(ports,/colony\.ActiveTool is "belt" or "bridge"/,'a conveyor in hand shows every machine\'s ports');assert.match(ports,/NoDepthTest = true/,'ports draw over props');
 assert.match(view,/UpdatePorts\(\);/);
 assert.match(slice,/Trees in reach: \{n\}/,'the sawmill preview counts its trees');assert.match(view,/IsSawmill\(k\) \? MathF\.Sqrt\(b\.Trees \/ 6f\)/,'the inspector rate follows the trees');
 assert.match(hud,/placeTip\.CustomMinimumSize = new Vector2\(wide \+ 28, 0\)/,'the placement box is as wide as its longest line');
 assert.match(sel,/var hit = PickAt\(screen\);/,'a click on a roof selects the building');assert.match(sel,/RayBox\(from, dir, lo, hi\)/,'the pick ray meets each model box, one-tile turrets and lamps too');assert.match(await read('godot/scripts/GameCamera.cs'),/public Vector3\? TerrainAt\(Vector2 screen\)/,'clicks and hover meet the real terrain, not a flat plane');assert.match(slice,/camera\.TerrainAt\(motion\.Position\) is Vector3 g\) Hover/);
 assert.match(hud,/recipe\.AutowrapMode = TextServer\.AutowrapMode\.WordSmart/,'long inspector lines wrap inside the panel');
});
test('tutorial for new players, skippable (owner, 2 Dec 2026)',async()=>{
 const tut=await read('godot/scripts/Tutorial.cs'),title=await read('godot/scripts/HudTitle.cs'),view=await read('godot/scripts/SimView.cs'),hud=await read('godot/scripts/Hud.cs'),obj=await read('godot/scripts/Objectives.cs');
 assert.match(title,/"tutorialToggle"/,'the difficulty screen turns the tutorial on or off');assert.match(view,/cfg\.SetValue\("game", "tutorial", colony\.TutorialPick\)/,'the choice is remembered');
 assert.match(view,/colony\.Tutorial = pendingTutorial == true/,'a new game starts the tutorial when chosen');
 assert.match(tut,/case "coachSkip":[\s\S]*colony\.Tutorial = false/,'Skip tutorial ends it at any step');
 assert.match(tut,/These cards show only what works differently here/,'the welcome card is short and points at the panel for common steps');
 assert.match(tut,/sim\.SawmillSpot\(0, 0\)/,'the camera goes to a marked grove');assert.match(tut,/!step\.Coach\)\s*\{[\s\S]*?if \(colony\.CoachOpen\) gamePaused = false;\s*colony\.CoachOpen = false;/,'common steps get no card and no pause, and a self-closing card resumes the game');
 assert.match(hud,/coach \? Sea/,'the build card for the step is highlighted');assert.match(obj,/A sawmill \(Z → 6\) cuts the trees/);
 assert.match(view,/colony\.TitleStep = "loading"/,'starting a game says it is loading');
 // Hand test round 3 (2 Dec 2026): steps 4-6 are marked too, and storage-fed machines work end to end.
 const ports=await read('godot/scripts/Ports.cs'),sim=await read('godot/scripts/ColonySim.cs'),slice=await read('godot/scripts/HarbourSlice.cs');
 assert.match(tut,/sim\.StorageSpot\("assembler"\)/,'the gears step marks a spot with the assembler\'s back on the lighthouse');
 assert.match(tut,/sim\.GunSpot\(\)/,'the guns step marks a spot toward the landing');
 assert.match(ports,/ShowStorageInlets\(b\)/,'with a conveyor in hand, storage shows where a belt can enter');
 assert.match(sim,/puts its product back into storage/,'a storage-fed machine with a free outlet stores its product');
 assert.match(slice,/Back on storage: takes its input from storage and stores what it makes/,'the placement tip says when a machine reaches storage');
 assert.match(hud,/\{View\.SwarmSide\.ToUpperInvariant\(\)\}/,'the swarm panel always names the landing side');
 assert.match(tut,/No closing card: the tutorial simply ends/,'no closing card');
});

test('Phase A2: belt routes are previewed, L-shaped and built all or nothing',async()=>{
 const tools=await read('godot/scripts/BuildTools.cs'),ports=await read('godot/scripts/Ports.cs'),slice=await read('godot/scripts/HarbourSlice.cs'),view=await read('godot/scripts/SimView.cs');
 assert.match(tools,/public static List<Step> Route\(/,'an L-shaped route');assert.match(tools,/static bool Takes\(/,'a route ends where it joins what takes items');
 assert.match(tools,/foreach \(var t in plan\.Tiles\) if \(s\.Blocker\(plan\.Kind, t\.X, t\.Z\) is string why\) return why;/,'checked whole before any tile is built');
 assert.match(ports,/BuildTools\.PlanBelt\(sim, from,/,'the drag shows the route it would build');assert.match(tools,/R puts the other leg first/);
 assert.match(slice,/cmd\.Keycode == Key\.R && beltFrom != null\) beltZFirst = !beltZFirst/,'R mid-drag flips the corner');
 assert.match(view,/BuildTools\.BuildBelt\(sim, plan\)/,'release builds the planned route');
});

test('Phase A5/A6: group upgrade is one transaction; Ctrl+Z undoes the last build',async()=>{
 const tools=await read('godot/scripts/BuildTools.cs'),sel=await read('godot/scripts/Selection.cs'),slice=await read('godot/scripts/HarbourSlice.cs'),view=await read('godot/scripts/SimView.cs');
 assert.match(sel,/BuildTools\.UpgradeGroup\(sim, members, out int done\)/,'the group panel upgrades all or none');assert.match(tools,/to upgrade all \{count\}/,'and names the shortfall');
 assert.match(slice,/cmd\.Keycode == Key\.Z && cmd\.CtrlPressed\) Act\("undo"\)/,'Ctrl+Z undoes');assert.match(view,/undo\.Record\(BuildTools\.Ids\(sim, plan\)\)/,'a belt route is one undo step');
 assert.match(tools,/s\.Demolish\(id, undo: true\)/,'undo refunds in full');
});

test('Phase A7: placement overlays for turrets, sawmills, lamps and bridges',async()=>{
 const tools=await read('godot/scripts/BuildTools.cs'),over=await read('godot/scripts/Overlays.cs'),ports=await read('godot/scripts/Ports.cs');
 assert.match(tools,/public static Reach ReachOf\(/);assert.match(tools,/on lit hostiles/,'turrets show the lit range');assert.match(tools,/Pairs with the bridge/,'bridges show their partner');
 assert.match(over,/BuildTools\.ReachOf\(sim, tool, x, z, placeDir\)/,'rings follow the ghost');assert.match(over,/sel\.Level\)/,'and the selected building at its level');
 assert.match(ports,/UpdateOverlays\(\)/,'drawn every frame');
});

test('Phase A8: barricades are dragged in rows like belts',async()=>{
 const tools=await read('godot/scripts/BuildTools.cs'),slice=await read('godot/scripts/HarbourSlice.cs'),ports=await read('godot/scripts/Ports.cs');
 assert.match(tools,/public static BeltPlan PlanWall\(/);assert.match(tools,/for \{tiles\.Count\} barricades/,'the row names its shortfall');
 assert.match(slice,/tool is "belt" or "wall"/,'the barricade card drags');assert.match(ports,/BuildTools\.PlanWall\(sim, from, to, beltZFirst\)/,'and previews the row');
});

test('Phase A3: copy and paste blueprints',async()=>{
 const tools=await read('godot/scripts/BuildTools.cs'),slice=await read('godot/scripts/HarbourSlice.cs'),view=await read('godot/scripts/SimView.cs'),ports=await read('godot/scripts/Ports.cs');
 assert.match(tools,/public static List<Piece> Copy\(/);assert.match(tools,/public static List<Piece> Turn\(/);assert.match(tools,/cannot stand here/);
 assert.match(slice,/Key\.C && cmd\.CtrlPressed\) Act\("copy"\)/);assert.match(slice,/Key\.V && cmd\.CtrlPressed\) Act\("paste"\)/);
 assert.match(view,/undo\.Record\(placed\)/,'a paste is one undo step');assert.match(ports,/BuildTools\.PlanPaste\(sim, pasting, ax, az\)/,'the blueprint previews where it would stand');
});

test('Phase A4: move a group, pack what cannot stand',async()=>{
 const sim=await read('godot/scripts/ColonySim.cs'),tools=await read('godot/scripts/BuildTools.cs'),slice=await read('godot/scripts/HarbourSlice.cs'),view=await read('godot/scripts/SimView.cs'),ports=await read('godot/scripts/Ports.cs'),hud=await read('godot/scripts/Hud.cs'),checks=await read('godot/tests/SimChecks.cs');
 assert.match(sim,/public string Move\(List<\(Building B, int X, int Z, int Dir\)> moves, bool pack, bool dryRun, List<Building> unfit\)/);
 assert.match(sim,/"The lighthouse cannot be moved"/);assert.match(sim,/is under attack: wait a moment/);
 assert.match(sim,/Packed = new\(Packed\)/,'the packed inventory is saved');assert.match(sim,/if \(undo && b\.Unpacked\) Packed\[b\.Kind\.Id\]/,'undo of an unpacked building is no free refund');
 assert.match(tools,/public static List<\(int Id, Piece P\)> Lift\(/);assert.match(slice,/cmd\.Keycode == Key\.M\) Act\("move"\)/);
 assert.match(slice,/put\.ShiftPressed \? "placeMovePack" : "placeMove"/,'Shift+click packs');assert.match(ports,/sim\.Move\(moves, false, true, unfit\)/,'the preview is a dry run of the move');
 assert.match(hud,/PACKED ×\{packed\} · FREE/,'build cards show the packed inventory');
 for(const t of ['a group moves one tile across its own old place, keeping id and level','Shift packs it instead','the packed inventory survives save and load','undoing an unpacked building packs it again, no refund','a building under attack cannot be moved'])assert.ok(checks.includes(t),t);
});
test('Phase A9: selection polish (live box count, no stale box under a build card)',async()=>{
 const sel=await read('godot/scripts/Selection.cs'),slice=await read('godot/scripts/HarbourSlice.cs'),group=await read('godot/scripts/HudGroup.cs');
 assert.match(sel,/List<int> InBox\(Vector2 a, Vector2 b\)/);assert.match(sel,/foreach \(var id in InBox\(a, b\)\)/,'the box and the count use one rule');
 assert.match(slice,/colony\.BoxCount = colony\.BoxActive \? InBox\(start, drag\.Position\)\.Count : 0;/);
 assert.match(slice,/boxStart = null; colony\.BoxActive = false; \}/,'a build card drops a half-drawn box');
 assert.match(group,/\$"\{View\.BoxCount\} buildings"/);assert.match(group,/\{View\.Group\.Count\} BUILDINGS SELECTED/);
 assert.ok((await read('godot/tests/SimChecks.cs')).includes('Phase A acceptance on {level}'),'the Phase A acceptance runs on every difficulty');
});
test('Phase B3/B4: save slots, autosave, checkpoints, confirmations, Continue endlessly',async()=>{
 const slots=await read('godot/scripts/SaveSlots.cs'),sim=await read('godot/scripts/ColonySim.cs'),view=await read('godot/scripts/SimView.cs'),page=await read('godot/scripts/HudSaves.cs'),hud=await read('godot/scripts/Hud.cs'),title=await read('godot/scripts/HudTitle.cs'),checks=await read('godot/tests/SimChecks.cs'),proj=await read('godot/tests/SliceTests.csproj');
 assert.match(slots,/KeepCheckpoints = 3/);assert.match(slots,/File\.Move\(temp, path, true\)/,'a slot is written beside and moved over, never half-written');
 assert.match(sim,/public const int SaveVersion = 4;/);assert.match(sim,/if \(d\.Version > SaveVersion\) throw/,'a newer save is refused');
 assert.match(sim,/public void ContinueEndless\(\)/);assert.match(sim,/if \(b\.Kind\.Role == Role\.Project && b\.Level >= b\.Kind\.MaxLevel && !Endless\) \{ Won = true; Victory = true; \}/);
 assert.match(view,/slots\.Adopt\(oldSave/,'the old single save becomes a slot');assert.match(view,/colony\.AutosaveMinutes \* 60/,'autosave every few minutes as set in Settings');assert.match(view,/if \(sim\.CheckpointWanted\)/);
 assert.match(view,/bool Confirmed\(string action\)/);assert.match(hud,/Quit\? Unsaved progress is lost/);
 assert.match(page,/"Replace it\?"/);assert.match(title,/\("Continue endlessly", "endless", true\)/);assert.match(title,/\(View\.RetryLabel, "retry", true\)/);
 assert.match(proj,/SaveSlots\.cs/);
 for(const t of ['checkpoints roll: the newest three are kept','a save from a newer version is marked and refused','the old single save becomes a slot','Continue endlessly resumes with the victory kept','endless mode and the victory survive save and load','a checkpoint is asked for shortly before the swarm','retry offers only the colony\'s own checkpoint'])assert.ok(checks.includes(t),t);
 assert.match(view,/slots\.LatestCheckpoint\(sim\.Colony\)/,'the retry stays in this colony');
});
test('Phase B9: build id in the corner and the log, crash files, tester notes',async()=>{
 const build=await read('scripts/build-godot-preview.sh'),presets=await read('godot/export_presets.cfg'),view=await read('godot/scripts/SimView.cs'),hud=await read('godot/scripts/Hud.cs'),doc=await read('docs/BETA_TESTERS.md');
 assert.match(build,/writeFileSync\('build-id\.json'/,'the build script writes the build id');assert.match(presets,/build-id\.json/,'and the export ships it');
 assert.match(view,/res:\/\/build-id\.json/);assert.match(view,/GD\.Print\(BuildInfo\)/);assert.match(await read('godot/project.godot'),/run\/flush_stdout_on_print=true/,'every print reaches the log file, even before a crash');assert.match(view,/crash-\{DateTime\.Now:yyyyMMdd-HHmmss\}\.txt/);
 assert.match(hud,/logs and crash files:/);assert.match(hud,/Ctrl\+C copies the selection/,'help names the new tools');
 for(const s of ['## Controls','## Saves','## Known issues','## Reporting a problem'])assert.ok(doc.includes(s),s);
});
test('Phase B6: diagnostics (why it stalls, production report, bottleneck markers, ammo banner)',async()=>{
 const sim=await read('godot/scripts/ColonySim.cs'),view=await read('godot/scripts/SimView.cs'),hud=await read('godot/scripts/Hud.cs'),diag=await read('godot/scripts/HudDiagnostics.cs'),slice=await read('godot/scripts/HarbourSlice.cs'),checks=await read('godot/tests/SimChecks.cs');
 assert.match(sim,/public string Diagnose\(Building b\)/);assert.match(view,/Why = sim\.Diagnose\(b\)/);assert.match(hud,/if \(b\.Why != null\)/,'the inspector shows why');
 assert.match(slice,/Key\.I && !cmd\.CtrlPressed\) Act\("report"\)/);assert.match(slice,/Key\.B && !cmd\.CtrlPressed\) Act\("markers"\)/);
 assert.match(diag,/PRODUCTION REPORT/);assert.match(view,/float perMinute = 1; colony\.ReportSeconds = seconds;/,'no scaling a few seconds up to a minute');assert.match(diag,/OnAction\?\.Invoke\("findTurret"\)/,'the ammo banner finds the turret');assert.match(view,/case "findTurret":/);
 for(const t of ['an unfed assembler names its input and how to feed it','a storage-fed machine explains the reserve','a full outlet says so','a gun turret with no gears in storage is out of ammunition','a power shortfall gives the numbers'])assert.ok(checks.includes(t),t);
});
test('Phase 0: harbour goals follow the first steps; the tutorial covers only the first steps',async()=>{
 const obj=await read('godot/scripts/Objectives.cs'),tut=await read('godot/scripts/Tutorial.cs'),goals=await read('godot/scripts/HudGoals.cs');
 for(const t of ['Raise storage','Upgrade a machine','Mine copper','Make circuits','Make steel','Light the approach','Hold ten swarms','Light the Great Beacon'])assert.ok(obj.includes(`new("${t}"`),`goal ${t}`);
 assert.match(obj,/public const int FirstSteps = 7;/);
 assert.match(tut,/!Objectives\.IsFirstStep\(goal\) \? TutorialEnd/,'the tutorial ends after the first swarm');
 assert.match(goals,/View\.GoalChapter/,'the panel names its chapter');
});
