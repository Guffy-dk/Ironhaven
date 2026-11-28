import {lighthouseHeading} from './lighthouse.js';
const drill={type:'drill',x:4,z:3,dir:3,label:'Iron drill ↑'};
const input={type:'belt',x:4,z:2,dir:3,label:'Conveyor ↑'};
const smelter={type:'smelter',x:4,z:1,dir:2,label:'Smelter ←'};
const hasBuilding=(state,tile)=>state.buildings.some(b=>b.x===tile.x&&b.z===tile.z&&b.type===tile.type&&(tile.dir===undefined||b.dir===tile.dir));

// Five short tasks (playtester, 27 Nov 2026: "11 tutorial steps should not be needed, many simple things were
// illogical or overcomplicated, can we just drag and drop?"). Camera, aiming, armour and range are no longer
// separate lessons; build tools snap to the marked direction on a marked tile, so R is never required.
export const TUTORIAL_VERSION=2;
const plateRoute=[{x:4,z:1,label:'Drag a conveyor from the smelter…'},{x:0,z:0,atLighthouse:true,label:'…to the lighthouse'}];
const gearRoute=[{x:1,z:3,label:'Drag a conveyor from the assembler…'},{x:0,z:0,atLighthouse:true,label:'…to the lighthouse'}];
export const TUTORIAL_STEPS=[
 {title:'Iron to the lighthouse',body:"Drag an Iron drill, a conveyor and a Smelter from the build bar onto the marked tiles (or click one, then click the map). Then drag a conveyor from the smelter to the lighthouse. Move the camera with WASD; hold to speed up.",tiles:[drill,input,smelter],route:plateRoute,done:state=>state.produced.plate>0},
 {title:'Make gears',body:"Place the drill, smelter and assembler on the marked tiles, then drag a conveyor from the assembler to the lighthouse. Gears build defences and feed your sentries.",tiles:[{type:'drill',x:2,z:4,dir:2,label:'Iron drill'},{type:'smelter',x:1,z:4,dir:3,label:'Smelter'},{type:'assembler',x:1,z:3,dir:3,label:'Assembler'}],route:gearRoute,done:state=>state.produced.gear>0},
 {title:'Power and defence',body:"Place the sawmill, generator, lamp, sentry and barricades on the marked tiles. The generator burns wood for power; the lamp lights the area your sentry guards.",tiles:[{type:'sawmill',x:7,z:6,label:'Sawmill'},{type:'generator',x:3,z:-2,label:'Generator'},{type:'lamp',x:6,z:-2,label:'Lamp'},{type:'turret',x:4,z:-3,label:'Sentry'},{type:'wall',x:3,z:-4,label:'Barricade'},{type:'wall',x:4,z:-4,label:'Barricade'}]},
 {title:'Light the enemy',body:"Press L and click the practice creature. Keep the beam on it until its shell opens: lit enemies lose their armour and your sentries reach further. It cannot attack.",markers:[{x:14,z:-6,label:'L → click to light it'}],enter:state=>practice(state,'exposure','guard',14,-6,10000),done:state=>state.enemies.some(e=>e.training==='exposure'&&e.lightExposure>=.7)},
 {title:'Take command',body:"Grow the factory and keep the lighthouse standing through 25 swarms. The field guide (?) explains advanced industry. Fog spitters arrive from swarm four; an Abyss walker joins every fifth swarm. Begin expedition starts the countdown and restores automatic light tracking."}
];
// Old saves (eleven lessons) resume at the matching short task.
export const LEGACY_STEP=[0,0,0,0,1,1,2,3,3,3,4];
// A build tool hovering a marked tile of its type takes that tile's direction.
export function tutorialDirection(state,lesson,type,cell){const tile=lesson?.tiles?.find(t=>t.type===type&&t.x===cell?.x&&t.z===cell?.z&&t.dir!==undefined&&!hasBuilding(state,t));return tile?.dir;}

export function tutorialTargets(state,lesson){const open=lesson.tiles?.filter(tile=>!hasBuilding(state,tile))??[];return [...open,...(lesson.markers??[]),...(open.length?[]:lesson.route??[])].map(target=>target.atLighthouse?{...target,...(({x,z})=>({x,z}))(state.buildings.find(b=>b.type==='hq'))}:target);}
export function advanceTutorial(state){
 const lesson=TUTORIAL_STEPS[state.tutorialStep];
 lesson?.enter?.(state);
 if(lesson&&(lesson.done?lesson.done(state):lesson.tiles&&!tutorialTargets(state,lesson).length)){
  state.enemies=state.enemies.filter(e=>!e.training);state.tutorialStep++;
 }
}

function practice(state,training,kind,x,z,hp){
 if(state.enemies.some(e=>e.training===training))return;
 state.enemies.push({id:state.nextId++,training,kind,x,z,hp,maxHp:hp,speed:0,damage:0,cooldown:0});
 // Clear this isolated training sightline; do not clear nearby production groves.
 state.terrain.trees=state.terrain.trees.filter(t=>Math.hypot(t.x-x,t.z-z)>1);
}
