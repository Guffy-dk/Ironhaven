// Blended CC0 ground: grass, meadow, sand, granite and gravel by vertex weights (COLOR rgba +
// remainder grass), sampled in world space with a far-scale layer that hides tiling.
shader_type spatial;
render_mode diffuse_burley;
uniform sampler2D grass_albedo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D meadow_albedo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D sand_albedo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D granite_albedo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D gravel_albedo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D grass_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D granite_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D grass_arm : filter_linear_mipmap, repeat_enable;
uniform sampler2D rust_albedo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float tile = 6.0;
// Iron ground (UV2.x = IslandShape.OreStain): dark weathered ironstone grit with rust mottling and
// standing-water sheen, so the deposit is one readable place that bleeds into the turf.
// Rust-brown earth, not black: the first render read as burnt ground and swallowed the dark outcrops.
uniform vec3 iron_ground : source_color = vec3(0.21, 0.135, 0.095);
uniform vec3 iron_rust : source_color = vec3(0.46, 0.2, 0.085);
uniform vec3 summer_tint : source_color = vec3(0.86, 1.0, 0.78);
varying vec3 world;
void vertex(){ world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
vec3 blend(vec2 uv, vec4 w){
	float g = max(0.0, 1.0 - w.r - w.g - w.b - w.a);
	return texture(grass_albedo, uv).rgb * g + texture(meadow_albedo, uv * .83).rgb * w.r + texture(sand_albedo, uv * .9).rgb * w.g
		+ texture(granite_albedo, uv * .6).rgb * w.b + texture(gravel_albedo, uv * 1.2).rgb * w.a;
}
void fragment(){
	vec2 uv = world.xz / tile;
	vec4 w = clamp(COLOR, 0.0, 1.0);
	vec3 near_c = blend(uv, w), far_c = blend(uv * .173 + .31, w);
	float grassy = max(0.0, 1.0 - w.g - w.b - w.a);
	vec3 ground = mix(near_c, far_c, .3) * mix(vec3(1.0), summer_tint, grassy);
	// Ore stain: the texture grain breaks the blend edge so turf survives in tufts at the rim.
	float grit = dot(texture(gravel_albedo, uv * 1.2).rgb, vec3(.333));
	float ore = smoothstep(0.0, 1.0, clamp(UV2.x * 1.25 - (1.0 - grit) * 0.35, 0.0, 1.0));
	vec3 rust_c = texture(rust_albedo, uv * .7).rgb;
	float mottle = smoothstep(.35, .7, texture(rust_albedo, uv * .19 + .5).r);
	vec3 iron = iron_ground * (.6 + .8 * grit);
	iron = mix(iron, iron_rust * (.5 + rust_c), mottle * .55);
	ALBEDO = mix(ground, iron, ore);
	NORMAL_MAP = mix(mix(texture(grass_normal, uv).rgb, texture(granite_normal, uv * .6).rgb, w.b), texture(granite_normal, uv * 1.3).rgb, ore);
	vec3 arm = texture(grass_arm, uv).rgb;
	AO = mix(arm.r, 1.0, ore * .5); AO_LIGHT_AFFECT = .6;
	// Wet hollows in the iron ground catch the low sun; rust mottles stay matte.
	float wet = ore * (1.0 - mottle) * smoothstep(.5, .25, grit);
	ROUGHNESS = mix(mix(.85, .95, arm.g) - w.g * .1, .72, ore) - wet * .4;
}
