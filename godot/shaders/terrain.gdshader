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
// Copper and coal ground (UV2.y = copper stain − coal stain, 29 Nov 2026): dark schist stained malachite green, and
// black glossy coal soil (ART_BIBLE ore palette: malachite #4E7A68, coal #1E1D1C).
uniform vec3 schist : source_color = vec3(0.23, 0.26, 0.25);
uniform vec3 malachite : source_color = vec3(0.31, 0.48, 0.41);
uniform vec3 coal_soil : source_color = vec3(0.075, 0.072, 0.07);
// Placement grid (owner, 29 Nov 2026: show exactly how far the ore goes while placing buildings). ore_tiles holds
// Deposits.IsOreTile per tile (red = ore), baked in C#, so the grid shows the same rule the drill check uses.
uniform sampler2D ore_tiles : filter_nearest, repeat_disable;
uniform vec2 ore_origin = vec2(0.0);   // tile coordinate of texel (0, 0)
uniform float placing = 0.0;
uniform vec2 cursor = vec2(0.0);
uniform float grid_radius = 16.0;
uniform vec4 ghost = vec4(0.0);        // footprint: min x, min z, max x, max z (tile edges)
uniform float ghost_ok = 1.0;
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
	float copper = smoothstep(0.0, 1.0, clamp(max(UV2.y, 0.0) * 1.25 - (1.0 - grit) * 0.35, 0.0, 1.0));
	float coal = smoothstep(0.0, 1.0, clamp(max(-UV2.y, 0.0) * 1.25 - (1.0 - grit) * 0.35, 0.0, 1.0));
	vec3 green = mix(schist * (.6 + .8 * grit), malachite * (.7 + .6 * rust_c.g), mottle * .7);
	ALBEDO = mix(ALBEDO, green, copper);
	ALBEDO = mix(ALBEDO, coal_soil * (.7 + .6 * grit), coal);
	ore = max(ore, max(copper, coal));
	NORMAL_MAP = mix(mix(texture(grass_normal, uv).rgb, texture(granite_normal, uv * .6).rgb, w.b), texture(granite_normal, uv * 1.3).rgb, ore);
	vec3 arm = texture(grass_arm, uv).rgb;
	AO = mix(arm.r, 1.0, ore * .5); AO_LIGHT_AFFECT = .6;
	// Wet hollows in the iron ground catch the low sun; rust mottles stay matte.
	float wet = ore * (1.0 - mottle) * smoothstep(.5, .25, grit);
	ROUGHNESS = mix(mix(.85, .95, arm.g) - w.g * .1, .72, ore) - wet * .4 - coal * .3;
	if (placing > 0.5) {
		// Tile grid around the cursor: thin lines on the tile edges (half coordinates), fading out with distance.
		vec2 cell = floor(world.xz + 0.5);
		vec2 edge = abs(fract(world.xz + 0.5) - 0.5);           // 0.5 at the tile edge
		vec2 px = fwidth(world.xz);
		float line = max(smoothstep(0.5 - px.x * 1.2, 0.5, edge.x), smoothstep(0.5 - px.y * 1.2, 0.5, edge.y));
		float near = 1.0 - smoothstep(grid_radius * 0.6, grid_radius, distance(world.xz, cursor));
		ivec2 t = ivec2(cell - ore_origin);
		float is_ore = texelFetch(ore_tiles, t, 0).r;
		// The deposit boundary: a bold amber line wherever an ore tile meets a non-ore tile, at any distance.
		float side_x = edge.x > 0.5 - px.x * 2.5 ? texelFetch(ore_tiles, t + ivec2(world.x + 0.5 - cell.x > 0.5 ? 1 : -1, 0), 0).r : is_ore;
		float side_z = edge.y > 0.5 - px.y * 2.5 ? texelFetch(ore_tiles, t + ivec2(0, world.z + 0.5 - cell.y > 0.5 ? 1 : -1), 0).r : is_ore;
		float boundary = max(abs(is_ore - side_x), abs(is_ore - side_z));
		vec3 amber = vec3(0.94, 0.65, 0.24);
		vec3 c = ALBEDO;
		c = mix(c, c * 0.75 + amber * 0.25, step(0.1, is_ore) * 0.55 * max(near, 0.35));   // deposit tiles washed amber (iron 1, copper .66, coal .33)
		c = mix(c, vec3(0.92, 0.9, 0.84), line * near * 0.45);                   // grid lines
		c = mix(c, amber, boundary * 0.95);                                       // deposit edge
		// Ghost footprint: green where it fits, red where it does not, with a solid outline.
		bool inside = world.x > ghost.x && world.x < ghost.z && world.z > ghost.y && world.z < ghost.w;
		if (inside) {
			vec3 tint = ghost_ok > 0.5 ? vec3(0.35, 0.85, 0.45) : vec3(0.95, 0.3, 0.22);
			float rim = min(min(world.x - ghost.x, ghost.z - world.x), min(world.z - ghost.y, ghost.w - world.z));
			c = mix(c, tint, 0.32 + 0.6 * (1.0 - smoothstep(0.04, 0.09, rim)));
		}
		ALBEDO = c;
		EMISSION = amber * boundary * 0.25;
	}
}
