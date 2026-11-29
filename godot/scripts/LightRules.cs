using System;
namespace Ironhaven;

// Owner rule (29 Nov 2026): light slows enemies — the lighthouse beam and street lamps. Pure maths, shared by the
// game and the tests. Values are the proposed starting point (docs/godot/GAME_0.22_REFERENCE.md, section 5).
public static class LightRules
{
	public const float LitSpeed = .65f;      // fraction of normal speed while lit
	public const float EaseSeconds = .3f;    // speed eases in and out, so a wave is held, not scattered
	public const float LampRadius = 6f;      // harbor / street lamp, tiles (0.22)
	public const float SignalRadius = 10f;   // coastal signal mast, tiles (0.22)

	// In the beam: within reach and within the cone's half-angle around the beam's direction (dirX, dirZ unit).
	public static bool InBeam(float x, float z, float originX, float originZ, float dirX, float dirZ, float reach, float halfAngle)
	{
		float dx = x - originX, dz = z - originZ, d = MathF.Sqrt(dx * dx + dz * dz);
		if (d > reach) return false;
		if (d < 1e-4f) return true;
		return (dx * dirX + dz * dirZ) / d >= MathF.Cos(halfAngle);
	}

	public static bool InLamp(float x, float z, float lampX, float lampZ, float radius = LampRadius)
		=> (x - lampX) * (x - lampX) + (z - lampZ) * (z - lampZ) <= radius * radius;

	// The speed factor eases toward LitSpeed while lit and back to 1 in darkness.
	public static float Ease(float factor, bool lit, float dt)
	{
		float target = lit ? LitSpeed : 1f, step = (1 - LitSpeed) * dt / EaseSeconds;
		return factor < target ? Math.Min(target, factor + step) : Math.Max(target, factor - step);
	}
}
