// Conveyor drag that follows the cursor (playtester, 27 Nov 2026: "conveyors have snapping angles that should be
// fixed for quality of life"). Previously a drag was locked to the build direction and only R could turn it.
// Now the first leg takes the direction you drag in, a corner is placed when the cursor leaves the current line by a
// full tile, and dragging back over the previous leg removes the last corner. R still forces a turn.
const DIRS=[[1,0],[0,1],[-1,0],[0,-1]];
const dirOf=(dx,dz)=>DIRS.findIndex(([x,z])=>x===Math.sign(dx)&&z===Math.sign(dz));

export function steerDrag(points,dir,hover){
 if(!points?.length||!hover)return {points,dir};
 let path=points.map(p=>({x:p.x,z:p.z})),heading=dir;
 // Backtracking onto the previous leg undoes the last corner.
 while(path.length>=2){
  const a=path.at(-2),b=path.at(-1),onLeg=(a.x===b.x&&hover.x===a.x&&Math.sign(hover.z-a.z)!==-Math.sign(b.z-a.z)&&Math.abs(hover.z-a.z)<Math.abs(b.z-a.z))||(a.z===b.z&&hover.z===a.z&&Math.sign(hover.x-a.x)!==-Math.sign(b.x-a.x)&&Math.abs(hover.x-a.x)<Math.abs(b.x-a.x));
  if(!onLeg)break;
  heading=dirOf(b.x-a.x,b.z-a.z);path.pop();
 }
 const start=path.at(-1),dx=hover.x-start.x,dz=hover.z-start.z;
 if(!dx&&!dz)return {points:path,dir:heading};
 if(path.length===1){
  // First leg: follow the dominant drag axis; a tie keeps the current direction if it points that way.
  const [hx,hz]=DIRS[heading],keep=(hx&&Math.sign(dx)===hx&&Math.abs(dx)>=Math.abs(dz))||(hz&&Math.sign(dz)===hz&&Math.abs(dz)>=Math.abs(dx));
  if(!keep)heading=Math.abs(dx)>=Math.abs(dz)?dirOf(dx,0):dirOf(0,dz);
 }
 const [hx,hz]=DIRS[heading],along=dx*hx+dz*hz,side=hx?dz:dx;
 if(Math.abs(side)>=1&&along>=0){
  // Corner at the cursor's projection on the current line, then continue perpendicular towards the cursor.
  const corner={x:start.x+hx*along,z:start.z+hz*along};
  if(corner.x!==start.x||corner.z!==start.z)path.push(corner);
  heading=hx?dirOf(0,side):dirOf(side,0);
 }
 return {points:path,dir:heading};
}
