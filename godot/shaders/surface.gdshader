// Shared building surface (29 Nov 2026): one CC0 scan texture set, tinted and scaled per material, so building models
// carry no images of their own. Parameters come from assets/models/materials.json, written by the Blender build.
shader_type spatial;

uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D arm_tex : filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 tint = vec3(1.0);          // linear multiply, as the Blender MULTIPLY mix
uniform float uv_scale = 1.0;
uniform float saturation = 1.0;         // < 1 strips a scan's own colour cast (e.g. rust stains on concrete)
uniform float rough_override = -1.0;    // >= 0 replaces the scan's roughness
uniform float metal_override = -1.0;    // >= 0 replaces the scan's metalness (painted surfaces are dielectric)

void fragment() {
	vec2 uv = UV * uv_scale;
	vec3 c = texture(albedo_tex, uv).rgb;
	float grey = dot(c, vec3(0.2126, 0.7152, 0.0722));
	ALBEDO = mix(vec3(grey), c, saturation) * tint;
	vec3 arm = texture(arm_tex, uv).rgb;
	AO = arm.r; AO_LIGHT_AFFECT = 0.5;
	ROUGHNESS = rough_override >= 0.0 ? rough_override : arm.g;
	METALLIC = metal_override >= 0.0 ? metal_override : arm.b;
	NORMAL_MAP = texture(normal_tex, uv).rgb;
}
