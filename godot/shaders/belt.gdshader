// Belt surface (owner, 29 Nov 2026: belts must match speed and animation, so they look smooth). Rubber with cross
// ribs that travel along the belt at exactly the speed the simulation moves its cargo (tiles per second, per tile),
// so items ride the belt instead of sliding over a still surface. UV.y runs along the belt (BoxMesh front face).
shader_type spatial;

instance uniform float speed = 5.0;     // tiles per second, from ColonySim.BeltTilesPerSecond(level)
uniform vec3 rubber : source_color = vec3(0.075, 0.075, 0.08);
uniform float ribs = 6.0;               // ribs per tile
global uniform float belt_time;         // simulated seconds (follows game speed and pause), set by SimView

varying float along;
void vertex() {
	along = VERTEX.z;                   // the belt tile's local z runs -0.5..0.5 along its direction
}

void fragment() {
	float x = fract((along + 0.5 - belt_time * speed) * ribs);
	float rib = smoothstep(0.0, 0.08, x) * (1.0 - smoothstep(0.18, 0.26, x));
	ALBEDO = rubber * (1.0 + rib * 0.9);
	ROUGHNESS = 0.85 - rib * 0.15;
	NORMAL_MAP = vec3(0.5, 0.5 + (rib - 0.5) * 0.25 * (1.0 - step(0.26, x)), 1.0);
}
