// Research (owner-approved design, 2 Dec 2026: docs/plans/RESEARCH_AND_LONG_GAME.md). The behaviour is proven in the
// SimChecks (ResearchChecks and the won campaigns); these check the wiring the player sees.
import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const read=p=>readFileSync(p,'utf8');
const sim=read('godot/scripts/ColonySim.cs'),view=read('godot/scripts/SimView.cs'),slice=read('godot/scripts/HarbourSlice.cs'),catalog=read('godot/scripts/ColonyView.cs'),hud=read('godot/scripts/HudResearch.cs'),bot=read('godot/scripts/Playthrough.cs');

test('research is approved and each era is its own dearer research',()=>{
 assert.match(read('docs/plans/RESEARCH_AND_LONG_GAME.md'),/APPROVED by the owner on 2 Dec 2026/);
 const cost=id=>Number(sim.match(new RegExp('new[(]"'+id+'", "[^"]+", [0-9], ([0-9]+)'))[1]);
 assert.ok(cost('era2')>=3*cost('coalPower')&&cost('era3')>=3*cost('pulse'));
 assert.match(sim,/return !Researched\.Contains\("era2"\) \? \(belt \? 7 : 4\)/);
});

test('the Research office is a production card (key 0) and T opens the research screen',()=>{
 assert.match(catalog,/K\("componentFactory"\), K\("researchOffice"\)/);
 assert.match(slice,/Key\.T && !cmd\.CtrlPressed\) Act\("research"\)/);
 assert.match(slice,/key\.Keycode == Key\.Key0 \? 9/);
 assert.match(hud,/OnAction\?\.Invoke\("research:" \+ id\)/);
 assert.match(view,/case var r when r\.StartsWith\("research:"\)/);
});

test('build and upgrade enforce research; old saves keep what they built; the bot researches',()=>{
 assert.match(sim,/if \(!free && !unpack && ResearchLock\(kind\) is string research\) return research;/);
 assert.match(sim,/if \(EraLock\(b\) is string era\) return era;/);
 assert.match(sim,/else\s*\{\s*ResearchRules = true; GrantBuilt\(\);/);
 assert.match(bot,/void Study\(\)/);assert.match(bot,/error\.StartsWith\("Research"\)\) Want/);
 assert.match(view,/sim\.Discovered \+= OnDiscovered/);
});
