// Iron-bearing rock for the ore outcrops: dark, almost black ironstone, rust weeping down the
// faces in streaks, rust caked in the hollows, and a wet sheen on the crust. Replaces the old flat
// rust tint on the boulder scan, which read as dull orange plastic (owner, 25 Nov 2026).
// Triplanar in world space so every instance of the scanned boulder gets its own pattern.
shader_type spatial;
render_mode diffuse_burley;
uniform sampler2D rock_albedo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D rock_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D rust_albedo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float scale = 0.9;
// Blue-grey ironstone, lighter than the rust-brown ground so the outcrops separate by value and hue.
uniform vec3 ironstone : source_color = vec3(0.3, 0.29, 0.3);
uniform vec3 rust_fresh : source_color = vec3(0.5, 0.22, 0.1);
uniform vec3 rust_old : source_color = vec3(0.36, 0.16, 0.08);
uniform float streak_amount = 0.45;
// Pass 2: pass 1's dense saturated jasper read as orange blotches (the rejected "confetti"); fewer, thinner,
// darker red layers in a dominant dark magnetite read as stripes at play zoom.
uniform float band_density = 2.6;      // layers per tile across the bedding
uniform float band_strength = 0.65;
uniform vec3 jasper_col : source_color = vec3(0.3, 0.12, 0.09);
uniform vec3 chert_col : source_color = vec3(0.6, 0.57, 0.53);
varying vec3 world_pos;
varying vec3 world_nrm;

void vertex() {
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	world_nrm = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float vnoise(vec2 p) {
	vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}

vec3 triplanar(sampler2D tex, vec3 p, vec3 w) {
	return texture(tex, p.zy).rgb * w.x + texture(tex, p.xz).rgb * w.y + texture(tex, p.xy).rgb * w.z;
}

void fragment() {
	vec3 w = pow(abs(world_nrm), vec3(4.0)); w /= (w.x + w.y + w.z);
	vec3 p = world_pos * scale;
	vec3 grain = triplanar(rock_albedo, p, w);
	float lum = dot(grain, vec3(0.299, 0.587, 0.114));
	// Base: the granite scan's grain, pushed down to a dark ironstone value with a faint blue-grey sheen.
	vec3 base = ironstone * (0.55 + 0.9 * lum);
	// Banded iron formation (ART_BIBLE v1.1, the Sydvaranger ore): thin layers of dark magnetite and red-brown
	// jasper with pale chert, folded gently and tilted, so the deposit reads as real bedrock ore at play zoom.
	// Steeply dipping beds (as the Sydvaranger iron formation stands), so the layers cut across the polished
	// tops of the whalebacks as stripes, not only around their sides.
	vec3 bedding = normalize(vec3(1.0, 0.35, 0.55));
	float fold = 0.35 * sin(world_pos.x * 0.9 + world_pos.z * 0.4) + 0.25 * vnoise(world_pos.xz * 1.7);
	float layer = dot(world_pos, bedding) * band_density + fold;
	float jasper = smoothstep(0.66, 0.72, fract(layer)) * (1.0 - smoothstep(0.8, 0.86, fract(layer)));
	float chert = smoothstep(0.93, 0.98, fract(layer * 0.5 + 0.3));
	base = mix(base * 0.72, jasper_col * (0.6 + 0.7 * lum), jasper * band_strength);
	base = mix(base, chert_col * (0.7 + 0.5 * lum), chert * band_strength * 0.7);
	// Streaks: narrow vertical runs, long in y and thin around the rock, strongest on steep faces.
	float around = world_pos.x * 3.1 + world_pos.z * 2.3;
	float runs = smoothstep(0.55, 0.9, vnoise(vec2(around * 2.2, world_pos.y * 0.35)));
	runs *= 0.6 + 0.4 * vnoise(vec2(around * 7.0, world_pos.y * 4.0));
	float steep = 1.0 - smoothstep(0.35, 0.8, world_nrm.y);
	float streak = clamp(runs * steep * streak_amount, 0.0, 1.0);
	// Caked rust in hollows and the lower lip, where water stands: darker texture grain = hollow.
	float hollow = smoothstep(0.45, 0.2, lum) * 0.7 + smoothstep(0.25, -0.2, world_nrm.y) * 0.5;
	float caked = clamp(hollow * (0.5 + 0.5 * vnoise(p.xz * 3.0)), 0.0, 1.0);
	vec3 rust_tex = triplanar(rust_albedo, p * 1.7, w);
	vec3 fresh = rust_fresh * (0.6 + 0.8 * dot(rust_tex, vec3(0.333)));
	vec3 old = rust_old * (0.7 + 0.6 * dot(rust_tex, vec3(0.333)));
	// Magnetite dominates: caked rust only in the deepest hollows (pass 3 read too red overall).
	vec3 col = mix(base, old, caked * 0.35);
	col = mix(col, fresh, streak);
	ALBEDO = col;
	NORMAL_MAP = triplanar(rock_normal, p, w);
	NORMAL_MAP_DEPTH = 1.3;
	// Bare ironstone is slightly glossy and wet; rust crust is dry and matte.
	float rustiness = max(streak, caked * 0.8);
	ROUGHNESS = mix(0.48, 0.9, rustiness);
	SPECULAR = mix(0.55, 0.3, rustiness);
	METALLIC = 0.0;
}
