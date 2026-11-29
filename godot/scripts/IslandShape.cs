using System;
namespace Ironhaven;
// Island height field shared by the renderer and tests (pure maths, no Godot types).
public static class IslandShape
{
	// Owner, 28 Nov 2026: ten times the area of the first slice island (radius 64 → 202 tiles, about 400 tiles
	// or 1.2 km across), so large factories fit and the campaign can be won by building.
	public const float Radius = 202f;
	static float Smooth(float from, float to, float x) { float t = Math.Clamp((x - from) / (to - from), 0f, 1f); return t * t * (3 - 2 * t); }
	public static float Noise(float x, float z)
	{
		float ix = MathF.Floor(x), iz = MathF.Floor(z), fx = x - ix, fz = z - iz;
		static float H(float a, float b) { float s = MathF.Sin(a * 127.1f + b * 311.7f) * 43758.5453f; return s - MathF.Floor(s); }
		fx = fx * fx * (3 - 2 * fx); fz = fz * fz * (3 - 2 * fz);
		float l(float a, float b, float t) => a + (b - a) * t;
		return l(l(H(ix, iz), H(ix + 1, iz), fx), l(H(ix, iz + 1), H(ix + 1, iz + 1), fx), fz);
	}
	public static float Height(float x, float z)
	{
		float r = MathF.Sqrt(x * x + z * z), a = MathF.Atan2(z, x);
		float edge = Radius * (1f + 0.07f * MathF.Sin(a * 5f + 1.3f) + 0.05f * MathF.Cos(a * 9f - 0.4f));
		float shore = Smooth(edge, edge - 9f, r);
		float hills = 0.55f * Noise(x * 0.045f, z * 0.045f) + 0.25f * Noise(x * 0.13f + 7, z * 0.13f - 3);
		float colony = Smooth(26f, 14f, r);
		return -2.2f + (0.25f + hills * (1f - colony * 0.85f) + 2.2f) * shore;
	}

	// The iron field west of the lighthouse, where the drills stand.
	public const float OreX = -26f, OreZ = -9f, OreHalfX = 11f, OreHalfZ = 14f;

	// Iron stain on the ground, 0..1: a solid core under the outcrops whose edge is broken by
	// two octaves of noise, so the deposit reads as one place but bleeds into the turf
	// instead of ending in a painted ellipse.
	public static float OreStain(float x, float z) => Stain(x, z, OreX, OreZ, OreHalfX, OreHalfZ, 0);

	// Copper (malachite in dark schist) north-east of the colony and coal (black seams) south of it (owner, 29 Nov 2026:
	// every resource must be obtainable). Smaller than the iron field; same ragged-edge stain.
	public const float CopperX = 34f, CopperZ = -18f, CoalX = -10f, CoalZ = 36f, SideHalfX = 7f, SideHalfZ = 8f;
	public static float CopperStain(float x, float z) => Stain(x, z, CopperX, CopperZ, SideHalfX, SideHalfZ, 23);
	public static float CoalStain(float x, float z) => Stain(x, z, CoalX, CoalZ, SideHalfX, SideHalfZ, 51);
	public static float AnyStain(float x, float z) => MathF.Max(OreStain(x, z), MathF.Max(CopperStain(x, z), CoalStain(x, z)));

	static float Stain(float x, float z, float cx, float cz, float hx, float hz, float seed)
	{
		float dx = (x - cx) / hx, dz = (z - cz) / hz;
		float d = MathF.Sqrt(dx * dx + dz * dz);
		float ragged = 0.28f * (Noise(x * 0.22f + 40 + seed, z * 0.22f - 9) - 0.5f) + 0.14f * (Noise(x * 0.61f - 3, z * 0.61f + 17 + seed) - 0.5f);
		// Core, plus a faint uneven halo of grit washed into the turf (the first render read as a burnt patch).
		return MathF.Max(Smooth(1.1f, 0.85f, d + ragged), 0.35f * Smooth(1.35f, 1.0f, d + ragged * 1.6f));
	}
}
