// North Atlantic summer sea: layered waves, fresnel sky reflection, depth tint and shore foam.
shader_type spatial;
render_mode depth_draw_always, cull_disabled, specular_schlick_ggx;
uniform vec3 shallow : source_color = vec3(0.10, 0.42, 0.46);
uniform vec3 deep : source_color = vec3(0.04, 0.17, 0.27);
// Depth has no mip chain: a mipmap filter read stale tiles at a distance and painted square foam and dark patches on the
// sea (beta test 3 Dec 2026). Both screen reads take level 0.
uniform sampler2D depth_texture : hint_depth_texture, filter_nearest;
uniform sampler2D screen_texture : hint_screen_texture, filter_linear;
uniform float foam_width = 0.22;
// A sin()-free hash (Hoskins): sin of large arguments loses precision on the GPU, and far from the island the waves and
// foam broke into fixed squares (beta test 3 Dec 2026, the "black rectangles" at wide zoom).
float hash(vec2 p){ vec3 p3 = fract(vec3(p.xyx) * .1031); p3 += dot(p3, p3.yzx + 33.33); return fract((p3.x + p3.y) * p3.z); }
float noise(vec2 p){ vec2 i = floor(p), f = fract(p); f = f*f*(3.0-2.0*f);
	return mix(mix(hash(i), hash(i+vec2(1,0)), f.x), mix(hash(i+vec2(0,1)), hash(i+vec2(1,1)), f.x), f.y); }
float waves(vec2 p, float t){ return noise(p*.35+vec2(t*.12,t*.05))*.6 + noise(p*1.1-vec2(t*.2,-t*.13))*.3 + noise(p*3.1+t*.4)*.1; }
varying vec3 world;
void vertex(){
	world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	VERTEX.y += (waves(world.xz, TIME) - .5) * .18;
}
void fragment(){
	float e = .15, t = TIME;
	float h = waves(world.xz, t), hx = waves(world.xz + vec2(e,0), t), hz = waves(world.xz + vec2(0,e), t);
	// Ripples smaller than a pixel far off shimmered as a checkerboard: they flatten with distance.
	float ripple = .6 * mix(1.0, .12, smoothstep(25.0, 90.0, length(VERTEX)));
	NORMAL = normalize((VIEW_MATRIX * vec4(normalize(vec3((h-hx)/e*ripple, 1.0, (h-hz)/e*ripple)), 0.0)).xyz);
	float scene_depth = textureLod(depth_texture, SCREEN_UV, 0.0).r;
	vec4 world_pos = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, scene_depth, 1.0);
	world_pos.xyz /= world_pos.w;
	float thickness = clamp(-world_pos.z + VERTEX.z, 0.0, 30.0);
	float d = 1.0 - exp(-thickness * .9);
	vec3 refr = textureLod(screen_texture, SCREEN_UV + NORMAL.xz * .01, 0.0).rgb;
	vec3 colour = mix(mix(refr * shallow * 2.2, shallow, .4), deep, d);
	float foam = smoothstep(foam_width, 0.0, thickness) * (.6 + .4 * noise(world.xz * 4.0 + t));
	ALBEDO = mix(colour, vec3(.95), foam * .7);
	ROUGHNESS = mix(.04, .6, foam);
	METALLIC = 0.0; SPECULAR = .6;
}
