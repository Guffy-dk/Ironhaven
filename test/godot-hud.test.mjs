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
 for(const label of ['POWER · GEN / LOAD','STORAGE · ALL ITEMS','SELECTED BUILDING','SWARMS','Call swarm','Aim light (L)','DETAILS & SETTINGS'])assert.ok(hud.includes(label),label);
 assert.match(hud,/Camera\.Zoom < 45/,'level badges at play zoom, as in 0.22');
 assert.doesNotMatch(hud,/HarbourSlice|SliceColony/,'the HUD does not reach into the scene');
 const view=await read('godot/scripts/ColonyView.cs');
 for(const tab of ['"N", "Industry"','"J", "Fabrication"','"Z", "Production"','"X", "Defense"','"C", "Power"','"V", "Logistics"'])assert.ok(view.includes(tab),tab);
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
