// Playtester feedback 27 Nov 2026 (Saxen): camera speed, black flickering box on zoom-out, conveyor angles,
// lighthouse standing still. See SHARED_CONTEXT.md.
import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFile} from 'node:fs/promises';
import {panRamp,panTravel,PAN_BOOST} from '../public/camera-pan.js';
import {steerDrag} from '../public/belt-drag.js';
import {idleSweep,IDLE_SWEEP} from '../public/shared/lighthouse.js';
import {HdrGuardShader,sanitize} from '../public/hdr-guard.js';

test('WASD accelerates while held and keeps the same screen speed at every zoom',()=>{
 assert.equal(panRamp(0),1);assert.equal(panRamp(10),PAN_BOOST);
 assert.ok(panRamp(.3)<panRamp(.6)&&panRamp(.6)<panRamp(1),'ramps up smoothly');
 const near=panTravel({dt:1,held:0,zoom:10}),far=panTravel({dt:1,held:0,zoom:40});
 assert.equal(far/near,4,'zoomed out moves proportionally faster');
 assert.ok(panTravel({dt:1,held:0,zoom:14})>10,'base speed is above the old 10 tiles per second at the default zoom');
 assert.ok(panTravel({dt:1,held:0,zoom:14,shift:true})>panTravel({dt:1,held:0,zoom:14}));
 assert.equal(panTravel({dt:1,held:0,zoom:14,preference:2}),2*panTravel({dt:1,held:0,zoom:14}),'the pan-speed setting still applies');
});

test('the app pans with the accelerating, zoom-scaled curve',async()=>{
 const app=await readFile('public/app.js','utf8');
 assert.match(app,/panHeld=x\|\|z\?panHeld\+dt:0/);assert.match(app,/panTravel\(\{dt,held:panHeld,zoom:view\.zoom/);
 assert.doesNotMatch(app,/keys\.has\('shift'\)\?16:10/);
});

test('a conveyor drag follows the cursor: first leg, corners and backtracking',()=>{
 // First leg takes the drag direction even if the build direction pointed elsewhere.
 assert.deepEqual(steerDrag([{x:0,z:0}],0,{x:0,z:3}),{points:[{x:0,z:0}],dir:1});
 assert.deepEqual(steerDrag([{x:0,z:0}],1,{x:-4,z:0}),{points:[{x:0,z:0}],dir:2});
 assert.deepEqual(steerDrag([{x:0,z:0}],1,{x:-4,z:1}),{points:[{x:0,z:0},{x:-4,z:0}],dir:1},"a diagonal drag becomes an L");
 // Leaving the line by a full tile places a corner at the projection and turns towards the cursor.
 assert.deepEqual(steerDrag([{x:0,z:0}],0,{x:5,z:2}),{points:[{x:0,z:0},{x:5,z:0}],dir:1});
 assert.deepEqual(steerDrag([{x:0,z:0}],0,{x:5,z:-3}),{points:[{x:0,z:0},{x:5,z:0}],dir:3});
 // Staying on the line keeps going straight.
 assert.deepEqual(steerDrag([{x:0,z:0}],0,{x:7,z:0}),{points:[{x:0,z:0}],dir:0});
 // Dragging back over the previous leg removes the corner and restores its direction.
 assert.deepEqual(steerDrag([{x:0,z:0},{x:5,z:0}],1,{x:3,z:0}),{points:[{x:0,z:0}],dir:0});
 // Never reverses onto itself: pulling behind the start only re-aims the first leg.
 assert.equal(steerDrag([{x:0,z:0}],0,{x:-3,z:0}).dir,2);
});

test('the app steers conveyor drags with the cursor and R still forces a turn',async()=>{
 const app=await readFile('public/app.js','utf8');
 assert.match(app,/steerDrag\(rowGesture\.points,dir,hover\)/);
 assert.match(app,/e\.key\.toLowerCase\(\)==='r'/);
});

test('between swarms the lighthouse beam searches visibly; the simulated beam never moves with it',async()=>{
 const values=[0,2,4,6,8].map(t=>idleSweep(t));
 assert.ok(new Set(values.map(v=>v.toFixed(3))).size>3,'it moves over time');
 assert.ok(values.every(v=>Math.abs(v)<=IDLE_SWEEP));
 assert.equal(idleSweep(3,0),0,'no sweep during a swarm');
 const render=await readFile('public/render.js','utf8'),sim=await readFile('public/shared/sim.js','utf8');
 assert.match(render,/\+idleSweep\(time,this\.sweepWeight\)/);assert.match(render,/s\.enemies\.length\?-dt:dt/);
 assert.doesNotMatch(sim,/idleSweep/,'presentation only');
});

test('non-finite pixels are removed before bloom so they cannot become a flickering black box',async()=>{
 assert.match(HdrGuardShader.fragmentShader,/isnan/);assert.match(HdrGuardShader.fragmentShader,/isinf/);
 assert.equal(sanitize(NaN),0);assert.equal(sanitize(Infinity),0);assert.equal(sanitize(1e9),48);assert.equal(sanitize(.5),.5);
 const render=await readFile('public/render.js','utf8');
 const guard=render.indexOf('new ShaderPass(HdrGuardShader)'),bloom=render.indexOf('new UnrealBloomPass');
 assert.ok(guard>0&&guard<bloom,'the guard runs between the scene and the bloom');
 const beam=await readFile('public/lighthouse-light.js','utf8');
 assert.match(beam,/pow\(clamp\(1\.-vUv\.y,0\.,1\.\),\.65\)/,'the beam never takes pow of a negative number');
});

test('a drawn conveyor that is blocked falls back to the automatic route around the obstacle',async()=>{
 const app=await readFile('public/app.js','utf8');
 assert.match(app,/if\(drag&&routePlan\?\.error&&tool==='belt'\)\{const auto=planRoute\(state,tool,drag\[0\],end,dir\)/);
 assert.match(app,/gesture\.auto\?\{type:'buildRow',building:tool,start:points\[0\],end,dir\}/);
});

test('the field-training panel is not placed under the Swarms card',async()=>{
 const css=await readFile('public/ui-theme.css','utf8');
 const rule=css.match(/html body\.ih-theme \.tutorial-guide\{([^}]*)\}/);
 assert.ok(rule,'the themed interface positions the training panel');
 assert.match(rule[1],/left:16px/);assert.match(rule[1],/transform:none/);
 assert.ok(css.lastIndexOf('.tutorial-guide{')>css.lastIndexOf('.swarm-hud{'),'it wins over earlier layout rules');
});
