// Loose iron ore (owner, 29 Nov 2026: "still hard to see with the naked eye that there is ore, and what kind").
// Broken magnetite and specular hematite: blue-black steel-grey stone with a metallic sheen and glittering
// hematite flakes that catch the sun as the camera moves, dusted with red hematite powder on the upper faces.
// Dark metallic lumps on rust-brown ground read as iron ore; the glitter says "metal" at play zoom.
shader_type spatial;
render_mode diffuse_burley;
uniform sampler2D rock_albedo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D rock_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
// Pass 2: pass 1's powdered tops read as red dots from the game camera (the rejected confetti again); the lumps are
// now bare steel-grey, a little lighter and bluer than the rust ground, with red only deep in the grain.
uniform vec3 ore_steel : source_color = vec3(0.27, 0.29, 0.33);
uniform vec3 ore_powder : source_color = vec3(0.42, 0.17, 0.09);
uniform float powder_amount = 0.12;
uniform float glitter = 1.0;
varying vec3 world_pos;
varying vec3 world_nrm;

void vertex() {
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	world_nrm = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

float hash(vec3 p) { return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453); }

void fragment() {
	vec3 w = pow(abs(world_nrm), vec3(4.0)); w /= (w.x + w.y + w.z);
	vec3 p = world_pos * 2.3;
	vec3 grain = texture(rock_albedo, p.zy).rgb * w.x + texture(rock_albedo, p.xz).rgb * w.y + texture(rock_albedo, p.xy).rgb * w.z;
	float lum = dot(grain, vec3(0.299, 0.587, 0.114));
	vec3 col = ore_steel * (0.6 + 0.8 * lum);
	// Red hematite powder settles on the upper faces and in the grain's hollows; side faces stay bare steel-grey.
	float up = smoothstep(0.35, 0.85, world_nrm.y);
	float powder = clamp(up * smoothstep(0.62, 0.3, lum) * powder_amount + smoothstep(0.15, 0.03, lum) * 0.25, 0.0, 1.0);
	col = mix(col, ore_powder * (0.7 + 0.6 * lum), powder);
	// Specular hematite flakes: small world-space cells, a few of them mirror-bright, each tilted its own way, so
	// they flash as the view angle changes instead of a uniform sheen.
	vec3 cell = floor(world_pos * 18.0);
	float flake = step(0.9, hash(cell)) * (1.0 - powder);
	vec3 tilt = vec3(hash(cell + 3.1), hash(cell + 7.7), hash(cell + 1.9)) - 0.5;
	ALBEDO = col;
	NORMAL_MAP = mix(texture(rock_normal, p.xz).rgb, vec3(0.5 + tilt.x, 0.5 + tilt.y, 1.0), flake);
	NORMAL_MAP_DEPTH = 1.0;
	METALLIC = mix(0.55, 0.9, flake) * (1.0 - powder);
	ROUGHNESS = mix(mix(0.42, 0.1, flake * glitter), 0.85, powder);
	SPECULAR = 0.6;
}
