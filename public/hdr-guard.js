// Replaces non-finite pixels (NaN/Inf) before bloom. One bad pixel from any shader is otherwise spread by the
// bloom mip chain into a flickering black block on some GPUs (playtester report, 27 Nov 2026: "a wild black box
// that flickers when I zoom out"). Also caps extreme HDR so a single hot texel cannot flood the screen.
export const HDR_LIMIT=48.0;
export const HdrGuardShader={
 name:'HdrGuardShader',
 uniforms:{tDiffuse:{value:null},limit:{value:HDR_LIMIT}},
 vertexShader:`varying vec2 vUv;void main(){vUv=uv;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`,
 fragmentShader:`uniform sampler2D tDiffuse;uniform float limit;varying vec2 vUv;
void main(){vec4 c=texture2D(tDiffuse,vUv);
 bool bad=any(isnan(c))||any(isinf(c))||any(notEqual(c,c));
 gl_FragColor=bad?vec4(0.,0.,0.,1.):clamp(c,vec4(0.),vec4(limit));}`
};
export const sanitize=(value,limit=HDR_LIMIT)=>Number.isFinite(value)?Math.min(limit,Math.max(0,value)):0;
