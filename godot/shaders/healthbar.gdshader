// Health bar over a wounded hostile or a damaged building: a billboard quad, filled from the left.
// Hostiles in pale gold, buildings green to red as they lose health. Drawn over the scene so it reads at play zoom.
shader_type spatial;
render_mode unshaded, cull_disabled, depth_test_disabled, shadows_disabled;

instance uniform float fill = 1.0;
instance uniform float hostile = 0.0;

void vertex() {
	// Face the camera, keep the node's scale.
	vec3 scale = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz));
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0] * scale.x, INV_VIEW_MATRIX[1] * scale.y, INV_VIEW_MATRIX[2] * scale.z, MODEL_MATRIX[3]);
	MODELVIEW_NORMAL_MATRIX = mat3(MODELVIEW_MATRIX);
}

void fragment() {
	vec2 px = fwidth(UV);
	bool edge = UV.x < px.x * 1.5 || UV.x > 1.0 - px.x * 1.5 || UV.y < px.y * 1.5 || UV.y > 1.0 - px.y * 1.5;
	vec3 full = hostile > .5 ? vec3(.95, .78, .35) : mix(vec3(.85, .2, .15), vec3(.35, .8, .3), smoothstep(.25, .75, fill));
	vec3 colour = edge ? vec3(.04) : (UV.x <= fill ? full : vec3(.12, .1, .09));
	ALBEDO = colour;
}
