// Keyboard panning (playtester, 27 Nov 2026: "WASD camera speed should go up or follow an acceleration curve,
// so holding A longer pushes the screen faster"). Speed is in screen-heights per second, so it feels the same at
// every zoom, and ramps up smoothly while a direction is held.
export const PAN_BASE=.5,PAN_BOOST=3,PAN_RAMP=1.1,PAN_SHIFT=1.8;
export function panRamp(held){const t=Math.max(0,Math.min(1,held/PAN_RAMP));return 1+(PAN_BOOST-1)*t*t*(3-2*t);}
// World units to travel this frame: dt seconds, held seconds of continuous input, zoom = half view height.
export function panTravel({dt,held,zoom,shift=false,preference=1}){return dt*PAN_BASE*2*zoom*panRamp(held)*(shift?PAN_SHIFT:1)*preference;}
